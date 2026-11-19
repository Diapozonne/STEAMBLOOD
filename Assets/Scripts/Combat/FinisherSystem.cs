using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(30)]
    public class FinisherSystem : MonoBehaviour
    {
        public MovementSettings settings;
        public PlayerInputHandler input;
        public PlayerResources resources;
        public PlayerMotor motor;
        public PlayerCamera view;

        CharacterController controller;
        HUDController hud;
        IEnemy current;
        LineRenderer stream;
        ParticleSystem sparks;
        float timer;
        bool resolved;

        public bool IsPerforming { get; private set; }

        void Awake()
        {
            input ??= GetComponent<PlayerInputHandler>();
            resources ??= GetComponent<PlayerResources>();
            motor ??= GetComponent<PlayerMotor>();
            view ??= GetComponentInChildren<PlayerCamera>();
            controller = GetComponent<CharacterController>();
        }

        void Update()
        {
            if (settings == null || input == null)
                return;

            if (IsPerforming)
            {
                Tick();
                return;
            }

            if (input.FinisherPressed && !FlashbackManager.Cutscene)
                TryStart();
        }

        void TryStart()
        {
            var target = FindTarget();
            if (target == null)
                return;

            current = target;
            current.BeginFinisher();
            IsPerforming = true;
            resolved = false;
            timer = 0f;
            resources?.SetInvulnerable(true);
            motor?.SetLocked(true);
            if (view != null)
            {
                view.FinisherLock = true;
                view.FinisherTarget = current.AimPoint;
            }
            hud = FindAnyObjectByType<HUDController>();
            EnsureStream();
            AudioManager.Cue(a => a.Finisher);
        }

        void Tick()
        {
            if (current == null)
            {
                End();
                return;
            }

            timer += Time.deltaTime;
            float duration = Mathf.Max(0.5f, settings.finisherDuration);
            float t = timer / duration;

            Vector3 to = current.AimPoint.position - transform.position;
            to.y = 0f;
            if (t < 0.4f && controller != null && to.magnitude > 1.35f)
                controller.Move(to.normalized * 3.2f * Time.deltaTime);

            Color faction = current.Side == Faction.Steam
                ? new Color(1f, 0.5f, 0.18f, 1f)
                : new Color(0.15f, 0.85f, 1f, 1f);
            float alpha = t < 0.72f ? Mathf.Lerp(0.05f, 0.42f, t / 0.72f) : Mathf.Lerp(0.42f, 0f, (t - 0.72f) / 0.28f);
            hud?.SetTint(faction, alpha);
            UpdateStream(faction);

            if (!resolved && t >= 0.7f)
            {
                resolved = true;
                view?.PulseFov(settings.dashFov, settings.dashFovDuration);
                if (sparks != null)
                    sparks.Emit(28);
                current.OnFinisher(resources, settings);
                AudioManager.Cue(a => a.FinisherEnd);
                FeelVfx.Blood(current.AimPoint.position);
            }

            if (t >= 1f)
                End();
        }

        void End()
        {
            IsPerforming = false;
            resources?.SetInvulnerable(false);
            motor?.SetLocked(false);
            if (view != null)
            {
                view.FinisherLock = false;
                view.FinisherTarget = null;
            }
            hud?.SetTint(Color.black, 0f);
            if (stream != null)
                stream.enabled = false;
            if (sparks != null)
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            current = null;
        }

        IEnemy FindTarget()
        {
            float best = settings.finisherRange;
            IEnemy pick = null;
            void Consider(IEnemy enemy)
            {
                if (enemy == null || !enemy.CanFinish || enemy.AimPoint == null)
                    return;
                Vector3 a = transform.position;
                Vector3 b = enemy.AimPoint.position;
                a.y = 0f;
                b.y = 0f;
                float distance = Vector3.Distance(a, b);
                if (distance < best)
                {
                    best = distance;
                    pick = enemy;
                }
            }

            foreach (var enemy in FindObjectsByType<EnemyBase>())
                Consider(enemy);
            foreach (var enemy in FindObjectsByType<EnemyDummy>())
                Consider(enemy);
            return pick;
        }

        void EnsureStream()
        {
            if (stream == null)
            {
                var go = new GameObject("FinisherStream");
                go.transform.SetParent(transform, false);
                stream = go.AddComponent<LineRenderer>();
                stream.positionCount = 2;
                stream.startWidth = 0.06f;
                stream.endWidth = 0.02f;
                stream.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                stream.receiveShadows = false;
                stream.material = PrototypeAssets.Particles(Color.white);
                stream.numCapVertices = 4;
            }
            stream.enabled = true;

            if (sparks == null)
            {
                var go = new GameObject("FinisherSparks");
                go.transform.SetParent(transform, false);
                sparks = go.AddComponent<ParticleSystem>();
                var main = sparks.main;
                main.playOnAwake = false;
                main.loop = true;
                main.startLifetime = 0.35f;
                main.startSpeed = 1.5f;
                main.startSize = 0.06f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 80;
                var emission = sparks.emission;
                emission.rateOverTime = 40f;
                var renderer = sparks.GetComponent<ParticleSystemRenderer>();
                renderer.material = PrototypeAssets.Particles(Color.white);
            }
            sparks.Play();
        }

        void UpdateStream(Color color)
        {
            if (current == null)
                return;
            Vector3 from = current.AimPoint.position + Vector3.up * 1.15f;
            Vector3 hand = view != null
                ? view.transform.position + view.transform.right * 0.22f - view.transform.up * 0.12f + view.transform.forward * 0.35f
                : transform.position + Vector3.up * 1.4f + transform.right * 0.3f;
            if (stream != null)
            {
                stream.startColor = color;
                stream.endColor = new Color(color.r, color.g, color.b, 0.15f);
                stream.SetPosition(0, from);
                stream.SetPosition(1, hand);
            }
            if (sparks != null)
            {
                sparks.transform.position = Vector3.Lerp(from, hand, Mathf.PingPong(Time.time * 1.4f, 1f));
                var main = sparks.main;
                main.startColor = color;
            }
        }
    }
}
