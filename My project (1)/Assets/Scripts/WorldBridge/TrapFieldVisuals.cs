// 3D side of the bubu (Docs/08 bagian 13.3) in CoralReefScene: signs of the hidden fish groups (bubbles),
// drifting plankton that shows today's current, the bubu on the seabed with a rope to a floating buoy
// (owner name board when tagged), a murky scent trail drifting downstream, and lower / haul animations.
// Spawns itself whenever CoralReefScene loads and only reads GameState (no gameplay changes here).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DermagaLestari.World;

namespace DermagaLestari
{
    public class TrapFieldVisuals : MonoBehaviour
    {
        public static TrapFieldVisuals Active { get; private set; }

        class TrapVis
        {
            public string id;
            public Transform trap, buoy;
            public LineRenderer rope;
            public ParticleSystem scent;
            public float seabedY;
            public Vector3 xz;     // trap position on the seabed (y = 0)
            public float anim;     // 0..1 progress of lowering (or rising when hauled)
            public bool rising;
        }

        readonly Dictionary<string, TrapVis> _vis = new Dictionary<string, TrapVis>();
        readonly List<TrapVis> _leaving = new List<TrapVis>();
        readonly List<string> _tmpIds = new List<string>();
        ParticleSystem _current;
        Transform _boat;
        SpeciesPrefabRegistry _registry;
        List<TrapSchool> _schools;
        Vector2 _dir;
        int _schoolsDay = -1;
        float _signTimer;
        int _signIdx;
        bool _firstSync = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "CoralReefScene" || Active != null) return;
            var go = new GameObject("[TrapField]");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<TrapFieldVisuals>();
        }

        void Awake() { Active = this; }
        void OnDestroy() { if (Active == this) Active = null; }
        void OnEnable() { GameEvents.StateChanged += Sync; }
        void OnDisable() { GameEvents.StateChanged -= Sync; }

        void Start()
        {
            _registry = Resources.Load<SpeciesPrefabRegistry>("Data/SpeciesPrefabRegistry");
            var mover = FindAnyObjectByType<BoatMovementAndScouting>();
            _boat = mover != null ? mover.transform : null;
            Sync();
        }

        GameState State => GameManager.Instance != null ? GameManager.Instance.State : null;

        void EnsureDay()
        {
            var s = State;
            if (s == null || s.day == _schoolsDay) return;
            _schoolsDay = s.day;
            _schools = TrapLogic.Schools(s.day, TrapLogic.MapId);
            _dir = TrapLogic.CurrentDir(s.day, TrapLogic.MapId);
            BuildCurrentParticles();
        }

        public Vector2 CurrentDir { get { EnsureDay(); return _dir; } }

        // ------------------------------------------------------------------ sync traps with GameState
        void Sync()
        {
            var s = State;
            if (s == null) return;
            EnsureDay();

            _tmpIds.Clear();
            foreach (var t in s.traps)
            {
                if (t.mapId != TrapLogic.MapId) continue;
                _tmpIds.Add(t.id);
                if (!_vis.ContainsKey(t.id)) _vis[t.id] = Spawn(t, !_firstSync);
            }
            // traps that disappeared from the state were hauled / seized: rise and remove
            var gone = new List<string>();
            foreach (var kv in _vis) if (!_tmpIds.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone)
            {
                var v = _vis[id];
                _vis.Remove(id);
                v.rising = true; v.anim = 0f;
                if (v.scent != null) v.scent.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                _leaving.Add(v);
            }
            _firstSync = false;
        }

        TrapVis Spawn(TrapState t, bool animateDrop)
        {
            var v = new TrapVis { id = t.id };
            var pos = new Vector3(t.x, 0f, t.z);
            v.xz = pos;
            v.seabedY = SeabedY(pos);

            GameObject trapGo = _registry != null && _registry.trapPrefab != null ? Instantiate(_registry.trapPrefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            trapGo.name = "Bubu_" + t.id;
            trapGo.transform.SetParent(transform, true);
            foreach (var c in trapGo.GetComponentsInChildren<Collider>()) Destroy(c);
            // the teammate's bubu mesh carries its own small float + rope (submeshes 1, 2); on the seabed that gave a
            // second, sunken float. Draw only the trap body (submesh 0); the game adds the surface buoy and rope.
            foreach (var r in trapGo.GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterials.Length > 1) r.sharedMaterials = new[] { r.sharedMaterials[0] };
            v.trap = trapGo.transform;
            v.trap.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            GameObject buoyGo = _registry != null && _registry.buoyPrefab != null ? Instantiate(_registry.buoyPrefab) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            buoyGo.name = "PelampungBubu_" + t.id;
            buoyGo.transform.SetParent(transform, true);
            foreach (var c in buoyGo.GetComponentsInChildren<Collider>()) Destroy(c);
            buoyGo.transform.localScale = Vector3.one * 0.55f;
            buoyGo.transform.position = new Vector3(t.x, 0f, t.z) + new Vector3(_dir.x, 0f, _dir.y) * 0.6f; // tilted downstream
            var fl = buoyGo.AddComponent<WaveFloater>();
            fl.halfLength = 0.2f; fl.halfWidth = 0.2f; fl.draft = 0.15f; fl.tiltAmount = 1f;
            if (t.tagged) AddNameBoard(buoyGo.transform, _registry, new Color(0.97f, 0.95f, 0.88f));
            v.buoy = buoyGo.transform;

            var rgo = new GameObject("TaliBubu");
            rgo.transform.SetParent(transform, false);
            v.rope = rgo.AddComponent<LineRenderer>();
            v.rope.positionCount = 2;
            v.rope.widthMultiplier = 0.025f;
            v.rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.rope.receiveShadows = false;
            if (FishingRig.Active != null && FishingRig.Active.lineMaterial != null) v.rope.sharedMaterial = FishingRig.Active.lineMaterial;
            v.rope.startColor = v.rope.endColor = new Color(0.85f, 0.75f, 0.45f);

            if (!string.IsNullOrEmpty(t.baitId) && TrapLogic.SoakHours(State, t) < 10f)
                v.scent = BuildScent(new Vector3(t.x, v.seabedY + 0.6f, t.z));

            v.anim = animateDrop ? 0f : 1f;
            if (animateDrop) VfxLibrary.Play(VfxId.Splash, new Vector3(t.x, 0.05f, t.z), 0.8f);
            Animate(v, 0f);
            return v;
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static MaterialPropertyBlock _tagBlock;

        /// <summary>Owner name board on a bubu buoy: the Prop_BuoyTag model from Environment_Corals_Trash.blend (pole + board),
        /// its board tinted per owner (white = player, orange = other fishermen). Shared with RivalTraps.</summary>
        public static void AddNameBoard(Transform buoy, SpeciesPrefabRegistry registry, Color tint)
        {
            if (registry == null || registry.buoyTagPrefab == null) return;
            var tag = Instantiate(registry.buoyTagPrefab, buoy, false);
            tag.name = "PapanNamaPemilik";
            foreach (var c in tag.GetComponentsInChildren<Collider>()) Destroy(c);
            if (_tagBlock == null) _tagBlock = new MaterialPropertyBlock();
            _tagBlock.SetColor(BaseColorId, tint);
            foreach (var r in tag.GetComponentsInChildren<Renderer>())
                if (r.name.StartsWith("BuoyTag_Board")) r.SetPropertyBlock(_tagBlock);
        }

        static float SeabedY(Vector3 pos)
        {
            var hits = Physics.RaycastAll(new Vector3(pos.x, 30f, pos.z), Vector3.down, 80f);
            float best = float.MinValue;
            foreach (var h in hits)
                if (h.collider != null && h.collider.name.StartsWith("Seabed") && h.point.y > best) best = h.point.y;
            return best > float.MinValue ? Mathf.Min(best, -0.6f) : -3f;
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            var s = State;
            if (s == null) return;
            EnsureDay();
            float dt = Time.deltaTime;

            foreach (var kv in _vis) Animate(kv.Value, dt);
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                var v = _leaving[i];
                Animate(v, dt);
                if (v.anim >= 1f)
                {
                    VfxLibrary.Play(VfxId.Splash, new Vector3(v.xz.x, 0.05f, v.xz.z), 0.9f);
                    if (v.trap != null) Destroy(v.trap.gameObject);
                    if (v.buoy != null) Destroy(v.buoy.gameObject);
                    if (v.rope != null) Destroy(v.rope.gameObject);
                    if (v.scent != null) Destroy(v.scent.gameObject, 8f);
                    _leaving.RemoveAt(i);
                }
            }

            // signs of the hidden groups: bubbles that pop up around each group in turn
            _signTimer -= dt;
            if (_signTimer <= 0f && _schools != null && _schools.Count > 0)
            {
                _signTimer = 0.9f + Random.value * 0.6f;
                var sc = _schools[_signIdx % _schools.Count];
                // the groups drift with the tide hour by hour, so their bubbles drift with them
                var shift = TrapLogic.SchoolPosAt(sc, _dir, s.day * 24f + s.ClockHour) - sc.pos;
                var p = sc.signs[(_signIdx / _schools.Count) % sc.signs.Length] + shift + Random.insideUnitCircle * 0.8f;
                VfxLibrary.Play(VfxId.Bubbles, new Vector3(p.x, -0.6f, p.y), 0.9f);
                _signIdx++;
            }

            if (_current != null && _boat != null)
                _current.transform.position = new Vector3(_boat.position.x, 0.08f, _boat.position.z);
        }

        void Animate(TrapVis v, float dt)
        {
            if (v.trap == null) return;
            if (v.anim < 1f) v.anim = Mathf.Min(1f, v.anim + dt / (v.rising ? 1.6f : 2.2f));
            float k = Mathf.SmoothStep(0f, 1f, v.anim);
            float y = v.rising ? Mathf.Lerp(v.seabedY + 0.05f, 0.2f, k) : Mathf.Lerp(0.2f, v.seabedY + 0.05f, k);
            v.trap.position = new Vector3(v.xz.x, y, v.xz.z);
            if (v.rope != null)
            {
                v.rope.SetPosition(0, v.trap.position + Vector3.up * 0.35f);
                v.rope.SetPosition(1, v.buoy != null ? v.buoy.position : v.trap.position + Vector3.up * 3f);
            }
        }

        // ------------------------------------------------------------------ particles
        ParticleSystem NewParticles(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (VfxLibrary.Active != null) r.sharedMaterial = VfxLibrary.Active.particleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            return ps;
        }

        void BuildCurrentParticles()
        {
            if (_current != null) Destroy(_current.gameObject);
            _current = NewParticles("ArusPlankton", Vector3.zero);
            var main = _current.main;
            main.startLifetime = 9f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new Color(1f, 1f, 0.95f, 0.55f);
            main.maxParticles = 260;
            var em = _current.emission; em.rateOverTime = 26f;
            var shape = _current.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34f, 0.1f, 34f);
            var vel = _current.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(_dir.x * 0.9f); vel.y = new ParticleSystem.MinMaxCurve(0f); vel.z = new ParticleSystem.MinMaxCurve(_dir.y * 0.9f);
            var col = _current.colorOverLifetime; col.enabled = true;
            col.color = Fade(new Color(1f, 1f, 0.95f));
            _current.Play();
        }

        ParticleSystem BuildScent(Vector3 pos)
        {
            var ps = NewParticles("JejakBau", pos);
            var main = ps.main;
            main.startLifetime = 16f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startColor = new Color(0.62f, 0.55f, 0.36f, 0.22f);
            main.maxParticles = 60;
            var em = ps.emission; em.rateOverTime = 3f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.4f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(_dir.x * 1.1f); vel.y = new ParticleSystem.MinMaxCurve(0.12f); vel.z = new ParticleSystem.MinMaxCurve(_dir.y * 1.1f);
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.2f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(new Color(0.62f, 0.55f, 0.36f));
            ps.Play();
            return ps;
        }

        static Gradient Fade(Color c)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return g;
        }
    }
}
