# The tide serpent: one long round body laid in coils. The old picture drew it as flat bands, teal and navy by turns; here
# the way of each coil is given and its roundness, the scales along it, the big ones down its back and the plates of
# its belly are worked out from how far along and how far round it a pixel lies. The outline and the places stay.
import numpy as np
from grid import *
from stone import *

RAMPS = {
    'scale': ['#07101a', '#0a1d2f', '#0c2c40', '#103f50', '#15555f', '#1b6b6e', '#23817f', '#2c978e', '#37ad9d', '#4ac4ae', '#7adcc4'],
    'belly': ['#17191f', '#2c2a2b', '#494239', '#665a4a', '#83745e', '#9f8e74', '#baa88b', '#d2c2a5', '#e6d9c0', '#f8eedc'],
    'fin':   ['#060b13', '#0a1a2b', '#0e2b42', '#164159', '#21596e', '#32747f', '#4c8f92'],
    'bone':  ['#1c1a1b', '#3e372f', '#665947', '#8c7b61', '#b09d7e', '#d0bfa0'],
    'mouth': ['#0c0a10', '#251820', '#43262e', '#66383c'],
}
WAY = np.array((-0.46, -0.78, 0.62)); WAY /= np.linalg.norm(WAY)
UP = np.array((0, -0.74, 0.67))     # which way is up off the floor, as it is seen


def spline(points, closed, step=0.25):
    p = np.array(points, float); n = len(p); out = []
    for i in range(n if closed else n - 1):
        a, b, c, d = (p[(i + k) % n] for k in (-1, 0, 1, 2)) if closed else (p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, n - 1)])
        m = max(2, int(np.hypot(*(c - b)[:2]) / step))
        for t in np.arange(m) / m:
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out)


def tube(v, points, closed=True):
    # points: (x, y, half width). For every pixel: how far along, how far across (-1 to 1), and the middle beside it.
    s = spline(points, closed)
    d = np.hypot(v.x[..., None] - s[:, 0], v.y[..., None] - s[:, 1]) / s[:, 2]
    i = d.argmin(-1); far = d.min(-1)
    t = np.gradient(s[:, :2], axis=0); t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-6)
    run = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(s[:, :2], axis=0).T))])
    ox, oy = (v.x - s[i, 0]) / s[i, 2], (v.y - s[i, 1]) / s[i, 2]
    high = np.sqrt(np.clip(1 - far ** 2, 0, 1))
    n = np.stack([ox, oy, high], -1); n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-6)
    return dict(far=far, run=run[i], n=n, high=high, mid=s[i, 1], r=s[i, 2], across=ox * -t[i, 1] + oy * t[i, 0], turn=t[i], length=run[-1])


def lit(t):
    return 0.13 + 0.62 * np.clip((t['n'] * WAY).sum(-1), 0, 1)


def scales(t, where, tone, big, small):
    # Down the middle of its back big scales one over the next, on its sides small ones in rows, set off by half: each dark
    # where it goes under the one before it and worn light at its free edge.
    up = (t['n'] * UP).sum(-1)
    side = np.arccos(np.clip(up, -1, 1)) * t['r']      # pixels round from the ridge
    back = where & (side < 1.7)
    flank = where & ~back & (up > -0.02)
    at = t['run'] % 5
    tone[back] += (np.where(at < 1, -big, np.where(at < 2, big, np.where(at < 3, big * 0.5, 0))) + 0.02)[back]
    row = np.floor((side - 1.7) / 1.9).astype(int)
    k = (t['run'] + (row % 2) * 2) % 4
    tone[flank] += (np.where(k < 1, -small, np.where(k < 2, small * 0.7, 0)))[flank]
    # Between the ridge and the flank a line of shade.
    tone[where & (side >= 1.7) & (side < 2.6)] -= 0.035
    return up


def coil(v, rings, neck):
    tone = np.full((v.h, v.w), 0.02); stuff = np.full((v.h, v.w), 'scale', dtype=object)
    top = np.full((v.h, v.w), -1e9); on = np.full((v.h, v.w), -1)
    ts = [tube(v, *r) for r in rings]
    for i, t in enumerate(ts):
        m = (t['far'] <= 1.0) & (t['mid'] > top)
        top[m] = t['mid'][m]; on[m] = i
    for i, t in enumerate(ts):
        m = on == i
        one = lit(t) * 0.88
        # Bounced off the wet floor, a little; the far side of the coil is further from the eye.
        up = scales(t, m, one, 0.17 if t['r'].max() > 3.8 else 0.12, 0.095 if t['r'].max() > 3.8 else 0.06)
        one += 0.03 * np.clip(-up, 0, 1)
        one -= 0.06 * np.clip((46 - t['mid']) / 14, 0, 1)
        under = m & (up < np.where(t['mid'] > 49, -0.02, -0.2)) & (t['mid'] > 46.5)
        plate = t['run'] % 3 < 1
        one[under] = (0.3 + 0.42 * t['high'] + np.where(plate, -0.15, 0.05) - 0.1 * np.abs(t['n'][..., 0]))[under]
        stuff[under] = 'belly'
        tone[m] = one[m]
        # What lies over it throws a shade on it, and where it goes under it is dark.
        for j, o in enumerate(ts):
            if j == i: continue
            near = m & (o['mid'] > t['mid']) & (o['far'] > 1) & (o['far'] < 1.55)
            tone[near] -= 0.2 * (1.55 - o['far'][near]) / 0.55
            near = m & (o['mid'] < t['mid']) & (o['far'] < 1) & (t['far'] > 0.86)
            tone[near] -= 0.1
    hole = on < 0
    return tone, stuff, hole, ts


def make(v, salt, rings, neck, belly, head):
    v.puff(); v.light()
    tone, stuff, hole, ts = coil(v, rings, neck)
    # The neck rises out of the middle of them, its belly to the front.
    t = tube(v, neck, False)
    body = v.parts('NC') & (t['far'] <= 1.0) & (v.y < neck[-1][1] + 1)
    # Its end goes down behind the coil in front.
    body &= ~((ts[0]['far'] <= 1.02) & (t['run'] > t['length'] - 9) & (ts[0]['mid'] > t['mid'] + 0.5))
    one = lit(t); a = t['across']
    if belly:
        c, w = belly
        pale = np.abs(a - c) < w
        plate = t['run'] % 3 < 1
        edge = np.abs(a - c) > w - 0.24
        scales(t, body & ~pale, one, 0.0, 0.08)
        one = np.where(pale, 0.29 + 1.22 * np.clip(one - 0.1, 0, 1) + np.where(plate, -0.13, 0.05) - 0.1 * edge, one)
    else:
        pale = np.zeros_like(body)
        side = np.arcsin(np.clip(a, -1, 1)) * t['r']; at = t['run'] % 4
        row = np.floor(np.abs(side) / 1.6).astype(int); k = (t['run'] + row % 2 * 1.5) % 3
        one += np.where(np.abs(side) < 1.2, np.where(at < 1, -0.1, np.where(at < 2, 0.1, 0.02)), np.where(k < 1, -0.06, np.where(k < 2, 0.03, 0)))
    # Down among the coils it is in their shade, and it shades them.
    one -= 0.3 * np.clip((t['run'] - t['length'] + 9) / 9, 0, 1)
    shade = ~body & (t['far'] > 1) & (t['far'] < 1.5) & (v.y > neck[1][1])
    tone[shade] -= 0.16
    tone[body] = one[body]; stuff[body] = np.where(pale, 'belly', 'scale')[body]
    hole &= ~body
    tone[hole] = 0.03 + 0.09 * np.clip(blur((~hole & v.solid).astype(float), v.solid, 2) - 0.45, 0, 1)[hole]
    for s in ('scale', 'belly'): v.be(s, stuff == s)
    v.tone = np.clip(tone, 0.02, 0.98)
    head(v)
    # The head is what is looked at: its lit scales are the brightest of all of it.
    lead = v.parts('HE') & (v.stuff == 'scale') & (v.tone > 0.3)
    v.tone[lead] = np.minimum(v.tone * 1.16 + 0.05, 0.98)[lead]
    rim, _ = side_of(v)
    r = rim & ~v.parts('HE')
    v.tone[r] = np.minimum(v.tone, 0.05)[r]; v.be('scale', r)


def skull(v, box, light, frill, bone, eyes, brow, more=None):
    # The head: plates of scale over the eyes and down the snout (the old light, drawn tighter), the frill's web between
    # its spines, horn at their roots.
    l = light_of(v); on = v.parts('HE')
    face = on & np.logical_or.reduce([v.oval(*b) for b in box])
    g = v.was('giklnops') | v.was('ceb')
    v.be('scale', face); v.tone[face] = (np.clip((l - 0.06) / 0.6, 0, 1) * 0.86 + 0.06)[face]
    web = on & ~face
    v.be('fin', web)
    x, y = light
    far = np.hypot(v.x - x, v.y - y)
    old = np.clip((l - 0.02) / 0.32, 0, 1)
    v.tone[web] = (0.05 + 0.75 * old + 0.2 * np.clip(1 - far / 14, 0, 1) * (l > 0.03))[web]
    tan = on & v.was('hkmqtvwx'); v.be('bone', tan & ~face); v.tone[tan & ~face] = (np.clip((l - 0.2) / 0.6, 0, 1) * 0.8 + 0.15)[tan & ~face]
    jaw = tan & face; v.be('belly', jaw); v.tone[jaw] = (np.clip(l, 0, 1) * 0.95)[jaw]
    # The spines of the frill: pale at the root, thin and dark at the tip, against the web between.
    for spine in frill:
        p = v.path(*spine); n = len(p)
        for i, (a, b) in enumerate(p):
            if 0 <= a < v.w and 0 <= b < v.h and web[b, a]: v.stuff[b, a] = 'fin'; v.tone[b, a] = 0.9 - 0.62 * i / max(1, n - 1)
    for p in bone: v.stuff[p[1], p[0]] = 'bone'; v.tone[p[1], p[0]] = 0.7
    for a, b in brow: v.stuff[b, a] = 'scale'; v.tone[b, a] = 0.08
    for a, b in eyes: v.dot('#a8f0ff', (a, b))
    if more: more(v)


def face(v, x0, y0, rows):
    # The scales of the face, each by hand: 0 to A in their ramp, dark to light.
    for j, row in enumerate(rows):
        for i, c in enumerate(row):
            if c != '.' and v.solid[y0 + j, x0 + i]: v.stuff[y0 + j, x0 + i] = 'scale'; v.tone[y0 + j, x0 + i] = (int(c, 16) + 0.5) / 11


def front(v):
    def more(v):
        # A wedge of a snout: a lit ridge down its middle, a nostril to each side, the lip under it.
        for y, k in ((17, 0.62), (18, 0.74), (19, 0.8), (20, 0.8), (21, 0.72)): v.tone[y, 31:33] = k
        for x, y, k in ((29, 19, .36), (34, 19, .3), (29, 20, .5), (30, 20, .6), (33, 20, .5), (34, 20, .4), (30, 21, .5), (33, 21, .42), (30, 22, .18), (33, 22, .14), (31, 22, .56), (32, 22, .5)): v.tone[y, x] = k
        for x in range(29, 35): v.tone[23, x] = 0.1
    def head(v):
        skull(v, [(32, 20, 4.6, 5.4)], (32, 18), [((29, 16), (22, 11)), ((28, 17), (21, 14)), ((28, 18), (22, 18)), ((28, 19), (23, 21)), ((36, 16), (42, 11)), ((37, 17), (44, 14)), ((37, 18), (43, 18)), ((37, 19), (42, 21))],
              [], [(28, 19), (35, 19)], [(28, 18), (29, 18), (35, 18), (34, 18)], more)
    make(v, 3, [([(7, 47, 4.6), (11, 41.5, 4), (19, 38.3, 3.6), (32, 37.4, 3.4), (45, 38.3, 3.6), (53, 41.5, 4), (57, 47, 4.6), (54, 53, 4.6), (44, 56.6, 4.7), (32, 57.4, 4.7), (20, 56.6, 4.7), (10, 53, 4.6)],),
                ([(17, 46, 3), (22, 42.4, 2.7), (32, 41.6, 2.6), (43, 42.4, 2.7), (48.5, 46, 3), (44, 49.6, 3.1), (32, 50.6, 3.1), (21, 49.6, 3.1)],)],
         [(34, 24, 4.6), (34.6, 30, 4.8), (33, 37, 5), (32, 45, 5), (34.4, 50.6, 4), (39.6, 55, 3)], (0.14, 0.66), head)


def front_side(v):
    def more(v):
        face(v, 30, 17, ['.6785...', '5678217.', '467.....', '4578665.', '3357726.', '34456665', '22111233'])
        v.tone[19, 33] = 0.3; v.tone[19, 35] = 0.12
    def head(v):
        skull(v, [(34, 20, 4.8, 5.2)], (32, 18), [((29, 16), (22, 14)), ((28, 18), (22, 18)), ((28, 20), (22, 22)), ((29, 15), (27, 11)), ((34, 15), (38, 8)), ((35, 15), (40, 11))],
              [], [(34, 19)], [], more)
    make(v, 5, [([(9, 47, 4.6), (12, 39.5, 4.2), (19, 34.6, 3.8), (29, 33, 3.6), (41, 33, 3.6), (50, 36.6, 4), (54.4, 43, 4.4), (52.4, 50, 4.6), (44, 55, 4.7), (32, 57.6, 4.7), (20, 56.6, 4.7), (11.6, 53, 4.6)],),
                ([(17, 47, 3), (20, 41.6, 2.8), (28, 38.6, 2.6), (39, 36.6, 2.7), (45.6, 39.6, 3), (45, 45.4, 3.1), (38, 49.6, 3.1), (28, 51.2, 3.1), (20, 50.6, 3.1)],)],
         [(31.6, 25, 4.2), (32.4, 30, 4.2), (34.6, 37, 4.6), (37, 44, 4.6), (40, 48.6, 3.8), (47, 52, 3)], (0.05, 0.74), head)


def side(v):
    def more(v):
        face(v, 30, 14, ['..5782.....', '..67899....', '..5641.21..', '.4554463231', '34444556775', '33443344515', '22333333443'])
    def head(v):
        skull(v, [(35.5, 18, 6.2, 5)], (30, 17), [((30, 15), (23, 14)), ((29, 17), (24, 17)), ((29, 19), (23, 20)), ((30, 14), (27, 12)), ((32, 13), (33, 5))],
              [], [(36, 16)], [], more)
    make(v, 7, [([(13.6, 45, 4.7), (15.6, 37, 4.3), (21, 32, 4), (29, 29.4, 3.7), (39, 30.6, 3.8), (47, 34, 4.2), (50.4, 41, 4.5), (47.6, 49.6, 4.6), (41, 55, 4.7), (32, 57.4, 4.7), (22.6, 56, 4.7), (16.4, 51.6, 4.7)],),
                ([(21.6, 45, 3), (23.6, 39.4, 2.8), (30, 36.6, 2.6), (37.4, 38, 2.7), (40.6, 43, 2.9), (37.6, 48.4, 3), (31, 50.4, 3.1), (24.6, 49.4, 3.1)],)],
         [(29, 21, 4), (27.2, 25.6, 3.8), (30.6, 30, 3.9), (36.4, 34.4, 4.2), (41, 39, 4.2), (43.6, 43.6, 3.7), (45.6, 48.6, 3.2)], (-0.1, 0.62), head)


def back_side(v):
    def more(v):
        face(v, 35, 15, ['67884...', '56765675', '5565456.', '4444415.', '3332233.'])
    def head(v):
        skull(v, [(37, 17.6, 6.6, 4.8)], (31, 16), [((31, 13), (29, 5)), ((30, 13), (27, 10)), ((30, 16), (26, 16)), ((29, 18), (24, 18))],
              [], [(38, 14)], [(37, 14), (39, 14)], more)
    make(v, 9, [([(13.4, 45, 5.6), (15.6, 37, 5), (21, 32.4, 4.4), (30, 30, 3.8), (40, 31, 3.8), (47.6, 35, 4.2), (51.8, 42, 4.5), (49, 50, 4.6), (42, 55.4, 4.8), (32, 57.4, 4.8), (22, 55.8, 5), (15.4, 51.4, 5.4)],),
                ([(23.4, 44, 3), (26, 39.6, 2.8), (32, 37.4, 2.6), (38.6, 38.6, 2.7), (42.4, 43.4, 2.9), (39.6, 48, 3), (33, 49.6, 3.1), (26.6, 48.4, 3.1)],)],
         [(29.6, 18.6, 3.8), (26.4, 23, 3.9), (28.4, 28.6, 3.9), (34.4, 30.6, 3.4), (40.4, 32.4, 3.2), (46, 34.8, 3)], (-0.42, 0.42), head)


def back(v):
    def more(v):
        for y in (15, 18): v.add(-0.12, (31, y), (32, y)); v.add(0.1, (31, y + 1), (32, y + 1))
    def head(v):
        skull(v, [(31.6, 16, 4.4, 5)], (31.6, 15), [((28, 13), (20, 8)), ((27, 14), (20, 11)), ((27, 15), (20, 14)), ((27, 16), (21, 18)), ((35, 13), (42, 8)), ((36, 14), (43, 11)), ((36, 15), (43, 14)), ((36, 16), (42, 17))],
              [], [], [], more)
    make(v, 11, [([(6.8, 44, 4.7), (10.6, 37, 4.3), (19, 32.6, 3.9), (31.4, 31, 3.7), (44, 32.6, 3.9), (52.6, 37, 4.3), (56.2, 44, 4.7), (53, 51, 4.8), (44, 55.6, 5), (31.4, 57.2, 5), (19, 55.6, 5), (10, 51, 4.8)],),
                 ([(15, 42, 3.5), (19.6, 37, 3.1), (31, 35, 2.9), (42.4, 37, 3.1), (46.6, 42, 3.5), (42, 46.4, 3.6), (31, 48, 3.7), (20, 46.4, 3.6)],)],
         [(31, 18, 4.4), (30.4, 24, 4.6), (30.4, 30, 4.4), (31.4, 36, 3.4), (33, 40, 2)], None, head)


DRAW = dict(Front=front, FrontSide=front_side, Side=side, BackSide=back_side, Back=back)

if __name__ == '__main__':
    views = views_of('SerpentArt.Rows', DRAW)
    for n, draw in DRAW.items(): draw(views[n]); views[n].colours(RAMPS, lone=False)
    if len(sys.argv) > 1: show(list(views.values()), sys.argv[1], 10)
    write('SerpentDetail', "The tide serpent's five views with its coils round and scaled, its belly in plates, its frill webbed: same outline and places as SerpentArt's.", {n + 'Rows': v for n, v in views.items()})
