# The gate twins' five 64x64 views (to_sprite.py's <view>_px.png) -> GateTwinsArt.Rows.cs (Docs/EndgameBosses.md 2.3):
# one shared palette, the picture rows and a part map per view from the hand-set LAYOUT below. The drafts are Frost
# alone (origin/boss-concepts-draft:art-drafts/bosses/gate_twins_<view>.png); Ember is the same rows painted
# otherwise by GateTwinsArt. The drawn sword is cut away ("cut": to nothing, "fill": to the dark of the cape behind
# it) because the sword and the arm that holds it are drawn by the code, turned about "shoulder". Parts: H the helm,
# E its eye slit, C the cape, l and r the legs (one polygon is split down its middle), B the rest; the first polygon
# that holds a pixel wins. "flip" mirrors a view the models drew facing left; "middle" is the column that stands over
# the feet; "paint" lays a few hand-set pixels (horns and the like) over the shrunk picture.
#   git show origin/boss-concepts-draft:art-drafts/bosses/gate_twins_front.png | git lfs smudge > front.png   (each view)
#   python -I to_sprite.py 56 24 64 views front.png frontside.png side.png backside.png back.png
#   python -I gate_twins_rows.py views Assets/_Project/Scripts/Client/Art/GateTwinsArt.Rows.cs parts.png
import sys, os
from PIL import Image, ImageOps

src, out_cs, out_png = sys.argv[1], sys.argv[2], sys.argv[3]
names = ["Front", "FrontSide", "Side", "BackSide", "Back"]
files = ["front", "frontside", "side", "backside", "back"]

LAYOUT = {
    "Front": {
        "middle": 30, "shoulder": [23, 24],
        "H": [[[25, 6], [38, 6], [38, 17.6], [27, 17.6], [25, 13]]],
        "E": [[29, 14], [30, 14], [31, 14], [32, 14], [33, 14]],
        "cut": [[[38.6, 48.6], [51, 56], [51, 60], [45, 60], [38.6, 53]]],
        "fill": [[[26, 41], [30, 41], [39, 47], [39, 51.5], [33, 50.5], [26, 45.5]], [[20.4, 27.5], [25.6, 27.5], [26, 42], [20, 42]]],
        "l": [[[22.5, 49], [28.5, 49], [28.5, 64], [22.5, 64]]],
        "r": [[[33.5, 50], [43, 50], [43, 63], [33.5, 63]]],
        "C": [[[19.5, 33], [22.5, 33], [22.5, 42], [34, 45], [34, 55], [16, 55], [13, 50]]],
    },
    "FrontSide": {
        "flip": True, "middle": 33, "shoulder": [28, 25],
        "H": [[[29, 7], [40, 7], [40, 19.6], [30, 19.6]]],
        "E": [[33, 16], [34, 16], [35, 16], [36, 16], [37, 16]],
        "cut": [[[39.5, 54.6], [41.6, 54.6], [41.6, 64], [39.5, 64]]],
        "fill": [[[24.4, 28.5], [28.6, 28.5], [28.6, 39], [24.4, 39]]],
        "l": [[[26.5, 47.5], [31.5, 47.5], [31.5, 64], [26.5, 64]]],
        "r": [[[37.5, 46.5], [45, 46.5], [45, 56.5], [37.5, 56.5]]],
        "C": [[[20.5, 36], [25, 36], [25, 40], [40, 40], [40, 47], [31, 48.5], [26, 51], [20, 53]]],
    },
    "Side": {
        "middle": 24, "shoulder": [25, 24],
        "H": [[[19.5, 8], [30, 8], [30, 19.6], [21.5, 19.6]]],
        "E": [[26, 15], [27, 15], [28, 15]],
        "cut": [[[30.6, 42], [55, 44], [55, 50], [30.6, 47.6]]],
        "fill": [],
        "l": [[[21, 47.5], [32, 47.5], [32, 64], [21, 64]]],
        "C": [[[11, 59], [11, 40], [16, 26], [21, 19.7], [22.6, 22], [21.4, 34], [21, 47.5], [21, 60]]],
    },
    "BackSide": {
        "middle": 31, "shoulder": [37, 26],
        "H": [[[26.5, 7], [37.5, 7], [37.5, 20.6], [26.5, 20.6]]],
        "E": [],
        "cut": [[[40.6, 39], [45, 39], [45, 45.6], [40.6, 45.6]]],
        "fill": [],
        "l": [[[35.6, 46], [42, 46], [42, 64], [31.5, 64], [31.5, 60], [35.6, 60]]],
        "C": [[[19, 60.5], [19, 40], [21, 24], [27, 20.7], [34, 21], [35.6, 30], [35.6, 60.5]]],
    },
    "Back": {
        "middle": 34, "shoulder": [41, 26],
        "H": [[[26, 8], [37.5, 8], [37.5, 20.6], [28, 20.6]]],
        "E": [],
        "cut": [[[13, 43.5], [24.6, 43.5], [24.6, 47.5], [22.6, 50.6], [13, 53]]],
        "fill": [],
        "l": [[[20.5, 57.5], [30.5, 57.5], [30.5, 64], [20.5, 64]]],
        "C": [[[24.5, 25], [40, 23], [42.5, 34], [48, 50], [48, 58.5], [24.5, 59.6]]],
    },
}
ORDER = ["H", "l", "r", "C"]


def inside(poly, x, y):
    c = False
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % n]
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
            c = not c
    return c


imgs = []
for name, f in zip(names, files):
    im = Image.open(os.path.join(src, f"{f}_px.png")).convert("RGBA")
    if LAYOUT[name].get("flip"):
        im = ImageOps.mirror(im)
    imgs.append(im)
lum = lambda c: 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]
colours = sorted({im.getpixel((x, y))[:3] for im in imgs for y in range(64) for x in range(64) if im.getpixel((x, y))[3] >= 128}, key=lum)
letters = "abcdefghijklmnopqrstuvwxyz"
assert len(colours) <= len(letters), len(colours)
letter = {c: letters[i] for i, c in enumerate(colours)}
# The dark of the cape behind a cut sword: the second and third darkest colours in a loose weave.
behind = [colours[1], colours[2]]
for name, im in zip(names, imgs):
    lay = LAYOUT[name]
    for y in range(64):
        for x in range(64):
            if im.getpixel((x, y))[3] < 128:
                continue
            if any(inside(p, x + 0.5, y + 0.5) for p in lay.get("cut", [])):
                im.putpixel((x, y), (0, 0, 0, 0))
            elif any(inside(p, x + 0.5, y + 0.5) for p in lay.get("fill", [])):
                im.putpixel((x, y), behind[1 if (x + 2 * y) % 5 == 0 else 0] + (255,))
    for x, y, c in lay.get("paint", []):
        im.putpixel((x, y), (0, 0, 0, 0) if c == "." else colours[letters.index(c)] + (255,))
    # A cut leaves the blade's far outline hanging in the air: single pixels with nothing beside them go too.
    for y in range(64):
        for x in range(64):
            if im.getpixel((x, y))[3] >= 128 and sum(1 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1))
                                                    if 0 <= x + dx < 64 and 0 <= y + dy < 64 and im.getpixel((x + dx, y + dy))[3] >= 128) == 0:
                im.putpixel((x, y), (0, 0, 0, 0))

lines = []
lines.append("using System.Collections.Generic;")
lines.append("")
lines.append("namespace Game.Client")
lines.append("{")
lines.append("    // The gate twins' five views as the local image models drew Frost (Docs/ArtSources.md, DevTools/ArtImport/LocalAi/")
lines.append("    // gate_twins_rows.py), the drawn sword cut away, and which part of the body each pixel belongs to (H the helm, E its")
lines.append("    // eye slit, C the cape, l and r the legs, B the rest), the column that stands over the feet and the shoulder the")
lines.append("    // sword arm turns about, for GateTwinsArt. Ember is the same rows painted otherwise.")
lines.append("    static partial class GateTwinsArt")
lines.append("    {")
lines.append("        static readonly Dictionary<char, Rgba> Palette = new Dictionary<char, Rgba>")
lines.append("        {")
for c in colours:
    lines.append(f"            ['{letter[c]}'] = new Rgba({c[0]}, {c[1]}, {c[2]}),")
lines.append("        };")
check = Image.new("RGBA", (5 * 68 * 6, 2 * 68 * 6), (40, 38, 50, 255))
tint = {"H": (255, 80, 80), "l": (80, 255, 120), "r": (40, 150, 60), "C": (180, 120, 255), "B": (60, 160, 255), "E": (255, 255, 255)}
for k, (name, im) in enumerate(zip(names, imgs)):
    lay = LAYOUT[name]
    eyes = {tuple(e) for e in lay.get("E", [])}
    split = None
    if "r" not in lay:
        xs = [x for y in range(64) for x in range(64) if im.getpixel((x, y))[3] >= 128 and any(inside(p, x + 0.5, y + 0.5) for p in lay["l"])]
        split = (min(xs) + max(xs) + 1) / 2 if xs else 32
    rows, parts = [], []
    for y in range(64):
        r, p = "", ""
        for x in range(64):
            c = im.getpixel((x, y))
            if c[3] < 128:
                r += "."
                p += "."
                continue
            r += letter[c[:3]]
            part = "B"
            if (x, y) in eyes:
                part = "E"
            else:
                for key in ORDER:
                    if any(inside(poly, x + 0.5, y + 0.5) for poly in lay.get(key, [])):
                        part = key
                        break
                if part == "l" and split is not None and x >= split:
                    part = "r"
            p += part
        rows.append(r)
        parts.append(p)
    lines.append("")
    lines.append(f"        static readonly string[] {name}Rows =")
    lines.append("        {")
    lines += [f'            "{r}",' for r in rows]
    lines.append("        };")
    lines.append("")
    lines.append(f"        static readonly (int Middle, int ShoulderX, int ShoulderY) {name}Marks = ({lay['middle']}, {lay['shoulder'][0]}, {lay['shoulder'][1]});")
    lines.append("")
    lines.append(f"        static readonly string[] {name}Parts =")
    lines.append("        {")
    lines += [f'            "{p}",' for p in parts]
    lines.append("        };")
    for y in range(64):
        for x in range(64):
            c = im.getpixel((x, y))
            if c[3] < 128:
                continue
            t = tint[parts[y][x]]
            m = tuple(int(c[i] * 0.45 + t[i] * 0.55) for i in range(3)) + (255,)
            if [x, y] == lay["shoulder"]:
                m = (255, 255, 0, 255)
            for dy in range(6):
                for dx in range(6):
                    check.putpixel((k * 408 + 12 + x * 6 + dx, 12 + y * 6 + dy), c)
                    check.putpixel((k * 408 + 12 + x * 6 + dx, 408 + 12 + y * 6 + dy), m)
lines.append("    }")
lines.append("}")
with open(out_cs, "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(lines) + "\n")
check.save(out_png)
print(len(colours), "colours")
