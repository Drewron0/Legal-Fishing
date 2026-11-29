using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>Bite patterns shown by the bobber (see Docs/08 section 4).</summary>
    public enum BitePattern { Getar, TarikDiam, Lari, Pelan, Berat, Ketuk }

    /// <summary>Which gear the rig shows: a rod (bends) or a handline (line leaves Raka's hand, spool on deck).</summary>
    public enum RigGear { Rod, Handline }

    /// <summary>
    /// 3D fishing presentation on KM HARAPAN II, so the fight happens in the world and not only in a 2D bar.
    /// Visual only: gameplay (Orang 2) owns the rules and calls these hooks; nothing here decides a catch.
    ///
    /// Typical call order (all null-safe through <c>FishingRig.Active?.</c>):
    ///   SetGear(RigGear.Rod, proRod)        when the equipped gear changes
    ///   Cast()                              bobber flies from the rod tip and lands on the water
    ///   PlayBite(BitePattern.TarikDiam)     bobber dips with the species' bite pattern
    ///   BeginFight(fishPrefab, sizeCm)      the hooked fish appears under the water
    ///   SetFight(tension01, progress01, lateral01, depth01)   every frame of the minigame
    ///   HandPull() / LetLineOut(bool)       handline only: hand jerk / line sliding out
    ///   Land()  or  Lose(snapped)           fish flies onto the deck, or swims off (line whips if snapped)
    ///   ResetRig()                          back to idle
    /// While fighting, the camera frames boat + fish through CameraShake.SetFraming (render-time, never fights the
    /// follow camera). No per-frame allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public class FishingRig : MonoBehaviour
    {
        public static FishingRig Active { get; private set; }

        [Header("Assigned by DLSceneBuilder")]
        public GameObject bobberPrefab;
        public GameObject defaultFishPrefab;
        public Material lineMaterial;
        public Transform handlineSpool;

        [Header("Tuning")]
        public float castDistance = 9f;
        [Range(0f, 1f)] public float maxBend = 0.38f;
        public float lineWidth = 0.014f;
        [Tooltip("Close-up camera while a fish fights. Off by default: testers found the camera jumping around (2026-11-29).")]
        public bool frameCameraWhileFighting = false;
        public float framingDistance = 7.5f;
        /// <summary>Global switch: scenes built earlier serialized frameCameraWhileFighting = true, so the game turns the
        /// close-up off here instead of requiring a scene rebuild.</summary>
        public static bool FramingAllowed = false;

        enum Phase { Idle, Casting, Floating, Fighting, Landing, Escaping }
        Phase _phase;
        RigGear _gear = RigGear.Rod;
        bool _pro;

        // rods
        Transform _rodBasic, _rodPro, _sortPoint;
        RodDeform _bendBasic, _bendPro;

        // line
        LineRenderer _line;
        const int LinePts = 24;
        readonly Vector3[] _pts = new Vector3[LinePts];
        float _slackT; Vector3 _snapFrom;

        // bobber / hook point
        Transform _bobber;
        Vector3 _castFrom, _castTo, _hook;
        float _t, _phaseT;
        BitePattern _bite; float _biteT = -1f;

        // fish
        GameObject _fish; Transform _fishTail; float _fishScale = 0.3f;
        float _tension, _progress, _lateral = 0.5f, _depth = 0.5f;
        float _splashCd;

        // handline
        float _handPulse, _letOut;

        // camera framing
        float _frameW;

        public bool IsBusy => _phase != Phase.Idle;
        public Vector3 HookPoint => _hook;
        public Vector3 LineStart => TipWorld();

        // ------------------------------------------------------------------ lifecycle
        void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("Boat_RodBasic")) _rodBasic = t;
                else if (t.name.EndsWith("Boat_RodPro")) _rodPro = t;
                else if (t.name.EndsWith("Boat_SortPoint")) _sortPoint = t;
            }
            _bendBasic = RodDeform.Create(_rodBasic);
            _bendPro = RodDeform.Create(_rodPro);

            var lgo = new GameObject("FishingLine");
            lgo.transform.SetParent(transform, false);
            _line = lgo.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.positionCount = LinePts;
            _line.widthMultiplier = lineWidth;
            _line.numCapVertices = 0;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            if (lineMaterial != null) _line.sharedMaterial = lineMaterial;
            _line.enabled = false;

            if (bobberPrefab != null)
            {
                _bobber = Instantiate(bobberPrefab).transform;
                _bobber.name = "FishingRig_Bobber";
                foreach (var c in _bobber.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                _bobber.gameObject.SetActive(false);
            }
            if (handlineSpool != null) handlineSpool.gameObject.SetActive(false);
        }

        void OnEnable() { Active = this; }
        void OnDisable()
        {
            if (Active == this) Active = null;
            CameraShake.SetFraming(Vector3.zero, Vector3.zero, 0f);
        }
        void OnDestroy()
        {
            if (_bobber != null) Destroy(_bobber.gameObject);
            if (_fish != null) Destroy(_fish);
            _bendBasic?.Restore(); _bendPro?.Restore();
        }

        // ------------------------------------------------------------------ hooks (public API)
        /// <summary>Rod (bends, line from the rod tip) or handline (spool on deck, line from Raka's hand).</summary>
        public void SetGear(RigGear gear, bool proRod = false)
        {
            _gear = gear; _pro = proRod;
            if (handlineSpool != null) handlineSpool.gameObject.SetActive(gear == RigGear.Handline);
        }

        /// <summary>Throw the bobber. target = world point on the water; default = in front of the boat.</summary>
        public void Cast(Vector3? target = null)
        {
            ClearFish();
            _castFrom = TipWorld();
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            _castTo = target ?? (transform.position + fwd * castDistance + transform.right * 2.5f);
            _hook = _castFrom;
            _phase = Phase.Casting; _phaseT = 0f; _biteT = -1f; _tension = 0f; _progress = 0f;
            if (_bobber != null) _bobber.gameObject.SetActive(true);
            _line.enabled = true;
        }

        /// <summary>Animate a bite on the bobber (about 2 s). Gameplay decides the strike window.</summary>
        public void PlayBite(BitePattern pattern)
        {
            if (_phase == Phase.Casting) { _phase = Phase.Floating; _hook = _castTo; }
            _bite = pattern; _biteT = 0f;
        }

        /// <summary>The fish is hooked: show it under water. prefab = species prefab (registry), sizeCm = real size.</summary>
        public void BeginFight(GameObject fishPrefab, float sizeCm)
        {
            if (_phase == Phase.Idle) Cast();
            if (_phase == Phase.Casting) _hook = _castTo;
            ClearFish();
            var prefab = fishPrefab != null ? fishPrefab : defaultFishPrefab;
            if (prefab != null)
            {
                _fish = Instantiate(prefab);
                _fish.name = "FishingRig_Fish";
                foreach (var c in _fish.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var b in _fish.GetComponentsInChildren<Behaviour>(true)) b.enabled = false;   // e.g. FishSwimmer: the rig moves it
                _fishScale = Mathf.Max(0.08f, sizeCm / 100f);
                _fish.transform.localScale = Vector3.one * _fishScale;
                _fishTail = null;
                foreach (var t in _fish.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("_Tail")) { _fishTail = t; break; }
            }
            if (_bobber != null) _bobber.gameObject.SetActive(false);
            _phase = Phase.Fighting; _phaseT = 0f; _biteT = -1f;
            Splash(_hook, 1f);
        }

        /// <summary>Per-frame fight state. tension01 bends the rod and tightens the line, progress01 brings the fish in,
        /// lateral01 swings it left/right (0.5 = straight out), depth01 = how deep it pulls (0 surface .. 1 deep).</summary>
        public void SetFight(float tension01, float progress01, float lateral01 = 0.5f, float depth01 = 0.5f)
        {
            _tension = Mathf.Clamp01(tension01);
            _progress = Mathf.Clamp01(progress01);
            _lateral = Mathf.Clamp01(lateral01);
            _depth = Mathf.Clamp01(depth01);
        }

        /// <summary>Handline: one pull of a hand (short jerk of the line start).</summary>
        public void HandPull() { _handPulse = 1f; }

        /// <summary>Handline: true while Raka lets line slide out through his hands (line goes slack, fish backs off).</summary>
        public void LetLineOut(bool on) { _letOut = on ? 1f : 0f; }

        /// <summary>The fish is landed: it is lifted out of the water and onto the deck, then removed.</summary>
        public void Land()
        {
            if (_fish == null) { ResetRig(); return; }
            _phase = Phase.Landing; _phaseT = 0f; _snapFrom = _hook;
            Splash(_fish.transform.position, 1.4f);
            VfxLibrary.Play(VfxId.FishJump, _fish.transform.position);
        }

        /// <summary>The fish escaped. snapped = the line broke (whips back), otherwise the hook just came free.</summary>
        public void Lose(bool snapped)
        {
            _phase = Phase.Escaping; _phaseT = 0f; _slackT = snapped ? 1f : 0.5f; _snapFrom = _hook;
            if (snapped) SfxLibrary.PlayAt(SfxId.Splash, _hook);
        }

        public void ResetRig()
        {
            ClearFish();
            if (_bobber != null) _bobber.gameObject.SetActive(false);
            _line.enabled = false;
            _phase = Phase.Idle; _tension = 0f; _progress = 0f; _biteT = -1f;
        }

        // ------------------------------------------------------------------ update
        void LateUpdate()   // after WaveFloater moved the boat
        {
            float dt = Time.deltaTime; _t += dt; _phaseT += dt;
            _handPulse = Mathf.MoveTowards(_handPulse, 0f, dt * 6f);
            _splashCd -= dt;

            switch (_phase)
            {
                case Phase.Casting:
                {
                    float k = Mathf.Clamp01(_phaseT / 0.75f);
                    Vector3 p = Vector3.Lerp(_castFrom, _castTo, k);
                    p.y = Mathf.Lerp(_castFrom.y, WaterSurface.SampleHeight(_castTo), k) + Mathf.Sin(k * Mathf.PI) * 2.2f;
                    _hook = p;
                    if (k >= 1f) { _phase = Phase.Floating; Splash(_castTo, 0.6f); SfxLibrary.PlayAt(SfxId.Splash, _castTo); }
                    break;
                }
                case Phase.Floating:
                    _hook = _castTo; _hook.y = WaterSurface.SampleHeight(_castTo) + BiteOffset(dt);
                    break;
                case Phase.Fighting:
                    UpdateFish(dt);
                    break;
                case Phase.Landing:
                    UpdateLanding();
                    break;
                case Phase.Escaping:
                    UpdateEscape(dt);
                    break;
            }

            float bend = _phase == Phase.Fighting || _phase == Phase.Landing ? _tension : (_phase == Phase.Floating && _biteT >= 0f ? 0.12f : 0f);
            bool rod = _gear == RigGear.Rod;
            Vector3 tip = TipWorld();
            RodDeform active = ActiveRod();
            if (active != null) active.Apply(rod ? bend * maxBend : 0f, _hook);
            RodDeform other = active == _bendBasic ? _bendPro : _bendBasic;
            other?.Apply(0f, _hook);

            if (_bobber != null && _bobber.gameObject.activeSelf)
            {
                _bobber.position = _hook;
                _bobber.rotation = Quaternion.identity;
            }
            if (_line.enabled) DrawLine(TipWorld());
            UpdateFraming(dt);
        }

        float BiteOffset(float dt)
        {
            if (_biteT < 0f) return 0f;
            _biteT += dt;
            float t = _biteT, y = 0f;
            switch (_bite)
            {
                case BitePattern.Getar: y = t < 2f ? Mathf.Sin(t * 40f) * 0.015f : 0f; break;
                case BitePattern.TarikDiam: y = t < 0.35f ? -0.08f : (t < 1.6f ? 0f : (t < 2.6f ? -0.12f : 0f)); break;
                case BitePattern.Lari: y = -Mathf.Min(0.18f, t * 0.6f); _castTo += transform.right * (dt * 1.2f); break;
                case BitePattern.Pelan: y = -Mathf.Min(0.12f, t * 0.06f); break;
                case BitePattern.Berat: y = -Mathf.Min(0.15f, t * 0.04f); _castTo += transform.forward * (dt * 0.25f); break;
                case BitePattern.Ketuk: y = Mathf.Sin(t * 17f) > 0.6f ? -0.03f : 0f; break;
            }
            if (t > 3.2f) _biteT = -1f;
            return y;
        }

        void UpdateFish(float dt)
        {
            Vector3 boat = transform.position;
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 right = transform.right; right.y = 0f; right.Normalize();
            // the fish comes in on the line side of the boat (right, past the outrigger) so the hull never hides it
            float dist = Mathf.Lerp(castDistance, 0.8f, _progress);
            float swing = (_lateral - 0.5f) * 2f * Mathf.Lerp(5f, 0.8f, _progress) + Mathf.Sin(_t * 1.7f) * 0.6f * (1f - _progress);
            Vector3 p = boat + fwd * dist + right * (Mathf.Lerp(2.5f, 2.9f, _progress) + swing);
            float water = WaterSurface.SampleHeight(p);
            bool surface = _progress > 0.85f;
            float depth = surface ? 0.05f : Mathf.Lerp(0.35f, 2.6f, _depth) * (1f - _progress * 0.6f);
            p.y = water - depth;
            if (surface) p.y += Mathf.Abs(Mathf.Sin(_t * 9f)) * 0.12f;   // thrashing at the surface
            _hook = Vector3.Lerp(_hook, p, 1f - Mathf.Exp(-dt * 6f));

            if (_fish != null)
            {
                var ft = _fish.transform;
                ft.position = _hook;
                Vector3 away = _hook - boat; away.y = 0f;
                if (away.sqrMagnitude > 0.01f)
                {
                    float roll = surface ? Mathf.Sin(_t * 14f) * 35f : Mathf.Sin(_t * 3f) * 8f;
                    ft.rotation = Quaternion.LookRotation(away.normalized) * Quaternion.Euler(0f, 0f, roll);
                }
                if (_fishTail != null)
                    _fishTail.localRotation = Quaternion.Euler(0f, Mathf.Sin(_t * (8f + _tension * 14f)) * (20f + _tension * 25f), 0f);
            }
            if ((_tension > 0.6f || surface) && _splashCd <= 0f)
            {
                Splash(new Vector3(_hook.x, WaterSurface.SampleHeight(_hook), _hook.z), surface ? 0.8f : 0.45f);
                _splashCd = surface ? 0.35f : Mathf.Lerp(1.2f, 0.4f, _tension);
            }
        }

        void UpdateLanding()
        {
            float k = Mathf.Clamp01(_phaseT / 0.7f);
            Vector3 deck = _sortPoint != null ? _sortPoint.position + Vector3.up * 0.25f : transform.position + Vector3.up * 1f;
            Vector3 p =Vector3.Lerp(_snapFrom, deck, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.6f;
            _hook = p; _tension = Mathf.Lerp(_tension, 0.4f, k);
            if (_fish != null)
            {
                _fish.transform.position = p;
                _fish.transform.rotation = Quaternion.Euler(Mathf.Sin(_t * 20f) * 25f, _fish.transform.eulerAngles.y, Mathf.Sin(_t * 16f) * 40f);
            }
            if (k >= 1f)
            {
                Splash(deck, 0.3f);
                ResetRig();
            }
        }

        void UpdateEscape(float dt)
        {
            _tension = 0f;
            if (_fish != null)
            {
                var ft = _fish.transform;
                Vector3 away = ft.position - transform.position; away.y = 0f;
                ft.position += away.normalized * (dt * 3f) + Vector3.down * (dt * 1.2f);
                if (_fishTail != null) _fishTail.localRotation = Quaternion.Euler(0f, Mathf.Sin(_t * 22f) * 35f, 0f);
            }
            // line: hook point drifts back toward the boat (slack) or whips back (snap)
            _hook = Vector3.Lerp(_snapFrom, TipWorld() + Vector3.down * 1.2f, Mathf.Clamp01(_phaseT / (_slackT > 0.9f ? 0.35f : 1.2f)));
            if (_phaseT > 1.3f) ResetRig();
        }

        void DrawLine(Vector3 tip)
        {
            Vector3 end = _hook;
            if (_phase == Phase.Floating && _bobber != null) end = _hook + Vector3.up * 0.06f;
            float len = Vector3.Distance(tip, end);
            float slack = _phase == Phase.Fighting ? Mathf.Lerp(0.22f, 0.01f, _tension) : 0.18f;
            slack += _letOut * 0.15f;
            Vector3 mid = (tip + end) * 0.5f + Vector3.down * (len * slack);
            Vector3 side = Vector3.Cross(end - tip, Vector3.up).normalized;
            float vib = _phase == Phase.Fighting ? Mathf.Max(0f, _tension - 0.55f) * 0.05f : 0f;
            for (int i = 0; i < LinePts; i++)
            {
                float u = i / (LinePts - 1f);
                Vector3 a = Vector3.Lerp(tip, mid, u), b = Vector3.Lerp(mid, end, u);
                Vector3 p = Vector3.Lerp(a, b, u);
                p += side * (Mathf.Sin(u * 18f + _t * 55f) * vib * Mathf.Sin(u * Mathf.PI));
                _pts[i] = p;
            }
            _line.SetPositions(_pts);
            Color c = Color.Lerp(new Color(0.92f, 0.97f, 1f, 1f), new Color(1f, 0.3f, 0.28f, 1f), Mathf.InverseLerp(0.7f, 1f, _tension));
            _line.startColor = c; _line.endColor = c;
            _line.widthMultiplier = lineWidth * (1f + _tension * 0.4f);
        }

        void UpdateFraming(float dt)
        {
            bool want = frameCameraWhileFighting && FramingAllowed && (_phase == Phase.Fighting || _phase == Phase.Landing);
            _frameW = Mathf.MoveTowards(_frameW, want ? 1f : 0f, dt * 1.6f);
            if (_frameW <= 0f) { CameraShake.SetFraming(Vector3.zero, Vector3.zero, 0f); return; }
            var cam = Camera.main;
            Vector3 boat = transform.position + Vector3.up * 1.2f;
            Vector3 focus = Vector3.Lerp(boat, _hook, 0.5f);
            Vector3 right = transform.right; right.y = 0f; right.Normalize();
            float sideSign = 1f;
            if (cam != null) sideSign = Vector3.Dot(cam.transform.position - transform.position, right) >= 0f ? 1f : -1f;
            Vector3 back = -transform.forward; back.y = 0f; back.Normalize();
            Vector3 camPos = focus + right * (sideSign * framingDistance) + back * (framingDistance * 0.35f) + Vector3.up * 2.8f;
            float w = _frameW * _frameW * (3f - 2f * _frameW);
            CameraShake.SetFraming(camPos, focus, w);
        }

        // ------------------------------------------------------------------ helpers
        RodDeform ActiveRod()
        {
            if (_gear != RigGear.Rod) return null;
            if (_bendPro != null && _rodPro != null && _rodPro.gameObject.activeInHierarchy && (_pro || _rodBasic == null || !_rodBasic.gameObject.activeInHierarchy)) return _bendPro;
            if (_bendBasic != null && _rodBasic != null && _rodBasic.gameObject.activeInHierarchy) return _bendBasic;
            return _bendPro;
        }

        Vector3 TipWorld()
        {
            if (_gear == RigGear.Handline)
            {
                Vector3 hand = _sortPoint != null ? _sortPoint.position + transform.right * 0.45f + Vector3.up * 0.9f
                                                  : transform.position + Vector3.up * 1.4f;
                Vector3 toHook = _hook - hand; toHook.y = 0f;
                return hand - toHook.normalized * (_handPulse * 0.18f);
            }
            var r = ActiveRod();
            return r != null ? r.TipWorld : transform.position + Vector3.up * 2f;
        }

        void Splash(Vector3 p, float scale)
        {
            p.y = WaterSurface.SampleHeight(p);
            VfxLibrary.Play(VfxId.Splash, p, scale);
        }

        void ClearFish()
        {
            if (_fish != null) Destroy(_fish);
            _fish = null; _fishTail = null;
        }

        // ------------------------------------------------------------------ rod mesh bend (CPU, no GC)
        sealed class RodDeform
        {
            readonly Transform _t; readonly Mesh _mesh, _orig; readonly MeshFilter _mf;
            readonly Vector3[] _base, _work; readonly Vector3 _axis; readonly float _len;
            Vector3 _tipLocal; float _last = -1f;

            public Vector3 TipWorld => _t.TransformPoint(_tipLocal);

            RodDeform(Transform t, MeshFilter mf, Mesh orig)
            {
                _t = t; _mf = mf; _orig = orig;
                _mesh = Object.Instantiate(orig); _mesh.name = orig.name + "_bend"; _mesh.MarkDynamic();
                _mf.sharedMesh = _mesh;
                _base = _mesh.vertices; _work = new Vector3[_base.Length];
                Vector3 far = Vector3.zero;
                for (int i = 0; i < _base.Length; i++) if (_base[i].sqrMagnitude > far.sqrMagnitude) far = _base[i];
                _len = Mathf.Max(0.01f, far.magnitude); _axis = far / _len; _tipLocal = far;
                var b = _mesh.bounds; b.Expand(_len); _mesh.bounds = b;
            }

            public static RodDeform Create(Transform rod)
            {
                if (rod == null) return null;
                var mf = rod.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return null;
                return new RodDeform(rod, mf, mf.sharedMesh);
            }

            /// <summary>bend = 0..~0.4 of rod length; the rod curves toward target (the line), tip moves most.</summary>
            public void Apply(float bend, Vector3 targetWorld)
            {
                if (Mathf.Abs(bend - _last) < 0.002f && bend == 0f) return;
                _last = bend;
                Vector3 dir = _t.InverseTransformPoint(targetWorld) - _tipLocal;
                dir -= _axis * Vector3.Dot(dir, _axis);
                if (dir.sqrMagnitude < 1e-6f) dir = _t.InverseTransformDirection(Vector3.down) - _axis * Vector3.Dot(_t.InverseTransformDirection(Vector3.down), _axis);
                dir.Normalize();
                float amp = bend * _len;
                for (int i = 0; i < _base.Length; i++)
                {
                    Vector3 v = _base[i];
                    float s = Mathf.Clamp01(Vector3.Dot(v, _axis) / _len);
                    float off = amp * s * s;
                    _work[i] = v + dir * off - _axis * (off * off / (2f * _len));
                }
                float o2 = amp;
                _tipLocal = _axis * _len + dir * o2 - _axis * (o2 * o2 / (2f * _len));
                _mesh.SetVertices(_work);
            }

            public void Restore() { if (_mf != null && _orig != null) _mf.sharedMesh = _orig; if (_mesh != null) Object.Destroy(_mesh); }
        }
    }
}
