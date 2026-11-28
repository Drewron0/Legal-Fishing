# Panduan Hukum & Legalitas Perikanan Indonesia (*Legal Fishing Compliance Guide*): **DERMAGA LESTARI 3D**

Dokumen ini menjabarkan **secara akurat dan terstruktur** apa saja yang membuat aktivitas penangkapan ikan di dalam game dianggap **LEGAL** atau **ILEGAL** berdasarkan peraturan perundang-undangan perikanan Indonesia yang berlaku, serta bagaimana aturan tersebut dipetakan **satu-per-satu ke setiap objek/item** di dalam [DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md).

---

## 1. Pilar Regulasi Acuan (Hukum Indonesia & SDG 14)

Dalam dunia nyata (dan disimulasikan dalam game), legalitas penangkapan ikan di Indonesia ditentukan oleh **6 Pilar Utama**:

| Pilar | Dasar Hukum Indonesia | Prinsip Utama yang Diadopsi ke Game |
| :--- | :--- | :--- |
| **1. Alat Penangkapan Ikan (API) & Cara Tangkap** | **UU No. 31/2004 jo. UU No. 45/2009** (**Pasal 84 jo. Pasal 8** untuk bom/bahan peledak/kimia/racun; **Pasal 85** untuk alat tangkap merusak seperti pukat/cantrang) + **Permen KP No. 18/2021** + **Pasal 100B UU Cipta Kerja** | Dilarang keras memakai bahan peledak (bom ikan) & bahan beracun (Pasal 84: pidana keras hingga 6–10 thn & denda Rp1,2M), serta alat tangkap merusak dasar laut (Pasal 85: hingga 5 thn & denda Rp2M). Sesuai **Pasal 100B UU Cipta Kerja**, pelanggaran administrasi/jalur oleh nelayan kecil didahulukan **sanksi administratif** sebelum pidana, kecuali kejahatan merusak berat (bom/racun). |
| **2. Jalur Penangkapan & Zonasi Kapal** | **Permen KP No. 18 Tahun 2021** tentang Penempatan API & Jalur Penangkapan Ikan di WPP-NRI | Laut dibagi berdasarkan jarak pantai: **Jalur IA** ($< 2\text{ mil}$ / Terumbu Karang & Pesisir), **Jalur IB** ($2\text{–}4\text{ mil}$), **Jalur II & III** ($> 4\text{–}12+\text{ mil}$ / Laut Lepas). Kapal kecil tanpa mesin & izin memadai dilarang beroperasi sembarangan di zona tidak sesuai. |
| **3. Kuota & Penangkapan Ikan Terukur (PIT)** | **PP No. 11 Tahun 2023** tentang Penangkapan Ikan Terukur (PIT) | Setiap zona memiliki **batas kuota tangkap lestari harian** agar laju pengambilan tidak melebihi laju regenerasi alami. Mengambil melebihi kuota (*overfishing*) mengurangi stok hari esok & memicu penutupan zona sementara. |
| **4. Ukuran Layak Tangkap & Kondisi Bertelur** | **Permen KP No. 16 Tahun 2022 / Permen KP No. 17 Tahun 2021** (Pengelolaan Lobster, Kepiting, Rajungan) & prinsip *Minimum Legal Size* KKP | Ikan wajib dibiarkan tumbuh hingga ukuran matang gonad (*minimal sempat bertelur 1x*). Khusus **Kepiting Bakau, Rajungan, dan Lobster** *(Tier 2)*, selain batas ukuran karapas, **indukan bertelur (*berried*) WAJIB dilepas** kembali ke laut dalam kondisi hidup! |
| **5. Perlindungan Satwa Laut & Pembatasan CITES** | **UU No. 5/1990**, **PP No. 7/1999**, **Permen LHK P.106/2018**, **Kepmen KP No. 4/2014** (Perlindungan Penuh: *Penyu Sisik, Dugong, Pari Manta*); **CITES Appendix II & Permen KP No. 5/2018 jo. 61/2018** (*Hiu Martil* & *Ikan Napoleon* — dibatasi/dilarang ekspor tanpa SAJI/SIPJI) | Satwa dilindungi penuh (*Penyu Sisik*) berstatus mutlak **No-Take / Wajib Lepas**. Sedangkan *Hiu Martil* berstatus **dibatasi ketat (CITES Appendix II) & dilarang pengeluarannya/ekspor dari RI** tanpa dokumen resmi SAJI/SIPJI—bagi nelayan tanpa izin khusus di game, menyimpan atau menjualnya ke pasar gelap tetap **ILEGAL**. |
| **6. Sampah Laut, Keselamatan & Keterlacakan** | **Perpres No. 83/2018** (Sampah Laut), **UU Pelayaran / Permen KP Keselamatan Awak Kapal**, serta **SHTI & VMS** | Dilarang membuang sampah plastik/limbah ke laut; kapal melaut wajib membawa perlengkapan keselamatan (*Lifejacket* & lampu navigasi malam); hasil tangkap legal wajib didaratkan di **TPI Resmi**, bukan dijual diam-diam ke kapal penadah (*transshipment* ilegal / *Dermaga Tikus*). |

---

## 2. Matriks Legalitas per Objek: Alat Penangkapan Ikan (14 Item)

Tabel ini menentukan apa yang membuat suatu alat **Sah** atau **Melanggar Hukum** saat digunakan di game:

| ID Alat | Nama Alat | Status Hukum | Dasar Hukum & Penjelasan | Kondisi yang Membuatnya Jadi ILEGAL di Game |
| :--- | :--- | :--- | :--- | :--- |
| `gear_rod_bamboo`, `gear_rod_fiber`, `gear_rod_carbon_pro`, `gear_handline_deep`, `gear_circle_hook_rig` | **Semua Jenis Joran & Pancing Ulur** | **LEGAL** | **Permen KP 18/2021:** Pancing ulur/joran adalah alat tangkap pasif & sangat selektif (*eco-friendly*). | Menjadi ilegal hanya jika hasil tangkapan berukuran *juvenile* / satwa dilindungi **tetap disimpan (*Keep*)**, bukan dilepas. |
| `gear_troll_line` | **Pancing Tonda (*Trolling*)** | **LEGAL (Terbatas Zona)** | Sah untuk ikan pelagis di perairan terbuka (*Open Sea* / Jalur II+). | Jika dipaksakan ditarik di area **Terumbu Karang dangkal** (risiko baling-baling & kail merusak karang). |
| `gear_bottom_longline` | **Rawai Dasar Selektif** | **LEGAL (Wajib Kuota)** | Diizinkan di *Open Sea* dengan jumlah mata kail terbatas. | Ilegal jika dipakai di zona *Coral Reef* dangkal (merusak terumbu) atau menyebabkan tangkapan melebihi kuota PIT. |
| `gear_gillnet_large` | **Jaring Insang Mata Lebar ($\ge 4\text{ inci}$)** | **LEGAL (Selektif Ukuran)** | Memenuhi syarat ukuran mata jaring (*mesh size*) Permen KP 18/2021 agar anakan ikan lolos. | Ilegal jika dioperasikan langsung menabrak titik karang hidup di Jalur IA. |
| `gear_bubu_fold` | **Bubu Lipat Ramah Karang** | **LEGAL** | Perangkap statis yang aman bagi terumbu karang dan menjaga tangkapan tetap hidup. | Menjadi pelanggaran jika pemain **menyimpan Kepiting/Rajungan/Lobster yang sedang bertelur atau di bawah ukuran karapas**. |
| `gear_liftnet_mini` | **Bagan Apung LED** | **LEGAL (Syarat Navigasi)** | Sah menggunakan lampu LED hemat daya untuk memikat cumi/pelagis kecil. | Pelanggaran navigasi jika beroperasi malam **tanpa memasang `dec_nav_lights` (Lampu Navigasi Kapal)**. |
| `gear_spear_trad` | **Panah / Tombak Tradisional** | **LEGAL** | Alat tradisional selektif tinggi (nelayan melihat target sebelum menembak). | Ilegal jika menembak satwa dilindungi (*Penyu/Napoleon/Pari Manta*). |
| `gear_net_fine_illegal` | **Jaring Mata Rapat (*Mini Trawl*)** | **ILEGAL** | **Pasal 85 UU 45/2009 & Permen KP 18/2021:** Melanggar ketentuan *mesh size* dan merusak stok anakan ikan (*juvenile*). Sesuai Pasal 100B UU Cipta Kerja, nelayan kecil dikenai sanksi administratif terlebih dahulu. | **Selalu Ilegal** di semua zona! Denda administratif Rp15.000 + `+2 Poin Pelanggaran` jika terdeteksi PSDKP. |
| `gear_cantrang_illegal` | **Cantrang / Pukat Hela Dasar** | **ILEGAL BERAT** | **Pasal 85 UU No. 45/2009 & Permen KP 18/2021:** Alat tangkap aktif dengan pemberat dasar yang mengeruk dan menghancurkan habitat bentik & terumbu karang (ancaman pidana maks 5 thn / denda Rp2M). | **Selalu Ilegal!** Denda Rp35.000 *(skala game)* + `+3 Poin Pelanggaran` (langsung menutup zona) + penyitaan seluruh palka. |
| `gear_bomb_potas_illegal` | **Bom Ikan & Potasium** | **PIDANA KEJAHATAN PERIKANAN** | **Pasal 84 ayat (1) jo. Pasal 8 UU No. 45/2009:** Menggunakan bahan peledak/kimia berbahaya yang memusnahkan seluruh organisme karang & ikan kecil (ancaman pidana maks 6–10 thn / denda Rp1,2M; tetap diproses pidana meski nelayan kecil). | **Pelanggaran Maksimal!** Suara ledakan memperbesar radius deteksi PSDKP 3x lipat. Tertangkap = Denda Rp60.000 *(skala game)* + penyitaan + pemicu kuat **Ending D**. |

> [!NOTE]
> **Catatan Skala Angka Sanksi:** Angka denda di dalam game (`Rp3.000 – Rp60.000`) merupakan **skala ekonomi permainan** agar seimbang dengan harga jual ikan (`Rp8.000 – Rp38.000`), sedangkan di narasi/dialog PSDKP tetap dicantumkan ancaman hukum asli UU Perikanan & UU Cipta Kerja.

---

## 3. Matriks Legalitas per Objek: Spesies Ikan & Satwa (18 Spesies)

Bagaimana sistem menentukan seekor ikan di **Meja Sortir 3D** berstatus **Legal** vs **Ilegal**?

### A. Ikan Konsumsi dengan Batas Ukuran Minimum (*Minimum Legal Size*)
Agar dapat berkembang biak minimal 1 kali sebelum dipanen (*reproductive sustainability*), ikan berikut **HANYA LEGAL** jika panjang totalnya memenuhi batas:
* `fish_kembung` (**Ikan Kembung**): Legal jika $\ge 20\text{ cm}$ (`< 20 cm` = *Undersized / Illegal to Keep*).
* `fish_belanak` (**Ikan Belanak**): Legal jika $\ge 20\text{ cm}$.
* `fish_ekor_kuning` (**Ikan Ekor Kuning**): Legal jika $\ge 22\text{ cm}$.
* `fish_bandeng` (**Bandeng Laut**): Legal jika $\ge 25\text{ cm}$.
* `fish_tongkol` (**Tongkol Komo**): Legal jika $\ge 28\text{ cm}$.
* `fish_kakap_merah` (**Kakap Merah**): Legal jika $\ge 30\text{ cm}$.
* `fish_kerapu_macan` (**Kerapu Macan**): Legal jika $\ge 30\text{ cm}$.
* `moll_cumi` (**Cumi-cumi**): Legal jika panjang mantel $\ge 18\text{ cm}$.
* `fish_tenggiri` (**Tenggiri**): Legal jika $\ge 40\text{ cm}$.
* `fish_tuna_sirip_kuning` (**Tuna Sirip Kuning**): Legal jika $\ge 50\text{ cm}$.

> [!NOTE]
> **Aturan Penting di Game:** Tertangkapnya ikan kecil secara *tidak sengaja* **bukanlah pelanggaran**! Yang membuat kegiatan menjadi **ilegal** adalah tindakan pemain memilih **KEEP (Simpan)** alih-alih **RELEASE (Lepas)** pada Meja Sortir 3D.

### B. Krustasea dengan Aturan Ganda: Ukuran + Status Bertelur (**Permen KP No. 16 Tahun 2022**)
Khusus 3 spesies berikut, di Meja Sortir 3D pemain harus memeriksa **2 syarat sekaligus** (ukuran karapas & ada/tidaknya telur di abdomen):
1. `crust_kepiting_bakau` (**Kepiting Bakau**): Legal jika lebar karapas $\ge 12\text{ cm}$ **DAN** `isBerried == false` (tidak bertelur).
2. `crust_rajungan` (**Rajungan**): Legal jika lebar karapas $\ge 10\text{ cm}$ **DAN** `isBerried == false`.
3. `crust_lobster_pasir` (**Lobster Pasir**): Legal jika panjang karapas $\ge 8\text{ cm}$ **DAN** `isBerried == false`.
* **Sanksi jika menyimpan indukan bertelur / *undersized*:** Denda Rp5.000/ekor + `+1 Poin Pelanggaran` + penyitaan di TPI.

### C. Satwa Dilindungi Penuh & Pembatasan Ketat CITES (**No-Take di Game**)
Menyimpan, mendaratkan, atau menjual spesies berikut ke pasar gelap adalah **pelanggaran berat**:
1. `fauna_penyu_sisik` (**Penyu Sisik** — *Tier 1*): **Dilindungi Penuh** (PP No. 7/1999, Permen LHK P.106/2018, & CITES Appendix I).
2. `fauna_hiu_martil` (**Hiu Martil** — *Tier 1*): **Dibatasi Ketat (CITES Appendix II) & Dilarang Pengeluaran/Ekspornya dari RI** (Permen KP No. 59/2014 jo. 34/2015, Permen KP No. 5/2018, & wajib izin SAJI/SIPJI pada Permen KP No. 61/2018). Bukan perlindungan penuh domestik, namun bagi nelayan kecil tanpa izin SAJI/SIPJI, menangkap/menjualnya ke pasar gelap adalah ilegal.
3. `fauna_dugong` (**Dugong / Duyung** — *Tier 2*): **Dilindungi Penuh** (PP No. 7/1999).
4. `fauna_pari_manta` (**Pari Manta** — *Tier 2*): **Dilindungi Penuh** (Kepmen KP No. 4/2014).
5. `fish_napoleon` (**Ikan Napoleon** — *Tier 2*): **Dilindungi Terbatas** (Kepmen KP No. 37/2013 & CITES Appendix II); nelayan kecil tanpa izin kuota khusus wajib melepasnya (*Release*).
* **Sanksi jika disimpan (*Keep*):** Denda Rp15.000/ekor *(skala game)* + `+2 Poin Pelanggaran` + lonjakan `suspicion +35`.

---

## 4. Matriks Legalitas: Operasional Kapal, Lingkungan, & Penjualan

Selain alat dan ikan, kegiatan melaut di Indonesia (dan dalam simulasi ini) juga diatur oleh kelengkapan kapal, pengelolaan limbah, dan jalur pendaratan ikan:

| Aspek Operasional | Item Terkait | Syarat Legal | Pelanggaran & Konsekuensi di Game |
| :--- | :--- | :--- | :--- |
| **Keselamatan Pelayaran** | `dec_lifejacket_kit` (Pelampung & P3K) | Wajib terpasang di kapal mulai Hari 3 (saat sistem inspeksi Syahbandar/PSDKP aktif). | Melaut tanpa Pelampung setelah diperingatkan $\rightarrow$ Teguran / Denda administrasi **Rp5.000** saat pemeriksaan dermaga. |
| **Navigasi Malam** | `dec_nav_lights` (Lampu Navigasi) & `upg_led_attractor` | Jika melaut di malam hari (setelah membuka *Night Fishing*), lampu navigasi wajib dinyalakan. | Mematikan lampu kapal saat melaut malam (*dark fleet* untuk menghindari patroli) $\rightarrow$ `+15% Suspicion` + Denda navigasi **Rp8.000** jika tersorot radar. |
| **Zonasi Mesin Kapal** | `upg_engine_efficient` / `upg_engine_bio_hybrid` | Melaut ke **Open Sea (Jalur II–III)** wajib menggunakan kapal bermesin memadai & berizin. | Terkunci secara sistem sampai mesin memadai (mencegah pelanggaran zona & bahaya keselamatan). |
| **Pencemaran Laut (SDG 14.1)** | `cons_meal_nasi`, `cons_isotonic`, `cons_lure_*`, `dec_dock_trash_art` | Bungkus bekal, botol plastik, dan sampah laut harus disimpan di kapal (`wrappersOnBoat`) dan dibuang ke **Dock Trash Bin**. | Membuang sampah/plastik ke laut (**Perpres 83/2018**): `+1 Map Trash`, penalti pemulihan populasi `-2/hari` jika sampah $\ge 3$, dan `+1 Poin Pelanggaran` jika terlihat patroli. |
| **Pendaratan & Penjualan Ikan** | **TPI Resmi** vs **Dermaga Tikus (Pasar Gelap)** + `upg_vms_transponder` | Semua hasil tangkapan wajib didaratkan & dicatat di **TPI Resmi** (*Port-State & Catch Documentation*). Untuk ekspor **Ekolabel**, wajib memasang `upg_vms_transponder`. | Menjual ke **Kapal Penadah / Dermaga Tikus** (*IUU Unreported Fishing*): tidak mendapat bonus Ekolabel, menaikkan `suspicion +20%`, dan menjadi bukti pidana pada **Hari 6–7**. |

---

## 5. Logika Validator Hukum untuk Unity C# (`FishingLawValidator.cs`)

Berikut adalah aturan evaluasi legalitas yang dapat langsung diimplementasikan ke C# Unity untuk menghindari sistem "Maha Tahu" (patroli berbasis radius di laut + inspeksi fisik di dermaga):

```csharp
public class LegalityCheckResult {
    public bool isLegal;
    public string violationCode;
    public string lawReference;
    public int fineAmount;
    public int violationPoints;
    public int suspicionGain;
}

// 1. Cek saat pemain menekan KEEP pada Meja Sortir 3D
public static LegalityCheckResult EvaluateCatchKeep(FishSpeciesData species, float sizeCm, bool isBerried, MapZoneData currentZone) {
    if (species.isProtected) {
        return new LegalityCheckResult {
            isLegal = false,
            violationCode = "PROTECTED_SPECIES",
            lawReference = "PP No. 7/1999 & Kepmen KP (Satwa Dilindungi / CITES II)",
            fineAmount = 15000,
            violationPoints = 2,
            suspicionGain = 35
        };
    }
    if (species.requiresNoEggCheck && isBerried) {
        return new LegalityCheckResult {
            isLegal = false,
            violationCode = "BERRIED_CRUSTACEAN",
            lawReference = "Permen KP No. 16/2022 (Larangan Tangkap Indukan Bertelur)",
            fineAmount = 5000,
            violationPoints = 1,
            suspicionGain = 15
        };
    }
    if (sizeCm < species.minLegalSizeCm) {
        return new LegalityCheckResult {
            isLegal = false,
            violationCode = "UNDERSIZED_FISH",
            lawReference = "Prinsip Ukuran Layak Tangkap KKP (Minimum Legal Size)",
            fineAmount = 3000,
            violationPoints = 1,
            suspicionGain = 10
        };
    }
    if (currentZone.dailyKeptFish >= currentZone.sustainableLimit) {
        return new LegalityCheckResult {
            isLegal = false, // Melampaui kuota PIT harian
            violationCode = "OVERFISHING_QUOTA",
            lawReference = "PP No. 11/2023 tentang Penangkapan Ikan Terukur (PIT)",
            fineAmount = 0, // Dampak utamanya ke populasi & 1 poin pelanggaran
            violationPoints = 1,
            suspicionGain = 10
        };
    }
    return new LegalityCheckResult { isLegal = true };
}

// 2. Cek deteksi di Laut (Berbasis Jarak Patroli PSDKP, bukan Maha Tahu!)
public static bool IsDetectedAtSea(Vector3 playerPos, Vector3 patrolPos, float baseRadarRadius, bool isBombUsed, bool hasStealthPaint) {
    float effectiveRadius = baseRadarRadius;
    if (isBombUsed) effectiveRadius *= 3.0f;       // Suara ledakan terdengar sangat jauh!
    if (hasStealthPaint) effectiveRadius *= 0.80f; // Cat Abu Malam mengurangi jarak visual 20%
    return Vector3.Distance(playerPos, patrolPos) <= effectiveRadius;
}
```
