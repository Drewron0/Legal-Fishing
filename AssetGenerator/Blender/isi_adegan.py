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
    "KM_HARAPAN_II": ("Boat_KMHarapanII", "DL_boat"),
    "Trawler_Pukat": ("Patrol_And_Trawler_Boats", "DL_perahu_jaring"),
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
    def __init__(self, name, seconds, lokasi="DockScene", jam=8.0, cuaca="cerah", suasana="", sembunyikan="", ombak=0.0):
        self.scene = bpy.data.scenes.new(name)
        sc = self.scene
        sc.render.fps, sc.render.fps_base = FPS, 1.0
        sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
        sc.frame_start, sc.frame_end = 1, frame(seconds)
        sc["lokasi"], sc["jam"], sc["cuaca"] = lokasi, jam, cuaca
        sc["suasana"], sc["sembunyikan"] = suasana, sembunyikan
        sc["ombak"] = ombak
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

    def effect(self, t, actor, vfx):
        self.scene.timeline_markers.new(f"efek {actor} {vfx}", frame=frame(t))

    def spot(self, name, pos):
        """A place for effects: an actor that is never shown."""
        self.actor(name, stand(pos, 0), model="Trash", shown=[(0.0, False)])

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


# ------------------------------------------------------------------------------------------------ events at sea
# The player's boat is borrowed and put at a known spot (bow towards +z, cabin aft); afterwards it is back where it was.
# Where one can stand or lay something aboard (x, y, z from the boat): the bow bench (0, 0.32, 1.5) and the top of the
# fish hold (0, 0.64, 0.4).
SEA_HIDDEN = "FishermenTraffic,PatrolBoat_PSDKP"
REEF_BOAT = (0.0, 0.0, -4.0)
SEA_BOAT = (0.0, 0.0, 0.0)
# the borrowed boat does not ride the waves, so they are kept below its gunwale
REEF_WAVES, SEA_WAVES = 0.5, 0.25


def aboard(boat, x, y, z):
    return (boat[0] + x, boat[1] + y, boat[2] + z)


def boat_at(stage, spot):
    stage.actor("perahu", stand(spot, 0), objek="KM_HARAPAN_II", preview="KM_HARAPAN_II")


def turtle_blast(name):
    s = Stage(name, 5.0, lokasi="CoralReefScene", jam=14.0, sembunyikan=SEA_HIDDEN, ombak=REEF_WAVES)
    s.camera("P_dentum", [(0.0, (-3.6, 3.3, -8.4), (5.0, 0.8, 14.0), 46), (5.0, (-3.0, 3.1, -7.2), (11.0, 0.8, 18.0), 44)])
    boat_at(s, REEF_BOAT)
    s.actor("raka", stand(aboard(REEF_BOAT, 0.0, 0.32, 1.5), 25), model="NPC_Raka")
    s.actor("pukat", [(0.0, (9.0, 0.0, 19.0), 60), (5.0, (24.0, 0.0, 28.0), 60)], objek="Trawler_Pukat",
            preview="Trawler_Pukat", linear=True)
    s.spot("ledakan", (5.0, 0.1, 14.0))
    s.effect(0.5, "ledakan", "Explosion")
    s.effect(0.8, "ledakan", "Splash")
    s.effect(1.1, "ledakan", "Smoke")
    s.sound(0.5, "Explosion")
    s.gesture(1.0, "raka", "cemas")
    s.sound(2.2, "Engine")


NET = (0.5, -5.88, 5.2)  # the ghost net lies on a bare patch of sand, where the sun still reaches it


def turtle_caught(name):
    s = Stage(name, 5.0, lokasi="CoralReefScene", jam=14.0, suasana="karang_hidup", sembunyikan=SEA_HIDDEN)
    s.camera("P_jerat", [(0.0, (-1.9, -3.9, 2.2), (0.4, -5.6, 5.1), 42), (5.0, (-1.2, -4.2, 2.8), (0.4, -5.55, 5.1), 38)])
    s.actor("jaring", [(0.0, NET, 15)], model="Prop_GhostNet")
    keys = []
    for i in range(11):
        t, side = i * 0.5, (-1) ** i
        keys.append((t, (0.4 + 0.07 * side, -5.42 + 0.05 * side, 5.1), 100 + 16 * side, 9.0 * side))
    s.actor("penyu", keys, model="Fish_Penyu", scale=0.9)
    for t in (0.4, 1.8, 3.2):
        s.effect(t, "penyu", "Bubbles")
    s.sound(0.4, "LineTension")


def turtle_freed(name):
    s = Stage(name, 6.0, lokasi="CoralReefScene", jam=14.0, suasana="karang_hidup", sembunyikan=SEA_HIDDEN)
    s.camera("P_bebas", [(0.0, (-2.0, -3.9, 2.0), (0.6, -5.4, 5.1), 44), (6.0, (-1.4, -3.4, 2.2), (4.6, -3.6, 8.0), 44)])
    s.actor("jaring", [(0.0, NET, 15)], model="Prop_GhostNet")
    s.actor("penyu", [(0.0, (0.4, -5.42, 5.1), 100, 0.0), (1.2, (1.0, -5.1, 4.9), 75, 18.0), (3.0, (2.8, -4.2, 5.9), 52, 26.0),
                      (6.0, (6.6, -2.8, 9.4), 46, 12.0)], model="Fish_Penyu", scale=0.9)
    s.effect(1.0, "penyu", "Bubbles")
    s.effect(2.6, "penyu", "Bubbles")
    s.sound(1.2, "Success")


def turtle_smuggled(name):
    s = Stage(name, 5.5, lokasi="CoralReefScene", jam=17.6, cuaca="angin", sembunyikan="FishermenTraffic",
              ombak=REEF_WAVES)
    s.camera("P_palka", [(0.0, (2.7, 2.7, -5.6), (0.0, 0.9, -3.2), 40), (5.5, (2.3, 2.4, -5.0), (-0.1, 1.1, -2.9), 36)])
    boat_at(s, REEF_BOAT)
    s.actor("raka", stand(aboard(REEF_BOAT, 0.0, 0.32, 1.5), 180), model="NPC_Raka")
    s.actor("penyu", stand(aboard(REEF_BOAT, 0.05, 0.68, 0.4), 80), model="Fish_Penyu", scale=0.65)
    s.actor("patroli", [(0.0, (-40.0, 0.0, 30.0), 95), (5.5, (-30.0, 0.0, 29.0), 95)], objek="PatrolBoat_PSDKP",
            preview="PatrolBoat_PSDKP", linear=True)
    s.gesture(0.5, "raka", "cemas")
    s.gesture(3.3, "raka", "geleng")
    s.sound(2.0, "Alarm")


def shark_hooked(name):
    s = Stage(name, 7.0, lokasi="OpenSeaScene", jam=10.5, cuaca="angin", sembunyikan=SEA_HIDDEN, ombak=SEA_WAVES)
    # from beyond the shark, back towards the boat: the fish in front, Raka facing it
    s.camera("P_tarik", [(0.0, (-7.6, 2.3, -0.4), (-2.4, 0.5, 2.6), 46), (7.0, (-6.6, 1.8, 0.2), (-2.6, 0.4, 2.7), 42)])
    boat_at(s, SEA_BOAT)
    s.actor("raka", stand(aboard(SEA_BOAT, 0.0, 0.32, 1.5), -68), model="NPC_Raka")
    s.actor("hiu", [(0.0, (-4.6, -0.1, 3.6), 150, 0.0), (1.2, (-3.4, 0.25, 2.4), 215, 22.0), (2.4, (-4.2, -0.15, 1.4), 300, -10.0),
                    (3.8, (-4.9, 0.35, 3.0), 395, 28.0), (5.2, (-3.5, -0.1, 3.8), 470, -6.0), (7.0, (-3.3, 0.15, 2.6), 540, 10.0)],
            model="Fish_HiuMartil", scale=1.5)
    for t in (1.1, 3.7, 6.7):
        s.effect(t, "hiu", "Splash")
        s.sound(t, "Splash")
    s.sound(0.3, "LineTension")
    s.sound(2.4, "ReelTick")
    s.gesture(3.9, "raka", "cemas")


def shark_released(name):
    s = Stage(name, 5.5, lokasi="OpenSeaScene", jam=10.5, sembunyikan=SEA_HIDDEN, ombak=SEA_WAVES)
    # from the side, so the shark crosses the picture and shows its flank
    s.camera("P_lepas", [(0.0, (-9.0, -0.9, -0.6), (-5.8, -1.3, 3.6), 46), (5.5, (-10.0, -1.2, 0.4), (-10.0, -1.9, 6.2), 44)])
    s.actor("hiu", [(0.0, (-4.2, -1.1, 2.6), -62, -4.0), (5.5, (-12.0, -2.4, 7.0), -60, -8.0)], model="Fish_HiuMartil",
            scale=1.5, linear=True)
    for i, (dx, dy, dz) in enumerate(((1.4, 0.5, 2.2), (0.4, -0.7, 3.0), (2.4, -0.2, 3.4))):
        s.actor(f"ikan{i + 1}", [(0.0, (-7.0 + dx, -1.6 + dy, 3.0 + dz), -62), (5.5, (-11.0 + dx, -1.7 + dy, 5.2 + dz), -62)],
                model="Fish_Tongkol", scale=0.8, linear=True)
    s.effect(0.2, "hiu", "Bubbles")
    s.sound(1.0, "Success")


def shark_kept(name):
    s = Stage(name, 5.0, lokasi="OpenSeaScene", jam=16.8, cuaca="angin", sembunyikan=SEA_HIDDEN, ombak=SEA_WAVES)
    s.camera("P_geladak", [(0.0, (2.7, 2.7, -1.6), (0.0, 0.9, 0.8), 42), (5.0, (2.3, 2.4, -1.0), (-0.1, 1.1, 1.1), 38)])
    boat_at(s, SEA_BOAT)
    s.actor("raka", stand(aboard(SEA_BOAT, 0.0, 0.32, 1.5), 180), model="NPC_Raka")
    s.actor("hiu", [(0.0, aboard(SEA_BOAT, 0.1, 0.89, 0.4), 88), (0.4, aboard(SEA_BOAT, 0.1, 0.96, 0.4), 97),
                    (0.8, aboard(SEA_BOAT, 0.1, 0.89, 0.4), 88), (1.6, aboard(SEA_BOAT, 0.1, 0.89, 0.4), 90)],
            model="Fish_HiuMartil", scale=0.85)
    s.gesture(1.2, "raka", "geleng")
    s.gesture(3.2, "raka", "silang")
    s.sound(0.4, "Fail")


# ------------------------------------------------------------------------------------------------ the Day 6 climax
def flashers(stage, where, seconds, power=14.0):
    """Red and blue lamps that blink on a patrol boat; where(t) = (x, z) of the boat."""
    for name, color, side, phase in (("merah", (1.0, 0.08, 0.05), 0.7, 0), ("biru", (0.08, 0.2, 1.0), -0.7, 1)):
        keys = []
        for i in range(int(seconds / 0.35) + 1):
            x, z = where(i * 0.35)
            pos = (x + side, 3.0, z)
            keys.append((i * 0.35, pos, (pos[0], 0.0, z), power if i % 2 == phase else 0.0))
        stage.lamp(name, "point", color, keys, jarak=16.0)


def along(start, end, seconds):
    """(x, z) on a straight run."""
    return lambda t: (start[0] + (end[0] - start[0]) * min(1.0, t / seconds),
                      start[1] + (end[1] - start[1]) * min(1.0, t / seconds))


def darma_caught(name):
    s = Stage(name, 6.5, lokasi="CoralReefScene", jam=18.4, cuaca="badai", ombak=0.35, sembunyikan="FishermenTraffic")
    s.camera("K_cegat", [(0.0, (-3.4, 3.4, -9.0), (2.0, 1.0, 17.0), 46), (6.5, (-2.6, 3.2, -7.4), (4.0, 1.2, 18.0), 42)])
    boat_at(s, REEF_BOAT)
    s.actor("raka", stand(aboard(REEF_BOAT, 0.0, 0.32, 1.5), 15), model="NPC_Raka")
    s.actor("pukat", [(0.0, (5.0, 0.0, 17.0), 95), (3.0, (8.5, 0.0, 17.4), 95), (6.5, (9.2, 0.0, 17.5), 95)],
            objek="Trawler_Pukat", preview="Trawler_Pukat")
    start, end = (-20.0, 24.5), (-3.0, 22.0)
    s.actor("patroli", [(0.0, (start[0], 0.0, start[1]), 99), (4.5, (end[0], 0.0, end[1]), 99)], objek="PatrolBoat_PSDKP",
            preview="PatrolBoat_PSDKP", linear=True)
    run = along(start, end, 4.5)
    flashers(s, run, 6.5)
    keys = []
    for i in range(14):
        x, z = run(i * 0.5)
        keys.append((i * 0.5, (x, 3.4, z), (8.8, 1.0, 17.4), 450.0 if i > 1 else 0.0))
    s.lamp("sorot", "spot", (1.0, 0.97, 0.88), keys, jarak=40.0, sudut=26.0)
    s.lamp("isi", "point", (0.55, 0.7, 1.0), [(0.0, (-1.5, 4.0, -4.0), (0.0, 0.0, -2.0), 14.0)], jarak=12.0)
    s.sound(0.3, "Engine")
    s.sound(1.2, "Alarm")
    s.sound(3.6, "Alarm")
    s.gesture(3.2, "raka", "tunjuk")


def reef_raked(name):
    s = Stage(name, 5.0, lokasi="CoralReefScene", jam=16.0, cuaca="angin", ombak=0.5, sembunyikan=SEA_HIDDEN)
    s.camera("K_pukat", [(0.0, (-3.6, 3.3, -8.4), (3.0, 0.8, 14.0), 46), (5.0, (-3.0, 3.1, -7.2), (6.0, 0.8, 15.0), 42)])
    boat_at(s, REEF_BOAT)
    s.actor("raka", stand(aboard(REEF_BOAT, 0.0, 0.32, 1.5), 25), model="NPC_Raka")
    s.actor("pukat", [(0.0, (1.0, 0.0, 19.0), 95), (5.0, (12.0, 0.0, 20.0), 95)], objek="Trawler_Pukat",
            preview="Trawler_Pukat", linear=True)
    s.sound(0.4, "Engine")
    s.gesture(1.2, "raka", "silang")


def reef_raked_2(name):
    s = Stage(name, 6.0, lokasi="CoralReefScene", jam=16.0, cuaca="angin", suasana="karang_mati", sembunyikan=SEA_HIDDEN)
    s.camera("K_garuk", [(0.0, (-2.6, -3.6, 0.8), (0.0, -5.5, 5.2), 46), (6.0, (-0.8, -3.9, 1.4), (1.4, -5.5, 5.6), 44)])
    # the net is hauled over the bare sand, tearing up silt and sending the fish off
    s.actor("jaring", [(0.0, (-0.5, -5.68, 5.0), 15), (6.0, (2.2, -5.68, 5.9), 35)], model="Prop_GhostNet", scale=1.5,
            linear=True)
    for i, (model, start, end) in enumerate((("Fish_Kakatua", (0.6, -4.9, 5.4), (5.4, -4.2, 8.0)),
                                             ("Fish_Kerapu", (1.4, -5.2, 4.4), (6.0, -4.8, 5.8)),
                                             ("Fish_Napoleon", (0.2, -4.5, 6.4), (4.2, -3.6, 10.0)))):
        yaw = math.degrees(math.atan2(end[0] - start[0], end[2] - start[2]))
        s.actor(f"ikan{i + 1}", [(0.0, start, yaw), (6.0, end, yaw)], model=model, scale=0.6, linear=True)
    s.lamp("isi", "point", (0.75, 0.95, 0.85), [(0.0, (-1.0, -4.0, 3.8), (0.0, -6.0, 5.0), 10.0),
                                               (6.0, (1.4, -4.0, 4.6), (2.0, -6.0, 6.0), 10.0)], jarak=7.0)
    for t in (0.3, 1.5, 2.7, 3.9):
        s.effect(t, "jaring", "Smoke")
        s.effect(t + 0.5, "jaring", "Bubbles")
    s.sound(0.4, "LineTension")
    s.sound(3.0, "Fail")


def evidence_handed(name):
    s = Stage(name, 6.5, jam=7.2, sembunyikan=QUIET_DOCK)
    raka, laras = (-0.55, DECK, 24.2), (0.50, DECK, 24.2)
    s.camera("K_bukti", [(0.0, (-0.9, 2.55, 20.8), (0.0, 2.0, 24.2), 36), (6.5, (-0.4, 2.45, 21.5), (0.0, 2.05, 24.2), 34)])
    s.actor("raka", stand(raka, 90), model="NPC_Raka")
    s.actor("larasati", stand(laras, -90), objek="NPC_Larasati", preview="NPC_Larasati")
    # the folder rides in Raka's hands, then passes to Larasati's; like the certificate it stays clear of all four hands
    s.actor("berkas", [(1.9, (-0.19, 2.04, 23.95), 180), (2.3, (-0.05, 2.18, 23.95), 180), (2.7, (0.00, 2.22, 23.95), 180),
                       (3.5, (0.00, 2.22, 23.95), 180), (4.0, (0.07, 2.23, 23.94), 180)],
            model="Prop_Sertifikat", scale=0.7, shown=[(0.0, False), (1.9, True), (4.9, False)])
    s.gesture(1.5, "raka", "serahkan")
    s.gesture(2.4, "larasati", "serahkan")
    s.sound(3.6, "Success")
    s.gesture(5.0, "larasati", "angguk")
    s.gesture(5.2, "raka", "angguk")


def blockade_run(name):
    s = Stage(name, 6.0, lokasi="OpenSeaScene", jam=18.4, cuaca="angin", ombak=SEA_WAVES, sembunyikan="FishermenTraffic")
    # side on, so the chase reads: the patrol behind (left), Raka pulling away (right)
    s.camera("K_terobos", [(0.0, (15.0, 4.5, -10.0), (-3.0, 1.0, -11.0), 44), (6.0, (15.0, 4.5, 8.0), (-3.0, 1.0, 6.0), 44)])
    boat = along((0.0, -6.0), (0.0, 10.0), 6.0)
    s.actor("perahu", [(0.0, (0.0, 0.0, -6.0), 0), (6.0, (0.0, 0.0, 10.0), 0)], objek="KM_HARAPAN_II",
            preview="KM_HARAPAN_II", linear=True)
    s.actor("raka", [(0.0, (0.0, 0.32, -4.5), 0), (6.0, (0.0, 0.32, 11.5), 0)], model="NPC_Raka", linear=True)
    chase = along((-9.0, -20.0), (-6.0, 2.0), 6.0)
    s.actor("patroli", [(0.0, (-9.0, 0.0, -20.0), 8), (6.0, (-6.0, 0.0, 2.0), 8)], objek="PatrolBoat_PSDKP",
            preview="PatrolBoat_PSDKP", linear=True)
    flashers(s, chase, 6.0)
    keys = []
    for i in range(13):
        t = i * 0.5
        (px, pz), (bx, bz) = chase(t), boat(t)
        keys.append((t, (px, 3.4, pz), (bx, 1.2, bz + 1.5), 380.0 if i > 2 else 0.0))
    s.lamp("sorot", "spot", (1.0, 0.97, 0.88), keys, jarak=44.0, sudut=24.0)
    s.sound(0.3, "Engine")
    s.sound(1.5, "Alarm")
    s.sound(3.8, "Alarm")
    s.gesture(2.0, "raka", "cemas")


SCENES = {"darma_arrested": darma_caught, "betrayed_reef_day6": reef_raked, "betrayed_reef_day6_2": reef_raked_2,
          "whistleblower_redemption": evidence_handed, "ran_blockade_day6": blockade_run,
          "ENDING_A": ending_a, "ENDING_A_2": ending_a_2, "ENDING_B": ending_b, "ENDING_C": ending_c,
          "ENDING_C_2": ending_c_2, "ENDING_D": ending_d,
          "DAY3_CORAL_TURTLE_INCIDENT": turtle_blast, "DAY3_CORAL_TURTLE_INCIDENT_2": turtle_caught,
          "saved_hawkbill_turtle": turtle_freed, "smuggled_turtle": turtle_smuggled,
          "DAY5_OPENSEA_HAMMERHEAD_DILEMMA": shark_hooked, "released_hammerhead": shark_released,
          "kept_hammerhead": shark_kept}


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
