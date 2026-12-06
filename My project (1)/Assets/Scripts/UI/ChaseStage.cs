// 3D scene for the Kejar (troll line) minigame (user 2026-12-06: a new gear type with a skill-based, somewhat 3D minigame).
// Same idea as BobberStage: a small set far below the world, filmed by its own camera into a RenderTexture the HUD shows.
// View from behind and above the stern: the lure trails on the line over a stretch of sea, the hooked fish swims left and
// right ahead of it. The soft green disc under the lure is the zone to keep under the fish (a flat cylinder, so it is a true circle).
// Surges and the Sentak tap bar are shown by the HUD, not in this scene.
// The HUD feeds it every frame (Feed); when nobody feeds it for a moment it switches its camera off.
using UnityEngine;
using UnityEngine.Rendering;

namespace DermagaLestari
{
    public class ChaseStage : MonoBehaviour
    {
        public static ChaseStage Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        public const int TexW = 430, TexH = 330;
        static readonly Vector3 StagePos = new Vector3(80f, -2000f, 0f);
        const float Lane = 3.0f;          // width of the lane in metres (x from -1.5 to +1.5)
        const float LureZ = 0.2f, FishZ = 2.1f;

        Camera cam;
        RenderTexture rt;
        Transform lureT, fishT, windowT, boatT;
        LineRenderer line;
        Material windowMat;
        Transform[] foam = new Transform[10];
        GameObject fishModel;
        string fishKey = "";
        SpeciesPrefabRegistry registry;
        float lastFeed = -10f, t;

        public RenderTexture Texture => rt;

        public static ChaseStage Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[ChaseStage]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ChaseStage>();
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

        static Material Lit(Color c, float smooth = 0.5f, float metal = 0f)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            return m;
        }

        GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(type);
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

        static Texture2D SeaGradient()
        {
            const int h = 128;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var near = new Color(0.05f, 0.30f, 0.42f); var far = new Color(0.16f, 0.52f, 0.60f);
            for (int yy = 0; yy < h; yy++)
            {
                var c = Color.Lerp(near, far, yy / (float)(h - 1));
                for (int xx = 0; xx < 4; xx++) tex.SetPixel(xx, yy, c);
            }
            tex.Apply();
            return tex;
        }

        void Build()
        {
            transform.position = StagePos;
            rt = new RenderTexture(TexW, TexH, 24, RenderTextureFormat.ARGB32) { name = "ChaseStageRT", antiAliasing = 4 };

            var camGo = new GameObject("ChaseCam");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 46f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.66f, 0.82f, 0.90f, 1f); // haze at the horizon
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
            cam.targetTexture = rt;
            cam.transform.localPosition = new Vector3(0f, 2.3f, -2.4f);
            cam.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            cam.enabled = false;

            // the sea: one long plane, lighter towards the horizon, with foam streaks that run towards the boat
            var sea = Prim(PrimitiveType.Quad, "Sea", transform, new Vector3(0f, 0f, 12f), new Vector3(Lane * 12f, 32f, 1f), Unlit(Color.white, false, SeaGradient()));
            sea.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var foamMat = Unlit(new Color(0.85f, 0.96f, 1f, 0.22f), true);
            for (int i = 0; i < foam.Length; i++)
            {
                var f = Prim(PrimitiveType.Quad, "Foam", transform, Vector3.zero, new Vector3(0.035f, 0.5f + i % 3 * 0.2f, 1f), foamMat);
                f.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                foam[i] = f.transform;
            }

            // the zone under the lure: a thin flat cylinder (a quad with an alpha texture showed up as a square in the build)
            windowMat = Unlit(new Color(0.30f, 0.95f, 0.50f, 0.40f), true);
            var win = Prim(PrimitiveType.Cylinder, "Window", transform, Vector3.zero, new Vector3(1f, 0.003f, 1f), windowMat);
            windowT = win.transform;

            // the stern of the boat at the bottom of the picture and the line to the lure
            boatT = new GameObject("Boat").transform;
            boatT.SetParent(transform, false);
            boatT.localPosition = new Vector3(0f, 0.05f, -2.3f);
            Prim(PrimitiveType.Cube, "Hull", boatT, new Vector3(0f, 0f, 0f), new Vector3(1.5f, 0.35f, 1.1f), Lit(new Color(0.55f, 0.28f, 0.14f), 0.3f));
            Prim(PrimitiveType.Cube, "Rail", boatT, new Vector3(0f, 0.22f, -0.5f), new Vector3(1.5f, 0.10f, 0.08f), Lit(new Color(0.92f, 0.88f, 0.78f), 0.3f));
            Prim(PrimitiveType.Cylinder, "RodHolder", boatT, new Vector3(0.45f, 0.35f, -0.4f), new Vector3(0.05f, 0.35f, 0.05f), Lit(new Color(0.15f, 0.15f, 0.17f), 0.5f));

            lureT = new GameObject("Lure").transform;
            lureT.SetParent(transform, false);
            // a metal jig: silver teardrop with a red head and a hook behind it
            Prim(PrimitiveType.Capsule, "Body", lureT, new Vector3(0f, 0.02f, 0f), new Vector3(0.12f, 0.16f, 0.12f), Lit(new Color(0.85f, 0.88f, 0.92f), 0.9f, 0.9f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(PrimitiveType.Sphere, "Head", lureT, new Vector3(0f, 0.02f, 0.14f), new Vector3(0.11f, 0.11f, 0.11f), Lit(new Color(0.88f, 0.15f, 0.12f), 0.8f));
            Prim(PrimitiveType.Cylinder, "Hook", lureT, new Vector3(0f, 0.02f, -0.18f), new Vector3(0.015f, 0.06f, 0.015f), Lit(new Color(0.75f, 0.75f, 0.78f), 0.8f, 0.8f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var lineMat = Unlit(new Color(0.96f, 0.94f, 0.86f, 1f));
            var lg = new GameObject("Line");
            lg.transform.SetParent(transform, false);
            line = lg.AddComponent<LineRenderer>();
            line.useWorldSpace = true; line.positionCount = 2; line.widthMultiplier = 0.012f;
            line.sharedMaterial = lineMat; line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;

            fishT = new GameObject("Fish").transform;
            fishT.SetParent(transform, false);

            var lightGo = new GameObject("ChaseLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(-1.2f, 3.2f, -1.5f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point; l.range = 14f; l.intensity = 5f; l.color = new Color(1f, 0.97f, 0.9f);

            registry = Resources.Load<SpeciesPrefabRegistry>("Data/SpeciesPrefabRegistry");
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
            fishModel.transform.localRotation = Quaternion.identity; // fish face +Z: away from the boat
            var rs = fishModel.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float k = 1.0f / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
                fishModel.transform.localScale *= k;
            }
        }

        static float X(float pos01) => (pos01 - 0.5f) * Lane;

        /// <summary>Called by the HUD every frame while the Kejar minigame runs.</summary>
        public void Feed(FishingSession f, string modelId)
        {
            if (f == null) return;
            lastFeed = Time.unscaledTime;
            if (!cam.enabled) cam.enabled = true;
            SetFish(modelId);
            t += Time.unscaledDeltaTime;
            Vector3 o = transform.position;

            float lureX = X(f.BarPos + f.BarSize * 0.5f);
            float fishX = X(f.FishPos);

            // zone: a disc of the window's width under the lure; green while the fish is over it, amber when it is off
            float w = f.BarSize * Lane;
            windowT.localPosition = new Vector3(lureX, 0.012f, LureZ + 0.25f);
            windowT.localScale = new Vector3(w, 0.003f, w);
            windowMat.color = f.InZone ? new Color(0.30f, 0.95f, 0.50f, 0.42f) : new Color(0.95f, 0.65f, 0.20f, 0.34f);
            if (windowMat.HasProperty("_BaseColor")) windowMat.SetColor("_BaseColor", windowMat.color);

            lureT.localPosition = new Vector3(lureX, 0.04f + Mathf.Sin(t * 5f) * 0.01f, LureZ);
            lureT.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 3f) * 8f, 0f);

            // the fish ahead of the lure, swimming sideways with a tail wobble; it turns towards where it is heading
            float bob = Mathf.Sin(t * 9f) * 5f;
            float headingToward = Mathf.Clamp((fishX - lureX) * 18f, -35f, 35f);
            fishT.localPosition = new Vector3(fishX, 0.04f, FishZ + Mathf.Sin(t * 1.7f) * 0.08f);
            fishT.localRotation = Quaternion.Euler(0f, headingToward + bob, 0f);

            Vector3 stern = boatT.position + new Vector3(0.45f, 0.45f, -0.4f);
            line.SetPosition(0, stern);
            line.SetPosition(1, lureT.position + new Vector3(0f, 0.04f, -0.1f));

            // foam streaks drift towards the boat so the lane feels like it is moving
            for (int i = 0; i < foam.Length; i++)
            {
                float z = Mathf.Repeat(i * 0.9f - t * 1.4f, 9f) - 2.2f;
                float x = ((i * 0.37f) % 1f - 0.5f) * Lane * 1.9f;
                foam[i].localPosition = new Vector3(x, 0.006f, z);
            }
        }

        void LateUpdate()
        {
            if (cam != null && cam.enabled && Time.unscaledTime - lastFeed > 0.3f) cam.enabled = false; // minigame closed
        }
    }
}
