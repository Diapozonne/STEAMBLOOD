using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Steamblood
{
    public class LoadCurtain : MonoBehaviour
    {
        public static LoadCurtain Instance { get; private set; }

        static readonly string[] Lines =
        {
            "ПРОГРЕВ КОТЛОВ",
            "НАБОР ДАВЛЕНИЯ",
            "СМАЗКА ШЕСТЕРЕН",
            "ОТКРЫТИЕ ЗАТВОРОВ"
        };

        CanvasGroup group;
        RectTransform ringA;
        RectTransform ringB;
        RectTransform gem;
        Image fill;
        Text status;
        float boot = 1.35f;
        bool loading;
        bool hold = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Instance != null)
                return;
            var go = new GameObject("LoadCurtain");
            DontDestroyOnLoad(go);
            go.AddComponent<LoadCurtain>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Build();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Release()
        {
            boot = 0f;
            hold = false;
            loading = false;
            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }
        }

        public void LoadScene(string sceneName)
        {
            if (loading || string.IsNullOrEmpty(sceneName))
                return;
            loading = true;
            hold = true;
            StartCoroutine(Run(sceneName));
        }

        IEnumerator Run(string sceneName)
        {
            var op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                loading = false;
                hold = false;
                yield break;
            }
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                SetFill(Mathf.Clamp01(op.progress / 0.9f) * 0.85f);
                yield return null;
            }
            SetFill(1f);
            status.text = "ЗАТВОРЫ ОТКРЫТЫ";
            yield return new WaitForSecondsRealtime(0.45f);
            op.allowSceneActivation = true;
            while (!op.isDone)
                yield return null;
            loading = false;
            hold = false;
            boot = 0f;
        }

        void Update()
        {
            if (!loading)
            {
                if (boot > 0f)
                    boot -= Time.unscaledDeltaTime;
                hold = boot > 0f && SceneManager.GetActiveScene().name == "MainMenu";
            }

            float target = hold || loading ? 1f : 0f;
            float speed = target > group.alpha ? 4.5f : 1.15f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * speed);
            group.blocksRaycasts = group.alpha > 0.04f;
            group.interactable = group.blocksRaycasts;

            float t = Time.unscaledTime;
            if (ringA != null)
                ringA.localRotation = Quaternion.Euler(0f, 0f, -t * 70f);
            if (ringB != null)
                ringB.localRotation = Quaternion.Euler(0f, 0f, t * 110f);
            if (gem != null)
                gem.localScale = Vector3.one * (1f + Mathf.Sin(t * 3.2f) * 0.08f);
            if (!loading && hold)
                SetFill(0.18f + Mathf.PingPong(t * 0.4f, 0.62f));
            if (status != null && (loading || hold) && (fill == null || fill.rectTransform.anchorMax.x < 0.98f))
                status.text = Lines[Mathf.FloorToInt(t * 0.7f) % Lines.Length];
        }

        void SetFill(float value)
        {
            if (fill == null)
                return;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }

        void Build()
        {
            var root = StationWidgets.Canvas("LoadCurtainUI");
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.sortingOrder = 500;
            group = root.AddComponent<CanvasGroup>();
            group.alpha = 1f;

            var plate = Image(root.transform, "Plate", PrototypeAssets.White, new Color(0.03f, 0.018f, 0.015f, 1f));
            Stretch(plate.rectTransform);

            var wash = Image(root.transform, "Wash", PrototypeAssets.White, new Color(0.45f, 0.16f, 0.05f, 0.28f));
            wash.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            wash.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            wash.rectTransform.sizeDelta = new Vector2(2400f, 700f);
            wash.rectTransform.anchoredPosition = new Vector2(0f, 80f);

            ringA = Ring(root.transform, "RingA", 280f, new Color(0.86f, 0.58f, 0.22f, 0.95f));
            ringB = Ring(root.transform, "RingB", 196f, new Color(0.25f, 0.86f, 0.92f, 0.9f));
            gem = Image(root.transform, "Gem", PrototypeAssets.Diamond, new Color(1f, 0.78f, 0.38f, 1f)).rectTransform;
            gem.anchorMin = gem.anchorMax = new Vector2(0.5f, 0.5f);
            gem.sizeDelta = new Vector2(28f, 28f);
            gem.anchoredPosition = new Vector2(0f, 36f);

            var title = Label(root.transform, "STEAMBLOOD", 64, new Vector2(0f, -78f), new Color(1f, 0.82f, 0.48f));
            title.fontStyle = FontStyle.Bold;
            Label(root.transform, "ЛАТУНЬ    ·    НЕОН", 16, new Vector2(0f, -132f), new Color(0.65f, 0.86f, 0.9f, 0.85f));

            var track = Image(root.transform, "Track", PrototypeAssets.White, new Color(0.12f, 0.08f, 0.06f, 1f));
            track.rectTransform.anchorMin = track.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(460f, 8f);
            track.rectTransform.anchoredPosition = new Vector2(0f, -188f);
            fill = Image(track.transform, "Fill", PrototypeAssets.White, new Color(0.95f, 0.62f, 0.22f, 1f));
            Stretch(fill.rectTransform);
            fill.rectTransform.anchorMax = new Vector2(0.08f, 1f);

            status = Label(root.transform, Lines[0], 18, new Vector2(0f, -230f), new Color(0.9f, 0.78f, 0.58f, 0.9f));
        }

        static RectTransform Ring(Transform parent, string name, float size, Color color)
        {
            var image = Image(parent, name, PrototypeAssets.Circle, color);
            image.type = UnityEngine.UI.Image.Type.Simple;
            image.fillCenter = false;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(0f, 36f);
            var hole = Image(image.transform, "Hole", PrototypeAssets.Circle, new Color(0.03f, 0.018f, 0.015f, 1f));
            hole.rectTransform.anchorMin = hole.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            hole.rectTransform.sizeDelta = new Vector2(size - 18f, size - 18f);
            return rt;
        }

        static Image Image(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text Label(Transform parent, string value, int size, Vector2 position, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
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
            rt.sizeDelta = new Vector2(900f, 80f);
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
