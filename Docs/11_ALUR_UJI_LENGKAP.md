# 11 - Alur Uji Lengkap Legal Fishing (semua konten, langkah demi langkah)

Dibuat 2026-11-29 dari kode dan data game saat ini (`GameConfig.cs`, `GameDatabase.cs`, `StoryData.json`,
`EndingEvaluator.cs`, `TrapLogic.cs`). Tujuannya: satu orang bisa membuka **semua** konten game dan mencocokkan hasil yang
terlihat dengan hasil yang seharusnya. Centang `[ ]` menjadi `[x]` saat lulus, tulis temuan di bagian 9.

Cara memakai dokumen ini:
1. Mainkan **Rute A** (bagian 3) sampai tamat. Rute ini paling banyak membuka konten legal: tutorial, semua toko, bubu,
   laut lepas, ekolabel, dan Ending A.
2. Mainkan **Rute B, C, D** (bagian 4). Masing-masing cukup sampai ending; boleh memakai tombol demo (bagian 1.4).
3. Kerjakan **kartu uji sistem** (bagian 5-7) yang belum tersentuh oleh rute di atas.
4. Lengkapi **Fishdex 18 spesies** (bagian 6) dan cek **visual dunia** (bagian 7).

---

## 1. Persiapan

### 1.1 Cara menjalankan
- Build: `My project (1)/Build/Windows/LegalFishing.exe` (jendela: tambahkan `-screen-fullscreen 0`).
- Editor: buka `DockScene`, tekan Play.
- Resolusi uji: 1920x1080 dan 1280x720. Semua teks harus terbaca, tidak terpotong, dan tombol bisa diklik.
- Save otomatis tersimpan setiap aksi. Setelah nama game diganti ke Legal Fishing, save lama (folder `DermagaLestari`)
  tidak terbawa, jadi mulai dari "Mulai Berlayar".
- Log build: `%USERPROFILE%\AppData\LocalLow\LegalFishing\Legal Fishing\Player.log` (harus 0 baris `Exception`).

### 1.2 Kontrol
| Aksi | Tombol |
|---|---|
| Kemudi kapal di laut | W A S D atau panah |
| Tarik saat minigame | SPASI atau tombol TARIK |
| Potong tali (lepas ikan sebelum naik) | tombol POTONG |
| Menu jeda | ESC |
| Pilih menu utama | W / S atau mouse, Enter untuk masuk |
| Interaksi dermaga | klik bangunan 3D atau tombol bar bawah |

### 1.3 Angka awal (harus terlihat di HUD saat permainan baru)
| Nilai | Awal | Batas |
|---|---|---|
| Uang | Rp50.000 | - |
| Energi | 10/10 | 12 dengan bekal |
| BBM | 10/20 | 20 |
| Reputasi | 30 | 0-100 |
| Kecurigaan | 0% | 0-100 |
| Palka | 0/10 | 15 dengan Large Cooler |
| Eco | 100% | rata-rata populasi zona |
| Jam | 06:00 Hari 1/7 | +1,1 jam per Energi terpakai |

### 1.4 Tombol demo di menu jeda (ESC) dan batasannya
| Tombol | Efek | Catatan penting |
|---|---|---|
| HARI 3 | hari = 3, Energi 10, BBM 20, pasar gelap terbuka | adegan pagi Hari 3 **tidak** diputar; insiden penyu tetap muncul di lemparan ke-3 di karang |
| HARI 5 | hari = 5, Reputasi 75, pasar gelap terbuka | Laut Lepas langsung terbuka (Reputasi >= 50); dilema Hiu Martil muncul di lemparan ke-2 di laut lepas |
| ENDING | hari = 6, uang minimal Rp120.000 | **klimaks Hari 6 terlewat** (adegan pagi tidak diputar). Untuk melihat klimaks: pakai HARI 5 lalu Tidur |
| ECO 30% / ECO 100% | populasi Terumbu Karang diubah | untuk cek visual karang memutih / sehat dan syarat ending |

### 1.5 Uji otomatis yang tersedia
- EditMode test di editor: 17 test, semua harus hijau.
- `LegalFishing.exe -uiclicktest -screen-fullscreen 0`: klik mouse sungguhan ke menu, dialog, Toko. Hasil di log:
  `[UITEST] SELESAI pass=6 fail=0`.
- `LegalFishing.exe -perflog -perfscenes`: baris `[PERF]` per scene (target >= 60 fps).

---

## 2. Peta konten (yang harus pernah dilihat)

| Kelompok | Isi | Dibuka lewat |
|---|---|---|
| Menu utama | Mulai Berlayar / Lanjutkan, Permainan Baru, Fishdex & Buku KKP, Pengaturan, Panduan Kontrol, Keluar | layar awal |
| Dermaga | TPI, Toko, Tidur, Buku, Melaut, Kerja (Harbor Helper), Sampah, Tikus (pasar gelap) | bar bawah dan klik 3D |
| Zona laut | Terumbu Karang, Laut Lepas | peta (Melaut) |
| Alat | Joran Bambu, Joran Carbon Pro, Kail Lingkar, Bubu Lipat, Jaring Mata Rapat (ilegal), Bom Ikan (ilegal) | Toko |
| Barang | 2 umpan, 2 bekal, es balok, Buku Saku KKP, Large Cooler, Mesin Hemat, VMS, Pelampung P3K, Lampu Navigasi, Cat Abu | Toko |
| Cerita | 24 adegan Hari 1-7 dengan cabang | lihat bagian 3 dan 4 |
| Event acak | 8 event, satu per pagi Hari 2-6 setelah adegan pagi | bagian 5.10 |
| Ending | A Nakhoda Teluk Lestari, B Bangkit dari Garis Batas, C Laut yang Bisu, D Besi Berkarat di Dermaga | Tidur di akhir Hari 7 |
| Setelah ending | Kredit, Mode Bebas | tombol di layar ending |
| Spesies | 18 (Fishdex) | bagian 6 |

---

## 3. Rute A - legal penuh sampai Ending A (rute utama)

Syarat Ending A di akhir Hari 7: **Eco >= 70%, Reputasi >= 70, utang 0, tidak menyelundupkan penyu, tidak menyimpan
Hiu Martil**, dan tidak memenuhi syarat Ending D atau C. Jaga juga: jangan pernah buang sampah ke laut, jangan simpan ikan
kecil/dilindungi, jangan lewati kuota PIT.

### Hari 1 - tutorial dan tawaran Darma
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| A1.1 | Menu utama: pilih "Mulai Berlayar" | Menu hilang, dialog Pak Haji Sabar (pagi, karang timur memucat). Kotak "LANGKAH 1/5" kiri atas | [ ] |
| A1.2 | Klik Lanjut sampai selesai | Dialog tertutup, bar dermaga muncul lagi | [ ] |
| A1.3 | Toko > Umpan & Bekal: beli Umpan Udang (Rp3.000) dan Bekal Kertas (Rp4.500) | Uang turun sesuai harga, deskripsi barang tampil saat kursor di kartu | [ ] |
| A1.4 | Klik MELAUT (atau kapal KM HARAPAN II) > Terumbu Karang | Pindah scene karang, BBM -5, toast tip WASD, LANGKAH 2/5 | [ ] |
| A1.5 | Kemudikan ke gerombolan ikan, kartu kanan bawah berganti nama spesies | Kartu menunjukkan spesies terdekat dan batas Lm-nya | [ ] |
| A1.6 | Tekan CAST, lalu SPASI saat jarum di zona hijau | Joran melengkung, ikan muncul di air, panel sortir terbuka. Zona emas = Grade-A (+15% harga). Energi -1, jam +1 | [ ] |
| A1.7 | Lemparan ke-2 hari ini (bila ikan menyambar) | Dijamin Kakap Merah kecil (45 cm, di bawah Lm 58): label KECIL, "Wajib Lepas" | [ ] |
| A1.8 | Tekan LEPAS untuk ikan kecil | Toast "+3 Reputasi" | [ ] |
| A1.9 | Simpan ikan legal (label LEGAL) | Palka bertambah, toast "Menyimpan ..." | [ ] |
| A1.10 | Tombol Bekal: makan bekal kertas | Energi +3 (maks 12), tanpa sampah | [ ] |
| A1.11 | Pulang | Kembali ke dermaga, toast "Kembali ke Dermaga dengan aman". Dialog Juragan Darma (tawaran) | [ ] |
| A1.12 | Pilih "Tolak Tegas" | Reputasi +10. Dialog lanjutan. Kapal Penadah **tidak** muncul di dermaga | [ ] |
| A1.13 | TPI > jual semua ikan legal | Uang bertambah, Reputasi naik (maks +6 per penjualan) | [ ] |
| A1.14 | Tidur | Biaya harian Rp15.000, Energi 10/10, laporan harian, masuk Hari 2 | [ ] |

### Hari 2 - hadiah koperasi dan event acak pertama
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| A2.1 | Pagi otomatis | Adegan "jalur jujur": Pak Sabar memberi 1 Umpan Udang, info permintaan Kakap +20% | [ ] |
| A2.2 | Pilih terima umpan | Umpan Udang +1, Reputasi +5 | [ ] |
| A2.3 | Setelah dialog | **Satu event acak** muncul (lihat 5.10). Catat namanya | [ ] |
| A2.4 | Toko > Alat: beli Bubu Lipat (Rp40.000) | Toast "2 unit, pakai lewat tombol Bubu". Label kartu jadi DIMILIKI, joran tetap Joran Bambu | [ ] |
| A2.5 | Melaut ke Terumbu Karang, aktifkan Umpan, tekan Bubu | Tutorial bubu 4 baris (Pak Sabar), lalu dialog Pasang (arah arus, dasar laut, umpan) | [ ] |
| A2.6 | Cari gelembung (tanda gerombolan), lihat plankton hanyut (arah arus), pindah ke hulu 5-15 m, pasang dengan pelampung bertanda | Bubu turun ke dasar, tali ke pelampung oranye dengan papan nama putih, info "Bubu 1/2: 0 jam" | [ ] |
| A2.7 | Memancing biasa sampai jam bubu sekitar 8 jam (atau tinggalkan semalam) | Info jam bubu bertambah | [ ] |
| A2.8 | Dekati pelampung, tombol berubah "Angkat", tekan | Bubu naik, toast "Bubu terangkat setelah N jam: X tangkapan". Ikan disortir satu per satu | [ ] |
| A2.9 | Jaga kuota: simpan maksimal 5 ikan per hari di karang | Tidak ada toast OVERFISHING | [ ] |
| A2.10 | Pulang, jual di TPI, Tidur | Laporan harian, masuk Hari 3 | [ ] |

### Hari 3 - insiden penyu dan inspeksi keselamatan
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| A3.1 | Pagi | Adegan briefing Hari 3, lalu event acak | [ ] |
| A3.2 | Toko > Upgrade: beli Pelampung & Kotak P3K (Rp15.000) | Pelampung tampil di kapal | [ ] |
| A3.3 | Melaut ke karang, lempar 3 kali | Lemparan ke-3: dentuman bom, layar bergetar, kapal pukat terlihat. Dialog penyu terjerat | [ ] |
| A3.4 | Pilih "Lepaskan Penyu & Laporkan Koordinat" | Reputasi +20, Kecurigaan -10, Eco naik, dialog terima kasih Inspektur Larasati | [ ] |
| A3.5 | Pulang | Tidak ada denda keselamatan (karena sudah punya pelampung) | [ ] |

### Hari 4 - krisis BBM dan angin
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| A4.1 | Pagi dengan Reputasi >= 45 | Adegan kartu subsidi BBM. Terima: Reputasi +5 | [ ] |
| A4.2 | Cek Toko | Harga BBM Rp1.500/unit (krisis Hari 4-6), biaya harian Rp20.000 | [ ] |
| A4.3 | Cuaca | Ombak lebih tinggi (Windy) di laut | [ ] |
| A4.4 | Ekolabel: Reputasi >= 70 dan **0 poin pelanggaran** di semua zona | Lencana reputasi bertuliskan "EKO", harga TPI +25%, harga BBM -30%. Catatan: poin pelanggaran zona baru hilang setelah zona itu ditutup lalu dibuka lagi, jadi satu sitaan saja sudah menghalangi ekolabel | [ ] |
| A4.5 | Beli Mesin Hemat (Rp80.000) bila uang cukup | Laut Lepas terbuka, BBM Laut Lepas 10 (bukan 12) | [ ] |

### Hari 5 - laut lepas dan Hiu Martil
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| A5.1 | Pagi | Adegan eksportir tuna (Lm 103 cm), lalu event acak | [ ] |
| A5.2 | Melaut ke Laut Lepas (perlu Mesin Hemat **atau** Reputasi >= 50) | Scene laut lepas, BBM -12 (atau -10). Kuota PIT 3 ikan/hari | [ ] |
| A5.3 | Lemparan ke-2 di laut lepas | Dialog Hiu Martil terjerat | [ ] |
| A5.4 | Pilih "Lepaskan Hiu Martil" | Reputasi +25, Eco +8 | [ ] |
| A5.5 | Pancing tongkol/cakalang/tenggiri/tuna, simpan maks 3 | Tidak OVERFISHING | [ ] |

### Hari 6 - klimaks badai (cabang A)
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| A6.1 | Pagi dengan Reputasi >= 40 | Adegan "Benteng": Darma menawar suap, kapal pukat. Cuaca badai | [ ] |
| A6.2 | Pilih "Tolak Suap & Nyalakan Suar" | Reputasi +25, Kecurigaan -30, uang +15.000, Darma ditangkap. Kapal pukat hilang dari dunia | [ ] |

### Hari 7 - audit dan ending
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| A7.1 | Pagi | Adegan audit Hari 7 (tidak ada event acak di Hari 7) | [ ] |
| A7.2 | Bersihkan sampah, lunasi utang bila ada, cek Eco >= 70 dan Reputasi >= 70 | Nilai terlihat di HUD | [ ] |
| A7.3 | Tidur | Layar ending **A - Nakhoda Teluk Lestari** dengan 4 pil statistik (Eco, Reputasi, Pelanggaran, Utang) | [ ] |
| A7.4 | Tombol KREDIT | Kredit bergulir, judul LEGAL FISHING, nama tim | [ ] |
| A7.5 | Tombol MODE BEBAS | Permainan lanjut tanpa cerita (hari > 7), adegan dan ending tidak muncul lagi | [ ] |

---

## 4. Rute B, C, D

Urutan prioritas ending: **D lalu C lalu A lalu B** (yang syaratnya terpenuhi lebih dulu menang).

| Ending | Syarat di kode |
|---|---|
| D Besi Berkarat di Dermaga | tertangkap patroli saat memakai bom, atau memilih "terobos blokade" di Hari 6, atau total poin pelanggaran >= 8 |
| C Laut yang Bisu | Eco < 40%, atau menerima suap pukat di Hari 6 |
| A Nakhoda Teluk Lestari | Eco >= 70, Reputasi >= 70, utang 0, tanpa penyelundupan penyu / Hiu Martil |
| B Bangkit dari Garis Batas | selain ketiganya |

### 4.1 Rute B - utang dan penebusan
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| B1 | Hari 1 sore pilih "Pinjam Modal Rp50.000" | Uang +50.000, utang Rp60.000, Reputasi -5, Kecurigaan +10 | [ ] |
| B2 | Hari 2 pagi | Adegan godaan Darma (jaring mata rapat), bukan hadiah koperasi | [ ] |
| B3 | Jangan bayar utang sampai Tidur di Hari 3 | Masuk Hari 4: utang naik jadi Rp80.000 | [ ] |
| B4 | Hari 4 pagi dengan Reputasi <= 44 | Adegan krisis versi utang (Darma menagih) | [ ] |
| B5 | Jaga Reputasi <= 39 sampai pagi Hari 6 (misalnya pilih uang tutup mulut di insiden penyu Hari 3) | Hari 6 pagi: adegan "Radar" (cabang B) | [ ] |
| B6 | Pilih "Whistleblower: Serahkan Bukti" | Utang -80.000 (lunas), Reputasi +30, Kecurigaan -40 | [ ] |
| B7 | Tidur di akhir Hari 7 (Eco >= 40) | Ending **B** | [ ] |

### 4.2 Rute C - karang dikorbankan
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| C1 | Sampai Hari 6 dengan Reputasi >= 40 (cara cepat: ESC > HARI 5, lalu Tidur) | Adegan "Benteng" | [ ] |
| C2 | Pilih "Terima Suap Rp100.000 & Biarkan Pukat Masuk" | Uang +100.000, Eco -35, Reputasi -40, pasar gelap terbuka | [ ] |
| C3 | Tidur sampai akhir Hari 7 | Ending **C** (walau Eco masih di atas 40) | [ ] |
| C4 | Variasi: ESC > ECO 30% beberapa kali hingga Eco < 40, lalu tamatkan | Ending C, karang terlihat memutih | [ ] |

### 4.3 Rute D - hukum ditegakkan
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| D1 | Buka pasar gelap (Hari 1 pilih "Buka Akses Dermaga Tikus") | Reputasi -15, Kecurigaan +20, tombol Tikus muncul, Kapal Penadah terlihat di dermaga | [ ] |
| D2 | Toko > Alat: beli Bom Ikan (Rp15.000) | Bom terlihat di daftar alat (hanya setelah pasar gelap terbuka) | [ ] |
| D3 | Di karang, tunggu kapal patroli mendekat (sirene dan layar merah), pakai bom | "TERTANGKAP PSDKP!", denda Rp60.000, +3 poin, Kecurigaan +50 | [ ] |
| D4 | Tamatkan | Ending **D** | [ ] |
| D5 | Variasi: Reputasi <= 39 di pagi Hari 6, pilih "Nekat Terobos Blokade" | Ending D | [ ] |

---

## 5. Kartu uji sistem

### 5.1 Menu utama, save, dan jeda
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| S1 | Buka game tanpa save | Item pertama "Mulai Berlayar", tidak ada "Permainan Baru" | [ ] |
| S2 | Main sebentar, keluar, buka lagi | Item pertama "Lanjutkan - Hari N", hari dan uang sama seperti sebelum keluar | [ ] |
| S3 | Pilih "Permainan Baru" | Save lama terhapus, kembali ke Hari 1, Rp50.000 | [ ] |
| S4 | W/S dan Enter di menu | Bar sorot pindah, Enter menjalankan item | [ ] |
| S5 | Fishdex & Buku KKP dari menu, Pengaturan (volume), Panduan Kontrol | Masing-masing terbuka dan bisa ditutup | [ ] |
| S6 | ESC saat bermain | Menu jeda: volume +/- (teks persen mendatar), Lanjutkan, Kontrol & Simbol, Menu Utama, tombol demo | [ ] |
| S7 | Jalankan Play dua kali berturut di editor | Sesi kedua tetap menampilkan menu dan semua teks | [ ] |

### 5.2 Dermaga
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| S8 | Klik 3D: bangunan TPI, Toko/SPBUN, Penginapan, kapal KM HARAPAN II, papan pengumuman KKP, tong sampah | Masing-masing membuka TPI / Toko / Tidur / Peta / Buku / buang sampah | [ ] |
| S9 | Uang < Rp10.000 | Tombol Kerja muncul; pilih tugas: +Rp12.000, +3 Reputasi, sekali per hari | [ ] |
| S10 | Tidur dengan uang < biaya harian | Pilihan Emergency Rest: Energi hanya 5/10, tanpa biaya | [ ] |
| S11 | Beli BBM | +5 unit per klik, berhenti di 20/20 | [ ] |
| S12 | Cicil utang (ada di Toko > Alat & BBM bila punya utang) | Utang -Rp20.000 per klik | [ ] |

### 5.3 Toko lengkap
| Barang | Harga | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| Joran Carbon Pro | Rp45.000 | zona hijau +16%, jarum lebih stabil, model joran di kapal berganti | [ ] |
| Kail Lingkar | Rp50.000 | tangkapan satwa dilindungi jauh lebih jarang, ikan dewasa lebih sering | [ ] |
| Bubu Lipat | Rp40.000 | tombol Bubu di karang, 2 unit (bagian 5.6) | [ ] |
| Umpan Udang / Cumi | Rp3.000 / Rp4.500 | aktifkan dengan tombol Umpan; peluang ikan bernilai tinggi naik | [ ] |
| Nasi Bungkus | Rp3.000 | +2 Energi lalu pilihan simpan bungkus atau buang ke laut | [ ] |
| Bekal Kertas | Rp4.500 | +3 Energi, tanpa sampah | [ ] |
| Es Balok | Rp4.000 | tangkapan trip itu Grade-A (+15%) | [ ] |
| Buku Saku & Penggaris KKP | Rp10.000 | garis batas ukuran tampil di penggaris meja sortir | [ ] |
| Large Cooler | Rp30.000 | palka 15 | [ ] |
| Mesin Hemat | Rp80.000 | Laut Lepas terbuka, BBM 10 | [ ] |
| VMS/AIS | Rp45.000 | Kecurigaan -15 | [ ] |
| Pelampung & P3K | Rp15.000 | lolos inspeksi mulai Hari 3, terlihat di kapal | [ ] |
| Lampu Navigasi | Rp18.000 | lampu terlihat di kapal | [ ] |
| Cat Lambung Abu | Rp30.000 | radius deteksi patroli -20% | [ ] |
| Jaring Mata Rapat / Bom (setelah pasar gelap) | Rp20.000 / Rp15.000 | lihat 5.8 | [ ] |

### 5.4 Minigame joran
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| S13 | Tarik di luar zona hijau | Tali terlepas, ikan lolos, Energi tetap terpakai | [ ] |
| S14 | Lihat panel minigame dan kamera saat ikan melawan | Hanya zona hijau, TARIK, POTONG (tanpa bar tensi / ULUR); kamera tetap di posisi biasa, tidak berpindah | [ ] |
| S15 | Gaya tarik berbeda per spesies | Teks petunjuk berganti (misalnya "Menahan dasar (Kakap/Kerapu)", "Gesit menyentak (Pelagis)") | [ ] |
| S16 | Gaya "berat lambat" (satwa dilindungi), tekan POTONG | Ikan dilepas sebelum naik | [ ] |
| S17 | Saat minigame dan sortir | Tombol CAST/Umpan/Pulang menyingkir, yang tampil hanya panel minigame / sortir | [ ] |

### 5.5 Meja sortir dan hukum ukuran
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| S18 | Ikan bersirip di bawah Lm | Label KECIL, "Batas Lm: >= N cm"; Lepas = +3 Reputasi | [ ] |
| S19 | Lobster/rajungan di bawah batas | "Batas Min. legal" dengan catatan Permen KP 7/2024 jo. 5/2026 | [ ] |
| S20 | Satwa dilindungi | Label DILINDUNGI; Lepas = +8 Reputasi | [ ] |
| S21 | Simpan ikan kecil lalu pulang | Inspeksi menyita, denda Rp3.000 per ekor, +1 poin, Kecurigaan +10 | [ ] |
| S22 | Simpan satwa dilindungi lalu pulang | Sita, denda Rp15.000, +2 poin, Kecurigaan +35 | [ ] |
| S23 | Hari 3 ke atas tanpa Pelampung P3K, pulang | Denda keselamatan Rp5.000 | [ ] |

### 5.6 Bubu (semua cabang)
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| S24 | Pasang di atas karang hidup | Peringatan merah, Eco turun, Reputasi -3 | [ ] |
| S25 | Pasang dekat karang, angkat | Kadang (40%) dialog Tali Tersangkut: Goyang pelan (+1 Energi, aman) atau Tarik paksa (bisa patah karang / tali putus) | [ ] |
| S26 | Pasang tanpa tanda pemilik | Saat diangkat, sekitar 30% disita petugas (bubu hilang, Kecurigaan +8) | [ ] |
| S27 | Pasang di hilir gerombolan | Bubu sering kosong, toast saran "pasang di hulu" | [ ] |
| S28 | Rendam lebih dari 24 jam | Kadang ikan mati di dalam atau bubu hanyut (bubu hantu) | [ ] |
| S29 | Bubu hilang lalu beli lagi di Toko | Kapasitas kembali 2 | [ ] |
| S30 | Masuk Laut Lepas dengan bubu dimiliki | Tombol Bubu tidak muncul (bubu hanya untuk Terumbu Karang) | [ ] |
| S31 | Ikan di bawah 85% Lm | Keluar lewat celah pelolosan, disebut di toast | [ ] |

### 5.7 Kuota, sampah, dan zona tutup
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| S32 | Simpan ikan ke-6 di karang (kuota 5) atau ke-4 di laut lepas (kuota 3) | Toast OVERFISHING, +1 poin pelanggaran | [ ] |
| S33 | Makan Nasi Bungkus, pilih buang ke laut | Sampah mengapung bertambah, +1 poin, Kecurigaan naik (denda Rp2.000 bila patroli dekat) | [ ] |
| S34 | Tombol Sampah di laut (muncul bila ada sampah) | Sampah dipungut, +2 Reputasi; buang di tong dermaga: +1 Reputasi per sampah | [ ] |
| S35 | Kumpulkan 3 poin pelanggaran di satu zona | Toast "Zona ... DITUTUP sementara", zona tidak bisa dimasuki 1 hari penuh | [ ] |

### 5.8 Alat ilegal, patroli, dan pasar gelap
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| S36 | Patroli PSDKP | Tidak ada saat masuk zona, datang berkala (lebih sering bila Kecurigaan tinggi); sirene + layar merah saat dekat | [ ] |
| S37 | Jaring Mata Rapat jauh dari patroli | Karang rusak, Kecurigaan +10, banyak ikan kecil | [ ] |
| S38 | Jaring saat patroli dekat | Denda Rp15.000, +2 poin | [ ] |
| S39 | Pulang dengan jaring masih terpasang | Inspeksi: denda Rp15.000, +2 poin, Kecurigaan +25 | [ ] |
| S40 | Bom jauh dari patroli | Ledakan, Eco turun besar, +1 poin, Kecurigaan +25 | [ ] |
| S41 | Tikus (pasar gelap) | Jual semua isi palka termasuk ikan ilegal; Kecurigaan +20, Reputasi -10 | [ ] |

### 5.9 Ekonomi harian
| # | Langkah | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| S42 | Laporan harian saat Tidur | Pemasukan (TPI, kerja, pasar gelap) dan pengeluaran (BBM, barang, biaya harian, denda, utang) | [ ] |
| S43 | Hari 4-6 | BBM Rp1.500, biaya harian Rp20.000 | [ ] |
| S44 | Permintaan harian TPI (misalnya Kakap +20%, Kerapu +30% dari event ekspor) | Harga di panel sortir dan TPI naik untuk spesies itu | [ ] |

### 5.10 Event acak (satu per pagi Hari 2-6, setelah adegan pagi)
Event dipilih acak dari yang memenuhi syarat dan tidak sama dengan event kemarin. Untuk melihat semuanya, mainkan
beberapa kali atau beberapa hari.
| Event | Hari | Syarat | Terima | Lulus |
|---|---|---|---|---|
| Jaring Hantu di Terumbu Karang | 2-6 | - | -1 Energi, +Rp10.000, +6 Reputasi, Eco naik | [ ] |
| Sinyal SOS Perahu Pak Sabar | 2-6 | - | -2 BBM, +15 Reputasi, +1 Umpan Udang (tolak: -10 Reputasi) | [ ] |
| Permintaan Khusus Restoran | 3-6 | - | Kerapu Macan +30% hari itu, +2 Reputasi | [ ] |
| Gelombang Sampah Kiriman | 2-6 | - | +Rp3.000, +3 Reputasi | [ ] |
| Pelatihan Mata Kail Selektif | 2-5 | - | +5 Reputasi, Eco naik | [ ] |
| Inspeksi Mendadak Palka TPI | 3-6 | - | +2 Reputasi | [ ] |
| Kawanan Lumba-Lumba Pemandu | 2-6 | Eco >= 70% | ikan dewasa lebih sering hari itu | [ ] |
| Tawaran Ilegal Kolektor Sirip | 2-6 | Kecurigaan >= 25 | +Rp15.000, +15 Kecurigaan, -8 Reputasi (tolak: +3 Reputasi) | [ ] |

---

## 6. Fishdex 18 spesies

Fishdex mencatat spesies saat disortir, baik disimpan maupun dilepas. Target: "Tercatat 18/18".
Gerombolan yang terlihat di dekat kapal membuat spesies itu lebih sering (sekitar 60%, kecuali satwa dilindungi).
Umpan menaikkan peluang spesies bernilai tinggi.

| Spesies | Zona | Cara dapat | Batas | Status | Lulus |
|---|---|---|---|---|---|
| Ikan Kembung | Karang | joran, umum | Lm 21 cm | boleh | [ ] |
| Ikan Ekor Kuning | Karang | joran, umum | Lm 18 cm | boleh | [ ] |
| Ikan Baronang | Karang | joran umum, bubu (lamun) | Lm 18 cm | boleh | [ ] |
| Cumi-cumi Karang | Karang | joran, sedang | Lm 10 cm (mantel) | boleh | [ ] |
| Kakap Merah | Karang | joran sedang, bubu (pasir/karang) | Lm 58 cm | boleh | [ ] |
| Ikan Kakatua | Karang | joran, sedang | Lm 20 cm | boleh, sebaiknya dilepas | [ ] |
| Kerapu Macan | Karang | joran langka (pakai umpan), bubu (tepi karang) | Lm 48 cm | boleh | [ ] |
| Kuwe Rambe (GT) | Karang | joran langka (pakai umpan) | Lm 60 cm | boleh | [ ] |
| Rajungan | Karang | **hanya bubu** (gerombolan pasir) | min. legal 11 cm | diatur | [ ] |
| Lobster Pasir | Karang | **hanya bubu** (tepi karang, umpan udang) | min. legal 18 cm | diatur | [ ] |
| Ikan Napoleon | Karang | joran, sangat jarang | - | CITES II, wajib lepas | [ ] |
| Penyu Sisik | Karang | joran, sangat jarang | - | dilindungi penuh, wajib lepas | [ ] |
| Tongkol Komo | Laut Lepas | joran, umum | Lm 42 cm | boleh | [ ] |
| Cakalang | Laut Lepas | joran, umum | Lm 41 cm | boleh | [ ] |
| Ikan Tenggiri | Laut Lepas | joran, sedang | Lm 75 cm | boleh | [ ] |
| Tuna Sirip Kuning | Laut Lepas | joran langka (pakai umpan cumi) | Lm 103 cm | boleh | [ ] |
| Pari Manta | Laut Lepas | joran, sangat jarang | - | dilindungi penuh, wajib lepas | [ ] |
| Hiu Martil | Laut Lepas | joran, sangat jarang | - | CITES II, wajib lepas | [ ] |

Catatan: satwa dilindungi keluar sekitar 3-4% per lemparan (lebih jarang lagi dengan Kail Lingkar). Penyu di Hari 3 dan
Hiu Martil di Hari 5 adalah adegan cerita, bukan tangkapan, jadi tidak mengisi Fishdex. Untuk melengkapi 18/18 perlu
banyak lemparan tanpa Kail Lingkar.

---

## 7. Visual dunia

| # | Yang dicek | Hasil yang diharapkan | Lulus |
|---|---|---|---|
| V1 | Jam 06:00 di dermaga dan karang | Pagi terang dan hangat, bukan gelap keunguan | [ ] |
| V2 | Energi habis (jam sore) | Cahaya keemasan sore lalu senja; lampu dermaga menyala | [ ] |
| V3 | Hari 4 / Hari 6 | Angin (ombak lebih tinggi) / badai | [ ] |
| V4 | ESC > ECO 30% lalu ECO 100% | Karang memutih dan air keruh, lalu sehat; lumba-lumba muncul bila Eco > 75% | [ ] |
| V5 | Hari 3 dan Hari 6 di karang | Kapal pukat terlihat (hilang setelah Darma ditangkap) | [ ] |
| V6 | Rute legal vs pasar gelap | Kapal Penadah Darma hanya ada setelah pasar gelap terbuka | [ ] |
| V7 | Setelah membeli Carbon Pro, Lampu Navigasi, Pelampung P3K | Model di kapal berubah / muncul | [ ] |
| V8 | Nelayan lain | Perahu NPC memancing, menjaring, berlayar; jumlah berbeda per lokasi dan jam | [ ] |
| V9 | Bubu terpasang | Gelembung di sekitar gerombolan, plankton hanyut searah arus, jejak bau keruh dari bubu berumpan | [ ] |
| V10 | Musik | Musik dermaga tenang, berganti musik laut saat melaut (crossfade) | [ ] |
| V11 | Thumbnail | Rajungan dan lobster terlihat dari atas (bukan seperti ikan) di Fishdex dan panel sortir | [ ] |

---

## 8. Ringkasan target akhir

| Target | Nilai |
|---|---|
| 4 ending terlihat | A, B, C, D |
| Fishdex | 18/18 |
| Event acak terlihat | 8/8 (butuh beberapa kali main) |
| Adegan cerita | semua cabang Hari 1 (3), Hari 3 (3), Hari 4 (3 versi), Hari 5 (2), Hari 6 (4) |
| Barang toko dicoba | 20 (termasuk 2 alat ilegal) |
| Bug | dicatat di bagian 9, lalu dikirim ke Claude Code untuk diperbaiki |

---

## 9. Lembar catatan temuan

| No | Bagian / ID | Langkah | Yang terjadi | Yang diharapkan | Resolusi layar | Screenshot |
|---|---|---|---|---|---|---|
| 1 | | | | | | |
| 2 | | | | | | |
| 3 | | | | | | |
