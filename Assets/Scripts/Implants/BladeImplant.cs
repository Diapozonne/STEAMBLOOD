using UnityEngine;

namespace Steamblood
{
    public class BladeImplant : ImplantBase
    {
        public float throwDamage = 20f;
        public float throwWater = 8f;
        public float throwRate = 0.4f;
        public float throwRange = 15f;
        public float ultimateWater = 25f;

        public override bool TracksHeat => false;
        public override bool ShowHeat => false;
        public override ImplantKind Kind => ImplantKind.Blades;
        public override string DisplayName => "Клинки";
        public override Color Accent => new Color(0.35f, 0.95f, 1f);

        float gap;

        protected override void Awake()
        {
            base.Awake();
            usesChips = false;
            damageType = ChipDamageType.Physical;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureHand(new Color(0.25f, 0.7f, 0.78f), false);
        }

        protected override void Update()
        {
            if (gap > 0f)
                gap -= Time.deltaTime;
            base.Update();
        }

        public override bool Fire()
        {
            if (input == null || !Holstered())
                return false;
            if (input.FirePressed || input.FireHeld)
                BlockedFire = true;
            if (Busy() || gap > 0f)
                return false;
            if (!(input.FirePressed || input.FireHeld))
                return false;
            return Throw(0f, throwWater);
        }

        public override bool UseUltimate()
        {
            if (Busy() || UltimateCooldown > 0f || !SpendWater(ultimateWater))
                return false;
            BeginUltimate();
            GearPose.Play(this, "Ultimate_Blade", 0.4f);
            Throw(-22f, 0f);
            Throw(0f, 0f);
            Throw(22f, 0f);
            Muzzle();
            return true;
        }

        public bool Throw(float yaw, float waterCost)
        {
            if (Busy())
                return false;
            if (waterCost > 0f && !SpendWater(waterCost))
                return false;
            if (waterCost > 0f)
                gap = throwRate;
            var aim = AimCamera(this);
            Vector3 dir = Quaternion.AngleAxis(yaw, aim.up) * aim.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f)
                dir = aim.forward;
            dir.Normalize();
            Vector3 origin = aim.position + dir * 0.9f;
            var blade = ThrownBlade.Spawn(origin, dir, transform, throwDamage);
            if (waterCost > 0f)
                GearPose.Play(this, "Attack_Blade", 0.3f);
            AudioManager.Cue(a => a.Blade, 0.12f, "blade");
            blade.range = throwRange;
            Muzzle();
            return true;
        }
    }
}
