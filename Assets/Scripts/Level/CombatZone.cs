using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(100)]
    public class CombatZone : MonoBehaviour
    {
        public bool Started { get; private set; }
        public bool Completed { get; private set; }
        bool arm;
        bool disarm;

        struct Member
        {
            public EnemyBase enemy;
            public Vector3 position;
            public Quaternion rotation;
        }

        readonly List<Member> members = new List<Member>();

        public int Count => members.Count;

        public int Alive
        {
            get
            {
                int count = 0;
                for (int i = 0; i < members.Count; i++)
                {
                    var enemy = members[i].enemy;
                    if (enemy != null && enemy.IsAlive && enemy.gameObject.activeInHierarchy)
                        count++;
                }
                return count;
            }
        }

        void Awake()
        {
            var found = GetComponentsInChildren<EnemyBase>(true);
            for (int i = 0; i < found.Length; i++)
            {
                var enemy = found[i];
                members.Add(new Member
                {
                    enemy = enemy,
                    position = enemy.transform.position,
                    rotation = enemy.transform.rotation
                });
                enemy.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (disarm)
            {
                disarm = false;
                arm = false;
                ApplyReset();
            }
            if (!arm)
                return;
            arm = false;
            ApplyBegin();
        }

        void OnTriggerEnter(Collider other)
        {
            if (other == null || other.GetComponentInParent<PlayerMotor>() == null)
                return;
            if (FlashbackManager.Cutscene)
                return;
            Begin();
        }

        public void Begin()
        {
            if (Completed || Started)
                return;
            arm = true;
        }

        public void ResetEncounter()
        {
            if (Completed)
                return;
            Started = false;
            arm = false;
            disarm = true;
        }

        void ApplyBegin()
        {
            if (Completed || Started)
                return;
            Started = true;
            AudioManager.Instance?.EnterCombat();
            for (int i = 0; i < members.Count; i++)
                Wake(members[i]);
        }

        void ApplyReset()
        {
            if (Completed)
                return;
            if (Started)
                AudioManager.Instance?.LeaveCombat();
            Started = false;
            for (int i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (member.enemy == null)
                    continue;
                Wake(member);
                member.enemy.gameObject.SetActive(false);
            }
        }

        public void NotifyDeath(EnemyBase enemy)
        {
            if (!Started || Completed || enemy == null)
                return;
            for (int i = 0; i < members.Count; i++)
            {
                var other = members[i].enemy;
                if (other != null && other.IsAlive)
                    return;
            }
            Completed = true;
            Started = false;
            AudioManager.Instance?.LeaveCombat();
            UpgradePoints.Instance?.AddPoints(3);
        }

        public static void ResetOpenFights()
        {
            var zones = Object.FindObjectsByType<CombatZone>(FindObjectsInactive.Include);
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] != null && zones[i].Started && !zones[i].Completed)
                    zones[i].ResetEncounter();
            }
        }

        static void Wake(Member member)
        {
            member.enemy.gameObject.SetActive(true);
            member.enemy.RestoreSpawn(member.position, member.rotation);
        }
    }
}
