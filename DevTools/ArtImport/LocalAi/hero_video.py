# A hero's skill motions from the local video model, tried again until they pass (Docs/PlayerMotion.md 10). For each motion
# and view it makes the stills from the code's own frames, asks the model for a clip, turns the clip back into game
# pixels, lays the clip's frames over the code's frames in order (so the timing the game knows stays), and measures the
# result against the code's frames. The first that passes is kept; after ten the best of them.
#   $PY hero_video.py run <hero folder> <work folder> [skill,skill|all] [Side,DownSide]     (COMFY as for wan_motion.py)
#   $PY hero_video.py reject <hero folder> <work folder> <skill> <view> <reason>    then run again: goes on to the next try
#   $PY hero_video.py bake <hero folder> <frames folder> <skill> <view> <out.png>   one clip's frames, measured
# <hero folder> is e.g. DevTools/ArtImport/LocalAi/samurai_video: code/<View>/<skill>.png and code/frames.csv (SkillStage
# --strips), actions.csv. Results go to its video/<View>/<skill>.png with video/report.csv; looks/ has sheets to look at.
import csv, glob, json, os, subprocess, sys
import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

TILE = 48           # One of the hero's pictures.
CELL = 14           # Screen pixels of a clip to one game pixel: 48 x 14 = 672.
KEY = (0, 177, 64)
MOST = 10           # Tries for one motion seen one way, the first among them.
# How a try is asked for: "free" from standing, "round" from standing back to standing, "after" from the stance the
# last cut ends in (actions.csv's held, a frame of the code's strip; the frames before it stay the code's) back to standing,
# since the model cannot do quick sideways cuts. Then the frames of the clip and the seed.
TRIES = [("free", 49, 11), ("after", 33, 11), ("round", 49, 11), ("after", 33, 12), ("free", 49, 12),
         ("round", 49, 12), ("after", 49, 13), ("free", 49, 13), ("round", 65, 14), ("after", 49, 14)]
# For a skill that ends by sheathing (actions.csv's via, the code's frame where the hilt stands out in front with the blade
# already in the scabbard): "via" goes from the held stance to the frame before it, and from it to standing, two clips one
# after the other. The code turns the sword round between those two frames; a clip across them, or one for the whole, lets the
# blade shrink away in the hand instead. With actions.csv's low (the code's frame of the deepest crouch or bow after the
# sheathing) the second clip goes to that frame and a third from it to standing; without it he only straightens up.
VIA_TRIES = [("via", 33, 11), ("via", 33, 12), ("via", 41, 13), ("via", 25, 14), ("free", 49, 11),
             ("via", 33, 15), ("round", 49, 11), ("after", 33, 12), ("via", 41, 16), ("round", 49, 12)]
# For a skill that goes to one pose and back without sheathing (actions.csv's key, the code's frame of that pose): "key" goes
# there and back in two clips, in the words of actions.csv's there and back. Left to itself the model skips the pose.
KEY_TRIES = [("key", 17, 11), ("key", 17, 12), ("key", 25, 13), ("key", 17, 14), ("key", 25, 15), ("free", 49, 11),
             ("key", 33, 16), ("key", 17, 17), ("round", 49, 11), ("key", 25, 18)]
VIA_FIRST = 17      # Frames of the first of the two.
VIEWS = {
    "Side": "Seen from the side in profile, facing right; he stays in profile the whole time and never turns toward the viewer.",
    "DownSide": "Seen in a three-quarter front view, facing the viewer and a little to the right; he keeps facing that way the whole time.",
}
LOOKS = ("Pixel art game sprite animation of a small chibi swordsman with a big head of messy brown hair, a blue tunic, dark "
         "trousers and boots, a dark navy scabbard at his hip and one sword with a golden guard.")
KEEP = ("Only one sword and one scabbard, the sword keeps its size and shape. His head, hair and body keep their size, shape and "
        "colours, both feet stay on the same spot. Crisp hard-edged pixels, limited palette.")
GROUND = ("Static locked camera, the swordsman stays in the middle, plain flat solid green background, no shadow, no ground, no "
          "dust, no trail, no slash effect, no lines, no glow.")


def rows(path):
    with open(path, encoding="utf-8") as f:
        return list(csv.DictReader(f))


def tiles(path):
    a = np.asarray(Image.open(path).convert("RGBA"))
    return [a[:, i:i + TILE] for i in range(0, a.shape[1], TILE)]


def solid(tile):
    return tile[..., 3] > 127


def overlap(a, b):
    a, b = solid(a), solid(b)
    return (a & b).sum() / max(1, (a | b).sum())


def still(tile, path):
    im = Image.fromarray(tile)
    out = Image.new("RGB", (TILE, TILE), KEY)
    out.paste(im, (0, 0), im)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.resize((TILE * CELL, TILE * CELL), Image.NEAREST).save(path)
    return path


def frames_of(hero, skill):
    return [r for r in rows(os.path.join(hero, "code", "frames.csv")) if r["skill"] == skill]


def strike_of(frames):
    """The frame the blow lands on, 0 for a motion without one."""
    hits = [i for i, r in enumerate(frames) if r["beat"] == "Strike"]
    return hits[0] if hits else 0


def lay(code, video, start):
    """The clip frame for each code frame from <start> on: in order, as alike as can be, and without standing still or
    leaping where the code does not."""
    n, m = len(code) - start, len(video)
    unlike = np.array([[1 - overlap(code[start + i], v) for v in video] for i in range(n)])
    # A clip passes from pose to pose through a few smeared frames: sharper ones beside them are taken when there are any.
    noise = np.array([lone(v) for v in video])
    unlike = unlike + 0.6 * np.maximum(0, noise - np.median(noise))
    # On the head it shows the most.
    noise = np.array([lone(np.where(head(v)[..., None], v, 0)) for v in video])
    unlike = unlike + 0.4 * np.maximum(0, noise - np.median(noise) - 0.05)
    unlike = unlike + 0.08 * np.array([[stains(code[start + i], v).sum() for v in video] for i in range(n)])
    pace = (m - 1) / max(1, n - 1)
    cost = np.full((n, m), 1e9)
    came = np.zeros((n, m), int)
    cost[0, :max(1, m // 4)] = unlike[0, :max(1, m // 4)]
    for i in range(1, n):
        for j in range(m):
            before = cost[i - 1, :j + 1] + 0.03 * np.abs(j - np.arange(j + 1) - pace)
            came[i, j] = before.argmin()
            cost[i, j] = before[came[i, j]] + unlike[i, j]
    j = m - 1 - int(np.argmin(cost[-1, ::-1][:max(1, m // 4)]))
    chosen = [j]
    for i in range(n - 1, 0, -1):
        j = came[i, j]
        chosen.append(j)
    return chosen[::-1]


def bake(code, video, start):
    chosen = lay(code, video, start)
    return [t for t in code[:start]] + [clean(code[start + i], video[j]) for i, j in enumerate(chosen)], chosen


def lone(tile):
    """The share of the picture's pixels unlike every neighbour: noise."""
    a, s = tile[..., :3].astype(int), solid(tile)
    same = np.zeros(s.shape, bool)
    for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0)):
        same |= s & (np.roll(s, (dy, dx), (0, 1))) & (np.abs(a - np.roll(a, (dy, dx), (0, 1))).sum(-1) < 24)
    return (s & ~same).sum() / max(1, s.sum())


def hilt(tile):
    """Where the picture has the gold and red of the guard and the grip."""
    return solid(tile) & (tile[..., 0] > 150) & (tile[..., 2] < 90)


def head(tile):
    """Where the head is: the top of what stands in the middle."""
    top = np.nonzero(solid(tile)[:, TILE // 2 - 6:TILE // 2 + 7])[0]
    where = np.zeros(tile.shape[:2], bool)
    if len(top):
        where[top.min():top.min() + 17, TILE // 2 - 10:TILE // 2 + 11] = True
    return where


def stains(code, tile):
    """The pixels of the head that took the hilt's colours, where the code's frame has no hilt near."""
    return hilt(tile) & head(tile) & ~ndimage.binary_dilation(hilt(code), np.ones((3, 3)), 2)


def clean(code, tile):
    """The picture with those few pixels painted over in the commonest colour beside them, the outline aside."""
    bad, out = stains(code, tile), tile.copy()
    for y, x in zip(*np.nonzero(bad)):
        near = [tuple(tile[b, a]) for b in range(max(0, y - 1), y + 2) for a in range(max(0, x - 1), min(TILE, x + 2))
                if solid(tile)[b, a] and not bad[b, a] and tile[b, a, :3].astype(int).sum() > 120]
        if near:
            out[y, x] = max(set(near), key=near.count)
    return out


def feet(tile):
    ys, xs = np.nonzero(solid(tile))
    # The feet are the lowest of the body, not of the sword: looked for near where the hero stands.
    near = (np.abs(xs - TILE // 2) <= 9) & (ys <= 40)
    return (ys[near].max() if near.any() else 0), (xs[near].mean() if near.any() else 0)


def measure(code, made, frames, start):
    """What is wrong with the made frames, and a mark (more is better)."""
    faults = []
    def need(ok, words):
        if not ok:
            faults.append(words)
    ours = range(max(1, start), len(made))
    blank = [i for i in ours if solid(made[i]).sum() < 60]
    need(not blank, f"empty frames {blank}")
    size = [solid(made[i]).sum() / solid(code[i]).sum() for i in ours]
    need(np.percentile(size, 5) > 0.75 and np.percentile(size, 95) < 1.3, f"size {min(size):.2f}..{max(size):.2f} of the code's")
    slip = [max(abs(feet(made[i])[0] - feet(code[i])[0]) - 1, 0) + max(abs(feet(made[i])[1] - feet(code[i])[1]) - 2, 0) for i in ours]
    need(np.mean([s > 2 for s in slip]) < 0.15, f"feet off the spot in {np.mean([s > 2 for s in slip]):.0%} of the frames")
    blow = strike_of(frames)
    hit = overlap(made[blow], code[blow]) if blow >= start else 1
    need(hit > 0.55, f"the blow is only {hit:.2f} like the code's")
    end = overlap(made[-1], code[-1])
    need(end > 0.7, f"the end is only {end:.2f} like standing")
    edge = [i for i in ours if solid(made[i])[0].any() or solid(made[i])[:, [0, -1]].any()]
    need(not edge, f"cut off at the edge {edge}")
    noise = np.mean([lone(made[i]) for i in ours]) / max(0.01, np.mean([lone(code[i]) for i in ours]))
    need(noise < 2.4, f"{noise:.1f} times as speckled")
    parts = [sum(1 for s in ndimage.sum(solid(made[i]), *labels(made[i])) if s >= 8) for i in ours]
    need(np.mean([p > 2 for p in parts]) < 0.1, "loose pieces (a second sword?)")
    # A frame far from both beside it is a flicker.
    flick = [i for i in list(ours)[1:-1] if max(overlap(made[i], made[i - 1]), overlap(made[i], made[i + 1])) < min(0.4, overlap(code[i], code[i - 1]) - 0.1)]
    need(len(flick) <= 1, f"flickers at {flick}")
    # The clip has to move about as far from its first picture as the code's motion does.
    went, far = (1 - min(overlap(t[i], t[ours[0]]) for i in ours) for t in (made, code))
    need(went > 0.6 * far, f"hardly moves ({went:.2f} against the code's {far:.2f})")
    like = np.mean([overlap(made[i], code[i]) for i in ours])
    need(like > 0.5, f"another motion ({like:.2f} like the code's)")
    mark = like + 0.3 * hit + 0.2 * end - 0.05 * max(0, noise - 1) - 0.25 * len(faults)
    return faults, round(float(mark), 3)


def labels(tile):
    marks, n = ndimage.label(solid(tile), np.ones((3, 3)))
    return marks, range(1, n + 1)


def join(made):
    return Image.fromarray(np.concatenate(made, 1))


def sheet(code, made, path, zoom=4, columns=14):
    """The code's frames over the made ones, for the eye."""
    n = len(code)
    lines = (n + columns - 1) // columns
    out = Image.new("RGB", (columns * TILE, lines * TILE * 2), (58, 52, 60))
    for i in range(n):
        for k, t in enumerate((code[i], made[i])):
            im = Image.fromarray(t)
            out.paste(im, (i % columns * TILE, (i // columns * 2 + k) * TILE), im)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.resize((out.width * zoom, out.height * zoom), Image.NEAREST).save(path)


def pixels(hero, work, clip, out):
    """wan_frames.py over a clip, with the colours of the code's strips."""
    subprocess.run([sys.executable, "-I", os.path.join(HERE, "wan_frames.py"), str(CELL), os.path.join(hero, "code", "all"), out,
                    *sorted(glob.glob(os.path.join(clip, "*.png")))], check=True)
    return [np.asarray(Image.open(p).convert("RGBA")) for p in sorted(glob.glob(os.path.join(out, "*.png")))]


def palette(hero):
    """All strips in one folder, which wan_frames.py takes its colours from."""
    into = os.path.join(hero, "code", "all")
    os.makedirs(into, exist_ok=True)
    for path in glob.glob(os.path.join(hero, "code", "*", "*.png")):
        view = os.path.basename(os.path.dirname(path))
        if view != "all":
            Image.open(path).save(os.path.join(into, f"{view}_{os.path.basename(path)}"))


def note(work, name):
    path = os.path.join(work, name, "tries.json")
    return path, (json.load(open(path, encoding="utf-8")) if os.path.exists(path) else [])


def keep(path, tries):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    json.dump(tries, open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)


def film(hero, clip, first, last, prompt, length, seed):
    """One clip asked for and turned into game pixels."""
    subprocess.run([sys.executable, os.path.join(HERE, "wan_motion.py"), clip, first, last, prompt, str(length), str(seed)], check=True,
                   env={**os.environ, "SIZE": str(TILE * CELL)})
    return pixels(hero, None, os.path.join(clip, f"s{seed}"), os.path.join(clip, "px"))


def one(hero, work, skill, view, a):
    # A frame number may differ by view: "9/12" is 9 for the first of VIEWS and 12 for the second.
    action, held, via, low, key = a["action"], *(int((a.get(k) or "0").split("/")[-1 if view != "Side" else 0]) for k in ("held", "via", "low", "key"))
    code, frames = tiles(os.path.join(hero, "code", view, skill + ".png")), frames_of(hero, skill)
    name = f"{view}_{skill}"
    path, tries = note(work, name)
    if any(not t["faults"] for t in tries):
        return
    prompt = os.path.join(work, name, "prompt.txt")
    os.makedirs(os.path.join(work, name), exist_ok=True)
    for number in range(len(tries), MOST):
        how, length, seed = (VIA_TRIES if via else KEY_TRIES if key else TRIES)[number]
        if how == "after" and not held:
            how = "round"
            seed += 20
        late = how in ("after", "via", "key")
        clip = os.path.join(work, name, f"clip{number + 1:02d}")
        def words(said):
            open(prompt, "w", encoding="utf-8").write(" ".join((LOOKS, VIEWS[view], said, KEEP, GROUND)))
        first = still(code[held if late else 0], os.path.join(work, name, how + "_first.png"))
        last = still(code[-1], os.path.join(work, name, how + "_last.png")) if how != "free" else "-"
        if how == "via":
            before = still(code[via - 1], os.path.join(work, name, "via_before.png"))
            middle = still(code[via], os.path.join(work, name, "via_middle.png"))
            words("He holds this stance for a moment, his weight settling, then slowly and smoothly brings the sword in close to himself, "
                  "drawing his feet together under him. The blade keeps its full length and stays in sight the whole time.")
            # With held at via itself the code's own frames go up to the sheathing, and there is no first clip.
            video = film(hero, os.path.join(clip, "a"), first, before, prompt, VIA_FIRST, seed) if held < via else []
            sheathed = "The blade is inside the scabbard at his hip and stays hidden. "
            home = "His hand pushes the hilt slowly and smoothly back to the hip until the guard clicks home, "
            if low:
                bent = still(code[low], os.path.join(work, name, "via_low.png"))
                words(sheathed + home + "while his knees bend and he sinks into a low crouch with his head bowed, and stays there.")
                video += film(hero, os.path.join(clip, "b"), middle, bent, prompt, length - 8, seed)
                words(sheathed + "He stays crouched for a moment, then his knees straighten slowly and smoothly and he comes to rest standing.")
                video += film(hero, os.path.join(clip, "c"), bent, last, prompt, VIA_FIRST, seed)
            else:
                words(sheathed + home + "then his knees straighten and he comes to rest standing.")
                video += film(hero, os.path.join(clip, "b"), middle, last, prompt, length, seed)
        elif how == "key":
            pose = still(code[key], os.path.join(work, name, "key_pose.png"))
            words(a["there"])
            video = film(hero, os.path.join(clip, "a"), first, pose, prompt, length, seed)
            words(a["back"])
            video += film(hero, os.path.join(clip, "b"), pose, last, prompt, length, seed)[1:]
        else:
            # The words of the blow would only confuse a clip that begins after it.
            words(action if how != "after" else ("He holds this stance for a moment, his weight settling, then slowly and "
                  "smoothly lowers the sword, slides it back into the scabbard at his hip, and comes to rest standing."))
            video = film(hero, clip, first, last, prompt, length, seed)
        made, chosen = bake(code, video, held if late else 1)
        faults, mark = measure(code, made, frames, held if late else 1)
        join(made).save(os.path.join(clip, "made.png"))
        sheet(code, made, os.path.join(hero, "looks", f"{name}_{number + 1:02d}.png"))
        tries.append({"try": number + 1, "how": how, "seed": seed, "mark": mark, "faults": faults})
        keep(path, tries)
        print(name, tries[-1], flush=True)
        if not faults:
            break


def report(hero, work, skills):
    lines = [["view", "skill", "result", "try", "how", "mark", "faults"]]
    for view in VIEWS:
        for skill in skills:
            _, tries = note(work, f"{view}_{skill}")
            if not tries:
                continue
            best = max(tries, key=lambda t: (not t["faults"], t["mark"]))
            os.makedirs(os.path.join(hero, "video", view), exist_ok=True)
            Image.open(os.path.join(work, f"{view}_{skill}", f"clip{best['try']:02d}", "made.png")).save(os.path.join(hero, "video", view, skill + ".png"))
            lines.append([view, skill, "good" if not best["faults"] else "best of " + str(len(tries)), best["try"], best["how"], best["mark"], "; ".join(best["faults"])])
    with open(os.path.join(hero, "video", "report.csv"), "w", encoding="utf-8", newline="") as f:
        csv.writer(f, lineterminator="\n").writerows(lines)
    print("\n".join(" | ".join(map(str, l)) for l in lines))


if __name__ == "__main__":
    what, hero = sys.argv[1], sys.argv[2]
    actions = {r["skill"]: r for r in rows(os.path.join(hero, "actions.csv"))}
    if what == "bake":
        folder, skill, view, out = sys.argv[3:7]
        code, frames = tiles(os.path.join(hero, "code", view, skill + ".png")), frames_of(hero, skill)
        video = [np.asarray(Image.open(p).convert("RGBA")) for p in sorted(glob.glob(os.path.join(folder, "*.png")))]
        made, chosen = bake(code, video, 1)
        join(made).save(out)
        print(chosen, *measure(code, made, frames, 1))
    elif what == "reject":
        path, tries = note(sys.argv[3], f"{sys.argv[5]}_{sys.argv[4]}")
        best = max(tries, key=lambda t: (not t["faults"], t["mark"]))
        best["faults"].append("by eye: " + sys.argv[6])
        best["mark"] = round(best["mark"] - 0.25, 3)
        keep(path, tries)
        print(best)
    else:
        work = sys.argv[3]
        skills = list(actions) if len(sys.argv) < 5 or sys.argv[4] == "all" else sys.argv[4].split(",")
        views = sys.argv[5].split(",") if len(sys.argv) > 5 else list(VIEWS)
        palette(hero)
        for view in views:
            for skill in skills:
                try:
                    one(hero, work, skill, view, actions[skill])
                except subprocess.CalledProcessError as error:
                    print(view, skill, "stopped:", error, flush=True)
                report(hero, work, actions)
