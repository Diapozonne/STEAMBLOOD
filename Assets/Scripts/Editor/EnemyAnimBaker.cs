using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Steamblood.EditorTools
{
    public static class EnemyAnimBaker
    {
        struct Cast
        {
            public string Type;
            public string Idle;
            public string[] Clips;
        }

        static readonly Cast[] Roster =
        {
            new Cast { Type = "SteamWorker", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Attack", "Death" } },
            new Cast { Type = "GearHound", Idle = "Idle", Clips = new[] { "Idle", "Run", "Jump", "Attack", "Death" } },
            new Cast { Type = "NeonSoldier", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Shoot", "Death" } },
            new Cast { Type = "SparkDrone", Idle = "Idle", Clips = new[] { "Idle", "Shoot", "Death" } },
            new Cast { Type = "Discharger", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Attack", "Death" } },
            new Cast { Type = "FeralEnemy", Idle = "Twitch", Clips = new[] { "Idle", "Twitch", "Attack", "Death" } },
            new Cast { Type = "FeralElite", Idle = "Twitch", Clips = new[] { "Idle", "Twitch", "Attack", "Death" } },
            new Cast { Type = "HybridEnemy", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Shoot", "Attack", "Death" } },
            new Cast { Type = "GiantAutomaton", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Attack", "Stomp", "Laser", "Death" } },
            new Cast { Type = "SteamAutomaton", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Stomp", "Death" } },
            new Cast { Type = "CyberAutomaton", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Laser", "Stomp", "Death" } },
            new Cast { Type = "HybridAutomaton", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Attack", "Stomp", "Laser", "Death" } },
            new Cast { Type = "AllyHybrid", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Shoot", "Death" } },
            new Cast { Type = "BossKotel", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Attack", "PhaseChange", "Death" } },
            new Cast { Type = "BossGenerator", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Shoot", "Summon", "PhaseChange", "Death" } },
            new Cast { Type = "BossExecutioner", Idle = "Idle", Clips = new[] { "Idle", "Walk", "Attack", "Hook", "Grab", "PhaseChange", "Death" } },
            new Cast { Type = "BossAlmight", Idle = "Idle", Clips = new[] { "Idle", "PhaseChange", "Attack", "Laser", "Summon", "Death" } },
        };

        [MenuItem("STEAMBLOOD/Bake Enemy Animators")]
        public static void Bake()
        {
            EnsureFolder("Assets/Animations");
            EnsureFolder("Assets/Animations/Enemies");
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Anim");

            var imported = ImportRigClips();
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var cast in Roster)
            {
                foreach (var name in cast.Clips)
                {
                    if (clips.ContainsKey(name))
                        continue;
                    if (imported.TryGetValue(name, out var rigClip))
                        clips[name] = rigClip;
                    else
                        clips[name] = MakeClip(name);
                }
            }

            foreach (var cast in Roster)
                MakeController(cast, clips);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            int fromRig = 0;
            foreach (var pair in clips)
            {
                if (imported.ContainsKey(pair.Key))
                    fromRig++;
            }
            Debug.Log("EnemyAnim baked " + Roster.Length + " controllers, " + clips.Count + " clips, rig " + fromRig + ".");
        }

        static Dictionary<string, AnimationClip> ImportRigClips()
        {
            var found = new Dictionary<string, AnimationClip>();
            const string fbx = "Assets/Models/Actors/EnemyRig.fbx";
            var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (importer == null)
                return found;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            var sources = importer.defaultClipAnimations;
            if (sources != null && sources.Length > 0)
            {
                var takes = new ModelImporterClipAnimation[sources.Length];
                for (int i = 0; i < sources.Length; i++)
                {
                var take = sources[i];
                string key = ClipKey(take.name);
                bool loop = key == "Idle" || key == "Walk" || key == "Run" || key == "Twitch";
                    take.loopTime = loop;
                    takes[i] = take;
                }
                importer.clipAnimations = takes;
            }
            importer.SaveAndReimport();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__"))
                    found[ClipKey(clip.name)] = clip;
            }
            return found;
        }

        static string ClipKey(string name)
        {
            int bar = name.LastIndexOf('|');
            return bar >= 0 ? name.Substring(bar + 1) : name;
        }

        static AnimationClip MakeClip(string name)
        {
            bool loop = name == "Idle" || name == "Walk" || name == "Run" || name == "Twitch";
            float length = name == "Death" || name == "PhaseChange" ? 0.92f : loop ? 1f : 0.5f;
            var clip = new AnimationClip { name = name, frameRate = 24f };
            int frames = Mathf.Max(1, Mathf.RoundToInt(length * 24f));
            var y = new AnimationCurve();
            var pitch = new AnimationCurve();
            for (int i = 0; i <= frames; i++)
            {
                float t = i / 24f;
                float u = length <= 0f ? 0f : t / length;
                Sample(name, u, out float dy, out float dp);
                y.AddKey(t, dy);
                pitch.AddKey(t, dp);
            }
            clip.SetCurve("", typeof(Transform), "localPosition.y", y);
            clip.SetCurve("", typeof(Transform), "localEulerAngles.x", pitch);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            string path = "Assets/Animations/Enemies/" + name + ".anim";
            var old = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (old != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static void Sample(string name, float u, out float y, out float pitch)
        {
            float s = Mathf.Sin(u * Mathf.PI * 2f);
            float swing = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
            y = 0f;
            pitch = 0f;
            switch (name)
            {
                case "Idle":
                    y = s * 0.03f;
                    break;
                case "Walk":
                    y = Mathf.Abs(s) * 0.06f;
                    pitch = 6f;
                    break;
                case "Run":
                    y = Mathf.Abs(s) * 0.1f;
                    pitch = 14f;
                    break;
                case "Jump":
                    y = 0.16f;
                    pitch = -22f;
                    break;
                case "Attack":
                    pitch = -30f * swing;
                    break;
                case "Shoot":
                    pitch = -12f * swing;
                    y = -0.02f * swing;
                    break;
                case "Death":
                    y = -0.35f * u;
                    pitch = 80f * u;
                    break;
                case "Twitch":
                    y = Mathf.Sin(u * Mathf.PI * 8f) * 0.04f;
                    pitch = Mathf.Sin(u * Mathf.PI * 6f) * 8f;
                    break;
                case "Stomp":
                    y = -0.12f * swing;
                    pitch = 22f * swing;
                    break;
                case "Laser":
                    pitch = -14f;
                    break;
                case "Hook":
                    pitch = 10f * swing;
                    break;
                case "Grab":
                    pitch = 20f * swing;
                    y = 0.04f * swing;
                    break;
                case "Summon":
                    y = 0.1f * swing;
                    pitch = -10f * swing;
                    break;
                case "PhaseChange":
                    y = Mathf.Sin(u * Mathf.PI * 8f) * 0.05f;
                    pitch = Mathf.Sin(u * Mathf.PI * 6f) * 6f;
                    break;
            }
        }

        static void MakeController(Cast cast, Dictionary<string, AnimationClip> clips)
        {
            string path = "Assets/Resources/Anim/AC_" + cast.Type + ".controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Action", AnimatorControllerParameterType.Int);
            var machine = controller.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();
            foreach (var name in cast.Clips)
            {
                var state = machine.AddState(name);
                state.motion = clips[name];
                states[name] = state;
            }
            machine.defaultState = states[cast.Idle];

            string move = null;
            foreach (var name in cast.Clips)
            {
                if (name == "Run")
                    move = "Run";
                else if (name == "Walk" && move == null)
                    move = "Walk";
            }
            if (move != null && states.ContainsKey(cast.Idle) && cast.Idle != move)
            {
                var go = states[cast.Idle].AddTransition(states[move]);
                go.hasExitTime = false;
                go.duration = 0.1f;
                go.AddCondition(AnimatorConditionMode.Greater, 0.4f, "Speed");
                var back = states[move].AddTransition(states[cast.Idle]);
                back.hasExitTime = false;
                back.duration = 0.1f;
                back.AddCondition(AnimatorConditionMode.Less, 0.4f, "Speed");
            }

            var death = machine.AddAnyStateTransition(states["Death"]);
            death.hasExitTime = false;
            death.duration = 0.05f;
            death.canTransitionToSelf = false;
            death.AddCondition(AnimatorConditionMode.If, 0f, "Dead");

            var revive = states["Death"].AddTransition(states[cast.Idle]);
            revive.hasExitTime = false;
            revive.duration = 0.05f;
            revive.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");

            foreach (var name in cast.Clips)
            {
                int action = EnemyAnimatorLink.ActionOf(name);
                if (action == 0)
                    continue;
                var enter = machine.AddAnyStateTransition(states[name]);
                enter.hasExitTime = false;
                enter.duration = 0.08f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.Equals, action, "Action");
                enter.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
                var exit = states[name].AddTransition(states[cast.Idle]);
                exit.hasExitTime = true;
                exit.exitTime = 0.85f;
                exit.duration = 0.08f;
                exit.AddCondition(AnimatorConditionMode.Equals, 0, "Action");
            }

            EditorUtility.SetDirty(controller);
        }

        [MenuItem("STEAMBLOOD/Check Enemy Roster")]
        public static void CheckRoster()
        {
            int bad = 0;
            if (LevelScale.For("Level_1_Factory") != 1 || LevelScale.For("Prototype") != 1)
                bad++;
            if (Mathf.Abs(LevelScale.HealthMul("Level_2_Slums") - 1.1f) > 0.001f)
                bad++;
            if (Mathf.Abs(LevelScale.DamageMul("Level_2_Slums") - 1.05f) > 0.001f)
                bad++;
            if (Mathf.Abs(LevelScale.HealthMul("Level_3_Fortress") - 1.2f) > 0.001f)
                bad++;
            if (Mathf.Abs(LevelScale.DamageMul("Level_3_Fortress") - 1.1f) > 0.001f)
                bad++;
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            float hp = LevelScale.HealthMul(scene);
            float dmg = LevelScale.DamageMul(scene);
            bad += Probe<SteamWorker>(70f * hp, 12f * dmg, 3.5f, 0.2f);
            bad += Probe<GearHound>(25f * hp, 6f * dmg, 8f, 0f);
            bad += Probe<NeonSoldier>(60f * hp, 10f * dmg, 4.5f, 0.4f);
            bad += Probe<SparkDrone>(20f * hp, 6f * dmg, 7f, 0.6f);
            bad += Probe<Discharger>(55f * hp, 18f * dmg, 4f, 0.3f);
            bad += Probe<FeralEnemy>(35f * hp, 6f * dmg, 2f, 0f);
            bad += Probe<FeralElite>(60f * hp, 10f * dmg, 3f, 0f);
            bad += Probe<HybridEnemy>(90f * hp, 10f * dmg, 5f, 0.5f);
            bad += Probe<SteamAutomaton>(280f * hp, 18f * dmg, 2f, 0f);
            bad += Probe<CyberAutomaton>(280f * hp, 18f * dmg, 2f, 0f);
            bad += Probe<HybridAutomaton>(380f * hp, 20f * dmg, 2f, 0f);
            bad += Probe<BossKotel>(450f, 20f, 2f, 0f);
            bad += Probe<BossGenerator>(380f, 12f, 3f, 0f);
            bad += Probe<BossExecutioner>(700f, 26f, 4f, 0f);
            bad += Probe<BossAlmight>(1400f, 13f, 3f, 0f);
            var ally = new GameObject("RosterProbe");
            var friend = ally.AddComponent<AllyHybrid>();
            if (Mathf.Abs(friend.maxHealth - 150f) > 0.1f)
                bad++;
            Object.DestroyImmediate(ally);
            Debug.Log(bad == 0
                ? "EnemyRoster ok scene " + scene + " hpMul " + hp + " dmgMul " + dmg + " hurt " + EnemyBase.PlayerHurtScale
                : "EnemyRoster failed " + bad + " scene " + scene);
        }

        static int Probe<T>(float health, float damage, float speed, float dodge) where T : EnemyBase
        {
            var go = new GameObject("RosterProbe");
            var body = go.AddComponent<T>();
            InvokeLifecycle(body, "Awake");
            InvokeLifecycle(body, "Start");
            int bad = 0;
            if (Mathf.Abs(body.maxHealth - health) > 0.6f)
                bad++;
            if (Mathf.Abs(body.damage - damage) > 0.6f)
                bad++;
            if (Mathf.Abs(body.moveSpeed - speed) > 0.05f)
                bad++;
            if (Mathf.Abs(body.dodgeChance - dodge) > 0.01f)
                bad++;
            if (bad > 0)
                Debug.LogWarning(typeof(T).Name + " hp " + body.maxHealth + " dmg " + body.damage + " spd " + body.moveSpeed + " dodge " + body.dodgeChance);
            Object.DestroyImmediate(go);
            return bad > 0 ? 1 : 0;
        }

        static void InvokeLifecycle(object body, string name)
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
