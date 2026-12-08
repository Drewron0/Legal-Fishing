# Panduan Kolaborasi Tim & Berbagi Proyek Ringan: **DERMAGA LESTARI 3D**

Dokumen ini menjelaskan cara agar seluruh anggota tim bisa mendapatkan **semua aset penting** (proyek Unity, model `.blend` Blender, tekstur PBR, skrip, dan dokumentasi) **tanpa ikut mengunduh file cache raksasa (~1,04 GB)** yang tidak diperlukan.

---

## 1. Kenapa Ukuran Proyek Terlihat Besar, dan Apa yang Sebenarnya Penting?

Berdasarkan pengecekan langsung di proyek:
* **Total di disk saat ini:** ~1.07 GB
  * `Legal Fishing/Library/` = **~1,04 GB** *(Hanya cache lokal Unity — TIDAK PERLU dibagi/di-upload!)*
  * `Legal Fishing/Temp/` + `Logs/` = **~5,8 MB** *(File sementara)*
* **Total file penting yang benar-benar dibutuhkan tim:** hanya **~46 MB**!
  * `Legal Fishing/Assets/` (`Models/`, `Textures/`, `Scenes/`, `Scripts/`, `Settings/`): **~27,6 MB**
  * `Legal Fishing/ProjectSettings/` & `Packages/`: **~0,07 MB**
  * `Blender/` (file mentah `.blend`): **~15,6 MB** *(di luar `.blend1` backup)*
  * `Tools/` + `Docs/` (termasuk dokumen desain): **~0,7 MB**

File cache (`Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.blend1`, `__pycache__/`) **sudah diblokir otomatis oleh `.gitignore`**, sehingga saat kamu push ke GitHub, ukuran repo yang di-download temanmu tetap ringan (~46 MB).

---

## 2. Cara A: Berbagi Lewat GitHub + Git LFS *(Paling Disarankan)*

Karena proyek ini berisi file biner (`.fbx`, `.blend`, `.png`, `.pdf`), repositori sudah dikonfigurasi menggunakan **Git LFS** (`.gitattributes`).

### Langkah untuk Pemilik Repo (Kamu) — Saat Siap Push:
1. Pastikan seluruh anggota tim diundang sebagai *Collaborator* di repo GitHub `Drewron0/Legal-Fishing` (atau ubah repo menjadi *Private* + tambah kolaborator).
2. Jika ingin push ke GitHub setelah sesi pengerjaan selesai:
   ```powershell
   git push -u origin main
   ```

### Langkah Wajib untuk Teman Tim (Saat Pertama Kali Download):
1. **Install Git + Git LFS** (Git for Windows sudah membawa `git lfs`; pastikan aktif dengan menjalankan perintah ini **sebelum** clone):
   ```powershell
   git lfs install
   ```
2. **Clone repositori:**
   ```powershell
   git clone https://github.com/Drewron0/Legal-Fishing.git
   ```
   > *(Jika temanmu terlanjur `git clone` tanpa `git lfs install` dan file `.fbx`/`.blend`/`.png` terlihat rusak/cuma 1 KB, suruh jalankan `git lfs install` lalu `git lfs pull` di dalam folder hasil clone.)*
3. **Buka di Unity Hub:**
   * Gunakan versi Unity yang sama: **`6000.6.7f1` (Unity 6)**.
   * Klik **Add $\rightarrow$ Add project from disk** $\rightarrow$ pilih folder **`Legal Fishing`** (bukan folder induknya).
   * Saat pertama dibuka, Unity akan membangun folder `Library/` secara otomatis di PC temanmu (tunggu 2–5 menit).
   * Nama folder dan nama produk adalah `Legal Fishing`. Proyek Unity Cloud masih memakai nama lamanya. Unity dapat mengisi kembali `projectName` di ProjectSettings saat tersambung ke Cloud.
   * Jika entri lama di Hub menampilkan lokasi yang hilang setelah `git pull`, gunakan **Add project from disk** dan pilih `Legal Fishing/` di dalam repositori. Folder yang benar berisi `Assets/`, `Packages/`, dan `ProjectSettings/`.
4. **Buka Aset Blender:**
   * Semua file mentah ada di folder `Blender/` (bukan di dalam Unity), agar tidak bentrok dengan *auto-import* Unity.

---

## 3. Cara B: Kirim Cepat Lewat ZIP Ringan (~45 MB) Tanpa Git

Jika ada anggota tim yang belum terbiasa memakai Git dan butuh paket file bersih untuk Google Drive / Discord, jalankan skrip berikut di PowerShell dari folder root `Legal_Fishing`:

```powershell
powershell -ExecutionPolicy Bypass -File .\Tools\Export_Clean_Share_Zip.ps1
```

Skrip ini otomatis mengemas **hanya file penting** (`Legal Fishing/Assets`, `ProjectSettings`, `Packages`, `Blender/*.blend`, `Tools`, `Docs`, dan semua `*.md`/`*.html`/`*.pdf`) ke satu file `.zip` ringan (**tanpa `Library/`, `Temp/`, `Logs/`, `.git/`, atau `*.blend1`**).

---

## 4. Aturan Kerja Tim Anti-Konflik

1. **Selalu Commit `.meta` Bersamaan dengan Asetnya:** Di Unity, setiap file/folder di `Assets/` punya pasangan `.meta` (menyimpan GUID referensi prefab/material/script). Jangan hapus atau pisahkan file `.meta`.
2. **Jangan Edit File `.unity` Scene yang Sama Secara Bersamaan:** File scene (`DockScene.unity`, `ReefScene.unity`, `OpenSeaScene.unity`) susah di-merge jika diedit 2 orang serentak. Gunakan pembagian:
   * 1 orang / sesi mengedit Scene atau Prefab.
   * Orang lain mengedit file `.cs` terpisah atau file `.blend` terpisah di `Blender/`.
3. **Selalu `git pull` Sebelum Mulai & `Ctrl + S` di Unity Sebelum Commit:** Unity terkadang menyimpan perubahan scene/prefab di memori sampai kamu menekan `Ctrl + S`.
4. **Aset Serialization Sudah Aman:** `ProjectSettings/EditorSettings.asset` sudah disetel ke **`Force Text`** (`m_SerializationMode: 2`) sehingga perubahan Unity tersimpan sebagai YAML teks yang rapi untuk Git.
5. **Aturan Pesan Commit:**
   * **Tanpa awalan** seperti `feat:`, `fix:`, `chore:`, `docs:`. Langsung tulis apa yang berubah.
   * **Satu kalimat singkat** (± 50 karakter), bahasa bebas (Indonesia/Inggris), tanpa titik di akhir.
     Contoh: `Bubu lipat pakai model dari teammate`, `Collider bubu disesuaikan ukuran baru`, `Perbaiki harga BBM hari ke-4`.
   * **Commit kecil-kecil:** satu commit = satu perubahan yang utuh (satu aset, satu fitur, satu perbaikan, satu update dokumen).
     Jangan menumpuk banyak pekerjaan jadi satu commit besar. Aset + `.meta`-nya tetap satu commit.
