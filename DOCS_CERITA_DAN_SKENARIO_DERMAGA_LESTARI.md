# Dokumen Desain Narasi & Skenario Bercabang: **DERMAGA LESTARI 3D**
**Tema:** *Simulator Dilema Bertahan Hidup, Hukum Perikanan (*Legal Fishing*), & Konservasi Laut (SDG 14)*  
**Target Kualitas:** Skor Rubrik **85–100** (Kriteria *Storyline 20%*, *Problem & Message 10%*, *Gameplay Design & Integration 30%*, dan *Presentation 10%*)

---

## Daftar Isi
1. [Fondasi Hukum *Legal Fishing* & Keterkaitan Rubrik SDG 14](#1-fondasi-hukum-legal-fishing--keterkaitan-rubrik-sdg-14)
2. [Premis, *Worldbuilding*, & Profil Karakter](#2-premis-worldbuilding--profil-karakter)
3. [Arsitektur State Narasi & Sistem Percabangan (Siap Porting ke C# Unity)](#3-arsitektur-state-narasi--sistem-percabangan-siap-porting-ke-c-unity)
4. [Alur Cerita Utama 7 Hari (4 Babak & Skenario Bercabang Detail)](#4-alur-cerita-utama-7-hari-4-babak--skenario-bercabang-detail)
5. [4 Ending Utama (Resolusi Berbasis Aksi Pemain)](#5-4-ending-utama-resolusi-berbasis-aksi-pemain)
6. [Skenario Sampingan (*Dynamic Sea & Dock Events*) untuk *Replayability*](#6-skenario-sampingan-dynamic-sea--dock-events-untuk-replayability)
7. [Integrasi Langsung ke Dunia 3D (Blender & Unity)](#7-integrasi-langsung-ke-dunia-3d-blender--unity)
8. [Struktur Data Dialog C# / JSON (Siap Pakai untuk Unity)](#8-struktur-data-dialog-c--json-siap-pakai-untuk-unity)
9. [Naskah Demo Presentasi (Target 10% Nilai Presentasi Sempurna)](#9-naskah-demo-presentasi-target-10-nilai-presentasi-sempurna)

---

## 1. Fondasi Hukum *Legal Fishing* & Keterkaitan Rubrik SDG 14

Agar game tidak terasa seperti *"kuis penyuluhan yang kaku"*, setiap aturan hukum harus hadir sebagai **konflik nyata** di lapangan—bukan sekadar pop-up teks. Berikut adalah pemetaan hukum perikanan Indonesia & target **SDG 14 (*Life Below Water*)** ke dalam mekanik dan cerita game:

| Aspek Hukum / SDG | Dasar Hukum Nyata (Konteks Indonesia) | Representasi di Cerita & Gameplay |
| :--- | :--- | :--- |
| **SDG 14.4: Akhiri *Overfishing* & IUU Fishing** | **PP No. 11 Tahun 2023** tentang **Penangkapan Ikan Terukur (PIT)** (sistem kuota tangkap harian/zona WPP-NRI). | Setiap zona (*Coral Reef* = 5 ekor/hari; *Open Sea* = 3 ekor/hari) memiliki kuota lestari. Melebihi kuota memicu penurunan populasi keesokan harinya & menutup zona sementara jika poin pelanggaran $\ge 3$. |
| **Ukuran Layak Tangkap (*Minimum Legal Size*)** | **Permen KP tentang Pengelolaan Jenis Ikan** (prinsip memberi kesempatan ikan bereproduksi minimal 1x sebelum ditangkap). | Ikan yang tertangkap diukur di **Meja Sortir 3D**: *Kembung* ($\ge 20\text{ cm}$), *Kakap Merah* ($\ge 30\text{ cm}$), *Kerapu Macan* ($\ge 30\text{ cm}$), *Cumi-cumi* ($\ge 18\text{ cm}$), *Tenggiri* ($\ge 40\text{ cm}$), *Tuna Sirip Kuning* ($\ge 50\text{ cm}$). Ikan *juvenile* wajib dilepas (*Release*). |
| **Perlindungan Satwa & CITES** | **PP No. 7/1999 & Permen LHK P.106/2018** (Perlindungan Penuh *Penyu Sisik*); **CITES Appendix II & Permen KP No. 5/2018 jo. 61/2018** (*Hiu Martil* — dibatasi ketat & dilarang ekspor tanpa SAJI/SIPJI) | *Penyu Sisik* (*Coral Reef*) & *Hiu Martil* (*Open Sea*) **tidak boleh dijual di TPI Resmi**. Melepas mereka memberi poin reputasi & bonus ekologi; menyimpannya memicu denda **Rp15.000** + 2 Poin Pelanggaran atau godaan jual ke **Pasar Gelap**. |
| **Larangan Alat & Cara Tangkap Merusak** | **UU No. 45 Tahun 2009**: **Pasal 84 jo. Pasal 8** (bom ikan/bahan peledak & racun) dan **Pasal 85** (alat tangkap merusak seperti pukat/cantrang), serta **Pasal 100B UU Cipta Kerja** (sanksi administratif nelayan kecil) | Antagonis (Juragan Darma) menggoda pemain menggunakan alat ilegal (*Jaring Mata Rapat* / *Bom Ikan*) saat ekonomi terjepit. Alat ini memberi hasil instan besar tetapi menghancurkan terumbu karang 3D (*coral bleaching*) dan berisiko penyitaan kapal oleh patroli PSDKP. |
| **Jalur Penangkapan & Izin Kapal** | **Permen KP No. 18 Tahun 2021** tentang Penempatan Alat Penangkapan Ikan & Jalur Penangkapan (Jalur I pesisir vs Jalur II/III laut lepas). | *Coral Reef* (Jalur I) terbuka untuk kapal standar; *Open Sea* (Jalur II+) mewajibkan peningkatan mesin (*Efficient Engine*) & izin melaut yang sah. |
| **SDG 14.1: Kurangi Polusi Sampah Laut** | **Perpres No. 83 Tahun 2018** tentang Penanganan Sampah Laut. | Bungkus *Meal Pack* menciptakan dilema nyata: simpan di kapal (memenuhi slot/harus dibuang ke *Dock Trash Bin*) atau buang ke laut (instan, tapi mengurangi pemulihan populasi ikan $-2/\text{hari}$ jika sampah $\ge 3$). |
| **SDG 14.b: Akses Pasar Adil bagi Nelayan Kecil** | Program **Sertifikasi Hasil Tangkapan Ikan (SHTI) / Ekolabel** & **Koperasi Nelayan / Subsidi BBM Nelayan**. | Pemain yang konsisten patuh membuka akses **Sertifikat Ekolabel** (harga jual TPI naik $+25\%$ & subsidi BBM $-30\%$), membuktikan bahwa *legal fishing* lebih menguntungkan dalam jangka panjang dibanding jerat tengkulak. |

---

## 2. Premis, *Worldbuilding*, & Profil Karakter

### Latar Tempat: **Teluk Dermaga Lestari**
Sebuah desa pesisir yang dulu makmur, kini berada di persimpangan jalan. Selama dua tahun terakhir, tangkapan di zona **Terumbu Karang (*Coral Reef*)** terus menyusut akibat maraknya penangkapan ikan kecil (*juvenile*), sampah plastik, dan rumor adanya kapal luar/penadah yang bermain bom ikan serta pukat di malam hari. Pemerintah baru saja menetapkan **Aturan Penangkapan Ikan Terukur (PIT)** dan mengirim pengawas **PSDKP**, namun banyak nelayan kecil justru tercekik utang dan biaya BBM.

### Karakter Utama (Protagonis)
* **Raka (Pemain, 23 tahun):** Nelayan muda yang baru mewarisi perahu kayu tua milik mendiang ayahnya (*KM Harapan II*). Ayah Raka dikenal sebagai nelayan jujur, tetapi meninggal dengan meninggalkan cicilan perawatan kapal dan kondisi laut yang makin sulit ditebak. Raka harus bertahan hidup selama **7 Hari Siklus Penilaian Koperasi** sambil memutuskan masa depan teluk.

### Karakter Pendukung & Antagonis (NPC di Dermaga 3D & Radio Laut)
1. **Juragan Darma ("Tengkulak Dermaga Tikus") — Antagonis Pragmatis:**
   * *Peran:* Pemilik kapal penadah yang bersandar diam-diam di ujung dermaga saat malam/di luar radar.
   * *Motivasi:* Bukan penjahat kartun—ia merasa aturan pemerintah tidak memberi makan anak-istri nelayan hari ini. Ia menawarkan solusi cepat: pinjaman uang tanpa syarat, membeli ikan *undersized* dan satwa dilindungi (*Penyu Sisik* / *Hiu Martil*) tanpa tanya ukuran, serta menyewakan *Jaring Mata Rapat / Pukat* ilegal.
   * *Konflik:* Setiap bantuan Juragan Darma selalu mengikat Raka dengan **Utang Berbunga** dan **Rekam Jejak Kriminal**.
2. **Inspektur Larasati (Petugas Pengawas PSDKP & Penyuluh Kelautan) — Penegak Hukum & Mentor Sains:**
   * *Peran:* Berjaga di pos TPI dan berpatroli di laut dengan kapal patroli 3D berwarna putih-oranye.
   * *Motivasi:* Menjalankan **UU Perikanan & kuota PIT**, tetapi sadar bahwa penegakan hukum saja tidak cukup tanpa solusi ekonomi. Jika Raka menunjukkan kepatuhan, Larasati memperjuangkan **Subsidi BBM Nelayan** dan **Sertifikasi Ekolabel Ekspor** untuk desa.
   * *Sistem Deteksi Realistis (Anti-"Maha Tahu"):* Di laut, Larasati hanya menangkap pelanggaran jika kapal patroli berada dalam **radius radar/pandangan** atau ada laporan suara ledakan/saksi. Di dermaga, ia memeriksa fisik **palka ikan (ukuran & spesies)** serta **alat yang terpasang di kapal**.
3. **Pak Haji Sabar (Ketua Koperasi Nelayan Tradisional) — Suara Komunitas:**
   * *Peran:* Nelayan senior sahabat mendiang ayah Raka. Perahunya sempat rusak karena karang yang hancur membuat ikan menjauh dan ia harus melaut terlalu jauh.
   * *Motivasi:* Mempertahankan mata pencaharian nelayan kecil secara berkelanjutan. Ia memberi tips membaca arus, memberi quest sampingan (*Harbor Helper* / bersih-bersih karang), dan menjadi cermin moral bagi pilihan Raka.
4. **Mbak Sari (Pengelola TPI, Warung Bekal, & Stasiun BBM) — Nadi Ekonomi Dermaga:**
   * *Peran:* Mengelola *Equipment Shop*, *Fuel Station*, *Inn*, dan papan harga harian TPI.
   * *Fungsi Gameplay:* Memberikan informasi **Harga Pasar Dinamis** (mis. *"Permintaan Ekspor Tuna Legal hari ini +35%!"*) serta info **Prakiraan Cuaca** (Angin kencang / Badai / Laut Tenang).

---

## 3. Arsitektur State Narasi & Sistem Percabangan (Siap Porting ke C# Unity)

Agar cerita **benar-benar terintegrasi dengan gameplay** (bukan teks tempelan), narasi membaca dan memengaruhi variabel berikut:

| Variabel State | Tipe & Rentang | Cara Berubah dari Gameplay | Dampak ke Cerita & Dunia 3D |
| :--- | :--- | :--- | :--- |
| `ecoHealth` | `0 - 100%` (dihitung dari rata-rata populasi *Coral Reef* + *Open Sea* minus penalti sampah) | Melepas ikan kecil/dilindungi ($+$), memungut sampah laut ($+$), *overfishing* ($-$), membuang sampah ke laut ($-$), memakai alat ilegal ($--$). | `< 40%`: Karang 3D memutih (*bleaching*), air keruh kehijauan, sampah mengapung. `> 75%`: Karang cerah, kawanan ikan 3D ramai, lumba-lumba muncul. |
| `reputation` (Kepercayaan Desa & PSDKP) | `0 - 100` *(Mulai: `30`)* | Jual ikan legal di TPI ($+$), bantu Pak Sabar ($+$), lapor kapal ilegal ($++$), tertangkap inspeksi ($--$), bohong ke petugas ($--$). | `>= 70`: Membuka **Sertifikat Ekolabel** (harga jual TPI $+25\%$ & diskon BBM subsidi $-30\%$), dan menentukan apakah warga membela Raka saat klimaks. |
| `suspicion` (Kecurigaan PSDKP) | `0 - 100` *(Mulai: `0`)* | Menjual ke *Dermaga Tikus* ($+20$), menyembunyikan ikan *undersized* ($+10$), menggunakan alat ilegal ($+30$), bekerja sama dengan patroli ($-25$). | `>= 60`: Kapal patroli PSDKP lebih sering berpatroli dekat Raka & inspeksi TPI lebih ketat; lampu sorot & vignetting merah-biru muncul saat malam. |
| `tengkulakDebt` | `Rp0` s.d. `Rp200.000+` *(Mulai: `Rp0`)* | Opsional meminjam modal Rp50.000 ke Juragan Darma di Hari 1 (berbunga jadi Rp60.000, naik Rp80.000 jika menunggak di Hari 4). | Jika masih punya utang di Hari ke-4/5, Juragan Darma memaksa Raka melakukan misi ilegal (menangkap Penyu/Hiu atau overfishing) sebagai bayaran. |
| `dailyUpkeep` | `Rp15.000` *(Hari 1–3 & 7)*; `Rp20.000` *(Hari 4–6 krisis)* | Biaya tidur, nafkah, & perawatan perahu saat memilih *Sleep* (menggantikan sewa tidur Rp5.000 lama agar tekanan ekonomi realistis). | Memaksa pemain menimbang: tetap patuh dengan margin tipis di awal, atau tergoda jalan pintas Juragan Darma. *(Jika uang kurang, tersedia **Emergency Rest** gratis dengan Energi 5/10).* |
| `storyFlags` | `HashSet<string>` | Keputusan di dialog bercabang tiap hari. | Mengubah dialog NPC esok hari, membuka misi rahasia, dan menentukan salah satu dari **4 Ending**. |

> [!TIP]
> **Anti-Softlock Tetap Terjaga:** Seperti pada `dermaga_lestari_revised.html`, jika uang Raka menipis di bawah Rp10.000, fitur **Harbor Helper** (kerja serabutan di dermaga bersama Pak Sabar: sortir peti, bersihkan dermaga, rapikan jaring = +Rp12.000) dan **Emergency Rest** tetap tersedia agar pemain tidak pernah buntu, sekaligus menjadi bagian narasi *"kerja keras nelayan jujur"*.

---

## 4. Alur Cerita Utama 7 Hari (4 Babak & Skenario Bercabang Detail)

Struktur ini dirancang mengikuti kurva dramatik sempurna sesuai rubrik: **Awal (Hari 1–2) $\rightarrow$ Konflik Berkembang (Hari 3–5) $\rightarrow$ Klimaks (Hari 6) $\rightarrow$ Resolusi (Hari 7)**.

---

### BABAK 1: AWAL — WARISAN, TAGIHAN, DAN GODAAN PERTAMA (Hari 1–2)

#### **HARI 1: "Fajar di Dermaga Warisan"**
* **Tujuan Edukasi:** Pengenalan aturan **Ukuran Layak Tangkap**, **Kuota PIT**, dan **Pengelolaan Sampah Kapal**.
* **Kondisi Awal:** Raka memulai dengan modal **Rp50.000**, Bahan Bakar **10/20**, dan Energi **10/10**.
* **Skenario Pembuka (Pagi di Dermaga 3D):**
  * **Pak Haji Sabar** menyambut Raka di dekat perahu *KM Harapan II*: *"Laut pagi ini tidak semurah dulu, Nak. Karang sebelah timur mulai memucat, ikan kembung makin kecil-kecil. Tapi ingat pesan almarhum ayahmu: laut itu tabungan, bukan barang rampasan."*
  * **Inspektur Larasati** mendekat di depan TPI, memberikan **Buku Saku Aturan PIT & Penggaris Ukur**: *"Selamat pagi, Raka. Mulai minggu ini, Teluk Lestari masuk uji coba Penangkapan Ikan Terukur. Batas tangkap Zona Terumbu Karang hanya 5 ekor per hari, dan ikan di bawah ukuran minimum wajib dilepas agar sempat bertelur. Jika patuh 5 hari berturut-turut, koperasi bisa mengajukan subsidi BBM resmi untuk perahumu."*
  * **Mbak Sari** mengingatkan biaya hidup & perawatan kapal harian (*Upkeep* Rp15.000/hari saat istirahat malam).
* **Event Pemicu di Laut (*Coral Reef*):**
  * Saat Raka memancing di Terumbu Karang, pancingan ke-2 atau ke-3 **dijamin memunculkan ikan *juvenile*** (misal: *Kakap Merah 23 cm*, di bawah batas legal 30 cm) dan nanti muncul **1x pilihan buang bungkus bekal**.
* **Titik Cabang 1 (Sore Hari saat Kembali ke Dermaga — Kemunculan Antagonis):**
  * Jika Raka pulang membawa ikan legal: **Juragan Darma** mencegat di ujung jembatan kayu: *"Raka, Raka... jual ke TPI paling dapat berapa? Sini, aku kasih tahu rahasia. Anak buahku bayar tunai untuk Kakap kecil buat resto bakar-bakar, dan Penyu buat kolektor. Nggak usah pusing ukur-ukuran sentimeter. Kalau butuh modal beli Pro Rod duluan, aku pinjamin Rp50.000 sekarang. Bunga ringan, bayar belakangan."*
  * **Pilihan Pemain:**
    * **[Opsi 1A — Tolak Tegas & Pilih Jalur Jujur]:** *"Terima kasih, Juragan. Ayah saya mewariskan perahu ini untuk mencari berkah, bukan merusak teluk."* (`reputation +10`, `storyFlags += "rejected_darma_day1"`).
    * **[Opsi 1B — Terima Pinjaman Modal]:** *"Saya butuh perahu ini cepat berkembang, Juragan. Saya pinjam Rp50.000, tapi saya tetap jual ikan legal dulu."* (`money +50.000`, `tengkulakDebt +60.000` dengan bunga, `suspicion +10`, `storyFlags += "took_darma_loan"`).
    * **[Opsi 1C — Buka Akses Dermaga Tikus]:** *"Kalau harganya cocok, malam ini saya kirim hasil tangkapan tanpa lewat TPI."* (Membuka **Pasar Gelap Malam / Dermaga Tikus**, `reputation -15`, `suspicion +20`, `storyFlags += "black_market_unlocked"`).

---

#### **HARI 2: "Tekanan Ekonomi & Mata Jaring Rapat"**
* **Tujuan Edukasi:** Memahami perbedaan alat tangkap selektif (**Pro Rod**) vs alat merusak/tidak selektif (**Jaring Pukat Rapat / Cantrang Mini**), serta dilema sampah laut.
* **Skenario Pagi (Dialog di Dermaga):**
  * Mbak Sari mengumumkan: *"Gelombang agak tinggi hari ini! Stok Kembung di TPI menipis, harga Kakap Merah naik +20% khusus yang berukuran legal ($\ge 30\text{ cm}$)."*
  * **Jika `took_darma_loan` atau `black_market_unlocked`:** Juragan Darma mengirim pesan via anak buahnya—menawarkan **"Jaring Mata Rapat"** gratis pinjam pakai sehari: *"Sekali tebar, ember penuh! Nggak perlu buang tenaga narik pancing satu-satu."* (Secara mekanik: menaikkan hasil tangkap cepat tapi **70% ikan yang didapat berukuran *undersized*** dan **mengurangi populasi karang $-3$ per pemakaian**).
  * **Jika `rejected_darma_day1`:** Pak Sabar memuji Raka dan memberi **1x Umpan Udang/Premium Bait gratis**, sambil bercerita: *"Semalam aku melihat kapal tanpa lampu masuk ke dekat Terumbu Karang. Pagi ini banyak botol plastik dan serpihan karang patah mengapung di sana."*
* **Skenario Tengah Laut (*Coral Reef*):**
  * Di area Terumbu Karang, pemain melihat **3–4 sampah plastik mengapung** (objek 3D yang bisa dipungut) dan tanda **karang patah**.
  * **Kapal Patroli PSDKP** (Inspektur Larasati) mulai melintas secara berkala di kejauhan (dengan radius deteksi radar).
* **Titik Cabang 2 (Aksi Pemain di Laut):**
  * **Cabang 2A (Bersih Laut & Patuh):** Raka memungut sampah yang hanyut dan membuangnya ke *Dock Trash Bin* saat pulang, serta melepas ikan kecil. -> Sore hari Inspektur Larasati mencatat laporan ekologis positif (`reputation +15`, `ecoHealth` terjaga, dialog khusus dengan Pak Sabar).
  * **Cabang 2B (Pakai Jaring Rapat / Buang Sampah / Tangkap Berlebih):** Jika Raka memakai Jaring Mata Rapat di luar jangkauan radar PSDKP, ia bisa lolos dari denda langsung dan menjual hasilnya ke Dermaga Tikus untuk meraup uang cepat—**tetapi** `ecoHealth` turun drastis dan Pak Sabar mulai curiga (*"Kenapa perahumu bau lumpur karang, Raka?"*). Jika tertangkap radar PSDKP: kena denda berat sesuai **UU No. 45/2009 Pasal 85** + Poin Pelanggaran!

---

### BABAK 2: KONFLIK BERKEMBANG — KRISIS KARANG & SATWA DILINDUNGI (Hari 3–5)

#### **HARI 3: "Tangisan di Terumbu Karang" (Insiden Penyu Sisik & Saksi Mata)**
* **Tujuan Edukasi:** Perlindungan satwa dilindungi (**Penyu Sisik** — *Eretmochelys imbricata*) dan ancaman nyata **Pukat Harimau / Bom Ikan**.
* **Skenario Pagi:**
  * Terumbu Karang dalam kondisi kritis bila kemarin terjadi penangkapan berlebih. **Inspektur Larasati** mengumpulkan warga: *"Kami menerima laporan penggunaan bahan peledak ikan dan jaring pukat ilegal di sekitar Teluk Timur. Jika ekosistem karang turun di bawah 40%, KKP terpaksa menutup zona Terumbu Karang untuk pemulihan total (*Moratorium*), artinya tidak ada yang boleh melaut di sini!"*
* **Event Wajib di Laut (*Coral Reef*):**
  * Saat Raka memancing atau menjelajah di perahu 3D, terdengar **suara dentuman rendah di kejauhan** (efek *camera shake* ringan + partikel air menyembur di horizon 3D!). Sebuah kapal motor tanpa identitas (kaki tangan Juragan Darma) baru saja menebar pukat/bom dan kabur meninggalkan **seekor Penyu Sisik 3D yang tersangkut tali/jaring** + ikan-ikan kecil mengambang.
  * Minigame/Interaksi khusus: Tali pancing Raka menyangkut **Penyu Sisik (Dilindungi)** yang masih hidup namun lemah.
* **Titik Cabang 3 (Dilema Moral Besar):**
  * **[Opsi 3A — Selamatkan & Lepas Penyu + Foto/Laporkan Kapal Ilegal ke Radio PSDKP]:**
    * Raka melepaskan Penyu Sisik kembali ke laut (`reputation +20`, `ecoHealth +5`, `storyFlags += "saved_hawkbill_turtle"`), dan mengirim koordinat kapal pelaku ke Inspektur Larasati.
    * *Konsekuensi:* Raka kehilangan 1 peluang tangkapan berharga (Energi terpakai tanpa uang), dan **Juragan Darma murka** karena anak buahnya hampir tertangkap! Mulai Hari 4, Darma akan memblokir pinjaman lunak atau menagih utang lebih keras.
  * **[Opsi 3B — Lepas Penyu, Tapi Diamkan Pelaku (Ambil Aman / Uang Tutup Mulut)]:**
    * Raka menyelamatkan Penyu, tetapi saat radio kapal Darma menghubungi (*"Jangan ikut campur urusan orang besar, ini Rp25.000 buat tutup mulutmu."*), Raka memilih diam.
    * *Konsekuensi:* Dapat uang instan Rp25.000 (`money +25.000`, `reputation -10`, `suspicion +15`, `storyFlags += "took_hush_money"`).
  * **[Opsi 3C — Bawa Penyu Diam-Diam ke Dermaga Tikus (Pelanggaran Berat)]:**
    * Jika `black_market_unlocked` atau nekat: Raka menyembunyikan Penyu di palka untuk dijual ke kolektor gelap Juragan Darma seharga **Rp65.000**!
    * *Konsekuensi:* Jika melewati radar PSDKP atau diperiksa di TPI, langsung disita, denda **Rp15.000**, +2 Poin Pelanggaran (berisiko penutupan map!). Jika berhasil menyelundupkan ke kapal penadah malam hari: `money +65.000`, `suspicion +35`, `reputation -30`, `storyFlags += "smuggled_turtle"`. Pak Sabar menatap Raka dengan kecewa saat tahu karang makin sepi.

---

#### **HARI 4: "Musim Paceklik & Kenaikan Harga BBM"** *(Titik Balik Tengah / Midpoint Crisis)*
* **Tujuan Edukasi:** Realitas ekonomi nelayan kecil (biaya operasional naik, cuaca buruk) dan peran solusi kebijakan **Subsidi BBM Tepat Sasaran** vs **Jerat Tengkulak**.
* **Skenario Pagi:**
  * Krisis melanda desa! **Mbak Sari** menempel pengumuman darurat di Fuel Station: *"Pasokan solar terlambat karena cuaca buruk! Harga BBM hari ini naik dari Rp1.000 menjadi **Rp1.500/unit**, dan cuaca berangin membuat energi terkuras lebih cepat atau ikan lebih agresif!"*
  * **Percabangan Kondisi Finansial & Reputasi:**
    * **Jalur Kepatuhan (`reputation >= 45` dan `violationPoints == 0`):** Inspektur Larasati menemui Raka membawa **Kartu Nelayan Patuh (Subsidi Sementara)**: *"Karena catatanmu bersih, Raka, kamu berhak membeli BBM dengan harga subsidi **-30% (Rp700/unit dari harga normal Rp1.000)** di hari biasa / diskon 30% dari harga krisis, dan Koperasi siap membiayai potongan harga untuk upgrade **Efficient Engine** agar kamu bisa menjangkau Laut Lepas!"* (`storyFlags += "got_fuel_subsidy"`).
    * **Jalur Berutang / Reputasi Rendah (`tengkulakDebt > 0` atau `reputation < 25`):** Juragan Darma menagih utang di pagi hari! *"Utangmu sudah berbunga jadi Rp80.000, Raka! Kalau mau lunas tanpa bayar tunai, besok saat mesinmu kuat ke Laut Lepas, bawakan aku **2 ekor Tuna tanpa lapor kuota PIT** atau **sirip Hiu Martil**. Menolak? Kapal ayahmu aku sita!"* (`storyFlags += "darma_ultimatum"`).
* **Gameplay Hari 4:**
  * Fokus pemain adalah menabung/mengumpulkan dana untuk membeli **Efficient Engine** (membuka **Open Sea / Laut Lepas**) dan **Large Cooler** sambil bertahan dari harga BBM/cuaca berangin.
  * Di TPI, Pak Sabar mengajak Raka menandatangani petisi **"Zona Pemulihan Karang & Koperasi Ikan Segar"**. Jika Raka ikut menandatangani dan menyumbang Rp10.000 kas koperasi (opsional), populasi Terumbu Karang mendapat bonus pemulihan $+2$ per hari.

---

#### **HARI 5: "Membelah Laut Lepas & Dilema Hiu Martil"**
* **Tujuan Edukasi:** Zonasi Penangkapan (**Jalur II/III Laut Lepas** sesuai Permen KP 18/2021), target ekspor **Tuna Sirip Kuning** berkualitas legal ($\ge 50\text{ cm}$), dan bahaya perburuan **Hiu Martil** (*CITES Appendix II*).
* **Skenario Pagi:**
  * Jika Raka sudah memiliki *Efficient Engine* (atau jika belum, Koperasi meminjamkan *booster* mesin sementara khusus misi Hari 5 jika `reputation >= 50` agar cerita tidak macet!): **Open Sea (*Laut Lepas*)** terbuka!
  * **Mbak Sari & Inspektur Larasati:** *"Eksportir resmi datang mencari **Tuna Sirip Kuning** ukuran dewasa ($\ge 50\text{ cm}$) dengan bonus **Ekolabel +25% (Rp47.500/ekor dari Rp38.000)** asalkan memiliki dokumen legal! Ingat, batas lestari Laut Lepas hanya **3 ekor per hari** karena ikan besar lambat berkembang biak."*
* **Skenario di Laut Lepas (*Open Sea*):**
  * Ombak 3D lebih besar, warna air biru tua pekat.
  * Tarikan ikan terasa jauh lebih cepat dan liar.
  * **Momen Kunci:** Raka mengait **Hiu Martil (75–95 cm, CITES Appendix II / Dilarang Ekspor)**! Di layar sortir 3D, Hiu Martil tampak megah namun pemanfaatannya dibatasi ketat oleh hukum.
  * **Titik Cabang 5 (Panggilan Radio dari Juragan Darma vs Inspektur Larasati):**
    * Radio berbunyi dua arah:
      * *Juragan Darma:* *"Aku pantau dari jauh, itu Hiu Martil kan?! Jangan dilepas! Siripnya di pasar gelap Rp90.000 tunai, cukup buat lunasin semua masalahmu! Kapal patroli lagi ke arah selatan, aman!"*
      * *Pak Sabar (di frekuensi koperasi):* *"Raka, hiu itu penjaga keseimbangan rantai makanan laut lepas. Kalau pemangsa puncak habis, ikan kecil dan terumbu karang ikut hancur. Jangan jual harga dirimu!"*
    * **Pilihan Pemain:**
      * **[Opsi 5A — Lepas Hiu Martil & Fokus Tangkap Tuna Legal]:** Hiu dilepas dengan animasi 3D kembali ke laut (`reputation +25`, `ecoHealth +8`, `storyFlags += "released_hammerhead"`).
      * **[Opsi 5B — Simpan Hiu Martil untuk Pasar Gelap]:** Risiko ekstrim! Kapal Patroli PSDKP tiba-tiba muncul di radar bergerak mendekat (`suspicion +40`, `reputation -35`, `storyFlags += "kept_hammerhead"`). Pemain harus menyelinap menghindari sorotan radar patroli saat kembali, atau tertangkap di tempat!

---

### BABAK 3: KLIMAKS — MALAM BADAI & OPERASI PENGAMANAN LAUT (Hari 6)

Hari ke-6 adalah puncak konflik di mana **semua pilihan dari Hari 1–5 bertemu**. Cerita bercabang menjadi **dua skenario klimaks utama** (dengan variasi sub-cabang) berdasarkan rekam jejak Raka:

#### **JALUR KLIMAKS A: "Operasi Benteng Teluk" *(Jika `reputation >= 40` dan tidak menjadi antek pasar gelap)***
* **Situasi Pagi:** Langit mendung gelap (pencahayaan 3D berubah dramatis menuju senja/badai). Inspektur Larasati mendapat intel bahwa **Juragan Darma** memobilisasi 2 kapal pukat harimau & pengebom ikan untuk menyapu bersih **Terumbu Karang** malam ini sebelum aturan Ekolabel disahkan besok!
* **Misi Klimaks (Interaktif di Laut 3D):**
  1. Pak Sabar dan Raka diminta membantu PSDKP: **Raka harus melaut untuk mengantar pelampung penanda batas konservasi / memungut sisa jaring hantu**, sekaligus menjadi umpan/pengamat saat kapal patroli PSDKP menutup jalur keluar teluk.
  2. Di tengah misi, **Juragan Darma menghubungi lewat radio** menawarkan suap terakhir: *"Raka! Matikan lampumu dan pindah ke utara, biarkan kapalku masuk karang 2 jam saja. Aku hapus semua utangmu dan kasih Rp100.000!"*
  3. **Keputusan Klimaks:**
    * **[Tolak Suap & Nyalakan Suar Sinyal PSDKP]:** Kapal Patroli PSDKP mengepung kapal pukat tanpa identitas (`Trawler_Pukat`) milik Juragan Darma! Terjadi konfrontasi dramatis di radio; Darma ditangkap atas pelanggaran **Pasal 85 UU No. 45/2009** (alat tangkap merusak), **Pasal 84** (bahan peledak), & penadahan satwa dilindungi. (`storyFlags += "darma_arrested"`).
     * **[Terima Suap di Menit Akhir (Pengkhianatan)]:** Raka membiarkan kapal pukat masuk. Karang hancur parah (`ecoHealth -35%`), Pak Sabar terluka hatinya, dan PSDKP curiga berat (`suspicion = 90%`).

#### **JALUR KLIMAKS B: "Terpojok di Bawah Sorot Radar" *(Jika Raka terlibat utang berat / `suspicion >= 50%` / sering pakai Pasar Gelap)***
* **Situasi Pagi:** Inspektur Larasati mendatangi dermaga dengan surat perintah pemeriksaan khusus. Ia tahu ada aliran ikan ilegal dan Hiu/Penyu dari teluk ini! Sementara itu, Juragan Darma menekan Raka: *"Pindahkan muatan ilegal terakhirku dari Laut Lepas malam ini sebelum PSDKP menggerebek gudangku. Jika kamu tertangkap, aku tidak kenal kamu!"*
* **Misi Klimaks (Ketegangan Tinggi di Laut):**
  * Di Laut, kabut tebal dan lampu sorot biru-merah Kapal Patroli PSDKP menyapu permukaan air (efek *vignette* ketegangan).
  * Raka dihadapkan pada **Keputusan Penebusan Terakhir (*Last Chance Redemption*)**:
    * **[Opsi B1 — *Whistleblower* (Serahkan Muatan & Bukti Transaksi ke Inspektur Larasati)]:** Raka berlayar langsung mendekati Kapal Patroli PSDKP, menyerahkan buku catatan utang/transaksi ilegal Juragan Darma dan melepas/menyerahkan barang bukti. Raka tetap mendapat sanksi administrasi/denda ringan atau kerja sosial membersihkan laut, tetapi **bebas dari pidana berat & menyelamatkan teluk** (`storyFlags += "whistleblower_redemption"`).
    * **[Opsi B2 — Nekat Kabur Menerobos Blokade Patroli]:** Jika tertangkap di radius radar $\rightarrow$ Kapal disita, izin dicabut (langsung memicu **Ending D** di Hari 7). Jika berhasil lolos $\rightarrow$ Darma membayar Raka, tetapi esok paginya ekosistem teluk kolaps total (**Ending C**).

---

### BABAK 4: RESOLUSI — HARI PENENTUAN (Hari 7)

Hari ke-7 adalah hari **Audit Ekologi & Pengesahan Koperasi Teluk Lestari**. Tidak ada misi memancing berat (atau tersedia *Final Harvest / Victory Lap* singkat di pagi hari sebelum Upacara Penilaian di Dermaga). Semua NPC berkumpul di Dermaga 3D, dan dunia visual 3D (warna karang, kejernihan air, jumlah ikan berenang, kehadiran lumba-lumba atau sampah) menjadi **bukti visual langsung** dari resolusi cerita.

---

## 5. 4 Ending Utama (Resolusi Berbasis Aksi Pemain)

Sistem mengevaluasi kondisi akhir pada akhir Hari ke-7 berdasarkan kombinasi: `ecoHealth`, `reputation`, `tengkulakDebt`, `violationPoints`, dan `storyFlags`:

| Kode Ending | Judul Ending | Syarat Pemicu | Adegan & Nasib Dunia 3D | Pesan SDG 14 yang Tersampaikan |
| :--- | :--- | :--- | :--- | :--- |
| **ENDING A** *(Golden Ending)* | **"Nakhoda Teluk Lestari"** | `ecoHealth >= 70%`, `reputation >= 70` *(Ekolabel)*, `tengkulakDebt == 0`, `darma_arrested` / bersih dari pasar gelap. | **Matahari cerah keemasan.** Terumbu karang 3D berwarna cerah penuh ikan dan **lumba-lumba melintas**. Inspektur Larasati menyerahkan **Sertifikat Ekolabel & Izin PIT Resmi** ke Koperasi Teluk Lestari. Harga ikan ekspor naik permanen, Pak Sabar tersenyum bangga, dan utang keluarga Raka lunas dengan terhormat. *(Buka Mode Endless: Eksplorasi & Fishdex).* | **SDG 14.4 & 14.b:** Kepatuhan terhadap ukuran layak tangkap, kuota PIT, alat ramah lingkungan, dan bebas sampah bukan penghambat ekonomi—justru membuka pasar bernilai tinggi dan menjaga warisan generasi mendatang. |
| **ENDING B** *(Redemption / Realistic)* | **"Bangkit dari Garis Batas"** | `ecoHealth >= 45%`, pernah berutang / melanggar ringan atau memilih `whistleblower_redemption`, tetapi melunasi utang & bertobat sebelum Hari 7 berakhir. | **Langit pagi tenang.** Raka sempat jatuh dalam tekanan ekonomi dan nyaris terjerat tengkulak, namun memilih jalan benar sebelum terlambat. Ia membayar denda/kerja sosial membersihkan sampah teluk bersama Pak Sabar. Teluk mulai pulih perlahan, memberi harapan baru bagi nelayan kecil. | **Empati Sosial & Solusi Nyata:** Nelayan melanggar sering kali karena tekanan hidup (*survival*). Dengan dukungan koperasi, subsidi tepat sasaran, dan keberanian berhenti merusak, pemulihan laut selalu mungkin dilakukan. |
| **ENDING C** *(Eco-Collapse Ending)* | **"Laut yang Bisu"** | `ecoHealth < 40%` (atau kedua zona kolaps/sering *overfishing* + buang sampah), meskipun Raka memiliki uang banyak dan lolos dari penangkapan PSDKP. | **Langit kelabu berkabut.** Palka uang Raka penuh, tetapi saat kamera menyorot Terumbu Karang dan Laut Lepas, **seluruh karang memutih mati (*coral bleaching*), air keruh, sampah mengapung, dan 0 ikan berenang**. Mbak Sari menutup TPI karena tak ada lagi ikan datang; Pak Sabar berkemas meninggalkan desa. Raka berdiri sendirian di dermaga yang sunyi. | **Tragedy of the Commons (SDG 14.1 & 14.4):** Uang dari penangkapan ilegal dan serakah tidak bisa membeli kembali ekosistem yang sudah hancur. Saat laut mati, seluruh rantai ekonomi pesisir ikut runtuh. |
| **ENDING D** *(Bad / Law Ending)* | **"Besi Berkarat di Dermaga"** | Tertangkap PSDKP dalam operasi Hari 6 dengan pelanggaran berat (*smuggled_turtle* / *kept_hammerhead* / alat peledak-pukat) atau total poin pelanggaran/penutupan berulang. | **Sirene patroli & rantai jangkar.** Sesuai **UU No. 45 Tahun 2009**, kapal *KM Harapan II* disita sebagai barang bukti, izin tangkap dicabut, dan Raka harus menanggung proses hukum sementara Juragan Darma bersembunyi dan memutus hubungan. | **Penegakan Hukum IUU Fishing:** Hukum perikanan nyata memiliki sanksi tegas (penyitaan kapal, denda berat, pencabutan izin) terhadap perusakan ekosistem dan perdagangan satwa laut dilindungi. |

---

## 6. Skenario Sampingan (*Dynamic Sea & Dock Events*) untuk *Replayability*

Untuk memperkaya gameplay dari Hari 2 hingga Hari 6 agar setiap percobaan terasa hidup dan tidak repetitif, hadirkan **8 Kejadian Acak (*Random Events*)** yang muncul maksimal 1 per hari:

1. **"Jaring Hantu (*Ghost Net*) di Karang" (Laut):** Ditemukan gulungan jaring bekas yang menjerat ikan kecil dan merusak karang. Pemain bisa menghabiskan **1 Energi** untuk memotong & membawanya ke *Dock Trash Bin* (+Rp10.000 insentif kebersihan Koperasi, `ecoHealth +4`).
2. **"Gelombang Sampah Kiriman" (Laut):** Arus membawa 4 sampah plastik ke zona tangkap. Jika dibersihkan semuanya sebelum pulang, Mbak Sari memberi **1x Meal Pack gratis**.
3. **"Sinyal SOS Perahu Pak Sabar" (Laut):** Mesin perahu Pak Sabar mati di perairan dangkal. Pemain bisa memilih menghabiskan **2 Fuel** untuk menariknya pulang (+20 Reputasi, +1 Premium Bait spesial, dan cerita masa lalu ayah Raka) atau mengabaikannya (-15 Reputasi).
4. **"Permintaan Khusus Restoran Berkelanjutan" (Dermaga/TPI):** Koki restoran kota memesan **2 ekor Kerapu Macan $\ge 32\text{ cm}$** atau **1 Tuna $\ge 55\text{ cm}$** dalam 1 hari dengan bonus bayaran **+50%**.
5. **"Inspeksi Mendadak TPI" (Dermaga):** Inspektur Larasati memeriksa palka lebih ketat—jika pemain menyimpan 1 saja ikan *undersized* di palka saat pulang, denda menjadi $2\times$ lipat! (Mendorong kehati-hatian sebelum bersandar).
6. **"Kawanan Lumba-Lumba Pemandu" (Hanya jika `ecoHealth >= 70%`):** Sekawanan lumba-lumba 3D berenang di samping kapal Raka dan menunjukkan titik riak air dengan peluang ikan ukuran dewasa/besar $+40\%$!
7. **"Tawaran Ilegal Kolektor Sirip" (Malam Hari jika `suspicion >= 25%`):** Anak buah Darma mengetuk pintu penginapan menawarkan uang muka untuk tangkapan ilegal esok hari.
8. **"Pelatihan Perbaikan Jaring Selektif" (Dermaga):** Pak Sabar mengajari cara memperbaiki mata jaring/kail—memberi buff sementara *"Mata Kail Lingkar"* (mengurangi kemungkinan mengait penyu/hiu secara tidak sengaja sebesar 50% selama 1 hari).

---

## 7. Integrasi Langsung ke Dunia 3D (Blender & Unity)

Agar poin **Complexity & Quality of 3D (30%)** dan **Story–Gameplay Integration (20%)** maksimal di mata dosen, cerita di atas wajib terhubung langsung dengan **aset 3D buatan Blender** dan **umpan balik visual di Unity**:

1. **Aset 3D Wajib dari Blender (`Blender` $\rightarrow$ `Assets/Models/*.fbx`):**
   * **Kapal Nelayan (*KM Harapan II*):** Lambung kayu berlapis cat, kabin kemudi, kotak pendingin (*Cooler*), tiang lampu malam, dan joran pancing yang bisa berganti tampilan (*Basic Rod* vs *Pro Rod*).
   * **Dermaga & 4 Bangunan Interaktif:** Dermaga kayu bersekat papan, **TPI** (atap hijau + timbangan/peti ikan), **Equipment & Bait Shop** (atap biru + rak alat), **Fuel Station** (tangki/dispenser solar), **Inn / Penginapan** (atap kayu hangat), **Kapal Penadah Gelap** (sandar di ujung dermaga saat malam/cabang ilegal), dan **Dock Trash Bin** (tempat sampah pilah).
   * **Kapal Patroli PSDKP 3D:** Kapal putih-oranye dengan lampu suar biru-merah di atap yang benar-benar berpatroli mengitari zona laut (radius deteksi terlihat di air atau minimap/radar!).
   * **Karakter NPC Low-Poly Stylized (4 karakter statis/idle animasi):** Raka (di kapal), Pak Haji Sabar, Inspektur Larasati, Juragan Darma, Mbak Sari.
   * **7 Model Spesies Ikan & Satwa 3D + Meja Sortir 3D:** Kembung, Kakap Merah, Kerapu Macan, Penyu Sisik, Cumi-cumi, Tenggiri, Tuna Sirip Kuning, Hiu Martil—semuanya diskalakan secara dinamis (`transform.localScale`) berdasarkan `sizeCm` saat berada di **Meja Sortir 3D** di samping penggaris kayu 3D!
   * **Terumbu Karang Bercabang (3–4 varian) & Sampah Plastik 3D:** Karang berubah material/shader dari warna cerah (*coral vibrant*) ke putih kusam (*coral bleaching*) secara *real-time* saat `ecoHealth` turun di bawah 40%.
2. **Audio & *Game Feel* (*Player Interaction & Feedback*):**
   * **Suara Lingkungan & Aksi:** Deburan ombak, percikan air saat ikan melompat 3D, bunyi *reel* pancing menegang, gemerincing koin TPI, sirene pelan PSDKP saat mendekat, dan dentuman jauh saat insiden bom ikan di Hari 3.
   * **Visual Feedback:** *Camera shake* halus saat ikan besar/badai, *vignette* biru-merah saat radar patroli mendekat, dan animasi ikan melompat dari laut ke perahu saat minigame berhasil.

---

## 8. Struktur Data Dialog C# / JSON (Siap Pakai untuk Unity)

Format berikut dapat langsung diubah oleh **Antigravity / Claude Code** menjadi `ScriptableObject` atau file `StoryData.json` di Unity (`Assets/Resources/Story/`):

```json
{
  "storyNodes": [
    {
      "nodeId": "DAY1_EVENING_DARMA_OFFER",
      "day": 1,
      "trigger": "OnReturnToDock",
      "speaker": "Juragan Darma",
      "portraitId": "npc_darma",
      "dialogue": "Raka, jual ke TPI paling dapat berapa? Sini, anak buahku beli ikan kecil tanpa ukur sentimeter. Kalau butuh modal beli Pro Rod sekarang, aku pinjamin Rp50.000. Bayar belakangan!",
      "choices": [
        {
          "text": "Tolak Tegas: 'Saya pilih jual legal lewat TPI.'",
          "effects": { "reputation": 10, "money": 0, "debt": 0, "suspicion": 0 },
          "setFlag": "rejected_darma_day1",
          "nextNodeId": "DAY1_END_HONEST"
        },
        {
          "text": "Pinjam Modal Rp50.000: 'Saya butuh modal cepat, tapi tetap ikut aturan.'",
          "effects": { "reputation": -5, "money": 50000, "debt": 60000, "suspicion": 10 },
          "setFlag": "took_darma_loan",
          "nextNodeId": "DAY1_END_DEBT"
        },
        {
          "text": "Buka Pasar Gelap: 'Malam ini saya kirim ke Dermaga Tikus.'",
          "effects": { "reputation": -15, "money": 0, "debt": 0, "suspicion": 20 },
          "setFlag": "black_market_unlocked",
          "nextNodeId": "DAY1_END_BLACKMARKET"
        }
      ]
    },
    {
      "nodeId": "DAY3_CORAL_TURTLE_INCIDENT",
      "day": 3,
      "trigger": "OnThirdCastCoralReef",
      "speaker": "Radio & Pemandangan Laut",
      "portraitId": "npc_larasati",
      "dialogue": "BOOM! Suara ledakan terdengar dari karang timur! Seekor Penyu Sisik yang terluka tersangkut di kailmu, sementara kapal pukat tanpa lampu melesat kabur.",
      "choices": [
        {
          "text": "Lepaskan Penyu & Laporkan Koordinat ke PSDKP (+Reputasi, Tanpa Uang)",
          "effects": { "reputation": 20, "ecoHealth": 5, "suspicion": -10 },
          "setFlag": "saved_hawkbill_turtle",
          "nextNodeId": "DAY3_LARASATI_THANKS"
        },
        {
          "text": "Lepaskan Penyu, Tapi Terima Rp25.000 Uang Tutup Mulut dari Darma",
          "effects": { "reputation": -10, "money": 25000, "suspicion": 15 },
          "setFlag": "took_hush_money",
          "nextNodeId": "DAY3_SILENT_RETURN"
        },
        {
          "text": "Simpan Penyu di Palka untuk Dijual ke Pasar Gelap (Rp65.000, Risiko Sita!)",
          "conditionFlag": "black_market_unlocked_or_debt",
          "effects": { "reputation": -30, "suspicion": 35, "violationPoints": 2 },
          "setFlag": "smuggled_turtle",
          "nextNodeId": "DAY3_SMUGGLE_RISK"
        }
      ]
    }
  ]
}
```

---

## 9. Naskah Demo Presentasi (Target 10% Nilai Presentasi Sempurna)

Saat demo di depan dosen (durasi ideal **4–5 menit**), ikuti urutan ini agar seluruh aspek rubrik terlihat mulus:

1. **Menit 0:00 – 0:45 | Bukti Proses 3D (30% Pemahaman Proses):**
   * Tunjukkan sekilas file `.blend` asli di folder `Blender/` (Kapal, Dermaga, Ikan, Karang) untuk membuktikan pemodelan terencana, lalu masuk ke Unity Play Mode.
2. **Menit 0:45 – 1:45 | Awal Cerita & Interaksi Dermaga 3D:**
   * Tunjukkan adegan pembuka Hari 1: Dialog Pak Sabar & Inspektur Larasati mengenai **Kuota PIT & Ukuran Legal**, perlihatkan papan harga TPI, dan tunjukkan *Fuel/Equipment Shop*.
3. **Menit 1:45 – 3:00 | Gameplay Inti, Meja Sortir 3D & Konservasi:**
   * Berlayar ke *Coral Reef* 3D $\rightarrow$ memancing dengan minigame tarik-ulur $\rightarrow$ tunjukkan **Meja Sortir 3D** dengan penggaris nyata:
     * *Contoh 1:* Ikan di bawah batas minimum (*Too Small*) $\rightarrow$ pilih **Release** (edukasi reproduksi ikan).
     * *Contoh 2:* Satwa dilindungi (**Penyu Sisik**) atau **Sampah Bungkus Bekal** $\rightarrow$ tunjukkan efek pembuangan sampah ke laut vs dibawa ke *Dock Trash Bin*.
4. **Menit 3:00 – 4:00 | Konflik Bercabang & Visualisasi Ekosistem 3D:**
   * Tunjukkan (melalui save state / debug chapter skip untuk demo) perbedaan **Terumbu Karang Cerah + Lumba-lumba (`eco > 75%`)** vs **Terumbu Karang Memutih (`eco < 40%`)**, serta kemunculan **Kapal Patroli PSDKP** dan dilema tawaran **Juragan Darma**.
5. **Menit 4:00 – 4:30 | Resolusi & Pesan SDG 14:**
   * Tutup dengan layar **Daily Report** dan cuplikan **Ending A (*Nakhoda Teluk Lestari*) vs Ending C (*Laut yang Bisu*)**, menegaskan bagaimana setiap keputusan ekonomi pemain menentukan nasib ekosistem laut.
