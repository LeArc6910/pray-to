# The vein eater: a mole with a shell of stone on its head, shoulders and spine, coarse fur under it, ore in cut crystals on
# its back and two steel drills. The hand-pixelled light is good and stays in charge; what goes is the thick black line
# between the parts, and what comes is each stuff's own surface.
import numpy as np
from grid import *
from stone import *

RAMPS = {
    'fur':   ['#130a0c', '#21110f', '#301915', '#41231b', '#532f22', '#663c2a', '#7a4b33', '#91603f', '#a97a52'],
    'shell': ['#17111a', '#271f28', '#383038', '#4c4348', '#635757', '#7b6d68', '#94857a', '#ad9f8f', '#c9bdaa'],
    'steel': ['#100f17', '#1f1f29', '#343541', '#51545f', '#747982', '#9b9fa3', '#c2c5c3', '#e2e4de', '#fbfbf4'],
    'bone':  ['#2a1c18', '#5c493c', '#94836c', '#c3b69b', '#e6dcc2'],
    # Every tone of it but the first two is what VeinEaterArt.IsOre takes for ore.
    'ore':   ['#2c0d0a', '#54190e', '#8c2c10', '#b0401a', '#cf5a20', '#e8772a', '#f3933a', '#f9ae4a', '#fdca60'],
}
LIGHT = dict(way=(-0.46, -0.78, 0.62), ambient=0.2, diffuse=0.62, shine=0.02, tight=10, shadow=0.12, reach=5, crease=0.09)


def within(v, *boxes):
    m = np.zeros((v.h, v.w), bool)
    for x0, y0, x1, y1 in boxes: m[y0:y1 + 1, x0:x1 + 1] = True
    return m


def spread(m, over, times):
    for _ in range(times): m = m | (beside(m) & over)
    return m


def stuffs(v, drills, feet, face):
    r, g, b = v.old[..., 0], v.old[..., 1], v.old[..., 2]
    l = light_of(v); black = l < 0.085
    lit = v.solid & ~black & ~(v.was('ADEFr'))
    ore = v.was('ied') & ~face
    rim = v.was('DAFrt') & ~face & beside(ore)
    # The black between two crystals is theirs.
    seam = v.solid & ~ore & (beside(ore) | rim) & (blur(ore.astype(float), v.solid, 1) > 0.3) & black
    steel = v.solid & within(v, *drills) & (((np.abs(r - b) < 24) & (l > 0.17)))
    steel = spread(steel, v.solid & within(v, *drills) & (black | v.was('zyvpE')), 1)
    for _ in range(3): steel |= v.solid & within(v, *drills) & (sum(np.roll(steel, s, a) for s, a in ((1, 0), (-1, 0), (1, 1), (-1, 1))) >= 3)
    bone = v.solid & within(v, *feet) & v.was('fgkFh')
    grey = lit & ~ore & ~rim & ~steel & ((r - b) < 0.37 * r); brown = lit & ~ore & ~rim & ~steel & ~grey
    a, c = blur(grey.astype(float), v.solid, 1.3), blur(brown.astype(float), v.solid, 1.3)
    shell = v.solid & (a >= c) & (np.maximum(a, c) > 0)
    v.be('fur', v.solid); v.be('shell', shell); v.be('shell', face); v.be('steel', steel); v.be('bone', bone); v.be('ore', ore | rim | seam)
    return v.stuff == 'ore', ore


def crystals(v, ore, bright):
    # Each crystal is cut along its length: a lit face, a hot ridge, a shaded face; dark where it grows out of the back.
    left = bright.copy(); l = light_of(v)
    while left.any():
        y, x = np.argwhere(left)[0]
        one = np.zeros_like(left); one[y, x] = True
        for _ in range(60):
            more = one | (beside(one) & left)
            if (more == one).all(): break
            one = more
        left &= ~one
        ys, xs = np.nonzero(one); n = len(ys)
        if n < 5: v.tone[one] = 0.72; continue
        cx, cy = xs.mean(), ys.mean()
        c = np.cov(np.stack([xs, ys])) if n > 2 else np.eye(2)
        w, e = np.linalg.eigh(c); ax = e[:, 1]
        if ax[1] > 0: ax = -ax                       # points to the tip, up
        side = np.array([-ax[1], ax[0]])
        if side @ np.array([-0.5, -0.8]) < 0: side = -side  # points to the light
        along = (v.x - cx) * ax[0] + (v.y - cy) * ax[1]; off = (v.x - cx) * side[0] + (v.y - cy) * side[1]
        k = along / max(1, np.abs(along[one]).max())
        t = np.where(off > 0.35, 0.69, np.where(off > -0.75, 0.86, 0.46)) + 0.06 * k
        t = np.where((off < -0.75) & (k < -0.3), t - 0.09, t)
        v.tone[one] = (0.62 * t + 0.38 * (0.34 + 0.5 * np.clip((l - 0.42) / 0.26, 0, 1)))[one]
    rest = ore & ~bright
    v.tone[rest] = np.where(beside(bright) & rest, 0.17, 0.05)[rest]
    # Never under the tones the game takes for ore.
    v.tone[bright] = np.clip(v.tone, 2.2 / 9, 0.99)[bright]


def finish(v, salt, face, eyes, tail):
    l = light_of(v)
    rim, shade = side_of(v)
    ore = v.stuff == 'ore'
    body = v.solid & ~ore
    black = body & (l < 0.085)
    inner = black & (inward(v.solid) > 1)
    for stuff, amount, (p, q) in (('fur', 0.62, (0.12, 0.36)), ('shell', 0.7, (0.16, 0.52)), ('steel', 0.95, (0.13, 0.86)), ('bone', 0.8, (0.2, 0.62))):
        m = body & (v.stuff == stuff)
        if not m.any(): continue
        # The old light, its black lines filled from what is beside them, so that parts meet in a soft fold.
        flat = blur(np.where(m & ~black, l, 0), m & ~black, 1.2) if (m & ~black).any() else l
        was = np.where(black, np.nan_to_num(flat), l)
        old = np.clip((was - p) / (q - p), 0, 1) * 0.74 + 0.12
        v.tone[m] = (amount * old + (1 - amount) * np.clip(v.tone, 0, 1))[m]
    fold = inner & (v.stuff != 'steel') & ~face
    v.tone[fold] -= 0.15
    below = np.roll(fold, 1, 0) & body & ~black & (v.stuff == 'shell'); v.tone[below] += 0.06
    v.tone[inner & (v.stuff == 'steel')] = 0.04
    # The tail curls round a dark middle, ringed.
    curl = tail & body
    v.tone[curl & black] = 0.03; v.tone[curl & ~black] += np.where((v.x + v.y) % 3 == 0, -0.06, 0.05)[curl & ~black]
    v.tone[inner & face] = np.minimum(v.tone, 0.1)[inner & face]
    # Coarse fur: tufts hanging down, each lit at its shoulder.
    fur = (v.stuff == 'fur') & body & ~rim
    tuft = noise(v.x, (v.y + 2 * noise(v.x, v.x * 0 + 3, salt)).astype(int) // 3, salt + 1)
    step = ((v.y + (2 * noise(v.x, v.x * 0 + 3, salt)).astype(int)) % 3)
    v.tone[fur] += (np.where(tuft > 0.62, np.where(step == 0, 0.09, np.where(step == 2, -0.07, 0.02)), np.where(tuft < 0.25, -0.05, 0)))[fur]
    # Stone: worn flats, pits, a hair of a crack.
    stone = (v.stuff == 'shell') & body & ~rim & ~face
    planes(v, stone, 4, 0.045, salt + 3); v.grain(stone, 0.04, 1.6, salt + 4)
    # The outline: near black, a shade of the stuff on the lit side.
    out = rim & body
    v.tone[out] = np.minimum(v.tone, 0.12)[out]; v.tone[out & shade] = np.minimum(v.tone, 0.05)[out & shade]
    for p in eyes: v.dot('#%02x%02x%02x' % tuple(int(k) for k in v.old[p[1], p[0]]), p)


def pits(v, *points):
    for x, y in points: v.add(-0.12, (x, y)); v.add(0.1, (x, y + 1))


def make(v, salt, drills, feet, forms, head, eyes, after=None, tail=(0, 0, -1, -1)):
    face = v.solid & np.logical_or.reduce([v.oval(*h) for h in head]) if head else np.zeros_like(v.solid)
    v.puff(z=-3, depth=1.0)
    for f in forms: v.lay(f)
    bump(v, v.solid, 7, 0.9)
    v.light(**LIGHT)
    ore, bright = stuffs(v, drills, feet, face)
    tail = within(v, tail) & v.solid & (v.stuff != 'ore'); v.be('fur', tail)
    finish(v, salt, face, eyes, tail)
    crystals(v, ore, bright)
    if after: after(v)


def front(v):
    b, m, L = v.ball, v.melt, v.limb
    def more(v):
        crack(v, (11, 11), (13, 13), (12, 15), deep=0.16, lip=0.08); crack(v, (22, 5), (24, 7), (27, 7), deep=0.13, lip=0.07); pits(v, (22, 9), (26, 9), (10, 13), (14, 6))
    make(v, 3, [(3, 21, 12, 33), (27, 20, 36, 33)], [(5, 34, 14, 36), (22, 34, 31, 36)],
         [m(2, b(20, 24, 8.6, 9, 7), b(20, 16, 7, 5, 5)), m(2, b(12, 30, 4.6, 5.4, 5, z=2), b(26, 31, 5, 4.4, 5, z=2)), b(15, 6.6, 4.6, 4, 4, z=1), b(12, 12.4, 5, 4.6, 5, z=3), b(7.6, 18, 4.6, 3.6, 4, z=2), b(31, 18, 4, 3.4, 4, z=2),
          L((7.4, 22, 4.6), (7.6, 33, 1.4), z=3), L((30.6, 22, 4.4), (34, 31, 1.6), z=3), m(2, b(24, 9, 7, 6, 6, z=5), b(28, 13, 4, 3, 4, z=6))],
         [(25, 12, 6, 4)], [(22, 12), (23, 12), (23, 13), (24, 13), (22, 13), (29, 14), (30, 14), (29, 15), (30, 15), (28, 14)], more)


def front_side(v):
    b, m, L = v.ball, v.melt, v.limb
    def more(v):
        crack(v, (14, 11), (16, 13), (15, 15), deep=0.16, lip=0.08); crack(v, (24, 5), (27, 6), (30, 5), deep=0.13, lip=0.07); pits(v, (25, 8), (29, 8), (13, 13), (18, 7))
    make(v, 5, [(10, 22, 21, 34), (27, 18, 33, 33)], [(10, 35, 20, 37), (22, 32, 28, 35)],
         [m(2, b(20, 24, 9, 9, 7), b(17, 9, 6, 6, 5)), b(23, 23, 4, 7, 4, z=2), m(2, b(13, 32, 4.6, 6, 5, z=3), b(25, 32, 3.4, 3, 3, z=1)), L((6, 26, 1.4), (3, 29, 2), (6, 32, 2), (9, 30, 2), z=1), b(15, 12.6, 5, 4.4, 5, z=4), b(14.6, 20, 4.6, 4, 4, z=3),
          L((14.6, 24, 4), (19.6, 33, 1.4), z=5), L((29, 20, 2.6), (32, 31, 1.4), z=1), m(2, b(26, 9, 6, 6, 6, z=6), L((30, 11, 3.6), (36, 14, 1.8), z=5))],
         [(31, 12, 6, 3.6)], [(29, 11), (28, 11), (27, 11), (30, 11), (36, 13), (35, 13)], more, (0, 25, 8, 32))


def side(v):
    b, m, L = v.ball, v.melt, v.limb
    def more(v):
        crack(v, (18, 11), (20, 13), (19, 15), deep=0.16, lip=0.08); crack(v, (25, 4), (28, 5), (31, 4), deep=0.13, lip=0.07); pits(v, (26, 7), (30, 7), (17, 13))
        for y in (10, 14, 18, 22, 26, 30): v.add(-0.1, (11, y), (12, y)); v.add(0.07, (11, y + 1), (12, y + 1))
    make(v, 7, [(18, 22, 28, 35)], [(12, 35, 21, 37)],
         [m(2, b(17, 22, 8, 11, 6), b(17, 9, 6, 6, 5)), L((14, 6, 3), (11.6, 14, 2.4), (11, 24, 2.4), (9, 30, 3), z=3), m(2, b(17, 31, 5, 6, 5, z=3)), L((7, 26, 1.6), (2.6, 28, 1.8), (4, 32, 2), (9, 31, 2), z=1), b(19.4, 12.4, 4.8, 4.4, 5, z=5), b(19.4, 20, 4.6, 4, 4, z=4),
          L((21.6, 24, 4), (26.6, 32, 1.6), z=5), m(2, b(27, 7.6, 6.4, 5.4, 6, z=6), L((30, 10, 3.6), (36, 12, 1.8), z=5))],
         [(32, 11.4, 6, 3.4)], [(31, 10), (30, 10), (32, 10), (36, 11), (35, 11)], more, (0, 26, 7, 32))


def back_side(v):
    b, m, L = v.ball, v.melt, v.limb
    def more(v):
        crack(v, (25, 10), (27, 12), (26, 15), deep=0.16, lip=0.08); crack(v, (21, 3), (24, 4), (26, 3), deep=0.13, lip=0.07); pits(v, (22, 3), (24, 13))
        for y in (8, 12, 16, 20, 24): v.add(-0.12, (18, y), (19, y)); v.add(0.08, (18, y + 1), (19, y + 1))
    make(v, 9, [(27, 23, 34, 31)], [(18, 35, 29, 37)],
         [m(2, b(17, 22, 6, 12, 6), b(19, 9, 5, 6, 5)), L((20, 7, 2.4), (18.6, 16, 2), (18, 24, 2), (14, 30, 2.6), z=3), m(2, b(23.4, 30, 4.6, 7, 5, z=3), b(24, 35.6, 5, 2.4, 3, z=3)), b(10, 31, 5, 4, 3, z=1), b(25.4, 11.6, 3.8, 4.4, 5, z=4), b(27, 20.6, 5, 4, 4, z=4),
          L((29, 23, 3.4), (32, 30, 1.6), z=4), b(23.4, 4.4, 6, 4, 5, z=4)],
         [], [(28, 7)], more, (0, 27, 9, 34))


def back(v):
    b, m, L = v.ball, v.melt, v.limb
    def more(v):
        crack(v, (8, 10), (10, 12), (9, 14), deep=0.16, lip=0.08); crack(v, (13, 3), (16, 4), (18, 3), deep=0.13, lip=0.07); pits(v, (14, 3), (30, 11))
        for y in (9, 13, 17, 21, 25): v.add(-0.12, (14, y), (15, y)); v.add(0.08, (14, y + 1), (15, y + 1)); v.add(-0.08, (26, y + 1),)
    make(v, 11, [(3, 25, 8, 30), (27, 25, 34, 30)], [(6, 35, 12, 36), (25, 35, 31, 36)],
         [m(2, b(18, 22, 10, 13, 7), b(17, 9, 7, 5, 5)), L((15, 8, 2.6), (14.6, 18, 2.4), (15, 28, 2.6), z=3), m(2, b(11, 32, 4, 5, 4, z=2), b(26, 31, 4, 5, 4, z=2)), b(9.4, 11.6, 3.6, 4.4, 4, z=4), b(30, 11.4, 3.4, 4, 4, z=4), b(6.4, 20.4, 3.8, 4.6, 4, z=3), b(31.4, 20, 3.6, 5, 4, z=3),
          b(15, 4.6, 5.6, 3.6, 5, z=5), L((20, 29, 2), (21, 34, 1.8), z=2)],
         [], [], more)


DRAW = dict(Front=front, FrontSide=front_side, Side=side, BackSide=back_side, Back=back)

if __name__ == '__main__':
    views = views_of('VeinEaterArt', DRAW)
    for n, draw in DRAW.items(): draw(views[n]); views[n].colours(RAMPS)
    if len(sys.argv) > 1: show(list(views.values()), sys.argv[1], 11)
    write('VeinEaterDetail', "The vein eater's five views with the black lines between its parts turned to folds, its fur, stone, steel and cut ore each their own: same outline and places as VeinEaterArt's.", {n + 'Rows': v for n, v in views.items()})
