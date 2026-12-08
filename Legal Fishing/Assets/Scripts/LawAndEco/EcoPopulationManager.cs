// Manages fish population per zone, trash penalties, temporary closures, and overall EcoPercent (0-100).
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public class DailyZoneRecoverySummary
    {
        public string mapId;
        public string mapName;
        public int prevPop;
        public int nextPop;
        public int maxPop;
        public int recoveredDelta;
        public int trashCount;
        public int trashPenalty;
        public int closedUntilDay;
    }

    public static class EcoPopulationManager
    {
        public static int CalculateEcoPercent(GameState state)
        {
            if (state == null || state.maps.Count == 0) return 100;
            float sumRatio = 0f;
            int counted = 0;
            foreach (var m in state.maps)
            {
                var def = GameDatabase.GetMap(m.id);
                if (def == null || def.maxPopulation <= 0) continue;
                if (!def.alwaysInEco && !m.unlocked) continue; // newer seas only count once the player has been there
                sumRatio += Mathf.Clamp01((float)m.population / def.maxPopulation);
                counted++;
            }
            return counted == 0 ? 100 : Mathf.RoundToInt(100f * (sumRatio / counted));
        }

        public static bool IsMapClosed(GameState state, string mapId)
        {
            var m = state?.GetMap(mapId);
            return m != null && state.day < m.closedUntilDay;
        }

        public static void AddMapViolation(GameState state, string mapId, int points, string reason)
        {
            if (state == null || points <= 0) return;
            state.totalViolationPoints += points;

            var m = state.GetMap(mapId);
            var def = GameDatabase.GetMap(mapId);
            if (m == null || def == null) return;

            m.violationPoints += points;
            if (m.violationPoints >= GameConfig.ViolationClosureThreshold && !IsMapClosed(state, mapId))
            {
                m.closedUntilDay = state.day + 2; // Closed for 1 full day (e.g. Day 1 -> closed Day 2 -> reopens Day 3)
                m.closureReason = string.IsNullOrEmpty(reason) ? "Pelanggaran berulang" : reason;
                GameEvents.RaiseToast($"Zona {def.name} ditutup sementara hingga Hari {m.closedUntilDay}: {m.closureReason}", ToastType.Danger);
            }
        }

        public static void ApplyCoralDamage(GameState state, string mapId, int ecoLoss)
        {
            if (state == null || ecoLoss <= 0) return;
            var m = state.GetMap(mapId);
            if (m == null) return;
            m.population = Mathf.Max(0, m.population - ecoLoss);
        }

        public static void ApplyDirectEcoDelta(GameState state, int ecoPercentDelta)
        {
            if (state == null || ecoPercentDelta == 0) return;
            // Convert percent delta roughly into population units across unlocked maps
            int unitDelta = Mathf.RoundToInt(ecoPercentDelta / 5f);
            if (unitDelta == 0) unitDelta = ecoPercentDelta > 0 ? 1 : -1;

            foreach (var m in state.maps)
            {
                var def = GameDatabase.GetMap(m.id);
                if (def == null) continue;
                m.population = Mathf.Clamp(m.population + unitDelta, 0, def.maxPopulation);
            }
        }

        public static void CollectOceanTrash(GameState state, string mapId)
        {
            var m = state?.GetMap(mapId);
            if (m == null || m.trashCount <= 0) return;

            m.trashCount -= 1;
            state.wrappersOnBoat += 1;
            state.dailyLedger.trashCollected += 1;
            state.reputation = Mathf.Clamp(state.reputation + 2, GameConfig.MinReputation, GameConfig.MaxReputation);
            GameEvents.RaiseSfx(SfxType.TrashPickup);
            GameEvents.RaiseToast("Sampah laut dipungut (+2 Reputasi). Buang di tong sampah dermaga!", ToastType.Success);
            GameEvents.RaiseStateChanged();
        }

        public static void DisposeWrappersAtDock(GameState state)
        {
            if (state == null || state.wrappersOnBoat <= 0)
            {
                GameEvents.RaiseToast("Tidak ada sampah/bungkus di perahu.", ToastType.Info);
                return;
            }
            int count = state.wrappersOnBoat;
            state.wrappersOnBoat = 0;
            state.reputation = Mathf.Clamp(state.reputation + count, GameConfig.MinReputation, GameConfig.MaxReputation);
            GameEvents.RaiseSfx(SfxType.Success);
            GameEvents.RaiseToast($"Membuang {count} sampah ke Tong Dermaga secara bersih (+{count} Reputasi)!", ToastType.Success);
            GameEvents.RaiseStateChanged();
        }

        public static List<DailyZoneRecoverySummary> ProcessNightlyRecovery(GameState state)
        {
            var summaries = new List<DailyZoneRecoverySummary>();
            if (state == null) return summaries;

            foreach (var m in state.maps)
            {
                var def = GameDatabase.GetMap(m.id);
                if (def == null) continue;

                int prevPop = m.population;
                int trashPenalty = m.trashCount >= GameConfig.TrashPenaltyThreshold ? GameConfig.TrashRecoveryPenalty : 0;
                int overfishPenalty = m.overfishedToday ? 2 : 0;
                int effectiveRecovery = Mathf.Max(0, def.baseRecovery - trashPenalty - overfishPenalty);

                int cap = def.maxPopulation;
                if (m.id == "coral_reef" && state.day >= GameConfig.ReefDamageShowsDay)
                    cap = Mathf.Max(4, cap - state.coralDamage / 3); // bleaching shows days after the damage
                int nextPop = Mathf.Clamp(prevPop + effectiveRecovery, 0, cap);
                m.population = nextPop;
                m.dailyKeptFish = 0;
                m.overfishedToday = false;

                // Reopen expired closures
                if (m.closedUntilDay > 0 && state.day >= m.closedUntilDay)
                {
                    m.closedUntilDay = 0;
                    m.closureReason = "";
                    m.violationPoints = 0;
                }

                summaries.Add(new DailyZoneRecoverySummary
                {
                    mapId = m.id,
                    mapName = def.name,
                    prevPop = prevPop,
                    nextPop = nextPop,
                    maxPop = def.maxPopulation,
                    recoveredDelta = nextPop - prevPop,
                    trashCount = m.trashCount,
                    trashPenalty = trashPenalty,
                    closedUntilDay = m.closedUntilDay
                });
            }

            return summaries;
        }
    }
}
