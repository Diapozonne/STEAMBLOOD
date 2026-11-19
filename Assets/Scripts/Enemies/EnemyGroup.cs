using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    public class EnemyGroup : MonoBehaviour
    {
        public float SpeedMul { get; private set; } = 1f;
        public float CooldownMul { get; private set; } = 1f;

        EnemyBase body;
        float rageUntil;
        float strikeUntil;
        static int nextId = 1;

        void Awake()
        {
            body = GetComponent<EnemyBase>();
        }

        void OnEnable()
        {
            Claim();
        }

        public bool MayStrike()
        {
            if (body == null || body.faction == Faction.Feral || body.groupId == 0)
                return true;
            if (Time.time < strikeUntil)
                return true;
            if (NeighborHurt())
                return true;
            int strikers = 0;
            float myDist = DistToTarget();
            int closer = 0;
            var all = FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude);
            for (int i = 0; i < all.Length; i++)
            {
                var other = all[i];
                if (!SamePack(other))
                    continue;
                var group = other.GetComponent<EnemyGroup>();
                if (group != null && Time.time < group.strikeUntil)
                    strikers++;
                if (other != body && group != null && DistOf(other) < myDist - 0.35f)
                    closer++;
            }
            if (strikers >= 2)
                return false;
            if (closer >= 2)
                return false;
            strikeUntil = Time.time + 1.4f;
            return true;
        }

        public void NotifyDown()
        {
            var all = FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude);
            for (int i = 0; i < all.Length; i++)
            {
                var other = all[i];
                if (!SamePack(other) || other == body)
                    continue;
                if (Vector3.Distance(transform.position, other.transform.position) > 15f)
                    continue;
                var group = other.GetComponent<EnemyGroup>();
                if (group != null)
                    group.rageUntil = Time.time + 8f;
            }
        }

        public void Tick()
        {
            SpeedMul = Time.time < rageUntil ? 1.25f : 1f;
            CooldownMul = Time.time < rageUntil ? 0.75f : 1f;
        }

        void Claim()
        {
            if (body == null || body is IBoss || body.groupId != 0)
                return;
            int join = 0;
            var all = FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude);
            for (int i = 0; i < all.Length; i++)
            {
                var other = all[i];
                if (other == null || other == body || other is IBoss || other.faction != body.faction)
                    continue;
                if (other.groupId == 0)
                    continue;
                if (Vector3.Distance(transform.position, other.transform.position) > 15f)
                    continue;
                join = other.groupId;
                break;
            }
            body.groupId = join != 0 ? join : nextId++;
            if (join != 0)
                return;
            var stack = new List<EnemyBase> { body };
            for (int n = 0; n < stack.Count; n++)
            {
                var current = stack[n];
                for (int i = 0; i < all.Length; i++)
                {
                    var other = all[i];
                    if (other == null || other == current || other is IBoss || other.groupId != 0)
                        continue;
                    if (other.faction != body.faction)
                        continue;
                    if (Vector3.Distance(current.transform.position, other.transform.position) > 15f)
                        continue;
                    other.groupId = body.groupId;
                    stack.Add(other);
                }
            }
        }

        bool SamePack(EnemyBase other)
        {
            return other != null && other != body && other.IsAlive && other.groupId == body.groupId && other.faction == body.faction;
        }

        bool NeighborHurt()
        {
            var all = FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude);
            for (int i = 0; i < all.Length; i++)
            {
                var other = all[i];
                if (!SamePack(other))
                    continue;
                if (Vector3.Distance(transform.position, other.transform.position) > 15f)
                    continue;
                if (other.currentHealth / Mathf.Max(1f, other.maxHealth) < 0.5f)
                    return true;
            }
            return false;
        }

        float DistToTarget()
        {
            return DistOf(body);
        }

        static float DistOf(EnemyBase enemy)
        {
            var aggro = enemy.GetComponent<FactionAggro>();
            if (aggro == null || aggro.Target == null)
                return 999f;
            Vector3 delta = aggro.Target.position - enemy.transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }
    }
}
