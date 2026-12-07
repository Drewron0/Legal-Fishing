# Legal Fishing

(Nama kode lama di dalam proyek: Dermaga Lestari 3D / namespace `DermagaLestari`.)

Game simulasi nelayan 3D bertema SDG 14 (Life Below Water, target 14.4 dan 14.b) dan hukum perikanan Indonesia.
Model disunting langsung di Blender, musik di editor audio, dan game dibangun di Unity 6 (URP). Proyek kuliah Computer Graphics,
target nilai 85-100 (rubrik: `Docs/Referensi/20261-CG-Penilaian ALP.pdf`).

## Konsep singkat

Pemain adalah Raka, nelayan muda pemilik kapal KM HARAPAN II, selama 7 hari. Setiap hari ia harus menutup biaya
BBM, perawatan kapal, dan utang, sambil memilih: menangkap ikan secara legal dan selektif, atau tergoda jalan pintas
(jaring mata rapat, bom ikan, menjual satwa dilindungi ke penadah). Pelanggaran tidak dideteksi secara "maha tahu",
tetapi lewat jangkauan radar kapal patroli PSDKP dan inspeksi palka di dermaga. Dampaknya terlihat langsung di dunia 3D:
karang memutih, air keruh, ikan menghilang, atau sebaliknya laut pulih dan lumba-lumba muncul. Ada 4 ending.

## Mulai dari sini

| Kalau kamu ingin... | Baca |
|---|---|
| Memahami seluruh proyek dalam satu halaman | [Docs/00_PROJECT_BRIEF.md](Docs/00_PROJECT_BRIEF.md) |
| Tahu dokumen mana untuk tugas apa | [Docs/INDEX.md](Docs/INDEX.md) |
| Tahu apa yang sudah selesai dan apa berikutnya | [Docs/05_STATUS.md](Docs/05_STATUS.md), [Docs/06_CHECKLIST_DAN_QA.md](Docs/06_CHECKLIST_DAN_QA.md) |
| Penilaian jujur game ini dari sudut pandang pemain, nelayan, petugas, pemerintah, dosen | [Docs/07_REVIEW_MULTI_PERSPEKTIF.md](Docs/07_REVIEW_MULTI_PERSPEKTIF.md) |
| Rancangan mekanik memancing yang lebih dalam (per alat, per ikan, per kondisi) | [Docs/08_DESAIN_MEKANIK_MEMANCING.md](Docs/08_DESAIN_MEKANIK_MEMANCING.md) |
| Daftar spesies dan alat tangkap nyata di perairan Indonesia | [Docs/09_KATALOG_SPESIES_DAN_ALAT_NYATA.md](Docs/09_KATALOG_SPESIES_DAN_ALAT_NYATA.md) |
| Aturan kerja tim, Git, dan pesan commit | [COLLABORATION_GUIDE.md](COLLABORATION_GUIDE.md) |

## Dokumen desain (milik tim desain, di root)

1. [MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md](MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md) - dokumen induk, core loop, angka resmi, scope.
2. [DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md](DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md) - cerita 7 hari, NPC, cabang, 4 ending.
3. [DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md](DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md) - katalog item, spesies, alat, upgrade.
4. [DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md](DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md) - pemetaan regulasi perikanan.
5. [DOCS_PANDUAN_PRESENTASI_DAN_TANYA_JAWAB.md](DOCS_PANDUAN_PRESENTASI_DAN_TANYA_JAWAB.md) - naskah demo dan tanya-jawab.

## Struktur folder

```text
Legal_Fishing/
  README.md                  halaman ini
  COLLABORATION_GUIDE.md     aturan kerja tim, Git LFS, pesan commit
  MASTER_*.md, DOCS_*.md     dokumen desain (milik tim desain)
  Docs/                      panduan teknis, catatan pengembangan, dan checklist QA
    Desain/                  spesifikasi animasi cerita dan referensi tipografi, lencana, minigame
    Referensi/               rubrik PDF, prototipe web awal, audit desain awal
    Bukti_Proses/            gambar alur Blender -> FBX -> Unity untuk presentasi
    Prototype/               prototipe HTML mekanik memancing (untuk dicoba dan diberi masukan)
  Blender/                   file .blend aset yang bisa DIEDIT MANUAL di Blender (panduan: Blender/README.md)
  Audio/                     master musik MP4 lossless untuk editor audio (panduan: Audio/README.md)
  AssetGenerator/            kode pembuat aset; hanya dijalankan bila diminta, tidak pernah oleh Unity
    Blender/                 generator aset 3D (dl_lib.py, dl_assets*.py) + ekspor_ke_unity.py
    UI/                      generator gambar UI (ikon, panel, minigame)
    Audio/                   generator musik latar
  Tools/
    BlenderMCP/              add-on Blender MCP (salinan pihak ketiga)
    Export_Clean_Share_Zip.ps1   paket zip ringan untuk dibagikan tanpa Git
  Arsip/                     kode lama sebelum integrasi (tidak dipakai Unity, hanya referensi)
  Build/                     hasil build .exe (tidak masuk Git)
  My project (1)/            proyek Unity (nama folder sengaja tidak diganti)
    Assets/Models            FBX + tekstur hasil generator
    Assets/Prefabs           prefab dengan collider dan tag
    Assets/Scenes            DockScene, CoralReefScene, OpenSeaScene (dibangun dari kode)
    Assets/Scripts           World + Editor (visual dan tooling), Core/Fishing/LawAndEco/Narrative/UI/WorldBridge (gameplay)
    Assets/Resources         StoryData.json, LawReferenceData.json, registry spesies
    Captures/                screenshot verifikasi
```

## Pembagian kerja

| Orang | Fokus | Folder yang dipegang |
|---|---|---|
| Orang 1 | Aset 3D, scene, visual, VFX/SFX, build, performa, dokumen teknis | `AssetGenerator/Blender`, `Blender/`, `Assets/{Models,Prefabs,Scenes,Shaders,Scripts/World,Scripts/Editor}`, `Docs/` |
| Orang 2 | Kode gameplay, UI, mekanik memancing, ekonomi | `Assets/Scripts/{Core,Data,Fishing,LawAndEco,Narrative,UI,WorldBridge}` |
| Orang 3 | Cerita, hukum, playtest rute ending, presentasi, model buatan tangan | `Assets/Resources/*.json`, `DOCS_*.md` |

Hanya Orang 1 yang menjalankan `Dermaga Lestari/0 Full Rebuild` dan meng-commit scene/prefab. Detail: [COLLABORATION_GUIDE.md](COLLABORATION_GUIDE.md).

## Menjalankan

1. Buka `My project (1)` di Unity Hub (Unity 6000.6.7f1), buka `Assets/Scenes/DockScene.unity`, tekan Play.
2. Atau jalankan build: `Build/Windows/LegalFishing.exe` (dibuat lewat File > Build Profiles, target Windows).
3. Uji performa build: `LegalFishing.exe -perflog -perfscenes` lalu lihat baris `[PERF]` di
   `%USERPROFILE%\AppData\LocalLow\LegalFishing\Legal Fishing\Player.log`.
