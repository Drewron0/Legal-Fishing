# Penyuntingan aset Blender, gambar, dan musik

| Aset | Sumber yang diedit | Hasil untuk Unity |
|---|---|---|
| Model, rig, dan klip NPC | File grup atau kapal di `Blender/` | FBX di `Legal Fishing/Assets/Models/` |
| Kamera dan adegan cerita | `Blender/Cerita_Adegan.blend` | `Resources/Story/StoryShots.json` dan `Resources/Story/Cutscenes/` |
| Ikon toko | Scene per ikon dalam `Blender/Ikon_Toko.blend` | PNG di `Resources/UI/Icons/` |
| Tekstur dan gambar UI | PNG di `Assets/Models/Textures/` dan `Assets/Resources/UI/`, ikon datar di `UI/FlatIcons/` | PNG dengan nama dan ukuran yang sama |
| Musik latar | MP4 lossless di `Audio/` | WAV di `Resources/Audio/` |

Jalur `Assets/` berada di dalam proyek Unity. Jalur `Resources/` berada di bawah `Assets/`. Pengaturan material bersama ada di `Assets/Models/materials_manifest.json`.

## Model dan animasi

Ikuti [panduan per file Blender](../../Blender/README.md) untuk memilih model, menyunting mesh atau keyframe, dan mengekspor hasilnya. Pada file grup, properti collection `dl_fbx` menentukan nama FBX dan `dl_offset` menjaga titik asal saat ekspor. Pertahankan nama penanda yang dipakai gameplay sesuai [kontrak aset](asset-contract.md). Simpan file sumber bersama hasil ekspor dan pertahankan file Unity `.meta` saat mengganti aset.

Sebagian mesh, tekstur, dan musik awal dibuat secara prosedural. Data untuk pengeditan berikutnya tersimpan di file Blender, PNG, dan audio. Sumber bubu dari anggota tim ada di `Blender/Bubu_Lipat.blend`. Kredit sumber badan NPC ada di [Blender/Base_NPC/CREDITS.md](../../Blender/Base_NPC/CREDITS.md).

## Musik

Buka salah satu dari dua master MP4 di editor audio, lalu ekspor loop sebagai WAV mengikuti [panduan musik](../../Audio/README.md).
