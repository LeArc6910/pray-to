# The warden of the void: a stone arch that walks, an eye turning in its gateway; behind, the gate is walled up.
import math
import numpy as np

CLASS = 'GateWarden'
WHAT = "The warden of the void with its stones worked over: wedge blocks and rubble arms, a deep whirl in the gate, a sealed back."
RAMPS = {
    'stone': ['#07030e', '#120722', '#1f0c38', '#30124f', '#451c68', '#5c2a80', '#774593', '#9668a8', '#bb9fc6'],
    'void': ['#05020c', '#0b0420', '#170638', '#270858', '#3d0a80', '#5a0cae', '#7a1ad6', '#9a38ea'],
}
LIGHT = dict(way=(-0.5, -0.8, 0.75), ambient=0.1, diffuse=0.58, shine=0.2, tight=12, shadow=0.16, reach=7, crease=0.1)
GLOW = '#8a2cff'
RUNE, WORN = '#cbb4e4', '#9676b4'


def wedge(v, cx, cy, a, b, r1, r2, z, tall=1.0):
    # One stone of the arch, between two angles (degrees, up is 90) and two radii.
    at = lambda d, r: (cx + math.cos(math.radians(d)) * r, cy - math.sin(math.radians(d)) * r * tall)
    return v.slab(at(a, r1), at(a, r2), at((a + b) / 2, r2 * 1.01), at(b, r2), at(b, r1), z=z, bevel=1.7, bulge=0.9)


def rune(v, *points, glow=True):
    # Cut in the stone long ago: only the first stroke still shines.
    v.dot(WORN, *points); v.dot(RUNE, *points[:2])
    if glow: v.add(-0.2, *[(x + 1, y + 1) for x, y in points if (x + 1, y + 1) not in points])


def stones(v, inner):
    # Pillars of uneven blocks, then the arch over them, the keystone last.
    for x1, x2, rows in ((10.4, 18.4, (15.4, 21.6, 27.2, 34.4, 39)), (31.6, 39.4, (15.4, 20.2, 26.6, 32.6, 39))):
        for i, (a, b) in enumerate(zip(rows, rows[1:])):
            v.lay(v.slab((x1, a + 0.3), (x2 - 0.5 * (i % 2) * (x1 < 25), a + 0.3), (x2, b - 0.2), (x1 + 0.4 * (i % 2), b - 0.2), z=4 + 0.5 * ((i * 7 + int(x1)) % 3), bevel=1.6, bulge=0.8), ~inner & (v.x > 10) & (v.x < 39))
    v.lay(v.slab((8.4, 38.4), (18.8, 38.4), (18.8, 42), (8.4, 42), z=5.6, bevel=1.4), (v.x < 19) & (v.x > 8))
    v.lay(v.slab((31.2, 38.4), (41, 38.4), (41, 42), (31.2, 42), z=5.6, bevel=1.4), (v.x > 31) & (v.x < 41))
    cuts = (0, 24, 47, 71, 109, 133, 156, 180)
    for i, (a, b) in enumerate(zip(cuts, cuts[1:])):
        key = i == 3
        v.lay(wedge(v, 25, 15.6, a + 0.8, b - 0.8, 5.5, 17.5, 6.8 if key else 4.8 + 0.6 * (i * 5 % 3)), ~inner & (v.y < 16) & (v.x > 10) & (v.x < 39))


def arms(v, left, right):
    # Rubble held together by nothing: shoulder, elbow, forearm, fist.
    for (cx, cy, rx, ry, turn, z) in ((9.6, 20.6, 4.4, 4.2, 40, 1), (7.6, 26.4, 5, 3.8, -30, 2.2), (5, 31.4, 4.6, 3.2, -20, 1.2), (3.8, 37.2, 4, 4.8, 8, 2.6)):
        v.lay(v.ball(cx, cy, rx, ry, 3.6, z=z, turn=turn, square=3), left)
    for (cx, cy, rx, ry, turn, z) in ((40.6, 20.8, 4.4, 4.4, -40, 1), (42.8, 26.6, 5.4, 4, 25, 2.2), (45.4, 32, 4.8, 3.2, 25, 1.2), (46.8, 37.6, 4, 5, -6, 2.6)):
        v.lay(v.ball(cx, cy, rx, ry, 3.6, z=z, turn=turn, square=3), right)


def seams(v, left, right):
    # Light holds the arms' stones to each other.
    for a, b, where in (((7, 24), (9, 23), left), ((5, 29), (8, 30), left), ((3, 33), (6, 34), left), ((40, 24), (43, 23), right), ((42, 30), (46, 29), right), ((45, 34), (48, 34), right)):
        p = [(x, y) for x, y in v.path(a, b) if where[y, x]]
        v.dot('#5a14a8', *p); v.dot('#8a34de', *p[1:-1:2])
        for x, y in p: v.lamp(x, y, 8, 4, GLOW, 0.1, where)


def chips(v, *points):
    # A corner knocked off: dark, its lower edge catching the light.
    for x, y in points: v.add(-0.28, (x, y), (x + 1, y)); v.add(0.16, (x, y + 1))


def side(v):
    v.puff()
    left, right = v.parts('L') & (v.x < 12) & (v.y < 41) & ~((v.x > 8) & (v.y > 36)), v.parts('A') & (v.x > 38)
    gate = v.poly((17.8, 42), (17.8, 16), (19, 12.6), (21.4, 10.4), (24.8, 9.6), (28.4, 10.4), (30.8, 12.6), (32, 16), (32, 42))
    arms(v, left, right)
    stones(v, gate)
    v.hole = v.lay(np.where(np.isfinite(v.X), -5.0, 0), gate)
    # The sill, worn in the middle.
    v.lay(v.slab((17, 40.4), (33, 40.4), (33, 42), (17, 42), z=1, bevel=0.8), v.y == 41)
    v.light(**LIGHT)
    v.be('stone', v.solid)
    gate &= v.y < 41
    v.be('void', gate)
    v.grain(v.solid & ~gate, 0.09, 2.6, 31); v.grain(v.solid & ~gate, 0.04, 1.2, 32)
    # Reveal: the inner edge of the arch, lit violet from within.
    edge = ~gate & v.solid & (np.roll(gate, 1, 1) | np.roll(gate, -1, 1) | np.roll(gate, 1, 0) | np.roll(gate, -1, 0)) & (v.y < 41) & (v.x > 14) & (v.x < 36)
    v.tone[edge] = 0.3 + 0.18 * (v.x[edge] > 25) - 0.0 * v.y[edge]
    v.lamp(25, 21, 3, 13, GLOW, 0.8, edge)
    v.lamp(25, 34, 3, 11, GLOW, 0.5, edge)
    v.lamp(25, 38, 9, 14, GLOW, 0.4, (v.y == 41))
    # The whirl: arms winding in to the eye, thinning to nothing at the rim; its light pours down to the sill.
    dx, dy = v.x - 25.0, (v.y - 20.4) * 0.82
    r = np.hypot(dx, dy); turn = np.arctan2(dy, dx)
    arm = 0.5 + 0.5 * np.cos(2 * (turn - 1.9 * np.log(np.maximum(r, 1))) )
    whirl = 0.66 * np.clip(1 - r / 11, 0, 1) + 0.34 * arm * np.clip(1 - np.abs(r - 5) / 6, 0, 1) - 0.02
    fall = np.clip((v.y - 26) / 12, 0, 1) * np.clip(1 - np.abs(v.x - 24.6 - 0.8 * np.sin(v.y * 0.7)) / 5.2, 0, 1)
    streak = np.array([0.9, 0.55, 1.05, 0.7, 1.1, 0.6])[(v.x + (v.y > 33)) % 6]
    v.tone = np.where(gate, np.maximum(whirl, 0.85 * fall * streak + 0.12 * (fall > 0)), v.tone)
    # The arch's shadow over the top of the hole.
    v.add(-0.12, *[(x, y) for x in range(18, 33) for y in range(10, 14) if gate[y, x]])
    # The eye: a ring of light, a slit.
    ring = {'1': '#5a0cae', '2': '#8a22e4', '3': '#b45cf4', '4': '#d094ff', '5': '#12041f'}
    for y, line in ((17, '  1222 '), (18, ' 1234321'), (19, ' 2345432'), (20, '12335432'), (21, ' 2335332'), (22, ' 1235321'), (23, '  122221')):
        for i, k in enumerate(line):
            if k != ' ': v.dot(ring[k], (21 + i, y))
    v.dot('#f0e4ff', (24, 19)); v.dot('#5a0cae', (20, 21), (29, 19), (29, 18), (20, 22), (22, 24), (23, 25))
    # Sparks drawn in.
    v.dot('#9a38ea', (20, 15), (29, 25), (19, 27), (30, 30), (22, 13)); v.dot('#6a1cc4', (30, 16), (20, 31), (28, 12))
    for y in range(v.h):
        for x in range(v.w):
            if gate[y, x]: v.part[y, x] = 'b' if v.tone[y, x] > 0.5 or ((x, y) in v.paint and v.paint[x, y][0] > 60) else 'B'
    # Runes: one on the keystone, a pair on the shoulders of the arch, one down each pillar.
    rune(v, (24, 2), (25, 2), (24, 3), (26, 3), (24, 4), (25, 5), (26, 5), (24, 7))
    rune(v, (15, 6), (16, 7), (15, 8), (14, 8)); rune(v, (35, 6), (34, 7), (35, 8), (36, 8))
    rune(v, (19, 3), (20, 3)); rune(v, (30, 3), (31, 3))
    rune(v, (14, 24), (14, 25), (15, 24)); rune(v, (35, 23), (35, 24), (34, 23))
    rune(v, (4, 35), (4, 36), (4, 37), (3, 35), (5, 37)); rune(v, (46, 35), (46, 36), (47, 36), (46, 38))
    chips(v, (12, 19), (16, 30), (36, 29), (33, 18), (22, 6), (29, 7), (7, 21), (43, 25), (12, 36))
    v.add(-0.22, *v.path((36, 21), (35, 24), (37, 26)), *v.path((13, 28), (15, 31), (14, 33)), *v.path((18, 5), (19, 8)))
    v.add(0.12, *v.path((37, 22), (36, 25)), *v.path((14, 28), (16, 31)), *v.path((19, 5), (20, 7)))
    seams(v, left, right)
    v.colours(RAMPS)


def back(v):
    v.puff()
    left, right = v.parts('L') & (v.x < 12) & (v.y < 41) & ~((v.x > 8) & (v.y > 36)), v.parts('A') & (v.x > 38)
    wall = v.poly((17.4, 42), (17.4, 15), (19, 11.4), (22, 9.2), (25, 8.6), (28, 9.2), (31, 11.4), (32.6, 15), (32.6, 42))
    arms(v, left, right)
    stones(v, wall)
    # The gateway walled up with rough blocks, set back in the arch.
    for i, row in enumerate(((8, 14.2, (17, 22.6, 28.4, 33)), (14.2, 20.4, (17, 20, 30.4, 33)), (20.4, 26.6, (17, 21.4, 29, 33)), (26.6, 31.4, (17, 23, 27.4, 33)), (31.4, 36.4, (17, 20.6, 30, 33)), (36.4, 42, (17, 23.4, 28.6, 33)))):
        a, b, cuts = row
        for j, (x1, x2) in enumerate(zip(cuts, cuts[1:])):
            v.lay(v.slab((x1 + 0.2, a + 0.2), (x2 - 0.2, a + 0.2), (x2 - 0.2, b - 0.2), (x1 + 0.2, b - 0.2), z=2.6 + 0.9 * ((i * 3 + j * 5) % 4) / 3, bevel=1.4, bulge=0.7), wall)
    # The seal: a diamond of stone clamped over it.
    seal = v.lay(v.slab((25, 11.6), (32.4, 20), (25, 28.6), (17.6, 20), z=5.4, bevel=1.5, bulge=1.2), wall)
    v.light(**LIGHT)
    v.be('stone', v.solid)
    v.grain(v.solid, 0.09, 2.6, 41); v.grain(v.solid, 0.04, 1.2, 42)
    # The seal stands clear of the wall: a bright edge toward the light, a dark one away from it, the wall quiet round it.
    plate = v.over == seal
    v.tone[wall & ~plate] -= 0.07
    v.tone[plate] = 0.5 + 0.02 * (20 - v.y[plate]) - 0.012 * (v.x[plate] - 25)
    v.grain(plate, 0.05, 2, 43)
    rim = plate & ~(np.roll(plate, 1, 0) & np.roll(plate, -1, 0) & np.roll(plate, 1, 1) & np.roll(plate, -1, 1))
    v.tone[rim & (v.x + v.y < 45)] += 0.22; v.tone[rim & (v.x + v.y >= 45)] -= 0.2
    # Its sign: the eye of the other side shut to a slit in a cut ring.
    v.add(-0.24, (25, 15), (23, 16), (24, 16), (26, 16), (27, 16), (22, 18), (28, 18), (21, 20), (29, 20), (22, 22), (28, 22), (23, 24), (24, 24), (26, 24), (27, 24), (22, 17), (28, 17), (22, 23), (28, 23), (21, 19), (21, 21), (29, 19), (29, 21))
    v.dot('#12041f', *[(x, y) for x in (24, 26) for y in range(18, 23)], (25, 17), (25, 23))
    v.dot('#5a14a8', (25, 18), (25, 22)); v.dot('#8a34de', (25, 19), (25, 21)); v.dot('#b45cf4', (25, 20))
    # The crack below, light behind it, and the foot of the wall where it has broken through.
    crack = v.path((25, 28), (24, 30), (26, 32), (25, 34))
    v.dot('#5a14a8', *crack); v.dot('#9a40ee', *crack[2:-1:2])
    v.dot('#3d0a80', *v.path((26, 32), (29, 33)), *v.path((24, 30), (21, 31)), (27, 29), (28, 28))
    hole = {'1': '#0b0420', '2': '#270858', '3': '#4a0c94', '4': '#7a1ad6', '5': '#a850f4'}
    for y, line in ((34, '  12  '), (35, ' 1242 '), (36, ' 24321'), (37, '134531'), (38, '234542'), (39, '134432')):
        for i, k in enumerate(line):
            if k != ' ': v.dot(hole[k], (23 + i, y))
    v.lamp(25, 36, 6, 9, GLOW, 0.5, wall); v.lamp(25, 29, 6, 5, GLOW, 0.3, wall)
    rune(v, (24, 3), (25, 3), (26, 4), (24, 5), (25, 6)); rune(v, (15, 7), (15, 8), (16, 9)); rune(v, (34, 7), (35, 8), (34, 9))
    rune(v, (14, 23), (14, 24), (15, 25)); rune(v, (35, 28), (35, 29), (36, 30))
    rune(v, (6, 27), (7, 28), (6, 29)); rune(v, (44, 27), (43, 28), (44, 29))
    chips(v, (12, 20), (16, 29), (36, 24), (33, 18), (21, 6), (29, 5), (8, 22), (3, 36), (46, 35), (20, 33), (30, 36), (19, 12), (29, 24))
    v.add(-0.22, *v.path((36, 33), (35, 36), (37, 38)), *v.path((13, 28), (15, 31), (14, 34)), *v.path((31, 4), (30, 7)))
    v.add(0.12, *v.path((37, 34), (36, 37)), *v.path((14, 28), (16, 31)))
    seams(v, left, right)
    v.colours(RAMPS)
