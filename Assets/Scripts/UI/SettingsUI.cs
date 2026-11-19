using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class SettingsUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        GameSettings draft;
        int resolutionIndex;
        Resolution[] resolutions;
        Text qualityLabel;
        Text resolutionLabel;
        Text fullLabel;
        Text vsyncLabel;
        Text motionLabel;
        Text bloomLabel;
        Text vignetteLabel;
        Text invertLabel;
        Text brightLabel;
        Text fovLabel;
        Text masterLabel;
        Text musicLabel;
        Text sfxLabel;
        Text lookLabel;
        GameObject graphics;
        GameObject sound;
        GameObject controls;

        public static SettingsUI Open(Transform parent)
        {
            var go = new GameObject("SettingsUI", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var ui = go.AddComponent<SettingsUI>();
            ui.Build();
            IsOpen = true;
            return ui;
        }

        public void Close()
        {
            IsOpen = false;
            Destroy(gameObject);
        }

        void Build()
        {
            SettingsManager.Load();
            draft = SettingsManager.Data;
            resolutions = SettingsManager.Resolutions();
            resolutionIndex = 0;
            for (int i = 0; i < resolutions.Length; i++)
            {
                if (resolutions[i].width == draft.width && resolutions[i].height == draft.height)
                    resolutionIndex = i;
            }

            var panel = Image("Panel", new Color(0.07f, 0.05f, 0.04f, 0.96f), new Vector2(0.5f, 0.5f), new Vector2(980f, 760f));
            Label(panel.transform, "НАСТРОЙКИ", 34, new Vector2(0f, 330f), new Color(1f, 0.78f, 0.42f));
            Cycle(panel.transform, "Графика", new Vector2(-300f, 270f), () => Show(0));
            Cycle(panel.transform, "Звук", new Vector2(0f, 270f), () => Show(1));
            Cycle(panel.transform, "Управление", new Vector2(300f, 270f), () => Show(2));

            graphics = Page(panel.transform);
            qualityLabel = Row(graphics.transform, "Качество", 160f, () => ShiftQuality(-1), () => ShiftQuality(1));
            resolutionLabel = Row(graphics.transform, "Разрешение", 90f, () => ShiftResolution(-1), () => ShiftResolution(1));
            fullLabel = ToggleRow(graphics.transform, "Полный экран", 20f, () => { draft.fullscreen = !draft.fullscreen; Refresh(); });
            vsyncLabel = ToggleRow(graphics.transform, "VSync", -50f, () => { draft.vsync = !draft.vsync; Refresh(); });
            SliderRow(graphics.transform, "Яркость", -120f, 0.5f, 2f, draft.brightness, value => { draft.brightness = value; Refresh(); }, out brightLabel);
            SliderRow(graphics.transform, "Поле зрения", -190f, 60f, 100f, draft.fov, value => { draft.fov = value; Refresh(); }, out fovLabel);
            motionLabel = ToggleRow(graphics.transform, "Motion Blur", -260f, () => { draft.motion = !draft.motion; Refresh(); });
            bloomLabel = ToggleRow(graphics.transform, "Bloom", -330f, () => { draft.bloom = !draft.bloom; Refresh(); });
            vignetteLabel = ToggleRow(graphics.transform, "Vignette", -400f, () => { draft.vignette = !draft.vignette; Refresh(); });

            sound = Page(panel.transform);
            SliderRow(sound.transform, "Общая", 120f, 0f, 100f, draft.master * 100f, value => { draft.master = value / 100f; Refresh(); }, out masterLabel);
            SliderRow(sound.transform, "Музыка", 40f, 0f, 100f, draft.music * 100f, value => { draft.music = value / 100f; Refresh(); }, out musicLabel);
            SliderRow(sound.transform, "Эффекты", -40f, 0f, 100f, draft.sfx * 100f, value => { draft.sfx = value / 100f; Refresh(); }, out sfxLabel);

            controls = Page(panel.transform);
            SliderRow(controls.transform, "Мышь", 140f, 0.5f, 3f, draft.look, value => { draft.look = value; Refresh(); }, out lookLabel);
            invertLabel = ToggleRow(controls.transform, "Инверсия Y", 60f, () => { draft.invertY = !draft.invertY; Refresh(); });
            var keys = Label(controls.transform, "WASD движение\nSpace прыжок, зажать — заряд\nShift рывок    C подкат\nЛКМ выстрел    R перезарядка\nE добивание / взаимодействие\nQ супернавык    Tab чипы\n1–3 оружие    4 имплант", 20, new Vector2(0f, -80f), new Color(0.82f, 0.86f, 0.9f));
            keys.alignment = TextAnchor.UpperCenter;
            keys.rectTransform.sizeDelta = new Vector2(640f, 220f);

            Cycle(panel.transform, "Применить", new Vector2(-220f, -330f), Apply);
            Cycle(panel.transform, "Назад", new Vector2(0f, -330f), Close);
            Cycle(panel.transform, "Сбросить", new Vector2(220f, -330f), () =>
            {
                draft = SettingsManager.Defaults();
                SettingsManager.Save(draft);
                Refresh();
            });
            Show(0);
            Refresh();
        }

        void Apply()
        {
            if (resolutions != null && resolutions.Length > 0)
            {
                var picked = resolutions[Mathf.Clamp(resolutionIndex, 0, resolutions.Length - 1)];
                draft.width = picked.width;
                draft.height = picked.height;
            }
            SettingsManager.Save(draft);
        }

        void Show(int index)
        {
            if (graphics != null)
                graphics.SetActive(index == 0);
            if (sound != null)
                sound.SetActive(index == 1);
            if (controls != null)
                controls.SetActive(index == 2);
        }

        void ShiftQuality(int dir)
        {
            draft.quality = (draft.quality + dir + 4) % 4;
            Refresh();
        }

        void ShiftResolution(int dir)
        {
            if (resolutions == null || resolutions.Length == 0)
                return;
            resolutionIndex = (resolutionIndex + dir + resolutions.Length) % resolutions.Length;
            draft.width = resolutions[resolutionIndex].width;
            draft.height = resolutions[resolutionIndex].height;
            Refresh();
        }

        void Refresh()
        {
            string[] names = { "Низкое", "Среднее", "Высокое", "Ультра" };
            if (qualityLabel != null)
                qualityLabel.text = names[Mathf.Clamp(draft.quality, 0, 3)];
            if (resolutionLabel != null)
                resolutionLabel.text = draft.width + " × " + draft.height;
            SetToggle(fullLabel, draft.fullscreen);
            SetToggle(vsyncLabel, draft.vsync);
            SetToggle(motionLabel, draft.motion);
            SetToggle(bloomLabel, draft.bloom);
            SetToggle(vignetteLabel, draft.vignette);
            SetToggle(invertLabel, draft.invertY);
            if (brightLabel != null)
                brightLabel.text = draft.brightness.ToString("0.00");
            if (fovLabel != null)
                fovLabel.text = Mathf.RoundToInt(draft.fov).ToString();
            if (masterLabel != null)
                masterLabel.text = Mathf.RoundToInt(draft.master * 100f).ToString();
            if (musicLabel != null)
                musicLabel.text = Mathf.RoundToInt(draft.music * 100f).ToString();
            if (sfxLabel != null)
                sfxLabel.text = Mathf.RoundToInt(draft.sfx * 100f).ToString();
            if (lookLabel != null)
                lookLabel.text = draft.look.ToString("0.00");
        }

        static void SetToggle(Text label, bool on)
        {
            if (label != null)
                label.text = on ? "ВКЛ" : "ВЫКЛ";
        }

        GameObject Page(Transform parent)
        {
            var go = new GameObject("Page", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(900f, 560f);
            return go;
        }

        Text Row(Transform parent, string title, float y, UnityEngine.Events.UnityAction left, UnityEngine.Events.UnityAction right)
        {
            Label(parent, title, 22, new Vector2(-250f, y), new Color(0.9f, 0.86f, 0.78f));
            Cycle(parent, "<", new Vector2(40f, y), left);
            var value = Label(parent, "", 22, new Vector2(180f, y), new Color(0.4f, 0.95f, 1f));
            Cycle(parent, ">", new Vector2(340f, y), right);
            return value;
        }

        Text ToggleRow(Transform parent, string title, float y, UnityEngine.Events.UnityAction action)
        {
            Label(parent, title, 22, new Vector2(-220f, y), new Color(0.9f, 0.86f, 0.78f));
            var value = Label(parent, "", 22, new Vector2(180f, y), new Color(0.4f, 0.95f, 1f));
            Cycle(parent, "Переключить", new Vector2(340f, y), action);
            return value;
        }

        void SliderRow(Transform parent, string title, float y, float min, float max, float value, UnityEngine.Events.UnityAction<float> changed, out Text readout)
        {
            Label(parent, title, 22, new Vector2(-280f, y), new Color(0.9f, 0.86f, 0.78f));
            readout = Label(parent, "", 22, new Vector2(340f, y), new Color(0.4f, 0.95f, 1f));
            var go = new GameObject("Slider", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(40f, y);
            rt.sizeDelta = new Vector2(360f, 24f);
            var slider = go.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            var fill = Image("Fill", new Color(0.95f, 0.55f, 0.15f, 1f), new Vector2(0.5f, 0.5f), new Vector2(360f, 8f));
            fill.transform.SetParent(go.transform, false);
            slider.targetGraphic = fill.GetComponent<Image>();
            slider.onValueChanged.AddListener(changed);
        }

        void Cycle(Transform parent, string caption, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(caption, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = new Color(0.16f, 0.12f, 0.1f, 1f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(caption.Length > 8 ? 200f : 150f, 42f);
            var text = Label(go.transform, caption, 18, Vector2.zero, new Color(1f, 0.9f, 0.7f));
            text.rectTransform.sizeDelta = rt.sizeDelta;
            go.AddComponent<MenuGlow>().Bind(image);
        }

        GameObject Image(string name, Color color, Vector2 anchor, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var image = go.AddComponent<Image>();
            image.sprite = PrototypeAssets.White;
            image.color = color;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            return go;
        }

        Text Label(Transform parent, string caption, int size, Vector2 position, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = caption;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(280f, 36f);
            return text;
        }
    }

    public class MenuGlow : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        Image image;
        static readonly Color Idle = new Color(0.11f, 0.08f, 0.07f, 0.96f);
        static readonly Color Hot = new Color(0.16f, 0.38f, 0.42f, 1f);

        public void Bind(Image target)
        {
            image = target;
        }

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (image != null)
                image.color = Hot;
            AudioManager.Cue(audio => audio.WaterDrop);
        }

        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (image != null)
                image.color = Idle;
        }
    }
}
