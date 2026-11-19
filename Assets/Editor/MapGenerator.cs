// Положи в Assets/Editor/MapGenerator.cs
// Меню: Tools -> Generate Maps -> All Maps / Foundry / Neon Yard / Gearworks
// Строит играбельные арены из примитивов, использует текстуры из Assets/Textures/Environment
// Сцены сохраняются в Assets/Scenes/Maps, материалы в Assets/Materials/Maps.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = System.Random;

public static class MapGenerator
{
    // ----------------------------------------------------------- настройки
    const string TexDir = "Assets/Textures/Environment/";
    const string SceneDir = "Assets/Scenes/Maps";
    const string MatDir = "Assets/Materials/Maps";
    const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab"; // если есть - будет поставлен на карту
    // Шаблон: каждая карта = копия этой сцены (Player, HUD, EventSystem, пикапы остаются со всеми ссылками),
    // из копии удаляется сам уровень, и строится арена.
    const string TemplateSceneName = "Level_1_Factory";
    static readonly string[] RemoveRootNames = { "Factory", "FactoryRouteCheck" };
    static readonly string[] PickupNames = { "PickupPistol", "PickupRifle", "PickupRocket" };
    const float WallHeight = 6f;
    const float WallThickness = 2f;
    const float TileSize = 4f; // сколько метров занимает одно повторение текстуры

    class Theme
    {
        public string Name;
        public float Size;          // сторона квадратной арены
        public string Floor, Wall, Cover, Pillar, Accent, Neon;
        public int CoverCount, PillarCount, EnemySpawns;
        public int Waves = 3, BaseEnemies = 4, EnemyGrowth = 3;
        public bool CentralPlatform, Pipes, Crates;
        public Color Ambient, SunColor;
        public int Seed;
    }

    static readonly Theme[] Themes =
    {
        new Theme {
            Name = "Foundry", Size = 60, Floor = "T_FloorTiles", Wall = "T_Brick", Cover = "T_SteelPlate",
            Pillar = "T_Pillar", Accent = "T_SteamOrange", Neon = "T_NeonCyan",
            CoverCount = 16, PillarCount = 8, EnemySpawns = 8, CentralPlatform = true, Pipes = false, Crates = false,
            Ambient = new Color(0.22f, 0.2f, 0.2f), SunColor = new Color(1f, 0.85f, 0.7f), Seed = 11, Waves = 3, BaseEnemies = 4, EnemyGrowth = 3
        },
        new Theme {
            Name = "NeonYard", Size = 70, Floor = "T_Grate", Wall = "T_Gunmetal", Cover = "T_Crate",
            Pillar = "T_Concrete", Accent = "T_NeonMagenta", Neon = "T_NeonCyan",
            CoverCount = 22, PillarCount = 12, EnemySpawns = 10, CentralPlatform = false, Pipes = false, Crates = true,
            Ambient = new Color(0.1f, 0.1f, 0.18f), SunColor = new Color(0.5f, 0.6f, 1f), Seed = 23, Waves = 4, BaseEnemies = 5, EnemyGrowth = 3
        },
        new Theme {
            Name = "Gearworks", Size = 80, Floor = "T_Gunmetal", Wall = "T_Brass", Cover = "T_SteelPlate",
            Pillar = "T_Pillar", Accent = "T_SteamOrange", Neon = "T_NeonMagenta",
            CoverCount = 18, PillarCount = 16, EnemySpawns = 12, CentralPlatform = true, Pipes = true, Crates = false,
            Ambient = new Color(0.2f, 0.15f, 0.1f), SunColor = new Color(1f, 0.7f, 0.4f), Seed = 37, Waves = 5, BaseEnemies = 6, EnemyGrowth = 4
        },
    };

    // ----------------------------------------------------------- меню
    [MenuItem("Tools/Generate Maps/All Maps")]
    public static void GenerateAll()
    {
        var paths = new List<string>();
        foreach (var t in Themes) paths.Add(Build(t));
        RegisterInBuildSettings(paths);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Карты", "Готово: " + Themes.Length + " карт в " + SceneDir, "OK");
    }

    [MenuItem("Tools/Generate Maps/Foundry")] static void MenuFoundry() => Single(0);
    [MenuItem("Tools/Generate Maps/Neon Yard")] static void MenuNeon() => Single(1);
    [MenuItem("Tools/Generate Maps/Gearworks")] static void MenuGear() => Single(2);

    static void Single(int i)
    {
        string p = Build(Themes[i]);
        RegisterInBuildSettings(new List<string> { p });
        AssetDatabase.Refresh();
    }

    // ----------------------------------------------------------- сборка карты
    static string Build(Theme t)
    {
        EnsureFolder(SceneDir);
        EnsureFolder(MatDir);

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
        // закрываем текущую сцену (иначе нельзя перезаписать открытую карту)
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        string path = SceneDir + "/Map_" + t.Name + ".unity";
        string template = FindTemplate();
        var enemyPrefabs = FindProjectEnemyPrefabs();
        if (template != null)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CopyAsset(template, path);
            AssetDatabase.Refresh();
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var toRemove = scene.GetRootGameObjects().Where(g => Array.IndexOf(RemoveRootNames, g.name) >= 0).ToList();
            // враги могли лежать внутри удаляемого уровня - перед удалением сохраняем их как префабы
            if (enemyPrefabs.Count == 0) enemyPrefabs = ExtractEnemyPrefabs(toRemove);
            foreach (var go in toRemove) UnityEngine.Object.DestroyImmediate(go);
        }
        else
        {
            Debug.LogWarning("[MapGenerator] Сцена-шаблон " + TemplateSceneName + " не найдена - строю карту с нуля.");
        }
        var rng = new Random(t.Seed);

        var root = new GameObject("Map_" + t.Name);
        var geo = Child(root, "Geometry");
        var coverRoot = Child(root, "Cover");
        var propsRoot = Child(root, "Props");
        var lightsRoot = Child(root, "Lights");
        var spawnsRoot = Child(root, "EnemySpawns");

        float half = t.Size / 2f;

        // пол
        Box(geo, "Floor", new Vector3(0, -0.5f, 0), new Vector3(t.Size, 1f, t.Size), t.Floor);

        // внешние стены
        float wl = t.Size + WallThickness * 2f;
        float wy = WallHeight / 2f;
        Box(geo, "Wall_N", new Vector3(0, wy, half + WallThickness / 2f), new Vector3(wl, WallHeight, WallThickness), t.Wall);
        Box(geo, "Wall_S", new Vector3(0, wy, -half - WallThickness / 2f), new Vector3(wl, WallHeight, WallThickness), t.Wall);
        Box(geo, "Wall_E", new Vector3(half + WallThickness / 2f, wy, 0), new Vector3(WallThickness, WallHeight, t.Size), t.Wall);
        Box(geo, "Wall_W", new Vector3(-half - WallThickness / 2f, wy, 0), new Vector3(WallThickness, WallHeight, t.Size), t.Wall);

        // акцентная полоса по периметру (неон)
        float stripY = 3f;
        // отступ от стены 0.15 м, иначе на расстоянии полосы мерцают (z-fighting)
        Strip(propsRoot, "Neon_N", new Vector3(0, stripY, half - 0.2f), new Vector3(t.Size - 0.5f, 0.25f, 0.1f), t.Neon);
        Strip(propsRoot, "Neon_S", new Vector3(0, stripY, -half + 0.2f), new Vector3(t.Size - 0.5f, 0.25f, 0.1f), t.Neon);
        Strip(propsRoot, "Neon_E", new Vector3(half - 0.2f, stripY, 0), new Vector3(0.1f, 0.25f, t.Size - 0.5f), t.Neon);
        Strip(propsRoot, "Neon_W", new Vector3(-half + 0.2f, stripY, 0), new Vector3(0.1f, 0.25f, t.Size - 0.5f), t.Neon);

        var occupied = new List<Rect>();
        // зона старта игрока и центр держим свободными
        Reserve(occupied, new Vector2(0, -half + 8f), 7f);
        Reserve(occupied, new Vector2(0, half - 8f), 6f); // место под портал

        // центральная платформа с четырьмя пандусами
        if (t.CentralPlatform)
        {
            float ps = 12f, ph = 1.5f;
            Box(coverRoot, "CenterPlatform", new Vector3(0, ph / 2f, 0), new Vector3(ps, ph, ps), "T_Hazard");
            float rampLen = 7f;
            float ang = Mathf.Atan2(ph, rampLen) * Mathf.Rad2Deg;
            float hyp = Mathf.Sqrt(rampLen * rampLen + ph * ph);
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f;
                Vector3 dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Vector3 pos = dir * (ps / 2f + rampLen / 2f) + Vector3.up * ph / 2f;
                var r = Box(coverRoot, "Ramp_" + i, pos, new Vector3(5f, 0.3f, hyp), "T_Hazard");
                r.transform.rotation = Quaternion.Euler(-ang, yaw, 0);
            }
            Reserve(occupied, Vector2.zero, ps / 2f + rampLen + 1.5f);
        }

        // колонны кольцом
        float ringR = half * 0.62f;
        for (int i = 0; i < t.PillarCount; i++)
        {
            float a = i / (float)t.PillarCount * Mathf.PI * 2f + 0.2f;
            var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ringR;
            if (Overlaps(occupied, p, 2.5f)) continue;
            Cyl(coverRoot, "Pillar_" + i, new Vector3(p.x, WallHeight / 2f, p.y), 1.6f, WallHeight, t.Pillar);
            Strip(propsRoot, "PillarRing_" + i, new Vector3(p.x, 0.15f, p.y), new Vector3(2f, 0.1f, 2f), t.Neon);
            Reserve(occupied, p, 2.5f);
        }

        // укрытия
        int placed = 0, tries = 0;
        while (placed < t.CoverCount && tries++ < 600)
        {
            float w = Range(rng, 2.5f, 5f), d = Range(rng, 1.2f, 3f), h = Range(rng, 1.4f, 2.6f);
            var p = new Vector2(Range(rng, -half + 6, half - 6), Range(rng, -half + 6, half - 6));
            float r = Mathf.Max(w, d) * 0.75f + 1.5f;
            if (Overlaps(occupied, p, r)) continue;
            var go = Box(coverRoot, "Cover_" + placed, new Vector3(p.x, h / 2f, p.y), new Vector3(w, h, d), t.Cover);
            go.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 180f, 0);
            Reserve(occupied, p, r);
            placed++;
        }

        // ящики стопками (двор)
        if (t.Crates)
        {
            for (int i = 0; i < 10; i++)
            {
                var p = new Vector2(Range(rng, -half + 5, half - 5), Range(rng, -half + 5, half - 5));
                if (Overlaps(occupied, p, 3f)) continue;
                int stack = rng.Next(1, 4);
                for (int s = 0; s < stack; s++)
                    Box(propsRoot, "Crate_" + i + "_" + s, new Vector3(p.x, 0.75f + s * 1.5f, p.y), new Vector3(1.5f, 1.5f, 1.5f), "T_Crate")
                        .transform.rotation = Quaternion.Euler(0, s * 12f, 0);
                Reserve(occupied, p, 3f);
            }
        }

        // трубы под потолком / вдоль стен
        if (t.Pipes)
        {
            for (int i = 0; i < 4; i++)
            {
                float off = -half + 10f + i * (t.Size - 20f) / 3f;
                // горизонтальные трубы под потолком вдоль северной стены (длина 12 м)
                var pipe = Cyl(propsRoot, "Pipe_" + i, new Vector3(off, 4.5f, half - 1.2f), 0.8f, 12f, "T_Pipe");
                pipe.transform.rotation = Quaternion.Euler(0, 0, 90f);
            }
        }

        // точки спавна врагов по периметру
        for (int i = 0; i < t.EnemySpawns; i++)
        {
            float a = i / (float)t.EnemySpawns * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            // проецируем на квадрат
            float k = half - 3f;
            float m = Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.z));
            Vector3 pos = dir / m * k;
            var sp = new GameObject("EnemySpawn_" + i);
            sp.transform.SetParent(spawnsRoot.transform, false);
            sp.transform.position = new Vector3(pos.x, 0.1f, pos.z);
            sp.transform.LookAt(new Vector3(0, 0.1f, 0));
        }

        // старт игрока
        var start = new GameObject("PlayerStart");
        start.transform.SetParent(root.transform, false);
        start.transform.position = new Vector3(0, 0.1f, -half + 8f);
        start.transform.rotation = Quaternion.identity;
        TryPlacePlayer(start.transform);

        // освещение
        BuildLighting(t, lightsRoot, half);

        // всё статичное для запекания навмеша
        foreach (var tr in geo.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = true;
        foreach (var tr in coverRoot.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = true;

        // портал на следующую арену + волны врагов
        var portal = MakePortal(propsRoot, t, new Vector3(0, 0.06f, half - 8f));
        int idx = Array.IndexOf(Themes, t);
        string nextScene = "Map_" + Themes[(idx + 1) % Themes.Length].Name;
        SetupWaves(t, root, spawnsRoot, portal, enemyPrefabs, nextScene);

        TryBuildNavMesh(root, SceneDir + "/Map_" + t.Name + "_NavMesh.asset");

        EditorSceneManager.SaveScene(scene, path);
        Debug.Log("[MapGenerator] Карта создана: " + path);
        return path;
    }

    // ----------------------------------------------------------- свет
    static void BuildLighting(Theme t, GameObject lightsRoot, float half)
    {
        bool hasSun = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
            .Any(x => x.type == LightType.Directional);
        if (!hasSun)
        {
            var sun = new GameObject("Directional Light");
            sun.transform.SetParent(lightsRoot.transform, false);
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0);
            var l = sun.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = t.SunColor;
            l.intensity = 0.9f;
            l.shadows = LightShadows.Soft;
            RenderSettings.sun = l;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = t.Ambient;

        Color neonCol = t.Neon.Contains("Magenta") ? new Color(1f, 0.2f, 0.8f) : new Color(0.2f, 0.9f, 1f);
        // 4 слабых света: у URP по умолчанию не больше 4 дополнительных источников на объект,
        // а на огромный пол они иначе дают резкие цветные пятна
        float o = half * 0.5f;
        Vector3[] pts = { new Vector3(o, 5, o), new Vector3(-o, 5, o), new Vector3(o, 5, -o), new Vector3(-o, 5, -o) };
        for (int i = 0; i < pts.Length; i++)
        {
            var go = new GameObject("PointLight_" + i);
            go.transform.SetParent(lightsRoot.transform, false);
            go.transform.position = pts[i];
            var pl = go.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = neonCol;
            pl.range = half * 0.7f;
            pl.intensity = 1.2f;
        }
    }

    // ----------------------------------------------------------- навмеш (если установлен пакет AI Navigation)
    static void TryBuildNavMesh(GameObject root, string navAssetPath)
    {
        var type = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
        if (type == null)
        {
            Debug.LogWarning("[MapGenerator] Пакет AI Navigation не найден. Window -> Package Manager -> AI Navigation, " +
                             "затем добавь NavMeshSurface на Map_* и нажми Bake.");
            return;
        }
        var surface = root.AddComponent(type);
        // собираем геометрию только из детей Map_* (без модели игрока): CollectObjects.Children = 2
        var prop = type.GetProperty("collectObjects");
        if (prop != null) prop.SetValue(surface, Enum.ToObject(prop.PropertyType, 2));
        var build = type.GetMethod("BuildNavMesh");
        build?.Invoke(surface, null);

        // Без этого навмеш живёт только в памяти: после сохранения сцены он пропадёт, а в билде враги не смогут ходить
        var dataProp = type.GetProperty("navMeshData");
        var data = dataProp != null ? dataProp.GetValue(surface) as UnityEngine.Object : null;
        if (data != null)
        {
            AssetDatabase.DeleteAsset(navAssetPath);
            AssetDatabase.CreateAsset(data, navAssetPath);
        }
        else
        {
            Debug.LogWarning("[MapGenerator] NavMesh не запёкся (нет геометрии?).");
        }
    }

    // ----------------------------------------------------------- игрок
    // ----------------------------------------------------------- враги, портал, волны
    static readonly string[] EnemyBlacklist =
        { "spawn", "bullet", "projectile", "rocket", "ragdoll", "corpse", "fx", "effect", "pickup", "drop", "zone", "trigger", "route", "path", "wave", "manager" };

    static bool IsEnemyName(string n)
    {
        n = n.ToLowerInvariant();
        if (!(n.Contains("enemy") || n.Contains("враг"))) return false;
        return !EnemyBlacklist.Any(b => n.Contains(b));
    }

    // префабы врагов, которые уже лежат в проекте
    static List<GameObject> FindProjectEnemyPrefabs()
    {
        var list = new List<GameObject>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (!IsEnemyName(Path.GetFileNameWithoutExtension(p))) continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (go != null && go.GetComponentInChildren<Renderer>(true) != null) list.Add(go);
        }
        return list;
    }

    // враги, стоявшие в сцене внутри удаляемого уровня -> сохраняем как префабы в Assets/Prefabs/Enemies
    static List<GameObject> ExtractEnemyPrefabs(List<GameObject> roots)
    {
        var result = new List<GameObject>();
        var seen = new HashSet<string>();
        EnsureFolder("Assets/Prefabs/Enemies");
        foreach (var r in roots)
        {
            foreach (var tr in r.GetComponentsInChildren<Transform>(true))
            {
                if (!IsEnemyName(tr.name) || tr.GetComponentInChildren<Renderer>(true) == null) continue;
                bool nested = false; // берём только верхний объект врага, а не его части
                for (var p = tr.parent; p != null; p = p.parent)
                    if (IsEnemyName(p.name)) { nested = true; break; }
                if (nested) continue;

                string baseName = System.Text.RegularExpressions.Regex.Replace(tr.name, @"[\s_]*(\(\d+\)|\d+)$", "").Trim();
                if (baseName.Length == 0) baseName = "Enemy";
                if (!seen.Add(baseName)) continue;

                string pp = "Assets/Prefabs/Enemies/" + baseName + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pp);
                if (prefab == null) prefab = PrefabUtility.SaveAsPrefabAsset(tr.gameObject, pp);
                if (prefab != null) result.Add(prefab);
            }
        }
        if (result.Count > 0) Debug.Log("[MapGenerator] Сохранено префабов врагов: " + result.Count + " (Assets/Prefabs/Enemies)");
        return result;
    }

    static Type FindType(string name)
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type tp = null;
            try { tp = a.GetTypes().FirstOrDefault(x => x.Name == name); } catch { }
            if (tp != null) return tp;
        }
        return null;
    }

    // светящийся диск + столб; по умолчанию выключен, MapWaveSpawner включит после последней волны
    static GameObject MakePortal(GameObject parent, Theme t, Vector3 pos)
    {
        var p = new GameObject("ExitPortal");
        p.transform.SetParent(parent.transform, false);
        p.transform.position = pos;

        var disc = Cyl(p, "Disc", pos, 4f, 0.1f, "T_Portal");
        UnityEngine.Object.DestroyImmediate(disc.GetComponent<Collider>());
        var beam = Cyl(p, "Beam", pos + Vector3.up * 3f, 1f, 6f, t.Accent);
        UnityEngine.Object.DestroyImmediate(beam.GetComponent<Collider>());

        var lg = new GameObject("PortalLight");
        lg.transform.SetParent(p.transform, false);
        lg.transform.position = pos + Vector3.up * 2f;
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.3f, 0.9f, 1f);
        l.range = 12f;
        l.intensity = 2f;

        p.SetActive(false);
        return p;
    }

    static void SetupWaves(Theme t, GameObject root, GameObject spawnsRoot, GameObject portal, List<GameObject> enemies, string nextScene)
    {
        var type = FindType("MapWaveSpawner");
        if (type == null)
        {
            Debug.LogWarning("[MapGenerator] Нет скрипта MapWaveSpawner. Положи MapWaveSpawner.cs в Assets/Scripts и запусти генерацию заново.");
            return;
        }
        var comp = root.AddComponent(type);
        var so = new SerializedObject(comp);

        var pts = spawnsRoot.GetComponentsInChildren<Transform>().Where(x => x != spawnsRoot.transform).ToArray();
        var sp = so.FindProperty("spawnPoints");
        sp.arraySize = pts.Length;
        for (int i = 0; i < pts.Length; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = pts[i];

        var ep = so.FindProperty("enemyPrefabs");
        ep.arraySize = enemies.Count;
        for (int i = 0; i < enemies.Count; i++) ep.GetArrayElementAtIndex(i).objectReferenceValue = enemies[i];

        so.FindProperty("portal").objectReferenceValue = portal;
        so.FindProperty("nextSceneName").stringValue = nextScene;
        so.FindProperty("waves").intValue = t.Waves;
        so.FindProperty("baseEnemies").intValue = t.BaseEnemies;
        so.FindProperty("enemyGrowth").intValue = t.EnemyGrowth;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (enemies.Count == 0)
            Debug.LogWarning("[MapGenerator] Врагов не нашли (нет префабов с 'Enemy' в имени и в уровне). " +
                             "Перетащи префабы врагов в Map_*/MapWaveSpawner -> Enemy Prefabs.");
    }

    static string FindTemplate()
    {
        var guids = AssetDatabase.FindAssets(TemplateSceneName + " t:Scene");
        foreach (var g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == TemplateSceneName && !p.StartsWith(SceneDir)) return p;
        }
        return null;
    }

    static void TryPlacePlayer(Transform start)
    {
        // игрок уже есть в сцене (скопирован из шаблона) - просто переставляем на PlayerStart
        GameObject player = null;
        var roots = SceneManager.GetActiveScene().GetRootGameObjects();
        foreach (var r in roots) if (r.name == "Player") player = r;
        if (player != null)
        {
            player.transform.position = start.position + Vector3.up * 0.08f;
            player.transform.rotation = start.rotation;
            // пикапы кладём рядом со стартом
            Vector3[] offs = { new Vector3(-3, 0.5f, 4), new Vector3(0, 0.5f, 5), new Vector3(3, 0.5f, 4) };
            for (int i = 0; i < PickupNames.Length; i++)
                foreach (var r in roots)
                    if (r.name == PickupNames[i]) r.transform.position = start.position + offs[i];
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefab == null)
        {
            // Игрока нет - ставим запасную камеру, чтобы сцена не была чёрной ("No cameras rendering")
            var camGo = new GameObject("Main Camera (fallback)");
            camGo.tag = "MainCamera";
            camGo.transform.position = start.position + new Vector3(0, 1.7f, 0);
            camGo.transform.rotation = start.rotation;
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            Debug.LogWarning("[MapGenerator] Префаб игрока не найден по пути " + PlayerPrefabPath +
                             ". Добавлена запасная камера. Перетащи свой Player в сцену на PlayerStart " +
                             "(и удали Main Camera (fallback)), либо поправь PlayerPrefabPath.");
            return;
        }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.transform.position = start.position + Vector3.up * 0.1f;
        inst.transform.rotation = start.rotation;
    }

    // ----------------------------------------------------------- примитивы
    static GameObject Child(GameObject parent, string name)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent.transform, false);
        return g;
    }

    static GameObject Box(GameObject parent, string name, Vector3 pos, Vector3 scale, string tex)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent.transform, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = GetMaterial(tex, scale.x, Mathf.Max(scale.y, scale.z));
        return g;
    }

    // тонкая светящаяся полоса без коллайдера
    static GameObject Strip(GameObject parent, string name, Vector3 pos, Vector3 scale, string tex)
    {
        var g = Box(parent, name, pos, scale, tex);
        UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static GameObject Cyl(GameObject parent, string name, Vector3 pos, float diameter, float height, string tex)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name;
        g.transform.SetParent(parent.transform, false);
        g.transform.position = pos;
        g.transform.localScale = new Vector3(diameter, height / 2f, diameter);
        g.GetComponent<Renderer>().sharedMaterial = GetMaterial(tex, diameter * 3f, height);
        return g;
    }

    // ----------------------------------------------------------- материалы
    static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

    static Material GetMaterial(string texName, float sizeU, float sizeV)
    {
        int tu = Mathf.Max(1, Mathf.RoundToInt(sizeU / TileSize));
        int tv = Mathf.Max(1, Mathf.RoundToInt(sizeV / TileSize));
        if (texName.Contains("Portal")) { tu = 1; tv = 1; } // рисунок портала занимает всю крышку диска
        string key = texName + "_" + tu + "x" + tv;
        if (MatCache.TryGetValue(key, out var cached) && cached != null) return cached;

        string path = MatDir + "/M_" + key + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + texName + ".png");
            if (tex != null)
            {
                mat.mainTexture = tex;
                mat.mainTextureScale = new Vector2(tu, tv);
            }
            else
            {
                mat.color = Color.gray;
                Debug.LogWarning("[MapGenerator] Нет текстуры " + TexDir + texName + ".png - серый материал");
            }

            if (texName.Contains("Neon") || texName.Contains("Steam") || texName.Contains("Portal"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                var em = texName.Contains("Green") ? new Color(0.3f, 1f, 0.2f)
                         : texName.Contains("Neon") || texName.Contains("Portal") ? (texName.Contains("Magenta") ? new Color(1f, 0.2f, 0.8f) : new Color(0.2f, 0.9f, 1f))
                                                  : new Color(1f, 0.5f, 0.1f);
                mat.SetColor("_EmissionColor", em * 2f);
                if (tex != null) mat.SetTexture("_EmissionMap", tex);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", IsDull(texName) ? 0.1f : 0.45f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", IsDull(texName) ? 0f : 0.6f);

            AssetDatabase.CreateAsset(mat, path);
        }
        MatCache[key] = mat;
        return mat;
    }

    // ----------------------------------------------------------- вспомогательное
    // неметаллические материалы: матовые, без металлического блеска
    static bool IsDull(string n) =>
        n.Contains("Concrete") || n.Contains("Wood") || n.Contains("Crate") || n.Contains("Brick") ||
        n.Contains("FloorTiles") || n.Contains("Pillar") || n.Contains("Hazard");

    static float Range(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

    static void Reserve(List<Rect> list, Vector2 c, float r) => list.Add(new Rect(c.x - r, c.y - r, r * 2f, r * 2f));

    static bool Overlaps(List<Rect> list, Vector2 c, float r)
    {
        var rect = new Rect(c.x - r, c.y - r, r * 2f, r * 2f);
        return list.Any(x => x.Overlaps(rect));
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    static void RegisterInBuildSettings(List<string> paths)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        foreach (var p in paths)
        {
            if (string.IsNullOrEmpty(p)) continue;
            if (scenes.Any(s => s.path == p)) continue;
            scenes.Add(new EditorBuildSettingsScene(p, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
