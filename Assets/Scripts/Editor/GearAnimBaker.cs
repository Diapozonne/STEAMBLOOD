using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Steamblood.EditorTools
{
    public static class GearAnimBaker
    {
        static readonly string[] Clips =
        {
            "Attack_Fist", "Ultimate_Fist", "SwitchChip",
            "Attack_Rocket", "Ultimate_Rocket", "Overheat",
            "Attack_Blade", "Ultimate_Blade",
            "Fire", "Reload", "Hook", "Melee"
        };

        [MenuItem("STEAMBLOOD/Bake Gear Animators")]
        public static void Bake()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Anim"))
                AssetDatabase.CreateFolder("Assets/Resources", "Anim");
            var clips = ImportOrMake();
            MakeController("AC_Gear", Clips, clips);
            MakeController("AC_Fist", new[] { "Attack_Fist", "Ultimate_Fist", "SwitchChip" }, clips);
            MakeController("AC_RocketImplant", new[] { "Attack_Rocket", "Ultimate_Rocket", "SwitchChip", "Overheat" }, clips);
            MakeController("AC_Blade", new[] { "Attack_Blade", "Ultimate_Blade" }, clips);
            MakeController("AC_Pistol", new[] { "Fire", "Reload" }, clips);
            MakeController("AC_Rifle", new[] { "Fire", "Reload", "Overheat" }, clips);
            MakeController("AC_Shotgun", new[] { "Fire", "Reload", "Hook" }, clips);
            MakeController("AC_RocketLauncher", new[] { "Fire", "Reload" }, clips);
            MakeController("AC_Melee", new[] { "Melee" }, clips);
            AssetDatabase.SaveAssets();
            Debug.Log("GearAnim baked " + clips.Count + " clips.");
        }

        static Dictionary<string, AnimationClip> ImportOrMake()
        {
            var found = new Dictionary<string, AnimationClip>();
            const string fbx = "Assets/Models/Actors/WeaponRig.fbx";
            var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (importer != null)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = true;
                var sources = importer.defaultClipAnimations;
                if (sources != null && sources.Length > 0)
                {
                    var takes = new ModelImporterClipAnimation[sources.Length];
                    for (int i = 0; i < sources.Length; i++)
                    {
                        var take = sources[i];
                        take.loopTime = false;
                        takes[i] = take;
                    }
                    importer.clipAnimations = takes;
                }
                importer.SaveAndReimport();
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
                {
                    if (asset is AnimationClip clip && !clip.name.StartsWith("__"))
                        found[Key(clip.name)] = clip;
                }
            }
            foreach (var name in Clips)
            {
                if (!found.ContainsKey(name))
                    found[name] = MakeClip(name);
            }
            return found;
        }

        static string Key(string name)
        {
            int bar = name.LastIndexOf('|');
            return bar >= 0 ? name.Substring(bar + 1) : name;
        }

        static AnimationClip MakeClip(string name)
        {
            var clip = new AnimationClip { name = name, frameRate = 24f };
            var curve = new AnimationCurve();
            int frames = 12;
            for (int i = 0; i <= frames; i++)
            {
                float t = i / 24f;
                curve.AddKey(t, Mathf.Sin(i / (float)frames * Mathf.PI) * -20f);
            }
            clip.SetCurve("", typeof(Transform), "localEulerAngles.x", curve);
            string path = "Assets/Resources/Anim/" + name + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static void MakeController(string controllerName, string[] names, Dictionary<string, AnimationClip> clips)
        {
            string path = "Assets/Resources/Anim/" + controllerName + ".controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Pose", AnimatorControllerParameterType.Trigger);
            var machine = controller.layers[0].stateMachine;
            AnimatorState idle = machine.AddState("Idle");
            machine.defaultState = idle;
            foreach (var name in names)
            {
                if (!clips.ContainsKey(name))
                    continue;
                var state = machine.AddState(name);
                state.motion = clips[name];
                var back = state.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 0.9f;
                back.duration = 0.08f;
            }
            EditorUtility.SetDirty(controller);
        }

        [MenuItem("STEAMBLOOD/Check Gear")]
        public static void Check()
        {
            int bad = 0;
            bad += Gun<Pistol>(10f, 0.3f, 24, 1.5f, 100f);
            bad += Gun<SteamRifle>(8f, 0.1f, 30, 1.6f, 80f);
            bad += Gun<ShotgunRailgun>(25f, 0.8f, 8, 1.8f, 30f);
            bad += Gun<RocketLauncher>(20f, 1f, 6, 1.8f, 40f);
            bad += Implant<FistImplant>("punchDamage", 30f, "punchWater", 10f, "heatPerPunch", 15f, "ultimateDamage", 60f);
            bad += Implant<RocketImplant>("smallDamage", 15f, "smallElectricity", 5f, "clusterDamage", 10f, "heavyDamage", 25f);
            bad += Implant<BladeImplant>("throwDamage", 20f, "throwWater", 8f, "throwRate", 0.4f, "ultimateWater", 25f);
            var melee = new GameObject("GearProbe");
            var kick = melee.AddComponent<PlayerMelee>();
            if (Mathf.Abs(kick.damage - 15f) > 0.01f || Mathf.Abs(kick.cooldown - 0.5f) > 0.01f)
                bad++;
            Object.DestroyImmediate(melee);
            var up = new GameObject("GearProbe").AddComponent<PlayerUpgrades>();
            up.damageLevel = 2;
            up.reloadLevel = 2;
            if (Mathf.Abs(up.DamageMultiplier - 1.2f) > 0.001f || Mathf.Abs(up.CooldownMultiplier - 0.8f) > 0.001f)
                bad++;
            Object.DestroyImmediate(up.gameObject);
            var chips = new GameObject("GearProbe").AddComponent<ChipSystem>();
            typeof(ChipSystem).GetMethod("BuildDefault", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(chips, null);
            if (Mathf.Abs(chips.Modify(10f, Faction.Cyber) - 15f) > 0.05f)
                bad++;
            chips.SetIndex(1);
            if (Mathf.Abs(chips.Modify(10f, Faction.Steam) - 15f) > 0.05f)
                bad++;
            chips.SetIndex(2);
            if (Mathf.Abs(chips.Modify(10f, Faction.Feral) - 15f) > 0.05f)
                bad++;
            Object.DestroyImmediate(chips.gameObject);
            Debug.Log(bad == 0 ? "GearCheck ok" : "GearCheck failed " + bad);
        }

        static int Gun<T>(float damage, float rate, int ammo, float reload, float range) where T : WeaponBase
        {
            var go = new GameObject("GearProbe");
            var gun = go.AddComponent<T>();
            Invoke(gun, "Awake");
            int bad = gun.data == null
                || Mathf.Abs(gun.data.damage - damage) > 0.05f
                || Mathf.Abs(gun.data.fireRate - rate) > 0.01f
                || gun.data.ammoMax != ammo
                || Mathf.Abs(gun.data.reloadTime - reload) > 0.05f
                || Mathf.Abs(gun.data.range - range) > 0.05f
                ? 1 : 0;
            if (bad > 0)
                Debug.LogWarning(typeof(T).Name + " data mismatch");
            Object.DestroyImmediate(go);
            return bad;
        }

        static int Implant<T>(string a, float av, string b, float bv, string c, float cv, string d, float dv) where T : ImplantBase
        {
            var go = new GameObject("GearProbe");
            var body = go.AddComponent<T>();
            Invoke(body, "Awake");
            int bad = Near(body, a, av) && Near(body, b, bv) && Near(body, c, cv) && Near(body, d, dv) ? 0 : 1;
            if (bad > 0)
                Debug.LogWarning(typeof(T).Name + " stat mismatch");
            Object.DestroyImmediate(go);
            return bad;
        }

        static bool Near(object body, string field, float expected)
        {
            var info = body.GetType().GetField(field);
            if (info == null)
                return false;
            return Mathf.Abs((float)info.GetValue(body) - expected) < 0.05f;
        }

        static void Invoke(object body, string name)
        {
            var type = body.GetType();
            while (type != null)
            {
                var method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (method != null)
                {
                    method.Invoke(body, null);
                    return;
                }
                type = type.BaseType;
            }
        }
    }
}
