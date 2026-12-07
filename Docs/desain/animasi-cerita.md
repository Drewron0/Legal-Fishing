# Desain: cerita diperagakan di dunia 3D (bertahap)

Tanggal 2026-12-07. Status: disetujui; diperbarui 2026-12-07 (user: semua gerak dibuat di Blender).

## 1. Maksud
Permintaan: "di cerita-ceritanya diberi animasi yang smooth dan tidak cuma 2D".
Sekarang cerita hanya kotak teks dengan potret diam, kamera tidak bergerak, dan ending berupa kartu teks di latar papan kayu.
Targetnya: pemain **melihat** ceritanya terjadi di dunia 3D, termasuk saat demo ke dosen.

## 2. Tujuan, bukan tujuan, yang dihindari
Tujuan:
- Saat dialog cerita, kamera bergerak halus ke pembicara, pembicara menghadap pemain dan bergerak sesuai ucapannya.
- Kejadian penting diperagakan: penyu, hiu martil, klimaks hari 6, empat ending.
- Setiap tahap sudah bisa dimainkan dan didemokan.

Bukan tujuan:
- Mengubah naskah, pilihan, angka, atau aturan hukum.
- Suara pengisi, gerak bibir, video yang dirender di luar game.
- NPC berjalan keliling (mereka tetap di tempatnya; di adegan, mereka sudah berdiri di posisinya).
- 8 event acak dan dialog tutorial alat: tetap seperti sekarang.

Yang dihindari:
- Pemain harus menunggu animasi selesai untuk membaca atau melanjutkan.
- Demo, tes otomatis, atau save rusak karena animasi. Animasi hanya tampilan, tidak mengubah `GameState`.
- fps turun terasa di build 1080p.

## 3. Aturan utama: gerak dibuat di Blender
Permintaan user: **harus pakai Blender, supaya bisa diedit lagi oleh manusia, bukan kode.**
- Bidikan kamera, gerak tubuh, dan gerak benda di adegan disimpan sebagai objek dan keyframe di file `.blend`.
- Kode game hanya memutar hasil ekspor dan menyambung dari satu bidikan ke bidikan berikutnya.
- Mengubah adegan: buka `.blend` -> geser atau tambah keyframe -> jalankan `Ekspor_ke_Unity`. Tanpa menyentuh C#.
- Yang tetap di kode hanya tampilan antarmuka (bilah hitam, teks bertahap).
- Skrip boleh dipakai sekali untuk menyiapkan isi awal `.blend`, tetapi tidak boleh menimpa editan manusia.

## 3b. Pilihan yang dipertimbangkan
Cakupan:

| | Isi | Untung rugi |
|---|---|---|
| A | Kamera sinematik saja | Cepat, badan tokoh tetap kaku |
| B | A + tulang dan gerak tubuh NPC | Jauh lebih hidup, sendi dan baju perlu dirapikan |
| C | B + adegan penuh dan ending 3D | Paling berkesan, paling lama |

**Dipilih user: C, bertahap (A, lalu B, lalu adegan).**

Cara membuat gerak tubuh (keputusan pembuat):

| | Untung rugi |
|---|---|
| **Tulang + klip animasi di `Characters_NPC.blend` (dipilih)** | Bisa diedit tim di Blender dan jadi bukti proses animasi (rubrik 30%). Ekspor dan impor perlu diubah |
| Tulang di Blender, pose digerakkan kode C# | Impor lebih sederhana, tapi gerak kurang luwes dan tim tidak bisa mengeditnya |
| Tanpa tulang, lengan dipisah jadi objek | Paling murah, tapi sambungan bahu dan siku terlihat patah |

## 4. Tahap 1 - kamera sinematik
Berlaku untuk 24 node di `StoryData.json`.

```
+------------------------------------------------+
|################ bilah hitam ###################|
|                                                |
|        [ NPC 3D, setengah badan, menghadap ]   |
|                                                |
|   [ Nama ]                                     |
|   Teks muncul bertahap...            [Lanjut]  |
|################ bilah hitam ###################|
+------------------------------------------------+
```

File sumbernya `Blender/Cerita_Adegan.blend`: dermaga dan tokoh sebagai acuan, plus satu kamera per bidikan.
- Nama kamera menentukan kapan dipakai: `Shot_<tokoh>` (bawaan pembicara), `Shot_radio`, `Shot_narator`, dan
  `Shot_<nodeId>_<nomor baris>` untuk baris tertentu. Menambah bidikan khusus cukup menduplikat kamera dan menamainya.
- Kamera menempel pada jangkar (`Jangkar_sabar`, `Jangkar_kapal`, ...), jadi bidikan ikut bila tokoh atau kapal pindah.
- Gerak pelan di dalam bidikan adalah keyframe kamera di Blender. Lama perpindahan: properti kamera `masuk_detik`.
- Kamera meluncur dari pandangan pemain ke bidikan pembicara, lembut di awal dan akhir.
- Dialog beruntun (pilihan -> balasan): kamera tidak pulang dulu di tengahnya. Selesai: kembali persis ke pandangan semula.
- Kotak dialog tanpa potret 2D, latar penggelap dibuat lebih tipis.
- Teks muncul bertahap. Klik pertama menampilkan seluruh baris, klik berikutnya lanjut. Tombol pilihan langsung tersedia.
- Baris radio (tokoh tidak ada di lokasi, misalnya di laut) dan narator: kamera menyorot kapal atau kejadiannya.
  Kotaknya tanpa potret; nama pembicara sudah menyebut radio.

## 5. Tahap 2 - gerak tubuh
- Kerangka sederhana dengan nama tulang yang sama untuk 5 NPC (termasuk Raka, dipakai di adegan).
- Klip: diam bernapas, bicara (2 variasi), menunjuk, menyodorkan, menyerahkan, silang tangan, mengangguk, menggeleng,
  cemas, melambai.
- Gerak per baris dipilih lewat properti `gerak` pada kamera bidikannya di Blender. Naskah tidak diubah.
- Perpindahan antar gerak dibaurkan, tidak melompat.

## 6. Tahap 3 - adegan diperagakan
Adegan 5-25 detik, kamera dan benda di-keyframe di `Cerita_Adegan.blend`, selalu ada tombol **Lewati** (juga Spasi).
Urutan pengerjaan: ending dulu (hal terakhir yang dilihat
penguji), lalu laut, lalu klimaks.

| Bagian | Adegan |
|---|---|
| 3a Ending A | Pagi keemasan, Larasati menyerahkan sertifikat ke Raka, lumba-lumba lewat, karang cerah penuh ikan |
| 3a Ending B | Raka dan Pak Sabar di dermaga, sampah dibersihkan, ikan mulai kembali |
| 3a Ending C | Karang memutih, air keruh, sampah, tanpa ikan, lapak TPI tutup |
| 3a Ending D | Malam, lampu patroli biru-merah dan lampu sorot, KM Harapan II disita, tempat Darma kosong |
| 3b Penyu | Dentuman, kapal pukat kabur, kamera turun ke penyu terjerat; sesudah pilihan: penyu berenang bebas atau dinaikkan |
| 3b Hiu martil | Tali menegang, hiu meronta di sisi kapal; sesudah pilihan: hiu menyelam pergi atau dinaikkan |
| 3c Hari 6 | Senja berbadai. Suar ditembak dan patroli mengepung pukat / pukat mengeruk karang / bukti diserahkan / lampu sorot mengunci kapal |

- Sesudah adegan ending, kartu hasil yang sekarang (teks, 4 angka, tombol) muncul di atas pemandangan 3D, bukan papan kayu.
- Adegan yang butuh lokasi lain (karang untuk Ending A dan C) memuat scene itu di balik layar gelap, lalu kembali.
- Dialog tetap dianggap terbuka sejak awal; kotaknya baru tampak setelah adegan pembuka selesai.
- Adegan akibat pilihan diputar sebelum balasan tokoh tampil. Pilihan tanpa balasan (hiu martil): diputar setelah
  dialog tertutup.

## 7. Batasan teknis yang harus dipatuhi
- Scene dibuat oleh `DLSceneBuilder`; pengatur adegan dipasang saat runtime. Field statis baru wajib punya reset
  (Enter Play Mode tanpa domain reload).
- Perubahan pada API hanya menambah (misalnya event "baris dialog tampil" dan "dialog ditutup" di `GameEvents`).
- Dialog `OnReturnToDock` muncul sebelum DockScene selesai dimuat: pengatur adegan harus menunggu.
- Harus rukun dengan kamera Jelajah, kamera kapal di laut, menu jeda di tengah dialog, dan antrean dialog.
- Ekspor sekarang hanya mesh dan empty tanpa animasi (`ekspor_ke_unity.py`), dan `DLImportSettings` mematikan animasi:
  keduanya diubah khusus untuk NPC. Nama objek `_Body` dan `_Head` tetap.
- Setelah diberi tulang, NPC memakai `SkinnedMeshRenderer`: sorot dan klik di Jelajah, render potret, dan `NpcIdle`
  harus disesuaikan.
- Generator NPC (`dl_assets_people.py`) mengganti `Characters_NPC.blend`: langkah tulang harus bisa dijalankan ulang,
  dan cek dulu apakah ada edit tangan di berkas itu.
- Tanpa alokasi per frame, ikuti anggaran performa `Docs/teknis/scene-unity.md`.

## 8. Selesai bila (tiap tahap)
- Compile tanpa error, tes EditMode hijau, `-uiclicktest` dan QA runner lulus.
- Semua node atau adegan tahap itu dilihat di Play Mode (juga Play -> Stop -> Play), 0 exception.
- Build 1080p: fps per scene dicatat dan dibandingkan dengan angka di `NEXT.md`.
- User melihat hasilnya dulu sebelum tahap berikutnya dimulai.
- `../proyek/riwayat-perubahan.md` dan `../pengujian/checklist.md` diperbarui, commit kecil per perubahan.

## 9. Diserahkan ke pembuat
Isi awal bidikan (jarak, sudut, durasi, bisa diubah di Blender), pilihan gerak per baris, bentuk hasil ekspor,
nama kelas.
