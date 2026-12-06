"""Shop and item icons as small 3D models, rendered to PNG (user 2026-12-06: "logo icon toko terlihat seperti 2D SVG ditaruh di situ").

Run headless (writes one PNG per item, same names as the old flat icons, into Resources/UI/Icons):
    blender -b --factory-startup --python AssetGenerator/Blender/dl_icons.py -- <out dir> [name,name,...]

Each icon is built from primitives (bevelled boxes, lathe-like cones, tubes), lit with a warm key, a cool fill and a rim light, and
rendered with EEVEE from a three-quarter view on a transparent background. A soft contact shadow is added afterwards (Pillow).
Edit a model by changing its builder below and re-running; names and colours are the only contract with the game.
"""
import bpy, sys, math, os
from mathutils import Vector, Euler

# ------------------------------------------------------------------ materials
_mats = {}


def mat(name, col, rough=0.4, metal=0.0, emit=0.0, coat=0.0, alpha=1.0):
    key = (name, col, rough, metal, emit, coat, alpha)
    if key in _mats:
        return _mats[key]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    def put(k, v):
        try:
            p.inputs[k].default_value = v
        except Exception:
            pass
    put("Base Color", (col[0], col[1], col[2], 1.0))
    put("Roughness", rough); put("Metallic", metal)
    put("Coat Weight", coat); put("Coat Roughness", 0.12)
    put("Alpha", alpha)
    if emit > 0:
        put("Emission Color", (col[0], col[1], col[2], 1.0)); put("Emission Strength", emit)
    m.diffuse_color = (col[0], col[1], col[2], 1.0)
    _mats[key] = m
    return m


# ------------------------------------------------------------------ primitives
def _smooth(ob):
    me = ob.data
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.update()


def _fin(ob, m, loc, rot, scale, bevel, smooth=True):
    ob.location = loc
    ob.rotation_euler = Euler([math.radians(a) for a in rot], "XYZ")
    if scale is not None:
        ob.scale = scale
    if m is not None:
        ob.data.materials.append(m)
    if smooth:
        _smooth(ob)
    if bevel:
        b = ob.modifiers.new("bevel", "BEVEL")
        b.width = bevel; b.segments = 4; b.limit_method = "ANGLE"
    return ob


def box(size, loc, m, rot=(0, 0, 0), bevel=0.03):
    bpy.ops.mesh.primitive_cube_add(size=1.0)
    ob = bpy.context.active_object
    return _fin(ob, m, loc, rot, size, bevel)


def sph(r, loc, m, scale=(1, 1, 1), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=40, ring_count=24)
    ob = bpy.context.active_object
    return _fin(ob, m, loc, rot, scale, 0)


def cyl(r, h, loc, m, rot=(0, 0, 0), r2=None, bevel=0.0, verts=40):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=(r if r2 is None else r2), depth=h)
    ob = bpy.context.active_object
    return _fin(ob, m, loc, rot, None, bevel)


def tor(R, r, loc, m, rot=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=56, minor_segments=20)
    ob = bpy.context.active_object
    return _fin(ob, m, loc, rot, scale, 0)


def tube(points, r, m, taper=None, caps=True):
    """Round tube through points (x, y, z); taper = (start scale, end scale)."""
    cu = bpy.data.curves.new("tube", "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = r; cu.bevel_resolution = 4; cu.use_fill_caps = caps
    sp = cu.splines.new("POLY")
    sp.points.add(len(points) - 1)
    for i, p in enumerate(points):
        sp.points[i].co = (p[0], p[1], p[2], 1.0)
        if taper:
            sp.points[i].radius = taper[0] + (taper[1] - taper[0]) * i / max(1, len(points) - 1)
    ob = bpy.data.objects.new("tube", cu)
    bpy.context.scene.collection.objects.link(ob)
    ob.data.materials.append(m)
    return ob


def arc(cx, cz, rad, a0, a1, y=0.0, n=24):
    return [(cx + rad * math.cos(math.radians(a0 + (a1 - a0) * i / n)), y, cz + rad * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


def tip_look(ob, p0, p1):
    """Orient an object whose local Z axis should run from p0 to p1."""
    d = Vector(p1) - Vector(p0)
    ob.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    ob.location = (Vector(p0) + Vector(p1)) / 2


def rod_between(p0, p1, r, m, r2=None):
    d = (Vector(p1) - Vector(p0)).length
    ob = cyl(r, d, (0, 0, 0), m, r2=r2, verts=24)
    tip_look(ob, p0, p1)
    return ob


# ------------------------------------------------------------------ models (about one unit across, z up, front is -Y)
STEEL = lambda: mat("steel", (0.78, 0.8, 0.84), 0.22, 1.0)
GOLD = lambda: mat("gold", (0.95, 0.7, 0.2), 0.3, 1.0)
WOOD = lambda: mat("wood", (0.72, 0.5, 0.28), 0.5)
WHITE = lambda: mat("white", (0.96, 0.95, 0.92), 0.4)
BLACK = lambda: mat("black", (0.04, 0.04, 0.05), 0.3)


def b_bait_shrimp():
    coral = mat("shrimp", (0.98, 0.45, 0.30), 0.35, coat=0.4)
    light = mat("shrimp2", (1.0, 0.68, 0.5), 0.35, coat=0.4)
    n = 9
    for i in range(n):
        a = math.radians(-10 + i * 24)
        x, z = 0.5 * math.cos(a) - 0.1, 0.46 + 0.5 * math.sin(a)
        r = 0.2 - 0.009 * i
        sph(r, (x, 0, z), coral if i % 2 == 0 else light, scale=(1, 0.85, 1.05))
    # head and rostrum
    a = math.radians(-34)
    hx, hz = 0.5 * math.cos(a) - 0.1, 0.46 + 0.5 * math.sin(a)
    sph(0.24, (hx, 0, hz), coral, scale=(1.1, 0.95, 1.0))
    cone = cyl(0.05, 0.3, (0, 0, 0), light, r2=0.0, verts=16)
    tip_look(cone, (hx + 0.1, 0, hz + 0.14), (hx + 0.44, 0, hz + 0.3))
    for s in (-1, 1):
        sph(0.045, (hx + 0.16, s * 0.15, hz + 0.1), BLACK())
        tube([(hx + 0.12, s * 0.1, hz + 0.18), (hx + 0.4, s * 0.18, hz + 0.5), (hx + 0.55, s * 0.4, hz + 0.78)], 0.012, light, taper=(1, 0.4))
    # tail fan
    ta = math.radians(-10 + (n - 1) * 24)
    tx, tz = 0.5 * math.cos(ta) - 0.1, 0.46 + 0.5 * math.sin(ta)
    for k, ang in enumerate((-35, 0, 35)):
        f = sph(0.11, (tx - 0.07 + 0.0 * k, (k - 1) * 0.07, tz - 0.12), light, scale=(0.5, 0.35, 1.4))
        f.rotation_euler = Euler((0, math.radians(ang + 20), 0))


def b_bait_squid():
    body = mat("squid", (0.78, 0.62, 0.9), 0.3, coat=0.6)
    dark = mat("squid2", (0.48, 0.3, 0.66), 0.3, coat=0.5)
    sph(0.27, (0, 0, 0.62), body, scale=(1, 1, 1.9))
    cone = cyl(0.27, 0.34, (0, 0, 1.2), dark, r2=0.02)
    for s in (-1, 1):
        sph(0.07, (s * 0.2, -0.18, 0.7), WHITE()); sph(0.035, (s * 0.21, -0.23, 0.7), BLACK())
    for i in range(8):
        a = i / 8 * 2 * math.pi
        r0 = 0.12
        p0 = (r0 * math.cos(a), r0 * math.sin(a), 0.22)
        p1 = (0.3 * math.cos(a), 0.3 * math.sin(a), -0.28)
        rod_between(p0, p1, 0.028, dark if i % 2 else body, r2=0.014)
        sph(0.03, p1, mat("tipy", (1.0, 0.85, 0.3), 0.3, 1.0))
    tor(0.08, 0.02, (0, 0, 1.38), GOLD(), rot=(90, 0, 0))


def b_bomb():
    iron = mat("iron", (0.1, 0.12, 0.18), 0.22, 0.6, coat=0.8)
    sph(0.5, (0, 0, 0.5), iron)
    cyl(0.17, 0.12, (0, 0, 1.02), GOLD(), bevel=0.02)
    tube([(0, 0, 1.06), (0.05, 0, 1.22), (0.2, 0, 1.3), (0.34, 0, 1.28)], 0.03, mat("fuse", (0.45, 0.3, 0.15), 0.7))
    glow = mat("spark", (1.0, 0.85, 0.2), 0.3, emit=6.0)
    sph(0.07, (0.36, 0, 1.28), glow)
    for k in range(4):
        b = box((0.3, 0.025, 0.025), (0.36, 0, 1.28), glow, rot=(0, k * 45, 0), bevel=0)
    # label stripe
    tor(0.5, 0.025, (0, 0, 0.5), mat("stripe", (0.85, 0.15, 0.12), 0.4), rot=(0, 0, 0), scale=(1, 1, 1))


def b_book_kkp():
    red = mat("cover", (0.62, 0.08, 0.1), 0.35, coat=0.5)
    dark = mat("spine", (0.4, 0.04, 0.06), 0.4, coat=0.3)
    page = mat("page", (0.97, 0.94, 0.85), 0.8)
    box((0.12, 0.3, 1.02), (-0.44, 0, 0.5), dark, bevel=0.03)
    box((0.86, 0.3, 1.0), (0.0, 0, 0.5), red, bevel=0.03)
    box((0.04, 0.26, 0.9), (0.44, 0.02, 0.5), page, bevel=0.005)
    cyl(0.2, 0.03, (0.03, -0.165, 0.64), GOLD(), rot=(90, 0, 0), verts=48)
    cyl(0.15, 0.035, (0.03, -0.175, 0.64), mat("gold2", (1.0, 0.82, 0.35), 0.25, 1.0), rot=(90, 0, 0), verts=48)
    box((0.5, 0.03, 0.12), (0.03, -0.165, 0.3), GOLD(), bevel=0.01)
    box((0.62, 0.025, 0.02), (0.03, -0.165, 0.9), GOLD(), bevel=0.005)


def b_bubu():
    wick = mat("wicker", (0.78, 0.58, 0.3), 0.6)
    dark = mat("wdark", (0.22, 0.14, 0.08), 0.8)
    w, d, h = 1.0, 0.7, 0.62
    box((w - 0.05, d - 0.05, h - 0.05), (0, 0, h / 2), dark, bevel=0.02)
    # frame edges
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(0.04, h, (sx * w / 2, sy * d / 2, h / 2), wick, verts=12)
    for sz in (0, h):
        for sy in (-1, 1):
            rod_between((-w / 2, sy * d / 2, sz), (w / 2, sy * d / 2, sz), 0.04, wick)
        for sx in (-1, 1):
            rod_between((sx * w / 2, -d / 2, sz), (sx * w / 2, d / 2, sz), 0.04, wick)
    # lattice on the front, right side and top
    for i in range(1, 7):
        x = -w / 2 + w * i / 7
        rod_between((x, -d / 2, 0), (x, -d / 2, h), 0.018, wick)
        rod_between((x, -d / 2, h), (x, d / 2, h), 0.018, wick)
    for j in range(1, 5):
        z = h * j / 5
        rod_between((-w / 2, -d / 2, z), (w / 2, -d / 2, z), 0.018, wick)
    for i in range(1, 5):
        y = -d / 2 + d * i / 5
        rod_between((w / 2, y, 0), (w / 2, y, h), 0.018, wick)
        rod_between((-w / 2, y, h), (w / 2, y, h), 0.018, wick)
    for j in range(1, 5):
        z = h * j / 5
        rod_between((w / 2, -d / 2, z), (w / 2, d / 2, z), 0.018, wick)
    # funnel entrance on the right side
    tor(0.13, 0.035, (w / 2 + 0.01, -0.02, h / 2), wick, rot=(0, 90, 0))
    cyl(0.12, 0.02, (w / 2 + 0.005, -0.02, h / 2), BLACK(), rot=(0, 90, 0))


def b_cooler():
    blue = mat("coolerblue", (0.08, 0.42, 0.82), 0.3, coat=0.7)
    box((1.0, 0.66, 0.5), (0, 0, 0.27), blue, bevel=0.07)
    box((1.06, 0.72, 0.15), (0, 0, 0.6), WHITE(), bevel=0.06)
    box((0.22, 0.04, 0.14), (0, -0.37, 0.53), GOLD(), bevel=0.012)
    tube([(-0.2, 0, 0.7), (-0.2, 0, 0.86), (0.2, 0, 0.86), (0.2, 0, 0.7)], 0.035, mat("grip", (0.15, 0.17, 0.2), 0.5))
    for s in (-1, 1):
        box((0.09, 0.05, 0.18), (s * 0.54, 0, 0.3), WHITE(), bevel=0.02)


def b_engine():
    cowl = mat("cowl", (0.2, 0.26, 0.4), 0.28, coat=0.7)
    grey = mat("legs", (0.62, 0.65, 0.7), 0.3, 0.8)
    box((0.62, 0.5, 0.5), (0, 0, 0.95), cowl, bevel=0.1)
    box((0.64, 0.12, 0.12), (0, -0.2, 1.0), mat("stripe2", (0.95, 0.75, 0.2), 0.4), bevel=0.03)
    cyl(0.1, 0.8, (0, 0.05, 0.45), grey, verts=32)
    sph(0.16, (0, 0.05, 0.02), grey, scale=(0.8, 1.6, 1.0))
    box((0.12, 0.32, 0.5), (0, 0.38, 1.0), grey, bevel=0.03)
    for a in (0, 120, 240):
        b = sph(0.13, (0, -0.25, 0.02), GOLD(), scale=(0.2, 0.55, 1.0))
        b.rotation_euler = Euler((0, 0, 0))
        b.location = (0.0, -0.24, 0.02)
        b.rotation_euler = Euler((math.radians(a), 0, 0))
    tube([(0, -0.22, 0.02), (0, -0.36, 0.02)], 0.04, GOLD())
    tube([(0, -0.25, 1.15), (0, -0.62, 1.25), (0.0, -0.95, 1.2)], 0.03, mat("tiller", (0.1, 0.1, 0.12), 0.5))


def b_fuel():
    red = mat("jerry", (0.82, 0.12, 0.1), 0.3, coat=0.7)
    dark = mat("jerry2", (0.6, 0.07, 0.07), 0.35, coat=0.4)
    box((0.8, 0.36, 0.92), (0, 0, 0.5), red, bevel=0.08)
    box((0.7, 0.08, 0.82), (0, -0.2, 0.5), dark, bevel=0.04)
    yel = mat("jerrycap", (0.98, 0.78, 0.15), 0.35, coat=0.3)
    cyl(0.08, 0.14, (0.22, 0, 1.03), yel, verts=24)
    cyl(0.11, 0.05, (0.22, 0, 1.12), yel, verts=24)
    tube([(-0.3, 0, 0.95), (-0.3, 0, 1.15), (0.05, 0, 1.15), (0.05, 0, 0.95)], 0.045, dark)
    box((0.58, 0.03, 0.07), (0, -0.25, 0.5), GOLD(), rot=(0, 50, 0), bevel=0.01)
    box((0.58, 0.03, 0.07), (0, -0.25, 0.5), GOLD(), rot=(0, -50, 0), bevel=0.01)


def b_hook():
    st = STEEL()
    path = [(0, 0, 1.05), (0, 0, 0.35)] + arc(-0.3, 0.35, 0.3, 0, -180, n=26) + [(-0.6, 0, 0.35), (-0.6, 0, 0.62)]
    tube(path, 0.055, st)
    c = cyl(0.07, 0.2, (0, 0, 0), st, r2=0.0, verts=20)
    tip_look(c, (-0.6, 0, 0.6), (-0.6, 0, 0.82))
    barb = cyl(0.05, 0.14, (0, 0, 0), st, r2=0.0, verts=16)
    tip_look(barb, (-0.57, 0, 0.62), (-0.45, 0, 0.7))
    tor(0.11, 0.03, (0, 0, 1.15), GOLD(), rot=(90, 0, 0))
    sph(0.075, (0, 0, 0.85), mat("bead", (0.1, 0.7, 0.45), 0.2, coat=0.8), scale=(1, 1, 1.4))
    tube([(0, 0, 1.26), (0.05, 0, 1.45)], 0.012, mat("line", (0.9, 0.9, 0.85), 0.5))


def b_ice():
    ice = mat("ice", (0.3, 0.72, 0.95), 0.06, coat=1.0)
    deep = mat("ice2", (0.14, 0.5, 0.86), 0.08, coat=1.0)
    box((0.62, 0.62, 0.62), (0.12, 0.1, 0.31), deep, rot=(0, 0, 25), bevel=0.07)
    box((0.7, 0.7, 0.7), (-0.1, -0.12, 0.38), ice, rot=(0, 0, -12), bevel=0.09)
    sph(0.05, (-0.3, -0.34, 0.66), mat("shine", (1, 1, 1), 0.2, emit=1.2), scale=(1, 0.3, 1.8))


def b_lifejacket():
    orange = mat("buoy", (0.95, 0.4, 0.08), 0.35, coat=0.6)
    tor(0.55, 0.22, (0, 0, 0.78), orange, rot=(90, 0, 0))
    for k in range(4):
        a = math.radians(45 + 90 * k)
        x, z = 0.55 * math.cos(a), 0.78 + 0.55 * math.sin(a)
        c = cyl(0.235, 0.26, (0, 0, 0), WHITE(), verts=32)
        # the band's axis runs along the tangent of the ring at this angle: (-sin a, 0, cos a)
        tip_look(c, (x + math.sin(a) * 0.13, 0, z - math.cos(a) * 0.13), (x - math.sin(a) * 0.13, 0, z + math.cos(a) * 0.13))
    rope = mat("rope", (0.9, 0.85, 0.7), 0.7)
    for k in range(4):
        a0 = math.radians(90 * k)
        pts = [(0.55 * math.cos(a0 + math.radians(t)) * 1.0, -0.23, 0.78 + 0.55 * math.sin(a0 + math.radians(t))) for t in range(-18, 19, 6)]
        tube(pts, 0.014, rope)


def b_lights():
    red = mat("lampred", (0.9, 0.1, 0.1), 0.15, emit=0.8, coat=0.8)
    green = mat("lampgreen", (0.1, 0.8, 0.3), 0.15, emit=0.8, coat=0.8)
    plate = mat("plate", (0.25, 0.18, 0.12), 0.6)
    box((1.15, 0.12, 0.2), (0, 0.12, 0.08), plate, bevel=0.03)
    for s, m in ((-1, red), (1, green)):
        x = s * 0.33
        cyl(0.22, 0.12, (x, 0, 0.22), GOLD(), verts=36)
        cyl(0.17, 0.5, (x, 0, 0.53), m, verts=36)
        sph(0.17, (x, 0, 0.78), m)
        cyl(0.2, 0.05, (x, 0, 0.32), GOLD(), verts=36)
        cyl(0.07, 0.1, (x, 0, 0.98), GOLD(), r2=0.04, verts=20)
        cyl(0.19, 0.04, (x, 0, 0.8), GOLD(), verts=36)


def _meal(box_col, rice_col, wrap=False):
    boxm = mat("mealbox", box_col, 0.4, coat=0.5)
    inner = mat("mealinner", (box_col[0] * 0.55, box_col[1] * 0.55, box_col[2] * 0.55), 0.5)
    rice = mat("rice", (0.98, 0.97, 0.94), 0.55)
    egg = mat("yolk", (1.0, 0.55, 0.08), 0.3, coat=0.5)
    wood = mat("chop", (0.82, 0.65, 0.4), 0.5)
    # an open tray: outer shell, darker inside, the rice heaped INSIDE it (it used to float on a closed block)
    box((1.0, 0.72, 0.30), (0, 0, 0.15), boxm, bevel=0.07)
    box((0.86, 0.58, 0.05), (0, 0, 0.30), inner, bevel=0.02)
    if wrap:
        box((0.94, 0.66, 0.05), (0, 0, 0.33), mat("wrap", (0.62, 0.44, 0.24), 0.8), rot=(0, 0, 6), bevel=0.02)
        box((0.96, 0.05, 0.05), (0, -0.37, 0.3), mat("fold", (0.5, 0.34, 0.18), 0.9), bevel=0.01)   # the folded top edge
    sph(0.36, (0, 0, 0.30), rice, scale=(1.12, 0.78, 0.85))
    # a fried egg lying on the heap: flat white with the yolk sunk into it, both half buried in the rice
    sph(0.15, (0.1, -0.02, 0.58), WHITE(), scale=(1.0, 0.9, 0.3))
    sph(0.07, (0.1, -0.02, 0.605), egg, scale=(1, 1, 0.8))
    for s in (-1, 1):
        rod_between((0.15 + 0.05 * s, -0.25, 0.45), (0.78 + 0.05 * s, 0.15, 0.95), 0.025, wood, r2=0.018)


def b_meal_nasi():
    _meal((0.15, 0.62, 0.32), None)


def b_meal_paper():
    _meal((0.72, 0.52, 0.28), None, wrap=True)


def b_net():
    red = mat("netred", (0.78, 0.1, 0.1), 0.35, coat=0.5)
    navy = mat("netnavy", (0.06, 0.1, 0.2), 0.5)
    cord = mat("cord", (0.92, 0.88, 0.72), 0.6)
    s = 1.0
    box((s - 0.1, 0.05, s - 0.1), (0, 0.0, 0.55), navy, bevel=0.01)
    for sx in (-1, 1):
        box((0.1, 0.1, s + 0.1), (sx * (s / 2), 0, 0.55), red, bevel=0.035)
    for sz in (-1, 1):
        box((s + 0.1, 0.1, 0.1), (0, 0, 0.55 + sz * (s / 2)), red, bevel=0.035)
    for i in range(1, 8):
        t = -s / 2 + s * i / 8
        rod_between((t, -0.03, 0.55 - s / 2), (t, -0.03, 0.55 + s / 2), 0.012, cord)
        rod_between((-s / 2, -0.03, 0.55 + t), (s / 2, -0.03, 0.55 + t), 0.012, cord)
    cyl(0.2, 0.05, (0.45, -0.12, 1.0), mat("flagred", (0.85, 0.08, 0.08), 0.3, coat=0.7), rot=(90, 0, 0), verts=40)
    for a in (45, -45):
        box((0.26, 0.03, 0.06), (0.45, -0.16, 1.0), WHITE(), rot=(0, a, 0), bevel=0.01)


def b_paint():
    can = mat("can", (0.55, 0.62, 0.72), 0.3, 0.9)
    paint = mat("bluepaint", (0.1, 0.5, 0.85), 0.2, coat=1.0)
    cyl(0.4, 0.7, (0, 0, 0.35), can, r2=0.46, bevel=0.0, verts=48)
    tor(0.46, 0.035, (0, 0, 0.7), mat("rim", (0.72, 0.78, 0.86), 0.25, 1.0))
    cyl(0.43, 0.02, (0, 0, 0.66), paint, verts=48)
    tube(arc(0, 0.7, 0.46, 180, 0, y=0, n=24), 0.025, mat("bail", (0.25, 0.27, 0.3), 0.4, 0.8))
    cyl(0.425, 0.22, (0, 0, 0.3), mat("label", (0.12, 0.5, 0.85), 0.35, coat=0.6), r2=0.44, verts=48)
    drip = sph(0.07, (-0.2, -0.43, 0.5), paint, scale=(1, 0.8, 1.9))
    brush = cyl(0.035, 0.7, (0, 0, 0), mat("brush", (0.8, 0.58, 0.32), 0.5), verts=20)
    tip_look(brush, (0.08, -0.05, 0.62), (0.58, -0.3, 1.2))
    bristle = box((0.1, 0.05, 0.14), (0, 0, 0), mat("bristle", (0.95, 0.9, 0.78), 0.8), bevel=0.01)
    tip_look(bristle, (0.1, -0.06, 0.64), (0.2, -0.1, 0.78))
    bristle.rotation_euler = brush.rotation_euler
    bristle.location = (0.12, -0.08, 0.7)


def _rod(body, tipcol, reel_col, grip_col, nodes=True):
    pts = []
    n = 28
    for i in range(n + 1):
        t = i / n
        x = -0.8 + 1.5 * t
        z = 0.12 + 0.82 * t - 0.2 * (t ** 2) * 0 + 0.07 * math.sin(math.pi * t)
        # a little curve toward the tip
        z += 0.20 * (t ** 3)
        pts.append((x, 0, z))
    tube(pts, 0.05, body, taper=(1.0, 0.28))
    tube(pts[-9:], 0.05 * 0.45, tipcol, taper=(1.0, 0.7))
    # grip
    tube(pts[:7], 0.062, grip_col, taper=(1.0, 0.96))
    if nodes:
        for i in (11, 15, 19, 23):
            p = pts[i]
            sph(0.026, (p[0], 0, p[2]), mat("node", (0.85, 0.62, 0.3), 0.6), scale=(0.7, 1.0, 1.0))
    # reel
    rp = pts[7]
    cyl(0.17, 0.12, (rp[0], -0.1, rp[2] - 0.12), reel_col, rot=(90, 0, 0), verts=40)
    cyl(0.08, 0.14, (rp[0], -0.1, rp[2] - 0.12), STEEL(), rot=(90, 0, 0), verts=24)
    rod_between((rp[0], -0.2, rp[2] - 0.12), (rp[0] - 0.12, -0.2, rp[2] - 0.28), 0.018, STEEL())
    # line and bobber
    tp = pts[-1]
    tube([tp, (tp[0] + 0.03, 0, tp[2] - 0.25), (tp[0] + 0.03, 0, 0.56)], 0.008, mat("fline", (0.95, 0.95, 0.9), 0.5))
    sph(0.085, (tp[0] + 0.03, 0, 0.5), WHITE())
    sph(0.087, (tp[0] + 0.03, 0, 0.535), mat("bobred", (0.9, 0.1, 0.08), 0.3, coat=0.7), scale=(1, 1, 0.55))
    tube([(tp[0] + 0.03, 0, 0.42), (tp[0] + 0.03, 0, 0.3)], 0.008, mat("fline", (0.95, 0.95, 0.9), 0.5))


def b_rod_bamboo():
    _rod(mat("bamboo", (0.8, 0.58, 0.26), 0.45, coat=0.3), mat("bambootip", (0.55, 0.38, 0.18), 0.5), mat("reelgold", (0.95, 0.7, 0.2), 0.3, 1.0),
         mat("gripb", (0.35, 0.22, 0.12), 0.7))


def b_rod_carbon():
    _rod(mat("carbon", (0.05, 0.07, 0.1), 0.18, 0.4, coat=1.0), mat("carbontip", (0.15, 0.62, 0.85), 0.2, coat=0.9), mat("reelsil", (0.7, 0.74, 0.8), 0.25, 1.0),
         mat("gripc", (0.08, 0.08, 0.1), 0.6), nodes=False)


def b_vms():
    shell = mat("vmsbody", (0.12, 0.16, 0.22), 0.3, 0.3, coat=0.7)
    scr = mat("vmsscr", (0.04, 0.2, 0.12), 0.3)
    glow = mat("vmsglow", (0.2, 1.0, 0.55), 0.3, emit=3.0)
    box((0.95, 0.45, 0.72), (0, 0, 0.42), shell, bevel=0.08)
    box((0.74, 0.04, 0.5), (0, -0.24, 0.46), scr, bevel=0.01)
    tor(0.17, 0.014, (0, -0.27, 0.46), glow, rot=(90, 0, 0))
    tor(0.09, 0.012, (0, -0.27, 0.46), glow, rot=(90, 0, 0))
    box((0.18, 0.012, 0.014), (0.09, -0.275, 0.52), glow, rot=(0, 40, 0), bevel=0)
    sph(0.025, (0.1, -0.28, 0.5), glow)
    for k, c in enumerate(((0.9, 0.2, 0.15), (0.95, 0.75, 0.15), (0.2, 0.85, 0.35))):
        sph(0.028, (-0.3 + k * 0.1, -0.24, 0.12), mat("led%d" % k, c, 0.3, emit=2.0))
    cyl(0.025, 0.4, (0.32, 0.05, 0.98), GOLD(), verts=16)
    sph(0.05, (0.32, 0.05, 1.2), GOLD())
    for s in (-1, 1):
        box((0.14, 0.4, 0.07), (s * 0.35, 0, 0.04), mat("foot", (0.2, 0.2, 0.24), 0.5), bevel=0.02)


# ------------------------------------------------------------------ models added 2026-12-06 (shop expansion)
def _fish(length, height, loc, col, belly, rot=(0, 0, 0), eye=True):
    """A simple fish lying along x (head to -x... head at +x): body, belly, tail fan and an eye."""
    x, y, z = loc
    body = mat("fb" + str(col), col, 0.3, 0.3, coat=0.5)
    bel = mat("fl" + str(belly), belly, 0.3, 0.2, coat=0.5)
    g = []
    g.append(sph(1.0, (x, y, z), body, scale=(length, height * 0.62, height)))
    g.append(sph(1.0, (x + length * 0.05, y, z - height * 0.28), bel, scale=(length * 0.92, height * 0.5, height * 0.62)))
    t = sph(1.0, (x - length * 1.05, y, z), body, scale=(length * 0.28, height * 0.12, height * 0.9))
    t.rotation_euler = Euler((0, math.radians(18), 0)); g.append(t)
    if eye:
        for s in (-1, 1):
            g.append(sph(height * 0.1, (x + length * 0.72, s * height * 0.4, z + height * 0.18), WHITE()))
            g.append(sph(height * 0.055, (x + length * 0.76, s * height * 0.45, z + height * 0.18), BLACK()))
    return g


def b_bait_teri():
    for i, (x, y, z) in enumerate(((-0.1, 0.0, 0.2), (0.12, 0.1, 0.42), (-0.14, -0.1, 0.64), (0.1, 0.0, 0.86), (-0.04, 0.12, 1.08))):
        _fish(0.34, 0.17, (x, y, z), (0.62, 0.7, 0.78), (0.95, 0.96, 0.98))


def b_bait_cacing():
    cup = mat("cup", (0.55, 0.38, 0.2), 0.6)
    soil = mat("soil", (0.22, 0.14, 0.08), 0.9)
    worm = mat("worm", (0.86, 0.38, 0.42), 0.25, coat=0.7)
    worm2 = mat("worm2", (0.7, 0.26, 0.34), 0.25, coat=0.7)
    cyl(0.46, 0.5, (0, 0, 0.25), cup, r2=0.38, bevel=0.03)
    cyl(0.4, 0.04, (0, 0, 0.5), soil)
    tor(0.46, 0.035, (0, 0, 0.5), mat("cuprim", (0.45, 0.3, 0.16), 0.6))
    for k, col in enumerate((worm, worm2, worm)):
        a0 = 40 + k * 110
        pts = [(0.12 * math.cos(math.radians(a0 + t * 45)) * (1 + t * 0.05), 0.12 * math.sin(math.radians(a0 + t * 45)), 0.5 + 0.06 * math.sin(t * 1.3) + 0.025 * t) for t in range(0, 14)]
        tube(pts, 0.04, col)
    for p in ((0.1, -0.05, 0.98), ):
        pass
    tube([(0.1, 0.0, 0.58), (0.26, 0.06, 0.72), (0.2, 0.18, 0.8), (0.05, 0.12, 0.74)], 0.045, worm)


def b_bait_layang():
    silver = (0.7, 0.78, 0.86)
    for o in _fish(0.62, 0.34, (0.0, 0.0, 0.5), silver, (0.97, 0.97, 0.99)):
        pass
    fin = mat("scadfin", (0.4, 0.5, 0.6), 0.4, 0.3)
    sph(1.0, (0.0, 0.0, 0.5 + 0.34 * 0.95), fin, scale=(0.22, 0.02, 0.1))
    sph(1.0, (0.0, 0.0, 0.5), mat("scadstripe", (0.35, 0.5, 0.62), 0.35, 0.4), scale=(0.5, 0.215, 0.03))


def b_meal_pisang():
    ban = mat("banana", (0.98, 0.84, 0.18), 0.35, coat=0.4)
    tip = mat("bantip", (0.35, 0.28, 0.1), 0.6)
    for i, a in enumerate((-22, 0, 22)):
        pts = [(0.62 * math.sin(math.radians(a)) * (t / 8), 0, 0.15 + 0.62 * (t / 8) * math.cos(math.radians(a)) + 0.18 * math.sin(math.pi * t / 8)) for t in range(0, 9)]
        tube([(p[0] - 0.4 + i * 0.05, p[1] - 0.05 * i, p[2]) for p in pts], 0.1, ban, taper=(0.9, 0.7))
        sph(0.05, (pts[-1][0] - 0.4 + i * 0.05, -0.05 * i, pts[-1][2]), tip)
    # young coconut with a straw
    co = mat("coco", (0.9, 0.94, 0.82), 0.5)
    sph(0.34, (0.42, 0.1, 0.38), co, scale=(1, 1, 1.05))
    cyl(0.17, 0.12, (0.42, 0.1, 0.78), mat("cocotop", (0.78, 0.84, 0.68), 0.6), r2=0.12)
    rod_between((0.42, 0.1, 0.8), (0.58, 0.1, 1.2), 0.025, mat("straw", (0.9, 0.2, 0.2), 0.4))


def b_meal_ikan():
    leaf = mat("leaf", (0.2, 0.55, 0.24), 0.45, coat=0.3)
    leaf2 = mat("leaf2", (0.14, 0.42, 0.18), 0.5)
    box((1.05, 0.78, 0.07), (0, 0, 0.05), leaf, rot=(0, 0, -8), bevel=0.03)
    box((0.92, 0.66, 0.06), (0, 0, 0.1), leaf2, rot=(0, 0, 5), bevel=0.03)
    sph(0.3, (-0.3, 0, 0.2), mat("rice", (0.98, 0.97, 0.94), 0.55), scale=(1.1, 0.9, 0.6))
    grill = (0.55, 0.3, 0.14)
    for o in _fish(0.46, 0.2, (0.2, 0.0, 0.27), grill, (0.78, 0.55, 0.3), eye=False):
        pass
    sph(0.04, (0.62, 0.1, 0.38), WHITE()); sph(0.02, (0.65, 0.12, 0.38), BLACK())
    for k in range(4):
        box((0.015, 0.34, 0.01), (0.1 + k * 0.1, 0.0, 0.41), mat("char", (0.12, 0.07, 0.04), 0.7), bevel=0.0)
    sph(0.06, (-0.5, -0.25, 0.3), mat("chili", (0.88, 0.1, 0.08), 0.3, coat=0.6), scale=(1.4, 0.6, 0.6))


def b_meal_kopi():
    cup = mat("kopicup", (0.62, 0.42, 0.22), 0.5, coat=0.3)
    coffee = mat("coffee", (0.14, 0.08, 0.05), 0.2, coat=0.6)
    cyl(0.3, 0.52, (-0.28, 0, 0.26), cup, r2=0.26, bevel=0.02)
    cyl(0.255, 0.03, (-0.28, 0, 0.5), coffee)
    tor(0.3, 0.025, (-0.28, 0, 0.52), mat("kopirim", (0.5, 0.33, 0.17), 0.6))
    tor(0.14, 0.04, (-0.02, 0, 0.28), cup, rot=(90, 0, 0))
    for k in range(3):
        sph(0.07, (-0.28 + (k - 1) * 0.1, 0, 0.64 + k % 2 * 0.08), mat("steam", (0.95, 0.95, 0.95), 0.9, alpha=0.5), scale=(0.7, 0.7, 1.4))
    tray = mat("singkong", (0.98, 0.84, 0.46), 0.5)
    for k, (x, y, rot) in enumerate(((0.46, -0.1, 12), (0.55, 0.1, -20), (0.34, 0.12, 6), (0.52, 0.0, 28))):
        box((0.36, 0.14, 0.12), (x, y, 0.1 + 0.1 * (k % 2)), tray, rot=(0, 0, rot), bevel=0.04)


def b_rod_fiber():
    _rod(mat("fiber", (0.92, 0.94, 0.96), 0.2, 0.0, coat=1.0), mat("fibertip", (0.95, 0.55, 0.15), 0.25, coat=0.8), mat("reelsil", (0.7, 0.74, 0.8), 0.25, 1.0),
         mat("gripf", (0.1, 0.45, 0.6), 0.6), nodes=False)


def b_handline_nylon():
    wood = mat("spoolw", (0.72, 0.5, 0.28), 0.5)
    line = mat("nylon", (0.78, 0.92, 0.95), 0.2, coat=0.8)
    cyl(0.5, 0.06, (0, -0.2, 0.55), wood, rot=(90, 0, 0), verts=48)
    cyl(0.5, 0.06, (0, 0.2, 0.55), wood, rot=(90, 0, 0), verts=48)
    cyl(0.36, 0.34, (0, 0, 0.55), line, rot=(90, 0, 0), verts=48)
    cyl(0.12, 0.5, (0, 0, 0.55), wood, rot=(90, 0, 0), verts=24)
    for k in range(6):
        tor(0.36, 0.012, (0, -0.15 + k * 0.06, 0.55), mat("nylon2", (0.7, 0.86, 0.9), 0.2), rot=(90, 0, 0))
    tube([(0.36, 0, 0.58), (0.7, 0, 0.5), (0.72, 0, 0.12)], 0.012, line)
    tor(0.07, 0.022, (0.72, 0, 0.06), STEEL(), rot=(0, 0, 0))
    sph(0.05, (0.72, 0, 0.14), mat("bead", (0.1, 0.7, 0.45), 0.2, coat=0.8))
    cyl(0.07, 0.1, (0.0, 0.3, 0.55), GOLD(), rot=(90, 0, 0), verts=20)


def _lure(body_col, head_col, loc=(0, 0, 0)):
    x, y, z = loc
    body = mat("lurebody", body_col, 0.18, 0.7, coat=1.0)
    head = mat("lurehead", head_col, 0.25, coat=0.9)
    sph(1.0, (x, y, z), body, scale=(0.5, 0.17, 0.2))
    sph(0.16, (x + 0.42, y, z), head, scale=(1.0, 0.9, 1.0))
    for s in (-1, 1):
        sph(0.045, (x + 0.5, s * 0.1, z + 0.06), WHITE()); sph(0.022, (x + 0.52, s * 0.12, z + 0.06), BLACK())
    t = sph(1.0, (x - 0.55, y, z), body, scale=(0.14, 0.02, 0.2)); t.rotation_euler = Euler((0, math.radians(14), 0))
    tor(0.07, 0.016, (x - 0.1, y, z - 0.24), STEEL(), rot=(0, 90, 0))
    tube([(x + 0.1, y, z - 0.17), (x + 0.1, y, z - 0.3), (x + 0.2, y, z - 0.4)], 0.016, STEEL())


def b_troll_basic():
    _lure((0.95, 0.35, 0.2), (0.95, 0.85, 0.2), (0.0, 0, 0.4))
    tube([(0.0, 0, 0.62), (0.0, 0, 1.0), (-0.3, 0, 1.15)], 0.012, mat("tline", (0.95, 0.95, 0.9), 0.5))
    tor(0.1, 0.022, (-0.3, 0, 1.15), GOLD(), rot=(90, 0, 0))
    sph(0.085, (-0.7, 0, 0.9), WHITE()); sph(0.087, (-0.7, 0, 0.935), mat("bobred", (0.9, 0.1, 0.08), 0.3, coat=0.7), scale=(1, 1, 0.55))
    tube([(-0.3, 0, 1.15), (-0.7, 0, 0.98)], 0.01, mat("tline", (0.95, 0.95, 0.9), 0.5))


def b_troll_pro():
    jig = mat("jig", (0.8, 0.82, 0.86), 0.12, 1.0)
    red = mat("jigred", (0.9, 0.12, 0.1), 0.2, coat=0.9)
    cyl(0.2, 0.9, (0.0, 0, 0.55), jig, r2=0.06, verts=36)
    sph(0.2, (0.0, 0, 1.0), red)
    for s in (-1, 1):
        sph(0.05, (s * 0.12, -0.13, 1.04), WHITE()); sph(0.025, (s * 0.12, -0.17, 1.04), BLACK())
    tor(0.07, 0.02, (0.0, 0, 1.24), GOLD(), rot=(90, 0, 0))
    for sgn in (-1, 1):
        tube([(0.0, 0, 0.1), (sgn * 0.12, 0, -0.04), (sgn * 0.2, 0, 0.08)], 0.02, STEEL())
    rod = mat("tp_rod", (0.05, 0.07, 0.1), 0.18, 0.4, coat=1.0)
    tube([(0.05, 0, 1.25), (0.5, 0, 1.55), (0.9, 0, 1.9)], 0.03, rod, taper=(1.0, 0.4))
    sph(0.12, (0.48, 0, 1.52), mat("reelsil", (0.7, 0.74, 0.8), 0.25, 1.0))


ICONS = {
    "item_bait_shrimp": b_bait_shrimp, "item_bait_squid": b_bait_squid, "item_bomb": b_bomb, "item_book_kkp": b_book_kkp,
    "item_bubu": b_bubu, "item_cooler": b_cooler, "item_engine": b_engine, "item_fuel": b_fuel, "item_hook": b_hook,
    "item_ice": b_ice, "item_lifejacket": b_lifejacket, "item_lights": b_lights, "item_meal_nasi": b_meal_nasi,
    "item_meal_paper": b_meal_paper, "item_net": b_net, "item_paint": b_paint, "item_rod_bamboo": b_rod_bamboo,
    "item_rod_carbon": b_rod_carbon, "item_vms": b_vms,
    "item_bait_teri": b_bait_teri, "item_bait_cacing": b_bait_cacing, "item_bait_layang": b_bait_layang,
    "item_meal_pisang": b_meal_pisang, "item_meal_ikan": b_meal_ikan, "item_meal_kopi": b_meal_kopi,
    "item_rod_fiber": b_rod_fiber, "item_handline_nylon": b_handline_nylon, "item_troll": b_troll_basic, "item_troll_pro": b_troll_pro,
}


# ------------------------------------------------------------------ scene, light, render
def setup():
    sc = bpy.context.scene
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.film_transparent = True
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x = sc.render.resolution_y = 1024
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.6, 0.64, 0.72, 1); bg.inputs[1].default_value = 0.42
    cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"
    co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
    for name, energy, rot, col in (("key", 2.5, (48, 0, 38), (1.0, 0.94, 0.84)), ("fill", 0.55, (62, 0, -62), (0.78, 0.86, 1.0)),
                                   ("rim", 1.6, (58, 0, 165), (1, 1, 1))):
        l = bpy.data.lights.new(name, "SUN"); l.energy = energy; l.color = col; l.angle = 0.25
        o = bpy.data.objects.new(name, l); sc.collection.objects.link(o)
        o.rotation_euler = [math.radians(a) for a in rot]
    return sc, co, cam


def fit_and_render(sc, co, cam, path):
    bpy.context.view_layer.update()
    pts = []
    dg = bpy.context.evaluated_depsgraph_get()
    for ob in sc.objects:
        if ob.type in {"MESH", "CURVE"}:
            e = ob.evaluated_get(dg)
            pts += [e.matrix_world @ Vector(c) for c in e.bound_box]
    ctr = Vector((0, 0, 0.55))
    d = Vector((0.5, -1.0, 0.62)).normalized()
    co.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    co.location = ctr + d * 8
    # fit by projecting onto the camera plane
    cam.ortho_scale = 4.0   # generous: dl_icons_post crops to the picture
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def clear(sc):
    for o in list(sc.objects):
        if o.type in {"MESH", "CURVE"}:
            bpy.data.objects.remove(o)
    for c in list(bpy.data.curves):
        if c.users == 0: bpy.data.curves.remove(c)
    for m in list(bpy.data.meshes):
        if m.users == 0: bpy.data.meshes.remove(m)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out = argv[0] if argv else os.getcwd()
    only = argv[1].split(",") if len(argv) > 1 else list(ICONS)
    os.makedirs(out, exist_ok=True)
    sc, co, cam = setup()
    for name in only:
        _mats.clear()
        ICONS[name]()
        fit_and_render(sc, co, cam, os.path.join(out, name + "_raw.png"))
        print("ICON", name)
        clear(sc)


if __name__ == "__main__":
    main()
