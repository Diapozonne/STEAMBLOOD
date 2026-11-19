using UnityEngine;

namespace Steamblood
{
    public class HybridSeam : MonoBehaviour
    {
    }

    public class HybridEnemy : EnemyBase
    {
        public bool Summoned;

        protected override int DeathPoints => Summoned ? 0 : 1;

        protected override void Awake()
        {
            dodgeChance = 0.5f;
            maxHealth = 90f;
            damage = 10f;
            moveSpeed = 5f;
            attackRange = 10f;
            attackCooldown = 1f;
            detectionRange = 25f;
            faction = Faction.Almight;
            finisherWater = 10;
            finisherElectricity = 10;
            base.Awake();
            if (GetComponent<EnemyCover>() == null)
                gameObject.AddComponent<EnemyCover>();
        }

        protected override bool DealsContactDamage => false;

        protected override float DamageMultiplier(RaycastHit hit)
        {
            if (hit.collider != null && hit.collider.GetComponent<HybridSeam>() != null)
                return 1.5f;
            return 1f;
        }

        bool rangedShot;
        protected override string AttackPose => rangedShot ? "Shoot" : "Attack";

        protected override void OnAttack()
        {
            if (Target == null)
                return;
            float dist = Vector3.Distance(transform.position, Target.position);
            rangedShot = dist > 3.6f;
            if (!rangedShot)
            {
                HurtTarget(Target, 15f);
                return;
            }
            Vector3 origin = transform.position + Vector3.up * 1.3f + transform.forward * 0.6f;
            Vector3 dir = Target.position + Vector3.up * 1f - origin;
            HybridBolt.Spawn(origin, dir, damage);
        }

        protected override void SpawnDeath()
        {
            Burst(new Color(0.9f, 0.45f, 0.15f), 16);
            Burst(new Color(0.3f, 0.9f, 1f), 12);
        }

        protected override void BuildVisuals()
        {
            var worn = BlockoutVisual.Attach(transform, "HybridEnemy");
            if (worn != null)
            {
                var seamPart = BlockoutVisual.Part(worn.transform, "Seam");
                if (seamPart != null)
                {
                    BlockoutVisual.Mark(seamPart);
                    seamPart.gameObject.AddComponent<HybridSeam>();
                }
                var castBody = gameObject.AddComponent<CharacterController>();
                castBody.height = 1.8f;
                castBody.radius = 0.4f;
                castBody.center = new Vector3(0f, 0.9f, 0f);
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            Strip(body.GetComponent<Collider>());
            Paint(body, new Color(0.55f, 0.36f, 0.2f), false);

            var seam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seam.name = "Seam";
            seam.transform.SetParent(transform, false);
            seam.transform.localPosition = new Vector3(0f, 1.25f, 0.48f);
            seam.transform.localScale = new Vector3(0.55f, 0.12f, 0.16f);
            seam.AddComponent<HybridSeam>();
            Paint(seam, new Color(0.95f, 0.9f, 0.7f), true);

            var neon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            neon.name = "NeonLine";
            neon.transform.SetParent(transform, false);
            neon.transform.localPosition = new Vector3(0.28f, 1.15f, 0.2f);
            neon.transform.localScale = new Vector3(0.06f, 0.7f, 0.06f);
            Strip(neon.GetComponent<Collider>());
            Paint(neon, new Color(0.25f, 0.95f, 1f), true);

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);
        }
    }

    public class HybridBolt : MonoBehaviour
    {
        Vector3 velocity;
        float damage = 12f;
        float life = 2.2f;

        public static void Spawn(Vector3 origin, Vector3 direction, float damage)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "HybridBolt";
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * 0.18f;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);
            EnemyBase.Paint(go, new Color(1f, 0.55f, 0.85f), true);
            var bolt = go.AddComponent<HybridBolt>();
            bolt.damage = damage;
            bolt.velocity = direction.normalized * 16f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            float step = velocity.magnitude * dt;
            int mask = ~((1 << 5));
            if (step > 0.01f && Physics.SphereCast(transform.position, 0.12f, velocity.normalized, out var hit, step, mask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<HybridEnemy>() == null)
                {
                    var motor = hit.collider.GetComponentInParent<PlayerMotor>();
                    if (motor != null)
                        EnemyBase.DamagePlayer(motor.GetComponent<PlayerResources>(), damage);
                    var ally = hit.collider.GetComponentInParent<AllyHybrid>();
                    if (ally != null)
                        ally.Hurt(damage);
                    var enemy = hit.collider.GetComponentInParent<EnemyBase>();
                    if (enemy != null && enemy.faction != Faction.Almight)
                        enemy.TakeDamage(damage);
                }
                Destroy(gameObject);
                return;
            }
            transform.position += velocity * dt;
        }
    }
}
