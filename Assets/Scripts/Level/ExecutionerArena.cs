using UnityEngine;

namespace Steamblood
{
    public class ExecutionerArena : MonoBehaviour
    {
        Transform press;
        Transform shredder;
        Transform lever;
        BossArena arena;
        BossExecutioner boss;
        float cycle = 2.2f;
        float slamCd;
        bool slammed;
        bool shredded;

        public int PressHits { get; private set; }
        public bool Shredded => shredded;

        void Awake()
        {
            arena = GetComponent<BossArena>();
            if (press == null)
                press = transform.Find("Press");
            if (shredder == null)
                shredder = transform.Find("Shredder");
            if (press != null && press.GetComponent<Press>() == null)
            {
                var plate = press.gameObject.AddComponent<Press>();
                plate.externalMotion = true;
            }
            if (shredder != null && shredder.GetComponent<Shredder>() == null)
                shredder.gameObject.AddComponent<Shredder>();
        }

        void Update()
        {
            if (arena != null && !arena.Started)
                return;
            if (boss == null)
                boss = GetComponentInChildren<BossExecutioner>(true);
            if (press == null)
                return;
            bool rush = PlayerNear(lever, 1.8f);
            cycle += Time.deltaTime * (rush ? 2.4f : 0.85f);
            float wave = Mathf.Sin(cycle);
            float height = Mathf.Lerp(1.35f, 6.2f, wave * 0.5f + 0.5f);
            var pos = press.position;
            bool falling = height < pos.y;
            pos.y = height;
            press.position = pos;
            if (falling && height < 1.7f && !slammed)
            {
                slammed = true;
                Crush();
            }
            if (height > 3.5f)
                slammed = false;
            if (boss != null && boss.IsAlive && ArmRipSequence.Disarmed && !shredded && Flat(boss.transform.position, shredder) < 2.3f)
            {
                shredded = true;
                boss.TakeDamage(520f);
            }
        }

        public void Build(Vector3 center)
        {
            press = Box("Press", center + new Vector3(-7f, 6f, 2f), new Vector3(3.2f, 1.1f, 3.2f), new Color(0.55f, 0.28f, 0.14f));
            shredder = Disc("Shredder", center + new Vector3(7f, 0.08f, 6f), 4.4f, new Color(0.85f, 0.15f, 0.08f));
            lever = Box("Lever", center + new Vector3(-7f, 1.1f, -8f), new Vector3(0.35f, 1.6f, 0.35f), new Color(0.85f, 0.72f, 0.28f));
            var leverBase = Box("LeverBase", center + new Vector3(-7f, 0.4f, -8f), new Vector3(1.2f, 0.8f, 1.2f), new Color(0.35f, 0.24f, 0.14f));
            press.SetParent(transform, true);
            shredder.SetParent(transform, true);
            lever.SetParent(transform, true);
            leverBase.SetParent(transform, true);
        }

        void Crush()
        {
            if (boss == null || !boss.IsAlive || press == null)
                return;
            if (Flat(boss.transform.position, press) > 2.5f)
                return;
            boss.TakeDamage(220f);
            PressHits++;
            press.GetComponent<Press>()?.Slam();
        }

        static bool PlayerNear(Transform target, float radius)
        {
            if (target == null)
                return false;
            var player = FindAnyObjectByType<PlayerMotor>();
            return player != null && Flat(player.transform.position, target) <= radius;
        }

        static float Flat(Vector3 a, Transform b)
        {
            if (b == null)
                return 99f;
            a.y = 0f;
            Vector3 c = b.position;
            c.y = 0f;
            return Vector3.Distance(a, c);
        }

        static Transform Box(string objectName, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            go.transform.position = position;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(color);
            return go.transform;
        }

        static Transform Disc(string objectName, Vector3 position, float diameter, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = objectName;
            go.transform.position = position;
            go.transform.localScale = new Vector3(diameter, 0.04f, diameter);
            var col = go.GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
            EnemyBase.Paint(go, color, true);
            return go.transform;
        }
    }
}
