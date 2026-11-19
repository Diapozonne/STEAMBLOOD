using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Steamblood.Editor
{
    public static class BlockoutSetup
    {
        const string TextureDir = "Assets/Textures/Blockouts";
        const string ModelDir = "Assets/Models/Blockouts";
        const string MaterialDir = "Assets/Materials/Blockouts";
        const string PrefabDir = "Assets/Resources/Blockouts";

        struct Spec
        {
            public string name;
            public string texture;
            public float metallic;
            public float smoothness;
            public float emission;
        }

        static readonly Spec[] Materials =
        {
            new Spec { name = "HumanSkin", texture = "T_HumanSkin", metallic = 0f, smoothness = 0.5f },
            new Spec { name = "HumanEye", texture = "T_HumanEye", metallic = 0f, smoothness = 0.65f },
            new Spec { name = "Brass", texture = "T_Brass", metallic = 0.8f, smoothness = 0.3f },
            new Spec { name = "NeonCyan", texture = "T_NeonCyan", metallic = 0f, smoothness = 0.45f, emission = 2.5f },
            new Spec { name = "NeonMagenta", texture = "T_NeonMagenta", metallic = 0f, smoothness = 0.45f, emission = 2.5f },
            new Spec { name = "Copper", texture = "T_Copper", metallic = 0.7f, smoothness = 0.35f },
            new Spec { name = "DarkMetal", texture = "T_DarkMetal", metallic = 0.7f, smoothness = 0.45f },
            new Spec { name = "SteamOrange", texture = "T_SteamOrange", metallic = 0.1f, smoothness = 0.4f, emission = 2.5f },
            new Spec { name = "DarkIron", texture = "T_DarkIron", metallic = 0.6f, smoothness = 0.4f },
            new Spec { name = "DarkChrome", texture = "T_DarkChrome", metallic = 0.9f, smoothness = 0.72f },
            new Spec { name = "Gunmetal", texture = "T_Gunmetal", metallic = 0.9f, smoothness = 0.5f },
        };

        [MenuItem("STEAMBLOOD/Setup Blockout Models")]
        public static void Setup()
        {
            AssetDatabase.Refresh();
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(PrefabDir))
                AssetDatabase.CreateFolder("Assets/Resources", "Blockouts");
            if (!AssetDatabase.IsValidFolder(MaterialDir))
                AssetDatabase.CreateFolder("Assets/Materials", "Blockouts");

            foreach (var path in TexturePaths())
                SetPointFilter(path);

            foreach (var path in ModelPaths())
                SetModelImport(path);

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("URP Lit shader was not found.");
                return;
            }

            var library = new Dictionary<string, Material>();
            foreach (var spec in Materials)
                library[spec.name] = MakeMaterial(shader, spec);

            var keys = library.Keys.OrderByDescending(k => k.Length).ToArray();
            SavePrefab("Hamer", null, Vector3.zero, keys, library);
            SavePrefab("SteamWorker", null, Vector3.zero, keys, library);
            SavePrefab("GearHound", null, Vector3.zero, keys, library);
            SavePrefab("NeonSoldier", null, Vector3.zero, keys, library);
            SavePrefab("SparkDrone", null, Vector3.zero, keys, library);
            SavePrefab("Discharger", null, Vector3.zero, keys, library);
            SavePrefab("Weapon_Pistol", new Vector3(0.2f, -0.18f, 0.38f), Vector3.zero, keys, library);
            SavePrefab("Weapon_SteamRifle", new Vector3(0.14f, -0.2f, 0.22f), Vector3.zero, keys, library);
            SavePrefab("Weapon_Shotgun", new Vector3(0.16f, -0.18f, 0.28f), new Vector3(0f, 0f, -8f), keys, library);
            SavePrefab("Weapon_RocketLauncher", new Vector3(0.1f, -0.24f, 0.15f), Vector3.zero, keys, library);
            SavePrefab("Weapon_Blade", new Vector3(0.26f, -0.12f, 0.4f), new Vector3(80f, -8f, 12f), keys, library);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("STEAMBLOOD blockouts: materials, point-filter textures and prefabs are ready.");
        }

        static IEnumerable<string> TexturePaths()
        {
            if (!AssetDatabase.IsValidFolder(TextureDir))
                yield break;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureDir }))
                yield return AssetDatabase.GUIDToAssetPath(guid);
        }

        static IEnumerable<string> ModelPaths()
        {
            if (!AssetDatabase.IsValidFolder(ModelDir))
                yield break;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelDir }))
                yield return AssetDatabase.GUIDToAssetPath(guid);
        }

        static void SetPointFilter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Point;
            importer.anisoLevel = 0;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        static void SetModelImport(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                return;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.addCollider = false;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 0f;
            importer.importTangents = ModelImporterTangents.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();
        }

        static Material MakeMaterial(Shader shader, Spec spec)
        {
            var path = $"{MaterialDir}/Mat_{spec.name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureDir}/{spec.texture}.png");
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Metallic", spec.metallic);
            mat.SetFloat("_Smoothness", spec.smoothness);
            if (spec.emission > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", Color.white * spec.emission);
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

        static void SavePrefab(string name, Vector3? hand, Vector3 euler, string[] keys, Dictionary<string, Material> library)
        {
            var fbx = $"{ModelDir}/{name}.fbx";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (src == null)
            {
                Debug.LogError("Missing FBX " + fbx);
                return;
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Remap(model, keys, library);
            var mesh = model.GetComponentInChildren<MeshFilter>();
            if (mesh != null && mesh.sharedMesh != null)
                Debug.Log(name + " bounds " + mesh.sharedMesh.bounds);

            GameObject root = model;
            if (hand.HasValue)
            {
                root = new GameObject(name);
                root.transform.localPosition = hand.Value;
                root.transform.localRotation = Quaternion.Euler(euler);
                model.transform.SetParent(root.transform, false);
            }

            var prefabPath = $"{PrefabDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }

        static void Remap(GameObject root, string[] keys, Dictionary<string, Material> library)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null)
                        continue;
                    var raw = mats[i].name.Replace(" (Instance)", "");
                    foreach (var key in keys)
                    {
                        if (raw == key || raw.StartsWith(key))
                        {
                            mats[i] = library[key];
                            break;
                        }
                    }
                }
                renderer.sharedMaterials = mats;
            }
        }
    }
}
