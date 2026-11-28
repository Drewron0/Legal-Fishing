# Dermaga Lestari 3D — *Sustainable Fishing & Maritime Dilemma Simulation*

Game simulasi 3D bertema **SDG 14 (*Life Below Water* — Target 14.1, 14.4, & 14.b)** dan **Hukum Perikanan Indonesia (*Legal Fishing*)** yang dibangun dengan **Blender** (aset 3D *low-poly stylized* + tekstur PBR) dan **Unity 3D (URP)**.

---

## Konsep Utama
Berbeda dari kuis penyuluhan biasa, **Dermaga Lestari 3D** adalah *Simulator Dilema Bertahan Hidup & Ekologi* selama **7 Hari**:
* Pemain berperan sebagai **Raka**, nelayan muda pemilik kapal **`KM HARAPAN II`**, yang harus menanggung biaya operasional & nafkah harian di tengah fluktuasi harga BBM.
* **Hukum Non-"Maha Tahu":** Pelanggaran di laut (jaring mata rapat, bom ikan, buang sampah) dideteksi berdasarkan **radius radar Kapal Patroli PSDKP 3D** dan inspeksi fisik palka di TPI—namun setiap pelanggaran tetap menghancurkan stok populasi dan memicu *coral bleaching* 3D.
* **Kepatuhan Jangka Panjang:** Mematuhi ukuran layak tangkap, kuota **Penangkapan Ikan Terukur (PIT)**, pelepasan satwa dilindungi/CITES (*Penyu Sisik* & *Hiu Martil*), serta kebersihan laut membuka **Subsidi BBM (-30%)** dan **Sertifikat Ekolabel (+25% harga TPI)**.

---

## Mulai dari sini
**[Docs/00_PROJECT_BRIEF.md](Docs/00_PROJECT_BRIEF.md)** — ringkasan seluruh proyek dalam satu halaman (desain, angka, hukum, cerita, ending, arsitektur, cara kolaborasi & menjalankan). Indeks lengkap: [Docs/INDEX.md](Docs/INDEX.md).

## Dokumentasi Desain (*Single Source of Truth*)
1. **[MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md](MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md)** — Dokumen induk, *Core Loop*, Tabel Angka Resmi, pembagian *Scope Tier 1 vs Tier 2*, dan kontrak kerja.
2. **[DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md](DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md)** — Alur cerita 4 babak (Hari 1–7), 4 NPC, skenario bercabang, 4 Ending, & naskah demo presentasi.
3. **[DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md](DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md)** — Katalog item, spesies, peralatan tangkap, upgrade kapal, & dekorasi 3D.
4. **[DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md](DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md)** — Pemetaan regulasi perikanan Indonesia (UU 45/2009 Pasal 84 & 85, Pasal 100B UU Cipta Kerja, PP 11/2023 PIT, Permen KP 18/2021, PP 7/1999, CITES II / Permen KP 5/2018, Perpres 83/2018).

---

## Struktur Direktori
```text
Legal_Fishing/
├── MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md              # Dokumen Induk & Angka Resmi
├── DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md        # Narasi 7 Hari & Skenario Bercabang
├── DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md   # Katalog Objek & Mekanik
├── DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md        # Matriks Hukum Legal vs Ilegal
├── dermaga_lestari_revised.html                       # Prototipe Web Three.js Awal
├── 20261-CG-Penilaian ALP.pdf                         # Rubrik Penilaian (Target 85-100)
├── Blender/                                           # File mentah .blend
├── Tools/
│   ├── Blender/                                       # Script generator aset (dl_assets.py, dl_lib.py)
│   ├── UnityDraft/                                    # Arsip draf C# awal (di luar Assets/)
│   └── UnityStaging/                                  # Arsip staging (sudah dipindah ke Assets/, tidak dipakai)
└── My project (1)/                                    # Proyek Unity 3D (URP)
    └── Assets/
        ├── Models/                                    # 46 FBX + Textures/ PBR (hasil generator Blender)
        ├── Scripts/                                   # World/ + Editor/ (Claude), Core/Fishing/LawAndEco/Narrative/UI/WorldBridge (Antigravity)
        ├── Resources/                                 # StoryData.json, LawReferenceData.json, SpeciesPrefabRegistry
        └── Scenes/                                    # DockScene, CoralReefScene, OpenSeaScene
```

---

## Pembagian Produksi
* **Aset 3D, Tekstur PBR, Scene Unity, Air, Lighting URP, & `ASSET_CONTRACT.md`:** Claude Code (`Blender` + `Unity`)
* **Arsitektur Sistem C#, Cerita Bercabang, Validator Hukum, & UI:** Antigravity (`Tools/UnityStaging/` $\rightarrow$ `My project (1)/Assets/`)
