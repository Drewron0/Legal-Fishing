// Editor helper (ready for Assets/Scripts/Editor/ after integration):
// Automatically scans Assets/Prefabs/Fish_*.prefab, Fauna_*.prefab, and Prop_SortingTable.prefab
// and generates Assets/Resources/Data/SpeciesPrefabRegistry.asset in 1 click.
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    public static class DLGameplayIntegrator
    {
        const string PrefabsRoot = "Assets/Prefabs";
        const string RegistryAssetPath = "Assets/Resources/Data/SpeciesPrefabRegistry.asset";

        [MenuItem("Dermaga Lestari/4 Build Species Prefab Registry", priority = 4)]
        public static void BuildSpeciesRegistry()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Data"))
                AssetDatabase.CreateFolder("Assets/Resources", "Data");

            var registry = AssetDatabase.LoadAssetAtPath<SpeciesPrefabRegistry>(RegistryAssetPath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<SpeciesPrefabRegistry>();
                AssetDatabase.CreateAsset(registry, RegistryAssetPath);
            }

            registry.speciesPrefabs.Clear();
            registry.sortingTablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsRoot}/Prop_SortingTable.prefab");
            registry.trapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsRoot}/Gear_BubuLipat.prefab");
            registry.buoyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsRoot}/Buoy_Marker.prefab");
            registry.buoyTagPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsRoot}/Prop_BuoyTag.prefab");

            string[] modelIds =
            {
                "Fish_Kembung", "Fish_EkorKuning", "Fish_Cumi", "Fish_Kakap", "Fish_Kerapu", "Fish_Napoleon", "Fish_Penyu",
                "Fish_Tongkol", "Fish_Tenggiri", "Fish_Tuna", "Fauna_PariManta", "Fish_HiuMartil", "Fauna_LumbaLumba",
                "Fish_Baronang", "Fish_Kakatua", "Fish_Kuwe", "Fish_Rajungan", "Fish_LobsterPasir", "Fish_Cakalang"
            };

            int found = 0;
            foreach (string id in modelIds)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsRoot}/{id}.prefab");
                if (prefab != null)
                {
                    registry.speciesPrefabs.Add(new SpeciesPrefabEntry { modelId = id, prefab = prefab });
                    found++;
                }
            }

            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DL] SpeciesPrefabRegistry updated: {found}/{modelIds.Length} species prefabs linked, SortingTable={(registry.sortingTablePrefab != null)}.");
        }
    }
}
#endif
