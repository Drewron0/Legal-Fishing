// Models for the small minigame sets (BobberStage, ChaseStage, MeasureStage). Their shapes live in Blender
// (Blender/README.md) and reach the game as prefabs; the stages only place them.
using UnityEngine;
using UnityEngine.Rendering;

namespace DermagaLestari
{
    public static class StageProps
    {
        /// <summary>Instance of Assets/Prefabs/&lt;prefabName&gt; as a picture-only object: no colliders, no shadows.
        /// Returns an empty transform when the prefab is missing, so a stage never breaks on it.</summary>
        public static Transform Spawn(string prefabName, Transform parent)
        {
            var registry = World.StageRegistry.Load();
            var prefab = registry != null ? registry.Find(prefabName) : null;
            if (prefab == null)
            {
                Debug.LogWarning("[StageProps] Prefab tidak ada di StageRegistry: " + prefabName);
                var empty = new GameObject(prefabName).transform;
                empty.SetParent(parent, false);
                return empty;
            }
            var go = Object.Instantiate(prefab, parent);
            go.name = prefabName;
            go.transform.localPosition = Vector3.zero;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }
    }
}
