// 3D scene for the Hentak (handline) minigame (user 2026-12-01: "gambar buat minigame tolong dibuat lebih 3D, masih
// kelihatan kayak gambar 2D ditaruh di situ"). Like MeasureStage, a small set far below the world is filmed by its own
// camera into a RenderTexture that the HUD shows: a cut-away of the sea with the surface, sand and weed, a lit red-white
// float on the line, the hooked fish of this species pulling it down, and the strike zones as glowing layers in the
// water. The HUD feeds it every frame (Feed); when nobody feeds it for a moment it switches its camera off.
using UnityEngine;
using UnityEngine.Rendering;

namespace DermagaLestari
{
    public class BobberStage : MonoBehaviour
    {
        public static BobberStage Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        public const int TexW = 400, TexH = 480;
        static readonly Vector3 StagePos = new Vector3(40f, -2000f, 0f);
        const float SurfaceY = 1.05f, DepthSpan = 1.75f, Width = 2.3f;

        Camera cam;
        RenderTexture rt;
        Transform floatT, fishT, yellowT, greenT;
        LineRenderer lineTop, lineBottom;
        GameObject fishModel;
        string fishKey = "";
        SpeciesPrefabRegistry registry;
        float lastFeed = -10f, wobble;

        public RenderTexture Texture => rt;

        public static BobberStage Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[BobberStage]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<BobberStage>();
            Instance.Build();
            return Instance;
        }

        static Material Unlit(Color c, bool transparent = false, Texture tex = null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var m = new Material(sh);
            if (tex != null) { m.mainTexture = tex; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); }
            m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            return m;
        }

        static Material Lit(Color c, float smooth = 0.5f)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            return m;
        }

        GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(t);
            g.name = name;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        static Texture2D WaterGradient()
        {
            const int h = 128;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var top = new Color(0.20f, 0.62f, 0.70f); var bottom = new Color(0.03f, 0.14f, 0.24f);
            for (int yy = 0; yy < h; yy++)
            {
                float t = yy / (float)(h - 1);
                var c = Color.Lerp(bottom, top, Mathf.Pow(t, 1.4f));
                for (int xx = 0; xx < 4; xx++) tex.SetPixel(xx, yy, c);
            }
            tex.Apply();
            return tex;
        }

        void Build()
        {
            transform.position = StagePos;
            rt = new RenderTexture(TexW, TexH, 24, RenderTextureFormat.ARGB32) { name = "BobberStageRT", antiAliasing = 4 };

            var camGo = new GameObject("BobberCam");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 34f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.78f, 0.86f, 1f); // sky above the surface
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 12f;
            cam.targetTexture = rt;
            cam.transform.localPosition = new Vector3(0f, 0.35f, -4.6f);
            cam.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            cam.enabled = false;

            // the sea in cut-away: gradient back wall, a lighter surface sheet seen from slightly above, sand and weed
            Prim(PrimitiveType.Quad, "Water", transform, new Vector3(0f, SurfaceY - 1.6f, 1.2f), new Vector3(Width * 2.2f, 3.2f, 1f), Unlit(Color.white, false, WaterGradient()));
            var surf = Prim(PrimitiveType.Quad, "Surface", transform, new Vector3(0f, SurfaceY, 0.2f), new Vector3(Width * 2.2f, 2.0f, 1f), Unlit(new Color(0.55f, 0.85f, 0.92f, 0.85f), true));
            surf.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var sand = Prim(PrimitiveType.Cube, "Sand", transform, new Vector3(0f, SurfaceY - DepthSpan - 0.45f, 0.6f), new Vector3(Width * 2.4f, 0.4f, 2.0f), Lit(new Color(0.78f, 0.68f, 0.48f), 0.1f));
            sand.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            var weedMat = Lit(new Color(0.20f, 0.45f, 0.24f), 0.2f);
            float[] wx = { -1.7f, -1.35f, 1.4f, 1.75f, 1.15f };
            for (int i = 0; i < wx.Length; i++)
            {
                var w = Prim(PrimitiveType.Capsule, "Weed", transform, new Vector3(wx[i], SurfaceY - DepthSpan - 0.05f + i % 2 * 0.1f, 0.9f), new Vector3(0.07f, 0.35f + i % 3 * 0.12f, 0.07f), weedMat);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 8f : -10f));
            }

            // strike zones: glowing layers in the water behind the float
            yellowT = Prim(PrimitiveType.Quad, "ZoneYellow", transform, new Vector3(0f, 0f, 0.7f), new Vector3(Width, 0.2f, 1f), Unlit(new Color(1f, 0.82f, 0.22f, 0.45f), true)).transform;
            greenT = Prim(PrimitiveType.Quad, "ZoneGreen", transform, new Vector3(0f, 0f, 0.65f), new Vector3(Width, 0.1f, 1f), Unlit(new Color(0.30f, 0.95f, 0.50f, 0.60f), true)).transform;

            // the float: red cap, white body, thin antenna, lit
            floatT = new GameObject("Float").transform;
            floatT.SetParent(transform, false);
            Prim(PrimitiveType.Sphere, "Cap", floatT, new Vector3(0f, 0.06f, 0f), new Vector3(0.22f, 0.16f, 0.22f), Lit(new Color(0.85f, 0.12f, 0.10f), 0.75f));
            Prim(PrimitiveType.Sphere, "Body", floatT, new Vector3(0f, -0.06f, 0f), new Vector3(0.22f, 0.20f, 0.22f), Lit(new Color(0.95f, 0.95f, 0.92f), 0.7f));
            Prim(PrimitiveType.Cylinder, "Antenna", floatT, new Vector3(0f, 0.24f, 0f), new Vector3(0.025f, 0.13f, 0.025f), Lit(new Color(0.95f, 0.75f, 0.15f), 0.6f));

            var lineMat = Unlit(new Color(0.96f, 0.94f, 0.86f, 1f));
            lineTop = NewLine("LineTop", lineMat);
            lineBottom = NewLine("LineBottom", lineMat);

            fishT = new GameObject("Fish").transform;
            fishT.SetParent(transform, false);

            var lightGo = new GameObject("BobberLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(-1.2f, 2.2f, -2.2f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point; l.range = 10f; l.intensity = 4f; l.color = new Color(1f, 0.97f, 0.9f);

            registry = Resources.Load<SpeciesPrefabRegistry>("Data/SpeciesPrefabRegistry");
        }

        LineRenderer NewLine(string name, Material m)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            var lr = g.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = 2; lr.widthMultiplier = 0.012f;
            lr.sharedMaterial = m; lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            return lr;
        }

        void SetFish(string modelId)
        {
            if (modelId == fishKey) return;
            fishKey = modelId;
            if (fishModel != null) Destroy(fishModel);
            var prefab = registry != null && !string.IsNullOrEmpty(modelId) ? registry.GetSpeciesPrefab(modelId) : null;
            if (prefab == null) return;
            fishModel = Instantiate(prefab, fishT);
            foreach (var mb in fishModel.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            foreach (var c in fishModel.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            fishModel.transform.localPosition = Vector3.zero;
            fishModel.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); // side view, head to the left
            // fit the fish to about 0.55 m on screen whatever its real size
            var rs = fishModel.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float k = 0.55f / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
                fishModel.transform.localScale *= k;
            }
        }

        static float DepthToY(float d) => SurfaceY - Mathf.Clamp01(d) * DepthSpan;

        /// <summary>Called by the HUD every frame while the Hentak minigame runs.</summary>
        public void Feed(FishingSession f, string modelId)
        {
            if (f == null) return;
            lastFeed = Time.unscaledTime;
            if (!cam.enabled) cam.enabled = true;
            SetFish(modelId);
            Vector3 o = transform.position;

            yellowT.localPosition = new Vector3(0f, DepthToY(f.YellowStart + f.YellowWidth * 0.5f), 0.7f);
            yellowT.localScale = new Vector3(Width, Mathf.Max(0.02f, f.YellowWidth * DepthSpan), 1f);
            greenT.localPosition = new Vector3(0f, DepthToY(f.GreenZoneStart + f.GreenZoneWidth * 0.5f), 0.65f);
            greenT.localScale = new Vector3(Width, Mathf.Max(0.02f, f.GreenZoneWidth * DepthSpan), 1f);

            wobble += Time.unscaledDeltaTime;
            float fy = DepthToY(f.PointerPos);
            floatT.localPosition = new Vector3(Mathf.Sin(wobble * 2.1f) * 0.04f, fy, 0f);
            floatT.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(wobble * 7f) * 7f);
            // the fish hangs below the float and tugs it, pulling harder the deeper the float goes
            float fishY = fy - 0.65f - f.PointerPos * 0.15f;
            fishT.localPosition = new Vector3(0.12f + Mathf.Sin(wobble * 3.3f) * 0.18f, Mathf.Max(fishY, SurfaceY - DepthSpan - 0.05f), 0.05f);
            fishT.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(wobble * 6.5f) * 9f - 12f);

            Vector3 floatW = floatT.position;
            lineTop.SetPosition(0, o + new Vector3(-0.35f, SurfaceY + 2.0f, 0f)); // up to the hand, out of the picture
            lineTop.SetPosition(1, floatW + new Vector3(0f, 0.3f, 0f));
            lineBottom.SetPosition(0, floatW + new Vector3(0f, -0.15f, 0f));
            lineBottom.SetPosition(1, fishT.position + new Vector3(-0.27f, 0f, 0f)); // to the fish's mouth
        }

        void LateUpdate()
        {
            if (cam != null && cam.enabled && Time.unscaledTime - lastFeed > 0.3f) cam.enabled = false; // minigame closed
        }
    }
}
