"""
Dermaga Lestari - assets added to match the design docs (MASTER / CERITA / KATALOG):
fuel station, Juragan Darma's black-market boat, extra species (kerapu, tenggiri, tongkol, ekor kuning,
napoleon, cumi, pari manta, lumba-lumba), props (meja sortir + penggaris, jaring hantu, bioreeftek,
mangrove) and the 5 story NPCs. Imported by dl_assets.py (registered in ASSETS).
"""
import math
import numpy as np
from mathutils import Vector
import dl_lib as L
from dl_lib import Builder


def _h():
    import dl_assets as A   # late import (circular-safe: called at build time only)
    return A


# ================================================================ EXTRA TEXTURES
def tex_fish_ext(kind):
    u, v = L.uv_grid()
    around = 1 - np.abs(v - 0.5) * 2
    if kind == "kerapu":
        alb, h = L.tex_fish((0.42, 0.34, 0.22), (0.78, 0.7, 0.55), 41)
        d, e, cid = L.voronoi(L.TEX_SIZE, 40, 41, aspect=(1.0, 2.0))
        blot = (np.random.default_rng(41).random(40)[cid] > 0.5) & (d < 0.07)
        alb = np.where(blot[..., None], alb * 0.45, alb)
        dots = L.voronoi(L.TEX_SIZE, 300, 42)[0] < 0.012
        alb = np.where(dots[..., None], alb * 0.3, alb)
    elif kind == "tenggiri":
        alb, h = L.tex_fish((0.25, 0.38, 0.55), (0.9, 0.92, 0.94), 43)
        bars = (np.sin(u * 34 * math.pi + np.sin(v * 9) * 1.2) > 0.55) & (around > 0.55)
        alb = np.where(bars[..., None], alb * 0.62, alb)
    elif kind == "tongkol":
        alb, h = L.tex_fish((0.08, 0.16, 0.36), (0.9, 0.92, 0.94), 44)
        wav = (np.sin((u * 30 + around * 14) * math.pi) > 0.6) & (around > 0.62) & (u > 0.35)
        alb = np.where(wav[..., None], alb * 0.35, alb)
    elif kind == "ekorkuning":
        alb, h = L.tex_fish((0.18, 0.36, 0.78), (0.86, 0.9, 0.98), 45)
        stripe = (np.abs(around - 0.62) < 0.06) & (u > 0.25)
        alb = np.where(stripe[..., None], L.lerp(alb, (1.0, 0.85, 0.15), 0.85), alb)
        tailz = (u > 0.78) & (around > 0.45)
        alb = np.where(tailz[..., None], L.lerp(alb, (1.0, 0.85, 0.15), 0.9), alb)
    else:  # napoleon
        alb, h = L.tex_fish((0.22, 0.52, 0.5), (0.45, 0.72, 0.62), 46)
        lines = np.abs(np.sin(u * 80 + np.sin(v * 40) * 2)) < 0.12
        alb = np.where(lines[..., None], alb * 0.72, alb)
        face = (u < 0.22) & (np.sin(v * 60 + u * 30) > 0.7)
        alb = np.where(face[..., None], L.lerp(alb, (0.9, 0.75, 0.35), 0.6), alb)
    return np.clip(alb, 0, 1), h


def tex_squid():
    d, e, cid = L.voronoi(L.TEX_SIZE, 220, 47)
    n = L.fbm(L.TEX_SIZE, 6, 6, 4, 47)
    alb = L.lerp((0.92, 0.78, 0.72), (0.98, 0.88, 0.84), n)
    dots = d < 0.018
    alb = np.where(dots[..., None], L.lerp(alb, (0.45, 0.12, 0.1), 0.85), alb)
    return alb, -dots.astype(float) * 0.5 + n * 0.2


def tex_ruler():
    """Wooden ruler: u 0..1 = 0..100 cm. Ticks every 1 cm, longer every 5 & 10."""
    u, v = L.uv_grid()
    alb, h = L.tex_wood((0.92, 0.78, 0.45), 48)
    cm = u * 100.0
    tick = np.abs(cm - np.round(cm)) < 0.06
    r = np.round(cm)
    length = np.where(r % 10 == 0, 0.65, np.where(r % 5 == 0, 0.45, 0.25))
    mark = tick & (v > 1 - length)
    alb = np.where(mark[..., None], np.array((0.08, 0.06, 0.04)), alb)
    return alb, h * 0.3 - mark * 0.3


TEXTURES = {
    "T_RoofShingle": lambda: L.tex_roof_tiles(61, base=(0.50, 0.31, 0.17)),
    "T_PaintNight": lambda: L.tex_paint((0.20, 0.22, 0.25), 62, chip=0.72),
    "T_Ruler": tex_ruler,
    "T_FishKerapu": lambda: tex_fish_ext("kerapu"),
    "T_FishTenggiri": lambda: tex_fish_ext("tenggiri"),
    "T_FishTongkol": lambda: tex_fish_ext("tongkol"),
    "T_FishEkorKuning": lambda: tex_fish_ext("ekorkuning"),
    "T_FishNapoleon": lambda: tex_fish_ext("napoleon"),
    "T_Squid": tex_squid,
}


# ================================================================ FUEL STATION (SPBUN)
def asset_fuel(col):
    A = _h(); T = A.T
    b = Builder("Bldg_FuelStation")
    b.box((5.0, 3.6, 0.25), "M_Concrete", loc=(0, 0, 0.125))
    b.box((2.0, 1.8, 2.4), "M_PlasterWhite", loc=(-1.2, 0.6, 1.45))
    b.box((2.05, 1.85, 0.2), "M_PaintRed", loc=(-1.2, 0.6, 2.55))
    A.window(b, -1.2, -0.31, 1.5, 1.0, 0.7, "M_PaintRed", "M_Glass")
    b.box((0.7, 0.06, 1.9), "M_PaintRed", loc=(-0.45, -0.32, 1.2))
    for x in (-2.2, 2.2):
        for y in (-1.5, 1.5):
            b.box((0.15, 0.15, 3.0), "M_MetalDark", loc=(x, y, 1.75))
    b.box((5.0, 3.6, 0.18), "M_PaintWhite", loc=(0, 0, 3.34))
    b.box((5.05, 3.65, 0.08), "M_PaintRed", loc=(0, 0, 3.22))
    b.box((2.4, 0.08, 0.5), "M_PaintYellow", loc=(0, -1.85, 3.5))
    b.text("SPBUN", 0.32, "M_SignTextDark", M=T((0, -1.9, 3.5)), extrude=0.02)
    b.text("SOLAR NELAYAN", 0.12, "M_SignText", M=T((0, -1.86, 3.23)), extrude=0.01)
    b.lathe([(0, -1.0), (0.5, -1.0), (0.6, -0.9), (0.6, 0.9), (0.5, 1.0), (0, 1.0)], "M_PaintYellow", seg=18,
            M=T((1.4, 0.9, 1.0), (0, math.pi / 2, 0)))
    for x in (0.8, 2.0):
        b.box((0.15, 1.0, 0.45), "M_MetalDark", loc=(x, 0.9, 0.48))
    b.cyl((1.4, 0.9, 1.6), (1.4, 0.9, 1.9), 0.08, 0.08, "M_MetalDark", seg=8)
    for x in (0.4, 1.6):
        b.box((0.55, 0.4, 1.4), "M_PaintRed", loc=(x, -0.9, 0.95), bevel=0.04)
        b.box((0.4, 0.02, 0.3), "M_Glass", loc=(x, -1.11, 1.35))
        b.torus(0.16, 0.025, "M_Rubber", loc=(x + 0.3, -0.9, 0.9), rot=(0, math.pi / 2, 0), seg=12, ring=5)
    for k in range(3):
        b.lathe([(0, 0), (0.29, 0), (0.29, 0.86), (0.27, 0.88), (0, 0.88)], "M_DrumBlue", seg=14,
                M=T((-2.0 + k * 0.62, -1.3, 0.25)))
    b.finish(col)
    return "Bldg_FuelStation.fbx"


# ================================================================ KAPAL PENADAH (Juragan Darma)
def asset_penadah(col):
    A = _h(); T = A.T
    b = Builder("Boat_Penadah")
    Lp = 8.5
    stbd, port, ys, ws, gz, kz = A.build_hull(b, Lp, 1.25, 0.7, "M_PenadahHull", "M_WoodDark", transom=0.7,
                                              bow_rise=0.5, stern_rise=0.15, base_z=0.45)
    A.polyline_cyl(b, [p + Vector((0.02, 0, 0.03)) for p in stbd], 0.05, "M_WoodDark", seg=6)
    A.polyline_cyl(b, [p + Vector((-0.02, 0, 0.03)) for p in port], 0.05, "M_WoodDark", seg=6)
    b.box((2.0, 6.0, 0.05), "M_WoodDark", loc=(0, 0.3, -0.1))
    b.ico(1.0, "M_Tarp", loc=(0, -0.6, 0.35), subdiv=2, noise=0.15, seed=12, scale=(0.9, 1.7, 0.55), smooth=True)
    for k in range(4):
        b.cyl((-0.85 + k * 0.57, -0.6, 0.0), (-0.85 + k * 0.57, -0.6, 0.6), 0.008, 0.008, "M_Rope", seg=4)
    for k, (x, y) in enumerate(((0.5, 1.6), (-0.4, 1.8), (0.1, 2.3))):
        b.box((0.55, 0.42, 0.35), ("M_PlasticWhite", "M_PlasticBlue", "M_PlasticWhite")[k], loc=(x, y, 0.27), bevel=0.02)
    b.box((1.4, 1.3, 1.5), "M_PaintNight", loc=(0, 3.0, 0.75))
    b.box((1.42, 0.04, 0.4), "M_Glass", loc=(0, 2.34, 1.15))
    b.box((1.7, 1.6, 0.06), "M_ZincRed", loc=(0, 3.0, 1.55))
    b.lathe([(0, 0), (0.06, 0), (0.07, 0.1), (0.05, 0.18), (0, 0.2)], "M_MetalDark", seg=8, M=T((0.6, 2.2, 0.6)))
    b.sphere(0.04, "M_LampGlow", loc=(0.6, 2.2, 0.7))
    b.box((0.36, 0.42, 0.42), "M_Engine", loc=(0, Lp / 2 + 0.2, 0.55), bevel=0.06)
    b.box((0.11, 0.16, 1.0), "M_Engine", loc=(0, Lp / 2 + 0.22, -0.1))
    b.finish(col)
    return "Boat_Penadah.fbx"


# ================================================================ MORE SPECIES
FORK = [(0, 0.02), (0.14, 0.13), (0.18, 0.12), (0.08, 0), (0.18, -0.12), (0.14, -0.13), (0, -0.02)]
ROUND = [(0, 0.05), (0.12, 0.14), (0.19, 0.1), (0.21, 0), (0.19, -0.1), (0.12, -0.14), (0, -0.05)]
SICKLE = [(0, 0.02), (0.1, 0.12), (0.2, 0.24), (0.16, 0.08), (0.12, 0), (0.16, -0.08), (0.2, -0.24), (0.1, -0.12), (0, -0.02)]


def make_fish(col, pre, prof, body, finm, fins, eye, tail, pect, pect_at, tail_mat=None, extra=None):
    A = _h()
    b = Builder(pre + "_Body")
    A.fish_body(b, prof, body)
    for pts, z in fins:
        A.fin(b, pts, finm, at=(0, 0, z))
    A.eyes(b, *eye)
    for s in (1, -1):
        wx = A.interp(pect_at, *prof['w']) * 0.9
        A.fin_flat(b, [(s * p[1], -p[0]) for p in pect], finm, at=(s * wx, -0.5 + pect_at, -0.02), rot=(0, s * 0.3, 0))
    if extra:
        extra(b)
    b.finish(col)
    A.tail_fin(col, pre + "_Tail", tail_mat or finm, tail, at=(0, 0.48, 0))


def asset_kerapu(col):
    prof = dict(h=([0, .12, .35, .7, 1], [.05, .15, .19, .13, .05]), w=([0, .25, .6, 1], [.035, .09, .09, .025]),
                c=([0, .2, 1], [-.01, .01, 0]), e=0.95)
    spines = [(-0.22, 0)] + [(-0.2 + k * 0.05, 0.06 + 0.015 * (k % 2)) for k in range(10)] + [(0.3, 0.05), (0.34, 0)]
    def lips(b):
        b.sphere((0.05, 0.05, 0.035), "M_FishKerapu", loc=(0, -0.49, -0.03))
    make_fish(col, "Kerapu", prof, "M_FishKerapu", "M_FinKerapu",
              [(spines, 0.17), ([(0.1, 0), (0.17, -0.09), (0.3, -0.04), (0.3, 0)], -0.15)],
              (-0.37, 0.05, 0.055, 0.026), ROUND, [(0, 0), (0.06, 0.03), (0.13, 0.13), (0.02, 0.06)], 0.28, extra=lips)
    return "Fish_Kerapu.fbx"


def asset_tenggiri(col):
    prof = dict(h=([0, .1, .4, .8, 1], [.02, .07, .085, .04, .018]), w=([0, .2, .5, 1], [.015, .042, .047, .012]),
                c=([0, 1], [0, 0]), e=0.8)
    fins = [([(-0.15, 0), (-0.1, 0.08), (0.05, 0.02), (0.08, 0)], 0.08), ([(0.12, 0), (0.15, 0.07), (0.22, 0)], 0.07),
            ([(0.12, 0), (0.15, -0.07), (0.22, 0)], -0.07)]
    for k in range(7):
        yy = 0.26 + k * 0.03
        fins.append(([(yy, 0), (yy + 0.012, 0.02), (yy + 0.022, 0)], 0.05 - k * 0.004))
        fins.append(([(yy, 0), (yy + 0.012, -0.02), (yy + 0.022, 0)], -0.05 + k * 0.004))
    make_fish(col, "Tenggiri", prof, "M_FishTenggiri", "M_FinHiu", fins, (-0.42, 0.02, 0.03, 0.017), SICKLE,
              [(0, 0), (0.05, 0.02), (0.14, 0.06), (0.03, 0.03)], 0.3)
    return "Fish_Tenggiri.fbx"


def asset_tongkol(col):
    prof = dict(h=([0, .1, .35, .65, .9, 1], [.03, .12, .16, .11, .04, .02]), w=([0, .2, .45, .9, 1], [.03, .1, .11, .03, .02]),
                c=([0, 1], [0, 0]), e=0.75)
    fins = [([(-0.12, 0), (-0.06, 0.1), (0.02, 0.02), (0.05, 0)], 0.15), ([(0.1, 0), (0.13, 0.08), (0.18, 0)], 0.12),
            ([(0.12, 0), (0.15, -0.08), (0.2, 0)], -0.11)]
    for k in range(6):
        yy = 0.24 + k * 0.035
        fins.append(([(yy, 0), (yy + 0.015, 0.025), (yy + 0.025, 0)], 0.1 - k * 0.012))
    make_fish(col, "Tongkol", prof, "M_FishTongkol", "M_FinHiu", fins, (-0.4, 0.035, 0.05, 0.024), SICKLE,
              [(0, 0), (0.05, 0.02), (0.16, 0.06), (0.04, 0.04)], 0.3)
    return "Fish_Tongkol.fbx"


def asset_ekorkuning(col):
    prof = dict(h=([0, .12, .4, .75, 1], [.025, .1, .12, .06, .022]), w=([0, .2, .5, 1], [.015, .05, .055, .014]),
                c=([0, 1], [0, 0]), e=0.85)
    fins = [([(-0.1, 0), (-0.02, 0.06), (0.25, 0.03), (0.28, 0)], 0.11), ([(0.08, 0), (0.15, -0.05), (0.27, 0)], -0.1)]
    make_fish(col, "EkorKuning", prof, "M_FishEkorKuning", "M_FinEkorKuning", fins, (-0.4, 0.025, 0.035, 0.022), FORK,
              [(0, 0), (0.06, 0.03), (0.1, 0.1), (0.02, 0.05)], 0.3, tail_mat="M_FinTuna")
    return "Fish_EkorKuning.fbx"


def asset_napoleon(col):
    prof = dict(h=([0, .08, .25, .5, .8, 1], [.06, .18, .24, .22, .13, .06]), w=([0, .25, .6, 1], [.04, .1, .1, .03]),
                c=([0, .12, .3, 1], [0.0, 0.05, 0.03, 0]), e=0.95)
    def hump(b):
        b.sphere((0.07, 0.12, 0.09), "M_FishNapoleon", loc=(0, -0.36, 0.2))
        b.sphere((0.05, 0.05, 0.04), "M_FishNapoleon", loc=(0, -0.5, -0.02))
    make_fish(col, "Napoleon", prof, "M_FishNapoleon", "M_FinNapoleon",
              [([(-0.18, 0), (-0.1, 0.07), (0.25, 0.08), (0.32, 0)], 0.2), ([(0.1, 0), (0.18, -0.1), (0.3, -0.04), (0.3, 0)], -0.18)],
              (-0.38, 0.08, 0.06, 0.02), ROUND, [(0, 0), (0.07, 0.03), (0.14, 0.14), (0.02, 0.06)], 0.28, extra=hump)
    return "Fish_Napoleon.fbx"


def asset_cumi(col):
    A = _h(); T = A.T
    b = Builder("Cumi_Body")
    # mantle points toward -Y (squid jets mantle-first); head & arms trail toward +Y
    b.lathe([(0.0, -0.5), (0.03, -0.46), (0.07, -0.3), (0.085, -0.05), (0.08, 0.08), (0.06, 0.12), (0.0, 0.12)],
            "M_Squid", seg=14, M=T((0, 0, 0), (-math.pi / 2, 0, 0)))
    b.sphere((0.065, 0.07, 0.06), "M_Squid", loc=(0, 0.16, 0))
    for s in (1, -1):
        b.sphere(0.025, "M_EyeWhite", loc=(s * 0.055, 0.16, 0.015))
        b.sphere(0.016, "M_Eye", loc=(s * 0.07, 0.16, 0.015))
    for k in range(8):
        a = k * 2 * math.pi / 8
        p0 = Vector((math.cos(a) * 0.035, 0.2, math.sin(a) * 0.035))
        pts = [p0 + Vector((math.cos(a) * 0.02 * i, 0.06 * i, math.sin(a) * 0.02 * i + 0.01 * math.sin(i))) for i in range(5)]
        A.polyline_cyl(b, pts, 0.012, "M_Squid", seg=5, r_end=0.003)
    for s in (1, -1):
        pts = [Vector((s * 0.02, 0.2, 0)) + Vector((s * 0.01 * i, 0.09 * i, -0.01 * i)) for i in range(6)]
        A.polyline_cyl(b, pts, 0.007, "M_Squid", seg=5, r_end=0.012)
    b.finish(col)
    f = Builder("Cumi_Fins")
    A.fin_flat(f, [(0, 0.0), (0.13, 0.1), (0.0, 0.2), (-0.13, 0.1)], "M_Squid", at=(0, -0.5, 0), thick=0.006)
    f.finish(col, origin=(0, -0.4, 0))
    return "Fish_Cumi.fbx"


def asset_manta(col):
    A = _h(); T = A.T
    b = Builder("Manta_Body")
    secs = []
    for i in range(9):
        t = i / 8; y = -0.45 + t * 0.9
        w = 0.18 * math.sin(math.pi * min(1, 0.1 + t * 0.95)) + 0.02
        hgt = 0.07 * math.sin(math.pi * min(1, 0.05 + t)) + 0.005
        secs.append([Vector((math.cos(a) * w, y, math.sin(a) * hgt)) for a in (2 * math.pi * k / 12 for k in range(12))])
    b.loft(secs, "M_MantaTop", smooth=True, uv_custom=False)
    for s in (1, -1):
        A.fin_flat(b, [(s * 0.0, 0.0), (s * 0.05, 0.02), (s * 0.04, -0.16), (s * 0.0, -0.12)], "M_MantaTop",
                   at=(s * 0.1, -0.42, 0), thick=0.02)
        b.sphere(0.018, "M_Eye", loc=(s * 0.14, -0.36, 0.02))
    A.polyline_cyl(b, [Vector((0, 0.42 + 0.12 * i, -0.005 * i)) for i in range(6)], 0.015, "M_MantaTop", seg=5, r_end=0.003)
    b.finish(col)
    pts = [(0.0, -0.3), (0.35, -0.2), (0.85, 0.05), (0.9, 0.12), (0.45, 0.15), (0.0, 0.3)]
    for nm, s in (("Manta_WingL", -1), ("Manta_WingR", 1)):
        w = Builder(nm)
        A.fin_flat(w, [(s * x, -y) for x, y in pts], "M_MantaTop", at=(s * 0.17, 0, 0.0), thick=0.03)
        A.fin_flat(w, [(s * x * 0.97, -y * 0.97) for x, y in pts], "M_MantaBelly", at=(s * 0.17, 0, -0.016), thick=0.004)
        w.finish(col, origin=(s * 0.17, 0, 0))
    return "Fauna_PariManta.fbx"


def asset_dolphin(col):
    A = _h()
    b = Builder("Lumba_Body")
    prof = dict(h=([0, .08, .3, .7, .95, 1], [.03, .1, .13, .08, .03, .02]), w=([0, .1, .35, .8, 1], [.03, .1, .12, .05, .02]),
                c=([0, 1], [0, 0]), e=0.8)
    A.fish_body(b, prof, "M_Dolphin")
    b.cyl((0, -0.5, -0.02), (0, -0.62, -0.03), 0.03, 0.018, "M_Dolphin", seg=10)
    A.fin(b, [(-0.05, 0), (0.08, 0.16), (0.1, 0.14), (0.12, 0)], "M_Dolphin", at=(0, 0, 0.12), thick=0.02)
    for s in (1, -1):
        b.sphere(0.012, "M_Eye", loc=(s * 0.06, -0.42, 0.0))
        A.fin_flat(b, [(s * 0.0, 0.0), (s * 0.12, 0.04), (s * 0.16, 0.1), (s * 0.04, 0.05)], "M_Dolphin",
                   at=(s * 0.08, -0.28, -0.06), thick=0.015, rot=(0, s * 0.5, 0))
    b.finish(col)
    f = Builder("Lumba_Fluke")
    A.fin_flat(f, [(0, 0.0), (0.16, -0.12), (0.14, -0.15), (0.0, -0.08), (-0.14, -0.15), (-0.16, -0.12)], "M_Dolphin",
               at=(0, 0.48, 0), thick=0.015)
    f.finish(col, origin=(0, 0.48, 0))
    return "Fauna_LumbaLumba.fbx"


# ================================================================ PROPS
def asset_sorting_table(col):
    A = _h(); T = A.T
    b = Builder("Prop_SortingTable")
    # ruler spans x = 0..1 m so box-projected UV u == metres (0..100 cm) on the ruler texture
    b.box((1.0, 0.08, 0.012), "M_Ruler", loc=(0.5, -0.2, 0.556))
    for cm in range(0, 101, 10):
        b.text(str(cm), 0.022, "M_SignTextDark", M=T((cm / 100.0, -0.175, 0.5625), (-math.pi / 2, 0, 0)), extrude=0.001)
    b.box((1.1, 0.5, 0.05), "M_Wood", loc=(0.5, 0, 0.525))
    b.box((1.1, 0.03, 0.04), "M_WoodDark", loc=(0.5, 0.24, 0.57))
    b.box((0.03, 0.5, 0.04), "M_WoodDark", loc=(1.04, 0, 0.57))
    for x in (0.0, 1.0):
        for y in (-0.2, 0.2):
            b.box((0.05, 0.05, 0.5), "M_WoodDark", loc=(x, y, 0.25))
    b.cyl((0.9, 0.12, 0.55), (0.9, 0.12, 0.66), 0.06, 0.07, "M_PlasticBlue", seg=10)
    b.finish(col, origin=(0.5, 0, 0))
    return "Prop_SortingTable.fbx"


def asset_ghostnet(col):
    A = _h()
    rng = np.random.default_rng(31)
    b = Builder("Prop_GhostNet")
    for k in range(4):
        b.ico(rng.uniform(0.35, 0.6), "M_Net", loc=(rng.uniform(-0.6, 0.6), rng.uniform(-0.4, 0.4), 0.0), subdiv=2,
              noise=0.35, seed=40 + k, scale=(1.3, 1.0, 0.35), smooth=True)
    for k in range(3):
        pts = [Vector((rng.uniform(-1, 1), rng.uniform(-0.6, 0.6), rng.uniform(-0.05, 0.15))) for _ in range(5)]
        A.polyline_cyl(b, pts, 0.015, "M_Rope", seg=5)
    for k in range(5):
        b.sphere(0.07, "M_PlasticOrange" if k % 2 else "M_PlasticWhite",
                 loc=(rng.uniform(-0.9, 0.9), rng.uniform(-0.5, 0.5), 0.12))
    b.finish(col)
    return "Prop_GhostNet.fbx"


def asset_bioreeftek(col):
    A = _h(); T = A.T
    b = Builder("Prop_Bioreeftek")
    for k, (x, y, s) in enumerate(((0, 0, 1.0), (0.9, 0.3, 0.75), (-0.7, 0.5, 0.65))):
        M = T((x, y, 0), (0, 0, k), (s, s, s))
        b.lathe([(0, 0.62), (0.2, 0.6), (0.42, 0.45), (0.5, 0.2), (0.52, 0.0), (0.0, 0.0)], "M_Concrete", seg=14, M=M)
        for hh in range(6):
            a = hh * math.pi / 3
            b.cyl((math.cos(a) * 0.4, math.sin(a) * 0.4, 0.25), (math.cos(a) * 0.53, math.sin(a) * 0.53, 0.25), 0.09, 0.09,
                  "M_ClothDark", seg=8, M=M)
        rng = np.random.default_rng(50 + k)
        for c in range(3):
            a = c * 2.1
            A._branch(b, M @ Vector((math.cos(a) * 0.15, math.sin(a) * 0.15, 0.55)),
                      Vector((math.cos(a) * 0.3, math.sin(a) * 0.3, 1)).normalized(),
                      0.12 * s, 0.025 * s, 2, rng, ("M_CoralPink", "M_CoralYellow", "M_CoralPurple")[c])
    b.finish(col)
    return "Prop_Bioreeftek.fbx"


def asset_mangrove(col):
    A = _h()
    rng = np.random.default_rng(61)
    b = Builder("Prop_Mangrove")
    top = Vector((0, 0, 1.3))
    b.cyl((0, 0, 0.6), top + Vector((0, 0, 1.2)), 0.12, 0.08, "M_MangroveBark", seg=8)
    for k in range(9):
        a = k * 2 * math.pi / 9 + rng.uniform(-0.2, 0.2)
        r = rng.uniform(0.7, 1.2)
        pts = A.bezier((0, 0, 0.9), (math.cos(a) * r * 0.5, math.sin(a) * r * 0.5, 1.2), (math.cos(a) * r, math.sin(a) * r, -0.2), 7)
        A.polyline_cyl(b, pts, 0.045, "M_MangroveBark", seg=6, r_end=0.03)
    for k in range(5):
        a = k * 2 * math.pi / 5
        end = top + Vector((math.cos(a) * 0.8, math.sin(a) * 0.8, 1.4 + rng.uniform(0, 0.4)))
        b.cyl(top + Vector((0, 0, 1.0)), end, 0.05, 0.03, "M_MangroveBark", seg=6)
        b.ico(rng.uniform(0.6, 0.85), "M_MangroveLeaf", loc=end + Vector((0, 0, 0.25)), subdiv=2, noise=0.25, seed=70 + k,
              scale=(1.2, 1.2, 0.7), smooth=True)
    b.ico(0.9, "M_MangroveLeaf", loc=top + Vector((0, 0, 2.6)), subdiv=2, noise=0.2, seed=79, scale=(1.3, 1.3, 0.8), smooth=True)
    b.finish(col)
    return "Prop_Mangrove.fbx"


# ================================================================ STORY NPCs
NPC_SPEC = {
    "raka": dict(file="NPC_Raka.fbx", pre="NPCRaka", shirt="M_ClothTeal", lower="M_ClothKhaki", legs="M_Skin", skirt=None,
                 belly=1.0, female=False, hat="caping"),
    "sabar": dict(file="NPC_PakSabar.fbx", pre="NPCSabar", shirt="M_Batik", lower="M_Plaid", legs="M_Skin", skirt="sarung",
                  belly=1.05, female=False, hat="peci_putih"),
    "larasati": dict(file="NPC_Larasati.fbx", pre="NPCLarasati", shirt="M_ClothNavy", lower="M_ClothNavy", legs="M_ClothNavy",
                     skirt=None, belly=0.92, female=True, hat="hijab_navy"),
    "darma": dict(file="NPC_Darma.fbx", pre="NPCDarma", shirt="M_BatikRed", lower="M_ClothDark", legs="M_ClothDark", skirt=None,
                  belly=1.3, female=False, hat="peci"),
    "sari": dict(file="NPC_MbakSari.fbx", pre="NPCSari", shirt="M_Hijab", lower="M_Batik", legs="M_Batik", skirt="long",
                 belly=0.95, female=True, hat="hijab"),
}


def _ring(x, y, z, rx, ry, seg):
    return [Vector((x + math.cos(2 * math.pi * k / seg) * rx, y + math.sin(2 * math.pi * k / seg) * ry, z)) for k in range(seg)]


def _skin(b, rows, mat, seg=12):
    """Closed tube through horizontal ellipse rings (x, y, z, rx, ry): one continuous limb or body, no ball joints."""
    return b.loft([_ring(*r, seg) for r in rows], mat, smooth=True, uv_custom=False)


def _open_wrap(b, rows, mat, seg=18):
    """Ellipse rings (z, rx, ry, cy, gap) left open toward the face (-Y); gap = half angle of the opening in degrees."""
    secs = []
    for z, rx, ry, cy, gap in rows:
        a0 = math.radians(270 + gap); a1 = math.radians(270 + 360 - gap)
        secs.append([Vector((math.cos(a) * rx, cy + math.sin(a) * ry, z))
                     for a in (a0 + (a1 - a0) * k / seg for k in range(seg + 1))])
    faces = b.loft(secs, mat, smooth=True, uv_custom=False, closed=False)
    for f in faces: f.normal_update()
    # loft winds inward for rings listed counter-clockwise and rows going up: flip so the cloth faces outward
    up = rows[-1][0] > rows[0][0]
    if up:
        import bmesh
        bmesh.ops.reverse_faces(b.bm, faces=faces)
    return faces


def asset_npc2(col, kind):
    """Story NPCs, rebuilt 2026-12-05 (user: the people looked odd): continuous torso, limbs and hips, shaped head,
    hands with thumbs and a wrapped kerudung instead of stacked cylinders and balls. Front = -Y, feet at z 0."""
    A = _h(); T = A.T
    sp = NPC_SPEC[kind]; pre = sp["pre"]; belly = sp["belly"]; fem = sp["female"]
    sw = 0.9 if fem else 1.0          # shoulder / hip width
    shirt, lower, skirt = sp["shirt"], sp["lower"], sp["skirt"]
    b = Builder(pre + "_Body")

    # ---- legs and feet
    shorts = kind == "raka"
    for s in (1, -1):
        x = s * 0.095 * sw
        if skirt is None:
            if shorts:
                _skin(b, [(x, 0, 0.47, 0.072, 0.078), (x, 0, 0.66, 0.084, 0.09), (x * 0.92, 0, 0.90, 0.094, 0.10)], lower)
                _skin(b, [(x, 0.005, 0.09, 0.037, 0.04), (x, 0.012, 0.31, 0.058, 0.064), (x, 0, 0.50, 0.054, 0.058)], "M_Skin")
            else:
                _skin(b, [(x, 0.005, 0.09, 0.052, 0.056), (x, 0.008, 0.31, 0.062, 0.068), (x, 0, 0.50, 0.068, 0.072),
                          (x, 0, 0.68, 0.082, 0.087), (x * 0.92, 0, 0.90, 0.095, 0.10)], lower)
        else:
            _skin(b, [(x, 0.005, 0.07, 0.036, 0.04), (x, 0.005, 0.36, 0.05, 0.054)], "M_Skin")
        if kind in ("larasati", "darma"):     # closed shoes
            b.sphere((0.058, 0.125, 0.05), "M_ClothDark", loc=(x, -0.035, 0.048), seg=12, rings=8)
        else:                                  # sandals: bare foot on a sole
            b.sphere((0.047, 0.11, 0.036), "M_Skin", loc=(x, -0.032, 0.054), seg=12, rings=8)
            b.box((0.105, 0.24, 0.022), "M_ClothDark", loc=(x, -0.03, 0.013), bevel=0.01, smooth=True)
            b.box((0.1, 0.022, 0.012), "M_ClothDark", loc=(x, -0.055, 0.09), bevel=0.004)

    # ---- hips, sarung or long kain
    bw = 1.0 + max(0.0, belly - 1.0) * 0.4     # hips grow far less than the belly
    if skirt == "sarung":
        _skin(b, [(0, 0, 0.23, 0.17, 0.122), (0, 0, 0.55, 0.168, 0.12), (0, 0, 0.90, 0.176 * bw, 0.132 * bw),
                  (0, 0, 1.00, 0.165 * bw, 0.128 * bw)], lower, seg=18)
        _skin(b, [(0, -0.002, 0.945, 0.183 * bw, 0.14 * bw), (0, -0.002, 1.005, 0.174 * bw, 0.137 * bw)], lower, seg=18)  # roll
    elif skirt == "long":
        _skin(b, [(0, 0, 0.09, 0.2, 0.15), (0, 0, 0.45, 0.17, 0.128), (0, 0, 0.82, 0.18, 0.132), (0, 0, 1.00, 0.148, 0.11)],
              lower, seg=20)
        # apron: a curved panel lying on the front of the kain
        secs = []
        for z, rx, ry in ((0.45, 0.17, 0.128), (0.82, 0.18, 0.132), (1.00, 0.148, 0.11), (1.03, 0.148, 0.11)):
            secs.append([Vector((math.cos(a) * (rx + 0.012), math.sin(a) * (ry + 0.012), z))
                         for a in (math.radians(228 + 84 * k / 8) for k in range(9))])
        apron = b.loft(secs, "M_ClothWhite", smooth=True, uv_custom=False, closed=False)
        import bmesh
        bmesh.ops.reverse_faces(b.bm, faces=apron)
    else:
        _skin(b, [(0, 0, 0.80, 0.15 * sw, 0.10), (0, 0, 0.87, 0.18 * sw * bw, 0.125 * bw),
                  (0, 0, 0.99, 0.162 * sw * bw, 0.118 * bw)], lower, seg=18)

    # ---- torso: waist, chest, sloping shoulders
    waist = 0.152 * belly
    _skin(b, [(0, -0.012 * (belly - 1) * 4, 0.96, waist * sw, 0.11 * belly),
              (0, -0.02 * max(0.0, belly - 1) * 4, 1.09, 0.16 * belly * sw, 0.115 * belly * (1.1 if belly > 1.1 else 1.0)),
              (0, -0.004, 1.24, 0.188 * sw * (1 + (belly - 1) * 0.3), 0.122),
              (0, 0, 1.34, 0.205 * sw, 0.112),
              (0, 0.004, 1.41, 0.175 * sw, 0.092),
              (0, 0.006, 1.455, 0.085, 0.07)], shirt, seg=18)
    if not skirt:      # belt
        _skin(b, [(0, -0.005, 0.965, 0.158 * sw * bw, 0.117 * bw), (0, -0.005, 1.0, 0.158 * sw * bw, 0.117 * bw)],
              "M_Wood" if kind == "raka" else "M_ClothDark", seg=18)
    _skin(b, [(0, 0.004, 1.43, 0.05, 0.05), (0, 0.0, 1.53, 0.044, 0.046), (0, 0.0, 1.60, 0.046, 0.05)], "M_Skin")   # neck
    if not fem:        # collar flaps
        for s in (1, -1):
            b.box((0.062, 0.01, 0.022), shirt, loc=(s * 0.036, -0.074, 1.437), rot=(math.radians(-24), s * math.radians(38), 0),
                  bevel=0.003, smooth=True)

    # ---- arms: one piece from the shoulder to the wrist, hands with a thumb
    long_sleeve = fem
    reach = 1.0 + max(0.0, belly - 1.0) * 0.55
    for s in (1, -1):
        w = s * sw * reach
        upper = [(w * 0.262, -0.004, 1.12, 0.043, 0.045), (w * 0.238, 0.0, 1.25, 0.05, 0.053),
                 (w * 0.205, 0.002, 1.35, 0.063, 0.062), (w * 0.155, 0.004, 1.40, 0.052, 0.05)]
        fore = [(w * 0.285, -0.06, 0.875, 0.027, 0.029), (w * 0.278, -0.03, 0.99, 0.038, 0.041),
                (w * 0.262, -0.004, 1.12, 0.043, 0.045)]
        _skin(b, upper, shirt)
        _skin(b, fore, shirt if long_sleeve else "M_Skin")
        if not long_sleeve:     # sleeve hem
            _skin(b, [(w * 0.264, -0.006, 1.108, 0.05, 0.052), (w * 0.26, -0.003, 1.145, 0.05, 0.052)], shirt)
        b.sphere((0.026, 0.037, 0.058), "M_Skin", loc=(w * 0.288, -0.07, 0.825), seg=10, rings=8)
        b.cyl((w * 0.28, -0.083, 0.855), (w * 0.268, -0.108, 0.815), 0.014, 0.01, "M_Skin", seg=6)

    if kind == "larasati":     # PSDKP uniform: epaulettes, chest badge, pocket flaps, button line
        for s in (1, -1):
            b.box((0.09, 0.055, 0.012), "M_ClothDark", loc=(s * 0.135, 0, 1.425), rot=(0, s * math.radians(24), 0), bevel=0.004)
            b.box((0.022, 0.057, 0.014), "M_PaintYellow", loc=(s * 0.135, 0, 1.427), rot=(0, s * math.radians(24), 0))
            b.box((0.075, 0.012, 0.018), "M_ClothDark", loc=(s * 0.075, -0.121, 1.27), bevel=0.003)
        b.box((0.042, 0.012, 0.03), "M_PaintYellow", loc=(0.085, -0.122, 1.31), bevel=0.006)
        b.box((0.014, 0.01, 0.3), "M_ClothDark", loc=(0, -0.121, 1.15))
        b.box((0.055, 0.012, 0.035), "M_PaintYellow", loc=(0, -0.122, 0.982), bevel=0.004)
    b.finish(col)

    # ---- head
    h = Builder(pre + "_Head"); hz = 1.56
    _skin(h, [(0, -0.028, 1.562, 0.03, 0.028), (0, -0.016, 1.585, 0.064, 0.07), (0, -0.004, 1.63, 0.09, 0.096),
              (0, 0.0, 1.68, 0.102, 0.108), (0, 0.003, 1.735, 0.1, 0.108), (0, 0.006, 1.78, 0.079, 0.087),
              (0, 0.006, 1.802, 0.04, 0.044)], "M_Skin", seg=18)
    _skin(h, [(0, -0.115, 1.636, 0.017, 0.012), (0, -0.112, 1.652, 0.019, 0.018), (0, -0.103, 1.70, 0.008, 0.009)],
          "M_Skin", seg=8)   # nose
    for s in (1, -1):
        h.sphere((0.015, 0.007, 0.01), "M_ClothWhite", loc=(s * 0.038, -0.1035, 1.69), seg=10, rings=6)
        h.sphere((0.009, 0.006, 0.0095), "M_Eye", loc=(s * 0.037, -0.109, 1.69), seg=8, rings=6)
        h.box((0.042, 0.01, 0.0085), "M_Hair", loc=(s * 0.039, -0.1065, 1.713), rot=(0, -s * math.radians(3), 0), bevel=0.003)
        h.sphere((0.014, 0.024, 0.03), "M_Skin", loc=(s * 0.101, 0.006, 1.672), seg=8, rings=6)
    h.sphere((0.027, 0.007, 0.0065), "M_PaintRed" if fem else "M_Wood", loc=(0, -0.1015, 1.612), seg=10, rings=6)   # mouth

    hat = sp["hat"]
    if hat in ("caping", "peci", "peci_putih"):
        hair = "M_PlasticWhite" if hat == "peci_putih" else "M_Hair"
        _open_wrap(h, [(1.64, 0.099, 0.107, 0.004, 100), (1.70, 0.108, 0.115, 0.004, 78),
                       (1.745, 0.107, 0.116, 0.004, 52)], hair)
        _skin(h, [(0, 0.004, 1.745, 0.107, 0.116), (0, 0.008, 1.79, 0.086, 0.094), (0, 0.008, 1.815, 0.04, 0.045)], hair, seg=18)
    if hat == "caping":
        h.lathe([(0, 0.012), (0.30, 0.0), (0.29, 0.016), (0.16, 0.09), (0.045, 0.155), (0, 0.168)], "M_Straw", seg=24,
                M=T((0, 0.008, 1.763)))
    elif hat in ("peci", "peci_putih"):
        cap = "M_ClothDark" if hat == "peci" else "M_ClothWhite"
        _skin(h, [(0, 0.004, 1.752, 0.112, 0.12), (0, 0.006, 1.826, 0.104, 0.112), (0, 0.006, 1.84, 0.085, 0.092)], cap, seg=20)
        beard = "M_Hair" if hat == "peci" else "M_PlasticWhite"
        for s in (1, -1):     # moustache
            h.sphere((0.026, 0.01, 0.0085), beard, loc=(s * 0.022, -0.108, 1.627), rot=(0, s * math.radians(14), 0), seg=8, rings=6)
        if hat == "peci_putih":    # short white beard around the chin
            _skin(h, [(0, -0.054, 1.535, 0.03, 0.026), (0, -0.045, 1.565, 0.06, 0.052), (0, -0.044, 1.595, 0.07, 0.056)],
                  beard, seg=14)
    else:
        m = "M_HijabNavy" if hat == "hijab_navy" else "M_Hijab"
        # crown, then the wrap with an oval face opening, closed again under the chin and draped over the shoulders
        _skin(h, [(0, 0.008, 1.742, 0.121, 0.128), (0, 0.012, 1.795, 0.104, 0.11), (0, 0.014, 1.828, 0.06, 0.066),
                  (0, 0.014, 1.84, 0.02, 0.022)], m, seg=20)
        _open_wrap(h, [(1.578, 0.098, 0.108, 0.004, 22), (1.61, 0.11, 0.12, 0.006, 45), (1.66, 0.12, 0.128, 0.008, 54),
                       (1.71, 0.123, 0.13, 0.008, 52), (1.742, 0.121, 0.128, 0.008, 40)], m)
        _skin(h, [(0, -0.004, 1.30, 0.19 if not fem else 0.2, 0.135), (0, 0.0, 1.38, 0.205, 0.13),
                  (0, 0.004, 1.45, 0.14, 0.108), (0, 0.004, 1.52, 0.09, 0.098), (0, 0.004, 1.578, 0.098, 0.108)], m, seg=22)
    h.finish(col, origin=(0, 0, hz))
    return sp["file"]


ASSETS = {
    "fuel": asset_fuel, "penadah": asset_penadah,
    "kerapu": asset_kerapu, "tenggiri": asset_tenggiri, "tongkol": asset_tongkol, "ekorkuning": asset_ekorkuning,
    "napoleon": asset_napoleon, "cumi": asset_cumi, "manta": asset_manta, "dolphin": asset_dolphin,
    "sorting_table": asset_sorting_table, "ghostnet": asset_ghostnet, "bioreeftek": asset_bioreeftek, "mangrove": asset_mangrove,
    "npc_raka": lambda c: asset_npc2(c, "raka"), "npc_sabar": lambda c: asset_npc2(c, "sabar"),
    "npc_larasati": lambda c: asset_npc2(c, "larasati"), "npc_darma": lambda c: asset_npc2(c, "darma"),
    "npc_sari": lambda c: asset_npc2(c, "sari"),
}
