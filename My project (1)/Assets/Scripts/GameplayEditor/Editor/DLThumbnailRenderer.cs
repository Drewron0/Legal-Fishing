using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    /// <summary>
    /// Renders clean transparent PNG thumbnails for all 3D species, gears, and boat/NPC medallions
    /// into Assets/Resources/UI/Thumbnails/ using dual-background alpha matting (URP-safe).
    /// </summary>
    // Runs only from the menu (user 2026-12-01: generators run when asked, never by themselves on editor start).
    public static class DLThumbnailRenderer
    {
        const string OutFolder = "Assets/Resources/UI/Thumbnails";
        const string MarkerFile = "Assets/Resources/UI/Thumbnails/.thumbnails_v1";
        const int CaptureSize = 512;
        const int OutSize = 256;
        const float PortraitHalfHeight = 0.33f;

        [MenuItem("Dermaga Lestari/UI/Render 3D Thumbnails")]
        public static void RenderAllThumbnails()
        {
            Directory.CreateDirectory(OutFolder);

            var targets = new List<(string prefabName, string outName, Vector3 eulerOffset, float fillFraction)>();

            // All 18 species (snout is local +Z -> yaw +90 faces snout RIGHT when camera looks toward +Z)
            foreach (var sp in GameDatabase.Species)
            {
                bool topThreeQuarter = sp.modelId == "Fish_Penyu" || sp.modelId == "Fauna_PariManta";
                // straight side view, snout right (tester 2026-11-30: tilted thumbnails made some fish look thin)
                Vector3 rot = topThreeQuarter
                    ? new Vector3(32f, 54f, -8f)
                    : new Vector3(0f, 90f, 0f);
                // flat crustaceans read best from above (field-guide view); the 3/4 view made them thin diagonal slivers
                if (sp.modelId == "Fish_Rajungan")
                    rot = Quaternion.Euler(-62f, 0f, 0f).eulerAngles;                                    // claws up
                else if (sp.modelId == "Fish_LobsterPasir" || sp.modelId == "Fish_Cumi" || topThreeQuarter) // flat animals: from above, head right
                    rot = (Quaternion.Euler(0f, 0f, -90f) * Quaternion.Euler(-62f, 0f, 0f)).eulerAngles; // head right
                targets.Add((sp.modelId, sp.modelId, rot, 0.86f));
            }

            // Key gear & menu medallion models
            targets.Add(("Gear_PancingUlur", "Gear_PancingUlur", new Vector3(18f, 45f, -18f), 0.82f));
            targets.Add(("Gear_Ganco", "Gear_Ganco", new Vector3(16f, 48f, -14f), 0.82f));
            targets.Add(("Gear_BubuLipat", "Gear_BubuLipat", new Vector3(24f, 40f, 0f), 0.82f));
            targets.Add(("Gear_JaringMataRapat", "Gear_JaringMataRapat", new Vector3(24f, 42f, 0f), 0.82f));
            targets.Add(("Gear_BomPotasium", "Gear_BomPotasium", new Vector3(20f, 38f, -6f), 0.80f));
            targets.Add(("Gear_JigCumi", "Gear_JigCumi", new Vector3(14f, 65f, -15f), 0.80f));
            targets.Add(("Gear_Bobber", "Gear_Bobber", new Vector3(18f, 35f, -10f), 0.80f));
            targets.Add(("Gear_Serok", "Gear_Serok", new Vector3(26f, 45f, -12f), 0.80f));
            targets.Add(("Boat_PerahuPancing", "Menu_SailBoat", new Vector3(16f, 132f, 0f), 0.92f));
            targets.Add(("NPC_Raka", "Menu_Raka", new Vector3(10f, 162f, 0f), 0.88f));
            targets.Add(("NPC_PakSabar", "NPC_PakSabar", new Vector3(8f, 165f, 0f), 0.90f));
            targets.Add(("NPC_Larasati", "NPC_Larasati", new Vector3(8f, 165f, 0f), 0.90f));
            targets.Add(("NPC_Darma", "NPC_Darma", new Vector3(8f, 165f, 0f), 0.90f));
            targets.Add(("NPC_MbakSari", "NPC_MbakSari", new Vector3(8f, 165f, 0f), 0.90f));
            targets.Add(("NPC_Raka", "NPC_Raka", new Vector3(8f, 165f, 0f), 0.90f));
            targets.Add(("Prop_SortingTable", "Prop_SortingTable", new Vector3(22f, 140f, 0f), 0.84f));
            targets.Add(("Trash", "Prop_Trash", new Vector3(22f, 45f, 0f), 0.82f));

            var camGo = new GameObject("__DLThumbCam");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = false;
            cam.fieldOfView = 28f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;

            var keyGo = new GameObject("__DLThumbKeyLight");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.65f;
            key.color = new Color(1.0f, 0.96f, 0.88f);
            keyGo.transform.rotation = Quaternion.Euler(34f, -38f, 0f);

            var fillGo = new GameObject("__DLThumbFillLight");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.85f;
            fill.color = new Color(0.72f, 0.90f, 1.0f);
            fillGo.transform.rotation = Quaternion.Euler(-20f, 140f, 0f);

            var rtBlack = new RenderTexture(CaptureSize, CaptureSize, 24, RenderTextureFormat.ARGB32);
            var rtWhite = new RenderTexture(CaptureSize, CaptureSize, 24, RenderTextureFormat.ARGB32);

            int rendered = 0;
            try
            {
                var seen = new HashSet<string>();
                foreach (var (prefabName, outName, euler, fillFraction) in targets)
                {
                    if (!seen.Add(outName)) continue;
                    string prefabPath = FindPrefabPath(prefabName);
                    if (string.IsNullOrEmpty(prefabPath))
                    {
                        Debug.LogWarning($"[DLThumbnailRenderer] Prefab not found: {prefabName}");
                        continue;
                    }

                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (prefab == null) continue;

                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    inst.transform.position = new Vector3(9500f, 9500f, 9500f);
                    inst.transform.rotation = Quaternion.Euler(euler);

                    var bounds = ComputeBounds(inst);
                    float maxHalfSpan = Mathf.Max(0.08f, Mathf.Max(bounds.extents.x, bounds.extents.y));
                    float halfTan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    float dist = (maxHalfSpan / (fillFraction * halfTan)) + bounds.extents.z;
                    var focus = bounds.center;
                    var camLift = maxHalfSpan * 0.04f;
                    // NPC_ thumbnails are dialogue portraits: frame head and shoulders (metres below the top of the model)
                    if (outName.StartsWith("NPC_"))
                    {
                        focus.y = bounds.max.y - PortraitHalfHeight;
                        camLift = 0f;
                        dist = PortraitHalfHeight / halfTan;
                    }
                    cam.transform.position = focus + new Vector3(0f, camLift, -dist);
                    cam.transform.LookAt(focus);

                    cam.backgroundColor = Color.black;
                    cam.targetTexture = rtBlack;
                    cam.Render();
                    var texB = ReadRT(rtBlack);

                    cam.backgroundColor = Color.white;
                    cam.targetTexture = rtWhite;
                    cam.Render();
                    var texW = ReadRT(rtWhite);

                    var matted = MatteAndDownsample(texB, texW);
                    File.WriteAllBytes($"{OutFolder}/{outName}.png", matted.EncodeToPNG());

                    Object.DestroyImmediate(texB);
                    Object.DestroyImmediate(texW);
                    Object.DestroyImmediate(matted);
                    Object.DestroyImmediate(inst);
                    rendered++;
                }
            }
            finally
            {
                cam.targetTexture = null;
                rtBlack.Release();
                rtWhite.Release();
                Object.DestroyImmediate(rtBlack);
                Object.DestroyImmediate(rtWhite);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(keyGo);
                Object.DestroyImmediate(fillGo);
            }

            File.WriteAllText(MarkerFile, "v1");
            AssetDatabase.Refresh();
            Debug.Log($"[DLThumbnailRenderer] Rendered {rendered} thumbnails into {OutFolder}.");
        }

        static string FindPrefabPath(string name)
        {
            string[] guids = AssetDatabase.FindAssets($"{name} t:Prefab", new[] { "Assets/Prefabs" });
            foreach (var g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetFileNameWithoutExtension(p) == name) return p;
            }
            return null;
        }

        static Bounds ComputeBounds(GameObject root)
        {
            // a rigged person's stored bounds cover every gesture; frame the pose that is actually drawn
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.updateWhenOffscreen = true;
            var rends = root.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(root.transform.position, Vector3.one * 0.5f);
            var b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        static Texture2D ReadRT(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(CaptureSize, CaptureSize, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, CaptureSize, CaptureSize), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            return t;
        }

        static Texture2D MatteAndDownsample(Texture2D blackBg, Texture2D whiteBg)
        {
            var pb = blackBg.GetPixels();
            var pw = whiteBg.GetPixels();
            var full = new Color[pb.Length];
            for (int i = 0; i < pb.Length; i++)
            {
                float diff = ((pw[i].r - pb[i].r) + (pw[i].g - pb[i].g) + (pw[i].b - pb[i].b)) / 3f;
                float a = Mathf.Clamp01(1f - diff);
                if (a < 0.02f) { full[i] = new Color(0, 0, 0, 0); continue; }
                full[i] = new Color(
                    Mathf.Clamp01(pb[i].r / a),
                    Mathf.Clamp01(pb[i].g / a),
                    Mathf.Clamp01(pb[i].b / a),
                    a
                );
            }

            // 2x2 box downsample 512 -> 256
            var dst = new Texture2D(OutSize, OutSize, TextureFormat.RGBA32, false);
            var outPx = new Color[OutSize * OutSize];
            for (int y = 0; y < OutSize; y++)
            {
                for (int x = 0; x < OutSize; x++)
                {
                    int sx = x * 2, sy = y * 2;
                    Color c = (full[sy * CaptureSize + sx] + full[sy * CaptureSize + sx + 1] +
                               full[(sy + 1) * CaptureSize + sx] + full[(sy + 1) * CaptureSize + sx + 1]) * 0.25f;
                    outPx[y * OutSize + x] = c;
                }
            }
            dst.SetPixels(outPx);
            dst.Apply();
            return dst;
        }
    }
}
