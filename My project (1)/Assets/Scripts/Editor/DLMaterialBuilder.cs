using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    /// <summary>
    /// Builds URP Lit materials in Assets/Materials from Assets/Models/materials_manifest.json
    /// (written by AssetGenerator/Blender/dl_lib.py) and remaps every FBX's embedded materials to them by name.
    /// Menu: Dermaga Lestari/1 Build Materials + Remap FBX.
    /// </summary>
    public static class DLMaterialBuilder
    {
        public const string ManifestPath = "Assets/Models/materials_manifest.json";
        public const string MaterialsRoot = "Assets/Materials";

        [Serializable] class Entry
        {
            public string name, albedo, normal;
            public float[] color, emission;
            public float metallic, smoothness, normalScale = 1f, alpha = 1f;
        }
        [Serializable] class Manifest { public Entry[] materials; }

        [MenuItem("Dermaga Lestari/1 Build Materials + Remap FBX", priority = 1)]
        public static void BuildAndRemap()
        {
            int n = BuildMaterials();
            int f = RemapAllModels();
            Debug.Log($"[DL] Materials built: {n}, FBX remapped: {f}");
        }

        public static int BuildMaterials()
        {
            var json = File.ReadAllText(ManifestPath);
            var manifest = JsonUtility.FromJson<Manifest>(json);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new Exception("URP Lit shader not found");
            EnsureFolder(MaterialsRoot);

            int count = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var e in manifest.materials)
                {
                    string path = $"{MaterialsRoot}/{e.name}.mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    bool isNew = mat == null;
                    if (isNew) mat = new Material(lit) { name = e.name };
                    else if (mat.shader != lit) mat.shader = lit;
                    Apply(mat, e);
                    if (isNew) AssetDatabase.CreateAsset(mat, path);
                    else EditorUtility.SetDirty(mat);
                    count++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            return count;
        }

        static void Apply(Material m, Entry e)
        {
            // Manifest colours are Blender linear values (may exceed 1 as a tint boost). Material.SetColor
            // expects sRGB in a linear project, so convert.
            var c = ToColor(e.color, Color.white);
            m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 1f).gamma);
            m.SetFloat("_Metallic", e.metallic);
            m.SetFloat("_Smoothness", e.smoothness);
            m.SetFloat("_WorkflowMode", 1f);

            // The pastel manifest tints washed out to grey-blue under the reef water (and read as bleached coral).
            // ReefHealthVisual still fades these toward white as the eco health drops.
            switch (e.name)
            {
                case "M_CoralPink": m.SetColor("_BaseColor", new Color(1f, 0.42f, 0.55f)); break;
                case "M_CoralOrange": m.SetColor("_BaseColor", new Color(1f, 0.52f, 0.18f)); break;
                case "M_CoralPurple": m.SetColor("_BaseColor", new Color(0.78f, 0.36f, 0.9f)); break;
                case "M_CoralYellow": m.SetColor("_BaseColor", new Color(0.95f, 0.7f, 0.16f)); break;
            }

            var albedo = LoadTex(e.albedo);
            m.SetTexture("_BaseMap", albedo);
            var normal = LoadTex(e.normal);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", e.normalScale <= 0 ? 1f : e.normalScale);
            SetKeyword(m, "_NORMALMAP", normal != null);

            var em = ToColor(e.emission, Color.black);
            bool emissive = em.maxColorComponent > 0.001f;
            // emissive parts (lamps, light bars) get an HDR boost so bloom picks them up
            m.SetColor("_EmissionColor", emissive ? em.gamma * 2.5f : Color.black);
            SetKeyword(m, "_EMISSION", emissive);
            m.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive
                                                 : MaterialGlobalIlluminationFlags.EmissiveIsBlack;

            bool transparent = e.alpha < 0.999f;
            m.SetFloat("_Surface", transparent ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", transparent ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : 1f);
            m.SetFloat("_DstBlend", transparent ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : 0f);
            m.SetFloat("_ZWrite", transparent ? 0f : 1f);
            SetKeyword(m, "_SURFACE_TYPE_TRANSPARENT", transparent);
            m.renderQueue = transparent ? (int)UnityEngine.Rendering.RenderQueue.Transparent : -1;
            m.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
            if (transparent) { var bc = m.GetColor("_BaseColor"); bc.a = e.alpha; m.SetColor("_BaseColor", bc); }

            // Nets/fins/leaves are thin single-sided cards in places: render both faces.
            bool twoSided = e.name == "M_Net" || e.name.StartsWith("M_Fin") || e.name == "M_PalmLeaf"
                            || e.name == "M_Seaweed" || e.name == "M_MangroveLeaf" || e.name == "M_Tarp";
            m.SetFloat("_Cull", twoSided ? 0f : 2f);

            m.enableInstancing = true;
        }

        static Texture2D LoadTex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{DLImportSettings.TexturesRoot}{name}.png");
        }

        static Color ToColor(float[] a, Color fallback)
        {
            if (a == null || a.Length < 3) return fallback;
            return new Color(a[0], a[1], a[2], 1f);
        }

        static void SetKeyword(Material m, string kw, bool on)
        {
            if (on) m.EnableKeyword(kw); else m.DisableKeyword(kw);
        }

        public static int RemapAllModels()
        {
            int count = 0;
            var guids = AssetDatabase.FindAssets("t:Model", new[] { DLImportSettings.ModelsRoot.TrimEnd('/') });
            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (RemapModel(path)) count++;
            }
            return count;
        }

        /// <summary>Remap embedded materials of one FBX to Assets/Materials/&lt;same name&gt;.mat.</summary>
        public static bool RemapModel(string path)
        {
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) return false;

            var names = new HashSet<string>();
            foreach (var r in AssetDatabase.LoadAllAssetsAtPath(path))
                if (r is Material mat) names.Add(mat.name);
            // already-remapped entries no longer show up as sub-assets: keep them in the set
            foreach (var kv in mi.GetExternalObjectMap())
                if (kv.Key.type == typeof(Material)) names.Add(kv.Key.name);

            bool changed = false;
            var missing = new List<string>();
            foreach (var n in names)
            {
                var target = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsRoot}/{n}.mat");
                if (target == null) { missing.Add(n); continue; }
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), n);
                var map = mi.GetExternalObjectMap();
                if (map.TryGetValue(id, out var cur) && cur == target) continue;
                mi.RemoveRemap(id);
                mi.AddRemap(id, target);
                changed = true;
            }
            if (missing.Count > 0)
                Debug.LogWarning($"[DL] {Path.GetFileName(path)}: no manifest material for {string.Join(", ", missing)}");
            if (changed) mi.SaveAndReimport();
            return changed;
        }

        public static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
