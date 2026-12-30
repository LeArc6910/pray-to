# The geode's lord: a golem of dark cave rock, its chest broken open on an amethyst hollow, crystals grown over its shoulders.
import numpy as np
from relief import noise

CLASS = 'GeodeGolem'
WHAT = 'The geode golem with its rock chiselled into planes, its crystals cut as prisms and its chest a hollow lined with amethyst.'
RAMPS = {
    'rock': ['#090918', '#121330', '#1b1c45', '#2a2b54', '#3b3d60', '#51546f', '#666a84', '#8587a0', '#aeaec0', '#d2d2dc'],
    'teal': ['#0a1c4c', '#0c2c70', '#0d5285', '#1373a0', '#188fb6', '#25b8cf', '#33dee5', '#b4f8f4'],
    'pink': ['#250560', '#4a0c8c', '#7419b4', '#a228d4', '#e62def', '#f07cf2', '#fbc6fb'],
    'blue': ['#0a1a50', '#0f2c86', '#163ad0', '#3a55cc', '#5668be', '#8ea4ea', '#cad8fb'],
    'geode': ['#12022e', '#210552', '#300779', '#460990', '#5d119f', '#7a1cba', '#8c24cf', '#ac46de', '#ca67ec', '#e8a4f8', '#fbdcff'],
}
LIGHT = dict(way=(-0.42, -0.76, 0.72), ambient=0.1, diffuse=0.66, shine=0.04, tight=10, shadow=0.2, reach=7, crease=0.1)


def closed(v):
    # Gaps wholly inside the body: rock goes there, not the floor behind it.
    out = np.zeros((v.h + 2, v.w + 2), bool); solid = np.pad(v.solid, 1)
    todo = [(0, 0)]; out[0, 0] = True
    while todo:
        y, x = todo.pop()
        for a, b in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
            if 0 <= a < v.h + 2 and 0 <= b < v.w + 2 and not out[a, b] and not solid[a, b]: out[a, b] = True; todo.append((a, b))
    hole = ~out[1:-1, 1:-1] & ~v.solid
    while hole.any():
        for y, x in np.argwhere(hole):
            near = [v.part[b, a] for a, b in ((x - 1, y), (x, y + 1), (x + 1, y), (x, y - 1)) if v.solid[b, a]]
            if not near: continue
            beside = [v.old[b, a] for a, b in ((x - 1, y), (x, y + 1), (x + 1, y), (x, y - 1)) if v.solid[b, a]]
            v.grow(max(near, key=near.count), (int(x), int(y))); v.old[y, x] = max(beside, key=lambda c: c.sum()); hole[y, x] = False


def planes(v, where, size, amount, salt):
    # Rock breaks along planes: cells of one tone each, the edge between two worn light or sunk dark.
    gy, gx = np.mgrid[-1:v.h // size + 3, -1:v.w // size + 3]
    px, py = (gx + noise(gx + 9, gy + 9, salt)) * size, (gy + noise(gx + 9, gy + 9, salt + 1)) * size
    d = np.hypot(v.x[..., None, None] - px, (v.y[..., None, None] - py) * 1.2).reshape(v.h, v.w, -1)
    cell = d.argmin(-1)
    tone = (noise(cell, cell * 0 + 5, salt + 2) - 0.5) * 2 * amount
    v.tone[where] += tone[where]
    lower = where & (cell != np.roll(cell, -1, 0)); right = where & (cell != np.roll(cell, -1, 1))
    v.tone[lower] -= amount * 0.7; v.tone[np.roll(lower, 1, 0) & where & ~lower] += amount * 0.55
    v.tone[right & ~lower] -= amount * 0.35


def crack(v, *points):
    p = v.path(*points)
    v.add(-0.2, *p); v.add(0.08, *[(x + 1, y) for x, y in p[::2] if (x + 1, y) not in p])


def chip(v, *points):
    for x, y in points: v.add(0.18, (x, y)); v.add(0.08, (x + 1, y)); v.add(-0.16, (x + 1, y + 1), (x, y + 1))


def gem(v, stuff, base, tip, wide, where=None, bright=0.0, keen=1.6, step=0.12):
    # A prism from base to tip: a lit face, an edge that catches the light, a face in shade, a point.
    bx, by = base; tx, ty = tip
    long = np.hypot(tx - bx, ty - by); ux, uy = (tx - bx) / long, (ty - by) / long
    along = (v.x - bx) * ux + (v.y - by) * uy; across = (v.x - bx) * -uy + (v.y - by) * ux
    if -uy < 0: across = -across
    half = wide / 2 * np.clip((long - along + 0.45) / (wide * 0.5 * keen), 0, 1)
    on = (along > -0.6) & (along <= long + 0.5) & (np.abs(across) <= half + 0.05) & v.solid
    if where is not None: on &= where
    s = across / max(wide / 2, 0.5)
    face = np.where(s < -0.34, 0.56, np.where(s < 0.22, 0.74, 0.3))
    tone = face + 0.22 * (along / long - 0.5) + bright
    # A step of growth across it, and the root sunk in the rock.
    tone = np.where(np.abs(along - long * 0.42 - 0.35 * across) < 0.5, tone - step, tone)
    tone = np.where(along < 0.8, tone - 0.22, tone)
    tone = np.where(along > long - 0.6, np.maximum(tone, 0.88 + bright), tone)
    v.be(stuff, on); v.tone[on] = tone[on]
    # Crystals grow from the shoulders: one never comes apart where the head moves.
    v.part[on & (v.part == 'H')] = 'B'
    shade = np.zeros_like(on); shade[1:, 1:] = on[:-1, :-1]
    shade &= v.solid & ~on & (v.stuff == 'rock'); v.tone[shade] -= 0.14
    return on


def rock(v, salt):
    v.be('rock', v.solid)
    v.keep(v.solid, 0.26)
    planes(v, v.solid, 6, 0.1, salt)
    v.grain(v.solid, 0.025, 2.2, salt + 7)
    # Dark rock is still navy, and lit rock still grey: black is for the gaps, white for chips and crystal.
    t = np.maximum(v.tone, 0)
    v.tone = np.where(t < 0.24, 0.24 - (0.24 - t) * 0.42, np.where(t > 0.66, 0.66 + (t - 0.66) * 0.35, t))


def hollow(v, inside, cx, cy, gems):
    # Deepest in the middle of its top, where the lip shades it; its floor and far wall lined with crystal.
    v.be('geode', inside)
    d = np.hypot((v.x - cx) / 7.5, (v.y - (cy - 1.5)) / 6.5)
    v.tone[inside] = (0.04 + 0.34 * np.clip(d, 0, 1.2) ** 1.6 + 0.012 * (v.y - cy))[inside]
    v.grain(inside, 0.05, 1.6, 55)
    for base, tip, wide, bright in gems: gem(v, 'geode', base, tip, wide, inside, bright, 1.3, 0)
    lip = inside & ~np.roll(inside, 1, 0); v.tone[lip] = np.minimum(v.tone, 0.26)[lip]


def side(v):
    inside = v.was('bein') & (v.x > 18) & (v.x < 35) & (v.y > 14) & (v.y < 27)
    inside |= v.poly((20.6, 15.6), (32.6, 14.6), (34, 19), (33.4, 24), (31, 26.4), (21, 26.4), (19.6, 22), (19.6, 18))
    closed(v)
    v.puff(z=-4, depth=1.2)
    head, body, arm, legs = v.parts('H'), v.parts('B'), v.parts('A'), v.parts('LM')
    fist = (body | legs) & v.poly((-1, 21.6), (8, 21), (10, 24), (9.4, 31), (9, 36), (-1, 36))
    trunk = body & ~fist
    v.lay(v.melt(3, v.ball(23, 24, 17, 14, 8, z=0), v.ball(24, 11, 14, 9, 6, z=0)), trunk | head)
    v.lay(v.ball(10.4, 13.4, 7.4, 6.6, 6, z=3, square=2.6), trunk & (v.x < 18)); v.lay(v.ball(37.6, 12, 5.6, 6, 5, z=3, square=2.6), trunk & (v.x > 32))
    v.lay(v.limb((9, 17, 4.6), (6.4, 21.6, 4.6), z=2), body & (v.x < 12))
    v.lay(v.ball(4.8, 27.6, 6, 6.4, 6, z=5, square=2.7), fist)
    # Stones round the hollow, and the belly under it.
    v.lay(v.ball(17, 18.6, 3, 7, 4, z=6, square=2.6), trunk); v.lay(v.ball(36, 17.6, 2.8, 5.6, 4, z=6, square=2.6), trunk)
    v.lay(v.ball(27, 28.4, 8.4, 2.4, 3, z=6, square=2.6), trunk)
    v.lay(v.ball(14.6, 32.6, 4.8, 4.4, 5, z=5, square=2.5), (trunk | legs) & (v.y > 27)); v.lay(v.ball(33.6, 33, 4.4, 4.4, 5, z=5, square=2.5), (trunk | legs) & (v.y > 27))
    v.lay(v.slab((20.6, -1), (29.6, -1), (31, 5), (30.6, 12), (28, 15.4), (22, 15.4), (20, 11), (19.6, 5), z=5, bevel=3, bulge=2), head)
    v.lay(v.ball(25.6, 5, 5.8, 2, 2, z=7, square=2.8), head)
    v.lay(v.ball(14.6, 40, 5.4, 4.4, 5, z=3, square=2.7), legs & (v.x < 21) & (v.y > 34)); v.lay(v.ball(33, 40, 6.4, 4.4, 5, z=3, square=2.7), legs & (v.x > 25) & (v.y > 34))
    v.lay(v.limb((40.4, 15, 3.4), (41.6, 20, 3.8), z=4), arm); v.lay(v.ball(44.4, 26.6, 5.8, 6.4, 6, z=6, square=2.7), arm)
    v.light(**LIGHT)
    v.tone[v.solid] = 0.15 + 0.62 * np.clip(v.tone[v.solid], 0, 0.95)
    rock(v, 31)
    # A brow with a slit of shade under it, a line of a mouth: a face the rock only hints at.
    v.tone[7, 23:30] = 0.02; v.tone[8, 24:30] = 0.1; v.add(0.12, *v.path((23, 6), (29, 6))); v.add(-0.12, (22, 7), (30, 7))
    v.tone[12, 24:29] = 0.06; v.add(0.08, *v.path((24, 13), (27, 13)))
    crack(v, (23, 1), (24, 3), (23, 5)); crack(v, (29, 2), (28, 4))
    for x in (2, 4, 6): v.add(-0.2, *v.path((x, 28), (x, 31))); v.add(0.08, (x + 1, 28))
    for x in (43, 45, 47): v.add(-0.18, *v.path((x, 28), (x, 31))); v.add(0.07, (x + 1, 28))
    for x in (12, 14, 16, 31, 34, 37): v.add(-0.2, (x, 41), (x, 42)); v.add(0.12, (x + 1, 41))
    crack(v, (8, 14), (10, 16), (9, 19)); crack(v, (16, 15), (18, 18), (17, 22)); crack(v, (21, 30), (23, 33), (22, 35)); crack(v, (36, 15), (35, 19), (37, 21))
    crack(v, (13, 31), (15, 33), (14, 35)); crack(v, (34, 31), (33, 34)); crack(v, (41, 16), (40, 19)); crack(v, (29, 31), (27, 33)); crack(v, (4, 23), (6, 25))
    chip(v, (8, 12), (34, 14), (24, 28), (30, 28), (12, 30), (32, 30), (41, 23), (3, 24), (12, 38), (31, 38), (22, 11))
    hollow(v, inside, 27, 20, [((23.4, 13.6), (24.4, 18), 3.4, -0.2), ((27.6, 13), (27.4, 16.8), 3, -0.26), ((31.4, 13.4), (30, 18.2), 3.6, -0.16), ((18.6, 17.4), (23, 19.4), 3.4, -0.08), ((35, 17), (31, 19.4), 3.6, -0.04),
                               ((23, 27), (22.6, 21), 3.4, -0.16), ((28.4, 27), (28.4, 22), 4, -0.14), ((18.8, 24), (22.4, 21.6), 3.4, 0.02), ((35, 24), (31.6, 21.4), 3.8, 0.06),
                               ((25.6, 27.4), (24.8, 21), 4.6, 0.06), ((30.6, 27.4), (30.4, 22.4), 4, 0.1), ((28, 27.6), (27.8, 24.4), 3, 0.14), ((21.6, 27.4), (21.4, 24), 3, 0.1)])
    # The broken edge, pale where it catches the light.
    ring = v.solid & ~inside & (np.roll(inside, 1, 0) | np.roll(inside, -1, 0) | np.roll(inside, 1, 1) | np.roll(inside, -1, 1))
    v.tone[ring] = np.where(v.y > 25, 0.74, np.where(v.y < 16, 0.46, 0.62))[ring] - 0.12 * (noise(v.x, v.y, 77)[ring] > 0.6)
    v.lamp(27, 21, 9, 15, '#7a2ad0', 0.5, v.solid & ~inside)
    for g in (('teal', (17, 7), (17, 0), 4.1), ('teal', (12, 7), (11, 2), 4.3), ('pink', (14, 8), (15, 3), 2.9), ('blue', (10, 9), (7, 6), 3.7), ('pink', (11, 9), (9, 5), 2.9), ('teal', (8, 10), (4, 9), 3.3), ('blue', (6, 14), (3, 12), 2.7),
              ('teal', (12, 12), (11, 8), 3.7), ('teal', (16, 11), (15, 6), 3.1), ('pink', (17, 13), (15, 10), 3.3),
              ('blue', (32, 7), (31, 3), 2.9), ('teal', (33, 7), (33, 1), 4.1), ('pink', (34, 8), (35, 5), 2.7), ('teal', (36, 10), (36, 4), 3.7), ('pink', (37, 9), (38, 3), 3.5), ('teal', (39, 10), (42, 7), 3.3), ('teal', (38, 12), (37, 8), 3.7), ('pink', (38, 14), (39, 10), 3.5), ('teal', (41, 13), (43, 10), 3.1)):
        gem(v, *g)
    v.colours(RAMPS)


def back(v):
    closed(v)
    v.puff(z=-4, depth=1.2)
    head, body, arm, legs = v.parts('H'), v.parts('B'), v.parts('A'), v.parts('LM')
    fist = body & v.poly((-1, 20), (9, 19), (12.4, 24), (12, 30), (6, 33), (-1, 33))
    trunk = body & ~fist; arm = arm | (legs & (v.x > 41)); legs &= v.x < 41
    v.lay(v.melt(3, v.ball(25, 23, 16, 14, 8, z=0), v.ball(25, 12, 14, 9, 6, z=0)), trunk | head)
    v.lay(v.ball(12, 13, 7, 6.6, 6, z=3, square=2.6), trunk & (v.x < 18)); v.lay(v.ball(39.6, 13, 6.4, 6.4, 5, z=3, square=2.6), trunk & (v.x > 32))
    v.lay(v.limb((10, 17, 4.4), (8, 21, 4.6), z=2), (body & (v.x < 13)))
    v.lay(v.ball(6.2, 25.4, 6, 6, 6, z=5, square=2.7), fist)
    # The back: plates lapped down from the shoulders to the hips either side of the spine.
    v.lay(v.slab((22.4, 12.6), (28.4, 12.6), (29, 18), (26, 21), (23, 20), z=8, bevel=2, bulge=1.4), trunk)
    v.lay(v.slab((15, 18), (22.6, 18), (24.4, 24), (24, 29), (21, 29), (17, 24), z=7, bevel=2.4, bulge=1.4), trunk)
    v.lay(v.slab((36, 17), (29, 18), (27.4, 22), (26.6, 29), (30, 29), (34, 23), z=7, bevel=2.4, bulge=1.4), trunk)
    v.lay(v.ball(18.6, 33, 5, 4, 4, z=5, square=2.5), (trunk | legs) & (v.y > 28)); v.lay(v.ball(33, 33, 5, 4, 4, z=5, square=2.5), (trunk | legs) & (v.y > 28))
    v.lay(v.slab((20, -1), (30, -1), (31.6, 5), (30, 9.6), (22, 9.6), (19, 5), z=6, bevel=3, bulge=2), head)
    v.lay(v.ball(18, 40, 5.6, 4.6, 5, z=3, square=2.7), legs & (v.x < 25) & (v.y > 34)); v.lay(v.ball(34.6, 40, 5.2, 4.6, 5, z=3, square=2.7), legs & (v.x > 27) & (v.y > 34))
    v.lay(v.limb((42.4, 16, 3.4), (43, 21, 3.8), z=4), arm); v.lay(v.ball(44, 27.6, 5.4, 6.8, 6, z=6, square=2.7), arm)
    v.light(**LIGHT)
    v.tone[v.solid] = 0.15 + 0.62 * np.clip(v.tone[v.solid], 0, 0.95)
    rock(v, 47)
    nape = (v.y > 8) & (v.y < 13) & (v.x > 20) & (v.x < 30) & v.solid
    v.tone[nape] -= 0.12
    crack(v, (25, 1), (24, 4), (26, 7)); crack(v, (25, 14), (26, 17), (25, 20)); crack(v, (19, 20), (21, 23), (20, 25)); crack(v, (32, 20), (30, 23), (31, 26)); crack(v, (9, 17), (8, 20))
    crack(v, (4, 22), (6, 25), (5, 28)); crack(v, (45, 22), (43, 25), (44, 29)); crack(v, (17, 31), (19, 34)); crack(v, (34, 31), (32, 34), (33, 36)); crack(v, (16, 38), (18, 41)); crack(v, (35, 38), (34, 41)); crack(v, (36, 25), (38, 28))
    chip(v, (22, 14), (17, 19), (33, 18), (21, 26), (28, 26), (7, 23), (42, 20), (17, 32), (32, 32), (18, 39), (33, 39), (23, 2), (13, 39))
    for g in (('teal', (16, 8), (15, 1), 4.3), ('pink', (13, 9), (11, 3), 3.5), ('teal', (14, 10), (13, 4), 3.5), ('teal', (11, 11), (8, 6), 3.7), ('blue', (12, 11), (11, 8), 2.7), ('teal', (9, 12), (6, 10), 3.1), ('pink', (15, 11), (15, 8), 3.1), ('blue', (18, 7), (17, 4), 2.7),
              ('teal', (18, 14), (18, 10), 3.7), ('pink', (17, 15), (19, 13), 2.7), ('teal', (15, 18), (14, 14), 3.5), ('pink', (13, 19), (14, 16), 3.1), ('teal', (19, 18), (19, 15), 3.1), ('pink', (18, 19), (19.6, 17.6), 2.5), ('teal', (20, 5), (20, 1), 3.3),
              ('teal', (32, 6), (32, 0), 3.7), ('teal', (37, 8), (37, 2), 3.9), ('pink', (36, 8), (35, 5), 2.9), ('blue', (38, 9), (39, 5), 2.9), ('teal', (40, 9), (41, 4), 3.9), ('pink', (41, 10), (42, 7), 3.1), ('teal', (43, 12), (45, 9), 3.3), ('pink', (44, 15), (46, 13), 2.7),
              ('teal', (38, 12), (38, 8), 3.1), ('pink', (35, 11), (34, 7), 3.5), ('teal', (32, 14), (33, 10), 3.9), ('teal', (31, 20), (32, 15), 4.1), ('blue', (35, 18), (36, 15), 3.3)):
        gem(v, *g)
    v.colours(RAMPS)
