using System;
using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(-50)]
    public class PlayerResources : MonoBehaviour
    {
        public MovementSettings settings;

        public float Health { get; private set; }
        public float Water { get; private set; }
        public float Electricity { get; private set; }
        public int DashCharges { get; private set; }
        public float DashRecharge01 { get; private set; }
        public int Magazine { get; private set; }
        public int Reserve { get; private set; }
        public bool Invulnerable { get; private set; }
        public bool GodMode { get; private set; }
        public float MaxHealth => (settings != null ? settings.maxHealth : 100f) + bonusHealth;
        public float MaxWater => (settings != null ? settings.maxWater : 100f) + bonusWater;
        public float MaxElectricity => (settings != null ? settings.maxElectricity : 100f) + bonusElectricity;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, float> OnWaterChanged;
        public event Action<float, float> OnElectricityChanged;
        public event Action<int, int, float> OnDashChargeChanged;

        float rechargeTimer;
        float grace;
        bool menuLock;
        float bonusHealth;
        float bonusWater;
        float bonusElectricity;
        bool dashDirty = true;
        float lastHealth = -1f;
        float lastWater = -1f;
        float lastElectricity = -1f;

        void Awake()
        {
            float maxH = settings != null ? settings.maxHealth : 100f;
            float maxW = settings != null ? settings.maxWater : 100f;
            float maxE = settings != null ? settings.maxElectricity : 100f;
            Health = maxH;
            Water = maxW;
            Electricity = maxE;
            DashCharges = settings != null ? settings.maxDashCharges : 2;
            Magazine = settings != null ? settings.pistolMagazine : 12;
            Reserve = settings != null ? settings.pistolReserve : 24;
            DashRecharge01 = 1f;
        }

        void Start()
        {
            NotifyAll();
        }

        void Update()
        {
            if (settings == null)
                return;

            float beforeW = Water;
            float beforeE = Electricity;
            Water = Mathf.Min(MaxWater, Water + settings.waterRegen * Time.deltaTime);
            Electricity = Mathf.Min(MaxElectricity, Electricity + settings.electricityRegen * Time.deltaTime);
            if (grace > 0f)
            {
                grace -= Time.unscaledDeltaTime;
                if (grace <= 0f && !menuLock)
                    Invulnerable = false;
            }

            if (DashCharges < settings.maxDashCharges)
            {
                rechargeTimer += Time.deltaTime;
                DashRecharge01 = Mathf.Clamp01(rechargeTimer / settings.dashCooldown);
                if (rechargeTimer >= settings.dashCooldown)
                {
                    rechargeTimer = 0f;
                    DashRecharge01 = DashCharges + 1 >= settings.maxDashCharges ? 1f : 0f;
                    DashCharges++;
                    dashDirty = true;
                }
                else
                {
                    dashDirty = true;
                }
            }
            else
            {
                DashRecharge01 = 1f;
                rechargeTimer = 0f;
            }

            if (!Mathf.Approximately(beforeW, Water))
                NotifyWater();
            if (!Mathf.Approximately(beforeE, Electricity))
                NotifyElectricity();
            if (dashDirty)
                RaiseDash();
        }

        void RaiseDash()
        {
            dashDirty = false;
            int max = settings != null ? settings.maxDashCharges : DashCharges;
            OnDashChargeChanged?.Invoke(DashCharges, max, DashRecharge01);
        }

        public void SetInvulnerable(bool value)
        {
            Invulnerable = value;
        }

        public void SetGodMode(bool on)
        {
            GodMode = on;
            if (!on || settings == null)
                return;
            Health = MaxHealth;
            NotifyHealth();
        }

        public void Restore(float health, float water, float electricity)
        {
            Health = Mathf.Clamp(health, 1f, MaxHealth);
            Water = Mathf.Clamp(water, 0f, MaxWater);
            Electricity = Mathf.Clamp(electricity, 0f, MaxElectricity);
            lastHealth = -1f;
            lastWater = -1f;
            lastElectricity = -1f;
            NotifyAll();
        }

        public void GrantGrace(float seconds)
        {
            grace = Mathf.Max(grace, seconds);
            Invulnerable = true;
        }

        public void ClearGrace()
        {
            grace = 0f;
            if (!menuLock)
                Invulnerable = false;
        }

        public void SetMenuLock(bool on)
        {
            menuLock = on;
            if (on)
                Invulnerable = true;
            else if (grace <= 0f)
                Invulnerable = false;
        }

        public void SetCaps(float extraHealth, float extraWater, float extraElectricity)
        {
            bonusHealth = Mathf.Max(0f, extraHealth);
            bonusWater = Mathf.Max(0f, extraWater);
            bonusElectricity = Mathf.Max(0f, extraElectricity);
            Health = Mathf.Min(Health, MaxHealth);
            Water = Mathf.Min(Water, MaxWater);
            Electricity = Mathf.Min(Electricity, MaxElectricity);
            lastHealth = -1f;
            lastWater = -1f;
            lastElectricity = -1f;
            NotifyAll();
        }

        public void RaiseHealthCap(float extra)
        {
            bonusHealth += extra;
            Health = Mathf.Min(MaxHealth, Health + extra);
            lastHealth = -1f;
            NotifyHealth();
        }

        public void RaiseWaterCap(float extra)
        {
            bonusWater += extra;
            Water = Mathf.Min(MaxWater, Water + extra);
            lastWater = -1f;
            NotifyWater();
        }

        public void RaiseElectricityCap(float extra)
        {
            bonusElectricity += extra;
            Electricity = Mathf.Min(MaxElectricity, Electricity + extra);
            lastElectricity = -1f;
            NotifyElectricity();
        }

        public bool TryDash()
        {
            if (settings == null || DashCharges <= 0 || Water < settings.dashWaterCost)
                return false;

            Water -= settings.dashWaterCost;
            DashCharges--;
            if (DashCharges >= settings.maxDashCharges)
                DashRecharge01 = 1f;
            else if (rechargeTimer <= 0f)
                DashRecharge01 = 0f;
            NotifyWater();
            RaiseDash();
            return true;
        }

        public bool TrySlide()
        {
            if (settings == null || Electricity < settings.slideElectricityCost)
                return false;

            Electricity -= settings.slideElectricityCost;
            NotifyElectricity();
            return true;
        }

        public void SpendElectricity(float amount)
        {
            if (amount <= 0f)
                return;
            Electricity = Mathf.Max(0f, Electricity - amount);
            NotifyElectricity();
        }

        public void DrainElectricity(float amount)
        {
            SpendElectricity(amount);
        }

        public void SpendWater(float amount)
        {
            if (amount <= 0f)
                return;
            Water = Mathf.Max(0f, Water - amount);
            NotifyWater();
        }

        public float ApplyJumpCost(float force)
        {
            if (settings == null)
                return force;

            if (Electricity <= 0.01f)
                return force * settings.weakJumpMultiplier;

            SpendElectricity(settings.jumpElectricityCost);
            return force;
        }

        public void Hurt(float amount)
        {
            if (Invulnerable || GodMode || amount <= 0f || settings == null)
                return;
            Health = Mathf.Max(0f, Health - amount);
            NotifyHealth();
            var audio = AudioManager.Instance;
            if (audio != null)
                audio.PlaySFX(Health <= 0f ? audio.PlayerDie : audio.Hurt);
            WorldLook.Instance?.HurtFlash();
            GetComponentInChildren<PlayerCamera>()?.Shake(0.22f, 0.07f);
            if (Health <= 0f)
                Checkpoint.HandleDeath(this);
        }

        public void AddHealth(float amount)
        {
            if (settings == null)
                return;
            Health = Mathf.Clamp(Health + amount, 0f, MaxHealth);
            NotifyHealth();
        }

        public void AddWater(float amount)
        {
            if (settings == null)
                return;
            Water = Mathf.Clamp(Water + amount, 0f, MaxWater);
            NotifyWater();
            if (amount >= 8f)
                AudioManager.Cue(a => a.WaterDrop, 0.15f, "pickup");
        }

        public void AddElectricity(float amount)
        {
            if (settings == null)
                return;
            Electricity = Mathf.Clamp(Electricity + amount, 0f, MaxElectricity);
            NotifyElectricity();
            if (amount >= 8f)
                AudioManager.Cue(a => a.Spark, 0.15f, "pickup");
        }

        public void AddAmmo(int amount)
        {
            Reserve = Mathf.Max(0, Reserve + amount);
        }

        public bool TryConsumeAmmo()
        {
            if (Magazine <= 0)
                return false;
            Magazine--;
            return true;
        }

        void NotifyAll()
        {
            NotifyHealth();
            NotifyWater();
            NotifyElectricity();
            int maxCharges = settings != null ? settings.maxDashCharges : DashCharges;
            OnDashChargeChanged?.Invoke(DashCharges, maxCharges, DashRecharge01);
        }

        void NotifyHealth()
        {
            if (Mathf.Approximately(lastHealth, Health))
                return;
            lastHealth = Health;
            OnHealthChanged?.Invoke(Health, MaxHealth);
        }

        void NotifyWater()
        {
            if (Mathf.Approximately(lastWater, Water))
                return;
            lastWater = Water;
            OnWaterChanged?.Invoke(Water, MaxWater);
        }

        void NotifyElectricity()
        {
            if (Mathf.Approximately(lastElectricity, Electricity))
                return;
            lastElectricity = Electricity;
            OnElectricityChanged?.Invoke(Electricity, MaxElectricity);
        }
    }
}
