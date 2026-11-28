# Unity scenes, lighting, water & performance (Claude's lane)

Status: **planned, not built yet** (see 05_STATUS). This file is the build spec.

## Project facts
- Unity **6000.6.7f1**, URP 17.6, Forward+, depth + opaque textures ON (PC_RPAsset), MSAA off (turn to 4x), shadows 4 cascades / 50 m.
- Input System only. uGUI 2.x present (legacy `Text` needs no TMP import).
- Unity MCP: `UnityMCP` on port 8081 (see 01). Fallback: editor menu scripts.

## Folder plan (no overlap with Antigravity's `Assets/Scripts/{Core,Data,Fishing,LawAndEco,Narrative,UI}`)
```
Assets/Models/            FBX + Textures (generated, see 02)
Assets/Materials/         URP Lit materials built from materials_manifest.json (generated)
Assets/Prefabs/           prefab per model, colliders on interactables
Assets/Shaders/           DL_Water.shader (URP, Gerstner waves, depth-based colour/foam)
Assets/Scripts/World/     environment visuals + VFX/SFX services (namespace DermagaLestari.World)
Assets/Scripts/Editor/    import settings, material builder, scene builder (namespace DermagaLestari.EditorTools)
Assets/Scenes/            DockScene, CoralReefScene, OpenSeaScene (+ CoastalMangroveScene = stretch)
```

## Scenes (names from MASTER doc)
| Scene | Content | Mood |
|---|---|---|
| `DockScene` | shore, pier, TPI (left), Shop, Inn (right), SPBUN, trash bin, palms, mangroves, 4 NPCs, KM HARAPAN II at T-head, Penadah boat at pier end (night/illegal branch), patrol boat (docked) | warm morning sun, clear |
| `CoralReefScene` | shallow turquoise water over sand, coral clusters, rocks, seaweed, Bioreeftek, buoys (conservation zone), fish schools under water, floating trash, ghost net, patrol path, trawler event spot | bright, visible seabed |
| `OpenSeaScene` | deep blue water, bigger waves, distant islands, tuna/tongkol schools, dolphins (eco > 75%), manta, patrol path, trawler event spot | open horizon, stronger wind |

## World-visual services to write (Scripts/World)
`WaterSurface` (grid mesh + C# wave sampler matching shader) · `WaveFloater` (boat bob/roll) · `FishSwimmer` + `FishSchool`
(wander, tail/flipper animation by child-name suffix, density API) · `ReefHealthVisual` (bleach corals, water tint, dolphins) ·
`DayNightLighting` (sun/ambient/fog presets: pagi, siang, sore, malam, badai; lamps emissive) · `PatrolBoatMover`
(waypoints, blinking light bar, visible radius ring) · `VfxLibrary` (pooled particles: splash, fish jump, coin, sparkle, bubbles, bomb blast) ·
`SfxLibrary` (procedural clips: waves loop, splash, reel, coin, siren, alarm, blast, click). Hooks are listed in 03.

## Performance budget ("pastikan ga ngelag")
- ≤ 150 draw calls per scene; static batching for dock/buildings/props; GPU instancing on fish & coral materials.
- Water: one shader, ≤ 16k verts. Fish: ≤ 40 swimmers, no Animator, transform math only, no per-frame allocations.
- Particles pooled; max 3 lights with shadows (sun only casts).
- Textures 512², mipmaps, compressed.
