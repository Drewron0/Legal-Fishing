using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// Storm effects driven by <see cref="DayNightLighting.StormAmount"/> (so SetWeather(Storm) is all gameplay needs):
    /// rain streaks around the camera, rain loop audio, random lightning (screen flash + sky light spike + delayed thunder).
    /// Hooks: <c>WeatherFx.Active.LightningNow()</c> for scripted moments (Day-6 climax); <c>rainOverride</c> to force rain.
    /// One pooled particle system, no per-frame allocations.
    /// </summary>
    public class WeatherFx : MonoBehaviour
    {
        public static WeatherFx Active { get; private set; }

        [Tooltip("Soft round particle material (DL_Particle.mat) — stretched into streaks.")]
        public Material rainMaterial;
        public int maxRainPerSecond = 2600;
        [Tooltip("-1 = follow the weather; 0..1 forces a rain amount.")]
        [Range(-1f, 1f)] public float rainOverride = -1f;
        [Tooltip("Lightning only above this storm amount.")]
        [Range(0f, 1f)] public float lightningThreshold = 0.6f;
        public Vector2 lightningInterval = new Vector2(6f, 15f);

        ParticleSystem _rain;
        float _nextBolt = 8f, _thunderAt = -1f, _boltT;
        Light _sun; float _sunBase;
        bool _rainLoopOn;

        public float RainAmount { get; private set; }

        void Awake()
        {
            Active = this;
            BuildRain();
        }

        void OnDestroy() { if (Active == this) Active = null; }

        void BuildRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            _rain = go.AddComponent<ParticleSystem>();
            _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _rain.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = 1.1f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(16f, 22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.04f);
            main.startColor = new Color(0.78f, 0.84f, 0.9f, 0.32f);
            main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em0 = _rain.emission; em0.rateOverTime = 0f;
            var shape = _rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 36f, 0.1f);   // thin slab once rotated to face down
            shape.rotation = new Vector3(90f, 0f, 0f);   // emit downward
            var vel = _rain.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(2.5f, 3.5f); vel.y = 0f; vel.z = new ParticleSystem.MinMaxCurve(0.5f, 1f); // wind
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = rainMaterial;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.045f; r.lengthScale = 1.6f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _rain.Play();
        }

        /// <summary>Trigger a lightning strike now (flash + thunder after a short delay).</summary>
        public void LightningNow(float distanceFactor = 0.5f)
        {
            _boltT = 0.35f;
            ScreenFx.Flash(new Color(0.85f, 0.9f, 1f), 0.35f, 0.9f);
            CameraShake.Shake(0.15f, 0.5f);
            _thunderAt = Time.time + Mathf.Lerp(0.3f, 2.5f, Mathf.Clamp01(distanceFactor));
        }

        void LateUpdate()
        {
            var dn = DayNightLighting.Active;
            float storm = dn != null ? dn.StormAmount : 0f;
            float rain = rainOverride >= 0f ? rainOverride : Mathf.InverseLerp(0.45f, 1f, storm);
            RainAmount = rain;
            if (_rain == null)   // survives script hot-reload in play mode
            {
                var t = transform.Find("Rain");
                if (t != null) _rain = t.GetComponent<ParticleSystem>(); else BuildRain();
            }
            var em = _rain.emission;
            em.rateOverTime = rain * maxRainPerSecond;

            var cam = Camera.main;
            if (cam != null)
            {
                var ct = cam.transform;
                Vector3 fwd = ct.forward; fwd.y = 0f;
                _rain.transform.position = ct.position + Vector3.up * 14f + fwd.normalized * 8f;
            }

            // rain loop audio
            if (rain > 0.05f && !_rainLoopOn) { SfxLibrary.StartLoop(SfxId.RainLoop, 0.8f); _rainLoopOn = true; }
            else if (rain <= 0.05f && _rainLoopOn) { SfxLibrary.StopLoop(SfxId.RainLoop); _rainLoopOn = false; }

            // lightning
            if (storm >= lightningThreshold)
            {
                _nextBolt -= Time.deltaTime;
                if (_nextBolt <= 0f) { _nextBolt = Random.Range(lightningInterval.x, lightningInterval.y); LightningNow(Random.value); }
            }
            if (_thunderAt > 0f && Time.time >= _thunderAt) { SfxLibrary.Play(SfxId.Thunder); _thunderAt = -1f; }

            // sky light spike (restore exactly the value DayNightLighting set)
            if (_sun == null && dn != null) _sun = dn.sun;
            if (_sun != null)
            {
                if (_boltT > 0f)
                {
                    if (_sunBase <= 0f) _sunBase = _sun.intensity;
                    _boltT -= Time.deltaTime;
                    _sun.intensity = _sunBase + 2.5f * Mathf.Clamp01(_boltT / 0.35f);
                    if (_boltT <= 0f) { _sun.intensity = _sunBase; _sunBase = 0f; }
                }
            }
        }
    }
}
