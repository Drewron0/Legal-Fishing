// JsonUtility-friendly serializable state (no dictionaries, no auto-properties in data classes).
using System;
using System.Collections.Generic;

namespace DermagaLestari
{
    public enum FishLegalStatus
    {
        LegalSize,
        TooSmall,
        ProtectedSpecies,
        CitesRestricted
    }

    [Serializable]
    public class FishItem
    {
        public long uid;
        public string speciesId;
        public string speciesName;
        public string mapId;
        public int sizeCm;
        public int minLegalSizeCm;
        public int basePrice;
        public bool isGradeA;      // iced hold
        public bool isPerfect;     // Grade-S: a perfect fight
        public bool illegalCatch;  // taken with a net or a bomb
        public FishLegalStatus status;
    }

    /// <summary>A bubu (folding trap) placed on the seabed. Position is world XZ of the reef scene.</summary>
    [Serializable]
    public class TrapState
    {
        public string id;
        public string mapId;
        public float x, z;
        public int placedDay;
        public float placedHour;   // in-game clock hour when lowered (TrapLogic.ClockHour)
        public string baitId = ""; // bait inside the trap ("" = none)
        public bool tagged;        // buoy carries the owner's name
        public bool onCoral;       // lowered onto live coral (damage done at placement)
        public bool nearCoral;     // close to coral: may snag when hauled
    }

    [Serializable]
    public class MapState
    {
        public string id;
        public bool unlocked;
        public int population;
        public int dailyKeptFish;
        public bool overfishedToday;
        public int trashCount;
        public int violationPoints;
        public int closedUntilDay;
        public string closureReason = "";
    }

    [Serializable]
    public class DailyLedger
    {
        public int fishSales;
        public int docksideIncome;
        public int blackMarketIncome;
        public int fuelPurchases;
        public int itemExpenses;
        public int upkeepCost;
        public int fines;
        public int compensation;   // paid to other fishermen after a collision
        public int debtPaid;
        public int fishKeptCount;
        public int fishReleasedCount;
        public int protectedReleasedCount;
        public int trashCollected;
        public int trashThrown;

        public int TotalIncome => fishSales + docksideIncome + blackMarketIncome;
        public int TotalExpenses => fuelPurchases + itemExpenses + upkeepCost + fines + debtPaid;
    }

    [Serializable]
    public class FishdexEntry
    {
        public string speciesId;
        public int caughtCount;
        public int releasedCount;
        public int bestSizeCm;
    }

    [Serializable]
    public class StoryState
    {
        public List<string> seenNodeIds = new List<string>();
        public List<string> storyFlags = new List<string>();
        public bool blackMarketUnlocked;
        public int evidenceCount;
        public bool darmaArrested;
        public bool caughtByPatrolMajor;
        public bool endingShown;
        public bool freePlay;
        public string endingId = "";
        public string lastRandomEventId = "";
        public int lastRandomEventDay;
    }

    [Serializable]
    public class StockEntry { public string id; public int count; }

    [Serializable]
    public class GameState
    {
        public int version = 4;
        public int day = 1;
        public string currentLocation = "dock"; // "dock" | "coral_reef" | "open_sea"

        // Core Player Resources
        public int money = GameConfig.StartingMoney;
        public int energy = GameConfig.StartingEnergy;
        public int energyUsedToday;
        public int fuel = GameConfig.StartingFuel;
        public int reputation = GameConfig.StartingReputation;
        public int suspicion = GameConfig.StartingSuspicion;
        public int tengkulakDebt = 0;
        public int totalViolationPoints = 0;
        public float masterVolume = 0.8f;

        // Survival target
        public int arrears;               // unpaid target carried to tonight, late fee included
        public int missedTargetStreak;    // short nights in a row
        public bool darmaBailoutUsed;
        public bool bankrupt;

        // Dark-route record (shows its cost at the day 7 audit)
        public int illegalProfit;
        public bool usedIllegalMethod;
        public bool illegalAudited;       // Ecolabel revoked for good
        public int coralDamage;
        public int darmaFishSoldToday;

        // Perfect streak
        public int perfectStreak;
        public float hoursSavedToday;

        // Inventory & Gear
        public string equippedGearId = "gear_rod_bamboo";
        public List<string> ownedGearIds = new List<string> { "gear_rod_bamboo", "gear_handline" }; // a rod and a handline from day 1
        public List<string> ownedUpgradeIds = new List<string> { "upg_engine_15pk", "upg_cooler_std" };
        public List<string> ownedDecorationIds = new List<string>();
        public List<FishItem> storage = new List<FishItem>();

        // Consumables & Trip State
        public int baitUdangPacks;
        public int baitCumiPacks;
        public string activeBaitId = "";
        public int nasiBungkusPacks;
        public int bekalKertasPacks;
        public int iceBlocks;
        public List<StockEntry> stock = new List<StockEntry>(); // every consumable added after the first five (bait, meals: GameDatabase.ShopItems)
        public int bombPacks;
        public string gearBeforeBombId = ""; // equipped again when the last bomb pack is thrown
        public int wrappersOnBoat;
        public bool iceActiveThisTrip;
        public bool hasPocketGuide;
        public bool harborHelperUsedToday;

        // Dynamic Daily State
        public int reefCastsToday;
        public int openSeaCastsToday;
        public string bonusDemandSpeciesId = "";
        public float bonusDemandMultiplier = 1f;
        public float hoursWaitedToday; // "Tunggu" / "Tidur siang": time passes without spending energy
        public int dryCastStreak;      // casts in a row without a bite; the pity rule guarantees a bite after 2
        public int dolphinGuideDay;   // EVT_DOLPHIN_GUIDE accepted on this day → +40% adult-size rolls

        // Collections
        public List<MapState> maps = new List<MapState>();
        public DailyLedger dailyLedger = new DailyLedger();
        public List<FishdexEntry> fishdex = new List<FishdexEntry>();
        public StoryState story = new StoryState();
        public List<TrapState> traps = new List<TrapState>();
        public int hullDamage;                                              // 0..100 %, slows the boat, repaired at the shop
        public List<string> damagedRivalTraps = new List<string>();         // "day:index" of other fishermen's bubu we wrecked
        public bool trapTutorialSeen;
        public bool rodTutorialSeen, handlineTutorialSeen, trollTutorialSeen; // Pak Haji Sabar explains the minigame before the first cast (08 bagian 12)
        public int trapsLost; // bubu lost as ghost traps or seized; reduces how many can be set until bought again

        public static GameState CreateNew()
        {
            var state = new GameState();
            foreach (var map in GameDatabase.Maps.Values)
            {
                state.maps.Add(new MapState
                {
                    id = map.id,
                    unlocked = map.id == "coral_reef",
                    population = map.maxPopulation
                });
            }
            return state;
        }

        public MapState GetMap(string mapId) => maps.Find(m => m.id == mapId);
        public bool IsAtSea => currentLocation != "dock";
        /// <summary>In-game clock hour: 06:00 + energy spent today + hours waited - hours saved by perfect catches.</summary>
        public float ClockHour => GameConfig.DayStartHour + energyUsedToday * GameConfig.HoursPerEnergy + hoursWaitedToday - hoursSavedToday;
        public int ActiveBaitCount => GetStock(activeBaitId);

        /// <summary>How many of a consumable the player holds. The first five keep their old fields (old saves, tests); the rest live in <see cref="stock"/>.</summary>
        public int GetStock(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            switch (id)
            {
                case "cons_bait_udang": return baitUdangPacks;
                case "cons_bait_cumi": return baitCumiPacks;
                case "cons_meal_nasi": return nasiBungkusPacks;
                case "cons_meal_kotak_kertas": return bekalKertasPacks;
                case "cons_ice_block": return iceBlocks;
            }
            var e = stock.Find(x => x.id == id);
            return e != null ? e.count : 0;
        }

        public void AddStock(string id, int n)
        {
            if (string.IsNullOrEmpty(id) || n == 0) return;
            switch (id)
            {
                case "cons_bait_udang": baitUdangPacks = Math.Max(0, baitUdangPacks + n); return;
                case "cons_bait_cumi": baitCumiPacks = Math.Max(0, baitCumiPacks + n); return;
                case "cons_meal_nasi": nasiBungkusPacks = Math.Max(0, nasiBungkusPacks + n); return;
                case "cons_meal_kotak_kertas": bekalKertasPacks = Math.Max(0, bekalKertasPacks + n); return;
                case "cons_ice_block": iceBlocks = Math.Max(0, iceBlocks + n); return;
            }
            var e = stock.Find(x => x.id == id);
            if (e == null) { e = new StockEntry { id = id }; stock.Add(e); }
            e.count = Math.Max(0, e.count + n);
        }
        public bool HasGear(string id) => ownedGearIds.Contains(id);
        public bool HasUpgrade(string id) => ownedUpgradeIds.Contains(id);
        public bool HasDecoration(string id) => ownedDecorationIds.Contains(id);
        public bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && story.storyFlags.Contains(flag);
    }
}
