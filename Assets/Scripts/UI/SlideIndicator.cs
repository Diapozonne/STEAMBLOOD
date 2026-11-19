using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class SlideIndicator : MonoBehaviour
    {
        public Image fill;
        public Text label;
        public Color ready = new Color(0.95f, 0.35f, 0.75f, 1f);
        public Color waiting = new Color(0.35f, 0.22f, 0.3f, 0.95f);

        public void SetReady(float ready01)
        {
            float t = Mathf.Clamp01(ready01);
            if (fill != null)
            {
                fill.fillAmount = Mathf.Lerp(fill.fillAmount, t, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                t = fill.fillAmount;
                fill.color = t >= 0.999f ? ready : waiting;
            }
            if (label != null)
                label.color = t >= 0.999f ? ready : new Color(0.75f, 0.7f, 0.72f, 1f);
        }
    }
}
