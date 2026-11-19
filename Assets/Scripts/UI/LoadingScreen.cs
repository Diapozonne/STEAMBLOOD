using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Steamblood
{
    public class LoadingScreen : MonoBehaviour
    {
        static readonly string[] Lines =
        {
            "Прогрев котла",
            "Набор давления",
            "Сверка затвора",
            "Неон на контуре",
            "Память вскипает"
        };

        CanvasGroup group;
        Image fill;
        Image tip;
        Text percent;
        Text line;
        RectTransform gear;
        float shown;
        int lineIndex;

        public static void Load(string scene)
        {
            if (string.IsNullOrEmpty(scene))
                return;
            Time.timeScale = 1f;
            var host = new GameObject("LoadingScreen");
            DontDestroyOnLoad(host);
            host.AddComponent<LoadingScreen>().Begin(scene);
        }

        void Begin(string scene)
        {
            Build();
            StartCoroutine(Run(scene));
        }

        void Build()
        {
            var root = StationWidgets.Canvas("LoadingUI");
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.sortingOrder = 80;
            group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = true;

            Plate(root.transform, "Veil", new Color(0.015f, 0.01f, 0.012f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var glow = Plate(root.transform, "Glow", new Color(0.85f, 0.42f, 0.12f, 0.16f), new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f), new Vector2(900f, 280f), Vector2.zero);
            glow.GetComponent<Image>().raycastTarget = false;

            gear = new GameObject("Gear", typeof(RectTransform)).GetComponent<RectTransform>();
            gear.SetParent(root.transform, false);
            gear.anchorMin = gear.anchorMax = new Vector2(0.5f, 0.58f);
            gear.sizeDelta = new Vector2(220f, 220f);
            for (int i = 0; i < 8; i++)
                Tooth(gear, i * 45f, new Vector2(150f, 16f));
            var hub = Plate(gear, "Hub", new Color(0.78f, 0.52f, 0.2f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(74f, 74f), Vector2.zero);
            hub.GetComponent<Image>().sprite = PrototypeAssets.Circle;
            var eye = Plate(gear, "Eye", new Color(0.12f, 0.85f, 0.92f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, 18f), Vector2.zero);
            eye.GetComponent<Image>().sprite = PrototypeAssets.Circle;

            var title = Caption(root.transform, "STEAMBLOOD", 42, new Vector2(0f, 40f), new Color(1f, 0.8f, 0.46f));
            title.fontStyle = FontStyle.Bold;
            line = Caption(root.transform, Lines[0], 22, new Vector2(0f, -20f), new Color(0.75f, 0.88f, 0.9f, 0.9f));

            var track = Plate(root.transform, "Track", new Color(0.08f, 0.06f, 0.05f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(640f, 10f), new Vector2(0f, -90f));
            fill = Plate(track, "Fill", new Color(0.95f, 0.62f, 0.22f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 10f), Vector2.zero).GetComponent<Image>();
            var fillRt = fill.rectTransform;
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.anchoredPosition = Vector2.zero;
            tip = Plate(track, "Tip", new Color(0.35f, 0.95f, 1f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 18f), Vector2.zero).GetComponent<Image>();
            tip.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            percent = Caption(root.transform, "0%", 18, new Vector2(0f, -124f), new Color(1f, 0.86f, 0.62f, 0.85f));
        }

        IEnumerator Run(string scene)
        {
            var op = SceneManager.LoadSceneAsync(scene);
            if (op == null)
            {
                Destroy(gameObject);
                yield break;
            }
            op.allowSceneActivation = false;
            while (op.progress < 0.9f || shown < 2.4f)
            {
                shown += Time.unscaledDeltaTime;
                float load = Mathf.Clamp01(op.progress / 0.9f);
                float visual = op.progress >= 0.9f ? Mathf.Clamp01(shown / 2.4f) : Mathf.Min(load, shown / 2.4f);
                SetBar(visual);
                int next = Mathf.FloorToInt(shown / 0.55f) % Lines.Length;
                if (next != lineIndex)
                {
                    lineIndex = next;
                    if (line != null)
                        line.text = Lines[lineIndex];
                }
                if (gear != null)
                    gear.localRotation = Quaternion.Euler(0f, 0f, -shown * 70f);
                yield return null;
            }

            SetBar(1f);
            if (line != null)
                line.text = "Затвор открыт";
            yield return new WaitForSecondsRealtime(0.28f);
            op.allowSceneActivation = true;
            while (!op.isDone)
                yield return null;
            yield return null;

            float fade = 0f;
            while (fade < 0.55f)
            {
                fade += Time.unscaledDeltaTime;
                if (group != null)
                    group.alpha = 1f - Mathf.Clamp01(fade / 0.55f);
                yield return null;
            }
            Destroy(gameObject);
        }

        void SetBar(float value)
        {
            value = Mathf.Clamp01(value);
            if (fill != null)
                fill.rectTransform.sizeDelta = new Vector2(640f * value, 10f);
            if (tip != null)
                tip.rectTransform.anchoredPosition = new Vector2(640f * value, 0f);
            if (percent != null)
                percent.text = Mathf.RoundToInt(value * 100f) + "%";
        }

        static void Tooth(RectTransform parent, float angle, Vector2 size)
        {
            var tooth = Plate(parent, "Tooth", new Color(0.62f, 0.4f, 0.16f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, Vector2.zero);
            float rad = angle * Mathf.Deg2Rad;
            tooth.anchoredPosition = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * 78f;
            tooth.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }

        static RectTransform Plate(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = color;
            image.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        static Text Caption(Transform parent, string value, int size, Vector2 position, Color color)
        {
            var go = new GameObject("Caption", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(900f, 70f);
            return text;
        }
    }
}
