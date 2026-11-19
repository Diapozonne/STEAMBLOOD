using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(20)]
    public class ChipSystem : MonoBehaviour
    {
        public ChipData[] slots = new ChipData[3];
        public float swapDuration = 1f;

        public int Index { get; private set; }
        public bool IsSwapping => swapTimer > 0f;
        public ChipData Active => slots != null && Index >= 0 && Index < slots.Length ? slots[Index] : null;
        public bool RareGranted { get; private set; }
        public float Swap01 => swapDuration <= 0.01f ? 1f : 1f - Mathf.Clamp01(swapTimer / swapDuration);

        PlayerInputHandler input;
        Transform cassette;
        Renderer cassetteRenderer;
        float swapTimer;
        int pending = -1;

        void Awake()
        {
            if (!Application.isPlaying)
                return;
            if (slots == null || slots.Length != 3 || slots[0] == null)
                BuildDefault();
        }

        void OnEnable()
        {
            input = GetComponent<PlayerInputHandler>();
        }

        void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            bool allowInput = input != null && !FlashbackManager.Cutscene && ChipsLive();
            if (allowInput && input.ChipNextPressed)
                SwitchChip((Index + 1) % 3);

            if (swapTimer <= 0f)
                return;
            swapTimer -= dt;
            SlideCassette();
            if (swapTimer > 0f || pending < 0)
                return;
            Index = pending;
            pending = -1;
            if (cassette != null)
                cassette.gameObject.SetActive(false);
        }

        public void GrantRare()
        {
            if (RareGranted)
                return;
            RareGranted = true;
            if (slots == null || slots.Length == 0 || slots[0] == null)
                BuildDefault();
            slots[0] = Make("Ядро", ChipDamageType.Physical, new Color(1f, 0.82f, 0.35f), Faction.Almight, 1.5f);
            slots[0].damageMultiplier = 1.35f;
        }

        public void SetIndex(int index)
        {
            if (slots == null || index < 0 || index >= slots.Length || slots[index] == null)
                return;
            Index = index;
            pending = -1;
            swapTimer = 0f;
            if (cassette != null)
                cassette.gameObject.SetActive(false);
        }

        public void SwitchChip(int index)
        {
            if (slots == null || index < 0 || index >= slots.Length || slots[index] == null)
                return;
            if (!IsSwapping && index == Index)
                return;
            pending = index;
            swapTimer = swapDuration;
            GearPose.Play(this, "SwitchChip", swapDuration);
            ShowCassette(slots[index].color);
        }

        public float Modify(float amount, Faction side)
        {
            var chip = Active;
            if (chip == null)
                return amount;
            float scale = chip.damageMultiplier;
            if (chip.factionMultiplier > 1.001f && chip.bonusFaction == side)
                scale *= chip.factionMultiplier;
            return amount * scale;
        }

        bool ChipsLive()
        {
            var list = GetComponents<ImplantBase>();
            if (list == null || list.Length == 0)
                return true;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null && list[i].enabled)
                    return list[i].usesChips;
            }
            return false;
        }

        void BuildDefault()
        {
            slots = new ChipData[3];
            slots[0] = Make("Молния", ChipDamageType.Lightning, new Color(0.35f, 0.9f, 1f), Faction.Cyber, 1.5f);
            slots[1] = Make("Огонь", ChipDamageType.Fire, new Color(1f, 0.42f, 0.12f), Faction.Steam, 1.5f);
            slots[2] = Make("Вода", ChipDamageType.Water, new Color(0.25f, 0.55f, 1f), Faction.Feral, 1.5f);
        }

        static ChipData Make(string chipName, ChipDamageType type, Color color, Faction bonus, float bonusScale)
        {
            var data = ScriptableObject.CreateInstance<ChipData>();
            data.chipName = chipName;
            data.damageType = type;
            data.damageMultiplier = 1f;
            data.color = color;
            data.bonusFaction = bonus;
            data.factionMultiplier = bonusScale;
            return data;
        }

        void ShowCassette(Color color)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam == null)
                return;
            if (cassette == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "ChipCassette";
                go.layer = 2;
                var col = go.GetComponent<Collider>();
                if (col != null)
                    DestroyImmediate(col);
                cassette = go.transform;
                cassette.SetParent(cam.transform, false);
                cassette.localScale = new Vector3(0.08f, 0.14f, 0.02f);
                cassetteRenderer = go.GetComponent<Renderer>();
            }
            cassette.gameObject.SetActive(true);
            if (cassetteRenderer != null)
                cassetteRenderer.sharedMaterial = PrototypeAssets.Unlit(color);
            SlideCassette();
        }

        void SlideCassette()
        {
            if (cassette == null)
                return;
            float t = Swap01;
            float slide = t < 0.5f ? t * 2f : 1f - (t - 0.5f) * 2f;
            cassette.localPosition = new Vector3(0.28f + slide * 0.18f, -0.2f, 0.58f);
            cassette.localRotation = Quaternion.Euler(8f, 18f, slide * 25f);
        }
    }
}
