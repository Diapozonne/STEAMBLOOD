using UnityEngine;
using UnityEngine.InputSystem;

namespace Steamblood
{
    [DefaultExecutionOrder(60)]
    public class ImplantSelector : MonoBehaviour
    {
        public const string PrefKey = "sb.implant";
        public static bool DeferIntro { get; set; }

        ImplantBase[] implants;

        void Awake()
        {
            if (!Application.isPlaying)
                return;
            Ensure();
            if (PlayerPrefs.HasKey(PrefKey))
                Apply(PlayerPrefs.GetInt(PrefKey), false);
            else
                SetAll(false);
        }

        void Start()
        {
            if (DeferIntro || PlayerPrefs.HasKey(PrefKey))
                return;
            ImplantSelectUI.Open(this);
        }

        void Update()
        {
            if (ArmRipSequence.Disarmed || ArmRipSequence.Playing)
                return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f7Key.wasPressedThisFrame)
                return;
            if (ImplantSelectUI.IsOpen)
                return;
            ImplantSelectUI.Open(this);
        }

        public void Choose(int index)
        {
            index = Mathf.Clamp(index, 0, 2);
            PlayerPrefs.SetInt(PrefKey, index);
            PlayerPrefs.Save();
            Apply(index, true);
            ImplantSelectUI.Close();
        }

        public void ResetChoice()
        {
            PlayerPrefs.DeleteKey(PrefKey);
            PlayerPrefs.Save();
            SetAll(false);
            ImplantSelectUI.Open(this);
        }

        public void Ensure()
        {
            if (GetComponent<ChipSystem>() == null)
                gameObject.AddComponent<ChipSystem>();
            if (GetComponent<FistImplant>() == null)
                gameObject.AddComponent<FistImplant>();
            if (GetComponent<RocketImplant>() == null)
                gameObject.AddComponent<RocketImplant>();
            if (GetComponent<BladeImplant>() == null)
                gameObject.AddComponent<BladeImplant>();
            implants = GetComponents<ImplantBase>();
        }

        void Apply(int index, bool banner)
        {
            Ensure();
            var kind = (ImplantKind)Mathf.Clamp(index, 0, 2);
            for (int i = 0; i < implants.Length; i++)
                implants[i].enabled = implants[i].Kind == kind;
            if (!banner)
                return;
            var hud = FindAnyObjectByType<HUDController>();
            var live = ImplantBase.Current(this);
            if (hud != null && live != null)
                hud.ShowBanner(live.DisplayName);
        }

        void SetAll(bool on)
        {
            Ensure();
            for (int i = 0; i < implants.Length; i++)
                implants[i].enabled = on;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var player = Object.FindAnyObjectByType<PlayerMotor>();
            if (player == null || player.GetComponent<ImplantSelector>() != null)
                return;
            player.gameObject.AddComponent<ImplantSelector>();
        }
    }
}
