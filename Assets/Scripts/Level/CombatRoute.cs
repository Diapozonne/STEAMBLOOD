using UnityEngine;

namespace Steamblood
{
    public static class CombatRoute
    {
        public static void Ensure()
        {
            var player = Object.FindAnyObjectByType<PlayerMotor>();
            if (player != null && player.GetComponent<UpgradePoints>() == null)
                player.gameObject.AddComponent<UpgradePoints>();
            if (player != null && player.GetComponent<PlayerUpgrades>() == null)
                player.gameObject.AddComponent<PlayerUpgrades>();

            var first = Zone("CombatZone1", new Vector3(0f, 1.5f, 54f), new Vector3(12f, 4f, 16f));
            var second = Zone("CombatZone2", new Vector3(0f, 1.5f, 94f), new Vector3(12f, 4f, 16f));
            Seat(first, "Steam Worker A", new Vector3(-1.4f, 0f, 50f));
            Seat(first, "Steam Worker B", new Vector3(1.4f, 0f, 53f));
            Seat(first, "Gear Hound A", new Vector3(0f, 0f, 57f));
            Seat(second, "Steam Worker C", new Vector3(-1.6f, 0f, 90f));
            Seat(second, "Steam Worker D", new Vector3(1.6f, 0f, 93f));
            Seat(second, "Gear Hound B", new Vector3(-0.6f, 0f, 97f));
            Seat(second, "Gear Hound C", new Vector3(0.8f, 0f, 99f));

            var cyber1 = Zone("CombatZoneCyber1", new Vector3(0f, 1.5f, 199f), new Vector3(10f, 4f, 8f));
            Seat(cyber1, "Neon Soldier A", new Vector3(-1.8f, 0f, 197f));
            Seat(cyber1, "Neon Soldier B", new Vector3(1.8f, 0f, 199f));
            Seat(cyber1, "Spark Drone A", new Vector3(0f, 0f, 201f));
            var cyber2 = Zone("CombatZoneCyber2", new Vector3(0f, 1.5f, 208f), new Vector3(8f, 4f, 7f));
            Seat(cyber2, "Neon Soldier C", new Vector3(-1.6f, 0f, 206f));
            Seat(cyber2, "Neon Soldier D", new Vector3(1.6f, 0f, 207f));
            Seat(cyber2, "Spark Drone B", new Vector3(-0.8f, 0f, 209f));
            Seat(cyber2, "Spark Drone C", new Vector3(0.9f, 0f, 210f));
            Seat(cyber2, "Discharger", new Vector3(0f, 0f, 208.5f));

            Link("CheckpointZone", first);
            Link("CheckpointZone2", second);
        }

        static CombatZone Zone(string name, Vector3 position, Vector3 size)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                go = new GameObject(name);
                go.transform.position = position;
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = size;
                go.AddComponent<CombatZone>();
            }
            return go.GetComponent<CombatZone>();
        }

        static void Link(string checkpointName, CombatZone fight)
        {
            var zone = GameObject.Find(checkpointName);
            if (zone == null || fight == null)
                return;
            var checkpoint = zone.GetComponent<CheckpointZone>();
            if (checkpoint != null)
                checkpoint.nextFight = fight;
        }

        static void Seat(CombatZone zone, string enemyName, Vector3 position)
        {
            var enemy = Find(enemyName);
            if (enemy == null || zone == null)
                return;
            enemy.transform.SetParent(zone.transform, true);
            enemy.transform.SetPositionAndRotation(position, Quaternion.identity);
            enemy.gameObject.SetActive(false);
        }

        static EnemyBase Find(string enemyName)
        {
            var all = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == enemyName)
                    return all[i];
            }
            return null;
        }
    }
}
