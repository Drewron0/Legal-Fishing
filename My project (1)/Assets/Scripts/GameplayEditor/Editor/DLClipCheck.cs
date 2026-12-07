// Does the story staging pass through anything? Checks the DockScene for: the story camera flying through a building,
// tree or boat on its way between views, and a speaker's gestures reaching into the scenery.
// Menu: Dermaga Lestari/QA/Cek Tembus Adegan. Temporary colliders are made for the check and removed again.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    public static class DLClipCheck
    {
        const int Layer = 31, Steps = 60;
        public const string ReportPath = "Captures/cek_tembus.txt";
        static readonly string[] People = { "NPC_PakSabar", "NPC_MbakSari", "NPC_Larasati", "NPC_Darma" };

        [MenuItem("Dermaga Lestari/QA/Cek Tembus Adegan")]
        public static void FromMenu() => Debug.Log(Run());

        public static string Run()
        {
            if (EditorApplication.isPlaying) return "keluar dari Play Mode dulu";
            if (EditorSceneManager.GetActiveScene().isDirty) return "simpan scene yang sedang terbuka dulu";
            EditorSceneManager.OpenScene("Assets/Scenes/DockScene.unity");
            var temp = new List<GameObject>();
            var report = new StringBuilder("[CEK TEMBUS]\n");
            try
            {
                // Darma's boat only shows up on the black-market route: it must be in the way here too
                var boats = GameObject.Find("World/Boats");
                var darma = boats != null ? boats.transform.Find("Boat_Penadah_Darma") : null;
                if (darma != null) darma.gameObject.SetActive(true);
                Colliders(temp);
                int camera = Cameras(report);
                int hands = Gestures(temp, report);
                report.Append($"kamera menembus: {camera} jalur, tokoh menembus benda: {hands}");
            }
            finally
            {
                foreach (var go in temp) Object.DestroyImmediate(go);
                EditorSceneManager.OpenScene("Assets/Scenes/DockScene.unity"); // drop anything the sampling posed
            }
            Directory.CreateDirectory("Captures");
            File.WriteAllText(ReportPath, report.ToString());
            return report.ToString();
        }

        internal static void Colliders(List<GameObject> temp)
        {
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled || mf.sharedMesh == null) continue;
                string n = mf.name;
                if (n.Contains("Water") || n.Contains("Ocean") || n.Contains("Sea")) continue;
                var go = new GameObject(n) { layer = Layer, hideFlags = HideFlags.DontSave };
                go.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
                go.transform.localScale = mf.transform.lossyScale;
                go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                temp.Add(go);
            }
            Physics.SyncTransforms();
        }

        // ------------------------------------------------------------------ camera
        struct Spot
        {
            public string name;
            public Vector3 pos;
        }

        static int Cameras(StringBuilder report)
        {
            var cam = Camera.main;
            float aspect = 16f / 9f, tan = Mathf.Tan(33f * 0.5f * Mathf.Deg2Rad);
            float radius = cam.nearClipPlane * Mathf.Sqrt(1f + tan * tan * (1f + aspect * aspect));

            var shots = StoryShots.Parse(Resources.Load<TextAsset>("Story/StoryShots").text);
            var spots = new List<Spot> { new Spot { name = "pandangan dermaga", pos = cam.transform.position } };
            var bad = new SortedDictionary<string, string>();
            foreach (var shot in shots)
            {
                string objectName = StoryShots.AnchorObjectName(shot.anchor);
                var anchor = objectName != null ? GameObject.Find(objectName) : null;
                if (anchor == null) continue;
                Vector3 last = default;
                for (int f = 0; f < shot.frames.Count; f += 8)
                {
                    var pose = StoryShots.Sample(shot, f / shot.fps, anchor.transform.position, anchor.transform.eulerAngles.y, out _);
                    var hit = Hit(f == 0 ? pose.position : last, pose.position, radius);
                    if (hit != null) bad[shot.name] = $"bidikan {shot.name} menyentuh {hit}";
                    if (f == 0) spots.Add(new Spot { name = shot.name, pos = pose.position });
                    last = pose.position;
                }
                spots.Add(new Spot { name = shot.name + " (akhir)", pos = last });
            }

            foreach (var from in spots)
                foreach (var to in spots)
                {
                    if (from.name.Replace(" (akhir)", "") == to.name.Replace(" (akhir)", "") || to.name.EndsWith("(akhir)")) continue;
                    Vector3 last = from.pos;
                    var names = new SortedSet<string>();
                    for (int i = 1; i <= Steps; i++)
                    {
                        var at = StoryShots.Travel(from.pos, to.pos, i / (float)Steps);
                        var hit = Hit(last, at, radius);
                        if (hit != null) names.Add(hit);
                        last = at;
                    }
                    if (names.Count > 0) bad[from.name + " -> " + to.name] = $"{from.name} -> {to.name}: {string.Join(", ", names)}";
                }
            report.Append($"radius kamera {radius:0.00} m, {spots.Count} titik pandang\n");
            foreach (var line in bad.Values) report.Append("  ").Append(line).Append('\n');
            return bad.Count;
        }

        static string Hit(Vector3 a, Vector3 b, float radius)
        {
            var found = Physics.OverlapCapsule(a, b, radius, 1 << Layer);
            return found.Length > 0 ? found[0].name : null;
        }

        // ------------------------------------------------------------------ people
        // Standing still, the whole body is tested; while gesturing, only forearms and hands travel.
        static int Gestures(List<GameObject> temp, StringBuilder report)
        {
            int count = 0;
            var mesh = new Mesh();
            // FindObjectsByType skips DontSave objects, so the temporary colliders are taken from our own list
            var all = temp.ConvertAll(go => go.GetComponent<MeshCollider>());

            foreach (var name in People)
            {
                var person = GameObject.Find(name);
                if (person == null) continue;
                var animation = person.GetComponentInChildren<Animation>();
                var skins = person.GetComponentsInChildren<SkinnedMeshRenderer>();
                var reach = new Bounds(person.transform.position + Vector3.up, new Vector3(2.6f, 2.4f, 2.6f));
                var near = all.FindAll(c => c.bounds.Intersects(reach) && !c.transform.name.StartsWith(name));
                float feet = person.transform.position.y + 0.12f; // shoes stand on the deck

                var clips = new List<AnimationClip>();
                foreach (AnimationState s in animation) clips.Add(s.clip);

                var standing = new SortedSet<string>();
                var idle = animation.GetClip(World.NpcGesture.Idle);
                if (idle != null) idle.SampleAnimation(animation.gameObject, 0f);
                foreach (var skin in skins) Touching(skin, mesh, Edges(skin, false), near, feet, standing);
                if (standing.Count > 0)
                {
                    count++;
                    report.Append($"  {name} berdiri: menembus {string.Join(", ", standing)}\n");
                }

                var arms = new List<int[]>();
                foreach (var skin in skins) arms.Add(Edges(skin, true));
                foreach (var clip in clips)
                {
                    var names = new SortedSet<string>();
                    for (float t = 0f; t <= clip.length; t += 0.2f)
                    {
                        clip.SampleAnimation(animation.gameObject, t);
                        for (int i = 0; i < skins.Length; i++) Touching(skins[i], mesh, arms[i], near, feet, names);
                    }
                    names.ExceptWith(standing);
                    if (names.Count == 0) continue;
                    count++;
                    report.Append($"  {name} {clip.name}: menembus {string.Join(", ", names)}\n");
                }
                report.Append($"  ({name}: {clips.Count} gerak, {near.Count} benda dekat)\n");
            }
            Object.DestroyImmediate(mesh);
            return count;
        }

        /// <summary>Vertex index pairs of the mesh's edges, each once; only forearms and hands when asked.</summary>
        static int[] Edges(SkinnedMeshRenderer skin, bool armsOnly)
        {
            var source = skin.sharedMesh;
            var weights = source.boneWeights;
            var arm = new bool[skin.bones.Length];
            for (int i = 0; i < arm.Length; i++)
                arm[i] = skin.bones[i] != null && (skin.bones[i].name.StartsWith("LowerArm") || skin.bones[i].name.StartsWith("Hand"));

            System.Func<int, bool> moves = v =>
            {
                var w = weights[v];
                float sum = (arm[w.boneIndex0] ? w.weight0 : 0f) + (arm[w.boneIndex1] ? w.weight1 : 0f)
                            + (arm[w.boneIndex2] ? w.weight2 : 0f) + (arm[w.boneIndex3] ? w.weight3 : 0f);
                return sum > 0.6f;
            };

            var seen = new HashSet<long>();
            var edges = new List<int>();
            var tri = source.triangles;
            for (int i = 0; i < tri.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = tri[i + e], b = tri[i + (e + 1) % 3];
                    if (armsOnly && !(moves(a) && moves(b))) continue;
                    if (!seen.Add((long)Mathf.Min(a, b) << 32 | (uint)Mathf.Max(a, b))) continue;
                    edges.Add(a);
                    edges.Add(b);
                }
            return edges.ToArray();
        }

        static void Touching(SkinnedMeshRenderer skin, Mesh mesh, int[] edges, List<MeshCollider> near, float feet, SortedSet<string> names)
        {
            if (edges.Length == 0 || near.Count == 0) return;
            skin.BakeMesh(mesh, true);
            var m = skin.transform.localToWorldMatrix;
            var v = mesh.vertices;
            var world = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) world[i] = m.MultiplyPoint3x4(v[i]);

            var box = new Bounds(world[edges[0]], Vector3.zero);
            foreach (int i in edges) box.Encapsulate(world[i]);
            var close = near.FindAll(c => c.bounds.Intersects(box));
            if (close.Count == 0) return;

            for (int i = 0; i < edges.Length; i += 2)
            {
                Vector3 a = world[edges[i]], b = world[edges[i + 1]];
                if (a.y < feet && b.y < feet) continue;
                var line = b - a;
                float length = line.magnitude;
                if (length < 1e-5f) continue;
                foreach (var c in close)
                    if (c.Raycast(new Ray(a, line / length), out _, length) || c.Raycast(new Ray(b, -line / length), out _, length))
                        names.Add(c.name);
            }
        }
    }
}
