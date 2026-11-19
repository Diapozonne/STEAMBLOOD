using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Steamblood
{
    public struct CutsceneLine
    {
        public string speaker;
        public string text;
        public float duration;
    }

    public class CutsceneManager : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static string CurrentText { get; private set; } = "";
        public static string CurrentSpeaker { get; private set; } = "";

        static CutsceneManager live;
        CutsceneLine[] lines;
        int index = -1;
        float timer;
        Action onDone;
        bool release;
        Text speakerLabel;
        Text bodyLabel;
        Image still;

        public static CutsceneLine[] Line(string speaker, string text)
        {
            return new[]
            {
                new CutsceneLine { speaker = speaker, text = text, duration = 0f }
            };
        }

        public static void Play(CutsceneLine[] script, Action onDone, string title, Color plate, bool releasePlayer)
        {
            if (script == null || script.Length == 0)
            {
                onDone?.Invoke();
                return;
            }
            Ensure();
            live.still.color = plate;
            live.lines = script;
            live.index = -1;
            live.onDone = onDone;
            live.release = releasePlayer;
            live.timer = 0f;
            if (!string.IsNullOrEmpty(title) && live.speakerLabel != null)
                live.speakerLabel.text = title;
            live.gameObject.SetActive(true);
            IsOpen = true;
            live.Lock();
            live.Show(0);
        }

        public static void Skip()
        {
            if (live != null && IsOpen)
                live.Finish();
        }

        static void Ensure()
        {
            if (live != null)
                return;
            var canvas = StationWidgets.Canvas("Cutscene");
            canvas.GetComponent<Canvas>().sortingOrder = 50;
            live = canvas.AddComponent<CutsceneManager>();
            live.Build();
        }

        void Build()
        {
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            var image = panel.AddComponent<Image>();
            image.color = new Color(0.04f, 0.03f, 0.03f, 0.94f);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(980f, 560f);
            still = NewImage(panel.transform, new Color(0.2f, 0.16f, 0.14f), new Vector2(0f, 120f), new Vector2(860f, 200f));
            speakerLabel = Label(panel.transform, "", 28, new Color(1f, 0.84f, 0.55f), new Vector2(0f, 120f), new Vector2(800f, 48f));
            bodyLabel = Label(panel.transform, "", 22, new Color(0.95f, 0.9f, 0.82f), new Vector2(0f, -40f), new Vector2(860f, 180f));
            bodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyLabel.verticalOverflow = VerticalWrapMode.Overflow;
            var next = Button(panel.transform, "Дальше", new Vector2(-160f, -220f), new Color(0.45f, 0.28f, 0.14f));
            next.onClick.AddListener(() => Show(index + 1));
            var skip = Button(panel.transform, "Пропустить", new Vector2(160f, -220f), new Color(0.28f, 0.16f, 0.12f));
            skip.onClick.AddListener(Finish);
        }

        void Update()
        {
            if (!IsOpen)
                return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Finish();
                return;
            }
            if (timer <= 0f)
                return;
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f)
                Show(index + 1);
        }

        void Lock()
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            if (player != null)
            {
                player.SetLocked(true);
                player.Halt();
            }
            PlayerInputHandler.MenuOpen = true;
            PlayerInputHandler.StoryLock = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Show(int line)
        {
            if (lines == null || line >= lines.Length)
            {
                Finish();
                return;
            }
            index = line;
            var entry = lines[line];
            CurrentSpeaker = entry.speaker ?? "";
            CurrentText = entry.text ?? "";
            if (speakerLabel != null)
                speakerLabel.text = CurrentSpeaker;
            if (bodyLabel != null)
                bodyLabel.text = CurrentText;
            timer = entry.duration > 0.05f ? entry.duration : 0f;
        }

        void Finish()
        {
            if (!IsOpen)
                return;
            IsOpen = false;
            CurrentText = "";
            timer = 0f;
            gameObject.SetActive(false);
            var done = onDone;
            onDone = null;
            if (release)
            {
                var player = FindAnyObjectByType<PlayerMotor>();
                player?.SetLocked(false);
                PlayerInputHandler.MenuOpen = false;
                PlayerInputHandler.StoryLock = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            done?.Invoke();
        }

        static Image NewImage(Transform parent, Color color, Vector2 position, Vector2 size)
        {
            var go = new GameObject("Still", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = color;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return image;
        }

        static Text Label(Transform parent, string value, int size, Color color, Vector2 position, Vector2 box)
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
            rt.sizeDelta = box;
            rt.anchoredPosition = position;
            return text;
        }

        static Button Button(Transform parent, string caption, Vector2 position, Color color)
        {
            var go = new GameObject(caption, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(280f, 52f);
            rt.anchoredPosition = position;
            var text = Label(go.transform, caption, 20, new Color(1f, 0.95f, 0.88f), Vector2.zero, new Vector2(260f, 48f));
            text.raycastTarget = false;
            return button;
        }
    }
}
