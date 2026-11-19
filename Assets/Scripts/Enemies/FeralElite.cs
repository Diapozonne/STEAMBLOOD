using UnityEngine;

namespace Steamblood
{
    public class FeralElite : FeralEnemy
    {
        Transform ring;
        float wind;
        bool winding;
        float nextBoom;

        protected override void Awake()
        {
            base.Awake();
            maxHealth = 60f;
            currentHealth = maxHealth;
            moveSpeed = 3f;
            attackCooldown = 1f;
            damage = 10f;
            nextBoom = Random.Range(5f, 8f);
            if (hpFill != null)
                hpFill.color = new Color(0.55f, 0.85f, 1f);
        }

        protected override void OnRestored()
        {
            base.OnRestored();
            winding = false;
            wind = 0f;
            nextBoom = Random.Range(5f, 8f);
            if (ring != null)
                ring.gameObject.SetActive(false);
        }

        protected override bool CanAttack() => !winding;

        protected override void OnAttack()
        {
            winding = true;
            wind = 0.5f;
            if (ring != null)
            {
                ring.gameObject.SetActive(true);
                ring.localScale = new Vector3(1.2f, 0.02f, 1.2f);
            }
        }

        protected override void TickSpecial(float dist, Vector3 to, PlayerMotor player, float dt)
        {
            base.TickSpecial(dist, to, player, dt);
            nextBoom -= dt;
            if (nextBoom <= 0f)
            {
                nextBoom = Random.Range(5f, 8f);
                Unstable();
            }
            if (!winding)
                return;
            wind -= dt;
            if (ring != null)
            {
                float width = Mathf.Lerp(1.2f, 6f, 1f - Mathf.Clamp01(wind / 0.5f));
                ring.localScale = new Vector3(width, 0.02f, width);
            }
            if (wind > 0f)
                return;
            winding = false;
            if (ring != null)
                ring.gameObject.SetActive(false);
            BlastAround(3f, 10f);
            Burst(new Color(0.55f, 0.9f, 1f), 16);
        }

        void Unstable()
        {
            BlastAround(4f, 15f);
            Burst(new Color(1f, 0.85f, 0.4f), 24);
            if (!IsAlive)
                return;
            TakeDamage(20f);
        }

        protected override void OnDied()
        {
            var resources = FindAnyObjectByType<PlayerResources>();
            if (resources != null)
                resources.AddElectricity(10f);
        }

        protected override string CastModel => "FeralElite";

        protected override void BuildVisuals()
        {
            base.BuildVisuals();
            var sparksGo = new GameObject("EliteSparks");
            sparksGo.transform.SetParent(transform, false);
            sparksGo.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            var sparks = sparksGo.AddComponent<ParticleSystem>();
            var main = sparks.main;
            main.loop = true;
            main.startLifetime = 0.25f;
            main.startSpeed = 1.3f;
            main.startSize = 0.06f;
            main.startColor = new Color(0.7f, 0.95f, 1f);
            var emission = sparks.emission;
            emission.rateOverTime = 22f;
            sparks.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "ShockRing";
            disc.transform.SetParent(transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            disc.transform.localScale = new Vector3(1.2f, 0.02f, 1.2f);
            Strip(disc.GetComponent<Collider>());
            Paint(disc, new Color(0.45f, 0.9f, 1f), true);
            ring = disc.transform;
            disc.SetActive(false);
        }
    }
}
