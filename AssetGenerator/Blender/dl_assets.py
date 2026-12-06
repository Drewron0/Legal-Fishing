"""
Dermaga Lestari - asset definitions. Run from Blender (via MCP):
    import sys; sys.path.insert(0, r"<repo>/AssetGenerator/Blender")
    import importlib, dl_lib, dl_assets; importlib.reload(dl_lib); importlib.reload(dl_assets)
    dl_assets.run(["textures"])          # once (or when a texture recipe changes)
    dl_assets.run(["boat", "pier"])      # rebuild + export selected assets
    dl_assets.run(["all"])               # everything
    dl_assets.run(["boat", "blends"])    # ... and rewrite the editable Blender/<Group>.blend of the rebuilt assets
Runs ONLY when someone asks for it: Unity never starts it. The editable .blend files in Blender/ are the files to
open and edit by hand; export edits with the "Ekspor_ke_Unity" script inside each file (ekspor_ke_unity.py).
Convention: Blender front = -Y (becomes Unity +Z), up = +Z, metres, z=0 = water line / ground.
Docs: Docs/02_ASSET_PIPELINE.md
"""
import bpy, math, os
import numpy as np
from mathutils import Matrix, Vector, Euler
import dl_lib as L
import dl_assets_docs as D
import dl_assets_gear as G
import dl_assets_people as P
import dl_assets_species as S2
from dl_lib import Builder, TILE

# ================================================================ TEXTURES
def texture_recipes():
    return {
        "T_Wood": lambda: L.tex_wood((0.47, 0.31, 0.18), 1),
        "T_WoodGray": lambda: L.tex_wood((0.55, 0.47, 0.38), 2, weathered=0.6),
        "T_WoodDark": lambda: L.tex_wood((0.27, 0.18, 0.11), 3),
        "T_WoodWall": lambda: L.tex_wood_planks((0.52, 0.35, 0.2), 4, rows=8),
        "T_PaintBlue": lambda: L.tex_paint((0.10, 0.42, 0.72), 5),
        "T_PaintWhite": lambda: L.tex_paint((0.93, 0.92, 0.87), 6, chip=0.75),
        "T_PaintRed": lambda: L.tex_paint((0.78, 0.16, 0.12), 7),
        "T_PaintGreen": lambda: L.tex_paint((0.16, 0.55, 0.38), 8),
        "T_PaintYellow": lambda: L.tex_paint((0.96, 0.76, 0.20), 9),
        "T_WallTeal": lambda: L.tex_paint((0.36, 0.70, 0.66), 10, chip=0.76, planks=8),
        "T_HullBands": lambda: L.tex_hull_bands(),
        "T_SteelRust": lambda: L.tex_rust_steel(),
        "T_Zinc": lambda: L.tex_zinc(),
        "T_RoofTile": lambda: L.tex_roof_tiles(),
        "T_Plaster": lambda: L.tex_plaster(),
        "T_Concrete": lambda: L.tex_concrete(),
        "T_Noise": lambda: L.tex_noise_tint(),
        "T_Metal": lambda: L.tex_brushed_metal(),
        "T_Rope": lambda: L.tex_rope(),
        "T_Awning": lambda: L.tex_stripes_fabric(),
        "T_Batik": lambda: L.tex_batik(),
        "T_BatikRed": lambda: L.tex_batik(40, bg=(0.45, 0.06, 0.05), fg=(0.95, 0.78, 0.35)),
        "T_Plaid": lambda: L.tex_plaid(),
        "T_Straw": lambda: L.tex_straw(),
        "T_Sand": lambda: L.tex_sand(),
        "T_Rock": lambda: L.tex_rock(),
        "T_Coral": lambda: L.tex_coral(),
        "T_PalmBark": lambda: L.tex_palm_bark(),
        "T_PalmLeaf": lambda: L.tex_palm_leaf(),
        "T_FishKembung": lambda: L.tex_fish((0.12, 0.33, 0.45), (0.86, 0.89, 0.91), 31, "kembung", (0.92, 0.78, 0.35)),
        "T_FishKakap": lambda: L.tex_fish((0.80, 0.15, 0.17), (0.98, 0.74, 0.70), 32, "kakap"),
        "T_FishTuna": lambda: L.tex_fish((0.06, 0.12, 0.33), (0.88, 0.90, 0.93), 33, "tuna", (0.98, 0.83, 0.16)),
        "T_FishHiu": lambda: L.tex_fish((0.42, 0.47, 0.53), (0.93, 0.93, 0.91), 34, "shark"),
        "T_TurtleShell": lambda: L.tex_turtle_shell(),
        "T_TurtleSkin": lambda: L.tex_reptile_skin(),
        "T_Fin": lambda: L.tex_fin(),
        "T_Net": lambda: L.tex_net(),
        "T_Rubber": lambda: L.tex_rubber(),
        **D.TEXTURES,
        **S2.TEXTURES,
        **P.TEXTURES,
    }

NORMAL_STRENGTH = {"T_Zinc": 3.0, "T_RoofTile": 3.0, "T_WoodWall": 2.5, "T_Rock": 3.0, "T_Coral": 3.0,
                   "T_TurtleShell": 2.5, "T_Concrete": 2.0, "T_Sand": 1.5, "T_Rope": 2.5, "T_Cloth": 0.5}

def build_textures(names=None):
    rec = texture_recipes()
    done = []
    for name, fn in rec.items():
        if names and name not in names: continue
        alb, h = fn()
        L.save_png(name + "_A", alb)
        L.save_png(name + "_N", L.height_to_normal(h - h.mean(), NORMAL_STRENGTH.get(name, 1.6)), non_color=True)
        done.append(name)
    return done

# ================================================================ MATERIALS
# name: (texture, tint, metallic, smoothness, tile_m, emission)
MATS = {
    "M_Wood": ("T_Wood", (1, 1, 1), 0, 0.25, 1.5, None),
    "M_WoodGray": ("T_WoodGray", (1, 1, 1), 0, 0.2, 1.5, None),
    "M_WoodDark": ("T_WoodDark", (1, 1, 1), 0, 0.2, 1.5, None),
    "M_WoodWall": ("T_WoodWall", (1, 1, 1), 0, 0.2, 2.0, None),
    "M_Bamboo": ("T_Wood", (1.25, 1.15, 0.75), 0, 0.35, 1.0, None),
    "M_PaintBlue": ("T_PaintBlue", (1, 1, 1), 0, 0.45, 1.5, None),
    "M_PaintWhite": ("T_PaintWhite", (1, 1, 1), 0, 0.45, 1.5, None),
    "M_PaintRed": ("T_PaintRed", (1, 1, 1), 0, 0.45, 1.5, None),
    "M_PaintGreen": ("T_PaintGreen", (1, 1, 1), 0, 0.45, 1.5, None),
    "M_PaintYellow": ("T_PaintYellow", (1, 1, 1), 0, 0.45, 1.5, None),
    "M_WallTeal": ("T_WallTeal", (1, 1, 1), 0, 0.3, 2.5, None),
    "M_Hull": ("T_HullBands", (1, 1, 1), 0, 0.5, 1.0, None),
    "M_TrawlerHull": ("T_SteelRust", (1, 1, 1), 0.35, 0.35, 1.0, None),
    "M_RustSteel": ("T_SteelRust", (1, 1, 1), 0.35, 0.3, 2.5, None),
    "M_PatrolHull": ("T_PaintWhite", (1, 1, 1), 0, 0.6, 1.0, None),
    "M_Zinc": ("T_Zinc", (1, 1, 1), 0.6, 0.5, 2.0, None),
    "M_ZincBlue": ("T_Zinc", (0.55, 0.78, 1.0), 0.5, 0.5, 2.0, None),
    "M_ZincRed": ("T_Zinc", (1.0, 0.55, 0.5), 0.5, 0.5, 2.0, None),
    "M_RoofTile": ("T_RoofTile", (1, 1, 1), 0, 0.3, 2.0, None),
    "M_PlasterWhite": ("T_Plaster", (1, 1, 1), 0, 0.2, 2.5, None),
    "M_PlasterMint": ("T_Plaster", (0.78, 0.98, 0.9), 0, 0.2, 2.5, None),
    "M_PlasterYellow": ("T_Plaster", (1.0, 0.88, 0.6), 0, 0.2, 2.5, None),
    "M_Concrete": ("T_Concrete", (1, 1, 1), 0, 0.15, 3.0, None),
    "M_Metal": ("T_Metal", (0.8, 0.82, 0.85), 0.9, 0.6, 1.0, None),
    "M_MetalDark": ("T_Metal", (0.25, 0.26, 0.28), 0.8, 0.5, 1.0, None),
    "M_PlasticWhite": ("T_Noise", (0.95, 0.95, 0.93), 0, 0.55, 1.0, None),
    "M_PlasticBlue": ("T_Noise", (0.12, 0.38, 0.85), 0, 0.55, 1.0, None),
    "M_PlasticOrange": ("T_Noise", (1.0, 0.42, 0.08), 0, 0.55, 1.0, None),
    "M_PlasticGreen": ("T_Noise", (0.18, 0.55, 0.28), 0, 0.5, 1.0, None),
    "M_DrumBlue": ("T_Noise", (0.10, 0.28, 0.72), 0.3, 0.45, 1.0, None),
    "M_Engine": ("T_Noise", (0.14, 0.14, 0.16), 0.1, 0.65, 1.0, None),
    "M_Rope": ("T_Rope", (1, 1, 1), 0, 0.15, 0.3, None),
    "M_Awning": ("T_Awning", (1, 1, 1), 0, 0.2, 2.0, None),
    "M_Batik": ("T_Batik", (1, 1, 1), 0, 0.2, 0.6, None),
    "M_BatikRed": ("T_BatikRed", (1, 1, 1), 0, 0.2, 0.6, None),
    "M_Plaid": ("T_Plaid", (1, 1, 1), 0, 0.2, 0.6, None),
    "M_Straw": ("T_Straw", (1, 1, 1), 0, 0.15, 0.4, None),
    "M_Skin": (None, P.SKIN_LINEAR, 0, 0.35, 1.0, None),
    "M_ClothNavy": ("T_Noise", (0.12, 0.16, 0.30), 0, 0.2, 1.0, None),
    "M_ClothKhaki": ("T_Noise", (0.62, 0.56, 0.40), 0, 0.2, 1.0, None),
    "M_ClothDark": ("T_Noise", (0.12, 0.12, 0.13), 0, 0.2, 1.0, None),
    "M_Hijab": ("T_Noise", (0.30, 0.62, 0.55), 0, 0.25, 1.0, None),
    "M_Sand": ("T_Sand", (1, 1, 1), 0, 0.1, 4.0, None),
    "M_Rock": ("T_Rock", (1, 1, 1), 0, 0.2, 2.0, None),
    "M_CoralPink": ("T_Coral", (1.0, 0.45, 0.58), 0, 0.35, 0.4, None),
    "M_CoralOrange": ("T_Coral", (1.0, 0.58, 0.28), 0, 0.35, 0.4, None),
    "M_CoralPurple": ("T_Coral", (0.62, 0.36, 0.88), 0, 0.35, 0.4, None),
    "M_CoralYellow": ("T_Coral", (0.95, 0.85, 0.42), 0, 0.35, 0.4, None),
    "M_Seaweed": ("T_PalmLeaf", (0.55, 0.9, 0.55), 0, 0.4, 1.0, None),
    "M_PalmBark": ("T_PalmBark", (1, 1, 1), 0, 0.15, 1.0, None),
    "M_PalmLeaf": ("T_PalmLeaf", (1, 1, 1), 0, 0.35, 1.0, None),
    "M_Bush": ("T_Noise", (0.22, 0.52, 0.2), 0, 0.3, 1.0, None),
    "M_Coconut": ("T_Noise", (0.45, 0.55, 0.15), 0, 0.4, 1.0, None),
    "M_FishKembung": ("T_FishKembung", (1, 1, 1), 0.3, 0.75, 1.0, None),
    "M_FishKakap": ("T_FishKakap", (1, 1, 1), 0.2, 0.7, 1.0, None),
    "M_FishTuna": ("T_FishTuna", (1, 1, 1), 0.35, 0.8, 1.0, None),
    "M_FishHiu": ("T_FishHiu", (1, 1, 1), 0.05, 0.55, 1.0, None),
    "M_FinKembung": ("T_Fin", (0.55, 0.65, 0.7), 0, 0.5, 0.25, None),
    "M_FinKakap": ("T_Fin", (0.95, 0.35, 0.35), 0, 0.5, 0.25, None),
    "M_FinTuna": ("T_Fin", (0.98, 0.82, 0.18), 0, 0.5, 0.25, None),
    "M_FinHiu": ("T_Fin", (0.42, 0.47, 0.53), 0, 0.4, 0.25, None),
    "M_TurtleShell": ("T_TurtleShell", (1, 1, 1), 0, 0.7, 1.0, None),
    "M_TurtleSkin": ("T_TurtleSkin", (1, 1, 1), 0, 0.4, 0.25, None),
    "M_TurtleBelly": ("T_Noise", (0.92, 0.84, 0.62), 0, 0.4, 1.0, None),
    "M_Eye": (None, (0.02, 0.02, 0.02), 0, 0.95, 1.0, None),
    "M_EyeWhite": (None, (0.92, 0.86, 0.55), 0, 0.9, 1.0, None),
    "M_Glass": (None, (0.25, 0.42, 0.52), 0.3, 0.95, 1.0, None),
    "M_Rubber": ("T_Rubber", (1, 1, 1), 0, 0.2, 0.5, None),
    "M_Net": ("T_Net", (1, 1, 1), 0, 0.2, 0.5, None),
    "M_LampGlow": (None, (1.0, 0.88, 0.55), 0, 0.9, 1.0, (1.0, 0.8, 0.45)),
    "M_LightRed": (None, (1.0, 0.1, 0.1), 0, 0.9, 1.0, (1.0, 0.05, 0.05)),
    "M_LightBlue": (None, (0.1, 0.35, 1.0), 0, 0.9, 1.0, (0.05, 0.3, 1.0)),
    "M_SignText": (None, (0.98, 0.96, 0.9), 0, 0.4, 1.0, None),
    "M_SignTextDark": (None, (0.08, 0.08, 0.1), 0, 0.4, 1.0, None),
    "M_FlagRed": ("T_Noise", (0.85, 0.08, 0.08), 0, 0.3, 1.0, None),
    "M_FlagWhite": ("T_Noise", (0.97, 0.97, 0.95), 0, 0.3, 1.0, None),
    "M_BottleBlue": (None, (0.45, 0.78, 0.95), 0.1, 0.95, 1.0, None),
    "M_BottleCap": (None, (0.85, 0.12, 0.1), 0, 0.6, 1.0, None),
    "M_BagWhite": ("T_Noise", (0.95, 0.95, 0.92), 0, 0.6, 1.0, None),
    "M_BoardBlack": ("T_Noise", (0.08, 0.12, 0.1), 0, 0.2, 1.0, None),
    "M_ZincGreen": ("T_Zinc", (0.62, 0.95, 0.62), 0.5, 0.5, 2.0, None),
    "M_RoofShingle": ("T_RoofShingle", (1, 1, 1), 0, 0.25, 2.0, None),
    "M_PenadahHull": ("T_PaintNight", (1, 1, 1), 0, 0.35, 1.0, None),
    "M_PaintNight": ("T_PaintNight", (1, 1, 1), 0, 0.35, 1.5, None),
    "M_Tarp": ("T_Noise", (0.16, 0.32, 0.58), 0, 0.45, 1.0, None),
    "M_LifeJacket": ("T_Noise", (1.0, 0.45, 0.05), 0, 0.4, 1.0, None),
    "M_Ruler": ("T_Ruler", (1, 1, 1), 0, 0.35, 1.0, None),
    "M_ClothTeal": ("T_Noise", (0.12, 0.55, 0.55), 0, 0.2, 1.0, None),
    "M_ClothWhite": ("T_Noise", (0.95, 0.95, 0.93), 0, 0.2, 1.0, None),
    "M_HijabNavy": ("T_Noise", (0.10, 0.14, 0.30), 0, 0.25, 1.0, None),
    "M_Hair": ("T_Noise", (0.06, 0.05, 0.05), 0, 0.4, 1.0, None),
    "M_FishKerapu": ("T_FishKerapu", (1, 1, 1), 0.1, 0.6, 1.0, None),
    "M_FishTenggiri": ("T_FishTenggiri", (1, 1, 1), 0.35, 0.8, 1.0, None),
    "M_FishTongkol": ("T_FishTongkol", (1, 1, 1), 0.3, 0.75, 1.0, None),
    "M_FishEkorKuning": ("T_FishEkorKuning", (1, 1, 1), 0.2, 0.7, 1.0, None),
    "M_FishNapoleon": ("T_FishNapoleon", (1, 1, 1), 0.1, 0.6, 1.0, None),
    "M_FinKerapu": ("T_Fin", (0.55, 0.42, 0.28), 0, 0.4, 0.25, None),
    "M_FinNapoleon": ("T_Fin", (0.3, 0.62, 0.6), 0, 0.4, 0.25, None),
    "M_FinEkorKuning": ("T_Fin", (0.4, 0.55, 0.9), 0, 0.4, 0.25, None),
    "M_Squid": ("T_Squid", (1, 1, 1), 0, 0.75, 0.3, None),
    "M_MantaTop": ("T_Noise", (0.12, 0.13, 0.16), 0, 0.5, 1.0, None),
    "M_MantaBelly": ("T_Noise", (0.92, 0.92, 0.9), 0, 0.5, 1.0, None),
    "M_Dolphin": ("T_FishHiu", (0.85, 0.92, 1.0), 0.05, 0.75, 1.0, None),
    "M_MangroveBark": ("T_PalmBark", (0.75, 0.62, 0.5), 0, 0.15, 1.0, None),
    "M_MangroveLeaf": ("T_Noise", (0.16, 0.38, 0.14), 0, 0.35, 1.0, None),
    "M_Mud": ("T_Sand", (0.55, 0.45, 0.35), 0, 0.3, 3.0, None),
}
MATS.update(S2.MATS)   # priority-A species + handheld gear (dl_assets_species.py)
MATS.update(P.MATS)    # painted heads, eyes and clothes of the story NPCs (dl_assets_people.py)

def build_materials():
    L.MATERIALS.clear()
    for name, (tex, tint, met, sm, tile, emi) in MATS.items():
        L.make_material(name, tex, tint, met, sm, emi)
        TILE[name] = tile

# ================================================================ HELPERS
def T(loc=(0, 0, 0), rot=(0, 0, 0), s=(1, 1, 1)):
    if isinstance(s, (int, float)): s = (s, s, s)
    return Matrix.LocRotScale(Vector(loc), Euler(rot).to_quaternion(), Vector(s))

def interp(t, xs, ys):
    return float(np.interp(t, xs, ys))

def polyline_cyl(b, pts, r, mat, seg=8, r_end=None):
    n = len(pts)
    for i in range(n - 1):
        ra = r if r_end is None else r + (r_end - r) * i / (n - 1)
        rb = r if r_end is None else r + (r_end - r) * (i + 1) / (n - 1)
        b.cyl(pts[i], pts[i + 1], ra, rb, mat, seg=seg, caps=(i == 0 or i == n - 2))

def bezier(p0, p1, p2, n=10):
    p0, p1, p2 = Vector(p0), Vector(p1), Vector(p2)
    return [p0 * (1 - t) ** 2 + p1 * 2 * (1 - t) * t + p2 * t * t for t in (i / (n - 1) for i in range(n))]

# ================================================================ HULL (shared by boats)
def build_hull(b, L_, W, D, mat_outer, mat_inner, stations=26, half=7, transom=0.62,
               bow_rise=0.45, stern_rise=0.12, base_z=0.3, fullness=0.8, flat_floor=False):
    """Open hull along Y: stern at +L/2, bow at -L/2. Returns gunwale polylines (stbd, port)."""
    ys, ws, gz, kz = [], [], [], []
    for i in range(stations):
        t = i / (stations - 1)                   # 0 stern -> 1 bow
        y = L_ / 2 - t * L_
        s0 = math.asin(min(0.999, transom ** (1 / 0.55))) / math.pi
        w = W * max(0.015, math.sin(math.pi * (s0 + (1 - s0) * t)) ** 0.55)
        sheer = base_z + stern_rise * (1 - t) ** 2 + bow_rise * t ** 3
        keel = -D * (0.75 + 0.25 * math.sin(math.pi * min(1, t * 1.1)))
        ys.append(y); ws.append(w); gz.append(sheer); kz.append(keel)
    def section(i, inset=0.0):
        pts = []
        for j in range(2 * half + 1):
            th = math.pi * j / (2 * half)        # 0 stbd gunwale -> pi port gunwale
            c = math.cos(th); s = math.sin(th)
            x = (ws[i] - inset) * (abs(c) ** fullness) * (1 if c >= 0 else -1)
            depth = (gz[i] - kz[i] - inset)
            zz = gz[i] - depth * (s ** (0.55 if flat_floor else 0.85))
            pts.append(Vector((x, ys[i], zz)))
        return pts
    outer = [section(i) for i in range(stations)]
    vlist = [abs(j - half) / half for j in range(2 * half + 1)]   # keel 0 -> gunwale 1
    b.loft(outer, mat_outer, closed=False, uv_v=vlist)
    inner = [[Vector((p.x * 0.93, p.y, p.z + 0.05)) for p in section(i)] for i in range(stations)]
    fi = b.loft(inner, mat_inner, closed=False, uv_custom=False)
    import bmesh as _bm
    _bm.ops.reverse_faces(b.bm, faces=fi)
    # transom
    tr = [b.bm.verts.new(p) for p in outer[0]]
    f = b.bm.faces.new(list(reversed(tr)))
    b._tag([f], mat_inner)
    # gunwale rails
    stbd = [outer[i][0] for i in range(stations)]
    port = [outer[i][-1] for i in range(stations)]
    return stbd, port, ys, ws, gz, kz

def waterline_deck(b, ys, ws, gz, kz, deck_z, mat, fullness=0.8, thick=0.03):
    """Solid deck that follows the inside of a build_hull() hull at deck_z (above the waterline, z = 0).
    Tester feedback 2026-11-29: the floor boards sat below the waterline and stopped before the stern, so the sea
    surface showed inside the boat ("kemasukan air", "belakangnya bolong"). A smooth strip lofted through the exact
    inner half-width of every station (no stair-step gaps at the edges), built both ways so it is double-sided."""
    def inner_half(i):
        depth = gz[i] - kz[i]
        ratio = (gz[i] + 0.05 - deck_z) / max(1e-4, depth)
        if ratio <= 0.0 or ratio >= 1.0:
            return 0.0
        s = ratio ** (1 / 0.85)
        c = math.sqrt(max(0.0, 1 - s * s))
        return 0.93 * ws[i] * (c ** fullness)
    secs = []
    for i in range(len(ys)):
        hw = inner_half(i) - 0.004
        if hw > 0.02:
            secs.append((ys[i], hw))
    if len(secs) < 2:
        return
    top = [[Vector((hw, y, deck_z)), Vector((-hw, y, deck_z))] for y, hw in secs]
    b.loft(top, mat, closed=False, smooth=False, uv_custom=False)   # box-projected UVs like the other planks
    b.loft([[p[1], p[0]] for p in top], mat, closed=False, smooth=False, uv_custom=False)

# ================================================================ ASSET: FISHING BOAT (Jukung)
def asset_boat(col):
    b = Builder("Boat_Hull")
    Lb, Wb = 6.4, 0.85
    stbd, port, ys, ws, gz, kz = build_hull(b, Lb, Wb, 0.48, "M_Hull", "M_WoodGray", transom=0.62)
    polyline_cyl(b, [p + Vector((0.02, 0, 0.03)) for p in stbd], 0.045, "M_Wood", seg=6)
    polyline_cyl(b, [p + Vector((-0.02, 0, 0.03)) for p in port], 0.045, "M_Wood", seg=6)
    # stem post (curved prow) + stern post
    bow = Vector((0, -Lb / 2, gz[-1]))
    polyline_cyl(b, bezier((0, -Lb / 2 + 0.05, kz[-1] + 0.1), (0, -Lb / 2 - 0.25, gz[-1] - 0.1),
                           (0, -Lb / 2 - 0.35, gz[-1] + 0.55), 8), 0.06, "M_PaintRed", seg=8, r_end=0.035)
    b.sphere(0.07, "M_PaintYellow", loc=(0, -Lb / 2 - 0.36, gz[-1] + 0.6))
    # deck above the waterline, bow to transom (the old floor boards at z -0.3 were under water) + thwarts
    waterline_deck(b, ys, ws, gz, kz, 0.12, "M_WoodGray")
    for y in (1.9, 0.2, -1.5):
        i = min(range(len(ys)), key=lambda q: abs(ys[q] - y))
        b.box((ws[i] * 1.8, 0.24, 0.05), "M_Wood", loc=(0, y, gz[i] - 0.18))
    # outriggers (cadik): bamboo floats + curved cross beams
    for sx in (1, -1):
        b.cyl((sx * 2.3, 2.2, -0.2), (sx * 2.3, -2.6, -0.2), 0.09, 0.09, "M_Bamboo", seg=10)
        b.cyl((sx * 2.3, -2.6, -0.2), (sx * 2.3, -3.0, -0.12), 0.09, 0.02, "M_Bamboo", seg=10, caps=False)
        b.cyl((sx * 2.3, 2.2, -0.2), (sx * 2.3, 2.5, -0.14), 0.09, 0.02, "M_Bamboo", seg=10, caps=False)
        for yy in np.arange(-2.4, 2.2, 0.55):
            b.torus(0.095, 0.012, "M_Bamboo", loc=(sx * 2.3, yy, -0.2), rot=(math.pi / 2, 0, 0), seg=10, ring=4)
        for y in (1.3, -1.3):
            pts = bezier((sx * 0.1, y, 0.55), (sx * 1.3, y, 0.75), (sx * 2.3, y, -0.12), 10)
            polyline_cyl(b, pts, 0.05, "M_Bamboo", seg=6)
            b.torus(0.06, 0.02, "M_Rope", loc=(sx * 2.3, y, -0.1), rot=(0, math.pi / 2, 0), seg=8, ring=4)
            b.torus(0.06, 0.02, "M_Rope", loc=(sx * 0.75, y, 0.62), rot=(0, math.pi / 2, 0), seg=8, ring=4)
    # cabin (aft) -------------------------------------------------------------
    cy0, cy1, cz0, cz1 = 0.75, 2.15, -0.25, 1.35
    cw = 0.56
    for x in (-cw, cw):
        for y in (cy0, cy1):
            b.box((0.08, 0.08, cz1 - cz0), "M_WoodDark", loc=(x, y, (cz0 + cz1) / 2))
    for x in (-cw, cw):   # side walls: lower panel + window frame + top band
        b.box((0.04, cy1 - cy0, 0.85), "M_PaintWhite", loc=(x, (cy0 + cy1) / 2, cz0 + 0.425 + 0.15))
        b.box((0.05, cy1 - cy0, 0.06), "M_PaintBlue", loc=(x, (cy0 + cy1) / 2, 0.78))
        b.box((0.05, cy1 - cy0, 0.12), "M_PaintWhite", loc=(x, (cy0 + cy1) / 2, cz1 - 0.06))
        b.box((0.05, 0.05, 0.5), "M_PaintBlue", loc=(x, (cy0 + cy1) / 2, 1.05))
        b.box((0.02, cy1 - cy0 - 0.1, 0.45), "M_Glass", loc=(x * 0.99, (cy0 + cy1) / 2, 1.04))
    b.box((cw * 2, 0.04, 0.85), "M_PaintWhite", loc=(0, cy0, cz0 + 0.575))          # front wall low
    b.box((cw * 2 - 0.1, 0.02, 0.45), "M_Glass", loc=(0, cy0 - 0.01, 1.04))          # windscreen
    b.box((0.05, 0.05, 0.5), "M_PaintBlue", loc=(0, cy0 - 0.01, 1.05))
    b.box((cw * 2, 0.05, 0.12), "M_PaintWhite", loc=(0, cy0, cz1 - 0.06))
    b.box((cw * 2, 0.04, 1.2), "M_PaintWhite", loc=(0, cy1, cz0 + 0.75))             # back wall
    b.box((0.5, 0.05, 0.9), "M_PaintBlue", loc=(0.15, cy1 + 0.01, 0.4))               # door
    b.box((1.45, 1.75, 0.04), "M_ZincBlue", loc=(0, (cy0 + cy1) / 2, cz1 + 0.06), rot=(math.radians(-4), 0, 0))
    b.box((1.5, 0.06, 0.1), "M_Wood", loc=(0, cy0 - 0.12, cz1 + 0.03))
    b.box((1.5, 0.06, 0.1), "M_Wood", loc=(0, cy1 + 0.12, cz1 + 0.1))
    # roof lantern + antenna
    b.lathe([(0.0, 0), (0.07, 0), (0.07, 0.03), (0.05, 0.05), (0.05, 0.2), (0.08, 0.22), (0.02, 0.3), (0.0, 0.32)],
            "M_MetalDark", seg=10, M=T((0.45, cy0 + 0.2, cz1 + 0.08)))
    b.cyl((0.45, cy0 + 0.2, cz1 + 0.13), (0.45, cy0 + 0.2, cz1 + 0.26), 0.045, 0.045, "M_LampGlow", seg=10)
    b.cyl((-0.5, cy1 - 0.1, cz1 + 0.1), (-0.5, cy1 - 0.1, cz1 + 1.4), 0.01, 0.005, "M_MetalDark", seg=5)
    # cooler box (kotak pendingin) -------------------------------------------
    cx, cyy, cz = 0.0, -0.35, 0.135   # standing on the waterline deck
    b.box((0.8, 0.5, 0.42), "M_PlasticBlue", loc=(cx, cyy, cz + 0.21), bevel=0.035)
    b.box((0.84, 0.54, 0.08), "M_PlasticWhite", loc=(cx, cyy, cz + 0.46), bevel=0.025)
    for sx in (1, -1):
        b.torus(0.07, 0.015, "M_PlasticWhite", loc=(cx + sx * 0.42, cyy, cz + 0.3), rot=(math.pi / 2, 0, math.pi / 2),
                seg=10, ring=5, arc=math.pi)
    for sy in (1, -1):
        b.box((0.07, 0.03, 0.08), "M_PlasticWhite", loc=(cx + 0.2 * sy, cyy - 0.26, cz + 0.4))
    b.text("IKAN", 0.11, "M_SignText", M=T((cx, cyy - 0.255, cz + 0.2)), extrude=0.006)
    b.box((0.45, 0.35, 0.3), "M_PlasticWhite", loc=(0.0, -1.0, 0.28), bevel=0.02)           # styrofoam box (on deck)
    # outboard engine --------------------------------------------------------
    ey = Lb / 2 + 0.12
    b.box((0.16, 0.12, 0.22), "M_MetalDark", loc=(0, ey - 0.05, 0.25))
    b.box((0.36, 0.42, 0.42), "M_Engine", loc=(0, ey + 0.12, 0.55), bevel=0.06)
    b.box((0.37, 0.43, 0.06), "M_PaintRed", loc=(0, ey + 0.12, 0.47))
    b.box((0.11, 0.16, 1.0), "M_Engine", loc=(0, ey + 0.14, -0.1))
    b.box((0.3, 0.32, 0.02), "M_MetalDark", loc=(0, ey + 0.18, -0.45))
    b.cyl((0, ey + 0.1, -0.6), (0, ey + 0.35, -0.6), 0.05, 0.04, "M_MetalDark", seg=8)
    for k in range(3):
        a = k * 2 * math.pi / 3
        b.box((0.03, 0.02, 0.16), "M_Metal", loc=(math.sin(a) * 0.08, ey + 0.33, -0.6 + math.cos(a) * 0.08),
              rot=(0, a, 0.4))
    b.cyl((0, ey + 0.02, 0.5), (0, ey - 0.6, 0.62), 0.025, 0.02, "M_MetalDark", seg=6)
    # fenders (tyres), rope coil, net pile, flag -------------------------------
    for sx in (1, -1):
        for y in (1.4, -0.2, -1.6):
            i = min(range(len(ys)), key=lambda q: abs(ys[q] - y))
            b.torus(0.15, 0.06, "M_Rubber", loc=(sx * (ws[i] + 0.08), y, gz[i] - 0.25), rot=(0, math.pi / 2, 0), seg=12, ring=6)
            b.cyl((sx * (ws[i] + 0.06), y, gz[i] - 0.12), (sx * (ws[i] + 0.03), y, gz[i] + 0.03), 0.012, 0.012, "M_Rope", seg=4)
    for k in range(4):
        b.torus(0.22 - k * 0.012, 0.022, "M_Rope", loc=(0.1, -2.15, 0.16 + k * 0.04), seg=14, ring=5)
    b.ico(0.4, "M_Net", loc=(-0.2, 0.25, 0.2), subdiv=2, noise=0.25, seed=3, scale=(1.0, 1.4, 0.35), smooth=True)
    b.cyl((-0.35, Lb / 2 - 0.15, gz[0]), (-0.35, Lb / 2 - 0.15, gz[0] + 1.6), 0.02, 0.015, "M_Wood", seg=6)
    b.prism([(0, 0), (0.55, 0), (0.55, 0.17), (0, 0.17)], 0.008, "M_FlagRed",
            M=T((-0.35, Lb / 2 - 0.15, gz[0] + 1.42), (0, 0, math.pi / 2)))
    b.prism([(0, 0), (0.55, 0), (0.55, 0.17), (0, 0.17)], 0.008, "M_FlagWhite",
            M=T((-0.35, Lb / 2 - 0.15, gz[0] + 1.25), (0, 0, math.pi / 2)))
    # spare rod in holder (static)
    b.cyl((-0.55, 1.4, gz[10]), (-0.55, 1.4, gz[10] - 0.3), 0.03, 0.03, "M_MetalDark", seg=8)
    b.cyl((-0.55, 1.4, gz[10] + 0.05), (-1.1, 2.2, gz[10] + 2.0), 0.02, 0.006, "M_ClothDark", seg=6)
    # hull name both sides
    i = int(len(ys) * 0.72)
    for sx in (1, -1):
        b.text("KM HARAPAN II", 0.13, "M_SignText",
               M=T((sx * (ws[i] + 0.012), ys[i], gz[i] - 0.17), (0, 0, sx * math.pi / 2)), extrude=0.006)
    ob = b.finish(col)
    # night navigation light pole (tiang lampu malam - wajib) + life jacket: separate for toggling
    nv = Builder("Boat_NavLight")
    nv.cyl((0.45, cy1 - 0.15, cz1 + 0.1), (0.45, cy1 - 0.15, cz1 + 1.25), 0.025, 0.02, "M_MetalDark", seg=6)
    nv.box((0.12, 0.12, 0.06), "M_MetalDark", loc=(0.45, cy1 - 0.15, cz1 + 1.28))
    nv.sphere(0.06, "M_LampGlow", loc=(0.45, cy1 - 0.15, cz1 + 1.36))
    nv.sphere(0.035, "M_LightRed", loc=(-0.6, -Lb / 2 + 0.6, gz[-6] + 0.06))
    nv.finish(col, origin=(0.45, cy1 - 0.15, cz1 + 0.1))
    lj = Builder("Boat_LifeJacket")
    secs = [[Vector((math.cos(a) * rx, math.sin(a) * 0.06, z)) for a in (2 * math.pi * k / 10 for k in range(10))]
            for z, rx in ((0.0, 0.2), (0.25, 0.22), (0.45, 0.2), (0.55, 0.12))]
    lj.loft(secs, "M_LifeJacket", smooth=True, uv_custom=False, M=T((-cw - 0.07, (cy0 + cy1) / 2 - 0.2, 0.25), (0, 0, math.pi / 2)))
    for k in range(3):
        lj.box((0.03, 0.46, 0.025), "M_ClothDark", loc=(-cw - 0.13, (cy0 + cy1) / 2 - 0.2, 0.33 + k * 0.1))
    lj.finish(col)
    sp = bpy.data.objects.new("Boat_SortPoint", None)   # where the 3D sorting table sits (deck, fwd of cooler)
    sp.location = (0, -1.45, 0.135)   # on the waterline deck
    col.objects.link(sp)
    # rods: Basic (bambu) and Pro (carbon) share the pivot & tip; code toggles which is visible
    rb = Builder("Boat_RodBasic")
    base0 = Vector((0.5, -0.6, 0.35))
    M0 = T(base0, (math.radians(-35), math.radians(25), 0))
    for k in range(6):
        z0 = -0.35 + k * 0.49; z1 = z0 + 0.49
        rb.cyl((0, 0, z0), (0, 0, z1), 0.026 - k * 0.0035, 0.024 - k * 0.0035, "M_Bamboo", seg=8, M=M0)
        rb.torus(0.027 - k * 0.0035, 0.004, "M_Bamboo", loc=(0, 0, z1), rot=(0, 0, 0), seg=8, ring=4, M=M0)
    rb.cyl((0, 0.03, -0.15), (0, 0.09, -0.15), 0.07, 0.07, "M_Wood", seg=12, M=M0)
    rb.finish(col, origin=base0)
    r = Builder("Boat_RodPro")
    base = Vector((0.5, -0.6, 0.35))
    M = T(base, (math.radians(-35), math.radians(25), 0))
    r.cyl((0, 0, -0.35), (0, 0, 0.05), 0.026, 0.024, "M_Rubber", seg=10, M=M)
    r.cyl((0, 0, 0.05), (0, 0, 2.6), 0.017, 0.005, "M_PaintYellow", seg=8, M=M)
    r.cyl((0.0, 0, -0.1), (0.0, 0.0, 0.0), 0.03, 0.03, "M_MetalDark", seg=8, M=M)
    r.cyl((0, 0.05, -0.12), (0, 0.11, -0.12), 0.06, 0.06, "M_MetalDark", seg=14, M=M)     # reel spool
    r.cyl((0, 0.06, -0.12), (0, 0.10, -0.12), 0.065, 0.065, "M_PaintRed", seg=14, M=M)
    r.box((0.012, 0.012, 0.11), "M_MetalDark", loc=(0, 0.12, -0.08), M=M)
    r.sphere(0.018, "M_PlasticWhite", loc=(0, 0.14, -0.03), M=M)
    for k, z in enumerate((0.45, 0.95, 1.45, 1.95, 2.4)):
        rr = 0.03 - k * 0.004
        r.torus(rr, 0.004, "M_Metal", loc=(0, 0.02 + rr, z), rot=(0, math.pi / 2, 0), seg=10, ring=4, M=M)
    r.finish(col, origin=base)
    tip = bpy.data.objects.new("Boat_RodTip", None)
    tip.location = M @ Vector((0, 0, 2.6))
    col.objects.link(tip)
    return "Boat_Jukung.fbx"

# ================================================================ ASSET: TRAWLER (pukat harimau)
def asset_trawler(col):
    b = Builder("Trawler")
    Lt = 12.0
    stbd, port, ys, ws, gz, kz = build_hull(b, Lt, 1.9, 1.3, "M_TrawlerHull", "M_RustSteel",
                                            transom=0.75, bow_rise=0.8, stern_rise=0.1, base_z=1.1, fullness=0.6)
    polyline_cyl(b, stbd, 0.06, "M_RustSteel", seg=6)
    polyline_cyl(b, port, 0.06, "M_RustSteel", seg=6)
    b.box((3.4, Lt * 0.8, 0.08), "M_WoodDark", loc=(0, 0.3, 0.75))      # deck
    # wheelhouse
    b.box((2.2, 2.6, 2.0), "M_PaintWhite", loc=(0, -0.8, 1.8), bevel=0.04)
    b.box((2.25, 0.05, 0.6), "M_Glass", loc=(0, -2.11, 2.3))
    for sx in (1, -1):
        b.box((0.05, 1.8, 0.55), "M_Glass", loc=(sx * 1.11, -0.9, 2.3))
    b.box((2.6, 3.0, 0.12), "M_RustSteel", loc=(0, -0.8, 2.85))
    b.cyl((0, -0.4, 2.9), (0, -0.4, 6.2), 0.08, 0.05, "M_RustSteel", seg=8)          # mast
    b.cyl((-1.4, -0.4, 5.2), (1.4, -0.4, 5.2), 0.04, 0.04, "M_RustSteel", seg=6)
    b.lathe([(0, 0), (0.12, 0), (0.12, 0.2), (0, 0.25)], "M_LampGlow", seg=8, M=T((0, -0.4, 6.2)))
    b.cyl((0.6, 0.1, 2.9), (0.6, 0.1, 3.9), 0.14, 0.14, "M_RustSteel", seg=10)        # exhaust
    b.cyl((0.6, 0.1, 3.9), (0.6, 0.1, 4.0), 0.16, 0.16, "M_MetalDark", seg=10)
    # A-frame gallows + net drum at stern (pukat harimau / trawl)
    for sx in (1, -1):
        b.cyl((sx * 1.6, 5.4, 0.8), (sx * 1.2, 6.2, 4.2), 0.09, 0.07, "M_RustSteel", seg=8)
        b.cyl((sx * 1.6, 3.4, 0.8), (sx * 1.2, 6.2, 4.2), 0.07, 0.06, "M_RustSteel", seg=8)
        b.cyl((sx * 1.2, 1.0, 1.0), (sx * 3.8, 1.0, 3.8), 0.06, 0.04, "M_RustSteel", seg=6)   # outrigger booms
        b.box((0.6, 0.12, 0.9), "M_RustSteel", loc=(sx * 3.9, 1.0, 2.0))                     # otter boards
    b.cyl((-1.25, 6.2, 4.2), (1.25, 6.2, 4.2), 0.08, 0.08, "M_RustSteel", seg=8)
    b.cyl((-1.1, 4.2, 1.5), (1.1, 4.2, 1.5), 0.55, 0.55, "M_Net", seg=16)                     # net drum
    for sx in (1, -1):
        b.cyl((sx * 1.15, 4.2, 1.5), (sx * 1.25, 4.2, 1.5), 0.7, 0.7, "M_PaintRed", seg=16)
    b.ico(1.0, "M_Net", loc=(0, 6.5, 0.2), subdiv=2, noise=0.3, seed=5, scale=(1.2, 1.5, 0.6), smooth=True)
    for k in range(6):
        b.sphere(0.12, "M_PlasticOrange", loc=(-1.0 + k * 0.4, 6.9, 0.55 + 0.1 * math.sin(k)))
    b.finish(col)
    return "Trawler_Pukat.fbx"

# ================================================================ ASSET: PATROL BOAT (PSDKP)
def asset_patrol(col):
    b = Builder("PatrolBoat")
    Lp = 7.5
    stbd, port, ys, ws, gz, kz = build_hull(b, Lp, 1.25, 0.7, "M_PatrolHull", "M_PlasticWhite",
                                            transom=0.85, bow_rise=0.35, stern_rise=0.0, base_z=0.55, fullness=0.5)
    polyline_cyl(b, stbd, 0.05, "M_RustSteel", seg=6)
    polyline_cyl(b, port, 0.05, "M_RustSteel", seg=6)
    b.box((2.2, 6.0, 0.06), "M_PlasticWhite", loc=(0, 0.5, 0.3))
    for sx in (1, -1):  # orange/blue livery stripes
        for y0 in np.linspace(-2.6, 3.2, 12):
            i = min(range(len(ys)), key=lambda q: abs(ys[q] - y0))
            b.box((0.02, 0.52, 0.12), "M_PlasticOrange", loc=(sx * (ws[i] + 0.0), y0, gz[i] - 0.22))
            b.box((0.02, 0.52, 0.05), "M_PaintBlue", loc=(sx * (ws[i] + 0.0), y0, gz[i] - 0.33))
        i = int(len(ys) * 0.55)
        b.text("PSDKP", 0.3, "M_SignTextDark",
               M=T((sx * (ws[i] + 0.03), ys[i], gz[i] - 0.48), (0, 0, sx * math.pi / 2)), extrude=0.01)
    b.box((1.0, 0.8, 1.0), "M_PlasticWhite", loc=(0, 0.2, 0.8), bevel=0.06)          # console
    b.box((1.05, 0.04, 0.5), "M_Glass", loc=(0, -0.25, 1.45), rot=(math.radians(-20), 0, 0))
    for sx in (1, -1):
        for sy in (-0.3, 0.9):
            b.cyl((sx * 0.8, sy, 0.33), (sx * 0.8, sy, 2.2), 0.03, 0.03, "M_Metal", seg=8)
    b.box((1.8, 1.6, 0.08), "M_PaintBlue", loc=(0, 0.3, 2.22))                          # T-top
    b.box((0.9, 0.18, 0.12), "M_MetalDark", loc=(0, 0.3, 2.32))
    b.box((0.4, 0.16, 0.12), "M_LightRed", loc=(-0.22, 0.3, 2.34))
    b.box((0.4, 0.16, 0.12), "M_LightBlue", loc=(0.22, 0.3, 2.34))
    for sx in (1, -1):   # twin outboards
        b.box((0.4, 0.45, 0.6), "M_Engine", loc=(sx * 0.5, Lp / 2 + 0.25, 0.75), bevel=0.06)
        b.box((0.12, 0.16, 1.0), "M_Engine", loc=(sx * 0.5, Lp / 2 + 0.3, 0.0))
    b.cyl((0.3, 1.2, 0.33), (0.3, 1.2, 0.9), 0.25, 0.25, "M_PlasticOrange", seg=12)      # life-ring stack
    b.finish(col)
    return "PatrolBoat_PSDKP.fbx"

# ================================================================ ASSET: PIER + DOCK PROPS
def asset_pier(col):
    rng = np.random.default_rng(42)
    b = Builder("Dock_Pier")
    deck_z, y_shore, y_end = 1.0, 4.0, -22.0
    y = y_shore
    while y > y_end:
        mat = "M_Wood" if rng.random() < 0.18 else "M_WoodGray"
        b.box((3.3 + rng.uniform(-0.1, 0.1), 0.22, 0.05), mat,
              loc=(rng.uniform(-0.05, 0.05), y, deck_z + rng.uniform(-0.01, 0.01)),
              rot=(0, rng.uniform(-0.01, 0.01), rng.uniform(-0.015, 0.015)))
        y -= 0.25
    # T-head platform
    y = y_end
    while y > -28.0:
        b.box((8.2 + rng.uniform(-0.1, 0.1), 0.22, 0.05), "M_WoodGray" if rng.random() > 0.15 else "M_Wood",
              loc=(0, y, deck_z + rng.uniform(-0.01, 0.01)), rot=(0, 0, rng.uniform(-0.01, 0.01)))
        y -= 0.25
    for x in (-1.3, 0, 1.3):
        b.box((0.14, y_shore - y_end, 0.2), "M_WoodDark", loc=(x, (y_shore + y_end) / 2, deck_z - 0.12))
    for x in (-3.8, -1.3, 1.3, 3.8):
        b.box((0.14, 6.2, 0.2), "M_WoodDark", loc=(x, -25.0, deck_z - 0.12))
    piles = [(sx * 1.7, yy) for yy in np.arange(y_shore - 1, y_end, -3.0) for sx in (1, -1)]
    piles += [(x, yy) for x in (-4.0, -1.7, 1.7, 4.0) for yy in (-22.2, -25.0, -27.8)]
    for k, (px, py) in enumerate(piles):
        b.cyl((px, py, -3.0), (px, py, deck_z + 0.25), 0.13, 0.12, "M_WoodDark", seg=10)
        if px > 0 and ((px < 2 and py > -22.1) or px > 3):
            b.box((3.7 if px < 2 else 8.4, 0.16, 0.2), "M_WoodDark", loc=(0, py, deck_z - 0.3))
        if k % 3 == 0:
            for r_ in range(3):
                b.torus(0.15, 0.025, "M_Rope", loc=(px, py, deck_z - 0.5 + r_ * 0.05), seg=12, ring=4)
        for q in range(5):   # barnacles at waterline
            a = rng.uniform(0, 2 * math.pi)
            b.ico(0.035, "M_PlasticWhite", loc=(px + math.cos(a) * 0.12, py + math.sin(a) * 0.12, rng.uniform(-0.3, 0.15)), subdiv=1)
    # railing along stbd side (shore half)
    for yy in np.arange(y_shore, -9.0, -2.0):
        b.box((0.09, 0.09, 1.0), "M_PaintWhite", loc=(1.55, yy, deck_z + 0.5))
    b.cyl((1.55, y_shore, deck_z + 1.0), (1.55, -9.0, deck_z + 1.0), 0.04, 0.04, "M_PaintWhite", seg=6)
    b.cyl((1.55, y_shore, deck_z + 0.55), (1.55, -9.0, deck_z + 0.55), 0.03, 0.03, "M_PaintWhite", seg=6)
    # bollards
    for (bx, by) in ((-3.8, -27.7), (3.8, -27.7), (-3.8, -22.5), (3.8, -22.5), (-1.5, -12), (-1.5, -4)):
        b.lathe([(0, 0), (0.16, 0), (0.16, 0.05), (0.1, 0.08), (0.09, 0.3), (0.15, 0.36), (0.15, 0.42), (0, 0.44)],
                "M_MetalDark", seg=12, M=T((bx, by, deck_z + 0.03)))
    # ladder
    for sx in (-0.25, 0.25):
        b.box((0.06, 0.06, 2.4), "M_Metal", loc=(2.0 + sx, -28.1, deck_z - 0.9))
    for k in range(7):
        b.cyl((1.75, -28.1, deck_z - 2.0 + k * 0.33), (2.25, -28.1, deck_z - 2.0 + k * 0.33), 0.02, 0.02, "M_Metal", seg=6)
    # nets drying rack + life ring
    for xx in (-1.45, -1.45):
        pass
    b.torus(0.32, 0.07, "M_PlasticOrange", loc=(1.62, -6.0, deck_z + 0.6), rot=(0, math.pi / 2, 0), seg=16, ring=6)
    b.finish(col)

    # Lamps (separate: emissive, toggled by day/night)
    l = Builder("Dock_Lamps")
    for (lx, ly) in ((1.45, -3.0), (-1.45, -13.0), (3.9, -24.5)):
        l.cyl((lx, ly, deck_z), (lx, ly, deck_z + 3.2), 0.06, 0.045, "M_MetalDark", seg=8)
        l.cyl((lx, ly, deck_z + 3.2), (lx - 0.5 * math.copysign(1, lx), ly, deck_z + 3.35), 0.03, 0.03, "M_MetalDark", seg=6)
        hx = lx - 0.55 * math.copysign(1, lx)
        l.lathe([(0.0, 0.25), (0.2, 0.05), (0.22, 0.0), (0.05, 0.02), (0.0, 0.0)], "M_MetalDark", seg=12,
                M=T((hx, ly, deck_z + 3.1)))
        l.sphere(0.09, "M_LampGlow", loc=(hx, ly, deck_z + 3.1))
    l.finish(col)

    # Trash bin (interaction: buang sampah) - origin at its base
    t = Builder("Prop_TrashBin")
    tx, ty = -1.15, 2.6
    t.lathe([(0, 0), (0.28, 0), (0.3, 0.05), (0.33, 0.85), (0.35, 0.9), (0.0, 0.9)], "M_PlasticGreen", seg=16,
            M=T((tx, ty, deck_z)))
    t.lathe([(0, 0), (0.37, 0), (0.37, 0.05), (0.2, 0.12), (0, 0.14)], "M_PlasticGreen", seg=16, M=T((tx, ty, deck_z + 0.9)))
    t.box((0.12, 0.04, 0.04), "M_PlasticWhite", loc=(tx, ty, deck_z + 1.06))
    t.text("SAMPAH", 0.1, "M_SignText", M=T((tx, ty - 0.335, deck_z + 0.55), (math.radians(-2), 0, 0)), extrude=0.005)
    t.lathe([(0, 0), (0.26, 0), (0.28, 0.05), (0.3, 0.85), (0.32, 0.9), (0.0, 0.9)], "M_PlasticBlue", seg=16,
            M=T((tx + 0.7, ty, deck_z)))
    t.lathe([(0, 0), (0.34, 0), (0.34, 0.05), (0.2, 0.12), (0, 0.14)], "M_PlasticBlue", seg=16, M=T((tx + 0.7, ty, deck_z + 0.9)))
    t.text("PLASTIK", 0.08, "M_SignText", M=T((tx + 0.7, ty - 0.315, deck_z + 0.55)), extrude=0.005)
    t.finish(col, origin=(tx + 0.35, ty, deck_z))

    # Crates & nets props
    c = Builder("Prop_Crates")
    for k, (cx, cy, cz, rz) in enumerate(((-1.0, -1.0, 0, 0.1), (-1.0, -1.0, 0.36, -0.05), (-0.95, -1.75, 0, 0.3),
                                          (-3.0, -26.0, 0, 0.2), (-2.4, -26.3, 0, -0.3), (-2.7, -26.1, 0.36, 0.0))):
        mat = ("M_PlasticBlue", "M_PlasticOrange", "M_PlasticGreen")[k % 3]
        M = T((cx, cy, deck_z + 0.025 + cz), (0, 0, rz))
        c.box((0.6, 0.42, 0.03), mat, loc=(0, 0, 0.015), M=M)
        for sy in (-1, 1):
            for zz in (0.08, 0.2, 0.31):
                c.box((0.6, 0.03, 0.07), mat, loc=(0, sy * 0.195, zz), M=M)
        for sx in (-1, 1):
            for zz in (0.08, 0.2, 0.31):
                c.box((0.03, 0.42, 0.07), mat, loc=(sx * 0.285, 0, zz), M=M)
    c.ico(0.6, "M_Net", loc=(2.8, -26.5, deck_z + 0.15), subdiv=2, noise=0.25, seed=9, scale=(1.4, 1.0, 0.3), smooth=True)
    for k in range(5):
        c.sphere(0.1, "M_PlasticOrange" if k % 2 else "M_PlasticWhite", loc=(2.1 + k * 0.3, -25.8, deck_z + 0.12))
    c.finish(col)
    return "Dock_Pier.fbx"

def asset_shore(col):
    """Beach + seabed apron around the dock. Grid with fbm noise."""
    import bmesh
    b = Builder("Dock_Shore")
    nx, ny = 48, 36
    xs = np.linspace(-45, 45, nx); ys = np.linspace(-20, 40, ny)
    n = L.fbm(64, 4, 4, 4, 77)
    verts = []
    for j, y in enumerate(ys):
        row = []
        for i, x in enumerate(xs):
            base = np.interp(y, [-20, -4, 4, 9, 40], [-4.0, -1.2, 0.6, 1.0, 1.3])
            curve = 0.6 * math.sin(x * 0.08)
            hh = base + n[int(j / ny * 63), int(i / nx * 63)] * 0.6 - 0.3 + (curve if y < 9 else 0) * 0.5
            if y > 9: hh = 1.0 + max(0, hh - 1.0) * 0.4
            # the beach no longer ends in a straight sand cliff at its left/right ends: it slopes down under the sea
            # like the hill behind it (tester 2026-12-01: "pantainya kepotong")
            side = min(1.0, max(0.0, (abs(x) - 27.0) / 18.0))
            side = side * side * (3 - 2 * side)
            hh = hh * (1 - side) + (-4.3) * side   # down to the seabed depth, no visible step
            row.append(b.bm.verts.new((x, y, hh)))
        verts.append(row)
    faces = []
    for j in range(ny - 1):
        for i in range(nx - 1):
            faces.append(b.bm.faces.new((verts[j][i], verts[j][i + 1], verts[j + 1][i + 1], verts[j + 1][i])))
    b._tag(faces, "M_Sand", smooth=True)
    rng = np.random.default_rng(5)
    for k in range(18):
        x = rng.uniform(-40, 40)
        if abs(x) < 4: x += 8
        y = rng.uniform(-2, 6)
        b.ico(rng.uniform(0.4, 1.3), "M_Rock", loc=(x, y, rng.uniform(-0.3, 0.4)), subdiv=2, noise=0.3, seed=k,
              scale=(1.0, rng.uniform(0.7, 1.2), 0.6))
    b.finish(col)
    return "Dock_Shore.fbx"

# ================================================================ BUILDINGS
def gable_roof(b, w, d, z, rise, over, mat, ridge_mat, axis='x'):
    """Gable roof with ridge along X (axis='x'): two sloped slabs."""
    half = d / 2 + over
    slope = math.atan2(rise, d / 2)
    ln = math.hypot(d / 2 + over, rise + over * rise / (d / 2))
    for s in (1, -1):
        b.box((w + 2 * over, ln, 0.06), mat, loc=(0, s * (d / 4 + over / 2) * 1.0, z + rise / 2 - over * rise / d),
              rot=(-s * slope, 0, 0))
    b.cyl((-w / 2 - over, 0, z + rise + 0.03), (w / 2 + over, 0, z + rise + 0.03), 0.07, 0.07, ridge_mat, seg=8)

def window(b, x, y, z, w, h, frame, glass, facing='y', shutters=None):
    if facing == 'y':
        b.box((w + 0.1, 0.08, 0.07), frame, loc=(x, y, z - h / 2))
        b.box((w + 0.1, 0.08, 0.07), frame, loc=(x, y, z + h / 2))
        b.box((0.07, 0.08, h), frame, loc=(x - w / 2, y, z))
        b.box((0.07, 0.08, h), frame, loc=(x + w / 2, y, z))
        b.box((0.04, 0.06, h), frame, loc=(x, y, z))
        b.box((w, 0.02, h), glass, loc=(x, y, z))
        b.box((w + 0.25, 0.18, 0.05), frame, loc=(x, y - 0.06, z - h / 2 - 0.04))
        if shutters:
            for sx in (-1, 1):
                b.box((w / 2, 0.04, h), shutters, loc=(x + sx * (w * 0.75 + 0.06), y - 0.05, z))
                for k in range(5):
                    b.box((w / 2 - 0.04, 0.05, 0.025), frame, loc=(x + sx * (w * 0.75 + 0.06), y - 0.07, z - h / 2 + (k + 0.5) * h / 5))
    else:
        b.box((0.08, w + 0.1, 0.07), frame, loc=(x, y, z - h / 2))
        b.box((0.08, w + 0.1, 0.07), frame, loc=(x, y, z + h / 2))
        b.box((0.08, 0.07, h), frame, loc=(x, y - w / 2, z))
        b.box((0.08, 0.07, h), frame, loc=(x, y + w / 2, z))
        b.box((0.06, 0.04, h), frame, loc=(x, y, z))
        b.box((0.02, w, h), glass, loc=(x, y, z))

def asset_tpi(col):
    b = Builder("Bldg_TPI")
    W, D, H = 10.0, 7.0, 3.3
    b.box((W + 0.6, D + 0.6, 0.35), "M_Concrete", loc=(0, 0, 0.175))
    for k in range(3):
        b.box((4.0, 0.35, 0.12 * (3 - k)), "M_Concrete", loc=(0, -D / 2 - 0.45 - k * 0.3, 0.06 * (3 - k)))
    b.box((W, 0.25, H), "M_PlasterMint", loc=(0, D / 2, 0.35 + H / 2))                   # back wall
    for xx in np.linspace(-W / 2 + 1.2, W / 2 - 1.2, 6):                                  # roster vents
        for zz in (2.8, 3.1):
            for dx in (-0.3, 0, 0.3):
                b.box((0.22, 0.27, 0.22), "M_PlasterWhite", loc=(xx + dx, D / 2 - 0.01, zz))
                b.box((0.14, 0.29, 0.14), "M_ClothDark", loc=(xx + dx, D / 2 - 0.01, zz))
    for sx in (1, -1):
        b.box((0.25, D, 1.1), "M_PlasterMint", loc=(sx * W / 2, 0, 0.35 + 0.55))         # half side walls
        b.box((0.3, D + 0.05, 0.08), "M_PlasterWhite", loc=(sx * W / 2, 0, 1.47))
    for xx in (-W / 2, -W / 6, W / 6, W / 2):
        for yy in (-D / 2, 0):
            b.box((0.32, 0.32, H), "M_PlasterWhite", loc=(xx, yy, 0.35 + H / 2))
    b.box((W + 0.3, 0.3, 0.35), "M_PlasterWhite", loc=(0, -D / 2, 0.35 + H))
    b.box((W + 0.3, 0.3, 0.35), "M_PlasterWhite", loc=(0, D / 2, 0.35 + H))
    zt = 0.35 + H + 0.17
    for xx in np.linspace(-W / 2, W / 2, 5):                                              # trusses
        b.box((0.12, D, 0.15), "M_WoodDark", loc=(xx, 0, zt))
        for s in (1, -1):
            b.box((0.1, math.hypot(D / 2, 1.6), 0.12), "M_WoodDark", loc=(xx, s * D / 4, zt + 0.8),
                  rot=(-s * math.atan2(1.6, D / 2), 0, 0))
        b.box((0.1, 0.1, 1.6), "M_WoodDark", loc=(xx, 0, zt + 0.8))
    gable_roof(b, W, D, zt + 0.1, 1.6, 0.7, "M_ZincGreen", "M_Zinc")
    for s in (1, -1):                                                                      # gable triangles
        b.prism([(-D / 2, 0), (D / 2, 0), (0, 1.55)], 0.08, "M_PlasterMint",
                M=T((s * W / 2, 0, zt + 0.08), (0, 0, math.pi / 2)))
    # sign
    b.box((5.2, 0.15, 1.0), "M_PaintBlue", loc=(0, -D / 2 - 0.25, zt + 0.55), bevel=0.03)
    b.box((5.4, 0.12, 0.08), "M_PaintWhite", loc=(0, -D / 2 - 0.27, zt + 0.08))
    b.text("TPI LESTARI", 0.55, "M_SignText", M=T((0, -D / 2 - 0.34, zt + 0.7)), extrude=0.03)
    b.text("TEMPAT PELELANGAN IKAN", 0.2, "M_SignText", M=T((0, -D / 2 - 0.34, zt + 0.28)), extrude=0.02)
    # auction tables with tiled tops
    for xx in (-3.0, 0.0, 3.0):
        b.box((2.4, 1.2, 0.08), "M_PlasticWhite", loc=(xx, 0.6, 1.2))
        for dx in (-1.0, 1.0):
            b.box((0.2, 0.9, 0.85), "M_Concrete", loc=(xx + dx, 0.6, 0.35 + 0.42))
        for k in range(3):
            b.box((0.5, 0.3, 0.12), "M_PlasticBlue", loc=(xx - 0.7 + k * 0.7, 0.55, 1.3))
    # scale (timbangan)
    b.box((0.5, 0.5, 0.1), "M_MetalDark", loc=(3.8, -2.4, 0.4))
    b.cyl((3.8, -2.2, 0.45), (3.8, -2.2, 1.6), 0.03, 0.03, "M_MetalDark", seg=6)
    b.cyl((3.8, -2.25, 1.6), (3.8, -2.35, 1.6), 0.18, 0.18, "M_PaintRed", seg=16)
    b.cyl((3.8, -2.36, 1.6), (3.8, -2.37, 1.6), 0.15, 0.15, "M_PlasticWhite", seg=16)
    b.box((0.4, 0.4, 0.04), "M_Metal", loc=(3.8, -2.4, 0.95))
    # price board on back wall
    b.box((2.6, 0.06, 1.4), "M_BoardBlack", loc=(-2.0, D / 2 - 0.16, 2.1))
    b.box((2.7, 0.05, 1.5), "M_Wood", loc=(-2.0, D / 2 - 0.13, 2.1))
    b.text("HARGA HARI INI", 0.15, "M_SignText", M=T((-2.0, D / 2 - 0.2, 2.6)), extrude=0.005)
    for k in range(4):
        b.box((1.8, 0.01, 0.03), "M_PlasticWhite", loc=(-2.0, D / 2 - 0.2, 2.3 - k * 0.25))
    for k in range(3):   # blue drums
        b.lathe([(0, 0), (0.28, 0), (0.29, 0.45), (0.29, 0.85), (0, 0.87)], "M_DrumBlue", seg=14,
                M=T((-4.4 + k * 0.62, 2.6, 0.35)))
    b.finish(col)
    return "Bldg_TPI.fbx"

def asset_shop(col):
    b = Builder("Bldg_Shop")
    W, D, H = 5.0, 4.0, 2.9
    b.box((W + 0.4, D + 0.4, 0.3), "M_Concrete", loc=(0, 0, 0.15))
    b.box((2.0, 0.4, 0.15), "M_Concrete", loc=(0, -D / 2 - 0.35, 0.075))
    z0 = 0.3
    b.box((W, 0.2, H), "M_PlasterYellow", loc=(0, D / 2, z0 + H / 2))
    for sx in (1, -1):
        b.box((0.2, D, H), "M_PlasterYellow", loc=(sx * W / 2, 0, z0 + H / 2))
        window(b, sx * (W / 2 + 0.02), 0.5, z0 + 1.6, 1.0, 0.8, "M_PaintWhite", "M_Glass", facing='x')
    # front: pillars + low counter + header above opening
    for xx in (-W / 2 + 0.3, W / 2 - 0.3):
        b.box((0.6, 0.2, H), "M_PlasterYellow", loc=(xx, -D / 2, z0 + H / 2))
    b.box((W, 0.2, 0.7), "M_PlasterYellow", loc=(0, -D / 2, z0 + H - 0.35))
    b.box((W - 1.2, 0.5, 0.95), "M_Wood", loc=(0, -D / 2 + 0.1, z0 + 0.475))
    b.box((W - 1.1, 0.6, 0.06), "M_WoodDark", loc=(0, -D / 2 + 0.1, z0 + 0.98))
    for k in range(4):   # reels on counter
        b.cyl((-1.2 + k * 0.8, -D / 2, z0 + 1.01), (-1.2 + k * 0.8, -D / 2, z0 + 1.12), 0.09, 0.09,
              ("M_PaintRed", "M_MetalDark", "M_PaintBlue", "M_Metal")[k], seg=14)
    # shelves inside
    for zz in (1.0, 1.6, 2.2):
        b.box((W - 0.6, 0.4, 0.04), "M_Wood", loc=(0, D / 2 - 0.35, z0 + zz))
        for k in range(6):
            b.box((0.25, 0.25, 0.3), ("M_PaintRed", "M_PlasticBlue", "M_PaintYellow", "M_PlasticGreen")[k % 4],
                  loc=(-1.8 + k * 0.7, D / 2 - 0.35, z0 + zz + 0.17))
    # roof (shed) + fascia
    b.box((W + 1.0, D + 1.4, 0.06), "M_ZincBlue", loc=(0, 0.1, z0 + H + 0.35), rot=(math.radians(9), 0, 0))
    b.box((W + 1.0, 0.08, 0.25), "M_PaintWhite", loc=(0, -D / 2 - 0.62, z0 + H + 0.25))
    # awning with scallops
    b.box((W - 0.6, 1.3, 0.04), "M_Awning", loc=(0, -D / 2 - 0.6, z0 + H - 0.55), rot=(math.radians(18), 0, 0))
    for k in range(12):
        x = -W / 2 + 0.45 + k * (W - 0.9) / 11.5
        b.prism([(0, 0), (0.36, 0), (0.18, -0.16)], 0.02, "M_Awning", M=T((x, -D / 2 - 1.22, z0 + H - 0.75)))
    for sx in (1, -1):
        b.cyl((sx * (W / 2 - 0.4), -D / 2 - 1.2, z0), (sx * (W / 2 - 0.4), -D / 2 - 1.2, z0 + H - 0.75), 0.03, 0.03,
              "M_Metal", seg=6)
    # sign + fish silhouette
    b.box((3.6, 0.1, 0.7), "M_PaintBlue", loc=(0, -D / 2 - 0.68, z0 + H + 0.75), bevel=0.02)
    b.text("TOKO PANCING", 0.36, "M_SignText", M=T((0, -D / 2 - 0.74, z0 + H + 0.75)), extrude=0.02)
    fish = [(-0.45, 0), (-0.2, 0.18), (0.15, 0.2), (0.35, 0.05), (0.55, 0.2), (0.55, -0.2), (0.35, -0.05),
            (0.15, -0.2), (-0.2, -0.18)]
    b.prism(fish, 0.06, "M_PaintYellow", M=T((2.3, -D / 2 - 0.68, z0 + H + 0.75), s=0.8))
    # rod rack outside (right)
    rx = W / 2 + 0.35
    b.box((0.12, 1.2, 0.1), "M_Wood", loc=(rx, -0.8, z0 + 0.6))
    b.box((0.12, 1.2, 0.1), "M_Wood", loc=(rx, -0.8, z0 + 0.1))
    for k in range(5):
        yy = -1.3 + k * 0.25
        b.cyl((rx, yy, z0 + 0.12), (rx + 0.25, yy + 0.1, z0 + 2.5), 0.015, 0.006,
              ("M_PaintRed", "M_PaintYellow", "M_ClothDark", "M_PaintBlue", "M_PaintGreen")[k], seg=6)
    # hanging buoys & net
    for k in range(6):
        x = -2.0 + k * 0.8
        b.cyl((x, -D / 2 - 1.0, z0 + H - 0.62), (x, -D / 2 - 1.0, z0 + H - 1.0), 0.006, 0.006, "M_Rope", seg=4)
        b.sphere(0.1, "M_PlasticOrange" if k % 2 == 0 else "M_PlasticWhite", loc=(x, -D / 2 - 1.0, z0 + H - 1.08))
    b.prism([(-1.0, 0), (1.0, 0), (0.8, -1.2), (-0.7, -1.3)], 0.02, "M_Net", M=T((-W / 2 - 0.12, 0.3, z0 + 2.3), (0, 0, math.pi / 2)))
    b.finish(col)
    return "Bldg_Shop.fbx"

def asset_inn(col):
    b = Builder("Bldg_Inn")
    W, D = 6.4, 5.4
    fz = 1.2
    for xx in np.linspace(-W / 2 + 0.2, W / 2 - 0.2, 4):
        for yy in np.linspace(-D / 2 - 1.2, D / 2 - 0.2, 4):
            b.box((0.5, 0.5, 0.2), "M_Concrete", loc=(xx, yy, 0.1))
            b.box((0.18, 0.18, fz), "M_WoodDark", loc=(xx, yy, fz / 2))
    b.box((W + 0.2, D + 1.6, 0.16), "M_Wood", loc=(0, -0.6, fz + 0.08))
    for k, yy in enumerate(np.arange(-D / 2 - 1.35, D / 2, 0.3)):
        pass
    wz = fz + 0.16; H = 2.6
    b.box((W, 0.12, H), "M_WallTeal", loc=(0, D / 2, wz + H / 2))
    for sx in (1, -1):
        b.box((0.12, D, H), "M_WallTeal", loc=(sx * W / 2, 0, wz + H / 2))
        window(b, sx * (W / 2 + 0.03), 0.4, wz + 1.4, 1.0, 1.0, "M_PaintWhite", "M_Glass", facing='x')
    # front wall with door + 2 windows
    fy = -D / 2
    b.box((W, 0.12, 0.8), "M_WallTeal", loc=(0, fy, wz + 0.4))
    b.box((W, 0.12, 0.6), "M_WallTeal", loc=(0, fy, wz + H - 0.3))
    for xx in (-2.6, -0.95, 0.95, 2.6):
        b.box((1.2 if abs(xx) > 2 else 0.5, 0.12, H - 1.4), "M_WallTeal", loc=(xx, fy, wz + 0.8 + (H - 1.4) / 2))
    b.box((1.1, 0.12, 0.8), "M_WallTeal", loc=(0, fy, wz + 0.4))
    for xx in (-1.6, 1.6):
        window(b, xx, fy - 0.04, wz + 1.4, 0.9, 1.1, "M_PaintWhite", "M_Glass", shutters="M_PaintBlue")
    b.box((0.9, 0.08, 2.0), "M_Wood", loc=(0, fy - 0.02, wz + 1.0))                     # door
    b.box((1.1, 0.12, 0.1), "M_PaintWhite", loc=(0, fy - 0.03, wz + 2.05))
    b.sphere(0.04, "M_Metal", loc=(0.3, fy - 0.08, wz + 1.0))
    # veranda railing with balusters
    vy = -D / 2 - 1.35
    for xx in np.arange(-W / 2 + 0.1, W / 2, 0.22):
        if abs(xx) < 0.6: continue
        b.box((0.05, 0.05, 0.8), "M_PaintWhite", loc=(xx, vy, wz + 0.4))
    for sx in (1, -1):
        b.box((W / 2 - 0.6, 0.08, 0.08), "M_PaintWhite", loc=(sx * (W / 4 + 0.3), vy, wz + 0.82))
        b.box((0.16, 0.16, H + 0.1), "M_WoodDark", loc=(sx * (W / 2 - 0.05), vy, wz + H / 2))
    # stairs
    for k in range(6):
        b.box((1.1, 0.3, 0.06), "M_Wood", loc=(0, vy - 0.25 - k * 0.27, wz - 0.2 - k * 0.2))
    for sx in (1, -1):
        b.box((0.06, 1.9, 0.25), "M_WoodDark", loc=(sx * 0.57, vy - 0.9, wz - 0.65), rot=(math.radians(-36), 0, 0))
    # roof (gable, tiles) covering veranda
    rz = wz + H
    b.box((W + 0.2, D + 1.6, 0.12), "M_PaintWhite", loc=(0, -0.6, rz + 0.06))
    roof_d = D + 1.6
    b_rot = math.atan2(1.8, roof_d / 2)
    for s in (1, -1):
        ln = math.hypot(roof_d / 2 + 0.6, 1.8 + 0.6 * 1.8 / (roof_d / 2))
        b.box((W + 1.0, ln, 0.08), "M_RoofShingle", loc=(0, -0.6 + s * (roof_d / 4 + 0.3), rz + 0.12 + 0.9 - 0.3 * 1.8 / (roof_d / 2)),
              rot=(-s * b_rot, 0, 0))
    b.cyl((-W / 2 - 0.5, -0.6, rz + 2.0), (W / 2 + 0.5, -0.6, rz + 2.0), 0.09, 0.09, "M_WoodDark", seg=8)
    for s in (1, -1):
        b.prism([(-roof_d / 2, 0), (roof_d / 2, 0), (0, 1.8)], 0.1, "M_WallTeal", M=T((s * W / 2, -0.6, rz + 0.12), (0, 0, math.pi / 2)))
        b.cyl((s * (W / 2 + 0.07), -0.6, rz + 0.9), (s * (W / 2 + 0.1), -0.6, rz + 0.9), 0.25, 0.25, "M_PaintWhite", seg=12)
    # hanging sign + lanterns
    b.cyl((-0.6, vy + 0.05, rz), (-0.6, vy + 0.05, rz - 0.35), 0.01, 0.01, "M_Rope", seg=4)
    b.cyl((0.6, vy + 0.05, rz), (0.6, vy + 0.05, rz - 0.35), 0.01, 0.01, "M_Rope", seg=4)
    b.box((1.8, 0.06, 0.45), "M_Wood", loc=(0, vy + 0.05, rz - 0.55), bevel=0.02)
    b.text("PENGINAPAN", 0.2, "M_SignText", M=T((0, vy + 0.01, rz - 0.55)), extrude=0.01)
    for xx in (-0.75, 0.75):
        b.lathe([(0, 0), (0.08, 0), (0.1, 0.12), (0.06, 0.22), (0, 0.24)], "M_MetalDark", seg=8, M=T((xx, fy - 0.15, wz + 2.15)))
        b.sphere(0.06, "M_LampGlow", loc=(xx, fy - 0.15, wz + 2.25))
    # potted plants
    for xx in (-2.6, 2.6):
        b.lathe([(0, 0), (0.18, 0), (0.24, 0.35), (0, 0.35)], "M_PaintRed", seg=10, M=T((xx, vy + 0.3, wz)))
        b.ico(0.32, "M_Bush", loc=(xx, vy + 0.3, wz + 0.6), subdiv=2, noise=0.25, seed=int(xx * 10) % 7 + 1)
    b.finish(col)
    return "Bldg_Inn.fbx"

# ================================================================ FISH
def fish_body(b, prof, mat, n_st=22, n_ring=14, length=1.0):
    """prof: dict of arrays over t (0 snout .. 1 tail base): h, w, c (centre z). Body along Y (-Y head)."""
    secs = []
    for i in range(n_st):
        t = i / (n_st - 1)
        t2 = t ** 0.9
        h = interp(t2, *prof['h']); w = interp(t2, *prof['w']); c = interp(t2, *prof['c'])
        y = -length / 2 + t * length
        sec = []
        for j in range(n_ring):
            a = 2 * math.pi * j / n_ring - math.pi / 2       # j=0 belly
            ca, sa = math.cos(a), math.sin(a)
            e = prof.get('e', 0.8)
            x = w * (abs(ca) ** e) * (1 if ca >= 0 else -1)
            z = c + h * (abs(sa) ** e) * (1 if sa >= 0 else -1)
            sec.append(Vector((x, y, z)))
        secs.append(sec)
    # UV around: we want v=0 belly -> 0.5 back -> 1 belly; ring j=0 is belly -> j/n
    return b.loft(secs, mat, cap_start=True, cap_end=True, smooth=True)

def fin(b, pts_yz, mat, at=(0, 0, 0), thick=0.01, rot=(0, 0, 0)):
    """Fin polygon in the body's YZ plane (thin along X)."""
    b.prism([(y, z) for y, z in pts_yz], thick, mat, M=T(at, (rot[0], rot[1], rot[2] + math.pi / 2)))

def fin_flat(b, pts_xy, mat, at, thick=0.008, rot=(0, 0, 0)):
    """Horizontal fin (pectoral) in XY plane, thin along Z."""
    b.prism([(x, y) for x, y in pts_xy], thick, mat, M=T(at, (rot[0] + math.pi / 2, rot[1], rot[2])))

def eyes(b, y, z, x, r):
    for s in (1, -1):
        b.sphere(r, "M_EyeWhite", loc=(s * x, y, z), seg=10, rings=6)
        b.sphere(r * 0.6, "M_Eye", loc=(s * (x + r * 0.5), y - r * 0.1, z), seg=8, rings=6)

def tail_fin(col, name, mat, pts, at, thick=0.012):
    t = Builder(name)
    fin(t, pts, mat, at=at, thick=thick)
    t.cyl((0, at[1] - 0.03, at[2]), (0, at[1] + 0.02, at[2]), 0.02, 0.012, mat, seg=6)
    return t.finish(col, origin=at)

def asset_fish(col, kind):
    pre = kind.capitalize()
    b = Builder(pre + "_Body")
    if kind == "kembung":   # Indian mackerel: slim fusiform
        prof = dict(h=([0, .12, .35, .7, 1], [.02, .1, .13, .07, .025]), w=([0, .2, .5, 1], [.015, .06, .065, .015]),
                    c=([0, 1], [0, 0]), e=0.85)
        body, finm, fishm = "M_FishKembung", "M_FinKembung", "M_FishKembung"
        fish_body(b, prof, body)
        fin(b, [(-0.12, 0), (-0.05, 0.1), (0.02, 0.0)], finm, at=(0, 0, 0.12))
        fin(b, [(0.12, 0), (0.18, 0.06), (0.28, 0.0)], finm, at=(0, 0, 0.09))
        fin(b, [(0.12, 0), (0.18, -0.05), (0.28, 0.0)], finm, at=(0, 0, -0.08))
        for k in range(5):
            yy = 0.3 + k * 0.035
            fin(b, [(yy, 0), (yy + 0.02, 0.03), (yy + 0.03, 0)], finm, at=(0, 0, interp(yy + 0.5, [0, .7, 1], [.1, .07, .025]) * 0.9))
        eyes(b, -0.4, 0.025, 0.035, 0.022)
        tail = [(0, 0.02), (0.14, 0.13), (0.18, 0.12), (0.08, 0), (0.18, -0.12), (0.14, -0.13), (0, -0.02)]
        pect = [(0, 0), (0.07, 0.04), (0.1, 0.12), (0.02, 0.05)]
        b_pect_at = 0.3
    elif kind == "kakap":   # red snapper: deep body, sloping head, spiny dorsal
        prof = dict(h=([0, .1, .3, .55, .8, 1], [.03, .15, .21, .19, .1, .045]),
                    w=([0, .25, .55, 1], [.02, .07, .07, .02]), c=([0, .3, 1], [-0.02, 0.01, 0.0]), e=0.9)
        body, finm = "M_FishKakap", "M_FinKakap"
        fish_body(b, prof, body)
        spines = [(-0.2, 0)] + [(-0.18 + k * 0.045, 0.08 + 0.03 * math.sin(k)) for k in range(9)] + [(0.24, 0.05), (0.3, 0)]
        fin(b, spines + [(0.3, 0)], finm, at=(0, 0, 0.18))
        fin(b, [(0.08, 0), (0.15, -0.1), (0.28, -0.04), (0.28, 0)], finm, at=(0, 0, -0.16))
        fin(b, [(-0.15, 0), (-0.08, -0.12), (-0.02, 0)], finm, at=(0, 0, -0.18))
        eyes(b, -0.38, 0.06, 0.045, 0.028)
        tail = [(0, 0.04), (0.14, 0.17), (0.2, 0.16), (0.14, 0), (0.2, -0.16), (0.14, -0.17), (0, -0.04)]
        pect = [(0, 0), (0.06, 0.03), (0.12, 0.15), (0.02, 0.06)]
        b_pect_at = 0.28
    elif kind == "tuna":    # yellowfin: torpedo, long sickle fins, finlets
        prof = dict(h=([0, .1, .35, .65, .9, 1], [.03, .12, .17, .12, .04, .02]),
                    w=([0, .2, .45, .9, 1], [.03, .1, .12, .03, .02]), c=([0, 1], [0, 0]), e=0.75)
        body, finm = "M_FishTuna", "M_FinTuna"
        fish_body(b, prof, body)
        fin(b, [(-0.12, 0), (-0.06, 0.12), (0.02, 0.02), (0.05, 0)], "M_FinTuna", at=(0, 0, 0.15))
        fin(b, [(0.08, 0), (0.12, 0.28), (0.18, 0.0)], finm, at=(0, 0, 0.12))
        fin(b, [(0.1, 0), (0.15, -0.26), (0.2, 0.0)], finm, at=(0, 0, -0.11))
        for k in range(7):
            yy = 0.24 + k * 0.032
            zz = interp(yy + 0.5, [0, .65, .9, 1], [.17, .12, .04, .02])
            fin(b, [(yy, 0), (yy + 0.015, 0.025), (yy + 0.025, 0)], finm, at=(0, 0, zz * 0.92))
            fin(b, [(yy, 0), (yy + 0.015, -0.025), (yy + 0.025, 0)], finm, at=(0, 0, -zz * 0.92))
        eyes(b, -0.4, 0.035, 0.05, 0.026)
        tail = [(0, 0.02), (0.1, 0.12), (0.2, 0.24), (0.16, 0.08), (0.12, 0), (0.16, -0.08), (0.2, -0.24), (0.1, -0.12), (0, -0.02)]
        pect = [(0, 0), (0.05, 0.02), (0.3, 0.08), (0.04, 0.04)]
        b_pect_at = 0.3
    elif kind == "hiu":     # scalloped hammerhead
        prof = dict(h=([0, .08, .3, .6, .9, 1], [.03, .07, .1, .08, .035, .025]),
                    w=([0, .1, .3, .7, 1], [.06, .07, .1, .05, .02]), c=([0, 1], [0, 0.0]), e=0.8)
        body, finm = "M_FishHiu", "M_FinHiu"
        fish_body(b, prof, body)
        hammer = [(-0.3, -0.04), (-0.32, 0.0), (-0.22, 0.05), (0.22, 0.05), (0.32, 0.0), (0.3, -0.04), (0.06, -0.02), (-0.06, -0.02)]
        b.prism([(x, y) for x, y in hammer], 0.035, body, M=T((0, -0.47, 0.0), (math.pi / 2, 0, 0)), smooth=True)
        for s in (1, -1):
            b.sphere(0.016, "M_Eye", loc=(s * 0.31, -0.47, 0.0))
        fin(b, [(-0.1, 0), (-0.02, 0.25), (0.06, 0.04), (0.1, 0)], finm, at=(0, 0, 0.09))
        fin(b, [(0.3, 0), (0.33, 0.05), (0.36, 0)], finm, at=(0, 0, 0.05))
        fin(b, [(0.28, 0), (0.31, -0.05), (0.34, 0)], finm, at=(0, 0, -0.04))
        tail = [(0, 0.02), (0.12, 0.12), (0.26, 0.3), (0.2, 0.08), (0.14, 0.0), (0.1, -0.11), (0.06, -0.08), (0, -0.02)]
        pect = [(0, 0), (0.08, 0.05), (0.24, 0.12), (0.04, 0.08)]
        b_pect_at = 0.28
    for s in (1, -1):
        fin_flat(b, [(s * p[1], -p[0]) for p in pect], finm,
                 at=(s * interp(b_pect_at, [0, .2, .5, 1], [.015, .06, .065, .015]) * 0.9, -0.5 + b_pect_at, -0.02),
                 rot=(0, s * 0.3, 0))
    b.finish(col)
    tail_fin(col, pre + "_Tail", finm, tail, at=(0, 0.48, interp(1, [0, 1], [0, 0])))
    return {"kembung": "Fish_Kembung.fbx", "kakap": "Fish_Kakap.fbx", "tuna": "Fish_Tuna.fbx", "hiu": "Fish_HiuMartil.fbx"}[kind]

def asset_turtle(col):
    import bmesh
    b = Builder("Penyu_Body")
    W, Lt, H = 0.36, 0.5, 0.15
    nr, na = 10, 36
    def pos(r, phi):
        serr = 1.0 - (0.05 * abs(math.sin(phi * 13)) if math.sin(phi) > 0.35 and r > 0.95 else 0.0)
        x = math.cos(phi) * W * r * serr; y = math.sin(phi) * Lt * r * serr
        ridge = 0.015 * max(0, 1 - abs(math.cos(phi)) * 4) * (1 - r)            # central keel ridge
        z = H * max(0.0, 1 - r * r) ** 0.6 + ridge + 0.01 * math.cos(r * 14) * (1 - r)
        return Vector((x, y, z))
    centre = b.bm.verts.new(pos(0, 0))
    rings = [[b.bm.verts.new(pos(k / nr, 2 * math.pi * m / na)) for m in range(na)] for k in range(1, nr + 1)]
    skirt = [b.bm.verts.new(Vector((v.co.x * 0.97, v.co.y * 0.97, -0.015))) for v in rings[-1]]
    faces = []
    for m in range(na):
        faces.append(b.bm.faces.new((centre, rings[0][m], rings[0][(m + 1) % na])))
    for k in range(nr - 1):
        for m in range(na):
            m2 = (m + 1) % na
            faces.append(b.bm.faces.new((rings[k][m], rings[k + 1][m], rings[k + 1][m2], rings[k][m2])))
    for m in range(na):
        m2 = (m + 1) % na
        faces.append(b.bm.faces.new((rings[-1][m], skirt[m], skirt[m2], rings[-1][m2])))
    import bmesh as _bm
    _bm.ops.recalc_face_normals(b.bm, faces=faces)
    for f in faces:
        if f.normal.z < -0.2 and f.calc_center_median().z > 0.05:
            pass
        for lp in f.loops:
            c = lp.vert.co
            lp[b.uv].uv = (c.x / (2 * W) + 0.5, c.y / (2 * Lt) + 0.5)
        f[b.custom] = 1
    b._tag(faces, "M_TurtleShell", smooth=True)
    b.sphere((W * 0.92, Lt * 0.92, 0.04), "M_TurtleBelly", loc=(0, 0, 0.0), seg=16, rings=8)  # plastron
    b.cyl((0, -Lt * 0.8, 0.02), (0, -Lt - 0.06, 0.05), 0.07, 0.06, "M_TurtleSkin", seg=10)
    b.sphere((0.075, 0.1, 0.065), "M_TurtleSkin", loc=(0, -Lt - 0.13, 0.06))
    b.cyl((0, -Lt - 0.21, 0.055), (0, -Lt - 0.27, 0.035), 0.03, 0.005, "M_PaintYellow", seg=8)     # beak
    for s in (1, -1):
        b.sphere(0.017, "M_Eye", loc=(s * 0.06, -Lt - 0.17, 0.085))
    b.cyl((0, Lt * 0.9, 0.0), (0, Lt + 0.1, -0.01), 0.03, 0.005, "M_TurtleSkin", seg=8)
    b.finish(col)
    front = [(0, 0.03), (0.15, 0.05), (0.38, -0.02), (0.42, -0.08), (0.2, -0.06), (0, -0.04)]
    rear = [(0, 0.03), (0.12, 0.02), (0.16, -0.05), (0.06, -0.07), (0, -0.04)]
    for nm, pts, at, s in (("FlipperFL", front, (-W * 0.8, -Lt * 0.55, 0.02), -1), ("FlipperFR", front, (W * 0.8, -Lt * 0.55, 0.02), 1),
                           ("FlipperBL", rear, (-W * 0.75, Lt * 0.65, 0.01), -1), ("FlipperBR", rear, (W * 0.75, Lt * 0.65, 0.01), 1)):
        f = Builder("Penyu_" + nm)
        fin_flat(f, [(s * x, y) for x, y in pts], "M_TurtleSkin", at=at, thick=0.025)
        f.finish(col, origin=at)
    return "Fish_Penyu.fbx"

# ================================================================ CORALS & REEF PROPS
def _branch(b, p, d, length, r, depth, rng, mat):
    end = p + d * length
    b.cyl(p, end, r, r * 0.72, mat, seg=6, caps=False)
    if depth == 0:
        b.sphere(r * 0.8, mat, loc=end, seg=6, rings=4)
        return
    n = 2 if rng.random() < 0.6 else 3
    for k in range(n):
        axis = Vector((rng.normal(), rng.normal(), 0)).normalized()
        q = Matrix.Rotation(rng.uniform(0.35, 0.7), 3, axis)
        nd = (q @ d).normalized()
        nd.z = max(nd.z, 0.25); nd.normalize()
        _branch(b, end, nd, length * rng.uniform(0.7, 0.85), r * 0.72, depth - 1, rng, mat)

def asset_coral_branching(col):
    rng = np.random.default_rng(3)
    b = Builder("Coral_Branching")
    b.ico(0.45, "M_Rock", loc=(0, 0, 0.05), subdiv=2, noise=0.3, seed=2, scale=(1.2, 1.0, 0.45))
    for k in range(5):
        a = k * math.pi * 2 / 5 + rng.uniform(-0.3, 0.3)
        d = Vector((math.cos(a) * 0.4, math.sin(a) * 0.4, 1)).normalized()
        _branch(b, Vector((math.cos(a) * 0.15, math.sin(a) * 0.15, 0.15)), d, 0.36, 0.065, 3, rng, "M_CoralPink")
    b.finish(col)
    return "Coral_Branching.fbx"

def asset_coral_brain(col):
    b = Builder("Coral_Brain")
    fs = b.ico(0.6, "M_CoralOrange", loc=(0, 0, 0), subdiv=4, smooth=True, scale=(1, 1, 0.7))
    vs = {v for f in fs for v in f.verts}
    for v in vs:
        c = v.co
        if c.z < 0: c.z *= 0.2
        g = math.sin(c.x * 22 + 3 * math.sin(c.y * 9)) * math.sin(c.y * 20 + 3 * math.sin(c.x * 7))
        c *= 1 + 0.035 * g
    b.finish(col)
    return "Coral_Brain.fbx"

def asset_coral_fan(col):
    rng = np.random.default_rng(11)
    b = Builder("Coral_Fan")
    def br(p, ang, length, r, depth):
        d = Vector((math.cos(ang), 0, math.sin(ang)))
        end = p + d * length
        b.cyl(p, end, r, r * 0.8, "M_CoralPurple", seg=5, caps=False)
        if depth == 0: return
        for s in (-1, 1):
            br(end, ang + s * rng.uniform(0.25, 0.5), length * 0.78, r * 0.8, depth - 1)
    br(Vector((0, 0, 0)), math.pi / 2, 0.35, 0.035, 6)
    b.ico(0.12, "M_Rock", loc=(0, 0, 0), subdiv=1, noise=0.2, seed=4)
    b.finish(col)
    return "Coral_Fan.fbx"

def asset_coral_table(col):
    b = Builder("Coral_Table")
    prof = [(0.08, 0), (0.1, 0.05), (0.07, 0.35), (0.25, 0.42), (0.7, 0.48), (0.78, 0.5), (0.8, 0.53), (0.7, 0.56),
            (0.3, 0.55), (0.0, 0.57)]
    fs = b.lathe(prof, "M_CoralYellow", seg=24)
    vs = {v for f in fs for v in f.verts}
    for v in vs:
        a = math.atan2(v.co.y, v.co.x)
        rr = math.hypot(v.co.x, v.co.y)
        if rr > 0.3:
            v.co.z += 0.03 * math.sin(a * 7) * (rr / 0.8)
            s = 1 + 0.08 * math.sin(a * 5 + 1)
            v.co.x *= s; v.co.y *= s
    b.ico(0.2, "M_Rock", loc=(0, 0, 0), subdiv=1, noise=0.2, seed=6, scale=(1, 1, 0.5))
    b.finish(col)
    return "Coral_Table.fbx"

def asset_seaweed(col):
    rng = np.random.default_rng(13)
    b = Builder("Seaweed")
    for k in range(7):
        x, y = rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3)
        hgt = rng.uniform(0.6, 1.2)
        pts = [(x + 0.08 * math.sin(i * 0.9 + k), y + 0.05 * math.cos(i * 0.7), hgt * i / 8) for i in range(9)]
        for i in range(8):
            p0, p1 = Vector(pts[i]), Vector(pts[i + 1])
            w = 0.06 * (1 - i / 9)
            b.prism([(-w, p0.z), (w, p0.z), (w * 0.8, p1.z), (-w * 0.8, p1.z)], 0.005, "M_Seaweed",
                    M=T((p0.x, p0.y, 0), (0, 0, k)))
    b.finish(col)
    return "Seaweed.fbx"

def asset_rocks(col):
    b = Builder("Reef_Rock")
    rng = np.random.default_rng(21)
    for k in range(5):
        b.ico(rng.uniform(0.4, 0.9), "M_Rock", loc=(rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8), 0.1), subdiv=2,
              noise=0.3, seed=k + 30, scale=(1.0, 0.9, 0.6))
    b.finish(col)
    return "Reef_Rock.fbx"

# ================================================================ TRASH & BUOY
def asset_trash(col):
    b = Builder("Trash_Bottle")
    b.lathe([(0, 0), (0.035, 0), (0.038, 0.01), (0.038, 0.14), (0.03, 0.17), (0.015, 0.2), (0.014, 0.22), (0, 0.22)],
            "M_BottleBlue", seg=12)
    b.cyl((0, 0, 0.215), (0, 0, 0.24), 0.016, 0.016, "M_BottleCap", seg=10)
    b.cyl((0, 0, 0.06), (0, 0, 0.11), 0.0395, 0.0395, "M_PaintRed", seg=12, caps=False)
    b.finish(col)
    g = Builder("Trash_Bag")
    g.ico(0.14, "M_BagWhite", loc=(0, 0, 0.06), subdiv=2, noise=0.3, seed=8, scale=(1.2, 1.0, 0.5), smooth=True)
    g.torus(0.05, 0.008, "M_BagWhite", loc=(-0.06, 0, 0.12), rot=(math.pi / 2, 0, 0.3), seg=10, ring=4)
    g.torus(0.05, 0.008, "M_BagWhite", loc=(0.06, 0, 0.12), rot=(math.pi / 2, 0, -0.3), seg=10, ring=4)
    g.finish(col)
    return "Trash.fbx"

def asset_buoy(col):
    b = Builder("Buoy_Marker")
    b.lathe([(0, -0.4), (0.12, -0.35), (0.35, -0.05), (0.38, 0.1), (0.25, 0.3), (0.05, 0.38), (0, 0.4)],
            "M_PlasticOrange", seg=16)
    b.cyl((0, 0, 0.35), (0, 0, 1.5), 0.025, 0.02, "M_MetalDark", seg=6)
    b.prism([(0, 0), (0.4, 0.1), (0, 0.25)], 0.01, "M_PaintYellow", M=T((0, 0, 1.2)))
    b.cyl((0, 0, 0.1), (0, 0, 0.18), 0.39, 0.39, "M_PlasticWhite", seg=16, caps=False)
    b.sphere(0.05, "M_LampGlow", loc=(0, 0, 1.55))
    b.finish(col)
    return "Buoy_Marker.fbx"

# ================================================================ NPCs
def asset_npc(col, kind):
    pre = "NPC" + kind.capitalize()
    b = Builder(pre + "_Body")
    shirt = {"nelayan": "M_Batik", "juragan": "M_BatikRed", "petugas": "M_ClothNavy", "ibu": "M_Hijab"}[kind]
    lower = {"nelayan": "M_Plaid", "juragan": "M_ClothDark", "petugas": "M_ClothKhaki", "ibu": "M_Batik"}[kind]
    belly = 1.25 if kind == "juragan" else 1.0
    # legs + feet
    for s in (1, -1):
        b.cyl((s * 0.1, 0, 0.08), (s * 0.1, 0, 0.75), 0.06, 0.07, "M_Skin" if kind == "nelayan" else lower, seg=8)
        b.box((0.1, 0.22, 0.06), "M_ClothDark", loc=(s * 0.1, -0.04, 0.03), bevel=0.02)
    # lower garment (sarung / skirt) or trousers
    if kind in ("nelayan", "ibu"):
        b.lathe([(0.0, 0.35 if kind == "nelayan" else 0.08), (0.2, 0.35 if kind == "nelayan" else 0.08), (0.2, 0.6), (0.19, 0.9), (0, 0.95)],
                lower, seg=14)
    else:
        b.lathe([(0, 0.7), (0.2, 0.7), (0.19 * belly, 0.9), (0, 0.95)], lower, seg=14)
    # torso loft
    secs = []
    for i, (z, rx, ry) in enumerate(((0.88, 0.19, 0.13), (1.0, 0.2 * belly, 0.15 * belly), (1.15, 0.21 * belly, 0.15 * belly),
                                     (1.3, 0.22, 0.13), (1.42, 0.2, 0.12), (1.47, 0.08, 0.07))):
        secs.append([Vector((math.cos(a) * rx, math.sin(a) * ry, z)) for a in (2 * math.pi * k / 14 for k in range(14))])
    b.loft(secs, shirt, smooth=True, uv_custom=False)
    b.cyl((0, 0, 1.44), (0, 0, 1.56), 0.05, 0.05, "M_Skin", seg=8)
    # arms
    for s in (1, -1):
        sh = Vector((s * 0.24, 0, 1.4)); el = Vector((s * 0.3, -0.03, 1.12)); wr = Vector((s * 0.27, -0.12, 0.9))
        b.cyl(sh, el, 0.055, 0.05, shirt, seg=8)
        b.sphere(0.055, shirt, loc=sh, seg=8, rings=6)
        b.cyl(el, wr, 0.045, 0.038, "M_Skin" if kind != "ibu" else shirt, seg=8)
        b.sphere(0.05, "M_Skin", loc=wr + Vector((0, -0.02, -0.04)), seg=8, rings=6)
    if kind == "petugas":
        b.box((0.08, 0.02, 0.05), "M_PaintYellow", loc=(0.1, -0.135, 1.3))
        b.box((0.44, 0.02, 0.04), "M_ClothDark", loc=(0, -0.15, 0.92))
    b.finish(col)
    h = Builder(pre + "_Head")
    hz = 1.56
    h.sphere((0.11, 0.12, 0.13), "M_Skin", loc=(0, 0, hz + 0.11), seg=14, rings=10)
    h.sphere(0.022, "M_Skin", loc=(0, -0.12, hz + 0.1))
    for s in (1, -1):
        h.sphere(0.014, "M_Eye", loc=(s * 0.04, -0.105, hz + 0.135))
        h.box((0.04, 0.01, 0.01), "M_ClothDark", loc=(s * 0.04, -0.11, hz + 0.165))
        h.sphere((0.02, 0.012, 0.03), "M_Skin", loc=(s * 0.11, 0, hz + 0.11))
    h.box((0.05, 0.01, 0.008), "M_PaintRed", loc=(0, -0.118, hz + 0.055))
    if kind == "nelayan":   # caping (conical straw hat)
        h.lathe([(0, 0), (0.34, 0), (0.3, 0.02), (0.06, 0.16), (0, 0.18)], "M_Straw", seg=20, M=T((0, 0, hz + 0.19)))
    elif kind == "juragan":  # peci
        h.cyl((0, 0, hz + 0.18), (0, 0, hz + 0.27), 0.115, 0.1, "M_ClothDark", seg=16)
        h.box((0.18, 0.012, 0.04), "M_ClothDark", loc=(0, -0.1, hz - 0.05))   # moustache
    elif kind == "petugas":  # cap
        h.sphere((0.12, 0.13, 0.07), "M_ClothNavy", loc=(0, 0.0, hz + 0.2), seg=14, rings=8)
        h.box((0.16, 0.12, 0.015), "M_ClothNavy", loc=(0, -0.15, hz + 0.19))
        h.box((0.05, 0.01, 0.03), "M_PaintYellow", loc=(0, -0.125, hz + 0.24))
    elif kind == "ibu":      # kerudung
        h.sphere((0.13, 0.14, 0.15), "M_Hijab", loc=(0, 0.015, hz + 0.115), seg=14, rings=10)
        h.lathe([(0.0, -0.12), (0.22, -0.12), (0.14, 0.0), (0.0, 0.02)], "M_Hijab", seg=14, M=T((0, 0, hz)))
        # face opening: re-add face skin slightly in front
        h.sphere((0.085, 0.05, 0.1), "M_Skin", loc=(0, -0.095, hz + 0.1), seg=12, rings=8)
        for s in (1, -1):
            h.sphere(0.013, "M_Eye", loc=(s * 0.035, -0.138, hz + 0.13))
    h.finish(col, origin=(0, 0, hz))
    return {"nelayan": "NPC_Nelayan.fbx", "juragan": "NPC_Juragan.fbx", "petugas": "NPC_Petugas.fbx", "ibu": "NPC_Ibu.fbx"}[kind]

# ================================================================ PALM
def asset_palm(col):
    rng = np.random.default_rng(17)
    b = Builder("Palm")
    pts = bezier((0, 0, 0), (0.4, 0, 3.5), (1.4, 0.2, 6.0), 12)
    for i in range(len(pts) - 1):
        r0 = 0.22 - 0.1 * i / 12; r1 = 0.22 - 0.1 * (i + 1) / 12
        b.cyl(pts[i], pts[i + 1], r0, r1, "M_PalmBark", seg=10, caps=(i == 0))
        b.torus(r0 * 1.02, 0.02, "M_PalmBark", loc=pts[i], rot=(0, -0.05 * i, 0), seg=10, ring=4)
    top = pts[-1]
    for k in range(3):
        a = k * 2.1
        b.sphere(0.13, "M_Coconut", loc=top + Vector((math.cos(a) * 0.16, math.sin(a) * 0.16, -0.18)))
    for k in range(10):
        a = k * 2 * math.pi / 10 + rng.uniform(-0.15, 0.15)
        ln = rng.uniform(2.4, 3.0)
        droop = rng.uniform(0.9, 1.4)
        d = Vector((math.cos(a), math.sin(a), 0))
        side = Vector((-math.sin(a), math.cos(a), 0))
        n = 10
        spine = [top + d * (ln * i / n) + Vector((0, 0, 0.6 * math.sin(math.pi * i / n * 0.6) - droop * (i / n) ** 2)) for i in range(n + 1)]
        secs = []
        for i, p in enumerate(spine):
            w = 0.45 * math.sin(math.pi * min(1, i / n * 1.05)) + 0.02
            dip = Vector((0, 0, -0.12 * w))
            secs.append([p + side * w + dip, p, p - side * w + dip])
        b.loft(secs, "M_PalmLeaf", closed=False, smooth=True, uv_v=[0, 0.5, 1.0])
        # back faces (double-sided)
        fs = b.loft([list(reversed(s)) for s in secs], "M_PalmLeaf", closed=False, smooth=True, uv_v=[0, 0.5, 1.0])
        for f in fs:
            for v in f.verts:
                pass
        import bmesh as _bm
        for f in fs:
            for vv in f.verts: vv.co.z -= 0.005
    b.finish(col)
    return "Palm.fbx"

# ================================================================ RUN
ASSETS = {
    "boat": asset_boat, "trawler": asset_trawler, "patrol": asset_patrol,
    "pier": asset_pier, "shore": asset_shore,
    "tpi": asset_tpi, "shop": asset_shop, "inn": asset_inn,
    "kembung": lambda c: asset_fish(c, "kembung"), "kakap": lambda c: asset_fish(c, "kakap"),
    "tuna": lambda c: asset_fish(c, "tuna"), "hiu": lambda c: asset_fish(c, "hiu"), "penyu": asset_turtle,
    "coral_branching": asset_coral_branching, "coral_brain": asset_coral_brain, "coral_fan": asset_coral_fan,
    "coral_table": asset_coral_table, "seaweed": asset_seaweed, "rocks": asset_rocks,
    "trash": asset_trash, "buoy": asset_buoy, "palm": asset_palm,
    **D.ASSETS,
    **G.ASSETS,
    **S2.ASSETS,
    **P.ASSETS,
}
# per-asset-group source .blend files (MASTER doc: Blender/<group>.blend)
BLEND_GROUPS = {
    "Boat_KMHarapanII": ["boat"],
    "Patrol_And_Trawler_Boats": ["patrol", "trawler", "penadah", *S2.BOAT_KEYS],
    "Dock_Buildings_Props": ["pier", "shore", "tpi", "shop", "inn", "fuel", "palm", "sorting_table", "mangrove", "prop_noticeboard"],
    "Fish_Species_Pack": ["kembung", "kakap", "kerapu", "ekorkuning", "napoleon", "penyu", "cumi", "tongkol", "tenggiri",
                          "tuna", "hiu", "manta", "dolphin", *S2.SPECIES_KEYS],
    "Environment_Corals_Trash": ["coral_branching", "coral_brain", "coral_fan", "coral_table", "seaweed", "rocks", "trash",
                                 "buoy", "ghostnet", "bioreeftek"],
    "Characters_NPC": ["npc_raka", "npc_sabar", "npc_larasati", "npc_darma", "npc_sari"],
    "Fishing_Gear_Props": ["gear_bubu", "gear_finenet", "gear_bomb", "gear_bobber", "prop_flare", *S2.GEAR_KEYS],
}

EXPORT_SCRIPT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "ekspor_ke_unity.py")


def save_group_blends(rebuilt):
    """Writes the editable Blender/<Group>.blend for every group that has an asset rebuilt in this run.
    Each file is a normal scene to open in Blender: one collection DL_<asset> per asset (custom properties dl_fbx and
    dl_offset tell the exporter which FBX to write), textures linked with relative paths, and the "Ekspor_ke_Unity"
    text to export hand edits. Groups without a rebuilt asset are left alone, so hand edits there are never touched;
    an existing file is copied to Blender/_cadangan/ before it is replaced.
    Must run last: it reopens the review file once per group and leaves the review file open."""
    import shutil, time
    review = L.BLEND_PATH
    out_dir = os.path.dirname(review)
    stamp = time.strftime("%Y%m%d_%H%M%S")
    out = []
    for g, keys in BLEND_GROUPS.items():
        if not any(k in rebuilt for k in keys):
            continue
        path = os.path.join(out_dir, g + ".blend")
        bpy.ops.wm.open_mainfile(filepath=review)
        keep = {"DL_" + k for k in keys}
        for c in list(bpy.data.collections):
            if c.name.startswith("DL_") and c.name != "DL_Assets" and c.name not in keep:
                for ob in list(c.objects):
                    bpy.data.objects.remove(ob, do_unlink=True)
                bpy.data.collections.remove(c)
        n = sum(len(bpy.data.collections["DL_" + k].objects) for k in keys if "DL_" + k in bpy.data.collections)
        if n == 0:
            continue
        if g not in KEEP_LAYOUT:
            _row_layout([bpy.data.collections["DL_" + k] for k in keys if "DL_" + k in bpy.data.collections])
        for _ in range(3):
            bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
        for ob in bpy.data.objects:
            ob.select_set(False)  # a saved selection would make the exporter export only that asset
        txt = bpy.data.texts.get("Ekspor_ke_Unity") or bpy.data.texts.new("Ekspor_ke_Unity")
        txt.from_string(open(EXPORT_SCRIPT, encoding="utf-8").read())
        if os.path.exists(path):
            bak = os.path.join(out_dir, "_cadangan")
            os.makedirs(bak, exist_ok=True)
            shutil.copy2(path, os.path.join(bak, f"{g}_{stamp}.blend"))
        bpy.context.preferences.filepaths.save_version = 0  # no .blend1 next to the editable files
        bpy.ops.wm.save_as_mainfile(filepath=path, relative_remap=True)
        bpy.ops.file.make_paths_relative()  # textures stay in My project (1)/Assets/Models/Textures, linked relatively
        bpy.ops.wm.save_mainfile()
        out.append((g, n))
    bpy.ops.wm.open_mainfile(filepath=review)
    return out


# groups whose assets belong together as laid out (the harbour); the others are put in one row from the origin
KEEP_LAYOUT = {"Dock_Buildings_Props"}


def _row_layout(cols, gap=2.0):
    """Moves each asset so the group starts at the origin in one row along +X (opening the file shows the assets
    instead of an empty view far from them) and keeps dl_offset in step for the exporter."""
    x = 0.0
    for c in cols:
        obs = list(c.objects)
        if not obs:
            continue
        pts = [ob.matrix_world @ Vector(corner) for ob in obs for corner in ob.bound_box]
        x0, x1 = min(p.x for p in pts), max(p.x for p in pts)
        cy = (min(p.y for p in pts) + max(p.y for p in pts)) * 0.5
        dx, dy = x - x0, -cy
        for ob in obs:
            if ob.parent is None or ob.parent not in obs:
                ob.location.x += dx; ob.location.y += dy
        off = list(c.get("dl_offset", (0.0, 0.0, 0.0)))
        c["dl_offset"] = [off[0] + dx, off[1] + dy, off[2]]
        x += (x1 - x0) + gap
# review-scene layout offsets (x, y) so every asset is visible side by side in the .blend
LAYOUT = {k: (i % 6 * 14.0, -(i // 6) * 14.0 - 40) for i, k in enumerate(ASSETS)}
LAYOUT.update({"pier": (0, 0), "shore": (0, 0), "tpi": (-14, 16), "shop": (0, 16), "inn": (12, 16)})

def run(names):
    import time
    t0 = time.time(); log = []
    bpy.context.preferences.filepaths.save_version = 0  # no .blend1 copies in Blender/
    if "textures" in names or "all" in names:
        log.append(("textures", build_textures()))
    P.ensure_textures()
    build_materials()
    root = L.get_collection("DL_Assets")
    todo = list(ASSETS) if "all" in names else [n for n in names if n in ASSETS]
    for n in todo:
        c = L.get_collection("DL_" + n, root)
        L.clear_collection(c)
        fname = ASSETS[n](c)
        path = L.export_fbx(c, fname)
        off = LAYOUT.get(n, (0, 0))
        for ob in c.objects: ob.location += Vector((off[0], off[1], 0))
        tris = sum(sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in c.objects if ob.type == 'MESH')
        log.append((n, fname, tris))
        c["dl_fbx"] = fname                       # read by ekspor_ke_unity.py in the editable files
        c["dl_offset"] = [off[0], off[1], 0.0]
    L.write_manifest()
    try:
        os.makedirs(os.path.dirname(L.BLEND_PATH), exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=L.BLEND_PATH, copy=True)
    except Exception as e:
        log.append(("save_failed", str(e)))
    if "blends" in names or "all" in names:
        # "blends" alone (nothing rebuilt) means: rewrite every group from the review file
        rebuilt = set(todo) if todo else set(ASSETS)
        log.append(("blends", save_group_blends(rebuilt)))
    log.append(("seconds", round(time.time() - t0, 1)))
    return log
