using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// PSDKP patrol boat: loops waypoints (XZ + yaw; pair with WaveFloater for Y/pitch/roll), blinks the
    /// red/blue light bar (runtime clones of M_LightRed / M_LightBlue), and draws its detection ring on the water.
    /// Hooks for gameplay: <see cref="Position"/>, <see cref="detectionRadius"/>, <see cref="IsInRange"/>,
    /// <see cref="SetPatrolling"/>, <see cref="SetLightsOn"/>, <see cref="ShowRadius"/>.
    /// </summary>
    public class PatrolBoatMover : MonoBehaviour
    {
        [Tooltip("World-space waypoints (Y ignored). Looped in order.")]
        public Vector3[] waypoints = new Vector3[0];
        public float speed = 4f;
        public float turnSpeed = 35f;
        public float arriveDistance = 3f;
        public bool patrolling = true;

        [Header("Detection")]
        public float detectionRadius = 25f;
        public bool showRadius = true;
        public Material ringMaterial;
        public Color ringColor = new Color(1f, 0.35f, 0.2f, 0.55f);

        [Header("Light bar")]
        public bool lightsOn = true;
        public float blinkHz = 1.6f;
        public Light redLight, blueLight;

        [Header("Periodic visits (patrol is not omnipresent)")]
        [Tooltip("Start hidden outside the area, come in now and then, patrol a while, leave again.")]
        public bool periodicVisits = false;
        [Tooltip("Where the boat waits / enters from (outside the playable area, in the fog).")]
        public Vector3 offstagePoint = new Vector3(0f, 0f, 220f);
        public Vector2 firstVisitDelay = new Vector2(75f, 140f);
        public Vector2 awayTime = new Vector2(110f, 220f);
        public Vector2 visitTime = new Vector2(55f, 95f);

        enum Visit { Present, Away, Arriving, Leaving }
        Visit _visit = Visit.Present;
        float _visitTimer;
        bool _summoned; Vector3 _summonPoint;
        Renderer[] _renderers;
        static float _pressure;   // 0..1, e.g. suspicion: more pressure = shorter gaps between visits
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _pressure = 0f; } // play mode runs without domain reload

        /// <summary>True while the boat is in the area (visible, can detect). False while away in the fog.</summary>
        public bool IsPresent => _visit != Visit.Away;

        /// <summary>0..1 enforcement pressure (e.g. suspicion / 100). Shortens the time between visits up to 60%.</summary>
        public static void SetPressure01(float p) => _pressure = Mathf.Clamp01(p);

        /// <summary>Call the patrol to a spot now (bomb blast heard, story event, radio report). It arrives from offstage
        /// if away, circles the spot for a visit, then leaves as usual.</summary>
        public void Summon(Vector3 worldPoint)
        {
            _summoned = true; _summonPoint = worldPoint;
            if (_visit == Visit.Away || _visit == Visit.Leaving) BeginArrival();
            else _visitTimer = Mathf.Max(_visitTimer, visitTime.y);
        }

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        int _wp;
        Material _red, _blue; Color _redBase, _blueBase;
        LineRenderer _ring;
        const int RingSegments = 64;
        readonly Vector3[] _ringPts = new Vector3[RingSegments];
        float _ringRadiusBuilt = -1f;

        public Vector3 Position => transform.position;
        public int CurrentWaypoint => _wp;

        public bool IsInRange(Vector3 worldPos)
        {
            if (!IsPresent) return false;
            Vector3 d = worldPos - transform.position; d.y = 0f;
            return d.sqrMagnitude <= detectionRadius * detectionRadius;
        }

        public void SetPatrolling(bool on) => patrolling = on;
        public void SetLightsOn(bool on) { lightsOn = on; if (!on) SetBar(0f, 0f); }
        public void ShowRadius(bool on) { showRadius = on; if (_ring != null) _ring.enabled = on; }

        void Awake()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (mats[i].name == "M_LightRed") { if (_red == null) { _red = new Material(mats[i]); _redBase = mats[i].GetColor(EmissionId); } mats[i] = _red; changed = true; }
                    else if (mats[i].name == "M_LightBlue") { if (_blue == null) { _blue = new Material(mats[i]); _blueBase = mats[i].GetColor(EmissionId); } mats[i] = _blue; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }
            BuildRing();
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        void Start()
        {
            if (!periodicVisits) return;
            GoOffstage();
            _visitTimer = Random.Range(firstVisitDelay.x, firstVisitDelay.y);   // nobody is waiting for you when you arrive
        }

        void GoOffstage()
        {
            _visit = Visit.Away;
            transform.position = new Vector3(offstagePoint.x, transform.position.y, offstagePoint.z);
            SetVisible(false);
        }

        void BeginArrival()
        {
            if (_visit == Visit.Away) transform.position = new Vector3(offstagePoint.x, transform.position.y, offstagePoint.z);
            _visit = Visit.Arriving;
            SetVisible(true);
        }

        void SetVisible(bool on)
        {
            if (_renderers != null) foreach (var r in _renderers) if (r != null) r.enabled = on;
            if (!on) { if (redLight != null) redLight.enabled = false; if (blueLight != null) blueLight.enabled = false; }
            if (_ring != null) _ring.enabled = on && showRadius;
        }

        /// <summary>Visit state machine. Returns false while away (nothing else to update).</summary>
        bool UpdateVisits(float dt)
        {
            if (!periodicVisits) return true;
            switch (_visit)
            {
                case Visit.Away:
                    _visitTimer -= dt * (1f + _pressure * 1.5f);
                    if (_visitTimer <= 0f) BeginArrival();
                    return false;
                case Visit.Arriving:
                {
                    Vector3 goal = _summoned ? _summonPoint : (waypoints.Length > 0 ? waypoints[_wp] : Vector3.zero);
                    if (SteerTo(goal, dt, 1.6f)) { _visit = Visit.Present; _visitTimer = Random.Range(visitTime.x, visitTime.y); }
                    return true;
                }
                case Visit.Leaving:
                    if (SteerTo(offstagePoint, dt, 1.6f)) { GoOffstage(); _summoned = false; _visitTimer = Random.Range(awayTime.x, awayTime.y); }
                    return true;
                default:
                    _visitTimer -= dt;
                    if (_visitTimer <= 0f) _visit = Visit.Leaving;
                    return true;
            }
        }

        /// <summary>Move toward goal on XZ; true when arrived.</summary>
        bool SteerTo(Vector3 goal, float dt, float speedMul)
        {
            Vector3 p = transform.position;
            Vector3 to = goal - p; to.y = 0f;
            if (to.magnitude < arriveDistance * 2f) return true;
            float targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, targetYaw, turnSpeed * 1.5f * dt);
            var e = transform.eulerAngles; e.y = yaw; transform.eulerAngles = e;
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            transform.position = p + fwd * (speed * speedMul * dt);
            return false;
        }

        void OnDestroy()
        {
            if (_red != null) Destroy(_red);
            if (_blue != null) Destroy(_blue);
            if (_ring != null) Destroy(_ring.gameObject);
        }

        void BuildRing()
        {
            if (ringMaterial == null) return;
            var go = new GameObject(name + "_DetectionRing");
            _ring = go.AddComponent<LineRenderer>();
            _ring.sharedMaterial = ringMaterial;
            _ring.loop = true;
            _ring.useWorldSpace = false;
            _ring.positionCount = RingSegments;
            _ring.widthMultiplier = 0.35f;
            _ring.startColor = _ring.endColor = ringColor;
            _ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ring.receiveShadows = false;
            _ring.alignment = LineAlignment.TransformZ;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _ring.enabled = showRadius;
        }

        void UpdateRingShape()
        {
            _ringRadiusBuilt = detectionRadius;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = i / (float)RingSegments * Mathf.PI * 2f;
                _ringPts[i] = new Vector3(Mathf.Cos(a) * detectionRadius, Mathf.Sin(a) * detectionRadius, 0f);
            }
            _ring.SetPositions(_ringPts);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!UpdateVisits(dt)) return;   // away in the fog: invisible, cannot detect anyone
            bool cruising = !periodicVisits || _visit == Visit.Present;
            if (cruising && _summoned && periodicVisits)
            {
                // circle the summoned spot (12 m radius) instead of the normal route
                float a = Time.time * 0.25f;
                SteerTo(_summonPoint + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 12f, dt, 0.8f);
            }
            else if (cruising && patrolling && waypoints.Length > 0)
            {
                Vector3 p = transform.position;
                Vector3 target = waypoints[_wp];
                Vector3 to = target - p; to.y = 0f;
                if (to.magnitude < arriveDistance) { _wp = (_wp + 1) % waypoints.Length; }
                else
                {
                    float targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, targetYaw, turnSpeed * dt);
                    var e = transform.eulerAngles; e.y = yaw;
                    transform.eulerAngles = e;
                    Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                    // slow down in tight turns
                    float align = Mathf.Clamp01(Vector3.Dot(fwd, to.normalized) * 0.5f + 0.5f);
                    p += fwd * speed * Mathf.Lerp(0.35f, 1f, align) * dt;
                    transform.position = p;
                }
            }

            if (lightsOn)
            {
                float ph = Time.time * blinkHz * Mathf.PI * 2f;
                float r = Mathf.Sin(ph) > 0f ? 1f : 0.05f;
                float b = Mathf.Sin(ph) > 0f ? 0.05f : 1f;
                SetBar(r, b);
            }

            if (_ring != null && showRadius)
            {
                if (!Mathf.Approximately(_ringRadiusBuilt, detectionRadius)) UpdateRingShape();
                Vector3 c = transform.position;
                c.y = WaterSurface.Active != null ? WaterSurface.Active.WaterLevel + 0.15f : 0.15f;
                _ring.transform.position = c;
            }
        }

        void SetBar(float r, float b)
        {
            if (_red != null) _red.SetColor(EmissionId, _redBase * (r * 2f));
            if (_blue != null) _blue.SetColor(EmissionId, _blueBase * (b * 2f));
            if (redLight != null) { redLight.enabled = r > 0.5f; }
            if (blueLight != null) { blueLight.enabled = b > 0.5f; }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.8f);
            for (int i = 0; i < waypoints.Length; i++)
                Gizmos.DrawLine(waypoints[i], waypoints[(i + 1) % waypoints.Length]);
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
