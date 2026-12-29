# Clean the smile lines and folds a face edit drew beside a young person's mouth (Docs/NpcPortraits.md, the owner's
# wish on 2026-11-29: no lines at the mouth when smiling, no folds beside the nose when angry). Inside each box (in
# the 1024 picture, beside the mouth, never over it) the line art darker than the skin there is painted over from the
# skin around it (OpenCV inpainting). A box ending in "soft" takes instead the shading under an eye (the owner's wish:
# it ages a face), skin only a little darker; "small" only the small strokes standing alone (wrinkles), sparing the
# eyes, nose and mouth, "eye" both, sparing the eyes, and "all" everything in it (a pale tear not asked for). The boxes are picked by eye for each picture (unline.json).
#   python -I unline.py <in.png> <out.png> x0,y0,x1,y1 [x0,y0,x1,y1 ...]
#   python -I unline.py --list <unline.json> <faces_dir>      (each "<id>_<face>": [[x0,y0,x1,y1], ...], in place)
import json, os, sys
import cv2
import numpy as np

DARK = int(os.environ.get("DARK", "38"))  # how much darker than the box's skin a pixel must be to count as a line
SOFT = int(os.environ.get("SOFT", "60"))  # a "soft" box (shading under the eyes) takes skin up to so much darker...
SOFT_HUE = int(os.environ.get("SOFT_HUE", "8"))  # ...and of a hue this close to the skin's (OpenCV's 0-180 scale)
LINE = int(os.environ.get("LINE", "80"))  # "small"/"eye" boxes: line art is darker than this (freckles are not)
SMALL = int(os.environ.get("SMALL", "220"))  # a stroke of fewer pixels than this, standing alone, is a wrinkle


def strokes(lum, hsv, box):
    # The dark line art in a box split in two: wrinkles (small strokes of their own, under SMALL pixels, lying on skin)
    # and the rest. A pupil, a lash or a glint is small too but lies on an eye's white or iris, not on skin, and stays.
    # The rest is grown by a few pixels, and with what it encloses (an eye) kept safe from the shading.
    x0, y0, x1, y1 = box[:4]
    dark = (lum < LINE).astype(np.uint8)
    n, labels, stats, _ = cv2.connectedComponentsWithStats(dark, connectivity=8)
    area = stats[:, cv2.CC_STAT_AREA]
    part = lum[y0:y1, x0:x1]
    h, sat = hsv[y0:y1, x0:x1, 0].astype(np.int16), hsv[y0:y1, x0:x1, 1]
    bright = part >= np.percentile(part, 80) - 3
    skin_hue = np.median(h[bright])
    skinlike = np.zeros(lum.shape, bool)
    skinlike[y0:y1, x0:x1] = (np.minimum(np.abs(h - skin_hue), 180 - np.abs(h - skin_hue)) <= 10) & (sat > 35) & (part >= LINE)
    small = np.zeros(lum.shape, np.uint8)
    for k in np.unique(labels[y0:y1, x0:x1]):
        if k == 0 or area[k] >= SMALL:
            continue
        sx, sy, sw, sh = stats[k, :4]
        a0, b0, a1, b1 = max(sx - 6, 0), max(sy - 6, 0), sx + sw + 6, sy + sh + 6
        comp = (labels[b0:b1, a0:a1] == k).astype(np.uint8)
        ring = (cv2.dilate(comp, np.ones((3, 3), np.uint8), iterations=4) > 0) & (cv2.dilate(comp, np.ones((3, 3), np.uint8), iterations=1) == 0)
        if ring.any() and skinlike[b0:b1, a0:a1][ring].mean() >= 0.6:
            small[b0:b1, a0:a1][comp > 0] = 255
    big = ((labels > 0) & (area[labels] >= SMALL)).astype(np.uint8)
    filled = big.copy()
    contours, _ = cv2.findContours(big, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    for c in contours:
        if cv2.contourArea(c) < 40000:   # an eye, not the whole head's outline
            cv2.drawContours(filled, [cv2.convexHull(c)], -1, 1, -1)
    return small, cv2.dilate(filled, np.ones((3, 3), np.uint8), iterations=3)


def clean(im, boxes):
    out = im.copy()
    lum = cv2.cvtColor(im, cv2.COLOR_BGR2GRAY).astype(np.int16)
    mask = np.zeros(lum.shape, np.uint8)
    # Shading is painted over flat with the skin's own colour (inpainting from the edges would pull in the dark of
    # the eye lines next to it and leave a bruise); lines are inpainted.
    flat = out.astype(np.float32)
    shaded = np.zeros(lum.shape, np.float32)
    hsv = cv2.cvtColor(im, cv2.COLOR_BGR2HSV)
    hue = hsv[..., 0].astype(np.int16)
    for box in boxes:
        x0, y0, x1, y1 = box[:4]
        part = lum[y0:y1, x0:x1]
        if len(box) > 4 and box[4] == "soft":
            # A soft shade under the eyes: skin a little darker, of the skin's own hue. Line art (much darker) and hair
            # (another hue) are left alone.
            skin = np.percentile(part, 80)
            h = hue[y0:y1, x0:x1]
            skin_hue = np.median(h[part >= skin - 3])
            near = np.minimum(np.abs(h - skin_hue), 180 - np.abs(h - skin_hue)) <= SOFT_HUE
            shade = (part < skin - 5) & (part > skin - SOFT) & near
            paint(flat, shaded, im, box, shade, part >= skin - 3)
        elif len(box) > 4 and box[4] == "all":
            mask[y0:y1, x0:x1] = 255
        elif len(box) > 4 and box[4] in ("small", "eye"):
            # Wrinkles drawn as small strokes of their own (crow's feet, lines under an eye or beside a smile, the dots
            # of lower lashes); the eyes, nose, mouth and face lines are long connected strokes and stay, even inside
            # the box. "eye" also takes the soft shading there, away from the eyes themselves.
            small, big = strokes(lum, hsv, box)
            mask[y0:y1, x0:x1] |= small[y0:y1, x0:x1]
            if box[4] == "eye":
                skin = np.percentile(part, 80)
                h = hue[y0:y1, x0:x1]
                skin_hue = np.median(h[part >= skin - 3])
                near = np.minimum(np.abs(h - skin_hue), 180 - np.abs(h - skin_hue)) <= SOFT_HUE
                shade = (part < skin - 5) & (part > skin - SOFT) & near & (big[y0:y1, x0:x1] == 0)
                paint(flat, shaded, im, box, shade, (part >= skin - 3) & near)
        else:
            skin = np.median(part)
            mask[y0:y1, x0:x1] |= np.where(part < skin - DARK, 255, 0).astype(np.uint8)
    soft = cv2.GaussianBlur(np.clip(cv2.dilate(shaded, np.ones((3, 3), np.uint8)), 0, 1), (5, 5), 0)[..., None]
    out = (flat * soft + out.astype(np.float32) * (1 - soft)).round().astype(np.uint8)
    mask = cv2.dilate(mask, np.ones((3, 3), np.uint8), iterations=2)
    return cv2.inpaint(out, mask, 6, cv2.INPAINT_TELEA)


def paint(flat, shaded, im, box, shade, skin_px):
    x0, y0, x1, y1 = box[:4]
    region = im[y0:y1, x0:x1]
    colour = np.median(region[skin_px], axis=0) if skin_px.any() else np.median(region.reshape(-1, 3), axis=0)
    flat[y0:y1, x0:x1][shade] = colour
    shaded[y0:y1, x0:x1][shade] = 1


def read(path):
    return cv2.imdecode(np.fromfile(path, np.uint8), cv2.IMREAD_COLOR)   # Windows paths with Hangul


def write(path, im):
    cv2.imencode(".png", im)[1].tofile(path)


def main():
    if sys.argv[1] == "--list":
        boxes = json.load(open(sys.argv[2], encoding="utf-8"))
        for name, bs in boxes.items():
            path = os.path.join(sys.argv[3], name + ".png")
            write(path, clean(read(path), bs))
            print(name, len(bs))
        return
    im = read(sys.argv[1])
    boxes = [[int(v) if v.lstrip("-").isdigit() else v for v in b.split(",")] for b in sys.argv[3:]]
    write(sys.argv[2], clean(im, boxes))


if __name__ == "__main__":
    main()
