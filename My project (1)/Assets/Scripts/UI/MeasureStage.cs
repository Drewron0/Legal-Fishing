// Measuring the catch in 3D (user 2026-12-01: "penggarisnya sesuai ukuran ikan, 50 cm ya 50 cm, jangan dikecilin supaya
// fit. Kalau bisa POV orang 3D ngukur, bukan tampilan 2D"). The real species model lies on the deck planks far below the
// world, at its TRUE size, filmed by a perspective camera from where a kneeling fisherman's eyes would be. A 3D tape
// measure lies along the fish: zero at the snout, ticks every centimetre, numbers every 10 cm. The player drags the
// tape's end hook to the tail (the HUD passes the mouse as a viewport point); a 30 cm fish looks small and a 100 cm fish
// fills the frame, and for very long animals the camera follows the hook along the deck. Now and then the fish flops,
// so a careful player waits for it to lie still.
using TMPro;
using UnityEngine;

namespace DermagaLestari
{
    public class MeasureStage : MonoBehaviour
    {
        public static MeasureStage Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        public const int TexW = 1024, TexH = 512;
        static readonly Vector3 StagePos = new Vector3(0f, -2000f, 0f);
        const float MaxTapeM = 3.0f;     // the tape is 3 m long
        const float ViewWidthNearM = 1.55f; // what the camera sees across the fish line (a 150 cm wide frame)

        Camera cam;
        RenderTexture rt;
        Transform pivot, tapeStrip, tapeHook, tapeCase, camRig;
        GameObject model;
        SpeciesPrefabRegistry registry;
        Material tapeMat;
        TextMeshPro[] labels;
        float lengthM, flopTimer, flopT = -1f, flopDur, flopSign = 1f, tapeM = 0.05f, camX;
        public bool TopView { get; private set; }

        public RenderTexture Texture => rt;
        public bool Still => flopT < 0f;
        /// <summary>Tape length read at the hook, whole centimetres.</summary>
        public int TapeCm => Mathf.Max(1, Mathf.RoundToInt(tapeM * 100f));
        /// <summary>Where the tape hook is in the picture (0..1), for the HUD's read-out label.</summary>
        public Vector2 HookViewport => cam != null && tapeHook != null ? (Vector2)cam.WorldToViewportPoint(tapeHook.position + Vector3.up * 0.04f) : Vector2.zero;

        public static MeasureStage Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[MeasureStage]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MeasureStage>();
            return Instance;
        }

        static Material Mat(string shader, Color c, Texture tex = null)
        {
            var m = new Material(Shader.Find(shader) ?? Shader.Find("Universal Render Pipeline/Unlit"));
            if (tex != null) { m.mainTexture = tex; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); }
            m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return m;
        }

        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(t);
            g.name = name;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        /// <summary>10 cm of tape: yellow, a tick every centimetre, longer at 5, longest at 10 (the tile edge).</summary>
        static Texture2D TapeTexture()
        {
            const int w = 400, h = 48; // 40 px per cm
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var yellow = new Color(0.98f, 0.82f, 0.16f); var ink = new Color(0.12f, 0.09f, 0.05f);
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    int cm = x / 40, px = x % 40;
                    float tick = cm == 0 && px < 3 ? 0.62f : px < 2 ? (cm == 5 ? 0.45f : 0.28f) : 0f;
                    bool ink1 = (h - 1 - y) < tick * h || y < tick * h * 0.0f;
                    bool edge = y < 2 || y > h - 3;
                    tex.SetPixel(x, y, ink1 || edge ? ink : yellow);
                }
            tex.Apply(true);
            return tex;
        }

        void Build()
        {
            transform.position = StagePos;
            rt = new RenderTexture(TexW, TexH, 24, RenderTextureFormat.ARGB32) { name = "MeasureStageRT", antiAliasing = 4 };

            camRig = new GameObject("CamRig").transform;
            camRig.SetParent(transform, false);
            var camGo = new GameObject("MeasureCam");
            camGo.transform.SetParent(camRig, false);
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.21f, 0.13f, 1f);
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 12f;
            cam.targetTexture = rt;
            cam.enabled = false;
            // a kneeling fisherman: eyes about 1 m above the deck, a little in front of the fish, looking down at it
            float dist = ViewWidthNearM * 0.5f / (Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * ((float)TexW / TexH));
            cam.transform.localPosition = new Vector3(0f, dist * 0.78f, -dist * 0.62f);
            cam.transform.localRotation = Quaternion.Euler(51f, 0f, 0f);

            // deck: real planks, 15 cm each (the texture holds 8 planks = 1.2 m)
            var planks = Resources.Load<Texture2D>("UI/ui_wood_planks_bg");
            if (planks != null) planks.wrapMode = TextureWrapMode.Repeat;
            var deckMat = Mat("Universal Render Pipeline/Lit", new Color(0.86f, 0.76f, 0.62f), planks);
            var deckSize = new Vector2(8f, 3f);
            var tiling = new Vector2(deckSize.x / 1.2f, deckSize.y / 1.2f);
            deckMat.mainTextureScale = tiling; if (deckMat.HasProperty("_BaseMap")) deckMat.SetTextureScale("_BaseMap", tiling);
            if (deckMat.HasProperty("_Smoothness")) deckMat.SetFloat("_Smoothness", 0.15f);
            var deck = Prim(PrimitiveType.Quad, "Deck", transform, new Vector3(2.5f, 0f, 0f), new Vector3(deckSize.x, deckSize.y, 1f), deckMat);
            deck.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // planks run along the fish

            // tape measure: case at the snout, a strip along the near side of the fish, a metal hook at its end
            tapeMat = Mat("Universal Render Pipeline/Unlit", Color.white, TapeTexture());
            tapeStrip = Prim(PrimitiveType.Quad, "TapeStrip", transform, Vector3.zero, Vector3.one, tapeMat).transform;
            tapeStrip.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tapeCase = Prim(PrimitiveType.Cube, "TapeCase", transform, Vector3.zero, new Vector3(0.07f, 0.06f, 0.075f),
                Mat("Universal Render Pipeline/Lit", new Color(0.95f, 0.74f, 0.10f))).transform;
            tapeHook = Prim(PrimitiveType.Cube, "TapeHook", transform, Vector3.zero, new Vector3(0.008f, 0.05f, 0.05f),
                Mat("Universal Render Pipeline/Lit", new Color(0.72f, 0.72f, 0.70f))).transform;
            labels = new TextMeshPro[(int)(MaxTapeM * 10f) + 1];
            var font = UIStyleHelper.DefaultFont;
            for (int i = 1; i < labels.Length; i++)
            {
                var lg = new GameObject("L" + i * 10);
                lg.transform.SetParent(transform, false);
                lg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var t = lg.AddComponent<TextMeshPro>();
                if (font != null) t.font = font;
                t.text = (i * 10).ToString();
                t.fontSize = 0.34f; t.alignment = TextAlignmentOptions.Center;
                t.color = new Color(0.65f, 0.08f, 0.06f);
                t.rectTransform.sizeDelta = new Vector2(0.12f, 0.04f);
                labels[i] = t;
            }

            var lightGo = new GameObject("MeasureLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0.3f, 1.8f, -0.8f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point; l.range = 8f; l.intensity = 3.2f; l.color = new Color(1f, 0.96f, 0.9f);

            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);
            registry = Resources.Load<SpeciesPrefabRegistry>("Data/SpeciesPrefabRegistry");
        }

        public bool Show(FishItem fish)
        {
            if (cam == null) Build();
            Clear();
            var sp = fish != null ? GameDatabase.GetSpecies(fish.speciesId) : null;
            var prefab = sp != null && registry != null ? registry.GetSpeciesPrefab(sp.modelId) : null;
            if (prefab == null) return false;

            lengthM = Mathf.Max(0.05f, fish.sizeCm / 100f);
            TopView = sp.modelId.Contains("Rajungan") || sp.modelId.Contains("Crab");

            pivot.localPosition = Vector3.zero;
            pivot.localRotation = Quaternion.identity;
            model = Instantiate(prefab, pivot);
            foreach (var mb in model.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false; // no swimming scripts
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;
            // lying on its side on the deck, head toward -X (the tape case); crabs lie flat and are measured across
            model.transform.localRotation = TopView ? Quaternion.identity : Quaternion.Euler(0f, -90f, 90f);

            // TRUE size: the measured axis is exactly the caught length, never scaled to fit the picture
            Bounds b = LocalBounds();
            float k = lengthM / Mathf.Max(0.01f, b.size.x);
            model.transform.localScale = Vector3.one * k;
            b = LocalBounds();
            model.transform.localPosition = new Vector3(-b.min.x, -b.min.y + 0.002f, -b.center.z); // snout at x = 0, on the deck

            float halfDepth = b.size.z * 0.5f;
            float tapeZ = -Mathf.Min(halfDepth, 0.12f) - 0.045f; // along the belly; tall fins may lie over it (tuna)
            tapeCase.localPosition = new Vector3(-0.05f, 0.035f, tapeZ);
            tapeStrip.localPosition = new Vector3(0f, 0.001f, tapeZ);
            for (int i = 1; i < labels.Length; i++)
                labels[i].transform.localPosition = new Vector3(i * 0.1f - 0.02f, 0.002f, tapeZ);

            camX = Mathf.Min(lengthM * 0.5f, ViewWidthNearM * 0.5f - 0.1f);
            SetTape(0.05f);
            flopTimer = 1.6f;
            flopT = -1f;
            cam.enabled = true;
            return true;
        }

        void SetTape(float m)
        {
            tapeM = Mathf.Clamp(m, 0.01f, MaxTapeM);
            float z = tapeStrip.localPosition.z;
            tapeStrip.localPosition = new Vector3(tapeM * 0.5f, 0.001f, z);
            tapeStrip.localScale = new Vector3(tapeM, 0.045f, 1f);
            var tiling = new Vector2(tapeM / 0.1f, 1f);
            tapeMat.mainTextureScale = tiling; if (tapeMat.HasProperty("_BaseMap")) tapeMat.SetTextureScale("_BaseMap", tiling);
            tapeHook.localPosition = new Vector3(tapeM, 0.017f, z);
            for (int i = 1; i < labels.Length; i++)
            {
                bool on = i * 0.1f <= tapeM + 0.001f;
                if (labels[i].gameObject.activeSelf != on) labels[i].gameObject.SetActive(on);
            }
        }

        /// <summary>Puts the tape hook under a point of the picture (0..1 viewport, from the HUD's mouse drag).</summary>
        public void SetTapeFromViewport(Vector2 uv)
        {
            if (cam == null) return;
            var ray = cam.ViewportPointToRay(new Vector3(uv.x, uv.y, 0f));
            var plane = new Plane(Vector3.up, transform.position);
            if (plane.Raycast(ray, out float d)) SetTape(transform.InverseTransformPoint(ray.GetPoint(d)).x);
        }

        public void NudgeTape(int cm) => SetTape(Mathf.Round(tapeM * 100f + cm) / 100f);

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
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                Mesh m = null;
                if (r is SkinnedMeshRenderer smr) m = smr.sharedMesh;
                else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) m = mf.sharedMesh; }
                if (m == null) continue;
                var mb = m.bounds;
                var mat = inv * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = mat.MultiplyPoint3x4(c);
                    if (!any) { res = new Bounds(p, Vector3.zero); any = true; } else res.Encapsulate(p);
                }
            }
            return res;
        }

        void Update()
        {
            if (model == null || cam == null || !cam.enabled) return;
            // occasional flop: the body lifts off the deck around the snout and settles again
            if (flopT < 0f)
            {
                flopTimer -= Time.unscaledDeltaTime;
                if (flopTimer <= 0f) { flopT = 0f; flopDur = 0.7f + Random.value * 0.5f; flopSign = Random.value < 0.5f ? -1f : 1f; }
            }
            else
            {
                flopT += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(flopT / flopDur);
                float a = Mathf.Sin(u * Mathf.PI) * (12f + 8f * Mathf.Sin(u * Mathf.PI * 3f));
                pivot.localRotation = Quaternion.Euler(0f, a * 0.8f * flopSign, a * 0.5f);
                if (u >= 1f) { flopT = -1f; pivot.localRotation = Quaternion.identity; flopTimer = 2.2f + Random.value * 2.5f; }
            }
            // the camera stays put for normal fish and walks along with the hook for long ones
            float half = ViewWidthNearM * 0.5f - 0.12f;
            float target = Mathf.Max(Mathf.Min(lengthM * 0.5f, half), tapeM - half);
            camX = Mathf.Lerp(camX, target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            camRig.localPosition = new Vector3(camX, 0f, 0f);
        }
    }
}
