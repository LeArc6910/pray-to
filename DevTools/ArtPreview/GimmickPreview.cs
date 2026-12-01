using System.IO;
using Game.Core;

namespace Game.Client
{
    // --only gimmick (BE7, 2026-12-01, Docs/BossEncounters.md 7절): the gimmicks' things on one sheet over the cave
    // floor. A row each: the plate, every lamp look, both bells, the wedge; each unlit then lit over its four frames.
    // Then the fog wall's wisps (three variants, four frames) in two bosses' colours, a run of them as the game stands
    // them, and the miners' bait. sheet.png at 4x, small.png at game size.
    static class GimmickPreview
    {
        public static bool Write(string folder, PixelImage floor)
        {
            Directory.CreateDirectory(folder);
            const int Width = 250, Height = 400;
            var sheet = new PixelImage(Width, Height);
            for (int ty = 0; ty < Height; ty++)
                for (int tx = 0; tx < Width; tx++)
                    sheet[tx, ty] = floor[tx % floor.Width, ty % floor.Height];

            void Put(PixelImage image, int x, int top, Rgba? tint = null)
            {
                for (int iy = 0; iy < image.Height; iy++)
                    for (int ix = 0; ix < image.Width; ix++)
                    {
                        var c = image[ix, iy];
                        if (c.A == 0 || !sheet.Inside(x + ix, top + iy)) continue;
                        if (tint is Rgba t) c = new Rgba(c.R * t.R / 255, c.G * t.G / 255, c.B * t.B / 255, c.A);
                        sheet.Blend(x + ix, top + iy, c);
                    }
            }

            var rows = new[]
            {
                (PropKind.Plate, GimmickLook.Plain), (PropKind.Lamp, GimmickLook.Plain), (PropKind.Lamp, GimmickLook.Serpent),
                (PropKind.Lamp, GimmickLook.Samurai), (PropKind.Lamp, GimmickLook.Wraith), (PropKind.Lamp, GimmickLook.Void),
                (PropKind.Bell, GimmickLook.Plain), (PropKind.Bell, GimmickLook.Queen), (PropKind.Wedge, GimmickLook.Plain),
            };
            int y = 4;
            for (int r = 0; r < rows.Length; r++)
            {
                var (kind, look) = rows[r];
                int x = 4 + (r % 2) * 124, top = y + (r / 2) * 36;
                Put(GroundArt.Gimmick(kind, false, 0, look), x, top);
                if (kind == PropKind.Wedge) continue;
                for (int f = 0; f < GroundArt.Frames; f++) Put(GroundArt.Gimmick(kind, true, f, look), x + 24 + f * 24, top);
            }
            y += 5 * 36 + 4;
            // The fog: each variant's four frames, the serpent's teal and the general's red.
            var teal = new Rgba(120, 220, 230);
            var red = new Rgba(230, 110, 96);
            for (int v = 0; v < 3; v++)
                for (int f = 0; f < GroundArt.Frames; f++)
                    Put(GroundArt.FogWall(f, v), 4 + (v * 4 + f) * 20, y, v == 1 ? red : teal);
            y += 40;
            // A run of it, a wisp each tile and one between, as WorldView stands it.
            for (int i = 0; i < 28; i++) Put(GroundArt.FogWall(i % 4, i % 3), 4 + i * 8, y + (i % 2) * 2, teal);
            y += 42;
            for (int i = 0; i < 28; i++) Put(GroundArt.FogWall((i + 1) % 4, i % 3), 4 + i * 8, y + (i % 2) * 2, red);
            y += 42;
            Put(ItemArt.MinerBait, 6, y);
            // The calling items and the sigil stone (BE5's), in a row beside the bait.
            var calls = new[] { "call_iron", "call_mithril", "call_obsidian", "call_void", "call_stardust", "warden_sigil" };
            for (int i = 0; i < calls.Length; i++) Put(ItemArt.Calling(calls[i]), 30 + i * 22, y);
            Png.Save(SkillFxPreview.Scaled(sheet, 4), Path.Combine(folder, "sheet.png"));
            Png.Save(sheet, Path.Combine(folder, "small.png"));
            return true;
        }
    }
}
