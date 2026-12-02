# A palette-reduced sprite PNG (to_sprite.py's output) -> a Game.Client "Rows.cs" source file: a shared Palette
# (char -> Rgba) and one string array per view, in the format CrownWraithArt.Rows.cs and friends already use
# (PixelImage.FromRows). No part map: just the whole picture per view, for a boss whose poses don't yet move parts
# separately (Docs/PostEndingBosses.md, the fallen apostle's first real-art pass).
#   python -I png_to_rows.py <ClassName> <out.cs> <View1>=<file1.png> [<View2>=<file2.png> ...]
import sys
from PIL import Image

class_name, out_path = sys.argv[1], sys.argv[2]
view_files = [a.split("=", 1) for a in sys.argv[3:]]

images = {view: Image.open(path).convert("RGBA") for view, path in view_files}
size = next(iter(images.values())).size
for view, im in images.items():
    if im.size != size:
        raise SystemExit(f"{view}: size {im.size} != {size}")

colors = {}
letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ"
for im in images.values():
    for pixel in im.getdata():
        r, g, b, a = pixel
        if a < 128:
            continue
        key = (r, g, b)
        if key not in colors:
            if len(colors) >= len(letters):
                raise SystemExit(f"more than {len(letters)} colours, reduce to_sprite.py's <colors> first")
            colors[key] = letters[len(colors)]

lines = []
lines.append("using System.Collections.Generic;")
lines.append("")
lines.append("namespace Game.Client")
lines.append("{")
lines.append(f"    // The {class_name}'s views as the local image model drew them (Docs/ArtSources.md), no part map yet")
lines.append("    // (one whole picture a view; Docs/PostEndingBosses.md, Docs/ArtSources.md).")
lines.append(f"    static partial class {class_name}")
lines.append("    {")
lines.append("        static readonly Dictionary<char, Rgba> Palette = new Dictionary<char, Rgba>")
lines.append("        {")
for (r, g, b), ch in colors.items():
    lines.append(f"            ['{ch}'] = new Rgba({r}, {g}, {b}),")
lines.append("        };")
lines.append("")
for view, im in images.items():
    lines.append(f"        static readonly string[] {view}Rows =")
    lines.append("        {")
    for y in range(im.height):
        row = []
        for x in range(im.width):
            r, g, b, a = im.getpixel((x, y))
            row.append("." if a < 128 else colors[(r, g, b)])
        lines.append('            "' + "".join(row) + '",')
    lines.append("        };")
    lines.append("")
lines.append("    }")
lines.append("}")

with open(out_path, "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(lines) + "\n")
print(f"{len(colors)} colours, {size[0]}x{size[1]}, {len(images)} views -> {out_path}")
