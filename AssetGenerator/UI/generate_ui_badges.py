#!/usr/bin/env python3
"""
Stat plates (HUD money / hold / reputation / trash, Lm chips) as lit 3D objects instead of flat web-style rounded boxes
(user 2026-12-01: "ini bukan web, ini game, designnya bisa lebih realistis dan 3D"). Four options, each a 9-slice
friendly 320x96 sprite with a bevelled edge shaded per pixel (same light as generate_ui_3d.py):

  badge_wood    plank with brass rivets at both ends (dock signage)
  badge_brass   brushed brass plate with a raised rim and two screws
  badge_steel   painted steel tag with cut (chamfered) corners and worn paint edges; greyscale, tinted in Unity
  badge_rope    dark wood plate framed by a twisted rope

Writes My project (1)/Assets/Resources/UI/Badges/<name>.png.   python AssetGenerator/UI/generate_ui_badges.py
"""
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "My project (1)" / "Assets" / "Resources" / "UI" / "Badges"
W, H = 320, 96

LIGHT = np.array([-0.45, -0.60, 0.66]); LIGHT /= np.linalg.norm(LIGHT)
HALF = LIGHT + np.array([0, 0, 1.0]); HALF /= np.linalg.norm(HALF)
rng = np.random.default_rng(7)
y, x = np.mgrid[0:H, 0:W].astype(np.float32)
cx, cy = (W - 1) / 2, (H - 1) / 2
px, py = x - cx, y - cy


def sd_round_rect(hw, hh, r):
    qx, qy = np.abs(px) - (hw - r), np.abs(py) - (hh - r)
    return np.sqrt(np.maximum(qx, 0) ** 2 + np.maximum(qy, 0) ** 2) + np.minimum(np.maximum(qx, qy), 0) - r


def sd_chamfer_rect(hw, hh, c):
    a = np.maximum(np.abs(px) - hw, np.abs(py) - hh)
    b = (np.abs(px) + np.abs(py) - (hw + hh - c)) / np.sqrt(2)
    return np.maximum(a, b)


def bevel_height(d, width):
    t = np.clip(-d / width, 0, 1)
    return np.sin(t * np.pi / 2)


def normals(h, strength):
    gy, gx = np.gradient(h * strength)
    nz = np.ones_like(h)
    n = np.sqrt(gx * gx + gy * gy + nz * nz)
    return -gx / n, -gy / n, nz / n


def shade(nx, ny, nz, base, amb=0.40, dif=0.70, spec=0.45, power=24):
    ndl = np.clip(nx * LIGHT[0] + ny * LIGHT[1] + nz * LIGHT[2], 0, 1)
    ndh = np.clip(nx * HALF[0] + ny * HALF[1] + nz * HALF[2], 0, 1)
    k = (amb + dif * ndl)[..., None]
    s = (spec * ndh ** power)[..., None]
    return np.clip(base * k + 255 * s, 0, 255)


def fbm(scale_x, scale_y, octaves=4):
    out = np.zeros((H, W), np.float32)
    amp = 1.0
    for o in range(octaves):
        gh, gw = int(H / scale_y * 2 ** o) + 2, int(W / scale_x * 2 ** o) + 2
        g = rng.random((gh, gw)).astype(np.float32)
        img = Image.fromarray((g * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)
        out += amp * (np.asarray(img, np.float32) / 255 - 0.5)
        amp *= 0.5
    return out


def rivet(h, base_rgb, cxr, cyr, r, rgb, alpha_pad=None):
    d = np.sqrt((x - cxr) ** 2 + (y - cyr) ** 2)
    dome = np.clip(1 - (d / r) ** 2, 0, 1) ** 0.5
    m = d < r
    h[m] = np.maximum(h[m], 1.0 + dome[m] * 0.9)
    base_rgb[m] = rgb
    return h


def save(rgb, alpha, name):
    OUT.mkdir(parents=True, exist_ok=True)
    img = np.dstack([rgb, np.clip(alpha, 0, 1) * 255]).astype(np.uint8)
    Image.fromarray(img, "RGBA").save(OUT / f"{name}.png")
    print("wrote", OUT / f"{name}.png")


def edge_alpha(d):
    return np.clip(0.5 - d, 0, 1)


# ---------------------------------------------------------------- 1. wood plank, brass rivets
def badge_wood():
    d = sd_round_rect(W / 2 - 3, H / 2 - 3, 10)
    h = bevel_height(d, 10) * 0.8
    grain = fbm(160, 6) * 1.2 + 0.25 * np.sin(y * 0.9 + fbm(60, 20) * 6)
    base = np.stack([128 + grain * 40, 80 + grain * 26, 44 + grain * 14], -1)
    h = h + grain * 0.06
    nx, ny, nz = normals(h, 3.0)
    rgb = shade(nx, ny, nz, base, spec=0.25)
    rgb *= (0.55 + 0.45 * np.clip(-d / 4, 0, 1))[..., None]  # dark outline groove
    save(rgb, edge_alpha(d), "badge_wood")


# ---------------------------------------------------------------- 2. brushed brass, raised rim, screws
def badge_brass():
    d = sd_round_rect(W / 2 - 3, H / 2 - 3, 12)
    rim = np.clip(1 - np.abs(d + 7) / 5, 0, 1)
    h = bevel_height(d, 6) * 0.5 + rim * 0.7
    brushed = fbm(400, 2, 3) * 0.6
    base = np.stack([196 + brushed * 30, 146 + brushed * 24, 70 + brushed * 14], -1)
    inner = d < -12
    base[inner] *= 0.86  # recessed field a little darker
    nx, ny, nz = normals(h, 4.0)
    rgb = shade(nx, ny, nz, base, spec=0.65, power=36)
    save(rgb, edge_alpha(d), "badge_brass")


# ---------------------------------------------------------------- 3. painted steel tag, chamfered corners (tinted)
def badge_steel():
    d = sd_chamfer_rect(W / 2 - 3, H / 2 - 3, 16)
    h = bevel_height(d, 7) * 0.7
    wear = fbm(30, 30) * 1.0
    edge = np.clip(1 + d / 9, 0, 1) * np.clip(wear + 0.55, 0, 1)  # worn paint near the edge shows bare metal
    paint = np.full((H, W, 3), 235.0)
    metal = np.full((H, W, 3), 150.0)
    base = paint * (1 - edge[..., None]) + metal * edge[..., None]
    base += (fbm(80, 80) * 18)[..., None]
    nx, ny, nz = normals(h, 3.0)
    rgb = shade(nx, ny, nz, base, spec=0.35)
    save(rgb, edge_alpha(d), "badge_steel")


# ---------------------------------------------------------------- 4. dark wood framed by twisted rope
def badge_rope():
    d = sd_round_rect(W / 2 - 3, H / 2 - 3, 18)
    band = (d > -13) & (d <= 0)
    t = np.clip((d + 6.5) / 6.5, -1, 1)
    # position along the perimeter for the twist: x on the long sides, y on the short ends
    s = np.where(np.abs(px) / (W / 2) > np.abs(py) / (H / 2) * 1.0 + 0.55, py, px)
    twist = 0.55 + 0.45 * np.cos((s * 0.55 + t * 2.2))
    rope_h = np.sqrt(np.clip(1 - t * t, 0, 1)) * twist
    grain = fbm(150, 6) * 1.0
    wood = np.stack([92 + grain * 30, 58 + grain * 20, 34 + grain * 10], -1)
    rope = np.stack([206 + 0 * x, 176 + 0 * x, 120 + 0 * x], -1) * (0.75 + 0.25 * twist)[..., None]
    base = np.where(band[..., None], rope, wood)
    h = np.where(band, 0.9 + rope_h * 1.1, bevel_height(d + 13, 4) * 0.3 + grain * 0.05)
    nx, ny, nz = normals(h, 3.5)
    rgb = shade(nx, ny, nz, base, spec=0.2)
    save(rgb, edge_alpha(d), "badge_rope")


# ---------------------------------------------------------------- rivets and screws (own sprites: never stretched)
def fastener(name, rgb, slot):
    S = 48
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    c = (S - 1) / 2
    d = np.sqrt((xx - c) ** 2 + (yy - c) ** 2)
    r = S / 2 - 3
    h = np.sqrt(np.clip(1 - (d / r) ** 2, 0, 1))
    if slot:
        h = h - 0.5 * ((np.abs((xx - c) * 0.7 + (yy - c) * 0.7) < 2.2) & (d < r * 0.8))
    gy, gx = np.gradient(h * 6.0)
    n = np.sqrt(gx * gx + gy * gy + 1)
    nx, ny, nz = -gx / n, -gy / n, 1 / n
    ndl = np.clip(nx * LIGHT[0] + ny * LIGHT[1] + nz * LIGHT[2], 0, 1)
    ndh = np.clip(nx * HALF[0] + ny * HALF[1] + nz * HALF[2], 0, 1)
    k = (0.35 + 0.75 * ndl)[..., None]
    out = np.clip(np.array(rgb, np.float32) * k + 255 * (0.6 * ndh ** 30)[..., None], 0, 255)
    a = np.clip(r - d + 0.5, 0, 1)
    OUT.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.dstack([out, a * 255]).astype(np.uint8), "RGBA").save(OUT / f"{name}.png")
    print("wrote", name)


# ---------------------------------------------------------------- rounded 3D button (user 2026-12-01: "jangan kotak, agak melingkar")
def button_round():
    d = sd_round_rect(W / 2 - 3, H / 2 - 3, 42)
    h = bevel_height(d, 16) * 1.0 + fbm(200, 8) * 0.03
    base = np.full((H, W, 3), 236.0) + (fbm(160, 6) * 14)[..., None]  # light, tinted by the tone in Unity
    nx, ny, nz = normals(h, 3.2)
    rgb = shade(nx, ny, nz, base, amb=0.55, dif=0.55, spec=0.35, power=20)
    save(rgb, edge_alpha(d), "btn_round")


if __name__ == "__main__":
    badge_wood(); badge_brass(); badge_steel(); badge_rope()
    fastener("rivet_brass", (214, 168, 80), False)   # wood plates
    fastener("screw_steel", (165, 160, 150), True)   # brass and steel plates
    button_round()
