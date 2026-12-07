# 07 - Review Objektif Dermaga Lestari 3D dari Banyak Sudut Pandang

Ditulis 2026-11-28 oleh Orang 1 (dibantu Claude Code), setelah build `.exe` pertama dan membaca kode gameplay
yang sebenarnya (`Assets/Scripts`). Tujuannya jujur: apa yang sudah kuat, apa yang terasa lemah, dan apa yang
sebaiknya diubah. Bukan untuk menyalahkan siapa pun; semua orang di tim bisa memakai daftar ini.

Cara membaca:
- Setiap sudut pandang berisi: **komentar** (gaya bicara orang itu), **fakta di game saat ini** (dicek dari kode),
  **usulan perbaikan**, dan **pemilik** (Orang 1 / 2 / 3, lihat README).
- Prioritas: **P1** = mengubah nilai/kesan saat demo, **P2** = penting untuk kualitas, **P3** = bagus kalau sempat.
- Rancangan detail mekanik memancing ada di `mekanik-memancing.md`. Data spesies dan alat nyata ada di
  `../referensi/spesies-dan-alat-tangkap.md`. Arah visual UI ada di `antarmuka/panduan-gaya.md`.

---

## 1. Ringkasan dalam satu halaman

**Yang sudah kuat**
- Dunia 3D lengkap dan konsisten: 46 model dari generator Python, 3 scene, air dengan ombak, siang/malam, badai,
  karang yang memutih saat ekosistem rusak. Build Windows jalan 115-160 fps di 1080p (laptop dengan GPU terintegrasi).
- Tema jelas dan jarang dipakai game lain: hukum perikanan Indonesia, PIT, satwa dilindungi, dilema nelayan.
- Struktur cerita 7 hari dengan 4 ending dan sistem reputasi, kecurigaan, utang, ekolabel.
- Bukti proses kuat (generator kode, Git history, dokumen teknis).

**Yang paling lemah (urut dari dampak terbesar)**
1. **Memancing terasa sama untuk semua ikan dan semua alat.** Minigame saat ini adalah satu kali tekan saat jarum
   ada di zona hijau (`FishingMinigameLogic.cs`). Spesies sudah ditentukan sebelum minigame, hanya 4 pola gerak jarum.
   Alat hanya mengubah lebar zona dan kecepatan jarum.
2. **Pilihan legal hampir selalu benar dan aman**, jadi tidak ada dilema nyata. Tekanan ekonomi terlalu ringan
   (ada Harbor Helper, Emergency Rest, upkeep kecil).
3. **Penegakan hukum terasa maha tahu.** Setiap kali pulang, semua ikan di palka diperiksa 100% dan langsung disita
   (`FishingLawValidator.EvaluateDockInspection`). Tidak ada peluang lolos, tidak ada inspeksi acak.
4. **Saat bermain, mata pemain ada di kotak UI 2D, bukan di dunia 3D.** Model kapal, joran, dan ikan tidak bereaksi
   terhadap tarikan. Ini justru inti rubrik grafika komputer.
5. **UI terlihat seperti prototipe** (panel gelap, tombol datar, tombol dermaga tetap terlihat di belakang menu).
6. **Akurasi edukasi perlu dibenahi**: "ukuran minimum legal" ikan bersirip sebenarnya tidak diatur per spesies
   di hukum Indonesia (yang diatur tegas: lobster, kepiting, rajungan). Angka ukuran di game lebih tepat disebut
   "ukuran layak tangkap" berdasarkan ukuran pertama kali matang gonad (Lm). Beberapa angka juga jauh dari nilai
   biologis (contoh: tuna sirip kuning matang sekitar 100 cm, di game 50 cm).
7. **Tidak ada alasan main ulang**: tidak ada koleksi yang berarti, rekor, atau variasi build.

**Perkiraan nilai rubrik jika demo hari ini** (perkiraan tim, bukan nilai resmi)

| Kriteria rubrik | Perkiraan sekarang | Setelah P1 di bawah dikerjakan |
|---|---|---|
| Understanding of process (30%) | 80-90 | 85-95 (tambah video proses) |
| 3D geometry, material, tekstur | 80-90 | 85-95 |
| Game mechanics | 65-75 | 80-90 |
| Gameplay design (tantangan, pilihan bermakna) | 60-70 | 80-90 |
| Player interaction dan feedback | 55-65 | 80-90 |
| Story structure dan conflict (20%) | 70-80 | 80-90 |
| Story-gameplay integration | 60-70 | 80-90 |
| SDG relevance (10%) | 80-90 | 90-95 |
| Presentation (10%) | tergantung latihan | 85-95 |

---

## 2. Sudut pandang satu per satu

### 2.1 Pemain Gen Z (pemain kasual, 16-24 tahun)

> "Jujur 10 menit pertama seru nyobain alat-alatnya, tapi habis itu aku tahu polanya: asal patuh, pasti aman dan
> menang. Nggak ada alasan main ulang, nggak ada koleksi atau build unik, dan pas pulang langsung kena denda otomatis,
> rasanya kaku kayak buku PPKn."

Fakta di game saat ini
- Minigame satu tombol, hasilnya hanya "dapat" atau "tali putus". Tidak ada momen tegang yang panjang.
- Fishdex ada di UI tetapi belum menjadi tujuan (tidak ada hadiah koleksi, tidak ada rekor ukuran).
- Inspeksi dermaga selalu 100%.

Usulan
- P1 (Orang 2): ganti minigame dengan sistem per alat (dokumen 08). Satu pertarungan ikan besar 15-40 detik dengan
  tensi naik turun jauh lebih seru daripada satu kali tekan.
- P1 (Orang 2): Fishdex dengan kartu spesies (foto 3D, nama ilmiah, fakta, rekor ukuran terbesar, bintang 1-3
  untuk "ditangkap", "dilepas dengan selamat", "ukuran trofi"). Lengkapi set = hadiah kosmetik kapal.
- P2 (Orang 2): "loadout" kecil: 2 slot alat + 1 umpan + 1 aksesori (sonar, es, kail lingkar). Kombinasi berbeda
  untuk gaya main berbeda (pemburu trofi, nelayan efisien, pembersih laut).
- P2 (Orang 3): event harian yang tidak bisa ditebak (pesanan restoran, nelayan lain minta tolong, cuaca).
- P3: mode Free Play setelah Hari 7 dengan papan skor pribadi.

### 2.2 Pemancing hobi (angler)

> "Semua ikan rasanya sama saat ditarik. Kembung 15 cm sama Tuna 75 cm baru ketahuan jenisnya setelah menang
> minigame. Padahal serunya mancing itu baca arus, nebak ikan apa yang nyambar dari pola tarikannya, dan nyocokin umpan."

Fakta di game saat ini
- Spesies dan ukuran sudah diundi sebelum minigame (`PreparePreRolledCatch`). Pemain tidak bisa menebak.
- Umpan hanya menggeser peluang "Common" ke "High". Tidak ada pengaruh waktu, arus, kedalaman, atau jenis kail.

Usulan
- P1 (Orang 2): **tanda gigitan (bite signature)** per spesies sebelum strike: pola pelampung atau ujung joran
  (kembung: getar cepat kecil; kerapu: satu tarikan berat lalu diam; cumi: tarikan pelan bertahap; tuna: langsung
  kabur jauh). Pemain yang jeli bisa menebak ikan dan memilih: strike sekarang, tunggu, atau lepas.
- P1 (Orang 2): **perilaku bertarung per spesies**: kerapu dan kakap lari ke karang (tali putus kalau tidak cepat
  diangkat), tenggiri dan tuna lari panjang (harus atur drag), kuwe menarik kuat berulang, cumi harus ditarik halus
  (terlalu kencang, tentakel lepas).
- P2 (Orang 2): modifier nyata: jam (pagi dan sore lebih aktif), pasang surut, fase bulan (cumi lebih banyak saat
  bulan gelap dengan lampu), kedalaman, jenis umpan (udang hidup, potongan cumi, umpan tiruan/jig).
- P2 (Orang 1): joran 3D melengkung sesuai tensi, tali bergetar, ikan terlihat di air saat mendekat.

### 2.3 Nelayan lokal

> "Di dunia nyata, nelayan pakai pukat atau jual ke tengkulak itu jarang karena jahat, tapi karena kepepet.
> BBM mahal, cuaca buruk 2 hari nggak bisa melaut, sementara cicilan kapal dan uang makan keluarga jalan terus.
> Di game ini hidup terlalu nyaman."

Fakta di game saat ini
- Upkeep Rp15.000-20.000 per hari, ada Harbor Helper (+Rp12.000 bila uang di bawah Rp10.000) dan Emergency Rest.
  Keduanya bagus untuk mencegah softlock, tetapi juga menghapus rasa terdesak.
- Tidak ada keluarga, cicilan kapal, atau hari tidak bisa melaut.

Usulan
- P1 (Orang 3 desain, Orang 2 kode): **kebutuhan keluarga** sebagai biaya tetap yang terlihat (makan, sekolah adik,
  obat ibu). Tidak membuat game over, tetapi menurunkan "kesejahteraan keluarga" yang memengaruhi ending dan dialog.
- P1: **cicilan kapal** ke koperasi atau ke Juragan Darma. Telat bayar = bunga naik atau kapal ditahan 1 hari.
- P2: **cuaca membatasi melaut** (Hari 6 badai: melaut tetap bisa tetapi berisiko tinggi; ada hari angin kencang
  yang membuat Open Sea ditutup). Pilihan ilegal menawarkan hasil cepat justru di hari-hari ini.
- P2: Harbor Helper tetap ada, tetapi dibayar dengan tenaga (energi) atau reputasi kecil, bukan gratis.
- P2: perlihatkan perbandingan harga TPI vs tengkulak secara jujur (tengkulak membayar tunai di tempat, TPI
  kadang harus antre atau harga jatuh saat panen raya).

### 2.4 Pengawas perikanan / Polisi Air / PSDKP

> "Kenapa petugas dermaga bisa tahu persis nelayan buang 1 botol plastik atau nyenggol karang 5 mil di tengah laut?
> Kami nggak maha tahu. Kami bergantung pada jangkauan patroli, radar/VMS, suara ledakan bom, dan inspeksi fisik
> isi palka saat sandar."

Fakta di game saat ini
- Di laut, pelanggaran sudah memakai radius patroli (`IsPlayerDetectedByPatrol`, radius 18 m, bom x3). Ini bagus.
- Di dermaga, semua ikan di palka selalu diperiksa dan disita (deterministik).
- Membuang sampah dicek dengan "patroli dekat atau tidak", tetapi tidak ada saksi lain.

Usulan
- P1 (Orang 2): **inspeksi dermaga berbasis peluang**: peluang diperiksa = dasar 25% + kecurigaan/2, naik bila
  VMS dimatikan, turun bila logbook rapi dan reputasi tinggi. Bila diperiksa, petugas mengambil sampel 3 ikan dulu,
  baru periksa penuh kalau ditemukan pelanggaran. Pemain merasakan risiko, bukan hukuman otomatis.
- P1: **ledakan bom terdengar jauh** (radius suara besar). Nelayan lain bisa melapor. Hari berikutnya patroli
  mendatangi zona itu.
- P2: **VMS/AIS dan logbook** sebagai alat nyata: memasang VMS mengurangi kecurigaan dan membuka subsidi, tetapi
  membuat posisi pemain terlihat. Mematikannya menaikkan kecurigaan.
- P2: **saksi**: nelayan NPC di laut bisa melihat pemain membuang sampah atau memakai jaring; Mbak Sari di TPI
  bisa curiga pada ikan kecil yang dijual.
- P2 (Orang 1): lampu dan sirene patroli, radar vignette, suara ledakan dari kejauhan (hook sudah ada).

### 2.5 Pemerintah (KKP)

> "Fokusnya jangan cuma denda dan sanksi. Regulasi PIT dan ekolabel punya insentif nyata: akses pasar yang
> harganya lebih tinggi, subsidi BBM untuk nelayan patuh, bantuan koperasi. Dan dampak ekologi harusnya spesifik
> per populasi ikan, bukan cuma satu bar persen."

Fakta di game saat ini
- Insentif sudah ada (ekolabel +25% harga, subsidi BBM -30%), tetapi hanya angka, tidak terasa sebagai "akses".
- Ekologi dihitung per zona sebagai satu persen (`EcoPopulationManager`), lalu satu nilai menggerakkan visual karang.

Usulan
- P1 (Orang 2): **stok per spesies** (misal 0-100 untuk 8 spesies utama). Menangkap ikan muda menurunkan stok lebih
  besar daripada menangkap ikan dewasa. Stok rendah = ikan itu makin jarang menggigit. Fishdex menampilkan status stok.
- P1 (Orang 3): **insentif sebagai pintu yang terbuka**: kontrak koperasi (harga tetap, bayar lunas), pembeli
  ekspor yang hanya menerima ikan berlabel dan grade A, bantuan alat ramah lingkungan (kail lingkar, bubu) dari dinas.
- P2: kuota PIT terasa nyata: kuota zona ditampilkan, ada sistem "kuota habis = zona tutup untuk semua nelayan".
- P2: zona konservasi (daerah perlindungan laut) di peta: dilarang menangkap, tetapi ikan di sekitarnya lebih banyak
  (efek limpahan / spillover). Ini pelajaran nyata yang menarik.

### 2.6 Dosen penguji (rubrik grafika 3D dan SDG)

> "Model 3D dermaga dan perahu sudah ada, tapi saat minigame pemain malah sibuk melihat kotak UI 2D di kanan layar.
> Kalau objek 3D-nya ikut bereaksi langsung terhadap gameplay dan cerita, nilainya baru bisa tembus 85-100."

Fakta di game saat ini
- Meja sortir 3D sudah ada (ikan diskalakan di samping penggaris) dan itu titik kuat.
- Minigame dan banyak keputusan cerita masih di panel 2D.

Usulan
- P1 (Orang 1 aset dan hook, Orang 2 pemicu): selama bertarung, kamera mendekat ke kapal; joran melengkung, tali
  menegang dan bergetar, cipratan di titik ikan, ikan muncul ke permukaan saat lelah. UI cukup bar tensi tipis.
- P1 (Orang 1): perubahan dunia per hari terlihat jelas: sampah bertambah, karang memutih, kapal trawler terlihat di
  cakrawala, dermaga lebih ramai saat reputasi tinggi.
- P2 (Orang 1): animasi NPC sederhana (menoleh, menunjuk) saat dialog, kamera sinematik pendek saat event cerita.
- P2: video proses Blender ke Unity 60-90 detik untuk presentasi (bahan sudah ada di `Docs/presentasi/bukti-proses/`).

---

## 3. Sudut pandang tambahan

### 3.1 Peneliti biologi laut
> "Ukuran 'legal' di game sebenarnya ukuran pertama kali matang gonad, dan beberapa angkanya terlalu kecil.
> Penyu bukan 'tangkapan', tetapi tangkapan sampingan; yang penting cara melepasnya."
- P1 (Orang 3): ganti istilah "ukuran minimum legal" untuk ikan bersirip menjadi "ukuran layak tangkap (Lm)"
  dan jelaskan di Fishdex. Simpan istilah "ukuran minimum legal" untuk lobster, kepiting, rajungan bila ditambahkan.
- P1 (Orang 3): perbarui angka Lm memakai tabel di dokumen 09 (rentang literatur, cek ulang di FishBase).
- P2 (Orang 2): mekanik melepas yang benar: potong tali dekat kail, jangan tarik penyu ke kapal; kail lingkar
  mengurangi kail tertelan sehingga ikan yang dilepas lebih mungkin hidup (tampilkan "peluang hidup setelah dilepas").

### 3.2 Guru / pendidik SDG
> "Bagus kalau pemain bisa menjelaskan kembali kenapa ikan kecil dilepas. Sekarang pesannya muncul sebagai teks denda."
- P2 (Orang 3): ganti teks denda dengan sebab-akibat yang terlihat: grafik stok spesies turun, karang memutih,
  nelayan tua bercerita dulu ikan ini banyak.
- P2: kuis pendek opsional di Fishdex, bukan wajib.

### 3.3 Penggemar game simulasi santai (Stardew Valley, Harvest Moon)
> "Aku main buat rutinitas yang enak: pagi berangkat, sore jual, malam upgrade. Kontrol mancing harus beda per alat
> dan bisa dikuasai, ada progress skill."
- P1 (Orang 2): minigame yang bisa dikuasai (dokumen 08), naik level keahlian per alat (bar tensi lebih lebar,
  tanda gigitan lebih jelas).
- P2: jadwal harian yang terasa: pasang surut, waktu ikan aktif, toko tutup malam, pasar pagi.

### 3.4 Tengkulak / penadah (sudut pandang antagonis)
> "Saya bukan monster. Saya kasih pinjaman saat bank tidak mau, saya beli saat TPI tutup."
- P2 (Orang 3): beri Juragan Darma alasan yang manusiawi dan tawaran yang benar-benar menggoda, agar pilihan legal
  terasa sebagai keputusan, bukan jawaban kuis.

### 3.5 Aktivis lingkungan / LSM laut
> "Sampah plastik dan jaring hantu bagus diangkat. Tambahkan juga dampak jangka panjang yang tidak langsung terlihat."
- P2: jaring yang hilang di badai menjadi jaring hantu milik pemain sendiri (bisa diambil kembali).
- P3: program transplantasi karang (Bioreeftek sudah ada modelnya) sebagai aktivitas sukarela yang menaikkan eco.

### 3.6 Penilai aksesibilitas dan UX
- P1 (Orang 2): semua teks Bahasa Indonesia, ukuran huruf terbaca di 1366x768, kontras cukup.
- P2: minigame tidak hanya mengandalkan warna merah/hijau (tambahkan bentuk atau ikon) untuk buta warna.
- P2: opsi "mudah" (zona lebih lebar) tanpa mengurangi pesan edukasi.

### 3.7 Penonton presentasi 5 menit
- P1 (Orang 3): demo harus memperlihatkan dalam 5 menit: satu tangkapan seru, satu dilema (lepas ikan kecil atau
  simpan), satu konsekuensi 3D (karang memutih atau pulih), satu momen patroli. Pakai tombol Demo Shortcut di menu jeda.

---

## 4. Masalah akurasi yang harus diperbaiki (Orang 3, sumber di dokumen 09)

| Hal | Di game sekarang | Seharusnya |
|---|---|---|
| Ukuran ikan bersirip | Disebut "ukuran minimum legal" | "Ukuran layak tangkap" berdasar Lm; ukuran minimum legal hanya untuk lobster, kepiting, rajungan (Permen KP terbaru tentang lobster/kepiting/rajungan) |
| Tuna sirip kuning | Layak tangkap 50 cm | Lm sekitar 100 cm (cakalang lebih cocok sebagai ikan pelagis harian; lihat 09) |
| Tenggiri | 40 cm | Lm sekitar 65-80 cm |
| Kerapu macan | 30 cm | Lm sekitar 50 cm |
| Kakap merah (L. malabaricus) | 30 cm | Lm sekitar 40-50 cm |
| Ikan napoleon | Ditandai CITES | CITES Appendix II dan dilindungi terbatas di Indonesia (perdagangan hanya ukuran tertentu); jangan dijual di TPI |
| Pari manta | Dilindungi | Benar, dilindungi penuh (Kepmen KP 4/2014) |
| Hiu martil | CITES II | Benar; Indonesia juga melarang pengeluarannya ke luar negeri (Permen KP 5/2018). Bukan "dilindungi penuh" |
| Bom ikan | Pasal 84 | Benar (bahan peledak, bahan kimia/potasium, setrum termasuk). Cek sanksi setelah UU 6/2023 |
| Jaring mata rapat | Pasal 85 | Benar sebagai alat yang merusak; jalur dan alat diatur Permen KP 36/2023 (pengganti 18/2021) |

Catatan: angka biologis adalah rentang dari literatur umum (FishBase dan studi lokal). Sebelum presentasi,
Orang 3 mengecek ulang dan mencantumkan sumber di Fishdex.

---

## 5. Sepuluh langkah dengan dampak terbesar (urut)

| # | Langkah | Pemilik | P | Perkiraan usaha |
|---|---|---|---|---|
| 1 | Minigame per alat + tanda gigitan + perilaku spesies (MVP: joran, pancing ulur, bubu) | Orang 2 | P1 | 2-3 hari |
| 2 | Joran, tali, cipratan, ikan 3D bereaksi saat bertarung; kamera mendekat | Orang 1 (+2 pemicu) | P1 | 1-2 hari |
| 3 | UI baru bergaya playful dan vibrant (dokumen 10) | Orang 2 | P1 | 1-2 hari |
| 4 | Inspeksi dermaga berbasis peluang + suara bom terdengar jauh + saksi | Orang 2 | P1 | 0.5 hari |
| 5 | Tekanan ekonomi: keluarga + cicilan kapal + hari cuaca buruk | Orang 3 desain, Orang 2 kode | P1 | 1 hari |
| 6 | Stok per spesies + Fishdex kartu spesies nyata dengan rekor | Orang 2 (+3 data) | P1 | 1 hari |
| 7 | Koreksi istilah dan angka Lm, status hukum | Orang 3 | P1 | 0.5 hari |
| 8 | Model spesies dan alat tambahan dari katalog 09 (prioritas A) | Orang 1 | P2 | 1-2 hari |
| 9 | Insentif sebagai akses (koperasi, pembeli ekspor) | Orang 3 + 2 | P2 | 1 hari |
| 10 | Video proses + latihan demo 2x | Orang 3 (+1 bahan) | P1 | 0.5 hari |
