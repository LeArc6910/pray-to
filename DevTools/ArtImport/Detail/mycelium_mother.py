# The mother of the mycelium: a great pale cap with small magenta ones growing on it, a stern face in its shade, roots.
import numpy as np

CLASS = 'MyceliumMother'
WHAT = "The mycelium's mother with her cap worked over: streaks and warts down to a rolled rim, gills under it, a fibrous stalk."
RAMPS = {
    'cap': ['#2c1545', '#442b55', '#5e4568', '#785d7a', '#937b83', '#ada08b', '#beb78a', '#ccc893', '#dbdaa4', '#ebecbf'],
    'gill': ['#1f0a3a', '#2c1747', '#3c2653', '#4e3760', '#63496d', '#785d7a', '#8f7486'],
    'flesh': ['#2c1545', '#48305a', '#64496c', '#80657e', '#a08e88', '#bdb291', '#d2cd9d', '#e0e1b1', '#eff0cb'],
}
# Her light comes from the right, as it did.
LIGHT = dict(way=(0.5, -0.72, 0.72), ambient=0.17, diffuse=0.7, shine=0.1, tight=10, shadow=0.08, reach=8, crease=0.06)


def little(v, x, y, big=True, dim=False, shade=True):
    # One of her young: a round cap lit from the right, and the shade it casts to the left below.
    top, mid, low, dark = ('#b41cae', '#8c1290', '#640c70', '#3c0a50') if dim else ('#ff6cf0', '#e404cc', '#a80aa6', '#5e0a6c')
    if big:
        v.dot(mid, (x, y - 1), (x + 1, y), (x, y)); v.dot(top, (x + 1, y - 1)); v.dot(low, (x - 1, y - 1), (x - 1, y)); v.dot(dark, (x - 1, y + 1), (x, y + 1), (x + 1, y + 1))
    else:
        v.dot(mid, (x, y)); v.dot(top, (x + 1, y)); v.dot(dark, (x, y + 1), (x + 1, y + 1))
    if shade: v.add(-0.18, (x - 2, y + 1), (x - 2, y), (x - 1, y + 2), (x, y + 2))


def streaks(v, where, cx, cy, salt, much=0.13, wide=1.0):
    # The skin's fine lines, from the crown down to the rim, broken here and there.
    a = np.arctan2((v.y - cy) * wide, v.x - cx); r = np.hypot(v.x - cx, (v.y - cy) * wide)
    line = np.sin(a * 17 + 1.2 * np.sin(r * 0.35 + salt))
    from relief import smooth_noise
    gaps = smooth_noise(v.x, v.y, 4, salt)
    v.tone = np.where(where, v.tone - much * np.clip(line - 0.35, 0, 1) * 1.5 * np.clip((r - 5) / 8, 0, 1) * (gaps > 0.4), v.tone)


def warts(v, *spots):
    # Scraps of the veil she grew out of, lying on the skin.
    for x, y, w in spots:
        v.add(0.17, *[(x + i, y) for i in range(w)]); v.add(0.08, *[(x + i, y - 1) for i in range(1, w)])
        v.add(-0.18, *[(x + i - 1, y + 1) for i in range(w)])


def roots(v, where):
    # Each stands out in front of the stalk, round, darker where it leaves it and where it turns under at the end.
    v.lay(np.where(v.first > -5, v.first + 11, -np.inf), where)


def bark(v, where):
    v.be('flesh', where)
    v.tone = np.where(where, v.tone - 0.1 * np.clip((41.5 - v.y) / 2, 0, 1) - 0.12 * np.clip((v.y - 43) / 3, 0, 1) - 0.08 * np.clip((20 - v.x) / 8, 0, 1), v.tone)
    v.keep(where, 0.16)
    v.grain(where, 0.05, 1.4, 63)


def side(v):
    v.puff(z=-4, depth=1.5); v.first = v.height.copy()
    cap = v.parts('H')
    crown = cap & v.poly((-1, -1), (51, -1), (51, 20.2), (46, 20.6), (42, 19.6), (38, 18.7), (31, 17.3), (24, 16), (14, 15.7), (8, 16.2), (3, 18.6), (-1, 19))
    under = cap & ~crown
    stalk = v.parts('BE')
    v.lay(v.melt(3, v.limb((25, 20, 5.6), (24.8, 28, 7), (24.6, 34, 8.4), (24.8, 40, 11), z=0), v.ball(25.4, 34, 7.4, 6, 7, z=1.4)), stalk)
    v.lay(np.where(np.isfinite(v.X), -2.0, 0), under)
    # A dome a little lopsided, its low rolled rim.
    v.lay(v.melt(4, v.ball(25.5, 17.6, 22, 17.6, 12, z=1), v.ball(28, 11, 13, 10.5, 9, z=4), v.ball(13, 14, 8, 5, 4.4, z=5.4)), crown)
    roots(v, v.parts('LM'))
    v.light(**LIGHT)
    v.be('cap', crown); v.be('gill', under); v.be('flesh', stalk)
    bark(v, v.parts('LM'))
    v.tone[crown] += 0.03
    v.keep(crown, 0.08)
    v.grain(crown, 0.06, 3.4, 61)
    streaks(v, crown, 25.5, -2, 5)
    # The rim: a bright lip toward the light and a dark line above it.
    for x in range(v.w):
        ys = np.nonzero(crown[:, x])[0]
        if len(ys) and ys[-1] > 13:
            v.add(0.1 if x > 13 else 0.05, (x, ys[-1])); v.add(-0.1, (x, ys[-1] - 2))
            if x % 7 in (2, 3): v.add(-0.12, (x, ys[-1]))
    # Gills run out from the stalk to the edge; the edge itself turns up and catches a little.
    dx, dy = v.x - 25.0, (v.y - 13.5) * 1.7
    r, a = np.hypot(dx, dy), np.arctan2(dy, dx)
    wave = np.cos(a * 30)
    base = 0.46 + 0.012 * (v.x - 25) + 0.25 * np.clip((r - 9) / 12, 0, 1) - 0.36 * np.clip((r - 19) / 6, 0, 1)
    tone = base + (0.14 + 0.06 * (v.x > 25)) * wave * np.clip((r - 7) / 6, 0, 1)
    # The crown throws its shade over the upper part.
    for x in range(v.w):
        ys = np.nonzero(under[:, x])[0]
        if len(ys):
            for k in range(3):
                if ys[0] + k <= ys[-1]: tone[ys[0] + k, x] -= (0.2, 0.12, 0.05)[k]
            tone[ys[-1], x] = 0.26 + 0.2 * np.clip((x - 20) / 20, 0, 1)
    v.tone = np.where(under, tone, v.tone)
    # The stalk: long fibres that spread with it to the roots; the cap's shade over the brow, her left side falling to violet.
    spread = (v.x - 24.9) / (6.2 + 0.32 * np.clip(v.y - 24, 0, 20))
    fibre = np.sin(spread * 15 + 0.6 * np.sin(v.y * 0.5))
    v.tone = np.where(stalk, np.minimum(v.tone + 0.05, 0.94) - 0.2 * np.clip(fibre - 0.25, 0, 1) * np.clip((v.y - 30) / 4, 0, 1) - 0.36 * np.clip((27.5 - v.y) / 4, 0, 1) - 0.12 * np.clip(-spread - 0.45, 0, 1), v.tone)
    v.keep(stalk, 0.1)
    # The face: the brow lost in the cap's shade, narrow eyes drawn down to the middle, folds down to a set mouth.
    face = (v.y >= 28) & (v.y <= 32) & (v.x >= 20) & (v.x <= 30)
    v.tone[face] = np.maximum(v.tone, 0.64)[face]
    for y, tone in ((25, 0.22), (26, 0.3), (27, 0.44)): v.tone[(v.y == y) & (v.x > 19) & (v.x < 32) & stalk] = tone + 0.012 * np.arange(12)[(np.arange(20, 32) < 32) & stalk[y, 20:32]]
    v.add(0.12, (24, 27), (25, 27)); v.add(0.08, (24, 28), (25, 28), (24, 29), (25, 29))
    v.add(-0.16, (20, 28), (29, 28), (22, 29), (27, 29), (21, 28), (22, 28), (28, 28), (27, 28))
    v.add(-0.2, (22, 30), (21, 31), (28, 30), (29, 31)); v.add(-0.12, (21, 32), (29, 32))
    v.dot('#5e4668', (24, 31), (25, 31), (26, 31)); v.dot('#b3a48c', (23, 32), (27, 32)); v.add(0.08, (24, 32), (25, 32), (26, 32)); v.add(-0.12, (24, 33), (25, 33), (26, 33))
    # The eyes go with the face, not with the cap over it: they used to be left behind and drawn twice in a pose.
    v.part[v.part == 'E'] = 'B'
    for x, y in ((21, 27), (22, 27), (23, 28), (28, 27), (27, 27), (26, 28)): v.dot('#1f0f2c', (x, y)); v.part[y, x] = 'e'
    # Old folds in the flesh.
    v.seam((20, 34), (23, 35), (26, 34), deep=0.12, lip=0.06, side=(0, 1)); v.seam((27, 36), (31, 35), deep=0.12, lip=0.06, side=(0, 1)); v.seam((18, 37), (21, 38), deep=0.1, lip=0.05, side=(0, 1))
    warts(v, (22, 4, 2), (26, 8, 3), (32, 10, 2), (15, 12, 3), (29, 13, 2), (23, 12, 2), (18, 6, 2), (37, 16, 2), (10, 13, 2))
    little(v, 29, 4); little(v, 19, 9); little(v, 36, 13); little(v, 10, 9, shade=False); little(v, 43, 14, shade=False)
    little(v, 36, 6, shade=False); v.dot('#ff6cf0', (37, 6)); v.dot('#e404cc', (36, 5)); v.dot('#a80aa6', (37, 7))
    little(v, 24, 6, big=False, shade=False, dim=True); little(v, 14, 13, big=False, shade=False, dim=True)
    v.colours(RAMPS)


def back(v):
    v.puff(z=-4, depth=1.5); v.first = v.height.copy()
    cap = v.parts('H')
    crown = cap & v.poly((-1, -1), (51, -1), (51, 22), (43, 23.5), (40, 26.6), (35, 28.6), (30, 29.4), (24, 29.8), (17, 29.4), (11, 28.6), (6, 25), (-1, 22))
    under = cap & ~crown
    stalk = v.parts('BE')
    v.lay(v.melt(3, v.limb((25, 28, 6.5), (25, 34, 8.4), (25, 40, 11)), v.ball(27, 35, 7, 5, 6, z=1.4)), stalk & (v.x > 14) & (v.x < 35))
    # Roots thrown out to the sides, half in her shade.
    v.lay(v.limb((15, 32, 2.6), (11, 34, 2), (6, 35, 1.4)), stalk & (v.x < 15)); v.lay(v.limb((33, 32, 3), (37, 33.4, 2.4), (43, 35.4, 1.4)), stalk & (v.x > 34))
    v.lay(np.where(np.isfinite(v.X), -2.0, 0), under)
    v.lay(v.melt(4, v.ball(24.5, 18, 20, 15.4, 12, z=1), v.ball(28, 14, 12, 9.5, 8, z=5), v.ball(33, 22, 7, 5, 4, z=6)), crown)
    roots(v, v.parts('LM'))
    v.light(**LIGHT)
    v.be('cap', crown); v.be('gill', under); v.be('flesh', stalk)
    bark(v, v.parts('LM'))
    v.tone[crown] += 0.03
    v.keep(crown, 0.07)
    v.grain(crown, 0.06, 3.4, 71)
    streaks(v, crown, 26, 6, 8, wide=1.3)
    for x in range(v.w):
        ys = np.nonzero(crown[:, x])[0]
        if len(ys) and 9 < x < 40:
            v.add(0.1 if x > 17 else 0.06, (x, ys[-1])); v.add(-0.12, (x, ys[-1] - 2))
            if x % 6 in (1, 2): v.add(-0.12, (x, ys[-1]))
    v.tone = np.where(under, np.where(v.y == 30, 0.2, 0.32) + 0.12 * np.cos((v.x - 25) * 1.9) + 0.008 * (v.x - 25), v.tone)
    spread = (v.x - 25) / (7.4 + 0.4 * np.clip(v.y - 31, 0, 20))
    fibre = np.sin(spread * 15 + 0.6 * np.sin(v.y * 0.5))
    v.tone = np.where(stalk, np.minimum(v.tone + 0.03, 0.94) - 0.2 * np.clip(fibre - 0.25, 0, 1) - 0.3 * np.clip((34 - v.y) / 3.5, 0, 1), v.tone)
    v.keep(stalk & (v.x > 14) & (v.x < 35), 0.1)
    v.tone[stalk & (v.x > 34) & (v.y < 36)] = np.minimum(v.tone, 0.3 - 0.05 * (v.y % 3 == 0) + 0.1 * (v.y == 33))[stalk & (v.x > 34) & (v.y < 36)]
    v.tone[stalk & (v.x < 14) & (v.y < 36)] = np.minimum(v.tone, 0.24 + 0.08 * (v.y == 33))[stalk & (v.x < 14) & (v.y < 36)]
    v.seam((21, 36), (24, 37), (27, 36), deep=0.12, lip=0.06, side=(0, 1)); v.seam((27, 34), (31, 35), deep=0.12, lip=0.06, side=(0, 1))
    warts(v, (23, 8, 3), (28, 11, 3), (30, 17, 2), (27, 21, 3), (23, 24, 3), (38, 16, 2), (39, 21, 2), (15, 11, 2), (11, 20, 2), (16, 25, 2), (33, 26, 2), (25, 15, 2))
    little(v, 35, 12); little(v, 21, 17); little(v, 35, 21); little(v, 14, 22)
    little(v, 13, 9, shade=False); little(v, 7, 15, shade=False); little(v, 38, 9, shade=False)
    little(v, 11, 31, shade=False, dim=True); little(v, 28, 25, big=False, shade=False, dim=True); little(v, 19, 8, big=False, shade=False, dim=True)
    v.colours(RAMPS)
