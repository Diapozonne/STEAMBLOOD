using UnityEngine;

namespace Steamblood
{
    public class LaneWake : MonoBehaviour
    {
        bool woke;

        void OnTriggerEnter(Collider other)
        {
            if (woke || other.GetComponentInParent<PlayerMotor>() == null)
                return;
            woke = true;
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(true);
        }
    }

    public static class LevelRoster
    {
        public static void Ensure()
        {
            Dedup();
            var enemies = GameObject.Find("Enemies");
            if (enemies == null)
                enemies = new GameObject("Enemies");
            var parent = enemies.transform;
            Spawn<SteamWorker>(parent, "Lane Steam A", new Vector3(-0.7f, 0f, 16f), true);
            Spawn<SteamWorker>(parent, "Lane Steam B", new Vector3(0.8f, 0f, 20f), true);
            Spawn<SteamWorker>(parent, "Steam Worker D", new Vector3(1.6f, 0f, 93f), false);
            Spawn<GearHound>(parent, "Gear Hound C", new Vector3(0.8f, 0f, 99f), false);
            Spawn<NeonSoldier>(parent, "Neon Soldier C", new Vector3(-1.6f, 0f, 206f), false);
            Spawn<NeonSoldier>(parent, "Neon Soldier D", new Vector3(1.6f, 0f, 207f), false);
            Spawn<SparkDrone>(parent, "Spark Drone C", new Vector3(0.9f, 0f, 210f), false);
            LaneNeon();
            MoveAct();
            if (GameObject.Find("LevelVertical") == null)
                Vertical();
            if (GameObject.Find("LevelDress") == null)
                Dress();
            if (!Application.isPlaying)
                TrimCourtyard();
        }

        static void LaneNeon()
        {
            if (Named("Lane Neon A") != null)
                return;
            var wake = new GameObject("LaneNeon");
            wake.transform.position = new Vector3(0f, 1.2f, 178f);
            var box = wake.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(6f, 3f, 3f);
            wake.AddComponent<LaneWake>();
            Spawn<NeonSoldier>(wake.transform, "Lane Neon A", new Vector3(-0.7f, 0f, 181f), false);
            Spawn<NeonSoldier>(wake.transform, "Lane Neon B", new Vector3(0.7f, 0f, 184f), false);
        }

        static void MoveAct()
        {
            var gate = GameObject.Find("ActGate12");
            if (gate != null)
                gate.transform.position = new Vector3(0f, 1.4f, 186f);
        }

        static void Vertical()
        {
            var root = new GameObject("LevelVertical").transform;
            Cube(root, "FactoryRunWall", new Vector3(-5.6f, 2.2f, 34f), new Vector3(0.35f, 4.2f, 3.2f), new Color(0.45f, 0.32f, 0.18f));
            Cube(root, "DashPadA", new Vector3(-3.4f, 1.5f, 36f), new Vector3(1.6f, 0.25f, 1.6f), new Color(0.62f, 0.42f, 0.22f));
            Cube(root, "DashPadB", new Vector3(3.2f, 2.6f, 40f), new Vector3(1.6f, 0.25f, 1.6f), new Color(0.25f, 0.9f, 0.95f));
            Cube(root, "SlumRoofA", new Vector3(-4.2f, 2.4f, 196f), new Vector3(2.2f, 0.22f, 2.2f), new Color(0.2f, 0.22f, 0.26f));
            Cube(root, "SlumRoofB", new Vector3(4.2f, 3.3f, 202f), new Vector3(2.2f, 0.22f, 2.2f), new Color(0.16f, 0.28f, 0.32f));
            Cube(root, "SlumWallRun", new Vector3(5.8f, 2.4f, 198f), new Vector3(0.3f, 4.4f, 3f), new Color(0.18f, 0.2f, 0.24f));
        }

        static void Dress()
        {
            var root = new GameObject("LevelDress").transform;
            var crate = Cube(root, "SlumCrate", new Vector3(-4.6f, 0.5f, 192f), new Vector3(0.85f, 0.7f, 0.6f), new Color(0.2f, 0.45f, 0.55f));
            var prop = crate.AddComponent<Destructible>();
            prop.kind = PropKind.Cyber;
            prop.dropChance = 0.3f;
            var crateB = Cube(root, "SlumCrateB", new Vector3(4.4f, 0.5f, 204f), new Vector3(0.8f, 0.7f, 0.55f), new Color(0.15f, 0.5f, 0.62f));
            var propB = crateB.AddComponent<Destructible>();
            propB.kind = PropKind.Cyber;
            propB.dropChance = 0.3f;

            var floor = Cube(root, "FloorC", new Vector3(3.6f, 0.07f, 194f), new Vector3(2.2f, 0.08f, 2.2f), new Color(0.15f, 0.4f, 0.6f));
            floor.GetComponent<Collider>().isTrigger = true;
            floor.AddComponent<ElectricFloor>();

            Secret(root, "SecretSlum", new Vector3(-4.2f, 3.3f, 196f), false);
            Secret(root, "SecretSlumB", new Vector3(3.4f, 1.2f, 193.5f), true);
            Secret(root, "SecretThrone", new Vector3(0f, 10.2f, 590f), false);
        }

        static void Secret(Transform root, string name, Vector3 position, bool water)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.4f, 1.6f, 1.4f);
            var zone = go.AddComponent<SecretZone>();
            zone.water = water;
            zone.grantUpgrade = name == "SecretThrone";
        }

        static void TrimCourtyard()
        {
            var giants = Object.FindObjectsByType<HybridAutomaton>(FindObjectsInactive.Include);
            for (int i = 0; i < giants.Length; i++)
            {
                if (giants[i] != null && giants[i].name == "Hybrid Automaton")
                    Object.DestroyImmediate(giants[i].gameObject);
            }
            var allies = Object.FindObjectsByType<AllyHybrid>(FindObjectsInactive.Include);
            for (int i = 0; i < allies.Length; i++)
            {
                if (allies[i] != null && allies[i].name == "Ally D")
                    Object.DestroyImmediate(allies[i].gameObject);
            }
        }

        static void Dedup()
        {
            if (Application.isPlaying)
                return;
            var all = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            var seen = new System.Collections.Generic.List<string>();
            var extra = new System.Collections.Generic.List<EnemyBase>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null)
                    continue;
                if (seen.Contains(all[i].name))
                    extra.Add(all[i]);
                else
                    seen.Add(all[i].name);
            }
            for (int i = 0; i < extra.Count; i++)
            {
                if (extra[i] != null)
                    Object.DestroyImmediate(extra[i].gameObject);
            }
        }

        static void Spawn<T>(Transform parent, string objectName, Vector3 position, bool active) where T : EnemyBase
        {
            if (Named(objectName) != null)
                return;
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.SetActive(active);
            go.AddComponent<T>();
            go.SetActive(active);
        }

        static EnemyBase Named(string objectName)
        {
            var all = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == objectName)
                    return all[i];
            }
            return null;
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
