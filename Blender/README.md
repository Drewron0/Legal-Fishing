# File aset Blender (boleh diedit manual)

File `.blend` di folder ini adalah sumber model 3D game. Buka di Blender, ubah, simpan, lalu ekspor ke Unity.
Gunakan Edit Mode untuk mesh dan Action Editor untuk klip animasi.

| File | Isi |
|---|---|
| `Boat_KMHarapanII.blend` | kapal pemain (KM Harapan II) |
| `Patrol_And_Trawler_Boats.blend` | perahu nelayan jaring dan pancing |
| `PatrolBoat_PSDKP.blend` | kapal patroli PSDKP |
| `Trawler_Pukat.blend` | kapal pukat |
| `Boat_Penadah.blend` | kapal penadah |
| `Dock_Buildings_Props.blend` | dermaga, pantai, TPI, toko, penginapan, SPBUN, palem, bakau, meja sortir, papan KKP |
| `Fish_Species_Pack.blend` | 19 ikan dan satwa laut |
| `Environment_Corals_Trash.blend` | karang, rumput laut, batu, sampah, pelampung, jaring hantu, bioreeftek |
| `Characters_NPC.blend` | 5 NPC cerita |
| `Fishing_Gear_Props.blend` | alat tangkap dan properti kecil |
| `Bubu_Lipat.blend` | model bubu buatan teammate (versi game ada di `Fishing_Gear_Props.blend`) |
| `DermagaLestari_Assets.blend` | arsip susunan aset awal |
| `Ikon_Toko.blend` | 29 ikon toko, satu scene untuk setiap ikon |
| `Cerita_Adegan.blend` | bidikan kamera cerita (bukan model); petunjuk ada di teks `BACA_DULU` di dalamnya |

## Ikon toko

Buka `Ikon_Toko.blend`, pilih scene `item_*` di kanan atas, lalu edit objek atau material. Tekan F12 untuk merender. Simpan PNG transparan lewat Image > Save As, sesuaikan bingkai dengan ikon sebelumnya di editor gambar, lalu ganti PNG bernama sama di `My project (1)/Assets/Resources/UI/Icons/`.

## Bidikan kamera cerita (`Cerita_Adegan.blend`)
Kamera `Shot_*` di file ini dipakai game saat dialog cerita. Ubah posisi atau keyframe-nya, jalankan teks
`Ekspor_ke_Unity` (hasilnya `Assets/Resources/Story/StoryShots.json`), lalu commit `.blend` dan JSON bersama-sama.
Nama kamera: `Shot_<tokoh>`, `Shot_radio`, `Shot_narator`, atau `Shot_<nodeId>_<baris>` (baris pertama = 0).
Model dan dermaga di dalamnya hanya acuan (di-link dari file lain), jangan diedit di sana.

## Adegan diperagakan (`Cerita_Adegan.blend`)
Ending, penyu, hiu martil, dan klimaks Hari 6 diperagakan di dunia 3D. Tiap adegan adalah Blender Scene bernama
`Adegan_<id>` (pilih di kanan atas jendela Blender). Tekan Spasi untuk memutarnya di viewport.

- Gerak kamera, tokoh (`Peran_<nama>`), dan lampu (`Lampu_*`) adalah keyframe biasa.
- Marker timeline: `gerak <peran> <klip>`, `efek <peran> <VfxType>`, `suara <SfxType>`; marker kamera memindah bidikan.
- Properti Scene: `lokasi`, `jam`, `cuaca`, `suasana`, `sembunyikan`, `ombak`. Perahu di adegan tidak ikut naik turun,
  jadi kalau ada perahu dekat kamera isi `ombak` kecil (laut lepas 0.25, terumbu 0.5) supaya air tidak menembus geladak.
- Nama adegan menentukan kapan diputar: `<nodeId>` = sebelum dialognya, nama flag pilihan = sesudah pilihan itu,
  `ENDING_A`..`ENDING_D` = sebelum kartu hasil. Akhiran `_2`, `_3` = lanjutan di tempat lain.

Setelah mengubah: jalankan `Ekspor_ke_Unity`, lalu di Unity menu `Dermaga Lestari/QA/Cek Tembus Adegan Cerita`
(laporan di `My project (1)/Captures/cek_tembus_adegan.txt`), dan commit `.blend` beserta JSON `Resources/Story/Adegan/`.

## Gerak pembicara (`Cerita_Adegan.blend`)
Gerak tubuh pembicara dipilih di sini juga, di Object Properties > Custom Properties kamera `Shot_<tokoh>`:
- `gerak` = klip yang biasa dimainkan tokoh itu.
- `gerak_<nodeId>_<baris>` = klip khusus untuk satu baris dialog (tambah properti bertipe String bila belum ada).

Isi nilainya dengan nama klip di bawah, lalu jalankan `Ekspor_ke_Unity`. Nama yang salah membuat tokoh diam saja
(muncul peringatan di Console Unity dan tes EditMode `StoryShotTests` gagal).

## Gerak tubuh tokoh (`Characters_NPC.blend`)
Kelima tokoh punya tulang (`NPC<Nama>_Rig`, nama tulang sama semua). Klip gerak adalah Action biasa:
`diam` (berulang), `bicara1`, `bicara2`, `tunjuk`, `sodorkan`, `serahkan`, `silang`, `angguk`, `geleng`, `cemas`,
`lambai`.

1. Pilih rig tokoh, buka Dope Sheet > Action Editor, pilih Action-nya, ubah pose dan keyframe.
2. Action dipakai bersama oleh kelima tokoh. Kalau satu tokoh butuh versi sendiri, gandakan Action lalu beri nama
   `<klip>.<tokoh>` (misalnya `silang.darma`; tokoh = `raka`, `sabar`, `larasati`, `darma`, `sari`).
3. Mulai dan akhiri setiap klip dengan pose berdiri santai supaya peralihannya mulus.
4. Jalankan `Ekspor_ke_Unity`, commit `.blend` dan FBX bersama-sama.

Sesudah mengubah klip, cek tangan tidak menembus badan (hanya membaca, tidak menyimpan):
```
blender -b Blender/Characters_NPC.blend --python Tools/Blender/cek_tembus.py
```

Klip baru: buat Action baru (aktifkan Fake User), beri nama, ekspor, lalu tulis nama itu di properti `gerak`.

## Kapal patroli, pukat, dan penadah

Ketiga kapal ini masing-masing berada di titik asal file sendiri. Pilih mesh, tekan Tab untuk Edit Mode, ubah bentuknya, lalu simpan dengan Ctrl+S.
Untuk memperbarui model game, pilih **File > Export > FBX** dan simpan dengan nama yang sama di `My project (1)/Assets/Models/`. Pada panel ekspor, pilih **Apply Scalings = FBX All**, **Forward = -Z**, **Up = Y**, aktifkan **Apply Transform**, pilih **Geometry > Smoothing = Face**, nonaktifkan **Animation**, dan gunakan **Path Mode = Strip Path**. Commit FBX bersama file Blender. Ekspor ini dapat dilakukan dari menu standar Blender.

## Cara edit file grup
1. Buka file grupnya. Setiap aset ada di collection sendiri bernama `DL_<aset>` (lihat Outliner), berjajar dari titik 0.
2. Edit seperlunya: bentuk, detail, UV, material yang sudah ada. Simpan (Ctrl+S).
3. Ekspor ke Unity: buka tab **Scripting**, pilih teks **Ekspor_ke_Unity** di editor teks, tekan **Run Script** (Alt+P).
   - Ada objek yang dipilih: hanya aset yang berisi objek itu yang diekspor.
   - Tidak ada yang dipilih: semua aset di file diekspor.
   File FBX langsung ditulis ke `My project (1)/Assets/Models/`. Kembali ke Unity, tunggu impor selesai.
4. Commit file `.blend` dan FBX yang berubah bersama-sama.

## Aturan supaya game tidak rusak
- Satuan meter. Depan aset menghadap **-Y**, atas **+Z**, tinggi 0 = permukaan air atau tanah.
- **Jangan ganti nama objek.** Game mencari bagian tertentu lewat namanya (misalnya `Kakap_Tail`, penanda posisi di kapal).
  Daftarnya ada di `Docs/technical/asset-contract.md`. Menambah objek baru boleh, di dalam collection asetnya.
- Jangan geser seluruh aset dari tempatnya di file. Geser bagian-bagiannya saja. Posisi aset di file dicatat di properti
  collection `dl_offset` dan dikurangi saat ekspor.
- Material baru boleh, tapi namanya diawali `M_`; Unity memakai material bawaan FBX untuk nama yang belum dikenal.
- Tekstur disambungkan ke `My project (1)/Assets/Models/Textures/` (jalur relatif), jadi buka file dari dalam folder repo ini.
