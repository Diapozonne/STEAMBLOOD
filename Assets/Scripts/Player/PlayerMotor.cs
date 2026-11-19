using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(0)]
    public class PlayerMotor : MonoBehaviour
    {
        public MovementSettings settings;
        public PlayerInputHandler input;
        public PlayerResources resources;
        public PlayerCamera view;
        public LayerMask worldMask = 1;

        CharacterController controller;
        Vector3 horizontal;
        float verticalVelocity;
        bool grounded;
        float coyoteTimer;
        float jumpBufferTimer;
        float jumpCooldown;
        int airJumpsLeft = 1;
        int wallJumpsLeft = 2;
        bool charging;
        float charge;
        float chargeWait;
        float dashTime;
        bool sliding;
        float slideElapsed;
        float slideCd;
        Vector3 slideDir;
        bool wallRunning;
        float wallRunTime;
        float wallRunCd;
        Collider lastWall;
        Vector3 wallNormal = Vector3.back;
        Vector3 wallRunDir = Vector3.forward;
        const float WallRunMaxUpwardSpeed = 2f;
        bool restoringHeight;
        float heightLerp;
        bool launched;
        float pullTime;
        Vector3 pullVelocity;
        float snare;
        TrailRenderer trail;
        ParticleSystem steam;

        public void Snare(float seconds)
        {
            if (seconds > snare)
                snare = seconds;
        }

        public bool IsLocked { get; private set; }
        public bool IsDashing => dashTime > 0.01f;
        public float SnareTime => snare;
        public bool Autopilot;
        public bool MemoryWalk;
        public Vector2 PilotMove;
        public bool PilotDash;
        public bool PilotJump;
        public bool IsGrounded => grounded;
        public bool IsCharging => charging;
        public bool IsSliding => sliding;
        public bool IsStandingUp => restoringHeight;
        public bool IsWallRunning => wallRunning;
        public bool JumpedThisFrame { get; private set; }
        public bool ChargedJumpThisFrame { get; private set; }
        public float WallRunRemaining01 => !wallRunning || settings == null || settings.wallRunDurationMax <= 0.01f
            ? 0f
            : 1f - Mathf.Clamp01(wallRunTime / settings.wallRunDurationMax);
        public float Charge01 => settings == null || settings.chargeTimeMax <= 0.01f
            ? 0f
            : Mathf.Clamp01(charge / settings.chargeTimeMax);
        public float SlideReady01 => settings == null || slideCd <= 0f || settings.slideCooldown <= 0.01f
            ? 1f
            : 1f - Mathf.Clamp01(slideCd / settings.slideCooldown);

        void Awake()
        {
            Application.runInBackground = true;
            controller = GetComponent<CharacterController>();
            input ??= GetComponent<PlayerInputHandler>();
            resources ??= GetComponent<PlayerResources>();
            view ??= GetComponentInChildren<PlayerCamera>();
            if (settings != null)
                SetHeight(settings.standingHeight);
            airJumpsLeft = settings != null ? Mathf.Max(0, settings.maxJumps - 1) : 1;
            wallJumpsLeft = settings != null ? settings.maxWallJumps : 2;
            EnsureTrail();
            EnsureSteam();
        }

        public float PlanarSpeed => settings == null ? 0f : Speed();

        float Speed()
        {
            if (MemoryWalk)
                return 2.6f;
            float scale = RageSystem.Instance != null ? RageSystem.Instance.SpeedMultiplier : 1f;
            return settings.moveSpeed * scale;
        }

        public float CurrentDashForce
        {
            get
            {
                if (settings == null)
                    return 0f;
                var upgrades = GetComponent<PlayerUpgrades>();
                float scale = upgrades != null ? upgrades.DashMultiplier : 1f;
                return settings.dashForce * scale;
            }
        }

        public void Halt()
        {
            charging = false;
            charge = 0f;
            chargeWait = 0f;
            wallRunning = false;
            horizontal = Vector3.zero;
            verticalVelocity = 0f;
        }

        public void SetLocked(bool value)
        {
            IsLocked = value;
            if (!value)
                return;
            charging = false;
            charge = 0f;
            chargeWait = 0f;
            wallRunning = false;
            horizontal = Vector3.zero;
            verticalVelocity = 0f;
            SetSteam(0f);
        }

        void Update()
        {
            JumpedThisFrame = false;
            ChargedJumpThisFrame = false;
            if (settings == null || controller == null)
                return;

            float dt = Time.deltaTime;
            if (jumpCooldown > 0f) jumpCooldown -= dt;
            if (slideCd > 0f) slideCd -= dt;
            if (dashTime > 0f) dashTime -= dt;
            if (wallRunCd > 0f) wallRunCd -= dt;
            if (jumpBufferTimer > 0f) jumpBufferTimer -= dt;

            if (IsLocked)
            {
                view?.SetMotion(0f, 0f, false, 0f);
                view?.SetSpeedFov(0f, settings.speedFovBoost, settings.speedFovBlendTime);
                view?.SetWallRun(0f, 0f);
                view?.SetChargeWiden(0f);
                SetSteam(0f);
                SetTrail(false);
                return;
            }

            Vector2 move;
            bool dashPressed;
            bool slidePressed;
            bool jumpHeld;
            bool jumpPressed;
            if (Autopilot)
            {
                move = PilotMove;
                dashPressed = PilotDash;
                slidePressed = false;
                jumpHeld = false;
                jumpPressed = PilotJump;
                PilotDash = false;
                PilotJump = false;
            }
            else if (MemoryWalk)
            {
                move = input != null ? input.Move : Vector2.zero;
                dashPressed = false;
                slidePressed = false;
                jumpHeld = false;
                jumpPressed = false;
            }
            else
            {
                move = input != null ? input.Move : Vector2.zero;
                dashPressed = input != null && input.DashPressed;
                slidePressed = input != null && input.SlidePressed;
                jumpHeld = input != null && input.JumpHeld;
                jumpPressed = input != null && input.JumpPressed;
            }

            Vector3 forward = view != null ? view.FlatForward : transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 wish = forward * move.y + right * move.x;
            if (wish.sqrMagnitude > 1f)
                wish.Normalize();
            if (snare > 0f)
            {
                snare -= dt;
                wish = Vector3.zero;
                dashPressed = false;
                slidePressed = false;
                jumpPressed = false;
            }

            bool wasGrounded = grounded;
            grounded = CheckGround();
            if (grounded)
            {
                coyoteTimer = settings.coyoteTime;
                airJumpsLeft = Mathf.Max(0, settings.maxJumps - 1);
                wallJumpsLeft = settings.maxWallJumps;
            }
            else
            {
                coyoteTimer -= dt;
            }

            if (dashPressed)
                TryDash(move, wish, forward);
            if (slidePressed)
                TrySlide(wish, forward);

            ResolveJump(jumpPressed, jumpHeld, dt);

            UpdateWallRun(wish, dt);

            bool pulling = pullTime > 0f;
            if (pulling)
            {
                horizontal = new Vector3(pullVelocity.x, 0f, pullVelocity.z);
                verticalVelocity = pullVelocity.y;
                pullTime -= dt;
                launched = false;
            }
            else if (wallRunning)
            {
                float speed = Speed() * settings.wallRunSpeedMultiplier;
                horizontal = wallRunDir * speed - wallNormal * 1.4f;
            }
            else if (dashTime > 0f)
            {
                // Burst holds its speed for a short window.
            }
            else if (sliding)
            {
                float boosted = Speed() + settings.slideBoost;
                if (slideElapsed < settings.slideFrictionTime)
                    horizontal = slideDir * boosted;
                else
                {
                    Vector3 target = wish.sqrMagnitude > 0.01f ? wish * Speed() : Vector3.zero;
                    horizontal = Vector3.MoveTowards(horizontal, target, settings.acceleration * dt);
                }
            }
            else
            {
                float control = grounded ? 1f : settings.airControl;
                Vector3 target = wish * Speed();
                float rate = SteerRate(horizontal, target);
                if (grounded && target.sqrMagnitude + 0.05f < horizontal.sqrMagnitude)
                    rate += settings.friction;
                horizontal = Vector3.MoveTowards(horizontal, target, rate * control * dt);
            }

            float impactSpeed = 0f;
            // Кадр прыжка уходит с полной jumpForce. Гравитация и «приземление» в этот кадр
            // срезали бы набор высоты, а ложное касание пола на следующем кадре обнуляло подъём.
            if (launched || pulling)
            {
                launched = false;
            }
            else if (wallRunning)
            {
                verticalVelocity -= settings.gravity * settings.wallRunGravityMultiplier * dt;
                verticalVelocity = Mathf.Max(verticalVelocity, -8f);
            }
            else
            {
                if (grounded && !wasGrounded && verticalVelocity <= 0f)
                {
                    impactSpeed = Mathf.Max(0f, -verticalVelocity);
                    verticalVelocity = Mathf.Min(verticalVelocity, 0f);
                }
                if (grounded && verticalVelocity < 0f)
                    verticalVelocity = -2f;
                verticalVelocity -= settings.gravity * dt;
                verticalVelocity = Mathf.Max(verticalVelocity, -40f);
            }

            if (impactSpeed > 6f)
            {
                view?.PlayLandShake(impactSpeed, settings.landShakeStrength);
                FeelVfx.Dust(transform.position);
                AudioManager.Cue(a => a.Land, 0.2f, "land");
            }

            if (sliding)
            {
                slideElapsed += dt;
                if (slideElapsed >= settings.slideDuration || !grounded)
                    EndSlide();
            }

            UpdateHeight(dt);
            MoveSwept((horizontal + Vector3.up * verticalVelocity) * dt);

            float crouch = 0f;
            if (sliding)
                crouch = settings.cameraSlideDrop;
            else if (restoringHeight)
                crouch = settings.cameraSlideDrop * (1f - Mathf.Clamp01(heightLerp));
            else if (IsCharging)
                crouch = Charge01 * 0.4f;

            bool bob = grounded && !sliding && !restoringHeight && dashTime <= 0f && horizontal.magnitude > 1.4f;
            float speed01 = Speed() <= 0.01f ? 0f : Mathf.Clamp01(horizontal.magnitude / Speed());
            view?.SetMotion(crouch, move.x, bob, horizontal.magnitude);
            view?.SetSpeedFov(speed01, settings.speedFovBoost, settings.speedFovBlendTime);
            if (wallRunning)
            {
                float side = Vector3.Dot(right, wallNormal);
                view?.SetWallRun(side * settings.wallRunCameraRoll, settings.wallRunFovBoost);
            }
            else
                view?.SetWallRun(0f, 0f);
            view?.SetChargeWiden(IsCharging ? Charge01 : 0f);
            SetSteam(IsCharging ? 20f + Charge01 * 80f : 0f);
            SetTrail(dashTime > 0f || sliding || wallRunning);
        }

        void TryDash(Vector2 move, Vector3 wish, Vector3 forward)
        {
            if (resources == null || !resources.TryDash())
                return;

            if (sliding)
                EndSlide();
            if (wallRunning)
                EndWallRun();

            charging = false;
            charge = 0f;
            chargeWait = 0f;
            pullTime = 0f;

            // Горизонталь берётся из WASD относительно камеры: назад, бок и диагонали.
            // Без ввода остаётся взгляд камеры, чтобы Shift в одиночку был рывком вперёд.
            Vector3 dir = wish.sqrMagnitude > 0.04f ? wish : forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
                dir = transform.forward;
            horizontal = dir.normalized * CurrentDashForce;

            // Вертикаль меняется только в воздухе. На земле дэш плоский:
            // иначе Shift с W подбрасывал бы, а Shift с S вбивал в пол.
            if (!grounded)
            {
                if (move.y > 0.2f)
                {
                    // W и любая диагональ с W. Импульс прибавляется к текущей вертикали.
                    // Если падение быстрее импульса, скорость всё равно поднимается до dashUpImpulse,
                    // чтобы рывок вперёд читался как подброс, а не как продолжение падения.
                    verticalVelocity += settings.dashUpImpulse;
                    if (verticalVelocity < settings.dashUpImpulse)
                        verticalVelocity = settings.dashUpImpulse;
                }
                else if (move.y < -0.2f)
                {
                    // S и любая диагональ с S. Вертикаль обнуляется, гравитация в этом же кадре
                    // начинает тянуть вниз: прыжок гаснет и тело прижимается к земле.
                    verticalVelocity = 0f;
                }
                // Чистый стрейф A/D вертикаль не трогает — дуга прыжка сохраняется.
            }

            dashTime = 0.18f;
            view?.PulseFov(settings.dashFov, settings.dashFovDuration);
            FeelVfx.Feet(transform.position);
            FeelVfx.Steam(transform.position + Vector3.up * 0.4f);
            AudioManager.Cue(a => a.Dash);
            EnemySignals.RaiseDash(transform.position, horizontal.sqrMagnitude > 0.01f ? horizontal.normalized : transform.forward);
        }

        void TrySlide(Vector3 wish, Vector3 forward)
        {
            if (!grounded || sliding || slideCd > 0f)
                return;
            if (resources == null || !resources.TrySlide())
                return;

            slideDir = wish.sqrMagnitude > 0.04f ? wish.normalized : forward.normalized;
            if (slideDir.sqrMagnitude < 0.001f)
                slideDir = transform.forward;
            sliding = true;
            slideElapsed = 0f;
            slideCd = settings.slideCooldown;
            charging = false;
            charge = 0f;
            chargeWait = 0f;
            restoringHeight = false;
            SetHeight(settings.slideHeight);
            view?.PulseFov(settings.normalFov + 7f, 0.25f);
            FeelVfx.Feet(transform.position);
            FeelVfx.Steam(transform.position + Vector3.up * 0.25f);
            AudioManager.Cue(a => a.Slide);
        }

        void EndSlide()
        {
            if (!sliding)
                return;
            sliding = false;
            heightLerp = 0f;
            restoringHeight = true;
        }

        void UpdateHeight(float dt)
        {
            if (!restoringHeight)
                return;

            float duration = Mathf.Max(0.02f, settings.heightRestoreTime);
            heightLerp += dt / duration;
            float t = Mathf.Clamp01(heightLerp);
            SetHeight(Mathf.Lerp(settings.slideHeight, settings.standingHeight, t));
            if (t >= 1f)
                restoringHeight = false;
        }

        float SteerRate(Vector3 current, Vector3 target)
        {
            bool reversing = current.sqrMagnitude > 0.25f && target.sqrMagnitude > 0.25f && Vector3.Dot(current, target) < 0f;
            bool slowing = target.sqrMagnitude + 0.05f < current.sqrMagnitude;
            return reversing || slowing ? settings.deceleration : settings.acceleration;
        }

        void MoveSwept(Vector3 delta)
        {
            // CharacterController свипает капсулу, но один длинный шаг дэша или подката
            // на просадке кадра толще тонкой стены. Шаг короче радиуса, стена останавливает тело.
            const float maxStep = 0.2f;
            float distance = delta.magnitude;
            if (distance <= maxStep || distance < 0.0001f)
            {
                controller.Move(delta);
                return;
            }

            int steps = Mathf.CeilToInt(distance / maxStep);
            Vector3 step = delta / steps;
            for (int i = 0; i < steps; i++)
                controller.Move(step);
        }

        void ResolveJump(bool jumpPressed, bool jumpHeld, float dt)
        {
            bool onFloor = (grounded || coyoteTimer > 0f) && !wallRunning;

            if (jumpPressed && !sliding)
            {
                if (wallRunning)
                {
                    chargeWait = 0f;
                    charging = false;
                    charge = 0f;
                    WallJump();
                    jumpBufferTimer = 0f;
                }
                else if (!onFloor)
                {
                    // В воздухе Space не копит заряд: это только двойной прыжок.
                    chargeWait = 0f;
                    charging = false;
                    charge = 0f;
                    if (airJumpsLeft > 0)
                    {
                        airJumpsLeft--;
                        DoJump(0f);
                        jumpBufferTimer = 0f;
                    }
                    else
                        jumpBufferTimer = settings.jumpBuffer;
                }
                else if (jumpCooldown <= 0f)
                {
                    jumpBufferTimer = 0f;
                    if (!jumpHeld)
                        DoJump(0f);
                    else
                    {
                        chargeWait = settings.chargeDelay;
                        charging = false;
                        charge = 0f;
                    }
                }
                else
                    jumpBufferTimer = Mathf.Max(jumpBufferTimer, jumpCooldown + dt);
            }

            // Первые chargeDelay секунд заряд не идёт. Отпускание в этом окне — обычный прыжок.
            if (chargeWait > 0f)
            {
                if (!jumpHeld || sliding)
                {
                    chargeWait = 0f;
                    if (!sliding && !wallRunning && jumpCooldown <= 0f)
                        DoJump(0f);
                    else if (!sliding && !wallRunning)
                        jumpBufferTimer = Mathf.Max(jumpBufferTimer, jumpCooldown + dt);
                }
                else if (!onFloor)
                {
                    // Окно ещё не дошло до заряда, а пол уже кончился — это обычный прыжок, не пропуск.
                    chargeWait = 0f;
                    if (!wallRunning && jumpCooldown <= 0f)
                        DoJump(0f);
                    else if (!wallRunning)
                        jumpBufferTimer = Mathf.Max(jumpBufferTimer, jumpCooldown + dt);
                }
                else
                {
                    chargeWait -= dt;
                    if (chargeWait <= 0f)
                    {
                        chargeWait = 0f;
                        charging = true;
                        charge = 0f;
                        AudioManager.Cue(a => a.Charge);
                    }
                }
            }

            if (charging)
            {
                if (jumpHeld && onFloor && !sliding)
                    charge = Mathf.Min(settings.chargeTimeMax, charge + dt);
                else if (sliding)
                {
                    charging = false;
                    charge = 0f;
                }
                else
                    ReleaseCharge();
            }

            // Буфер дожимает прыжок на приземлении и не запускает заряд.
            if (grounded && jumpBufferTimer > 0f && chargeWait <= 0f && !charging && !sliding && jumpCooldown <= 0f && !wallRunning)
            {
                DoJump(0f);
                jumpBufferTimer = 0f;
            }
        }

        void DoJump(float charge01, bool charged = false)
        {
            bool powered = charged;
            if (powered && resources != null)
            {
                float cost = settings.chargeWaterBaseCost + settings.waterCostMaxBonus * charge01;
                if (resources.Water <= 0.01f)
                {
                    powered = false;
                    charge01 = 0f;
                }
                else
                {
                    if (resources.Water < cost)
                    {
                        float span = Mathf.Max(0.01f, settings.waterCostMaxBonus);
                        charge01 = Mathf.Clamp01((resources.Water - settings.chargeWaterBaseCost) / span);
                        cost = Mathf.Min(resources.Water, settings.chargeWaterBaseCost + settings.waterCostMaxBonus * charge01);
                    }
                    resources.SpendWater(cost);
                }
            }

            float force = settings.jumpForce + (powered ? settings.jumpForceMaxBonus * charge01 : 0f);
            if (resources != null)
                force = resources.ApplyJumpCost(force);

            verticalVelocity = force;
            launched = true;
            JumpedThisFrame = true;
            ChargedJumpThisFrame = powered;
            jumpCooldown = 0.12f;
            jumpBufferTimer = 0f;
            charging = false;
            charge = 0f;
            chargeWait = 0f;
            grounded = false;
            coyoteTimer = 0f;
            wallRunning = false;

            FeelVfx.Feet(transform.position);
            FeelVfx.Steam(transform.position + Vector3.up * 0.2f);
            AudioManager.Cue(a => powered ? a.Charge : a.Jump);
            if (powered)
            {
                view?.PulseFov(settings.normalFov + 8f + 8f * charge01, 0.2f);
                if (steam != null)
                    steam.Emit(20);
            }
        }

        void ReleaseCharge()
        {
            float amount = settings.chargeTimeMax <= 0.01f ? 1f : Mathf.Clamp01(charge / settings.chargeTimeMax);
            DoJump(amount, true);
        }

        void WallJump()
        {
            Vector3 normal = wallNormal;
            Collider wall = lastWall;
            wallRunning = false;
            view?.SetWallRun(0f, 0f);
            if (wallJumpsLeft <= 0)
            {
                verticalVelocity = settings.jumpForce * 0.45f;
                launched = true;
                horizontal = normal * Speed();
                grounded = false;
                coyoteTimer = 0f;
            }
            else
            {
                wallJumpsLeft--;
                DoJump(0f);
                horizontal = normal * (Speed() * 1.8f);
            }

            lastWall = wall;
            wallRunCd = settings.wallRunCooldown;
        }

        void UpdateWallRun(Vector3 wish, float dt)
        {
            if (wallRunning)
            {
                wallRunTime += dt;
                resources?.DrainElectricity(settings.wallRunElectricityDrain * dt);
                Vector3 tangent = Vector3.Cross(wallNormal, Vector3.up).normalized;
                if (wish.sqrMagnitude > 0.04f && Mathf.Abs(Vector3.Dot(wish.normalized, tangent)) >= 0.35f)
                    wallRunDir = Vector3.Dot(wish, tangent) >= 0f ? tangent : -tangent;
                bool lostWall = !TouchingRunWall();
                bool blocked = WallAhead(out RaycastHit ahead) && ahead.collider != lastWall;
                bool noInput = wish.sqrMagnitude < 0.04f || Mathf.Abs(Vector3.Dot(wish.normalized, wallRunDir)) < 0.35f;
                bool expired = wallRunTime >= settings.wallRunDurationMax;
                bool dry = resources != null && resources.Electricity <= 0.01f;
                if (grounded || sliding || dashTime > 0f || lostWall || blocked || noInput || expired || dry)
                    EndWallRun();
                return;
            }

            if (grounded || sliding || dashTime > 0f || wish.sqrMagnitude < 0.08f)
                return;
            if (verticalVelocity > WallRunMaxUpwardSpeed)
                return;
            if (resources != null && resources.Electricity <= 0.01f)
                return;
            if (!FindRunnableWall(wish, out RaycastHit hit))
                return;
            if (wallRunCd > 0f && hit.collider == lastWall)
                return;

            BeginWallRun(hit, wish);
        }

        void BeginWallRun(RaycastHit hit, Vector3 wish)
        {
            wallRunning = true;
            wallRunTime = 0f;
            wallNormal = hit.normal;
            lastWall = hit.collider;
            Vector3 tangent = Vector3.Cross(wallNormal, Vector3.up).normalized;
            wallRunDir = Vector3.Dot(wish, tangent) >= 0f ? tangent : -tangent;
            if (verticalVelocity < -4f)
                verticalVelocity = -4f;
            charging = false;
            charge = 0f;
            chargeWait = 0f;
            view?.FlashClaws();
            if (steam != null)
                steam.Emit(12);
            FeelVfx.Feet(transform.position);
            FeelVfx.Steam(transform.position + Vector3.up * 0.8f);
            AudioManager.Cue(a => a.WallRun, 0.25f, "wall");
        }

        void EndWallRun()
        {
            if (!wallRunning)
                return;
            wallRunning = false;
            wallRunCd = settings.wallRunCooldown;
            view?.SetWallRun(0f, 0f);
        }

        bool TouchingRunWall()
        {
            Vector3 origin = transform.position + Vector3.up * (controller.height * 0.55f) + wallNormal * 0.35f;
            float dist = controller.radius + 0.9f;
            if (!Physics.Raycast(origin, -wallNormal, out RaycastHit hit, dist, worldMask, QueryTriggerInteraction.Ignore))
                return false;
            return hit.collider == lastWall && Mathf.Abs(hit.normal.y) < 0.45f;
        }

        bool WallAhead(out RaycastHit hit)
        {
            Vector3 origin = transform.position + Vector3.up * (controller.height * 0.55f) + wallNormal * 0.2f;
            float dist = controller.radius + 0.55f;
            if (Physics.Raycast(origin, wallRunDir, out hit, dist, worldMask, QueryTriggerInteraction.Ignore))
            {
                if (Mathf.Abs(hit.normal.y) < 0.45f && !EnemyQuery.IsActor(hit.collider))
                    return true;
            }
            hit = default;
            return false;
        }

        public void PullTo(Vector3 point, float duration)
        {
            duration = Mathf.Max(0.05f, duration);
            Vector3 delta = point - transform.position;
            if (delta.magnitude > 1.3f)
                delta -= delta.normalized * 1.1f;
            pullVelocity = delta / duration;
            pullTime = duration;
            wallRunning = false;
            launched = false;
        }

        bool FindRunnableWall(Vector3 wish, out RaycastHit hit)
        {
            Vector3 flat = wish.sqrMagnitude > 0.001f ? wish.normalized : transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            if (side.sqrMagnitude > 0.001f && WallHit(-side.normalized, out hit) && RunsAlong(wish, hit.normal))
                return true;
            if (side.sqrMagnitude > 0.001f && WallHit(side.normalized, out hit) && RunsAlong(wish, hit.normal))
                return true;
            hit = default;
            return false;
        }

        static bool RunsAlong(Vector3 wish, Vector3 normal)
        {
            Vector3 tangent = Vector3.Cross(normal, Vector3.up);
            if (tangent.sqrMagnitude < 0.001f || wish.sqrMagnitude < 0.001f)
                return false;
            return Mathf.Abs(Vector3.Dot(wish.normalized, tangent.normalized)) > 0.45f;
        }

        bool CheckGround()
        {
            float radius = controller.radius * 0.85f;
            Vector3 origin = transform.position + Vector3.up * (radius + 0.08f);
            return Physics.SphereCast(origin, radius, Vector3.down, out _, 0.22f, worldMask, QueryTriggerInteraction.Ignore);
        }

        bool WallHit(Vector3 dir, out RaycastHit hit)
        {
            Vector3 origin = transform.position + Vector3.up * (controller.height * 0.55f);
            float dist = controller.radius + 0.48f;
            if (Physics.Raycast(origin, dir, out hit, dist, worldMask, QueryTriggerInteraction.Ignore))
            {
                if (Mathf.Abs(hit.normal.y) < 0.45f && !EnemyQuery.IsActor(hit.collider))
                    return true;
            }
            hit = default;
            return false;
        }

        void SetHeight(float height)
        {
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        void EnsureTrail()
        {
            trail = GetComponent<TrailRenderer>();
            if (trail == null)
                trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = settings != null ? settings.trailDuration : 0.3f;
            trail.startWidth = 0.32f;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.06f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
            trail.startColor = new Color(1f, 0.72f, 0.35f, 0.85f);
            trail.endColor = new Color(0.15f, 0.85f, 1f, 0f);
            trail.material = PrototypeAssets.Particles(Color.white);
            trail.Clear();
        }

        void EnsureSteam()
        {
            var existing = transform.Find("ChargeSteam");
            GameObject go;
            if (existing != null)
                go = existing.gameObject;
            else
            {
                go = new GameObject("ChargeSteam");
                go.transform.SetParent(transform, false);
            }
            go.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            steam = go.GetComponent<ParticleSystem>();
            if (steam == null)
                steam = go.AddComponent<ParticleSystem>();

            var main = steam.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.4f;
            main.startSpeed = 0.4f;
            main.startSize = 0.16f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.9f, 0.93f, 0.95f, 0.35f));
            var emission = steam.emission;
            emission.rateOverTime = 0f;
            var shape = steam.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.22f;
            var velocity = steam.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.y = new ParticleSystem.MinMaxCurve(1.4f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = PrototypeAssets.Particles(new Color(0.85f, 0.9f, 0.95f, 0.5f));
            steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void SetSteam(float rate)
        {
            if (steam == null)
                return;
            var emission = steam.emission;
            emission.rateOverTime = rate;
            if (rate > 0f)
            {
                if (!steam.isPlaying)
                    steam.Play();
            }
        }

        void SetTrail(bool emit)
        {
            if (trail == null)
                return;
            trail.emitting = emit;
        }
    }
}
