// Pure C# Fishing Session: Pre-rolls species before minigame, computes unique PullStyle needle
// behavior, supports early Cut Line (for protected species), and evaluates Grade-A Sweet Spot.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public class FishingSession
    {
        public FishItem PendingFish { get; private set; }
        public PullStyle CurrentPullStyle { get; private set; }
        public float GreenZoneStart { get; private set; }
        public float GreenZoneWidth { get; private set; }
        public float SweetSpotStart { get; private set; }
        public float SweetSpotWidth { get; private set; }
        public float PointerPos { get; private set; }
        public float Tension01 { get; private set; }
        public bool IsActive { get; private set; }
        public string ActiveGearId { get; private set; }

        float pointerDir = 1f;
        float dashTimer;
        float baseNeedleSpeed;

        public FishItem PreparePreRolledCatch(GameState state, MapDef mapDef, GearDef gear, string usedBaitId, System.Random rng, string preferredSpeciesId = "")
        {
            // 1. Roll Rarity modified by Bait & Gear
            int wCommon = mapDef.wCommon;
            int wMedium = mapDef.wMedium;
            int wHigh = mapDef.wHigh;
            int wProtected = Mathf.Max(1, Mathf.RoundToInt(mapDef.wProtected * gear.protectedBycatchMod));

            if (usedBaitId == "cons_bait_udang" || usedBaitId == "cons_bait_cumi")
            {
                wCommon = Mathf.Max(12, wCommon - 18);
                wHigh += 18;
            }

            int totalWeight = wCommon + wMedium + wHigh + wProtected;
            int roll = rng.Next(0, totalWeight);

            Rarity chosenRarity = Rarity.Common;
            if (roll < wProtected) chosenRarity = Rarity.Protected;
            else if (roll < wProtected + wHigh) chosenRarity = Rarity.High;
            else if (roll < wProtected + wHigh + wMedium) chosenRarity = Rarity.Medium;

            SpeciesDef species = GameDatabase.RollSpeciesFor(mapDef.id, chosenRarity, rng, preferredSpeciesId, gear.category == GearCategory.Trap);
            if (species == null) return null;

            // 2. Roll Size (Guaranteed Day 1 cast 2/3 juvenile Kakap for tutorial/QA-FSH-06)
            int sizeCm = rng.Next(species.sizeMinCm, species.sizeMaxCm + 1);
            if (state != null && state.day == 1 && mapDef.id == "coral_reef" && state.reefCastsToday >= 2 && !state.HasFlag("seen_day1_juvenile"))
            {
                species = GameDatabase.GetSpecies("fish_kakap_merah") ?? species;
                sizeCm = 23; // Below minLegalSizeCm (30)
                state.story.storyFlags.Add("seen_day1_juvenile");
            }
            else if (gear.category == GearCategory.NetIllegal && species.minLegalSizeCm > 0 && rng.NextDouble() < 0.70)
            {
                sizeCm = rng.Next(species.sizeMinCm, Mathf.Max(species.sizeMinCm, species.minLegalSizeCm));
            }
            else if (gear.juvenileAvoidance > 0f && species.minLegalSizeCm > 0 && sizeCm < species.minLegalSizeCm && rng.NextDouble() < gear.juvenileAvoidance)
            {
                sizeCm = rng.Next(species.minLegalSizeCm, species.sizeMaxCm + 1);
            }
            else if (state != null && state.dolphinGuideDay == state.day && species.minLegalSizeCm > 0 && sizeCm < species.minLegalSizeCm && rng.NextDouble() < 0.40)
            {
                sizeCm = rng.Next(species.minLegalSizeCm, species.sizeMaxCm + 1); // dolphins lead to adult schools
            }

            FishLegalStatus status = FishLegalStatus.LegalSize;
            if (species.isProtected) status = FishLegalStatus.ProtectedSpecies;
            else if (species.isCitesRestricted) status = FishLegalStatus.CitesRestricted;
            else if (species.minLegalSizeCm > 0 && sizeCm < species.minLegalSizeCm) status = FishLegalStatus.TooSmall;

            PendingFish = new FishItem
            {
                uid = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + rng.Next(1, 999),
                speciesId = species.id,
                speciesName = species.localName,
                mapId = mapDef.id,
                sizeCm = sizeCm,
                minLegalSizeCm = species.minLegalSizeCm,
                basePrice = species.priceTPI,
                isGradeA = state.iceActiveThisTrip,
                status = status
            };

            // 3. Configure Minigame parameters by PullStyle & Gear
            CurrentPullStyle = species.pullStyle;
            float width = 0.26f + gear.greenZoneBonus;
            if (mapDef.id == "open_sea") width -= 0.04f;
            GreenZoneWidth = Mathf.Clamp(width, 0.14f, 0.55f);
            GreenZoneStart = 0.16f + (float)rng.NextDouble() * (0.68f - GreenZoneWidth);

            SweetSpotWidth = GreenZoneWidth * 0.28f;
            SweetSpotStart = GreenZoneStart + (GreenZoneWidth - SweetSpotWidth) * 0.5f;

            PointerPos = 0.08f;
            Tension01 = 0.25f;
            ActiveGearId = gear != null ? gear.id : "gear_rod_bamboo";
            pointerDir = 1f;
            dashTimer = 0f;
            baseNeedleSpeed = 0.85f * mapDef.minigameDifficulty * gear.needleSpeedMultiplier;
            IsActive = true;

            return PendingFish;
        }

        /// <summary>Advances needle position (0..1) using species-specific pull personality.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsActive) return;

            float speed = baseNeedleSpeed;
            dashTimer += deltaTime;

            switch (CurrentPullStyle)
            {
                case PullStyle.Darting:
                    // Sudden bursts every ~0.8s
                    if (Mathf.Sin(dashTimer * 6.5f) > 0.7f) speed *= 1.65f;
                    break;
                case PullStyle.HeavyBottom:
                    // Heavy downward drag, slower rise
                    speed *= pointerDir > 0 ? 0.75f : 1.35f;
                    break;
                case PullStyle.ThrashingGiant:
                    // High variance surges (Tuna)
                    speed *= 1.15f + 0.55f * Mathf.Abs(Mathf.Sin(dashTimer * 4.5f));
                    break;
                case PullStyle.SlowSteadyProtected:
                    // Recognizable slow & heavy rhythm (Penyu / Hiu)
                    speed *= 0.62f;
                    break;
            }

            PointerPos += pointerDir * speed * deltaTime;
            if (PointerPos >= 0.96f) { PointerPos = 0.96f; pointerDir = -1f; }
            if (PointerPos <= 0.04f) { PointerPos = 0.04f; pointerDir = 1f; }

            // Dynamic line tension (Docs/08): climbs when fish thrashes outside green zone, settles inside zone
            bool inZone = PointerPos >= GreenZoneStart && PointerPos <= (GreenZoneStart + GreenZoneWidth);
            float center = GreenZoneStart + GreenZoneWidth * 0.5f;
            float dist = Mathf.Abs(PointerPos - center);
            float targetTension = inZone
                ? 0.24f + dist * 0.6f
                : Mathf.Clamp01(0.45f + dist * 1.15f + (CurrentPullStyle == PullStyle.ThrashingGiant ? 0.14f : 0f));
            Tension01 = Mathf.MoveTowards(Tension01, targetTension, deltaTime * 0.85f);
        }

        /// <summary>Player eases line out (Shift / UI Ulur) to relieve high tension & trigger handline/rod slack.</summary>
        public void EaseTension(float amount = 0.28f)
        {
            if (!IsActive) return;
            Tension01 = Mathf.Clamp01(Tension01 - amount);
            float center = GreenZoneStart + GreenZoneWidth * 0.5f;
            PointerPos = Mathf.MoveTowards(PointerPos, center, 0.12f);
        }

        /// <summary>Player presses REEL IN. Returns caught FishItem if inside green zone, else null.</summary>
        public FishItem FinishReelIn(out bool hitSweetSpot)
        {
            hitSweetSpot = false;
            if (!IsActive) return null;
            IsActive = false;

            bool success = PointerPos >= GreenZoneStart && PointerPos <= (GreenZoneStart + GreenZoneWidth);
            if (!success)
            {
                PendingFish = null;
                GameEvents.RaiseSfx(SfxType.LineSnap);
                GameEvents.RaiseToast("Tali terlepas! Meleset dari zona hijau.", ToastType.Warn);
                return null;
            }

            hitSweetSpot = PointerPos >= SweetSpotStart && PointerPos <= (SweetSpotStart + SweetSpotWidth);
            if (hitSweetSpot)
            {
                PendingFish.isGradeA = true;
                GameEvents.RaiseCameraShake(0.18f, 0.15f);
                GameEvents.RaiseSfx(SfxType.Success);
            }
            else
            {
                GameEvents.RaiseSfx(SfxType.Splash);
            }

            var caught = PendingFish;
            PendingFish = null;
            GameEvents.RaiseFishCaught(caught);
            return caught;
        }

        /// <summary>Experienced anglers can cut/slack line early when recognizing SlowSteadyProtected pull.</summary>
        public void CutLineReleaseEarly(GameState state)
        {
            if (!IsActive) return;
            IsActive = false;
            bool wasProtected = PendingFish != null && (PendingFish.status == FishLegalStatus.ProtectedSpecies || PendingFish.status == FishLegalStatus.CitesRestricted);
            PendingFish = null;

            if (wasProtected && state != null)
            {
                state.reputation = Mathf.Clamp(state.reputation + 5, 0, 100);
                GameEvents.RaiseToast("Cerdas! Mengenali tarikan satwa dilindungi & memutus tali (+5 Reputasi).", ToastType.Success);
                SaveManager.Save(state);
                GameEvents.RaiseStateChanged();
            }
            else
            {
                GameEvents.RaiseToast("Tali dikendurkan dan dilepas.", ToastType.Info);
            }
        }
    }
}
