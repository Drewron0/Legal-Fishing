using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// A school of one species wandering inside a local box. A moving anchor drifts through the box and every
    /// fish follows it with a personal offset, which reads as a school while costing one Tick per fish.
    /// Fish can be pre-placed as children (scene builder does this so edit-mode screenshots show them);
    /// missing ones are spawned from <see cref="fishPrefab"/> at Start.
    /// Hook: <c>SetDensity01(float)</c> shows 0..100 % of <see cref="maxCount"/> (no allocation).
    /// </summary>
    public class FishSchool : MonoBehaviour
    {
        public GameObject fishPrefab;
        [Range(1, 40)] public int maxCount = 10;
        [Tooltip("Uniform scale range = body length in metres (sizeCm / 100).")]
        public Vector2 sizeRange = new Vector2(0.25f, 0.35f);
        public Vector2 speedRange = new Vector2(0.9f, 1.5f);
        [Tooltip("Half extents of the swim box (local space).")]
        public Vector3 extents = new Vector3(8f, 1.5f, 8f);
        [Tooltip("How spread out the fish are around the anchor.")]
        public float spread = 2.5f;
        public float anchorSpeed = 1.1f;
        [Range(0f, 1f)] public float density = 1f;
        [Tooltip("Dolphin-style porpoising applied to spawned swimmers (m).")]
        public float porpoise = 0f;
        public float minDepth = 0.3f;

        FishSwimmer[] _fish = new FishSwimmer[0];
        Vector3 _anchor, _anchorTarget;
        float _retarget;
        int _visible;

        public int VisibleCount => _visible;
        public float Density => density;

        void Start()
        {
            var existing = GetComponentsInChildren<FishSwimmer>(true);
            int total = Mathf.Max(maxCount, existing.Length);
            _fish = new FishSwimmer[total];
            for (int i = 0; i < existing.Length; i++) _fish[i] = existing[i];
            for (int i = existing.Length; i < total; i++)
            {
                if (fishPrefab == null) { System.Array.Resize(ref _fish, i); break; }
                var go = Instantiate(fishPrefab, transform);
                go.name = fishPrefab.name + "_" + i;
                go.transform.localPosition = RandomLocalPoint(0.8f);
                go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                float s = Random.Range(sizeRange.x, sizeRange.y);
                go.transform.localScale = new Vector3(s, s, s);
                var sw = go.GetComponent<FishSwimmer>();
                if (sw == null) sw = go.AddComponent<FishSwimmer>();
                _fish[i] = Configure(sw);
            }
            for (int i = 0; i < _fish.Length; i++)
            {
                _fish[i].owner = this;
                _fish[i].offset = Random.insideUnitSphere * spread;
                _fish[i].offset.y *= 0.35f;
            }
            if (useGpuInstancing) EnableInstancing();
            _anchor = transform.position;
            _anchorTarget = transform.TransformPoint(RandomLocalPoint(0.7f));
            SetDensity01(density);
        }

        [Tooltip("Draw the school with GPU instancing instead of the SRP Batcher: all fish share meshes and materials, " +
                 "so one draw per sub-mesh covers the whole school (perf budget, Docs/04).")]
        public bool useGpuInstancing = true;
        static MaterialPropertyBlock _instancingBlock;
        static readonly int InstancingTagId = Shader.PropertyToID("_DLInstancedSchool");

        void EnableInstancing()
        {
            // A property block opts a renderer out of the SRP Batcher; materials have enableInstancing on,
            // so identical mesh+material pairs are then merged into instanced draws.
            if (_instancingBlock == null) { _instancingBlock = new MaterialPropertyBlock(); _instancingBlock.SetFloat(InstancingTagId, 1f); }
            for (int i = 0; i < _fish.Length; i++)
                foreach (var r in _fish[i].GetComponentsInChildren<Renderer>(true))
                    r.SetPropertyBlock(_instancingBlock);
        }

        public FishSwimmer Configure(FishSwimmer f)
        {
            f.speed = Random.Range(speedRange.x, speedRange.y);
            f.porpoise = porpoise;
            f.minDepth = minDepth;
            return f;
        }

        Vector3 RandomLocalPoint(float frac)
        {
            return new Vector3(Random.Range(-extents.x, extents.x) * frac,
                               Random.Range(-extents.y, extents.y) * frac,
                               Random.Range(-extents.z, extents.z) * frac);
        }

        /// <summary>Show a fraction of the school (e.g. driven by eco/fish-population %).</summary>
        public void SetDensity01(float d)
        {
            density = Mathf.Clamp01(d);
            int n = _fish.Length;
            _visible = Mathf.RoundToInt(n * density);
            for (int i = 0; i < n; i++)
            {
                bool on = i < _visible;
                if (_fish[i].gameObject.activeSelf != on) _fish[i].gameObject.SetActive(on);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _retarget -= dt;
            if (_retarget <= 0f || (_anchor - _anchorTarget).sqrMagnitude < 1.5f)
            {
                _retarget = Random.Range(4f, 9f);
                _anchorTarget = transform.TransformPoint(RandomLocalPoint(0.75f));
            }
            _anchor = Vector3.MoveTowards(_anchor, _anchorTarget, anchorSpeed * dt);

            for (int i = 0; i < _visible; i++)
                _fish[i].Tick(dt, _anchor + _fish[i].offset, 1f);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, extents * 2f);
        }
    }
}
