using UnityEngine;

namespace Steamblood
{
    public class EnemyDodge : MonoBehaviour
    {
        public const float BurstTime = 0.2f;
        public const float Cooldown = 1.5f;
        public const float ShotRadius = 15f;

        public bool Bursting => burst > 0f;
        public Vector3 Planar => planar;
        public int Bursts { get; private set; }

        EnemyBase body;
        float burst;
        float cooldown;
        Vector3 planar;
        float rocketScan;

        void Awake()
        {
            body = GetComponent<EnemyBase>();
        }

        void OnEnable()
        {
            EnemySignals.Gunshot += OnGunshot;
            EnemySignals.Dash += OnDash;
            EnemySignals.Ultimate += OnUltimate;
        }

        void OnDisable()
        {
            EnemySignals.Gunshot -= OnGunshot;
            EnemySignals.Dash -= OnDash;
            EnemySignals.Ultimate -= OnUltimate;
        }

        public void Tick(float dt)
        {
            if (cooldown > 0f)
                cooldown -= dt;
            if (burst > 0f)
            {
                burst -= dt;
                if (burst <= 0f)
                    planar = Vector3.zero;
            }
            rocketScan -= dt;
            if (rocketScan <= 0f)
            {
                rocketScan = 0.15f;
                WatchRockets();
            }
        }

        void OnGunshot(Vector3 origin, Vector3 direction)
        {
            if (!Ready() || body == null)
                return;
            Vector3 flatDir = direction;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude < 0.001f)
                return;
            flatDir.Normalize();
            Vector3 to = transform.position - origin;
            to.y = 0f;
            float along = Vector3.Dot(to, flatDir);
            if (along < 0.4f || along > ShotRadius)
                return;
            Vector3 closest = origin + flatDir * along;
            closest.y = transform.position.y;
            if (Vector3.Distance(transform.position, closest) > 2.4f)
                return;
            if (Random.value > body.dodgeChance)
                return;
            Vector3 side = Vector3.Cross(Vector3.up, flatDir);
            if (Random.value < 0.5f)
                side = -side;
            Begin(side);
        }

        void OnDash(Vector3 position, Vector3 direction)
        {
            if (!Ready() || body == null)
                return;
            Vector3 flatDir = direction;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude < 0.001f)
                return;
            flatDir.Normalize();
            Vector3 to = transform.position - position;
            to.y = 0f;
            if (to.magnitude > 8f || Vector3.Dot(to.normalized, flatDir) < 0.4f)
                return;
            if (Random.value > body.dodgeChance)
                return;
            Vector3 side = Vector3.Cross(Vector3.up, flatDir);
            Vector3 away = Random.value < 0.5f ? -flatDir : (Random.value < 0.5f ? side : -side);
            Begin(away);
        }

        void OnUltimate(Vector3 position)
        {
            if (!Ready() || body == null)
                return;
            Vector3 away = transform.position - position;
            away.y = 0f;
            if (away.magnitude > ShotRadius || away.sqrMagnitude < 0.01f)
                return;
            Begin(away.normalized);
        }

        void WatchRockets()
        {
            if (body == null || body.dodgeChance <= 0f || Bursting || cooldown > 0f)
                return;
            ImplantShot shot = NearestShot();
            if (shot != null && shot.homing && Closing(shot.transform.position, shot.Flight))
            {
                Answer(shot.transform.position, shot.gameObject);
                return;
            }
            var rockets = FindObjectsByType<AutomatonRocket>(FindObjectsInactive.Exclude);
            for (int i = 0; i < rockets.Length; i++)
            {
                var rocket = rockets[i];
                if (rocket == null || !rocket.Homing)
                    continue;
                if (!Closing(rocket.transform.position, rocket.Flight))
                    continue;
                Answer(rocket.transform.position, rocket.gameObject);
                return;
            }
        }

        void Answer(Vector3 from, GameObject threat)
        {
            bool ranged = GetComponent<EnemyCover>() != null;
            if (ranged && Random.value < 0.55f)
            {
                FeelVfx.Sparks(from);
                if (threat != null)
                    Destroy(threat);
                cooldown = 0.4f;
                return;
            }
            if (Random.value > body.dodgeChance)
                return;
            Vector3 away = transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = transform.right;
            Begin(away.normalized);
        }

        bool Closing(Vector3 from, Vector3 velocity)
        {
            Vector3 to = transform.position - from;
            if (to.magnitude > 12f || velocity.sqrMagnitude < 0.01f)
                return false;
            return Vector3.Dot(velocity.normalized, to.normalized) > 0.35f;
        }

        ImplantShot NearestShot()
        {
            var shots = FindObjectsByType<ImplantShot>(FindObjectsInactive.Exclude);
            ImplantShot best = null;
            float bestDist = 12f;
            for (int i = 0; i < shots.Length; i++)
            {
                if (shots[i] == null)
                    continue;
                float dist = Vector3.Distance(transform.position, shots[i].transform.position);
                if (dist >= bestDist)
                    continue;
                bestDist = dist;
                best = shots[i];
            }
            return best;
        }

        bool Ready()
        {
            return body != null && body.IsAlive && body.dodgeChance > 0.001f && !Bursting && cooldown <= 0f;
        }

        void Begin(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                return;
            planar = direction.normalized * Mathf.Max(1f, body.moveSpeed) * 2f;
            burst = BurstTime;
            cooldown = Cooldown;
            Bursts++;
        }
    }
}
