// Editor QA helper: lists readability problems of every visible TextMeshPro UI text on screen (Play Mode).
// Call DermagaLestari.EditorTools.DLTextAudit.Run("label") from Unity MCP execute_code.
// Checks: font size below the minimum (canvas reference units 1600x900), text overflowing its box (cut or spilling),
// and text that is not centred inside buttons, pills, badges, tiles and gauges.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    public static class DLTextAudit
    {
        public const float MinBody = 16f;     // smaller than this is hard to read at 1280x720 (MinFontFit = 16)
        static readonly string[] CentredParents = { "Btn", "Button", "Pill", "Tag", "Badge", "Tile", "Orb", "Tab", "Choice", "Medallion", "Banner", "Next", "Done" };
        static readonly HashSet<string> AllowedFonts = new HashSet<string>
        {
            "BarlowCondensed-SemiBold SDF",
            "Barlow-SemiBold SDF",
            "SpecialElite-Regular SDF"
        };

        public static string Run(string label)
        {
            var sb = new StringBuilder();
            sb.Append("== ").Append(label).Append('\n');
            int small = 0, overflow = 0, offCentre = 0, badFont = 0, total = 0;
            var seen = new HashSet<string>();
            foreach (var t in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude))
            {
                if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text) || t.color.a < 0.05f) continue;
                total++;
                t.ForceMeshUpdate();
                string path = Path(t.transform);
                float size = t.fontSize; // after ForceMeshUpdate this is the size actually drawn (also with auto-size)
                var rt = t.rectTransform.rect;
                var issues = new List<string>();
                string fn = t.font != null ? t.font.name : "null";
                if (!AllowedFonts.Contains(fn)) { issues.Add("font " + fn); badFont++; }
                if (size < MinBody) { issues.Add("kecil " + size.ToString("0")); small++; }
                bool spills = t.isTextOverflowing || t.preferredWidth > rt.width + 2f && t.textWrappingMode == TextWrappingModes.NoWrap
                              || t.preferredHeight > rt.height + 2f;
                if (spills) { issues.Add($"meluap {t.preferredWidth:0}x{t.preferredHeight:0} > {rt.width:0}x{rt.height:0}"); overflow++; }
                if (InCentredParent(path) && !IsCentred(t.alignment)) { issues.Add("tidak center (" + t.alignment + ")"); offCentre++; }
                if (issues.Count == 0) continue;
                string key = path + string.Join(",", issues);
                if (!seen.Add(key)) continue;
                string txt = t.text.Replace("\n", " / ");
                if (txt.Length > 36) txt = txt.Substring(0, 36) + "...";
                sb.Append("- ").Append(path).Append(" '").Append(txt).Append("': ").Append(string.Join("; ", issues)).Append('\n');
            }
            sb.Append($"total {total}, kecil {small}, meluap {overflow}, tidak center {offCentre}, font salah {badFont}\n");
            return sb.ToString();
        }

        static bool IsCentred(TextAlignmentOptions a) =>
            a == TextAlignmentOptions.Center || a == TextAlignmentOptions.Midline || a == TextAlignmentOptions.CenterGeoAligned
            || a == TextAlignmentOptions.Capline || a == TextAlignmentOptions.Baseline || a == TextAlignmentOptions.Top || a == TextAlignmentOptions.Bottom;

        static bool InCentredParent(string path)
        {
            // only the direct owner (last two segments) decides: a long description inside a tile may be left aligned
            if (path.Contains("MenuList")) return false; // cinematic main menu is right aligned on purpose
            var parts = path.Split('/');
            int from = Mathf.Max(0, parts.Length - 3);
            for (int i = from; i < parts.Length - 1; i++)
                foreach (var key in CentredParents) if (parts[i].Contains(key)) return true;
            return false;
        }

        static string Path(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; t != null && i < 4; i++, t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }
    }
}
#endif
