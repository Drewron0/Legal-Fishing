# Konsep Desain: Insentif Ilegal, Tekanan Survive, dan Jalur Legal Berbasis Skill

Dokumen ini merangkum konsep perbaikan keseimbangan gameplay *Dermaga Lestari 3D* agar pemain memiliki alasan kuat untuk tergoda jalur ilegal, merasakan tekanan waktu untuk bertahan hidup, namun jalur legal tetap dapat dimenangkan (*possible*) lewat permainan optimal (*high skill*).

Referensi sistem saat ini:
- Konstanta ekonomi dan batas ending: `Legal Fishing/Assets/Scripts/Core/GameConfig.cs`
- Pasar TPI, Dermaga Tikus, utang, dan pergantian hari: `Legal Fishing/Assets/Scripts/LawAndEco/EconomyManager.cs`
- Validasi hukum dan inspeksi dermaga: `Legal Fishing/Assets/Scripts/LawAndEco/FishingLawValidator.cs`
- Minigame memancing dan hasil *Perfect*: `Legal Fishing/Assets/Scripts/Fishing/FishingMinigameLogic.cs`
- Percabangan klimaks Hari 6-7: `Legal Fishing/Assets/Resources/Story/StoryData.json` dan `Legal Fishing/Assets/Scripts/Narrative/EndingEvaluator.cs`

---

## 1. Masalah yang Diselesaikan

Pada kondisi saat ini, jalur legal terlalu nyaman dan jalur ilegal justru merugikan sejak hari pertama:
1. **Tidak ada tekanan bertahan hidup:** Modal awal Rp50.000, upkeep harian Rp15.000-Rp20.000, serta `EmergencyRestEnergy = 5` dan `HarborHelperReward = 12000` membuat pemain nyaris tidak mungkin kepepet.
2. **Ilegal tidak menguntungkan:** Harga Dermaga Tikus hanya `0.55x` TPI (`BlackMarketFishRate = 0.55f`), `EvaluateDockInspection` menyita 100% tangkapan terlarang setiap kali sandar, dan bom berisiko langsung memicu `ENDING_D`.
3. **Skala uang terlalu kecil:** Utang Darma Rp80.000 (`DarmaLoanEscalatedDay4`) dan suap Hari 6 Rp100.000 terasa kecil karena 1 trip ikan legal di Laut Lepas sudah bisa menyamai angka tersebut.
4. **Main optimal (*Perfect*) kurang berdampak:** `FishingMinigameLogic.Complete` hanya memberi `isGradeA = true` (`+15%` harga TPI), yang bahkan tertimpa jika pemain sudah memakai Es Balok (`cons_ice_block`).

---

## 2. Pilar Desain Utama

Desain dibagi menjadi empat pilar yang saling mengunci:

| Jalur Bermain | Hari 1-5 | Hari 6-7 | Akhir yang Dicapai |
|---|---|---|---|
| **Legal Optimal (*High Skill*)** | Berat, mepet waktu, wajib sering *Perfect* + manajemen bubu/umpan | Panen Ekolabel (`+25%`), subsidi BBM (`-30%`), laut sehat | **`ENDING_A`** (Ekolabel Emas) |
| **Ilegal Terkendali (Kepepet)** | Kaya cepat, hemat waktu & energi, lolos inspeksi | Kena audit PSDKP, denda berat, tobat / *whistleblower*, gagal Ekolabel | **`ENDING_B`** (Aman bersyarat) |
| **Ilegal Serakah (Terus-terusan)** | Uang ratusan ribu melimpah | Karang rusak parah, stok habis, disegel / ditangkap PSDKP | **`ENDING_C`** / **`ENDING_D`** |

---

## 3. Pilar 1: Tekanan Waktu & Target Survive Harian

Pemain tidak melaut secara santai tanpa risiko, melainkan harus memenuhi **Target Bertahan Hidup Harian** yang tampil jelas di HUD.

### 3.1 Mekanik Target Harian
Setiap hari memiliki batas minimal agar keluarga dan operasional kapal tetap berjalan:
- **Hari 1-2 (Adaptasi):** Minimal **4 ekor ikan terjual** atau setoran hidup & cicilan **Rp50.000/hari**.
- **Hari 3-5 (Krisis & Cicilan Naik):** Minimal **6-7 ekor ikan terjual** atau setoran **Rp90.000-Rp120.000/hari** (biaya makan, obat/keluarga, cicilan kapal, dan kenaikan BBM krisis).
- **Batasan Waktu (`ClockHour`):**
  - Pancing legal memakan energi dan jam (`~1,1-1,5 jam` per lempar ditambah durasi pertarungan ikan).
  - Ikan di bawah ukuran layak tangkap (`TooSmall`) atau satwa dilindungi yang dilepas demi patuh hukum **tetap menghabiskan energi dan waktu, tetapi tidak menambah hitungan target**.
  - Pada Hari 3-5, cuaca/angin sore mempersempit jendela melaut aman sebelum malam (`NightStartHour = 18:00`).

### 3.2 Konsekuensi Jika Gagal Target Harian
- **Gagal ke-1 (Status Krisis):** Tidur darurat (`EmergencyRest`) tidak lagi memberi energi penuh. Besok pemain bangun dengan **energi terpangkas** (misal `4/10` atau `5/10`), dan **tunggakan target hari ini menumpuk ke target besok** (`+Rp30.000-Rp50.000`).
- **Gagal Berturut-turut / Tidak Sanggup Melunasi di Batas Hari:**
  - Pemain dinyatakan **tidak survive / bangkrut** (kapal disita penagih), **kecuali** mengambil dana talangan cepat dari Juragan Darma yang langsung mengikat pemain ke utang besar dan jalur gelap.

---

## 4. Pilar 2: Insentif Jalur Ilegal (Uang Besar & Bebas Tekanan Waktu)

Saat pemain berada di pukul `15:30` dengan energi tipis dan target harian belum terpenuhi, jalur ilegal harus terasa seperti solusi instan yang sangat menguntungkan.

### 4.1 Skala Uang Dinaikkan ke Ratusan Ribu
Angka Rp80.000 diganti dengan skala insentif yang jauh lebih tinggi dibanding penghasilan legal biasa:
- **Order Borongan Malam Juragan Darma:**
  - Membayar tunai untuk ikan yang ditolak TPI (`TooSmall` / tanpa kuitansi) seharga **Rp18.000-Rp25.000/ekor** (bukan `0.55x` dari ikan kecil, melainkan harga borongan tetap yang tinggi).
  - Memisahkan transaksi Dermaga Tikus dari ikan legal agar pemain tetap bisa menjual ikan legal ke TPI dan ikan bermasalah ke Darma, tanpa memotong harga ikan legalnya.
- **Bom Ikan (`gear_bomb_potas_illegal`):**
  - Modal paket bom Rp25.000, **0 energi, 0 jam melaut (`HoursPerEnergy` tidak berjalan), dan tanpa minigame**.
  - Langsung memanen **5-7 ekor** dalam satu klik (termasuk spesies bernilai tinggi). Sekali lempar bisa menghasilkan **Rp180.000-Rp300.000 bersih** dalam hitungan detik.
- **Jaring Mata Rapat (`gear_net_fine_illegal`):**
  - Sekali lempar menghasilkan **3-5 ekor** sekaligus sehingga target ikan harian langsung beres dalam 1-2 lemparan, menghemat separuh hari.
- **Satwa Dilindungi / CITES (Penyu, Hiu Martil, Pari Manta, Napoleon):**
  - Kolektor gelap menaikkan harga dari Rp55.000-Rp90.000 menjadi **Rp150.000-Rp350.000/ekor**. Satu tangkapan langka cukup untuk melunasi utang besar dan membeli upgrade termahal.
- **Kontrak / Suap Besar Darma (Hari 4-6):**
  - Penawaran suap atau kontrak pengamanan jalur gelap bernilai **Rp250.000-Rp500.000 tunai** (diimbangi harga upgrade/cicilan kapal yang juga relevan dengan skala baru).

### 4.2 Fase "Merasa Aman" di Hari 1-5
Agar pemain berani memakai cara ilegal berkali-kali sebelum sadar akibatnya:
- **Inspeksi Dermaga Berbasis Peluang (Tidak 100% Otomatis):**
  - Mengubah `EvaluateDockInspection` dari penyitaan pasti 100% menjadi pemeriksaan berbasis `suspicion` (misal peluang razia dasar `10% + suspicion / 2`).
  - Penjualan lewat **Dermaga Tikus sebelum masuk TPI** melewati pemeriksaan TPI.
- **Akumulasi Tersembunyi:**
  - Selama Hari 1-5, jika tidak tertangkap basah bom tepat di radius radar patroli, pemain merasa **aman, kaya cepat, dan selalu lolos target harian**.
  - Di balik layar, sistem tetap mencatat `suspicion`, `totalViolationPoints`, total keuntungan gelap (`illegalProfit`), dan kerusakan karang (`coralEcoDamage`).

---

## 5. Pilar 3: Jalur Legal Tetap Possible, Namun Susah (Skill Ceiling Tinggi)

Pemain yang menolak jalan ilegal **harus bisa bertahan hidup dan mencapai `ENDING_A`**, tetapi hanya jika bermain sangat optimal dan disiplin.

### 5.1 Imbalan Nyata untuk Tangkapan *Perfect*
Mengubah hadiah *Perfect* di `FishingMinigameLogic` agar bukan sekadar bonus `+15%`:
- **Kualitas Prima / Grade-S (`+50%` sampai `+75%` Harga TPI):**
  - Ditumpuk dengan Es Balok (`+15%`), Ekolabel (`+25%`), dan Permintaan Harian (`bonusDemandMultiplier`), satu ekor ikan dewasa *Perfect* bernilai **~2x harga dasar** sehingga mampu menandingi borongan kasar jalur ilegal.
- **Tarik Kilat (Efisiensi Waktu & Energi):**
  - Tangkapan *Perfect* memotong waktu melaut lebih sedikit (misal `0,5 jam` alih-alih `1,1 jam`), atau setiap **2x *Perfect* berturut-turut mengembalikan +1 Energi**.
  - Pemain terampil mendapat lebih banyak kesempatan lempar dalam 1 hari.
- **Streak Fokus (*Perfect Streak*):**
  - `3x Perfect` berturut-turut meningkatkan peluang munculnya ikan dewasa (`>= Lm`) dan spesies bernilai tinggi pada lemparan berikutnya.

### 5.2 Membuat "Selalu Perfect" Benar-Benar Sulit
- **Zona *Perfect* Sempit:**
  - **Joran (`Tracking`):** Mempertahankan ikan tetap di **zona emas sempit di tengah bar hijau** (sekitar `35%-45%` lebar bar hijau) tanpa keluar sedikit pun setelah detik pertama, terutama saat melawan pola gerak agresif (`Darting` / `ThrashingGiant`).
  - **Pancing Ulur (`Timing`):** 3 kali hentakan tepat di zona hijau sempit dengan kecepatan jarum meningkat per ronde (`+12%`) dan sentakan acak.
  - **Tonda (`Chase`):** Menahan posisi umpan mengikuti arus laut sambil menuntaskan minimal 2x `Sentak` tepat waktu.
- **Gagal *Perfect* Tidak Langsung Zonk:**
  - Jika meleset dari syarat *Perfect*, ikan **tetap tertangkap sebagai Grade biasa** (harga standar, waktu & energi terpotong penuh).
  - Dengan begitu permainan tidak terasa menyebalkan, tetapi margin kesalahan untuk mengejar target harian legal menjadi **sangat sempit**—inilah momen yang memicu godaan untuk memakai jaring atau bom.

### 5.3 Sinergi Strategi Legal
Selain refleks minigame, pemain legal terbantu oleh keputusan taktis:
- **Bubu Lipat (`gear_bubu_fold`):** Dipasang di pasir hulu arus sambil memancing dengan joran/ulur untuk panen pasif Lobster dan Rajungan (`Rp14.000-Rp35.000+`).
- **Umpan + Order Harian TPI:** Membaca spesies permintaan bonus harian (`bonusDemandSpeciesId`) dan memakai umpan favoritnya untuk memaksimalkan nilai tiap energi.
- **Kejar Reputasi >= 70 Lebih Awal:** Melepas ikan kecil dan mengerjakan tugas dermaga untuk membuka subsidi BBM `-30%` dan bonus harga Ekolabel `+25%` sebelum Hari 4-5.

---

## 6. Pilar 4: Konsekuensi Tertunda di Hari 6 dan Hari 7 (Aman Bersyarat)

Konsekuensi pelanggaran Hari 1-5 baru meledak secara penuh di **Hari 6 dan Hari 7**, tetapi tetap membedakan antara pemain yang **khilaf saat kepepet** dan pemain yang **serakah tanpa batas**.

### 6.1 Hari 5-6: Efek Tunda Ekologi & Sidak
1. **Kerusakan Ekologi Tertunda:** Pemakaian bom/jaring di Hari 2-4 menyebabkan karang memutih dan **stok ikan dewasa Terumbu Karang anjlok drastis** di Hari 5-6.
2. **Audit Radar & Gudang (`DAY6_CLIMAX_B_RADAR`):** Tingginya `suspicion` dan selisih catatan TPI memicu pemeriksaan PSDKP serta penutupan sementara akses Dermaga Tikus jika kecurigaan melewati ambang batas (`SuspicionAlertThreshold`).

### 6.2 Hari 7: Dua Hasil Akhir Jalur Ilegal
- **Kondisi 1 — Ilegal Secukupnya Lalu Berhenti / Tobat (Tetap Aman di Hari Akhir):**
  - Pemain hanya sesekali memakai jaring atau menjual tangkapan darurat di Hari 2-4 agar lolos target harian, lalu berhenti di Hari 5, memasang `upg_vms_transponder`, atau memilih **Whistleblower** di Hari 6 (`whistleblower_redemption`).
  - **Konsekuensi Hari 7:** Dikenai **denda audit besar** (misal menyita `50%` dari akumulasi keuntungan gelap atau denda tetap besar) dan **hak Sertifikat Ekolabel dicabut** (terkunci dari `ENDING_A`).
  - **Status Akhir:** Kapal dan izin melaut **tetap aman**; pemain lulus ke **`ENDING_B`** (selamat dengan catatan pelanggaran).
- **Kondisi 2 — Terus Ilegal / Serakah Hingga Akhir:**
  - Jika `totalViolationPoints >= 8`, tertangkap langsung memakai bom oleh patroli (`caughtByPatrolMajor`), nekat menerobos blokade Hari 6 (`ran_blockade_day6`), atau ekosistem kolaps (`ecoPercent < 40%`):
  - **Status Akhir:** Izin dicabut dan kapal disita (**`ENDING_D`**) atau perikanan teluk runtuh (**`ENDING_C`**).

---

## 7. Rencana Titik Ubah Implementasi (Jika Disetujui)

Jika konsep ini akan dimasukkan ke dalam build Unity, bagian kode yang perlu diperbarui adalah:
1. `GameConfig.cs` & `GameDatabase.cs`: skala harga pasar gelap, biaya bom, target harian per hari, dan penyesuaian skala harga upgrade/cicilan.
2. `GameState.cs`: field pelacak target harian (`dailyTargetProgress`, `missedSurvivalDays`, `illegalProfitAccumulated`, `perfectStreak`).
3. `FishingMinigameLogic.cs`: definisi zona *Perfect* (Grade-S) yang lebih ketat serta bonus efisiensi waktu/energi dan *streak*.
4. `EconomyManager.cs`: pemisahan jual TPI vs Dermaga Tikus, pengecekan target survive saat `SleepAndAdvanceDay`, serta penalti tunggakan / kebangkrutan.
5. `FishingLawValidator.cs` & `EndingEvaluator.cs`: inspeksi dermaga berbasis peluang `suspicion`, denda audit Hari 6-7, dan evaluasi jalur aman bersyarat (`ENDING_B`).
6. `GameHUDController.cs` & `DermagaLestariLogicTests.cs`: tampilan target harian di HUD serta pembaruan unit test EditMode agar tetap lulus 100%.

---

## 8. Hasil Implementasi (2026-12-08)

Bagian 1-7 adalah konsep awal. Angka dan aturan yang berlaku di game adalah yang di bawah ini (sumber: `GameConfig.cs`).

### 8.1 Angka akhir

| Hal | Nilai |
|---|---|
| Setoran malam Hari 1-7 | Rp50 rb, 60 rb, 100 rb, 115 rb, 120 rb, 120 rb, 100 rb (mode bebas Rp15 rb) |
| Kurang bayar | sisa uang disita, kekurangan + 20% jadi tunggakan, energi besok 5/10 |
| Dua malam kurang berturut-turut | talangan Darma (sekali; utang 2x kekurangan, minimal Rp150 rb) atau perahu disita. Hari 7 dan mode bebas tidak bisa bangkrut |
| Darma membeli ikan kecil | Rp18 rb / 22 rb / 25 rb per ekor, maksimal 8 ekor per hari; mulai Hari 5 menolak bila Kecurigaan >= 60 |
| Satwa dilindungi | Napoleon Rp150 rb, penyu Rp180 rb, hiu martil Rp250 rb, pari manta Rp350 rb |
| Jaring dan bom | tanpa minigame; jaring 3-5 ekor, bom Rp25 rb untuk 5-7 ekor tanpa energi dan waktu |
| Pinjaman dan suap | pinjam Rp100 rb (utang 130 rb, jadi 200 rb di Hari 4); penyu 180 rb, hiu 250 rb, suap Hari 6 400 rb |
| Perfect (Grade-S) | harga +60%, lempar 0,5 jam, +1 energi tiap 2 Perfect beruntun, 3 beruntun menarik ikan besar |
| Syarat Perfect joran | tidak keluar zona hijau setelah detik pertama, dan >= 40% waktu di tengah emas (45% lebar bar) |
| Razia dermaga | peluang 10% + Kecurigaan/200; denda ikan kecil Rp10 rb, dilindungi Rp75 rb, jaring terpasang Rp50 rb, maksimal 3 poin per razia |
| Alat terlarang tak terlihat | tetap tercatat (jaring 1 poin, bom 2 poin). 8 poin = Ending D |
| Terlihat patroli | jaring denda Rp50 rb, bom Rp250 rb dan Ending D |
| Audit pagi Hari 7 | denda 50% hasil gelap (25% bila whistleblower), minimal Rp75 rb; Ekolabel dicabut, Ending A terkunci |
| Karang | mulai Hari 5 populasi dan ikan dewasa Terumbu Karang turun sesuai kerusakan |
| Angin sore Hari 3-5 | tanpa Lampu Navigasi hanya bisa menebar sampai pukul 15.00 |

### 8.2 Hasil simulasi balance

`SurvivalBalanceTests.cs` memainkan 150 minggu per tipe pemain memakai kode game asli. Angka kemampuan (menang minigame, Perfect) adalah asumsi, belum dari playtest manusia.

| Tipe pemain (menang / Perfect) | Ending Emas | Bangkrut | Kapal disita | Pernah kurang setoran |
|---|---|---|---|---|
| Santai, legal (78% / 7%) | 11% | 12% | 0% | 89% |
| Lumayan, legal (92% / 28%) | 89% | 0% | 0% | 11% |
| Ahli, legal (97% / 60%) | 100% | 0% | 0% | 0% |
| Santai, jaring saat kepepet Hari 2-4 | 7% | 3% | 0% | 91% |
| Bom tiap hari | 0% | 3% | 97% | 90% |

Bot hanya memakai joran di Terumbu Karang dan Teluk Lamun: tanpa upgrade, umpan, bekal, bubu, atau Laut Lepas. Bila playtest terasa terlalu mudah atau terlalu berat, ubah `DailyTargets` lebih dulu, lalu jalankan ulang test.

### 8.3 Beda dengan konsep awal

- Target harian hanya uang, bukan "sekian ekor atau uang".
- Menjual ke Darma tidak melewati razia: razia terjadi saat merapat, sebelum ikan bisa dijual (kalau bisa dihindari, jalur gelap terlalu aman).
- Perfect joran tidak menuntut ikan selalu di zona emas, cukup 40% waktu.
- Harga upgrade tidak dinaikkan.
- Kebangkrutan adalah layar akhir tambahan di luar empat ending cerita.
- Transponder VMS tidak diberi efek audit; Ending B sudah bisa dicapai tanpanya.
