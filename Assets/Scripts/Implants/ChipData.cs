using UnityEngine;

namespace Steamblood
{
    public enum ChipDamageType
    {
        Lightning,
        Fire,
        Water,
        Physical
    }

    [CreateAssetMenu(menuName = "STEAMBLOOD/Chip Data", fileName = "Chip")]
    public class ChipData : ScriptableObject
    {
        public string chipName = "Чип";
        public ChipDamageType damageType = ChipDamageType.Physical;
        public float damageMultiplier = 1f;
        public Color color = Color.white;
        public GameObject effectPrefab;
        public Faction bonusFaction = Faction.Cyber;
        public float factionMultiplier = 1f;
    }
}
