using UnityEngine;

namespace Steamblood
{
    public class FactoryRouteCheck : MonoBehaviour
    {
        void Start()
        {
            StartCoroutine(Run());
        }

        System.Collections.IEnumerator Run()
        {
            yield return null;
            yield return new WaitForFixedUpdate();
            Physics.SyncTransforms();
            int holes = 0;
            int blocks = 0;
            string where = "";
            for (float z = 2f; z <= 162f; z += 2f)
            {
                var feet = new Vector3(0f, 0.08f, z);
                if (!Physics.Raycast(feet + Vector3.up * 3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                    holes++;
                var hit = Blocker(feet);
                if (hit == null)
                    continue;
                blocks++;
                if (blocks <= 12)
                    where += z.ToString("0") + ":" + hit.name + " ";
            }

            int stuck = 0;
            string who = "";
            var enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (enemy == null)
                    continue;
                var hit = Blocker(enemy.transform.position);
                if (hit == null)
                    continue;
                stuck++;
                if (stuck <= 8)
                    who += enemy.name + "@" + hit.name + " ";
            }

            int open = 0;
            string gaps = "";
            for (float z = 1f; z <= 164f; z += 2f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (float y = 1.2f; y <= 5.5f; y += 2.15f)
                    {
                        if (Physics.Raycast(new Vector3(0f, y, z), Vector3.right * side, 26f, ~0, QueryTriggerInteraction.Ignore))
                            continue;
                        open++;
                        if (open <= 12)
                            gaps += side + ":" + y.ToString("0.0") + "@" + z.ToString("0") + " ";
                    }
                }
            }

            bool startClosed = Physics.Raycast(new Vector3(0f, 2f, 2f), Vector3.back, 8f, ~0, QueryTriggerInteraction.Ignore);
            bool arenaClosed = Physics.Raycast(new Vector3(0f, 2f, 158f), Vector3.forward, 12f, ~0, QueryTriggerInteraction.Ignore);
            Debug.Log($"FactoryRoute holes {holes}, center blocks {blocks} [{where}], enemies in walls {stuck} [{who}], side gaps {open} [{gaps}], caps {startClosed}/{arenaClosed}");
        }

        static Collider Blocker(Vector3 feet)
        {
            var hits = Physics.OverlapCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.45f, 0.34f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (hit == null || hit.isTrigger)
                    continue;
                if (hit.GetComponentInParent<PlayerMotor>() != null)
                    continue;
                if (hit.GetComponentInParent<EnemyBase>() != null)
                    continue;
                if (hit.bounds.max.y < 0.35f)
                    continue;
                return hit;
            }
            return null;
        }
    }
}
