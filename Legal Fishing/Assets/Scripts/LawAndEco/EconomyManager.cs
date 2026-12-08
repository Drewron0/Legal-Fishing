// Handles TPI Official Market (+25% Ecolabel, Grade-S), Black Market (Dermaga Tikus), Fuel (-30% Subsidy),
// Shop purchases, Darma Debt, the nightly survival target (arrears, bailout), the day 7 audit and Harbor Helper.
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    /// <summary>What happens if the player goes to sleep now.</summary>
    public enum SleepOutcome
    {
        Paid,   // the target is covered
        Short,  // allowed once: arrears and a tired morning
        Broke   // second short night in a row: Darma's loan or the boat is seized
    }

    public static class EconomyManager
    {
        public static bool IsCrisisDay(int day) => day >= GameConfig.CrisisStartDay && day <= GameConfig.CrisisEndDay;

        public static bool HasEcolabelBonus(GameState state)
        {
            if (state == null || state.illegalAudited) return false;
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

        public static int GetDailyTarget(int day) =>
            GameConfig.DailyTargets[Mathf.Clamp(day, 1, GameConfig.DailyTargets.Length) - 1];

        /// <summary>Tonight's bill: the day's survival target plus what is still owed from short nights.</summary>
        public static int GetCurrentDailyUpkeep(GameState state)
        {
            if (state == null) return GetDailyTarget(1);
            if (state.story.freePlay) return GameConfig.FreePlayUpkeep;
            return GetDailyTarget(state.day) + state.arrears;
        }

        public static SleepOutcome GetSleepOutcome(GameState state)
        {
            if (state.money >= GetCurrentDailyUpkeep(state)) return SleepOutcome.Paid;
            // the last night and free play never take the boat: there is nothing left to lose it for
            if (state.missedTargetStreak > 0 && state.day < GameConfig.CampaignDays && !state.story.freePlay)
                return SleepOutcome.Broke;
            return SleepOutcome.Short;
        }

        public static int GetBailoutDebt(GameState state) =>
            Mathf.Max(GameConfig.BailoutMinDebt, (GetCurrentDailyUpkeep(state) - state.money) * GameConfig.BailoutDebtMultiplier);

        /// <summary>Darma covers tonight's bill once. The debt is large and the dark route opens.</summary>
        public static bool TakeDarmaBailout(GameState state)
        {
            if (state == null || state.darmaBailoutUsed || GetSleepOutcome(state) != SleepOutcome.Broke) return false;
            int debt = GetBailoutDebt(state);
            state.money = GetCurrentDailyUpkeep(state);
            state.tengkulakDebt += debt;
            state.darmaBailoutUsed = true;
            state.story.blackMarketUnlocked = true;
            state.suspicion = Mathf.Clamp(state.suspicion + 15, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
            state.reputation = Mathf.Clamp(state.reputation - 10, GameConfig.MinReputation, GameConfig.MaxReputation);
            GameEvents.RaiseToast($"Juragan Darma menalangi setoran malam ini. Utangmu bertambah Rp{debt:N0}.", ToastType.Warn);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return true;
        }

        public static int GetMaxStorage(GameState state)
        {
            return state != null && state.HasUpgrade("upg_cooler_large") ? GameConfig.LargeCoolerStorage : GameConfig.BaseStorage;
        }

        public static int GetLegalTpiPrice(GameState state, FishItem fish)
        {
            if (fish == null || fish.status != FishLegalStatus.LegalSize) return 0;
            float mult = 1f;
            if (fish.isGradeA) mult += GameConfig.IcePriceBonus;
            if (fish.isPerfect) mult += GameConfig.PerfectPriceBonus;
            if (HasEcolabelBonus(state)) mult += GameConfig.EcolabelPriceBonusRate;
            if (state != null && state.bonusDemandSpeciesId == fish.speciesId)
                mult += (state.bonusDemandMultiplier - 1f);
            return Mathf.RoundToInt(fish.basePrice * mult);
        }

        /// <summary>Darma's price for a fish TPI refuses (0 for legal fish: sell those at TPI).</summary>
        public static int GetBlackMarketPrice(FishItem fish)
        {
            if (fish == null || fish.status == FishLegalStatus.LegalSize) return 0;
            var def = GameDatabase.GetSpecies(fish.speciesId);
            if (fish.status != FishLegalStatus.TooSmall) return def != null ? def.blackMarketPrice : 0;
            if (def == null || def.rarity == Rarity.Common) return GameConfig.DarmaPriceSmallCommon;
            return def.rarity == Rarity.Medium ? GameConfig.DarmaPriceSmallMedium : GameConfig.DarmaPriceSmallHigh;
        }

        public static bool IsDarmaLayingLow(GameState state) =>
            state != null && state.day >= GameConfig.DarmaLaysLowDay && state.suspicion >= GameConfig.SuspicionAlertThreshold;

        /// <summary>Accepting Darma's standing offer from the sell menu (day 2 on).</summary>
        public static bool OpenDarmaAccess(GameState state)
        {
            if (state == null || state.story.blackMarketUnlocked || state.day < GameConfig.DarmaOpenDay) return false;
            state.story.blackMarketUnlocked = true;
            state.suspicion = Mathf.Clamp(state.suspicion + 10, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
            state.reputation = Mathf.Clamp(state.reputation - 10, GameConfig.MinReputation, GameConfig.MaxReputation);
            GameEvents.RaiseToast("Jalur Juragan Darma terbuka: Dermaga Tikus dan alat terlarang di Toko.", ToastType.Warn);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return true;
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
                if (fish.illegalCatch) state.illegalProfit += GetLegalTpiPrice(state, fish); // the audit traces it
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

        /// <summary>What Darma would pay for the hold right now; his daily order applies.</summary>
        public static int GetBlackMarketQuote(GameState state, out int count)
        {
            count = 0;
            int total = 0;
            for (int i = state.storage.Count - 1; i >= 0 && state.darmaFishSoldToday + count < GameConfig.DarmaDailyFishLimit; i--)
            {
                int price = GetBlackMarketPrice(state.storage[i]);
                if (price <= 0) continue;
                total += price;
                count++;
            }
            return total;
        }

        /// <summary>Darma takes the fish TPI refuses, up to his order for the day. Legal fish stay in the hold.</summary>
        public static int SellAllAtBlackMarket(GameState state)
        {
            if (state == null || !state.story.blackMarketUnlocked) return 0;
            if (IsDarmaLayingLow(state))
            {
                GameEvents.RaiseToast("Darma tiarap: kecurigaan patroli terlalu tinggi. Tidak ada transaksi.", ToastType.Warn);
                return 0;
            }
            int total = 0, count = 0, protectedCount = 0;
            for (int i = state.storage.Count - 1; i >= 0 && state.darmaFishSoldToday < GameConfig.DarmaDailyFishLimit; i--)
            {
                var fish = state.storage[i];
                int price = GetBlackMarketPrice(fish);
                if (price <= 0) continue;
                total += price;
                count++;
                if (fish.status != FishLegalStatus.TooSmall) protectedCount++;
                state.darmaFishSoldToday++;
                state.storage.RemoveAt(i);
            }
            if (count == 0) return 0;

            int sus = GameConfig.DarmaSaleSuspicion + count * GameConfig.DarmaSuspicionPerFish + protectedCount * GameConfig.DarmaSuspicionPerProtected;
            state.money += total;
            state.dailyLedger.blackMarketIncome += total;
            state.illegalProfit += total;
            state.usedIllegalMethod = true;
            state.totalViolationPoints += protectedCount; // on record, nobody has seen it yet
            state.suspicion = Mathf.Clamp(state.suspicion + sus, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
            state.reputation = Mathf.Clamp(state.reputation - GameConfig.DarmaSaleReputationLoss, GameConfig.MinReputation, GameConfig.MaxReputation);

            GameEvents.RaiseSfx(SfxType.Coin);
            GameEvents.RaiseToast($"Dermaga Tikus ({count} ekor): +Rp{total:N0} tunai (+{sus} Kecurigaan).", ToastType.Warn);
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
                if (item.id == "cons_guide_kkp") state.hasPocketGuide = true;
                else state.AddStock(item.id, 1); // bait, meals, ice: every consumable counts in the stock (GameState.GetStock)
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
                if (state.equippedGearId != gearId) // a bomb is armed on purchase like any other gear
                {
                    state.gearBeforeBombId = state.equippedGearId;
                    state.equippedGearId = gearId;
                }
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
            var outcome = GetSleepOutcome(state);
            bool usedEmergency = false;

            if (outcome == SleepOutcome.Paid)
            {
                state.money -= upkeep;
                state.dailyLedger.upkeepCost += upkeep;
                state.energy = GameConfig.MaxEnergy;
                state.arrears = 0;
                state.missedTargetStreak = 0;
            }
            else if (outcome == SleepOutcome.Short && allowEmergencyRest)
            {
                usedEmergency = true;
                int shortfall = upkeep - state.money;
                state.dailyLedger.upkeepCost += state.money;
                state.money = 0;
                state.arrears = state.story.freePlay ? 0 : Mathf.RoundToInt(shortfall * (1f + GameConfig.LateFeeRate));
                state.missedTargetStreak++;
                state.energy = GameConfig.EmergencyRestEnergy;
            }
            else
            {
                return null; // short and not chosen on purpose, or broke: bailout or bankruptcy first
            }

            // Escalate unpaid Day 1 debt entering Day 4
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
            state.darmaFishSoldToday = 0;
            state.hoursSavedToday = 0f;
            state.perfectStreak = 0;
            state.suspicion = Mathf.Max(GameConfig.MinSuspicion, state.suspicion - GameConfig.SuspicionNightDecay);
            if (state.day == GameConfig.AuditDay) RunAudit(state);

            var summary = EcoPopulationManager.ProcessNightlyRecovery(state);
            RollDailyMarketDemand(state);

            if (usedEmergency)
                GameEvents.RaiseToast(state.arrears > 0
                    ? $"Setoran kurang: tunggakan Rp{state.arrears:N0}, tidur tidak nyenyak (Energi {GameConfig.EmergencyRestEnergy}/{GameConfig.MaxEnergy})."
                    : $"Istirahat darurat: Energi {GameConfig.EmergencyRestEnergy}/{GameConfig.MaxEnergy}.", ToastType.Warn);

            GameEvents.RaiseSfx(SfxType.Sleep);
            GameEvents.RaiseDayAdvanced(state.day);
            SaveManager.Save(state);
            GameEvents.RaiseStateChanged();
            return summary;
        }

        /// <summary>Morning of day 7: PSDKP checks the books of anyone who used the dark route. A big fine and no more
        /// Ecolabel; the boat is only taken by the ending rules (violation points, caught bombing, blockade).</summary>
        public static int RunAudit(GameState state)
        {
            if (state == null || state.illegalAudited || (!state.usedIllegalMethod && state.illegalProfit <= 0)) return 0;
            float rate = state.HasFlag("whistleblower_redemption") ? GameConfig.AuditFineRateWhistleblower : GameConfig.AuditFineRate;
            int fine = Mathf.Max(GameConfig.AuditMinFine, Mathf.RoundToInt(state.illegalProfit * rate));
            int paid = Mathf.Min(fine, state.money);
            state.money -= paid;
            state.tengkulakDebt += fine - paid;
            state.dailyLedger.fines += paid;
            state.illegalAudited = true;
            GameEvents.RaiseSfx(SfxType.Alarm);
            GameEvents.RaiseToast($"Audit PSDKP: denda Rp{fine:N0} atas hasil gelap dan Ekolabel dicabut." +
                                  (fine > paid ? $" Sisa Rp{fine - paid:N0} menjadi utang." : ""), ToastType.Danger);
            return fine;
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
