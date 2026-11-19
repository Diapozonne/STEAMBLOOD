using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class SecondTableScene : MonoBehaviour
    {
        static SecondTableScene live;

        static readonly string[] Lines =
        {
            "Мосол: Ну вот мы снова здесь. Дежавю, да? Помнишь, я тебя тогда спросил: «какую игрушку хочешь?» Ты выбрал. И знаешь что? Ты не прогадал. Твоя рука срослась с тобой. Она стала тобой. Мы можем её починить. Старое верное железо — оно тебя знает, оно тебя помнит.",
            "Мосол: А можем поставить новое. Вон лежит — свёрнутое, тёплое ещё. Как тогда. Только вот что, Хамер… Новое не приживётся так же. Природа не прощает. Тело не узнает чужое. И ты уже не тот, что был. Ты сам это знаешь.",
            "Мосол: Ну что, какую игрушку хочешь?"
        };

        Text body;
        Text caption;
        Button next;
        Button repair;
        Button replace;
        Image plate;
        GameObject sheet;
        int index;

        public static bool IsOpen => live != null;
        public static string ShownLine => CutsceneManager.IsOpen ? CutsceneManager.CurrentText : live != null && live.body != null ? live.body.text : "";
        public static string ShownTitle => EndingManager.Chosen ? EndingManager.Title : "";

        public static void Begin()
        {
            if (live != null)
                return;
            var canvas = StationWidgets.Canvas("SecondTable");
            canvas.GetComponent<Canvas>().sortingOrder = 46;
            live = canvas.AddComponent<SecondTableScene>();
            live.Build();
            live.Lock();
            live.Diorama();
            if (live.sheet != null)
                live.sheet.SetActive(false);
            CutsceneManager.Play(LinesOf(), live.ShowChoices, "СНОВА СТОЛ", new Color(0.42f, 0.2f, 0.14f), false);
        }

        static CutsceneLine[] LinesOf()
        {
            var lines = new CutsceneLine[Lines.Length];
            for (int i = 0; i < Lines.Length; i++)
            {
                string raw = Lines[i];
                int split = raw.IndexOf(':');
                lines[i] = new CutsceneLine
                {
                    speaker = split > 0 ? raw.Substring(0, split).Trim() : "Мосол",
                    text = split > 0 ? raw.Substring(split + 1).Trim() : raw
                };
            }
            return lines;
        }

        void Lock()
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            if (player == null)
                return;
            player.SetLocked(true);
            player.Halt();
            player.GetComponent<PlayerResources>()?.SetMenuLock(true);
            PlayerInputHandler.MenuOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Build()
        {
            var panel = new GameObject("Panel", typeof(RectTransform));
            sheet = panel;
            panel.transform.SetParent(transform, false);
            var image = panel.AddComponent<Image>();
            image.color = new Color(0.05f, 0.04f, 0.04f, 0.94f);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(980f, 620f);

            plate = NewImage(panel.transform, "Still", new Color(0.45f, 0.22f, 0.16f), new Vector2(0f, 150f), new Vector2(860f, 180f));
            caption = Label(panel.transform, "", 28, new Color(1f, 0.84f, 0.55f), new Vector2(0f, 150f));
            body = Label(panel.transform, "", 22, new Color(0.95f, 0.9f, 0.82f), new Vector2(0f, -20f));
            body.rectTransform.sizeDelta = new Vector2(900f, 220f);
            next = MakeButton(panel.transform, "Next", "Дальше", new Vector2(0f, -220f), new Color(0.45f, 0.28f, 0.14f));
            next.onClick.AddListener(Advance);
            repair = MakeButton(panel.transform, "Repair", "Почини. Это мои руки.", new Vector2(0f, -180f), new Color(0.35f, 0.42f, 0.22f));
            replace = MakeButton(panel.transform, "Replace", "Ставь новые.", new Vector2(0f, -250f), new Color(0.4f, 0.16f, 0.14f));
            repair.onClick.AddListener(() => Choose(true));
            replace.onClick.AddListener(() => Choose(false));
            repair.gameObject.SetActive(false);
            replace.gameObject.SetActive(false);
        }

        void Advance()
        {
            if (EndingManager.Chosen)
                return;
            if (index >= Lines.Length - 1)
            {
                ShowChoices();
                return;
            }
            Show(index + 1);
        }

        void Show(int line)
        {
            index = line;
            if (body != null)
                body.text = Lines[line];
            if (caption != null)
                caption.text = "СНОВА СТОЛ";
            if (plate != null)
                plate.color = new Color(0.42f, 0.2f, 0.14f, 1f);
        }

        void ShowChoices()
        {
            if (sheet != null)
                sheet.SetActive(true);
            if (caption != null)
                caption.text = "СНОВА СТОЛ";
            if (body != null)
                body.text = "Мосол ждёт ответа.";
            if (next != null)
                next.gameObject.SetActive(false);
            if (repair != null)
                repair.gameObject.SetActive(true);
            if (replace != null)
                replace.gameObject.SetActive(true);
        }

        void Choose(bool repairHands)
        {
            EndingManager.Play(repairHands);
            if (repair != null)
                repair.gameObject.SetActive(false);
            if (replace != null)
                replace.gameObject.SetActive(false);
            if (next != null)
                next.gameObject.SetActive(false);
            Color still = repairHands ? new Color(0.55f, 0.38f, 0.16f, 1f) : new Color(0.15f, 0.15f, 0.16f, 1f);
            if (plate != null)
                plate.color = still;
            CutsceneManager.Play(CutsceneManager.Line(EndingManager.Title, EndingManager.Line), null, EndingManager.Title, still, false);
        }

        void Diorama()
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            var cam = player != null ? player.GetComponentInChildren<Camera>() : null;
            if (cam == null)
                return;
            var root = new GameObject("OperatingTable");
            root.transform.position = cam.transform.position + cam.transform.forward * 2.2f - Vector3.up * 0.2f;
            root.transform.rotation = Quaternion.LookRotation(cam.transform.forward, Vector3.up);
            Prop(root.transform, PrimitiveType.Cube, "Table", new Vector3(0f, -0.55f, 0.35f), new Vector3(1.6f, 0.18f, 0.7f), new Color(0.35f, 0.22f, 0.14f));
            Prop(root.transform, PrimitiveType.Capsule, "Hamer", new Vector3(0f, -0.22f, 0.35f), new Vector3(0.35f, 0.22f, 0.35f), new Color(0.55f, 0.4f, 0.32f));
            Prop(root.transform, PrimitiveType.Capsule, "Mossol", new Vector3(0.7f, 0.15f, 0.15f), new Vector3(0.28f, 0.45f, 0.28f), new Color(0.42f, 0.38f, 0.32f));
            Prop(root.transform, PrimitiveType.Cube, "Tray", new Vector3(-0.55f, -0.28f, 0.55f), new Vector3(0.55f, 0.05f, 0.28f), new Color(0.6f, 0.58f, 0.52f));
            Prop(root.transform, PrimitiveType.Cube, "ImplantA", new Vector3(-0.7f, -0.18f, 0.55f), new Vector3(0.12f, 0.1f, 0.12f), new Color(0.9f, 0.5f, 0.18f));
            Prop(root.transform, PrimitiveType.Cube, "ImplantB", new Vector3(-0.55f, -0.18f, 0.55f), new Vector3(0.12f, 0.1f, 0.12f), new Color(0.95f, 0.72f, 0.28f));
            Prop(root.transform, PrimitiveType.Cube, "ImplantC", new Vector3(-0.4f, -0.18f, 0.55f), new Vector3(0.12f, 0.1f, 0.12f), new Color(0.35f, 0.95f, 1f));
        }

        static void Prop(Transform parent, PrimitiveType type, string objectName, Vector3 local, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = objectName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(color);
        }

        static Image NewImage(Transform parent, string objectName, Color color, Vector2 position, Vector2 size)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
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

        static Text Label(Transform parent, string value, int size, Color color, Vector2 position)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(900f, 80f);
            rt.anchoredPosition = position;
            return text;
        }

        static Button MakeButton(Transform parent, string objectName, string caption, Vector2 position, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(640f, 52f);
            rt.anchoredPosition = position;
            var text = Label(go.transform, caption, 22, new Color(1f, 0.95f, 0.88f), Vector2.zero);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            return button;
        }
    }
}
