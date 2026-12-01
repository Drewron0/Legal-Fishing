// Handles TPI Official Market (+25% Ecolabel), Black Market (Dermaga Tikus), Fuel (-30% Subsidy),
// Shop purchases, Darma Debt, Daily Upkeep vs Emergency Rest, and Harbor Helper.
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public static class EconomyManager
    {
        public static bool IsCrisisDay(int day) => day >= GameConfig.CrisisStartDay && day <= GameConfig.CrisisEndDay;

        public static bool HasEcolabelBonus(GameState state)
        {
            if (state == null) return false;
            bool hasActiveViolation = false;
            foreach (var m in state.maps)
                if (m.violationPoints > 0 || state.day < m.closedUntilDay) hasActiveViolation = true;

            return state.reputation >= GameConfig.EcolabelReputationThreshold && !hasActiveViolation;
        }

        public static bool HasFuelSubsidy(GameState state)
        {
            return state != null && (HasEcolabelBonus(state) || state.HasFlag("got_fuel_subsidy"));
        }

        public static int GetCurrentFuelPrice(GameState state)
        {
            int basePrice = (state != null && IsCrisisDay(state.day)) ? GameConfig.FuelPriceCrisis : GameConfig.FuelPriceNormal;
            if (HasFuelSubsidy(state))
                return Mathf.RoundToInt(basePrice * (1f - GameConfig.EcolabelFuelDiscountRate));
            return basePrice;
        }

        public static int GetCurrentDailyUpkeep(GameState state)
        {
            return (state != null && IsCrisisDay(state.day)) ? GameConfig.DailyUpkeepCrisis : GameConfig.DailyUpkeepNormal;
        }

        public static int GetMaxStorage(GameState state)
        {
            return state != null && state.HasUpgrade("upg_cooler_large") ? GameConfig.LargeCoolerStorage : GameConfig.BaseStorage;
        }

        public static int GetLegalTpiPrice(GameState state, FishItem fish)
        {
            if (fish == null || fish.status != FishLegalStatus.LegalSize) return 0;
            float mult = 1f;
            if (fish.isGradeA) mult += 0.15f;
            if (HasEcolabelBonus(state)) mult += GameConfig.EcolabelPriceBonusRate;
            if (state != null && state.bonusDemandSpeciesId == fish.speciesId)
                mult += (state.bonusDemandMultiplier - 1f);
            return Mathf.RoundToInt(fish.basePrice * mult);
        }

        public static int GetBlackMarketPrice(FishItem fish)
        {
            if (fish == null) return 0;
            var def = GameDatabase.GetSpecies(fish.speciesId);
            if (def != null && def.blackMarketPrice > 0) return def.blackMarketPrice;
            return Mathf.RoundToInt(fish.basePrice * GameConfig.BlackMarketFishRate);
        }

        public static int SellAllLegalAtTpi(GameState state)
        {
            if (state == null) return 0;
            int total = 0;
            int count = 0;

            for (int i = state.storage.Count - 1; i >= 0; i--)
            {
                var fish = state.storage[i];
                if (fish.status != FishLegalStatus.LegalSize) continue;
                total += GetLegalTpiPrice(state, fish);
                count++;
                state.storage.RemoveAt(i);
            }

            if (total > 0)
            {
                state.money += total;
                state.dailyLedger.fishSales += total;
                state.reputation = Mathf.Clamp(state.reputation + Mathf.Min(6, count), GameConfig.MinReputation, GameConfig.MaxReputation);
                GameEvents.RaiseSfx(SfxType.Coin);
                GameEvents.RaiseToast($"Terjual {count} ikan legal di TPI: +Rp{total:N0}!", ToastType.Success);
                SaveManager.Save(state);
                GameEvents.RaiseStateChanged();
            }
            return total;
        }

        public static int SellAllAtBlackMarket(GameState state)
        {
            if (state == null || !state.story.blackMarketUnlocked || state.storage.Count == 0) return 0;
            int total = 0;
            int count = state.storage.Count;

            foreach (var fish in state.storage)
                total += GetBlackMarketPrice(fish);

            state.storage.Clear();
            state.money += total;
            state.dailyLedger.blackMarketIncome += total;
            state.suspicion = Mathf.Clamp(state.suspicion + 20, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
            state.reputation = Mathf.Clamp(state.reputation - 10, GameConfig.MinReputation, GameConfig.MaxReputation);

            GameEvents.RaiseSfx(SfxType.Coin);
            GameEvents.RaiseToast($"Transaksi Dermaga Tikus ({count} ikan): +Rp{total:N0} (+20 Kecurigaan).", ToastType.Warn);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return total;
        }

        public static int RepairCost(GameState state) => state.hullDamage * GameConfig.RepairCostPerPercent;

        /// <summary>Repairs the whole hull at the dock workshop (shop, Upgrade Kapal tab).</summary>
        public static bool RepairBoat(GameState state)
        {
            int cost = RepairCost(state);
            if (cost <= 0) return false;
            if (state.money < cost)
            {
                GameEvents.RaiseToast($"Uang kurang untuk memperbaiki kapal (Rp{cost:N0}).", ToastType.Warn);
                return false;
            }
            state.money -= cost;
            state.dailyLedger.itemExpenses += cost;
            state.hullDamage = 0;
            GameEvents.RaiseSfx(SfxType.Purchase);
            GameEvents.RaiseToast($"Kapal diperbaiki di bengkel dermaga (Rp{cost:N0}). Lambung kembali utuh.", ToastType.Success);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return true;
        }

        public static bool BuyFuel(GameState state, int units)
        {
            if (state == null || units <= 0) return false;
            int space = GameConfig.MaxFuel - state.fuel;
            if (space <= 0)
            {
                GameEvents.RaiseToast("Tangki BBM sudah penuh (20/20).", ToastType.Info);
                return false;
            }
            int actual = Mathf.Min(units, space);
            int cost = actual * GetCurrentFuelPrice(state);
            if (state.money < cost)
            {
                GameEvents.RaiseToast($"Uang tidak cukup! Butuh Rp{cost:N0} untuk +{actual} BBM.", ToastType.Danger);
                return false;
            }

            state.money -= cost;
            state.fuel += actual;
            state.dailyLedger.fuelPurchases += cost;
            GameEvents.RaiseSfx(SfxType.Purchase);
            GameEvents.RaiseToast($"Isi +{actual} BBM (-Rp{cost:N0}).", ToastType.Success);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return true;
        }

        public static bool BuyShopItem(GameState state, string itemId)
        {
            var item = GameDatabase.GetShopItem(itemId);
            if (state == null || item == null) return false;

            if (item.isPermanent && (state.HasUpgrade(itemId) || state.HasDecoration(itemId) || (itemId == "cons_guide_kkp" && state.hasPocketGuide)))
            {
                GameEvents.RaiseToast($"Sudah memiliki {item.name}.", ToastType.Info);
                return false;
            }
            if (state.money < item.price)
            {
                GameEvents.RaiseToast($"Uang tidak cukup untuk membeli {item.name}!", ToastType.Danger);
                return false;
            }

            state.money -= item.price;
            state.dailyLedger.itemExpenses += item.price;

            if (item.category == ShopItemCategory.Upgrade)
            {
                state.ownedUpgradeIds.Add(item.id);
                if (item.id == "upg_engine_efficient")
                {
                    var openSea = state.GetMap("open_sea");
                    if (openSea != null) openSea.unlocked = true;
                }
                else if (item.id == "upg_vms_transponder")
                {
                    state.suspicion = Mathf.Clamp(state.suspicion - 15, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
                }
            }
            else if (item.category == ShopItemCategory.Decoration)
            {
                state.ownedDecorationIds.Add(item.id);
            }
            else
            {
                switch (item.id)
                {
                    case "cons_bait_udang": state.baitUdangPacks++; break;
                    case "cons_bait_cumi": state.baitCumiPacks++; break;
                    case "cons_meal_nasi": state.nasiBungkusPacks++; break;
                    case "cons_meal_kotak_kertas": state.bekalKertasPacks++; break;
                    case "cons_ice_block": state.iceBlocks++; break;
                    case "cons_guide_kkp": state.hasPocketGuide = true; break;
                }
            }

            GameEvents.RaiseSfx(SfxType.Purchase);
            GameEvents.RaiseToast($"Membeli {item.name} (-Rp{item.price:N0}).", ToastType.Success);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return true;
        }

        public static bool BuyGear(GameState state, string gearId)
        {
            var gear = GameDatabase.GetGear(gearId);
            if (state == null || gear == null) return false;

            if (gear.requiresBlackMarket && !state.story.blackMarketUnlocked)
            {
                GameEvents.RaiseToast("Alat ini hanya tersedia lewat jalur gelap Juragan Darma!", ToastType.Warn);
                return false;
            }

            if (gear.category == GearCategory.Trap && state.HasGear(gearId) && state.trapsLost == 0)
            {
                GameEvents.RaiseToast("Bubu Lipat sudah dimiliki (2 unit). Pakai lewat tombol Bubu di Terumbu Karang.", ToastType.Info);
                return false;
            }

            if (gear.category != GearCategory.Destructive && gear.category != GearCategory.Trap && state.HasGear(gearId))
            {
                state.equippedGearId = gearId;
                GameEvents.RaiseToast($"Memasang {gear.name}.", ToastType.Info);
                SaveManager.Save(state);
                GameEvents.RaiseStateChanged();
                return true;
            }

            if (state.money < gear.price)
            {
                GameEvents.RaiseToast($"Uang tidak cukup untuk {gear.name}!", ToastType.Danger);
                return false;
            }

            state.money -= gear.price;
            state.dailyLedger.itemExpenses += gear.price;

            if (gear.category == GearCategory.Destructive)
            {
                state.bombPacks++;
            }
            else if (gear.category == GearCategory.Trap)
            {
                // bubu is a separate tool, not equipped like a rod; buying again replaces lost traps
                if (!state.HasGear(gearId)) state.ownedGearIds.Add(gearId);
                state.trapsLost = 0;
                GameEvents.RaiseSfx(SfxType.Purchase);
                GameEvents.RaiseToast($"Membeli {gear.name} (2 unit, -Rp{gear.price:N0}). Pakai lewat tombol Bubu di Terumbu Karang.", ToastType.Success);
                SaveManager.Save(state);
                GameEvents.RaiseStateChanged();
                return true;
            }
            else
            {
                state.ownedGearIds.Add(gearId);
                state.equippedGearId = gearId;
            }

            GameEvents.RaiseSfx(SfxType.Purchase);
            GameEvents.RaiseToast($"Membeli & memasang {gear.name} (-Rp{gear.price:N0}).", ToastType.Success);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return true;
        }

        public static bool PayDarmaDebt(GameState state, int amount)
        {
            if (state == null || state.tengkulakDebt <= 0 || amount <= 0) return false;
            int pay = Mathf.Min(amount, Mathf.Min(state.money, state.tengkulakDebt));
            if (pay <= 0) return false;

            state.money -= pay;
            state.tengkulakDebt -= pay;
            state.dailyLedger.debtPaid += pay;
            GameEvents.RaiseSfx(SfxType.Coin);
            GameEvents.RaiseToast($"Membayar utang Juragan Darma Rp{pay:N0}. Sisa: Rp{state.tengkulakDebt:N0}.", ToastType.Success);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return true;
        }

        public static bool CompleteHarborHelper(GameState state, string taskName)
            => CompleteHarborHelper(state, taskName, GameConfig.HarborHelperReward, 3, 0f, 0, 0);

        /// <summary>One dock job per day. Each job pays differently: money, reputation, hours it takes, bait packs
        /// or cleaned-up trash at the reef.</summary>
        public static bool CompleteHarborHelper(GameState state, string taskName, int pay, int rep, float hours, int baitPacks, int reefTrashRemoved)
        {
            if (state == null || state.money >= GameConfig.HarborHelperThreshold || state.harborHelperUsedToday)
                return false;

            state.money += pay;
            state.harborHelperUsedToday = true;
            state.dailyLedger.docksideIncome += pay;
            state.reputation = Mathf.Clamp(state.reputation + rep, GameConfig.MinReputation, GameConfig.MaxReputation);
            state.hoursWaitedToday += hours;
            state.baitUdangPacks += baitPacks;
            var reef = state.GetMap("coral_reef");
            if (reef != null && reefTrashRemoved > 0) reef.trashCount = Mathf.Max(0, reef.trashCount - reefTrashRemoved);

            GameEvents.RaiseSfx(SfxType.Coin);
            string extra = (rep > 0 ? $", +{rep} Reputasi" : "") + (baitPacks > 0 ? $", +{baitPacks} umpan udang" : "") + (hours > 0f ? $", {hours:0} jam" : "");
            GameEvents.RaiseToast($"{taskName}: +Rp{pay:N0}{extra}.", ToastType.Success);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return true;
        }

        public static List<DailyZoneRecoverySummary> SleepAndAdvanceDay(GameState state, bool allowEmergencyRest)
        {
            if (state == null) return new List<DailyZoneRecoverySummary>();
            int upkeep = GetCurrentDailyUpkeep(state);
            bool usedEmergency = false;

            if (state.money >= upkeep)
            {
                state.money -= upkeep;
                state.dailyLedger.upkeepCost += upkeep;
                state.energy = GameConfig.MaxEnergy;
            }
            else if (allowEmergencyRest)
            {
                usedEmergency = true;
                state.energy = GameConfig.EmergencyRestEnergy;
            }
            else
            {
                return null;
            }

            // Escalate unpaid Day 1 debt to Rp80.000 entering Day 4
            if (state.day == 3 && state.tengkulakDebt > 0 && state.tengkulakDebt < GameConfig.DarmaLoanEscalatedDay4)
                state.tengkulakDebt = GameConfig.DarmaLoanEscalatedDay4;

            state.day += 1;
            state.energyUsedToday = 0;
            state.hoursWaitedToday = 0f;
            state.dryCastStreak = 0;
            state.reefCastsToday = 0;
            state.openSeaCastsToday = 0;
            state.harborHelperUsedToday = false;
            state.iceActiveThisTrip = false;

            var summary = EcoPopulationManager.ProcessNightlyRecovery(state);
            RollDailyMarketDemand(state);

            if (usedEmergency)
                GameEvents.RaiseToast("Emergency Rest: Energi pulih ke 5/10 tanpa biaya.", ToastType.Warn);

            GameEvents.RaiseSfx(SfxType.Sleep);
            GameEvents.RaiseDayAdvanced(state.day);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return summary;
        }

        public static void RollDailyMarketDemand(GameState state)
        {
            if (state == null) return;
            if (state.day == 2)
            {
                state.bonusDemandSpeciesId = "fish_kakap_merah";
                state.bonusDemandMultiplier = 1.20f;
            }
            else if (state.day == 5)
            {
                state.bonusDemandSpeciesId = "fish_tuna_sirip_kuning";
                state.bonusDemandMultiplier = 1.30f;
            }
            else
            {
                state.bonusDemandSpeciesId = "";
                state.bonusDemandMultiplier = 1f;
            }
        }
    }
}
