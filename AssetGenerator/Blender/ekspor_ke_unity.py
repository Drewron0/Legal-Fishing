"""
Legal Fishing - export hand-edited assets from an editable .blend in Blender/ to Unity (FBX).

Every editable file (Blender/Boat_KMHarapanII.blend, Fish_Species_Pack.blend, ...) carries this script as the text
"Ekspor_ke_Unity". In Blender: Scripting tab -> pick "Ekspor_ke_Unity" in the text editor -> Run Script (Alt+P).
  * objects selected  -> only the assets (collections DL_*) that contain a selected object are exported
  * nothing selected  -> every asset in the file is exported
Headless (always every asset in the file):
  blender -b Blender/Boat_KMHarapanII.blend --python AssetGenerator/Blender/ekspor_ke_unity.py

Each asset collection keeps two custom properties written by the generator:
  dl_fbx    file name in My project (1)/Assets/Models (for example "Boat_KMHarapanII.fbx")
  dl_offset where the asset sits in this file; it is subtracted so the asset is exported around the origin
The export settings are the same as the generator's (dl_lib.export_fbx), so Unity sees no difference.
Rules for hand edits: metres, front = -Y, up = +Z, z = 0 is the water line / ground, keep the object names that
gameplay looks up (Docs/03_ASSET_CONTRACT.md), and do not move the whole asset away from its spot in the file.
Assets with a skeleton (the story NPCs) are exported with their gesture clips: every Action in the file becomes a
clip with the same name, and an Action called "<clip>.<npc>" (silang.darma) replaces "<clip>" for that character.
This script only reads the .blend and writes FBX files; it never saves the .blend.
"""
import bpy, os
from mathutils import Vector


def models_dir():
    if os.environ.get("DL_EXPORT_DIR"):  # testing only: export somewhere else than Unity
        return os.environ["DL_EXPORT_DIR"]
    blend = bpy.data.filepath
    if not blend:
        raise RuntimeError("Simpan file .blend dulu (File > Save) supaya folder Unity bisa ditemukan.")
    root = os.path.abspath(os.path.join(os.path.dirname(blend), ".."))  # Blender/<file>.blend -> repo root
    out = os.path.join(root, "My project (1)", "Assets", "Models")
    if not os.path.isdir(out):
        raise RuntimeError("Folder Unity tidak ditemukan: " + out)
    return out


def asset_collections():
    return [c for c in bpy.data.collections if c.get("dl_fbx")]


def clips_for(npc):
    """[(clip name, Action)] for one character: shared Actions, replaced by "<clip>.<npc>" where one exists."""
    shared = sorted(a.name for a in bpy.data.actions if "." not in a.name)
    return [(n, bpy.data.actions.get(n + "." + npc) or bpy.data.actions[n]) for n in shared]


def add_clip_tracks(rig, npc):
    """One NLA strip per clip (the FBX exporter turns each strip into a take). Returns what to undo."""
    data = rig.animation_data or rig.animation_data_create()
    previous = data.action
    data.action = None
    for pb in rig.pose.bones:                      # the file's pose at export becomes Unity's rest pose
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
    tracks = []
    for name, action in clips_for(npc):
        track = data.nla_tracks.new()
        track.name = name
        strip = track.strips.new(name, int(action.frame_range[0]), action)
        strip.name = name
        if getattr(strip, "action_slot", None) is None and getattr(action, "slots", None):
            strip.action_slot = action.slots[0]
        tracks.append(track)
    return data, tracks, previous


def export_collection(c, out_dir):
    obs = [ob for ob in c.objects if ob.type in {'MESH', 'EMPTY', 'ARMATURE'}]
    if not obs:
        return None
    off = Vector(tuple(c.get("dl_offset", (0.0, 0.0, 0.0))))
    roots = [ob for ob in obs if ob.parent is None or ob.parent not in obs]  # children follow their parent
    for ob in roots: ob.location -= off
    rig = next((ob for ob in obs if ob.type == 'ARMATURE'), None)
    undo = None
    try:
        if rig is not None:
            undo = add_clip_tracks(rig, c.name.rsplit("_", 1)[-1])
            bpy.context.view_layer.update()
        bpy.ops.object.select_all(action='DESELECT')
        for ob in obs: ob.select_set(True)
        bpy.context.view_layer.objects.active = obs[0]
        path = os.path.join(out_dir, c["dl_fbx"])
        animated = rig is not None
        # "apply transform" breaks skeletons: rigged files keep it off and Unity bakes the axes instead
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True,
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                 bake_space_transform=not animated, object_types={'MESH', 'EMPTY', 'ARMATURE'},
                                 mesh_smooth_type='FACE', use_mesh_modifiers=not animated, add_leaf_bones=False,
                                 bake_anim=animated, bake_anim_use_nla_strips=True, bake_anim_use_all_actions=False,
                                 bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.2,
                                 path_mode='STRIP', use_custom_props=False)
    finally:
        if undo is not None:
            data, tracks, previous = undo
            for track in tracks:
                data.nla_tracks.remove(track)
            data.action = previous
        for ob in roots: ob.location += off
    return path


def main():
    if bpy.context.object is not None and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    out_dir = models_dir()
    cols = asset_collections()
    picked = set() if bpy.app.background else {ob for ob in bpy.context.selected_objects}  # headless: everything
    if picked:
        cols = [c for c in cols if any(ob in picked for ob in c.objects)]
    hidden = []
    for c in cols:  # hidden objects cannot be selected for export: show them for the duration
        for ob in c.objects:
            if ob.hide_get() or ob.hide_select:
                hidden.append((ob, ob.hide_get(), ob.hide_select))
                ob.hide_set(False); ob.hide_select = False
    done = []
    try:
        for c in cols:
            p = export_collection(c, out_dir)
            if p: done.append(os.path.basename(p))
    finally:
        for ob, h, hs in hidden:
            ob.hide_set(h); ob.hide_select = hs
        bpy.ops.object.select_all(action='DESELECT')
        for ob in picked: ob.select_set(True)
    msg = "Diekspor ke Unity: " + (", ".join(done) if done else "tidak ada (pilih objek aset DL_ atau kosongkan pilihan)")
    print("[DL] " + msg)
    if bpy.app.background:
        return done  # headless: no window to show a message in (a popup here crashes Blender)
    try:
        bpy.context.window_manager.popup_menu(lambda self, ctx: self.layout.label(text=msg), title="Ekspor ke Unity", icon='EXPORT')
    except Exception:
        pass  # headless run: the print is enough
    return done


if __name__ == "__main__":
    main()
