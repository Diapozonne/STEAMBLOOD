using UnityEngine;

namespace Steamblood
{
    public enum WeaponResource
    {
        None,
        Water,
        Electricity
    }

    [CreateAssetMenu(fileName = "WeaponData", menuName = "STEAMBLOOD/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        public string weaponName = "Оружие";
        public float damage = 10f;
        public float fireRate = 0.3f;
        public int ammoMax = 24;
        public int ammoCurrent = 24;
        public int ammoReserve = 48;
        public float reloadTime = 1.5f;
        public float range = 100f;
        public WeaponResource resourceType = WeaponResource.None;
        public float resourceCostPerShot;
        public bool isHitscan = true;
        public bool automatic;
        public int pellets = 1;
        public float spread;
        public GameObject projectilePrefab;
        public GameObject muzzleFlashPrefab;
        public AudioClip fireSound;
    }
}
