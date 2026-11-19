using UnityEngine;

namespace Steamblood
{
    public enum ProloguePhase
    {
        Off,
        Black,
        Pain,
        Voice,
        Tray,
        Choice,
        Praise,
        Install,
        Rise,
        Done
    }

    public class PrologueScene : MonoBehaviour
    {
        public const string Pref = "sb.prologue";
        public static PrologueScene Instance { get; private set; }
        public static bool Hold { get; set; }

        public ProloguePhase Phase { get; private set; }
        public static bool Running => Instance != null && Instance.Phase != ProloguePhase.Off && Instance.Phase != ProloguePhase.Done;

        PlayerMotor player;
        PlayerCamera view;
        PrologueUI ui;
        float timer;
        float rise;
        bool advance;
        bool choiceOpened;
        Vector3 bed = new Vector3(0f, 0.05f, -24f);
        Transform mossolArm;

        void Awake()
        {
            Instance = this;
            if (ShouldPlay())
                ImplantSelector.DeferIntro = true;
        }

        void Start()
        {
            if (Hold)
                return;
            if (ShouldPlay())
                Begin();
            else
                TutorialManager.Instance?.OpenGate();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static bool ShouldPlay()
        {
            return !PlayerPrefs.HasKey(Pref) && !Checkpoint.Has;
        }

        public void Begin()
        {
            player = FindAnyObjectByType<PlayerMotor>();
            if (player == null)
                return;
            view = player.GetComponentInChildren<PlayerCamera>();
            ui = PrologueUI.Create();
            Place(bed, 0f);
            player.SetLocked(true);
            player.Halt();
            PlayerInputHandler.StoryLock = true;
            FindAnyObjectByType<HUDController>()?.SetStory(true);
            if (view != null)
            {
                view.eyeHeight = 0.52f;
                view.YawCenter = 0f;
                view.YawLimit = 70f;
                view.PitchLimit = 32f;
            }
            ui.SetBlack(1f);
            ui.Say("");
            ui.ShowTitle(true);
            ui.ShowSkip(Skip);
            EnsureCast();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Phase = ProloguePhase.Black;
            timer = 0.75f;
        }

        public void Advance()
        {
            advance = true;
        }

        void Update()
        {
            if (Phase == ProloguePhase.Off || Phase == ProloguePhase.Done)
                return;
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                Skip();
                return;
            }
            if (mossolArm != null)
                mossolArm.localRotation = Quaternion.Euler(16f + Mathf.Sin(Time.time * 1.5f) * 14f, Mathf.Sin(Time.time * 0.6f) * 8f, 6f);
            if (view != null && (Phase == ProloguePhase.Voice || Phase == ProloguePhase.Tray || Phase == ProloguePhase.Praise))
                view.eyeHeight = 0.52f + Mathf.Sin(Time.time * 1.1f) * 0.015f;
            if (Phase == ProloguePhase.Choice)
            {
                if (choiceOpened && !ImplantSelectUI.IsOpen && PlayerPrefs.HasKey(ImplantSelector.PrefKey))
                    Enter(ProloguePhase.Install);
                return;
            }
            if (Phase == ProloguePhase.Rise)
            {
                rise += Time.deltaTime;
                if (view != null)
                    view.eyeHeight = Mathf.Lerp(0.52f, 1.7f, Mathf.Clamp01(rise / 1.4f));
                if (!advance && rise < 1.1f)
                    return;
            }
            else
            {
                timer -= Time.deltaTime;
                if (!advance && timer > 0f)
                    return;
            }
            advance = false;
            Step();
        }

        void Step()
        {
            if (Phase == ProloguePhase.Black)
                Enter(ProloguePhase.Pain);
            else if (Phase == ProloguePhase.Pain)
                Enter(ProloguePhase.Voice);
            else if (Phase == ProloguePhase.Voice)
                Enter(ProloguePhase.Tray);
            else if (Phase == ProloguePhase.Tray)
                Enter(ProloguePhase.Choice);
            else if (Phase == ProloguePhase.Install)
                Enter(ProloguePhase.Praise);
            else if (Phase == ProloguePhase.Praise)
                Enter(ProloguePhase.Rise);
            else if (Phase == ProloguePhase.Rise)
                Finish();
        }

        void Enter(ProloguePhase next)
        {
            Phase = next;
            advance = false;
            if (next == ProloguePhase.Pain)
            {
                ui?.SetBlack(0f);
                ui?.ShowTitle(true);
                ui?.Pulse(new Color(0.75f, 0.04f, 0.03f, 0.82f));
                view?.Shake(0.5f, 0.18f);
                WorldLook.Instance?.HurtFlash();
                AudioManager.Cue(a => a.Hurt);
                timer = 0.9f;
            }
            else if (next == ProloguePhase.Voice)
            {
                ui?.ShowTitle(false);
                ui?.Say("Мосол: Ты снова с нами, Хамер. Тело мы собрали. Руки… не вернуть. Но у нас есть кое-что.");
                timer = 4.2f;
            }
            else if (next == ProloguePhase.Tray)
            {
                if (player != null)
                    player.transform.rotation = Quaternion.Euler(0f, 28f, 0f);
                if (view != null)
                    view.YawCenter = 28f;
                ui?.Say("Мосол: На подносе три игрушки. Выбирай.");
                timer = 1.6f;
            }
            else if (next == ProloguePhase.Choice)
            {
                ui?.Say("");
                var selector = player != null ? player.GetComponent<ImplantSelector>() : null;
                if (selector != null)
                    ImplantSelectUI.Open(selector);
                choiceOpened = true;
            }
            else if (next == ProloguePhase.Praise)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                ui?.Say("Мосол: Хороший выбор. Не прогадай.");
                timer = 2.2f;
            }
            else if (next == ProloguePhase.Install)
            {
                ui?.Pulse(new Color(1f, 0.92f, 0.7f, 0.95f));
                if (player != null)
                {
                    FeelVfx.Steam(player.transform.position + Vector3.up * 0.8f);
                    FeelVfx.Steam(player.transform.position + new Vector3(0.3f, 0.9f, 0.2f));
                }
                AudioManager.Cue(a => a.Spark);
                AudioManager.Cue(a => a.Cut);
                view?.Shake(0.5f, 0.14f);
                timer = 1.2f;
            }
            else if (next == ProloguePhase.Rise)
            {
                ui?.Say("");
                ui?.SetBlack(0f);
                rise = 0f;
            }
        }

        public void Skip()
        {
            if (Phase == ProloguePhase.Off || Phase == ProloguePhase.Done)
                return;
            var selector = player != null ? player.GetComponent<ImplantSelector>() : null;
            if (!PlayerPrefs.HasKey(ImplantSelector.PrefKey))
                selector?.Choose(0);
            ImplantSelectUI.Close();
            Finish();
        }

        void Finish()
        {
            Phase = ProloguePhase.Done;
            if (view != null)
            {
                view.eyeHeight = 1.7f;
                view.YawLimit = 0f;
                view.PitchLimit = 0f;
            }
            PlayerInputHandler.StoryLock = false;
            PlayerInputHandler.MenuOpen = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (ui != null)
            {
                ui.ShowTitle(false);
                ui.SetBlack(0f);
                ui.HideSkip();
                ui.gameObject.SetActive(false);
            }
            player?.SetLocked(false);
            FindAnyObjectByType<HUDController>()?.SetStory(false);
            PlayerPrefs.SetInt(Pref, 1);
            PlayerPrefs.Save();
            TutorialManager.Instance?.Begin();
        }

        void EnsureCast()
        {
            if (GameObject.Find("PrologueCast") != null)
                return;
            var root = new GameObject("PrologueCast").transform;
            var brass = PrototypeAssets.Unlit(new Color(0.55f, 0.38f, 0.2f));
            var iron = PrototypeAssets.Unlit(new Color(0.22f, 0.2f, 0.2f));
            var mossol = new GameObject("Mossol").transform;
            mossol.SetParent(root, false);
            mossol.position = bed + new Vector3(1.25f, 0f, 0.85f);
            Prop(mossol, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.48f, 0.72f, 0.28f), brass);
            Prop(mossol, "Head", new Vector3(0f, 1.72f, 0f), new Vector3(0.28f, 0.28f, 0.26f), brass);
            mossolArm = Prop(mossol, "Arm", new Vector3(0.36f, 1.22f, 0.12f), new Vector3(0.12f, 0.58f, 0.12f), brass);
            var tray = new GameObject("Tray").transform;
            tray.SetParent(root, false);
            tray.position = bed + new Vector3(0.35f, 0f, 0.95f);
            Prop(tray, "Board", new Vector3(0f, 0.72f, 0f), new Vector3(0.7f, 0.06f, 0.38f), iron);
            Prop(tray, "Implant", new Vector3(0f, 0.8f, 0f), new Vector3(0.16f, 0.1f, 0.16f), PrototypeAssets.Unlit(new Color(0.2f, 0.85f, 0.95f)));
        }

        static Transform Prop(Transform parent, string name, Vector3 local, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;
            var collider = go.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
            return go.transform;
        }

        void Place(Vector3 position, float yaw)
        {
            var body = player.GetComponent<CharacterController>();
            if (body != null)
                body.enabled = false;
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (body != null)
                body.enabled = true;
        }
    }
}
