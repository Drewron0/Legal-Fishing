// Loads StoryData.json and evaluates branching narrative nodes & random events.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public class StoryManager
    {
        public StoryDatabase Database { get; private set; }
        public LawReferenceDatabase LawDatabase { get; private set; }

        public StoryManager()
        {
            LoadDatabases();
        }

        public void LoadDatabases()
        {
            var storyAsset = Resources.Load<TextAsset>("Story/StoryData");
            Database = storyAsset != null
                ? JsonUtility.FromJson<StoryDatabase>(storyAsset.text)
                : new StoryDatabase();

            var lawAsset = Resources.Load<TextAsset>("Data/LawReferenceData");
            LawDatabase = lawAsset != null
                ? JsonUtility.FromJson<LawReferenceDatabase>(lawAsset.text)
                : new LawReferenceDatabase();
        }

        public bool TryTriggerStory(GameState state, string triggerName, Action onDone = null)
        {
            if (state == null || state.story.freePlay || Database == null) return false;

            foreach (var node in Database.storyNodes)
            {
                if (!MatchesCondition(state, node, triggerName)) continue;
                PresentNode(state, node, onDone);
                return true;
            }
            return false;
        }

        bool MatchesCondition(GameState state, StoryNodeData node, string triggerName)
        {
            if (node.trigger != triggerName) return false;
            if (node.day > 0 && node.day != state.day) return false;
            if (state.story.seenNodeIds.Contains(node.nodeId)) return false;
            if (!string.IsNullOrEmpty(node.requiredFlag) && !state.HasFlag(node.requiredFlag)) return false;
            if (!string.IsNullOrEmpty(node.excludedFlag) && state.HasFlag(node.excludedFlag)) return false;
            if (state.reputation < node.minReputation || state.reputation > node.maxReputation) return false;
            if (state.suspicion < node.minSuspicion) return false;
            if (node.requiresDebt && state.tengkulakDebt <= 0) return false;
            return true;
        }

        void PresentNode(GameState state, StoryNodeData node, Action onDone)
        {
            if (!state.story.seenNodeIds.Contains(node.nodeId))
                state.story.seenNodeIds.Add(node.nodeId);

            if (!string.IsNullOrEmpty(node.autoSetFlag) && !state.HasFlag(node.autoSetFlag))
                state.story.storyFlags.Add(node.autoSetFlag);

            var lines = new DialogueLine[node.lines.Count];
            for (int i = 0; i < node.lines.Count; i++)
            {
                var l = node.lines[i];
                lines[i] = new DialogueLine(l.npcId, l.speaker, l.text);
            }

            DialogueChoice[] choices = null;
            if (node.choices != null && node.choices.Count > 0)
            {
                choices = new DialogueChoice[node.choices.Count];
                for (int i = 0; i < node.choices.Count; i++)
                {
                    var c = node.choices[i];
                    choices[i] = new DialogueChoice(c.label, () => ApplyChoice(state, c, onDone))
                    {
                        scene = string.IsNullOrEmpty(c.adegan) ? c.setFlag : c.adegan
                    };
                }
            }

            SaveManager.Save(state);
            GameEvents.RaiseDialogue(new DialogueRequest
            {
                nodeId = node.nodeId,
                isStory = true,
                lines = lines,
                choices = choices,
                onComplete = (choices == null) ? onDone : null
            });
        }

        void ApplyChoice(GameState state, StoryChoiceData choice, Action onDone)
        {
            if (!string.IsNullOrEmpty(choice.setFlag) && !state.HasFlag(choice.setFlag))
                state.story.storyFlags.Add(choice.setFlag);

            if (choice.setFlag == "darma_arrested")
                state.story.darmaArrested = true;
            if (choice.setFlag == "saved_hawkbill_turtle")
                state.story.evidenceCount++;

            state.reputation = Mathf.Clamp(state.reputation + choice.reputationDelta, GameConfig.MinReputation, GameConfig.MaxReputation);
            state.suspicion = Mathf.Clamp(state.suspicion + choice.suspicionDelta, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
            state.money = Mathf.Max(0, state.money + choice.moneyDelta);
            if (choice.illegalMoney)
            {
                state.usedIllegalMethod = true;
                state.illegalProfit += Mathf.Max(0, choice.moneyDelta);
            }
            state.tengkulakDebt = Mathf.Max(0, state.tengkulakDebt + choice.debtDelta);

            if (choice.ecoDelta != 0)
                EcoPopulationManager.ApplyDirectEcoDelta(state, choice.ecoDelta);

            if (choice.violationPointsDelta > 0)
                EcoPopulationManager.AddMapViolation(state, state.currentLocation == "dock" ? "coral_reef" : state.currentLocation, choice.violationPointsDelta, "Keputusan pelanggaran narasi");

            if (choice.unlockBlackMarket)
                state.story.blackMarketUnlocked = true;

            if (choice.giveItemId == "cons_bait_udang")
                state.baitUdangPacks++;

            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();

            if (!string.IsNullOrEmpty(choice.nextNodeId))
            {
                var nextNode = Database.storyNodes.Find(n => n.nodeId == choice.nextNodeId);
                if (nextNode != null)
                {
                    PresentNode(state, nextNode, onDone);
                    return;
                }
            }

            onDone?.Invoke();
        }

        public RandomEventData RollDailyRandomEvent(GameState state)
        {
            if (state == null || Database == null || state.day < 2 || state.day >= GameConfig.CampaignDays)
                return null;
            if (state.story.lastRandomEventDay == state.day)
                return null;

            int eco = EcoPopulationManager.CalculateEcoPercent(state);
            var candidates = Database.randomEvents.FindAll(e => state.day >= e.minDay && state.day <= e.maxDay && e.eventId != state.story.lastRandomEventId
                                                                && eco >= e.minEcoPercent && state.suspicion >= e.minSuspicion);
            if (candidates.Count == 0) return null;

            var picked = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            state.story.lastRandomEventId = picked.eventId;
            state.story.lastRandomEventDay = state.day;
            return picked;
        }
    }
}
