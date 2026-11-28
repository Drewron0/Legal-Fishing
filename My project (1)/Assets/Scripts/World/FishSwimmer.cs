using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// One swimming fish/fauna. Moves toward a target with smooth turning, faces its velocity (+Z = snout)
    /// and animates parts found by child-name suffix (asset contract, Docs/03):
    ///   *_Tail  -> yaw wiggle      *_Fluke -> pitch (dolphin)    *_Fins -> flap (squid)
    ///   *_WingL / *_WingR -> roll flap (manta)   *_FlipperFL/FR/BL/BR -> flap (turtle)
    /// Driven by <see cref="FishSchool"/> (Tick) or standalone (own Update) when no school owns it.
    /// Transform maths only, no Animator, no per-frame allocations.
    /// </summary>
    public class FishSwimmer : MonoBehaviour
    {
        public float speed = 1.2f;
        public float turnRate = 2.5f;
        [Tooltip("Tail/fin swing in degrees.")]
        public float swingDegrees = 20f;
        [Tooltip("Tail beats per metre travelled (higher = faster wiggle).")]
        public float beatsPerMetre = 1.6f;
        [Tooltip("Dolphin-style up/down porpoising amplitude (m). 0 = off.")]
        public float porpoise = 0f;
        [Tooltip("Stay at least this far below the water surface.")]
        public float minDepth = 0.3f;

        [Header("Standalone wander (ignored when owned by a FishSchool)")]
        public Vector3 homeExtents = new Vector3(6, 1.5f, 6);

        internal FishSchool owner;
        internal Vector3 offset;        // personal offset from the school anchor
        Vector3 _home;

        enum PartMode { Yaw, Pitch, Roll, FlapL, FlapR }
        Transform[] _parts;
        Quaternion[] _baseRot;
        PartMode[] _modes;
        float[] _phaseOffset;
        float _phase, _noiseSeed;
        Vector3 _vel;
        Vector3 _target;
        float _retarget;

        void Awake()
        {
            CacheParts();
            _home = transform.position;
            _noiseSeed = Random.value * 100f;
            _phase = Random.value * 6.28f;
            _vel = transform.forward * speed;
            _target = _home;
        }

        void CacheParts()
        {
            var all = GetComponentsInChildren<Transform>(true);
            int count = 0;
            for (int i = 0; i < all.Length; i++) if (Classify(all[i].name, out _, out _)) count++;
            _parts = new Transform[count]; _baseRot = new Quaternion[count];
            _modes = new PartMode[count]; _phaseOffset = new float[count];
            int k = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (!Classify(all[i].name, out var mode, out var ph)) continue;
                _parts[k] = all[i]; _baseRot[k] = all[i].localRotation; _modes[k] = mode; _phaseOffset[k] = ph; k++;
            }
        }

        static bool Classify(string n, out PartMode mode, out float phase)
        {
            phase = 0f; mode = PartMode.Yaw;
            if (n.EndsWith("_Tail")) { mode = PartMode.Yaw; return true; }
            if (n.EndsWith("_Fluke")) { mode = PartMode.Pitch; return true; }
            if (n.EndsWith("_Fins")) { mode = PartMode.FlapL; return true; }
            if (n.EndsWith("_WingL")) { mode = PartMode.FlapL; return true; }
            if (n.EndsWith("_WingR")) { mode = PartMode.FlapR; return true; }
            if (n.EndsWith("_FlipperFL")) { mode = PartMode.FlapL; return true; }
            if (n.EndsWith("_FlipperFR")) { mode = PartMode.FlapR; return true; }
            if (n.EndsWith("_FlipperBL")) { mode = PartMode.FlapL; phase = 1.6f; return true; }
            if (n.EndsWith("_FlipperBR")) { mode = PartMode.FlapR; phase = 1.6f; return true; }
            return false;
        }

        void Update()
        {
            if (owner != null) return;
            float dt = Time.deltaTime;
            _retarget -= dt;
            if (_retarget <= 0f || (transform.position - _target).sqrMagnitude < 1f)
            {
                _retarget = Random.Range(3f, 7f);
                _target = _home + Vector3.Scale(Random.insideUnitSphere, homeExtents);
            }
            Tick(dt, _target, 1f);
        }

        /// <summary>Advance one step toward <paramref name="target"/> (world space).</summary>
        public void Tick(float dt, Vector3 target, float speedMul)
        {
            var t = transform;
            Vector3 pos = t.position;

            // a little personal noise so schools don't move like a rigid block
            float time = Time.time + _noiseSeed;
            target.x += Mathf.Sin(time * 0.7f) * 0.6f;
            target.y += Mathf.Sin(time * 0.9f + 1.3f) * 0.25f;
            target.z += Mathf.Cos(time * 0.6f) * 0.6f;

            Vector3 desired = target - pos;
            float dist = desired.magnitude;
            float spd = speed * speedMul * Mathf.Clamp(dist * 0.5f, 0.35f, 1.4f);
            desired = dist > 0.001f ? desired / dist * spd : t.forward * spd;
            _vel = Vector3.Lerp(_vel, desired, 1f - Mathf.Exp(-turnRate * dt));
            // keep mostly horizontal (fish rarely swim vertically)
            _vel.y = Mathf.Clamp(_vel.y, -0.35f * spd, 0.35f * spd);

            pos += _vel * dt;
            float surface = WaterSurface.Active != null ? WaterSurface.SampleHeight(pos) : 0f;
            float py = 0f;
            if (porpoise > 0f) py = Mathf.Sin(time * 1.4f) * porpoise;
            float maxY = surface - minDepth + Mathf.Max(0f, py);
            if (pos.y > maxY) pos.y = Mathf.Lerp(pos.y, maxY, 1f - Mathf.Exp(-6f * dt));

            Vector3 look = _vel;
            if (porpoise > 0f) look.y += Mathf.Cos(time * 1.4f) * porpoise * 1.4f;
            if (look.sqrMagnitude > 1e-5f)
                t.SetPositionAndRotation(pos, Quaternion.LookRotation(look, Vector3.up));
            else t.position = pos;

            Animate(dt, _vel.magnitude);
        }

        void Animate(float dt, float spd)
        {
            _phase += dt * (1.5f + spd * beatsPerMetre * 6.2832f * 0.5f);
            for (int i = 0; i < _parts.Length; i++)
            {
                float s = Mathf.Sin(_phase + _phaseOffset[i]) * swingDegrees;
                Quaternion r;
                switch (_modes[i])
                {
                    case PartMode.Yaw: r = Quaternion.Euler(0f, s, 0f); break;
                    case PartMode.Pitch: r = Quaternion.Euler(s, 0f, 0f); break;
                    case PartMode.FlapL: r = Quaternion.Euler(0f, 0f, s); break;
                    case PartMode.FlapR: r = Quaternion.Euler(0f, 0f, -s); break;
                    default: r = Quaternion.identity; break;
                }
                _parts[i].localRotation = _baseRot[i] * r;
            }
        }
    }
}
