# Dermaga Lestari 3D - Project brief (read this first, ~10 min)

One-file summary of the whole project for a fresh session or a new teammate. Details live in the linked docs -
**grep them by ID instead of reading whole files** (e.g. `fish_kakap_merah`, `DAY3_`, `ENDING_C`, `Pasal 84`).
Last verified against the repo: 2026-11-28.

---

## 1. What & why
- University Computer Graphics project (rubric `Docs/referensi/20261-CG-Penilaian ALP.pdf`, GAME table, **target 85-100**).
  Weights: Understanding of process **30%**, Complexity/quality (3D, mechanics, gameplay, feedback) **30%** ,
  Story-SDG match **20%**, Problem & message **10%**, Presentation **10%**.
- Game: 3D **legal-fishing survival-dilemma simulator**, SDG 14 (targets 14.1, 14.4, 14.b) + real Indonesian fisheries law.
  Player = **Raka**, young fisherman, boat **KM HARAPAN II**, 7 in-game days, 4 endings. Language in-game: Bahasa Indonesia.
- Tech: **Blender 5.2** (editable model sources) -> FBX -> **Unity 6000.6.7f1, URP 17.6 (Forward+)**, Input System only.

## 2. Where things are (repo root `Legal_Fishing/`, GitHub `Drewron0/Legal-Fishing`, branch `main`, Git LFS)
| Path | What |
|---|--- |
| `Docs/desain/rancangan-utama.md` | Design source of truth: official numbers (bagian 3), scope tiers (bagian 4), core loop (bagian 5), rubric strategy (bagian 7) |
| `Docs/desain/cerita-dan-skenario.md` | 7-day story, branches, 4 endings, random events, demo script (bagian 9) |
| `Docs/desain/katalog-item-dan-mekanik.md` | 73 items: gear, species, consumables, upgrades, decor (Tier 1/2) |
| `Docs/referensi/hukum-perikanan.md` | Law per object, min legal sizes, validator logic |
| `Docs/presentasi/alur-demo-dan-tanya-jawab.md` | Demo run-sheet + lecturer Q&A cheat-sheet |
| `Docs/proyek/kolaborasi.md`, `README.md`, `Tools/Export_Clean_Share_Zip.ps1` | Team sharing (Git LFS / clean zip), anti-conflict rules |
| `Docs/teknis/`, `Docs/proyek/`, `Docs/pengujian/` | Tech docs (MCP setup, asset pipeline, asset contract + hooks, scenes/perf, status log, checklist + QA) |
| `Blender/*.blend` | Per-group source files (generated, evidence for rubric) |
| `My project (1)/` | **The Unity project** (folder name kept on purpose - renaming breaks Unity Hub) |
| `.../Assets/Models, Materials, Prefabs, Shaders, Scenes, Scripts/World, Scripts/Editor` | Generated assets, water shader, world services, editor tooling |
| `.../Assets/Scripts/{Core,Data,Fishing,LawAndEco,Narrative,UI,WorldBridge,GameplayEditor}`, `.../Assets/Resources/` | Gameplay, UI, story data, tests |
| `Arsip/UnityDraft/`, `Arsip/UnityStaging/` | Old drafts / pre-integration staging - **archive, not compiled** |
| `My project (1)/Captures/*.png` | Reference screenshots (scene shots, `Verify_*`, `Hook_*`) |

## 3. Collaboration rules
- Coordinate changes in `../pengujian/checklist.md`. Keep world hooks in `../teknis/kontrak-aset.md`.
  The design team maintains the main design, story, item catalogue, fishery law and presentation run-sheet documents.
- Models: edit the source file in `Blender/` and export; **never hand-edit FBX**. Scenes are code: `DLSceneBuilder.cs`
  rebuilds all three scenes from scratch - **hand edits to the 3 scenes are lost**. Gameplay therefore spawns at runtime
  (`GameBootstrap` -> `RuntimeInitializeOnLoadMethod`) and finds scene objects by stable names/markers.
- Git: commit `.meta` with every asset, one person per scene/prefab at a time, save in Unity (Ctrl+S) before committing,
  `git pull` before work. Serialization = Force Text. LFS for fbx/png/blend/pdf. Commit to `main` (team convention so far).
- After any change, add a short entry to `Docs/proyek/riwayat-perubahan.md` (hand-off log) and tick `Docs/pengujian/checklist.md`.

## 4. Game design in one page
**Core loop (one day):** Dock morning (TPI price board, dialogue, Shop/SPBUN purchases, pick zone) -> sail (WASD) to fish schools,
avoid PSDKP patrol radar, pick up trash/ghost nets -> fishing minigame (SPACE in green zone, gold = Grade-A, "Potong Tali" for
protected animals) -> **3D sorting table** with 0-100 cm ruler -> KEEP or RELEASE -> back to dock: TPI inspection & sale (legal) or
Darma's black-market boat at night (illegal) -> Inn: pay upkeep -> daily report, population & eco update, next day's event.

**Zones:** `dock`, `coral_reef` (PIT quota 5 fish/day, pop max 20), `open_sea` (quota 3/day, pop max 15, needs Efficient Engine;
Day-5 loan booster if rep >= 50). Tier 2 (stretch): coastal mangrove zone.

**Official numbers (`GameConfig.cs` = MASTER bagian 3):** money Rp50.000, energy 10/10 (12 with meal), fuel 10/20, fuel Rp1.000
(Day 4-6 crisis Rp1.500; ecolabel/subsidy -30% = Rp700), upkeep Rp15.000 (Rp20.000 Day 4-6), can't pay -> Emergency Rest (energy 5)
, Harbor Helper +Rp12.000 once/day when money < Rp10.000 (anti-softlock), reputation 0-100 start 30, suspicion 0-100 start 0,
>= 60 aggressive patrol, **Ecolabel = rep >= 70 + 0 active violations -> TPI +25%, fuel -30%**, Darma loan Rp50.000 -> owe 60.000
(80.000 if unpaid by Day 4), patrol radar 18 m (x3 for bombs, x0.8 with night paint).

**Law & fines (game scale, real legal basis):**
| Violation | Fine | Points | Suspicion | Basis |
|---|---|---|---|---|
| Keep undersized fish | Rp3.000/fish | +1 | +10 | KKP minimum legal size |
| Keep protected/CITES (Penyu Sisik, Hiu Martil) | Rp15.000 | +2 | +35 | PP 7/1999 (turtle); Permen KP 5/2018 + **CITES II** (hammerhead - export-restricted, not "fully protected") |
| Throw trash at sea (if detected) | Rp2.000 | +1 | +5 | Perpres 83/2018; >= 3 trash in a zone = -2 recovery/day |
| Fine-mesh net (Jaring Mata Rapat) | Rp15.000 | +2 | +25 | **Pasal 85** UU 45/2009, Permen KP 36/2023, Pasal 100B UU 6/2023 (diperingan bagi nelayan kecil) |
| Bomb / potassium | Rp60.000 + confiscate hold | +3 (zone closes) | +50 | **Pasal 84 jo. Pasal 8** UU 45/2009 |
| Missing life jacket (inspection >= Day 3) | Rp5.000 | - | - | safety rule |
Zone with >= 3 points closes for 1 full day (PP 11/2023 PIT). Detection is **not omniscient**: only inside patrol radar or at TPI
inspection - but ecological damage always happens.

**Species (Tier 1 core 8) & min legal size:** Kembung >= 20 cm, Kakap Merah >= 30, Kerapu Macan >= 30, **Penyu Sisik = protected**
(reef), Tongkol >= 28, Tenggiri >= 40, Tuna Sirip Kuning >= 50, **Hiu Martil = CITES II** (open sea). Extra models: Ekor Kuning >= 22,
Cumi (mantle) >= 18, Napoleon, Pari Manta, Lumba-lumba (visual when eco > 75%). Fish models are 1 m nominal -> `scale = sizeCm/100`
(turtle `sizeCm/137`).

**Gear (Tier 1):** legal `gear_rod_bamboo`, `gear_rod_carbon_pro`, `gear_circle_hook_rig`, `gear_bubu_fold`, illegal
`gear_net_fine_illegal` (70% undersized, reef -3/use), `gear_bomb_potas_illegal`. Upgrades: Efficient Engine (opens open sea),
Large Cooler (hold 15), etc. - see KATALOG.

**Characters:** Raka (player), **Pak Haji Sabar** (old fisherman, mentor, white peci), **Inspektur Larasati** (PSDKP officer, hijab,
navy uniform), **Juragan Darma** (loan shark / black-market boss, red batik), **Mbak Sari** (runs TPI, shop & SPBUN). Unity models:
`NPC_Raka/PakSabar/Larasati/Darma/MbakSari` (MASTER bagian 3C still lists legacy ids `NPC_Nelayan/Petugas/Juragan/Ibu` - use the new names).

**Story (4 acts, 7 days; flags in `StoryData.json`, 24 nodes):**
- D1 "Fajar di Dermaga Warisan": rules intro (size, PIT, trash); guaranteed juvenile catch; Darma's offer -> 1A refuse
  (`rejected_darma_day1`), 1B loan (`took_darma_loan`), 1C black market (`black_market_unlocked`).
- D2 "Tekanan Ekonomi": fine-net temptation (if loan/black market) vs Sabar's free bait; 3-4 trash at reef; patrol appears.
- D3 "Tangisan di Terumbu Karang": distant blast + unmarked trawler, entangled hawksbill -> 3A save & report (`saved_hawkbill_turtle`),
  3B hush money (`took_hush_money`), 3C smuggle (`smuggled_turtle`).
- D4 midpoint crisis: fuel Rp1.500; clean record -> subsidy (`got_fuel_subsidy`); debt/low rep -> Darma ultimatum (`darma_ultimatum`);
  cooperative petition (+2 reef recovery/day).
- D5 open sea: tuna export (ecolabel Rp47.500), **hammerhead dilemma** -> 5A release (`released_hammerhead`) / 5B keep (`kept_hammerhead`).
- D6 climax (storm): **A "Operasi Benteng Teluk"** (rep >= 40, clean) - refuse bribe + flare -> `darma_arrested`, or betray
  (`betrayed_reef_day6`, eco -35%); **B "Terpojok di Bawah Radar"** (suspicion >= 50 / debt) - whistleblower (`whistleblower_redemption`)
  or run the blockade (caught -> D, escape -> C).
- D7 audit at the dock; world visuals show the result. Then free play.
**Endings - exact code (`EndingEvaluator.cs`, checked in this order):**
**D** "Besi Berkarat di Dermaga" = `caughtByPatrolMajor` or flag `ran_blockade_day6` or total violation points >= 8 ->
**C** "Laut yang Bisu" = eco < 40% or `betrayed_reef_day6` ->
**A** "Nakhoda Teluk Lestari" = eco >= 70 & rep >= 70 & debt <= 0 & no `smuggled_turtle`/`kept_hammerhead` ->
**B** "Bangkit dari Garis Batas" = everything else (story doc frames it as eco >= 45 redemption; `EndingBEcoThreshold` = 45 exists in config). Random events: 8 designed, 6 in JSON (ghost net, trash wave,
Sabar SOS, restaurant order, surprise inspection, dolphin guides, fin collector, selective-gear training).

## 5. Technical architecture
- **Assemblies:** `DermagaLestari.World` (runtime visuals, refs URP), `DermagaLestari.EditorTools` (Claude's editor tools; can't see
  Assembly-CSharp), Assembly-CSharp (gameplay, namespace `DermagaLestari`), gameplay editor code in `Scripts/GameplayEditor/Editor/`.
- **Gameplay** (pure C# where possible): `GameManager` (state, travel, catch, violations, day cycle, story), `GameState` (JSON save via
  `SaveManager`), `GameConfig` (numbers), `GameDatabase` (maps, species, gear), `GameEvents` bus (`StateChanged, Toast, PlaySfx,
  PlayVfx, CameraShake, FishCaught, LocationChanged, DayAdvanced, DialogueRequested, RandomEventRequested, EndingTriggered`) ,
  `FishingLawValidator`, `EconomyManager`, `EcoPopulationManager`, `StoryManager` + `EndingEvaluator` (`Resources/Story/StoryData.json`)
 , `FishingMinigameLogic`, `SortingTable3DController`, `BoatMovementAndScouting`, `BoatCameraFollow`, UI built in code
  (`GameHUDController`, `DockModalsController`, `MainMenuAndPauseUI`, `UIStyleHelper`), `DockInteractionController` (click 3D buildings).
- **Bridge:** `WorldVisualBridge` maps gameplay -> Claude's world hooks (eco -> `ReefHealthVisual.SetHealth01`, hour/weather ->
  `DayNightLighting`, VFX/SFX, boats/penadah/trawler toggles, fishing line).
- **World hooks** (Claude, full table in `03`): `WaterSurface.SampleHeight`, `WaveFloater`, `FishSchool.SetDensity01`, `FishSwimmer` ,
  `ReefHealthVisual.SetHealth01`, `DayNightLighting.SetTime/SetPreset/SetWeather`, `PatrolBoatMover` (radius, `IsInRange`) ,
  `VfxLibrary.Play`, `SfxLibrary.Play/PlayAt/StartLoop`, `CameraShake.Shake`, `ScreenFx.SetAlert01/Flash`, `WeatherFx` (auto rain/lightning).
- **Scenes** (`Assets/Scenes`, Build Settings order): `DockScene`, `CoralReefScene`, `OpenSeaScene` (MASTER calls the reef one
  `ReefScene`). Each: `World/{Environment, Props, Boats, NPCs, Fauna, Markers, Services}`; markers like `Spawn_Player_Pier`,
  `Spawn_Boat`, `EventSpot_Trawler`, `FishingSpot_*`, `Door_*`, `Exit_*`. Penadah boat & trawlers start **inactive**.
- **Axes:** Unity +Z forward/+Y up, metres. **Sea is +Z, shore -Z.** Fish face +Z. Sorting-table ruler: **0 cm at local x = +0.5**.
- **Controls:** Dock = click buildings or bottom buttons, Sea = WASD/arrows, hold right mouse to orbit, minigame = SPACE, ESC pause.
  Pause menu has **demo shortcuts** (jump to Day 3/5/6, eco 30% bleach / 85% dolphins).
- **Perf budget:** water 14.6k verts, <= 40 swimmers/scene, static scenery merged per material, fish GPU-instanced, SSAO off,
  2 shadow cascades / 45 m. Measured draw calls (incl. shadow+post): Dock 263, Reef 232, Open Sea 143.

## 6. How to run, rebuild, verify
- Open `My project (1)` in Unity Hub (6000.6.7f1). Play from `DockScene` (gameplay bootstraps itself).
- Menus `Dermaga Lestari/`: `0 Full Rebuild` (materials -> prefabs -> scenes), `1`/`2`/`3` individually, `4 Build Species Prefab
  Registry` (Antigravity), `Capture All Scenes` (1600x900 PNGs to `Captures/`). Tests: Test Runner -> EditMode (5 tests).
- Assets: edit the source model and export the FBX
  (see `02`). Unity MCP on **port 8081** (Apache/XAMPP holds 8080) - `01`.
- Gotchas: Unity doesn't tick play mode while unfocused (read stats on frame 1); `EditorApplication.Step()` from the MCP runner logs
  "PlayerLoop called recursively" (test artifact); **don't edit scripts during play mode** (hot reload resets runtime state);
  the Game view may be a tiny portrait - use `DLCapture` for screenshots; scene builder overwrites the 3 scenes.

## 7. Status & what's next (details: `riwayat-perubahan.md`, `../pengujian/checklist.md`)
- **Current state and prioritized backlog: `NEXT.md`** (kept up to date; the lines below are the 2026-11-28 snapshot).
- Done: all Tier-1 assets (46 FBX incl. gear), 3 scenes with water/lighting/weather/VFX/SFX, gameplay + UI + story integrated,
  0 compile errors, EditMode tests pass, play-mode smoke test clean.
- Also done (2026-11-28): UI overhaul (07), all feedback hooks triggered (blast/flash/shake, radar vignette + siren, reel/coin SFX),
  8/8 random events, Fishdex progress, Day-1 tutorial, ending screen + credits, T2 scripted playtest passed (06 bagian 3.7).
- Next: playtest the **4 ending routes** (06 bagian 3.4, T3), manual keyboard steering, build `.exe` + perf + 1280x720 on the demo laptop,
  put team names in `DockModalsController.CreditsTeam`, rehearse the 4-5 min demo.
- Open design items (owner: user): unify ecolabel/subsidy/upkeep numbers across docs; re-check sanction numbers after
  UU 6/2023; optional fish material atlas and background music.
