#!/usr/bin/env python3
# LookPage가 뽑은 두 폴더(지금 판, 새 판)를 비교 페이지의 파일로 묶는다(Docs/BossLook.md).
#   python3 -I pack.py <지금 폴더> <새 판 폴더> <나갈 폴더>
# side_now/new.png, eight_now/new.webp·states_now/new.webp(가로 네 칸씩 이은 한 장), <모션>.webp(위 지금, 아래 새 판), sizes.json
import json, os, sys
from concurrent.futures import ProcessPoolExecutor
from PIL import Image, ImageChops

GROUND = (0x5a, 0x5f, 0x66)
COLUMNS, MARGIN, STEP_MS = 4, 5, 80


def pictures(folder):
    names = sorted(n for n in os.listdir(folder) if n.endswith('.png')) if os.path.isdir(folder) else []
    return [os.path.join(folder, n) for n in names]


def bounds(boxes):
    boxes = [b for b in boxes if b]
    return (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))


def flat(picture, box):
    cut = Image.new('RGBA', (box[2] - box[0] + 2 * MARGIN, box[3] - box[1] + 2 * MARGIN), GROUND + (255,))
    part = picture.crop(box)
    cut.alpha_composite(part, (MARGIN, MARGIN))
    return cut.convert('RGB')


def grid(now, new, out, key):
    a, b = [Image.open(p).convert('RGBA') for p in now], [Image.open(p).convert('RGBA') for p in new]
    if len(a) != len(b) or not a:
        raise SystemExit(f'{key}: 지금 판 {len(a)}장, 새 판 {len(b)}장')
    # 칸마다 두 판을 함께 감싸는 자리로 자르고, 칸 크기는 가장 큰 것에 맞춘다
    boxes = [bounds([x.getchannel('A').getbbox(), y.getchannel('A').getbbox()]) for x, y in zip(a, b)]
    w = max(c[2] - c[0] for c in boxes) + 2 * MARGIN
    h = max(c[3] - c[1] for c in boxes) + 2 * MARGIN
    rows = (len(a) + COLUMNS - 1) // COLUMNS if key != 'side' else 1
    columns = COLUMNS if key != 'side' else 1
    for name, pics in (('now', a), ('new', b)):
        sheet = Image.new('RGB', (w * columns, h * rows), GROUND)
        for i, (p, c) in enumerate(zip(pics, boxes)):
            cut = flat(p, c)
            sheet.paste(cut, (i % columns * w + (w - cut.width) // 2, i // columns * h + h - cut.height))
        if key == 'side':
            sheet.save(os.path.join(out, f'side_{name}.png'))
        else:
            sheet.save(os.path.join(out, f'{key}_{name}.webp'), lossless=True)
    return [w, h, len(a)]


def clip(job):
    now, new, out, name = job
    a, b = pictures(now), pictures(new)
    if len(a) != len(b):
        raise SystemExit(f'{name}: 지금 판 {len(a)}장, 새 판 {len(b)}장')
    a, b = [Image.open(p).convert('RGBA') for p in a], [Image.open(p).convert('RGBA') for p in b]
    box = bounds([p.getchannel('A').getbbox() for p in a + b])
    frames = []
    for x, y in zip(a, b):
        top, low = flat(x, box), flat(y, box)
        pair = Image.new('RGB', (top.width, top.height * 2 + 6), (20, 22, 28))
        pair.paste(top, (0, 0))
        pair.paste(low, (0, top.height + 6))
        frames.append(pair)
    path = os.path.join(out, name + '.webp')
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=STEP_MS, loop=0, lossless=True, quality=60, method=2)
    return name, len(frames), os.path.getsize(path) // 1024


def main():
    now, new, out = sys.argv[1:4]
    os.makedirs(out, exist_ok=True)
    sizes = {k: grid(pictures(os.path.join(now, k)), pictures(os.path.join(new, k)), out, k) for k in ('side', 'eight', 'states') if os.path.isdir(os.path.join(new, k))}
    json.dump(sizes, open(os.path.join(out, 'sizes.json'), 'w'))
    print(sizes)
    clips = os.path.join(new, 'clips')
    jobs = [(os.path.join(now, 'clips', n), os.path.join(clips, n), out, n) for n in sorted(os.listdir(clips))] if os.path.isdir(clips) else []
    with ProcessPoolExecutor() as pool:
        for row in pool.map(clip, jobs):
            print(*row)


if __name__ == '__main__':
    main()
