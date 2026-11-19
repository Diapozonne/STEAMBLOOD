using UnityEngine;

namespace Steamblood
{
    public static class FlashbackLayout
    {
        public static void Ensure()
        {
            var player = Object.FindAnyObjectByType<PlayerMotor>();
            if (player != null)
            {
                if (player.GetComponent<FlashbackManager>() == null)
                    player.gameObject.AddComponent<FlashbackManager>();
                if (player.GetComponent<PlayerAutoPilot>() == null)
                    player.gameObject.AddComponent<PlayerAutoPilot>();
                if (player.GetComponent<RageSystem>() == null)
                    player.gameObject.AddComponent<RageSystem>();
            }

            var gate = GameObject.Find("MemoryTrigger");
            if (gate == null)
            {
                gate = new GameObject("MemoryTrigger");
                var box = gate.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(3.4f, 2.6f, 2.2f);
                var trigger = gate.AddComponent<FlashbackTrigger>();
                trigger.flashbackId = 1;
                gate.transform.position = new Vector3(0f, 1.2f, 68f);
            }

            EnsureFamily();

            if (GameObject.Find("FlashbackForest") != null)
                return;

            var root = new GameObject("FlashbackForest");
            root.transform.position = new Vector3(42f, 0f, -16f);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ForestFloor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(14f, 0.2f, 22f);
            Paint(floor, new Color(0.12f, 0.28f, 0.14f));

            for (int i = 0; i < 8; i++)
            {
                float z = -8f + i * 2.3f;
                Tree(root.transform, new Vector3(-3.4f, 0f, z));
                Tree(root.transform, new Vector3(3.4f, 0f, z + 0.8f));
            }

            var start = new GameObject("FlashbackStart");
            start.transform.SetParent(root.transform, false);
            start.transform.localPosition = new Vector3(0f, 0.1f, -8f);
            start.transform.localRotation = Quaternion.identity;

            var walkerGo = new GameObject("FlashbackWalker");
            walkerGo.transform.SetParent(root.transform, false);
            walkerGo.transform.localPosition = start.transform.localPosition;
            var walker = walkerGo.AddComponent<FlashbackWalker>();
            walker.enabled = false;

            var photo = new GameObject("FlashbackPhoto");
            photo.transform.SetParent(root.transform, false);
            photo.transform.localPosition = new Vector3(0f, 1.2f, 8f);
            var photoBox = photo.AddComponent<BoxCollider>();
            photoBox.isTrigger = true;
            photoBox.size = new Vector3(4f, 3f, 2.4f);
            var photoTrigger = photo.AddComponent<FlashbackTrigger>();
            photoTrigger.photo = true;

            var lightGo = new GameObject("ForestLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 4.5f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.55f, 1f, 0.62f);
            light.intensity = 3.2f;
            light.range = 24f;
            Repaint();
        }

        public static void SetFamily(bool visible)
        {
            var found = Object.FindObjectsByType<FamilyMarker>(FindObjectsInactive.Include);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] == null)
                    continue;
                found[i].gameObject.SetActive(visible);
                if (!visible)
                    continue;
                foreach (var renderer in found[i].GetComponentsInChildren<Renderer>(true))
                {
                    Color color = renderer.gameObject.name == "Child"
                        ? new Color(0.95f, 0.78f, 0.42f)
                        : new Color(0.82f, 0.45f, 0.42f);
                    renderer.sharedMaterial = PrototypeAssets.Unlit(color);
                }
            }
        }

        static void EnsureFamily()
        {
            if (Object.FindObjectsByType<FamilyMarker>(FindObjectsInactive.Include).Length == 0)
            {
                var root = new GameObject("Family");
                root.AddComponent<FamilyMarker>();
                Figure(root.transform, "Wife", new Vector3(-0.4f, 0.9f, 11.2f), new Vector3(0.5f, 0.9f, 0.5f), new Color(0.82f, 0.45f, 0.42f));
                Figure(root.transform, "Child", new Vector3(0.5f, 0.55f, 11.7f), new Vector3(0.36f, 0.55f, 0.36f), new Color(0.95f, 0.78f, 0.42f));
                root.SetActive(false);
            }

            if (GameObject.Find("FamilyPhoto") != null)
                return;
            var photo = new GameObject("FamilyPhoto");
            photo.transform.position = new Vector3(0f, 1.2f, 11.5f);
            var photoBox = photo.AddComponent<BoxCollider>();
            photoBox.isTrigger = true;
            photoBox.size = new Vector3(3.6f, 2.8f, 3.2f);
            var photoTrigger = photo.AddComponent<FlashbackTrigger>();
            photoTrigger.photo = true;
        }

        static void Figure(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = name;
            body.transform.SetParent(parent, false);
            body.transform.position = position;
            body.transform.localScale = scale;
            var collider = body.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
            Paint(body, color);
        }

        public static void Repaint()
        {
            var root = GameObject.Find("FlashbackForest");
            if (root == null)
                return;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                Color color = renderer.gameObject.name switch
                {
                    "Crown" => new Color(0.16f, 0.48f, 0.2f),
                    "Trunk" => new Color(0.32f, 0.2f, 0.1f),
                    _ => new Color(0.12f, 0.28f, 0.14f)
                };
                renderer.sharedMaterial = PrototypeAssets.Unlit(color);
            }
        }

        static void Tree(Transform parent, Vector3 local)
        {
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trunk.name = "Trunk";
            trunk.transform.SetParent(parent, false);
            trunk.transform.localPosition = local + new Vector3(0f, 1.1f, 0f);
            trunk.transform.localScale = new Vector3(0.35f, 2.2f, 0.35f);
            Paint(trunk, new Color(0.32f, 0.2f, 0.1f));

            var crown = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crown.name = "Crown";
            crown.transform.SetParent(parent, false);
            crown.transform.localPosition = local + new Vector3(0f, 2.7f, 0f);
            crown.transform.localScale = new Vector3(1.5f, 1.3f, 1.5f);
            Paint(crown, new Color(0.16f, 0.48f, 0.2f));
        }

        static void Paint(GameObject go, Color color)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(color);
        }
    }
}
