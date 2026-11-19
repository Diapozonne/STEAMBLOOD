using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    public abstract class TrapBase : MonoBehaviour
    {
        public int Strikes { get; protected set; }

        protected void Hurt(Component body, float damage, float stun)
        {
            if (body == null || damage <= 0f)
                return;
            var enemy = body.GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                if (!enemy.IsAlive || enemy is IBoss)
                    return;
                enemy.TakeDamage(damage);
                if (stun > 0f)
                    enemy.StunFor(stun);
                Strikes++;
                return;
            }
            var motor = body.GetComponentInParent<PlayerMotor>();
            if (motor == null)
                return;
            EnemyBase.DamagePlayer(motor.GetComponent<PlayerResources>(), damage);
            if (stun > 0f)
                motor.Snare(stun);
            Strikes++;
        }

        protected void HurtOverlap(Vector3 center, Vector3 halfExtents, float damage, float stun)
        {
            var hits = Physics.OverlapBox(center, halfExtents, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            var seen = new List<Component>();
            for (int i = 0; i < hits.Length; i++)
            {
                var enemy = hits[i].GetComponentInParent<EnemyBase>();
                Component body = enemy != null ? enemy : hits[i].GetComponentInParent<PlayerMotor>();
                if (body == null || seen.Contains(body))
                    continue;
                seen.Add(body);
                Hurt(body, damage, stun);
            }
        }

        protected void Blink(Renderer view, ref Material calm, ref Material hot, Color calmColor, Color hotColor, bool warning)
        {
            if (view == null)
                return;
            if (calm == null)
            {
                calm = PrototypeAssets.Unlit(calmColor);
                hot = PrototypeAssets.Unlit(hotColor);
            }
            bool on = warning && (Mathf.FloorToInt(Time.time * 8f) & 1) == 0;
            var next = on ? hot : calm;
            if (view.sharedMaterial != next)
                view.sharedMaterial = next;
        }
    }

    public class SteamVent : TrapBase
    {
        public float radius = 3f;
        public float damage = 10f;
        public float period = 3.2f;
        public float telegraph = 1f;
        public float jetTime = 0.45f;

        public bool Telegraphing { get; private set; }
        public bool Jetting { get; private set; }

        float clock;
        bool pulsed;
        Renderer view;
        Material calm;
        Material hot;

        void Awake()
        {
            view = GetComponent<Renderer>();
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        void Update()
        {
            clock += Time.deltaTime;
            float local = Mathf.Repeat(clock, Mathf.Max(0.5f, period));
            float fireAt = period - jetTime;
            float warnAt = fireAt - telegraph;
            Telegraphing = local >= warnAt && local < fireAt;
            bool jet = local >= fireAt;
            if (jet && !pulsed)
            {
                pulsed = true;
                Pulse();
            }
            if (!jet)
                pulsed = false;
            Jetting = jet;
            Blink(view, ref calm, ref hot, new Color(0.55f, 0.5f, 0.45f), new Color(1f, 0.25f, 0.15f), Telegraphing || Jetting);
        }

        public void ForceJet()
        {
            Pulse();
        }

        void Pulse()
        {
            Jetting = true;
            FeelVfx.Steam(transform.position + Vector3.up * 0.8f);
            var hits = Physics.OverlapSphere(transform.position, radius, ~0, QueryTriggerInteraction.Collide);
            var seen = new List<Component>();
            for (int i = 0; i < hits.Length; i++)
            {
                var enemy = hits[i].GetComponentInParent<EnemyBase>();
                Component body = enemy != null ? enemy : hits[i].GetComponentInParent<PlayerMotor>();
                if (body == null || seen.Contains(body))
                    continue;
                seen.Add(body);
                Hurt(body, damage, 0f);
            }
        }
    }

    public class ElectricFloor : TrapBase
    {
        public float damage = 15f;
        public float stun = 0.5f;
        public float cooldown = 3f;
        public bool silenced;

        public float Cool => cool;

        float cool;
        Renderer view;
        Material calm;
        Material hot;

        void Awake()
        {
            view = GetComponent<Renderer>();
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        void Update()
        {
            if (cool > 0f)
                cool -= Time.deltaTime;
            bool armed = !silenced && cool <= 0f;
            Blink(view, ref calm, ref hot, new Color(0.15f, 0.35f, 0.55f), new Color(0.45f, 0.9f, 1f), armed);
        }

        public void Silence()
        {
            silenced = true;
            cool = 999f;
        }

        public void Discharge(Component body)
        {
            if (silenced || cool > 0f || body == null)
                return;
            cool = cooldown;
            Hurt(body, damage, stun);
            FeelVfx.Sparks(transform.position + Vector3.up * 0.2f);
            AudioManager.Cue(a => a.Spark, 0.12f, "floor");
        }

        void OnTriggerEnter(Collider other)
        {
            Discharge(other);
        }
    }

    public class Press : TrapBase
    {
        public bool externalMotion;
        public float damage = 40f;

        float cycle = 1.2f;
        bool latched;
        Vector3 home;

        void Start()
        {
            home = transform.position;
        }

        void Update()
        {
            if (externalMotion)
                return;
            cycle += Time.deltaTime * 0.9f;
            float wave = Mathf.Sin(cycle) * 0.5f + 0.5f;
            float height = Mathf.Lerp(home.y, home.y + 4.2f, wave);
            var pos = transform.position;
            bool falling = height < pos.y;
            pos.y = height;
            transform.position = pos;
            if (falling && height < home.y + 0.45f && !latched)
            {
                latched = true;
                Slam();
            }
            if (height > home.y + 2f)
                latched = false;
            var rend = GetComponent<Renderer>();
            if (rend != null && falling && height < home.y + 1.4f)
                rend.sharedMaterial = PrototypeAssets.Unlit(new Color(0.9f, 0.2f, 0.12f));
        }

        public void Slam()
        {
            var box = GetComponent<BoxCollider>();
            Vector3 half = box != null
                ? Vector3.Scale(box.size, transform.lossyScale) * 0.5f
                : new Vector3(1.6f, 0.8f, 1.6f);
            half.y = Mathf.Max(half.y, 1.1f);
            HurtOverlap(transform.position, half, damage, 0.15f);
            FeelVfx.Dust(transform.position);
        }
    }

    public class Shredder : TrapBase
    {
        Renderer view;
        Material calm;
        Material hot;

        void Awake()
        {
            view = GetComponent<Renderer>();
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        void Update()
        {
            Blink(view, ref calm, ref hot, new Color(0.55f, 0.08f, 0.05f), new Color(1f, 0.35f, 0.1f), true);
        }

        public void Swallow(Component body)
        {
            if (body == null)
                return;
            var enemy = body.GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                if (!enemy.IsAlive || enemy is IBoss)
                    return;
                enemy.TakeDamage(enemy.currentHealth + 500f);
                Strikes++;
                return;
            }
            var motor = body.GetComponentInParent<PlayerMotor>();
            if (motor == null)
                return;
            var resources = motor.GetComponent<PlayerResources>();
            if (resources != null)
                EnemyBase.DamagePlayer(resources, resources.Health + 50f);
            Strikes++;
        }

        void OnTriggerEnter(Collider other)
        {
            Swallow(other);
        }
    }
}
