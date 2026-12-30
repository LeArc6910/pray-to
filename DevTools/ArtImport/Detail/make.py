# The detailed pictures of the dungeon bosses drawn from pictures (relief.py says how).
#   python3 -I make.py [<boss> ...] [--look <folder>]   (all of them by default; --look only saves pictures to see)
import importlib.util, os, sys

here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
import relief

args = sys.argv[1:]
look = None
if '--look' in args:
    i = args.index('--look'); look = args[i + 1]; del args[i:i + 2]
for name in args or sorted(f[:-3] for f in os.listdir(here) if f.endswith('.py') and f not in ('make.py', 'relief.py')):
    spec = importlib.util.spec_from_file_location(name, os.path.join(here, name + '.py'))
    boss = importlib.util.module_from_spec(spec); spec.loader.exec_module(boss)
    pal, (side, side_parts, back, back_parts) = relief.load(boss.CLASS)
    views = [relief.View(pal, side, side_parts), relief.View(pal, back, back_parts)]
    boss.side(views[0]); boss.back(views[1])
    if look:
        from PIL import Image
        black = min(pal.values(), key=relief.lum)
        ims = []
        for v in views:
            relief.fewer(views, 72)
            for now in (False, True):
                im = Image.new('RGB', (v.w + 4, v.h + 4), (90, 95, 102))
                solid = v.solid if now else v.letters != '.'
                for y in range(-1, v.h + 1):
                    for x in range(-1, v.w + 1):
                        if 0 <= x < v.w and 0 <= y < v.h and solid[y, x]:
                            im.putpixel((x + 2, y + 2), tuple(int(k) for k in (v.out if now else v.old)[y, x]))
                        elif any(0 <= a < v.w and 0 <= b < v.h and solid[b, a] for a, b in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1))):
                            im.putpixel((x + 2, y + 2), black)
                ims.append(im)
        sheet = Image.new('RGB', (sum(i.width for i in ims[:2]), ims[0].height * 2))
        for i, im in enumerate(ims): sheet.paste(im, (i % 2 * im.width, i // 2 * im.height))
        k = 10
        sheet.resize((sheet.width * k, sheet.height * k), 0).save(os.path.join(look, f'look_{name}.png'))
        continue
    colours = relief.write(boss.CLASS, boss.WHAT, views)
    print(name, len(colours), 'colours')
