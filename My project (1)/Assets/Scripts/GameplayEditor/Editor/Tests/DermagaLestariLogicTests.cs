// NUnit EditMode tests verifying Law Validator, Economy (Ecolabel/Subsidy), Ecology, 4 Endings, and StoryData integrity.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace DermagaLestari.Tests
{
    public class DermagaLestariLogicTests
    {
        [Test]
        public void LawValidator_Distinguishes_Legal_Undersized_Protected_And_Cites()
        {
            var zone = new MapState { id = "coral_reef", population = 20, dailyKeptFish = 0 };
            var zoneDef = GameDatabase.GetMap("coral_reef");

            var kembung = GameDatabase.GetSpecies("fish_kembung");
            Assert.IsTrue(FishingLawValidator.EvaluateCatchKeep(kembung, 22, zone, zoneDef).isLegal);

            var smallKembung = FishingLawValidator.EvaluateCatchKeep(kembung, 16, zone, zoneDef);
            Assert.IsFalse(smallKembung.isLegal);
            Assert.AreEqual("UNDERSIZED_FISH", smallKembung.violationCode);
            Assert.AreEqual(GameConfig.UndersizedFine, smallKembung.fineAmount);

            var penyu = GameDatabase.GetSpecies("fauna_penyu_sisik");
            var penyuRes = FishingLawValidator.EvaluateCatchKeep(penyu, 55, zone, zoneDef);
            Assert.IsFalse(penyuRes.isLegal);
            Assert.AreEqual("PROTECTED_SPECIES", penyuRes.violationCode);

            var hiu = GameDatabase.GetSpecies("fauna_hiu_martil");
            var hiuRes = FishingLawValidator.EvaluateCatchKeep(hiu, 80, zone, zoneDef);
            Assert.IsFalse(hiuRes.isLegal);
            Assert.AreEqual("CITES_RESTRICTED_SPECIES", hiuRes.violationCode);
        }

        [Test]
        public void Crustacea_Only_From_Trap_And_Use_Legal_Minimum_Wording()
        {
            var rng = new System.Random(7);
            bool trapGotCrustacea = false;
            foreach (Rarity r in new[] { Rarity.Common, Rarity.Medium, Rarity.High })
            {
                for (int i = 0; i < 200; i++)
                {
                    var rod = GameDatabase.RollSpeciesFor("coral_reef", r, rng, "crus_lobster_pasir", false);
                    Assert.IsFalse(rod.trapOnly, "Joran tidak boleh menangkap krustasea: " + rod.id);
                    var trap = GameDatabase.RollSpeciesFor("coral_reef", r, rng, "", true);
                    if (trap.trapOnly) trapGotCrustacea = true;
                }
            }
            Assert.IsTrue(trapGotCrustacea, "Bubu harus bisa menangkap lobster/rajungan");

            var zone = new MapState { id = "coral_reef", population = 20, dailyKeptFish = 0 };
            var zoneDef = GameDatabase.GetMap("coral_reef");
            var rajungan = GameDatabase.GetSpecies("crus_rajungan");
            var small = FishingLawValidator.EvaluateCatchKeep(rajungan, 8, zone, zoneDef);
            Assert.AreEqual("UNDERSIZED_FISH", small.violationCode);
            StringAssert.Contains("ukuran minimum legal", small.message);
            var kakap = GameDatabase.GetSpecies("fish_kakap_merah");
            StringAssert.Contains("Lm", FishingLawValidator.EvaluateCatchKeep(kakap, 20, zone, zoneDef).message);

            foreach (var sp in GameDatabase.Species)
            {
                Assert.LessOrEqual(sp.sizeMinCm, sp.sizeMaxCm, sp.id);
                if (sp.minLegalSizeCm > 0)
                    Assert.IsTrue(sp.minLegalSizeCm > sp.sizeMinCm && sp.minLegalSizeCm < sp.sizeMaxCm, "Batas ukuran harus di dalam rentang: " + sp.id);
            }
        }

        [Test]
        public void LawValidator_Distinguishes_Pasal84_Bomb_From_Pasal85_FineNet()
        {
            var bomb = GameDatabase.GetGear("gear_bomb_potas_illegal");
            var net = GameDatabase.GetGear("gear_net_fine_illegal");

            var bombRes = FishingLawValidator.EvaluateGearUse(bomb, true);
            Assert.AreEqual("EXPLOSIVE_POISON_PASAL_84", bombRes.violationCode);
            Assert.AreEqual(GameConfig.BombIllegalFine, bombRes.fineAmount);

            var netRes = FishingLawValidator.EvaluateGearUse(net, true);
            Assert.AreEqual("ILLEGAL_GEAR_PASAL_85", netRes.violationCode);
            Assert.AreEqual(GameConfig.FineNetAdminFine, netRes.fineAmount);
        }

        [Test]
        public void Economy_Applies_Ecolabel_And_Fuel_Subsidy_Correctly()
        {
            var s = GameState.CreateNew();
            s.reputation = GameConfig.EcolabelReputationThreshold; // 70
            Assert.IsTrue(EconomyManager.HasEcolabelBonus(s));
            Assert.AreEqual(700, EconomyManager.GetCurrentFuelPrice(s));

            var legalTuna = new FishItem
            {
                speciesId = "fish_tuna_sirip_kuning",
                speciesName = "Tuna Sirip Kuning",
                sizeCm = 60,
                minLegalSizeCm = 50,
                basePrice = 38000,
                status = FishLegalStatus.LegalSize
            };
            // 38000 * 1.25 = 47500
            Assert.AreEqual(47500, EconomyManager.GetLegalTpiPrice(s, legalTuna));
        }

        [Test]
        public void EndingEvaluator_Resolves_All_Four_Endings()
        {
            var db = new StoryDatabase();

            // Ending A: Golden
            var sA = GameState.CreateNew();
            sA.reputation = 80;
            sA.tengkulakDebt = 0;
            Assert.AreEqual("ENDING_A", EndingEvaluator.Evaluate(sA, db).id);

            // Ending B: Redemption
            var sB = GameState.CreateNew();
            sB.reputation = 40;
            Assert.AreEqual("ENDING_B", EndingEvaluator.Evaluate(sB, db).id);

            // Ending C: Eco-Collapse
            var sC = GameState.CreateNew();
            foreach (var m in sC.maps) m.population = 2;
            Assert.AreEqual("ENDING_C", EndingEvaluator.Evaluate(sC, db).id);

            // Ending D: Caught / Heavy Law Failure
            var sD = GameState.CreateNew();
            sD.story.caughtByPatrolMajor = true;
            Assert.AreEqual("ENDING_D", EndingEvaluator.Evaluate(sD, db).id);
        }

        [Test]
        public void StoryDataJson_Has_Valid_NextNodeIds_And_All_4_Endings()
        {
            var asset = Resources.Load<TextAsset>("Story/StoryData");
            Assert.IsNotNull(asset, "StoryData.json missing from Resources/Story/");

            var db = JsonUtility.FromJson<StoryDatabase>(asset.text);
            Assert.IsNotNull(db);
            Assert.AreEqual(4, db.endings.Count);
            Assert.GreaterOrEqual(db.storyNodes.Count, 20);
            Assert.GreaterOrEqual(db.randomEvents.Count, 8);

            var ids = new HashSet<string>();
            foreach (var n in db.storyNodes) ids.Add(n.nodeId);
            foreach (var n in db.storyNodes)
            {
                foreach (var c in n.choices)
                {
                    if (!string.IsNullOrEmpty(c.nextNodeId))
                        Assert.IsTrue(ids.Contains(c.nextNodeId), $"Broken nextNodeId: {c.nextNodeId}");
                }
            }
        }
    }
}
#endif
