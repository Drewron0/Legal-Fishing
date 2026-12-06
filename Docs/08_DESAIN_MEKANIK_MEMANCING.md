# 08 - Desain Mekanik Memancing (per alat, per ikan, per kondisi)

Status: usulan desain, 2026-11-28. Ditulis oleh Orang 1 (dibantu Claude Code) untuk dikerjakan terutama oleh
Orang 2 (kode gameplay) dengan data dari Orang 3 dan aset dari Orang 1.
Prototipe yang bisa dicoba: `Docs/Prototype/memancing_prototype.html` (buka di browser).

Masalah yang mau diselesaikan (lihat `07_REVIEW_MULTI_PERSPEKTIF.md`): sekarang memancing adalah satu kali tekan
saat jarum di zona hijau, spesies sudah ditentukan sebelum minigame, dan semua alat terasa sama.

---

## 1. Pilar desain

1. **Baca, tebak, putuskan.** Pemain membaca tanda (burung camar, riak, sonar, pola gigitan), menebak ikan apa yang
   menyambar, lalu memutuskan: strike, tunggu, atau lepaskan. Keputusan legal dibuat sedini mungkin, bukan setelah
   ikan sudah di kapal.
2. **Alat beda, permainan beda.** Joran adalah pertarungan tensi. Pancing ulur adalah ritme tangan. Bubu adalah
   perencanaan tempat dan waktu. Jaring adalah pilihan ukuran mata jaring. Alat ilegal cepat dan mudah, tetapi
   berisik dan merusak.
3. **Bisa dikuasai.** Kontrol sederhana (satu atau dua tombol), tetapi ada ruang untuk jago: membaca pola, mengatur
   drag, memilih umpan. Keahlian naik per alat.
4. **Dunia 3D yang bereaksi.** Joran melengkung, tali menegang, ikan terlihat, cipratan, kapal miring. UI hanya
   pendukung tipis.
5. **Nyata dan mendidik.** Spesies, alat, perilaku, dan aturan diambil dari perairan Indonesia (dokumen 09).

---

## 2. Satu trip memancing dari awal sampai akhir

| Tahap | Yang dilakukan pemain | Keputusan menarik | Umpan balik 3D |
|---|---|---|---|
| 1. Persiapan (dermaga) | Pilih loadout: 2 alat, umpan, es, BBM | Bawa es (grade A) atau hemat uang? Kail biasa atau kail lingkar? | Barang terlihat di dek kapal |
| 2. Cari spot | Menyetir, lihat tanda alam dan sonar | Spot ramai tapi dekat patroli, atau spot sepi yang jauh? | Burung camar berputar, riak ikan, warna air |
| 3. Pasang / lempar | Lempar umpan atau turunkan alat | Kedalaman (dasar, tengah, permukaan) | Pelampung jatuh, tali tenggelam |
| 4. Menunggu gigitan | Amati pelampung / ujung joran | Tanda gigitan memberi petunjuk spesies | Pelampung bergetar, ujung joran mengangguk |
| 5. Strike | Tekan tepat waktu | Terlalu cepat: umpan lepas. Terlalu lambat: ikan lepas | Joran menyentak, cipratan |
| 6. Bertarung | Minigame sesuai alat | Tarik keras (cepat tapi tali bisa putus) atau sabar (aman tapi ikan bisa ke karang) | Joran melengkung, tali bergetar, ikan muncul |
| 7. Mendaratkan | Pakai serok atau ganco | Ikan besar butuh serok; ganco merusak ikan yang mau dilepas | Ikan diangkat ke dek |
| 8. Sortir | Ukur di meja sortir 3D, cek Fishdex | Simpan atau lepas? Ikan di bawah Lm lebih baik dilepas | Ikan di samping penggaris |
| 9. Simpan | Masuk palka berisi es | Palka terbatas: simpan ikan bernilai saja | Palka terisi |

---

## 3. Sistem modifier (yang membuat setiap lemparan berbeda)

Setiap lemparan menghitung **peluang spesies** dan **parameter pertarungan** dari gabungan modifier di bawah.
Spesies **tidak** diundi sebelum gigitan; ia diundi saat gigitan terjadi dari daftar ikan yang cocok dengan kondisi.

### 3.1 Modifier dan pengaruhnya

| Modifier | Pilihan | Pengaruh |
|---|---|---|
| Zona | Karang, Laut lepas, Mangrove (tier 2) | Daftar spesies yang mungkin |
| Kedalaman | Permukaan, Tengah, Dasar | Pelagis di permukaan/tengah; kerapu, kakap di dasar |
| Waktu | Subuh, Pagi, Siang, Sore, Malam | Banyak ikan aktif saat subuh dan sore; cumi malam |
| Pasang surut | Naik, Puncak, Turun, Surut | Arus saat pasang naik/turun membuat ikan karang lebih aktif |
| Fase bulan | Gelap, Sabit, Purnama | Bulan gelap + lampu = cumi dan ikan teri lebih banyak (prinsip bagan) |
| Cuaca | Tenang, Berangin, Badai | Berangin menaikkan gigitan pelagis tetapi menyulitkan kontrol; badai berbahaya |
| Umpan | Udang hidup, Potongan cumi, Ikan kecil, Jig/umpan tiruan, Tanpa umpan | Setiap spesies punya umpan favorit (tabel di 09) |
| Kail | Kail J kecil, Kail J besar, Kail lingkar | Kail kecil = ikan kecil lebih sering; kail besar = ikan kecil lebih jarang; kail lingkar = ikan lebih mudah dilepas hidup, tangkapan sampingan penyu turun |
| Senar | 10 lb, 20 lb, 40 lb | Batas tensi sebelum putus; senar besar lebih mudah dilihat ikan (gigitan sedikit turun) |
| Stok spesies | 0-100 per spesies per zona | Stok rendah = spesies itu jarang menggigit |
| Keahlian | Level 1-5 per alat | Zona aman lebih lebar, tanda gigitan lebih jelas |

### 3.2 Rumus peluang (titik awal untuk tuning)

```
bobot(spesies) = dasar_zona(spesies)
               x cocok_kedalaman (0 / 0.3 / 1)
               x cocok_waktu (0.5 - 1.5)
               x cocok_umpan (0.4 tidak suka / 1 netral / 2 favorit)
               x pengaruh_kail (ikan kecil: kail besar 0.4, kail kecil 1.3)
               x stok(spesies)/100
               x bonus_spot (gerombolan ikan, burung camar: 1.5)
peluang gigitan per detik = 0.08 x jumlah bobot x pengaruh_cuaca x pengaruh_senar
ukuran ikan = normal(rerata_spesies, sebaran), dipotong [min, maks], digeser oleh ukuran kail
```

### 3.3 Modifier yang terasa, bukan hanya persen (revisi 2026-11-29)

Aturan desain: **setiap modifier wajib mengubah minimal satu dari tiga hal**, dan pemain harus bisa melihat atau
merasakan perubahannya di dunia 3D:
1. **Rasa kontrol** (tombol yang dipakai, ukuran kotak, respons, batas tensi),
2. **Perilaku ikan** (pola gerak, tanda gigitan, kekuatan sentakan),
3. **Keputusan** (pilihan baru yang sebelumnya tidak ada).

Modifier yang hanya mengubah angka tersembunyi (misalnya "+10% peluang") dibuang atau digabung ke modifier lain.

| Modifier | Rasa kontrol | Perilaku ikan | Keputusan baru | Tanda di 3D |
|---|---|---|---|---|
| Model joran (bambu / spinning / carbon) | Ukuran dan respons kotak berbeda (tabel 5.1) | Joran lentur meredam gerak ikan | Joran mudah tapi lemah vs sulit tapi kuat | Model joran berbeda, kelenturan saat ditarik berbeda |
| Kail lingkar | **Tidak perlu strike keras**: ikan terkait sendiri bila pemain mulai menggulung pelan dalam 1 detik setelah gigitan. Menyentak keras justru membuat kail lepas | Ikan jarang tertelan kail; penyu jarang tersangkut | Kail J (strike cepat, tangkapan sedikit lebih banyak) vs lingkar (lebih ramah, harus sabar) | Bentuk kail melingkar terlihat di kartu ikan; ikan dilepas berenang sehat |
| Umpan hidup (udang, ikan kecil) | Pelampung bergerak sendiri pelan sebelum gigitan | Tanda gigitan lebih jelas dan lebih agresif | Lebih mahal dan bisa mati bila dibiarkan lama | Umpan terlihat bergerak di air jernih |
| Umpan tiruan / jig | Pemain harus **menggerakkan** umpan (ketuk tombol berirama) agar menarik | Ikan pemangsa (kuwe, tenggiri, cumi) menyambar saat umpan bergerak | Murah dan awet, tetapi butuh keahlian | Jig berkilau dan bergerak naik turun |
| Senar tebal (40 lb) | Batas tensi tinggi | Ikan lebih curiga: gigitan lebih jarang dan tanda gigitan lebih ragu (getar kecil yang berhenti) | Aman untuk ikan besar vs lebih sering dapat gigitan dengan senar tipis | Tali terlihat lebih tebal di 3D |
| Senar tipis (10 lb) | Batas tensi rendah | Ikan berani menggigit | Banyak gigitan tetapi harus sangat hati-hati | Tali hampir tidak terlihat |
| Drag (rem gulungan) | Drag tinggi: progres cepat tetapi tensi naik cepat | Ikan lelah lebih cepat | Diubah di tengah pertarungan (Q/E) | Suara gulungan berbunyi saat tali keluar, putaran gulungan terlihat |
| Arus | Kotak tangkap dan pelampung **bergeser pelan** searah arus; bubu: jejak bau ke hilir | Ikan dasar bersembunyi di balik karang saat arus kuat | Memancing di tepi karang (terlindung) vs di arus (ikan pelagis) | Partikel hanyut, tali miring, pelampung terseret |
| Ombak / cuaca berangin | Kotak tangkap **bergoyang** naik turun; strike window sedikit lebih sempit | Pelagis lebih aktif | Ikan lebih banyak vs kontrol lebih sulit | Kapal oleng, kamera bergoyang, cipratan di haluan |
| Malam | Pelampung tidak terlihat, diganti **pelampung berlampu (stik cahaya)**; tanda gigitan dilihat dari cahaya yang bergoyang | Cumi dan kakap lebih aktif | Membawa lampu kapal (menarik cumi) vs gelap (lebih sulit dilihat patroli) | Stik cahaya hijau di pelampung, lampu kapal menyorot air |
| Kedalaman | Dasar: jeda sebelum gigitan lebih lama, pertarungan lebih panjang (ikan harus diangkat jauh) | Spesies berbeda per kedalaman | Dasar = ikan mahal tetapi risiko tersangkut karang | Tali tenggelam lebih dalam, ikan muncul lebih lama |
| Waktu (subuh, sore) | - | Lebih banyak gigitan dan ikan lebih agresif | Berangkat pagi (BBM, energi) atau siang (sepi) | Warna langit, burung camar aktif |
| Fase bulan | - | Bulan gelap: cumi dan teri mendekat ke lampu | Menunggu bulan gelap untuk cumi | Bulan di langit, ukuran cahaya di air |
| Keahlian per alat | Kotak sedikit lebih besar, telegraph lebih jelas (berkedip lebih lama) | - | Fokus naik level satu alat atau menyebar | Animasi Raka lebih percaya diri |
| Sarung tangan (pancing ulur) | Garis merah naik dari 80% ke 88% | - | Biaya kecil, mengurangi cedera | Tangan Raka memakai sarung tangan |

---

## 4. Tanda gigitan (bite signature)

Pemain melihat pola sebelum strike. Tampil di pelampung 3D, ujung joran, dan garis kecil di UI (opsional).

| Pola | Seperti apa | Spesies yang biasanya | Respons terbaik |
|---|---|---|---|
| Getar cepat | 3-5 getaran kecil cepat | Kembung, ekor kuning, ikan kecil | Strike di getaran ketiga |
| Tarik-diam | Satu tarikan berat, diam 1-2 detik, tarikan kedua | Kerapu, kakap | Tunggu tarikan kedua lalu strike |
| Lari langsung | Tali langsung keluar cepat tanpa aba-aba | Tongkol, tenggiri, tuna, kuwe | Strike segera, siapkan drag |
| Tarik pelan bertahap | Pelampung tenggelam perlahan | Cumi | Angkat pelan, jangan menyentak |
| Berat lambat | Tarikan berat, sangat pelan, tidak berhenti | Penyu, hiu, pari (tangkapan sampingan) | Kendurkan dan potong tali dekat kail (lepas aman) |
| Ketuk-ketuk | Ketukan kecil tidak teratur | Ikan pencuri umpan (baronang kecil) | Abaikan, atau ganti umpan |

Keahlian tinggi memperjelas tanda (getaran lebih kontras, ada suara khas).

---

## 5. Mekanik per alat

Setiap alat punya **fantasi**, **kontrol**, **cara kalah**, **cara modifier mengubahnya**, dan **umpan balik 3D**.

### 5.1 Joran + reel (rod and reel) - "pertarungan tensi"

Direvisi 2026-11-29 setelah playtest: versi pertama terlalu sulit karena ikan bergerak terlalu cepat dan tidak
memberi tanda sebelum lari. Sekarang tingkat kesulitan terutama ditentukan **model joran** yang dipilih pemain.

- **Fantasi:** pemancing sport yang mengatur drag dan bertarung dengan ikan besar.
- **Kontrol:** tahan tombol (Spasi atau klik) = menggulung, kotak tangkap naik. Lepas = kotak turun, ikan boleh
  menarik tali. Q/E = atur drag (rem gulungan).
- **Tampilan:** bar vertikal tipis di samping kapal. "Kotak tangkap" milik pemain naik saat ditahan dan turun karena
  gravitasi. Ikan bergerak sesuai pola spesies. Ikan di dalam kotak = progres naik; di luar kotak = progres turun.
  **Meter tensi** melingkar: menahan saat ikan sedang lari menaikkan tensi.
- **Tanda sebelum lari (telegraph):** setiap kali ikan akan lari atau menukik, ikon ikan **berkedip dan bergetar**
  sekitar 0,45 detik lebih dulu, disertai cipratan kecil di air. Pemain yang jeli melepas tombol tepat waktu.
  Inilah yang membuat pertarungan bisa "dibaca", bukan sekadar refleks.
- **Menang:** progres penuh. **Kalah:** progres habis (ikan lepas), tensi melewati batas (tali putus), atau ikan dasar
  berada di zona karang (15% terbawah) lebih dari sekitar 2,4 detik (tali tergesek karang).
- **Aturan tempo:** ikan kecil butuh sekitar 4 detik di dalam kotak, ikan besar 15-35 detik. Kehilangan progres di luar
  kotak sebanding dengan kecepatan naiknya. Membiarkan ikan lari tanpa menahan hanya mengurangi sedikit progres, karena
  itu memang cara yang benar.

**Model joran (pilihan pemain, menentukan rasa kontrol)**

| Model | Kotak tangkap | Respons kotak | Meredam ikan | Batas tensi | Progres | Untuk siapa |
|---|---|---|---|---|---|---|
| Joran bambu | Besar (0,32) | Pelan: naik 2,0 / turun 1,25 | Kuat: gerak ikan x0,72 | Rendah (x0,85) | x0,9 | Pemula, ikan karang kecil-sedang |
| Spinning | Sedang (0,25) | Sedang: naik 2,5 / turun 1,6 | Sedang: x0,85 | Normal | x1,0 | Serba bisa |
| Carbon + baitcasting | Kecil (0,19) | Sangat responsif: naik 3,3 / turun 2,1 | Tidak meredam: x1,0 | Tinggi (x1,15) | x1,25 | Pemain mahir, ikan besar (kuwe, tuna) |

Seluruh kecepatan ikan juga diturunkan 40% dibanding versi pertama (`FISH_SPEED = 0.6` di prototipe).
Joran bambu menjadi joran awal di game, carbon dibeli di toko. Upgrade terasa sebagai perubahan rasa kontrol,
bukan hanya angka.

- **Pola ikan:**
  - Kembung, ekor kuning (lincah): gerak kecil acak, sesekali melesat pendek dengan tanda kedip.
  - Kakap, kerapu (menukik): sesekali berkedip lalu menukik ke dasar. Tahan agar kotak menutupi ikan; menggulung
    saat ikan di dalam kotak ikut mengangkat ikan keluar dari zona karang.
  - Tenggiri, tongkol, cakalang, tuna, kuwe (pelari): bergantian antara diam dan lari panjang ke ujung bar.
    Saat lari, lepaskan tombol. Ujian kesabaran dan stamina.
  - Cumi (lembut): gerak pelan, tetapi batas tensi rendah. Tarik halus.
- **3D:** lihat bagian 13.

### 5.2 Pancing ulur (handline) - "ritme tangan"

Direvisi 2026-11-29 setelah playtest: aturan lama ("jangan menarik saat sentak") membingungkan. Pemain terus kena
"tali menyayat tangan" tanpa tahu apakah karena terlalu banyak atau terlalu sedikit menarik. Sekarang ada **satu
aturan yang terlihat**: jaga tensi di bawah garis merah.

- **Fantasi:** nelayan tradisional dengan gulungan tali di tangan, merasakan ikan lewat jari.
- **Kontrol:**
  - **Tarik:** A dan D bergantian. Setiap tarikan menggulung tali (progres naik) dan **menambah tensi**.
    Menekan tangan yang sama dua kali = tali selip (tidak ada progres, tensi sedikit naik, tulisan "SELIP").
  - **Ulur:** tahan S (atau tombol Ulur). Tali dilepas sedikit: tensi turun cepat, progres turun pelan.
  - Saat diam, tensi turun pelan dengan sendirinya.
- **Meter tensi** vertikal dengan **garis merah di 80%**, plus bar tipis progres tali. Warna meter: hijau aman,
  kuning mendekati garis, merah lewat garis.
- **Sentak ikan (diumumkan dulu):** ikan bergantian tenang dan menyentak. Sekitar 0,5 detik sebelum menyentak, tali
  **bergetar** (tulisan "TALI BERGETAR"). Saat menyentak, ikan menambah tensi dengan cepat. Pemain yang mengulur
  selama sentakan aman; yang tidak, tensinya lewat garis merah.
- **Kalah dan sebabnya selalu disebut:** setiap kali tensi lewat garis merah, tangan tersayat (x/3) dan tensi kembali
  ke 45%. Pesannya selalu menyebut sebab:
  - "Kena sentak tanpa mengulur" (tensi lewat saat sentakan dan pemain tidak menahan S), atau
  - "Menarik terlalu cepat, tensi lewat garis merah" (tensi lewat karena tarikan beruntun).
  Tiga kali tersayat = ikan lepas. Progres tali habis (terlalu lama mengulur atau terlalu lambat menarik) = ikan lepas.
- **Modifier:** sarung tangan (item) = batas garis merah naik ke 88%. Ikan besar = sentakan lebih kuat dan lebih
  sering. Kail lingkar = sentakan sedikit lebih lemah (ikan tidak terluka dalam).
- **Kenapa menarik:** ritme tarik-tahan-ulur yang terasa fisik, murah (alat awal), dekat dengan tradisi.
- **3D:** lihat bagian 13.

### 5.3 Pancing tonda (trolling) - "menyetir sambil menunggu"

- **Fantasi:** kapal berjalan pelan menyeret umpan tiruan di belakang untuk ikan pelagis.
- **Kontrol:** menyetir seperti biasa dengan kecepatan 3-6 knot. Jalur melewati riak/camar = peluang lebih besar.
  Saat strike, kapal otomatis melambat dan masuk pertarungan joran (5.1) dengan ikan yang sudah "lari".
- **Modifier:** kecepatan terlalu cepat = tidak ada gigitan, terlalu lambat = umpan tenggelam. Warna umpan tiruan
  (cerah saat air keruh, natural saat air jernih).
- **Biaya:** BBM terpakai terus. Pilihan menarik saat BBM mahal (Hari 4).
- **Spesies:** tongkol, tenggiri, cakalang, lemadang.

### 5.4 Pancing cumi malam (jigging + lampu) - "irama malam"

- **Fantasi:** menyalakan lampu kapal di malam gelap, cumi datang ke cahaya.
- **Kontrol:** ritme jig: angkat (tekan), jatuhkan (lepas) dengan tempo tertentu. Tempo tampil sebagai lingkaran
  yang membesar-mengecil. Tepat tempo = cumi tertarik. Saat cumi memegang jig: angkat **pelan dan stabil**
  (tahan tombol, tensi harus di zona lembut). Terlalu kencang = cumi lepas.
- **Modifier:** bulan gelap = cumi 2x. Lampu kapal (upgrade) = cumi lebih banyak. Purnama = cumi sedikit.
- **3D:** lampu kapal menyala, cahaya di air, cumi berkumpul di bawah (partikel/instanced), tinta saat diangkat.

### 5.5 Huhate (pole and line) - "cepat dan beruntun"

- **Fantasi:** cara tradisional Indonesia (Maluku, Sulawesi) menangkap cakalang. Air disemprot, umpan hidup dilempar,
  ikan ditarik satu per satu dengan cepat. Termasuk alat yang dianggap paling ramah karena selektif.
- **Kontrol:** saat gerombolan cakalang di bawah kapal (fase 20 detik), tekan tepat saat tanda muncul untuk menyentak
  dan melempar ikan ke dek. Kombo berturut-turut menaikkan skor dan harga (kualitas sangat segar).
- **Modifier:** umpan hidup (ikan teri) habis = fase berakhir. Semprotan air (upgrade) = fase lebih lama.
- **Kenapa menarik:** permainan cepat yang berbeda total, dan memperlihatkan kearifan lokal.

### 5.6 Rawai (longline) - "pasang dan angkat"

- **Fantasi:** satu tali panjang dengan puluhan kail, dipasang lalu diangkat beberapa jam kemudian.
- **Kontrol:** fase pasang: pilih jumlah kail (10-40), umpan, kedalaman. Fase tunggu: lakukan aktivitas lain.
  Fase angkat: tali naik satu per satu; setiap kail menampilkan hasil. Bila ada **penyu atau hiu tersangkut**,
  muncul pilihan cepat: lepaskan dengan memotong tali dekat kail (benar), tarik ke kapal (salah, melukai), atau simpan
  (ilegal). Kail lingkar mengurangi kejadian ini dan penyu lebih mudah lepas hidup.
- **Kenapa menarik:** keputusan etis muncul secara alami di tengah pekerjaan, bukan sebagai kuis.

### 5.7 Bubu lipat (trap) - "perencanaan tempat dan waktu"

Direvisi 2026-11-29 setelah playtest: versi pertama terlalu mudah (pasang di pasir dekat karang = pasti dapat).
Versi 2 menjadikan bubu teka-teki membaca laut.

- **Fantasi:** memasang perangkap di pasir dekat karang, kembali beberapa jam kemudian. Tanam lalu panen.
- **Gerombolan ikan tersembunyi:** di setiap zona ada 2-3 gerombolan (misalnya kerapu, kakap, baronang) yang
  **tidak terlihat langsung**. Pemain hanya melihat **tanda**: gelembung naik dan bayangan ikan yang berputar, yang
  posisinya di sekitar gerombolan, tidak persis di atasnya.
- **Arus dan bau umpan:** arah dan kekuatan arus tampil sebagai panah yang mengalir di peta (di game 3D: partikel
  plankton yang hanyut dan buih). Bau umpan menyebar ke **hilir** sebagai jejak bau. Ikan yang menciumnya berenang
  melawan arus ke bubu. Jadi bubu harus dipasang **di hulu** dari gerombolan, bukan tepat di atasnya.
  Bubu yang jejak baunya tidak melewati gerombolan hampir selalu kosong.
- **Tempat:** pasir dan lamun = aman. Di atas karang hidup = karang rusak (reputasi turun, terlihat petugas) dan hasil
  berkurang. Di dekat karang = peluang **tali tersangkut** saat diangkat.
- **Tali tersangkut (keputusan cepat):** "Goyang pelan" (aman, makan waktu dan tenaga) atau "Tarik paksa" (cepat,
  bisa mematahkan karang di sebelahnya atau memutus tali sehingga bubu hilang).
- **Waktu rendam:** 4 jam = umpan masih segar tapi ikan belum banyak datang. 8 jam = paling baik. Umpan habis
  sekitar 10 jam, jadi 24 jam tidak menambah hasil, malah: sebagian ikan mati di dalam, dan bubu bisa hilang menjadi
  **bubu hantu** yang terus menangkap ikan.
- **Tanda pemilik:** pelampung bubu harus diberi tanda nama pemilik (biaya kecil per bubu). Bubu tanpa tanda bisa
  disita petugas. Ini sesuai prinsip bahwa alat tangkap wajib diberi tanda pengenal (Orang 3: cek peraturan penandaan
  alat penangkapan ikan yang berlaku).
- **Celah pelolosan:** ikan kecil (di bawah sekitar 85% Lm) keluar sendiri, jadi palka berisi ikan layak tangkap saja.
- **Umpan:** udang menarik kerapu, ikan kecil menarik kakap, umpan tiruan hampir tidak berguna untuk bubu.
- **Rencana lanjutan (game Unity, belum di prototipe):**
  - Bubu milik nelayan NPC juga ada di peta dan bersaing memakai gerombolan yang sama.
  - Gerombolan bergeser mengikuti pasang surut dan waktu (pagi dekat karang, siang ke lamun).
  - Mengangkat bubu memakai energi; bubu berat dengan isi banyak memakai minigame derek singkat (tensi tali seperti
    pancing ulur, versi pendek).
  - [x] Pencuri bubu di malam hari bila bubu ditinggal jauh dari dermaga (2026-12-07, `TrapLogic.NightTheftChance`:
    8% per jam tidur, maks 50%, bubu bernama x0.6; isi hilang, bubu tetap).
  - Lobster dan rajungan sebagai tangkapan bubu dengan **ukuran minimum legal** yang nyata (dokumen 09).
- **Spesies:** kerapu, baronang, kakap kecil, ekor kuning, kembung; nanti kepiting, lobster, rajungan.
- **Kenapa menarik:** gaya Harvest Moon (pasang lalu panen), tetapi dengan teka-teki membaca arus dan tanda ikan.
- **3D:** lihat bagian 13.

### 5.8 Jaring insang (gillnet) - "pilih ukuran mata jaring"

- **Fantasi:** membentangkan jaring di perairan; ikan tersangkut di mata jaring sesuai ukuran tubuhnya.
- **Kontrol:** pilih ukuran mata jaring (1, 2, 3, 4 inci), panjang, lama rendam. Hasil tampil sebagai histogram ukuran.
- **Pelajaran:** mata jaring kecil = banyak ikan muda (stok turun cepat). Mata jaring sesuai aturan = ikan dewasa saja.
  Jaring yang ditinggal saat badai bisa hilang dan menjadi jaring hantu.
- **Status hukum:** legal dengan ukuran mata dan jalur yang sesuai; mata jaring terlalu rapat untuk spesies sasaran
  termasuk merusak.

### 5.9 Alat ilegal (godaan yang terasa nyata)

| Alat | Kenapa menggoda | Mekanik | Konsekuensi |
|---|---|---|---|
| Jaring mata rapat / pukat kecil | Hasil 5-10x dalam satu kali tarik, tanpa minigame | Satu tombol tarik, lalu **sortir massal** yang melelahkan: puluhan ikan kecil mati yang tidak laku | Stok semua spesies turun, dasar laut rusak (visual), patroli dalam radius = denda + sita |
| Bom ikan | Ikan mengapung banyak seketika | Lempar, tunggu ledakan, kumpulkan ikan mengapung | Ledakan terdengar sangat jauh (radius x3), karang hancur permanen di titik itu, risiko cedera (energi), nelayan lain melapor |
| Potasium (sianida) | Ikan karang hidup mahal (kerapu, napoleon) | Semprot ke celah karang, ikan pingsan | Karang memutih di area itu, pembeli ekspor menolak bila diuji |

Desain penting: alat ilegal **tidak boleh lebih seru** daripada alat legal. Ia lebih cepat dan menghasilkan uang,
tetapi membosankan (tanpa keahlian), berisik, dan meninggalkan jejak di dunia.

---

## 6. Perilaku bertarung per spesies (data untuk kode)

| Spesies | Tanda gigitan | Gaya tarik | Kekuatan (1-5) | Stamina (detik) | Trik khusus | Kesalahan umum |
|---|---|---|---|---|---|---|
| Kembung | Getar cepat | Lincah naik turun | 1 | 6-10 | - | Strike terlalu dini |
| Ekor kuning | Getar cepat | Menyentak samping | 1 | 8-12 | Sering bergerombol: gigitan beruntun | - |
| Kakap merah | Tarik-diam | Menukik ke dasar | 3 | 15-25 | Masuk karang bila di bawah >2 dtk | Terlambat mengangkat |
| Kerapu macan | Tarik-diam | Menukik kuat lalu diam di lubang | 4 | 15-30 | Sama dengan kakap, lebih kuat | Tarik saat diam di lubang = tali putus |
| Kuwe (GT) | Lari langsung | Tarikan keras berulang | 5 | 25-40 | Tensi naik cepat | Drag terlalu tinggi |
| Baronang | Ketuk-ketuk | Lemah | 1 | 5-8 | Pencuri umpan | - |
| Tongkol | Lari langsung | Lari cepat pendek | 2 | 10-15 | Gerombolan di permukaan | - |
| Cakalang | Lari langsung | Lari cepat | 2 | 8-14 | Huhate/tonda | - |
| Tenggiri | Lari langsung | Lari panjang lurus | 3 | 15-25 | Gigi tajam: senar kawat mencegah putus | Tanpa kawat, tali putus 30% |
| Tuna sirip kuning | Lari langsung | Lari lama lalu menyelam dalam | 5 | 30-50 | Ujian stamina | Kehabisan tensi saat menyelam |
| Lemadang | Lari langsung | Melompat-lompat | 3 | 12-20 | Lompatan = harus kendurkan sejenak | Tahan saat lompat = kail lepas |
| Cumi | Tarik pelan | Lembut | 1 | 5-10 | Zona tensi lembut | Menyentak = cumi lepas |
| Penyu (sampingan) | Berat lambat | Berat, pelan | - | - | Potong tali dekat kail | Menarik ke kapal |
| Hiu (sampingan) | Berat lambat | Kuat, berguling | - | - | Potong tali | Menyimpan |

---

## 7. Skenario bermain (contoh yang bisa dipakai di cerita dan demo)

**S1 - Pagi pertama di karang (tutorial, Hari 1).** Pancing ulur, umpan udang. Gigitan getar cepat = kembung kecil.
Meja sortir: 17 cm, di bawah Lm. Pak Haji Sabar menjelaskan kenapa dilepas. Gigitan berikutnya tarik-diam = kakap.
Pemain belajar menunggu tarikan kedua.

**S2 - Arus pasang di tepi karang (Hari 2).** Saat pasang naik, kerapu aktif. Pemain memakai joran, kedalaman dasar.
Kerapu lari ke karang: harus diangkat cepat. Gagal = tali putus, kehilangan kail (biaya kecil, pelajaran besar).

**S3 - Malam bulan gelap (Hari 3 malam).** Pertama kali membuka pancing cumi. Lampu kapal menyala, cumi datang.
Di kejauhan terdengar dentuman bom (event cerita). Pemain bisa mengabaikan, atau keesokan harinya melapor.

**S4 - Krisis BBM (Hari 4).** BBM naik 50%. Tonda boros BBM, bubu hemat BBM tetapi butuh waktu. Juragan Darma
menawarkan jaring mata rapat "sekali saja". Di sini dilema terasa: semua pilihan legal lebih lambat.

**S5 - Rawai dan penyu (Hari 5).** Rawai yang dipasang semalam membawa penyu tersangkut. Keputusan cepat 5 detik.
Dengan kail lingkar, penyu lepas sendiri lebih mudah. Lalu radio: kapal pengumpul sirip hiu di dekat situ (tawaran ilegal).

**S6 - Badai (Hari 6).** Ombak besar menyulitkan kontrol (kotak tangkap bergoyang). Bubu yang dipasang kemarin
bisa hilang bila tidak diangkat. Klimaks cerita terjadi di tengah tekanan ini.

**S7 - Gerombolan cakalang (event acak).** Burung camar menyelam di laut lepas. 20 detik huhate cepat.
Kombo tinggi = pesanan restoran terpenuhi.

**S8 - Pesanan restoran (event acak).** Restoran minta kerapu hidup minimal 45 cm, grade A. Pemain harus memilih
alat (bubu atau joran dengan senar kuat), dan tidak boleh memakai potasium (pembeli menguji).

---

## 8. Progres dan alasan main ulang

- **Keahlian per alat** (level 1-5) dari jumlah tangkapan sukses dengan alat itu.
- **Fishdex kartu spesies**: model 3D berputar, nama lokal dan ilmiah, Lm, status hukum, umpan favorit, rekor
  ukuran pemain. Bintang: ditangkap, dilepas dengan selamat, ukuran trofi.
- **Rekor dan papan pribadi**: ikan terbesar per spesies, kombo huhate tertinggi, hari tanpa pelanggaran.
- **Loadout**: 2 alat + 1 umpan + 1 aksesori. Gaya main berbeda: pemburu trofi, nelayan efisien, penjaga laut.
- **Pesanan dan kontrak**: restoran, koperasi, pembeli ekspor dengan syarat (spesies, ukuran, grade, ekolabel).
- **Free Play** setelah Hari 7 dengan stok laut sesuai pilihan pemain selama cerita.

---

## 9. Kebutuhan 3D (Orang 1) dan hook untuk kode (Orang 2)

Ringkasan awal. Daftar lengkap per mekanik, termasuk kamera dan aset baru, ada di bagian 13.

| Kebutuhan | Aset / hook | Pemilik |
|---|---|---|
| Joran melengkung sesuai tensi | Joran dengan 3-4 tulang atau shader bend; hook `RodBend.SetTension01(float)` | Orang 1 |
| Tali menegang dan bergetar | LineRenderer dengan getar dari tensi; hook `FishingLineFx.SetTension01`, `SetTarget(Vector3)` | Orang 1 |
| Titik ikan di air | Cipratan berulang + bayangan ikan; hook `FishShadow.Show(speciesId, pos)` | Orang 1 |
| Ikan muncul saat lelah | Pakai model spesies yang ada, animasi berenang yang sudah ada | Orang 1 |
| Pelampung dengan pola gigitan | `Gear_Bobber` sudah ada; hook `Bobber.PlayBite(BitePattern)` | Orang 1 |
| Lampu cumi dan cumi berkumpul | Point light + partikel / instanced cumi | Orang 1 |
| Bubu di dasar laut, bisa diangkat | Prefab `Gear_BubuLipat` sudah ada + tali pelampung | Orang 1 |
| Model spesies dan alat tambahan | Lihat daftar prioritas di dokumen 09 | Orang 1 |
| Logika minigame, peluang, stok | `FishingMinigameLogic`, `GameDatabase`, `EcoPopulationManager` | Orang 2 |
| Data spesies, Lm, umpan, status hukum | `GameDatabase.cs` atau JSON baru | Orang 3 (data) + Orang 2 (kode) |

---

## 10. Rencana pengerjaan dan checklist

Status dicek ulang terhadap kode 2026-12-01 (Claude). [~] = ada dengan bentuk lain atau sebagian.

### Fase 1 - MVP untuk demo (target 3-4 hari)
- [x] Struktur `FishingSession`: spesies diundi saat gigitan dari peta, kelangkaan, umpan, dan alat (`GameDatabase.RollSpeciesFor`)
- [x] Tanda gigitan: 6 pola `BitePattern` (Getar, TarikDiam, Lari, Pelan, Berat, Ketuk) di `FishingRig.PlayBite`
- [~] Minigame: diganti 2 jenis (Putar Gulungan / Tahan dan Hentak 3 Kali) dengan tensi dan progres; 2 joran (bambu, carbon pro). Belum: kotak tangkap, drag, telegraph
- [x] Pancing ulur: `RigGear.Handline`, meter tensi `Tension01`, aksi ulur menurunkan tensi
- [x] Bubu v2 (5.7): gerombolan tersembunyi, arus dan jejak bau, tali tersangkut, tanda pemilik, celah pelolosan (2026-11-29, `TrapLogic`, `TrapFieldVisuals`; 1 petak = 3 m)
- [~] Tutorial berbasis aksi (`TutorialGuide`) untuk alur hari pertama dan Panduan Kontrol di menu. Belum: latihan per alat
- [x] Perilaku spesies sebagai data: `SpeciesDef.pullStyle`, umpan favorit, ukuran, kelangkaan (18 spesies)
- [~] Hook visual digabung di `FishingRig` (`SetGear`, `PlayBite`, `SetFight`: joran melengkung, tali, pelampung). Belum: bayangan ikan dan kamera mendekat
- [x] Tabel data spesies: Lm FishBase dan studi lokal, Permen KP 7/2024 jo. 5/2026, status hukum dicek (dokumen 09)
- [ ] Semua: uji 10 lemparan per alat, catat apakah pemain bisa menebak ikan dari tanda gigitan (target 60%+) - butuh tester manusia

### Fase 2 - Kedalaman (2-3 hari)
- [~] Cumi ada (umpan cumi, jig cumi) dan tangkapan sampingan penyu/hiu harus dilepas. Belum: rawai, cumi khusus malam
- [~] Fishdex dengan jumlah tangkapan dan rekor ukuran per spesies. Belum: keahlian per alat
- [~] Stok per peta lewat `EcoPopulationManager` (turun karena ikan kecil, kuota, alat ilegal). Belum: stok per spesies
- [x] Model prioritas A: cakalang, kuwe, baronang, kakatua, lobster, rajungan (2026-11-29)
- [ ] Orang 3: skenario S1-S8 masuk cerita dan event acak

### Fase 3 - Polish (bila sempat)
- [ ] Huhate (5.5), tonda (5.3), jaring insang (5.8)
- [ ] Pesanan dan kontrak (bagian 8)
- [x] Free Play setelah Hari 7 (`story.freePlay` diaktifkan di `EndingEvaluator`)

### Definisi selesai untuk mekanik memancing
- Pemain baru bisa menyelesaikan tangkapan pertama tanpa membaca teks panjang (tutorial S1).
- Tiga alat terasa berbeda menurut 3 orang penguji yang belum pernah main.
- Tanda gigitan bisa ditebak dengan benar minimal 60% setelah 15 menit bermain.
- Saat bertarung, perhatian pemain di dunia 3D (joran, tali, ikan), bukan di panel.
- Tidak ada GC alloc per frame di minigame (perf budget dokumen 04).

---

## 11. Angka awal untuk tuning (ubah setelah playtest)

Angka di bawah adalah nilai prototipe setelah tuning 2026-11-29 (`Docs/Prototype/memancing_prototype.html`,
cari konstanta dengan nama yang sama). Orang 2 bisa memakainya langsung sebagai titik awal di Unity.

| Parameter | Nilai prototipe |
|---|---|
| Kotak tangkap per model joran (bambu / spinning / carbon) | 0.32 / 0.25 / 0.19, keahlian +0.02 per level, ikan kuat (str > 3) -0.03 |
| Dorongan saat tahan / gravitasi kotak | bambu 2.0 / 1.25, spinning 2.5 / 1.6, carbon 3.3 / 2.1 (bar per dtk^2) |
| Kecepatan ikan | dasar per gaya (lincah 3.2, lembut 1.1, lainnya 2.2) x (0.6 + kekuatan x 0.22) x `FISH_SPEED` 0.6 x peredam joran (0.72 / 0.85 / 1.0); saat lari x1.35 |
| Telegraph sebelum lari / menukik | 0.45 dtk (latihan 0.9 dtk) |
| Kecepatan progres | 0.15 x drag x progres joran (0.9 / 1.0 / 1.25) x 3/(2 + kekuatan x 0.5) x akar(8 / stamina) x 1.6 per dtk |
| Progres turun di luar kotak | 0.9 x kecepatan progres; saat ikan lari dan pemain melepas: 0.3 x |
| Progres awal | 0.30 |
| Tensi naik saat menahan ketika ikan lari | 0.5 x (kekuatan/3 + 0.3) x drag per dtk (cumi x2.2) |
| Tensi turun saat lepas | 0.8 per dtk |
| Batas tensi | senar 10/20/40 lb = 0.72 / 0.86 / 1.00, dikali joran (0.85 / 1.0 / 1.15), cumi x0.62 |
| Zona karang (ikan dasar) | 15% terbawah bar, putus bila lebih dari 2.4 dtk |
| Jendela strike (lari / getar / ketuk / tarik-diam / pelan / berat) | 0.38 / 0.5 / 0.4 / 0.75 / 0.9 / 1.6 dtk, keahlian +6% per level, kail lingkar +15% |
| Pancing ulur: garis merah | 0.80 tensi |
| Pancing ulur: per tarikan | progres +0.07/(0.6 + kekuatan x 0.35), tensi +0.11 x (0.85 + kekuatan x 0.08) |
| Pancing ulur: mengulur (tahan S) | tensi -1.3 per dtk, progres -0.045 per dtk |
| Pancing ulur: sentak | getar 0.55 dtk, lalu 0.6-0.9 dtk sentakan dengan tensi +(0.65 + kekuatan x 0.15) per dtk |
| Bubu: jejak bau | sampai 6 petak ke hilir, lebar sekitar 1.8 petak; gerombolan dalam 1.5 petak juga ikut |
| Bubu: waktu rendam | 4 jam x0.6, 8 jam x1.0, 24 jam x0.9 + risiko mati / hilang (dinaikkan 2026-12-07) |
| Bubu: tersangkut | 40% bila di atas atau di sebelah karang hidup; tarik paksa: 50% karang patah |
| Bubu tanpa tanda pemilik | 30% disita per bubu |

---

## 12. Tutorial dan latihan per alat

Masalah: aturan setiap alat tidak bisa dijelaskan dengan teks panjang di tengah pertarungan. Pemain harus sudah tahu
cara main sebelum ikan menarik.

**Prinsip**
- **Diegetik:** yang mengajar adalah Pak Haji Sabar (nelayan senior di dermaga), bukan kotak sistem. Di Unity, ia
  berdiri di dekat kapal dan menunjuk joran atau gulungan tali saat menjelaskan.
- **Pendek:** 3-4 langkah per alat, masing-masing satu gambar kecil dan satu atau dua kalimat.
- **Langsung dicoba:** tombol **Latihan dulu** memulai satu putaran dengan ikan kembung yang jinak.
- **Latihan tidak bisa gagal:** strike terlalu cepat hanya diberi tahu, tali tidak putus (tensi ditahan di 90% batas),
  progres tidak habis. Ikan bergerak lebih pelan, dan tanda sebelum lari lebih lama (0,9 detik).
- **Petunjuk kontekstual:** selama latihan, satu kalimat di gelembung berubah sesuai keadaan ("Ikan berkedip:
  lepaskan Spasi", "Tali bergetar: tahan S", "Tensi mendekati garis merah"). Di luar latihan, kalimat ini tidak muncul.
- **Bisa dibuka lagi:** tombol **Cara main** di panel perlengkapan, kapan saja di luar pertarungan.
- **Muncul sekali otomatis:** saat alat dipilih pertama kali. Latihan tidak mengurangi umpan, uang, atau stok.

**Isi per alat**

| Alat | Langkah | Latihan |
|---|---|---|
| Joran + reel | 1. Perhatikan pelampung (pola gigitan). 2. Tekan Spasi saat ikan makan. 3. Tahan untuk naik, lepas untuk turun, tutupi ikan. 4. Ikan berkedip = akan lari, lepaskan; model joran mengubah kesulitan | Kembung, sekitar 15 detik, minimal satu tanda lari |
| Pancing ulur | 1. Tarik A dan D bergantian. 2. Jaga tensi di bawah garis merah. 3. Tali bergetar = tahan S (Ulur) | Kembung, sekitar 15-20 detik, 2-3 kali sentak, sebab tensi lewat garis selalu dijelaskan |
| Bubu lipat | 1. Cari tanda ikan (gelembung, bayangan). 2. Arus membawa bau ke hilir: pasang di hulu. 3. Pasir bukan karang, rendam 8 jam, celah pelolosan, pelampung bertanda nama | Tidak ada latihan terpisah; percobaan pertama memberi petunjuk di peta |

**Untuk alat fase 2 (rencana):** pancing cumi (irama jig), rawai (pasang, angkat, keputusan tangkapan sampingan),
huhate (kombo cepat). Pola yang sama: 3 langkah + latihan.

**Di Unity (Orang 2, dengan aset dari Orang 1):** dialog singkat Pak Haji Sabar memakai sistem dialog yang ada.
Gambar langkah bisa berupa render kecil dari Blender (joran, pelampung, gulungan tali) supaya senada dengan dunia 3D.
Status "sudah melihat tutorial" disimpan di save game.

---

## 13. Tampilan dan interaksi 3D per mekanik

Tujuan: dunia 3D bukan latar belakang. Setiap aksi pemain harus terlihat di model 3D, dan UI hanya pendukung tipis
(bar kecil, ikon). Ini juga yang dinilai rubrik grafika (lihat dokumen 07, sudut pandang dosen).

### 13.1 Joran + reel
- **Kamera:** saat strike, kamera bergerak mulus dari belakang kapal ke samping Raka, sedikit di atas bahu, menghadap
  titik ikan. Saat ikan lari, kamera sedikit menjauh mengikuti arah tali. Kembali saat selesai.
- **Joran:** melengkung sesuai tensi (3-4 tulang atau shader bend). Model berbeda per jenis: bambu kuning bersegmen,
  spinning dengan gulungan di bawah, carbon hitam dengan gulungan baitcasting di atas.
- **Gulungan:** berputar saat menggulung, berputar mundur dengan bunyi klik saat ikan menarik tali (drag).
- **Tali:** LineRenderer dari ujung joran ke titik ikan. Kendur melengkung saat tensi rendah, lurus dan bergetar saat
  tinggi, berubah merah di atas 75%.
- **Ikan:** bayangan ikan di bawah permukaan mengikuti posisi di bar. Saat tanda sebelum lari: cipratan kecil dan
  kilatan sisik. Saat lari: alur buih di permukaan ke arah lari. Di atas 80% progres: ikan melompat atau muncul ke
  permukaan, lalu diangkat dengan serok (model spesies yang sudah ada, skala `sizeCm/100`).
- **Raka:** animasi sederhana menahan joran, condong ke belakang saat tensi tinggi.
- **UI tipis:** bar vertikal kecil di samping kapal (world space) dan cincin tensi kecil.

### 13.2 Pancing ulur
- **Kamera:** dekat, dari samping Raka; terlihat kedua tangan, gulungan tali di dek, dan tali masuk ke air.
- **Tangan dan tali:** tangan kiri dan kanan bergantian menarik (animasi singkat per tekan). Saat Ulur, tali meluncur
  keluar lewat telapak tangan (UV tali bergeser), tangan sedikit terbuka.
- **Gulungan di dek:** tumpukan tali di dek bertambah saat tali tergulung.
- **Tensi:** tali bergetar makin kuat dan warnanya berubah. Saat tali bergetar (sebelum sentak) tali berdenyut dan
  permukaan air di titik tali beriak.
- **Tersayat:** kilatan merah singkat, kamera goyang kecil (`CameraShake.Shake`), Raka menarik tangan.
- **UI tipis:** meter tensi vertikal kecil dengan garis merah, menempel di samping tangan (world space).

### 13.3 Bubu lipat
- **Kamera:** saat memilih tempat, kamera naik ke atas kapal dan menunduk ke air. Shader air yang ada membuat dasar
  laut terlihat (warna kedalaman dan refraksi), jadi karang, pasir, dan lamun bisa dibaca langsung di 3D.
- **Tanda ikan:** gelembung naik (partikel), bayangan ikan berputar (FishSchool yang sudah ada, dibuat lebih redup),
  riak di permukaan.
- **Arus:** partikel plankton yang hanyut, buih di permukaan, dan tali pelampung yang miring searah arus.
- **Memasang:** bubu diturunkan dari kapal dengan tali, tenggelam perlahan ke dasar, debu pasir naik saat mendarat.
  Pelampung oranye dengan **papan nama pemilik** mengapung di atasnya (WaveFloater). Jejak bau tampil sebagai partikel
  keruh tipis yang hanyut ke hilir.
- **Mengangkat:** derek kecil di kapal berputar, tali menegang. Bila tersangkut: tali bergetar, bubu terlihat terjepit
  di karang; pilihan "goyang pelan" memperlihatkan kapal maju mundur sedikit.
- **Isi bubu:** bubu muncul dari air dengan ikan menggelepar di dalam (model spesies, animasi berenang yang sudah ada
  dipercepat). Ikan kecil keluar lewat celah pelolosan saat diangkat. Karang yang rusak berubah pucat
  (`ReefHealthVisual`).

### 13.4 Daftar aset dan hook untuk Orang 1

| Kebutuhan | Bentuk | Status |
|---|---|---|
| Joran melengkung | `RodBend.SetTension01(float)`, 3 varian model joran (bambu, spinning, carbon) | Baru |
| Gulungan berputar | Bagian terpisah di model joran, `ReelSpin.SetSpeed(float)` (negatif = tali keluar) | Baru |
| Tali pancing | `FishingLineFx.SetTension01(float)`, `SetTarget(Vector3)`, `SetSlack01(float)`, merah di atas 75% | Baru |
| Pelampung dan pola gigitan | `Gear_Bobber` (ada) + `Bobber.PlayBite(BitePattern)`; varian pelampung berlampu untuk malam | Sebagian ada |
| Bayangan dan lompatan ikan | `FishShadow.Show(speciesId, pos)`, `FishShadow.Telegraph()`, `FishShadow.Surface()` | Baru |
| Rig tangan dan gulungan tali di dek (pancing ulur) | Model tangan Raka sederhana + tumpukan tali, `HandlineRig.Pull(kiri/kanan)`, `HandlineRig.SetLettingOut(bool)` | Baru |
| Bubu diturunkan dan diangkat | `Gear_BubuLipat` (ada, model teammate) + tali, pelampung bertanda nama, `TrapRig.Lower(pos)`, `TrapRig.Haul()` | Sebagian ada |
| Derek kecil di kapal | Model derek di kapal KM HARAPAN II, bagian yang berputar | Baru |
| Partikel arus, gelembung, jejak bau | `VfxLibrary` (ada) + id baru `Current`, `Scent` (`Bubbles` sudah ada) | Sebagian ada |
| Kamera per mekanik | `FishingCamera.Focus(mode)` dengan mode Joran, Ulur, BubuAtas | Baru |
| Serok dan ganco | Model kecil untuk mendaratkan ikan | Baru (prioritas A di dokumen 09) |

Semua hook baru dicatat di `03_ASSET_CONTRACT.md` saat dibuat. Orang 2 memanggil hook ini dari logika minigame.

---

## 14. Hasil playtest prototipe (2026-11-29)

Diuji dengan bot yang bermain seperti pemain yang memperhatikan tanda: strike sesuai pola gigitan, menahan saat ikan
di atas tengah kotak, melepas saat ikan berkedip atau berwarna merah (lari), dan mengulur saat tali bergetar.
Waktu adalah lama pertarungan.

| Kasus | Hasil |
|---|---|
| Latihan joran | Selesai sekitar 16 detik, tanda lari muncul, semua petunjuk kontekstual tampil |
| Joran, karang, bambu (6 ikan) | Semua didapat: kembung dan baronang 3 dtk; kakap 5-9 dtk; kerapu 9-12 dtk |
| Joran, laut lepas, bambu (6 ikan) | Semua didapat: tongkol 4-19 dtk; tenggiri 7-12 dtk; kuwe 76 cm 12 dtk |
| Joran, laut lepas, carbon (5 ikan) | Semua didapat: cakalang 9 dtk; tenggiri 7-41 dtk; tuna 104 cm 21 dtk |
| Joran, laut lepas, bot yang tetap menahan saat ikan lari | Tali putus hampir setiap kali; pesan menyebut "lepaskan Spasi saat ikan lari" |
| Latihan pancing ulur | Sekitar 19 detik, 2-3 kali sentak, sebab tensi lewat garis selalu dijelaskan |
| Pancing ulur, pemain hati-hati | Didapat: tongkol 6 dtk, kerapu 24-29 dtk |
| Pancing ulur, tidak pernah mengulur | Kalah, pesan "Kena sentak tanpa mengulur" |
| Pancing ulur, menarik terlalu cepat | Kalah, pesan "Menarik terlalu cepat, tensi lewat garis merah" |
| Bubu, ditaruh acak (12 putaran) | 0-3 hewan per putaran, 6 dari 12 kosong; tersangkut 10 kali; bubu tanpa tanda disita |

Catatan: setelah revisi ini joran mungkin terasa terlalu mudah untuk ikan kecil (2-3 detik). Itu disengaja untuk
pemain baru; tantangan ada di ikan besar, model carbon, dan senar tipis. Ubah `FISH_SPEED` atau kotak bambu bila
playtest manusia berkata lain. Bot belum bisa menguji penempatan bubu yang "pintar" (membaca tanda dan arus), jadi
manfaat strategi itu perlu dicek manual.
