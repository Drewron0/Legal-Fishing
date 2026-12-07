# Rencana tahap 3: adegan diperagakan

**Goal:** empat ending, penyu, hiu martil, dan klimaks Hari 6 diperagakan di dunia 3D tanpa ada yang saling menembus.

**Architecture:** setiap adegan adalah satu Blender Scene `Adegan_<id>` di `Blender/Cerita_Adegan.blend`. Ekspor mencuplik
kamera, pemeran, dan lampu ke `Resources/Story/Adegan/<id>.json`. `CutscenePlayer` hanya memutarnya.

**Spec:** `Docs/superpowers/specs/2026-12-07-animasi-cerita-design.md` bagian 6, 7, 8.

## Global Constraints
- Gerak benda dan kamera dibuat di Blender; kode hanya memutar. Skrip pengisi awal tidak menimpa Scene yang sudah ada.
- Adegan 5-25 detik, selalu ada tombol **Lewati** (juga Spasi). Tidak mengubah `GameState`, naskah, atau angka.
- Field statis baru punya reset (tanpa domain reload). Tanpa alokasi per frame. API lama hanya ditambah.
- Tidak ada yang menembus: kamera, pemeran, dan pemandangan dicek per frame (permintaan user 2026-12-07).

## Review Focus
1. Lewati ditekan di tengah adegan -> langsung ke kartu / dialog, dunia kembali utuh (pemeran hilang, benda asli tampil).
2. Main Baru atau Menu Utama di tengah adegan atau saat kartu ending -> tidak ada pemeran, bar hitam, atau kamera tertinggal.
3. Adegan yang butuh scene lain (karang) -> kembali ke scene asal; save tidak berubah.
4. Berkas adegan tidak ada / pemeran tidak dikenal -> permainan tetap jalan seperti sebelumnya, satu peringatan.
5. Spasi saat adegan tidak ikut menekan tombol kartu yang baru muncul.

## Bentuk data (Blender -> Unity)
- Scene `Adegan_<id>`: properti `lokasi` (nama scene Unity), `jam` (0-24), `cuaca` (`cerah`/`angin`/`badai`),
  `suasana` (kosong / `karang_mati`), `sembunyikan` (nama objek scene, dipisah koma).
- Kamera: berpindah lewat marker timeline yang diikat ke kamera (cara bawaan Blender).
- Pemeran: empty `Peran_<nama>` dengan properti `model` (nama prefab) atau `objek` (nama objek yang sudah ada di scene).
  Keyframe empty = gerak; `hide_render` = muncul/hilang.
- Gerak tubuh dan suara: marker timeline `gerak <peran> <klip>` dan `suara <SfxType>`.
- Lampu: objek lampu Blender (point/spot), warna dan energi boleh di-keyframe.

## Task 1: pemutar dan ekspor
Create `WorldBridge/Cutscene.cs` (data + sampling), `WorldBridge/CutscenePlayer.cs`, `UI/CutsceneOverlay.cs`,
`Data/StageRegistry.cs`; modify `AssetGenerator/Blender/ekspor_adegan.py`, `Core/GameBootstrap.cs`.
Tes EditMode: sampling (interpolasi, potongan kamera tidak dibaurkan, menahan frame terakhir), semua `model` di JSON ada
di registry, semua klip `gerak` ada di modelnya, durasi 5-25 detik.

## Task 2: empat ending
Adegan `ENDING_A`..`ENDING_D` sesuai tabel spec; kartu hasil tampil di atas pemandangan 3D (latar papan diganti
penggelap tipis). `UI/DockModalsController.OpenEnding` memutar adegan dulu.

## Task 3: penyu dan hiu martil
Adegan pembuka `DAY3_CORAL_TURTLE_INCIDENT` dan `DAY5_OPENSEA_HAMMERHEAD_DILEMMA` (dialog tetap terbuka, kotaknya
menunggu), lalu adegan akibat pilihan (lepas / naikkan).

## Task 4: klimaks Hari 6
Adegan per pilihan: suar dan patroli mengepung / pukat mengeruk / bukti diserahkan / lampu sorot mengunci.

## Task 5: uji tembus dan catat
`Dermaga Lestari/QA/Cek Tembus Adegan` diperluas ke semua adegan; EditMode, QA runner, build, `-uiclicktest`, fps 1080p,
dokumen.
