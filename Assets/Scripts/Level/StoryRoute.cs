using UnityEngine;

namespace Steamblood
{
    public static class StoryRoute
    {
        static readonly Color Dark = new Color(0.12f, 0.09f, 0.08f);
        static readonly Color Brass = new Color(0.62f, 0.42f, 0.22f);
        static readonly Color Cloth = new Color(0.45f, 0.38f, 0.32f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Prototype")
                return;
            Ensure();
        }

        public static void Ensure()
        {
            if (GameObject.Find("StoryRoot") != null)
                return;
            var root = new GameObject("StoryRoot");
            var story = root.AddComponent<PrologueScene>();
            var tutorial = root.AddComponent<TutorialManager>();
            BuildRoom(root.transform);
            var gate = Cube(root.transform, "TutorialGate", new Vector3(0f, 1.6f, -6.2f), new Vector3(4.2f, 3.2f, 0.35f), Brass);
            tutorial.Bind(gate.transform);
            Stands(root.transform);
            Trigger<ActTransition>(root.transform, "ActGate12", new Vector3(0f, 1.4f, 186f), new Vector3(6f, 3f, 2f)).act = 2;
            Trigger<ActTransition>(root.transform, "ActGate23", new Vector3(0f, 1.4f, 248f), new Vector3(6f, 3f, 2f)).act = 3;
            Voice(root.transform, "VoiceFactory", new Vector3(0f, 1.4f, 34f), "Ты ещё дышишь. Это временно.");
            Voice(root.transform, "VoiceCyber", new Vector3(0f, 1.4f, 90f), "Искры и пар. Ты воюешь инструментами.");
            Voice(root.transform, "VoiceFortress", new Vector3(0f, 2f, 385f), "Подойди. Посмотри, что я построил. И пойми, что ты — ничто.");
            story.hideFlags = HideFlags.None;
        }

        static void BuildRoom(Transform root)
        {
            Cube(root, "StoryFloor", new Vector3(0f, -0.2f, -16f), new Vector3(8f, 0.4f, 26f), Dark);
            Cube(root, "OperatingRoomL", new Vector3(-3.2f, 2f, -22f), new Vector3(0.4f, 4f, 10f), Dark);
            Cube(root, "OperatingRoomR", new Vector3(3.2f, 2f, -22f), new Vector3(0.4f, 4f, 10f), Dark);
            Cube(root, "OperatingRoomBack", new Vector3(0f, 2f, -27.2f), new Vector3(6.4f, 4f, 0.4f), Dark);
            var table = Cube(root, "Table", new Vector3(0f, 0.35f, -24.8f), new Vector3(0.9f, 0.5f, 2f), Brass);
            Strip(table);
            Figure(root, "SurgeonA", new Vector3(-1.4f, 0.9f, -23.2f));
            Figure(root, "SurgeonB", new Vector3(1.5f, 0.9f, -24.4f));
            Figure(root, "Mossol", new Vector3(0.2f, 0.9f, -21.6f));
            Strip(Cube(root, "Tray", new Vector3(0.9f, 0.85f, -22.3f), new Vector3(0.7f, 0.06f, 0.36f), new Color(0.75f, 0.72f, 0.66f)));
            Strip(Cube(root, "ToyFist", new Vector3(0.7f, 0.95f, -22.3f), new Vector3(0.12f, 0.12f, 0.12f), new Color(0.9f, 0.5f, 0.18f)));
            Strip(Cube(root, "ToyRocket", new Vector3(0.9f, 0.95f, -22.3f), new Vector3(0.12f, 0.12f, 0.12f), new Color(0.95f, 0.72f, 0.28f)));
            Strip(Cube(root, "ToyBlade", new Vector3(1.1f, 0.95f, -22.3f), new Vector3(0.12f, 0.12f, 0.12f), new Color(0.35f, 0.95f, 1f)));
            Cube(root, "TutorLeft", new Vector3(-2.2f, 2f, -12f), new Vector3(0.3f, 4f, 12f), Dark);
            Cube(root, "TutorRight", new Vector3(2.2f, 2f, -12f), new Vector3(0.3f, 4f, 12f), Dark);
            Cube(root, "RunWall", new Vector3(-1.55f, 1.6f, -13.2f), new Vector3(0.28f, 3.2f, 1.6f), Brass);
            Cube(root, "SlideBeam", new Vector3(1.35f, 1.15f, -14.6f), new Vector3(1.1f, 0.28f, 0.35f), Brass);
            var board = Cube(root, "TargetBoard", new Vector3(1.7f, 1.4f, -11.2f), new Vector3(0.12f, 0.8f, 0.8f), new Color(0.7f, 0.2f, 0.15f));
            board.GetComponent<Collider>().isTrigger = true;
            var dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            dummy.name = "TutorialDummy";
            dummy.transform.SetParent(root, false);
            dummy.transform.position = new Vector3(1.15f, 0.9f, -10.4f);
            Strip(dummy);
            var enemy = dummy.AddComponent<EnemyDummy>();
            enemy.faction = Faction.Cyber;
            enemy.maxHealth = 100f;
            dummy.AddComponent<TutorialDummy>();
        }

        static void Stands(Transform root)
        {
            Stand(root, 0, -17.5f, "WASD — движение");
            Stand(root, 1, -16.4f, "Space — прыжок. Зажми Space — заряжаемый прыжок.");
            Stand(root, 2, -15.3f, "Shift — дэш.");
            Stand(root, 3, -14.2f, "C — подкат.");
            Stand(root, 4, -13.1f, "Прыжок к стене и ввод вдоль — бег по стене.");
            Stand(root, 5, -12f, "ЛКМ — стрельба. R — перезарядка.");
            Stand(root, 6, -10.6f, "E — добивание, когда у манекена меньше четверти здоровья.");
            Stand(root, 7, -9.2f, "Q — супернавык.");
            Stand(root, 8, -7.8f, "Tab — смена чипа.");
        }

        static void Stand(Transform root, int order, float z, string text)
        {
            var go = new GameObject("Stand" + order);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0f, 1.2f, z);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(4f, 2.4f, 1.1f);
            var stand = go.AddComponent<TutorialStand>();
            stand.order = order;
            stand.text = text;
        }

        static void Figure(Transform root, string name, Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.45f, 0.7f, 0.45f);
            Strip(go);
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = PrototypeAssets.Unlit(Cloth);
        }

        static void Voice(Transform root, string name, Vector3 position, string line)
        {
            var zone = Trigger<VoiceZone>(root, name, position, new Vector3(8f, 3f, 3f));
            zone.line = line;
        }

        static T Trigger<T>(Transform root, string name, Vector3 position, Vector3 size) where T : MonoBehaviour
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            return go.AddComponent<T>();
        }

        static void Strip(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(col);
            else
                Object.DestroyImmediate(col);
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

    public class TutorialDummy : MonoBehaviour
    {
        void Start()
        {
            var dummy = GetComponent<EnemyDummy>();
            if (dummy != null && dummy.IsAlive)
                dummy.TakeDamage(80f);
        }
    }
}
