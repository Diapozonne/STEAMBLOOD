using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    public class FlashbackManager : MonoBehaviour
    {
        public static FlashbackManager Instance { get; private set; }
        public static bool InMemory => Instance != null && Instance.Playing;
        public static bool Cutscene => Instance != null && (Instance.Playing || Instance.Rewinding);

        public bool Playing { get; private set; }
        public bool Rewinding { get; private set; }
        public int CurrentId { get; private set; }
        public float Grade => grade;

        public const float RewindScale = 9f;
        public const float RewindSeconds = 0.9f;

        PlayerMotor motor;
        PlayerCamera view;
        PlayerAutoPilot pilot;
        HUDController hud;
        MemoryGrade memoryGrade;
        readonly List<GameObject> hidden = new List<GameObject>();

        Light sun;
        Light forest;
        bool captured;
        bool fogWasOn;
        Color fogColor0;
        float fogDensity0;
        FogMode fogMode0;
        Color ambient0;
        Color lightColor0;
        float lightIntensity0;
        float shadow0;
        LightShadows shadowType0;
        bool tempOn0;
        float temp0;
        Color forestColor0;
        float forestIntensity0;

        float grade;
        float gradeTarget;
        float gradeSpeed;
        float rewindLeft;

        static readonly Color WarmFog = new Color(0.86f, 0.55f, 0.28f);
        static readonly Color WarmAmbient = new Color(0.48f, 0.32f, 0.18f);
        static readonly Color WarmSun = new Color(1f, 0.72f, 0.46f);
        const float WarmFogDensity = 0.055f;
        const float WarmKelvin = 3200f;
        const float SoftShadow = 0.35f;

        void Awake()
        {
            Instance = this;
            motor = GetComponent<PlayerMotor>();
            view = GetComponentInChildren<PlayerCamera>();
            pilot = GetComponent<PlayerAutoPilot>();
            if (pilot == null)
                pilot = gameObject.AddComponent<PlayerAutoPilot>();
        }

        void OnDestroy()
        {
            if (Rewinding)
                Time.timeScale = 1f;
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float realDt)
        {
            if (gradeSpeed > 0f)
            {
                grade = Mathf.MoveTowards(grade, gradeTarget, gradeSpeed * realDt);
                ApplyGrade();
                if (Mathf.Abs(grade - gradeTarget) <= 0.001f)
                    gradeSpeed = 0f;
            }

            if (!Rewinding)
                return;

            rewindLeft -= realDt;
            if (view != null)
            {
                float pulse = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 11f));
                view.RewindFov = Mathf.Lerp(4f, 12f, pulse);
                view.Shake(0.2f, 0.05f);
            }
            memoryGrade?.SetRewind(1f);
            hud?.SetRewind(true);
            if (rewindLeft > 0f)
                return;
            FinishRewind();
        }

        public void PlayFlashback(int id)
        {
            if (Playing || Rewinding)
                return;
            CurrentId = id;
            FlashbackLayout.Ensure();
            FlashbackLayout.Repaint();
            motor ??= GetComponent<PlayerMotor>();
            view ??= GetComponentInChildren<PlayerCamera>(true);
            pilot ??= GetComponent<PlayerAutoPilot>();
            hud ??= FindAnyObjectByType<HUDController>();
            if (view == null || motor == null)
                return;

            Playing = true;
            if (view.InMemory)
                view.ExitMemory();
            if (pilot != null)
                pilot.invulnerable = false;
            motor.resources?.SetInvulnerable(false);
            motor.MemoryWalk = true;
            motor.Autopilot = false;
            motor.PilotMove = Vector2.zero;
            motor.enabled = true;
            WeaponBase.AimSource = null;
            HideEnemies();
            FlashbackLayout.SetFamily(true);
            CaptureAtmosphere();
            var cam = view.GetComponent<Camera>();
            if (memoryGrade == null)
                memoryGrade = view.GetComponent<MemoryGrade>();
            if (memoryGrade == null)
                memoryGrade = view.gameObject.AddComponent<MemoryGrade>();
            memoryGrade.Ensure(cam);
            memoryGrade.SetRewind(0f);
            gradeTarget = 1f;
            gradeSpeed = 1f;
            SetWeaponShown(false);
            hud?.SetMemory(true);
            hud?.SetRewind(false);
            AudioManager.Instance?.StopMusic();
            AudioManager.Cue(a => a.Piano);
        }

        public void Abort()
        {
            if (!Playing && !Rewinding)
                return;
            Playing = false;
            Rewinding = false;
            Time.timeScale = 1f;
            rewindLeft = 0f;
            grade = 0f;
            gradeTarget = 0f;
            gradeSpeed = 0f;
            ApplyGrade();
            ShowEnemies();
            FlashbackLayout.SetFamily(false);
            WeaponBase.AimSource = null;
            if (pilot != null)
                pilot.invulnerable = false;
            if (motor != null)
            {
                motor.resources?.SetInvulnerable(false);
                motor.Autopilot = false;
                motor.MemoryWalk = false;
                motor.PilotMove = Vector2.zero;
                motor.enabled = true;
            }
            if (view != null)
                view.RewindFov = 0f;
            memoryGrade?.SetRewind(0f);
            hud?.SetMemory(false);
            hud?.SetRewind(false);
            AudioManager.Instance?.ResumeIfCombat();
            SetWeaponShown(true);
        }

        public void EndFlashback()
        {
            if (!Playing || Rewinding)
                return;
            Playing = false;
            Rewinding = true;
            rewindLeft = RewindSeconds;
            Time.timeScale = RewindScale;
            ShowEnemies();
            FlashbackLayout.SetFamily(false);
            if (motor != null)
            {
                motor.MemoryWalk = false;
                motor.Autopilot = true;
                motor.PilotMove = Vector2.zero;
                motor.enabled = true;
                motor.resources?.SetInvulnerable(true);
            }
            if (pilot != null)
                pilot.invulnerable = true;
            gradeTarget = 0f;
            gradeSpeed = 1f / RewindSeconds;
            memoryGrade?.SetRewind(1f);
            hud?.SetRewind(true);
        }

        void FinishRewind()
        {
            Rewinding = false;
            Time.timeScale = 1f;
            AudioManager.Cue(a => a.Cut);
            AudioManager.Instance?.ResumeIfCombat();
            rewindLeft = 0f;
            grade = 0f;
            gradeTarget = 0f;
            gradeSpeed = 0f;
            ApplyGrade();
            WeaponBase.AimSource = null;
            if (pilot != null)
                pilot.invulnerable = false;
            if (motor != null)
            {
                motor.resources?.SetInvulnerable(false);
                motor.Autopilot = false;
                motor.MemoryWalk = false;
                motor.PilotMove = Vector2.zero;
                motor.enabled = true;
            }
            if (view != null)
            {
                view.RewindFov = 0f;
                view.Shake(0.3f, 0.15f);
            }
            memoryGrade?.SetRewind(0f);
            hud?.SetMemory(false);
            hud?.SetRewind(false);
            SetWeaponShown(true);
            var rage = GetComponent<RageSystem>();
            if (rage == null)
                rage = gameObject.AddComponent<RageSystem>();
            rage.Begin();
        }

        void HideEnemies()
        {
            hidden.Clear();
            Stash(FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude));
            Stash(FindObjectsByType<EnemyDummy>(FindObjectsInactive.Exclude));
            Stash(FindObjectsByType<SparkBolt>(FindObjectsInactive.Exclude));
        }

        void Stash(Object[] found)
        {
            for (int i = 0; i < found.Length; i++)
            {
                var behaviour = found[i] as Component;
                if (behaviour == null || !behaviour.gameObject.activeInHierarchy)
                    continue;
                if (hidden.Contains(behaviour.gameObject))
                    continue;
                hidden.Add(behaviour.gameObject);
                behaviour.gameObject.SetActive(false);
            }
        }

        void ShowEnemies()
        {
            for (int i = 0; i < hidden.Count; i++)
            {
                if (hidden[i] != null)
                    hidden[i].SetActive(true);
            }
            hidden.Clear();
        }

        void SetWeaponShown(bool shown)
        {
            var weapon = view != null ? view.GetComponent<WeaponView>() : null;
            if (weapon == null)
                return;
            if (!shown)
            {
                weapon.SetShown(false);
                return;
            }
            var guns = GetComponent<WeaponManager>();
            if (guns != null)
                weapon.Show(guns.Index);
            else
                weapon.SetShown(true);
        }

        void CaptureAtmosphere()
        {
            if (captured)
                return;
            captured = true;
            fogWasOn = RenderSettings.fog;
            fogColor0 = RenderSettings.fogColor;
            fogDensity0 = RenderSettings.fogDensity;
            fogMode0 = RenderSettings.fogMode;
            ambient0 = RenderSettings.ambientLight;
            sun = null;
            foreach (var light in FindObjectsByType<Light>())
            {
                if (light != null && light.type == LightType.Directional)
                {
                    sun = light;
                    break;
                }
            }
            if (sun != null)
            {
                lightColor0 = sun.color;
                lightIntensity0 = sun.intensity;
                shadow0 = sun.shadowStrength;
                shadowType0 = sun.shadows;
                tempOn0 = sun.useColorTemperature;
                temp0 = sun.colorTemperature;
            }
            var forestGo = GameObject.Find("ForestLight");
            forest = forestGo != null ? forestGo.GetComponent<Light>() : null;
            if (forest != null)
            {
                forestColor0 = forest.color;
                forestIntensity0 = forest.intensity;
            }
        }

        void ApplyGrade()
        {
            memoryGrade?.SetWeight(grade);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(fogColor0, WarmFog, grade);
            RenderSettings.fogDensity = Mathf.Lerp(fogDensity0, WarmFogDensity, grade);
            RenderSettings.ambientLight = Color.Lerp(ambient0, WarmAmbient, grade);
            if (sun != null)
            {
                sun.color = Color.Lerp(lightColor0, WarmSun, grade);
                sun.useColorTemperature = true;
                float neutral = tempOn0 ? temp0 : 6570f;
                sun.colorTemperature = Mathf.Lerp(neutral, WarmKelvin, grade);
                sun.shadowStrength = Mathf.Lerp(shadow0, SoftShadow, grade);
                sun.shadows = LightShadows.Soft;
            }
            if (forest != null)
            {
                forest.color = Color.Lerp(forestColor0, new Color(1f, 0.86f, 0.55f), grade);
                forest.intensity = Mathf.Lerp(forestIntensity0, 2.4f, grade);
            }
            if (grade <= 0.001f && gradeTarget <= 0f && !Rewinding && captured)
                ReleaseAtmosphere();
        }

        void ReleaseAtmosphere()
        {
            captured = false;
            RenderSettings.fog = fogWasOn;
            RenderSettings.fogMode = fogMode0;
            RenderSettings.fogColor = fogColor0;
            RenderSettings.fogDensity = fogDensity0;
            RenderSettings.ambientLight = ambient0;
            if (sun != null)
            {
                sun.color = lightColor0;
                sun.intensity = lightIntensity0;
                sun.shadowStrength = shadow0;
                sun.shadows = shadowType0;
                sun.useColorTemperature = tempOn0;
                sun.colorTemperature = temp0;
            }
            if (forest != null)
            {
                forest.color = forestColor0;
                forest.intensity = forestIntensity0;
            }
        }
    }
}
