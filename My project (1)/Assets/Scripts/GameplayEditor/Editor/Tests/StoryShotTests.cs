// EditMode tests for the story camera shots authored in Blender (Blender/Cerita_Adegan.blend).
#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace DermagaLestari.Tests
{
    public class StoryShotTests
    {
        static StoryShot Shot(string name, string anchor, params ShotFrame[] frames) =>
            new StoryShot { name = name, anchor = anchor, masuk = 1f, fps = 10f, frames = new List<ShotFrame>(frames) };

        static ShotFrame Frame(Vector3 p, float fov = 30f) =>
            new ShotFrame { p = p, f = Vector3.back, u = Vector3.up, fov = fov };

        static List<StoryShot> Library() => new List<StoryShot>
        {
            Shot("Shot_sabar", "sabar", Frame(Vector3.zero)),
            Shot("Shot_darma", "darma", Frame(Vector3.zero)),
            Shot("Shot_radio", "kapal", Frame(Vector3.zero)),
            Shot("Shot_narator", "kapal", Frame(Vector3.zero)),
            Shot("Shot_DAY3_X_1", "pukat", Frame(Vector3.zero)),
        };

        [Test]
        public void Pick_Prefers_Line_Override_Then_Speaker()
        {
            Assert.AreEqual("Shot_DAY3_X_1", StoryShots.Pick(Library(), "DAY3_X", 1, "sabar", a => true).name);
            Assert.AreEqual("Shot_sabar", StoryShots.Pick(Library(), "DAY3_X", 0, "sabar", a => true).name);
            // the override's boat is not in this scene: fall back to the speaker
            Assert.AreEqual("Shot_sabar", StoryShots.Pick(Library(), "DAY3_X", 1, "sabar", a => a != "pukat").name);
        }

        [Test]
        public void Pick_Uses_Radio_When_Speaker_Is_Not_There()
        {
            System.Func<string, bool> atSea = a => a == "kapal" || a == "pukat";
            Assert.AreEqual("Shot_radio", StoryShots.Pick(Library(), "DAY5", 1, "darma", atSea).name);
            Assert.AreEqual("Shot_narator", StoryShots.Pick(Library(), "DAY5", 0, "narator", atSea).name);
            Assert.IsNull(StoryShots.Pick(Library(), "DAY5", 0, "darma", a => false));
        }

        [Test]
        public void Sample_Interpolates_Holds_And_Follows_The_Anchor()
        {
            var shot = Shot("Shot_a", "sabar", Frame(new Vector3(0f, 1f, 2f), 30f), Frame(new Vector3(0f, 1f, 4f), 40f));
            var anchor = new Vector3(10f, 0f, 5f);

            var start = StoryShots.Sample(shot, 0f, anchor, 90f, out float fov);
            Assert.Less(Vector3.Distance(new Vector3(12f, 1f, 5f), start.position), 0.001f);
            Assert.AreEqual(30f, fov, 0.001f);
            // local "back" turned 90 degrees looks toward -X, at the anchor
            Assert.Less(Vector3.Angle(Vector3.left, start.rotation * Vector3.forward), 0.1f);

            var mid = StoryShots.Sample(shot, 0.05f, anchor, 90f, out fov);
            Assert.Less(Vector3.Distance(new Vector3(13f, 1f, 5f), mid.position), 0.001f);
            Assert.AreEqual(35f, fov, 0.001f);

            var late = StoryShots.Sample(shot, 99f, anchor, 90f, out fov);
            Assert.Less(Vector3.Distance(new Vector3(14f, 1f, 5f), late.position), 0.001f);
            Assert.AreEqual(40f, fov, 0.001f);
        }

        [Test]
        public void Gesture_Prefers_Line_Then_Shot_Then_Speaker()
        {
            var shots = Library();
            var sabar = shots[0];
            var over = shots[4];
            sabar.gerak = "bicara1";
            sabar.gerakBaris.Add(new LineGesture { baris = "DAY3_X_1", gerak = "tunjuk" });
            over.gerak = "cemas";

            Assert.AreEqual("tunjuk", StoryShots.Gesture(shots, over, "DAY3_X", 1, "sabar"));
            Assert.AreEqual("cemas", StoryShots.Gesture(shots, over, "DAY3_X", 0, "sabar"));
            Assert.AreEqual("bicara1", StoryShots.Gesture(shots, sabar, "DAY3_X", 0, "sabar"));
            Assert.AreEqual("diam", StoryShots.Gesture(shots, shots[1], "DAY3_X", 0, "darma"));
            Assert.AreEqual("diam", StoryShots.Gesture(shots, null, "DAY3_X", 0, "narator"));
        }

        [Test]
        public void Exported_Gestures_Name_Clips_The_Speaker_Has()
        {
            var shots = StoryShots.Parse(Resources.Load<TextAsset>("Story/StoryShots").text);
            var story = new StoryManager().Database;
            var spoken = new HashSet<string>();
            int gestures = 0;

            foreach (var node in story.storyNodes)
                for (int i = 0; i < node.lines.Count; i++)
                {
                    string who = node.lines[i].npcId;
                    spoken.Add("Shot_" + who + "/" + node.nodeId + "_" + i);
                    string person = StoryShots.AnchorObjectName(who);
                    if (person == null) continue; // the narrator has no body

                    var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/" + person + ".fbx");
                    var shot = StoryShots.Pick(shots, node.nodeId, i, who, a => true);
                    string gesture = StoryShots.Gesture(shots, shot, node.nodeId, i, who);
                    Assert.IsNotNull(model.GetComponent<Animation>().GetClip(gesture),
                        node.nodeId + " baris " + i + ": " + person + " tidak punya klip " + gesture);
                    if (gesture != "diam") gestures++;
                }

            foreach (var shot in shots)
                foreach (var g in shot.gerakBaris)
                    Assert.IsTrue(spoken.Contains(shot.name + "/" + g.baris),
                        shot.name + ": gerak_" + g.baris + " bukan baris yang diucapkan tokoh itu");
            Assert.Greater(gestures, 0, "belum ada properti gerak pada kamera di Cerita_Adegan.blend");
        }

        [Test]
        public void Exported_Shots_Cover_Every_Speaker_And_Overrides_Point_At_Real_Lines()
        {
            var asset = Resources.Load<TextAsset>("Story/StoryShots");
            Assert.IsNotNull(asset, "jalankan Ekspor_ke_Unity di Blender/Cerita_Adegan.blend");
            var shots = StoryShots.Parse(asset.text);
            var story = new StoryManager().Database;

            foreach (var shot in shots)
            {
                Assert.Greater(shot.frames.Count, 0, shot.name);
                Assert.IsNotNull(StoryShots.AnchorObjectName(shot.anchor), shot.name + ": jangkar " + shot.anchor);
            }
            foreach (var node in story.storyNodes)
                for (int i = 0; i < node.lines.Count; i++)
                    Assert.IsNotNull(StoryShots.Pick(shots, node.nodeId, i, node.lines[i].npcId, a => true),
                        node.nodeId + " baris " + i);

            var speakers = new HashSet<string> { "radio", "narator" };
            var lines = new HashSet<string>();
            foreach (var node in story.storyNodes)
                for (int i = 0; i < node.lines.Count; i++)
                {
                    speakers.Add(node.lines[i].npcId);
                    lines.Add(node.nodeId + "_" + i);
                }
            foreach (var shot in shots)
            {
                string key = shot.name.Substring("Shot_".Length);
                Assert.IsTrue(speakers.Contains(key) || lines.Contains(key), shot.name + " tidak menunjuk tokoh atau baris yang ada");
            }
            foreach (var who in speakers)
                Assert.IsTrue(shots.Exists(s => s.name == "Shot_" + who), "belum ada Shot_" + who);
        }
    }
}
#endif
