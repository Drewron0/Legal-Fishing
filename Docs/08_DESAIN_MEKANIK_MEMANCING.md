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

- **Fantasi:** pemancing sport yang mengatur drag dan bertarung dengan ikan besar.
- **Kontrol:** tahan tombol (atau klik) = menggulung. Lepas = ikan menarik tali keluar. Scroll atau Q/E = atur drag.
- **Tampilan:** bar vertikal. Ada "kotak tangkap" milik pemain yang naik saat tombol ditahan dan turun karena
  gravitasi. Ikan bergerak naik turun mengikuti pola spesies. Selama ikan ada di dalam kotak, progres naik;
  di luar kotak, progres turun. Ada juga **meter tensi**: menahan terlalu lama saat ikan sedang lari = tensi naik.
- **Menang:** progres penuh. **Kalah:** progres habis (ikan lepas) atau tensi melewati batas senar (tali putus).
- **Modifier:** senar kuat = batas tensi tinggi. Joran carbon = kotak lebih besar. Drag tinggi = ikan lebih cepat lelah
  tetapi tensi naik lebih cepat. Keahlian = kotak lebih besar.
- **Pola ikan:**
  - Kembung: lincah kecil, cepat menyerah.
  - Kakap/kerapu: menukik ke bawah. Kalau ikan berada di 15% paling bawah lebih dari 2 detik, ia masuk karang:
    tensi melonjak dan tali bisa putus. Harus "angkat" cepat di awal.
  - Tenggiri: lari panjang lurus. Saat lari, jangan tahan; kurangi drag.
  - Tuna/kuwe: kuat dan lama, berganti antara lari dan diam. Ujian stamina.
- **3D:** joran melengkung sesuai tensi (blend shape atau rotasi tulang), tali menegang, cipratan di titik ikan,
  ikan muncul di permukaan saat progres di atas 80%.

### 5.2 Pancing ulur (handline) - "ritme tangan"

- **Fantasi:** nelayan tradisional dengan gulungan tali di tangan, merasakan ikan lewat jari.
- **Kontrol:** dua tombol bergantian (A dan D, atau kiri-kanan) untuk menarik tangan kiri dan kanan. Harus mengikuti
  ritme. Saat ikan menyentak (tanda di layar + getaran tali), **berhenti menarik** sebentar (lepas tombol).
- **Menang:** tali tergulung sampai ikan di kapal. **Kalah:** menarik saat ikan menyentak 3 kali = tali memotong
  tangan (energi -1) dan ikan lepas; terlalu lambat = ikan lepas.
- **Modifier:** sarung tangan (item) = toleransi sentakan +1. Ikan besar = ritme lebih lambat dan sentakan lebih sering.
- **Kenapa menarik:** murah (alat awal), dekat dengan tradisi, terasa fisik. Cocok untuk kembung, ekor kuning, kakap kecil.
- **3D:** tangan Raka menarik tali (animasi sederhana), gulungan tali di dek bertambah.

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

- **Fantasi:** memasang perangkap di pasir dekat karang, kembali besok pagi.
- **Kontrol:** di peta kecil dari atas, letakkan maksimal 3 bubu. Pilih umpan per bubu. Kembali setelah waktu
  rendam (2-12 jam game). Angkat bubu: lihat isi, lepas yang kecil lewat **celah pelolosan** (escape vent).
- **Aturan:** bubu di atas karang hidup = karang rusak (eco turun, petugas bisa melihat). Bubu di pasir = aman.
  Bubu yang terlalu lama (lebih dari 2 hari) = ikan di dalam mati, bubu bisa hilang dan menjadi "bubu hantu".
- **Modifier:** celah pelolosan (upgrade) = ikan kecil keluar sendiri. Umpan ikan busuk = kepiting, umpan segar = ikan karang.
- **Spesies:** kerapu, baronang, kakap kecil, kepiting, lobster (dengan aturan ukuran legal yang nyata).
- **Kenapa menarik:** gaya Harvest Moon: tanam lalu panen. Cocok dimainkan bersama alat lain.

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

### Fase 1 - MVP untuk demo (target 3-4 hari)
- [ ] Orang 2: struktur `FishingSession` baru: spesies diundi saat gigitan dari modifier (bagian 3)
- [ ] Orang 2: tanda gigitan 5 pola (bagian 4) dan respons strike
- [ ] Orang 2: minigame joran (5.1) dengan kotak tangkap, progres, tensi, drag
- [ ] Orang 2: minigame pancing ulur (5.2)
- [ ] Orang 2: bubu (5.7) dengan 3 slot, umpan, waktu rendam, celah pelolosan
- [ ] Orang 2: perilaku 8 spesies utama (bagian 6) sebagai data, bukan kode bercabang
- [ ] Orang 1: hook `RodBend`, `FishingLineFx`, `Bobber.PlayBite`, `FishShadow` + kamera mendekat saat bertarung
- [ ] Orang 3: tabel data spesies final (Lm, umpan, waktu aktif, kedalaman) dari dokumen 09
- [ ] Semua: uji 10 lemparan per alat, catat apakah pemain bisa menebak ikan dari tanda gigitan (target 60%+)

### Fase 2 - Kedalaman (2-3 hari)
- [ ] Orang 2: pancing cumi malam (5.4) dan rawai (5.6) dengan keputusan tangkapan sampingan
- [ ] Orang 2: keahlian per alat dan Fishdex kartu spesies dengan rekor
- [ ] Orang 2: stok per spesies yang dipengaruhi ukuran tangkapan
- [ ] Orang 1: model tambahan prioritas A di dokumen 09 (cakalang, kuwe, baronang, kakatua, lobster, rajungan)
- [ ] Orang 3: skenario S1-S8 masuk cerita dan event acak

### Fase 3 - Polish (bila sempat)
- [ ] Huhate (5.5), tonda (5.3), jaring insang (5.8)
- [ ] Pesanan dan kontrak (bagian 8)
- [ ] Free Play setelah Hari 7

### Definisi selesai untuk mekanik memancing
- Pemain baru bisa menyelesaikan tangkapan pertama tanpa membaca teks panjang (tutorial S1).
- Tiga alat terasa berbeda menurut 3 orang penguji yang belum pernah main.
- Tanda gigitan bisa ditebak dengan benar minimal 60% setelah 15 menit bermain.
- Saat bertarung, perhatian pemain di dunia 3D (joran, tali, ikan), bukan di panel.
- Tidak ada GC alloc per frame di minigame (perf budget dokumen 04).

---

## 11. Angka awal untuk tuning (ubah setelah playtest)

| Parameter | Nilai awal |
|---|---|
| Kotak tangkap joran (bagian bar) | 0.22 (carbon 0.28, keahlian +0.02 per level) |
| Gravitasi kotak | 1.6 bar/dtk^2 |
| Dorongan saat tahan | 2.6 bar/dtk^2 |
| Progres naik / turun | +0.28 / -0.20 per dtk |
| Progres awal | 0.30 |
| Tensi naik saat menahan ketika ikan lari | 0.6 per dtk x kekuatan/3 x drag |
| Tensi turun saat lepas | 0.8 per dtk |
| Batas tensi senar 10/20/40 lb | 0.70 / 0.85 / 1.00 |
| Jendela strike (getar cepat / tarik-diam / lari) | 0.45 / 0.70 / 0.35 dtk |
| Pancing ulur: tempo tarik | 2.2 tarikan/dtk (ikan besar 1.6) |
| Bubu: waktu rendam terbaik | 6-10 jam game |
