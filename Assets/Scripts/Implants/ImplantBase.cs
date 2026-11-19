using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    public enum ImplantKind
    {
        Fists,
        Rockets,
        Blades
    }

    [DefaultExecutionOrder(35)]
    public abstract class ImplantBase : MonoBehaviour
    {
        public ChipDamageType damageType = ChipDamageType.Physical;
        public bool usesChips = true;
        public float ultimateCooldownTime = 3f;
        public float coolRate = 10f;
        public float lockoutTime = 3f;

        public const int chipSlots = 3;

        public bool BlockedFire { get; protected set; }
        public bool BlockedAlt { get; protected set; }
        public float Heat { get; protected set; }
        public float Heat01 => Mathf.Clamp01(Heat / 100f);
        public virtual bool TracksHeat => true;
        public virtual bool ShowHeat => TracksHeat && (Heat > 0.5f || lockout > 0f);
        public bool Overheated => lockout > 0f;
        public float UltimateCooldown { get; protected set; }
        public float Ultimate01 => ultimateCooldownTime <= 0.01f ? 1f : 1f - Mathf.Clamp01(UltimateCooldown / ultimateCooldownTime);
        public int currentChipIndex => chips != null ? chips.Index : 0;

        public abstract ImplantKind Kind { get; }
        public abstract string DisplayName { get; }
        public virtual Color Accent => new Color(0.85f, 0.55f, 0.25f);
        public virtual int HeavyAmmo => 0;
        public virtual int HeavyMax => 0;

        protected PlayerInputHandler input;
        protected PlayerResources resources;
        protected ChipSystem chips;
        protected float lockout;
        protected Transform hand;
        protected GameObject flash;
        Quaternion handRest = Quaternion.identity;
        float flashTimer;

        protected virtual void Awake()
        {
            input = GetComponent<PlayerInputHandler>();
            resources = GetComponent<PlayerResources>();
            chips = GetComponent<ChipSystem>();
        }

        protected virtual void OnEnable()
        {
            input = GetComponent<PlayerInputHandler>();
        }

        protected virtual void OnDisable()
        {
            if (hand != null)
            {
                Destroy(hand.gameObject);
                hand = null;
                flash = null;
            }
        }

        protected virtual void Update()
        {
            BlockedFire = false;
            BlockedAlt = false;
            TickFlash();
            if (usesChips && chips != null && chips.Active != null)
                damageType = chips.Active.damageType;
            if (TracksHeat)
                TickHeat(Time.deltaTime);
            if (hand != null && hand.gameObject.activeSelf != Holstered())
                hand.gameObject.SetActive(Holstered());
            if (hand != null)
            {
                var pose = GetComponent<GearPose>();
                float swing = pose != null ? pose.Swing : 0f;
                hand.localRotation = handRest * Quaternion.Euler(-32f * swing, 0f, 0f);
            }
            if (UltimateCooldown > 0f)
                UltimateCooldown -= Time.deltaTime;
            if (!isActiveAndEnabled || input == null || FlashbackManager.Cutscene)
                return;
            if (input.UltimatePressed && UseUltimate())
                EnemySignals.RaiseUltimate(transform.position);
            Fire();
        }

        public abstract bool Fire();
        public abstract bool UseUltimate();

        public virtual void SwitchChip(int index)
        {
            if (!usesChips)
                return;
            chips?.SwitchChip(index);
        }

        public static ImplantBase Current(Component host)
        {
            if (host == null)
                return null;
            var list = host.GetComponents<ImplantBase>();
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null && list[i].enabled)
                    return list[i];
            }
            return null;
        }

        protected void BeginUltimate()
        {
            float scale = 1f;
            var upgrades = GetComponent<PlayerUpgrades>();
            if (upgrades != null)
                scale = upgrades.CooldownMultiplier;
            UltimateCooldown = ultimateCooldownTime * scale;
        }

        protected bool SpendWater(float cost)
        {
            if (resources == null || resources.Water + 0.01f < cost)
                return false;
            resources.SpendWater(cost);
            return true;
        }

        protected bool SpendElectricity(float cost)
        {
            if (resources == null || resources.Electricity + 0.01f < cost)
                return false;
            resources.SpendElectricity(cost);
            return true;
        }

        protected bool Busy()
        {
            return !isActiveAndEnabled || lockout > 0f || resources == null;
        }

        protected bool Holstered()
        {
            var guns = GetComponent<WeaponManager>();
            if (guns == null || guns.Current == null)
                return true;
            return guns.Current is EmptyHolster;
        }

        protected void AddHeat(float amount)
        {
            if (!TracksHeat || lockout > 0f || amount <= 0f)
                return;
            Heat = Mathf.Min(100f, Heat + amount);
            if (Heat >= 100f)
                Overheat();
        }

        protected virtual void Overheat()
        {
            lockout = lockoutTime;
            Heat = 100f;
            AudioManager.Cue(a => a.Overheat);
            FeelVfx.Steam(transform.position + Vector3.up);
        }

        protected virtual void TickHeat(float dt)
        {
            if (lockout > 0f)
            {
                lockout -= dt;
                Heat = 100f;
                if (lockout <= 0f)
                    Heat = 0f;
                return;
            }
            if (Heat > 0f)
                Heat = Mathf.Max(0f, Heat - coolRate * dt);
        }

        public static float Deal(EnemyBase enemy, float amount, bool useChip)
        {
            if (enemy == null || !enemy.IsAlive || amount <= 0f)
                return 0f;
            float dealt = amount;
            if (useChip)
            {
                var wallet = Object.FindAnyObjectByType<ChipSystem>();
                if (wallet != null)
                    dealt = wallet.Modify(amount, enemy.Side);
            }
            if (RageSystem.Instance != null)
                dealt *= RageSystem.Instance.DamageScale;
            enemy.TakeDamage(dealt);
            DamagePopup.Spawn(enemy.transform.position + Vector3.up * 1.2f, dealt);
            if (useChip)
            {
                var wallet = Object.FindAnyObjectByType<ChipSystem>();
                var fx = wallet != null && wallet.Active != null ? wallet.Active.effectPrefab : null;
                if (fx != null)
                    Object.Instantiate(fx, enemy.transform.position + Vector3.up, Quaternion.identity);
            }
            return dealt;
        }

        protected void Blast(float radius, float amount, bool useChip)
        {
            var origin = transform.position;
            foreach (var enemy in FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude))
            {
                if (enemy == null || !enemy.IsAlive)
                    continue;
                if (Vector3.Distance(origin, enemy.transform.position) > radius)
                    continue;
                Deal(enemy, amount, useChip);
            }
            WorldHit.DamageProps(origin, radius, amount);
        }

        protected void EnsureHand(Color color, bool rocket)
        {
            if (hand != null)
                return;
            var cam = GetComponentInChildren<Camera>();
            if (cam == null)
                return;
            var root = new GameObject(DisplayName + "Hand");
            root.layer = 2;
            root.transform.SetParent(cam.transform, false);
            root.transform.localPosition = new Vector3(0.36f, -0.26f, 0.55f);
            root.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hand = root.transform;
            handRest = hand.localRotation;
            ArmPiece(hand, Vector3.zero, new Vector3(0.07f, 0.16f, 0.07f), color, Quaternion.identity);
            if (rocket)
            {
                ArmPiece(hand, new Vector3(0f, 0.2f, 0f), new Vector3(0.13f, 0.05f, 0.13f), color * 1.15f, Quaternion.identity);
                flash = ArmPiece(hand, new Vector3(0f, 0.28f, 0f), new Vector3(0.09f, 0.04f, 0.09f), new Color(1f, 0.85f, 0.45f), Quaternion.identity).gameObject;
            }
            else
            {
                var blade = BlockoutVisual.Attach(hand, "Weapon_Blade", false);
                if (blade == null)
                {
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.name = "PlasmaEdge";
                    box.layer = 2;
                    box.transform.SetParent(hand, false);
                    box.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                    box.transform.localScale = new Vector3(0.035f, 0.42f, 0.12f);
                    StripCollider(box);
                    var renderer = box.GetComponent<Renderer>();
                    if (renderer != null)
                        renderer.sharedMaterial = PrototypeAssets.Unlit(new Color(0.35f, 1f, 1f));
                }
                else
                {
                    blade.layer = 2;
                    blade.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                    blade.transform.localRotation = Quaternion.identity;
                    blade.transform.localScale = Vector3.one * 1.8f;
                    foreach (var child in blade.GetComponentsInChildren<Transform>(true))
                        child.gameObject.layer = 2;
                }
                flash = ArmPiece(hand, new Vector3(0f, 0.46f, 0f), new Vector3(0.05f, 0.04f, 0.05f), new Color(0.7f, 1f, 1f), Quaternion.identity).gameObject;
            }
            flash.SetActive(false);
        }

        protected void EnsureKnuckle(Color color)
        {
            if (hand != null)
                return;
            var cam = GetComponentInChildren<Camera>();
            if (cam == null)
                return;
            var root = new GameObject(DisplayName + "Hand");
            root.layer = 2;
            root.transform.SetParent(cam.transform, false);
            root.transform.localPosition = new Vector3(0.34f, -0.22f, 0.48f);
            hand = root.transform;
            handRest = hand.localRotation;
            var knuckle = BlockoutVisual.Attach(hand, "Weapon_Knuckle", false);
            if (knuckle == null)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = "Knuckle";
                box.layer = 2;
                box.transform.SetParent(hand, false);
                box.transform.localScale = new Vector3(0.16f, 0.1f, 0.12f);
                StripCollider(box);
                var renderer = box.GetComponent<Renderer>();
                if (renderer != null)
                    renderer.sharedMaterial = PrototypeAssets.Unlit(color);
            }
            else
            {
                knuckle.layer = 2;
                knuckle.transform.localPosition = new Vector3(0f, 0.02f, 0.06f);
                knuckle.transform.localScale = Vector3.one * 1.8f;
                foreach (var child in knuckle.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = 2;
            }
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "KnuckleFlash";
            spark.layer = 2;
            spark.transform.SetParent(hand, false);
            spark.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            spark.transform.localScale = Vector3.one * 0.06f;
            StripCollider(spark);
            var sparkRenderer = spark.GetComponent<Renderer>();
            if (sparkRenderer != null)
                sparkRenderer.sharedMaterial = PrototypeAssets.Unlit(new Color(1f, 0.8f, 0.4f));
            flash = spark;
            flash.SetActive(false);
        }

        protected void Muzzle()
        {
            if (flash == null)
                return;
            flash.SetActive(true);
            flashTimer = 0.07f;
        }

        void TickFlash()
        {
            if (flashTimer <= 0f)
                return;
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && flash != null)
                flash.SetActive(false);
        }

        protected static Transform AimCamera(Component host)
        {
            var cam = host.GetComponentInChildren<Camera>();
            return cam != null ? cam.transform : host.transform;
        }

        public static EnemyBase Acquire(Vector3 from, Vector3 forward)
        {
            EnemyBase best = null;
            float bestScore = 999f;
            foreach (var enemy in FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude))
            {
                if (enemy == null || !enemy.IsAlive)
                    continue;
                Vector3 to = enemy.transform.position + Vector3.up - from;
                float dist = to.magnitude;
                if (dist > 40f || dist < 0.2f)
                    continue;
                float dot = Vector3.Dot(forward, to / dist);
                if (dot < 0.15f)
                    continue;
                float score = dist - dot * 8f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = enemy;
                }
            }
            return best;
        }

        static Transform ArmPiece(Transform parent, Vector3 localPos, Vector3 scale, Color color, Quaternion localRot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Arm";
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            StripCollider(go);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(color);
            return go.transform;
        }

        protected static void StripCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null)
                return;
            Object.Destroy(col);
        }

        protected void Vent(Color color)
        {
            var anchor = hand != null ? hand : transform;
            var go = new GameObject("ImplantVent");
            go.transform.position = anchor.position;
            go.transform.SetParent(anchor, true);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.7f;
            main.startSpeed = 1.6f;
            main.startSize = 0.12f;
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = 28f;
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
            ps.Play();
            Destroy(go, lockoutTime + 0.4f);
        }
    }

    public class ImplantShot : MonoBehaviour
    {
        public float damage = 15f;
        public bool homing;
        public bool useChip;
        public float turn = 7f;
        public Vector3 Flight => velocity;
        Vector3 velocity;
        float life = 3.2f;
        Transform aim;
        int mask;

        public static ImplantShot Spawn(Vector3 origin, Vector3 direction, float speed, float damage, bool homing, bool useChip, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = homing ? "HomingRocket" : "ClusterRocket";
            go.transform.position = origin;
            go.transform.localScale = new Vector3(0.07f, 0.16f, 0.07f);
            var col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(color);
            var shot = go.AddComponent<ImplantShot>();
            shot.damage = damage;
            shot.homing = homing;
            shot.useChip = useChip;
            shot.velocity = direction.normalized * speed;
            shot.mask = ~((1 << 2) | (1 << 5));
            shot.transform.rotation = Quaternion.LookRotation(shot.velocity) * Quaternion.Euler(90f, 0f, 0f);
            return shot;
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
            if (homing)
                Steer(dt);
            float distance = velocity.magnitude * dt;
            if (distance > 0.001f && Physics.SphereCast(transform.position, 0.14f, velocity.normalized, out var hit, distance + 0.05f, mask, QueryTriggerInteraction.Ignore))
            {
                var enemy = hit.collider.GetComponentInParent<EnemyBase>();
                if (enemy != null)
                    ImplantBase.Deal(enemy, damage, useChip);
                else
                    hit.collider.GetComponentInParent<Destructible>()?.TakeDamage(damage);
                Burst();
                FeelVfx.Bang(transform.position, false);
                Destroy(gameObject);
                return;
            }
            transform.position += velocity * dt;
            if (velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(velocity) * Quaternion.Euler(90f, 0f, 0f);
        }

        void Steer(float dt)
        {
            var living = aim != null ? aim.GetComponentInParent<EnemyBase>() : null;
            if (living == null || !living.IsAlive)
                aim = ImplantBase.Acquire(transform.position, velocity.normalized)?.transform;
            if (aim == null)
                return;
            Vector3 desired = (aim.position + Vector3.up * 1f - transform.position).normalized * velocity.magnitude;
            velocity = Vector3.RotateTowards(velocity, desired, turn * dt, 0f);
        }

        void Burst()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "RocketFlash";
            go.transform.position = transform.position;
            go.transform.localScale = Vector3.one * 0.35f;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(new Color(1f, 0.65f, 0.25f));
            Destroy(go, 0.12f);
        }
    }

    public class ThrownBlade : MonoBehaviour
    {
        public float damage = 20f;
        public float speed = 30f;
        public float range = 15f;
        public Vector3 direction = Vector3.forward;
        public Transform owner;
        bool returning;
        float traveled;
        float life = 4f;
        readonly List<EnemyBase> outbound = new List<EnemyBase>();
        readonly List<EnemyBase> inbound = new List<EnemyBase>();
        int mask;

        public static ThrownBlade Spawn(Vector3 origin, Vector3 direction, Transform owner, float damage)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "ThrownBlade";
            go.transform.position = origin;
            go.transform.localScale = new Vector3(0.08f, 0.5f, 0.16f);
            var col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(new Color(0.4f, 1f, 1f));
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.startWidth = 0.1f;
            trail.endWidth = 0f;
            trail.material = PrototypeAssets.Unlit(new Color(0.45f, 1f, 1f));
            trail.startColor = new Color(0.55f, 1f, 1f, 0.9f);
            trail.endColor = new Color(0.2f, 0.8f, 1f, 0f);
            var blade = go.AddComponent<ThrownBlade>();
            blade.damage = damage;
            blade.direction = direction.normalized;
            blade.owner = owner;
            blade.mask = ~((1 << 2) | (1 << 5));
            return blade;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f || direction.sqrMagnitude < 0.01f)
            {
                Destroy(gameObject);
                return;
            }
            float step = speed * dt;
            if (!returning)
            {
                traveled += step;
                if (traveled >= range)
                    returning = true;
            }
            else if (owner == null)
            {
                Destroy(gameObject);
                return;
            }
            else
            {
                Vector3 to = owner.position + Vector3.up * 1.35f - transform.position;
                if (to.magnitude < 1.1f)
                {
                    Destroy(gameObject);
                    return;
                }
                direction = to.normalized;
            }

            var hits = Physics.SphereCastAll(transform.position, 0.22f, direction, step + 0.05f, mask, QueryTriggerInteraction.Ignore);
            var list = returning ? inbound : outbound;
            for (int i = 0; i < hits.Length; i++)
            {
                var enemy = hits[i].collider.GetComponentInParent<EnemyBase>();
                if (enemy == null || !enemy.IsAlive)
                {
                    if (!returning)
                    {
                        hits[i].collider.GetComponentInParent<Destructible>()?.TakeDamage(damage);
                        returning = true;
                    }
                    continue;
                }
                if (list.Contains(enemy))
                    continue;
                list.Add(enemy);
                ImplantBase.Deal(enemy, damage, false);
                FeelVfx.Sparks(hits[i].point);
            }
            transform.position += direction * step;
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}
