"""
Legal Fishing - first version of the NPC gesture clips (Blender Actions) in Blender/Characters_NPC.blend.

  blender -b Blender/Characters_NPC.blend --python AssetGenerator/Blender/klip_npc.py

Only clips that do not exist yet are made: an Action you have edited in Blender is never overwritten (delete or
rename it first to get the first version back). The Actions are ordinary keyframes on the bones - edit them in the
Action Editor. They are shared by all five characters; an Action called "<clip>.<npc>" (silang.darma) replaces the
shared one for that character only. npc = raka, sabar, larasati, darma, sari.

After making or editing a clip run cek_tembus.py: it lists where a hand goes through the body.

Arm poses below are directions seen by the character: (out to the side, forward, up). Trunk poses are degrees
(bend forward, turn to the character's left, tilt).
"""
import math
import bpy
from mathutils import Vector, Quaternion, Matrix

FPS = 24
REFERENCE = "NPCSabar_Rig"
ORDER = ("Root", "Spine", "Chest", "Neck", "Head", "UpperArm.L", "LowerArm.L", "Hand.L",
         "UpperArm.R", "LowerArm.R", "Hand.R")


def arm(side, upper=None, lower=None, hand=None, twist=0.0):
    """Bones of one arm (side 'L' or 'R') aimed in the character's own directions."""
    d = {}
    for bone, v in (("UpperArm", upper), ("LowerArm", lower), ("Hand", hand)):
        if v is not None:
            d[f"{bone}.{side}"] = ("aim", v, 0.0)
    if twist and lower is not None:
        d[f"LowerArm.{side}"] = ("aim", lower, twist)
    return d


def both(upper=None, lower=None, hand=None, twist=0.0):
    return {**arm("L", upper, lower, hand, twist), **arm("R", upper, lower, hand, twist)}


def turn(bend=0.0, yaw=0.0, tilt=0.0, bone="Head"):
    return {bone: ("turn", (bend, yaw, tilt))}


def head(bend=0.0, yaw=0.0, tilt=0.0):
    return {**turn(bend * 0.4, yaw * 0.4, tilt * 0.4, "Neck"), **turn(bend * 0.6, yaw * 0.6, tilt * 0.6, "Head")}


def join(*dicts):
    out = {}
    for d in dicts:
        out.update(d)
    return out


REST = {}
SILANG = join(arm("L", (0.18, 0.78, -0.72), (-0.68, 0.42, -0.14), (-0.92, -0.05, 0.06)),
              arm("R", (0.02, 0.86, -0.46), (-0.56, 0.74, 0.18), (-0.92, 0.34, -0.14)))
SILANG_HALF = join(arm("L", (0.28, 0.34, -0.90), (-0.30, 0.94, 0.08)), arm("R", (0.28, 0.40, -0.87), (-0.26, 0.95, 0.12)))

# clip name -> [(frame, pose)]; every pose not mentioned in a key is the standing rest pose
CLIPS = {
    "diam": [(1, REST), (25, join(turn(-1.4, bone="Chest"), head(0, 4))), (49, head(1.2, 0)),
             (73, join(turn(-1.4, bone="Chest"), head(0, -4))), (97, REST)],
    "bicara1": [
        (1, REST),
        (14, join(both((0.30, 0.22, -0.92), (0.14, 0.92, 0.22)), head(4))),
        (28, join(arm("L", (0.30, 0.22, -0.92), (0.22, 0.95, 0.04)), arm("R", (0.32, 0.30, -0.90), (0.16, 0.82, 0.50)), head(-3, -6))),
        (44, join(arm("L", (0.32, 0.30, -0.90), (0.18, 0.84, 0.46)), arm("R", (0.30, 0.22, -0.92), (0.22, 0.95, 0.08)), head(5, 5))),
        (58, join(both((0.30, 0.20, -0.93), (0.14, 0.93, 0.12)), head(0, 0))),
        (76, REST)],
    "bicara2": [
        (1, REST),
        (16, join(arm("R", (0.32, 0.34, -0.88), (0.10, 0.62, 0.78)), head(0, -5, 6), turn(0, -4, bone="Chest"))),
        (30, join(arm("R", (0.36, 0.34, -0.86), (0.34, 0.80, 0.50)), head(-2, -3, 3))),
        (44, join(arm("R", (0.32, 0.34, -0.88), (0.02, 0.64, 0.76)), head(6, 0, 0))),
        (60, join(arm("R", (0.34, 0.30, -0.89), (0.30, 0.86, 0.40)), head(0, 3, -3))),
        (82, REST)],
    "tunjuk": [
        (1, REST),
        (13, join(arm("R", (0.46, 0.72, -0.40), (0.34, 0.93, 0.14), (0.32, 0.94, 0.10)), head(2, -6), turn(3, -8, bone="Chest"))),
        (21, join(arm("R", (0.46, 0.76, -0.28), (0.36, 0.88, 0.30), (0.34, 0.90, 0.28)), head(5, -6), turn(5, -9, bone="Chest"))),
        (30, join(arm("R", (0.46, 0.72, -0.40), (0.34, 0.94, 0.05), (0.32, 0.95, 0.02)), head(1, -4), turn(3, -8, bone="Chest"))),
        (46, join(arm("R", (0.46, 0.72, -0.40), (0.34, 0.93, 0.10), (0.32, 0.94, 0.08)), head(2, -4), turn(3, -7, bone="Chest"))),
        (66, REST)],
    "sodorkan": [
        (1, REST),
        (18, join(arm("R", (0.20, 0.55, -0.80), (0.24, 0.96, 0.10), twist=-80.0), turn(6, bone="Spine"), head(-3, 0, 4))),
        (30, join(arm("R", (0.20, 0.60, -0.76), (0.22, 0.95, 0.20), twist=-80.0), turn(8, bone="Spine"), head(-2, 0, 4))),
        (48, join(arm("R", (0.20, 0.57, -0.78), (0.24, 0.96, 0.14), twist=-80.0), turn(6, bone="Spine"), head(-3, 0, 3))),
        (68, REST)],
    "serahkan": [
        (1, REST),
        (20, join(both((0.12, 0.55, -0.83), (-0.26, 0.96, 0.06), twist=-70.0), turn(7, bone="Spine"), head(8))),
        (36, join(both((0.12, 0.66, -0.74), (-0.24, 0.95, 0.20), twist=-70.0), turn(9, bone="Spine"), head(4))),
        (54, join(both((0.12, 0.60, -0.79), (-0.25, 0.96, 0.12), twist=-70.0), turn(8, bone="Spine"), head(5))),
        (76, REST)],
    "silang": [                     # right forearm over the left, both clear of the chest (checked by cek_tembus.py)
        (1, REST),
        (10, SILANG_HALF),
        (20, join(SILANG, head(-2, 0, -5))),
        (70, join(SILANG, head(2, 0, -3), turn(-2, bone="Chest"))),
        (83, SILANG_HALF),
        (96, REST)],
    "angguk": [(1, REST), (8, head(18)), (15, head(-3)), (23, head(14)), (31, head(-1)), (38, REST)],
    "geleng": [(1, REST), (9, head(2, 20)), (18, head(2, -20)), (27, head(2, 14)), (36, head(1, -8)), (45, REST)],
    "cemas": [
        (1, REST),
        (18, join(both((0.16, 0.34, -0.93), (-0.52, 0.62, 0.58)), turn(5, bone="Spine"), head(12))),
        (32, join(both((0.16, 0.34, -0.93), (-0.50, 0.66, 0.56)), turn(6, bone="Spine"), head(10, 12))),
        (50, join(both((0.16, 0.34, -0.93), (-0.54, 0.60, 0.59)), turn(6, bone="Spine"), head(11, -12))),
        (64, join(both((0.16, 0.34, -0.93), (-0.52, 0.63, 0.57)), turn(5, bone="Spine"), head(13, 0))),
        (84, REST)],
    "lambai": [
        (1, REST),
        (14, join(arm("R", (0.78, 0.30, -0.34), (0.12, 0.22, 0.97), twist=-70.0), head(-3, -4, 5))),
        (22, join(arm("R", (0.78, 0.30, -0.30), (0.50, 0.22, 0.84), twist=-70.0), head(-3, -4, 6))),
        (30, join(arm("R", (0.78, 0.30, -0.34), (-0.24, 0.22, 0.95), twist=-70.0), head(-3, -3, 3))),
        (38, join(arm("R", (0.78, 0.30, -0.30), (0.48, 0.22, 0.85), twist=-70.0), head(-3, -4, 6))),
        (46, join(arm("R", (0.78, 0.30, -0.34), (-0.18, 0.22, 0.96), twist=-70.0), head(-3, -3, 4))),
        (66, REST)],
}


def world_dir(bone, v):
    """(out, forward, up) of the character -> armature space (front = -Y, the character's left = +X)."""
    side = -1.0 if bone.endswith(".R") else 1.0
    return Vector((v[0] * side, -v[1], v[2])).normalized()


def apply_pose(rig, pose):
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
    bpy.context.view_layer.update()
    for name in ORDER:
        spec = pose.get(name)
        if spec is None:
            continue
        pb = rig.pose.bones[name]
        m = pb.matrix.copy()
        rot = m.to_3x3()
        if spec[0] == "aim":
            target = world_dir(name, spec[1])
            rot = rot.col[1].normalized().rotation_difference(target).to_matrix() @ rot
            if spec[2]:
                side = -1.0 if name.endswith(".R") else 1.0
                rot = Matrix.Rotation(math.radians(spec[2]) * side, 3, target) @ rot
        else:
            bend, yaw, tilt = (math.radians(a) for a in spec[1])
            q = Matrix.Rotation(yaw, 3, 'Z') @ Matrix.Rotation(tilt, 3, 'Y') @ Matrix.Rotation(bend, 3, 'X')
            rot = q @ rot
        pb.matrix = Matrix.Translation(m.translation) @ rot.to_4x4()
        bpy.context.view_layer.update()


def make_action(rig, name, keys):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data_create()
    last = {}
    for frame, pose in keys:
        rig.animation_data.action = None          # posing must not fight with the curves already keyed
        apply_pose(rig, pose)
        values = {pb.name: pb.rotation_quaternion.copy() for pb in rig.pose.bones}
        rig.animation_data.action = action
        for pb in rig.pose.bones:
            q = values[pb.name]
            if pb.name in last:
                q.make_compatible(last[pb.name])
            last[pb.name] = q.copy()
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=frame, group=pb.name)
    rig.animation_data.action = None
    apply_pose(rig, REST)


def main():
    rig = bpy.data.objects[REFERENCE]
    bpy.context.scene.render.fps = FPS
    made, kept = [], []
    for name, keys in CLIPS.items():
        if name in bpy.data.actions:
            kept.append(name)
            continue
        make_action(rig, name, keys)
        made.append(name)
    rig.animation_data_create()
    rig.animation_data.action = bpy.data.actions.get("diam")
    bpy.context.scene.frame_start, bpy.context.scene.frame_end = 1, 97
    bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_mainfile(compress=True)
    print(f"[DL] klip dibuat: {', '.join(made) or '-'}; sudah ada (tidak ditimpa): {', '.join(kept) or '-'}")


if __name__ == "__main__":
    main()
