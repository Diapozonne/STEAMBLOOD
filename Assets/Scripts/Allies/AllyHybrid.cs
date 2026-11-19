using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class AllyHybrid : MonoBehaviour
    {
        public float maxHealth = 150f;
        public float moveSpeed = 5f;
        public float attackRange = 15f;
        public float attackCooldown = 1f;
        public float detectionRange = 40f;

        public float Health { get; private set; }
        public bool IsAlive => Health > 0f && gameObject.activeInHierarchy;

        CharacterController controller;
        float attackTimer;
        Vector3 home;
        string pose = "Idle";
        float poseTime;
        float shootUntil;
        Vector3 bodyRest;
        bool bodyReady;
        EnemyAnimatorLink link;

        void Awake()
        {
            Health = maxHealth;
            home = transform.position;
            if (GetComponent<CharacterController>() == null)
                BuildVisuals();
            EnemyBase.ApplyPresence(transform);
            controller = GetComponent<CharacterController>();
            link = GetComponent<EnemyAnimatorLink>() ?? gameObject.AddComponent<EnemyAnimatorLink>();
            int layer = LayerMask.NameToLayer("Ignore Raycast");
            if (layer < 0)
                layer = 2;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }

        void Update()
        {
            if (!IsAlive || controller == null)
            {
                SetPose("Death");
                return;
            }
            if (attackTimer > 0f)
                attackTimer -= Time.deltaTime;
            string next = "Idle";
            var target = NearestEnemy();
            if (target == null)
            {
                Vector3 back = home - transform.position;
                back.y = 0f;
                if (back.magnitude > 1.5f)
                {
                    controller.Move(back.normalized * moveSpeed * 0.45f * Time.deltaTime);
                    next = "Walk";
                }
                SetPose(next);
                return;
            }
            Vector3 to = target.transform.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(to.normalized);
            if (dist > 8f)
            {
                controller.Move(to.normalized * moveSpeed * Time.deltaTime);
                next = "Walk";
            }
            if (dist <= attackRange && attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                shootUntil = Time.time + 0.4f;
                Vector3 origin = transform.position + Vector3.up * 1.3f;
                AllyBolt.Spawn(origin, target.transform.position + Vector3.up * 1.2f - origin, 10f);
            }
            if (Time.time < shootUntil)
                next = "Shoot";
            SetPose(next);
        }

        void SetPose(string next)
        {
            if (next != pose)
            {
                pose = next;
                poseTime = 0f;
            }
            if (link != null)
                link.OverridePose = pose;
        }

        void LateUpdate()
        {
            var body = transform.Find("Body");
            if (body == null)
                return;
            if (!bodyReady)
            {
                bodyRest = body.localPosition;
                bodyReady = true;
            }
            poseTime += Time.deltaTime;
            if (pose == "Death")
            {
                float fall = Mathf.Clamp01(poseTime / 0.5f);
                body.localPosition = bodyRest + new Vector3(0f, -0.35f * fall, 0f);
                body.localRotation = Quaternion.Euler(75f * fall, 0f, 0f);
                return;
            }
            Vector3 pos = bodyRest;
            Quaternion rot = Quaternion.identity;
            if (pose == "Walk")
            {
                pos.y += Mathf.Abs(Mathf.Sin(poseTime * 8f)) * 0.05f;
                rot = Quaternion.Euler(0f, 0f, Mathf.Sin(poseTime * 8f) * 6f);
            }
            else if (pose == "Shoot")
            {
                float swing = Mathf.Sin(Mathf.Clamp01(poseTime / 0.35f) * Mathf.PI);
                rot = Quaternion.Euler(-14f * swing, 0f, 0f);
            }
            else
                pos.y += Mathf.Sin(poseTime * 2f) * 0.02f;
            body.localPosition = pos;
            body.localRotation = rot;
        }

        public void Hurt(float amount)
        {
            if (!IsAlive || amount <= 0f)
                return;
            Health = Mathf.Max(0f, Health - amount);
            if (Health <= 0f)
                Die();
        }

        void Die()
        {
            Health = 0f;
            if (controller != null)
                controller.enabled = false;
            foreach (var col in GetComponentsInChildren<Collider>())
                col.enabled = false;
            Destroy(gameObject, 2.5f);
        }

        EnemyBase NearestEnemy()
        {
            EnemyBase best = null;
            float bestDist = detectionRange;
            var found = FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] == null || !found[i].IsAlive)
                    continue;
                float dist = Vector3.Distance(transform.position, found[i].transform.position);
                if (dist > bestDist)
                    continue;
                bestDist = dist;
                best = found[i];
            }
            return best;
        }

        void BuildVisuals()
        {
            if (BlockoutVisual.Attach(transform, "AllyHybrid") != null)
            {
                var castBody = gameObject.AddComponent<CharacterController>();
                castBody.height = 1.75f;
                castBody.radius = 0.38f;
                castBody.center = new Vector3(0f, 0.88f, 0f);
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.85f, 0.55f);
            DropCollider(body.GetComponent<Collider>());
            var renderer = body.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(new Color(0.58f, 0.4f, 0.22f));

            var seam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seam.name = "Seam";
            seam.transform.SetParent(transform, false);
            seam.transform.localPosition = new Vector3(0f, 1.2f, 0.28f);
            seam.transform.localScale = new Vector3(0.4f, 0.06f, 0.06f);
            DropCollider(seam.GetComponent<Collider>());
            var seamRenderer = seam.GetComponent<Renderer>();
            if (seamRenderer != null)
                seamRenderer.sharedMaterial = PrototypeAssets.Unlit(new Color(0.95f, 0.9f, 0.75f));

            var neon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            neon.name = "Neon";
            neon.transform.SetParent(transform, false);
            neon.transform.localPosition = new Vector3(0.22f, 1.05f, 0f);
            neon.transform.localScale = new Vector3(0.05f, 0.55f, 0.05f);
            DropCollider(neon.GetComponent<Collider>());
            var neonRenderer = neon.GetComponent<Renderer>();
            if (neonRenderer != null)
                neonRenderer.sharedMaterial = PrototypeAssets.Unlit(new Color(0.3f, 0.95f, 1f));

            static void DropCollider(Collider col)
            {
                if (col == null)
                    return;
                if (Application.isPlaying)
                    Object.Destroy(col);
                else
                    Object.DestroyImmediate(col);
            }

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 0.88f, 0f);
        }

        public static void Count(out int alive, out int present)
        {
            alive = 0;
            present = 0;
            var found = Object.FindObjectsByType<AllyHybrid>(FindObjectsInactive.Include);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] == null || !found[i].gameObject.activeInHierarchy)
                    continue;
                present++;
                if (found[i].IsAlive)
                    alive++;
            }
        }
    }

    public class AllyBolt : MonoBehaviour
    {
        Vector3 velocity;
        float damage = 10f;
        float life = 2f;

        public static void Spawn(Vector3 origin, Vector3 direction, float damage)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "AllyBolt";
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * 0.14f;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(new Color(0.45f, 1f, 0.7f));
            var bolt = go.AddComponent<AllyBolt>();
            bolt.damage = damage;
            bolt.velocity = direction.normalized * 18f;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            float step = velocity.magnitude * Time.deltaTime;
            int mask = (1 << 8) | 1;
            if (Physics.SphereCast(transform.position, 0.1f, velocity.normalized, out var hit, step, mask, QueryTriggerInteraction.Ignore))
            {
                var enemy = hit.collider.GetComponentInParent<EnemyBase>();
                if (enemy != null && enemy.IsAlive)
                    enemy.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }
            transform.position += velocity * Time.deltaTime;
        }
    }

    public class AllyHud : MonoBehaviour
    {
        Text label;
        bool seen;

        public static void Ensure()
        {
            if (Object.FindAnyObjectByType<AllyHud>() != null)
                return;
            var go = new GameObject("AllyHud");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 18;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<AllyHud>().Build();
        }

        void Build()
        {
            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(transform, false);
            label = textGo.AddComponent<Text>();
            label.font = PrototypeAssets.Font;
            label.fontSize = 22;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = new Color(0.7f, 0.95f, 0.85f);
            label.raycastTarget = false;
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(28f, -78f);
            rt.sizeDelta = new Vector2(280f, 32f);
            label.gameObject.SetActive(false);
        }

        void Update()
        {
            AllyHybrid.Count(out int alive, out int present);
            if (!seen && present > 0)
            {
                var player = FindAnyObjectByType<PlayerMotor>();
                if (player != null)
                {
                    var allies = FindObjectsByType<AllyHybrid>(FindObjectsInactive.Exclude);
                    for (int i = 0; i < allies.Length; i++)
                    {
                        if (allies[i] == null)
                            continue;
                        if (Vector3.Distance(player.transform.position, allies[i].transform.position) < 28f)
                            seen = true;
                    }
                }
            }
            if (label == null)
                return;
            bool show = seen;
            if (label.gameObject.activeSelf != show)
                label.gameObject.SetActive(show);
            if (show)
                label.text = "СОЮЗНИКИ  " + alive;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Ensure();
        }
    }
}
