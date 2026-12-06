"""Second step of the shop icons (plain Python + Pillow, no Blender): crop every <name>_raw.png to its picture, fit it into a square
with even margins, add a soft contact shadow and write <name>.png.
    python AssetGenerator/Blender/dl_icons_post.py <raw dir> <out dir> [size]
"""
import sys, os, glob
from PIL import Image, ImageFilter, ImageEnhance


def finish(src, dst, size=256, fill=0.84):
    im = Image.open(src).convert("RGBA")
    box = im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
    im = im.crop(box)
    w, h = im.size
    k = size * fill / max(w, h)
    im = im.resize((max(1, round(w * k)), max(1, round(h * k))), Image.LANCZOS)
    im = ImageEnhance.Color(im).enhance(1.12)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ox, oy = (size - im.width) // 2, (size - im.height) // 2 - int(size * 0.02)
    sh = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    a = im.getchannel("A")
    blob = Image.new("L", (size, size), 0)
    blob.paste(a, (ox, oy + int(size * 0.035)))
    blob = blob.filter(ImageFilter.GaussianBlur(size * 0.022)).point(lambda v: int(v * 0.5))
    sh.putalpha(blob)
    out = Image.alpha_composite(out, sh)
    out.alpha_composite(im, (ox, oy))
    out.save(dst)


if __name__ == "__main__":
    raw, dst = sys.argv[1], sys.argv[2]
    size = int(sys.argv[3]) if len(sys.argv) > 3 else 256
    os.makedirs(dst, exist_ok=True)
    for f in sorted(glob.glob(os.path.join(raw, "*_raw.png"))):
        name = os.path.basename(f)[:-8]
        finish(f, os.path.join(dst, name + ".png"), size)
        print("OK", name)
