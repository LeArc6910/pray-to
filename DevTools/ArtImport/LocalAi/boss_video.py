# The big bosses' motions from the local video model, tried again until they pass (LOCAL_TASKS.md, Docs/BossMotion.md 5).
# A clip starts from the concept picture the owner chose, as the local image model drew it (1024 px, before anything was made
# smaller or turned into game pixels), never from the bodies the game draws in code. Those pictures are not on main: they lie on
# the branch boss-concepts-draft, and this fetches them. Without them it stops; nothing else may stand in for them.
# The game draws these bodies as one live picture, so a motion here is a stretch of a comparison clip, from picture <from> to
# <to> at sixteen a second, and a video's frames are laid over the drawn ones there. Nothing here goes into the game.
#   $PY boss_video.py source <boss|all>                   fetch the concept pictures and show how they are put on the key
#   $PY boss_video.py check                               is ComfyUI up, are the nodes and models and the concept pictures there
#   $PY boss_video.py run <boss|all> [motion,motion]      make what is not done yet, each until its numbers pass (ten at most)
#        --cell 2    draw the clips at two screen pixels to a game pixel instead of three (when the memory does not hold)
#        --once      one more try for each at most
#   $PY boss_video.py accept <boss> <motion> [try]        looked at, good
#   $PY boss_video.py reject <boss> <motion> "<reason>"   looked at, not good: the next run goes on to the next try
#   $PY boss_video.py state <boss|all>                    where everything stands, and results.json written again
# COMFY is the address as for comfy.py. FAKE=1 bends the concept picture instead of filming, to try the tool without a model.
# Beside each boss's motions.json:
#   prompts/<motion>.txt            line 1 the first half of the motion, line 2 the second (a try may film them apart); for a
#                                   "long" motion a line for each clip of the chain
#   source/                         the concept pictures (not committed: concepts do not go to main)
#   tries/<motion>/<no>/            the try: prompt, stills, clips, sheet.png, side.gif, slow.gif, check.json (not committed)
#   pick/<motion>/                  the best so far: <Way>/<clip>_<nnn>.png on the game's own canvas for PatternStage --frames,
#                                   sheet.png, check.json, prompt.txt (committed; the GIFs stay in tries/: LFS has a limit),
#                                   whole/ the same pictures uncut, when the game's page cuts something off (LiveFrames.cs)
#   results.json                    every motion's state, tries and what was wrong (committed)
# In motions.json, lengths are game pixels: page is the game's canvas, canvas the clip's, and for each angle scale is game
# pixels to a pixel of the concept, place where the body's middle and feet (or middle, afloat) go on the clip, at the same on
# the page. How a clip lies on the scene is boss_lay.py's: "strike", "beats" (one clip laid more than once, or the clips of a
# chain each in its own stretch), "rest" (it breathes on afterwards instead of standing still), "under" (gone into the water).
# "size" and "room" of a motion are its own bounds for the check, where the body has to open or bend further than most.
import glob, hashlib, json, os, shutil, subprocess, sys, time
import numpy as np
from PIL import Image

import boss_lay

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

BOSSES = ("void_devourer", "red_dragon", "black_hydra")
BRANCH, COMMIT, CONCEPTS = "boss-concepts-draft", "2cad2fcf", "art-drafts/bosses/"
RATE = 16           # Pictures of a clip in a second (LiveFrames.cs).
MOST = 10           # Tries for one motion, the first among them.
KEYS = {"green": (0, 177, 64), "magenta": (255, 0, 255)}
FACES = {"side": "Side", "front": "Front", "frontside": "FrontSide"}
# How a try is filmed, for how many frames, with what seed. "free": from the concept picture on. "back": the concept picture
# is the last still too. "chain": the first half free, then a second clip from where it ended (back to the concept picture when
# the motion returns). "short" and "long" change the number of frames (None is the motion's own).
WAYS = {
    # Ends in another pose.
    "free": [("free", None, 11), ("free", None, 12), ("free", None, 13), ("chain", None, 11), ("chain", None, 12),
             ("free", "long", 14), ("free", "short", 14), ("chain", "long", 13), ("free", None, 15), ("free", None, 16)],
    # Comes back to rest.
    "back": [("back", None, 11), ("back", None, 12), ("back", None, 13), ("chain", None, 11), ("chain", None, 12),
             ("chain", None, 13), ("back", "long", 14), ("back", "short", 14), ("free", None, 11), ("free", None, 12)],
    # Goes round and round: never without its last still.
    "round": [("back", None, 11), ("back", None, 12), ("back", None, 13), ("back", "long", 11), ("back", "long", 12),
              ("chain", None, 11), ("chain", None, 12), ("back", "short", 14), ("back", None, 15), ("back", None, 16)],
    # Filmed from the concept picture down to the low pose, and shown backwards.
    "reverse": [("free", None, 11), ("free", None, 12), ("free", None, 13), ("free", "long", 11), ("free", "long", 12),
                ("chain", None, 11), ("chain", None, 12), ("free", "short", 14), ("free", None, 15), ("free", None, 16)],
    # A chain of as many clips as the prompt has lines ("parts" their frames), each from where the last one ended. The last one
    # and those in "home" end on the concept picture, so that the body does not drift into another over a long motion.
    "long": [("parts", None, 11), ("parts", None, 12), ("parts", None, 13), ("parts", "long", 11), ("parts", "long", 12),
             ("parts", "short", 14), ("parts", None, 15), ("parts", None, 16), ("parts", "long", 17), ("parts", None, 18)],
}


class NoConcept(Exception):
    """The owner's chosen picture could not be had."""


def folder(boss):
    return os.path.join(HERE, boss + "_video")


def read(path, otherwise=None):
    if not os.path.exists(path):
        return otherwise
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def write(path, what):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path + ".part", "w", encoding="utf-8", newline="\n") as f:
        json.dump(what, f, ensure_ascii=False, indent=1, default=float)
        f.write("\n")
    os.replace(path + ".part", path)


def spec_of(boss):
    return read(os.path.join(folder(boss), "motions.json"))


def tries_of(boss, motion):
    return read(os.path.join(folder(boss), "tries", motion, "tries.json"), [])


def keep(boss, motion, tries):
    write(os.path.join(folder(boss), "tries", motion, "tries.json"), tries)


# ---- the concept picture

def concept(boss, spec, angle):
    """The path of the owner's chosen picture, fetched from its branch if it is not here yet. Stops when it cannot be had."""
    want = spec["angles"][angle]
    path = os.path.join(folder(boss), "source", want["file"])
    right = lambda data: hashlib.sha256(data).hexdigest() == want["sha256"]
    if os.path.exists(path):
        with open(path, "rb") as f:
            if right(f.read()):
                return path
    name = f"{COMMIT}:{CONCEPTS}{want['file']}"
    git = lambda *words, **more: subprocess.run(["git", "-C", HERE, *words], stdout=subprocess.PIPE, stderr=subprocess.PIPE, **more)
    pointer = git("show", name)
    if pointer.returncode:
        git("fetch", "origin", BRANCH)
        pointer = git("show", name)
    data = pointer.stdout
    if data.startswith(b"version https://git-lfs"):
        data = git("lfs", "smudge", input=data).stdout
    if not right(data):
        raise NoConcept(f"{spec['title']}: 고른 시안 원본 {name}을 받지 못했다. 다른 그림으로 대신하지 말고 멈춰서 보고한다")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(data)
    return path


def cut(path):
    """The concept picture with its pale grey ground taken away, the gaps between legs and necks too."""
    from scipy import ndimage
    rgb = np.asarray(Image.open(path).convert("RGB")).astype(int)
    ground = np.median(np.concatenate([rgb[:8].reshape(-1, 3), rgb[-8:].reshape(-1, 3)]), axis=0)
    labels, n = ndimage.label(np.abs(rgb - ground).max(-1) <= 14)
    sizes = np.bincount(labels.ravel(), minlength=n + 1)
    rim = set(np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]])).tolist())
    gone = np.isin(labels, [i for i in range(1, n + 1) if i in rim or sizes[i] > 200])
    gone = ndimage.binary_dilation(gone, np.ones((3, 3)))      # The rim's pixels are half ground.
    return np.dstack([rgb, np.where(gone, 0, 255)]).astype(np.uint8)


def posed(boss, spec, angle, cell):
    """The concept picture as the clip's first still: turned to the way the game's body looks, as large as it, on the clip's
    canvas. RGBA."""
    want = spec["angles"][angle]
    body = Image.fromarray(cut(concept(boss, spec, angle)))
    if want["mirror"]:
        body = body.transpose(Image.FLIP_LEFT_RIGHT)
    body = body.crop(body.getbbox())
    times = want["scale"] * cell
    # Colours weighed by their cover, or the grey that was cut away comes back at the edge.
    body = body.convert("RGBa").resize((round(body.width * times), round(body.height * times)), Image.LANCZOS).convert("RGBA")
    page = Image.new("RGBA", tuple(v * cell for v in spec["canvas"]))
    x, y = (v * cell for v in want["place"])
    page.paste(body, (round(x - body.width / 2), round(y - body.height * (1 if spec["ground"] else 0.5))))
    return page


def palette(picture):
    """The colours of the concept picture itself: forty common ones, then those the forty are furthest from (a hydra's small
    yellow eyes), up to fifty-six."""
    a = np.asarray(picture)
    body = a[a[..., 3] == 255][:, :3]
    few = Image.fromarray(body[None]).quantize(40, Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    colours = [np.array(c, float) for c in np.unique(np.array(few.getpalette()[:40 * 3]).reshape(-1, 3), axis=0)]
    # Rough colours that cover at least forty pixels: a single odd one is noise.
    cells, where, n = np.unique(body // 24, axis=0, return_inverse=True, return_counts=True)
    rare = [body[where.ravel() == i].mean(0) for i in np.nonzero(n >= 40)[0]]
    far = lambda c: min(((c - k) ** 2 * (0.3, 0.59, 0.11)).sum() for k in colours)
    while len(colours) < 56:
        worst = max(rare, key=far)
        if far(worst) < 100:
            break
        colours.append(worst)
    return np.round(np.array(colours))


def pixels(path, cell, colours, spec):
    """A clip's frame in game pixels. "kin" in motions.json: colours a small part takes while it moves ("of": a yellow eye gone
    dull or pale) and the one of the picture's own they stand for ("as"), where the nearest one would be another (grey, a
    tooth's white). With "near" only within so many pixels of that colour; elsewhere "else", or
    the nearest as ever."""
    import wan_frames
    from scipy import ndimage
    plain, kin = wan_frames.convert(path, cell, colours), spec.get("kin", [])
    if not kin:
        return plain
    out = wan_frames.convert(path, cell, np.vstack([colours] + [np.array(k["of"], float) for k in kin]))
    found = [np.any([(out == (*c, 255)).all(-1) for c in k["of"]], axis=0) for k in kin]
    for k, at in zip(kin, found):
        out[at] = plain[at]
        if "else" in k:
            out[at] = (*k["else"], 255)
        if "near" not in k:
            out[at] = (*k["as"], 255)
    for k, at in zip(kin, found):
        if "near" in k:
            own = (out == (*k["as"], 255)).all(-1)
            out[at & ndimage.binary_dilation(own, np.ones((3, 3)), k["near"])] = (*k["as"], 255)
    return out


# ---- making a clip

def still(picture, key, path):
    flat = Image.new("RGB", picture.size, key)
    flat.paste(picture, (0, 0), picture)
    flat.save(path)
    return path


def film(clip, first, last, prompt, frames, seed, size):
    """The clip's frames as pictures on disk."""
    if os.environ.get("FAKE"):
        fake(clip, first, last, frames, seed)
    else:
        import comfy, wan_motion
        a = comfy.upload(first)
        b = comfy.upload(last) if last else None
        wan_motion.film(clip, a, b, prompt, frames, seed, size)
    return sorted(glob.glob(os.path.join(clip, "*.png")))


def fake(clip, first, last, frames, seed):
    """A stand-in for the model: the first still leaning over (upright again in the end if there is a last still), with noise.
    FAKE=bad spoils it (the body grows), to see that the check says so."""
    os.makedirs(clip, exist_ok=True)
    dice, rgb = np.random.default_rng(seed), np.asarray(Image.open(first).convert("RGB"), float)
    end = np.asarray(Image.open(last).convert("RGB"), float) if last else rgb
    h, w = rgb.shape[:2]
    for i in range(frames):
        t = i / (frames - 1)
        lean, of = (np.sin(np.pi * t), rgb if t < 0.5 else end) if last else (np.sin(np.pi / 2 * t), rgb)
        im = Image.fromarray(np.stack([np.roll(of[y], int(lean * w * 0.12 * max(0, 1 - y / h) ** 2), 0) for y in range(h)]).astype(np.uint8))
        if os.environ["FAKE"] == "bad":
            grow = 1 + 0.5 * t
            im = im.resize((int(w * grow), int(h * grow))).crop((0, 0, w, h))
        a = np.asarray(im, float) + dice.normal(0, 4, (h, w, 1))
        Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(os.path.join(clip, f"{i:03d}.png"), compress_level=1)


def parts_of(motion, length):
    """The frames of each clip of a "long" motion."""
    return [max(17, n + {None: 0, "long": 8, "short": -8}[length]) for n in motion["parts"]]


def length_of(motion, length):
    if motion["way"] == "long":
        parts = parts_of(motion, length)
        return sum(parts) - len(parts) + 1
    n = motion["frames"]
    return n if length is None else n + 16 if length == "long" else max(17, n - 16)


def one(boss, spec, motion, number, how, length, seed, cell):
    """One try, from the stills to the check."""
    here = os.path.join(folder(boss), "tries", motion["id"], str(number))
    shutil.rmtree(here, ignore_errors=True)
    os.makedirs(here)
    key, size = KEYS[spec["key"]], tuple(v * cell for v in spec["canvas"])
    picture = posed(boss, spec, motion["angle"], cell)
    first = still(picture, key, os.path.join(here, "first.png"))
    colours = palette(picture)
    original = pixels(first, cell, colours, spec)     # The concept picture itself in game pixels: what the check holds to.
    with open(os.path.join(folder(boss), "prompts", motion["id"] + ".txt"), encoding="utf-8") as f:
        lines = [l.strip() for l in f if l.strip()]
    said = lambda text: " ".join((motion.get("look", spec["look"]), motion.get("view", spec["view"]), text, motion.get("keep", spec["keep"]),
                                  f"Static locked camera, the {spec['name']} stays in the middle, plain flat solid {spec['key']} background, "
                                  "no shadow, no ground, no dust, no smoke, no trail, no glow, no effects."))
    frames, returns = length_of(motion, length), motion["way"] in ("back", "round", "long")
    began = time.time()
    if how == "chain":
        half = frames // 2 // 4 * 4 + 1
        prompts = [said(lines[0]), said(lines[-1])]
        files = film(os.path.join(here, "a"), first, None, prompts[0], half, seed, size)
        files += film(os.path.join(here, "b"), files[-1], first if returns else None, prompts[1], half, seed, size)[1:]
    elif how == "parts":
        parts, prompts, files, cuts = parts_of(motion, length), [said(l) for l in lines], [], [0]
        if len(parts) != len(lines):
            sys.exit(f"{motion['id']}: 글 {len(lines)}줄, parts {len(parts)}개. 같아야 한다")
        for k, (prompt, n) in enumerate(zip(prompts, parts)):
            home = k == len(parts) - 1 or k in motion.get("home", [])
            files += film(os.path.join(here, "abcdefgh"[k]), files[-1] if files else first, first if home else None, prompt, n, seed, size)[k > 0:]
            cuts.append(len(files) - 1)
        motion = {**motion, "cuts": cuts}
    else:
        prompts = [said(" ".join(lines))]
        files = film(os.path.join(here, "a"), first, first if how == "back" else None, prompts[0], frames, seed, size)
    took = time.time() - began
    with open(os.path.join(here, "prompt.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n\n".join(prompts) + "\n")
    clip = [pixels(f, cell, colours, spec) for f in files]
    found = measure(spec, motion, clip, original, how != "free" and returns)
    if motion["way"] == "reverse":
        clip = clip[::-1]
    chosen = pace(motion, clip)
    made = [clip[i] for i in chosen]
    finish(spec, motion, here, made, original)
    wrong = [k for k, v in found.items() if not v[2]]
    mark = round(1 - sum(v[3] for v in found.values()) / len(found), 3)
    result = {"try": number, "how": how, "frames": len(files), "seed": seed, "cell": cell, "size": f"{size[0]}x{size[1]}",
              "seconds": round(took), "mark": mark, "faults": wrong}
    write(os.path.join(here, "check.json"), {"motion": motion["id"], "original": spec["angles"][motion["angle"]]["file"], **result, "chosen": chosen,
          "numbers": {k: {"value": v[0], "bound": v[1], "ok": bool(v[2])} for k, v in found.items()}})
    for k, (value, bound, ok, _) in found.items():
        print("   " if ok else "  ✗", k, value, f"({bound})")
    print(f"{boss} {motion['id']} {number}번째 {how} {len(files)}장 {size[0]}x{size[1]} 씨앗 {seed} {took:.0f}초:",
          "숫자 통과" if not wrong else "안 됨 - " + ", ".join(wrong), f"(점수 {mark})", flush=True)
    return result


# ---- a clip's frames on the game's clock

def like(a, b):
    """How much of two pictures' outlines is the same (1 all of it)."""
    a, b = a[::2, ::2, 3] > 0, b[::2, ::2, 3] > 0
    return float((a & b).sum() / max(1, (a | b).sum()))


def pace(motion, clip):
    """The clip's frame for each picture of the stretch (boss_lay.py). The blow is the clip's quickest moment."""
    return boss_lay.pace(motion, len(clip), np.convolve([1 - like(a, b) for a, b in zip(clip, clip[1:])], [1, 1, 1], "same"))


def finish(spec, motion, here, made, original):
    """<Way>/<clip>_<nnn>.png on the game's canvas, and the pictures to look at."""
    way = FACES[motion["angle"]]
    want, (w, h) = spec["angles"][motion["angle"]], spec["canvas"]
    seen = boss_lay.seen(motion, made, want["place"][1])
    boss_lay.lay(spec, motion, seen, here, way, os.path.join(folder(spec["boss"]), "pick", "idle"))
    if motion["way"] != "round":
        made = list(seen.values())
    turn = made[:-1] if motion["way"] == "round" else made

    def flat(a, back):
        im, page = Image.fromarray(a), Image.new("RGB", (a.shape[1], a.shape[0]), back)
        page.paste(im, (0, 0), im)
        return page
    # The concept picture first, on a lighter ground, then the motion.
    cells = [flat(original, (96, 100, 112))] + [flat(a, (52, 56, 66)) for a in made[::-(-len(made) // (23 if len(made) <= 70 else 47))]]
    sheet = Image.new("RGB", (6 * (w + 4), -(-len(cells) // 6) * (h + 4)))
    for i, im in enumerate(cells):
        sheet.paste(im, (i % 6 * (w + 4), i // 6 * (h + 4)))
    sheet.save(os.path.join(here, "sheet.png"), optimize=True)
    pairs = []
    for a in turn * (2 if motion["way"] == "round" else 1):
        im = Image.new("RGB", (2 * w, h))
        im.paste(cells[0], (0, 0))
        im.paste(flat(a, (52, 56, 66)), (w, 0))
        pairs.append(im)
    for name, slow in (("side.gif", 1), ("slow.gif", 3)):
        pairs[0].save(os.path.join(here, name), save_all=True, append_images=pairs[1:], duration=round(1000 / RATE * slow), loop=0)


# ---- the check

def bins(pictures):
    """What share of the body each of 64 rough colours has."""
    out = np.zeros(64)
    for a in pictures:
        c = a[a[..., 3] == 255][:, :3] >> 6
        out += np.bincount(c[:, 0] * 16 + c[:, 1] * 4 + c[:, 2], minlength=64)
    return out / max(1, out.sum())


def marked(a, low, high):
    c = a[..., :3].astype(int)
    return int(((a[..., 3] == 255) & (c >= low).all(-1) & (c <= high).all(-1)).sum())


def loose(a):
    """Pieces that hang on to nothing, the body itself left out."""
    from scipy import ndimage
    labels, n = ndimage.label(a[..., 3] == 255, np.ones((3, 3)))
    return max(0, n - 1)


def middle(a):
    ys, xs = np.nonzero(a[..., 3])
    return (float(xs.mean()), float(ys.mean())) if len(xs) else (0.0, 0.0)


def lowest(a):
    rows = np.nonzero((a[..., 3] > 0).sum(1) >= 5)[0]
    return int(rows[-1]) if len(rows) else 0


def measure(spec, motion, clip, original, returns):
    """name -> (value, bound in words, within it, by how much it is out). Everything is held against the concept picture: the
    body may bend and open its wings, but it stays that body."""
    out = {}

    def put(name, value, bound, over):
        """over: how far past the bound, 0 and below within it, in shares of the bound."""
        out[name] = (value, bound, over <= 0, min(1.0, max(0.0, over)))

    around = motion["way"] == "round"
    size = lambda a: int((a[..., 3] > 0).sum())
    own, new = size(original), [size(a) for a in clip]
    low, high = (own * v for v in motion.get("size", (0.8, 1.2) if around else (0.55, 1.45)))
    put("몸 크기", f"{min(new)}~{max(new)}", f"{low:.0f}~{high:.0f}점, 원본 {own}", max(max(new) / high - 1, 1 - min(new) / low))

    begin = like(clip[0], original)
    put("첫 장이 원본과 같은 정도", round(begin, 2), "0.85 이상", 1 - begin / 0.85)
    colour = float(np.abs(bins(clip) - bins([original])).sum() / 2)
    put("원본과 색 비율 차이", round(colour, 2), "0.2 이하", colour / 0.2 - 1)
    late = float(np.abs(bins(clip[-6:]) - bins([original])).sum() / 2)
    put("끝 여섯 장과 원본의 색 비율 차이", round(late, 2), "0.25 이하", late / 0.25 - 1)
    for name, (lows, highs) in spec["marks"].items():
        was, now = marked(original, lows, highs), np.mean([marked(a, lows, highs) for a in clip])
        share = float(now / max(1.0, was))
        if was >= 8:
            put(name, round(share, 2), f"원본의 0.5~2배(원본 {was}점)", max(0.5 / max(share, 0.01), share / 2) - 1)

    jumps = [1 - like(a, b) for a, b in zip(clip, clip[1:])]
    most = 0.5 if "strike" in motion else 0.35
    put("한 장 사이 가장 큰 변화", round(max(jumps), 2), f"{most} 이하(영상 {jumps.index(max(jumps)) + 1}번째 장)", max(jumps) / most - 1)
    moved, least = max(1 - like(a, original) for a in clip), 0.05 if around else 0.12
    put("원본 자세에서 가장 멀리 간 정도", round(moved, 2), f"{least} 이상(안 움직인 영상을 거른다)", 1 - moved / least)
    held = sum(j < 0.004 for j in jumps) / len(jumps)
    put("멈춰 있는 장의 비율", round(held, 2), "0.5 이하", held / 0.5 - 1)
    if returns:
        last, least = like(clip[-1], original), 0.8
        put("끝 장이 원본 자세로 돌아온 정도", round(last, 2), f"{least} 이상", 1 - last / least)
    if around:
        seam = 1 - like(clip[-2], clip[0])
        put("되풀이 이음매", round(seam, 2), "0.2 이하", seam / 0.2 - 1)

    centre, room = middle(original), motion.get("room", 14 if around else 55)
    drift = max(max(abs(x - centre[0]), abs(y - centre[1])) for x, y in map(middle, clip))
    put("몸 가운데가 원본에서 벗어난 거리", round(drift, 1), f"{room}점 이하", drift / room - 1)
    if motion.get("ground", spec["ground"]):
        sink = max(abs(lowest(a) - lowest(original)) for a in clip)
        put("발 높이가 원본에서 벗어난 거리", sink, "10점 이하", sink / 10 - 1)
    bits, usual = max(loose(a) for a in clip), loose(original)
    put("몸에서 떨어진 조각", bits, f"{usual + 3}개 이하(원본 {usual})", bits / (usual + 3) - 1)
    edge = max(int((a[0, :, 3] > 0).sum() + (a[-1, :, 3] > 0).sum() + (a[:, 0, 3] > 0).sum() + (a[:, -1, 3] > 0).sum()) for a in clip)
    put("화면 끝에 닿은 점", edge, "12점 이하", edge / 12 - 1)
    return out


# ---- the round of tries

def best_of(tries):
    good = [t for t in tries if t.get("eye") == "ok"]
    return good[-1] if good else max(tries, key=lambda t: (not t["faults"] and "eye" not in t, t["mark"] - (0.3 if t.get("eye") else 0)))


def standing(tries):
    """합격 / 눈 점검 / 다시 / 다 씀 / 아직."""
    if not tries:
        return "아직"
    if any(t.get("eye") == "ok" for t in tries):
        return "합격"
    if not tries[-1]["faults"] and "eye" not in tries[-1]:
        return "눈 점검"
    return "다 씀" if len(tries) >= MOST else "다시"


def publish(boss, motion):
    """The best try so far to pick/: a run cut short leaves something to push."""
    tries = tries_of(boss, motion["id"])
    if not tries:
        return
    best = best_of(tries)
    here = os.path.join(folder(boss), "tries", motion["id"], str(best["try"]))
    there = os.path.join(folder(boss), "pick", motion["id"])
    for t in tries[:-1]:        # A clip's own frames are some 50 MB a try: only the best one's and the last one's stay.
        if t is not best:
            for part in "abcdefgh":
                shutil.rmtree(os.path.join(os.path.dirname(here), str(t["try"]), part), ignore_errors=True)
    if os.path.isdir(here):
        shutil.rmtree(there, ignore_errors=True)
        for part in (FACES[motion["angle"]], "whole"):
            if os.path.isdir(os.path.join(here, part)):
                shutil.copytree(os.path.join(here, part), os.path.join(there, part))
        for name in ("sheet.png", "check.json", "prompt.txt"):
            shutil.copy(os.path.join(here, name), there)


def results(boss, show=True):
    spec, path = spec_of(boss), os.path.join(folder(boss), "results.json")
    old, out = read(path, {}), {}
    for motion in spec["motions"]:
        tries = tries_of(boss, motion["id"])
        if tries:
            state, best = standing(tries), best_of(tries)
            out[motion["id"]] = {"title": motion["title"], "state": {"다 씀": "모자람"}.get(state, state), "picked": best["try"],
                                 "missing": best["faults"] + ([best["eye"]] if best.get("eye", "ok") != "ok" else []), "tries": tries}
        elif motion["id"] in old:
            out[motion["id"]] = old[motion["id"]]       # From another computer, or tries/ was cleared.
        else:
            out[motion["id"]] = {"title": motion["title"], "state": "아직"}
    write(path, out)
    if show:
        print(f"\n{spec['title']} ({boss})")
        for k, v in out.items():
            print(f"  {v['state']:<5} {k:<14} {v['title']}", f"- {len(v['tries'])}번, 고른 것 {v['picked']}번 {', '.join(v['missing'])}" if "tries" in v else "")
        looks = [k for k, v in out.items() if v["state"] == "눈 점검"]
        if looks:
            print("  sheet.png·side.gif를 열어 보고 accept나 reject:", ", ".join(looks))


def run(boss, only, cell, once):
    spec = spec_of(boss)
    for angle in spec["angles"]:
        concept(boss, spec, angle)      # First of all: without the concept pictures nothing is made.
    for motion in spec["motions"]:
        name = motion["id"]
        if only and name not in only:
            continue
        ladder = WAYS[motion["way"]]
        done = read(os.path.join(folder(boss), "results.json"), {}).get(name, {})
        tries = tries_of(boss, name) or done.get("tries", [])
        while standing(tries) in ("아직", "다시"):
            how, length, seed = ladder[len(tries)]
            try:
                tries.append(one(boss, spec, motion, len(tries) + 1, how, length, seed, cell or spec["cell"]))
            except (SystemExit, OSError) as error:
                # The server gave up (out of memory, gone): no try is used up, and the next motion may still fit.
                print(f"{boss} {name}: 만들지 못했다({error}). 이 동작은 건너뛰고, 다음 run이 이어서 만든다", flush=True)
                break
            keep(boss, name, tries)
            publish(boss, motion)
            results(boss, False)
            if once:
                break
    results(boss)


def look(boss, name, good, word):
    motion = next(m for m in spec_of(boss)["motions"] if m["id"] == name)
    tries = tries_of(boss, name)
    if not tries:
        sys.exit("아직 만든 것이 없다")
    if good:
        picked = tries[int(word) - 1] if word else best_of(tries)
        picked["eye"] = "ok"
    else:
        tries[-1]["eye"] = "눈: " + word
    keep(boss, name, tries)
    publish(boss, motion)
    results(boss)


def check():
    import comfy, wan_motion
    try:
        info = comfy.call("/object_info")
    except Exception as error:
        sys.exit(f"ComfyUI가 {comfy.HOST}에서 답하지 않는다: {error}")
    missing = []
    for node in wan_motion.graph("a", "b", "", 49, 1).values():
        kind = info.get(node["class_type"])
        if kind is None:
            missing.append("노드 " + node["class_type"])
            continue
        for key in ("unet_name", "lora_name", "clip_name", "vae_name"):
            if key in node["inputs"]:
                wants = {**kind["input"].get("required", {}), **kind["input"].get("optional", {})}[key]
                have = wants[0] if isinstance(wants[0], list) else wants[1].get("options", [])
                if node["inputs"][key] not in have:
                    missing.append("모델 " + node["inputs"][key])
    for boss in BOSSES:
        for angle in spec_of(boss)["angles"]:
            try:
                concept(boss, spec_of(boss), angle)
            except NoConcept as error:
                missing.append(str(error))
    print("모자란 것: " + ", ".join(missing) if missing else "준비됨: ComfyUI, 노드, 모델, 시안 원본")
    if missing:
        sys.exit(1)


def source(boss):
    """Fetches the concept pictures and writes source/still_<angle>.png: the first still each clip starts from."""
    spec = spec_of(boss)
    for angle in spec["angles"]:
        path = concept(boss, spec, angle)
        picture = posed(boss, spec, angle, spec["cell"])
        out = still(picture, KEYS[spec["key"]], os.path.join(folder(boss), "source", f"still_{angle}.png"))
        x0, y0, x1, y1 = picture.getbbox()
        print(f"{spec['title']} {angle}: {path}\n  첫 그림 {out} {picture.width}x{picture.height}, 몸 {x1 - x0}x{y1 - y0}")


def main(argv):
    options, plain, i = {}, [], 0
    while i < len(argv):
        if argv[i] == "--cell":
            options["cell"] = int(argv[i + 1])
            i += 1
        elif argv[i] == "--once":
            options["once"] = True
        else:
            plain.append(argv[i])
        i += 1
    what = plain[0] if plain else ""
    if what == "check":
        return check()
    if len(plain) < 2 or plain[1] not in BOSSES + ("all",):
        sys.exit(f"boss_video.py source|run|state {'|'.join(BOSSES)}|all, 자세한 쓰임은 파일 머리글")
    bosses = BOSSES if plain[1] == "all" else (plain[1],)
    if what in ("run", "source"):
        stopped = []
        for boss in bosses:
            try:
                if what == "source":
                    source(boss)
                else:
                    run(boss, plain[2].split(",") if len(plain) > 2 else None, options.get("cell"), options.get("once", False))
            except NoConcept as error:
                stopped.append(str(error))
        if stopped:
            sys.exit("\n".join(stopped))
    elif what == "state":
        for boss in bosses:
            results(boss)
    elif what == "accept":
        look(bosses[0], plain[2], True, plain[3] if len(plain) > 3 else None)
    elif what == "reject":
        look(bosses[0], plain[2], False, " ".join(plain[3:]) or "까닭 없음")
    else:
        sys.exit("무엇을? source, run, state, accept, reject, check")


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    main(sys.argv[1:])
