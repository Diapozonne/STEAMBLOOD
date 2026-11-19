using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class AlmightVoice : MonoBehaviour
    {
        public static string Shown { get; private set; } = "";

        static AlmightVoice live;
        static float quietUntil;
        static int deaths;
        Text label;
        float life;

        static readonly string[] Early =
        {
            "Ты ещё дышишь. Это временно.",
            "Боль — хороший учитель. Ты её уже знаешь."
        };

        static readonly string[] Middle =
        {
            "Ты воюешь с идеей. Идеи не умирают.",
            "Семья сделала тебя громким. Я сделал тебя тихим."
        };

        static readonly string[] Late =
        {
            "Подойди. Посмотри, что я построил.",
            "Я не человек. Я то, чем человек должен был стать.",
            "Швы — это сомнение. У бога их нет."
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<AlmightVoice>() != null)
                return;
            var go = new GameObject("AlmightVoice");
            go.AddComponent<AlmightVoice>();
        }

        void Awake()
        {
            live = this;
            var canvas = StationWidgets.Canvas("AlmightSubtitles");
            canvas.GetComponent<Canvas>().sortingOrder = 18;
            label = Make(canvas.transform);
            label.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (live == this)
                live = null;
        }

        public static void Say(string line)
        {
            if (live == null || string.IsNullOrEmpty(line) || CutsceneManager.IsOpen)
                return;
            Shown = line.StartsWith("Алмайт") ? line : "Алмайт: " + line;
            live.label.text = Shown;
            live.label.gameObject.SetActive(true);
            live.life = 4.2f;
        }

        public static void HearDeath()
        {
            if (Time.time < quietUntil || CutsceneManager.IsOpen || PrologueScene.Running)
                return;
            deaths++;
            if (deaths % 4 != 0)
                return;
            quietUntil = Time.time + 16f;
            Say(Pick());
        }

        public static string Pick()
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            float z = player != null ? player.transform.position.z : 0f;
            var pool = z > 250f ? Late : z > 80f ? Middle : Early;
            return pool[deaths % pool.Length];
        }

        void Update()
        {
            if (life <= 0f)
                return;
            life -= Time.deltaTime;
            if (life <= 0f && label != null)
                label.gameObject.SetActive(false);
        }

        static Text Make(Transform parent)
        {
            var go = new GameObject("Subtitle", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.fontSize = 22;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.82f, 0.86f, 0.95f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 78f);
            rt.sizeDelta = new Vector2(1100f, 72f);
            return text;
        }
    }

    public class VoiceZone : MonoBehaviour
    {
        public string line;
        bool said;

        void OnTriggerEnter(Collider other)
        {
            if (said || other.GetComponentInParent<PlayerMotor>() == null)
                return;
            said = true;
            AlmightVoice.Say(line);
        }
    }
}
