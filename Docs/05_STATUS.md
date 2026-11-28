# Status & hand-off log (keep short, newest first)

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
