using UnityEngine;

namespace Steamblood
{
    public static class ExecutionerRoute
    {
        static readonly Color Iron = new Color(0.22f, 0.16f, 0.15f);
        static readonly Color Rust = new Color(0.48f, 0.18f, 0.12f);
        static readonly Color Dark = new Color(0.12f, 0.09f, 0.08f);
        static readonly Color Brass = new Color(0.62f, 0.42f, 0.22f);

        public static void Ensure()
        {
            if (GameObject.Find("BossArenaExecutioner") != null)
                return;
            var wing = GameObject.Find("BossWing");
            if (wing == null)
                return;
            var parent = wing.transform;

            Box(parent, "ExecutionerFloor", new Vector3(0f, -0.2f, 300f), new Vector3(36f, 0.4f, 90f), Dark);
            Box(parent, "ExecutionerBypass", new Vector3(24f, -0.2f, 240f), new Vector3(18f, 0.4f, 100f), Dark);
            Box(parent, "ExecutionerBypassWall", new Vector3(16.2f, 3f, 240f), new Vector3(0.4f, 6f, 90f), Iron);

            Passage(parent, 252f);
            Hall(parent, 266f);
            var post = Checkpoint(parent, 266f);
            var arena = Arena(parent, 292f);
            var bossGo = new GameObject("Executioner");
            bossGo.transform.SetParent(arena.transform, false);
            bossGo.transform.position = new Vector3(0f, 0f, 296f);
            bossGo.AddComponent<BossExecutioner>();
            Gate(arena.transform, "ExecutionerGateFront", 292f - 16.2f);
            Gate(arena.transform, "ExecutionerGateBack", 292f + 16.2f);
            var fight = arena.AddComponent<BossArena>();
            var hazards = arena.AddComponent<ExecutionerArena>();
            hazards.Build(new Vector3(0f, 0f, 292f));
            post.nextBoss = fight;
            bossGo.SetActive(false);
        }

        static void Passage(Transform parent, float z)
        {
            Box(parent, "ToExecutionerL", new Vector3(-2.4f, 4f, z), new Vector3(0.5f, 8f, 10f), Brass);
            Box(parent, "ToExecutionerR", new Vector3(2.4f, 4f, z), new Vector3(0.5f, 8f, 10f), Brass);
        }

        static void Hall(Transform parent, float z)
        {
            Box(parent, "ExecutionerHallL", new Vector3(-6.7f, 4f, z), new Vector3(0.5f, 8f, 14f), Iron);
            Box(parent, "ExecutionerHallR", new Vector3(6.7f, 4f, z), new Vector3(0.5f, 8f, 14f), Iron);
            Box(parent, "ExecutionerHallRoof", new Vector3(0f, 8.2f, z), new Vector3(13.4f, 0.3f, 14f), Dark);
        }

        static CheckpointZone Checkpoint(Transform parent, float z)
        {
            Box(parent, "CheckpointZone5Beam", new Vector3(0f, 2.7f, z), new Vector3(4.8f, 0.16f, 0.16f), Rust);
            var go = Trigger(parent, "CheckpointZone5", new Vector3(0f, 1.4f, z), new Vector3(6f, 2.8f, 1.8f));
            return go.AddComponent<CheckpointZone>();
        }

        static GameObject Arena(Transform parent, float z)
        {
            Box(parent, "ExecutionerLeft", new Vector3(-14f, 5f, z), new Vector3(0.6f, 10f, 34f), Iron);
            Box(parent, "ExecutionerRight", new Vector3(14f, 5f, z), new Vector3(0.6f, 10f, 34f), Iron);
            Box(parent, "ExecutionerFrontL", new Vector3(-8.4f, 5f, z - 16.7f), new Vector3(11f, 10f, 0.6f), Rust);
            Box(parent, "ExecutionerFrontR", new Vector3(8.4f, 5f, z - 16.7f), new Vector3(11f, 10f, 0.6f), Rust);
            Box(parent, "ExecutionerBackL", new Vector3(-8.4f, 5f, z + 16.7f), new Vector3(11f, 10f, 0.6f), Rust);
            Box(parent, "ExecutionerBackR", new Vector3(8.4f, 5f, z + 16.7f), new Vector3(11f, 10f, 0.6f), Rust);
            Box(parent, "ExecutionerRoof", new Vector3(0f, 10.2f, z), new Vector3(28f, 0.4f, 34f), Dark);
            return Trigger(parent, "BossArenaExecutioner", new Vector3(0f, 1.6f, z), new Vector3(24f, 5f, 28f));
        }

        static void Gate(Transform parent, string name, float z)
        {
            var gate = Box(parent, name, new Vector3(0f, 5f, z), new Vector3(6.2f, 10f, 0.7f), new Color(0.18f, 0.12f, 0.1f));
            gate.AddComponent<ArenaGate>();
            gate.SetActive(false);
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
