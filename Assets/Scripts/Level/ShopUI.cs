using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class ShopUI : MonoBehaviour
    {
        public static ShopUI Instance { get; private set; }
        public bool IsOpen { get; private set; }

        PlayerResources resources;
        Text wallet;
        Text status;
        GameObject root;

        public static ShopUI Open(PlayerResources who)
        {
            UpgradeUI.HideActive();
            if (Instance == null)
                Instance = Build();
            Instance.Show(who);
            return Instance;
        }

        public static void HideActive()
        {
            if (Instance != null && Instance.IsOpen)
                Instance.Hide();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (!IsOpen)
                return;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Hide();
        }

        public bool BuyBalloon()
        {
            var rifle = Rifle();
            if (resources == null || rifle == null || resources.Water < 10f)
            {
                Say("Не хватает воды");
                return false;
            }
            resources.SpendWater(10f);
            rifle.AddBalloon();
            Done("Баллон пара +1");
            return true;
        }

        public bool BuyBattery()
        {
            if (resources == null || resources.Water < 10f)
            {
                Say("Не хватает воды");
                return false;
            }
            if (resources.Electricity >= resources.MaxElectricity - 0.01f)
            {
                Say("Заряд полон");
                return false;
            }
            resources.SpendWater(10f);
            resources.AddElectricity(25f);
            Done("Батарея +25 искры");
            return true;
        }

        public bool BuyMedkit()
        {
            if (resources == null || resources.Health >= resources.MaxHealth - 0.01f)
            {
                Say("Здоровье полно");
                return false;
            }
            if (resources.Water >= 15f)
                resources.SpendWater(15f);
            else if (resources.Electricity >= 15f)
                resources.SpendElectricity(15f);
            else
            {
                Say("Не хватает воды или искры");
                return false;
            }
            resources.AddHealth(25f);
            Done("Аптечка +25 HP");
            return true;
        }

        public bool BuyPistol()
        {
            var gun = Slot(0);
            if (resources == null || gun == null || resources.Water < 5f)
            {
                Say("Не хватает воды");
                return false;
            }
            resources.SpendWater(5f);
            gun.AddReserve(12);
            Done("Патроны пистолета +12");
            return true;
        }

        public bool BuyShotgun()
        {
            var gun = Slot(2);
            if (resources == null || gun == null || resources.Electricity < 8f)
            {
                Say("Не хватает искры");
                return false;
            }
            resources.SpendElectricity(8f);
            gun.AddReserve(4);
            Done("Патроны дробовика +4");
            return true;
        }

        void Done(string message)
        {
            Say(message);
            AudioManager.Cue(a => a.Buy);
            Checkpoint.Remember(resources != null ? resources.GetComponent<PlayerMotor>() : null);
            Refresh();
        }

        void Say(string message)
        {
            if (status != null)
                status.text = message;
        }

        void Show(PlayerResources who)
        {
            resources = who;
            IsOpen = true;
            if (root != null)
                root.SetActive(true);
            PlayerInputHandler.MenuOpen = true;
            who?.SetMenuLock(true);
            Hud()?.SetMenu(true);
            Refresh();
        }

        public void Hide()
        {
            if (!IsOpen)
                return;
            IsOpen = false;
            if (root != null)
                root.SetActive(false);
            PlayerInputHandler.MenuOpen = false;
            resources?.SetMenuLock(false);
            Hud()?.SetMenu(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Refresh()
        {
            if (resources == null || wallet == null)
                return;
            wallet.text = $"ВОДА  {Mathf.CeilToInt(resources.Water)}     ИСКРА  {Mathf.CeilToInt(resources.Electricity)}";
        }

        WeaponBase Slot(int index)
        {
            var guns = resources != null ? resources.GetComponent<WeaponManager>() : null;
            if (guns == null || guns.slots == null || index < 0 || index >= guns.slots.Length)
                return null;
            return guns.slots[index];
        }

        SteamRifle Rifle()
        {
            return Slot(1) as SteamRifle;
        }

        static HUDController Hud()
        {
            return Object.FindAnyObjectByType<HUDController>();
        }

        static ShopUI Build()
        {
            var host = StationWidgets.Canvas("ShopUI");
            var ui = host.AddComponent<ShopUI>();
            ui.root = StationWidgets.Panel(host.transform, "МАГАЗИН", out ui.wallet, out ui.status);
            StationWidgets.Row(ui.root.transform, "Balloon", "Баллон пара  +1   —  10 воды", () => ui.BuyBalloon());
            StationWidgets.Row(ui.root.transform, "Battery", "Батарея  +25 искры   —  10 воды", () => ui.BuyBattery());
            StationWidgets.Row(ui.root.transform, "Medkit", "Аптечка  +25 HP   —  15 воды или 15 искры", () => ui.BuyMedkit());
            StationWidgets.Row(ui.root.transform, "PistolAmmo", "Патроны пистолета  +12   —  5 воды", () => ui.BuyPistol());
            StationWidgets.Row(ui.root.transform, "ShotgunAmmo", "Патроны дробовика  +4   —  8 искры", () => ui.BuyShotgun());
            StationWidgets.Row(ui.root.transform, "Close", "Закрыть", () => ui.Hide());
            ui.root.SetActive(false);
            return ui;
        }
    }
}
