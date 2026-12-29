# Give a grey iris the brown of the other faces (an edit sometimes changes a person's eye colour): inside each circle
# the grey, mid-dark pixels take the colour, a little darker than they were; the pupil, the glint and the eye's white stay.
#   python -I iris.py <in.png> <out.png> <r,g,b> x,y,radius [x,y,radius ...]
import sys
import numpy as np
from PIL import Image

src, dst, colour = sys.argv[1:4]
a = np.asarray(Image.open(src).convert("RGB")).astype(np.float32)
c = np.array([float(v) for v in colour.split(",")])
lum = a @ np.array([.299, .587, .114])
sat = a.max(-1) - a.min(-1)
yy, xx = np.mgrid[:a.shape[0], :a.shape[1]]
for circle in sys.argv[4:]:
    x, y, r = map(float, circle.split(","))
    m = ((xx - x) ** 2 + (yy - y) ** 2 <= r * r) & (lum > 28) & (lum < 150) & (sat < 32)
    a[m] = np.clip(c / (c @ np.array([.299, .587, .114])) * lum[m][:, None] * 0.75, 0, 255)
Image.fromarray(a.round().astype(np.uint8)).save(dst)
