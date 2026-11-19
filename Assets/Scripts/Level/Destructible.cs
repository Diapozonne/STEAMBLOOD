using UnityEngine;

namespace Steamblood
{
    public enum PropKind
    {
        Crate,
        Brass,
        Cyber,
        Explosive
    }

    public class Destructible : MonoBehaviour
    {
        public PropKind kind;
        public float maxHealth;
        public float dropChance = 0.3f;
        public SecretZone opens;

        public float Health => health;
        public bool Broken => broken;

        float health;
        bool broken;
        bool ready;
        Color tint = new Color(0.45f, 0.3f, 0.16f);
        Renderer rend;
        Material calm;
        Material cracked;

        void Start()
        {
            Boot();
        }

        public void Boot()
        {
            if (ready)
                return;
            ready = true;
            switch (kind)
            {
                case PropKind.Brass:
                    if (maxHealth < 1f)
                        maxHealth = 50f;
                    tint = new Color(0.72f, 0.55f, 0.22f);
                    break;
                case PropKind.Cyber:
                    if (maxHealth < 1f)
                        maxHealth = 50f;
                    tint = new Color(0.2f, 0.62f, 0.72f);
                    break;
                case PropKind.Explosive:
                    if (maxHealth < 1f)
                        maxHealth = 20f;
                    dropChance = 0f;
                    tint = new Color(0.86f, 0.24f, 0.1f);
                    break;
                default:
                    if (maxHealth < 1f)
                        maxHealth = 30f;
                    tint = new Color(0.48f, 0.31f, 0.16f);
                    break;
            }
            health = maxHealth;
            rend = GetComponent<Renderer>();
            calm = PrototypeAssets.Unlit(tint);
            cracked = PrototypeAssets.Unlit(Color.Lerp(tint, new Color(0.08f, 0.05f, 0.04f), 0.72f));
            if (rend != null)
                rend.sharedMaterial = calm;
        }

        public void TakeDamage(float amount)
        {
            Boot();
            if (broken || amount <= 0f)
                return;
            health = Mathf.Max(0f, health - amount);
            if (rend != null && health <= maxHealth * 0.66f)
                rend.sharedMaterial = cracked;
            DamagePopup.Spawn(transform.position + Vector3.up * 0.6f, amount);
            if (health <= 0f)
                Break();
        }

        void Break()
        {
            if (broken)
                return;
            broken = true;
            health = 0f;
            var col = GetComponent<Collider>();
            if (col != null)
                col.enabled = false;
            if (rend != null)
                rend.enabled = false;
            FeelVfx.Burst(transform.position + Vector3.up * 0.4f, tint, 22, 3.4f, 0.14f);
            if (opens != null)
                opens.gameObject.SetActive(true);
            if (kind == PropKind.Explosive)
                WorldHit.Blast(transform.position, 5f, 30f);
            else if (dropChance > 0f && Random.value <= dropChance)
                LootDrop.Spawn(transform.position + Vector3.up * 0.35f, LootFor(kind));
            Destroy(gameObject, 0.05f);
        }

        static LootKind LootFor(PropKind prop)
        {
            if (prop == PropKind.Brass)
                return LootKind.Water;
            if (prop == PropKind.Cyber)
                return LootKind.Electricity;
            return LootKind.Ammo;
        }
    }

    public enum LootKind
    {
        Ammo,
        Water,
        Electricity
    }

    public class LootDrop : MonoBehaviour
    {
        public LootKind kind;

        public static LootDrop Spawn(Vector3 position, LootKind kind)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "LootDrop";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.35f;
            var col = go.GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
            Color color = kind == LootKind.Water
                ? new Color(0.3f, 0.65f, 1f)
                : kind == LootKind.Electricity
                    ? new Color(0.4f, 0.95f, 1f)
                    : new Color(0.95f, 0.82f, 0.35f);
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = PrototypeAssets.Unlit(color);
            var drop = go.AddComponent<LootDrop>();
            drop.kind = kind;
            return drop;
        }

        void OnTriggerEnter(Collider other)
        {
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor == null)
                return;
            var resources = motor.GetComponent<PlayerResources>();
            if (kind == LootKind.Water)
                resources?.AddWater(20f);
            else if (kind == LootKind.Electricity)
                resources?.AddElectricity(20f);
            else
                motor.GetComponent<WeaponManager>()?.AddReserve(12);
            FeelVfx.Sparks(transform.position);
            Destroy(gameObject);
        }
    }
}
