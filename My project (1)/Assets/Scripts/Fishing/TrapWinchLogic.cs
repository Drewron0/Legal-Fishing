// Derek (winch) minigame for a heavy bubu (3+ fish inside). Pure C# so it can be unit tested; TrapWinchUI draws it.
// The player holds the crank: the rope tension climbs, and it falls again when the crank is released. The tension
// needle must stay inside the green zone: there the bubu rises fast, below it the rope is slack and slow, above the
// red line the rope strains (strain time is what makes fish slip out of the mesh). A slow swell moves the needle,
// so just holding or just tapping does not work. Quality = 1 - strain time / MaxStrainSeconds.
using UnityEngine;

namespace DermagaLestari
{
    public class TrapWinchLogic
    {
        public const float ZoneLo = 0.38f, ZoneHi = 0.68f, DangerAt = 0.84f;
        public const float CrankPerSec = 0.62f;          // tension gained per second of cranking (before the load factor)
        public const float SlackPerSec = 0.78f;          // tension lost per second when the crank is released
        public const float SwellAmount = 0.07f, SwellSpeed = 2.1f;
        public const float RisePerSecInZone = 0.17f, RisePerSecSlack = 0.05f, SinkPerSecDanger = 0.04f;
        public const float MaxStrainSeconds = 2.5f;

        public int Fish { get; private set; }
        public float Progress01 { get; private set; }    // 0 = bubu on the seabed, 1 = on deck
        public float Tension01 { get; private set; }     // what the needle shows (base tension + swell)
        public float StrainSeconds { get; private set; }
        public float Elapsed { get; private set; }
        public bool Done => Progress01 >= 1f;
        public float Quality01 => 1f - Mathf.Clamp01(StrainSeconds / MaxStrainSeconds);

        float baseTension;
        readonly float loadFactor;

        public TrapWinchLogic(int fishInside)
        {
            Fish = fishInside;
            loadFactor = 1f + 0.12f * Mathf.Max(0, fishInside - TrapLogic.HeavyFishCount); // each fish beyond 3 pulls harder
        }

        public void Tick(float dt, bool crank)
        {
            if (Done || dt <= 0f) return;
            Elapsed += dt;
            baseTension = Mathf.Clamp01(baseTension + (crank ? CrankPerSec * loadFactor : -SlackPerSec) * dt);
            Tension01 = Mathf.Clamp01(baseTension + SwellAmount * Mathf.Sin(Elapsed * SwellSpeed));

            if (Tension01 > DangerAt)
            {
                StrainSeconds += dt;
                Progress01 = Mathf.Max(0f, Progress01 - SinkPerSecDanger * dt);
            }
            else if (Tension01 >= ZoneLo && Tension01 <= ZoneHi) Progress01 += RisePerSecInZone * dt;
            else Progress01 += RisePerSecSlack * dt;
            Progress01 = Mathf.Min(1f, Progress01);
        }
    }
}
