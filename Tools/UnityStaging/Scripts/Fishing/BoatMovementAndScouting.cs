// Handles WASD/Arrow boat steering (Input System) + habitat-aware FishSchool & FishingSpot detection.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using DermagaLestari.World;

namespace DermagaLestari
{
    public class BoatMovementAndScouting : MonoBehaviour
    {
        [Header("Boat Steering")]
        public float moveSpeed = 7.0f;
        public float turnSpeed = 95f;
        public float seaBoundsRadius = 48f;
        public float spotRadius = 9.0f;

        readonly List<Vector3> scoutingSpots = new List<Vector3>();
        readonly List<(Vector3 pos, string speciesId)> habitatZones = new List<(Vector3, string)>();

        void Start()
        {
            BindSceneFishingMarkers();
        }

        public void BindSceneFishingMarkers()
        {
            scoutingSpots.Clear();
            habitatZones.Clear();

            var markersRoot = GameObject.Find("World/Markers")?.transform;
            if (markersRoot != null)
            {
                foreach (Transform child in markersRoot)
                {
                    if (child.name.StartsWith("FishingSpot_"))
                    {
                        Vector3 p = child.position; p.y = 0f;
                        scoutingSpots.Add(p);
                    }
                }
            }

            // Bind directly to Claude Code's visible FishSchools in CoralReefScene & OpenSeaScene
            foreach (var school in FindObjectsByType<FishSchool>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                string sid = MapSchoolNameToSpeciesId(school.gameObject.name);
                if (!string.IsNullOrEmpty(sid))
                {
                    Vector3 p = school.transform.position; p.y = 0f;
                    habitatZones.Add((p, sid));
                }
            }
        }

        /// <summary>Returns the speciesId of the visible 3D FishSchool nearest to the player's boat.</summary>
        public string GetNearestHabitatSpeciesId()
        {
            Vector3 p = transform.position; p.y = 0f;
            string bestId = "";
            float bestDist = spotRadius;

            foreach (var hz in habitatZones)
            {
                float d = Vector3.Distance(p, hz.pos);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestId = hz.speciesId;
                }
            }
            return bestId;
        }

        static string MapSchoolNameToSpeciesId(string schoolName)
        {
            if (schoolName.Contains("Kembung")) return "fish_kembung";
            if (schoolName.Contains("EkorKuning")) return "fish_ekor_kuning";
            if (schoolName.Contains("Kakap")) return "fish_kakap_merah";
            if (schoolName.Contains("Kerapu")) return "fish_kerapu_macan";
            if (schoolName.Contains("Napoleon")) return "fish_napoleon";
            if (schoolName.Contains("Cumi")) return "moll_cumi";
            if (schoolName.Contains("Tuna")) return "fish_tuna_sirip_kuning";
            if (schoolName.Contains("Tongkol")) return "fish_tongkol";
            if (schoolName.Contains("Tenggiri")) return "fish_tenggiri";
            return "";
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null || !gm.State.IsAtSea) return;
            if (gm.ActiveFishing != null && gm.ActiveFishing.IsActive) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            float v = 0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;

            float h = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;

            if (Mathf.Abs(v) < 0.05f && Mathf.Abs(h) < 0.05f) return;

            float dt = Time.deltaTime;
            transform.Rotate(0f, h * turnSpeed * dt, 0f);
            Vector3 next = transform.position + transform.forward * (v * moveSpeed * dt);

            Vector2 flat = new Vector2(next.x, next.z);
            if (flat.magnitude > seaBoundsRadius)
            {
                flat = flat.normalized * seaBoundsRadius;
                next.x = flat.x;
                next.z = flat.y;
            }

            if (WaterSurface.Active != null)
                next.y = WaterSurface.Active.WaterLevel;

            transform.position = next;
        }
    }
}
