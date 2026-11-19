using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class WallRunIndicator : MonoBehaviour
    {
        public Image fill;
        public GameObject root;

        public void Set(float remaining01, bool visible)
        {
            if (root != null && root.activeSelf != visible)
                root.SetActive(visible);
            if (fill != null)
                fill.fillAmount = Mathf.Clamp01(remaining01);
        }
    }
}
