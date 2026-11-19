using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class AlmightCore : MonoBehaviour
    {
    }

    public class BossAlmight : EnemyBase, IBoss
    {
        public string BossTitle => "АЛМАЙТ";
        public int Phase
        {
            get
            {
                float t = currentHealth / Mathf.Max(1f, maxHealth);
                if (t > 0.75f)
                    return 1;
                if (t > 0.5f)
                    return 2;
                if (t > 0.25f)
                    return 3;
                return 4;
            }
        }
        public Color PhaseColor => Phase switch
        {
            1 => new Color(0.75f, 0.78f, 0.82f),
            2 => new Color(0.45f, 0.85f, 1f),
            3 => new Color(1f, 0.82f, 0.35f),
            _ => new Color(1f, 0.95f, 0.9f)
        };
        public float HealthFraction => currentHealth / Mathf.Max(1f, maxHealth);
        public override bool CanFinish => false;
        public int Summons { get; private set; }

        readonly List<HybridEnemy> summoned = new List<HybridEnemy>();
        Transform guns;
        Transform core;
        Transform silhouette;
        Renderer hull;
        int shown;
        float fanCd = 1.2f;
        float rocketCd = 2f;
        float aoeCd = 2.4f;
        float stormCd = 3f;
        float summonCd = 4f;
        float spin;

        protected override int DeathPoints => 0;
        protected override bool DealsContactDamage => false;

        protected override void Awake()
        {
            maxHealth = 1400f;
            damage = 13f;
            moveSpeed = 3f;
            attackRange = 25f;
            attackCooldown = 1.5f;
            detectionRange = 100f;
            faction = Faction.Almight;
            finisherWater = 0;
            finisherElectricity = 0;
            base.Awake();
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(false);
        }

        protected override void OnRestored()
        {
            ClearSummons();
            fanCd = 1.2f;
            rocketCd = 2f;
            aoeCd = 2.4f;
            stormCd = 3f;
            summonCd = 4f;
            shown = 0;
            Summons = 0;
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(false);
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            SyncReveal();
        }

        public override void TakeDamage(float amount, RaycastHit hit)
        {
            base.TakeDamage(amount, hit);
            SyncReveal();
        }

        protected override string AttackPose => Phase >= 4 ? "Laser" : Phase >= 3 ? "Summon" : "Attack";

        protected override string BodyPose()
        {
            string pose = base.BodyPose();
            if (pose == "Walk" || pose == "Run")
                return "Idle";
            return pose;
        }

        protected override void Update()
        {
            attackCooldown = Phase >= 4 ? 0.7f : 1.5f;
            moveSpeed = Phase >= 4 ? 4.2f : 3f;
            base.Update();
            if (Phase >= 3)
                spin += Time.deltaTime * (Phase >= 4 ? 70f : 40f);
            SyncReveal();
        }

        void SyncReveal()
        {
            if (shown == Phase)
                return;
            int previous = shown;
            shown = Phase;
            if (previous > 0)
                FlashPose("PhaseChange", 0.9f);
            Reveal();
            if (IsAlive)
                AlmightVoice.Say(LineFor(Phase));
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            if (!IsAlive)
                return;
            float rush = Phase >= 4 ? 0.45f : 1f;
            fanCd -= dt;
            rocketCd -= dt;
            aoeCd -= dt;
            stormCd -= dt;
            summonCd -= dt;

            if (fanCd <= 0f && dist < 40f)
            {
                fanCd = (Phase >= 4 ? 2.2f : 3.4f) * rush;
                LaserFan(5, 15f);
            }
            if (Phase >= 2 && rocketCd <= 0f && dist < 40f)
            {
                rocketCd = (Phase >= 4 ? 3.5f : 5.5f) * rush;
                RocketVolley(10, 10f);
            }
            if (Phase >= 2 && aoeCd <= 0f && dist < 28f)
            {
                aoeCd = (Phase >= 4 ? 3.2f : 5f) * rush;
                Vector3 spot = player != null ? player.transform.position : transform.position;
                spot.y = transform.position.y + 0.05f;
                bool storm = Phase >= 3;
                GroundTelegraph.Spawn(spot, storm ? 12f : 10f, storm ? 2f : 1.5f, storm ? 34f : 26f, PhaseColor);
            }
            if (Phase >= 3 && stormCd <= 0f)
            {
                stormCd = Phase >= 4 ? 1.4f : 2.2f;
                Storm();
            }
            if (summonCd <= 0f)
            {
                summonCd = Phase >= 4 ? 8f : 12f;
                int cap = Phase >= 3 ? 4 : 2;
                TrySummon(cap);
            }
        }

        protected override float DamageMultiplier(RaycastHit hit)
        {
            if (hit.collider == null || hit.collider.GetComponent<AlmightCore>() == null || Phase < 3)
                return 1f;
            return Phase >= 4 ? 2f : 1.5f;
        }

        protected override void OnDied()
        {
            ClearSummons();
            var resources = FindAnyObjectByType<PlayerResources>();
            if (resources != null)
            {
                resources.AddWater(50f);
                resources.AddElectricity(50f);
            }
            Whiteout();
        }

        protected override void SpawnDeath()
        {
            Burst(new Color(0.85f, 0.9f, 1f), 90);
            Burst(new Color(1f, 0.85f, 0.4f), 50);
            Burst(Color.white, 40);
        }

        public void LaserFan(int count, float amount)
        {
            var aim = AimWorld();
            Vector3 origin = transform.position + Vector3.up * 4.5f + transform.forward * 3.4f;
            Vector3 forward = aim - origin;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
                forward = transform.forward;
            forward.Normalize();
            for (int i = 0; i < count; i++)
            {
                float yaw = (i / (float)(count - 1) - 0.5f) * 36f;
                Vector3 dir = Quaternion.AngleAxis(yaw, Vector3.up) * forward;
                HitBeam(origin, dir, 32f, amount);
            }
        }

        public void RocketVolley(int count, float amount)
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            Transform aim = player != null ? player.transform : null;
            Vector3 origin = transform.position + Vector3.up * 3.2f + transform.forward * 3.6f;
            for (int i = 0; i < count; i++)
            {
                float yaw = (i / (float)Mathf.Max(1, count - 1) - 0.5f) * 50f;
                Vector3 dir = Quaternion.AngleAxis(yaw, Vector3.up) * transform.forward;
                AutomatonRocket.Spawn(origin, dir, amount, true, aim);
            }
        }

        public int TrySummon(int cap)
        {
            int alive = 0;
            for (int i = summoned.Count - 1; i >= 0; i--)
            {
                if (summoned[i] == null || !summoned[i].IsAlive)
                    summoned.RemoveAt(i);
                else
                    alive++;
            }
            int made = 0;
            while (alive < cap && made < 2)
            {
                float side = made % 2 == 0 ? -6f : 6f;
                var go = new GameObject("AlmightSummon");
                go.transform.position = transform.position + transform.right * side + transform.forward * 4f;
                go.transform.position = new Vector3(go.transform.position.x, transform.position.y, go.transform.position.z);
                var hybrid = go.AddComponent<HybridEnemy>();
                hybrid.Summoned = true;
                summoned.Add(hybrid);
                Summons++;
                alive++;
                made++;
            }
            return made;
        }

        void Storm()
        {
            Vector3 origin = transform.position + Vector3.up * 3.5f;
            Vector3 dir = Quaternion.Euler(0f, spin, 0f) * Vector3.forward;
            HitBeam(origin, dir, 24f, 18f);
            HitBeam(origin, -dir, 24f, 18f);
        }

        void HitBeam(Vector3 origin, Vector3 dir, float range, float amount)
        {
            int mask = ~(1 << 5);
            var hits = Physics.RaycastAll(origin, dir, range, mask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.GetComponentInParent<BossAlmight>() == this)
                    continue;
                var motor = hits[i].collider.GetComponentInParent<PlayerMotor>();
                if (motor != null)
                    DamagePlayer(motor.GetComponent<PlayerResources>(), amount);
                var ally = hits[i].collider.GetComponentInParent<AllyHybrid>();
                if (ally != null)
                    ally.Hurt(amount);
                break;
            }
            var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = "AlmightBeam";
            line.transform.position = origin + dir * (range * 0.5f);
            line.transform.rotation = Quaternion.LookRotation(dir);
            line.transform.localScale = new Vector3(0.12f, 0.12f, range);
            Strip(line.GetComponent<Collider>());
            Paint(line, Phase >= 3 ? new Color(1f, 0.9f, 0.55f) : new Color(0.6f, 0.9f, 1f), true);
            Destroy(line, 0.1f);
        }

        Vector3 AimWorld()
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            if (player != null)
                return player.transform.position + Vector3.up;
            return transform.position + transform.forward * 8f;
        }

        void Reveal()
        {
            if (guns != null)
                guns.gameObject.SetActive(Phase >= 2);
            if (core != null)
                core.gameObject.SetActive(Phase >= 3);
            if (silhouette != null)
                silhouette.gameObject.SetActive(Phase == 1);
            if (hull != null)
                Paint(hull.gameObject, PhaseColor, Phase >= 3);
        }

        static string LineFor(int phase)
        {
            if (phase <= 1)
                return "Алмайт: Ты всё ещё думаешь, что ты человек?";
            if (phase == 2)
                return "Алмайт: Я собрал этот мир. Ты — только шов.";
            if (phase == 3)
                return "Алмайт: Смотри в ядро. Бога нельзя убить.";
            return "Алмайт: Тогда умри вместе с ними.";
        }

        void ClearSummons()
        {
            for (int i = 0; i < summoned.Count; i++)
            {
                if (summoned[i] != null)
                    Destroy(summoned[i].gameObject);
            }
            summoned.Clear();
        }

        void Whiteout()
        {
            var canvas = StationWidgets.Canvas("AlmightWhite");
            canvas.GetComponent<Canvas>().sortingOrder = 44;
            var go = new GameObject("Flash", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = Color.white;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var fade = canvas.AddComponent<WhiteFade>();
            fade.image = image;
        }

        static void ParentKeep(Transform root, string partName, Transform parent)
        {
            var part = BlockoutVisual.Part(root, partName);
            if (part != null)
                part.SetParent(parent, true);
        }

        protected override void BuildVisuals()
        {
            var worn = BlockoutVisual.Attach(transform, "BossAlmight");
            if (worn != null)
            {
                var hullPart = BlockoutVisual.Part(worn.transform, "Hull");
                if (hullPart != null)
                    hull = hullPart.GetComponent<Renderer>();
                var corePart = BlockoutVisual.Part(worn.transform, "Core");
                if (corePart != null)
                {
                    BlockoutVisual.Mark(corePart);
                    corePart.gameObject.AddComponent<AlmightCore>();
                    core = corePart;
                }
                guns = new GameObject("Guns").transform;
                guns.SetParent(transform, false);
                ParentKeep(worn.transform, "GunL", guns);
                ParentKeep(worn.transform, "GunR", guns);
                ParentKeep(worn.transform, "MuzzleL", guns);
                ParentKeep(worn.transform, "MuzzleR", guns);

                var figureCard = GameObject.CreatePrimitive(PrimitiveType.Quad);
                figureCard.name = "Silhouette";
                figureCard.transform.SetParent(transform, false);
                figureCard.transform.localPosition = new Vector3(0f, 5.6f, 1.7f);
                figureCard.transform.localScale = new Vector3(2.4f, 3.2f, 1f);
                Strip(figureCard.GetComponent<Collider>());
                Paint(figureCard, new Color(0.02f, 0.02f, 0.025f), false);
                silhouette = figureCard.transform;

                var castBody = gameObject.AddComponent<CharacterController>();
                castBody.height = 6.4f;
                castBody.radius = 2.15f;
                castBody.center = new Vector3(0f, 3.2f, 0f);
                castBody.stepOffset = 0.45f;
                Reveal();
                return;
            }

            var hullGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            hullGo.name = "Hull";
            hullGo.transform.SetParent(transform, false);
            hullGo.transform.localPosition = new Vector3(0f, 3.4f, 0f);
            hullGo.transform.localScale = new Vector3(3.2f, 3.1f, 3.2f);
            Strip(hullGo.GetComponent<Collider>());
            hull = Paint(hullGo, PhaseColor, false);

            guns = new GameObject("Guns").transform;
            guns.SetParent(transform, false);
            Gun(guns, -2.2f);
            Gun(guns, 2.2f);
            guns.gameObject.SetActive(false);

            var coreGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coreGo.name = "Core";
            coreGo.transform.SetParent(transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 3.3f, 2.55f);
            coreGo.transform.localScale = Vector3.one * 1.35f;
            coreGo.AddComponent<AlmightCore>();
            Paint(coreGo, new Color(1f, 0.9f, 0.45f), true);
            core = coreGo.transform;
            coreGo.SetActive(false);

            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "Silhouette";
            screen.transform.SetParent(transform, false);
            screen.transform.localPosition = new Vector3(0f, 5.6f, 1.7f);
            screen.transform.localScale = new Vector3(2.4f, 3.2f, 1f);
            Strip(screen.GetComponent<Collider>());
            Paint(screen, new Color(0.02f, 0.02f, 0.025f), false);
            var figure = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            figure.name = "Figure";
            figure.transform.SetParent(screen.transform, false);
            figure.transform.localPosition = new Vector3(0f, -0.05f, -0.02f);
            figure.transform.localScale = new Vector3(0.18f, 0.28f, 0.05f);
            Strip(figure.GetComponent<Collider>());
            Paint(figure, new Color(0.9f, 0.9f, 0.92f), false);
            silhouette = screen.transform;

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 6.4f;
            cc.radius = 2.15f;
            cc.center = new Vector3(0f, 3.2f, 0f);
            cc.stepOffset = 0.45f;
            Reveal();
        }

        static void Gun(Transform parent, float x)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Cannon";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, 3.1f, 1.4f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(0.45f, 1.1f, 0.45f);
            Strip(go.GetComponent<Collider>());
            Paint(go, new Color(0.82f, 0.86f, 0.9f), false);
        }
    }

    public class WhiteFade : MonoBehaviour
    {
        public Image image;
        float age;

        void Update()
        {
            age += Time.deltaTime;
            if (image != null)
                image.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - age / 1.4f));
            if (age >= 1.5f)
                Destroy(gameObject);
        }
    }
}
