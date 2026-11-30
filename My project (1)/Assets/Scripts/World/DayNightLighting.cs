using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DermagaLestari.World
{
    public enum Weather { Calm, Windy, Storm }
    public enum TimePreset { Pagi, Siang, Sore, Malam }

    /// <summary>
    /// Sun / moon, ambient trilight, fog, procedural sky and lamp emission for an hour of day + weather.
    /// Hooks: <c>SetTime(hour)</c>, <c>SetPreset(TimePreset)</c>, <c>SetWeather(Weather)</c> (Storm = "badai").
    /// Also scales WaterSurface waves by weather. Runtime-only material clones, shared assets untouched.
    /// </summary>
    [ExecuteAlways]
    public class DayNightLighting : MonoBehaviour
    {
        public static DayNightLighting Active { get; private set; }

        public Light sun;
        [Tooltip("Procedural skybox material (cloned at runtime).")]
        public Material skyMaterial;
        [Range(0f, 24f)] public float hour = 8f;
        public Weather weather = Weather.Calm;
        [Tooltip("Compass yaw of the sun's path (degrees).")]
        public float sunYaw = -30f;
        [Tooltip("Game hours per real second; 0 = time only changes via SetTime.")]
        public float hoursPerSecond = 0f;
        [Tooltip("Point/spot lights switched on at night (no shadows).")]
        public Light[] lampLights = new Light[0];
        [Tooltip("Intensity of lamp lights at full night.")]
        public float lampIntensity = 7f;
        [Tooltip("Scene-specific multiplier on fog density.")]
        public float fogMultiplier = 1f;

        struct Key
        {
            public float h; public Color sun; public float sunI; public Color sky, eq, ground, fog; public float fogD; public Color skyTint; public float exposure;
            public Key(float h, Color sun, float sunI, Color sky, Color eq, Color ground, Color fog, float fogD, Color skyTint, float exposure)
            { this.h = h; this.sun = sun; this.sunI = sunI; this.sky = sky; this.eq = eq; this.ground = ground; this.fog = fog; this.fogD = fogD; this.skyTint = skyTint; this.exposure = exposure; }
        }

        static readonly Key[] Keys =
        {
            new Key(0f,   new Color(0.55f,0.65f,0.95f), 0.22f, new Color(0.07f,0.09f,0.18f), new Color(0.05f,0.07f,0.13f), new Color(0.03f,0.03f,0.05f), new Color(0.04f,0.06f,0.11f), 0.006f,  new Color(0.25f,0.3f,0.55f), 0.12f),
            // morning keys moved earlier (QA 2026-11-29): play starts 06:00 and must already look like bright morning
            new Key(4.6f, new Color(0.55f,0.65f,0.95f), 0.2f,  new Color(0.1f,0.12f,0.22f),  new Color(0.08f,0.09f,0.15f), new Color(0.04f,0.04f,0.06f), new Color(0.08f,0.1f,0.16f),  0.005f,  new Color(0.3f,0.35f,0.6f),  0.2f),
            new Key(5.4f, new Color(1f,0.55f,0.35f),    0.75f, new Color(0.45f,0.5f,0.65f),  new Color(0.75f,0.55f,0.45f), new Color(0.25f,0.2f,0.18f),  new Color(0.9f,0.68f,0.55f),  0.0035f, new Color(0.6f,0.45f,0.45f), 0.9f),
            new Key(6.5f, new Color(1f,0.86f,0.68f),    1.5f,  new Color(0.55f,0.7f,0.92f),  new Color(0.65f,0.68f,0.66f), new Color(0.36f,0.31f,0.26f), new Color(0.74f,0.85f,0.93f), 0.0024f, new Color(0.5f,0.55f,0.6f), 1.25f),
            new Key(12f,  new Color(1f,0.97f,0.9f),     1.7f,  new Color(0.6f,0.78f,1f),     new Color(0.66f,0.76f,0.82f), new Color(0.42f,0.37f,0.3f),  new Color(0.72f,0.86f,0.96f), 0.0016f, new Color(0.45f,0.55f,0.65f), 1.35f),
            new Key(16f,  new Color(1f,0.9f,0.75f),     1.45f, new Color(0.58f,0.72f,0.95f), new Color(0.7f,0.72f,0.72f),  new Color(0.4f,0.34f,0.28f),  new Color(0.78f,0.84f,0.9f),  0.002f,  new Color(0.5f,0.52f,0.6f), 1.3f),
            new Key(17.8f,new Color(1f,0.58f,0.3f),     1.05f, new Color(0.55f,0.5f,0.62f),  new Color(0.8f,0.55f,0.4f),   new Color(0.3f,0.22f,0.18f),  new Color(0.96f,0.66f,0.45f), 0.003f,  new Color(0.7f,0.4f,0.35f), 1.0f),
            new Key(19f,  new Color(0.7f,0.45f,0.5f),   0.35f, new Color(0.2f,0.18f,0.3f),   new Color(0.25f,0.17f,0.2f),  new Color(0.06f,0.05f,0.07f), new Color(0.3f,0.2f,0.25f),   0.004f,  new Color(0.4f,0.3f,0.45f), 0.45f),
            new Key(20.5f,new Color(0.55f,0.65f,0.95f), 0.22f, new Color(0.07f,0.09f,0.18f), new Color(0.05f,0.07f,0.13f), new Color(0.03f,0.03f,0.05f), new Color(0.04f,0.06f,0.11f), 0.006f,  new Color(0.25f,0.3f,0.55f), 0.12f),
            new Key(24f,  new Color(0.55f,0.65f,0.95f), 0.22f, new Color(0.07f,0.09f,0.18f), new Color(0.05f,0.07f,0.13f), new Color(0.03f,0.03f,0.05f), new Color(0.04f,0.06f,0.11f), 0.006f,  new Color(0.25f,0.3f,0.55f), 0.12f),
        };

        static readonly Color StormGrey = new Color(0.42f, 0.47f, 0.52f);
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
        static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        static readonly int AtmosId = Shader.PropertyToID("_AtmosphereThickness");

        Material _skyClone;
        readonly List<Material> _lampClones = new List<Material>();
        readonly List<Color> _lampBase = new List<Color>();
        float _weatherBlend;   // 0 calm .. 1 storm (windy = 0.35)
        bool _lampsCached;

        public float CurrentHour => hour;
        public Weather CurrentWeather => weather;
        /// <summary>0 = full day, 1 = full night.</summary>
        public float Nightness { get; private set; }
        public bool IsNight => Nightness > 0.5f;
        /// <summary>Current blended storm amount: 0 calm, ~0.35 windy, 1 full storm. Drives WeatherFx.</summary>
        public float StormAmount => _weatherBlend;

        void OnEnable()
        {
            Active = this;
            if (Application.isPlaying && skyMaterial != null)
            {
                _skyClone = new Material(skyMaterial) { name = skyMaterial.name + " (runtime)" };
                RenderSettings.skybox = _skyClone;
            }
            _weatherBlend = WeatherTarget(weather);
            Apply();
        }

        void Start()
        {
            if (Application.isPlaying) SetWeather(weather);
        }

        void OnDisable()
        {
            if (Active == this) Active = null;
            if (_skyClone != null)
            {
                if (RenderSettings.skybox == _skyClone) RenderSettings.skybox = skyMaterial;
                if (Application.isPlaying) Destroy(_skyClone); else DestroyImmediate(_skyClone);
                _skyClone = null;
            }
        }

        void OnValidate() { if (isActiveAndEnabled && !Application.isPlaying) { _weatherBlend = WeatherTarget(weather); Apply(); } }

        // windy days stay sunny enough for the background to read (tester 2026-11-30: background too dull on Day 4)
        static float WeatherTarget(Weather w) => w == Weather.Storm ? 1f : w == Weather.Windy ? 0.18f : 0f;

        // ---------------------------------------------------------------- public API

        public void SetTime(float newHour)
        {
            hour = Mathf.Repeat(newHour, 24f);
            Apply();
        }

        public void SetPreset(TimePreset p)
        {
            switch (p)
            {
                case TimePreset.Pagi: SetTime(7.5f); break;
                case TimePreset.Siang: SetTime(12f); break;
                case TimePreset.Sore: SetTime(17.6f); break;
                default: SetTime(21.5f); break;
            }
        }

        public void SetWeather(Weather w)
        {
            weather = w;
            float amp = w == Weather.Storm ? 2.2f : w == Weather.Windy ? 1.5f : 1f;
            if (WaterSurface.Active != null) WaterSurface.Active.SetAmplitude(amp);
            if (!Application.isPlaying) { _weatherBlend = WeatherTarget(w); Apply(); }
        }

        /// <summary>Re-apply the current hour/weather immediately (editor builder uses this).</summary>
        public void ApplyNow() { _weatherBlend = WeatherTarget(weather); Apply(); }

        // ---------------------------------------------------------------- internals

        void Update()
        {
            if (!Application.isPlaying) return;
            bool dirty = false;
            if (hoursPerSecond > 0f) { hour = Mathf.Repeat(hour + hoursPerSecond * Time.deltaTime, 24f); dirty = true; }
            float wt = WeatherTarget(weather);
            if (!Mathf.Approximately(_weatherBlend, wt)) { _weatherBlend = Mathf.MoveTowards(_weatherBlend, wt, Time.deltaTime * 0.3f); dirty = true; }
            if (dirty) Apply();
        }

        void Apply()
        {
            Key a = Keys[0], b = Keys[1];
            for (int i = 0; i < Keys.Length - 1; i++)
                if (hour >= Keys[i].h && hour <= Keys[i + 1].h) { a = Keys[i]; b = Keys[i + 1]; break; }
            float t = Mathf.InverseLerp(a.h, b.h, hour);
            float s = _weatherBlend;

            float dayF = Mathf.InverseLerp(4.8f, 5.8f, hour) * (1f - Mathf.InverseLerp(18.4f, 19.6f, hour)); // full day by 06:00
            Nightness = 1f - dayF;
            Color sunCol = Color.Lerp(Color.Lerp(a.sun, b.sun, t), StormGrey, s * 0.6f);
            float sunI = Mathf.Lerp(a.sunI, b.sunI, t) * Mathf.Lerp(1f, 0.3f, s);
            Color sky = Color.Lerp(Color.Lerp(a.sky, b.sky, t), StormGrey * 0.95f, s * 0.8f);
            Color eq = Color.Lerp(Color.Lerp(a.eq, b.eq, t), StormGrey * 0.85f, s * 0.8f);
            Color ground = Color.Lerp(a.ground, b.ground, t);
            Color fog = Color.Lerp(Color.Lerp(a.fog, b.fog, t), StormGrey * 1.05f * Mathf.Lerp(1f, 0.25f, Nightness), s);
            float fogD = Mathf.Lerp(a.fogD, b.fogD, t) * Mathf.Lerp(1f, 7f, s) * Mathf.Lerp(fogMultiplier, 1f, s);


            if (sun != null)
            {
                Quaternion rot;
                if (dayF > 0.001f)
                {
                    float f = Mathf.InverseLerp(4.6f, 18.5f, hour); // sun already ~20 deg up at 06:00
                    float elev = Mathf.Lerp(4f, 68f, Mathf.Sin(f * Mathf.PI));
                    float yaw = sunYaw + Mathf.Lerp(-75f, 75f, f);
                    rot = Quaternion.Euler(elev, yaw, 0f);
                }
                else rot = Quaternion.Euler(52f, sunYaw + 150f, 0f); // moon
                sun.transform.rotation = rot;
                sun.color = sunCol;
                sun.intensity = sunI;
                sun.shadowStrength = Mathf.Lerp(0.85f, 0.35f, Mathf.Max(s, Nightness * 0.6f));
                RenderSettings.sun = sun;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = eq;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = fogD;

            var skyMat = _skyClone != null ? _skyClone : null;
            if (skyMat != null)
            {
                skyMat.SetColor(SkyTintId, Color.Lerp(Color.Lerp(a.skyTint, b.skyTint, t), StormGrey, s));
                skyMat.SetFloat(ExposureId, Mathf.Lerp(a.exposure, b.exposure, t) * Mathf.Lerp(1f, 0.8f, s));
                skyMat.SetFloat(AtmosId, Mathf.Lerp(0.85f, 1.05f, s)); // >1.3 turns the procedural sky orange
            }

            ApplyLamps(Nightness + s * 0.4f);
        }

        void ApplyLamps(float on)
        {
            on = Mathf.Clamp01(on);
            foreach (var l in lampLights) if (l != null) { l.enabled = on > 0.3f; l.intensity = lampIntensity * on; }
            if (!Application.isPlaying) return;
            if (!_lampsCached) CacheLamps();
            for (int i = 0; i < _lampClones.Count; i++)
                _lampClones[i].SetColor(EmissionId, _lampBase[i] * Mathf.Lerp(0.04f, 1.6f, on));
        }

        void CacheLamps()
        {
            _lampsCached = true;
            Material clone = null;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name != "M_LampGlow") continue;
                    if (clone == null)
                    {
                        clone = new Material(mats[i]) { name = "M_LampGlow (daynight)" };
                        _lampClones.Add(clone); _lampBase.Add(mats[i].GetColor(EmissionId));
                    }
                    mats[i] = clone; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }
}
