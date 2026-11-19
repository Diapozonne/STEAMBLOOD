using UnityEngine;

namespace Steamblood
{
    public class Discharger : EnemyBase
    {
        public float blastRadius = 5f;
        public float telegraphTime = 1f;
        public float vulnerableTime = 1.5f;

        Transform ring;
        Renderer bodyRenderer;
        LineRenderer arc;
        bool winding;
        float telegraph;
        float vulnerable;

        public bool IsTelegraphing => winding;
        public bool IsVulnerable => vulnerable > 0f;

        protected override void Awake()
        {
            dodgeChance = 0.3f;
            maxHealth = 55f;
            damage = 18f;
            moveSpeed = 4f;
            attackRange = 8f;
            attackCooldown = 2f;
            detectionRange = 16f;
            faction = Faction.Cyber;
            finisherWater = 0;
            finisherElectricity = 18;
            base.Awake();
            if (GetComponent<EnemyCover>() == null)
                gameObject.AddComponent<EnemyCover>();
            if (hpFill != null)
                hpFill.color = new Color(0.45f, 0.85f, 1f);
        }

        protected override bool DealsContactDamage => false;

        protected override bool CanAttack() => !winding && vulnerable <= 0f;

        protected override Vector3 DesiredMove(Vector3 to, float dist, PlayerMotor player)
        {
            if (winding || vulnerable > 0f)
                return Vector3.zero;
            return base.DesiredMove(to, dist, player);
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            if (vulnerable > 0f)
            {
                vulnerable -= dt;
                if (bodyRenderer != null)
                    bodyRenderer.enabled = Mathf.PingPong(Time.time * 8f, 1f) > 0.35f;
            }
            else if (bodyRenderer != null && !bodyRenderer.enabled)
                bodyRenderer.enabled = true;

            if (arc != null)
                arc.enabled = Random.value > 0.45f;

            if (!winding)
                return;

            telegraph -= dt;
            if (ring != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 16f) * 0.04f;
                ring.localScale = new Vector3(blastRadius * 2f * pulse, 0.02f, blastRadius * 2f * pulse);
            }
            if (telegraph > 0f)
                return;

            winding = false;
            if (ring != null)
                ring.gameObject.SetActive(false);
            if (player != null)
            {
                Vector3 flat = player.transform.position - transform.position;
                flat.y = 0f;
                if (flat.magnitude <= blastRadius)
                    DamagePlayer(player.GetComponent<PlayerResources>(), damage);
            }
            vulnerable = vulnerableTime;
            attackTimer = attackCooldown;
            Burst(new Color(0.5f, 0.9f, 1f), 18);
        }

        protected override void OnAttack()
        {
            winding = true;
            telegraph = telegraphTime;
            if (ring != null)
            {
                ring.gameObject.SetActive(true);
                ring.localScale = new Vector3(blastRadius * 2f, 0.02f, blastRadius * 2f);
            }
        }

        protected override void BuildVisuals()
        {
            var model = BlockoutVisual.Attach(transform, "Discharger");
            if (model != null)
            {
                bodyRenderer = model.GetComponentInChildren<Renderer>();
                var telegraph = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                telegraph.name = "Telegraph";
                telegraph.transform.SetParent(transform, false);
                telegraph.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                telegraph.transform.localScale = new Vector3(blastRadius * 2f, 0.02f, blastRadius * 2f);
                Strip(telegraph.GetComponent<Collider>());
                Paint(telegraph, new Color(0.9f, 0.12f, 0.1f), true);
                ring = telegraph.transform;
                telegraph.SetActive(false);

                arc = gameObject.AddComponent<LineRenderer>();
                arc.positionCount = 2;
                arc.startWidth = 0.04f;
                arc.endWidth = 0.04f;
                arc.material = PrototypeAssets.Unlit(new Color(0.5f, 1f, 1f));
                arc.useWorldSpace = true;
                arc.SetPosition(0, transform.position + new Vector3(-0.9f, 1.05f, 0.4f));
                arc.SetPosition(1, transform.position + new Vector3(0.9f, 1.05f, 0.4f));

                var sparkGo = new GameObject("Sparks");
                sparkGo.transform.SetParent(transform, false);
                sparkGo.transform.localPosition = new Vector3(0f, 1.05f, 0.4f);
                var sparkSystem = sparkGo.AddComponent<ParticleSystem>();
                var sparkMain = sparkSystem.main;
                sparkMain.loop = true;
                sparkMain.startLifetime = 0.25f;
                sparkMain.startSpeed = 0.6f;
                sparkMain.startSize = 0.06f;
                sparkMain.startColor = new Color(0.6f, 1f, 1f);
                var sparkEmission = sparkSystem.emission;
                sparkEmission.rateOverTime = 18f;
                sparkSystem.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);

                var character = gameObject.AddComponent<CharacterController>();
                character.height = 1.7f;
                character.radius = 0.42f;
                character.center = new Vector3(0f, 0.85f, 0f);
                character.stepOffset = 0.3f;
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            body.transform.localScale = new Vector3(0.7f, 1.05f, 0.48f);
            Strip(body.GetComponent<Collider>());
            Paint(body, new Color(0.16f, 0.18f, 0.22f), false);
            bodyRenderer = body.GetComponent<Renderer>();

            Arm(-1f);
            Arm(1f);

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Telegraph";
            disc.transform.SetParent(transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            disc.transform.localScale = new Vector3(blastRadius * 2f, 0.02f, blastRadius * 2f);
            Strip(disc.GetComponent<Collider>());
            Paint(disc, new Color(0.9f, 0.12f, 0.1f), true);
            ring = disc.transform;
            disc.SetActive(false);

            arc = gameObject.AddComponent<LineRenderer>();
            arc.positionCount = 2;
            arc.startWidth = 0.04f;
            arc.endWidth = 0.04f;
            arc.material = PrototypeAssets.Unlit(new Color(0.5f, 1f, 1f));
            arc.useWorldSpace = true;
            arc.SetPosition(0, transform.position + new Vector3(-0.9f, 1.05f, 0.4f));
            arc.SetPosition(1, transform.position + new Vector3(0.9f, 1.05f, 0.4f));

            var sparks = new GameObject("Sparks");
            sparks.transform.SetParent(transform, false);
            sparks.transform.localPosition = new Vector3(0f, 1.05f, 0.4f);
            var ps = sparks.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.25f;
            main.startSpeed = 0.6f;
            main.startSize = 0.06f;
            main.startColor = new Color(0.6f, 1f, 1f);
            var emission = ps.emission;
            emission.rateOverTime = 18f;
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.stepOffset = 0.3f;
        }

        void Arm(float side)
        {
            var arm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            arm.name = side < 0f ? "ArmL" : "ArmR";
            arm.transform.SetParent(transform, false);
            arm.transform.localPosition = new Vector3(side * 0.55f, 1.05f, 0.15f);
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            arm.transform.localScale = new Vector3(0.1f, 0.28f, 0.1f);
            Strip(arm.GetComponent<Collider>());
            Paint(arm, new Color(0.2f, 0.24f, 0.28f), false);

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb";
            orb.transform.SetParent(transform, false);
            orb.transform.localPosition = new Vector3(side * 0.9f, 1.05f, 0.4f);
            orb.transform.localScale = Vector3.one * 0.22f;
            Strip(orb.GetComponent<Collider>());
            Paint(orb, new Color(0.35f, 0.95f, 1f), true);
        }

        protected override void SpawnDeath()
        {
            Burst(new Color(0.55f, 0.95f, 1f), 24);
            Burst(new Color(0.8f, 0.9f, 1f), 16);
        }

        protected override void Update()
        {
            base.Update();
            if (arc == null)
                return;
            arc.SetPosition(0, transform.position + new Vector3(-0.9f, 1.05f, 0.4f));
            arc.SetPosition(1, transform.position + new Vector3(0.9f, 1.05f, 0.4f));
        }
    }
}
