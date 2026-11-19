using UnityEngine;

namespace Steamblood
{
    public class AutomatonJoint : MonoBehaviour
    {
    }

    public class GiantAutomaton : EnemyBase
    {
        public bool usesStomp = true;
        public bool usesLaser;
        public bool usesRockets;
        public Color bodyColor = new Color(0.62f, 0.42f, 0.22f);
        public int resourceWater = 30;
        public int resourceElectricity;

        Transform body;
        public Transform Hull => body;
        public float HullBaseY => stun > 0f ? 2.1f : 3.1f;
        float stompCd = 2f;
        float volleyCd = 3f;
        protected override int DeathPoints => 2;

        protected override void Awake()
        {
            maxHealth = 280f;
            damage = 18f;
            moveSpeed = 2f;
            attackRange = 8f;
            attackCooldown = 2.5f;
            detectionRange = 30f;
            faction = Faction.Almight;
            finisherWater = 0;
            finisherElectricity = 0;
            base.Awake();
            if (uiRoot != null)
                uiRoot.localPosition = new Vector3(0f, 6.4f, 0f);
        }

        protected override Vector3 DesiredMove(Vector3 to, float dist, PlayerMotor player)
        {
            if (stun > 0f)
                return Vector3.zero;
            return base.DesiredMove(to, dist, player);
        }

        protected override void Update()
        {
            base.Update();
            var motion = GetComponentInChildren<BlockoutMotion>();
            if (body == null)
            {
                if (motion != null)
                    motion.Dip = stun > 0f ? -0.85f : 0f;
                return;
            }
            if (motion != null)
                motion.Dip = 0f;
            Vector3 pos = body.localPosition;
            pos.y = stun > 0f ? 2.1f : 3.1f;
            body.localPosition = pos;
        }

        public override void TakeDamage(float amount, RaycastHit hit)
        {
            bool knee = hit.collider != null && hit.collider.GetComponent<AutomatonJoint>() != null;
            base.TakeDamage(amount, hit);
            if (knee && IsAlive)
                stun = 2f;
        }

        protected override string AttackPose => usesLaser && usesRockets ? "Attack" : usesLaser ? "Laser" : "Stomp";

        protected override float DamageMultiplier(RaycastHit hit)
        {
            if (hit.collider != null && hit.collider.GetComponent<AutomatonJoint>() != null)
                return 2f;
            return 1f;
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            if (!IsAlive || stun > 0f)
                return;
            if (usesStomp)
            {
                stompCd -= dt;
                if (stompCd <= 0f && dist < 22f)
                {
                    stompCd = 5.5f;
                    FlashPose("Stomp", 0.9f);
                    Vector3 spot = Target != null ? Target.position : transform.position + transform.forward * 6f;
                    spot.y = 0.05f;
                    GroundTelegraph.Spawn(spot, 8f, 1.5f, 18f, new Color(0.9f, 0.45f, 0.15f));
                }
            }
            if (!usesLaser && !usesRockets)
                return;
            volleyCd -= dt;
            if (volleyCd > 0f || Target == null || dist > 28f)
                return;
            volleyCd = 4.2f;
            if (usesLaser)
            {
                FlashPose("Laser", 0.8f);
                LaserFan(3, 15f);
            }
            if (usesRockets)
                RocketFan(3, 13f, false);
        }

        protected void LaserFan(int count, float amount)
        {
            if (Target == null)
                return;
            Vector3 origin = transform.position + Vector3.up * 4.2f + transform.forward * 2.6f;
            Vector3 forward = Target.position + Vector3.up - origin;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
                forward = transform.forward;
            forward.Normalize();
            for (int i = 0; i < count; i++)
            {
                float yaw = count == 1 ? 0f : (i / (float)(count - 1) - 0.5f) * 28f;
                Vector3 dir = Quaternion.AngleAxis(yaw, Vector3.up) * forward;
                Beam(origin, dir, amount);
            }
        }

        protected void RocketFan(int count, float amount, bool homing)
        {
            if (Target == null)
                return;
            Vector3 origin = transform.position + Vector3.up * 4.4f + transform.forward * 3.2f;
            Vector3 forward = (Target.position - origin);
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
                forward = transform.forward;
            forward.Normalize();
            for (int i = 0; i < count; i++)
            {
                float yaw = count == 1 ? 0f : (i / (float)(count - 1) - 0.5f) * 24f;
                Vector3 dir = Quaternion.AngleAxis(yaw, Vector3.up) * forward;
                AutomatonRocket.Spawn(origin, dir, amount, homing, Target);
            }
        }

        void Beam(Vector3 origin, Vector3 dir, float amount)
        {
            int mask = ~(1 << 5);
            var hits = Physics.RaycastAll(origin, dir, 26f, mask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.GetComponentInParent<GiantAutomaton>() == this)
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
            line.name = "AutomatonBeam";
            line.transform.position = origin + dir * 8f;
            line.transform.rotation = Quaternion.LookRotation(dir);
            line.transform.localScale = new Vector3(0.08f, 0.08f, 16f);
            Strip(line.GetComponent<Collider>());
            Paint(line, new Color(0.4f, 1f, 1f), true);
            Destroy(line, 0.12f);
        }

        protected override void OnDied()
        {
            var resources = FindAnyObjectByType<PlayerResources>();
            if (resources == null)
                return;
            if (resourceWater > 0)
                resources.AddWater(resourceWater);
            if (resourceElectricity > 0)
                resources.AddElectricity(resourceElectricity);
        }

        protected override void SpawnDeath()
        {
            Burst(bodyColor, 70);
            Burst(new Color(1f, 0.85f, 0.55f), 30);
        }

        protected override void BuildVisuals()
        {
            string cast = usesRockets ? "GiantHybrid" : usesLaser ? "GiantCyber" : "GiantSteam";
            var worn = BlockoutVisual.Attach(transform, cast);
            if (worn != null)
            {
                body = null;
                JointPart(worn.transform, "KneeL");
                JointPart(worn.transform, "KneeR");
                Vent();
                var castBody = gameObject.AddComponent<CharacterController>();
                castBody.height = 5.8f;
                castBody.radius = 1.45f;
                castBody.center = new Vector3(0f, 2.9f, 0f);
                castBody.stepOffset = 0.4f;
                return;
            }

            body = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            body.name = "Hull";
            body.SetParent(transform, false);
            body.localPosition = new Vector3(0f, 3.1f, 0f);
            body.localScale = new Vector3(2.6f, 3.4f, 1.8f);
            Strip(body.GetComponent<Collider>());
            Paint(body.gameObject, bodyColor, false);

            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Head";
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 5.3f, 0.2f);
            head.transform.localScale = new Vector3(1.4f, 1.1f, 1.2f);
            Strip(head.GetComponent<Collider>());
            Paint(head, Color.Lerp(bodyColor, Color.white, 0.25f), true);

            Joint(new Vector3(-1.55f, 1.15f, 1.9f));
            Joint(new Vector3(1.55f, 1.15f, 1.9f));
            Vent();

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 5.8f;
            cc.radius = 1.45f;
            cc.center = new Vector3(0f, 2.9f, 0f);
            cc.stepOffset = 0.4f;
        }

        void JointPart(Transform root, string partName)
        {
            var part = BlockoutVisual.Part(root, partName);
            if (part == null)
                return;
            BlockoutVisual.Mark(part);
            part.gameObject.AddComponent<AutomatonJoint>();
        }

        void Joint(Vector3 local)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Knee";
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            go.transform.localScale = Vector3.one * 0.85f;
            go.AddComponent<AutomatonJoint>();
            Paint(go, new Color(0.9f, 0.75f, 0.3f), true);
        }

        void Vent()
        {
            var go = new GameObject("Vents");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 4.6f, -0.4f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.8f;
            main.startSpeed = 0.8f;
            main.startSize = 0.2f;
            main.startColor = usesLaser ? new Color(0.4f, 0.9f, 1f, 0.7f) : new Color(0.9f, 0.8f, 0.7f, 0.7f);
            var emission = ps.emission;
            emission.rateOverTime = 10f;
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
        }
    }

    public class SteamAutomaton : GiantAutomaton
    {
        protected override void Awake()
        {
            usesStomp = true;
            usesLaser = false;
            usesRockets = false;
            bodyColor = new Color(0.62f, 0.4f, 0.2f);
            resourceWater = 30;
            resourceElectricity = 0;
            base.Awake();
        }
    }

    public class CyberAutomaton : GiantAutomaton
    {
        protected override bool DealsContactDamage => false;

        protected override void Awake()
        {
            usesStomp = true;
            usesLaser = true;
            usesRockets = false;
            bodyColor = new Color(0.55f, 0.62f, 0.7f);
            resourceWater = 0;
            resourceElectricity = 30;
            base.Awake();
        }
    }

    public class HybridAutomaton : GiantAutomaton
    {
        protected override void Awake()
        {
            usesStomp = true;
            usesLaser = true;
            usesRockets = true;
            bodyColor = new Color(0.5f, 0.36f, 0.28f);
            resourceWater = 25;
            resourceElectricity = 25;
            base.Awake();
            maxHealth = 380f;
            damage = 20f;
            currentHealth = maxHealth;
        }
    }

    public class AutomatonRocket : MonoBehaviour
    {
        Vector3 velocity;
        float damage = 15f;
        float life = 3f;
        bool homing;
        public bool Homing => homing;
        public Vector3 Flight => velocity;
        Transform aim;
        int mask;

        public static void Spawn(Vector3 origin, Vector3 direction, float damage, bool homing, Transform aim)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "AutomatonRocket";
            go.transform.position = origin;
            go.transform.localScale = new Vector3(0.18f, 0.4f, 0.18f);
            var col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);
            EnemyBase.Paint(go, new Color(1f, 0.55f, 0.2f), true);
            var rocket = go.AddComponent<AutomatonRocket>();
            rocket.damage = damage;
            rocket.homing = homing;
            rocket.aim = aim;
            rocket.velocity = direction.normalized * 14f;
            rocket.mask = ~(1 << 5);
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
            if (homing && aim != null)
            {
                Vector3 desired = (aim.position + Vector3.up - transform.position).normalized * velocity.magnitude;
                velocity = Vector3.RotateTowards(velocity, desired, 4f * dt, 0f);
            }
            float step = velocity.magnitude * dt;
            if (step > 0.01f && Physics.SphereCast(transform.position, 0.2f, velocity.normalized, out var hit, step, mask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<GiantAutomaton>() == null && hit.collider.GetComponentInParent<BossAlmight>() == null)
                {
                    var motor = hit.collider.GetComponentInParent<PlayerMotor>();
                    if (motor != null)
                        EnemyBase.DamagePlayer(motor.GetComponent<PlayerResources>(), damage);
                    var ally = hit.collider.GetComponentInParent<AllyHybrid>();
                    if (ally != null)
                        ally.Hurt(damage);
                }
                Destroy(gameObject);
                return;
            }
            transform.position += velocity * dt;
        }
    }
}
