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
    }
}
#endif
