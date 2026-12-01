// Measuring stage for the catch (tester feedback 2026-11-30: "the player should measure the fish himself, that is why
// we have 3D fish models"). The real species model lies on a wooden board far below the world and is filmed by its own
// orthographic camera into a RenderTexture that the HUD shows. The model is scaled so its snout-to-tail length is
// exactly the caught size; the HUD lays a tape measure over the picture and converts screen pixels to centimetres.
// Now and then the fish flops (the tail swings up and sideways), so a careful player waits for it to lie still.
using UnityEngine;

namespace DermagaLestari
{
    public class MeasureStage : MonoBehaviour
    {
        public static MeasureStage Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        public const int TexW = 1024, TexH = 384;
        static readonly Vector3 StagePos = new Vector3(0f, -2000f, 0f);

        Camera cam;
        RenderTexture rt;
        Transform pivot;          // rotates for the flop; sits at the snout
        GameObject model;
        SpeciesPrefabRegistry registry;
        float lengthM, flopTimer, flopT = -1f, flopDur;
        public bool TopView { get; private set; }

        public RenderTexture Texture => rt;
        /// <summary>Width of the camera view in metres (the HUD converts pixels to cm with it).</summary>
        public float ViewWidthM => cam != null ? cam.orthographicSize * 2f * cam.aspect : 1f;
        /// <summary>0..1 across the picture.</summary>
        public float SnoutU { get; private set; }
        public float TailU { get; private set; }
        public bool Still => flopT < 0f;

        public static MeasureStage Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[MeasureStage]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MeasureStage>();
            return Instance;
        }

        void Build()
        {
            transform.position = StagePos;
            rt = new RenderTexture(TexW, TexH, 24, RenderTextureFormat.ARGB32) { name = "MeasureStageRT", antiAliasing = 4 };

            var camGo = new GameObject("MeasureCam");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.24f, 0.14f, 1f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 8f;
            cam.targetTexture = rt;
            cam.enabled = false;

            // warm wooden board behind the fish
            var board = GameObject.CreatePrimitive(PrimitiveType.Quad);
            board.name = "Board";
            Destroy(board.GetComponent<Collider>());
            board.transform.SetParent(transform, false);
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            var mat = new Material(sh);
            var planks = Resources.Load<Texture2D>("UI/ui_wood_planks_bg");
            if (planks != null) planks.wrapModeU = TextureWrapMode.Repeat; // the board tiles planks sideways
            if (planks != null) { mat.mainTexture = planks; if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", planks); }
            var tint = new Color(0.80f, 0.70f, 0.58f);
            mat.color = tint; if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            board.GetComponent<Renderer>().sharedMaterial = mat;
            board.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            board.name = "Board";
            boardT = board.transform;

            var lightGo = new GameObject("MeasureLight");
            lightGo.transform.SetParent(transform, false);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 9f;
            l.intensity = 3.5f;
            l.color = new Color(1f, 0.96f, 0.9f);
            lightT = lightGo.transform;

            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);
            registry = Resources.Load<SpeciesPrefabRegistry>("Data/SpeciesPrefabRegistry");
        }

        Transform boardT, lightT;

        public bool Show(FishItem fish)
        {
            if (cam == null) Build();
            Clear();
            var sp = fish != null ? GameDatabase.GetSpecies(fish.speciesId) : null;
            var prefab = sp != null && registry != null ? registry.GetSpeciesPrefab(sp.modelId) : null;
            if (prefab == null) return false;

            lengthM = Mathf.Max(0.05f, fish.sizeCm / 100f);
            TopView = sp.modelId.Contains("Rajungan") || sp.modelId.Contains("Crab");

            pivot.localRotation = Quaternion.identity;
            model = Instantiate(prefab, pivot);
            foreach (var mb in model.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false; // no swimming scripts
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;
            // models face +Z: turn the head to the left of the picture (-X); crabs are filmed from above and measured
            // across the carapace (their X axis), so they keep their rotation
            model.transform.localRotation = TopView ? Quaternion.identity : Quaternion.Euler(0f, -90f, 0f);

            // scale so the measured axis is exactly the caught size, then put the snout at the pivot
            Bounds b = LocalBounds();
            float extent = b.size.x;
            float k = lengthM / Mathf.Max(0.01f, extent);
            model.transform.localScale = Vector3.one * k;
            b = LocalBounds();
            model.transform.localPosition = new Vector3(-b.min.x, -b.center.y, -b.center.z);
            pivot.localPosition = new Vector3(-lengthM * 0.5f, 0f, 0f);
            pivot.localRotation = Quaternion.identity;

            float viewW = lengthM * 1.35f + 0.12f;
            float aspect = TexW / (float)TexH;
            // tall fish (kakap, kerapu) must fit with their fins, and the tape along the bottom must not cover them
            // (audit 2026-12-01: fins were cut off at the bottom of the board)
            float bodyH = TopView ? b.size.z : b.size.y;
            float viewH = Mathf.Max(viewW / aspect, bodyH * 1.45f + 0.04f);
            viewW = viewH * aspect;
            cam.orthographicSize = viewH * 0.5f;
            float lift = TopView ? 0f : viewH * 0.08f; // fish a little above the middle, clear of the tape
            if (TopView)
            {
                cam.transform.localPosition = new Vector3(0f, 3f, 0f);
                cam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                boardT.localPosition = new Vector3(0f, -0.6f, 0f);
                boardT.localRotation = Quaternion.Euler(90f, 0f, 0f);
                lightT.localPosition = new Vector3(0f, 2f, -0.6f);
            }
            else
            {
                cam.transform.localPosition = new Vector3(0f, -lift, -3f);
                cam.transform.localRotation = Quaternion.identity;
                boardT.localPosition = new Vector3(0f, 0f, 0.8f);
                boardT.localRotation = Quaternion.identity;
                lightT.localPosition = new Vector3(0f, 1.2f, -2f);
            }
            // The board fills the frame exactly and shows whole planks only: the seam lines sit on the top and bottom edge
            // (user 2026-12-01: "cropnya agak awkward bagian temboknya", a sliver of plank showed at the top). The texture
            // has 8 planks; show 4, tiled across so the grain keeps its proportions.
            float boardY = TopView ? 0f : -lift;
            boardT.localPosition = TopView ? new Vector3(0f, -0.6f, 0f) : new Vector3(0f, boardY, 0.8f);
            boardT.localScale = new Vector3(viewW, viewH, 1f);
            const float planksShown = 4f;
            var bmat = boardT.GetComponent<Renderer>().sharedMaterial;
            var tiling = new Vector2(viewW / viewH * planksShown / 8f, planksShown / 8f);
            bmat.mainTextureScale = tiling; bmat.mainTextureOffset = Vector2.zero;
            if (bmat.HasProperty("_BaseMap")) { bmat.SetTextureScale("_BaseMap", tiling); bmat.SetTextureOffset("_BaseMap", Vector2.zero); }

            flopTimer = 1.6f;
            flopT = -1f;
            cam.enabled = true;
            UpdateEnds();
            return true;
        }

        public void Hide()
        {
            Clear();
            if (cam != null) cam.enabled = false;
        }

        void Clear()
        {
            if (model != null) Destroy(model);
            model = null;
        }

        Bounds LocalBounds()
        {
            var inv = transform.worldToLocalMatrix;
            bool any = false;
            Bounds res = new Bounds();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh;
                if (m == null) continue;
                var mb = m.bounds;
                var mat = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = mat.MultiplyPoint3x4(c) - pivot.localPosition;
                    if (!any) { res = new Bounds(p, Vector3.zero); any = true; } else res.Encapsulate(p);
                }
            }
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = smr.sharedMesh;
                if (m == null) continue;
                var mb = m.bounds;
                var mat = inv * smr.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = mat.MultiplyPoint3x4(c) - pivot.localPosition;
                    if (!any) { res = new Bounds(p, Vector3.zero); any = true; } else res.Encapsulate(p);
                }
            }
            return res;
        }

        void Update()
        {
            if (model == null || cam == null || !cam.enabled) return;
            // occasional flop: the body swings around the snout and settles again
            if (flopT < 0f)
            {
                flopTimer -= Time.unscaledDeltaTime;
                if (flopTimer <= 0f) { flopT = 0f; flopDur = 0.7f + Random.value * 0.5f; flopSign = Random.value < 0.5f ? -1f : 1f; }
            }
            else
            {
                flopT += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(flopT / flopDur);
                float a = Mathf.Sin(u * Mathf.PI) * (14f + 10f * Mathf.Sin(u * Mathf.PI * 3f));
                pivot.localRotation = TopView ? Quaternion.Euler(0f, a * flopSign, 0f) : Quaternion.Euler(0f, a * 0.6f * flopSign, a * flopSign);
                if (u >= 1f) { flopT = -1f; pivot.localRotation = Quaternion.identity; flopTimer = 2.2f + Random.value * 2.5f; }
            }
            UpdateEnds();
        }

        float flopSign = 1f;

        void UpdateEnds()
        {
            // snout = pivot; tail = the far end of the body along the board, after the flop rotation
            Vector3 snoutW = pivot.position;
            Vector3 tailW = pivot.TransformPoint(new Vector3(lengthM, 0f, 0f));
            SnoutU = cam.WorldToViewportPoint(snoutW).x;
            TailU = cam.WorldToViewportPoint(tailW).x;
        }
    }
}
