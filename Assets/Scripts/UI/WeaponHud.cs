using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class WeaponHud : MonoBehaviour
    {
        public Image[] slots = new Image[5];
        public Image heatFill;
        public GameObject heatRoot;
        public Image lastChance;
        public Text ammoText;

        WeaponManager guns;
        PlayerResources resources;

        public static WeaponHud Create(RectTransform parent, Text ammo)
        {
            var go = new GameObject("WeaponHud", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<WeaponHud>();
            hud.ammoText = ammo;
            var root = go.GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(1f, 0f);
            root.anchoredPosition = new Vector2(-28f, 78f);
            root.sizeDelta = new Vector2(260f, 90f);

            for (int i = 0; i < 5; i++)
            {
                var slot = NewImage(root, "Slot" + (i + 1), new Color(0.16f, 0.13f, 0.1f, 0.9f));
                var rt = slot.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-i * 48f, 0f);
                rt.sizeDelta = new Vector2(40f, 40f);
                var label = NewText(rt, i == 4 ? "G" : (i + 1).ToString(), 16);
                Stretch(label.rectTransform);
                hud.slots[i] = slot;
            }

            var heat = new GameObject("Heat", typeof(RectTransform));
            heat.transform.SetParent(root, false);
            var heatRt = heat.GetComponent<RectTransform>();
            heatRt.anchorMin = heatRt.anchorMax = new Vector2(1f, 0f);
            heatRt.pivot = new Vector2(1f, 0f);
            heatRt.anchoredPosition = new Vector2(0f, 48f);
            heatRt.sizeDelta = new Vector2(180f, 10f);
            var back = NewImage(heatRt, "Back", new Color(0.12f, 0.08f, 0.06f, 0.9f));
            Stretch(back.rectTransform);
            hud.heatFill = NewImage(back.rectTransform, "Fill", new Color(1f, 0.45f, 0.12f));
            hud.heatFill.type = Image.Type.Filled;
            hud.heatFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(hud.heatFill.rectTransform);
            hud.heatRoot = heat;
            heat.SetActive(false);

            hud.lastChance = NewImage(root, "LastChance", new Color(0.75f, 0.55f, 0.28f, 1f));
            var lc = hud.lastChance.rectTransform;
            lc.anchorMin = lc.anchorMax = new Vector2(1f, 0f);
            lc.pivot = new Vector2(1f, 0f);
            lc.anchoredPosition = new Vector2(0f, 64f);
            lc.sizeDelta = new Vector2(22f, 22f);
            var mark = NewText(lc, "P", 12);
            Stretch(mark.rectTransform);
            return hud;
        }

        public void Refresh()
        {
            guns ??= FindAnyObjectByType<WeaponManager>();
            resources ??= FindAnyObjectByType<PlayerResources>();
            var gun = guns != null ? guns.Current : null;
            if (ammoText != null)
            {
                if (gun == null)
                    ammoText.text = "—";
                else if (gun is SteamRifle rifle)
                    ammoText.text = $"{gun.WeaponName}  {gun.Ammo}/{gun.data.ammoMax}  B{rifle.Balloons}";
                else if (gun is RocketLauncher launcher)
                    ammoText.text = $"{gun.WeaponName}  {(launcher.Smart ? "УМН" : "КАСС")}  {gun.Ammo}/{gun.Reserve}";
                else
                    ammoText.text = $"{gun.WeaponName}  {gun.Ammo}/{gun.Reserve}";
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                    continue;
                bool owned = guns == null || i == 3 || guns.Owns(i);
                bool on = owned && guns != null && guns.Index == i;
                slots[i].color = !owned
                    ? new Color(0.08f, 0.07f, 0.07f, 0.35f)
                    : on
                        ? new Color(0.9f, 0.68f, 0.32f, 1f)
                        : new Color(0.16f, 0.12f, 0.09f, 0.85f);
            }

            bool showHeat = gun != null && gun.ShowHeat;
            if (heatRoot != null && heatRoot.activeSelf != showHeat)
                heatRoot.SetActive(showHeat);
            if (heatFill != null && gun != null)
                heatFill.fillAmount = gun.Heat01;

            var pistol = guns != null && guns.slots != null && guns.slots.Length > 0 ? guns.slots[0] as Pistol : null;
            if (lastChance != null && pistol != null)
            {
                if (pistol.LastChanceSpent)
                    lastChance.color = new Color(0.25f, 0.22f, 0.18f, 0.45f);
                else if (pistol.LastChanceReady)
                {
                    float pulse = 0.75f + Mathf.PingPong(Time.time * 2f, 0.25f);
                    lastChance.color = new Color(1f, 0.72f, 0.25f, 1f) * pulse;
                    lastChance.color = new Color(lastChance.color.r, lastChance.color.g, lastChance.color.b, 1f);
                }
                else
                    lastChance.color = new Color(0.72f, 0.55f, 0.28f, 0.9f);
            }
        }

        static Image NewImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = color;
            return image;
        }

        static Text NewText(RectTransform parent, string value, int size)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.95f, 0.9f, 0.8f, 1f);
            return text;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
