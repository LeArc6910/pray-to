# A big generated monster picture -> the game's sprite at the size its old picture had (Docs/NpcArtDrafts.md 몬스터,
# 2026-11-29). Like to_sprite.py, but: only the body's big pieces are kept (drifting spores, sparks and specks of the
# picture go), the body is fitted into <width> x <height> (the old picture's size less the one-pixel outline the game
# adds round it; a tall one may stand taller, TALL below, and a squat one's canvas is only as tall as it), every view shrunk at the first picture's scale (a view that would not fit is shrunk to fit), one
# shared palette of <colors> colours, single stray pixels cleaned, no outline (CreatureArt.Monster draws it).
#   python -I monster_sprite.py <width> <height> <colors> <out_dir> side.png back.png
# HOLES=<pixels> also clears background shut in by the body. KEEP=<fraction> keeps pieces at least that fraction of
# the biggest one (default 0.06). SHADOW (below) clears a drawn ground shadow.
import sys, os
from collections import Counter
from PIL import Image, ImageFilter

W, H, ncol, out_dir = int(sys.argv[1]), int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
inputs = sys.argv[5:]
os.makedirs(out_dir, exist_ok=True)
KEEP = float(os.environ.get("KEEP", "0.06"))
# A tall body may stand up to TALL times the old height so it is not narrower than its size class (default 1.3);
# the canvas is then that much taller, the width (the size class, the hit circle) stays.
MAXH = round(H * float(os.environ.get("TALL", "1.3")))


def cut_background(im, tol=48):
    im = im.convert("RGB")
    w, h = im.size
    px = im.load()
    border = Counter(px[x, y] for x in range(w) for y in (0, h - 1))
    border.update(px[x, y] for y in range(h) for x in (0, w - 1))
    bg = border.most_common(1)[0][0]
    near = lambda c: sum(abs(a - b) for a, b in zip(c, bg)) <= tol
    mask = Image.new("L", (w, h), 255)
    m = mask.load()
    stack = [(x, y) for x in range(w) for y in (0, h - 1)] + [(x, y) for y in range(h) for x in (0, w - 1)]
    while stack:
        x, y = stack.pop()
        if m[x, y] == 0 or not near(px[x, y]):
            continue
        m[x, y] = 0
        if x > 0: stack.append((x - 1, y))
        if x < w - 1: stack.append((x + 1, y))
        if y > 0: stack.append((x, y - 1))
        if y < h - 1: stack.append((x, y + 1))
    holes = int(os.environ.get("HOLES", "0"))
    if holes > 0:
        seen = bytearray(w * h)
        for sy in range(h):
            for sx in range(w):
                if m[sx, sy] == 0 or seen[sy * w + sx] or not near(px[sx, sy]):
                    continue
                region, stack = [], [(sx, sy)]
                seen[sy * w + sx] = 1
                while stack:
                    x, y = stack.pop()
                    region.append((x, y))
                    for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                        if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx] and m[nx, ny] and near(px[nx, ny]):
                            seen[ny * w + nx] = 1
                            stack.append((nx, ny))
                if len(region) >= holes:
                    for x, y in region:
                        m[x, y] = 0
    # SHADOW=r,g,b,tol,frac: a ground shadow the model drew under the feet goes: that colour in the bottom frac of the
    # body.
    if os.environ.get("SHADOW"):
        r0, g0, b0, stol, frac = (float(v) for v in os.environ["SHADOW"].split(","))
        box = mask.getbbox()
        top = box[3] - (box[3] - box[1]) * frac
        for y in range(int(top), box[3]):
            for x in range(box[0], box[2]):
                c = px[x, y]
                if abs(c[0] - r0) + abs(c[1] - g0) + abs(c[2] - b0) <= stol:
                    m[x, y] = 0
    mask = mask.filter(ImageFilter.MinFilter(3))
    # Only the big pieces: the body, and pieces at least KEEP of it (a thrown glob, a detached crystal).
    small = mask.resize((w // 4, h // 4), Image.BOX)
    sm = small.load()
    sw, sh = small.size
    label = [[0] * sw for _ in range(sh)]
    sizes = {}
    n = 0
    for sy in range(sh):
        for sx in range(sw):
            if sm[sx, sy] < 128 or label[sy][sx]:
                continue
            n += 1
            label[sy][sx] = n
            stack, count = [(sx, sy)], 0
            while stack:
                x, y = stack.pop()
                count += 1
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < sw and 0 <= ny < sh and not label[ny][nx] and sm[nx, ny] >= 128:
                            label[ny][nx] = n
                            stack.append((nx, ny))
            sizes[n] = count
    big = max(sizes.values())
    keep = {k for k, v in sizes.items() if v >= big * KEEP}
    m = mask.load()
    for y in range(h):
        for x in range(w):
            if m[x, y] and label[min(sh - 1, y // 4)][min(sw - 1, x // 4)] not in keep:
                m[x, y] = 0
    out = im.convert("RGBA")
    out.putalpha(mask)
    return out


CELL = []
BOXES = []
CELLS = []
def shrink(im):
    box = im.getchannel("A").getbbox()
    BOXES.append(box)
    im = im.crop(box)
    w, h = im.size
    if not CELL: CELL.append(max(w / W, h / MAXH, min(h / H, w / (W * 0.85))))  # the first input sets the scale for all
    cell = max(CELL[0], w / W, h / MAXH)
    CELLS.append(cell)
    tw, th = max(1, round(w / cell)), max(1, round(h / cell))
    rgb = Image.new("RGB", im.size, (0, 0, 0))
    rgb.paste(im.convert("RGB"), (0, 0), im)
    small_rgb = rgb.resize((tw, th), Image.BOX)
    small_a = im.getchannel("A").resize((tw, th), Image.BOX)
    sp, sa = small_rgb.load(), small_a.load()
    out = Image.new("RGBA", (tw, th))
    o = out.load()
    for y in range(th):
        for x in range(tw):
            al = sa[x, y]
            if al < 110:
                o[x, y] = (0, 0, 0, 0)
            else:
                r, g, b = sp[x, y]
                k = 255 / al
                o[x, y] = (min(255, int(r * k)), min(255, int(g * k)), min(255, int(b * k)), 255)
    return out


smalls = [(p, shrink(cut_background(Image.open(p)))) for p in inputs]
strip = Image.new("RGB", (sum(s.width for _, s in smalls), max(s.height for _, s in smalls)))
x = 0
for _, s in smalls:
    strip.paste(s.convert("RGB"), (x, 0), s)
    x += s.width
pal = strip.quantize(ncol, method=Image.Quantize.MAXCOVERAGE, kmeans=4)


def clean(q):
    px = q.load()
    w, h = q.size
    for _ in range(2):
        changes = []
        for y in range(h):
            for x in range(w):
                c = px[x, y]
                if c[3] == 0:
                    continue
                nb = [px[x + dx, y + dy] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= x + dx < w and 0 <= y + dy < h]
                if c not in nb:
                    common = Counter(n for n in nb if n[3]).most_common(1)
                    if common and common[0][1] >= 2:
                        changes.append((x, y, common[0][0]))
        for x, y, c in changes:
            px[x, y] = c
    # A lone opaque pixel with no opaque neighbour goes.
    for y in range(h):
        for x in range(w):
            if px[x, y][3] and not any(0 <= x + dx < w and 0 <= y + dy < h and px[x + dx, y + dy][3]
                                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = (0, 0, 0, 0)
    return q


CH = max(s.height for _, s in smalls)  # as tall as the tallest view: no empty rows over a squat body
for i, (p, s) in enumerate(smalls):
    q = s.convert("RGB").quantize(palette=pal, dither=Image.Dither.NONE).convert("RGBA")
    q.putalpha(s.getchannel("A"))
    q = clean(q)
    sheet = Image.new("RGBA", (W, CH), (0, 0, 0, 0))
    sheet.paste(q, ((W - q.width) // 2, CH - q.height), q)
    name = os.path.splitext(os.path.basename(p))[0]
    sheet.save(os.path.join(out_dir, name + "_px.png"))
    # Where a point of the big picture lands: x = (X - left) / cell + offset (to place eyes and the like).
    print(name, q.size, "left/top", BOXES[i][:2], "cell %.2f" % CELLS[i], "offset", ((W - q.width) // 2, CH - q.height))
