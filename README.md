# Legal Fishing

(Nama kode lama di dalam proyek: Dermaga Lestari 3D / namespace `DermagaLestari`.)

Game simulasi nelayan 3D bertema SDG 14 (Life Below Water, target 14.4 dan 14.b) dan hukum perikanan Indonesia.
Model disunting langsung di Blender, musik di editor audio, dan game dibangun di Unity 6 (URP). Proyek kuliah Computer Graphics,
target nilai 85-100 (rubrik: `Docs/referensi/20261-CG-Penilaian ALP.pdf`).

## Konsep singkat

Pemain adalah Raka, nelayan muda pemilik kapal KM HARAPAN II, selama 7 hari. Setiap hari ia harus menutup biaya
BBM, perawatan kapal, dan utang, sambil memilih: menangkap ikan secara legal dan selektif, atau tergoda jalan pintas
(jaring mata rapat, bom ikan, menjual satwa dilindungi ke penadah). Pelanggaran tidak dideteksi secara "maha tahu",
tetapi lewat jangkauan radar kapal patroli PSDKP dan inspeksi palka di dermaga. Dampaknya terlihat langsung di dunia 3D:
karang memutih, air keruh, ikan menghilang, atau sebaliknya laut pulih dan lumba-lumba muncul. Ada 4 ending.

## Mulai dari sini

| Kalau kamu ingin... | Baca |
|---|---|
| Memahami seluruh proyek dalam satu halaman | [Docs/proyek/ringkasan.md](Docs/proyek/ringkasan.md) |
| Tahu dokumen mana untuk tugas apa | [Docs/README.md](Docs/README.md) |
| Tahu apa yang sudah selesai dan apa berikutnya | [Docs/proyek/riwayat-perubahan.md](Docs/proyek/riwayat-perubahan.md), [Docs/pengujian/checklist.md](Docs/pengujian/checklist.md) |
| Penilaian jujur game ini dari sudut pandang pemain, nelayan, petugas, pemerintah, dosen | [Docs/desain/tinjauan-game.md](Docs/desain/tinjauan-game.md) |
| Rancangan mekanik memancing yang lebih dalam (per alat, per ikan, per kondisi) | [Docs/desain/mekanik-memancing.md](Docs/desain/mekanik-memancing.md) |
| Daftar spesies dan alat tangkap nyata di perairan Indonesia | [Docs/referensi/spesies-dan-alat-tangkap.md](Docs/referensi/spesies-dan-alat-tangkap.md) |
| Belajar untuk demo dan tanya jawab dosen | [Panduan belajar](Docs/presentasi/panduan-belajar.md) |
| Aturan kerja tim, Git, dan pesan commit | [Docs/proyek/kolaborasi.md](Docs/proyek/kolaborasi.md) |

## Dokumen desain di Docs/

1. [Docs/desain/rancangan-utama.md](Docs/desain/rancangan-utama.md) - dokumen induk, core loop, angka resmi, scope.
2. [Docs/desain/cerita-dan-skenario.md](Docs/desain/cerita-dan-skenario.md) - cerita 7 hari, NPC, cabang, 4 ending.
3. [Docs/desain/katalog-item-dan-mekanik.md](Docs/desain/katalog-item-dan-mekanik.md) - katalog item, spesies, alat, upgrade.
4. [Docs/referensi/hukum-perikanan.md](Docs/referensi/hukum-perikanan.md) - pemetaan regulasi perikanan.
5. [Docs/presentasi/alur-demo-dan-tanya-jawab.md](Docs/presentasi/alur-demo-dan-tanya-jawab.md) - naskah demo dan tanya-jawab.

## Struktur folder

```text
Legal_Fishing/
  README.md                  halaman ini
  Docs/                      indeks dokumentasi dan pekerjaan berikutnya
    proyek/                  ringkasan, kolaborasi, riwayat perubahan
    desain/                  rancangan game, cerita, mekanik dan antarmuka
    teknis/                  Blender, impor aset, scene Unity dan MCP
    pengujian/               checklist, uji manual, audit dan hasil revisi
    presentasi/              panduan belajar, alur demo dan bukti proses
    referensi/               rubrik, hukum perikanan dan katalog spesies
    prototipe/               prototipe HTML yang bisa dibuka di browser
  Blender/                   file .blend aset yang bisa DIEDIT MANUAL di Blender (panduan: Blender/README.md)
  Audio/                     master musik MP4 lossless untuk editor audio (panduan: Audio/README.md)
  UI/Ikon_Datar/             ikon sumber dalam format PNG
  Tools/
    Blender/                 ekspor model, ekspor adegan dan pemeriksaan animasi
    Audio/                   pemeriksaan birama musik
    Export_Clean_Share_Zip.ps1   paket zip ringan untuk dibagikan tanpa Git
  Arsip/                     kode lama sebelum integrasi (tidak dipakai Unity, hanya referensi)
  Build/                     hasil build .exe (tidak masuk Git)
  My project (1)/            proyek Unity (nama folder sengaja tidak diganti)
    Assets/Models            FBX dan tekstur yang dipakai game
    Assets/Prefabs           prefab dengan collider dan tag
    Assets/Scenes            DockScene, CoralReefScene, OpenSeaScene (dibangun dari kode)
    Assets/Scripts           World + Editor (visual dan tooling), Core/Fishing/LawAndEco/Narrative/UI/WorldBridge (gameplay)
    Assets/Resources         StoryData.json, LawReferenceData.json, registry spesies
    Captures/                screenshot verifikasi
```

## Pembagian kerja

| Orang | Fokus | Folder yang dipegang |
|---|---|---|
| Orang 1 | Aset 3D, scene, visual, VFX/SFX, build, performa, dokumen teknis | `Blender/`, `Assets/{Models,Prefabs,Scenes,Shaders,Scripts/World,Scripts/Editor}`, `Docs/` |
| Orang 2 | Kode gameplay, UI, mekanik memancing, ekonomi | `Assets/Scripts/{Core,Data,Fishing,LawAndEco,Narrative,UI,WorldBridge}` |
| Orang 3 | Cerita, hukum, playtest rute ending, presentasi, model buatan tangan | `Assets/Resources/*.json`, `Docs/desain/` |

Hanya Orang 1 yang menjalankan `Dermaga Lestari/0 Full Rebuild` dan meng-commit scene/prefab. Detail: [Docs/proyek/kolaborasi.md](Docs/proyek/kolaborasi.md).

## Menjalankan

1. Buka `My project (1)` di Unity Hub (Unity 6000.6.7f1), buka `Assets/Scenes/DockScene.unity`, tekan Play.
2. Atau jalankan build: `Build/Windows/LegalFishing.exe` (dibuat lewat File > Build Profiles, target Windows).
3. Uji performa build: `LegalFishing.exe -perflog -perfscenes` lalu lihat baris `[PERF]` di
   `%USERPROFILE%\AppData\LocalLow\LegalFishing\Legal Fishing\Player.log`.
