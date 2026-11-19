using UnityEngine;

namespace Steamblood
{
    public class HamerAnimator : MonoBehaviour
    {
        Animator anim;
        string shown = "";

        void Start()
        {
            var all = GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].runtimeAnimatorController != null)
                {
                    anim = all[i];
                    return;
                }
            }
        }

        void LateUpdate()
        {
            if (anim == null || anim.runtimeAnimatorController == null)
                return;
            var motor = GetComponentInParent<PlayerMotor>();
            if (motor == null)
                return;

            string clip = "Idle";
            var resources = motor.GetComponent<PlayerResources>();
            var pose = motor.GetComponent<GearPose>();
            var finisher = motor.GetComponent<FinisherSystem>();
            if (resources != null && resources.Health <= 0.01f)
                clip = "Death";
            else if (finisher != null && finisher.IsPerforming)
                clip = "Finisher";
            else if (pose != null && pose.Playing)
                clip = pose.Clip;
            else if (motor.IsDashing)
                clip = "Dash";
            else if (motor.IsSliding)
                clip = "Slide";
            else if (motor.IsWallRunning)
                clip = "WallRun";
            else if (!motor.IsGrounded)
                clip = "Jump";
            else if (motor.PlanarSpeed > 10f)
                clip = "Run";
            else if (motor.PlanarSpeed > 0.4f)
                clip = "Walk";
            else if (RageSystem.Instance != null && RageSystem.Instance.Active)
                clip = "Rage";

            if (clip == shown)
                return;
            int hash = Animator.StringToHash(clip);
            if (!anim.HasState(0, hash))
                hash = Animator.StringToHash("Base Layer." + clip);
            if (!anim.HasState(0, hash))
                return;
            shown = clip;
            anim.CrossFade(hash, 0.08f, 0, 0f);
        }
    }
}
