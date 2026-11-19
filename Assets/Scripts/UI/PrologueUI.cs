using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class PrologueUI : MonoBehaviour
    {
        public static string Line { get; private set; } = "";
        public bool BlackOn => black != null && black.color.a > 0.85f;

        Image black;
        Image flash;
        Text subtitle;
        Text title;
        float titleAlpha;
        float titleTarget;
        GameObject skip;

        public static PrologueUI Create()
        {
            var canvas = StationWidgets.Canvas("PrologueUI");
            canvas.GetComponent<Canvas>().sortingOrder = 24;
            var ui = canvas.AddComponent<PrologueUI>();
            ui.Build();
            return ui;
        }

        void Build()
        {
            black = Full("Black", new Color(0f, 0f, 0f, 1f));
            flash = Full("Flash", new Color(1f, 0.92f, 0.85f, 0f));
            subtitle = Text("Мосол", new Vector2(0f, -280f));
            subtitle.gameObject.SetActive(false);
            title = Text("Title", new Vector2(0f, 40f));
            title.fontSize = 54;
            title.color = new Color(0.95f, 0.78f, 0.42f, 0f);
            title.text = "STEAMBLOOD";
        }

        public void ShowTitle(bool on)
        {
            titleTarget = on ? 1f : 0f;
        }

        public void SetBlack(float alpha)
        {
            if (black == null)
                return;
            var color = black.color;
            color.a = Mathf.Clamp01(alpha);
            black.color = color;
        }

        public void Pulse()
        {
            Pulse(new Color(1f, 0.85f, 0.75f, 0.85f));
        }

        public void Pulse(Color color)
        {
            if (flash == null)
                return;
            flash.color = color;
        }

        public void ShowSkip(UnityEngine.Events.UnityAction skipPrologue)
        {
            if (skip != null)
                return;
            var go = new GameObject("SkipPrologue", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = new Color(0.28f, 0.16f, 0.12f, 0.94f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(skipPrologue);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f);
            rt.sizeDelta = new Vector2(280f, 48f);
            var caption = Text("SkipLabel", Vector2.zero);
            caption.transform.SetParent(go.transform, false);
            caption.fontSize = 18;
            caption.text = "Пропустить пролог";
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = Vector2.zero;
            caption.rectTransform.offsetMax = Vector2.zero;
            caption.rectTransform.anchoredPosition = Vector2.zero;
            skip = go;
        }

        public void HideSkip()
        {
            if (skip != null)
                skip.SetActive(false);
        }

        public void Say(string text)
        {
            Line = text ?? "";
            if (subtitle == null)
                return;
            subtitle.gameObject.SetActive(Line.Length > 0);
            subtitle.text = Line;
        }

        void Update()
        {
            if (flash != null && flash.color.a > 0.01f)
            {
                var color = flash.color;
                color.a = Mathf.MoveTowards(color.a, 0f, Time.deltaTime * 1.6f);
                flash.color = color;
            }
            if (title != null)
            {
                titleAlpha = Mathf.MoveTowards(titleAlpha, titleTarget, Time.deltaTime * 0.8f);
                var color = title.color;
                color.a = titleAlpha;
                title.color = color;
            }
        }

        Image Full(string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = color;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return image;
        }

        Text Text(string name, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.fontSize = 26;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.96f, 0.9f, 0.8f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1100f, 120f);
            rt.anchoredPosition = position;
            return text;
        }
    }
}
