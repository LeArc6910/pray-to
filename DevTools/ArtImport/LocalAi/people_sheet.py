# A sheet for picking among the drafts of the town's people (Docs/ArtSources.md, 2026-11-29): a row per person, the
# three drafts side by side, each as the big picture cut to the figure (192px) and as the game-size sprite
# (people_fit.py: 18px tall like the hero, a child 15px) shown eight times larger.
#   python -I people_sheet.py <drafts dir with s_<id>_<seed>.png> <work dir> <sheet.png> <id> [<id> ...]
import os, subprocess, sys
from PIL import Image, ImageDraw, ImageFont

drafts, work, sheet_path, ids = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:]
here = os.path.dirname(os.path.abspath(__file__))
CHILDREN = {"mina", "lu", "fisher_ida", "t_child", "t_royal_child"}
SEEDS = (1, 2, 3)
BIG, SMALL, LABEL, GAP = 192, 256, 150, 12
ROW, CELL = SMALL + GAP, BIG + SMALL + GAP
GROUND = (96, 124, 84)
font = ImageFont.load_default(size=18)


def figure(path):
    im = Image.open(path).convert("RGB")
    bg = im.getpixel((2, 2))
    mask = im.point(lambda v: v).convert("RGB")
    diff = Image.eval(Image.merge("RGB", [c.point(lambda v, b=b: 255 if abs(v - b) > 40 else 0) for c, b in zip(mask.split(), bg)]).convert("L"), lambda v: 255 if v else 0)
    box = diff.getbbox() or (0, 0) + im.size
    cx, cy = (box[0] + box[2]) // 2, (box[1] + box[3]) // 2
    half = max(box[2] - box[0], box[3] - box[1]) // 2 + 24
    return im.crop((cx - half, cy - half, cx + half, cy + half)).resize((BIG, BIG), Image.LANCZOS)


sheet = Image.new("RGB", (LABEL + len(SEEDS) * CELL + GAP, len(ids) * ROW + GAP), (40, 40, 46))
draw = ImageDraw.Draw(sheet)
for row, pid in enumerate(ids):
    y = GAP + row * ROW
    draw.text((8, y + 110), pid, fill=(240, 240, 240), font=font)
    for col, seed in enumerate(SEEDS):
        src = os.path.join(drafts, f"s_{pid}_{seed}.png")
        x = LABEL + col * CELL
        if not os.path.exists(src):
            continue
        out = subprocess.run([sys.executable, "-I", os.path.join(here, "people_fit.py"), "15" if pid in CHILDREN else "18", work, src],
                             capture_output=True, text=True, check=True).stdout
        print(out.strip().splitlines()[-1], flush=True)
        cut = os.path.join(work, "unframed", os.path.basename(src))  # people_fit.py's, when the draft had a frame
        sheet.paste(figure(cut if os.path.exists(cut) else src), (x, y + (SMALL - BIG) // 2))
        small = Image.open(os.path.join(work, f"s_{pid}_{seed}_px.png")).resize((SMALL, SMALL), Image.NEAREST)
        sheet.paste(GROUND, (x + BIG, y, x + BIG + SMALL, y + SMALL))
        sheet.paste(small, (x + BIG, y), small)
        draw.text((x + 6, y + (SMALL - BIG) // 2 + 4), str(seed), fill=(20, 20, 20), font=font)
os.makedirs(os.path.dirname(sheet_path), exist_ok=True)
sheet.save(sheet_path)
print(sheet_path, sheet.size)
