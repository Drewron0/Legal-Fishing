using UnityEngine;

namespace DermagaLestari
{
    public partial class GameManager
    {
        /// <summary>Validation used by the map-select UI. Returns null when departure is allowed.</summary>
        public string DepartureBlockReason(string mapId)
        {
            var m = DB.Map(mapId); var ms = S.Map(mapId);
            if (mapId == "open_sea" && !S.efficientEngine) return "Terkunci — beli Mesin Hemat BBM (Rp80.000).";
            if (IsMapClosed(mapId)) return $"Ditutup: {ms.closureReason}. Buka lagi Hari {ms.closedUntilDay}.";
            if (IsStormToday && mapId == "open_sea") return "Badai! Laut Lepas terlalu berbahaya hari ini.";
            if (S.energy <= 0) return "Energi habis. Tidur dulu di Penginapan.";
            int need = FuelCost(mapId);
            if (S.fuel < need) return $"BBM kurang {need - S.fuel} (≈{DB.FormatMoney((need - S.fuel) * Cfg.FuelPrice)}). Isi di SPBUN.";
            return null;
        }

        public bool Depart(string mapId)
        {
            var reason = DepartureBlockReason(mapId);
            if (reason != null) { Toast(reason, ToastType.Danger); Play(DermagaLestari.Sfx.Fail); return false; }
            int cost = FuelCost(mapId);
            S.fuel -= cost;                    // full round trip charged once on departure
            S.location = mapId;
            Changed();
            Play(DermagaLestari.Sfx.Engine);
            Toast($"Berangkat ke {DB.Map(mapId).name}. BBM -{cost} (pulang-pergi).", ToastType.Success);
            LoadSceneFor(mapId);
            return true;
        }

        public void ReturnToDock()
        {
            if (!S.AtSea) return;
            string prev = S.location;
            var ms = S.Map(prev); var md = DB.Map(prev);
            int illegal = S.storage.FindAll(f => f.status != FishStatus.Legal).Count;

            if (illegal > 0)
            {
                // Enforcement is NOT omniscient: inspection is a chance (higher when suspicious, lower when trusted)
                float chance = 0.55f + 0.12f * S.story.suspicion - (S.reputation >= Cfg.EcolabelReputation ? 0.15f : 0f);
                if (S.story.freePlay == false && S.day >= Cfg.MeetingDay && S.story.trawlerBanned) chance += 0.15f; // patrols stepped up
                if (Rand01() < Mathf.Clamp(chance, 0.2f, 0.95f)) Confiscate(prev);
                else
                {
                    Toast("Petugas PSDKP sedang patroli di tempat lain... palkamu tidak diperiksa. Ikan ilegal masih di palka.", ToastType.Warn);
                    S.story.suspicion += 1;
                }
            }
            else if (ms.overfishedToday)
                Toast($"Peringatan: {md.name} overfishing hari ini ({ms.dailyKeptFish}/{md.sustainableLimit}). Pemulihan besok berkurang.", ToastType.Warn);
            else
                Toast("Kembali dengan selamat ke Dermaga.", ToastType.Info);

            S.location = "dock";
            S.baitActive = false;
            Changed();
            Play(DermagaLestari.Sfx.Engine);
            LoadSceneFor("dock");
        }

        void Confiscate(string mapId)
        {
            int fine = 0, count = 0;
            S.storage.RemoveAll(f =>
            {
                if (f.status == FishStatus.Legal) return false;
                count++;
                if (f.status == FishStatus.Protected) { fine += Cfg.ProtectedFine; AddViolation(f.mapId ?? mapId, 2, "Menyimpan satwa dilindungi"); }
                else { fine += Cfg.UndersizedFine; AddViolation(f.mapId ?? mapId, 1, "Menyimpan ikan di bawah ukuran"); }
                return true;
            });
            S.money = Mathf.Max(0, S.money - fine);
            S.ledger.fines += fine;
            AddReputation(-10);
            Play(DermagaLestari.Sfx.Alarm); Play(DermagaLestari.Sfx.Whistle);
            GameEvents.RaiseShake(0.25f, 0.4f);
            Toast($"Inspeksi PSDKP! {count} ikan ilegal disita. Denda {DB.FormatMoney(fine)}.", ToastType.Danger);
        }
    }
}
