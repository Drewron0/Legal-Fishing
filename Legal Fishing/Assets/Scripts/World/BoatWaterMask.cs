// Adds an invisible depth-only lid (DL_WaterMask.shader) over every open boat hull in the scene so the sea surface
// never shows inside a boat (tester 2026-11-30). The lid is built from the boat's own outer-hull submesh: the convex
// outline of the hull seen from above, at the height of the gunwale points. Runs on every scene load and once more
// shortly after, to catch boats spawned at runtime (fishermen traffic). One shared material, no per-frame work.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DermagaLestari.World
{
    public class BoatWaterMask : MonoBehaviour
    {
        // outer hull paint of each boat built by AssetGenerator/Blender (build_hull mat_outer)
        static readonly string[] HullMaterials = { "M_Hull", "M_PaintBlue", "M_PaintGreen", "M_PenadahHull", "M_TrawlerHull", "M_PatrolHull" };
        const string LidName = "__WaterMaskLid";

        static Material _mat;
        static readonly Dictionary<Mesh, Mesh> _lidCache = new Dictionary<Mesh, Mesh>();
        static BoatWaterMask _runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _mat = null; _lidCache.Clear(); _runner = null; SceneManager.sceneLoaded -= OnSceneLoaded; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (_runner == null)
            {
                var go = new GameObject("[BoatWaterMask]");
                DontDestroyOnLoad(go);
                _runner = go.AddComponent<BoatWaterMask>();
            }
            ScanAll();
            _runner.StartCoroutine(_runner.ScanLater());
        }

        IEnumerator ScanLater()
        {
            yield return new WaitForSeconds(1.5f);
            ScanAll();
        }

        static Material Mat
        {
            get
            {
                if (_mat == null) _mat = Resources.Load<Material>("Materials/M_WaterMask");
                return _mat;
            }
        }

        public static void ScanAll()
        {
            if (Mat == null) return;
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (mr.name == LidName || mr.transform.Find(LidName) != null) continue;
                int sub = HullSubmesh(mr);
                if (sub < 0) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var lid = BuildLid(mf.sharedMesh, sub);
                if (lid == null) continue;
                var go = new GameObject(LidName);
                go.transform.SetParent(mr.transform, false);
                go.layer = mr.gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh = lid;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        static int HullSubmesh(MeshRenderer mr)
        {
            var mats = mr.sharedMaterials;
            int best = -1;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                foreach (var h in HullMaterials)
                    if (mats[i].name.StartsWith(h)) { best = i; break; }
                if (best >= 0) break;
            }
            return best;
        }

        static Mesh BuildLid(Mesh hull, int sub)
        {
            if (_lidCache.TryGetValue(hull, out var cached)) return cached;
            if (sub >= hull.subMeshCount) return null;
            var verts = hull.vertices;
            var idx = hull.GetIndices(sub);
            var pts = new List<Vector3>(idx.Length);
            var seen = new HashSet<int>();
            foreach (int i in idx) if (seen.Add(i)) pts.Add(verts[i]);
            if (pts.Count < 3) return null;

            // the hull runs along local Z (Blender -Y -> Unity), up is Y; outline = convex hull in XZ
            var outline = ConvexHullXZ(pts);
            if (outline.Count < 3) return null;
            Vector3 c = Vector3.zero;
            foreach (var p in outline) c += p;
            c /= outline.Count;

            var lv = new List<Vector3> { c };
            lv.AddRange(outline);
            var tris = new List<int>();
            for (int i = 0; i < outline.Count; i++)
            {
                tris.Add(0); tris.Add(1 + i); tris.Add(1 + (i + 1) % outline.Count);
            }
            var m = new Mesh { name = hull.name + "_WaterLid" };
            m.SetVertices(lv);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            _lidCache[hull] = m;
            return m;
        }

        /// <summary>Monotone-chain convex hull on XZ; every outline point keeps the height (Y) of the highest hull vertex
        /// near it, i.e. the gunwale (the hull is widest at the gunwale).</summary>
        static List<Vector3> ConvexHullXZ(List<Vector3> pts)
        {
            pts.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.z.CompareTo(b.z));
            var lower = new List<Vector3>();
            foreach (var p in pts)
            {
                while (lower.Count >= 2 && Cross(lower[lower.Count - 2], lower[lower.Count - 1], p) <= 0f) lower.RemoveAt(lower.Count - 1);
                lower.Add(p);
            }
            var upper = new List<Vector3>();
            for (int i = pts.Count - 1; i >= 0; i--)
            {
                var p = pts[i];
                while (upper.Count >= 2 && Cross(upper[upper.Count - 2], upper[upper.Count - 1], p) <= 0f) upper.RemoveAt(upper.Count - 1);
                upper.Add(p);
            }
            lower.RemoveAt(lower.Count - 1);
            upper.RemoveAt(upper.Count - 1);
            lower.AddRange(upper);

            // lift every outline point to the highest vertex within 6 cm of it (the gunwale edge)
            for (int i = 0; i < lower.Count; i++)
            {
                var o = lower[i];
                float top = o.y;
                foreach (var p in pts)
                {
                    float dx = p.x - o.x, dz = p.z - o.z;
                    if (dx * dx + dz * dz < 0.0036f && p.y > top) top = p.y;
                }
                lower[i] = new Vector3(o.x, top, o.z);
            }
            return lower;
        }

        static float Cross(Vector3 o, Vector3 a, Vector3 b) => (a.x - o.x) * (b.z - o.z) - (a.z - o.z) * (b.x - o.x);
    }
}
