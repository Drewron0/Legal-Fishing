# Checklist revisi 2026-12-01 (kritik user setelah perbaikan 2026-11-30)

Urutan = prioritas. Centang `[x]` setelah dicek di Play Mode 1280x720 / 1920x1080.

## A. Yang terpotong / rusak (prioritas 1)
- [x] TPI & Pasar Gelap: teks "Legal: 0/0" jatuh satu huruf per baris (kotak teks lebarnya negatif). Tata ulang baris
      bawah: info kiri, tombol jual, dompet kanan; daftar kosong diberi tulisan "Palka kosong" di tengah.
- [ ] Audit teks semua layar (`DLTextAudit`): Toko 4 tab, Buku, TPI, Pasar Gelap, Peta, Tidur, Laporan, Kerja, Kejadian,
      Picker, Jeda, Kontrol, Dialog, Minigame, Ukur, Kartu tangkapan, Ending, Kredit, Menu utama. Target 0 temuan.

## B. Dialog
- [x] Tombol "Lanjut" masuk ke dalam kotak dialog (pojok kanan bawah, klik di mana pun pada kotak juga lanjut).
- [x] Bila ada pilihan, pilihan tetap tombol tersendiri di atas kotak.
- [x] Margin teks dialog ditambah (kiri dari potret, kanan, atas, bawah).

## C. Ukur ikan
- [x] Setuju pakai klik mouse (tombol CATAT), SPASI tidak lagi mencatat.

## D. Hitbox
- [x] Bangunan dermaga (TPI, Toko, SPBUN, Penginapan), kapal, papan KKP: collider = kotak pas badan bangunan
      (dari batas renderer), tanpa sisa collider lama yang meleset.
- [x] Penanda melayang di atas bangunan juga bisa diklik.

## E. Minigame (beda dari Stardew, lebih 3D)
- [x] "Tahan" jadi cincin gulungan (reel ring): ikan berputar di cincin, tahan untuk memutar busur tangkap mengikutinya.
- [x] "Hentak" jadi dial setengah lingkaran dengan jarum (bukan bar lurus).
- [x] Aset minigame bervolume: bezel logam/kayu, gradasi, kilap, bayangan dalam; ikon ikan dari thumbnail 3D spesies.

## F. Ikon lebih 3D
- [x] Gambar barang toko (joran, kail, bubu, BBM, es, buku, cooler, mesin, VMS, pelampung, lampu, cat, umpan, makanan)
      dibuat bervolume: gradasi, highlight, bayangan dalam, outline gelap tipis.
- [x] Ikon UI (X, buku, gear, badge HUD) diberi bevel dan kilap; tombol X jadi kancing bulat timbul.

## G. Tutorial berbasis aksi
- [x] Langkah tutorial menunggu aksi pemain dan menyorot targetnya (panah + cincin berdenyut di tombol / objek):
      Toko -> beli umpan -> MELAUT -> BERLAYAR -> kemudi ke gerombolan -> pasang umpan -> CAST -> minigame -> ukur ->
      cek buku -> lepas/simpan -> pulang -> TPI -> tidur. Bisa dilewati.

## H. Dunia dermaga
- [x] Tepi pantai datar (`Dock_Shore`) tidak lagi bersudut lurus/terpotong: pantai dibuat menyatu dengan bukit dan
      melandai ke laut.
- [x] Bayangan terlihat: jarak bayangan dinaikkan (kamera dermaga >45 m dari pulau), 4 cascade, pantai menerima bayangan.
- [x] Detail: batu, kayu hanyut, rumput pantai, kerang, jejak warna pasir basah, semak di kaki bukit.

## J. Bar tombol dermaga terlalu ramai
- [x] Gabung: Makan + Tunggu + Tidur -> satu tombol "Istirahat" (pilih makan, tunggu, tidur siang, tidur malam).
- [x] Gabung: TPI + Pasar Gelap -> "Jual" (pilihan pasar gelap hanya muncul setelah terbuka di cerita).
- [x] Buang tombol Buku dari bar (sudah ada di kanan atas).
- [x] Kerja dan Sampah hanya muncul bila bisa dipakai, ditaruh paling kanan sebelum MELAUT agar tombol inti tidak bergeser.

## I. Analisis UI (kondisi tiap layar dan perbaikannya)
| Layar | Masalah yang terlihat | Perbaikan |
|---|---|---|
| HUD atas | badge tanpa arti | tooltip saat disorot (sudah) |
| Bar dermaga | 9 tombol, ramai | 3 tombol inti + Kerja/Sampah bila perlu, orb menempel bar (J) |
| Toko | grid bisa digulir tapi tak ada tanda | tab 4, deskripsi efek di bawah; gambar barang diberi volume (F) |
| Buku Saku | dari kartu tangkapan, spesies terpilih bisa di luar layar | daftar digulir ke spesies terpilih |
| TPI / Pasar Gelap | ringkasan jatuh per huruf, daftar kosong polos | baris ringkasan di atas daftar, tulisan "Palka kosong" (A) |
| Peta | status berupa teks | ikon energi/BBM/alat (sudah) |
| Jeda / Kontrol | - | X, klik luar, slider volume (sudah) |
| Kejadian / Kerja / Tidur | kartu terlalu besar untuk isi sedikit | tinggi kartu mengikuti isi (sudah) |
| Dialog | Lanjut melayang di luar kotak, teks mepet | Lanjut di dalam kotak, klik kotak = lanjut, margin lebar (B) |
| Minigame | mirip Stardew, datar | cincin gulungan dan dial setengah lingkaran bervolume (E) |
| Ukur ikan | SPASI mencatat | klik CATAT UKURAN saja (C) |
| Kartu tangkapan | - | tanpa label legal, tombol Cek Buku (sudah) |
| Ending / Kredit | - | buram total, statistik 2x2 (sudah) |
| Tutorial | hanya teks | berbasis aksi, panah + cincin di tombol sebenarnya, tombol Lewati (G) |
| Bangunan 3D | area klik meleset | kotak klik pas badan bangunan, penanda bisa diklik (D) |

Status 2026-12-01: A-J dicek di Play Mode 1280x720 (TPI, dialog, bar dermaga, tutorial, toko, kedua minigame, pantai), hitbox 5 bangunan/kapal 30/30 ray kena, EditMode 21/21. Sisa: audit teks `DLTextAudit` semua layar.
