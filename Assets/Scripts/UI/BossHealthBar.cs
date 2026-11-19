using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public interface IBoss
    {
        string BossTitle { get; }
        int Phase { get; }
        Color PhaseColor { get; }
        float HealthFraction { get; }
    }

    public class BossHealthBar : MonoBehaviour
    {
        static BossHealthBar instance;

        RectTransform panel;
        Text titleText;
        Text phaseText;
        Image fill;
        EnemyBase bound;
        int shownPhase;

        public static bool IsShown => instance != null && instance.panel != null && instance.panel.gameObject.activeSelf;
        public static string ShownTitle => instance != null && instance.titleText != null ? instance.titleText.text : "";
        public static string ShownPhase => instance != null && instance.phaseText != null ? instance.phaseText.text : "";
        public static Color ShownColor => instance != null && instance.fill != null ? instance.fill.color : Color.clear;
        public static float ShownFill => instance != null && instance.fill != null ? instance.fill.fillAmount : 0f;

        public static void Present(EnemyBase boss)
        {
            if (boss is not IBoss)
                return;
            if (instance == null)
            {
                var go = new GameObject("BossHealthBar");
                instance = go.AddComponent<BossHealthBar>();
                instance.Build();
            }
            instance.Bind(boss);
        }

        public static void Dismiss()
        {
            if (instance != null)
                instance.Hide();
        }

        void Bind(EnemyBase boss)
        {
            bound = boss;
            shownPhase = 0;
            bool huge = boss is BossAlmight;
            if (panel != null)
            {
                panel.gameObject.SetActive(true);
                panel.sizeDelta = new Vector2(huge ? 1080f : 720f, huge ? 110f : 78f);
            }
            if (titleText != null)
                titleText.fontSize = huge ? 40 : 26;
            if (phaseText != null)
                phaseText.fontSize = huge ? 28 : 22;
            Refresh();
        }

        void Hide()
        {
            bound = null;
            if (panel != null)
                panel.gameObject.SetActive(false);
        }

        void Update()
        {
            if (bound == null || !bound.IsAlive || !bound.gameObject.activeInHierarchy)
            {
                if (panel != null && panel.gameObject.activeSelf)
                    Hide();
                return;
            }
            Refresh();
        }

        void Refresh()
        {
            if (bound is not IBoss boss || titleText == null)
                return;
            titleText.text = boss.BossTitle;
            phaseText.text = "ФАЗА " + boss.Phase;
            phaseText.color = boss.PhaseColor;
            fill.color = boss.PhaseColor;
            float target = Mathf.Clamp01(boss.HealthFraction);
            if (fill.fillAmount < 0.02f || Mathf.Abs(fill.fillAmount - target) > 0.45f)
                fill.fillAmount = target;
            else
                fill.fillAmount = Mathf.Lerp(fill.fillAmount, target, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            if (shownPhase != 0 && shownPhase != boss.Phase)
                AudioManager.Cue(a => a.BossHum);
            shownPhase = boss.Phase;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 22;
            gameObject.AddComponent<CanvasScaler>();

            var panelGo = new GameObject("Panel", typeof(RectTransform));
            panelGo.transform.SetParent(transform, false);
            panel = panelGo.GetComponent<RectTransform>();
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
            panel.pivot = new Vector2(0.5f, 1f);
            panel.anchoredPosition = new Vector2(0f, -16f);
            panel.sizeDelta = new Vector2(720f, 78f);

            titleText = Label(panel, "Title", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -4f), new Vector2(460f, 28f), 26, TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.75f));
            phaseText = Label(panel, "Phase", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-16f, -4f), new Vector2(180f, 28f), 22, TextAnchor.MiddleRight, Color.white);

            var backGo = new GameObject("Back", typeof(RectTransform));
            backGo.transform.SetParent(panel, false);
            var back = backGo.AddComponent<Image>();
            back.sprite = PrototypeAssets.White;
            back.color = new Color(0.06f, 0.05f, 0.05f, 0.92f);
            back.raycastTarget = false;
            var backRt = back.rectTransform;
            backRt.anchorMin = new Vector2(0f, 0f);
            backRt.anchorMax = new Vector2(1f, 0f);
            backRt.pivot = new Vector2(0.5f, 0f);
            backRt.anchoredPosition = new Vector2(0f, 8f);
            backRt.sizeDelta = new Vector2(-24f, 22f);

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(backRt, false);
            fill = fillGo.AddComponent<Image>();
            fill.sprite = PrototypeAssets.White;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.color = new Color(1f, 0.45f, 0.12f);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            panel.gameObject.SetActive(false);
        }

        static Text Label(RectTransform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchored, Vector2 size, int fontSize, TextAnchor align, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.fontSize = fontSize;
            text.alignment = align;
            text.color = color;
            text.raycastTarget = false;
            text.text = "";
            var rt = text.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchored;
            rt.sizeDelta = size;
            return text;
        }
    }
}
