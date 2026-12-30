# The lava titan: cooled rock in slabs over a molten body. The rock is one mass lit once; the lava keeps where it ran, with a
# crust at its edges, a hot middle, and plates of crust adrift in the belly.
import numpy as np
from grid import *
from stone import *

RAMPS = {
    'rock': ['#0b0709', '#150f12', '#1f191c', '#2b2528', '#383235', '#474144', '#585254', '#6b6563', '#827b75', '#a0978b'],
    'lava': ['#3c0e0b', '#6b1610', '#a02413', '#cf3f18', '#e9651d', '#f58d2a', '#f9b340', '#fbd565', '#fdeb8e', '#fff6bc'],
}
LIGHT = dict(way=(-0.5, -0.74, 0.62), ambient=0.17, diffuse=0.66, shine=0.03, tight=10, shadow=0.17, reach=8, crease=0.075)
HEAD, TRUNK, ARM, LEG = 'HE', 'T', 'AB', 'LM'


def lava_of(v):
    r, g, b = v.old[..., 0], v.old[..., 1], v.old[..., 2]
    return v.solid & (r >= 100) & (r - b >= 70) & (g <= r)


def finish(v, salt, dark=0.3):
    # dark: how much of the old picture's own light stays in the rock.
    lava = lava_of(v); rock = v.solid & ~lava
    v.be('rock', rock); v.be('lava', lava)
    head = rock & v.parts(HEAD)
    v.keep(rock & ~head, 0.15)
    # The face is where one looks: its brow and cheeks as they were drawn, a little lighter, turned to the light.
    if head.any(): v.tone[head] = (0.12 + 0.62 * np.clip(light_of(v) / 0.36, 0, 1) + 0.3 * (v.tone - np.median(v.tone[head])))[head]
    v.tone[rock] = soften(v.tone, 0.26, 0.66, 0.55, 0.5)[rock]
    # Where it drew a joint black the slabs part: a groove, its lower lip worn light.
    l = light_of(v)
    joint = rock & ~head & (l < 0.03) & (inward(v.solid) > 2) & (blur(l, rock, 2) > 0.075)
    v.tone[joint] -= 0.13; lip = np.roll(joint, 1, 0) & rock & ~joint; v.tone[lip] += 0.1
    planes(v, rock & ~head, 6, 0.075, salt)
    v.grain(rock, 0.025, 2.0, salt + 5)
    # Rock lies over the lava: its lip dark on the light's side, and lit from below on the other.
    v.tone[rock & np.roll(lava, -1, 0)] -= 0.08
    rim, shade = side_of(v)
    v.tone[rock & rim] -= 0.13; v.tone[rock & shade] = np.minimum(v.tone, 0.16)[rock & shade]
    # Lava: as hot as it was drawn, cooler at the edges, running in threads.
    l = light_of(v); deep = inward(lava)
    heat = 0.14 + 0.62 * np.clip((l - 0.2) / 0.62, 0, 1)
    heat = np.where(deep <= 1, heat - 0.2, heat + 0.045 * np.minimum(deep - 1, 3))
    heat += (smooth_noise(v.x * 1.0 + v.y * 0.6, v.y * 1.7, 2.6, salt + 9) - 0.5) * 0.26
    v.tone[lava] = np.clip(heat, 0.05, 0.97)[lava]


def plates(v, *spots):
    # Cooled plates adrift in a pool of lava.
    for x, y, w in spots:
        for i in range(w):
            v.tone[y, x + i] = 0.33 if 0 < i < w - 1 else 0.44
            if v.stuff[y - 1, x + i] == 'lava': v.tone[y - 1, x + i] = max(v.tone[y - 1, x + i], 0.86)


def toes(v, y, *xs):
    for x in xs: v.add(-0.3, (x, y), (x, y - 1))


def body(v, *forms):
    v.puff(z=-3.5, depth=1.1)
    for form, letters in forms: v.lay(form, v.parts(letters))
    bump(v, v.solid & ~lava_of(v), 13, 1.0)
    # The lava lies in its bed.
    bed = np.repeat(np.repeat(lava_of(v), 4, 0), 4, 1)
    v.height = np.where(bed, v.height - 0.8, v.height)
    v.light(**LIGHT)


def front(v):
    m = v.melt
    body(v,
         (m(3, v.ball(32, 27, 16, 17, 9), v.ball(32, 42, 13, 10, 7)), TRUNK),
         (m(2, v.ball(26, 24, 7, 6.4, 6, z=5), v.ball(41, 24, 6, 6, 6, z=5)), TRUNK), (v.ball(24.4, 12.6, 4, 7, 4, z=5), TRUNK),
         (m(2, v.ball(35, 13, 8, 9.4, 8, z=5), v.ball(36, 7.6, 6, 3.4, 4, z=9)), HEAD),
         (m(2.5, v.ball(15.4, 17, 8, 7, 8, z=4), v.limb((14, 24, 7), (12, 28, 6.6), z=3), v.limb((11, 31, 6.6), (9.6, 42, 6.4), z=3), v.ball(11, 46.4, 7, 6.4, 7, z=4)), 'A'),
         (m(2.5, v.ball(49, 17, 7, 6.6, 8, z=4), v.limb((49.6, 24, 6), (51, 28, 6), z=3), v.limb((53, 31, 6), (55, 42, 5.4), z=3), v.ball(54.6, 45, 5.6, 6.4, 7, z=4)), 'B'),
         (m(2, v.ball(26, 46, 6.6, 8, 7, z=3), v.ball(23.6, 58, 6.4, 5, 5, z=4)), 'LTA'), (v.ball(41, 46, 6.4, 7, 7, z=3), 'MTB'),
         (v.ball(23.6, 58, 6.8, 5, 5, z=4), 'L'), (v.ball(41, 58, 8, 5, 5, z=4), 'M'))
    finish(v, 11)
    # A brow over the eyes, a line of a mouth, the muscle cut in the rock.
    v.add(-0.12, *v.path((31, 13), (38, 13))); v.add(0.1, *v.path((32, 12), (38, 12))); v.add(-0.16, (30, 14), (32, 14), (37, 14), (39, 14))
    v.add(-0.18, *v.path((33, 18), (37, 18))); v.add(0.08, *v.path((34, 19), (36, 19)))
    crack(v, (12, 15), (15, 17), (14, 21)); crack(v, (50, 13), (49, 17), (51, 20)); crack(v, (25, 24), (28, 26)); crack(v, (9, 32), (11, 36), (9, 39)); crack(v, (53, 31), (52, 35), (54, 38))
    crack(v, (24, 34), (26, 37)); crack(v, (43, 27), (41, 28)); crack(v, (22, 44), (24, 48)); crack(v, (38, 43), (39, 47)); crack(v, (30, 42), (33, 44), (37, 43), deep=0.13)
    for x in (9, 12, 15): crack(v, (x, 47), (x, 50))
    for x in (53, 56): crack(v, (x, 46), (x, 49))
    chip(v, (13, 13), (18, 16), (47, 14), (8, 27), (15, 27), (52, 26), (9, 44), (55, 43), (25, 42), (40, 43), (22, 57), (38, 57), (28, 22), (39, 24), (34, 7))
    plates(v, (33, 34, 3), (37, 36, 3), (36, 32, 2), (34, 38, 2))


def front_side(v):
    m = v.melt
    body(v,
         (m(3, v.ball(33, 26, 13, 16, 9), v.ball(33, 42, 11, 10, 7)), TRUNK), (m(2, v.ball(30, 24, 6.4, 6.6, 6, z=5), v.ball(41, 24, 4, 6, 4, z=4)), TRUNK), (v.ball(29, 13, 6, 6, 4, z=4), TRUNK),
         (m(2, v.ball(38, 14, 7.4, 8, 8, z=5), v.ball(39, 10, 6, 3.6, 4, z=9)), HEAD),
         (m(2.5, v.ball(20.6, 22, 8, 8, 8, z=6), v.limb((18, 29, 7.4), (16, 34, 7), z=5), v.limb((15, 36, 7), (15.4, 48, 6.4), z=5), v.ball(17, 53, 6.6, 6, 7, z=6)), 'A'),
         (m(2, v.ball(48, 17, 4.4, 7, 6), v.limb((49, 24, 5), (51, 34, 5)), v.ball(50.6, 38, 4.6, 4.6, 5, z=1)), 'B'),
         (v.ball(28.6, 45, 5.4, 8, 6, z=3), 'TL'), (v.ball(43, 43.6, 5, 6, 5, z=2), 'TM'), (m(2, v.ball(29, 57.4, 6.6, 4.8, 5, z=5), v.ball(28.6, 47, 5, 7, 5, z=3)), 'L'), (v.ball(42, 51.6, 6, 4.4, 5, z=2), 'M'))
    finish(v, 23)
    v.add(-0.14, *v.path((36, 15), (43, 14))); v.add(0.1, *v.path((37, 13), (43, 12))); v.add(-0.16, *v.path((39, 20), (43, 19)))
    crack(v, (18, 18), (20, 22), (18, 26)); crack(v, (24, 20), (23, 25)); crack(v, (13, 34), (15, 38)); crack(v, (19, 38), (18, 43)); crack(v, (29, 21), (32, 25)); crack(v, (30, 31), (33, 32))
    crack(v, (27, 42), (28, 47)); crack(v, (25, 35), (27, 39)); crack(v, (50, 27), (49, 31)); crack(v, (35, 43), (38, 45)); crack(v, (30, 11), (33, 14), (32, 18))
    fist = v.parts('A') & (v.y > 47); v.tone[fist] = (0.2 + 0.62 * v.tone + 0.012 * (56 - v.y))[fist]
    for x in (15, 18, 21): crack(v, (x, 52), (x, 57))
    crack(v, (13, 50), (20, 51))
    chip(v, (17, 18), (22, 18), (14, 33), (19, 34), (16, 41), (27, 17), (30, 11), (27, 41), (41, 40), (26, 56), (40, 50), (49, 34), (47, 16))
    plates(v, (37, 35, 3), (39, 37, 2), (35, 37, 2))


def side(v):
    m = v.melt
    body(v,
         (m(3, v.ball(30, 24, 11, 14, 8), v.ball(30, 40, 11, 10, 6)), TRUNK), (v.ball(36, 25, 6, 8, 5, z=3), TRUNK), (v.ball(26, 13, 6, 6, 4, z=4), TRUNK),
         (m(2, v.ball(36, 14, 7, 8, 7, z=4), v.ball(37, 9.6, 5.4, 3.6, 4, z=8)), HEAD),
         (m(2.5, v.ball(25.6, 26, 8, 8, 8, z=6), v.limb((22, 32, 6), (22, 36, 6), z=5), v.limb((22, 38, 6.4), (25, 48, 6), z=5), v.ball(26.6, 53, 6, 5, 6, z=6)), 'A'),
         (m(2, v.limb((44, 24, 3.4), (46, 33, 4)),), 'B'),
         (v.ball(31, 46, 6, 8, 6, z=2), 'LTM'), (v.ball(33, 57, 6, 5, 5, z=2), 'LM'), (v.ball(26, 44, 6, 6, 5, z=5), 'LMA') )
    finish(v, 37)
    v.add(-0.14, *v.path((36, 14), (41, 13))); v.add(0.1, *v.path((36, 12), (41, 11))); v.add(-0.15, *v.path((37, 19), (41, 18)))
    crack(v, (23, 22), (25, 26), (23, 30)); crack(v, (29, 24), (28, 29)); crack(v, (19, 36), (22, 40), (20, 44)); crack(v, (33, 31), (36, 32)); crack(v, (27, 42), (25, 46)); crack(v, (30, 44), (32, 48)); crack(v, (24, 11), (26, 15))
    for x in (24, 27, 31): crack(v, (x, 57), (x, 60))
    chip(v, (22, 22), (27, 22), (20, 35), (25, 37), (24, 43), (30, 43), (22, 49), (27, 11), (33, 24), (45, 27), (29, 55))


def back_side(v):
    m = v.melt
    body(v,
         (m(3, v.ball(27, 21, 14, 14, 9), v.ball(30, 38, 12, 11, 7)), TRUNK), (m(2, v.ball(24, 18, 7, 7, 5, z=5), v.ball(33, 15, 5, 6, 5, z=5)), TRUNK), (m(2, v.ball(27, 35, 6, 6, 4, z=4), v.ball(28, 44, 6, 5, 4, z=4)), TRUNK),
         (v.ball(34.6, 9, 5.4, 6, 6, z=3), HEAD),
         (m(2.5, v.ball(39.6, 24, 7.4, 8, 8, z=7), v.limb((39.6, 31, 6.4), (40.6, 35, 6), z=6), v.limb((41, 37, 6), (45.6, 47, 5.6), z=6), v.ball(47.4, 51.6, 5.6, 5.6, 6, z=7)), 'AB'),
         (m(2, v.ball(24, 48, 6, 6, 5, z=1), v.ball(24, 53, 5, 4, 4, z=2)), 'M'), (m(2, v.ball(35, 51, 6.6, 6, 6, z=3), v.ball(35, 58, 6, 5, 5, z=4)), 'L'), (v.ball(35, 45, 6.6, 6, 5, z=3), 'T'))
    finish(v, 41)
    crack(v, (22, 13), (24, 17), (22, 21)); crack(v, (29, 13), (31, 17)); crack(v, (38, 20), (41, 24), (39, 28)); crack(v, (39, 34), (42, 39)); crack(v, (45, 38), (47, 43)); crack(v, (21, 33), (25, 36), (24, 41)); crack(v, (32, 33), (30, 38), (33, 42))
    crack(v, (23, 46), (25, 50)); crack(v, (35, 52), (37, 55)); crack(v, (28, 43), (31, 46))
    for x in (45, 48, 50): crack(v, (x, 51), (x, 54))
    for x in (33, 36): crack(v, (x, 59), (x, 61))
    chip(v, (24, 14), (31, 14), (37, 21), (42, 22), (39, 35), (44, 40), (26, 34), (31, 36), (23, 45), (33, 50), (34, 8), (26, 42), (46, 48), (34, 57))


def back(v):
    m = v.melt
    body(v,
         (m(3, v.ball(32, 23, 18, 14, 9), v.ball(32, 40, 12, 10, 7)), TRUNK), (m(2, v.ball(24, 17, 6.6, 5.6, 5, z=5), v.ball(41, 17, 6.6, 5.6, 5, z=5)), TRUNK), (m(1.5, v.ball(27, 29, 5, 6, 4, z=5), v.ball(38, 29, 5, 6, 4, z=5)), TRUNK), (m(1.5, v.ball(27, 42, 5.6, 5, 4, z=5), v.ball(37, 42, 5.6, 5, 4, z=5)), TRUNK), (v.ball(32, 14, 2.6, 6, 3, z=8), TRUNK),
         (v.ball(31, 8, 5.6, 4.6, 6, z=4), HEAD),
         (m(2.5, v.ball(15, 21, 6.6, 7, 7, z=5), v.limb((14, 28, 6), (13.6, 33, 6.6), z=4), v.limb((13, 36, 6.4), (12.6, 42, 6), z=4), v.ball(12, 44.6, 5.6, 5, 6, z=5)), 'A'),
         (m(2.5, v.ball(50, 21, 6, 7, 7, z=5), v.limb((51, 28, 6), (52.6, 33, 6), z=4), v.limb((52.6, 36, 6), (51.6, 42, 5.4), z=4), v.ball(51, 43, 5, 4.6, 6, z=5)), 'B'),
         (m(2, v.ball(24.6, 47, 6, 6, 5, z=3), v.ball(25, 55, 6.4, 6, 6, z=4)), 'L'), (m(2, v.ball(39.6, 47, 6, 5, 5, z=3), v.ball(40, 54, 6, 6.4, 6, z=4)), 'M'))
    finish(v, 53)
    crack(v, (23, 13), (25, 17)); crack(v, (40, 13), (42, 17), (40, 20)); crack(v, (13, 18), (15, 22), (13, 26)); crack(v, (51, 17), (50, 22)); crack(v, (12, 31), (15, 35), (13, 39)); crack(v, (53, 30), (51, 35), (54, 38))
    crack(v, (24, 27), (26, 31)); crack(v, (40, 28), (39, 32)); crack(v, (26, 40), (28, 44)); crack(v, (37, 40), (36, 45)); crack(v, (32, 44), (32, 47)); crack(v, (23, 52), (26, 56)); crack(v, (39, 51), (41, 54))
    for x in (10, 13): crack(v, (x, 44), (x, 46))
    for x in (50, 53): crack(v, (x, 42), (x, 44))
    for x in (24, 27, 38, 41): crack(v, (x, 59), (x, 60))
    chip(v, (22, 14), (39, 14), (13, 19), (50, 19), (12, 29), (51, 28), (54, 32), (10, 36), (25, 26), (39, 27), (26, 39), (37, 39), (22, 51), (38, 50), (30, 7))


DRAW = dict(Front=front, FrontSide=front_side, Side=side, BackSide=back_side, Back=back)

if __name__ == '__main__':
    views = views_of('LavaTitanArt.Rows', DRAW)
    for n, draw in DRAW.items(): draw(views[n]); views[n].colours(RAMPS)
    if len(sys.argv) > 1: show(list(views.values()), sys.argv[1])
    write('LavaTitanDetail', "The lava titan's five views with its rock as one mass and its lava crusted at the edges: same outline, parts and lava as LavaTitanArt's.", {n + 'Rows': v for n, v in views.items()})
