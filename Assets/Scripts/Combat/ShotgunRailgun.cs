using UnityEngine;

namespace Steamblood
{
    public class ShotgunRailgun : WeaponBase
    {
        public static WeaponData CreateData()
        {
            var data = ScriptableObject.CreateInstance<WeaponData>();
            data.weaponName = "Дробовик";
            data.damage = 25f;
            data.fireRate = 0.8f;
            data.ammoMax = 8;
            data.ammoCurrent = 8;
            data.ammoReserve = 16;
            data.reloadTime = 1.8f;
            data.range = 30f;
            data.resourceType = WeaponResource.Electricity;
            data.resourceCostPerShot = 10f;
            data.pellets = 5;
            data.spread = 4.5f;
            data.isHitscan = true;
            return data;
        }

        protected override void Awake()
        {
            if (data == null)
                data = CreateData();
            base.Awake();
        }

        public override void AltFire()
        {
            if (finisher != null && finisher.IsPerforming)
                return;
            if (Cursor.lockState != CursorLockMode.Locked)
                return;
            Transform aim = AimSource != null ? AimSource : Camera.main != null ? Camera.main.transform : null;
            var motor = GetComponentInParent<PlayerMotor>();
            if (aim == null || motor == null)
                return;

            int mask = ~((1 << 2) | (1 << 5));
            if (!Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, 30f, mask, QueryTriggerInteraction.Ignore))
                return;
            motor.PullTo(hit.point, 0.3f);
            GearPose.Play(this, "Hook", 0.3f);
            FeelVfx.Tracer(aim.position, hit.point, new Color(0.45f, 0.95f, 1f, 0.9f));
            FeelVfx.Sparks(hit.point);
        }
    }
}
