using UnityEngine;

namespace Steamblood
{
    // Pose on top of a fixed anchor. The root stays parented to the actor;
    // camera bob, FOV and roll stay on the camera.
    public class BlockoutMotion : MonoBehaviour
    {
        public enum Kind
        {
            Player,
            Enemy,
            Drone
        }

        public Kind kind;
        public float Dip;
        Vector3 restPos;
        Quaternion restRot;
        Vector3 restScale = Vector3.one;
        float phase;
        float clipTime;
        float deadTime = -1f;
        string shown = "";
        bool ready;

        void Awake()
        {
            CaptureRest();
        }

        public void CaptureRest()
        {
            restPos = transform.localPosition;
            restRot = transform.localRotation;
            restScale = transform.localScale;
            ready = true;
        }

        void LateUpdate()
        {
            if (!ready)
                CaptureRest();

            phase += Time.deltaTime;
            Vector3 pos = restPos;
            Quaternion spin = Quaternion.identity;
            float pulse = 1f;
            if (kind == Kind.Player)
                PosePlayer(ref pos, ref spin);
            else
                PoseActor(ref pos, ref spin, ref pulse);

            var giant = GetComponentInParent<GiantAutomaton>();
            if (giant != null && giant.Hull == transform)
                pos.y = giant.HullBaseY + (pos.y - restPos.y);

            pos.y += Dip;
            transform.localPosition = pos;
            transform.localRotation = spin * restRot;
            if (kind != Kind.Player)
                transform.localScale = restScale * pulse;
        }

        void PosePlayer(ref Vector3 pos, ref Quaternion spin)
        {
            var motor = GetComponentInParent<PlayerMotor>();
            float breath = Mathf.Sin(phase * 1.8f);
            float pitch = breath * 1.4f;
            float roll = 0f;
            float yaw = Mathf.Sin(phase * 0.6f) * 1.2f;

            if (motor != null)
            {
                float speed = motor.PlanarSpeed;
                if (motor.IsDashing)
                {
                    pitch += 16f;
                    pos.z += 0.06f;
                }
                else if (motor.IsSliding)
                {
                    pitch += 28f;
                    pos.y -= 0.18f;
                }
                else if (motor.IsWallRunning)
                    roll += 14f;
                else if (!motor.IsGrounded)
                {
                    pitch -= 12f;
                    pos.y += 0.04f;
                }
                else if (speed > 10f)
                {
                    float step = Mathf.Sin(phase * 12f);
                    pitch += 8f;
                    roll += step * 6f;
                    yaw += step * 3f;
                    pos.y += Mathf.Abs(step) * 0.045f;
                }
                else if (speed > 0.4f)
                {
                    float step = Mathf.Sin(phase * 7.5f);
                    pitch += 4f;
                    roll += step * 4f;
                    pos.y += Mathf.Abs(step) * 0.03f;
                }
                else
                    pos.y += breath * 0.012f;
            }

            if (RageSystem.Instance != null && RageSystem.Instance.Active)
                yaw += Mathf.Sin(phase * 32f) * 2.4f;

            var finisher = GetComponentInParent<FinisherSystem>();
            if (finisher != null && finisher.IsPerforming)
            {
                pitch -= 22f;
                pos.z += 0.08f;
            }

            spin = Quaternion.Euler(pitch, yaw, roll);
        }

        void PoseActor(ref Vector3 pos, ref Quaternion spin, ref float pulse)
        {
            var enemy = GetComponentInParent<EnemyBase>();
            string pose = enemy != null ? enemy.Pose : "Idle";
            if (pose != shown)
            {
                shown = pose;
                clipTime = 0f;
                if (pose != "Death")
                    deadTime = -1f;
            }
            clipTime += Time.deltaTime;
            float strike = Strike(clipTime);

            if (pose == "Death")
            {
                if (deadTime < 0f)
                    deadTime = 0f;
                deadTime += Time.deltaTime;
                float fall = Ease(deadTime / 0.42f);
                pos += new Vector3(0.16f * fall, -0.62f * fall, 0.08f * fall);
                spin = Quaternion.Euler(78f * fall, 18f * fall, 34f * fall);
                pulse = Mathf.Lerp(1f, 0.88f, fall);
                return;
            }

            switch (pose)
            {
                case "Walk":
                    Step(ref pos, ref spin, ref pulse, 7.2f, 0.1f, 5f, 11f);
                    break;
                case "Run":
                    Step(ref pos, ref spin, ref pulse, 12f, 0.16f, 14f, 16f);
                    pos.z += 0.05f;
                    break;
                case "Jump":
                    pos.y += 0.22f;
                    spin = Quaternion.Euler(-28f, 0f, 0f);
                    pulse = 0.96f;
                    break;
                case "Attack":
                {
                    float wind = clipTime < 0.14f ? Ease(clipTime / 0.14f) : Ease(1f - Mathf.Clamp01((clipTime - 0.14f) / 0.1f));
                    pos.z += -0.1f * wind + 0.34f * strike;
                    pos.y += 0.06f * wind - 0.05f * strike;
                    spin = Quaternion.Euler(16f * wind - 48f * strike, 10f * strike, -8f * strike);
                    break;
                }
                case "Shoot":
                {
                    float snap = clipTime < 0.06f ? clipTime / 0.06f : Mathf.Exp(-(clipTime - 0.06f) * 10f);
                    pos.z -= 0.14f * snap;
                    pos.y += 0.03f * snap;
                    spin = Quaternion.Euler(-18f * snap, Mathf.Sin(phase * 40f) * 2f * snap, 4f * snap);
                    break;
                }
                case "Twitch":
                    pos += new Vector3(Mathf.Sin(phase * 28f) * 0.07f, Mathf.Sin(phase * 17f) * 0.04f, 0f);
                    spin = Quaternion.Euler(Mathf.Sin(phase * 19f) * 6f, Mathf.Sin(phase * 22f) * 18f, Mathf.Sin(phase * 31f) * 10f);
                    break;
                case "Stomp":
                    pos.y += 0.12f * (1f - strike) - 0.16f * strike;
                    spin = Quaternion.Euler(-12f * (1f - strike) + 28f * strike, 0f, 0f);
                    pulse = 1f + 0.1f * strike;
                    break;
                case "Laser":
                    spin = Quaternion.Euler(-16f, Mathf.Sin(phase * 6f) * 10f, Mathf.Sin(phase * 3f) * 3f);
                    pulse = 1f + Mathf.Sin(phase * 8f) * 0.02f;
                    break;
                case "Hook":
                    spin = Quaternion.Euler(-8f * strike, -55f * strike, 22f * strike);
                    pos.x += 0.08f * strike;
                    break;
                case "Grab":
                    pos.z += -0.06f * (1f - strike) + 0.26f * strike;
                    spin = Quaternion.Euler(14f * (1f - strike) + 26f * strike, 0f, 0f);
                    break;
                case "Summon":
                    pos.y += 0.16f * strike;
                    spin = Quaternion.Euler(-18f * strike, Mathf.Sin(phase * 4f) * 6f * strike, 0f);
                    pulse = 1f + 0.08f * strike;
                    break;
                case "PhaseChange":
                    pos += new Vector3(Mathf.Sin(phase * 40f) * 0.06f, 0.08f + Mathf.Sin(phase * 18f) * 0.03f, 0f);
                    spin = Quaternion.Euler(0f, phase * 40f, Mathf.Sin(phase * 36f) * 8f);
                    pulse = 1.08f + Mathf.Sin(phase * 22f) * 0.04f;
                    break;
                default:
                    if (kind == Kind.Drone)
                    {
                        pos.y += Mathf.Sin(phase * 2.4f) * 0.08f;
                        spin = Quaternion.Euler(Mathf.Sin(phase * 1.7f) * 6f, phase * 25f, Mathf.Sin(phase * 1.5f) * 8f);
                    }
                    else
                    {
                        float breath = Mathf.Sin(phase * 1.7f);
                        pos.y += breath * 0.028f;
                        spin = Quaternion.Euler(breath * 2f, Mathf.Sin(phase * 0.45f) * 4f, breath * 1.2f);
                        pulse = 1f + breath * 0.018f;
                    }
                    break;
            }
        }

        void Step(ref Vector3 pos, ref Quaternion spin, ref float pulse, float rate, float lift, float lean, float roll)
        {
            float s = Mathf.Sin(phase * rate);
            float bob = Mathf.Abs(s);
            pos.y += bob * lift;
            pos.x += s * lift * 0.35f;
            spin = Quaternion.Euler(lean + bob * 4f, s * roll * 0.35f, -s * roll);
            pulse = 1f + bob * 0.035f;
        }

        static float Strike(float time)
        {
            const float windup = 0.14f;
            if (time < windup)
                return 0f;
            return Mathf.Sin(Mathf.Clamp01((time - windup) / 0.32f) * Mathf.PI);
        }

        static float Ease(float u)
        {
            u = Mathf.Clamp01(u);
            return u * u * (3f - 2f * u);
        }
    }
}
