using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Steamblood.EditorTools
{
    public static class CastSetup
    {
        static readonly string[] Names =
        {
            "Hamer",
            "SteamWorker", "GearHound", "NeonSoldier", "SparkDrone", "Discharger",
            "FeralEnemy", "FeralElite", "HybridEnemy", "AllyHybrid",
            "GiantSteam", "GiantCyber", "GiantHybrid",
            "BossKotel", "BossGenerator", "BossExecutioner", "BossAlmight",
            "Weapon_Pistol", "Weapon_SteamRifle", "Weapon_Shotgun", "Weapon_RocketLauncher",
            "Weapon_Blade", "Weapon_Knuckle"
        };

        [MenuItem("STEAMBLOOD/Check Cast Pose")]
        public static void CheckPose()
        {
            string[] names = { "Hamer", "SteamWorker", "BossKotel", "Weapon_Pistol", "SparkDrone" };
            for (int i = 0; i < names.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Blockouts/" + names[i] + ".prefab");
                if (prefab == null)
                {
                    Debug.LogWarning("missing " + names[i]);
                    continue;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var renderers = go.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0)
                {
                    Debug.Log(names[i] + " no renderers");
                    Object.DestroyImmediate(go);
                    continue;
                }
                Bounds bounds = renderers[0].bounds;
                for (int r = 1; r < renderers.Length; r++)
                    bounds.Encapsulate(renderers[r].bounds);
                int clips = 0;
                string motion = "none";
                Animator anim = null;
                var animators = go.GetComponentsInChildren<Animator>(true);
                for (int a = 0; a < animators.Length; a++)
                {
                    if (animators[a].runtimeAnimatorController != null)
                    {
                        anim = animators[a];
                        break;
                    }
                }
                if (anim != null && anim.runtimeAnimatorController is AnimatorController controller && controller.layers.Length > 0)
                {
                    var states = controller.layers[0].stateMachine.states;
                    clips = states.Length;
                    if (states.Length > 0)
                        motion = states[0].state.motion != null ? states[0].state.motion.name : "missing";
                }
                Debug.Log(names[i] + " size " + bounds.size + " anims " + animators.Length + " states " + clips + " motion " + motion);
                Object.DestroyImmediate(go);
            }
        }

        [MenuItem("STEAMBLOOD/Build Cast")]
        public static void Build()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Blockouts");
            EnsureFolder("Assets/Resources/Anim");
            PointTextures("Assets/Textures");

            int baked = 0;
            for (int i = 0; i < Names.Length; i++)
            {
                if (Bake(Names[i]))
                    baked++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Cast built " + baked + "/" + Names.Length);
        }

        static bool Bake(string name)
        {
            string fbx = "Assets/Models/Cast/" + name + ".fbx";
            if (!File.Exists(fbx))
            {
                Debug.LogWarning("Cast missing " + fbx);
                return false;
            }

            var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (importer == null)
                return false;
            importer.isReadable = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();

            var clips = TakeClips(importer, fbx);
            bool weapon = name.StartsWith("Weapon_");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (source == null)
                return false;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = name;
            Paint(instance);
            var animator = instance.GetComponent<Animator>();
            if (weapon)
            {
                if (animator != null)
                    Object.DestroyImmediate(animator);
            }
            else
            {
                if (animator == null)
                    animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = Controller(name, clips);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            string prefab = "Assets/Resources/Blockouts/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, prefab);
            Object.DestroyImmediate(instance);
            return true;
        }

        static Dictionary<string, AnimationClip> TakeClips(ModelImporter importer, string fbx)
        {
            var sources = importer.defaultClipAnimations;
            if (sources != null && sources.Length > 0)
            {
                var takes = new ModelImporterClipAnimation[sources.Length];
                for (int i = 0; i < sources.Length; i++)
                {
                    var take = sources[i];
                    string key = Key(take.name);
                    take.loopTime = key == "Idle" || key == "Walk" || key == "Run" || key == "Twitch" || key == "Rage";
                    takes[i] = take;
                }
                importer.clipAnimations = takes;
                importer.SaveAndReimport();
            }

            var found = new Dictionary<string, AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__"))
                    found[Key(clip.name)] = clip;
            }
            return found;
        }

        static string Key(string name)
        {
            int bar = name.LastIndexOf('|');
            return bar >= 0 ? name.Substring(bar + 1) : name;
        }

        static RuntimeAnimatorController Controller(string name, Dictionary<string, AnimationClip> clips)
        {
            string path = "Assets/Resources/Anim/AC_" + name + ".controller";
            var old = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (old != null)
                AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            AnimatorState idle = null;
            foreach (var pair in clips)
            {
                var state = machine.AddState(pair.Key);
                state.motion = pair.Value;
                if (pair.Key == "Idle" || (idle == null && pair.Key == "Twitch"))
                    idle = state;
            }
            if (idle != null)
                machine.defaultState = idle;
            return controller;
        }

        static void Paint(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var shared = renderers[i].sharedMaterials;
                bool changed = false;
                for (int m = 0; m < shared.Length; m++)
                {
                    var next = Match(shared[m] != null ? shared[m].name : renderers[i].name);
                    if (next != null)
                    {
                        shared[m] = next;
                        changed = true;
                    }
                }
                if (changed)
                    renderers[i].sharedMaterials = shared;
            }
        }

        static Material Match(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;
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

        static void PointTextures(string folder)
        {
            if (!Directory.Exists(folder))
                return;
            var files = Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                if (!path.StartsWith("Assets/"))
                    continue;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;
                bool dirty = false;
                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    dirty = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (dirty)
                    importer.SaveAndReimport();
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
