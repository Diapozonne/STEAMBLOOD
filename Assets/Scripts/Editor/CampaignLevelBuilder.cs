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
    public static class CampaignLevelBuilder
    {
        const string SlumsPath = "Assets/Scenes/Level_2_Slums.unity";
        const string FortPath = "Assets/Scenes/Level_3_Fortress.unity";

        class Draft
        {
            public readonly List<FloorSpan> spans = new List<FloorSpan>();
            public readonly List<Vector3> samples = new List<Vector3>();
            public readonly List<LineProbe> lines = new List<LineProbe>();
        }

        [MenuItem("STEAMBLOOD/Build Level 2 And 3")]
        public static void BuildBoth()
        {
            if (!EditMode())
                return;
            BuildSlumsScene();
            BuildFortressScene();
        }

        [MenuItem("STEAMBLOOD/Build Level 2 Slums")]
        public static void BuildSlums()
        {
            if (!EditMode())
                return;
            BuildSlumsScene();
        }

        [MenuItem("STEAMBLOOD/Build Level 3 Fortress")]
        public static void BuildFortress()
        {
            if (!EditMode())
                return;
            BuildFortressScene();
        }

        static bool EditMode()
        {
            if (!EditorApplication.isPlaying)
                return true;
            Debug.LogError("Выйди из Play Mode перед сборкой уровней.");
            return false;
        }

        static void BuildSlumsScene()
        {
            var draft = new Draft();
            var scene = Open();
            var chrome = Load("Assets/Materials/Blockouts/Mat_DarkChrome.mat");
            var cyan = Load("Assets/Materials/Blockouts/Mat_NeonCyan.mat");
            var magenta = Load("Assets/Materials/Blockouts/Mat_NeonMagenta.mat");
            Fog(new Color(0.02f, 0.03f, 0.055f), 0.014f, new Color(0.025f, 0.03f, 0.05f));
            Sun(new Color(0.65f, 0.75f, 1f), 0.22f, new Vector3(38f, 20f, 0f));

            var root = new GameObject("Slums").transform;
            Hall(root, "Canyon", 0f, 34f, 8f, 7f, 0f, false, 0.15f, chrome, cyan, chrome, chrome);
            Hall(root, "Corridor", 34f, 58f, 8f, 7f, 0f, true, 0.2f, chrome, magenta, chrome, chrome);
            Hall(root, "Blockpost", 58f, 78f, 12f, 7f, 0f, true, 0.2f, chrome, cyan, chrome, chrome);
            Hall(root, "Combat1", 78f, 112f, 36f, 14f, 0f, true, 0.2f, chrome, magenta, chrome, chrome);
            Hall(root, "Combat2", 112f, 148f, 36f, 14f, 0f, true, 0.2f, chrome, cyan, chrome, chrome);
            Hall(root, "Gate", 148f, 164f, 8f, 7f, 0f, true, 0.2f, chrome, magenta, chrome, chrome);
            Hall(root, "Arena", 164f, 202f, 40f, 16f, 0f, true, 0.2f, chrome, cyan, chrome, chrome);
            Cap(root, "StartCap", -0.3f, 8f, 7f, 0f, cyan);
            Cap(root, "ArenaBack", 202.3f, 40f, 16f, 0f, magenta);
            Seal(root, draft, 58f, 8f, 12f, 7f, false, 0f, cyan);
            Seal(root, draft, 78f, 12f, 36f, 14f, false, 0f, magenta);
            Seal(root, draft, 148f, 8f, 36f, 14f, true, 0f, cyan);
            Seal(root, draft, 164f, 8f, 40f, 16f, false, 0f, magenta);
            Gateway(root, 148f, 8f, 7f, 0f, chrome);
            MakeDoor(root, "Door_Cyber", new Vector3(0f, 0f, 148f), 0f, 1.2f, 2.3f, 0.13f, false);

            Box(root, "RoofA", new Vector3(0f, 4.05f, 7.75f), new Vector3(7.2f, 0.3f, 11.5f), chrome);
            Box(root, "RoofB", new Vector3(0f, 5.35f, 23f), new Vector3(6.2f, 0.3f, 8f), chrome);
            Box(root, "RoofHigh", new Vector3(0f, 6.9f, 23f), new Vector3(3.4f, 0.3f, 3.4f), magenta);
            Box(root, "RunWall", new Vector3(3.4f, 3.1f, 16.6f), new Vector3(0.42f, 6.2f, 5.6f), cyan);
            Box(root, "StairA", new Vector3(-2.4f, 1.2f, 31.2f), new Vector3(2.2f, 0.3f, 1.6f), cyan);
            Box(root, "StairB", new Vector3(-2.4f, 2.6f, 29.4f), new Vector3(2.2f, 0.3f, 1.6f), magenta);
            Box(root, "StairC", new Vector3(-2.4f, 4.05f, 27.7f), new Vector3(2.2f, 0.3f, 1.4f), cyan);
            Box(root, "DashA", new Vector3(4.6f, 1.35f, 88f), new Vector3(2.4f, 0.28f, 2.4f), cyan);
            Box(root, "DashB", new Vector3(4.6f, 2.6f, 93.2f), new Vector3(2.4f, 0.28f, 2.4f), magenta);
            Box(root, "RunCombat", new Vector3(6.6f, 3f, 126f), new Vector3(0.4f, 6f, 8f), chrome);
            Strip(root, cyan, new Vector3(0f, 6.55f, 46f), new Vector3(0.1f, 0.1f, 20f));
            Strip(root, magenta, new Vector3(0f, 6.55f, 96f), new Vector3(0.1f, 0.1f, 24f));
            Strip(root, cyan, new Vector3(-3.3f, 4.25f, 8f), new Vector3(0.12f, 0.12f, 10f));
            Strip(root, magenta, new Vector3(0f, 7.15f, 23f), new Vector3(3.2f, 0.08f, 0.12f));

            draft.samples.Add(new Vector3(0f, 4.4f, 8f));
            draft.samples.Add(new Vector3(0f, 5.7f, 23f));
            draft.samples.Add(new Vector3(0f, 7.25f, 23f));
            draft.spans.Add(new FloorSpan { y = 0.2f, z0 = 2f, z1 = 146f, sideY = 1.3f, sides = true });
            draft.spans.Add(new FloorSpan { y = 0.2f, z0 = 151f, z1 = 198f, sideY = 1.3f, sides = true });

            SideRoom(root, draft, "Combat1Right", 8.3f, 96.2f, 100.8f, 5.2f, true, 2.6f, chrome, cyan, true);
            var electric = Box(root, "ElectricFloor", new Vector3(10.6f, 0.7f, 98.5f), new Vector3(3.4f, 1.3f, 3.6f), cyan);
            electric.AddComponent<ElectricFloor>();
            Secret(root, "SecretElectric", new Vector3(11.4f, 1.2f, 98.5f), false, false);
            draft.samples.Add(new Vector3(11.2f, 0.3f, 98.5f));
            Secret(root, "SecretHigh", new Vector3(0f, 7.8f, 23f), false, true);

            var secretDoor = MakeDoor(root, "Door_Cyber", new Vector3(-8.3f, 0f, 129.8f), 90f, 1.2f, 2.3f, 0.13f, true);
            SideRoom(root, draft, "Combat2Left", -8.3f, 128.4f, 131.2f, 5f, false, 2.6f, chrome, magenta, false);
            var lever = Box(root, "SecretLever", new Vector3(-5.2f, 1.15f, 125.5f), new Vector3(0.16f, 0.85f, 0.16f), magenta);
            var leverUse = lever.AddComponent<Lever>();
            leverUse.door = secretDoor;
            Secret(root, "SecretLeverRoom", new Vector3(-11.2f, 1.2f, 129.8f), false, true);
            draft.samples.Add(new Vector3(-11.1f, 0.3f, 129.8f));

            Sign(root, new Vector3(-3.15f, 2.2f, 40f), new Vector3(0.12f, 1.6f, 2.2f), cyan, 0f);
            Sign(root, new Vector3(3.15f, 2.4f, 64f), new Vector3(0.12f, 2f, 1.4f), magenta, 0f);
            Sign(root, new Vector3(-5.4f, 2.3f, 90f), new Vector3(1.8f, 1.5f, 0.12f), cyan, 0f);
            Sign(root, new Vector3(5.6f, 2.2f, 122f), new Vector3(0.12f, 1.8f, 2.4f), magenta, 0f);
            Breakable(root, "Container_Cyber", "CoverA", new Vector3(-3.3f, 0f, 86f));
            Breakable(root, "Container_Cyber", "CoverB", new Vector3(3.4f, 0f, 108f));
            Breakable(root, "Container_Cyber", "CoverC", new Vector3(-4.2f, 0f, 136f));
            Breakable(root, "Crate_Cyber", "CoverD", new Vector3(3.8f, 0f, 118f));
            Prop(root, "Lamp_Wall", new Vector3(-3.7f, 2.4f, 12f));
            Prop(root, "Lamp_Ceiling", new Vector3(0f, 6.4f, 70f));
            Prop(root, "Lamp_Wall", new Vector3(7.4f, 2.6f, 160f));
            Rain(root, new Vector3(0f, 14f, 16f), new Vector3(10f, 1f, 30f));
            Box(root, "C1CatL", new Vector3(-11f, 4.2f, 92f), new Vector3(4.5f, 0.4f, 14f), chrome);
            Box(root, "C1CatR", new Vector3(11f, 4.2f, 102f), new Vector3(4.5f, 0.4f, 12f), cyan);
            Box(root, "C1Sky", new Vector3(0f, 8.4f, 96f), new Vector3(6f, 0.35f, 3f), magenta);
            Box(root, "C2CatL", new Vector3(-11f, 4.4f, 124f), new Vector3(4.5f, 0.4f, 14f), chrome);
            Box(root, "C2CatR", new Vector3(11f, 6.2f, 136f), new Vector3(4f, 0.4f, 10f), magenta);
            Box(root, "C2Sky", new Vector3(0f, 9.2f, 130f), new Vector3(7f, 0.35f, 3f), cyan);
            Box(root, "ArenaCatL", new Vector3(-13f, 5.2f, 180f), new Vector3(5f, 0.4f, 16f), chrome);
            Box(root, "ArenaCatR", new Vector3(13f, 5.2f, 190f), new Vector3(5f, 0.4f, 14f), cyan);
            Box(root, "ArenaSky", new Vector3(0f, 10.2f, 176f), new Vector3(8f, 0.35f, 3.2f), magenta);

            var fight1 = Zone<CombatZone>(root, "CombatZone1", new Vector3(0f, 7f, 95f), new Vector3(34f, 14f, 32f));
            Enemy<NeonSoldier>(fight1.transform, "Neon_C1A", new Vector3(-4.2f, 0.05f, 88f));
            Enemy<NeonSoldier>(fight1.transform, "Neon_C1B", new Vector3(4.2f, 0.05f, 104f));
            Enemy<SparkDrone>(fight1.transform, "Drone_C1", new Vector3(2.6f, 0.05f, 94f));
            Enemy<Discharger>(fight1.transform, "Discharge_C1", new Vector3(-2.4f, 0.05f, 108f));
            var fight2 = Zone<CombatZone>(root, "CombatZone2", new Vector3(0f, 7f, 130f), new Vector3(34f, 14f, 34f));
            Enemy<NeonSoldier>(fight2.transform, "Neon_C2", new Vector3(4.4f, 0.05f, 122f));
            Enemy<Discharger>(fight2.transform, "Discharge_C2", new Vector3(-3.6f, 0.05f, 140f));
            Enemy<NeonSoldier>(root, "Neon_Hall", new Vector3(2.1f, 0.05f, 44f));
            Enemy<SparkDrone>(root, "Drone_Hall", new Vector3(-1.8f, 0.05f, 52f));

            var arena = Zone<BossArena>(root, "BossArenaGenerator", new Vector3(0f, 8f, 183f), new Vector3(38f, 16f, 34f));
            Enemy<BossGenerator>(arena.transform, "Generator", new Vector3(0f, 0.05f, 190f));
            Gate(arena.transform, new Vector3(0f, 8f, 166f), new Vector3(42f, 16f, 0.5f), cyan);

            var post = Trigger(root, "CheckpointBlockpost", new Vector3(0f, 1.4f, 68f), new Vector3(6f, 2.8f, 2f));
            post.AddComponent<CheckpointZone>().nextFight = fight1.GetComponent<CombatZone>();
            Trigger(root, "ShopZone", new Vector3(-4.2f, 1.2f, 72f), new Vector3(2.2f, 2.4f, 2.2f)).AddComponent<ShopZone>();
            Trigger(root, "UpgradeZone", new Vector3(4.2f, 1.2f, 72f), new Vector3(2.2f, 2.4f, 2.2f)).AddComponent<UpgradeZone>();
            var before = Trigger(root, "CheckpointArena", new Vector3(0f, 1.4f, 156f), new Vector3(5f, 2.8f, 2f));
            before.AddComponent<CheckpointZone>().nextBoss = arena.GetComponent<BossArena>();

            Lamp(root, new Vector3(0f, 8.2f, 8f), new Color(0.3f, 0.95f, 1f), 12f, 4.2f);
            Lamp(root, new Vector3(0f, 9f, 23f), new Color(1f, 0.2f, 0.7f), 10f, 3.4f);
            Lamp(root, new Vector3(0f, 5.4f, 46f), new Color(0.35f, 0.95f, 1f), 14f, 4f);
            Lamp(root, new Vector3(0f, 5.6f, 68f), new Color(0.7f, 0.95f, 1f), 14f, 4.4f);
            Lamp(root, new Vector3(0f, 5.5f, 96f), new Color(0.25f, 0.9f, 1f), 16f, 4f);
            Lamp(root, new Vector3(11.2f, 3.2f, 98.5f), new Color(0.6f, 0.15f, 0.5f), 6f, 1.1f);
            Lamp(root, new Vector3(0f, 5.5f, 130f), new Color(1f, 0.25f, 0.7f), 16f, 3.6f);
            Lamp(root, new Vector3(-11f, 3f, 129.8f), new Color(0.2f, 0.35f, 0.5f), 5f, 0.8f);
            Lamp(root, new Vector3(0f, 5.2f, 156f), new Color(0.8f, 0.95f, 1f), 12f, 4f);
            Lamp(root, new Vector3(0f, 5.6f, 188f), new Color(0.2f, 0.85f, 1f), 18f, 5f);

            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/Settings/MovementSettings.asset");
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/SteambloodControls.inputactions");
            BuildPlayer(settings, actions, new Vector3(0f, 4.45f, 6f), new Color(0.015f, 0.02f, 0.04f));
            Pickup(0, "PickupPistol", "пистолет", "Пистолет", new Vector3(1.2f, 5f, 8f), new Color(1f, 0.78f, 0.32f));
            Pickup(1, "PickupRifle", "винтовку", "Винтовка", new Vector3(-1.6f, 0.9f, 66f), new Color(1f, 0.48f, 0.18f));
            Pickup(2, "PickupShotgun", "дробовик", "Дробовик", new Vector3(1.4f, 0.9f, 156f), new Color(0.35f, 0.9f, 0.95f));
            Finish(draft, scene, SlumsPath, 4, 2, 2, 0, 0, 0, 3, 0, 1, 0, 0, 2, true, false, false);
        }

        static void BuildFortressScene()
        {
            var draft = new Draft();
            var scene = Open();
            var brass = Load("Assets/Materials/Blockouts/Mat_Brass.mat");
            var cyan = Load("Assets/Materials/Blockouts/Mat_NeonCyan.mat");
            var magenta = Load("Assets/Materials/Blockouts/Mat_NeonMagenta.mat");
            var chrome = Load("Assets/Materials/Blockouts/Mat_DarkChrome.mat");
            Fog(new Color(0.045f, 0.03f, 0.025f), 0.008f, new Color(0.04f, 0.028f, 0.02f));
            Sun(new Color(1f, 0.82f, 0.62f), 0.28f, new Vector3(42f, -24f, 0f));

            var root = new GameObject("Fortress").transform;
            Hall(root, "Court", 0f, 46f, 40f, 16f, 0f, true, 0.15f, brass, cyan, brass, brass);
            Cap(root, "StartCap", -0.3f, 40f, 16f, 0f, brass);
            Seal(root, draft, 46f, 8f, 40f, 16f, true, 0f, cyan);
            Gateway(root, 46f, 8f, 16f, 0f, brass);
            MakeDoor(root, "Door_Brass", new Vector3(0f, 0f, 46f), 0f, 1.1f, 2.2f, 0.17f, false);

            Box(root, "LowerFloor", new Vector3(0f, -0.5f, 55.4f), new Vector3(9.4f, 1f, 18.8f), brass);
            Box(root, "LowerLeft", new Vector3(-4.3f, 6f, 55f), new Vector3(0.6f, 12f, 18f), brass);
            Box(root, "LowerRight", new Vector3(4.3f, 6f, 55f), new Vector3(0.6f, 12f, 18f), magenta);
            Box(root, "LowerRoof", new Vector3(0f, 12.15f, 55f), new Vector3(9.6f, 0.3f, 18f), brass);
            CeilingHole(root, 46f, 64.8f, 4.55f, 59.9f, 64.12f, 1.95f, brass);
            Box(root, "LowerEnd", new Vector3(0f, 2.2f, 64.8f), new Vector3(8.8f, 4.4f, 0.5f), brass);
            Lift(root, "LiftMain", new Vector3(0f, 0.15f, 62f), new Vector3(3f, 0.3f, 3.84f), 8f, cyan);
            draft.lines.Add(new LineProbe
            {
                origin = new Vector3(0f, 1.4f, 62f),
                direction = Vector3.up,
                distance = 7.4f,
                expectHit = false
            });

            Hall(root, "Upper", 64f, 106f, 8f, 3.7f, 8.3f, true, 0f, brass, cyan, brass, brass);
            Box(root, "Step1", new Vector3(0f, 6.72f, 107f), new Vector3(7.6f, 0.36f, 2.4f), cyan);
            Box(root, "Step2", new Vector3(0f, 5.32f, 109.2f), new Vector3(7.6f, 0.36f, 2.4f), brass);
            Box(root, "Step3", new Vector3(0f, 3.92f, 111.4f), new Vector3(7.6f, 0.36f, 2.4f), magenta);
            Box(root, "Step4", new Vector3(0f, 2.52f, 113.6f), new Vector3(7.6f, 0.36f, 2.4f), brass);
            Box(root, "Step5", new Vector3(0f, 1.12f, 115.8f), new Vector3(7.6f, 0.36f, 2.4f), cyan);
            Box(root, "Step6", new Vector3(0f, -0.08f, 118f), new Vector3(7.6f, 0.36f, 2.4f), brass);
            Box(root, "StairLeft", new Vector3(-4.3f, 6f, 112.5f), new Vector3(0.6f, 12f, 13f), brass);
            Box(root, "StairRight", new Vector3(4.3f, 6f, 112.5f), new Vector3(0.6f, 12f, 13f), cyan);
            Box(root, "StairRoof", new Vector3(0f, 12.15f, 112.5f), new Vector3(9.6f, 0.3f, 13f), brass);

            Hall(root, "HallB", 119f, 152f, 10f, 7f, 0f, true, 0.15f, brass, magenta, brass, brass);
            Seal(root, draft, 119f, 8f, 10f, 7f, false, 0f, cyan);
            Bulkhead(root, 119f, 10.6f, 7f, 12f, brass);
            Hall(root, "Block", 152f, 172f, 14f, 7f, 0f, true, 0.15f, brass, cyan, brass, brass);
            Seal(root, draft, 152f, 10f, 14f, 7f, false, 0f, magenta);
            Hall(root, "Execute", 172f, 216f, 40f, 16f, 0f, true, 0.15f, brass, magenta, brass, brass);
            Seal(root, draft, 172f, 14f, 40f, 16f, false, 0f, cyan);
            Bulkhead(root, 172f, 14.8f, 7f, 16f, brass);
            Hall(root, "Table", 216f, 238f, 12f, 7f, 0f, true, 0.15f, brass, cyan, brass, brass);
            Seal(root, draft, 216f, 12f, 40f, 16f, true, 0f, magenta);
            Bulkhead(root, 216f, 12.8f, 7f, 16f, brass);
            Hall(root, "Almight", 238f, 292f, 42f, 20f, 0f, true, 0.1f, chrome, chrome, chrome, chrome);
            Seal(root, draft, 238f, 12f, 42f, 20f, false, 0f, chrome);
            Bulkhead(root, 238f, 12.8f, 7f, 20f, chrome);
            Gateway(root, 238f, 12f, 20f, 0f, chrome);
            MakeDoor(root, "Door_Brass", new Vector3(0f, 0f, 238f), 0f, 1.1f, 2.2f, 0.17f, false);
            Cap(root, "AlmightBack", 292.3f, 42f, 20f, 0f, chrome);

            Lift(root, "LiftBalcony", new Vector3(2.7f, 0.15f, 132f), new Vector3(2.8f, 0.3f, 3f), 4f, magenta);
            Box(root, "Balcony", new Vector3(2.7f, 4.15f, 135.2f), new Vector3(3.2f, 0.3f, 3.24f), cyan);
            draft.lines.Add(new LineProbe
            {
                origin = new Vector3(2.7f, 1.4f, 132f),
                direction = Vector3.up,
                distance = 3.4f,
                expectHit = false
            });

            Box(root, "CourtCatL", new Vector3(-14f, 5f, 22f), new Vector3(5f, 0.4f, 14f), brass);
            Box(root, "CourtCatR", new Vector3(14f, 5f, 32f), new Vector3(5f, 0.4f, 12f), cyan);
            Box(root, "CourtSky", new Vector3(0f, 10f, 18f), new Vector3(7f, 0.35f, 3f), magenta);
            Box(root, "ExecCatL", new Vector3(-13f, 4.8f, 190f), new Vector3(5f, 0.4f, 16f), brass);
            Box(root, "ExecCatR", new Vector3(13f, 6.4f, 204f), new Vector3(4.5f, 0.4f, 12f), cyan);
            Box(root, "ExecSky", new Vector3(0f, 10.2f, 194f), new Vector3(7f, 0.35f, 3f), magenta);
            Box(root, "AlmightCatL", new Vector3(-14f, 5.4f, 260f), new Vector3(5f, 0.4f, 18f), chrome);
            Box(root, "AlmightCatR", new Vector3(14f, 5.4f, 274f), new Vector3(5f, 0.4f, 16f), chrome);
            Box(root, "AlmightSky", new Vector3(0f, 12f, 256f), new Vector3(8f, 0.35f, 3.2f), brass);
            draft.spans.Add(new FloorSpan { y = 0.2f, z0 = 2f, z1 = 44f, sideY = 1.4f, sides = true });
            draft.spans.Add(new FloorSpan { y = 0.2f, z0 = 48f, z1 = 62f, sideY = 1.4f, sides = true });
            draft.spans.Add(new FloorSpan { y = 8.5f, z0 = 66f, z1 = 104f, sideY = 9.6f, sides = true });
            draft.spans.Add(new FloorSpan { y = 0.2f, z0 = 121f, z1 = 234f, sideY = 1.4f, sides = true });
            draft.spans.Add(new FloorSpan { y = 0.2f, z0 = 242f, z1 = 286f, sideY = 1.6f, sides = true });
            draft.samples.Add(new Vector3(0f, 7.1f, 107f));
            draft.samples.Add(new Vector3(0f, 5.7f, 109.2f));
            draft.samples.Add(new Vector3(0f, 4.3f, 111.4f));
            draft.samples.Add(new Vector3(0f, 2.9f, 113.6f));
            draft.samples.Add(new Vector3(0f, 1.5f, 115.8f));
            draft.samples.Add(new Vector3(0f, 0.35f, 118f));
            draft.samples.Add(new Vector3(8f, 0.3f, 278f));
            draft.samples.Add(new Vector3(-10.2f, 0.3f, 226f));

            Box(root, "TableTop", new Vector3(2.6f, 0.78f, 226f), new Vector3(2.4f, 0.12f, 1.2f), brass);
            Box(root, "TableLeg", new Vector3(2.6f, 0.38f, 226f), new Vector3(1.8f, 0.7f, 0.8f), chrome);
            Box(root, "Bench", new Vector3(2.6f, 0.45f, 224.2f), new Vector3(1.4f, 0.4f, 0.4f), cyan);
            var hiddenDoor = MakeDoor(root, "Door_Brass", new Vector3(-6.3f, 0f, 226f), 90f, 1.1f, 2.2f, 0.17f, true);
            SideRoom(root, draft, "TableLeft", -6.3f, 224.6f, 227.4f, 4.6f, false, 2.6f, brass, magenta, false);
            var lever = Box(root, "SecretLever", new Vector3(-4f, 1.15f, 222f), new Vector3(0.16f, 0.85f, 0.16f), cyan);
            lever.AddComponent<Lever>().door = hiddenDoor;
            Secret(root, "SecretRoom", new Vector3(-10.2f, 1.2f, 226f), true, true);
            Prop(root, "Throne", new Vector3(8f, 0f, 274f));
            Secret(root, "SecretThrone", new Vector3(8f, 1.2f, 278f), false, true);

            var court = Zone<CombatZone>(root, "CombatCourt", new Vector3(0f, 3f, 30f), new Vector3(24f, 8f, 28f));
            var steam = Enemy<GiantAutomaton>(court.transform, "GiantSteam", new Vector3(-8f, 0f, 24f));
            steam.bodyColor = new Color(0.62f, 0.42f, 0.22f);
            steam.usesStomp = true;
            steam.usesLaser = false;
            steam.usesRockets = false;
            steam.resourceWater = 30;
            steam.resourceElectricity = 0;
            var cyber = Enemy<GiantAutomaton>(court.transform, "GiantCyber", new Vector3(8f, 0f, 34f));
            cyber.bodyColor = new Color(0.15f, 0.75f, 0.9f);
            cyber.usesStomp = true;
            cyber.usesLaser = true;
            cyber.usesRockets = false;
            cyber.resourceWater = 0;
            cyber.resourceElectricity = 30;
            Ally(root, "AllyA", new Vector3(-6f, 0f, 12f));
            Ally(root, "AllyB", new Vector3(6f, 0f, 13f));
            Ally(root, "AllyC", new Vector3(-5.5f, 0f, 17f));

            var low = Zone<CombatZone>(root, "CombatLow", new Vector3(0f, 2f, 54f), new Vector3(6f, 3f, 12f));
            Enemy<HybridEnemy>(low.transform, "Hybrid_LowA", new Vector3(-2.2f, 0.05f, 52f));
            Enemy<HybridEnemy>(low.transform, "Hybrid_LowB", new Vector3(2.2f, 0.05f, 57f));
            var hall = Zone<CombatZone>(root, "CombatHall", new Vector3(0f, 2f, 136f), new Vector3(8f, 4f, 24f));
            Enemy<HybridEnemy>(hall.transform, "Hybrid_HallA", new Vector3(-3f, 0.05f, 128f));
            Enemy<HybridEnemy>(hall.transform, "Hybrid_HallB", new Vector3(3.1f, 0.05f, 142f));
            Enemy<HybridEnemy>(hall.transform, "Hybrid_Balcony", new Vector3(2.7f, 4.5f, 135.4f));

            var executioner = Zone<BossArena>(root, "BossArenaExecutioner", new Vector3(0f, 8f, 194f), new Vector3(38f, 16f, 40f));
            Enemy<BossExecutioner>(executioner.transform, "Executioner", new Vector3(0f, 0.05f, 202f));
            Gate(executioner.transform, new Vector3(0f, 8f, 175f), new Vector3(42f, 16f, 0.55f), magenta);
            var press = Prop(root, "Press", new Vector3(-9f, 0f, 192f));
            if (press != null && press.GetComponent<Press>() == null)
                press.AddComponent<Press>();
            var shredder = Prop(root, "Shredder", new Vector3(9f, 0f, 204f));
            if (shredder != null && shredder.GetComponent<Shredder>() == null)
                shredder.AddComponent<Shredder>();

            var almight = Zone<BossArenaAlmight>(root, "BossArenaAlmight", new Vector3(0f, 10f, 265f), new Vector3(40f, 20f, 46f));
            Enemy<BossAlmight>(almight.transform, "Almight", new Vector3(0f, 0.05f, 268f));
            Gate(almight.transform, new Vector3(0f, 10f, 246f), new Vector3(44f, 20f, 0.55f), chrome);

            var post = Trigger(root, "CheckpointBlockpost", new Vector3(0f, 1.4f, 162f), new Vector3(8f, 2.8f, 2.2f));
            post.AddComponent<CheckpointZone>().nextBoss = executioner.GetComponent<BossArena>();
            Trigger(root, "ShopZone", new Vector3(-4.6f, 1.2f, 166f), new Vector3(2.2f, 2.4f, 2.2f)).AddComponent<ShopZone>();
            Trigger(root, "UpgradeZone", new Vector3(4.6f, 1.2f, 166f), new Vector3(2.2f, 2.4f, 2.2f)).AddComponent<UpgradeZone>();
            var last = Trigger(root, "CheckpointAlmight", new Vector3(0f, 1.4f, 230f), new Vector3(6f, 2.8f, 2f));
            last.AddComponent<CheckpointZone>().nextBoss = almight.GetComponent<BossArena>();

            Breakable(root, "Container_Cyber", "CourtCoverA", new Vector3(-4f, 0f, 20f));
            Breakable(root, "Container_Brass", "CourtCoverB", new Vector3(4.2f, 0f, 28f));
            Prop(root, "Lamp_Wall", new Vector3(-12f, 3f, 10f));
            Prop(root, "Lamp_Wall", new Vector3(12f, 3f, 18f));
            Prop(root, "Door_Brass", new Vector3(-10f, 0f, 8f), 90f);
            Sign(root, new Vector3(-6.2f, 3.2f, 36f), new Vector3(0.12f, 2.4f, 3f), cyan, 0f);
            Sign(root, new Vector3(6.4f, 3f, 40f), new Vector3(0.12f, 2f, 2.4f), magenta, 0f);
            Strip(root, cyan, new Vector3(-3.6f, 3.4f, 54f), new Vector3(0.08f, 0.08f, 8f));
            Strip(root, magenta, new Vector3(3.6f, 11.2f, 84f), new Vector3(0.08f, 0.08f, 16f));

            Lamp(root, new Vector3(0f, 8f, 16f), new Color(1f, 0.72f, 0.4f), 18f, 3.6f);
            Lamp(root, new Vector3(0f, 8f, 34f), new Color(0.4f, 0.9f, 1f), 18f, 3.4f);
            Lamp(root, new Vector3(0f, 3.4f, 54f), new Color(1f, 0.62f, 0.3f), 10f, 3.2f);
            Lamp(root, new Vector3(0f, 11f, 80f), new Color(0.35f, 0.95f, 1f), 12f, 3.8f);
            Lamp(root, new Vector3(0f, 11f, 98f), new Color(1f, 0.3f, 0.7f), 12f, 3.4f);
            Lamp(root, new Vector3(0f, 5.2f, 136f), new Color(1f, 0.7f, 0.4f), 14f, 3.6f);
            Lamp(root, new Vector3(2.7f, 6.2f, 135.2f), new Color(0.3f, 0.9f, 1f), 7f, 2.2f);
            Lamp(root, new Vector3(0f, 5.4f, 162f), new Color(1f, 0.86f, 0.6f), 14f, 4.2f);
            Lamp(root, new Vector3(0f, 8f, 196f), new Color(1f, 0.25f, 0.45f), 18f, 4f);
            Lamp(root, new Vector3(0f, 4.6f, 226f), new Color(1f, 0.62f, 0.38f), 10f, 2.8f);
            Lamp(root, new Vector3(-10f, 3.2f, 226f), new Color(0.25f, 0.4f, 0.55f), 5f, 0.7f);
            Lamp(root, new Vector3(0f, 9f, 262f), new Color(0.82f, 0.88f, 0.95f), 22f, 3.2f);
            Lamp(root, new Vector3(8f, 4f, 276f), new Color(0.7f, 0.78f, 0.88f), 8f, 1.4f);

            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/Settings/MovementSettings.asset");
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/SteambloodControls.inputactions");
            BuildPlayer(settings, actions, new Vector3(0f, 0.08f, 6f), new Color(0.03f, 0.02f, 0.018f));
            Pickup(0, "PickupPistol", "пистолет", "Пистолет", new Vector3(1.4f, 0.9f, 8f), new Color(1f, 0.78f, 0.32f));
            Pickup(1, "PickupRifle", "винтовку", "Винтовка", new Vector3(-1.6f, 0.9f, 160f), new Color(1f, 0.48f, 0.18f));
            Pickup(2, "PickupShotgun", "дробовик", "Дробовик", new Vector3(1.5f, 0.9f, 164f), new Color(0.35f, 0.9f, 0.95f));
            Finish(draft, scene, FortPath, 0, 0, 0, 2, 5, 3, 2, 2, 0, 1, 1, 3, false, true, true);
        }

        static void Finish(Draft draft, UnityEngine.SceneManagement.Scene scene, string path, int neon, int drones, int dischargers, int giants, int hybrids, int allies, int secrets, int lifts, int electric, int presses, int shredders, int doors, bool generator, bool executioner, bool almight)
        {
            var check = new GameObject("CampaignRouteCheck").AddComponent<CampaignRouteCheck>();
            check.spans = draft.spans.ToArray();
            check.samples = draft.samples.ToArray();
            check.lines = draft.lines.ToArray();
            check.neon = neon;
            check.drones = drones;
            check.dischargers = dischargers;
            check.giants = giants;
            check.hybrids = hybrids;
            check.allies = allies;
            check.secrets = secrets;
            check.lifts = lifts;
            check.electric = electric;
            check.presses = presses;
            check.shredders = shredders;
            check.doors = doors;
            check.generator = generator;
            check.executioner = executioner;
            check.almight = almight;
            EditorSceneManager.SaveScene(scene, path);
            AppendBuild(path);
            AssetDatabase.SaveAssets();
            Debug.Log("STEAMBLOOD " + path + " saved.");
        }

        static UnityEngine.SceneManagement.Scene Open()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !string.IsNullOrEmpty(active.path))
                EditorSceneManager.SaveScene(active);
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static void Hall(Transform root, string name, float z0, float z1, float inner, float height, float floorTop, bool roof, float overlap, Material wall, Material trim, Material floorMat, Material roofMat)
        {
            float x = inner * 0.5f + 0.3f;
            float z = (z0 + z1) * 0.5f;
            float len = z1 - z0;
            Box(root, name + "Left", new Vector3(-x, floorTop + height * 0.5f, z), new Vector3(0.6f, height, len + overlap), wall);
            Box(root, name + "Right", new Vector3(x, floorTop + height * 0.5f, z), new Vector3(0.6f, height, len + overlap), trim);
            Box(root, name + "Floor", new Vector3(0f, floorTop - 0.5f, z), new Vector3(inner + 1.4f, 1f, len), floorMat);
            if (roof)
                Box(root, name + "Roof", new Vector3(0f, floorTop + height + 0.15f, z), new Vector3(inner + 1.6f, 0.3f, len), roofMat);
        }

        static void Seal(Transform root, Draft draft, float z, float narrow, float wide, float height, bool wideBefore, float floorY, Material mat)
        {
            float from = narrow * 0.5f + 0.15f;
            float to = wide * 0.5f + 0.7f;
            float width = to - from;
            if (width < 0.3f)
                return;
            float mid = (from + to) * 0.5f;
            Box(root, "Seal", new Vector3(mid, floorY + height * 0.5f, z), new Vector3(width, height, 0.7f), mat);
            Box(root, "Seal", new Vector3(-mid, floorY + height * 0.5f, z), new Vector3(width, height, 0.7f), mat);
            draft.lines.Add(new LineProbe
            {
                origin = new Vector3(mid, floorY + 1.5f, wideBefore ? z - 1.6f : z + 1.6f),
                direction = new Vector3(0f, 0f, wideBefore ? 1f : -1f),
                distance = 2.6f,
                expectHit = true
            });
        }

        static void Gateway(Transform root, float z, float passage, float top, float floorTop, Material mat)
        {
            float gap = 1.42f;
            float half = passage * 0.5f;
            float jamb = half - gap;
            float y0 = floorTop;
            float y1 = floorTop + top;
            if (jamb > 0.2f)
            {
                float mid = (half + gap) * 0.5f;
                Box(root, "Jamb", new Vector3(mid, (y0 + y1) * 0.5f, z), new Vector3(jamb, y1 - y0, 0.6f), mat);
                Box(root, "Jamb", new Vector3(-mid, (y0 + y1) * 0.5f, z), new Vector3(jamb, y1 - y0, 0.6f), mat);
            }
            float lintel = y1 - (y0 + 2.62f);
            if (lintel > 0.2f)
                Box(root, "Lintel", new Vector3(0f, y0 + 2.62f + lintel * 0.5f, z), new Vector3(gap * 2f + 0.4f, lintel, 0.6f), mat);
        }

        static void Bulkhead(Transform root, float z, float width, float y0, float y1, Material mat)
        {
            if (y1 - y0 < 0.25f)
                return;
            Box(root, "Bulkhead", new Vector3(0f, (y0 + y1) * 0.5f, z), new Vector3(width, y1 - y0, 0.55f), mat);
        }

        static void Cap(Transform root, string name, float z, float inner, float height, float floorTop, Material mat)
        {
            Box(root, name, new Vector3(0f, floorTop + height * 0.5f, z), new Vector3(inner + 1.2f, height, 0.6f), mat);
        }

        static void CeilingHole(Transform root, float z0, float z1, float y, float hole0, float hole1, float holeX, Material mat)
        {
            float width = 9.4f;
            Box(root, "CeilRear", new Vector3(0f, y, (z0 + hole0) * 0.5f), new Vector3(width, 0.3f, hole0 - z0), mat);
            Box(root, "CeilFront", new Vector3(0f, y, (hole1 + z1) * 0.5f), new Vector3(width, 0.3f, z1 - hole1), mat);
            float side = (width * 0.5f - holeX);
            float mid = holeX + side * 0.5f;
            float len = hole1 - hole0;
            Box(root, "CeilLeft", new Vector3(-mid, y, (hole0 + hole1) * 0.5f), new Vector3(side, 0.3f, len), mat);
            Box(root, "CeilRight", new Vector3(mid, y, (hole0 + hole1) * 0.5f), new Vector3(side, 0.3f, len), mat);
        }

        static void SideRoom(Transform root, Draft draft, string wallName, float wallX, float z0, float z1, float depth, bool positive, float lintelBottom, Material shell, Material trim, bool clearOpening)
        {
            CutGap(root, wallName, z0, z1, shell);
            float sign = positive ? 1f : -1f;
            float x0 = wallX + sign * 0.25f;
            float x1 = wallX + sign * depth;
            float midX = (x0 + x1) * 0.5f;
            float span = Mathf.Abs(x1 - x0);
            float z = (z0 + z1) * 0.5f;
            float len = z1 - z0;
            Box(root, "SideFront", new Vector3(midX, 3.5f, z0), new Vector3(span, 7f, 0.5f), shell);
            Box(root, "SideRear", new Vector3(midX, 3.5f, z1), new Vector3(span, 7f, 0.5f), shell);
            Box(root, "SideBack", new Vector3(x1, 3.5f, z), new Vector3(0.5f, 7f, len + 0.5f), shell);
            Box(root, "SideRoof", new Vector3(midX, 7.15f, z), new Vector3(span + 0.4f, 0.3f, len + 0.5f), shell);
            Box(root, "SideFloor", new Vector3(midX, -0.5f, z), new Vector3(span + 0.4f, 1f, len), shell);
            float lintel = 7f - lintelBottom;
            Box(root, "SideLintel", new Vector3(wallX, lintelBottom + lintel * 0.5f, z), new Vector3(0.7f, lintel, len + 0.3f), trim);
            if (!clearOpening)
                return;
            draft.lines.Add(new LineProbe
            {
                origin = new Vector3(x1 - sign * 1.1f, 1.2f, z),
                direction = new Vector3(-sign, 0f, 0f),
                distance = depth + 0.5f,
                expectHit = false
            });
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
            Segment(root, wallName + "A", x, y, z0, gap0, thick, height, mat);
            Segment(root, wallName + "B", x, y, gap1, z1, thick, height, mat);
        }

        static void Segment(Transform root, string name, float x, float y, float z0, float z1, float thick, float height, Material mat)
        {
            if (z1 - z0 < 0.2f)
                return;
            Box(root, name, new Vector3(x, y, (z0 + z1) * 0.5f), new Vector3(thick, height, z1 - z0), mat);
        }

        static void Secret(Transform root, string name, Vector3 pos, bool water, bool upgrade)
        {
            var zone = Trigger(root, name, pos, new Vector3(1.8f, 2f, 1.8f)).AddComponent<SecretZone>();
            zone.water = water;
            zone.grantUpgrade = upgrade;
        }

        static RideLift Lift(Transform root, string name, Vector3 center, Vector3 size, float travel, Material mat)
        {
            var deck = new GameObject(name).transform;
            deck.SetParent(root, false);
            deck.position = center;
            Box(deck, "Deck", center, size, mat);
            var pad = new GameObject("Pad");
            pad.transform.SetParent(deck, false);
            pad.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var box = pad.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(Mathf.Max(1.8f, size.x - 0.25f), 1.4f, Mathf.Max(1.8f, size.z - 0.25f));
            var lift = pad.AddComponent<RideLift>();
            lift.travel = travel;
            return lift;
        }

        static Door MakeDoor(Transform root, string prefab, Vector3 pos, float yaw, float meshW, float meshH, float meshT, bool locked)
        {
            var go = Prop(root, prefab, pos, yaw);
            if (go == null)
                go = Box(root, prefab, pos, new Vector3(2.8f, 2.6f, 0.4f), null);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);
            go.transform.localScale = new Vector3(2.9f / meshW, 0.42f / meshT, 2.6f / meshH);
            var door = go.AddComponent<Door>();
            door.locked = locked;
            return door;
        }

        static void Sign(Transform root, Vector3 pos, Vector3 scale, Material mat, float yaw)
        {
            var go = Box(root, "Sign", pos, scale, mat);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        static void Breakable(Transform root, string prefab, string name, Vector3 pos)
        {
            var go = Prop(root, prefab, pos);
            if (go == null)
                return;
            go.name = name;
            var prop = go.GetComponent<Destructible>();
            if (prop == null)
                prop = go.AddComponent<Destructible>();
            prop.kind = PropKind.Cyber;
            prop.dropChance = 0.2f;
        }

        static GameObject Prop(Transform root, string prefab, Vector3 position, float yaw = 0f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Environment/" + prefab + ".prefab");
            if (asset == null)
                return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);
            return go;
        }

        static GameObject Zone<T>(Transform root, string name, Vector3 position, Vector3 size) where T : Component
        {
            var go = Trigger(root, name, position, size);
            go.AddComponent<T>();
            return go;
        }

        static T Enemy<T>(Transform parent, string name, Vector3 position) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go.AddComponent<T>();
        }

        static void Ally(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<AllyHybrid>();
        }

        static void Gate(Transform arena, Vector3 pos, Vector3 scale, Material mat)
        {
            Box(arena, "ArenaGate", pos, scale, mat).AddComponent<ArenaGate>();
        }

        static void Lamp(Transform root, Vector3 position, Color color, float range, float intensity)
        {
            var go = new GameObject("GuideLight");
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        static void Strip(Transform root, Material mat, Vector3 position, Vector3 scale)
        {
            Box(root, "NeonStrip", position, scale, mat);
        }

        static void Rain(Transform root, Vector3 pos, Vector3 area)
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 1.35f;
            main.startSpeed = 0.4f;
            main.startSize = 0.04f;
            main.startColor = new Color(0.68f, 0.82f, 1f, 0.45f);
            main.gravityModifier = 2.6f;
            main.maxParticles = 1600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 300f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(new Color(0.75f, 0.88f, 1f, 0.55f));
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

        static Material Load(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        static void Fog(Color color, float density, Color ambient)
        {
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = color;
            RenderSettings.fogDensity = density;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
        }

        static void Sun(Color color, float intensity, Vector3 euler)
        {
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = color;
            sun.intensity = intensity;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(euler);
            RenderSettings.sun = sun;
        }

        static void BuildPlayer(MovementSettings settings, InputActionAsset actions, Vector3 position, Color sky)
        {
            var player = new GameObject("Player");
            player.layer = 2;
            player.transform.position = position;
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
                visual.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }

            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = sky;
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
            canvasGo.AddComponent<HUDController>().BuildChildren();

            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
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
