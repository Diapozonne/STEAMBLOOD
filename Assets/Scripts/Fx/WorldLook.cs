using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Steamblood
{
    public class WorldLook : MonoBehaviour
    {
        public static WorldLook Instance { get; private set; }

        Volume volume;
        Volume react;
        Bloom bloom;
        Vignette vignette;
        ColorAdjustments color;
        FilmGrain grain;
        MotionBlur motion;
        ChromaticAberration chromatic;
        float hurt;
        float dashBlend;
        float chroma;

        public float Hurt => hurt;
        public float BloomIntensity => bloom != null ? bloom.intensity.value : 0f;
        public float VignetteIntensity => vignette != null ? vignette.intensity.value : 0f;
        public float GrainIntensity => grain != null ? grain.intensity.value : 0f;
        public float Motion => motion != null ? motion.intensity.value : 0f;
        public float Chroma => chromatic != null ? chromatic.intensity.value : 0f;
        public bool PostOn { get; private set; }
        public bool BloomOn { get; private set; } = true;
        public bool VignetteOn { get; private set; } = true;
        public bool MotionOn { get; private set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SpawnFor(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SpawnFor(scene);
        }

        static bool Dresses(string scene)
        {
            return scene == "Prototype"
                || scene == "Level_1_Factory"
                || scene == "Level_2_Slums"
                || scene == "Level_3_Fortress";
        }

        static void SpawnFor(Scene scene)
        {
            if (!scene.IsValid() || !Dresses(scene.name))
                return;
            if (FindAnyObjectByType<WorldLook>() != null)
                return;
            var go = new GameObject("WorldLook");
            go.AddComponent<WorldLook>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            var cam = FindAnyObjectByType<PlayerCamera>()?.GetComponent<Camera>();
            if (cam == null)
                cam = Camera.main;
            if (cam == null)
                return;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            PostOn = data.renderPostProcessing;

            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 15;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;

            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.5f);
            bloom.scatter.Override(0.62f);
            bloom.tint.Override(new Color(1f, 0.94f, 0.82f));

            vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.05f, 0.03f, 0.02f));
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.4f);

            color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.05f);
            color.contrast.Override(5f);
            color.saturation.Override(10f);
            color.colorFilter.Override(Warm);

            grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium1);
            grain.intensity.Override(0.15f);
            grain.response.Override(0.5f);

            var reactGo = new GameObject("ReactLook");
            reactGo.transform.SetParent(transform, false);
            react = reactGo.AddComponent<Volume>();
            react.isGlobal = true;
            react.priority = 40;
            var reactProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            react.profile = reactProfile;
            motion = reactProfile.Add<MotionBlur>(true);
            motion.quality.Override(MotionBlurQuality.Low);
            motion.intensity.Override(0.2f);
            chromatic = reactProfile.Add<ChromaticAberration>(true);
            chromatic.intensity.Override(0.1f);
            EnsureDistrictLights();
        }

        void Start()
        {
            if (gameObject.scene.name == "Prototype")
                RoutePlay.Ensure();
            StartCoroutine(DressAfterLayouts());
        }

        System.Collections.IEnumerator DressAfterLayouts()
        {
            yield return null;
            PaletteLibrary.DressRoots();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void ApplyGrade(float brightness, bool bloomOn, bool vignetteOn, bool motionOn)
        {
            BloomOn = bloomOn;
            VignetteOn = vignetteOn;
            MotionOn = motionOn;
            if (bloom != null)
                bloom.active = bloomOn;
            if (vignette != null)
                vignette.active = vignetteOn;
            if (motion != null)
                motion.active = motionOn;
            if (color != null)
                color.postExposure.Override(0.05f + (brightness - 1f) * 0.8f);
        }

        public void HurtFlash()
        {
            hurt = 0.45f;
        }

        void Update()
        {
            var motor = FindAnyObjectByType<PlayerMotor>();
            var resources = motor != null ? motor.GetComponent<PlayerResources>() : null;
            float dt = Time.unscaledDeltaTime;
            hurt = Mathf.Max(0f, hurt - dt);
            bool dashing = motor != null && motor.IsDashing;
            bool rage = RageSystem.Instance != null && RageSystem.Instance.Blend > 0.2f;
            bool rewind = FlashbackManager.Instance != null && FlashbackManager.Instance.Rewinding;
            dashBlend = Mathf.MoveTowards(dashBlend, dashing || rewind ? 1f : 0f, dt * 6f);
            float chromaTarget = 0.1f;
            if (hurt > 0f)
                chromaTarget = 0.55f;
            else if (rewind)
                chromaTarget = 0.7f;
            else if (rage)
                chromaTarget = 0.28f;
            chroma = Mathf.MoveTowards(chroma, chromaTarget, dt * 3f);
            float motionBase = 0.2f;
            float motionPeak = rewind ? 0.85f : 0.55f;
            if (motion != null)
                motion.intensity.Override(MotionOn ? Mathf.Lerp(motionBase, motionPeak, dashBlend) : 0f);
            if (chromatic != null)
                chromatic.intensity.Override(chroma);
            if (react != null)
                react.weight = 1f;

            if (VignetteOn && vignette != null && resources != null && resources.MaxHealth > 1f)
            {
                float hp = resources.Health / resources.MaxHealth;
                bool low = hp > 0f && hp < 0.25f;
                Color tint = rage ? new Color(0.85f, 0.7f, 0.15f) : low ? new Color(0.55f, 0.02f, 0.03f) : new Color(0.05f, 0.03f, 0.02f);
                float pulse = low || rage ? 0.42f + Mathf.PingPong(Time.unscaledTime * 2.2f, 0.12f) : 0.3f;
                vignette.color.Override(Color.Lerp(vignette.color.value, tint, 1f - Mathf.Exp(-8f * dt)));
                vignette.intensity.Override(Mathf.Lerp(vignette.intensity.value, pulse, 1f - Mathf.Exp(-8f * dt)));
            }

            if (color != null && motor != null && !(FlashbackManager.InMemory))
            {
                float z = motor.transform.position.z;
                string sceneName = gameObject.scene.name;
                Color grade = sceneName == "Level_1_Factory" ? Warm
                    : sceneName == "Level_2_Slums" ? Cold
                    : sceneName == "Level_3_Fortress" ? (z > 210f ? Cold : Warm)
                    : z < 88f ? Warm : z < 250f ? Cold : z < 340f ? Warm : Mixed;
                color.colorFilter.Override(Color.Lerp(color.colorFilter.value, grade, 1f - Mathf.Exp(-2f * dt)));
                ApplyDistrict(z, dt);
            }
        }

        Light sun;

        void ApplyDistrict(float z, float dt)
        {
            string scene = gameObject.scene.name;
            bool cyber = CyberDistrict(scene, z);
            bool fortress = (scene == "Level_3_Fortress" || scene == "Prototype") && z >= 250f;
            Color fog = fortress
                ? new Color(0.07f, 0.05f, 0.06f)
                : cyber ? new Color(0.04f, 0.07f, 0.11f) : new Color(0.11f, 0.06f, 0.03f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, fog, 1f - Mathf.Exp(-2f * dt));
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, cyber ? 0.012f : 0.008f, 1f - Mathf.Exp(-2f * dt));
            RenderSettings.ambientMode = AmbientMode.Flat;
            Color ambient = cyber ? new Color(0.045f, 0.06f, 0.09f) : new Color(0.08f, 0.045f, 0.028f);
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, ambient, 1f - Mathf.Exp(-2f * dt));

            if (sun == null)
            {
                var lights = FindObjectsByType<Light>();
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].type == LightType.Directional)
                    {
                        sun = lights[i];
                        break;
                    }
                }
            }
            if (sun == null)
                return;
            sun.useColorTemperature = true;
            float kelvin = cyber ? 5600f : 3200f;
            sun.colorTemperature = Mathf.Lerp(sun.colorTemperature, kelvin, 1f - Mathf.Exp(-2f * dt));
            sun.color = Color.white;
        }

        static bool CyberDistrict(string scene, float z)
        {
            if (scene == "Level_2_Slums")
                return true;
            if (scene == "Level_1_Factory")
                return false;
            if (scene == "Level_3_Fortress")
                return z > 210f;
            return z >= 88f && z < 250f;
        }

        static void EnsureDistrictLights()
        {
            if (GameObject.Find("DistrictLights") != null)
                return;
            var root = new GameObject("DistrictLights").transform;
            string scene = root.gameObject.scene.name;
            Color warm = new Color(1f, 0.58f, 0.24f);
            Color cold = new Color(0.28f, 0.82f, 1f);
            Color accent = new Color(1f, 0.22f, 0.62f);
            if (scene == "Level_2_Slums")
            {
                Row(root, 8f, 220f, 28f, cold, 2.4f);
                Lamp(root, new Vector3(2f, 3.1f, 48f), accent, 2.1f, 10f);
                Lamp(root, new Vector3(-2f, 3.1f, 132f), accent, 2.1f, 10f);
            }
            else if (scene == "Level_3_Fortress")
            {
                Row(root, 8f, 200f, 32f, warm, 2.6f);
                Row(root, 216f, 320f, 28f, cold, 2.3f);
            }
            else if (scene == "Level_1_Factory")
            {
                Row(root, 8f, 230f, 32f, warm, 2.8f);
            }
            else
            {
                Lamp(root, new Vector3(0f, 3.4f, 8f), warm, 3.2f, 12f);
                Lamp(root, new Vector3(-2f, 3.2f, 40f), new Color(1f, 0.55f, 0.22f), 2.6f, 10f);
                Lamp(root, new Vector3(0f, 4f, 74f), new Color(1f, 0.7f, 0.35f), 3.4f, 14f);
                Lamp(root, new Vector3(0f, 3.6f, 108f), new Color(1f, 0.48f, 0.16f), 2.8f, 12f);
                Lamp(root, new Vector3(0f, 3.5f, 198f), cold, 2.4f, 11f);
                Lamp(root, new Vector3(2f, 3.2f, 210f), accent, 2.2f, 10f);
                Lamp(root, new Vector3(0f, 4.5f, 280f), new Color(0.85f, 0.72f, 0.45f), 2.6f, 14f);
            }
            Probe(root, new Vector3(0f, 2f, 40f), new Vector3(28f, 8f, 40f));
            Probe(root, new Vector3(0f, 2f, 120f), new Vector3(28f, 8f, 40f));
            Probe(root, new Vector3(0f, 2f, 200f), new Vector3(28f, 8f, 40f));
        }

        static void Row(Transform parent, float from, float to, float step, Color color, float intensity)
        {
            for (float z = from; z <= to; z += step)
                Lamp(parent, new Vector3(0f, 3.6f, z), color, intensity, 14f);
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
            light.shadows = LightShadows.None;
        }

        static void Probe(Transform parent, Vector3 position, Vector3 size)
        {
            var go = new GameObject("Reflection");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.resolution = 32;
            probe.hdr = false;
            probe.size = size;
            probe.boxProjection = true;
        }

        static readonly Color Warm = new Color(1f, 0.93f, 0.82f);
        static readonly Color Cold = new Color(0.78f, 0.9f, 1f);
        static readonly Color Mixed = new Color(0.94f, 0.9f, 0.84f);
    }

    public static class PaletteLibrary
    {
        static Material brass;
        static Material copper;
        static Material iron;
        static Material cyan;
        static Material magenta;
        static Material steam;
        static Material skin;
        static Material gunmetal;

        public static Material For(Color color)
        {
            if (color.b > 0.7f && color.g > 0.6f)
                return NeonCyan();
            if (color.r > 0.7f && color.b > 0.3f && color.g < 0.45f)
                return NeonMagenta();
            if (color.r > 0.75f && color.g > 0.35f && color.g < 0.7f && color.b < 0.25f)
                return Steam();
            if (color.r > 0.45f && color.g < 0.36f && color.b < 0.32f)
                return Copper();
            float max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            float min = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
            if (max < 0.45f && max - min < 0.12f)
                return DarkIron();
            if (color.r > 0.75f && color.g > 0.6f && color.b > 0.45f)
                return Skin();
            return Brass();
        }

        public static void DressRoots()
        {
            string[] names = { "Factory", "Blockpost2", "WorldDressing", "Fortress", "FeralWing", "BossWing", "LevelVertical", "LevelDress", "Executioner" };
            for (int i = 0; i < names.Length; i++)
            {
                var root = GameObject.Find(names[i]);
                if (root != null)
                    Dress(root);
            }
        }

        public static void Dress(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                var current = renderer.sharedMaterial;
                if (current == null)
                    continue;
                if (AlreadyTextured(current))
                    continue;
                if (!current.HasProperty("_BaseColor") && !current.HasProperty("_Color"))
                    continue;
                Color color = current.HasProperty("_BaseColor") ? current.GetColor("_BaseColor") : current.color;
                Apply(renderer, For(color));
            }
        }

        public static void Apply(Renderer renderer, Material source)
        {
            if (renderer == null || source == null)
                return;
            var mat = new Material(source);
            var size = renderer.bounds.size;
            float a = Mathf.Max(0.25f, size.x);
            float b = Mathf.Max(0.25f, size.y);
            float c = Mathf.Max(0.25f, size.z);
            float u = Mathf.Max(a, Mathf.Max(b, c));
            float v = a + b + c - u - Mathf.Min(a, Mathf.Min(b, c));
            var scale = new Vector2(Mathf.Max(1f, u), Mathf.Max(1f, v));
            mat.SetTextureScale("_BaseMap", scale);
            mat.SetTextureScale("_MainTex", scale);
            renderer.sharedMaterial = mat;
        }

        static bool AlreadyTextured(Material current)
        {
            if (current == null || !current.HasProperty("_BaseMap"))
                return false;
            var tex = current.GetTexture("_BaseMap");
            if (tex == null || tex == Texture2D.whiteTexture)
                return false;
            string name = tex.name;
            return name != "White" && name != "UnityWhite" && name != "Font Texture";
        }

        public static Material Brass() => brass ??= Make("T_Brass", 0.8f, 0.3f, Color.black);
        public static Material Copper() => copper ??= Make("T_Copper", 0.7f, 0.35f, Color.black);
        public static Material DarkIron() => iron ??= Make("T_DarkIron", 0.6f, 0.4f, Color.black);
        public static Material Skin() => skin ??= Make("T_HumanSkin", 0f, 0.5f, Color.black);
        public static Material Gunmetal() => gunmetal ??= Make("T_Gunmetal", 0.9f, 0.5f, Color.black);
        public static Material NeonCyan() => cyan ??= Make("T_NeonCyan", 0f, 0.45f, new Color(0.15f, 0.95f, 1f) * 2.5f);
        public static Material NeonMagenta() => magenta ??= Make("T_NeonMagenta", 0f, 0.45f, new Color(1f, 0.12f, 0.55f) * 2.5f);
        public static Material Steam() => steam ??= Make("T_SteamOrange", 0.1f, 0.4f, new Color(1f, 0.45f, 0.08f) * 2.5f);

        static Material Make(string textureName, float metallic, float smoothness, Color emission)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var tex = Resources.Load<Texture2D>("Palette/" + textureName);
            if (shader == null || tex == null)
                return PrototypeAssets.Unlit(emission.maxColorComponent > 0.01f ? emission : new Color(0.6f, 0.45f, 0.25f));
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            var mat = new Material(shader);
            mat.name = "Palette_" + textureName;
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return mat;
        }
    }
}
