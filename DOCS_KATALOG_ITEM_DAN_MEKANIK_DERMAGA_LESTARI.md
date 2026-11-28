# Katalog Lengkap Item, Spesies, Upgrade, Dekorasi & Mekanik: **DERMAGA LESTARI 3D**

Dokumen ini merupakan referensi teknis dan desain untuk seluruh objek yang dapat dibeli, digunakan, ditangkap, dipasang, atau dikustomisasi oleh pemain. Seluruh daftar dirancang agar pemain bisa melakukan **eksperimen *build* dan strategi berbeda di setiap permainan baru (*high replayability*)**—mulai dari gaya *Angler Selektif*, *Kolektor Ekosistem/Bubu*, *Pemburu Tuna Laut Lepas*, hingga *Penyelundup Pasar Gelap*.

---

## Ringkasan Pembagian Scope: Tier 1 (Core) vs Tier 2 (Ekspansi)

Agar kualitas eksekusi game tetap maksimal untuk penilaian rubrik **85–100** (mengutamakan *polish* daripada banyak fitur setengah jadi), seluruh katalog di bawah dibagi menjadi **2 tingkat implementasi**:

* **TIER 1 — CORE WAJIB (Fokus Utama Produksi):**
  * **3 Zona:** *Dermaga*, *Terumbu Karang (Coral Reef)*, dan *Laut Lepas (Open Sea)*.
  * **6 Alat Tangkap:** `gear_rod_bamboo`, `gear_rod_carbon_pro`, `gear_circle_hook_rig`, `gear_bubu_fold` (4 Legal), serta `gear_net_fine_illegal` dan `gear_bomb_potas_illegal` (2 Ilegal).
  * **8 Spesies Utama (Sesuai Model 3D & Variasi Tekstur/Skala):** *Kembung*, *Kakap Merah*, *Kerapu Macan*, *Penyu Sisik* (Coral Reef) + *Tongkol*, *Tenggiri*, *Tuna Sirip Kuning*, *Hiu Martil* (Open Sea).
  * **Consumables, Upgrade & Props Inti:** `cons_bait_udang`, `cons_bait_cumi`, `cons_meal_nasi`, `cons_meal_kotak_kertas`, `cons_ice_block`, `cons_guide_kkp`, `upg_cooler_large`, `upg_engine_efficient`, `upg_vms_transponder`, `dec_lifejacket_kit`, `dec_nav_lights`, `dec_paint_stealth`.
* **TIER 2 — EKSPANSI OPSIONAL (Dikerjakan Setelah Tier 1 Selesai Sempurna):**
  * Zona ke-4 (*Pesisir & Padang Lamun*), mekanik cek telur krustasea (*Kepiting Bakau, Rajungan, Lobster*), minigame *Tombak*, *Pancing Tonda (Trolling)*, *Rawai Dasar*, *Dugong, Pari Manta, Ikan Napoleon, Cumi-cumi, Ekor Kuning*, serta dekorasi tambahan (*Bioreeftek, Mangrove, Lonceng, Ukiran*).

## Ringkasan Jumlah Objek Total Katalog
* **Alat Penangkapan Ikan (API / Gear):** 14 Item (11 Legal/Selektif + 3 Ilegal/Merusak)
* **Spesies Ikan, Krustasea, Moluska & Satwa Laut:** 18 Spesies (lintas 3 Zona Laut)
* **Consumables, Umpan & Perlengkapan Trip:** 15 Item
* **Upgrade Kapal, Mesin, Penyimpanan & Teknologi:** 12 Item
* **Dekorasi 3D, Keselamatan & Props Fungsional:** 14 Item
* **Total:** **73 Objek Interaktif** *(Tier 1 = ~26 objek inti; sisanya Tier 2)*

---

## 1. Alat Penangkapan Ikan (API / *Fishing Gear* — 14 Item)

Setiap alat memiliki atribut yang memengaruhi **minigame tarik-ulur**, **selektivitas ukuran/spesies**, **dampak ke terumbu karang**, **kebutuhan energi**, dan **status hukum**.

### Skema Atribut Objek `FishingGearData` (C# Unity)
```csharp
public enum GearCategory { Rod, Handline, Trap, Net_Legal, Net_Illegal, Destructive }
public enum LegalClassification { Legal_AllZones, Legal_ZoneRestricted, Illegal_Destructive }
```
* **Atribut Inti:** `id`, `name`, `category`, `price`, `durability` (`-1` jika permanen), `energyCost`, `greenZoneBonus`, `needleSpeedMod`, `juvenileAvoidance` (peluang menghindar dari ikan kecil 0.0–1.0), `protectedBycatchMod` (pengali peluang mengait satwa dilindungi), `coralDamagePerUse`, `catchYieldMultiplier`, `allowedZones`, `legalStatus`, `unlockCondition`.

| No | ID | Nama Item | Harga | Kategori | Fungsi & Mekanik Unik (Pembeda) | Zona Sah | Status Hukum |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `gear_rod_bamboo` | **Joran Bambu Tradisional** | Rp0 *(Starter)* | *Rod* | Alat awal. Zona hijau standar (`26%`), *bycatch* penyu rendah (`1.0x`), 1 ikan/lempar, 0 kerusakan karang. | Semua | **Legal** |
| 2 | `gear_rod_fiber` | **Joran Fiber Serbaguna** | Rp25.000 | *Rod* | Zona hijau `+8%`, kecepatan jarum `-10%` (lebih mudah dikontrol), tahan ombak berangin. | Semua | **Legal** |
| 3 | `gear_rod_carbon_pro` | **Joran Carbon Pro** | Rp45.000 | *Rod* | Zona hijau `+16%`, memicu **Critical Sweet Spot** (*hit-stop* + kilau emas) yang meningkatkan kualitas tangkapan menjadi *Grade-A* (+15% harga TPI). | Semua | **Legal** |
| 4 | `gear_handline_deep` | **Pancing Ulur Laut Dalam** | Rp35.000 | *Handline* | Tanpa joran; pemain menahan tarikan manual (*Hold-Release* minigame). `+30%` peluang ikan dasar berbobot besar (*Kerapu/Kakap dewasa*), biaya energi `1`. | Karang, Laut Lepas | **Legal** |
| 5 | `gear_troll_line` | **Pancing Tonda (*Trolling*)** | Rp60.000 | *Rod/Line* | Ditarik sambil perahu bergerak (`WASD`). Sangat efektif memburu ikan pelagis cepat (*Tenggiri, Tongkol, Tuna*), namun tidak bisa menangkap ikan karang/dasar. | Laut Lepas | **Legal** (Jalur II+) |
| 6 | `gear_circle_hook_rig` | **Kail Lingkar (*Circle Hook*)** | Rp50.000 | *Modifier/Rod* | Desain ujung kail melengkung mencegah tertelan satwa dilindungi. Menurunkan peluang *bycatch* Penyu/Hiu/Pari sebesar **`-70%`** dan menambah `+15%` peluang ukuran dewasa! | Semua | **Legal (Sangat Dianjurkan)** |
| 7 | `gear_bottom_longline` | **Rawai Dasar Selektif** | Rp75.000 | *Line* | Memasang 3 mata kail sekali tebar (`-2 Energy`, tangkap **2–3 ikan sekaligus** dengan *cooldown* 1 giliran). Cocok untuk *build* efisiensi energi, risiko *bycatch* sedang (`1.2x`). | Laut Lepas | **Legal** (Wajib batas kuota) |
| 8 | `gear_gillnet_large` | **Jaring Insang Mata Lebar ($\ge 4\text{ inci}$)** | Rp55.000 | *Net Legal* | Lubang jaring besar meloloskan ikan kecil! **`+45%` juvenile escape** (hampir selalu dapat ikan ukuran legal), tangkap **1–2 ikan**, tapi tidak bisa dilempar di atas titik karang rapat. | Pesisir, Laut Lepas | **Legal** |
| 9 | `gear_bubu_fold` | **Bubu Lipat Ramah Karang** | Rp40.000 | *Trap* | Perangkap lipat diletakkan di dasar laut lalu diambil kembali setelah 2 lemparan atau sebelum pulang. **Satu-satunya alat optimal untuk Kepiting Bakau, Rajungan, Lobster, & Kerapu hidup** (harga jual hidup $+25\%$, kerusakan karang `0`). | Pesisir, Karang | **Legal** |
| 10 | `gear_liftnet_mini` | **Bagan Apung LED (*Lift Net*)** | Rp85.000 | *Net Legal* | Memikat *Cumi-cumi* dan *Kembung* di malam hari menggunakan cahaya lampu LED. Menghasilkan **2–4 ekor** berukuran seragam dalam 1 aksi (`-2 Energy`, butuh *Upgrade Lampu LED*). | Pesisir, Laut Lepas | **Legal** |
| 11 | `gear_spear_trad` | **Panah / Tombak Tradisional** | Rp30.000 | *Manual* | Minigame bidik target 3D langsung (*Precision Aim* di air jernih). **0% salah tangkap** (pemain bisa melihat ukuran ikan sebelum menembak!), namun hanya bekerja di air jernih & siang hari. | Karang, Pesisir | **Legal** |
| 12 | `gear_net_fine_illegal` | **Jaring Mata Rapat (*Mini Trawl*)** | Rp20.000 *(Pasar Gelap)* | *Net Illegal* | Menggaruk hampir semua ikan (`2–4 ekor/tebar`), tapi **70% hasil adalah ikan *juvenile* (Too Small)** dan merusak karang (`-2 Eco/pakai`). Mengundang kecurigaan PSDKP. | Ilegal di Semua | **ILEGAL** |
| 13 | `gear_cantrang_illegal` | **Cantrang / Pukat Hela Dasar** | Rp45.000 *(Pasar Gelap)* | *Net Illegal* | Menyeret dasar laut dengan hasil masif (**4–6 ekor/tebar** + krustasea), namun menghancurkan ekosistem dasar (`-5 Eco/pakai`), memicu *coral bleaching* cepat, dan denda/sita berat jika terdeteksi. | Dilarang | **ILEGAL BERAT** |
| 14 | `gear_bomb_potas_illegal` | **Bom Ikan & Potasium (1 Pak)** | Rp15.000 *(Pasar Gelap)* | *Destructive* | Sekali lempar langsung memunculkan **5–8 ikan mengambang** (0 minigame, 0 energi), tetapi menghancurkan karang (`-12 Eco`), mematikan ikan kecil, dan **suara ledakannya memperluas radius deteksi Patroli PSDKP 3x lipat!** | Pidana Berat | **PIDANA (Pasal 84 jo. Pasal 8 UU 45/2009)** |

---

## 2. Katalog Spesies Ikan, Krustasea, Moluska & Satwa Laut (18 Spesies)

Berbeda dari prototipe awal di mana semua ikan terasa sama saat ditarik, sistem baru menerapkan **Pre-Roll Species + Pull Personality**: pemain dapat menebak spesies dari pola tarikan/getaran minigame sebelum melihatnya di **Meja Sortir 3D**!

### Skema Atribut `FishSpeciesData` (C# Unity)
* **Atribut Inti:** `id`, `localName`, `scientificName`, `zone`, `basePriceTPI`, `blackMarketPrice`, `minLegalSizeCm`, `sizeRangeCm`, `requiresNoEggCheck` (khusus krustasea bertelur), `pullPattern` (`Steady`, `Darting`, `HeavyBottom`, `RhythmicSlip`, `ThrashingGiant`), `favoriteBait`, `activeTime` (`Day`, `Night`, `Any`), `ecologicalValue`, `isProtected`, `legalNote`.

### A. Zona 1: Terumbu Karang / *Coral Reef* (Jalur IA: 0–2 Mil Laut)

| No | ID | Nama Spesies | Harga TPI (Legal) | Harga Pasar Gelap | Batas Ukuran Legal | Range Ukuran | Pola Tarikan (*Minigame*) | Umpan Favorit | Status Hukum & Fungsi Gameplay |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `fish_kembung` | **Ikan Kembung** | Rp8.000 | Rp4.000 | $\ge 20\text{ cm}$ | 15–28 cm | *Steady* (Ringan, cepat tapi stabil) | Ikan Rucah / Bio-Pellet | **Legal.** Tulang punggung ekonomi awal. |
| 2 | `fish_ekor_kuning` | **Ikan Ekor Kuning** | Rp11.000 | Rp5.500 | $\ge 22\text{ cm}$ | 16–32 cm | *Darting* (Gesit berbelok) | Udang Segar | **Legal.** Ikan karang bergerombol; indikator kesehatan karang. |
| 3 | `fish_kakap_merah` | **Kakap Merah** | Rp15.000 | Rp8.000 | $\ge 30\text{ cm}$ | 22–44 cm | *HeavyBottom* (Menahan di dasar) | Udang Segar | **Legal.** Sering kena *juvenile* (<30 cm), menguji ketelitian sortir 3D. |
| 4 | `fish_kerapu_macan` | **Kerapu Macan** | Rp20.000 | Rp11.000 | $\ge 30\text{ cm}$ | 23–48 cm | *HeavyBottom* (Sentakan pendek kuat) | Udang / Bubu | **Legal.** Jika ditangkap hidup pakai **Bubu**, harga naik `+25%`! |
| 5 | `fish_napoleon` | **Ikan Napoleon** | Rp0 *(Tidak dijual bebas)* | Rp55.000 | Wajib Lepas *(Izin Khusus)* | 40–95 cm | *Thrashing* (Berat & berwibawa) | Udang / Karang | **Dilindungi Terbatas (CITES II).** Tidak boleh ditangkap nelayan umum tanpa kuota khusus; melepasnya memberi `+12 Reputasi`. |
| 6 | `fauna_penyu_sisik` | **Penyu Sisik** | Rp0 *(Dilarang)* | Rp65.000 | **No-Take (0%)** | 45–75 cm | *SlowSteadyHeavy* (Sangat berat tapi konstan) | Tidak sengaja (*Bycatch*) | **Dilindungi Penuh.** Bisa dikenali dari tarikan lambat-berat lalu diputus talinya lebih awal (*Cut Line*) untuk menghemat energi! |

### B. Zona 2: Pesisir Estuari & Padang Lamun / *Coastal Mangrove* (Jalur IA–IB: 0–4 Mil)

| No | ID | Nama Spesies | Harga TPI (Legal) | Harga Pasar Gelap | Syarat Legal | Range Ukuran | Pola Tarikan / Tangkap | Umpan / Alat Favorit | Status Hukum & Fungsi Gameplay |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 7 | `fish_bandeng` | **Bandeng Laut** | Rp9.500 | Rp5.000 | $\ge 25\text{ cm}$ | 18–38 cm | *Steady* (Melompat di permukaan) | Bio-Pellet | **Legal.** Ikan pesisir tahan cuaca berangin; aman saat Laut Lepas badai. |
| 8 | `fish_belanak` | **Ikan Belanak** | Rp7.500 | Rp3.500 | $\ge 20\text{ cm}$ | 14–29 cm | *Rhythmic* (Bergerombol) | Bio-Pellet / Jaring Mata Lebar | **Legal.** Populasi cepat pulih jika hutan bakau/dermaga bersih. |
| 9 | `crust_kepiting_bakau` | **Kepiting Bakau** | Rp24.000 | Rp14.000 | **Karapas $\ge 12\text{ cm}$ & Tidak Bertelur** | 9–17 cm | Perangkap (*Bubu*) | Ikan Rucah | **Legal Bersyarat (Permen KP 16/2022).** Di Meja Sortir 3D, pemain membalik kepiting untuk cek ada tidaknya **telur oranye di perut**! |
| 10 | `crust_rajungan` | **Rajungan** | Rp22.000 | Rp13.000 | **Karapas $\ge 10\text{ cm}$ & Tidak Bertelur** | 7–15 cm | Perangkap (*Bubu*) / Jaring | Ikan Rucah | **Legal Bersyarat (Permen KP 16/2022).** Rajungan bertelur wajib dilepas agar stok tidak punah. |
| 11 | `crust_lobster_pasir` | **Lobster Pasir** | Rp42.000 | Rp28.000 | **Karapas $\ge 8\text{ cm}$ & Tidak Bertelur** | 6–13 cm | *Bubu Lipat* (Malam hari) | Cumi Potong | **Legal Bersyarat.** Komoditas ekspor bernilai sangat tinggi untuk *build* perangkap legal! |
| 12 | `fauna_dugong` | **Dugong (Duyung)** | Rp0 *(Dilarang)* | Rp80.000 | **No-Take (0%)** | 180–260 cm | *Bycatch Jaring Ilegal* | — | **Dilindungi Penuh.** Hanya terjerat jika memakai jaring mata rapat/cantrang di padang lamun! |

### C. Zona 3: Laut Lepas / *Open Sea* (Jalur II–III: > 4–12+ Mil)

| No | ID | Nama Spesies | Harga TPI (Legal) | Harga Pasar Gelap | Batas Ukuran Legal | Range Ukuran | Pola Tarikan (*Minigame*) | Umpan Favorit | Status Hukum & Fungsi Gameplay |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 13 | `moll_cumi` | **Cumi-cumi** | Rp22.000 | Rp12.000 | $\ge 18\text{ cm}$ | 14–32 cm | *RhythmicSlip* (Naik-turun licin) | *Metal Jig* / Lampu LED | **Legal.** Aktif terutama di **Malam Hari** (+40% peluang kemunculan). |
| 14 | `fish_tongkol` | **Tongkol Komo** | Rp19.000 | Rp10.000 | $\ge 28\text{ cm}$ | 22–42 cm | *Darting* (Cepat & agresif) | *Wobbler* / Rucah | **Legal.** Ikan pelagis cepat; cocok untuk *Trolling Line*. |
| 15 | `fish_tenggiri` | **Ikan Tenggiri** | Rp28.000 | Rp15.000 | $\ge 40\text{ cm}$ | 30–62 cm | *Darting* (Dash mendadak) | *Wobbler* / Udang | **Legal.** Permintaan tinggi di TPI saat hari cerah. |
| 16 | `fish_tuna_sirip_kuning` | **Tuna Sirip Kuning** | Rp38.000 *(+25% Ekolabel)* | Rp22.000 | $\ge 50\text{ cm}$ | 38–85 cm | *ThrashingGiant* (Dash ekstrem + tarik kuat) | Cumi Potong / *Metal Jig* | **Legal (Target PIT & Ekspor).** Raja pendapatan legal; butuh keahlian minigame tinggi. |
| 17 | `fauna_hiu_martil` | **Hiu Martil** | Rp0 *(Dilarang)* | Rp90.000 | **No-Take (0%)** | 65–110 cm | *ThrashingGiant* (Berat liar) | *Bycatch Rawai/Jaring* | **Dibatasi Ketat / Dilarang Ekspor (CITES Appendix II & Permen KP No. 5/2018).** Tanpa izin SAJI/SIPJI wajib dilepas; godaan terbesar di pasar gelap. |
| 18 | `fauna_pari_manta` | **Pari Manta** | Rp0 *(Dilarang)* | Rp75.000 | **No-Take (0%)** | 150–250 cm | *SlowMassiveWing* (Tarikan sayap lebar) | *Bycatch Jaring* | **Dilindungi Penuh.** Melepasnya memicu bonus wisata ekologi (`+20 Reputasi`). |

---

## 3. Consumables, Umpan & Perlengkapan Trip (15 Item)

Item habis pakai (*consumable*) dan *semi-consumable* memberikan taktik harian agar pemain menyesuaikan persiapan dengan target tangkapan, cuaca, dan anggaran.

| No | ID | Nama Item | Harga | Jenis | Fungsi, Efek Mekanik & Pembeda | Dampak Lingkungan / Sampah |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `cons_bait_ikan_rucah` | **Umpan Ikan Rucah** | Rp2.000 | Umpan Alami | Umpan ekonomis untuk *Kembung, Belanak*, serta mengisi **Bubu Lipat** (Kepiting/Rajungan). | Terurai alami (0 sampah). |
| 2 | `cons_bait_udang` | **Umpan Udang Segar** | Rp3.000 | Umpan Alami | Meningkatkan peluang bertemu **Kakap Merah, Kerapu Macan, & Ekor Kuning** sebesar `+25%` selama 3 lemparan. | Terurai alami (0 sampah). |
| 3 | `cons_bait_cumi` | **Umpan Potongan Cumi** | Rp4.500 | Umpan Alami | Umpan bau tajam untuk **Tuna Sirip Kuning, Tenggiri, & Lobster** (`+30%` peluang ikan besar), namun sedikit menaikkan risiko *bycatch* Hiu (`+5%`). | Terurai alami (0 sampah). |
| 4 | `cons_bait_biopellet` | **Umpan Bio-Pellet Lestari** | Rp5.000 | Umpan Ramah Eco | Umpan organik bersertifikat: menarik ikan ukuran **dewasa** (`+20%` chance $\ge \text{minSize}$) dan menambah `+1` skor kesehatan mikro-karang. | **Positif Ekologi** (0 sampah). |
| 5 | `cons_lure_wobbler` | **Umpan Tiruan *Wobbler*** | Rp12.000 | *Lure* (5x Pakai) | Umpan plastik/kayu mengilap untuk ikan permukaan (*Tenggiri, Tongkol*). Tidak perlu beli tiap lempar, tapi **jika tali putus di minigame, lure hilang di laut (+1 sampah dasar)**. | Risiko putus = +1 Sampah jika gagal minigame. |
| 6 | `cons_lure_jig` | ***Metal Jig* Laut Dalam** | Rp16.000 | *Lure* (5x Pakai) | Umpan logam berat yang tenggelam cepat ke kedalaman *Open Sea*. Bonus `+35%` peluang **Tuna & Cumi-cumi**. | Tidak mencemari organik, risiko putus saat gagal. |
| 7 | `cons_meal_nasi` | **Nasi Bungkus Plastik** | Rp3.000 | Konsumsi | Murah! Memulihkan **+2 Energi** (maks 12/hari), tetapi **meninggalkan 1 bungkus plastik** yang harus disimpan di kapal atau dibuang ke tong dermaga. | **+1 Bungkus Plastik**. |
| 8 | `cons_meal_kotak_kertas` | **Bekal Daun/Kertas (*Zero Waste*)** | Rp4.500 | Konsumsi | Lebih mahal Rp1.500 dari nasi bungkus, tetapi memulihkan **+3 Energi** dan **tidak menghasilkan sampah plastik sama sekali**. | **0 Sampah (Eco-Friendly)**. |
| 9 | `cons_coffee_nelayan` | **Kopi Hitam Nelayan** | Rp3.500 | Konsumsi | Memulihkan **+1 Energi** dan memperlambat kecepatan jarum minigame sebesar **-18%** selama 3 lemparan berikutnya (*efek fokus*). | 0 Sampah (pakai termos pribadi). |
| 10 | `cons_isotonic` | **Minuman Isotonik** | Rp6.000 | Konsumsi | Memulihkan **+4 Energi** seketika saat kelelahan di Laut Lepas, namun menyisakan **1 botol plastik** (poin pelanggaran 2x jika dibuang ke laut). | **+1 Botol Plastik**. |
| 11 | `cons_ice_block` | **Es Batu Balok Palka** | Rp4.000 | Pengawet Trip | Menjaga suhu palka tetap dingin selama 1 perjalanan melaut. Semua ikan legal yang dibawa pulang otomatis berstatus **Segar (+15% harga jual di TPI)**. | 0 Sampah (mencair). |
| 12 | `cons_repair_kit` | **Kit Tambal Jaring & Senar** | Rp5.000 | Utilitas | Memulihkan **100% ketahanan** alat tangkap (*Bubu/Jaring/Lure*) di tengah laut tanpa harus pulang ke dermaga. | 0 Sampah jika digunakan bersih. |
| 13 | `cons_trash_bag` | **Karung Pilah Sampah Laut** | Rp2.500 | Utilitas Eco | Memungkinkan kapal menampung hingga **5 sampah laut / jaring hantu** dalam 1 slot khusus tanpa mengurangi ruang penyimpanan ikan! | Mendukung pembersihan laut. |
| 14 | `cons_flare_signal` | **Suar Sinyal Laut** | Rp8.000 | Taktis/Keselamatan | Punya 2 fungsi: (1) Memanggil bantuan patroli PSDKP saat melihat kapal pukat ilegal (*+15 Reputasi*), atau (2) Penanda aman saat kabut/badai. | Sekali pakai. |
| 15 | `cons_guide_kkp` | **Buku Saku & Penggaris KKP** | Rp10.000 | Panduan *(Sekali Beli)* | Menampilkan **garis batas ukuran legal & ikon status bertelur** langsung di penggaris kayu **Meja Sortir 3D** tanpa perlu membuka menu aturan berulang kali! | Permanen di kapal. |

---

## 4. Upgrade Kapal, Mesin, Penyimpanan & Teknologi (12 Item)

Upgrade permanen menentukan sejauh mana pemain dapat menjangkau zona tangkap, efisiensi bahan bakar, kapasitas palka, serta akses teknologi penangkapan legal modern.

| No | ID | Nama Upgrade | Harga | Kategori | Fungsi Teknis & Dampak Gameplay | Dampak ke Cerita / Hukum |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `upg_engine_15pk` | **Mesin Tempel 15 PK** | Rp0 *(Starter)* | Mesin | Mesin warisan ayah. Cukup untuk *Coral Reef* (5 Fuel) & *Pesisir* (4 Fuel). Tidak kuat menembus arus *Open Sea*. | Sah untuk Jalur IA & IB. |
| 2 | `upg_engine_efficient` | **Mesin Hemat (*Efficient Engine*)** | Rp80.000 | Mesin | **Membuka akses Zona *Open Sea* (Jalur II–III)** dan menurunkan biaya Fuel *Open Sea* dari 12 menjadi **10 Fuel**, serta menghemat 1 Fuel di zona dekat. | Memenuhi standar kelayakan melaut jauh. |
| 3 | `upg_engine_bio_hybrid` | **Mesin Hybrid B30 Rendah Emisi** | Rp120.000 | Mesin Tier-2 | Menghemat konsumsi Fuel **-30%** di semua zona, kecepatan gerak kapal 3D `+25%`, dan memberi **+10 poin syarat Ekolabel** karena emisi karbon rendah. | Diapresiasi Inspektur Larasati. |
| 4 | `upg_cooler_std` | **Palka Kayu Standar** | Rp0 *(Starter)* | Penyimpanan | Kapasitas **10 ekor** ikan/krustasea. | Standar. |
| 5 | `upg_cooler_large` | ***Large Cooler* Terinsulasi** | Rp30.000 | Penyimpanan | Menaikkan kapasitas palka dari 10 menjadi **15 ekor**. | Standar. |
| 6 | `upg_cooler_chiller` | **Palka *Chiller* Aktif** | Rp75.000 | Penyimpanan Tier-2 | Kapasitas **20 ekor** + otomatis menjaga mutu **Grade-A (+10% harga TPI)** tanpa perlu membeli Es Batu Balok setiap hari. | Memenuhi standar **CPIB** (Cara Penanganan Ikan yang Baik). |
| 7 | `upg_hull_reinforced` | **Pelapis Lambung Kayu Jati** | Rp50.000 | Struktur | Melindungi kapal dari ombak badai Hari 4 & 6; mengurangi penalti energi cuaca buruk dan mempercepat pemulihan keseimbangan perahu 3D. | Standar keselamatan pelayaran. |
| 8 | `upg_sonar_fishfinder` | **Sonar *Fishfinder* Pemindai** | Rp65.000 | Teknologi | Saat pemain mengarahkan kursor ke **titik riak air 3D**, muncul ikon siluet prediksi: *Ikan Pelagis / Karang / Satwa Dilindungi* sehingga pemain bisa memilih titik lempar secara strategis! | Mengurangi *bycatch* satwa dilindungi secara proaktif. |
| 9 | `upg_vms_transponder` | **Pemancar VMS/AIS & Logbook Digital** | Rp45.000 | Kepatuhan | Mencatat lokasi tangkap sah secara otomatis. Menurunkan kecurigaan PSDKP `-15%`, mempercepat pemeriksaan di TPI, dan menjadi **syarat wajib Sertifikat Ekolabel Ekspor**. | **Sesuai Permen KP (Wajib kapal izin/koperasi ekspor)**. |
| 10 | `upg_radio_koperasi` | **Radio VHF Koperasi** | Rp25.000 | Komunikasi | Menampilkan **Papan Harga Dinamis TPI** sebelum berangkat melaut & memberi peringatan di HUD jika ada **Kapal Patroli PSDKP** atau kapal ilegal dalam radius radar. | Mendukung koordinasi desa. |
| 11 | `upg_led_attractor` | **Lampu Sorot LED Bawah Air** | Rp40.000 | Navigasi/Tangkap | Membuka opsi **Melaut Malam Hari** (untuk berburu Cumi-cumi, Lobster, & Tongkol) secara legal dan hemat aki. | Menggantikan lampu petromaks/minyak yang mencemari air. |
| 12 | `upg_waste_compactor` | **Kompresor Bank Sampah Kapal** | Rp35.000 | Ekologi | Setiap sampah laut atau jaring hantu yang dipungut di laut otomatis dipadatkan dan dihargai **Rp2.000/buah** saat disetor ke Bank Sampah Dermaga! | Mendorong gameplay *"Eco-Cleaner"*. |

---

## 5. Dekorasi Kapal, Dermaga & Props Fungsional 3D (14 Item)

Dekorasi tidak hanya membuat model 3D buatan Blender terlihat hidup dan memuaskan untuk dikoleksi, tetapi beberapa di antaranya juga memiliki **fungsi hukum (syarat inspeksi keselamatan)** dan **fungsi ekologi nyata**.

| No | ID | Nama Dekorasi / Prop | Harga | Lokasi di 3D | Fungsi Visual & Gameplay / Hukum |
| :-: | :--- | :--- | :--- | :--- | :--- |
| 1 | `dec_lifejacket_kit` | **Pelampung (*Lifejacket*) & Kotak P3K** | Rp15.000 | Dek Kapal | **Fungsi Hukum/Keselamatan:** Diperlukan untuk lulus inspeksi keselamatan Syahbandar/PSDKP mulai Hari 3. Tanpa ini, kapal bisa ditegur/kena denda administrasi Rp5.000! |
| 2 | `dec_nav_lights` | **Lampu Navigasi Kapal (Merah-Hijau)** | Rp18.000 | Atap Kabin | **Fungsi Hukum:** Wajib menyala jika berlayar malam/subuh! Mematikan lampu di malam hari (untuk menyelinap ke *Dermaga Tikus*) adalah pelanggaran navigasi. |
| 3 | `dec_flag_merahputih` | **Bendera Merah Putih** | Rp5.000 | Tiang Buritan | Identitas kapal perikanan nasional Indonesia yang sah di perairan WPP-NRI. Berkibar animasi angin di Unity 3D. |
| 4 | `dec_flag_ekolabel` | **Panji Hijau "Dermaga Lestari"** | Rp15.000 *(Atau Hadiah)* | Tiang Kabin | Terbuka jika `reputation >= 30`. Memberi bonus `+5%` harga jual tambahan saat negosiasi di TPI. |
| 5 | `dec_paint_ocean` | **Cat Lambung *Biru Samudera*** | Rp12.000 | Lambung Kapal | Mengubah material warna kapal 3D menjadi biru cerah dengan garis putih bersih; `+3 Reputasi` awal di mata petugas. |
| 6 | `dec_paint_gold` | **Cat Lambung *Emas Nusantara*** | Rp25.000 | Lambung Kapal | Cat prestise untuk kapal nelayan sukses. Membuat tampilan kapal mencolok saat *Golden Ending*. |
| 7 | `dec_paint_stealth` | **Cat Lambung *Abu Malam*** | Rp30.000 | Lambung Kapal | Pilihan untuk *playstyle* nakal/penyelundup: memperkecil radius deteksi visual kapal patroli PSDKP di malam hari sebesar **`-20%`**! |
| 8 | `dec_lantern_cabin` | **Lentera Kuning Hangat Kabin** | Rp10.000 | Depan Kabin | Menambah pencahayaan hangat (*Point Light* di Unity URP) pada perahu saat sore/malam dan mengurangi rasa lelah visual. |
| 9 | `dec_bow_carving` | **Ukiran Kayu Haluan Nusantara** | Rp35.000 | Haluan Kapal | Ornamen tradisional kapal nelayan Nusantara di moncong perahu; meningkatkan prestise koperasi (`+8 Reputasi`). |
| 10 | `dec_cabin_bell` | **Lonceng Kuningan Kapal** | Rp14.000 | Samping Kabin | Bisa diklik di 3D untuk berbunyi (*Audio Feedback*), sekaligus menandakan tanda bahaya kabut (*fog signal*). |
| 11 | `dec_dock_mangrove` | **Bibit & Pot Bakau (*Mangrove*)** | Rp20.000 | Tepi Dermaga | Menambah model pohon bakau 3D di pinggir pantai dermaga. Secara pasif menaikkan pemulihan populasi **Zona Pesisir `+1 ekor/hari`**. |
| 12 | `dec_sea_bioreef` | **Modul Terumbu Karang (*Bioreeftek*)** | Rp45.000 | Dasar *Coral Reef* | Terlihat di dasar laut zona *Coral Reef* sebagai struktur beton ramah karang. Mempercepat pemulihan populasi karang **`+2 ekor/hari`**. |
| 13 | `dec_dock_trash_art` | **Tempat Sampah Pilah 3-Warna** | Rp22.000 | Dermaga (Dekat TPI) | Meng-upgrade tong sampah dermaga menjadi stasiun pilah 3D; setiap sampah bungkus/botol yang dibuang di sini memberi insentif **Rp1.500**! |
| 14 | `dec_trophy_plaque` | **Plakat Kayu "Sahabat Laut"** | Rp20.000 | Dinding TPI / Kabin | Dekorasi koleksi & pengingat rekor ukuran ikan terbesar (*Fishdex*) milik pemain. |

---

## 6. Panduan Eksperimen *Build* Pemain (*Playstyle Archetypes*)

Dengan 73 objek di atas, setiap sesi permainan baru bisa dimainkan dengan strategi yang sangat berbeda:

1. **Build "Angler Profesional & Selektif" (Fokus Kualitas & Grade-A):**
   * *Kombinasi:* `Joran Carbon Pro` + `Kail Lingkar` + `Sonar Fishfinder` + `Palka Chiller` + `Umpan Bio-Pellet`.
   * *Cara Main:* Membidik ikan besar di titik riak 3D, mengejar *Critical Sweet Spot* dan ekspor Tuna/Kerapu Grade-A berharga tinggi dengan `0` pelanggaran.
2. **Build "Pengusaha Bubu & Restorasi Pesisir" (Fokus Krustasea & Ekologi):**
   * *Kombinasi:* `Bubu Lipat` + `Jaring Insang Mata Lebar` + `Bibit Mangrove` + `Modul Bioreeftek` + `Kompresor Sampah`.
   * *Cara Main:* Panen Kepiting Bakau, Rajungan, dan Lobster legal (teliti mengecek apakah bertelur di Meja Sortir 3D), sambil memulihkan karang dan mencari penghasilan tambahan dari bank sampah.
3. **Build "Pemburu Pelagis Malam" (Fokus Risiko-Tinggi Laut Lepas):**
   * *Kombinasi:* `Mesin Efficient/Hybrid` + `Lampu Sorot LED` + `Pancing Tonda / Bagan LED` + `Metal Jig` + `Lampu Navigasi Wajib`.
   * *Cara Main:* Berangkat malam hari mengejar *Cumi-cumi*, *Lobster*, dan *Tuna* saat harga permintaan restoran melonjak.
4. **Build "Jalan Pintas Dermaga Tikus" (Fokus Anti-Hero / Eksperimen Sisi Gelap):**
   * *Kombinasi:* `Jaring Mata Rapat` / `Cantrang` / `Bom Ikan` + `Cat Abu Malam` + pinjaman modal **Juragan Darma**.
   * *Cara Main:* Menghindari radius radar PSDKP di laut, menjual ikan kecil & satwa dilindungi ke kapal penadah malam hari—untuk menguji ketegangan kejar-kejaran atau melihat dampak tragis **Ending C / Ending D**!
