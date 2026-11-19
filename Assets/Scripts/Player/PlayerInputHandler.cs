using UnityEngine;
using UnityEngine.InputSystem;

namespace Steamblood
{
    [DefaultExecutionOrder(-100)]
    public class PlayerInputHandler : MonoBehaviour
    {
        public InputActionAsset actions;

        InputActionAsset runtime;
        InputAction move;
        InputAction look;
        InputAction jump;
        InputAction dash;
        InputAction slide;
        InputAction finisher;
        InputAction attack;
        InputAction fire;
        InputAction altFire;
        InputAction reload;
        InputAction scrollWeapons;
        readonly InputAction[] weaponSlots = new InputAction[4];
        readonly InputAction[] chipSlots = new InputAction[3];
        InputAction chipNext;
        InputAction ultimate;

        public static bool MenuOpen { get; set; }
        public static bool StoryLock { get; set; }

        public Vector2 Move => MenuOpen || move == null ? Vector2.zero : move.ReadValue<Vector2>();
        public Vector2 Look
        {
            get
            {
                if (MenuOpen)
                    return Vector2.zero;
                if (StoryLock)
                    return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
                if (look == null || Cursor.lockState != CursorLockMode.Locked)
                    return Vector2.zero;
                return look.ReadValue<Vector2>();
            }
        }
        public bool JumpHeld => !MenuOpen && jump != null && jump.IsPressed();
        public bool JumpPressed => !MenuOpen && jump != null && jump.WasPressedThisFrame();
        public bool JumpReleased => !MenuOpen && jump != null && jump.WasReleasedThisFrame();
        public bool DashPressed => !MenuOpen && dash != null && dash.WasPressedThisFrame();
        public bool SlidePressed => !MenuOpen && slide != null && slide.WasPressedThisFrame();
        public bool FinisherPressed => !StoryLock && !MenuOpen && finisher != null && finisher.WasPressedThisFrame();
        bool suppressAttack;

        public bool AttackPressed => !suppressAttack && attack != null && attack.WasPressedThisFrame();
        public bool FirePressed => Allowed && ((fire != null && fire.WasPressedThisFrame()) || (fire == null && attack != null && attack.WasPressedThisFrame()));
        public bool FireHeld => Allowed && ((fire != null && fire.IsPressed()) || (fire == null && attack != null && attack.IsPressed()));
        public bool AltFirePressed => Allowed && altFire != null && altFire.WasPressedThisFrame();
        public bool AltFireHeld => Allowed && altFire != null && altFire.IsPressed();
        public bool HeavyHeld => Allowed && dash != null && dash.IsPressed();
        public bool ReloadPressed => !StoryLock && !MenuOpen && reload != null && reload.WasPressedThisFrame();
        public float WeaponScroll => MenuOpen || scrollWeapons == null ? 0f : scrollWeapons.ReadValue<Vector2>().y;
        public bool WeaponSlotPressed(int index) =>
            !MenuOpen && index >= 0 && index < weaponSlots.Length && weaponSlots[index] != null && weaponSlots[index].WasPressedThisFrame();
        public bool ChipSlotPressed(int index) =>
            Allowed && index >= 0 && index < chipSlots.Length && chipSlots[index] != null && chipSlots[index].WasPressedThisFrame();
        public bool ChipNextPressed => Allowed && chipNext != null && chipNext.WasPressedThisFrame();
        public bool UltimatePressed => Allowed && ultimate != null && ultimate.WasPressedThisFrame();
        bool Allowed => !StoryLock && !MenuOpen && !suppressAttack && Cursor.lockState == CursorLockMode.Locked;

        void OnEnable()
        {
            runtime = actions != null ? Instantiate(actions) : BuildFallback();
            var map = runtime.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            jump = map.FindAction("Jump", true);
            dash = map.FindAction("Dash", true);
            slide = map.FindAction("Slide", true);
            finisher = map.FindAction("Finisher", true);
            attack = map.FindAction("Attack", true);
            fire = map.FindAction("Fire");
            altFire = map.FindAction("AltFire");
            reload = map.FindAction("Reload");
            scrollWeapons = map.FindAction("SwitchWeaponScroll");
            for (int i = 0; i < 4; i++)
                weaponSlots[i] = map.FindAction("SwitchWeapon" + (i + 1));
            for (int i = 0; i < 3; i++)
                chipSlots[i] = map.FindAction("SwitchChip" + (i + 1));
            chipNext = map.FindAction("SwitchChipNext");
            ultimate = map.FindAction("UseUltimate");
            map.Enable();
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Update()
        {
            suppressAttack = false;
            ToggleGod();
            if (MenuOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                suppressAttack = true;
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !PrologueScene.Running)
            {
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = locked;
            }

            if (!StoryLock && Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                suppressAttack = true;
            }
        }

        void ToggleGod()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f8Key.wasPressedThisFrame)
                return;
            var resources = GetComponent<PlayerResources>();
            if (resources == null)
                return;
            resources.SetGodMode(!resources.GodMode);
            var hud = FindAnyObjectByType<HUDController>();
            hud?.ShowBanner(resources.GodMode ? "НЕУЯЗВИМОСТЬ" : "УРОН ВКЛЮЧЁН");
        }

        void OnDisable()
        {
            if (runtime != null)
            {
                runtime.Disable();
                Destroy(runtime);
                runtime = null;
            }
        }

        static InputActionAsset BuildFallback()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = asset.AddActionMap("Player");
            var moveAction = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            map.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
            map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            map.AddAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
            map.AddAction("Slide", InputActionType.Button, "<Keyboard>/c");
            map.AddAction("Finisher", InputActionType.Button, "<Keyboard>/e");
            map.AddAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            map.AddAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            map.AddAction("AltFire", InputActionType.Button, "<Mouse>/rightButton");
            map.AddAction("Reload", InputActionType.Button, "<Keyboard>/r");
            map.AddAction("SwitchWeapon1", InputActionType.Button, "<Keyboard>/1");
            map.AddAction("SwitchWeapon2", InputActionType.Button, "<Keyboard>/2");
            map.AddAction("SwitchWeapon3", InputActionType.Button, "<Keyboard>/3");
            map.AddAction("SwitchWeapon4", InputActionType.Button, "<Keyboard>/4");
            map.AddAction("SwitchWeaponScroll", InputActionType.Value, "<Mouse>/scroll", expectedControlLayout: "Vector2");
            map.AddAction("SwitchChip1", InputActionType.Button, "<Keyboard>/1");
            map.AddAction("SwitchChip2", InputActionType.Button, "<Keyboard>/2");
            map.AddAction("SwitchChip3", InputActionType.Button, "<Keyboard>/3");
            map.AddAction("SwitchChipNext", InputActionType.Button, "<Keyboard>/tab");
            map.AddAction("UseUltimate", InputActionType.Button, "<Keyboard>/q");
            return asset;
        }
    }
}
