// Holds runtime prefab references for 3D fish models & Prop_SortingTable (populated by Editor tool on integration).
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    [CreateAssetMenu(fileName = "SpeciesPrefabRegistry", menuName = "Dermaga Lestari/Species Prefab Registry")]
    public class SpeciesPrefabRegistry : ScriptableObject
    {
        public GameObject sortingTablePrefab;
        public List<SpeciesPrefabEntry> speciesPrefabs = new List<SpeciesPrefabEntry>();

        public GameObject GetSpeciesPrefab(string modelId)
        {
            var e = speciesPrefabs.Find(p => p.modelId == modelId);
            return e != null ? e.prefab : null;
        }
    }
}
