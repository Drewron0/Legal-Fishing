// Displays the caught 3D fish model on Prop_SortingTable next to the 1m ruler (0-100 cm)
// using exact scaling rules from Docs/03_ASSET_CONTRACT.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    [Serializable]
    public class SpeciesPrefabEntry
    {
        public string modelId; // e.g., "Fish_Kembung", "Fish_Penyu"
        public GameObject prefab;
    }

    public class SortingTable3DController : MonoBehaviour
    {
        [Header("Contract References")]
        public Transform sortSpawnPoint; // Boat_SortPoint or top of Prop_SortingTable
        public Transform legalMarkIndicator; // Optional visual line at minLegalSizeCm on ruler
        public List<SpeciesPrefabEntry> speciesPrefabs = new List<SpeciesPrefabEntry>();

        SpeciesPrefabRegistry registry;
        GameObject spawnedTable;
        GameObject activeModelInstance;
        FishItem activeFish;

        void Awake()
        {
            registry = Resources.Load<SpeciesPrefabRegistry>("Data/SpeciesPrefabRegistry");
        }

        public void ShowFishOnTable(FishItem fish)
        {
            ClearTable();
            activeFish = fish;
            if (fish == null) return;

            if (sortSpawnPoint == null)
            {
                var boat = GameObject.Find("KM_HARAPAN_II");
                if (boat != null)
                {
                    foreach (var t in boat.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name.EndsWith("Boat_SortPoint")) { sortSpawnPoint = t; break; }
                    }
                }
            }
            if (sortSpawnPoint == null) return;

            if (spawnedTable == null && registry != null && registry.sortingTablePrefab != null)
            {
                spawnedTable = Instantiate(registry.sortingTablePrefab, sortSpawnPoint);
                spawnedTable.transform.localPosition = Vector3.zero;
                spawnedTable.transform.localRotation = Quaternion.identity;
            }
            if (spawnedTable != null) spawnedTable.SetActive(true);

            var spec = GameDatabase.GetSpecies(fish.speciesId);
            if (spec == null) return;

            GameObject prefab = null;
            var entry = speciesPrefabs.Find(p => p.modelId == spec.modelId);
            if (entry != null) prefab = entry.prefab;
            if (prefab == null && registry != null) prefab = registry.GetSpeciesPrefab(spec.modelId);

            if (prefab != null)
            {
                activeModelInstance = Instantiate(prefab, sortSpawnPoint);

                // Per 03_ASSET_CONTRACT (verified in Unity 2026-11-28):
                // 0 cm is at local x = +0.5, 100 cm at local x = -0.5; table top y ≈ 0.562 -> fish y ≈ 0.60
                float divisor = spec.modelId == "Fish_Penyu" ? 137f : 100f;
                float scaleFactor = Mathf.Max(0.12f, fish.sizeCm / divisor);
                activeModelInstance.transform.localScale = Vector3.Scale(Vector3.one * scaleFactor, spec.modelScale);

                // Snout -> +X (+90 deg yaw), snout at x = +0.5 -> pivot x = 0.5 - 0.5 * (sizeCm / 100)
                float halfLen = (fish.sizeCm / 100f) * 0.5f;
                activeModelInstance.transform.localPosition = new Vector3(0.5f - halfLen, 0.60f, 0.12f);
                activeModelInstance.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }

            // Show legal size threshold mark on ruler ONLY if player bought Buku Saku KKP
            if (legalMarkIndicator != null)
            {
                bool showMark = GameManager.Instance != null
                    && GameManager.Instance.State.hasPocketGuide
                    && fish.minLegalSizeCm > 0;
                legalMarkIndicator.gameObject.SetActive(showMark);
                if (showMark)
                {
                    float normX = 0.5f - Mathf.Clamp01(fish.minLegalSizeCm / 100f);
                    legalMarkIndicator.localPosition = new Vector3(normX, 0.58f, 0.20f);
                }
            }
        }

        public void ClearTable()
        {
            if (activeModelInstance != null)
            {
                Destroy(activeModelInstance);
                activeModelInstance = null;
            }
            if (spawnedTable != null)
                spawnedTable.SetActive(false);
            if (legalMarkIndicator != null)
                legalMarkIndicator.gameObject.SetActive(false);
            activeFish = null;
        }
    }
}
