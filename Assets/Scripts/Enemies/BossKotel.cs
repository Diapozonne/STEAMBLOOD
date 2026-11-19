using UnityEngine;

namespace Steamblood
{
    public class BossKotel : EnemyBase, IBoss
    {
        public string BossTitle => "КОТЁЛ";
        public int Phase
        {
            get
            {
                float t = currentHealth / Mathf.Max(1f, maxHealth);
                if (t > 0.66f)
                    return 1;
                if (t > 0.33f)
                    return 2;
                return 3;
            }
        }
        public Color PhaseColor => Phase == 1
            ? new Color(1f, 0.45f, 0.12f)
            : Phase == 2 ? new Color(1f, 0.14f, 0.08f) : new Color(1f, 0.96f, 0.92f);
        public float HealthFraction => currentHealth / Mathf.Max(1f, maxHealth);
        public int Dashes { get; private set; }
        public int AoECount { get; private set; }
        public bool Dashing => dashLeft > 0f;

        Renderer boilerRenderer;
        Renderer eyeL;
        Renderer eyeR;
        ParticleSystem steam;
        int shownPhase;
        float aoeCd = 1.4f;
        float dashCd = 0.35f;
        float dashLeft;
        bool dashHit;
        Vector3 dashDir;

        protected override int DeathPoints => 0;

        protected override void Awake()
        {
            maxHealth = 450f;
            damage = 20f;
            moveSpeed = 2f;
            attackRange = 4f;
            attackCooldown = 2f;
            detectionRange = 40f;
            faction = Faction.Steam;
            finisherWater = 0;
            finisherElectricity = 0;
            base.Awake();
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(false);
        }

        protected override void OnRestored()
        {
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(false);
            dashLeft = 0f;
            dashHit = false;
            dashCd = 0.35f;
            aoeCd = 1.4f;
            shownPhase = 0;
            Dashes = 0;
            AoECount = 0;
        }

        protected override bool CanAttack() => dashLeft <= 0f;

        protected override void Update()
        {
            moveSpeed = Phase == 2 ? 3.3f : Phase >= 3 ? 1.15f : 2f;
            base.Update();
            RefreshLook();
        }

        protected override Vector3 DesiredMove(Vector3 to, float dist, PlayerMotor player)
        {
            if (dashLeft > 0f)
                return dashDir * 14f;
            return base.DesiredMove(to, dist, player);
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            if (Phase == 2)
            {
                dashCd -= dt;
                if (dashLeft <= 0f && dashCd <= 0f && dist > 3.2f && dist < 16f && to.sqrMagnitude > 0.001f)
                {
                    dashLeft = 0.42f;
                    dashCd = 5f;
                    dashHit = false;
                    dashDir = to.normalized;
                    Dashes++;
                }
            }

            if (dashLeft > 0f)
            {
                dashLeft -= dt;
                if (!dashHit && dist <= 2.5f)
                {
                    dashHit = true;
                    DamagePlayer(player != null ? player.GetComponent<PlayerResources>() : null, 15f);
                }
            }

            aoeCd -= dt;
            if (Phase != shownPhase && Phase == 3)
                aoeCd = Mathf.Min(aoeCd, 0.55f);
            if (aoeCd > 0f || dist > 18f)
                return;
            aoeCd = Phase >= 3 ? 3f : Phase == 2 ? 4f : 6.5f;
            AoECount++;
            Vector3 spot = player != null ? player.transform.position : transform.position;
            spot.y = 0.04f;
            GroundTelegraph.Spawn(spot, 6f, 1.5f, 20f, new Color(1f, 0.42f, 0.08f));
        }

        protected override float DamageMultiplier(RaycastHit hit)
        {
            if (hit.collider != null && hit.collider.GetComponent<BoilerPoint>() != null)
                return 2f;
            return 1f;
        }

        void RefreshLook()
        {
            if (steam != null)
            {
                var emission = steam.emission;
                emission.rateOverTime = Phase >= 3 ? 46f : Phase == 2 ? 22f : 12f;
            }
            if (shownPhase == Phase)
                return;
            int previous = shownPhase;
            shownPhase = Phase;
            if (previous > 0)
                FlashPose("PhaseChange", 0.8f);
            Color color = PhaseColor;
            if (boilerRenderer != null)
                Paint(boilerRenderer.gameObject, color, true);
            if (eyeL != null)
                Paint(eyeL.gameObject, color, true);
            if (eyeR != null)
                Paint(eyeR.gameObject, color, true);
        }

        protected override void OnDied()
        {
            var resources = FindAnyObjectByType<PlayerResources>();
            if (resources != null)
                resources.AddWater(50f);
        }

        protected override void SpawnDeath()
        {
            Burst(new Color(1f, 0.5f, 0.15f), 72);
            Burst(new Color(1f, 0.9f, 0.8f), 28);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "KotelBlast";
            ring.transform.position = transform.position + Vector3.up * 0.05f;
            ring.transform.localScale = new Vector3(20f, 0.05f, 20f);
            Strip(ring.GetComponent<Collider>());
            Paint(ring, new Color(1f, 0.55f, 0.18f), true);
            Destroy(ring, 0.9f);
        }

        protected override void BuildVisuals()
        {
            var worn = BlockoutVisual.Attach(transform, "BossKotel");
            if (worn != null)
            {
                var boilerPart = BlockoutVisual.Part(worn.transform, "Boiler");
                if (boilerPart != null)
                {
                    BlockoutVisual.Mark(boilerPart);
                    boilerPart.gameObject.AddComponent<BoilerPoint>();
                    try { boilerPart.tag = "Boiler"; } catch { /* тег уже есть в проекте */ }
                    boilerRenderer = boilerPart.GetComponent<Renderer>();
                }
                var left = BlockoutVisual.Part(worn.transform, "EyeL");
                var right = BlockoutVisual.Part(worn.transform, "EyeR");
                if (left != null)
                    eyeL = left.GetComponent<Renderer>();
                if (right != null)
                    eyeR = right.GetComponent<Renderer>();
                BlockoutVisual.Puff(boilerPart != null ? boilerPart : worn.transform, new Vector3(0f, 0.45f, 0f), new Color(1f, 0.72f, 0.45f, 0.75f), 14f);
                var castBody = gameObject.AddComponent<CharacterController>();
                castBody.height = 3.1f;
                castBody.radius = 0.95f;
                castBody.center = new Vector3(0f, 1.55f, 0f);
                castBody.stepOffset = 0.35f;
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            body.transform.localScale = new Vector3(1.8f, 2.35f, 1.2f);
            Strip(body.GetComponent<Collider>());
            Paint(body, new Color(0.38f, 0.24f, 0.14f), false);

            var boiler = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boiler.name = "Boiler";
            boiler.transform.SetParent(transform, false);
            boiler.transform.localPosition = new Vector3(0f, 1.75f, 1.05f);
            boiler.transform.localScale = new Vector3(1.05f, 1.1f, 0.55f);
            boiler.AddComponent<BoilerPoint>();
            try { boiler.tag = "Boiler"; } catch { /* тег уже есть в проекте */ }
            boilerRenderer = Paint(boiler, PhaseColor, true);

            Arm(-1f);
            Arm(1f);
            eyeL = Eye("EyeL", -0.32f);
            eyeR = Eye("EyeR", 0.32f);

            var steamGo = new GameObject("Steam");
            steamGo.transform.SetParent(boiler.transform, false);
            steamGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            steam = steamGo.AddComponent<ParticleSystem>();
            var main = steam.main;
            main.loop = true;
            main.startLifetime = 0.8f;
            main.startSpeed = 1.1f;
            main.startSize = 0.18f;
            main.startColor = new Color(1f, 0.72f, 0.45f, 0.75f);
            var emission = steam.emission;
            emission.rateOverTime = 12f;
            steam.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 3.1f;
            cc.radius = 0.95f;
            cc.center = new Vector3(0f, 1.55f, 0f);
            cc.stepOffset = 0.35f;
        }

        void Arm(float side)
        {
            var arm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            arm.name = side < 0f ? "ArmL" : "ArmR";
            arm.transform.SetParent(transform, false);
            arm.transform.localPosition = new Vector3(side * 1.35f, 1.65f, 0.15f);
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            arm.transform.localScale = new Vector3(0.32f, 0.55f, 0.32f);
            Strip(arm.GetComponent<Collider>());
            Paint(arm, new Color(0.42f, 0.26f, 0.15f), false);
        }

        Renderer Eye(string objectName, float x)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eye.name = objectName;
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(x, 2.45f, 0.62f);
            eye.transform.localScale = new Vector3(0.22f, 0.1f, 0.08f);
            Strip(eye.GetComponent<Collider>());
            return Paint(eye, PhaseColor, true);
        }
    }

    public class GroundTelegraph : MonoBehaviour
    {
        float radius = 6f;
        float delay = 1.5f;
        float damage = 25f;
        float age;
        Transform ring;

        public static void Spawn(Vector3 position, float radius, float delay, float damage, Color color)
        {
            var go = new GameObject("SteamTelegraph");
            go.transform.position = position;
            var blast = go.AddComponent<GroundTelegraph>();
            blast.radius = radius;
            blast.delay = Mathf.Max(0.05f, delay);
            blast.damage = damage;
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Ring";
            disc.transform.SetParent(go.transform, false);
            disc.transform.localScale = new Vector3(0.6f, 0.02f, 0.6f);
            EnemyBase.Strip(disc.GetComponent<Collider>());
            EnemyBase.Paint(disc, color, true);
            blast.ring = disc.transform;
        }

        void Update()
        {
            age += Time.deltaTime;
            float u = Mathf.Clamp01(age / delay);
            if (ring != null)
            {
                float width = Mathf.Lerp(0.6f, radius * 2f, u);
                ring.localScale = new Vector3(width, 0.02f, width);
            }
            if (age < delay)
                return;
            var player = FindAnyObjectByType<PlayerMotor>();
            if (player != null && damage > 0f)
            {
                Vector3 flat = player.transform.position - transform.position;
                flat.y = 0f;
                if (flat.magnitude <= radius + 0.35f)
                    EnemyBase.DamagePlayer(player.GetComponent<PlayerResources>(), damage);
            }
            Destroy(gameObject);
        }
    }
}
