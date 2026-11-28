# Asset contract — what C# (Antigravity) can rely on

Folder: `My project (1)/Assets/Models/`. Unity axes: **+Z forward, +Y up**, 1 unit = 1 m, pivot at base/waterline unless noted.
Names below are child GameObject names inside each FBX — **stable; find them by suffix**, e.g. `t.Find(...)` or
`GetComponentsInChildren<Transform>().First(c => c.name.EndsWith("_Tail"))`.

## Boats
| FBX | Children | Notes |
|---|---|---|
| `Boat_Jukung.fbx` (KM HARAPAN II, player) | `Boat_Hull`, `Boat_RodBasic`, `Boat_RodPro`, `Boat_RodTip` (empty), `Boat_NavLight`, `Boat_LifeJacket`, `Boat_SortPoint` (empty) | Waterline z=0, bow → +Z. Show **one** rod (basic vs pro gear); both share pivot at the rod butt. `Boat_RodTip` = line start; re-parent it under the visible rod at runtime. `Boat_NavLight` = mandatory night light (toggle). `Boat_SortPoint` = where `Prop_SortingTable` sits on deck. |
| `Trawler_Pukat.fbx` | `Trawler` | Unmarked (story Day 3: "kapal tanpa identitas"). Nets, drum, booms. |
| `Boat_Penadah.fbx` | `Boat_Penadah` | Juragan Darma's black-market boat: dark paint, tarp cargo, no nav lights. |
| `PatrolBoat_PSDKP.fbx` | `PatrolBoat` | White/orange, "PSDKP" on hull, red+blue light bar (emissive `M_LightRed`/`M_LightBlue`). |

## Dock & buildings (front faces -Z in Blender terms = **toward the sea, Unity -Z**)
| FBX | Children | Use |
|---|---|---|
| `Dock_Pier.fbx` | `Dock_Pier`, `Dock_Lamps` (emissive, night), `Prop_TrashBin` (pilah: green + blue "PLASTIK"), `Prop_Crates` | Deck top at y=1.0. Pier runs from z=+4 (shore) to z=-28 (T-head). |
| `Dock_Shore.fbx` | `Dock_Shore` | Sand terrain + rocks, flat at y≈1.0 for z>9. |
| `Bldg_TPI.fbx` | `Bldg_TPI` | Green roof, auction tables, scale, price board "HARGA HARI INI". |
| `Bldg_Shop.fbx` | `Bldg_Shop` | Toko Pancing, blue roof, rod rack, buoys. |
| `Bldg_Inn.fbx` | `Bldg_Inn` | Penginapan on stilts, wooden roof, veranda (door at front). |
| `Bldg_FuelStation.fbx` | `Bldg_FuelStation` | SPBUN "SOLAR NELAYAN": tank + 2 dispensers. |
| `Palm.fbx`, `Prop_Mangrove.fbx` | `Palm`, `Prop_Mangrove` | Decoration / mangrove restoration item. |

## Species (all: body length 1 m nominal → `localScale = sizeCm/100`)
| FBX | Animated parts | Catalog id |
|---|---|---|
| `Fish_Kembung.fbx` | `Kembung_Tail` (yaw) | fish_kembung |
| `Fish_EkorKuning.fbx` | `EkorKuning_Tail` | fish_ekor_kuning |
| `Fish_Kakap.fbx` | `Kakap_Tail` | fish_kakap_merah |
| `Fish_Kerapu.fbx` | `Kerapu_Tail` | fish_kerapu_macan |
| `Fish_Napoleon.fbx` | `Napoleon_Tail` | fish_napoleon |
| `Fish_Penyu.fbx` | `Penyu_FlipperFL/FR/BL/BR` (flap) | fauna_penyu_sisik — total length 1.37 m incl. head: scale = sizeCm/137 |
| `Fish_Cumi.fbx` | `Cumi_Fins` (flap) | moll_cumi |
| `Fish_Tongkol.fbx` | `Tongkol_Tail` | fish_tongkol |
| `Fish_Tenggiri.fbx` | `Tenggiri_Tail` | fish_tenggiri |
| `Fish_Tuna.fbx` | `Tuna_Tail` | fish_tuna_sirip_kuning |
| `Fish_HiuMartil.fbx` | `Hiu_Tail` | fauna_hiu_martil |
| `Fauna_PariManta.fbx` | `Manta_WingL/WingR` (roll flap) | fauna_pari_manta — 1 m long body, wingspan 2 m |
| `Fauna_LumbaLumba.fbx` | `Lumba_Fluke` (**pitch**, not yaw) | eco > 75% visual |
Tail pivots are at the tail joint; rotate around local up (Unity Y) ±15–25°. Not modelled yet (coastal zone, stretch): bandeng, belanak, kepiting, rajungan, lobster, dugong.

## Reef & environment
`Coral_Branching`, `Coral_Brain`, `Coral_Fan`, `Coral_Table`, `Seaweed`, `Reef_Rock`, `Prop_Bioreeftek`, `Prop_GhostNet`,
`Trash.fbx` (`Trash_Bottle`, `Trash_Bag`), `Buoy_Marker.fbx` (conservation zone marker, emissive top).
Coral materials: `M_CoralPink`, `M_CoralOrange`, `M_CoralPurple`, `M_CoralYellow` — bleaching is done by the world-visual
service (planned `ReefHealthVisual.SetHealth01(float)`), **don't edit these shared materials at runtime**.

## Props
`Prop_SortingTable.fbx` — Meja Sortir with a 1 m wooden ruler (0–100 cm numerals) along the table front edge, top at y ≈ 0.56.
In Blender 0 cm is at local x = -0.5 and 100 cm at x = +0.5. **Unverified in Unity** (FBX import may mirror X) — 05_STATUS tracks it;
once checked, write the final sign here. Place a fish with its snout at the 0 mark, scaled sizeCm/100, and it reads correctly.

## NPCs (1.75 m tall, face +Z)
| FBX | Children | Character |
|---|---|---|
| `NPC_Raka.fbx` | `NPCRaka_Body`, `NPCRaka_Head` | Raka (player avatar on boat), caping |
| `NPC_PakSabar.fbx` | `NPCSabar_*` | Pak Haji Sabar, peci putih, sarung |
| `NPC_Larasati.fbx` | `NPCLarasati_*` | Inspektur Larasati, PSDKP navy + hijab |
| `NPC_Darma.fbx` | `NPCDarma_*` | Juragan Darma, batik merah, peci |
| `NPC_MbakSari.fbx` | `NPCSari_*` | Mbak Sari, hijab, apron |
`*_Head` pivot is at the neck → nod/turn by rotating it.

## Planned world-visual hooks (Claude builds, Antigravity calls) — status in 05_STATUS
`ReefHealthVisual.SetHealth01(float)` · `DayNightLighting.SetTime(hour)` / `SetWeather(Calm|Windy|Storm)` ·
`FishSchool.SetDensity01(float)` · `PatrolBoatMover` (exposes position + `detectionRadius`) · `WaterSurface.SampleHeight(Vector3)` ·
`VfxLibrary.Play(VfxId, pos)` · `SfxLibrary.Play(SfxId)`.
