"""
Dermaga Lestari - Tier 1 fishing gear props (KATALOG: 6 core gears) + small gameplay props.
  Gear_BubuLipat        folding trap (legal, selective)          ~0.70 x 0.50 x 0.32 m
  Gear_JaringMataRapat  fine-mesh net bundle (ILLEGAL, Pasal 85) ~1.10 x 0.80 x 0.30 m
  Gear_BomPotasium      potassium jerrycan + bottle "bomb" (ILLEGAL, Pasal 84) ~0.55 x 0.20 x 0.30 m
  Gear_Bobber           fishing float, origin at the waterline (centre) - put it at the line end
  Prop_SignalFlare      PSDKP hand flare for the Day-6 climax, origin at the base, stands +Z
Conventions as everywhere: front = -Y (-> Unity +Z), Z up, metres, origin at the base unless noted.
Registered in dl_assets.ASSETS via **G.ASSETS; materials are all existing MATS entries.
"""
import math
from mathutils import Vector
from dl_lib import Builder


def _h():
    import dl_assets as A   # late import (circular-safe)
    return A


def asset_bubu(col):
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


ASSETS = {
    "gear_bubu": asset_bubu, "gear_finenet": asset_finenet, "gear_bomb": asset_bomb,
    "gear_bobber": asset_bobber, "prop_flare": asset_flare,
}
