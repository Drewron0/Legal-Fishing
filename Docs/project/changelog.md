# Status & hand-off log (keep short, newest first)

## 2026-12-08 (insentif ilegal dan target survive diterapkan)

- Setoran harian di HUD, tunggakan, talangan Darma atau perahu disita; Dermaga Tikus bernilai besar; Perfect jadi Grade-S; razia dermaga berbasis peluang; audit Hari 7. Angka akhir dan hasil simulasi: `Docs/design/illegal-incentives-and-survival.md` bagian 8.
- Dokumen induk, cerita, katalog, dan run-sheet presentasi belum diperbarui: angka lama di sana tidak berlaku lagi.

## 2026-12-08 (konsep insentif ilegal dan target survive)

- Menambahkan dokumen konsep `Docs/design/illegal-incentives-and-survival.md` dan menautkannya di `Docs/README.md`: skala insentif ilegal ratusan ribu, target survive harian agar kepepet waktu, hadiah *Perfect* (Grade-S + hemat waktu/energi) agar jalur legal tetap *possible* bagi pemain optimal, serta konsekuensi tertunda di Hari 6-7 dengan jalur aman bersyarat (`ENDING_B`).

## 2026-12-08 (migrasi proyek Unity)

- Proyek Unity sekarang di `Legal Fishing/`. Jalur tekstur, alat ekspor Blender, data adegan, solusi editor kode, dan paket ZIP mengikuti lokasi baru.

## 2026-12-07 (nama folder dan dokumen)

- Nama folder, berkas dokumentasi, dan gambar bukti proses menggunakan bahasa Inggris. Isi panduan tetap dalam bahasa Indonesia.

## 2026-12-07 (struktur dokumentasi)

- Panduan dikelompokkan menurut pekerjaan tim. Indeks di `Docs/README.md` mengarah ke lokasi baru, termasuk panduan belajar dan bukti proses presentasi.

## 2026-12-07 (panduan belajar dan dokumen tim)
- Dokumen induk, empat dokumen design/presentasi, dan panduan kolaborasi dipindahkan ke `Docs/`. Panduan belajar memuat latihan edit mesh, render ikon toko, dan ekspor musik untuk Unity.

## 2026-12-07 (aset siap disunting tanpa generator)
- Seluruh generator Python aset dihapus setelah 29 model ikon toko disimpan per scene di `Blender/Ikon_Toko.blend`. Sumber mesh, animasi, tekstur, dan musik tersedia untuk edit langsung. Alat ekspor dan QA ada di `Tools/`.

## 2026-12-07 (sumber model dan musik)
- Sumber Blender kapal patroli, pukat, dan penadah dipulihkan dari Git. Dua master musik MP4 lossless ada di `Audio/`, dengan petunjuk ekspor WAV untuk Unity.

## 2026-12-07 (struktur dokumentasi)
- Spesifikasi animasi dan gambar referensi berada di `Docs/design/`. Indeks dokumen memuat panduan dan bahan presentasi. Rencana implementasi tiga tahap yang sudah selesai dihapus.

## 2026-12-07 (panduan belajar tanya jawab)
- `Docs/presentation/study-guide.md`: alur Blender, impor Unity, grafika, gameplay, angka, hukum, bank pertanyaan, latihan.
- Diperbaiki sesudahnya: es balok dipakai otomatis saat berangkat (Grade-A satu trip); jaring 2-4 ikan, bom 5-7 ikan tanpa minigame (diukur satu per satu).
- Bom ternyata tidak pernah terpasang saat dibeli (tidak bisa dipakai pemain); kini terpasang, dan alat lama kembali setelah paket terakhir.
- EditMode 60/60; alur beli, berangkat, bom, jaring, sandar diuji di Play Mode, save editor dikembalikan.
- Dokumen hukum dan Q&A di root masih menyebut Pasal 100B sebagai sanksi administratif; teksnya mengatur pidana yang diperingan.

## 2026-12-07 (sisa checklist komputer, kecuali Mangrove)
- Label HUD tidak meluap lagi di 720p. "Lanjutkan" dari simpanan di laut memuat scene lautnya. Tombol Jelajah pindah ke Jeda & pengaturan.
- Model baru di Blender, bukan kode: `Boat_VMS` dan `Boat_CoolerLarge` (kapal), `Gear_UmpanTonda` dan `Prop_Meteran` (minigame). Pelampung dan rumput laut minigame memakai prefab yang sudah ada; perahu kotak yang tidak pernah terlihat di panggung Kejar dihapus.
- Build baru: `-uiclicktest` 6/6, `-perflog` 1080p Dock 155 / Reef 102-104 / Open Sea 184-189 / Padang Lamun 112 / Palung Dalam 191-194 fps, 0 Exception, EditMode 58/58. Penurunan 20% sebelumnya karena laptop sedang sibuk.
- Atlas material ikan belum dikerjakan: ikan 185 dari 682 draw call di terumbu (editor), tetapi warna sirip dan mata tidak lagi bisa diubah per material. Keputusan user 2026-12-07: dilewati.

## 2026-12-07 (branch `feat/ui-refinement` milik GARYECH digabung ke riwayat main)
- Jarak dan ukuran dari branch itu sudah dipakai sejak 2026-12-05. Sisanya diambil sekarang: 4 pesan toast tanpa huruf kapital penuh dan cek font di `DLTextAudit` (disesuaikan ke New Rocker / Domine / Special Elite).
- Tidak diambil: pergantian font ke Barlow, aset font, setelan URP, dan dokumen gaya yang menyebut Barlow.
- EditMode 58/58; audit teks menu utama 0 temuan, HUD dermaga 1 temuan lama (label "Istirahat" lebih lebar 2 unit).

## 2026-12-07 (cerita 3D tahap 3: adegan diperagakan, tanpa benda tembus)
- 18 adegan di `Blender/Cerita_Adegan.blend` (`Adegan_*`), diputar `WorldBridge/CutscenePlayer.cs`: 4 ending, penyu (bom ikan, terjerat, dilepas / diselundupkan), hiu martil (tersangkut, dilepas / disimpan), klimaks Hari 6 (4 pilihan). Adegan pembuka tampil sebelum dialognya, adegan akibat sesudah pilihan; bisa dilewati (Lewati / Spasi).
- Bebas tembus: klip `silang` NPC dibuat ulang (`cek_tembus.py` 0 gerak bermasalah); menu `Dermaga Lestari/QA/Cek Tembus Adegan Cerita` 18 adegan, 0 sentuhan.
- Properti adegan `ombak` meredam laut saat ada perahu dekat kamera. Tombol "Menu utama" di jeda disembunyikan selama adegan (memuat ulang tempat asal menutup menu itu).
- Cara edit di `Blender/README.md`. Desain: `Docs/design/story-animation.md`.
- EditMode 58/58; QA runner 91 lulus, 0 gagal, 1 tidak diuji (event acak); build 0 error; `-uiclicktest` 6/6; fps 1080p tidak turun. Belum: ulasan user.

## 2026-12-07 (cerita 3D tahap 2: tokoh bertulang dan bergerak saat bicara)
- Kelima NPC diberi tulang dan 11 klip gerak di `Blender/Characters_NPC.blend` (`AssetGenerator/Blender/rig_npc.py`, `klip_npc.py`; keduanya tidak menimpa editan tangan). Bentuk mesh tidak berubah. FBX `NPC_*` diimpor sebagai animasi Legacy.
- Pembicara memainkan klip yang dipilih per baris di properti kamera `gerak` / `gerak_<nodeId>_<baris>` (`Cerita_Adegan.blend`). `World/NpcGesture.cs` menggantikan `NpcIdle.cs` (napas kini klip `diam`).
- Empat bidikan tokoh dimundurkan supaya tangan terlihat; pilihan dialog cerita pindah ke kanan.
- Mode Jelajah, area klik, dan perender thumbnail disesuaikan dengan mesh bertulang.
- EditMode 53/53; QA runner 88 lulus, 0 gagal, 4 tidak diuji (3 langkah ESC, 1 event acak); build 0 error; `-uiclicktest` 6/6; 0 Exception. `-perflog` 1080p: Dock 155 / Reef 100 / Open Sea 179-181 / Padang Lamun 108-109 / Palung Dalam 184-189 fps (tidak turun).
- Belum: ulasan user; tahap 3 (adegan penuh: 4 ending, penyu dan hiu martil, klimaks Hari 6).

## 2026-12-07 (cerita 3D tahap 1: kamera sinematik dan dialog gaya film)
- Dialog cerita kini 3D: kamera meluncur ke pembicara (di laut: bidikan radio / narator, DAY3 baris pertama menyorot kapal pukat), potret 2D disembunyikan, bar hitam masuk, HUD memudar (toast tetap), teks mengetik (klik pertama menampilkan seluruh baris). Tutorial tetap kotak biasa.
- Bidikan dibuat di Blender: `Blender/Cerita_Adegan.blend` (kamera `Shot_*` di bawah `Jangkar_*`), diekspor dengan teks `Ekspor_ke_Unity` ke `Resources/Story/StoryShots.json`. Kode (`WorldBridge/StoryDirector.cs`, `UI/DialogueCinema.cs`) hanya memutarnya. Petunjuk edit di `Blender/README.md`.
- Pak Haji Sabar dan Mbak Sari diputar menghadap laut (`DLSceneBuilder`), sebelumnya membelakangi pemain.
- Perbaikan bug lama: di komputer tanpa save, "Mulai berlayar" hanya menutup menu sehingga cerita pembuka Hari 1 tidak pernah tampil; sekarang memulai game baru.
- Semua 24 node diputar di dermaga dan di laut (72 baris): tidak ada baris tanpa bidikan, 0 error.
- EditMode 51/51; QA runner 91 lulus, 0 gagal, 1 tidak diuji (event acak); build 0 error; `-uiclicktest` 6/6 dari peluncuran pertama, 0 Exception. `-perflog` 1080p: Dock 117 / Reef 82-93 / Open Sea 171-173 / Padang Lamun 102-108 / Palung Dalam 177-181 fps (setara build sebelumnya).
- Temuan audit teks (bukan dari perubahan ini, 720p): label "Istirahat", "Tunggu", "Angkat"/"Pasang", dan keterangan zona karang di peta meluap 1-9 piksel.
- Belum: tahap 2 (rig 5 NPC + gestur) menunggu ulasan user.

## 2026-12-07 (papan nama pelampung, derek di Play Mode, build ulang)
- Papan nama pemilik di pelampung bubu kini model Blender `Prop_BuoyTag` (`Environment_Corals_Trash.blend`, collection `DL_buoy_tag`: `BuoyTag_Pole` + `BuoyTag_Board`), bukan kotak dari kode. Game mewarnai papannya putih (pemain) atau oranye (nelayan lain) lewat `TrapFieldVisuals.AddNameBoard`; prefab terdaftar di `SpeciesPrefabRegistry.buoyTagPrefab`.
- Play dari scene kosong (Editor masih "Untitled" setelah clone) kini langsung memuat scene lokasi tersimpan (`GameBootstrap.LoadGameSceneIfMissing`); dulu layar abu-abu sampai melaut lalu pulang.
- Derek dicek di Play Mode (Terumbu Karang): kartu tampil, tahan Putar membuat jarum masuk merah dengan pesan peringatan, selesai menutup kartu dan mengirim kualitas ke GameManager.
- Build ulang `.exe` (0 error): `-uiclicktest` 6/6, 0 Exception. `-perflog` 1080p: Dock 119 / Reef 87-92 / Open Sea 143-152 / Padang Lamun 90-97 / Palung Dalam 151-155 fps. Semua scene turun sekitar 20% dibanding build pagi, termasuk scene yang tidak diubah, jadi kemungkinan karena beban mesin saat diukur (Unity Editor terbuka); belum diukur ulang di mesin kosong.
- EditMode 47/47.

## 2026-12-07 (jelajah dermaga: kamera bebas dan kartu model)
- Tombol "Jelajah dermaga" di Jeda & pengaturan (atau tombol C): kamera orbit (seret putar, klik kanan geser, gulir zoom, WASD/QE), 6 sudut (1-6), tur otomatis (Spasi), pratinjau waktu Pagi/Siang/Sore/Senja (T; jam asli kembali saat keluar), mode foto (H). Esc mundur: foto, lalu tampilan dekat, lalu keluar.
- 21 model bisa diklik pada hari 1 (kapal beserta alat di atasnya, bangunan, perahu, 4 orang, gerombolan ikan, perahu nelayan lain): sorot emas, kamera terbang mendekat, kartu info dengan panah sebelumnya/berikutnya, tombol aksi (peta, pasar, toko, istirahat, Buku Saku). Di dermaga biasa tempat yang disorot kursor ikut menyala.
- Tambahan: 7 camar (`Fauna_Camar.fbx`, diterbangkan `World/HarborLife.cs`) dan ikan melompat.
- File baru: `WorldBridge/{OrbitPose,DockExhibits,DockExploreController}.cs`, `UI/DockExploreUI.cs`, `Resources/Shaders/DL_Highlight.shader`. Nama objek lama tidak berubah.
- Perbaikan model yang kelihatan dari kamera bebas, **diedit langsung di `.blend`, generator Python tidak ikut diubah** (jangan regenerate grup dermaga/kapal): dinding Toko ditutup sampai atap, jaring Toko jadi anyaman, tangga dan pot Penginapan, buritan perahu nelayan (mesin tempel, juru mudi, muatan), tiang papan KKP `Dock_BoardPiles`.
- Perbaikan tata letak (`DLSceneBuilder.cs` + Full Rebuild): semak menghindari bangunan dan pagar, pohon kelapa, meja sortir, papan KKP, dan kapal patroli digeser agar tidak menembus.
- EditMode 47/47, audit teks 0 temuan, 0 alokasi per frame (mode jelajah dan camar), screenshot 1080p dan 720p, build `.exe` 0 error, 0 Exception.
- Performa: `-perflog` hari ini Dock 122-129 fps (patokan sebelumnya ~170) dan scene laut ikut turun/berayun. Uji A/B dalam satu proses: semua menyala 143 fps, tanpa camar 137, tanpa camar dan pengendali jelajah 133, jadi tambahan ini tidak terukur biayanya. Ukur ulang saat laptop lengang.

## 2026-12-07 (bubu pesaing, gerombolan pasang, derek, lobster)
- Bubu nelayan lain (`RivalTraps`) kini memakai titik yang sama dengan `TrapLogic.RivalSpots(day)`. Saat bubu pemain diangkat, tiap bubu pesaing yang baunya mencapai gerombolan yang sama mengurangi bagiannya (`1/(1+0.3 x jumlah)`), dan toast menyebut nama pemilik. Bubu pesaing yang sudah dirusak pemain tidak mengambil apa pun.
- Gerombolan bergeser mengikuti arus tiap jam (pasang 12 jam, amplitudo 6 m, `SchoolPosAt`). Hasil bubu dirata-rata per jam rendaman (maks 12 sampel); gelembung tanda ikut bergeser (`TrapFieldVisuals`). Hulu arus tetap lebih baik (tes 300 kali).
- Derek: bubu dengan 3+ ikan membuka kartu "Derek Bubu" (tahan Putar atau Spasi, jarum tegangan harus di zona hijau, merah membuat ikan lepas hingga 50% per ikan). `GameManager.FinishTrapHaul` dipecah jadi hitung + `ApplyTrapHaul`; tanpa handler (QA, tes) hasilnya langsung tanpa derek.
- Lobster pasir: ditambah thorax penyambung kepala dan perut (`Fish_Species_Pack.blend`, FBX dan thumbnail diekspor ulang hanya untuk lobster; generator ikut diubah).
- `.gitignore`: `.codex/`, `AGENTS.md`, dan `Legal Fishing/Captures/` tidak ikut di-push (57 PNG lama dilepas dari git, file lokal tetap). Branch `feat/ui-refinement` diabaikan.
- EditMode 41/41. Belum dibuild ulang ke `.exe`, derek belum dicoba di Play Mode.

## 2026-12-07 (revisi Kejar, bubu, istirahat, toko)
- Kejar: Sentak diganti **bar yang diisi dengan menekan berulang**. Saat ikan menyambar (jendela 2,6 dtk) tekan Spasi/tombol Sentak sampai bar penuh: jumlah tekanan = `GearDef.sentakTaps` x kekuatan ikan (tonda biasa 10, Tonda Jig Pro 7). Penuh -> progres +0,22; tidak penuh saat sambaran berakhir -> progres turun 0,06 + 0,16 x bagian bar yang kosong. Tekan di luar sambaran tidak berpengaruh. Progres hanya +0,10/dtk saat umpan di bawah ikan, jadi sambaran menentukan hasil. Bulatan hijau dan cincin merah (quad bertekstur, tampil seperti kotak di build) diganti piringan silinder pipih; cincin dihapus, diganti teks "Sentak terus! n/N" dan bar di bawah gambar. Tes baru: bar penuh, setengah bar, tekanan di luar sambaran, alat lebih bagus butuh lebih sedikit tekanan.
- Bubu: hasil dinaikkan karena sering kosong. Rendam 4 jam x0,6 (dulu x0,45), 3,0 ikan per gerombolan (dulu 2,4), 1,2 bila bau meleset (dulu 0,55) dan ikut rajungan, bubu >= 4 jam yang tidak dicuri atau hilang punya 75% peluang minimal 1 ikan yang tidak lolos, ukuran = yang lebih besar dari dua undian (celah pelolosan tidak lagi mengosongkan bubu). Tes: bubu 8 jam di titik acak kosong < 30% (sebelumnya 33%).
- Istirahat: satu baris **Makan** (badge "Punya n") yang membuka menu bekal yang sama dengan tombol Bekal di kapal; Tidur malam kini baris ke-4 (`Pick_3`, tutorial ikut). Semua baris menu (Istirahat, Umpan, Bekal, Kerja, toko ringkas) mengambang halus saat disorot dan menekan saat diklik (`PressBounce` di `CreateRowCard`, skala 1,025).
- Toko: 5 tab (Alat, Umpan, Makanan, BBM, Kapal). Alat dikelompokkan per jenis dengan judul (Joran, Pancing ulur, Pancing tonda, Bubu, Alat terlarang) dan diurutkan dari termurah; BBM, Es Batu, Buku Saku dan cicil utang pindah ke tab BBM. Kisi 3 kolom per kelompok, rata kiri.
- EditMode 37/37. Belum dibuild ulang ke `.exe`.

## 2026-12-07 (pencuri bubu malam)
- Bubu yang dipasang jauh dari dermaga (> 20 m dari titik awal) dan ditinggal lewat malam bisa dikosongkan pencuri: 8% per jam antara 00:00 dan 06:00 (pemain tidur), maks 50%, pelampung bertanda nama x0.6. Isi tangkapan hilang, bubunya tetap ada (`TrapLogic.NightTheftChance`, `TrapHaulResult.stolenAtNight`). Dialog Pasang Bubu memberi peringatan bila titiknya jauh. EditMode 34/34 (+3 tes), compile 0/0.
- Build ulang `Build/Windows/LegalFishing.exe` (5 scene, 70 dtk, 0 error): `-perflog` 1080p Dock 172 / Reef 106 / Open Sea 191-195 / Padang Lamun 112 / Palung Dalam 175-187 fps, `-uiclicktest` 6/6, 0 Exception di Player.log. Satu-satunya lonjakan: sampel pertama Dock worst 4030 ms (muat scene awal, sampel kedua 12,5 ms).
- Rapikan: font TMP dinamis dan `UnityConnectSettings` dikembalikan (bukan perubahan sungguhan). Branch `feat/ui-refinement` dinyatakan usang, diabaikan.

## 2026-12-07 (toko diperluas, minigame Kejar, 4 laut)
- Toko berbasis data: umpan dan makanan didaftar dari `GameDatabase.ShopItems` lewat `subtype` ("bait", "meal"), tiap item punya angka sendiri (`baitShift`, `baitBonus`, `trapAttract`, `favSpecies`, `energy`, `leavesWrapper`, `iconKey`). Stok semua barang lewat `GameState.GetStock/AddStock` (lima barang lama tetap di field lama, sisanya di `stock`). Baru: 3 umpan (teri, cacing laut, layang), 3 makanan (pisang+kelapa, nasi ikan bakar, kopi+singkong), 4 alat (joran fiberglass, pancing ulur nilon, tonda, tonda jig pro). Ikon 3D baru lewat `dl_icons.py`; ikon nasi/bekal diperbaiki (telur kini di atas nasi di dalam kotak terbuka).
- Minigame ketiga "Kejar" (alat `FishingMethod.Troll`): `FishingSession` Kind Chase, `ChaseStage` (RenderTexture 3D dari belakang kapal). Geser umpan dengan A/D atau dua tombol bulat, Spasi (Sentak) saat cincin merah menutup di sekitar ikan; arus laut ikut mendorong umpan. Tutorial Pak Haji Sabar (`trollTutorialSeen`).
- Empat laut: Terumbu Karang, Laut Lepas, Padang Lamun (`seagrass_bay`, `SeagrassBayScene`), Palung Dalam (`deep_trench`, `DeepTrenchScene`; butuh mesin hemat dan pelampung+P3K, `MapDef.lockRule`). Spesies bisa hidup di beberapa laut (`MapDef.extraSpeciesIds`, `GameDatabase.LivesIn`). Eco hanya menghitung laut baru setelah pernah dikunjungi (`alwaysInEco`); `SaveManager` menambah laut yang belum ada di save lama.
- Modal Peta Pelayaran: 4 kartu (grid 2x2) dengan foto laut (`Resources/UI/Maps/map_<id>.png`, diambil `DLCapture`), pil Energi/BBM/Gear/Populasi datar tanpa papan (hanya info). Picker umpan/makan dan tab toko membaca data.
- Toko bisa digulir meski kursor di atas kartu barang (`HoverCallback`, bukan `EventTrigger`); kotak kuning tutorial kini mengelilingi wajah tombol, bukan bayangannya (hitbox terlalu rendah); toast naik sambil memudar saat muncul (`RiseFadeIn`).
- Hitbox dermaga ikut label: tombol label yang menggantung (pil) dan jalur di antara label dan bangunan kini dihitung sebagai tempat itu (`DockInteractionController`: `Marker.stem`, `LabelUnderMouse`); kursor di label menyalakan tempat milik label itu, dan tempat yang lebih dekat kamera menang atas rumah jauh yang kotaknya menjangkau di belakang label (Penginapan tidak lagi mengambil Papan KKP). Tombol Cast jadi oranye (`Tone.Amber`).
- Buritan KM Harapan II tidak lagi kosong: objek baru `Boat_SternRail` di `Blender/Boat_KMHarapanII.blend` (papan belakang biru dengan strip putih, balok kayu di atasnya, tiang sudut, celah untuk tuas mesin) dan bidang transom dicat biru. Diedit langsung di file Blender (bukan lewat generator) lalu diekspor dengan `ekspor_ke_unity.py`, scene dibangun ulang.
- Keterangan kartu laut dipendekkan jadi satu baris (`MapDef.shortNote`) dan tidak membungkus lagi.
- Cara main dan latihan per alat: tombol "?" di kiri bawah kartu joran, pancing ulur, dan tonda di toko (tab Alat & BBM) membuka penjelasan Pak Haji Sabar (`GameHUDController.HowToLines`, dipakai juga tutorial lemparan pertama), lalu pilihan "Coba latihan". Latihan = `FishingSession.BeginPractice`: minigame asli di dermaga, ikan tenang, tidak bisa gagal (progres dan jatah meleset terkunci), tidak ada tangkapan, tanpa energi, umpan, reputasi, atau Fishdex.
- Foto Palung Dalam dicerahkan (gamma dan kecerahan pada PNG, rata-rata 0,46 jadi 0,55). Kredit ending menyebut Human Base Meshes, Blender Studio (CC0).
- EditMode 31/31. Catatan: tes membeli barang memanggil `SaveManager.Save`, jadi menimpa save pengembangan.

## 2026-12-06 (Cast 3D, bayangan, penunjuk uang toko)
- Tombol Cast kini kubah 3D (`UIStyleHelper.CreateDomeButton`: dasar kuningan gelap, wajah enamel bergradasi, cincin, kilap, bayangan lembut; ikon dan teks ikut turun saat ditekan).
- Bayangan lip keras seperti plakat Hari ditambahkan ke: gelembung teks tutorial, panah dan kotak kuning tutorial, kartu kompas "Cari gerombolan ikan" (`SeaHabitatCard`), dan cincin Eco.
- Badge uang dan BBM di toko serta label harga "Rp..." pada kartu barang dibuat datar dan gelap dengan angka emas (`UIStyleHelper.FlattenToReadout`), supaya tidak dikira tombol papan.

## 2026-12-06 (kotak kuning tutorial dan tombol X)
- Kotak kuning tutorial (`TutorialGuide.PointAt`) berada di kanvas paling atas, jadi sebelumnya tetap melayang di atas jendela lain (contoh: Buku Saku dibuka di atas kartu tangkapan, kotak menunjuk tombol Simpan yang tertutup). Kini `IsCovered` memeriksa lewat raycast UI: bila target tertutup jendela lain, kotak dan panah disembunyikan dan teks petunjuk tetap tampil dengan tambahan "Tutup jendela ini dulu."
- Diuji bila pemain tidak mengikuti petunjuk: kartu tangkapan lalu buka Buku Saku (kotak hilang), target di dalam daftar scroll (digulir ke target, kotak hilang bila keluar jendela), menu jeda terbuka (kotak hilang).
- Ikon `ico_close` (tombol X) dibuat lebih putih dan tebal: `generate_ui_icons3d.py ico_close` (parameter `LIFT` dan `BOLD`; bisa dijalankan untuk satu ikon saja).

## 2026-12-06 (audit semua komentar Google Docs)
- Seluruh butir Tab 1, Maverick (Gameplay), Maverick (UI), dan 12/5 dicek ulang; semua selesai dan sudah ditandai Solved di dokumen (dua butir "by design": Emergency Rest Energi 5/10 dan satu umpan aktif per saat).
- Bar dermaga: sisi kiri bar tetap saat Kerja/Sampah muncul, jadi Jual/Toko/Istirahat tidak bergeser (komentar "tombol berpindah tempat"). Pil orb Energi/BBM ikut menempel ke bar.

## 2026-12-06 (komentar docs 12/5)
- Dicek satu per satu dari tab 12/5 di Google Docs "Jermy's Professional Critics": run pertama ke menu utama, pertama kali pulang tidak balik ke menu, dan hitbox Melaut hanya kapal sudah selesai sebelumnya.
- Tombol "Jual legal"/"Jual semua" dipersempit (240 -> 216) supaya kotak kuning petunjuk tidak menimpa pil dompet saat uangnya besar.
- Panel Ukur Ikan: kartu ditinggikan (650 -> 704) dan papan digeser supaya teks petunjuk "Seret ujung meteran..." tidak tertutup papan dan tombol Catat ukuran tidak menempel (komentar "kata-katanya kena halang").
- Kotak kuning petunjuk (`TutorialGuide.PointAt`): bila targetnya di dalam daftar scroll, daftar digulir sekali ke target, dan kotak disembunyikan saat target tergulir keluar jendela.

## 2026-12-06 (plakat hari)
- Teks "Hari 1/7 - 06:00" dan nama lokasi di plakat hari dinaikkan supaya celah atas dan bawah seimbang.

## 2026-12-06 (wajah wanita NPC lebih dewasa)
- Larasati dan Mbak Sari: mata dikecilkan lagi (0.79), rahang lebih panjang, dilukis kantung mata, garis senyum, lipatan sudut bibir, bibir lebih tipis. Kerudung: lipatan lebih dalam dan ada lapisan kain kedua di tepi wajah (`dl_assets_people.hijab`). Pria tidak diubah.
- Belum ada rig/skeleton NPC (hanya `NpcIdle` lewat kode). Kredit "Human Base Meshes, Blender Studio (CC0)" tetap perlu dicantumkan di daftar sumber tugas.

## 2026-12-06 (jarak tombol dan pilihan dialog)
- Audit jarak tepi ke teks/ikon semua tombol (toko 3 tab, pasar, tidur, penolong, peta, buku, jeda, menu): semua >= 10 px acuan; hanya tombol bulat X (10 px) yang sengaja. Tombol ikon+label, kartu barang, dan pil penanda dermaga diberi ruang lebih.
- Pilihan aksi di dialog dinaikkan dan dilebarkan: jarak ke kotak dialog +-35 px, antar tombol 12 px.

## 2026-12-06 (penanda dermaga dan bayangan)
- Penanda melayang di atas rumah dermaga tidak lagi saling menabrak: disusun ulang di layar (`DockInteractionController.Declutter`).
- Hitbox: kotak klik kini dihitung dari mesh dalam ruang lokal benda (rumah yang diputar tidak lagi terlalu lebar) dan mengabaikan LineRenderer. Sebelumnya garis pancing kapal membuat kotak klik KM Harapan II sepanjang 34 m menutupi dermaga dan Papan KKP. Diuji dengan raycast ke tengah tiap tempat: semua kena benda yang benar.
- Bayangan panel diganti bibir tegas seperti tombol (bukan kabur). Ikon HUD `ico_*` jadi relief timbul.

## 2026-12-06 (UI: tutorial, Eco, dialog, ikon toko)
- Papan tutorial: jarak ke Eco dan plakat hari 24, bantalan simetris, judul H2 lebih menonjol dari tombol dan isi, bayangan kontak. Plakat hari, toast dan kotak dialog juga dapat bayangan kontak (`AddSoftShadow`).
- Cincin Eco dibuat cembung: bayangan, tabung cincin bercahaya, kubah kaca (`OrbShadeSprite`).
- Dialog: potret masuk ke dalam satu kotak dialog (bingkai cekung di kiri), tidak lagi kartu terpisah yang menonjol.
- 19 ikon barang toko diganti model 3D dari Blender (`AssetGenerator/Blender/dl_icons.py` + `dl_icons_post.py`). Ikon HUD `ico_*` (tab, tombol) masih piktogram datar.
- Uji: audit Play Mode 91 lulus 0 gagal, 0 error.

## 2026-12-06 (dialog dan menu utama)
- Bug: pulang pertama kali setelah Play (mis. Play dari scene laut di Editor) membuka menu utama bersamaan dengan dialog Juragan Darma. Penyebab: `ShowOnFirstDockLoad` baru terpakai saat DockScene pertama dimuat, jadi menu muncul di kepulangan pertama. Kini scene pertama yang menentukan (`MainMenuAndPauseUI.OnSceneLoaded`).
- Jeda -> Menu utama saat dialog/jendela terbuka: jendela disembunyikan (`DockModalsController.SuspendForMenu`) dan kembali setelah Lanjutkan; Permainan baru membuangnya (`DiscardSuspended`).
- Dialog kedua yang datang saat dialog pertama masih terbuka mengantre, tidak lagi menimpa (pilihan tidak hilang).
- Diuji Play Mode (mulai dari scene laut, dua dialog beruntun, Menu utama lalu Lanjutkan), audit 91 lulus 0 gagal, EditMode 24/24.

## 2026-12-06 (penyempurnaan NPC, UI, nelayan latar)
- UI: jarak dan ukuran elemen mengikuti `feat/ui-refinement` (font tetap Domine/New Rocker/Special Elite; skala 40/27/20/18/16). Slider volume tidak lagi lonjong. Detail di `../design/ui/design-principles.md`.
- NPC: wanita lebih dewasa (mata/kepala lebih kecil, rahang, lipatan, bibir), kerudung berlipat dengan ciput dan bros, celemek berbentuk dengan saku dan pita, perut Darma dikecilkan, tekstur kain halus (`T_Cloth`), pose bertumpu satu kaki. `NpcIdle` (`Scripts/World`) memberi napas dan gerak kepala pelan tanpa rig.
- Nelayan di perahu latar kini memakai badan dasar yang sama (`P.fisher`, didesimasi). Perahu: pancing 5541, jaring 8252 segitiga.
- Pohon bakau di Dermaga berdiri di dasar laut, tidak lagi melayang di permukaan air (`DLSceneBuilder`).
- Uji: EditMode 24/24, audit Play Mode 91 lulus 0 gagal 0 error, perflog 1080p Dermaga 138, Terumbu 91, Laut Lepas 135 fps, 0 Exception.
- Masih lemah: wanita masih agak muda, belum ada rig (hanya `NpcIdle`), kerudung masih sederhana. Huruf K pada New Rocker terbaca seperti H.

## 2026-12-05 (NPC di atas base mesh)
- Lima NPC cerita dibangun ulang di atas badan bergaya CC0 Human Base Meshes (Blender Studio) lewat `dl_assets_people.py`: anatomi, wajah dilukis, mata beriris, jari, pakaian berlapis, pose santai. Cantumkan kreditnya (`AssetGenerator/Blender/base/CREDITS.md`).
- Potret dialog kini render kepala-bahu tersendiri (thumbnail `NPC_*`).
- Segitiga naik dari sekitar 2 ribu menjadi 34-41 ribu per orang. Belum ada rig/animasi. Nelayan di perahu latar tidak berubah.
- Uji: EditMode 24/24, audit Play Mode 91 lulus 0 gagal, build 0 error, perflog 1080p Dermaga 115, Terumbu 80, Laut Lepas 126-128 fps, 0 Exception.
- Perlu dipastikan tim: dosen mengizinkan base mesh pihak ketiga.

## 2026-12-05 (dunia 3D, air, orang)
- Branch `Assets-fixing` (Skozil45, aset ikan) digabung. 6 poligon bolong di Napoleon dan lumba-lumba diperbaiki saat ekspor; `Fish_Species_Pack.blend` sengaja tidak disimpan ulang (dibuat Blender 5.3), jadi pemilik file perlu triangulasi poligon itu bila mengekspor lagi. Perlu dicek tim: ekor hiu martil kini simetris (aslinya cuping atas lebih panjang).
- Terumbu Karang: dasar sekitar 6 m, karang di gundukan, tepi jatuh ke laut dalam, pulau kecil berhutan, warna karang lebih pekat.
- Latar: daratan berhutan di belakang kampung, pulau jauh berhutan, palem menempel di permukaan, tepi lurus dasar laut dermaga hilang.
- Air: normal gelombang per piksel dan noise untuk riak/buih (garis dan kotak-kotak hilang).
- Orang: 5 NPC dan nelayan latar dibentuk ulang lewat generator (grup Characters_NPC dan perahu nelayan), thumbnail NPC dirender ulang.
- Uji: EditMode 24/24, build Windows 0 error. Perflog 1080p (sebelum perubahan orang): Dermaga 147, Terumbu 94-95, Laut Lepas 167-179 fps, 0 Exception.

## 2026-12-04 (audit QA lengkap)
- `DLQaRunner` (menu `Dermaga Lestari/QA/Jalankan Audit Play Mode`) menjalankan 92 langkah checklist `../testing/2026-12-03-audit.md` di Play Mode dengan screenshot per langkah. Run akhir 91 lulus, 0 gagal, 0 error.
- Diperbaiki: laporan harian tertimpa cerita pagi, event acak hilang saat BBM/Energi kurang, laporan tidak tampil di mode bebas, toast tergelapkan jendela, badge BBM toko meluap, petunjuk hentak meluap, volume tidak tersimpan.
- Build: uiclicktest 6/6 (720p, 1080p), perflog 1080p Dock 75 / Terumbu 62 / Laut Lepas 81 fps, 0 Exception. EditMode 24/24.

## 2026-12-03 (tutorial alat)
- Lemparan pertama dengan joran / pancing ulur membuka dialog Pak Haji Sabar yang menjelaskan minigame-nya (`GameHUDController.ShowGearTutorialIfNew`, flag di `GameState`). Diuji Play Mode (juga Play -> Stop -> Play), EditMode 24/24.
- Atlas font yang berubah sendiri dikembalikan; `Assets/Screenshots/` diabaikan git. Thumbnail rajungan ternyata sudah ada sejak 2026-11-29.

## 2026-12-02 (kredit dan tombol 3D)
- Tombol 3D baru: tombol bulat (buku, jeda, X) dan tombol panjang memakai bibir + enamel + cincin kuningan + kilap, permukaan turun saat ditekan (`Docs/13` bagian tombol). Singkatan URP dan CDSS tidak lagi diubah jadi huruf kecil.
- Uji: EditMode 24/24, audit teks HUD 0 temuan, build `-uiclicktest` 720p 6/6, `-perflog` 1080p Dock 107 / Reef 98 / Open Sea 142-159 fps, 0 Exception.
- Kredit ending memuat Dosen Pengampu (Caecilia Citra Lestari, Rudi Limantara) dan Tim Pengembang (Aaron, Jermy, Gregory, Maverick); tinggi gulungan tetap 1100 (teks sekitar 700).

## 2026-12-01 (panel dan uji QA)
- Build Windows `Build/QA/LegalFishing.exe` berhasil. Uji EditMode 24/24 dan uji klik 720p 6/6.
- `-qa` membuka preset di menu jeda dan memakai slot QA terpisah. Lihat `../testing/manual-testing.md` untuk alur pancing, bubu, laut lepas, dan pemeriksaan save.

## 2026-12-01 malam 4 (sistem desain UI, minigame per alat, tabrakan - Claude)
- Prinsip desain baru: `Docs/design/ui/design-principles.md` (acuan utama UI). Dua font: Barlow Condensed SemiBold untuk judul,
  Barlow SemiBold untuk isi; 5 ukuran (36/24/18/16/14) dipaksakan di `UIStyleHelper.CreateText`; tanpa bold palsu, tag
  `<b>` dibuang, huruf kapital penuh diubah otomatis kecuali singkatan (`KeyboardText.SentenceCaps`). Fredoka ditolak user
  (terlalu lucu); pilihan font judul A/B/C di `Docs/design/ui/typography/title-font-options.png`, menunggu pilihan user.
- Badge/latar statistik: persegi bulat radius 8 (dulu ujungnya lancip karena 9-slice 28 px di badge 22-26 px); ikon 55%
  tinggi badge, 14 px dari tepi. Semua judul kartu punya ikon (`CreateModalCard(..., icon)`, `SetTitleIcon`).
- Menu utama tanpa slogan dan teks kaki. Tooltip tidak lagi terpotong di tepi bawah. Papan tutorial padding 24, teks
  pendek. Foto ukur menampilkan 4 papan utuh. Ending rata tengah.
- Tutorial hanya hari pertama; kartu tangkapan menunjuk Simpan untuk ikan legal; setelah menangkap, tutorial tidak lagi
  menunjuk Pulang (pemain bebas memancing).
- Minigame menurut alat (`GearDef.method`): joran bambu / Carbon Pro = Putar Gulungan, Pancing Ulur (gratis, dimiliki
  sejak awal) / Pancing Ulur Kail Lingkar = Hentak. Ikan (gaya tarik, ukuran = `FightStrength`) dan umpan (`BaitCalm`)
  mengatur kecepatan dan zona. Hentak sekarang memakai kolom air + pelampung, bukan jarum setengah lingkaran.
- Tabrakan: lambung rusak (`GameState.hullDamage`) memperlambat kapal, perbaikan di Toko tab Upgrade Kapal
  (Rp300 per %), di atas 80% tidak boleh melaut. Perahu nelayan lain: ganti rugi Rp8.000. Bubu nelayan lain
  (`RivalTraps`, 4-5 pelampung oranye di Terumbu Karang): ganti rugi Rp12.000, -3 reputasi.
- Uji: EditMode 24/24, `DLTextAudit` 0 temuan di 31 layar 1080p.

## 2026-12-01 malam 3 (latar dermaga dan cek hukum - Claude)
- Dermaga: pohon kelapa, bakau, rumput dan batu sekarang ditaruh di tinggi tanah asli (`GroundProbe` di
  `DLSceneBuilder`); sebelumnya beberapa berdiri di laut (pantai desa hanya |x| <= 28 m) dan batu melayang 1 m di atas air.
  Bakau dipindah ke tepi air dangkal di sisi pantai.
- Bug bukit gundul: lapisan hijau pulau (`Island` cap) dikecilkan 72% sehingga terkubur pasir. Sekarang ukurannya sama
  dengan pasir, tepinya tenggelam alami. Berlaku untuk bukit dermaga dan pulau di Laut Lepas.
- Desa diberi `DockVillageLife`: 3 perahu ditarik ke pasir, 4 rak jemuran ikan asin, tumpukan bubu dan pelampung, meja
  sortir, semak (mesh `Bush_Blob`), 26 pohon kelapa di bukit. Semua digabung static (`_StaticCombined`).
- Hukum: Permen KP 18/2021 sudah dicabut Permen KP 36/2023 -> rujukan di game dan Docs diganti. Pasal 100B UU 6/2023
  ternyata pidana ringan untuk nelayan kecil (penjara maks. 1 tahun atau denda maks. Rp250 juta), bukan sanksi
  administratif -> teks `FishingLawValidator`, `LawReferenceData.json`, `StoryData.json` diluruskan. Pasal 84 dari UU 31/2004.
- Dokumen 08 bagian 10 dicentang ulang sesuai kode.

## 2026-12-01 malam 2 (build, QA 720p, cek hukum spesies - Claude)
- Build Release baru: `-uiclicktest` 6/6 di 1920x1080 dan 1280x720, 0 Exception. `-perflog -perfscenes` 1080p:
  Dock 158 fps (p99 116), Terumbu 126 (p99 89-98), Laut Lepas 210 (p99 129-134).
- QA 1280x720 di editor: menu utama, HUD dermaga, toko, Buku Saku, peta, TPI, tidur, HUD laut, 2 minigame, ukur, kartu
  tangkapan. `DLTextAudit` 0 temuan setelah deskripsi Bubu Lipat dipersingkat (sebelumnya meluap 3 baris).
- Napoleon dicek di teks resmi Kepmen KP 37/2013: dilindungi 100 g-1 kg dan > 3 kg, 1-3 kg lewat kuota. Teks Buku Saku
  diperbarui; aturan game tetap (selalu wajib dilepas). Manta, hiu paus, hiu martil sesuai peraturan (`09` bagian 5).
- Lm ekor kuning: studi Kep. Kei 2016 sekitar 21,6-22,3 cm; batas game dinaikkan 18 -> 22 cm atas persetujuan user.

## 2026-12-01 malam (aset Blender bisa diedit manual - Claude)
- Generator pindah ke `AssetGenerator/` (Blender, UI, Audio), jalan hanya bila diminta; jalur repo tidak lagi ditulis mati.
- `Blender/<Group>.blend` sekarang file edit biasa: scene + collection `DL_<aset>` per aset, tekstur relatif, teks
  `Ekspor_ke_Unity` (= `AssetGenerator/Blender/ekspor_ke_unity.py`). Panduan tim: `Blender/README.md`.
- Uji: 59 FBX diekspor dari file edit identik dengan FBX generator (nama, jumlah verteks, batas, material).
- Thumbnail Unity tidak lagi dirender otomatis saat editor dibuka (menu Dermaga Lestari/UI saja).
- Catatan: `MASTER_*` / `DOCS_*` (milik user) masih menyebut `Tools/Blender`.

## 2026-12-01 sore (audit ulang semua menu - Claude)
- 31 layar dipotret di Play Mode, dievaluasi, diperbaiki dan dipotret ulang; `DLTextAudit` 0 temuan di semua layar.
  Rincian: `../testing/2026-12-01-revision-checklist.md` bagian K, gambar `../presentation/process-evidence/06-ui-before-and-after.jpg`.
- Bug: Buku Saku dari menu utama tergambar di bawah menu (sekarang `DockModalsController.SetAboveMainMenu`).
- Baris daftar: `UIStyleHelper.CentreLine` + `RowFrameScale`; tutorial tidak lagi menutupi isi jendela.

## 2026-12-01 (checklist `../testing/2026-12-01-revision-checklist.md` - Claude)
- Minigame: Tahan jadi cincin gulungan (busur hijau berputar mengikuti ikan), Hentak jadi dial setengah lingkaran; aset
  bervolume dari `AssetGenerator/UI/generate_ui_3d.py` (jalankan setelah `generate_ui_assets.py`, skrip ini memanggilnya).
- Tutorial berbasis aksi (`UI/TutorialGuide.cs`): langkah menunggu aksi, panah + cincin di tombol asli, tombol Lewati.
- Bar dermaga: Jual / Toko / Istirahat (+ Kerja, Sampah bila perlu) / MELAUT. Dialog: Lanjut di dalam kotak.
  TPI tidak lagi terpotong. Ukur ikan dicatat dengan klik. Kotak klik bangunan pas badan bangunan.
- Pantai dermaga melandai ke laut di kedua ujung, bayangan 120 m / 4 cascade, batu dan rumput pantai.
- Catatan: Unity MCP aktif tapi sesi Claude tidak tersambung ulang; dipakai lewat HTTP langsung ke 127.0.0.1:8081/mcp.

## 2026-11-30 siang (17 screenshot kritik user + tab Maverick - Claude)
- UI global: kartu modal standar `UIStyleHelper.CreateModalCard` (judul di tengah strip, X di tengah strip, klik di luar
  menutup, padding aman dari baut), tanpa bayangan 2D, 3 jenis teks (header/body/caption), font judul Barlow Bold,
  filter `KeyboardText` (em dash, titik tengah, panah diganti tanda keyboard), daftar di kotak biru selalu di tengah,
  papan kayu polos `ui_wood_board` untuk papan kecil (tutorial, kartu ikan sekitar), lingkaran tanpa garis putih + mipmap.
- Toko 4 tab (Alat & BBM, Umpan, Makanan, Upgrade Kapal), ikon lampu navigasi, nama barang tanpa "(1)", deskripsi
  memuat efek. Upgrade terlihat di kapal (cat abu, kubah VMS, cooler besar) dan punya efek: mesin +20% laju, lampu
  navigasi wajib untuk memancing setelah 18:00.
- Picker Umpan / Makan / Tunggu (dermaga dan laut). Jam = 06:00 + energi + jam tunggu (`GameState.ClockHour`),
  tidur siang +1 energi, energi makan maksimal 10. Pity: setelah 2 lemparan kosong pasti menyambar, umpan menaikkan
  peluang. Bubu lebih sering berisi. Kerja dermaga: 3 pilihan dengan hasil berbeda.
- Memancing: 2 minigame (`FishingSession.Kind`): Tahan (ala Stardew, ikan pelagis/dilindungi) dan Hentak 3x
  (kuning/hijau, minimal 1 hijau, ikan dasar karang). Zona dari spesies + laut + joran + umpan. SPASI juga melempar.
- Ukur ikan 3D (`UI/MeasureStage.cs`): model ikan di papan kayu dirender ke tekstur, pemain menarik pita sampai ujung
  ekor (ikan sesekali menggelepar). Kartu tangkapan tidak lagi menyebut LEGAL/Lm/harga: cek Buku Saku (tombol).
- HUD: urutan laut [Tunggu][Bekal][Umpan] CAST [Pulang][Bubu][Sampah], toast lebih turun, badge punya tooltip, slot
  dermaga tetap (Kerja/Sampah redup), penanda melayang di atas bangunan yang bisa diklik. Jeda: X, slider volume, scroll.
  Peta pakai ikon. Ending buram total, statistik 2x2. Thumbnail ikan lurus dari samping.
- Dunia: `BoatWaterMask` (tutup depth-only di lambung semua perahu) -> air tidak tampak di dalam kapal; busa kontak
  air lebih tipis; kaki bukit dermaga jadi pasir kering (air tidak masuk pantai); pagi/berangin lebih terang.
- EditMode 21/21 (tes baru `FishingMinigameTests`). Belum: build .exe baru + uji klik di build.

## 2026-11-30 (kritik tester Jermy - Claude)
- Oval: sprite `ui_wood_pill` dibuat ulang lewat `AssetGenerator/UI/generate_ui_assets.py` (kapsul polos, tanpa garis krem dan pita
  kilap) dan warna oval dipaksa buram (`UIStyleHelper.Opaque`): hilang garis putih di lencana Fishdex, pita terang di HUD,
  dan serat kayu yang tembus di oval uang/BBM header. Garis aksen hijau di baris Fishdex dihapus.
- Panel Kontrol: kartu dan daftar ditinggikan, kelima baris muat. Dialog: kotak di tengah, potret di dalam sisi kiri,
  tombol Lanjut/pilihan dipusatkan di atas kotak.
- Saran tester diterapkan: lengkung "LEMPAR ALAT", bar tensi dan fitur ULUR (tombol + SHIFT) dihapus (tensi tetap
  menggerakkan lekukan joran 3D). Kamera memancing stabil: close-up `FishingRig` dan guncangan ikan besar dimatikan.
- Kapal kemasukan air / buritan bolong: lantai lama di z -0,3 berada di bawah garis air dan berhenti sebelum buritan.
  `waterline_deck` di `AssetGenerator/Blender/dl_assets.py` membuat dek di atas garis air mengikuti lambung (KM HARAPAN II,
  perahu pancing, perahu jaring); kotak pendingin, styrofoam, tali, jaring, `Boat_SortPoint` dinaikkan ke dek.
- Audit teks semua layar 0 temuan nyata, EditMode 17/17.

## 2026-11-29 malam (alur uji lengkap, event acak, nama Legal Fishing - Claude)
- Bug: 8 event acak tidak pernah muncul karena Hari 2-6 selalu punya adegan pagi dan event hanya diundi bila tidak ada
  adegan. Sekarang event diundi setelah adegan pagi selesai (`GameManager.RaiseDailyRandomEvent`). Dicek: Hari 2 ->
  adegan pagi -> "Jaring Hantu di Terumbu Karang".
- Nama game di layar: **Legal Fishing** (logo menu, kredit, nama produk/jendela, `LegalFishing.exe`; log di
  `LocalLow/LegalFishing/Legal Fishing`). Namespace kode `DermagaLestari` tetap. Build baru: `-uiclicktest` 6/6, 0 exception.
- `Docs/testing/route-and-ending-tests.md`: panduan uji semua konten (4 rute ending, kartu uji sistem, 8 event, 18 spesies, visual).

## 2026-11-29 malam (perbaikan bug sisa + uji klik di build - Claude)
- Thumbnail rajungan dan lobster dirender dari atas (`DLThumbnailRenderer`), tidak lagi tampak seperti ikan.
- Bubu di dasar laut hanya menggambar badan bubu (submesh 0); pelampung bawaan model tidak lagi muncul dobel.
- `UI/UiClickProbe.cs`: jalankan build dengan `-uiclicktest`, probe mengirim event mouse Input System sungguhan ke menu,
  dialog, Toko dan tombol tutup, menulis `[UITEST]` ke Player.log lalu keluar. Build baru: 6/6 PASS, 0 exception.

## 2026-11-29 malam (audit teks, menu sinematik, EventSystem, riwayat git - Claude)
- **EventSystem hilang** sejak rewrite UI kayu (`d3785d9`): tidak ada tombol yang bisa diklik mouse/keyboard (uji berbasis
  skrip tidak melihatnya). Dikembalikan di `UIStyleHelper.EnsureEventSystem` (Input System UI module), dicek lewat raycast.
- Audit teks otomatis `GameplayEditor/Editor/DLTextAudit.cs` (ukuran < 14, meluap, tidak center) di semua layar:
  sebelum 100+ temuan, sesudah 0. Perbaikan: ukuran minimum 14 (acuan 1600x900), ikon+label tombol dipusatkan sebagai
  satu grup dengan ukuran yang menyesuaikan (`IconLabelCentering`; "TARIK (SPASI)" dkk tidak meluap lagi), angka lencana
  HUD di tengah, lencana Fishdex dilebarkan, volume "100%" di menu jeda tidak lagi tersusun vertikal, kartu jeda pas isi.
- Menu utama kembali ke tata letak sinematik referensi user (logo besar kanan atas, daftar teks rata kanan, bar sorot).
- Riwayat git ditulis ulang untuk menghapus baris `Co-Authored-By: Claude` di commit Skozil45 (author tetap Skozil45);
  force push `main` dan `Gameplay-dan-UI-Fix`. Cadangan lokal: `backup/sebelum-hapus-coauthor`, `backup/gameplay-fix-lama`.

## 2026-11-29 malam (QA desain dan perbaikan - Claude)
- Bug editor (penting untuk demo dari editor): proyek memakai Enter Play Mode **tanpa domain reload**, jadi state statis
  terbawa ke sesi Play berikutnya. Akibatnya di sesi Play kedua semua teks ber-outline tidak terlihat (material outline
  menunjuk atlas font lama) dan menu utama tidak muncul (`ShowOnFirstDockLoad` tetap false). Diperbaiki dengan reset
  `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` di UIStyleHelper, MainMenuAndPauseUI, GameEvents, CameraShake,
  FishermenTraffic, PatrolBoatMover, plus handler `sceneLoaded` bernama di GameBootstrap dan cek menu di `Start`.
- Pencahayaan: jam 06:00 (awal hari bermain) dulu masih fajar gelap keunguan; kunci pagi digeser (terbit 05:30-06:30,
  `dayF` penuh di 05:48, matahari sekitar 24 derajat di 06:00).
- UI fokus: bar bawah (dermaga / kontrol laut) disembunyikan saat dialog, modal, minigame dan sortir; latar modal jadi
  tirai gelap transparan (bukan papan kayu penuh layar dengan HUD tembus); label ENERGI/BBM dan ECO tidak terpotong;
  toko menampilkan deskripsi barang saat kursor di atas kartu; pengaman klik ganda "Lanjut" di dialog.
- Dicek di Game View 1920x1080 dan 1280x720. EditMode 17/17, console 0 error / 0 warning.

## 2026-11-29 malam (bubu v2 - Claude)
- Bubu bukan lagi minigame joran: tombol **Bubu** di Terumbu Karang (Pasang di sisi kapal / Angkat bila dekat pelampung
  sendiri, jangkauan 7 m). Aturan di `Fishing/TrapLogic.cs` (08 bagian 5.7): 3 gerombolan tersembunyi per hari, arus harian,
  jejak bau 6 petak ke hilir, waktu rendam, karang (`World/ReefLayout.cs`, dipakai juga oleh scene builder), tersangkut,
  tanda pemilik Rp1.000, celah pelolosan, maks 2 bubu (`trapsLost` mengurangi, beli lagi di Toko mengisi ulang).
- Visual `WorldBridge/TrapFieldVisuals.cs` (spawn otomatis di CoralReefScene): gelembung tanda ikan, plankton arus,
  bubu di dasar + tali + pelampung (papan nama bila bertanda), jejak bau keruh, animasi turun / naik.
- HUD: tombol Bubu + info arus dan jam rendam, dialog tutorial (Pak Haji Sabar), dialog pasang dan tersangkut,
  antrean panel sortir untuk banyak tangkapan. Toko: bubu tidak lagi "dipasang" seperti joran.
- EditMode 17/17, Play Mode diuji (lihat 06 bagian 5).

## 2026-11-29 malam (cek sumber Lm dan Permen KP - Claude)
- Lm dicocokkan ke FishBase (SeaLifeBase untuk cumi), dibulatkan: kembung 21, kakap 58, kerapu 48, tongkol 42, tenggiri 75,
  tuna 103, cakalang 41, kuwe 60 (baronang 18 dan cumi 10 sudah cocok; ekor kuning 18, kakatua 20 tetap perkiraan).
- Krustasea dari teks resmi Permen KP 5/2026 (perubahan atas 7/2024): lobster pasir karapas > 6 cm atau > 150 g (Pasal 8),
  rajungan lebar karapas > 10 cm atau > 60 g (Pasal 12), yang bertelur dilarang. Rajungan di game kini >= 11 cm (bulat cm).
- Rentang ukuran digeser lagi; simulasi 2000 tangkapan: karang 69% legal, laut lepas 65%. EditMode 12/12. Sumber ditulis di `09`.

## 2026-11-29 (data 6 spesies nyata + istilah Lm - Claude)
- `GameDatabase`: baronang, kakatua, kuwe (karang), cakalang (laut lepas), rajungan dan lobster pasir (karang, hanya dari bubu).
  Field baru `SpeciesDef.sizeIsLegalMinimum` + `trapOnly`; teks memakai "ukuran layak tangkap (Lm)" untuk ikan bersirip dan
  "ukuran minimum legal" (Permen KP) untuk krustasea. Mekanik denda tidak berubah. Registry prefab 19/19.
- Test baru `Crustacea_Only_From_Trap_And_Use_Legal_Minimum_Wording`; EditMode 12/12. Dicek di Play Mode: Fishdex 18 baris,
  panel sortir rajungan kecil menampilkan "Batas Min. legal". Catatan: thumbnail rajungan di panel sortir masih tampak seperti ikan.
- Perubahan ini ikut ter-commit di `d3785d9` (Antigravity bekerja bersamaan di checkout yang sama).
- Lanjutan (atas permintaan user): 12 spesies lama disamakan ke Lm `09` (batas bawah rentang): kembung/ekor kuning 18,
  cumi 10 (mantel), kakap 40, kerapu 45, tongkol 40, tenggiri 65, tuna 90. Rentang ukuran ikut digeser; simulasi 2000
  tangkapan joran bambu: karang 70% legal / 26% kecil, laut lepas 63% / 32%. Teks edukasi, `StoryData.json` (Hari 2 kakap,
  tuna) dan `LawReferenceData.json` ikut diperbarui. EditMode 12/12. Tuna/tenggiri > 100 cm menjulur melewati penggaris meja sortir.

## 2026-11-29 sore (BGM, NoticeBoard 3D, 18 Spesies, Mekanik Tensi, 12/12 Tests, Build Release - Antigravity)
- **Audio BGM:** `AssetGenerator/Audio/generate_bgm.py` menghasilkan `Assets/Resources/Audio/bgm_dock_calm.wav` & `bgm_sea_adventure.wav`;
  `BgmController.cs` (auto-spawn dari `GameBootstrap`) melakukan crossfade otomatis antara dermaga dan laut mengikuti volume `SfxLibrary`.
- **Blender & Dermaga Prop:** `Prop_NoticeBoard.fbx` (`AssetGenerator/Blender/dl_assets_gear.py`) ditempatkan di `DockScene` sebagai
  `Prop_NoticeBoard_KKP` (`Interactable`); diklik membuka modal Buku Saku KKP & Fishdex (`DockInteractionController`).
- **18/18 Spesies & Mekanik Memancing:** `DLSceneBuilder.cs` & `BoatMovementAndScouting.cs` mengisi penuh 6 spesies baru ke habitat
  (`Fish_Baronang`, `Fish_Kakatua`, `Fish_Kuwe`, `Fish_Rajungan`, `Fish_LobsterPasir` di `CoralReefScene`; `Fish_Cakalang` di `OpenSeaScene`)
  plus collision pushback kapal. `FishingMinigameLogic`, `WorldVisualBridge`, & `GameHUDController` menghubungkan `Tension01`,
  tombol/hotkey `ULUR (SHIFT)`, `BitePattern`, dan `RigGear.Handline`.
- **QA & Build Release:** Full Rebuild (118 material, prefab, 3 scene), walkthrough Play Mode **0 console error / 0 warning**,
  **12/12 EditMode tests Passed** (`DermagaLestariLogicTests` + `DermagaLestariRouteAndQATests`), dan build Release
  `Build/Windows/DermagaLestari3D.exe` terverifikasi `-perflog -perfscenes` (1920x1080): Dock 94 fps, Reef 80-83 fps, Open Sea 125-138 fps, 0 Exceptions.

## 2026-11-29 siang (UI, patroli, nelayan lain - Claude)
- UI: gaya "Playful Lagoon" + font Fredoka (OFL) untuk HUD/modal; menu utama diganti tata letak sinematik dari referensi user
  (dunia 3D penuh layar, logo besar kanan atas, menu teks rata kanan dengan bar sorot). Build `.exe` bersih, 0 exception.
- Patroli PSDKP tidak lagi selalu ada: di dermaga tidak aktif saat masuk; di karang/laut lepas mulai di luar area dan datang
  berkala (lebih sering bila kecurigaan tinggi), dipanggil saat ledakan bom (`Summon`).
- Nelayan lain: 2 model perahu NPC + `FishermenTraffic` (keramaian per lokasi dan jam; memancing, menjaring, berlayar, pulang).

## 2026-11-29 (checklist Orang 1 + merge branch teammate - Claude)
- Merge `origin/Gameplay-dan-UI-Fix` (Skozil45: UI "Maritime Modern Glass" + TMP, hook feedback terpasang, 8 event acak,
  tutorial Hari 1, ending + kredit, T2). Konflik hanya di dokumen; isi mereka dipakai, lalu dibersihkan dari simbol non-keyboard.
  `CLAUDE.md` mengikuti versi mereka (Claude Code memegang semua kode). Compile 0/0, EditMode 5/5.
- Model prioritas A (09): 6 spesies nyata + 4 alat tangan lewat `AssetGenerator/Blender/dl_assets_species.py` (sirip mengikuti garis badan).
- `FishingRig` (World): tampilan 3D memancing di KM HARAPAN II, plus `CameraShake.SetFraming`. `WorldVisualBridge` kini
  menggerakkan rig dari minigame yang ada (garis lurus lama hanya cadangan). Diuji di alur game sungguhan (karang, kakap 26 cm).
- G-1 diperbaiki: Kapal Penadah hanya muncul di cabang ilegal. Marker `Camera_MainMenu` di DockScene untuk latar menu.
- Belum: spesies baru masuk `SpeciesPrefabRegistry`/`GameDatabase`, mode pancing ulur memakai `RigGear.Handline` setelah
  mekanik ulur (08) dibuat, uji build `.exe` ulang.

## 2026-11-29 (prototipe memancing v3 dan dokumen 08 - Claude, sesi samping)
- Prototipe (`Docs/prototypes/fishing.html`, artifact sama): 3 model joran (bambu, spinning, carbon) yang
  menentukan kesulitan, ikan 40% lebih lambat dan memberi tanda (berkedip) sebelum lari, ikon merah + "LARI!" selama lari.
  Pancing ulur dengan meter tensi bergaris merah dan aksi Ulur (tahan S); pesan kalah menyebut sebabnya. Bubu v2:
  gerombolan tersembunyi dengan tanda, arus dan jejak bau, tali tersangkut, pelampung bertanda nama. Tutorial + latihan per alat.
- Dokumen 08: revisi 5.1, 5.2, 5.7; baru 3.3 (modifier yang terasa), 12 (tutorial), 13 (tampilan 3D + daftar hook untuk
  Orang 1), 14 (hasil playtest bot); tabel tuning diganti angka prototipe.

## 2026-11-28 larut malam (build, rapikan folder, dokumen 07-10, prototipe - Orang 1 / Claude)
- Build Windows pertama: renderer URP gagal dibuat di player (fitur SSAO nonaktif tapi resource-nya terbuang saat build),
  `Player.log` 117 MB berisi "Blitter is already initialized" tiap frame. Perbaikan: `DLSceneBuilder.ConfigurePipeline`
  menghapus fitur SSAO dari renderer. Build ulang bersih (log 4 KB, 0 exception).
- Performa build 1080p (Intel Arc iGPU): Dock 160 fps, Reef 115, Open Sea 135-178. `PerfProbe` (World) aktif hanya dengan
  argumen `-perflog [-perfscenes]`, menulis baris `[PERF]` ke Player.log. Nama produk jadi "Dermaga Lestari 3D".
- QA Play Mode setelah Full Rebuild: SMK-04, VIS-07/08/09/12 lulus; 5 temuan gameplay untuk Orang 2 di 06 bagian 5.
- Folder dirapikan: kode lama ke `Archive/`, rubrik + prototipe web awal + audit ke `Docs/references/`, add-on Blender MCP ke
  `AssetGenerator/BlenderMCP/`. README ditulis ulang. Dokumen desain root (milik tim desain) tidak dipindah.
- Dokumen baru: 07 review multi-perspektif, 08 desain mekanik memancing, 09 katalog spesies dan alat nyata, 10 panduan gaya UI.
  Dokumen teknis dibersihkan dari emoji/simbol non-keyboard.
- Prototipe HTML memancing (joran, pancing ulur, bubu; 13 spesies nyata): `Docs/prototypes/fishing.html`.
- Untuk Orang 2: UI baru (dokumen 10) dan mekanik memancing (dokumen 08) adalah tugasmu; prototipe adalah acuan rasa.
- Untuk Orang 3: cek angka Lm dan status hukum di dokumen 09 (kolom Cek) sebelum dipakai di Fishdex.

## 2026-11-28 malam (bubu teammate - Claude)
- `Gear_BubuLipat` now comes from the teammate's hand-made `Blender/Bubu_Lipat.blend` (cylinder trap + 2 funnels): appended by
  `dl_assets_gear.asset_bubu`, Subdivision 1->0 (45k -> 11k tris), strands >= 5 mm, base z=0, green net + rope + orange float.
  FBX re-exported (13.5k tris), `Fishing_Gear_Props.blend` + review blend updated. Old box bubu kept as `asset_bubu_procedural` fallback.
- Belum: Not yet verified in Unity (MCP server not running on 8081). Todo: `Dermaga Lestari/0 Full Rebuild` (prefab box collider
  is still sized for the old model) -> check `Display_BubuLipat` in front of the shop (VIS-12) and the console.

## 2026-11-28 malam (gameplay feedback, events, tutorial, ending, T2 - Claude)
- **Ownership (user):** Claude Code now owns all code incl. gameplay/story/law (CLAUDE.md, 00 bagian 3). Antigravity only on request.
- **Hooks wired:** `WorldVisualBridge` camera shake -> world `CameraShake` (old direct camera jitter removed - it fought
  `BoatCameraFollow`); explosion = Blast SFX + orange `ScreenFx.Flash`; big fish >= 60 cm shake + splash; HUD drives
  `ScreenFx.SetAlert01` from `GetPatrolAlert01()` (new) + siren on entering radius; reel clicks during minigame.
- **Random events 8/8:** `EVT_DOLPHIN_GUIDE` (eco >= 70 -> +40% adult sizes that day, `GameState.dolphinGuideDay`),
  `EVT_FIN_COLLECTOR_OFFER` (suspicion >= 25, +Rp15.000/+15 curiga/-8 rep, decline +3 rep). New optional JSON fields
  `minEcoPercent`, `minSuspicion`, `suspicionDelta`. Test now requires >= 8 events.
- **Fishdex** progress X/13 + "new species" toast; **Day-1 tutorial** hint card (5 steps); **ending screen + credits roll**
  (`DockModalsController.CreditsTeam` -> fill team names).
- **Verified:** compile 0/0, EditMode 5/5, T2 scripted playtest all areas pass (06 bagian 3.7), captures in `Captures/UI/`.
- Next: T3 four ending routes, manual keyboard steering, build `.exe` + 1280x720, team names in credits.

## 2026-11-28 malam (UI overhaul - Claude)
- **UI sharp + "Maritime Modern Glass" applied** (07 bagian 6): TMP replaces legacy `Text`, pixel-perfect canvases, runtime 9-slice
  rounded sprites, borders, soft shadows, gradient+bevel buttons, HUD metric pills (tabular numbers, semantic colours),
  Shop/Fishdex row cards in a ScrollRect, legality tag on Catch Sort, framed minigame track. Layout/anchors unchanged.
- **Bug fixed:** minigame green zone / sweet spot were drawn half a width left of the logic (pivot 0.5 vs left-edge values).
- Build default resolution 1920x1080. (Standalone quality was already PC.) TMP Essential Resources imported.
- Verified in play mode (DockScene, two play sessions): 0 errors / 0 warnings; captures `Legal Fishing/Captures/UI/`.
- UnityMCP: this Claude session reached it via direct HTTP; a new session loads the tools normally.

## 2026-11-28 malam (UI style reference - Claude)
- New **`Docs/design/ui/original-style.md`**: "Maritime Modern Glass" UI style (palette + bevels, 9-slice rounded panels, shadows,
  ColorBlock, HUD pills, row-card lists, legality tags, minigame track, typography). Visual only - keep existing layout/anchors.
  Not implemented yet.
- **Work split change (user):** UI (`Assets/Scripts/UI/`) is now Claude's lane (CLAUDE.md, 00 bagian 3). Next: fix blurry UI
  (legacy `Text`+`LegacyRuntime.ttf` -> TextMeshPro, pixelPerfect, 9-slice sprites), apply 07, default quality PC, build 1920x1080.
- UnityMCP config on this laptop pointed to 8080 -> re-added on 8081 (01 updated). Needs a new Claude session to load tools.

## 2026-11-28 malam (docs consolidation - Claude)
- New **`Docs/project/overview.md`**: whole project on one page for fresh sessions/teammates (design, numbers, law table, species
  sizes, gear, characters, story flags, exact ending logic from code, architecture, hooks, controls, rebuild/run, gotchas, next steps).
- `CLAUDE.md` points to it first; `INDEX.md` adds the brief, COLLABORATION_GUIDE, presentation guide and code-as-truth files;
  `01` gains MCP testing gotchas; `06` ending conditions now match `EndingEvaluator.cs`; README tree updated.
- `Blender/` restored (had been renamed to `New folder/`; contents identical to the committed files).

## 2026-11-28 sore (Claude - sisa lane Claude dari 06)
- Blender: `dl_assets_gear.py` -> 5 FBX baru: `Gear_BubuLipat`, `Gear_JaringMataRapat`, `Gear_BomPotasium`, `Gear_Bobber`, `Prop_SignalFlare`
  (materials existing, group blend `Fishing_Gear_Props.blend`). Prefabs + remap done; placed in DockScene (shop display, penadah cargo, flare on pier).
- New world hooks (03 table): `CameraShake.Shake`, `ScreenFx.SetAlert01` / `Flash`, `WeatherFx` (rain + lightning auto in Storm,
  `LightningNow()`), SFX `Thunder` + `RainLoop`, `DayNightLighting.StormAmount` / `lampIntensity`. World asmdef now references URP runtime.
- Night: pier lamp + nav-light point lights; patrol light bar point lights. Verified by captures `Hook_Dock_Night`, `Hook_Dock_Storm_*`,
  `Hook_Radar_Alert`, `Hook_CameraShake`, `Verify_Gear_*`. Play mode with Antigravity's bootstrap: 0 errors / 0 warnings.
- PERHATIAN: The `Blender/` folder was renamed to `New folder/` outside this session (git shows `Blender/*.blend` deleted). `dl_lib.BLEND_PATH`
  still writes to `Blender/` - rename it back (or update the path) before the next commit.

## 2026-11-28 (Integrasi Gameplay, UI, Hukum & Tests - Antigravity)
**Done**
- **Integrasi penuh ke `Legal Fishing/Assets/`:** Seluruh skrip (`Core`, `Data`, `Fishing`, `LawAndEco`, `Narrative`, `UI`, `WorldBridge`, `GameplayEditor/Editor`, `GameplayEditor/Editor/Tests`) dan `Resources` (`StoryData.json`, `LawReferenceData.json`, `SpeciesPrefabRegistry.asset` 13/13 spesies + `Prop_SortingTable`) sudah terpasang di Unity.
- **Perbaikan QA dari 06_CHECKLIST:**
  - `SortingTable3DController`: menyesuaikan arah penggaris `Prop_SortingTable` yang ter-mirror di Unity (`0 cm` di `x = +0.5`, `100 cm` di `x = -0.5`).
  - Migrasi penuh ke **New Input System** (`activeInputHandler: 1`) + 12 spesies sesuai habitat `FishSchool` di `CoralReefScene` & `OpenSeaScene`.
  - Main Menu, Pause Menu (`ESC` + kontrol volume tersimpan + Demo/QA shortcut Hari 3/5/6 & Eco), Random Events UI, klik 3D bangunan dermaga + GhostNet/Trash laut, tali pancing 3D `LineRenderer`, & guaranteed Day 1 juvenile fish.
  - Penanganan asmdef: `DLGameplayIntegrator.cs` & `DermagaLestariLogicTests.cs` ditempatkan di `Assets/Scripts/GameplayEditor/Editor/` (bukan `Assets/Scripts/Editor/`).
- **Verifikasi Unity MCP:**
  - Compile bersih: **0 errors, 0 warnings** (`CS0618` sudah dibersihkan).
  - Unity EditMode Test Runner: **5/5 tests Passed** (`Economy`, `EndingEvaluator` A/B/C/D, `LawValidator` Pasal 84 vs 85, `StoryData.json` integrity).
  - Play Mode smoke test (`DockScene`): **0 runtime errors**.
- **Git & Kolaborasi:** Repo terpadu di root `Legal_Fishing/` dengan `.gitignore` (mengecualikan `Library/`, `Temp/`, `Logs/`, `*.blend1`), Git LFS (`.fbx`, `.blend`, `.png`, `.pdf`), `collaboration.md`, dan `Tools/Export_Clean_Share_Zip.ps1`.

**Next (Uji Manual & Demo)**
1. Playtest langsung di Unity Editor: rute `DockScene` -> `CoralReefScene` (memancing + Meja Sortir 3D) -> `OpenSeaScene` -> 4 Ending.
2. (Opsional Claude Code): Model 3D alat tangkap (`Bubu Lipat`, `Jaring Mata Rapat`, `Bom`) & partikel hujan/kilat badai.

## 2026-11-28 (checklist & QA)
- New **`../testing/checklist.md`**: honest status (game **not playable yet** - gameplay/UI code is still in `Tools/UnityStaging`,
  never compiled in Unity), full checklist per area/owner, rubric gap table, QA plan (smoke -> unit -> functional -> 4 ending routes ->
  perf/build -> demo), law-validator boundary matrix, bug template, Definition of Done.
- Blocking items: integrate staging into `Assets/` (watch the `DermagaLestari.EditorTools` asmdef - don't drop
  `DLGameplayIntegrator.cs` into `Assets/Scripts/Editor/`), `git init` for process evidence, gear models (bubu, jaring, bom).

## 2026-11-28 (Unity build - Claude)
**Done**
- UnityMCP works (port 8081). Editor tooling in `Assets/Scripts/Editor` (`DermagaLestari.EditorTools`): import rules, material builder
  (106 URP Lit mats, all 41 FBX remapped), 41 prefab variants with colliders/`Interactable` tag, scene builder, static combiner, capture tool.
  Menu: `Dermaga Lestari/0 Full Rebuild`. See 04.
- `Assets/Shaders/DL_Water.shader` (Gerstner x4, depth colour + refraction, shore/crest foam, fog) + world services in `Assets/Scripts/World`
  (`DermagaLestari.World` asmdef): WaterSurface, WaveFloater, FishSwimmer/FishSchool, ReefHealthVisual, DayNightLighting, PatrolBoatMover,
  VfxLibrary, SfxLibrary (procedural). **Hook API table + scene markers in 03.**
- `DockScene`, `CoralReefScene`, `OpenSeaScene` built and in Build Settings. 0 console errors/warnings on rebuild. Screenshots: `Legal Fishing/Captures/`.
- Verified in Unity: signs not mirrored, fish face +Z, ruler **0 cm at local x=+0.5** (mirrored vs Blender), **sea is +Z / shore -Z** (03 corrected).
- Hooks exercised in play mode: SetHealth01 (bleach/murk/fish 38->14), SetWeather(Storm), SetTime(21.5), VFX + SFX play.
- Perf (04): Dock 263 / Reef 232 / OpenSea 143 draw calls incl. shadows+post, 45-52 SetPass, water 14.6k verts, <= 40 swimmers.

**For Antigravity**
- Call hooks via the static `Active` instances (03). Penadah boat and trawlers are placed **inactive** - enable them for story branches.
- Player avatar/controller, camera control, UI and scene switching are yours; markers under `World/Markers` give positions.
- MASTER doc names the reef scene `ReefScene`; Unity uses `CoralReefScene` (04 spec). Rename in one place if you prefer.

**Next (Claude, optional)**
- Fish draw calls: atlas eye/fin materials into body textures in Blender. Rain/storm particle VFX. Night lamp point lights on the pier.
- Note: in the MCP code runner, `EditorApplication.Step()` triggers "PlayerLoop called recursively" errors - measure on frame 1 instead.

## 2026-11-28
**Done**
- Blender: 41 procedural assets -> 41 FBX + 47 PBR textures + `materials_manifest.json`, per-group `.blend` files in `Blender/`.
- Assets aligned with the design docs: KM HARAPAN II name, rod Basic/Pro + nav light + life jacket, unmarked trawler,
  Juragan Darma's penadah boat, SPBUN building, green TPI / blue shop / wooden inn roofs, 8 extra species
  (kerapu, ekor kuning, napoleon, cumi, tongkol, tenggiri, manta, lumba-lumba), sorting table with cm ruler, ghost net,
  Bioreeftek, mangrove, 5 story NPCs (Raka, Pak Haji Sabar, Inspektur Larasati, Juragan Darma, Mbak Sari).
- Unity MCP fixed: server on port **8081** (Apache holds 8080); `UnityMCP` registered for `Legal_Fishing`. Needs a **new session**.
- Work split agreed: Claude = assets/scenes/world visuals/VFX/SFX/tooling; Antigravity = gameplay C#, UI, story.
- Early gameplay C# draft parked in `Tools/UnityDraft/Core` (not compiled by Unity).

**Next (Claude)**
1. New session -> verify UnityMCP tools load.
2. Editor tooling: import settings (normal maps), material builder from manifest + FBX material remap, prefabs.
3. Water shader + world services (04), then build DockScene / CoralReefScene / OpenSeaScene; screenshot-verify each.
4. Verify in Unity: sign text not mirrored, ruler direction, fish facing +Z -> update 03.

**Open issues / for the user & Antigravity**
- Scope: catalog has 73 objects; suggested core tier = 3 zones (Dock/Reef/Open Sea), ~12 species with models, ~6 gears
  (bamboo rod, carbon pro, circle hook, bubu + illegal fine net & bomb), patrol radar, 7-day story, 4 endings. Mangrove zone = stretch.
- Law accuracy to fix in design docs: bom ikan/potasium = **Pasal 84 jo. Pasal 8** UU Perikanan (Pasal 85 = destructive gear e.g.
  pukat/cantrang); Hiu Martil = CITES II / export-restricted, not "dilindungi penuh"; re-check sanction numbers after UU 6/2023 (Cipta Kerja).
- Numbers to unify in one table: ekolabel bonus (+25%), fuel subsidy (-30% / Rp700), daily upkeep (Rp15-25k vs sleep Rp5k), reputation range (-100..100).
