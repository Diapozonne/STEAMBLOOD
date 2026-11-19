using System.Collections.Generic;
using Steamblood;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Steamblood.EditorTools
{
    public static class FactoryLevelBuilder
    {
        const string ScenePath = "Assets/Scenes/Level_1_Factory.unity";

        [MenuItem("STEAMBLOOD/Build Level 1 Factory")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Выйди из Play Mode перед сборкой завода.");
                return;
            }

            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !string.IsNullOrEmpty(active.path))
                EditorSceneManager.SaveScene(active);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var brass = LoadMat("Assets/Materials/Blockouts/Mat_Brass.mat");
            var copper = LoadMat("Assets/Materials/Blockouts/Mat_Copper.mat");
            var iron = LoadMat("Assets/Materials/Blockouts/Mat_DarkIron.mat");
            var steam = LoadMat("Assets/Materials/Blockouts/Mat_SteamOrange.mat");
            var neon = LoadMat("Assets/Materials/Blockouts/Mat_NeonCyan.mat");

            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.07f, 0.04f, 0.03f);
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.035f, 0.025f);

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.useColorTemperature = true;
            sun.colorTemperature = 3200f;
            sun.color = Color.white;
            sun.intensity = 0.95f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            RenderSettings.sun = sun;

            var root = new GameObject("Factory").transform;
            Box(root, "Floor", new Vector3(0f, -0.5f, 82f), new Vector3(56f, 1f, 172f), iron);

            Hall(root, "Start", 0f, 12f, 10f, 6f, brass, copper, iron);
            Hall(root, "Corridor", 12f, 40f, 8f, 6f, brass, copper, iron);
            Hall(root, "Blockpost", 40f, 55f, 15f, 7f, copper, brass, iron);
            Hall(root, "Combat1", 55f, 80f, 40f, 16f, brass, iron, iron);
            Hall(root, "Memory", 80f, 95f, 15f, 7f, copper, brass, iron);
            Hall(root, "Combat2", 95f, 125f, 30f, 18f, brass, copper, iron);
            Hall(root, "Gate", 125f, 135f, 12f, 7f, copper, brass, iron);
            Hall(root, "Arena", 135f, 165f, 44f, 20f, iron, brass, iron);
            Box(root, "StartCap", new Vector3(0f, 3f, -0.4f), new Vector3(12.4f, 6.4f, 0.7f), brass);
            Box(root, "ArenaBack", new Vector3(0f, 10.2f, 165.45f), new Vector3(46f, 20.4f, 0.7f), iron);
            Seal(root, 12f, 8f, 10f, 6f, copper);
            Seal(root, 40f, 8f, 15f, 7f, brass);
            Seal(root, 55f, 15f, 40f, 16f, iron);
            Seal(root, 80f, 15f, 40f, 16f, iron);
            Seal(root, 95f, 15f, 30f, 18f, brass);
            Seal(root, 125f, 12f, 30f, 18f, copper);
            Seal(root, 135f, 12f, 44f, 20f, iron);
            Deck(root, "C1West", -14f, 66f, 4.6f, 5f, 14f, brass);
            Deck(root, "C1East", 14f, 72f, 4.6f, 5f, 12f, copper);
            Deck(root, "C1WestHigh", -15f, 74f, 9f, 4f, 8f, steam);
            Deck(root, "C1Sky", 0f, 70f, 11.2f, 6f, 3f, iron);
            Deck(root, "C2West", -10f, 108f, 5.2f, 4.5f, 14f, brass);
            Deck(root, "C2East", 10f, 116f, 6.6f, 4f, 10f, copper);
            Deck(root, "C2Sky", 0f, 112f, 11.4f, 6f, 3f, iron);
            Deck(root, "ArenaWest", -14f, 150f, 6.2f, 6f, 16f, iron);
            Deck(root, "ArenaEast", 14f, 154f, 6.2f, 6f, 14f, brass);
            Deck(root, "ArenaHigh", -16f, 158f, 11f, 4f, 8f, copper);
            Deck(root, "ArenaSky", 0f, 146f, 12.4f, 8f, 3.2f, steam);
            CutGap(root, "CorridorRight", 23.4f, 27.6f, copper);
            CutGap(root, "Combat2Right", 117.6f, 122.4f, brass);
            Lintel(root, 4.3f, 23.4f, 27.6f, 2.7f, 6f, copper);
            Lintel(root, 15.3f, 117.6f, 122.4f, 3.3f, 18f, brass);

            BreakSecret(root, iron, steam);
            LeverSecret(root, brass, iron, copper);

            Arrow(root, steam, 10f);
            Arrow(root, steam, 18f);
            Arrow(root, steam, 30f);
            Arrow(root, steam, 42f);
            Arrow(root, steam, 58f);
            Arrow(root, steam, 88f);
            Arrow(root, steam, 128f);
            Arrow(root, steam, 140f);

            Column(root, brass, -9f, 66f, 8f);
            Column(root, brass, 9f, 66f, 8f);
            Column(root, copper, -9f, 76f, 8f);
            Column(root, copper, 9f, 76f, 8f);
            Box(root, "RunWallC1", new Vector3(-9.95f, 5f, 66f), new Vector3(0.5f, 10f, 14f), iron);
            Deck(root, "StepA", -8f, 60.5f, 1.6f, 2.6f, 2.6f, brass);
            Deck(root, "StepB", -8f, 64f, 3.2f, 2.6f, 2.6f, copper);
            Deck(root, "Takeoff", -8f, 67.8f, 5f, 3f, 3f, brass);
            Deck(root, "SecretHighPad", -8f, 75.6f, 8f, 3.2f, 3.2f, steam);
            Deck(root, "DashLow", 8.2f, 61.5f, 3f, 2.8f, 2.8f, brass);
            Deck(root, "DashHigh", 8.2f, 69f, 4.6f, 2.8f, 2.8f, copper);
            var belt = Deck(root, "BeltC1", 4.2f, 72f, 3f, 2.4f, 3.2f, copper);
            var ride = belt.AddComponent<Belt>();
            ride.travel = new Vector3(0f, 0f, 4.5f);
            ride.speed = 0.7f;
            var secretHigh = Trigger(root, "SecretHigh", new Vector3(-8f, 8.9f, 75.6f), new Vector3(2.4f, 1.8f, 2.4f));
            secretHigh.AddComponent<SecretZone>().water = false;

            Column(root, brass, -10f, 108f, 9f);
            Column(root, copper, 10f, 116f, 9f);
            Box(root, "RunWallC2", new Vector3(12.55f, 5.5f, 108f), new Vector3(0.5f, 11f, 14f), iron);
            Deck(root, "C2Step", -6f, 104f, 1.6f, 2.8f, 2.8f, brass);
            Deck(root, "Bridge", 0f, 110f, 3.2f, 8f, 2.6f, copper);
            Deck(root, "C2Mid", 6f, 110f, 4.8f, 2.8f, 2.8f, brass);
            Deck(root, "C2Takeoff", 10.5f, 106f, 5.2f, 3f, 3f, copper);
            Deck(root, "C2High", 10.5f, 114.4f, 8f, 3f, 3f, steam);
            var belt2 = Deck(root, "BeltC2", -4f, 118f, 3.1f, 2.6f, 3f, brass);
            var ride2 = belt2.AddComponent<Belt>();
            ride2.travel = new Vector3(3.5f, 0f, 0f);
            ride2.speed = 0.65f;

            Box(root, "PostPillarL", new Vector3(-4.2f, 1.6f, 47f), new Vector3(0.45f, 3.2f, 0.45f), brass);
            Box(root, "PostPillarR", new Vector3(4.2f, 1.6f, 47f), new Vector3(0.45f, 3.2f, 0.45f), brass);
            Box(root, "PostLintel", new Vector3(0f, 3.4f, 47f), new Vector3(8.8f, 0.35f, 0.45f), brass);
            Box(root, "GatePillarL", new Vector3(-3.4f, 1.6f, 130f), new Vector3(0.4f, 3.2f, 0.4f), copper);
            Box(root, "GatePillarR", new Vector3(3.4f, 1.6f, 130f), new Vector3(0.4f, 3.2f, 0.4f), copper);
            Box(root, "GateLintel", new Vector3(0f, 3.35f, 130f), new Vector3(7.2f, 0.32f, 0.4f), copper);

            var fight1 = Zone<CombatZone>(root, "CombatZone1", new Vector3(0f, 8f, 67.5f), new Vector3(38f, 16f, 24f));
            Enemy<SteamWorker>(fight1.transform, "SteamWorker_C1A", new Vector3(-6.5f, 0.05f, 64f));
            Enemy<SteamWorker>(fight1.transform, "SteamWorker_C1B", new Vector3(6.5f, 0.05f, 74f));
            Enemy<GearHound>(fight1.transform, "GearHound_C1", new Vector3(5.2f, 0.05f, 60f));

            var fight2 = Zone<CombatZone>(root, "CombatZone2", new Vector3(0f, 9f, 110f), new Vector3(28f, 18f, 28f));
            Enemy<SteamWorker>(fight2.transform, "SteamWorker_C2A", new Vector3(-8f, 0.05f, 104f));
            Enemy<SteamWorker>(fight2.transform, "SteamWorker_C2B", new Vector3(8f, 0.05f, 118f));
            Enemy<GearHound>(fight2.transform, "GearHound_C2A", new Vector3(-6.5f, 0.05f, 116f));
            Enemy<GearHound>(fight2.transform, "GearHound_C2B", new Vector3(7.2f, 0.05f, 100f));

            Enemy<SteamWorker>(root, "SteamWorker_HallA", new Vector3(2.3f, 0.05f, 20f));
            Enemy<SteamWorker>(root, "SteamWorker_HallB", new Vector3(-2.3f, 0.05f, 32f));

            var arena = Zone<BossArena>(root, "BossArenaKotel", new Vector3(0f, 10f, 150f), new Vector3(42f, 20f, 28f));
            Enemy<BossKotel>(arena.transform, "Kotel", new Vector3(0f, 0.05f, 152f));
            var gateIn = Box(arena.transform, "ArenaDoorIn", new Vector3(0f, 10f, 136.3f), new Vector3(46f, 20f, 0.8f), brass);
            gateIn.AddComponent<ArenaGate>();
            gateIn.SetActive(false);
            var gateOut = Box(arena.transform, "ArenaDoorOut", new Vector3(0f, 10f, 164.2f), new Vector3(46f, 20f, 0.8f), iron);
            gateOut.AddComponent<ArenaGate>();
            gateOut.SetActive(false);

            var post = Trigger(root, "CheckpointBlockpost", new Vector3(0f, 1.5f, 47f), new Vector3(12f, 3f, 2.4f));
            post.AddComponent<CheckpointZone>().nextFight = fight1.GetComponent<CombatZone>();
            Trigger(root, "ShopZone", new Vector3(-5f, 1.2f, 50f), new Vector3(2.6f, 2.4f, 2.4f)).AddComponent<ShopZone>();
            Trigger(root, "UpgradeZone", new Vector3(5f, 1.2f, 50f), new Vector3(2.6f, 2.4f, 2.4f)).AddComponent<UpgradeZone>();

            var before = Trigger(root, "CheckpointArena", new Vector3(0f, 1.5f, 130f), new Vector3(10f, 3f, 2.4f));
            before.AddComponent<CheckpointZone>().nextBoss = arena.GetComponent<BossArena>();

            var memory = Trigger(root, "MemoryTrigger", new Vector3(0f, 1.6f, 87.5f), new Vector3(12f, 3.2f, 10f));
            memory.AddComponent<FlashbackTrigger>().flashbackId = 1;

            Vent(root, new Vector3(3.15f, 0.35f, 17f));
            Vent(root, new Vector3(-3.15f, 0.35f, 29f));
            Vent(root, new Vector3(11f, 0.35f, 70f));
            Vent(root, new Vector3(13f, 0.35f, 102f));
            Vent(root, new Vector3(-13f, 0.35f, 112f));
            Vent(root, new Vector3(11f, 0.35f, 148f));
            Vent(root, new Vector3(-11f, 0.35f, 156f));
            var press = Prop(root, "Press", new Vector3(-12.5f, 0f, 120f));
            if (press != null && press.GetComponent<Press>() == null)
                press.AddComponent<Press>();
            var pressArena = Prop(root, "Press", new Vector3(12f, 0f, 158f));
            if (pressArena != null && pressArena.GetComponent<Press>() == null)
                pressArena.AddComponent<Press>();

            Prop(root, "Pipe_Straight", new Vector3(3.55f, 2.3f, 16f));
            Prop(root, "Pipe_Corner", new Vector3(-3.55f, 2.4f, 34f));
            Prop(root, "Pipe_Straight", new Vector3(3.5f, 2.6f, 36f));
            Prop(root, "Gear_Large", new Vector3(5.2f, 1.3f, 51f));
            Prop(root, "Lamp_Wall", new Vector3(-4.6f, 2.8f, 6f));
            Prop(root, "Lamp_Wall", new Vector3(6.4f, 3.2f, 47f));
            Prop(root, "Crate_Wood", new Vector3(-3.4f, 0f, 52f));
            Prop(root, "Crate_Brass", new Vector3(3.6f, 0f, 43f));
            Prop(root, "Barrel_Brass", new Vector3(-5f, 0f, 108f));
            Prop(root, "Barrel_Explosive", new Vector3(6f, 0f, 122f));
            Prop(root, "Container_Cyber", new Vector3(-9f, 0f, 100f));
            Prop(root, "Tree_Pine", new Vector3(-5f, 0f, 83f));
            Prop(root, "Tree_Block", new Vector3(5f, 0f, 84.5f));
            Prop(root, "Tree_Pine", new Vector3(-4.4f, 0f, 90f));
            Prop(root, "Tree_Block", new Vector3(4.6f, 0f, 91.5f));
            Prop(root, "Tree_Pine", new Vector3(-5.2f, 0f, 93.2f));
            Prop(root, "Tree_Block", new Vector3(5.4f, 0f, 88f));
            Breakable(root, "Crate_Wood", "CoverCrate", new Vector3(-4.2f, 0f, 70f), PropKind.Crate);
            Breakable(root, "Crate_Brass", "CoverBrass", new Vector3(3.8f, 0f, 66f), PropKind.Brass);
            Breakable(root, "Barrel_Brass", "CoverBarrel", new Vector3(-4f, 0f, 144f), PropKind.Brass);
            Breakable(root, "Barrel_Explosive", "CoverBoom", new Vector3(5.5f, 0f, 160f), PropKind.Explosive);
            Breakable(root, "Crate_Wood", "ArenaCrate", new Vector3(-5.5f, 0f, 146f), PropKind.Crate);

            Lamp(root, new Vector3(0f, 5.1f, 6f), new Color(1f, 0.72f, 0.42f), 14f);
            Lamp(root, new Vector3(0f, 5.1f, 18f), new Color(1f, 0.62f, 0.28f), 12f);
            Lamp(root, new Vector3(0f, 5.1f, 34f), new Color(1f, 0.58f, 0.24f), 12f);
            Lamp(root, new Vector3(0f, 6f, 47f), new Color(1f, 0.78f, 0.48f), 16f);
            Lamp(root, new Vector3(0f, 9.2f, 68f), new Color(1f, 0.55f, 0.22f), 18f);
            Lamp(root, new Vector3(0f, 5.6f, 87.5f), new Color(0.45f, 0.9f, 0.55f), 11f);
            Lamp(root, new Vector3(0f, 10f, 110f), new Color(1f, 0.5f, 0.18f), 18f);
            Lamp(root, new Vector3(0f, 6f, 130f), new Color(1f, 0.74f, 0.4f), 14f);
            Lamp(root, new Vector3(0f, 10f, 152f), new Color(1f, 0.42f, 0.14f), 20f);
            Strip(root, steam, new Vector3(0f, 5.7f, 22f), new Vector3(0.12f, 0.08f, 16f));
            Strip(root, neon, new Vector3(0f, 6.4f, 87.5f), new Vector3(6f, 0.08f, 0.1f));
            Strip(root, steam, new Vector3(0f, 11.2f, 152f), new Vector3(10f, 0.1f, 0.12f));

            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/Settings/MovementSettings.asset");
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/SteambloodControls.inputactions");
            BuildPlayer(settings, actions);
            new GameObject("FactoryRouteCheck").AddComponent<FactoryRouteCheck>();

            Audit();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AppendBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("STEAMBLOOD Level_1_Factory saved.");
        }

        static void Hall(Transform root, string name, float z0, float z1, float inner, float height, Material wall, Material trim, Material roof)
        {
            float x = inner * 0.5f + 0.3f;
            float z = (z0 + z1) * 0.5f;
            float len = z1 - z0;
            float wallLen = len + 0.6f;
            Box(root, name + "Left", new Vector3(-x, height * 0.5f, z), new Vector3(0.6f, height, wallLen), wall);
            Box(root, name + "Right", new Vector3(x, height * 0.5f, z), new Vector3(0.6f, height, wallLen), trim);
            Box(root, name + "Roof", new Vector3(0f, height + 0.15f, z), new Vector3(inner + 1.8f, 0.3f, len), roof);
        }

        static void Seal(Transform root, float z, float narrowInner, float wideInner, float height, Material mat)
        {
            float from = narrowInner * 0.5f + 0.15f;
            float to = wideInner * 0.5f + 0.7f;
            float width = to - from;
            if (width < 0.3f)
                return;
            float mid = (from + to) * 0.5f;
            Box(root, "Seal", new Vector3(mid, height * 0.5f, z), new Vector3(width, height, 0.7f), mat);
            Box(root, "Seal", new Vector3(-mid, height * 0.5f, z), new Vector3(width, height, 0.7f), mat);
        }

        static void Lintel(Transform root, float x, float z0, float z1, float bottom, float roof, Material mat)
        {
            float height = roof - bottom;
            if (height < 0.3f)
                return;
            Box(root, "Lintel", new Vector3(x, bottom + height * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.7f, height, z1 - z0 + 0.2f), mat);
        }

        static void BreakSecret(Transform root, Material iron, Material steamMat)
        {
            const float x0 = 4.7f;
            const float x1 = 9.8f;
            const float z0 = 23.4f;
            const float z1 = 27.6f;
            float midX = (x0 + x1) * 0.5f;
            float depth = x1 - x0;
            Box(root, "AlcoveFront", new Vector3(midX, 3f, z0), new Vector3(depth, 6f, 0.45f), iron);
            Box(root, "AlcoveRear", new Vector3(midX, 3f, z1), new Vector3(depth, 6f, 0.45f), iron);
            Box(root, "AlcoveBack", new Vector3(x1, 3f, (z0 + z1) * 0.5f), new Vector3(0.45f, 6f, z1 - z0 + 0.5f), iron);
            Box(root, "AlcoveRoof", new Vector3(midX, 6.15f, (z0 + z1) * 0.5f), new Vector3(depth + 0.4f, 0.3f, z1 - z0 + 0.5f), iron);
            for (int i = 0; i < 8; i++)
            {
                float z = 23.7f + i * 0.48f;
                for (int layer = 0; layer < 4; layer++)
                {
                    bool brassCrate = (i + layer) % 2 == 0;
                    Breakable(
                        root,
                        brassCrate ? "Crate_Brass" : "Crate_Wood",
                        "BreakWall_" + i + "_" + layer,
                        new Vector3(4.35f, layer * 0.62f, z),
                        brassCrate ? PropKind.Brass : PropKind.Crate);
                }
            }
            var secret = Trigger(root, "SecretBreakWall", new Vector3(7.4f, 1.2f, 25.5f), new Vector3(2.2f, 2f, 2.2f));
            secret.AddComponent<SecretZone>().water = true;
            Breakable(root, "Barrel_Brass", "SecretBarrel", new Vector3(8.2f, 0f, 25.2f), PropKind.Brass);
            Strip(root, steamMat, new Vector3(4.4f, 2.2f, 25.5f), new Vector3(0.08f, 0.08f, 2.8f));
        }

        static void LeverSecret(Transform root, Material brass, Material iron, Material copper)
        {
            const float doorX = 15.55f;
            const float roomX = 21.2f;
            const float gap0 = 117.6f;
            const float gap1 = 122.4f;
            float midX = (doorX + roomX) * 0.5f;
            float depth = roomX - doorX;
            Box(root, "LeverRoomFront", new Vector3(midX, 3.2f, gap0), new Vector3(depth, 6.4f, 0.45f), iron);
            Box(root, "LeverRoomRear", new Vector3(midX, 3.2f, gap1), new Vector3(depth, 6.4f, 0.45f), iron);
            Box(root, "LeverRoomBack", new Vector3(roomX, 3.2f, (gap0 + gap1) * 0.5f), new Vector3(0.45f, 6.4f, gap1 - gap0 + 0.5f), iron);
            Box(root, "LeverRoomRoof", new Vector3(midX, 6.5f, (gap0 + gap1) * 0.5f), new Vector3(depth + 0.4f, 0.3f, gap1 - gap0 + 0.5f), iron);
            var doorGo = Box(root, "SecretDoor", new Vector3(15.3f, 1.6f, 120f), new Vector3(0.7f, 3.2f, 5f), copper);
            var door = doorGo.AddComponent<Door>();
            door.locked = true;
            var leverGo = Box(root, "SecretLever", new Vector3(12.2f, 1.15f, 119f), new Vector3(0.18f, 0.9f, 0.18f), brass);
            var lever = leverGo.AddComponent<Lever>();
            lever.door = door;
            var secret = Trigger(root, "SecretLeverRoom", new Vector3(18.4f, 1.2f, 120f), new Vector3(2.4f, 2f, 2.6f));
            var zone = secret.AddComponent<SecretZone>();
            zone.water = true;
            zone.grantUpgrade = true;
            Breakable(root, "Crate_Brass", "LeverCrate", new Vector3(18.6f, 0f, 119.2f), PropKind.Brass);
        }

        static void CutGap(Transform root, string wallName, float gap0, float gap1, Material mat)
        {
            var wall = root.Find(wallName);
            if (wall == null)
                return;
            float x = wall.position.x;
            float y = wall.position.y;
            float thick = wall.localScale.x;
            float height = wall.localScale.y;
            float z0 = wall.position.z - wall.localScale.z * 0.5f;
            float z1 = wall.position.z + wall.localScale.z * 0.5f;
            Object.DestroyImmediate(wall.gameObject);
            WallSegment(root, wallName + "A", x, y, z0, gap0, thick, height, mat);
            WallSegment(root, wallName + "B", x, y, gap1, z1, thick, height, mat);
        }

        static void WallSegment(Transform root, string name, float x, float y, float z0, float z1, float thick, float height, Material mat)
        {
            if (z1 - z0 < 0.2f)
                return;
            Box(root, name, new Vector3(x, y, (z0 + z1) * 0.5f), new Vector3(thick, height, z1 - z0), mat);
        }

        static void Column(Transform root, Material mat, float x, float z, float height)
        {
            Box(root, "Column", new Vector3(x, height * 0.5f, z), new Vector3(1.05f, height, 1.05f), mat);
        }

        static GameObject Deck(Transform root, string name, float x, float z, float top, float sx, float sz, Material mat)
        {
            return Box(root, name, new Vector3(x, top - 0.2f, z), new Vector3(sx, 0.4f, sz), mat);
        }

        static void Arrow(Transform root, Material mat, float z)
        {
            Box(root, "Arrow", new Vector3(0f, 0.025f, z), new Vector3(0.16f, 0.04f, 0.9f), mat);
            var left = Box(root, "Arrow", new Vector3(-0.18f, 0.025f, z + 0.28f), new Vector3(0.12f, 0.04f, 0.38f), mat);
            left.transform.Rotate(0f, 32f, 0f);
            var right = Box(root, "Arrow", new Vector3(0.18f, 0.025f, z + 0.28f), new Vector3(0.12f, 0.04f, 0.38f), mat);
            right.transform.Rotate(0f, -32f, 0f);
        }

        static void Pad(Transform root, string name, Vector3 position, Vector3 scale, Material mat)
        {
            Box(root, name, position, scale, mat);
        }

        static void Vent(Transform root, Vector3 position)
        {
            var go = Prop(root, "Pipe_Valve", position);
            if (go == null)
                go = Box(root, "SteamJet", position + Vector3.up * 0.4f, new Vector3(0.5f, 0.7f, 0.5f), LoadMat("Assets/Materials/Blockouts/Mat_SteamOrange.mat"));
            go.name = "SteamJet";
            var col = go.GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
            var vent = go.GetComponent<SteamVent>();
            if (vent == null)
                vent = go.AddComponent<SteamVent>();
            vent.radius = 1.45f;
            Haze(go.transform);
        }

        static void Haze(Transform parent)
        {
            var fx = new GameObject("Steam");
            fx.transform.SetParent(parent, false);
            fx.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            fx.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = fx.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.15f;
            main.startSpeed = 1.5f;
            main.startSize = 0.4f;
            main.startColor = new Color(0.9f, 0.86f, 0.8f, 0.35f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 10f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.06f;
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(new Color(1f, 0.92f, 0.82f));
        }

        static void Breakable(Transform root, string prefab, string name, Vector3 position, PropKind kind)
        {
            var go = Prop(root, prefab, position);
            if (go == null)
                return;
            go.name = name;
            var prop = go.GetComponent<Destructible>();
            if (prop == null)
                prop = go.AddComponent<Destructible>();
            prop.kind = kind;
            prop.dropChance = 0f;
        }

        static GameObject Prop(Transform root, string prefab, Vector3 position)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Environment/" + prefab + ".prefab");
            if (asset == null)
                return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
            go.transform.position = position;
            return go;
        }

        static GameObject Zone<T>(Transform root, string name, Vector3 position, Vector3 size) where T : Component
        {
            var go = Trigger(root, name, position, size);
            go.AddComponent<T>();
            return go;
        }

        static void Enemy<T>(Transform parent, string name, Vector3 position) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<T>();
        }

        static void Lamp(Transform root, Vector3 position, Color color, float range)
        {
            var go = new GameObject("GuideLight");
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 3.4f;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        static void Strip(Transform root, Material mat, Vector3 position, Vector3 scale)
        {
            Box(root, "NeonStrip", position, scale, mat);
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && mat != null)
                renderer.sharedMaterial = mat;
            return go;
        }

        static GameObject Trigger(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            return go;
        }

        static Material LoadMat(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        static void BuildPlayer(MovementSettings settings, InputActionAsset actions)
        {
            var player = new GameObject("Player");
            player.layer = 2;
            player.transform.position = new Vector3(0f, 0.08f, 3f);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.38f;
            controller.center = new Vector3(0f, 1f, 0f);
            controller.skinWidth = 0.05f;
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 55f;

            var blockout = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Blockouts/Hamer.prefab");
            if (blockout != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(blockout);
                visual.name = "Hamer";
                visual.transform.SetParent(player.transform, false);
                visual.transform.localRotation = Quaternion.identity;
            }

            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.025f, 0.02f);
            camGo.AddComponent<AudioListener>();
            var extra = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (extra != null)
                camGo.AddComponent(extra);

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
            player.AddComponent<WeaponManager>();
            player.AddComponent<PlayerUpgrades>();
            player.AddComponent<UpgradePoints>();
            player.AddComponent<FlashbackManager>();
            player.AddComponent<PlayerAutoPilot>();
            player.AddComponent<RageSystem>();

            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<HUDController>();
            hud.BuildChildren();

            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();

            Pickup(0, "PickupPistol", "пистолет", "Пистолет", new Vector3(2.2f, 0.9f, 7f), new Color(1f, 0.78f, 0.32f));
            Pickup(1, "PickupRifle", "винтовку", "Винтовка", new Vector3(-4.2f, 0.9f, 46f), new Color(1f, 0.48f, 0.18f));
            Pickup(4, "PickupRocket", "ракетницу", "Ракетница", new Vector3(3.2f, 0.9f, 129f), new Color(0.85f, 0.55f, 0.22f));
        }

        static void Audit()
        {
            Physics.SyncTransforms();
            int holes = 0;
            int blocks = 0;
            string where = "";
            for (float z = 2f; z <= 162f; z += 2f)
            {
                var feet = new Vector3(0f, 0.08f, z);
                if (!Physics.Raycast(feet + Vector3.up * 5f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
                    holes++;
                var hit = AuditBlock(feet);
                if (hit == null)
                    continue;
                blocks++;
                if (blocks <= 16)
                    where += z.ToString("0") + ":" + hit.name + " ";
            }

            Vector3[] pads =
            {
                new Vector3(-8f, 4f, 60.5f),
                new Vector3(-8f, 6f, 64f),
                new Vector3(-8f, 8f, 67.8f),
                new Vector3(-8f, 11f, 75.6f),
                new Vector3(8.2f, 6f, 61.5f),
                new Vector3(8.2f, 8f, 69f),
                new Vector3(-6f, 4f, 104f),
                new Vector3(0f, 6f, 110f),
                new Vector3(6f, 8f, 110f),
                new Vector3(10.5f, 8f, 106f),
                new Vector3(10.5f, 11f, 114.4f)
            };
            int missing = 0;
            string padWhere = "";
            for (int i = 0; i < pads.Length; i++)
            {
                if (Physics.Raycast(pads[i], Vector3.down, out RaycastHit padHit, 6f, ~0, QueryTriggerInteraction.Ignore) && padHit.point.y > 0.4f)
                    continue;
                missing++;
                padWhere += i + " ";
            }

            Vector3[] bodies =
            {
                new Vector3(2.3f, 0.05f, 20f),
                new Vector3(-2.3f, 0.05f, 32f),
                new Vector3(-6.5f, 0.05f, 64f),
                new Vector3(6.5f, 0.05f, 74f),
                new Vector3(5.2f, 0.05f, 60f),
                new Vector3(-8f, 0.05f, 104f),
                new Vector3(8f, 0.05f, 118f),
                new Vector3(-6.5f, 0.05f, 116f),
                new Vector3(7.2f, 0.05f, 100f),
                new Vector3(0f, 0.05f, 152f)
            };
            int stuck = 0;
            string who = "";
            for (int i = 0; i < bodies.Length; i++)
            {
                var hit = AuditBlock(bodies[i]);
                if (hit == null)
                    continue;
                stuck++;
                who += i + ":" + hit.name + " ";
            }

            bool startClosed = Physics.Raycast(new Vector3(0f, 2f, 2f), Vector3.back, 8f, ~0, QueryTriggerInteraction.Ignore);
            bool arenaClosed = Physics.Raycast(new Vector3(0f, 2f, 158f), Vector3.forward, 12f, ~0, QueryTriggerInteraction.Ignore);
            float secretY = -1f;
            if (Physics.Raycast(new Vector3(-8f, 12f, 75.6f), Vector3.down, out RaycastHit secret, 20f, ~0, QueryTriggerInteraction.Ignore))
                secretY = secret.point.y;
            Debug.Log($"FactoryAudit holes {holes}, blocks {blocks} [{where}], pads {missing} [{padWhere}], enemies {stuck} [{who}], caps {startClosed}/{arenaClosed}, secretY {secretY:0.00}");
        }

        static Collider AuditBlock(Vector3 feet)
        {
            var hits = Physics.OverlapCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.45f, 0.34f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (hit == null || hit.isTrigger)
                    continue;
                if (hit.bounds.max.y < 0.35f)
                    continue;
                return hit;
            }
            return null;
        }

        static void Pickup(int slot, string name, string prompt, string banner, Vector3 position, Color color)
        {
            var root = new GameObject(name);
            root.transform.position = position;
            var stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stand.name = "Stand";
            stand.transform.SetParent(root.transform, false);
            stand.transform.localScale = new Vector3(0.46f, 0.1f, 0.3f);
            var pickup = root.AddComponent<WeaponPickup>();
            pickup.slot = slot;
            pickup.gunName = prompt;
            pickup.banner = banner;
            pickup.markColor = color;
            pickup.range = 2.6f;
        }

        static void AppendBuild(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].path == scenePath)
                    return;
            }
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
