# How a big boss's clip lies on the scene (boss_video.py calls this; nothing here films or judges).
# Numbers are the scene's pictures, sixteen a second from its beginning. In motions.json:
#   "from", "to"      the stretch the clip covers
#   "strike"          the picture the blow lands on: the clip's quickest moment goes there
#   "beats"           [{"from", "to", "strike", "of"}, ...] instead of one stretch. Without "of" the whole clip is laid there, so a
#                     boss that strikes three times moves three times. With "of" only that clip of a "long" chain (0 the first).
#                     Between two beats the last picture stays.
#   "rest"            true: after a beat that ends in the resting pose the body breathes on, with the pictures of pick/idle, up to
#                     the next beat or "until". Without pick/idle it stands still as before.
#   "until"           the last picture laid
#   "under"           [begins to sink, gone, begins to rise, all out]: let down behind the water's edge at its feet, empty between
import glob, os
import numpy as np
from PIL import Image

LEAST = 8           # A shorter pause is not worth breathing in.


def beats_of(motion):
    return motion.get("beats") or [{k: motion[k] for k in ("from", "to", "strike") if k in motion}]


def pace(motion, n, quick):
    """The clip's frame for each picture from "from" to "to". Within a beat the ends meet, the blow lands when the game's does,
    and between them the clip runs at its own even pace. quick: how much changes from each of the n frames to the next."""
    out, start = [], motion["from"]
    for beat in beats_of(motion):
        first, last = (motion["cuts"][beat["of"]], motion["cuts"][beat["of"] + 1]) if "of" in beat else (0, n - 1)
        span, long = beat["to"] - beat["from"], last - first
        pins = {0: first, span: last}
        if "strike" in beat:
            low, high = first + (long + 1) // 6, first + (long + 1) * 9 // 10
            pins[beat["strike"] - beat["from"]] = low + int(np.argmax(quick[low:high])) + 1
        knots = sorted(pins)
        out = out[:beat["from"] - start]
        out += out[-1:] * (beat["from"] - start - len(out))
        out += [round(np.interp(i, knots, [pins[k] for k in knots])) for i in range(span + 1)]
    return out


def pauses(motion):
    """(first, last, whether a beat follows) of each stretch in which the body only breathes."""
    if not motion.get("rest"):
        return []
    beats, out = beats_of(motion), []
    last = len(motion.get("parts", [0])) - 1
    home = set(motion.get("home", [])) | {last}
    for beat, then in zip(beats, beats[1:] + [None]):
        first, end = beat["to"] + 1, then["from"] - 1 if then else motion.get("until", motion["to"])
        if beat.get("of", last) in home and end - first + 1 >= LEAST:
            out.append((first, end, then is not None))
    return out


def breaths(count, period, returns):
    """Which picture of the breathing for each of count pictures. When a beat follows it comes back to where it began."""
    if not returns:
        return [(i + 1) % period for i in range(count)]
    if count < 0.7 * period:            # Half a breath, and the same way back.
        return [min(i + 1, count - i) for i in range(count)]
    turns = max(1, round(count / period))
    return [round((i + 1) * turns * period / (count + 1)) % period for i in range(count)]


def sink(picture, share, floor):
    """The body let down by a share of its height, nothing to be seen of it under row floor."""
    if share <= 0:
        return picture
    out, rows = np.zeros_like(picture), np.nonzero(picture[..., 3].any(1))[0]
    if share < 1 and len(rows) and rows[0] <= floor:
        down = round(share * (floor + 1 - rows[0]))
        out[down:floor + 1] = picture[:floor + 1 - down]
    return out


def seen(motion, made, floor):
    """number -> the picture on the clip's canvas."""
    turn, around = made[:-1] if motion["way"] == "round" else made, motion["way"] == "round"
    out = {}
    for n in range(motion["from"], motion.get("until", motion["to"]) + 1):
        i = n - motion["from"]
        out[n] = turn[i % len(turn)] if around else turn[min(i, len(turn) - 1)]
        if "under" in motion:
            out[n] = sink(out[n], float(np.interp(n, motion["under"], [0, 1, 1, 0])), floor)
    return out


def drawn(file):
    """Is this a picture, and not the few lines LFS leaves where it has not fetched one?"""
    with open(file, "rb") as f:
        return f.read(4) == b"\x89PNG"


def lay(spec, motion, pictures, here, way, idle):
    """<way>/<clip>_<nnn>.png on the game's canvas, and whole/ the same uncut when the canvas is as large as the page and the
    page cuts something off."""
    want = spec["angles"][motion["angle"]]
    x, y = (at - place for at, place in zip(want["at"], want["place"]))
    (w, h), (wide, high) = spec["canvas"], spec["page"]
    left, top, right, foot = max(0, -x), max(0, -y), min(w, wide - x), min(h, high - y)
    inside = np.zeros((h, w), bool)
    inside[top:foot, left:right] = True
    whole = (w, h) == (wide, high) and any((a[..., 3] > 0)[~inside].any() for a in pictures.values())
    for part in [way] + ["whole"] * whole:
        os.makedirs(os.path.join(here, part))
    named = lambda part, n: os.path.join(here, part, f"{motion['clip']}_{n:03d}.png")
    for n, a in pictures.items():
        page = np.zeros((high, wide, 4), np.uint8)
        page[y + top:y + foot, x + left:x + right] = a[top:foot, left:right]
        Image.fromarray(page).save(named(way, n), optimize=True)
        if whole:
            Image.fromarray(a).save(named("whole", n), optimize=True)
    breath = next(m for m in spec["motions"] if m["id"] == "idle")
    have = {int(os.path.basename(f)[-7:-4]): f for f in glob.glob(os.path.join(idle, way, breath["clip"] + "_*.png")) if drawn(f)}
    period = breath["to"] - breath["from"]
    if breath["angle"] != motion["angle"] or any(breath["from"] + i not in have for i in range(period)):
        if pauses(motion):
            print(f"  {motion['id']}: pick/idle의 {way} 장이 없어(만들지 않았거나 git lfs pull 전) 쉬는 동안 멈춰 있다")
        return
    for first, last, returns in pauses(motion):
        for n, i in zip(range(first, last + 1), breaths(last - first + 1, period, returns)):
            Image.open(have[breath["from"] + i]).save(named(way, n), optimize=True)
            if whole:               # The breathing fits on the page; the film takes the page's picture where there is no other.
                os.remove(named("whole", n))
