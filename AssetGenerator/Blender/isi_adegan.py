"""
Legal Fishing - first version of the acted story scenes in Blender/Cerita_Adegan.blend.

  blender -b Blender/Cerita_Adegan.blend --python AssetGenerator/Blender/isi_adegan.py [-- --ganti ENDING_A ...]

Makes one Blender Scene "Adegan_<id>" per scene, with cameras, actors, lamps, keyframes and timeline markers that
are then edited by hand in Blender. A Scene that already exists is never touched, unless it is named after --ganti
(its hand edits are lost). Afterwards export with the text Ekspor_ke_Unity in the file.

Positions below are written in Unity coordinates (x, y up, z towards the sea) and yaw (0 = facing the sea), because
that is how the dock is measured; b() and the helpers turn them into Blender's.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

FPS = 24
ROOT = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), ".."))
DECK = 1.03

# model (Unity prefab name) -> (group .blend, collection) shown as the actor's preview; the others use their FBX
PREVIEW = {
    "NPC_Raka": ("Characters_NPC", "DL_npc_raka"),
    "NPC_Larasati": ("Characters_NPC", "DL_npc_larasati"),
    "NPC_PakSabar": ("Characters_NPC", "DL_npc_sabar"),
    "NPC_MbakSari": ("Characters_NPC", "DL_npc_sari"),
    "Fauna_LumbaLumba": ("Fish_Species_Pack", "DL_dolphin"),
    "Fish_EkorKuning": ("Fish_Species_Pack", "DL_ekorkuning"),
    "Fish_Kembung": ("Fish_Species_Pack", "DL_kembung"),
    "Fish_Tongkol": ("Fish_Species_Pack", "DL_tongkol"),
    "Fish_Penyu": ("Fish_Species_Pack", "DL_penyu"),
    "Fish_HiuMartil": ("Fish_Species_Pack", "DL_hiu"),
    "Fish_Napoleon": ("Fish_Species_Pack", "DL_napoleon"),
    "Fish_Kerapu": ("Fish_Species_Pack", "DL_kerapu"),
    "Fish_Kakatua": ("Fish_Species_Pack", "DL_kakatua"),
    "Trash": ("Environment_Corals_Trash", "DL_trash"),
    "Prop_GhostNet": ("Environment_Corals_Trash", "DL_ghostnet"),
    "Prop_Sertifikat": ("Dock_Buildings_Props", "DL_prop_sertifikat"),
    "Prop_PapanTutup": ("Dock_Buildings_Props", "DL_prop_papan_tutup"),
}


def b(p):
    return Vector((-p[0], -p[2], p[1]))


def frame(t):
    return 1 + int(round(t * FPS))


# ------------------------------------------------------------------------------------------------ previews
def preview_collection(model):
    if model in PREVIEW:
        blend, name = PREVIEW[model]
        for c in bpy.data.collections:
            if c.name == name and c.library is not None:
                return c
        with bpy.data.libraries.load(f"//{blend}.blend", link=True, relative=True) as (src, dst):
            if name not in src.collections:
                print("[DL] pratinjau tidak ada:", blend, name)
                return None
            dst.collections = [name]
        return dst.collections[0]
    name = "Pratinjau_" + model
    if name in bpy.data.collections:
        return bpy.data.collections[name]
    path = os.path.join(ROOT, "My project (1)", "Assets", "Models", model + ".fbx")
    if not os.path.exists(path):
        print("[DL] pratinjau tidak ada:", path)
        return None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    col = bpy.data.collections.new(name)
    for ob in set(bpy.data.objects) - before:
        for owner in list(ob.users_collection):
            owner.objects.unlink(ob)
        col.objects.link(ob)
    return col


# ------------------------------------------------------------------------------------------------ one scene
class Stage:
    def __init__(self, name, seconds, lokasi="DockScene", jam=8.0, cuaca="cerah", suasana="", sembunyikan=""):
        self.scene = bpy.data.scenes.new(name)
        sc = self.scene
        sc.render.fps, sc.render.fps_base = FPS, 1.0
        sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
        sc.frame_start, sc.frame_end = 1, frame(seconds)
        sc["lokasi"], sc["jam"], sc["cuaca"] = lokasi, jam, cuaca
        sc["suasana"], sc["sembunyikan"] = suasana, sembunyikan
        reference = bpy.data.collections.get("Acuan (jangan diekspor)")
        if lokasi == "DockScene" and reference is not None:
            sc.collection.children.link(reference)
        else:
            self.sea_floor()

    def sea_floor(self):
        col = bpy.data.collections.get("Acuan_laut")
        if col is None:
            col = bpy.data.collections.new("Acuan_laut")
            me = bpy.data.meshes.new("Acuan_dasar_laut")
            me.from_pydata([(-40, -50, -4.2), (40, -50, -4.2), (40, 30, -4.2), (-40, 30, -4.2)], [], [(0, 1, 2, 3)])
            floor = bpy.data.objects.new("Acuan_dasar_laut", me)
            floor.hide_render = True
            col.objects.link(floor)
        self.scene.collection.children.link(col)

    def link(self, ob):
        self.scene.collection.objects.link(ob)
        return ob

    # camera keys: (seconds, position, looked-at point, vertical field of view)
    def camera(self, name, keys, cut=None):
        data = bpy.data.cameras.new(name)
        cam = self.link(bpy.data.objects.new(name, data))
        data.sensor_width = 36.0
        last = None
        for t, pos, look, fov in keys:
            cam.location = b(pos)
            turn = (b(look) - b(pos)).to_track_quat('-Z', 'Y')
            cam.rotation_euler = turn.to_euler('XYZ', last) if last else turn.to_euler('XYZ')
            last = cam.rotation_euler.copy()
            data.lens = data.sensor_width / (2 * (16 / 9) * math.tan(math.radians(fov) / 2))
            cam.keyframe_insert("location", frame=frame(t))
            cam.keyframe_insert("rotation_euler", frame=frame(t))
            data.keyframe_insert("lens", frame=frame(t))
        marker = self.scene.timeline_markers.new(name, frame=frame(keys[0][0] if cut is None else cut))
        marker.camera = cam
        if self.scene.camera is None:
            self.scene.camera = cam
        return cam

    # actor keys: (seconds, position, yaw[, nose-up pitch]); shown: [(seconds, bool)]
    def actor(self, name, keys, model="", objek="", scale=1.0, shown=None, linear=False, preview=None):
        empty = self.link(bpy.data.objects.new("Peran_" + name, None))
        empty.empty_display_size = 0.35
        empty.empty_display_type = 'ARROWS'
        empty["model"], empty["objek"] = model, objek
        empty.scale = (scale, scale, scale)
        for key in keys:
            t, pos, yaw = key[:3]
            pitch = key[3] if len(key) > 3 else 0.0
            empty.location = b(pos)
            empty.rotation_euler = (math.radians(-pitch), 0.0, math.radians(-yaw))
            empty.keyframe_insert("location", frame=frame(t))
            empty.keyframe_insert("rotation_euler", frame=frame(t))
        if linear:
            self.straighten(empty)

        child = None
        col = preview_collection(preview or model or objek)
        if col is not None:
            child = self.link(bpy.data.objects.new("Pratinjau_" + name, None))
            child.instance_type, child.instance_collection = 'COLLECTION', col
            child.parent = empty
            child.location = -Vector(tuple(col.get("dl_offset", (0.0, 0.0, 0.0))))
            child.hide_select = True
        for t, on in shown or ():
            for ob in (empty, child):
                if ob is None:
                    continue
                ob.hide_render = ob.hide_viewport = not on
                ob.keyframe_insert("hide_render", frame=frame(t))
                ob.keyframe_insert("hide_viewport", frame=frame(t))
        return empty

    def straighten(self, ob):
        """Even speed over the ground; the height keeps its smooth curve (a leap, not a lift)."""
        for layer in ob.animation_data.action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for curve in bag.fcurves:
                        if curve.data_path != "location":
                            continue
                        points = curve.keyframe_points
                        if curve.array_index < 2:
                            for k in points:
                                k.interpolation = 'LINEAR'
                        elif len(points) > 1:
                            for k in (points[0], points[-1]):
                                k.handle_left_type = k.handle_right_type = 'VECTOR'
                            curve.update()

    def leap(self, name, model, start, top, end, t0, t1, scale):
        """A dolphin or fish breaking the surface: nose up, over, nose down; hidden before and after."""
        yaw = math.degrees(math.atan2(end[0] - start[0], end[2] - start[2]))
        mid = (t0 + t1) / 2
        self.actor(name, [(t0, start, yaw, 55.0), (mid, top, yaw, 0.0), (t1, end, yaw, -55.0)], model=model,
                   scale=scale, shown=[(0.0, False), (t0, True), (t1, False)], linear=True)

    # lamp keys: (seconds, position, looked-at point, power)
    def lamp(self, name, kind, color, keys, jarak=14.0, sudut=40.0):
        data = bpy.data.lights.new("Lampu_" + name, 'SPOT' if kind == "spot" else 'POINT')
        data.color = color
        if kind == "spot":
            data.spot_size = math.radians(sudut)
        lamp = self.link(bpy.data.objects.new("Lampu_" + name, data))
        lamp["jarak"] = jarak
        for t, pos, look, power in keys:
            lamp.location = b(pos)
            lamp.rotation_euler = (b(look) - b(pos)).to_track_quat('-Z', 'Y').to_euler()
            data.energy = power * 20.0
            lamp.keyframe_insert("location", frame=frame(t))
            lamp.keyframe_insert("rotation_euler", frame=frame(t))
            data.keyframe_insert("energy", frame=frame(t))
        return lamp

    def gesture(self, t, actor, clip):
        self.scene.timeline_markers.new(f"gerak {actor} {clip}", frame=frame(t))

    def sound(self, t, sfx):
        self.scene.timeline_markers.new(f"suara {sfx}", frame=frame(t))


def stand(pos, yaw, until=0.0):
    return [(until, pos, yaw)]


# ------------------------------------------------------------------------------------------------ the endings
QUIET_DOCK = "NPC_Darma,Boat_Penadah_Darma,FishermenTraffic"


def ending_a(name):
    s = Stage(name, 11.0, jam=6.6, sembunyikan=QUIET_DOCK)
    raka, laras = (-0.55, DECK, 24.2), (0.50, DECK, 24.2)
    s.camera("A_serah", [(0.0, (0.35, 2.50, 20.7), (-0.02, 2.05, 24.2), 34), (4.8, (0.2, 2.42, 21.3), (-0.02, 2.08, 24.2), 34)])
    s.camera("A_lumba", [(4.8, (0.6, 3.05, 20.5), (3.0, 1.6, 34.0), 42), (11.0, (0.9, 3.5, 19.8), (4.0, 1.5, 35.0), 42)])
    s.actor("raka", [(0.0, raka, 90), (5.4, raka, 90), (6.4, raka, 35)], model="NPC_Raka")
    s.actor("larasati", [(0.0, laras, -90), (5.6, laras, -90), (6.6, laras, 30)], objek="NPC_Larasati", preview="NPC_Larasati")
    # the certificate rides in Larasati's hands, then passes into Raka's; kept just on the camera's side of all four
    # hands so that none of them pokes through the sheet
    s.actor("sertifikat", [(1.9, (0.19, 2.04, 23.95), 180), (2.3, (0.05, 2.18, 23.95), 180), (2.7, (0.00, 2.22, 23.95), 180),
                           (3.5, (0.00, 2.22, 23.95), 180), (4.0, (-0.07, 2.23, 23.94), 180)],
            model="Prop_Sertifikat", scale=0.9, shown=[(0.0, False), (1.9, True), (4.8, False)])
    s.gesture(1.5, "larasati", "serahkan")
    s.gesture(2.4, "raka", "serahkan")
    s.sound(3.6, "Success")
    s.gesture(6.6, "raka", "lambai")
    s.gesture(7.0, "larasati", "tunjuk")
    for i, (start, top, end, t0) in enumerate((
            ((5.4, -0.9, 29.5), (7.0, 1.9, 30.2), (8.6, -0.9, 30.9), 5.2),
            ((6.6, -0.9, 32.5), (8.4, 2.3, 33.2), (10.2, -0.9, 33.9), 6.4),
            ((4.8, -0.9, 27.4), (6.2, 1.5, 28.0), (7.6, -0.9, 28.6), 7.8),
            ((5.8, -0.9, 31.0), (7.4, 1.8, 31.7), (9.0, -0.9, 32.4), 9.0))):
        s.leap(f"lumba{i + 1}", "Fauna_LumbaLumba", start, top, end, t0, t0 + 1.7, 2.4)
        s.sound(t0 + 1.6, "Splash")


def ending_a_2(name):
    s = Stage(name, 7.0, lokasi="CoralReefScene", jam=9.0, suasana="karang_hidup",
              sembunyikan="FishermenTraffic,PatrolBoat_PSDKP,KM_HARAPAN_II")
    s.camera("A2_karang", [(0.0, (1.5, -2.2, 5.0), (8.0, -3.3, 13.0), 48), (7.0, (4.0, -2.3, 8.0), (9.0, -3.1, 15.0), 48)])
    s.actor("penyu", [(0.0, (8.2, -2.1, 9.4), -53), (7.0, (4.8, -1.9, 12.0), -53)], model="Fish_Penyu", scale=1.1, linear=True)
    for i, (model, lift, lag, scale) in enumerate((("Fish_Napoleon", 0.0, 0.0, 0.8), ("Fish_Kakatua", 0.55, 0.9, 0.55),
                                                   ("Fish_Kerapu", 0.15, 1.7, 0.6))):
        start, end = (4.9 - 0.8 * lag, -1.8 + lift, 14.3 + 0.6 * lag), (9.1 - 0.8 * lag, -1.75 + lift, 11.15 + 0.6 * lag)
        s.actor(f"ikan{i + 1}", [(0.0, start, 127), (7.0, end, 127)], model=model, scale=scale, linear=True)


def ending_b(name):
    s = Stage(name, 12.0, jam=16.4, sembunyikan=QUIET_DOCK)
    raka, sabar = (-0.62, DECK, 24.2), (0.58, DECK, 24.2)
    s.camera("B_bersih", [(0.0, (0.15, 2.85, 20.4), (0.0, 1.55, 24.2), 42), (6.5, (0.05, 2.7, 20.9), (0.0, 1.6, 24.2), 42)])
    s.camera("B_ikan", [(6.5, (-2.0, 3.05, 21.0), (5.4, 1.0, 27.2), 42), (12.0, (-2.8, 3.8, 20.3), (5.4, 0.8, 27.5), 42)])
    s.actor("raka", [(0.0, raka, 90), (6.6, raka, 90), (7.6, raka, 70)], model="NPC_Raka")
    s.actor("sabar", [(0.0, sabar, -90), (6.8, sabar, -90), (7.8, sabar, 66)], objek="NPC_PakSabar", preview="NPC_PakSabar")
    spots = ((-1.35, DECK, 23.1), (1.35, DECK, 23.2), (-0.1, DECK, 25.4), (2.3, DECK, 24.8))  # clear of the bollard and the plank gap
    for i, (spot, gone) in enumerate(zip(spots, (1.6, 2.8, 4.0, 5.2))):
        s.actor(f"sampah{i + 1}", stand(spot, 40 * i), model="Trash", shown=[(0.0, True), (gone, False)])
        s.sound(gone, "TrashPickup")
    s.gesture(0.4, "sabar", "tunjuk")
    s.gesture(1.4, "raka", "angguk")
    s.gesture(2.6, "raka", "sodorkan")
    s.gesture(4.4, "sabar", "angguk")
    s.gesture(7.8, "sabar", "bicara1")
    s.gesture(8.6, "raka", "angguk")
    fish = ("Fish_EkorKuning", "Fish_Kembung", "Fish_Tongkol") * 3
    for i, model in enumerate(fish):
        x, z, t0 = 4.8 + 0.42 * i, 25.0 + 1.4 * (i * 2 % 3), 6.8 + 0.45 * i
        # across the view, so the fish show their flank
        s.leap(f"ikan{i + 1}", model, (x, -0.6, z + 0.6), (x + 0.55, 1.6, z), (x + 1.1, -0.6, z - 0.6), t0, t0 + 1.2, 1.3)
        s.sound(t0 + 1.15, "Splash")


def ending_c(name):
    s = Stage(name, 7.0, lokasi="CoralReefScene", jam=17.0, cuaca="angin", suasana="karang_mati",
              sembunyikan="FishermenTraffic,PatrolBoat_PSDKP,KM_HARAPAN_II")
    s.camera("C_mati", [(0.0, (-12.5, -1.7, 2.5), (-8.4, -3.8, 9.6), 48), (7.0, (-10.4, -1.9, 4.4), (-7.8, -3.8, 10.6), 48)])
    for i, (x, y, z) in enumerate(((-9.6, -2.3, 6.8), (-8.4, -3.0, 6.0), (-10.8, -2.9, 8.4), (-7.6, -2.5, 8.2),
                                   (-9.0, -3.2, 9.4))):
        s.actor(f"sampah{i + 1}", [(0.0, (x, y, z), 50 * i, 12.0), (7.0, (x + 0.25, y - 0.45, z - 0.2), 50 * i + 35, -15.0)],
                model="Trash", scale=1.6, linear=True)
    s.actor("jaring", stand((-9.0, -3.68, 10.5), 25), model="Prop_GhostNet")  # on a flat patch of sand


def ending_c_2(name):
    s = Stage(name, 6.0, jam=17.4, cuaca="angin",
              sembunyikan=QUIET_DOCK + ",NPC_PakSabar")
    s.camera("C2_tutup", [(0.0, (11.4, 2.55, -5.6), (10.4, 1.85, -11.0), 40), (6.0, (11.1, 2.4, -6.9), (10.3, 1.85, -11.0), 40)])
    s.actor("sari", stand((9.4, 1.05, -11.0), 15), objek="NPC_MbakSari", preview="NPC_MbakSari")
    s.actor("papan", stand((11.2, 1.02, -10.7), 5), model="Prop_PapanTutup")
    s.gesture(1.0, "sari", "geleng")
    s.gesture(3.2, "sari", "cemas")


def ending_d(name):
    s = Stage(name, 11.0, jam=21.0, cuaca="angin", sembunyikan=QUIET_DOCK)
    raka, laras = (-0.6, DECK, 25.4), (0.75, DECK, 24.8)
    s.camera("D_datang", [(0.0, (-3.6, 3.0, 22.6), (3.5, 1.4, 35.0), 44), (5.4, (-3.1, 2.8, 23.2), (0.5, 1.6, 34.0), 44)])
    s.camera("D_disita", [(5.4, (1.7, 2.55, 28.3), (-0.05, 2.15, 25.2), 38), (11.0, (0.9, 2.5, 28.0), (-0.3, 2.2, 25.2), 38)])
    s.actor("raka", stand(raka, 5), model="NPC_Raka")
    s.actor("larasati", stand(laras, -45), objek="NPC_Larasati", preview="NPC_Larasati")
    path = [(0.0, (19.0, 0.0, 36.6), -90), (2.5, (8.0, 0.0, 36.6), -90), (5.0, (1.0, 0.0, 36.6), -90)]
    s.actor("patroli", path, objek="PatrolBoat_PSDKP", preview="PatrolBoat_PSDKP")

    def riding(offset):
        return lambda t, x: (x + offset[0], offset[1], 36.6 + offset[2])

    for lamp_name, color, offset, phase in (("merah", (1.0, 0.08, 0.05), (0.7, 3.0, 0.0), 0),
                                           ("biru", (0.08, 0.2, 1.0), (-0.7, 3.0, 0.0), 1)):
        at = riding(offset)
        keys = []
        for i in range(int(11.0 / 0.35) + 1):
            t = i * 0.35
            x = 19.0 - 11.0 * t / 2.5 if t < 2.5 else max(1.0, 8.0 - 7.0 * (t - 2.5) / 2.5)
            p = at(t, x)
            keys.append((t, p, (p[0], 0.0, p[2]), 14.0 if i % 2 == phase else 0.0))
        s.lamp(lamp_name, "point", color, keys, jarak=16.0)
    s.lamp("sorot", "spot", (1.0, 0.97, 0.88),
           [(0.0, (15.5, 3.1, 36.0), (6.0, 0.0, 31.0), 0.0), (2.0, (7.0, 3.1, 36.0), (2.0, 0.5, 31.6), 60.0),
            (5.0, (-2.0, 3.2, 35.9), (0.0, 1.2, 31.6), 60.0), (6.2, (-1.0, 3.4, 35.9), (-0.6, 2.0, 25.4), 60.0),
            (11.0, (-1.0, 3.4, 35.9), (-0.6, 2.0, 25.4), 60.0)], jarak=26.0, sudut=26.0)
    s.sound(0.4, "Alarm")
    s.sound(2.6, "Alarm")
    s.gesture(3.0, "raka", "cemas")
    s.gesture(5.8, "larasati", "tunjuk")
    s.gesture(7.8, "raka", "geleng")
    s.gesture(8.2, "larasati", "silang")


SCENES = {"ENDING_A": ending_a, "ENDING_A_2": ending_a_2, "ENDING_B": ending_b, "ENDING_C": ending_c,
          "ENDING_C_2": ending_c_2, "ENDING_D": ending_d}


def remove_scene(scene):
    for ob in list(scene.collection.objects):
        data = ob.data
        kind = ob.type
        bpy.data.objects.remove(ob)
        if data is not None and data.users == 0:
            (bpy.data.cameras if kind == 'CAMERA' else bpy.data.lights if kind == 'LIGHT' else bpy.data.meshes).remove(data)
    bpy.data.scenes.remove(scene)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    replace = set(argv[argv.index("--ganti") + 1:]) if "--ganti" in argv else set()
    made = []
    for key, build in SCENES.items():
        name = "Adegan_" + key
        if name in bpy.data.scenes:
            if key not in replace:
                print("[DL] sudah ada, tidak diubah:", name)
                continue
            remove_scene(bpy.data.scenes[name])
        build(name)
        made.append(key)
    if made:
        bpy.ops.wm.save_mainfile(compress=True)
    print("[DL] adegan dibuat:", ", ".join(made) or "-")


if __name__ == "__main__":
    main()
