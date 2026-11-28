# A big monster's two views (monster_sprite.py's side_px.png and back_px.png) -> MonsterPictureArt.<Class>.cs: one
# palette, the picture rows and a part map per view from a hand-set layout (monsters/<id>.json), and a picture of the
# part map over the views to check by eye (2026-11-29, Docs/NpcArtDrafts.md, after titan_rows.py).
#   python -I monster_rows.py monsters/<id>.json <views dir> Assets/_Project/Scripts/Client/Art/MonsterPictureArt.<Class>.cs parts.png
# The layout, per view ("side", "back"): polygons for H (head), A (arm), L and M (legs) — the rest is B (body);
# "E"/"e" eye pixels on the head/body, "paint": {"#rrggbb": [[x, y], ...]} pixels painted over (an eye the shrinking
# lost), "glow": {"hue": [from, to], "sat": s, "val": v} the bright colours in that hue range (degrees, may wrap) that
# flare winding up, optionally only inside "glow_in" polygons.
import sys, os, json, colorsys
from PIL import Image

layout_path, src, out_cs, out_png = sys.argv[1:5]
layout = json.load(open(layout_path, encoding="utf-8"))
cls = layout["class"]
views = [("Side", "side"), ("Back", "back")]


def inside(poly, x, y):
    c = False
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % n]
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
            c = not c
    return c


def hexrgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


imgs = {}
for _, f in views:
    im = Image.open(os.path.join(src, f"{f}_px.png")).convert("RGBA")
    for colour, points in layout.get(f, {}).get("paint", {}).items():
        for x, y in points:
            im.putpixel((x, y), hexrgb(colour) + (255,))
    imgs[f] = im
W, H = imgs["side"].size
lum = lambda c: 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]
colours = sorted({im.getpixel((x, y))[:3] for im in imgs.values() for y in range(im.height) for x in range(im.width)
                  if im.getpixel((x, y))[3] >= 128}, key=lum)
letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ"
assert len(colours) <= len(letters), len(colours)
letter = {c: letters[i] for i, c in enumerate(colours)}


def glows(lay, c, x, y):
    g = lay.get("glow")
    if not g:
        return False
    if "glow_in" in lay and not any(inside(p, x + 0.5, y + 0.5) for p in lay["glow_in"]):
        return False
    h, s, v = colorsys.rgb_to_hsv(*(k / 255 for k in c))
    h *= 360
    a, b = g["hue"]
    in_hue = a <= h <= b if a <= b else (h >= a or h <= b)
    return in_hue and s >= g.get("sat", 0.4) and v >= g.get("val", 0.5)


lines = ["using System.Collections.Generic;", "", "namespace Game.Client", "{",
         f"    // {layout['name']}'s side and back as the local image models drew them (Docs/NpcArtDrafts.md), and which part",
         "    // of the body each pixel is (MonsterPictureArt: B body, H head, A arm, L/M legs, E/e eyes, lower case a glow).",
         "    // Made by DevTools/ArtImport/LocalAi/monster_rows.py.",
         "    static partial class MonsterPictureArt", "    {",
         f"        static readonly MonsterPicture {cls} = new MonsterPicture(",
         "            new Dictionary<char, Rgba>", "            {"]
for c in colours:
    lines.append(f"                ['{letter[c]}'] = new Rgba({c[0]}, {c[1]}, {c[2]}),")
lines.append("            },")
k6 = 8
check = Image.new("RGBA", (2 * (W + 4) * k6, 2 * (H + 4) * k6), (40, 38, 50, 255))
tint = {"H": (255, 80, 80), "A": (255, 220, 60), "L": (60, 160, 255), "M": (60, 230, 140), "B": (150, 150, 150), "E": (255, 255, 255), "e": (255, 255, 255)}
blocks = []
for k, (name, f) in enumerate(views):
    im = imgs[f]
    lay = layout.get(f, {})
    assert im.size == (W, H), (f, im.size)
    rows, parts = [], []
    for y in range(H):
        r, p = "", ""
        for x in range(W):
            c = im.getpixel((x, y))
            if c[3] < 128:
                r += "."
                p += "."
                continue
            r += letter[c[:3]]
            if [x, y] in lay.get("E", []):
                part = "E"
            elif [x, y] in lay.get("e", []):
                part = "e"
            else:
                part = "B"
                for q in "AHLM":
                    if any(inside(poly, x + 0.5, y + 0.5) for poly in lay.get(q, [])):
                        part = q
                        break
                if glows(lay, c[:3], x, y):
                    part = part.lower()
            p += part
        rows.append(r)
        parts.append(p)
    blocks.append((rows, parts))
    for y in range(H):
        for x in range(W):
            c = im.getpixel((x, y))
            if c[3] < 128:
                continue
            part = parts[y][x]
            t = (255, 140, 255) if part.islower() and part != "e" else tint[part]
            m = tuple(int(c[i] * 0.45 + t[i] * 0.55) for i in range(3)) + (255,)
            ox = k * (W + 4) * k6 + 2 * k6
            for dy in range(k6):
                for dx in range(k6):
                    check.putpixel((ox + x * k6 + dx, 2 * k6 + y * k6 + dy), c)
                    check.putpixel((ox + x * k6 + dx, (H + 6) * k6 + y * k6 + dy), m)
for i, (rows, parts) in enumerate(blocks):
    for arr in (rows, parts):
        lines.append("            new[]")
        lines.append("            {")
        lines += [f'                "{r}",' for r in arr]
        last = i == len(blocks) - 1 and arr is parts
        lines.append("            });" if last else "            },")
lines += ["    }", "}"]
with open(out_cs, "w", encoding="utf-8", newline="\n") as fh:
    fh.write("\n".join(lines) + "\n")
check.save(out_png)
print(cls, len(colours), "colours", W, "x", H)
