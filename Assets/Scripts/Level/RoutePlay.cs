using UnityEngine;

namespace Steamblood
{
    public class RoutePlay : MonoBehaviour
    {
        public static void Ensure()
        {
            if (Object.FindAnyObjectByType<RoutePlay>() != null)
                return;
            var go = new GameObject("RoutePlay");
            go.AddComponent<RoutePlay>();
        }

        void Start()
        {
            StartCoroutine(RunSoon());
        }

        System.Collections.IEnumerator RunSoon()
        {
            yield return null;
            yield return new WaitForFixedUpdate();
            try
            {
                Run();
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        void Run()
        {
            Physics.SyncTransforms();
            int doors = OpenDoors();
            int widened = WidenCorridors();
            int floors = FillHoles();
            DressSpine();
            int freed = FreeEnemies();
            Physics.SyncTransforms();
            ClearLane();
            Physics.SyncTransforms();
            int blocked = ProbeSpine(out string where);
            string ground = "none";
            if (Physics.Raycast(new Vector3(0f, 6f, 20f), Vector3.down, out var groundHit, 12f, ~0, QueryTriggerInteraction.Ignore))
                ground = groundHit.collider.name;
            Debug.Log($"RoutePlay doors {doors}, widened {widened}, floors {floors}, enemies moved {freed}, ground {ground}, center blocks {blocked} [{where}]");
        }

        static int OpenDoors()
        {
            int count = 0;
            var cols = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude);
            for (int i = 0; i < cols.Length; i++)
            {
                var col = cols[i];
                if (col == null || col.isTrigger || !col.enabled)
                    continue;
                if (col.GetComponent<ArenaGate>() != null)
                    continue;
                var b = col.bounds;
                if (b.size.y < 2f || b.min.y > 2.2f || b.max.y < 0.5f)
                    continue;
                if (b.size.x < 7f || b.size.z > 2.5f || Mathf.Abs(b.center.x) > 2f)
                    continue;
                if (b.min.x > -1.1f || b.max.x < 1.1f)
                    continue;
                if (b.center.z > 560f)
                    continue;
                Split(col.transform, b.size.x);
                count++;
            }
            return count;
        }

        static void Split(Transform wall, float width)
        {
            float door = 4.2f;
            float side = Mathf.Max(0.6f, (width - door) * 0.5f);
            float edge = door * 0.5f + side * 0.5f;
            wall.position = new Vector3(-edge, wall.position.y, wall.position.z);
            var scale = wall.localScale;
            scale.x = side;
            wall.localScale = scale;
            var copy = Object.Instantiate(wall.gameObject, wall.parent);
            copy.name = wall.name + "Right";
            copy.transform.position = new Vector3(edge, wall.position.y, wall.position.z);
        }

        static int WidenCorridors()
        {
            int count = 0;
            var cols = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude);
            for (int i = 0; i < cols.Length; i++)
            {
                var col = cols[i];
                if (col == null || col.isTrigger)
                    continue;
                var t = col.transform;
                var b = col.bounds;
                if (b.size.y < 2.5f || b.min.y > 1.2f)
                    continue;
                if (b.center.z > 560f)
                    continue;
                bool sideWall = b.size.x < 1.4f && b.size.z > 2f;
                bool jamb = b.size.z < 1.6f && b.size.x > 2f && (b.max.x < -0.3f || b.min.x > 0.3f);
                if (!sideWall && !jamb)
                    continue;
                bool left = b.center.x < 0f;
                float face = left ? b.max.x : b.min.x;
                float gap = left ? -face : face;
                if (gap < 0.3f || gap > 3.5f)
                    continue;
                float shift = 3.7f - gap;
                t.position += new Vector3(left ? -shift : shift, 0f, 0f);
                count++;
            }
            return count;
        }

        static int FillHoles()
        {
            int count = 0;
            var root = new GameObject("SpineFloors").transform;
            for (float z = -6f; z <= 640f; z += 8f)
            {
                var origin = new Vector3(0f, 6f, z);
                if (Physics.Raycast(origin, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "SpineFloor";
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(0f, -0.2f, z);
                go.transform.localScale = new Vector3(14f, 0.4f, 8f);
                var renderer = go.GetComponent<Renderer>();
                if (renderer != null)
                    PaletteLibrary.Apply(renderer, PaletteLibrary.DarkIron());
                count++;
            }
            if (count == 0)
                Object.Destroy(root.gameObject);
            return count;
        }

        void DressSpine()
        {
            if (GameObject.Find("PlaySpine") != null)
                return;
            var root = new GameObject("PlaySpine").transform;
            Pad(root, "FactoryLow", new Vector3(-5.2f, 1.35f, 18f), new Vector3(2.2f, 0.28f, 2.2f), "Crate_Brass");
            Pad(root, "FactoryMid", new Vector3(5.4f, 2.7f, 30f), new Vector3(2.2f, 0.28f, 2.2f), "Crate_Brass");
            Pad(root, "FactoryHigh", new Vector3(-5.6f, 4.15f, 38f), new Vector3(2.4f, 0.28f, 2.2f), "Crate_Brass");
            Wall(root, "FactoryRun", new Vector3(-6.6f, 2.4f, 34f), new Vector3(0.4f, 5.2f, 4f));
            Secret(root, "SecretFactoryHigh", new Vector3(-5.6f, 5.1f, 38f), false);
            Cover(root, "CoverA", new Vector3(-4.6f, 0.8f, 52f), "Crate_Wood");
            Cover(root, "CoverB", new Vector3(4.8f, 0.8f, 92f), "Barrel_Brass");
            Vent(root, new Vector3(0f, 0.35f, 15f));
            Vent(root, new Vector3(1.6f, 0.35f, 70f));
            Crate(root, "BreakWall", new Vector3(4.2f, 1.1f, 12f), new Vector3(0.35f, 2.2f, 1.6f), PropKind.Crate);
            Secret(root, "SecretFactoryWall", new Vector3(5.3f, 1.1f, 12f), true);

            Pad(root, "SlumLow", new Vector3(-4.8f, 2.2f, 192f), new Vector3(2.6f, 0.24f, 2.4f), "Crate_Cyber");
            Pad(root, "SlumHigh", new Vector3(5.2f, 3.6f, 204f), new Vector3(2.6f, 0.24f, 2.4f), "Crate_Cyber");
            Wall(root, "SlumRun", new Vector3(6.4f, 2.2f, 198f), new Vector3(0.35f, 5f, 4f));
            Secret(root, "SecretSlumHigh", new Vector3(5.2f, 4.5f, 204f), false);
            Cover(root, "SlumCover", new Vector3(-3.8f, 0.7f, 208f), "Container_Cyber");
            Crate(root, "SlumBreak", new Vector3(-5.4f, 1.1f, 188f), new Vector3(0.4f, 2.2f, 1.5f), PropKind.Cyber);

            Pad(root, "FortLow", new Vector3(-8f, 2.1f, 392f), new Vector3(2.8f, 0.28f, 2.4f), "Crate_Brass");
            Pad(root, "FortHigh", new Vector3(8f, 3.8f, 404f), new Vector3(2.8f, 0.28f, 2.4f), "Crate_Brass");
            Wall(root, "FortRun", new Vector3(-12f, 2.4f, 396f), new Vector3(0.4f, 5.4f, 4f));
            Cover(root, "FortCover", new Vector3(6f, 0.9f, 388f), "Barrel_Brass");
            Lamp(root, new Vector3(0f, 3.4f, 27f), new Color(1f, 0.62f, 0.28f));
            Lamp(root, new Vector3(0f, 3.4f, 74f), new Color(1f, 0.55f, 0.2f));
            Lamp(root, new Vector3(0f, 3.6f, 132f), new Color(1f, 0.7f, 0.35f));
            Lamp(root, new Vector3(0f, 3.4f, 196f), new Color(0.25f, 0.9f, 1f));
            Lamp(root, new Vector3(0f, 4.2f, 390f), new Color(0.85f, 0.7f, 0.45f));
            PlaceSet("Press", new Vector3(-6f, 0f, 292f));
            PlaceSet("Shredder", new Vector3(6f, 0f, 292f));
            PlaceSet("Throne", new Vector3(0f, 8f, 588f));
            PlaceSet("Tree_Pine", new Vector3(-3f, 0f, -8f));
            PlaceSet("Tree_Block", new Vector3(3.2f, 0f, -6f));
            PlaceSet("Door_Brass", new Vector3(-5.8f, 0f, 22f));
            PlaceSet("Door_Cyber", new Vector3(5.8f, 0f, 188f));
            PlaceSet("Pipe_Straight", new Vector3(5.8f, 1.2f, 22f));
            PlaceSet("Pipe_Corner", new Vector3(-5.8f, 1.2f, 48f));
            PlaceSet("Gear_Large", new Vector3(4.2f, 1.4f, 96f));
            PlaceSet("Lamp_Wall", new Vector3(-6.2f, 2.4f, 32f));
        }

        static void Pad(Transform root, string name, Vector3 position, Vector3 scale, string prefab)
        {
            var go = Spawn(prefab, name, position, scale);
            go.transform.SetParent(root, true);
        }

        static void Wall(Transform root, string name, Vector3 position, Vector3 scale)
        {
            var go = Spawn("Container_Brass", name, position, scale);
            go.transform.SetParent(root, true);
        }

        static void Cover(Transform root, string name, Vector3 position, string prefab)
        {
            var go = Spawn(prefab, name, position, Vector3.one);
            go.transform.SetParent(root, true);
        }

        static void Crate(Transform root, string name, Vector3 position, Vector3 scale, PropKind kind)
        {
            var go = Spawn(kind == PropKind.Cyber ? "Crate_Cyber" : "Crate_Wood", name, position, scale);
            go.transform.SetParent(root, true);
            var prop = go.GetComponent<Destructible>();
            if (prop == null)
                prop = go.AddComponent<Destructible>();
            prop.kind = kind;
            prop.dropChance = 0f;
        }

        static void Vent(Transform root, Vector3 position)
        {
            var go = Spawn("Pipe_Valve", "SteamJet", position, Vector3.one);
            go.transform.SetParent(root, true);
            var col = go.GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
            if (go.GetComponent<SteamVent>() == null)
                go.AddComponent<SteamVent>();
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
        }

        static void Lamp(Transform root, Vector3 position, Color color)
        {
            var go = new GameObject("GuideLight");
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 2.4f;
            light.range = 12f;
            light.shadows = LightShadows.None;
        }

        static void PlaceSet(string prefab, Vector3 position)
        {
            if (GameObject.Find(prefab) != null)
                return;
            if (Resources.Load<GameObject>("Environment/" + prefab) == null)
                return;
            var spine = GameObject.Find("PlaySpine");
            if (spine == null)
                return;
            var go = Spawn(prefab, prefab, position, Vector3.one);
            go.transform.SetParent(spine.transform, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.identity;
        }

        static GameObject Spawn(string prefab, string name, Vector3 position, Vector3 scale)
        {
            var loaded = Resources.Load<GameObject>("Environment/" + prefab);
            GameObject go = loaded != null ? Object.Instantiate(loaded) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            if (loaded == null)
                go.transform.localScale = scale;
            else if (scale != Vector3.one)
                go.transform.localScale = scale;
            return go;
        }

        static int FreeEnemies()
        {
            int moved = 0;
            var enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (enemy == null)
                    continue;
                var p = enemy.transform.position;
                if (!Blocked(p))
                    continue;
                Vector3[] tries =
                {
                    p + new Vector3(1.4f, 0f, 0f),
                    p + new Vector3(-1.4f, 0f, 0f),
                    p + new Vector3(0f, 0f, 1.4f),
                    p + new Vector3(0f, 0f, -1.4f),
                    new Vector3(0f, p.y, p.z)
                };
                for (int t = 0; t < tries.Length; t++)
                {
                    if (Blocked(tries[t]))
                        continue;
                    enemy.transform.position = tries[t];
                    moved++;
                    break;
                }
            }
            return moved;
        }

        static void ClearLane()
        {
            var cols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude);
            for (int i = 0; i < cols.Length; i++)
            {
                var col = cols[i];
                if (col == null || col.isTrigger)
                    continue;
                var bounds = col.bounds;
                if (bounds.min.x > 0.7f || bounds.max.x < -0.7f)
                    continue;
                if (bounds.max.y < 0.35f || bounds.min.y > 2.2f)
                    continue;
                if (bounds.center.z > 16f || bounds.center.z < -4f)
                    continue;
                if (bounds.size.x > 10f && bounds.size.z > 6f)
                    continue;
                col.transform.position += new Vector3(bounds.center.x >= 0f ? 8f : -8f, 0f, 0f);
            }
        }

        static bool Blocked(Vector3 feet)
        {
            return Blocker(feet) != null;
        }

        static Collider Blocker(Vector3 feet)
        {
            var hits = Physics.OverlapCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.45f, 0.32f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null || hits[i].GetComponentInParent<PlayerMotor>() != null)
                    continue;
                return hits[i];
            }
            return null;
        }

        static int ProbeSpine(out string where)
        {
            int blocked = 0;
            where = "";
            for (float z = 0f; z <= 170f; z += 2f)
            {
                var hit = Blocker(new Vector3(0f, 0.05f, z));
                if (hit == null)
                    continue;
                blocked++;
                if (blocked <= 16)
                    where += z.ToString("0") + ":" + hit.name + "@" + hit.transform.position.z.ToString("0") + " ";
            }
            return blocked;
        }
    }
}
