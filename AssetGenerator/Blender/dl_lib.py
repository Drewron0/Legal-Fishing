"""
Dermaga Lestari - Blender procedural asset library.
  * Procedural PBR texture generation (numpy)  -> PNG albedo (+alpha unused) + normal map
  * Mesh Builder: accumulates many parts (box, cylinder, loft, lathe, extruded polygons, text)
    into ONE bmesh with multiple material slots (= few draw calls in Unity).
  * Material registry + manifest JSON consumed by Unity (DLAssetImporter.cs).
Docs: Docs/02_ASSET_PIPELINE.md
"""
import bpy, bmesh, json, math, os
import numpy as np
from mathutils import Matrix, Vector, Euler

# ---------------------------------------------------------------- paths
# repo root, worked out from this file (AssetGenerator/Blender/dl_lib.py) so it runs on every machine
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
UNITY_MODELS = os.path.join(ROOT, "My project (1)", "Assets", "Models")
UNITY_TEX = os.path.join(UNITY_MODELS, "Textures")
BLEND_PATH = os.path.join(ROOT, "Blender", "DermagaLestari_Assets.blend")
TEX_SIZE = 512

# ================================================================ NOISE / TEXTURES
def _axis(size, n):
    x = np.arange(size) * n / size
    i0 = np.floor(x).astype(int)
    f = x - i0
    f = f * f * (3 - 2 * f)
    return i0 % n, (i0 + 1) % n, f

def vnoise(size, cx, cy, rng):
    """Tileable value noise, cx cells along u (columns), cy along v (rows)."""
    g = rng.random((cy, cx))
    y0, y1, fy = _axis(size, cy)
    x0, x1, fx = _axis(size, cx)
    a = g[np.ix_(y0, x0)]; b = g[np.ix_(y0, x1)]
    c = g[np.ix_(y1, x0)]; d = g[np.ix_(y1, x1)]
    fx = fx[None, :]; fy = fy[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy

def fbm(size, cx, cy, octaves=5, seed=0, gain=0.5):
    rng = np.random.default_rng(seed)
    s = np.zeros((size, size)); amp = 1.0; tot = 0.0
    for o in range(octaves):
        s += amp * vnoise(size, cx * 2 ** o, cy * 2 ** o, rng)
        tot += amp; amp *= gain
    return s / tot

def uv_grid(size=TEX_SIZE):
    v, u = np.mgrid[0:size, 0:size] / size
    return u, v

def smooth(x, a, b):
    t = np.clip((x - a) / (b - a + 1e-9), 0, 1)
    return t * t * (3 - 2 * t)

def lerp(a, b, t):
    a = np.asarray(a, dtype=float); b = np.asarray(b, dtype=float)
    if np.ndim(t) == 2:
        t = t[..., None]
    return a + (b - a) * t

def col(rgb, size=TEX_SIZE):
    return np.ones((size, size, 3)) * np.asarray(rgb, dtype=float)

def height_to_normal(h, strength=2.0):
    s = strength * h.shape[0] / 128.0
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * s
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * s
    n = np.dstack([-dx, -dy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5

def voronoi(size, n_pts, seed, aspect=(1.0, 1.0)):
    """Tileable voronoi: returns (F1 distance, F2-F1 edge, cell id)."""
    rng = np.random.default_rng(seed)
    pts = rng.random((n_pts, 2))
    u, v = uv_grid(size)
    best = np.full((size, size), 9.0); second = np.full((size, size), 9.0)
    cid = np.zeros((size, size), dtype=int)
    for i, (px, py) in enumerate(pts):
        dx = np.abs(u - px); dx = np.minimum(dx, 1 - dx) * aspect[0]
        dy = np.abs(v - py); dy = np.minimum(dy, 1 - dy) * aspect[1]
        d = np.sqrt(dx * dx + dy * dy)
        closer = d < best
        second = np.where(closer, best, np.minimum(second, d))
        cid = np.where(closer, i, cid)
        best = np.where(closer, d, best)
    return best, second - best, cid

def save_png(name, rgb, non_color=False):
    os.makedirs(UNITY_TEX, exist_ok=True)
    rgb = np.clip(rgb, 0, 1)
    h, w = rgb.shape[:2]
    img = bpy.data.images.get(name)
    if img is None or img.size[0] != w:
        if img: bpy.data.images.remove(img)
        img = bpy.data.images.new(name, w, h, alpha=True)
    rgba = np.dstack([rgb, np.ones((h, w))]).astype(np.float32)
    img.pixels.foreach_set(rgba.ravel())
    path = os.path.join(UNITY_TEX, name + ".png")
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()   # NOTE: never change colorspace here - it resets the pixel buffer (black maps)
    return path

# ---------------------------------------------------------------- texture recipes
# Each returns (albedo_rgb, height). All tileable, authored in sRGB-ish display values.
def tex_wood(base=(0.45, 0.30, 0.18), seed=1, grain=26, weathered=0.0):
    u, v = uv_grid()
    g = fbm(TEX_SIZE, 2, grain, 5, seed)
    streak = np.sin((v * grain * 3.0 + g * 6.0) * math.pi) * 0.5 + 0.5
    fine = fbm(TEX_SIZE, 64, 8, 3, seed + 5)
    knots = smooth(fbm(TEX_SIZE, 6, 6, 3, seed + 9), 0.72, 0.8)
    tone = 0.75 + 0.25 * streak * (0.6 + 0.4 * g) - 0.12 * fine - 0.25 * knots
    alb = col(base) * tone[..., None]
    if weathered > 0:
        gray = np.mean(alb, axis=2, keepdims=True) * np.array([1.05, 1.02, 0.98])
        alb = lerp(alb, np.repeat(gray, 1, axis=2) * 1.15, weathered * (0.6 + 0.4 * fbm(TEX_SIZE, 4, 4, 3, seed + 2)))
    height = 0.5 * streak + 0.3 * fine - 0.4 * knots
    return alb, height

def tex_wood_planks(base, seed, rows=6, gap=0.035, weathered=0.0):
    alb, h = tex_wood(base, seed, weathered=weathered)
    u, v = uv_grid()
    rv = (v * rows) % 1.0
    row_id = np.floor(v * rows)
    rng = np.random.default_rng(seed)
    tint = rng.uniform(0.82, 1.12, rows)[row_id.astype(int) % rows]
    alb = alb * tint[..., None]
    groove = 1 - smooth(rv, 0, gap) * smooth(1 - rv, 0, gap) * 0 - 0
    edge = np.minimum(rv, 1 - rv)
    gm = smooth(edge, 0.0, gap)
    alb = alb * (0.35 + 0.65 * gm)[..., None]
    h = h * 0.4 + gm
    return alb, h

def tex_paint(paint, seed, chip=0.7, wood=(0.42, 0.28, 0.17), planks=0):
    walb, wh = (tex_wood_planks(wood, seed, planks) if planks else tex_wood(wood, seed))
    n = fbm(TEX_SIZE, 6, 6, 5, seed + 3)
    mask = smooth(n, chip, chip + 0.04)  # 1 = chipped (wood visible)
    dirt = fbm(TEX_SIZE, 3, 3, 4, seed + 7)
    palb = col(paint) * (0.9 + 0.12 * dirt)[..., None] * (0.92 + 0.08 * wh)[..., None]
    if planks:
        u, v = uv_grid(); rv = (v * planks) % 1.0
        gm = smooth(np.minimum(rv, 1 - rv), 0, 0.035)
        palb = palb * (0.45 + 0.55 * gm)[..., None]
    alb = lerp(palb, walb, mask)
    h = (1 - mask) * 0.6 + wh * 0.3
    return alb, h

def tex_hull_bands(seed=4):
    """Boat hull: v=0 keel ... v=1 gunwale. Antifouling red, white waterline, blue topside,
    decorative yellow-red zigzag (motif perahu nelayan Nusantara)."""
    u, v = uv_grid()
    base_alb, base_h = tex_paint((0.08, 0.36, 0.68), seed, chip=0.78)
    red = col((0.62, 0.12, 0.10)); white = col((0.93, 0.93, 0.88)); yellow = col((0.96, 0.75, 0.15))
    alb = base_alb.copy()
    alb = np.where((v < 0.34)[..., None], red * (0.85 + 0.1 * base_h[..., None]), alb)
    alb = np.where(((v >= 0.34) & (v < 0.40))[..., None], white, alb)
    zig = 0.80 + 0.05 * np.abs(((u * 24) % 1.0) - 0.5) * 2
    band = (v > 0.76) & (v < 0.92)
    alb = np.where((band & (v < zig))[..., None], yellow, alb)
    alb = np.where((band & (v >= zig))[..., None], red, alb)
    alb = np.where((v >= 0.92)[..., None], white * 0.95, alb)
    grime = fbm(TEX_SIZE, 8, 3, 4, seed + 11)
    alb = alb * (0.88 + 0.14 * grime)[..., None]
    h = base_h + 0.3 * (band.astype(float))
    return alb, h

def tex_rust_steel(seed=8):
    u, v = uv_grid()
    n = fbm(TEX_SIZE, 5, 5, 6, seed)
    streaks = fbm(TEX_SIZE, 24, 2, 4, seed + 1)
    rust = smooth(n * 0.7 + streaks * 0.5, 0.55, 0.75)
    paint = col((0.16, 0.16, 0.18)) * (0.9 + 0.2 * n)[..., None]
    paint = np.where((v < 0.4)[..., None], col((0.45, 0.08, 0.06)), paint)
    rustc = lerp((0.35, 0.16, 0.07), (0.6, 0.32, 0.12), fbm(TEX_SIZE, 16, 16, 3, seed + 2))
    alb = lerp(paint, rustc, rust)
    return alb, rust * 0.6 + n * 0.3

def tex_zinc(seed=5, tint=(0.62, 0.66, 0.70)):
    u, v = uv_grid()
    corr = np.sin(u * math.pi * 2 * 16) * 0.5 + 0.5
    n = fbm(TEX_SIZE, 4, 8, 5, seed)
    drip = fbm(TEX_SIZE, 32, 2, 3, seed + 1)
    rust = smooth(n * 0.6 + drip * 0.6, 0.62, 0.8)
    alb = col(tint) * (0.8 + 0.25 * corr)[..., None]
    alb = lerp(alb, col((0.5, 0.27, 0.12)), rust * 0.85)
    return alb, corr * 0.9 + rust * 0.2

def tex_roof_tiles(seed=6, base=(0.70, 0.30, 0.16)):
    u, v = uv_grid()
    rows, cols = 8, 6
    rv = (v * rows) % 1.0; row = np.floor(v * rows)
    cu = (u * cols + 0.5 * (row % 2)) % 1.0; cid = np.floor(u * cols + 0.5 * (row % 2))
    arch = np.sqrt(np.clip(1 - ((cu - 0.5) * 2) ** 2, 0, 1))
    h = smooth(rv, 0, 0.9) * (0.5 + 0.5 * arch)
    rng = np.random.default_rng(seed)
    t = rng.uniform(0.8, 1.15, (rows + 2, cols + 2))[row.astype(int) % rows, cid.astype(int) % cols]
    n = fbm(TEX_SIZE, 8, 8, 4, seed)
    alb = col(base) * (t * (0.7 + 0.35 * h) * (0.9 + 0.15 * n))[..., None]
    moss = smooth(fbm(TEX_SIZE, 5, 5, 4, seed + 3), 0.66, 0.8) * (1 - h)
    alb = lerp(alb, col((0.3, 0.36, 0.18)), moss * 0.6)
    return alb, h

def tex_plaster(base=(0.92, 0.90, 0.84), seed=7):
    u, v = uv_grid()
    n = fbm(TEX_SIZE, 6, 6, 6, seed)
    fine = fbm(TEX_SIZE, 64, 64, 2, seed + 1)
    stain = smooth(fbm(TEX_SIZE, 3, 10, 4, seed + 2), 0.6, 0.85)
    alb = col(base) * (0.9 + 0.12 * n - 0.05 * fine)[..., None]
    alb = lerp(alb, alb * np.array([0.75, 0.72, 0.62]), stain)
    return alb, n * 0.5 + fine * 0.5

def tex_concrete(seed=9):
    n = fbm(TEX_SIZE, 6, 6, 6, seed)
    d, e, _ = voronoi(TEX_SIZE, 14, seed)
    crack = 1 - smooth(e, 0.0, 0.01) * 1.0
    alb = col((0.62, 0.61, 0.58)) * (0.85 + 0.2 * n)[..., None] * (1 - 0.35 * crack)[..., None]
    return alb, n * 0.6 - crack * 0.5

def tex_noise_tint(seed=10, contrast=0.12, cells=8):
    """Neutral near-white noise texture (tinted per material in Unity/Blender)."""
    n = fbm(TEX_SIZE, cells, cells, 5, seed)
    fine = fbm(TEX_SIZE, 96, 96, 2, seed + 1)
    alb = col((1, 1, 1)) * (1 - contrast + contrast * n - 0.04 * fine)[..., None]
    return alb, n * 0.3 + fine * 0.2

def tex_brushed_metal(seed=11):
    s = fbm(TEX_SIZE, 1, 128, 3, seed)
    n = fbm(TEX_SIZE, 6, 6, 4, seed + 1)
    alb = col((0.95, 0.95, 0.95)) * (0.85 + 0.1 * s + 0.08 * n)[..., None]
    return alb, s * 0.3

def tex_rope(seed=12):
    u, v = uv_grid()
    tw = np.sin((u * 8 + v * 16) * math.pi * 2) * 0.5 + 0.5
    fib = fbm(TEX_SIZE, 64, 4, 3, seed)
    alb = col((0.72, 0.6, 0.4)) * (0.65 + 0.35 * tw + 0.1 * fib)[..., None]
    return alb, tw * 0.8 + fib * 0.2

def tex_stripes_fabric(c1=(0.85, 0.15, 0.13), c2=(0.95, 0.93, 0.86), stripes=8, seed=13):
    u, v = uv_grid()
    s = ((u * stripes) % 1.0) < 0.5
    weave = (np.sin(u * TEX_SIZE * 0.9) * np.sin(v * TEX_SIZE * 0.9)) * 0.5 + 0.5
    alb = np.where(s[..., None], col(c1), col(c2)) * (0.9 + 0.1 * weave)[..., None]
    alb *= (0.92 + 0.1 * fbm(TEX_SIZE, 4, 4, 3, seed))[..., None]
    return alb, weave * 0.4

def tex_batik(seed=14, bg=(0.20, 0.12, 0.08), fg=(0.82, 0.58, 0.22)):
    """Motif kawung sederhana (empat elips mengelilingi titik)."""
    u, v = uv_grid()
    t = 6
    cu = (u * t) % 1.0 - 0.5; cv = (v * t) % 1.0 - 0.5
    m = np.zeros_like(u)
    for ox, oy in ((0.25, 0), (-0.25, 0), (0, 0.25), (0, -0.25)):
        ax, ay = (0.2, 0.11) if oy == 0 else (0.11, 0.2)
        e = ((cu - ox) / ax) ** 2 + ((cv - oy) / ay) ** 2
        m = np.maximum(m, 1 - smooth(e, 0.8, 1.0))
    dot = 1 - smooth(np.sqrt(cu ** 2 + cv ** 2), 0.03, 0.05)
    m = np.maximum(m, dot)
    crack = smooth(fbm(TEX_SIZE, 30, 30, 2, seed), 0.7, 0.75) * 0.3
    alb = lerp(col(bg), col(fg), m * (1 - crack))
    return alb, m * 0.2

def tex_plaid(seed=15, c1=(0.12, 0.25, 0.55), c2=(0.75, 0.15, 0.15), c3=(0.92, 0.88, 0.75)):
    """Sarung kotak-kotak."""
    u, v = uv_grid()
    a = ((u * 4) % 1.0) < 0.35; b = ((v * 4) % 1.0) < 0.35
    a2 = ((u * 4) % 1.0 > 0.6) & ((u * 4) % 1.0 < 0.66); b2 = ((v * 4) % 1.0 > 0.6) & ((v * 4) % 1.0 < 0.66)
    alb = col(c1)
    alb = np.where((a ^ b)[..., None], col(c2), alb)
    alb = np.where((a & b)[..., None], col(c2) * 0.7, alb)
    alb = np.where((a2 | b2)[..., None], col(c3), alb)
    weave = (np.sin(u * TEX_SIZE) * np.sin(v * TEX_SIZE)) * 0.5 + 0.5
    return alb * (0.9 + 0.1 * weave)[..., None], weave * 0.3

def tex_straw(seed=16):
    u, v = uv_grid()
    w = ((np.floor(u * 32) + np.floor(v * 32)) % 2)
    s = np.where(w > 0, np.sin(v * 32 * math.pi) ** 2, np.sin(u * 32 * math.pi) ** 2)
    alb = col((0.86, 0.74, 0.46)) * (0.75 + 0.25 * s)[..., None] * (0.9 + 0.12 * fbm(TEX_SIZE, 8, 8, 3, seed))[..., None]
    return alb, s

def tex_sand(seed=17):
    n = fbm(TEX_SIZE, 6, 6, 6, seed)
    u, v = uv_grid()
    rip = np.sin((v * 10 + n * 2.5) * math.pi * 2) * 0.5 + 0.5
    speck = (np.random.default_rng(seed).random((TEX_SIZE, TEX_SIZE)) > 0.985).astype(float)
    alb = col((0.90, 0.80, 0.60)) * (0.85 + 0.15 * n + 0.05 * rip)[..., None]
    alb = lerp(alb, col((0.55, 0.5, 0.42)), speck * 0.6)
    return alb, rip * 0.4 + n * 0.4

def tex_rock(seed=18):
    n = fbm(TEX_SIZE, 5, 5, 7, seed)
    d, e, cid = voronoi(TEX_SIZE, 20, seed)
    crack = 1 - smooth(e, 0, 0.015)
    alb = lerp((0.36, 0.35, 0.33), (0.58, 0.56, 0.5), n) * (1 - 0.4 * crack)[..., None]
    alg = smooth(fbm(TEX_SIZE, 6, 6, 4, seed + 2), 0.6, 0.75)
    alb = lerp(alb, col((0.22, 0.38, 0.25)), alg * 0.5)
    return alb, n - crack * 0.4

def tex_coral(seed=19):
    """Neutral (tinted) coral: polyp pits + porous noise."""
    d, e, _ = voronoi(TEX_SIZE, 260, seed)
    pit = smooth(d, 0.0, 0.025)
    n = fbm(TEX_SIZE, 8, 8, 5, seed)
    alb = col((1, 1, 1)) * (0.62 + 0.3 * pit + 0.12 * n)[..., None]
    return alb, pit * 0.8 + n * 0.2

def tex_palm_bark(seed=20):
    u, v = uv_grid()
    rings = np.abs(((v * 10 + fbm(TEX_SIZE, 4, 2, 3, seed) * 0.6) % 1.0) - 0.5) * 2
    fib = fbm(TEX_SIZE, 48, 3, 3, seed + 1)
    alb = col((0.48, 0.38, 0.27)) * (0.6 + 0.4 * rings + 0.15 * fib)[..., None]
    return alb, rings * 0.8 + fib * 0.2

def tex_palm_leaf(seed=21):
    u, v = uv_grid()
    vein = np.abs(np.sin(u * math.pi * 40)) ** 8
    mid = 1 - smooth(np.abs(v - 0.5), 0.0, 0.03)
    grad = lerp((0.16, 0.42, 0.12), (0.45, 0.62, 0.2), v)
    alb = grad * (0.9 - 0.15 * vein + 0.1 * fbm(TEX_SIZE, 8, 8, 3, seed))[..., None]
    alb = lerp(alb, col((0.75, 0.7, 0.35)), mid * 0.6)
    return alb, mid * 0.6 + vein * 0.3

def tex_fish(back, belly, seed, pattern="none", accent=(1, 1, 1)):
    """Fish UV: u = 0 head -> 1 tail, v = 0 belly -> 0.5 back -> 1 belly (around)."""
    u, v = uv_grid()
    around = 1 - np.abs(v - 0.5) * 2          # 1 at dorsal line, 0 at ventral
    t = smooth(around, 0.35, 0.65)
    alb = lerp(belly, back, t)
    # scales (stretched hex-ish)
    sc = (np.sin(u * 90 * math.pi + np.sin(v * 70 * math.pi) * 0.8) * np.sin(v * 70 * math.pi)) * 0.5 + 0.5
    alb = alb * (0.9 + 0.12 * sc)[..., None]
    shine = smooth(around, 0.25, 0.45) * (1 - smooth(around, 0.45, 0.6))
    alb = alb + 0.18 * shine[..., None]
    if pattern == "kembung":  # dark spot row on back + golden lateral stripe
        spots = (np.sin(u * 22 * math.pi) * 0.5 + 0.5) > 0.6
        band = (np.abs(around - 0.78) < 0.05)
        alb = np.where((spots & band)[..., None], alb * 0.35, alb)
        stripe = np.abs(around - 0.55) < 0.025
        alb = np.where(stripe[..., None], lerp(alb, accent, 0.6), alb)
    elif pattern == "tuna":  # yellow lateral streak + finlet tint
        stripe = np.abs(around - 0.52) < 0.03
        alb = np.where(stripe[..., None], lerp(alb, accent, 0.7), alb)
        bars = (np.sin(u * 30 * math.pi) > 0.85) & (around < 0.4)
        alb = np.where(bars[..., None], alb * 0.85, alb)
    elif pattern == "kakap":  # gradient red + subtle darker blotch near tail
        blot = 1 - smooth(np.sqrt(((u - 0.82) * 3) ** 2 + ((around - 0.8) * 4) ** 2), 0.2, 0.5)
        alb = lerp(alb, alb * 0.55, blot * 0.6)
    elif pattern == "shark":
        alb = alb * (0.95 + 0.08 * fbm(TEX_SIZE, 10, 10, 3, seed))[..., None]
    h = sc * 0.5
    return np.clip(alb, 0, 1), h

def tex_turtle_shell(seed=22):
    """Penyu sisik: scutes with radiating amber/brown streaks."""
    d, e, cid = voronoi(TEX_SIZE, 13, seed, aspect=(1.0, 1.2))
    rng = np.random.default_rng(seed)
    u, v = uv_grid()
    ang = np.arctan2(v - 0.5, u - 0.5)
    rays = np.sin(ang * 24 + fbm(TEX_SIZE, 6, 6, 3, seed) * 6) * 0.5 + 0.5
    base = lerp((0.33, 0.18, 0.07), (0.85, 0.55, 0.2), rays * smooth(d, 0.0, 0.12))
    tint = rng.uniform(0.8, 1.15, 13)[cid]
    border = 1 - smooth(e, 0.0, 0.012)
    alb = base * tint[..., None] * (1 - 0.6 * border)[..., None]
    h = smooth(d, 0, 0.15) * 0.5 - border * 0.7
    return alb, h

def tex_reptile_skin(seed=23, base=(0.55, 0.45, 0.3), dark=(0.2, 0.16, 0.1)):
    d, e, cid = voronoi(TEX_SIZE, 180, seed)
    rng = np.random.default_rng(seed)
    t = rng.random(180)[cid]
    alb = lerp(base, dark, (t > 0.6).astype(float) * 0.7)
    border = 1 - smooth(e, 0, 0.01)
    alb = alb * (1 - 0.5 * border)[..., None]
    return alb, -border

def tex_fin(seed=24):
    u, v = uv_grid()
    rays = np.abs(np.sin(u * math.pi * 28)) ** 3
    alb = col((1, 1, 1)) * (0.75 + 0.25 * rays)[..., None]
    return alb, rays * 0.5

def tex_net(seed=25):
    u, v = uv_grid()
    a = np.abs(((u + v) * 12) % 1.0 - 0.5); b = np.abs(((u - v) * 12) % 1.0 - 0.5)
    line = 1 - smooth(np.minimum(a, b), 0.02, 0.06)
    alb = lerp((0.06, 0.12, 0.08), (0.2, 0.45, 0.3), line)
    return alb, line

def tex_rubber(seed=26):
    u, v = uv_grid()
    tread = (np.abs(((u * 12 + (v * 6 % 1.0 > 0.5) * 0.5) % 1.0) - 0.5) < 0.18).astype(float)
    alb = col((0.09, 0.09, 0.1)) * (0.9 + 0.3 * tread)[..., None]
    return alb, tread

# ================================================================ MATERIALS
MATERIALS = {}   # name -> dict(albedo, normal, metallic, smoothness, color, emission, normalScale)

def make_material(name, tex=None, color=(1, 1, 1), metallic=0.0, smoothness=0.3,
                  emission=None, normal_scale=1.0, alpha=1.0):
    """Registers material (Blender node setup + Unity manifest entry).
    tex = texture base name (T_xxx) whose _A.png/_N.png exist."""
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    try: mat.use_nodes = True
    except Exception: pass
    nt = mat.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new('ShaderNodeOutputMaterial'); out.location = (400, 0)
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled'); bsdf.location = (100, 0)
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    bsdf.inputs['Metallic'].default_value = metallic
    bsdf.inputs['Roughness'].default_value = 1 - smoothness
    rgba = (color[0], color[1], color[2], 1)
    if tex:
        ia = nt.nodes.new('ShaderNodeTexImage'); ia.location = (-500, 100)
        ia.image = bpy.data.images.load(os.path.join(UNITY_TEX, tex + "_A.png"), check_existing=True)
        mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
        mix.location = (-200, 100)
        mix.inputs['Factor'].default_value = 1.0
        nt.links.new(ia.outputs['Color'], mix.inputs[6])
        mix.inputs[7].default_value = rgba
        nt.links.new(mix.outputs[2], bsdf.inputs['Base Color'])
        npath = os.path.join(UNITY_TEX, tex + "_N.png")
        if os.path.exists(npath):
            inn = nt.nodes.new('ShaderNodeTexImage'); inn.location = (-500, -200)
            inn.image = bpy.data.images.load(npath, check_existing=True)
            try:
                inn.image.colorspace_settings.name = 'Non-Color'
                inn.image.reload()
            except Exception: pass
            nm = nt.nodes.new('ShaderNodeNormalMap'); nm.location = (-200, -200)
            nm.inputs['Strength'].default_value = normal_scale
            nt.links.new(inn.outputs['Color'], nm.inputs['Color'])
            nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    else:
        bsdf.inputs['Base Color'].default_value = rgba
    if emission:
        bsdf.inputs['Emission Color'].default_value = (emission[0], emission[1], emission[2], 1)
        bsdf.inputs['Emission Strength'].default_value = 3.0
    mat.diffuse_color = rgba
    MATERIALS[name] = dict(
        albedo=(tex + "_A") if tex else "", normal=(tex + "_N") if tex else "",
        color=list(color), metallic=metallic, smoothness=smoothness,
        emission=list(emission) if emission else None, normalScale=normal_scale, alpha=alpha)
    return mat

def write_manifest():
    path = os.path.join(UNITY_MODELS, "materials_manifest.json")
    entries = [dict(name=k, **v) for k, v in sorted(MATERIALS.items())]
    for e in entries:
        if e["emission"] is None: e["emission"] = [0, 0, 0]
    with open(path, "w", encoding="utf-8") as f:
        json.dump({"materials": entries}, f, indent=1)
    return path

# ================================================================ MESH BUILDER
def _mat_from(loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    return Matrix.LocRotScale(Vector(loc), Euler(rot).to_quaternion(), Vector(scale))

def _align_z(p0, p1):
    """Matrix placing local +Z from p0 toward p1."""
    p0 = Vector(p0); p1 = Vector(p1)
    d = p1 - p0
    q = Vector((0, 0, 1)).rotation_difference(d.normalized()) if d.length > 1e-9 else Euler().to_quaternion()
    return Matrix.Translation(p0) @ q.to_matrix().to_4x4(), d.length

class Builder:
    """Accumulates geometry into one bmesh. Faces get material index + optional custom UV.
    Faces without custom UV are box-projected at finish() using per-material tile size."""
    def __init__(self, name, tile=1.0):
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.custom = self.bm.faces.layers.int.new("dl_custom_uv")
        self.mats = []
        self.tile = tile   # metres per texture repeat for box projection

    def mi(self, mat):
        if mat not in self.mats: self.mats.append(mat)
        return self.mats.index(mat)

    def _tag(self, faces, mat, smooth=False):
        idx = self.mi(mat)
        for f in faces:
            f.material_index = idx
            f.smooth = smooth
        return faces

    def _new_faces(self, before):
        return [f for f in self.bm.faces if f.index == -1 or f not in before]

    def _faces_of(self, verts):
        fs = set()
        for v in verts:
            fs.update(v.link_faces)
        return list(fs)

    # ---- primitives (all transformable) ----
    def box(self, size, mat, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.0, smooth=False, M=None):
        m = (M or Matrix()) @ _mat_from(loc, rot, size)
        before = set(self.bm.faces) if bevel > 0 else None
        r = bmesh.ops.create_cube(self.bm, size=1.0, matrix=m)
        faces = self._faces_of(r['verts'])
        if bevel > 0:
            edges = list({e for f in faces for e in f.edges})
            bmesh.ops.bevel(self.bm, geom=edges, offset=bevel, segments=2, affect='EDGES', profile=0.5)
            faces = [f for f in self.bm.faces if f not in before]
        return self._tag(faces, mat, smooth)

    def cyl(self, p0, p1, r0, r1, mat, seg=10, caps=True, smooth=True, M=None):
        base, length = _align_z(p0, p1)
        m = (M or Matrix()) @ base @ Matrix.Translation((0, 0, length / 2))
        r = bmesh.ops.create_cone(self.bm, cap_ends=caps, cap_tris=False, segments=seg,
                                  radius1=r0, radius2=r1, depth=length, matrix=m)
        faces = self._faces_of(r['verts'])
        # flat caps, smooth sides
        for f in faces:
            pass
        self._tag(faces, mat, smooth)
        if caps:
            for f in faces:
                if len(f.verts) == seg: f.smooth = False
        return faces

    def sphere(self, radius, mat, loc=(0, 0, 0), rot=(0, 0, 0), seg=12, rings=8, smooth=True, M=None):
        if isinstance(radius, (int, float)): radius = (radius, radius, radius)
        m = (M or Matrix()) @ _mat_from(loc, rot, radius)
        r = bmesh.ops.create_uvsphere(self.bm, u_segments=seg, v_segments=rings, radius=1.0, matrix=m)
        return self._tag(self._faces_of(r['verts']), mat, smooth)

    def ico(self, radius, mat, loc=(0, 0, 0), subdiv=2, noise=0.0, seed=0, smooth=False, scale=(1, 1, 1), M=None):
        m = (M or Matrix()) @ _mat_from(loc, (0, 0, 0), (radius * scale[0], radius * scale[1], radius * scale[2]))
        r = bmesh.ops.create_icosphere(self.bm, subdivisions=subdiv, radius=1.0, matrix=m)
        if noise > 0:
            rng = np.random.default_rng(seed)
            c = (M or Matrix()) @ Vector(loc)
            for v in r['verts']:
                d = (v.co - c)
                v.co = c + d * (1 + rng.uniform(-noise, noise))
        return self._tag(self._faces_of(r['verts']), mat, smooth)

    def torus(self, R, r, mat, loc=(0, 0, 0), rot=(0, 0, 0), seg=16, ring=6, arc=2 * math.pi, M=None):
        m = (M or Matrix()) @ _mat_from(loc, rot)
        verts = []
        closed = arc >= 2 * math.pi - 1e-6
        nseg = seg if closed else seg + 1
        for i in range(nseg):
            a = arc * i / seg
            cen = Vector((math.cos(a) * R, math.sin(a) * R, 0))
            ring_v = []
            for j in range(ring):
                b = 2 * math.pi * j / ring
                p = cen + Vector((math.cos(a) * math.cos(b) * r, math.sin(a) * math.cos(b) * r, math.sin(b) * r))
                ring_v.append(self.bm.verts.new(m @ p))
            verts.append(ring_v)
        faces = []
        for i in range(seg if closed else seg):
            a = verts[i]; b = verts[(i + 1) % nseg]
            for j in range(ring):
                faces.append(self.bm.faces.new((a[j], b[j], b[(j + 1) % ring], a[(j + 1) % ring])))
        if closed:
            bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        return self._tag(faces, mat, True)

    def loft(self, sections, mat, cap_start=True, cap_end=True, smooth=True, uv_custom=True,
             closed=True, uv_v=None, M=None):
        """sections: list of lists of Vector (same count). u along sections, v around."""
        M = M or Matrix()
        rows = [[self.bm.verts.new(M @ Vector(p)) for p in sec] for sec in sections]
        n = len(sections[0]); ns = len(sections)
        faces = []
        loops = n if closed else n - 1
        for i in range(ns - 1):
            for j in range(loops):
                j2 = (j + 1) % n
                f = self.bm.faces.new((rows[i][j], rows[i + 1][j], rows[i + 1][j2], rows[i][j2]))
                faces.append(f)
                if uv_custom:
                    u0 = i / (ns - 1); u1 = (i + 1) / (ns - 1)
                    if uv_v:
                        v0 = uv_v[j]; v1 = uv_v[j + 1] if j + 1 < len(uv_v) else 1.0
                    else:
                        v0 = j / loops; v1 = (j + 1) / loops
                    for lp, uv in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                        lp[self.uv].uv = uv
                    f[self.custom] = 1
        caps = []
        if closed:
            if cap_start: caps.append(self.bm.faces.new(list(reversed(rows[0]))))
            if cap_end: caps.append(self.bm.faces.new(rows[-1]))
        self._tag(faces, mat, smooth)
        self._tag(caps, mat, False)
        if closed and cap_start and cap_end:
            bmesh.ops.recalc_face_normals(self.bm, faces=faces + caps)
        return faces + caps

    def lathe(self, profile, mat, seg=16, M=None, cap_bottom=True, cap_top=True, smooth=True):
        """profile: list of (radius, z) bottom->top."""
        secs = []
        for (r, z) in profile:
            secs.append([Vector((math.cos(2 * math.pi * k / seg) * r, math.sin(2 * math.pi * k / seg) * r, z))
                         for k in range(seg)])
        return self.loft(secs, mat, cap_bottom, cap_top, smooth, uv_custom=False, M=M)

    def prism(self, pts2d, thickness, mat, M=None, smooth=False):
        """Extruded polygon in local XZ plane (y = thickness), centred on y."""
        M = M or Matrix()
        bot = [self.bm.verts.new(M @ Vector((x, -thickness / 2, z))) for x, z in pts2d]
        top = [self.bm.verts.new(M @ Vector((x, thickness / 2, z))) for x, z in pts2d]
        faces = [self.bm.faces.new(bot), self.bm.faces.new(list(reversed(top)))]
        n = len(pts2d)
        for i in range(n):
            j = (i + 1) % n
            faces.append(self.bm.faces.new((bot[i], bot[j], top[j], top[i])))
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        return self._tag(faces, mat, smooth)

    def text(self, body, size, mat, M=None, extrude=0.02, align='CENTER'):
        cu = bpy.data.curves.new("tmp_txt", 'FONT')
        cu.body = body; cu.size = size; cu.extrude = extrude; cu.align_x = align; cu.align_y = 'CENTER'
        ob = bpy.data.objects.new("tmp_txt", cu)
        bpy.context.scene.collection.objects.link(ob)
        dg = bpy.context.evaluated_depsgraph_get()
        me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
        tmp = bmesh.new(); tmp.from_mesh(me)
        # text curve lies in XY facing +Z; rotate to stand in XZ facing -Y
        R = Matrix.Rotation(math.radians(90), 4, 'X')
        tmp.transform((M or Matrix()) @ R)
        verts_map = {}
        faces = []
        for v in tmp.verts:
            verts_map[v.index] = self.bm.verts.new(v.co)
        for f in tmp.faces:
            try:
                faces.append(self.bm.faces.new([verts_map[v.index] for v in f.verts]))
            except ValueError:
                pass
        tmp.free()
        bpy.data.objects.remove(ob); bpy.data.curves.remove(cu); bpy.data.meshes.remove(me)
        return self._tag(faces, mat, False)

    # ---- finish ----
    def finish(self, collection, origin=None, tile=None):
        tile = tile or self.tile
        bm = self.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bm.normal_update()
        for f in bm.faces:
            if f[self.custom]: continue
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            t = TILE.get(self.mats[f.material_index], tile)
            for lp in f.loops:
                c = lp.vert.co
                if ax == 0: uv = (c.y, c.z)
                elif ax == 1: uv = (c.x, c.z)
                else: uv = (c.x, c.y)
                lp[self.uv].uv = (uv[0] / t, uv[1] / t)
        me = bpy.data.meshes.get(self.name)
        if me: me.name = self.name + "_old"
        me = bpy.data.meshes.new(self.name)
        bm.to_mesh(me); bm.free()
        for m in self.mats:
            me.materials.append(bpy.data.materials[m])
        old = bpy.data.objects.get(self.name)
        if old: bpy.data.objects.remove(old, do_unlink=True)
        ob = bpy.data.objects.new(self.name, me)
        collection.objects.link(ob)
        if origin is not None:
            o = Vector(origin)
            me.transform(Matrix.Translation(-o))
            ob.location = o
        return ob

TILE = {}   # material name -> metres per texture repeat (box projection)

# ================================================================ SCENE HELPERS
def get_collection(name, parent=None):
    c = bpy.data.collections.get(name)
    if not c:
        c = bpy.data.collections.new(name)
        (parent or bpy.context.scene.collection).children.link(c)
    return c

def clear_collection(c):
    for ob in list(c.objects):
        bpy.data.objects.remove(ob, do_unlink=True)

def export_fbx(collection, filename, offset=(0, 0, 0)):
    """Export a collection's objects as one FBX. offset = where the asset is laid out in the
    review scene; it is removed so the asset is exported around the world origin."""
    os.makedirs(UNITY_MODELS, exist_ok=True)
    obs = list(collection.objects)
    off = Vector(offset)
    for ob in obs: ob.location -= off
    bpy.ops.object.select_all(action='DESELECT')
    for ob in obs: ob.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    path = os.path.join(UNITY_MODELS, filename)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, object_types={'MESH', 'EMPTY'},
                             mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False,
                             bake_anim=False, path_mode='STRIP', use_custom_props=False)
    for ob in obs: ob.location += off
    return path
