# Status & hand-off log (keep short, newest first)

## 2026-11-28 malam (gameplay feedback, events, tutorial, ending, T2 — Claude)
- **Ownership (user):** Claude Code now owns all code incl. gameplay/story/law (CLAUDE.md, 00 §3). Antigravity only on request.
- **Hooks wired:** `WorldVisualBridge` camera shake → world `CameraShake` (old direct camera jitter removed — it fought
  `BoatCameraFollow`); explosion = Blast SFX + orange `ScreenFx.Flash`; big fish ≥ 60 cm shake + splash; HUD drives
  `ScreenFx.SetAlert01` from `GetPatrolAlert01()` (new) + siren on entering radius; reel clicks during minigame.
- **Random events 8/8:** `EVT_DOLPHIN_GUIDE` (eco ≥ 70 → +40% adult sizes that day, `GameState.dolphinGuideDay`),
  `EVT_FIN_COLLECTOR_OFFER` (suspicion ≥ 25, +Rp15.000/+15 curiga/−8 rep, decline +3 rep). New optional JSON fields
  `minEcoPercent`, `minSuspicion`, `suspicionDelta`. Test now requires ≥ 8 events.
- **Fishdex** progress X/13 + "new species" toast; **Day-1 tutorial** hint card (5 steps); **ending screen + credits roll**
  (`DockModalsController.CreditsTeam` → fill team names).
- **Verified:** compile 0/0, EditMode 5/5, T2 scripted playtest all areas pass (06 §3.7), captures in `Captures/UI/`.
- Next: T3 four ending routes, manual keyboard steering, build `.exe` + 1280×720, team names in credits.

## 2026-11-28 malam (UI overhaul — Claude)
- **UI sharp + "Maritime Modern Glass" applied** (07 §6): TMP replaces legacy `Text`, pixel-perfect canvases, runtime 9-slice
  rounded sprites, borders, soft shadows, gradient+bevel buttons, HUD metric pills (tabular numbers, semantic colours),
  Shop/Fishdex row cards in a ScrollRect, legality tag on Catch Sort, framed minigame track. Layout/anchors unchanged.
- **Bug fixed:** minigame green zone / sweet spot were drawn half a width left of the logic (pivot 0.5 vs left-edge values).
- Build default resolution 1920×1080. (Standalone quality was already PC.) TMP Essential Resources imported.
- Verified in play mode (DockScene, two play sessions): 0 errors / 0 warnings; captures `My project (1)/Captures/UI/`.
- UnityMCP: this Claude session reached it via direct HTTP; a new session loads the tools normally.

## 2026-11-28 malam (UI style reference — Claude)
- New **`Docs/07_UI_STYLE_GUIDE.md`**: "Maritime Modern Glass" UI style (palette + bevels, 9-slice rounded panels, shadows,
  ColorBlock, HUD pills, row-card lists, legality tags, minigame track, typography). Visual only — keep existing layout/anchors.
  Not implemented yet.
- **Work split change (user):** UI (`Assets/Scripts/UI/`) is now Claude's lane (CLAUDE.md, 00 §3). Next: fix blurry UI
  (legacy `Text`+`LegacyRuntime.ttf` → TextMeshPro, pixelPerfect, 9-slice sprites), apply 07, default quality PC, build 1920×1080.
- UnityMCP config on this laptop pointed to 8080 → re-added on 8081 (01 updated). Needs a new Claude session to load tools.

## 2026-11-28 malam (docs consolidation — Claude)
- New **`Docs/00_PROJECT_BRIEF.md`**: whole project on one page for fresh sessions/teammates (design, numbers, law table, species
  sizes, gear, characters, story flags, exact ending logic from code, architecture, hooks, controls, rebuild/run, gotchas, next steps).
- `CLAUDE.md` points to it first; `INDEX.md` adds the brief, COLLABORATION_GUIDE, presentation guide and code-as-truth files;
  `01` gains MCP testing gotchas; `06` ending conditions now match `EndingEvaluator.cs`; README tree updated.
- `Blender/` restored (had been renamed to `New folder/`; contents identical to the committed files).

## 2026-11-28 sore (Claude — sisa lane Claude dari 06)
- Blender: `dl_assets_gear.py` → 5 FBX baru: `Gear_BubuLipat`, `Gear_JaringMataRapat`, `Gear_BomPotasium`, `Gear_Bobber`, `Prop_SignalFlare`
  (materials existing, group blend `Fishing_Gear_Props.blend`). Prefabs + remap done; placed in DockScene (shop display, penadah cargo, flare on pier).
- New world hooks (03 table): `CameraShake.Shake`, `ScreenFx.SetAlert01` / `Flash`, `WeatherFx` (rain + lightning auto in Storm,
  `LightningNow()`), SFX `Thunder` + `RainLoop`, `DayNightLighting.StormAmount` / `lampIntensity`. World asmdef now references URP runtime.
- Night: pier lamp + nav-light point lights; patrol light bar point lights. Verified by captures `Hook_Dock_Night`, `Hook_Dock_Storm_*`,
  `Hook_Radar_Alert`, `Hook_CameraShake`, `Verify_Gear_*`. Play mode with Antigravity's bootstrap: 0 errors / 0 warnings.
- ⚠ The `Blender/` folder was renamed to `New folder/` outside this session (git shows `Blender/*.blend` deleted). `dl_lib.BLEND_PATH`
  still writes to `Blender/` — rename it back (or update the path) before the next commit.

## 2026-11-28 (Integrasi Gameplay, UI, Hukum & Tests — Antigravity)
**Done**
- **Integrasi penuh ke `My project (1)/Assets/`:** Seluruh skrip (`Core`, `Data`, `Fishing`, `LawAndEco`, `Narrative`, `UI`, `WorldBridge`, `GameplayEditor/Editor`, `GameplayEditor/Editor/Tests`) dan `Resources` (`StoryData.json`, `LawReferenceData.json`, `SpeciesPrefabRegistry.asset` 13/13 spesies + `Prop_SortingTable`) sudah terpasang di Unity.
- **Perbaikan QA dari 06_CHECKLIST:**
  - `SortingTable3DController`: menyesuaikan arah penggaris `Prop_SortingTable` yang ter-mirror di Unity (`0 cm` di `x = +0.5`, `100 cm` di `x = -0.5`).
  - Migrasi penuh ke **New Input System** (`activeInputHandler: 1`) + 12 spesies sesuai habitat `FishSchool` di `CoralReefScene` & `OpenSeaScene`.
  - Main Menu, Pause Menu (`ESC` + kontrol volume tersimpan + Demo/QA shortcut Hari 3/5/6 & Eco), Random Events UI, klik 3D bangunan dermaga + GhostNet/Trash laut, tali pancing 3D `LineRenderer`, & guaranteed Day 1 juvenile fish.
  - Penanganan asmdef: `DLGameplayIntegrator.cs` & `DermagaLestariLogicTests.cs` ditempatkan di `Assets/Scripts/GameplayEditor/Editor/` (bukan `Assets/Scripts/Editor/`).
- **Verifikasi Unity MCP:**
  - Compile bersih: **0 errors, 0 warnings** (`CS0618` sudah dibersihkan).
  - Unity EditMode Test Runner: **5/5 tests Passed** (`Economy`, `EndingEvaluator` A/B/C/D, `LawValidator` Pasal 84 vs 85, `StoryData.json` integrity).
  - Play Mode smoke test (`DockScene`): **0 runtime errors**.
- **Git & Kolaborasi:** Repo terpadu di root `Legal_Fishing/` dengan `.gitignore` (mengecualikan `Library/`, `Temp/`, `Logs/`, `*.blend1`), Git LFS (`.fbx`, `.blend`, `.png`, `.pdf`), `COLLABORATION_GUIDE.md`, dan `Tools/Export_Clean_Share_Zip.ps1`.

**Next (Uji Manual & Demo)**
1. Playtest langsung di Unity Editor: rute `DockScene` → `CoralReefScene` (memancing + Meja Sortir 3D) → `OpenSeaScene` → 4 Ending.
2. (Opsional Claude Code): Model 3D alat tangkap (`Bubu Lipat`, `Jaring Mata Rapat`, `Bom`) & partikel hujan/kilat badai.

## 2026-11-28 (checklist & QA)
- New **`06_CHECKLIST_DAN_QA.md`**: honest status (game **not playable yet** — gameplay/UI code is still in `Tools/UnityStaging`,
  never compiled in Unity), full checklist per area/owner, rubric gap table, QA plan (smoke → unit → functional → 4 ending routes →
  perf/build → demo), law-validator boundary matrix, bug template, Definition of Done.
- Blocking items: integrate staging into `Assets/` (watch the `DermagaLestari.EditorTools` asmdef — don't drop
  `DLGameplayIntegrator.cs` into `Assets/Scripts/Editor/`), `git init` for process evidence, gear models (bubu, jaring, bom).

## 2026-11-28 (Unity build — Claude)
**Done**
- UnityMCP works (port 8081). Editor tooling in `Assets/Scripts/Editor` (`DermagaLestari.EditorTools`): import rules, material builder
  (106 URP Lit mats, all 41 FBX remapped), 41 prefab variants with colliders/`Interactable` tag, scene builder, static combiner, capture tool.
  Menu: `Dermaga Lestari/0 Full Rebuild`. See 04.
- `Assets/Shaders/DL_Water.shader` (Gerstner ×4, depth colour + refraction, shore/crest foam, fog) + world services in `Assets/Scripts/World`
  (`DermagaLestari.World` asmdef): WaterSurface, WaveFloater, FishSwimmer/FishSchool, ReefHealthVisual, DayNightLighting, PatrolBoatMover,
  VfxLibrary, SfxLibrary (procedural). **Hook API table + scene markers in 03.**
- `DockScene`, `CoralReefScene`, `OpenSeaScene` built and in Build Settings. 0 console errors/warnings on rebuild. Screenshots: `My project (1)/Captures/`.
- Verified in Unity: signs not mirrored, fish face +Z, ruler **0 cm at local x=+0.5** (mirrored vs Blender), **sea is +Z / shore -Z** (03 corrected).
- Hooks exercised in play mode: SetHealth01 (bleach/murk/fish 38→14), SetWeather(Storm), SetTime(21.5), VFX + SFX play.
- Perf (04): Dock 263 / Reef 232 / OpenSea 143 draw calls incl. shadows+post, 45–52 SetPass, water 14.6k verts, ≤ 40 swimmers.

**For Antigravity**
- Call hooks via the static `Active` instances (03). Penadah boat and trawlers are placed **inactive** — enable them for story branches.
- Player avatar/controller, camera control, UI and scene switching are yours; markers under `World/Markers` give positions.
- MASTER doc names the reef scene `ReefScene`; Unity uses `CoralReefScene` (04 spec). Rename in one place if you prefer.

**Next (Claude, optional)**
- Fish draw calls: atlas eye/fin materials into body textures in Blender. Rain/storm particle VFX. Night lamp point lights on the pier.
- Note: in the MCP code runner, `EditorApplication.Step()` triggers "PlayerLoop called recursively" errors — measure on frame 1 instead.

## 2026-11-28
**Done**
- Blender: 41 procedural assets → 41 FBX + 47 PBR textures + `materials_manifest.json`, per-group `.blend` files in `Blender/`.
- Assets aligned with the design docs: KM HARAPAN II name, rod Basic/Pro + nav light + life jacket, unmarked trawler,
  Juragan Darma's penadah boat, SPBUN building, green TPI / blue shop / wooden inn roofs, 8 extra species
  (kerapu, ekor kuning, napoleon, cumi, tongkol, tenggiri, manta, lumba-lumba), sorting table with cm ruler, ghost net,
  Bioreeftek, mangrove, 5 story NPCs (Raka, Pak Haji Sabar, Inspektur Larasati, Juragan Darma, Mbak Sari).
- Unity MCP fixed: server on port **8081** (Apache holds 8080); `UnityMCP` registered for `Legal_Fishing`. Needs a **new session**.
- Work split agreed: Claude = assets/scenes/world visuals/VFX/SFX/tooling; Antigravity = gameplay C#, UI, story.
- Early gameplay C# draft parked in `Tools/UnityDraft/Core` (not compiled by Unity).

**Next (Claude)**
1. New session → verify UnityMCP tools load.
2. Editor tooling: import settings (normal maps), material builder from manifest + FBX material remap, prefabs.
3. Water shader + world services (04), then build DockScene / CoralReefScene / OpenSeaScene; screenshot-verify each.
4. Verify in Unity: sign text not mirrored, ruler direction, fish facing +Z → update 03.

**Open issues / for the user & Antigravity**
- Scope: catalog has 73 objects; suggested core tier = 3 zones (Dock/Reef/Open Sea), ~12 species with models, ~6 gears
  (bamboo rod, carbon pro, circle hook, bubu + illegal fine net & bomb), patrol radar, 7-day story, 4 endings. Mangrove zone = stretch.
- Law accuracy to fix in design docs: bom ikan/potasium = **Pasal 84 jo. Pasal 8** UU Perikanan (Pasal 85 = destructive gear e.g.
  pukat/cantrang); Hiu Martil = CITES II / export-restricted, not "dilindungi penuh"; re-check sanction numbers after UU 6/2023 (Cipta Kerja).
- Numbers to unify in one table: ekolabel bonus (+25%), fuel subsidy (-30% / Rp700), daily upkeep (Rp15–25k vs sleep Rp5k), reputation range (-100..100).
