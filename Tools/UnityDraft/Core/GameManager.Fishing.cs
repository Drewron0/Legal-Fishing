using UnityEngine;

namespace DermagaLestari
{
    /// <summary>A bite: species & size are rolled BEFORE the minigame so the pull pattern can reveal the species.</summary>
    public class PendingCatch
    {
        public SpeciesDef species;
        public int sizeCm;
        public FishStatus status;
        public bool usedBait, hotspot;
        public string mapId;
    }

    public partial class GameManager
    {
        public PendingCatch Pending { get; private set; }
        public FishItem LastCaught { get; private set; }

        /// <summary>Cast the line. Returns a PendingCatch when a fish bites (start the minigame), else null.</summary>
        public PendingCatch Cast(bool hotspot)
        {
            if (!S.AtSea || Pending != null) return null;
            if (S.energy <= 0) { Toast("Energi 0! Pulang ke dermaga dan tidur.", ToastType.Danger); Play(DermagaLestari.Sfx.Fail); return null; }

            string mapId = S.location;
            var ms = S.Map(mapId); var md = DB.Map(mapId);
            S.energy -= 1; S.energyUsedToday += 1;
            bool usedBait = false;
            if (S.baitActive && S.baitPacks > 0)
            {
                S.baitPacks--; usedBait = true;
                if (S.baitPacks == 0) S.baitActive = false;
            }
            Play(DermagaLestari.Sfx.Cast);
            Changed();

            if (ms.population <= 0) { Toast("Populasi ikan 0! Tidak ada ikan tersisa sampai pemulihan besok.", ToastType.Danger); return null; }

            float encounter = Mathf.Max(0.25f, ms.population / (float)md.maxPopulation) + (hotspot ? 0.25f : 0f);
            if (Rand01() > encounter)
            {
                Toast(ms.population < md.maxPopulation * 0.4f ? "Tidak ada sambaran... populasi ikan rendah membuat ikan sulit ditemukan." : "Tidak ada sambaran. Coba titik riak air!", ToastType.Warn);
                return null;
            }

            // rarity weights (bait & hotspots shift toward valuable fish; never guaranteed)
            float wc = md.wCommon, wm = md.wMedium, wh = md.wHigh, wp = md.wProtected;
            if (usedBait) { wc = Mathf.Max(15, wc - 15); wh += 15; }
            if (hotspot) { wc -= 10; wm += 5; wh += 5; }
            float total = wc + wm + wh + wp, roll = Rand01() * total;
            Rarity r = roll < wp ? Rarity.Protected : roll < wp + wh ? Rarity.High : roll < wp + wh + wm ? Rarity.Medium : Rarity.Common;
            var sp = DB.SpeciesFor(mapId, r);

            // size: healthier stocks have more adult fish; hotspots bias upward
            float health = ms.population / (float)md.maxPopulation;
            float t = Mathf.Clamp01(Rand01() * 0.85f + (hotspot ? 0.2f : 0f) + (health - 0.5f) * 0.25f);
            int size = Mathf.RoundToInt(Mathf.Lerp(sp.sizeMin, sp.sizeMax, t));
            var status = sp.isProtected ? FishStatus.Protected : size < sp.minSize ? FishStatus.TooSmall : FishStatus.Legal;

            Pending = new PendingCatch { species = sp, sizeCm = size, status = status, usedBait = usedBait, hotspot = hotspot, mapId = mapId };
            Play(DermagaLestari.Sfx.Splash);
            return Pending;
        }

        /// <summary>Minigame finished. success=false: fish escaped. cutLine: player deliberately released (protected species).</summary>
        public void ResolveMinigame(bool success, bool cutLine)
        {
            var p = Pending; Pending = null;
            if (p == null) return;
            if (cutLine)
            {
                if (p.species.isProtected)
                {
                    AddReputation(3); S.ledger.protectedReleased++; S.ledger.fishReleased++;
                    Toast($"Kamu memotong tali — {p.species.name} berenang bebas. Insting nelayan yang baik! (+Kepercayaan)", ToastType.Success);
                    Play(DermagaLestari.Sfx.Success);
                }
                else Toast("Tali dipotong. Ikan dilepas.", ToastType.Info);
                Changed();
                return;
            }
            if (!success)
            {
                Toast("Ikan lepas! Tali terlalu kendur atau terlalu tegang.", ToastType.Warn);
                Play(DermagaLestari.Sfx.Fail);
                Changed();
                return;
            }
            LastCaught = new FishItem { uid = System.DateTime.Now.Ticks + RandRange(0, 9999), speciesId = p.species.id, sizeCm = p.sizeCm, status = p.status, mapId = p.mapId };
            RecordFishdex(p.species.id, p.sizeCm, caught: true);
            Play(DermagaLestari.Sfx.Success);
            GameEvents.RaiseFishCaught(LastCaught);
            Changed();
        }

        public void KeepCaught()
        {
            var f = LastCaught; LastCaught = null;
            if (f == null) return;
            var ms = S.Map(f.mapId); var md = DB.Map(f.mapId); var sp = DB.SpeciesById(f.speciesId);
            if (S.storage.Count >= MaxStorage) { Toast("Palka penuh! Ikan terpaksa dilepas.", ToastType.Warn); ReleaseInternal(f, false); return; }

            S.storage.Add(f);
            S.ledger.fishKept++;
            ms.population = Mathf.Max(0, ms.population - (f.status == FishStatus.Protected ? Cfg.ProtectedKeepPopulationHit : 1));
            ms.dailyKeptFish++;
            if (f.status == FishStatus.TooSmall) ms.juvenilesKeptToday++;

            if (ms.dailyKeptFish > md.sustainableLimit && !ms.overfishedToday)
            {
                ms.overfishedToday = true;
                AddViolation(f.mapId, 1, "Melebihi batas tangkap lestari harian");
                AddReputation(-8);
                Play(DermagaLestari.Sfx.Alarm);
                GameEvents.RaiseShake(0.15f, 0.3f);
                Toast($"OVERFISHING! {ms.dailyKeptFish}/{md.sustainableLimit} ikan hari ini. Populasi besok anjlok (+1 Poin Pelanggaran).", ToastType.Danger);
            }
            else if (f.status != FishStatus.Legal)
            {
                AddReputation(f.status == FishStatus.Protected ? -6 : -3);
                Toast($"Menyimpan {sp.name} ({(f.status == FishStatus.Protected ? "DILINDUNGI" : "di bawah ukuran")}). Bisa disita saat inspeksi!", ToastType.Warn);
            }
            else
            {
                Toast($"{sp.name} {f.sizeCm} cm masuk palka.", ToastType.Info);
                if (ms.dailyKeptFish == md.sustainableLimit) Toast("Batas tangkap lestari tercapai. Ikan berikutnya = overfishing.", ToastType.Warn);
            }
            Play(DermagaLestari.Sfx.Coin);
            Changed();
        }

        public void ReleaseCaught()
        {
            var f = LastCaught; LastCaught = null;
            if (f != null) ReleaseInternal(f, true);
        }

        void ReleaseInternal(FishItem f, bool voluntary)
        {
            var sp = DB.SpeciesById(f.speciesId);
            S.ledger.fishReleased++;
            RecordFishdex(f.speciesId, 0, caught: false);
            if (voluntary)
            {
                if (f.status == FishStatus.Protected) { S.ledger.protectedReleased++; AddReputation(4); Toast($"{sp.name} kembali ke laut. Terima kasih menjaga satwa dilindungi!", ToastType.Success); }
                else if (f.status == FishStatus.TooSmall) { AddReputation(2); Toast("Ikan muda dilepas agar sempat bertelur. Populasi terjaga!", ToastType.Success); }
                else Toast($"{sp.name} dilepas. Stok ikan terjaga.", ToastType.Success);
            }
            Play(DermagaLestari.Sfx.Splash);
            Changed();
        }

        void RecordFishdex(string id, int size, bool caught)
        {
            var e = S.fishdex.Find(x => x.speciesId == id);
            if (e == null) { e = new FishdexEntry { speciesId = id }; S.fishdex.Add(e); }
            if (caught) { e.caught++; e.bestSize = Mathf.Max(e.bestSize, size); } else e.released++;
        }

        // ------------------------------------------------------------------ consumables & litter
        public void ToggleBait()
        {
            if (S.baitPacks <= 0) { Toast("Umpan Premium habis. Beli di Toko Pancing.", ToastType.Warn); return; }
            S.baitActive = !S.baitActive;
            Toast(S.baitActive ? "Umpan Premium siap untuk lemparan berikutnya." : "Umpan Premium dinonaktifkan.", ToastType.Info);
            Play(DermagaLestari.Sfx.Click);
            Changed();
        }

        /// <summary>Eat a meal pack. Returns true when a wrapper decision is now required.</summary>
        public bool EatMeal()
        {
            if (S.mealPacks <= 0) { Toast("Tidak punya Nasi Bungkus. Beli di Toko Pancing (Rp3.000).", ToastType.Warn); return false; }
            if (S.energy >= Cfg.MaxEnergyWithMeal) { Toast("Energi sudah maksimum (12).", ToastType.Info); return false; }
            S.mealPacks--;
            S.energy = Mathf.Min(Cfg.MaxEnergyWithMeal, S.energy + 2);
            Play(DermagaLestari.Sfx.Purchase);
            Changed();
            return S.AtSea; // at the dock the wrapper goes straight to the bin
        }

        public void WrapperChoice(bool keepOnBoat)
        {
            if (keepOnBoat)
            {
                S.wrappersOnBoat++;
                Toast("Bungkus disimpan di kapal. Buang di tong sampah dermaga!", ToastType.Success);
                AddReputation(1);
            }
            else
            {
                var ms = S.Map(S.location);
                ms.trashCount++; S.ledger.trashThrown++;
                AddViolation(S.location, 1, "Membuang sampah ke laut");
                AddReputation(-5);
                Play(DermagaLestari.Sfx.Alarm);
                Toast("Sampah dibuang ke laut! (+1 sampah laut, +1 Poin Pelanggaran)", ToastType.Danger);
            }
            Changed();
        }

        public bool CollectSeaTrash()
        {
            if (!S.AtSea) return false;
            var ms = S.Map(S.location);
            if (ms.trashCount <= 0) return false;
            ms.trashCount--; S.wrappersOnBoat++; S.ledger.trashCollected++;
            AddReputation(2);
            Play(DermagaLestari.Sfx.TrashPickup);
            Toast("Sampah laut dipungut! Bawa ke tong sampah dermaga.", ToastType.Success);
            Changed();
            return true;
        }

        public void DisposeWrappers()
        {
            if (S.wrappersOnBoat <= 0) { Toast("Tidak ada sampah di kapal.", ToastType.Info); return; }
            int n = S.wrappersOnBoat; S.wrappersOnBoat = 0;
            AddReputation(Mathf.Min(6, n));
            Play(DermagaLestari.Sfx.TrashPickup);
            Toast($"{n} sampah dibuang dengan benar. Dermaga makin bersih!", ToastType.Success);
            Changed();
        }

        /// <summary>Record evidence of the trawler (story). One per day, costs 1 energy.</summary>
        public bool RecordEvidence()
        {
            if (TrawlerMapToday != S.location) return false;
            if (S.story.lastEvidenceDay == S.day) { Toast("Bukti hari ini sudah direkam.", ToastType.Info); return false; }
            if (S.energy <= 0) { Toast("Energi habis.", ToastType.Danger); return false; }
            S.energy--; S.energyUsedToday++;
            S.story.evidence++; S.story.lastEvidenceDay = S.day;
            AddReputation(3);
            Play(DermagaLestari.Sfx.Camera);
            Toast($"Bukti kapal pukat terekam ({S.story.evidence}/{Cfg.EvidenceNeeded}). Serahkan ke Petugas Rina di TPI.", ToastType.Success);
            Changed();
            return true;
        }
    }
}
