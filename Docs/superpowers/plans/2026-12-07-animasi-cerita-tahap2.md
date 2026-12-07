# Cerita 3D Tahap 2 (tulang dan gerak tubuh) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Lima tokoh punya tulang dan gerak tubuh buatan Blender yang diputar halus saat mereka bicara.

**Architecture:** Tulang dan klip (Action) hidup di `Blender/Characters_NPC.blend`. Pengekspor NPC menulis FBX
berisi tulang + klip; Unity mengimpornya sebagai animasi Legacy dan `NpcGesture` memutarnya dengan CrossFade.
Pilihan gerak per baris adalah properti kamera di `Blender/Cerita_Adegan.blend`, ikut diekspor ke `StoryShots.json`.

**Tech Stack:** Blender 5.2 (headless), FBX, Unity 6 URP, animasi Legacy, NUnit EditMode.

**Spec:** `Docs/superpowers/specs/2026-12-07-animasi-cerita-design.md` (bagian 5, 7, 8).

## Global Constraints
- Gerak dibuat di Blender dan bisa diedit manusia; kode hanya memutar.
- Skrip penyiap tidak boleh menimpa editan manusia: rig dan klip yang sudah ada dilewati.
- Mesh NPC tidak dibuat ulang. Nama objek `_Body` dan `_Head` tetap. Material tetap.
- 12 tulang dengan nama sama untuk 5 NPC: `Root, Spine, Chest, Neck, Head, UpperArm.L/R, LowerArm.L/R, Hand.L/R`
  (11 nama plus satu objek armature `NPC<Nama>_Rig`).
- Klip: `diam, bicara1, bicara2, tunjuk, sodorkan, serahkan, silang, angguk, geleng, cemas, lambai`.
- Posisi diam tulang = pose berdiri santai yang sekarang; `diam` berulang, klip lain sekali lalu kembali ke `diam`.
- Perpindahan antar gerak dibaurkan; pemain tidak pernah menunggu animasi; `GameState` tidak disentuh.
- Tanpa alokasi per frame. Field statis baru wajib reset (tanpa domain reload).

## Review Focus
1. Dialog ditutup di tengah gerak: tokoh kembali ke `diam` dengan halus, tidak membeku di pose.
2. Baris radio / narator (tokoh tidak ada di lokasi): tidak ada error, tidak ada tokoh lain yang bergerak.
3. Properti gerak diketik salah di Blender: tokoh tetap `diam`, ada satu peringatan, game tidak rusak.
4. Sorot dan klik tokoh di Jelajah dan dermaga tetap bekerja dengan `SkinnedMeshRenderer`.
5. Play -> Stop -> Play: klip tetap berjalan.

### Task 1: Tulang
**Files:** Create `AssetGenerator/Blender/rig_npc.py`; Modify `Blender/Characters_NPC.blend`.
- [ ] Bobot lengan diambil dari generator (di memori, tanpa menulis tekstur), dipindah ke mesh yang ada lewat titik terdekat;
      cetak jarak terbesar (nol berarti belum ada edit tangan).
- [ ] Lewati NPC yang sudah punya rig; `-- --ulang` untuk memasang ulang.
- [ ] Render Blender: angkat lengan dan tengok kepala pada kelima NPC, tidak ada sobekan.
- [ ] Commit.

### Task 2: Klip dan ekspor
**Files:** Create `AssetGenerator/Blender/klip_npc.py` (isi awal), `AssetGenerator/Blender/ekspor_npc.py`
(teks `Ekspor_ke_Unity` di dalam `Characters_NPC.blend`); Modify `Assets/Scripts/Editor/DLImportSettings.cs`, `Assets/Models/NPC_*.fbx`.
- [ ] Klip bersama untuk 5 NPC; aksi bernama `<klip>.<npc>` menggantikan klip bersama untuk satu tokoh.
- [ ] Impor Unity: `NPC_*.fbx` animasi Legacy. Tes: tiap FBX punya 11 klip, menghadap +Z, tinggi tidak berubah.
- [ ] Commit.

### Task 3: Diputar di Unity
**Files:** Create `Assets/Scripts/World/NpcGesture.cs`; Delete `World/NpcIdle.cs`; Modify `Editor/DLPrefabBuilder.cs`,
`WorldBridge/StoryShots.cs`, `WorldBridge/StoryDirector.cs`, `AssetGenerator/Blender/ekspor_adegan.py`,
`Blender/Cerita_Adegan.blend`, `UI/DialogueCinema.cs`.
- [ ] `StoryShot` mendapat `string gerak` dan `List<LineGesture> gerakBaris` (`{string baris; string gerak;}`,
      `baris` = `<nodeId>_<nomor>`); `StoryShots.Gesture(shots, shot, nodeId, line, npcId)` mengembalikan
      gerakBaris kamera pembicara, lalu `gerak` bidikan terpilih, lalu `gerak` kamera pembicara, lalu "diam".
      Tes EditMode: urutan itu, dan semua nama gerak di `StoryShots.json` ada di daftar klip.
- [ ] `NpcGesture.Play(string)` / `Rest()`; `StoryDirector` memanggilnya saat baris berganti dan saat selesai.
- [ ] Bingkai bidikan diperlebar (pinggang ke atas) dan tombol pilihan digeser ke kanan pada dialog cerita,
      supaya tangan terlihat.
- [ ] Commit.

### Task 4: Uji dan catat
- [ ] EditMode hijau; QA runner; Play Mode tiap klip di tiap tokoh (screenshot), lima Review Focus; build,
      `-uiclicktest`, `-perflog` 1080p; Jelajah.
- [ ] `Blender/README.md`, `05_STATUS.md`, `06_CHECKLIST_DAN_QA.md`, `NEXT.md`; commit.
