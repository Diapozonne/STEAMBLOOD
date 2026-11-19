using UnityEngine;

namespace Steamblood
{
    public class EnemyAnimatorLink : MonoBehaviour
    {
        public string OverridePose = "Idle";

        Animator anim;
        string shown = "";

        void Start()
        {
            anim = Visual();
            if (anim != null)
                return;
            var enemy = GetComponent<EnemyBase>();
            var ally = GetComponent<AllyHybrid>();
            string key = enemy != null ? enemy.GetType().Name : ally != null ? "AllyHybrid" : null;
            if (key == null)
                return;
            var controller = Resources.Load<RuntimeAnimatorController>("Anim/AC_" + key);
            if (controller == null)
                return;
            var rig = new GameObject("AnimRig");
            rig.transform.SetParent(transform, false);
            anim = rig.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
        }

        Animator Visual()
        {
            var all = GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].runtimeAnimatorController == null)
                    continue;
                if (all[i].GetComponentInChildren<Renderer>(true) != null)
                    return all[i];
            }
            return null;
        }

        void LateUpdate()
        {
            if (anim == null)
                return;
            var enemy = GetComponent<EnemyBase>();
            string pose = enemy != null ? enemy.Pose : OverridePose;
            bool dead = pose == "Death";
            float speed = pose == "Run" ? 2f : pose == "Walk" ? 1f : 0f;
            if (HasParam("Speed"))
                anim.SetFloat("Speed", speed);
            if (HasParam("Dead"))
                anim.SetBool("Dead", dead);
            if (HasParam("Action"))
                anim.SetInteger("Action", dead ? 0 : ActionOf(pose));
            if (pose == shown)
                return;
            int hash = Animator.StringToHash(pose);
            if (!anim.HasState(0, hash))
                hash = Animator.StringToHash("Base Layer." + pose);
            if (!anim.HasState(0, hash))
                return;
            shown = pose;
            anim.CrossFade(hash, 0.08f, 0, 0f);
        }

        bool HasParam(string name)
        {
            var parameters = anim.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == name)
                    return true;
            }
            return false;
        }

        public static int ActionOf(string pose)
        {
            switch (pose)
            {
                case "Attack": return 1;
                case "Shoot": return 2;
                case "Jump": return 3;
                case "Stomp": return 4;
                case "Laser": return 5;
                case "Hook": return 6;
                case "Grab": return 7;
                case "Summon": return 8;
                case "PhaseChange": return 9;
                default: return 0;
            }
        }
    }
}
