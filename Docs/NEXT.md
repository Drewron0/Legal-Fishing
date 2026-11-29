# NEXT - mulai sesi baru di sini (baca ini dulu, ~3 menit)

Diperbarui 2026-11-29. Ringkasan keadaan + apa yang dikerjakan berikutnya + cara kerja yang terbukti di proyek ini.
Detail hanya dibuka bila perlu: `00_PROJECT_BRIEF.md` (gambaran besar), `05_STATUS.md` (log), `06_CHECKLIST_DAN_QA.md` (checklist).

## 1. Keadaan sekarang (main = `a1e7dd3`, sudah di GitHub)
- Game jalan end-to-end: 3 scene (Dock, CoralReef, OpenSea), gameplay + cerita 7 hari + 4 ending, compile 0/0, EditMode 5/5,
  build `.exe` bersih (Dock ~170 fps, Reef ~105, Open Sea ~175 di iGPU laptop ini).
- UI: font maritim `CinzelDecorative-Bold` + `Barlow-SemiBold`/`BarlowCondensed-SemiBold` (`UIStyleHelper.cs`), tekstur kayu/perkamen + ikon warna + thumbnail 3D spesies & ke-5 NPC (`Assets/Resources/UI/`), Menu Utama 3 medali helm, HUD orb cair + CAST wheel, Tackle-Box Shop grid, Open Parchment Book Fishdex, Sea Chart Map Select, dan Dialog ber-portrait 3D.
- 3D memancing: `FishingRig` (joran melengkung, tali, pelampung, ikan asli di air, mendarat ke dek, kamera mendekat), digerakkan
  minigame lama lewat `WorldVisualBridge.UpdateFishingRig`.
- Patroli PSDKP datang berkala (tidak ada saat masuk scene), `Summon` saat bom. Nelayan NPC (`FishermenTraffic`) per lokasi/jam.
- Model baru: 6 spesies nyata (cakalang, kuwe, baronang, kakatua, lobster pasir, rajungan), 4 alat tangan, 2 perahu NPC.
- Prototipe HTML mekanik memancing v3: `Docs/Prototype/memancing_prototype.html` (artifact claude.ai/artifact/8r8o62r8rYt6sV1FFyFcWQ).

## 2. Backlog (urut prioritas; P1 = penting untuk demo/rubrik)
1. **P1 Playtest 4 rute ending (T3)** sampai Hari 7 (`06` bagian 3.4); catat angka tiap hari, perbaiki bug.
2. **P1 Mekanik memancing baru di game** dari `08_DESAIN_MEKANIK_MEMANCING.md` + prototipe (joran per model, ulur dengan garis
   tensi, bubu, tutorial per alat, tanda gigitan). Rig 3D sudah siap: `FishingRig.SetGear(Handline)`, `HandPull`, `LetLineOut`, `PlayBite`.
3. **P1 Data spesies**: masukkan 6 spesies baru ke `GameDatabase.cs` + `SpeciesPrefabRegistry` (menu `Dermaga Lestari/4`);
   ganti istilah "ukuran minimum legal" ikan bersirip jadi "ukuran layak tangkap (Lm)", angka Lm dari `09` (minta user cek sumber).
4. **P1 Event wajib Hari 2-7** diuji satu per satu (sampah, penyu, krisis BBM, Hiu Martil, badai, audit Hari 7).
5. P2 Menu jeda + modal (Toko, TPI, Fishdex, ending) ke gaya sinematik yang sama dengan menu utama bila user minta; cek 1280x720.
6. P2 Usulan review `07_REVIEW_MULTI_PERSPEKTIF.md`: inspeksi dermaga berbasis peluang, tekanan ekonomi (keluarga, cicilan),
   stok per spesies, `FishermenTraffic.BoatsNear` sebagai saksi.
7. P2 Save/load uji manual; build di laptop lain; nama tim di `DockModalsController.CreditsTeam`.
8. P3 Video proses (bahan di `Docs/Bukti_Proses/`), musik latar, atlas material ikan, zona Mangrove.

## 3. Tim dan aturan
- 3 orang: Orang 1 = user (dibantu Claude Code), Orang 2/3 teman (Skozil45 pernah push branch `Gameplay-dan-UI-Fix`, sudah di-merge).
  Sebelum kerja: `git fetch` dan cek `git branch -r` untuk branch teman baru; merge dengan mengutamakan isi mereka.
- Push hanya bila user bilang. Commit kecil, pesan satu kalimat tanpa prefiks `feat:` (lihat `COLLABORATION_GUIDE.md` 4.5).
- Dokumen: bahasa Indonesia yang mudah dibaca, **tanpa emoji / simbol non-keyboard** (pakai `->`, `>=`, `[x]`).
- Root `MASTER_*`, `DOCS_*` milik user: baca saja. Unity `ProjectSettings/UnityConnectSettings.asset` sering berubah sendiri: kembalikan, jangan commit.

## 4. Cara kerja yang terbukti (hemat waktu)
- **Unity MCP** (port 8081): setelah ubah C#, `refresh_unity(compile=request, wait_for_ready=false)` lalu cek tipe baru lewat
  `execute_code` (compiler CodeDom = C# 6: tanpa local function, pakai `System.Func`, `UnityEngine.Object.FindAnyObjectByType`).
  Pola `AssetDatabase.DeleteAsset` diblokir oleh safety check. Menu rebuild: `Dermaga Lestari/0 Full Rebuild (materials, prefabs, scenes)`.
- **Uji alur game tanpa klik**: Play, lalu `GameObject.Find("BtnNew").GetComponent<Button>().onClick.Invoke()`,
  `GameManager.Instance.TryDepartToMap("coral_reef", n => SceneManager.LoadScene(n))`, `TryStartCast(false)`, set `PointerPos`
  ke tengah zona hijau lewat reflection, `FinishReelIn(out _)`. Screenshot `manage_camera` dengan `screenshot_super_size=3`.
- **Blender headless** (tanpa GUI): `"/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b Blender/DermagaLestari_Assets.blend --python <skrip>`;
  skrip: `sys.path.insert(0, Tools/Blender)`, `import dl_assets`, `dl_assets.run([...keys..., "blends"])`. Setelah itu
  `git checkout` file `Blender/*.blend` grup lain yang ikut tertulis tanpa perubahan. Aset baru: `Tools/Blender/dl_assets_species.py`.
- **Build + uji performa**: `manage_build(action=build, target=windows64, output_path=Build/Windows/DermagaLestari3D.exe)`, lalu
  `DermagaLestari3D.exe -perflog -perfscenes -screen-width 1920 -screen-height 1080 -screen-fullscreen 0`, baca baris `[PERF]`
  dan hitung `Exception` di `%USERPROFILE%/AppData/LocalLow/DermagaLestari/Dermaga Lestari 3D/Player.log` (pakai `rtk proxy grep -a`).
- TMP: jangan set `outlineWidth` per teks (crash bila objek belum aktif); pakai `UIStyleHelper.Outline` (material bersama).
- Nama kelas di namespace `DermagaLestari` jangan bentrok dengan atribut editor (`MenuItem` pernah merusak compile).
