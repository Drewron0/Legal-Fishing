# Asset contract - what C# (Antigravity) can rely on

Folder: `My project (1)/Assets/Models/` (prefab variant per FBX in `Assets/Prefabs/`, same name). Unity axes: **+Z forward, +Y up**,
1 unit = 1 m, pivot at base/waterline unless noted. **World layout (verified in Unity 2026-11-28): the sea is +Z, the shore is -Z.**
Everything that "faces the sea" (buildings, signs, NPC defaults) faces **+Z**.
Names below are child GameObject names inside each FBX - **stable; find them by suffix**, e.g. `t.Find(...)` or
`GetComponentsInChildren<Transform>().First(c => c.name.EndsWith("_Tail"))`.

## Boats
| FBX | Children | Notes |
|---|---|---|
| `Boat_Jukung.fbx` (KM HARAPAN II, player) | `Boat_Hull`, `Boat_RodBasic`, `Boat_RodPro`, `Boat_RodTip` (empty), `Boat_NavLight`, `Boat_LifeJacket`, `Boat_SortPoint` (empty), `Boat_VMS`, `Boat_CoolerLarge` | Waterline z=0, bow -> +Z. Show **one** rod (basic vs pro gear); both share pivot at the rod butt. `Boat_RodTip` = line start; re-parent it under the visible rod at runtime. `Boat_NavLight` = mandatory night light (toggle). `Boat_SortPoint` = where `Prop_SortingTable` sits on deck. `Boat_VMS` and `Boat_CoolerLarge` are hidden until the matching upgrade is owned. |
| `Trawler_Pukat.fbx` | `Trawler` | Unmarked (story Day 3: "kapal tanpa identitas"). Nets, drum, booms. |
| `Boat_Penadah.fbx` | `Boat_Penadah` | Juragan Darma's black-market boat: dark paint, tarp cargo, no nav lights. |
| `PatrolBoat_PSDKP.fbx` | `PatrolBoat` | White/orange, "PSDKP" on hull, red+blue light bar (emissive `M_LightRed`/`M_LightBlue`). |

## Dock & buildings (front faces Blender -Y = **Unity +Z = toward the sea**)
| FBX | Children | Use |
|---|---|---|
| `Dock_Pier.fbx` | `Dock_Pier`, `Dock_Lamps` (emissive, night), `Prop_TrashBin` (pilah: green + blue "PLASTIK", at local (0.8, 1.0, -2.6)), `Prop_Crates`, `Dock_BoardPiles` (piles under the KKP notice board, move together with the board) | Deck top y=1.03. **Unity: stem xin[-1.5, 1.5] from z=-4 (shore) to z=+20, T-head xin[-4, 4], zin[20, 28].** MeshCollider on `Dock_Pier` (walkable). |
| `Dock_Shore.fbx` | `Dock_Shore` | Sand terrain + rocks, 90x60 m, **flat y~1.05 for z<-10**, waterline (y=0) at z~0, seabed -4 at z=+20. MeshCollider. |
| `Bldg_TPI.fbx` | `Bldg_TPI` | Green roof, auction tables, scale, price board "HARGA HARI INI". |
| `Bldg_Shop.fbx` | `Bldg_Shop` | Toko Pancing, blue roof, rod rack, buoys. |
| `Bldg_Inn.fbx` | `Bldg_Inn` | Penginapan on stilts, wooden roof, veranda (door at front). |
| `Bldg_FuelStation.fbx` | `Bldg_FuelStation` | SPBUN "SOLAR NELAYAN": tank + 2 dispensers. |
| `Palm.fbx`, `Prop_Mangrove.fbx` | `Palm`, `Prop_Mangrove` | Decoration / mangrove restoration item. |

## Species (all: body length 1 m nominal -> `localScale = sizeCm/100`)
| FBX | Animated parts | Catalog id |
|---|---|---|
| `Fish_Kembung.fbx` | `Kembung_Tail` (yaw) | fish_kembung |
| `Fish_EkorKuning.fbx` | `EkorKuning_Tail` | fish_ekor_kuning |
| `Fish_Kakap.fbx` | `Kakap_Tail` | fish_kakap_merah |
| `Fish_Kerapu.fbx` | `Kerapu_Tail` | fish_kerapu_macan |
| `Fish_Napoleon.fbx` | `Napoleon_Tail` | fish_napoleon |
| `Fish_Penyu.fbx` | `Penyu_FlipperFL/FR/BL/BR` (flap) | fauna_penyu_sisik - total length 1.37 m incl. head: scale = sizeCm/137 |
| `Fish_Cumi.fbx` | `Cumi_Fins` (flap) | moll_cumi |
| `Fish_Tongkol.fbx` | `Tongkol_Tail` | fish_tongkol |
| `Fish_Tenggiri.fbx` | `Tenggiri_Tail` | fish_tenggiri |
| `Fish_Tuna.fbx` | `Tuna_Tail` | fish_tuna_sirip_kuning |
| `Fish_HiuMartil.fbx` | `Hiu_Tail` | fauna_hiu_martil |
| `Fauna_PariManta.fbx` | `Manta_WingL/WingR` (roll flap) | fauna_pari_manta - 1 m long body, wingspan 2 m |
| `Fauna_LumbaLumba.fbx` | `Lumba_Fluke` (**pitch**, not yaw) | eco > 75% visual |
| `Fauna_Camar.fbx` | `Camar_SayapKiri`, `Camar_SayapKanan` (children, origin at the shoulder, roll flap) | dock seagulls, flown by `World/HarborLife.cs`; edit in `Dock_Buildings_Props.blend` |
Tail pivots are at the tail joint; rotate around local up (Unity Y) +/-15-25 derajat. Not modelled yet (coastal zone, stretch): bandeng, belanak, kepiting, rajungan, lobster, dugong.


### Priority-A species (added 2026-11-29, `AssetGenerator/Blender/dl_assets_species.py`)
| FBX | Animated parts | Notes |
|---|---|---|
| `Fish_Cakalang.fbx` | `Cakalang_Tail` (yaw) | Skipjack, 4 belly stripes, finlets. 1 m nominal. |
| `Fish_Kuwe.fbx` | `Kuwe_Tail` (yaw) | Giant trevally, deep body, scutes on the tail stalk. 1 m nominal. |
| `Fish_Baronang.fbx` | `Baronang_Tail` (yaw) | Rabbitfish, long spiny dorsal, golden spots. 1 m nominal. |
| `Fish_Kakatua.fbx` | `Kakatua_Tail` (yaw) | Parrotfish with white beak, big scales. 1 m nominal. |
| `Fish_LobsterPasir.fbx` | none (one mesh `LobsterPasir`) | Spiny lobster, **1 m body length** (antennae extend ~0.8 m further). Scale `lengthCm/100`. |
| `Fish_Rajungan.fbx` | none (one mesh `Rajungan`) | Blue swimming crab, **1 m carapace width incl. spines** (the legal measure). Scale `widthCm/100`. |
Not yet in `SpeciesPrefabRegistry` / `GameDatabase` (gameplay data): add them there when the species are used.

## Reef & environment
`Coral_Branching`, `Coral_Brain`, `Coral_Fan`, `Coral_Table`, `Seaweed`, `Reef_Rock`, `Prop_Bioreeftek`, `Prop_GhostNet`,
`Trash.fbx` (`Trash_Bottle`, `Trash_Bag`), `Buoy_Marker.fbx` (conservation zone marker, emissive top). `Prop_BuoyTag.fbx` (papan nama pemilik di atas pelampung bubu: `BuoyTag_Pole`, `BuoyTag_Board`; game mewarnai `BuoyTag_Board` putih untuk pemain dan oranye untuk nelayan lain).
Coral materials: `M_CoralPink`, `M_CoralOrange`, `M_CoralPurple`, `M_CoralYellow` - bleaching is done by the world-visual
service (planned `ReefHealthVisual.SetHealth01(float)`), **don't edit these shared materials at runtime**.

## Fishing gear & small props (added 2026-11-28, `AssetGenerator/Blender/dl_assets_gear.py`)
| FBX / prefab | Size | Use |
|---|---|---|
| `Gear_BubuLipat` | 0.67 long x 0.37 diameter  m cylinder (+ float on a rope, Blender +X / Unity -X side; total 1.04 m) | Legal folding trap, **teammate's model** (`Blender/Bubu_Lipat.blend`, parts `Cylinder`, `Cylinder.001`, `.002` - keep those names or update `BUBU_PARTS` in `dl_assets_gear.py`). One mesh, mats `M_PlasticGreen`/`M_Rope`/`M_PlasticOrange`, 13.5k tris. Two on display in DockScene (`Display_BubuLipat`, `_2`) in front of the shop. |
| `Gear_JaringMataRapat` | 1.5x0.35x1.15 m bundle | ILLEGAL fine-mesh net (Pasal 85). In DockScene on Darma's boat: `Boat_Penadah_Darma/IllegalGear_Cargo`. |
| `Gear_BomPotasium` | 0.43x0.33x0.13 m | ILLEGAL potassium jerrycan ("POTAS / BAHAYA" label faces +Z) + bottle with fuse (Pasal 84). Same cargo group. |
| `Gear_Bobber` | diameter 6 cm, antenna to +0.11 | Fishing float. **Pivot at the waterline**; line attaches at the stem (y ~ -0.06). Put it at `WaterSurface.SampleHeight(pos)`. |
| `Prop_SignalFlare` | diameter 5x31 cm, pivot at base, stands +Y | PSDKP hand flare (Day-6 climax). One on the pier: `Prop_SignalFlare_Larasati`. Pair with `VfxLibrary.Play(Sparkle)` + a red light if lit. |
All five: prefab in `Assets/Prefabs/`, BoxCollider, tag `Interactable`, not static.


### NPC fishing boats (added 2026-11-29, `dl_assets_species.py`)
| FBX | Parts | Notes |
|---|---|---|
| `Boat_PerahuPancing` | `Perahu_RodTip` (empty) | 5.2 m blue outrigger canoe, one fisherman with caping holding a rod, cool box. |
| `Boat_PerahuJaring` | `Perahu_NetPoint` (empty) | 5.8 m green canoe, tarp shelter, net pile with floats, two fishermen. |
Since 2026-12-06 the fishermen use the same CC0 base body as the NPCs (`dl_assets_people.fisher`, decimated to ~2400 tris each, sitting or standing, arms IK to the rod/net). Boats: 5541 / 8252 tris.
Spawned at runtime by `FishermenTraffic` (colliders off, `WaveFloater` added).

### Handheld gear (added 2026-11-29, real scale, prefabs have a BoxCollider like other `Gear_*`)
| FBX | Size | Notes |
|---|---|---|
| `Gear_PancingUlur` | 0.15 m spool + 0.3 m leader | Handline spool (kenur) with sinker and hook. On every KM HARAPAN II as `Boat_HandlineSpool` (shown by `FishingRig.SetGear(Handline)`). |
| `Gear_JigCumi` | 0.10 m | Squid jig (egi) with umbrella hooks, faces +Z. |
| `Gear_UmpanTonda` | 0.48 m (drawn big for the screen) | Metal trolling jig of the Kejar minigame (`ChaseStage`), head to +Z, hook behind. |
| `Prop_Meteran` | 7 cm case | Tape measure of `MeasureStage`: `Meteran_Kotak` (case) and `Meteran_Kait` (end hook), each placed by name. |
| `Gear_Serok` | 1.5 m | Landing net, lying flat. On deck as `Boat_Serok`. |
| `Gear_Ganco` | 1.5 m | Gaff, lying flat. On deck as `Boat_Ganco`. |
Deck copies have no collider and no `Interactable` tag (clicks still hit the boat).

## Props
`Prop_SortingTable.fbx` - Meja Sortir with a 1 m wooden ruler (0-100 cm numerals) along the table's **+Z edge** (local z~+0.2),
ruler top at local y ~ 0.562. **Verified in Unity 2026-11-28: 0 cm is at local x = +0.5, 100 cm at local x = -0.5** (X is mirrored
by the FBX import; numerals read correctly when viewed from the +Z side). To measure a fish: yaw it +90 derajat (snout -> +X),
scale `sizeCm/100`, put its snout at local x = +0.5 (pivot x ~ 0.5 - 0.5,scale), y ~ 0.6; the tail then lands on the right cm mark.
On the jukung, `Boat_SortPoint` is where the table goes.

## NPCs (about 1.65-1.88 m with headwear, face +Z)
| FBX | Children | Character |
|---|---|---|
| `NPC_Raka.fbx` | `NPCRaka_Body`, `NPCRaka_Head` | Raka (player avatar on boat), caping |
| `NPC_PakSabar.fbx` | `NPCSabar_*` | Pak Haji Sabar, peci putih, sarung |
| `NPC_Larasati.fbx` | `NPCLarasati_*` | Inspektur Larasati, PSDKP navy + hijab |
| `NPC_Darma.fbx` | `NPCDarma_*` | Juragan Darma, batik merah, peci |
| `NPC_MbakSari.fbx` | `NPCSari_*` | Mbak Sari, hijab, apron |
`*_Head` pivot is at the neck -> nod/turn by rotating it.

Since 2026-12-05 the five NPCs are built by `dl_assets_people.py` on the CC0 stylized bodies of **Human Base Meshes,
Blender Studio** (`AssetGenerator/Blender/base/`, credit in `base/CREDITS.md`). 34k-41k tris each. Clothes, headwear, hair,
footwear and pose are generated; faces are painted into `T_Head<Name>_A.png` (1024 px) and `T_EyeNpc_A.png`.
Materials added: `M_Head<Name>`, `M_EyeNpc`, `M_Blouse`, `M_Leather`, `M_HairWhite`, `M_Black`, `M_Uniform`. No rig.
Cloth materials share the smooth `T_Cloth` texture. `NpcIdle` (`Scripts/World`, added to the `NPC_*` prefabs by `DLPrefabBuilder`) animates `*_Body` (breath) and `*_Head` (slow turn) in code; the head origin follows the stance.
`NPC_*` thumbnails are head-and-shoulders portraits (dialogue box); `Menu_Raka` stays full body.

## Verified in Unity (2026-11-28, screenshots in `My project (1)/Captures/Verify_*.png`)
- **Sign text not mirrored**: "TPI LESTARI / TEMPAT PELELANGAN IKAN", "KM HARAPAN II" hull, shop/SPBUN signs read left-to-right.
- **Fish face +Z**: every species' snout is +Z, tail pivot at local z = -0.48 (1 m nominal). `Quaternion.LookRotation(velocity)` is correct.
- **Ruler**: 0 cm at local x = +0.5, 100 cm at x = -0.5 (see Props above).
- **Materials**: all 41 FBX remapped to `Assets/Materials/M_*.mat` (URP Lit, GPU instancing on). Don't edit them at runtime - use the hooks.

## World-visual hooks (built - namespace `DermagaLestari.World`, assembly `DermagaLestari.World`, auto-referenced)
Every service sits under `World/Services` in each scene and exposes a static `Active` instance. All are safe to call when the
service is missing (static calls no-op). No per-frame allocations.

| Hook | Signature | Notes |
|---|---|---|
| Water height | `WaterSurface.SampleHeight(Vector3 worldPos) -> float`, `WaterSurface.SampleNormal(Vector3)` | Exact C# mirror of the GPU Gerstner waves (DL_Water.shader). Use for bobbers, hooks, splash points. |
| Wave strength | `WaterSurface.Active.SetAmplitude(float mul, bool instant=false)` | 1 = scene default; capped so waves never self-intersect. Normally driven by `SetWeather`. |
| Boat bob | `WaveFloater` component (`halfLength`, `halfWidth`, `draft`) | Owns **Y, pitch, roll only**. Move boats with X/Z + yaw freely. On every boat, buoy and floating trash. |
| Day/night | `DayNightLighting.Active.SetTime(float hour)`, `SetPreset(TimePreset.Pagi/Siang/Sore/Malam)` | Sun/moon, trilight ambient, fog, sky, lamp emission (`M_LampGlow`). `IsNight`, `Nightness` (0..1), `CurrentHour`. `hoursPerSecond` for auto clock (default 0). |
| Weather | `DayNightLighting.Active.SetWeather(Weather.Calm/Windy/Storm)` | Storm = "badai": grey fog, dim sun, waves x2.2 (capped). Blends over ~3 s. |
| Reef health | `ReefHealthVisual.Active.SetHealth01(float)` | Corals bleach below 0.6 (full at 0.1), water murks below 0.5, fish thin to 25 % at 0, dolphins only when > 0.75. Blends over `blendTime` (1.5 s). |
| Fish density | `FishSchool.SetDensity01(float)` | Per school (`World/Fauna/School_*`). ReefHealthVisual also drives it. <= 40 swimmers per scene. |
| Patrol | `PatrolBoatMover`: `Position`, `detectionRadius`, `IsInRange(Vector3)`, `SetPatrolling(bool)`, `SetLightsOn(bool)`, `ShowRadius(bool)`, `waypoints` | Red/blue light bar blinks; orange ring on the water = detection radius. Docked & off in DockScene. |
| VFX | `VfxLibrary.Play(VfxId id, Vector3 pos[, float scale])` | `Splash, FishJump, Coin, Sparkle, Bubbles, BombBlast` (blast adds a light flash). Pooled, 3 per effect. |
| SFX | `SfxLibrary.Play(SfxId)`, `PlayAt(SfxId, pos)`, `StartLoop(SfxId, vol)` / `StopLoop(SfxId)` | Procedural clips: `WavesLoop` (auto ambient), `Splash, Reel, Coin, Siren, Alarm, Blast, Click, Thunder, RainLoop`. Real recordings can replace any clip via `overrides[]`. |
| Camera shake | `CameraShake.Shake(float strength01, float seconds = 0.6f)` | Render-only offset (applied in beginCameraRendering, restored after) -> never fights your camera follow. 0.2 big fish, 0.5 storm wave, 1 bomb. Auto-adds itself to `Camera.main` if missing. |
| Camera framing | `CameraShake.SetFraming(Vector3 camPos, Vector3 lookAt, float weight01)` | Render-time blend of the camera toward a pose (0 = off). Used by FishingRig for the close-up while fighting; shake is applied on top. |
| 3D fishing | `FishingRig.Active?.SetGear(RigGear.Rod/Handline, proRod)`, `Cast()`, `PlayBite(BitePattern)`, `BeginFight(prefab, sizeCm)`, `SetFight(tension01, progress01, lateral01, depth01)`, `HandPull()`, `LetLineOut(bool)`, `Land()`, `Lose(snapped)`, `ResetRig()`; `IsBusy`, `HookPoint` | On `KM_HARAPAN_II` in all 3 scenes. Bends the visible rod mesh toward the line (Boat_Jukung is CPU-readable for this), draws a sagging/vibrating line, floats `Gear_Bobber` with 6 bite patterns (`Getar, TarikDiam, Lari, Pelan, Berat, Ketuk`), shows the real species prefab under water (surfaces and thrashes above 85% progress, comes in on the line side), lands it on `Boat_SortPoint` or lets it swim off (line whips if snapped), frames the camera while fighting. `WorldVisualBridge` already drives it from `GameManager.ActiveFishing`. |
| Patrol visits | `PatrolBoatMover.periodicVisits`, `IsPresent`, `Summon(Vector3)`, static `SetPressure01(float)` | Reef + Open Sea: the PSDKP boat starts **away** (hidden offstage, cannot detect), first visit after 75-140 s, patrols 55-95 s, leaves, returns after 110-220 s (shorter with pressure = suspicion/100, set by `WorldVisualBridge`). `Summon` brings it to a spot now (the bridge calls it on a bomb blast). `IsInRange` is false while away. DockScene: patrol boat placed **inactive** (enable it for the Day-7 audit). |
| Other fishermen | `FishermenTraffic.Active`, static `SetHour(float)`, `Crowd01`, `BoatsNear(pos, radius)` | Ambient NPC boats (`Boat_PerahuPancing`, `Boat_PerahuJaring`) per scene: Dock busy (max 5), Reef medium (3), Open Sea quiet (2), scaled by the hour (dawn busy, night few). Activities: memancing (rod line, fish jumps), menjaring (drifting, net line), berlayar, pulang. `BoatsNear` can serve as witnesses. |
| Screen alert / flash | `ScreenFx.SetAlert01(float)`, `ScreenFx.Flash(Color, seconds, strength)` | Alert = pulsing red/blue vignette (patrol radar tension; drive it from distance to `PatrolBoatMover`). Flash = exposure spike (bomb, lightning). Own runtime Volume, priority 50. **Wired (2026-11-28):** HUD sets alert from `WorldVisualBridge.GetPatrolAlert01()`; `SfxType.Explosion` flashes orange; `GameEvents.CameraShake` -> `CameraShake.Shake`. |
| Rain & lightning | automatic from `SetWeather(Storm)`, `WeatherFx.Active.LightningNow()`, `rainOverride` (-1 = follow weather) | Rain streaks follow the camera, `RainLoop` + `Thunder` SFX, lightning every 6-15 s in storms. |
| Night lights | `DayNightLighting.lampLights` (+ `lampIntensity`) | Pier lamps (3), jukung nav light. Switch on with darkness/storm automatically. Patrol light bar: `PatrolBoatMover.redLight/blueLight`. |
| Fish animation | `FishSwimmer` (auto on every pre-placed fish) | Animates parts by suffix: `_Tail` yaw, `_Fluke` pitch, `_Fins`/`_Wing*`/`_Flipper*` flap. Antigravity can add it to a caught-fish prop too (set `homeExtents` = 0 to keep it in place). |

### Scene objects gameplay can look up (`World/Markers`, names stable)
- **DockScene**: `Spawn_Player_Pier`, `Mooring_KM_HARAPAN_II`, `Camera_MainMenu` (full pose for the main-menu backdrop), `Door_TPI`, `Door_Shop`, `Door_Inn`, `Pump_SPBUN`, `Exit_ToSea`.
  Boats: `KM_HARAPAN_II`, `Boat_Penadah_Darma` (**inactive** - enable for the night/illegal branch), `PatrolBoat_PSDKP` (docked).
  NPCs: `NPC_PakSabar` (TPI), `NPC_MbakSari` (shop), `NPC_Larasati` (pier), `NPC_Darma` (T-head). Raka is not placed (player controller).
- **CoralReefScene**: `Spawn_Boat`, `EventSpot_Trawler` (+ `Trawler_Pukat` **inactive**), `FishingSpot_Reef_A/B`,
  `ConservationZone_Center` (localScale = zone size 48x52 m, buoys at the corners), `Exit_ToDock`. Ghost nets `GhostNet_A/B`, trash `Trash_0..4`.
- **OpenSeaScene**: `Spawn_Boat`, `EventSpot_Trawler` (+ inactive trawler), `FishingSpot_Tuna`, `FishingSpot_Tongkol`, `Exit_ToDock`.
- Interactables carry tag **`Interactable`** and a collider (buildings, boats, NPCs, props, trash bin). Fish have no colliders.
- Static scenery is merged into `Environment/_StaticCombined` at build time; the original objects keep their colliders/tags with renderers off.
