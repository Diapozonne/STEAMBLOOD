using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class PointsHud : MonoBehaviour
    {
        public Text value;
        UpgradePoints source;

        public static PointsHud Create(RectTransform parent)
        {
            var go = new GameObject("PointsHud", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<PointsHud>();
            var root = go.GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(1f, 1f);
            root.anchoredPosition = new Vector2(-210f, -48f);
            root.sizeDelta = new Vector2(96f, 32f);

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(root, false);
            var icon = iconGo.AddComponent<Image>();
            icon.sprite = PrototypeAssets.Diamond;
            icon.color = new Color(1f, 0.78f, 0.32f, 1f);
            icon.raycastTarget = false;
            var iconRt = icon.rectTransform;
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.sizeDelta = new Vector2(16f, 16f);

            var textGo = new GameObject("Value", typeof(RectTransform));
            textGo.transform.SetParent(root, false);
            hud.value = textGo.AddComponent<Text>();
            hud.value.font = PrototypeAssets.Font;
            hud.value.fontSize = 18;
            hud.value.alignment = TextAnchor.MiddleLeft;
            hud.value.color = new Color(1f, 0.86f, 0.45f, 1f);
            hud.value.raycastTarget = false;
            hud.value.text = "0";
            var textRt = hud.value.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(22f, 0f);
            textRt.offsetMax = Vector2.zero;
            return hud;
        }

        void OnEnable()
        {
            Bind();
        }

        void Update()
        {
            if (source == null)
                Bind();
        }

        void OnDisable()
        {
            if (source != null)
                source.OnPointsChanged -= Show;
            source = null;
        }

        void Bind()
        {
            var found = FindAnyObjectByType<UpgradePoints>();
            if (found == null || found == source)
                return;
            if (source != null)
                source.OnPointsChanged -= Show;
            source = found;
            source.OnPointsChanged += Show;
            Show(source.Points);
        }

        void Show(int points)
        {
            if (value != null)
                value.text = points.ToString();
        }
    }
}
