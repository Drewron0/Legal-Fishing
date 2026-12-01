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
        float _hitCooldown;

        /// <summary>A short Indonesian name for what the boat hit, and whether it is a boat.</summary>
        static string DescribeObstacle(Transform t, out bool boat)
        {
            boat = false;
            for (var x = t; x != null; x = x.parent)
            {
                string n = x.name;
                if (n.StartsWith("Boat_") || n.StartsWith("Nelayan_") || n.StartsWith("Patrol") || n.StartsWith("Trawler")) { boat = true; return "perahu lain"; }
                if (n.Contains("Pier") || n.Contains("Dock")) return "tiang dermaga";
                if (n.Contains("Island") || n.Contains("Hinterland") || n.Contains("Shore")) return "pantai";
                if (n.Contains("Coral")) return "karang";
            }
            return "batu karang";
        }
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
            foreach (var school in FindObjectsByType<FishSchool>(FindObjectsInactive.Exclude))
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
            if (schoolName.Contains("Baronang")) return "fish_baronang";
            if (schoolName.Contains("Kakatua")) return "fish_kakatua";
            if (schoolName.Contains("Kuwe")) return "fish_kuwe";
            if (schoolName.Contains("Rajungan")) return "crus_rajungan";
            if (schoolName.Contains("Lobster")) return "crus_lobster_pasir";
            if (schoolName.Contains("Tuna")) return "fish_tuna_sirip_kuning";
            if (schoolName.Contains("Tongkol")) return "fish_tongkol";
            if (schoolName.Contains("Cakalang")) return "fish_cakalang";
            if (schoolName.Contains("Tenggiri")) return "fish_tenggiri";
            return "";
        }

        readonly Collider[] _overlapHits = new Collider[12];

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
            var gmS = GameManager.Instance;
            float speed = moveSpeed * (gmS != null && gmS.State != null && gmS.State.HasUpgrade("upg_engine_efficient") ? 1.2f : 1f); // Mesin Hemat: +20%
            if (gmS != null && gmS.State != null) speed *= Mathf.Lerp(1f, 0.6f, gmS.State.hullDamage / 100f); // a damaged hull is slow
            float impact01 = Mathf.Abs(v);
            Vector3 next = transform.position + transform.forward * (v * speed * dt);

            Vector2 flat = new Vector2(next.x, next.z);
            if (flat.magnitude > seaBoundsRadius)
            {
                flat = flat.normalized * seaBoundsRadius;
                next.x = flat.x;
                next.z = flat.y;
            }

            // QA NAV-03: Push cleanly away from reef boulders, islands, or dock piers so boat never clips
            string hitWhat = null; bool hitBoat = false;
            int hitCount = Physics.OverlapSphereNonAlloc(next + Vector3.up * 0.6f, 1.55f, _overlapHits);
            for (int i = 0; i < hitCount; i++)
            {
                var c = _overlapHits[i];
                if (c == null || c.isTrigger || c.transform.IsChildOf(transform)) continue;
                Vector3 closest = c.ClosestPoint(next + Vector3.up * 0.6f);
                Vector3 push = next - closest;
                push.y = 0f;
                float dist = push.magnitude;
                if (dist > 0.0001f && dist < 1.65f)
                    next += push.normalized * (1.65f - dist);
                else if (dist <= 0.0001f)
                    next = transform.position;
                if (dist < 1.5f && hitWhat == null && !c.name.StartsWith("Seabed")) { hitWhat = DescribeObstacle(c.transform, out hitBoat); }
            }

            // other fishermen's boats have no colliders: keep a 3 m gap and count a scrape (user 2026-12-01)
            var traffic = FishermenTraffic.Active;
            var other = traffic != null ? traffic.NearestBoat(next, 3.0f) : null;
            if (other != null)
            {
                Vector3 away = next - other.position; away.y = 0f;
                if (away.sqrMagnitude > 0.0001f) next = other.position + away.normalized * 3.0f;
                if (hitWhat == null) { hitWhat = "perahu nelayan"; hitBoat = true; }
            }

            _hitCooldown -= dt;
            if (hitWhat != null && _hitCooldown <= 0f && impact01 > 0.5f && gmS != null)
            {
                _hitCooldown = 1.6f;
                gmS.RegisterBoatCollision(hitBoat ? GameManager.BoatHit.Boat : GameManager.BoatHit.Obstacle, impact01, hitWhat);
            }
            // running over someone else's bubu buoy
            var rivals = RivalTraps.Active;
            string owner = rivals != null && impact01 > 0.3f ? rivals.TryHit(next, 1.6f) : null;
            if (owner != null && gmS != null) gmS.RegisterBoatCollision(GameManager.BoatHit.RivalTrap, impact01, owner);

            if (WaterSurface.Active != null)
                next.y = WaterSurface.Active.WaterLevel;

            transform.position = next;
        }
    }
}
