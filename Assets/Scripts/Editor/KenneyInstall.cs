using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Steamblood.EditorTools
{
    public static class KenneyInstall
    {
        const string GunDir = "Assets/Models/Kenney/Blasters/";
        const string ActorFile = "Assets/Models/Kenney/Characters/characterMedium.fbx";
        const string OutDir = "Assets/Resources/Imported";

        [MenuItem("STEAMBLOOD/Install Downloaded Models")]
        public static void Install()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Выйди из Play Mode перед установкой моделей.");
                return;
            }

            Directory.CreateDirectory(OutDir);
            Directory.CreateDirectory(OutDir + "/Materials");
            AssetDatabase.Refresh();

            var guns = Tex(GunDir + "Textures/colormap.png");
            int made = 0;
            made += Gun("Weapon_Pistol", "blaster-b", 0.42f, guns, false);
            made += Gun("Weapon_SteamRifle", "blaster-f", 0.9f, guns, false);
            made += Gun("Weapon_Shotgun", "blaster-o", 0.58f, guns, true);
            made += Gun("Weapon_RocketLauncher", "blaster-e", 0.95f, guns, false);

            var male = Tex("Assets/Models/Kenney/Characters/humanMaleA.png");
            var female = Tex("Assets/Models/Kenney/Characters/humanFemaleA.png");
            var zombie = Tex("Assets/Models/Kenney/Characters/zombieMaleA.png");
            var zombieF = Tex("Assets/Models/Kenney/Characters/zombieFemaleA.png");

            made += Actor("Hamer", male, 1.85f, Color.white);
            made += Actor("SteamWorker", zombie, 1.9f, new Color(0.85f, 0.7f, 0.5f));
            made += Actor("GearHound", zombie, 1.05f, new Color(0.7f, 0.55f, 0.4f));
            made += Actor("NeonSoldier", male, 1.85f, new Color(0.65f, 0.95f, 1f));
            made += Actor("Discharger", male, 1.9f, new Color(0.55f, 0.75f, 0.95f));
            made += Actor("FeralEnemy", zombieF, 1.7f, new Color(0.8f, 0.65f, 0.45f), "EyeLive");
            made += Actor("FeralElite", zombie, 1.95f, new Color(0.75f, 0.5f, 0.35f), "EyeLive");
            made += Actor("HybridEnemy", female, 1.9f, Color.white, "Seam");
            made += Actor("AllyHybrid", female, 1.85f, new Color(0.7f, 0.95f, 1f));
            made += Actor("GiantSteam", male, 5.4f, new Color(0.85f, 0.65f, 0.4f), "Knees");
            made += Actor("GiantCyber", male, 5.4f, new Color(0.55f, 0.85f, 1f), "Knees");
            made += Actor("GiantHybrid", female, 5.4f, new Color(0.9f, 0.75f, 0.55f), "Knees");
            made += Actor("BossKotel", zombie, 3f, new Color(0.9f, 0.55f, 0.3f), "Kotel");
            made += Actor("BossGenerator", male, 2.9f, new Color(0.5f, 0.9f, 1f), "Generator");
            made += Actor("BossExecutioner", zombie, 3.7f, new Color(0.55f, 0.35f, 0.3f), "Executioner");
            made += Actor("BossAlmight", male, 6.2f, new Color(0.85f, 0.8f, 0.7f), "Almight");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Downloaded models installed " + made + "/20");
        }

        [MenuItem("STEAMBLOOD/Preview Downloaded Models")]
        public static void Preview()
        {
            var dir = "E:/RazrabIGR/My project/Tools/Preview";
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(720, 420, 24);
            var camGo = new GameObject("PreviewCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.06f, 0.05f);
            cam.targetTexture = rt;
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.01f;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var lightGo = new GameObject("PreviewLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            string[] names = { "Weapon_Pistol", "Weapon_SteamRifle", "Weapon_Shotgun", "Weapon_RocketLauncher", "SteamWorker", "NeonSoldier", "GearHound", "BossKotel" };
            foreach (var name in names)
            {
                var prefab = Resources.Load<GameObject>("Imported/" + name);
                if (prefab == null)
                    continue;
                var go = Object.Instantiate(prefab);
                go.transform.position = new Vector3(0f, 50f, 0f);
                var bounds = WorldBounds(go);
                var focus = bounds.center;
                float span = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                camGo.transform.position = focus + new Vector3(span * 1.15f, span * 0.35f, span * 0.15f);
                camGo.transform.LookAt(focus, Vector3.up);
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                File.WriteAllBytes(dir + "/" + name + ".png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(go);
            }
            RenderSettings.fog = fog;
            RenderTexture.active = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(lightGo);
            Object.DestroyImmediate(rt);
            Debug.Log("Model previews written");
        }

        static int Gun(string prefabName, string file, float length, Texture2D tex, bool flipBarrel)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(GunDir + file + ".fbx");
            if (src == null)
            {
                Debug.LogError("Нет модели " + file);
                return 0;
            }

            Readable(GunDir + file + ".fbx");
            src = AssetDatabase.LoadAssetAtPath<GameObject>(GunDir + file + ".fbx");

            var root = new GameObject(prefabName);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
            model.name = "Mesh";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;
            Aim(model.transform);
            if (!ThinEndIsForward(model))
                model.transform.localRotation = model.transform.localRotation * Quaternion.Euler(0f, 180f, 0f);
            if (flipBarrel)
                model.transform.localRotation = model.transform.localRotation * Quaternion.Euler(0f, 180f, 0f);
            var bounds = WorldBounds(model);
            float along = bounds.size.z > 0.01f ? bounds.size.z : Mathf.Max(bounds.size.x, bounds.size.y);
            model.transform.localScale = Vector3.one * (length / along);
            Paint(model, Mat(prefabName, tex, Color.white));
            Strip(model);

            bounds = WorldBounds(model);
            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = root.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.max.z));
            Save(root, prefabName);
            return 1;
        }

        static int Actor(string prefabName, Texture2D tex, float height, Color tint, string parts = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ActorFile);
            if (src == null)
            {
                Debug.LogError("Нет characterMedium.fbx");
                return 0;
            }

            var root = new GameObject(prefabName);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
            model.name = prefabName == "BossAlmight" ? "Hull" : "Mesh";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var bounds = WorldBounds(model);
            if (bounds.size.z > bounds.size.y && bounds.size.z > bounds.size.x)
                model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            bounds = WorldBounds(model);
            float mul = height / Mathf.Max(0.05f, bounds.size.y);
            model.transform.localScale = Vector3.one * mul;
            bounds = WorldBounds(model);
            model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            Paint(model, Mat(prefabName, tex, tint));
            Strip(model);
            Parts(root.transform, height, parts);
            Save(root, prefabName);
            return 1;
        }

        static void Aim(Transform model)
        {
            Quaternion[] options =
            {
                Quaternion.Euler(90f, 0f, 0f),
                Quaternion.Euler(-90f, 0f, 0f),
                Quaternion.Euler(90f, 0f, 180f),
                Quaternion.Euler(-90f, 0f, 180f),
                Quaternion.identity
            };
            float best = float.NegativeInfinity;
            var pick = options[0];
            for (int i = 0; i < options.Length; i++)
            {
                model.localRotation = options[i];
                var bounds = WorldBounds(model.gameObject);
                float barrel = bounds.size.z - Mathf.Max(bounds.size.x, bounds.size.y);
                float down = -bounds.min.y - Mathf.Max(0f, bounds.max.y);
                float score = barrel * 4f + down;
                if (score > best)
                {
                    best = score;
                    pick = options[i];
                }
            }
            model.localRotation = pick;
        }

        static bool ThinEndIsForward(GameObject model)
        {
            float zMin = float.PositiveInfinity;
            float zMax = float.NegativeInfinity;
            var samples = new List<Vector3>();
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable)
                    continue;
                var verts = mesh.vertices;
                for (int i = 0; i < verts.Length; i++)
                {
                    var point = filter.transform.TransformPoint(verts[i]);
                    samples.Add(point);
                    if (point.z < zMin)
                        zMin = point.z;
                    if (point.z > zMax)
                        zMax = point.z;
                }
            }

            if (samples.Count == 0)
                return true;
            float span = Mathf.Max(0.0001f, zMax - zMin);
            float low = zMin + span * 0.18f;
            float high = zMax - span * 0.18f;
            return Spread(samples, false, high) <= Spread(samples, true, low);
        }

        static float Spread(List<Vector3> samples, bool below, float limit)
        {
            float max = 0f;
            int count = 0;
            for (int i = 0; i < samples.Count; i++)
            {
                var point = samples[i];
                if (below ? point.z > limit : point.z < limit)
                    continue;
                count++;
                float radius = point.x * point.x + point.y * point.y;
                if (radius > max)
                    max = radius;
            }
            return count == 0 ? 999f : max;
        }

        static void Readable(string path)
        {
            if (AssetImporter.GetAtPath(path) is ModelImporter importer && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        static void Parts(Transform root, float height, string kind)
        {
            if (kind == "EyeLive")
                Marker(root, "EyeLive", new Vector3(0f, height * 0.86f, 0.12f), Vector3.one * 0.08f);
            else if (kind == "Seam")
                Marker(root, "Seam", new Vector3(0f, height * 0.62f, 0.22f), new Vector3(0.4f, 0.12f, 0.12f));
            else if (kind == "Knees")
            {
                Marker(root, "KneeL", new Vector3(-height * 0.08f, height * 0.28f, 0.08f), Vector3.one * 0.4f);
                Marker(root, "KneeR", new Vector3(height * 0.08f, height * 0.28f, 0.08f), Vector3.one * 0.4f);
            }
            else if (kind == "Kotel")
            {
                Marker(root, "Boiler", new Vector3(0f, height * 0.55f, 0.28f), new Vector3(0.42f, 0.36f, 0.22f));
                Marker(root, "EyeL", new Vector3(-0.16f, height * 0.86f, 0.18f), Vector3.one * 0.1f);
                Marker(root, "EyeR", new Vector3(0.16f, height * 0.86f, 0.18f), Vector3.one * 0.1f);
            }
            else if (kind == "Generator")
            {
                Marker(root, "Core", new Vector3(0f, height * 0.55f, 0.28f), new Vector3(0.45f, 0.45f, 0.28f));
                Marker(root, "EyeL", new Vector3(-0.14f, height * 0.86f, 0.16f), Vector3.one * 0.1f);
                Marker(root, "EyeR", new Vector3(0.14f, height * 0.86f, 0.16f), Vector3.one * 0.1f);
            }
            else if (kind == "Executioner")
            {
                Marker(root, "BackPlate", new Vector3(0f, height * 0.55f, -0.28f), new Vector3(0.7f, 0.8f, 0.18f));
                Marker(root, "PressL", new Vector3(-0.7f, height * 0.42f, 0.3f), new Vector3(0.22f, 0.5f, 0.22f));
                Marker(root, "PressR", new Vector3(0.7f, height * 0.42f, 0.3f), new Vector3(0.22f, 0.5f, 0.22f));
                Marker(root, "HookL", new Vector3(-0.55f, height * 0.68f, 0.42f), new Vector3(0.16f, 0.16f, 0.4f));
                Marker(root, "HookR", new Vector3(0.55f, height * 0.68f, 0.42f), new Vector3(0.16f, 0.16f, 0.4f));
                Marker(root, "SawL", new Vector3(-0.75f, height * 0.28f, 0.2f), new Vector3(0.28f, 0.28f, 0.1f));
                Marker(root, "SawR", new Vector3(0.75f, height * 0.28f, 0.2f), new Vector3(0.28f, 0.28f, 0.1f));
            }
            else if (kind == "Almight")
            {
                Marker(root, "Core", new Vector3(0f, height * 0.55f, 0.4f), new Vector3(0.6f, 0.6f, 0.35f));
                Marker(root, "GunL", new Vector3(-0.9f, height * 0.68f, 0.55f), new Vector3(0.28f, 0.28f, 0.8f));
                Marker(root, "GunR", new Vector3(0.9f, height * 0.68f, 0.55f), new Vector3(0.28f, 0.28f, 0.8f));
                Marker(root, "MuzzleL", new Vector3(-0.9f, height * 0.68f, 1.05f), Vector3.one * 0.12f);
                Marker(root, "MuzzleR", new Vector3(0.9f, height * 0.68f, 1.05f), Vector3.one * 0.12f);
            }
        }

        static Material weakMat;

        static Material WeakMat()
        {
            if (weakMat != null)
                return weakMat;
            weakMat = Mat("WeakPoint", null, new Color(1f, 0.46f, 0.12f));
            if (weakMat != null)
            {
                weakMat.EnableKeyword("_EMISSION");
                weakMat.SetColor("_EmissionColor", new Color(0.7f, 0.22f, 0.05f));
                weakMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return weakMat;
        }

        static void Marker(Transform root, string name, Vector3 pos, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.AddComponent<BoxCollider>().size = Vector3.one;
            go.GetComponent<Renderer>().sharedMaterial = WeakMat();
        }

        static void Paint(GameObject model, Material mat)
        {
            if (mat == null)
                return;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterial = mat;
        }

        static void Strip(GameObject model)
        {
            foreach (var col in model.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
            foreach (var body in model.GetComponentsInChildren<Rigidbody>(true))
                Object.DestroyImmediate(body);
            foreach (var anim in model.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(anim);
        }

        static Material Mat(string name, Texture2D tex, Color tint)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                return null;
            string path = OutDir + "/Materials/Mat_" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                AssetDatabase.DeleteAsset(path);
            var mat = new Material(shader);
            if (tex != null)
                mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", 0.15f);
            mat.SetFloat("_Metallic", 0.04f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static void Save(GameObject root, string prefabName)
        {
            string path = OutDir + "/" + prefabName + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static Bounds WorldBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.one);
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        static Texture2D Tex(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
