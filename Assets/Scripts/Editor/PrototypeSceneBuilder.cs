using System.Collections.Generic;
using System.IO;
using Steamblood;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Steamblood.Editor
{
    public static class PrototypeSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Prototype.unity";
        const string SettingsPath = "Assets/Settings/MovementSettings.asset";
        const string ActionsPath = "Assets/Settings/SteambloodControls.inputactions";

        [MenuItem("STEAMBLOOD/Build Prototype Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Exit Play Mode before building the prototype scene.");
                return;
            }

            AssetDatabase.Refresh();
            EnsureFolder("Assets/Materials");
            EnsureFolder("Assets/UI");
            EnsureEnemyLayer();

            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !string.IsNullOrEmpty(active.path))
                EditorSceneManager.SaveScene(active);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var settings = LoadSettings();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            var white = MakeSprite("Assets/UI/White.png", 16, false);
            var circle = MakeSprite("Assets/UI/Circle.png", 64, true);

            var floorMat = MakeFloor();
            var brass = MakeLit("Assets/Materials/Mat_Brass.mat", "Mat_Brass", new Color(0.72f, 0.52f, 0.24f), 0.85f, 0.5f, Color.black, 0f);
            var copper = MakeLit("Assets/Materials/Mat_Copper.mat", "Mat_Copper", new Color(0.62f, 0.32f, 0.18f), 0.8f, 0.42f, Color.black, 0f);
            var cyan = MakeLit("Assets/Materials/Mat_NeonCyan.mat", "Mat_NeonCyan", new Color(0.08f, 0.75f, 0.85f), 0.15f, 0.7f, new Color(0.1f, 0.9f, 1f), 2.2f);
            var magenta = MakeLit("Assets/Materials/Mat_NeonMagenta.mat", "Mat_NeonMagenta", new Color(0.75f, 0.08f, 0.55f), 0.15f, 0.7f, new Color(1f, 0.15f, 0.7f), 2.2f);
            var playerMat = MakeLit("Assets/Materials/Mat_Player.mat", "Mat_Player", new Color(0.28f, 0.16f, 0.1f), 0.7f, 0.45f, new Color(1f, 0.45f, 0.15f), 0.35f);
            var steamMat = MakeLit("Assets/Materials/Mat_EnemySteam.mat", "Mat_EnemySteam", new Color(0.68f, 0.42f, 0.18f), 0.75f, 0.4f, new Color(1f, 0.45f, 0.12f), 0.45f);
            var cyberMat = MakeLit("Assets/Materials/Mat_EnemyCyber.mat", "Mat_EnemyCyber", new Color(0.08f, 0.1f, 0.16f), 0.4f, 0.65f, new Color(0.7f, 0.15f, 1f), 1.8f);

            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.04f, 0.055f);
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.15f, 0.12f, 0.11f);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.9f, 0.75f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
            RenderSettings.sun = light;
            EnsureUrpExtra(lightGo, "UnityEngine.Rendering.Universal.UniversalAdditionalLightData, Unity.RenderPipelines.Universal.Runtime");

            var geo = new GameObject("Geometry");
            Block(geo.transform, "Floor", PrimitiveType.Plane, new Vector3(0f, 0f, 20f), new Vector3(10f, 1f, 10f), floorMat, 0);
            Block(geo.transform, "WallLeft", PrimitiveType.Cube, new Vector3(-2.3f, 2f, 12f), new Vector3(0.6f, 4f, 22f), copper, 0);
            Block(geo.transform, "WallRight", PrimitiveType.Cube, new Vector3(2.3f, 2f, 12f), new Vector3(0.6f, 4f, 22f), copper, 0);
            Block(geo.transform, "PlatformLow", PrimitiveType.Cube, new Vector3(0f, 0.4f, 16f), new Vector3(3.2f, 0.8f, 2.6f), brass, 0);
            Block(geo.transform, "PlatformMid", PrimitiveType.Cube, new Vector3(7.5f, 1.5f, 9f), new Vector3(3.2f, 3f, 3.2f), brass, 0);
            Block(geo.transform, "PlatformHigh", PrimitiveType.Cube, new Vector3(-8f, 2.6f, 18f), new Vector3(3.4f, 5.2f, 3.4f), cyan, 0);
            Block(geo.transform, "PlatformLedge", PrimitiveType.Cube, new Vector3(4.4f, 1.15f, 12f), new Vector3(2.4f, 0.35f, 4f), magenta, 0);
            Block(geo.transform, "CubeBrass", PrimitiveType.Cube, new Vector3(-4.5f, 0.6f, 6f), new Vector3(1.2f, 1.2f, 1.2f), brass, 0);
            Block(geo.transform, "CubeCyan", PrimitiveType.Cube, new Vector3(5f, 0.45f, 4f), new Vector3(0.9f, 0.9f, 0.9f), cyan, 0);
            Block(geo.transform, "CubeMagenta", PrimitiveType.Cube, new Vector3(0f, 0.5f, 8f), Vector3.one, magenta, 0);

            var enemies = new GameObject("Enemies");
            Dummy(enemies.transform, "Steam Dummy A", new Vector3(5f, 1f, 7f), 15f, steamMat, Faction.Steam, settings);
            Dummy(enemies.transform, "Steam Dummy B", new Vector3(-6f, 1f, 11f), -20f, steamMat, Faction.Steam, settings);
            Dummy(enemies.transform, "Steam Dummy C", new Vector3(3.5f, 1f, 22f), 8f, steamMat, Faction.Steam, settings);
            Dummy(enemies.transform, "Cyber Dummy", new Vector3(-10f, 1f, 18f), 200f, cyberMat, Faction.Cyber, settings);

            var player = new GameObject("Player");
            player.layer = 2;
            player.transform.position = new Vector3(0f, 0.05f, -2f);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0f, 1f, 0f);
            controller.skinWidth = 0.05f;
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 55f;

            var blockout = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Blockouts/Hamer.prefab");
            GameObject visual;
            if (blockout != null)
            {
                visual = (GameObject)PrefabUtility.InstantiatePrefab(blockout);
                visual.name = "Body";
                visual.transform.SetParent(player.transform, false);
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.name = "Body";
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.SetParent(player.transform, false);
                visual.transform.localPosition = new Vector3(0f, 1f, 0f);
                visual.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
                visual.GetComponent<MeshRenderer>().sharedMaterial = playerMat;
            }
            SetLayer(visual, 2);

            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.03f, 0.045f);
            camGo.AddComponent<AudioListener>();
            EnsureUrpExtra(camGo, "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            SetLayer(camGo, 2);

            var input = player.AddComponent<PlayerInputHandler>();
            input.actions = actions;
            var resources = player.AddComponent<PlayerResources>();
            resources.settings = settings;
            var motor = player.AddComponent<PlayerMotor>();
            motor.settings = settings;
            motor.worldMask = 1;
            var view = camGo.AddComponent<PlayerCamera>();
            view.input = input;
            var finisher = player.AddComponent<FinisherSystem>();
            finisher.settings = settings;
            var weapon = player.AddComponent<WeaponStub>();
            weapon.settings = settings;
            weapon.view = cam;

            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            HUDController.BarSprite = white;
            HUDController.PipSprite = circle;
            var hud = canvasGo.AddComponent<HUDController>();
            hud.BuildChildren();
            HUDController.BarSprite = null;
            HUDController.PipSprite = null;

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (actions == null)
                Debug.LogError("SteambloodControls.inputactions was not found. PlayerInputHandler will use a code fallback.");
            Debug.Log("STEAMBLOOD prototype scene saved to " + ScenePath);
        }

        static MovementSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(SettingsPath);
            if (settings != null)
                return settings;
            settings = ScriptableObject.CreateInstance<MovementSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            return settings;
        }

        static void Dummy(Transform parent, string name, Vector3 position, float yaw, Material material, Faction faction, MovementSettings settings)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.layer = 8;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            var dummy = go.AddComponent<EnemyDummy>();
            dummy.maxHealth = 100f;
            dummy.faction = faction;
            dummy.settings = settings;
        }

        static void Block(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, int layer)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.layer = layer;
            go.isStatic = true;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static Material MakeFloor()
        {
            var texPath = "Assets/Materials/FloorGrid.png";
            WriteGrid(texPath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var mat = MakeLit("Assets/Materials/Mat_Floor.mat", "Mat_Floor", new Color(0.1f, 0.09f, 0.08f), 0.25f, 0.18f, Color.black, 0f);
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", new Vector2(18f, 18f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void WriteGrid(string path)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var bg = new Color(0.07f, 0.06f, 0.055f, 1f);
            var line = new Color(0.42f, 0.3f, 0.16f, 1f);
            var major = new Color(0.62f, 0.44f, 0.22f, 1f);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool majorLine = x % 128 <= 1 || y % 128 <= 1;
                    bool grid = x % 32 <= 1 || y % 32 <= 1;
                    pixels[y * size + x] = majorLine ? major : (grid ? line : bg);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        static Sprite MakeSprite(string path, int size, bool circle)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float radius = size * 0.5f - 1f;
            var center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool on = true;
                    if (circle)
                        on = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) <= radius;
                    pixels[y * size + x] = on ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Sprite found)
                        return found;
                }
            }
            return sprite;
        }

        static Material MakeLit(string path, string name, Color color, float metallic, float smooth, Color emission, float emissionIntensity)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smooth);
            if (emissionIntensity > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission * emissionIntensity);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void EnsureEnemyLayer()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                return;
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");
            var slot = layers.GetArrayElementAtIndex(8);
            if (!string.IsNullOrEmpty(slot.stringValue) && slot.stringValue != "Enemy")
                return;
            slot.stringValue = "Enemy";
            so.ApplyModifiedProperties();
        }

        static void EnsureUrpExtra(GameObject go, string typeName)
        {
            var type = System.Type.GetType(typeName);
            if (type != null && go.GetComponent(type) == null)
                go.AddComponent(type);
        }

        static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayer(child.gameObject, layer);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static void AddToBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>();
            bool found = false;
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.path == scenePath)
                {
                    list.Add(new EditorBuildSettingsScene(scenePath, true));
                    found = true;
                }
                else
                {
                    list.Add(scene);
                }
            }
            if (!found)
                list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
