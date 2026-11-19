using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class ChipHud : MonoBehaviour
    {
        public Image[] slots = new Image[3];
        public Image implantIcon;
        public Image chipIcon;
        public Text chipLabel;
        public Text heavyLabel;
        public Image heatFill;
        public GameObject heatRoot;
        public Image ultimate;
        public Text ultimateLabel;

        ChipSystem chips;
        ImplantBase implant;

        public static ChipHud Create(RectTransform parent)
        {
            var go = new GameObject("ChipHud", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<ChipHud>();
            var root = go.GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = new Vector2(0f, 0f);
            root.pivot = new Vector2(0f, 0f);
            root.anchoredPosition = new Vector2(24f, 78f);
            root.sizeDelta = new Vector2(320f, 100f);

            hud.implantIcon = NewImage(root, "Implant", new Color(0.9f, 0.55f, 0.2f, 0.95f));
            Place(hud.implantIcon.rectTransform, 0f, 0f, 44f, 44f);
            hud.chipIcon = NewImage(root, "ActiveChip", new Color(0.35f, 0.9f, 1f, 0.95f));
            Place(hud.chipIcon.rectTransform, 50f, 0f, 44f, 44f);

            for (int i = 0; i < 3; i++)
            {
                var slot = NewImage(root, "Chip" + (i + 1), new Color(0.1f, 0.12f, 0.14f, 0.92f));
                Place(slot.rectTransform, 102f + i * 32f, 8f, 28f, 28f);
                hud.slots[i] = slot;
            }

            hud.chipLabel = NewText(root, "ЧИП", 14);
            var labelRt = hud.chipLabel.rectTransform;
            labelRt.anchorMin = labelRt.anchorMax = new Vector2(0f, 0f);
            labelRt.pivot = new Vector2(0f, 0f);
            labelRt.anchoredPosition = new Vector2(0f, 46f);
            labelRt.sizeDelta = new Vector2(280f, 20f);

            var heat = new GameObject("FistHeat", typeof(RectTransform));
            heat.transform.SetParent(root, false);
            var heatRt = heat.GetComponent<RectTransform>();
            heatRt.anchorMin = heatRt.anchorMax = new Vector2(0f, 0f);
            heatRt.pivot = new Vector2(0f, 0f);
            heatRt.anchoredPosition = new Vector2(0f, 68f);
            heatRt.sizeDelta = new Vector2(140f, 8f);
            var back = NewImage(heatRt, "Back", new Color(0.12f, 0.08f, 0.06f, 0.9f));
            Stretch(back.rectTransform);
            hud.heatFill = NewImage(back.rectTransform, "Fill", new Color(1f, 0.4f, 0.15f));
            hud.heatFill.type = Image.Type.Filled;
            hud.heatFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(hud.heatFill.rectTransform);
            hud.heatRoot = heat;
            heat.SetActive(false);

            hud.ultimate = NewImage(root, "Ultimate", new Color(0.75f, 0.5f, 0.2f, 0.95f));
            Place(hud.ultimate.rectTransform, 206f, 0f, 44f, 44f);
            hud.ultimate.type = Image.Type.Filled;
            hud.ultimate.fillMethod = Image.FillMethod.Vertical;
            hud.ultimate.fillAmount = 1f;
            hud.ultimateLabel = NewText(hud.ultimate.rectTransform, "Q", 16);
            Stretch(hud.ultimateLabel.rectTransform);
            hud.heavyLabel = NewText(root, "", 16);
            Place(hud.heavyLabel.rectTransform, 256f, 8f, 56f, 28f);
            hud.heavyLabel.alignment = TextAnchor.MiddleLeft;
            return hud;
        }

        public void Refresh()
        {
            chips ??= FindAnyObjectByType<ChipSystem>();
            if (implant == null || !implant.enabled)
                implant = FindLive();
            var active = chips != null ? chips.Active : null;
            bool chipsOn = implant == null || implant.usesChips;
            if (chipLabel != null)
            {
                string implantName = implant != null ? implant.DisplayName : "ИМПЛАНТ";
                if (!chipsOn)
                    chipLabel.text = implantName;
                else if (chips != null && chips.IsSwapping)
                    chipLabel.text = implantName + "  ·  СМЕНА";
                else if (active != null)
                    chipLabel.text = implantName + "  ·  " + active.chipName;
                else
                    chipLabel.text = implantName;
            }
            if (implantIcon != null)
                implantIcon.color = implant != null ? implant.Accent : new Color(0.3f, 0.3f, 0.3f, 0.8f);
            if (chipIcon != null)
            {
                chipIcon.gameObject.SetActive(chipsOn);
                if (chipsOn && active != null)
                    chipIcon.color = active.color;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                    continue;
                slots[i].gameObject.SetActive(chipsOn);
                var data = chips != null && chips.slots != null && i < chips.slots.Length ? chips.slots[i] : null;
                bool on = chips != null && chips.Index == i && !chips.IsSwapping;
                Color tint = data != null ? data.color : Color.gray;
                slots[i].color = on ? tint : new Color(tint.r * 0.35f, tint.g * 0.35f, tint.b * 0.35f, 0.85f);
                if (chips != null && chips.IsSwapping)
                    slots[i].color = Color.Lerp(tint * 0.45f, tint, Mathf.PingPong(Time.time * 3f, 0.35f));
            }

            bool show = implant != null && implant.ShowHeat;
            if (heatRoot != null && heatRoot.activeSelf != show)
                heatRoot.SetActive(show);
            if (heatFill != null && implant != null)
                heatFill.fillAmount = Mathf.Lerp(heatFill.fillAmount, implant.Heat01, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));

            if (ultimate != null && implant != null)
            {
                ultimate.fillAmount = Mathf.Lerp(ultimate.fillAmount, implant.Ultimate01, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                ultimate.color = implant.UltimateCooldown > 0.05f
                    ? new Color(0.28f, 0.22f, 0.16f, 0.85f)
                    : implant.Accent;
            }
            if (heavyLabel != null)
            {
                bool rockets = implant != null && implant.HeavyMax > 0;
                heavyLabel.gameObject.SetActive(rockets);
                if (rockets)
                    heavyLabel.text = implant.HeavyAmmo + "/" + implant.HeavyMax;
            }
        }

        static ImplantBase FindLive()
        {
            var found = FindObjectsByType<ImplantBase>(FindObjectsInactive.Include);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].enabled)
                    return found[i];
            }
            return null;
        }

        static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        static Image NewImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text NewText(RectTransform parent, string value, int size)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.95f, 0.92f, 0.84f, 1f);
            text.raycastTarget = false;
            return text;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
