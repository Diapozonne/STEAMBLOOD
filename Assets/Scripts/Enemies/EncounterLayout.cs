using UnityEngine;

namespace Steamblood
{
    public static class EncounterLayout
    {
        public static void Ensure()
        {
            var root = GameObject.Find("Enemies");
            if (root == null)
                root = new GameObject("Enemies");

            foreach (var dummy in Object.FindObjectsByType<EnemyDummy>())
            {
                if (dummy != null && dummy.faction == Faction.Steam)
                    dummy.gameObject.SetActive(false);
            }

            var parent = root.transform;
            if (Missing<SteamWorker>())
            {
                Create<SteamWorker>(parent, "Steam Worker A", Lane[0]);
                Create<SteamWorker>(parent, "Steam Worker B", Lane[1]);
                Create<SteamWorker>(parent, "Steam Worker C", Lane[2]);
                Create<GearHound>(parent, "Gear Hound A", Lane[3]);
                Create<GearHound>(parent, "Gear Hound B", Lane[4]);
            }

            Place("Steam Worker A", Lane[0]);
            Place("Steam Worker B", Lane[1]);
            Place("Steam Worker C", Lane[2]);
            Place("Gear Hound A", Lane[3]);
            Place("Gear Hound B", Lane[4]);

            if (GameObject.Find("Spawner") == null)
            {
                var go = new GameObject("Spawner");
                go.transform.position = new Vector3(0f, 0f, 18f);
                var spawner = go.AddComponent<Spawner>();
                spawner.spawnCount = 3;
                spawner.radius = 5f;
                spawner.spawnOnStart = false;
            }

            if (Missing<NeonSoldier>())
            {
                Create<NeonSoldier>(parent, "Neon Soldier A", new Vector3(-5f, 0f, 30f));
                Create<NeonSoldier>(parent, "Neon Soldier B", new Vector3(5f, 0f, 33f));
                Create<SparkDrone>(parent, "Spark Drone A", new Vector3(-3f, 0f, 36f));
                Create<SparkDrone>(parent, "Spark Drone B", new Vector3(4f, 0f, 38f));
                Create<Discharger>(parent, "Discharger", new Vector3(0f, 0f, 42f));
            }

            var player = Object.FindAnyObjectByType<PlayerMotor>();
            if (player != null && player.GetComponent<WeaponManager>() == null)
                player.gameObject.AddComponent<WeaponManager>();
            if (player != null && player.GetComponent<ChipSystem>() == null)
                player.gameObject.AddComponent<ChipSystem>();
            if (player != null && player.GetComponent<FistImplant>() == null)
                player.gameObject.AddComponent<FistImplant>();
            if (player != null && player.GetComponent<RocketImplant>() == null)
                player.gameObject.AddComponent<RocketImplant>();
            if (player != null && player.GetComponent<BladeImplant>() == null)
                player.gameObject.AddComponent<BladeImplant>();
            if (player != null && player.GetComponent<ImplantSelector>() == null)
                player.gameObject.AddComponent<ImplantSelector>();
            if (player != null && player.GetComponent<PlayerUpgrades>() == null)
                player.gameObject.AddComponent<PlayerUpgrades>();
            if (player != null && player.GetComponent<UpgradePoints>() == null)
                player.gameObject.AddComponent<UpgradePoints>();
            var stub = player != null ? player.GetComponent<WeaponStub>() : null;
            if (stub != null)
                stub.enabled = false;
        }

        static bool Missing<T>() where T : EnemyBase
        {
            var found = Object.FindObjectsByType<T>(FindObjectsInactive.Include);
            return found == null || found.Length == 0;
        }

        static readonly Vector3[] Lane =
        {
            new Vector3(-1f, 0f, 7f),
            new Vector3(1f, 0f, 11f),
            new Vector3(-0.6f, 0f, 13f),
            new Vector3(1f, 0f, 5f),
            new Vector3(0f, 0f, 9f)
        };

        static void Place(string objectName, Vector3 position)
        {
            var go = GameObject.Find(objectName);
            if (go != null)
                go.transform.position = position;
        }

        static void Create<T>(Transform parent, string objectName, Vector3 position) where T : EnemyBase
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<T>();
        }
    }
}
