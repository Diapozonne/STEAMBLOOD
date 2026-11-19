using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class DamagePopup : MonoBehaviour
    {
        float age;
        float life = 0.5f;
        Text label;

        public static void Spawn(Vector3 position, float amount)
        {
            var go = new GameObject("DMG");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var root = go.GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(220f, 64f);
            go.transform.position = position + Vector3.up * 0.15f;
            go.transform.localScale = Vector3.one * 0.012f;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.text = $"DMG: {amount:0}";
            text.fontSize = 36;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.84f, 0.4f, 1f);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = text.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var popup = go.AddComponent<DamagePopup>();
            popup.label = text;
            popup.life = 0.8f;
        }

        void Update()
        {
            age += Time.deltaTime;
            float u = Mathf.Clamp01(age / life);
            transform.position += Vector3.up * Time.deltaTime * Mathf.Lerp(1.8f, 0.25f, u);
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 toCam = cam.transform.position - transform.position;
                if (toCam.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(-toCam);
            }
            if (label != null)
            {
                var color = label.color;
                color.a = 1f - u * u;
                label.color = color;
            }
            if (age >= life)
                Destroy(gameObject);
        }
    }
}
