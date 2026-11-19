using UnityEngine;

namespace Steamblood
{
    public class CourtyardWake : MonoBehaviour
    {
        bool woke;

        void OnTriggerEnter(Collider other)
        {
            Wake(other);
        }

        void OnTriggerStay(Collider other)
        {
            Wake(other);
        }

        void Wake(Collider other)
        {
            if (woke || other == null || other.GetComponentInParent<PlayerMotor>() == null)
                return;
            woke = true;
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(true);
        }
    }

    public static class FortressRoute
    {
        static readonly Color Brass = new Color(0.62f, 0.42f, 0.22f);
        static readonly Color Neon = new Color(0.25f, 0.9f, 0.95f);
        static readonly Color Iron = new Color(0.18f, 0.16f, 0.17f);
        static readonly Color Smooth = new Color(0.78f, 0.8f, 0.84f);
        static readonly Color Dark = new Color(0.1f, 0.09f, 0.1f);

        public static void Ensure()
        {
            if (GameObject.Find("AlmightHall") != null)
                return;
            var wing = GameObject.Find("BossWing");
            if (wing == null)
                return;
            var root = new GameObject("Fortress").transform;
            root.SetParent(wing.transform, false);

            Box(root, "FortressGround", new Vector3(0f, -0.2f, 400f), new Vector3(70f, 0.4f, 160f), Dark);
            Box(root, "FortressHigh", new Vector3(0f, 7.8f, 560f), new Vector3(64f, 0.4f, 150f), Dark);

            Passage(root, 330f, 0f);
            Courtyard(root);
            Halls(root);
            Ascent(root);
            var post = Blockpost(root);
            var arena = Throne(root);
            post.nextBoss = arena;
        }

        static void Courtyard(Transform root)
        {
            const float z = 390f;
            WallRing(root, "Court", z, 22f, 18f, 6f, Brass, Neon);
            Box(root, "CourtScreen", new Vector3(0f, 6f, z + 16f), new Vector3(6f, 3.5f, 0.2f), new Color(0.02f, 0.02f, 0.03f));
            var wakeGo = Trigger(root, "CourtyardWake", new Vector3(0f, 2f, z), new Vector3(40f, 6f, 32f));
            wakeGo.AddComponent<CourtyardWake>();
            var wake = wakeGo.transform;
            Actor<SteamAutomaton>(wake, "Steam Automaton", new Vector3(-12f, 0f, z + 4f));
            Actor<CyberAutomaton>(wake, "Cyber Automaton", new Vector3(12f, 0f, z + 4f));
            Actor<HybridAutomaton>(wake, "Hybrid Automaton", new Vector3(0f, 0f, z + 12f));
            Actor<AllyHybrid>(wake, "Ally A", new Vector3(-6f, 0f, z - 8f));
            Actor<AllyHybrid>(wake, "Ally B", new Vector3(-2f, 0f, z - 6f));
            Actor<AllyHybrid>(wake, "Ally C", new Vector3(2f, 0f, z - 6f));
            Actor<AllyHybrid>(wake, "Ally D", new Vector3(6f, 0f, z - 8f));
            for (int i = 0; i < wake.childCount; i++)
                wake.GetChild(i).gameObject.SetActive(false);
        }

        static void Halls(Transform root)
        {
            Box(root, "HallLeft", new Vector3(-6f, 4f, 455f), new Vector3(0.6f, 8f, 36f), Iron);
            Box(root, "HallRight", new Vector3(6f, 4f, 455f), new Vector3(0.6f, 8f, 36f), Iron);
            Box(root, "HallNeon", new Vector3(0f, 7.4f, 455f), new Vector3(0.2f, 0.15f, 34f), Neon);
            Box(root, "HallBrass", new Vector3(-5.4f, 2f, 455f), new Vector3(0.15f, 0.4f, 34f), Brass);
            Actor<HybridEnemy>(root, "Hybrid A", new Vector3(-2f, 0f, 444f));
            Actor<HybridEnemy>(root, "Hybrid B", new Vector3(2.2f, 0f, 452f));
            Actor<HybridEnemy>(root, "Hybrid C", new Vector3(-1.5f, 0f, 462f));
            Actor<HybridEnemy>(root, "Hybrid D", new Vector3(1.8f, 0f, 470f));
        }

        static void Ascent(Transform root)
        {
            var ramp = Box(root, "LiftRamp", new Vector3(0f, 4f, 492f), new Vector3(8f, 0.8f, 30f), Brass);
            ramp.transform.rotation = Quaternion.Euler(-16f, 0f, 0f);
            Box(root, "LiftWallL", new Vector3(-4.6f, 6f, 492f), new Vector3(0.4f, 12f, 30f), Iron);
            Box(root, "LiftWallR", new Vector3(4.6f, 6f, 492f), new Vector3(0.4f, 12f, 30f), Iron);
            Box(root, "LiftNeon", new Vector3(0f, 11f, 492f), new Vector3(0.15f, 0.15f, 28f), Neon);
            Box(root, "LiftCage", new Vector3(-8f, 2f, 488f), new Vector3(2.4f, 3.4f, 2.4f), Smooth);
        }

        static CheckpointZone Blockpost(Transform root)
        {
            const float z = 528f;
            const float y = 8f;
            Box(root, "FinalHallL", new Vector3(-8f, y + 4f, z), new Vector3(0.5f, 8f, 16f), Smooth);
            Box(root, "FinalHallR", new Vector3(8f, y + 4f, z), new Vector3(0.5f, 8f, 16f), Smooth);
            Box(root, "CheckpointZone6Beam", new Vector3(0f, y + 2.8f, z), new Vector3(5f, 0.16f, 0.16f), Neon);
            var checkpoint = Trigger(root, "CheckpointZone6", new Vector3(0f, y + 1.4f, z), new Vector3(6f, 2.8f, 1.8f));
            var zone = checkpoint.AddComponent<CheckpointZone>();
            Box(root, "ShopZone5Counter", new Vector3(-6f, y + 0.7f, z + 2f), new Vector3(1.6f, 1.4f, 1.2f), Brass);
            Trigger(root, "ShopZone5", new Vector3(-6f, y + 1.2f, z + 2f), new Vector3(1.8f, 2.4f, 1.8f)).AddComponent<ShopZone>();
            Box(root, "UpgradeZone5Bench", new Vector3(6f, y + 0.7f, z + 2f), new Vector3(1.6f, 1.4f, 1.2f), Neon);
            Trigger(root, "UpgradeZone5", new Vector3(6f, y + 1.2f, z + 2f), new Vector3(1.8f, 2.4f, 1.8f)).AddComponent<UpgradeZone>();
            return zone;
        }

        static BossArena Throne(Transform root)
        {
            const float z = 575f;
            const float y = 8f;
            Box(root, "AlmightHallL", new Vector3(-18f, y + 6f, z), new Vector3(0.6f, 12f, 42f), Smooth);
            Box(root, "AlmightHallR", new Vector3(18f, y + 6f, z), new Vector3(0.6f, 12f, 42f), Smooth);
            Box(root, "AlmightHallFrontL", new Vector3(-11f, y + 6f, z - 20.5f), new Vector3(14f, 12f, 0.6f), Smooth);
            Box(root, "AlmightHallFrontR", new Vector3(11f, y + 6f, z - 20.5f), new Vector3(14f, 12f, 0.6f), Smooth);
            Box(root, "AlmightHallBack", new Vector3(0f, y + 6f, z + 20.5f), new Vector3(36f, 12f, 0.6f), Smooth);
            Box(root, "AlmightHallRoof", new Vector3(0f, y + 12.2f, z), new Vector3(36f, 0.4f, 42f), Smooth);
            Column(root, new Vector3(-8f, y + 3f, z - 6f));
            Column(root, new Vector3(8f, y + 3f, z - 6f));
            Column(root, new Vector3(-10f, y + 3f, z + 6f));
            Column(root, new Vector3(10f, y + 3f, z + 6f));
            Box(root, "AlmightLeverL", new Vector3(-14f, y + 1.2f, z - 4f), new Vector3(0.3f, 1.8f, 0.3f), Brass);
            Box(root, "AlmightLeverR", new Vector3(14f, y + 1.2f, z - 4f), new Vector3(0.3f, 1.8f, 0.3f), Brass);

            var arenaGo = Trigger(root, "AlmightHall", new Vector3(0f, y + 2f, z), new Vector3(32f, 8f, 36f));
            var gate = Box(arenaGo.transform, "AlmightGate", new Vector3(0f, y + 6f, z - 20.5f), new Vector3(8f, 12f, 0.7f), Smooth);
            gate.AddComponent<ArenaGate>();
            gate.SetActive(false);
            var boss = new GameObject("Almight");
            boss.transform.SetParent(arenaGo.transform, false);
            boss.transform.position = new Vector3(0f, y, z + 6f);
            boss.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            boss.AddComponent<BossAlmight>();
            boss.SetActive(false);
            return arenaGo.AddComponent<BossArenaAlmight>();
        }

        static void Passage(Transform root, float z, float y)
        {
            Box(root, "ToFortressL", new Vector3(-3f, y + 4f, z), new Vector3(0.5f, 8f, 16f), Brass);
            Box(root, "ToFortressR", new Vector3(3f, y + 4f, z), new Vector3(0.5f, 8f, 16f), Brass);
            Box(root, "ToFortressNeon", new Vector3(0f, y + 7.6f, z), new Vector3(0.12f, 0.12f, 14f), Neon);
        }

        static void WallRing(Transform root, string name, float z, float halfX, float halfZ, float height, Color wall, Color trim)
        {
            Box(root, name + "L", new Vector3(-halfX, height * 0.5f, z), new Vector3(0.6f, height, halfZ * 2f), wall);
            Box(root, name + "R", new Vector3(halfX, height * 0.5f, z), new Vector3(0.6f, height, halfZ * 2f), wall);
            GapWall(root, name + "F", z + halfZ, halfX, height, wall);
            GapWall(root, name + "B", z - halfZ, halfX, height, trim);
            Box(root, name + "Strip", new Vector3(0f, height - 0.2f, z), new Vector3(0.12f, 0.12f, halfZ * 2f), Neon);
        }

        static void GapWall(Transform root, string name, float z, float halfX, float height, Color color)
        {
            float side = halfX - 4f;
            Box(root, name + "L", new Vector3(-(4f + side * 0.5f), height * 0.5f, z), new Vector3(side, height, 0.6f), color);
            Box(root, name + "R", new Vector3(4f + side * 0.5f, height * 0.5f, z), new Vector3(side, height, 0.6f), color);
        }

        static void Column(Transform root, Vector3 position)
        {
            Box(root, "Cover", position, new Vector3(1.6f, 6f, 1.6f), Smooth);
        }

        static void Actor<T>(Transform parent, string objectName, Vector3 position) where T : Component
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<T>();
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(color);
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
    }
}
