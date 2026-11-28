using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DermagaLestari.World
{
    /// <summary>
    /// Full-screen feedback through a high-priority global Volume with its own runtime profile (scene profiles untouched).
    /// Hooks:
    ///   <c>ScreenFx.SetAlert01(float)</c>  — patrol radar tension: pulsing red/blue vignette (0 = off, 1 = caught).
    ///   <c>ScreenFx.Flash(Color, seconds, strength)</c> — lightning / bomb flash (exposure + tint spike that fades).
    /// </summary>
    public class ScreenFx : MonoBehaviour
    {
        public static ScreenFx Active { get; private set; }

        public float alertPulseHz = 1.4f;
        public Color alertRed = new Color(0.9f, 0.08f, 0.08f);
        public Color alertBlue = new Color(0.1f, 0.25f, 1f);
        [Range(0f, 1f)] public float maxAlertIntensity = 0.62f;

        Volume _volume;
        VolumeProfile _profile;
        Vignette _vig;
        ColorAdjustments _ca;
        float _alert, _alertShown;
        float _flashT, _flashDur = 0.3f, _flashStrength;
        Color _flashColor = Color.white;

        public float Alert => _alert;

        void Awake()
        {
            Active = this;
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "DL_ScreenFx (runtime)";
            _vig = _profile.Add<Vignette>(false);
            _vig.intensity.overrideState = true; _vig.color.overrideState = true; _vig.smoothness.overrideState = true;
            _vig.smoothness.value = 0.55f; _vig.intensity.value = 0f;
            _ca = _profile.Add<ColorAdjustments>(false);
            _ca.postExposure.overrideState = true; _ca.colorFilter.overrideState = true;
            _ca.postExposure.value = 0f; _ca.colorFilter.value = Color.white;
            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 50f;
            _volume.weight = 0f;
            _volume.sharedProfile = _profile;
        }

        void OnDestroy()
        {
            if (Active == this) Active = null;
            if (_profile != null) Destroy(_profile);
        }

        public static void SetAlert01(float alert)
        {
            if (Active != null) Active._alert = Mathf.Clamp01(alert);
        }

        public static void Flash(Color color, float seconds = 0.3f, float strength = 1f)
        {
            var s = Active;
            if (s == null) return;
            float current = s._flashT > 0f ? s._flashStrength * (s._flashT / s._flashDur) : 0f;
            s._flashColor = color; s._flashDur = Mathf.Max(0.05f, seconds); s._flashT = s._flashDur;
            s._flashStrength = Mathf.Max(current, strength);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _alertShown = Mathf.MoveTowards(_alertShown, _alert, dt * 2f);
            float flash = 0f;
            if (_flashT > 0f) { _flashT -= dt; flash = Mathf.Clamp01(_flashT / _flashDur) * _flashStrength; }

            if (_volume == null || _vig == null) return;   // after a play-mode script reload
            bool any = _alertShown > 0.001f || flash > 0.001f;
            _volume.weight = any ? 1f : 0f;
            if (!any) return;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * alertPulseHz * Mathf.PI * 2f);
            float swap = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((pulse - 0.5f) * 4f + 0.5f)); // police-light alternation, little purple
            _vig.color.value = Color.Lerp(alertRed, alertBlue, swap);
            _vig.intensity.value = _alertShown * maxAlertIntensity * Mathf.Lerp(0.7f, 1f, pulse);
            _vig.active = _alertShown > 0.001f;

            _ca.postExposure.value = flash * 2.2f;
            _ca.colorFilter.value = Color.Lerp(Color.white, _flashColor, flash * 0.6f);
            _ca.active = flash > 0.001f;
        }
    }
}
