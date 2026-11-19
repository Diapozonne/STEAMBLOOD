using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public AudioClip Pistol { get; private set; }
        public AudioClip Rifle { get; private set; }
        public AudioClip Shotgun { get; private set; }
        public AudioClip Launcher { get; private set; }
        public AudioClip Dash { get; private set; }
        public AudioClip Jump { get; private set; }
        public AudioClip Slide { get; private set; }
        public AudioClip Charge { get; private set; }
        public AudioClip WallRun { get; private set; }
        public AudioClip Punch { get; private set; }
        public AudioClip Blade { get; private set; }
        public AudioClip Rocket { get; private set; }
        public AudioClip Overheat { get; private set; }
        public AudioClip Explosion { get; private set; }
        public AudioClip Finisher { get; private set; }
        public AudioClip FinisherEnd { get; private set; }
        public AudioClip EnemyDie { get; private set; }
        public AudioClip PlayerDie { get; private set; }
        public AudioClip Hurt { get; private set; }
        public AudioClip Heartbeat { get; private set; }
        public AudioClip WaterDrop { get; private set; }
        public AudioClip Spark { get; private set; }
        public AudioClip Buy { get; private set; }
        public AudioClip Upgrade { get; private set; }
        public AudioClip Piano { get; private set; }
        public AudioClip Cut { get; private set; }
        public AudioClip Roar { get; private set; }
        public AudioClip BossHum { get; private set; }
        public AudioClip BossDie { get; private set; }
        public AudioClip Land { get; private set; }
        public AudioClip Reload { get; private set; }
        public AudioClip Attack { get; private set; }
        public AudioClip Ambient { get; private set; }
        public AudioClip Combat { get; private set; }
        public AudioClip Menu { get; private set; }
        public float MusicVolume { get; private set; } = 1f;
        public float SfxVolume { get; private set; } = 1f;

        public string LastSfx { get; private set; }
        public int CombatDepth { get; private set; }
        public bool MusicOn => music != null && music.isPlaying;
        public bool HeartOn => heart != null && heart.isPlaying;

        AudioSource sfx;
        AudioSource music;
        AudioSource ambient;
        AudioSource heart;
        readonly Dictionary<string, float> nextGap = new Dictionary<string, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<AudioManager>() != null)
                return;
            var go = new GameObject("AudioManager");
            go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildClips();
            ambient = Source("Ambient", true);
            music = Source("Music", true);
            sfx = Source("Sfx", false);
            heart = Source("Heart", true);
            ambient.clip = Ambient;
            ambient.volume = 0.22f;
            ambient.Play();
            music.volume = 0.34f;
            heart.clip = Heartbeat;
            heart.volume = 0.45f;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            var resources = FindAnyObjectByType<PlayerResources>();
            bool low = resources != null && resources.Health > 0.5f && resources.MaxHealth > 1f
                && resources.Health / resources.MaxHealth < 0.25f;
            if (low && !heart.isPlaying)
                heart.Play();
            else if (!low && heart.isPlaying)
                heart.Stop();
        }

        public static void Cue(System.Func<AudioManager, AudioClip> pick, float gap = 0f, string key = null)
        {
            var audio = Instance;
            if (audio == null || pick == null)
                return;
            audio.PlaySFX(pick(audio), gap, key);
        }

        public void PlaySFX(AudioClip clip)
        {
            PlaySFX(clip, 0f, null);
        }

        public void PlaySFX(AudioClip clip, float gap, string key)
        {
            if (clip == null || sfx == null)
                return;
            if (!string.IsNullOrEmpty(key) && gap > 0f)
            {
                if (nextGap.TryGetValue(key, out float until) && Time.unscaledTime < until)
                    return;
                nextGap[key] = Time.unscaledTime + gap;
            }
            sfx.PlayOneShot(clip, 0.85f * SfxVolume);
            LastSfx = clip.name;
        }

        public void PlayMusic(AudioClip clip)
        {
            if (music == null || clip == null)
                return;
            if (music.clip == clip && music.isPlaying)
                return;
            music.clip = clip;
            music.volume = 0.34f * MusicVolume;
            music.Play();
        }

        public void SetMix(float master, float musicVolume, float sfxVolume)
        {
            MusicVolume = Mathf.Clamp01(musicVolume);
            SfxVolume = Mathf.Clamp01(sfxVolume);
            AudioListener.volume = Mathf.Clamp01(master);
            if (music != null)
                music.volume = 0.34f * MusicVolume;
            if (ambient != null)
                ambient.volume = 0.22f * MusicVolume;
        }

        public void StopMusic()
        {
            if (music == null)
                return;
            music.Stop();
        }

        public void EnterCombat()
        {
            CombatDepth++;
            if (CombatDepth == 1)
                PlayMusic(Combat);
        }

        public void LeaveCombat()
        {
            CombatDepth = Mathf.Max(0, CombatDepth - 1);
            if (CombatDepth == 0)
                StopMusic();
        }

        public void ResumeIfCombat()
        {
            if (CombatDepth > 0)
                PlayMusic(Combat);
        }

        public void PlayWeapon(string weaponName)
        {
            if (string.IsNullOrEmpty(weaponName))
            {
                PlaySFX(Pistol);
                return;
            }
            if (weaponName.Contains("робовик") || weaponName.Contains("Shot"))
                PlaySFX(Shotgun);
            else if (weaponName.Contains("автомат") || weaponName.Contains("ар"))
                PlaySFX(Rifle);
            else if (weaponName.Contains("акет"))
                PlaySFX(Launcher);
            else
                PlaySFX(Pistol);
        }

        AudioSource Source(string objectName, bool loop)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        void BuildClips()
        {
            Pistol = Metal("Pistol", 240f, 0.08f);
            Rifle = Metal("Rifle", 190f, 0.06f);
            Shotgun = Metal("Shotgun", 90f, 0.14f);
            Launcher = Sweep("Launcher", 220f, 90f, 0.18f, 0.4f);
            Dash = Sweep("Dash", 760f, 140f, 0.16f, 0.35f);
            Jump = Burst("Jump", 260f, 0.1f, 0.15f, 0.5f);
            Slide = Noise("Slide", 0.16f, 0.35f, 800f);
            Charge = Sweep("Charge", 180f, 520f, 0.45f, 0.2f);
            WallRun = Noise("WallRun", 0.12f, 0.4f, 1400f);
            Punch = Metal("Punch", 55f, 0.14f);
            Blade = Sweep("Blade", 900f, 420f, 0.16f, 0.15f);
            Rocket = Sweep("Rocket", 160f, 70f, 0.22f, 0.35f);
            Overheat = Noise("Overheat", 0.35f, 0.45f, 2400f);
            Explosion = Burst("Explosion", 55f, 0.4f, 0.9f, 0.05f);
            Finisher = Burst("Finisher", 90f, 0.2f, 0.6f, 0.2f);
            FinisherEnd = Sweep("FinisherEnd", 300f, 80f, 0.35f, 0.3f);
            EnemyDie = Grind("EnemyDie");
            PlayerDie = Burst("PlayerDie", 50f, 0.45f, 0.85f, 0.02f);
            Hurt = Burst("Hurt", 80f, 0.12f, 0.5f, 0.1f);
            Heartbeat = Heart("Heartbeat");
            WaterDrop = Burst("WaterDrop", 740f, 0.08f, 0.1f, 0.8f);
            Spark = Burst("Spark", 1600f, 0.06f, 0.2f, 0.7f);
            Buy = Burst("Buy", 880f, 0.07f, 0.15f, 0.9f);
            Upgrade = Sweep("Upgrade", 320f, 640f, 0.2f, 0.25f);
            Piano = Burst("Piano", 262f, 0.7f, 0.05f, 0.85f);
            Cut = Burst("Cut", 120f, 0.05f, 0.8f, 0.1f);
            Roar = Sweep("Roar", 140f, 60f, 0.55f, 0.45f);
            BossHum = Sweep("BossHum", 90f, 70f, 0.4f, 0.3f);
            BossDie = Burst("BossDie", 40f, 0.7f, 1f, 0.04f);
            Land = Burst("Land", 60f, 0.1f, 0.45f, 0.08f);
            Reload = Burst("Reload", 500f, 0.08f, 0.2f, 0.4f);
            Attack = Burst("Attack", 110f, 0.08f, 0.4f, 0.15f);
            Ambient = Noise("Ambient", 2.2f, 0.55f, 180f);
            Combat = Pulse("Combat", 1.2f);
            Menu = Sweep("Menu", 98f, 146f, 2.8f, 0.12f);
        }

        static AudioClip Metal(string name, float freq, float seconds)
        {
            return Make(name, seconds, (t, length, rng) =>
            {
                float env = Mathf.Exp(-t / Mathf.Max(0.015f, length * 0.22f));
                float sq = Mathf.Sign(Mathf.Sin(t * freq * Mathf.PI * 2f));
                float n = (float)rng.NextDouble() * 2f - 1f;
                return (sq * 0.32f + n * 0.68f) * env;
            });
        }

        static AudioClip Grind(string name)
        {
            return Make(name, 0.34f, (t, length, rng) =>
            {
                float u = t / Mathf.Max(0.01f, length);
                float freq = Mathf.Lerp(900f, 180f, u);
                float env = Mathf.Sin(u * Mathf.PI);
                float n = (float)rng.NextDouble() * 2f - 1f;
                float sq = Mathf.Sign(Mathf.Sin(t * freq * Mathf.PI * 2f));
                return (n * 0.55f + sq * 0.25f) * env;
            });
        }

        static AudioClip Burst(string name, float freq, float seconds, float noise, float tone)
        {
            return Make(name, seconds, (t, length, rng) =>
            {
                float env = Mathf.Exp(-t / Mathf.Max(0.02f, length * 0.35f));
                float n = ((float)rng.NextDouble() * 2f - 1f) * noise;
                float wave = Mathf.Sin(t * freq * Mathf.PI * 2f) * tone;
                return (n + wave) * env;
            });
        }

        static AudioClip Sweep(string name, float from, float to, float seconds, float noise)
        {
            return Make(name, seconds, (t, length, rng) =>
            {
                float u = length <= 0.01f ? 1f : t / length;
                float freq = Mathf.Lerp(from, to, u);
                float env = Mathf.Sin(u * Mathf.PI);
                float n = ((float)rng.NextDouble() * 2f - 1f) * noise;
                return (Mathf.Sin(t * freq * Mathf.PI * 2f) * (1f - noise) + n) * env;
            });
        }

        static AudioClip Noise(string name, float seconds, float toneMix, float freq)
        {
            return Make(name, seconds, (t, length, rng) =>
            {
                float u = length <= 0.01f ? 1f : t / length;
                float env = Mathf.Sin(u * Mathf.PI);
                float n = (float)rng.NextDouble() * 2f - 1f;
                return (n * (1f - toneMix * 0.5f) + Mathf.Sin(t * freq * Mathf.PI * 2f) * 0.25f) * env * 0.7f;
            });
        }

        static AudioClip Heart(string name)
        {
            return Make(name, 0.86f, (t, length, rng) =>
            {
                float a = Thump(t, 0.02f);
                float b = Thump(t, 0.2f) * 0.7f;
                return (a + b) * 0.9f;
            });
        }

        static float Thump(float t, float at)
        {
            float d = t - at;
            if (d < 0f || d > 0.12f)
                return 0f;
            return Mathf.Sin(d * 90f) * Mathf.Exp(-d * 28f);
        }

        static AudioClip Pulse(string name, float seconds)
        {
            return Make(name, seconds, (t, length, rng) =>
            {
                float beat = Mathf.Repeat(t, 0.28f);
                float env = beat < 0.06f ? 1f - beat / 0.06f : 0.12f;
                float n = ((float)rng.NextDouble() * 2f - 1f) * 0.15f;
                return (Mathf.Sin(t * 55f * Mathf.PI * 2f) * 0.35f + Mathf.Sin(t * 110f * Mathf.PI * 2f) * 0.15f + n) * env;
            });
        }

        static AudioClip Make(string name, float seconds, System.Func<float, float, System.Random, float> sample)
        {
            const int rate = 22050;
            int count = Mathf.Max(1, Mathf.CeilToInt(rate * seconds));
            var data = new float[count];
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < count; i++)
                data[i] = Mathf.Clamp(sample(i / (float)rate, seconds, rng), -1f, 1f) * 0.8f;
            var clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
