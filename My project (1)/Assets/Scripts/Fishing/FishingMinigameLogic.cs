// Pure C# Fishing Session: pre-rolls the species before the fight, then runs one of two minigames
// (tester feedback 2026-11-30: the single "press in the green" bar was not fun enough):
//  - Tracking ("Tahan"): Stardew-like. The fish moves up and down a vertical track with a behaviour that depends on
//    the species and the sea; the player holds SPACE / the button to lift a green catch bar and keep the fish inside it.
//    Progress fills while the fish is inside and drains outside. Bar size depends on the rod and the bait.
//  - Timing ("Hentak"): a needle sweeps a bar with a green centre and yellow edges. Three presses in a row; every press
//    must land in a zone and at least one must be green. Zone sizes depend on the species and the sea, needle speed on
//    the rod and the bait. Three greens = Grade-A.
// The GEAR picks the minigame (user 2026-12-01): every rod (bamboo, carbon pro) = Tracking, every handline = Timing.
// The FISH and the BAIT change the controls inside it: pull style sets the movement (darting dashes, heavy fish sink and
// drag, giants surge, protected animals are slow and heavy), the size of this fish makes it faster and stronger, and the
// bait calms it (favourite bait most, no bait = jumpy fish).
using System;
using UnityEngine;

namespace DermagaLestari
{
    public enum MinigameKind { Tracking, Timing }

    public class FishingSession
    {
        public FishItem PendingFish { get; private set; }
        public PullStyle CurrentPullStyle { get; private set; }
        public MinigameKind Kind { get; private set; }

        // Shared view of "where is the fish / where is the safe zone" (0..1), used by the 3D rig and older callers:
        // Timing: PointerPos = needle, GreenZone = green centre. Tracking: PointerPos = fish, GreenZone = catch bar.
        public float GreenZoneStart { get; private set; }
        public float GreenZoneWidth { get; private set; }
        public float SweetSpotStart { get; private set; }
        public float SweetSpotWidth { get; private set; }
        public float PointerPos { get; private set; }
        public float Tension01 { get; private set; }
        public bool IsActive { get; private set; }
        public string ActiveGearId { get; private set; }

        // Timing
        public float YellowStart { get; private set; }
        public float YellowWidth { get; private set; }
        public int Round { get; private set; }               // presses done (0..3)
        public readonly int[] Results = new int[3];          // 0 = not yet, 1 = miss, 2 = yellow, 3 = green
        public const int TimingRounds = 3;
        public const int MaxMisses = 3;
        public int Misses { get; private set; }

        // Tracking
        public float FishPos { get; private set; }
        public float BarPos { get; private set; }            // bottom of the catch bar
        public float BarSize { get; private set; }
        public float Progress01 { get; private set; }
        public bool Holding;                                 // set by the UI every frame
        public bool LastCaught { get; private set; }         // result of the last finished fight
        public bool InZone => PointerPos >= GreenZoneStart && PointerPos <= GreenZoneStart + GreenZoneWidth;

        float pointerDir = 1f, needleSpeed, dashTimer, burstTimer, burstLeft, barGravity = 2.2f;
        /// <summary>How hard this fish fights, 0.85 (smallest of its kind) .. 1.15 (largest). Read by the UI and tests.</summary>
        public float FightStrength { get; private set; } = 1f;
        /// <summary>Bait effect on the fish's movement: 0.85 favourite bait, 0.95 other bait, 1.10 no bait.</summary>
        public float BaitCalm { get; private set; } = 1f;
        float barVel, fishTarget, fishSpeed, fishTimer, fishJitter;
        bool slipped;
        System.Random rng = new System.Random();

        public FishItem PreparePreRolledCatch(GameState state, MapDef mapDef, GearDef gear, string usedBaitId, System.Random rng, string preferredSpeciesId = "")
        {
            this.rng = rng ?? new System.Random();
            // 1. Roll Rarity modified by Bait & Gear
            int wCommon = mapDef.wCommon;
            int wMedium = mapDef.wMedium;
            int wHigh = mapDef.wHigh;
            int wProtected = Mathf.Max(1, Mathf.RoundToInt(mapDef.wProtected * gear.protectedBycatchMod));

            bool baited = usedBaitId == "cons_bait_udang" || usedBaitId == "cons_bait_cumi";
            if (baited)
            {
                wCommon = Mathf.Max(12, wCommon - 18);
                wHigh += 18;
            }

            int totalWeight = wCommon + wMedium + wHigh + wProtected;
            int roll = this.rng.Next(0, totalWeight);

            Rarity chosenRarity = Rarity.Common;
            if (roll < wProtected) chosenRarity = Rarity.Protected;
            else if (roll < wProtected + wHigh) chosenRarity = Rarity.High;
            else if (roll < wProtected + wHigh + wMedium) chosenRarity = Rarity.Medium;

            SpeciesDef species = GameDatabase.RollSpeciesFor(mapDef.id, chosenRarity, this.rng, preferredSpeciesId, gear.category == GearCategory.Trap);
            if (species == null) return null;

            // 2. Roll Size (Guaranteed Day 1 cast 2/3 juvenile Kakap for tutorial/QA-FSH-06)
            int sizeCm = this.rng.Next(species.sizeMinCm, species.sizeMaxCm + 1);
            if (state != null && state.day == 1 && mapDef.id == "coral_reef" && state.reefCastsToday >= 2 && !state.HasFlag("seen_day1_juvenile"))
            {
                species = GameDatabase.GetSpecies("fish_kakap_merah") ?? species;
                sizeCm = 45; // Below Lm kakap (58)
                state.story.storyFlags.Add("seen_day1_juvenile");
            }
            else if (gear.category == GearCategory.NetIllegal && species.minLegalSizeCm > 0 && this.rng.NextDouble() < 0.70)
            {
                sizeCm = this.rng.Next(species.sizeMinCm, Mathf.Max(species.sizeMinCm, species.minLegalSizeCm));
            }
            else if (gear.juvenileAvoidance > 0f && species.minLegalSizeCm > 0 && sizeCm < species.minLegalSizeCm && this.rng.NextDouble() < gear.juvenileAvoidance)
            {
                sizeCm = this.rng.Next(species.minLegalSizeCm, species.sizeMaxCm + 1);
            }
            else if (state != null && state.dolphinGuideDay == state.day && species.minLegalSizeCm > 0 && sizeCm < species.minLegalSizeCm && this.rng.NextDouble() < 0.40)
            {
                sizeCm = this.rng.Next(species.minLegalSizeCm, species.sizeMaxCm + 1); // dolphins lead to adult schools
            }

            FishLegalStatus status = FishLegalStatus.LegalSize;
            if (species.isProtected) status = FishLegalStatus.ProtectedSpecies;
            else if (species.isCitesRestricted) status = FishLegalStatus.CitesRestricted;
            else if (species.minLegalSizeCm > 0 && sizeCm < species.minLegalSizeCm) status = FishLegalStatus.TooSmall;

            PendingFish = new FishItem
            {
                uid = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + this.rng.Next(1, 999),
                speciesId = species.id,
                speciesName = species.localName,
                mapId = mapDef.id,
                sizeCm = sizeCm,
                minLegalSizeCm = species.minLegalSizeCm,
                basePrice = species.priceTPI,
                isGradeA = state != null && state.iceActiveThisTrip,
                status = status
            };

            // 3. Configure the minigame from species, sea, rod and bait
            CurrentPullStyle = species.pullStyle;
            Kind = gear != null && gear.method == FishingMethod.Handline ? MinigameKind.Timing : MinigameKind.Tracking;
            bool openSea = mapDef.id == "open_sea";
            bool favourite = baited && usedBaitId == species.favoriteBaitId;
            float baitBonus = baited ? (favourite ? 0.08f : 0.04f) : 0f;
            BaitCalm = baited ? (favourite ? 0.85f : 0.95f) : 1.10f;
            float span = Mathf.Max(1, species.sizeMaxCm - species.sizeMinCm);
            FightStrength = 0.85f + 0.30f * Mathf.Clamp01((sizeCm - species.sizeMinCm) / span);
            burstTimer = 0.6f; burstLeft = 0f;
            ActiveGearId = gear != null ? gear.id : "gear_rod_bamboo";
            Tension01 = 0.25f;
            dashTimer = 0f;
            Round = 0;
            for (int i = 0; i < Results.Length; i++) Results[i] = 0;
            Misses = 0;
            slipped = false;

            if (Kind == MinigameKind.Timing)
            {
                // zone sizes by how the species pulls on a handline
                float green, yellow, styleSpeed;
                switch (species.pullStyle)
                {
                    case PullStyle.Steady:              green = 0.12f; yellow = 0.34f; styleSpeed = 1.00f; break;
                    case PullStyle.HeavyBottom:         green = 0.09f; yellow = 0.30f; styleSpeed = 0.90f; break;
                    case PullStyle.Darting:             green = 0.10f; yellow = 0.30f; styleSpeed = 1.10f; break;
                    case PullStyle.ThrashingGiant:      green = 0.08f; yellow = 0.28f; styleSpeed = 1.25f; break;
                    default: /* SlowSteadyProtected */  green = 0.07f; yellow = 0.26f; styleSpeed = 0.75f; break;
                }
                if (openSea) { green *= 0.85f; yellow *= 0.85f; }
                green += gear.greenZoneBonus * 0.25f + baitBonus * 0.5f;
                yellow += gear.greenZoneBonus * 0.40f + baitBonus;
                YellowWidth = Mathf.Clamp(yellow, 0.20f, 0.60f);
                GreenZoneWidth = Mathf.Clamp(green, 0.06f, YellowWidth * 0.6f);
                PlaceTimingZone();
                // needle speed: rod (needleSpeedMultiplier), sea difficulty, slower with bait (the fish bites calmer)
                needleSpeed = 0.95f * styleSpeed * FightStrength * mapDef.minigameDifficulty * gear.needleSpeedMultiplier
                              * (baited ? (favourite ? 0.80f : 0.90f) : 1.05f);
                PointerPos = 0.04f;
                pointerDir = 1f;
            }
            else
            {
                BarSize = Mathf.Clamp(0.26f + gear.greenZoneBonus * 0.5f + baitBonus - (openSea ? 0.02f : 0f), 0.18f, 0.44f);
                BarPos = 0.05f;
                barVel = 0f;
                FishPos = 0.17f; // starts inside the bar
                fishTarget = 0.5f;
                fishTimer = 0f;
                fishJitter = 0f;
                fishSpeed = (species.pullStyle == PullStyle.ThrashingGiant ? 0.56f : species.pullStyle == PullStyle.Darting ? 0.50f
                             : species.pullStyle == PullStyle.HeavyBottom ? 0.34f : 0.30f)
                            * (openSea ? 1.1f : 1f) * Mathf.Sqrt(Mathf.Max(0.5f, mapDef.minigameDifficulty)) * FightStrength * BaitCalm;
                // heavy bottom fish pull the bar down harder; big fish of any kind a little more
                barGravity = (species.pullStyle == PullStyle.HeavyBottom ? 2.6f : 2.2f) * Mathf.Lerp(1f, FightStrength, 0.5f);
                Progress01 = 0.35f;
                SyncTrackingView();
            }
            SweetSpotWidth = GreenZoneWidth;
            SweetSpotStart = GreenZoneStart;

            IsActive = true;
            return PendingFish;
        }

        void PlaceTimingZone()
        {
            float centre = 0.25f + (float)rng.NextDouble() * 0.5f;
            YellowStart = Mathf.Clamp(centre - YellowWidth * 0.5f, 0.04f, 0.96f - YellowWidth);
            GreenZoneStart = YellowStart + (YellowWidth - GreenZoneWidth) * 0.5f;
            SweetSpotStart = GreenZoneStart;
        }

        void SyncTrackingView()
        {
            PointerPos = FishPos;
            GreenZoneStart = BarPos;
            GreenZoneWidth = BarSize;
        }

        /// <summary>Advances the minigame. For Tracking the UI sets <see cref="Holding"/> before calling this.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsActive) return;
            dashTimer += deltaTime;
            if (Kind == MinigameKind.Timing) TickTiming(deltaTime);
            else TickTracking(deltaTime);
        }

        void TickTiming(float dt)
        {
            float speed = needleSpeed * (1f + 0.12f * Round); // a little faster every press
            if (CurrentPullStyle == PullStyle.HeavyBottom) speed *= pointerDir > 0 ? 0.8f : 1.3f; // drags back toward the bottom
            if (CurrentPullStyle == PullStyle.Darting || CurrentPullStyle == PullStyle.ThrashingGiant)
            {
                // the line jerks: short bursts of speed now and then (shorter gaps without bait)
                if (burstLeft > 0f) { burstLeft -= dt; speed *= 1.8f; }
                else if ((burstTimer -= dt) <= 0f)
                {
                    burstLeft = 0.22f;
                    burstTimer = (0.7f + (float)rng.NextDouble() * 0.8f) / BaitCalm;
                }
            }
            PointerPos += pointerDir * speed * dt;
            if (PointerPos >= 0.98f) { PointerPos = 0.98f; pointerDir = -1f; }
            if (PointerPos <= 0.02f) { PointerPos = 0.02f; pointerDir = 1f; }

            float centre = GreenZoneStart + GreenZoneWidth * 0.5f;
            float target = Mathf.Clamp01(0.25f + Mathf.Abs(PointerPos - centre) * 1.3f);
            Tension01 = Mathf.MoveTowards(Tension01, target, dt * 1.2f);
        }

        void TickTracking(float dt)
        {
            // fish behaviour
            fishTimer -= dt;
            if (fishTimer <= 0f)
            {
                switch (CurrentPullStyle)
                {
                    case PullStyle.Darting:        // sudden long dashes
                        fishTarget = (float)rng.NextDouble();
                        fishTimer = 0.45f + (float)rng.NextDouble() * 0.6f;
                        break;
                    case PullStyle.ThrashingGiant: // big surges, never still
                        fishTarget = rng.NextDouble() < 0.5 ? 0.1f + (float)rng.NextDouble() * 0.3f : 0.6f + (float)rng.NextDouble() * 0.35f;
                        fishTimer = 0.35f + (float)rng.NextDouble() * 0.45f;
                        break;
                    case PullStyle.HeavyBottom:    // dives for the bottom, rarely comes up
                        fishTarget = 0.05f + (float)rng.NextDouble() * 0.45f;
                        fishTimer = 0.8f + (float)rng.NextDouble() * 0.8f;
                        break;
                    case PullStyle.SlowSteadyProtected: // slow and heavy, always sinking back (recognisable: cut the line)
                        fishTarget = 0.1f + (float)rng.NextDouble() * 0.45f;
                        fishTimer = 1.4f + (float)rng.NextDouble() * 1.2f;
                        break;
                    default:
                        fishTarget = 0.15f + (float)rng.NextDouble() * 0.7f;
                        fishTimer = 0.9f + (float)rng.NextDouble() * 0.9f;
                        break;
                }
            }
            if (CurrentPullStyle == PullStyle.ThrashingGiant) fishJitter = Mathf.Sin(dashTimer * 17f) * 0.025f;
            FishPos = Mathf.Clamp(Mathf.MoveTowards(FishPos, fishTarget, fishSpeed * dt) + fishJitter * dt * 10f, 0.02f, 0.98f);

            // catch bar: hold to rise, gravity pulls it down, bounces softly at the ends
            barVel += (Holding ? 2.9f : -barGravity) * dt;
            barVel = Mathf.Clamp(barVel, -1.4f, 1.4f);
            BarPos += barVel * dt;
            if (BarPos < 0f) { BarPos = 0f; barVel = Mathf.Abs(barVel) * 0.25f; }
            if (BarPos > 1f - BarSize) { BarPos = 1f - BarSize; barVel = -Mathf.Abs(barVel) * 0.25f; }
            SyncTrackingView();

            bool inside = InZone;
            bool grace = dashTimer < 1f; // the first second never drains: time to find the fish
            Progress01 = Mathf.Clamp01(Progress01 + (inside ? 0.28f : (grace ? 0f : -0.15f)) * dt);
            if (!inside) slipped = true;
            Tension01 = Mathf.MoveTowards(Tension01, inside ? 0.3f : 0.85f, dt * 1.5f);

            if (Progress01 >= 1f) Complete(true, !slipped);
            else if (Progress01 <= 0f) Complete(false, false, "Ikan lolos! Jaga ikan tetap di dalam zona hijau.");
        }

        /// <summary>Timing: one press of SPACE / the button. Returns 1 miss, 2 yellow, 3 green (0 if not Timing).</summary>
        public int PressTiming()
        {
            if (!IsActive || Kind != MinigameKind.Timing || Round >= TimingRounds) return 0;
            int r = PointerPos >= GreenZoneStart && PointerPos <= GreenZoneStart + GreenZoneWidth ? 3
                  : PointerPos >= YellowStart && PointerPos <= YellowStart + YellowWidth ? 2 : 1;
            GameEvents.RaiseSfx(r == 3 ? SfxType.Success : r == 2 ? SfxType.Splash : SfxType.LineSnap);

            // A miss costs one landed strike instead of the whole fish (user 2026-12-01: "kalau kliknya salah dibikin -1
            // aja progressnya daripada langsung gagal"). The fish only escapes after MaxMisses misses.
            if (r == 1)
            {
                Misses++;
                if (Round > 0) Results[--Round] = 0;
                if (Misses >= MaxMisses) { Complete(false, false, "Tiga kali meleset, ikan lepas. Hentak saat pelampung di zona kuning atau hijau."); return r; }
                GameEvents.RaiseToast($"Meleset! Satu hentakan hilang ({MaxMisses - Misses} kesempatan lagi).", ToastType.Warn);
                PlaceTimingZone();
                return r;
            }
            Results[Round++] = r;
            if (Round >= TimingRounds)
            {
                int greens = 0;
                foreach (var x in Results) if (x == 3) greens++;
                if (greens == 0)
                {
                    // three yellows: the hook is not set yet, the last strike does not count; keep going
                    Results[--Round] = 0;
                    GameEvents.RaiseToast("Kail belum tertancap. Butuh minimal satu hentakan hijau.", ToastType.Info);
                    PlaceTimingZone();
                }
                else Complete(true, greens == TimingRounds && Misses == 0);
            }
            else PlaceTimingZone();
            return r;
        }

        void Complete(bool success, bool gradeA, string failMessage = null)
        {
            IsActive = false;
            LastCaught = success;
            if (!success)
            {
                PendingFish = null;
                GameEvents.RaiseSfx(SfxType.LineSnap);
                GameEvents.RaiseToast(failMessage ?? "Tali terlepas!", ToastType.Warn);
                return;
            }
            var caught = PendingFish;
            PendingFish = null;
            if (gradeA)
            {
                caught.isGradeA = true;
                GameEvents.RaiseSfx(SfxType.Success);
            }
            else GameEvents.RaiseSfx(SfxType.Splash);
            GameEvents.RaiseFishCaught(caught);
        }

        /// <summary>Player eases the line (kept for older callers and tests): lowers tension and calms the needle.</summary>
        public void EaseTension(float amount = 0.28f)
        {
            if (!IsActive) return;
            Tension01 = Mathf.Clamp01(Tension01 - amount);
        }

        /// <summary>Older single-press API: Timing = one press; Tracking = finish now (caught only if the fish is in the bar).</summary>
        public FishItem FinishReelIn(out bool hitSweetSpot)
        {
            hitSweetSpot = false;
            if (!IsActive) return null;
            var fish = PendingFish;
            if (Kind == MinigameKind.Timing)
            {
                int r = PressTiming();
                hitSweetSpot = r == 3;
                return !IsActive && LastCaught ? fish : null;
            }
            bool ok = InZone;
            Complete(ok, false, "Ikan lolos!");
            return ok ? fish : null;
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
