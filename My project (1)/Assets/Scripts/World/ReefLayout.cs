using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// Shared layout of the CoralReefScene: the scene builder places coral around these centres and gameplay
    /// (bubu placement: on coral = damage, near coral = snag risk) reads the same data, so both always agree.
    /// Positions are world XZ in metres (y ignored).
    /// </summary>
    public static class ReefLayout
    {
        public static readonly Vector3[] CoralClusters =
        {
            new Vector3(-10, 0, 10), new Vector3(9, 0, 14), new Vector3(-4, 0, 24),
            new Vector3(14, 0, -2), new Vector3(-15, 0, -4), new Vector3(4, 0, 34)
        };

        /// <summary>Coral pieces are scattered up to this far (per axis) from a cluster centre.</summary>
        public const float ClusterSpread = 4.5f;

        /// <summary>Within this distance of a centre the seabed is live coral.</summary>
        public const float OnCoralRadius = 5f;

        /// <summary>Within this distance a line or trap can snag on coral.</summary>
        public const float NearCoralRadius = 9f;

        /// <summary>Distance (XZ) to the closest coral cluster centre.</summary>
        public static float DistanceToCoral(Vector3 worldPos)
        {
            float best = float.MaxValue;
            for (int i = 0; i < CoralClusters.Length; i++)
            {
                float dx = worldPos.x - CoralClusters[i].x, dz = worldPos.z - CoralClusters[i].z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < best) best = d;
            }
            return best;
        }
    }
}
