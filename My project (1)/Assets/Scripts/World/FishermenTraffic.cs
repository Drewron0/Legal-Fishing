using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// Other fishermen at sea (ambient life instead of an omnipresent police boat). Each scene has a "crowd" level
    /// (busy harbour, medium reef, quiet open sea); the number of boats also follows the hour (busy at dawn and
    /// late afternoon, few at night). Boats do something readable: memancing (anchored, rod line in the water, a fish
    /// jumps now and then), menjaring (drifting slowly while the net goes out), berlayar (moving to another spot) and
    /// pulang (heading out of the area). Visual only; gameplay may read <see cref="BoatsNear"/> (e.g. witnesses).
    /// Hooks: <c>FishermenTraffic.SetHour(float)</c> (WorldVisualBridge), <c>FishermenTraffic.Active.Crowd01</c>.
    /// </summary>
    public class FishermenTraffic : MonoBehaviour
    {
        public static FishermenTraffic Active { get; private set; }

        [Header("Assigned by DLSceneBuilder")]
        public GameObject[] boatPrefabs;
        public Material lineMaterial;
        [Tooltip("Fishing grounds in this scene (XZ used).")]
        public Vector3[] spots = new Vector3[0];
        [Tooltip("Where boats come from / go home to (outside the play area).")]
        public Vector3 offstagePoint = new Vector3(0f, 0f, 160f);

        [Header("Busyness")]
        public int maxBoats = 4;
        [Range(0f, 1f)] public float crowd = 0.6f;
        public float reconsiderEvery = 25f;
        public float speed = 3.2f;

        static float _hour = 7f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _hour = 7f; Active = null; } // play mode runs without domain reload
        /// <summary>Game clock (hour 0..24). Set by WorldVisualBridge whenever the state changes.</summary>
        public static void SetHour(float hour) => _hour = Mathf.Repeat(hour, 24f);

        public float Crowd01 => crowd * HourFactor(_hour);

        enum Act { Memancing, Menjaring, Berlayar, Pulang }

        sealed class Npc
        {
            public GameObject go; public Transform t; public Act act; public float timer;
            public int spot; public Vector3 target; public Transform rodTip, netPoint; public LineRenderer line;
            public Vector3 lineEnd; public float jumpCd;
        }

        readonly List<Npc> _boats = new List<Npc>();
        readonly bool[] _spotTaken = new bool[16];
        float _reconsider;

        void OnEnable() { Active = this; }
        void OnDisable() { if (Active == this) Active = null; }

        void Start()
        {
            int n = TargetCount();
            for (int i = 0; i < n; i++) Spawn(true);
            _reconsider = reconsiderEvery;
        }

        static float HourFactor(float h)
        {
            if (h < 4f || h >= 21f) return 0.25f;     // night: a few lamp boats
            if (h < 8.5f) return 1f;                  // dawn: everyone goes out
            if (h < 15f) return 0.7f;
            if (h < 18.5f) return 0.9f;               // afternoon trip
            return 0.45f;
        }

        int TargetCount() => Mathf.Clamp(Mathf.RoundToInt(maxBoats * crowd * HourFactor(_hour)), spots.Length > 0 ? 1 : 0, Mathf.Min(maxBoats, spots.Length));

        /// <summary>The nearest fishermen boat within radius of a point (collisions), or null.</summary>
        public Transform NearestBoat(Vector3 p, float radius)
        {
            Transform best = null; float b2 = radius * radius;
            foreach (var b in _boats)
            {
                if (b.t == null) continue;
                Vector3 d = b.t.position - p; d.y = 0f;
                if (d.sqrMagnitude < b2) { b2 = d.sqrMagnitude; best = b.t; }
            }
            return best;
        }

        /// <summary>How many fishermen boats are within radius of a point (witnesses for gameplay).</summary>
        public int BoatsNear(Vector3 p, float radius)
        {
            int c = 0; float r2 = radius * radius;
            foreach (var b in _boats) { Vector3 d = b.t.position - p; d.y = 0f; if (d.sqrMagnitude <= r2) c++; }
            return c;
        }

        // ------------------------------------------------------------------ spawning
        void Spawn(bool atSpot)
        {
            if (boatPrefabs == null || boatPrefabs.Length == 0) return;
            int spot = FreeSpot();
            if (spot < 0) return;
            var prefab = boatPrefabs[Random.Range(0, boatPrefabs.Length)];
            Vector3 at = atSpot ? Jitter(spots[spot]) : offstagePoint;
            var go = Instantiate(prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            go.name = "Nelayan_" + prefab.name.Replace("Boat_", "") + "_" + _boats.Count;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var f = go.AddComponent<WaveFloater>();
            f.halfLength = 2.6f; f.halfWidth = 0.9f; f.draft = 0.05f; f.idleBob = 0.05f;
            var npc = new Npc { go = go, t = go.transform, spot = spot, jumpCd = Random.Range(8f, 20f) };
            foreach (var tr in go.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name.EndsWith("Perahu_RodTip")) npc.rodTip = tr;
                else if (tr.name.EndsWith("Perahu_NetPoint")) npc.netPoint = tr;
            }
            if (npc.rodTip != null || npc.netPoint != null)
            {
                var lgo = new GameObject("Line");
                lgo.transform.SetParent(go.transform, false);
                npc.line = lgo.AddComponent<LineRenderer>();
                npc.line.positionCount = 2; npc.line.useWorldSpace = true; npc.line.widthMultiplier = npc.netPoint != null ? 0.03f : 0.012f;
                npc.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; npc.line.receiveShadows = false;
                if (lineMaterial != null) npc.line.sharedMaterial = lineMaterial;
                npc.line.startColor = npc.line.endColor = npc.netPoint != null ? new Color(0.95f, 0.6f, 0.2f) : new Color(0.92f, 0.95f, 1f);
                npc.line.enabled = false;
            }
            _spotTaken[spot] = true;
            _boats.Add(npc);
            if (atSpot) StartActivity(npc);
            else { npc.act = Act.Berlayar; npc.target = Jitter(spots[spot]); }
        }

        int FreeSpot()
        {
            int n = Mathf.Min(spots.Length, _spotTaken.Length), start = Random.Range(0, Mathf.Max(1, n));
            for (int k = 0; k < n; k++) { int i = (start + k) % n; if (!_spotTaken[i]) return i; }
            return -1;
        }

        Vector3 Jitter(Vector3 p) => p + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));

        void StartActivity(Npc b)
        {
            b.act = b.netPoint != null ? Act.Menjaring : Act.Memancing;
            b.timer = Random.Range(45f, 120f);
            Vector3 side = b.t.right * (b.act == Act.Menjaring ? -1f : 1f);
            b.lineEnd = b.t.position + side * (b.act == Act.Menjaring ? 4f : 5f) - b.t.forward * 1.5f;
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            float dt = Time.deltaTime;
            _reconsider -= dt;
            if (_reconsider <= 0f)
            {
                _reconsider = reconsiderEvery;
                int want = TargetCount(), active = 0;
                foreach (var b in _boats) if (b.act != Act.Pulang) active++;
                if (active < want) Spawn(false);
                else if (active > want) foreach (var b in _boats) if (b.act != Act.Pulang) { SendHome(b); break; }
            }

            for (int i = _boats.Count - 1; i >= 0; i--)
            {
                var b = _boats[i];
                switch (b.act)
                {
                    case Act.Memancing:
                    case Act.Menjaring:
                        b.timer -= dt;
                        if (b.act == Act.Menjaring) b.t.position += -b.t.forward * (0.15f * dt);   // drifting while the net goes out
                        UpdateLine(b);
                        b.jumpCd -= dt;
                        if (b.jumpCd <= 0f)
                        {
                            b.jumpCd = Random.Range(10f, 25f);
                            Vector3 p = b.lineEnd; p.y = WaterSurface.SampleHeight(p);
                            VfxLibrary.Play(b.act == Act.Memancing ? VfxId.FishJump : VfxId.Splash, p, 0.6f);
                        }
                        if (b.timer <= 0f)
                        {
                            if (b.line != null) b.line.enabled = false;
                            if (Random.value < 0.35f) SendHome(b);
                            else MoveToNewSpot(b);
                        }
                        break;
                    case Act.Berlayar:
                        if (Steer(b, b.target, dt)) StartActivity(b);
                        break;
                    case Act.Pulang:
                        if (Steer(b, offstagePoint, dt)) { Destroy(b.go); _boats.RemoveAt(i); }
                        break;
                }
            }
        }

        void UpdateLine(Npc b)
        {
            if (b.line == null) return;
            Transform from = b.act == Act.Menjaring ? b.netPoint : b.rodTip;
            if (from == null) { b.line.enabled = false; return; }
            b.line.enabled = true;
            Vector3 end = b.lineEnd; end.y = WaterSurface.SampleHeight(end);
            b.line.SetPosition(0, from.position);
            b.line.SetPosition(1, end);
        }

        void MoveToNewSpot(Npc b)
        {
            _spotTaken[b.spot] = false;
            int s = FreeSpot();
            if (s < 0) { SendHome(b); return; }
            b.spot = s; _spotTaken[s] = true;
            b.act = Act.Berlayar; b.target = Jitter(spots[s]);
        }

        void SendHome(Npc b)
        {
            if (b.spot >= 0 && b.spot < _spotTaken.Length) _spotTaken[b.spot] = false;
            b.spot = -1; b.act = Act.Pulang;
            if (b.line != null) b.line.enabled = false;
        }

        bool Steer(Npc b, Vector3 goal, float dt)
        {
            Vector3 p = b.t.position, to = goal - p; to.y = 0f;
            if (to.magnitude < 2.5f) return true;
            float yaw = Mathf.MoveTowardsAngle(b.t.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 40f * dt);
            var e = b.t.eulerAngles; e.y = yaw; b.t.eulerAngles = e;
            b.t.position = p + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (speed * dt);
            return false;
        }
    }
}
