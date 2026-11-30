#!/usr/bin/env python3
"""
Generates high-resolution supersampled wooden maritime UI sprites, 9-slice frames,
circular liquid orbs, medallions, and crisp vector-style icons (no emoji) into:
  My project (1)/Assets/Resources/UI/
Samples real wood textures from My project (1)/Assets/Models/Textures/T_Wood*.png.
"""

import math
import os
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
TEX_DIR = ROOT / "My project (1)" / "Assets" / "Models" / "Textures"
OUT_DIR = ROOT / "My project (1)" / "Assets" / "Resources" / "UI"
ICON_DIR = OUT_DIR / "Icons"


def ensure_dirs():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    ICON_DIR.mkdir(parents=True, exist_ok=True)


def load_wood(name: str, fallback_rgb=(128, 86, 50)) -> Image.Image:
    p = TEX_DIR / name
    if p.exists():
        return Image.open(p).convert("RGBA")
    img = Image.new("RGBA", (256, 256), fallback_rgb + (255,))
    return img


def tile_wood(wood: Image.Image, w: int, h: int, tint=(1.0, 1.0, 1.0), bright=1.0, contrast=1.0, rotate90=False) -> Image.Image:
    src = wood.copy()
    if rotate90:
        src = src.transpose(Image.Transpose.ROTATE_90)
    if bright != 1.0:
        src = ImageEnhance.Brightness(src).enhance(bright)
    if contrast != 1.0:
        src = ImageEnhance.Contrast(src).enhance(contrast)
    if tint != (1.0, 1.0, 1.0):
        r, g, b, a = src.split()
        r = r.point(lambda v: min(255, int(v * tint[0])))
        g = g.point(lambda v: min(255, int(v * tint[1])))
        b = b.point(lambda v: min(255, int(v * tint[2])))
        src = Image.merge("RGBA", (r, g, b, a))

    canvas = Image.new("RGBA", (w, h))
    tw, th = src.size
    for y in range(0, h, th):
        for x in range(0, w, tw):
            canvas.paste(src, (x, y))
    return canvas


def rounded_mask(w: int, h: int, r: int) -> Image.Image:
    m = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=r, fill=255)
    return m


def add_brass_rivet(draw: ImageDraw.ImageDraw, cx: float, cy: float, r: float):
    draw.ellipse([cx - r - 1, cy - r - 1, cx + r + 1, cy + r + 1], fill=(38, 22, 10, 220))
    draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(214, 168, 72, 255), outline=(120, 82, 26, 255), width=2)
    draw.ellipse([cx - r * 0.55, cy - r * 0.65, cx + r * 0.15, cy + r * 0.05], fill=(255, 238, 175, 210))
    # Screw slot
    draw.line([cx - r * 0.45, cy - r * 0.15, cx + r * 0.45, cy + r * 0.15], fill=(95, 62, 18, 200), width=max(2, int(r * 0.25)))


def build_wood_panel(path: Path, size: int, wood_img: Image.Image,
                     frame_tint, interior_color, brass_border=True, rivets=True,
                     corner_r=28, border_w=26, inner_shade=True):
    """Creates a crisp 2x supersampled 9-slice wooden framed panel."""
    S = 2
    W, H = size * S, size * S
    R = corner_r * S
    BW = border_w * S

    # Outer carved wood texture
    frame = tile_wood(wood_img, W, H, tint=frame_tint, bright=1.08, contrast=1.18)
    outer_m = rounded_mask(W, H, R)
    frame.putalpha(outer_m)

    # Outer bevel highlight + bottom drop edge
    bevel = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(bevel)
    bd.rounded_rectangle([2, 2, W - 3, H - 3], radius=R - 2, outline=(255, 228, 178, 120), width=4)
    bd.rounded_rectangle([6, 6, W - 7, H - 7], radius=R - 6, outline=(32, 18, 8, 150), width=4)
    if brass_border:
        bd.rounded_rectangle([12, 12, W - 13, H - 13], radius=max(8, R - 12), outline=(218, 172, 78, 220), width=3)
    frame = Image.alpha_composite(frame, bevel)

    # Recessed interior (warm dark-slate or oiled wood or tackle-box olive)
    inner = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    idraw = ImageDraw.Draw(inner)
    ix0, iy0, ix1, iy1 = BW, BW, W - BW - 1, H - BW - 1
    ir = max(10, R - BW // 2)
    idraw.rounded_rectangle([ix0, iy0, ix1, iy1], radius=ir, fill=interior_color)

    if inner_shade:
        # Subtle inner vignette shadow along top & sides
        idraw.rounded_rectangle([ix0, iy0, ix1, iy1], radius=ir, outline=(10, 14, 18, 170), width=8)
        idraw.rounded_rectangle([ix0 + 4, iy0 + 4, ix1 - 4, iy1 - 4], radius=max(6, ir - 4), outline=(255, 232, 188, 42), width=3)

    res = Image.alpha_composite(frame, inner)
    if rivets:
        rd = ImageDraw.Draw(res)
        off = BW * 0.56
        rr = 7 * S
        for cx, cy in [(off, off), (W - off, off), (off, H - off), (W - off, H - off)]:
            add_brass_rivet(rd, cx, cy, rr)

    res = res.resize((size, size), Image.Resampling.LANCZOS)
    res.save(path)


def build_planks_bg(path: Path, wood_img: Image.Image, size=512):
    """Horizontal dock planks background inspired by reference #1."""
    canvas = tile_wood(wood_img, size, size, tint=(1.12, 1.02, 0.88), bright=0.98, contrast=1.12)
    draw = ImageDraw.Draw(canvas)
    plank_h = 64
    for idx, y in enumerate(range(0, size, plank_h)):
        # Dark plank seam + top highlight
        draw.line([0, y, size, y], fill=(42, 26, 14, 220), width=4)
        draw.line([0, y + 3, size, y + 3], fill=(235, 200, 148, 70), width=2)
        # Staggered vertical plank joint
        jx = ((idx * 173 + 96) % (size - 80)) + 40
        draw.line([jx, y, jx, y + plank_h], fill=(42, 26, 14, 190), width=3)
        add_brass_rivet(draw, jx - 12, y + plank_h // 2, 3.5)
        add_brass_rivet(draw, jx + 12, y + plank_h // 2, 3.5)
    canvas.save(path)


def build_parchment_card(path: Path, size=192):
    """Warm nautical parchment card for readable inventory/species rows."""
    S = 2
    W, H = size * S, size * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    R = 22 * S
    d.rounded_rectangle([4, 4, W - 5, H - 5], radius=R, fill=(242, 229, 198, 252), outline=(126, 86, 46, 255), width=6)
    d.rounded_rectangle([12, 12, W - 13, H - 13], radius=R - 8, outline=(255, 248, 232, 180), width=3)
    d.rounded_rectangle([18, 18, W - 19, H - 19], radius=R - 12, outline=(176, 140, 92, 110), width=2)
    img.resize((size, size), Image.Resampling.LANCZOS).save(path)


def build_wood_banner(path: Path, w: int, h: int, wood_img: Image.Image, tint=(1.05, 0.85, 0.62)):
    """Horizontal carved wooden header ribbon with brass trim & bevel."""
    S = 2
    W, H = w * S, h * S
    base = tile_wood(wood_img, W, H, tint=tint, bright=1.02, contrast=1.18)
    m = rounded_mask(W, H, 18 * S)
    base.putalpha(m)
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    # Bottom bevel shadow & top edge shine
    d.rounded_rectangle([2, 2, W - 3, H - 3], radius=18 * S, outline=(255, 224, 154, 135), width=4)
    d.rounded_rectangle([8, 8, W - 9, H - 9], radius=14 * S, outline=(218, 170, 74, 215), width=3)
    # Top gloss band
    d.rounded_rectangle([12, 8, W - 13, int(H * 0.42)], radius=10 * S, fill=(255, 240, 200, 38))
    res = Image.alpha_composite(base, ov)
    rd = ImageDraw.Draw(res)
    add_brass_rivet(rd, 22 * S, H // 2, 6 * S)
    add_brass_rivet(rd, W - 22 * S, H // 2, 6 * S)
    res.resize((w, h), Image.Resampling.LANCZOS).save(path)


def build_tintable_wood_button(path: Path, w=192, h=80):
    """Grayscale wood-textured beveled button with chunky bottom bevel & glossy top arc (tintable)."""
    S = 2
    W, H = w * S, h * S
    R = 16 * S
    wood_gray = tile_wood(load_wood("T_WoodGray_A.png"), W, H, bright=1.18, contrast=0.82)
    # Make luminance bright enough (~215) so Unity Color tint stays vibrant
    wood_gray = wood_gray.convert("L")
    wood_gray = wood_gray.point(lambda v: min(255, int(175 + v * 0.34)))
    base = Image.merge("RGBA", (wood_gray, wood_gray, wood_gray, Image.new("L", (W, H), 255)))
    base.putalpha(rounded_mask(W, H, R))

    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    # Dark bottom bevel lip (5px at 1x)
    d.rounded_rectangle([0, 0, W - 1, H - 1], radius=R, outline=(40, 40, 40, 180), width=4)
    d.rectangle([0, H - 12 * S, W, H], fill=(0, 0, 0, 75))
    # Top bright bevel + candy glass arc
    d.rounded_rectangle([4, 4, W - 5, H - 12 * S], radius=R - 4, outline=(255, 255, 255, 165), width=3)
    d.rounded_rectangle([10, 8, W - 11, int(H * 0.44)], radius=R - 8, fill=(255, 255, 255, 58))
    res = Image.alpha_composite(base, ov)
    res.putalpha(rounded_mask(W, H, R))
    res.resize((w, h), Image.Resampling.LANCZOS).save(path)


def build_tackle_tab(path: Path, w=160, h=72):
    """Folder-style tackle-box top tab (tintable)."""
    S = 2
    W, H = w * S, h * S
    R = 16 * S
    m = Image.new("L", (W, H), 0)
    md = ImageDraw.Draw(m)
    md.rounded_rectangle([0, 0, W - 1, H + R], radius=R, fill=255)

    img = Image.new("RGBA", (W, H), (225, 225, 225, 255))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([3, 3, W - 4, H + R], radius=R - 2, outline=(255, 255, 255, 200), width=4)
    d.rounded_rectangle([8, 6, W - 9, int(H * 0.45)], radius=R - 6, fill=(255, 255, 255, 55))
    img.putalpha(m)
    img.resize((w, h), Image.Resampling.LANCZOS).save(path)


def build_wood_pill(path: Path, w=192, h=64):
    """Clean tintable capsule: opaque fill + one dark rim. Tester feedback 2026-11-29: the inner cream ring and the
    top gloss band read as a stray white line / light stripe on every oval, and the slight transparency let the wood
    grain of headers show through."""
    S = 2
    W, H = w * S, h * S
    R = H // 2 - 2
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([2, 2, W - 3, H - 3], radius=R, fill=(235, 235, 235, 255), outline=(50, 38, 26, 235), width=4)
    img.resize((w, h), Image.Resampling.LANCZOS).save(path)


def build_orb_assets():
    """Creates ornate RPG liquid orb frame, tintable liquid fill, and solid mask."""
    S = 4
    SZ = 256
    W = SZ * S
    cx = cy = W // 2

    # 1. Mask (pure white anti-aliased circle inset slightly inside frame)
    mask = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    md = ImageDraw.Draw(mask)
    mr = int(W * 0.39)
    md.ellipse([cx - mr, cy - mr, cx + mr, cy + mr], fill=(255, 255, 255, 255))
    mask.resize((SZ, SZ), Image.Resampling.LANCZOS).save(OUT_DIR / "ui_orb_mask.png")

    # 2. Liquid radial sphere (white-to-gray radial lighting so tint looks volumetric)
    liq = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ld = ImageDraw.Draw(liq)
    for step in range(40):
        t = step / 39.0
        r = int(mr * (1.0 - t * 0.88))
        v = int(170 + 85 * (t ** 0.7))
        ox = int(-mr * 0.14 * t)
        oy = int(-mr * 0.18 * t)
        ld.ellipse([cx + ox - r, cy + oy - r, cx + ox + r, cy + oy + r], fill=(v, v, v, 255))
    liq.resize((SZ, SZ), Image.Resampling.LANCZOS).save(OUT_DIR / "ui_orb_fill.png")

    # 3. Carved bronze/wood bezel ring + glass shine overlay
    ring = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    rd = ImageDraw.Draw(ring)
    r_out = int(W * 0.475)
    r_mid = int(W * 0.43)
    r_in = int(W * 0.39)
    # Drop shadow
    rd.ellipse([cx - r_out - 8, cy - r_out + 10, cx + r_out + 8, cy + r_out + 18], fill=(12, 8, 4, 150))
    # Dark wood outer ring
    rd.ellipse([cx - r_out, cy - r_out, cx + r_out, cy + r_out], fill=(72, 46, 26, 255), outline=(36, 22, 10, 255), width=6)
    # Brushed brass inner ring
    rd.ellipse([cx - r_mid, cy - r_mid, cx + r_mid, cy + r_mid], fill=(186, 138, 56, 255), outline=(245, 212, 128, 230), width=5)
    # Cut inner glass hole (dark backing stays transparent!)
    cut = Image.new("L", (W, W), 255)
    cd = ImageDraw.Draw(cut)
    cd.ellipse([cx - r_in, cy - r_in, cx + r_in, cy + r_in], fill=0)
    r_alpha = ImageChops.multiply(ring.split()[3], cut)
    ring.putalpha(r_alpha)

    # Glass dome reflection inside orb
    glass = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glass)
    gd.ellipse([cx - r_in, cy - r_in, cx + r_in, cy + r_in], outline=(255, 255, 255, 75), width=10)
    gd.arc([cx - int(r_in * 0.82), cy - int(r_in * 0.85), cx + int(r_in * 0.82), cy + int(r_in * 0.5)],
           start=205, end=335, fill=(255, 255, 255, 165), width=18)
    # 4 cardinal brass rivets on bezel
    card_r = (r_out + r_in) * 0.5
    for ang in [0, 90, 180, 270]:
        rad = math.radians(ang)
        add_brass_rivet(rd, cx + card_r * math.cos(rad), cy + card_r * math.sin(rad), 16)

    combined = Image.alpha_composite(glass, ring)
    combined.resize((SZ, SZ), Image.Resampling.LANCZOS).save(OUT_DIR / "ui_orb_ring.png")


def build_medallion_ring():
    """Ornate carved wood & gold maritime helm medallion ring (Reference #5)."""
    S = 4
    SZ = 360
    W = SZ * S
    cx = cy = W // 2
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    r_out = int(W * 0.455)
    r_brass = int(W * 0.425)
    r_in = int(W * 0.37)

    # 8 small wooden helm spokes around the outer ring!
    for i in range(8):
        ang = math.radians(i * 45)
        x1 = cx + (r_out - 24) * math.cos(ang)
        y1 = cy + (r_out - 24) * math.sin(ang)
        x2 = cx + (r_out + 38) * math.cos(ang)
        y2 = cy + (r_out + 38) * math.sin(ang)
        d.line([x1, y1, x2, y2], fill=(122, 78, 38, 255), width=26)
        d.ellipse([x2 - 15, y2 - 15, x2 + 15, y2 + 15], fill=(214, 168, 72, 255), outline=(72, 44, 18, 255), width=4)

    d.ellipse([cx - r_out, cy - r_out, cx + r_out, cy + r_out], fill=(92, 56, 28, 255), outline=(38, 22, 10, 255), width=8)
    d.ellipse([cx - r_brass, cy - r_brass, cx + r_brass, cy + r_brass], fill=(210, 164, 72, 255), outline=(255, 232, 156, 220), width=6)

    # Cut transparent center
    cut = Image.new("L", (W, W), 255)
    cd = ImageDraw.Draw(cut)
    cd.ellipse([cx - r_in, cy - r_in, cx + r_in, cy + r_in], fill=0)
    img.putalpha(ImageChops.multiply(img.split()[3], cut))

    d2 = ImageDraw.Draw(img)
    d2.ellipse([cx - r_in, cy - r_in, cx + r_in, cy + r_in], outline=(58, 36, 16, 220), width=8)
    for ang in [0, 90, 180, 270]:
        rad = math.radians(ang)
        rr = (r_brass + r_in) * 0.52
        add_brass_rivet(d2, cx + rr * math.cos(rad), cy + rr * math.sin(rad), 18)

    img.resize((SZ, SZ), Image.Resampling.LANCZOS).save(OUT_DIR / "ui_medallion_ring.png")


def build_ring_progress():
    """Smooth anti-aliased ring for Image.Type.Filled Radial360 gauges (Eco%, Progress)."""
    S = 4
    SZ = 192
    W = SZ * S
    cx = cy = W // 2
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    r_out = int(W * 0.47)
    r_in = int(W * 0.36)
    d.ellipse([cx - r_out, cy - r_out, cx + r_out, cy + r_out], fill=(255, 255, 255, 255))
    cut = Image.new("L", (W, W), 255)
    ImageDraw.Draw(cut).ellipse([cx - r_in, cy - r_in, cx + r_in, cy + r_in], fill=0)
    img.putalpha(ImageChops.multiply(img.split()[3], cut))
    img.resize((SZ, SZ), Image.Resampling.LANCZOS).save(OUT_DIR / "ui_ring_progress.png")


def build_circle_button(path: Path, sz=128, wood_ring=False):
    """Flat round button: no drop shadow and no glossy arc (tester 2026-11-30: the white arc looked like a glitch
    and thin rings vanished when scaled down, so the outer ring is thick)."""
    S = 4
    W = sz * S
    cx = cy = W // 2
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    r = int(W * 0.47)
    if wood_ring:
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(104, 66, 34, 255), outline=(42, 24, 10, 255), width=14)
        r2 = int(r * 0.80)
        d.ellipse([cx - r2, cy - r2, cx + r2, cy + r2], fill=(232, 232, 232, 255), outline=(245, 208, 128, 255), width=12)
    else:
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(238, 238, 238, 255), outline=(65, 50, 35, 255), width=16)
    img.resize((sz, sz), Image.Resampling.LANCZOS).save(path)


def build_cast_wheel():
    """Tactile Fishing Clash style circular CAST centerpiece + curved brass/wood arc above."""
    S = 4
    SZ = 256
    W = SZ * S
    cx = cy = W // 2
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    r0 = int(W * 0.46)
    r1 = int(W * 0.41)
    r2 = int(W * 0.36)
    # no drop shadow and no glossy arc (tester 2026-11-30)
    d.ellipse([cx - r0, cy - r0, cx + r0, cy + r0], fill=(86, 52, 26, 255), outline=(34, 18, 8, 255), width=10)
    d.ellipse([cx - r1, cy - r1, cx + r1, cy + r1], fill=(212, 168, 74, 255), outline=(255, 232, 158, 220), width=6)
    d.ellipse([cx - r2, cy - r2, cx + r2, cy + r2], fill=(242, 108, 36, 255), outline=(255, 188, 128, 255), width=8)
    img.resize((SZ, SZ), Image.Resampling.LANCZOS).save(OUT_DIR / "ui_cast_circle.png")

    # Curved top arc badge
    AW, AH = 360 * S, 120 * S
    arc = Image.new("RGBA", (AW, AH), (0, 0, 0, 0))
    ad = ImageDraw.Draw(arc)
    ad.pieslice([16 * S, 12 * S, AW - 16 * S, AH * 3], start=210, end=330, fill=(68, 44, 22, 240), outline=(214, 168, 72, 255), width=10)
    cut = Image.new("L", (AW, AH), 255)
    ImageDraw.Draw(cut).pieslice([68 * S, 54 * S, AW - 68 * S, AH * 3 - 40 * S], start=200, end=340, fill=0)
    arc.putalpha(ImageChops.multiply(arc.split()[3], cut))
    arc.resize((360, 120), Image.Resampling.LANCZOS).save(OUT_DIR / "ui_cast_arc.png")


# ---------------------------------------------------------------------- Crisp Vector Icons (4x supersampled -> 128x128)
def draw_icon(name: str, drawer_fn, color_mode=False):
    S = 4
    SZ = 128
    W = SZ * S
    if color_mode:
        img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        drawer_fn(d, W)
        img.resize((SZ, SZ), Image.Resampling.LANCZOS).save(ICON_DIR / f"{name}.png")
        return

    # Draw monochrome white mask in "L" mode so fill=0 punches true transparent cutouts!
    mask = Image.new("L", (W, W), 0)
    md = ImageDraw.Draw(mask)
    drawer_fn(md, W)

    img = Image.new("RGBA", (W, W), (255, 255, 255, 255))
    img.putalpha(mask)

    # Crisp dark drop shadow underneath
    shadow = Image.new("RGBA", (W, W), (18, 12, 6, 0))
    s_alpha = mask.filter(ImageFilter.GaussianBlur(radius=3))
    shadow.putalpha(s_alpha.point(lambda v: min(120, int(v * 0.5))))
    offset_shadow = ImageChops.offset(shadow, 0, 3)
    img = Image.alpha_composite(offset_shadow, img)
    img.resize((SZ, SZ), Image.Resampling.LANCZOS).save(ICON_DIR / f"{name}.png")


WH = 255


def ico_coin(d, W):
    cx, cy = W // 2, W // 2
    r = int(W * 0.36)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=WH, width=30, fill=80)
    d.ellipse([cx - r * 0.72, cy - r * 0.72, cx + r * 0.72, cy + r * 0.72], outline=WH, width=12)
    d.line([cx, cy - r * 0.42, cx, cy + r * 0.42], fill=WH, width=22)
    d.line([cx - r * 0.28, cy - r * 0.16, cx + r * 0.28, cy - r * 0.16], fill=WH, width=18)
    d.line([cx - r * 0.28, cy + r * 0.16, cx + r * 0.28, cy + r * 0.16], fill=WH, width=18)


def ico_fish(d, W):
    cx, cy = W * 0.46, W * 0.50
    rx, ry = W * 0.29, W * 0.18
    d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=WH)
    d.polygon([(cx + rx * 0.75, cy), (W * 0.90, cy - W * 0.19), (W * 0.82, cy), (W * 0.90, cy + W * 0.19)], fill=WH)
    d.polygon([(cx - W * 0.04, cy - ry * 0.85), (cx + W * 0.12, cy - ry * 1.45), (cx + W * 0.16, cy - ry * 0.7)], fill=WH)
    d.polygon([(cx - W * 0.02, cy + ry * 0.8), (cx + W * 0.08, cy + ry * 1.35), (cx + W * 0.13, cy + ry * 0.7)], fill=WH)
    ex, ey = cx - rx * 0.52, cy - ry * 0.16
    er = W * 0.045
    d.ellipse([ex - er, ey - er, ex + er, ey + er], fill=0)


def ico_energy(d, W):
    pts = [(W * 0.58, W * 0.12), (W * 0.24, W * 0.54), (W * 0.48, W * 0.54),
           (W * 0.38, W * 0.88), (W * 0.76, W * 0.44), (W * 0.52, W * 0.44)]
    d.polygon(pts, fill=WH)


def ico_fuel(d, W):
    d.rounded_rectangle([W * 0.24, W * 0.24, W * 0.76, W * 0.86], radius=28, fill=WH)
    d.polygon([(W * 0.26, W * 0.24), (W * 0.40, W * 0.12), (W * 0.66, W * 0.12), (W * 0.74, W * 0.24)], fill=WH)
    d.rounded_rectangle([W * 0.44, W * 0.17, W * 0.62, W * 0.25], radius=6, fill=0)
    d.polygon([(W * 0.28, W * 0.20), (W * 0.14, W * 0.12), (W * 0.20, W * 0.08), (W * 0.36, W * 0.16)], fill=WH)
    d.line([W * 0.36, W * 0.42, W * 0.64, W * 0.72], fill=0, width=22)
    d.line([W * 0.64, W * 0.42, W * 0.36, W * 0.72], fill=0, width=22)


def ico_crate(d, W):
    d.rounded_rectangle([W * 0.16, W * 0.30, W * 0.84, W * 0.82], radius=22, outline=WH, width=26, fill=75)
    d.line([W * 0.16, W * 0.48, W * 0.84, W * 0.48], fill=WH, width=20)
    d.rounded_rectangle([W * 0.38, W * 0.18, W * 0.62, W * 0.32], radius=14, outline=WH, width=20)
    d.rectangle([W * 0.44, W * 0.42, W * 0.56, W * 0.58], fill=WH)


def ico_leaf(d, W):
    d.polygon([(W * 0.20, W * 0.80), (W * 0.24, W * 0.36), (W * 0.52, W * 0.18),
               (W * 0.82, W * 0.18), (W * 0.78, W * 0.54), (W * 0.56, W * 0.76)], fill=WH)
    d.line([W * 0.16, W * 0.84, W * 0.66, W * 0.34], fill=0, width=18)


def ico_star(d, W):
    cx, cy = W / 2, W / 2
    pts = []
    for i in range(10):
        ang = math.radians(i * 36 - 90)
        r = W * (0.38 if i % 2 == 0 else 0.17)
        pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
    d.polygon(pts, fill=WH)


def ico_shield(d, W):
    pts = [(W * 0.50, W * 0.12), (W * 0.82, W * 0.24), (W * 0.78, W * 0.58),
           (W * 0.50, W * 0.88), (W * 0.22, W * 0.58), (W * 0.18, W * 0.24)]
    d.polygon(pts, fill=WH)
    d.line([W * 0.34, W * 0.50, W * 0.46, W * 0.62, W * 0.68, W * 0.38], fill=0, width=26)


def ico_siren(d, W):
    d.rounded_rectangle([W * 0.30, W * 0.32, W * 0.70, W * 0.76], radius=44, fill=WH)
    d.rectangle([W * 0.24, W * 0.74, W * 0.76, W * 0.86], fill=WH)
    # Rays
    for dx, dy in [(-0.28, -0.22), (0, -0.32), (0.28, -0.22)]:
        d.line([W * (0.5 + dx * 0.6), W * (0.45 + dy * 0.6), W * (0.5 + dx), W * (0.45 + dy)], fill=WH, width=18)


def ico_rod(d, W):
    # Curved fishing rod + line + lure
    d.line([W * 0.14, W * 0.84, W * 0.52, W * 0.36, W * 0.82, W * 0.18], fill=WH, width=22)
    d.ellipse([W * 0.26, W * 0.60, W * 0.42, W * 0.76], outline=WH, width=16)
    d.line([W * 0.82, W * 0.18, W * 0.82, W * 0.62], fill=WH, width=10)
    d.arc([W * 0.70, W * 0.58, W * 0.84, W * 0.78], start=0, end=190, fill=WH, width=16)


def ico_hook(d, W):
    cx = W * 0.52
    d.ellipse([cx - 28, W * 0.12, cx + 28, W * 0.24], outline=WH, width=14)
    d.line([cx, W * 0.24, cx, W * 0.66], fill=WH, width=22)
    d.arc([cx - W * 0.28, W * 0.44, cx + 10, W * 0.86], start=0, end=190, fill=WH, width=22)
    d.polygon([(cx - W * 0.28, W * 0.58), (cx - W * 0.34, W * 0.44), (cx - W * 0.16, W * 0.56)], fill=WH)


def ico_bubu(d, W):
    # Woven trap dome + grid ribs
    d.rounded_rectangle([W * 0.16, W * 0.24, W * 0.84, W * 0.80], radius=64, outline=WH, width=20)
    d.line([W * 0.36, W * 0.26, W * 0.36, W * 0.78], fill=WH, width=14)
    d.line([W * 0.50, W * 0.26, W * 0.50, W * 0.78], fill=WH, width=14)
    d.line([W * 0.64, W * 0.26, W * 0.64, W * 0.78], fill=WH, width=14)
    d.line([W * 0.18, W * 0.52, W * 0.82, W * 0.52], fill=WH, width=14)


def ico_net(d, W):
    # Crosshatched net mesh
    for i in range(4):
        t = 0.22 + i * 0.18
        d.line([W * 0.18, W * t, W * 0.82, W * (t + 0.08)], fill=WH, width=14)
        d.line([W * t, W * 0.18, W * (t + 0.08), W * 0.82], fill=WH, width=14)
    d.rounded_rectangle([W * 0.16, W * 0.16, W * 0.84, W * 0.84], radius=24, outline=WH, width=20)


def ico_bomb(d, W):
    d.ellipse([W * 0.20, W * 0.30, W * 0.74, W * 0.84], fill=WH)
    d.rectangle([W * 0.44, W * 0.20, W * 0.58, W * 0.34], fill=WH)
    d.arc([W * 0.48, W * 0.06, W * 0.82, W * 0.34], start=180, end=330, fill=WH, width=14)
    # Star spark
    sx, sy = W * 0.82, W * 0.18
    for a in range(0, 360, 45):
        r = math.radians(a)
        d.line([sx, sy, sx + 34 * math.cos(r), sy + 34 * math.sin(r)], fill=WH, width=10)


def draw_shrimp(d, ox, oy, size, body, edge=None, eye=0, legs=None):
    """C-curled shrimp in a size x size box: head at the upper right, body curling round to a fan tail
    at the bottom, legs inside the curl, two long feelers. Used by the HUD icon and the shop art."""
    cx, cy, R = ox + size * 0.46, oy + size * 0.52, size * 0.26
    legs = legs if legs is not None else body
    def pt(deg, rr=R):
        a = math.radians(deg)
        return cx + rr * math.cos(a), cy - rr * math.sin(a)
    # feelers first (behind the head)
    hx, hy = pt(28)
    d.line([hx, hy, ox + size * 0.97, oy + size * 0.04], fill=body, width=max(3, int(size * 0.018)))
    d.line([hx, hy, ox + size * 0.99, oy + size * 0.22], fill=body, width=max(3, int(size * 0.018)))
    # legs point into the curl
    for deg in (60, 95, 130, 165):
        x0, y0 = pt(deg, R * 0.80)
        x1, y1 = pt(deg + 8, R * 0.30)
        d.line([x0, y0, x1, y1], fill=legs, width=max(3, int(size * 0.022)))
    # tail fan at the end of the curl
    tx, ty = pt(262)
    t = size * 0.13
    d.polygon([(tx + t * 0.2, ty - t * 0.4), (tx + t * 1.25, ty + t * 0.55), (tx + t * 0.1, ty + t * 1.0),
               (tx - t * 1.0, ty + t * 0.75)], fill=body, outline=edge)
    # body segments from tail to head, getting thicker toward the head
    steps = 9
    for i in range(steps + 1):
        deg = 255 - i * (230 / steps)
        x, y = pt(deg)
        r = size * (0.075 + 0.055 * i / steps)
        d.ellipse([x - r, y - r, x + r, y + r], fill=body, outline=edge, width=max(2, int(size * 0.012)) if edge else 0)
    # head with eye
    r = size * 0.15
    d.ellipse([hx - r, hy - r * 0.8, hx + r, hy + r * 0.8], fill=body, outline=edge, width=max(2, int(size * 0.012)) if edge else 0)
    e = size * 0.035
    d.ellipse([hx + r * 0.25 - e, hy - r * 0.35 - e, hx + r * 0.25 + e, hy - r * 0.35 + e], fill=eye)


def ico_bait(d, W):
    draw_shrimp(d, W * 0.04, W * 0.06, W * 0.92, WH, None, 0, WH)


def ico_clock(d, W):
    cx, cy, r = W // 2, W // 2, int(W * 0.38)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=WH, width=30)
    d.line([cx, cy, cx, cy - r * 0.62], fill=WH, width=24)
    d.line([cx, cy, cx + r * 0.48, cy + r * 0.20], fill=WH, width=24)
    d.ellipse([cx - 22, cy - 22, cx + 22, cy + 22], fill=WH)


def ico_meal(d, W):
    # Rice bowl + chopsticks
    d.chord([W * 0.16, W * 0.26, W * 0.84, W * 0.86], start=0, end=180, fill=WH)
    d.arc([W * 0.22, W * 0.26, W * 0.78, W * 0.62], start=180, end=360, fill=WH, width=28)
    d.line([W * 0.38, W * 0.16, W * 0.82, W * 0.38], fill=WH, width=14)
    d.line([W * 0.30, W * 0.26, W * 0.82, W * 0.46], fill=WH, width=14)


def ico_ice(d, W):
    d.rounded_rectangle([W * 0.22, W * 0.22, W * 0.78, W * 0.78], radius=24, outline=WH, width=22, fill=75)
    d.line([W * 0.34, W * 0.36, W * 0.56, W * 0.36], fill=WH, width=16)
    d.line([W * 0.34, W * 0.36, W * 0.34, W * 0.58], fill=WH, width=16)


def ico_book(d, W):
    d.rounded_rectangle([W * 0.18, W * 0.16, W * 0.82, W * 0.84], radius=20, outline=WH, width=24, fill=80)
    d.line([W * 0.34, W * 0.18, W * 0.34, W * 0.82], fill=WH, width=18)
    d.line([W * 0.46, W * 0.36, W * 0.70, W * 0.36], fill=WH, width=18)
    d.line([W * 0.46, W * 0.52, W * 0.70, W * 0.52], fill=WH, width=18)


def ico_compass(d, W):
    cx = cy = W / 2
    r = W * 0.36
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=WH, width=20)
    d.polygon([(cx + W * 0.18, cy - W * 0.18), (cx + 18, cy + 18), (cx - 18, cy - 18)], fill=WH)
    d.polygon([(cx - W * 0.18, cy + W * 0.18), (cx + 18, cy + 18), (cx - 18, cy - 18)], fill=150)


def ico_anchor(d, W):
    cx = W / 2
    d.ellipse([cx - 26, W * 0.12, cx + 26, W * 0.25], outline=WH, width=16)
    d.line([cx, W * 0.25, cx, W * 0.82], fill=WH, width=22)
    d.line([W * 0.30, W * 0.38, W * 0.70, W * 0.38], fill=WH, width=18)
    d.arc([W * 0.18, W * 0.42, W * 0.82, W * 0.84], start=10, end=170, fill=WH, width=22)


def ico_trash(d, W):
    d.line([W * 0.24, W * 0.26, W * 0.76, W * 0.26], fill=WH, width=20)
    d.rectangle([W * 0.40, W * 0.16, W * 0.60, W * 0.26], fill=WH)
    d.polygon([(W * 0.28, W * 0.32), (W * 0.72, W * 0.32), (W * 0.66, W * 0.84), (W * 0.34, W * 0.84)], fill=WH)


def ico_shop(d, W):
    # Market canopy + crate
    d.polygon([(W * 0.16, W * 0.34), (W * 0.84, W * 0.34), (W * 0.76, W * 0.18), (W * 0.24, W * 0.18)], fill=WH)
    d.rounded_rectangle([W * 0.20, W * 0.38, W * 0.80, W * 0.82], radius=16, outline=WH, width=20)
    d.rectangle([W * 0.42, W * 0.56, W * 0.58, W * 0.82], fill=WH)


def ico_inn(d, W):
    d.ellipse([W * 0.24, W * 0.18, W * 0.78, W * 0.76], fill=WH)
    d.ellipse([W * 0.40, W * 0.14, W * 0.88, W * 0.64], fill=0)
    d.ellipse([W * 0.26, W * 0.26, W * 0.34, W * 0.34], fill=WH)


def ico_sail(d, W):
    d.polygon([(W * 0.48, W * 0.14), (W * 0.48, W * 0.62), (W * 0.80, W * 0.56)], fill=WH)
    d.polygon([(W * 0.42, W * 0.22), (W * 0.20, W * 0.58), (W * 0.42, W * 0.58)], fill=190)
    d.polygon([(W * 0.14, W * 0.66), (W * 0.86, W * 0.66), (W * 0.74, W * 0.84), (W * 0.26, W * 0.84)], fill=WH)


def ico_settings(d, W):
    cx = cy = W / 2
    for i in range(8):
        ang = math.radians(i * 45)
        x1 = cx + W * 0.24 * math.cos(ang)
        y1 = cy + W * 0.24 * math.sin(ang)
        x2 = cx + W * 0.39 * math.cos(ang)
        y2 = cy + W * 0.39 * math.sin(ang)
        d.line([x1, y1, x2, y2], fill=WH, width=42)
    r_out = W * 0.29
    r_in = W * 0.14
    d.ellipse([cx - r_out, cy - r_out, cx + r_out, cy + r_out], fill=WH)
    d.ellipse([cx - r_in, cy - r_in, cx + r_in, cy + r_in], fill=0)


def ico_sound(d, W, muted=False):
    d.polygon([(W * 0.18, W * 0.40), (W * 0.34, W * 0.40), (W * 0.54, W * 0.22),
               (W * 0.54, W * 0.78), (W * 0.34, W * 0.60), (W * 0.18, W * 0.60)], fill=WH)
    if muted:
        d.line([W * 0.64, W * 0.36, W * 0.86, W * 0.64], fill=WH, width=22)
        d.line([W * 0.86, W * 0.36, W * 0.64, W * 0.64], fill=WH, width=22)
    else:
        d.arc([W * 0.54, W * 0.32, W * 0.74, W * 0.68], start=300, end=60, fill=WH, width=18)
        d.arc([W * 0.58, W * 0.20, W * 0.86, W * 0.80], start=300, end=60, fill=WH, width=18)


def ico_help(d, W):
    d.arc([W * 0.30, W * 0.16, W * 0.70, W * 0.52], start=180, end=40, fill=WH, width=28)
    d.line([W * 0.66, W * 0.44, W * 0.50, W * 0.58, W * 0.50, W * 0.66], fill=WH, width=28)
    d.ellipse([W * 0.44, W * 0.75, W * 0.56, W * 0.87], fill=WH)


def ico_close(d, W):
    d.line([W * 0.26, W * 0.26, W * 0.74, W * 0.74], fill=WH, width=32)
    d.line([W * 0.74, W * 0.26, W * 0.26, W * 0.74], fill=WH, width=32)


def ico_play(d, W):
    d.polygon([(W * 0.28, W * 0.20), (W * 0.82, W * 0.50), (W * 0.28, W * 0.80)], fill=WH)


def ico_check(d, W):
    d.line([W * 0.22, W * 0.52, W * 0.44, W * 0.74, W * 0.80, W * 0.28], fill=WH, width=30)


def ico_warn(d, W):
    d.polygon([(W * 0.50, W * 0.14), (W * 0.86, W * 0.82), (W * 0.14, W * 0.82)], fill=WH)
    d.line([W * 0.50, W * 0.38, W * 0.50, W * 0.58], fill=0, width=24)
    d.ellipse([W * 0.45, W * 0.66, W * 0.55, W * 0.76], fill=0)


def ico_ruler(d, W):
    d.rounded_rectangle([W * 0.14, W * 0.34, W * 0.86, W * 0.66], radius=16, fill=WH)
    for i in range(5):
        x = W * (0.26 + i * 0.12)
        h = W * (0.52 if i % 2 == 0 else 0.46)
        d.line([x, W * 0.34, x, h], fill=0, width=14)


def ico_arrow(d, W, left=False):
    if left:
        d.polygon([(W * 0.68, W * 0.20), (W * 0.28, W * 0.50), (W * 0.68, W * 0.80)], fill=WH)
    else:
        d.polygon([(W * 0.32, W * 0.20), (W * 0.72, W * 0.50), (W * 0.32, W * 0.80)], fill=WH)


def ico_work(d, W):
    # Hammer / crate hand tool
    d.line([W * 0.22, W * 0.80, W * 0.64, W * 0.38], fill=WH, width=26)
    d.rounded_rectangle([W * 0.46, W * 0.16, W * 0.84, W * 0.44], radius=14, fill=WH)


def build_color_badges():
    def coin_stack(d, W):
        # 3 stacked gold coins like Reference #1!
        for idx, cy in enumerate([0.66, 0.52, 0.38]):
            y = W * cy
            d.ellipse([W * 0.20, y - W * 0.10, W * 0.80, y + W * 0.16], fill=(168, 112, 20, 255), outline=(92, 54, 8, 255), width=8)
            d.ellipse([W * 0.20, y - W * 0.14, W * 0.80, y + W * 0.08], fill=(248, 206, 74, 255), outline=(145, 96, 18, 255), width=8)
            if idx == 2:
                d.ellipse([W * 0.28, y - W * 0.10, W * 0.72, y + W * 0.04], outline=(255, 240, 165, 210), width=6)

    def gold_star(d, W):
        cx, cy = W / 2, W / 2
        pts = []
        for i in range(10):
            ang = math.radians(i * 36 - 90)
            r = W * (0.40 if i % 2 == 0 else 0.18)
            pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
        d.polygon(pts, fill=(250, 202, 52, 255), outline=(156, 98, 16, 255), width=10)

    draw_icon("badge_coin_stack", coin_stack, color_mode=True)
    draw_icon("badge_star_gold", gold_star, color_mode=True)


def build_open_book(path: Path, wood_img: Image.Image, w=1024, h=640):
    """Skeuomorphic Dredge-style open leather & parchment book spread."""
    img = tile_wood(wood_img, w, h, tint=(0.68, 0.44, 0.30), bright=0.92, contrast=1.2)
    img.putalpha(rounded_mask(w, h, 24))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([6, 6, w - 7, h - 7], radius=20, outline=(212, 166, 74, 210), width=4)

    # Stacked bottom page thickness under left & right pages
    d.rounded_rectangle([26, 22, w // 2 - 4, h - 18], radius=10, fill=(196, 184, 154, 255), outline=(120, 96, 66, 255), width=2)
    d.rounded_rectangle([w // 2 + 4, 22, w - 26, h - 18], radius=10, fill=(196, 184, 154, 255), outline=(120, 96, 66, 255), width=2)

    # Cream parchment pages
    d.rounded_rectangle([32, 26, w // 2 - 2, h - 26], radius=8, fill=(238, 229, 206, 255), outline=(176, 158, 126, 255), width=2)
    d.rounded_rectangle([w // 2 + 2, 26, w - 32, h - 26], radius=8, fill=(242, 234, 212, 255), outline=(176, 158, 126, 255), width=2)

    # Spine valley shadow down center (alpha-composited smoothly)
    spine = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(spine)
    for i in range(28):
        a = int(135 * ((1.0 - i / 28.0) ** 1.8))
        sd.line([w // 2 - i, 26, w // 2 - i, h - 26], fill=(55, 38, 22, a), width=1)
        sd.line([w // 2 + i, 26, w // 2 + i, h - 26], fill=(55, 38, 22, a), width=1)
    img = Image.alpha_composite(img, spine)
    d = ImageDraw.Draw(img)

    # Folded upper-right page-turn corner cue
    d.polygon([(w - 72, 26), (w - 32, 26), (w - 32, 66)], fill=(196, 184, 154, 255))
    d.polygon([(w - 72, 26), (w - 72, 66), (w - 32, 66)], fill=(224, 214, 188, 255), outline=(162, 144, 114, 255))
    img.save(path)


def build_sea_chart(path: Path, w=1024, h=540):
    """Sea-of-Thieves style weathered nautical parchment chart with grid & compass rose."""
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([4, 4, w - 5, h - 5], radius=18, fill=(208, 186, 142, 252), outline=(92, 64, 34, 255), width=5)
    d.rounded_rectangle([14, 14, w - 15, h - 15], radius=12, outline=(132, 102, 62, 160), width=2)

    # Aged sepia vignette corners
    vig = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    vd = ImageDraw.Draw(vig)
    vd.rectangle([0, 0, w, h], outline=(98, 70, 38, 95), width=36)
    vig = vig.filter(ImageFilter.GaussianBlur(18))
    img = Image.alpha_composite(img, vig)
    d = ImageDraw.Draw(img)

    # Coordinate grid
    for i in range(1, 6):
        x = int(w * (i / 6.0))
        d.line([x, 22, x, h - 22], fill=(104, 78, 46, 85), width=2)
    for j in range(1, 4):
        y = int(h * (j / 4.0))
        d.line([22, y, w - 22, y], fill=(104, 78, 46, 85), width=2)

    # Hand-drawn island / reef / open sea wave marks & dotted navigation route
    d.polygon([(110, 390), (155, 325), (215, 345), (240, 415), (170, 450)], fill=(176, 152, 106, 200), outline=(88, 62, 34, 210))
    d.ellipse([320, 210, 460, 330], outline=(42, 120, 112, 130), width=3)
    d.ellipse([340, 230, 440, 310], outline=(42, 120, 112, 100), width=2)
    for step in range(16):
        t0 = step / 16.0
        t1 = (step + 0.5) / 16.0
        p0 = (225 + t0 * 520, 375 - math.sin(t0 * math.pi) * 155)
        p1 = (225 + t1 * 520, 375 - math.sin(t1 * math.pi) * 155)
        d.line([p0, p1], fill=(138, 46, 36, 195), width=4)

    # Ornate compass rose bottom-right
    cx, cy, cr = w - 92, h - 92, 54
    d.ellipse([cx - cr, cy - cr, cx + cr, cy + cr], outline=(78, 56, 32, 175), width=3)
    d.ellipse([cx - cr + 10, cy - cr + 10, cx + cr - 10, cy + cr - 10], outline=(78, 56, 32, 125), width=2)
    for k in range(8):
        ang = math.radians(k * 45)
        rl = cr if k % 2 == 0 else cr * 0.65
        d.polygon([(cx + rl * math.cos(ang), cy + rl * math.sin(ang)),
                   (cx + 9 * math.cos(ang + 1.57), cy + 9 * math.sin(ang + 1.57)),
                   (cx + 9 * math.cos(ang - 1.57), cy + 9 * math.sin(ang - 1.57))],
                  fill=(78, 56, 32, 190 if k % 2 == 0 else 110))
    img.save(path)


def draw_painted_item(name: str, fn):
    """2x supersampled multi-color shaded item illustration (160x160 PNG)."""
    W = 320
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    fn(d, W)
    # Soft ambient drop shadow
    alpha = img.split()[3]
    sh = Image.new("RGBA", (W, W), (10, 6, 4, 0))
    sh.putalpha(alpha.filter(ImageFilter.GaussianBlur(7)).point(lambda v: min(170, int(v * 0.72))))
    res = Image.alpha_composite(ImageChops.offset(sh, 0, 8), img)
    res.resize((160, 160), Image.Resampling.LANCZOS).save(ICON_DIR / f"{name}.png")


def build_colored_shop_art():
    OL = (34, 22, 12, 255)

    def art_fuel(d, W):
        d.rounded_rectangle([72, 74, 248, 282], radius=24, fill=(214, 58, 46, 255), outline=OL, width=6)
        d.polygon([(78, 76), (118, 42), (210, 42), (242, 76)], fill=(214, 58, 46, 255), outline=OL)
        d.rounded_rectangle([136, 54, 194, 76], radius=6, fill=(28, 34, 42, 255))
        d.polygon([(82, 64), (42, 38), (58, 22), (102, 50)], fill=(244, 184, 52, 255), outline=OL)
        d.rounded_rectangle([94, 124, 226, 236], radius=14, fill=(176, 42, 34, 255), outline=(255, 165, 130, 120), width=4)
        d.line([112, 140, 208, 220], fill=(248, 208, 92, 220), width=12)
        d.line([208, 140, 112, 220], fill=(248, 208, 92, 220), width=12)

    def art_rod(d, W, carbon=False):
        shaft = (64, 146, 178, 255) if carbon else (196, 144, 72, 255)
        grip = (34, 42, 52, 255) if carbon else (128, 78, 36, 255)
        d.line([48, 266, 172, 108, 266, 54], fill=OL, width=20)
        d.line([48, 266, 172, 108, 266, 54], fill=shaft, width=12)
        d.line([48, 266, 102, 198], fill=grip, width=20)
        d.ellipse([96, 178, 140, 222], fill=(218, 172, 72, 255), outline=OL, width=5)
        d.line([266, 54, 266, 190], fill=(226, 240, 250, 230), width=4)
        d.ellipse([246, 186, 286, 226], fill=(232, 64, 54, 255), outline=OL, width=5)
        d.chord([246, 186, 286, 226], start=0, end=180, fill=(248, 245, 236, 255), outline=OL)

    def art_hook(d, W):
        d.ellipse([142, 40, 186, 84], outline=(218, 176, 82, 255), width=10)
        d.line([164, 82, 164, 210], fill=(208, 218, 228, 255), width=16)
        d.arc([78, 134, 172, 264], start=0, end=205, fill=(208, 218, 228, 255), width=18)
        d.polygon([(78, 178), (62, 142), (104, 174)], fill=(240, 246, 252, 255), outline=OL)
        d.rounded_rectangle([144, 104, 184, 164], radius=12, fill=(44, 178, 132, 255), outline=OL, width=4)

    def art_bubu(d, W):
        d.rounded_rectangle([44, 72, 276, 248], radius=54, fill=(176, 132, 68, 255), outline=OL, width=6)
        d.rounded_rectangle([58, 86, 262, 234], radius=44, fill=(92, 64, 34, 220))
        for x in [94, 138, 182, 226]:
            d.line([x, 82, x, 238], fill=(224, 180, 104, 255), width=8)
        for y in [124, 160, 196]:
            d.line([54, y, 266, y], fill=(224, 180, 104, 255), width=8)
        d.ellipse([196, 128, 252, 192], fill=(28, 18, 10, 255), outline=(224, 180, 104, 255), width=6)

    def art_net(d, W):
        d.rounded_rectangle([52, 54, 268, 266], radius=24, fill=(44, 52, 62, 230), outline=(204, 64, 54, 255), width=8)
        for i in range(4):
            t = 82 + i * 50
            d.line([62, t, 258, t + 18], fill=(214, 198, 164, 235), width=6)
            d.line([t, 62, t + 18, 258], fill=(214, 198, 164, 235), width=6)
        d.ellipse([212, 40, 274, 102], fill=(208, 48, 42, 255), outline=OL, width=5)
        d.line([230, 58, 256, 84], fill=(255, 255, 255, 255), width=8)
        d.line([256, 58, 230, 84], fill=(255, 255, 255, 255), width=8)

    def art_bomb(d, W):
        d.ellipse([64, 98, 224, 264], fill=(48, 56, 68, 255), outline=OL, width=7)
        d.ellipse([92, 124, 144, 174], fill=(120, 134, 152, 190))
        d.rectangle([128, 72, 168, 106], fill=(168, 118, 52, 255), outline=OL, width=5)
        d.arc([144, 30, 256, 118], start=180, end=330, fill=(218, 186, 128, 255), width=10)
        for a in range(0, 360, 45):
            r = math.radians(a)
            d.line([252, 62, 252 + 28 * math.cos(r), 62 + 28 * math.sin(r)], fill=(255, 192, 48, 255), width=7)

    def art_bait_shrimp(d, W):
        draw_shrimp(d, 20, 24, 280, (242, 126, 88, 255), OL, (20, 20, 24, 255), (214, 96, 64, 255))

    def art_bait_squid(d, W):
        d.polygon([(160, 44), (214, 158), (106, 158)], fill=(228, 210, 236, 255), outline=OL)
        d.polygon([(160, 44), (224, 92), (160, 114), (96, 92)], fill=(204, 158, 216, 255), outline=OL)
        for dx in [-36, -12, 12, 36]:
            d.line([160 + dx, 158, 160 + dx * 1.4, 258], fill=(222, 196, 232, 255), width=14)

    def art_meal(d, W, eco=False):
        wrap_col = (196, 152, 96, 255) if eco else (62, 146, 84, 255)
        d.rounded_rectangle([54, 98, 266, 246], radius=28, fill=wrap_col, outline=OL, width=6)
        d.ellipse([86, 72, 234, 184], fill=(250, 246, 234, 255), outline=OL, width=5)
        d.ellipse([128, 96, 206, 154], fill=(226, 108, 48, 255), outline=OL, width=4)
        d.line([112, 46, 262, 114], fill=(204, 156, 82, 255), width=10)

    def art_ice(d, W):
        d.rounded_rectangle([68, 68, 252, 252], radius=24, fill=(138, 222, 252, 240), outline=(46, 118, 168, 255), width=7)
        d.rounded_rectangle([88, 88, 178, 178], radius=12, fill=(214, 246, 255, 210))
        d.line([92, 102, 144, 102], fill=(255, 255, 255, 255), width=10)
        d.line([92, 102, 92, 154], fill=(255, 255, 255, 255), width=10)

    def art_book_kkp(d, W):
        d.rounded_rectangle([66, 48, 254, 268], radius=18, fill=(168, 44, 40, 255), outline=OL, width=6)
        d.rectangle([66, 48, 106, 268], fill=(116, 28, 24, 255), outline=OL, width=4)
        d.ellipse([136, 98, 224, 186], fill=(232, 186, 74, 255), outline=OL, width=5)
        d.rectangle([126, 208, 234, 232], fill=(242, 226, 174, 255), outline=OL, width=4)

    def art_cooler(d, W):
        d.rounded_rectangle([54, 96, 266, 244], radius=22, fill=(48, 134, 198, 255), outline=OL, width=6)
        d.rounded_rectangle([46, 76, 274, 126], radius=16, fill=(240, 246, 252, 255), outline=OL, width=6)
        d.rounded_rectangle([132, 116, 188, 148], radius=8, fill=(224, 176, 74, 255), outline=OL, width=4)

    def art_engine(d, W):
        d.rounded_rectangle([92, 52, 224, 148], radius=24, fill=(64, 78, 96, 255), outline=OL, width=6)
        d.rectangle([136, 146, 182, 242], fill=(154, 168, 182, 255), outline=OL, width=5)
        d.ellipse([104, 222, 158, 264], fill=(224, 176, 72, 255), outline=OL, width=5)
        d.ellipse([162, 222, 216, 264], fill=(224, 176, 72, 255), outline=OL, width=5)

    def art_vms(d, W):
        d.rounded_rectangle([68, 92, 252, 252], radius=20, fill=(54, 68, 82, 255), outline=OL, width=6)
        d.rounded_rectangle([88, 112, 232, 212], radius=12, fill=(28, 88, 72, 255), outline=(146, 224, 182, 255), width=4)
        d.ellipse([124, 128, 196, 198], outline=(84, 242, 152, 210), width=4)
        d.line([160, 163, 194, 134], fill=(142, 255, 182, 255), width=6)
        d.line([218, 92, 218, 42], fill=(214, 176, 82, 255), width=10)

    def art_lifejacket(d, W):
        d.ellipse([64, 64, 256, 256], outline=(242, 108, 34, 255), width=42)
        d.ellipse([64, 64, 256, 256], outline=OL, width=6)
        d.ellipse([106, 106, 214, 214], outline=OL, width=6)
        for deg in [0, 90, 180, 270]:
            r = math.radians(deg)
            x, y = 160 + 76 * math.cos(r), 160 + 76 * math.sin(r)
            d.ellipse([x - 16, y - 16, x + 16, y + 16], fill=(248, 245, 236, 255), outline=OL, width=4)

    def art_lights(d, W):
        d.rounded_rectangle([66, 94, 146, 236], radius=24, fill=(224, 58, 52, 255), outline=OL, width=6)
        d.rounded_rectangle([174, 94, 254, 236], radius=24, fill=(44, 196, 118, 255), outline=OL, width=6)
        d.rectangle([58, 224, 154, 250], fill=(214, 168, 72, 255), outline=OL, width=4)
        d.rectangle([166, 224, 262, 250], fill=(214, 168, 72, 255), outline=OL, width=4)

    def art_paint(d, W):
        d.rounded_rectangle([76, 102, 244, 258], radius=20, fill=(104, 118, 134, 255), outline=OL, width=6)
        d.ellipse([76, 86, 244, 128], fill=(168, 182, 196, 255), outline=OL, width=5)
        d.line([186, 108, 254, 46], fill=(184, 122, 62, 255), width=18)

    items = {
        "item_fuel": art_fuel,
        "item_rod_bamboo": lambda d, W: art_rod(d, W, False),
        "item_rod_carbon": lambda d, W: art_rod(d, W, True),
        "item_hook": art_hook,
        "item_bubu": art_bubu,
        "item_net": art_net,
        "item_bomb": art_bomb,
        "item_bait_shrimp": art_bait_shrimp,
        "item_bait_squid": art_bait_squid,
        "item_meal_nasi": lambda d, W: art_meal(d, W, False),
        "item_meal_paper": lambda d, W: art_meal(d, W, True),
        "item_ice": art_ice,
        "item_book_kkp": art_book_kkp,
        "item_cooler": art_cooler,
        "item_engine": art_engine,
        "item_vms": art_vms,
        "item_lifejacket": art_lifejacket,
        "item_lights": art_lights,
        "item_paint": art_paint,
    }
    for k, fn in items.items():
        draw_painted_item(k, fn)


def main():
    ensure_dirs()
    wood_warm = load_wood("T_Wood_A.png", (135, 88, 48))
    wood_dark = load_wood("T_WoodDark_A.png", (84, 52, 28))
    wood_wall = load_wood("T_WoodWall_A.png", (142, 106, 68))

    # Plank backdrop & wooden 9-slice panels
    build_planks_bg(OUT_DIR / "ui_wood_planks_bg.png", wood_wall, 512)
    build_wood_panel(OUT_DIR / "ui_wood_panel.png", 256, wood_dark,
                     frame_tint=(1.12, 0.96, 0.80), interior_color=(24, 34, 46, 246),
                     brass_border=True, rivets=True, corner_r=26, border_w=24)
    build_wood_panel(OUT_DIR / "ui_wood_panel_tackle.png", 256, wood_warm,
                     frame_tint=(0.48, 0.72, 0.42), interior_color=(32, 62, 34, 248),
                     brass_border=True, rivets=True, corner_r=24, border_w=20)
    build_wood_panel(OUT_DIR / "ui_wood_slot.png", 160, wood_dark,
                     frame_tint=(1.05, 0.90, 0.74), interior_color=(16, 24, 34, 232),
                     brass_border=False, rivets=False, corner_r=18, border_w=12)
    build_wood_panel(OUT_DIR / "ui_wood_board.png", 256, wood_warm,
                     frame_tint=(1.10, 0.90, 0.70), interior_color=(0, 0, 0, 0),
                     brass_border=True, rivets=True, corner_r=26, border_w=24, inner_shade=False)
    build_parchment_card(OUT_DIR / "ui_parchment_card.png", 192)
    build_wood_banner(OUT_DIR / "ui_wood_header.png", 512, 96, wood_warm, tint=(1.14, 0.88, 0.62))
    build_wood_banner(OUT_DIR / "ui_wood_bar.png", 512, 96, wood_dark, tint=(1.08, 0.92, 0.76))
    build_tintable_wood_button(OUT_DIR / "ui_btn_wood.png", 192, 80)
    build_tackle_tab(OUT_DIR / "ui_tab_wood.png", 160, 72)
    build_wood_pill(OUT_DIR / "ui_wood_pill.png", 192, 64)

    # Orbs, rings, medallions, circular controls
    build_orb_assets()
    build_medallion_ring()
    build_ring_progress()
    build_circle_button(OUT_DIR / "ui_circle_btn.png", 128, wood_ring=False)
    build_circle_button(OUT_DIR / "ui_circle_wood_btn.png", 128, wood_ring=True)
    build_cast_wheel()
    build_open_book(OUT_DIR / "ui_open_book.png", wood_dark, 1024, 640)
    build_sea_chart(OUT_DIR / "ui_sea_chart.png", 1024, 540)

    # Crisp vector icons
    icons = {
        "ico_coin": ico_coin,
        "ico_fish": ico_fish,
        "ico_energy": ico_energy,
        "ico_fuel": ico_fuel,
        "ico_crate": ico_crate,
        "ico_leaf": ico_leaf,
        "ico_star": ico_star,
        "ico_shield": ico_shield,
        "ico_siren": ico_siren,
        "ico_rod": ico_rod,
        "ico_hook": ico_hook,
        "ico_bubu": ico_bubu,
        "ico_net": ico_net,
        "ico_bomb": ico_bomb,
        "ico_bait": ico_bait,
        "ico_clock": ico_clock,
        "ico_meal": ico_meal,
        "ico_ice": ico_ice,
        "ico_book": ico_book,
        "ico_compass": ico_compass,
        "ico_anchor": ico_anchor,
        "ico_trash": ico_trash,
        "ico_shop": ico_shop,
        "ico_inn": ico_inn,
        "ico_sail": ico_sail,
        "ico_work": ico_work,
        "ico_settings": ico_settings,
        "ico_sound_on": lambda d, W: ico_sound(d, W, False),
        "ico_sound_off": lambda d, W: ico_sound(d, W, True),
        "ico_help": ico_help,
        "ico_close": ico_close,
        "ico_play": ico_play,
        "ico_check": ico_check,
        "ico_warn": ico_warn,
        "ico_ruler": ico_ruler,
        "ico_arrow_left": lambda d, W: ico_arrow(d, W, True),
        "ico_arrow_right": lambda d, W: ico_arrow(d, W, False),
    }
    for name, fn in icons.items():
        draw_icon(name, fn, color_mode=False)
    build_color_badges()
    build_colored_shop_art()
    print(f"Generated {len(icons) + 39} UI assets into {OUT_DIR}")


if __name__ == "__main__":
    main()
