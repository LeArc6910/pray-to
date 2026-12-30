# The royal colossus: a clockwork giant of worn bronze plates over a body of dark iron, two torn chains across it. The
# drawing's own light stays in charge; the thick black between its plates becomes the shade under a plate's edge, the
# flat navy becomes iron that is built (bands, rings, bolts), and verdigris lies where the wet runs down and stands.
import numpy as np
from grid import *
from stone import *

RAMPS = {
    'bronze': ['#0e0a17', '#241322', '#3f1f27', '#5e2d2b', '#7f3d2f', '#a35238', '#c66d45', '#e4905a', '#f6b873', '#fbe093'],
    'green':  ['#0f151c', '#1b2b30', '#294440', '#3a5f55', '#4f7d6b', '#6d9b82', '#93b896'],
    'iron':   ['#03040c', '#0a0e1a', '#121a28', '#1b2636', '#273547', '#36495d', '#4c6377', '#6d8799'],
    'chain':  ['#03040c', '#17202e', '#33455a', '#5f7d95', '#98b8ca', '#d3e4ea', '#fbfcfa'],
    'teeth':  ['#03040c', '#121a28', '#35495f', '#7394ae', '#b6d3e2', '#fbfcfa'],
}
LIGHT = dict(way=(-0.5, -0.78, 0.62), ambient=0.16, diffuse=0.66, shine=0.16, tight=14, shadow=0.16, reach=5, crease=0.08)
BLACK, IRON, BRONZE = 'abcdefgh', 'ijl', 'kmnoqrsu'


def near(m, over, times):
    for _ in range(times): m = m | (beside(m) & over)
    return m


def finish(v, salt, chain, keep=0.8, face=None, wet=()):
    l = light_of(v); black = v.was(BLACK)
    rim, shade = side_of(v)
    face = np.zeros_like(v.solid) if face is None else face & v.solid
    chain = chain & v.solid
    bronze, iron = v.was(BRONZE) & ~chain & ~face, v.was(IRON) & ~chain & ~face
    # A black line belongs to the plate it is nearest to.
    a, b = blur(bronze.astype(float), v.solid, 1.1), blur(iron.astype(float), v.solid, 1.1)
    v.be('iron', v.solid); v.be('bronze', bronze | (black & (a > b) & (a > 0.12)))
    old = np.zeros_like(l)
    for stuff, m, (p, q) in (('bronze', bronze, (0.10, 0.86)), ('iron', iron, (0.05, 0.16))):
        on = v.solid & (v.stuff == stuff)
        fill = blur(np.where(m, l, 0), m, 1.2) if m.any() else l
        old = np.where(on, np.clip((np.where(black, np.nan_to_num(fill), l) - p) / (q - p), 0, 1), old)
    t = np.clip(v.tone, 0, 1)
    br, ir = v.stuff == 'bronze', v.stuff == 'iron'
    v.tone[br] = (keep * (0.2 + 0.78 * old ** 0.85) + (1 - keep) * t)[br]
    v.tone[ir] = (0.22 * old + 0.62 * t)[ir]
    # The fold where one plate goes under another: deepest in the middle of the old line.
    fold = black & (inward(v.solid) > 1) & ~face & ~chain
    v.tone[fold & br] = np.minimum(v.tone - 0.26, 0.2)[fold & br]; v.tone[fold & ir] -= 0.2
    v.tone[fold & (inward(black) > 1)] -= 0.12
    lip = np.roll(fold, 1, 0) & ~black & v.solid & ~chain & ~face
    v.tone[lip] += 0.08
    # Cast bronze: a slow unevenness, and wear in short scratches.
    v.grain(br & ~face, 0.035, 3, salt); v.grain(ir, 0.03, 2.4, salt + 1, (1, 0.6))
    # Verdigris: under edges and down the lower side, in patches with a soft rim.
    damp = 0.55 * smooth_noise(v.x, v.y * 1.3, 4.2, salt + 2) + 0.08 * noise(v.x, v.y, salt + 3)
    for (x, y, r) in wet: damp += 0.75 * np.clip(1 - np.hypot(v.x - x, v.y - y) / r, 0, 1)
    green = br & ~rim & ~fold & (damp > 0.72) & (v.tone < 0.66)
    v.be('green', green); v.tone[green] += 0.05
    edge = br & ~green & beside(green); v.tone[edge] -= 0.04
    # Links: one lit face on, the next seen from its side.
    link = chain & ~black
    v.be('chain', chain)
    v.tone[chain & black] = 0.06
    v.tone[link] = np.where((v.y + v.x // 2) % 3 == 0, 0.62, np.where(v.was('v'), 0.86, np.where(v.was('t'), 0.6, 0.36)))[link]
    # The outline: near black, warmer or bluer by what it bounds, lighter toward the light.
    out = rim & v.solid & ~chain
    v.tone[out] = np.minimum(v.tone, 0.16)[out]; v.tone[out & shade] = np.minimum(v.tone, 0.07)[out & shade]


def bolts(v, *points):
    for x, y in points: v.tone[y, x] = max(v.tone[y, x] + 0.2, 0.84); v.add(-0.2, (x + 1, y + 1), (x + 1, y), (x, y + 1))


def ring(v, cx, cy, rx, ry, thick, lift):
    # A hoop: round across its thickness.
    d = np.hypot((v.X - cx) / rx, (v.Y - cy) / ry); n = (d - 1) * (rx + ry) / 2 / thick
    return np.where(np.abs(n) < 1, lift + thick * np.sqrt(np.maximum(0, 1 - n * n)), -np.inf)


def torso(v):
    cx, cy = 33.5, 36.5
    d = np.hypot((v.x - cx) / 17.2, (v.y - cy) / 17.6)
    v.puff(z=-3, depth=0.8)
    v.lay(v.ball(33, 38, 25, 24, 9, z=-2)); v.lay(v.ball(33, 60, 15, 7, 5))
    v.lay(v.limb((8, 6, 6), (18, 14, 6), (23, 20, 4), z=3)); v.lay(v.limb((44, 9, 5), (40, 18, 5), z=2))
    v.lay(ring(v, cx, cy, 17.4, 18, 2.9, 5))
    bump(v, v.solid, 5, 0.9)
    v.light(**LIGHT)
    chain = np.zeros_like(v.solid)
    steel = v.was('vtp') & (v.y < 48) & ((v.x < 17) | (v.x > 39))
    chain = steel | (beside(steel) & v.was(BLACK))
    finish(v, 5, chain, wet=((16, 30, 7), (17, 47, 6), (46, 27, 5), (17, 58, 5), (39, 19, 4)))
    # The belly is hoops of iron, bolted, one under the other round the clock.
    low = v.solid & (v.stuff == 'iron') & (d > 1.05) & (v.y > 38) & ~chain & (inward(v.solid) > 1)
    turn = np.degrees(np.arctan2(v.y - cy, v.x - cx))
    band = (d - 1.05) / 0.21; k = band - np.floor(band)
    v.tone[low] += np.where(k < 0.28, 0.13, np.where(k > 0.78, -0.13, 0.02))[low]
    spot = low & (k > 0.4) & (k < 0.68) & (np.abs((turn + 360 + 8 * np.floor(band)) % 24 - 12) < 1.9)
    v.tone[spot] += 0.24; v.tone[np.roll(np.roll(spot, 1, 0), 1, 1) & low & ~spot] -= 0.14
    # Its left flank is nearer the light than its right.
    v.tone[low] += (0.10 * np.clip((30 - v.x) / 20, -1, 1))[low]
    # The hoop of the clock: a fine groove in its middle, pins at the quarters.
    hoop = (v.stuff == 'bronze') & (d > 0.86) & (d < 1.08)
    v.tone[hoop & (np.abs(d - 0.95) < 0.022) & (np.floor(turn / 9) % 2 == 0)] -= 0.12
    # Neck: rings of a bellows.
    neck = (v.stuff == 'iron') & (v.y < 17) & (v.x > 19) & (v.x < 42) & (inward(v.solid) > 1)
    v.tone[neck] += np.where(v.y % 3 == 0, 0.12, np.where(v.y % 3 == 2, -0.10, 0))[neck]
    # The collar plates: an engraved line along each, a bolt at its end.
    v.seam((11, 9), (15, 13), (19, 18), deep=0.14, lip=0.1); v.seam((42, 12), (43, 19), deep=0.12, lip=0.07)
    bolts(v, (10, 6), (47, 8), (15, 57), (19, 60), (41, 59))
    # What the clock covers.
    inside = d < 0.8
    v.be('iron', inside); v.tone[inside] = 0.32


def head(v):
    v.puff(z=-3, depth=0.8)
    v.lay(v.ball(14, 10, 10.5, 9.5, 8)); v.lay(v.slab((7, 13), (22, 13), (22, 16), (7, 16), z=7, bevel=1.4))
    v.lay(v.ball(14, 22, 9, 6.5, 5, z=2)); v.lay(v.ball(5, 16.5, 3, 5, 3, z=4)); v.lay(v.ball(22.5, 20, 2.4, 3.4, 2, z=3))
    bump(v, v.solid, 5, 0.8)
    v.light(**LIGHT)
    teeth = (v.y >= 20) & (v.y <= 25) & (v.x >= 9) & (v.x <= 21) & (v.was('vtp') | v.was(BLACK) | v.was(IRON))
    finish(v, 11, np.zeros_like(v.solid), keep=0.84, face=teeth, wet=((20, 9, 4), (6, 20, 4), (20, 23, 3)))
    v.be('teeth', teeth)
    v.tone[teeth] = np.where(v.was('v'), 0.9, np.where(v.was('t'), 0.7, np.where(v.was('p'), 0.4, 0.05)))[teeth]
    # The jaw's plate is one bar of steel, lit from the left.
    bar = teeth & (v.y == 25) & v.was('v'); v.tone[bar] = np.where(v.x < 14, 0.92, np.where(v.x < 18, 0.7, 0.45))[bar]
    # The sockets under the brow: deep, so that the slits in them burn alone.
    for x in range(10, 24):
        for y in range(15, 18):
            if v.solid[y, x] and (v.was('vtp' + BLACK + IRON)[y, x]): v.be('iron', (v.x == x) & (v.y == y)); v.tone[y, x] = 0.05
    # The helm is two halves riveted along its crest, the cheek hinge a ring.
    v.seam((17, 5), (18, 9), (18, 12), deep=0.13, lip=0.09)
    v.rivets((10, 13), (15, 13), (20, 13), high=0.2, low=0.12)
    v.dot('#6e2a26', (5, 14)); v.dot('#7fb6cc', (5, 16)); v.dot('#33586e', (5, 17))


def pad(v, dome, rim, salt, wet, extra):
    v.puff(z=-3, depth=0.8)
    v.lay(v.ball(*dome)); v.lay(v.limb(*rim, z=3))
    bump(v, v.solid, 5, 1.0)
    v.light(**LIGHT)
    white = v.was('v')
    finish(v, salt, white, keep=0.8, wet=wet)
    # The dome's dark side is bronze too, with the hall's blue in it: one round from lit to shaded.
    extra(v)


def left(v):
    def more(v):
        cx, cy = 17, 17
        d = np.hypot((v.x - cx) / 14, (v.y - cy) / 12)
        dome = v.solid & (inward(v.solid) > 1) & (d < 0.98)
        # Two engraved rounds about the boss of the dome, and the ribs between them.
        line = dome & (np.abs(d - 0.74) < 0.045); v.tone[line] -= 0.17
        v.tone[np.roll(np.roll(line, 1, 0), 1, 1) & dome & ~line & (v.stuff != 'chain')] += 0.09
        turn = np.degrees(np.arctan2(v.y - cy, v.x - cx)) + 360
        rib = dome & (d > 0.79) & (np.abs(turn % 30 - 15) < 3); v.tone[rib] -= 0.10
        bolts(v, (13, 27), (19, 28), (25, 27), (30, 22), (32, 15), (28, 7))
        chip(v, (13, 20), (23, 19))
    pad(v, (17, 17, 14.5, 12.5, 11), [(22, 3, 2.5), (30, 8, 3), (33, 16, 3), (31, 24, 3), (22, 28, 2.6), (9, 26, 2.4)], 21, ((12, 24, 5), (27, 21, 5), (33, 20, 4)), more)


def right(v):
    def more(v):
        v.seam((10, 9), (16, 14), (18, 20), deep=0.13, lip=0.09); v.seam((9, 17), (13, 19), (17, 19), deep=0.1, lip=0.06)
        bolts(v, (6, 8), (6, 16), (9, 24), (14, 26), (18, 24))
        chip(v, (13, 14))
    pad(v, (12, 15, 8.5, 10.5, 8), [(3, 5, 2), (6, 12, 2.6), (6.5, 20, 2.4), (12, 25, 2.4), (20, 26, 2)], 31, ((14, 18, 4), (7, 20, 4)), more)


if __name__ == '__main__':
    v = views_of('ColossusArt.Rows', ['Torso', 'Head', 'PadL', 'PadR'])
    for n, make in (('Torso', torso), ('Head', head), ('PadL', left), ('PadR', right)):
        make(v[n]); v[n].colours(RAMPS)
    write('ColossusDetail', "The royal colossus's trunk, head and shoulder plates in worn bronze over built iron: same outline and places as ColossusArt's.",
          {n + 'Rows': k for n, k in v.items()})
    if len(sys.argv) > 1: show(list(v.values()), sys.argv[1], 12, 2)
