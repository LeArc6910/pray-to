# Three ways to make a boss's motion, compared side by side (사람 요청 2026-12-03): A) code only (no new art, the
# whole baked picture just bobs — what's live in FallenApostleArt.cs today), B) code + a couple of video-picked key
# poses (sparse, hard-cut), C) a generated video's frames played back as-is (dense, no code). Needs the three Wan2.2
# videos already rendered by `comfy.py i2v` into out/test_<motion>_*.png.
import os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "out")
CMP = os.path.join(OUT, "compare")
os.makedirs(CMP, exist_ok=True)

PIX = 72  # the pixel-art look: shrink to this, then back up with NEAREST (no smoothing)
SCALE = 4

MOTIONS = {
    "strike": {"prefix": "test_i2v", "frames": 25, "label": "칼 휘두르기"},
    "wingflap": {"prefix": "test_wingflap", "frames": 25, "label": "날개 펼치기(울부짖음)"},
    "charge": {"prefix": "test_charge", "frames": 25, "label": "돌진"},
}


def load(prefix, i):
    name = f"{prefix}.png" if i == 0 else f"{prefix}_{i}.png"
    return Image.open(os.path.join(OUT, name)).convert("RGBA")


def pixelate(im):
    small = im.resize((PIX, PIX), Image.LANCZOS)
    return small.resize((PIX * SCALE, PIX * SCALE), Image.NEAREST)


def save_gif(frames, path, ms):
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=ms, loop=0, disposal=2)


def method_a_code_only(motion):
    # No video, no new art: the single base picture, only a small vertical bob (what's really in the game now).
    base = load(MOTIONS[motion]["prefix"], 0)
    frames = []
    for i in range(16):
        bob = int(3 * __import__("math").sin(i / 16 * 6.28318))
        f = Image.new("RGBA", base.size, (0, 0, 0, 0))
        f.paste(base, (0, bob))
        frames.append(pixelate(f))
    return frames


def method_b_video_keyposes(motion):
    # 2-3 poses picked by eye from the generated video, held (hard-cut, no in-between frames) the way a baked
    # per-pose system (FallenApostleArt + a couple of extra Rows for this one move) would play them.
    prefix = MOTIONS[motion]["prefix"]
    total = MOTIONS[motion]["frames"]
    keys = [0, total // 2, total - 1]
    frames = []
    for k in keys:
        img = pixelate(load(prefix, k))
        frames.extend([img] * 6)  # hold each key pose
    return frames


def method_c_video_frames(motion):
    # Every frame of the generated video, downscaled, played back as it was generated: no code posing at all.
    prefix = MOTIONS[motion]["prefix"]
    total = MOTIONS[motion]["frames"]
    return [pixelate(load(prefix, i)) for i in range(total)]


for motion in MOTIONS:
    a = method_a_code_only(motion)
    b = method_b_video_keyposes(motion)
    c = method_c_video_frames(motion)
    save_gif(a, os.path.join(CMP, f"{motion}_a_code.gif"), 90)
    save_gif(b, os.path.join(CMP, f"{motion}_b_keyposes.gif"), 140)
    save_gif(c, os.path.join(CMP, f"{motion}_c_video.gif"), 60)
    print(motion, "A", len(a), "frames", "B", len(b), "frames", "C", len(c), "frames")

print("done ->", CMP)
