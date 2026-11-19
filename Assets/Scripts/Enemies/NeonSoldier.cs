using UnityEngine;

namespace Steamblood
{
    public class NeonSoldier : EnemyBase
    {
        public float keepDistance = 15f;
        public int shotsBeforeVent = 5;
        public float ventDuration = 1.5f;

        Transform barrel;
        LineRenderer beam;
        float ventTimer;
        float beamTimer;
        int shots;

        public bool Venting => ventTimer > 0f;

        protected override void Awake()
        {
            dodgeChance = 0.4f;
            maxHealth = 60f;
            damage = 10f;
            moveSpeed = 4.5f;
            attackRange = 25f;
            attackCooldown = 1.2f;
            detectionRange = 24f;
            faction = Faction.Cyber;
            finisherWater = 0;
            finisherElectricity = 24;
            base.Awake();
            if (GetComponent<EnemyCover>() == null)
                gameObject.AddComponent<EnemyCover>();
            if (hpFill != null)
                hpFill.color = new Color(0.25f, 0.9f, 1f);
        }

        protected override string AttackPose => "Shoot";
        protected override bool DealsContactDamage => false;

        protected override bool CanAttack() => ventTimer <= 0f;

        protected override Vector3 DesiredMove(Vector3 to, float dist, PlayerMotor player)
        {
            if (to.sqrMagnitude < 0.001f || state == EnemyState.Idle || state == EnemyState.Stunned || stun > 0f)
                return Vector3.zero;
            float hold = Target != null && Target.GetComponent<PlayerMotor>() == null ? 1.6f : keepDistance;
            if (dist < hold)
                return -to.normalized * moveSpeed;
            if (dist > attackRange)
                return to.normalized * moveSpeed;
            return Vector3.zero;
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            if (ventTimer > 0f)
            {
                ventTimer -= dt;
                if (ventTimer <= 0f)
                    TintBarrel(false);
            }
            if (beamTimer > 0f)
            {
                beamTimer -= dt;
                if (beam != null && beamTimer <= 0f)
                    beam.enabled = false;
            }
        }

        protected override void OnAttack()
        {
            if (ventTimer > 0f)
                return;
            FireLaser();
            shots++;
            if (shots >= shotsBeforeVent)
            {
                shots = 0;
                ventTimer = ventDuration;
                TintBarrel(true);
            }
        }

        void FireLaser()
        {
            Vector3 origin = barrel != null ? barrel.position : transform.position + Vector3.up * 1.3f;
            origin += transform.forward * 0.35f;
            Transform aim = Target;
            if (aim == null)
            {
                var player = FindAnyObjectByType<PlayerMotor>();
                if (player != null)
                    aim = player.transform;
            }
            Vector3 aimPoint = aim != null ? aim.position + Vector3.up * 1.2f : origin + transform.forward * attackRange;
            Vector3 delta = aimPoint - origin;
            float range = Mathf.Max(0.5f, delta.magnitude);
            Vector3 dir = delta.sqrMagnitude > 0.001f ? delta.normalized : transform.forward;
            int mask = ~(1 << 5);
            Vector3 end = origin + dir * range;
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, range, mask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                var enemy = hits[i].collider.GetComponentInParent<EnemyBase>();
                if (enemy == this)
                    continue;
                end = hits[i].point;
                if (enemy != null && enemy.IsAlive)
                    enemy.TakeDamage(damage);
                else
                {
                    var motor = hits[i].collider.GetComponentInParent<PlayerMotor>();
                    if (motor != null)
                        DamagePlayer(motor.GetComponent<PlayerResources>(), damage);
                }
                break;
            }
            ShowBeam(origin, end);
        }

        void ShowBeam(Vector3 from, Vector3 to)
        {
            if (beam == null)
                return;
            beam.enabled = true;
            beam.SetPosition(0, from);
            beam.SetPosition(1, to);
            beamTimer = 0.1f;
        }

        void TintBarrel(bool hot)
        {
            if (barrel == null)
                return;
            Paint(barrel.gameObject, hot ? new Color(1f, 0.16f, 0.12f) : new Color(0.2f, 0.95f, 1f), true);
        }

        protected override void BuildVisuals()
        {
            if (BlockoutVisual.Attach(transform, "NeonSoldier") != null)
            {
                beam = gameObject.AddComponent<LineRenderer>();
                beam.positionCount = 2;
                beam.startWidth = 0.035f;
                beam.endWidth = 0.02f;
                beam.material = PrototypeAssets.Unlit(new Color(0.4f, 1f, 1f));
                beam.enabled = false;
                beam.useWorldSpace = true;
                var character = gameObject.AddComponent<CharacterController>();
                character.height = 1.85f;
                character.radius = 0.34f;
                character.center = new Vector3(0f, 0.95f, 0f);
                character.stepOffset = 0.3f;
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.62f, 0.85f, 0.62f);
            Strip(body.GetComponent<Collider>());
            Paint(body, new Color(0.12f, 0.14f, 0.18f), false);

            Line(new Vector3(0f, 1.15f, 0.28f), new Vector3(0.04f, 0.7f, 0.04f), new Color(0.15f, 0.95f, 1f));
            Line(new Vector3(-0.22f, 1.05f, 0.22f), new Vector3(0.035f, 0.55f, 0.035f), new Color(1f, 0.15f, 0.75f));
            Line(new Vector3(0.22f, 0.9f, 0.22f), new Vector3(0.035f, 0.4f, 0.035f), new Color(0.2f, 0.8f, 1f));

            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Head";
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.72f, 0.05f);
            head.transform.localScale = new Vector3(0.32f, 0.28f, 0.28f);
            Strip(head.GetComponent<Collider>());
            Paint(head, new Color(0.1f, 0.12f, 0.16f), false);

            var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eye.name = "Led";
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0f, 1.74f, 0.2f);
            eye.transform.localScale = new Vector3(0.16f, 0.06f, 0.04f);
            Strip(eye.GetComponent<Collider>());
            Paint(eye, new Color(0.3f, 1f, 1f), true);

            var gun = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gun.name = "Barrel";
            gun.transform.SetParent(transform, false);
            gun.transform.localPosition = new Vector3(0.28f, 1.2f, 0.55f);
            gun.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            gun.transform.localScale = new Vector3(0.06f, 0.28f, 0.06f);
            Strip(gun.GetComponent<Collider>());
            Paint(gun, new Color(0.2f, 0.95f, 1f), true);
            barrel = gun.transform;

            beam = gameObject.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.startWidth = 0.035f;
            beam.endWidth = 0.02f;
            beam.material = PrototypeAssets.Unlit(new Color(0.4f, 1f, 1f));
            beam.enabled = false;
            beam.useWorldSpace = true;

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.stepOffset = 0.3f;
        }

        void Line(Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Neon";
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Strip(go.GetComponent<Collider>());
            Paint(go, color, true);
        }

        protected override void SpawnDeath()
        {
            Burst(new Color(0.4f, 0.95f, 1f), 28);
            Burst(new Color(1f, 0.2f, 0.8f), 12);
        }
    }
}
