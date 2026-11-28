// Evaluates which of the 4 endings applies after finishing Day 7.
namespace DermagaLestari
{
    public static class EndingEvaluator
    {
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
