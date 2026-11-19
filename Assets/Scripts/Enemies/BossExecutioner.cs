using UnityEngine;

namespace Steamblood
{
    public class ExecutionerBack : MonoBehaviour
    {
    }

    public class BossExecutioner : EnemyBase, IBoss
    {
        public string BossTitle => "ПАЛАЧ";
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
            ? new Color(0.72f, 0.3f, 0.22f)
            : Phase == 2 ? new Color(0.9f, 0.15f, 0.1f) : new Color(1f, 0.82f, 0.55f);
        public float HealthFraction => currentHealth / Mathf.Max(1f, maxHealth);
        public override bool CanFinish => false;
        public int HooksThrown { get; private set; }
        public int Slams { get; private set; }
        public int GrabDashes { get; private set; }

        Transform pressL;
        Transform pressR;
        Transform hookL;
        Transform hookR;
        Transform sawL;
        Transform sawR;
        Vector3 shove;
        float shoveLeft;
        float hookCd = 1.6f;
        float strikeIn = -1f;
        float grabCd = 2.2f;
        float aoeCd = 2.4f;
        float grabLeft;
        bool grabHit;
        Vector3 grabDir;
        int shownPhase;

        protected override int DeathPoints => 0;

        protected override void Awake()
        {
            maxHealth = 700f;
            damage = 26f;
            moveSpeed = 4f;
            attackRange = 5f;
            attackCooldown = 1.5f;
            detectionRange = 50f;
            faction = Faction.Almight;
            finisherWater = 0;
            finisherElectricity = 0;
            base.Awake();
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(false);
            var plate = transform.Find("BackPlate");
            if (plate != null && plate.parent == transform)
            {
                plate.localPosition = new Vector3(0f, 2.2f, -1.35f);
                plate.localScale = new Vector3(1.4f, 1.6f, 0.55f);
            }
        }

        protected override void OnRestored()
        {
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(false);
            shoveLeft = 0f;
            strikeIn = -1f;
            grabLeft = 0f;
            grabHit = false;
            hookCd = 1.6f;
            grabCd = 2.2f;
            shownPhase = 0;
            HooksThrown = 0;
            Slams = 0;
            GrabDashes = 0;
        }

        protected override bool CanAttack() => grabLeft <= 0f && !ArmRipSequence.Playing;

        protected override void Update()
        {
            if (Phase == 1)
            {
                moveSpeed = 2.2f;
                attackCooldown = 1.5f;
            }
            else if (Phase == 2)
            {
                moveSpeed = 4f;
                attackCooldown = 1.15f;
            }
            else
            {
                moveSpeed = 5.2f;
                attackCooldown = 0.85f;
            }
            base.Update();
            SpinSaws();
            ShowTools();
        }

        protected override string AttackPose => Phase >= 3 ? "Grab" : Phase == 2 ? "Hook" : "Attack";

        public override void TakeDamage(float amount)
        {
            if (HoldForRip(amount * BodyMultiplier()))
                return;
            base.TakeDamage(amount);
        }

        public override void TakeDamage(float amount, RaycastHit hit)
        {
            if (HoldForRip(amount * DamageMultiplier(hit)))
                return;
            base.TakeDamage(amount, hit);
        }

        protected override float DamageMultiplier(RaycastHit hit)
        {
            if (hit.collider != null && hit.collider.GetComponent<ExecutionerBack>() != null)
                return 1.5f;
            return 1f;
        }

        public bool FromBehind(Vector3 worldPoint)
        {
            Vector3 to = worldPoint - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f)
                return false;
            return Vector3.Dot(transform.forward, to.normalized) < -0.35f;
        }

        public void Shove(Vector3 velocity)
        {
            shove = velocity;
            shove.y = 0f;
            shoveLeft = 0.4f;
        }

        protected override Vector3 DesiredMove(Vector3 to, float dist, PlayerMotor player)
        {
            if (shoveLeft > 0f)
                return shove;
            if (grabLeft > 0f)
                return grabDir * 16f;
            return base.DesiredMove(to, dist, player);
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            if (shoveLeft > 0f)
                shoveLeft -= dt;
            if (ArmRipSequence.Playing || !IsAlive)
                return;

            if (strikeIn >= 0f)
            {
                strikeIn -= dt;
                if (strikeIn <= 0f)
                {
                    strikeIn = -1f;
                    if (dist <= 6.5f)
                        DamagePlayer(player != null ? player.GetComponent<PlayerResources>() : null, 30f);
                }
            }

            hookCd -= dt;
            if (hookCd <= 0f && dist > 5.5f && dist < 22f && to.sqrMagnitude > 0.01f)
            {
                hookCd = Phase >= 2 ? 3.2f : 4.6f;
                ThrowHook(to.normalized);
                if (Phase >= 2)
                    strikeIn = 0.7f;
            }

            if (Phase >= 2)
            {
                aoeCd -= dt;
                if (aoeCd <= 0f && dist < 18f)
                {
                    aoeCd = Phase >= 3 ? 3.2f : 4.4f;
                    SlamGround();
                }
            }

            if (Phase < 3)
                return;

            if (grabLeft > 0f)
            {
                grabLeft -= dt;
                if (!grabHit && dist <= 2.6f)
                {
                    grabHit = true;
                    CatchPlayer(player);
                }
                return;
            }

            grabCd -= dt;
            if (grabCd > 0f || dist > 16f || dist < 2.2f || to.sqrMagnitude < 0.01f)
                return;
            grabLeft = 0.48f;
            grabCd = 6.5f;
            grabHit = false;
            grabDir = to.normalized;
            GrabDashes++;
        }

        protected override void OnAttack()
        {
            Slams++;
            Disc(new Color(0.85f, 0.2f, 0.12f), 5f);
        }

        public void ThrowHook(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
                direction = transform.forward;
            direction.Normalize();
            Vector3 origin = transform.position + Vector3.up * 2.1f + direction * 2.2f;
            ExecutionerHook.Spawn(origin, direction, this);
            HooksThrown++;
        }

        public void SlamGround()
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            Vector3 spot = player != null ? player.transform.position : transform.position + transform.forward * 4f;
            spot.y = 0.04f;
            GroundTelegraph.Spawn(spot, 6f, 1f, 22f, new Color(0.9f, 0.2f, 0.12f));
        }

        public void CatchPlayer(PlayerMotor player)
        {
            if (player == null || ArmRipSequence.Disarmed || ArmRipSequence.Playing)
                return;
            ArmRipSequence.Begin(this);
        }

        bool HoldForRip(float dealt)
        {
            if (ArmRipSequence.Disarmed || ArmRipSequence.Playing || !IsAlive)
                return false;
            if (currentHealth - dealt > maxHealth * 0.15f)
                return false;
            currentHealth = maxHealth * 0.18f;
            ArmRipSequence.Begin(this);
            return true;
        }

        protected override void OnDied()
        {
            var resources = FindAnyObjectByType<PlayerResources>();
            if (resources == null)
                return;
            resources.AddWater(50f);
            resources.AddElectricity(50f);
        }

        protected override void SpawnDeath()
        {
            Burst(new Color(0.7f, 0.15f, 0.1f), 80);
            Burst(new Color(0.85f, 0.8f, 0.7f), 24);
        }

        protected override void BuildVisuals()
        {
            var worn = BlockoutVisual.Attach(transform, "BossExecutioner");
            if (worn != null)
            {
                var backPart = BlockoutVisual.Part(worn.transform, "BackPlate");
                if (backPart != null)
                {
                    BlockoutVisual.Mark(backPart);
                    backPart.gameObject.AddComponent<ExecutionerBack>();
                }
                pressL = BlockoutVisual.Part(worn.transform, "PressL");
                pressR = BlockoutVisual.Part(worn.transform, "PressR");
                hookL = BlockoutVisual.Part(worn.transform, "HookL");
                hookR = BlockoutVisual.Part(worn.transform, "HookR");
                sawL = BlockoutVisual.Part(worn.transform, "SawL");
                sawR = BlockoutVisual.Part(worn.transform, "SawR");
                var castBody = gameObject.AddComponent<CharacterController>();
                castBody.height = 3.9f;
                castBody.radius = 1.15f;
                castBody.center = new Vector3(0f, 1.95f, 0f);
                castBody.stepOffset = 0.4f;
                ShowTools();
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Armor";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            body.transform.localScale = new Vector3(2.4f, 2.8f, 1.5f);
            Strip(body.GetComponent<Collider>());
            Paint(body, new Color(0.28f, 0.22f, 0.2f), false);

            var helm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            helm.name = "Helm";
            helm.transform.SetParent(transform, false);
            helm.transform.localPosition = new Vector3(0f, 3.55f, 0.15f);
            helm.transform.localScale = new Vector3(1.15f, 0.85f, 1.05f);
            Strip(helm.GetComponent<Collider>());
            Paint(helm, new Color(0.4f, 0.16f, 0.12f), true);

            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "BackPlate";
            back.transform.SetParent(transform, false);
            back.transform.localPosition = new Vector3(0f, 2.2f, -1.35f);
            back.transform.localScale = new Vector3(1.4f, 1.6f, 0.55f);
            back.AddComponent<ExecutionerBack>();
            Paint(back, new Color(0.55f, 0.12f, 0.1f), true);

            pressL = Tool(PrimitiveType.Cube, "PressL", new Vector3(-1.7f, 2.1f, 0.7f), new Vector3(0.7f, 0.7f, 0.9f), new Color(0.45f, 0.28f, 0.16f));
            pressR = Tool(PrimitiveType.Cube, "PressR", new Vector3(1.7f, 2.1f, 0.7f), new Vector3(0.7f, 0.7f, 0.9f), new Color(0.45f, 0.28f, 0.16f));
            hookL = Tool(PrimitiveType.Cylinder, "HookL", new Vector3(-1.85f, 2.3f, 0.9f), new Vector3(0.16f, 0.7f, 0.16f), new Color(0.62f, 0.62f, 0.66f));
            hookR = Tool(PrimitiveType.Cylinder, "HookR", new Vector3(1.85f, 2.3f, 0.9f), new Vector3(0.16f, 0.7f, 0.16f), new Color(0.62f, 0.62f, 0.66f));
            sawL = Tool(PrimitiveType.Cylinder, "SawL", new Vector3(-1.7f, 1.7f, 0.85f), new Vector3(0.9f, 0.08f, 0.9f), new Color(0.8f, 0.8f, 0.84f));
            sawR = Tool(PrimitiveType.Cylinder, "SawR", new Vector3(1.7f, 1.7f, 0.85f), new Vector3(0.9f, 0.08f, 0.9f), new Color(0.8f, 0.8f, 0.84f));
            if (hookL != null)
                hookL.localRotation = Quaternion.Euler(80f, 0f, 0f);
            if (hookR != null)
                hookR.localRotation = Quaternion.Euler(80f, 0f, 0f);

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 3.9f;
            cc.radius = 1.15f;
            cc.center = new Vector3(0f, 1.95f, 0f);
            cc.stepOffset = 0.4f;
            ShowTools();
        }

        Transform Tool(PrimitiveType type, string objectName, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = objectName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Strip(go.GetComponent<Collider>());
            Paint(go, color, true);
            return go.transform;
        }

        void SpinSaws()
        {
            float spin = 240f * Time.deltaTime;
            if (sawL != null)
                sawL.Rotate(0f, spin, 0f, Space.Self);
            if (sawR != null)
                sawR.Rotate(0f, spin, 0f, Space.Self);
        }

        void ShowTools()
        {
            if (shownPhase != Phase && pressL != null)
            {
                int previous = shownPhase;
                shownPhase = Phase;
                if (previous > 0)
                    FlashPose("PhaseChange", 0.8f);
            }
            int phase = Phase;
            SetTool(pressL, phase == 1);
            SetTool(pressR, phase == 1);
            SetTool(hookL, phase == 2);
            SetTool(hookR, phase == 2);
            SetTool(sawL, phase >= 3);
            SetTool(sawR, phase >= 3);
        }

        static void SetTool(Transform tool, bool on)
        {
            if (tool != null && tool.gameObject.activeSelf != on)
                tool.gameObject.SetActive(on);
        }

        void Disc(Color color, float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "PressRing";
            go.transform.position = transform.position + Vector3.up * 0.06f;
            go.transform.localScale = new Vector3(radius * 2f, 0.03f, radius * 2f);
            Strip(go.GetComponent<Collider>());
            Paint(go, color, true);
            Destroy(go, 0.28f);
        }
    }

    public class ExecutionerHook : MonoBehaviour
    {
        BossExecutioner owner;
        Vector3 velocity;
        float life = 2.4f;
        int mask;

        public static void Spawn(Vector3 origin, Vector3 direction, BossExecutioner owner)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ExecutionerHook";
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * 0.35f;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            EnemyBase.Paint(go, new Color(0.75f, 0.75f, 0.8f), true);
            var hook = go.AddComponent<ExecutionerHook>();
            hook.owner = owner;
            hook.velocity = direction.normalized * 18f;
            hook.mask = ~((1 << 8) | (1 << 5));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f || owner == null)
            {
                Destroy(gameObject);
                return;
            }
            float distance = velocity.magnitude * dt;
            if (distance > 0.001f && Physics.SphereCast(transform.position, 0.2f, velocity.normalized, out var hit, distance, mask, QueryTriggerInteraction.Ignore))
            {
                var motor = hit.collider.GetComponentInParent<PlayerMotor>();
                if (motor != null)
                {
                    EnemyBase.DamagePlayer(motor.GetComponent<PlayerResources>(), 15f);
                    Vector3 pull = owner.transform.position;
                    pull.y = motor.transform.position.y;
                    motor.PullTo(pull, 0.45f);
                }
                Destroy(gameObject);
                return;
            }
            transform.position += velocity * dt;
        }
    }
}
