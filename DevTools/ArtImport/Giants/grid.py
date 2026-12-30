# Reading and writing for the four giants (lava titan, vein eater, tide serpent, royal colossus): their rows live in their own
# classes, and the new rows go into a class of their own (<Class>Detail.cs), so that no static field of one file waits for another's.
# The light and the forms are ../Detail/relief.py's. Nothing of this runs in the game.
#   python3 DevTools/ArtImport/Giants/<boss>.py            writes the new rows
#   python3 DevTools/ArtImport/Giants/grid.py <Class> out.png    the old views, large, with rulers
import os, re, sys
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Detail'))
from relief import ART, LETTERS, View, fewer, lum, noise, smooth_noise, rgb, blur

FOUR = ((-1, 0), (1, 0), (0, -1), (0, 1))


def read(name):
    # Every table of rows in a file by its field's name, and the palettes by theirs.
    text = open(os.path.join(ART, name + '.cs'), encoding='utf-8').read()
    pals = {}
    for field, body in re.findall(r'Dictionary<char, Rgba> (\w+) = new Dictionary<char, Rgba>\s*\{(.*?)\n        \};', text, re.S):
        pals[field] = {m[0]: tuple(map(int, m[1:])) for m in re.findall(r"\['(.)'\] = new Rgba\((\d+), (\d+), (\d+)\)", body)}
    rows = {}
    for field, body in re.findall(r'string\[\] (\w+) =(?: new\[\])?\s*\{(.*?)\}', text, re.S):
        rows[field] = re.findall(r'"([^"]*)"', body)
    return pals, rows


def write(cls, what, views, most=88):
    # views: field name -> View with .out set.
    colours = fewer(list(views.values()), min(most, len(LETTERS)))
    letter = {c: LETTERS[i] for i, c in enumerate(colours)}
    out = ['using System.Collections.Generic;', '', 'namespace Game.Client', '{', f'    // {what}',
           f'    // Baked by DevTools/ArtImport/Giants; do not edit by hand.', f'    static class {cls}', '    {',
           '        public static readonly Dictionary<char, Rgba> Palette = new Dictionary<char, Rgba>', '        {']
    out += [f"            ['{letter[c]}'] = new Rgba({c[0]}, {c[1]}, {c[2]})," for c in colours] + ['        };']
    for field, v in views.items():
        out += ['', f'        public static readonly string[] {field} =', '        {']
        for y in range(v.h):
            out.append('            "' + ''.join(letter[tuple(int(k) for k in v.out[y, x])] if v.solid[y, x] else '.' for x in range(v.w)) + '",')
        out += ['        };']
    out += ['    }', '}', '']
    open(os.path.join(ART, cls + '.cs'), 'w', encoding='utf-8').write('\n'.join(out))
    print(cls, len(colours), 'colours')


def side_of(v, where=None):
    # The pixels on the outline (nothing beyond them one way or more), and those open below or to the right: the shaded rim.
    s = v.solid if where is None else where
    p = np.pad(s, 1)
    up, down, left, right = p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]
    return s & ~(up & down & left & right), s & (~down | ~right)


def light_of(v):
    return v.old @ np.array([0.3, 0.59, 0.11]) / 255


def bump(v, where, amount, r=1.4):
    # The old picture's own light and dark as a relief: what it drew bright stands out.
    l = np.where(where, light_of(v), 0)
    b = blur(l, where, r)
    big = np.repeat(np.repeat(b, 4, 0), 4, 1); on = np.repeat(np.repeat(where, 4, 0), 4, 1)
    v.height = np.where(on, v.height + amount * blur(big, on, 3), v.height)


def show(views, path, k=9, cols=3):
    from PIL import Image, ImageDraw
    w, h = max(v.w for v in views), max(v.h for v in views)
    sheet = Image.new('RGB', ((w * k + 24) * cols, (h * k + 16) * ((len(views) + cols - 1) // cols)), (70, 78, 88))
    d = ImageDraw.Draw(sheet)
    for n, v in enumerate(views):
        ox, oy = n % cols * (w * k + 24) + 20, n // cols * (h * k + 16) + 12
        a = np.where(v.solid[..., None], getattr(v, 'out', v.old), np.array([90, 98, 108])).astype(np.uint8)
        sheet.paste(Image.fromarray(a).resize((v.w * k, v.h * k), 0), (ox, oy))
        if hasattr(v, 'out'): continue
        for x in range(0, v.w, 5): d.line((ox + x * k, oy, ox + x * k, oy + v.h * k), fill=(60, 120, 150) if x % 10 else (90, 190, 230)); x % 10 or d.text((ox + x * k, oy - 12), str(x), fill=(255, 255, 255))
        for y in range(0, v.h, 5): d.line((ox, oy + y * k, ox + v.w * k, oy + y * k), fill=(60, 120, 150) if y % 10 else (90, 190, 230)); y % 10 or d.text((ox - 18, oy + y * k), str(y), fill=(255, 255, 255))
    sheet.save(path)


def views_of(cls, names, part='Parts', row='Rows'):
    pals, rows = read(cls)
    pal = next(iter(pals.values()))
    return {n: View(pal, rows[n + row], rows.get(n + part, rows[n + row])) for n in names}


if __name__ == '__main__':
    pals, rows = read(sys.argv[1])
    names = sys.argv[3:] or [n for n in rows if n.endswith('Rows')]
    show([View(next(iter(pals.values())), rows[n], rows[n]) for n in names], sys.argv[2])
