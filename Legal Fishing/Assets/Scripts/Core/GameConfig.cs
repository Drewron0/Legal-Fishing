// Official locked constants (Single Source of Truth).
// Synced with MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md (Bab 3).
namespace DermagaLestari
{
    public static class GameConfig
    {
        // Campaign & Time
        public const int CampaignDays = 7;
        public const int CrisisStartDay = 4;
        public const int CrisisEndDay = 6;
        public const float DayStartHour = 6f;
        public const float HoursPerEnergy = 1.1f;
        public const float NightStartHour = 18f;   // casting after this needs the nav lights (dec_nav_lights)
        public const float LatestHour = 23f;       // waiting cannot pass this hour; sleep to start a new day
        public const int WindStartDay = 3;         // afternoon wind on days 3..5 closes the safe window early
        public const int WindEndDay = 5;
        public const float WindLastCastHour = 15f;
        public static float LastCastHour(int day) => day >= WindStartDay && day <= WindEndDay ? WindLastCastHour : NightStartHour;

        // Player Starting & Caps
        public const int StartingMoney = 50000;
        public const int StartingEnergy = 10;
        public const int MaxEnergy = 10;
        public const int MaxEnergyWithMeal = 12;
        public const int StartingFuel = 10;
        public const int MaxFuel = 20;
        public const int BaseStorage = 10;
        public const int LargeCoolerStorage = 15;

        // Economy & Daily Survival Target (Docs/design/illegal-incentives-and-survival.md)
        public const int FuelPriceNormal = 1000;
        public const int FuelPriceCrisis = 1500;
        public const float EcolabelFuelDiscountRate = 0.30f; // -30% (Rp700 normal)
        // Food, family and boat instalment, paid when sleeping; index 0 = day 1. Tuned by SurvivalBalanceTests.
        public static readonly int[] DailyTargets = { 50000, 60000, 100000, 115000, 120000, 120000, 100000 };
        public const int FreePlayUpkeep = 15000;
        public const float LateFeeRate = 0.20f;      // added to what could not be paid
        public const int EmergencyRestEnergy = 5;    // the morning after a short night
        public const int BailoutMinDebt = 150000;    // Darma's rescue loan: twice the shortfall, never less than this
        public const int BailoutDebtMultiplier = 2;
        public const int HarborHelperThreshold = 10000;
        public const int HarborHelperReward = 12000;

        // Reputation, Ecolabel & Suspicion
        public const int StartingReputation = 30;
        public const int MinReputation = 0;
        public const int MaxReputation = 100;
        public const int EcolabelReputationThreshold = 70;
        public const float EcolabelPriceBonusRate = 0.25f; // +25% TPI
        public const int StartingSuspicion = 0;
        public const int MinSuspicion = 0;
        public const int MaxSuspicion = 100;
        public const int SuspicionAlertThreshold = 60;

        // Tengkulak (Juragan Darma) Debt
        public const int DarmaLoanPrincipal = 100000;
        public const int DarmaLoanRepaymentDay1 = 130000;
        public const int DarmaLoanEscalatedDay4 = 200000;
        public const int DebtInstalment = 50000;

        // Black Market (Dermaga Tikus): Darma's night order buys only fish TPI refuses, at a flat price per fish.
        // Protected animals use SpeciesDef.blackMarketPrice.
        public const int DarmaPriceSmallCommon = 18000;
        public const int DarmaPriceSmallMedium = 22000;
        public const int DarmaPriceSmallHigh = 25000;
        public const int DarmaOpenDay = 2;                 // from this day the offer is in the sell menu
        public const int DarmaDailyFishLimit = 8;
        public const int DarmaSaleSuspicion = 5;
        public const int DarmaSuspicionPerFish = 2;
        public const int DarmaSuspicionPerProtected = 10;
        public const int DarmaSaleReputationLoss = 5;
        public const int DarmaLaysLowDay = 5;              // from this day Darma refuses while suspicion is at the alert level

        // Legal skill ceiling
        public const float IcePriceBonus = 0.15f;
        public const float PerfectPriceBonus = 0.60f;
        public const float PerfectCastHours = 0.5f;        // a perfect catch takes this long instead of HoursPerEnergy
        public const int PerfectsPerEnergy = 2;
        public const int PerfectStreakFocus = 3;           // from this streak: bigger, more valuable fish
        public const float GoldZoneRatio = 0.45f;          // rod: width of the gold middle of the catch bar
        public const float GoldTimeRatio = 0.40f;          // rod: share of the fight the fish must spend in it
        public const float ChaseSlipTolerance = 0.4f;      // troll: seconds off the fish still counted as perfect

        // Dock inspection, suspicion and the day 7 audit
        public const float InspectionBaseChance = 0.10f;   // plus suspicion / 200
        public const int MaxInspectionViolationPoints = 3;
        public const int SuspicionNightDecay = 8;
        public const int AuditDay = 7;
        public const float AuditFineRate = 0.50f;
        public const float AuditFineRateWhistleblower = 0.25f;
        public const int AuditMinFine = 75000;
        public const int ReefDamageShowsDay = 5;           // bleached coral: lower reef population, fewer adults

        // Fines & Violations (Game Economic Scale + Law References)
        public const int UndersizedFine = 10000;
        public const int ProtectedOrCitesFine = 75000;
        public const int TrashLitterFine = 2000;
        // Collisions at sea (user 2026-12-01): hull damage costs money to repair, other people's gear is compensated.
        public const int RepairCostPerPercent = 300;    // full repair of a wrecked hull (100%) = Rp30.000
        public const int HullBlocksDepartAt = 80;       // above this the harbour master will not let the boat out
        public const int RivalTrapCompensation = 12000; // a torn bubu: net, frame and the day's catch
        public const int BoatBumpCompensation = 8000;   // scraping another fisherman's boat
        public const int FineNetAdminFine = 50000;      // Pasal 85 UU 45/2009, diperingan bagi nelayan kecil (Pasal 100B UU 6/2023)
        public const int BombIllegalFine = 250000;      // Pasal 84 jo. Pasal 8 UU 31/2004
        public const int SafetyMissingFine = 5000;      // Missing Lifejacket on inspection >= Day 3
        public const int ViolationClosureThreshold = 3; // Closes zone for 1 full day

        // Ecology & Trash
        public const int TrashPenaltyThreshold = 3;
        public const int TrashRecoveryPenalty = 2;
        public const float BasePatrolRadarRadius = 18f;
        public const float BombRadarMultiplier = 3.0f;
        public const float StealthPaintRadarMultiplier = 0.80f;

        // Ending Thresholds (Day 7)
        public const int EndingAEcoThreshold = 70;
        public const int EndingAReputationThreshold = 70;
        public const int EndingBEcoThreshold = 45;
        public const int EndingCEcoCollapseThreshold = 40;
    }
}
