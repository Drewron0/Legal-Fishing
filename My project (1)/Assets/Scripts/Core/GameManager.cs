// Pure C# GameManager orchestrating GameState, Travel, Catch Resolution, Violations, Day Cycle & Story.
// Scene-agnostic: uses GameEvents and callbacks so Scene/UI scripts can bind via ASSET_CONTRACT.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; }
        public StoryManager Story { get; private set; }
        public FishingSession ActiveFishing { get; private set; }

        readonly System.Random rng = new System.Random();

        public static GameManager Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[GameManager]");
            DontDestroyOnLoad(go);
            return go.AddComponent<GameManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            State = SaveManager.LoadOrCreate();
            Story = new StoryManager();
            ActiveFishing = new FishingSession();
            EconomyManager.RollDailyMarketDemand(State);
        }

        public void StartNewGame()
        {
            SaveManager.DeleteSave();
            State = GameState.CreateNew();
            EconomyManager.RollDailyMarketDemand(State);
            SaveManager.Save(State);
            GameEvents.RaiseLocationChanged("dock");
            GameEvents.RaiseStateChanged();
            Story.TryTriggerStory(State, "OnMorningDock");
        }

        // ------------------------------------------------------------------ Travel & Dock Inspection
        public int GetMapFuelCost(string mapId)
        {
            var def = GameDatabase.GetMap(mapId);
            if (def == null) return 0;
            return State.HasUpgrade("upg_engine_efficient") ? def.fuelCostUpgraded : def.fuelCostBase;
        }

        public bool TryDepartToMap(string mapId, Action<string> sceneLoader = null)
        {
            var mapDef = GameDatabase.GetMap(mapId);
            var mapState = State.GetMap(mapId);
            if (mapDef == null || mapState == null) return false;

            bool canOpenSeaByCoop = State.day >= 5 && State.reputation >= 50;
            if (mapId == "open_sea" && !State.HasUpgrade("upg_engine_efficient") && !canOpenSeaByCoop)
            {
                GameEvents.RaiseToast("Laut Lepas terkunci! Beli Mesin Hemat (Rp80.000) atau capai Reputasi >= 50 di Hari 5.", ToastType.Warn);
                return false;
            }

            if (EcoPopulationManager.IsMapClosed(State, mapId))
            {
                GameEvents.RaiseToast($"Zona {mapDef.name} ditutup hingga Hari {mapState.closedUntilDay} ({mapState.closureReason}).", ToastType.Danger);
                return false;
            }

            int reqFuel = GetMapFuelCost(mapId);
            if (State.fuel < reqFuel)
            {
                int shortage = reqFuel - State.fuel;
                GameEvents.RaiseToast($"BBM tidak cukup! Kurang {shortage} unit.", ToastType.Danger);
                return false;
            }

            State.fuel -= reqFuel;
            State.currentLocation = mapId;
            SaveManager.Save(State);
            GameEvents.RaiseSfx(SfxType.Engine);
            GameEvents.RaiseLocationChanged(mapId);
            GameEvents.RaiseStateChanged();
            string hint = State.day == 1 ? " (Tip: Kemudikan kapal pakai WASD ke gerombolan ikan!)" : "";
            GameEvents.RaiseToast($"Berlayar ke {mapDef.name} (-{reqFuel} BBM pulang-pergi).{hint}", ToastType.Success);
            sceneLoader?.Invoke(mapDef.sceneName);
            return true;
        }

        public DockInspectionReport ReturnToDock(Action<string> sceneLoader = null)
        {
            if (State.currentLocation == "dock") return null;

            string prevMap = State.currentLocation;
            var report = FishingLawValidator.EvaluateDockInspection(State, prevMap);

            if (report.totalFine > 0 || report.violationPointsAdded > 0)
            {
                State.money = Mathf.Max(0, State.money - report.totalFine);
                State.dailyLedger.fines += report.totalFine;
                State.suspicion = Mathf.Clamp(State.suspicion + report.suspicionAdded, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
                State.reputation = Mathf.Clamp(State.reputation - (report.violationPointsAdded * 5), GameConfig.MinReputation, GameConfig.MaxReputation);
                EcoPopulationManager.AddMapViolation(State, prevMap, report.violationPointsAdded, "Inspeksi TPI / Dermaga");

                GameEvents.RaiseSfx(SfxType.Alarm);
                GameEvents.RaiseToast($"Inspeksi Dermaga: {report.confiscatedCount} sitaan, denda Rp{report.totalFine:N0}!", ToastType.Danger);
            }
            else
            {
                GameEvents.RaiseToast("Kembali ke Dermaga dengan aman.", ToastType.Info);
            }

            State.currentLocation = "dock";
            State.activeBaitId = "";
            SaveManager.Save(State);
            GameEvents.RaiseLocationChanged("dock");
            GameEvents.RaiseStateChanged();
            sceneLoader?.Invoke("DockScene");

            Story.TryTriggerStory(State, "OnReturnToDock");
            return report;
        }

        // ------------------------------------------------------------------ Fishing & Catch Resolution
        public bool TryStartCast(bool isPatrolNearby, string preferredSpeciesId = "")
        {
            if (!State.IsAtSea) return false;
            var mapState = State.GetMap(State.currentLocation);
            var mapDef = GameDatabase.GetMap(State.currentLocation);
            var gear = GameDatabase.GetGear(State.equippedGearId);
            if (mapState == null || mapDef == null || gear == null) return false;

            if (gear.category == GearCategory.Destructive && State.bombPacks <= 0)
            {
                GameEvents.RaiseToast("Paket Bom Ikan habis!", ToastType.Warn);
                return false;
            }

            if (State.energy < gear.energyCost)
            {
                GameEvents.RaiseToast("Energi habis! Makan bekal atau kembali ke Dermaga untuk istirahat.", ToastType.Danger);
                return false;
            }

            if (mapState.population <= 0)
            {
                GameEvents.RaiseToast("Populasi ikan di zona ini habis (0)! Tunggu pemulihan besok.", ToastType.Danger);
                return false;
            }

            State.energy -= gear.energyCost;
            State.energyUsedToday += gear.energyCost;

            if (State.currentLocation == "coral_reef") State.reefCastsToday++;
            else if (State.currentLocation == "open_sea") State.openSeaCastsToday++;

            // Trigger scripted story beats on specific casts before rolling catch
            if (State.day == 3 && State.currentLocation == "coral_reef" && State.reefCastsToday == 3)
            {
                if (Story.TryTriggerStory(State, "OnThirdCastCoralReef"))
                {
                    GameEvents.RaiseSfx(SfxType.Explosion);
                    GameEvents.RaiseCameraShake(0.45f, 0.45f);
                    var trawler = GameObject.Find("World/Boats/Trawler_Pukat");
                    if (trawler != null) GameEvents.RaiseVfx(VfxType.Explosion, trawler.transform.position);
                    SaveManager.Save(State);
                    GameEvents.RaiseStateChanged();
                    return true;
                }
            }
            else if (State.day == 5 && State.currentLocation == "open_sea" && State.openSeaCastsToday == 2)
            {
                if (Story.TryTriggerStory(State, "OnSecondCastOpenSea"))
                {
                    SaveManager.Save(State);
                    GameEvents.RaiseStateChanged();
                    return true;
                }
            }

            // Consume bait if armed
            string usedBait = "";
            if (!string.IsNullOrEmpty(State.activeBaitId))
            {
                if (State.activeBaitId == "cons_bait_udang" && State.baitUdangPacks > 0)
                {
                    State.baitUdangPacks--;
                    usedBait = State.activeBaitId;
                    if (State.baitUdangPacks == 0) State.activeBaitId = "";
                }
                else if (State.activeBaitId == "cons_bait_cumi" && State.baitCumiPacks > 0)
                {
                    State.baitCumiPacks--;
                    usedBait = State.activeBaitId;
                    if (State.baitCumiPacks == 0) State.activeBaitId = "";
                }
            }

            // Evaluate Illegal Gear Usage immediately (Bomb / Fine Net)
            if (gear.legalClass == GearLegalClass.IllegalDestructive)
            {
                if (gear.category == GearCategory.Destructive)
                {
                    State.bombPacks--;
                    GameEvents.RaiseSfx(SfxType.Explosion);
                    GameEvents.RaiseCameraShake(0.45f, 0.4f);
                }

                EcoPopulationManager.ApplyCoralDamage(State, State.currentLocation, gear.coralEcoDamagePerUse);
                var gearLaw = FishingLawValidator.EvaluateGearUse(gear, isPatrolNearby);
                if (!gearLaw.isLegal)
                {
                    State.suspicion = Mathf.Clamp(State.suspicion + gearLaw.suspicionGain, 0, 100);
                    if (gearLaw.fineAmount > 0)
                    {
                        State.money = Mathf.Max(0, State.money - gearLaw.fineAmount);
                        State.dailyLedger.fines += gearLaw.fineAmount;
                    }
                    if (gearLaw.violationPoints > 0)
                        EcoPopulationManager.AddMapViolation(State, State.currentLocation, gearLaw.violationPoints, gearLaw.lawReference);

                    GameEvents.RaiseToast(gearLaw.message, isPatrolNearby ? ToastType.Danger : ToastType.Warn);
                    if (isPatrolNearby && gear.category == GearCategory.Destructive)
                        State.story.caughtByPatrolMajor = true;
                }
            }

            // Encounter chance scales with current population ratio
            float popRatio = (float)mapState.population / mapDef.maxPopulation;
            float encounterChance = Mathf.Max(0.30f, popRatio);
            if ((float)rng.NextDouble() > encounterChance)
            {
                GameEvents.RaiseToast("Belum ada ikan menyambar... Populasi rendah membuat ikan sulit dicari.", ToastType.Warn);
                SaveManager.Save(State);
                GameEvents.RaiseStateChanged();
                return false;
            }

            // Pre-roll species + pull personality (habitat-aware if near a visible FishSchool)
            var previewFish = ActiveFishing.PreparePreRolledCatch(State, mapDef, gear, usedBait, rng, preferredSpeciesId);
            SaveManager.Save(State);
            GameEvents.RaiseSfx(SfxType.Cast);
            GameEvents.RaiseStateChanged();
            return previewFish != null;
        }

        public void ResolveCatchDecision(FishItem fish, bool keepFish)
        {
            if (fish == null) return;

            var mapState = State.GetMap(fish.mapId);
            var mapDef = GameDatabase.GetMap(fish.mapId);
            UpdateFishdex(fish, !keepFish);

            if (!keepFish)
            {
                State.dailyLedger.fishReleasedCount++;
                if (fish.status == FishLegalStatus.ProtectedSpecies || fish.status == FishLegalStatus.CitesRestricted)
                {
                    State.dailyLedger.protectedReleasedCount++;
                    State.reputation = Mathf.Clamp(State.reputation + 8, 0, 100);
                    GameEvents.RaiseToast($"Hebat! {fish.speciesName} dilepas dengan aman (+8 Reputasi).", ToastType.Success);
                }
                else if (fish.status == FishLegalStatus.TooSmall)
                {
                    State.reputation = Mathf.Clamp(State.reputation + 3, 0, 100);
                    GameEvents.RaiseToast($"Ikan muda ({fish.sizeCm} cm) dilepas untuk menjaga regenerasi (+3 Reputasi).", ToastType.Success);
                }
                else
                {
                    GameEvents.RaiseToast($"{fish.speciesName} dilepaskan kembali ke laut.", ToastType.Info);
                }

                SaveManager.Save(State);
                GameEvents.RaiseStateChanged();
                return;
            }

            // Action: KEEP
            if (State.storage.Count >= EconomyManager.GetMaxStorage(State))
            {
                GameEvents.RaiseToast("Palka ikan penuh! Ikan terpaksa dilepas kembali.", ToastType.Warn);
                SaveManager.Save(State);
                GameEvents.RaiseStateChanged();
                return;
            }

            var lawResult = FishingLawValidator.EvaluateCatchKeep(GameDatabase.GetSpecies(fish.speciesId), fish.sizeCm, mapState, mapDef);
            State.storage.Add(fish);
            State.dailyLedger.fishKeptCount++;

            if (mapState != null)
            {
                mapState.population = Mathf.Max(0, mapState.population - 1);
                mapState.dailyKeptFish += 1;

                if (mapState.dailyKeptFish > mapDef.sustainableLimit && !mapState.overfishedToday)
                {
                    mapState.overfishedToday = true;
                    EcoPopulationManager.AddMapViolation(State, fish.mapId, 1, "Melampaui kuota PIT harian");
                    GameEvents.RaiseToast($"OVERFISHING! Melebihi kuota PIT {mapDef.name} (+1 Poin Pelanggaran).", ToastType.Danger);
                }
            }

            if (!lawResult.isLegal && lawResult.violationCode != "OVERFISHING_QUOTA")
            {
                State.suspicion = Mathf.Clamp(State.suspicion + lawResult.suspicionGain, 0, 100);
                GameEvents.RaiseToast(lawResult.message + " (Berisiko disita saat inspeksi!)", ToastType.Warn);
            }
            else
            {
                GameEvents.RaiseToast($"Menyimpan {fish.speciesName} ({fish.sizeCm} cm) ke palka.", ToastType.Info);
            }

            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
        }

        // ------------------------------------------------------------------ Meals & Ocean Pollution
        public bool UseMealPack(bool useZeroWasteKertas)
        {
            if (State.energy >= GameConfig.MaxEnergyWithMeal)
            {
                GameEvents.RaiseToast("Energi sudah maksimal (12/12).", ToastType.Info);
                return false;
            }

            if (useZeroWasteKertas)
            {
                if (State.bekalKertasPacks <= 0) return false;
                State.bekalKertasPacks--;
                State.energy = Mathf.Min(GameConfig.MaxEnergyWithMeal, State.energy + 3);
                GameEvents.RaiseToast("Makan Bekal Kertas Zero-Waste: +3 Energi (0 sampah plastik!).", ToastType.Success);
                SaveManager.Save(State);
                GameEvents.RaiseStateChanged();
                return true;
            }
            else
            {
                if (State.nasiBungkusPacks <= 0) return false;
                State.nasiBungkusPacks--;
                State.energy = Mathf.Min(GameConfig.MaxEnergyWithMeal, State.energy + 2);
                SaveManager.Save(State);
                GameEvents.RaiseStateChanged();
                return true; // Caller prompts UI choice: Store Wrapper vs Throw into Ocean
            }
        }

        public void ResolveWrapperChoice(bool storeOnBoat, bool isPatrolNearby)
        {
            if (storeOnBoat)
            {
                State.wrappersOnBoat++;
                GameEvents.RaiseToast("Bungkus disimpan di kapal. Buang di tong sampah dermaga!", ToastType.Success);
            }
            else if (State.IsAtSea)
            {
                var mapState = State.GetMap(State.currentLocation);
                if (mapState != null) mapState.trashCount++;
                State.dailyLedger.trashThrown++;

                var law = FishingLawValidator.EvaluateTrashThrow(isPatrolNearby);
                State.suspicion = Mathf.Clamp(State.suspicion + law.suspicionGain, 0, 100);
                if (law.fineAmount > 0)
                {
                    State.money = Mathf.Max(0, State.money - law.fineAmount);
                    State.dailyLedger.fines += law.fineAmount;
                }
                EcoPopulationManager.AddMapViolation(State, State.currentLocation, law.violationPoints, law.lawReference);
                GameEvents.RaiseToast(law.message, ToastType.Danger);
            }

            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
        }

        // ------------------------------------------------------------------ Day Advance & Ending
        public List<DailyZoneRecoverySummary> EndDayAndSleep(bool allowEmergencyRest)
        {
            int finishedDay = State.day;
            var summary = EconomyManager.SleepAndAdvanceDay(State, allowEmergencyRest);
            if (summary == null) return null;

            State.dailyLedger = new DailyLedger();

            if (finishedDay >= GameConfig.CampaignDays && !State.story.endingShown && !State.story.freePlay)
            {
                var ending = EndingEvaluator.Evaluate(State, Story.Database);
                GameEvents.RaiseEnding(ending);
            }
            else
            {
                bool triggeredStory = Story.TryTriggerStory(State, "OnMorningDock");
                if (!triggeredStory)
                {
                    var rndEvt = Story.RollDailyRandomEvent(State);
                    if (rndEvt != null) GameEvents.RaiseRandomEvent(rndEvt);
                }
            }

            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
            return summary;
        }

        public void ResolveRandomEvent(RandomEventData evt, bool accepted)
        {
            if (evt == null) return;
            if (accepted)
            {
                if (State.energy < evt.energyCost)
                {
                    GameEvents.RaiseToast("Energi tidak cukup untuk aksi event ini!", ToastType.Warn);
                    return;
                }
                if (State.fuel < evt.fuelCost)
                {
                    GameEvents.RaiseToast("BBM tidak cukup untuk membantu!", ToastType.Warn);
                    return;
                }
                State.energy -= evt.energyCost;
                State.fuel -= evt.fuelCost;
                State.money = Mathf.Max(0, State.money + evt.moneyDelta);
                State.reputation = Mathf.Clamp(State.reputation + evt.reputationDelta, GameConfig.MinReputation, GameConfig.MaxReputation);
                State.suspicion = Mathf.Clamp(State.suspicion + evt.suspicionDelta, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
                if (evt.ecoDelta != 0) EcoPopulationManager.ApplyDirectEcoDelta(State, evt.ecoDelta);

                if (evt.eventId == "EVT_PAK_SABAR_SOS") State.baitUdangPacks++;
                if (evt.eventId == "EVT_DOLPHIN_GUIDE") State.dolphinGuideDay = State.day;
                if (evt.eventId == "EVT_FIN_COLLECTOR_OFFER") State.story.storyFlags.Add("took_fin_collector_advance");
                if (evt.eventId == "EVT_EXPORT_DEMAND")
                {
                    State.bonusDemandSpeciesId = "fish_kerapu_macan";
                    State.bonusDemandMultiplier = 1.30f;
                }
                GameEvents.RaiseToast($"Event selesai: {evt.title}", ToastType.Success);
            }
            else if (evt.eventId == "EVT_PAK_SABAR_SOS")
            {
                State.reputation = Mathf.Clamp(State.reputation - 10, GameConfig.MinReputation, GameConfig.MaxReputation);
                GameEvents.RaiseToast("Kamu mengabaikan sinyal SOS Pak Sabar (-10 Reputasi).", ToastType.Warn);
            }
            else if (evt.eventId == "EVT_FIN_COLLECTOR_OFFER")
            {
                State.reputation = Mathf.Clamp(State.reputation + 3, GameConfig.MinReputation, GameConfig.MaxReputation);
                State.suspicion = Mathf.Clamp(State.suspicion - 5, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
                GameEvents.RaiseToast("Kamu menolak tawaran kolektor sirip (+3 Reputasi, -5 Kecurigaan).", ToastType.Success);
            }

            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
        }

        void UpdateFishdex(FishItem fish, bool released)
        {
            var entry = State.fishdex.Find(e => e.speciesId == fish.speciesId);
            if (entry == null)
            {
                entry = new FishdexEntry { speciesId = fish.speciesId };
                State.fishdex.Add(entry);
                GameEvents.RaiseSfx(SfxType.Success);
                GameEvents.RaiseToast($"Spesies baru tercatat di Fishdex: {fish.speciesName} ({State.fishdex.Count}/{GameDatabase.Species.Count})!", ToastType.Success);
            }
            entry.caughtCount++;
            if (released) entry.releasedCount++;
            if (fish.sizeCm > entry.bestSizeCm) entry.bestSizeCm = fish.sizeCm;
        }
    }
}
