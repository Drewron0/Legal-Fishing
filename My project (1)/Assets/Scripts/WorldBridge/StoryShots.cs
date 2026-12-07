// Story camera shots. They are authored as cameras in Blender/Cerita_Adegan.blend and exported to
// Resources/Story/StoryShots.json by its Ekspor_ke_Unity script: edit them in Blender, not here.
// This file only reads them, chooses one for a dialogue line and plays its frames.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    [Serializable]
    public class ShotFrame
    {
        public Vector3 p, f, u; // camera position, forward and up, in the anchor's own space
        public float fov;
    }

    [Serializable]
    public class LineGesture
    {
        public string baris, gerak; // "<nodeId>_<line>" and the clip the speaker plays on it
    }

    [Serializable]
    public class StoryShot
    {
        public string name, anchor;
        public float masuk = 1f; // seconds to glide into this shot
        public float fps = 24f;
        public string gerak;     // the clip played on lines without their own
        public List<LineGesture> gerakBaris = new List<LineGesture>();
        public List<ShotFrame> frames = new List<ShotFrame>();
    }

    public static class StoryShots
    {
        [Serializable]
        class ShotFile { public List<StoryShot> shots = new List<StoryShot>(); }

        public static List<StoryShot> Parse(string json)
        {
            var file = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<ShotFile>(json);
            return file != null && file.shots != null ? file.shots : new List<StoryShot>();
        }

        /// <summary>Scene object a shot is attached to (the Jangkar_ empties in Blender).</summary>
        public static string AnchorObjectName(string anchor)
        {
            switch (anchor)
            {
                case "sabar": return "NPC_PakSabar";
                case "sari": return "NPC_MbakSari";
                case "larasati": return "NPC_Larasati";
                case "darma": return "NPC_Darma";
                case "kapal": return "KM_HARAPAN_II";
                case "pukat": return "Trawler_Pukat";
                default: return null;
            }
        }

        /// <summary>Shot_&lt;nodeId&gt;_&lt;line&gt; wins, then the speaker's own shot; someone who is not in this scene
        /// is heard over the radio. Shots whose anchor is missing are skipped.</summary>
        public static StoryShot Pick(List<StoryShot> shots, string nodeId, int line, string npcId, Func<string, bool> hasAnchor)
        {
            return Usable(shots, "Shot_" + nodeId + "_" + line, hasAnchor)
                   ?? Usable(shots, "Shot_" + npcId, hasAnchor)
                   ?? Usable(shots, npcId == "narator" ? "Shot_narator" : "Shot_radio", hasAnchor);
        }

        /// <summary>Clip the speaker plays on this line: the line's own gesture on the speaker's camera, then the
        /// gesture of the camera on screen, then the speaker's usual one.</summary>
        public static string Gesture(List<StoryShot> shots, StoryShot shot, string nodeId, int line, string npcId)
        {
            var own = shots.Find(s => s.name == "Shot_" + npcId);
            if (own != null)
            {
                string key = nodeId + "_" + line;
                foreach (var g in own.gerakBaris)
                    if (g.baris == key) return g.gerak;
            }
            if (shot != null && !string.IsNullOrEmpty(shot.gerak)) return shot.gerak;
            if (own != null && !string.IsNullOrEmpty(own.gerak)) return own.gerak;
            return World.NpcGesture.Idle;
        }

        static StoryShot Usable(List<StoryShot> shots, string name, Func<string, bool> hasAnchor)
        {
            for (int i = 0; i < shots.Count; i++)
                if (shots[i].name == name && shots[i].frames.Count > 0 && hasAnchor(shots[i].anchor)) return shots[i];
            return null;
        }

        /// <summary>Where the camera is <paramref name="s"/> (0..1, already eased) of the way between two views.</summary>
        public static Vector3 Travel(Vector3 from, Vector3 to, float s)
        {
            // long trips arc over the lamp posts (4.4 m): rise early, cross at about 5.5 m, come down late
            float lift = Mathf.Max(0f, CruiseHeight - (from.y + to.y) * 0.5f) * Mathf.Clamp01((Vector3.Distance(from, to) - 6f) / 6f);
            float arc = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(s * Mathf.PI)), 0.6f);
            return Vector3.Lerp(from, to, s) + Vector3.up * (arc * lift);
        }

        const float CruiseHeight = 5.5f;

        /// <summary>World camera pose at <paramref name="seconds"/> into the shot; the last frame is held. Only the
        /// anchor's heading is used, so a boat rolling on the waves does not tilt the picture.</summary>
        public static Pose Sample(StoryShot shot, float seconds, Vector3 anchorPos, float anchorYaw, out float fov)
        {
            int last = shot.frames.Count - 1;
            float at = Mathf.Clamp(seconds * shot.fps, 0f, last);
            int i = Mathf.Min((int)at, last);
            var a = shot.frames[i];
            var b = shot.frames[Mathf.Min(i + 1, last)];
            float t = at - i;

            var heading = Quaternion.Euler(0f, anchorYaw, 0f);
            fov = Mathf.Lerp(a.fov, b.fov, t);
            return new Pose(anchorPos + heading * Vector3.Lerp(a.p, b.p, t),
                heading * Quaternion.Slerp(Quaternion.LookRotation(a.f, a.u), Quaternion.LookRotation(b.f, b.u), t));
        }
    }
}
