using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public enum Faction
    {
        Steam,
        Cyber,
        Feral,
        Almight
    }

    public class EnemyDummy : MonoBehaviour, IEnemy
    {
        public MovementSettings settings;
        public float maxHealth = 100f;
        public Faction faction = Faction.Steam;

        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;
        public bool CanFinish => IsAlive && !finishing && Health / Mathf.Max(1f, maxHealth) <= Threshold;
        public Faction Side => faction;
        public Transform AimPoint => transform;

        float Threshold => settings != null ? settings.finisherThreshold : 0.25f;

        Renderer body;
        Color baseColor = Color.white;
        Color emission = Color.black;
        bool finishing;
        bool dead;
        float deadTime;
        float flash;
        Transform uiRoot;
        Image hpFill;
        Image marker;
        Text factionLabel;

        void Awake()
        {
            Health = maxHealth;
            body = GetComponent<Renderer>();
            if (body != null)
            {
                var mat = body.material;
                if (mat.HasProperty("_BaseColor"))
                    baseColor = mat.GetColor("_BaseColor");
                else
                    baseColor = mat.color;
                if (mat.HasProperty("_EmissionColor"))
                    emission = mat.GetColor("_EmissionColor");
            }
            BuildWorldUi();
        }

        void LateUpdate()
        {
            if (flash > 0f)
                flash -= Time.deltaTime;

            if (dead)
            {
                deadTime += Time.deltaTime;
                transform.position += Vector3.down * Time.deltaTime * 0.45f;
                if (deadTime > 1.1f)
                    gameObject.SetActive(false);
                return;
            }

            RefreshBody();
            RefreshUi();
            Billboard();
        }

        public void TakeDamage(float amount, RaycastHit hit) => TakeDamage(amount);

        public void TakeDamage(float amount)
        {
            if (!IsAlive || finishing)
                return;
            Health = Mathf.Max(0f, Health - amount);
            flash = 0.08f;
            RefreshBody();
            RefreshUi();
            if (Health <= 0f)
                Die();
        }

        public void BeginFinisher()
        {
            finishing = true;
        }

        public void OnFinisher(PlayerResources resources, MovementSettings moveSettings)
        {
            if (!IsAlive)
                return;

            var used = moveSettings != null ? moveSettings : settings;
            if (resources != null && used != null)
            {
                resources.AddHealth(used.finisherHealthGain);
                if (faction == Faction.Steam)
                    resources.AddWater(used.finisherResourceGain);
                else
                    resources.AddElectricity(used.finisherResourceGain);
                resources.AddAmmo(used.finisherAmmoGain);
            }

            Health = 0f;
            Die();
        }

        void Die()
        {
            dead = true;
            finishing = false;
            var col = GetComponent<Collider>();
            if (col != null)
                col.enabled = false;
            if (uiRoot != null)
                uiRoot.gameObject.SetActive(false);
            RefreshBody();
        }

        void RefreshBody()
        {
            if (body == null)
                return;
            float t = Mathf.Clamp01(Health / Mathf.Max(1f, maxHealth));
            Color color = Color.Lerp(baseColor * 0.12f, baseColor, t);
            if (flash > 0f)
                color = Color.Lerp(color, Color.white, flash / 0.08f);
            var mat = body.material;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            else
                mat.color = color;
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emission * t);
        }

        void RefreshUi()
        {
            if (hpFill != null)
            {
                float t = Mathf.Clamp01(Health / Mathf.Max(1f, maxHealth));
                var rt = hpFill.rectTransform;
                rt.anchorMax = new Vector2(Mathf.Max(0.001f, t), 1f);
            }

            bool show = CanFinish;
            if (marker != null)
            {
                marker.enabled = show;
                if (show)
                {
                    float pulse = Mathf.Lerp(1f, 1.05f, Mathf.PingPong(Time.time * 3f, 1f));
                    marker.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                }
            }
        }

        void Billboard()
        {
            if (uiRoot == null || Camera.main == null)
                return;
            Vector3 toCam = Camera.main.transform.position - uiRoot.position;
            if (toCam.sqrMagnitude > 0.001f)
                uiRoot.rotation = Quaternion.LookRotation(-toCam);
        }

        void BuildWorldUi()
        {
            var canvasGo = new GameObject("DummyUI");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.01f;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var root = canvasGo.GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(160f, 90f);
            uiRoot = canvasGo.transform;

            var barBack = CreateImage(root, "HpBack", PrototypeAssets.White, new Color(0.05f, 0.04f, 0.04f, 0.9f));
            var barRt = barBack.rectTransform;
            barRt.anchorMin = new Vector2(0.1f, 0.15f);
            barRt.anchorMax = new Vector2(0.9f, 0.32f);
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;

            Color fill = faction == Faction.Steam
                ? new Color(0.9f, 0.45f, 0.15f, 1f)
                : new Color(0.2f, 0.85f, 1f, 1f);
            hpFill = CreateImage(barBack.transform, "HpFill", PrototypeAssets.White, fill);
            Stretch(hpFill.rectTransform, 2f, 2f, 2f, 2f);

            marker = CreateImage(root, "FinisherMarker", PrototypeAssets.Diamond, fill);
            var markerRt = marker.rectTransform;
            markerRt.anchorMin = markerRt.anchorMax = new Vector2(0.5f, 0.72f);
            markerRt.sizeDelta = new Vector2(28f, 28f);
            marker.enabled = false;

            var textGo = new GameObject("Faction", typeof(RectTransform));
            textGo.transform.SetParent(root, false);
            factionLabel = textGo.AddComponent<Text>();
            factionLabel.font = PrototypeAssets.Font;
            factionLabel.text = faction == Faction.Steam ? "STEAM" : "CYBER";
            factionLabel.alignment = TextAnchor.MiddleCenter;
            factionLabel.color = fill;
            factionLabel.fontSize = 18;
            factionLabel.raycastTarget = false;
            var textRt = factionLabel.rectTransform;
            textRt.anchorMin = new Vector2(0f, 0.34f);
            textRt.anchorMax = new Vector2(1f, 0.58f);
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
        }

        static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static void Stretch(RectTransform rt, float left, float right, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
