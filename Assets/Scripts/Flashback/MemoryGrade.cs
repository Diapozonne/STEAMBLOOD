using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Steamblood
{
    public class MemoryGrade : MonoBehaviour
    {
        public float Weight { get; private set; }
        public float Rewind { get; private set; }

        Volume volume;
        Volume blurVolume;
        ColorAdjustments color;
        Vignette vignette;
        Bloom bloom;
        MotionBlur motion;
        ChromaticAberration chromatic;

        public float Saturation => color != null ? color.saturation.value : 0f;
        public float Contrast => color != null ? color.contrast.value : 0f;
        public float PostExposure => color != null ? color.postExposure.value : 0f;
        public Color Filter => color != null ? color.colorFilter.value : Color.white;
        public float VignetteIntensity => vignette != null ? vignette.intensity.value : 0f;
        public float BloomIntensity => bloom != null ? bloom.intensity.value : 0f;
        public float MotionBlurIntensity => motion != null ? motion.intensity.value : 0f;
        public float ChromaticIntensity => chromatic != null ? chromatic.intensity.value : 0f;

        public void Ensure(Camera cam)
        {
            if (cam == null || volume != null)
                return;
            volume = cam.gameObject.GetComponent<Volume>();
            if (volume == null)
                volume = cam.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 80;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;

            color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(20f);
            color.contrast.Override(-10f);
            color.colorFilter.Override(new Color(1f, 245f / 255f, 220f / 255f));
            color.postExposure.Override(0.3f);

            vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.05f, 0.03f, 0.02f));
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.55f);

            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.4f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(1f, 0.94f, 0.78f));

            var blurGo = new GameObject("RewindBlur");
            blurGo.transform.SetParent(cam.transform, false);
            blurVolume = blurGo.AddComponent<Volume>();
            blurVolume.isGlobal = true;
            blurVolume.priority = 90;
            var blurProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            blurVolume.profile = blurProfile;
            motion = blurProfile.Add<MotionBlur>(true);
            motion.quality.Override(MotionBlurQuality.Low);
            motion.intensity.Override(0f);
            chromatic = blurProfile.Add<ChromaticAberration>(true);
            chromatic.intensity.Override(0f);
            blurVolume.weight = 0f;

            SetWeight(0f);
        }

        public void SetWeight(float weight)
        {
            Weight = Mathf.Clamp01(weight);
            if (volume != null)
                volume.weight = Weight;
        }

        public void SetRewind(float amount)
        {
            Rewind = Mathf.Clamp01(amount);
            if (motion != null)
                motion.intensity.Override(Mathf.Lerp(0f, 1f, Rewind));
            if (chromatic != null)
                chromatic.intensity.Override(Mathf.Lerp(0f, 0.72f, Rewind));
            if (blurVolume != null)
                blurVolume.weight = Rewind > 0.01f ? 1f : 0f;
        }
    }
}
