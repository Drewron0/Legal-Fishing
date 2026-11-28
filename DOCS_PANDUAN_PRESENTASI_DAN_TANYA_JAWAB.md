# Panduan Presentasi Demo & Bank Tanya-Jawab Penguji: **DERMAGA LESTARI 3D**

Dokumen ini disiapkan khusus untuk mengunci bobot **40% nilai non-kode** pada rubrik [20261-CG-Penilaian ALP.pdf](file:///c:/Users/ASUS/Documents/Coding/Game/Legal_Fishing/20261-CG-Penilaian%20ALP.pdf):
* **Understanding of the Process (30%):** Kemampuan menjelaskan proses pembuatan aset 3D, arsitektur sistem, dan menunjukkan bukti nyata (`.blend`, tekstur PBR, kode, & Git history).
* **Quality of Presentation (10%):** Demo terstruktur, lancar, dan jelas menyoroti seluruh fitur unggulan.

---

## 1. Persiapan Sebelum Presentasi (Checklist 2 Menit)
1. Buka **2 jendela** siap tampil (*Alt+Tab*):
   * **Jendela 1:** **Unity Editor** (buka `DockScene`, siap tekan Play).
   * **Jendela 2:** **Blender** (buka salah satu file `.blend` di `Blender/`, mis. `Boat_KMHarapanII.blend` atau `Fish_Species_Pack.blend`) + **VS Code / Explorer** menunjukkan folder `Tools/Blender/dl_assets.py` & `Assets/Scripts/`.
2. Pastikan suara speaker menyala (agar **SfxLibrary** prosedural: suara ombak, reel, koin, alarm, & ledakan bom ikan terdengar penguji!).
3. Siapkan 1 *save game* atau mulai langsung dari **Hari 1** untuk demo cepat.

---

## 2. Skenario Demo Terstruktur (Durasi 4–5 Menit)

### Menit 0:00 – 0:50 | Bukti Proses Pemodelan 3D & Arsitektur (30%)
* **Aksi:** Tunjukkan sebentar file `.blend` di folder `Blender/` (kapal `KM HARAPAN II`, 5 NPC, 13 model ikan/fauna dengan sirip terpisah untuk animasi, serta 47 tekstur PBR *Albedo + Normal Map*).
* **Narasi:** *"Seluruh 41 aset 3D kami bukan primitif dasar, melainkan model stylized low-poly yang dibangun terstruktur lewat pipeline Python Blender (`dl_assets.py`) dan diekspor ke Unity 6 URP lengkap dengan shader air Gerstner gelombang real-time dan sistem day-night lighting."*

### Menit 0:50 – 1:45 | Pembukaan Cerita & Ekonomi Dermaga (`DockScene`)
* **Aksi:** Masuk Play Mode $\rightarrow$ Klik **Mulai Permainan Baru** $\rightarrow$ tunjukkan dialog pembuka **Pak Haji Sabar**, **Inspektur Larasati (PSDKP)**, dan **Mbak Sari** $\rightarrow$ klik langsung bangunan 3D **TPI (hijau)**, **Toko (biru)**, atau **SPBUN**.
* **Narasi:** *"Berbeda dari kuis penyuluhan yang kaku, game ini adalah simulator dilema bertahan hidup 7 hari. Pemain harus membayar biaya hidup harian Rp15.000 dan BBM, sehingga tawaran pasar gelap dari Juragan Darma terasa menggoda secara realistis."*

### Menit 1:45 – 3:10 | Gameplay Inti: Habitat Ikan 3D, Minigame, & Meja Sortir 3D
* **Aksi:** Klik kapal **`KM HARAPAN II`** $\rightarrow$ berangkat ke **Terumbu Karang (`CoralReefScene`)**.
  1. Kemudikan kapal dengan **WASD** mendekati gerombolan ikan yang berenang nyata di bawah air jernih (*Kembung*, *Kakap*, *Kerapu*, *Penyu Sisik*).
  2. Tekan **Lempar Alat** $\rightarrow$ mainkan minigame **Spasi** (tunjukkan *PullStyle* berbeda & tombol **Potong Tali**).
  3. Di **Meja Sortir 3D** dengan penggaris kayu sentimeter:
     * Jika dapat ikan kecil (`Too Small`) atau **Penyu Sisik**, tekan **RELEASE** $\rightarrow$ tunjukkan kenaikan Reputasi.
     * Jika dapat bekal **Nasi Bungkus**, tunjukkan pilihan **Simpan di Kapal** lalu buang ke Tong Sampah Dermaga vs dampak membuang sampah ke laut.

### Menit 3:10 – 4:10 | Konflik Hukum Non-"Maha Tahu" & Visualisasi Ekosistem
* **Aksi:** Tunjukkan **Kapal Patroli PSDKP** berpatroli dengan cincin radar deteksi nyata di permukaan air, serta jelaskan insiden **Hari 3** (ledakan bom ikan kapal pukat tanpa identitas & Penyu Sisik) dan **Hari 5** (dilema radio **Hiu Martil** di `OpenSeaScene`).
* **Narasi:** *"Pengawasan di laut tidak bersifat 'maha tahu'—pelanggaran di laut terdeteksi berdasarkan jarak radar patroli (radius 3x lebih jauh jika memakai bom ikan), sementara inspeksi TPI mengecek fisik isi palka & kelengkapan Pelampung Keselamatan. Namun secara ekologi, karang 3D tetap memutih (coral bleaching) dan lumba-lumba menghilang jika ekosistem turun."*

### Menit 4:10 – 4:45 | Penutup: Resolusi & Dampak SDG 14
* **Aksi:** Tunjukkan **Buku Saku KKP & Fishdex** serta **4 Ending** (*Nakhoda Teluk Lestari* dengan Ekolabel $+25\%$ & Subsidi BBM $-30\%$, *Bangkit dari Garis Batas*, *Laut yang Bisu* akibat *coral bleaching*, dan *Besi Berkarat di Dermaga*).

---

## 3. Bank Tanya-Jawab Penguji (*Q&A Cheat-Sheet*)

| Pertanyaan Penguji | Jawaban Kunci yang Tepat & Teknis |
| :--- | :--- |
| **"Dari mana membuktikan 3D-nya dibuat sendiri, bukan download?"** | Tunjukkan folder `Blender/` (7 file `.blend` terpisah per grup aset) dan `Tools/Blender/dl_assets.py` + `dl_lib.py` yang menghasilkan 41 FBX & 47 tekstur PBR (*albedo + normal map*). Setiap ekor ikan dipisah objek sirip/ekornya (`*_Tail`, `Penyu_FlipperFL/FR/BL/BR`) agar bisa dianimasikan prosedural oleh `FishSwimmer.cs`. |
| **"Bagaimana cara air laut, ombak, dan karang memutih bekerja secara teknis?"** | Air menggunakan custom URP shader `DL_Water.shader` dengan 4 gelombang Gerstner yang disinkronkan dengan sampler C# `WaterSurface.SampleHeight()` untuk menggerakkan `WaveFloater` pada perahu dan pelampung. `ReefHealthVisual.cs` meng-clone material karang (`M_Coral*`) saat runtime agar aset asli tidak rusak, lalu melakukan *lerp* ke warna putih kusam (*bleaching*), mengeruhkan warna air, menurunkan kepadatan `FishSchool`, dan menyembunyikan lumba-lumba jika kesehatan ekosistem `< 75%`. |
| **"Apa dasar hukum Indonesia yang dipakai di game ini?"** | 1. **PP No. 11/2023 (PIT):** Kuota tangkap harian per zona (`5` di Karang, `3` di Laut Lepas).<br>2. **UU No. 45/2009 Pasal 84 jo. Pasal 8:** Pidana bahan peledak/bom ikan & racun.<br>3. **UU No. 45/2009 Pasal 85 & Permen KP 18/2021:** Larangan alat tangkap merusak (jaring mata rapat/pukat) & pembagian jalur tangkap.<br>4. **Pasal 100B UU Cipta Kerja:** Sanksi administratif didahulukan untuk pelanggaran tertentu nelayan kecil.<br>5. **PP 7/1999 & Permen LHK P.106/2018:** Perlindungan penuh *Penyu Sisik* & *Pari Manta* (Kepmen KP 4/2014).<br>6. **CITES Appendix II & Permen KP 5/2018:** Pembatasan ketat & larangan ekspor *Hiu Martil* tanpa izin SAJI/SIPJI.<br>7. **Perpres 83/2018:** Penanganan sampah plastik laut. |
| **"Kenapa ikan-ikan punya tarikan berbeda dan tidak di-generate di akhir?"** | Menggunakan pola *Pre-Roll* di `FishingMinigameLogic.cs`: spesies dan ukuran ditentukan saat umpan disambar berdasarkan habitat `FishSchool` terdekat, lalu mengubah kecepatan/pola jarum minigame (`PullStyle`: *Steady, Darting, HeavyBottom, ThrashingGiant, SlowSteadyProtected*). Ini memberi *skill expression* sehingga pemain berpengalaman bisa memutus tali (*Cut Line*) lebih awal jika merasakan tarikan satwa dilindungi. |
| **"Bagaimana menjaga performa agar tidak lag di Unity?"** | Mesh air radial (`<= 16k verts`), objek statis dermaga digabung (`DLStaticCombiner` & static batching), ikan berenang digerakkan dengan *transform math* ringan tanpa `Animator` maupun alokasi memori per-frame (zero GC), dan partikel `VfxLibrary` + suara `SfxLibrary` menggunakan sistem *object pooling* & sintesis clip satu kali di `Awake()`. |
