# UI Style Guide - "Maritime Modern Glass"

> Catatan 2026-12-04: Dokumen ini **digantikan** oleh [`13_PRINSIP_DESAIN_UI.md`](13_PRINSIP_DESAIN_UI.md)
> (gaya Modern Nautical / Maritime Editorial: Barlow Condensed SemiBold + Barlow SemiBold, skala 42/28/22/20/18,
> tanpa outline berlebihan, sentence case). Bagian warna, tipografi, dan bentuk di bawah ini hanya arsip historis;
> acuan aktif ada di `Docs/13_PRINSIP_DESAIN_UI.md` dan `Assets/Scripts/UI/UIStyleHelper.cs`.

Referensi gaya visual untuk **seluruh UI** Dermaga Lestari 3D (HUD, modal, minigame, menu).
Pemilik implementasi: Pemilik: **Claude Code** (dipindah dari Antigravity oleh user, 2026-11-28) (`Assets/Scripts/UI/`, mis. `UIStyleHelper.cs`). Dicatat 2026-11-28 atas permintaan user.

**Aturan utama:** ini hanya mengubah *tampilan*. **Jangan ubah posisi, anchor, atau tata letak panel** yang sudah ada.

---

## 1. Palet warna maritim

| Peran | Warna | Bevel bawah |
|---|---|---|
| Background panel / card | Deep Navy `#0A182C` / `#0D1C30`, alpha 0.90-0.96 | - |
| Header strip modal | Gradasi `#132C4A` -> `#0E223A` + garis pemisah tipis di bawah | - |
| Border / outline panel | 1.5 px, Cyan Laut redup `rgba(103, 212, 245, 0.28)` | - |
| Aksi utama / legal (TPI, Release) | Emerald Teal `#16B37A` -> `#0E855A` | `#095C3E` |
| Aksi navigasi / Toko / Melaut | Ocean Blue `#0EA5E9` -> `#0284C7` | `#0369A1` |
| Peringatan / Energi / Penginapan | Warm Amber `#D9821E` -> `#AB610C` | `#754005` |
| Bahaya / Pasar Gelap / Potong Tali | Crimson `#DC2626` -> `#991B1B` | `#7F1D1D` |
| Netral / sekunder | Slate Blue `#3C4F6B` -> `#2A3950` | - |

## 2. Bentuk panel & kedalaman
- Sudut membulat lewat **9-slice sprite**: radius 10-14 px untuk card/panel, 8 px untuk tombol.
- **Shadow lembut** di belakang panel/modal supaya terpisah jelas dari viewport 3D laut/dermaga.

## 3. Tombol & interaksi
- Bevel bawah 2-3 px yang lebih gelap (warna kolom "Bevel bawah" di bagian 1) untuk kesan taktil.
- `ColorBlock`: `highlightedColor` ~ 12% lebih terang, `pressedColor` ~ 15% lebih gelap.
- Label ringkas, padding lega - teks tidak boleh wrap atau mepet tepi.

## 4. Komponen
**Top HUD**
- Metrik (Hari/Lokasi, Uang, Energi, BBM, EcoHealth) sebagai **status pill/badge** berwarna semantik, angka **tabular** agar terbaca sekilas.

**Modal Toko & Fishdex**
- Item daftar = **row card**: nama item rata kiri, strip aksen warna di sisi kiri, harga/status (mis. `[TERPASANG]`) rata kanan dalam badge kontras.
- Daftar berada di `ScrollRect` dengan scrollbar tipis.

**Catch Sort & Fishdex - tag legalitas**
| Status | Warna |
|---|---|
| LEGAL | hijau (Emerald) |
| TERLALU KECIL | amber |
| DILINDUNGI | merah (Crimson) |

**Minigame track**
- Track bar diberi frame/border tipis.
- Zona hijau `#34D399`; sweet spot emas `#FACC15` dengan highlight kontras.
- Pointer putih dengan outline oranye agar mudah dibidik.

## 5. Tipografi
- Font sans-serif modern yang bersih (TextMeshPro bila tersedia).
- Hierarki: **Judul** bold 20-24 px, **Body/Label** 14-16 px, **Badge/Caption** minimal 12 px.
- Teks tetap Bahasa Indonesia dan terbaca di 1920x1080 & 1280x720 (lihat 06 bagian H).

---

## 6. Implementasi (2026-11-28, Claude) - `Assets/Scripts/UI/UIStyleHelper.cs`
| Kebutuhan | API |
|---|---|
| Palet | `UIStyleHelper.Tone {Emerald, Ocean, Amber, Crimson, Slate}`, `Navy`, `NavyCard`, `NavyInset`, `HeaderTop/Bottom`, `BorderCyan`, `TextBody` |
| Card bulat + border + shadow | `StyleCard(rt, shadow, fill)`, header modal: `AddHeaderStrip(card, height)` |
| Tombol (gradasi + bevel 3 px + hover/press) | `CreateButton(parent, name, label, Tone, onClick, size)`; overload `Color` lama dipetakan otomatis lewat hue (`ToneOf`) |
| Pill HUD / tag legalitas / badge | `CreatePill(parent, name, label, tone, size, solid)`, `SetPillTone(text, tone, solid)`, angka tabular `Num("123")` |
| Row card daftar | `CreateRowCard(parent, title, subtitle, badge, accent, badgeTone, onClick)` |
| Daftar scroll + scrollbar tipis | `MakeScrollList(panel)` -> content |

**Anti-blur:** semua teks TextMeshPro (SDF, `LiberationSans SDF`, resource TMP di `Assets/TextMesh Pro/`), `canvas.pixelPerfect = true`,
sprite 9-slice dibuat runtime 2x supersample (`pixelsPerUnitMultiplier = 2`), build default 1920x1080.

**Gotcha:**
- Project memakai *Enter Play Mode tanpa domain reload*, jadi cache statis wajib dicek dengan `== null` milik Unity, bukan `??=`.
- Elipsis "..." tidak bisa dipakai untuk teks **bold** dengan font static ini, jadi judul pakai `Truncate`.
- Screenshot UI: `Captures/UI/UI_*.png`.
