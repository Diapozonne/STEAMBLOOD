using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class RageHud : MonoBehaviour
    {
        public Image fill;
        public Text label;

        public static RageHud Create(RectTransform parent)
        {
            var go = new GameObject("RageHud", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<RageHud>();
            var root = go.GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -18f);
            root.sizeDelta = new Vector2(280f, 28f);

            var back = NewImage(root, "Back", new Color(0.18f, 0.05f, 0.04f, 0.9f));
            Stretch(back.rectTransform);
            hud.fill = NewImage(back.rectTransform, "Fill", new Color(0.9f, 0.18f, 0.1f, 1f));
            hud.fill.type = Image.Type.Filled;
            hud.fill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(hud.fill.rectTransform);
            hud.label = NewText(root, "ЯРОСТЬ");
            Stretch(hud.label.rectTransform);
            go.SetActive(false);
            return hud;
        }

        public void Refresh()
        {
            var rage = RageSystem.Instance;
            var hud = GetComponentInParent<HUDController>();
            bool hidden = hud != null && (hud.Menu || hud.Memory);
            bool on = rage != null && rage.Visible && !hidden;
            if (gameObject.activeSelf != on)
                gameObject.SetActive(on);
            if (!on)
                return;
            if (fill != null)
                fill.fillAmount = Mathf.Max(rage.Remaining01, rage.Blend);
            if (label != null)
                label.text = rage.Remaining > 0.05f ? $"ЯРОСТЬ  {Mathf.CeilToInt(rage.Remaining)}" : "ЯРОСТЬ";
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

        static Text NewText(RectTransform parent, string value)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.text = value;
            text.fontSize = 16;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.92f, 0.86f, 1f);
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
