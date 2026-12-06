"""
Legal Fishing - the five story NPCs, built on the Blender Studio "Human Base Meshes" bundle (CC0).
base/human_base_stylized.blend holds the stylized male and female bodies with eyes (see base/CREDITS.md).
Everything else is made here: painted face and eyes, clothes shaped from the body, hijab, peci, caping, hair,
beard, footwear and details, then a relaxed pose. Front = -Y, feet at z 0, objects NPC<Name>_Body / _Head.
Registered in dl_assets (ASSETS), rebuild with dl_assets.run(["npc_raka", ..., "blends"]).
"""
import math, os
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
from mathutils.geometry import convex_hull_2d
import dl_lib as L
from dl_lib import Builder

BASE_FILE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "base", "human_base_stylized.blend")
SKIN_LINEAR = (0.50, 0.265, 0.150)          # same tone as M_Skin; the painted heads start from it
HEAD_TEX = 1024
EYE_UV_TILE = 3

# face sets of the base meshes (identical ids on male and female)
FS_SCALP, FS_EARS, FS_NOSE, FS_JAW, FS_NECK, FS_LIDRIM = 44, 29, 45, 46, 6, 28
FS_SHOULDER, FS_CHEST, FS_UPARM, FS_FOREARM, FS_HIP, FS_THIGH, FS_SHIN = 260, 259, 263, 262, 258, 256, 257
FS_HANDS = {359, 273, 272, 274, 275, 276, 277, 278, 279, 280, 281, 282, 283, 284, 285, 286}
FS_FEET = {288, 316, 317, 318, 319, 320, 321, 322}

SPEC = {
    "raka": dict(file="NPC_Raka.fbx", pre="NPCRaka", sex="male", scale=0.965, belly=0.0, yaw=5, roll=-2,
                 hip=1, elbows=(9, 24)),
    "sabar": dict(file="NPC_PakSabar.fbx", pre="NPCSabar", sex="male", scale=0.945, belly=0.012, yaw=-4, roll=3,
                  hip=-1, elbows=(20, 12)),
    "larasati": dict(file="NPC_Larasati.fbx", pre="NPCLarasati", sex="female", scale=1.035, belly=0.0, yaw=3, roll=-1,
                     hip=-1, elbows=(12, 18)),
    "darma": dict(file="NPC_Darma.fbx", pre="NPCDarma", sex="male", scale=0.96, belly=0.032, yaw=-6, roll=2,
                  hip=1, elbows=(26, 11)),
    "sari": dict(file="NPC_MbakSari.fbx", pre="NPCSari", sex="female", scale=1.0, belly=0.0, yaw=5, roll=4,
                 hip=1, elbows=(14, 28)),
}


def _srgb(c):
    c = np.asarray(c, dtype=np.float64)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.maximum(c, 0), 1 / 2.4) - 0.055)


def tex_cloth():
    """Almost flat fabric: the old cloth used the generic noise, which read as grain on people."""
    n = L.fbm(L.TEX_SIZE, 6, 6, 3, 61)
    weave = L.fbm(L.TEX_SIZE, 180, 180, 1, 62)
    alb = np.ones((L.TEX_SIZE, L.TEX_SIZE, 3)) * (0.955 + 0.045 * n - 0.012 * weave)[..., None]
    return alb, n * 0.15 + weave * 0.05


TEXTURES = {"T_Cloth": tex_cloth}

MATS = {      # name: (texture, tint, metallic, smoothness, tile, emission) - merged into dl_assets.MATS
    "M_HeadRaka": ("T_HeadRaka", (1, 1, 1), 0, 0.33, 1.0, None),
    "M_HeadSabar": ("T_HeadSabar", (1, 1, 1), 0, 0.28, 1.0, None),
    "M_HeadLarasati": ("T_HeadLarasati", (1, 1, 1), 0, 0.38, 1.0, None),
    "M_HeadDarma": ("T_HeadDarma", (1, 1, 1), 0, 0.36, 1.0, None),
    "M_HeadSari": ("T_HeadSari", (1, 1, 1), 0, 0.38, 1.0, None),
    "M_EyeNpc": ("T_EyeNpc", (1, 1, 1), 0, 0.85, 1.0, None),
    "M_Blouse": ("T_Cloth", (0.66, 0.22, 0.17), 0, 0.2, 1.0, None),
    "M_Leather": ("T_Noise", (0.10, 0.055, 0.03), 0, 0.45, 1.0, None),
    "M_HairWhite": ("T_Noise", (0.70, 0.69, 0.66), 0, 0.3, 1.0, None),
    "M_Black": ("T_Noise", (0.018, 0.017, 0.02), 0, 0.3, 1.0, None),
    "M_Uniform": ("T_Cloth", (0.030, 0.055, 0.145), 0, 0.2, 1.0, None),
    # the shared cloth colours move to the smooth fabric too (tints as in dl_assets)
    "M_ClothKhaki": ("T_Cloth", (0.62, 0.56, 0.40), 0, 0.2, 1.0, None),
    "M_ClothDark": ("T_Cloth", (0.12, 0.12, 0.13), 0, 0.2, 1.0, None),
    "M_ClothTeal": ("T_Cloth", (0.12, 0.55, 0.55), 0, 0.2, 1.0, None),
    "M_ClothWhite": ("T_Cloth", (0.95, 0.95, 0.93), 0, 0.2, 1.0, None),
    "M_Hijab": ("T_Cloth", (0.30, 0.62, 0.55), 0, 0.25, 1.0, None),
}


def ensure_textures():
    """Flat placeholders so the materials can be registered before the first NPC has painted its textures."""
    if not os.path.exists(os.path.join(L.UNITY_TEX, "T_Cloth_A.png")):
        alb, h = tex_cloth()
        L.save_png("T_Cloth_A", alb)
        L.save_png("T_Cloth_N", L.height_to_normal(h - h.mean(), 0.5), non_color=True)
    for tex, *_ in MATS.values():
        if tex.startswith(("T_Head", "T_Eye")) and not os.path.exists(os.path.join(L.UNITY_TEX, tex + "_A.png")):
            L.save_png(tex + "_A", np.ones((16, 16, 3)) * _srgb(SKIN_LINEAR))


def smoothstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# ================================================================ BASE BODY
class Body:
    """The base mesh in memory: positions, faces, face sets, UVs, joint landmarks and ray casting."""

    def __init__(self, sex):
        names = [f"base_{sex}", f"base_{sex}_eyeL", f"base_{sex}_eyeR"]
        with bpy.data.libraries.load(BASE_FILE, link=False) as (src, dst):
            dst.objects = list(names)
        body, el, er = dst.objects
        me = body.data
        self.sex = sex
        self.co = [v.co.copy() for v in me.vertices]
        self.faces = [list(p.vertices) for p in me.polygons]
        fsa = me.attributes[".sculpt_face_set"].data
        self.fs = [fsa[i].value for i in range(len(me.polygons))]
        uva = me.attributes["UVMap"].data
        self.uv = [[Vector(uva[i].vector) for i in p.loop_indices] for p in me.polygons]
        self.eyes = []
        for e in (el, er):
            m = e.matrix_parent_inverse @ e.matrix_basis
            ua = e.data.attributes["UVMap"].data
            self.eyes.append(dict(
                co=[m @ v.co for v in e.data.vertices], center=m.translation.copy(),
                faces=[list(p.vertices) for p in e.data.polygons],
                uv=[[Vector(ua[i].vector) for i in p.loop_indices] for p in e.data.polygons]))
        for o in (el, er, body):
            data = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            if data.users == 0:
                bpy.data.meshes.remove(data)
        if sex == "female":
            self._mature()
        self._landmarks()

    def _mature(self, eye_scale=0.79, head_scale=0.94, jaw=0.011):
        """The stylized female head reads as a teenager: shrink eyes and head a little and lengthen the lower face."""
        neck_ids = self.verts_of({FS_NECK}) & self.verts_of({FS_CHEST, FS_SHOULDER})
        neck = sum(self.co[i].z for i in neck_ids) / len(neck_ids)
        centres = [e["center"].copy() for e in self.eyes]
        for p in self.co:
            for c in centres:
                d = (p - c).length
                if d < 0.055:
                    k = 1 - (1 - eye_scale) * smoothstep(0.055, 0.024, d)
                    p.x = c.x + (p.x - c.x) * k
                    p.z = c.z + (p.z - c.z) * k
        for e, c in zip(self.eyes, centres):
            e["co"] = [c + (v - c) * (eye_scale + 0.02) for v in e["co"]]
        mouth = centres[0].z - 0.062
        chin_zone = lambda p: smoothstep(mouth + 0.012, mouth - 0.030, p.z) * smoothstep(neck + 0.030, neck + 0.065, p.z)
        for p in self.co:
            if p.z > neck + 0.03 and p.y < 0.0:
                p.z -= jaw * chin_zone(p) * smoothstep(0.0, -0.05, p.y)
        pivot = Vector((0, 0.01, neck + 0.03))

        def shrink(p):
            k = 1 - (1 - head_scale) * smoothstep(neck + 0.02, neck + 0.09, p.z)
            return pivot + (p - pivot) * k

        self.co = [shrink(p) for p in self.co]
        for e in self.eyes:
            e["co"] = [shrink(v) for v in e["co"]]
            e["center"] = shrink(e["center"])

    def verts_of(self, sets):
        out = set()
        for f, s in zip(self.faces, self.fs):
            if s in sets:
                out.update(f)
        return out

    def joint(self, a, b, side=0):
        ids = self.verts_of(a) & self.verts_of(b)
        pts = [self.co[i] for i in ids if side == 0 or self.co[i].x * side > 0]
        return sum(pts, Vector()) / len(pts)

    def _landmarks(self):
        co = self.co
        self.top = max(v.z for v in co)
        self.S = self.joint({FS_SHOULDER}, {FS_UPARM}, 1)
        self.E = self.joint({FS_UPARM}, {FS_FOREARM}, 1)
        self.W = self.joint({FS_FOREARM}, FS_HANDS, 1)
        self.neck = self.joint({FS_NECK}, {FS_CHEST, FS_SHOULDER}).z
        self.waist = self.joint({FS_CHEST}, {FS_HIP}).z
        self.crotch = min(co[i].z for i in self.verts_of({FS_HIP}))
        self.knee = self.joint({FS_THIGH}, {FS_SHIN}, 1).z
        self.ankle = self.joint({FS_SHIN}, {288}, 1).z
        c, d = self.eyes[0]["center"], self.eyes[1]["center"]
        self.eye_x, self.eye_y, self.eye_z = abs(c.x - d.x) / 2, c.y, c.z
        lip = []
        for s in (47, 48):
            mid = [co[i] for i in self.verts_of({s}) if abs(co[i].x) < 0.002]
            lip.append(min(mid, key=lambda p: p.y))
        self.mouth_z = (lip[0].z + lip[1].z) / 2
        self.mouth_y = min(lip[0].y, lip[1].y)
        self.nose = min((co[i] for i in self.verts_of({FS_NOSE})), key=lambda p: p.y)
        self.chin = min(co[i].z for i in self.verts_of({FS_JAW}) if co[i].y < self.mouth_y + 0.04)

    def arm_t(self, p):
        """Distance along shoulder -> elbow -> wrist."""
        q = Vector((abs(p.x), p.y, p.z))
        best, acc = None, 0.0
        for a, b, lo, hi in ((self.S, self.E, -0.6, 1.0), (self.E, self.W, 0.0, 1.6)):
            d = b - a
            u = max(lo, min(hi, (q - a).dot(d) / d.length_squared))
            dist = (q - (a + d * u)).length
            if best is None or dist < best[0]:
                best = (dist, acc + u * d.length)
            acc += d.length
        return best[1]

    def finalize(self, belly):
        """Belly shape, then per-vertex arm weights and the ray-casting trees (all in the rest pose)."""
        arm_sets = {FS_UPARM, FS_FOREARM} | FS_HANDS
        arm_v = self.verts_of(arm_sets)
        shoulder_v = self.verts_of({FS_SHOULDER}) - arm_v
        if belly > 0:
            zc = self.waist + 0.015
            for i, p in enumerate(self.co):
                if i in arm_v:
                    continue
                g = math.exp(-((p.z - zc) / (0.14 if p.z < zc else 0.17)) ** 2)
                if g < 0.02:
                    continue
                front = smoothstep(0.06, -0.06, p.y)
                p.y -= belly * 1.35 * g * front
                p.x *= 1 + belly * 1.9 * g
                p.y += belly * 0.2 * g * (1 - front)
        up = (self.E - self.S).length
        self.up_len = up
        self.arm_len = up + (self.W - self.E).length
        self.armw, self.forew = [], []
        for i, p in enumerate(self.co):
            w = f = 0.0
            if i in arm_v or i in shoulder_v:
                t = self.arm_t(p)
                w = smoothstep(-0.035, 0.075, t)
                f = w * smoothstep(up - 0.045, up + 0.045, t)
            self.armw.append(w)
            self.forew.append(f)
        self.is_arm = [self.fs[k] in arm_sets or (self.fs[k] == FS_SHOULDER
                       and sum(self.armw[i] for i in f) / len(f) > 0.6) for k, f in enumerate(self.faces)]
        self.bvh = BVHTree.FromPolygons(self.co, self.faces)
        self.bvh_torso = BVHTree.FromPolygons(self.co, [f for f, a in zip(self.faces, self.is_arm) if not a])
        self.bvh_hood = BVHTree.FromPolygons(self.co, [f for k, (f, a) in enumerate(zip(self.faces, self.is_arm))
                                                       if not a and self.fs[k] != FS_EARS])
        self.kd = KDTree(len(self.co))
        for i, p in enumerate(self.co):
            self.kd.insert(p, i)
        self.kd.balance()

    def weights(self, p):
        i = self.kd.find(p)[1]
        return self.armw[i], self.forew[i]

    def front(self, x, z, off=0.0, tree=None):
        """Point on a surface seen from the front at (x, z), pushed out along its normal."""
        tree = tree or self.bvh
        hit = tree.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))
        if hit[0] is None:
            hit = tree.find_nearest(Vector((x, -0.1, z)))
        n = hit[1] if hit[1].y <= 0 else -hit[1]
        return hit[0] + n * off

    def surface(self, p, off):
        hit, n, _, _ = self.bvh.find_nearest(p)
        return hit + n * off


# ================================================================ GEOMETRY PARTS
class Part:
    """Rest-pose geometry waiting to be posed: vertices with arm weights, faces with material and optional UVs."""

    def __init__(self, body):
        self.body = body
        self.V, self.W, self.F = [], [], []

    def v(self, p, w=None):
        p = Vector(p)
        self.V.append(p)
        self.W.append(w if w is not None else self.body.weights(p))
        return len(self.V) - 1

    def face(self, idx, mat, uv=None):
        if len(set(idx)) >= 3:
            self.F.append((list(idx), mat, uv))

    def tube(self, pts, radii, mat, closed=False, sides=6, flat=1.0, weights=None):
        """Tube along a polyline; flat < 1 squashes it against the skin (straps, hems)."""
        n = len(pts)
        if n < 2:
            return
        rings = []
        for k in range(n):
            a = pts[(k - 1) % n] if (closed or k > 0) else pts[k]
            b = pts[(k + 1) % n] if (closed or k < n - 1) else pts[k]
            t = (b - a).normalized()
            _, nrm, _, _ = self.body.bvh.find_nearest(pts[k])
            u = nrm - t * nrm.dot(t)
            if u.length < 1e-6:
                u = t.orthogonal()
            u.normalize()
            side = t.cross(u).normalized()
            r = radii[k] if isinstance(radii, (list, tuple)) else radii
            w = weights[k] if weights else self.body.weights(pts[k])
            rings.append([self.v(pts[k] + u * math.cos(2 * math.pi * j / sides) * r * flat
                                 + side * math.sin(2 * math.pi * j / sides) * r, w) for j in range(sides)])
        for k in range(n if closed else n - 1):
            a, b = rings[k], rings[(k + 1) % n]
            for j in range(sides):
                self.face([a[j], a[(j + 1) % sides], b[(j + 1) % sides], b[j]], mat)
        if not closed:
            self.face(list(reversed(rings[0])), mat)
            self.face(rings[-1], mat)

    def grid(self, rows, mat, closed=False, uv_tile=None, w=None):
        """Quads between rows of points. Rows go from top to bottom, points turn counter-clockwise."""
        ids = [[self.v(p, w) for p in row] for row in rows]
        n = len(rows[0])
        arc = None
        if uv_tile:
            mid = rows[len(rows) // 2]
            length = sum((mid[(j + 1) % n] - mid[j]).length for j in range(n))
            arc = max(1, round(length / uv_tile)) / n
        for i in range(len(rows) - 1):
            for j in range(n if closed else n - 1):
                k = (j + 1) % n
                uv = None
                if arc:
                    uv = [(j * arc, rows[i][j].z / uv_tile), (j * arc, rows[i + 1][j].z / uv_tile),
                          ((j + 1) * arc, rows[i + 1][k].z / uv_tile), ((j + 1) * arc, rows[i][k].z / uv_tile)]
                self.face([ids[i][j], ids[i + 1][j], ids[i + 1][k], ids[i][k]], mat, uv)
        return ids

    def fan(self, apex_point, ring, mat, up=True, w=(0.0, 0.0)):
        apex = self.v(apex_point, w)
        n = len(ring)
        for j in range(n):
            a, b = ring[j], ring[(j + 1) % n]
            self.face([apex, a, b] if up else [apex, b, a], mat)

    def ellipsoid(self, c, rx, ry, rz, mat, seg=10, rings=7):
        c = Vector(c)
        rows = [[c + Vector((math.sin(math.pi * i / rings) * math.cos(2 * math.pi * j / seg) * rx,
                             math.sin(math.pi * i / rings) * math.sin(2 * math.pi * j / seg) * ry,
                             math.cos(math.pi * i / rings) * rz)) for j in range(seg)] for i in range(1, rings)]
        w = self.body.weights(c)
        ids = self.grid(rows, mat, closed=True, w=w)
        self.fan(c + Vector((0, 0, rz)), ids[0], mat, True, w)
        self.fan(c - Vector((0, 0, rz)), ids[-1], mat, False, w)

    def put(self, builder, xform):
        verts = [builder.bm.verts.new(xform(p, w)) for p, w in zip(self.V, self.W)]
        for idx, mat, uv in self.F:
            try:
                f = builder.bm.faces.new([verts[i] for i in idx])
            except ValueError:
                continue
            f.material_index = builder.mi(mat)
            f.smooth = True
            if uv:
                for lp, c in zip(f.loops, uv):
                    lp[builder.uv].uv = c
                f[builder.custom] = 1


def tree_of(part):
    return BVHTree.FromPolygons(part.V, [f for f, _, _ in part.F])


# ================================================================ CLOTHES FROM THE BODY
COLLAR_SLOPE = Vector((0, -0.42, 1)).normalized()       # collar sits lower at the throat than at the nape


def _body_bm(body):
    bm = bmesh.new()
    wa = bm.verts.layers.float.new("armw")
    fo = bm.verts.layers.float.new("forew")
    fs = bm.faces.layers.int.new("fs")
    arm = bm.faces.layers.int.new("arm")
    vs = []
    for i, p in enumerate(body.co):
        v = bm.verts.new(p)
        v[wa] = body.armw[i]
        v[fo] = body.forew[i]
        vs.append(v)
    for k, f in enumerate(body.faces):
        face = bm.faces.new([vs[i] for i in f])
        face[fs] = body.fs[k]
        face[arm] = 1 if body.is_arm[k] else 0
    bm.normal_update()
    return bm


def _cut(bm, co, no, only=None):
    faces = [f for f in bm.faces if only is None or only(f)]
    geom = list({v for f in faces for v in f.verts}) + list({e for f in faces for e in f.edges}) + faces
    bmesh.ops.bisect_plane(bm, geom=geom, plane_co=co, plane_no=Vector(no).normalized(), dist=1e-5)


def _strip(bm, keep):
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not keep(f)], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.normal_update()


def _boundary_loops(bm):
    seen, loops = set(), []
    for e0 in bm.edges:
        if not e0.is_boundary or e0 in seen:
            continue
        seen.add(e0)
        loop = [e0.verts[0], e0.verts[1]]
        while True:
            nxt = next((e for e in loop[-1].link_edges if e.is_boundary and e not in seen), None)
            if nxt is None:
                break
            seen.add(nxt)
            loop.append(nxt.other_vert(loop[-1]))
        if len(loop) > 6:
            if loop[-1] is loop[0]:
                loop.pop()
            loops.append(loop)
    return loops


def _tuck_edges(body, bm, depth=0.001):
    """Folds every open edge down to the skin so the cloth has thickness instead of a paper edge."""
    ret = bmesh.ops.extrude_edge_only(bm, edges=[e for e in bm.edges if e.is_boundary])
    for v in [g for g in ret["geom"] if isinstance(g, bmesh.types.BMVert)]:
        hit, n, _, _ = body.bvh.find_nearest(v.co)
        v.co = v.co.lerp(hit + n * depth, 0.8)


def _centres(body, side, ids, values, key):
    """Centre line of a limb: middle of the body points per slice of `key` (height for legs, distance for arms)."""
    pts = [(key(body.co[i]), body.co[i]) for i in ids if body.co[i].x * side > 0]
    out = []
    for a in values:
        near = [p for k, p in pts if abs(k - a) < 0.035]
        if near:
            lo = Vector((min(p.x for p in near), min(p.y for p in near), min(p.z for p in near)))
            hi = Vector((max(p.x for p in near), max(p.y for p in near), max(p.z for p in near)))
            out.append((a, (lo + hi) / 2))
    return out


def _interp_centre(line, a):
    if a <= line[0][0]:
        return line[0][1]
    for (a0, c0), (a1, c1) in zip(line, line[1:]):
        if a <= a1:
            return c0.lerp(c1, (a - a0) / (a1 - a0))
    return line[-1][1]


def garment(body, mat, hem=None, neck=None, sleeve=None, bottom=None, top=None, off=0.009, smooth=20,
            leg_r=None, sleeve_r=None, tile=0.6, wrinkle=0.0032, seam=0.0045):
    """A piece of clothing copied from the body surface.
    shirt: hem (lowest height), neck (collar height), sleeve (distance along the arm)
    trousers: bottom / top (height range); leg_r = (thigh, knee, hem) minimum radius for a straight cut."""
    bm = _body_bm(body)
    fs = bm.faces.layers.int["fs"]
    arm = bm.faces.layers.int["arm"]
    shirt = neck is not None
    if shirt:
        _cut(bm, (0, 0, hem), (0, 0, 1))
        collar = Vector((0, -0.03, neck))
        _cut(bm, collar, COLLAR_SLOPE, only=lambda f: f.calc_center_median().z > neck - 0.12 and not f[arm])
        for s in (1, -1):
            a, b, u = (body.S, body.E, sleeve) if sleeve <= body.up_len else (body.E, body.W, sleeve - body.up_len)
            d = (b - a).normalized()
            d = Vector((d.x * s, d.y, d.z))
            _cut(bm, Vector((a.x * s, a.y, a.z)) + d * u, d,
                 only=lambda f: f[arm] and f.calc_center_median().x * s > 0)
        head_sets = {FS_SCALP, FS_EARS, FS_NOSE, FS_JAW, 27, 28, 37, 47, 48, 49}

        def keep(f):
            c = f.calc_center_median()
            if f[fs] in head_sets or f[fs] in FS_HANDS:
                return False
            if f[arm]:
                return body.arm_t(c) < sleeve
            return c.z > hem and (c - collar).dot(COLLAR_SLOPE) < 0 and f[fs] not in (FS_THIGH, FS_SHIN)
    else:
        _cut(bm, (0, 0, bottom), (0, 0, 1))
        _cut(bm, (0, 0, top), (0, 0, 1))

        def keep(f):
            c = f.calc_center_median()
            return not f[arm] and f[fs] not in FS_HANDS and bottom < c.z < top
    _strip(bm, keep)
    # relax the muscle definition, then lift the cloth off the skin
    interior = [v for v in bm.verts if not v.is_boundary]
    for _ in range(smooth):
        bmesh.ops.smooth_vert(bm, verts=interior, factor=0.55, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * off

    if not shirt:       # trousers hang flat over the crotch
        zc = body.crotch + 0.04
        flat = body.front(0.07, zc).y - off * 0.6
        for v in bm.verts:
            p = v.co
            if abs(p.x) < 0.08 and p.y < flat and abs(p.z - zc) < 0.14:
                p.y += (flat - p.y) * smoothstep(0.08, 0.04, abs(p.x)) * smoothstep(0.14, 0.06, abs(p.z - zc))
    wa = bm.verts.layers.float["armw"]
    fo = bm.verts.layers.float["forew"]
    arm_v = {v for f in bm.faces if f[arm] for v in f.verts}
    if leg_r and not shirt:
        zs = [body.ankle + 0.04 + 0.05 * k for k in range(int((body.crotch - body.ankle) / 0.05) + 1)]
        legs = body.verts_of({FS_THIGH, FS_SHIN, FS_HIP})
        lines = {s: _centres(body, s, legs, zs, lambda p: p.z) for s in (1, -1)}
        for v in bm.verts:
            z = v.co.z
            if z > body.crotch - 0.02:
                continue
            c = _interp_centre(lines[1 if v.co.x > 0 else -1], z)
            r = float(np.interp(z, [bottom, body.knee, body.crotch], [leg_r[2], leg_r[1], leg_r[0]]))
            d = Vector((v.co.x - c.x, v.co.y - c.y, 0))
            if 1e-5 < d.length < r:
                v.co += d.normalized() * (r - d.length) * smoothstep(body.crotch - 0.02, body.crotch - 0.10, z)
    if sleeve_r and shirt:
        ts = [0.04 * k for k in range(int(body.arm_len / 0.04) + 2)]
        arm_ids = body.verts_of({FS_UPARM, FS_FOREARM})
        lines = {s: _centres(body, s, arm_ids, ts, body.arm_t) for s in (1, -1)}
        for v in arm_v:
            line = lines[1 if v.co.x > 0 else -1]
            t = body.arm_t(v.co)
            c = _interp_centre(line, t)
            axis = (_interp_centre(line, t + 0.05) - _interp_centre(line, t - 0.05)).normalized()
            d = v.co - c
            d -= axis * d.dot(axis)
            r = float(np.interp(t, [0.06, body.up_len, body.arm_len], sleeve_r))
            if 1e-5 < d.length < r:
                v.co += d.normalized() * (r - d.length) * smoothstep(0.02, 0.10, t)

    for v in bm.verts:      # never inside the skin
        hit, n, _, _ = body.bvh.find_nearest(v.co)
        if (v.co - hit).dot(n) < off * 0.75 and (v.co - hit).length < 0.03:
            v.co = hit + n * off * 0.75

    if wrinkle:
        bm.normal_update()
        for v in bm.verts:
            p = v.co
            if v in arm_v:
                t = body.arm_t(p)
                m = math.exp(-((t - body.up_len) / 0.07) ** 2)
                wave = math.sin(t * 190 + p.y * 40)
            else:
                m = (math.exp(-((p.z - body.knee) / 0.09) ** 2) + math.exp(-((p.z - body.waist) / 0.08) ** 2)
                     + 0.8 * math.exp(-((p.z - body.ankle - 0.08) / 0.05) ** 2))
                wave = math.sin(p.z * 150 + math.atan2(p.y, p.x) * 3.0 + math.sin(p.x * 31) * 1.7)
            v.co += v.normal * wrinkle * min(1.0, m) * wave

    # the open edges (collar, cuffs, hem) get a seam and some thickness
    loops = [[(v.co.copy(), (v[wa], v[fo])) for v in lp] for lp in _boundary_loops(bm)]
    _tuck_edges(body, bm)

    part = Part(body)
    index = {v: part.v(v.co, (v[wa], v[fo])) for v in bm.verts}
    for f in bm.faces:
        pts = [v.co for v in f.verts]
        c = f.calc_center_median()
        if f[arm]:
            s = 1 if c.x > 0 else -1
            d = (body.W - body.S).normalized()
            d = Vector((d.x * s, d.y, d.z))
            o = Vector((body.S.x * s, body.S.y, body.S.z))
            e1 = d.orthogonal().normalized()
            e2 = d.cross(e1)
            coords = [(math.atan2((p - o).dot(e2), (p - o).dot(e1)), (p - o).dot(d)) for p in pts]
            radius = 0.055
        elif not shirt and c.z < body.crotch:
            s = 1 if c.x > 0 else -1
            coords = [(math.atan2(p.y, p.x - s * 0.09), p.z) for p in pts]
            radius = 0.075
        else:
            coords = [(math.atan2(p.x, -p.y), p.z) for p in pts]
            radius = 0.16
        angles = [a for a, _ in coords]
        if max(angles) - min(angles) > math.pi:
            coords = [(a + 2 * math.pi if a < 0 else a, h) for a, h in coords]
        reps = max(1, round(2 * math.pi * radius / tile))
        part.face([index[v] for v in f.verts], mat, [(a / (2 * math.pi) * reps, h / tile) for a, h in coords])
    if seam:
        for lp in loops:
            part.tube([p for p, _ in lp], seam, mat, closed=True, sides=5, weights=[w for _, w in lp])
    bm.free()
    return part


# ---------------------------------------------------------------- wraps (skirt, belt, peci, sole)
def polar_hull(points2d, centre, n):
    """Radii of the convex hull of the points, sampled at n angles starting at the front (-Y), counter-clockwise."""
    hull = [points2d[i] for i in convex_hull_2d(points2d)]
    out = []
    for k in range(n):
        a = -math.pi / 2 + 2 * math.pi * k / n
        d = Vector((math.cos(a), math.sin(a)))
        best = 0.0
        for p, q in zip(hull, hull[1:] + hull[:1]):
            e = q - p
            den = d.x * e.y - d.y * e.x
            if abs(den) < 1e-9:
                continue
            w = p - centre
            t = (w.x * e.y - w.y * e.x) / den
            u = (w.x * d.y - w.y * d.x) / den
            if t > best and -1e-6 <= u <= 1 + 1e-6:
                best = t
        out.append(best)
    return out


def hull_ring(body, z, n=48, off=0.0, cy=0.0, tree=None):
    """Convex outline of the torso, head or legs (no arms) at height z."""
    hits = []
    for k in range(72):
        a = 2 * math.pi * k / 72
        d = Vector((math.cos(a), math.sin(a), 0))
        hit = (tree or body.bvh_torso).ray_cast(Vector((0, cy, z)) + d * 0.8, -d, 0.8)
        if hit[0]:
            hits.append(Vector((hit[0].x, hit[0].y)))
    return [r + off for r in polar_hull(hits, Vector((0, cy)), n)]


def ring_points(radii, z, cx=0.0, cy=0.0):
    n = len(radii)
    return [Vector((cx + math.cos(-math.pi / 2 + 2 * math.pi * k / n) * r,
                    cy + math.sin(-math.pi / 2 + 2 * math.pi * k / n) * r, z)) for k, r in enumerate(radii)]


def skirt(body, mat, z_top, z_bot, off=0.012, flare=0.0, folds=0.02, tile=0.6, n=56):
    part = Part(body)
    rows, held = [], [0.0] * n
    steps = 18
    for i in range(steps + 1):
        v = i / steps
        z = z_top + (z_bot - z_top) * v
        rad = hull_ring(body, z, n, off)
        if z < body.crotch + 0.12:           # below the hips the cloth hangs instead of following the legs
            rad = [max(r, h * 0.985) for r, h in zip(rad, held)]
        held = rad
        depth = folds * smoothstep(0.1, 0.8, v)
        rows.append(ring_points([r * (1 + flare * v) * (1 + depth * math.sin(k / n * math.pi * 18 + v * 2.2))
                                 for k, r in enumerate(rad)], z))
    part.grid(rows, mat, closed=True, uv_tile=tile, w=(0.0, 0.0))
    part.tube(rows[-1], 0.006, mat, closed=True, sides=5, weights=[(0, 0)] * n)
    return part, rows


def band(body, mat, z0, z1, off, n=56, thick=0.004):
    part = Part(body)
    r = [max(a, b) for a, b in zip(hull_ring(body, z0, n, off), hull_ring(body, z1, n, off))]
    part.grid([ring_points(r, z1), ring_points(r, z0)], mat, closed=True, w=(0.0, 0.0))
    for z in (z0, z1):
        part.tube(ring_points(r, z), thick, mat, closed=True, sides=5, weights=[(0, 0)] * n)
    return part


def surface_patch(body, tree, mat, x0, x1, z0, z1, off=0.004, nx=6, nz=5):
    """A thin panel lying on a garment seen from the front: pocket flap, badge, name tag, buckle."""
    part = Part(body)
    rows = []
    for i in range(nz + 1):
        z = z1 + (z0 - z1) * i / nz
        rows.append([body.front(x0 + (x1 - x0) * j / nx, z, off, tree) for j in range(nx + 1)])
    part.grid(rows, mat)
    edge = rows[0] + [r[-1] for r in rows[1:]] + rows[-1][::-1][1:] + [r[0] for r in rows[::-1][1:-1]]
    part.tube(edge, 0.0028, mat, closed=True, sides=4)
    return part


# ================================================================ HEAD COVERINGS AND HAIR
def hijab(body, mat, cap=None, pin=None):
    """Hood with an oval face opening, draped over the shoulders and chest. cap = inner band at the forehead,
    pin = brooch under the chin."""
    part = Part(body)
    n = 72
    top = body.top + 0.014
    z0 = body.top - 0.035
    ring_top = hull_ring(body, z0, n, 0.016, tree=body.bvh_hood)
    rows = [ring_points([r * f for r in ring_top], z0 + (top - z0) * math.sqrt(1 - f * f)) for f in (0.35, 0.65, 0.88)]
    neck_z = body.neck + 0.075
    held = [0.0] * n
    z = z0
    while z > neck_z:
        raw = hull_ring(body, z, n, 0.021, tree=body.bvh_hood)
        held = [max(r, h * 0.968) for r, h in zip(raw, held)]           # falls loosely instead of hugging the neck
        rows.append(ring_points(held, z))
        z -= 0.013
    def radius(k, zz):
        ang = -math.pi / 2 + 2 * math.pi * k / n
        d = Vector((math.cos(ang), math.sin(ang), 0))
        hit = body.bvh_hood.ray_cast(Vector((0, 0, zz)) + d * 0.8, -d, 0.8)
        return math.hypot(hit[0].x, hit[0].y) + 0.022 if hit[0] else 0.0

    steps = 16
    start, previous = held, held
    for i in range(steps + 1):                          # drape: a soft cone down to the shoulders and chest
        v = i / steps
        radii, heights = [], []
        for k in range(n):
            a = 2 * math.pi * k / n                     # 0 = front
            front, back = max(0.0, math.cos(a)), max(0.0, -math.cos(a))
            zb = body.neck - 0.065 - 0.150 * front ** 2 - 0.115 * back ** 2
            zz = neck_z + (zb - neck_z) * v
            end = max(radius(k, zb), radius(k, max(zb, body.neck - 0.075)))
            cone = start[k] + max(0.0, end - start[k]) * smoothstep(0.0, 1.0, v) ** 0.9
            radii.append(max(radius(k, zz), cone, previous[k] * 0.99))
            heights.append(zz)
        for _ in range(6):
            radii = [max(radii[k], (radii[k - 1] + radii[(k + 1) % n]) / 2) for k in range(n)]
        previous = radii
        # uneven vertical folds that open towards the hem, and a few slanted creases
        # folds only push outwards, so the shirt underneath never pokes through
        row = ring_points([r * (1 + v * (0.058 * (1 + math.sin(k / n * math.pi * 14 + 2.0 * v + 0.6 * math.sin(k / n * math.pi * 6)))
                                         + 0.016 * (1 + math.sin(k / n * math.pi * 34 - 3.0 * v))))
                           for k, r in enumerate(radii)], 0)
        for k, (p, h) in enumerate(zip(row, heights)):
            p.z = h + 0.008 * math.sin(math.pi * v) * math.sin(k / n * math.pi * 8 + v * 7.0)
        rows.append(row)

    z_hi, z_lo = body.eye_z + 0.074, body.chin - 0.022
    zc, half_h = (z_hi + z_lo) / 2, (z_hi - z_lo) / 2
    half_w = body.eye_x + 0.046

    def q(p):
        return math.hypot(p.x / half_w, (p.z - zc) / half_h)

    inside = [[p.y < -0.02 and q(p) < 1 for p in row] for row in rows]
    ids = [[part.v(p, (0.0, 0.0)) for p in row] for row in rows]
    rim_ids = set()
    for i in range(len(rows) - 1):
        for j in range(n):
            k = (j + 1) % n
            quad = [(i, j), (i + 1, j), (i + 1, k), (i, k)]
            flags = [inside[a][b] for a, b in quad]
            if all(flags):
                continue
            rim_ids.update(c for c, f in zip(quad, flags) if f)
            part.face([ids[a][b] for a, b in quad], mat)
    for a, b in rim_ids:                                 # snap the cut edge onto the oval
        p = part.V[ids[a][b]]
        s = 1 / max(q(p), 1e-3)
        p.x *= s
        p.z = zc + (p.z - zc) * s
    part.fan(Vector((0, 0, top)), ids[0], mat)
    # the cut edge gets a rounded hem and a lining that closes the gap down to the skin
    edge = sorted(rim_ids, key=lambda c: math.atan2(part.V[ids[c[0]][c[1]]].x / half_w,
                                                    (part.V[ids[c[0]][c[1]]].z - zc) / half_h))
    rim = [part.V[ids[i][j]].copy() for i, j in edge]
    count = len(rim)
    outer = [ids[i][j] for i, j in edge]
    inner = [part.v(body.surface(p, 0.0015), (0.0, 0.0)) for p in rim]
    for k in range(count):
        m = (k + 1) % count
        part.face([outer[k], inner[k], inner[m], outer[m]], mat)
    part.tube(rim, 0.0075, mat, closed=True, sides=6, weights=[(0, 0)] * count)
    layer = []                                           # a second fold of cloth lying just outside the rim
    for p in rim:
        ox, oz = p.x / half_w, (p.z - zc) / half_h
        ln = max(math.hypot(ox, oz), 1e-3)
        layer.append(Vector((p.x + ox / ln * 0.013, p.y - 0.003, p.z + oz / ln * 0.013 - 0.002)))
    part.tube(layer, 0.0062, mat, closed=True, sides=6, weights=[(0, 0)] * count)
    part.tube(rows[-1], 0.005, mat, closed=True, sides=5, weights=[(0, 0)] * n)
    if cap:         # inner cap showing under the front edge, over the forehead
        arc = []
        for k in range(25):
            a = math.radians(-78 + 156 * k / 24)
            x, z = math.sin(a) * half_w * 0.88, zc + math.cos(a) * half_h * 0.905
            arc.append(body.front(x, z, 0.006, body.bvh_hood))
        part.tube(arc, 0.0060, cap, sides=6, flat=0.35, weights=[(0, 0)] * len(arc))
    if pin:
        z = body.chin - 0.052
        front = min((p for row in rows for p in row if abs(p.x) < 0.02 and abs(p.z - z) < 0.02), key=lambda p: p.y)
        c = Vector((0.0, front.y - 0.006, z))
        part.ellipsoid(c, 0.012, 0.006, 0.012, pin, seg=10, rings=6)
        for k in range(6):
            a = 2 * math.pi * k / 6
            part.ellipsoid(c + Vector((0.014 * math.cos(a), 0.001, 0.014 * math.sin(a))), 0.0055, 0.0035, 0.0055, pin, seg=7, rings=4)
    return part


def peci(body, mat, trim=None, tilt=7.0):
    part = Part(body)
    n = 40
    z0 = body.eye_z + 0.083
    z1 = body.top + 0.022
    base = hull_ring(body, z0, n, 0.009)
    rot = Matrix.Rotation(math.radians(-tilt), 3, 'X')
    piv = Vector((0, 0, z0))

    def ring(scale, z):
        return [piv + rot @ (p - piv) for p in ring_points([r * scale for r in base], z)]

    rows = [ring(0.30, z1 + 0.002), ring(0.72, z1), ring(0.90, z1 - 0.008), ring(0.97, z1 - 0.03),
            ring(1.0, (z0 + z1) / 2), ring(1.01, z0)]
    ids = part.grid(rows, mat, closed=True, w=(0.0, 0.0))
    part.fan(piv + rot @ Vector((0, 0, z1 + 0.003 - z0)), ids[0], mat)
    part.tube(ring(1.018, z0 + 0.004), 0.0045, trim or mat, closed=True, sides=5, weights=[(0, 0)] * n)
    if trim:
        part.tube(ring(1.014, z0 + 0.024), 0.0025, trim, closed=True, sides=4, weights=[(0, 0)] * n)
    return part


def caping(body, mat="M_Straw", trim="M_Rope"):
    part = Part(body)
    n = 40
    tilt = Matrix.Rotation(math.radians(-9), 3, 'X')
    piv = Vector((0, 0.005, body.eye_z + 0.105))

    def ring(r, dz):
        return [piv + tilt @ Vector((math.cos(2 * math.pi * k / n) * r, math.sin(2 * math.pi * k / n) * r, dz))
                for k in range(n)]

    rows = [ring(0.012, 0.185), ring(0.075, 0.155), ring(0.16, 0.098), ring(0.235, 0.042), ring(0.285, 0.0)]
    ids = part.grid(rows, mat, closed=True, uv_tile=0.4, w=(0.0, 0.0))
    part.fan(piv + tilt @ Vector((0, 0, 0.19)), ids[0], mat)
    under = [ring(0.285, -0.006), ring(0.20, 0.028), ring(0.10, 0.062), ring(0.02, 0.078)]
    part.grid(under, mat, closed=True, uv_tile=0.4, w=(0.0, 0.0))
    part.tube(ring(0.288, -0.003), 0.006, trim, closed=True, sides=5, weights=[(0, 0)] * n)
    for r, dz in ((0.16, 0.101), (0.235, 0.045)):
        part.tube(ring(r, dz), 0.0022, trim, closed=True, sides=4, weights=[(0, 0)] * n)
    return part


def hairline_table(body):
    """(angle around the head, lowest hair height): 0 = front, pi = back."""
    e = body.eye_z
    return ([0.0, 0.7, 1.05, 1.35, 1.75, 2.3, math.pi],
            [e + 0.088, e + 0.070, e + 0.035, e + 0.045, e - 0.010, e - 0.062, e - 0.070])


def hair(body, mat, thick=0.008, noise=0.004, top_volume=0.010):
    part = Part(body)
    bm = _body_bm(body)
    fs = bm.faces.layers.int["fs"]
    angles, heights = hairline_table(body)

    def line(p):
        return float(np.interp(abs(math.atan2(p.x, -(p.y + 0.01))), angles, heights))

    def keep(f):
        c = f.calc_center_median()
        return f[fs] in (FS_SCALP, FS_NECK, FS_JAW) and c.z > line(c) - 0.006 and c.z > body.eye_z - 0.08

    _strip(bm, keep)
    for v in bm.verts:
        if v.is_boundary and abs(v.co.z - line(v.co)) < 0.03:
            v.co.z = line(v.co)
    bm.normal_update()
    for v in bm.verts:
        p = v.co.copy()
        up = smoothstep(body.eye_z + 0.07, body.top, p.z)
        bump = math.sin(p.x * 260 + p.z * 90) * math.sin(p.y * 210 - p.z * 130)
        edge = 0.35 if v.is_boundary else 1.0
        v.co = p + v.normal * (thick * edge + noise * bump * edge + top_volume * up)
    _tuck_edges(body, bm, -0.002)
    index = {v: part.v(v.co, (0.0, 0.0)) for v in bm.verts}
    for f in bm.faces:
        part.face([index[v] for v in f.verts], mat)
    bm.free()
    return part


def locks(body, mat, specs, r0=0.011):
    """Tapered strands lying on the head. specs: list of [(angle, height above the eyes), ...] control points."""
    part = Part(body)
    for pts in specs:
        path = []
        for (a0, h0), (a1, h1) in zip(pts, pts[1:]):
            for k in range(6):
                u = k / 6
                a, z = a0 + (a1 - a0) * u, min(body.eye_z + h0 + (h1 - h0) * u, body.top - 0.004)
                d = Vector((math.sin(a), -math.cos(a), 0))
                hit = body.bvh.ray_cast(Vector((0, -0.01, z)) + d * 0.5, -d, 0.5)
                path.append(hit[0] if hit[0] else Vector((0, -0.01, z)))
        m = max(1, len(path) - 1)
        lifted = [body.surface(p, 0.016 + 0.006 * math.sin(math.pi * i / m)) for i, p in enumerate(path)]
        radii = [r0 * math.sin(math.pi * (0.2 + 0.78 * (1 - i / len(lifted)))) + 0.0012 for i in range(len(lifted))]
        part.tube(lifted, radii, mat, sides=6, flat=0.6, weights=[(0, 0)] * len(lifted))
    return part


def moustache(body, mat, droop=0.010, r=0.0085):
    part = Part(body)
    for s in (1, -1):
        pts, radii = [], []
        for k in range(9):
            u = k / 8
            pts.append(body.front(s * (0.003 + 0.043 * u), body.mouth_z + 0.022 - 0.005 * u - droop * u * u, 0.0045))
            radii.append(r * (1 - 0.75 * u))
        part.tube(pts, radii, mat, sides=7, flat=0.7, weights=[(0, 0)] * 9)
    return part


def beard(body, mat):
    """Short beard around the jaw and chin."""
    part = Part(body)
    bm = _body_bm(body)
    fs = bm.faces.layers.int["fs"]
    zmax = body.mouth_z - 0.025

    def keep(f):
        c = f.calc_center_median()
        side = smoothstep(0.035, 0.085, abs(c.x))
        return f[fs] in (FS_JAW, FS_SCALP) and body.chin - 0.006 < c.z < zmax + 0.045 * side and c.y < -0.035

    _strip(bm, keep)
    for loop in _boundary_loops(bm):
        for _ in range(5):
            soft = [(loop[k - 1].co + v.co * 2 + loop[(k + 1) % len(loop)].co) / 4 for k, v in enumerate(loop)]
            for v, c in zip(loop, soft):
                v.co = c
    for v in bm.verts:
        p = v.co.copy()
        g = math.exp(-((p.x / 0.04) ** 2)) * smoothstep(zmax, body.chin, p.z)
        edge = 0.15 if v.is_boundary else 1.0
        bump = math.sin(p.x * 300 + p.z * 140) * math.sin(p.z * 260)
        v.co = p + v.normal * (0.008 + 0.006 * g + 0.0022 * bump) * edge + Vector((0, -0.002, -0.022)) * g
    _tuck_edges(body, bm, -0.002)
    index = {v: part.v(v.co, (0.0, 0.0)) for v in bm.verts}
    for f in bm.faces:
        part.face([index[v] for v in f.verts], mat)
    bm.free()
    return part


# ================================================================ FOOTWEAR
def _foot(body, side):
    return [body.co[i] for i in body.verts_of(FS_FEET) if body.co[i].x * side > 0]


def sole(body, mat, thick, grow, z_top):
    part = Part(body)
    n = 32
    for s in (1, -1):
        pts = [Vector((p.x, p.y)) for p in _foot(body, s) if p.z < 0.03]
        c = Vector(((min(p.x for p in pts) + max(p.x for p in pts)) / 2,
                    (min(p.y for p in pts) + max(p.y for p in pts)) / 2))
        radii = [r + grow for r in polar_hull(pts, c, n)]

        def ring(f, z):
            return ring_points([r * f for r in radii], z, c.x, c.y)

        rows = [ring(0.5, z_top), ring(0.96, z_top), ring(1.0, z_top - 0.004), ring(1.01, z_top - thick + 0.005),
                ring(0.96, z_top - thick), ring(0.5, z_top - thick)]
        ids = part.grid(rows, mat, closed=True, w=(0.0, 0.0))
        part.fan(Vector((c.x, c.y, z_top)), ids[0], mat, True)
        part.fan(Vector((c.x, c.y, z_top - thick)), ids[-1], mat, False)
    return part


def sandals(body, strap="M_Leather", under="M_Rubber"):
    part = sole(body, under, 0.022, 0.008, 0.002)
    for s in (1, -1):
        foot = _foot(body, s)
        ymin, ymax = min(p.y for p in foot), max(p.y for p in foot)
        for frac, rad in ((0.27, 0.011), (0.56, 0.0095)):
            y = ymin + (ymax - ymin) * frac
            near = [p for p in foot if abs(p.y - y) < 0.012]
            x0, x1 = min(p.x for p in near), max(p.x for p in near)
            cx, rx, h = (x0 + x1) / 2, (x1 - x0) / 2 + 0.004, max(p.z for p in near) + 0.004
            pts = [Vector((cx + math.cos(math.pi * k / 10) * rx, y,
                           0.002 + max(0.0, math.sin(math.pi * k / 10)) ** 0.6 * h)) for k in range(11)]
            part.tube(pts, rad, strap, sides=6, flat=0.35, weights=[(0, 0)] * len(pts))
    return part


def shoes(body, mat, under="M_Rubber", height=0.115):
    """Closed shoes: a rounded loft along the foot, so no toes show."""
    part = sole(body, under, 0.028, 0.014, 0.006)
    n = 24
    stations = [0.0, 0.025, 0.08, 0.16, 0.26, 0.38, 0.50, 0.62, 0.74, 0.86, 0.95, 1.0]
    for s in (1, -1):
        foot = _foot(body, s) + [body.co[i] for i in body.verts_of({FS_SHIN})
                                 if body.co[i].x * s > 0 and body.co[i].z < height]
        ymin, ymax = min(p.y for p in foot), max(p.y for p in foot)
        rows = []
        for u in stations:
            y = ymin + (ymax - ymin) * u
            near = [p for p in foot if abs(p.y - y) < 0.024 and p.z < height]
            x0, x1 = min(p.x for p in near), max(p.x for p in near)
            h = min(height, max(p.z for p in near)) + 0.012
            cap = 1.0 if 0.0 < u < 1.0 else 0.55
            cx, rx = (x0 + x1) / 2, ((x1 - x0) / 2 + 0.011) * cap
            yy = y + (0.012 if u == 1.0 else -0.012 if u == 0.0 else 0.0)
            row = []
            for k in range(n):
                c, sn = math.cos(2 * math.pi * k / n), math.sin(2 * math.pi * k / n)
                row.append(Vector((cx + math.copysign(abs(c) ** 0.8, c) * rx, yy,
                                   0.006 + (math.copysign(abs(sn) ** 0.75, sn) * 0.5 + 0.5) * h * (0.75 + 0.25 * cap))))
            rows.append(row)
        ids = [[part.v(p, (0.0, 0.0)) for p in row] for row in rows]
        for i in range(len(rows) - 1):
            for j in range(n):
                k = (j + 1) % n
                part.face([ids[i][j], ids[i + 1][j], ids[i + 1][k], ids[i][k]], mat)
        part.face(ids[0], mat)
        part.face(ids[-1][::-1], mat)
        for lace in (0.38, 0.50, 0.62):
            i = stations.index(lace)
            top = [rows[i][k] + Vector((0, 0, 0.004)) for k in range(n // 4 - 3, n // 4 + 4)]
            part.tube(top, 0.003, under, sides=4, weights=[(0, 0)] * len(top))
    return part


# ================================================================ PAINTED TEXTURES
def _raster(size, tris):
    """tris: (uv[3], value[3] as 3D points, face set). Returns per texel value, face set and coverage."""
    pos = np.zeros((size, size, 3))
    fsm = np.zeros((size, size), dtype=np.int32)
    done = np.zeros((size, size), dtype=bool)
    for uv, p, s in tris:
        a, b, c = [np.array((u[0] * size, u[1] * size)) for u in uv]
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-9:
            continue
        lo = np.clip(np.floor(np.minimum(np.minimum(a, b), c) - 1).astype(int), 0, size - 1)
        hi = np.clip(np.ceil(np.maximum(np.maximum(a, b), c) + 1).astype(int), 0, size - 1)
        gx, gy = np.meshgrid(np.arange(lo[0], hi[0] + 1) + 0.5, np.arange(lo[1], hi[1] + 1) + 0.5)
        l0 = ((b[1] - c[1]) * (gx - c[0]) + (c[0] - b[0]) * (gy - c[1])) / den
        l1 = ((c[1] - a[1]) * (gx - c[0]) + (a[0] - c[0]) * (gy - c[1])) / den
        l2 = 1 - l0 - l1
        m = (l0 >= -0.002) & (l1 >= -0.002) & (l2 >= -0.002)
        if not m.any():
            continue
        val = l0[..., None] * np.array(p[0]) + l1[..., None] * np.array(p[1]) + l2[..., None] * np.array(p[2])
        sub = (slice(lo[1], hi[1] + 1), slice(lo[0], hi[0] + 1))
        pos[sub][m] = val[m]
        fsm[sub][m] = s
        done[sub][m] = True
    return pos, fsm, done


def _dilate(img, done, steps=12):
    img, done = img.copy(), done.copy()
    for _ in range(steps):
        for shift, axis in ((1, 0), (-1, 0), (1, 1), (-1, 1)):
            take = ~done & np.roll(done, shift, axis)
            img[take] = np.roll(img, shift, axis)[take]
            done |= take
    return img, done


def _mix(img, colour, amount):
    return img + (np.array(colour) - img) * np.clip(amount, 0, 1)[..., None]


def _store(tex, img):
    L.save_png(tex + "_A", img)
    path = os.path.normcase(os.path.abspath(os.path.join(L.UNITY_TEX, tex + "_A.png")))
    for im in bpy.data.images:
        if im.name != tex + "_A" and os.path.normcase(os.path.abspath(bpy.path.abspath(im.filepath))) == path:
            im.reload()


def paint_head(body, name, brow=(0.09, 0.06, 0.05), brow_w=0.0042, lips=(0.62, 0.33, 0.30), lip_k=0.85,
               blush=0.22, stubble=0.0, scalp=None, age=0.0, lash=0.55):
    tris = []
    for f, s, uv in zip(body.faces, body.fs, body.uv):
        if sum(u.x for u in uv) / len(uv) >= 1.0:       # only the head tile
            continue
        for k in range(1, len(f) - 1):
            idx = (0, k, k + 1)
            tris.append(([uv[i] for i in idx], [body.co[f[i]] for i in idx], s))
    pos, fsm, done = _raster(HEAD_TEX, tris)
    x, y, z = pos[..., 0], pos[..., 1], pos[..., 2]
    ax = np.abs(x)
    skin = _srgb(SKIN_LINEAR)
    img = np.ones((HEAD_TEX, HEAD_TEX, 3)) * skin
    img *= (0.97 + 0.06 * L.fbm(HEAD_TEX, 14, 14, 4, 5))[..., None]
    front = np.clip((-0.045 - y) / 0.03, 0, 1) * done

    def spot(cx, cz, rx, rz):
        return np.exp(-(((ax - cx) / rx) ** 2 + ((z - cz) / rz) ** 2))

    img = _mix(img, (0.80, 0.36, 0.31), blush * spot(body.eye_x + 0.014, body.eye_z - 0.047, 0.024, 0.018) * front)
    img = _mix(img, (0.74, 0.38, 0.29), 0.20 * spot(0.0, body.nose.z, 0.018, 0.015) * front)
    img = _mix(img, (0.72, 0.37, 0.30), 0.18 * (fsm == FS_EARS))
    img = _mix(img, skin * np.array((0.84, 0.78, 0.78)), 0.45 * spot(body.eye_x, body.eye_z + 0.019, 0.030, 0.013) * front)

    if age > 0:
        for dz, half in ((0.062, 0.050), (0.074, 0.040)):
            line = np.exp(-((z - (body.eye_z + dz + 0.004 * np.cos(x * 70))) / 0.0016) ** 2) * (ax < half)
            img = _mix(img, skin * 0.68, age * line * front)
        for k in (-1, 0, 1):
            wr = np.exp(-((z - (body.eye_z - 0.004 + k * 0.011 + (ax - body.eye_x - 0.036) * k * 0.6)) / 0.0014) ** 2)
            img = _mix(img, skin * 0.70, age * wr * ((ax > body.eye_x + 0.034) & (ax < body.eye_x + 0.056)) * front)

    if stubble > 0:
        jaw = np.clip((body.mouth_z + 0.022 - z) / 0.012, 0, 1) * np.clip((z - body.chin + 0.012) / 0.012, 0, 1)
        grain = L.fbm(HEAD_TEX, 220, 220, 2, 9)
        img = _mix(img, (0.24, 0.18, 0.17), stubble * jaw * np.clip((-0.02 - y) / 0.04, 0, 1) * (0.6 + 0.8 * grain))

    # lips: soft heart shape around the mouth line, then the line itself
    half = 0.043 if body.sex == "male" else 0.040
    t = np.clip(ax / half, 0, 1)
    upper = 0.017 * (1 - t ** 2.2) * (1 - 0.28 * np.exp(-((ax / 0.007) ** 2)))
    lower = 0.021 * (1 - t ** 2.0)
    dz = z - body.mouth_z
    m = np.clip((upper - dz) / 0.0022, 0, 1) * np.clip((dz + lower) / 0.0022, 0, 1) * (ax < half)
    near = np.clip((body.mouth_y + 0.040 - y) / 0.01, 0, 1) * done
    shade = np.where(dz > 0, 0.86, 1.0)
    img = img + (np.array(lips) * shade[..., None] - img) * (lip_k * m * near)[..., None]
    smile = body.mouth_z + 0.0045 * (ax / half) ** 2
    img = _mix(img, (0.26, 0.09, 0.09), 0.85 * np.exp(-((z - smile) / 0.0013) ** 2) * (ax < half * 0.98) * near)

    # eyebrows
    u = np.clip((ax - (body.eye_x - 0.027)) / 0.058, 0, 1)
    arch = body.eye_z + 0.046 + 0.010 * np.sin(u * math.pi * 0.82) - 0.004 * u
    width = brow_w * (1.0 - 0.55 * u)
    inside = (ax > body.eye_x - 0.029) & (ax < body.eye_x + 0.031)
    hairs = 0.75 + 0.5 * L.fbm(HEAD_TEX, 260, 90, 2, 11)
    img = _mix(img, brow, np.clip(1.4 - np.abs(z - arch) / width, 0, 1) * inside * front * hairs)

    if body.sex == "female":    # eyelid crease and the soft fold beside the nose
        c = np.clip((ax - body.eye_x) / 0.026, -1, 1)
        crease = np.exp(-((z - (body.eye_z + 0.0165 - 0.006 * c ** 2)) / 0.0015) ** 2) * (np.abs(ax - body.eye_x) < 0.024)
        img = _mix(img, skin * 0.72, 0.55 * crease * front)
        fold = np.exp(-((ax - (0.021 + (body.nose.z - z) * 0.45)) / 0.0022) ** 2) \
               * ((z < body.nose.z) & (z > body.mouth_z - 0.004))
        img = _mix(img, skin * 0.80, 0.30 * fold * front + 0.9 * age * fold * front)
        # grown-up details: eye bags, deeper smile lines, hollow cheeks, mouth corner creases
        bag = np.exp(-((z - (body.eye_z - 0.024 + 0.004 * ((ax - body.eye_x) / 0.02) ** 2)) / 0.0020) ** 2) * (np.abs(ax - body.eye_x) < 0.022)
        img = _mix(img, skin * 0.74, 1.6 * age * bag * front)
        img = _mix(img, skin * np.array((0.90, 0.80, 0.78)), 1.8 * age * spot(body.eye_x + 0.020, body.eye_z - 0.058, 0.026, 0.016) * front)
        corner = np.exp(-((ax - (0.044 + (body.mouth_z - z) * 0.30)) / 0.0018) ** 2) * ((z < body.mouth_z + 0.004) & (z > body.mouth_z - 0.020))
        img = _mix(img, skin * 0.70, 2.2 * age * corner * front)

    lid = (fsm == FS_LIDRIM) & done
    upper_lid = np.clip((z - (body.eye_z + 0.004)) / 0.008, 0, 1)
    img = _mix(img, (0.10, 0.05, 0.04), lash * upper_lid * lid + 0.18 * lid)

    if scalp is not None:       # hair colour under the hair mesh, so thin spots never show skin
        angles, heights = hairline_table(body)
        line = np.interp(np.abs(np.arctan2(x, -(y + 0.01))), angles, heights)
        cover = np.clip((z - line + 0.002) / 0.008, 0, 1) * np.isin(fsm, [FS_SCALP, FS_NECK, FS_JAW])
        img = _mix(img, scalp, 0.92 * cover)

    # flat body tone below the neck, so the texture border never shows
    blend = np.clip((z - (body.neck + 0.005)) / 0.05, 0, 1)
    img = skin + (img - skin) * blend[..., None]
    img, filled = _dilate(img, done)
    img[~filled] = skin
    _store(name, img)


def paint_eyes(body):
    tris = []
    for eye in body.eyes:
        c = eye["center"]
        for f, uv in zip(eye["faces"], eye["uv"]):
            for k in range(1, len(f) - 1):
                idx = (0, k, k + 1)
                tris.append(([(uv[i].x - EYE_UV_TILE, uv[i].y) for i in idx],
                             [(eye["co"][f[i]] - c).normalized() for i in idx], 1))
    size = 512
    pos, _, done = _raster(size, tris)
    n = pos / np.maximum(np.linalg.norm(pos, axis=2, keepdims=True), 1e-6)
    ang = np.degrees(np.arccos(np.clip(-n[..., 1], -1, 1)))
    img = np.ones((size, size, 3)) * np.array((0.92, 0.90, 0.87))
    img = _mix(img, (0.78, 0.62, 0.58), np.clip((ang - 40) / 40, 0, 1) * 0.5)
    tone = np.array((0.28, 0.14, 0.06)) + np.clip(0.2 - n[..., 2], 0, 0.6)[..., None] * np.array((0.30, 0.19, 0.07))
    tone = tone * (1 - 0.6 * np.clip((ang - 21) / 5, 0, 1))[..., None]
    img = img + (tone - img) * np.clip((27.5 - ang) / 1.5, 0, 1)[..., None]
    img = _mix(img, (0.02, 0.012, 0.01), np.clip((12.0 - ang) / 1.5, 0, 1))
    light = np.array((-0.20, -0.95, 0.24))
    light /= np.linalg.norm(light)
    glint = np.degrees(np.arccos(np.clip(n @ light, -1, 1)))
    img = _mix(img, (1, 1, 1), np.clip((6.5 - glint) / 2.0, 0, 1))
    img, filled = _dilate(img, done, 6)
    img[~filled] = (0.9, 0.88, 0.86)
    _store("T_EyeNpc", img)


# ================================================================ OUTFITS
def _shirt_details(body, shirt, button, z_top, z_bot, count=4):
    """Button strip down the front."""
    tree = tree_of(shirt)
    part = Part(body)
    placket = [body.front(0.0, z_top + (z_bot - z_top) * k / 20, 0.002, tree) for k in range(21)]
    part.tube(placket, 0.0045, shirt.F[0][1], sides=4, flat=0.35)
    for k in range(count):
        z = z_top - 0.035 - (z_top - z_bot - 0.07) * k / max(1, count - 1)
        part.ellipsoid(body.front(0.0, z, 0.007, tree), 0.0065, 0.004, 0.0065, button, seg=8, rings=4)
    return part


def _collar(body, mat, z):
    """Fold-down collar: two pointed flaps on the chest."""
    part = Part(body)
    for s in (1, -1):
        inner = [body.front(s * x, z + dz, 0.016) for x, dz in ((0.006, -0.030), (0.030, -0.016), (0.052, 0.004))]
        outer = [body.front(s * x, z + dz, 0.019) for x, dz in ((0.018, -0.064), (0.052, -0.050), (0.070, -0.012))]
        rows = [inner, outer] if s > 0 else [outer, inner]
        part.grid(rows, mat)
        part.tube(rows[0] + rows[1][::-1], 0.0035, mat, closed=True, sides=4)
    return part


def _sling(body, shirt, mat):
    """Diagonal strap from the right shoulder to the left hip, all the way round."""
    part = Part(body)
    tree = tree_of(shirt)
    z_hi, z_lo = body.neck - 0.005, body.waist + 0.01
    count = 72
    pts = []
    for k in range(count):
        a = 2 * math.pi * k / count
        d = Vector((math.sin(a), -math.cos(a), 0))
        z = (z_hi + z_lo) / 2 + (z_hi - z_lo) / 2 * math.sin(a)
        c = Vector((0, 0.0, z))
        hit = tree.ray_cast(c, d, 0.6)
        pts.append((hit[0] if hit[0] else c + d * 0.15) + d * 0.007)
    part.tube(pts, 0.015, mat, closed=True, sides=6, flat=0.25, weights=[(0.0, 0.0)] * count)
    return part


def _wrist_watch(body, mat):
    part = Part(body)
    c = body.W.lerp(body.E, 0.10)
    d = (body.W - body.E).normalized()
    e1 = d.orthogonal().normalized()
    e2 = d.cross(e1)
    ring = []
    for k in range(20):
        a = 2 * math.pi * k / 20
        out = e1 * math.cos(a) + e2 * math.sin(a)
        hit = body.bvh.ray_cast(c + out * 0.09, -out, 0.09)
        ring.append((hit[0] if hit[0] else c + out * 0.025) + out * 0.004)
    part.tube(ring, 0.0065, mat, closed=True, sides=6, flat=0.5, weights=[(1.0, 1.0)] * 20)
    return part


def _apron(body, rows, waist):
    """Apron over the long kain: narrow at the waist, wider and rounded below, with a pocket and a side bow."""
    part = Part(body)
    n = len(rows[0])
    zs = [sum(p.z for p in r) / len(r) for r in rows]

    def at(z, col, d):
        """Point on the kain at height z and fractional column (0 = front), pushed outwards."""
        i = next((i for i in range(len(rows) - 1) if zs[i + 1] <= z), len(rows) - 2)
        t = min(1.0, max(0.0, (zs[i] - z) / max(1e-6, zs[i] - zs[i + 1])))
        a = int(math.floor(col))
        f = col - a
        p0 = rows[i][a % n].lerp(rows[i][(a + 1) % n], f)
        p1 = rows[i + 1][a % n].lerp(rows[i + 1][(a + 1) % n], f)
        p = p0.lerp(p1, t)
        p.z = z
        return p + Vector((p.x, p.y, 0)).normalized() * d

    z_top, z_end = waist - 0.004, body.knee - 0.045
    levels, cols = 14, 18
    grid = []
    for i in range(levels + 1):
        v = i / levels
        half = 5.4 + 3.4 * smoothstep(0.0, 0.8, v)
        row = []
        for j in range(cols + 1):
            u = j / cols * 2 - 1
            z = z_top + (z_end - z_top) * v + 0.060 * smoothstep(0.55, 1.0, abs(u)) * smoothstep(0.6, 1.0, v) * abs(u)
            d = 0.015 + 0.006 * v + 0.005 * v * math.sin(u * 9.0 + v * 2.5)
            row.append(at(z, u * half, d))
        grid.append(row)
    part.grid(grid, "M_ClothWhite", w=(0.0, 0.0))
    edge = grid[0] + [r[-1] for r in grid[1:]] + grid[-1][::-1][1:] + [r[0] for r in grid[::-1][1:-1]]
    part.tube(edge, 0.0042, "M_ClothWhite", closed=True, sides=5, weights=[(0, 0)] * len(edge))
    stripe = grid[-2][1:-1]
    part.tube([p + Vector((p.x, p.y, 0)).normalized() * 0.003 for p in stripe], 0.004, "M_Blouse", sides=4, flat=0.4,
              weights=[(0, 0)] * len(stripe))
    mid = levels // 2
    pocket = [[p + Vector((p.x, p.y, 0)).normalized() * 0.007 for p in grid[i][5:14]] for i in (mid - 1, mid, mid + 2)]
    part.grid(pocket, "M_ClothWhite", w=(0.0, 0.0))
    part.tube(pocket[0], 0.0035, "M_Blouse", sides=4, weights=[(0, 0)] * 9)
    rim = [r[0] for r in pocket] + pocket[-1] + [r[-1] for r in pocket[::-1]]
    part.tube(rim, 0.0022, "M_ClothWhite", sides=4, weights=[(0, 0)] * len(rim))
    # bow on one hip, two loops and two tails
    knot = at(waist + 0.010, 9.5, 0.034)
    out = Vector((knot.x, knot.y, 0)).normalized()
    side = out.cross(Vector((0, 0, 1))).normalized()
    for sgn in (1, -1):
        loop = [knot + side * sgn * 0.040 * math.sin(math.pi * k / 10) + Vector((0, 0, 0.016 * math.sin(2 * math.pi * k / 10)))
                for k in range(11)]
        part.tube(loop, 0.0052, "M_ClothWhite", closed=True, sides=5, flat=0.45, weights=[(0, 0)] * 11)
        tail = [knot + side * sgn * (0.006 + 0.030 * k / 5) + out * 0.004 + Vector((0, 0, -0.105 * k / 5)) for k in range(6)]
        part.tube(tail, 0.0060, "M_ClothWhite", sides=5, flat=0.3, weights=[(0, 0)] * 6)
    part.ellipsoid(knot + out * 0.006, 0.011, 0.011, 0.010, "M_ClothWhite", seg=8, rings=5)
    return part


def _epaulettes(body, hood):
    parts = []
    tree = tree_of(hood)
    for s in (1, -1):
        part = Part(body)
        rows = []
        for k in range(7):
            x = s * (0.10 + 0.065 * k / 6)
            row = []
            for y in (0.026, 0.0, -0.026):
                hit = tree.ray_cast(Vector((x, y, body.neck + 0.05)), Vector((0, 0, -1)))
                row.append((hit[0] if hit[0] else Vector((x, y, body.neck - 0.04))) + Vector((0, 0, 0.007)))
            rows.append(row)
        if s < 0:
            rows = [r[::-1] for r in rows]
        part.grid(rows, "M_ClothDark", w=(0.0, 0.0))
        part.tube([r[1] + Vector((0, 0, 0.003)) for r in rows[1:6]], 0.006, "M_PaintYellow", sides=5, flat=0.5,
                  weights=[(0, 0)] * 5)
        edge = [r[0] for r in rows] + [r[2] for r in rows[::-1]]
        part.tube(edge, 0.0035, "M_ClothDark", closed=True, sides=4, weights=[(0, 0)] * len(edge))
        parts.append(part)
    return parts


def outfit(kind, body):
    """Returns (body parts, head parts, what the clothes hide)."""
    B, H = [], []
    up, arm = body.up_len, body.arm_len
    neck, waist = body.neck, body.waist
    if kind == "raka":
        hem, col, sleeve = waist - 0.075, neck + 0.045, up * 0.72
        bottom, top = body.knee - 0.015, waist + 0.005
        shirt = garment(body, "M_ClothTeal", hem=hem, neck=col, sleeve=sleeve, off=0.016,
                        sleeve_r=(0.064, 0.052, 0.042))
        pants = garment(body, "M_ClothKhaki", bottom=bottom, top=top, off=0.006, leg_r=(0.088, 0.068, 0.066))
        B += [shirt, pants, band(body, "M_Leather", waist - 0.005, waist + 0.022, 0.026), _sling(body, shirt, "M_Leather"),
              sandals(body)]
        paint_head(body, "T_HeadRaka", lips=(0.62, 0.34, 0.29), lip_k=0.6, blush=0.20, scalp=(0.10, 0.07, 0.05))
        H += [hair(body, "M_Hair", thick=0.009, noise=0.004, top_volume=0.012),
              locks(body, "M_Hair", [
                  [(-0.25, 0.150), (0.15, 0.112), (0.55, 0.082)], [(-0.45, 0.145), (-0.10, 0.110), (0.20, 0.084)],
                  [(-0.10, 0.160), (0.35, 0.122), (0.80, 0.074)], [(-0.70, 0.135), (-0.55, 0.102), (-0.62, 0.066)],
                  [(0.75, 0.130), (0.95, 0.090), (1.05, 0.042)], [(-0.95, 0.125), (-1.05, 0.080), (-1.10, 0.032)],
                  [(0.30, 0.140), (0.60, 0.104), (0.64, 0.074)]], r0=0.013),
              caping(body)]
        hide = dict(shirt=(hem, col, sleeve), pants=(bottom, top), feet=False)
    elif kind == "sabar":
        hem, col, sleeve = waist - 0.075, neck + 0.052, arm - 0.02
        shirt = garment(body, "M_Batik", hem=hem, neck=col, sleeve=sleeve, off=0.013, sleeve_r=(0.060, 0.052, 0.040))
        sarung, _ = skirt(body, "M_Plaid", waist + 0.015, body.ankle + 0.065, off=0.024, folds=0.018)
        B += [sarung, shirt, band(body, "M_Plaid", waist - 0.012, waist + 0.026, 0.032),
              _shirt_details(body, shirt, "M_PlasticWhite", neck + 0.0, waist + 0.025, 4), sandals(body)]
        paint_head(body, "T_HeadSabar", brow=(0.80, 0.78, 0.74), brow_w=0.0052, lips=(0.56, 0.30, 0.28), lip_k=0.7,
                   blush=0.12, age=0.75, scalp=(0.70, 0.68, 0.64), lash=0.3)
        H += [hair(body, "M_HairWhite", thick=0.006, noise=0.003, top_volume=0.0), beard(body, "M_HairWhite"),
              moustache(body, "M_HairWhite", droop=0.016, r=0.0095), peci(body, "M_ClothWhite", tilt=8)]
        hide = dict(shirt=(hem, col, sleeve), pants=(body.ankle + 0.10, waist + 0.01), feet=False)
    elif kind == "darma":
        hem, col, sleeve = waist - 0.10, neck + 0.040, up * 0.80
        bottom, top = body.ankle + 0.015, waist - 0.005
        shirt = garment(body, "M_BatikRed", hem=hem, neck=col, sleeve=sleeve, off=0.017,
                        sleeve_r=(0.066, 0.056, 0.044))
        pants = garment(body, "M_ClothDark", bottom=bottom, top=top, off=0.006, leg_r=(0.094, 0.074, 0.064))
        B += [pants, shirt, _collar(body, "M_BatikRed", col),
              _shirt_details(body, shirt, "M_PaintYellow", neck - 0.03, waist - 0.075, 4), shoes(body, "M_Leather"),
              _wrist_watch(body, "M_PaintYellow")]
        paint_head(body, "T_HeadDarma", brow_w=0.0058, lips=(0.52, 0.26, 0.25), lip_k=0.75, blush=0.18,
                   stubble=0.45, age=0.35, scalp=(0.08, 0.06, 0.05), lash=0.35)
        H += [hair(body, "M_Hair", thick=0.007, noise=0.003, top_volume=0.0),
              moustache(body, "M_Hair", droop=0.006, r=0.0105), peci(body, "M_Black", trim="M_PaintYellow", tilt=6)]
        hide = dict(shirt=(hem, col, sleeve), pants=(bottom, top), feet=True)
    elif kind == "larasati":
        hem, col, sleeve = waist - 0.125, neck + 0.050, arm - 0.012
        bottom, top = body.ankle + 0.02, waist - 0.01
        shirt = garment(body, "M_Uniform", hem=hem, neck=col, sleeve=sleeve, off=0.018,
                        sleeve_r=(0.052, 0.046, 0.034))
        pants = garment(body, "M_Black", bottom=bottom, top=top, off=0.008, leg_r=(0.090, 0.072, 0.068))
        tree = tree_of(shirt)
        belt = band(body, "M_Black", waist - 0.012, waist + 0.024, 0.028)
        buckle = surface_patch(body, tree_of(belt), "M_PaintYellow", -0.022, 0.022, waist - 0.008, waist + 0.020, 0.006)
        B += [pants, shirt, belt, buckle,
              _shirt_details(body, shirt, "M_PaintYellow", neck - 0.09, waist + 0.03, 3), shoes(body, "M_Black")]
        chest = neck - 0.115
        for s in (1, -1):
            B.append(surface_patch(body, tree, "M_ClothDark", s * 0.058 - 0.028, s * 0.058 + 0.028,
                                   chest - 0.070, chest - 0.050, 0.006))
        paint_head(body, "T_HeadLarasati", brow_w=0.0046, lips=(0.62, 0.32, 0.30), lip_k=0.55, blush=0.12, lash=0.55, age=0.30)
        hood = hijab(body, "M_Uniform", cap="M_Black")
        htree = tree_of(hood)
        H += [hood] + _epaulettes(body, hood)
        H.append(surface_patch(body, htree, "M_PlasticWhite", -0.085, -0.030, chest - 0.035, chest - 0.018, 0.006))
        H.append(surface_patch(body, htree, "M_PaintYellow", 0.036, 0.072, chest - 0.040, chest - 0.008, 0.007))
        hide = dict(shirt=(hem, col, sleeve), pants=(bottom, top), feet=True, drape=(shirt, hood))
    else:       # sari
        hem, col, sleeve = waist - 0.06, neck + 0.050, arm - 0.012
        shirt = garment(body, "M_Blouse", hem=hem, neck=col, sleeve=sleeve, off=0.012, sleeve_r=(0.047, 0.043, 0.032))
        kain, rows = skirt(body, "M_Batik", waist + 0.012, body.ankle + 0.015, off=0.022, flare=0.05, folds=0.028)
        B += [kain, shirt, _apron(body, rows, waist), band(body, "M_ClothWhite", waist - 0.006, waist + 0.026, 0.032),
              sandals(body)]
        paint_head(body, "T_HeadSari", brow_w=0.0042, lips=(0.68, 0.31, 0.30), lip_k=0.62, blush=0.14, lash=0.6, age=0.26)
        hood = hijab(body, "M_Hijab", cap="M_ClothWhite", pin="M_PaintYellow")
        H.append(hood)
        hide = dict(shirt=(hem, col, sleeve), pants=(body.ankle + 0.05, waist), feet=False, drape=(shirt, hood))
    return B, H, hide


# ================================================================ ASSEMBLY
def _skin_parts(body, kind, hide, split):
    hooded = kind in ("larasati", "sari")         # ears stay under the hijab
    """Visible skin (faces under the clothes are dropped), split into body and head. Head UVs use the painted map."""
    mat_head = "M_Head" + kind.capitalize()
    parts = {False: Part(body), True: Part(body)}
    index = {False: {}, True: {}}
    hem, neck, sleeve = hide["shirt"]
    lo, hi = hide["pants"]
    collar = Vector((0, -0.03, neck))
    for k, f in enumerate(body.faces):
        c = sum((body.co[i] for i in f), Vector()) / len(f)
        s = body.fs[k]
        if (hide["feet"] and s in FS_FEET) or (hooded and s == FS_EARS):
            continue
        if body.is_arm[k]:
            if s not in FS_HANDS and body.arm_t(c) < sleeve - 0.05:
                continue
        else:
            if hem + 0.035 < c.z and (c - collar).dot(COLLAR_SLOPE) < -0.045 and s not in (FS_THIGH, FS_SHIN):
                continue
            if lo + 0.035 < c.z < hi - 0.02:
                continue
        is_head = c.z > split
        part = parts[is_head]
        ids = []
        for i in f:
            if i not in index[is_head]:
                index[is_head][i] = part.v(body.co[i], (body.armw[i], body.forew[i]))
            ids.append(index[is_head][i])
        uv = body.uv[k]
        if sum(u.x for u in uv) / len(uv) < 1.0:
            part.face(ids, mat_head, [(u.x, u.y) for u in uv])
        else:
            part.face(ids, "M_Skin")
    return parts[False], parts[True]


def _eye_parts(body):
    part = Part(body)
    for eye in body.eyes:
        base = [part.v(p, (0.0, 0.0)) for p in eye["co"]]
        for f, uv in zip(eye["faces"], eye["uv"]):
            part.face([base[i] for i in f], "M_EyeNpc", [(u.x - EYE_UV_TILE, u.y) for u in uv])
    return part


def posed(body, sp):
    """Rest pose -> standing at ease: weight on one leg (hips shifted, free knee forward and foot turned out),
    shoulders counter-tilted, elbows bent unequally, head turned and tilted."""
    k, lift = sp["scale"], 0.024
    yaw, roll = math.radians(sp["yaw"]), math.radians(sp["roll"])
    lower = math.radians(11.5)
    hip = sp["hip"]                         # +1: weight on the +x leg, -1: on the -x leg
    bends = [math.radians(a) for a in sp["elbows"]]
    S, E = body.S, body.E
    pivot = Vector((0, 0.01, body.neck))
    z_hip, z_knee, z_ankle = body.crotch + 0.06, body.knee, body.ankle
    waist_c = Vector((0, 0.0, body.waist))

    def stance(p, armw):
        z = p.z
        if armw < 0.5 and z < body.waist:
            free = smoothstep(0.0, 0.07, -hip * p.x) * smoothstep(z_hip, z_hip - 0.14, z)
            if free > 0:
                p.y -= 0.048 * free * math.exp(-((z - z_knee) / 0.17) ** 2)             # knee forward
                turn = smoothstep(z_ankle + 0.10, z_ankle + 0.01, z) * free
                if turn > 0:                                                            # toes out
                    c = Vector((-hip * 0.11, 0.0, z))
                    p = c + Matrix.Rotation(math.radians(-18) * hip * turn, 3, 'Z') @ (p - c)
                    p.x -= hip * 0.014 * turn
        p.x += hip * 0.034 * smoothstep(z_ankle, z_hip, z)                              # hips over the standing leg
        upper = max(smoothstep(body.waist - 0.02, body.waist + 0.22, z), armw)
        if upper > 0:                                                                   # spine leans back over the feet
            p = waist_c + Matrix.Rotation(math.radians(-3.8) * hip * upper, 3, 'Y') @ (p - waist_c)
        return p

    def xform(p, w):
        p = p.copy()
        armw, forew = w
        if armw > 0:
            s = 1 if p.x >= 0 else -1
            if forew > 0:
                c = Vector((E.x * s, E.y, E.z))
                p = c + Matrix.Rotation(-bends[0 if s > 0 else 1] * forew, 3, 'X') @ (p - c)
            c = Vector((S.x * s, S.y, S.z))
            p = c + Matrix.Rotation(s * lower * armw, 3, 'Y') @ (p - c)
            swing = math.radians(5.0) * (1 if s == hip else -1)            # one arm a little ahead, one behind
            p = c + Matrix.Rotation(-swing * armw ** 4, 3, 'X') @ (p - c)   # shoulders stay under the hijab
        elif p.z > body.neck + 0.03:
            h = smoothstep(body.neck + 0.03, body.chin + 0.03, p.z)
            p = pivot + Matrix.Rotation(yaw * h, 3, 'Z') @ Matrix.Rotation(roll * h, 3, 'Y') @ (p - pivot)
        p = stance(p, armw)
        return Vector((p.x * k, p.y * k, p.z * k + lift))

    return xform


def _clear_drape(body, shirt, hood, xform, gap=0.007):
    """The shoulders move when posed and the drape does not: push drape points out of the posed shirt."""
    tree = BVHTree.FromPolygons([xform(p, w) for p, w in zip(shirt.V, shirt.W)], [f for f, _, _ in shirt.F])
    limit = xform(Vector((0, 0, body.neck + 0.040)), (0.0, 0.0)).z
    for i, (p, w) in enumerate(zip(hood.V, hood.W)):
        q = xform(p, w)
        if q.z > limit:
            continue
        hit, n, _, d = tree.find_nearest(q)
        if d < 0.035 and (q - hit).dot(n) < gap:
            hood.V[i] = p + (hit + n * gap - q)


def asset_person(col, kind):
    sp = SPEC[kind]
    body = Body(sp["sex"])
    body.finalize(sp["belly"])
    paint_eyes(body)
    B, H, hide = outfit(kind, body)
    for name, (tex, tint, met, sm, _, emi) in MATS.items():      # pick up the freshly painted maps
        L.make_material(name, tex, tint, met, sm, emi)
    split = body.neck + 0.035
    skin_body, skin_head = _skin_parts(body, kind, hide, split)
    B.insert(0, skin_body)
    H = [skin_head, _eye_parts(body)] + H
    xform = posed(body, sp)
    if "drape" in hide:
        _clear_drape(body, *hide["drape"], xform)
    for name, parts, origin in ((sp["pre"] + "_Body", B, None),
                                (sp["pre"] + "_Head", H, True)):
        builder = Builder(name)
        for part in parts:
            part.put(builder, xform)
        if origin:                          # the neck moved with the stance
            origin = tuple(xform(Vector((0, 0.0, split)), (0.0, 0.0)))
        builder.finish(col, origin=origin)
    return sp["file"]


# ================================================================ LOW-POLY FISHERMEN FOR THE BACKGROUND BOATS
def _decimated(verts, faces, tris_wanted):
    """faces: (indices, material name, uvs or None). Returns the same structure after collapse decimation."""
    names = sorted({m for _, m, _ in faces})
    me = bpy.data.meshes.new("_fisher_tmp")
    me.from_pydata([tuple(v) for v in verts], [], [f for f, _, _ in faces])
    for n in names:
        me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
    layer = me.uv_layers.new(name="UVMap")
    flag = me.attributes.new("has_uv", 'INT', 'FACE')
    for poly, (_, mat, uv) in zip(me.polygons, faces):
        poly.material_index = names.index(mat)
        flag.data[poly.index].value = 1 if uv else 0
        if uv:
            for li, c in zip(poly.loop_indices, uv):
                layer.data[li].uv = c
    ob = bpy.data.objects.new("_fisher_tmp", me)
    bpy.context.scene.collection.objects.link(ob)
    mod = ob.modifiers.new("d", 'DECIMATE')
    total = sum(len(f) - 2 for f, _, _ in faces)
    mod.ratio = min(1.0, tris_wanted / total)
    deps = bpy.context.evaluated_depsgraph_get()
    out = bpy.data.meshes.new_from_object(ob.evaluated_get(deps))
    uv_out = out.uv_layers.active
    flag_out = out.attributes.get("has_uv")
    v2 = [v.co.copy() for v in out.vertices]
    f2 = []
    for poly in out.polygons:
        has = flag_out and flag_out.data[poly.index].value
        uv = [tuple(uv_out.data[li].uv) for li in poly.loop_indices] if has else None
        f2.append((list(poly.vertices), names[poly.material_index], uv))
    bpy.data.objects.remove(ob, do_unlink=True)
    for m in (me, out):
        bpy.data.meshes.remove(m)
    return v2, f2


def fisher(b, M, shirt, pants="M_ClothNavy", sitting=True, hands=None, scale=0.82, tris=2400):
    """A seated or standing fisherman with a caping, made from the same body as the story NPCs.
    M places the figure (faces -Y); hands = point both hands reach for, in the figure's own space."""
    body = Body("male")
    body.finalize(0.0)
    S, E, W = body.S, body.E, body.W
    hip_z = body.crotch + 0.07
    shift = Vector((0, 0, (0.09 / scale - hip_z) if sitting else 0.0))
    target = (Vector(hands) if hands is not None else Vector((0.0, -0.30, 0.34 if sitting else 0.78))) / scale - shift
    if hands is None:
        target.x = 0.0
    arms = {}
    for s in (1, -1):
        sh, el, wr = (Vector((q.x * s, q.y, q.z)) for q in (S, E, W))
        goal = target + Vector((s * 0.06, 0, 0))
        a, c = (el - sh).length, (wr - el).length + 0.06
        d = goal - sh
        dist = max(abs(a - c) + 0.01, min(a + c - 0.01, d.length))
        axis = d.normalized()
        pole = Vector((s * 1.0, 0.25, -0.8))
        pole = (pole - axis * pole.dot(axis)).normalized()
        cos_a = max(-1.0, min(1.0, (a * a + dist * dist - c * c) / (2 * a * dist)))
        elbow = sh + axis * a * cos_a + pole * a * math.sqrt(max(0.0, 1 - cos_a * cos_a))
        upper = (el - sh).rotation_difference(elbow - sh)
        fore = (wr - el).rotation_difference(upper.inverted() @ (sh + axis * dist - elbow))
        arms[s] = (sh, el, upper, fore)

    def pose(p, armw, forew):
        s = 1 if p.x >= 0 else -1
        if armw > 0:
            sh, el, upper, fore = arms[s]
            if forew > 0:
                p = el + Quaternion().slerp(fore, forew) @ (p - el)
            p = sh + Quaternion().slerp(upper, armw) @ (p - sh)
        elif sitting and p.z < hip_z + 0.10:
            hip = Vector((p.x, 0.0, hip_z))
            knee = Vector((p.x, 0.0, body.knee))
            flex = smoothstep(hip_z + 0.10, hip_z - 0.10, p.z)
            bent = hip + Matrix.Rotation(math.radians(-86) * flex, 3, 'X') @ (p - hip)
            shin = smoothstep(body.knee + 0.07, body.knee - 0.07, p.z)
            if shin > 0:
                knee_now = hip + Matrix.Rotation(math.radians(-86), 3, 'X') @ (knee - hip)
                down = knee_now + Matrix.Rotation(math.radians(4), 3, 'X') @ (p - knee)
                bent = bent.lerp(down, shin)
            p = bent
        return (p + shift) * scale

    normals = [Vector() for _ in body.co]
    for f in body.faces:
        n = (body.co[f[1]] - body.co[f[0]]).cross(body.co[f[-1]] - body.co[f[0]])
        for i in f:
            normals[i] += n
    kinds = []
    collar = body.neck + 0.01
    for k, f in enumerate(body.faces):
        c = sum((body.co[i] for i in f), Vector()) / len(f)
        fs = body.fs[k]
        if fs in FS_HANDS or fs in FS_FEET or fs in (FS_SCALP, FS_EARS, FS_NOSE, FS_JAW, FS_NECK, 27, 28, 37, 47, 48, 49):
            kinds.append(None)
        elif body.is_arm[k]:
            kinds.append(shirt if body.arm_t(c) < body.up_len * 0.8 else None)
        elif body.waist - 0.03 < c.z < collar:
            kinds.append(shirt)
        elif body.knee - 0.04 < c.z <= body.waist - 0.03:
            kinds.append(pants)
        else:
            kinds.append(None)
    cloth = [0.0] * len(body.co)
    count = [0] * len(body.co)
    for f, kind in zip(body.faces, kinds):
        for i in f:
            count[i] += 1
            cloth[i] += 1.0 if kind else 0.0
    verts = []
    for i, p in enumerate(body.co):
        lift = 0.014 * cloth[i] / max(1, count[i])
        q = p + normals[i].normalized() * lift if normals[i].length > 0 else p.copy()
        verts.append(pose(q.copy(), body.armw[i], body.forew[i]))
    faces = []
    for k, f in enumerate(body.faces):
        if body.fs[k] in (47, 48, 49):          # inside of the mouth
            continue
        kind = kinds[k]
        uv = body.uv[k]
        head = sum(body.co[i].z for i in f) / len(f) > body.neck + 0.035
        if kind:
            faces.append((list(f), kind, None))
        elif head and sum(u.x for u in uv) / len(uv) < 1.0:
            faces.append((list(f), "M_HeadRaka", [(u.x, u.y) for u in uv]))
        else:
            faces.append((list(f), "M_Skin", None))
    v2, f2 = _decimated(verts, faces, tris)
    part = Part(body)
    part.V = v2
    part.W = [(0.0, 0.0)] * len(v2)
    part.F = f2
    part.put(b, lambda p, w: M @ p)
    for eye in body.eyes:
        c = (eye["center"] + shift) * scale
        r = max((v - eye["center"]).length for v in eye["co"]) * scale
        b.sphere(r * 0.94, "M_PlasticWhite", loc=M @ c, seg=8, rings=5)
        b.sphere(r * 0.46, "M_Eye", loc=M @ (c + Vector((0, -r * 0.76, 0))), seg=7, rings=4)
    brim = (Vector((0, 0.005, body.eye_z + 0.060)) + shift) * scale
    b.lathe([(0.0, 0.01), (0.25, 0.0), (0.24, 0.012), (0.035, 0.125), (0.0, 0.135)], "M_Straw", seg=16,
            M=M @ Matrix.Translation(brim))


ASSETS = {"npc_" + k: (lambda c, k=k: asset_person(c, k)) for k in SPEC}
