using UnityEngine;

namespace Steamblood
{
    public class GearPose : MonoBehaviour
    {
        public string Clip { get; private set; } = "Idle";
        public bool Playing => Time.time < until;
        public float Swing
        {
            get
            {
                if (duration <= 0.01f || Time.time >= until)
                    return 0f;
                return Mathf.Sin(Mathf.Clamp01(1f - (until - Time.time) / duration) * Mathf.PI);
            }
        }

        float until;
        float duration;

        public static void Play(Component host, string clip, float seconds)
        {
            if (host == null || string.IsNullOrEmpty(clip) || seconds <= 0f)
                return;
            var motor = host.GetComponentInParent<PlayerMotor>();
            var target = motor != null ? motor.gameObject : host.gameObject;
            var pose = target.GetComponent<GearPose>();
            if (pose == null)
                pose = target.AddComponent<GearPose>();
            pose.Clip = clip;
            pose.duration = seconds;
            pose.until = Time.time + seconds;
            var link = target.GetComponent<GearAnimator>();
            if (link == null)
                link = target.AddComponent<GearAnimator>();
            link.Show(clip);
        }
    }

    public class GearAnimator : MonoBehaviour
    {
        Animator anim;
        string shown;

        void Awake()
        {
            var controller = Resources.Load<RuntimeAnimatorController>("Anim/AC_Gear");
            if (controller == null)
                return;
            var rig = new GameObject("GearRig");
            rig.transform.SetParent(transform, false);
            anim = rig.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
        }

        public void Show(string clip)
        {
            if (anim == null || clip == shown)
                return;
            int hash = Animator.StringToHash("Base Layer." + clip);
            if (!anim.HasState(0, hash))
                return;
            shown = clip;
            anim.CrossFade(hash, 0.05f, 0, 0f);
        }
    }
}
