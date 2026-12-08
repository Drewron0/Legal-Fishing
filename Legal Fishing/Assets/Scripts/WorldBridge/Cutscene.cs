// An acted story scene: camera, actors and lights sampled out of one Adegan_<id> scene of Blender/Cerita_Adegan.blend
// into Resources/Story/Cutscenes/<id>.json by its Ekspor_ke_Unity script. Edit the scenes in Blender, not here.
// This file only reads them and answers "where is everything at second t".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    [Serializable]
    public class CamSample
    {
        public Vector3 p, f, u;
        public float fov;
        public bool potong; // a new shot starts here: nothing is blended into it
    }

    [Serializable]
    public class PoseSample
    {
        public Vector3 p, f, u, s = Vector3.one;
        public bool tampil = true;
    }

    [Serializable]
    public class CutsceneActor
    {
        public string nama, model, objek; // a prefab to spawn, or an object already in the scene
        public List<PoseSample> jalur = new List<PoseSample>();
    }

    [Serializable]
    public class LightSample
    {
        public Vector3 p, f;
        public Color warna;
        public float daya;
    }

    [Serializable]
    public class CutsceneLight
    {
        public string nama, jenis; // "point" or "spot"
        public float jarak = 12f, sudut = 40f;
        public List<LightSample> jalur = new List<LightSample>();
    }

    [Serializable]
    public class CutsceneCue
    {
        public float detik;
        public string jenis, peran, nilai; // "gerak" (actor, clip) or "suara" (SfxType)
    }

    [Serializable]
    public class Cutscene
    {
        public string id, lokasi, cuaca, suasana;
        public float jam = 8f, fps = 12f, durasi;
        public float ombak; // wave height as a share of the place's own; 0 = follow the weather
        public List<string> sembunyikan = new List<string>();
        public List<CamSample> kamera = new List<CamSample>();
        public List<CutsceneActor> peran = new List<CutsceneActor>();
        public List<CutsceneLight> lampu = new List<CutsceneLight>();
        public List<CutsceneCue> tanda = new List<CutsceneCue>();

        public const string Folder = "Story/Cutscenes/";

        public static Cutscene Parse(string json)
        {
            var c = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<Cutscene>(json);
            return c != null && c.kamera.Count > 0 && c.fps > 0f ? c : null;
        }

        /// <summary>The scene in Resources, or null.</summary>
        public static Cutscene Load(string id)
        {
            var asset = Resources.Load<TextAsset>(Folder + id);
            return asset != null ? Parse(asset.text) : null;
        }

        /// <summary>Sample index and how far to the next one at <paramref name="seconds"/>.</summary>
        int At(float seconds, int count, out float t)
        {
            float at = Mathf.Clamp(seconds * fps, 0f, count - 1);
            int i = Mathf.Min((int)at, count - 1);
            t = at - i;
            return i;
        }

        public Pose CameraAt(float seconds, out float fov)
        {
            int i = At(seconds, kamera.Count, out float t);
            var a = kamera[i];
            var b = kamera[Mathf.Min(i + 1, kamera.Count - 1)];
            if (b.potong) t = 0f;
            fov = Mathf.Lerp(a.fov, b.fov, t);
            return new Pose(Vector3.Lerp(a.p, b.p, t),
                Quaternion.Slerp(Quaternion.LookRotation(a.f, a.u), Quaternion.LookRotation(b.f, b.u), t));
        }

        public Pose ActorAt(CutsceneActor actor, float seconds, out Vector3 scale, out bool visible)
        {
            int i = At(seconds, actor.jalur.Count, out float t);
            var a = actor.jalur[i];
            var b = actor.jalur[Mathf.Min(i + 1, actor.jalur.Count - 1)];
            if (!a.tampil || !b.tampil) t = 0f; // something appearing elsewhere does not slide there
            visible = a.tampil;
            scale = Vector3.Lerp(a.s, b.s, t);
            return new Pose(Vector3.Lerp(a.p, b.p, t),
                Quaternion.Slerp(Quaternion.LookRotation(a.f, a.u), Quaternion.LookRotation(b.f, b.u), t));
        }

        public LightSample LightAt(CutsceneLight light, float seconds)
        {
            int i = At(seconds, light.jalur.Count, out _);
            return light.jalur[i]; // blinking lamps must stay sharp
        }
    }
}
