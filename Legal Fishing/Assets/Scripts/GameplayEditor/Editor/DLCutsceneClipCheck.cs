// Does an acted story scene (Blender/Cerita_Adegan.blend) pass through anything? Every exported scene is set up in
// its place in Edit Mode and stepped through: the camera against scenery and actors, the actors against scenery and
// against each other. Menu: Dermaga Lestari/QA/Cek Tembus Adegan Cerita. Report: Captures/cek_tembus_adegan.txt.
using System.Collections.Generic;
using System.IO;
using System.Text;
using DermagaLestari.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    public static class DLCutsceneClipCheck
    {
        const int Layer = 31;
        const float CameraStep = 0.1f, ActorStep = 0.25f;
        const float Clearance = 0.35f;   // nothing closer than this to the lens
        const float Ground = 0.12f;      // soles, sign feet and lying litter rest on the ground this deep
        public const string ReportPath = "Captures/cek_tembus_adegan.txt";

        sealed class Part
        {
            public Renderer renderer;
            public int[] edges;
            public Vector3[] world;
            public Bounds bounds;
            public MeshCollider collider;
            public Mesh baked;
        }

        sealed class Actor
        {
            public CutsceneActor data;
            public GameObject body;
            public Vector3 baseScale;
            public Animation animation;
            public readonly List<Part> parts = new List<Part>();
            public bool visible;
        }

        [MenuItem("Dermaga Lestari/QA/Cek Tembus Adegan Cerita")]
        public static void FromMenu() => Debug.Log(Run(null));

        /// <param name="only">One scene id, or null for all of them.</param>
        public static string Run(string only)
        {
            if (EditorApplication.isPlaying) return "keluar dari Play Mode dulu";
            if (EditorSceneManager.GetActiveScene().isDirty) return "simpan scene yang sedang terbuka dulu";
            var report = new StringBuilder("[CEK TEMBUS ADEGAN]\n");
            int total = 0;
            foreach (var file in Resources.LoadAll<TextAsset>(Cutscene.Folder.TrimEnd('/')))
            {
                var scene = Cutscene.Parse(file.text);
                if (scene == null || (only != null && scene.id != only)) continue;
                total += Check(scene, report);
                Directory.CreateDirectory("Captures");
                File.WriteAllText(ReportPath, report.ToString()); // a long run leaves what it has found so far
            }
            EditorSceneManager.OpenScene("Assets/Scenes/DockScene.unity");
            report.Append($"SELESAI, sentuhan: {total}\n");
            File.WriteAllText(ReportPath, report.ToString());
            return report.ToString();
        }

        static int Check(Cutscene scene, StringBuilder report)
        {
            var place = string.IsNullOrEmpty(scene.lokasi) ? "DockScene" : scene.lokasi;
            EditorSceneManager.OpenScene($"Assets/Scenes/{place}.unity");
            scene.tanda.Sort((a, b) => a.detik.CompareTo(b.detik));
            var found = new SortedDictionary<string, Vector2>();
            var temp = new List<GameObject>();
            var actors = new List<Actor>();
            try
            {
                foreach (var name in scene.sembunyikan)
                {
                    var go = Find(name);
                    if (go != null) go.SetActive(false);
                }
                // scenery first, with the borrowed characters and boats out of the way
                var borrowed = new Dictionary<CutsceneActor, GameObject>();
                foreach (var data in scene.peran)
                {
                    if (string.IsNullOrEmpty(data.objek)) continue;
                    var go = Find(data.objek);
                    if (go == null) continue;
                    go.SetActive(false);
                    borrowed[data] = go;
                }
                DLClipCheck.Colliders(temp);
                var scenery = temp.ConvertAll(go => go.GetComponent<MeshCollider>());

                var registry = StageRegistry.Load();
                foreach (var data in scene.peran)
                {
                    GameObject body;
                    if (!borrowed.TryGetValue(data, out body))
                    {
                        var prefab = registry.Find(data.model);
                        if (prefab == null) continue;
                        body = Object.Instantiate(prefab);
                    }
                    body.SetActive(true);
                    actors.Add(Build(data, body, temp));
                }

                Step(scene, actors, scenery, found);
            }
            finally
            {
                foreach (var go in temp) Object.DestroyImmediate(go);
                foreach (var actor in actors)
                    foreach (var part in actor.parts)
                        if (part.baked != null) Object.DestroyImmediate(part.baked);
                EditorSceneManager.OpenScene($"Assets/Scenes/{place}.unity"); // drop everything that was moved
            }
            report.Append($"{scene.id} ({place}, {scene.durasi:0.#} dtk): {(found.Count == 0 ? "bersih" : "")}\n");
            foreach (var pair in found) report.Append($"  {pair.Key}  [{pair.Value.x:0.0}-{pair.Value.y:0.0} dtk]\n");
            return found.Count;
        }

        static GameObject Find(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) return go;
            var world = GameObject.Find("World");
            if (world == null) return null;
            foreach (var t in world.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.gameObject;
            return null;
        }

        static Actor Build(CutsceneActor data, GameObject body, List<GameObject> temp)
        {
            var actor = new Actor
            {
                data = data, body = body, baseScale = body.transform.localScale,
                animation = body.GetComponentInChildren<Animation>(),
            };
            foreach (var renderer in body.GetComponentsInChildren<Renderer>())
            {
                var skin = renderer as SkinnedMeshRenderer;
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = skin != null ? skin.sharedMesh : filter != null ? filter.sharedMesh : null;
                if (mesh == null || !renderer.enabled || !(skin != null || renderer is MeshRenderer)) continue;
                var go = new GameObject("peran " + data.nama) { layer = Layer, hideFlags = HideFlags.DontSave };
                temp.Add(go);
                actor.parts.Add(new Part
                {
                    renderer = renderer, edges = Edges(mesh), collider = go.AddComponent<MeshCollider>(),
                    baked = skin != null ? new Mesh() : null,
                });
            }
            return actor;
        }

        static int[] Edges(Mesh mesh)
        {
            var seen = new HashSet<long>();
            var edges = new List<int>();
            var tri = mesh.triangles;
            for (int i = 0; i < tri.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = tri[i + e], b = tri[i + (e + 1) % 3];
                    if (!seen.Add((long)Mathf.Min(a, b) << 32 | (uint)Mathf.Max(a, b))) continue;
                    edges.Add(a);
                    edges.Add(b);
                }
            return edges.ToArray();
        }

        static void Pose(Cutscene scene, Actor actor, float t)
        {
            var pose = scene.ActorAt(actor.data, t, out Vector3 scale, out bool visible);
            actor.visible = visible;
            actor.body.SetActive(visible);
            foreach (var part in actor.parts) part.collider.gameObject.SetActive(visible);
            if (!visible) return;
            actor.body.transform.SetPositionAndRotation(pose.position, pose.rotation);
            actor.body.transform.localScale = Vector3.Scale(actor.baseScale, scale);

            if (actor.animation != null)
            {
                string name = NpcGesture.Idle;
                float at = t;
                foreach (var cue in scene.tanda)
                    if (cue.jenis == "gerak" && cue.peran == actor.data.nama && cue.detik <= t)
                    {
                        name = cue.nilai;
                        at = t - cue.detik;
                    }
                var clip = actor.animation.GetClip(name);
                if (clip == null || at > clip.length)
                {
                    clip = actor.animation.GetClip(NpcGesture.Idle);
                    at = 0f;
                }
                if (clip != null) clip.SampleAnimation(actor.animation.gameObject, at);
            }

            foreach (var part in actor.parts)
            {
                Mesh mesh;
                var skin = part.renderer as SkinnedMeshRenderer;
                if (skin != null)
                {
                    skin.BakeMesh(part.baked, true);
                    mesh = part.baked;
                }
                else mesh = part.renderer.GetComponent<MeshFilter>().sharedMesh;

                var from = part.renderer.transform;
                var matrix = from.localToWorldMatrix;
                var v = mesh.vertices;
                part.world = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) part.world[i] = matrix.MultiplyPoint3x4(v[i]);
                part.bounds = new Bounds(part.world[0], Vector3.zero);
                foreach (var p in part.world) part.bounds.Encapsulate(p);

                part.collider.transform.SetPositionAndRotation(from.position, from.rotation);
                part.collider.transform.localScale = from.lossyScale;
                part.collider.sharedMesh = null; // a re-baked mesh is cooked again
                part.collider.sharedMesh = mesh;
            }
        }

        static void Step(Cutscene scene, List<Actor> actors, List<MeshCollider> scenery,
            SortedDictionary<string, Vector2> found)
        {
            var actorColliders = new Dictionary<Collider, string>();
            foreach (var actor in actors)
                foreach (var part in actor.parts) actorColliders[part.collider] = actor.data.nama;

            Vector3 last = default;
            float nextActors = 0f;
            int steps = Mathf.CeilToInt(scene.durasi / CameraStep);
            for (int i = 0; i <= steps; i++)
            {
                float t = Mathf.Min(i * CameraStep, scene.durasi);
                bool withActors = t >= nextActors;
                if (withActors) nextActors += ActorStep;
                foreach (var actor in actors) Pose(scene, actor, t);
                Physics.SyncTransforms();

                var camera = scene.CameraAt(t, out _);
                // a jump of metres between two samples is a cut, not a flight
                var start = i == 0 || Vector3.Distance(last, camera.position) > 1.5f ? camera.position : last;
                foreach (var hit in Physics.OverlapCapsule(start, camera.position, Clearance, 1 << Layer))
                {
                    string who;
                    Note(found, "kamera menyentuh " + (actorColliders.TryGetValue(hit, out who) ? who : hit.name), t);
                }
                last = camera.position;
                if (!withActors) continue;

                for (int a = 0; a < actors.Count; a++)
                {
                    var actor = actors[a];
                    if (!actor.visible) continue;
                    float floor = Bottom(actor) + Ground;

                    foreach (var part in actor.parts)
                    {
                        foreach (var other in scenery)
                            if (other.bounds.Intersects(part.bounds) && Crosses(part, other, floor))
                                Note(found, $"{actor.data.nama} menembus {other.name}", t);
                        for (int b = 0; b < actors.Count; b++)
                        {
                            if (b == a || !actors[b].visible) continue;
                            float deck = Mathf.Max(floor, Bottom(actors[b]) + Ground); // one of the two stands on the other
                            foreach (var theirs in actors[b].parts)
                                if (theirs.bounds.Intersects(part.bounds) && Crosses(part, theirs.collider, deck))
                                    Note(found, $"{actor.data.nama} menembus {actors[b].data.nama}", t);
                        }
                    }
                }
            }
        }

        static float Bottom(Actor actor)
        {
            float low = float.MaxValue;
            foreach (var part in actor.parts) low = Mathf.Min(low, part.bounds.min.y);
            return low;
        }

        static bool Crosses(Part part, MeshCollider other, float floor)
        {
            var box = other.bounds;
            for (int i = 0; i < part.edges.Length; i += 2)
            {
                Vector3 a = part.world[part.edges[i]], b = part.world[part.edges[i + 1]];
                var line = b - a;
                float length = line.magnitude;
                if (length < 1e-5f) continue;
                var ray = new Ray(a, line / length);
                float distance;
                if (!box.IntersectRay(ray, out distance) || distance > length) continue;
                RaycastHit hit;
                if (other.Raycast(ray, out hit, length) && !Resting(hit, floor)) return true;
                if (other.Raycast(new Ray(b, -line / length), out hit, length) && !Resting(hit, floor)) return true;
            }
            return false;
        }

        // sinking a few centimetres into what the actor stands or lies on is not passing through it
        static bool Resting(RaycastHit hit, float floor) => hit.point.y < floor && Mathf.Abs(hit.normal.y) > 0.7f;

        static void Note(SortedDictionary<string, Vector2> found, string what, float t)
        {
            Vector2 span;
            found[what] = found.TryGetValue(what, out span) ? new Vector2(span.x, t) : new Vector2(t, t);
        }
    }
}
