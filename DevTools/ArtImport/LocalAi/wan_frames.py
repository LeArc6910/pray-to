# Frames of a clip on a flat green or magenta key -> game pixels (Docs/MotionVideo.md, 2026-12-02). Each <cell>
# by <cell> block of a frame is one game pixel: the key is unmixed from it (the green above the other channels is the
# key's share, so a soft edge keeps the body's own colour), it stays if the body covers half of it, and it takes the
# nearest of the colours the old frames use. Loose specks go.
#   python -I wan_frames.py <cell> <palette png folder> <out_dir> <frame.png> [<frame.png> ...]
import glob, os, sys
import numpy as np
from PIL import Image
from scipy import ndimage


def unmix(rgb, key):
    """Cover (0..1) of the body and its colour, the key's share taken out. The key is green (green over red and blue)
    or magenta (red and blue over green), told by the key colour itself."""
    if key[1] >= min(key[0], key[2]):
        spill, most = rgb[..., 1] - np.maximum(rgb[..., 0], rgb[..., 2]), key[1] - max(key[0], key[2])
    else:
        spill, most = np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1], min(key[0], key[2]) - key[1]
    share = np.clip(spill / max(1.0, most), 0, 1)
    cover = 1 - share
    body = np.where(cover[..., None] > 0.05, (rgb - share[..., None] * key) / np.maximum(cover[..., None], 0.05), 0)
    return cover, np.clip(body, 0, 255)


def convert(path, cell, palette):
    rgb = np.asarray(Image.open(path).convert("RGB"), float)
    edge = np.concatenate([rgb[:4].reshape(-1, 3), rgb[-4:].reshape(-1, 3), rgb[:, :4].reshape(-1, 3), rgb[:, -4:].reshape(-1, 3)])
    cover, body = unmix(rgb, np.median(edge, axis=0))
    h, w = rgb.shape[0] // cell, rgb.shape[1] // cell
    blocks = lambda a: a[:h * cell, :w * cell].reshape(h, cell, w, cell, -1).transpose(0, 2, 1, 3, 4).reshape(h, w, cell * cell, -1)
    c, b = blocks(cover[..., None])[..., 0], blocks(body)
    solid = c.mean(-1) >= 0.5
    # The middle of the block's colours, the covered ones only, so an edge does not grey.
    weight = np.where(c > 0.6, 1.0, 1e-3)
    mean = (b * weight[..., None]).sum(2) / weight.sum(2)[..., None]
    near = ((b - mean[:, :, None]) ** 2).sum(-1) + (c <= 0.6) * 1e9
    colour = np.take_along_axis(b, near.argmin(-1)[..., None, None].repeat(3, -1), 2)[:, :, 0]
    snapped = np.zeros((h, w, 3))
    snapped[solid] = palette[((colour[solid][:, None] - palette[None]) ** 2 * np.array([0.3, 0.59, 0.11])).sum(-1).argmin(-1)]
    labels, n = ndimage.label(solid, np.ones((3, 3)))
    sizes = ndimage.sum(solid, labels, range(1, n + 1))
    for i, s in enumerate(sizes):
        if s < 12:
            solid[labels == i + 1] = False
    return np.dstack([np.where(solid[..., None], snapped, 0), solid * 255]).astype(np.uint8)


if __name__ == "__main__":
    cell, pal_dir, out = int(sys.argv[1]), sys.argv[2], sys.argv[3]
    os.makedirs(out, exist_ok=True)
    seen = {}
    for p in glob.glob(os.path.join(pal_dir, "*.png")):
        a = np.asarray(Image.open(p).convert("RGBA")).reshape(-1, 4)
        u, n = np.unique(a[a[:, 3] == 255][:, :3], axis=0, return_counts=True)
        for colour, k in zip(map(tuple, u), n):
            seen[colour] = seen.get(colour, 0) + int(k)
    palette = np.array([c for c, k in seen.items() if k >= 30], float)
    print(len(palette), "colours")
    for p in sys.argv[4:]:
        Image.fromarray(convert(p, cell, palette)).save(os.path.join(out, os.path.basename(p)))
