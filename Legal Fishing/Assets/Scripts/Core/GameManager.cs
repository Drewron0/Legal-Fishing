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

        /// <summary>Set by tests and QA to force or skip the dock inspection (roll below the chance = inspected).</summary>
        public Func<double> InspectionRoll;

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
            // Older saves could equip the bubu like a rod; it is now a separate tool (Bubu button at sea).
            if (GameDatabase.GetGear(State.equippedGearId)?.category == GearCategory.Trap) State.equippedGearId = "gear_rod_bamboo";
            if (State.traps == null) State.traps = new List<TrapState>();
            if (!State.HasGear("gear_handline")) State.ownedGearIds.Add("gear_handline"); // older saves: every fisher has a handline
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

        /// <summary>Uses one of the armed bait (if any is left) and returns its id; "" when none was used.</summary>
        string TakeActiveBait()
        {
            string id = State.activeBaitId;
            if (string.IsNullOrEmpty(id) || State.GetStock(id) <= 0) return "";
            State.AddStock(id, -1);
            if (State.GetStock(id) == 0) State.activeBaitId = "";
            return id;
        }

        /// <summary>Why this sea cannot be entered yet, or null when it is open (see <see cref="MapDef.lockRule"/>).</summary>
        public string MapLockReason(MapDef def)
        {
            if (def == null || State == null) return null;
            bool engine = State.HasUpgrade("upg_engine_efficient");
            if (def.lockRule == 1 && !engine && !(State.day >= 5 && State.reputation >= 50)) return "Butuh mesin hemat";
            if (def.lockRule == 2)
            {
                if (!engine) return "Butuh mesin hemat";
                if (!State.HasDecoration("dec_lifejacket_kit")) return "Butuh pelampung dan P3K";
            }
            return null;
        }

        public enum BoatHit { Obstacle, Boat, RivalTrap }

        /// <summary>The boat hit something at sea (BoatMovementAndScouting). impact01 = speed at the moment of the hit
        /// (0 crawling .. 1 full throttle). Rocks and boats damage the hull; other people's boats and bubu are compensated.</summary>
        public void RegisterBoatCollision(BoatHit kind, float impact01, string what)
        {
            if (State == null) return;
            impact01 = Mathf.Clamp01(impact01);
            int dmg = 0, pay = 0, rep = 0;
            string msg;
            switch (kind)
            {
                case BoatHit.Boat:
                    dmg = Mathf.RoundToInt(Mathf.Lerp(3f, 10f, impact01));
                    pay = GameConfig.BoatBumpCompensation; rep = 2;
                    msg = $"Menyerempet perahu nelayan lain! Ganti rugi Rp{pay:N0}, lambung rusak {{0}}%.";
                    break;
                case BoatHit.RivalTrap:
                    pay = GameConfig.RivalTrapCompensation; rep = 3;
                    msg = $"Baling-baling merobek bubu milik {what}! Ganti rugi Rp{pay:N0} dan -3 Reputasi.";
                    break;
                default:
                    dmg = Mathf.RoundToInt(Mathf.Lerp(4f, 18f, impact01));
                    msg = impact01 > 0.8f
                        ? "Kecelakaan! Kapal menghantam " + what + " dengan kencang. Lambung rusak {0}%, energi -1."
                        : "Kapal menabrak " + what + ". Lambung rusak {0}%. Perbaiki di Toko dermaga.";
                    if (impact01 > 0.8f) State.energy = Mathf.Max(0, State.energy - 1);
                    break;
            }
            State.hullDamage = Mathf.Clamp(State.hullDamage + dmg, 0, 100);
            if (pay > 0)
            {
                int paid = Mathf.Min(pay, State.money);
                State.money -= paid;
                State.dailyLedger.compensation += paid;
            }
            if (rep > 0) State.reputation = Mathf.Clamp(State.reputation - rep, 0, 100);
            GameEvents.RaiseSfx(SfxType.LineSnap);
            DermagaLestari.World.CameraShake.Shake(0.35f + impact01 * 0.45f, 0.5f);
            GameEvents.RaiseToast(string.Format(msg, State.hullDamage), ToastType.Warn);
            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
        }

        public bool TryDepartToMap(string mapId, Action<string> sceneLoader = null)
        {
            var mapDef = GameDatabase.GetMap(mapId);
            var mapState = State.GetMap(mapId);
            if (mapDef == null || mapState == null) return false;

            string lockWhy = MapLockReason(mapDef);
            if (lockWhy != null)
            {
                GameEvents.RaiseToast(mapDef.lockRule == 2
                    ? $"{mapDef.name} terkunci! Butuh Mesin Hemat (Rp80.000) dan Pelampung & Kotak P3K (Rp15.000): laut dalam jauh dari pantai."
                    : $"{mapDef.name} terkunci! Beli Mesin Hemat (Rp80.000) atau capai Reputasi >= 50 di Hari 5.", ToastType.Warn);
                return false;
            }

            if (State.hullDamage >= GameConfig.HullBlocksDepartAt)
            {
                GameEvents.RaiseToast($"Lambung kapal rusak {State.hullDamage}%. Perbaiki dulu di Toko (tab Upgrade Kapal).", ToastType.Warn);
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
            bool usedIce = !State.iceActiveThisTrip && State.iceBlocks > 0;
            if (usedIce) { State.iceBlocks--; State.iceActiveThisTrip = true; } // one block keeps this whole trip's catch Grade-A
            State.currentLocation = mapId;
            mapState.unlocked = true; // visited: from now on it counts in the Eco percentage
            SaveManager.Save(State);
            GameEvents.RaiseSfx(SfxType.Engine);
            GameEvents.RaiseLocationChanged(mapId);
            GameEvents.RaiseStateChanged();
            string hint = State.day == 1 ? " (Tip: Kemudikan kapal pakai WASD ke gerombolan ikan!)" : "";
            string ice = usedIce ? " Es balok dipasang di palka: tangkapan trip ini Grade-A." : "";
            GameEvents.RaiseToast($"Berlayar ke {mapDef.name} (-{reqFuel} BBM pulang-pergi).{ice}{hint}", ToastType.Success);
            sceneLoader?.Invoke(mapDef.sceneName);
            return true;
        }

        public DockInspectionReport ReturnToDock(Action<string> sceneLoader = null)
        {
            if (State.currentLocation == "dock") return null;

            string prevMap = State.currentLocation;
            double roll = InspectionRoll != null ? InspectionRoll() : rng.NextDouble();
            bool inspected = roll < FishingLawValidator.GetInspectionChance(State);
            var report = inspected ? FishingLawValidator.EvaluateDockInspection(State, prevMap) : new DockInspectionReport();

            if (report.totalFine > 0 || report.violationPointsAdded > 0)
            {
                FishingLawValidator.ApplyDockInspection(State, prevMap, report);

                GameEvents.RaiseSfx(SfxType.Alarm);
                GameEvents.RaiseToast($"Inspeksi Dermaga: {report.confiscatedCount} sitaan, denda Rp{report.totalFine:N0}!", ToastType.Danger);
            }
            else if (!inspected && State.storage.Exists(f => f.status != FishLegalStatus.LegalSize))
            {
                GameEvents.RaiseToast("Lolos razia kali ini. Ikan bermasalah masih di palka.", ToastType.Warn);
            }
            else
            {
                GameEvents.RaiseToast("Kembali ke Dermaga dengan aman.", ToastType.Info);
            }

            State.currentLocation = "dock";
            State.activeBaitId = "";
            State.iceActiveThisTrip = false; // the ice has melted; fish already in the hold keep their grade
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

            float lastCast = GameConfig.LastCastHour(State.day);
            if (State.ClockHour >= lastCast && !State.HasDecoration("dec_nav_lights"))
            {
                GameEvents.RaiseToast(lastCast < GameConfig.NightStartHour
                    ? $"Angin sore kencang: lewat pukul {lastCast:00}:00 tidak aman tanpa Lampu Navigasi (Toko, Upgrade Kapal)."
                    : "Sudah malam. Memancing malam butuh Lampu Navigasi Kapal (Toko, Upgrade Kapal).", ToastType.Warn);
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

            // Consume bait if armed (a bomb needs none)
            bool illegalGear = gear.legalClass == GearLegalClass.IllegalDestructive;
            bool blast = gear.category == GearCategory.Destructive;
            string usedBait = blast ? "" : TakeActiveBait();

            // Evaluate Illegal Gear Usage immediately (Bomb / Fine Net)
            if (illegalGear)
            {
                if (gear.category == GearCategory.Destructive)
                {
                    State.bombPacks--;
                    if (State.bombPacks <= 0) // last pack thrown: back to the gear used before, or the boat could not fish
                        State.equippedGearId = State.HasGear(State.gearBeforeBombId) ? State.gearBeforeBombId : "gear_rod_bamboo";
                    GameEvents.RaiseSfx(SfxType.Explosion);
                    GameEvents.RaiseCameraShake(0.45f, 0.4f);
                }

                var gearLaw = FishingLawValidator.ApplyGearUse(State, gear, State.currentLocation, isPatrolNearby);
                if (!gearLaw.isLegal)
                    GameEvents.RaiseToast(gearLaw.message, isPatrolNearby ? ToastType.Danger : ToastType.Warn);
            }

            // Encounter chance scales with current population ratio
            float popRatio = (float)mapState.population / mapDef.maxPopulation;
            float encounterChance = Mathf.Max(0.30f, popRatio);
            if (!string.IsNullOrEmpty(usedBait)) encounterChance += 0.25f;   // bait brings fish in faster
            encounterChance += 0.25f * State.dryCastStreak;                  // pity: every empty cast raises the next one
            if (State.dryCastStreak >= 2) encounterChance = 1f;              // never three empty casts in a row
            if (!blast && (float)rng.NextDouble() > encounterChance)         // a blast never comes up empty
            {
                State.dryCastStreak++;
                GameEvents.RaiseToast(string.IsNullOrEmpty(usedBait)
                    ? "Belum ada yang menyambar. Pasang Umpan (tombol Umpan) agar ikan lebih cepat datang."
                    : "Belum ada yang menyambar. Ikan mulai mendekat, coba lempar lagi.", ToastType.Warn);
                SaveManager.Save(State);
                GameEvents.RaiseStateChanged();
                return false;
            }
            State.dryCastStreak = 0;

            // Pre-roll species + pull personality (habitat-aware if near a visible FishSchool)
            var previewFish = ActiveFishing.PreparePreRolledCatch(State, mapDef, gear, usedBait, rng, preferredSpeciesId);
            // net and bomb: no fight, no skill, the haul is simply there (that is the temptation)
            if (illegalGear && previewFish != null) ActiveFishing.CompleteInstantly();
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
                if (!fish.illegalCatch) mapState.dailyKeptFish += 1; // an illegal haul is off the books until someone checks

                if (mapState.dailyKeptFish > mapDef.sustainableLimit && !mapState.overfishedToday)
                {
                    mapState.overfishedToday = true;
                    EcoPopulationManager.AddMapViolation(State, fish.mapId, 1, "Melampaui kuota PIT harian");
                    GameEvents.RaiseToast($"Overfishing! Melebihi kuota PIT {mapDef.name} (+1 Poin Pelanggaran).", ToastType.Danger);
                }
            }

            if (!lawResult.isLegal && lawResult.violationCode != "OVERFISHING_QUOTA")
            {
                // nobody saw it yet: the real risk is the inspection at the dock
                State.suspicion = Mathf.Clamp(State.suspicion + lawResult.suspicionGain / 3, 0, 100);
                GameEvents.RaiseToast(lawResult.message + " (Berisiko disita saat inspeksi!)", ToastType.Warn);
            }
            else
            {
                GameEvents.RaiseToast($"Menyimpan {fish.speciesName} ({fish.sizeCm} cm) ke palka.", ToastType.Info);
            }

            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
        }

        // ------------------------------------------------------------------ Bubu Lipat (Docs/08 bagian 5.7)
        public int TrapCapacity => State.HasGear(TrapLogic.GearId) ? Mathf.Max(0, TrapLogic.MaxTraps - State.trapsLost) : 0;
        public bool CanUseTrapsHere => State.HasGear(TrapLogic.GearId) && State.currentLocation == TrapLogic.MapId;

        public TrapState FindOwnTrapNear(Vector3 worldPos, float radius)
        {
            TrapState best = null;
            float bestD = radius;
            foreach (var t in State.traps)
            {
                if (t.mapId != State.currentLocation) continue;
                float d = Vector2.Distance(new Vector2(t.x, t.z), new Vector2(worldPos.x, worldPos.z));
                if (d <= bestD) { bestD = d; best = t; }
            }
            return best;
        }

        public TrapState TryPlaceTrap(Vector3 worldPos, bool tagged, bool isPatrolNearby)
        {
            if (!State.HasGear(TrapLogic.GearId)) { GameEvents.RaiseToast("Belum punya Bubu Lipat. Beli di Toko Pancing.", ToastType.Warn); return null; }
            if (State.currentLocation != TrapLogic.MapId) { GameEvents.RaiseToast("Bubu dipasang di perairan dangkal Terumbu Karang, laut lepas terlalu dalam.", ToastType.Warn); return null; }
            if (State.traps.Count >= TrapCapacity)
            {
                GameEvents.RaiseToast(TrapCapacity == 0 ? "Semua bubu hilang. Beli lagi di Toko Pancing." : "Semua bubu sudah terpasang. Angkat salah satu dulu.", ToastType.Warn);
                return null;
            }
            if (State.energy < TrapLogic.PlaceEnergy) { GameEvents.RaiseToast("Energi habis! Makan bekal atau kembali ke Dermaga.", ToastType.Danger); return null; }
            if (tagged && State.money < TrapLogic.TagCost) { GameEvents.RaiseToast("Uang tidak cukup untuk pelampung bertanda nama.", ToastType.Warn); return null; }

            State.energy -= TrapLogic.PlaceEnergy;
            State.energyUsedToday += TrapLogic.PlaceEnergy;
            if (tagged)
            {
                State.money -= TrapLogic.TagCost;
                State.dailyLedger.itemExpenses += TrapLogic.TagCost;
            }

            string bait = TakeActiveBait();

            var pos2 = new Vector2(worldPos.x, worldPos.z);
            bool onCoral, nearCoral;
            TrapLogic.ClassifySeabed(pos2, out onCoral, out nearCoral);
            var t = new TrapState
            {
                id = "trap_" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                mapId = State.currentLocation,
                x = worldPos.x, z = worldPos.z,
                placedDay = State.day,
                placedHour = TrapLogic.ClockHour(State),
                baitId = bait, tagged = tagged, onCoral = onCoral, nearCoral = nearCoral
            };
            State.traps.Add(t);

            if (onCoral)
            {
                EcoPopulationManager.ApplyCoralDamage(State, State.currentLocation, 2);
                State.reputation = Mathf.Clamp(State.reputation - 3, GameConfig.MinReputation, GameConfig.MaxReputation);
                if (isPatrolNearby) State.suspicion = Mathf.Clamp(State.suspicion + 8, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
                GameEvents.RaiseToast("Bubu menimpa karang hidup! Karang rusak (-Eco, -3 Reputasi). Pasang di pasir atau lamun.", ToastType.Danger);
            }
            else if (nearCoral)
                GameEvents.RaiseToast("Bubu terpasang dekat karang: talinya bisa tersangkut saat diangkat.", ToastType.Warn);
            else
                GameEvents.RaiseToast(string.IsNullOrEmpty(bait) ? "Bubu terpasang di pasir tanpa umpan (hasil kecil)." : "Bubu berumpan terpasang di pasir. Rendam sekitar 8 jam.", ToastType.Success);

            GameEvents.RaiseSfx(SfxType.Splash);
            GameEvents.RaiseVfx(VfxType.Splash, new Vector3(worldPos.x, 0f, worldPos.z));
            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
            return t;
        }

        /// <summary>Starts hauling: pays the energy and rolls the snag. If snagged, the caller asks
        /// "goyang pelan" or "tarik paksa" and then calls FinishTrapHaul; otherwise the haul is finished here.</summary>
        public bool BeginTrapHaul(TrapState t, out bool snagged)
        {
            snagged = false;
            if (t == null || !State.traps.Contains(t)) return false;
            if (State.energy < TrapLogic.HaulEnergy) { GameEvents.RaiseToast("Energi habis untuk mengangkat bubu!", ToastType.Danger); return false; }
            State.energy -= TrapLogic.HaulEnergy;
            State.energyUsedToday += TrapLogic.HaulEnergy;
            snagged = TrapLogic.RollSnag(t, rng);
            if (snagged)
            {
                GameEvents.RaiseSfx(SfxType.LineTension);
                SaveManager.Save(State);
                GameEvents.RaiseStateChanged();
                return true;
            }
            FinishTrapHaul(t, TrapHaulMode.Normal);
            return true;
        }

        public TrapHaulResult FinishTrapHaul(TrapState t, TrapHaulMode mode)
        {
            if (t == null || !State.traps.Contains(t)) return null;
            if (mode == TrapHaulMode.GentleShake)
            {
                int cost = Mathf.Min(State.energy, TrapLogic.ShakeEnergy);
                State.energy -= cost;
                State.energyUsedToday += TrapLogic.ShakeEnergy;
            }

            var res = TrapLogic.ResolveHaul(State, t, mode, rng);
            if (TrapLogic.IsHeavy(res) && TrapWinchHandler != null)
            {
                // a full bubu is too heavy to pull by hand: the HUD runs the derek minigame, then calls back with its quality
                TrapWinchHandler(res, quality => ApplyTrapHaul(t, res, quality));
                return res;
            }
            ApplyTrapHaul(t, res, 1f);
            return res;
        }

        /// <summary>Set by the HUD: shows the derek minigame for a heavy bubu and reports a quality 0..1 (1 = clean winch).</summary>
        public System.Action<TrapHaulResult, System.Action<float>> TrapWinchHandler;

        void ApplyTrapHaul(TrapState t, TrapHaulResult res, float winchQuality)
        {
            if (t == null || !State.traps.Contains(t)) return;
            float drop = TrapLogic.WinchDropChance(winchQuality);
            if (drop > 0f)
                for (int i = res.fish.Count - 1; i >= 0; i--)
                    if (rng.NextDouble() < drop) { res.fish.RemoveAt(i); res.winchLost++; }
            if (res.winchLost > 0) res.notes.Add($"{res.winchLost} ikan lepas saat bubu diderek terlalu kasar.");
            State.traps.Remove(t);
            var mapState = State.GetMap(t.mapId);

            if (res.seized)
            {
                State.trapsLost++;
                State.suspicion = Mathf.Clamp(State.suspicion + 8, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
                State.reputation = Mathf.Clamp(State.reputation - 2, GameConfig.MinReputation, GameConfig.MaxReputation);
            }
            if (res.coralBroken)
            {
                EcoPopulationManager.ApplyCoralDamage(State, t.mapId, 1);
                State.reputation = Mathf.Clamp(State.reputation - 2, GameConfig.MinReputation, GameConfig.MaxReputation);
            }
            if (res.lineBroke || res.lostAsGhost)
            {
                State.trapsLost++;
                if (mapState != null) mapState.population = Mathf.Max(0, mapState.population - 1);
                State.reputation = Mathf.Clamp(State.reputation - 3, GameConfig.MinReputation, GameConfig.MaxReputation);
            }

            bool trapGone = res.seized || res.lineBroke || res.lostAsGhost;
            foreach (var n in res.notes)
                GameEvents.RaiseToast(n, trapGone || res.coralBroken || res.stolenAtNight ? ToastType.Danger : ToastType.Info);

            if (!trapGone)
            {
                GameEvents.RaiseSfx(SfxType.Splash);
                GameEvents.RaiseVfx(VfxType.Splash, new Vector3(t.x, 0f, t.z));
                if (res.stolenAtNight) { } // the theft note above already explained the empty trap
                else if (res.fish.Count == 0 && res.winchLost > 0) { } // the note above says the catch slipped out
                else if (res.fish.Count == 0)
                    GameEvents.RaiseToast($"Bubu kosong setelah {res.soakHours:0} jam. Pasang di hulu arus dari tanda ikan, rendam sekitar 8 jam.", ToastType.Warn);
                else
                    GameEvents.RaiseToast($"Bubu terangkat setelah {res.soakHours:0} jam: {res.fish.Count} tangkapan.", ToastType.Success);
            }

            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
            foreach (var f in res.fish) GameEvents.RaiseFishCaught(f);
        }

        // ------------------------------------------------------------------ Meals & Ocean Pollution
        /// <summary>Eats one meal pack, at sea or at the dock. Energy stays within 10 (the orb showed 12/10 before, tester
        /// 2026-11-30). Returns true only when a plastic wrapper is left at sea and the UI must ask what to do with it.</summary>
        public bool UseMealPack(bool useZeroWasteKertas) => UseMeal(useZeroWasteKertas ? "cons_meal_kotak_kertas" : "cons_meal_nasi");

        /// <summary>Eats one pack of any meal in the shop (its own energy and wrapper come from <see cref="ShopItemDef"/>).</summary>
        public bool UseMeal(string mealId)
        {
            var meal = GameDatabase.GetShopItem(mealId);
            if (meal == null || meal.subtype != "meal") return false;
            if (State.energy >= GameConfig.MaxEnergy)
            {
                GameEvents.RaiseToast($"Energi sudah penuh ({GameConfig.MaxEnergy}/{GameConfig.MaxEnergy}).", ToastType.Info);
                return false;
            }
            if (State.GetStock(mealId) <= 0) { GameEvents.RaiseToast($"{meal.name} habis. Beli di Toko (Makanan).", ToastType.Warn); return false; }

            State.AddStock(mealId, -1);
            State.energy = Mathf.Min(GameConfig.MaxEnergy, State.energy + meal.energy);
            if (!meal.leavesWrapper)
                GameEvents.RaiseToast($"Makan {meal.name}: +{meal.energy} Energi, tanpa sampah plastik.", ToastType.Success);
            else if (!State.IsAtSea)
                GameEvents.RaiseToast($"Makan {meal.name}: +{meal.energy} Energi. Bungkusnya dibuang ke tong sampah dermaga.", ToastType.Success);
            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
            return meal.leavesWrapper && State.IsAtSea; // at sea the UI asks: keep the wrapper on board or throw it into the sea
        }

        /// <summary>Passes time without spending energy (wait for the trap to soak, for night...). A nap at the dock
        /// also gives +1 energy. Cannot go past <see cref="GameConfig.LatestHour"/>.</summary>
        public bool WaitHours(float hours, bool nap)
        {
            float room = GameConfig.LatestHour - State.ClockHour;
            if (room < 0.5f)
            {
                GameEvents.RaiseToast("Sudah larut malam. Pulang dan tidur di Penginapan.", ToastType.Warn);
                return false;
            }
            hours = Mathf.Min(hours, room);
            State.hoursWaitedToday += hours;
            int hourNow = Mathf.FloorToInt(State.ClockHour);
            if (nap && !State.IsAtSea)
            {
                State.energy = Mathf.Min(GameConfig.MaxEnergy, State.energy + 1);
                GameEvents.RaiseToast($"Tidur siang {hours:0} jam: +1 Energi. Sekarang pukul {hourNow:00}:00.", ToastType.Success);
                GameEvents.RaiseSfx(SfxType.Sleep);
            }
            else
                GameEvents.RaiseToast($"Menunggu {hours:0} jam. Sekarang pukul {hourNow:00}:00.", ToastType.Info);
            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
            return true;
        }

        /// <summary>Chooses the bait used by the next casts and bubu ("" = no bait).</summary>
        public bool SetActiveBait(string baitId)
        {
            if (!string.IsNullOrEmpty(baitId))
            {
                int packs = GameDatabase.IsBait(baitId) ? State.GetStock(baitId) : 0;
                if (packs <= 0) { GameEvents.RaiseToast("Umpan itu habis. Beli di Toko (Umpan).", ToastType.Warn); return false; }
            }
            State.activeBaitId = baitId ?? "";
            GameEvents.RaiseToast(string.IsNullOrEmpty(State.activeBaitId) ? "Memancing tanpa umpan."
                : $"Umpan aktif: {GameDatabase.GetShopItem(State.activeBaitId)?.name}.", ToastType.Info);
            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
            return true;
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
                // Days 2-6 always have a morning story scene, so the daily random event must follow it (it used to run
                // only when no scene matched, which made all 8 random events unreachable in a normal campaign).
                bool triggeredStory = Story.TryTriggerStory(State, "OnMorningDock", RaiseDailyRandomEvent);
                if (!triggeredStory) RaiseDailyRandomEvent();
            }

            SaveManager.Save(State);
            GameEvents.RaiseStateChanged();
            return summary;
        }

        void RaiseDailyRandomEvent()
        {
            var rndEvt = Story.RollDailyRandomEvent(State);
            if (rndEvt == null) return;
            SaveManager.Save(State);
            GameEvents.RaiseRandomEvent(rndEvt);
        }

        /// <summary>Applies the player's answer. Returns false when accepting is not possible (not enough energy or
        /// fuel): the event stays open so the player can decline instead (QA 2026-12-04, J3).</summary>
        public bool ResolveRandomEvent(RandomEventData evt, bool accepted)
        {
            if (evt == null) return true;
            if (accepted)
            {
                if (State.energy < evt.energyCost)
                {
                    GameEvents.RaiseToast("Energi tidak cukup untuk aksi event ini!", ToastType.Warn);
                    return false;
                }
                if (State.fuel < evt.fuelCost)
                {
                    GameEvents.RaiseToast("BBM tidak cukup untuk membantu!", ToastType.Warn);
                    return false;
                }
                State.energy -= evt.energyCost;
                State.fuel -= evt.fuelCost;
                State.money = Mathf.Max(0, State.money + evt.moneyDelta);
                State.reputation = Mathf.Clamp(State.reputation + evt.reputationDelta, GameConfig.MinReputation, GameConfig.MaxReputation);
                State.suspicion = Mathf.Clamp(State.suspicion + evt.suspicionDelta, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);
                if (evt.ecoDelta != 0) EcoPopulationManager.ApplyDirectEcoDelta(State, evt.ecoDelta);

                if (evt.eventId == "EVT_PAK_SABAR_SOS") State.baitUdangPacks++;
                if (evt.eventId == "EVT_DOLPHIN_GUIDE") State.dolphinGuideDay = State.day;
                if (evt.eventId == "EVT_FIN_COLLECTOR_OFFER")
                {
                    State.story.storyFlags.Add("took_fin_collector_advance");
                    State.illegalProfit += evt.moneyDelta;
                    State.usedIllegalMethod = true;
                }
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
            return true;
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
