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

        // Player Starting & Caps
        public const int StartingMoney = 50000;
        public const int StartingEnergy = 10;
        public const int MaxEnergy = 10;
        public const int MaxEnergyWithMeal = 12;
        public const int StartingFuel = 10;
        public const int MaxFuel = 20;
        public const int BaseStorage = 10;
        public const int LargeCoolerStorage = 15;

        // Economy & Daily Upkeep
        public const int FuelPriceNormal = 1000;
        public const int FuelPriceCrisis = 1500;
        public const float EcolabelFuelDiscountRate = 0.30f; // -30% (Rp700 normal)
        public const int DailyUpkeepNormal = 15000;
        public const int DailyUpkeepCrisis = 20000; // Days 4..6
        public const int EmergencyRestEnergy = 5;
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
        public const int DarmaLoanPrincipal = 50000;
        public const int DarmaLoanRepaymentDay1 = 60000;
        public const int DarmaLoanEscalatedDay4 = 80000;

        // Black Market (Dermaga Tikus) Rates
        public const float BlackMarketFishRate = 0.55f;
        public const int BlackMarketProtectedFishPrice = 65000; // Penyu / Hiu fallback

        // Fines & Violations (Game Economic Scale + Law References)
        public const int UndersizedFine = 3000;
        public const int ProtectedOrCitesFine = 15000;
        public const int TrashLitterFine = 2000;
        // Collisions at sea (user 2026-12-01): hull damage costs money to repair, other people's gear is compensated.
        public const int RepairCostPerPercent = 300;    // full repair of a wrecked hull (100%) = Rp30.000
        public const int HullBlocksDepartAt = 80;       // above this the harbour master will not let the boat out
        public const int RivalTrapCompensation = 12000; // a torn bubu: net, frame and the day's catch
        public const int BoatBumpCompensation = 8000;   // scraping another fisherman's boat
        public const int FineNetAdminFine = 15000;      // Pasal 85 UU 45/2009, diperingan bagi nelayan kecil (Pasal 100B UU 6/2023)
        public const int BombIllegalFine = 60000;       // Pasal 84 jo. Pasal 8 UU 31/2004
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
