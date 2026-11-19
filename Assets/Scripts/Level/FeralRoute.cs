using UnityEngine;

namespace Steamblood
{
    public static class FeralRoute
    {
        static readonly Color Brass = new Color(0.62f, 0.42f, 0.22f);
        static readonly Color Copper = new Color(0.52f, 0.26f, 0.16f);
        static readonly Color Dark = new Color(0.14f, 0.11f, 0.1f);
        static readonly Color Neon = new Color(0.25f, 0.9f, 0.95f);
        static readonly Color Magenta = new Color(0.95f, 0.18f, 0.55f);

        public static void Ensure()
        {
            OpenSideDoor();
            if (GameObject.Find("BrawlZone") != null)
                return;

            var factory = GameObject.Find("Factory");
            var wing = new GameObject("FeralWing").transform;
            if (factory != null)
                wing.SetParent(factory.transform, false);

            Box(wing, "FeralFloor", new Vector3(30f, -0.2f, 76f), new Vector3(56f, 0.4f, 22f), Dark);
            Box(wing, "SideGapLamp", new Vector3(7.4f, 2.4f, 76f), new Vector3(0.16f, 0.16f, 2.4f), Magenta);

            Box(wing, "SideCorrL", new Vector3(12f, 4f, 74.2f), new Vector3(12f, 8f, 0.4f), Brass);
            Box(wing, "SideCorrR", new Vector3(12f, 4f, 77.8f), new Vector3(12f, 8f, 0.4f), Brass);
            Box(wing, "SideCorrRoof", new Vector3(12f, 8.2f, 76f), new Vector3(12f, 0.3f, 4f), Dark);

            HallX(wing, "BrawlHall", 24f, Brass, Copper);
            var brawl = Trigger(wing, "BrawlZone", new Vector3(24f, 1.5f, 76f), new Vector3(12f, 4f, 12f));
            Spawn<SteamWorker>(brawl.transform, "Brawl Steam A", new Vector3(23.2f, 0f, 75.5f));
            Spawn<SteamWorker>(brawl.transform, "Brawl Steam B", new Vector3(23.2f, 0f, 76.5f));
            Spawn<NeonSoldier>(brawl.transform, "Brawl Neon A", new Vector3(24.7f, 0f, 75.5f));
            Spawn<NeonSoldier>(brawl.transform, "Brawl Neon B", new Vector3(24.7f, 0f, 76.5f));
            brawl.AddComponent<CombatZone>();
            Sleep(brawl);

            Box(wing, "BetweenL", new Vector3(35f, 4f, 74.2f), new Vector3(10f, 8f, 0.4f), Dark);
            Box(wing, "BetweenR", new Vector3(35f, 4f, 77.8f), new Vector3(10f, 8f, 0.4f), Dark);
            Box(wing, "BetweenRoof", new Vector3(35f, 8.2f, 76f), new Vector3(10f, 0.3f, 4f), Dark);

            HallX(wing, "FeralHall", 46f, Dark, Neon);
            var feral = Trigger(wing, "FeralZone", new Vector3(46f, 1.5f, 76f), new Vector3(12f, 4f, 12f));
            Spawn<FeralEnemy>(feral.transform, "Feral A", new Vector3(44.2f, 0f, 74.4f));
            Spawn<FeralEnemy>(feral.transform, "Feral B", new Vector3(45.3f, 0f, 74.5f));
            Spawn<FeralEnemy>(feral.transform, "Feral C", new Vector3(44.7f, 0f, 75.4f));
            Spawn<FeralEnemy>(feral.transform, "Feral D", new Vector3(48.2f, 0f, 77.6f));
            Spawn<FeralElite>(feral.transform, "Feral Elite", new Vector3(50f, 0f, 77.6f));
            feral.AddComponent<CombatZone>();
            Sleep(feral);
        }

        static void OpenSideDoor()
        {
            var wall = GameObject.Find("Post2Right");
            if (wall != null && wall.transform.localScale.z > 10f)
            {
                float x = wall.transform.position.x;
                float y = wall.transform.position.y;
                wall.transform.position = new Vector3(x, y, 71.7f);
                wall.transform.localScale = new Vector3(wall.transform.localScale.x, wall.transform.localScale.y, 5.4f);
            }
            if (GameObject.Find("Post2RightB") != null || wall == null)
                return;
            var parent = wall.transform.parent;
            Box(parent, "Post2RightB", new Vector3(wall.transform.position.x, wall.transform.position.y, 80.3f), new Vector3(0.5f, 8f, 5.4f), new Color(0.52f, 0.26f, 0.16f));
        }

        static void HallX(Transform parent, string name, float x, Color wall, Color trim)
        {
            Box(parent, name + "Near", new Vector3(x, 4f, 69.2f), new Vector3(14f, 8f, 0.45f), wall);
            Box(parent, name + "Far", new Vector3(x, 4f, 82.8f), new Vector3(14f, 8f, 0.45f), wall);
            Box(parent, name + "WestL", new Vector3(x - 6.8f, 4f, 71.8f), new Vector3(0.45f, 8f, 5.2f), trim);
            Box(parent, name + "WestR", new Vector3(x - 6.8f, 4f, 80.2f), new Vector3(0.45f, 8f, 5.2f), trim);
            Box(parent, name + "EastL", new Vector3(x + 6.8f, 4f, 71.8f), new Vector3(0.45f, 8f, 5.2f), trim);
            Box(parent, name + "EastR", new Vector3(x + 6.8f, 4f, 80.2f), new Vector3(0.45f, 8f, 5.2f), trim);
            Box(parent, name + "Roof", new Vector3(x, 8.2f, 76f), new Vector3(14f, 0.3f, 14f), Dark);
        }

        static void Sleep(GameObject zone)
        {
            var enemies = zone.GetComponentsInChildren<EnemyBase>(true);
            for (int i = 0; i < enemies.Length; i++)
                enemies[i].gameObject.SetActive(false);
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
