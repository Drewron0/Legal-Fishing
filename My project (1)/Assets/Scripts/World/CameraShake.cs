using UnityEngine;
using UnityEngine.Rendering;

namespace DermagaLestari.World
{
    /// <summary>
    /// Render-only camera shake: offsets the camera just before it renders and restores it right after, so it
    /// never fights a follow/orbit script (Antigravity's camera controller keeps full ownership of the transform).
    /// Hook: <c>CameraShake.Shake(strength01, seconds)</c> — strength 0.2 = big fish, 0.5 = storm wave, 1 = bomb blast.
    /// Trauma model (shake = trauma²), Perlin noise, no allocations.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Active { get; private set; }

        [Tooltip("Max positional offset (m) at full trauma.")]
        public float maxOffset = 0.35f;
        [Tooltip("Max rotation (deg) at full trauma.")]
        public float maxAngle = 2.5f;
        public float frequency = 18f;
        [Range(0f, 1f)] public float globalScale = 1f;

        Camera _cam;
        float _trauma, _decay = 1f, _seed;
        Vector3 _savedPos; Quaternion _savedRot; bool _applied;

        public float Trauma => _trauma;

        void Awake() { _cam = GetComponent<Camera>(); _seed = Random.value * 100f; }

        void OnEnable()
        {
            Active = this;
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            if (Active == this) Active = null;
        }

        /// <summary>Add shake. strength01 adds to current trauma (clamped 0..1); seconds = time to settle.</summary>
        public static void Shake(float strength01, float seconds = 0.6f)
        {
            var s = Active;
            if (s == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                s = cam.GetComponent<CameraShake>();
                if (s == null) s = cam.gameObject.AddComponent<CameraShake>();
            }
            s._trauma = Mathf.Clamp01(s._trauma + strength01);
            s._decay = Mathf.Max(s._trauma / Mathf.Max(seconds, 0.05f), 0.1f);
        }

        void Update()
        {
            if (_trauma > 0f) _trauma = Mathf.Max(0f, _trauma - _decay * Time.unscaledDeltaTime);
        }

        void Begin(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _cam || _trauma <= 0f || globalScale <= 0f) return;
            var t = transform;
            _savedPos = t.localPosition; _savedRot = t.localRotation; _applied = true;
            float s = _trauma * _trauma * globalScale;
            float time = Time.unscaledTime * frequency;
            float nx = Mathf.PerlinNoise(_seed, time) * 2f - 1f;
            float ny = Mathf.PerlinNoise(_seed + 1f, time) * 2f - 1f;
            float nz = Mathf.PerlinNoise(_seed + 2f, time) * 2f - 1f;
            t.localPosition = _savedPos + new Vector3(nx, ny, 0f) * (maxOffset * s);
            t.localRotation = _savedRot * Quaternion.Euler(ny * maxAngle * s, nx * maxAngle * s, nz * maxAngle * s);
        }

        void End(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _cam || !_applied) return;
            transform.localPosition = _savedPos; transform.localRotation = _savedRot; _applied = false;
        }
    }
}
