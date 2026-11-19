using UnityEngine;

namespace Steamblood
{
    public class RageSystem : MonoBehaviour
    {
        public static RageSystem Instance { get; private set; }

        public float duration = 10f;
        public float fadeTime = 0.8f;
        public int Starts { get; private set; }

        float timer;
        float blend;
        bool live;
        ParticleSystem left;
        ParticleSystem right;

        public bool Active => timer > 0.05f;
        public bool Visible => timer > 0.05f || blend > 0.05f;
        public float Remaining => Mathf.Max(0f, timer);
        public float Remaining01 => duration <= 0.01f ? 0f : Remaining / duration;
        public float Blend => blend;
        public float SpeedMultiplier => Mathf.Lerp(1f, 1.3f, blend);
        public float DamageScale => Mathf.Lerp(1f, 1.5f, blend);

        void Awake()
        {
            if (!Application.isPlaying)
                return;
            Instance = this;
            left = Puff("RageSteamL", new Vector3(-0.32f, 1.15f, 0.35f));
            right = Puff("RageSteamR", new Vector3(0.32f, 1.15f, 0.35f));
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (timer > 0f)
            {
                timer -= Time.deltaTime;
                blend = 1f;
                if (timer <= 0f && live)
                {
                    live = false;
                    AudioManager.Cue(a => a.Cut);
                }
            }
            else if (blend > 0f)
                blend = Mathf.MoveTowards(blend, 0f, Time.deltaTime / Mathf.Max(0.05f, fadeTime));

            float rate = blend > 0.4f ? 16f : 0f;
            Emit(left, rate);
            Emit(right, rate);
            var view = GetComponentInChildren<PlayerCamera>();
            if (view != null)
                view.RageFov = 10f * blend;
        }

        public void Begin()
        {
            Starts++;
            timer = duration;
            blend = 1f;
            AudioManager.Cue(a => a.Roar);
            live = true;
        }

        static void Emit(ParticleSystem ps, float rate)
        {
            if (ps == null)
                return;
            var emission = ps.emission;
            emission.rateOverTime = rate;
        }

        ParticleSystem Puff(string objectName, Vector3 local)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 0.45f;
            main.startSpeed = 0.7f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.95f, 0.45f, 0.2f, 0.8f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
            return ps;
        }
    }
}
