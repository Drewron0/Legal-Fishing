// Handles light WASD/Arrow boat steering at sea + 3D water ripple scouting spots.
using UnityEngine;
using DermagaLestari.World;

namespace DermagaLestari
{
    public class BoatMovementAndScouting : MonoBehaviour
    {
        [Header("Boat Steering")]
        public float moveSpeed = 6.5f;
        public float turnSpeed = 95f;
        public float seaBoundsRadius = 35f;

        [Header("Scouting Spots")]
        public int spotCount = 3;
        public float spotRadius = 4.5f;

        Vector3[] scoutingSpots = new Vector3[0];

        void Start()
        {
            RespawnScoutingSpots();
        }

        public void RespawnScoutingSpots()
        {
            scoutingSpots = new Vector3[spotCount];
            for (int i = 0; i < spotCount; i++)
            {
                float angle = (i / (float)spotCount) * Mathf.PI * 2f + Random.Range(-0.4f, 0.4f);
                float dist = Random.Range(8f, seaBoundsRadius * 0.75f);
                scoutingSpots[i] = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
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

        public Vector3 GetNearestSpotDirection()
        {
            Vector3 best = Vector3.zero;
            float bestDist = float.MaxValue;
            Vector3 p = transform.position; p.y = 0f;
            foreach (var spot in scoutingSpots)
            {
                float d = Vector3.Distance(p, spot);
                if (d < bestDist) { bestDist = d; best = spot - p; }
            }
            return best;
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

            // Clamp within sea play zone
            Vector2 flat = new Vector2(next.x, next.z);
            if (flat.magnitude > seaBoundsRadius)
            {
                flat = flat.normalized * seaBoundsRadius;
                next.x = flat.x;
                next.z = flat.y;
            }

            // Sample wave height if WaterSurface is active
            if (WaterSurface.Active != null)
                next.y = WaterSurface.Active.WaterLevel;

            transform.position = next;
        }
    }
}
