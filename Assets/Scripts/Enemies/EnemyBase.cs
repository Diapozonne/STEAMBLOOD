using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public enum EnemyState
    {
        Idle,
        Chase,
        Attack,
        Stunned,
        Dead
    }

    public abstract class EnemyBase : MonoBehaviour, IEnemy
    {
        public MovementSettings settings;
        public float maxHealth = 80f;
        public Faction faction = Faction.Steam;
        public float damage = 10f;
        public float moveSpeed = 3f;
        public float attackRange = 2f;
        public float attackCooldown = 1.5f;
        public float detectionRange = 14f;
        public int finisherWater = 24;
        public int finisherElectricity;
        public float dodgeChance;
        public int groupId;

        public float currentHealth;
        public EnemyState state = EnemyState.Idle;
        public const float PlayerHurtScale = 0.88f;
        public const float Presence = 1.55f;

        protected CharacterController controller;
        protected bool useGravity = true;
        protected float vertical;
        protected float attackTimer;
        protected float stun;
        protected bool finishing;
        protected string poseClip = "Idle";
        protected float poseUntil;
        bool finisherKill;
        public const float RivalRange = 10f;

        protected Transform Target { get; private set; }
        FactionAggro aggro;
        EnemyDodge dodge;
        EnemyCover cover;
        EnemyAwareness aware;
        EnemyGroup group;
        float pressure = 1f;
        protected Transform uiRoot;
        protected Image hpFill;
        protected Image marker;

        public bool IsAlive => currentHealth > 0f && state != EnemyState.Dead;
        public string Pose => BodyPose();
        public virtual bool CanFinish => IsAlive && !finishing && currentHealth / Mathf.Max(1f, maxHealth) <= Threshold;
        public Faction Side => faction;
        public Transform AimPoint => transform;
        float Threshold => settings != null ? settings.finisherThreshold : 0.25f;

        protected virtual void Awake()
        {
            finisherWater = Mathf.RoundToInt(finisherWater * 1.2f);
            finisherElectricity = Mathf.RoundToInt(finisherElectricity * 1.2f);
            currentHealth = maxHealth;
            settings ??= FindAnyObjectByType<PlayerMotor>()?.settings;
            if (GetComponent<CharacterController>() == null)
                BuildVisuals();
            ApplyPresence(transform);
            controller = GetComponent<CharacterController>();
            SetLayer(gameObject);
            BuildUi();
            if (GetComponent<FactionAggro>() == null)
                aggro = gameObject.AddComponent<FactionAggro>();
            else
                aggro = GetComponent<FactionAggro>();
            if (this is not IBoss)
            {
                dodge = GetComponent<EnemyDodge>() ?? gameObject.AddComponent<EnemyDodge>();
                aware = GetComponent<EnemyAwareness>() ?? gameObject.AddComponent<EnemyAwareness>();
                group = GetComponent<EnemyGroup>() ?? gameObject.AddComponent<EnemyGroup>();
            }
            PoseVisual();
            if (GetComponent<EnemyAnimatorLink>() == null)
                gameObject.AddComponent<EnemyAnimatorLink>();
        }

        bool levelScaled;

        protected virtual void Start()
        {
            if (levelScaled || this is IBoss)
                return;
            levelScaled = true;
            maxHealth *= LevelScale.HealthMul(gameObject.scene.name);
            damage *= LevelScale.DamageMul(gameObject.scene.name);
            currentHealth = maxHealth;
        }

        public void FlashPose(string clip, float seconds)
        {
            if (string.IsNullOrEmpty(clip) || seconds <= 0f)
                return;
            poseClip = clip;
            if (Time.time + seconds > poseUntil)
                poseUntil = Time.time + seconds;
        }

        protected virtual string AttackPose => "Attack";
        protected virtual string IdlePose => "Idle";

        protected virtual string BodyPose()
        {
            if (!IsAlive || state == EnemyState.Dead)
                return "Death";
            if (Time.time < poseUntil)
                return poseClip;
            if (state == EnemyState.Attack)
                return AttackPose;
            if (state == EnemyState.Chase)
                return moveSpeed >= 6.5f ? "Run" : "Walk";
            return IdlePose;
        }

        public static void ApplyPresence(Transform actor)
        {
            if (actor == null)
                return;
            actor.localScale = Vector3.one;
            var capsule = actor.GetComponent<CharacterController>();
            float body = capsule != null ? Mathf.Max(0.4f, capsule.height) : 1.9f;
            Transform visual = null;
            float best = 0f;
            for (int i = 0; i < actor.childCount; i++)
            {
                var child = actor.GetChild(i);
                float h = MeshSpan(child);
                if (h > best)
                {
                    best = h;
                    visual = child;
                }
            }
            if (visual != null && best > 0.05f)
            {
                float mul = Mathf.Clamp(body / best, 0.4f, 6f);
                if (mul > 1.08f || mul < 0.92f)
                    visual.localScale *= mul;
                var motion = visual.GetComponent<BlockoutMotion>();
                if (motion != null)
                    motion.CaptureRest();
            }
            actor.localScale = Vector3.one * Presence;
        }

        static float MeshSpan(Transform root)
        {
            bool any = false;
            Bounds bounds = new Bounds(root.position, Vector3.zero);
            var filters = root.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < filters.Length; i++)
            {
                var mesh = filters[i].sharedMesh;
                if (mesh == null)
                    continue;
                var ext = mesh.bounds.extents;
                var center = mesh.bounds.center;
                for (int c = 0; c < 8; c++)
                {
                    var corner = center + new Vector3(
                        (c & 1) == 0 ? -ext.x : ext.x,
                        (c & 2) == 0 ? -ext.y : ext.y,
                        (c & 4) == 0 ? -ext.z : ext.z);
                    var world = filters[i].transform.TransformPoint(corner);
                    if (!any)
                    {
                        bounds = new Bounds(world, Vector3.zero);
                        any = true;
                    }
                    else
                        bounds.Encapsulate(world);
                }
            }
            return any ? bounds.size.y : 0f;
        }

        void PoseVisual()
        {
            if (GetComponentInChildren<BlockoutMotion>() != null)
                return;
            Transform visual = transform.Find("Body");
            if (visual == null)
            {
                var rend = GetComponentInChildren<Renderer>();
                if (rend != null && rend.transform != transform)
                    visual = rend.transform;
            }
            if (visual == null)
                return;
            var motion = visual.gameObject.AddComponent<BlockoutMotion>();
            motion.kind = this is SparkDrone ? BlockoutMotion.Kind.Drone : BlockoutMotion.Kind.Enemy;
            motion.CaptureRest();
        }

        protected abstract void BuildVisuals();

        protected virtual void Update()
        {
            if (state == EnemyState.Dead)
            {
                TickDead();
                return;
            }

            float dt = Time.deltaTime;
            if (stun > 0f)
                stun -= dt;
            if (attackTimer > 0f)
                attackTimer -= dt;

            var player = FindAnyObjectByType<PlayerMotor>();
            if (finishing)
            {
                Move(Vector3.zero, dt);
                return;
            }

            if (aggro == null)
                aggro = GetComponent<FactionAggro>();
            Target = aggro != null ? aggro.Target : FindTarget();
            if (cover == null)
                cover = GetComponent<EnemyCover>();
            if (Target == null)
            {
                state = stun > 0f ? EnemyState.Stunned : EnemyState.Idle;
                TickSpecial(999f, Vector3.zero, player, dt);
                Vector3 idle = Vector3.zero;
                if (aware != null)
                {
                    aware.Tick(dt, player);
                    if (aware.HasLure)
                        idle = aware.LureWish(moveSpeed);
                }
                dodge?.Tick(dt);
                if (dodge != null && dodge.Bursting)
                    idle = dodge.Planar;
                Move(idle, dt);
                RefreshUi();
                Billboard();
                return;
            }

            Vector3 to = Target.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (stun > 0f)
                state = EnemyState.Stunned;
            else if (dist <= attackRange)
                state = EnemyState.Attack;
            else if (dist <= detectionRange)
                state = EnemyState.Chase;
            else
                state = EnemyState.Idle;

            if (to.sqrMagnitude > 0.001f && state != EnemyState.Idle)
                transform.rotation = Quaternion.LookRotation(to.normalized);

            Vector3 wish = DesiredMove(to, dist, player);
            wish = Compose(wish, player, dt);
            TickSpecial(dist, to, player, dt);
            Move(wish, dt);
            if (state == EnemyState.Attack && AllowStrike() && (cover == null || cover.AllowFire))
                TryHit(Target);
            RefreshUi();
            Billboard();
        }

        protected virtual void TickDead()
        {
            transform.position += Vector3.down * Time.deltaTime * 0.35f;
        }

        public bool HostileTo(EnemyBase other)
        {
            if (other == null || other == this || !other.IsAlive)
                return false;
            if (faction == Faction.Feral || other.faction == Faction.Feral)
                return true;
            return faction != other.faction;
        }

        public Transform FindTarget()
        {
            Transform best = null;
            float bestDist = float.MaxValue;
            var motor = FindAnyObjectByType<PlayerMotor>();
            if (motor != null)
            {
                float playerDist = FlatDistance(motor.transform.position);
                if (playerDist <= detectionRange)
                {
                    best = motor.transform;
                    bestDist = playerDist;
                }
            }

            var allies = Object.FindObjectsByType<AllyHybrid>(FindObjectsInactive.Exclude);
            for (int i = 0; i < allies.Length; i++)
            {
                var ally = allies[i];
                if (ally == null || !ally.IsAlive || !ally.gameObject.activeInHierarchy)
                    continue;
                float dist = FlatDistance(ally.transform.position);
                if (dist > detectionRange || dist >= bestDist)
                    continue;
                best = ally.transform;
                bestDist = dist;
            }

            float rivalLimit = faction == Faction.Feral ? detectionRange : RivalRange;
            var others = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude);
            for (int i = 0; i < others.Length; i++)
            {
                var other = others[i];
                if (!HostileTo(other) || !other.gameObject.activeInHierarchy)
                    continue;
                float dist = FlatDistance(other.transform.position);
                if (dist > rivalLimit || dist >= bestDist)
                    continue;
                best = other.transform;
                bestDist = dist;
            }
            return best;
        }

        float FlatDistance(Vector3 world)
        {
            Vector3 delta = world - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }

        protected virtual void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
        }

        Vector3 Compose(Vector3 wish, PlayerMotor player, float dt)
        {
            pressure = 1f;
            if (aware != null)
            {
                aware.Tick(dt, player);
                pressure *= aware.CooldownMul;
            }
            group?.Tick();
            if (group != null)
                pressure *= group.CooldownMul;
            dodge?.Tick(dt);
            bool driven = dodge != null && dodge.Bursting;
            if (driven)
                wish = dodge.Planar;
            else if (aware != null && aware.Retreating)
                wish = aware.RetreatWish(moveSpeed);
            else if (aware != null && aware.Rushing)
                wish = aware.RushWish(moveSpeed);
            else if (cover != null)
            {
                cover.Tick(dt);
                if (cover.Driving)
                    wish = cover.Wish(moveSpeed);
                else
                    ScaleWish(ref wish);
            }
            else
                ScaleWish(ref wish);
            if (!driven && group != null && !group.MayStrike() && state == EnemyState.Attack)
            {
                Vector3 flat = new Vector3(wish.x, 0f, wish.z);
                Vector3 back = flat.sqrMagnitude > 0.01f ? -flat.normalized : -transform.forward;
                wish = new Vector3(back.x, wish.y, back.z) * moveSpeed * 0.45f;
            }
            return wish;
        }

        void ScaleWish(ref Vector3 wish)
        {
            float scale = 1f;
            if (aware != null)
                scale *= aware.SpeedMul;
            if (group != null)
                scale *= group.SpeedMul;
            wish.x *= scale;
            wish.z *= scale;
        }

        bool AllowStrike()
        {
            return group == null || group.MayStrike();
        }

        protected virtual Vector3 DesiredMove(Vector3 to, float dist, PlayerMotor player)
        {
            if (state == EnemyState.Chase && to.sqrMagnitude > 0.001f)
                return to.normalized * moveSpeed;
            return Vector3.zero;
        }

        protected virtual bool CanAttack() => true;

        protected virtual bool DealsContactDamage => true;

        protected virtual float BodyMultiplier() => 1f;

        Vector3 knock;
        float knockLeft;

        public void Push(Vector3 velocity)
        {
            if (!IsAlive)
                return;
            float scale = this is IBoss || maxHealth >= 200f ? 0.25f : 1f;
            knock = velocity * scale;
            knock.y = 0f;
            knockLeft = 0.28f;
        }

        protected void Move(Vector3 wish, float dt)
        {
            if (state == EnemyState.Dead || controller == null || !controller.enabled || !controller.gameObject.activeInHierarchy)
                return;
            if (knockLeft > 0f)
            {
                knockLeft -= dt;
                wish += knock;
            }
            if (useGravity)
            {
                vertical -= 22f * dt;
                if (controller.isGrounded && vertical < 0f)
                    vertical = -2f;
                wish += Vector3.up * vertical;
            }
            controller.Move(wish * dt);
        }

        protected void TryHit(Transform target)
        {
            if (!CanAttack() || attackTimer > 0f || target == null)
                return;
            if (DealsContactDamage)
                HurtTarget(target, damage);
            attackTimer = attackCooldown * Mathf.Clamp(pressure, 0.45f, 1.4f);
            OnAttack();
            AudioManager.Cue(a => a.Attack, 0.18f, "enemy-attack");
        }

        protected void HurtTarget(Transform target, float amount)
        {
            if (target == null || amount <= 0f)
                return;
            var motor = target.GetComponentInParent<PlayerMotor>();
            if (motor != null)
            {
                DamagePlayer(motor.GetComponent<PlayerResources>(), amount);
                return;
            }
            var ally = target.GetComponent<AllyHybrid>();
            if (ally == null)
                ally = target.GetComponentInParent<AllyHybrid>();
            if (ally != null && ally.IsAlive)
            {
                ally.Hurt(amount);
                return;
            }
            var enemy = target.GetComponent<EnemyBase>();
            if (enemy == null)
                enemy = target.GetComponentInParent<EnemyBase>();
            if (enemy != null && enemy != this && enemy.IsAlive)
                enemy.TakeDamage(amount);
        }

        protected virtual void OnAttack()
        {
        }

        public static bool MemoryShield
        {
            get
            {
                var pilot = Object.FindAnyObjectByType<PlayerAutoPilot>();
                return pilot != null && pilot.invulnerable;
            }
        }

        public void StunFor(float seconds)
        {
            if (!IsAlive || seconds <= 0f)
                return;
            if (seconds > stun)
                stun = seconds;
            state = EnemyState.Stunned;
        }

        public static void DamagePlayer(PlayerResources resources, float amount)
        {
            if (resources == null || MemoryShield || amount <= 0f)
                return;
            resources.Hurt(amount * PlayerHurtScale);
        }

        public virtual void TakeDamage(float amount)
        {
            ApplyDamage(amount * BodyMultiplier());
        }

        public virtual void TakeDamage(float amount, RaycastHit hit)
        {
            ApplyDamage(amount * DamageMultiplier(hit));
        }

        void ApplyDamage(float amount)
        {
            if (!IsAlive || finishing || amount <= 0f)
                return;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            stun = 0.12f;
            RefreshUi();
            if (currentHealth > 0f)
            {
                FeelVfx.Sparks(transform.position + Vector3.up * 1.1f);
                FeelVfx.Blood(transform.position + Vector3.up * 1.1f);
                AudioManager.Cue(a => a.Attack, 0.1f, "enemy-hit");
            }
            if (currentHealth <= 0f)
                Die();
        }

        protected virtual float DamageMultiplier(RaycastHit hit) => 1f;

        public void BeginFinisher()
        {
            finishing = true;
            state = EnemyState.Stunned;
        }

        public void OnFinisher(PlayerResources resources, MovementSettings moveSettings)
        {
            if (!IsAlive)
                return;
            var used = moveSettings != null ? moveSettings : settings;
            if (resources != null && used != null)
            {
                resources.AddHealth(used.finisherHealthGain);
                if (finisherWater > 0)
                    resources.AddWater(finisherWater);
                if (finisherElectricity > 0)
                    resources.AddElectricity(finisherElectricity);
                resources.AddAmmo(used.finisherAmmoGain);
                var guns = FindAnyObjectByType<WeaponManager>();
                guns?.AddReserve(used.finisherAmmoGain);
            }
            currentHealth = 0f;
            finisherKill = true;
            UpgradePoints.Instance?.AddPoints(2);
            Die();
        }

        public void RestoreSpawn(Vector3 position, Quaternion rotation)
        {
            finisherKill = false;
            finishing = false;
            stun = 0f;
            attackTimer = 0f;
            vertical = 0f;
            currentHealth = maxHealth;
            state = EnemyState.Idle;
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(true);
            foreach (var col in GetComponentsInChildren<Collider>(true))
                col.enabled = true;
            if (controller != null)
                controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (controller != null)
                controller.enabled = true;
            RefreshUi();
            OnRestored();
        }

        protected virtual void OnRestored()
        {
        }

        protected virtual int DeathPoints => 1;

        protected virtual float CorpseTime => 1.2f;

        protected virtual void Die()
        {
            state = EnemyState.Dead;
            finishing = false;
            if (!finisherKill && DeathPoints > 0)
                UpgradePoints.Instance?.AddPoints(DeathPoints);
            foreach (var col in GetComponentsInChildren<Collider>())
                col.enabled = false;
            if (controller != null)
                controller.enabled = false;
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(false);
            bool boss = this is IBoss;
            FeelVfx.Bang(transform.position, boss);
            var audio = AudioManager.Instance;
            if (audio != null)
                audio.PlaySFX(boss ? audio.BossDie : audio.EnemyDie);
            GetComponent<EnemyGroup>()?.NotifyDown();
            if (!boss)
                AlmightVoice.HearDeath();
            SpawnDeath();
            OnDied();
            var arena = GetComponentInParent<BossArena>();
            if (arena != null && arena.Owns(this))
            {
                arena.NotifyDeath(this);
                return;
            }
            var zone = GetComponentInParent<CombatZone>();
            if (zone != null)
            {
                zone.NotifyDeath(this);
                return;
            }
            Destroy(gameObject, CorpseTime);
        }

        protected virtual void OnDied()
        {
        }

        protected abstract void SpawnDeath();

        protected void Burst(Color color, int count)
        {
            var go = new GameObject("DeathFx");
            go.transform.position = transform.position + Vector3.up * 1f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.6f;
            main.startSpeed = 2.4f;
            main.startSize = 0.12f;
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
            ps.Emit(count);
            Destroy(go, 1.4f);
        }

        void BuildUi()
        {
            var canvasGo = new GameObject("EnemyUI");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.01f;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var root = canvasGo.GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(140f, 70f);
            uiRoot = canvasGo.transform;

            var back = NewImage(root, "HpBack", new Color(0.05f, 0.04f, 0.04f, 0.9f));
            var backRt = back.rectTransform;
            backRt.anchorMin = backRt.anchorMax = new Vector2(0.5f, 1f);
            backRt.pivot = new Vector2(0.5f, 1f);
            backRt.sizeDelta = new Vector2(110f, 12f);
            hpFill = NewImage(backRt, "Fill", new Color(0.85f, 0.45f, 0.15f));
            Stretch(hpFill.rectTransform);

            marker = NewImage(root, "Finish", new Color(1f, 0.82f, 0.2f));
            marker.sprite = PrototypeAssets.Diamond;
            var markerRt = marker.rectTransform;
            markerRt.anchorMin = markerRt.anchorMax = new Vector2(0.5f, 0f);
            markerRt.sizeDelta = new Vector2(28f, 28f);
            marker.enabled = false;
        }

        void RefreshUi()
        {
            if (hpFill != null)
            {
                float t = Mathf.Clamp01(currentHealth / Mathf.Max(1f, maxHealth));
                hpFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.02f, t), 1f);
            }
            if (marker != null)
            {
                marker.enabled = CanFinish;
                if (CanFinish)
                {
                    float pulse = Mathf.Lerp(1f, 1.05f, Mathf.PingPong(Time.time * 3f, 1f));
                    marker.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                }
            }
        }

        void Billboard()
        {
            if (uiRoot == null || Camera.main == null)
                return;
            Vector3 toCam = Camera.main.transform.position - uiRoot.position;
            if (toCam.sqrMagnitude > 0.001f)
                uiRoot.rotation = Quaternion.LookRotation(-toCam);
        }

        public static void Strip(Collider col)
        {
            if (col == null)
                return;
            col.enabled = false;
            if (Application.isPlaying)
                Object.Destroy(col);
            else
                Object.DestroyImmediate(col);
        }

        protected static void SetLayer(GameObject root)
        {
            int layer = LayerMask.NameToLayer("Enemy");
            if (layer < 0)
                layer = 8;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }

        public static Renderer Paint(GameObject go, Color color, bool emission)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null)
                return null;
            var mat = PrototypeAssets.Unlit(color);
            if (emission && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 2.2f);
            }
            renderer.sharedMaterial = mat;
            return renderer;
        }

        static Image NewImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = color;
            return image;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
