using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    public class ShieldCore : MonoBehaviour
    {
    }

    public class BossGenerator : EnemyBase, IBoss
    {
        public string BossTitle => "ГЕНЕРАТОР";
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
            ? new Color(0.2f, 0.9f, 1f)
            : Phase == 2 ? new Color(0.95f, 0.18f, 0.55f) : new Color(1f, 0.96f, 0.96f);
        public float HealthFraction => currentHealth / Mathf.Max(1f, maxHealth);
        public bool ShieldUp => Phase < 3 && coreDown <= 0f;
        public bool ShieldDisabled => coreDown > 0f;
        public float AbsorbNow => ShieldUp ? (Phase <= 1 ? 0.5f : 0.3f) : 0f;
        public int SummonCount => summons.Count;
        public int LightningBlasts { get; private set; }
        public bool Winding => winding;

        readonly List<GameObject> summons = new List<GameObject>();
        Renderer coreRenderer;
        Renderer eyeL;
        Renderer eyeR;
        Transform ring;
        ParticleSystem sparks;
        float coreDown;
        float shieldFlash;
        float wind;
        bool winding;
        bool summoned;
        int shownPhase;

        protected override int DeathPoints => 0;
        protected override bool DealsContactDamage => false;

        protected override void Awake()
        {
            maxHealth = 380f;
            damage = 12f;
            moveSpeed = 3f;
            attackRange = 20f;
            attackCooldown = 1.5f;
            detectionRange = 40f;
            faction = Faction.Cyber;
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
            coreDown = 0f;
            shieldFlash = 0f;
            winding = false;
            wind = 0f;
            summoned = false;
            shownPhase = 0;
            LightningBlasts = 0;
            if (ring != null)
                ring.gameObject.SetActive(false);
            ClearSummons();
        }

        protected override bool CanAttack() => !winding;

        protected override void Update()
        {
            attackCooldown = Phase == 2 ? 0.8f : 1.5f;
            moveSpeed = Phase >= 3 ? 4.6f : 3f;
            if (coreDown > 0f)
                coreDown -= Time.deltaTime;
            base.Update();
            RefreshLook();
        }

        protected override Vector3 DesiredMove(Vector3 to, float dist, PlayerMotor player)
        {
            if (winding || player == null || state == EnemyState.Idle || state == EnemyState.Stunned || to.sqrMagnitude < 0.001f)
                return Vector3.zero;
            if (Phase >= 3)
                return to.normalized * moveSpeed;
            if (dist > 14f)
                return to.normalized * moveSpeed;
            if (dist < 9f)
                return -to.normalized * moveSpeed;
            Vector3 side = Vector3.Cross(Vector3.up, to.normalized);
            return side * moveSpeed * 0.7f;
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            if (Phase >= 2 && !summoned)
                Summon();

            if (shieldFlash > 0f)
            {
                shieldFlash -= dt;
                if (coreRenderer != null)
                    coreRenderer.enabled = Mathf.PingPong(Time.time * 28f, 1f) > 0.2f;
            }
            else if (coreRenderer != null && !coreRenderer.enabled)
                coreRenderer.enabled = true;

            if (!winding)
                return;
            wind -= dt;
            if (ring != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 18f) * 0.03f;
                float width = 16f * Mathf.Clamp01(1f - wind) * pulse;
                ring.localScale = new Vector3(Mathf.Max(0.4f, width), 0.02f, Mathf.Max(0.4f, width));
            }
            if (wind > 0f)
                return;
            winding = false;
            if (ring != null)
                ring.gameObject.SetActive(false);
            LightningBlasts++;
            if (player != null)
            {
                Vector3 flat = player.transform.position - transform.position;
                flat.y = 0f;
                if (flat.magnitude <= 8f)
                    DamagePlayer(player.GetComponent<PlayerResources>(), 30f);
            }
            Burst(new Color(0.7f, 0.95f, 1f), 22);
        }

        protected override void OnAttack()
        {
            if (Phase >= 3)
            {
                winding = true;
                wind = 1f;
                if (ring != null)
                {
                    ring.gameObject.SetActive(true);
                    ring.localScale = new Vector3(0.4f, 0.02f, 0.4f);
                }
                return;
            }
            FireFan();
        }

        protected override float BodyMultiplier()
        {
            if (coreDown > 0f)
                return 2f;
            if (ShieldUp)
            {
                shieldFlash = 0.18f;
                return 1f - AbsorbNow;
            }
            return 1f;
        }

        protected override float DamageMultiplier(RaycastHit hit)
        {
            if (hit.collider != null && hit.collider.GetComponent<ShieldCore>() != null)
                coreDown = 5f;
            if (coreDown > 0f)
                return 2f;
            if (ShieldUp)
            {
                shieldFlash = 0.18f;
                return 1f - AbsorbNow;
            }
            return 1f;
        }

        void FireFan()
        {
            float[] angles = { -18f, 0f, 18f };
            for (int i = 0; i < angles.Length; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Bolt";
                go.transform.position = transform.position + Vector3.up * 1.7f + transform.forward * 1.2f;
                go.transform.localScale = Vector3.one * 0.22f;
                Strip(go.GetComponent<Collider>());
                Paint(go, PhaseColor, true);
                var bolt = go.AddComponent<SparkBolt>();
                Vector3 dir = Quaternion.Euler(0f, angles[i], 0f) * transform.forward;
                bolt.Launch(dir, 15f);
            }
        }

        protected override string AttackPose => "Shoot";

        void Summon()
        {
            summoned = true;
            FlashPose("Summon", 1f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -2.4f : 2.4f;
                var go = new GameObject(i == 0 ? "Spark Minion A" : "Spark Minion B");
                go.transform.position = transform.position + new Vector3(side, 2.4f, -1.2f);
                go.AddComponent<SparkDrone>();
                summons.Add(go);
            }
        }

        void ClearSummons()
        {
            for (int i = 0; i < summons.Count; i++)
            {
                if (summons[i] != null)
                    Destroy(summons[i]);
            }
            summons.Clear();
        }

        void RefreshLook()
        {
            if (sparks != null)
            {
                var emission = sparks.emission;
                emission.rateOverTime = Phase >= 3 ? 40f : Phase == 2 ? 24f : 14f;
            }
            if (shownPhase == Phase)
                return;
            int previous = shownPhase;
            shownPhase = Phase;
            if (previous > 0)
                FlashPose("PhaseChange", 0.8f);
            Color color = PhaseColor;
            if (coreRenderer != null)
                Paint(coreRenderer.gameObject, color, true);
            if (eyeL != null)
                Paint(eyeL.gameObject, color, true);
            if (eyeR != null)
                Paint(eyeR.gameObject, color, true);
        }

        protected override void OnDied()
        {
            ClearSummons();
            var resources = FindAnyObjectByType<PlayerResources>();
            if (resources != null)
                resources.AddElectricity(50f);
        }

        protected override void SpawnDeath()
        {
            Burst(new Color(0.4f, 0.9f, 1f), 64);
            Burst(PhaseColor, 28);
            for (int i = 0; i < 8; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "DeathSpark";
                go.transform.position = transform.position + Vector3.up * 1.6f;
                go.transform.localScale = Vector3.one * 0.2f;
                Strip(go.GetComponent<Collider>());
                Paint(go, i % 2 == 0 ? new Color(0.5f, 0.95f, 1f) : Color.white, true);
                var bolt = go.AddComponent<SparkBolt>();
                Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward + Vector3.up * 0.15f;
                bolt.speed = 6f;
                bolt.Launch(dir, 0f);
                Destroy(go, 1.1f);
            }
        }

        protected override void BuildVisuals()
        {
            var worn = BlockoutVisual.Attach(transform, "BossGenerator");
            if (worn != null)
            {
                var corePart = BlockoutVisual.Part(worn.transform, "Core");
                if (corePart != null)
                {
                    BlockoutVisual.Mark(corePart);
                    corePart.gameObject.AddComponent<ShieldCore>();
                    coreRenderer = corePart.GetComponent<Renderer>();
                }
                var left = BlockoutVisual.Part(worn.transform, "EyeL");
                var right = BlockoutVisual.Part(worn.transform, "EyeR");
                if (left != null)
                    eyeL = left.GetComponent<Renderer>();
                if (right != null)
                    eyeR = right.GetComponent<Renderer>();
                var sparkHost = new GameObject("Sparks");
                sparkHost.transform.SetParent(corePart != null ? corePart : worn.transform, false);
                sparks = sparkHost.AddComponent<ParticleSystem>();
                var puff = sparks.main;
                puff.loop = true;
                puff.startLifetime = 0.35f;
                puff.startSpeed = 1.4f;
                puff.startSize = 0.06f;
                puff.startColor = new Color(0.55f, 0.95f, 1f);
                var puffRate = sparks.emission;
                puffRate.rateOverTime = 18f;
                sparks.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
                var ringDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ringDisc.name = "LightningRing";
                ringDisc.transform.SetParent(transform, false);
                ringDisc.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                ringDisc.transform.localScale = new Vector3(0.4f, 0.02f, 0.4f);
                Strip(ringDisc.GetComponent<Collider>());
                Paint(ringDisc, new Color(0.55f, 0.95f, 1f), true);
                ring = ringDisc.transform;
                ringDisc.SetActive(false);
                var castBody = gameObject.AddComponent<CharacterController>();
                castBody.height = 3.05f;
                castBody.radius = 0.9f;
                castBody.center = new Vector3(0f, 1.52f, 0f);
                castBody.stepOffset = 0.35f;
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            body.transform.localScale = new Vector3(1.6f, 2.4f, 1.05f);
            Strip(body.GetComponent<Collider>());
            Paint(body, new Color(0.12f, 0.14f, 0.18f), false);

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "ShieldCore";
            core.transform.SetParent(transform, false);
            core.transform.localPosition = new Vector3(0f, 1.75f, -1.25f);
            core.transform.localScale = Vector3.one * 0.95f;
            core.AddComponent<ShieldCore>();
            coreRenderer = Paint(core, PhaseColor, true);

            Arm(-1f);
            Arm(1f);
            eyeL = Eye("EyeL", -0.28f);
            eyeR = Eye("EyeR", 0.28f);

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "LightningRing";
            disc.transform.SetParent(transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            disc.transform.localScale = new Vector3(0.4f, 0.02f, 0.4f);
            Strip(disc.GetComponent<Collider>());
            Paint(disc, new Color(0.55f, 0.95f, 1f), true);
            ring = disc.transform;
            disc.SetActive(false);

            var sparkGo = new GameObject("Sparks");
            sparkGo.transform.SetParent(core.transform, false);
            sparks = sparkGo.AddComponent<ParticleSystem>();
            var main = sparks.main;
            main.loop = true;
            main.startLifetime = 0.28f;
            main.startSpeed = 1.4f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.6f, 0.95f, 1f);
            var emission = sparks.emission;
            emission.rateOverTime = 14f;
            sparks.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 3.05f;
            cc.radius = 0.9f;
            cc.center = new Vector3(0f, 1.52f, 0f);
            cc.stepOffset = 0.35f;
        }

        void Arm(float side)
        {
            var arm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            arm.name = side < 0f ? "ArmL" : "ArmR";
            arm.transform.SetParent(transform, false);
            arm.transform.localPosition = new Vector3(side * 1.25f, 1.6f, 0.2f);
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            arm.transform.localScale = new Vector3(0.22f, 0.48f, 0.22f);
            Strip(arm.GetComponent<Collider>());
            Paint(arm, new Color(0.18f, 0.2f, 0.24f), false);

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb";
            orb.transform.SetParent(transform, false);
            orb.transform.localPosition = new Vector3(side * 1.85f, 1.6f, 0.35f);
            orb.transform.localScale = Vector3.one * 0.34f;
            Strip(orb.GetComponent<Collider>());
            Paint(orb, new Color(0.25f, 0.85f, 1f), true);
        }

        Renderer Eye(string objectName, float x)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eye.name = objectName;
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(x, 2.5f, 0.55f);
            eye.transform.localScale = new Vector3(0.2f, 0.08f, 0.06f);
            Strip(eye.GetComponent<Collider>());
            return Paint(eye, PhaseColor, true);
        }
    }
}
