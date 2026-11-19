using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(40)]
    public class WeaponStub : MonoBehaviour
    {
        public MovementSettings settings;
        public PlayerInputHandler input;
        public PlayerResources resources;
        public FinisherSystem finisher;
        public Camera view;
        public LayerMask hitMask = ~((1 << 2) | (1 << 5));

        void Awake()
        {
            input ??= GetComponent<PlayerInputHandler>();
            resources ??= GetComponent<PlayerResources>();
            finisher ??= GetComponent<FinisherSystem>();
            if (view == null)
                view = GetComponentInChildren<Camera>();
        }

        void Update()
        {
            if (input == null || !input.AttackPressed)
                return;
            if (Cursor.lockState != CursorLockMode.Locked)
                return;
            if (finisher != null && finisher.IsPerforming)
                return;
            if (resources != null && !resources.TryConsumeAmmo())
                return;

            float damage = settings != null ? settings.pistolDamage : 10f;
            if (view == null)
                return;

            Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (!Physics.Raycast(ray, out RaycastHit hit, 80f, hitMask, QueryTriggerInteraction.Ignore))
                return;

            var enemy = hit.collider.GetComponentInParent<EnemyDummy>();
            if (enemy == null)
                return;

            enemy.TakeDamage(damage);
            DamagePopup.Spawn(hit.point, damage);
        }
    }
}
