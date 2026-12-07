using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Steamblood
{
    public class WeaponPickup : Interactable
    {
        public static readonly System.Collections.Generic.List<WeaponPickup> Marks = new System.Collections.Generic.List<WeaponPickup>();

        public int slot;
        public string gunName = "оружие";
        public string banner = "Оружие";
        public Color markColor = new Color(1f, 0.78f, 0.35f);

        public override string Prompt => "E — поднять " + gunName;

        Transform mark;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Marks.Contains(this))
                Marks.Add(this);
        }

        protected override void OnDisable()
        {
            Marks.Remove(this);
            base.OnDisable();
        }

        void Update()
        {
            if (mark == null)
                return;
            float bob = Mathf.Sin(Time.time * 2.4f + slot) * 0.07f;
            mark.localPosition = new Vector3(0f, 1.15f + bob, 0f);
            var cam = Camera.main;
            if (cam == null)
                return;
            Vector3 to = mark.position - cam.transform.position;
            if (to.sqrMagnitude > 0.001f)
                mark.rotation = Quaternion.LookRotation(to);
        }

        void OnTriggerEnter(Collider other)
        {
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor != null)
                Use(motor);
        }

        // AfterSceneLoad срабатывает ОДИН раз за запуск приложения - для самой первой сцены.
        // Prototype загружается из MainMenu позже, поэтому раньше пикапов в нём не было вообще
        // (в самой сцене они не сохранены) и шаг обучения "Подбери пистолет" нельзя было выполнить.
        // Теперь слушаем sceneLoaded, как это делает WorldLook.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            PlaceForScene(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
                return;
            PlaceForScene(scene);
        }

        static void PlaceForScene(Scene scene)
        {
            if (!scene.IsValid())
                return;
            if (Object.FindAnyObjectByType<PlayerMotor>() == null)
                return;
            string name = scene.name;
            var brass = new Color(1f, 0.62f, 0.22f);
            if (name == "Prototype")
            {
                Place(scene, 0, "PickupPistol", "пистолет", "Пистолет", new Vector3(-0.35f, 0.82f, -16.9f), new Color(1f, 0.78f, 0.32f));
                Place(scene, 1, "PickupRifle", "винтовку", "Винтовка", new Vector3(1.15f, 0.82f, 32f), new Color(1f, 0.48f, 0.18f));
                Place(scene, 2, "PickupShotgun", "дробовик", "Дробовик", new Vector3(-1.15f, 0.82f, 190f), new Color(0.35f, 0.9f, 0.95f));
                Place(scene, 4, "PickupRocket", "ракетницу", "Ракетница", new Vector3(1.4f, 0.82f, 188f), brass);
            }
            else if (name == "Level_1_Factory")
            {
                Place(scene, 0, "PickupPistol", "пистолет", "Пистолет", new Vector3(2.2f, 0.9f, 7f), new Color(1f, 0.78f, 0.32f));
                Place(scene, 1, "PickupRifle", "винтовку", "Винтовка", new Vector3(-4.2f, 0.9f, 46f), new Color(1f, 0.48f, 0.18f));
                Place(scene, 4, "PickupRocket", "ракетницу", "Ракетница", new Vector3(3.2f, 0.9f, 129f), brass);
            }
            else if (name == "Level_2_Slums")
            {
                Place(scene, 0, "PickupPistol", "пистолет", "Пистолет", new Vector3(1.2f, 0.9f, 8f), new Color(1f, 0.78f, 0.32f));
                Place(scene, 1, "PickupRifle", "винтовку", "Винтовка", new Vector3(-1.6f, 0.9f, 66f), new Color(1f, 0.48f, 0.18f));
                Place(scene, 2, "PickupShotgun", "дробовик", "Дробовик", new Vector3(1.4f, 0.9f, 156f), new Color(0.35f, 0.9f, 0.95f));
                Place(scene, 4, "PickupRocket", "ракетницу", "Ракетница", new Vector3(-1.8f, 0.9f, 156f), brass);
            }
            else if (name == "Level_3_Fortress")
            {
                Place(scene, 0, "PickupPistol", "пистолет", "Пистолет", new Vector3(1.4f, 0.9f, 8f), new Color(1f, 0.78f, 0.32f));
                Place(scene, 1, "PickupRifle", "винтовку", "Винтовка", new Vector3(-1.6f, 0.9f, 160f), new Color(1f, 0.48f, 0.18f));
                Place(scene, 2, "PickupShotgun", "дробовик", "Дробовик", new Vector3(1.5f, 0.9f, 164f), new Color(0.35f, 0.9f, 0.95f));
                Place(scene, 4, "PickupRocket", "ракетницу", "Ракетница", new Vector3(2.4f, 0.9f, 164f), brass);
            }
        }

        static bool ExistsIn(Scene scene, string rootName)
        {
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].name == rootName)
                    return true;
            }
            return false;
        }

        static void Place(Scene scene, int slot, string name, string prompt, string banner, Vector3 position, Color color)
        {
            if (ExistsIn(scene, name))
                return;
            var root = new GameObject(name);
            root.transform.position = position;
            var stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stand.name = "Stand";
            stand.transform.SetParent(root.transform, false);
            stand.transform.localScale = new Vector3(0.46f, 0.1f, 0.3f);
            var standRend = stand.GetComponent<Renderer>();
            if (standRend != null)
                standRend.sharedMaterial = PrototypeAssets.Unlit(new Color(0.42f, 0.3f, 0.16f));
            Prop(root.transform, "Slide", new Vector3(0f, 0.16f, 0.02f), new Vector3(0.06f, 0.05f, 0.28f), color);
            Prop(root.transform, "Grip", new Vector3(0f, 0.08f, -0.06f), new Vector3(0.045f, 0.1f, 0.05f), color * 0.75f);
            var beam = Prop(root.transform, "Beam", new Vector3(0f, 1.35f, 0f), new Vector3(0.035f, 2.2f, 0.035f), new Color(color.r, color.g, color.b, 1f));
            var beamRend = beam.GetComponent<Renderer>();
            if (beamRend != null)
                beamRend.sharedMaterial = PrototypeAssets.Unlit(color);
            var lightGo = new GameObject("Glow");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 7f;
            light.intensity = 2.4f;
            var mark = new GameObject("Mark", typeof(RectTransform));
            mark.transform.SetParent(root.transform, false);
            var canvas = mark.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var mrt = mark.GetComponent<RectTransform>();
            mrt.sizeDelta = new Vector2(280f, 72f);
            mrt.localScale = Vector3.one * 0.0045f;
            var label = mark.AddComponent<Text>();
            label.font = PrototypeAssets.Font;
            label.fontSize = 36;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = banner;
            label.raycastTarget = false;
            var pickup = root.AddComponent<WeaponPickup>();
            pickup.slot = slot;
            pickup.gunName = prompt;
            pickup.banner = banner;
            pickup.markColor = color;
            pickup.mark = mark.transform;
            pickup.range = 3.2f;
            pickup.ArmTrigger();
            // sceneLoaded может прийти, пока активной ещё считается старая сцена - кладём пикап строго в загруженную
            SceneManager.MoveGameObjectToScene(root, scene);
        }

        static GameObject Prop(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = PrototypeAssets.Unlit(color);
            var col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);
            return go;
        }

        void Start()
        {
            if (transform.position.y > 2.2f)
                transform.position = new Vector3(transform.position.x, 0.9f, transform.position.z);
            range = Mathf.Max(range, 3.2f);
            Dress();
            ArmTrigger();
            var near = Physics.OverlapSphere(transform.position, 1.35f);
            for (int i = 0; i < near.Length; i++)
            {
                var motor = near[i].GetComponentInParent<PlayerMotor>();
                if (motor != null)
                {
                    Use(motor);
                    return;
                }
            }
        }

        void Dress()
        {
            var cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && !cols[i].isTrigger)
                    cols[i].enabled = false;
            }

            if (mark == null)
            {
                var label = new GameObject("Mark", typeof(RectTransform));
                label.transform.SetParent(transform, false);
                var canvas = label.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                var rect = label.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(280f, 72f);
                rect.localScale = Vector3.one * 0.0045f;
                var text = label.AddComponent<Text>();
                text.font = PrototypeAssets.Font;
                text.fontSize = 36;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = markColor;
                text.text = banner;
                text.raycastTarget = false;
                mark = label.transform;
            }

            if (transform.Find("Gun") != null)
                return;
            string prefabName = slot switch
            {
                0 => "Weapon_Pistol",
                1 => "Weapon_SteamRifle",
                2 => "Weapon_Shotgun",
                4 => "Weapon_RocketLauncher",
                _ => null
            };
            if (prefabName == null)
                return;
            var prefab = BlockoutVisual.Load(prefabName);
            if (prefab == null)
                return;
            var gun = Object.Instantiate(prefab, transform, false);
            gun.name = "Gun";
            gun.transform.localScale = Vector3.one * 2f;
            var gunCols = gun.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < gunCols.Length; i++)
            {
                if (gunCols[i] != null)
                    gunCols[i].enabled = false;
            }
            var renderers = gun.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            gun.transform.position += transform.position + new Vector3(0f, 0.35f, 0f) - bounds.center;
        }

        void ArmTrigger()
        {
            var sphere = GetComponent<SphereCollider>();
            if (sphere == null)
                sphere = gameObject.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 1.35f;
            var body = GetComponent<Rigidbody>();
            if (body == null)
                body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        public override void Use(PlayerMotor player)
        {
            var guns = player != null ? player.GetComponent<WeaponManager>() : null;
            if (guns == null)
                return;
            bool fresh = guns.Grant(slot);
            if (!guns.Owns(slot))
                return;
            if (fresh)
                Object.FindAnyObjectByType<HUDController>()?.ShowBanner(banner);
            gameObject.SetActive(false);
        }
    }
}
