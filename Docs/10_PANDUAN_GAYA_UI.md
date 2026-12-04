# 10 - Panduan Gaya UI (playful dan vibrant)

> **Status (2026-12-04): Digantikan oleh [`13_PRINSIP_DESAIN_UI.md`](13_PRINSIP_DESAIN_UI.md).**
> Gaya "Playful Lagoon" dan font lama (Fredoka / New Rocker / Domine) serta aturan outline tebal di dokumen ini
> sudah tidak digunakan. Acuan aktif tipografi dan gaya UI adalah sistem **Modern Nautical / Maritime Editorial** di
> `Docs/13_PRINSIP_DESAIN_UI.md` dan `Assets/Scripts/UI/UIStyleHelper.cs`.

Status historis: 2026-11-28, diterapkan sementara 2026-11-29 sebelum transisi ke UI kayu dan tipografi Modern Nautical.
**Pengerjaan UI di Unity adalah tugas Orang 2** (UI dibuat lewat kode di `Assets/Scripts/UI/`:
`MainMenuAndPauseUI`, `UIStyleHelper`, `GameHUDController`, `DockModalsController`).
Contoh yang sudah jadi dan bisa dilihat langsung: `Docs/Prototype/memancing_prototype.html`.

---

## 1. Masalah UI sekarang (dari screenshot build 2026-11-28)

| Masalah | Kenapa terasa jelek | Arah perbaikan |
|---|---|---|
| Panel menu biru gelap transparan, sudut kotak | Terlihat seperti debug tool, tidak ada karakter | Kartu terang, sudut sangat bulat, bayangan lembut |
| Tombol datar, satu warna, teks kecil | Tidak mengundang diklik | Tombol "chunky": tebal, gradien, bayangan bawah, membal saat ditekan |
| Judul hanya teks biru | Tidak ada identitas | Logo dengan huruf bulat tebal + ikon ikan/kapal |
| Bar kosong gelap di atas layar | Terlihat seperti bug | Sembunyikan HUD saat menu terbuka |
| Tombol dermaga terlihat di belakang menu | Lapisan tumpang tindih | Satu layar aktif pada satu waktu |
| Latar menu adalah laut gelap tanpa fokus | Membosankan | Kamera menu khusus: kapal di dermaga, pagi cerah, ikan melompat |
| Huruf default tipis | Susah dibaca dan tidak ramah | Font bulat tebal (lihat bagian 3) |

---

## 2. Kata kunci gaya

Ceria, bulat, tebal, berwarna, membal. Seperti mainan, tetapi tetap jelas dibaca. Referensi: kartu pilih ikan dengan
gradien pastel, tombol "Play now" besar, popup hadiah dengan medali, HUD game mancing mobile dengan boost dan koleksi.

Tiga aturan:
1. **Satu fokus per layar.** Satu tombol utama yang paling besar dan paling terang.
2. **Semua bisa disentuh terasa hidup.** Hover membesar 5%, tekan mengecil 5%, lalu membal.
3. **Dunia 3D tetap terlihat.** Panel tidak menutupi seluruh layar saat bermain; saat memancing, UI hanya bar tipis.

---

## 3. Token desain

### 3.1 Warna

| Nama | Hex | Dipakai untuk |
|---|---|---|
| Laut | `#1FB6FF` | Warna utama, tombol utama (gradien ke `#2D7BFF`) |
| Laut tua | `#0B3C7A` | Teks judul, garis tepi |
| Toska | `#22D3B6` | Sukses, ikan legal, progres |
| Karang | `#FF6B8B` | Aksen, notifikasi, tombol sekunder |
| Matahari | `#FFC83D` | Koin, hadiah, bintang |
| Ungu senja | `#8B5CF6` | Malam, rare, tombol spesial (gradien ke `#C056F5`) |
| Bahaya | `#FF4D4F` | Tali hampir putus, pelanggaran, patroli |
| Pasir | `#FFF4DC` | Latar kartu hangat |
| Putih kartu | `#FFFFFF` dengan transparansi 92% | Latar panel |

Gradien latar layar menu/koleksi: `#7FE3FF` ke `#B69CFF` (atas ke bawah).

### 3.2 Bentuk dan ukuran (acuan layar 1920x1080)

| Elemen | Nilai |
|---|---|
| Sudut kartu | 32 px |
| Sudut tombol | 999 px (bentuk pil) |
| Tinggi tombol utama | 96 px, teks 40 px |
| Tinggi tombol biasa | 72 px, teks 30 px |
| Bayangan tombol | blok solid 8 px di bawah, warna lebih gelap dari tombol (efek "chunky") |
| Bayangan kartu | lembut, blur 24 px, 20% hitam kebiruan |
| Jarak antar elemen | kelipatan 8 px |
| Garis tepi teks judul | 4-6 px warna laut tua (teks putih atau kuning di atasnya) |

### 3.3 Huruf

- Judul dan tombol: **Fredoka** atau **Baloo 2** (bulat, tebal, gratis lisensi OFL dari Google Fonts). Buat font
  asset TextMeshPro (`Window > TextMeshPro > Font Asset Creator`), sertakan karakter Indonesia standar.
- Teks isi: **Nunito** (bulat, mudah dibaca).
- Ukuran minimum teks isi 26 px di 1080p (agar terbaca di 1366x768).

### 3.4 Gerak (animasi)

| Kejadian | Animasi |
|---|---|
| Tombol muncul | skala 0.8 ke 1.05 ke 1.0 dalam 0.25 dtk |
| Tombol ditekan | skala 0.95 lalu kembali 1.0 (0.12 dtk) |
| Popup muncul | latar gelap fade 0.2 dtk, kartu naik dari bawah + membal |
| Dapat koin | koin terbang ke penghitung uang, angka berputar naik |
| Ikan baru di Fishdex | kartu berputar + kilau + bintang |
| Pelanggaran | getar kecil kartu + warna bahaya, tanpa teks panjang |

---

## 4. Layar dan isinya

### 4.1 Menu utama (diterapkan 2026-11-29: tata letak sinematik dari referensi user)
- Dunia 3D memenuhi layar (dermaga + KM HARAPAN II dari penanda `Camera_MainMenu`, jam 17.3), bayangan gelap di sisi kanan.
- Logo besar "DERMAGA" + "LESTARI" di kanan atas, tagline kecil berjarak huruf lebar.
- Menu = daftar teks rata kanan (Lanjutkan, Permainan Baru, Panduan & Hukum, Keluar) tanpa kotak; item terpilih memakai
  bar sorot gelap bergaris emas dan teks bergeser sedikit (`UIStyleHelper.CreateMenuItem`, `CinematicMenuItem`). W/S atau mouse, Enter.
- Footer kecil: petunjuk kontrol di kiri bawah, kredit di tengah bawah. HUD disembunyikan selama menu terbuka.

Usulan awal (sebelum referensi sinematik):
- Latar: kamera menu khusus di DockScene (pagi cerah, KM HARAPAN II di dermaga). Hook kamera dari Orang 1 bila perlu.
- Logo besar "DERMAGA LESTARI" dengan ikon ikan; subjudul kecil "Nelayan muda, laut yang harus dijaga".
- Tombol: **MAIN** (pil besar gradien laut), Lanjutkan, Panduan, Pengaturan, Keluar (kecil, di pojok).
- Tidak ada HUD atau tombol dermaga saat menu terbuka.

### 4.2 HUD di dermaga dan di laut
- Kiri atas: kartu kecil hari dan jam (ikon matahari/bulan), cuaca.
- Kanan atas: uang (ikon koin kuning), BBM (ikon jeriken), energi (ikon petir) sebagai pil berwarna.
- Kiri bawah: reputasi (bintang) dan kecurigaan (ikon mata) sebagai meteran bulat kecil.
- Bawah tengah di dermaga: 5 tombol bangunan sebagai ikon bulat besar dengan label (TPI, Toko, SPBUN, Penginapan, Melaut).
- Saat patroli dekat: tepi layar berkedip merah-biru (hook `ScreenFx.SetAlert01` sudah ada) + ikon radar.

### 4.3 Saat memancing
- UI minimal: bar vertikal di samping kapal (bukan panel besar), meter tensi melingkar kecil, teks tanda gigitan singkat
  ("Getar cepat...", "Tarikan berat!").
- Perhatian utama di dunia 3D: joran, tali, cipratan, ikan (dokumen 08 bagian 9).

### 4.4 Meja sortir dan kartu ikan
- Kartu spesies seperti referensi "Select fish": gambar ikan besar di latar gradien sesuai habitat (karang = toska-ungu,
  laut lepas = biru-ungu), nama lokal besar, nama ilmiah kecil miring, label ukuran vs Lm sebagai pita warna.
- Dua tombol besar: **LEPAS** (toska, ikon gelombang) dan **SIMPAN** (laut, ikon palka). Bila di bawah Lm,
  tombol SIMPAN berubah oranye dengan ikon peringatan (bukan teks hukum panjang).

### 4.5 Fishdex / koleksi
- Grid kartu ikan seperti referensi kotak ikan. Ikan yang belum ditemukan = siluet.
- Bintang 1-3 di setiap kartu, rekor ukuran, status hukum sebagai ikon (perisai = dilindungi).

### 4.6 Popup hasil dan hadiah
- Seperti referensi medali "Congrats": medali/bintang besar, tombol "Ambil" pil besar.
- Laporan harian sebagai kartu ringkas: ikon + angka besar, bukan tabel teks.

---

## 5. Catatan implementasi Unity (untuk Orang 2)

- Canvas: Screen Space Overlay, `CanvasScaler` Scale With Screen Size, referensi 1920x1080, match 0.5.
- Sprite panel dan tombol: sprite putih bulat 9-slice (bisa dibuat Orang 1 sebagai kit kecil: kartu, pil, lingkaran,
  bayangan) lalu diwarnai lewat `Image.color`. Gradien lewat sprite gradien abu-abu yang diwarnai, atau shader UI sederhana.
- Animasi: coroutine kecil atau `AnimationCurve` (tidak perlu paket tambahan). Hindari alokasi per frame.
- Satu `UIScreenManager` yang memastikan hanya satu layar aktif (menghapus masalah tombol dermaga di belakang menu).
- Ikon: sebaiknya satu gaya (outline tebal, isi warna). Bisa dibuat Orang 1 dari Blender (render ikon 3D kecil) agar
  senada dengan dunia 3D.

## 6. Pembagian tugas UI

| Tugas | Pemilik |
|---|---|
| Kode UI, layout, animasi, alur layar | Orang 2 |
| Kit sprite UI (9-slice, ikon, logo) dan kamera menu di DockScene | Orang 1 (bila diminta Orang 2) |
| Teks Bahasa Indonesia, nama, deskripsi Fishdex | Orang 3 |
