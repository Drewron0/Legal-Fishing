"""Turns the flat white HUD pictograms (ico_*, kept as sources in icons_flat/) into raised, lit relief icons (user 2026-12-06).

    python AssetGenerator/UI/generate_ui_icons3d.py

For every source: the alpha (and the brightness of its inner details) is a height map, blurred into a rounded bevel; the normal from
that height is lit from the top left (diffuse + a small specular), a dark rim sits on the bottom right and a soft shadow falls
down and right. The base stays light grey-white (0.72 to 1.0) so the game can still tint the icon with a button colour.
Output goes to My project (1)/Assets/Resources/UI/Icons. Never run it on the Resources copy (it would be shaded twice): sources only.
"""
import os, glob
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "icons_flat")
DST = os.path.join(HERE, "..", "..", "My project (1)", "Assets", "Resources", "UI", "Icons")


def blur(a, r):
    im = Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))
    return np.asarray(im.filter(ImageFilter.GaussianBlur(r)), dtype=np.float32) / 255.0


# icons that sit on a coloured button and must read as bright white (tester 2026-12-06: the X looked too dark)
LIFT = {"ico_close": 0.24}
BOLD = {"ico_close": 7}      # max-filter size: thicker strokes, the X is tiny on the 42 px button


def relief(path, lift=0.0, bold=0):
    im = Image.open(path).convert("RGBA")
    if bold:
        al = im.getchannel("A").filter(ImageFilter.MaxFilter(bold))
        im = Image.merge("RGBA", (al, al, al, al))             # the source is flat white: colour follows the thicker alpha
    S = im.width
    a = np.asarray(im, dtype=np.float32) / 255.0
    alpha = a[..., 3]
    lum = (a[..., 0] * 0.3 + a[..., 1] * 0.59 + a[..., 2] * 0.11)
    detail = np.clip(1.0 - lum, 0, 1) * alpha                 # darker inner lines and panels sink a little
    h = blur(alpha, S * 0.022) * 1.0 + blur(alpha, S * 0.008) * 0.6 - detail * 0.35
    gy, gx = np.gradient(h)
    k = S * 0.20
    nx, ny = -gx * k, gy * k                                    # image y runs down; light from the top left
    nz = np.ones_like(nx)
    n = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx, ny, nz = nx / n, ny / n, nz / n
    L = np.array([-0.55, 0.62, 0.56]); L /= np.linalg.norm(L)
    diff = np.clip(nx * L[0] + ny * L[1] + nz * L[2], 0, 1)
    H = L + np.array([0, 0, 1.0]); H /= np.linalg.norm(H)
    spec = np.clip(nx * H[0] + ny * H[1] + nz * H[2], 0, 1) ** 38 * 0.32
    base = 0.76 + lift + (0.30 - lift * 0.8) * diff + spec
    # a dark rim on the far side: where the height falls toward the bottom right
    rim = np.clip(blur(alpha, S * 0.012) - blur(np.roll(np.roll(alpha, -2, 0), -2, 1), S * 0.012), 0, 1)
    base = base * (1.0 - (0.38 - lift * 0.9) * rim)
    base = np.clip(base, 0, 1) * (1.0 - detail * 0.18)
    rgb = np.stack([base, base, base * 0.985], axis=-1)

    shadow = blur(np.roll(np.roll(alpha, int(S * 0.025), 0), int(S * 0.018), 1), S * 0.022) * 0.55
    out_a = np.clip(alpha + shadow * (1.0 - alpha), 0, 1)
    out_rgb = (rgb * alpha[..., None]) / np.maximum(out_a[..., None], 1e-4)         # shadow stays black outside the glyph
    out_rgb = np.where(alpha[..., None] > 0.02, rgb, 0.0)
    res = np.dstack([out_rgb, out_a])
    return Image.fromarray((np.clip(res, 0, 1) * 255).astype(np.uint8), "RGBA")


if __name__ == "__main__":
    os.makedirs(DST, exist_ok=True)
    import sys
    only = set(sys.argv[1:])                                    # optional: names without .png, e.g. ico_close
    for f in sorted(glob.glob(os.path.join(SRC, "ico_*.png"))):
        name = os.path.splitext(os.path.basename(f))[0]
        if only and name not in only:
            continue
        relief(f, LIFT.get(name, 0.0), BOLD.get(name, 0)).save(os.path.join(DST, os.path.basename(f)))
        print("OK", os.path.basename(f))
