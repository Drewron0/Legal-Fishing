# NEXT - mulai sesi baru di sini (baca ini dulu, ~3 menit)

Diperbarui 2026-12-07 (malam). Ringkasan keadaan + apa yang dikerjakan berikutnya + cara kerja yang terbukti di proyek ini.
Detail hanya dibuka bila perlu: `00_PROJECT_BRIEF.md` (gambaran besar), `05_STATUS.md` (log), `06_CHECKLIST_DAN_QA.md` (checklist).

## 1. Keadaan sekarang (main, siap di-push ke GitHub)
- Game jalan end-to-end: 3 scene (`DockScene`, `CoralReefScene`, `OpenSeaScene`), gameplay + cerita 7 hari + 4 ending, compile **0/0**, **24/24 EditMode tests Passed**, dan build `Build/Windows/LegalFishing.exe` lulus `-perflog -perfscenes` 1080p (angka terbaru di poin 2.6).
- UI & Audio: judul New Rocker, isi Domine, dokumen Special Elite (`UIStyleHelper.cs`, aturan di `13_PRINSIP_DESAIN_UI.md`), tombol 3D berlapis (bibir + enamel + cincin kuningan + kilap, `btn3d_*`/`circ3d_*`, semua tombol bulat seperti tombol X), Buku Saku bersampul kulit, tekstur kayu/perkamen + ikon warna + thumbnail 3D spesies & 5 NPC (`Assets/Resources/UI/`), HUD orb cair + CAST wheel + bar tensi, serta musik latar crossfade `BgmController`.
- Dunia & 3D memancing: `Prop_NoticeBoard_KKP` interaktif di dermaga (`DockInteractionController`), `FishingRig` terhubung penuh ke `BitePattern` + `RigGear.Handline` + `Tension01`, serta seluruh **18/18 spesies** aktif berenang di habitat `CoralReefScene` & `OpenSeaScene` + collision pushback kapal (`BoatMovementAndScouting.cs`).

- Jelajah dermaga (2026-12-07): tombol "Jelajah dermaga" di panel pengaturan atau tombol C membuka kamera bebas + kartu model (`WorldBridge/DockExploreController.cs`, daftar model di `DockExhibits.cs`, UI `UI/DockExploreUI.cs`). Model baru cukup ditambahkan di `DockExhibits.Build()` memakai nama objeknya.
- Toko, Penginapan, pier (`Dock_BoardPiles`), camar, dan perahu jaring diperbaiki tangan di `.blend` (2026-12-07). Generator Python belum memuatnya: jangan regenerate grup `Dock_Buildings_Props` atau `Patrol_And_Trawler_Boats`.

- Kritik 2026-11-30 sudah dikerjakan (detail di `05_STATUS.md`): modal standar `UIStyleHelper.CreateModalCard`,
  2 minigame (`FishingSession.Kind` Tahan / Hentak 3x), ukur ikan 3D (`UI/MeasureStage.cs`) lalu cek Buku Saku sendiri,
  picker Umpan/Makan/Tunggu, jam `GameState.ClockHour`, pity, `World/BoatWaterMask.cs` (air tidak masuk kapal).
  Aturan UI baru: teks hanya header/body/caption, jarak dari tepi pakai `CardPad`/`BoardPad`/`StripPad`, tanpa bayangan.

- Cerita 3D bertahap (2026-12-07, desain `Docs/superpowers/specs/2026-12-07-animasi-cerita-design.md`): tahap 1 (kamera sinematik dari `Blender/Cerita_Adegan.blend` + dialog gaya film) dan tahap 2 (rig 5 NPC + 11 gerak di `Characters_NPC.blend`, dipilih per baris lewat properti kamera) selesai. Tahap 3 (18 adegan diperagakan: 4 ending, penyu, hiu martil, klimaks Hari 6) selesai; edit di `Cerita_Adegan.blend`, lalu jalankan `Dermaga Lestari/QA/Cek Tembus Adegan Cerita`. **Menunggu ulasan user** (bingkai, tempo, rasa tiap adegan). Semua gerak harus dibuat di Blender.
- Save saat uji: terminal aplikasi Claude melihat salinan AppData terpisah; cadangkan save Unity Editor lewat `execute_code`, bukan `cp`.

## 2. Sisa pekerjaan (khusus tim/manual sebelum presentasi)
1. [x] Nama tim dan dosen pengampu sudah di kredit ending (`DockModalsController.CreditsTeam` / `CreditsLecturers`, 2026-12-02).
2. [~] (tim, diproses 2026-12-07) **Latihan demo live 4-5 menit (T5)** sesuai `Docs/Referensi/DOCS_PANDUAN_PRESENTASI_DAN_TANYA_JAWAB.md`: uji langsung klik `Lanjutkan`/`Hapus Save` + kemudi keyboard manual, siapkan save-state per babak (bisa dibantu menu jeda Skip Hari).
3. [~] (tim, diproses 2026-12-07) **Pembagian Q&A dosen & video bukti proses:** siapkan jawaban tiap anggota (modelling Blender, shader air Gerstner, validator hukum & rute cerita) serta rekam video singkat proses kerja bila diminta rubrik.
4. *(Opsional / Tier 2)* Uji jalankan `.exe` di laptop anggota lain, atau tambah zona Mangrove. Atlas material ikan dilewati (2026-12-07).
5. Angka ukuran sudah dicek (2026-11-29): Lm FishBase dibulatkan dan Permen KP 7/2024 jo. 5/2026 (sumber di `09`).
   Napoleon, manta, hiu paus, hiu martil, Pasal 84/85/100B, PP 11/2023, Permen KP 36/2023 sudah dicek (2026-12-01). Lm ekor kuning: studi Kei 21,6-22,3 cm, game
   22 cm (disetujui user). Lm kakatua tidak ada (ganti kelamin 29 cm, game 20 cm).
   Lobster/rajungan hanya keluar dari Bubu Lipat (`SpeciesDef.trapOnly`).
6. Build ulang `.exe` + `-uiclicktest` + `-perflog` lulus lagi 2026-12-07 (5 scene): EditMode 58/58, klik 6/6,
   1080p Dock 155 / Reef 102-104 / Open Sea 184-189 / Padang Lamun 112 / Palung Dalam 191-194 fps, 0 Exception.
   Build terakhir 2026-12-07 18:58 (sesudah perbaikan es, bom, jaring): EditMode 60/60, klik 6/6, 0 Exception; fps tidak diukur ulang.
7. Bubu v2 sudah di game (tombol Bubu di Terumbu Karang). Tutorial joran dan pancing ulur (dialog Pak Haji Sabar sebelum
   lemparan pertama) sudah ada. Latihan per alat + tombol Cara main sudah ada (2026-12-06), pencuri bubu malam sudah ada (2026-12-07).
   Sudah (2026-12-07): bubu NPC pesaing ikut mengambil bagian gerombolan (`TrapLogic.RivalSpots`, 30% per bubu), gerombolan bergeser
   mengikuti pasang 12 jam (`TrapLogic.SchoolPosAt`, tanda gelembung ikut), derek untuk bubu berat 3+ ikan (`TrapWinchLogic` + `UI/TrapWinchUI.cs`),
   badan lobster pasir disambung (thorax) di `Fish_Species_Pack.blend`. Belum: derek belum dicek pemain di build.

## 3. Tim dan aturan
- 3 orang: Orang 1 = user (dibantu Claude Code), Orang 2/3 teman (Skozil45 pernah push branch `Gameplay-dan-UI-Fix`, sudah di-merge).
  Sebelum kerja: `git fetch` dan cek `git branch -r` untuk branch teman baru; merge dengan mengutamakan isi mereka.
- **Tanpa baris `Co-Authored-By: Claude ...` di pesan commit** (riwayat sudah dibersihkan 2026-11-29). Pemakai Claude Code
  mematikannya di `~/.claude/settings.json`: `"includeCoAuthoredBy": false` (versi baru: `"attribution": {"commit": "", "pr": ""}`).
- Push hanya bila user bilang. Commit kecil, pesan satu kalimat tanpa prefiks `feat:` (lihat `COLLABORATION_GUIDE.md` 4.5).
- Dokumen: bahasa Indonesia yang mudah dibaca, **tanpa emoji / simbol non-keyboard** (pakai `->`, `>=`, `[x]`).
- Root `MASTER_*`, `DOCS_*` milik user: baca saja. Unity `ProjectSettings/UnityConnectSettings.asset` sering berubah sendiri: kembalikan, jangan commit.

## 4. Cara kerja yang terbukti (hemat waktu)
- **Unity MCP** (port 8081): setelah ubah C#, `refresh_unity(compile=request, wait_for_ready=false)` lalu cek tipe baru lewat
  `execute_code` (compiler CodeDom = C# 6: tanpa local function, pakai `System.Func`, `UnityEngine.Object.FindAnyObjectByType`).
  Pola `AssetDatabase.DeleteAsset` diblokir oleh safety check. Menu rebuild: `Dermaga Lestari/0 Full Rebuild (materials, prefabs, scenes)`.
- **Uji alur game tanpa klik** (catatan 2026-11-29: UI baru tidak punya `BtnNew` dan mekanik tensi membuat `FinishReelIn` lewat
  reflection gagal; panel sortir bisa diuji dengan memanggil `GameHUDController.OpenCatchSortPanel(FishItem)` lewat reflection): Play, lalu `GameObject.Find("BtnNew").GetComponent<Button>().onClick.Invoke()`,
  `GameManager.Instance.TryDepartToMap("coral_reef", n => SceneManager.LoadScene(n))`, `TryStartCast(false)`, set `PointerPos`
  ke tengah zona hijau lewat reflection, `FinishReelIn(out _)`. Screenshot `manage_camera` dengan `screenshot_super_size=3`.
- **Blender headless** (tanpa GUI): `"/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b Blender/DermagaLestari_Assets.blend --python <skrip>`;
  skrip: `sys.path.insert(0, AssetGenerator/Blender)`, `import dl_assets`, `dl_assets.run([...keys..., "blends"])`. Setelah itu
  `git checkout` file `Blender/*.blend` grup lain yang ikut tertulis tanpa perubahan. Aset baru: `AssetGenerator/Blender/dl_assets_species.py`.
- **Build + uji performa**: `manage_build(action=build, target=windows64, output_path=Build/Windows/LegalFishing.exe)`, lalu
  `LegalFishing.exe -perflog -perfscenes -screen-width 1920 -screen-height 1080 -screen-fullscreen 0`, baca baris `[PERF]`
  dan hitung `Exception` di `%USERPROFILE%/AppData/LocalLow/LegalFishing/Legal Fishing/Player.log` (pakai `rtk proxy grep -a`).
- TMP: jangan set `outlineWidth` per teks (crash bila objek belum aktif); pakai `UIStyleHelper.Outline` (material bersama).
- **Enter Play Mode tanpa domain reload** (ProjectSettings): setiap field statis baru wajib punya reset
  `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`, kalau tidak sesi Play kedua rusak.
  Uji bug semacam ini dengan Play -> Stop -> Play.
- **Audit teks**: di Play Mode panggil `DermagaLestari.EditorTools.DLTextAudit.Run("label")` lewat `execute_code` setelah
  membuka layar (dan `Canvas.ForceUpdateCanvases()`); daftar teks kecil, meluap, tidak center. Target 0 temuan.
- **Klik sungguhan**: `onClick.Invoke()` tidak membuktikan tombol bisa diklik; cek raycast `EventSystem.RaycastAll`, dan
  di build jalankan `LegalFishing.exe -uiclicktest -screen-fullscreen 0`, lalu baca baris `[UITEST]` di Player.log.
- **QA tampilan**: Game View editor kecil membuat screenshot menyesatkan. Set ukuran lewat reflection
  (`UnityEditor.GameViewSizes` + `GameView.SizeSelectionCallback`, ukuran custom "QA 1080p" / "QA 720p" sudah ada).
- Nama kelas di namespace `DermagaLestari` jangan bentrok dengan atribut editor (`MenuItem` pernah merusak compile).
