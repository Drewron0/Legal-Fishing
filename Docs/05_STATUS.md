# Status & hand-off log (keep short, newest first)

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
