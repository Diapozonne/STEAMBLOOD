using UnityEngine;

namespace Steamblood
{
    public class SparkDrone : EnemyBase
    {
        public float hoverHeight = 4f;

        protected override void Awake()
        {
            useGravity = false;
            dodgeChance = 0.6f;
            maxHealth = 20f;
            damage = 6f;
            moveSpeed = 7f;
            attackRange = 15f;
            attackCooldown = 1.12f;
            detectionRange = 25f;
            faction = Faction.Cyber;
            finisherWater = 0;
            finisherElectricity = 6;
            base.Awake();
            if (hpFill != null)
                hpFill.color = new Color(1f, 0.85f, 0.3f);
        }

        protected override string BodyPose()
        {
            if (!IsAlive || state == EnemyState.Dead)
                return "Death";
            if (Time.time < poseUntil)
                return poseClip;
            if (state == EnemyState.Attack)
                return "Shoot";
            return "Idle";
        }

        protected override bool DealsContactDamage => false;

        protected override float BodyMultiplier() => 1.5f;

        protected override float DamageMultiplier(RaycastHit hit) => 1.5f;

        protected override Vector3 DesiredMove(Vector3 to, float dist, PlayerMotor player)
        {
            if (player == null || state == EnemyState.Idle || state == EnemyState.Stunned || stun > 0f)
                return Vector3.zero;
            Vector3 horiz = Vector3.zero;
            if (to.sqrMagnitude > 0.001f)
            {
                if (dist > 12f)
                    horiz = to.normalized * moveSpeed;
                else if (dist < 7f)
                    horiz = -to.normalized * moveSpeed;
                Vector3 side = Vector3.Cross(Vector3.up, to.sqrMagnitude > 0.001f ? to.normalized : transform.forward);
                horiz += side * Mathf.Sin(Time.time * 3.4f + transform.position.x) * moveSpeed * 0.7f;
            }
            float dy = (player.transform.position.y + hoverHeight) - transform.position.y;
            return horiz + Vector3.up * Mathf.Clamp(dy * 2f, -moveSpeed, moveSpeed);
        }

        protected override void OnAttack()
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            if (player == null)
                return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Spark";
            go.transform.position = transform.position + transform.forward * 0.45f;
            go.transform.localScale = Vector3.one * 0.18f;
            Strip(go.GetComponent<Collider>());
            Paint(go, new Color(1f, 0.9f, 0.35f), true);
            var bolt = go.AddComponent<SparkBolt>();
            Vector3 aim = player.transform.position + Vector3.up * 1f;
            bolt.Launch(aim - go.transform.position, damage);
        }

        protected override void BuildVisuals()
        {
            if (BlockoutVisual.Attach(transform, "SparkDrone") != null)
            {
                var character = gameObject.AddComponent<CharacterController>();
                character.height = 0.7f;
                character.radius = 0.32f;
                character.center = new Vector3(0f, 0.35f, 0f);
                character.stepOffset = 0.1f;
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            body.transform.localScale = Vector3.one * 0.5f;
            Strip(body.GetComponent<Collider>());
            Paint(body, new Color(0.14f, 0.16f, 0.2f), false);

            Cube("Wing0", new Vector3(0.32f, 0.38f, 0.22f));
            Cube("Wing1", new Vector3(-0.32f, 0.38f, 0.22f));
            Cube("Wing2", new Vector3(0.32f, 0.38f, -0.22f));
            Cube("Wing3", new Vector3(-0.32f, 0.38f, -0.22f));

            var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eye.name = "Led";
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0f, 0.38f, 0.26f);
            eye.transform.localScale = new Vector3(0.1f, 0.1f, 0.06f);
            Strip(eye.GetComponent<Collider>());
            Paint(eye, new Color(1f, 0.95f, 0.45f), true);

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 0.7f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.35f, 0f);
            cc.stepOffset = 0.1f;
        }

        void Cube(string objectName, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(0.16f, 0.05f, 0.22f);
            Strip(go.GetComponent<Collider>());
            Paint(go, new Color(0.15f, 0.85f, 1f), true);
        }

        protected override void SpawnDeath()
        {
            Burst(new Color(1f, 0.9f, 0.4f), 32);
        }
    }
}
