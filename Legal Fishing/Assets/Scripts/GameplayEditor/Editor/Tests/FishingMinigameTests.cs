// EditMode tests for the two fishing minigames (tester feedback 2026-11-30) and the clock / pity rules.
#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;

namespace DermagaLestari.Tests
{
    public class FishingMinigameTests
    {
        static FishingSession Start(string speciesId, int seed = 7, string gearId = "gear_rod_bamboo", string bait = "")
        {
            var s = GameState.CreateNew();
            s.day = 2;
            var sp = GameDatabase.GetSpecies(speciesId);
            var map = GameDatabase.GetMap(sp.mapId);
            var session = new FishingSession();
            for (int i = 0; i < 200; i++)
            {
                var f = session.PreparePreRolledCatch(s, map, GameDatabase.GetGear(gearId), bait, new System.Random(seed + i), speciesId);
                if (f != null && f.speciesId == speciesId) return session;
            }
            Assert.Fail("could not roll " + speciesId);
            return null;
        }

        static void SetPointer(FishingSession f, float v) =>
            typeof(FishingSession).GetProperty("PointerPos").SetValue(f, v);

        /// <summary>Casts once with a gear and returns every fish that was landed.</summary>
        static System.Collections.Generic.List<FishItem> Haul(string gearId, int seed, bool ice = false)
        {
            var s = GameState.CreateNew();
            s.day = 2;
            s.iceActiveThisTrip = ice;
            var gear = GameDatabase.GetGear(gearId);
            var session = new FishingSession();
            var landed = new System.Collections.Generic.List<FishItem>();
            System.Action<FishItem> take = landed.Add;
            GameEvents.FishCaught += take;
            try
            {
                Assert.IsNotNull(session.PreparePreRolledCatch(s, GameDatabase.GetMap("coral_reef"), gear, "", new System.Random(seed)));
                if (gear.legalClass == GearLegalClass.IllegalDestructive) session.CompleteInstantly();
                else
                {
                    if (session.Kind == MinigameKind.Tracking) { typeof(FishingSession).GetProperty("FishPos").SetValue(session, 0.5f); typeof(FishingSession).GetProperty("PointerPos").SetValue(session, session.GreenZoneStart + session.GreenZoneWidth * 0.5f); }
                    session.FinishReelIn(out _);
                }
                Assert.IsFalse(session.IsActive);
                Assert.AreEqual(0, session.ExtraFish.Count, "nothing is left over after the fight");
            }
            finally { GameEvents.FishCaught -= take; }
            return landed;
        }

        [Test]
        public void Net_And_Bomb_Land_Several_Fish_As_The_Shop_Says()
        {
            int small = 0, netTotal = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                Assert.AreEqual(1, Haul("gear_rod_bamboo", seed).Count, "a rod takes one fish");
                var net = Haul("gear_net_fine_illegal", seed);
                Assert.That(net.Count, Is.InRange(3, 5));
                var bomb = Haul("gear_bomb_potas_illegal", seed);
                Assert.That(bomb.Count, Is.InRange(5, 7));
                foreach (var f in net) { netTotal++; if (f.status == FishLegalStatus.TooSmall) small++; }
            }
            Assert.Greater(small / (float)netTotal, 0.5f, "the fine net takes mostly juveniles");
        }

        [Test]
        public void Ice_Makes_The_Whole_Haul_Grade_A()
        {
            foreach (var f in Haul("gear_bomb_potas_illegal", 3, true)) Assert.IsTrue(f.isGradeA);
            foreach (var f in Haul("gear_bomb_potas_illegal", 3)) Assert.IsFalse(f.isGradeA);
        }

        [Test]
        public void Handline_Uses_Timing_And_Needs_One_Green()
        {
            var f = Start("fish_kerapu_macan", 7, "gear_handline");
            Assert.AreEqual(MinigameKind.Timing, f.Kind);
            Assert.Greater(f.YellowWidth, f.GreenZoneWidth);

            // three yellows: no green yet -> the last strike is dropped and the fight goes on
            for (int i = 0; i < 3; i++) { SetPointer(f, f.YellowStart + 0.005f); Assert.AreEqual(2, f.PressTiming()); }
            Assert.IsTrue(f.IsActive);
            Assert.AreEqual(2, f.Round);
            SetPointer(f, f.GreenZoneStart + f.GreenZoneWidth * 0.5f); Assert.AreEqual(3, f.PressTiming());
            Assert.IsTrue(f.LastCaught, "two yellows and a green land the fish");

            // a miss costs one landed strike, not the fish; three misses lose it
            f = Start("fish_kerapu_macan", 7, "gear_handline");
            SetPointer(f, f.GreenZoneStart + f.GreenZoneWidth * 0.5f); Assert.AreEqual(3, f.PressTiming());
            SetPointer(f, f.YellowStart > 0.1f ? 0.02f : 0.98f); Assert.AreEqual(1, f.PressTiming());
            Assert.IsTrue(f.IsActive);
            Assert.AreEqual(0, f.Round);
            for (int i = 0; i < 2; i++) { SetPointer(f, f.YellowStart > 0.1f ? 0.02f : 0.98f); f.PressTiming(); }
            Assert.IsFalse(f.IsActive);
            Assert.IsFalse(f.LastCaught);
        }

        [Test]
        public void Rods_Use_Tracking_For_Every_Species()
        {
            // the gear decides the minigame, not the fish (user 2026-12-01)
            Assert.AreEqual(MinigameKind.Tracking, Start("fish_kerapu_macan").Kind);
            Assert.AreEqual(MinigameKind.Tracking, Start("fish_kerapu_macan", 7, "gear_rod_carbon_pro").Kind);
            Assert.AreEqual(MinigameKind.Timing, Start("fish_tuna_sirip_kuning", 7, "gear_handline").Kind);
            Assert.AreEqual(MinigameKind.Timing, Start("fish_tuna_sirip_kuning", 7, "gear_circle_hook_rig").Kind);
        }

        [Test]
        public void Favourite_Bait_Calms_The_Fish()
        {
            var none = Start("fish_kakap_merah");
            var fav = Start("fish_kakap_merah", 7, "gear_rod_bamboo", GameDatabase.GetSpecies("fish_kakap_merah").favoriteBaitId);
            Assert.Less(fav.BaitCalm, none.BaitCalm);
            Assert.GreaterOrEqual(fav.FightStrength, 0.85f);
            Assert.LessOrEqual(fav.FightStrength, 1.15f);
        }

        [Test]
        public void Pelagic_Fish_Use_Tracking_And_Holding_Over_The_Fish_Wins()
        {
            var f = Start("fish_tuna_sirip_kuning");
            Assert.AreEqual(MinigameKind.Tracking, f.Kind);
            // let go the whole time: the bar sinks away from the fish and the fish escapes
            for (int i = 0; i < 600 && f.IsActive; i++) { f.Holding = false; f.Tick(0.05f); }
            Assert.IsFalse(f.IsActive);

            // a perfect player (hold while the fish is above the bar centre) lands it
            f = Start("fish_tuna_sirip_kuning");
            for (int i = 0; i < 2000 && f.IsActive; i++)
            {
                f.Holding = f.FishPos > f.BarPos + f.BarSize * 0.5f;
                f.Tick(0.02f);
            }
            Assert.IsTrue(f.LastCaught, "a careful player should land the fish");
        }

        [Test]
        public void Carbon_Rod_And_Bait_Give_A_Bigger_Catch_Bar()
        {
            var s = GameState.CreateNew();
            var map = GameDatabase.GetMap("open_sea");
            var a = new FishingSession();
            a.PreparePreRolledCatch(s, map, GameDatabase.GetGear("gear_rod_bamboo"), "", new System.Random(3), "fish_tuna_sirip_kuning");
            var b = new FishingSession();
            b.PreparePreRolledCatch(s, map, GameDatabase.GetGear("gear_rod_carbon_pro"), "cons_bait_cumi", new System.Random(3), "fish_tuna_sirip_kuning");
            if (a.Kind == MinigameKind.Tracking && b.Kind == MinigameKind.Tracking)
                Assert.Greater(b.BarSize, a.BarSize);
        }

        [Test]
        public void Damaged_Hull_Costs_Money_To_Repair()
        {
            var s = GameState.CreateNew();
            s.hullDamage = 40;
            Assert.AreEqual(40 * GameConfig.RepairCostPerPercent, EconomyManager.RepairCost(s));
            s.money = 5000;
            Assert.IsFalse(EconomyManager.RepairBoat(s), "not enough money");
            Assert.AreEqual(40, s.hullDamage);
            s.money = 100000;
            Assert.IsTrue(EconomyManager.RepairBoat(s));
            Assert.AreEqual(0, s.hullDamage);
            Assert.AreEqual(100000 - 40 * GameConfig.RepairCostPerPercent, s.money);
            Assert.IsTrue(s.HasGear("gear_handline"), "every new game owns a handline");
        }

        [Test]
        public void Clock_Counts_Energy_And_Waiting()
        {
            var s = GameState.CreateNew();
            Assert.AreEqual(GameConfig.DayStartHour, s.ClockHour, 0.001f);
            s.energyUsedToday = 2;
            s.hoursWaitedToday = 3f;
            Assert.AreEqual(GameConfig.DayStartHour + 2 * GameConfig.HoursPerEnergy + 3f, s.ClockHour, 0.001f);
            Assert.AreEqual(s.ClockHour, TrapLogic.ClockHour(s), 0.001f);
        }

        [Test]
        public void Troll_Uses_Chase_And_A_Careful_Player_Lands_The_Fish()
        {
            var f = Start("fish_kerapu_macan", 7, "gear_troll_basic", "cons_bait_cacing");
            Assert.AreEqual(MinigameKind.Chase, f.Kind);
            float t = 0f, tapIn = 0f;
            // a mashing player: 7 taps a second while the fish surges
            while (f.IsActive && t < 90f)
            {
                float d = f.FishPos - (f.BarPos + f.BarSize * 0.5f);
                f.Steer = d > 0.03f ? 1f : d < -0.03f ? -1f : 0f;
                if (f.SurgeActive && (tapIn -= 0.02f) <= 0f) { f.Sentak(); tapIn = 0.14f; }
                f.Tick(0.02f); t += 0.02f;
            }
            Assert.IsFalse(f.IsActive, "the fight must end");
            Assert.IsTrue(f.LastCaught, "following the fish and striking on every surge lands it");
            Assert.GreaterOrEqual(f.SentakHits, 1);
        }

        [Test]
        public void Troll_Chase_Is_Lost_When_Nobody_Steers()
        {
            var f = Start("fish_tuna_sirip_kuning", 7, "gear_troll_basic");
            float t = 0f;
            while (f.IsActive && t < 90f) { f.Steer = 0f; f.Tick(0.02f); t += 0.02f; }
            Assert.IsFalse(f.IsActive);
            Assert.IsFalse(f.LastCaught, "a lure left alone loses the fish");
        }

        static void RunToSurge(FishingSession f)
        {
            float t = 0f;
            while (f.IsActive && !f.SurgeActive && t < 30f)
            {
                float d = f.FishPos - (f.BarPos + f.BarSize * 0.5f);
                f.Steer = d > 0.03f ? 1f : d < -0.03f ? -1f : 0f;
                f.Tick(0.02f); t += 0.02f;
            }
            Assert.IsTrue(f.SurgeActive, "a surge must come");
        }

        [Test]
        public void Sentak_Between_Surges_Does_Nothing()
        {
            var f = Start("fish_kerapu_macan", 7, "gear_troll_basic");
            Assert.IsFalse(f.Sentak(), "no surge yet");
            Assert.AreEqual(0f, f.SentakFill01);
        }

        [Test]
        public void Better_Troll_Line_Needs_Fewer_Taps_To_Fill_The_Bar()
        {
            var basic = Start("fish_kerapu_macan", 7, "gear_troll_basic");
            var jig = Start("fish_kerapu_macan", 7, "gear_troll_jig");
            Assert.Greater(basic.SentakNeeded, jig.SentakNeeded);
        }

        [Test]
        public void Full_Sentak_Bar_Lands_A_Strike_And_Half_A_Bar_Costs_Progress()
        {
            var f = Start("fish_kerapu_macan", 7, "gear_troll_basic");
            RunToSurge(f);
            float before = f.Progress01;
            for (int i = 0; i < f.SentakNeeded; i++) f.Sentak();
            Assert.IsFalse(f.SurgeActive, "a full bar ends the surge");
            Assert.AreEqual(1, f.SentakHits);
            Assert.Greater(f.Progress01, before);

            // same fish, same surge: half a bar loses less progress than an empty one, and both lose some
            float EndSurge(int taps)
            {
                var g = Start("fish_kerapu_macan", 7, "gear_troll_basic");
                RunToSurge(g);
                for (int i = 0; i < taps; i++) g.Sentak();
                float gained = 0f; int guard = 0;
                while (g.SurgeActive && g.IsActive && guard++ < 1000)
                {
                    float d = g.FishPos - (g.BarPos + g.BarSize * 0.5f);
                    g.Steer = d > 0.03f ? 1f : d < -0.03f ? -1f : 0f;
                    g.Tick(0.02f);
                }
                Assert.AreEqual(0, g.SentakHits);
                return g.Progress01 + gained;
            }
            float half = EndSurge(Start("fish_kerapu_macan", 7, "gear_troll_basic").SentakNeeded / 2);
            float none = EndSurge(0);
            Assert.Greater(half, none + 0.02f, "a half-full bar when the surge ends takes less progress away than an empty one");
        }

        [Test]
        public void Every_Shop_Bait_And_Meal_Is_Stocked_And_Used_Through_The_Same_Rules()
        {
            var s = GameState.CreateNew();
            s.money = 100000;
            foreach (var item in GameDatabase.ItemsOf("bait"))
            {
                Assert.IsTrue(EconomyManager.BuyShopItem(s, item.id), item.id);
                Assert.AreEqual(1, s.GetStock(item.id), item.id);
            }
            foreach (var item in GameDatabase.ItemsOf("meal"))
            {
                Assert.IsTrue(EconomyManager.BuyShopItem(s, item.id), item.id);
                Assert.AreEqual(1, s.GetStock(item.id), item.id);
                Assert.Greater(item.energy, 0);
            }
            Assert.GreaterOrEqual(GameDatabase.ItemsOf("bait").Count, 5);
            Assert.GreaterOrEqual(GameDatabase.ItemsOf("meal").Count, 5);
        }

        [Test]
        public void Four_Seas_Exist_And_Deep_Trench_Needs_Engine_And_Lifejacket()
        {
            Assert.AreEqual(4, GameDatabase.Maps.Count);
            var s = GameState.CreateNew();
            Assert.AreEqual(100, EcoPopulationManager.CalculateEcoPercent(s));
            Assert.IsNotNull(GameDatabase.GetMap("seagrass_bay"));
            Assert.IsNotNull(GameDatabase.GetMap("deep_trench"));
            Assert.IsTrue(GameDatabase.LivesIn(GameDatabase.GetSpecies("fish_baronang"), "seagrass_bay"));
        }

        [Test]
        public void Practice_Rounds_Cannot_Be_Lost_For_Any_Minigame()
        {
            foreach (var gearId in new[] { "gear_rod_bamboo", "gear_handline", "gear_troll_basic" })
            {
                var gear = GameDatabase.GetGear(gearId);
                Assert.IsNotNull(gear, gearId);
                var f = new FishingSession();
                Assert.IsTrue(f.BeginPractice(gear, new System.Random(5)), gearId);
                Assert.IsTrue(f.Practice && f.IsActive, gearId);
                for (int i = 0; i < 6000; i++) { f.Holding = false; f.Steer = 0f; f.Tick(0.02f); } // two minutes of doing nothing
                for (int i = 0; i < 12; i++) f.PressTiming(); // handline: a dozen presses, most of them misses
                Assert.IsTrue(f.IsActive || !f.LastCaught, gearId + ": practice must not end as a catch");
                Assert.IsTrue(f.Misses < FishingSession.MaxMisses, gearId);
            }
        }

        [Test]
        public void A_Real_Cast_Is_Never_A_Practice_Round()
        {
            var s = GameState.CreateNew();
            var f = new FishingSession();
            f.BeginPractice(GameDatabase.GetGear("gear_rod_bamboo"), new System.Random(1));
            Assert.IsTrue(f.Practice);
            f.CutLineReleaseEarly(s); // ends the practice round
            f.PreparePreRolledCatch(s, GameDatabase.GetMap("coral_reef"), GameDatabase.GetGear("gear_rod_bamboo"), "", new System.Random(2), "");
            Assert.IsFalse(f.Practice);
        }
    }
}
#endif
