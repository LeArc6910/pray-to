# Fewer colours in a big monster's picture (MonsterPictureArt.<Class>.cs, made by monster_rows.py): the palette's
# nearest colours are joined, the least seen first, until no more than the given count are left (the art lint's
# 16, DevTools/ArtPreview/ArtLint.cs), and the rows are re-lettered. The looks stay: two colours join into their
# mean weighted by how many pixels wear each (in Lab, so by eye), the colours of the eyes and the darkest colour (the
# outline, MonsterPicture.Outline) are left alone, and a glow's colours (lower-case parts) only join each other.
#   python -I monster_palette.py <count> Assets/_Project/Scripts/Client/Art/MonsterPictureArt.<Class>.cs ...
# Run it after monster_rows.py whenever a picture is made again.
import sys, re

count = int(sys.argv[1])
letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ"


def lab(c):
    def lin(v):
        v /= 255
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    r, g, b = (lin(v) for v in c)
    x = (0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047
    y = 0.2126 * r + 0.7152 * g + 0.0722 * b
    z = (0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883
    f = lambda t: t ** (1 / 3) if t > 0.008856 else 7.787 * t + 16 / 116
    return (116 * f(y) - 16, 500 * (f(x) - f(y)), 200 * (f(y) - f(z)))


def rgb(l):
    fy = (l[0] + 16) / 116
    fx, fz = fy + l[1] / 500, fy - l[2] / 200
    g = lambda t: t ** 3 if t ** 3 > 0.008856 else (t - 16 / 116) / 7.787
    x, y, z = g(fx) * 0.95047, g(fy), g(fz) * 1.08883
    out = (3.2406 * x - 1.5372 * y - 0.4986 * z, -0.9689 * x + 1.8758 * y + 0.0415 * z, 0.0557 * x - 0.2040 * y + 1.0570 * z)
    enc = lambda v: 12.92 * v if v <= 0.0031308 else 1.055 * v ** (1 / 2.4) - 0.055
    return tuple(max(0, min(255, round(enc(max(0.0, v)) * 255))) for v in out)


for path in sys.argv[2:]:
    text = open(path, encoding="utf-8").read()
    palette = {m[1]: (int(m[2]), int(m[3]), int(m[4])) for m in re.finditer(r"\['(.)'\] = new Rgba\((\d+), (\d+), (\d+)\)", text)}
    blocks = [re.findall(r'"([^"]*)"', b) for b in re.findall(r"new\[\]\s*\{(.*?)\}", text, re.S)]
    assert len(blocks) == 4, (path, len(blocks))
    seen, eye, glow, plain = {}, set(), set(), set()
    for rows, parts in ((blocks[0], blocks[1]), (blocks[2], blocks[3])):
        for row, part in zip(rows, parts):
            for c, p in zip(row, part):
                if c == ".":
                    continue
                seen[c] = seen.get(c, 0) + 1
                (eye if p in "Ee" else glow if p.islower() else plain).add(c)
    # A colour both in a glow and out of it counts as the body's.
    light = lambda c: palette[c][0] * 0.3 + palette[c][1] * 0.59 + palette[c][2] * 0.11
    eye.add(min(palette, key=light))
    kind = {c: "eye" if c in eye else "glow" if c in glow and c not in plain else "plain" for c in seen}
    groups = [{"lab": lab(palette[c]), "n": n, "of": [c], "kind": kind[c]} for c, n in seen.items()]
    before = len(groups)
    while len(groups) > count:
        best = None
        for i, a in enumerate(groups):
            for b in groups[i + 1:]:
                if a["kind"] != b["kind"] or a["kind"] == "eye":
                    continue
                d = sum((p - q) ** 2 for p, q in zip(a["lab"], b["lab"]))
                # How far apart counts for more than how few wear them, so a small accent (a pendant, a glint) stays.
                cost = d * (a["n"] * b["n"] / (a["n"] + b["n"])) ** 0.5
                if best is None or cost < best[0]:
                    best = (cost, a, b)
        assert best, path
        _, a, b = best
        n = a["n"] + b["n"]
        a["lab"] = tuple((p * a["n"] + q * b["n"]) / n for p, q in zip(a["lab"], b["lab"]))
        a["n"] = n
        a["of"] += b["of"]
        groups.remove(b)
    for g in groups:
        g["rgb"] = rgb(g["lab"]) if len(g["of"]) > 1 else palette[g["of"][0]]
    groups.sort(key=lambda g: 0.299 * g["rgb"][0] + 0.587 * g["rgb"][1] + 0.114 * g["rgb"][2])
    assert len({g["rgb"] for g in groups}) == len(groups), path
    to = {c: letters[i] for i, g in enumerate(groups) for c in g["of"]}
    entries = "".join(f"                ['{letters[i]}'] = new Rgba({g['rgb'][0]}, {g['rgb'][1]}, {g['rgb'][2]}),\n" for i, g in enumerate(groups))
    text = re.sub(r"(?:                \['.'\] = new Rgba\(\d+, \d+, \d+\),\n)+", entries, text, count=1)
    picture = iter([0, 1, 2, 3])
    def block(m):
        if next(picture) % 2 == 1:
            return m[0]
        return re.sub(r'"([^"]*)"', lambda r: '"' + "".join(to.get(c, c) for c in r[1]) + '"', m[0])
    text = re.sub(r"new\[\]\s*\{.*?\}", block, text, flags=re.S)
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(text)
    print(path.split("MonsterPictureArt.")[-1], before, "->", len(groups), "colours; eyes", len(eye), "glow", sum(1 for g in groups if g["kind"] == "glow"))
