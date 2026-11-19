using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class UpgradeUI : MonoBehaviour
    {
        public static UpgradeUI Instance { get; private set; }
        public bool IsOpen { get; private set; }

        PlayerMotor motor;
        Text wallet;
        Text status;
        GameObject root;

        public static UpgradeUI Open(PlayerMotor who)
        {
            ShopUI.HideActive();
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

        public bool BuyHealth() => Buy(up => up.TryHealth(), "Максимум HP +25");
        public bool BuyWater() => Buy(up => up.TryWater(), "Максимум воды +25");
        public bool BuyElectricity() => Buy(up => up.TryElectricity(), "Максимум искры +25");
        public bool BuyDash() => Buy(up => up.TryDash(), "Скорость дэша +10%");
        public bool BuyDamage() => Buy(up => up.TryDamage(), "Урон оружия +10%");
        public bool BuyReload() => Buy(up => up.TryReload(), "Скорость перезарядки +10%");

        bool Buy(System.Func<PlayerUpgrades, bool> call, string message)
        {
            var upgrades = motor != null ? motor.GetComponent<PlayerUpgrades>() : null;
            if (upgrades == null || !call(upgrades))
            {
                if (status != null)
                    status.text = "Не хватает поинтов, либо уровень максимальный";
                return false;
            }
            if (status != null)
                status.text = message;
            Refresh();
            return true;
        }

        void Show(PlayerMotor who)
        {
            motor = who;
            if (who != null && who.GetComponent<PlayerUpgrades>() == null)
                who.gameObject.AddComponent<PlayerUpgrades>();
            IsOpen = true;
            if (root != null)
                root.SetActive(true);
            PlayerInputHandler.MenuOpen = true;
            who?.resources?.SetMenuLock(true);
            Object.FindAnyObjectByType<HUDController>()?.SetMenu(true);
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
            motor?.resources?.SetMenuLock(false);
            Object.FindAnyObjectByType<HUDController>()?.SetMenu(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Refresh()
        {
            var resources = motor != null ? motor.resources : null;
            var upgrades = motor != null ? motor.GetComponent<PlayerUpgrades>() : null;
            if (wallet == null || resources == null || upgrades == null)
                return;
            int points = motor.GetComponent<UpgradePoints>() != null ? motor.GetComponent<UpgradePoints>().Points : 0;
            wallet.text = $"ПОИНТЫ  {points}\n" +
                          $"HP {upgrades.healthLevel}/3   ВОДА {upgrades.waterLevel}/3   ИСКРА {upgrades.electricityLevel}/3\n" +
                          $"ДЭШ {upgrades.dashLevel}/2   УРОН {upgrades.damageLevel}/3   ПЕРЕЗАРЯДКА {upgrades.reloadLevel}/2";
        }

        static UpgradeUI Build()
        {
            var host = StationWidgets.Canvas("UpgradeUI");
            var ui = host.AddComponent<UpgradeUI>();
            ui.root = StationWidgets.Panel(host.transform, "ПРОКАЧКА", out ui.wallet, out ui.status);
            StationWidgets.Row(ui.root.transform, "Health", "Максимум HP +25   —  2 поинта", () => ui.BuyHealth());
            StationWidgets.Row(ui.root.transform, "Water", "Максимум воды +25   —  2 поинта", () => ui.BuyWater());
            StationWidgets.Row(ui.root.transform, "Electricity", "Максимум искры +25   —  2 поинта", () => ui.BuyElectricity());
            StationWidgets.Row(ui.root.transform, "Dash", "Скорость дэша +10%   —  3 поинта", () => ui.BuyDash());
            StationWidgets.Row(ui.root.transform, "Damage", "Урон оружия +10%   —  3 поинта", () => ui.BuyDamage());
            StationWidgets.Row(ui.root.transform, "Reload", "Скорость перезарядки +10%   —  2 поинта", () => ui.BuyReload());
            StationWidgets.Row(ui.root.transform, "Close", "Закрыть", () => ui.Hide());
            ui.root.SetActive(false);
            return ui;
        }
    }
}
