# Video frames (wan_frames.py's game pixels) -> a boss's frames for the comparison film, checked and laid side by side
# with the drawn ones (LOCAL_TASKS.md, Docs/BossMotion.md). Unlike wan_bake.py nothing here goes into the game: the film
# tool reads the PNGs (DevTools/ArtPreview/PatternStage --clip ... --frames <folder>).
#   python -I wan_put.py <motions.json> <motion id> <try no> <px dir> [<px dir> ...] [--top n] [--strike n] [--loop n]
# <px dir>s are one try's clips in order, joined; the first frame of each after the first is dropped (it is the last of
# the one before). --top is the last frame the weapon is held up, --strike the one it lands on (a motion with a blow).
# A motion the game holds by going round its last frames has "loop" in motions.json, the first of them; --loop is the
# clip's frame that begins the round, whose last frame is that one again and is left out.
# Writes beside motions.json:
#   tries/<motion>/<no>/<Way>/<Pose>_<nn>.png   the frames the game would show, on the game's own canvas
#   tries/<motion>/<no>/sheet.png               drawn above, video below, frame by frame
#   tries/<motion>/<no>/side.gif, slow.gif      drawn left, video right, at the game's own speed and three times as slow
#   tries/<motion>/<no>/check.json              the numbers below and whether each is within its bound
# and prints what is out of bounds. The eye's part of the check is in LOCAL_TASKS.md.
import glob, json, os, sys
import numpy as np
from PIL import Image, ImageDraw


def load(path):
    return np.asarray(Image.open(path).convert("RGBA"))


def crop(a, corner, w, h):
    """The game's canvas out of a clip frame; corner is where wan_key.py said the game frame's corner landed."""
    out = np.zeros((h, w, 4), np.uint8)
    x, y = corner
    part = a[max(0, y):y + h, max(0, x):x + w]
    out[max(0, -y):max(0, -y) + part.shape[0], max(0, -x):max(0, -x) + part.shape[1]] = part
    lost = int((a[..., 3] > 0).sum() - (part[..., 3] > 0).sum())
    return out, lost


def rounds(n, begin, parts, loop):
    """The clip's frame for each game frame of a held motion: the way there over the start to begin, then the round."""
    (pose, count, _), = parts
    way = [round(begin * k / loop) for k in range(loop)]
    turn = count - loop
    return [(pose, way + [round(begin + (n - 1 - begin) * k / turn) for k in range(turn)])]


def pick(n, top, strike, parts):
    """The clip's frame for each game frame: a wind-up (strike null) over the start to top, a blow over top to strike and
    on to the end. One after another without a blow, the parts share the whole clip by their numbers of frames."""
    if all(hit is None for _, _, hit in parts):
        total, at, out = sum(c for _, c, _ in parts), 0, []
        for pose, count, _ in parts:
            out.append((pose, [round((n - 1) * (at + k) / max(1, total - 1)) for k in range(count)]))
            at += count
        return out
    out = []
    for pose, count, hit in parts:
        if hit is None:
            out.append((pose, [round(top * k / max(1, count - 1)) for k in range(count)]))
            continue
        idx = [round(top + (strike - top) * (k + 1) / (hit + 1)) for k in range(hit)] + [strike]
        after = count - hit - 1
        out.append((pose, idx + [round(strike + (n - 1 - strike) * (k + 1) / after) for k in range(after)]))
    return out


def solid(a):
    return a[..., 3] == 255


def steel(a, colours):
    """Where the blade is: a body has none of its colours but a glint."""
    m = np.zeros(a.shape[:2], bool)
    for c in colours:
        m |= solid(a) & (a[..., :3] == c).all(-1)
    return m


def pieces(m, least):
    """The mask's pieces of at least so many pixels, a gap of one closed (a hand over the blade)."""
    m = m.copy()
    grown = m.copy()
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            grown |= np.roll(np.roll(m, dy, 0), dx, 1)
    left, out = grown.copy(), []
    while left.any():
        stack, seen = [tuple(np.argwhere(left)[0])], []
        left[stack[0]] = False
        while stack:
            y, x = stack.pop()
            seen.append((y, x))
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    q = (y + dy, x + dx)
                    if 0 <= q[0] < m.shape[0] and 0 <= q[1] < m.shape[1] and left[q]:
                        left[q] = False
                        stack.append(q)
        own = [p for p in seen if m[p]]
        if len(own) >= least:
            ys, xs = zip(*own)
            out.append((len(own), float(np.hypot(max(ys) - min(ys), max(xs) - min(xs)))))
    return sorted(out, reverse=True)


def alike(a, b):
    """How much of two frames' outlines is the same (1 all of it), the better of a pixel's shift either way."""
    best = 0
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            c = np.roll(np.roll(solid(b), dy, 0), dx, 1)
            best = max(best, (solid(a) & c).sum() / max(1, (solid(a) | c).sum()))
    return float(best)


def feet(a, blades):
    """The body's lowest row: a blade and its outline are thinner than a foot."""
    rows = (solid(a) & ~steel(a, blades)).sum(1)
    low = np.nonzero(rows >= 5)[0]
    return int(low[-1]) if len(low) else 0


def check(motion, frames, clip, first, last, blades):
    """name -> (value, bound in words, within it). frames are the game's; clip the whole try's, for what is between them."""
    out = {}
    area = [int((solid(a) & ~steel(a, blades)).sum()) for a in clip]
    middle = float(np.median(area))
    worst = max(max(area) / middle, middle / max(1, min(area)))
    out["몸 크기 변화"] = (round(worst, 2), f"{motion.get('area', 1.35)} 이하", worst <= motion.get("area", 1.35))
    jumps = [1 - alike(a, b) for a, b in zip(clip, clip[1:])]
    usual = sorted(jumps)[len(jumps) * 3 // 4]
    cut = max(jumps) if jumps else 0
    at = jumps.index(cut) + 1 if jumps else 0
    blow = motion.get("blow", False)
    most = 0.6 if blow else 0.5
    out["한 장 사이 가장 큰 변화"] = (round(cut, 2), f"{most} 이하(영상 {at}번째 장, 평소 {usual:.2f})", cut <= most)
    lengths, doubled, gone = [], [], []
    for i, a in enumerate(clip):
        found = pieces(steel(a, blades), 6)
        long = [p for p in found if p[1] >= 10]
        if len(long) > 1:
            doubled.append(i)
        if not found:
            gone.append(i)
        lengths.append(found[0][1] if found else 0.0)
    out["칼이 둘인 장"] = (len(doubled), f"2장 이하 {doubled[:12]}", len(doubled) <= 2)
    # "all": drawn from first to last. "end"/"start": by the end or at the start. "any": in the scabbard for some of it.
    sword = motion.get("sword", "any")
    if sword == "all":
        out["칼이 사라진 장"] = (len(gone), f"1장 이하 {gone[:12]}", len(gone) <= 1)
        shown = [v for v in lengths if v > 0]
        spread = max(shown) - np.median(shown) if shown else 0
        out["칼 길이 늘어남"] = (round(float(spread), 1), "9점 이하", spread <= 9)
    if motion.get("ground", True):
        lows = [feet(a, blades) for a in clip]
        sink = max(lows) - min(lows)
        # The drawn first and last poses may themselves stand apart (sitting to standing): no clip between them can do better.
        own = abs(feet(first, blades) - feet(last, blades)) if last is not None else 0
        most = max(motion.get("lift", 4), own + 2 if own else 0)
        out["발 높이 흔들림"] = (sink, f"{most}점 이하(게임 그림의 첫 장과 끝 장 차이 {own})", sink <= most)
    out["첫 장이 게임 자세와 같은 정도"] = (round(alike(frames[0], first), 2), "0.8 이상", alike(frames[0], first) >= 0.8)
    if last is not None:
        out["끝 장이 게임 자세와 같은 정도"] = (round(alike(frames[-1], last), 2), "0.75 이상", alike(frames[-1], last) >= 0.75)
    if "loop" in motion:
        seam = 1 - alike(frames[-1], frames[motion["loop"]])
        out["되풀이 이음매"] = (round(seam, 2), f"0.2 이하(끝 장 → {motion['loop']}번 장)", seam <= 0.2)
    still = float(np.mean([a_ < 0.01 for a_ in jumps])) if jumps else 1
    out["멈춰 있는 장의 비율"] = (round(still, 2), "0.6 이하", still <= 0.6)
    return out


def sheet(old, new, path, across=10, zoom=2):
    h, w = new[0].shape[:2]
    lines = -(-len(new) // across)
    out = Image.new("RGB", (across * w * zoom, lines * (2 * h * zoom + 14)), (70, 78, 74))
    pen = ImageDraw.Draw(out)
    for i, b in enumerate(new):
        x, y = i % across * w * zoom, i // across * (2 * h * zoom + 14)
        for j, a in enumerate((old[i] if i < len(old) else None, b)):
            if a is None:
                continue
            im = Image.fromarray(a).resize((w * zoom, h * zoom), Image.NEAREST)
            out.paste(im, (x, y + 14 + j * h * zoom), im)
        pen.text((x + 3, y + 2), str(i), fill=(230, 230, 210))
    out.save(path)


def gif(old, new, seconds, path, slow=1, zoom=4):
    h, w = new[0].shape[:2]
    shots = []
    for i, b in enumerate(new):
        out = Image.new("RGB", (2 * w * zoom, h * zoom), (70, 78, 74))
        for j, a in enumerate((old[i] if i < len(old) else None, b)):
            if a is not None:
                im = Image.fromarray(a).resize((w * zoom, h * zoom), Image.NEAREST)
                out.paste(im, (j * w * zoom, 0), im)
        shots.append(out)
    # A GIF counts in hundredths and most players stretch anything under two: frames too short are left out, not slowed.
    kept, spans, owed = [], [], 0.0
    for shot, s in zip(shots, seconds):
        owed += s * slow * 100
        if owed < 2:
            continue
        kept.append(shot)
        spans.append(int(owed) * 10)
        owed -= int(owed)
    spans[-1] += 700
    kept[0].save(path, save_all=True, append_images=kept[1:], duration=spans, loop=0)


def main(argv):
    options = {k: int(argv[argv.index(k) + 1]) for k in ("--top", "--strike", "--loop") if k in argv}
    plain = [a for i, a in enumerate(argv) if not a.startswith("--") and not (i and argv[i - 1] in options)]
    spec_path, name, number, dirs = plain[0], plain[1], int(plain[2]), plain[3:]
    spec = json.load(open(spec_path, encoding="utf-8"))
    here = os.path.dirname(os.path.abspath(spec_path))
    motion = next(m for m in spec["motions"] if m["id"] == name)
    w, h, corner = spec["width"], spec["height"], spec["corner"]
    game = os.path.join(here, "game", motion["way"])
    clip, lost = [], 0
    for i, d in enumerate(dirs):
        found = sorted(glob.glob(os.path.join(d, "*.png")))
        for path in found[1:] if i else found:
            a, out = crop(load(path), corner, w, h)
            clip.append(a)
            lost = max(lost, out)
    if not clip:
        sys.exit("장이 없다")
    parts = motion["parts"]
    if any(hit is not None for _, _, hit in parts) and "--strike" not in options:
        sys.exit("이 동작은 --strike(칼이 닿는 장)가 있어야 한다. 앞의 준비가 있으면 --top(칼을 든 마지막 장)도")
    if "--loop" in options and "loop" not in motion:
        sys.exit("--loop는 motions.json에 loop가 있는 동작에만 쓴다")
    times = dict(line.split() for line in open(os.path.join(here, "game", "times.txt"), encoding="utf-8") if line.strip())
    out_dir = os.path.join(here, "tries", name, str(number))
    os.makedirs(os.path.join(out_dir, motion["way"]), exist_ok=True)
    new, old, seconds = [], [], []
    chosen_frames = rounds(len(clip), options["--loop"], parts, motion["loop"]) if "--loop" in options \
        else pick(len(clip), options.get("--top", 0), options.get("--strike", 0), parts)
    for pose, chosen in chosen_frames:
        print(pose, chosen)
        for k, i in enumerate(chosen):
            file = f"{pose}_{k:02d}.png"
            Image.fromarray(clip[i]).save(os.path.join(out_dir, motion["way"], file))
            new.append(clip[i])
            drawn = os.path.join(game, file)
            old.append(load(drawn) if os.path.exists(drawn) else None)
            seconds.append(float(times.get(file, 0)) or motion.get("each", 1 / 16))
    first = load(os.path.join(game, motion["first"]))
    last = load(os.path.join(game, motion["last"])) if motion.get("last") else None
    found = check(motion, new, clip, first, last, [tuple(c) for c in spec["blade"]])
    found["화면 밖으로 잘린 점"] = (lost, "20 이하", lost <= 20)
    sheet(old, new, os.path.join(out_dir, "sheet.png"))
    gif(old, new, seconds, os.path.join(out_dir, "side.gif"))
    gif(old, new, seconds, os.path.join(out_dir, "slow.gif"), 3)
    json.dump({"motion": name, "try": number, "clips": dirs, **{k[2:]: v for k, v in options.items()},
               "numbers": {k: {"value": v[0], "bound": v[1], "ok": bool(v[2])} for k, v in found.items()}},
              open(os.path.join(out_dir, "check.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1, default=float)
    for k, (value, bound, ok) in found.items():
        print("  " if ok else "✗ ", k, value, f"({bound})")
    print("숫자 점검:", "통과" if all(v[2] for v in found.values()) else "안 됨", "→", out_dir)


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    main(sys.argv[1:])
