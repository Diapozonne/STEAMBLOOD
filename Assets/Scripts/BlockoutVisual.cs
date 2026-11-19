using UnityEngine;

namespace Steamblood
{
    public static class BlockoutVisual
    {
        public static GameObject Load(string prefabName)
        {
            var imported = Resources.Load<GameObject>("Imported/" + prefabName);
            if (imported != null)
                return imported;
            return Resources.Load<GameObject>("Blockouts/" + prefabName);
        }

        public static GameObject Attach(Transform parent, string prefabName, bool motion = true)
        {
            var prefab = Load(prefabName);
            if (prefab == null)
                return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = prefabName;
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Object.Destroy(col);
            foreach (var body in go.GetComponentsInChildren<Rigidbody>(true))
                Object.Destroy(body);
            if (motion)
            {
                var motionBody = go.GetComponent<BlockoutMotion>();
                if (motionBody == null)
                    motionBody = go.AddComponent<BlockoutMotion>();
                motionBody.kind = prefabName == "SparkDrone" ? BlockoutMotion.Kind.Drone : BlockoutMotion.Kind.Enemy;
            }
            return go;
        }

        public static Transform Part(Transform root, string partName)
        {
            if (root == null)
                return null;
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == partName)
                    return all[i];
            }
            return null;
        }

        public static void Mark(Transform part)
        {
            if (part == null || part.GetComponent<Collider>() != null)
                return;
            var box = part.gameObject.AddComponent<BoxCollider>();
            var filter = part.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                box.center = filter.sharedMesh.bounds.center;
                box.size = filter.sharedMesh.bounds.size;
            }
        }

        public static void Puff(Transform parent, Vector3 local, Color color, float rate)
        {
            var go = new GameObject("Puff");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.75f;
            main.startSpeed = 0.9f;
            main.startSize = 0.14f;
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.material = PrototypeAssets.Particles(Color.white);
        }

        public static void AttachPlayer(Transform player)
        {
            int layer = LayerMask.NameToLayer("PlayerModel");
            if (layer < 0)
                layer = 9;

            Transform model = player.Find("Hamer");
            var body = player.Find("Body");
            if (model == null && body != null)
            {
                var mesh = body.GetComponentInChildren<MeshFilter>();
                bool capsule = mesh != null && mesh.sharedMesh != null && mesh.sharedMesh.name == "Capsule";
                if (capsule)
                    Object.Destroy(body.gameObject);
                else
                    model = body;
            }

            if (model == null)
            {
                var prefab = Load("Hamer");
                if (prefab == null)
                    return;
                model = Object.Instantiate(prefab, player, false).transform;
            }

            if (model.parent != player)
                model.SetParent(player, false);

            model.name = "Hamer";
            model.localPosition = Vector3.zero;
            model.localScale = Vector3.one;
            model.localRotation = Quaternion.identity;
            if (TallestAxis(model) == 2)
                model.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            foreach (var rb in model.GetComponentsInChildren<Rigidbody>(true))
                Object.Destroy(rb);
            foreach (var col in model.GetComponentsInChildren<Collider>(true))
                Object.Destroy(col);
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;

            var motion = model.GetComponent<BlockoutMotion>();
            if (motion == null)
                motion = model.gameObject.AddComponent<BlockoutMotion>();
            motion.kind = BlockoutMotion.Kind.Player;
            motion.CaptureRest();
            if (model.GetComponent<HamerAnimator>() == null)
                model.gameObject.AddComponent<HamerAnimator>();
        }

        static int TallestAxis(Transform model)
        {
            Vector3 size = Vector3.zero;
            var filters = model.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < filters.Length; i++)
            {
                var mesh = filters[i].sharedMesh;
                if (mesh == null)
                    continue;
                Vector3 scaled = Vector3.Scale(mesh.bounds.size, Abs(filters[i].transform.lossyScale));
                size = Vector3.Max(size, scaled);
            }
            if (size.z > size.y && size.z > size.x)
                return 2;
            return 1;
        }

        static Vector3 Abs(Vector3 value)
        {
            return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
        }

        public static void ReplaceChild(Transform parent, string childName, string prefabName)
        {
            var existing = parent.Find(childName);
            if (existing != null)
            {
                var mesh = existing.GetComponentInChildren<MeshFilter>();
                if (mesh != null && mesh.sharedMesh != null && mesh.sharedMesh.name != "Capsule")
                    return;
            }

            var prefab = Load(prefabName);
            if (prefab == null)
                return;

            int layer = existing != null ? existing.gameObject.layer : parent.gameObject.layer;
            if (existing != null)
                Object.Destroy(existing.gameObject);

            var go = Object.Instantiate(prefab, parent, false);
            go.name = childName;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }
    }
}
