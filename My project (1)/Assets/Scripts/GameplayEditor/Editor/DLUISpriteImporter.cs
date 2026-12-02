using UnityEditor;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    /// <summary>
    /// Ensures every PNG under Assets/Resources/UI/ imports as a crisp Sprite
    /// with 9-slice borders automatically configured on framed panels/buttons/pills.
    /// </summary>
    public class DLUISpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string norm = assetPath.Replace('\\', '/');
            if (!norm.StartsWith("Assets/Resources/UI/")) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            // Round sprites, icons and thumbnails are drawn much smaller than their source: without mipmaps thin rings
            // shimmer and partly vanish (tester 2026-11-30: "lingkaran merah kadang menipis dan hilang").
            string file = System.IO.Path.GetFileName(norm);
            bool shrinks = norm.Contains("/Icons/") || norm.Contains("/Thumbnails/") || file.StartsWith("ui_circle") || file.StartsWith("circ3d")
                           || file.StartsWith("ui_cast") || file.StartsWith("ui_orb") || file.StartsWith("ui_ring") || file.StartsWith("ui_medallion")
                           || file.StartsWith("ui_reel") || file.StartsWith("ui_dial") || file.StartsWith("ui_needle");
            ti.mipmapEnabled = shrinks;
            ti.alphaIsTransparency = true;
            ti.filterMode = shrinks ? FilterMode.Trilinear : FilterMode.Bilinear;
            ti.wrapMode = norm.EndsWith("ui_wood_planks_bg.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;

            if (norm.EndsWith("ui_wood_panel.png") || norm.EndsWith("ui_wood_board.png")) settings.spriteBorder = new Vector4(36, 36, 36, 36);
            else if (norm.EndsWith("ui_wood_panel_tackle.png")) settings.spriteBorder = new Vector4(30, 30, 30, 30);
            else if (norm.EndsWith("ui_wood_slot.png")) settings.spriteBorder = new Vector4(20, 20, 20, 20);
            else if (norm.EndsWith("ui_parchment_card.png")) settings.spriteBorder = new Vector4(26, 26, 26, 26);
            else if (norm.EndsWith("ui_wood_header.png") || norm.EndsWith("ui_wood_bar.png")) settings.spriteBorder = new Vector4(44, 20, 44, 20);
            else if (norm.EndsWith("ui_btn_wood.png")) settings.spriteBorder = new Vector4(22, 22, 22, 24);
            else if (norm.EndsWith("ui_tab_wood.png")) settings.spriteBorder = new Vector4(20, 6, 20, 20);
            else if (norm.EndsWith("ui_wood_pill.png")) settings.spriteBorder = new Vector4(28, 14, 28, 14);
            // 3D plates, buttons and leather (generate_ui_badges.py, 2026-12-01/02): without these the importer zeroed
            // their 9-slice borders, so plates, wide buttons and the book leather were stretched as one picture
            else if (norm.Contains("/Badges/badge_")) settings.spriteBorder = new Vector4(40, 30, 40, 30);
            else if (norm.EndsWith("/Badges/btn_round.png")) settings.spriteBorder = new Vector4(46, 44, 46, 44);
            else if (norm.Contains("/Badges/btn3d_")) settings.spriteBorder = new Vector4(48, 48, 48, 48);
            else if (norm.EndsWith("/Badges/leather_base.png") || norm.EndsWith("/Badges/leather_stitch.png")) settings.spriteBorder = new Vector4(40, 40, 40, 40);
            else if (norm.EndsWith("/Badges/leather_cover.png")) settings.spriteBorder = new Vector4(64, 64, 64, 64);
            else settings.spriteBorder = Vector4.zero;

            ti.SetTextureSettings(settings);
        }

        [MenuItem("Dermaga Lestari/UI/Reimport UI Sprites")]
        public static void ReimportAllUISprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/UI" });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            AssetDatabase.Refresh();
            Debug.Log($"[DLUISpriteImporter] Reimported {guids.Length} UI sprites.");
        }
    }
}
