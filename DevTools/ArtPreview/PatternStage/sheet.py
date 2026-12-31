#!/usr/bin/env python3
# Turn a PatternStage clip mp4 (the full game screen) into a labelled grid sheet
# for external effect review: ffmpeg extracts 10fps frames, this lays up to 28
# of them out in a 7x4 grid with an "elapsed/total" time label on each cell.
#
# Usage: python3 sheet.py <clip_N.mp4> <out.jpg>
import subprocess
import sys
import tempfile
import os
import glob
from PIL import Image, ImageDraw

COLUMNS = 7
ROWS = 4
MAX_CELLS = COLUMNS * ROWS
LABEL_HEIGHT = 20
LABEL_BG = (16, 15, 20)
LABEL_FG = (230, 200, 80)


def probe_duration(mp4_path):
    out = subprocess.run(
        ["ffprobe", "-v", "error", "-show_entries", "format=duration",
         "-of", "default=noprint_wrappers=1:nokey=1", mp4_path],
        capture_output=True, text=True, check=True,
    )
    return float(out.stdout.strip())


def extract_frames(mp4_path, frames_dir):
    subprocess.run(
        ["ffmpeg", "-y", "-i", mp4_path, "-vf", "fps=10",
         os.path.join(frames_dir, "f_%05d.png")],
        capture_output=True, text=True, check=True,
    )
    return sorted(glob.glob(os.path.join(frames_dir, "f_*.png")))


def pick_frames(frames, max_cells):
    if len(frames) <= max_cells:
        return frames
    step = len(frames) / max_cells
    return [frames[int(i * step)] for i in range(max_cells)]


def build_sheet(mp4_path, out_path):
    total = probe_duration(mp4_path)
    with tempfile.TemporaryDirectory() as frames_dir:
        all_frames = extract_frames(mp4_path, frames_dir)
        chosen = pick_frames(all_frames, MAX_CELLS)
        if not chosen:
            raise RuntimeError(f"no frames extracted from {mp4_path}")
        with Image.open(chosen[0]) as first:
            w, h = first.size
        rows = (len(chosen) + COLUMNS - 1) // COLUMNS
        sheet = Image.new("RGB", (w * COLUMNS, (h + LABEL_HEIGHT) * ROWS), LABEL_BG)
        draw = ImageDraw.Draw(sheet)
        for i, frame_path in enumerate(chosen):
            # 10fps extraction: frame i was shown at i/10 seconds.
            elapsed = i * 0.1
            col = i % COLUMNS
            row = i // COLUMNS
            x = col * w
            y = row * (h + LABEL_HEIGHT)
            draw.rectangle([x, y, x + w, y + LABEL_HEIGHT], fill=LABEL_BG)
            draw.text((x + 4, y + 4), f"{elapsed:.2f}s / {total:.2f}s", fill=LABEL_FG)
            with Image.open(frame_path) as frame:
                sheet.paste(frame.convert("RGB"), (x, y + LABEL_HEIGHT))
        sheet.save(out_path, quality=90)


if __name__ == "__main__":
    build_sheet(sys.argv[1], sys.argv[2])
