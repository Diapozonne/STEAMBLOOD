using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(-5)]
    public class PlayerAutoPilot : MonoBehaviour
    {
        public float senseRange = 30f;
        public float holdRange = 8f;
        public bool invulnerable;

        PlayerMotor motor;
        WeaponManager guns;
        Transform aim;
        Vector3 lastPos;
        float stuck;
        float dashWait;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            guns = GetComponent<WeaponManager>();
            var go = new GameObject("CombatAim");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.55f, 0.2f);
            aim = go.transform;
        }

        void Update()
        {
            if (FlashbackManager.Instance == null || !FlashbackManager.Instance.Rewinding || motor == null)
                return;
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (motor == null)
                motor = GetComponent<PlayerMotor>();
            guns ??= GetComponent<WeaponManager>();
            motor.Autopilot = true;
            WeaponBase.AimSource = aim;

            EnemyBase target = Nearest();
            if (target == null)
            {
                motor.PilotMove = Vector2.zero;
                return;
            }

            Vector3 to = target.transform.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(to.normalized);
            if (aim != null)
            {
                Vector3 focus = target.transform.position + Vector3.up * 1.1f;
                aim.position = transform.position + Vector3.up * 1.55f;
                aim.LookAt(focus);
            }

            float prefer = guns != null && guns.Current is ShotgunRailgun ? 4f : holdRange;
            float forward = 0f;
            if (dist > prefer + 1.2f)
                forward = 1f;
            else if (dist < prefer - 2f)
                forward = -0.6f;
            motor.PilotMove = new Vector2(0f, forward);

            bool attacking = target.state == EnemyState.Attack;
            if (dashWait > 0f)
                dashWait -= dt;
            if (dashWait <= 0f && dist < 3.4f && (attacking || dist < 2.2f))
            {
                motor.PilotDash = true;
                dashWait = 0.9f;
            }

            float moved = Vector3.Distance(transform.position, lastPos);
            lastPos = transform.position;
            if (forward > 0.5f && moved < 0.04f)
                stuck += dt;
            else
                stuck = 0f;
            if (stuck > 0.7f)
            {
                motor.PilotJump = true;
                stuck = 0f;
            }

            var gun = guns != null ? guns.Current : null;
            if (gun == null)
                return;
            if (gun.Ammo <= 0)
                gun.Reload();
            else
                gun.Fire();
        }

        EnemyBase Nearest()
        {
            EnemyBase best = null;
            float bestDist = senseRange;
            foreach (var enemy in FindObjectsByType<EnemyBase>())
            {
                if (enemy == null || !enemy.IsAlive)
                    continue;
                float dist = Vector3.Distance(transform.position, enemy.transform.position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = enemy;
                }
            }
            return best;
        }
    }
}
