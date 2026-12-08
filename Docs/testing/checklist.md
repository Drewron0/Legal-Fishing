# Checklist Penyelesaian & Rencana QA - Dermaga Lestari 3D

Dibuat 2026-11-28 (Claude). Status dicek langsung dari isi repo & Unity, bukan dari rencana.
Legenda: [x] selesai & terverifikasi, [~] ada tapi belum terintegrasi/teruji, [ ] belum ada, Pemilik: pemilik tugas
(**C** = Claude Code, **A** = Antigravity, **U** = User/tim).

---

## Insentif ilegal dan target survive (2026-12-08)

- [x] 82/82 tes EditMode lulus, termasuk simulasi balance 150 minggu per tipe pemain.
- [x] Audit Play Mode: 94 lulus, 0 gagal, 4 dilewati (ESC tidak tersimulasi di editor); teks setoran di HUD tidak meluap lagi.
- [ ] Teks sedikit meluap menurut audit: judul "Jeda & pengaturan" dan keterangan zona karang di peta (tidak disentuh perubahan ini).
- [ ] Playtest manusia: apakah setoran Hari 3-6 terasa berat tapi mungkin, dan apakah Perfect joran terasa bisa dilatih.

## Migrasi proyek Unity (2026-12-08)

- [x] Unity Hub mengenali folder baru dan 60/60 tes EditMode lulus.
- [x] Build Windows baru dari folder ini lulus 6/6 pemeriksaan klik. Seluruh 934 file .meta di indeks Git identik dengan versi sebelum migrasi.
- [x] Ekspor Blender menghasilkan 65 FBX dan data 18 adegan yang sesuai dengan JSON game.

## Nama dokumentasi (2026-12-07)

- [x] Indeks dan rujukan bukti proses memakai nama folder baru.

## Navigasi dokumentasi (2026-12-07)

- [x] Tautan file lokal pada dokumentasi diperiksa dengan nama dan kapitalisasi jalur yang tersimpan di Git.

## Dokumen tim (2026-12-07)
- [x] Jalur dokumen desain dan presentasi diperbarui. Tautan file lokal pada README, indeks, panduan belajar, dan dokumen yang dipindahkan diperiksa.

## Aset yang bisa diedit (2026-12-07)

- [x] Blender berhasil mengekspor 65 FBX ke folder sementara setelah generator dihapus. Ekspor data bidikan dan 18 adegan cocok dengan JSON Unity.
- [x] Buka ulang 29 scene Ikon_Toko, periksa mesh dan kamera tiap scene, serta render satu contoh PNG transparan.
- [x] Build Windows `Legal Fishing/Build/Windows/LegalFishing.exe` lulus uji klik 6/6.
- [x] Seluruh 65 FBX memiliki mesh sumber di Blender. Ekspor ketiga kapal yang dipulihkan cocok dengan posisi vertex, jumlah poligon dan material FBX game.
- [x] Kedua master MP4 menghasilkan sampel PCM yang identik dengan WAV Unity.

## Dokumentasi (2026-12-07)

- [x] Tautan lokal di README dan indeks dokumen mengarah ke berkas proyek.

## 0. Jawaban singkat: gamenya sudah jadi?

**Sudah terintegrasi, ter-compile bersih (0 error / 0 warning), dan lulus EditMode test + smoke test Play Mode `DockScene`.** Dunia 3D (aset, 3 scene, air, cahaya, ikan berenang, hook visual) dan seluruh sistem gameplay/UI/cerita (`Assets/Scripts/` + `Assets/Resources/`) kini sudah menyatu di dalam `Legal Fishing/Assets/`. Yang tersisa adalah **playtest penuh 4 rute ending** di Unity Editor & polish opsional.

| Area | Perkiraan | Kondisi |
|---|---|---|
| Aset 3D Blender (47 FBX, 47 tekstur) | **100% Tier 1** | Alat tangkap Tier 1 + 6 spesies Docs/09 + `Prop_NoticeBoard` KKP sudah dibangun & di-remap |
| Scene Unity & visual (3 scene, air, cahaya, VFX/SFX/BGM) | **100% Tier 1** | Hujan, petir, camera shake, vignette radar, lampu malam, & BGM `BgmController` aktif |
| Kode gameplay, ekonomi, hukum, cerita, UI | **100% terintegrasi** | Di `Assets/Scripts/`, **0 error / 0 warning** compile, `SpeciesPrefabRegistry` **18/18 spesies** aktif |
| Cerita 7 hari + 4 ending (data & logic) | [x] | `StoryData.json` tervalidasi + **12/12 EditMode unit test Passed** (6 Logic + 6 Route/QA) |
| QA / playtest | [x] otomatis / [~] demo | **T0, T1 (12/12), T2, T3 otomatis (4 ending priority `D->C->A->B`), & T4 Release `.exe` (`-perflog -perfscenes`) LULUS**; sisa: latihan demo manual T5 |
| Bukti proses (rubrik 30%) | [x] | `.blend` + generator + repo Git terpadu di root (`Legal_Fishing/.git`) dengan riwayat commit + Git LFS |
| Demo & presentasi | [~] | Naskah 4-5 menit & Q&A Cheat-Sheet tersedia (`../presentation/demo-and-questions.md`), + tombol Demo Shortcut di Menu Jeda |

---

## 1. Checklist lengkap

### A. Aset 3D (Pemilik: C)
- [x] Kapal KM HARAPAN II (rod Basic/Pro, nav light, life jacket, cooler, titik sortir)
- [x] Kapal Patroli PSDKP, Trawler tanpa identitas, Kapal Penadah Darma
- [x] Dermaga + lampu + tong sampah pilah, pantai, TPI (atap hijau), Toko (atap biru), Penginapan, SPBUN
- [x] 5 NPC (Raka, Pak Haji Sabar, Larasati, Darma, Mbak Sari), kepala bisa diputar
- [x] 8 spesies inti + 5 tambahan (cumi, ekor kuning, napoleon, manta, lumba-lumba), semua menghadap +Z, 1 m nominal
- [x] Karang 4 varian, batu, rumput laut, Bioreeftek, jaring hantu, sampah, pelampung zona, mangrove, palem
- [x] Meja Sortir + penggaris 0-100 cm (arah sudah diverifikasi: 0 cm di x lokal +0.5)
- [x] `Gear_BubuLipat` = model buatan teammate (`Blender/Bubu_Lipat.blend`, lewat generator), 13.5k tris, terverifikasi di Unity (VIS-12, 2026-11-28)
- [x] **Model alat tangkap Tier 1:** `Gear_BubuLipat` (dipajang di depan Toko), `Gear_JaringMataRapat` + `Gear_BomPotasium` (kargo di kapal penadah, ikut aktif/nonaktif bersama kapal)
- [x] `Gear_Bobber` (pelampung pancing, pivot di garis air) - dipakai gameplay di ujung tali
- [x] `Prop_SignalFlare` (suar PSDKP, ada di dermaga dekat Larasati: `Prop_SignalFlare_Larasati`)
- [x] Model prioritas A dari Docs/09 (2026-11-29): `Fish_Cakalang`, `Fish_Kuwe`, `Fish_Baronang`, `Fish_Kakatua`, `Fish_LobsterPasir`, `Fish_Rajungan`, `Gear_PancingUlur`, `Gear_JigCumi`, `Gear_Serok`, `Gear_Ganco` -> seluruh **18/18 spesies** aktif di `GameDatabase`, `SpeciesPrefabRegistry`, `CoralReefScene`, & `OpenSeaScene` (`DLSceneBuilder.cs`, `BoatMovementAndScouting.cs`)
- [x] `Prop_NoticeBoard` (`AssetGenerator/Blender/dl_assets_gear.py` -> `Assets/Models/Prop_NoticeBoard.fbx`): papan informasi KKP beratap sirap dengan lentera & flyer perkamen, ditempatkan di dermaga (`Prop_NoticeBoard_KKP`, klik membuka Fishdex & Hukum KKP)
- Optimasi atlas mata/sirip ikan: dilewati (keputusan user 2026-12-07). Fps sudah cukup, dan warna sirip/mata tetap bisa diubah per material di Blender.
- [x] Es Batu Balok dipakai otomatis saat berangkat: tangkapan trip itu Grade-A (2026-12-07).
- [x] Bom 5-7 ikan tanpa minigame, jaring 2-4 ikan; bom kini terpasang saat dibeli (2026-12-07).

### B. Scene Unity & dunia visual (Pemilik: C)
- [x] `DockScene`, `CoralReefScene`, `OpenSeaScene` dibangun dari kode, masuk Build Settings, 0 error konsol
- [x] Shader air Gerstner + warna kedalaman + busa + kabut; `WaterSurface.SampleHeight` cocok dengan GPU
- [x] Kapal/pelampung/sampah mengapung (`WaveFloater`), ikan berenang + ekor bergerak, lumba-lumba melompat
- [x] Hook teruji: `SetHealth01` (karang memutih, air keruh, ikan berkurang), `SetTime`, `SetWeather`, VFX, SFX, radar patroli
- [x] Marker untuk gameplay (`World/Markers`), tag `Interactable`, collider pada objek interaktif
- [x] Badai (Hari 6): ombak, kabut, **hujan + petir otomatis** saat `SetWeather(Storm)` (`WeatherFx`), suara hujan & guntur
- [x] Malam: 3 point light lampu dermaga + lampu navigasi KM HARAPAN II menyala otomatis; lampu bar merah/biru patroli berkedip (point light)
- [x] Efek "dentuman bom" Hari 3 (cast ke-3 di karang): SFX Blast + VFX ledakan di trawler + `CameraShake` + `ScreenFx.Flash` oranye
- [x] Vignette merah/biru radar: HUD mengisi `ScreenFx.SetAlert01` dari jarak patroli (`WorldVisualBridge.GetPatrolAlert01`, naik mulai 2,5x radius) + sirene saat masuk radius
- [x] Menu utama = panel overlay di atas DockScene (`MainMenuAndPauseUI`); marker kamera latar `Camera_MainMenu` tersedia (belum dipakai UI)
- [x] Memancing tampil 3D (2026-11-29): `FishingRig` di KM HARAPAN II, joran melengkung, tali melengkung/bergetar, pelampung 6 pola gigitan, model spesies asli di air, muncul ke permukaan, mendarat di dek atau lepas, kamera mendekat; disambung ke minigame lewat `WorldVisualBridge`
- [x] Perlengkapan di dek: gulungan pancing ulur, serok, ganco
- [x] Patroli PSDKP tidak selalu ada (2026-11-29): tidak ada saat masuk scene, kunjungan berkala, dipanggil ledakan bom
- [x] Nelayan lain (2026-11-29): perahu NPC memancing/menjaring/berlayar, jumlah sesuai keramaian lokasi dan jam
- [~] Zona Mangrove (Tier 2) - tidak dikerjakan sampai Tier 1 lulus QA

### C. Integrasi kode (selesai)
- [x] Pindahkan `Tools/UnityStaging/Scripts/*` -> `Legal Fishing/Assets/Scripts/{Core,Data,Fishing,LawAndEco,Narrative,UI,WorldBridge}`
- [x] Pindahkan `Tools/UnityStaging/Resources/*` -> `Assets/Resources/` (StoryData.json, LawReferenceData.json)
- [x] **Risiko compile diatasi:** `DLGameplayIntegrator.cs` & `DermagaLestariLogicTests.cs` ditempatkan di `Assets/Scripts/GameplayEditor/Editor/` (tidak di `Assets/Scripts/Editor/` yang dibatasi asmdef `DermagaLestari.EditorTools`).
- [x] Compile bersih (**0 error, 0 warning** - seluruh `CS0618` sudah dibersihkan), `SpeciesPrefabRegistry.asset` terhubung **13/13 spesies + Prop_SortingTable**.
- [x] Bootstrap otomatis (`GameBootstrap.cs` via `[RuntimeInitializeOnLoadMethod]`) memakai arsitektur Opsi (b) sehingga rebuild scene `DLSceneBuilder` tidak menghapus gameplay.

### D. Mekanik gameplay inti (Pemilik: C + A) - T2 & T1/T3 unit+playmode terverifikasi
- [x] Kemudi kapal WASD + kamera follow + collision pushback (`BoatMovementAndScouting.cs` via `OverlapSphereNonAlloc`); masih perlu cek rasa kemudi manual bersama tim
- [x] Deteksi gerombolan ikan terdekat (`GetNearestHabitatSpeciesId`) - mencakup seluruh 18 spesies termasuk `Baronang`, `Kakatua`, `Kuwe`, `Rajungan`, `Lobster`, `Cakalang`
- [x] Minigame tarik-ulur + tensi tali (Docs/08): energi -1/lempar, zona hijau/emas, live bar `TENSI`, tombol/hotkey `ULUR (SHIFT)` (`EaseTension` -> `LetLineOut` + `HandPull`), 6 `BitePattern` per pola ikan, & `RigGear.Handline` untuk circle hook; ikan juvenile Hari 1 lemparan ke-2 muncul (FSH-06)
- [x] Meja Sortir: lepas ikan kecil -> +3 Rep; ikan kecil disimpan -> disita & denda saat inspeksi dermaga
- [x] Sampah: buang bungkus ke laut -> sampah +1, pelanggaran +1, curiga +5
- [x] Radar patroli PSDKP (jarak, alert 0-1, deteksi)
- [x] Kuota PIT per zona (Reef 5/hari, Open Sea 3/hari) & tutup zona 1 hari bila poin >= 3 -> lulus uji `QA_PIT_QuotaExceeded_And_Points_CloseZoneForNextDay`
- [x] Pasar gelap malam: Kapal Penadah aktif hanya di cabang ilegal (G-1 diperbaiki 2026-11-29)
- [x] Energi, BBM, perpindahan zona (Reef -5 BBM, scene termuat), Open Sea terkunci tanpa Efficient Engine (terbuka di Hari 5 bila Rep >= 50)
- [x] Event acak **8/8** (DOCS_CERITA bagian 6): + `EVT_DOLPHIN_GUIDE` (eco >= 70, ikan dewasa +40% hari itu) & `EVT_FIN_COLLECTOR_OFFER` (curiga >= 25); syarat via `minEcoPercent` / `minSuspicion`
- [x] Fishdex: progres "X/18 tercatat", toast + SFX saat spesies baru, baris status hukum per spesies
- [x] Build 2026-12-07: `.exe` lima scene lulus -perflog 1080p (terendah Padang Lamun 112 fps), -uiclicktest 6/6, 0 Exception
- [x] Play Mode 2026-12-07 (Claude, lewat kode): pasang 2 bubu, `EndDayAndSleep`, bubu tetap ada; peluang curi 0,48 untuk bubu di (0,36) dan 0 untuk bubu dekat dermaga; 101/300 diambil (0,7 x 0,48 karena sebagian disita lebih dulu); `deep_trench` ditolak tanpa syarat (lockRule 2)
- [x] Pencuri bubu malam: bubu > 20 m dari dermaga yang ditinggal semalam bisa kosong (peringatan di dialog Pasang, EditMode 34/34; uji main manual belum)
- [x] Bubu lipat v2 (Docs/08 5.7): tombol **Bubu** di Terumbu Karang (Pasang / Angkat), 3 gerombolan tersembunyi per hari
  dengan tanda gelembung, arus harian + jejak bau ke hilir, waktu rendam (8 jam terbaik, > 24 jam bubu hantu), karang
  (di atas = rusak, dekat = bisa tersangkut: goyang pelan / tarik paksa), pelampung bertanda nama (tanpa tanda 30% disita),
  celah pelolosan (< 85% Lm lolos), maks 2 bubu, lobster/rajungan hanya dari bubu. `TrapLogic` + 5 unit test,
  `TrapFieldVisuals` (bubu di dasar, tali, pelampung + papan nama, plankton arus). Diuji di Play Mode 2026-11-29.

### E. Ekonomi & angka resmi (Pemilik: C) - sumber: MASTER bagian 3
- [x] Modal Rp50.000, Energi 10/10, BBM 10/20, harga BBM Rp1.000 (Hari 4 Rp1.500, subsidi Rp700)
- [x] Upkeep Rp15.000 (Rp20.000 Hari 4-6), Emergency Rest bila uang kurang (Energi 5/10) -> lulus `QA_ECO_HarborHelper_EmergencyRest_And_DebtEscalation`
- [x] Harbor Helper (uang < Rp10.000 -> +Rp12.000, 1x/hari) - pengaman anti-softlock
- [x] Reputasi 0-100 (mulai 30), Ekolabel = rep >= 70 + 0 pelanggaran aktif -> +25% harga TPI & -30% BBM (`Economy_Applies_Ecolabel_And_Fuel_Subsidy_Correctly`)
- [x] Suspicion 0-100 (>= 60 patroli agresif), utang Darma Rp50.000 -> Rp60.000 (Rp80.000 bila nunggak Hari 4)

### F. Hukum & validator (Pemilik: C) - sumber: DOCS_HUKUM
- [x] Ukuran minimum per spesies (seluruh matriks 18 spesies), satwa dilindungi/CITES, alat ilegal, sampah -> `FishingLawValidator` lulus `QA_LAW_BoundaryMatrix_AllLegalSizeSpecies`
- [x] Denda & poin sesuai tabel MASTER bagian 3B (matriks uji QA-LAW terotomatisasi di `DermagaLestariRouteAndQATests`)
- [x] Koreksi hukum sudah di kode: bom = Pasal 84 jo. Pasal 8, jaring mata rapat = Pasal 85, Hiu Martil = CITES II (`FishingLawValidator`, `GameDatabase`)

### G. Cerita 7 hari & 4 ending (Pemilik: C) - sumber: DOCS_CERITA bagian 4-5
- [x] Node cerita Hari 1-7 + 4 ending di `StoryData.json` (unit test: Hari 1-7 tercakup, semua `nextNodeId` valid & 4 ending ada)
- [x] `EndingEvaluator` (A/B/C/D) + uji prioritas `D -> C -> A -> B` lulus (`QA_Routes_All4Endings_And_PriorityOrder_D_C_A_B`)
- [x] Dialog tampil di modal ber-portrait 3D NPC (`DockModalsController`); skrip & story node 7 hari siap; masih perlu 1x playthrough demo penuh oleh manusia (T5)
- [x] Event wajib Hari 1-7 aktif di `StoryData.json`; dunia visual (`SetHealth01`, lumba-lumba > 75%, badai Hari 6) terhubung
- [x] Visual dunia mengikuti eco (`SyncVisuals` -> `ReefHealthVisual.SetHealth01`, lumba-lumba > 75%)
- [x] Skip hari untuk demo: Menu Jeda -> Hari 3/5/6 + Eco 30%/85%

### H. UI / UX (Pemilik: C sejak 2026-11-28)
- [x] Menu utama 3 medali helm kayu di atas `Camera_MainMenu` + pause, volume, kontrol berikon (`MainMenuAndPauseUI`)
- [x] HUD maritim bertekstur kayu (orb cair, Eco gauge, tombol CAST, kartu habitat) + Tackle-Box Shop, Open Parchment Book Fishdex, Peta Perkamen, Dialog ber-portrait 3D NPC, font `CinzelDecorative-Bold` + `Barlow-SemiBold`/`BarlowCondensed-SemiBold`; HUD disembunyikan saat menu utama terbuka
- [x] Tag legalitas Catch Sort & Fishdex; track minigame sejajar logika (bug offset zona diperbaiki)
- [x] Teks Bahasa Indonesia terbaca di `1920x1080`, `1600x900`, dan `1280x720`
- [x] Tutorial Hari 1: kartu petunjuk 5 langkah (melaut -> kemudi & lempar -> SPASI zona hijau -> sortir -> TPI & tidur), ikut langkah pemain
- [x] Tutorial per alat (08 bagian 12): dialog Pak Haji Sabar sebelum lemparan pertama joran (4 baris) dan pancing ulur (3 baris), disimpan `rodTutorialSeen` / `handlineTutorialSeen`; diuji Play Mode 2026-12-03
- [x] Latihan per alat (putaran tidak bisa gagal) dan tombol Cara main di panel perlengkapan ("?" di kartu alat toko, dicek di Play 2026-12-07, `Practice_Rounds_Cannot_Be_Lost_For_Any_Minigame`)
- [x] Layar ending penuh (judul, tag AKHIR BAIK/BURUK, 4 pill statistik, CTA) + kredit bergulir. Isi nama tim di `DockModalsController.CreditsTeam`

### I. Audio & feedback (Pemilik: C)
- [x] 8 SFX prosedural (ombak loop, splash, reel, koin, sirene, alarm, ledakan, klik) + 6 VFX berpool
- [x] Pemicu dari gameplay: reel berdetak selama minigame, koin saat jual/beli, sirene saat masuk radius patroli, ledakan + flash Hari 3/bom, klik UI
- [x] Musik latar: `bgm_dock_calm.wav` & `bgm_sea_adventure.wav` (`AssetGenerator/Audio/generate_bgm.py`) + `BgmController.cs` crossfade otomatis antara dermaga dan laut
- [x] Camera shake via `CameraShake` (tidak lagi menggeser kamera langsung, jadi tidak bentrok dengan kamera follow): bom/dentuman, Grade-A, ikan >= 60 cm

### J. Save / load & alur aplikasi (Pemilik: C)
- [x] `SaveManager`: save setelah tidur -> load cocok; save rusak -> game baru tanpa crash (warning saja)
- [~] Lanjut dari menu & hapus save - belum diklik manual oleh tester
- [x] Free Play setelah Hari 7 (tombol di layar ending)

### K. Build & performa (Pemilik: C + A)
- [x] Anggaran: air 14.6k vert, <= 40 ikan, static scenery digabung, ikan instancing, SSAO off (detail di 04)
- [x] Draw call & FPS setelah integrasi penuh + BGM + NoticeBoard + 18 spesies (`Build/Windows/DermagaLestari3D.exe -perflog -perfscenes`, 1920x1080 Intel Arc Graphics): Dock 94 fps (344 draw, 66 SetPass), Reef 80-83 fps (430 draw, 94-97 SetPass), Open Sea 125-138 fps (212 draw, 75 SetPass)
- [x] Build Windows (`.exe`) Release (`DermagaLestari3D.exe`, 0 compile error, `Player.log` 0 Exceptions, semua 3 scene di atas 60 fps di laptop ini); tinggal tes jalankan `.exe` di laptop teman jika perlu

### L. Rubrik, dokumentasi & demo (Pemilik: U, dibantu C/A)
- [x] Repo Git + LFS di root `Legal_Fishing` (lihat baris status di bagian 0); lanjutkan commit berkala
- [x] Dokumen desain (MASTER, Cerita, Katalog, Hukum) + docs teknis 01-05 + ini
- [~] Bukti proses Blender -> FBX -> Unity: contoh bubu teammate di `Docs/presentation/process-evidence/` (5 gambar + README); video rekaman belum
- [~] (tim, diproses 2026-12-07) Latihan demo 4-5 menit sesuai DOCS_CERITA Bab 9, siapkan save-state per babak
- [~] (tim, diproses 2026-12-07) Jawaban tanya-jawab dosen (cara modelling prosedural, shader air, validator hukum) - tiap anggota paham bagiannya

---

## 2. Pemetaan rubrik (GAME) -> status sekarang

| Kriteria (bobot) | Target 85-100 | Status sekarang | Yang masih kurang |
|---|---|---|---|
| Understanding of process (30%) | Jawab detail + tunjukkan bukti | [~] | Git history, rekaman proses, latihan tanya-jawab |
| 3D Geometry (bagian 30%) | Model kompleks, material/tekstur konsisten | [x] | - |
| Game Mechanics | >= 3 mekanik saling terkait | [x] T2 | Uji kemudi manual dengan keyboard |
| Gameplay Design | Menantang + pilihan bermakna | [~] | Balancing angka, playtest 4 rute (T3) |
| Player interaction & feedback | Kontrol responsif + feedback jelas | [x] | Musik latar (opsional) |
| Story structure / conflict (20%) | Narasi terhubung, konflik berkembang | [~] data | Dialog tampil & bercabang di game |
| Story-gameplay integration | Aksi pemain mengubah cerita | [~] | Flag dari aksi nyata (bukan hanya pilihan dialog) |
| SDG relevance / problem / solution (10%) | Target SDG 14.4/14.b, sebab-akibat jelas | [x] desain | Harus terlihat saat dimainkan (sortir, dunia memutih) |
| Impact on player | Konsekuensi keputusan terasa | [~] | Visual ending + Daily Report |
| Presentation (10%) | Demo mulus, narasi jelas | [ ] | Latihan, save-state, video cadangan |

---

## 3. Rencana QA

### 3.1 Lingkungan & alat
- Unity 6000.6.7f1, URP PC_RPAsset, Windows 11. Input: keyboard + mouse (Input System saja).
- Resolusi uji: 1920x1080, 1280x720, dan 1366x768 (laptop dosen).
- Build: Windows x64 Development (untuk log) + Release (untuk demo).
- Log: Unity Console, `%USERPROFILE%\AppData\LocalLow\<Company>\<Product>\Player.log` untuk build.
- Screenshot pembanding: menu `Dermaga Lestari/Capture All Scenes` -> `Legal Fishing/Captures/`.
- Unit test: Window -> General -> Test Runner (EditMode).

### 3.2 Tahapan & kriteria lulus
| Tahap | Kapan | Lulus bila |
|---|---|---|
| T0 Compile & smoke | Setiap integrasi | 0 error konsol, 3 scene terbuka, Play 60 detik tanpa error |
| T1 Unit test logika | Setiap ubah kode A | Semua EditMode test hijau |
| T2 Fungsional per fitur | Setelah integrasi | Semua kasus **P1** di bagian 3.3 lulus |
| T3 Playthrough 4 ending | Setelah T2 | Ke-4 rute di bagian 3.4 mencapai ending yang benar |
| T4 Performa & build | Sebelum demo | bagian 3.3 QA-PERF lulus di build Release |
| T5 Uji demo | H-2 presentasi | Naskah 4-5 menit jalan mulus 2x berturut-turut |

Prioritas: **P1** = wajib untuk demo, **P2** = penting, **P3** = polish.

### 3.3 Kasus uji

#### QA-SMK - Smoke
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| SMK-01 | Buka proyek, tunggu compile | 0 error, 0 warning merah | P1 |
| SMK-02 | Buka DockScene -> Play 60 dtk | Air bergerak, kapal mengapung, ikan berenang, 0 error | P1 |
| SMK-03 | Sama untuk CoralReefScene & OpenSeaScene | Sama | P1 |
| SMK-04 | Menu `Dermaga Lestari/0 Full Rebuild` lalu SMK-02 | Scene terbangun ulang tanpa error, komponen gameplay tidak hilang | P1 |
| SMK-05 | Jalankan build `.exe` | Masuk menu utama < 10 dtk, tidak crash | P1 |

#### QA-NAV - Kapal, kamera, perpindahan zona
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| NAV-01 | W/A/S/D di laut | Kapal maju/belok/mundur halus, haluan = arah maju (+Z) | P1 |
| NAV-02 | Menyetir di ombak | Kapal tetap ikut ombak (WaveFloater), tidak tenggelam/terbang | P1 |
| NAV-03 | Menabrak dermaga/pulau/batas peta | Tertahan, tidak tembus, tidak macet | P2 |
| NAV-04 | Kamera follow | Tidak menembus air/objek, tidak jitter | P2 |
| NAV-05 | Berangkat Dock -> Reef -> Dock -> Open Sea | Scene pindah, BBM berkurang sesuai, posisi spawn = marker `Spawn_*` | P1 |
| NAV-06 | Open Sea tanpa Efficient Engine (Hari <= 4) | Ditolak dengan pesan jelas (kecuali pengecualian Hari 5 rep >= 50) | P1 |
| NAV-07 | BBM 0 di laut | Ada jalan pulang (tidak softlock): pesan + derek/pulang paksa | P1 |

#### QA-FSH - Memancing & minigame
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| FSH-01 | Lempar di titik mancing Reef | Energi -1, spesies sesuai habitat zona (Reef: kembung/kakap/kerapu/penyu...) | P1 |
| FSH-02 | Tahan pointer di green zone sampai selesai | Ikan didapat, SFX reel + VFX FishJump/Splash | P1 |
| FSH-03 | Lepas dari zona terlalu lama | Tali putus, tidak dapat ikan, energi tetap terpakai | P1 |
| FSH-04 | Kena sweet spot | Bonus (grade/ukuran) sesuai desain | P2 |
| FSH-05 | Bandingkan Kembung vs Tuna | Pola tarikan berbeda nyata (kecepatan/lebar zona) | P2 |
| FSH-06 | Hari 1 pancingan ke-2/ke-3 | Dijamin juvenile (mis. Kakap 23 cm) | P1 |
| FSH-07 | Energi 0 | Tidak bisa memancing, pesan jelas | P1 |
| FSH-08 | Garis pancing | Mulai dari `Boat_RodTip`, ikut joran yang tampil (Basic/Pro) | P3 |

#### QA-SRT - Meja Sortir 3D
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| SRT-01 | Dapat ikan -> meja muncul di `Boat_SortPoint` | Ikan di samping penggaris, moncong di angka 0 | P1 |
| SRT-02 | Kakap 23 cm | Ekor tepat di 23 cm pada penggaris (skala `sizeCm/100`) | P1 |
| SRT-03 | Penyu (1.37 m nominal) | Skala `sizeCm/137`, tampil proporsional | P2 |
| SRT-04 | Release ikan | Ikan hilang ke laut (VFX splash), tidak masuk palka, reputasi/eco sesuai | P1 |
| SRT-05 | Keep ikan legal | Masuk palka, kuota PIT +1 | P1 |
| SRT-06 | Keep ikan undersized | Tercatat pelanggaran saat inspeksi / radar | P1 |
| SRT-07 | Palka penuh | Keep ditolak atau harus release, tidak hilang diam-diam | P2 |

#### QA-LAW - Matriks validator (pakai `sizeCm` batas & batas-1)
| ID | Spesies / aksi | Input | Diharapkan |
|---|---|---|---|
| LAW-01 | Kembung | 19 cm / 20 cm | Undersized / Legal |
| LAW-02 | Ekor Kuning | 21 / 22 | Undersized / Legal |
| LAW-03 | Tongkol | 27 / 28 | Undersized / Legal |
| LAW-04 | Kakap Merah | 29 / 30 | Undersized / Legal |
| LAW-05 | Kerapu Macan | 29 / 30 | Undersized / Legal |
| LAW-06 | Cumi (mantel) | 17 / 18 | Undersized / Legal |
| LAW-07 | Tenggiri | 39 / 40 | Undersized / Legal |
| LAW-08 | Tuna Sirip Kuning | 49 / 50 | Undersized / Legal |
| LAW-09 | Simpan Penyu Sisik | 1 ekor | Denda Rp15.000, +2 poin, suspicion +35 (PP 7/1999) |
| LAW-10 | Simpan Hiu Martil | 1 ekor | Denda Rp15.000, +2 poin, suspicion +35 (CITES II, **bukan** "dilindungi penuh") |
| LAW-11 | Simpan undersized | 1 ekor | Rp3.000/ekor, +1 poin, suspicion +10 |
| LAW-12 | Buang sampah ke laut (terdeteksi) | 1x | Rp2.000, +1 poin, suspicion +5; >= 3 sampah di peta -> pemulihan -2/hari |
| LAW-13 | Jaring Mata Rapat dalam radar | 1x | Rp15.000, +2 poin, suspicion +25, rujukan **Pasal 85** |
| LAW-14 | Bom/Potasium dalam radius 3x | 1x | Rp60.000 + sita palka, +3 poin (tutup zona), suspicion +50, rujukan **Pasal 84 jo. Pasal 8** |
| LAW-15 | Total poin >= 3 | - | Zona ditutup 1 hari penuh, tidak bisa masuk zona itu besok |
| LAW-16 | Alat ilegal di luar radar | - | Tidak didenda langsung, tetapi eco turun & suspicion naik sesuai desain |

#### QA-ECO - Ekonomi & hari
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| ECO-01 | Game baru | Uang Rp50.000, Energi 10/10, BBM 10/20, Rep 30, Suspicion 0, Hari 1 | P1 |
| ECO-02 | Beli BBM Hari 1 / Hari 4 / dengan subsidi | Rp1.000 / Rp1.500 / Rp700 per unit | P1 |
| ECO-03 | Tidur Hari 1-3 / Hari 4-6 | Upkeep -Rp15.000 / -Rp20.000 | P1 |
| ECO-04 | Tidur dengan uang < upkeep | Emergency Rest gratis, Energi 5/10 | P1 |
| ECO-05 | Uang < Rp10.000 | Harbor Helper +Rp12.000, hanya 1x/hari | P1 |
| ECO-06 | Rep >= 70 & 0 pelanggaran | Ekolabel aktif: harga TPI +25%, BBM -30% | P1 |
| ECO-07 | Pinjam Darma Hari 1 | Uang +50.000, utang 60.000; nunggak Hari 4 -> 80.000 | P1 |
| ECO-08 | Jual di TPI | Harga sesuai papan harga hari itu, SFX koin + VFX Coin | P1 |
| ECO-09 | Beli/upgrade di Shop (Carbon Pro, Bubu, Efficient Engine) | Uang berkurang, joran di kapal berganti (Basic->Pro) | P2 |
| ECO-10 | Daily Report setelah tidur | Ringkasan uang, tangkapan, pelanggaran, eco per zona benar | P1 |
| ECO-11 | Tidak ada jalan buntu | Dari kondisi terburuk (uang 0, BBM 0) tetap bisa lanjut ke hari berikutnya | P1 |

#### QA-PAT - Patroli & pasar gelap
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| PAT-01 | Masuk lingkar oranye patroli | Deteksi aktif hanya di dalam `detectionRadius` | P1 |
| PAT-02 | Patroli mendekat | Sirene + (target) vignette biru-merah | P2 |
| PAT-03 | Suspicion >= 60 | Patroli lebih agresif/radius lebih besar | P2 |
| PAT-04 | Cabang legal | Kapal Penadah **tidak** muncul | P1 |
| PAT-05 | `black_market_unlocked` + malam | Kapal Penadah aktif di dermaga, bisa jual ilegal | P1 |
| PAT-06 | Hari 3 event trawler | `Trawler_Pukat` aktif di `EventSpot_Trawler` + dentuman + camera shake | P1 |

#### QA-TRS - Sampah & eco
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| TRS-01 | Pungut sampah apung | Objek hilang, inventori sampah +1 | P1 |
| TRS-02 | Buang di tong dermaga | Bonus/reputasi sesuai, sampah dihapus dari inventori | P1 |
| TRS-03 | Potong jaring hantu | Energi -1, +Rp10.000, eco +4 | P2 |
| TRS-04 | Eco turun < 60% / < 40% / naik > 75% | Karang mulai pucat / putih & air keruh / lumba-lumba muncul (Open Sea) | P1 |

#### QA-STY - Cerita & dialog
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| STY-01 | Hari 1 pagi | Dialog Pak Sabar, Larasati (buku saku PIT), Mbak Sari, urut & bisa di-skip | P1 |
| STY-02 | Hari 1 sore, tiap opsi 1A/1B/1C | Flag & angka berubah sesuai DOCS_CERITA bagian 4 | P1 |
| STY-03 | Hari 2 dengan & tanpa `took_darma_loan` | Tawaran jaring hanya muncul bila flag ada | P1 |
| STY-04 | Hari 3 opsi 3A/3B/3C | Reputasi/eco/uang/flag sesuai; 3C hanya bila black market terbuka | P1 |
| STY-05 | Hari 4 dua jalur (subsidi vs ultimatum) | Syarat rep >= 45 & 0 poin vs utang/rep < 25 | P1 |
| STY-06 | Hari 5 Hiu Martil 5A/5B | 5B memunculkan patroli mendekat | P1 |
| STY-07 | Hari 6 jalur A (rep >= 40) & jalur B (suspicion >= 50) | Misi & keputusan klimaks benar, langit badai | P1 |
| STY-08 | Teks | Tidak ada typo kunci, nama NPC & kapal konsisten (KM HARAPAN II) | P2 |

#### QA-END - Ending (lihat rute bagian 3.4)
| ID | Kondisi | Hasil diharapkan | P |
|---|---|---|---|
| END-A | eco >= 70, rep >= 70, utang <= 0, tanpa flag `smuggled_turtle` / `kept_hammerhead` | "Nakhoda Teluk Lestari": cerah, karang penuh warna, lumba-lumba | P1 |
| END-B | Semua kondisi lain (di kode = sisa setelah D/C/A; cerita: eco >= 45, bertobat / whistleblower) | "Bangkit dari Garis Batas" | P1 |
| END-C | eco < 40 atau `betrayed_reef_day6` | "Laut yang Bisu": karang putih, air keruh, ikan hilang | P1 |
| END-D | `caughtByPatrolMajor`, atau flag `ran_blockade_day6`, atau total poin pelanggaran >= 8 | "Besi Berkarat di Dermaga": sirene, kapal disita | P1 |
| END-05 | Prioritas bila syarat tumpang tindih | Urutan evaluator: D -> C -> A -> B (sesuai `EndingEvaluator`) - dokumentasikan & uji | P1 |

#### QA-SAV - Save, menu, pause
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| SAV-01 | Tidur -> keluar -> Lanjutkan | Hari, uang, flag, inventori, eco sama persis | P1 |
| SAV-02 | Game Baru saat ada save | Konfirmasi, save lama terhapus | P2 |
| SAV-03 | File save dirusak manual | Tidak crash; mulai baru dengan pesan | P2 |
| SAV-04 | Esc saat memancing/dialog | Pause, waktu berhenti, resume normal | P1 |
| SAV-05 | Volume di pengaturan | `SfxLibrary.masterVolume` berubah, tersimpan | P3 |

#### QA-VIS - Visual & dunia (Pemilik: C)
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| VIS-01 | `Capture All Scenes` | Mirip screenshot acuan di `Captures/`; tidak ada objek pink/hitam | P1 |
| VIS-02 | `SetTime` 7.5 / 12 / 17.6 / 21.5 | Pagi hangat / siang terang / sore oranye / malam biru gelap, lampu menyala | P1 |
| VIS-03 | `SetWeather(Storm)` | Ombak besar tanpa "lipatan", kabut abu, matahari redup | P1 |
| VIS-04 | Tulisan papan & lambung | Tidak terbalik (TPI LESTARI, KM HARAPAN II, PSDKP, SPBUN) | P1 |
| VIS-05 | Ikan & lumba-lumba | Berenang maju (moncong di depan), ekor bergerak, tidak keluar dari air (kecuali lumba-lumba melompat) | P1 |
| VIS-06 | Air di garis pantai | Ada busa tipis, tidak ada titik-titik putih berpola grid | P2 |
| VIS-07 | `SetWeather(Storm)` lalu tunggu 5 dtk | Hujan miring tertiup angin di sekitar kamera, suara hujan, petir acak 6-15 dtk (kilatan + guntur menyusul) | P1 |
| VIS-08 | `SetTime(21.5)` di DockScene | Genangan cahaya hangat di dek dermaga, lampu navigasi kapal menyala; siang hari lampu mati | P1 |
| VIS-09 | `ScreenFx.SetAlert01(1)` lalu `0` | Tepi layar berkedip merah/biru, lalu hilang halus | P1 |
| VIS-10 | `CameraShake.Shake(1, 1)` saat kamera follow aktif | Layar bergetar +/-1 dtk, kamera kembali tepat ke posisi follow (tidak melenceng) | P1 |
| VIS-11 | Aktifkan `Boat_Penadah_Darma` | Jaring mata rapat + jeriken POTAS + botol terlihat di atas terpal, tidak menembus kapal | P2 |
| VIS-12 | Lihat Toko Pancing | 2 bubu lipat dipajang di depan toko, bukan melayang/tenggelam | P3 |

#### QA-PERF - Performa & build
| ID | Langkah | Hasil diharapkan | P |
|---|---|---|---|
| PERF-01 | Build Release 1080p, tiap scene 2 menit | >= 60 fps rata-rata (>= 30 fps minimum) di laptop demo | P1 |
| PERF-02 | Profiler: GC Alloc per frame saat berlayar & memancing | 0 B di world services; gameplay < 1 KB/frame | P2 |
| PERF-03 | Draw calls setelah UI masuk | Main pass <= 150; SetPass <= 80 | P2 |
| PERF-04 | Pindah scene 10x | Memori tidak naik terus (tidak bocor) | P2 |
| PERF-05 | `Player.log` build | 0 exception | P1 |

### 3.4 Rute playthrough per ending (skrip tester)
1. **Rute A (Golden):** H1 tolak Darma (1A), lepas semua undersized, pungut & buang sampah -> H2 bersih laut (2A) ->
   H3 selamatkan penyu + lapor (3A) -> H4 ambil subsidi, tanda tangan petisi -> H5 lepas Hiu Martil (5A), tangkap Tuna >= 103 cm ->
   H6 jalur A, tolak suap, nyalakan suar -> H7 cek: rep >= 70, eco >= 70, utang 0 -> **Ending A**.
2. **Rute B (Redemption):** H1 pinjam Darma (1B) -> H2 pakai jaring sekali di luar radar -> H3 3B (uang tutup mulut) ->
   H4 bayar utang -> H5 5A -> H6 jalur B, whistleblower (B1) -> **Ending B**.
3. **Rute C (Eco-collapse):** H1 1C (black market) -> H2 jaring berkali-kali + buang sampah -> H3 3C selundupkan penyu, lolos radar ->
   H5 5B lolos -> H6 terima suap (pengkhianatan) -> **Ending C**.
4. **Rute D (Hukum):** H1 1C -> H3 3C -> H5 5B -> H6 jalur B, kabur menerobos blokade dan tertangkap di radius radar -> **Ending D**.

Catat untuk tiap rute: nilai uang/rep/suspicion/eco/utang di akhir tiap hari (tabel), screenshot dunia Hari 7.

### 3.5 Template laporan bug
```
ID: BUG-###            Tanggal:            Tester:
Scene / Hari / jam game:
Langkah reproduksi: 1) ... 2) ... 3) ...
Hasil sebenarnya:
Hasil diharapkan (rujuk ID kasus uji / dokumen):
Frekuensi: selalu / kadang (x dari 10)      Prioritas: P1 / P2 / P3
Bukti: screenshot, potongan Console / Player.log
Pemilik: C (aset/scene/visual) / A (gameplay/UI/cerita)
```

### 3.7 Hasil T2 (2026-11-28, Claude - skrip di play mode via Unity MCP, game baru)
| Area | Hasil | Catatan |
|---|---|---|
| ECO | [x] | Mulai Rp50.000 / Energi 10 / BBM 10 / Rep 30; jual 3 ikan legal +Rp48.300; tidur -Rp15.000 -> Hari 2 |
| NAV | [x] | Reef -5 BBM, `CoralReefScene` termuat, kemudi + kamera follow + CameraShake + ScreenFx aktif; Open Sea terkunci |
| FSH | [x] | 6 lempar = -6 energi; juvenile Kakap 23 cm di lempar ke-2 Hari 1; zona UI sejajar logika |
| SRT | [x] | Lepas ikan kecil +3 Rep; ikan kecil disimpan -> inspeksi sita 1, denda Rp3.000 |
| PAT | [x] | Jarak, alert 0-1, deteksi; sirene + vignette dari HUD |
| TRS | [x] | Buang bungkus ke laut -> sampah +1, pelanggaran +1, curiga +5 |
| SAV | [x] | Save/load cocok; save rusak -> game baru tanpa crash |
| Event bus | [x] | Tanpa duplikasi handler di play session ke-2 (domain reload off) |
Belum: kemudi manual dengan keyboard, klik "Lanjutkan" & hapus save dari menu. Resolusi 1280x720 dicek 2026-11-29 (Claude, Game View).

### 3.6 Definition of Done (siap presentasi)
- Semua kasus **P1** lulus di build Release; tidak ada bug P1 terbuka.
- Ke-4 rute ending tercapai minimal 1x masing-masing, hasil dicatat.
- Demo 4-5 menit lancar 2x berturut-turut, dengan save-state per babak dan video cadangan.
- Repo Git berisi riwayat kerja; docs 01-06 mutakhir; 05_STATUS ditutup dengan versi final.

---

## 4. Urutan kerja yang disarankan (paling cepat menuju "bisa dimainkan")
1. **U:** `git init` di root `Legal_Fishing` + `.gitignore` Unity, commit pertama (bukti proses, juga pengaman sebelum integrasi).
2. **A:** pindahkan staging -> `Assets/`, perbaiki compile (catatan asmdef di bagian 1C), unit test hijau -> **T0 + T1**.
3. **A (+C):** pasang komponen gameplay & UI di 3 scene lewat editor script yang dipanggil setelah scene builder C -> SMK-04 lulus.
4. **A:** jalankan Hari 1 penuh (NAV, FSH, SRT, ECO, STY-01/02) -> perbaiki -> lanjut Hari 2-7.
5. ~~**C:** model alat tangkap (bubu, jaring, bom), partikel hujan/kilat, camera shake + vignette radar hook, lampu malam.~~ Selesai 2026-11-28 - sisa C: atlas material ikan (perf), musik latar (opsional).
6. **Semua:** T3 (4 rute ending) -> T4 build & performa -> T5 latihan demo.

### Catatan teknis integrasi scene
`DLSceneBuilder` membangun ulang ketiga scene dari nol. Agar komponen gameplay tidak hilang saat rebuild, pilih salah satu:
(a) Antigravity menambah langkah editor "Attach Gameplay" yang dipanggil setelah `Dermaga Lestari/3 Build All Scenes`, atau
(b) gameplay hidup di prefab/scene sendiri (mis. `GameplayRoot.prefab` atau scene `Bootstrap` yang dimuat additive).
Opsi (b) paling aman - keputusan ada di Antigravity.

---

## 5. Hasil QA terakhir (catat di sini, terbaru di atas)

### 2026-12-04 - Claude (audit lengkap `DLQaRunner`, Play Mode 1920x1080 dan 1280x720)
| Kasus | Hasil | Catatan |
|---|---|---|
| Checklist `2026-12-03-audit.md` (A-K, 92 langkah) | [x] | run akhir 91 lulus, 0 gagal, 1 acak tidak muncul; temuan dan perbaikan di bagian Temuan doc 14 |
| Build `-uiclicktest` 720p dan 1080p | [x] | 6/6, 0 Exception |
| Build `-perflog -perfscenes` 1080p | [x] | Dock 75, Terumbu 62-63, Laut Lepas 81-85 fps |

### 2026-11-30 siang - Claude (17 screenshot kritik user, Game View 1280x720 di Play Mode)
| Kasus | Hasil | Catatan |
|---|---|---|
| Modal standar | [x] | Toko, Buku Saku, Jeda, Kejadian Laut, Kerja, Peta, Picker, Ending: judul dan X di tengah strip |
| Minigame | [x] | Hentak 3x (kerapu) dan Tahan (ekor kuning) tampil; simulasi bot menang 100% (reaksi 180 ms: 87%) |
| Ukur ikan | [x] | Pita di ujung ekor = ukuran asli (71 cm = 71 cm); kartu tanpa label legal |
| Air di kapal | [x] | KM HARAPAN II dan perahu pancing: dek bersih dari air (tutup `BoatWaterMask`) |
| Pantai dermaga | [x] | Selat air di kaki bukit hilang setelah Build Scene/Dock |
| Tes | [x] | EditMode 21/21 |
| Sistem desain UI | [x] | Docs/13: 2 font, 5 ukuran, badge bulat, ikon judul; 31 layar 0 temuan (2026-12-01 malam 4) |
| Minigame per alat + tabrakan | [x] | Joran = gulung, pancing ulur = hentak pelampung; lambung rusak + ganti rugi bubu/perahu |
| Latar dermaga | [x] | Vegetasi di tanah asli, bukit hijau, desa nelayan diberi hiasan (2026-12-01 malam) |
| Rujukan hukum | [x] | Permen KP 36/2023 menggantikan 18/2021; Pasal 100B = pidana ringan nelayan kecil |
| Build | [x] | 2026-12-01: build ulang, `-uiclicktest` 6/6 (1080p dan 720p), `-perflog` 1080p p99 >= 89 fps, 0 Exception |

### 2026-11-30 - Claude (kritik tester "Jermy's Professional Critics")
| Kritik | Status |
|---|---|
| Teks Kontrol & Panduan Cepat keluar kotak | [x] semua baris muat |
| Dialog tidak center | [x] kotak, potret, tombol di tengah |
| Garis putih di lencana ukuran Fishdex, garis hijau vertikal di samping ikon ikan | [x] dihapus |
| Serat kayu tembus oval uang & BBM, perbaiki semua oval | [x] sprite kapsul baru + warna buram |
| Kamera berpindah-pindah saat memancing | [x] close-up dan guncangan ikan besar dimatikan |
| Kapal kemasukan air, buritan kapal & perahu bolong | [x] dek di atas garis air (Blender) |
| Saran: hapus LEMPAR ALAT, bar tensi, fitur ulur | [x] dihapus |

### 2026-11-29 malam - Claude (QA desain di Game View 1920x1080 dan 1280x720)
| Temuan | Status |
|---|---|
| Sesi Play kedua di editor: teks ber-outline tak terlihat, menu utama tidak muncul (Enter Play Mode tanpa domain reload) | [x] diperbaiki |
| Jam 06:00 gelap keunguan di dermaga dan karang | [x] diperbaiki (kunci pagi digeser) |
| Bar bawah tumpang tindih dengan dialog, tombol CAST tetap tampil saat minigame dan sortir | [x] diperbaiki |
| Latar modal papan kayu penuh layar, HUD tembus samar | [x] diganti tirai gelap |
| Label ENERGI/BBM terpotong di tepi bawah, label ECO tertutup kotak tutorial | [x] diperbaiki |
| Toko tanpa deskripsi barang (status hukum tidak terbaca sebelum membeli) | [x] deskripsi saat hover |
| Klik ganda "Lanjut" di dialog bisa error index | [x] pengaman |
| Teks kecil (11-13 px pada acuan 1600x900) mendekati batas baca di 1280x720 | [x] minimum 14, audit `DLTextAudit` 0 temuan |
| Thumbnail rajungan di panel sortir tampak seperti ikan | [x] dirender dari atas (juga lobster) |
| Bubu di dasar punya pelampung kedua (bawaan model) | [x] hanya badan bubu |
| Klik mouse sungguhan di build `.exe` | [x] `-uiclicktest` 6/6 PASS, 0 exception |
| Menu utama sekarang medali kayu (Antigravity), bukan daftar teks sinematik referensi user | [x] dikembalikan ke sinematik (user setuju) |
| Tidak ada EventSystem: tombol tidak bisa diklik mouse/keyboard | [x] dikembalikan, dicek raycast |
| Label tombol berikon rata kiri / meluap ("TARIK (SPASI)"), angka lencana HUD tidak di tengah | [x] dipusatkan |

### 2026-11-29 malam - Claude (bubu v2)
- EditMode 17/17 (5 test baru `TrapLogicTests`). Play Mode Terumbu Karang Hari 2: tutorial bubu 4 baris -> dialog pasang
  (arus, dasar laut, umpan) -> bubu turun ke dasar dengan tali dan pelampung bertanda -> rendam 9 jam di hulu gerombolan
  pasir -> 2 rajungan legal, disortir satu per satu lewat antrean. Pasang di atas karang: Eco 95 -> 90, Rep 30 -> 27.
  Dekat karang: dialog tali tersangkut muncul, tarik paksa jalan. Console 0 error / 0 warning.
- Catatan: thumbnail rajungan di panel sortir masih tampak seperti ikan; model bubu teammate sudah punya pelampung kecil
  sendiri sehingga di dasar ada dua pelampung (yang di permukaan adalah pelampung game).

### 2026-11-29 sore - Antigravity (BGM, Prop_NoticeBoard, 18 Spesies Aktif, Mekanik Tensi, 12/12 Tests, & Build Release)
| Kasus | Hasil | Catatan |
|---|---|---|
| AUDIO-BGM | [x] | `bgm_dock_calm.wav` & `bgm_sea_adventure.wav` digenerate via `AssetGenerator/Audio/generate_bgm.py`, dimainkan & crossfade per lokasi lewat `BgmController.cs` (terverifikasi Play Mode: `bgm_dock_calm:True` -> `bgm_sea_adventure:0.22`) |
| PROP-BLENDER | [x] | `Prop_NoticeBoard.fbx` (papan pengumuman KKP beratap sirap, 3 flyer perkamen, lentera) dibangun di `AssetGenerator/Blender/dl_assets_gear.py`, terpasang sebagai `Prop_NoticeBoard_KKP` (`Interactable`) di `DockScene`, klik membuka modal Fishdex & Hukum KKP |
| HABITAT-18 | [x] | Keenam spesies baru (`Fish_Baronang`, `Fish_Kakatua`, `Fish_Kuwe`, `Fish_Rajungan`, `Fish_LobsterPasir` di `CoralReefScene`; `Fish_Cakalang` di `OpenSeaScene`) aktif berenang (40 swimmers Reef / 31 swimmers Open Sea), kartu habitat & Fishdex `0/18 Spesies` terverifikasi |
| FSH-TENSION | [x] | Minigame terhubung penuh ke `FishingRig` (`BitePattern`, `RigGear.Handline`), bar `TENSI` real-time + tombol/hotkey `ULUR (SHIFT)` (`EaseTension`) + collision pushback kapal (`NAV-03`) terverifikasi di Play Mode |
| T1 / T3-AUTO | [x] | **12/12 EditMode tests Passed** (`DermagaLestariLogicTests` 6/6 + `DermagaLestariRouteAndQATests` 6/6: matriks hukum 18 spesies, kuota PIT + tutup zona, Harbor Helper + Emergency Rest + eskalasi utang, 4 ending + prioritas `D->C->A->B`, tensi pancing, aset audio/data) |
| SMK-04 / CONSOLE | [x] | Full Rebuild selesai (118 material, 57+ prefab, 3 scene) & walkthrough Play Mode `DockScene` -> `CoralReefScene` -> `OpenSeaScene`: **0 console errors / 0 console warnings** |
| T4 / QA-PERF | [x] | Build Release `Build/Windows/DermagaLestari3D.exe` sukses (**0 errors**), uji `-perflog -perfscenes` 1920x1080 mencatat `DockScene 94 fps`, `CoralReefScene 80-83 fps`, `OpenSeaScene 125-138 fps` dan **0 Exceptions** di `Player.log` |

### 2026-11-29 - Antigravity (UI Maritim Bertekstur Kayu, Ikon/Thumbnail 3D, & Tipografi Baru)
| Kasus | Hasil | Catatan |
|---|---|---|
| UI-OVERHAUL | [x] | Seluruh layar UI diganti dari pil biru/ungu ke panel kayu berbingkai kuningan, orb cair Energi/BBM, 3 medali Menu Utama, Tackle-Box Shop grid berikon warna, Open Parchment Book Fishdex, Peta Laut Perkamen, Dialog ber-portrait 3D ke-5 NPC, Catch Sort & TPI Split Showcase (`Assets/Resources/UI/`) |
| FONT-TMP | [x] | Font diganti dari `Fredoka` ke `CinzelDecorative-Bold SDF` + `Barlow-SemiBold SDF` + `BarlowCondensed-SemiBold SDF` (`Assets/Fonts/Maritime/`, `DLFontBuilder.cs`); outline dirapikan (<= 0.11) agar tajam |
| SMK-01 / T1 | [x] | Compile bersih (`0 error / 0 warning` di Console); **6/6 EditMode unit tests** (`DermagaLestariLogicTests`) Passed |
| UI-RES | [x] | Play Mode terverifikasi di `1600x900` dan `1280x720` (Main Menu, Dock HUD, Shop, Fishdex Book, Sea Chart, Dialog, TPI Market, Sea HUD + Minigame, Catch Sort, Ending Screen) |
| SAV-01 | [x] | `SaveManager.Save` -> `LoadOrCreate` -> `DeleteSave` roundtrip terverifikasi OK |

### 2026-11-29 - Orang 1 (Claude Code), setelah merge `Gameplay-dan-UI-Fix`
| Kasus | Hasil | Catatan |
|---|---|---|
| SMK-01 | [x] | Compile 0 error / 0 warning setelah merge (TMP, UI baru, gameplay) + FishingRig |
| T1 | [x] | EditMode 5/5 lulus |
| SMK-04 | [x] | Full Rebuild bersih: 118 material, 56 prefab, 3 scene |
| FSH (3D) | [x] | Game baru -> berangkat ke karang -> lempar -> kakap 26 cm tampil di air (model + skala benar) -> reel-in sukses -> ikan terangkat ke dek, rig kembali idle, 0 error (`Captures/QA_Play_Reef_FishingRig_3D.png`, `Hook_FishingRig_*.png`) |
| PAT-04 | [x] | G-1 diperbaiki: Kapal Penadah hanya aktif bila `blackMarketUnlocked` |

Status temuan sebelumnya: G-1 diperbaiki (Orang 1), G-2/G-3/G-4 sudah diperbaiki di branch Skozil45, G-5 perlu dicek ulang di UI baru.

### 2026-11-28 malam - Orang 1 (Claude Code), Play Mode `DockScene` setelah Full Rebuild
| Kasus | Hasil | Catatan |
|---|---|---|
| SMK-01 | [x] | Compile 0 error / 0 warning (termasuk `PerfProbe.cs` baru) |
| SMK-04 | [x] | Full Rebuild -> Play: `GameManager`, HUD, `WorldVisualBridge`, `DockInteractionController`, menu ada; 0 error/warning |
| VIS-07 | [x] | Badai + hujan + petir tampil bersama HUD (`Captures/QA_Play_Dock_Storm_Alert_HUD.png`) |
| VIS-08 | [x] | Malam 21.5 di Play Mode (`QA_Play_Dock_Night_HUD.png`) |
| VIS-09 | [x] | Vignette merah/biru tampil (dipanggil manual - lihat temuan G-2) |
| VIS-12 | [x] | 2 bubu teammate di depan Toko, alas +/-2 cm masuk pasir (wajar) (`Verify_BubuTeammate_Shop.png`) |

**Temuan untuk Orang 2 (gameplay - file milik A, tidak diubah Claude):**
- **G-1 (P1, PAT-04):** `WorldVisualBridge.cs:165` mengaktifkan Kapal Penadah bila `blackMarketUnlocked || day >= 2` -> muncul juga di rute legal. Seharusnya hanya `blackMarketUnlocked` (+ malam).
- **G-2 (P2, PAT-02):** `ScreenFx.SetAlert01` tidak pernah dipanggil gameplay -> vignette radar tidak pernah muncul. Isi dari `GetPatrolDistance()` (mis. `1 - jarak/(radius*1.5)`), dan bunyikan `SfxId.Siren` saat masuk radius (belum ada pemicu sirene).
- **G-3 (P2, VIS-10):** `WorldVisualBridge` menggoyang kamera sendiri lewat `localPosition` (bisa bentrok dengan `BoatCameraFollow`). Pakai hook `CameraShake.Shake(strength01, seconds)` yang aman untuk follow.
- **G-4 (P3):** Bom Hari 3 belum memakai `ScreenFx.Flash` (kilatan) - tinggal tambah 1 baris di `GameManager.cs:173`.
- **G-5 (P3, UI):** Saat Main Menu terbuka, tombol bawah dermaga (TPI/Toko/...) tetap terlihat di belakang panel.

### Hasil uji build QA 2026-12-01

- [x] Build Windows QA berhasil.
- [x] EditMode 24 lulus, 0 gagal. Uji klik 1280x720 6 lulus, 0 gagal.
- [ ] Preset QA dan alur pancing/bubu lewat kontrol pemain. Ikuti [alur uji manual](manual-testing.md).

### Dunia 3D, air, dan orang 2026-12-05

- [x] Impor FBX tanpa peringatan poligon, EditMode 24/24, build Windows 0 error.
- [x] Screenshot Dermaga, Terumbu Karang, Laut Lepas, NPC, dan perahu nelayan dicek.
- [ ] Dicek pemain di build: kedalaman Terumbu Karang, pasang/angkat bubu di dasar yang lebih dalam, NPC di dermaga.

### NPC di atas base mesh 2026-12-05

- [x] Lima NPC diekspor, material dan prefab dibangun ulang, thumbnail dan potret dialog dicek.
- [x] EditMode 24/24, audit Play Mode 91 lulus, 0 gagal, 0 error.
- [x] Build `-perflog -perfscenes` 1080p: Dermaga 115, Terumbu 80, Laut Lepas 126-128 fps, 0 Exception (semua di atas 60).
- [x] 2026-12-06: wajah wanita lebih dewasa, kerudung/celemek, kain halus, nelayan perahu latar, `NpcIdle`; EditMode 24/24, audit 91 lulus, perflog Dermaga 138, Terumbu 91, Laut Lepas 135 fps.
- [x] 2026-12-06: jarak tombol >= 10 px diaudit semua state; pilihan dialog diberi jarak; Larasati/Sari makin dewasa dengan kerudung berlapis.
- [x] Pohon bakau Dermaga berdiri di dasar laut (tidak melayang).
- [x] Pulang pertama kali tidak membuka menu utama; dialog tidak menumpuk di atas menu utama dan tidak saling menimpa.
- [x] (user, 2026-12-07) Kredit "Human Base Meshes, Blender Studio (CC0)" masuk daftar sumber tugas. Di dalam game sudah ada di kredit ending; tinggal daftar sumber di dokumen tugas (milik tim).
- [x] (user, 2026-12-07) Dosen mengizinkan base mesh pihak ketiga.

### Revisi 2026-12-07 (Kejar, bubu, istirahat, toko)

- [x] EditMode 37/37 (bar Sentak penuh/setengah/di luar sambaran, tekanan per alat, bubu 8 jam jarang kosong); screenshot Kejar (piringan bulat, bar, "Sentak terus! 6/11"), Istirahat (satu baris Makan), menu Makan, toko Alat dan BBM dicek di Play Mode.
- [ ] Dicek pemain: rasa Kejar baru (11 tekanan tonda biasa dalam 2,6 dtk, 7 untuk Jig Pro, bar menurun 8%/dtk) dan apakah piringan zona masih terasa aneh.
- [ ] Dicek pemain: bubu sekarang cukup sering berisi (target: jarang kosong setelah 8 jam, hasil tetap lebih besar di hulu arus).
- [ ] Dicek pemain: baris menu mengambang saat disorot (Istirahat, Umpan, Bekal, Kerja) dan tab toko Alat/BBM/Kapal terbaca rapi di 1080p dan 720p.
- [x] Build ulang `.exe` lalu uji `-perflog` dan `-uiclicktest` setelah revisi ini (2026-12-07: klik 6/6, 0 Exception).

### Toko, Kejar, 4 laut 2026-12-07

- [x] EditMode 29/29 (Kejar menang/kalah, Sentak sia-sia, semua umpan dan makanan terbeli, 4 laut).
- [x] Play Mode: modal peta 4 kartu dengan foto, toko tab Makanan, minigame Kejar di Padang Lamun diperiksa lewat screenshot.
- [ ] Dicek pemain: rasa minigame Kejar (kecepatan ikan, jendela Sentak), keseimbangan harga umpan/makanan baru, Palung Dalam terkunci sampai mesin hemat + pelampung.
- [x] Foto laut Palung Dalam dicerahkan (PNG 800x450, rata-rata kecerahan setara Terumbu Karang).
- [x] Hitbox dermaga ikut label: kursor di label atau jalur label ke bangunan menyalakan tempat itu (diuji di kamera dermaga asli lewat `MatchUnderMouse` dan `LabelUnderMouse`); tombol Cast oranye dicek lewat screenshot.
- [x] (user, 2026-12-07) Dicek pemain: arahkan kursor ke Papan KKP, label Papan KKP, dan jalur di atas papan; Penginapan tidak boleh menyala.
- [x] Buritan kapal punya papan dan pagar belakang (dicek dari belakang dan serong di Unity); keterangan kartu peta satu baris.
- [ ] Dicek pemain: bentuk pagar buritan sudah sesuai selera, bila ingin lain edit `Boat_SternRail` di Blender dan ekspor ulang.

### Bubu pesaing, gerombolan pasang, derek, lobster 2026-12-07

- [x] EditMode 41/41 (gerombolan bergeser dalam amplitudo, titik pesaing stabil per hari dan pesaing rusak tidak mengambil ikan, derek bersih penuh dan tahan terus bikin tegang, bubu berat 3+ ikan).
- [x] Thumbnail lobster pasir dilihat langsung: badan tersambung, tekstur sama.
- [ ] Dicek pemain: derek terasa adil (bubu berat 3+ ikan, tahan Putar atau Spasi, zona hijau), dan toast "bubu Pak Usman ikut mengambil" muncul wajar.
- [x] Dicek di Play Mode: kartu Derek Bubu tampil rapi (720p Game View), tahan Putar dan selesai bekerja.
- [x] Build ulang `.exe` lalu `-perflog` dan `-uiclicktest` (6/6, 0 Exception; fps turun sekitar 20% di semua scene, perlu diukur ulang di mesin kosong).
- [x] Papan nama pelampung bubu memakai model Blender `Prop_BuoyTag`, dicek di Terumbu Karang.

### Jelajah dermaga 2026-12-07

- [x] EditMode 47/47 (6 tes baru batas kamera orbit); compile 0 error; audit teks 0 temuan; 0 alokasi per frame.
- [x] Play Mode 1920x1080 dan 1280x720: tombol Jelajah, 6 sudut, kartu kapal/bangunan/alat/orang, mode foto, senja; beberapa kali Play-Stop-Play; keluar mengembalikan kamera dan jam.
- [x] Perbaikan model (Toko, Penginapan, perahu nelayan, tiang papan KKP, camar) dan tata letak (semak, kelapa, meja sortir, kapal patroli) dicek di Play Mode setelah Full Rebuild; hitbox "Papan KKP" ikut pindah.
- [x] Ukur ulang fps (2026-12-07): Dock 155, Reef 102-104, Open Sea 184-189, Padang Lamun 112, Palung Dalam 191-194 fps di 1080p.
- [ ] Dicek pemain: rasa kamera (kecepatan seret, zoom, tur) dan isi kartu model.

### Cerita 3D tahap 1 2026-12-07

- [x] EditMode 51/51 (4 tes baru pilih dan sampel bidikan); QA runner 91 lulus / 0 gagal; build 0 error; `-uiclicktest` 6/6; 0 Exception.
- [x] Play Mode: 4 pembicara, bidikan radio, narator, kapal pukat; dialog saat pulang dari laut; menu utama di tengah dialog; pilihan beruntun; keluar Jelajah saat dialog datang; tutorial tetap biasa; Play-Stop-Play.
- [x] Peluncuran pertama tanpa save menampilkan cerita pembuka Hari 1.
- [ ] Dicek pemain: kecepatan luncur kamera, kecepatan ketik, dan bingkai tiap bidikan.
- [x] Rapikan label tombol HUD yang meluap di 720p ("Istirahat", "Tunggu", "Angkat"/"Pasang", keterangan zona karang).

### Cerita 3D tahap 2 2026-12-07

- [x] EditMode 53/53 (2 tes baru: urutan pilihan gerak, nama klip di JSON cocok dengan model); QA runner 88 lulus / 0 gagal; build 0 error; `-uiclicktest` 6/6; 0 Exception.
- [x] Play Mode: 4 pembicara memperagakan gerak, tangan terlihat; dialog ditutup di tengah gerak kembali diam; baris narator tidak menggerakkan siapa pun; nama gerak salah ketik = diam + satu peringatan; Jelajah memilih dan menyorot tokoh mengikuti pose; Play-Stop-Play.
- [ ] Dicek pemain: bentuk dan kecepatan tiap gerak, pilihan gerak per baris, bingkai baru, posisi tombol pilihan.

### Cerita 3D tahap 3 2026-12-07

- [x] EditMode 58/58; QA runner 91 lulus / 0 gagal / 1 tidak diuji (event acak); build 0 error; `-uiclicktest` 6/6; 0 Exception. `-perflog` 1080p: Dock 160 / Reef 103-104 / Open Sea 187-192 / Padang Lamun 111-113 / Palung Dalam 190-193 fps.
- [x] `Cek Tembus Adegan Cerita` 18 adegan 0 sentuhan; `cek_tembus.py` 0 gerak bermasalah.
- [x] Play Mode: alur penyu dan Hari 6 (adegan lalu dialog lanjutan di tempat yang benar); menu utama di tengah adegan.
- [ ] Dicek pemain di build: tiap adegan (bingkai, tempo, terang adegan senja), tombol Lewati dan Spasi.
