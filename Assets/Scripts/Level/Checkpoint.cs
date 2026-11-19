using UnityEngine;

namespace Steamblood
{
    public static class Checkpoint
    {
        public static bool Has => PlayerPrefs.GetInt("sb.has", 0) == 1;
        public static bool PendingContinue;

        public static void Save(PlayerMotor motor)
        {
            Write(motor, false);
            var hud = Object.FindAnyObjectByType<HUDController>();
            hud?.ShowBanner("ЧЕКПОИНТ");
        }

        public static void Remember(PlayerMotor motor)
        {
            if (!Has || motor == null)
                return;
            Write(motor, true);
        }

        public static void HandleDeath(PlayerResources resources)
        {
            if (resources == null)
                return;
            var motor = resources.GetComponent<PlayerMotor>();
            if (!Has || motor == null)
            {
                resources.Restore(resources.MaxHealth, resources.MaxWater, resources.MaxElectricity);
                return;
            }

            FlashbackManager.Instance?.Abort();
            CombatZone.ResetOpenFights();
            BossArena.ResetOpen();
            Apply(motor);
            var hud = Object.FindAnyObjectByType<HUDController>();
            hud?.ShowBanner("ЧЕКПОИНТ");
            resources.GrantGrace(0.8f);
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey("sb.has");
            PlayerPrefs.DeleteKey("sb.x");
            PlayerPrefs.DeleteKey("sb.y");
            PlayerPrefs.DeleteKey("sb.z");
            PlayerPrefs.DeleteKey("sb.yaw");
            PlayerPrefs.DeleteKey("sb.hp");
            PlayerPrefs.DeleteKey("sb.water");
            PlayerPrefs.DeleteKey("sb.elec");
            PlayerPrefs.DeleteKey("sb.weapon");
            PlayerPrefs.DeleteKey("sb.guns");
            PlayerPrefs.DeleteKey("sb.chip");
            PlayerPrefs.DeleteKey("sb.pAmmo");
            PlayerPrefs.DeleteKey("sb.pRes");
            PlayerPrefs.DeleteKey("sb.rAmmo");
            PlayerPrefs.DeleteKey("sb.rRes");
            PlayerPrefs.DeleteKey("sb.sAmmo");
            PlayerPrefs.DeleteKey("sb.sRes");
            PlayerPrefs.DeleteKey("sb.balloons");
            PlayerPrefs.DeleteKey("sb.hpLv");
            PlayerPrefs.DeleteKey("sb.wLv");
            PlayerPrefs.DeleteKey("sb.eLv");
            PlayerPrefs.DeleteKey("sb.dLv");
            PlayerPrefs.DeleteKey("sb.dmgLv");
            PlayerPrefs.DeleteKey("sb.rldLv");
            PlayerPrefs.DeleteKey("sb.points");
        }

        static void Write(PlayerMotor motor, bool keepPlace)
        {
            if (motor == null)
                return;
            var resources = motor.resources;
            Vector3 pos = motor.transform.position;
            float yaw = motor.transform.eulerAngles.y;
            if (keepPlace && Has)
            {
                pos = new Vector3(PlayerPrefs.GetFloat("sb.x"), PlayerPrefs.GetFloat("sb.y"), PlayerPrefs.GetFloat("sb.z"));
                yaw = PlayerPrefs.GetFloat("sb.yaw");
            }

            PlayerPrefs.SetInt("sb.has", 1);
            PlayerPrefs.SetFloat("sb.x", pos.x);
            PlayerPrefs.SetFloat("sb.y", pos.y);
            PlayerPrefs.SetFloat("sb.z", pos.z);
            PlayerPrefs.SetFloat("sb.yaw", yaw);
            if (resources != null)
            {
                PlayerPrefs.SetFloat("sb.hp", Mathf.Max(1f, resources.Health));
                PlayerPrefs.SetFloat("sb.water", resources.Water);
                PlayerPrefs.SetFloat("sb.elec", resources.Electricity);
            }

            var guns = motor.GetComponent<WeaponManager>();
            if (guns != null)
            {
                PlayerPrefs.SetInt("sb.weapon", guns.Index);
                PlayerPrefs.SetInt("sb.guns", guns.OwnedMask());
                WriteGun("p", guns.slots != null && guns.slots.Length > 0 ? guns.slots[0] : null);
                WriteGun("r", guns.slots != null && guns.slots.Length > 1 ? guns.slots[1] : null);
                WriteGun("s", guns.slots != null && guns.slots.Length > 2 ? guns.slots[2] : null);
                if (guns.slots != null && guns.slots.Length > 1 && guns.slots[1] is SteamRifle rifle)
                    PlayerPrefs.SetInt("sb.balloons", rifle.Balloons);
            }

            var chips = motor.GetComponent<ChipSystem>();
            if (chips != null)
                PlayerPrefs.SetInt("sb.chip", chips.Index);

            var upgrades = motor.GetComponent<PlayerUpgrades>();
            if (upgrades != null)
            {
                PlayerPrefs.SetInt("sb.hpLv", upgrades.healthLevel);
                PlayerPrefs.SetInt("sb.wLv", upgrades.waterLevel);
                PlayerPrefs.SetInt("sb.eLv", upgrades.electricityLevel);
                PlayerPrefs.SetInt("sb.dLv", upgrades.dashLevel);
                PlayerPrefs.SetInt("sb.dmgLv", upgrades.damageLevel);
                PlayerPrefs.SetInt("sb.rldLv", upgrades.reloadLevel);
            }
            var points = motor.GetComponent<UpgradePoints>();
            PlayerPrefs.SetInt("sb.points", points != null ? points.Points : 0);
            PlayerPrefs.Save();
        }

        static void WriteGun(string key, WeaponBase gun)
        {
            PlayerPrefs.SetInt("sb." + key + "Ammo", gun != null ? gun.Ammo : 0);
            PlayerPrefs.SetInt("sb." + key + "Res", gun != null ? gun.Reserve : 0);
        }

        public static void Apply(PlayerMotor motor)
        {
            var upgrades = motor.GetComponent<PlayerUpgrades>();
            if (upgrades == null)
                upgrades = motor.gameObject.AddComponent<PlayerUpgrades>();
            upgrades.ApplyLevels(
                PlayerPrefs.GetInt("sb.hpLv"),
                PlayerPrefs.GetInt("sb.wLv"),
                PlayerPrefs.GetInt("sb.eLv"),
                PlayerPrefs.GetInt("sb.dLv"),
                PlayerPrefs.GetInt("sb.dmgLv"),
                PlayerPrefs.GetInt("sb.rldLv"));
            var points = motor.GetComponent<UpgradePoints>();
            if (points == null)
                points = motor.gameObject.AddComponent<UpgradePoints>();
            points.SetPoints(PlayerPrefs.GetInt("sb.points"));

            var resources = motor.resources;
            resources?.Restore(
                PlayerPrefs.GetFloat("sb.hp"),
                PlayerPrefs.GetFloat("sb.water"),
                PlayerPrefs.GetFloat("sb.elec"));

            var guns = motor.GetComponent<WeaponManager>();
            if (guns != null && guns.slots != null)
            {
                if (PlayerPrefs.HasKey("sb.guns"))
                    guns.ApplyMask(PlayerPrefs.GetInt("sb.guns"));
                ReadGun(guns.slots.Length > 0 ? guns.slots[0] : null, "p");
                ReadGun(guns.slots.Length > 1 ? guns.slots[1] : null, "r");
                ReadGun(guns.slots.Length > 2 ? guns.slots[2] : null, "s");
                if (guns.slots.Length > 1 && guns.slots[1] is SteamRifle rifle)
                    rifle.SetBalloons(PlayerPrefs.GetInt("sb.balloons"));
                guns.Equip(PlayerPrefs.GetInt("sb.weapon"));
            }

            motor.GetComponent<ChipSystem>()?.SetIndex(PlayerPrefs.GetInt("sb.chip"));
            Teleport(motor, new Vector3(PlayerPrefs.GetFloat("sb.x"), PlayerPrefs.GetFloat("sb.y"), PlayerPrefs.GetFloat("sb.z")), PlayerPrefs.GetFloat("sb.yaw"));
        }

        static void ReadGun(WeaponBase gun, string key)
        {
            gun?.SetAmmo(PlayerPrefs.GetInt("sb." + key + "Ammo"), PlayerPrefs.GetInt("sb." + key + "Res"));
        }

        public static void Teleport(PlayerMotor motor, Vector3 position, float yaw)
        {
            var body = motor.GetComponent<CharacterController>();
            if (body != null)
                body.enabled = false;
            motor.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (body != null)
                body.enabled = true;
            motor.Halt();
            Physics.SyncTransforms();
        }
    }

    [DefaultExecutionOrder(80)]
    public class ContinueLoad : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Checkpoint.PendingContinue)
                return;
            var go = new GameObject("ContinueLoad");
            go.AddComponent<ContinueLoad>();
        }

        void Start()
        {
            Checkpoint.PendingContinue = false;
            var motor = FindAnyObjectByType<PlayerMotor>();
            if (motor != null && Checkpoint.Has)
                Checkpoint.Apply(motor);
            Destroy(gameObject);
        }
    }
}
