# The ember smith: a squat iron furnace with bull horns, a grated fire in its belly, a flame in its hand.
import numpy as np

CLASS = 'ForgeKeeper'
WHAT = "The ember smith with its iron worked over: plates that bulge and overlap, rivets and dents, a lit hearth, a back."
RAMPS = {
    'iron': ['#08080f', '#10111b', '#191b29', '#232736', '#303646', '#424a5b', '#596173', '#7d8593', '#a9aeb4'],
    'horn': ['#0b0a10', '#17161f', '#262632', '#3a3a46', '#54535c', '#77747a', '#a39d9a'],
    'brick': ['#1c0a08', '#2f150b', '#48230f', '#662f14', '#8a421b', '#ae5524', '#cf7434'],
    'strap': ['#120b0b', '#22120d', '#371d12', '#512b18', '#6e3d20'],
}
FIRE = '#ff6c14'
LIGHT = dict(way=(-0.55, -0.8, 0.75), ambient=0.1, diffuse=0.5, shine=0.3, tight=14, shadow=0.16, reach=8, crease=0.09)


def flame(v, *rows):
    # Fire over what the arm holds: '1' dark red to '6' the white heart.
    c = {'1': '#8e2008', '2': '#c93804', '3': '#f07a28', '4': '#f5a630', '5': '#f9c869', '6': '#fff0b8'}
    for x, y, line in rows:
        for i, k in enumerate(line):
            if k != ' ': v.dot(c[k], (x + i, y))


def side(v):
    v.puff()
    # Legs: short pillars in boots, greaves over them.
    v.lay(v.limb((12, 38, 5.2), (11.5, 45, 4.6), z=-1))
    v.lay(v.limb((28.5, 38, 5.2), (28.5, 45, 4.8), z=-1))
    v.lay(v.ball(11.8, 48, 4.6, 3.4, 3, z=0, square=2.6))
    v.lay(v.ball(29, 48, 5.4, 3.4, 3, z=0, square=2.6))
    v.lay(v.ball(12, 42.2, 3.2, 3, 2.4, z=2.6))
    v.lay(v.ball(29.6, 42.4, 3.2, 3, 2.4, z=2.6))
    # The furnace body, one barrel.
    v.lay(v.melt(3, v.ball(21.5, 31, 12.6, 13.5, 8, z=0, square=2.8), v.ball(20, 22, 13, 7, 6, z=-0.5)))
    # The far arm hangs heavy: shoulder, forearm in a bracer, fist.
    v.lay(v.melt(2, v.limb((8, 22, 5.6), (4.8, 29, 4.8)), v.limb((4.6, 29, 4.9), (4.8, 34, 4.3)), v.ball(4.8, 36.4, 4.3, 3.8, 4)), v.poly((-1, 15), (11, 15), (10, 24), (9, 40), (-1, 40)))
    v.lay(v.ball(8.6, 20.6, 5.2, 4.6, 4.5, z=1.6), v.poly((-1, 15), (14, 15), (14, 27), (-1, 27)))
    # The near arm holds the fire out in a cupped hand.
    arm = v.parts('Aa')
    v.lay(v.melt(2, v.limb((32.5, 22, 3.6), (35, 27, 3.4), (38, 31.5, 4.2)), v.limb((38, 32, 4.2), (43, 34, 3.8)), v.ball(39.5, 36, 3.6, 3.6, 3.4), v.ball(44, 32.8, 4, 3, 3.6)), arm)
    v.lay(v.ball(32.4, 21.8, 2.6, 4.2, 3, z=2.5), v.poly((29, 16), (36, 16), (36, 27), (29, 27)))
    # The hearth: an iron rim round a hollow.
    v.lay(v.slab((12.5, 28), (15.5, 25), (27.5, 25), (30.5, 28), (30.5, 39), (28.5, 41.5), (14.5, 41.5), (12.5, 39), z=7.6, bevel=1.4))
    v.hearth = v.lay(v.ball(22, 33.2, 8.4, 8.4, -2.5, z=6.4, square=3.2))
    # Collar plates under the chin.
    v.lay(v.slab((16, 22), (29.5, 22), (28.5, 25.4), (17, 25.4), z=8.2, bevel=1.3))
    v.lay(v.slab((15, 18.6), (30, 18.6), (29.4, 22.4), (16, 22.4), z=9.4, bevel=1.5))
    # The helmet: a dome, a brow that hangs over the eyes, bull horns.
    v.lay(v.melt(1.5, v.limb((13.5, 11.8, 2.9), (10.2, 11, 2.5), (8.9, 8.4, 1.7), (9.5, 5, 0.9), z=6), v.ball(14.5, 12, 2.6, 2.6, 2.4, z=6)), v.parts('H'))
    v.lay(v.melt(1.5, v.limb((28.5, 12.4, 2.6), (31, 11.4, 2.4), (31.4, 8.6, 1.7), (29.8, 6, 0.9), z=5)), v.parts('H'))
    v.lay(v.ball(22, 15.5, 8.2, 7.8, 6.5, z=7, square=2.5), v.parts('HE'))
    v.lay(v.slab((14.6, 13.2), (22, 11.8), (29.4, 13.2), (29.2, 14.6), (22.4, 15.6), (21.4, 15.6), (14.8, 14.6), z=13.4, bevel=1.2), v.parts('HE'))
    v.light(**LIGHT)

    v.be('iron', v.solid)
    horn = v.parts('H') & (v.poly((7, 4), (12.6, 4), (12.6, 14.6), (7, 14.6)) | v.poly((29.6, 5), (33.5, 5), (33.5, 14.5), (29.6, 14.5)))
    v.be('horn', horn)
    hearth = v.over == v.hearth
    v.be('brick', hearth)
    v.grain(v.solid & ~hearth, 0.07, 3.2, 11)
    v.grain(v.solid & ~hearth, 0.035, 1.3, 12)

    # Horns: rings that crowd near the root, a worn tip.
    v.add(-0.13, (12, 10), (12, 12), (11, 13), (10, 10), (9, 9), (30, 10), (31, 9), (30, 12))
    v.add(0.22, (9, 6), (9, 7), (10, 5), (30, 7), (13, 11), (12, 11))
    # Helmet: a ridge over the crown, a riveted brow band, one old dent.
    v.ridge((21, 8), (22, 12), high=0.13, low=0.1, side=(1, 0))
    v.rivets((16, 13), (19, 12), (25, 12), (28, 13))
    v.add(-0.16, (25, 9), (26, 10)); v.add(0.12, (26, 9), (27, 11))
    # The slit under the brow.
    v.add(-0.35, *v.path((16, 15), (20, 17)), *v.path((28, 15), (24, 17)), (16, 16), (28, 16), (19, 17), (25, 17), (17, 16), (27, 16))
    # The jaw: a bright upper edge, vents; the gorget under it.
    v.add(0.2, *[(x, 19) for x in range(18, 28)]); v.add(0.18, *[(x, 23) for x in range(18, 28)])
    v.seam((18, 20), (18, 21), side=(1, 0), deep=0.25, lip=0.16)
    v.seam((21, 20), (21, 21), side=(1, 0), deep=0.25, lip=0.16)
    v.seam((24, 20), (24, 21), side=(1, 0), deep=0.25, lip=0.16)
    v.seam((27, 20), (27, 21), side=(1, 0), deep=0.25, lip=0.16)
    # Shoulder and arm plates: a lapped edge, bands on the bracer, knuckles.
    v.ridge((4, 23), (7, 25), (11, 24), high=0.1, low=0.2, side=(0, 1))
    v.rivets((6, 20), (9, 18))
    v.seam((1, 29), (4, 30), (8, 29), side=(0, 1), deep=0.22, lip=0.14)
    v.seam((1, 33), (4, 34), (8, 33), side=(0, 1), deep=0.22, lip=0.14)
    v.rivets((3, 31), (6, 31))
    v.add(-0.2, (3, 37), (3, 38), (5, 38), (6, 37), (7, 36))
    v.add(0.12, (2, 36), (4, 36), (4, 37))
    v.seam((35, 26), (38, 27), side=(0, 1), deep=0.2, lip=0.12)
    v.seam((36, 30), (37, 33), (36, 34), side=(1, 0), deep=0.2, lip=0.1)
    v.add(-0.22, (40, 34), (40, 35), (40, 36), (43, 34), (43, 35), (45, 33), (45, 34))
    v.add(0.12, (41, 34), (41, 35), (44, 34))
    # Rim of the hearth: rivets not quite even, soot under it.
    v.rivets((14, 29), (13, 33), (14, 37), (30, 30), (30, 34), (29, 38), (18, 41), (25, 41))
    # Knees and boots.
    v.seam((8, 45), (12, 46), (15, 45), side=(0, 1), deep=0.18, lip=0.14)
    v.seam((25, 45), (29, 46), (32, 45), side=(0, 1), deep=0.18, lip=0.14)
    v.rivets((11, 41), (30, 41))
    v.add(0.1, (10, 47), (11, 47), (27, 47), (28, 47))

    # Bricks: uneven courses, darker up where the soot is, lit from the coals below.
    v.tone[hearth] = 0.5 + (v.y[hearth] - 33) * 0.02
    v.tone[hearth] -= 0.05 * np.abs(v.x[hearth] - 22) / 8
    v.grain(hearth, 0.14, 1.7, 5)
    for y, cuts in ((28, (17, 22, 26)), (31, (15, 20, 28)), (34, (17, 27)), (41, (18, 25))):
        v.add(-0.17, *[(x, y) for x in range(14, 30) if hearth[y, x] and (x + y) % 6])
        v.add(-0.17, *[(x, y - k) for x in cuts for k in (1, 2) if hearth[y - k, x]])
    # Two fire slits over a grate of coals: the belly's own grim look.
    fire = {'1': '#7d2408', '2': '#b8440c', '3': '#ea7c1e', '4': '#ff9a38', '5': '#ffc058', '6': '#ffe9a0'}
    for y, line in ((30, ' 1          1  '), (31, ' 4432    2344  '), (32, '  244    442   '), (33, '   1      1    '), (34, '       4       '),
                    (35, '     4 5543    '), (36, ' 2 3 556653 42 '), (37, ' 43 566 6533542'), (38, '244 45  6525 43'), (39, '1232233 3223221')):
        for i, k in enumerate(line):
            if k != ' ' and hearth[y, 15 + i]: v.dot(fire[k], (15 + i, y))
    # The grate: two rails, bars between, black against the coals.
    bars = [(x, y) for x in (17, 20, 23, 27) for y in (36, 37, 38)] + [(x, 39) for x in range(15, 29)]
    for x, y in bars:
        v.paint.pop((x, y), None); v.stuff[y, x] = 'iron'; v.tone[y, x] = 0.16 + (0.2 if y == 39 and x % 3 != 2 else 0.12 if y == 36 else 0)
    # All of the hearth but its bars flares when it winds up.
    v.part[hearth] = 'b'
    for x, y in bars: v.part[y, x] = 'B'
    v.lamp(22, 37, 11, 13, FIRE, 0.4, ~hearth & (v.y > 24))

    # The flame in its hand, and its light.
    flame(v, (41, 23, '2'), (41, 24, '32'), (40, 25, '233 2'), (40, 26, '24332'), (40, 27, '345432'), (39, 28, '2456543'), (39, 29, '34566542'), (40, 30, '255554'))
    v.lamp(43, 28, 7, 13, FIRE, 0.55, v.parts('AB') & (v.x > 29))
    v.dot('#6b3a22', (46, 30)); v.dot('#ff9a48', (41, 31), (43, 31), (44, 31)); v.dot('#c86a34', (42, 31), (45, 31), (46, 31))
    # Eyes: thin, slanting in under the brow.
    v.part[16, [17, 18, 25, 26]] = 'H'
    for x, y in ((17, 15), (18, 16), (27, 15), (26, 16)): v.part[y, x] = 'E'
    v.dot('#e07a14', (17, 15), (27, 15)); v.dot('#ff9c38', (18, 16), (26, 16)); v.dot('#5e240c', (19, 16), (25, 16), (18, 17), (26, 17))
    v.colours(RAMPS)


def back(v):
    v.puff()
    v.lay(v.limb((17.5, 39, 5), (18, 45, 4.4), z=-1))
    v.lay(v.limb((36, 39, 5), (36, 45, 4.4), z=-1))
    v.lay(v.ball(18, 48, 5, 3.2, 3, z=0, square=2.6))
    v.lay(v.ball(36, 48, 4.8, 3.2, 3, z=0, square=2.6))
    # The barrel of the body and the wide shoulders in one.
    v.lay(v.melt(3, v.ball(27, 32, 13.4, 12.6, 7, z=0, square=2.8), v.ball(28, 20.5, 16.5, 8.5, 7, z=0, square=2.3)))
    v.lay(v.melt(2, v.limb((43, 20, 5), (44.5, 27, 4.5), (44, 33, 3.9)), v.ball(43.6, 34.6, 3.6, 3.4, 3.6)), v.poly((39, 12), (49, 12), (49, 40), (40.5, 40), (41, 28)))
    v.lay(v.ball(41.4, 18.4, 5, 4.4, 4, z=2.4), v.poly((36, 10), (49, 10), (49, 26), (36, 26)))
    arm = v.parts('Aa') | v.poly((8, 23), (14, 23), (14, 35), (8, 35))
    v.lay(v.melt(2, v.limb((13, 19.5, 4.5), (10.5, 26, 4.6), (8.5, 30, 4.2), (4.5, 29.4, 3.2)), v.ball(3, 28.6, 3.6, 2.6, 2.6)), arm)
    v.lay(v.ball(14.6, 18.6, 4.6, 4, 4, z=2.4), v.poly((9, 12), (20, 12), (20, 26), (9, 26)))
    # A furnace door bolted on its back, a chimney either side, straps from the collar.
    v.lay(v.limb((19.6, 17, 2.2), (19.4, 26.5, 2.2), z=6.4))
    v.lay(v.limb((35.6, 17, 2.2), (35.8, 26.5, 2.2), z=6.4))
    v.lay(v.slab((22.4, 16.6), (32.8, 16.6), (32.8, 26.4), (30, 29), (25, 29), (22.4, 26.4), z=7.2, bevel=1.5, bulge=0.8))
    # The apron's leather belt and its tail.
    v.lay(v.slab((14, 31.2), (27, 32.6), (39.6, 31.2), (39.8, 34.2), (27, 35.8), (13.8, 34.2), z=7, bevel=1.1, bulge=0.8))
    v.lay(v.slab((21.5, 35.2), (33, 35.2), (32.4, 40.4), (30, 42.4), (27.4, 41), (24.4, 42.6), (22.2, 40.2), z=6.2, bevel=1.2, bulge=0.6))
    v.lay(v.slab((24.8, 32), (29.6, 32), (29.6, 36.2), (24.8, 36.2), z=8.4, bevel=1))
    # Neck guard, dome, horns.
    v.lay(v.melt(1.5, v.limb((19.5, 7.8, 2.6), (16, 6.8, 2.5), (14.4, 4, 1.8), (15.8, 1.2, 0.9), z=6)), v.parts('H'))
    v.lay(v.melt(1.5, v.limb((32.5, 7.6, 2.4), (37, 6.4, 2.5), (38.6, 3.6, 1.7), (37.2, 0.6, 0.9), z=6)), v.parts('H'))
    v.lay(v.slab((16.4, 11.6), (21, 10.4), (33, 10.4), (37, 11.6), (38, 15.6), (27, 16.8), (15, 15.6), z=7.4, bevel=1.7, bulge=1.5), v.parts('H'))
    v.lay(v.ball(26.5, 10.6, 8.8, 7.6, 6, z=7.4, square=2.4), v.parts('H') & (v.y <= 12))
    v.light(**LIGHT)

    v.be('iron', v.solid)
    v.be('horn', v.parts('H') & (v.poly((12, 0), (18.4, 0), (18.4, 9.6), (12, 9.6)) | v.poly((35, -1), (40.5, -1), (40.5, 9), (35, 9))))
    leather = v.poly((12, 31), (41, 31), (41, 34.8), (27, 36), (12, 34.8)) & (v.x >= 13) & ~((v.y == 31) & (v.x > 17) & (v.x < 36)) | v.poly((21, 35), (33.6, 35), (33, 43), (21.4, 43))
    leather &= v.parts('B')
    v.be('strap', leather)
    v.be('iron', v.poly((24.6, 31.6), (30, 31.6), (30, 36.4), (24.6, 36.4)))
    v.grain(v.solid, 0.07, 3.2, 21)
    v.grain(v.solid, 0.035, 1.3, 22)

    v.add(-0.13, (17, 6), (16, 8), (15, 5), (14, 5), (36, 6), (35, 7), (38, 5), (37, 4))
    v.add(0.22, (15, 2), (15, 3), (38, 1), (37, 1), (18, 6))
    # Dome: a riveted band and the crown's ridge.
    v.ridge((26, 4), (26, 9), high=0.12, low=0.1, side=(1, 0))
    v.seam((19, 10), (26, 11), (34, 10), side=(0, 1), deep=0.22, lip=0.22)
    v.rivets((20, 12), (24, 13), (29, 13), (33, 12))
    v.add(-0.15, (22, 6), (23, 7)); v.add(0.12, (23, 6), (24, 7))
    # Shoulder plates lap over the arms.
    v.ridge((11, 21), (14, 22), (18, 21), high=0.1, low=0.2, side=(0, 1))
    v.ridge((38, 21), (42, 22), (46, 20), high=0.1, low=0.2, side=(0, 1))
    v.rivets((13, 17), (16, 19), (40, 18), (44, 17))
    # Pipes: bands. The door: a hinge, slits that let a little of the fire out, bolts, a scrape.
    for y in (19, 23): v.seam((18, y), (21, y), side=(0, 1), deep=0.2, lip=0.12); v.seam((34, y + 1), (37, y + 1), side=(0, 1), deep=0.2, lip=0.12)
    v.rivets((25, 18), (31, 18), (25, 26), (31, 25))
    v.add(0.15, (26, 26), (27, 25), (28, 24)); v.add(-0.1, (27, 26), (28, 25))
    for y in (20, 22): 
        v.add(-0.3, *[(x, y) for x in range(25, 31)])
        v.add(0.12, *[(x, y + 1) for x in range(25, 31)])
    v.dot('#7a2a0c', (30, 20), (26, 20), (29, 20), (30, 22), (26, 22)); v.dot('#c44e10', (27, 20), (28, 22), (27, 22)); v.dot('#f08a2c', (28, 20))
    v.lamp(28, 21, 12, 6, FIRE, 0.3, v.poly((22, 16), (33, 16), (33, 27), (22, 27)))
    # Side plates of the barrel below the pack, the arm's bands, knuckles.
    v.seam((15, 27), (16, 30), side=(1, 0), deep=0.16, lip=0.1)
    v.seam((38, 26), (38, 30), side=(1, 0), deep=0.16, lip=0.1)
    v.rivets((17, 29), (37, 29), (23, 30), (32, 30))
    v.seam((41, 26), (45, 27), (47, 26), side=(0, 1), deep=0.2, lip=0.14)
    v.seam((41, 30), (44, 31), (46, 30), side=(0, 1), deep=0.2, lip=0.14)
    v.add(-0.2, (43, 35), (45, 35), (43, 36)); v.add(0.12, (42, 34), (44, 34))
    v.seam((9, 24), (12, 26), side=(0, 1), deep=0.2, lip=0.12)
    v.seam((7, 27), (7, 31), side=(1, 0), deep=0.18, lip=0.12)
    v.add(-0.2, (2, 29), (4, 30)); v.add(0.12, (3, 29))
    # Leather: stitches, creases, a torn hem; the buckle.
    v.add(0.16, (16, 33), (19, 33), (22, 34), (32, 34), (35, 33), (38, 33))
    v.add(-0.14, (18, 32), (18, 34), (34, 33), (34, 34), *v.path((24, 37), (23, 41)), *v.path((29, 37), (30, 41)), (27, 40))
    v.add(0.12, *v.path((25, 37), (25, 40)), (31, 38), (31, 39), (28, 38))
    v.add(-0.35, (26, 34), (27, 34), (28, 34)); v.add(0.15, (25, 33), (26, 33), (27, 33))
    v.seam((14, 45), (18, 46), (22, 45), side=(0, 1), deep=0.18, lip=0.14)
    v.seam((32, 45), (36, 46), (39, 45), side=(0, 1), deep=0.18, lip=0.14)
    v.rivets((16, 42), (35, 42))
    v.add(-0.1, *[(x, 41) for x in range(14, 40) if v.stuff[41, x] == 'iron'])

    flame(v, (5, 19, '2'), (4, 20, '23'), (3, 21, '2342'), (2, 22, '234432'), (2, 23, '245543'), (2, 24, '34665'), (1, 25, '2456553'), (1, 26, '3455'))
    v.dot('#ff9a48', (5, 26), (3, 27)); v.dot('#c86a34', (4, 27), (6, 26), (5, 27)); v.dot('#8e4a28', (2, 27), (6, 27))
    v.lamp(5, 24, 7, 13, FIRE, 0.55, v.parts('AB') & (v.x < 20))
    v.colours(RAMPS)
