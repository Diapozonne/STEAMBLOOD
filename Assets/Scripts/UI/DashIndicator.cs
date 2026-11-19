using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class DashIndicator : MonoBehaviour
    {
        public Image[] fills;
        public Color ready = new Color(0.35f, 0.85f, 1f, 1f);
        public Color charging = new Color(0.95f, 0.65f, 0.25f, 1f);
        public Color empty = new Color(0.25f, 0.28f, 0.32f, 0.9f);

        public void Set(int charges, int max, float recharge01)
        {
            if (fills == null)
                return;
            for (int i = 0; i < fills.Length; i++)
            {
                if (fills[i] == null)
                    continue;
                float amount = i < charges ? 1f : (i == charges ? recharge01 : 0f);
                fills[i].fillAmount = Mathf.Lerp(fills[i].fillAmount, amount, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                amount = fills[i].fillAmount;
                fills[i].color = amount >= 0.999f ? ready : (amount > 0.01f ? charging : empty);
            }
        }
    }
}
