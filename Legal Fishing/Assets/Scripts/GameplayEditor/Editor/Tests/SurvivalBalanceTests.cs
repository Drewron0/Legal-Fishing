// EditMode tests for the survival pressure and illegal incentives (Docs/design/illegal-incentives-and-survival.md).
#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace DermagaLestari.Tests
{
    public class SurvivalBalanceTests
    {
        // the rules write the save file; keep the editor's own save as it was
        static string SaveFile => Path.Combine(Application.persistentDataPath, "dermaga_lestari_save_v4.json");
        byte[] savedGame;

        [OneTimeSetUp]
        public void KeepSave() { if (File.Exists(SaveFile)) savedGame = File.ReadAllBytes(SaveFile); }

        [OneTimeTearDown]
        public void RestoreSave() { if (savedGame != null) File.WriteAllBytes(SaveFile, savedGame); }

        static FishItem Fish(string speciesId, FishLegalStatus status, bool perfect = false)
        {
            var sp = GameDatabase.GetSpecies(speciesId);
            return new FishItem { speciesId = sp.id, speciesName = sp.localName, mapId = "coral_reef", basePrice = sp.priceTPI,
                minLegalSizeCm = sp.minLegalSizeCm, sizeCm = sp.sizeMaxCm, status = status, isPerfect = perfect };
        }

        // ------------------------------------------------------------------ daily survival target
        [Test]
        public void Daily_Target_Is_Paid_At_Night_And_A_Shortfall_Becomes_Arrears()
        {
            var s = GameState.CreateNew();
            s.day = 3;
            int target = EconomyManager.GetDailyTarget(3);
            s.money = target + 5000;
            Assert.AreEqual(SleepOutcome.Paid, EconomyManager.GetSleepOutcome(s));
            Assert.IsNotNull(EconomyManager.SleepAndAdvanceDay(s, false));
            Assert.AreEqual(5000, s.money);
            Assert.AreEqual(GameConfig.MaxEnergy, s.energy);
            Assert.AreEqual(0, s.arrears);

            int next = EconomyManager.GetDailyTarget(4);
            Assert.AreEqual(SleepOutcome.Short, EconomyManager.GetSleepOutcome(s));
            Assert.IsNull(EconomyManager.SleepAndAdvanceDay(s, false), "a short night must be chosen on purpose");
            Assert.IsNotNull(EconomyManager.SleepAndAdvanceDay(s, true));
            Assert.AreEqual(0, s.money, "what he has goes to the bill");
            Assert.AreEqual(GameConfig.EmergencyRestEnergy, s.energy);
            int arrears = Mathf.RoundToInt((next - 5000) * (1f + GameConfig.LateFeeRate));
            Assert.AreEqual(arrears, s.arrears);
            Assert.AreEqual(EconomyManager.GetDailyTarget(5) + arrears, EconomyManager.GetCurrentDailyUpkeep(s));
        }

        [Test]
        public void Second_Short_Night_In_A_Row_Needs_Darma_Or_Ends_In_Bankruptcy()
        {
            var s = GameState.CreateNew();
            s.day = 3; s.money = 0;
            EconomyManager.SleepAndAdvanceDay(s, true);
            Assert.AreEqual(SleepOutcome.Broke, EconomyManager.GetSleepOutcome(s));
            Assert.IsNull(EconomyManager.SleepAndAdvanceDay(s, true), "no second free pass");

            int due = EconomyManager.GetCurrentDailyUpkeep(s);
            Assert.IsTrue(EconomyManager.TakeDarmaBailout(s));
            Assert.AreEqual(due, s.money);
            Assert.GreaterOrEqual(s.tengkulakDebt, GameConfig.BailoutMinDebt);
            Assert.IsTrue(s.story.blackMarketUnlocked, "the bailout ties the player to the dark route");
            Assert.AreEqual(SleepOutcome.Paid, EconomyManager.GetSleepOutcome(s));
            Assert.IsNotNull(EconomyManager.SleepAndAdvanceDay(s, false));

            s.money = 0;
            EconomyManager.SleepAndAdvanceDay(s, true);
            Assert.AreEqual(SleepOutcome.Broke, EconomyManager.GetSleepOutcome(s));
            Assert.IsFalse(EconomyManager.TakeDarmaBailout(s), "Darma lends only once");
            var end = EndingEvaluator.Bankrupt(s);
            Assert.AreEqual(EndingEvaluator.BankruptId, end.id);
            Assert.IsFalse(end.isGood);
            Assert.IsTrue(s.bankrupt && s.story.endingShown);
        }

        [Test]
        public void Final_Night_And_Free_Play_Never_Bankrupt()
        {
            var s = GameState.CreateNew();
            s.day = GameConfig.CampaignDays; s.money = 0; s.missedTargetStreak = 1;
            Assert.AreEqual(SleepOutcome.Short, EconomyManager.GetSleepOutcome(s));
            s.story.freePlay = true; s.day = 12;
            Assert.AreEqual(SleepOutcome.Short, EconomyManager.GetSleepOutcome(s));
            Assert.AreEqual(GameConfig.FreePlayUpkeep, EconomyManager.GetCurrentDailyUpkeep(s));
        }

        // ------------------------------------------------------------------ the illegal incentive
        [Test]
        public void Darma_Pays_Big_For_Problem_Fish_And_Leaves_Legal_Fish_For_Tpi()
        {
            var s = GameState.CreateNew();
            s.story.blackMarketUnlocked = true;
            var small = Fish("fish_kembung", FishLegalStatus.TooSmall);
            var turtle = Fish("fauna_penyu_sisik", FishLegalStatus.ProtectedSpecies);
            var legal = Fish("fish_kembung", FishLegalStatus.LegalSize);
            s.storage.Add(small); s.storage.Add(turtle); s.storage.Add(legal);

            Assert.GreaterOrEqual(EconomyManager.GetBlackMarketPrice(small), 18000);
            Assert.Greater(EconomyManager.GetBlackMarketPrice(small), EconomyManager.GetLegalTpiPrice(s, legal), "a juvenile for Darma beats an adult at TPI");
            Assert.GreaterOrEqual(EconomyManager.GetBlackMarketPrice(turtle), 150000);
            Assert.AreEqual(0, EconomyManager.GetBlackMarketPrice(legal));

            int expected = EconomyManager.GetBlackMarketPrice(small) + EconomyManager.GetBlackMarketPrice(turtle);
            int money = s.money;
            Assert.AreEqual(expected, EconomyManager.SellAllAtBlackMarket(s));
            Assert.AreEqual(money + expected, s.money);
            Assert.AreEqual(1, s.storage.Count);
            Assert.AreSame(legal, s.storage[0]);
            Assert.AreEqual(expected, s.illegalProfit);
            Assert.Greater(s.suspicion, 0);
            Assert.AreEqual(1, s.totalViolationPoints, "the protected animal is on record");
        }

        [Test]
        public void Darma_Has_A_Daily_Limit_And_Lays_Low_Late_In_The_Week()
        {
            var s = GameState.CreateNew();
            s.story.blackMarketUnlocked = true;
            for (int i = 0; i < GameConfig.DarmaDailyFishLimit + 3; i++) s.storage.Add(Fish("fish_kembung", FishLegalStatus.TooSmall));
            int quote = EconomyManager.GetBlackMarketQuote(s, out int quoted);
            Assert.AreEqual(GameConfig.DarmaDailyFishLimit, quoted);
            Assert.AreEqual(quote, EconomyManager.SellAllAtBlackMarket(s), "the window shows what is paid");
            Assert.AreEqual(3, s.storage.Count);
            Assert.AreEqual(0, EconomyManager.SellAllAtBlackMarket(s), "the order for today is full");

            s.day = 5; s.darmaFishSoldToday = 0; s.suspicion = GameConfig.SuspicionAlertThreshold;
            Assert.IsTrue(EconomyManager.IsDarmaLayingLow(s));
            Assert.AreEqual(0, EconomyManager.SellAllAtBlackMarket(s));
            s.day = 3;
            Assert.IsFalse(EconomyManager.IsDarmaLayingLow(s), "early in the week it still feels safe");
        }

        [Test]
        public void Dock_Inspection_Is_A_Chance_That_Grows_With_Suspicion()
        {
            var s = GameState.CreateNew();
            Assert.AreEqual(0.10f, FishingLawValidator.GetInspectionChance(s), 0.001f);
            s.suspicion = 60;
            Assert.AreEqual(0.40f, FishingLawValidator.GetInspectionChance(s), 0.001f);
        }

        [Test]
        public void The_Announced_Surprise_Inspection_Really_Happens_That_Day()
        {
            var s = GameState.CreateNew();
            s.day = 4;
            s.story.lastRandomEventId = "EVT_TPI_SURPRISE_INSPECTION";
            s.story.lastRandomEventDay = 4;
            Assert.AreEqual(1f, FishingLawValidator.GetInspectionChance(s), 0.001f);
            s.day = 5;
            Assert.AreEqual(0.10f, FishingLawValidator.GetInspectionChance(s), 0.001f);
        }

        [Test]
        public void One_Inspection_Fines_Every_Fish_But_Caps_The_Violation_Points()
        {
            var s = GameState.CreateNew();
            for (int i = 0; i < 6; i++) s.storage.Add(Fish("fish_kembung", FishLegalStatus.TooSmall));
            var r = FishingLawValidator.EvaluateDockInspection(s, "coral_reef");
            Assert.AreEqual(6 * GameConfig.UndersizedFine, r.totalFine);
            Assert.AreEqual(1, r.violationPointsAdded);
        }

        [Test]
        public void Undetected_Illegal_Gear_Is_Recorded_Without_Closing_The_Sea()
        {
            var s = GameState.CreateNew();
            var bomb = GameDatabase.GetGear("gear_bomb_potas_illegal");
            FishingLawValidator.ApplyGearUse(s, bomb, "coral_reef", false);
            FishingLawValidator.ApplyGearUse(s, bomb, "coral_reef", false);
            Assert.AreEqual(4, s.totalViolationPoints);
            Assert.IsFalse(EcoPopulationManager.IsMapClosed(s, "coral_reef"));
            Assert.AreEqual(0, s.GetMap("coral_reef").violationPoints);
            Assert.IsTrue(s.usedIllegalMethod);
            Assert.AreEqual(24, s.coralDamage);
            Assert.IsFalse(s.story.caughtByPatrolMajor);

            FishingLawValidator.ApplyGearUse(s, bomb, "coral_reef", true);
            Assert.IsTrue(s.story.caughtByPatrolMajor);
        }

        [Test]
        public void Coral_Damage_Shows_Only_From_Day_Five()
        {
            var s = GameState.CreateNew();
            s.coralDamage = 24;
            var reef = s.GetMap("coral_reef");
            s.day = 2; EcoPopulationManager.ProcessNightlyRecovery(s);
            Assert.AreEqual(20, reef.population);
            s.day = GameConfig.ReefDamageShowsDay; EcoPopulationManager.ProcessNightlyRecovery(s);
            Assert.AreEqual(12, reef.population);
        }

        // ------------------------------------------------------------------ the legal skill ceiling
        [Test]
        public void Perfect_Fish_Is_Worth_Far_More_And_Stacks_With_Ice()
        {
            var s = GameState.CreateNew();
            var f = Fish("fish_kerapu_macan", FishLegalStatus.LegalSize);
            Assert.AreEqual(20000, EconomyManager.GetLegalTpiPrice(s, f));
            f.isPerfect = true;
            Assert.AreEqual(32000, EconomyManager.GetLegalTpiPrice(s, f));
            f.isGradeA = true;
            Assert.AreEqual(35000, EconomyManager.GetLegalTpiPrice(s, f));
        }

        static void Finish(FishingSession f, bool success, bool perfect) =>
            typeof(FishingSession).GetMethod("Complete", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(f, new object[] { success, perfect, null });

        static void Cast(GameState s, FishingSession f, GearDef gear, MapDef map, System.Random rng)
        {
            s.energy -= gear.energyCost;
            s.energyUsedToday += gear.energyCost;
            f.PreparePreRolledCatch(s, map, gear, "", rng);
        }

        [Test]
        public void Two_Perfects_In_A_Row_Give_Energy_And_Time_Back()
        {
            var s = GameState.CreateNew();
            s.day = 2;
            var rod = GameDatabase.GetGear("gear_rod_bamboo");
            var map = GameDatabase.GetMap("coral_reef");
            var f = new FishingSession();
            var rng = new System.Random(3);

            Cast(s, f, rod, map, rng); Finish(f, true, true);
            Assert.AreEqual(9, s.energy);
            Assert.AreEqual(GameConfig.DayStartHour + GameConfig.PerfectCastHours, s.ClockHour, 0.001f);
            Cast(s, f, rod, map, rng); Finish(f, true, true);
            Assert.AreEqual(9, s.energy, "second perfect gives one energy back");
            Assert.AreEqual(2, s.perfectStreak);
            Cast(s, f, rod, map, rng); Finish(f, true, false);
            Assert.AreEqual(0, s.perfectStreak);
        }

        [Test]
        public void Rod_Perfect_Needs_The_Fish_Near_The_Middle_Of_The_Bar()
        {
            var f = new FishingSession();
            f.PreparePreRolledCatch(GameState.CreateNew(), GameDatabase.GetMap("coral_reef"), GameDatabase.GetGear("gear_rod_bamboo"), "", new System.Random(1));
            Assert.AreEqual(f.BarSize * GameConfig.GoldZoneRatio, f.GoldWidth, 0.001f);
            Assert.AreEqual(f.BarPos + (f.BarSize - f.GoldWidth) * 0.5f, f.GoldStart, 0.001f);
        }

        [Test]
        public void Windy_Days_Close_The_Safe_Window_Earlier()
        {
            Assert.AreEqual(GameConfig.NightStartHour, GameConfig.LastCastHour(2));
            Assert.AreEqual(GameConfig.WindLastCastHour, GameConfig.LastCastHour(4));
            Assert.AreEqual(GameConfig.NightStartHour, GameConfig.LastCastHour(6));
        }

        // ------------------------------------------------------------------ delayed consequences
        [Test]
        public void Day_Seven_Audit_Fines_Dirty_Money_And_Locks_Out_Ending_A()
        {
            var s = GameState.CreateNew();
            s.day = 6; s.reputation = 90; s.money = 500000;
            s.usedIllegalMethod = true; s.illegalProfit = 400000;
            int bill = EconomyManager.GetCurrentDailyUpkeep(s);
            EconomyManager.SleepAndAdvanceDay(s, false);
            Assert.AreEqual(500000 - bill - 200000, s.money);
            Assert.IsTrue(s.illegalAudited);
            Assert.IsFalse(EconomyManager.HasEcolabelBonus(s));
            Assert.AreEqual("ENDING_B", EndingEvaluator.Evaluate(s, new StoryDatabase()).id);
        }

        [Test]
        public void Whistleblower_Pays_Half_And_Unpaid_Fine_Becomes_Debt()
        {
            var s = GameState.CreateNew();
            s.day = 6; s.money = EconomyManager.GetDailyTarget(6);
            s.usedIllegalMethod = true; s.illegalProfit = 800000;
            s.story.storyFlags.Add("whistleblower_redemption");
            EconomyManager.SleepAndAdvanceDay(s, false);
            Assert.AreEqual(0, s.money);
            Assert.AreEqual(Mathf.RoundToInt(800000 * GameConfig.AuditFineRateWhistleblower), s.tengkulakDebt);
        }

        [Test]
        public void An_Honest_Week_Is_Not_Audited_But_Arrears_Block_Ending_A()
        {
            var s = GameState.CreateNew();
            s.day = 6; s.reputation = 90; s.money = 500000;
            EconomyManager.SleepAndAdvanceDay(s, false);
            Assert.IsFalse(s.illegalAudited);
            s.arrears = 1000;
            Assert.AreEqual("ENDING_B", EndingEvaluator.Evaluate(s, new StoryDatabase()).id);
        }

        // ------------------------------------------------------------------ balance: many whole weeks played by bots
        class Week { public string ending; public bool everShort; }

        enum Style { Legal, NetWhenShort, BombEveryDay }

        static Week Play(int seed, float win, float perfect, Style style)
        {
            var rng = new System.Random(seed);
            var s = GameState.CreateNew();
            var session = new FishingSession();
            var rod = GameDatabase.GetGear("gear_rod_bamboo");
            var net = GameDatabase.GetGear("gear_net_fine_illegal");
            var bomb = GameDatabase.GetGear("gear_bomb_potas_illegal");
            var week = new Week();
            s.reputation += 10; // turned Darma down on day 1
            if (style != Style.Legal) s.story.blackMarketUnlocked = true;

            var caught = new System.Collections.Generic.List<FishItem>();
            System.Action<FishItem> take = caught.Add;
            GameEvents.FishCaught += take;
            try
            {
                while (true)
                {
                    if (s.day == 3) s.money = Mathf.Max(0, s.money - 15000); // life jacket
                    // the bomber blasts first (it costs no time); the net user keeps two energy back for a bad day
                    if (style == Style.BombEveryDay)
                    {
                        s.money = Mathf.Max(0, s.money - bomb.price);
                        Dark(s, session, bomb, 1, rng, caught);
                    }
                    bool netDay = style == Style.NetWhenShort && s.day >= 2 && s.day <= 4;
                    Rod(s, session, rod, rng, caught, netDay ? 2 : 0, win, perfect);

                    if (netDay)
                    {
                        if (s.money < EconomyManager.GetCurrentDailyUpkeep(s)) Dark(s, session, net, 2, rng, caught);
                        else Rod(s, session, rod, rng, caught, 0, win, perfect);
                    }

                    if (s.tengkulakDebt > 0) EconomyManager.PayDarmaDebt(s, s.money - EconomyManager.GetCurrentDailyUpkeep(s));
                    var outcome = EconomyManager.GetSleepOutcome(s);
                    if (outcome != SleepOutcome.Paid) week.everShort = true;
                    if (outcome == SleepOutcome.Broke && !EconomyManager.TakeDarmaBailout(s))
                    {
                        week.ending = EndingEvaluator.Bankrupt(s).id;
                        return week;
                    }
                    int finished = s.day;
                    Assert.IsNotNull(EconomyManager.SleepAndAdvanceDay(s, true));
                    s.dailyLedger = new DailyLedger();
                    if (finished >= GameConfig.CampaignDays)
                    {
                        week.ending = EndingEvaluator.Evaluate(s, new StoryDatabase()).id;
                        return week;
                    }
                }
            }
            finally { GameEvents.FishCaught -= take; }
        }

        /// <summary>Fishes the two near seas with the rod while energy, daylight and the PIT quota allow, then sells.</summary>
        static void Rod(GameState s, FishingSession session, GearDef rod, System.Random rng, System.Collections.Generic.List<FishItem> caught,
                        int keepEnergy, float win, float perfect)
        {
            foreach (var mapId in new[] { "coral_reef", "seagrass_bay" })
            {
                var map = GameDatabase.GetMap(mapId);
                var zone = s.GetMap(mapId);
                if (s.energy <= keepEnergy || s.ClockHour >= GameConfig.LastCastHour(s.day) || zone.dailyKeptFish >= map.sustainableLimit) continue;
                int fuel = map.fuelCostBase;
                if (s.fuel < fuel) EconomyManager.BuyFuel(s, fuel - s.fuel);
                if (s.fuel < fuel) continue;
                s.fuel -= fuel;
                while (s.energy > keepEnergy && s.ClockHour < GameConfig.LastCastHour(s.day) && zone.dailyKeptFish < map.sustainableLimit && zone.population > 0)
                {
                    caught.Clear();
                    Cast(s, session, rod, map, rng);
                    bool ok = rng.NextDouble() < win;
                    Finish(session, ok, ok && rng.NextDouble() < perfect);
                    foreach (var fish in caught) Sort(s, fish);
                }
            }
            EconomyManager.SellAllLegalAtTpi(s);
        }

        static void Dark(GameState s, FishingSession session, GearDef gear, int casts, System.Random rng, System.Collections.Generic.List<FishItem> caught)
        {
            var map = GameDatabase.GetMap("coral_reef");
            for (int i = 0; i < casts; i++)
            {
                if (s.energy < gear.energyCost || s.ClockHour >= GameConfig.LastCastHour(s.day) || s.GetMap("coral_reef").population <= 0) break;
                caught.Clear();
                FishingLawValidator.ApplyGearUse(s, gear, map.id, rng.NextDouble() < PatrolSeesCast);
                Cast(s, session, gear, map, rng);
                session.CompleteInstantly();
                foreach (var fish in caught) { s.storage.Add(fish); s.GetMap(map.id).population = Mathf.Max(0, s.GetMap(map.id).population - 1); }
            }
            if (rng.NextDouble() < FishingLawValidator.GetInspectionChance(s))
                FishingLawValidator.ApplyDockInspection(s, map.id, FishingLawValidator.EvaluateDockInspection(s, map.id));
            EconomyManager.SellAllAtBlackMarket(s);
            EconomyManager.SellAllLegalAtTpi(s);
            s.storage.Clear(); // whatever Darma would not take is thrown back before the next morning
        }

        static void Sort(GameState s, FishItem fish)
        {
            if (fish.status == FishLegalStatus.TooSmall) { s.reputation = Mathf.Min(100, s.reputation + 3); return; }
            if (fish.status != FishLegalStatus.LegalSize) { s.reputation = Mathf.Min(100, s.reputation + 8); return; }
            var zone = s.GetMap(fish.mapId);
            s.storage.Add(fish);
            zone.dailyKeptFish++;
            zone.population = Mathf.Max(0, zone.population - 1);
        }

        const int Weeks = 150;
        const float PatrolSeesCast = 0.12f; // a careful player waits for the patrol to sail away, but not always

        static void Tally(float win, float perfect, Style style, out float a, out float bankrupt, out float d, out float everShort)
        {
            int na = 0, nb = 0, nd = 0, ns = 0;
            for (int i = 0; i < Weeks; i++)
            {
                var w = Play(1000 + i, win, perfect, style);
                if (w.ending == "ENDING_A") na++;
                if (w.ending == EndingEvaluator.BankruptId) nb++;
                if (w.ending == "ENDING_D") nd++;
                if (w.everShort) ns++;
            }
            a = na / (float)Weeks; bankrupt = nb / (float)Weeks; d = nd / (float)Weeks; everShort = ns / (float)Weeks;
            Debug.Log($"[BALANCE] win {win} perfect {perfect} {style}: A {a:P0}, bankrupt {bankrupt:P0}, D {d:P0}, short at least once {everShort:P0}");
        }

        [Test]
        public void Balance_Expert_Wins_Legally()
        {
            Tally(0.97f, 0.60f, Style.Legal, out float a, out float bankrupt, out _, out _);
            Assert.GreaterOrEqual(a, 0.90f);
            Assert.AreEqual(0f, bankrupt);
        }

        [Test]
        public void Balance_Good_Player_Can_Win_Legally_But_Not_Always()
        {
            Tally(0.92f, 0.28f, Style.Legal, out float a, out float bankrupt, out _, out _);
            Assert.That(a, Is.InRange(0.55f, 0.95f));
            Assert.LessOrEqual(bankrupt, 0.15f);
        }

        [Test]
        public void Balance_Casual_Legal_Player_Is_Squeezed()
        {
            Tally(0.78f, 0.07f, Style.Legal, out float a, out float bankrupt, out _, out float everShort);
            Assert.LessOrEqual(a, 0.25f, "not easy");
            Assert.GreaterOrEqual(everShort, 0.70f, "the squeeze that makes the dark route tempting");
            Assert.LessOrEqual(bankrupt, 0.50f, "not hopeless either");
        }

        [Test]
        public void Balance_A_Few_Net_Casts_Rescue_A_Casual_Player_But_Cost_Ending_A()
        {
            Tally(0.78f, 0.07f, Style.Legal, out _, out float legalBankrupt, out _, out _);
            Tally(0.78f, 0.07f, Style.NetWhenShort, out float a, out float bankrupt, out float d, out _);
            Assert.Less(bankrupt, legalBankrupt, "the net really helps");
            Assert.LessOrEqual(a, 0.10f, "only a week that never needed the net can still end golden");
            Assert.LessOrEqual(d, 0.10f, "stopping in time keeps the boat");
        }

        [Test]
        public void Balance_Bombing_Every_Day_Loses_The_Boat()
        {
            Tally(0.9f, 0.2f, Style.BombEveryDay, out _, out float bankrupt, out float d, out _);
            Assert.GreaterOrEqual(d + bankrupt, 0.95f, "the week is lost, to the law or to the debts");
            Assert.GreaterOrEqual(d, 0.80f);
        }
    }
}
#endif
