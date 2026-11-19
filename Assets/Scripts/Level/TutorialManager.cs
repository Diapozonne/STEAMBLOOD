using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Steamblood
{
    [DefaultExecutionOrder(60)]
    public class TutorialManager : MonoBehaviour
    {
        public const string Pref = "sb.tutorial";
        public static TutorialManager Instance { get; private set; }

        public bool Active { get; private set; }
        public string Hint { get; private set; } = "";

        static readonly string[] Steps =
        {
            "Нажми W — вперёд",
            "Нажми A — влево",
            "Нажми S — назад",
            "Нажми D — вправо",
            "Нажми Space — прыжок",
            "Зажми Space — заряжаемый прыжок",
            "Нажми Shift — дэш",
            "Нажми C — подкат",
            "Прыгни к латунной стене слева и держи направление — бег по стене",
            "Подбери пистолет",
            "ЛКМ — выстрел",
            "R — перезарядка",
            "Подойди к манекену и нажми E — добивание",
            "Q — супернавык",
            "Tab — смена чипа"
        };

        enum Pace
        {
            None,
            Release,
            Land,
            UntilQuiet
        }

        Transform gate;
        GameObject skipRoot;
        PlayerMotor motor;
        PlayerInputHandler input;
        FinisherSystem finisher;
        ChipSystem chips;
        int step;
        bool ready;
        Pace pace;
        bool leftGround;
        bool seenMotion;
        float paceTimer;
        Vector2 prevMove;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Bind(Transform gateObject)
        {
            gate = gateObject;
        }

        public void Begin()
        {
            if (PlayerPrefs.GetInt(Pref, 0) == 1)
            {
                OpenGate();
                return;
            }
            Active = true;
            step = 0;
            ready = false;
            pace = Pace.None;
            prevMove = Vector2.zero;
            CachePlayer();
            EnsureUi();
            if (skipRoot != null)
                skipRoot.SetActive(true);
            ShowCurrent();
        }

        void Update()
        {
            if (!Active)
                return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.pKey.wasPressedThisFrame)
            {
                Skip();
                return;
            }

            CachePlayer();
            if (input == null)
                return;

            Vector2 move = input.Move;
            if (pace != Pace.None)
            {
                if (PaceDone(move))
                    Advance();
            }
            else if (!ready)
            {
                if (!Held(move))
                    ready = true;
            }
            else if (Done(move))
            {
                BeginPace();
            }

            prevMove = move;
        }

        void BeginPace()
        {
            leftGround = false;
            seenMotion = false;
            paceTimer = 0f;
            switch (step)
            {
                case 0:
                case 1:
                case 2:
                case 3:
                    pace = Pace.Release;
                    break;
                case 4:
                case 5:
                    pace = Pace.Land;
                    leftGround = motor != null && !motor.IsGrounded;
                    break;
                default:
                    pace = Pace.UntilQuiet;
                    break;
            }
            Publish(0.65f);
        }

        bool PaceDone(Vector2 move)
        {
            switch (pace)
            {
                case Pace.Release:
                    return !Held(move);
                case Pace.Land:
                    if (motor != null && !motor.IsGrounded)
                        leftGround = true;
                    return leftGround && motor != null && motor.IsGrounded;
                case Pace.UntilQuiet:
                    return Quiet();
                default:
                    return false;
            }
        }

        bool Quiet()
        {
            switch (step)
            {
                case 6:
                    return motor != null && !motor.IsDashing;
                case 7:
                    return motor != null && !motor.IsSliding && !motor.IsStandingUp;
                case 8:
                    return motor != null && !motor.IsWallRunning;
                case 9:
                    paceTimer += Time.deltaTime;
                    return paceTimer >= 0.45f;
                case 10:
                    var shot = Gun();
                    return shot == null || !shot.Recovering;
                case 11:
                    var reload = Gun();
                    if (reload != null && reload.IsReloading)
                        seenMotion = true;
                    return seenMotion && (reload == null || !reload.IsReloading);
                case 12:
                    if (finisher != null && finisher.IsPerforming)
                        seenMotion = true;
                    return seenMotion && (finisher == null || !finisher.IsPerforming);
                case 13:
                    paceTimer += Time.deltaTime;
                    return paceTimer >= 0.35f;
                case 14:
                    if (chips != null && chips.IsSwapping)
                        seenMotion = true;
                    return seenMotion && (chips == null || !chips.IsSwapping);
                default:
                    return true;
            }
        }

        void Advance()
        {
            step++;
            if (step >= Steps.Length)
            {
                Complete();
                return;
            }
            ready = false;
            pace = Pace.None;
            ShowCurrent();
        }

        void ShowCurrent()
        {
            Publish(0f);
        }

        void Publish(float extra)
        {
            Hint = "Задание " + (step + 1) + "/" + Steps.Length + ": " + Steps[step];
            float progress = Steps.Length <= 0 ? 0f : Mathf.Clamp01((step + extra) / Steps.Length);
            FindAnyObjectByType<HUDController>()?.SetTask(Hint, progress);
        }

        bool Held(Vector2 move)
        {
            switch (step)
            {
                case 0: return move.y > 0.55f;
                case 1: return move.x < -0.55f;
                case 2: return move.y < -0.55f;
                case 3: return move.x > 0.55f;
                case 4: return input.JumpHeld;
                case 5: return input.JumpHeld || (motor != null && motor.IsCharging);
                case 6: return motor != null && motor.IsDashing;
                case 7: return motor != null && motor.IsSliding;
                case 8: return motor != null && motor.IsWallRunning;
                case 10: return input.FireHeld;
                case 12: return finisher != null && finisher.IsPerforming;
                default: return false;
            }
        }

        bool Done(Vector2 move)
        {
            switch (step)
            {
                case 0: return move.y > 0.55f && prevMove.y <= 0.55f;
                case 1: return move.x < -0.55f && prevMove.x >= -0.55f;
                case 2: return move.y < -0.55f && prevMove.y >= -0.55f;
                case 3: return move.x > 0.55f && prevMove.x <= 0.55f;
                case 4: return motor != null && motor.JumpedThisFrame && !motor.ChargedJumpThisFrame;
                case 5: return motor != null && motor.ChargedJumpThisFrame;
                case 6: return motor != null && motor.IsDashing;
                case 7: return motor != null && motor.IsSliding;
                case 8: return motor != null && motor.IsWallRunning;
                case 9: return Guns() != null && Guns().Owns(0);
                case 10:
                    var shot = Gun();
                    return input.FirePressed && shot != null && shot.Recovering;
                case 11:
                    var reload = Gun();
                    return input.ReloadPressed && reload != null && reload.IsReloading;
                case 12: return finisher != null && finisher.IsPerforming;
                case 13: return UltimateStarted();
                case 14: return input.ChipNextPressed && chips != null && chips.IsSwapping;
                default: return false;
            }
        }

        bool UltimateStarted()
        {
            if (!input.UltimatePressed || motor == null)
                return false;
            var implant = ImplantBase.Current(motor);
            return implant != null && implant.UltimateCooldown > implant.ultimateCooldownTime - 0.08f;
        }

        WeaponManager Guns()
        {
            return motor != null ? motor.GetComponent<WeaponManager>() : null;
        }

        WeaponBase Gun()
        {
            var weapons = Guns();
            return weapons != null ? weapons.Current : null;
        }

        void CachePlayer()
        {
            if (motor == null)
                motor = FindAnyObjectByType<PlayerMotor>();
            if (motor == null)
                return;
            if (input == null)
                input = motor.GetComponent<PlayerInputHandler>();
            if (finisher == null)
                finisher = motor.GetComponent<FinisherSystem>();
            if (chips == null)
                chips = motor.GetComponent<ChipSystem>();
        }

        public void Skip()
        {
            if (!Active && PlayerPrefs.GetInt(Pref, 0) == 1)
            {
                OpenGate();
                return;
            }
            Complete();
        }

        void Complete()
        {
            if (!Active && PlayerPrefs.GetInt(Pref, 0) == 1)
            {
                OpenGate();
                return;
            }
            Active = false;
            Hint = "";
            PlayerPrefs.SetInt(Pref, 1);
            PlayerPrefs.Save();
            OpenGate();
            if (skipRoot != null)
                skipRoot.SetActive(false);
            FindAnyObjectByType<HUDController>()?.SetTask("");
            FindAnyObjectByType<HUDController>()?.ShowBanner("Обучение завершено");
        }

        public void OpenGate()
        {
            if (gate == null)
                return;
            var pos = gate.position;
            pos.y = 6.5f;
            gate.position = pos;
        }

        void EnsureUi()
        {
            if (skipRoot != null)
                return;
            var canvas = StationWidgets.Canvas("TutorialUI");
            canvas.GetComponent<Canvas>().sortingOrder = 16;
            var buttonGo = new GameObject("Skip", typeof(RectTransform));
            buttonGo.transform.SetParent(canvas.transform, false);
            var image = buttonGo.AddComponent<Image>();
            image.color = new Color(0.28f, 0.16f, 0.12f, 0.94f);
            var button = buttonGo.AddComponent<Button>();
            button.targetGraphic = image;
            var rt = buttonGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f);
            rt.sizeDelta = new Vector2(220f, 48f);
            var caption = MakeText(buttonGo.transform, "Caption", new Vector2(0.5f, 0.5f), new Vector2(200f, 40f), 18);
            caption.text = "Пропустить";
            button.onClick.AddListener(Skip);
            skipRoot = buttonGo;
        }

        static Text MakeText(Transform parent, string name, Vector2 anchor, Vector2 size, int font)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.fontSize = font;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.92f, 0.78f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            return text;
        }
    }

    public class TutorialStand : MonoBehaviour
    {
        public int order;
        public string text;
    }
}
