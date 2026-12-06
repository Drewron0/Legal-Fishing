using System.IO;
using UnityEditor;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    /// <summary>Fixed-size screenshot of a scene camera (independent of the Game view size). Used for visual checks.</summary>
    public static class DLCapture
    {
        public const string OutDir = "Captures";

        [MenuItem("Dermaga Lestari/Capture Main Camera (1600x900)", priority = 40)]
        public static void CaptureMenu() => Debug.Log("[DL] Captured " + Capture(null, 1600, 900, null));

        static readonly string[] Scenes = { "DockScene", "CoralReefScene", "OpenSeaScene", "SeagrassBayScene", "DeepTrenchScene" };

        [MenuItem("Dermaga Lestari/Capture All Scenes", priority = 41)]
        public static void CaptureAllMenu() => Debug.Log("[DL] Captured:\n" + CaptureAll());

        /// <summary>Opens each built scene and captures its main camera. Returns the file list.</summary>
        public static string CaptureAll()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var s in Scenes)
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Scenes/{s}.unity");
                sb.AppendLine(Capture(null, 1600, 900, s));
            }
            return sb.ToString();
        }

        /// <summary>Renders <paramref name="cam"/> (default Camera.main) to a PNG under &lt;project&gt;/Captures. Returns the path.</summary>
        public static string Capture(Camera cam, int w, int h, string fileName)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return null;
            Directory.CreateDirectory(OutDir);
            var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 24) { msaaSamples = 1, sRGB = true });
            var prevTarget = cam.targetTexture; var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = prevTarget; RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            if (string.IsNullOrEmpty(fileName)) fileName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string path = Path.Combine(OutDir, fileName + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return Path.GetFullPath(path);
        }
    }
}
