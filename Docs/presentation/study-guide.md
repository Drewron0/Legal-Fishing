# Panduan belajar untuk tanya jawab dosen: Legal Fishing

Dicocokkan dengan kode pada 2026-12-07. Kalau dokumen lain berbeda angka, yang benar adalah kode
(`GameConfig.cs`, `GameDatabase.cs`).

## 0. Cara pakai

Untuk latihan demo, buka `Legal Fishing/` di Unity Hub dengan Unity `6000.6.7f1`, lalu buka `Assets/Scenes/DockScene.unity`. File model ada di folder `Blender/` di sebelah proyek Unity. Data 18 adegan hasil ekspor berada di `Legal Fishing/Assets/Resources/Story/Cutscenes/`.

Rubrik GAME (`../references/20261-CG-ALP-assessment.pdf`):

| Aspek | Bobot | Bagian yang dipelajari |
|---|---|---|
| Understanding of process (jawaban detail dan bisa menunjukkan bukti) | 30% | 2, 3, 4, 5, 6, 10, 12 |
| Complexity dan quality | 30% | 3, 5, 6 |
| Story | 20% | 6.7 |
| SDG: masalah dan pesan | 10% | 1, 8 |
| Presentation | 10% | 1, 11 |

Saran bagi tugas tiga orang. Semua wajib hafal bagian 1, 2, 7, dan 11.

| Orang | Pegang | Bagian |
|---|---|---|
| A | Blender dan alur impor ke Unity | 3, 4 |
| B | Grafika di Unity (air, cahaya, performa) | 5, 9 |
| C | Gameplay, cerita, hukum | 6, 8 |

Membaca saja tidak cukup. Kerjakan latihan di bagian 12 sampai bisa tanpa melihat dokumen.

## 1. Jawaban 60 detik

> Legal Fishing adalah simulator nelayan 7 hari di Teluk Lestari, bertema SDG 14 (Life Below Water),
> terutama target 14.4 (menghentikan penangkapan berlebih dan ilegal), 14.1 (mengurangi pencemaran laut),
> dan 14.b (akses nelayan kecil ke sumber daya dan pasar). Pemain, Raka, harus membayar biaya hidup, BBM,
> dan utang. Jalan pintas (ikan kecil, satwa dilindungi, bom, pasar gelap) menghasilkan uang cepat tetapi
> merusak laut, memicu patroli, dan menentukan salah satu dari 4 akhir cerita. Aset dibuat di Blender,
> game dibuat di Unity 6 dengan Universal Render Pipeline (URP).

Rantai masalah SDG yang harus bisa diucapkan:

| Masalah | Penyebab di game | Dampak yang terlihat | Solusi lewat mekanik |
|---|---|---|---|
| Stok ikan turun | ikan di bawah ukuran, melebihi kuota | populasi turun, ikan 3D berkurang | lepas ikan kecil, kuota, alat selektif |
| Karang rusak | bom, jaring rapat | karang memutih, air keruh, lumba-lumba hilang | alat ramah karang (joran, bubu) |
| Sampah laut | bungkus bekal dibuang | pemulihan populasi melambat | bawa pulang ke tong, pungut sampah |
| Nelayan kecil terjepit | utang tengkulak, harga | tergoda pasar gelap | ekolabel: harga +25%, BBM -30% |

## 2. Gambaran besar

```
Model Blender     --ekspor FBX------->  FBX di Assets/Models
      |                                      |  DLImportSettings (aturan impor otomatis)
      |  materials_manifest.json             |  DLMaterialBuilder (material URP Lit)
      |  tekstur T_*_A / T_*_N               |  DLPrefabBuilder (prefab + collider)
      |                                      v  DLSceneBuilder (5 scene dibangun dari kode)
Cerita_Adegan.blend --> JSON kamera/adegan   |
                                             v  Play: GameBootstrap memunculkan sistem game
```

| Folder | Isi |
|---|---|
| `Blender/` | sumber mesh, rig dan Action NPC, kamera cerita, serta ikon toko |
| `Audio/` | dua master MP4 lossless untuk disunting di editor audio |
| `Tools/Blender/`, `Tools/Audio/` | ekspor FBX dan JSON, pemeriksaan gerak NPC dan birama |
| `Legal Fishing/Assets/Scripts/Editor/` | alat Unity: impor, material, prefab, pembangun scene |
| `.../Scripts/Core`, `Fishing`, `LawAndEco`, `Narrative` | aturan game (C# murni, bisa dites) |
| `.../Scripts/WorldBridge` | penghubung data game ke dunia 3D |
| `.../Scripts/World` | visual dan suara: air, cahaya, ikan, partikel |
| `.../Scripts/UI` | seluruh antarmuka (uGUI + TextMeshPro, dibuat dari kode) |
| `.../Assets/Shaders` | shader air buatan sendiri |

Isi yang bisa disebut: 65 model FBX, 65 prefab, 129 material, 19 model ikan dan satwa (18 bisa ditangkap,
lumba-lumba hanya hiasan), 5 NPC bertulang, 5 scene (Dermaga, Terumbu Karang, Laut Lepas, Padang Lamun,
Palung Dalam), 60 tes otomatis.

## 3. Aset Blender

### 3.1 File

| File | Isi |
|---|---|
| `Boat_KMHarapanII` | kapal pemain |
| `Patrol_And_Trawler_Boats` | perahu nelayan jaring dan pancing |
| `PatrolBoat_PSDKP`, `Trawler_Pukat`, `Boat_Penadah` | tiga kapal, masing-masing di titik asal file sendiri |
| `Dock_Buildings_Props` | dermaga, pantai, TPI, toko, penginapan, SPBUN, pohon, meja sortir |
| `Fish_Species_Pack` | 19 ikan dan satwa |
| `Environment_Corals_Trash` | karang, rumput laut, batu, sampah, pelampung |
| `Characters_NPC` | 5 tokoh, tulang, klip gerak |
| `Fishing_Gear_Props` | alat tangkap dan properti kecil |
| `Bubu_Lipat` | model bubu buatan anggota tim (sumber) |
| `DermagaLestari_Assets` | arsip tata letak aset awal |
| `Ikon_Toko` | 29 scene, masing-masing berisi model, kamera dan pencahayaan untuk satu ikon |
| `Cerita_Adegan` | kamera cerita dan 18 adegan diperagakan |

### 3.2 Aturan yang harus hafal

- Satuan meter. Depan model = **-Y** di Blender, menjadi **+Z** di Unity. Z ke atas. z = 0 adalah muka air
  atau tanah.
- Tiap aset satu collection `DL_<aset>`, dengan custom property `dl_fbx` (nama file FBX) dan `dl_offset`
  (posisinya di file, dikurangkan saat ekspor supaya pivot ada di titik nol).
- Nama objek adalah kontrak dengan kode (`../technical/asset-contract.md`). Contoh: bagian berakhiran `_Tail` digoyang
  oleh `FishSwimmer.cs`. Nama diganti = animasinya mati.
- Ikan dibuat sepanjang 1 m nominal, lalu diskalakan di Unity sesuai ukuran cm yang didapat.

### 3.3 Cara model awal dibangun sebelum disimpan sebagai mesh

Pada tahap awal tim memakai Python untuk menyusun geometri. Mesh hasilnya disimpan dalam file Blender dan sekarang disunting lewat Edit Mode. Generator awal memakai `bmesh`. Bentuk dasar: box dengan bevel, silinder, bola, icosphere dengan noise, torus,
**loft**, **lathe**, prisma. Setelah selesai: `remove_doubles` lalu UV.

| Aset | Teknik | Jelaskan begini |
|---|---|---|
| Badan ikan | loft 22 irisan x 14 titik | "Penampang superellipse disusun sepanjang badan; tinggi dan lebar tiap irisan diambil dari kurva profil per spesies." |
| Sirip, ekor, mata | prisma poligon dan bola | "Ekor objek terpisah, originnya di pangkal ekor, supaya bisa diputar." |
| Karang cabang, karang kipas | rekursi | "Tiap cabang memanggil fungsinya lagi dengan ukuran lebih kecil." |
| Karang otak | icosphere + displacement sinus | "Vertex digeser sepanjang normal dengan pola sinus." |
| Karang meja | lathe | "Profil 2D diputar mengelilingi sumbu, tepinya diberi gelombang." |
| UV | box projection | "Tiap face diproyeksikan dari sumbu yang paling searah dengan normalnya, diskala per meter tekstur." |

Kelebihan UV box projection: cepat dan skala tekstur seragam. Kekurangan: ada sambungan di sudut, kurang
cocok untuk melukis detail per bagian.

### 3.4 Tekstur dan material

- Tekstur **prosedural** 512 x 512 awalnya dihitung dengan numpy: value noise yang bisa disambung (tileable), `fbm`
  (beberapa lapis noise: frekuensi naik, amplitudo turun), `voronoi` (pola sel).
- Tiap resep menghasilkan **albedo** dan **height**. Contoh kayu: garis serat dari sinus + fbm + mata kayu.
- **Normal map** dihitung dari height: selisih tinggi piksel tetangga (turunan x dan y) menjadi arah normal.
- Material di Blender: Principled BSDF, albedo dikali warna tint, node Normal Map (tekstur Non-Color),
  roughness = 1 - smoothness. Unity membaca setelan material dari `materials_manifest.json`. Untuk mengubah gambar, edit PNG di `Assets/Models/Textures/`.

Beda yang sering ditanya: **albedo** = warna dasar; **normal map** = arah permukaan palsu untuk detail
cahaya tanpa menambah polygon; **metallic/smoothness** = cara permukaan memantulkan (PBR).

### 3.5 Karakter, rig, animasi

- Dasar badan: **Human Base Meshes dari Blender Studio, lisensi CC0**, lalu diolah untuk setiap tokoh:
  pakaian dari face set, wajah dilukis, proporsi dan rambut per tokoh. Sebutkan sumbernya.
- Rig di `Characters_NPC.blend`: Root, Spine, Chest, Neck, Head, UpperArm/LowerArm/Hand kiri dan kanan. Bobot (weight)
  dipindahkan dari vertex terdekat memakai KD-tree.
- Klip di Action Editor (24 fps): diam, bicara1, bicara2, tunjuk, sodorkan, serahkan, silang, angguk, geleng,
  cemas, lambai. Disimpan sebagai **Action**.
- Ekspor: tiap Action dibuat satu NLA strip, menjadi satu take di FBX. Unity mengimpornya sebagai animasi
  **Legacy**, diputar `NpcGesture.cs` dengan `CrossFade`.
- Kenapa Legacy, bukan Animator: klipnya sedikit, tidak butuh state machine atau retargeting.

### 3.6 Ekspor FBX

Untuk file grup, pilih objek yang diedit lalu jalankan teks `Ekspor_ke_Unity` di tab Scripting. Untuk kapal patroli, pukat, dan penadah, buka file kapalnya lalu pilih **File > Export > FBX**. Simpan dengan nama FBX yang sama agar prefab Unity tetap merujuk model itu. [Panduan ekspor per file](../../Blender/README.md)

Setelan: forward -Z, up Y, skala FBX_SCALE_ALL, smoothing per face. "Apply transform" dimatikan untuk model
bertulang karena merusak rig. Skrip ekspor hanya membaca `.blend`.

### 3.7 Cerita di Blender

`Cerita_Adegan.blend`: kamera `Shot_*` untuk dialog, dan Blender Scene `Adegan_<id>` untuk adegan
diperagakan (keyframe kamera, tokoh `Peran_*`, lampu `Lampu_*`; marker `gerak`, `efek`, `suara`).
`ekspor_adegan.py` menulis JSON; `StoryDirector.cs` dan `CutscenePlayer.cs` hanya memutarnya. Jadi sutradara
adegan bisa mengubahnya tanpa menyentuh kode.

### 3.8 Bukti proses

`process-evidence/README.md`: bubu dari anggota tim 47k segitiga, subdivision 1 menjadi 0 (11k, bentuk jaring
tetap terbaca), ditambah tali dan pelampung (13k), masuk Unity dengan material dan collider otomatis.

Perkiraan jumlah segitiga: kapal 11.800, dermaga 15.000, TPI 6.400, ikan 1.000 - 1.500, NPC 34.000 - 41.000,
meja sortir 7.900, patroli 5.600.

### 3.9 Dari model ikon ke gambar toko

Buka `Blender/Ikon_Toko.blend`. Sebagai contoh, pilih scene `item_book_kkp`, lalu periksa bentuk buku, material, kamera, dan lampunya. Tekan F12 untuk melihat apa yang dilihat kamera. Simpan render sebagai PNG transparan, sesuaikan bingkainya dengan ikon lama, lalu ganti PNG bernama sama di `Legal Fishing/Assets/Resources/UI/Icons/`. Saat toko terbuka, Unity menampilkan gambar hasil render. Untuk mengubah sudut pandang ikon, ubah kamera di Blender dan render ulang.

### 3.10 Dari master musik ke loop dalam game

Musik dermaga berdurasi 24 detik pada 80 BPM. Musik laut berdurasi 19,2 detik pada 100 BPM. Keduanya berisi delapan birama 4/4. Coba hitung empat ketukan sambil mendengarkan peralihan dari akhir rekaman kembali ke awal.

Master MP4 berisi campuran akhir mono berformat Apple Lossless. Untuk mengubah volume atau menyunting sambungan loop, buka master di editor audio. Simpan master hasil edit lalu ekspor WAV PCM 16-bit, mono, 22050 Hz dengan nama yang sama di `Legal Fishing/Assets/Resources/Audio/`. Di Unity, `BgmController` memuat klip dermaga dan laut untuk transisi musik. [Panduan edit dan ekspor musik](../../Audio/README.md)

## 4. Alur impor di Unity (`Scripts/Editor/`)

| Skrip | Tugas | Detail yang bisa disebut |
|---|---|---|
| `DLImportSettings` | `AssetPostprocessor`, jalan otomatis saat impor | `_N` jadi Normal Map (bukan sRGB), maks 512, mipmap, kompresi; animasi hanya untuk `NPC_*`; mesh kapal dibuat bisa dibaca CPU |
| `DLMaterialBuilder` | membuat material **URP Lit** dari manifest, memetakan ulang material FBX berdasarkan nama | warna linear dikonversi ke sRGB; jaring, sirip, daun dua sisi; GPU instancing aktif; emisi dikali agar kena bloom |
| `DLPrefabBuilder` | satu prefab per FBX | dermaga pakai MeshCollider, bangunan dan prop BoxCollider, NPC CapsuleCollider; ikan tanpa collider |
| `DLSceneBuilder` | membangun 5 scene dari kode | kamera, cahaya, air, penempatan objek, post-processing |
| `DLStaticCombiner` | menggabungkan mesh statis per material | mengurangi draw call; GameObject dan collider asli tetap ada |

Menu: `Dermaga Lestari/0 Full Rebuild`.

Kenapa scene dibangun dari kode: bisa diulang persis, tidak ada konflik Git pada file scene besar, dan
perubahan aset langsung ikut. Konsekuensinya, edit manual di scene hilang saat rebuild.

## 5. Grafika di Unity

### 5.1 Render pipeline

URP (`Settings/PC_RPAsset`): **Forward+**, MSAA 4x, HDR, depth texture dan opaque texture aktif, SRP Batcher,
shadow map 2048, jarak bayangan 120 m, 4 cascade.
Post-processing: Tonemapping ACES, Bloom, Color Adjustments, Vignette, White Balance.

- Forward+: lampu dikelompokkan per petak layar, jadi banyak lampu kecil tetap murah.
- Cascade: bayangan dekat memakai resolusi lebih rapat daripada yang jauh.

### 5.2 Air laut (`Shaders/DL_Water.shader`) - hampir pasti ditanya

**Gerstner wave**, 4 gelombang. Tiap gelombang = (arah, kecuraman s, panjang gelombang L):

```
k = 2*pi / L            bilangan gelombang
c = sqrt(g / k)         kecepatan (gelombang panjang bergerak lebih cepat)
a = s / k               amplitudo
f = k * (dot(arah, posisi.xz) - c * waktu)
x += arah.x * a * cos(f)
y += a * sin(f)
z += arah.y * a * cos(f)
```

Beda dengan gelombang sinus biasa: vertex juga bergeser mendatar sehingga puncaknya lancip seperti ombak
asli. Nilai awal: A(1, 0.3, 0.18, 22 m), B(0.4, 1, 0.14, 13), C(-0.7, 0.5, 0.10, 7), D(0.2, -0.9, 0.06, 4).
Jumlah kecuraman dijaga di bawah 1 supaya puncak tidak melipat.

Warna per piksel:

| Efek | Cara |
|---|---|
| Normal | dihitung analitik dari tangent dan binormal gelombang; gelombang kecil dipudarkan di kejauhan (`ddx/ddy`) agar tidak berkedip |
| Kedalaman | depth scene dikurangi depth permukaan air |
| Penyerapan | `1 - exp(-kedalaman / kejernihan)` (Beer-Lambert): dangkal bening, dalam gelap |
| Refraksi | membaca opaque texture dengan UV digeser oleh normal |
| Pantulan | **Fresnel Schlick** `0.02 + 0.98 * (1 - N.V)^5`: dilihat miring lebih memantul |
| Kilau matahari | **Blinn-Phong** `(N.H)^gloss` |
| Buih | di pantai dari kedalaman kecil, di puncak saat badai |

Antrian render Transparent-10 dan ZWrite On.

### 5.3 Perahu mengapung

`WaterSurface.SampleHeight` menghitung rumus yang **sama** di CPU. Karena Gerstner menggeser mendatar, tinggi
di titik tertentu dicari dengan 4 iterasi koreksi. `WaveFloater` mengambil 4 titik lambung: rata-rata jadi
tinggi, selisih depan-belakang jadi pitch, kiri-kanan jadi roll, lalu dihaluskan. Tidak memakai fisika
Rigidbody: lebih murah dan stabil.

`BoatWaterMask` + `DL_WaterMask.shader`: tutup tak terlihat yang hanya menulis depth, agar air tidak tampak
di dalam lambung.

Mesh air: grid radial 120 x 120 (14.641 vertex), rapat di dekat kamera, jarang di jauh (semacam LOD).

### 5.4 Sistem visual lain

| Skrip | Yang terjadi |
|---|---|
| `DayNightLighting` | warna matahari, ambient, fog, langit berubah menurut jam; badai menggelapkan; lampu menyala malam |
| `WeatherFx`, `ScreenFx` | hujan dan petir; vignette peringatan patroli |
| `ReefHealthVisual` | material karang digandakan saat runtime lalu diputihkan; air keruh; ikan berkurang; lumba-lumba muncul bila kesehatan di atas 75% |
| `FishSchool` | banyak ikan dengan GPU instancing |
| `FishSwimmer` | arah haluan halus, tetap di bawah muka air, ekor dan sirip diayun dengan sinus |
| `VfxLibrary` | partikel dibuat dari kode dengan pool (tanpa alokasi saat main) |
| `SfxLibrary` | suara disintesis sekali di awal dengan `AudioClip.Create` |
| `FishingRig` | joran melengkung dengan menggeser vertex salinan mesh; tali pakai LineRenderer |
| `PatrolBoatMover` | patroli datang dan pergi (state machine), cincin radar LineRenderer |

## 6. Kode gameplay

### 6.1 Arsitektur

```
GameBootstrap (otomatis saat Play) -> GameManager, WorldVisualBridge, GameHUD, menu, musik, StoryDirector
GameManager  : alur permainan (berlayar, melempar, memilih simpan/lepas, tidur)
GameState    : seluruh data pemain (satu objek, disimpan ke JSON)
GameDatabase : data spesies, laut, alat, barang
EconomyManager, FishingLawValidator, EcoPopulationManager, EndingEvaluator : aturan
GameEvents   : event bus; logika mengirim kabar, UI dan visual mendengarkan
```

Jawaban kunci: "Logika dipisah dari tampilan. Aturan hukum tidak tahu apa-apa soal UI atau model 3D, jadi
bisa dites otomatis tanpa menjalankan game." Pola yang dipakai: singleton, observer (event bus), data-driven.

### 6.2 Satu lemparan pancing, dari tombol sampai uang

1. `GameHUDController.OnCastClicked`: tanya apakah patroli dalam jangkauan, cari gerombolan terdekat.
2. `GameManager.TryStartCast`: cek energi, malam, populasi; proses alat ilegal; hitung peluang disambar.
3. `FishingSession.PreparePreRolledCatch`: spesies dan ukuran **ditentukan sebelum tarik-tarikan**, lalu
   minigame disetel dari spesies, ukuran, laut, alat, umpan.
4. Minigame selesai: `GameEvents.RaiseFishCaught`.
5. Meja sortir 3D (`SortingTable3DController`): model diskala sesuai cm, di samping penggaris.
6. `GameManager.ResolveCatchDecision`: lepas (reputasi naik) atau simpan (populasi berkurang, hitung kuota).
7. `ReturnToDock` -> `FishingLawValidator.EvaluateDockInspection`: sita dan denda yang melanggar.
8. `EconomyManager.SellAllLegalAtTpi` atau pasar gelap.

Peluang disambar: `max(30%, rasio populasi)`, +25% dengan umpan, +25% per lemparan kosong, pasti setelah dua
kali kosong.

### 6.3 Minigame (alat menentukan jenisnya)

| Alat | Minigame | Aturan |
|---|---|---|
| Joran | Tahan | tahan Spasi menaikkan bilah, gravitasi menurunkan; jaga ikan di dalam bilah |
| Pancing ulur | Hentak | 3 hentakan di zona; minimal 1 hijau; 3 meleset = lepas; 3 hijau = Grade-A |
| Tonda | Kejar | arahkan umpan kiri-kanan; saat ikan menyambar, ketuk berulang sampai bilah penuh |
| Bubu | pasang dan angkat | 3 ekor atau lebih membuka minigame derek |
| Jaring rapat (ilegal) | Tahan | sekali berhasil, 2-4 ekor sekaligus, kebanyakan anakan |
| Bom (ilegal) | tanpa minigame | 5-7 ekor langsung; tiap ekor tetap diukur dan diputuskan |

Lima gaya tarikan: Steady, Darting, HeavyBottom, ThrashingGiant, SlowSteadyProtected. Pemain yang mengenali
tarikan satwa dilindungi bisa memutus tali (+5 reputasi).

### 6.4 Hukum dan patroli

Patroli tidak maha tahu: pelanggaran alat di laut hanya didenda bila kapal pemain ada dalam radius patroli
(bom: radius 3x; cat abu: 0.8x). Ledakan memanggil patroli. Ikan ilegal yang disimpan baru ketahuan saat
inspeksi dermaga.

### 6.5 Ekologi

- Tiap laut punya populasi. Ikan disimpan = -1. Bom = -12, jaring rapat = -2 per pakai.
- Malam: pulih sebesar `baseRecovery`, dikurangi 2 bila sampah >= 3, dikurangi 2 bila melebihi kuota.
- 3 poin pelanggaran di satu laut = ditutup sehari.
- Persen eco = rata-rata (populasi / maksimum) laut yang dihitung.

### 6.6 Bubu (`TrapLogic`, paling dalam secara simulasi)

3 gerombolan tersembunyi bergeser mengikuti pasang (siklus 12 jam). Arus harian membawa bau umpan 6 petak ke
hilir: bubu harus di hilir gerombolan. Rendam 8-10 jam paling baik. Ikan di bawah 85% Lm lolos lewat celah.
Ada bubu nelayan lain (berbagi hasil), nyangkut di karang, penyitaan bubu tanpa tanda, pencurian malam.

### 6.7 Cerita (bobot 20%)

`Resources/Story/StoryData.json`: 24 simpul dialog, 8 kejadian acak, 4 akhir. `StoryManager` memilih simpul
berdasarkan pemicu, hari, flag, reputasi, kecurigaan, utang; pilihan mengubah angka dan memasang flag.

Tokoh: Raka (pemain), Pak Haji Sabar (mentor), Inspektur Larasati (PSDKP), Juragan Darma (tengkulak),
Mbak Sari.

Alur: hari 1 tawaran utang; hari 3 insiden bom kapal pukat dan penyu; hari 4-6 krisis (biaya naik, utang
naik); hari 5 dilema hiu martil; hari 6 klimaks; hari 7 audit.

Akhir cerita, dicek berurutan (`EndingEvaluator.cs`):

| Urutan | Akhir | Syarat |
|---|---|---|
| 1 | D, Besi Berkarat di Dermaga | tertangkap besar oleh patroli, atau menerobos blokade, atau poin pelanggaran >= 8 |
| 2 | C, Laut yang Bisu | eco < 40%, atau mengkhianati terumbu di hari 6 |
| 3 | A, Nakhoda Teluk Lestari | eco >= 70, reputasi >= 70, utang lunas, tidak menyelundupkan penyu atau menyimpan hiu |
| 4 | B, Bangkit dari Garis Batas | selain di atas |

### 6.8 Simpan, UI, tes

- Simpan: `JsonUtility` ke `Application.persistentDataPath/dermaga_lestari_save_v4.json`.
- Klik bangunan: sinar dari kamera (`ScreenPointToRay`) dan physics raycast, setelah memastikan tidak kena UI.
- Tabrakan kapal: `Physics.OverlapSphereNonAlloc` di posisi berikutnya; kerusakan menurut kecepatan.
- Tes: Window > General > Test Runner > EditMode > Run All (60 tes: hukum, 4 rute akhir, minigame, bubu,
  adegan).
- `ResetStatics` ada di banyak kelas karena Enter Play Mode berjalan tanpa domain reload.

## 7. Angka yang harus hafal

| Hal | Nilai |
|---|---|
| Lama kampanye | 7 hari, krisis hari 4-6 |
| Awal | uang Rp50.000, energi 10, BBM 10 (maks 20), reputasi 30 |
| Jam | mulai 06.00, tiap energi terpakai +1,1 jam |
| Biaya hidup | Rp15.000 (krisis Rp20.000) |
| BBM per unit | Rp1.000 (krisis Rp1.500) |
| Utang Darma | pinjam Rp50.000, kembali Rp60.000, jadi Rp80.000 mulai hari 4 |
| Ekolabel | reputasi >= 70 tanpa pelanggaran: TPI +25%, BBM -30% |
| Grade-A | +15% harga; es balok (Rp4.000, dipakai otomatis saat berangkat) membuat semua tangkapan trip itu Grade-A |
| Radius radar patroli | Terumbu 25 m, Laut Lepas 35 m, Lamun 22 m, Palung 38 m (bom 3x) |
| Lepas satwa dilindungi / ikan kecil | +8 / +3 reputasi |
| Denda | ikan kecil 3.000; dilindungi 15.000; jaring 15.000; bom 60.000; sampah 2.000; tanpa pelampung (hari 3+) 5.000 |
| Pasar gelap | kecurigaan +20, reputasi -10 |

| Laut | BBM (mesin hemat) | Populasi maks | Kuota/hari | Pulih/malam | Syarat |
|---|---|---|---|---|---|
| Terumbu Karang | 5 (4) | 20 | 5 | 5 | - |
| Laut Lepas | 12 (10) | 15 | 3 | 3 | mesin hemat, atau hari 5+ dan reputasi 50+ |
| Padang Lamun | 4 (3) | 18 | 4 | 4 | - |
| Palung Dalam | 16 (14) | 12 | 2 | 2 | mesin hemat dan pelampung P3K |

Ukuran (cm): kembung 21, ekor kuning 22, cumi 10, baronang 18, kakatua 20, kakap merah 58, kerapu macan 48,
kuwe 60, tongkol 42, cakalang 41, tenggiri 75, tuna sirip kuning 103, rajungan 11, lobster pasir 18.

## 8. Hukum: bedakan hukum asli dan aturan game

| Di game | Dasar | Cara mengucapkannya |
|---|---|---|
| Bom dan racun | UU 31/2004 tentang Perikanan (diubah UU 45/2009), Pasal 8 dan 84 | maksimal 6 tahun dan Rp1,2 miliar |
| Jaring merusak | Pasal 9 dan 85; Permen KP 36/2023 | maksimal 5 tahun dan Rp2 miliar |
| Nelayan kecil | Pasal 100B (diubah UU 6/2023) | pidananya **diperingan**: maksimal 1 tahun **atau** denda Rp250 juta |
| Kuota harian | PP 11/2023 (Penangkapan Ikan Terukur) | "prinsip kuota; angka harian per laut adalah penyederhanaan game" |
| Ukuran ikan | Lm = ukuran saat pertama matang kelamin (FishBase dan studi) | "**bukan pasal**; ini patokan biologis yang dijadikan aturan game" |
| Rajungan, lobster | Permen KP 7/2024 jo. 5/2026 | ini ukuran minimum legal |
| Penyu sisik | PP 7/1999, Permen LHK P.106/2018, CITES I | dilindungi penuh |
| Pari manta | Kepmen KP 4/2014 | dilindungi penuh |
| Napoleon | Kepmen KP 37/2013, CITES II | dilindungi terbatas |
| Hiu martil | CITES II, Permen KP 5/2018 jo. 61/2018 | dibatasi dan dilarang ekspor |
| Sampah laut | Perpres 83/2018 | ini rencana aksi penanganan sampah laut, bukan pasal denda |
| Besar denda rupiah | skala game | "diperkecil agar seimbang dengan harga ikan" |

**Jangan** mengatakan "nelayan kecil kena sanksi administratif dulu menurut Pasal 100B". Teks Pasal 100B
mengatur pidana yang lebih ringan, dan Pasal 8 (peledak) juga termasuk.

Rujukan yang dicek 2026-12-07: [Pasal 100B pada UU 6/2023](https://id.wikisource.org/wiki/Halaman:Undang-Undang_Republik_Indonesia_Nomor_6_Tahun_2023.pdf/154),
[Permen KP 36/2023](https://peraturan.bpk.go.id/Details/280253/permen-kkp-no-36-tahun-2023) (mencabut 18/2021).
Rujukan lain di tabel diambil dari data game; cek di peraturan.bpk.go.id bila dosen menanyakan isi pasalnya.

## 9. Performa

Diukur pada build 1920x1080, Intel Arc (Core Ultra 7 155H):

| Scene | FPS | Draw call | SetPass | Segitiga |
|---|---|---|---|---|
| Dermaga | 155 | 290 | 46 | 345 ribu |
| Terumbu Karang | 102-104 | 664 | 107 | 1,40 juta |
| Laut Lepas | 184-189 | 292 | 81 | 185 ribu |
| Padang Lamun | 112 | 333 | 84 | 1,04 juta |
| Palung Dalam | 191-194 | 260 | 71 | 164 ribu |

Optimasi: gabung mesh statis, SRP Batcher, GPU instancing ikan, material dipakai bersama, tekstur 512
terkompresi, partikel dan suara di-pool, tanpa alokasi memori per frame di jalur utama.
Yang belum: atlas material ikan (ikan menyumbang bagian besar draw call di terumbu). Diputuskan dilewati
karena FPS sudah cukup.

## 10. Bank pertanyaan

### Proses 3D

1. **Dari mana modelnya? Download?** Dibuat di Blender: sebagian besar lewat skrip Python tim lalu disimpan
   sebagai `.blend` yang bisa diedit tangan; bubu dimodelkan anggota tim; badan NPC berawal dari base mesh
   CC0 Blender Studio. Buka file dan tunjukkan modifier, UV, material.
2. **Kenapa low-poly?** Gaya konsisten dan ringan; detail datang dari normal map dan cahaya.
3. **Apa itu UV unwrap?** Memetakan permukaan 3D ke bidang tekstur 2D. Kami pakai box projection.
4. **Apa itu normal map, kenapa biru keunguan?** Menyimpan arah normal sebagai RGB; arah "lurus keluar"
   (0, 0, 1) terbaca biru.
5. **Bagaimana ikan berenang tanpa rig?** Ekor dan sirip objek terpisah, diputar dengan sinus oleh kode.
6. **Beda ikan dan NPC?** Ikan animasi prosedural; NPC pakai tulang dan klip dari Blender.
7. **Apa itu weight painting?** Seberapa kuat tiap tulang menarik tiap vertex.
8. **Model muncul miring atau kebesaran di Unity?** Beda sumbu (Blender Z-up, Unity Y-up). Diatur di setelan
   ekspor: forward -Z, up Y, skala dari file.
9. **Kalau aset diubah, apa yang dilakukan?** Edit mesh di Blender lalu ekspor FBX ke lokasi semula sesuai bagian 3.6. Tunjukkan perubahan sirip pada prefab ikan di Unity (latihan 3).

### Grafika

10. **Bagaimana ombaknya?** Gerstner, rumus bagian 5.2.
11. **Kenapa tidak Unity water bawaan?** Perlu rumus yang bisa dihitung sama di CPU untuk perahu, ringan,
    dan warnanya bisa diubah menurut kesehatan laut.
12. **Kenapa air bisa bening di dangkal?** Selisih depth dan penyerapan eksponensial.
13. **Apa itu Fresnel?** Pantulan makin kuat saat dilihat miring.
14. **Apa itu draw call, bagaimana menguranginya?** Perintah gambar CPU ke GPU. Gabung mesh, instancing,
    material bersama.
15. **Beda static batching dan GPU instancing?** Batching menggabungkan objek diam yang berbeda; instancing
    menggambar mesh sama berkali-kali dengan posisi berbeda.
16. **Bagaimana siang-malam?** Keyframe warna per jam, diinterpolasi.
17. **Karang memutih bagaimana?** Material digandakan saat runtime lalu warnanya di-lerp ke putih.

### Gameplay dan desain

18. **Mekanik apa saja yang saling berinteraksi?** Memancing, ekonomi, hukum dan patroli, ekologi, cerita:
    simpan ikan kecil -> kecurigaan -> sitaan dan reputasi turun -> ekolabel hilang -> uang berkurang ->
    populasi turun -> akhir cerita berbeda.
19. **Apa pilihan yang bermakna?** Lunasi utang cepat lewat pasar gelap atau jaga laut; hiu martil; bubu
    bertanda atau tidak.
20. **Bagaimana pemain tahu akibatnya?** Toast, laporan harian, karang memutih, patroli, akhir cerita.
21. **Hasil tangkapan acak murni?** Bobot kelangkaan per laut, diubah umpan dan alat, dan spesies mengikuti
    gerombolan terdekat.
22. **Kenapa spesies ditentukan sebelum minigame?** Supaya tarikannya mencerminkan ikannya.
23. **Bagaimana memastikan tidak ada bug aturan?** Tes EditMode; jalankan di depan dosen.

### Cerita dan SDG

24. **Konfliknya apa?** Bertahan hidup lawan menjaga sumber hidup itu sendiri.
25. **Kenapa tidak terasa seperti kuis?** Pelanggaran memang menguntungkan dalam jangka pendek; pemain
    merasakan akibatnya, bukan hanya membacanya.
26. **Target SDG mana?** 14.1, 14.4, 14.b (bagian 1).
27. **Solusi nyata apa yang ditawarkan?** Batas ukuran, kuota, alat selektif, pelaporan, ekolabel.

### Tim dan alat

28. **Siapa mengerjakan apa?** Jawab sesuai kenyataan dan tunjukkan riwayat Git.
29. **Pakai AI?** Jawab jujur. Skrip aset dan kode dibantu asisten AI. Cek dulu aturan mata kuliah sebelum
    presentasi, dan pastikan tiap orang bisa menjelaskan serta mengubah bagiannya.
30. **Aset pihak ketiga?** Base mesh CC0 (Blender Studio) dan font berlisensi terbuka (lihat `Assets/Fonts`).
31. **Apa yang paling sulit?** Pilih yang kalian pahami: menyamakan ombak GPU dan CPU, atau alur Blender ke
    Unity.
32. **Kalau diberi waktu lagi?** Atlas material ikan, scene mangrove, animasi karakter lebih halus.

Kalau tidak tahu: "Detail itu kami harus lihat di kodenya", lalu buka filenya. Jangan mengarang.

## 11. Jangan diucapkan

Klaim lama di [panduan presentasi](demo-and-questions.md) yang sudah tidak benar:

| Tertulis | Yang benar |
|---|---|
| 41 aset, 47 tekstur, 7 `.blend` | 65 FBX, lebih dari 100 tekstur, sumber model di `Blender/` |
| `Tools/Blender/dl_assets.py` | Model diedit di `Blender/` lalu diekspor ke FBX |
| 13 ikan | 19 ikan dan satwa |
| semua aset dari skrip Python | sebagian diedit tangan, bubu buatan anggota, NPC dari base mesh CC0 |
| Pasal 100B: sanksi administratif didahulukan | pidana diperingan (bagian 8) |

Skenario demo di dokumen lama masih berguna, tetapi sekarang ada tiga minigame, bukan satu.

## 12. Latihan (lakukan sendiri, lalu kembalikan)

Gunakan salinan proyek untuk latihan yang menulis FBX atau mengubah data game. Hentikan Play Mode sebelum mengubah skrip.

| No | Latihan | Yang dibuktikan |
|---|---|---|
| 1 | Ubah `StartingMoney` di `GameConfig.cs`, mulai game baru | tahu letak aturan |
| 2 | Sebelum Play, pilih material `DL_Water_Dock`, ubah angka ketiga (kecuraman) `Wave A`, lalu Play | paham Gerstner |
| 3 | Buka `Fish_Species_Pack.blend`, perbesar sirip satu ikan, pilih objeknya, `Ekspor_ke_Unity`, lihat di Unity | paham alur Blender ke Unity |
| 4 | Buka `Characters_NPC.blend`, ubah pose klip `lambai` | paham rig dan Action |
| 5 | Jalankan semua tes EditMode, jelaskan satu tes hukum | paham validasi |
| 6 | Pasang breakpoint di `TryStartCast`, lempar pancing, ikuti sampai meja sortir | paham alur kode |
| 7 | Buka Frame Debugger di scene Terumbu Karang | paham draw call |
| 8 | Ubah satu kalimat dialog di `StoryData.json` | paham cerita berbasis data |
| 9 | Di `Ikon_Toko.blend`, pilih `item_book_kkp`, geser kamera sedikit, lalu tekan F12 | membedakan model sumber dari PNG di toko |
| 10 | Dengarkan dua putaran musik dermaga, hitung ketukannya, lalu ekspor salinan WAV | memeriksa sambungan loop dan format audio |

Bacaan lanjutan tersedia di [alur penyuntingan aset](../technical/asset-editing.md), [kontrak aset](../technical/asset-contract.md), [panduan scene Unity](../technical/unity-scenes.md), dan [bukti proses](process-evidence/README.md).
