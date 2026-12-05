"""
Dermaga Lestari - priority-A species and handheld fishing gear from Docs/09 (real Indonesian species).
  Fish_Cakalang      Katsuwonus pelamis    skipjack, belly stripes              1 m nominal, faces -Y (-> Unity +Z)
  Fish_Kuwe          Caranx ignobilis      giant trevally, deep body, scutes    1 m nominal
  Fish_Baronang      Siganus guttatus      rabbitfish, olive with golden spots  1 m nominal
  Fish_Kakatua       Scarus sp.            parrotfish, beak, big scales         1 m nominal
  Fish_LobsterPasir  Panulirus homarus     spiny lobster (no claws)             1 m body length (antennae extra)
  Fish_Rajungan      Portunus pelagicus    blue swimming crab                   1 m carapace width incl. spines
  Gear_PancingUlur   handline spool (kenur) + leader, sinker, hook             real size ~0.15 m
  Gear_JigCumi       squid jig (egi) with umbrella hooks                        real size ~0.10 m
  Gear_Serok         landing net                                                real size ~1.4 m
  Gear_Ganco         gaff                                                       real size ~1.4 m
Fish keep the project convention: separate `<Pre>_Tail` object (animated by FishSwimmer). Crustaceans are one mesh.
Registered in dl_assets via TEXTURES / MATS / ASSETS / BLEND_GROUPS.
"""
import math
import bpy
import numpy as np
from mathutils import Vector
import dl_lib as L
from dl_lib import Builder


def _h():
    import dl_assets as A   # late import (circular-safe)
    return A


def _d():
    import dl_assets_docs as D
    return D


# ================================================================ TEXTURES
def tex_cakalang():
    u, v = L.uv_grid()
    around = 1 - np.abs(v - 0.5) * 2
    alb, h = L.tex_fish((0.10, 0.16, 0.40), (0.88, 0.90, 0.94), 71)
    for k in range(4):   # 4 dark longitudinal stripes on the lower flank
        band = (np.abs(around - (0.1 + k * 0.08)) < 0.018) & (u > 0.18) & (u < 0.9)
        alb = np.where(band[..., None], alb * 0.4, alb)
    return np.clip(alb, 0, 1), h


def tex_kuwe():
    u, v = L.uv_grid()
    around = 1 - np.abs(v - 0.5) * 2
    alb, h = L.tex_fish((0.30, 0.34, 0.40), (0.84, 0.86, 0.88), 72)
    speck = (L.voronoi(L.TEX_SIZE, 260, 72)[0] < 0.01) & (around > 0.6)
    alb = np.where(speck[..., None], alb * 0.35, alb)
    scutes = (np.abs(around - 0.5) < 0.03) & (u > 0.6)
    alb = np.where(scutes[..., None], alb * 0.7, alb)
    return np.clip(alb, 0, 1), h


def tex_baronang():
    u, v = L.uv_grid()
    around = 1 - np.abs(v - 0.5) * 2
    alb, h = L.tex_fish((0.42, 0.45, 0.28), (0.86, 0.85, 0.70), 73)
    d = L.voronoi(L.TEX_SIZE, 180, 73)[0]
    spots = d < 0.022
    alb = np.where(spots[..., None], L.lerp(alb, (0.95, 0.72, 0.25), 0.75), alb)
    blotch = (np.sqrt(((u - 0.72) * 3) ** 2 + ((around - 0.82) * 5) ** 2) < 0.35)
    alb = np.where(blotch[..., None], L.lerp(alb, (1.0, 0.85, 0.2), 0.7), alb)
    return np.clip(alb, 0, 1), h


def tex_kakatua():
    u, v = L.uv_grid()
    around = 1 - np.abs(v - 0.5) * 2
    base = L.lerp((0.38, 0.80, 0.70), (0.10, 0.58, 0.55), L.smooth(around, 0.3, 0.7))
    d, e, cid = L.voronoi(L.TEX_SIZE, 160, 74, aspect=(1.0, 0.6))
    rim = e < 0.008
    alb = np.where(rim[..., None], L.lerp(base, (0.95, 0.45, 0.6), 0.75), base)
    head = (u < 0.2) & (np.sin(v * 50 + u * 20) > 0.6)
    alb = np.where(head[..., None], L.lerp(alb, (0.98, 0.55, 0.35), 0.6), alb)
    return np.clip(alb, 0, 1), (1 - rim) * 0.6


def tex_lobster():
    n = L.fbm(L.TEX_SIZE, 6, 6, 4, 75)
    alb = L.lerp((0.20, 0.28, 0.20), (0.42, 0.40, 0.24), n)
    d = L.voronoi(L.TEX_SIZE, 240, 75)[0]
    dots = d < 0.012
    alb = np.where(dots[..., None], L.lerp(alb, (0.95, 0.92, 0.85), 0.85), alb)
    band = L.fbm(L.TEX_SIZE, 2, 16, 2, 76) > 0.62
    alb = np.where(band[..., None], L.lerp(alb, (0.55, 0.25, 0.15), 0.5), alb)
    return np.clip(alb, 0, 1), n * 0.5 - dots * 0.2


def tex_crab():
    n = L.fbm(L.TEX_SIZE, 5, 5, 4, 77)
    alb = L.lerp((0.16, 0.34, 0.68), (0.28, 0.48, 0.82), n)
    d, e, cid = L.voronoi(L.TEX_SIZE, 120, 77)
    blot = (np.random.default_rng(77).random(120)[cid] > 0.55) & (d < 0.05)
    alb = np.where(blot[..., None], L.lerp(alb, (0.92, 0.94, 0.98), 0.8), alb)
    return np.clip(alb, 0, 1), n * 0.4


TEXTURES = {
    "T_FishCakalang": tex_cakalang,
    "T_FishKuwe": tex_kuwe,
    "T_FishBaronang": tex_baronang,
    "T_FishKakatua": tex_kakatua,
    "T_LobsterShell": tex_lobster,
    "T_CrabShell": tex_crab,
    "T_JigCloth": lambda: L.tex_stripes_fabric((1.0, 0.42, 0.12), (1.0, 0.78, 0.30), 14, 78),
}

# name: (texture, tint, metallic, smoothness, tile_m, emission)
MATS = {
    "M_FishCakalang": ("T_FishCakalang", (1, 1, 1), 0.3, 0.75, 1.0, None),
    "M_FishKuwe": ("T_FishKuwe", (1, 1, 1), 0.35, 0.75, 1.0, None),
    "M_FishBaronang": ("T_FishBaronang", (1, 1, 1), 0.1, 0.6, 1.0, None),
    "M_FishKakatua": ("T_FishKakatua", (1, 1, 1), 0.05, 0.6, 1.0, None),
    "M_FinKuwe": ("T_Fin", (0.32, 0.36, 0.42), 0, 0.4, 0.25, None),
    "M_FinBaronang": ("T_Fin", (0.85, 0.75, 0.35), 0, 0.4, 0.25, None),
    "M_FinKakatua": ("T_Fin", (0.95, 0.55, 0.65), 0, 0.4, 0.25, None),
    "M_Beak": (None, (0.93, 0.92, 0.86), 0, 0.55, 1.0, None),
    "M_LobsterShell": ("T_LobsterShell", (1, 1, 1), 0.05, 0.55, 0.5, None),
    "M_CrabShell": ("T_CrabShell", (1, 1, 1), 0.05, 0.6, 0.6, None),
    "M_JigCloth": ("T_JigCloth", (1, 1, 1), 0, 0.35, 0.05, None),
    "M_FishLine": (None, (0.55, 0.85, 0.65), 0, 0.8, 1.0, None),
}


# ================================================================ FISH
def _edge(prof, y, top=True):
    """Body top (or bottom) z at body position y (-0.5 snout .. 0.5 tail), same maths as dl_assets.fish_body."""
    A = _h()
    t2 = min(1.0, max(0.0, y + 0.5)) ** 0.9
    h = A.interp(t2, *prof['h']); c = A.interp(t2, *prof['c'])
    return c + h if top else c - h


def fin_on_body(prof, y0, y1, heights, top=True, sink=0.012, n=8):
    """Fin polygon whose base follows the body outline from y0 to y1 (so it never floats).
    heights: fin height profile sampled evenly from y0 to y1 (interpolated to n points)."""
    sgn = 1 if top else -1
    ys = [y0 + (y1 - y0) * i / (n - 1) for i in range(n)]
    hs = [float(np.interp(i / (n - 1), np.linspace(0, 1, len(heights)), heights)) for i in range(n)]
    outer = [(y, _edge(prof, y, top) + sgn * hh) for y, hh in zip(ys, hs)]
    base = [(y, _edge(prof, y, top) - sgn * sink) for y in reversed(ys)]
    return outer + base


SICKLE_BIG =[(0, 0.02), (0.12, 0.15), (0.26, 0.32), (0.2, 0.1), (0.15, 0), (0.2, -0.1), (0.26, -0.32), (0.12, -0.15), (0, -0.02)]


def asset_cakalang(col):
    D = _d()
    prof = dict(h=([0, .1, .35, .65, .9, 1], [.035, .13, .17, .12, .04, .02]),
                w=([0, .2, .45, .9, 1], [.035, .11, .12, .035, .02]), c=([0, 1], [0, 0]), e=0.75)
    fins = [([(-0.12, 0), (-0.07, 0.11), (0.02, 0.02), (0.05, 0)], 0.16), ([(0.1, 0), (0.13, 0.08), (0.18, 0)], 0.13),
            ([(0.12, 0), (0.15, -0.08), (0.2, 0)], -0.12)]
    for k in range(7):
        yy = 0.22 + k * 0.032
        fins.append(([(yy, 0), (yy + 0.014, 0.024), (yy + 0.024, 0)], 0.1 - k * 0.011))
        fins.append(([(yy, 0), (yy + 0.014, -0.024), (yy + 0.024, 0)], -0.1 + k * 0.011))
    D.make_fish(col, "Cakalang", prof, "M_FishCakalang", "M_FinHiu", fins, (-0.4, 0.035, 0.055, 0.025), D.SICKLE,
                [(0, 0), (0.05, 0.02), (0.15, 0.05), (0.04, 0.04)], 0.3)
    return "Fish_Cakalang.fbx"


def asset_kuwe(col):
    D = _d()
    prof = dict(h=([0, .06, .2, .45, .75, .92, 1], [.05, .17, .26, .22, .09, .035, .03]),
                w=([0, .25, .6, 1], [.03, .07, .065, .02]), c=([0, .15, 1], [-.02, .02, 0]), e=0.9)
    fins = [(fin_on_body(prof, -0.13, -0.02, [0.0, 0.06, 0.04, 0.0]), 0),
            (fin_on_body(prof, 0.02, 0.35, [0.0, 0.14, 0.06, 0.03, 0.02, 0.0]), 0),
            (fin_on_body(prof, 0.04, 0.35, [0.0, 0.13, 0.05, 0.03, 0.02, 0.0], top=False), 0)]

    def scutes(b):
        for k in range(8):   # bony scutes along the rear lateral line
            y = 0.2 + k * 0.03
            for s in (1, -1):
                b.box((0.008, 0.026, 0.014), "M_FinKuwe", loc=(s * 0.036, y, 0.0))
    D.make_fish(col, "Kuwe", prof, "M_FishKuwe", "M_FinKuwe", fins, (-0.38, 0.07, 0.05, 0.026), SICKLE_BIG,
                [(0, 0), (0.06, 0.02), (0.18, 0.05), (0.04, 0.04)], 0.3, extra=scutes)
    return "Fish_Kuwe.fbx"


def asset_baronang(col):
    D = _d()
    prof = dict(h=([0, .1, .3, .6, .85, 1], [.04, .17, .23, .2, .1, .04]),
                w=([0, .25, .6, 1], [.025, .055, .05, .018]), c=([0, .2, 1], [0, .01, 0]), e=0.95)
    spiny = [0.0] + [0.07 + 0.015 * (k % 2) for k in range(13)] + [0.05, 0.0]   # long spiny dorsal (venomous spines)
    fins = [(fin_on_body(prof, -0.26, 0.38, spiny, n=16), 0),
            (fin_on_body(prof, -0.05, 0.36, [0.0, 0.07, 0.06, 0.05, 0.0], top=False), 0)]
    D.make_fish(col, "Baronang", prof, "M_FishBaronang", "M_FinBaronang", fins, (-0.38, 0.045, 0.045, 0.025),
                D.ROUND, [(0, 0), (0.05, 0.02), (0.1, 0.1), (0.02, 0.05)], 0.28)
    return "Fish_Baronang.fbx"


def asset_kakatua(col):
    D = _d()
    prof = dict(h=([0, .1, .35, .7, 1], [.06, .17, .2, .15, .06]),
                w=([0, .25, .6, 1], [.04, .085, .08, .03]), c=([0, 1], [0, 0]), e=0.9)
    fins = [(fin_on_body(prof, -0.22, 0.34, [0.0, 0.05, 0.05, 0.05, 0.04, 0.0], n=12), 0),
            (fin_on_body(prof, 0.05, 0.33, [0.0, 0.05, 0.04, 0.0], top=False), 0)]

    def beak(b):   # fused teeth "beak" that scrapes algae off coral
        b.sphere((0.045, 0.04, 0.03), "M_Beak", loc=(0, -0.49, 0.012))
        b.sphere((0.04, 0.035, 0.025), "M_Beak", loc=(0, -0.488, -0.025))
    D.make_fish(col, "Kakatua", prof, "M_FishKakatua", "M_FinKakatua", fins, (-0.36, 0.06, 0.06, 0.024), D.FORK,
                [(0, 0), (0.07, 0.03), (0.14, 0.12), (0.02, 0.06)], 0.3, extra=beak)
    return "Fish_Kakatua.fbx"


# ================================================================ CRUSTACEANS
def asset_lobster(col):
    A = _h()
    b = Builder("LobsterPasir")
    m = "M_LobsterShell"
    # carapace (cephalothorax) with spines, head toward -Y
    b.sphere((0.1, 0.2, 0.085), m, loc=(0, -0.3, 0.08), seg=16, rings=10)
    for k in range(9):
        y = -0.44 + k * 0.035
        for s in (1, -1):
            x = s * (0.04 + 0.025 * (k % 2))
            b.cyl((x, y, 0.15), (x * 1.1, y - 0.01, 0.185), 0.01, 0.0015, m, seg=5)
    for s in (1, -1):   # big horns over the eyes
        b.cyl((s * 0.035, -0.46, 0.13), (s * 0.06, -0.53, 0.2), 0.02, 0.002, m, seg=6)
        b.sphere(0.016, "M_Eye", loc=(s * 0.03, -0.5, 0.11))
    # abdomen: 6 segments tapering to the tail fan
    for i in range(6):
        y = -0.08 + i * 0.075
        w = 0.085 - i * 0.008
        b.sphere((w, 0.05, 0.05 - i * 0.003), m, loc=(0, y, 0.06 - i * 0.004), seg=14, rings=8)
    for a, ln in ((0.0, 0.13), (0.45, 0.12), (-0.45, 0.12), (0.85, 0.1), (-0.85, 0.1)):   # tail fan (telson + uropods)
        # prism is drawn in local XZ; -90 deg about X lays it flat (2nd coord -> +Y), then spin about Z
        b.prism([(0, 0), (0.035, ln * 0.7), (0, ln), (-0.035, ln * 0.7)], 0.008, m,
                M=A.T((0, 0.38, 0.045), (-math.pi / 2, 0, -a)))
    # long thick antennae + short antennules
    for s in (1, -1):
        pts = [Vector((s * 0.05, -0.47, 0.1)), Vector((s * 0.16, -0.7, 0.16)), Vector((s * 0.3, -0.95, 0.2)),
               Vector((s * 0.42, -1.15, 0.2)), Vector((s * 0.5, -1.3, 0.16))]
        A.polyline_cyl(b, pts, 0.02, m, seg=6, r_end=0.004)
        pts = [Vector((s * 0.02, -0.49, 0.09)), Vector((s * 0.05, -0.6, 0.12)), Vector((s * 0.09, -0.7, 0.13))]
        A.polyline_cyl(b, pts, 0.008, m, seg=5, r_end=0.002)
    # 5 pairs of walking legs (spiny lobsters have no big claws)
    for k in range(5):
        y = -0.4 + k * 0.06
        for s in (1, -1):
            pts = [Vector((s * 0.08, y, 0.04)), Vector((s * 0.2, y - 0.03, 0.0)), Vector((s * 0.26, y - 0.05, -0.1))]
            A.polyline_cyl(b, pts, 0.011, m, seg=5, r_end=0.004)
    b.finish(col)
    return "Fish_LobsterPasir.fbx"


def asset_rajungan(col):
    A = _h()
    b = Builder("Rajungan")
    m = "M_CrabShell"
    b.sphere((0.36, 0.2, 0.07), m, loc=(0, 0, 0.06), seg=20, rings=10)
    for s in (1, -1):   # long lateral spines (carapace width incl. spines = 1 m)
        b.cyl((s * 0.33, -0.02, 0.07), (s * 0.5, 0.0, 0.08), 0.025, 0.002, m, seg=6)
        for k in range(8):   # teeth along the front edge
            a = math.radians(15 + k * 9)
            p = Vector((s * 0.34 * math.sin(a), -0.19 * math.cos(a) * 1.0, 0.07))
            b.cyl(p, p + Vector((s * 0.02, -0.03, 0.0)), 0.012, 0.001, m, seg=5)
        b.cyl((s * 0.05, -0.18, 0.08), (s * 0.06, -0.22, 0.1), 0.008, 0.008, m, seg=5)   # eye stalk
        b.sphere(0.014, "M_Eye", loc=(s * 0.06, -0.225, 0.105))
        # cheliped (arm + claw) reaching forward
        pts = [Vector((s * 0.2, -0.12, 0.04)), Vector((s * 0.42, -0.3, 0.06)), Vector((s * 0.3, -0.52, 0.07))]
        A.polyline_cyl(b, pts, 0.025, m, seg=7, r_end=0.03)
        tip = Vector((s * 0.3, -0.52, 0.07))
        b.cyl(tip, tip + Vector((s * -0.05, -0.17, 0.0)), 0.03, 0.004, m, seg=7)      # fixed finger
        b.cyl(tip + Vector((0, 0, 0.02)), tip + Vector((s * -0.08, -0.15, 0.03)), 0.022, 0.003, m, seg=7)  # dactyl
        # 3 walking legs + swimming paddle
        for k in range(3):
            y = -0.06 + k * 0.07
            pts = [Vector((s * 0.25, y, 0.03)), Vector((s * 0.45, y + 0.05, 0.02)), Vector((s * 0.55, y + 0.12, -0.06))]
            A.polyline_cyl(b, pts, 0.013, m, seg=5, r_end=0.003)
        pts = [Vector((s * 0.2, 0.14, 0.03)), Vector((s * 0.35, 0.25, 0.03)), Vector((s * 0.42, 0.32, 0.03))]
        A.polyline_cyl(b, pts, 0.014, m, seg=5)
        b.sphere((0.06, 0.04, 0.008), m, loc=(s * 0.46, 0.36, 0.03))
    b.finish(col)
    return "Fish_Rajungan.fbx"


# ================================================================ HANDHELD GEAR (real scale)
def asset_pancing_ulur(col):
    A = _h()
    b = Builder("Gear_PancingUlur")
    prof = [(0, 0), (0.075, 0), (0.075, 0.008), (0.05, 0.012), (0.05, 0.032), (0.075, 0.036), (0.075, 0.044), (0, 0.044)]
    b.lathe(prof, "M_PlasticOrange", seg=24)
    b.cyl((0, 0, 0.012), (0, 0, 0.032), 0.062, 0.062, "M_FishLine", seg=24)       # wound line
    A.polyline_cyl(b, [Vector((0.06, 0.0, 0.026)), Vector((0.16, 0.05, 0.012)), Vector((0.26, 0.03, 0.004)),
                       Vector((0.34, 0.0, 0.004))], 0.002, "M_FishLine", seg=4)
    b.sphere((0.01, 0.018, 0.01), "M_MetalDark", loc=(0.34, 0.0, 0.01))           # sinker (timah)
    b.torus(0.012, 0.0015, "M_MetalDark", loc=(0.37, 0.0, 0.012), rot=(math.pi / 2, 0, 0), seg=10, ring=4, arc=math.pi * 1.4)
    b.finish(col)
    return "Gear_PancingUlur.fbx"


def asset_jig_cumi(col):
    A = _h()
    b = Builder("Gear_JigCumi")
    b.sphere((0.012, 0.045, 0.014), "M_JigCloth", loc=(0, 0, 0.016), seg=12, rings=8)
    for s in (1, -1):
        b.sphere(0.005, "M_EyeWhite", loc=(s * 0.009, -0.03, 0.022))
        b.sphere(0.003, "M_Eye", loc=(s * 0.011, -0.031, 0.022))
        b.prism([(0, 0), (0.012, 0.01), (0.004, 0.018)], 0.002, "M_PlasticOrange", M=A.T((s * 0.01, -0.005, 0.018), (0, s * 0.4, 0)))
    b.box((0.01, 0.018, 0.006), "M_MetalDark", loc=(0, -0.03, 0.004), rot=(0.25, 0, 0))   # lead sinker under the head
    b.cyl((0, -0.045, 0.018), (0, -0.06, 0.02), 0.002, 0.002, "M_MetalDark", seg=5)       # line eye
    for row, (y, r) in enumerate(((0.048, 0.006), (0.054, 0.009))):                       # umbrella hook crown
        for k in range(8):
            a = k * math.tau / 8 + row * 0.2
            p0 = Vector((math.cos(a) * 0.003, y, 0.016 + math.sin(a) * 0.003))
            p1 = Vector((math.cos(a) * r, y + 0.006, 0.016 + math.sin(a) * r))
            b.cyl(p0, p1, 0.0007, 0.0004, "M_MetalDark", seg=4, caps=False)
    b.finish(col)
    return "Gear_JigCumi.fbx"


def asset_serok(col):
    b = Builder("Gear_Serok")
    b.torus(0.22, 0.008, "M_MetalDark", loc=(0, 0, 0.012), seg=24, ring=5)
    b.sphere((0.21, 0.21, 0.05), "M_Net", loc=(0, 0, 0.03), seg=16, rings=6)
    b.cyl((0, 0.22, 0.012), (0, 1.25, 0.02), 0.014, 0.014, "M_MetalDark", seg=8)
    b.cyl((0, 1.0, 0.02), (0, 1.27, 0.02), 0.019, 0.019, "M_Rubber", seg=8)
    b.finish(col)
    return "Gear_Serok.fbx"


def asset_ganco(col):
    A = _h()
    b = Builder("Gear_Ganco")
    b.cyl((0, 0.0, 0.018), (0, 1.35, 0.018), 0.016, 0.016, "M_WoodDark", seg=8)
    b.cyl((0, 1.05, 0.018), (0, 1.36, 0.018), 0.021, 0.021, "M_Rubber", seg=8)
    b.cyl((0, -0.06, 0.018), (0, 0.04, 0.018), 0.018, 0.018, "M_MetalDark", seg=8)   # ferrule
    A.polyline_cyl(b, [Vector((0, -0.05, 0.018)), Vector((0, -0.16, 0.018)), Vector((0.05, -0.22, 0.018)),
                       Vector((0.11, -0.18, 0.018)), Vector((0.12, -0.11, 0.018))], 0.007, "M_MetalDark", seg=6, r_end=0.002)
    b.finish(col)
    return "Gear_Ganco.fbx"


# ================================================================ OTHER FISHERMEN'S BOATS (ambient traffic, 2026-11-29)
def _fisher(b, loc, yaw, shirt, sitting=True, arms_to=None):
    """Low-poly fisherman with a caping (conical straw hat). loc = seat point; faces -Y rotated by yaw.
    Rounded torso, tapered limbs and a face (2026-12-05: the old box figure looked like a stack of crates)."""
    A = _h(); T = A.T
    M = T(loc, (0, 0, yaw))
    hip = 0.0 if sitting else 0.45

    def tube(pts, radii, mat, seg=8):
        for i in range(len(pts) - 1):
            b.cyl(M @ Vector(pts[i]), M @ Vector(pts[i + 1]), radii[i], radii[i + 1], mat, seg=seg, caps=False)
        for p, r in zip(pts[1:-1], radii[1:-1]):
            b.sphere(r, mat, loc=M @ Vector(p), seg=seg, rings=5)

    for s in (1, -1):
        x = s * 0.085
        if sitting:     # thighs forward, shins down
            tube([(x, 0.02, 0.07), (x, -0.32, 0.09), (x, -0.36, -0.24)], [0.08, 0.062, 0.042], "M_ClothNavy")
            b.sphere((0.045, 0.09, 0.035), "M_Skin", M=M @ T((x, -0.4, -0.25)), seg=8, rings=5)
        else:
            tube([(x, 0, 0.47), (x, -0.01, 0.22), (x, 0, -0.02)], [0.082, 0.058, 0.044], "M_ClothNavy")
            b.sphere((0.048, 0.1, 0.04), "M_Skin", M=M @ T((x, -0.04, -0.02)), seg=8, rings=5)
    rings = ((hip + 0.04, 0.14, 0.10), (hip + 0.20, 0.135, 0.095), (hip + 0.40, 0.17, 0.11), (hip + 0.52, 0.175, 0.095),
             (hip + 0.575, 0.07, 0.06))
    b.loft([[Vector((math.cos(a) * rx, math.sin(a) * ry, z)) for a in (2 * math.pi * k / 12 for k in range(12))]
            for z, rx, ry in rings], shirt, smooth=True, uv_custom=False, M=M)
    tube([(0, 0, hip + 0.55), (0, -0.01, hip + 0.63)], [0.04, 0.04], "M_Skin")
    b.sphere((0.088, 0.095, 0.11), "M_Skin", M=M @ T((0, -0.015, hip + 0.70)), seg=12, rings=8)
    b.sphere(0.016, "M_Skin", M=M @ T((0, -0.108, hip + 0.69)), seg=6, rings=4)
    for s in (1, -1):
        b.sphere(0.011, "M_Eye", M=M @ T((s * 0.032, -0.1, hip + 0.715)), seg=6, rings=4)
    b.lathe([(0.0, 0.01), (0.26, 0.0), (0.25, 0.012), (0.035, 0.13), (0.0, 0.14)], "M_Straw", seg=16,
            M=M @ T((0, -0.015, hip + 0.765)))
    for s in (1, -1):
        sh = Vector((s * 0.17, 0, hip + 0.49))
        hand = Vector(arms_to) if arms_to is not None else Vector((s * 0.12, -0.3, hip + 0.3))
        elbow = (sh + hand) * 0.5 + Vector((s * 0.06, 0.02, -0.07))
        tube([sh, elbow, hand], [0.055, 0.04, 0.028], shirt)
        b.sphere(0.055, shirt, loc=M @ sh, seg=8, rings=5)
        b.sphere((0.032, 0.038, 0.032), "M_Skin", loc=M @ hand, seg=8, rings=5)


def _perahu_hull(b, L_, W, paint, outrigger):
    A = _h()
    stbd, port, ys, ws, gz, kz = A.build_hull(b, L_, W, 0.4, paint, "M_WoodGray", transom=0.5, bow_rise=0.35, base_z=0.25)
    A.waterline_deck(b, ys, ws, gz, kz, 0.10, "M_WoodGray")   # no sea surface inside the canoe (tester 2026-11-29)
    A.polyline_cyl(b, [p + Vector((0.02, 0, 0.03)) for p in stbd], 0.035, "M_Wood", seg=6)
    A.polyline_cyl(b, [p + Vector((-0.02, 0, 0.03)) for p in port], 0.035, "M_Wood", seg=6)
    A.polyline_cyl(b, A.bezier((0, -L_ / 2 + 0.05, kz[-1] + 0.1), (0, -L_ / 2 - 0.2, gz[-1] - 0.1),
                              (0, -L_ / 2 - 0.28, gz[-1] + 0.4), 7), 0.045, "M_PaintYellow", seg=8, r_end=0.03)
    for y in (1.2, -0.3, -1.4):
        i = min(range(len(ys)), key=lambda q: abs(ys[q] - y))
        b.box((ws[i] * 1.8, 0.2, 0.04), "M_Wood", loc=(0, y, gz[i] - 0.15))
    if outrigger:
        for sx in (1, -1):
            b.cyl((sx * 1.8, 1.7, -0.16), (sx * 1.8, -2.0, -0.16), 0.07, 0.07, "M_Bamboo", seg=8)
            for y in (1.0, -1.0):
                A.polyline_cyl(b, A.bezier((sx * 0.08, y, 0.42), (sx * 1.0, y, 0.6), (sx * 1.8, y, -0.1), 8), 0.04, "M_Bamboo", seg=6)
    return ys, gz


def asset_perahu_pancing(col):
    """Blue outrigger canoe with one fisherman holding a rod over the starboard side (activity: memancing)."""
    A = _h(); T = A.T
    b = Builder("Boat_PerahuPancing")
    L_ = 5.2
    _perahu_hull(b, L_, 0.62, "M_PaintBlue", True)
    _fisher(b, (0, 1.2, 0.12), math.radians(-60), "M_ClothTeal", True, arms_to=(0.25, -0.35, 0.42))
    rod0 = Vector((0.35, 1.0, 0.5)); M = T(rod0, (math.radians(-55), math.radians(50), 0))
    b.cyl((0, 0, 0), (0, 0, 2.4), 0.022, 0.006, "M_Bamboo", seg=6, M=M)
    b.box((0.4, 0.3, 0.25), "M_PlasticBlue", loc=(0, -0.6, -0.05), bevel=0.03)     # cool box
    b.finish(col)
    tip = bpy.data.objects.new("Perahu_RodTip", None)
    tip.location = M @ Vector((0, 0, 2.4))
    col.objects.link(tip)
    return "Boat_PerahuPancing.fbx"


def asset_perahu_jaring(col):
    """Green canoe with a small tarp shelter, a net pile with floats and two fishermen (activity: menarik jaring)."""
    A = _h(); T = A.T
    b = Builder("Boat_PerahuJaring")
    L_ = 5.8
    ys, gz = _perahu_hull(b, L_, 0.72, "M_PaintGreen", False)
    for x in (-0.45, 0.45):
        for y in (1.1, 2.1):
            b.box((0.05, 0.05, 1.2), "M_WoodDark", loc=(x, y, 0.55))
    b.box((1.2, 1.3, 0.04), "M_Tarp", loc=(0, 1.6, 1.17), rot=(0.08, 0, 0))
    b.ico(0.45, "M_Net", loc=(0, -0.5, 0.05), subdiv=2, noise=0.3, seed=91, scale=(1.0, 1.5, 0.45), smooth=True)
    for k in range(7):
        a = k / 7 * math.tau
        b.sphere(0.06, "M_PlasticOrange", loc=(math.cos(a) * 0.42, -0.5 + math.sin(a) * 0.62, 0.2), seg=8, rings=5)
    _fisher(b, (0.12, -1.6, 0.05), math.radians(15), "M_ClothKhaki", False, arms_to=(0.0, -0.45, 0.55))
    _fisher(b, (-0.05, 0.4, 0.1), math.radians(170), "M_ClothTeal", True)
    b.finish(col)
    np_ = bpy.data.objects.new("Perahu_NetPoint", None)   # where the net goes into the water (bow, port side)
    np_.location = (-0.55, -L_ / 2 + 0.6, 0.2)
    col.objects.link(np_)
    return "Boat_PerahuJaring.fbx"


ASSETS = {
    "perahu_pancing": asset_perahu_pancing, "perahu_jaring": asset_perahu_jaring,
    "cakalang": asset_cakalang, "kuwe": asset_kuwe, "baronang": asset_baronang, "kakatua": asset_kakatua,
    "lobster": asset_lobster, "rajungan": asset_rajungan,
    "gear_ulur": asset_pancing_ulur, "gear_jig": asset_jig_cumi, "gear_serok": asset_serok, "gear_ganco": asset_ganco,
}
SPECIES_KEYS = ["cakalang", "kuwe", "baronang", "kakatua", "lobster", "rajungan"]
GEAR_KEYS = ["gear_ulur", "gear_jig", "gear_serok", "gear_ganco"]
BOAT_KEYS = ["perahu_pancing", "perahu_jaring"]
