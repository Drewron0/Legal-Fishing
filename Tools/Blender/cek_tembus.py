"""
Legal Fishing - does a gesture clip push the hands or arms of an NPC through the body?

  blender -b Blender/Characters_NPC.blend --python Tools/Blender/cek_tembus.py [-- klip ...]

Plays every clip on every character, frame by frame, and lists the frames where a forearm or hand cuts into the
trunk, the head or the other arm more than it already does when standing still. Run it after editing a clip.
Checking only reads: the file is not saved, exit code 1 when something goes through.
"""
import functools
import sys
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

KINDS = ("raka", "sabar", "larasati", "darma", "sari")
PRE = {"raka": "NPCRaka", "sabar": "NPCSabar", "larasati": "NPCLarasati", "darma": "NPCDarma", "sari": "NPCSari"}
CLIPS = ("diam", "bicara1", "bicara2", "tunjuk", "sodorkan", "serahkan", "silang", "angguk", "geleng", "cemas", "lambai")
TRUNK = ("Root", "Spine", "Chest", "Neck", "Head")
PARTS = ("armL", "armR", "head", "chest", "trunk")
ARMS = ("armL", "armR")
print = functools.partial(print, flush=True)   # a long run shows how far it is
ALLOWED = 0.006          # metres a limb may sink into cloth before it counts
LEAN = 0.012             # the same for one forearm resting on the other (crossed arms, clasped hands)


def allowed(pair):
    return LEAN if pair == ("armL", "armR") else ALLOWED


def action_for(clip, kind):
    return bpy.data.actions.get(f"{clip}.{kind}") or bpy.data.actions.get(clip)


def play(rig, action, frame):
    rig.animation_data_create()
    rig.animation_data.action = action
    if rig.animation_data.action_slot is None and action.slots:
        rig.animation_data.action_slot = action.slots[0]
    bpy.context.scene.frame_set(frame)


class Body:
    """The two meshes of one character, with their triangles sorted by the part that moves them."""

    def __init__(self, kind):
        self.rig = bpy.data.objects[PRE[kind] + "_Rig"]
        self.meshes = [bpy.data.objects[PRE[kind] + s] for s in ("_Body", "_Head")]
        self.parts = []          # per mesh: {part: [triangle vertex indices]}
        for ob in self.meshes:
            names = [g.name for g in ob.vertex_groups]
            share = []
            for v in ob.data.vertices:
                w = {}
                for g in v.groups:
                    w[names[g.group]] = g.weight
                share.append({
                    "armL": w.get("LowerArm.L", 0) + w.get("Hand.L", 0),
                    "armR": w.get("LowerArm.R", 0) + w.get("Hand.R", 0),
                    "head": w.get("Head", 0),
                    "trunk": sum(w.get(b, 0) for b in TRUNK),
                })
            ob.data.calc_loop_triangles()
            tris = {"armL": [], "armR": [], "head": [], "chest": [], "trunk": []}
            for t in ob.data.loop_triangles:
                s = [share[i] for i in t.vertices]
                idx = tuple(t.vertices)
                if min(x["armL"] for x in s) > 0.6:
                    tris["armL"].append(idx)
                elif min(x["armR"] for x in s) > 0.6:
                    tris["armR"].append(idx)
                elif min(x["trunk"] for x in s) > 0.9:
                    tris["trunk"].append(idx)
                    if min(x["head"] for x in s) > 0.9:
                        tris["head"].append(idx)
                    elif max(x["head"] for x in s) < 0.05:
                        tris["chest"].append(idx)
            self.parts.append(tris)

        # worked out once: which vertices of which mesh make up each part, and its triangles in those numbers
        self.pick, self.faces = {}, {}
        for part in PARTS:
            picks, faces, count = [], [], 0
            for tris in self.parts:
                used = sorted({i for t in tris[part] for i in t})
                remap = {i: count + n for n, i in enumerate(used)}
                faces.extend(tuple(remap[i] for i in t) for t in tris[part])
                picks.append(np.array(used, dtype=np.int64))
                count += len(used)
            self.pick[part], self.faces[part] = picks, faces

    def geometry(self, parts=PARTS):
        """{part: (vertices, triangles)} of the pose on screen, both meshes joined."""
        dg = bpy.context.evaluated_depsgraph_get()
        coords = []
        for ob in self.meshes:
            ev = ob.evaluated_get(dg)
            me = ev.to_mesh()
            flat = np.empty(len(me.vertices) * 3, dtype=np.float32)
            me.vertices.foreach_get("co", flat)
            world = np.array(ev.matrix_world, dtype=np.float32)
            coords.append(flat.reshape(-1, 3) @ world[:3, :3].T + world[:3, 3])
            ev.to_mesh_clear()
        return {part: ([Vector(v) for v in np.concatenate([c[i] for c, i in zip(coords, self.pick[part])]).tolist()],
                       self.faces[part]) for part in parts}


PAIRS = (("armL", "trunk"), ("armR", "trunk"), ("armL", "armR"), ("head", "chest"))


def trees_of(geo):
    return {k: BVHTree.FromPolygons(v, f) if f else None for k, (v, f) in geo.items()}


def depths(geo, total=None, still=None):
    """{pair: deepest metres one part sits inside the other}; <total> gets the sum over all sunken points,
    <still> is (geometry, trees) of parts that did not move since the last time."""
    trees = trees_of(geo)
    if still:
        geo = {**still[0], **geo}
        trees = {**still[1], **trees}
    out = {}
    for a, b in PAIRS:
        worst = 0.0
        if trees.get(a) and trees.get(b):
            hits = trees[a].overlap(trees[b])
            verts, faces = geo[a]
            for i in {i for h in hits for i in faces[h[0]]}:
                near, normal, _, dist = trees[b].find_nearest(verts[i])
                if near is not None and (verts[i] - near).dot(normal) < 0:
                    worst = max(worst, dist)
                    if total is not None:
                        total.append((a, b, dist))
        out[(a, b)] = worst
    return out


def check(kind, clip, body=None, rest=None):
    """[(frame, pair, metres over what standing still already has)] for one clip on one character."""
    body = body or Body(kind)
    if rest is None:
        play(body.rig, action_for("diam", kind), 1)
        rest = depths(body.geometry())
    action = action_for(clip, kind)
    start, end = (int(round(v)) for v in action.frame_range)
    found = []
    for frame in range(start, end + 1):
        play(body.rig, action, frame)
        for pair, d in depths(body.geometry()).items():
            over = d - rest[pair]
            if over > allowed(pair):
                found.append((frame, pair, over))
    return found


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bad = 0
    for kind in KINDS:
        body = Body(kind)
        play(body.rig, action_for("diam", kind), 1)
        rest = depths(body.geometry())
        for clip in argv or CLIPS:
            found = check(kind, clip, body, rest)
            if not found:
                continue
            bad += 1
            for pair in PAIRS:
                hits = [(f, d) for f, p, d in found if p == pair]
                if hits:
                    frame, depth = max(hits, key=lambda h: h[1])
                    print(f"[TEMBUS] {kind:8} {clip:9} {pair[0]}->{pair[1]}: {depth * 100:.1f} cm di frame {frame} "
                          f"({len(hits)} frame, {hits[0][0]}..{hits[-1][0]})")
    print(f"[TEMBUS] selesai: {bad} gerak bermasalah")
    if bad:
        sys.exit(1)


if __name__ == "__main__":
    main()
