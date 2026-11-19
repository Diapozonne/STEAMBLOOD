using UnityEngine;

namespace Steamblood
{
    public class SparkBolt : MonoBehaviour
    {
        public float speed = 8f;
        public float damage = 8f;

        Vector3 direction;
        float life = 2.8f;

        public void Launch(Vector3 dir, float amount)
        {
            direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            damage = amount;
        }

        void Update()
        {
            Advance(Time.deltaTime);
        }

        public void Advance(float dt)
        {
            if (dt <= 0f)
                return;
            float step = speed * dt;
            int mask = (1 << 0) | (1 << 1) | (1 << 2);
            if (Physics.SphereCast(transform.position, 0.12f, direction, out RaycastHit hit, step, mask, QueryTriggerInteraction.Ignore))
            {
                var motor = hit.collider.GetComponentInParent<PlayerMotor>();
                if (motor != null)
                    EnemyBase.DamagePlayer(motor.GetComponent<PlayerResources>(), damage);
                Destroy(gameObject);
                return;
            }
            transform.position += direction * step;
            life -= dt;
            if (life <= 0f)
                Destroy(gameObject);
        }
    }
}
