# Alur uji manual Legal Fishing

## Mulai dengan save QA

1. Buka PowerShell di root repo dan jalankan `& '.\My project (1)\Build\QA\LegalFishing.exe' -qa`.
2. Pilih **Mulai**. Jika ada save QA lama, pilih **Hapus Save** dan konfirmasi sebelum mulai ulang.
3. Setelah dialog pembuka ditutup, tekan **Esc**. Gulir ke **Panel QA | Save Terpisah**. Pilih satu preset, lalu cek perubahan di HUD. Game kembali berjalan setelah preset diterapkan.

Opsi `-qa` dan `-uiclicktest` memakai `dermaga_lestari_qa_v4.json`. Peluncuran biasa memakai save kampanye. Preset mengubah status sesi dan dapat ikut tersimpan saat game melakukan autosave. Preset hari tidak memutar ulang dialog dan tidak menghapus pilihan cerita yang sudah dibuat.

| Preset | Hasil yang diharapkan |
|---|---|
| Bekal Uji | Uang minimal Rp150.000, energi dan BBM penuh, serta minimal 5 umpan udang |
| Hari 3 | Hari 3 pagi, energi dan BBM penuh |
| Hari 5 | Hari 5 pagi dan Mesin Hemat BBM tersedia |
| Hari 6 | Hari 6 pukul 20.00 sebelum aksi berikutnya |
| Populasi Karang 6 / 20 | Stok zona Terumbu Karang berubah. Persentase ekologi keseluruhan juga dipengaruhi zona lain |

## Uji alur pemain

| ID | Langkah | Lulus jika |
|---|---|---|
| MAN-01 | Mulai save baru, lanjutkan dialog pembuka, buka Toko dan Buku Saku, lalu tutup keduanya | Dialog dapat diselesaikan dan panel tidak memblokir klik setelah ditutup |
| MAN-02 | Klik kapal atau tombol berangkat, pilih Terumbu Karang, kemudikan kapal dengan WASD dan putar kamera dengan klik kanan | Scene berpindah, kapal bergerak, dan kamera merespons |
| MAN-03 | Dekati ikan, gunakan umpan, lempar tali dan ikuti instruksi minigame. Jika ikan lepas, coba lagi | Instruksi sesuai minigame dan hasil tangkap membuka tahap ukur 3D |
| MAN-04 | Ukur ikan, cocokkan dengan Buku Saku, pilih Lepas untuk ikan kecil dan Simpan untuk ikan legal | Ikan yang dilepas tidak masuk palka. Ikan yang disimpan muncul di palka |
| MAN-05 | Pulang ke dermaga, jual ikan legal di TPI, isi BBM, lalu istirahat | Uang dan BBM berubah sesuai transaksi. Hari baru dan laporan harian tampil |
| MAN-06 | Aktifkan Bekal Uji, beli Bubu Lipat di toko, kembali ke terumbu, pasang bubu di pasir, tunggu lewat menu Tunggu, lalu angkat | Penanda muncul, waktu maju, dan bubu bisa diperiksa atau diangkat |
| MAN-07 | Uji dua preset populasi lalu bandingkan terumbu. Uji Hari 5 dan pilih Laut Lepas dari dermaga | Perubahan stok tercermin pada dunia. Laut Lepas bisa dimasuki dengan mesin yang sudah diberikan |
| MAN-08 | Setelah aksi yang menyimpan progres, keluar, jalankan kembali dengan `-qa`, lalu pilih Lanjutkan | Progres QA kembali. Hapus Save hanya mereset slot QA |
| MAN-09 | Ulangi MAN-01 sampai MAN-05 pada 1280x720 | Tombol bisa diklik, teks terbaca, dan panel dapat digulir tanpa terpotong |

Catat ID, resolusi, hari, lokasi, hasil aktual, dan langkah ulang jika gagal. Untuk seluruh cabang cerita dan empat ending, lanjutkan ke [checklist QA](06_CHECKLIST_DAN_QA.md).

## Uji klik otomatis

Jalankan executable dengan `-uiclicktest -screen-width 1280 -screen-height 720 -screen-fullscreen 0`. Game mengirim input mouse lewat Input System, mencatat hasil dengan awalan `[UITEST]`, lalu menutup sendiri. Periksa `Player.log` di folder LocalLow aplikasi, atau berikan path khusus melalui `-logFile`. Ringkasan harus berakhir dengan `fail=0`.
