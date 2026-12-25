# Flatten the grey background of a generated concept: keep the one big creature (and nothing that floats apart from it)
# and paint everything else one plain grey. The edit model sometimes leaves blotches around the creature.
#   python -I clean_bg.py <in.png> <out.png> [keepgrey]   (keepgrey: the creature itself has grey parts, such as wings)
import sys
import numpy as np
from PIL import Image
from scipy import ndimage

im = np.array(Image.open(sys.argv[1]).convert("RGB")).astype(int)
# The creature is outlined in near black or strongly coloured; blotches and shadows are mid greys.
sat = im.max(2) - im.min(2)
ink = (im.max(2) < (110 if "keepgrey" in sys.argv else 75)) | (sat > 40)
ink = ndimage.binary_closing(ink, iterations=2)
lab, n = ndimage.label(ink, structure=np.ones((3, 3)))
size = ndimage.sum(ink, lab, range(1, n + 1))
body = lab == (1 + int(np.argmax(size)))
# An enclosed hole stays creature when it is small (teeth, claws) or tinted (a pale belly); a big plain grey one is a gap.
holes = ndimage.binary_fill_holes(body) & ~body
hl, hn = ndimage.label(holes)
for i, a in enumerate(ndimage.sum(holes, hl, range(1, hn + 1)), 1):
    if a < 900 or np.median(sat[hl == i]) > 14:
        body |= hl == i
# Shadow and blotch that cling to the outside of the feet: plain mid grey that reaches the background without an outline.
grey = body & (sat < 22) & (im.max(2) > (150 if "keepgrey" in sys.argv else 62))
gl, gn = ndimage.label(grey)
edge = ndimage.binary_dilation(~body, iterations=2)
body &= ~np.isin(gl, np.setdiff1d(np.unique(gl[edge & grey]), [0]))
body &= ndimage.binary_dilation(ndimage.binary_opening(body, iterations=1), iterations=1)
lab, n = ndimage.label(body)
body = lab == (1 + int(np.argmax(ndimage.sum(body, lab, range(1, n + 1)))))
# White claws sit outside the ink: keep bright pixels that touch it in a solid patch, not specks of blotch.
near = ndimage.binary_opening(ndimage.binary_dilation(body, iterations=6) & (im.min(2) > 242), iterations=2)
out = np.full_like(im, 0) + np.array([216, 218, 220])
keep = body | near
out[keep] = im[keep]
Image.fromarray(out.astype("uint8")).save(sys.argv[2])
