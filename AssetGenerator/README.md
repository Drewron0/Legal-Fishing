# AssetGenerator - kode pembuat aset (jalan hanya bila diminta)

Sumber untuk penyuntingan sekarang adalah [file Blender](../Blender/README.md) dan [master musik MP4](../Audio/README.md). Skrip pembuat model dan musik di sini adalah resep awal.

Folder ini di luar proyek Unity. Tidak ada yang menjalankannya otomatis: Unity tidak, build tidak, membuka Blender juga tidak.

| Folder | Membuat | Cara jalan |
|---|---|---|
| `Blender/` | model 3D, tekstur, file `.blend` yang bisa diedit di `../Blender/` | di Blender: `dl_assets.run([...])`, lihat `Docs/02_ASSET_PIPELINE.md` |
| `Blender/ekspor_ke_unity.py` | FBX dari file `.blend` yang diedit manual (juga tersimpan di setiap file sebagai teks `Ekspor_ke_Unity`) | lihat `../Blender/README.md` |
| `UI/` | ikon, panel, gambar minigame di `Assets/Resources/UI` | `python AssetGenerator/UI/generate_ui_3d.py` |
| `Audio/` | musik latar di `Assets/Resources/Audio` | `python AssetGenerator/Audio/generate_bgm.py` |

Mengedit model: pakai file di `../Blender/`, bukan kode ini. Menjalankan generator Blender untuk sebuah aset mengganti
file `.blend` grupnya (salinan lama ke `Blender/_cadangan/`).
