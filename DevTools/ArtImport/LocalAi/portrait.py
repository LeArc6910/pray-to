# A painted talk portrait into the game (Docs/NpcPortraits.md, 2026-11-29): the six faces of one person (1024 pictures
# from comfy.py t2i and edit, named <id>_<expression>.png) get their flat background cleared and are cut to the drawn
# portrait's shape (PortraitArt 42 by 52) at 6 times its size, 252 by 312, all six by the neutral face's box so the
# head never jumps when the face changes. The head is near the top and the bust runs off the bottom. The calmer faces of
# 2026-12-29 have a new neutral face too, drawn from the first one, so the body and the box are still the first's: PLAIN
# names its folder.
#   [PLAIN=out/an_faces] python -I portrait.py <in_dir> <out_dir> <id> [<id> ...]
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

W, H = 42 * 6, 52 * 6
FACES = ["neutral", "happy", "surprised", "angry", "sad", "thinking",
         "smile", "proud", "nostalgic", "pity", "wistful", "awkward", "resolute", "playful", "anxious", "tears"]
TOL = int(os.environ.get("TOL", "26"))       # how far from the background's colour still counts as background
HOLES = int(os.environ.get("HOLES", "4000"))  # flat background shut in by the body (under an arm) of at least so many pixels
NECK = float(os.environ.get("NECK", "0.62"))  # a change must reach above this share of the body's height to be the face's
BOX = int(os.environ.get("BOX", "960"))      # how tall the cut is in the 1024 picture: the same for everyone, so heads match


def load(path):
    return np.asarray(Image.open(path).convert("RGB")).astype(np.int16)


def only_the_face(edit, plain, mask):
    # The edit may also move a hand or add one (clasped before the chest, raised to the chin). Only what it changed that
    # reaches up to the head is kept; everything else is the plain picture's, so the body is the same in all six faces.
    ys = np.nonzero(mask)[0]
    neck = ys.min() + (ys.max() - ys.min()) * NECK
    changed = np.abs(edit - plain).max(axis=2) > 40
    changed = ndimage.binary_closing(changed, iterations=3)
    parts, n = ndimage.label(changed)
    keep = np.zeros(changed.shape, bool)
    for k, sl in enumerate(ndimage.find_objects(parts), 1):
        if sl is not None and sl[0].start < neck:
            keep |= parts == k
    keep = ndimage.binary_dilation(keep, iterations=6)
    soft = np.asarray(Image.fromarray((keep * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3))) / 255.0
    return (edit * soft[..., None] + plain * (1 - soft[..., None])).round().astype(np.int16)


def cut(im, pid=None):
    small = CROPS.get(pid, {}).get("holes")
    holes = small or HOLES
    border = np.concatenate([im[:8].reshape(-1, 3), im[-8:].reshape(-1, 3), im[:, :8].reshape(-1, 3), im[:, -8:].reshape(-1, 3)])
    bg = np.median(border, axis=0)
    near = np.abs(im - bg).max(axis=2) < TOL
    labels, n = ndimage.label(near)
    edge = set(np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]]))) - {0}
    flat = np.abs(im - bg).max(axis=2) < 5
    gone = np.zeros(near.shape, bool)
    sizes = ndimage.sum(near, labels, range(n + 1))
    for k in range(1, n + 1):
        part = labels == k if (k in edge or sizes[k] >= holes) else None
        # A shut-in hole must be the background itself (flat), not a pale beard or shirt of a like colour.
        if part is not None and (k in edge or flat[part].mean() > (0.3 if small else 0.995)):
            if small and k not in edge:
                # A small gap (between a lock of hair and the shoulder) goes with the white rim the picture has there.
                part = ndimage.binary_dilation(part, iterations=14, mask=part | (im.min(axis=2) > 200))
            gone |= part
    # Specks of the background's noise go, so they do not widen the box (a sweat drop or a tear beside the head stays).
    body, m = ndimage.label(~gone)
    sizes = ndimage.sum(~gone, body, range(m + 1))
    for k in range(1, m + 1):
        if sizes[k] < 300:
            gone |= body == k
    alpha = np.where(gone, 0, 255).astype(np.uint8)
    # Soften the cut by a pixel: the line art's own dark edge stays, the grey fringe goes.
    alpha = np.asarray(Image.fromarray(alpha).filter(ImageFilter.MinFilter(3)))
    rgba = np.dstack([im.astype(np.uint8), alpha])
    return Image.fromarray(rgba, "RGBA"), ~gone


CROPS = {}   # per person: {"box": height, "top": y, "cx": x, "holes": the least shut-in background to clear} where the picture's own framing needs it (portrait_crops.json)


def box_of(mask, pid=None):
    ys, xs = np.nonzero(mask)
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    # Across: the middle of the head (the top third of the body), so a staff or a hammer at one side does not push it;
    # thin things (a spear, a staff) are opened away first.
    body = ndimage.binary_opening(mask, iterations=14)
    bys, bxs = np.nonzero(body if body.any() else mask)
    top = bys < bys.min() + (bys.max() - bys.min()) / 3
    cx = (bxs[top].min() + bxs[top].max()) / 2
    over = CROPS.get(pid, {})
    h = over.get("box", BOX)
    w = h * W / H
    cx = over.get("cx", cx)
    # From just above the top of the head (a crown, horns, a hat brim) down: a bust that fills the picture is cut at
    # the chest and at its sides rather than its head.
    top = over.get("top", y0 - h * 0.02)
    return int(round(cx - w / 2)), int(round(top)), int(round(cx + w / 2)), int(round(top + h))


def main():
    src, out, ids = sys.argv[1], sys.argv[2], sys.argv[3:]
    os.makedirs(out, exist_ok=True)
    crops = os.path.join(os.path.dirname(os.path.abspath(__file__)), "drafts_2026-11-29", "portrait_crops.json")
    if os.path.exists(crops):
        CROPS.update(json.load(open(crops, encoding="utf-8")))
    for pid in ids:
        first = os.environ.get("PLAIN", src)
        plain = load(os.path.join(first, f"{pid}_neutral.png"))
        _, mask = cut(plain, pid)
        box = box_of(mask, pid)
        for face in FACES:
            path = os.path.join(src, f"{pid}_{face}.png")
            if not os.path.exists(path):
                continue
            whole = plain if face == "neutral" and first == src else only_the_face(load(path), plain, mask)
            im, _ = cut(whole, pid)
            # A gap cleared in the plain picture stays cleared, though an edit left its white a little uneven.
            pale = (whole.min(axis=2) > 190) & ndimage.binary_erosion(~mask, iterations=2)
            im.putalpha(Image.fromarray(np.where(pale, 0, np.asarray(im)[..., 3]).astype(np.uint8)))
            # Premultiplied while shrinking, so the cleared background's colour does not bleed into the edge.
            pic = im.crop(box).convert("RGBa").resize((W, H), Image.LANCZOS).convert("RGBA")
            pic.save(os.path.join(out, f"{pid}_{face}.png"), optimize=True)
        print(pid, box)


if __name__ == "__main__":
    main()
