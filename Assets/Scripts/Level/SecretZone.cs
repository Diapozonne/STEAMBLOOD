using UnityEngine;

namespace Steamblood
{
    public class SecretZone : MonoBehaviour
    {
        public bool water = true;
        public bool grantChip;
        public bool grantUpgrade;
        public bool Claimed { get; private set; }

        void Reset()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null)
                box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor != null)
                Claim(motor);
        }

        public bool Claim(PlayerMotor player)
        {
            if (Claimed || player == null)
                return false;
            Claimed = true;
            UpgradePoints.Instance?.AddPoints(3);
            var resources = player.GetComponent<PlayerResources>();
            if (water)
                resources?.AddWater(25f);
            else
                resources?.AddElectricity(25f);
            if (grantChip)
                player.GetComponent<ChipSystem>()?.GrantRare();
            if (grantUpgrade)
                player.GetComponent<PlayerUpgrades>()?.GrantSecret();
            var hud = Object.FindAnyObjectByType<HUDController>();
            hud?.ShowBanner("СЕКРЕТ НАЙДЕН");
            AudioManager.Cue(a => a.Upgrade, 0.05f, "secret");
            return true;
        }
    }
}
