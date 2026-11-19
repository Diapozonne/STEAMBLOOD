using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Steamblood
{
    public class Interactable : MonoBehaviour
    {
        public static Interactable Focus { get; private set; }

        public float range = 2.4f;
        public virtual string Prompt => "E — взаимодействовать";

        static readonly List<Interactable> live = new List<Interactable>();

        protected virtual void OnEnable()
        {
            live.Add(this);
        }

        protected virtual void OnDisable()
        {
            live.Remove(this);
            if (Focus == this)
                Focus = null;
        }

        void Update()
        {
            if (live.Count == 0 || live[0] != this)
                return;
            Scan();
        }

        public static void Scan()
        {
            var player = FindAnyObjectByType<PlayerMotor>();
            Interactable best = null;
            float bestDist = 99f;
            if (player != null && !PlayerInputHandler.MenuOpen && !LoreRead.IsOpen)
            {
                for (int i = 0; i < live.Count; i++)
                {
                    var item = live[i];
                    if (item == null || !item.isActiveAndEnabled)
                        continue;
                    float dist = Vector3.Distance(player.transform.position, item.transform.position);
                    if (dist <= item.range && dist < bestDist)
                    {
                        bestDist = dist;
                        best = item;
                    }
                }
            }
            Focus = best;
            if (best == null)
                return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                best.Use(player);
        }

        public virtual void Use(PlayerMotor player)
        {
        }
    }

    public class Door : Interactable
    {
        public bool locked = true;
        public bool IsOpen { get; private set; }

        Vector3 shut;
        Vector3 goal;
        bool placed;

        void Start()
        {
            shut = transform.position;
            goal = shut;
            placed = true;
        }

        void LateUpdate()
        {
            if (!placed)
                return;
            if ((transform.position - goal).sqrMagnitude > 0.0004f)
                transform.position = Vector3.MoveTowards(transform.position, goal, 2.8f * Time.deltaTime);
        }

        public void Unlock()
        {
            locked = false;
        }

        public bool Open()
        {
            if (!placed)
            {
                shut = transform.position;
                placed = true;
            }
            if (locked)
                return false;
            IsOpen = true;
            goal = shut + Vector3.up * 2.6f;
            return true;
        }

        public override void Use(PlayerMotor player)
        {
            if (locked)
            {
                Object.FindAnyObjectByType<HUDController>()?.ShowBanner("ЗАПЕРТО");
                return;
            }
            if (!placed)
            {
                shut = transform.position;
                placed = true;
            }
            IsOpen = !IsOpen;
            goal = IsOpen ? shut + Vector3.up * 2.6f : shut;
        }
    }

    public class Lever : Interactable
    {
        public Door door;
        public bool Pulled { get; private set; }

        public override string Prompt => Pulled ? "Рычаг опущен" : "E — рычаг";

        public override void Use(PlayerMotor player)
        {
            if (Pulled)
                return;
            Pulled = true;
            transform.localRotation = Quaternion.Euler(-55f, 0f, 0f);
            if (door != null)
            {
                door.Unlock();
                door.Open();
            }
            AudioManager.Cue(a => a.Charge, 0.1f, "lever");
        }
    }

    public class Terminal : Interactable
    {
        public string lore = "Пустой терминал.";
        public ElectricFloor floor;
        public bool Read { get; private set; }

        public override string Prompt => "E — терминал";

        public override void Use(PlayerMotor player)
        {
            if (LoreRead.IsOpen)
                return;
            Read = true;
            if (floor != null)
                floor.Silence();
            LoreRead.Show(lore);
        }
    }

    public class VendingMachine : Interactable
    {
        public int Sales { get; private set; }

        public override string Prompt
        {
            get
            {
                var resources = Object.FindAnyObjectByType<PlayerResources>();
                if (resources != null && resources.Health < resources.MaxHealth - 0.5f)
                    return "E — аптечка (15 воды)";
                if (resources != null && resources.Electricity < resources.MaxElectricity - 0.5f)
                    return "E — батарея (10 воды)";
                return "E — патроны (8 воды)";
            }
        }

        public override void Use(PlayerMotor player)
        {
            if (player == null)
                return;
            var resources = player.GetComponent<PlayerResources>();
            var hud = Object.FindAnyObjectByType<HUDController>();
            if (resources == null)
                return;
            if (resources.Health < resources.MaxHealth - 0.5f)
            {
                if (resources.Water < 15f)
                {
                    hud?.ShowBanner("НЕ ХВАТАЕТ ВОДЫ");
                    return;
                }
                resources.SpendWater(15f);
                resources.AddHealth(25f);
                Sales++;
                AudioManager.Cue(a => a.Buy);
                return;
            }
            if (resources.Electricity < resources.MaxElectricity - 0.5f)
            {
                if (resources.Water < 10f)
                {
                    hud?.ShowBanner("НЕ ХВАТАЕТ ВОДЫ");
                    return;
                }
                resources.SpendWater(10f);
                resources.AddElectricity(25f);
                Sales++;
                AudioManager.Cue(a => a.Buy);
                return;
            }
            if (resources.Water < 8f)
            {
                hud?.ShowBanner("НЕ ХВАТАЕТ ВОДЫ");
                return;
            }
            resources.SpendWater(8f);
            player.GetComponent<WeaponManager>()?.AddReserve(12);
            Sales++;
            AudioManager.Cue(a => a.Buy);
        }
    }

    public class LoreRead : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        static LoreRead instance;
        Text body;

        public static void Show(string text)
        {
            if (instance == null)
                instance = Build();
            instance.body.text = text;
            instance.gameObject.SetActive(true);
            IsOpen = true;
            PlayerInputHandler.MenuOpen = true;
        }

        public static void Close()
        {
            IsOpen = false;
            PlayerInputHandler.MenuOpen = false;
            if (instance != null)
                instance.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen)
                return;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                Close();
        }

        static LoreRead Build()
        {
            var canvas = StationWidgets.Canvas("LoreRead");
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(canvas.transform, false);
            var image = panel.AddComponent<Image>();
            image.color = new Color(0.08f, 0.07f, 0.06f, 0.94f);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(720f, 280f);
            var text = Line(panel.transform, "", 24, new Color(0.95f, 0.88f, 0.72f), new Vector2(0f, 20f), new Vector2(640f, 180f));
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Line(panel.transform, "E — закрыть", 18, new Color(0.7f, 0.75f, 0.8f), new Vector2(0f, -100f), new Vector2(640f, 32f));
            var reader = canvas.AddComponent<LoreRead>();
            reader.body = text;
            return reader;
        }

        static Text Line(Transform parent, string value, int size, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            return text;
        }
    }
}
