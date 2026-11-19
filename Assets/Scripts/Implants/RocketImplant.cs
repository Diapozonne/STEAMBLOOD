using UnityEngine;

namespace Steamblood
{
    public class RocketImplant : ImplantBase
    {
        public float smallDamage = 15f;
        public float smallElectricity = 5f;
        public float smallRate = 0.3f;
        public float clusterDamage = 10f;
        public float clusterWater = 15f;
        public float clusterRate = 1f;
        public float heavyDamage = 25f;
        public int heavyMax = 4;
        public float heatPerShot = 10f;
        public float swarmDamage = 15f;
        public float swarmElectricity = 50f;
        public int swarmCount = 20;

        public int HeavyLeft { get; private set; }
        public override int HeavyAmmo => HeavyLeft;
        public override int HeavyMax => heavyMax;
        public override ImplantKind Kind => ImplantKind.Rockets;
        public override string DisplayName => "Ракеты";
        public override Color Accent => new Color(0.95f, 0.72f, 0.28f);

        float smallGap;
        float clusterGap;

        protected override void Awake()
        {
            base.Awake();
            coolRate = 8f;
            HeavyLeft = heavyMax;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureHand(new Color(0.55f, 0.42f, 0.28f), true);
        }

        protected override void Update()
        {
            if (smallGap > 0f)
                smallGap -= Time.deltaTime;
            if (clusterGap > 0f)
                clusterGap -= Time.deltaTime;
            base.Update();
        }

        public override bool Fire()
        {
            if (input == null || !Holstered())
                return false;
            bool fire = input.FirePressed || input.FireHeld;
            bool alt = input.AltFirePressed || input.AltFireHeld;
            if (fire)
                BlockedFire = true;
            if (alt)
                BlockedAlt = true;
            if (Busy())
                return false;
            if (fire && input.FirePressed && input.HeavyHeld && HeavyLeft > 0)
                return Heavy();
            if (fire && smallGap <= 0f)
                return Small();
            if (alt && clusterGap <= 0f)
                return Cluster();
            return false;
        }

        public override bool UseUltimate()
        {
            if (Busy() || UltimateCooldown > 0f || !SpendElectricity(swarmElectricity))
                return false;
            BeginUltimate();
            GearPose.Play(this, "Ultimate_Rocket", 0.6f);
            int fired = Fan(swarmCount, swarmDamage, true, 86f, 16f);
            if (fired > 0)
                AddHeat(heatPerShot);
            Muzzle();
            return fired > 0;
        }

        public bool Small()
        {
            if (Busy() || smallGap > 0f || !SpendElectricity(smallElectricity))
                return false;
            smallGap = smallRate;
            Fan(1, smallDamage, true, 0f, 22f);
            AddHeat(heatPerShot);
            GearPose.Play(this, "Attack_Rocket", 0.22f);
            Muzzle();
            return true;
        }

        public bool Cluster()
        {
            if (Busy() || clusterGap > 0f || !SpendWater(clusterWater))
                return false;
            clusterGap = clusterRate;
            Fan(4, clusterDamage, false, 32f, 18f);
            AddHeat(heatPerShot);
            GearPose.Play(this, "Attack_Rocket", 0.35f);
            Muzzle();
            return true;
        }

        public bool Heavy()
        {
            if (Busy() || HeavyLeft <= 0)
                return false;
            HeavyLeft--;
            smallGap = smallRate;
            Fan(4, heavyDamage, true, 16f, 20f);
            AddHeat(heatPerShot);
            GearPose.Play(this, "Attack_Rocket", 0.4f);
            Muzzle();
            return true;
        }

        protected override void Overheat()
        {
            base.Overheat();
            GearPose.Play(this, "Overheat", lockoutTime);
            Vent(new Color(0.85f, 0.88f, 0.9f));
        }

        int Fan(int count, float amount, bool homing, float spread, float speed)
        {
            var aim = AimCamera(this);
            Vector3 forward = aim.forward;
            Vector3 origin = aim.position + forward * 0.85f + aim.right * 0.22f;
            AudioManager.Cue(a => a.Rocket, 0.12f, "rocket");
            FeelVfx.Sparks(origin);
            Color tint = chips != null && chips.Active != null ? chips.Active.color : Accent;
            int fired = 0;
            for (int i = 0; i < count; i++)
            {
                float t = count <= 1 ? 0f : i / (float)(count - 1) - 0.5f;
                Vector3 dir = Quaternion.AngleAxis(t * spread, aim.up) * forward;
                ImplantShot.Spawn(origin, dir, speed, amount, homing, usesChips, tint);
                fired++;
            }
            return fired;
        }
    }
}
