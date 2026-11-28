# MASTER GAME DESIGN DOCUMENT (GDD): **DERMAGA LESTARI 3D**

> **Judul Proyek:** Dermaga Lestari 3D (*Sustainable Fishing & Maritime Dilemma Simulation*)  
> **Platform Target:** Unity 3D (URP) + Aset 3D Kustom dari Blender (`.blend` $\rightarrow$ `.fbx`)  
> **Tema Utama:** SDG 14 (*Life Below Water* — Target 14.1, 14.4, 14.b) & Hukum Perikanan Indonesia (*Legal Fishing*)  
> **Target Penilaian:** Rubrik **GAME 85–100** ([20261-CG-Penilaian ALP.pdf](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/20261-CG-Penilaian%20ALP.pdf))

---

## 1. Indeks Master Dokumentasi (Single Source of Truth)

Dokumen ini mengoordinasikan seluruh bagian desain, cerita, katalog item, aturan hukum, dan referensi prototipe dalam satu struktur terpadu:

| Dokumen | Fokus & Isi Utama | Status |
| :--- | :--- | :--- |
| **[MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md)** *(Dokumen ini)* | Visi game, *Core Loop*, arsitektur sistem, matriks *build* pemain, pemetaan rubrik 85–100, & arsitektur C#/Unity. | **Aktif (Master)** |
| **[DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md)** | Premis, 4 NPC dengan konflik nyata, alur 7 hari (4 babak) bercabang, 4 Ending, 8 *Random Events*, format JSON dialog, & naskah demo presentasi. | **Lengkap** |
| **[DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md)** | Katalog **73 objek interaktif**: 14 Alat Tangkap, 18 Spesies Ikan/Satwa, 15 Consumables/Umpan, 12 Upgrade Kapal, & 14 Dekorasi/Props 3D + panduan *build*. | **Lengkap** |
| **[DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md)** | Matriks hukum legal vs ilegal Indonesia (UU 45/2009, PP 11/2023 PIT, Permen KP 18/2021, Permen KP 16/2022, Satwa Dilindungi, Perpres 83/2018) yang dipetakan per ID objek + kode validator C#. | **Lengkap** |
| **[analisis_roadmap_desain_game_dermaga_lestari_3d.md](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/analisis_roadmap_desain_game_dermaga_lestari_3d.md)** | Audit kelemahan prototipe awal (solusi *anti-omniscient patrol*, *pre-roll* pola tarikan ikan, & *environmental storytelling* 3D). | **Referensi Audit** |
| **[dermaga_lestari_revised.html](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/dermaga_lestari_revised.html)** | Prototipe Three.js fungsional yang menjadi basis angka awal dan UI loop sebelum di-porting & diperkaya ke Unity 3D. | **Prototipe Basis** |

---

## 2. Filosofi Desain: *"Simulator Dilema Bertahan Hidup & Ekologi"*

Game ini sengaja **menghindari** pola *"kuis penyuluhan yang kaku"* (di mana berbuat patuh selalu gampang dan berbuat curang langsung kalah seketika). Sebaliknya, **Dermaga Lestari 3D** membangun ketegangan moral dan ekonomi yang realistis:

1. **Tekanan Hidup Nyata:** Pemain (Raka) menanggung biaya harian (*Daily Upkeep* kapal & nafkah), fluktuasi harga BBM, dan cuaca buruk. Hal ini membuat tawaran pinjaman modal atau pasar gelap dari **Juragan Darma** terasa menggiurkan secara rasional.
2. **Hukum Non-"Maha Tahu" (*Non-Omniscient Enforcement*):**
   * Di laut, pelanggaran (bom ikan, pukat, buang sampah) hanya ditindak langsung jika masuk **radius radar/pandangan Kapal Patroli PSDKP 3D** (kecuali ledakan bom yang terdengar 3x lebih jauh!).
   * Namun, setiap pelanggaran **tetap meninggalkan jejak ekologis nyata** (populasi spesies anjlok, *coral bleaching* 3D) dan menaikkan kecurigaan saat inspeksi palka di TPI.
3. **Kepatuhan Memberi Keuntungan Jangka Panjang:** Mengikuti hukum **Penangkapan Ikan Terukur (PIT)**, memakai alat selektif (*Circle Hook / Bubu / Jaring Mata Lebar*), dan menjaga kebersihan laut akan membuka **Subsidi BBM Nelayan** dan **Sertifikat Ekolabel Ekspor (+25% harga TPI)**—membuktikan secara mekanik bahwa *legal fishing* adalah jalan paling berkelanjutan.

---

## 3. Tabel Angka & Konstanta Resmi *(Single Source of Truth)*

Seluruh kode C# (Antigravity) dan scene/aset (Claude Code) wajib mengacu pada angka resmi berikut (menggantikan angka draf lama di `Tools/UnityDraft/` yang merupakan arsip percobaan):

### A. Konstanta Kampanye, Ekonomi & Reputasi
| Konstanta | Nilai Resmi | Keterangan |
| :--- | :--- | :--- |
| `CampaignDays` | `7` Hari | Evaluasi Ending dilakukan setelah tidur pada akhir Hari 7 (setelahnya terbuka *Free Play*). |
| `StartingMoney` | `Rp50.000` | Modal awal Raka di Hari 1. |
| `StartingEnergy` / `MaxEnergy` | `10` / `10` (`12` dgn bekal) | Konsumsi 1 Energi per aksi tangkap/aksi berat. |
| `StartingFuel` / `MaxFuel` | `10` / `20` | Harga BBM Normal = `Rp1.000/unit` (Krisis Hari 4 = `Rp1.500/unit`; Subsidi Ekolabel `-30%` = `Rp700/unit`). |
| `DailyUpkeep` | `Rp15.000/hari` (`Rp20.000` Hari 4–6) | **Menggantikan** `NormalSleepCost` Rp5.000 lama; mencakup sewa tambat, tidur, nafkah, & perawatan perahu. Jika uang kurang $\rightarrow$ *Emergency Rest* (Gratis, Energi `5/10`). |
| `HarborHelper` | Threshold `< Rp10.000` $\rightarrow$ `+Rp12.000` | Kerja serabutan 1x/hari (0 Energi) sebagai pengaman *anti-softlock*. |
| `Reputation` | `0 – 100` *(Mulai: `30`)* | Kepercayaan warga & PSDKP. Syarat **Ekolabel** = `Reputation >= 70` + `0` pelanggaran aktif. |
| `EcolabelBonus` | `+25%` Harga TPI & `-30%` BBM | Keuntungan nyata *legal fishing* jangka panjang. |
| `Suspicion` | `0 – 100` *(Mulai: `0`)* | Kecurigaan patroli PSDKP. `>= 60` memicu patroli agresif & inspeksi ketat. |
| `TengkulakDebt` | Mulai `Rp0` *(Pinjaman Opsional)* | Pinjaman Hari 1 = `Rp50.000` $\rightarrow$ berbunga `Rp60.000` (atau `Rp80.000` jika menunggak di Hari 4). |

### B. Tabel Denda, Poin Pelanggaran & Zona (Skala Game + Acuan Hukum)
| Pelanggaran / Zona | Denda Skala Game | Poin Pelanggaran | `Suspicion` | Acuan Hukum Indonesia |
| :--- | :--- | :---: | :---: | :--- |
| Simpan Ikan *Undersized* | `Rp3.000/ekor` | `+1` | `+10` | Prinsip *Minimum Legal Size* KKP |
| Simpan Satwa Dilindungi / CITES (`Penyu Sisik` / `Hiu Martil`) | `Rp15.000/ekor` | `+2` | `+35` | PP 7/1999 (Penyu) & Permen KP 5/2018 + CITES II (Hiu Martil) |
| Buang Sampah ke Laut | `Rp2.000` *(jika terdeteksi)* | `+1` | `+5` | Perpres No. 83/2018 (`>= 3` sampah di peta = `-2` pemulihan/hari) |
| Pakai `Jaring Mata Rapat` | `Rp15.000` *(Sanksi Admin.)* | `+2` | `+25` | Pasal 85 UU 45/2009, Permen KP 18/2021, & Pasal 100B UU Cipta Kerja |
| Pakai `Bom Ikan / Potasium` | `Rp60.000` + Sita Palka | `+3` *(Tutup Zona)* | `+50` | **Pasal 84 jo. Pasal 8 UU 45/2009** (Radius deteksi patroli `3x`) |
| Ambang Tutup Zona Sementara | — | `>= 3` | — | Zona ditutup **1 hari penuh** (PP 11/2023 PIT) |

### C. Nama Karakter & Objek Resmi
* **Protagonis:** Raka | **Nama Kapal:** `KM HARAPAN II`
* **4 NPC Resmi:** **Pak Haji Sabar** (`NPC_Nelayan`, peci putih), **Inspektur Larasati** (`NPC_Petugas`, petugas PSDKP berkerudung), **Juragan Darma** (`NPC_Juragan`, tengkulak *Dermaga Tikus*), **Mbak Sari** (`NPC_Ibu`, pengelola TPI, Shop, & SPBUN).

---

## 4. Pembagian Scope & Kontrak Kerja: Claude Code vs Antigravity

Untuk menjamin game selesai utuh dan ter-polish sesuai rubrik **85–100**, tim sepakat membagi proyek menjadi **Tier 1 (Core Wajib)** dan **Tier 2 (Ekspansi Opsional)**, serta memisahkan tanggung jawab teknis secara tegas:

### A. Lingkup Produksi Tier 1 (Core — Wajib Selesai & Polish Sempurna)
* **3 Scene:** `DockScene` (TPI atap hijau, Toko atap biru, Penginapan, SPBUN, Tong Sampah, Kapal Penadah Darma), `ReefScene` (`coral_reef`, batas PIT 5/hari, pop maks 20), `OpenSeaScene` (`open_sea`, batas PIT 3/hari, pop maks 15).
* **8 Spesies Inti:** *Kembung*, *Kakap Merah*, *Kerapu Macan*, *Penyu Sisik* (Coral Reef) + *Tongkol*, *Tenggiri*, *Tuna Sirip Kuning*, *Hiu Martil* (Open Sea). *(Cumi-cumi atau model baru tambahan masuk jika export Blender sudah siap).*
* **6 Alat Tangkap Inti:** `Joran Bambu`, `Joran Carbon Pro`, `Kail Lingkar`, `Bubu Lipat` (4 Legal) + `Jaring Mata Rapat`, `Bom Ikan & Potasium` (2 Ilegal).
* **Sistem Inti:** Patroli PSDKP berbasis jarak radar (`PatrolBoat_PSDKP`), *Kapal Pukat tanpa identitas* (`Trawler_Pukat`), *Meja Sortir 3D* dengan penggaris kayu, Pasar Gelap malam (*Kapal Penadah*), cerita bercabang 7 hari, dan 4 Ending.
* **Tier 2 (Hanya jika Tier 1 sudah lulus uji coba penuh):** Zona *Pesisir & Mangrove*, mekanik cek telur krustasea, minigame *Tombak*, *Pancing Tonda*, *Rawai Dasar*, serta spesies & dekorasi tambahan (*Napoleon, Manta, Dugong, Lumba-lumba, Bioreeftek*).

### B. Kontrak Pembagian Kerja & Status Proyek
| Pihak | Tanggung Jawab Utama | Catatan Teknis |
| :--- | :--- | :--- |
| **Claude Code** | Aset 3D Blender (`.blend` per objek di `Blender/` + generator `Tools/Blender/dl_assets.py` + `.fbx` ke `My project (1)/Assets/Models/`), perakitan scene Unity (`DockScene`, `ReefScene`, `OpenSeaScene`), air, pencahayaan URP, efek visual/partikel, & menulis **`ASSET_CONTRACT.md`** (daftar nama prefab/objek, pivot, material, animasi sirip penyu). | Unity project tetap memakai folder `My project (1)` agar referensi Unity Hub aman. Jika Unity MCP port `8080` bentrok dengan XAMPP, gunakan port `8081` atau Editor Script `"Build Scenes"`. |
| **Antigravity** | Seluruh skrip C# di `My project (1)/Assets/Scripts/` (`Core`, `Fishing`, `LawAndEco`, `Narrative`, `UI`), sistem dialog 7 hari bercabang, validator hukum `FishingLawValidator.cs`, UI Canvas, serta integrasi ke `ASSET_CONTRACT.md`. | Skrip lama di `Tools/UnityDraft/` diperlakukan sebagai **arsip referensi awal** dan disinkronkan dengan Tabel Angka Resmi di atas saat ditulis ke `Assets/Scripts/`. |

---

## 5. *Core Gameplay Loop* & Mekanik Terpadu (Unity 3D)

```text
[1. PAGI DI DERMAGA 3D]
    ├── Cek Papan Harga TPI Dinamis, Prakiraan Cuaca, & Dialog NPC (Cabang Cerita)
    ├── Beli Umpan / Bekal / Alat Tangkap / Upgrade / Dekorasi di Shop & Fuel Station
    └── Pilih Zona Melaut (Terumbu Karang [IA] | Pesisir & Lamun [IA-IB] | Laut Lepas [II-III])
          │
          ▼
[2. EKSPLORASI & PENANGKAPAN DI LAUT 3D]
    ├── Kemudikan Perahu 3D (WASD) ke Titik Riak Air / Gerombolan Burung (Gunakan Sonar jika punya)
    ├── Waspadai Radius Radar Kapal Patroli PSDKP 3D (terutama malam/saat pakai alat ilegal)
    ├── Lempar Alat Tangkap -> Pre-Roll Spesies -> Minigame Unik Sesuai Tarikan Spesies
    └── Pungut Sampah Laut / Jaring Hantu 3D (atau Tangani Konsumsi Bekal & Limbah Bungkus)
          │
          ▼
[3. MEJA SORTIR 3D DI DEK KAPAL]
    ├── Objek Ikan/Kepiting 3D diletakkan di samping Penggaris Kayu 3D (skala nyata cm!)
    ├── Cek 3 Hal: (a) Ukuran Minimum Legal, (b) Status Bertelur (Kepiting/Rajungan/Lobster), (c) Satwa Dilindungi
    └── Keputusan Pemain: [RELEASE (Lepas)] atau [KEEP (Simpan ke Palka)]
          │
          ▼
[4. KEMBALI KE DERMAGA & MALAM]
    ├── Jalur Legal: Inspeksi Palka TPI -> Jual Ikan Legal (+Bonus Grade-A / Ekolabel) -> Buang Sampah ke Tong
    ├── Jalur Gelap (Opsional): Menyelinap ke Kapal Penadah (Dermaga Tikus) menjual ikan ilegal
    └── Inn / Sleep: Bayar Upkeep Harian -> Evaluasi Populasi Per Spesies & EcoHealth -> Daily Report + Event Besok
```

---

## 6. Ringkasan 5 Kategori Objek & Kebebasan Eksperimen Pemain

Seluruh detail atribut, harga, pemisahan **Tier 1 vs Tier 2**, dan pembeda setiap item terdokumentasi di [DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md):

1. **14 Alat Penangkapan Ikan (API):** Tier 1 fokus pada 6 alat inti (*Joran Bambu, Joran Carbon Pro, Kail Lingkar, Bubu Lipat, Jaring Mata Rapat, Bom Ikan*); Tier 2 menambah *Pancing Ulur, Trolling, Rawai Dasar, Bagan LED, Tombak, Cantrang*.
2. **18 Spesies Laut Berkarakter:** Tier 1 memakai 8 spesies inti (*Kembung, Kakap Merah, Kerapu Macan, Penyu Sisik, Tongkol, Tenggiri, Tuna Sirip Kuning, Hiu Martil*) dengan **pola tarikan minigame berbeda**; Tier 2 menambah zona Pesisir/Mangrove, krustasea cek telur, *Cumi, Ekor Kuning, Napoleon, Manta, Dugong*.
3. **15 Consumables & Umpan:** Umpan alami vs *Bio-Pellet* ramah karang, *Lure* multi-pakai, variasi bekal (*Nasi Bungkus Plastik* vs *Bekal Kertas Zero-Waste*), *Kopi Fokus*, *Es Batu Grade-A*, *Karung Sampah*, hingga *Buku Saku KKP*.
4. **12 Upgrade Kapal & Teknologi:** Mesin 15 PK $\rightarrow$ *Efficient Engine* $\rightarrow$ *Hybrid B30*, Palka 10 $\rightarrow$ 15 $\rightarrow$ *Chiller 20 slot*, *Sonar Fishfinder*, *Transponder VMS/AIS*, *Radio VHF*, *Lampu LED Bawah Air*, dan *Kompresor Bank Sampah*.
5. **14 Dekorasi & Props 3D:** Termasuk item wajib hukum (**Pelampung Keselamatan & Lampu Navigasi Malam**), kamuflase (*Cat Abu Malam*), restorasi alam (*Bibit Mangrove & Bioreeftek* pada Tier 2), serta kustomisasi visual kapal.

---

## 7. Pemetaan Strategi Meraih Nilai Rubrik 85–100

| Kriteria Rubrik ([20261-CG-Penilaian ALP.pdf](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/20261-CG-Penilaian%20ALP.pdf)) | Bobot | Bagaimana Desain Master Ini Memenuhi Skor Tertinggi (85–100) |
| :--- | :---: | :--- |
| **Understanding of Process** | **30%** | File `.blend` terpisah per objek di folder `Blender/` + generator Python (`Tools/Blender/dl_assets.py`), riwayat *commit* Git, serta dokumentasi desain lengkap (Master, Narasi, Katalog, Hukum) + `ASSET_CONTRACT.md`. |
| **Complexity & Quality of Game** | **30%** | **3D Geometry & Material:** Aset Blender *low-poly stylized* detail dengan tekstur PBR (albedo + normal map) dan URP lighting. **Mechanics (>3):** Ekonomi & Utang, Minigame berbasis spesies, Meja Sortir 3D, Radar Patroli, Polusi Sampah, & Sistem Percabangan Cerita. **Feedback:** *Hit-stop*, *camera shake*, *radar vignette*, suara ombak/tarikan/ledakan. |
| **Matchness: Story & SDG** | **20%** | Struktur 4 babak utuh (Hari 1–7) dengan konflik berevolusi (krisis utang $\rightarrow$ insiden bom/penyu $\rightarrow$ krisis BBM $\rightarrow$ operasi malam $\rightarrow$ 4 Ending). Pilihan gameplay langsung menentukan nasib cerita & dunia 3D. |
| **Problem & Message (SDG 14)** | **10%** | Menyajikan akar masalah nyata (tekanan ekonomi nelayan, *tragedy of the commons*, tengkulak, sampah laut) + solusi konkret & realistis (PIT, ukuran layak tangkap, alat selektif, koperasi, ekolabel) sesuai hukum Indonesia. |
| **Quality of Presentation** | **10%** | Tersedia naskah demo terstruktur 4–5 menit di Bab 9 dokumen cerita untuk mendemonstrasikan mekanik legal vs ilegal dan perubahan visual ekosistem 3D. |

---

## 8. Arsitektur Folder & Script C# yang Disarankan (Unity)

Untuk menjaga agar kolaborasi **Claude Code** (Blender & Scene Unity) dan **Antigravity** (Arsitektur C#, UI, & Cerita) berjalan bersih tanpa konflik:

```text
Legal_Fishing/
├── MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md              <-- Dokumen Induk (Single Source of Truth)
├── DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md        <-- Narasi 7 Hari & JSON Dialog
├── DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md   <-- Katalog Objek (Tier 1 & Tier 2)
├── DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md        <-- Aturan Hukum & Validator C#
├── ASSET_CONTRACT.md                                  <-- Kontrak nama objek, pivot, material (dari Claude Code)
├── Tools/
│   ├── Blender/                                       <-- dl_assets.py & dl_lib.py
│   └── UnityDraft/                                    <-- Arsip draf C# awal (di luar Assets/)
├── Blender/                                           <-- File mentah .blend (dipecah per aset)
└── My project (1)/                                    <-- Proyek Unity 3D (URP)
    └── Assets/
        ├── Models/                                    <-- Hasil export .fbx + Textures/ PBR
        ├── Resources/
        │   ├── Data/                                  <-- JSON/ScriptableObject Katalog
        │   └── Story/                                 <-- StoryData.json (Node Hari 1-7)
        └── Scripts/
            ├── Core/                                  <-- GameManager, TimeDayManager, SaveSystem
            ├── Data/                                  <-- GearSO, FishSpeciesSO, ItemSO, UpgradeSO
            ├── Fishing/                               <-- BoatController, ScoutingSpots, MinigameController, SortingTable3D
            ├── LawAndEco/                             <-- FishingLawValidator, PatrolRadarAI, EcoPopulationManager
            ├── Narrative/                             <-- StoryManager, DialogueController, EndingEvaluator
            └── UI/                                    <-- HUDController, MarketTPIUI, ShopUI, FishdexUI, DailyReportUI
```

---

## 9. Checklist Tahap Produksi Selanjutnya

1. **Fase Penyesuaian Aset 3D & Kontrak (Claude Code):**
   * *Wajib Tier 1:* Ubah nama kapal ke `KM HARAPAN II`, buat kapal pukat tanpa identitas, tambah `Kapal Penadah` Darma, samakan warna atap (`TPI` hijau, `Toko` biru) & SPBUN, sesuaikan 4 NPC (Pak Haji Sabar berpeci putih, Inspektur Larasati berkerudung, Juragan Darma, Mbak Sari), tambah `Meja Sortir + Penggaris Kayu`, `Bubu Lipat`, `Jaring`, `Pelampung`, serta pecah `.blend` per aset dan tulis `ASSET_CONTRACT.md`.
   * *Opsional Tier 2:* Tambah model spesies baru (*Kerapu, Ekor Kuning, Cumi, Napoleon, Manta, Dugong, Kepiting*) & props (*Bioreeftek, Mangrove, Lumba-lumba*).
2. **Fase Rakit Scene (Claude Code):** Susun 3 Scene inti (`DockScene`, `ReefScene`, `OpenSeaScene`), air, pencahayaan URP siang-sore-malam, dan VFX via MCP port `8081` atau Editor Script `"Build Scenes"`.
3. **Fase Kode C#, Cerita & UI (Antigravity):** Implementasikan sistem C# berbasis Tabel Angka Resmi di Bab 3 & kontrak aset `ASSET_CONTRACT.md` (menjadikan `Tools/UnityDraft/` sebagai referensi struktur, bukan copy-paste angka lama).
4. **Fase Polish & Uji Rubrik:** Audio feedback, partikel air/ikan melompat, *Fishdex*, serta uji coba 4 jalur Ending sebelum presentasi akhir.
