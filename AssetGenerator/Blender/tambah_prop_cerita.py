"""
Adds the two small props of the story endings to Blender/Dock_Buildings_Props.blend, once:
  Prop_Sertifikat  the eco-label certificate Larasati hands over (ENDING_A)
  Prop_PapanTutup  the "TUTUP" board in front of the fish auction (ENDING_C)
An existing collection is left alone (hand edits stay). After this, edit the models in Blender and export them with
the file's own Ekspor_ke_Unity text.

  blender -b Blender/Dock_Buildings_Props.blend --python AssetGenerator/Blender/tambah_prop_cerita.py
"""
import bpy
from mathutils import Matrix, Vector


def material(name):
    m = bpy.data.materials.get(name)
    if m is None:
        raise RuntimeError("material tidak ada di file ini: " + name)
    return m


def box(bm_data, center, size, slot):
    cx, cy, cz = center
    hx, hy, hz = (s / 2 for s in size)
    base = len(bm_data["v"])
    for dx in (-hx, hx):
        for dy in (-hy, hy):
            for dz in (-hz, hz):
                bm_data["v"].append((cx + dx, cy + dy, cz + dz))
    for face in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        bm_data["f"].append([base + i for i in face])
        bm_data["m"].append(slot)


def mesh_object(name, bm_data, materials, collection, offset):
    me = bpy.data.meshes.new(name)
    me.from_pydata(bm_data["v"], [], bm_data["f"])
    for m in materials:
        me.materials.append(material(m))
    for poly, slot in zip(me.polygons, bm_data["m"]):
        poly.material_index = slot
    me.update()
    ob = bpy.data.objects.new(name, me)
    ob.location = offset
    collection.objects.link(ob)
    return ob


def words(name, text, size, height, y, mat, collection, offset):
    """Raised letters facing -Y, centred at <height>."""
    curve = bpy.data.curves.new(name + "_t", 'FONT')
    curve.body, curve.size, curve.extrude = text, size, 0.004
    curve.align_x, curve.align_y = 'CENTER', 'CENTER'
    curve.resolution_u = 3
    temp = bpy.data.objects.new(name + "_t", curve)
    bpy.context.scene.collection.objects.link(temp)
    ev = temp.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = bpy.data.meshes.new_from_object(ev)
    bpy.data.objects.remove(temp)
    bpy.data.curves.remove(curve)
    me.transform(Matrix.Translation(Vector((0, y, height))) @ Matrix.Rotation(1.5707963, 4, 'X'))
    me.materials.clear()
    me.materials.append(material(mat))
    me.name = name
    ob = bpy.data.objects.new(name, me)
    ob.location = offset
    collection.objects.link(ob)
    return ob


def new_asset(key, fbx, offset):
    name = "DL_" + key
    if name in bpy.data.collections:
        print("[DL] sudah ada, tidak diubah:", name)
        return None
    col = bpy.data.collections.new(name)
    col["dl_fbx"] = fbx
    col["dl_offset"] = list(offset)
    like = bpy.data.collections["DL_prop_noticeboard"]
    parent = next((c for c in bpy.data.collections if like.name in c.children), bpy.context.scene.collection)
    parent.children.link(col)
    return col


def certificate():
    off = (86.0, -110.0, 0.0)
    col = new_asset("prop_sertifikat", "Prop_Sertifikat.fbx", off)
    if col is None:
        return
    d = {"v": [], "f": [], "m": []}
    # the pivot is the middle of the sheet, so a scene places it between two pairs of hands
    box(d, (0, 0.004, 0), (0.34, 0.012, 0.25), 0)                 # wooden frame
    box(d, (0, -0.004, 0), (0.30, 0.006, 0.21), 1)                # paper, in front of the frame
    for z, w in ((0.062, 0.18), (0.030, 0.23), (0.006, 0.23), (-0.018, 0.16)):
        box(d, (0, -0.008, z), (w, 0.002, 0.009), 2)              # lines of writing
    box(d, (0.082, -0.009, -0.062), (0.05, 0.004, 0.05), 3)       # gold seal
    box(d, (0.082, -0.009, -0.098), (0.018, 0.003, 0.03), 4)      # ribbon
    mesh_object("Prop_Sertifikat", d, ("M_WoodDark", "M_PaintWhite", "M_SignTextDark", "M_PaintYellow", "M_PaintRed"),
                col, off)


def closed_sign():
    off = (92.0, -110.0, 0.0)
    col = new_asset("prop_papan_tutup", "Prop_PapanTutup.fbx", off)
    if col is None:
        return
    d = {"v": [], "f": [], "m": []}
    for x in (-0.42, 0.42):
        box(d, (x, 0.02, 0.55), (0.07, 0.06, 1.10), 0)            # posts, standing on z = 0
        box(d, (x, 0.02, 0.025), (0.09, 0.40, 0.05), 0)           # feet
    box(d, (0, 0, 0.86), (1.10, 0.05, 0.46), 1)                   # board
    box(d, (0, -0.028, 0.86), (1.02, 0.008, 0.38), 2)             # red face
    mesh_object("Prop_PapanTutup", d, ("M_WoodDark", "M_Wood", "M_PaintRed"), col, off)
    words("Prop_PapanTutup_Tulisan", "TUTUP", 0.26, 0.86, -0.040, "M_PaintWhite", col, off)


def main():
    certificate()
    closed_sign()
    bpy.ops.wm.save_mainfile(compress=True)
    print("[DL] disimpan")


if __name__ == "__main__":
    main()
