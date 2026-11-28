// Handles light WASD/Arrow boat steering at sea + 3D FishingSpot markers from DLSceneBuilder.
using System.Collections.Generic;
using UnityEngine;
using DermagaLestari.World;

namespace DermagaLestari
{
    public class BoatMovementAndScouting : MonoBehaviour
    {
        [Header("Boat Steering")]
        public float moveSpeed = 7.0f;
        public float turnSpeed = 95f;
        public float seaBoundsRadius = 48f;
        public float spotRadius = 6.5f;

        readonly List<Vector3> scoutingSpots = new List<Vector3>();

        void Start()
        {
            BindSceneFishingMarkers();
        }

        public void BindSceneFishingMarkers()
        {
            scoutingSpots.Clear();
            var markersRoot = GameObject.Find("World/Markers")?.transform;
            if (markersRoot != null)
            {
                foreach (Transform child in markersRoot)
                {
                    if (child.name.StartsWith("FishingSpot_"))
                    {
                        Vector3 p = child.position;
                        p.y = 0f;
                        scoutingSpots.Add(p);
                    }
                }
            }

            if (scoutingSpots.Count == 0)
            {
                scoutingSpots.Add(new Vector3(-9f, 0f, 12f));
                scoutingSpots.Add(new Vector3(9f, 0f, 16f));
            }
        }

        public bool IsAtScoutingSpot()
        {
            Vector3 p = transform.position;
            p.y = 0f;
            foreach (var spot in scoutingSpots)
            {
                if (Vector3.Distance(p, spot) <= spotRadius) return true;
            }
            return false;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null || !gm.State.IsAtSea) return;
            if (gm.ActiveFishing != null && gm.ActiveFishing.IsActive) return;

            float v = Input.GetAxis("Vertical");
            float h = Input.GetAxis("Horizontal");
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
