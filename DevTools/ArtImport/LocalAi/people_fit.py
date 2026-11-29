# The town's people from big generated pictures (Docs/ArtSources.md, 2026-11-29): to_sprite.py run so that the FIRST
# picture (the front view) comes out <height> pixels tall whatever a staff or spear does to its width, with the drawn
# ground shadow cut (SHADOW=1), 16 colours on a 32 canvas. The other views follow at the same scale and palette.
#   python -I people_fit.py <height> <out_dir> front.png [side.png back.png]
# A picture drawn inside a dark frame is first cut to the inside of the frame (kept in <out_dir>/unframed/).
# Prints each picture's size; the results are <out_dir>/<name>_px.png.
import os, re, subprocess, sys
from PIL import Image

height, out_dir, inputs = int(sys.argv[1]), sys.argv[2], sys.argv[3:]
here = os.path.dirname(os.path.abspath(__file__))
env = dict(os.environ, SHADOW=os.environ.get("SHADOW", "1"))
colors, canvas = os.environ.get("COLORS", "16"), os.environ.get("CANVAS", "32")


def unframed(path):
    im = Image.open(path).convert("RGB")
    small = im.resize((64, 64), Image.NEAREST)
    bg = max(small.getcolors(4096), key=lambda c: c[0])[1]
    if sum(abs(a - b) for a, b in zip(im.getpixel((2, 2)), bg)) <= 60:
        return path
    near = Image.merge("RGB", [c.point(lambda v, b=b: 255 if abs(v - b) <= 16 else 0) for c, b in zip(im.split(), bg)])
    r, g, b = near.split()
    box = Image.composite(Image.composite(b, Image.new("L", im.size, 0), g), Image.new("L", im.size, 0), r).getbbox()
    os.makedirs(os.path.join(out_dir, "unframed"), exist_ok=True)
    dst = os.path.join(out_dir, "unframed", os.path.basename(path))
    im.crop((box[0] + 8, box[1] + 8, box[2] - 8, box[3] - 8)).save(dst)
    return dst


inputs = [unframed(p) for p in inputs]
fit, tried, best = height, set(), None
while fit not in tried and fit < 3 * height:
    tried.add(fit)
    out = subprocess.run([sys.executable, "-I", os.path.join(here, "to_sprite.py"), str(fit), colors, canvas, out_dir] + inputs,
                         env=env, capture_output=True, text=True, check=True).stdout
    w, h = map(int, re.search(r"\((\d+), (\d+)\)", out).groups())
    if h == height:
        best = out
        break
    fit = fit + 1 if h < height else fit - 1
if best is None:
    best = out
print(f"fit {fit}")
print(best, end="")
