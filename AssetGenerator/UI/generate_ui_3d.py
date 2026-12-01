#!/usr/bin/env python3
"""
Bevelled, lit UI sprites so the minigames, round buttons and icons read as objects instead of flat 2D shapes
(user feedback 2026-12-01: "terlalu 2D"). Every shape is shaded per pixel with a normal (torus rims, domes) and one
top-left light, plus a soft specular highlight. Writes into My project (1)/Assets/Resources/UI/.

Run after generate_ui_assets.py:  python AssetGenerator/UI/generate_ui_3d.py
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "My project (1)" / "Assets" / "Resources" / "UI"
ICONS = OUT / "Icons"

LIGHT = np.array([-0.45, -0.60, 0.66])
LIGHT = LIGHT / np.linalg.norm(LIGHT)
HALF = LIGHT + np.array([0.0, 0.0, 1.0])
HALF = HALF / np.linalg.norm(HALF)


def grid(w, h=None):
    h = h or w
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    return x, y


def shade(nx, ny, nz, base, amb=0.38, dif=0.75, spec=0.55, power=28):
    ndl = np.clip(nx * LIGHT[0] + ny * LIGHT[1] + nz * LIGHT[2], 0, 1)
    ndh = np.clip(nx * HALF[0] + ny * HALF[1] + nz * HALF[2], 0, 1)
    k = amb + dif * ndl
    s = spec * ndh ** power
    rgb = np.stack([base[0] * k + 255 * s, base[1] * k + 255 * s, base[2] * k + 255 * s], -1)
    return np.clip(rgb, 0, 255)


def torus(x, y, cx, cy, r0, r1, base, **kw):
    """Rounded rim between radius r0 and r1. Returns rgb, alpha."""
    dx, dy = x - cx, y - cy
    d = np.sqrt(dx * dx + dy * dy) + 1e-6
    rc, hw = (r0 + r1) / 2, (r1 - r0) / 2
    t = np.clip((d - rc) / hw, -1, 1)
    nz = np.sqrt(np.clip(1 - t * t, 0, 1))
    nx, ny = t * dx / d, t * dy / d
    a = np.clip(hw - np.abs(d - rc) + 0.5, 0, 1)
    return shade(nx, ny, nz, base, **kw), a


def dome(x, y, cx, cy, r, base, height=0.55, **kw):
    """Low dome (button face). height < 1 flattens it."""
    dx, dy = (x - cx) / r, (y - cy) / r
    rr = np.clip(dx * dx + dy * dy, 0, 1)
    nz = np.sqrt(1 - rr) + (1 - height)
    nx, ny = dx * height, dy * height
    n = np.sqrt(nx * nx + ny * ny + nz * nz)
    a = np.clip((r - np.sqrt((x - cx) ** 2 + (y - cy) ** 2)) + 0.5, 0, 1)
    return shade(nx / n, ny / n, nz / n, base, **kw), a


def disc(x, y, cx, cy, r):
    return np.clip(r - np.sqrt((x - cx) ** 2 + (y - cy) ** 2) + 0.5, 0, 1)


def over(dst_rgb, dst_a, rgb, a):
    out_a = a + dst_a * (1 - a)
    out = (rgb * a[..., None] + dst_rgb * dst_a[..., None] * (1 - a[..., None])) / np.maximum(out_a[..., None], 1e-6)
    return out, out_a


def save(rgb, a, path, size):
    img = Image.fromarray(np.dstack([rgb, a * 255]).astype(np.uint8), "RGBA")
    img.resize(size, Image.Resampling.LANCZOS).save(path)


def new(w, h=None):
    h = h or w
    return np.zeros((h, w, 3), np.float32), np.zeros((h, w), np.float32)


BRASS = (214, 168, 74)
WOOD = (118, 74, 40)
NAVY = (22, 34, 50)
GROOVE = (12, 20, 30)


def reel_ring():
    """Reel ring for the Tahan minigame: brass outer rim, dark groove (zones are drawn over it), wooden inner rim."""
    S = 1024
    x, y = grid(S)
    c = S / 2
    rgb, a = new(S)
    # dark groove with an inner shadow toward the top (sunken)
    dx, dy = x - c, y - c
    d = np.sqrt(dx * dx + dy * dy) + 1e-6
    g = (d >= S * 0.295) & (d <= S * 0.445)
    groove = np.array(GROOVE, np.float32) * (0.9 + 0.25 * (dy / d))[..., None]
    ga = np.clip(S * 0.445 - d + 0.5, 0, 1) * np.clip(d - S * 0.295 + 0.5, 0, 1)
    rgb, a = over(rgb, a, groove, ga)
    hub_rgb, hub_a = dome(x, y, c, c, S * 0.27, NAVY, height=0.25, spec=0.25)
    rgb, a = over(rgb, a, hub_rgb, hub_a)
    for r0, r1, col in ((S * 0.445, S * 0.495, BRASS), (S * 0.265, S * 0.30, WOOD)):
        t_rgb, t_a = torus(x, y, c, c, r0, r1, col)
        rgb, a = over(rgb, a, t_rgb, t_a)
    # little brass studs on the outer rim every 30 degrees (reel look)
    for k in range(12):
        ang = k * math.pi / 6
        sx, sy = c + math.sin(ang) * S * 0.47, c - math.cos(ang) * S * 0.47
        s_rgb, s_a = dome(x, y, sx, sy, S * 0.013, (250, 222, 150), height=0.9)
        rgb, a = over(rgb, a, s_rgb, s_a)
    save(rgb, a, OUT / "ui_reel_ring.png", (512, 512))


def ring_band():
    """White bevelled band that exactly fills the reel / dial groove; tinted and radial-filled for the zones."""
    S = 1024
    x, y = grid(S)
    c = S / 2
    t_rgb, t_a = torus(x, y, c, c, S * 0.30, S * 0.44, (235, 235, 235), amb=0.62, dif=0.45, spec=0.35)
    save(t_rgb, t_a, OUT / "ui_ring_band.png", (512, 512))


def dial_half():
    """Half-round gauge face for the Hentak minigame (pivot at the bottom centre of the full circle)."""
    S = 1024
    x, y = grid(S)
    c = S / 2
    rgb, a = new(S)
    dx, dy = x - c, y - c
    d = np.sqrt(dx * dx + dy * dy) + 1e-6
    ga = np.clip(S * 0.445 - d + 0.5, 0, 1) * np.clip(d - S * 0.295 + 0.5, 0, 1)
    rgb, a = over(rgb, a, np.array(GROOVE, np.float32) * (0.9 + 0.25 * (dy / d))[..., None], ga)
    f_rgb, f_a = dome(x, y, c, c, S * 0.29, NAVY, height=0.2, spec=0.2)
    rgb, a = over(rgb, a, f_rgb, f_a)
    t_rgb, t_a = torus(x, y, c, c, S * 0.445, S * 0.495, BRASS)
    rgb, a = over(rgb, a, t_rgb, t_a)
    # tick marks on the face
    for k in range(13):
        ang = -math.pi / 2 + k * math.pi / 12
        for rr in np.linspace(S * 0.235, S * (0.28 if k % 3 == 0 else 0.26), 18):
            px, py = c + math.sin(ang) * rr, c - math.cos(ang) * rr
            m = disc(x, y, px, py, S * (0.006 if k % 3 == 0 else 0.004))
            rgb, a = over(rgb, a, np.full_like(rgb, 210), m)
    # keep the top half + the hub
    keep = np.clip((c + S * 0.06) - y, 0, 1)
    a = a * keep
    rgb = rgb[: int(c + S * 0.06)]
    a = a[: int(c + S * 0.06)]
    save(rgb, a, OUT / "ui_dial_half.png", (512, int((c + S * 0.06) / 2)))


def needle():
    W, H = 128, 512
    x, y = grid(W, H)
    rgb, a = new(W, H)
    # tapered blade: wide at the bottom (pivot), pointed at the top; ridge along the middle for a 3D look
    half = (W * 0.16) * (y / H) ** 0.8 + 2
    t = np.clip((x - W / 2) / half, -1, 1)
    inside = np.clip(half - np.abs(x - W / 2) + 0.5, 0, 1) * (y > H * 0.04) * (y < H * 0.86)
    nz = np.sqrt(np.clip(1 - t * t, 0, 1))
    b_rgb = shade(t * 0.8, np.zeros_like(t) - 0.2, nz, (220, 58, 40))
    rgb, a = over(rgb, a, b_rgb, inside.astype(np.float32))
    h_rgb, h_a = dome(x, y, W / 2, H * 0.86, W * 0.3, BRASS, height=0.9)
    rgb, a = over(rgb, a, h_rgb, h_a)
    save(rgb, a, OUT / "ui_needle.png", (64, 256))


def domed_button(path, rim, face=(236, 236, 236), size=128):
    """Round button that looks pressed out of the panel: wooden/brass torus rim + lit dome face (tinted in code)."""
    S = size * 8
    x, y = grid(S)
    c = S / 2
    rgb, a = new(S)
    # soft contact shadow just under the button (short, not a far drop shadow)
    sh = disc(x, y, c, c + S * 0.025, S * 0.47)
    sh_img = Image.fromarray((sh * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(S * 0.012))
    sh = np.asarray(sh_img, np.float32) / 255 * 0.45
    rgb, a = over(rgb, a, np.zeros_like(rgb), sh)
    f_rgb, f_a = dome(x, y, c, c, S * 0.40, face, height=0.6, amb=0.55, dif=0.55, spec=0.65, power=22)
    rgb, a = over(rgb, a, f_rgb, f_a)
    t_rgb, t_a = torus(x, y, c, c, S * 0.385, S * 0.465, rim)
    rgb, a = over(rgb, a, t_rgb, t_a)
    save(rgb, a, path, (size, size))


def emboss_icon(path):
    """Gives a flat white icon some volume: bevel from the alpha gradient + a top-left light, rim darker below."""
    src = Image.open(path).convert("RGBA")
    W, H = src.size
    big = src.resize((W * 4, H * 4), Image.Resampling.LANCZOS)
    alpha = np.asarray(big.split()[3], np.float32) / 255
    col = np.asarray(big.convert("RGB"), np.float32)
    blur = np.asarray(Image.fromarray((alpha * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)), np.float32) / 255
    gy, gx = np.gradient(blur)
    n = np.sqrt(gx * gx + gy * gy + 0.004)
    nx, ny, nz = -gx / n, -gy / n, 0.063 / n
    ndl = np.clip(nx * LIGHT[0] + ny * LIGHT[1] + nz * LIGHT[2], 0, 1)
    k = 0.62 + 0.55 * ndl
    hi = np.clip((ndl - 0.85) * 4, 0, 1) * 60
    rgb = np.clip(col * k[..., None] + hi[..., None], 0, 255)
    out = Image.fromarray(np.dstack([rgb, alpha * 255]).astype(np.uint8), "RGBA").resize((W, H), Image.Resampling.LANCZOS)
    out.save(path)


def volumize_art(path):
    """Shop art: edge bevel (emboss) plus a soft top-left to bottom-right light falloff, so painted items read as
    rounded objects instead of flat stickers."""
    emboss_icon(path)
    img = Image.open(path).convert("RGBA")
    W, H = img.size
    arr = np.asarray(img, np.float32)
    x, y = grid(W, H)
    fall = 1.12 - 0.28 * ((x / W) * 0.45 + (y / H) * 0.85)
    arr[..., :3] = np.clip(arr[..., :3] * fall[..., None], 0, 255)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def main():
    # start from the flat sources every time so the bevel passes never stack up
    import sys
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    import generate_ui_assets
    generate_ui_assets.main()
    reel_ring()
    ring_band()
    dial_half()
    needle()
    domed_button(OUT / "ui_circle_wood_btn.png", WOOD)
    domed_button(OUT / "ui_circle_btn.png", (70, 56, 40))
    # HUD / button icons: give the white glyphs a bevel
    for p in sorted(ICONS.glob("ico_*.png")):
        emboss_icon(p)
    for p in sorted(ICONS.glob("item_*.png")):
        volumize_art(p)
    print("3D UI sprites written")


if __name__ == "__main__":
    main()
