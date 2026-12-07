# Animasi cerita tahap 1 (kamera sinematik) - rencana kerja

**Goal:** saat dialog cerita, kamera bergerak ke pembicara memakai bidikan yang dibuat di Blender.

**Architecture:** `Blender/Cerita_Adegan.blend` berisi kamera berjangkar; skrip ekspor menulis posisi per frame ke
`Resources/Story/StoryShots.json`; `StoryDirector` memutarnya tanpa mengubah gameplay.

**Tech Stack:** Blender 5.2 (headless), Unity 6 URP, C#, NUnit EditMode.

**Spec:** `Docs/superpowers/specs/2026-12-07-animasi-cerita-design.md`

## Global Constraints
- Gerak dibuat di Blender; kode hanya memutar dan menyambung bidikan.
- API hanya menambah. Naskah, pilihan, dan angka gameplay tidak berubah.
- Field statis baru wajib punya reset `SubsystemRegistration`. Tanpa alokasi per frame.
- Commit kecil, satu kalimat tanpa prefiks, tanpa `Co-Authored-By`. Tidak push.

## Review Focus
- Dialog muncul sebelum DockScene selesai dimuat (pulang melaut): kamera menunggu, lalu membidik NPC.
- Menu utama dibuka di tengah dialog: kamera dilepas, kembali membidik setelah Lanjutkan.
- Pilihan yang langsung membuka balasan: kamera tidak pulang di antaranya.
- Dialog muncul saat kamera Jelajah sedang pulang: tidak berebut, akhirnya tetap di posisi rumah.
- Play -> Stop -> Play: perilaku sama.

## Task 1: data bidikan dan aturan pilih
**Files:** Create `Assets/Scripts/WorldBridge/StoryShots.cs`,
`Assets/Scripts/GameplayEditor/Editor/Tests/StoryShotTests.cs`

**Produces:**
- `ShotFrame { Vector3 p, f, u; float fov }`, `StoryShot { string name, anchor; float masuk, fps; List<ShotFrame> frames }`
- `static List<StoryShot> StoryShots.Parse(string json)`
- `static string StoryShots.AnchorObjectName(string anchor)`: sabar -> `NPC_PakSabar`, sari -> `NPC_MbakSari`,
  larasati -> `NPC_Larasati`, darma -> `NPC_Darma`, kapal -> `KM_HARAPAN_II`, pukat -> `Trawler_Pukat`
- `static StoryShot StoryShots.Pick(List<StoryShot>, string nodeId, int line, string npcId, Func<string,bool> hasAnchor)`:
  `Shot_<nodeId>_<line>`, lalu `Shot_<npcId>`, lalu `Shot_narator` (npcId narator) atau `Shot_radio`. Bidikan yang
  jangkarnya tidak ada dilewati; hasil null bila tidak ada yang cocok.
- `static Pose StoryShots.Sample(StoryShot, float seconds, Vector3 anchorPos, float anchorYaw, out float fov)`:
  interpolasi antar frame, tahan di frame terakhir.

- [ ] Tes gagal dulu: `Pick_Prefers_Line_Override_Then_Speaker`, `Pick_Uses_Radio_When_Speaker_Is_Not_There`,
  `Sample_Interpolates_Holds_And_Follows_The_Anchor` (yaw 90: lokal (0,0,2) -> dunia anchor + (2,0,0))
- [ ] Implementasi, tes hijau, commit "Data dan aturan pilih bidikan cerita"

## Task 2: file adegan Blender dan ekspornya
**Files:** Create `AssetGenerator/Blender/ekspor_adegan.py`, `Blender/Cerita_Adegan.blend`,
`Assets/Resources/Story/StoryShots.json`; Modify `Blender/README.md`

**Consumes:** nama jangkar dan bidikan dari Task 1. Konversi sumbu Blender (x,y,z) -> Unity (-x,z,-y); yaw Unity psi
-> rotasi Z Blender -psi.

- [ ] Skrip ekspor: tiap kamera `Shot_*` -> pose relatif jangkarnya per frame (keyframe pertama..terakhir), fov
  vertikal 16:9, `masuk_detik`
- [ ] Isi awal `.blend` (sekali, skrip di scratchpad): acuan dermaga + NPC (link), jangkar, kamera `Shot_sabar`,
  `Shot_sari`, `Shot_larasati`, `Shot_darma`, `Shot_radio`, `Shot_narator`, `Shot_DAY3_CORAL_TURTLE_INCIDENT_0`
- [ ] Tes `Exported_Shots_Cover_Every_Speaker_And_Overrides_Point_At_Real_Lines`
- [ ] Commit "Bidikan cerita dibuat di Blender dan diekspor ke Unity"

## Task 3: pengatur kamera
**Files:** Create `Assets/Scripts/WorldBridge/StoryDirector.cs`; Modify `Core/GameEvents.cs` (`DialogueRequest.isStory`),
`Narrative/StoryManager.cs`, `UI/DockModalsController.cs` (`bool TryGetStoryLine(out string nodeId, out int line, out string npcId)`),
`WorldBridge/DockExploreController.cs` (`void CancelReturn()`), `Core/GameBootstrap.cs`

- [ ] Polling `TryGetStoryLine` tiap LateUpdate (setelah kamera lain): tunggu scene lokasi aktif, matikan
  `BoatCameraFollow`, simpan pose rumah, transisi smootherstep selama `masuk`, ikuti jangkar, pulang 0,8 detik
- [ ] Compile 0 error, commit "Kamera meluncur ke pembicara saat dialog cerita"

## Task 4: kotak dialog sinematik
**Files:** Create `Assets/Scripts/UI/DialogueCinema.cs`; Modify `UI/DockModalsController.cs`

- [ ] Hanya `isStory`: potret disembunyikan, teks melebar, penggelap tipis, bilah hitam masuk halus, HUD disembunyikan,
  teks tampil 45 huruf/detik; klik pertama menampilkan penuh
- [ ] Dialog tutorial tetap seperti sekarang. Commit "Kotak dialog cerita bergaya film"

## Task 5: uji dan catat
- [ ] EditMode semua hijau; Play Mode: semua pembicara + radio di laut + lima kondisi Review Focus, 0 exception;
  screenshot tiap bidikan, perbaiki di `.blend` bila terhalang
- [ ] `05_STATUS.md`, `06_CHECKLIST_DAN_QA.md`, `NEXT.md`; commit
