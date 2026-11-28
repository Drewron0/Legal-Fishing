using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// Visualises reef/ecosystem health 0..1:
    ///  - corals bleach toward white (runtime clones of the M_Coral* materials — shared assets are never edited),
    ///  - water turns murky green below ~50 %,
    ///  - fish schools thin out, dolphins appear above <see cref="dolphinThreshold"/> (eco &gt; 75 % in the design doc).
    /// Hook: <c>SetHealth01(float)</c>. Gameplay owns the number; this only shows it.
    /// </summary>
    public class ReefHealthVisual : MonoBehaviour
    {
        public static ReefHealthVisual Active { get; private set; }

        [Tooltip("Roots whose renderers contain coral materials (M_Coral*). Empty = search the whole scene.")]
        public Transform[] coralRoots = new Transform[0];
        public FishSchool[] schools = new FishSchool[0];
        [Tooltip("Shown only when health > dolphinThreshold.")]
        public GameObject[] dolphins = new GameObject[0];
        [Range(0f, 1f)] public float dolphinThreshold = 0.75f;
        public Color bleachColor = new Color(0.93f, 0.92f, 0.88f);
        public Color murkShallow = new Color(0.45f, 0.6f, 0.35f);
        public Color murkDeep = new Color(0.12f, 0.22f, 0.16f);
        [Range(0f, 1f)] public float startHealth = 0.8f;
        [Tooltip("Seconds to blend to a new value.")]
        public float blendTime = 1.5f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        readonly List<Material> _clones = new List<Material>();
        readonly List<Color> _healthy = new List<Color>();
        float[] _schoolBaseDensity = new float[0];
        float _shown = -1f, _target;

        public float Health => _target;

        void Awake()
        {
            Active = this;
            BuildClones();
            _schoolBaseDensity = new float[schools.Length];
            for (int i = 0; i < schools.Length; i++) _schoolBaseDensity[i] = schools[i] != null ? schools[i].density : 1f;
            _target = startHealth;
        }

        void Start() { Apply(_target); _shown = _target; }

        void OnDestroy()
        {
            if (Active == this) Active = null;
            foreach (var m in _clones) if (m != null) Destroy(m);
        }

        void BuildClones()
        {
            var map = new Dictionary<Material, Material>();
            var renderers = new List<Renderer>();
            if (coralRoots.Length == 0) renderers.AddRange(FindObjectsByType<Renderer>(FindObjectsInactive.Include));
            else foreach (var r in coralRoots) if (r != null) renderers.AddRange(r.GetComponentsInChildren<Renderer>(true));

            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.name.StartsWith("M_Coral")) continue;
                    if (!map.TryGetValue(m, out var clone))
                    {
                        clone = new Material(m) { name = m.name + " (reef)" };
                        map[m] = clone; _clones.Add(clone); _healthy.Add(m.GetColor(BaseColorId));
                    }
                    mats[i] = clone; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <summary>Set ecosystem health 0..1 (blends over <see cref="blendTime"/>).</summary>
        public void SetHealth01(float health)
        {
            _target = Mathf.Clamp01(health);
            if (blendTime <= 0f) { Apply(_target); _shown = _target; }
        }

        void Update()
        {
            if (Mathf.Approximately(_shown, _target)) return;
            _shown = Mathf.MoveTowards(_shown, _target, Time.deltaTime / Mathf.Max(blendTime, 0.01f));
            Apply(_shown);
        }

        void Apply(float h)
        {
            // corals: healthy above 0.6, fully bleached at 0.1
            float bleach = Mathf.InverseLerp(0.6f, 0.1f, h);
            for (int i = 0; i < _clones.Count; i++)
                _clones[i].SetColor(BaseColorId, Color.Lerp(_healthy[i], bleachColor, bleach));

            // water: murk below 0.5
            if (WaterSurface.Active != null)
                WaterSurface.Active.SetMurk01(Mathf.InverseLerp(0.5f, 0.05f, h), murkShallow, murkDeep);

            // fish: 25 % at zero health, full at 0.7+
            float fishMul = Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(0f, 0.7f, h));
            for (int i = 0; i < schools.Length; i++)
                if (schools[i] != null) schools[i].SetDensity01(_schoolBaseDensity[i] * fishMul);

            bool dolphinsOn = h > dolphinThreshold;
            foreach (var d in dolphins) if (d != null && d.activeSelf != dolphinsOn) d.SetActive(dolphinsOn);
        }
    }
}
