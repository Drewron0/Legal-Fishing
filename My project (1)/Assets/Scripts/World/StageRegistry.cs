using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// Every prefab an acted story scene may bring on stage, found by name (the <c>model</c> property of a
    /// <c>Peran_</c> empty in Blender). Filled by the menu Dermaga Lestari/2 Build Prefabs, kept in Resources
    /// so the prefabs are part of a build.
    /// </summary>
    public class StageRegistry : ScriptableObject
    {
        public const string ResourcePath = "Data/StageRegistry";

        public List<GameObject> prefabs = new List<GameObject>();

        public GameObject Find(string prefabName)
        {
            for (int i = 0; i < prefabs.Count; i++)
                if (prefabs[i] != null && prefabs[i].name == prefabName) return prefabs[i];
            return null;
        }

        public static StageRegistry Load() => Resources.Load<StageRegistry>(ResourcePath);
    }
}
