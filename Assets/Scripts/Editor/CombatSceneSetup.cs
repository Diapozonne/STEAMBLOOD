using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Steamblood.EditorTools
{
    public static class CombatSceneSetup
    {
        [MenuItem("STEAMBLOOD/Setup Combat")]
        public static void Setup()
        {
            EncounterLayout.Ensure();
            FlashbackLayout.Ensure();
            FactoryLayout.Ensure();
            LevelRoster.Ensure();
            CombatRoute.Ensure();
            BossRoute.Ensure();
            ExecutionerRoute.Ensure();
            FortressRoute.Ensure();
            FeralRoute.Ensure();
            WorldDressing.Ensure();
            StoryRoute.Ensure();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("STEAMBLOOD combat setup saved.");
        }

        [MenuItem("STEAMBLOOD/Reload Prototype")]
        public static void ReloadPrototype()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var clear = typeof(EditorSceneManager).GetMethod("ClearSceneDirtiness", BindingFlags.NonPublic | BindingFlags.Static);
            if (clear != null && scene.IsValid())
                clear.Invoke(null, new object[] { scene });
            EditorSceneManager.OpenScene("Assets/Scenes/Prototype.unity");
        }

        [MenuItem("STEAMBLOOD/Setup Environment")]
        public static void SetupEnvironment()
        {
            const string modelDir = "Assets/Models/Environment";
            const string texDir = "Assets/Textures/Environment";
            const string matDir = "Assets/Materials/Environment";
            const string prefabDir = "Assets/Resources/Environment";
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Environment"))
                AssetDatabase.CreateFolder("Assets/Materials", "Environment");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Environment"))
                AssetDatabase.CreateFolder("Assets/Resources", "Environment");
            AssetDatabase.Refresh();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir });
            for (int t = 0; t < textures.Length; t++)
            {
                var asset = AssetDatabase.GUIDToAssetPath(textures[t]);
                var importer = AssetImporter.GetAtPath(asset) as TextureImporter;
                if (importer == null)
                    continue;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.maxTextureSize = 64;
                importer.SaveAndReimport();
            }
            string[] names =
            {
                "Crate_Wood", "Crate_Brass", "Crate_Cyber", "Barrel_Brass", "Barrel_Explosive",
                "Container_Cyber", "Container_Brass", "Pipe_Straight", "Pipe_Corner", "Pipe_Valve",
                "Gear_Small", "Gear_Medium", "Gear_Large", "Lamp_Wall", "Lamp_Ceiling",
                "Door_Brass", "Door_Cyber", "Press", "Shredder", "Throne", "Tree_Pine", "Tree_Block"
            };
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                string modelPath = modelDir + "/" + name + ".fbx";
                var model = AssetImporter.GetAtPath(modelPath) as ModelImporter;
                if (model == null)
                {
                    Debug.LogWarning("Missing environment model " + modelPath);
                    continue;
                }
                model.globalScale = 1f;
                model.useFileScale = true;
                model.importAnimation = false;
                model.addCollider = false;
                model.importNormals = ModelImporterNormals.Calculate;
                model.normalSmoothingAngle = 0f;
                model.materialImportMode = ModelImporterMaterialImportMode.None;
                model.SaveAndReimport();
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(modelPath);
                if (mesh == null)
                {
                    var assets = AssetDatabase.LoadAllAssetsAtPath(modelPath);
                    for (int a = 0; a < assets.Length; a++)
                    {
                        if (assets[a] is Mesh found)
                        {
                            mesh = found;
                            break;
                        }
                    }
                }
                if (mesh == null)
                {
                    Debug.LogWarning("No mesh in " + modelPath);
                    continue;
                }
                var mat = EnvironmentMaterial(shader, matDir, name);
                var go = new GameObject(name);
                var filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = mat;
                var box = go.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = mesh.bounds.size;
                var saved = PrefabUtility.SaveAsPrefabAsset(go, prefabDir + "/" + name + ".prefab");
                if (saved == null)
                    Debug.LogWarning("Prefab failed " + name);
                Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("STEAMBLOOD environment prefabs saved.");
        }

        static Material EnvironmentMaterial(Shader shader, string folder, string prop)
        {
            string tex = "T_DarkIron";
            float metal = 0.6f;
            float smooth = 0.4f;
            Color emission = Color.black;
            if (prop.Contains("Wood") || prop.Contains("Tree"))
            {
                tex = "T_Wood";
                metal = 0f;
                smooth = 0.25f;
            }
            else if (prop.Contains("Brass") || prop == "Gear_Large" || prop == "Pipe_Valve" || prop == "Lamp_Wall")
            {
                tex = "T_Brass";
                metal = 0.8f;
                smooth = 0.3f;
            }
            else if (prop.Contains("Copper") || prop.Contains("Pipe_Corner"))
            {
                tex = "T_Copper";
                metal = 0.7f;
                smooth = 0.35f;
            }
            else if (prop.Contains("Cyber") || prop.Contains("Door_Cyber"))
            {
                tex = "T_DarkIron";
                metal = 0.7f;
                smooth = 0.45f;
                emission = new Color(0.1f, 0.8f, 1f) * 1.5f;
            }
            else if (prop.Contains("Explosive") || prop.Contains("Shredder") || prop.Contains("Rust"))
            {
                tex = "T_Rust";
                metal = 0.3f;
                smooth = 0.25f;
                if (prop.Contains("Shredder"))
                    emission = new Color(1f, 0.35f, 0.05f) * 2f;
            }
            else if (prop.Contains("Gun") || prop == "Throne")
            {
                tex = "T_Gunmetal";
                metal = 0.9f;
                smooth = 0.5f;
            }
            else if (prop.Contains("Concrete"))
            {
                tex = "T_Concrete";
                metal = 0f;
                smooth = 0.2f;
            }
            var path = folder + "/Mat_" + prop + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/" + tex + ".png");
            if (texture != null)
            {
                mat.SetTexture("_BaseMap", texture);
                mat.SetTexture("_MainTex", texture);
            }
            mat.SetFloat("_Metallic", metal);
            mat.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
