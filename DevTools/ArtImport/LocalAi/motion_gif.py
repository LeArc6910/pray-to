# Two motions side by side in one GIF, the old one left and the new one right, so they stay in step (Docs/MotionVideo.md).
# Each motion is a text file of "<frame.png> <seconds>" lines, paths relative to the text file; <x> <y> move the new
# frames onto the old ones' canvas (wan_key.py's corner with its signs turned).
#   python -I motion_gif.py <old.txt> <new.txt> <out.gif> [<x> <y> [<slow> [<scale>]]]
import os, sys
from PIL import Image

FLOOR, GAP = (58, 38, 38), 2


def read(path, size=None, at=(0, 0)):
    out = []
    for line in open(path, encoding="utf-8"):
        if line.strip():
            name, sec = line.rsplit(None, 1)
            im = Image.open(os.path.join(os.path.dirname(path), name)).convert("RGBA")
            page = Image.new("RGBA", size or im.size)
            page.paste(im, at)
            out.append((page, float(sec)))
    return out


def shown(motion, t):
    for im, sec in motion:
        if t < sec:
            return im
        t -= sec
    return motion[-1][0]


if __name__ == "__main__":
    arg = sys.argv[4:]
    at, slow, scale = (tuple(int(v) for v in arg[:2]) if len(arg) > 1 else (0, 0)), float(arg[2]) if len(arg) > 2 else 1, int(arg[3]) if len(arg) > 3 else 3
    old = read(sys.argv[1])
    # Room for both, so a weapon the new frames raise higher is not cut off.
    (ow, oh), (nw, nh) = old[0][0].size, read(sys.argv[2])[0][0].size
    left, top = max(0, -at[0]), max(0, -at[1])
    w, h = left + max(ow, at[0] + nw), top + max(oh, at[1] + nh)
    old = read(sys.argv[1], (w, h), (left, top))
    new = read(sys.argv[2], (w, h), (left + at[0], top + at[1]))
    total = max(sum(s for _, s in m) for m in (old, new))
    marks = {0.0}
    for m in (old, new):
        t = 0
        for _, s in m:
            t += s
            marks.add(round(t, 4))
    times = []
    for t in sorted(t for t in marks if t < total - 1e-6):
        # A GIF shows no frame for less than two hundredths of a second.
        if not times or (t - times[-1]) * slow >= 0.02:
            times.append(t)
    frames, last, spent = [], [], 0
    for i, t in enumerate(times):
        page = Image.new("RGBA", (w * 2 + GAP, h), (20, 14, 14, 255))
        for k, m in enumerate((old, new)):
            half = Image.new("RGBA", (w, h), FLOOR + (255,))
            half.alpha_composite(shown(m, t + 1e-4))
            page.paste(half, (k * (w + GAP), 0))
        frames.append(page.convert("RGB").resize((page.width * scale, h * scale), Image.NEAREST))
        end = round((times[i + 1] if i + 1 < len(times) else total) * slow * 100)
        last.append(max(2, end - spent) * 10)
        spent = end
    # One palette for all, or the colours flicker.
    sheet = Image.new("RGB", (frames[0].width // scale, h * len(frames)))
    for i, f in enumerate(frames):
        sheet.paste(f.resize((sheet.width, h), Image.NEAREST), (0, i * h))
    pal = sheet.quantize(128, dither=Image.Dither.NONE)
    out = [f.quantize(palette=pal, dither=Image.Dither.NONE) for f in frames]
    out[0].save(sys.argv[3], save_all=True, append_images=out[1:], duration=last, loop=0, disposal=1)
    print(sys.argv[3], len(out), "frames", [round(sum(s for _, s in m), 3) for m in (old, new)], "seconds")
