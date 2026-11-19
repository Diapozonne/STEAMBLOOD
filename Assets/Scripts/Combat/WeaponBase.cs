using System;
using UnityEngine;

namespace Steamblood
{
    public abstract class WeaponBase : MonoBehaviour
    {
        public WeaponData data;

        public event Action OnFire;

        protected int ammo;
        protected int reserve;
        protected float cooldown;
        protected float reloadTimer;
        protected PlayerResources resources;
        protected FinisherSystem finisher;

        public bool IsReloading => reloadTimer > 0f;
        public bool Recovering => cooldown > 0.001f;
        public float ReloadDuration
        {
            get
            {
                if (data == null)
                    return 0f;
                var upgrades = GetComponentInParent<PlayerUpgrades>();
                float scale = upgrades != null ? upgrades.CooldownMultiplier : 1f;
                return data.reloadTime * scale;
            }
        }
        public int Ammo => ammo;
        public int Reserve => reserve;
        public virtual float Heat01 => 0f;
        public virtual bool ShowHeat => false;
        public virtual bool LastChanceReady => false;
        public virtual bool LastChanceSpent => false;
        public string WeaponName => data != null ? data.weaponName : name;
        public bool Automatic => data != null && data.automatic;

        protected virtual void Awake()
        {
            resources = GetComponentInParent<PlayerResources>();
            finisher = GetComponentInParent<FinisherSystem>();
            if (data != null)
            {
                ammo = data.ammoCurrent > 0 ? data.ammoCurrent : data.ammoMax;
                reserve = Mathf.Max(0, data.ammoReserve);
            }
        }

        protected virtual void Update()
        {
            if (cooldown > 0f)
                cooldown -= Time.deltaTime;
            if (reloadTimer > 0f)
            {
                reloadTimer -= Time.deltaTime;
                if (reloadTimer <= 0f)
                    FinishReload();
            }
        }

        public virtual bool CanFire()
        {
            if (data == null || IsReloading || cooldown > 0f || ammo <= 0)
                return false;
            if (finisher != null && finisher.IsPerforming)
                return false;
            if (Cursor.lockState != CursorLockMode.Locked)
                return false;
            return HasResource();
        }

        public virtual void Fire()
        {
            if (!CanFire())
                return;
            if (!SpendResource())
                return;

            ammo--;
            cooldown = data.fireRate;
            float damage = ModifyDamage(data.damage);
            var upgrades = GetComponentInParent<PlayerUpgrades>();
            if (upgrades != null)
                damage *= upgrades.DamageMultiplier;
            if (RageSystem.Instance != null)
                damage *= RageSystem.Instance.DamageScale;
            if (data.isHitscan)
                Hitscan(damage, data.range, Mathf.Max(1, data.pellets), data.spread);
            PlayFireStub();
            OnFire?.Invoke();
            GearPose.Play(this, "Fire", 0.28f);
            var aim = AimSource != null ? AimSource : Camera.main != null ? Camera.main.transform : transform;
            EnemySignals.RaiseGunshot(aim.position, aim.forward);
            AudioManager.Instance?.PlayWeapon(data != null ? data.weaponName : null);
            var muzzle = AimSource != null ? AimSource : Camera.main != null ? Camera.main.transform : null;
            if (muzzle != null)
                FeelVfx.Sparks(muzzle.position + muzzle.forward * 0.8f);
        }

        public virtual void Reload()
        {
            if (data == null || IsReloading || ammo >= data.ammoMax)
                return;
            if (!CanReload())
                return;
            reloadTimer = ReloadDuration;
            GearPose.Play(this, "Reload", ReloadDuration);
            AudioManager.Cue(a => a.Reload, 0.2f, "reload");
            EnemySignals.RaiseReload(transform.position);
        }

        public virtual void AltFire()
        {
        }

        public void AddReserve(int amount)
        {
            reserve = Mathf.Max(0, reserve + amount);
        }

        public void SetAmmo(int magazine, int extra)
        {
            ammo = Mathf.Max(0, magazine);
            reserve = Mathf.Max(0, extra);
        }

        protected virtual float ModifyDamage(float damage) => damage;

        protected virtual bool CanReload() => reserve > 0;

        protected virtual void FinishReload()
        {
            int need = data.ammoMax - ammo;
            int take = Mathf.Min(need, reserve);
            reserve -= take;
            ammo += take;
        }

        protected bool HasResource()
        {
            if (data.resourceCostPerShot <= 0.01f || data.resourceType == WeaponResource.None || resources == null)
                return true;
            return data.resourceType == WeaponResource.Water
                ? resources.Water >= data.resourceCostPerShot
                : resources.Electricity >= data.resourceCostPerShot;
        }

        protected bool SpendResource()
        {
            if (data.resourceCostPerShot <= 0.01f || data.resourceType == WeaponResource.None || resources == null)
                return true;
            if (!HasResource())
                return false;
            if (data.resourceType == WeaponResource.Water)
                resources.SpendWater(data.resourceCostPerShot);
            else
                resources.SpendElectricity(data.resourceCostPerShot);
            return true;
        }

        public static Transform AimSource;

        protected void Hitscan(float damage, float range, int pellets, float spread)
        {
            Transform aim = AimSource != null ? AimSource : Camera.main != null ? Camera.main.transform : null;
            if (aim == null)
                return;
            int mask = ~((1 << 2) | (1 << 5));
            float each = pellets > 1 ? damage / pellets : damage;
            FeelVfx.Muzzle(aim.position + aim.forward * 0.45f);
            for (int i = 0; i < pellets; i++)
            {
                Vector3 dir = aim.forward;
                if (spread > 0.01f)
                    dir = Quaternion.Euler(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-spread, spread), 0f) * dir;
                RaycastHit[] hits = Physics.RaycastAll(aim.position, dir, range, mask, QueryTriggerInteraction.Ignore);
                if (hits.Length == 0)
                {
                    FeelVfx.Tracer(aim.position, aim.position + dir * range, new Color(1f, 0.82f, 0.45f, 0.35f));
                    continue;
                }
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                RaycastHit hit = hits[0];
                float window = hit.distance + 0.4f;
                for (int h = 0; h < hits.Length; h++)
                {
                    if (hits[h].distance > window)
                        break;
                    if (hits[h].collider.GetComponent<BoilerPoint>() != null
                        || hits[h].collider.GetComponent<ShieldCore>() != null)
                    {
                        hit = hits[h];
                        break;
                    }
                }
                IEnemy enemy = hit.collider.GetComponentInParent<EnemyBase>();
                if (enemy == null)
                    enemy = hit.collider.GetComponentInParent<EnemyDummy>();
                if (enemy != null)
                    enemy.TakeDamage(each, hit);
                else
                    hit.collider.GetComponentInParent<Destructible>()?.TakeDamage(each);
                DamagePopup.Spawn(hit.point, each);
                FeelVfx.Tracer(aim.position, hit.point, new Color(1f, 0.82f, 0.45f, 0.9f));
            }
        }

        protected void NotifyFired()
        {
            OnFire?.Invoke();
        }

        protected void PlayFireStub()
        {
            if (data != null && data.fireSound != null)
                AudioSource.PlayClipAtPoint(data.fireSound, transform.position, 0f);
        }
    }
}
