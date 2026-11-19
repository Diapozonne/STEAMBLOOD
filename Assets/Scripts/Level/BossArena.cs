using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    public class ArenaGate : MonoBehaviour
    {
    }

    [DefaultExecutionOrder(100)]
    public class BossArena : MonoBehaviour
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
        readonly List<ArenaGate> gates = new List<ArenaGate>();

        public int ClosedGates
        {
            get
            {
                int count = 0;
                for (int i = 0; i < gates.Count; i++)
                {
                    if (gates[i] != null && gates[i].gameObject.activeSelf)
                        count++;
                }
                return count;
            }
        }

        public EnemyBase Boss
        {
            get
            {
                for (int i = 0; i < members.Count; i++)
                {
                    if (members[i].enemy is IBoss)
                        return members[i].enemy;
                }
                return null;
            }
        }

        void Awake()
        {
            members.Clear();
            gates.Clear();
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
            var foundGates = GetComponentsInChildren<ArenaGate>(true);
            for (int i = 0; i < foundGates.Length; i++)
            {
                gates.Add(foundGates[i]);
                foundGates[i].gameObject.SetActive(false);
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
            TryArm(other);
        }

        void OnTriggerStay(Collider other)
        {
            TryArm(other);
        }

        void TryArm(Collider other)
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

        public bool Owns(EnemyBase enemy)
        {
            if (enemy == null)
                return false;
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i].enemy == enemy)
                    return true;
            }
            return false;
        }

        public virtual void NotifyDeath(EnemyBase enemy)
        {
            if (Completed || enemy is not IBoss)
                return;
            Completed = true;
            Started = false;
            AudioManager.Instance?.LeaveCombat();
            SetGates(false);
            BossHealthBar.Dismiss();
            UpgradePoints.Instance?.AddPoints(PointsFor(enemy));
            if (enemy is BossKotel)
                CutsceneManager.Play(CutsceneManager.Line("Алмайт", "Ты упорный, Хамер. Но упорство — не сила."), null, "АЛМАЙТ", new Color(0.15f, 0.16f, 0.2f), true);
            else if (enemy is BossGenerator)
                CutsceneManager.Play(CutsceneManager.Line("Алмайт", "Ты думаешь, ты воюешь со мной? Ты воюешь с идеей. Идеи не умирают."), null, "АЛМАЙТ", new Color(0.12f, 0.18f, 0.22f), true);
            else if (enemy is BossAlmight)
                SecondTableScene.Begin();
        }

        protected virtual int PointsFor(EnemyBase enemy)
        {
            if (enemy is BossExecutioner)
                return 20;
            if (enemy is BossAlmight)
                return 30;
            return 10;
        }

        public static void ResetOpen()
        {
            var arenas = Object.FindObjectsByType<BossArena>(FindObjectsInactive.Include);
            for (int i = 0; i < arenas.Length; i++)
            {
                if (arenas[i] != null && arenas[i].Started && !arenas[i].Completed)
                    arenas[i].ResetEncounter();
            }
        }

        void ApplyBegin()
        {
            if (Completed || Started)
                return;
            Started = true;
            AudioManager.Instance?.EnterCombat();
            AudioManager.Cue(a => a.Roar);
            for (int i = 0; i < members.Count; i++)
                Wake(members[i]);
            SetGates(true);
            var boss = Boss;
            if (boss != null)
                BossHealthBar.Present(boss);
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
            SetGates(false);
            BossHealthBar.Dismiss();
        }

        void SetGates(bool closed)
        {
            for (int i = 0; i < gates.Count; i++)
            {
                if (gates[i] != null)
                    gates[i].gameObject.SetActive(closed);
            }
        }

        static void Wake(Member member)
        {
            member.enemy.gameObject.SetActive(true);
            member.enemy.RestoreSpawn(member.position, member.rotation);
        }
    }
}
