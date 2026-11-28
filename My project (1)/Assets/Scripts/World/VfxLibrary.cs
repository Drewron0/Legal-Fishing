using UnityEngine;

namespace DermagaLestari.World
{
    public enum VfxId { Splash, FishJump, Coin, Sparkle, Bubbles, BombBlast }

    /// <summary>
    /// Pooled particle effects built in code (no prefabs to maintain). One shared particle material.
    /// Hook: <c>VfxLibrary.Play(VfxId, worldPos)</c> (static; no-op if the library isn't in the scene).
    /// Pools are allocated once in Awake; Play() does not allocate.
    /// </summary>
    public class VfxLibrary : MonoBehaviour
    {
        public static VfxLibrary Active { get; private set; }

        [Tooltip("URP Particles/Unlit material with a soft round texture (Assets/Materials/Env/DL_Particle.mat).")]
        public Material particleMaterial;
        [Range(1, 8)] public int poolPerEffect = 3;

        ParticleSystem[][] _pools;
        int[] _next;
        Light _flash; float _flashT;

        void Awake()
        {
            Active = this;
            int n = System.Enum.GetValues(typeof(VfxId)).Length;
            _pools = new ParticleSystem[n][];
            _next = new int[n];
            for (int id = 0; id < n; id++)
            {
                _pools[id] = new ParticleSystem[poolPerEffect];
                for (int i = 0; i < poolPerEffect; i++) _pools[id][i] = Build((VfxId)id, i);
            }
            var lg = new GameObject("VFX_FlashLight");
            lg.transform.SetParent(transform, false);
            _flash = lg.AddComponent<Light>();
            _flash.type = LightType.Point; _flash.range = 30f; _flash.color = new Color(1f, 0.75f, 0.4f);
            _flash.shadows = LightShadows.None; _flash.enabled = false;
        }

        void OnDestroy() { if (Active == this) Active = null; }

        public static void Play(VfxId id, Vector3 position)
        {
            if (Active != null) Active.PlayAt(id, position, 1f);
        }

        public static void Play(VfxId id, Vector3 position, float scale)
        {
            if (Active != null) Active.PlayAt(id, position, scale);
        }

        public void PlayAt(VfxId id, Vector3 position, float scale)
        {
            int k = (int)id;
            var ps = _pools[k][_next[k]];
            _next[k] = (_next[k] + 1) % _pools[k].Length;
            ps.transform.position = position;
            ps.transform.localScale = Vector3.one * scale;
            ps.Clear(true);
            ps.Play(true);
            if (id == VfxId.BombBlast)
            {
                _flash.transform.position = position + Vector3.up * 2f;
                _flash.enabled = true; _flashT = 0.6f;
            }
        }

        void Update()
        {
            if (_flashT > 0f)
            {
                _flashT -= Time.deltaTime;
                _flash.intensity = Mathf.Max(0f, _flashT) * 40f;
                if (_flashT <= 0f) _flash.enabled = false;
            }
        }

        // ------------------------------------------------------------------ builders

        ParticleSystem Build(VfxId id, int index)
        {
            var go = new GameObject($"VFX_{id}_{index}");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission; em.rateOverTime = 0f;
            var shape = ps.shape;
            var col = ps.colorOverLifetime; col.enabled = true;
            var size = ps.sizeOverLifetime; size.enabled = true;

            switch (id)
            {
                case VfxId.Splash:
                    main.duration = 0.6f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5f); main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
                    main.gravityModifier = 1.2f; main.maxParticles = 60;
                    main.startColor = new Color(0.9f, 0.97f, 1f, 0.9f);
                    em.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
                    shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 25f; shape.radius = 0.3f;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    col.color = Fade(new Color(1, 1, 1));
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.4f));
                    break;
                case VfxId.FishJump:
                    main.duration = 0.4f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f); main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
                    main.gravityModifier = 1f; main.maxParticles = 40;
                    main.startColor = new Color(0.85f, 0.95f, 1f, 0.9f);
                    em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18), new ParticleSystem.Burst(0.25f, 14) });
                    shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.4f;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    col.color = Fade(Color.white);
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.3f));
                    break;
                case VfxId.Coin:
                    main.duration = 0.5f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f); main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.25f);
                    main.gravityModifier = 0.6f; main.maxParticles = 30;
                    main.startColor = new Color(1f, 0.82f, 0.2f, 1f);
                    em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
                    shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 30f; shape.radius = 0.1f;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    col.color = Fade(new Color(1f, 0.9f, 0.4f));
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0.6f));
                    var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(4f, 8f);
                    break;
                case VfxId.Sparkle:
                    main.duration = 1f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f); main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
                    main.gravityModifier = -0.05f; main.maxParticles = 40;
                    main.startColor = new Color(0.7f, 1f, 0.85f, 1f);
                    em.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
                    shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.8f;
                    col.color = Pulse(new Color(0.6f, 1f, 0.8f));
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.2f, 1, 0f));
                    break;
                case VfxId.Bubbles:
                    main.duration = 2f; main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.7f); main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
                    main.gravityModifier = -0.15f; main.maxParticles = 50;
                    main.startColor = new Color(0.85f, 0.95f, 1f, 0.7f);
                    em.rateOverTime = 18f;
                    shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.25f;
                    col.color = Fade(Color.white);
                    var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 1.2f;
                    break;
                case VfxId.BombBlast:
                    main.duration = 1.2f; main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f); main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
                    main.gravityModifier = 1.1f; main.maxParticles = 160;
                    main.startColor = new Color(0.95f, 0.97f, 1f, 0.95f);
                    em.SetBursts(new[] { new ParticleSystem.Burst(0f, 110), new ParticleSystem.Burst(0.15f, 40) });
                    shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 18f; shape.radius = 1.2f;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    col.color = Fade(new Color(0.85f, 0.9f, 0.88f));
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
                    break;
            }
            return ps;
        }

        static ParticleSystem.MinMaxGradient Fade(Color c)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return new ParticleSystem.MinMaxGradient(g);
        }

        static ParticleSystem.MinMaxGradient Pulse(Color c)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(Color.white, 0.5f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return new ParticleSystem.MinMaxGradient(g);
        }
    }
}
