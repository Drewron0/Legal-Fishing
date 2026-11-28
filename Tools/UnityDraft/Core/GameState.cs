// Plain serializable save data (JsonUtility friendly: no dictionaries, no properties).
using System;
using System.Collections.Generic;

namespace DermagaLestari
{
    [Serializable]
    public class FishItem
    {
        public long uid;
        public string speciesId;
        public int sizeCm;
        public FishStatus status;
        public string mapId;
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
        public int juvenilesKeptToday;   // undersized fish kept -> lowers tomorrow's recovery
        public bool conservationZone;    // unlocked by the village meeting (story)
    }

    [Serializable]
    public class DailyLedger
    {
        public int fishSales, docksideIncome, blackMarketIncome;
        public int fuelPurchases, itemExpenses, sleepCost, livingCost, fines, debtPaid;
        public int fishKept, fishReleased, trashCollected, trashThrown, protectedReleased;
        public int TotalIncome => fishSales + docksideIncome + blackMarketIncome;
        public int TotalExpenses => fuelPurchases + itemExpenses + sleepCost + livingCost + fines + debtPaid;
    }

    [Serializable]
    public class FishdexEntry
    {
        public string speciesId;
        public int caught;
        public int released;
        public int bestSize;
    }

    [Serializable]
    public class StoryState
    {
        public List<string> seenBeats = new List<string>();
        public int evidence;               // bukti kapal pukat
        public int lastEvidenceDay;
        public bool trawlerBanned;         // outcome of the village meeting
        public bool meetingHeld;
        public bool endingShown;
        public bool freePlay;
        public int suspicion;              // black-market risk (0..)
        public int blackMarketSales;
        public string endingId = "";
    }

    [Serializable]
    public class GameState
    {
        public int version = 3;
        public int money = Cfg.StartingMoney;
        public int energy = Cfg.StartingEnergy;
        public int energyUsedToday;
        public int fuel = Cfg.StartingFuel;
        public int day = 1;
        public string location = "dock";
        public List<FishItem> storage = new List<FishItem>();
        public int wrappersOnBoat;
        public int baitPacks, mealPacks;
        public bool baitActive;
        public bool harborHelperUsedToday;
        public int debt = Cfg.StartingDebt;
        public int reputation = Cfg.StartingReputation;
        public int totalViolations;

        // permanent equipment
        public bool proRod, largeCooler, efficientEngine, pocketGuide;

        public List<MapState> maps = new List<MapState>();
        public DailyLedger ledger = new DailyLedger();
        public List<FishdexEntry> fishdex = new List<FishdexEntry>();
        public StoryState story = new StoryState();
        public List<float> marketMultipliers = new List<float>(); // per species index, rolled daily
        public string exportDemandSpecies = "";

        public static GameState CreateNew()
        {
            var s = new GameState();
            foreach (var m in DB.Maps.Values)
                s.maps.Add(new MapState { id = m.id, unlocked = m.id == "coral_reef", population = m.maxPopulation });
            return s;
        }

        public MapState Map(string id) => maps.Find(m => m.id == id);
        public bool AtSea => location != "dock";
    }
}
