using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class ImplantSelectUI : MonoBehaviour
    {
        static ImplantSelectUI live;
        ImplantSelector selector;

        public static bool IsOpen => live != null && live.gameObject.activeSelf;

        public static void Open(ImplantSelector owner)
        {
            if (owner == null)
                return;
            if (live == null)
            {
                var canvas = StationWidgets.Canvas("ImplantSelect");
                live = canvas.AddComponent<ImplantSelectUI>();
                live.Build();
            }
            live.selector = owner;
            var layer = live.GetComponent<Canvas>();
            if (layer != null)
                layer.sortingOrder = 55;
            live.gameObject.SetActive(true);
            PlayerInputHandler.MenuOpen = true;
            var hud = Object.FindAnyObjectByType<HUDController>();
            hud?.SetMenu(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public static void Close()
        {
            PlayerInputHandler.MenuOpen = false;
            var hud = Object.FindAnyObjectByType<HUDController>();
            hud?.SetMenu(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (live != null)
                live.gameObject.SetActive(false);
        }

        void Build()
        {
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            var image = panel.AddComponent<Image>();
            image.color = new Color(0.08f, 0.06f, 0.05f, 0.94f);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(860f, 560f);

            Heading(panel.transform, "ВЫБОР ИМПЛАНТА", 32, new Color(1f, 0.84f, 0.55f), new Vector2(0f, 230f));
            Heading(panel.transform, "Ствол: 1–3 и ЛКМ. Имплант: клавиша 4. Чипы: Tab. Q — супернавык.", 16, new Color(0.78f, 0.74f, 0.66f), new Vector2(0f, 188f));

            Choice(panel.transform, 0, new Color(0.9f, 0.5f, 0.18f), "КУЛАКИ", "Последствие трудолюбия. Удар в упор, вода, перегрев и взрыв. Чипы: Tab. Q — пар в пол.");
            Choice(panel.transform, 1, new Color(0.95f, 0.72f, 0.28f), "РАКЕТЫ", "Гнет патриотизма. ЛКМ — самонаводка на электричестве. ПКМ — кассета на воде. Shift+ЛКМ — большой патрон. Q — Рой.");
            Choice(panel.transform, 2, new Color(0.35f, 0.95f, 1f), "КЛИНКИ", "Авангард. Бумеранг пробивает туда и обратно. Чипов нет. Q — три клинка веером.");

            var reset = Button(panel.transform, "Reset", "Сбросить выбор", new Color(0.28f, 0.16f, 0.12f), new Vector2(0f, -230f));
            reset.onClick.AddListener(() => selector?.ResetChoice());
        }

        void Choice(Transform parent, int index, Color tint, string title, string body)
        {
            float y = 100f - index * 100f;
            var icon = new GameObject("Icon", typeof(RectTransform));
            icon.transform.SetParent(parent, false);
            var iconImage = icon.AddComponent<Image>();
            iconImage.sprite = PrototypeAssets.White;
            iconImage.color = tint;
            iconImage.raycastTarget = false;
            var iconRt = icon.GetComponent<RectTransform>();
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(54f, 54f);
            iconRt.anchoredPosition = new Vector2(-360f, y);

            var button = Button(parent, "Pick" + index, title + "  —  " + body, new Color(tint.r * 0.45f, tint.g * 0.45f, tint.b * 0.45f, 1f), new Vector2(40f, y));
            var captured = index;
            button.onClick.AddListener(() => selector?.Choose(captured));
        }

        static Button Button(Transform parent, string name, string caption, Color color, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(700f, 78f);
            rt.anchoredPosition = position;
            var text = Heading(go.transform, caption, 16, new Color(1f, 0.95f, 0.88f), Vector2.zero);
            text.alignment = TextAnchor.MiddleLeft;
            var label = text.rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(16f, 6f);
            label.offsetMax = new Vector2(-12f, -6f);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return button;
        }

        static Text Heading(Transform parent, string value, int size, Color color, Vector2 position)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(780f, 48f);
            rt.anchoredPosition = position;
            return text;
        }
    }
}
