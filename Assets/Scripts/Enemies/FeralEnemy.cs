using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    public class FeralEnemy : EnemyBase
    {
        public override bool CanFinish => false;

        Renderer liveEye;
        protected virtual string CastModel => "FeralEnemy";
        float jerkLeft;
        float idleLeft = 0.5f;
        Vector3 jerkDir;
        float convulse = 1f;
        bool convulsed;
        bool exploded;
        Vector3 deathAnchor;

        protected override string IdlePose => "Twitch";
        protected override string BodyPose()
        {
            if (!IsAlive || state == EnemyState.Dead)
                return "Death";
            if (state == EnemyState.Attack)
                return "Attack";
            return "Twitch";
        }

        protected override int DeathPoints => 1;
        protected override float CorpseTime => 2.6f;
        protected override bool DealsContactDamage => false;

        protected override void Awake()
        {
            dodgeChance = 0f;
            maxHealth = 35f;
            damage = 6f;
            moveSpeed = 2f;
            attackRange = 2f;
            attackCooldown = 1.2f;
            detectionRange = 15f;
            faction = Faction.Feral;
            finisherWater = 0;
            finisherElectricity = 0;
            base.Awake();
            if (hpFill != null)
                hpFill.color = new Color(0.75f, 0.55f, 0.35f);
        }

        protected override void OnRestored()
        {
            convulse = 1f;
            convulsed = false;
            exploded = false;
            jerkLeft = 0f;
            idleLeft = 0.5f;
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(true);
        }

        protected override Vector3 DesiredMove(Vector3 to, float dist, PlayerMotor player)
        {
            if (jerkLeft > 0f)
                return jerkDir * (moveSpeed * 4.5f);
            return Vector3.zero;
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            if (jerkLeft > 0f)
            {
                jerkLeft -= dt;
                return;
            }
            idleLeft -= dt;
            if (idleLeft > 0f)
                return;
            idleLeft = 0.5f;
            jerkLeft = 0.3f;
            Vector3 aim = to.sqrMagnitude > 0.01f ? to.normalized : new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            if (Random.value < 0.45f)
                aim = Quaternion.Euler(0f, Random.Range(-80f, 80f), 0f) * aim;
            aim.y = 0f;
            jerkDir = aim.sqrMagnitude > 0.001f ? aim.normalized : transform.forward;
        }

        protected override void OnAttack()
        {
            BlastAround(2f, damage);
        }

        protected void BlastAround(float radius, float amount)
        {
            var hits = Physics.OverlapSphere(transform.position + Vector3.up * 0.8f, radius, ~0, QueryTriggerInteraction.Ignore);
            var hurt = new List<EnemyBase>();
            bool playerHit = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var enemy = hits[i].GetComponentInParent<EnemyBase>();
                if (enemy != null && enemy != this && enemy.IsAlive && !hurt.Contains(enemy))
                {
                    hurt.Add(enemy);
                    enemy.TakeDamage(amount);
                }
                var motor = hits[i].GetComponentInParent<PlayerMotor>();
                if (motor != null && !playerHit)
                {
                    playerHit = true;
                    DamagePlayer(motor.GetComponent<PlayerResources>(), amount);
                }
            }
        }

        protected override void Update()
        {
            base.Update();
            if (liveEye == null || state == EnemyState.Dead)
                return;
            liveEye.enabled = Mathf.PingPong(Time.time * 7f, 1f) > 0.35f;
        }

        protected override void TickDead()
        {
            if (!convulsed)
            {
                convulsed = true;
                deathAnchor = transform.position;
            }
            convulse -= Time.deltaTime;
            if (convulse > 0f)
            {
                float x = Mathf.Sin(Time.time * 46f) * 0.1f;
                float z = Mathf.Cos(Time.time * 33f) * 0.06f;
                transform.position = deathAnchor + new Vector3(x, 0f, z);
                return;
            }
            if (!exploded)
            {
                exploded = true;
                Burst(new Color(1f, 0.55f, 0.25f), 28);
                Burst(new Color(0.45f, 0.9f, 1f), 22);
            }
            transform.position += Vector3.down * Time.deltaTime * 0.35f;
        }

        protected override void OnDied()
        {
            var resources = FindAnyObjectByType<PlayerResources>();
            if (resources == null)
                return;
            resources.AddWater(5f);
            resources.AddElectricity(5f);
        }

        protected override void SpawnDeath()
        {
        }

        protected override void BuildVisuals()
        {
            var worn = BlockoutVisual.Attach(transform, CastModel);
            if (worn != null)
            {
                var eye = BlockoutVisual.Part(worn.transform, "EyeLive");
                if (eye != null)
                    liveEye = eye.GetComponent<Renderer>();
                BlockoutVisual.Puff(transform, new Vector3(0.08f, 1.15f, 0.16f), new Color(0.85f, 0.7f, 0.55f, 0.65f), 8f);
                var castBody = gameObject.AddComponent<CharacterController>();
                castBody.height = 1.7f;
                castBody.radius = 0.38f;
                castBody.center = new Vector3(0f, 0.85f, 0f);
                castBody.stepOffset = 0.25f;
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localRotation = Quaternion.Euler(0f, 12f, 8f);
            body.transform.localScale = new Vector3(0.62f, 0.78f, 0.55f);
            Strip(body.GetComponent<Collider>());
            Paint(body, new Color(0.32f, 0.26f, 0.22f), false);

            Wire("WireA", new Vector3(0.22f, 1.15f, 0.2f), new Vector3(18f, 0f, 40f));
            Wire("WireB", new Vector3(-0.2f, 1.05f, -0.1f), new Vector3(-30f, 20f, 10f));
            Wire("WireC", new Vector3(0.05f, 1.35f, -0.18f), new Vector3(50f, -15f, 25f));

            liveEye = Eye("EyeLive", -0.1f, new Color(1f, 0.82f, 0.35f), true);
            Eye("EyeDead", 0.12f, new Color(0.08f, 0.07f, 0.07f), false);

            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            board.transform.SetParent(transform, false);
            board.transform.localPosition = new Vector3(0.02f, 1.62f, 0.02f);
            board.transform.localRotation = Quaternion.Euler(18f, 20f, -8f);
            board.transform.localScale = new Vector3(0.28f, 0.06f, 0.22f);
            Strip(board.GetComponent<Collider>());
            Paint(board, new Color(0.95f, 0.45f, 0.15f), true);

            var steamGo = new GameObject("Cracks");
            steamGo.transform.SetParent(transform, false);
            steamGo.transform.localPosition = new Vector3(0.1f, 1.05f, 0.22f);
            var steam = steamGo.AddComponent<ParticleSystem>();
            var main = steam.main;
            main.loop = true;
            main.startLifetime = 0.7f;
            main.startSpeed = 0.45f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.85f, 0.7f, 0.55f, 0.7f);
            var emission = steam.emission;
            emission.rateOverTime = 10f;
            steam.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.stepOffset = 0.25f;
        }

        void Wire(string objectName, Vector3 pos, Vector3 euler)
        {
            var wire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wire.name = objectName;
            wire.transform.SetParent(transform, false);
            wire.transform.localPosition = pos;
            wire.transform.localRotation = Quaternion.Euler(euler);
            wire.transform.localScale = new Vector3(0.04f, 0.28f, 0.04f);
            Strip(wire.GetComponent<Collider>());
            Paint(wire, new Color(0.15f, 0.55f, 0.62f), true);
        }

        Renderer Eye(string objectName, float x, Color color, bool glow)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eye.name = objectName;
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(x, 1.42f, 0.22f);
            eye.transform.localScale = new Vector3(0.1f, 0.08f, 0.06f);
            Strip(eye.GetComponent<Collider>());
            return Paint(eye, color, glow);
        }
    }
}
