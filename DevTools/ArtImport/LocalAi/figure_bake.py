# The chosen great figures (Docs/FigureArt.md) -> what the game reads (Assets/_Project/Resources/Figures/<name>.bytes,
# drawn by Art/FigurePictures.cs): the flat background and what lies under the feet taken away, shrunk by averaging to the
# size it is used at, one palette of at most 31 colours leaning to the class's five shades, cut in the parts that move, and
# what a part laid bare filled in. The recipe of each is figures/bake/<name>.json; every place in it is in the picture's own pixels.
#   python3 -I DevTools/ArtImport/LocalAi/figure_bake.py <folder of the made pictures> <out folder> [name,name] [--look <folder>]
# <folder>/<id>/<id>_<number>.png, as the branch art/local-figures keeps them. --look also saves each figure's parts, side by
# side, to check by eye. Needs Pillow and numpy.
#
# A recipe:
#   from [id, number]  size (width in game pixels)  room [x0, y0, x1, y1] (what of the picture the canvas covers)
#   colours (31 at most)  tone {ramp: five colours light to dark, pull: 0 to 1, spare: how colourful a pixel must be unlike
#   the ramp to be left alone; a part may have its own}  mirror {about, keep: left|right}  flip  turn (quarters, clockwise)
#   pale (0 to 255: a figure of the background's own hue keeps what is paler than this)
#   erase [shape..]  parts [{name, shape, not, pivot, fill, from, scale, anchor, at, lid, dark}], those behind first
# A shape is a list of corners. A part: `shape` what it takes (all, without), `not` what it leaves, `pivot` what it turns
# about; `fill` [{shape, way: up|down|left|right|near|dark}] paints what is empty inside the shape, by drawing out the
# pixels that lie that way; `from`/`scale`/`anchor`/`at` take it from another picture: anchor there lies on at here;
# `lid` {shapes, open} a lid drawn down over each shape, leaving that share of its height open.
import json, math, os, struct, sys
import numpy as np
from PIL import Image, ImageDraw

CLEAR = 60


def mask_of(shape, size):
    m = Image.new("1", size, 0)
    ImageDraw.Draw(m).polygon([tuple(p) for p in shape], fill=1, outline=1)
    return np.array(m)


def any_of(shapes, size):
    m = np.zeros((size[1], size[0]), bool)
    for s in shapes or []:
        m |= mask_of(s, size)
    return m


class Source:
    """A made picture with its background gone: colour (float) and what is there (bool)."""

    def __init__(self, folder, one, recipe):
        name, number = one
        im = Image.open(os.path.join(folder, name, f"{name}_{number}.png")).convert("RGB")
        if recipe.get("flip"):
            im = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        for _ in range(recipe.get("turn", 0) % 4):
            im = im.transpose(Image.Transpose.ROTATE_270)
        c = np.array(im).astype(np.float32)
        edge = np.concatenate([c[0], c[-1], c[:, 0], c[:, -1]])
        bg = np.median(edge, axis=0)
        # The background, and what is half of it (a soft edge): as far along its own hue as the background is.
        off = bg - bg.min()
        grey = c - c.min(axis=2, keepdims=True)
        share = (grey * off).sum(2) / max(1.0, float((off * off).sum()))
        same = np.linalg.norm(grey - share[..., None] * off, axis=2) < 30 + 40 * np.clip(share, 0, 1)
        gone = (np.linalg.norm(c - bg, axis=2) < CLEAR) | (same & (share > 0.45))
        if "pale" in recipe:
            # A figure of the background's own hue, but pale (mint ice on green): kept where its least channel is above this.
            gone &= c.min(axis=2) <= recipe["pale"]
        self.colour, self.there, self.size = c, ~gone, im.size
        self.there &= ~any_of(recipe.get("erase"), im.size)
        if "mirror" in recipe:
            about, keep = recipe["mirror"]["about"], recipe["mirror"]["keep"]
            w = im.size[0]
            for x in range(w):
                if (x > about) != (keep == "left"):
                    continue
                o = int(round(2 * about - x))
                if 0 <= o < w:
                    self.colour[:, x], self.there[:, x] = self.colour[:, o], self.there[:, o]
                else:
                    self.there[:, x] = False


def fill(colour, there, shape, way, size):
    hole = mask_of(shape, size) & ~there
    if way == "dark":
        colour[hole] = (14, 6, 10)
    elif way in ("up", "down", "left", "right"):
        # `up`: from the pixels above, drawn out downward; and so on.
        ys, xs = np.nonzero(hole)
        dy, dx = {"up": (-1, 0), "down": (1, 0), "left": (0, -1), "right": (0, 1)}[way]
        h, w = there.shape
        for y, x in zip(ys, xs):
            j, i = y, x
            while 0 <= j < h and 0 <= i < w and not there[j, i]:
                j, i = j + dy, i + dx
            # Mirrored about the edge, so it is not a smear.
            k = abs(j - y) + abs(i - x)
            jj, ii = j + dy * (k % 60), i + dx * (k % 60)
            if 0 <= jj < h and 0 <= ii < w and there[jj, ii]:
                colour[y, x] = colour[jj, ii]
            elif 0 <= j < h and 0 <= i < w:
                colour[y, x] = colour[j, i]
            else:
                hole[y, x] = False
    else:
        done, c = there.copy(), colour
        while True:
            left = hole & ~done
            if not left.any():
                break
            total, count = np.zeros_like(c), np.zeros(there.shape, np.float32)
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
                total += np.roll(c * done[..., None], (dy, dx), (0, 1))
                count += np.roll(done.astype(np.float32), (dy, dx), (0, 1))
            grown = left & (count > 0)
            if not grown.any():
                break
            c[grown] = total[grown] / count[grown][:, None]
            done |= grown
    there |= hole


def shrink(colour, there, room, width, place):
    """The canvas's pixels by averaging: place(x, y) of the canvas in the picture as (scale, dx, dy)."""
    x0, y0, x1, y1 = room
    step = (x1 - x0) / width
    height = int(round((y1 - y0) / step))
    k, dx, dy = place
    n = 6
    xs = (x0 + (np.arange(width * n) + 0.5) * step / n - dx) / k
    ys = (y0 + (np.arange(height * n) + 0.5) * step / n - dy) / k
    ix, iy = np.floor(xs).astype(int), np.floor(ys).astype(int)
    h, w = there.shape
    inside = ((iy >= 0) & (iy < h))[:, None] & ((ix >= 0) & (ix < w))[None, :]
    a = there[np.clip(iy, 0, h - 1)][:, np.clip(ix, 0, w - 1)] & inside
    c = colour[np.clip(iy, 0, h - 1)][:, np.clip(ix, 0, w - 1)] * a[..., None]
    a = a.reshape(height, n, width, n).sum((1, 3)).astype(np.float32)
    c = c.reshape(height, n, width, n, 3).sum((1, 3))
    return c / np.maximum(a, 1)[..., None], a >= n * n / 2, height


def light(c):
    return c[..., 0] * 0.3 + c[..., 1] * 0.59 + c[..., 2] * 0.11


def tone(c, recipe):
    """Leans to the class's five shades at the same lightness; what is of quite another colour stays."""
    ramp = np.array([[int(h[i:i + 2], 16) for i in (1, 3, 5)] for h in recipe["ramp"]], np.float32)[::-1]
    at = light(ramp)
    want = np.stack([np.interp(light(c), at, ramp[:, i]) for i in range(3)], -1)
    # Darker than the darkest: down to black.
    low = np.clip(light(c) / max(1.0, at[0]), 0, 1)[..., None]
    want *= low
    apart = np.linalg.norm(want - c, axis=-1)
    pull = recipe["pull"] * (apart < recipe.get("spare", 999))
    return c + (want - c) * pull[..., None]


def lids(colour, lid, size):
    """A lid over each shape: feather coloured, creased, a dark edge where it ends."""
    c, there = np.zeros_like(colour), np.zeros(colour.shape[:2], bool)
    shades = np.array([[int(h[i:i + 2], 16) for i in (1, 3, 5)] for h in lid["shades"]], np.float32)
    for shape in lid["shapes"]:
        m = mask_of(shape, size)
        for x in np.nonzero(m.any(0))[0]:
            ys = np.nonzero(m[:, x])[0]
            top, tall = ys[0], len(ys)
            end = int(round(tall * (1 - lid["open"])))
            for i in range(end):
                far = end - i
                if far <= lid["lash"]:
                    c[top + i, x] = (10, 6, 8)
                else:
                    crease = (i // lid["fold"]) % 2
                    c[top + i, x] = shades[min(len(shades) - 1, (0 if i > 0.55 * end else 1) + crease)]
                there[top + i, x] = True
    return c, there


def bake(name, recipe, folder, out, look):
    main = Source(folder, recipe["from"], recipe)
    room, width = recipe["room"], recipe["size"]
    parts = []
    for part in recipe["parts"]:
        source = main if "from" not in part else Source(folder, part["from"], part)
        colour, size = source.colour.copy(), source.size
        there = source.there & (mask_of(part["shape"], size) if "shape" in part else True) & ~any_of(part.get("not"), size)
        if "lid" in part:
            colour, there = lids(colour, part["lid"], size)
        for f in part.get("fill", []):
            fill(colour, there, f["shape"], f["way"], size)
        k = part.get("scale", 1.0)
        a, b = part.get("anchor", [0, 0]), part.get("at", [0, 0])
        c, there, height = shrink(colour, there, room, width, (k, b[0] - a[0] * k, b[1] - a[1] * k))
        c = c * part.get("dim", 1.0)
        paint = part.get("tone", recipe.get("tone"))
        if paint and not part.get("plain"):
            c = tone(c, paint)
        parts.append((part, c, there))
    # One palette for all of it.
    every = np.concatenate([c[t] for _, c, t in parts]).clip(0, 255).astype(np.uint8)
    strip = Image.fromarray(every[None])
    few = strip.quantize(recipe.get("colours", 24), Image.Quantize.MEDIANCUT, kmeans=3, dither=Image.Dither.NONE)
    palette = np.array(few.getpalette()[:3 * recipe.get("colours", 24)], np.uint8).reshape(-1, 3)
    index = np.array(few)[0] + 1
    step = (room[2] - room[0]) / width
    head = struct.pack("<4sHHBB", b"FIG1", width, height, len(palette), len(parts)) + palette.tobytes()
    body, at, shown = b"", 0, []
    for part, c, there in parts:
        n = int(there.sum())
        grid = np.zeros(there.shape, np.uint8)
        grid[there] = index[at:at + n]
        at += n
        ys, xs = np.nonzero(there)
        x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
        px, py = part.get("pivot", [(room[0] + room[2]) / 2, (room[1] + room[3]) / 2])
        rows = grid[y0:y1, x0:x1].ravel()
        packed, i = bytearray(), 0
        while i < len(rows):
            j = i
            while j < len(rows) and rows[j] == rows[i] and j - i < 262:
                j += 1
            run = j - i
            packed += bytes([rows[i] | run << 5]) if run < 8 else bytes([rows[i], run - 8])
            i = j
        body += struct.pack("<hhHHhhI", x0, y0, x1 - x0, y1 - y0, round((px - room[0]) / step), round((py - room[1]) / step), len(packed)) + bytes(packed)
        shown.append((part["name"], grid))
    data = head + body
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, name + ".bytes"), "wb") as f:
        f.write(data)
    print(f"{name}: {width}x{height}, {len(palette)} colours, parts {' '.join(p for p, _ in shown)}, {len(data)} bytes")
    if look:
        os.makedirs(look, exist_ok=True)
        pal = np.concatenate([[[72, 74, 92]], palette]).astype(np.uint8)
        whole = np.zeros(shown[0][1].shape, np.uint8)
        for _, g in shown:
            whole = np.where(g > 0, g, whole)
        sheet = np.concatenate([pal[g] for g in [whole] + [g for _, g in shown]], 1)
        Image.fromarray(sheet).resize((sheet.shape[1] * 2, sheet.shape[0] * 2), Image.Resampling.NEAREST).save(os.path.join(look, name + ".png"))


def main():
    args = sys.argv[1:]
    look = None
    if "--look" in args:
        i = args.index("--look")
        look = args[i + 1]
        del args[i:i + 2]
    # One file a figure, so that the classes can be worked on side by side.
    recipes = os.path.join(os.path.dirname(os.path.abspath(__file__)), "figures", "bake")
    if len(args) < 2:
        sys.exit("figure_bake.py <folder of the made pictures> <out folder> [name,name] [--look <folder>]")
    names = args[2].split(",") if len(args) > 2 else sorted(f[:-5] for f in os.listdir(recipes) if f.endswith(".json"))
    for name in names:
        with open(os.path.join(recipes, name + ".json"), encoding="utf-8") as f:
            bake(name, json.load(f), args[0], args[1], look)


if __name__ == "__main__":
    main()
