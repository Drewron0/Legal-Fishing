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
        static Vector3 _framePos, _frameLook; static float _frameW;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _framePos = _frameLook = Vector3.zero; _frameW = 0f; Active = null; } // no domain reload

        /// <summary>Render-time camera framing (e.g. FishingRig close-up while fighting a fish). The follow camera keeps
        /// owning the transform; each frame the rendered pose is blended toward (pos, lookAt) by weight01, then restored.
        /// weight01 = 0 turns it off.</summary>
        public static void SetFraming(Vector3 pos, Vector3 lookAt, float weight01)
        {
            _framePos = pos; _frameLook = lookAt; _frameW = Mathf.Clamp01(weight01);
            if (_frameW > 0f && Active == null) { var cam = Camera.main; if (cam != null && cam.GetComponent<CameraShake>() == null) cam.gameObject.AddComponent<CameraShake>(); }
        }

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
            if (cam != _cam) return;
            bool shake = _trauma > 0f && globalScale > 0f, frame = _frameW > 0f;
            if (!shake && !frame) return;
            var t = transform;
            _savedPos = t.position; _savedRot = t.rotation; _applied = true;   // world space: works parented or not
            Vector3 pos = _savedPos; Quaternion rot = _savedRot;
            if (frame)
            {
                Vector3 look = _frameLook - _framePos;
                Quaternion fr = look.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(look) : _savedRot;
                pos = Vector3.Lerp(_savedPos, _framePos, _frameW);
                rot = Quaternion.Slerp(_savedRot, fr, _frameW);
            }
            if (shake)
            {
                float s = _trauma * _trauma * globalScale;
                float time = Time.unscaledTime * frequency;
                float nx = Mathf.PerlinNoise(_seed, time) * 2f - 1f;
                float ny = Mathf.PerlinNoise(_seed + 1f, time) * 2f - 1f;
                float nz = Mathf.PerlinNoise(_seed + 2f, time) * 2f - 1f;
                pos += rot * new Vector3(nx, ny, 0f) * (maxOffset * s);
                rot = rot * Quaternion.Euler(ny * maxAngle * s, nx * maxAngle * s, nz * maxAngle * s);
            }
            t.SetPositionAndRotation(pos, rot);
        }

        void End(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _cam || !_applied) return;
            transform.SetPositionAndRotation(_savedPos, _savedRot); _applied = false;
        }
    }
}
