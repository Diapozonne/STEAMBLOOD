using System;
using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public static class StationWidgets
    {
        static int row;

        public static GameObject Canvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        public static GameObject Panel(Transform parent, string title, out Text wallet, out Text status)
        {
            row = 0;
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            var image = panel.AddComponent<Image>();
            image.color = new Color(0.1f, 0.07f, 0.05f, 0.94f);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(760f, 560f);

            var heading = Label(panel.transform, title, 32, new Color(1f, 0.84f, 0.55f));
            heading.rectTransform.anchoredPosition = new Vector2(0f, 230f);
            heading.alignment = TextAnchor.MiddleCenter;

            wallet = Label(panel.transform, "", 20, new Color(0.75f, 0.9f, 0.95f));
            wallet.rectTransform.anchoredPosition = new Vector2(0f, 175f);
            wallet.rectTransform.sizeDelta = new Vector2(700f, 64f);
            wallet.alignment = TextAnchor.MiddleCenter;

            status = Label(panel.transform, "", 18, new Color(0.95f, 0.8f, 0.45f));
            status.rectTransform.anchoredPosition = new Vector2(0f, -240f);
            status.alignment = TextAnchor.MiddleCenter;
            return panel;
        }

        public static Button Row(Transform parent, string name, string caption, Action action)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = name == "Close"
                ? new Color(0.28f, 0.16f, 0.12f, 1f)
                : new Color(0.5f, 0.32f, 0.16f, 1f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action());
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(680f, 46f);
            rt.anchoredPosition = new Vector2(0f, 120f - row * 54f);
            row++;

            var text = Label(go.transform, caption, 18, new Color(1f, 0.95f, 0.86f));
            text.alignment = TextAnchor.MiddleLeft;
            var labelRt = text.rectTransform;
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(18f, 0f);
            labelRt.offsetMax = new Vector2(-12f, 0f);
            text.raycastTarget = false;
            return button;
        }

        static Text Label(Transform parent, string value, int size, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(700f, 42f);
            return text;
        }
    }
}
