using UnityEngine;

namespace Steamblood
{
    public static class FactoryLayout
    {
        static readonly Color Brass = new Color(0.62f, 0.42f, 0.22f);
        static readonly Color Copper = new Color(0.52f, 0.26f, 0.16f);
        static readonly Color Dark = new Color(0.14f, 0.11f, 0.1f);
        static readonly Color Neon = new Color(0.25f, 0.9f, 0.95f);
        static readonly Color Magenta = new Color(0.95f, 0.18f, 0.55f);

        public static void Ensure()
        {
            var player = Object.FindAnyObjectByType<PlayerMotor>();
            if (player != null && player.GetComponent<PlayerUpgrades>() == null)
                player.gameObject.AddComponent<PlayerUpgrades>();
            if (player != null && player.GetComponent<UpgradePoints>() == null)
                player.gameObject.AddComponent<UpgradePoints>();

            if (GameObject.Find("Factory") == null)
                Build();
            OpenBackDoor();
            if (GameObject.Find("Blockpost2") == null)
                BuildTail();
        }

        static void Build()
        {
            var root = new GameObject("Factory").transform;

            Box(root, "CorridorRoof", new Vector3(0f, 8.2f, 12f), new Vector3(4.6f, 0.3f, 22f), Dark);
            Box(root, "CorridorNeon", new Vector3(0f, 7.9f, 12f), new Vector3(0.12f, 0.12f, 16f), Neon);

            Box(root, "HallLeft", new Vector3(-6.7f, 4f, 32f), new Vector3(0.5f, 8f, 16f), Brass);
            Box(root, "HallRight", new Vector3(6.7f, 4f, 32f), new Vector3(0.5f, 8f, 16f), Brass);
            Box(root, "HallFrontLeft", new Vector3(-4.4f, 4f, 24.2f), new Vector3(4.6f, 8f, 0.5f), Copper);
            Box(root, "HallFrontRight", new Vector3(4.4f, 4f, 24.2f), new Vector3(4.6f, 8f, 0.5f), Copper);
            Box(root, "HallBackLeft", new Vector3(-4.8f, 4f, 39.8f), new Vector3(4.2f, 8f, 0.5f), Copper);
            Box(root, "HallBackRight", new Vector3(4.8f, 4f, 39.8f), new Vector3(4.2f, 8f, 0.5f), Copper);
            Box(root, "HallRoof", new Vector3(0f, 8.2f, 32f), new Vector3(13.4f, 0.3f, 16f), Dark);
            Box(root, "HallNeon", new Vector3(0f, 7.85f, 32f), new Vector3(8f, 0.1f, 0.12f), Magenta);

            Box(root, "PassLeft", new Vector3(-2.4f, 4f, 43f), new Vector3(0.5f, 8f, 6.4f), Brass);
            Box(root, "PassRight", new Vector3(2.4f, 4f, 43f), new Vector3(0.5f, 8f, 6.4f), Brass);
            Box(root, "PassRoof", new Vector3(0f, 8.2f, 43f), new Vector3(4.8f, 0.3f, 6.4f), Dark);

            Box(root, "CyberLeft", new Vector3(-6.7f, 4f, 55f), new Vector3(0.5f, 8f, 18f), Dark);
            Box(root, "CyberRight", new Vector3(6.7f, 4f, 55f), new Vector3(0.5f, 8f, 18f), Dark);
            Box(root, "CyberFrontLeft", new Vector3(-4.6f, 4f, 46.2f), new Vector3(4.6f, 8f, 0.5f), Copper);
            Box(root, "CyberFrontRight", new Vector3(4.6f, 4f, 46.2f), new Vector3(4.6f, 8f, 0.5f), Copper);
            Box(root, "CyberBack", new Vector3(0f, 4f, 63.8f), new Vector3(13.4f, 8f, 0.5f), Brass);
            Box(root, "CyberRoof", new Vector3(0f, 8.2f, 55f), new Vector3(13.4f, 0.3f, 18f), Dark);
            Box(root, "CyberNeon", new Vector3(-6.2f, 3.2f, 55f), new Vector3(0.1f, 0.1f, 14f), Neon);
            Box(root, "CyberNeonB", new Vector3(6.2f, 3.2f, 55f), new Vector3(0.1f, 0.1f, 14f), Magenta);

            Box(root, "CheckpointPostL", new Vector3(-2.3f, 1.3f, 27f), new Vector3(0.3f, 2.6f, 0.3f), Brass);
            Box(root, "CheckpointPostR", new Vector3(2.3f, 1.3f, 27f), new Vector3(0.3f, 2.6f, 0.3f), Brass);
            Box(root, "CheckpointBeam", new Vector3(0f, 2.7f, 27f), new Vector3(4.8f, 0.16f, 0.16f), Neon);
            Trigger(root, "CheckpointZone", new Vector3(0f, 1.4f, 27f), new Vector3(6f, 2.8f, 1.8f)).AddComponent<CheckpointZone>();

            Box(root, "ShopCounter", new Vector3(-5.3f, 0.7f, 32f), new Vector3(1.5f, 1.4f, 1.2f), Copper);
            Box(root, "ShopLamp", new Vector3(-5.3f, 2.4f, 32f), new Vector3(0.2f, 0.7f, 0.2f), Neon);
            Trigger(root, "ShopZone", new Vector3(-4f, 1.2f, 32f), new Vector3(1.8f, 2.4f, 1.8f)).AddComponent<ShopZone>();

            Box(root, "UpgradeBench", new Vector3(5.3f, 0.7f, 32f), new Vector3(1.5f, 1.4f, 1.2f), Brass);
            Box(root, "UpgradeLamp", new Vector3(5.3f, 2.4f, 32f), new Vector3(0.2f, 0.7f, 0.2f), Magenta);
            Trigger(root, "UpgradeZone", new Vector3(4f, 1.2f, 32f), new Vector3(1.8f, 2.4f, 1.8f)).AddComponent<UpgradeZone>();
        }

        static void OpenBackDoor()
        {
            var wall = GameObject.Find("CyberBack");
            if (wall != null && wall.transform.localScale.x > 8f)
            {
                wall.transform.position = new Vector3(-4.6f, 4f, 63.8f);
                wall.transform.localScale = new Vector3(4.2f, 8f, 0.5f);
            }
            if (GameObject.Find("CyberBackRight") != null)
                return;
            var root = GameObject.Find("Factory");
            if (root == null)
                return;
            Box(root.transform, "CyberBackRight", new Vector3(4.6f, 4f, 63.8f), new Vector3(4.2f, 8f, 0.5f), Brass);
        }

        static void BuildTail()
        {
            var root = GameObject.Find("Factory");
            if (root == null)
                return;
            var tail = new GameObject("Blockpost2").transform;
            tail.SetParent(root.transform, false);

            Box(tail, "TailLeft", new Vector3(-2.4f, 4f, 69f), new Vector3(0.5f, 8f, 8f), Brass);
            Box(tail, "TailRight", new Vector3(2.4f, 4f, 69f), new Vector3(0.5f, 8f, 8f), Brass);
            Box(tail, "TailRoof", new Vector3(0f, 8.2f, 69f), new Vector3(4.8f, 0.3f, 8f), Dark);

            Box(tail, "Post2Left", new Vector3(-6.7f, 4f, 76f), new Vector3(0.5f, 8f, 14f), Copper);
            Box(tail, "Post2Right", new Vector3(6.7f, 4f, 76f), new Vector3(0.5f, 8f, 14f), Copper);
            Box(tail, "Post2FrontLeft", new Vector3(-4.6f, 4f, 69.2f), new Vector3(4.6f, 8f, 0.5f), Brass);
            Box(tail, "Post2FrontRight", new Vector3(4.6f, 4f, 69.2f), new Vector3(4.6f, 8f, 0.5f), Brass);
            Box(tail, "Post2BackLeft", new Vector3(-4.8f, 4f, 82.8f), new Vector3(4.2f, 8f, 0.5f), Brass);
            Box(tail, "Post2BackRight", new Vector3(4.8f, 4f, 82.8f), new Vector3(4.2f, 8f, 0.5f), Brass);
            Box(tail, "Post2Roof", new Vector3(0f, 8.2f, 76f), new Vector3(13.4f, 0.3f, 14f), Dark);
            Box(tail, "Post2Beam", new Vector3(0f, 2.7f, 74f), new Vector3(4.8f, 0.16f, 0.16f), Magenta);
            Trigger(tail, "CheckpointZone2", new Vector3(0f, 1.4f, 74f), new Vector3(6f, 2.8f, 1.8f)).AddComponent<CheckpointZone>();
            Box(tail, "UpgradeBench2", new Vector3(5.2f, 0.7f, 78f), new Vector3(1.5f, 1.4f, 1.2f), Brass);
            Trigger(tail, "UpgradeZone2", new Vector3(4f, 1.2f, 78f), new Vector3(1.8f, 2.4f, 1.8f)).AddComponent<UpgradeZone>();

            Box(tail, "Fight2Left", new Vector3(-6.7f, 4f, 94f), new Vector3(0.5f, 8f, 18f), Dark);
            Box(tail, "Fight2Right", new Vector3(6.7f, 4f, 94f), new Vector3(0.5f, 8f, 18f), Dark);
            Box(tail, "Fight2FrontLeft", new Vector3(-4.6f, 4f, 85.2f), new Vector3(4.6f, 8f, 0.5f), Copper);
            Box(tail, "Fight2FrontRight", new Vector3(4.6f, 4f, 85.2f), new Vector3(4.6f, 8f, 0.5f), Copper);
            Box(tail, "Fight2Back", new Vector3(0f, 4f, 102.8f), new Vector3(13.4f, 8f, 0.5f), Brass);
            Box(tail, "Fight2Roof", new Vector3(0f, 8.2f, 94f), new Vector3(13.4f, 0.3f, 18f), Dark);
            Box(tail, "Fight2Neon", new Vector3(0f, 7.8f, 94f), new Vector3(0.12f, 0.12f, 14f), Neon);

            Box(tail, "FinaleLeft", new Vector3(-4.2f, 4f, 110f), new Vector3(0.5f, 8f, 12f), Brass);
            Box(tail, "FinaleRight", new Vector3(4.2f, 4f, 110f), new Vector3(0.5f, 8f, 12f), Brass);
            Box(tail, "FinaleBack", new Vector3(0f, 4f, 115.8f), new Vector3(8.4f, 8f, 0.5f), Copper);
            Box(tail, "FinaleRoof", new Vector3(0f, 8.2f, 110f), new Vector3(8.4f, 0.3f, 12f), Dark);
            Box(tail, "FinaleMarker", new Vector3(0f, 1.6f, 112f), new Vector3(1.2f, 2.2f, 0.3f), Magenta);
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
                renderer.sharedMaterial = PaletteLibrary.For(color);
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
