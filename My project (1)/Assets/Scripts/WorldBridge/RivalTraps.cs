// Other fishermen's bubu on the reef (user 2026-12-01: "kalau kena bubu lain gitu bubunya rusak kan harus ganti rugi").
// Each day a few buoys with an owner's name float over the sand patches of CoralReefScene. Running one over with the boat
// tears the bubu: GameManager.RegisterBoatCollision charges compensation, and the buoy stays wrecked for the rest of the day.
// Spawns itself whenever CoralReefScene loads; positions come from the day number, so they are the same after a reload.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DermagaLestari.World;

namespace DermagaLestari
{
    public class RivalTraps : MonoBehaviour
    {
        public static RivalTraps Active { get; private set; }
        public static readonly string[] Owners = { "Pak Usman", "Bu Ani", "Pak Yusuf", "Pak Made", "Bu Rina" };

        sealed class Rival { public Vector3 pos; public string owner; public string key; public Transform buoy; public bool wrecked; }
        readonly List<Rival> _rivals = new List<Rival>();
        int _day = -1;
        SpeciesPrefabRegistry _registry;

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
            var go = new GameObject("[RivalTraps]");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<RivalTraps>();
        }

        void Awake() { Active = this; }
        void OnDestroy() { if (Active == this) Active = null; }

        void Start()
        {
            _registry = Resources.Load<SpeciesPrefabRegistry>("Data/SpeciesPrefabRegistry");
            Build();
        }

        void Update()
        {
            var s = GameManager.Instance != null ? GameManager.Instance.State : null;
            if (s != null && s.day != _day) Build();
        }

        void Build()
        {
            var s = GameManager.Instance != null ? GameManager.Instance.State : null;
            if (s == null) return;
            foreach (var r in _rivals) if (r.buoy != null) Destroy(r.buoy.gameObject);
            _rivals.Clear();
            _day = s.day;
            var rng = new System.Random(s.day * 4421 + 7);
            int n = 4 + rng.Next(0, 2);
            for (int i = 0; i < n; i++)
            {
                // sand patches of the reef between the drop-off and the open water, away from the spawn point
                var p = new Vector3(-26f + (float)rng.NextDouble() * 52f, 0f, -2f + (float)rng.NextDouble() * 40f);
                if (p.sqrMagnitude < 64f) p += p.normalized * 9f;
                var r = new Rival { pos = p, owner = Owners[(i + s.day) % Owners.Length], key = s.day + ":" + i };
                r.wrecked = s.damagedRivalTraps != null && s.damagedRivalTraps.Contains(r.key);
                r.buoy = MakeBuoy(r);
                _rivals.Add(r);
            }
        }

        Transform MakeBuoy(Rival r)
        {
            GameObject go = _registry != null && _registry.buoyPrefab != null ? Instantiate(_registry.buoyPrefab) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BubuNelayanLain_" + r.owner.Replace(" ", "");
            go.transform.SetParent(transform, true);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            go.transform.localScale = Vector3.one * 0.55f;
            go.transform.position = r.pos;
            var fl = go.AddComponent<WaveFloater>();
            fl.halfLength = 0.2f; fl.halfWidth = 0.2f; fl.draft = 0.15f; fl.tiltAmount = 1f;
            // owner flag: a small orange board, so these read as someone else's gear
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "BenderaPemilik";
            Destroy(board.GetComponent<Collider>());
            board.transform.SetParent(go.transform, false);
            board.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            board.transform.localScale = new Vector3(0.7f, 0.45f, 0.06f);
            var src = go.GetComponentInChildren<Renderer>();
            var br = board.GetComponent<Renderer>();
            if (src != null && src.sharedMaterial != null) br.sharedMaterial = src.sharedMaterial;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", new Color(0.95f, 0.45f, 0.12f));
            br.SetPropertyBlock(mpb);
            if (r.wrecked) Wreck(go.transform, false);
            return go.transform;
        }

        static void Wreck(Transform buoy, bool splash)
        {
            buoy.localRotation = Quaternion.Euler(70f, 0f, 25f); // knocked flat, half sunk
            var fl = buoy.GetComponent<WaveFloater>();
            if (fl != null) fl.draft = 0.45f;
            if (splash) VfxLibrary.Play(VfxId.Splash, buoy.position, 1.0f);
        }

        /// <summary>Owner of an intact rival bubu within radius of the boat (and marks it wrecked), or null.</summary>
        public string TryHit(Vector3 boatPos, float radius)
        {
            float r2 = radius * radius;
            foreach (var r in _rivals)
            {
                if (r.wrecked) continue;
                Vector3 d = r.pos - boatPos; d.y = 0f;
                if (d.sqrMagnitude > r2) continue;
                r.wrecked = true;
                var s = GameManager.Instance != null ? GameManager.Instance.State : null;
                if (s != null && !s.damagedRivalTraps.Contains(r.key)) s.damagedRivalTraps.Add(r.key);
                if (r.buoy != null) Wreck(r.buoy, true);
                return r.owner;
            }
            return null;
        }
    }
}
