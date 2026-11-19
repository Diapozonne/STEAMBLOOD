using UnityEngine;
using UnityEngine.Rendering;

namespace Steamblood
{
    public struct GameSettings
    {
        public int quality;
        public int width;
        public int height;
        public bool fullscreen;
        public bool vsync;
        public float brightness;
        public float fov;
        public bool motion;
        public bool bloom;
        public bool vignette;
        public float master;
        public float music;
        public float sfx;
        public float look;
        public bool invertY;
    }

    public static class SettingsManager
    {
        const string Key = "sb.set.";
        public static GameSettings Data;

        public static GameSettings Defaults()
        {
            return new GameSettings
            {
                quality = GuessQuality(),
                width = Screen.currentResolution.width,
                height = Screen.currentResolution.height,
                fullscreen = Screen.fullScreen,
                vsync = false,
                brightness = 1f,
                fov = 75f,
                motion = true,
                bloom = true,
                vignette = true,
                master = 1f,
                music = 1f,
                sfx = 1f,
                look = 1f,
                invertY = false
            };
        }

        public static void Load()
        {
            var fallback = Defaults();
            if (!PlayerPrefs.HasKey(Key + "fov"))
            {
                Data = fallback;
                return;
            }
            Data.quality = PlayerPrefs.GetInt(Key + "quality", fallback.quality);
            Data.width = PlayerPrefs.GetInt(Key + "w", fallback.width);
            Data.height = PlayerPrefs.GetInt(Key + "h", fallback.height);
            Data.fullscreen = PlayerPrefs.GetInt(Key + "full", 1) == 1;
            Data.vsync = PlayerPrefs.GetInt(Key + "vsync", 0) == 1;
            Data.brightness = PlayerPrefs.GetFloat(Key + "bright", 1f);
            Data.fov = PlayerPrefs.GetFloat(Key + "fov", 75f);
            Data.motion = PlayerPrefs.GetInt(Key + "motion", 1) == 1;
            Data.bloom = PlayerPrefs.GetInt(Key + "bloom", 1) == 1;
            Data.vignette = PlayerPrefs.GetInt(Key + "vignette", 1) == 1;
            Data.master = PlayerPrefs.GetFloat(Key + "master", 1f);
            Data.music = PlayerPrefs.GetFloat(Key + "music", 1f);
            Data.sfx = PlayerPrefs.GetFloat(Key + "sfx", 1f);
            Data.look = PlayerPrefs.GetFloat(Key + "look", 1f);
            Data.invertY = PlayerPrefs.GetInt(Key + "invert", 0) == 1;
        }

        public static void Save(GameSettings settings)
        {
            Data = settings;
            PlayerPrefs.SetInt(Key + "quality", settings.quality);
            PlayerPrefs.SetInt(Key + "w", settings.width);
            PlayerPrefs.SetInt(Key + "h", settings.height);
            PlayerPrefs.SetInt(Key + "full", settings.fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(Key + "vsync", settings.vsync ? 1 : 0);
            PlayerPrefs.SetFloat(Key + "bright", settings.brightness);
            PlayerPrefs.SetFloat(Key + "fov", settings.fov);
            PlayerPrefs.SetInt(Key + "motion", settings.motion ? 1 : 0);
            PlayerPrefs.SetInt(Key + "bloom", settings.bloom ? 1 : 0);
            PlayerPrefs.SetInt(Key + "vignette", settings.vignette ? 1 : 0);
            PlayerPrefs.SetFloat(Key + "master", settings.master);
            PlayerPrefs.SetFloat(Key + "music", settings.music);
            PlayerPrefs.SetFloat(Key + "sfx", settings.sfx);
            PlayerPrefs.SetFloat(Key + "look", settings.look);
            PlayerPrefs.SetInt(Key + "invert", settings.invertY ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
        }

        public static void ResetToDefaults()
        {
            Save(Defaults());
        }

        public static void Apply()
        {
            int levels = Mathf.Max(1, QualitySettings.names.Length);
            int index = levels == 1 ? 0 : Mathf.Clamp(Mathf.RoundToInt(Data.quality / 3f * (levels - 1)), 0, levels - 1);
            QualitySettings.SetQualityLevel(index, true);
            QualitySettings.vSyncCount = Data.vsync ? 1 : 0;
            Application.targetFrameRate = Data.vsync ? -1 : 60;
            if (!Application.isEditor && Data.width > 0 && Data.height > 0)
                Screen.SetResolution(Data.width, Data.height, Data.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);

            var cameras = Object.FindObjectsByType<PlayerCamera>(FindObjectsInactive.Include);
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] == null)
                    continue;
                cameras[i].SetBaseFov(Data.fov);
                cameras[i].lookScale = Data.look;
                cameras[i].InvertY = Data.invertY;
            }
            AudioManager.Instance?.SetMix(Data.master, Data.music, Data.sfx);
            WorldLook.Instance?.ApplyGrade(Data.brightness, Data.bloom, Data.vignette, Data.motion);
        }

        public static Resolution[] Resolutions()
        {
            var source = Screen.resolutions;
            int count = 0;
            var unique = new Resolution[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                bool seen = false;
                for (int j = 0; j < count; j++)
                {
                    if (unique[j].width == source[i].width && unique[j].height == source[i].height)
                    {
                        seen = true;
                        break;
                    }
                }
                if (!seen)
                    unique[count++] = source[i];
            }
            if (count == 0)
            {
                unique = new Resolution[1];
                unique[0] = Screen.currentResolution;
                return unique;
            }
            var trimmed = new Resolution[count];
            for (int i = 0; i < count; i++)
                trimmed[i] = unique[i];
            return trimmed;
        }

        static int GuessQuality()
        {
            int levels = Mathf.Max(1, QualitySettings.names.Length);
            if (levels == 1)
                return 1;
            float t = QualitySettings.GetQualityLevel() / (float)(levels - 1);
            return Mathf.Clamp(Mathf.RoundToInt(t * 3f), 0, 3);
        }
    }

    [DefaultExecutionOrder(-20)]
    public class SettingsDriver : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<SettingsDriver>() != null)
                return;
            var go = new GameObject("SettingsDriver");
            go.AddComponent<SettingsDriver>();
        }

        void Start()
        {
            SettingsManager.Load();
            SettingsManager.Apply();
        }
    }
}
