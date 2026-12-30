# The temple's guardian: a statue of weathered sandstone in a striped headcloth, a gold sun on its chest, teal eyes.
import numpy as np

CLASS = 'TempleGuardian'
WHAT = "The temple's guardian with its stone worked over: carved joints and worn edges, an inlaid headcloth, a stern face, a gold sun."
RAMPS = {
    'sand': ['#1a1029', '#30212f', '#4d353a', '#6b4c46', '#866750', '#a5875e', '#c6aa73', '#e2c989', '#f6e4ac'],
    'blue': ['#070622', '#0b1136', '#112052', '#183474', '#234c94', '#3c6cae', '#6f95c0'],
    'gold': ['#23120c', '#452a10', '#6f4a12', '#9c6f18', '#c69522', '#e6b431', '#f8d860', '#fff3ac'],
}
# From above on the right, as the old picture had it.
LIGHT = dict(way=(0.5, -0.72, 0.74), ambient=0.12, diffuse=0.72, shine=0.08, tight=12, shadow=0.16, reach=7, crease=0.09)
TEAL = '#10c8dc'


def cloth(v, where, gold):
    # Bands of blue glass and gold leaf set in the stone, a thin dark line under each gold one.
    v.be('blue', where & ~gold); v.be('gold', where & gold)
    under = where & ~gold & np.roll(gold & where, 1, 0)
    v.tone[under] -= 0.12
    v.tone[where & gold] += 0.03


def bands(v, bend=0.0, middle=0, period=2.5, start=0.0):
    return ((v.y - start + bend * np.abs(v.x - middle)) % period) < 1


def carve(v, x, y, *marks):
    # Signs cut into the stone: dark, the lower lip lit.
    p = [(x + a, y + b) for a, b in marks]
    v.add(-0.26, *p); v.add(0.09, *[(a - 1, b + 1) for a, b in p if (a - 1, b + 1) not in p])


def worn(v, *points):
    # Chips off an edge.
    for x, y in points: v.add(0.16, (x, y)); v.add(-0.2, (x, y + 1), (x - 1, y + 1)); v.add(-0.08, (x - 1, y))


def crack(v, *points):
    p = v.path(*points)
    v.add(-0.24, *p); v.add(0.08, *[(x - 1, y) for x, y in p[1::2] if (x - 1, y) not in p])


def stone(v, where, salt):
    v.be('sand', where)
    v.keep(where, 0.08)
    v.grain(where, 0.05, 3.6, salt); v.grain(where, 0.03, 1.2, salt + 1)


def far(v, where, most):
    # Truly apart: the gaps between arm and body, leg and leg.
    ink = (np.abs(v.old - v.old[v.solid].min(0)).sum(-1) < 12) & where
    v.tone[ink] = np.minimum(v.tone, most)[ink]


def side(v):
    v.puff(z=-4, depth=1.2)
    head, body, arm, legs = v.parts('HE'), v.parts('B'), v.parts('A'), v.parts('LM')
    left = body & v.poly((2, 19), (10, 19), (14.6, 21), (14.6, 27), (12, 30), (11.4, 36), (11.4, 47), (10.4, 52), (2, 52))
    wing = (head & (v.x < 20) & (v.y > 4)) | (body & (v.y < 20) & (v.x < 15)) | (head & (v.x < 20) & (v.y > 4))
    fold = head & (v.x > 30) & (v.y > 4)
    dome = head & (v.y < 6) & ~((v.x > 25) & (v.x < 29))
    face = head & (v.x > 18) & (v.x < 32) & (v.y > 5) & (v.y < 17)
    beard = head & (v.x > 24) & (v.x < 30) & (v.y > 16)
    neck = head & (v.x > 18) & (v.x < 32) & (v.y > 16) & ~beard
    wing &= ~face & ~neck; fold &= ~face & ~neck
    trunk = body & ~left & ~wing
    v.lay(v.ball(22, 44, 11, 5, 5, z=-1), trunk)
    v.lay(v.melt(3, v.ball(23, 33, 13, 13, 6, z=0.6), v.ball(24.4, 38.6, 8, 6.4, 4, z=2.4)), trunk)
    v.lay(v.melt(1.2, v.ball(19.4, 28.4, 6.6, 4.2, 4, z=4), v.ball(31.4, 28.2, 4.4, 4.4, 4, z=4)), trunk)
    v.lay(v.ball(17, 46, 4.8, 5.4, 4.6, z=3, square=2.4), trunk); v.lay(v.ball(30.6, 46.4, 3.4, 5.2, 4, z=3, square=2.4), trunk)
    for pts, foot in ((((16, 50, 3.9), (15.6, 53, 3.4), (15.4, 57, 4)), (16.4, 59.4, 5.6, 3.4)), (((29, 50, 3.9), (28.8, 53, 3.4), (28.6, 57, 3.8)), (30, 59.2, 6, 3.2))):
        v.lay(v.limb(*pts, z=2), legs); v.lay(v.ball(*foot, 3.4, z=3.6), legs & (v.y > 56))
    v.lay(v.limb((7.6, 37.4, 4), (7.2, 44, 4.2), z=3), left); v.lay(v.ball(8.2, 32.6, 4.4, 3.8, 4, z=3.6, square=2.6), left)
    v.lay(v.ball(7.6, 48.4, 4.6, 4, 4, z=4, square=2.6), left | (legs & (v.x < 11) & (v.y < 53))); v.lay(v.ball(9.6, 25.2, 5.6, 5.4, 5, z=4.6, square=2.4), left)
    v.lay(v.limb((38.4, 37.6, 3.6), (39, 44, 3.8), z=3), arm); v.lay(v.ball(37.6, 32.6, 3.2, 3.8, 4, z=3.6, square=2.6), arm)
    v.lay(v.ball(38.4, 48.6, 4.2, 4, 4, z=4, square=2.6), arm | (legs & (v.x > 35) & (v.y < 53))); v.lay(v.ball(36.8, 25.2, 4.2, 5, 4.6, z=4.6, square=2.4), arm | (head & (v.x > 34) & (v.y > 20)))
    v.lay(v.slab((13, 4), (20, 4), (20.4, 24.4), (14, 24.4), (7.6, 20.6), (7.6, 14), (11, 5), z=6, bevel=3.4, bulge=1), wing)
    v.lay(v.slab((30.4, 4), (33, 6), (36.4, 15), (36.4, 22), (34, 24.4), (30.4, 24.4), z=6, bevel=2.2, bulge=1), fold)
    v.lay(np.where(np.isfinite(v.X), 2.0, 0), neck)
    v.lay(v.ball(25.4, 11, 7.4, 8, 6, z=7, square=2.6), face)
    v.lay(v.limb((27, 16, 2.4), (27, 24.6, 2.6), z=8), beard)
    v.lay(v.ball(23.4, 9, 12.5, 10, 8, z=6), dome)
    v.lay(v.ball(26.6, 34, 3, 2.9, 2, z=7), trunk)
    v.light(**LIGHT)
    stone(v, v.solid, 81)
    v.be('sand', v.solid)
    v.tone[trunk] = 0.24 + 0.76 * np.maximum(v.tone[trunk], 0.02)
    # Joints of the statue: the blocks it was put together from.
    for a, b, where in (((4, 30), (12, 30), left), ((4, 36), (10, 35), left), ((4, 45), (11, 45), left), ((35, 30), (40, 30), arm), ((35, 36), (41, 36), arm), ((36, 45), (41, 46), arm), ((13, 50), (20, 50), legs), ((26, 50), (33, 50), legs), ((12, 56), (19, 56), legs), ((25, 56), (32, 56), legs)):
        p = [q for q in v.path(a, b) if where[q[1], q[0]]]
        v.add(-0.24, *p); v.add(0.07, *[(x, y + 1) for x, y in p[1:]])
    # Chest and belly.
    v.seam((15, 31), (18, 32), (23, 31), side=(0, 1), deep=0.16, lip=0.0); v.seam((29, 31), (33, 31), side=(0, 1), deep=0.16, lip=0.0)
    v.add(-0.16, *v.path((26, 37), (26, 42))); v.add(-0.1, *v.path((20, 38), (24, 38)), *v.path((28, 38), (31, 37)), *v.path((21, 41), (24, 41)), *v.path((28, 41), (30, 41)))
    v.add(0.07, *v.path((21, 39), (24, 39)), *v.path((28, 39), (30, 39)))
    far(v, trunk & (v.x < 16) & (v.y > 28), 0.1); far(v, trunk & (v.y > 40), 0.1); far(v, trunk & (v.x > 31) & (v.y > 34), 0.12); far(v, legs, 0.14)
    v.tone[neck] = 0.2 - 0.022 * (v.y[neck] - 17) + 0.1 * (v.x[neck] == 24) + 0.07 * ((v.x[neck] + v.y[neck] // 3) % 4 == 0) + 0.06 * (v.x[neck] > 29) - 0.06 * (v.x[neck] < 20)
    # Fingers and toes.
    for x in (6, 8): v.add(-0.24, (x, 49), (x, 50), (x, 51))
    v.add(-0.2, (10, 48), (10, 49)); v.add(0.12, (5, 48), (7, 48), (9, 48))
    for x in (38, 40): v.add(-0.22, (x, 49), (x, 50), (x, 51))
    v.add(0.12, (37, 48), (39, 48))
    v.add(-0.26, (16, 59), (17, 59), (17, 60), (20, 60), (14, 59), (30, 59)); v.add(0.12, (15, 58), (18, 58), (20, 58), (28, 58), (31, 58), (33, 58))
    # Signs down the forearms and on the thigh, half worn away; cracks, chips.
    carve(v, 7, 38, (0, 0), (1, 0), (0, 1), (1, 2), (0, 3)); carve(v, 8, 42, (0, 0), (-1, 1), (0, 1))
    carve(v, 38, 38, (1, 0), (0, 1), (1, 1), (1, 3), (0, 3)); carve(v, 39, 42, (0, 0), (0, 1), (-1, 1))
    carve(v, 17, 45, (0, 0), (1, 0), (1, 1), (0, 2), (1, 3))
    crack(v, (12, 22), (10, 25), (11, 27)); crack(v, (17, 33), (19, 36), (18, 38)); crack(v, (30, 33), (32, 35)); crack(v, (30, 43), (31, 46), (29, 48)); crack(v, (5, 32), (6, 34)); crack(v, (16, 51), (15, 54)); crack(v, (39, 24), (38, 27))
    worn(v, (13, 26), (7, 23), (19, 30), (32, 29), (19, 43), (39, 33), (9, 37), (40, 40), (18, 52), (31, 52))
    # The headcloth: the dome's bands fan from the brow, the sides hang in bands; its far edge is lost in shade.
    a = np.arctan2(9 - v.y, v.x - 24.0)
    fan = ((a * 4.2 + 0.2) % 1) < 0.42
    v.tone[wing] = np.clip(v.tone[wing] + 0.0, 0.06, 0.8)
    cloth(v, dome, fan); cloth(v, wing, bands(v, 0.12, 19, 2.6, 0.6)); cloth(v, fold, bands(v, 0.16, 31, 2.6, 0.2))
    v.tone[wing & (v.x < 12)] -= 0.07; v.tone[wing & (v.x > 17)] -= 0.12
    v.tone[wing] += 0.12; v.tone[fold] += 0.02
    for x in range(14, 32):
        if head[5, x] and not 25 <= x <= 28: v.stuff[5, x] = 'gold'; v.tone[5, x] = 0.42 + 0.018 * (x - 14) + (0.1 if x % 3 == 0 else 0)
        if head[4, x] and not 25 <= x <= 28: v.tone[4, x] -= 0.12
    # The cobra on the brow.
    v.be('gold', head & (v.x > 25) & (v.x < 29) & (v.y < 8) & (v.y >= 0))
    for y, line in ((0, '.46'), (1, '376'), (2, '265'), (3, '254'), (4, '365'), (5, '476'), (6, '35.')):
        for i, k in enumerate(line):
            if k != '.': v.stuff[y, 26 + i] = 'gold'; v.tone[y, 26 + i] = (int(k) + 0.5) / 8
    v.dot('#d83a2c', (28, 1))
    # The face: a brow cut like a ledge and bent down to the nose, eyes in the slot under it, a set mouth.
    for y, line in ((6, '1356776c.7874'), (7, '1222476677523'), (8, '1233224752343'), (9, '122101376200.'), (10, '122210376201.'), (11, '1234443875564'), (12, '1234543875674'), (13, '1123432534563'), (14, '1122345566542'), (15, '1122211111231'), (16, '.112345666421')):
        for i, k in enumerate(line):
            if k.isdigit() and v.solid[y, 19 + i] and v.stuff[y, 19 + i] == 'sand': v.tone[y, 19 + i] = (int(k) + 0.5) / 9
    v.part[v.part == 'E'] = 'H'
    for x, y, c in ((23, 9, '#14a4bc'), (24, 10, '#5cf6ff'), (30, 9, '#14a4bc'), (29, 10, '#5cf6ff')):
        v.dot(c, (x, y)); v.part[y, x] = 'E'
    v.lamp(24, 12, 5, 4, TEAL, 0.28, face); v.lamp(29, 12, 5, 4, TEAL, 0.28, face)
    # The beard: plaited, bound in gold at the end.
    v.be('blue', beard)
    for y in range(17, 25):
        for x in range(25, 30):
            if beard[y, x]: v.tone[y, x] = (0.34, 0.5, 0.66, 0.6, 0.4)[x - 25] - (0.2 if (y + x) % 3 == 0 else 0)
    for x in range(25, 30):
        for y in (17, 23):
            if beard[y, x]: v.stuff[y, x] = 'gold'; v.tone[y, x] = (0.36, 0.52, 0.68, 0.6, 0.42)[x - 25]
    # The collar: rows of beads round the neck, dark under the beard.
    row = v.y - 23.6 - 0.06 * np.abs(v.x - 26)
    ring = trunk & (v.y >= 24) & (v.y <= 27) & (v.x > 15) & (v.x < 34)
    r = np.hypot((v.x - 26) * 0.62, v.y - 18.6)
    ring = trunk & (r > 4.6) & (r < 8.6) & (v.y < 29)
    band = np.floor(r - 4.6).astype(int)
    v.be('gold', ring & (band % 2 == 0)); v.be('blue', ring & (band % 2 == 1))
    v.tone[ring] = 0.36 + 0.014 * (v.x[ring] - 20) + 0.14 * ((v.x[ring] + band[ring]) % 2)
    v.tone[ring & (v.x > 23) & (v.x < 31) & (v.y < 27)] -= 0.16
    edge = trunk & (r >= 8.6) & (r < 9.5) & (v.y < 30); v.tone[edge] -= 0.18
    # The sun: a boss of gold in a ring, hung from the collar, still warm.
    for y, line in ((31, ' 2442 '), (32, '257643'), (33, '3798642'[:6]), (34, '389865'), (35, '277753'), (36, ' 2443 ')):
        for i, k in enumerate(line):
            if k != ' ': v.stuff[y, 24 + i] = 'gold'; v.tone[y, 24 + i] = min((int(k) + 0.5) / 8, 0.99)
    v.dot('#fff6b8', (26, 33)); v.dot('#ffe53c', (26, 34), (27, 33), (25, 33), (25, 34)); v.dot('#f7cf1c', (27, 34), (26, 35))
    v.be('gold', trunk & (v.x == 26) & (v.y > 28) & (v.y < 31)); v.tone[29:31, 26] = 0.45
    v.add(0.1, (23, 32), (23, 34), (23, 36), (30, 32), (30, 34), (30, 36), (26, 37), (28, 37))
    v.lamp(26, 34, 5, 6, '#ffb52a', 0.34, trunk & (v.stuff == 'sand'))
    # The clasp of the loincloth, a strip of blue under it.
    for y, line in ((44, ' 343'), (45, '3565'), (46, '3b54'), (47, '2b53'), (48, ' bb2')):
        for i, k in enumerate(line):
            if k != ' ' and trunk[y, 25 + i]:
                v.stuff[y, 25 + i] = 'blue' if k == 'b' else 'gold'; v.tone[y, 25 + i] = 0.6 if k == 'b' else (int(k) + 0.5) / 8
    v.colours(RAMPS)


def back(v):
    v.puff(z=-4, depth=1.2)
    head, body, arm, legs = v.parts('H'), v.parts('B'), v.parts('A'), v.parts('LM')
    left = body & (v.x < 14) & (v.y > 23)
    dome = head & (v.y < 15) & (v.x < 38)
    wing = (head & (v.x < 20) & (v.y > 13) & (v.y < 29) & (v.y < 29 - 0.5 * np.maximum(0, 14 - v.x)) & ~((v.y > 25) & (v.x < 15))) | (body & (v.y < 24) & (v.x < 16))
    fold = (head & (v.x > 32) & (v.y > 13) & (v.y < 25) & (v.x < 37 + (v.y < 20))) | (body & (v.y < 21) & (v.x > 34))
    tail = head & (v.x > 20) & (v.x < 33) & (v.y > 13) & (v.y < 36)
    dome &= ~wing & ~fold & ~tail
    near = arm | (head & (v.x > 34) & (v.y > 19) & ~fold) | (body & (v.x > 36) & (v.y < 24) & ~fold)
    trunk = (body | head) & ~left & ~dome & ~wing & ~fold & ~tail & ~near
    v.lay(v.melt(3, v.ball(25, 32, 14, 13, 6, z=1), v.ball(24, 40, 11, 7, 5, z=1)), trunk)
    v.lay(v.melt(1, v.ball(19.4, 44, 6, 4.6, 5, z=3), v.ball(28.6, 43.6, 5, 4.6, 5, z=3)), trunk & (v.y > 41))
    # Between the legs and behind them it is far back; the feet are turned out.
    v.lay(np.where(np.isfinite(v.X), -3.0, 0), legs)
    v.lay(v.ball(12, 55.6, 6, 4, 4, z=0, turn=-14), legs & (v.x < 16)); v.lay(v.melt(1.5, v.ball(35, 56.4, 5.4, 3.4, 4, z=0, turn=16), v.ball(33.4, 52, 3, 4, 3, z=0, turn=-20)), legs & (v.x > 30))
    v.lay(v.limb((17.6, 48, 4), (18, 54, 3.4), (18.4, 60, 3.2), z=3), (legs | trunk) & (v.y > 45) & (v.x < 23)); v.lay(v.limb((29.8, 47, 4), (30.6, 53, 3.4), (31, 58, 3.4), z=3), (legs | trunk) & (v.y > 45) & (v.x > 25))
    v.lay(v.limb((8.6, 37, 4), (8, 42, 4.2), z=3), left); v.lay(v.ball(10, 32.4, 4.6, 3.8, 4, z=3.6, square=2.6), left)
    v.lay(v.ball(7.4, 46.6, 3.8, 4.4, 4, z=4, square=2.6), left | (legs & (v.x < 11) & (v.y < 52))); v.lay(v.ball(10.4, 27, 5, 4.6, 5, z=4.6, square=2.4), left)
    v.lay(v.limb((38.6, 34, 3.6), (38.6, 40, 3.8), z=3), near); v.lay(v.ball(38.4, 42.6, 3.4, 3.6, 4, z=4, square=2.6), near); v.lay(v.ball(38.6, 31.6, 3.4, 3.8, 4, z=3.6, square=2.6), near)
    v.lay(v.ball(38, 25.4, 3.8, 4.8, 4.6, z=4.6, square=2.4), near)
    v.lay(v.slab((14, 13), (20.4, 13), (20.4, 29), (15, 29), (10.6, 23), (10.6, 16), z=5.6, bevel=3, bulge=1), wing)
    v.lay(v.slab((32, 13), (36, 13), (38, 20), (37, 24.6), (32, 24.6), z=5.6, bevel=2.4, bulge=1), fold)
    v.lay(v.slab((20.6, 12), (32.6, 12), (32.6, 33), (30, 36), (21.6, 36), (20.6, 33), z=8, bevel=3, bulge=1.6), tail)
    v.lay(v.ball(25, 13, 11.6, 12, 8, z=6), dome | (tail & (v.y < 15)))
    v.light(**LIGHT)
    stone(v, v.solid, 91)
    v.be('sand', v.solid)
    v.tone[trunk] = 0.22 + 0.78 * np.maximum(v.tone[trunk], 0.02)
    for a, b, where in (((6, 30), (13, 30), left), ((6, 35), (12, 34), left), ((5, 43), (11, 42), left), ((37, 29), (41, 29), near), ((37, 35), (41, 34), near), ((37, 41), (40, 40), near), ((14, 50), (20, 49), legs), ((28, 50), (32, 49), legs | trunk), ((15, 57), (20, 57), legs), ((29, 57), (33, 57), legs)):
        p = [q for q in v.path(a, b) if where[q[1], q[0]]]
        v.add(-0.24, *p); v.add(0.07, *[(x, y + 1) for x, y in p[1:]])
    far(v, trunk & (v.y > 28) & (v.y < 41), 0.16); far(v, trunk & (v.y > 45), 0.1); far(v, near, 0.16)
    feet = legs & ((v.x < 15) | (v.x > 32)) & (v.y > 50)
    v.tone[feet] = (0.08 + 0.5 * np.clip(v.tone, 0, 0.9) + 0.004 * (v.y - 50))[feet]
    gap = legs & (v.x > 20) & (v.x < 28); v.tone[gap] = np.minimum(v.tone, 0.1)[gap]
    for x in (10, 12): v.add(-0.12, (x, 57), (x, 58))
    for x in (35, 37): v.add(-0.12, (x, 57), (x, 58))
    # A strip of the loincloth hangs between the legs, in shade.
    strip = legs & (v.x > 21) & (v.x < 27) & (v.y > 49) & (v.y < 58)
    v.be('blue', strip); v.tone[strip] = 0.16 + 0.05 * (v.x[strip] - 22)
    hem = strip & ((v.y % 4) == 1); v.be('gold', hem); v.tone[hem] = 0.2 + 0.05 * (v.x[hem] - 22)
    # Shoulder blades and spine, what shows of them under the headcloth.
    v.add(-0.14, *v.path((17, 31), (19, 36), (20, 39)), *v.path((33, 27), (34, 33)))
    for x in (6, 8): v.add(-0.2, (x, 47), (x, 48))
    v.add(-0.2, (39, 43), (39, 44)); v.add(0.1, (5, 46), (7, 46), (38, 42))
    carve(v, 8, 37, (0, 0), (1, 0), (0, 1), (1, 2), (0, 3)); carve(v, 38, 37, (0, 0), (1, 0), (1, 1), (0, 2)); carve(v, 11, 26, (0, 0), (1, 1), (0, 2), (-1, 1))
    crack(v, (8, 25), (9, 28)); crack(v, (39, 24), (38, 27), (39, 28)); crack(v, (17, 43), (19, 46), (18, 48)); crack(v, (30, 50), (31, 54), (30, 56)); crack(v, (18, 51), (17, 55)); crack(v, (16, 33), (18, 36))
    worn(v, (12, 28), (9, 31), (8, 40), (28, 45), (21, 44), (19, 52), (31, 51), (39, 26), (40, 32), (39, 39))
    # The headcloth from behind: bands over the dome gathered into the long tail, bound at its end; the sides hang apart.
    a = np.arctan2(16 - v.y, v.x - 24.5)
    cloth(v, dome, ((a * 4.4 + 0.3) % 1) < 0.42)
    cloth(v, tail, bands(v, 0.1, 26, 2.6, 0.4)); cloth(v, wing, bands(v, 0.2, 19, 2.6, 0.6)); cloth(v, fold, bands(v, 0.2, 33, 2.6, 0.2))
    v.tone[wing | fold] += 0.04
    v.tone[tail & (v.x < 22)] -= 0.14; v.tone[tail & (v.x == 32)] += 0.04
    # Where the dome is gathered into the tail it only creases; no edge of its own.
    v.tone[dome] = 0.86 * v.tone[dome] - 0.02
    for y in (13, 14, 15):
        for x in range(21, 33):
            if v.solid[y, x]:
                v.stuff[y, x] = 'gold' if (y == 14 and x % 5 > 1) or (y != 14 and x % 3 == 0) else 'blue'
                v.tone[y, x] = 0.34 + 0.02 * (x - 21) - 0.05 * (y == 14)
    for y in range(33, 36):
        for x in range(21, 32):
            if tail[y, x]: v.stuff[y, x] = 'gold' if y == 33 else 'blue'; v.tone[y, x] = 0.34 + 0.03 * (x - 21) - (0.14 * (x % 2) if y > 33 else 0)
    v.be('gold', head & (v.y < 4) & (v.x < 20)); v.tone[head & (v.y < 4) & (v.x < 20)] = 0.3 + 0.12 * (v.x[head & (v.y < 4) & (v.x < 20)] - 17)
    # The belt: a gold band, a bright stud where it catches the light.
    belt = trunk & (np.abs(v.y - 41.4 + 0.12 * (v.x - 16)) < 1.1) & (v.x > 14)
    v.be('gold', belt); v.tone[belt] = 0.36 + 0.03 * (v.x[belt] - 15) - 0.12 * (v.x[belt] % 3 == 0) - 0.16 * (v.y[belt] > 41.6 - 0.12 * (v.x[belt] - 16))
    for x in range(15, 33):
        y = int(np.floor(43 - 0.12 * (x - 16)))
        if trunk[y, x] and not belt[y, x]: v.add(-0.16, (x, y))
    v.colours(RAMPS)
