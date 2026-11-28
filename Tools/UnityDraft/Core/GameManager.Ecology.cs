using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public class MapRecovery
    {
        public string mapId, name;
        public int prevPop, nextPop, maxPop, recovered, trashCount;
        public List<string> notes = new List<string>();
    }

    public class DailyReport
    {
        public int finishedDay;
        public bool emergency;
        public DailyLedger ledger;
        public List<MapRecovery> maps = new List<MapRecovery>();
        public List<string> notes = new List<string>();
        public int ecoPercent, reputation, debt, money;
    }

    public partial class GameManager
    {
        public DailyReport LastReport { get; private set; }

        void AddViolation(string mapId, int points, string reason)
        {
            var ms = S.Map(mapId); var md = DB.Map(mapId);
            ms.violationPoints += points;
            S.totalViolations += points;
            if (ms.violationPoints >= Cfg.ViolationClosureThreshold && !IsMapClosed(mapId))
            {
                ms.closedUntilDay = S.day + 2;      // closed for one full day
                ms.closureReason = reason;
                Play(DermagaLestari.Sfx.Alarm);
                Toast($"{md.name} DITUTUP sementara karena {reason}. Buka lagi Hari {ms.closedUntilDay}.", ToastType.Danger);
            }
        }

        void UpdateMapClosures()
        {
            foreach (var ms in S.maps)
                if (ms.closedUntilDay > 0 && S.day >= ms.closedUntilDay)
                { ms.closedUntilDay = 0; ms.closureReason = ""; ms.violationPoints = 0; }
        }

        /// <summary>Night-time ecosystem simulation. Cause -> effect is spelled out in the report (SDG 14.4).</summary>
        List<MapRecovery> SimulateEcosystemNight(int finishedDay, List<string> globalNotes)
        {
            var list = new List<MapRecovery>();
            string trawlerMap = (!S.story.trawlerBanned && DB.TrawlerDays.TryGetValue(finishedDay, out var tm)) ? tm : null;
            foreach (var ms in S.maps)
            {
                var md = DB.Map(ms.id);
                var r = new MapRecovery { mapId = ms.id, name = md.name, prevPop = ms.population, maxPop = md.maxPopulation };
                int rec = md.baseRecovery;
                if (ms.trashCount >= Cfg.TrashPenaltyThreshold) { rec -= Cfg.TrashRecoveryPenalty; r.notes.Add($"Sampah ({ms.trashCount}) mencemari: pemulihan -{Cfg.TrashRecoveryPenalty}"); }
                if (ms.overfishedToday) { rec /= 2; r.notes.Add("Overfishing: induk ikan berkurang, pemulihan dibagi 2"); }
                if (ms.juvenilesKeptToday > 0) { int pen = Mathf.CeilToInt(ms.juvenilesKeptToday / 2f); rec -= pen; r.notes.Add($"{ms.juvenilesKeptToday} ikan muda diambil: regenerasi -{pen}"); }
                if (ms.conservationZone) { rec += Cfg.ConservationRecoveryBonus; r.notes.Add($"Kawasan Konservasi: pemulihan +{Cfg.ConservationRecoveryBonus}"); }
                int pop = ms.population + Mathf.Max(0, rec);
                if (trawlerMap == ms.id)
                {
                    pop -= Cfg.TrawlerReefDamage; ms.trashCount += Cfg.TrawlerTrash;
                    r.notes.Add($"Kapal pukat harimau menyapu dasar laut: populasi -{Cfg.TrawlerReefDamage}, sampah jaring +{Cfg.TrawlerTrash}");
                }
                if (finishedDay % 2 == 0) ms.trashCount += 1;   // currents bring litter from elsewhere
                ms.population = Mathf.Clamp(pop, 0, md.maxPopulation);
                r.nextPop = ms.population; r.recovered = r.nextPop - r.prevPop; r.trashCount = ms.trashCount;
                ms.dailyKeptFish = 0; ms.overfishedToday = false; ms.juvenilesKeptToday = 0;
                list.Add(r);
            }
            return list;
        }
    }
}
