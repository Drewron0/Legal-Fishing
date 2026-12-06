// EditMode tests for the bubu lipat rules (Docs/08 bagian 5.7).
#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

namespace DermagaLestari.Tests
{
    public class TrapLogicTests
    {
        [Test]
        public void SoakFactor_Peaks_At_8_To_10_Hours()
        {
            Assert.AreEqual(0f, TrapLogic.SoakFactor(0.5f));
            Assert.AreEqual(0.6f, TrapLogic.SoakFactor(4f), 0.01f);
            Assert.AreEqual(1f, TrapLogic.SoakFactor(8f), 0.001f);
            Assert.AreEqual(1f, TrapLogic.SoakFactor(10f), 0.001f);
            Assert.AreEqual(0.9f, TrapLogic.SoakFactor(24f), 0.01f);
            Assert.Less(TrapLogic.SoakFactor(30f), TrapLogic.SoakFactor(9f));
        }

        [Test]
        public void Scent_Reaches_Groups_Downstream_Only()
        {
            var dir = new Vector2(1f, 0f); // water flows east
            var school = new Vector2(10f, 0f);
            Assert.Greater(TrapLogic.ScentStrength(new Vector2(0f, 0f), school, dir), 0f, "upstream trap should attract");
            Assert.AreEqual(0f, TrapLogic.ScentStrength(new Vector2(20f, 0f), school, dir), "downstream trap should not");
            Assert.AreEqual(0f, TrapLogic.ScentStrength(new Vector2(0f, 15f), school, dir), "far to the side should not");
            Assert.AreEqual(1f, TrapLogic.ScentStrength(new Vector2(9f, 1f), school, dir), "inside the group always works");
        }

        [Test]
        public void Haul_Uses_Escape_Gap_And_Better_Placement_Catches_More()
        {
            var s = GameState.CreateNew();
            s.day = 2;
            var schools = TrapLogic.Schools(2, TrapLogic.MapId);
            Assert.AreEqual(3, schools.Count);
            var dir = TrapLogic.CurrentDir(2, TrapLogic.MapId);
            var target = schools[1].pos; // open sand group
            var upstream = target - dir * 8f;
            var downstream = target + dir * 25f;

            int goodFish = 0, badFish = 0;
            var rng = new System.Random(5);
            for (int i = 0; i < 300; i++)
            {
                goodFish += Haul(s, upstream, rng, out int small);
                badFish += Haul(s, downstream, rng, out _);
                foreach (var f in lastFish)
                {
                    var sp = GameDatabase.GetSpecies(f.speciesId);
                    if (sp.minLegalSizeCm > 0) Assert.GreaterOrEqual(f.sizeCm, sp.minLegalSizeCm * TrapLogic.EscapeGapRatio, "escape gap");
                }
            }
            Assert.Greater(goodFish, badFish * 1.4f, $"upstream {goodFish} vs downstream {badFish}"); // placement still matters, but a miss is no longer empty
        }

        [Test]
        public void A_Trap_Soaked_Eight_Hours_Rarely_Comes_Back_Empty()
        {
            var s = GameState.CreateNew();
            s.day = 2;
            var rng = new System.Random(11);
            int empty = 0, n = 400;
            for (int i = 0; i < n; i++)
            {
                var pos = new Vector2(Mathf.Lerp(-28f, 28f, (float)rng.NextDouble()), Mathf.Lerp(-10f, 40f, (float)rng.NextDouble())); // anywhere on the reef
                if (Haul(s, pos, rng, out _) == 0) empty++;
            }
            Assert.Less(empty, n * 0.30f, $"empty after 8 h: {empty}/{n}");
        }

        static System.Collections.Generic.List<FishItem> lastFish = new System.Collections.Generic.List<FishItem>();

        static int Haul(GameState s, Vector2 pos, System.Random rng, out int escaped)
        {
            var t = new TrapState
            {
                id = "t", mapId = TrapLogic.MapId, x = pos.x, z = pos.y, placedDay = s.day,
                placedHour = TrapLogic.ClockHour(s) - 8f, baitId = "cons_bait_udang", tagged = true
            };
            var res = TrapLogic.ResolveHaul(s, t, TrapHaulMode.Normal, rng);
            lastFish = res.fish;
            escaped = res.escapedSmall;
            return res.fish.Count;
        }

        [Test]
        public void Untagged_Traps_Get_Seized_Sometimes_Tagged_Never()
        {
            var s = GameState.CreateNew();
            var rng = new System.Random(9);
            int seizedUntagged = 0, seizedTagged = 0;
            for (int i = 0; i < 400; i++)
            {
                var t = new TrapState { mapId = TrapLogic.MapId, placedDay = 1, placedHour = 0f, tagged = false };
                if (TrapLogic.ResolveHaul(s, t, TrapHaulMode.Normal, rng).seized) seizedUntagged++;
                t.tagged = true;
                if (TrapLogic.ResolveHaul(s, t, TrapHaulMode.Normal, rng).seized) seizedTagged++;
            }
            Assert.AreEqual(0, seizedTagged);
            Assert.That(seizedUntagged, Is.InRange(80, 160)); // about 30%
        }

        [Test]
        public void Sleep_Hours_Count_Only_Midnight_To_Dawn()
        {
            Assert.AreEqual(0f, TrapLogic.SleepHoursExposed(30f, 40f), 0.001f);      // 06:00-16:00 same day
            Assert.AreEqual(0f, TrapLogic.SleepHoursExposed(18f, 23f), 0.001f);      // evening only
            Assert.AreEqual(6f, TrapLogic.SleepHoursExposed(44f, 54f), 0.001f);     // 20:00 -> 06:00 next day
            Assert.AreEqual(12f, TrapLogic.SleepHoursExposed(44f, 78f), 0.001f);    // two nights
        }

        [Test]
        public void Night_Theft_Only_For_Far_Traps_Left_Overnight()
        {
            var s = GameState.CreateNew();
            s.day = 2; s.energyUsedToday = 0; s.hoursWaitedToday = 0f; // clock 06:00
            var far = new TrapState { mapId = TrapLogic.MapId, x = 0f, z = 35f, placedDay = 1, placedHour = 20f, tagged = false };
            var near = new TrapState { mapId = TrapLogic.MapId, x = 3f, z = 5f, placedDay = 1, placedHour = 20f, tagged = false };
            var sameDay = new TrapState { mapId = TrapLogic.MapId, x = 0f, z = 35f, placedDay = 2, placedHour = 6f, tagged = false };
            Assert.AreEqual(0.48f, TrapLogic.NightTheftChance(s, far), 0.001f); // 6 h x 0.08
            Assert.AreEqual(0f, TrapLogic.NightTheftChance(s, near));
            Assert.AreEqual(0f, TrapLogic.NightTheftChance(s, sameDay));
            far.tagged = true;
            Assert.Less(TrapLogic.NightTheftChance(s, far), 0.48f);
        }

        [Test]
        public void Stolen_Trap_Returns_Nothing_At_About_The_Theft_Rate()
        {
            var s = GameState.CreateNew();
            s.day = 2; s.energyUsedToday = 0; s.hoursWaitedToday = 0f;
            var rng = new System.Random(21);
            int stolen = 0;
            for (int i = 0; i < 500; i++)
            {
                var t = new TrapState { mapId = TrapLogic.MapId, x = 0f, z = 35f, placedDay = 1, placedHour = 20f, tagged = true, baitId = "cons_bait_udang" };
                var res = TrapLogic.ResolveHaul(s, t, TrapHaulMode.Normal, rng);
                if (res.stolenAtNight) { stolen++; Assert.AreEqual(0, res.fish.Count); }
            }
            Assert.That(stolen, Is.InRange(100, 190)); // tagged: 0.48 x 0.6 = 0.288 of 500 = 144
        }

        [Test]
        public void Crustacea_Bubu_Stays_Off_Rod_And_Coral_Is_Classified()
        {
            bool on, near;
            var c = DermagaLestari.World.ReefLayout.CoralClusters[0];
            TrapLogic.ClassifySeabed(new Vector2(c.x, c.z), out on, out near);
            Assert.IsTrue(on && near);
            TrapLogic.ClassifySeabed(new Vector2(c.x + 7f, c.z), out on, out near);
            Assert.IsFalse(on); Assert.IsTrue(near);
            TrapLogic.ClassifySeabed(new Vector2(0f, -30f), out on, out near);
            Assert.IsFalse(on || near);
        }
    }
}
#endif
