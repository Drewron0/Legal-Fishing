"""
Legal Fishing - does a gesture clip push the hands or arms of an NPC through the body?

  blender -b Blender/Characters_NPC.blend --python AssetGenerator/Blender/cek_tembus.py [-- klip ...]
  blender -b Blender/Characters_NPC.blend --python AssetGenerator/Blender/cek_tembus.py -- --rapikan klip ...

Plays every clip on every character, frame by frame, and lists the frames where a forearm or hand cuts into the
trunk, the head or the other arm more than it already does when standing still. Run it after editing a clip.
Checking only reads: the file is not saved, exit code 1 when something goes through. --rapikan nudges the arms and
chin on the keyframes of the named clips (adding keyframes where the way between two poses cuts through) until no
character clips, then saves. It changes your poses as little as it can, but look at them afterwards.
"""
import functools
import math
import sys
import bpy
import numpy as np
from mathutils import Matrix, Vector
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


# ------------------------------------------------------------------------------------------------ nudging clips apart
# name -> (bones, armature axis, sign): how a positive value moves them (front = -Y, the character's left = +X)
KNOBS = {
    "siku_keluar.L": (("UpperArm.L",), "Y", -1), "siku_keluar.R": (("UpperArm.R",), "Y", 1),
    "siku_maju.L": (("UpperArm.L",), "X", -1), "siku_maju.R": (("UpperArm.R",), "X", -1),
    "tangan_naik.L": (("LowerArm.L",), "X", -1), "tangan_naik.R": (("LowerArm.R",), "X", -1),
    "tangan_keluar.L": (("LowerArm.L",), "Z", 1), "tangan_keluar.R": (("LowerArm.R",), "Z", -1),
    "dagu_naik": (("Neck", "Head"), "X", -1),
}
STEPS = (8.0, 4.0, 2.0)
LIMIT = 40.0


def set_pose(rig, pose):
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = pose[pb.name]
    bpy.context.view_layer.update()


def nudged(rig, pose, knobs):
    """<pose> (local rotations per bone) with the knob angles added, worked out on <rig>."""
    set_pose(rig, pose)
    for name, deg in knobs.items():
        bones, axis, sign = KNOBS[name]
        for bone in bones:
            pb = rig.pose.bones[bone]
            m = pb.matrix.copy()
            turn = Matrix.Rotation(math.radians(deg * sign / len(bones)), 3, axis)
            pb.matrix = Matrix.Translation(m.translation) @ (turn @ m.to_3x3()).to_4x4()
            bpy.context.view_layer.update()
    return {pb.name: pb.rotation_quaternion.copy() for pb in rig.pose.bones}


def cost(bodies, rests, stills, pose, knobs):
    angles = nudged(bodies[0].rig, pose, knobs)
    head_moved = "dagu_naik" in knobs
    value = 0.0
    for body, rest, still in zip(bodies, rests, stills):
        set_pose(body.rig, angles)
        sunk = []
        if head_moved:
            depths(body.geometry(), sunk)
        else:
            depths(body.geometry(ARMS), sunk, still)
        value += sum(max(0.0, d - rest[(a, b)] - allowed((a, b)) * 0.6) for a, b, d in sunk)
    return value


def solve(bodies, rests, pose):
    """Smallest nudge found that gets <pose> clear on all <bodies>."""
    for body in bodies:
        body.rig.animation_data_create()
        body.rig.animation_data.action = None
    # trunk and head stay put while only arms are nudged; and only what is sunk gets a knob
    stills, bad = [], set()
    for body, rest in zip(bodies, rests):
        set_pose(body.rig, pose)
        geo = body.geometry()
        fixed = {k: v for k, v in geo.items() if k not in ARMS}
        stills.append((fixed, trees_of(fixed)))
        bad.update(pair for pair, d in depths(geo).items() if d - rest[pair] > allowed(pair) * 0.6)
    names = []
    for name in KNOBS:
        if name == "dagu_naik":
            if ("head", "chest") in bad:
                names.append(name)
        elif any("arm" + name[-1] in pair for pair in bad):
            names.append(name)
    knobs = {}
    best = cost(bodies, rests, stills, pose, knobs)
    for step in STEPS:
        while best > 0.0:
            trial = None
            for name in names:
                for delta in (step, -step):
                    value = knobs.get(name, 0.0) + delta
                    if abs(value) > LIMIT:
                        continue
                    c = cost(bodies, rests, stills, pose, {**knobs, name: value})
                    if c < best - 1e-5 and (trial is None or c < trial[0]):
                        trial = (c, name, value)
            if trial is None:
                break
            best, knobs[trial[1]] = trial[0], trial[2]
    return nudged(bodies[0].rig, pose, knobs), knobs, best


def key_frames(action):
    frames = set()
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    frames.update(int(round(k.co.x)) for k in curve.keyframe_points)
    return sorted(frames)


def write_key(rig, action, frame, pose):
    play(rig, action, frame)
    before = {pb.name: pb.rotation_quaternion.copy() for pb in rig.pose.bones}
    for pb in rig.pose.bones:
        q = pose[pb.name].copy()
        q.make_compatible(before[pb.name])
        pb.rotation_quaternion = q
        pb.keyframe_insert("rotation_quaternion", frame=frame, group=pb.name)


def relax(clips, rounds=6):
    """Nudges the shared clips until no character clips. Returns the clips that still do."""
    left = []
    people = []
    for kind in KINDS:
        body = Body(kind)
        play(body.rig, action_for("diam", kind), 1)
        people.append((kind, body, depths(body.geometry())))
    for clip in clips:
        action = bpy.data.actions[clip]
        for turn in range(rounds):
            shared = [(k, b, r) for k, b, r in people if action_for(clip, k) == action]
            bad = {}
            for kind, body, rest in shared:
                for frame, pair, over in check(kind, clip, body, rest):
                    bad.setdefault(frame, {})[kind] = max(over, bad.get(frame, {}).get(kind, 0.0))
            if not bad:
                print(f"[TEMBUS] {clip}: bersih setelah {turn} putaran")
                break
            keys = key_frames(action)
            if turn == 0:   # the poses themselves first
                targets = [f for f in keys if f in bad]
            else:           # then the worst frame in each gap between two keys
                targets = []
                for lo, hi in zip(keys, keys[1:]):
                    inside = [f for f in bad if lo < f < hi]
                    if inside:
                        targets.append(max(inside, key=lambda f: max(bad[f].values())))
                targets += [f for f in keys if f in bad]
            for frame in sorted(set(targets)):
                who = [(b, r) for k, b, r in shared if any(k in bad[f] for f in bad if abs(f - frame) <= 8)]
                if not who:
                    continue
                play(who[0][0].rig, action, frame)
                pose = {pb.name: pb.rotation_quaternion.copy() for pb in who[0][0].rig.pose.bones}
                solved, knobs, rest_cost = solve([b for b, _ in who], [r for _, r in who], pose)
                if knobs:
                    write_key(who[0][0].rig, action, frame, solved)
                print(f"[TEMBUS] {clip} frame {frame}: " +
                      ", ".join(f"{k} {v:+.0f}" for k, v in knobs.items()) + (f" (sisa {rest_cost:.3f})" if rest_cost else ""))
        else:
            left.append(clip)
    for kind, body, _ in people:
        play(body.rig, action_for("diam", kind), 1)
    return left


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--rapikan" in argv:
        left = relax([a for a in argv if a != "--rapikan"])
        bpy.ops.wm.save_mainfile(compress=True)
        print("[TEMBUS] disimpan; masih tembus:", ", ".join(left) or "-")
        return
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
