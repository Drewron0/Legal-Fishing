# 09 - Katalog Spesies dan Alat Tangkap Nyata (perairan tropis Indonesia)

Status: 2026-11-28, disusun oleh Orang 1 (dibantu Claude Code) sebagai bahan untuk Orang 3 (data, hukum, Fishdex)
dan Orang 1 (model 3D). Semua spesies dan alat di sini **benar-benar ada** di perairan Indonesia, supaya pemain belajar
hal nyata, bukan fiksi.

**Penting tentang akurasi.** Angka ukuran di bawah adalah rentang dari literatur umum (FishBase dan studi perikanan
Indonesia), dibulatkan. Nilai sebenarnya berbeda antar wilayah dan metode ukur (panjang total vs panjang cagak).
Status hukum ditulis sesuai pemahaman umum regulasi yang berlaku; **Orang 3 wajib mengecek ulang setiap baris**
(kolom "Cek") sebelum dipakai di Fishdex atau presentasi, dan menuliskan sumbernya.

---

## 1. Istilah yang perlu dipakai dengan benar

| Istilah | Arti | Dipakai untuk |
|---|---|---|
| **Lm (ukuran pertama kali matang gonad)** | Ukuran saat sekitar 50% ikan sudah bisa bertelur. Menangkap di bawah ukuran ini membuat ikan tidak sempat berkembang biak | Dasar "ukuran layak tangkap" ikan bersirip di game |
| **Ukuran minimum legal** | Batas yang tertulis di peraturan, melanggarnya adalah pelanggaran hukum | Lobster, kepiting, rajungan (diatur Permen KP tentang lobster, kepiting, rajungan) |
| **Dilindungi penuh** | Tidak boleh ditangkap, disimpan, atau diperdagangkan sama sekali | Penyu, pari manta, hiu paus, lumba-lumba, dugong, kima tertentu |
| **Dilindungi terbatas** | Boleh dimanfaatkan hanya pada ukuran, waktu, atau tempat tertentu | Ikan napoleon |
| **CITES Appendix II** | Perdagangan internasional dibatasi dan wajib izin | Hiu martil, napoleon, beberapa hiu lain |
| **Tangkapan sampingan (bycatch)** | Hewan yang tertangkap padahal bukan sasaran | Penyu dan hiu di rawai, ikan muda di jaring |

Usulan untuk game: ikan bersirip memakai label **"Layak tangkap (Lm)"**. Menyimpan ikan di bawah Lm menurunkan stok
dan reputasi, dan bisa dipermasalahkan pembeli berlabel ekolabel, tetapi tidak disebut "melanggar pasal".
Lobster, kepiting, rajungan memakai **"Ukuran minimum legal"** dan melanggarnya adalah pelanggaran hukum.

---

## 2. Spesies

Kolom: **Model** = sudah ada FBX di `Assets/Models` (Ya) atau perlu dibuat (Prioritas A/B/C). **Zona** = Karang,
Laut lepas, Mangrove, Pesisir. **Lm** dan **Maks** dalam cm. **Gigitan** mengacu dokumen 08 bagian 4.
Sumber Lm (dicek 2026-11-29): FB = FishBase (fishbase.se, halaman summary, bagian Maturity), SeaLifeBase untuk cumi.
Krustasea: teks resmi Permen KP 5/2026 (ditetapkan 3 Maret 2026, perubahan atas Permen KP 7/2024). Game memakai
Lm FishBase yang dibulatkan; bila FishBase kosong, dipakai perkiraan lama.

### 2.1 Ikan karang dan dasar

| Nama lokal | Nama ilmiah | Model | Zona / kedalaman | Lm | Maks | Umpan favorit | Gigitan / gaya | Status | Catatan edukasi | Cek |
|---|---|---|---|---|---|---|---|---|---|---|
| Kakap merah | *Lutjanus malabaricus* | Ya (`Fish_Kakap`) | Karang, dasar 10-100 m | 57,6 (54-?) FB | 100 | Udang, ikan kecil | Tarik-diam, menukik | Boleh | Tumbuh lambat; ikan muda sering tertangkap jaring | [x] |
| Kerapu macan | *Epinephelus fuscoguttatus* | Ya (`Fish_Kerapu`) | Karang, dasar | 48 FB | 120 | Udang hidup, ikan kecil | Tarik-diam, masuk lubang | Boleh | Hermafrodit protogini (betina dulu, jantan saat besar); diperdagangkan hidup, sering ditangkap pakai potasium secara ilegal | [x] |
| Ekor kuning | *Caesio cuning* | Ya (`Fish_EkorKuning`) | Tepi karang, tengah | 18-22 (FB tidak ada data; studi Kep. Kei 2016: 21,6 betina, 22,3 jantan; PNG: L50 12,6-15,3 FL) | 60 (umum 25-30) | Udang kecil | Getar cepat | Boleh | Bergerombol; ikan konsumsi murah populer. Game memakai 22 cm (studi Kei, sejak 2026-12-01) | [x] |
| Ikan napoleon | *Cheilinus undulatus* | Ya (`Fish_Napoleon`) | Karang | sekitar 50 | 229 | - | Berat lambat | Dilindungi terbatas (Kepmen KP 37/2013, dicek 2026-12-01): dilindungi 100 g-1 kg dan > 3 kg; 1-3 kg (sekitar 38-55 cm) hanya lewat kuota/izin. CITES II | Ikan karang terbesar; populasi turun karena perdagangan ikan hidup. Game: selalu wajib dilepas (nelayan tanpa kuota) | [x] |
| Kuwe / GT | *Caranx ignobilis* | Ya (`Fish_Kuwe`) | Tepi karang, tubir | 60 FB | 170 | Ikan kecil, popper | Lari langsung, sangat kuat | Boleh | Favorit pemancing sport; sering tangkap-lepas | [x] |
| Baronang | *Siganus* spp. (mis. *S. guttatus*) | Ya (`Fish_Baronang`) | Karang dangkal, lamun | 18,1 (12-?) FB *S. guttatus* | 40 | Lumut, roti, udang | Ketuk-ketuk | Boleh | Pemakan alga, penting bagi kesehatan karang; duri sirip berbisa ringan | [x] |
| Ikan kakatua | *Scarus* spp. | Ya (`Fish_Kakatua`) | Karang | 20-30 (FB *S. ghobban*: Lm tidak ada, ganti kelamin 29 cm) | 50-70 | (jarang makan umpan) | - | Boleh, tapi sebaiknya dilepas | Memakan alga dari karang dan menghasilkan pasir; banyak daerah mendorong tidak menangkapnya | [x] |
| Barakuda | *Sphyraena barracuda* | Prioritas B | Tepi karang, permukaan | 50-70 | 200 | Umpan tiruan, ikan kecil | Lari langsung | Boleh | Gigi tajam: perlu senar kawat | [ ] |
| Kerapu sunu | *Plectropomus leopardus* | Prioritas B | Karang | 30-40 | 120 | Ikan kecil | Tarik-diam | Boleh | Ikan hidup bernilai sangat tinggi untuk ekspor | [ ] |

### 2.2 Ikan pelagis (laut lepas dan permukaan)

| Nama lokal | Nama ilmiah | Model | Zona | Lm | Maks | Umpan | Gigitan / gaya | Status | Catatan edukasi | Cek |
|---|---|---|---|---|---|---|---|---|---|---|
| Kembung | *Rastrelliger kanagurta* | Ya (`Fish_Kembung`) | Pesisir, permukaan | 21 (17-24,5) FB | 35 | Udang kecil, jig kecil | Getar cepat | Boleh | Ikan rakyat paling umum di pasar | [x] |
| Tongkol komo | *Euthynnus affinis* | Ya (`Fish_Tongkol`) | Laut lepas, permukaan | 42,3 (40-65) FB | 100 | Umpan tiruan | Lari langsung | Boleh | Gerombolan sering ditandai burung camar | [x] |
| Cakalang | *Katsuwonus pelamis* | Ya (`Fish_Cakalang`) | Laut lepas | 41,3 (40-45) FB | 108 | Ikan teri hidup (huhate) | Lari langsung | Boleh | Ikan tuna paling banyak ditangkap di Indonesia; huhate tradisional dikenal selektif | [x] |
| Tenggiri | *Scomberomorus commerson* | Ya (`Fish_Tenggiri`) | Laut lepas, tepi | 75,2 (55-82) FB | 240 | Ikan kecil, umpan tiruan | Lari panjang | Boleh | Bahan pempek dan otak-otak; sering ditangkap terlalu muda | [x] |
| Tuna sirip kuning | *Thunnus albacares* | Ya (`Fish_Tuna`) | Laut lepas, dalam | 103,3 (78-158) FB | 239 | Cumi, ikan kecil | Lari lama, menyelam | Boleh, diatur kuota regional | Komoditas ekspor; diatur organisasi pengelolaan tuna regional (IOTC/WCPFC) | [x] |
| Lemadang | *Coryphaena hippurus* | Prioritas B | Laut lepas, sekitar benda mengapung | 45-55 | 210 | Umpan tiruan | Melompat | Boleh | Warna hijau-emas yang memudar saat mati | [ ] |
| Ikan terbang | *Hirundichthys oxycephalus* dan kerabat | Prioritas C | Laut lepas permukaan | 18-20 | 25 | - | - | Boleh | Telurnya (tobiko) diekspor; ikon laut Makassar | [ ] |
| Layang | *Decapterus* spp. | Prioritas C | Pesisir-lepas | 15-18 | 30 | Jig kecil | Getar cepat | Boleh | Ikan pindang | [ ] |

### 2.3 Moluska dan krustasea

| Nama lokal | Nama ilmiah | Model | Zona | Ukuran | Status | Catatan | Cek |
|---|---|---|---|---|---|---|---|
| Cumi-cumi | *Uroteuthis (Photololigo)* spp., *Loligo* spp. | Ya (`Fish_Cumi`) | Pesisir, malam dengan lampu | Mantel Lm 10 (9-12,9) SeaLifeBase *U. duvaucelii* | Boleh | Ditangkap dengan pancing cumi atau bagan; tertarik cahaya | [x] |
| Lobster pasir | *Panulirus homarus* | Ya (`Fish_LobsterPasir`) | Karang berbatu, bubu | **Ukuran minimum legal**: panjang karapas di atas 6 cm atau berat di atas 150 g, tidak bertelur (Permen KP 7/2024 jo. 5/2026 Pasal 8) | Diatur: dilarang menangkap yang bertelur dan di bawah ukuran | Contoh nyata ukuran minimum legal | [x] |
| Rajungan | *Portunus pelagicus* | Ya (`Fish_Rajungan`) | Pesisir berpasir, bubu | **Ukuran minimum legal**: lebar karapas di atas 10 cm atau berat di atas 60 g, tidak bertelur (Permen KP 7/2024 jo. 5/2026 Pasal 12) | Diatur: dilarang yang bertelur dan di bawah ukuran | Komoditas ekspor kalengan | [x] |
| Kepiting bakau | *Scylla serrata* | Prioritas B | Mangrove, bubu | **Ukuran minimum legal**: lebar karapas di atas 12 cm atau berat di atas 150 g, tidak bertelur (Permen KP 7/2024 jo. 5/2026 Pasal 9) | Diatur | Untuk zona Mangrove (tier 2) | [x] |
| Kima | *Tridacna* spp. | Prioritas C | Karang | - | Dilindungi (PP 7/1999) | Kerang raksasa, hidup bersimbiosis dengan alga | [ ] |

### 2.4 Satwa dilindungi dan tangkapan sampingan

| Nama | Nama ilmiah | Model | Status di Indonesia | Muncul sebagai | Cara melepas yang benar | Cek |
|---|---|---|---|---|---|---|
| Penyu sisik | *Eretmochelys imbricata* | Ya (`Fish_Penyu`) | Dilindungi penuh (PP 7/1999, Permen LHK P.106/2018), CITES I | Tangkapan sampingan rawai, jerat jaring | Potong tali sedekat mungkin dengan kail, jangan diangkat dengan tali | [ ] |
| Penyu hijau | *Chelonia mydas* | Prioritas B (bisa varian warna penyu) | Dilindungi penuh | Sama | Sama | [ ] |
| Hiu martil | *Sphyrna lewini* | Ya (`Fish_HiuMartil`) | CITES II, dilarang dikeluarkan dari wilayah RI (Permen KP 5/2018) | Tangkapan sampingan rawai | Potong tali, lepas di air | [ ] |
| Pari manta | *Mobula birostris* / *M. alfredi* | Ya (`Fauna_PariManta`) | Dilindungi penuh (Kepmen KP 4/2014) | Terlihat di laut lepas, jerat jaring | Lepaskan dari jaring tanpa diangkat | [ ] |
| Hiu paus | *Rhincodon typus* | Prioritas C (besar, untuk visual) | Dilindungi penuh (Kepmen KP 18/2013) | Event langka di laut lepas | Jangan didekati terlalu dekat | [ ] |
| Lumba-lumba | Famili Delphinidae | Ya (`Fauna_LumbaLumba`) | Dilindungi (PP 7/1999) | Tanda laut sehat | - | [ ] |
| Dugong | *Dugong dugon* | Prioritas C | Dilindungi penuh | Padang lamun (tier 2) | - | [ ] |

---

## 3. Alat tangkap

Kolom **Model**: sudah ada atau perlu dibuat. **Mekanik**: bagian di dokumen 08. Status hukum mengacu pada
UU 31/2004 jo. UU 45/2009 (dan perubahannya di UU 6/2023), PP 11/2023 tentang Penangkapan Ikan Terukur, dan
Permen KP 36/2023 tentang penempatan alat penangkapan ikan (mencabut Permen KP 18/2021). Dicek ke teks resmi 2026-12-01.

### 3.1 Alat legal (ramah lingkungan bila dipakai benar)

| Alat (nama Indonesia) | Nama umum | Model | Mekanik (08) | Sasaran | Kenapa ramah / catatan | Cek |
|---|---|---|---|---|---|---|
| Pancing ulur | Handline | Ya (`Gear_PancingUlur`, juga di dek kapal) | 5.2 | Kembung, kakap, ekor kuning | Selektif, sangat murah, alat rakyat | [ ] |
| Joran + reel | Rod and reel | Ya (joran Basic/Pro di kapal) | 5.1 | Semua ikan sport dan konsumsi | Selektif; bisa tangkap-lepas | [ ] |
| Pancing tonda | Troll line | Prioritas B (umpan tiruan + tiang) | 5.3 | Tongkol, tenggiri, cakalang | Selektif untuk pelagis | [ ] |
| Pancing cumi | Squid jig | Ya (`Gear_JigCumi`) | 5.4 | Cumi | Selektif | [ ] |
| Huhate | Pole and line | Prioritas B (joran bambu panjang + semprotan) | 5.5 | Cakalang | Tradisional (Maluku, Sulawesi), sangat selektif | [ ] |
| Rawai | Longline | Prioritas B (tali utama + kail cabang + pelampung) | 5.6 | Tuna, kakap | Risiko tangkapan sampingan; kail lingkar menguranginya | [ ] |
| Bubu lipat | Folding trap | Ya (`Gear_BubuLipat`, model teammate) | 5.7 | Kerapu, kepiting, lobster | Selektif bila ada celah pelolosan dan dipasang di pasir, bukan di atas karang | [ ] |
| Jaring insang | Gillnet | Prioritas B | 5.8 | Kembung, tongkol | Legal dengan ukuran mata dan jalur sesuai; jaring hilang jadi jaring hantu | [ ] |
| Bagan | Lift net dengan lampu | Prioritas C (bangunan bambu di laut) | (tier 2) | Teri, cumi | Ikon pesisir Indonesia; bagus untuk pemandangan malam | [ ] |
| Kail lingkar | Circle hook | Ya (item `gear_circle_hook_rig`) | Modifier | - | Mengurangi kail tertelan dan tangkapan sampingan penyu | [ ] |

### 3.2 Alat ilegal atau merusak

| Alat | Model | Dasar hukum (cek ulang) | Kerusakan nyata | Di game | Cek |
|---|---|---|---|---|---|
| Bom ikan (bahan peledak) | Ya (`Gear_BomPotasium`) | UU Perikanan Pasal 84 jo. Pasal 8 | Menghancurkan karang yang butuh puluhan tahun untuk pulih, membunuh semua ukuran ikan | 5.9 | [ ] |
| Potasium / sianida | Ya (jeriken POTAS di model yang sama) | Pasal 84 jo. Pasal 8 | Karang memutih dan mati, ikan pingsan untuk diperdagangkan hidup | 5.9 | [ ] |
| Setrum | Belum | Pasal 84 jo. Pasal 8 (alat listrik) | Membunuh semua ukuran | Tidak dipakai (cukup disebut di Fishdex) | [ ] |
| Pukat hela dasar / trawl, jaring mata rapat | Ya (`Gear_JaringMataRapat`, `Trawler_Pukat`) | Pasal 85 jo. Pasal 9; daftar alat dilarang dan ukuran mata jaring minimum di Permen KP 36/2023 (mencabut 18/2021) | Mengeruk dasar laut, menangkap ikan muda dalam jumlah besar | 5.9 | [ ] |
| Pukat tarik (cantrang) | Belum | Dilarang (Permen KP 36/2023 Pasal 8 ayat 3) | Kontroversial; jadi bahan diskusi di Fishdex | Tidak dipakai | [ ] |

---

## 4. Prioritas model 3D (Orang 1)

Gaya mengikuti model yang ada: low-poly bergaya, panjang nominal 1 m untuk ikan (Unity menskalakan dengan
`sizeCm/100`), menghadap +Z, dibuat lewat generator `AssetGenerator/Blender/dl_assets_docs.py` atau model buatan tangan teammate
yang dimasukkan lewat pipeline (contoh: bubu).

| Prioritas | Model | Alasan |
|---|---|---|
| A (selesai 2026-11-29) | Cakalang, Kuwe, Baronang, Kakatua | Spesies nyata yang paling penting untuk mekanik baru dan edukasi karang |
| A (selesai 2026-11-29) | Lobster pasir, Rajungan | Contoh nyata "ukuran minimum legal" + tangkapan bubu |
| A (selesai 2026-11-29) | Gulungan pancing ulur, jig cumi, serok, ganco | Dibutuhkan untuk minigame per alat di dunia 3D |
| B | Lemadang, Barakuda, Kerapu sunu, Penyu hijau (varian), Kepiting bakau | Variasi dan zona mangrove |
| B | Rawai (tali + pelampung), tonda, huhate, jaring insang | Alat untuk fase 2 |
| C | Ikan terbang, Layang, Kima, Hiu paus, Dugong, Bagan | Pemandangan dan event langka |

---

## 5. Checklist verifikasi (Orang 3)

- [x] Cek Lm setiap spesies di FishBase (fishbase.se); studi lokal Indonesia belum dicari
- [x] Cek peraturan terbaru tentang lobster, kepiting, rajungan: Permen KP 7/2024 jo. 5/2026 (Pasal 8, 9, 12)
- [x] Cek status napoleon (Kepmen KP 37/2013, teks resmi: dilindungi 100 g-1 kg dan > 3 kg, pemanfaatan 1-3 kg lewat
      kuota), manta (Kepmen KP 4/2014: dilindungi penuh *Manta birostris* = *Mobula birostris* dan *M. alfredi*), hiu paus
      (Kepmen KP 18/2013: dilindungi penuh), hiu martil (Permen KP 5/2018: larangan mengeluarkan *Sphyrna lewini*,
      *S. mokarran*, *S. zygaena* dan hiu koboi dari wilayah RI) - 2026-12-01, Claude. Penyu: dilindungi (PP 7/1999, Permen LHK P.106/2018), penyu sisik CITES Appendix I.
- [x] Cek Pasal 84 dan 85 UU Perikanan beserta perubahan sanksi di UU 6/2023 (2026-12-01): Pasal 84 UU 31/2004 (penjara
      maks. 6 tahun, denda maks. Rp1,2 M) tidak diubah; Pasal 85 UU 45/2009 (maks. 5 tahun, Rp2 M); Pasal 100B UU 6/2023:
      nelayan kecil yang melanggar Pasal 8, 9, dst. dipidana penjara maks. 1 tahun **atau** denda maks. Rp250 juta (bukan
      sanksi administratif). Teks game sudah diluruskan.
- [x] Cek PP 11/2023 (PIT): kuota per Zona Penangkapan Ikan Terukur dari potensi sumber daya ikan, aturan pelaksana
      Permen KP 28/2023. Kuota harian di game adalah penyederhanaan (ditulis di Buku Saku).
- [x] Permen KP 18/2021 sudah dicabut oleh Permen KP 36/2023 (diundangkan 14 November 2023). Alat dilarang (Pasal 8):
      dogol, pair seine, cantrang, lampara dasar, 7 jenis pukat hela termasuk pukat harimau, perangkap ikan peloncat,
      muro ami. Pasal 10: bahan kimia, biologis, peledak, racun, listrik. Rujukan game diganti ke 36/2023.
- [x] Perbarui `GameDatabase.cs` (angka Lm): Lm FishBase dibulatkan + Permen KP 5/2026 (2026-11-29, Claude)
