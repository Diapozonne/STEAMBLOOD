using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(-50)]
    public class FactionAggro : MonoBehaviour
    {
        public Transform Target { get; private set; }
        EnemyBase body;

        void Awake()
        {
            body = GetComponent<EnemyBase>();
        }

        void Update()
        {
            if (body == null)
                body = GetComponent<EnemyBase>();
            if (body == null || !body.IsAlive)
            {
                Target = null;
                return;
            }
            Target = body.FindTarget();
        }
    }
}
