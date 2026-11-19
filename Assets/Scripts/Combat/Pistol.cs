using UnityEngine;

namespace Steamblood
{
    public class Pistol : WeaponBase
    {
        public const string ChapterKey = "sb.lastChance";
        public static float SpentNotice;

        bool lastChanceUsed;

        public override bool LastChanceSpent => lastChanceUsed;

        public override bool LastChanceReady =>
            !lastChanceUsed && resources != null && resources.Water <= 0.01f && resources.Electricity <= 0.01f;

        public static WeaponData CreateData()
        {
            var data = ScriptableObject.CreateInstance<WeaponData>();
            data.weaponName = "Пистолет";
            data.damage = 10f;
            data.fireRate = 0.3f;
            data.ammoMax = 24;
            data.ammoCurrent = 24;
            data.ammoReserve = 48;
            data.reloadTime = 1.5f;
            data.range = 100f;
            data.resourceType = WeaponResource.None;
            data.isHitscan = true;
            return data;
        }

        protected override void Awake()
        {
            if (data == null)
                data = CreateData();
            base.Awake();
            lastChanceUsed = PlayerPrefs.GetInt(ChapterKey, 0) == 1;
        }

        public static void ClearChapter()
        {
            PlayerPrefs.DeleteKey(ChapterKey);
            var live = Object.FindObjectsByType<Pistol>(FindObjectsInactive.Include);
            for (int i = 0; i < live.Length; i++)
            {
                if (live[i] != null)
                    live[i].lastChanceUsed = false;
            }
        }

        protected override float ModifyDamage(float damage)
        {
            if (!LastChanceReady)
                return damage;
            lastChanceUsed = true;
            PlayerPrefs.SetInt(ChapterKey, 1);
            SpentNotice = 1.8f;
            ResourceBar.BlinkOnce();
            AudioManager.Cue(a => a.Upgrade, 0.15f, "last-chance");
            return damage * 3f;
        }
    }
}
