# A game frame -> the still a motion clip starts from or ends on (Docs/MotionVideo.md): the frame <cell> times as big on a
# SIZE square (or WIDTHxHEIGHT) of flat green, in the middle across and its last row <foot> game pixels above the bottom. Every still of one
# clip must come from frames of one size. Prints where the game frame's corner lands in the pixels wan_frames.py gives back
# (below zero: that much of the frame is cut off), so the new frames can be laid over the old ones.
#   python -I wan_key.py <cell> <foot> <out.png> <frame.png>      (SIZE=640 or 864x528, KEY=green or magenta)
import os, sys
from PIL import Image

# The key: green, or magenta (KEY=magenta) for a body with green in it, such as moss.
KEY = {"green": (0, 177, 64), "magenta": (255, 0, 255)}[os.environ.get("KEY", "green")]
SIZE = [int(v) for v in os.environ.get("SIZE", "640").lower().split("x")]
WIDTH, HEIGHT = SIZE[0], SIZE[-1]

if __name__ == "__main__":
    cell, foot, out, src = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3], sys.argv[4]
    if any(v % cell or v % 16 for v in SIZE):
        sys.exit(f"SIZE {WIDTH}x{HEIGHT} must be multiples of 16 and of the cell {cell}")
    im = Image.open(src).convert("RGBA")
    across, down = WIDTH // cell, HEIGHT // cell
    x, y = (across - im.width) // 2, down - foot - im.height
    small = Image.new("RGB", (across, down), KEY)
    small.paste(im, (x, y), im)
    small.resize((WIDTH, HEIGHT), Image.NEAREST).save(out)
    box = im.getbbox()
    lost = x + box[0] < 0 or y + box[1] < 0 or x + box[2] > across or y + box[3] > down
    print(out, "corner at", x, y, "- THE BODY IS CUT OFF, use a smaller cell" if lost else "")
