// EditMode tests for the acted story scenes authored in Blender (Blender/Cerita_Adegan.blend -> Story/Cutscenes/*.json).
#if UNITY_EDITOR
using System.Collections.Generic;
using DermagaLestari.World;
using NUnit.Framework;
using UnityEngine;

namespace DermagaLestari.Tests
{
    public class CutsceneTests
    {
        static CamSample Cam(float x, bool cut = false) =>
            new CamSample { p = new Vector3(x, 1f, 0f), f = Vector3.forward, u = Vector3.up, fov = 30f, potong = cut };

        static PoseSample At(float x, bool shown = true) =>
            new PoseSample { p = new Vector3(x, 0f, 0f), f = Vector3.forward, u = Vector3.up, tampil = shown };

        [Test]
        public void Camera_Blends_Between_Samples_And_Holds_The_Last()
        {
            var scene = new Cutscene { fps = 10f, kamera = new List<CamSample> { Cam(0f), Cam(2f) } };
            Assert.AreEqual(1f, scene.CameraAt(0.05f, out _).position.x, 0.001f);
            Assert.AreEqual(2f, scene.CameraAt(9f, out _).position.x, 0.001f);
        }

        [Test]
        public void Camera_Cut_Is_Not_Blended_Into()
        {
            var scene = new Cutscene { fps = 10f, kamera = new List<CamSample> { Cam(0f), Cam(8f, true) } };
            Assert.AreEqual(0f, scene.CameraAt(0.09f, out _).position.x, 0.001f);
            Assert.AreEqual(8f, scene.CameraAt(0.1f, out _).position.x, 0.001f);
        }

        [Test]
        public void Actor_Does_Not_Slide_In_From_Where_It_Was_Hidden()
        {
            var actor = new CutsceneActor { jalur = new List<PoseSample> { At(0f, false), At(6f) } };
            var scene = new Cutscene { fps = 10f };
            var pose = scene.ActorAt(actor, 0.05f, out _, out bool visible);
            Assert.IsFalse(visible);
            Assert.AreEqual(0f, pose.position.x, 0.001f);
        }

        static IEnumerable<Cutscene> Exported()
        {
            foreach (var file in Resources.LoadAll<TextAsset>(Cutscene.Folder.TrimEnd('/')))
                yield return Cutscene.Parse(file.text);
        }

        [Test]
        public void Every_Ending_Has_A_Scene()
        {
            foreach (var id in new[] { "ENDING_A", "ENDING_B", "ENDING_C", "ENDING_D" })
                Assert.IsNotEmpty(CutscenePlayer.Parts(id), id);
        }

        [Test]
        public void Exported_Scenes_Are_Playable()
        {
            var registry = StageRegistry.Load();
            Assert.IsNotNull(registry, "StageRegistry: menu Dermaga Lestari/2 Build Prefabs");
            foreach (var scene in Exported())
            {
                Assert.IsNotNull(scene, "berkas adegan rusak");
                Assert.That(scene.durasi, Is.InRange(5f, 25f), scene.id);
                Assert.Greater(scene.kamera.Count, scene.durasi * scene.fps - 1f, scene.id + ": kamera putus");
                foreach (var actor in scene.peran)
                {
                    bool spawned = string.IsNullOrEmpty(actor.objek);
                    var prefab = spawned ? registry.Find(actor.model) : null;
                    if (spawned) Assert.IsNotNull(prefab, scene.id + ": model " + actor.model);
                    foreach (var cue in scene.tanda)
                    {
                        if (cue.jenis != "gerak" || cue.peran != actor.nama || !spawned) continue;
                        var animation = prefab.GetComponentInChildren<Animation>();
                        Assert.IsNotNull(animation != null ? animation.GetClip(cue.nilai) : null,
                            scene.id + ": gerak " + cue.nilai + " tidak ada pada " + actor.model);
                    }
                }
                foreach (var cue in scene.tanda)
                {
                    if (cue.jenis == "suara")
                        Assert.IsTrue(System.Enum.TryParse(cue.nilai, true, out SfxType _), scene.id + ": suara " + cue.nilai);
                    else
                        Assert.IsTrue(scene.peran.Exists(a => a.nama == cue.peran), scene.id + ": peran " + cue.peran);
                    if (cue.jenis == "efek")
                        Assert.IsTrue(System.Enum.TryParse(cue.nilai, true, out VfxType _), scene.id + ": efek " + cue.nilai);
                }
            }
        }
    }
}
#endif
