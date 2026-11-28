using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public partial class GameManager
    {
        // ------------------------------------------------------------------ TPI market (supply & demand)
        void RollMarket()
        {
            S.marketMultipliers.Clear();
            var candidates = new List<string>();
            for (int i = 0; i < DB.Species.Count; i++)
            {
                S.marketMultipliers.Add(0.85f + Rand01() * 0.35f);
                if (!DB.Species[i].isProtected) candidates.Add(DB.Species[i].id);
            }
            S.exportDemandSpecies = candidates[RandRange(0, candidates.Count - 1)];
        }

        public float MarketMultiplier(string speciesId)
        {
            int i = DB.Species.FindIndex(s => s.id == speciesId);
            float m = (i >= 0 && i < S.marketMultipliers.Count) ? S.marketMultipliers[i] : 1f;
            if (speciesId == S.exportDemandSpecies) m *= 1.35f;
            return m;
        }

        public bool HasEcolabel => S.reputation >= Cfg.EcolabelReputation;

        public int PriceAtTPI(FishItem f)
        {
            var sp = DB.SpeciesById(f.speciesId);
            if (sp == null || f.status != FishStatus.Legal) return 0;
            float sizeFactor = 0.85f + 0.35f * Mathf.InverseLerp(sp.minSize, sp.sizeMax, f.sizeCm);
            float p = sp.price * sizeFactor * MarketMultiplier(sp.id) * (HasEcolabel ? 1.1f : 1f);
            return Mathf.RoundToInt(p / 100f) * 100;
        }

        public int PriceAtJuragan(FishItem f)
        {
            var sp = DB.SpeciesById(f.speciesId);
            switch (f.status)
            {
                case FishStatus.Protected: return Cfg.BlackMarketProtectedPrice;
                case FishStatus.TooSmall: return Mathf.RoundToInt(sp.price * Cfg.BlackMarketUndersizedRate / 100f) * 100;
                default: return Mathf.RoundToInt(sp.price * Cfg.BlackMarketLegalRate / 100f) * 100;
            }
        }

        /// <summary>Sell legal fish at TPI. uids == null sells all legal fish.</summary>
        public int SellAtTPI(ICollection<long> uids)
        {
            int revenue = 0, count = 0;
            S.storage.RemoveAll(f =>
            {
                if (f.status != FishStatus.Legal) return false;
                if (uids != null && !uids.Contains(f.uid)) return false;
                revenue += PriceAtTPI(f); count++;
                return true;
            });
            if (count == 0) { Toast("Tidak ada ikan legal yang dipilih.", ToastType.Info); return 0; }
            S.money += revenue; S.ledger.fishSales += revenue;
            AddReputation(1);
            Play(DermagaLestari.Sfx.Coin);
            GameEvents.RaiseVfx(Vfx.CoinBurst, Vector3.zero);
            Toast($"Terjual {count} ikan legal di TPI: {DB.FormatSigned(revenue)}{(HasEcolabel ? " (bonus ekolabel)" : "")}", ToastType.Success);
            Changed();
            return revenue;
        }

        /// <summary>Juragan Bonar buys EVERYTHING, no questions asked. Tempting... and harmful.</summary>
        public int SellToJuragan()
        {
            if (S.storage.Count == 0) { Toast("Palka kosong.", ToastType.Info); return 0; }
            int revenue = 0, illegal = 0;
            foreach (var f in S.storage) { revenue += PriceAtJuragan(f); if (f.status != FishStatus.Legal) illegal++; }
            S.storage.Clear();
            S.money += revenue; S.ledger.blackMarketIncome += revenue;
            S.story.blackMarketSales++;
            if (illegal > 0) { S.story.suspicion += illegal; AddReputation(-4 * illegal); }
            else AddReputation(-2);
            Play(DermagaLestari.Sfx.Coin);

            if (illegal > 0 && Rand01() < 0.12f * S.story.suspicion)
            {
                S.money = Mathf.Max(0, S.money - Cfg.BlackMarketCatchFine);
                S.ledger.fines += Cfg.BlackMarketCatchFine;
                S.totalViolations++;
                AddReputation(-10);
                Play(DermagaLestari.Sfx.Alarm);
                Toast($"Transaksi gelap terbongkar oleh warga! Denda {DB.FormatMoney(Cfg.BlackMarketCatchFine)}.", ToastType.Danger);
            }
            else Toast($"Juragan membayar {DB.FormatMoney(revenue)} tanpa pemeriksaan... ({illegal} ikan ilegal)", illegal > 0 ? ToastType.Warn : ToastType.Info);
            Changed();
            return revenue;
        }

        // ------------------------------------------------------------------ shop & fuel
        public void BuyFuel(int units)
        {
            int space = Cfg.MaxFuel - S.fuel;
            if (space <= 0) { Toast("Tangki BBM penuh (20/20).", ToastType.Info); return; }
            int u = Mathf.Min(units, space), cost = u * Cfg.FuelPrice;
            if (S.money < cost) { Toast($"Uang kurang! Butuh {DB.FormatMoney(cost)} untuk {u} BBM.", ToastType.Danger); Play(DermagaLestari.Sfx.Fail); return; }
            S.money -= cost; S.fuel += u; S.ledger.fuelPurchases += cost;
            Play(DermagaLestari.Sfx.Purchase);
            Toast($"BBM +{u} ({DB.FormatSigned(-cost)})", ToastType.Success);
            Changed();
        }

        public bool Owns(string itemId)
        {
            switch (itemId)
            {
                case "pro_rod": return S.proRod;
                case "large_cooler": return S.largeCooler;
                case "efficient_engine": return S.efficientEngine;
                case "pocket_guide": return S.pocketGuide;
                default: return false;
            }
        }

        public void BuyItem(string itemId)
        {
            var it = DB.Item(itemId);
            if (it == null) return;
            if (it.permanent && Owns(itemId)) { Toast("Sudah dimiliki.", ToastType.Info); return; }
            if (S.money < it.price) { Toast($"Uang tidak cukup untuk {it.name}!", ToastType.Danger); Play(DermagaLestari.Sfx.Fail); return; }
            S.money -= it.price; S.ledger.itemExpenses += it.price;
            switch (itemId)
            {
                case "pro_rod": S.proRod = true; break;
                case "large_cooler": S.largeCooler = true; break;
                case "efficient_engine": S.efficientEngine = true; S.Map("open_sea").unlocked = true; break;
                case "pocket_guide": S.pocketGuide = true; break;
                case "premium_bait": S.baitPacks++; break;
                case "meal_pack": S.mealPacks++; break;
            }
            Play(DermagaLestari.Sfx.Purchase);
            Toast($"Membeli {it.name} ({DB.FormatSigned(-it.price)})", ToastType.Success);
            Changed();
        }

        // ------------------------------------------------------------------ harbor helper & debt
        public bool HarborHelperAvailable => S.money < Cfg.HarborHelperThreshold && !S.harborHelperUsedToday && !S.AtSea;

        public void DoHarborHelper(string task)
        {
            if (!HarborHelperAvailable) return;
            S.money += Cfg.HarborHelperReward; S.harborHelperUsedToday = true;
            S.ledger.docksideIncome += Cfg.HarborHelperReward;
            S.energy = Mathf.Max(0, S.energy - 2); S.energyUsedToday += 2;
            Play(DermagaLestari.Sfx.Coin);
            Toast($"Kerja serabutan ({task}): {DB.FormatSigned(Cfg.HarborHelperReward)}, Energi -2.", ToastType.Success);
            Changed();
        }

        public void PayDebt(int amount)
        {
            if (S.debt <= 0) { Toast("Hutang sudah lunas!", ToastType.Info); return; }
            int pay = Mathf.Min(amount, S.debt, S.money);
            if (pay <= 0) { Toast("Uang tidak cukup untuk mencicil.", ToastType.Danger); Play(DermagaLestari.Sfx.Fail); return; }
            S.money -= pay; S.debt -= pay; S.ledger.debtPaid += pay;
            Play(DermagaLestari.Sfx.Coin);
            Toast(S.debt <= 0 ? "HUTANG LUNAS! Kapal resmi milikmu." : $"Cicilan {DB.FormatMoney(pay)} dibayar. Sisa hutang {DB.FormatMoney(S.debt)}.", ToastType.Success);
            Changed();
        }
    }
}
