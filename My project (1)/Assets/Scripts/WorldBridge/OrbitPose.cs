// Camera math of the dock explore mode: an orbit around a pivot, with limits so the view stays in the harbour,
// above the water and out of the hill behind the village. Pure functions (tested in DockOrbitTests).
using UnityEngine;

namespace DermagaLestari
{
    public struct OrbitPose
    {
        public Vector3 pivot;
        public float yaw, pitch, distance, fov;

        public const float MinPitch = -1f, MaxPitch = 70f, MaxDistance = 60f;
        public const float WaterClearance = 0.45f, GroundClearance = 0.35f;
        const float HillStartZ = -36f, HillSlope = 0.75f; // the hinterland has no collider: keep above its slope
        public static readonly Vector3 PivotMin = new Vector3(-36f, 0.2f, -34f);
        public static readonly Vector3 PivotMax = new Vector3(36f, 10f, 52f);

        public OrbitPose(Vector3 pivot, float yaw, float pitch, float distance, float fov)
        {
            this.pivot = pivot; this.yaw = yaw; this.pitch = pitch; this.distance = distance; this.fov = fov;
        }

        public Quaternion Rotation => Quaternion.Euler(pitch, yaw, 0f);
        public Vector3 Position => pivot - Rotation * Vector3.forward * distance;

        /// <summary>anchored = the pivot is on a model (a boat far out, fish under water): only the angles are limited.</summary>
        public OrbitPose Clamped(float minDistance, bool anchored = false)
        {
            var p = this;
            if (!anchored)
                p.pivot = new Vector3(Mathf.Clamp(pivot.x, PivotMin.x, PivotMax.x), Mathf.Clamp(pivot.y, PivotMin.y, PivotMax.y),
                    Mathf.Clamp(pivot.z, PivotMin.z, PivotMax.z));
            p.pitch = Mathf.Clamp(pitch, MinPitch, MaxPitch);
            p.distance = Mathf.Clamp(distance, minDistance, MaxDistance);
            return p;
        }

        /// <summary>The orbit whose camera sits at <paramref name="from"/> and looks at <paramref name="to"/>.</summary>
        public static OrbitPose LookingAt(Vector3 from, Vector3 to, float fov)
        {
            var d = to - from;
            float dist = d.magnitude;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = dist > 1e-4f ? Mathf.Asin(Mathf.Clamp(-d.y / dist, -1f, 1f)) * Mathf.Rad2Deg : 0f;
            return new OrbitPose(to, yaw, pitch, dist, fov);
        }

        /// <summary>Between two views. <paramref name="lift"/> raises the middle of a long move so the camera flies over
        /// the harbour instead of through it.</summary>
        public static OrbitPose Blend(OrbitPose a, OrbitPose b, float t, float lift)
        {
            t = Mathf.Clamp01(t);
            float arc = Mathf.Sin(t * Mathf.PI) * lift;
            return new OrbitPose(
                Vector3.Lerp(a.pivot, b.pivot, t) + Vector3.up * (arc * 0.35f),
                Mathf.LerpAngle(a.yaw, b.yaw, t),
                Mathf.Lerp(a.pitch, b.pitch, t),
                Mathf.Lerp(a.distance, b.distance, t) + arc,
                Mathf.Lerp(a.fov, b.fov, t));
        }

        /// <summary>Lowest height the camera may have at <paramref name="p"/>; groundY = float.MinValue over open water.</summary>
        public static float FloorY(Vector3 p, float groundY)
        {
            float floor = WaterClearance;
            if (groundY > float.MinValue) floor = Mathf.Max(floor, groundY + GroundClearance);
            if (p.z < HillStartZ) floor = Mathf.Max(floor, 1.4f + (HillStartZ - p.z) * HillSlope);
            return floor;
        }

        /// <summary>Distance at which a sphere of this radius fills the view comfortably.</summary>
        public static float FitDistance(float radius, float fov) => radius / Mathf.Sin(fov * 0.5f * Mathf.Deg2Rad) * 1.05f;
    }
}
