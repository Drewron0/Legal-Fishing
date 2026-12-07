# 13 - Prinsip Desain UI Legal Fishing

Dokumen ini adalah **acuan utama** untuk semua UI game. Ia menggantikan bagian tipografi, bentuk, dan jarak di
`gaya-awal.md` dan `panduan-gaya.md`; dua dokumen itu tetap boleh dibaca untuk sejarah dan palet kayu.
Aturan di sini dirangkum dari permintaan user dan tester (2026-11-28 sampai 2026-12-01) dan diterapkan di
`Assets/Scripts/UI/UIStyleHelper.cs`. Bila kode dan dokumen ini berbeda, perbaiki kodenya.

Ukuran ditulis dalam satuan kanvas (acuan 1600x900, diskalakan ke layar).

---

## 1. Lima prinsip

1. **Hierarki terlihat dalam satu detik.** Mata harus langsung tahu mana judul, mana isi, mana keterangan kecil.
   Hierarki dibuat dengan **ukuran dan warna**, bukan dengan menumpuk banyak font, huruf kapital, atau ketebalan.
2. **Sedikit jenis, dipakai konsisten.** 2 font, 3 peran teks, 1 bentuk badge, 1 skala jarak. Setiap pengecualian
   harus punya alasan yang ditulis di sini.
3. **Ruang napas.** Teks dan ikon tidak boleh menempel ke tepi wadahnya. Lebih baik teks dipersingkat daripada
   ruangnya dipersempit.
4. **Satu layar, satu tugas.** Yang tidak membantu tugas di layar itu dihapus (contoh: slogan dan teks kaki di menu utama).
5. **Petunjuk harus jujur.** Indikator tutorial, cincin, dan teks harus menunjuk hal yang sama, dan tidak menyuruh
   pemain melakukan sesuatu yang salah (misalnya menyuruh melepas ikan yang legal).

---

## 2. Tipografi

### 2.1 Dua font saja

| Font | Dipakai untuk | Aset |
|---|---|---|
| **New Rocker** (pilihan user 2026-12-02, gaya fantasy medieval yang kasar) | Semua judul (H1, H2, H3), termasuk label tombol | `Resources/Fonts/NewRocker-Regular SDF` (tinggi baris disamakan dengan Barlow lewat `DLFontBuilder.MatchLineMetrics`) |
| **Domine** (pilihan user 2026-12-02) | Isi (body), keterangan (caption), dan angka di pelat/chip | `Resources/Fonts/Domine SDF` (tinggi baris disamakan dengan Barlow) |
| **Special Elite** (mesin ketik) | Hanya dokumen: laporan harian, kabar kejadian laut | `Resources/Fonts/SpecialElite-Regular SDF` (`ApplyDocumentFont`) |

Karakter: game nelayan, jadi judul memakai huruf sempit dan tegas seperti cat tulisan di lambung kapal atau papan TPI:
sedikit kasar tapi rapi. **Bukan** font bulat atau lucu (Fredoka ditolak user 2026-12-01) dan bukan font hias/elegan.

Tidak dipakai lagi: Fredoka, Barlow Bold, Cinzel Decorative, font monospace.
Angka di pelat statistik, chip, dan gauge memakai font isi bila angkanya tegak sejajar (Domine), font judul bila tidak (`SetNumberFace`; Alegreya dulu membuat "0/10" terbaca "o/1o"). Satu font = satu ketebalan. **Tidak ada bold palsu** (`FontStyles.Bold`, tag `<b>`), tidak ada italic kecuali nama
ilmiah spesies (*Lutjanus malabaricus*), sesuai kebiasaan penulisan biologi.

### 2.2 Tiga peran, lima ukuran

| Peran | Ukuran | Warna | Contoh |
|---|---|---|---|
| H1 judul layar | 40 | Parchment `#F2E5C6` | Judul menu utama ("Legal Fishing" memakai versi besar 96) |
| H2 judul kartu | 27 | Parchment | "Toko Pancing & SPBUN", "Istirahat" |
| H3 judul bagian, nama baris, tombol | 20 | Putih / parchment | "Kakap Merah", "Catat ukuran", "Melaut" |
| Body | 18 | TextBody `#F4EAD5` (di kertas: tinta `#23170E`) | Penjelasan, dialog, deskripsi barang |
| Caption | 16 | TextMuted `#CBB799` | Keterangan kecil, nilai badge, label gauge |

Aturan:
- Ukuran lain tidak boleh dipakai. `UIStyleHelper.CreateText` membulatkan ukuran ke skala ini.
- Auto-size hanya untuk mengecilkan satu langkah bila sangat perlu (minimal 14), bukan cara utama agar muat.
- **Huruf kapital hanya untuk singkatan** (TPI, SPBUN, KKP, CITES). Judul dan tombol memakai huruf kapital di awal
  kata saja ("Toko Pancing & SPBUN", "Catat Ukuran"). Tidak ada `ToUpper` dan tidak ada spasi huruf lebar.
- Jarak baris body +6, caption +4. Paragraf maksimal sekitar 70 karakter per baris.
- Teks tanpa simbol non-keyboard: pakai `->`, `>=`, `-` (diterjemahkan otomatis oleh `KeyboardText`).

---

## 3. Jarak

2026-12-05: ukuran, tinggi baris, tinggi tombol, dan jarak tepi mengikuti tata letak branch `feat/ui-refinement`
(GARYECH) atas permintaan user; font tetap yang di atas. Huruf tombol dan baris tidak lagi diberi garis luar.

Skala jarak kelipatan 4: **4, 8, 12, 16, 24, 32, 48**.

| Tempat | Nilai |
|---|---|
| Padding dalam badge / chip | kiri-kanan 14, atas-bawah 6 |
| Ikon ke teks di badge, tombol, baris | 10 |
| Ikon dari tepi badge | 12 (minimal) |
| Padding dalam kartu berbingkai kayu | `CardPad` 52 (bingkai 36 + baut) |
| Padding dalam papan tanpa bingkai (papan tutorial, tooltip) | 32 (papan tutorial), 24 (tooltip) |
| Jarak antarbaris daftar | 8 |
| Jarak antarbagian dalam kartu | 24 |
| Jarak elemen ke tepi layar | 24 (HUD), 16 minimal untuk tooltip |
| Ukuran klik minimal | 44 x 44 |

Ikon di dalam badge berukuran **55% tinggi badge** (maksimal 28), supaya tidak memenuhi wadahnya.

---

## 4. Bentuk

- **Pelat statistik dan chip 3D** (`UIStyleHelper.StylePlate`, sprite `Resources/UI/Badges`, generator
  `AssetGenerator/UI/generate_ui_badges.py`). Konvensi (user 2026-12-01):
  - **Pelat besi dicat** (warna per statistik): statistik di HUD, di luar jendela.
  - **Papan kayu berpaku kuningan**: statistik di dalam jendela dan dialog.
  - Chip nilai (harga, Terpasang, Habis) juga papan kayu, diberi rona warna status. Pelat kuningan dibatalkan (aneh di game).
  - **Khusus Buku Saku**: chip batas Lm, CITES, Dilindungi memakai pita kayu lama dengan ujung berbentuk (`StyleBookTag`).
  Paku/sekrup adalah gambar terpisah sehingga tidak pernah melar, dan diabaikan tata letak otomatis (`LayoutElement.ignoreLayout`).
  Sprite 9-slice baru **wajib** didaftarkan di `DLUISpriteImporter` (importer itu menolkan batas sprite yang tidak dikenal). Tidak ada ujung lancip.
- **Buku Saku**: bersampul kulit dari tiga lapis (`SetCardLeather`): dasar `leather_base` (9-slice), butiran `leather_tile` diulang ukuran asli (tidak pernah melar), jahitan `leather_stitch` di atasnya.
- **Strip judul dan plakat**: bautnya gambar terpisah (`AddFasteners`); sprite `ui_wood_header` tidak lagi berisi baut.
- **Jendela**: papan kayu solid (`StyleBoard`) untuk jendela biasa. Bingkai kayu berlubang (`StyleCard`) **hanya untuk
  momen penting**: kejadian laut, laporan harian, dialog cerita, ending, kredit (`SetCardImportant`).
- **Tombol** (2026-12-02): satu susunan 3D untuk tombol panjang, ubin ikon dan tombol bulat: bibir gelap tebal di
  bawah, permukaan enamel cembung berwarna nada, cincin kuningan dan kilap kaca (`btn3d_*` / `circ3d_*`, generator
  `AssetGenerator/UI/generate_ui_buttons3d.py`). Saat ditekan permukaan turun ke bibir (`PressBounce.sink`). Semua tombol
  bulat dibuat seperti tombol X, hanya warnanya beda. Kapsul membulat (radius sekitar 45% tinggi),, berwarna sesuai nada (Emerald = aksi utama,
  Ocean = netral, Crimson = bahaya / tutup, Slate = sekunder). Lebar tombol aksi maksimal sekitar 440 px; tombol yang
  terlalu lebar terlihat seperti lensa. Satu tombol utama per layar.
- **Bayangan** (user 2026-12-06): bayangan global tetap mati. Papan HUD, plakat hari, toast dan kotak dialog memakai bibir bayangan
  seperti tombol X/pengaturan dan pelat warna-warni: sprite panel itu sendiri, gelap, turun 4 px, bentuknya persis sama
  (`UIStyleHelper.AddSoftShadow`, `ShadowFollow`). Bayangan kabur persegi dicoba dan ditolak (tidak sesuai bentuk kayu, terlalu besar).
- **Ikon HUD `ico_*`**: relief timbul yang disinari dari kiri atas (`AssetGenerator/UI/generate_ui_icons3d.py`, sumber datar di
  `AssetGenerator/UI/icons_flat/`; jangan jalankan pada hasilnya).
- **Cincin Eco**: bayangan bulat, kaca cembung dengan kilap di atas dan bulan sabit gelap di bawah, tabung cincin disinari
  dari kiri atas (`OrbShadeSprite`, digambar lewat kode).
- **Papan tutorial**: jarak 24 ke label Eco dan plakat hari; bantalan kiri-kanan 40, atas-bawah sekitar 28; judul memakai H2
  (lebih besar dari tombol dan isi).
- **Dialog**: satu kotak; potret NPC ada di dalam kotak, di bingkai cekung sendiri di kiri (tidak menonjol keluar).
- **Ikon barang toko** (`item_*`): model 3D kecil dari Blender, bukan piktogram datar. Generator `AssetGenerator/Blender/dl_icons.py`
  (Blender, render EEVEE) lalu `dl_icons_post.py` (Pillow: potong, tengahkan, bayangan kontak). Hasil 256 px menggantikan file
  lama dengan nama sama di `Resources/UI/Icons`.
- Setiap judul kartu (H2) memiliki **ikon** di kirinya, ukuran 28, jarak 10 ke teks. Contoh: Istirahat = bulan,
  Toko = toko, Buku Saku = buku, TPI = jangkar, Peta = peta.

---

## 4b. Tumpukan (aturan umum, user 2026-12-01)

- **Jangan menumpuk dua kotak dengan tekstur yang sama.** Kalau terpaksa sama (misalnya strip judul kayu di atas papan
  kayu), ubah tata letaknya atau bedakan warnanya dengan jelas: papan jendela biasa digelapkan (0.70), kartu di dalamnya
  lebih gelap lagi (0.50), strip judul tetap terang.
- Gambar 3D yang mirip latarnya (papan dek di foto ukur) diberi sumur gelap di sekelilingnya.
- Yang bertumpuk harus kontras warnanya, minimal satu langkah terang/gelap yang jelas.

## 5. Warna

Palet kayu dan kuningan tetap (`UIStyleHelper`): Emerald `#2A9D68` legal/aksi, Ocean `#1D789C` netral,
Amber `#D98A2B` peringatan, Crimson `#BA3B34` bahaya/dilindungi, Slate `#524438` sekunder, GoldBrass `#F0C04E`
sorotan. Warna memberi arti; jangan memakai warna hanya untuk hiasan. Teks di atas warna wajib kontras (minimal 4.5:1).

---

## 6. Layar khusus

- **Menu utama**: daftar teks sinematik di kanan, judul "Legal Fishing" saja. Tanpa slogan, tanpa teks kaki,
  tanpa petunjuk tombol.
- **Tooltip** (hover): selalu di dalam layar; bila di dekat tepi bawah, muncul di atas elemen.
- **Papan tutorial**: padding 24, teks maksimal 2 baris, satu langkah = satu kalimat perintah.
- **Tutorial**: hanya hari pertama. Indikator (cincin + panah) menunjuk tombol yang disebut teks. Saat menyortir,
  tutorial menunjuk Simpan untuk ikan legal dan Lepas untuk ikan yang harus dilepas. Pemain bebas memancing berkali-kali;
  tutorial lanjut ke langkah "jual" baru setelah pemain sendiri memilih Pulang.
- **Foto ukur ikan**: latar papan dek dipotong pada garis papan, bukan di tengah papan.

---

## 7. Cara memeriksa (wajib sebelum commit UI)

1. Screenshot di 1920x1080 dan 1280x720 (`gv.cs`, `gvadd.cs` di catatan MCP) untuk layar yang berubah.
2. `DermagaLestari.EditorTools.DLTextAudit.Run("label")`: 0 temuan (teks kecil, meluap, tidak center).
3. Periksa dengan mata, satu per satu: hierarki (judul > isi > keterangan), jarak ke tepi, ikon tidak menempel,
   tidak ada huruf kapital penuh selain singkatan, hanya dua font.
4. Bandingkan dengan screenshot sebelumnya dan catat di `../../proyek/riwayat-perubahan.md`.
