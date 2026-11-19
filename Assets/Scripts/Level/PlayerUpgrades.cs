using UnityEngine;

namespace Steamblood
{
    public class PlayerUpgrades : MonoBehaviour
    {
        public static PlayerUpgrades Instance { get; private set; }

        public int healthLevel;
        public int waterLevel;
        public int electricityLevel;
        public int dashLevel;
        public int damageLevel;
        public int reloadLevel;

        public float DashMultiplier => 1f + 0.1f * dashLevel;
        public float DamageMultiplier => 1f + 0.1f * damageLevel;
        public float ReloadMultiplier => 1f + 0.1f * reloadLevel;
        public float CooldownMultiplier => 1f - 0.1f * Mathf.Clamp(reloadLevel, 0, 2);

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void ApplyLevels(int health, int water, int electricity, int dash, int damage, int reload)
        {
            healthLevel = Mathf.Clamp(health, 0, 3);
            waterLevel = Mathf.Clamp(water, 0, 3);
            electricityLevel = Mathf.Clamp(electricity, 0, 3);
            dashLevel = Mathf.Clamp(dash, 0, 2);
            damageLevel = Mathf.Clamp(damage, 0, 3);
            reloadLevel = Mathf.Clamp(reload, 0, 2);
            var resources = GetComponent<PlayerResources>();
            resources?.SetCaps(healthLevel * 25f, waterLevel * 25f, electricityLevel * 25f);
        }

        public bool GrantSecret()
        {
            if (damageLevel < 3)
                damageLevel++;
            else if (dashLevel < 2)
                dashLevel++;
            else
                return false;
            Checkpoint.Remember(GetComponent<PlayerMotor>());
            return true;
        }

        public bool TryHealth() => TryLevel(ref healthLevel, 3, 2, () => GetComponent<PlayerResources>()?.RaiseHealthCap(25f));
        public bool TryWater() => TryLevel(ref waterLevel, 3, 2, () => GetComponent<PlayerResources>()?.RaiseWaterCap(25f));
        public bool TryElectricity() => TryLevel(ref electricityLevel, 3, 2, () => GetComponent<PlayerResources>()?.RaiseElectricityCap(25f));
        public bool TryDash() => TryLevel(ref dashLevel, 2, 3, null);
        public bool TryDamage() => TryLevel(ref damageLevel, 3, 3, null);
        public bool TryReload() => TryLevel(ref reloadLevel, 2, 2, null);

        bool TryLevel(ref int level, int max, int cost, System.Action apply)
        {
            var points = GetComponent<UpgradePoints>();
            if (points == null || level >= max || !points.SpendPoints(cost))
                return false;
            level++;
            apply?.Invoke();
            AudioManager.Cue(a => a.Upgrade);
            Checkpoint.Remember(GetComponent<PlayerMotor>());
            return true;
        }
    }
}
