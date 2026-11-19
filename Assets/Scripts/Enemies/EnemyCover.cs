using UnityEngine;

namespace Steamblood
{
    public enum CoverPhase
    {
        Idle,
        Seek,
        Hide,
        Peek
    }

    public class EnemyCover : MonoBehaviour
    {
        public CoverPhase Phase { get; private set; }
        public bool Driving => !held && (Phase == CoverPhase.Seek || Phase == CoverPhase.Hide);
        public bool AllowFire => Phase != CoverPhase.Hide;
        public int Seeks { get; private set; }

        EnemyBase body;
        Transform spot;
        float timer;
        float scan;
        bool held;

        void Awake()
        {
            body = GetComponent<EnemyBase>();
        }

        void OnEnable()
        {
            EnemySignals.Gunshot += OnGunshot;
            CoverMarks.Ensure();
        }

        void OnDisable()
        {
            EnemySignals.Gunshot -= OnGunshot;
        }

        public void Demand()
        {
            if (Phase == CoverPhase.Idle)
                BeginSeek();
        }

        public void Tick(float dt)
        {
            if (body == null || !body.IsAlive)
                return;
            var discharger = GetComponent<Discharger>();
            held = discharger != null && (discharger.IsTelegraphing || discharger.IsVulnerable);
            if (held)
                return;
            scan -= dt;
            float hp = body.currentHealth / Mathf.Max(1f, body.maxHealth);
            if (Phase == CoverPhase.Idle)
            {
                if (hp < 0.5f && scan <= 0f)
                {
                    scan = 0.4f;
                    BeginSeek();
                }
                return;
            }
            if (spot == null)
            {
                Phase = CoverPhase.Idle;
                return;
            }
            if (Phase == CoverPhase.Seek)
            {
                if (Flat(spot.position) < 1.25f)
                {
                    Phase = CoverPhase.Hide;
                    timer = hp < 0.25f ? 4f : 2f;
                }
                return;
            }
            timer -= dt;
            if (timer > 0f)
                return;
            if (Phase == CoverPhase.Hide)
            {
                Phase = CoverPhase.Peek;
                timer = hp < 0.25f ? 0.45f : 1.1f;
                return;
            }
            if (hp < 0.5f)
            {
                Phase = CoverPhase.Hide;
                timer = hp < 0.25f ? 4f : 2f;
            }
            else
                Phase = CoverPhase.Idle;
        }

        public Vector3 Wish(float speed)
        {
            if (spot == null || Phase != CoverPhase.Seek)
                return Vector3.zero;
            Vector3 to = spot.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.04f)
                return Vector3.zero;
            return to.normalized * speed;
        }

        void OnGunshot(Vector3 origin, Vector3 direction)
        {
            if (body == null || !body.IsAlive || Phase != CoverPhase.Idle)
                return;
            Vector3 flat = direction;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.001f)
                return;
            flat.Normalize();
            Vector3 to = transform.position - origin;
            to.y = 0f;
            float along = Vector3.Dot(to, flat);
            if (along < 0f || along > 28f)
                return;
            if (Vector3.Distance(transform.position, origin + flat * along) > 1.6f)
                return;
            BeginSeek();
        }

        void BeginSeek()
        {
            var next = Pick();
            if (next == null)
                return;
            spot = next;
            Phase = CoverPhase.Seek;
            Seeks++;
        }

        Transform Pick()
        {
            Transform best = null;
            float bestDist = 10f;
            var found = GameObject.FindGameObjectsWithTag("Cover");
            var threat = body != null && body.AimPoint != null ? ThreatPosition() : transform.position;
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] == null)
                    continue;
                float dist = Flat(found[i].transform.position);
                if (dist > bestDist)
                    continue;
                bestDist = dist;
                best = found[i].transform;
            }
            if (best == null)
                return null;
            Vector3 away = best.position - threat;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = transform.right;
            var slot = best.Find("Slot");
            if (slot == null)
            {
                var go = new GameObject("Slot");
                go.transform.SetParent(best, false);
                go.transform.position = best.position + away.normalized * 1.15f;
                slot = go.transform;
            }
            return slot;
        }

        Vector3 ThreatPosition()
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            if (player != null)
                return player.transform.position;
            return transform.position + transform.forward;
        }

        float Flat(Vector3 world)
        {
            Vector3 delta = world - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }
    }

    public static class CoverMarks
    {
        static bool ready;

        public static void Ensure()
        {
            if (ready)
                return;
            ready = true;
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            int cyber = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null || all[i].name != "Cover")
                    continue;
                all[i].gameObject.tag = "Cover";
                if (all[i].position.z > 70f && all[i].position.z < 140f)
                    cyber++;
            }
            if (cyber > 0)
                return;
            Cube(new Vector3(-6f, 1f, 88f));
            Cube(new Vector3(6f, 1f, 102f));
            Cube(new Vector3(-4f, 1f, 116f));
        }

        static void Cube(Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Cover";
            go.tag = "Cover";
            go.transform.position = position;
            go.transform.localScale = new Vector3(1.4f, 2.2f, 1.4f);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(new Color(0.35f, 0.32f, 0.3f));
        }
    }
}
