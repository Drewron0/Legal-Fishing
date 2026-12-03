# Bukti proses: Blender -> FBX -> Unity (rubrik "Understanding of process" 30%)

Contoh nyata: **bubu lipat buatan teammate** masuk ke game lewat pipeline kode.

| # | Gambar | Langkah | Bukti di repo |
|---|---|---|---|
| 1 | `01_bubu_sumber_teammate_47k.png` | Teammate memodelkan bubu di Blender (silinder + 2 corong, modifier Subdivision + Wireframe) - 47k tris | `Blender/Bubu_Lipat.blend` (commit `c9d8db6`) |
| 2 | `02_bubu_subdiv0_11k.png` | Diukur: Subdivision 1->0 tetap terbaca sebagai jaring, tris turun 4x (budget prop kecil) | `BUBU_SUBDIV` di `AssetGenerator/Blender/dl_assets_gear.py` |
| 3 | `03_bubu_hasil_generator_13k.png` | Generator Python: append bagian, bake modifier, alas z=0, material proyek (jaring hijau), tali + pelampung -> ekspor FBX | `asset_bubu()`, `Assets/Models/Gear_BubuLipat.fbx` |
| 4 | `04_bubu_di_unity_toko.png` | Unity: material di-remap otomatis, prefab + BoxCollider + tag `Interactable`, scene dibangun ulang dari kode | `DLMaterialBuilder`, `DLPrefabBuilder`, `DLSceneBuilder` |
| 5 | `05_dockscene_badai_hud.png` | Hasil di game (Play Mode): badai + hujan + vignette radar + HUD gameplay | `WeatherFx`, `ScreenFx`, `WorldVisualBridge` |
| 6 | `06_audit_ui_sebelum_sesudah.jpg` | Audit UI 2026-12-01: 10 layar sebelum dan sesudah dirapikan | `UIStyleHelper`, `DockModalsController`, `DLTextAudit` |
| 7 | `07_birama_musik_lama_baru.png` | Musik latar dibuat ulang ke birama 4/4 (2026-12-03): pukulan kendang dan bass terkuat tiap 4 ketukan; lagu dermaga lama berganti akor tiap 5 ketukan | `AssetGenerator/Audio/generate_bgm.py`, `check_bgm_meter.py` |

Cara mengulang (bisa ditunjukkan saat presentasi):
```
blender -b Blender/DermagaLestari_Assets.blend --python <skrip yang memanggil dl_assets.run(["gear_bubu", "blends"])>
Unity -> menu Dermaga Lestari/0 Full Rebuild (materials, prefabs, scenes)
```
Screenshot lain per aset/fitur ada di `My project (1)/Captures/` (Verify_*, Hook_*, QA_*).
