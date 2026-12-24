#!/usr/bin/env python3
"""Bakes the letters the finishers' names are painted in (Client/Art/FinisherLetters.cs, Docs/BossUltimate.md 3).

Every syllable a font has is drawn once, about 48 pixels tall, one bit a pixel, so any name written in
boss_attacks.csv can be painted as pixel art, the same in the game, on the web and in the tools that have no font
engine. Three hands, all under the SIL OFL 1.1 (Docs/Licenses):

    Brush  East Sea Dokdo (YoonDesign)    a wet brush, torn at its edges
    Heavy  Black Han Sans (Zess Type)     a broad block
    Serif  Song Myung                     an engraved, court-like letter

    for f in east-sea-dokdo black-han-sans song-myung; do
      curl -fsSL "$(curl -fsSL https://registry.npmjs.org/@expo-google-fonts/$f/latest | python3 -c 'import json,sys;print(json.load(sys.stdin)["dist"]["tarball"])')" -o $f.tgz
      mkdir -p $f && tar xzf $f.tgz -C $f
    done
    python3 DevTools/Fonts/make-finisher-letters.py east-sea-dokdo/package/400Regular/*.ttf Brush
    python3 DevTools/Fonts/make-finisher-letters.py black-han-sans/package/400Regular/*.ttf Heavy
    python3 DevTools/Fonts/make-finisher-letters.py song-myung/package/400Regular/*.ttf Serif

Needs fonttools and pillow. The file, all numbers little-endian:
    "FLT1", u16 letters, u16 line height, then for each letter in the order of its code
    u16 code, i8 left, i8 top, u8 width, u8 height, u8 advance, u8 zero, u32 where its rows start in the file;
    a row is (width + 7) / 8 bytes, the leftmost pixel in the highest bit.
"""
import pathlib
import struct
import sys

from fontTools.ttLib import TTFont
from PIL import Image, ImageDraw, ImageFont

TALL = 48
OUT = pathlib.Path(__file__).resolve().parents[2] / "Assets/_Project/Resources/Letters"


def main(source, name):
    codes = sorted(c for c in TTFont(source).getBestCmap() if 0x20 <= c < 0x7F or 0xAC00 <= c <= 0xD7A3 or c in (0xB7, 0x2026))
    # As large as makes the common syllables TALL pixels high, whatever the font leaves empty in its em.
    trial = ImageFont.truetype(source, 200)
    heights = sorted(trial.getbbox(chr(c))[3] - trial.getbbox(chr(c))[1] for c in codes if c >= 0xAC00)
    font = ImageFont.truetype(source, round(200 * TALL / heights[len(heights) * 3 // 4]))
    tops, bottoms, drawn = [], [], []
    for code in codes:
        image = Image.new("L", (160, 160), 0)
        ImageDraw.Draw(image).text((40, 40), chr(code), font=font, fill=255)
        image = image.point(lambda v: 255 if v >= 118 else 0)
        drawn.append((code, image, image.getbbox(), round(font.getlength(chr(code)))))
        if drawn[-1][2] and code >= 0xAC00:
            tops.append(drawn[-1][2][1])
            bottoms.append(drawn[-1][2][3])
    # Measured from the line's top, where nearly every syllable begins.
    top = sorted(tops)[len(tops) // 50]
    line = sorted(bottoms)[len(bottoms) * 49 // 50] - top
    table, rows, start = [], b"", 8 + 12 * len(drawn)
    for code, image, box, advance in drawn:
        x0, y0, x1, y1 = box or (40, top, 40, top)
        table.append(struct.pack("<HbbBBBBI", code, x0 - 40, y0 - top, x1 - x0, y1 - y0, advance, 0, start + len(rows)))
        for y in range(y0, y1):
            bits = 0
            for x in range(x0, x1):
                bits = bits << 1 | (image.getpixel((x, y)) > 0)
            wide = (x1 - x0 + 7) // 8
            rows += (bits << (wide * 8 - (x1 - x0))).to_bytes(wide, "big")
    OUT.mkdir(parents=True, exist_ok=True)
    target = OUT / f"{name}.bytes"
    target.write_bytes(b"FLT1" + struct.pack("<HH", len(drawn), line) + b"".join(table) + rows)
    print(f"{target}: {len(drawn)} letters, line {line}, {target.stat().st_size / 1024:.0f} KB")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])
