using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DermagaLestari.EditorTools
{
    /// <summary>
    /// Merges every active, batching-static MeshRenderer under a root into one mesh per (material, shadow mode),
    /// saved as assets, then disables the source renderers (their GameObjects, colliders and tags stay for gameplay).
    /// Cuts the dock village from hundreds of draws to roughly one per material. Runtime material swaps that scan
    /// sharedMaterials (DayNightLighting lamps, ReefHealthVisual corals) still work on the combined renderers.
    /// </summary>
    public static class DLStaticCombiner
    {
        const string OutRoot = "Assets/Models/Generated/Combined";

        public static int Combine(Transform root, string sceneName)
        {
            DLMaterialBuilder.EnsureFolder(OutRoot);
            var groups = new Dictionary<(Material, ShadowCastingMode), List<CombineInstance>>();
            var sources = new List<MeshRenderer>();
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!mr.enabled) continue;
                var go = mr.gameObject;
                if (!GameObjectUtility.AreStaticEditorFlagsSet(go, StaticEditorFlags.BatchingStatic)) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mats = mr.sharedMaterials;
                var mesh = mf.sharedMesh;
                for (int i = 0; i < mesh.subMeshCount && i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var key = (mats[i], mr.shadowCastingMode);
                    if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = mr.localToWorldMatrix });
                }
                sources.Add(mr);
            }
            if (groups.Count == 0) return 0;

            var outGo = new GameObject("_StaticCombined");
            outGo.transform.SetParent(root, false);
            outGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            outGo.transform.localScale = Vector3.one;
            var inv = outGo.transform.worldToLocalMatrix;

            int n = 0;
            foreach (var kv in groups)
            {
                var (mat, shadow) = kv.Key;
                var list = kv.Value;
                for (int i = 0; i < list.Count; i++) { var ci = list[i]; ci.transform = inv * ci.transform; list[i] = ci; }
                var mesh = new Mesh { name = $"{sceneName}_{mat.name}_{shadow}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(list.ToArray(), true, true, false);
                mesh.RecalculateBounds();
                string path = $"{OutRoot}/{mesh.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; EditorUtility.SetDirty(mesh); }
                else AssetDatabase.CreateAsset(mesh, path);

                var go = new GameObject(mesh.name);
                go.transform.SetParent(outGo.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = shadow;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic);
                n++;
            }
            foreach (var s in sources) s.enabled = false;
            return n;
        }
    }
}
