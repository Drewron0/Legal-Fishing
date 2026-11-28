# Audit Desain Mendalam & Roadmap Pengembangan: Dermaga Lestari 3D

Dokumen ini membedah kelemahan struktural pada prototipe **Dermaga Lestari 3D** saat ini—bukan sekadar gejala permukaan—melalui kacamata lintas pemangku kepentingan, lalu merumuskannya menjadi *checklist* perbaikan teknis dan desain yang realistis.

---

## Bagian 1: Debat Internal Lintas Perspektif (Menentukan Arah Game)

Sebelum masuk ke daftar masalah, penting untuk melihat tarik-menarik kepentingan yang menentukan apakah game ini akan terasa **"seru & berkesan"** atau justru **"terasa seperti kuis penyuluhan"**:

* **Pemain Gen Z:** *"Jujur, 10 menit pertama seru nyobain 6 alat tangkap, tapi habis itu aku tahu polanya: asal patuh, pasti aman dan menang. Nggak ada alasan buat main ulang, nggak ada koleksi atau build unik, dan pas pulang langsung kena denda otomatis bikin terasa kaku kayak buku PPKn."*
* **Hobi Mancing (*Angler*):** *"Di game ini, semua ikan rasanya sama saat ditarik! Ikan Kembung 15 cm sama Tuna 75 cm tarikannya baru ketahuan jenisnya SETELAH menang minigame. Padahal serunya mancing itu baca arus, nebak ikan apa yang nyambar dari pola tarikannya, dan nyocokin umpan."*
* **Nelayan Lokal:** *"Di dunia nyata, nelayan pakai pukat atau jual ke tengkulak itu jarang karena 'jahat', tapi karena kepepet—BBM mahal, cuaca buruk 2 hari nggak bisa melaut, sementara cicilan kapal dan uang makan keluarga jalan terus. Di game ini hidup terlalu nyaman; nggak ada tekanan ekonomi yang bikin pilihan ilegal itu terasa masuk akal."*
* **Polisi Air / Pengawas PSDKP:** *"Kenapa petugas dermaga bisa tahu persis nelayan buang 1 botol plastik atau nyenggol karang 5 mil di tengah laut? Di lapangan kami nggak maha tahu! Kami bergantung pada jangkauan patroli, radar/VMS, suara ledakan bom, dan inspeksi fisik isi palka saat sandar."*
* **Pemerintah (KKP):** *"Fokusnya jangan cuma denda dan sanksi. Regulasi PIT (Penangkapan Ikan Terukur) dan ekolabel itu punya insentif nyata—misalnya akses ekspor harga tinggi, subsidi BBM khusus nelayan patuh, atau bantuan koperasi. Dan dampak ekologi harusnya spesifik per populasi ikan, bukan cuma satu bar persen."*
* **Dosen Penguji (Perspektif Rubrik 3D & SDG):** *"Model 3D dermaga dan perahu sudah ada, tapi saat minigame pemain malah sibuk melihat kotak UI 2D di kanan layar. Kalau objek 3D-nya ikut bereaksi langsung terhadap gameplay dan cerita (konflik yang berkembang), nilainya baru bisa tembus 85–100."*

**Kesimpulan Debat:** Game ini tidak boleh menjadi *"Simulator Patuh = Menang, Nakal = Kalah Instan"*. Game ini harus bergeser menjadi **"Simulator Dilema Bertahan Hidup & Ekologi"** di mana jalan ilegal terasa *menggiurkan dan berisiko kucing-kucingan*, jalan legal butuh *strategi dan kesabaran*, dan dunia 3D menjadi medium utama penyampai konsekuensinya.

---

## Bagian 2: Akar Masalah Desain & Checklist Solusi Konkret

### 1. Hukum "Maha Tahu" (*Omniscient Enforcement*) & Ekonomi Tanpa Tekanan Mematikan Dilema Moral
**Akar Masalah:** Saat ini, biaya hidup harian = Rp 0, sedangkan `showTripDebrief()` otomatis mendeteksi 100% pelanggaran yang terjadi di tengah laut (termasuk buang sampah dan alat ilegal) dan langsung mendenda + menyita ikan. Akibatnya, alat ilegal (Cantrang & Bom) adalah "tombol bunuh diri" tanpa insentif rasional. Tidak ada dilema, tidak ada ketegangan, dan tidak ada alasan untuk *replay* dengan strategi berbeda.

**Checklist Perbaikan:**
* [ ] **a. Tambahkan Biaya Tetap Harian (Tekanan Ekonomi Realistis):** Terapkan tagihan harian saat istirahat (misal: Nafkah & Perawatan Kapal Rp 45.000/hari, naik saat hari ke-4 karena harga BBM naik atau cuaca buruk 2 hari berturut-turut). Jika kas minus, pemain terpaksa meminjam ke **Tengkulak** dengan bunga—ini menciptakan alasan organik mengapa pemain tergoda melanggar aturan.
* [ ] **b. Pisahkan Sistem Deteksi Laut vs. Inspeksi Dermaga (Hapus Efek "Maha Tahu"):**
  * *Di Laut:* Pelanggaran seperti Bom Ikan, Pukat, Lampu Mati, atau Buang Sampah hanya terdeteksi jika **Kapal Patroli PSDKP 3D** sedang melintas dalam radius jarak tertentu (tampilkan indikator radar/jarak kapal patroli). Jika jauh dari patroli, pelanggaran lolos dari denda—*tetapi tetap merusak ekosistem!*
  * *Di Dermaga:* Pemeriksaan TPI hanya mengecek bukti fisik yang bisa dilihat: isi boks ikan (ukuran & spesies dilindungi), kuota PIT, dan alat ilegal yang terpasang di perahu.
* [ ] **c. Hadirkan Dua Jalur Penjualan & *Playstyle* (Meningkatkan Replayability):** Selain TPI Resmi (aman, butuh patuh aturan, bonus ekolabel), sediakan opsi **"Dermaga Tikus / Kapal Tengkulak"** di malam hari yang mau membeli ikan *juvenile*/dilindungi tanpa pemeriksaan, tetapi menaikkan indeks kecurigaan patroli dan mempercepat kolaps ekosistem.

---

### 2. Ikan Baru Di-Generate *Setelah* Minigame Berakhir (Sensasi Memancing Terasa Hampa)
**Akar Masalah:** Di kode saat ini, pemain menekan tombol tangkap $\rightarrow$ main minigame generik $\rightarrow$ baru setelah menang fungsi `generateFishObject()` mengacak ikan apa yang didapat. Dari sudut pandang *angler* dan pemain game, ini menghilangkan seluruh *skill expression*, antisipasi, dan identitas spesies.

**Checklist Perbaikan:**
* [ ] **a. Balik Alur Kode (*Pre-Roll Fish*) & Beri Kepribadian Tarikan Tiap Spesies:** Tentukan spesies dan ukuran (cm) di awal sebelum minigame mulai, lalu ubah perilaku minigame berdasarkan data ikan tersebut:
  * *Tuna Sirip Kuning:* Tarikan sangat cepat, sering melakukan *dash* mendadak ke atas/bawah.
  * *Kakap/Kerapu:* Berat di dasar, sering menyentak pendek.
  * *Cumi Malam:* Gerakan naik-turun ritmis dan licin.
  * *Penyu / Hiu (Dilindungi):* Tarikan sangat berat tapi konstan/lambat—pemain berpengalaman bisa **mengenali pola tarikan satwa dilindungi** lalu memilih tombol **"Potong/Kendurkan Tali"** untuk melepasnya lebih cepat demi menghemat waktu dan tenaga!
* [ ] **b. Tambahkan Fase *Scouting* 3D Sebelum Lempar Kail:** Munculkan 2–3 titik **Riak Air / Gerombolan Burung Laut 3D** yang berpindah-pindah di sekitar kapal. Pemain mengklik langsung titik riak di air 3D untuk melempar ke sana (memberi bonus peluang ikan dewasa/langka), alih-alih sekadar menekan tombol HUD *"Tangkap"*.
* [ ] **c. Buat Sinergi Nyata antara Umpan, Waktu, dan Spesies:** Ganti satu modifikasi *"Umpan Segar"* menjadi pilihan umpan spesifik di Warung (misal: *Umpan Udang* menarik Kakap/Kerapu di terumbu; *Umpan Cumi* menarik Tuna di laut lepas). Ini membuat pemain belajar membaca kondisi laut.

---

### 3. Dunia 3D Masih Berperan Sebagai "Latar Belakang", Bukan Ruang Bermain Utama
**Akar Masalah:** Sebagian besar interaksi inti masih terjadi di dalam jendela modal 2D (`#mg-rod`, `#sorting-modal`, `#auction-modal`). Saat ikan tertangkap, yang muncul di meja sortir adalah gambar SVG 2D, bukan objek 3D. Untuk tugas kuliah dengan bobot **3D Modelling 30%**, ini menyia-nyiakan potensi visual 3D.

**Checklist Perbaikan:**
* [ ] **a. Tampilkan Model Ikan 3D di Dalam Aksi & Meja Sortir:**
  * Saat minigame selesai, buat animasi singkat ikan 3D melompat keluar dari permukaan air menuju perahu.
  * Saat modal sortir terbuka, arahkan kamera 3D menyorot **Meja Sortir / Dek Perahu** tempat model ikan 3D tersebut diletakkan berdampingan dengan penggaris kayu 3D (skala panjang ikan 3D menyesuaikan `sizeCm`), sehingga pemain benar-benar mengukur objek 3D, bukan gambar SVG datar.
* [ ] **b. Terapkan *Environmental Storytelling* 3D untuk Skor Ekosistem:** Buat perubahan skor `eco` terlihat secara dramatis di lingkungan 3D, bukan cuma angka di pojok kanan atas:
  * `eco < 40%`: Terumbu karang 3D di Jalur IA berubah warna menjadi putih pucat (*coral bleaching*), air makin keruh kehijauan, dan sampah plastik makin sering hanyut.
  * `eco > 75%`: Terumbu karang berwarna cerah, muncul partikel/siluet kawanan ikan kecil berenang di bawah air bening, dan sesekali sirip lumba-lumba 3D melintas.
* [ ] **c. Berikan Kontrol Kemudi Ringan (WASD / Klik Air) di Zona Tangkap:** Biarkan pemain menggeser posisi perahu di area laut (misal dalam kotak area 20x20 unit) untuk mengejar gerombolan ikan 3D, menjauhi terumbu karang saat menebar jaring, atau menghindar dari sorotan lampu kapal patroli di malam hari.

---

### 4. Intisari SDG 14.4 (*Overfishing* & *Tragedy of the Commons*) Belum Terasa Secara Sistemik
**Akar Masalah:** Ekosistem saat ini hanya direpresentasikan oleh satu variabel global (`STATE.eco`). Akibatnya, hubungan sebab-akibat ekologi terasa abstrak. Selain itu, tidak ada nelayan lain di dermaga yang memperlihatkan masalah nyata di lapangan.

**Checklist Perbaikan:**
* [ ] **a. Pecah Skor Ekosistem Menjadi Stok Populasi Per Spesies:** Simpan variabel stok (misal `stock.kakap`, `stock.tuna`, `stock.kembung`). Jika pemain terus mengambil Kakap berukuran *juvenile* (< 32 cm) di Hari 1–2, stok Kakap di Hari 4–7 anjlok hingga hampir mustahil ditemukan (menunjukkan langsung dampak terputusnya siklus reproduksi ikan).
* [ ] **b. Tambahkan Dinamika Harga Pasar TPI (Supply & Demand):** Buat papan harga harian di TPI. Jika ikan tertentu sedang langka atau ada permintaan khusus (misal *"Permintaan Ekspor Tuna Legal: +35%"*), strategi pemain tiap hari akan berubah—memaksa pemain mempertimbangkan kapan harus meng-upgrade izin Jalur II atau mengganti alat tangkap.
* [ ] **c. Hadirkan 2–3 Karakter NPC dengan Konflik Berkembang (Memenuhi Rubrik Cerita 20%):** Tidak perlu animasi kompleks; cukup karakter 3D statis (*low-poly* rapi) di dermaga dengan balon dialog 1–2 kalimat yang bereaksi terhadap pilihan pemain:
  * *Pak RT / Sesama Nelayan:* Di Hari 1 mengeluh ikan makin sedikit; di Hari 4 memuji atau menegur jika pemain memakai Cantrang.
  * *Petugas PSDKP:* Memberi edukasi singkat soal aturan baru atau menyerahkan sertifikat **Nelayan Patuh** (akses subsidi BBM -50%).

---

### 5. Kurangnya *Game Feel (Juice)*, *Progression Hook*, dan Alasan *Replayability* (Perspektif Gen Z)
**Akar Masalah:** Setelah pemain mencoba semua alat, tidak ada target jangka panjang selain menunggu Hari ke-7 berakhir. Selain itu, umpan balik sensorik (*visual/audio juice*) saat berhasil menarik ikan besar atau lolos dari patroli masih terlalu datar.

**Checklist Perbaikan:**
* [ ] **a. Tambahkan *Fishdex* (Jurnal Spesies & Rekor Ukuran) + Sistem Pencapaian Ringkas:** Catat spesies yang pernah ditangkap, rekor panjang terbesar (cm), dan status legalitasnya. Pemain Gen Z sangat menyukai progres koleksi (misal: *"Tangkap Tuna > 70 cm saat Badai Hujan"* atau *"Selesaikan 7 Hari dengan 0 Pelanggaran"*).
* [ ] **b. Tingkatkan *Game Feel* Tanpa Menambah Teks:**
  * Tambahkan *camera shake* halus saat tarikan ikan besar, gelombang badai, atau ledakan bom ikan.
  * Tambahkan *hit-stop* (jeda 80ms) + kilatan warna emas saat sentakan **Joran Carbon** tepat di tengah *sweet spot*.
  * Berikan *vignette* cahaya biru-merah samar di tepi layar saat Kapal Patroli PSDKP mendekat di malam hari untuk membangun tensi secara instan tanpa satu kata pun.
* [ ] **c. Sediakan Mode *Endless* / Tantangan Khusus Setelah Hari ke-7:** Setelah layar *Ending* muncul, beri opsi **"Lanjutkan Mode Bebas"** atau **"Mulai Tantangan Musim Paceklik"** (cuaca dominan angin/badai + kuota ketat) agar game tetap punya nilai main ulang.

---

### 6. Keterbacaan UI & Beban Kognitif Saat Memeriksa Aturan
**Akar Masalah:** Meskipun jumlah teks sudah dikurangi, pemain masih harus bolak-balik membuka *modal* Papan Aturan untuk menghafal batas ukuran (cm) 7 spesies ikan saat berada di layar sortir. Ini memutus ritme permainan (*flow*).

**Checklist Perbaikan:**
* [ ] **a. Terapkan *Diegetic Reference* (Penggaris Bertanda):** Setelah pemain menangkap atau memeriksa suatu spesies untuk pertama kalinya, tampilkan **garis putus-putus samar** di penggaris layar sortir sebagai "catatan ingatan nelayan" (atau hanya muncul jika pemain membeli item *Buku Saku KKP* di Warung). Dengan begitu, di awal pemain tetap harus teliti mengecek Papan Aturan, namun di pertengahan game ritmenya menjadi jauh lebih mulus.
* [ ] **b. Visualisasikan *Modifier* Lewat Ikon + Panah, Bukan Teks Panjang:** Ganti *badge* teks seperti `Kail Lingkar +28%` atau `Umpan: Liar++` di minigame menjadi ikon kecil dengan indikator panah hijau/merah (`[Ikon Zona ▲]` `[Ikon Arus ▼]`) agar mata pemain tetap fokus ke pergerakan bar dan animasi 3D.

---

## Ringkasan Prioritas Eksekusi (Jika Waktu Kuliah Terbatas)

Jika kamu hanya punya waktu untuk mengerjakan **3 perubahan dengan dampak terbesar** terhadap keseruan sekaligus nilai rubrik dosen:
1. **Pre-roll spesies ikan + pola tarikan unik** (mengubah minigame dari repetitif menjadi penuh taktik).
2. **Biaya hidup harian + sistem deteksi patroli berbasis jarak** (menghidupkan dilema moral legal vs. ilegal dan alasan *replay*).
3. **Model ikan 3D di meja sortir + perubahan warna terumbu karang 3D sesuai ekosistem** (mendongkrak nilai 3D Modelling & integrasi SDG secara langsung).