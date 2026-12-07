# Musik Legal Fishing

| Master MP4 | Lokasi dalam game | Durasi loop | Tempo |
|---|---|---|---|
| [bgm_dock_calm.mp4](bgm_dock_calm.mp4) | Dermaga | 24 detik | 80 BPM |
| [bgm_sea_adventure.mp4](bgm_sea_adventure.mp4) | Laut | 19,2 detik | 100 BPM |

Setiap MP4 berisi satu trek audio mono dalam format Apple Lossless (ALAC). Ini adalah campuran akhir seluruh instrumen. Buka di editor audio yang mendukung ALAC untuk mengubah susunan, volume, atau fade. Untuk mengganti instrumen secara terpisah diperlukan rekaman atau trek instrumen tersendiri.

1. Impor master ke editor. Jika editor hanya membuka WAV, gunakan WAV bernama sama di `My project (1)/Assets/Resources/Audio/`.
2. Edit dan dengarkan sambungan akhir ke awal dengan mode loop. Ekspor hasil edit sebagai MP4 audio ALAC ke folder ini.
3. Dari sesi yang sama, ekspor WAV PCM 16-bit, mono, 22050 Hz ke `My project (1)/Assets/Resources/Audio/`. Timpa WAV dengan nama lagu yang sama agar Unity memakai impor dan pengaturan loop yang ada. Simpan MP4 dan WAV bersama di Git.
