# A game frame -> the still a motion clip starts from or ends on (Docs/MotionVideo.md): the frame <cell> times as big on a
# SIZE square of flat green, in the middle across and its last row <foot> game pixels above the bottom. Every still of one
# clip must come from frames of one size. Prints where the game frame's corner lands in the pixels wan_frames.py gives back
# (below zero: that much of the frame is cut off), so the new frames can be laid over the old ones.
#   python -I wan_key.py <cell> <foot> <out.png> <frame.png>      (SIZE=640, KEY=green or magenta)
import os, sys
from PIL import Image

# The key: green, or magenta (KEY=magenta) for a body with green in it, such as moss.
KEY = {"green": (0, 177, 64), "magenta": (255, 0, 255)}[os.environ.get("KEY", "green")]
SIZE = int(os.environ.get("SIZE", "640"))

if __name__ == "__main__":
    cell, foot, out, src = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3], sys.argv[4]
    if SIZE % cell or SIZE % 16:
        sys.exit(f"SIZE {SIZE} must be a multiple of 16 and of the cell {cell}")
    im = Image.open(src).convert("RGBA")
    side = SIZE // cell
    x, y = (side - im.width) // 2, side - foot - im.height
    small = Image.new("RGB", (side, side), KEY)
    small.paste(im, (x, y), im)
    small.resize((SIZE, SIZE), Image.NEAREST).save(out)
    box = im.getbbox()
    lost = x + box[0] < 0 or y + box[1] < 0 or x + box[2] > side or y + box[3] > side
    print(out, "corner at", x, y, "- THE BODY IS CUT OFF, use a smaller cell" if lost else "")
