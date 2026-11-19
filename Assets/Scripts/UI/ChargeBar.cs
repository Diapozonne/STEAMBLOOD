using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class ChargeBar : MonoBehaviour
    {
        public Image fill;
        public GameObject root;
        float shown;

        public void SetCharge(float charge01, bool visible)
        {
            if (root != null)
                root.SetActive(visible);
            if (fill == null)
                return;
            float goal = Mathf.Clamp01(charge01);
            shown = Mathf.Lerp(shown, goal, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            float t = shown;
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Max(0.001f, t), 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            fill.enabled = t > 0.01f;
        }
    }
}
