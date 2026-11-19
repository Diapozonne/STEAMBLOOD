using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(-10)]
    public class PlayerCamera : MonoBehaviour
    {
        public PlayerInputHandler input;
        public float sensitivity = 0.18f;
        public float lookScale = 1f;
        public bool InvertY;
        public float eyeHeight = 1.7f;
        public float YawCenter;
        public float YawLimit;
        public float PitchLimit;

        Transform body;
        Transform combatBody;
        float pitch;
        float roll;
        float bobPhase;
        float crouch;
        float strafe;
        bool bobbing;
        float speed;
        float charge01;
        float wallRollTarget;
        float wallFov;
        float wallFovTarget;
        float clawTimer;
        float pulseTimer;
        float pulseDuration;
        float pulsePeak;
        float speedFov;
        float baseFov = 75f;
        float landTimer;
        float landAmp;
        float shakeTimer;
        float shakeAmp;
        float shownPitch;
        bool pitchReady;
        public float RageFov;
        public float RewindFov;
        public bool InMemory { get; private set; }
        Camera cam;
        Transform clawL;
        Transform clawR;

        public bool FinisherLock { get; set; }
        public Transform FinisherTarget { get; set; }
        public Vector3 FlatForward
        {
            get
            {
                Transform source = InMemory && combatBody != null ? combatBody : body != null ? body : transform;
                Vector3 f = source.forward;
                f.y = 0f;
                return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward;
            }
        }

        public void EnterMemory(Transform rig)
        {
            if (rig == null)
                return;
            InMemory = true;
            combatBody = combatBody != null ? combatBody : body;
            transform.SetParent(rig, false);
            body = rig;
            pitch = 0f;
            var weapon = GetComponent<WeaponView>();
            weapon?.SetShown(false);
        }

        public void ExitMemory()
        {
            InMemory = false;
            if (combatBody != null)
            {
                transform.SetParent(combatBody, false);
                body = combatBody;
            }
            Shake(0.3f, 0.15f);
            var guns = combatBody != null ? combatBody.GetComponent<WeaponManager>() : null;
            var weapon = GetComponent<WeaponView>();
            if (guns != null && weapon != null)
                weapon.Show(guns.Index);
        }

        public float ShakeTime => shakeTimer;

        public void SetBaseFov(float fov)
        {
            baseFov = Mathf.Clamp(fov, 60f, 100f);
            if (cam != null)
                cam.fieldOfView = baseFov;
        }

        public void SetPitch(float degrees)
        {
            pitch = Mathf.Clamp(degrees, -88f, 88f);
        }

        public void Shake(float duration, float amplitude)
        {
            shakeTimer = duration;
            shakeAmp = amplitude;
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            body = transform.parent != null ? transform.parent : transform;
            combatBody = body;
            input ??= body.GetComponent<PlayerInputHandler>();
            if (cam != null)
            {
                baseFov = cam.fieldOfView;
                cam.nearClipPlane = 0.05f;
            }
            CreateClaws();
            SetBodyVisible(cam, false);
        }

        public static void SetBodyVisible(Camera target, bool visible)
        {
            int layer = LayerMask.NameToLayer("PlayerModel");
            if (target == null || layer < 0)
                return;
            int bit = 1 << layer;
            if (visible)
                target.cullingMask |= bit;
            else
                target.cullingMask &= ~bit;
        }

        void Update()
        {
            if (body == null)
                return;

            if (FinisherLock && FinisherTarget != null)
            {
                Vector3 to = FinisherTarget.position + Vector3.up * 1.15f - transform.position;
                Vector3 flat = to;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.001f)
                    body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(flat), Time.deltaTime * 10f);
                float aimPitch = -Mathf.Asin(Mathf.Clamp(to.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
                pitch = Mathf.Lerp(pitch, aimPitch, Time.deltaTime * 8f);
                return;
            }

            if (input == null)
                return;
            if (!PlayerInputHandler.StoryLock && Cursor.lockState != CursorLockMode.Locked)
                return;

            Vector2 look = input.Look;
            float scale = sensitivity * lookScale;
            float yaw = body.eulerAngles.y + look.x * scale;
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
            float yLook = InvertY ? look.y : -look.y;
            pitch = Mathf.Clamp(pitch + yLook * scale, -88f, 88f);
            if (YawLimit > 1f)
            {
                float delta = Mathf.DeltaAngle(YawCenter, yaw);
                yaw = YawCenter + Mathf.Clamp(delta, -YawLimit, YawLimit);
                body.rotation = Quaternion.Euler(0f, yaw, 0f);
                pitch = Mathf.Clamp(pitch, -PitchLimit, PitchLimit);
            }
        }

        public void SetMotion(float crouchMeters, float strafeInput, bool doBob, float planarSpeed)
        {
            crouch = crouchMeters;
            strafe = strafeInput;
            bobbing = doBob;
            speed = planarSpeed;
        }

        public void SetChargeWiden(float value) => charge01 = value;

        public void SetWallRun(float rollDegrees, float fovBoost)
        {
            wallRollTarget = rollDegrees;
            wallFovTarget = Mathf.Max(0f, fovBoost);
        }

        public void FlashClaws() => clawTimer = 0.18f;

        public void PulseFov(float peak, float duration)
        {
            pulsePeak = peak;
            pulseDuration = Mathf.Max(0.05f, duration);
            pulseTimer = pulseDuration;
        }

        public void SetSpeedFov(float normalizedSpeed, float boost, float blendTime)
        {
            float target = Mathf.Clamp01(normalizedSpeed) * Mathf.Max(0f, boost);
            float rate = Mathf.Max(0.01f, boost) / Mathf.Max(0.05f, blendTime);
            speedFov = Mathf.MoveTowards(speedFov, target, rate * Time.deltaTime);
        }

        public void PlayLandShake(float fallSpeed, float strength)
        {
            float t = Mathf.Clamp01(fallSpeed / 24f);
            landAmp = t * Mathf.Max(0f, strength) * 0.16f;
            landTimer = 0.05f;
        }

        void LateUpdate()
        {
            bool showBody = InMemory || FlashbackManager.Cutscene;
            SetBodyVisible(cam, showBody);
            bool calm = InMemory;
            var motor = GetComponentInParent<PlayerMotor>();

            const float strafeRoll = 6f;
            float targetRoll = Mathf.Abs(wallRollTarget) > 0.5f
                ? wallRollTarget
                : Mathf.Clamp(-strafe * strafeRoll, -strafeRoll, strafeRoll);
            if (!calm && motor != null && motor.IsDashing)
                targetRoll += 5f;
            if (!calm && motor != null && motor.IsSliding)
                targetRoll += 4f;
            if (!calm && shakeTimer > 0.01f)
                targetRoll += Mathf.Sin(Time.unscaledTime * 48f) * 3f;
            roll = Mathf.Lerp(roll, calm ? 0f : targetRoll, 1f - Mathf.Exp(-16f * Time.deltaTime));
            wallFov = Mathf.MoveTowards(wallFov, wallFovTarget, 40f * Time.deltaTime);

            float bobY = 0f;
            float bobX = 0f;
            if (bobbing && !calm)
            {
                bobPhase += Time.deltaTime * Mathf.Max(9f, speed * 1.9f);
                bobY = Mathf.Sin(bobPhase) * 0.081f;
                bobX = Mathf.Cos(bobPhase * 0.5f) * 0.036f;
            }
            else
            {
                bobPhase = 0f;
            }

            Vector3 jitter = Vector3.zero;
            if (!calm && landTimer > 0f)
            {
                landTimer -= Time.deltaTime;
                float fade = Mathf.Clamp01(landTimer / 0.05f);
                jitter += Random.insideUnitSphere * landAmp * fade;
            }
            else
                landTimer = 0f;
            if (!calm && shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                float fade = Mathf.Clamp01(shakeTimer / 0.3f);
                jitter += Random.insideUnitSphere * shakeAmp * fade;
            }
            else
                shakeTimer = 0f;
            if (!calm && motor != null && motor.IsWallRunning)
                jitter += Random.insideUnitSphere * 0.01f;
            if (!calm && RageSystem.Instance != null && RageSystem.Instance.Active)
                jitter += Random.insideUnitSphere * 0.012f;

            if (!pitchReady)
            {
                shownPitch = pitch;
                pitchReady = true;
            }
            float lag = calm ? 0.12f : 0.05f;
            shownPitch = Mathf.Lerp(shownPitch, pitch, 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, lag)));
            float breath = !bobbing && !calm ? Mathf.Sin(Time.time * 0.7f) * 0.5f : 0f;

            transform.localPosition = new Vector3(bobX, eyeHeight - crouch, 0f) + jitter;
            transform.localRotation = Quaternion.Euler(shownPitch + breath, 0f, roll);

            if (cam != null)
            {
                float add = charge01 * 10f;
                if (pulseTimer > 0f)
                {
                    pulseTimer -= Time.deltaTime;
                    float u = 1f - Mathf.Clamp01(pulseTimer / pulseDuration);
                    float tri = u < 0.5f ? u * 2f : (1f - u) * 2f;
                    add += (pulsePeak - baseFov) * tri;
                }
                cam.fieldOfView = baseFov + add + speedFov + wallFov + RageFov + RewindFov;
            }

            if (clawTimer > 0f)
                clawTimer -= Time.deltaTime;
            bool showClaws = clawTimer > 0f;
            if (clawL != null)
                clawL.gameObject.SetActive(showClaws);
            if (clawR != null)
                clawR.gameObject.SetActive(showClaws);
        }

        void CreateClaws()
        {
            clawL = CreateClaw("ClawLeft", -0.27f, 18f);
            clawR = CreateClaw("ClawRight", 0.27f, -18f);
        }

        Transform CreateClaw(string name, float x, float rollZ)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(x, -0.04f, 0.48f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rollZ);
            go.transform.localScale = new Vector3(0.045f, 0.16f, 0.01f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = PrototypeAssets.Unlit(new Color(0.85f, 0.62f, 0.28f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }
    }
}
