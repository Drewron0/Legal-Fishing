# 13 - Prinsip Desain UI Legal Fishing

Dokumen ini adalah **acuan utama** untuk semua UI game. Ia menggantikan bagian tipografi, bentuk, dan jarak di
`07_UI_STYLE_GUIDE.md` dan `10_PANDUAN_GAYA_UI.md`; dua dokumen itu tetap boleh dibaca untuk sejarah dan palet kayu.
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

## 2. Tipografi (Modern Nautical / Maritime Editorial)

### 2.1 Sistem dua font utama + pengecualian dokumen

| Font | Dipakai untuk | Aset |
|---|---|---|
| **Barlow Condensed SemiBold** | Semua judul layar (H1), judul modal/kartu (H2), judul bagian/baris (H3), label semua jenis tombol, dan menu navigasi | `Resources/Fonts/BarlowCondensed-SemiBold SDF` (`UIStyleHelper.TitleFont`) |
| **Barlow SemiBold** | Isi (body), dialog, deskripsi, informasi HUD, keterangan (caption), statistik, dan nilai angka | `Resources/Fonts/Barlow-SemiBold SDF` (`UIStyleHelper.DefaultFont`) |
| **Special Elite** (mesin ketik) | Hanya pengalaman dokumen dalam game: laporan ekologi harian dan kabar kejadian/pemberitahuan pelabuhan | `Resources/Fonts/SpecialElite-Regular SDF` (`UIStyleHelper.ApplyDocumentFont`) |

Arah gaya: **Modern Nautical / Maritime Editorial** -- identitas maritim, kayu, dan kuningan tetap dipertahankan, namun tipografi bersih, terstruktur, rapi, dan mudah dibaca di seluruh layar.

Tidak dipakai lagi sebagai font UI aktif: **New Rocker**, **Domine**, **Fredoka**, **Alegreya**, **Saira Stencil One**, **Alfa Slab One**, **Barlow Bold**, **Cinzel Decorative**.

Aturan konsistensi font:
- Semua jenis tombol (tombol kapsul biasa, ubin ikon dermaga/laut, tombol item menu utama, tombol aksi modal, tombol navigasi, minigame, dan tutorial) wajib memakai font judul yang sama (`BarlowCondensed-SemiBold SDF`).
- Pemilihan font ditentukan secara eksplisit lewat `UIStyleHelper.TextRole` / `SetRole()` (bukan dari ukuran font atau `FontStyle.Bold`).
- Angka di pelat statistik, chip, badge, pengukur (orb/radial), dan penggaris 3D memakai `Barlow-SemiBold SDF` (`SetNumberFace` -> `DefaultFont`).
- Satu font = satu ketebalan (`FontStyles.Normal`). **Tidak ada bold palsu** (`FontStyles.Bold`, tag `<b>`), dan tidak ada italic kecuali nama ilmiah spesies (*Lutjanus malabaricus*) serta kutipan kredit.

### 2.2 Tiga peran, lima ukuran (acuan kanvas 1600x900)

| Peran | Ukuran | Warna utama | Contoh penggunaan |
|---|---:|---|---|
| H1 | 42 | Parchment `#F2E5C6` / Cream | Judul layar utama, item menu utama (logo menu utama memakai display 96) |
| H2 | 28 | Parchment `#F2E5C6` (di kertas: InkDark `#23170E`) | Judul modal dan judul kartu |
| H3 | 22 | Putih / TextBody `#F4EAD5` / GoldBrass `#F0C04E` | Judul bagian, nama baris daftar, judul item toko, label tombol |
| Body | 20 | TextBody `#F4EAD5` (di kertas: InkDark `#23170E`) | Deskripsi, dialog, petunjuk, narasi |
| Caption | 18 | TextMuted `#CBB799` (di tag/badge: putih atau GoldBrass) | Keterangan kecil, subjudul baris, isi chip/pil, status sekunder |

Aturan:
- Ukuran lain tidak boleh dipakai sembarangan. `UIStyleHelper.CreateText` / `SetRole` memetakan ke skala 5 tingkat ini (kecuali ukuran display >= 60 untuk logo menu utama).
- Ukuran minimum terbaca adalah **18** (`MinFont`), dan auto-size hanya boleh turun paling banyak satu langkah terkontrol ke **16** (`MinFontFit`) ketika ruang tombol/ubin sempit. Masalah muat diselesaikan dengan memberi ruang wadah yang cukup atau merapikan kalimat, bukan mengecilkan font secara berlebihan.
- **Aturan garis tepi (outline):** Teks isi (Body), keterangan (Caption), label tombol normal, label HUD, dan nama pembicara dialog **tidak menggunakan outline**. Kontras dicapai lewat pilihan warna teks dan latar belakang (minimal 4.5:1). Outline tipis dan terkontrol (`0.06`) hanya dipakai bila benar-benar perlu di atas latar 3D terbuka, seperti logo menu utama.
- **Aturan huruf kapital (sentence case):** Teks UI normal memakai huruf kapital di awal kalimat/kalimat biasa (*Melaut*, *Catat ukuran*, *Cek buku saku*, *Potong tali*, *Menu utama*, *Kontrol & simbol*, *Simpan*, *Pengaturan*). Huruf kapital penuh hanya untuk singkatan resmi (**TPI, SPBUN, KKP, CITES, SDG, BBM, PSDKP, PIT, VMS, AIS, SAJI, SIPJI, UU, PP, RI**) serta istilah biologis/hukum tertentu. Tidak ada `.ToUpperInvariant()` pada judul atau pembicara, dan tidak ada spasi huruf lebar.
- Jarak baris body +6 (+4 untuk caption) dengan lebar paragraf nyaman dibaca dan alignment konsisten per jenis komponen.
- Teks tanpa simbol non-keyboard: pakai `->`, `>=`, `-` (diterjemahkan otomatis oleh `KeyboardText`).

---

## 3. Jarak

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

1. Screenshot di 1920x1080 dan 1280x720 (`DLCapture` / `manage_camera` / Game View) untuk layar yang berubah.
2. `DermagaLestari.EditorTools.DLTextAudit.Run("label")`: 0 temuan (teks < 16, meluap, tidak center, atau font di luar Barlow Condensed / Barlow SemiBold / Special Elite).
3. Periksa dengan mata, satu per satu: hierarki (H1 42 > H2 28 > H3 22 > Body 20 > Caption 18), jarak ke tepi, ikon tidak menempel, tidak ada huruf kapital penuh selain singkatan, tanpa outline berlebihan, dan konsistensi font tombol.
4. Bandingkan dengan screenshot sebelumnya dan catat di `05_STATUS.md`.
