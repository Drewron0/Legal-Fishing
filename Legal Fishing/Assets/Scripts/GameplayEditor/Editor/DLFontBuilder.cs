using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace DermagaLestari.EditorTools
{
    /// <summary>
    /// Builds crisp 2048x2048 SDF TextMeshPro Font Assets under Assets/Resources/Fonts/
    /// from the maritime OFL fonts under Assets/Fonts/Maritime/.
    /// </summary>
    public static class DLFontBuilder
    {
        const string SrcDir = "Assets/Fonts/Maritime";
        const string OutDir = "Assets/Resources/Fonts";

        [MenuItem("Dermaga Lestari/UI/Build Maritime TMP Fonts")]
        public static void BuildAllFonts()
        {
            Directory.CreateDirectory(OutDir);
            BuildFont("Barlow-SemiBold.ttf", "Barlow-SemiBold SDF");
            BuildFont("BarlowCondensed-SemiBold.ttf", "BarlowCondensed-SemiBold SDF");
            BuildFont("CinzelDecorative-Bold.ttf", "CinzelDecorative-Bold SDF");
            BuildFont("Barlow-Bold.ttf", "Barlow-Bold SDF");
            BuildFont("SairaStencilOne-Regular.ttf", "SairaStencilOne-Regular SDF"); // headings (user 2026-12-01)
            MatchLineMetrics("SairaStencilOne-Regular SDF", "Barlow-SemiBold SDF");
            BuildFont("Alegreya.ttf", "Alegreya SDF");                       // body text (user 2026-12-01)
            MatchLineMetrics("Alegreya SDF", "Barlow-SemiBold SDF");
            BuildFont("SpecialElite-Regular.ttf", "SpecialElite-Regular SDF"); // typewriter for documents
            BuildFont("Domine.ttf", "Domine SDF");                           // body text (user 2026-12-02)
            MatchLineMetrics("Domine SDF", "Barlow-SemiBold SDF");
            BuildFont("AlfaSlabOne-Regular.ttf", "AlfaSlabOne-Regular SDF"); // headings (user 2026-12-02)
            MatchLineMetrics("AlfaSlabOne-Regular SDF", "Barlow-SemiBold SDF");
            BuildFont("NewRocker-Regular.ttf", "NewRocker-Regular SDF");     // headings (user's pick 2026-12-02)
            MatchLineMetrics("NewRocker-Regular SDF", "Barlow-SemiBold SDF"); // titles (Cinzel read oddly in Indonesian, tester 2026-11-30)
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DLFontBuilder] Maritime TMP font assets built cleanly.");
        }

        /// <summary>Gives a heading font the body font's line box (Saira Stencil reserves 31% more height than Barlow with
        /// the same cap height): otherwise one-line headings overflow their 22 px rows and TMP hides them (2026-12-01).</summary>
        public static void MatchLineMetrics(string assetName, string referenceName)
        {
            var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{OutDir}/{assetName}.asset");
            var r = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{OutDir}/{referenceName}.asset");
            if (f == null || r == null) return;
            var fi = f.faceInfo; var ri = r.faceInfo;
            float k = fi.pointSize / Mathf.Max(1f, ri.pointSize);
            fi.ascentLine = ri.ascentLine * k; fi.descentLine = ri.descentLine * k; fi.lineHeight = ri.lineHeight * k;
            f.faceInfo = fi;
            EditorUtility.SetDirty(f);
            AssetDatabase.SaveAssets();
        }

        static void BuildFont(string ttfName, string assetName)
        {
            string ttfPath = $"{SrcDir}/{ttfName}";
            string dstPath = $"{OutDir}/{assetName}.asset";

            var srcFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (srcFont == null)
            {
                Debug.LogWarning($"[DLFontBuilder] Source font not found: {ttfPath}");
                return;
            }

            // Delete stale asset if rebuilding so sub-assets (atlas/material) replace cleanly
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dstPath) != null)
                AssetDatabase.DeleteAsset(dstPath);

            var tmp = TMP_FontAsset.CreateFontAsset(srcFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            if (tmp == null)
            {
                Debug.LogError($"[DLFontBuilder] Failed CreateFontAsset for {ttfName}");
                return;
            }
            tmp.name = assetName;

            // Pre-populate ASCII + common maritime punctuation so first frame has zero hitch
            string preload = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,;:!?+-*/=()[]{}<>%&'\"|_#@$";
            tmp.TryAddCharacters(preload, out _);

            AssetDatabase.CreateAsset(tmp, dstPath);
            if (tmp.atlasTexture != null)
            {
                tmp.atlasTexture.name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(tmp.atlasTexture, tmp);
            }
            if (tmp.material != null)
            {
                tmp.material.name = assetName + " Material";
                AssetDatabase.AddObjectToAsset(tmp.material, tmp);
            }
            EditorUtility.SetDirty(tmp);
        }
    }
}
