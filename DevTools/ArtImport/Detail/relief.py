# Adds detail to a picture that is already in the game (Docs/BossLook.md): the old rows give the outline, the parts and
# the accents; a boss's own script (forge_keeper.py ...) says how its body bulges, what it is made of and where its
# cracks, rivets and folds are; the whole body is then lit once from one side, with cast shadows, and written as
# another MonsterPicture (MonsterPictureArt.<Class>.Detail.cs). Nothing of this runs in the game.
#   python3 -I DevTools/ArtImport/Detail/make.py [<boss> ...]
# Coordinates are the old picture's pixels; a whole number is the middle of a pixel.
import os, re
import numpy as np

SS = 4
ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/_Project/Scripts/Client/Art')
LETTERS = ''.join(chr(c) for c in list(range(97, 123)) + list(range(65, 91)) + list(range(48, 58)) + list(range(33, 127))
                  if chr(c) not in '."\\\' {}')
LETTERS = ''.join(dict.fromkeys(LETTERS))


def rgb(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def lum(c):
    return c[0] * 0.3 + c[1] * 0.59 + c[2] * 0.11


def noise(x, y, salt):
    # The same small hash as PixelNoise, so a picture comes out alike on every machine.
    x, y = np.asarray(x, dtype=np.int64).astype(np.uint32), np.asarray(y, dtype=np.int64).astype(np.uint32)
    with np.errstate(over='ignore'):
        h = x * np.uint32(374761393) + y * np.uint32(668265263) + np.uint32(salt * 2246822519 & 0xFFFFFFFF)
        h = (h ^ (h >> np.uint32(13))) * np.uint32(1274126177)
        h ^= h >> np.uint32(16)
    return (h & np.uint32(0xFFFF)).astype(float) / 65535


def smooth_noise(x, y, size, salt):
    gx, gy = np.asarray(x) / size, np.asarray(y) / size
    ix, iy = np.floor(gx).astype(int), np.floor(gy).astype(int)
    fx, fy = gx - ix, gy - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a, b, c, d = (noise(ix + i, iy + j, salt) for j in (0, 1) for i in (0, 1))
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def blur(a, w, r):
    # A blur over only what w says is there.
    k = np.exp(-0.5 * (np.arange(-2 * r, 2 * r + 1) / r) ** 2)
    def run(m):
        m = np.apply_along_axis(lambda v: np.convolve(v, k, 'same'), 0, m)
        return np.apply_along_axis(lambda v: np.convolve(v, k, 'same'), 1, m)
    return run(a * w) / np.maximum(run(w.astype(float)), 1e-6)


def load(cls):
    text = open(os.path.join(ART, f'MonsterPictureArt.{cls}.cs'), encoding='utf-8').read()
    pal = {m[0]: tuple(map(int, m[1:])) for m in re.findall(r"\['(.)'\] = new Rgba\((\d+), (\d+), (\d+)\)", text)}
    blocks = [re.findall(r'"([^"]*)"', b) for b in re.findall(r'new\[\]\s*\{(.*?)\}', text, re.S)]
    return pal, blocks


class View:
    def __init__(self, pal, rows, parts):
        self.h, self.w = len(rows), len(rows[0])
        self.letters = np.array([list(r) for r in rows])
        self.part = np.array([list(r) for r in parts])
        self.solid = self.letters != '.'
        self.old = np.zeros((self.h, self.w, 3))
        for y in range(self.h):
            for x in range(self.w):
                if self.solid[y, x]: self.old[y, x] = pal[rows[y][x]]
        self.y, self.x = np.mgrid[0:self.h, 0:self.w]
        self.Y, self.X = [(g + 0.5) / SS - 0.5 for g in np.mgrid[0:self.h * SS, 0:self.w * SS]]
        self.height = np.full(self.X.shape, -9.0)
        self.layer = np.zeros(self.X.shape, int)
        self.count = 0
        self.paint = {}
        self.forms = None

    # ---- The outline ----

    def carve(self, *points):
        for x, y in points: self.solid[y, x] = False; self.part[y, x] = '.'

    def grow(self, part, *points):
        for x, y in points: self.solid[y, x] = True; self.part[y, x] = part

    # ---- Places (masks by pixel) ----

    def poly(self, *pts, fine=False):
        X, Y = (self.X, self.Y) if fine else (self.x, self.y)
        c = np.zeros(X.shape, bool)
        for (x1, y1), (x2, y2) in zip(pts, pts[1:] + pts[:1]):
            if y1 == y2: continue
            c ^= ((y1 > Y) != (y2 > Y)) & (X < (x2 - x1) * (Y - y1) / (y2 - y1) + x1)
        return c

    def oval(self, cx, cy, rx, ry, fine=False):
        X, Y = (self.X, self.Y) if fine else (self.x, self.y)
        return ((X - cx) / rx) ** 2 + ((Y - cy) / ry) ** 2 <= 1

    def was(self, letters):
        return np.isin(self.letters, list(letters))

    def parts(self, letters):
        return np.isin(self.part, list(letters))

    # ---- Forms: each gives heights where it is, -inf elsewhere ----

    def ball(self, cx, cy, rx, ry, depth=None, z=0.0, turn=0.0, square=2.0):
        a = np.radians(turn)
        dx, dy = self.X - cx, self.Y - cy
        u, v = (dx * np.cos(a) + dy * np.sin(a)) / rx, (-dx * np.sin(a) + dy * np.cos(a)) / ry
        d = np.abs(u) ** square + np.abs(v) ** square
        return np.where(d < 1, z + (depth if depth is not None else min(rx, ry)) * np.maximum(0, 1 - d) ** (1 / square), -np.inf)

    # A limb through points (x, y, radius[, z]).
    def limb(self, *pts, depth=1.0, z=0.0):
        best = np.full(self.X.shape, -np.inf)
        for a, b in zip(pts, pts[1:]):
            ax, ay, ar, az = (tuple(a) + (0,))[:4]
            bx, by, br, bz = (tuple(b) + (0,))[:4]
            dx, dy = bx - ax, by - ay
            t = np.clip(((self.X - ax) * dx + (self.Y - ay) * dy) / max(dx * dx + dy * dy, 1e-6), 0, 1)
            r = ar + (br - ar) * t
            d = np.hypot(self.X - ax - dx * t, self.Y - ay - dy * t) / np.maximum(r, 1e-6)
            best = np.maximum(best, np.where(d < 1, z + az + (bz - az) * t + depth * r * np.sqrt(np.maximum(0, 1 - d * d)), -np.inf))
        return best

    # A plate with a rounded edge: flat (leaning by lean) inside the polygon, falling off over bevel at its rim.
    def slab(self, *pts, z=0.0, bevel=1.5, lean=(0, 0), bulge=0.0):
        inside = self.poly(*pts, fine=True)
        near = np.full(self.X.shape, 1e9)
        for (x1, y1), (x2, y2) in zip(pts, pts[1:] + pts[:1]):
            dx, dy = x2 - x1, y2 - y1
            t = np.clip(((self.X - x1) * dx + (self.Y - y1) * dy) / max(dx * dx + dy * dy, 1e-6), 0, 1)
            near = np.minimum(near, np.hypot(self.X - x1 - dx * t, self.Y - y1 - dy * t))
        k = np.clip(near / bevel, 0, 1)
        cx, cy = np.mean([p[0] for p in pts]), np.mean([p[1] for p in pts])
        far = max(max(np.hypot(p[0] - cx, p[1] - cy) for p in pts), 1)
        round_ = bulge * (1 - np.clip(np.hypot(self.X - cx, self.Y - cy) / far, 0, 1) ** 2)
        return np.where(inside, z + bevel * np.sqrt(np.maximum(0, 1 - (1 - k) ** 2)) + lean[0] * (self.X - cx) + lean[1] * (self.Y - cy) + round_, -np.inf)

    @staticmethod
    def melt(k, *forms):
        # Forms run into each other over about k.
        out = forms[0]
        for f in forms[1:]:
            a, b = np.where(np.isfinite(out), out, -1e3), np.where(np.isfinite(f), f, -1e3)
            h = np.maximum(k - np.abs(a - b), 0) / k
            m = np.maximum(a, b) + h * h * k * 0.25
            out = np.where(m > -500, m, -np.inf)
        return out

    # Lays a form over what is there. Its own number comes back, for telling what a pixel belongs to.
    def lay(self, form, where=None):
        on = np.isfinite(form)
        if where is not None: on &= np.repeat(np.repeat(where, SS, 0), SS, 1)
        self.count += 1
        self.height = np.where(on, form, self.height)
        self.layer = np.where(on, self.count, self.layer)
        return self.count

    # What no form covers yet: puffed up from its edge.
    def puff(self, z=-3.0, depth=1.0):
        d = np.zeros((self.h, self.w))
        m = self.solid.copy()
        while m.any():
            d += m
            p = np.pad(m, 1)
            m = m & p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]
        big = np.repeat(np.repeat(d, SS, 0), SS, 1)
        big = blur(big, big > 0, SS)
        self.lay(np.where(big > 0, z + depth * np.sqrt(np.maximum(big, 0)) * 1.6, -np.inf))

    # ---- Light ----

    def light(self, way=(-0.5, -0.75, 0.7), ambient=0.2, diffuse=0.75, shine=0.0, tight=18, shadow=0.3, reach=9, crease=0.12):
        L = np.array(way, float); L /= np.linalg.norm(L)
        big = np.repeat(np.repeat(self.solid, SS, 0), SS, 1)
        H = np.where(big, self.height, -9.0)
        gy, gx = np.gradient(H, 1 / SS)
        gx, gy = np.clip(gx, -3, 3), np.clip(gy, -3, 3)
        n = np.stack([-gx, -gy, np.ones_like(gx)], -1)
        n /= np.linalg.norm(n, axis=-1, keepdims=True)
        lit = np.clip((n * L).sum(-1), 0, 1)
        half = L + np.array([0, 0, 1.0]); half /= np.linalg.norm(half)
        spec = np.clip((n * half).sum(-1), 0, 1) ** tight
        # What stands between a spot and the light.
        flat = np.hypot(L[0], L[1])
        dark = np.zeros(H.shape)
        for s in np.arange(1.0, reach, 0.5):
            dx, dy = int(round(L[0] / flat * s * SS)), int(round(L[1] / flat * s * SS))
            moved = np.full(H.shape, -9.0)
            ys, xs = slice(max(0, dy), min(H.shape[0], H.shape[0] + dy)), slice(max(0, dx), min(H.shape[1], H.shape[1] + dx))
            yd, xd = slice(max(0, -dy), max(0, -dy) + ys.stop - ys.start), slice(max(0, -dx), max(0, -dx) + xs.stop - xs.start)
            moved[yd, xd] = H[ys, xs]
            dark = np.maximum(dark, np.clip((moved - H - s * L[2] / flat - 0.4) / 0.8, 0, 1))
        deep = np.clip(blur(H, big, int(1.6 * SS)) - H, 0, 4)
        tone = ambient + diffuse * lit * (1 - 0.75 * dark) + shine * spec * (1 - dark) - shadow * dark - crease * deep
        def down(a):
            c = np.maximum(big.reshape(self.h, SS, self.w, SS).sum((1, 3)), 1)
            return (np.where(big, a, 0)).reshape(self.h, SS, self.w, SS).sum((1, 3)) / c
        self.tone = down(tone)
        self.normal = np.stack([down(n[..., i]) for i in range(3)], -1)
        self.z = down(H)
        self.over = self.layer[SS // 2::SS, SS // 2::SS]
        self.shaded = down(dark)
        self.stuff = np.full((self.h, self.w), '', dtype=object)
        self.glow = np.zeros((self.h, self.w, 3))
        return self

    # ---- Detail, as changes of tone, so that it stays in the light ----

    def add(self, amount, *points):
        for x, y in points:
            if 0 <= x < self.w and 0 <= y < self.h: self.tone[y, x] += amount

    def path(self, *pts):
        out = []
        for (x1, y1), (x2, y2) in zip(pts, pts[1:]):
            n = max(abs(x2 - x1), abs(y2 - y1), 1)
            for i in range(n + 1):
                p = (int(np.floor(x1 + (x2 - x1) * i / n + 0.5)), int(np.floor(y1 + (y2 - y1) * i / n + 0.5)))
                if not out or out[-1] != p: out.append(p)
        return out

    # A groove: dark, its far lip (away from the light: side) catching it.
    def seam(self, *pts, deep=0.22, lip=0.1, side=(1, 1)):
        p = self.path(*pts)
        self.add(-deep, *p)
        self.add(lip, *[(x + side[0], y + side[1]) for x, y in p if (x + side[0], y + side[1]) not in p])

    # An edge that stands out: bright, dark behind it.
    def ridge(self, *pts, high=0.2, low=0.15, side=(1, 1)):
        p = self.path(*pts)
        self.add(high, *p)
        self.add(-low, *[(x + side[0], y + side[1]) for x, y in p if (x + side[0], y + side[1]) not in p])

    def rivets(self, *points, high=0.3, low=0.2):
        self.add(high, *points)
        self.add(-low, *[(x + 1, y + 1) for x, y in points])

    def grain(self, where, amount, size, salt, stretch=(1, 1)):
        n = smooth_noise(self.x * stretch[0], self.y * stretch[1], size, salt)
        self.tone = np.where(where, self.tone + (n - 0.5) * 2 * amount, self.tone)

    # The old picture's own light and dark, kept as much as amount says.
    def keep(self, where, amount, of=None):
        l = self.old @ np.array([0.3, 0.59, 0.11]) / 255
        m = where & self.solid
        if not m.any(): return
        a, b = np.percentile(l[m], [5, 95])
        self.tone = np.where(m, self.tone + amount * (np.clip((l - a) / max(b - a, 0.02), 0, 1) - 0.5) * 2, self.tone)

    def be(self, stuff, where):
        self.stuff[where & self.solid] = stuff

    # A coloured light at a point, a little out of the picture (z), on what faces it.
    def lamp(self, x, y, z, reach, colour, strength, where=None, steps=3):
        dx, dy, dz = x - self.x, y - self.y, z - np.clip(self.z, -6, 12)
        d = np.sqrt(dx * dx + dy * dy + dz * dz)
        face = np.clip((self.normal[..., 0] * dx + self.normal[..., 1] * dy + self.normal[..., 2] * dz) / np.maximum(d, 0.5), 0, 1)
        k = strength * face * np.clip(1 - np.hypot(dx, dy) / reach, 0, 1) ** 1.3
        k = np.round(k * steps) / steps
        if where is not None: k = k * where
        self.glow += k[..., None] * np.array(rgb(colour))

    def dot(self, colour, *points):
        for p in points: self.paint[p] = rgb(colour)

    # ---- Out ----

    # Tones to a stuff's ramp, dark to light. A pixel alone among its own is smoothed over.
    def colours(self, ramps, lone=True):
        level = np.zeros((self.h, self.w), int)
        for name, ramp in ramps.items():
            m = self.stuff == name
            level[m] = np.clip((self.tone[m] * len(ramp)).astype(int), 0, len(ramp) - 1)
        if lone:
            was = level.copy()
            for y in range(self.h):
                for x in range(self.w):
                    if not self.solid[y, x]: continue
                    near = [was[b, a] for a, b in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1))
                            if 0 <= a < self.w and 0 <= b < self.h and self.solid[b, a] and self.stuff[b, a] == self.stuff[y, x]]
                    if len(near) >= 3 and all(n < was[y, x] for n in near) and was[y, x] - max(near) < 2: level[y, x] = max(near)
                    elif len(near) >= 3 and all(n > was[y, x] for n in near) and min(near) - was[y, x] < 2: level[y, x] = min(near)
        out = np.zeros((self.h, self.w, 3))
        for name, ramp in ramps.items():
            m = self.stuff == name
            out[m] = np.array([rgb(c) for c in ramp], float)[level[m]]
        left = self.solid & ~np.isin(self.stuff, list(ramps))
        if left.any(): raise SystemExit(f'no stuff at {[(int(x), int(y)) for y, x in np.argwhere(left)][:8]}')
        # A lamp takes the stuff's own cold colour away as it adds its own.
        glow = self.glow * (0.35 + 0.65 * np.clip(self.tone, 0, 1))[..., None]
        out = np.clip(out * (1 - 0.7 * np.clip(glow.max(-1, keepdims=True) / 160, 0, 1)) + glow, 0, 255)
        for (x, y), c in self.paint.items(): out[y, x] = c
        self.out = np.where(self.solid[..., None], np.round(out), 0).astype(int)
        return self


def fewer(views, most):
    # The nearest two colours become one (the commoner) until they fit.
    count = {}
    for v in views:
        for y, x in np.argwhere(v.solid): count[tuple(v.out[y, x])] = count.get(tuple(v.out[y, x]), 0) + 1
    into = {}
    def apart(a, b):
        r = (a[0] + b[0]) / 2
        return (2 + r / 256) * (a[0] - b[0]) ** 2 + 4 * (a[1] - b[1]) ** 2 + (2 + (255 - r) / 256) * (a[2] - b[2]) ** 2
    colours = sorted(count)
    while True:
        best = min(((apart(a, b), a, b) for i, a in enumerate(colours) for b in colours[i + 1:]), default=None)
        if best is None or (len(colours) <= most and best[0] > 60): break
        _, a, b = best
        if count[a] < count[b]: a, b = b, a
        count[a] += count[b]; into[b] = a; colours.remove(b)
    for v in views:
        for y, x in np.argwhere(v.solid):
            c = tuple(int(k) for k in v.out[y, x])
            while c in into: c = into[c]
            v.out[y, x] = c
    return sorted((tuple(int(k) for k in c) for c in colours), key=lum)


def write(cls, what, views, most=72):
    pal, _ = load(cls)
    outline = min(pal.values(), key=lum)
    colours = fewer(views, min(most, len(LETTERS)))
    letter = {c: LETTERS[i] for i, c in enumerate(colours)}
    lines = ['using System.Collections.Generic;', '', 'namespace Game.Client', '{',
             f'    // {what}', '    // the same outline, parts and size with its detail worked over (Docs/BossLook.md).',
             f'    // Made by DevTools/ArtImport/Detail/make.py; the picture before it is MonsterPictureArt.{cls}.cs.',
             '    static partial class MonsterPictureArt', '    {',
             f'        static readonly MonsterPicture {cls}Detail = new MonsterPicture(',
             '            new Dictionary<char, Rgba>', '            {']
    lines += [f"                ['{letter[c]}'] = new Rgba({c[0]}, {c[1]}, {c[2]})," for c in colours]
    lines += ['            },']
    for i, v in enumerate(views):
        for j, get in enumerate((lambda x, y: letter[tuple(int(k) for k in v.out[y, x])], lambda x, y: v.part[y, x])):
            lines += ['            new[]', '            {']
            lines += ['                "' + ''.join(get(x, y) if v.solid[y, x] else '.' for x in range(v.w)) + '",' for y in range(v.h)]
            lines += ['            },']
    lines += [f'            new Rgba({outline[0]}, {outline[1]}, {outline[2]}));', '    }', '}', '']
    open(os.path.join(ART, f'MonsterPictureArt.{cls}.Detail.cs'), 'w', encoding='utf-8').write('\n'.join(lines))
    return colours
