using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// Water plane: builds a radial-density grid mesh (dense near the centre, sparse to the horizon),
    /// drives the shared water clock, and samples the exact same Gerstner waves as DL_Water.shader.
    /// Hook for gameplay: <c>WaterSurface.SampleHeight(worldPos)</c> (static, uses the active instance).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WaterSurface : MonoBehaviour
    {
        public static WaterSurface Active { get; private set; }

        [Tooltip("Half size of the water plane in metres (reaches the horizon).")]
        public float halfSize = 600f;
        [Tooltip("Grid cells per side. 120 -> 14,641 verts (budget <= 16k).")]
        [Range(16, 126)] public int resolution = 120;
        [Tooltip(">1 packs vertices near the centre. 2.2 gives ~0.5 m cells around the play area.")]
        [Range(1f, 3f)] public float centreDensity = 2.2f;

        static readonly int TimeId = Shader.PropertyToID("_DLWaterTime");
        static readonly int WaveAId = Shader.PropertyToID("_WaveA");
        static readonly int WaveBId = Shader.PropertyToID("_WaveB");
        static readonly int WaveCId = Shader.PropertyToID("_WaveC");
        static readonly int WaveDId = Shader.PropertyToID("_WaveD");
        static readonly int AmpId = Shader.PropertyToID("_WaveAmp");
        static readonly int FadeStartId = Shader.PropertyToID("_WaveFadeStart");
        static readonly int FadeEndId = Shader.PropertyToID("_WaveFadeEnd");
        static readonly int ShallowId = Shader.PropertyToID("_ShallowColor");
        static readonly int DeepId = Shader.PropertyToID("_DeepColor");
        static readonly int ClarityId = Shader.PropertyToID("_Clarity");

        Material _mat;               // runtime instance (never edits the shared asset in play mode)
        Material _sharedMat;
        readonly Vector4[] _waves = new Vector4[4];
        float _amp = 1f, _baseAmp = 1f, _fadeStart = 120f, _fadeEnd = 450f;
        float _targetAmp = 1f;
        Color _baseShallow, _baseDeep; float _baseClarity;
        Color _tintShallow, _tintDeep; float _tintClarity;
        bool _hasBase;

        public float WaterLevel => transform.position.y;
        public float Amplitude => _amp;
        public static float Time => Application.isPlaying ? UnityEngine.Time.timeSinceLevelLoad : (float)(System.DateTime.Now.TimeOfDay.TotalSeconds % 3600.0);

        void OnEnable()
        {
            Active = this;
            var mf = GetComponent<MeshFilter>();
            if (mf.sharedMesh == null || mf.sharedMesh.name != MeshName) mf.sharedMesh = BuildMesh();
            var mr = GetComponent<MeshRenderer>();
            _sharedMat = mr.sharedMaterial;
            if (Application.isPlaying && _sharedMat != null)
            {
                _mat = new Material(_sharedMat) { name = _sharedMat.name + " (runtime)" };
                mr.sharedMaterial = _mat;
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ReadParams();
        }

        void OnDisable()
        {
            if (Active == this) Active = null;
            if (_mat != null)
            {
                GetComponent<MeshRenderer>().sharedMaterial = _sharedMat;
                if (Application.isPlaying) Destroy(_mat); else DestroyImmediate(_mat);
                _mat = null;
            }
        }

        string MeshName => $"DL_WaterGrid_{resolution}_{halfSize:0}_{centreDensity:0.00}";

        Mesh BuildMesh()
        {
            int n = resolution + 1;
            var verts = new Vector3[n * n];
            var tris = new int[resolution * resolution * 6];
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                verts[z * n + x] = new Vector3(Warp(x / (float)resolution), 0f, Warp(z / (float)resolution));
            }
            int ti = 0;
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                int i = z * n + x;
                tris[ti++] = i; tris[ti++] = i + n; tris[ti++] = i + 1;
                tris[ti++] = i + 1; tris[ti++] = i + n; tris[ti++] = i + n + 1;
            }
            var m = new Mesh { name = MeshName, hideFlags = HideFlags.DontSave };
            m.vertices = verts;
            m.triangles = tris;
            var normals = new Vector3[verts.Length];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            m.normals = normals;
            // waves displace up to a few metres: pad bounds so the plane is never culled early
            m.bounds = new Bounds(Vector3.zero, new Vector3(halfSize * 2f, 20f, halfSize * 2f));
            return m;
        }

        float Warp(float u)
        {
            float s = u * 2f - 1f;
            return Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), centreDensity) * halfSize;
        }

        void ReadParams()
        {
            var m = Mat;
            if (m == null) return;
            _waves[0] = m.GetVector(WaveAId); _waves[1] = m.GetVector(WaveBId);
            _waves[2] = m.GetVector(WaveCId); _waves[3] = m.GetVector(WaveDId);
            _amp = _targetAmp = m.GetFloat(AmpId);
            if (!Application.isPlaying || !_hasBase) _baseAmp = _amp;
            _fadeStart = m.GetFloat(FadeStartId); _fadeEnd = m.GetFloat(FadeEndId);
            _baseShallow = _tintShallow = m.GetColor(ShallowId);
            _baseDeep = _tintDeep = m.GetColor(DeepId);
            _baseClarity = _tintClarity = m.GetFloat(ClarityId);
            _hasBase = true;
        }

        Material Mat => _mat != null ? _mat : GetComponent<MeshRenderer>().sharedMaterial;

        void Update()
        {
            Shader.SetGlobalFloat(TimeId, Time);
            if (!Application.isPlaying)
            {
                ReadParams(); // pick up inspector tweaks on the shared material
                return;
            }
            if (!Mathf.Approximately(_amp, _targetAmp))
            {
                _amp = Mathf.MoveTowards(_amp, _targetAmp, UnityEngine.Time.deltaTime * 0.25f);
                _mat.SetFloat(AmpId, _amp);
            }
        }

        // ---------------------------------------------------------------- public API

        /// <summary>Water surface height (world Y) at a world position, matching the GPU waves.</summary>
        public static float SampleHeight(Vector3 worldPos)
        {
            var w = Active;
            return w == null ? 0f : w.GetHeight(worldPos);
        }

        /// <summary>Surface normal at a world position (finite differences of <see cref="GetHeight"/>).</summary>
        public static Vector3 SampleNormal(Vector3 worldPos, float step = 0.4f)
        {
            var w = Active;
            if (w == null) return Vector3.up;
            float hL = w.GetHeight(worldPos - new Vector3(step, 0, 0));
            float hR = w.GetHeight(worldPos + new Vector3(step, 0, 0));
            float hB = w.GetHeight(worldPos - new Vector3(0, 0, step));
            float hF = w.GetHeight(worldPos + new Vector3(0, 0, step));
            return new Vector3(hL - hR, 2f * step, hB - hF).normalized;
        }

        public float GetHeight(Vector3 worldPos)
        {
            float t = Time;
            // Gerstner moves vertices sideways too: invert XZ with a few fixed-point steps.
            Vector2 target = new Vector2(worldPos.x, worldPos.z);
            Vector2 p = target;
            Vector3 d = default;
            for (int it = 0; it < 4; it++)
            {
                d = Displace(p, t);
                p = target - new Vector2(d.x, d.z);
            }
            d = Displace(p, t);
            return transform.position.y + d.y;
        }

        Vector3 Displace(Vector2 p, float t)
        {
            Vector2 c = new Vector2(transform.position.x, transform.position.z);
            float dist = (p - c).magnitude;
            float fade = 1f - Mathf.Clamp01((dist - _fadeStart) / Mathf.Max(_fadeEnd - _fadeStart, 1f));
            float ampMul = _amp * Mathf.Lerp(0.15f, 1f, fade);
            Vector3 disp = Vector3.zero;
            for (int i = 0; i < 4; i++)
            {
                var w = _waves[i];
                float steep = w.z * ampMul;
                float k = 2f * Mathf.PI / Mathf.Max(w.w, 0.01f);
                float cSpeed = Mathf.Sqrt(9.81f / k);
                Vector2 dir = new Vector2(w.x, w.y).normalized;
                float f = k * (Vector2.Dot(dir, p) - cSpeed * t);
                float a = steep / k;
                float cf = Mathf.Cos(f);
                disp.x += dir.x * a * cf;
                disp.y += a * Mathf.Sin(f);
                disp.z += dir.y * a * cf;
            }
            return disp;
        }

        /// <summary>Blend wave height toward a multiplier of the scene's material amplitude
        /// (0 = flat, 1 = scene default, ~2 = storm). Used by DayNightLighting.SetWeather.</summary>
        public void SetAmplitude(float multiplier, bool instant = false)
        {
            // Gerstner waves loop over themselves once the summed steepness passes 1: cap at 0.9.
            float steepSum = Mathf.Abs(_waves[0].z) + Mathf.Abs(_waves[1].z) + Mathf.Abs(_waves[2].z) + Mathf.Abs(_waves[3].z);
            float maxAmp = steepSum > 0.001f ? 0.9f / steepSum : 10f;
            _targetAmp = Mathf.Min(_baseAmp * Mathf.Max(0f, multiplier), maxAmp);
            if (instant || !Application.isPlaying) { _amp = _targetAmp; if (Mat != null && Application.isPlaying) Mat.SetFloat(AmpId, _amp); }
        }

        /// <summary>Tint water toward a murky colour: 0 = clean (scene default), 1 = fully murky. Used by ReefHealthVisual.</summary>
        public void SetMurk01(float murk, Color murkShallow, Color murkDeep)
        {
            if (!_hasBase || _mat == null) return;
            murk = Mathf.Clamp01(murk);
            _tintShallow = Color.Lerp(_baseShallow, murkShallow, murk);
            _tintDeep = Color.Lerp(_baseDeep, murkDeep, murk);
            _tintClarity = Mathf.Lerp(_baseClarity, _baseClarity * 0.35f, murk);
            _mat.SetColor(ShallowId, _tintShallow);
            _mat.SetColor(DeepId, _tintDeep);
            _mat.SetFloat(ClarityId, _tintClarity);
        }
    }
}
