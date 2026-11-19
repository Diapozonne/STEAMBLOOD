using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class ResourceBar : MonoBehaviour
    {
        public Image frame;
        public Image fill;
        public Text number;
        public string label = "HP";
        public static float BlinkUntil;
        Color fillColor = Color.white;
        float shown = -1f;
        float target;
        float targetMax;
        bool tracking;

        public static void BlinkOnce()
        {
            BlinkUntil = Time.unscaledTime + 0.35f;
        }

        public void Configure(string caption, Color fillColor, Color frameColor)
        {
            label = caption;
            this.fillColor = fillColor;
            if (fill != null)
                fill.color = fillColor;
            if (frame != null)
                frame.color = frameColor;
        }

        public void SetValue(float current, float max)
        {
            target = current;
            targetMax = max;
            tracking = true;
            if (shown < 0f)
                shown = current;
        }

        void Update()
        {
            if (!tracking)
                return;
            shown = Mathf.Lerp(shown, target, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            if (Mathf.Abs(shown - target) < 0.05f)
                shown = target;
            Paint(shown, targetMax);
            if (fill != null)
            {
                float flick = 0.9f + Mathf.Sin(Time.unscaledTime * 16f) * 0.1f;
                Color color = fillColor;
                float left = BlinkUntil - Time.unscaledTime;
                if (left > 0f)
                    color = Color.Lerp(fillColor, Color.white, Mathf.Clamp01(left / 0.2f));
                fill.color = new Color(color.r * flick, color.g * flick, color.b * flick, color.a);
            }
        }

        void Paint(float current, float max)
        {
            float t = max <= 0.01f ? 0f : Mathf.Clamp01(current / max);
            if (fill != null)
            {
                var rt = fill.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(Mathf.Max(0.001f, t), 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                fill.enabled = t > 0.005f;
            }
            if (number != null)
            {
                int cur = Mathf.CeilToInt(Mathf.Max(0f, current));
                int cap = Mathf.CeilToInt(Mathf.Max(1f, max));
                number.text = $"{label}: {cur}/{cap}";
            }
        }
    }
}
