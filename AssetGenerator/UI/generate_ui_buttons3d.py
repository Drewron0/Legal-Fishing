#!/usr/bin/env python3
"""
Layered 3D game buttons (user 2026-12-02: "tombol bulat dibikin mirip tombol X, tombol panjang lebih 3D, bisa diklik,
modelan game yang lebih realistis"). Round and long buttons now share one build, so every round button looks like the
red X and the long buttons look like the same object stretched:

  *_face   light grey enamel dome with a pillow bevel and a faint hammered texture (tinted by the tone in Unity;
           also used, tinted dark, as the thick lip under the face)
  *_rim    polished brass bezel with a soft shadow it casts on the face (never tinted)
  *_gloss  glassy highlight on the upper half and a thin bounce light at the bottom (white, never tinted)

btn3d_* are 320x96 capsules (9-slice border 48), circ3d_* are 128x128 discs.
Writes My project (1)/Assets/Resources/UI/Badges/.     python AssetGenerator/UI/generate_ui_buttons3d.py
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "My project (1)" / "Assets" / "Resources" / "UI" / "Badges"
SS = 4  # supersampling

LIGHT = np.array([-0.40, -0.65, 0.65]); LIGHT /= np.linalg.norm(LIGHT)
HALF = LIGHT + np.array([0, 0, 1.0]); HALF /= np.linalg.norm(HALF)
rng = np.random.default_rng(11)


def grid(w, h):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    return x - (w - 1) / 2, y - (h - 1) / 2


def sd_capsule(px, py, hw, hh):
    r = hh
    qx, qy = np.abs(px) - (hw - r), np.abs(py) - (hh - r)
    return np.sqrt(np.maximum(qx, 0) ** 2 + np.maximum(qy, 0) ** 2) + np.minimum(np.maximum(qx, qy), 0) - r


def noise(w, h, scale, octaves=3):
    out = np.zeros((h, w), np.float32); amp = 1.0
    for o in range(octaves):
        g = rng.random((int(h / scale * 2 ** o) + 2, int(w / scale * 2 ** o) + 2)).astype(np.float32)
        img = Image.fromarray((g * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
        out += amp * (np.asarray(img, np.float32) / 255 - 0.5); amp *= 0.5
    return out


def normals(h, strength):
    gy, gx = np.gradient(h * strength)
    n = np.sqrt(gx * gx + gy * gy + 1)
    return -gx / n, -gy / n, 1 / n


def shade(nx, ny, nz, base, amb, dif, spec, power):
    ndl = np.clip(nx * LIGHT[0] + ny * LIGHT[1] + nz * LIGHT[2], 0, 1)
    ndh = np.clip(nx * HALF[0] + ny * HALF[1] + nz * HALF[2], 0, 1)
    return np.clip(base * (amb + dif * ndl)[..., None] + 255 * (spec * ndh ** power)[..., None], 0, 255)


def save(rgb, alpha, name, size):
    OUT.mkdir(parents=True, exist_ok=True)
    img = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(alpha, 0, 1) * 255]).astype(np.uint8), "RGBA")
    img = img.resize(size, Image.Resampling.LANCZOS)
    img.save(OUT / f"{name}.png")
    print("wrote", OUT / f"{name}.png")


def build(prefix, w, h, sdf):
    W, H = w * SS, h * SS
    px, py = grid(W, H)
    d = sdf(px, py, W, H)                       # signed distance (px, supersampled) to the outer silhouette
    unit = H / 96.0 if prefix == "btn3d" else W / 128.0
    rim_w = 7.0 * unit                          # brass bezel width
    inner = d + rim_w                           # distance to the face edge (negative inside the face)
    outer_a = np.clip(0.5 - d / max(1.0, unit), 0, 1)

    # ---- face: pillow dome (steep near the bezel, flat-ish top) + hammered enamel
    t = np.clip(-inner / (26.0 * unit), 0, 1)
    dome = np.sin(t * np.pi / 2) ** 0.7
    tex = noise(W, H, 18 * unit, 3) * 0.035 + noise(W, H, 5 * unit, 2) * 0.012
    hgt = dome + tex
    nx, ny, nz = normals(hgt, 9.0 * unit)
    base = np.full((H, W, 3), 232.0)
    face = shade(nx, ny, nz, base, amb=0.58, dif=0.50, spec=0.18, power=16)
    face *= (0.80 + 0.20 * np.clip(0.5 - py / H * 1.4, 0, 1))[..., None]   # a little darker towards the bottom
    save(face, outer_a, f"{prefix}_face", (w, h))

    # ---- rim: brass torus + the shadow it throws onward onto the face
    band = np.clip(1 - np.abs(d + rim_w / 2) / (rim_w / 2), 0, 1)
    rim_h = np.sqrt(band)
    brushed = noise(W, H, 60 * unit, 2) * 0.5
    brass = np.stack([200 + brushed * 30, 150 + brushed * 24, 72 + brushed * 14], -1)
    rnx, rny, rnz = normals(rim_h, 6.0 * unit)
    rim_rgb = shade(rnx, rny, rnz, brass, amb=0.38, dif=0.75, spec=0.80, power=34)
    rim_a = np.clip(np.minimum(outer_a, np.clip(0.5 + (d + rim_w) / max(1.0, unit), 0, 1)), 0, 1)
    # inner shadow: dark, fading over ~8 units inside the bezel, heavier on the top-left (light comes from there)
    sh = np.clip(1 + (inner) / (8.0 * unit), 0, 1) * (inner < 0)
    sh = sh * (0.55 + 0.25 * np.clip(-(px / W + py / H) * 1.5, -1, 1))
    rgb = np.where((inner >= 0)[..., None], rim_rgb, np.zeros_like(rim_rgb))
    a = np.where(inner >= 0, rim_a, sh * 0.55)
    save(rgb, a, f"{prefix}_rim", (w, h))

    # ---- gloss: glass highlight on the upper half of the face, soft edged, plus a thin bounce light at the bottom
    top = np.clip(((-py) - (-H * 0.02)) / (H * 0.30), 0, 1)                # grows towards the top
    inset = np.clip((-inner - 4.5 * unit) / (5.0 * unit), 0, 1)              # stays inside the face
    curve = np.clip(1 - ((py + H * 0.18) / (H * 0.33)) ** 2, 0, 1)        # rounded lower edge of the band
    gloss = 0.30 * inset * np.minimum(top + 0.15, 1) * curve * (py < 0)
    gloss = np.asarray(Image.fromarray((gloss * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5 * unit)), np.float32) / 255
    bounce = 0.18 * np.clip(1 - np.abs(inner + 6.5 * unit) / (2.5 * unit), 0, 1) * np.clip((py / H - 0.15) * 4, 0, 1)
    g = np.clip(gloss + bounce, 0, 1) * outer_a
    save(np.full((H, W, 3), 255.0), g, f"{prefix}_gloss", (w, h))


def capsule_sdf(px, py, W, H):
    return sd_capsule(px, py, W / 2 - 2 * SS, H / 2 - 2 * SS)


def disc_sdf(px, py, W, H):
    return np.sqrt(px * px + py * py) - (W / 2 - 3 * SS)


if __name__ == "__main__":
    build("btn3d", 320, 96, capsule_sdf)
    build("circ3d", 128, 128, disc_sdf)
