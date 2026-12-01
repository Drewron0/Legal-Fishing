"""
Dermaga Lestari - Tier 1 fishing gear props (KATALOG: 6 core gears) + small gameplay props.
  Gear_BubuLipat        folding trap (legal, selective)          ~0.67 x 0.36 x 0.37 m + float (from Blender/Bubu_Lipat.blend)
  Gear_JaringMataRapat  fine-mesh net bundle (ILLEGAL, Pasal 85) ~1.10 x 0.80 x 0.30 m
  Gear_BomPotasium      potassium jerrycan + bottle "bomb" (ILLEGAL, Pasal 84) ~0.55 x 0.20 x 0.30 m
  Gear_Bobber           fishing float, origin at the waterline (centre) - put it at the line end
  Prop_SignalFlare      PSDKP hand flare for the Day-6 climax, origin at the base, stands +Z
Conventions as everywhere: front = -Y (-> Unity +Z), Z up, metres, origin at the base unless noted.
Registered in dl_assets.ASSETS via **G.ASSETS; materials are all existing MATS entries.
"""
import math, os
import bpy
from mathutils import Vector
import dl_lib as L
from dl_lib import Builder


def _h():
    import dl_assets as A   # late import (circular-safe)
    return A


# Team-modelled source for the bubu (hand-made by a teammate, committed as Blender/Bubu_Lipat.blend).
# part name in that file -> project material
BUBU_SRC = os.path.join(os.path.dirname(L.BLEND_PATH), "Bubu_Lipat.blend")
BUBU_PARTS = {"Cylinder": "M_PlasticGreen", "Cylinder.001": "M_PlasticGreen", "Cylinder.002": "M_PlasticGreen"}
BUBU_SUBDIV = 0          # source has Subdivision(1) under a Wireframe: level 0 = 11k tris, level 1 = 45k (too heavy for a prop)
BUBU_WIRE_MIN = 0.005    # strands thinner than 5 mm vanish/shimmer at game camera distance


def asset_bubu(col):
    """Gear_BubuLipat built from the teammate's Blender/Bubu_Lipat.blend (cylindrical net trap with a funnel
    entrance at each end). The source file is never edited: its parts are appended, their modifiers are
    evaluated with a game-ready subdivision level, then baked into one Builder mesh, centred on x/y with the
    base on z=0, given project materials, and finished with the marker rope + float on the +X side."""
    A = _h()
    if not os.path.exists(BUBU_SRC):
        return asset_bubu_procedural(col)
    with bpy.data.libraries.load(BUBU_SRC, link=False) as (src, dst):
        names = [n for n in src.objects if n in BUBU_PARTS]   # appended copies may get renamed (.003 ...)
        dst.objects = list(names)
    parts = [(o, BUBU_PARTS[n]) for o, n in zip(dst.objects, names) if o]
    b = Builder("Gear_BubuLipat")
    for o, _ in parts:
        col.objects.link(o)
        for m in o.modifiers:
            if m.type == 'SUBSURF': m.levels = m.render_levels = BUBU_SUBDIV
            if m.type == 'WIREFRAME': m.thickness = max(m.thickness, BUBU_WIRE_MIN)
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    for o, mat in parts:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world.copy()
        vs = [b.bm.verts.new(M @ v.co) for v in me.vertices]
        idx = b.mi(mat)
        for p in me.polygons:
            try: f = b.bm.faces.new([vs[i] for i in p.vertices])
            except ValueError: continue          # duplicate face
            f.material_index = idx; f.smooth = True
        ev.to_mesh_clear()
    # tidy the appended datablocks (objects, meshes, the source's default material)
    for o, _ in parts:
        me, mats = o.data, [s.material for s in o.material_slots if s.material]
        bpy.data.objects.remove(o, do_unlink=True)
        if me.users == 0: bpy.data.meshes.remove(me)
        for m in mats:
            if m.users == 0: bpy.data.materials.remove(m)
    # centre x/y, base on z=0
    co = [v.co for v in b.bm.verts]
    lo = Vector([min(c[k] for c in co) for k in range(3)]); hi = Vector([max(c[k] for c in co) for k in range(3)])
    off = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    for v in b.bm.verts: v.co -= off
    x1, z1 = (hi.x - lo.x) / 2, hi.z - lo.z
    # marker rope from the top of the +X rim to an orange float (gameplay reads "trap is set here")
    A.polyline_cyl(b, [Vector((x1 - 0.03, 0, z1 - 0.02)), Vector((x1 + 0.1, 0.05, z1 + 0.07)), Vector((x1 + 0.24, 0.02, z1 + 0.01))],
                   0.008, "M_Rope", seg=5)
    b.sphere(0.07, "M_PlasticOrange", loc=(x1 + 0.3, 0.02, z1 - 0.01), seg=10, rings=6)
    b.finish(col)
    return "Gear_BubuLipat.fbx"


def asset_bubu_procedural(col):
    """Previous fully-procedural box bubu (fallback if Blender/Bubu_Lipat.blend is missing)."""
    A = _h(); T = A.T
    b = Builder("Gear_BubuLipat")
    W, D, H = 0.70, 0.50, 0.32
    x0, x1, y0, y1, z0, z1 = -W / 2, W / 2, -D / 2, D / 2, 0.0, H
    r = 0.007
    # frame: 12 box edges + 2 mid hoops (folding hinges)
    corners = [Vector((x, y, z)) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
    for i, a in enumerate(corners):
        for c in corners[i + 1:]:
            if sum(1 for k in range(3) if abs(a[k] - c[k]) > 1e-6) == 1:
                b.cyl(a, c, r, r, "M_MetalDark", seg=6)
    for xm in (-W / 6, W / 6):
        pts = [Vector((xm, y0, z0)), Vector((xm, y0, z1)), Vector((xm, y1, z1)), Vector((xm, y1, z0)), Vector((xm, y0, z0))]
        A.polyline_cyl(b, pts, r * 0.8, "M_MetalDark", seg=5)
    # net panels (two-sided material): sides, top, bottom
    t = 0.004
    b.box((W, t, H), "M_Net", loc=(0, y0, H / 2)); b.box((W, t, H), "M_Net", loc=(0, y1, H / 2))
    b.box((W, D, t), "M_Net", loc=(0, 0, z1)); b.box((W, D, t), "M_Net", loc=(0, 0, z0 + 0.002))
    # end panels with funnel entrances (ijeb-ijeb) pointing inward
    for sx in (-1, 1):
        x = sx * W / 2
        b.box((t, D, H), "M_Net", loc=(x, 0, H / 2))
        b.cyl((x, 0, H / 2), (x - sx * 0.2, 0, H / 2), 0.13, 0.045, "M_Net", seg=12, caps=False)
        b.torus(0.13, 0.008, "M_MetalDark", loc=(x, 0, H / 2), rot=(0, math.pi / 2, 0), seg=14, ring=4)
    # bait cage + rope to a marker float
    b.cyl((0, 0, z1 - 0.02), (0, 0, z1 - 0.14), 0.035, 0.035, "M_PlasticGreen", seg=8)
    A.polyline_cyl(b, [Vector((x1 - 0.02, 0, z1)), Vector((x1 + 0.12, 0.05, z1 + 0.08)), Vector((x1 + 0.25, 0.02, z1 + 0.02))],
                   0.008, "M_Rope", seg=5)
    b.sphere(0.07, "M_PlasticOrange", loc=(x1 + 0.3, 0.02, z1), seg=10, rings=6)
    b.finish(col)
    return "Gear_BubuLipat.fbx"


def asset_finenet(col):
    A = _h()
    import numpy as np
    rng = np.random.default_rng(71)
    b = Builder("Gear_JaringMataRapat")
    # folded pile of fine mesh net (dense, darker look comes from stacking)
    for k in range(5):
        b.ico(rng.uniform(0.28, 0.42), "M_Net", loc=(rng.uniform(-0.3, 0.3), rng.uniform(-0.2, 0.2), 0.1 + k * 0.03),
              subdiv=2, noise=0.3, seed=80 + k, scale=(1.35, 1.0, 0.32), smooth=True)
    # float line (white floats) and lead line (dark sinkers) coiled around the pile
    for k in range(10):
        a = k / 10 * math.tau
        p = Vector((math.cos(a) * 0.66, math.sin(a) * 0.48, 0.14 + 0.03 * math.sin(3 * a)))
        b.sphere(0.035, "M_PlasticWhite", loc=p, seg=8, rings=5)
        q = Vector((math.cos(a + 0.3) * 0.46, math.sin(a + 0.3) * 0.3, 0.04))
        b.cyl(q - Vector((0.02, 0, 0)), q + Vector((0.02, 0, 0)), 0.012, 0.012, "M_MetalDark", seg=6)
    ring = [Vector((math.cos(k / 16 * math.tau) * 0.66, math.sin(k / 16 * math.tau) * 0.48, 0.14)) for k in range(17)]
    A.polyline_cyl(b, ring, 0.007, "M_Rope", seg=4)
    ring2 = [Vector((math.cos(k / 16 * math.tau + 0.3) * 0.46, math.sin(k / 16 * math.tau + 0.3) * 0.3, 0.04)) for k in range(17)]
    A.polyline_cyl(b, ring2, 0.006, "M_Rope", seg=4)
    b.finish(col)
    return "Gear_JaringMataRapat.fbx"


def asset_bomb(col):
    A = _h(); T = A.T
    b = Builder("Gear_BomPotasium")
    # potassium jerrycan (white HDPE, red cap, yellow hazard label facing -Y)
    b.box((0.20, 0.12, 0.26), "M_PlasticWhite", loc=(-0.12, 0, 0.13), bevel=0.015)
    b.torus(0.04, 0.012, "M_PlasticWhite", loc=(-0.16, 0, 0.275), rot=(math.pi / 2, 0, 0), seg=10, ring=5, arc=math.pi)
    b.cyl((-0.06, 0, 0.26), (-0.06, 0, 0.3), 0.022, 0.022, "M_BottleCap", seg=10)
    b.box((0.15, 0.004, 0.09), "M_PaintYellow", loc=(-0.12, -0.062, 0.14))
    b.text("POTAS", 0.04, "M_SignTextDark", M=T((-0.12, -0.065, 0.15)), extrude=0.002)
    b.text("BAHAYA", 0.022, "M_PaintRed", M=T((-0.12, -0.065, 0.112)), extrude=0.002)
    # glass bottle with a rope fuse (crude "bom ikan" prop)
    prof = [(0.0, 0.0), (0.045, 0.0), (0.05, 0.01), (0.05, 0.14), (0.035, 0.18), (0.016, 0.2), (0.016, 0.24), (0.0, 0.24)]
    b.lathe(prof, "M_Glass", seg=12, M=T((0.14, 0, 0)))
    b.cyl((0.14, 0, 0.235), (0.14, 0, 0.25), 0.019, 0.019, "M_Rubber", seg=8)
    A.polyline_cyl(b, [Vector((0.14, 0, 0.25)), Vector((0.15, -0.01, 0.29)), Vector((0.18, -0.02, 0.31)), Vector((0.21, -0.01, 0.3))],
                   0.004, "M_Rope", seg=4)
    b.finish(col)
    return "Gear_BomPotasium.fbx"


def asset_bobber(col):
    b = Builder("Gear_Bobber")
    b.sphere(0.03, "M_PaintRed", loc=(0, 0, 0.012), seg=12, rings=6)       # top half above water
    b.sphere((0.03, 0.03, 0.026), "M_PlasticWhite", loc=(0, 0, -0.004), seg=12, rings=6)
    b.cyl((0, 0, 0.04), (0, 0, 0.11), 0.003, 0.002, "M_PaintYellow", seg=5)  # antenna
    b.cyl((0, 0, -0.03), (0, 0, -0.06), 0.003, 0.003, "M_MetalDark", seg=5)  # eyelet stem (line attaches here)
    b.finish(col)
    return "Gear_Bobber.fbx"


def asset_flare(col):
    b = Builder("Prop_SignalFlare")
    b.cyl((0, 0, 0), (0, 0, 0.24), 0.022, 0.022, "M_PaintRed", seg=12)
    b.cyl((0, 0, 0.24), (0, 0, 0.3), 0.024, 0.024, "M_PlasticWhite", seg=12)
    b.cyl((0, 0, 0.3), (0, 0, 0.31), 0.012, 0.012, "M_ClothDark", seg=8)
    b.box((0.03, 0.002, 0.08), "M_PaintYellow", loc=(0, -0.023, 0.13))
    b.finish(col)
    return "Prop_SignalFlare.fbx"


def asset_notice_board(col):
    """Stylized wooden pier notice board with pitched shingle roof, rope-wrapped posts,
    parchment KKP flyers, and hanging harbor lantern (front = -Y -> Unity +Z)."""
    A = _h(); T = A.T
    b = Builder("Prop_NoticeBoard")

    # Twin timber posts anchored into pier deck + crossbeams
    for sx in (-0.68, 0.68):
        b.box((0.11, 0.11, 2.05), "M_WoodDark", loc=(sx, 0, 1.025), bevel=0.012)
        b.box((0.20, 0.20, 0.09), "M_MetalDark", loc=(sx, 0, 0.045), bevel=0.01)
        # Rope collar wraps near base & top
        for rz in (0.38, 1.72):
            b.torus(0.068, 0.016, "M_Rope", loc=(sx, 0, rz), seg=10, ring=5)

    b.box((1.58, 0.10, 0.10), "M_WoodDark", loc=(0, 0, 0.68), bevel=0.01)
    b.box((1.58, 0.10, 0.10), "M_WoodDark", loc=(0, 0, 1.82), bevel=0.01)

    # Framed wooden board backing (front face at y = -0.045)
    b.box((1.28, 0.07, 1.06), "M_Wood", loc=(0, 0, 1.25), bevel=0.012)
    b.box((1.16, 0.02, 0.94), "M_BoardBlack", loc=(0, -0.036, 1.25))

    # Pitched maritime shingle A-frame roof over top (rain & spray overhang)
    for side in (-1, 1):
        b.box((1.72, 0.44, 0.055), "M_RoofShingle", loc=(0, side * 0.19, 2.04), rot=(side * 0.44, 0, 0), bevel=0.01)
    b.box((1.74, 0.10, 0.08), "M_WoodDark", loc=(0, 0, 2.13), bevel=0.01)

    # Carved header sign ("INFO KKP")
    b.box((0.88, 0.04, 0.20), "M_WoodDark", loc=(0, -0.055, 1.90), bevel=0.008)
    b.text("INFO KKP", 0.09, "M_SignText", M=T((0, -0.078, 1.895)), extrude=0.004)

    # 3 staggered parchment notices pinned onto board front (-Y)
    flyers = [
        (-0.34, 1.38, 0.08, (0.38, 0.44), "M_PlasterYellow", "M_PaintRed"),
        (0.04, 1.24, -0.06, (0.36, 0.48), "M_ClothKhaki", "M_PaintGreen"),
        (0.38, 1.36, 0.04, (0.30, 0.36), "M_PlasterWhite", "M_PaintYellow"),
    ]
    for fx, fz, tilt, (fw, fh), fmat, pinmat in flyers:
        b.box((fw, 0.008, fh), fmat, loc=(fx, -0.049, fz), rot=(0, tilt, 0))
        b.sphere(0.018, pinmat, loc=(fx, -0.056, fz + fh * 0.38), seg=8, rings=5)

    # Small hanging brass/glow harbor lantern on +X post arm
    b.box((0.28, 0.05, 0.05), "M_MetalDark", loc=(0.82, -0.06, 1.96), bevel=0.006)
    b.cyl((0.92, -0.06, 1.94), (0.92, -0.06, 1.80), 0.008, 0.008, "M_MetalDark", seg=6)
    b.cyl((0.92, -0.06, 1.80), (0.92, -0.06, 1.66), 0.055, 0.045, "M_LampGlow", seg=8)
    b.cyl((0.92, -0.06, 1.82), (0.92, -0.06, 1.80), 0.068, 0.068, "M_MetalDark", seg=8)

    b.finish(col)
    return "Prop_NoticeBoard.fbx"


ASSETS = {
    "gear_bubu": asset_bubu, "gear_finenet": asset_finenet, "gear_bomb": asset_bomb,
    "gear_bobber": asset_bobber, "prop_flare": asset_flare, "prop_noticeboard": asset_notice_board,
}
