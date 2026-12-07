"""
Legal Fishing - ekspor bidikan kamera dan adegan cerita dari Blender/Cerita_Adegan.blend ke Unity.

File itu membawa skrip ini sebagai teks "Ekspor_ke_Unity": tab Scripting -> pilih teksnya -> Run Script (Alt+P).
Tanpa jendela:
  blender -b Blender/Cerita_Adegan.blend --python AssetGenerator/Blender/ekspor_adegan.py

Aturannya:
  * kamera bernama Shot_* yang menjadi anak empty Jangkar_<id> ikut diekspor
  * gerak kamera = keyframe-nya (frame keyframe pertama sampai terakhir); tanpa keyframe = diam
  * properti kamera masuk_detik = lama meluncur masuk ke bidikan itu
  * properti kamera gerak = klip gerak tubuh pembicara (nama Action di Characters_NPC.blend)
  * properti kamera gerak_<nodeId>_<baris> pada Shot_<tokoh> = klip khusus untuk satu baris dialog
Hasilnya My project (1)/Assets/Resources/Story/StoryShots.json.

Adegan diperagakan = Blender Scene bernama Adegan_<id> (pilih di kanan atas jendela Blender):
  * properti Scene: lokasi (scene Unity), jam (0-24), cuaca (cerah/angin/badai), suasana, sembunyikan (nama objek
    Unity dipisah koma), ombak (tinggi ombak, 1 = biasa di tempat itu; kosong atau 0 = ikut cuaca. Perahu di adegan
    diam, jadi ombak tinggi akan menembus geladaknya)
  * kamera berpindah lewat marker timeline yang diikat ke kamera (Marker > Bind Camera to Markers)
  * empty Peran_<nama> dengan properti model (nama prefab) atau objek (objek yang sudah ada di scene Unity);
    keyframe = gerak, hide_render (ikon kamera di Outliner) = muncul atau hilang
  * marker bernama "gerak <nama peran> <klip>", "efek <nama peran> <VfxType>" atau "suara <SfxType>"
  * lampu bernama Lampu_* (point atau spot), warna dan daya boleh di-keyframe, properti jarak
Hasilnya Resources/Story/Adegan/<id>.json. Skrip ini tidak mengubah .blend.
"""
import bpy, json, math, os
from mathutils import Vector


def out_path():
    if os.environ.get("DL_EXPORT_DIR"):  # testing only
        return os.path.join(os.environ["DL_EXPORT_DIR"], "StoryShots.json")
    blend = bpy.data.filepath
    if not blend:
        raise RuntimeError("Simpan file .blend dulu (File > Save) supaya folder Unity bisa ditemukan.")
    root = os.path.abspath(os.path.join(os.path.dirname(blend), ".."))
    folder = os.path.join(root, "My project (1)", "Assets", "Resources", "Story")
    if not os.path.isdir(folder):
        raise RuntimeError("Folder Unity tidak ditemukan: " + folder)
    return os.path.join(folder, "StoryShots.json")


def unity(v):
    """Blender (x, y, z) -> Unity (-x, z, -y), the same turn the FBX export makes."""
    return {"x": round(-v.x, 4), "y": round(v.z, 4), "z": round(-v.y, 4)}


def vertical_fov(cam, scene):
    aspect = scene.render.resolution_x / scene.render.resolution_y
    if cam.sensor_fit == 'VERTICAL':
        return math.degrees(2 * math.atan(cam.sensor_height / (2 * cam.lens)))
    return math.degrees(2 * math.atan(cam.sensor_width / (2 * cam.lens) / aspect))


def key_range(ob):
    """First and last keyframe of the camera object and of its lens; None when it does not move."""
    frames = []
    for owner in (ob, ob.data):
        ad = owner.animation_data
        if ad is None or ad.action is None:
            continue
        start, end = ad.action.frame_range
        frames += [start, end]
    if not frames:
        return None
    return int(math.floor(min(frames))), int(math.ceil(max(frames)))


def export_shot(ob, scene):
    anchor = ob.parent
    if anchor is None or not anchor.name.startswith("Jangkar_"):
        raise RuntimeError(ob.name + ": jadikan anak dari empty Jangkar_<tokoh> (pilih kamera, lalu jangkar, Ctrl+P).")
    span = key_range(ob) or (scene.frame_start, scene.frame_start)
    frames = []
    for f in range(span[0], span[1] + 1):
        scene.frame_set(f)
        rel = anchor.matrix_world.inverted() @ ob.matrix_world
        turn = rel.to_3x3().normalized()
        frames.append({
            "p": unity(rel.translation),
            "f": unity(turn @ Vector((0, 0, -1))),  # a Blender camera looks down its own -Z, +Y is up
            "u": unity(turn @ Vector((0, 1, 0))),
            "fov": round(vertical_fov(ob.data, scene), 3),
        })
    return {
        "name": ob.name,
        "anchor": anchor.name[len("Jangkar_"):].split(".")[0],
        "masuk": float(ob.get("masuk_detik", 1.0)),
        "fps": scene.render.fps / scene.render.fps_base,
        "gerak": str(ob.get("gerak", "")).strip(),
        "gerakBaris": [{"baris": k[len("gerak_"):], "gerak": str(ob[k]).strip()}
                       for k in sorted(ob.keys()) if k.startswith("gerak_")],
        "frames": frames,
    }


def pose_axes(matrix, front, up):
    turn = matrix.to_3x3().normalized()
    return unity(turn @ Vector(front)), unity(turn @ Vector(up))


def export_cutscene(scene):
    fps = scene.render.fps / scene.render.fps_base
    step = max(1, int(round(fps / 12.0)))
    marks = sorted(((m.frame, m.camera) for m in scene.timeline_markers if m.camera), key=lambda m: m[0])
    actors = sorted((o for o in scene.objects if o.name.startswith("Peran_")), key=lambda o: o.name)
    lamps = sorted((o for o in scene.objects if o.type == 'LIGHT' and o.name.startswith("Lampu_")), key=lambda o: o.name)
    cams, tracks, lights = [], [[] for _ in actors], [[] for _ in lamps]
    last_cam = None
    with bpy.context.temp_override(scene=scene, view_layer=scene.view_layers[0]):
        for frame in range(scene.frame_start, scene.frame_end + step, step):
            scene.frame_set(frame)
            dg = bpy.context.evaluated_depsgraph_get()
            cam = marks[0][1] if marks else scene.camera
            for at, c in marks:
                if at <= frame:
                    cam = c
            if cam is None:
                raise RuntimeError(scene.name + ": belum ada kamera")
            ev = cam.evaluated_get(dg)
            f, u = pose_axes(ev.matrix_world, (0, 0, -1), (0, 1, 0))
            cams.append({"p": unity(ev.matrix_world.translation), "f": f, "u": u,
                         "fov": round(vertical_fov(ev.data, scene), 3), "potong": last_cam not in (None, cam)})
            last_cam = cam
            for track, ob in zip(tracks, actors):
                ev = ob.evaluated_get(dg)
                f, u = pose_axes(ev.matrix_world, (0, -1, 0), (0, 0, 1))  # models face -Y
                size = ev.matrix_world.to_scale()
                track.append({"p": unity(ev.matrix_world.translation), "f": f, "u": u,
                              "s": {"x": round(size.x, 4), "y": round(size.z, 4), "z": round(size.y, 4)},
                              "tampil": not ev.hide_render})
            for track, ob in zip(lights, lamps):
                ev = ob.evaluated_get(dg)
                c = ev.data.color
                f = pose_axes(ev.matrix_world, (0, 0, -1), (0, 1, 0))[0]
                track.append({"p": unity(ev.matrix_world.translation), "f": f,
                              "warna": {"r": round(c[0], 3), "g": round(c[1], 3), "b": round(c[2], 3), "a": 1},
                              "daya": 0.0 if ev.hide_render else round(ev.data.energy / 20.0, 3)})
        scene.frame_set(scene.frame_start)

    cues = []
    for m in sorted(scene.timeline_markers, key=lambda m: m.frame):
        words = m.name.split()
        at = round((m.frame - scene.frame_start) / fps, 3)
        if len(words) == 3 and words[0] in ("gerak", "efek"):
            cues.append({"detik": at, "jenis": words[0], "peran": words[1], "nilai": words[2]})
        elif len(words) == 2 and words[0] == "suara":
            cues.append({"detik": at, "jenis": "suara", "peran": "", "nilai": words[1]})

    def name_of(ob, prefix):
        return ob.name[len(prefix):].split(".")[0]

    data = {
        "id": scene.name[len("Adegan_"):],
        "lokasi": str(scene.get("lokasi", "DockScene")),
        "jam": float(scene.get("jam", 8.0)),
        "cuaca": str(scene.get("cuaca", "cerah")),
        "suasana": str(scene.get("suasana", "")),
        "sembunyikan": [n.strip() for n in str(scene.get("sembunyikan", "")).split(",") if n.strip()],
        "fps": fps / step,
        "durasi": round((scene.frame_end - scene.frame_start) / fps, 3),
        "kamera": cams,
        "peran": [{"nama": name_of(o, "Peran_"), "model": str(o.get("model", "")), "objek": str(o.get("objek", "")),
                   "jalur": t} for o, t in zip(actors, tracks)],
        "lampu": [{"nama": name_of(o, "Lampu_"), "jenis": "spot" if o.data.type == 'SPOT' else "point",
                   "jarak": float(o.get("jarak", 14.0)),
                   "sudut": round(math.degrees(o.data.spot_size), 1) if o.data.type == 'SPOT' else 0.0,
                   "jalur": t} for o, t in zip(lamps, lights)],
        "tanda": cues,
    }
    if float(scene.get("ombak", 0.0)) > 0.0:
        data["ombak"] = float(scene.get("ombak"))
    return data


def write_json(path, data):
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        json.dump(data, fh, separators=(",", ":"))
        fh.write("\n")


def export_cutscenes(story_folder):
    """One JSON per Adegan_ scene; files of scenes that no longer exist are removed."""
    folder = os.path.join(story_folder, "Adegan")
    scenes = [s for s in bpy.data.scenes if s.name.startswith("Adegan_")]
    if scenes:
        os.makedirs(folder, exist_ok=True)
    names = set()
    for scene in scenes:
        data = export_cutscene(scene)
        names.add(data["id"] + ".json")
        write_json(os.path.join(folder, data["id"] + ".json"), data)
    if os.path.isdir(folder):
        for f in os.listdir(folder):
            if f.endswith(".json") and f not in names:
                os.remove(os.path.join(folder, f))
                if os.path.exists(os.path.join(folder, f + ".meta")):
                    os.remove(os.path.join(folder, f + ".meta"))
    return len(scenes)


def main():
    scene = next(s for s in bpy.data.scenes if not s.name.startswith("Adegan_"))
    back = scene.frame_current
    cams = sorted((o for o in scene.objects if o.type == 'CAMERA' and o.name.startswith("Shot_")), key=lambda o: o.name)
    try:
        with bpy.context.temp_override(scene=scene, view_layer=scene.view_layers[0]):
            shots = [export_shot(o, scene) for o in cams]
    finally:
        scene.frame_set(back)
    path = out_path()
    write_json(path, {"shots": shots})
    scenes = export_cutscenes(os.path.dirname(path))
    msg = "Diekspor ke Unity: %d bidikan, %d adegan" % (len(shots), scenes)
    print("[DL] " + msg)
    if not bpy.app.background:
        try:
            bpy.context.window_manager.popup_menu(lambda self, ctx: self.layout.label(text=msg),
                                                  title="Ekspor ke Unity", icon='EXPORT')
        except Exception:
            pass
    return shots


if __name__ == "__main__":
    main()
