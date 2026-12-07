using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    /// <summary>
    /// Creates one prefab variant per FBX in Assets/Prefabs (variants follow FBX re-exports).
    /// Colliders go on interactables (buildings, boats, NPCs, props, trash); walkable dock/shore get MeshColliders.
    /// Static environment prefabs are flagged for static batching. Fish/fauna get no colliders (perf).
    /// Menu: Dermaga Lestari/2 Build Prefabs.
    /// </summary>
    public static class DLPrefabBuilder
    {
        public const string PrefabsRoot = "Assets/Prefabs";
        public const string InteractableTag = "Interactable";

        enum Kind { StaticWalk, StaticBox, Boat, Npc, PropBox, Fauna, Decor }

        static Kind Classify(string n)
        {
            if (n == "Dock_Pier" || n == "Dock_Shore") return Kind.StaticWalk;
            if (n.StartsWith("Bldg_")) return Kind.StaticBox;
            if (n.StartsWith("Boat_") || n.StartsWith("PatrolBoat") || n.StartsWith("Trawler")) return Kind.Boat;
            if (n.StartsWith("NPC_")) return Kind.Npc;
            if (n.StartsWith("Fish_") || n.StartsWith("Fauna_")) return Kind.Fauna;
            if (n.StartsWith("Prop_") || n.StartsWith("Gear_") || n == "Trash" || n == "Buoy_Marker") return Kind.PropBox;
            return Kind.Decor; // palms, corals, rocks, seaweed
        }

        [MenuItem("Dermaga Lestari/2 Build Prefabs", priority = 2)]
        public static void BuildAll()
        {
            EnsureTag(InteractableTag);
            DLMaterialBuilder.EnsureFolder(PrefabsRoot);
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) continue;
                Build(model);
                n++;
            }
            BuildStageRegistry();
            AssetDatabase.SaveAssets();
            Debug.Log($"[DL] Prefabs built: {n}");
        }

        /// <summary>Every prefab, by name, for the acted story scenes (StageRegistry).</summary>
        public static void BuildStageRegistry()
        {
            const string path = "Assets/Resources/Data/StageRegistry.asset";
            var registry = AssetDatabase.LoadAssetAtPath<DermagaLestari.World.StageRegistry>(path);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<DermagaLestari.World.StageRegistry>();
                AssetDatabase.CreateAsset(registry, path);
            }
            registry.prefabs.Clear();
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabsRoot }))
                registry.prefabs.Add(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)));
            registry.prefabs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            EditorUtility.SetDirty(registry);
        }

        static void Build(GameObject model)
        {
            string name = model.name;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                var kind = Classify(name);
                switch (kind)
                {
                    case Kind.StaticWalk:
                        foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                        {
                            // lamps/crates/trash bin are props on the pier: box them, mesh-collide the walkable part
                            if (mf.name == "Dock_Pier" || mf.name == "Dock_Shore")
                                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                            else if (mf.name == "Prop_TrashBin")
                            { AddBox(mf.gameObject); mf.gameObject.tag = InteractableTag; }
                        }
                        SetStatic(inst, true);
                        break;
                    case Kind.StaticBox:
                        AddBox(inst);
                        inst.tag = InteractableTag;
                        SetStatic(inst, true);
                        break;
                    case Kind.Boat:
                        var box = AddBox(inst);
                        inst.tag = InteractableTag;
                        // boats float: keep dynamic, but give a kinematic rigidbody so triggers work
                        var rb = inst.AddComponent<Rigidbody>();
                        rb.isKinematic = true; rb.useGravity = false;
                        break;
                    case Kind.Npc:
                        inst.AddComponent<DermagaLestari.World.NpcGesture>();
                        var cap = inst.AddComponent<CapsuleCollider>();
                        cap.center = new Vector3(0, 0.9f, 0); cap.height = 1.8f; cap.radius = 0.3f;
                        inst.tag = InteractableTag;
                        break;
                    case Kind.PropBox:
                        AddBox(inst);
                        inst.tag = InteractableTag;
                        if (name == "Prop_Mangrove") SetStatic(inst, true);
                        break;
                    case Kind.Fauna:
                        break;
                    case Kind.Decor:
                        SetStatic(inst, true);
                        break;
                }
                PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabsRoot}/{name}.prefab");
            }
            finally { Object.DestroyImmediate(inst); }
        }

        /// <summary>One box collider on the root that encloses all child renderers (local space).</summary>
        static BoxCollider AddBox(GameObject go)
        {
            var bc = go.AddComponent<BoxCollider>();
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return bc;
            var inv = go.transform.worldToLocalMatrix;
            bool init = false; var b = new Bounds();
            foreach (var r in renderers)
            {
                var wb = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = wb.center + Vector3.Scale(wb.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var lp = inv.MultiplyPoint3x4(c);
                    if (!init) { b = new Bounds(lp, Vector3.zero); init = true; } else b.Encapsulate(lp);
                }
            }
            bc.center = b.center; bc.size = b.size;
            return bc;
        }

        static void SetStatic(GameObject go, bool on)
        {
            var flags = on ? (StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                              StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic |
                              StaticEditorFlags.ContributeGI) : 0;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }

        public static void EnsureTag(string tag)
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (asset == null || asset.Length == 0) return;
            var so = new SerializedObject(asset[0]);
            var tags = so.FindProperty("tags");
            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            so.ApplyModifiedProperties();
        }
    }
}
