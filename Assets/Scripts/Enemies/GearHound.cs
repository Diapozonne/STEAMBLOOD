using UnityEngine;

namespace Steamblood
{
    public class GearHound : EnemyBase
    {
        public bool airborne;
        float leapTimer;

        protected override void Awake()
        {
            dodgeChance = 0f;
            maxHealth = 25f;
            damage = 6f;
            moveSpeed = 8f;
            attackRange = 1.5f;
            attackCooldown = 0.92f;
            detectionRange = 16f;
            finisherWater = 6;
            base.Awake();
        }

        protected override void BuildVisuals()
        {
            if (BlockoutVisual.Attach(transform, "GearHound") != null)
            {
                var character = gameObject.AddComponent<CharacterController>();
                character.height = 0.9f;
                character.radius = 0.4f;
                character.center = new Vector3(0f, 0.45f, 0f);
                character.stepOffset = 0.25f;
                return;
            }

            Cube("Body", new Vector3(0f, 0.55f, 0f), new Vector3(0.7f, 0.38f, 1.05f), new Color(0.42f, 0.3f, 0.18f), false);
            Cube("Gear", new Vector3(0f, 0.82f, -0.15f), new Vector3(0.28f, 0.28f, 0.08f), new Color(1f, 0.62f, 0.2f), true);
            Cube("Gear2", new Vector3(0.18f, 0.7f, -0.2f), new Vector3(0.16f, 0.16f, 0.06f), new Color(1f, 0.45f, 0.15f), true);
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -0.22f : 0.22f;
                float z = i % 2 == 0 ? 0.32f : -0.32f;
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leg.name = "Leg" + i;
                leg.transform.SetParent(transform, false);
                leg.transform.localPosition = new Vector3(x, 0.22f, z);
                leg.transform.localScale = new Vector3(0.1f, 0.22f, 0.1f);
                var col = leg.GetComponent<Collider>();
                if (col != null)
                    Strip(col);
                Paint(leg, new Color(0.35f, 0.24f, 0.14f), false);
            }

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 0.9f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.45f, 0f);
            cc.stepOffset = 0.25f;
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            if (leapTimer > 0f)
                leapTimer -= dt;
            if (airborne && controller != null && controller.isGrounded && vertical <= 0.1f)
                airborne = false;
            if (!airborne && leapTimer <= 0f && dist < 7f && dist > attackRange && state == EnemyState.Chase)
            {
                vertical = 7.5f;
                airborne = true;
                leapTimer = 1.3f;
            }
        }

        protected override string BodyPose()
        {
            if (airborne && IsAlive && state != EnemyState.Dead)
                return "Jump";
            return base.BodyPose();
        }

        protected override float DamageMultiplier(RaycastHit hit) => airborne ? 1.5f : 1f;

        protected override float BodyMultiplier() => airborne ? 1.5f : 1f;

        protected override void SpawnDeath()
        {
            Burst(new Color(1f, 0.75f, 0.35f), 22);
        }

        void Cube(string objectName, Vector3 pos, Vector3 scale, Color color, bool glow)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Strip(col);
            Paint(go, color, glow);
        }
    }
}
