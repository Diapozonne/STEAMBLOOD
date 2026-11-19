using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Steamblood.EditorTools
{
    public static class OriginalInstall
    {
        const string Dir = "Assets/Models/Original/";
        const string OutDir = "Assets/Resources/Imported";

        [MenuItem("STEAMBLOOD/Install Original Models")]
        public static void Install()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Выйди из Play Mode перед установкой моделей.");
                return;
            }

            Directory.CreateDirectory(OutDir);
            int made = 0;
            made += Gun("Weapon_Pistol", 0.42f, 2, false);
            made += Gun("Weapon_SteamRifle", 0.9f, 2, false);
            made += Gun("Weapon_Shotgun", 0.58f, 2, false);
            made += Gun("Weapon_RocketLauncher", 0.95f, 2, false);
            made += Gun("Weapon_Blade", 0.48f, 1, false);
            made += Gun("Weapon_Knuckle", 0.16f, 2, false);

            made += Actor("Hamer", 1.85f);
            made += Actor("SteamWorker", 1.9f);
            made += Actor("GearHound", 0.9f);
            made += Actor("NeonSoldier", 1.88f);
            made += Actor("SparkDrone", 0.55f);
            made += Actor("Discharger", 1.9f);
            made += Actor("FeralEnemy", 1.7f);
            made += Actor("FeralElite", 2f);
            made += Actor("HybridEnemy", 1.9f);
            made += Actor("AllyHybrid", 1.9f);
            made += Actor("GiantSteam", 5.2f);
            made += Actor("GiantCyber", 5.2f);
            made += Actor("GiantHybrid", 5.2f);
            made += Actor("BossKotel", 3f);
            made += Actor("BossGenerator", 2.9f);
            made += Actor("BossExecutioner", 3.7f);
            made += Actor("BossAlmight", 6.2f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Original models installed " + made + "/23");
        }

        static int Gun(string name, float length, int axis, bool flip)
        {
            var model = Spawn(name);
            if (model == null)
                return 0;
            var root = new GameObject(name);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            Aim(model.transform, axis);
            if (axis == 2 && !ThinEndIsForward(model))
                model.transform.localRotation *= Quaternion.Euler(0f, 180f, 0f);
            if (flip)
                model.transform.localRotation *= Quaternion.Euler(0f, 180f, 0f);
            var bounds = WorldBounds(model);
            float along = axis == 1 ? bounds.size.y : bounds.size.z;
            if (along < 0.001f)
                along = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            model.transform.localScale = Vector3.one * (length / along);
            Paint(model, name);
            Strip(model);
            if (axis == 2)
            {
                bounds = WorldBounds(model);
                var muzzle = new GameObject("Muzzle");
                muzzle.transform.SetParent(root.transform, false);
                muzzle.transform.position = new Vector3(bounds.center.x, bounds.center.y, bounds.max.z);
            }
            Save(root, name);
            return 1;
        }

        static int Actor(string name, float height)
        {
            var model = Spawn(name);
            if (model == null)
                return 0;
            var root = new GameObject(name);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var bounds = WorldBounds(model);
            bool flat = name == "GearHound" || name == "SparkDrone";
            if (!flat && bounds.size.z > bounds.size.y && bounds.size.z > bounds.size.x)
                model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            FaceForward(model.transform);
            bounds = WorldBounds(model);
            if (bounds.size.y > height * 4f || bounds.size.y < height * 0.25f)
                model.transform.localScale = Vector3.one * (height / Mathf.Max(0.05f, bounds.size.y));
            bounds = WorldBounds(model);
            model.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            Paint(model, name);
            Strip(model);
            Save(root, name);
            return 1;
        }

        static GameObject Spawn(string name)
        {
            string objPath = Dir + name + ".obj";
            string path = File.Exists(objPath) ? objPath : Dir + name + ".fbx";
            if (AssetImporter.GetAtPath(path) is ModelImporter importer)
            {
                importer.globalScale = 1f;
                importer.useFileScale = true;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.isReadable = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
                importer.SaveAndReimport();
            }
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null)
            {
                Debug.LogError("Нет модели " + name);
                return null;
            }
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
            model.name = "Mesh";
            return model;
        }

        static void Aim(Transform model, int axis)
        {
            Quaternion[] options =
            {
                Quaternion.identity,
                Quaternion.Euler(90f, 0f, 0f),
                Quaternion.Euler(-90f, 0f, 0f),
                Quaternion.Euler(0f, 90f, 0f),
                Quaternion.Euler(0f, -90f, 0f),
                Quaternion.Euler(90f, 0f, 180f),
                Quaternion.Euler(-90f, 0f, 180f),
                Quaternion.Euler(0f, 180f, 0f)
            };
            float best = float.NegativeInfinity;
            var pick = Quaternion.identity;
            for (int i = 0; i < options.Length; i++)
            {
                model.localRotation = options[i];
                var bounds = WorldBounds(model.gameObject);
                float main = axis == 1 ? bounds.size.y : bounds.size.z;
                float other = Mathf.Max(bounds.size.x, axis == 1 ? bounds.size.z : bounds.size.y);
                float down = axis == 2 ? -bounds.min.y - Mathf.Max(0f, bounds.max.y) : 0f;
                float score = (main - other) * 4f + down;
                if (score > best)
                {
                    best = score;
                    pick = options[i];
                }
            }
            model.localRotation = pick;
        }

        static void FaceForward(Transform model)
        {
            var nose = Find(model, "Nose");
            if (nose == null)
                return;
            Vector3 flat = nose.position - model.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                return;
            float yaw = Vector3.SignedAngle(flat, Vector3.forward, Vector3.up);
            model.Rotate(0f, yaw, 0f, Space.World);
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
            return Spread(samples, false, zMax - span * 0.18f) <= Spread(samples, true, zMin + span * 0.18f);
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

        static Transform Find(Transform root, string name)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == name)
                    return all[i];
            }
            return null;
        }

        static void Paint(GameObject model, string assetName)
        {
            var maps = ReadMaps(Dir + assetName + ".mtl");
            var lit = Load("Mat_Brass");
            var shader = lit != null ? lit.shader : Shader.Find("Universal Render Pipeline/Lit");
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    var current = shared[i];
                    if (current != null && shader != null && TryMap(maps, current.name, out var rel))
                    {
                        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + rel);
                        if (tex == null)
                            Debug.LogWarning(assetName + " no texture " + Dir + rel);
                        else
                        {
                            string matPath = Dir + assetName + "_" + current.name + ".mat";
                            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                            if (mat == null)
                            {
                                mat = new Material(shader) { name = current.name };
                                AssetDatabase.CreateAsset(mat, matPath);
                            }
                            mat.shader = shader;
                            mat.SetTexture("_BaseMap", tex);
                            mat.SetTexture("_MainTex", tex);
                            mat.SetColor("_BaseColor", Color.white);
                            EditorUtility.SetDirty(mat);
                            shared[i] = mat;
                            continue;
                        }
                    }
                    var texAlready = TextureOf(current);
                    if (texAlready != null)
                        continue;
                    var next = Match(current != null ? current.name : "");
                    if (next != null)
                        shared[i] = next;
                }
                renderer.sharedMaterials = shared;
            }
        }

        static bool TryMap(Dictionary<string, string> maps, string materialName, out string rel)
        {
            rel = null;
            if (maps.Count == 0 || string.IsNullOrEmpty(materialName))
                return false;
            string canon = materialName;
            int cut = canon.IndexOf(" (");
            if (cut > 0)
                canon = canon.Substring(0, cut).Trim();
            if (maps.TryGetValue(canon, out rel))
                return true;
            foreach (var pair in maps)
            {
                var file = Path.GetFileNameWithoutExtension(pair.Value);
                if (canon.EndsWith(pair.Key) || pair.Key.EndsWith(canon) || canon == file || canon.EndsWith(file))
                {
                    rel = pair.Value;
                    return true;
                }
            }
            return false;
        }

        static Dictionary<string, string> ReadMaps(string mtlPath)
        {
            var map = new Dictionary<string, string>();
            if (!File.Exists(mtlPath))
                return map;
            string current = null;
            foreach (var raw in File.ReadAllLines(mtlPath))
            {
                var line = raw.Trim();
                if (line.StartsWith("newmtl "))
                    current = line.Substring(7).Trim();
                else if (current != null && line.StartsWith("map_Kd ") && !map.ContainsKey(current))
                    map[current] = line.Substring(7).Trim().Replace('\\', '/');
            }
            return map;
        }

        static Texture TextureOf(Material mat)
        {
            if (mat == null)
                return null;
            if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null)
                return mat.GetTexture("_BaseMap");
            if (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null)
                return mat.GetTexture("_MainTex");
            return mat.mainTexture;
        }

        static Material Match(string name)
        {
            if (string.IsNullOrEmpty(name))
                return Load("Mat_Brass");
            if (name.Contains("HumanEye")) return Load("Mat_HumanEye");
            if (name.Contains("HumanSkin")) return Load("Mat_HumanSkin");
            if (name.Contains("NeonCyan")) return Load("Mat_NeonCyan");
            if (name.Contains("NeonMagenta")) return Load("Mat_NeonMagenta");
            if (name.Contains("SteamOrange")) return Load("Mat_SteamOrange");
            if (name.Contains("DarkChrome")) return Load("Mat_DarkChrome");
            if (name.Contains("DarkMetal")) return Load("Mat_DarkMetal");
            if (name.Contains("DarkIron")) return Load("Mat_DarkIron");
            if (name.Contains("Gunmetal")) return Load("Mat_Gunmetal");
            if (name.Contains("Copper")) return Load("Mat_Copper");
            if (name.Contains("Brass")) return Load("Mat_Brass");
            return Load("Mat_Brass");
        }

        static Material Load(string mat)
        {
            return AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Blockouts/" + mat + ".mat");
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

        static void Save(GameObject root, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(root, OutDir + "/" + name + ".prefab");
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
    }
}
