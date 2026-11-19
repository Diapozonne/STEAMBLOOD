using UnityEngine;

namespace Steamblood
{
    public class FistImplant : ImplantBase
    {
        public bool unlocked = true;
        public float attackRange = 2.5f;
        public float punchDamage = 30f;
        public float punchWater = 10f;
        public float heatPerPunch = 15f;
        public float explosionRadius = 5f;
        public float explosionDamage = 50f;
        public float ultimateDamage = 60f;
        public float ultimateRadius = 6f;
        public float ultimateWater = 30f;

        public override ImplantKind Kind => ImplantKind.Fists;
        public override string DisplayName => "Кулаки";
        public override Color Accent => new Color(0.9f, 0.55f, 0.22f);

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureKnuckle(new Color(0.72f, 0.48f, 0.22f));
        }

        public override bool Fire()
        {
            if (!unlocked || input == null || !input.FirePressed || !Holstered())
                return false;
            if (!TryStrike())
                return false;
            BlockedFire = true;
            return true;
        }

        public override bool UseUltimate()
        {
            if (!unlocked || Busy() || UltimateCooldown > 0f || !SpendWater(ultimateWater))
                return false;
            BeginUltimate();
            GearPose.Play(this, "Ultimate_Fist", 0.45f);
            Blast(ultimateRadius, ultimateDamage, false);
            Disc(new Color(0.85f, 0.55f, 0.2f), ultimateRadius);
            return true;
        }

        public bool TryStrike()
        {
            if (!unlocked || Busy() || !SpendWater(punchWater))
                return false;
            var target = Nearest(attackRange);
            if (target == null)
            {
                if (PunchProp())
                    return true;
                resources.AddWater(punchWater);
                return false;
            }
            Deal(target, punchDamage, true);
            AddHeat(heatPerPunch);
            GearPose.Play(this, "Attack_Fist", 0.28f);
            AudioManager.Cue(a => a.Punch);
            FeelVfx.Sparks(target.transform.position + Vector3.up);
            return true;
        }

        protected override void Overheat()
        {
            base.Overheat();
            Blast(explosionRadius, explosionDamage, false);
            Vent(new Color(1f, 0.55f, 0.2f));
            Disc(new Color(1f, 0.45f, 0.15f), explosionRadius);
        }

        bool PunchProp()
        {
            var aim = AimCamera(this);
            int mask = ~((1 << 2) | (1 << 5));
            if (!Physics.SphereCast(aim.position, 0.25f, aim.forward, out var hit, attackRange, mask, QueryTriggerInteraction.Ignore))
                return false;
            var prop = hit.collider.GetComponentInParent<Destructible>();
            if (prop == null)
                return false;
            prop.TakeDamage(punchDamage);
            AddHeat(heatPerPunch);
            GearPose.Play(this, "Attack_Fist", 0.28f);
            AudioManager.Cue(a => a.Punch);
            FeelVfx.Sparks(hit.point);
            return true;
        }

        EnemyBase Nearest(float range)
        {
            EnemyBase best = null;
            float bestDist = range;
            foreach (var enemy in FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude))
            {
                if (enemy == null || !enemy.IsAlive)
                    continue;
                Vector3 to = enemy.transform.position - transform.position;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist > bestDist || to.sqrMagnitude < 0.01f)
                    continue;
                var aim = AimCamera(this);
                if (Vector3.Dot(aim.forward, to.normalized) < 0.25f)
                    continue;
                if (dist <= bestDist)
                {
                    bestDist = dist;
                    best = enemy;
                }
            }
            return best;
        }

        void Disc(Color color, float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "SteamBurst";
            go.transform.position = transform.position + Vector3.up * 0.05f;
            go.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            StripCollider(go);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(color);
            Destroy(go, 0.35f);
        }
    }
}
