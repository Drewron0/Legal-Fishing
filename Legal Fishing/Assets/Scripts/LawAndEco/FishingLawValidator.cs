// Evaluates fishing legality against Indonesian fisheries law & game rules.
// Synced with DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md.
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public class LegalityCheckResult
    {
        public bool isLegal = true;
        public string violationCode = "";
        public string lawReference = "";
        public string message = "";
        public int fineAmount;
        public int violationPoints;
        public int suspicionGain;
    }

    public class DockInspectionReport
    {
        public int confiscatedCount;
        public int totalFine;
        public int violationPointsAdded;
        public int suspicionAdded;
        public List<string> notes = new List<string>();
    }

    public static class FishingLawValidator
    {
        /// <summary>Evaluates legality when the player chooses KEEP on the 3D sorting table.</summary>
        public static LegalityCheckResult EvaluateCatchKeep(SpeciesDef species, int sizeCm, MapState zoneState, MapDef zoneDef)
        {
            if (species == null) return new LegalityCheckResult();

            if (species.isProtected)
            {
                return new LegalityCheckResult
                {
                    isLegal = false,
                    violationCode = "PROTECTED_SPECIES",
                    lawReference = "PP No. 7/1999 & Permen LHK P.106/2018 (CITES Appendix I)",
                    message = $"{species.localName} dilindungi penuh! Menyimpannya melanggar hukum.",
                    fineAmount = GameConfig.ProtectedOrCitesFine,
                    violationPoints = 2,
                    suspicionGain = 35
                };
            }

            if (species.isCitesRestricted)
            {
                return new LegalityCheckResult
                {
                    isLegal = false,
                    violationCode = "CITES_RESTRICTED_SPECIES",
                    lawReference = "CITES Appendix II & Permen KP No. 5/2018 jo. No. 61/2018",
                    message = $"{species.localName} dibatasi ketat (CITES II) & dilarang ekspor tanpa izin SAJI!",
                    fineAmount = GameConfig.ProtectedOrCitesFine,
                    violationPoints = 2,
                    suspicionGain = 35
                };
            }

            if (species.minLegalSizeCm > 0 && sizeCm < species.minLegalSizeCm)
            {
                return new LegalityCheckResult
                {
                    isLegal = false,
                    violationCode = "UNDERSIZED_FISH",
                    lawReference = species.sizeIsLegalMinimum
                        ? "Permen KP 7/2024 jo. 5/2026 tentang lobster, kepiting, dan rajungan (Pasal 8, 9, 12)"
                        : "Ukuran layak tangkap Lm (ukuran pertama kali matang gonad), prinsip pengelolaan KKP",
                    message = $"{species.localName} ({sizeCm} cm) di bawah {species.SizeRuleName} ({species.minLegalSizeCm} cm).",
                    fineAmount = GameConfig.UndersizedFine,
                    violationPoints = 1,
                    suspicionGain = 10
                };
            }

            if (zoneState != null && zoneDef != null && zoneState.dailyKeptFish >= zoneDef.sustainableLimit)
            {
                return new LegalityCheckResult
                {
                    isLegal = false,
                    violationCode = "OVERFISHING_QUOTA",
                    lawReference = "PP No. 11 Tahun 2023 tentang Penangkapan Ikan Terukur (PIT)",
                    message = $"Melebihi kuota PIT harian {zoneDef.name} ({zoneDef.sustainableLimit} ekor/hari)!",
                    fineAmount = 0,
                    violationPoints = 1,
                    suspicionGain = 10
                };
            }

            return new LegalityCheckResult { isLegal = true };
        }

        /// <summary>Evaluates using illegal fishing gear (Pasal 84 UU 31/2004 vs Pasal 85 UU 45/2009, Pasal 100B UU 6/2023 for small fishers).</summary>
        public static LegalityCheckResult EvaluateGearUse(GearDef gear, bool detectedByPatrol)
        {
            if (gear == null || gear.legalClass != GearLegalClass.IllegalDestructive)
                return new LegalityCheckResult { isLegal = true };

            if (gear.category == GearCategory.Destructive)
            {
                return new LegalityCheckResult
                {
                    isLegal = false,
                    violationCode = "EXPLOSIVE_POISON_PASAL_84",
                    lawReference = "Pasal 84 jo. Pasal 8 UU No. 31/2004 (Bahan Peledak/Racun)",
                    message = detectedByPatrol
                        ? "Tertangkap PSDKP! Penggunaan Bom Ikan melanggar Pasal 84 UU Perikanan."
                        : "Bom Ikan merusak karang berat! Ledakan berisiko tinggi mengundang patroli.",
                    fineAmount = detectedByPatrol ? GameConfig.BombIllegalFine : 0,
                    violationPoints = detectedByPatrol ? 3 : 2,
                    suspicionGain = detectedByPatrol ? 50 : 25
                };
            }

            return new LegalityCheckResult
            {
                isLegal = false,
                violationCode = "ILLEGAL_GEAR_PASAL_85",
                lawReference = "Pasal 85 jo. Pasal 9 UU No. 45/2009, Permen KP 36/2023 & Pasal 100B UU 6/2023",
                message = detectedByPatrol
                    ? "Terdeteksi patroli! Jaring Mata Rapat melanggar Pasal 85; nelayan kecil didenda (Pasal 100B)."
                    : "Jaring Mata Rapat merusak anakan ikan & karang. Awas radar PSDKP!",
                fineAmount = detectedByPatrol ? GameConfig.FineNetAdminFine : 0,
                violationPoints = detectedByPatrol ? 2 : 1,
                suspicionGain = detectedByPatrol ? 25 : 10
            };
        }

        /// <summary>Records one use of illegal gear: suspicion, coral damage, violation points and, when the patrol sees
        /// it, the fine and the zone closure. Unseen use stays in the books only (it feels safe until the audit).</summary>
        public static LegalityCheckResult ApplyGearUse(GameState state, GearDef gear, string mapId, bool detectedByPatrol)
        {
            var law = EvaluateGearUse(gear, detectedByPatrol);
            if (state == null || law.isLegal) return law;

            state.usedIllegalMethod = true;
            state.coralDamage += gear.coralEcoDamagePerUse;
            EcoPopulationManager.ApplyCoralDamage(state, mapId, Mathf.CeilToInt(gear.coralEcoDamagePerUse / 3f));
            state.suspicion = Mathf.Clamp(state.suspicion + law.suspicionGain, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
            if (!detectedByPatrol)
            {
                state.totalViolationPoints += law.violationPoints;
                return law;
            }
            state.money = Mathf.Max(0, state.money - law.fineAmount);
            state.dailyLedger.fines += law.fineAmount;
            EcoPopulationManager.AddMapViolation(state, mapId, law.violationPoints, law.lawReference);
            if (gear.category == GearCategory.Destructive) state.story.caughtByPatrolMajor = true;
            return law;
        }

        /// <summary>Chance that the harbour officers check the boat when it comes in.</summary>
        public static float GetInspectionChance(GameState state)
        {
            if (state == null) return GameConfig.InspectionBaseChance;
            if (state.story.lastRandomEventId == "EVT_TPI_SURPRISE_INSPECTION" && state.story.lastRandomEventDay == state.day)
                return 1f; // Larasati said she checks every hold today
            return Mathf.Clamp01(GameConfig.InspectionBaseChance + state.suspicion / 200f);
        }

        /// <summary>Charges what an inspection found.</summary>
        public static void ApplyDockInspection(GameState state, string fromMapId, DockInspectionReport report)
        {
            if (report.totalFine <= 0 && report.violationPointsAdded <= 0) return;
            state.money = Mathf.Max(0, state.money - report.totalFine);
            state.dailyLedger.fines += report.totalFine;
            state.suspicion = Mathf.Clamp(state.suspicion + report.suspicionAdded, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
            state.reputation = Mathf.Clamp(state.reputation - report.violationPointsAdded * 5, GameConfig.MinReputation, GameConfig.MaxReputation);
            EcoPopulationManager.AddMapViolation(state, fromMapId, report.violationPointsAdded, "Inspeksi TPI / Dermaga");
        }

        /// <summary>Evaluates littering plastic wrappers into the ocean (Perpres 83/2018).</summary>
        public static LegalityCheckResult EvaluateTrashThrow(bool detectedByPatrol)
        {
            return new LegalityCheckResult
            {
                isLegal = false,
                violationCode = "MARINE_DEBRIS_PERPRES_83",
                lawReference = "Perpres No. 83 Tahun 2018 tentang Penanganan Sampah Laut",
                message = "Membuang sampah plastik ke laut mencemari habitat & menghambat pemulihan ikan!",
                fineAmount = detectedByPatrol ? GameConfig.TrashLitterFine : 0,
                violationPoints = 1,
                suspicionGain = detectedByPatrol ? 10 : 5
            };
        }

        /// <summary>Physical TPI/Dock inspection on return to dock (non-omniscient: inspects hold & mounted gear/safety).</summary>
        public static DockInspectionReport EvaluateDockInspection(GameState state, string fromMapId)
        {
            var report = new DockInspectionReport();
            if (state == null) return report;

            bool hadSmall = false;
            // 1. Inspect Fish Hold for undersized or protected species
            for (int i = state.storage.Count - 1; i >= 0; i--)
            {
                FishItem fish = state.storage[i];
                if (fish.status == FishLegalStatus.LegalSize) continue;

                report.confiscatedCount++;
                if (fish.status == FishLegalStatus.ProtectedSpecies || fish.status == FishLegalStatus.CitesRestricted)
                {
                    report.totalFine += GameConfig.ProtectedOrCitesFine;
                    report.violationPointsAdded += 2;
                    report.suspicionAdded += 35;
                    report.notes.Add($"Sita {fish.speciesName} (Satwa Dilindungi/CITES II): denda Rp{GameConfig.ProtectedOrCitesFine:N0}");
                }
                else
                {
                    report.totalFine += GameConfig.UndersizedFine;
                    if (!hadSmall) report.violationPointsAdded += 1; // one point for the batch, a fine for every fish
                    hadSmall = true;
                    report.suspicionAdded += 10;
                    var sp = GameDatabase.GetSpecies(fish.speciesId);
                    string rule = sp != null ? sp.SizeRuleShort : "Lm";
                    report.notes.Add($"Sita {fish.speciesName} {fish.sizeCm}cm (< {rule} {fish.minLegalSizeCm}cm): denda Rp{GameConfig.UndersizedFine:N0}");
                }
                state.storage.RemoveAt(i);
            }

            // 2. Safety check starting Day 3 (Lifejacket & P3K)
            if (state.day >= 3 && !state.HasDecoration("dec_lifejacket_kit"))
            {
                report.totalFine += GameConfig.SafetyMissingFine;
                report.notes.Add($"Tidak membawa Pelampung Keselamatan (Syahbandar): denda Rp{GameConfig.SafetyMissingFine:N0}");
            }

            // 3. Check if returning with illegal net visibly equipped (unless VMS/stealth? No, physical dock check sees mounted trawl)
            GearDef equipped = GameDatabase.GetGear(state.equippedGearId);
            if (equipped != null && equipped.category == GearCategory.NetIllegal)
            {
                report.totalFine += GameConfig.FineNetAdminFine;
                report.violationPointsAdded += 2;
                report.suspicionAdded += 25;
                report.notes.Add($"Terpasang {equipped.name} saat sandar (Pasal 85 UU 45/2009): denda Rp{GameConfig.FineNetAdminFine:N0}");
            }

            report.violationPointsAdded = Mathf.Min(report.violationPointsAdded, GameConfig.MaxInspectionViolationPoints);
            return report;
        }

        /// <summary>Non-omniscient sea patrol detection based on physical distance & noise/camouflage modifiers.</summary>
        public static bool IsDetectedAtSea(Vector3 playerPos, Vector3 patrolPos, bool isBombUsed, GameState state)
        {
            float radius = GameConfig.BasePatrolRadarRadius;
            if (isBombUsed) radius *= GameConfig.BombRadarMultiplier;
            if (state != null && state.HasDecoration("dec_paint_stealth"))
                radius *= GameConfig.StealthPaintRadarMultiplier;

            return Vector3.Distance(playerPos, patrolPos) <= radius;
        }
    }
}
