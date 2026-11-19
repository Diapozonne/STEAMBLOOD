using UnityEngine;

namespace Steamblood
{
    public class EnemyAwareness : MonoBehaviour
    {
        public float SpeedMul { get; private set; } = 1f;
        public float CooldownMul { get; private set; } = 1f;
        public bool Rushing => rush > 0f;
        public bool Retreating => retreat > 0f;
        public bool Alarmed => aimTime >= 1f;
        public float AimTime => aimTime;
        public float rushChance = 0.5f;

        EnemyBase body;
        float aimTime;
        float rush;
        float retreat;
        Vector3 away;
        Vector3 lure;
        float lureTime;
        float noticed;

        void Awake()
        {
            body = GetComponent<EnemyBase>();
        }

        void OnEnable()
        {
            EnemySignals.Reload += OnReload;
            EnemySignals.Noise += OnNoise;
            EnemySignals.Ultimate += OnUltimate;
        }

        void OnDisable()
        {
            EnemySignals.Reload -= OnReload;
            EnemySignals.Noise -= OnNoise;
            EnemySignals.Ultimate -= OnUltimate;
        }

        public void Tick(float dt, PlayerMotor player)
        {
            SpeedMul = 1f;
            CooldownMul = 1f;
            if (rush > 0f)
                rush -= dt;
            if (retreat > 0f)
                retreat -= dt;
            if (lureTime > 0f)
                lureTime -= dt;
            if (noticed > 0f)
                noticed -= dt;
            WatchAim(dt, player);
            if (Alarmed || noticed > 0f)
                SpeedMul *= 1.15f;
            if (player != null)
            {
                var resources = player.GetComponent<PlayerResources>();
                if (resources != null && resources.MaxHealth > 1f && resources.Health / resources.MaxHealth < 0.25f && resources.Health > 0.5f)
                {
                    SpeedMul *= 1.2f;
                    CooldownMul *= 0.8f;
                }
            }
            if (Alarmed)
                GetComponent<EnemyCover>()?.Demand();
        }

        public Vector3 RetreatWish(float speed)
        {
            if (away.sqrMagnitude < 0.01f)
                return Vector3.zero;
            return away.normalized * speed;
        }

        public Vector3 RushWish(float speed)
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            if (player == null)
                return Vector3.zero;
            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.04f)
                return Vector3.zero;
            return to.normalized * speed * 1.45f;
        }

        public bool HasLure => lureTime > 0f;

        public Vector3 LureWish(float speed)
        {
            Vector3 to = lure - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.25f || to.magnitude > 30f)
                return Vector3.zero;
            return to.normalized * speed;
        }

        void WatchAim(float dt, PlayerMotor player)
        {
            var cam = Camera.main;
            if (cam == null || body == null || !body.IsAlive || player == null)
            {
                aimTime = 0f;
                return;
            }
            Vector3 to = transform.position + Vector3.up * 1.1f - cam.transform.position;
            float dist = to.magnitude;
            if (dist > 32f || dist < 0.5f)
            {
                aimTime = 0f;
                return;
            }
            if (Vector3.Angle(cam.transform.forward, to) < 7f)
                aimTime += dt;
            else
                aimTime = Mathf.Max(0f, aimTime - dt * 2f);
        }

        void OnReload(Vector3 position)
        {
            if (body == null || !body.IsAlive || Rushing)
                return;
            if (Vector3.Distance(transform.position, position) > 20f)
                return;
            if (Random.value > rushChance)
                return;
            rush = 0.75f;
        }

        void OnUltimate(Vector3 position)
        {
            if (body == null || !body.IsAlive)
                return;
            if (Vector3.Distance(transform.position, position) > 16f)
                return;
            retreat = 1.5f;
            away = transform.position - position;
            away.y = 0f;
        }

        void OnNoise(Vector3 position)
        {
            if (body == null || !body.IsAlive)
                return;
            if (Vector3.Distance(transform.position, position) > 30f)
                return;
            lure = position;
            lureTime = 3f;
        }
    }
}
