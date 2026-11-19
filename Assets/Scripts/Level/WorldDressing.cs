using UnityEngine;

namespace Steamblood
{
    public static class WorldDressing
    {
        static readonly Color Wood = new Color(0.42f, 0.28f, 0.14f);
        static readonly Color Iron = new Color(0.28f, 0.24f, 0.22f);
        static readonly Color Brass = new Color(0.62f, 0.46f, 0.2f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Prototype")
                return;
            Ensure();
        }

        public static void Ensure()
        {
            if (GameObject.Find("WorldDressing") != null)
                return;
            var root = new GameObject("WorldDressing").transform;
            Prop(root, PropKind.Crate, "CrateA", new Vector3(1.55f, 0.4f, 7f), new Vector3(0.7f, 0.7f, 0.7f), 0.3f);
            Prop(root, PropKind.Brass, "BrassA", new Vector3(-1.55f, 0.55f, 19f), new Vector3(0.7f, 0.95f, 0.7f), 0.3f);
            Prop(root, PropKind.Explosive, "BoomA", new Vector3(-5.4f, 0.5f, 38f), new Vector3(0.7f, 0.9f, 0.7f), 0f);
            Prop(root, PropKind.Cyber, "CyberA", new Vector3(4.9f, 0.5f, 51f), new Vector3(0.85f, 0.7f, 0.6f), 0.3f);
            Prop(root, PropKind.Crate, "CrateB", new Vector3(3.2f, 0.4f, 37f), new Vector3(0.65f, 0.65f, 0.65f), 0.3f);
            Prop(root, PropKind.Brass, "BrassB", new Vector3(4.8f, 0.55f, 86f), new Vector3(0.7f, 0.95f, 0.7f), 0.3f);
            Prop(root, PropKind.Cyber, "CyberB", new Vector3(-4.9f, 0.5f, 99f), new Vector3(0.85f, 0.7f, 0.6f), 0.3f);
            Prop(root, PropKind.Explosive, "BoomB", new Vector3(5.3f, 0.5f, 101f), new Vector3(0.7f, 0.9f, 0.7f), 0f);
            Prop(root, PropKind.Crate, "CrateC", new Vector3(-4.7f, 0.4f, 88f), new Vector3(0.7f, 0.7f, 0.7f), 0.3f);

            Vent(root, "VentA", new Vector3(2.05f, 0.45f, 22f));
            Vent(root, "VentB", new Vector3(-5.3f, 0.5f, 93f));
            Floor(root, "FloorA", new Vector3(-3.9f, 0.07f, 58f));
            Floor(root, "FloorB", new Vector3(4.5f, 0.07f, 97f));

            var wall = Prop(root, PropKind.Crate, "SecretWall", new Vector3(1.7f, 1.15f, 11f), new Vector3(0.32f, 2.3f, 1.85f), 0f);
            Solid(root, "SecretCheekA", new Vector3(2.55f, 1.15f, 10.0f), new Vector3(1.9f, 2.3f, 0.28f), Iron);
            Solid(root, "SecretCheekB", new Vector3(2.55f, 1.15f, 12.0f), new Vector3(1.9f, 2.3f, 0.28f), Iron);
            Solid(root, "SecretBack", new Vector3(3.4f, 1.15f, 11f), new Vector3(0.28f, 2.3f, 2.3f), Iron);
            wall.opens = Zone(root, "SecretWallZone", new Vector3(2.55f, 1.15f, 11f), new Vector3(1.1f, 1.8f, 1.4f), true, true, false);
            wall.opens.gameObject.SetActive(false);

            Solid(root, "SecretClimb", new Vector3(-6.35f, 2.1f, 36.2f), new Vector3(0.28f, 4.2f, 2.1f), Iron);
            Solid(root, "SecretPlatform", new Vector3(-5.45f, 3.35f, 36.2f), new Vector3(1.7f, 0.22f, 1.7f), Brass);
            Zone(root, "SecretHigh", new Vector3(-5.45f, 4.35f, 36.2f), new Vector3(1.3f, 1.3f, 1.3f), false, false, true);

            var cyberDoor = Gate(root, "DoorA", new Vector3(4.7f, 1.25f, 59.6f), new Vector3(0.28f, 2.5f, 1.55f));
            Solid(root, "BoothSideA", new Vector3(5.6f, 1.4f, 58.7f), new Vector3(2f, 2.8f, 0.28f), Iron);
            Solid(root, "BoothSideA2", new Vector3(5.6f, 1.4f, 60.5f), new Vector3(2f, 2.8f, 0.28f), Iron);
            Solid(root, "BoothBackA", new Vector3(6.5f, 1.4f, 59.6f), new Vector3(0.28f, 2.8f, 2.1f), Iron);
            var leverA = Switch(root, "LeverA", new Vector3(3.2f, 1f, 59.6f));
            leverA.door = cyberDoor;
            Zone(root, "SecretLever", new Vector3(5.55f, 1.1f, 59.6f), new Vector3(1.1f, 1.8f, 1.1f), true, false, false);

            var hallDoor = Gate(root, "DoorB", new Vector3(4.7f, 1.25f, 270f), new Vector3(0.28f, 2.5f, 1.55f));
            Solid(root, "BoothSideB", new Vector3(5.6f, 1.4f, 269.1f), new Vector3(2f, 2.8f, 0.28f), Iron);
            Solid(root, "BoothSideB2", new Vector3(5.6f, 1.4f, 270.9f), new Vector3(2f, 2.8f, 0.28f), Iron);
            Solid(root, "BoothBackB", new Vector3(6.5f, 1.4f, 270f), new Vector3(0.28f, 2.8f, 2.1f), Iron);
            var leverB = Switch(root, "LeverB", new Vector3(3.3f, 1f, 270f));
            leverB.door = hallDoor;
            Zone(root, "SecretHall", new Vector3(5.55f, 1.1f, 270f), new Vector3(1.1f, 1.8f, 1.1f), false, false, false);

            var floor = GameObject.Find("FloorA");
            var terminal = Screen(root, "TerminalA", new Vector3(2.35f, 1.15f, 55.6f));
            terminal.lore = "Контур пола ещё жив. Рычаг в углу глушит его. Котёл пил воду — люди нет.";
            terminal.floor = floor != null ? floor.GetComponent<ElectricFloor>() : null;
            var note = Screen(root, "TerminalB", new Vector3(-4.4f, 1.15f, 262f));
            note.lore = "Палач не смотрит под пресс. Шредер забирает всех, кто оступился.";

            var vend = Cube(root, "VendingA", new Vector3(-5.05f, 0.85f, 72f), new Vector3(0.7f, 1.7f, 0.55f), new Color(0.2f, 0.55f, 0.62f));
            vend.AddComponent<VendingMachine>();
        }

        static Destructible Prop(Transform root, PropKind kind, string name, Vector3 position, Vector3 scale, float chance)
        {
            var go = Cube(root, name, position, scale, Color.white);
            var prop = go.AddComponent<Destructible>();
            prop.kind = kind;
            prop.dropChance = chance;
            return prop;
        }

        static void Vent(Transform root, string name, Vector3 position)
        {
            var go = Cube(root, name, position, new Vector3(0.55f, 0.7f, 0.55f), new Color(0.55f, 0.5f, 0.45f));
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<SteamVent>();
        }

        static void Floor(Transform root, string name, Vector3 position)
        {
            var go = Cube(root, name, position, new Vector3(2.3f, 0.08f, 2.3f), new Color(0.15f, 0.4f, 0.6f));
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<ElectricFloor>();
        }

        static Door Gate(Transform root, string name, Vector3 position, Vector3 scale)
        {
            var go = Cube(root, name, position, scale, Wood);
            var door = go.AddComponent<Door>();
            door.locked = true;
            return door;
        }

        static Lever Switch(Transform root, string name, Vector3 position)
        {
            var go = Cube(root, name, position, new Vector3(0.18f, 0.9f, 0.18f), new Color(0.85f, 0.72f, 0.28f));
            return go.AddComponent<Lever>();
        }

        static Terminal Screen(Transform root, string name, Vector3 position)
        {
            var go = Cube(root, name, position, new Vector3(0.7f, 1.1f, 0.35f), new Color(0.12f, 0.28f, 0.32f));
            return go.AddComponent<Terminal>();
        }

        static SecretZone Zone(Transform root, string name, Vector3 position, Vector3 size, bool water, bool chip, bool upgrade)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var zone = go.AddComponent<SecretZone>();
            zone.water = water;
            zone.grantChip = chip;
            zone.grantUpgrade = upgrade;
            return zone;
        }

        static void Solid(Transform root, string name, Vector3 position, Vector3 scale, Color color)
        {
            Cube(root, name, position, scale, color);
        }

        static GameObject Cube(Transform root, string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = PrototypeAssets.Unlit(color);
            return go;
        }
    }
}
