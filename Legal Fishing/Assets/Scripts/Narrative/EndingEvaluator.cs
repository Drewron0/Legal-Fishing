// Evaluates which of the 4 endings applies after finishing Day 7.
namespace DermagaLestari
{
    public static class EndingEvaluator
    {
        public const string BankruptId = "ENDING_BANKRUPT";

        /// <summary>Not one of the four story endings: two short nights and nobody left to lend, so the boat is seized.</summary>
        public static EndingResult Bankrupt(GameState state)
        {
            state.bankrupt = true;
            state.story.endingShown = true;
            state.story.endingId = BankruptId;
            SaveManager.Save(state);
            return new EndingResult
            {
                id = BankruptId,
                title = "Perahu Disita Penagih",
                subtitle = "Setoran tak terbayar dua malam berturut-turut",
                body = "Penagih mengikat KM HARAPAN II di tiang dermaga. Tanpa perahu tidak ada ikan, tanpa ikan tidak ada setoran. " +
                       "Banyak nelayan kecil berada di titik ini, dan di titik inilah tawaran jalur gelap terdengar paling masuk akal.",
                callToAction = "Coba lagi: kejar tangkapan sempurna, pasang bubu, dan jaga reputasi sebelum setoran membesar.",
                isGood = false,
                ecoPercent = EcoPopulationManager.CalculateEcoPercent(state),
                reputation = state.reputation,
                debtRemaining = state.tengkulakDebt,
                totalViolations = state.totalViolationPoints
            };
        }

        public static EndingResult Evaluate(GameState state, StoryDatabase db)
        {
            int ecoPercent = EcoPopulationManager.CalculateEcoPercent(state);
            string endingId;

            bool heavyLawFailure = state.story.caughtByPatrolMajor
                || state.HasFlag("ran_blockade_day6")
                || state.totalViolationPoints >= 8;

            if (heavyLawFailure)
            {
                endingId = "ENDING_D";
            }
            else if (ecoPercent < GameConfig.EndingCEcoCollapseThreshold || state.HasFlag("betrayed_reef_day6"))
            {
                endingId = "ENDING_C";
            }
            else if (ecoPercent >= GameConfig.EndingAEcoThreshold
                  && state.reputation >= GameConfig.EndingAReputationThreshold
                  && state.tengkulakDebt <= 0
                  && state.arrears <= 0
                  && !state.illegalAudited
                  && !state.HasFlag("smuggled_turtle")
                  && !state.HasFlag("kept_hammerhead"))
            {
                endingId = "ENDING_A";
            }
            else
            {
                endingId = "ENDING_B";
            }

            EndingData template = db?.endings.Find(e => e.id == endingId);
            state.story.endingShown = true;
            state.story.endingId = endingId;
            SaveManager.Save(state);

            return new EndingResult
            {
                id = endingId,
                title = template != null ? template.title : endingId,
                subtitle = template != null ? template.subtitle : "",
                body = template != null ? template.body : "",
                callToAction = template != null ? template.callToAction : "",
                isGood = template != null ? template.isGood : (endingId == "ENDING_A" || endingId == "ENDING_B"),
                ecoPercent = ecoPercent,
                reputation = state.reputation,
                debtRemaining = state.tengkulakDebt,
                totalViolations = state.totalViolationPoints
            };
        }

        public static void EnableFreePlay(GameState state)
        {
            if (state == null) return;
            state.story.freePlay = true;
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
        }
    }
}
