using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public partial class GameManager
    {
        public bool CanAffordSleep => S.money >= Cfg.NormalSleepCost;

        public void Sleep(bool emergency)
        {
            if (S.AtSea) return;
            if (!emergency)
            {
                if (!CanAffordSleep) { Toast("Uang tidak cukup untuk menginap. Pakai Istirahat Darurat.", ToastType.Warn); return; }
                S.money -= Cfg.NormalSleepCost; S.ledger.sleepCost += Cfg.NormalSleepCost;
            }
            Play(DermagaLestari.Sfx.Sleep);
            AdvanceDay(emergency ? Cfg.EmergencyRestEnergy : Cfg.MaxEnergy, emergency);
        }

        void AdvanceDay(int restoredEnergy, bool emergency)
        {
            int finished = S.day;
            var notes = new List<string>();

            // living cost: if the family can't be fed, the shortfall becomes debt with 10% interest
            int living = Cfg.DailyLivingCost;
            if (S.money >= living) { S.money -= living; S.ledger.livingCost += living; }
            else
            {
                int shortfall = living - S.money;
                S.ledger.livingCost += S.money; S.money = 0;
                int added = Mathf.RoundToInt(shortfall * 1.1f);
                S.debt += added;
                notes.Add($"Uang tidak cukup untuk nafkah keluarga: berhutang lagi ke Juragan {DB.FormatMoney(added)} (bunga 10%).");
            }

            var report = new DailyReport { finishedDay = finished, emergency = emergency, ledger = S.ledger };
            report.maps = SimulateEcosystemNight(finished, notes);
            if (S.story.suspicion > 0 && Rand01() < 0.5f) S.story.suspicion--;   // suspicion slowly fades

            S.day++;
            S.energy = restoredEnergy; S.energyUsedToday = 0;
            S.harborHelperUsedToday = false;
            UpdateMapClosures();
            RollMarket();
            S.ledger = new DailyLedger();

            report.notes = notes;
            report.ecoPercent = EcoPercent; report.reputation = S.reputation; report.debt = S.debt; report.money = S.money;
            LastReport = report;
            Changed();
            GameEvents.RaiseDay(S.day);

            bool campaignOver = finished >= Cfg.CampaignDays && !S.story.freePlay && !S.story.endingShown;
            GameEvents.RaiseOpenPanel("report");
            if (campaignOver) Story.QueueEnding();
            else Story.OnDayStart(S.day);
        }

        public void ContinueFreePlay()
        {
            S.story.freePlay = true; S.story.endingShown = true;
            Toast("Mode Bebas: lanjutkan menjaga laut tanpa batas hari.", ToastType.Info);
            Changed();
        }
    }
}
