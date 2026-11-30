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
            BuildFont("Barlow-Bold.ttf", "Barlow-Bold SDF"); // titles (Cinzel read oddly in Indonesian, tester 2026-11-30)
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DLFontBuilder] Maritime TMP font assets built cleanly.");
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
