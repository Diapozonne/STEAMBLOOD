using UnityEngine;

namespace Steamblood
{
    public class RocketLauncher : WeaponBase
    {
        public bool Smart = true;
        public float smartDamage = 20f;
        public float smartElectricity = 8f;
        public float cassetteDamage = 10f;
        public float cassetteWater = 12f;

        public static WeaponData CreateData()
        {
            var data = ScriptableObject.CreateInstance<WeaponData>();
            data.weaponName = "Ракетница";
            data.damage = 20f;
            data.fireRate = 1f;
            data.ammoMax = 6;
            data.ammoCurrent = 6;
            data.ammoReserve = 12;
            data.reloadTime = 1.8f;
            data.range = 40f;
            data.resourceType = WeaponResource.Electricity;
            data.resourceCostPerShot = 8f;
            data.isHitscan = false;
            return data;
        }

        protected override void Awake()
        {
            if (data == null)
                data = CreateData();
            base.Awake();
        }

        public override void Fire()
        {
            Smart = true;
            data.damage = smartDamage;
            data.resourceType = WeaponResource.Electricity;
            data.resourceCostPerShot = smartElectricity;
            if (!Shoot())
                return;
            var aim = Aim();
            Spawn(aim, aim.forward, smartDamage, true);
            GearPose.Play(this, "Fire", 0.35f);
        }

        public override void AltFire()
        {
            Smart = false;
            data.damage = cassetteDamage;
            data.resourceType = WeaponResource.Water;
            data.resourceCostPerShot = cassetteWater;
            if (!Shoot())
                return;
            var aim = Aim();
            for (int i = 0; i < 4; i++)
            {
                float t = i / 3f - 0.5f;
                Vector3 dir = Quaternion.AngleAxis(t * 28f, aim.up) * aim.forward;
                Spawn(aim, dir, cassetteDamage, false);
            }
            GearPose.Play(this, "Fire", 0.4f);
        }

        bool Shoot()
        {
            if (!CanFire() || !SpendResource())
                return false;
            ammo--;
            cooldown = data.fireRate;
            NotifyFired();
            AudioManager.Instance?.PlayWeapon(WeaponName);
            var aim = Aim();
            if (aim != null)
            {
                FeelVfx.Muzzle(aim.position + aim.forward * 0.6f);
                EnemySignals.RaiseGunshot(aim.position, aim.forward);
            }
            return true;
        }

        static Transform Aim()
        {
            return AimSource != null ? AimSource : Camera.main != null ? Camera.main.transform : null;
        }

        void Spawn(Transform aim, Vector3 direction, float amount, bool homing)
        {
            if (aim == null)
                return;
            float scale = 1f;
            var upgrades = GetComponentInParent<PlayerUpgrades>();
            if (upgrades != null)
                scale *= upgrades.DamageMultiplier;
            if (RageSystem.Instance != null)
                scale *= RageSystem.Instance.DamageScale;
            Vector3 origin = aim.position + aim.forward * 0.8f;
            ImplantShot.Spawn(origin, direction, 18f, amount * scale, homing, false, homing
                ? new Color(0.45f, 0.9f, 1f)
                : new Color(1f, 0.55f, 0.2f));
        }
    }
}
