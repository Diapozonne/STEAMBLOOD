using UnityEngine;

namespace Steamblood
{
    public static class BossRoute
    {
        static readonly Color Brass = new Color(0.62f, 0.42f, 0.22f);
        static readonly Color Copper = new Color(0.52f, 0.26f, 0.16f);
        static readonly Color Dark = new Color(0.14f, 0.11f, 0.1f);
        static readonly Color Neon = new Color(0.25f, 0.9f, 0.95f);
        static readonly Color Magenta = new Color(0.95f, 0.18f, 0.55f);

        public static void Ensure()
        {
            OpenFinale();
            if (GameObject.Find("BossWing") != null)
            {
                SleepArenas();
                return;
            }

            var factory = GameObject.Find("Factory");
            var wing = new GameObject("BossWing").transform;
            if (factory != null)
                wing.SetParent(factory.transform, false);

            Box(wing, "RouteFloor", new Vector3(0f, -0.2f, 160f), new Vector3(32f, 0.4f, 200f), Dark);

            Passage(wing, "ToKotel", 120.4f, 8f);
            Hall(wing, "BlockpostKotel", 132.5f, Brass, Copper);
            var kotelPost = Services(wing, "CheckpointZone3", "ShopZone3", "UpgradeZone3", 132.5f, Neon);
            Passage(wing, "ToKotelArena", 145f, 8f);
            var kotelArena = Arena(wing, "BossArenaKotel", 163f, new Color(0.45f, 0.26f, 0.12f), Copper);
            Spawn<BossKotel>(kotelArena.transform, "Kotel", new Vector3(0f, 0f, 165f));
            Spawn<SteamWorker>(kotelArena.transform, "Kotel Helper A", new Vector3(-5f, 0f, 158f));
            Spawn<SteamWorker>(kotelArena.transform, "Kotel Helper B", new Vector3(5f, 0f, 158f));
            Gate(kotelArena.transform, "GateFront", 163f - 13.8f);
            Gate(kotelArena.transform, "GateBack", 163f + 13.8f);
            kotelArena.AddComponent<BossArena>();
            kotelPost.nextBoss = kotelArena.GetComponent<BossArena>();

            Passage(wing, "ToGenerator", 181.5f, 8f);
            Hall(wing, "BlockpostGenerator", 193.5f, Dark, Magenta);
            var genPost = Services(wing, "CheckpointZone4", "ShopZone4", "UpgradeZone4", 193.5f, Magenta);
            Passage(wing, "ToGeneratorArena", 206f, 8f);
            var genArena = Arena(wing, "BossArenaGenerator", 224f, Dark, Neon);
            Spawn<BossGenerator>(genArena.transform, "Generator", new Vector3(0f, 0f, 226f));
            Spawn<NeonSoldier>(genArena.transform, "Generator Helper A", new Vector3(-5f, 0f, 219f));
            Spawn<NeonSoldier>(genArena.transform, "Generator Helper B", new Vector3(5f, 0f, 219f));
            Gate(genArena.transform, "GateFront", 224f - 13.8f);
            Gate(genArena.transform, "GateBack", 224f + 13.8f);
            genArena.AddComponent<BossArena>();
            genPost.nextBoss = genArena.GetComponent<BossArena>();
            SleepArenas();
        }

        static void SleepArenas()
        {
            var arenas = Object.FindObjectsByType<BossArena>(FindObjectsInactive.Include);
            for (int i = 0; i < arenas.Length; i++)
            {
                if (arenas[i] == null)
                    continue;
                var enemies = arenas[i].GetComponentsInChildren<EnemyBase>(true);
                for (int e = 0; e < enemies.Length; e++)
                    enemies[e].gameObject.SetActive(false);
                var gates = arenas[i].GetComponentsInChildren<ArenaGate>(true);
                for (int g = 0; g < gates.Length; g++)
                    gates[g].gameObject.SetActive(false);
            }
        }

        static void OpenFinale()
        {
            var wall = GameObject.Find("FinaleBack");
            if (wall != null && wall.transform.localScale.x > 6f)
            {
                wall.transform.position = new Vector3(-2.9f, 4f, 115.8f);
                wall.transform.localScale = new Vector3(2.6f, 8f, 0.5f);
            }
            if (GameObject.Find("FinaleBackRight") != null)
                return;
            var parent = wall != null ? wall.transform.parent : null;
            if (parent == null)
            {
                var factory = GameObject.Find("Factory");
                if (factory == null)
                    return;
                parent = factory.transform;
            }
            Box(parent, "FinaleBackRight", new Vector3(2.9f, 4f, 115.8f), new Vector3(2.6f, 8f, 0.5f), Copper);
        }

        static void Passage(Transform parent, string name, float z, float length)
        {
            Box(parent, name + "L", new Vector3(-2.4f, 4f, z), new Vector3(0.5f, 8f, length), Brass);
            Box(parent, name + "R", new Vector3(2.4f, 4f, z), new Vector3(0.5f, 8f, length), Brass);
            Box(parent, name + "Roof", new Vector3(0f, 8.2f, z), new Vector3(4.8f, 0.3f, length), Dark);
        }

        static void Hall(Transform parent, string name, float z, Color wall, Color trim)
        {
            Box(parent, name + "Left", new Vector3(-6.7f, 4f, z), new Vector3(0.5f, 8f, 16f), wall);
            Box(parent, name + "Right", new Vector3(6.7f, 4f, z), new Vector3(0.5f, 8f, 16f), wall);
            Box(parent, name + "FrontL", new Vector3(-4.4f, 4f, z - 7.8f), new Vector3(4.6f, 8f, 0.5f), trim);
            Box(parent, name + "FrontR", new Vector3(4.4f, 4f, z - 7.8f), new Vector3(4.6f, 8f, 0.5f), trim);
            Box(parent, name + "BackL", new Vector3(-4.8f, 4f, z + 7.8f), new Vector3(4.2f, 8f, 0.5f), trim);
            Box(parent, name + "BackR", new Vector3(4.8f, 4f, z + 7.8f), new Vector3(4.2f, 8f, 0.5f), trim);
            Box(parent, name + "Roof", new Vector3(0f, 8.2f, z), new Vector3(13.4f, 0.3f, 16f), Dark);
        }

        static CheckpointZone Services(Transform parent, string checkpointName, string shopName, string upgradeName, float z, Color lamp)
        {
            Box(parent, checkpointName + "Beam", new Vector3(0f, 2.7f, z - 4f), new Vector3(4.8f, 0.16f, 0.16f), lamp);
            var checkpoint = Trigger(parent, checkpointName, new Vector3(0f, 1.4f, z - 4f), new Vector3(6f, 2.8f, 1.8f));
            var zone = checkpoint.AddComponent<CheckpointZone>();
            Box(parent, shopName + "Counter", new Vector3(-5.2f, 0.7f, z), new Vector3(1.5f, 1.4f, 1.2f), Copper);
            Trigger(parent, shopName, new Vector3(-4f, 1.2f, z), new Vector3(1.8f, 2.4f, 1.8f)).AddComponent<ShopZone>();
            Box(parent, upgradeName + "Bench", new Vector3(5.2f, 0.7f, z), new Vector3(1.5f, 1.4f, 1.2f), Brass);
            Trigger(parent, upgradeName, new Vector3(4f, 1.2f, z), new Vector3(1.8f, 2.4f, 1.8f)).AddComponent<UpgradeZone>();
            return zone;
        }

        static GameObject Arena(Transform parent, string name, float z, Color wall, Color trim)
        {
            Box(parent, name + "Left", new Vector3(-12f, 4f, z), new Vector3(0.5f, 8f, 28f), wall);
            Box(parent, name + "Right", new Vector3(12f, 4f, z), new Vector3(0.5f, 8f, 28f), wall);
            Box(parent, name + "FrontL", new Vector3(-7.2f, 4f, z - 13.8f), new Vector3(9.6f, 8f, 0.5f), trim);
            Box(parent, name + "FrontR", new Vector3(7.2f, 4f, z - 13.8f), new Vector3(9.6f, 8f, 0.5f), trim);
            Box(parent, name + "BackL", new Vector3(-7.2f, 4f, z + 13.8f), new Vector3(9.6f, 8f, 0.5f), trim);
            Box(parent, name + "BackR", new Vector3(7.2f, 4f, z + 13.8f), new Vector3(9.6f, 8f, 0.5f), trim);
            Box(parent, name + "Roof", new Vector3(0f, 8.2f, z), new Vector3(24f, 0.3f, 28f), Dark);
            return Trigger(parent, name, new Vector3(0f, 1.6f, z), new Vector3(20f, 4f, 22f));
        }

        static void Gate(Transform parent, string name, float z)
        {
            var gate = Box(parent, name, new Vector3(0f, 4f, z), new Vector3(5.4f, 8f, 0.6f), new Color(0.2f, 0.16f, 0.12f));
            gate.AddComponent<ArenaGate>();
            gate.SetActive(false);
        }

        static T Spawn<T>(Transform parent, string objectName, Vector3 position) where T : EnemyBase
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity;
            return go.AddComponent<T>();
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
