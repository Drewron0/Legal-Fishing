"""
Legal Fishing - ekspor bidikan kamera cerita dari Blender/Cerita_Adegan.blend ke Unity.

File itu membawa skrip ini sebagai teks "Ekspor_ke_Unity": tab Scripting -> pilih teksnya -> Run Script (Alt+P).
Tanpa jendela:
  blender -b Blender/Cerita_Adegan.blend --python AssetGenerator/Blender/ekspor_adegan.py

Aturannya:
  * kamera bernama Shot_* yang menjadi anak empty Jangkar_<id> ikut diekspor
  * gerak kamera = keyframe-nya (frame keyframe pertama sampai terakhir); tanpa keyframe = diam
  * properti kamera masuk_detik = lama meluncur masuk ke bidikan itu
  * properti kamera gerak = klip gerak tubuh pembicara (nama Action di Characters_NPC.blend)
  * properti kamera gerak_<nodeId>_<baris> pada Shot_<tokoh> = klip khusus untuk satu baris dialog
Hasilnya My project (1)/Assets/Resources/Story/StoryShots.json. Skrip ini tidak mengubah .blend.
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


def main():
    scene = bpy.context.scene
    back = scene.frame_current
    cams = sorted((o for o in scene.objects if o.type == 'CAMERA' and o.name.startswith("Shot_")), key=lambda o: o.name)
    try:
        shots = [export_shot(o, scene) for o in cams]
    finally:
        scene.frame_set(back)
    path = out_path()
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        json.dump({"shots": shots}, fh, separators=(",", ":"))
        fh.write("\n")
    msg = "Diekspor ke Unity: %d bidikan -> %s" % (len(shots), os.path.basename(path))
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
