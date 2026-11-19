using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Steamblood
{
    public class MainMenu : MonoBehaviour
    {
        struct Intro
        {
            public RectTransform rect;
            public CanvasGroup group;
            public float y;
            public float delay;
        }

        GameObject buttons;
        Transform canvas;
        Transform rig;
        Transform gearA;
        Transform gearB;
        Transform gearC;
        RectTransform scan;
        RectTransform meter;
        RectTransform orbit;
        Text pressure;
        Intro[] intros;
        float spin;
        Camera cam;

        void Awake()
        {
            if (!Application.isPlaying)
                return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var system = new GameObject("EventSystem");
                system.AddComponent<EventSystem>();
                system.AddComponent<InputSystemUIInputModule>();
            }
            cam = Camera.main;
            if (cam != null)
            {
                if (cam.GetComponent<UniversalAdditionalCameraData>() == null)
                    cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.045f, 0.02f, 0.018f);
                cam.fieldOfView = 58f;
                cam.nearClipPlane = 0.05f;
                cam.transform.position = new Vector3(0f, 1.65f, -7.4f);
                cam.transform.rotation = Quaternion.Euler(6f, 0f, 0f);
            }
            BuildSet();
            BuildCanvas();
        }

        void Start()
        {
            var audio = AudioManager.Instance;
            if (audio != null)
                audio.PlayMusic(audio.Menu);
        }

        void Update()
        {
            spin += Time.unscaledDeltaTime;
            if (gearA != null)
                gearA.localRotation = Quaternion.Euler(90f, spin * 28f, 0f);
            if (gearB != null)
                gearB.localRotation = Quaternion.Euler(90f, -spin * 46f, 0f);
            if (gearC != null)
                gearC.localRotation = Quaternion.Euler(90f, spin * 18f, 8f);
            if (rig != null)
                rig.localRotation = Quaternion.Euler(0f, Mathf.Sin(spin * 0.35f) * 8f, 0f);
            if (cam != null)
            {
                cam.transform.position = new Vector3(Mathf.Sin(spin * 0.22f) * 0.35f, 1.65f + Mathf.Sin(spin * 0.5f) * 0.06f, -7.4f);
                cam.transform.rotation = Quaternion.Euler(6f + Mathf.Sin(spin * 0.4f) * 1.2f, Mathf.Sin(spin * 0.22f) * 2.4f, 0f);
            }
            if (scan != null)
            {
                float y = Mathf.Repeat(spin * 0.18f, 1f);
                scan.anchorMin = new Vector2(0f, 1f - y);
                scan.anchorMax = new Vector2(1f, 1f - y);
            }
            if (meter != null)
            {
                float w = 80f + Mathf.PingPong(spin * 90f, 340f);
                meter.sizeDelta = new Vector2(w, 3f);
            }
            if (orbit != null)
                orbit.localRotation = Quaternion.Euler(0f, 0f, -spin * 24f);
            if (pressure != null)
            {
                int kpa = 180 + Mathf.FloorToInt(Mathf.PingPong(spin * 12f, 40f));
                pressure.text = kpa + "  кПа";
            }
            if (intros != null)
            {
                for (int i = 0; i < intros.Length; i++)
                {
                    float u = Mathf.Clamp01((spin - intros[i].delay) / 0.45f);
                    float e = 1f - Mathf.Pow(1f - u, 3f);
                    intros[i].group.alpha = e;
                    intros[i].rect.anchoredPosition = new Vector2(0f, intros[i].y - (1f - e) * 28f);
                }
            }
            if (buttons != null && !SettingsUI.IsOpen && !buttons.activeSelf)
                buttons.SetActive(true);
        }

        void BuildSet()
        {
            var root = new GameObject("MenuSet");
            rig = new GameObject("MenuRig").transform;
            rig.SetParent(root.transform, false);
            rig.position = new Vector3(0f, 0f, 0.6f);

            var floor = Primitive(rig, PrimitiveType.Cube, new Vector3(0f, -0.2f, 0f), new Vector3(16f, 0.25f, 12f), new Color(0.08f, 0.045f, 0.035f));
            floor.transform.localRotation = Quaternion.identity;
            gearA = Gear(rig, 4.6f, new Vector3(0f, 0.55f, 0.2f), new Color(0.72f, 0.46f, 0.16f));
            gearB = Gear(rig, 2.7f, new Vector3(2.15f, 0.7f, -0.4f), new Color(0.16f, 0.62f, 0.68f));
            gearC = Gear(rig, 1.7f, new Vector3(-2.3f, 0.85f, 0.3f), new Color(0.85f, 0.55f, 0.18f));
            Primitive(rig, PrimitiveType.Cube, new Vector3(-3.4f, 1.6f, 1.2f), new Vector3(0.12f, 3.2f, 0.12f), new Color(0.2f, 0.85f, 0.92f));
            Primitive(rig, PrimitiveType.Cube, new Vector3(3.5f, 1.4f, 0.4f), new Vector3(0.08f, 2.6f, 0.08f), new Color(1f, 0.55f, 0.18f));
            var boiler = Primitive(rig, PrimitiveType.Sphere, new Vector3(0f, 1.15f, 0.2f), Vector3.one * 0.85f, new Color(0.55f, 0.32f, 0.14f));
            boiler.name = "MenuBoiler";

            var embers = new GameObject("MenuEmbers");
            embers.transform.SetParent(root.transform, false);
            embers.transform.position = new Vector3(0f, 0.3f, 0.4f);
            var particles = embers.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.startLifetime = 5f;
            main.startSpeed = 0.45f;
            main.startSize = 0.07f;
            main.startColor = new Color(1f, 0.55f, 0.18f, 0.85f);
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 16f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.2f;
            var renderer = embers.GetComponent<ParticleSystemRenderer>();
            renderer.material = PrototypeAssets.Particles(new Color(1f, 0.6f, 0.2f, 0.9f));

            Lamp(root.transform, new Vector3(0f, 3.2f, -1f), new Color(1f, 0.62f, 0.28f), 8f, 16f);
            Lamp(root.transform, new Vector3(2.4f, 1.8f, 1.5f), new Color(0.25f, 0.85f, 1f), 4f, 10f);
        }

        static Transform Gear(Transform parent, float radius, Vector3 position, Color color)
        {
            var gear = new GameObject("Gear");
            gear.transform.SetParent(parent, false);
            gear.transform.localPosition = position;
            Primitive(gear.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius, 0.045f, radius), color);
            int teeth = radius > 3f ? 10 : 7;
            for (int i = 0; i < teeth; i++)
            {
                float a = i / (float)teeth * Mathf.PI * 2f;
                var tooth = Primitive(gear.transform, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * radius * 0.48f, 0f, Mathf.Sin(a) * radius * 0.48f), new Vector3(0.16f, 0.07f, 0.32f), color);
                tooth.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            Primitive(gear.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius * 0.22f, 0.08f, radius * 0.22f), new Color(0.12f, 0.07f, 0.05f));
            return gear.transform;
        }

        static GameObject Primitive(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = PrototypeAssets.Unlit(color);
            return go;
        }

        static void Lamp(Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject("Lamp");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
        }

        void BuildCanvas()
        {
            var root = StationWidgets.Canvas("MainMenuUI");
            root.GetComponent<Canvas>().sortingOrder = 20;
            canvas = root.transform;
            Edge(canvas, "ShadeTop", new Vector2(0.5f, 1f), new Vector2(2400f, 260f), new Vector2(0f, -20f), new Color(0.02f, 0.01f, 0.012f, 0.72f));
            Edge(canvas, "ShadeBottom", new Vector2(0.5f, 0f), new Vector2(2400f, 320f), new Vector2(0f, 20f), new Color(0.02f, 0.01f, 0.012f, 0.82f));
            scan = Edge(canvas, "Scan", new Vector2(0f, 0.7f), new Vector2(0f, 2f), Vector2.zero, new Color(0.45f, 0.95f, 1f, 0.14f));
            scan.anchorMin = new Vector2(0f, 0.7f);
            scan.anchorMax = new Vector2(1f, 0.7f);
            scan.pivot = new Vector2(0.5f, 0.5f);
            scan.sizeDelta = new Vector2(0f, 2f);

            Frame();
            orbit = Orbit();

            var logo = Caption(canvas, "STEAMBLOOD", 86, new Vector2(0f, 268f), new Color(1f, 0.8f, 0.42f));
            logo.fontStyle = FontStyle.Bold;
            var ghost = Caption(canvas, "STEAMBLOOD", 86, new Vector2(5f, 262f), new Color(0.25f, 0.9f, 0.95f, 0.28f));
            ghost.fontStyle = FontStyle.Bold;
            ghost.transform.SetSiblingIndex(logo.transform.GetSiblingIndex());
            Caption(canvas, "ЛАТУНЬ     ·     НЕОН     ·     КРОВЬ", 18, new Vector2(0f, 208f), new Color(0.78f, 0.9f, 0.92f, 0.92f));
            meter = Edge(canvas, "Meter", new Vector2(0.5f, 0.5f), new Vector2(40f, 3f), new Vector2(0f, 178f), new Color(0.95f, 0.62f, 0.2f, 0.95f));
            pressure = Caption(canvas, "180  кПа", 14, new Vector2(250f, 178f), new Color(0.55f, 0.85f, 0.9f, 0.8f));
            pressure.alignment = TextAnchor.MiddleLeft;
            pressure.rectTransform.sizeDelta = new Vector2(180f, 28f);

            var plate = Edge(canvas, "Plate", new Vector2(0.5f, 0.5f), new Vector2(520f, 430f), new Vector2(0f, -70f), new Color(0.06f, 0.04f, 0.035f, 0.78f));
            Edge(plate, "PlateLine", new Vector2(0.5f, 1f), new Vector2(460f, 3f), new Vector2(0f, -16f), new Color(0.9f, 0.62f, 0.24f, 0.95f));
            Edge(plate, "PlateLineBottom", new Vector2(0.5f, 0f), new Vector2(460f, 3f), new Vector2(0f, 16f), new Color(0.25f, 0.8f, 0.86f, 0.8f));
            Caption(plate, "ГЛАВНЫЙ ЗАТВОР", 13, new Vector2(0f, 176f), new Color(0.7f, 0.78f, 0.8f, 0.7f));

            buttons = new GameObject("Buttons", typeof(RectTransform));
            buttons.transform.SetParent(plate, false);
            var rt = buttons.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -24f);
            rt.sizeDelta = new Vector2(440f, 320f);

            var made = new Intro[4];
            made[0] = Button("01", "Новая игра", 108f, NewGame, true, 0.15f);
            made[1] = Button("02", "Продолжить", 36f, Continue, Checkpoint.Has, 0.28f);
            made[2] = Button("03", "Настройки", -36f, OpenSettings, true, 0.41f);
            made[3] = Button("04", "Выход", -108f, Quit, true, 0.54f);
            intros = made;

            Caption(canvas, "ЦЕХ  01", 14, new Vector2(-820f, -470f), new Color(0.75f, 0.62f, 0.4f, 0.7f));
            Caption(canvas, "STEAMBLOOD", 14, new Vector2(760f, -470f), new Color(0.45f, 0.75f, 0.8f, 0.65f));
        }

        void Frame()
        {
            var brass = new Color(0.86f, 0.58f, 0.22f, 0.85f);
            var neon = new Color(0.3f, 0.9f, 0.95f, 0.7f);
            Corner(new Vector2(0f, 1f), new Vector2(36f, -36f), brass, 1f, -1f);
            Corner(new Vector2(1f, 1f), new Vector2(-36f, -36f), neon, -1f, -1f);
            Corner(new Vector2(0f, 0f), new Vector2(36f, 36f), neon, 1f, 1f);
            Corner(new Vector2(1f, 0f), new Vector2(-36f, 36f), brass, -1f, 1f);
        }

        void Corner(Vector2 anchor, Vector2 position, Color color, float xSign, float ySign)
        {
            var h = Edge(canvas, "CornerH", anchor, new Vector2(84f, 3f), position + new Vector2(42f * xSign, 0f), color);
            h.pivot = new Vector2(xSign > 0f ? 0f : 1f, 0.5f);
            var v = Edge(canvas, "CornerV", anchor, new Vector2(3f, 64f), position + new Vector2(0f, -32f * ySign), color);
            v.pivot = new Vector2(0.5f, ySign > 0f ? 0f : 1f);
        }

        RectTransform Orbit()
        {
            var go = new GameObject("Orbit", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-150f, -20f);
            rt.sizeDelta = new Vector2(220f, 220f);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                var dot = new GameObject("Tick", typeof(RectTransform));
                dot.transform.SetParent(go.transform, false);
                var image = dot.AddComponent<Image>();
                image.sprite = i % 2 == 0 ? PrototypeAssets.Diamond : PrototypeAssets.White;
                image.color = i % 2 == 0 ? new Color(1f, 0.72f, 0.28f, 0.9f) : new Color(0.3f, 0.9f, 0.95f, 0.75f);
                image.raycastTarget = false;
                var drt = dot.GetComponent<RectTransform>();
                drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 0.5f);
                drt.sizeDelta = i % 2 == 0 ? new Vector2(16f, 16f) : new Vector2(8f, 28f);
                drt.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 92f;
                drt.localRotation = Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg);
            }
            var hub = new GameObject("Hub", typeof(RectTransform));
            hub.transform.SetParent(go.transform, false);
            var hubImage = hub.AddComponent<Image>();
            hubImage.sprite = PrototypeAssets.Circle;
            hubImage.color = new Color(0.9f, 0.55f, 0.18f, 0.95f);
            hubImage.raycastTarget = false;
            var hrt = hub.GetComponent<RectTransform>();
            hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = new Vector2(18f, 18f);
            return rt;
        }

        static RectTransform Edge(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 position, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = color;
            image.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        Intro Button(string index, string caption, float y, UnityEngine.Events.UnityAction action, bool enabled, float delay)
        {
            var go = new GameObject(caption, typeof(RectTransform));
            go.transform.SetParent(buttons.transform, false);
            var group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = enabled;
            group.blocksRaycasts = enabled;
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = enabled ? new Color(0.11f, 0.08f, 0.07f, 0.96f) : new Color(0.07f, 0.06f, 0.06f, 0.55f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = enabled;
            if (enabled)
                button.onClick.AddListener(action);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y - 28f);
            rt.sizeDelta = new Vector2(400f, 58f);
            var accent = new GameObject("Accent", typeof(RectTransform));
            accent.transform.SetParent(go.transform, false);
            var accentImage = accent.AddComponent<Image>();
            accentImage.sprite = PrototypeAssets.White;
            accentImage.color = enabled ? new Color(0.95f, 0.62f, 0.2f, 1f) : new Color(0.3f, 0.26f, 0.22f, 0.4f);
            accentImage.raycastTarget = false;
            var accentRt = accent.GetComponent<RectTransform>();
            accentRt.anchorMin = accentRt.anchorMax = new Vector2(0f, 0.5f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.anchoredPosition = new Vector2(0f, 0f);
            accentRt.sizeDelta = new Vector2(6f, 58f);
            var num = Caption(go.transform, index, 16, new Vector2(-150f, 0f), enabled ? new Color(0.35f, 0.85f, 0.9f) : new Color(0.4f, 0.36f, 0.34f));
            num.rectTransform.sizeDelta = new Vector2(48f, 40f);
            var text = Caption(go.transform, caption, 26, new Vector2(12f, 0f), enabled ? new Color(1f, 0.9f, 0.72f) : new Color(0.55f, 0.5f, 0.48f));
            text.rectTransform.sizeDelta = rt.sizeDelta;
            if (enabled)
                go.AddComponent<MenuGlow>().Bind(image);
            return new Intro { rect = rt, group = group, y = y, delay = delay };
        }

        void NewGame()
        {
            Checkpoint.Clear();
            PlayerPrefs.DeleteKey(PrologueScene.Pref);
            PlayerPrefs.DeleteKey(TutorialManager.Pref);
            PlayerPrefs.DeleteKey(ActTransition.Pref);
            PlayerPrefs.DeleteKey(ImplantSelector.PrefKey);
            PlayerPrefs.DeleteKey(Pistol.ChapterKey);
            PlayerPrefs.Save();
            Checkpoint.PendingContinue = false;
            Go("Prototype");
        }

        void Continue()
        {
            if (!Checkpoint.Has)
                return;
            Checkpoint.PendingContinue = true;
            Go("Prototype");
        }

        static void Go(string sceneName)
        {
            if (LoadCurtain.Instance != null)
                LoadCurtain.Instance.Release();
            LoadingScreen.Load(sceneName);
        }

        void OpenSettings()
        {
            if (SettingsUI.IsOpen || canvas == null)
                return;
            buttons.SetActive(false);
            SettingsUI.Open(canvas);
        }

        void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        static Text Caption(Transform parent, string caption, int size, Vector2 position, Color color)
        {
            var go = new GameObject("Caption", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = caption;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(1000f, 110f);
            return text;
        }
    }
}
