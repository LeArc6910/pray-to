# What the giants' stuffs share: rock broken along planes, cracks, chips, lava with a cooled rim.
import numpy as np
from grid import FOUR, blur, noise, smooth_noise, side_of


def planes(v, where, size, amount, salt, tall=1.2):
    # Rock breaks along planes: cells of one tone each, the edge between two worn light above and sunk dark below.
    gy, gx = np.mgrid[-1:int(v.h * tall) // size + 3, -1:v.w // size + 3]
    px, py = (gx + noise(gx + 9, gy + 9, salt)) * size, (gy + noise(gx + 9, gy + 9, salt + 1)) * size
    d = np.hypot(v.x[..., None, None] - px, v.y[..., None, None] * tall - py).reshape(v.h, v.w, -1)
    cell = d.argmin(-1)
    v.tone[where] += ((noise(cell, cell * 0 + 5, salt + 2) - 0.5) * 2 * amount)[where]
    lower = where & (cell != np.roll(cell, -1, 0)); right = where & (cell != np.roll(cell, -1, 1))
    v.tone[lower] -= amount * 0.8; v.tone[np.roll(lower, 1, 0) & where & ~lower] += amount * 0.6
    v.tone[right & ~lower] -= amount * 0.4
    return lower | right


def crack(v, *points, deep=0.24, lip=0.13):
    p = v.path(*points)
    v.add(-deep, *p); v.add(lip, *[(x + 1, y) for x, y in p[::2] if (x + 1, y) not in p])


def chip(v, *points):
    for x, y in points: v.add(0.16, (x, y)); v.add(0.07, (x + 1, y)); v.add(-0.14, (x + 1, y + 1), (x, y + 1))


def inward(where):
    # How many pixels in from its edge each pixel lies (1 at the edge).
    d, m = np.zeros(where.shape), where.copy()
    while m.any():
        d += m
        p = np.pad(m, 1); m = m & p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]
    return d


def beside(m):
    p = np.pad(m, 1)
    return (p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]) & ~m


def soften(t, low, high, under=0.4, over=0.4):
    # Squeezes what is darker than low and lighter than high.
    t = np.maximum(t, 0)
    return np.where(t < low, low - (low - t) * under, np.where(t > high, high + (t - high) * over, t))
