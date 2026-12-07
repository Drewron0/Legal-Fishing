"""
Legal Fishing - put a skeleton in the five story NPCs of Blender/Characters_NPC.blend.

  blender -b Blender/Characters_NPC.blend --python AssetGenerator/Blender/rig_npc.py            (NPCs without a rig)
  blender -b Blender/Characters_NPC.blend --python AssetGenerator/Blender/rig_npc.py -- --ulang (rig them again)

The meshes are NOT rebuilt: the NPC generator is only run in memory to learn which vertex belongs to which part of
the arm, and those weights are handed to the nearest vertex of the mesh that is in the file. NPCs that already have a
rig are skipped, so weight painting done by hand survives. Run again after dl_assets rebuilds the NPCs.
The rest pose is the standing-at-ease pose of the model. Bones (same names for everybody, .L = the character's left):
Root, Spine, Chest, Neck, Head, UpperArm.L/R, LowerArm.L/R, Hand.L/R. Rigs are objects NPC<Name>_Rig.
"""
import os, sys
import bpy
from mathutils import Vector, Matrix
from mathutils.kdtree import KDTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import dl_assets_people as P  # noqa: E402

for _name in ("paint_head", "paint_eyes", "_store"):   # only the geometry is wanted: never write textures
    setattr(P, _name, lambda *a, **k: None)

BONES = ("Root", "Spine", "Chest", "Neck", "Head") + tuple(
    n + s for s in (".L", ".R") for n in ("UpperArm", "LowerArm", "Hand"))


def generated(kind):
    """Posed generator vertices of one NPC: {suffix: (kdtree, [(rest position, armw, forew, rigid head)])}."""
    sp = P.SPEC[kind]
    body = P.Body(sp["sex"])
    body.finalize(sp["belly"])
    B, H, hide = P.outfit(kind, body)
    skin_body, skin_head = P._skin_parts(body, kind, hide, body.neck + 0.035)
    B = [skin_body] + list(B)
    H = [skin_head, P._eye_parts(body)] + list(H)
    xform = P.posed(body, sp)
    hood = hide["drape"][1] if "drape" in hide else None
    if hood is not None:
        P._clear_drape(body, *hide["drape"], xform)
    out = {}
    for suffix, parts in (("_Body", B), ("_Head", H)):
        info, pts = [], []
        for part in parts:
            for p, w in zip(part.V, part.W):
                armw, forew = w
                rigid = False
                if suffix == "_Head":
                    if part is hood:
                        armw, forew = armw ** 4, 0.0          # the drape stays on the shoulders
                    elif part is not skin_head:
                        rigid, armw, forew = True, 0.0, 0.0   # eyes, hair, beard, peci: move with the skull
                pts.append(xform(p, w))
                info.append((p.copy(), armw, forew, rigid))
        kd = KDTree(len(pts))
        for i, p in enumerate(pts):
            kd.insert(p, i)
        kd.balance()
        out[suffix] = (kd, info)
    return body, xform, out


def joints(body, xform):
    """Bone head and tail positions in the posed model (without the collection offset)."""
    k = (0.0, 0.0)

    def mid(z):
        return xform(Vector((0, 0.01, z)), k)

    root_top = mid(body.waist)
    j = {"Root": (Vector((root_top.x, root_top.y, 0.05)), root_top),
         "Spine": (root_top, mid(body.waist + 0.16)),
         "Chest": (mid(body.waist + 0.16), mid(body.neck + 0.012)),
         "Neck": (mid(body.neck + 0.012), mid(body.neck + 0.045)),
         "Head": (mid(body.neck + 0.045), mid(body.top))}
    for side, suffix in ((1, ".L"), (-1, ".R")):
        s, e, w = (Vector((q.x * side, q.y, q.z)) for q in (body.S, body.E, body.W))
        sh, el, wr = xform(s, (1.0, 0.0)), xform(e, (1.0, 0.0)), xform(w, (1.0, 1.0))
        j["UpperArm" + suffix] = (sh, el)
        j["LowerArm" + suffix] = (el, wr)
        j["Hand" + suffix] = (wr, wr + (wr - el).normalized() * 0.09)
    return j


PARENT = {"Spine": "Root", "Chest": "Spine", "Neck": "Chest", "Head": "Neck",
          "UpperArm.L": "Chest", "LowerArm.L": "UpperArm.L", "Hand.L": "LowerArm.L",
          "UpperArm.R": "Chest", "LowerArm.R": "UpperArm.R", "Hand.R": "LowerArm.R"}


def weights(body, rest, armw, forew, rigid):
    """{bone: weight} of one vertex from its position in the generator's rest pose."""
    if rigid:
        return {"Head": 1.0}
    z, sm = rest.z, P.smoothstep
    w = {}
    torso = 1.0 - armw
    if torso > 1e-4:
        a = sm(body.waist - 0.05, body.waist + 0.05, z)               # root -> spine
        b = sm(body.waist + 0.11, body.waist + 0.21, z)               # spine -> chest
        c = sm(body.neck - 0.010, body.neck + 0.030, z)               # chest -> neck
        d = sm(body.neck + 0.030, body.chin + 0.030, z)               # neck -> head
        for bone, v in (("Root", 1 - a), ("Spine", a * (1 - b)), ("Chest", a * b * (1 - c)),
                        ("Neck", a * b * c * (1 - d)), ("Head", a * b * c * d)):
            w[bone] = torso * v
    if armw > 0:
        side = ".L" if rest.x >= 0 else ".R"
        hand = forew * sm(body.arm_len - 0.025, body.arm_len + 0.025, body.arm_t(rest))
        w["UpperArm" + side] = armw - forew
        w["LowerArm" + side] = forew - hand
        w["Hand" + side] = hand
    return w


def remove_rig(rig, meshes):
    for ob in meshes:
        keep = ob.matrix_world.copy()
        ob.parent = None
        ob.matrix_world = keep
        for m in [m for m in ob.modifiers if m.type == 'ARMATURE']:
            ob.modifiers.remove(m)
        ob.vertex_groups.clear()
    data = rig.data
    bpy.data.objects.remove(rig, do_unlink=True)
    bpy.data.armatures.remove(data)


def rig_npc(kind, again):
    sp = P.SPEC[kind]
    col = bpy.data.collections["DL_npc_" + kind]
    meshes = [bpy.data.objects[sp["pre"] + s] for s in ("_Body", "_Head")]
    name = sp["pre"] + "_Rig"
    old = bpy.data.objects.get(name)
    if old is not None:
        if not again:
            print(f"[DL] {name}: sudah ada, dilewati (pakai -- --ulang untuk memasang lagi)")
            return
        remove_rig(old, meshes)
    off = Vector(tuple(col.get("dl_offset", (0.0, 0.0, 0.0))))
    body, xform, parts = generated(kind)
    j = joints(body, xform)

    arm = bpy.data.armatures.new(name)
    rig = bpy.data.objects.new(name, arm)
    col.objects.link(rig)
    rig.location = off
    arm.display_type = 'STICK'
    rig.show_in_front = True
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for bone in BONES:
        b = arm.edit_bones.new(bone)
        b.head, b.tail = j[bone]
        b.align_roll(Vector((0, -1, 0)))           # local Z looks forward on every bone
    for child, parent in PARENT.items():
        arm.edit_bones[child].parent = arm.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    bpy.context.view_layer.update()

    worst = 0.0
    for ob in meshes:
        kd, info = parts[ob.name[len(sp["pre"]):]]
        ob.vertex_groups.clear()
        groups = {bone: ob.vertex_groups.new(name=bone) for bone in BONES}
        for v in ob.data.vertices:
            _, i, dist = kd.find(ob.matrix_world @ v.co - off)
            worst = max(worst, dist)
            for bone, value in weights(body, *info[i]).items():
                if value > 0.002:
                    groups[bone].add([v.index], value, 'REPLACE')
        keep = ob.matrix_world.copy()
        ob.parent = rig
        ob.matrix_parent_inverse = rig.matrix_world.inverted()
        ob.matrix_world = keep
        mod = ob.modifiers.new("Rig", 'ARMATURE')
        mod.object = rig
    print(f"[DL] {name}: {len(BONES)} tulang, jarak titik terjauh {worst:.4f} m")


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if bpy.context.object is not None and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    for kind in P.SPEC:
        rig_npc(kind, "--ulang" in argv)
    bpy.ops.wm.save_mainfile(compress=True)


if __name__ == "__main__":
    main()
