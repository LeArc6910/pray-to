using System.IO;
using Game.Core;

namespace Game.Client
{
    // --only ground (2026-11-28, Docs/Bosses.md "R2a 그림"): a boss's ground on one sheet, each kind's four frames: a
    // pool and a strip of lava, cooled rock, shallow water, a crack as a strip and as a pool, a piece of the lava edge
    // with an island on it, the vent, and a small scene of them together; then R2b's (Docs/Bosses.md "R2b 그림"): the
    // pillar's and the vein's four frames, the vein cracked once and twice, a piece of the petal wall and of the web
    // curtain, and each in a small scene (r2b.png, with the sounds).
    static class GroundPreview
    {
        const int Scale = 3;

        public static bool Write(string folder, PixelImage floor)
        {
            Directory.CreateDirectory(folder);
            const int Width = 216;
            var sheet = new PixelImage(Width, 680);
            for (int ty = 0; ty < sheet.Height; ty++)
                for (int tx = 0; tx < sheet.Width; tx++)
                    sheet[tx, ty] = floor[tx % floor.Width, ty % floor.Height];

            void Put(PixelImage image, int x, int top, int fromX = 0, int fromY = 0, int w = -1, int h = -1)
            {
                if (w < 0) w = image.Width;
                if (h < 0) h = image.Height;
                for (int iy = 0; iy < h; iy++)
                    for (int ix = 0; ix < w; ix++)
                        if (image[fromX + ix, fromY + iy].A > 0) sheet.Blend(x + ix, top + iy, image[fromX + ix, fromY + iy]);
            }

            int y = 4;
            int F = GroundArt.Frames;
            // Lava: a pool three tiles across; a strip six tiles by one and a half.
            for (int f = 0; f < F; f++) Put(GroundArt.Ground(HazardShape.Lava, false, 48, 48, f % 3, f), 4 + f * 53, y);
            y += 52;
            for (int f = 0; f < F; f++) Put(GroundArt.Ground(HazardShape.Lava, true, 96, 24, 0, f), 6 + f % 2 * 104, y + f / 2 * 28);
            y += 60;
            // Cooled rock: a meteor's stepping stone and an island.
            for (int f = 0; f < F; f++) Put(GroundArt.Ground(HazardShape.Rock, false, 40, 40, f % 3, f), 8 + f * 53, y);
            y += 46;
            // Shallow water.
            for (int f = 0; f < F; f++) Put(GroundArt.Ground(HazardShape.Water, false, 48, 48, f % 3, f), 4 + f * 53, y);
            y += 54;
            // A crack: an arm of the cross (strip), and one as a pool.
            for (int f = 0; f < F; f++) Put(GroundArt.Ground(HazardShape.Crack, true, 96, 16, 0, f), 6 + f % 2 * 104, y + f / 2 * 20);
            y += 44;
            for (int f = 0; f < F; f++) Put(GroundArt.Ground(HazardShape.Crack, false, 40, 40, f % 3, f), 8 + f * 53, y);
            y += 46;
            // The lava edge (arena 10 tiles, floor 7): its top, with an island of rock in the band.
            const int Outer = 11 * 16, Floor = 7 * 16;
            for (int f = 0; f < F; f++)
            {
                int x = 6 + f % 2 * 104, top = y + f / 2 * 64;
                Put(GroundArt.Edge(EdgeKind.Lava, Outer, Floor, f), x, top, Outer - 50, 14, 100, 60);
                Put(GroundArt.Ground(HazardShape.Rock, false, 28, 28, 1, f), x + 36, top + 10);
            }
            y += 132;
            // The vent's four frames.
            for (int f = 0; f < F; f++) Put(GroundArt.Prop(PropKind.Vent, f), 8 + f * 32, y);
            y += 32;
            // Together: lava with a rock on it, a vent, a strip of lava and a crack across.
            Put(GroundArt.Ground(HazardShape.Lava, false, 64, 64, 2, 1), 4, y);
            Put(GroundArt.Ground(HazardShape.Rock, false, 32, 32, 0, 0), 26, y + 20);
            Put(GroundArt.Ground(HazardShape.Lava, true, 128, 16, 1, 2), 78, y + 6);
            Put(GroundArt.Prop(PropKind.Vent, 2), 90, y + 30);
            Put(GroundArt.Ground(HazardShape.Crack, true, 80, 16, 2, 1), 126, y + 34);
            Put(GroundArt.Ground(HazardShape.Water, false, 32, 32, 1, 0), 176, y + 44);
            y += 80;
            // Marks a player lays (GroundArt.Marks): the ranger's trap, then a summoner's spring and a priest's, four
            // frames each.
            for (int f = 0; f < F; f++) Put(GroundArt.Snare(f), 8 + f * 30, y);
            y += 28;
            for (int f = 0; f < F; f++) Put(GroundArt.Spring(f, false), 6 + f * 38, y);
            y += 38;
            for (int f = 0; f < F; f++) Put(GroundArt.Spring(f, true), 6 + f * 38, y);
            y += 40;

            var cut = new PixelImage(Width, y);
            cut.Draw(sheet, 0, 0);
            Png.Save(SkillFxPreview.Scaled(cut, Scale), Path.Combine(folder, "sheet.png"));
            Png.Save(SkillFxPreview.Scaled(SkillFxPreview.Grey(cut), Scale), Path.Combine(folder, "sheet_gray.png"));
            // The sounds that go with them.
            foreach (var sound in new[] { Sound.LavaBubble, Sound.Overheat })
                Wav.Save(SoundArt.Make(sound), SoundArt.SampleRate, Path.Combine(folder, sound.ToString().ToLowerInvariant() + ".wav"));
            System.Console.WriteLine($"ground: {Path.Combine(folder, "sheet.png")}");

            // ---- R2b: the pillar, the vein, the petal wall and the web curtain. ----
            var r2b = new PixelImage(Width, 420);
            for (int ty = 0; ty < r2b.Height; ty++)
                for (int tx = 0; tx < r2b.Width; tx++)
                    r2b[tx, ty] = floor[tx % floor.Width, ty % floor.Height];
            sheet = r2b;
            y = 4;
            // The pillar's four frames, and one beside a tile-wide mark of its foot (0.9 tiles round).
            for (int f = 0; f < F; f++) Put(GroundArt.Prop(PropKind.Pillar, f), 6 + f * 38, y);
            Put(GroundArt.Prop(PropKind.Pillar, 0), 170, y);
            for (int a = 0; a < 40; a++)
                sheet[(int)(170 + 15.5f + 14.4f * System.Math.Cos(a * System.Math.PI / 20)), (int)(y + 39.5f + 14.4f * System.Math.Sin(a * System.Math.PI / 20))] = new Rgba(255, 255, 255);
            y += 54;
            // The vein's four frames, then cracked once and twice (four frames each).
            for (int cracks = 0; cracks <= 2; cracks++)
            {
                for (int f = 0; f < F; f++) Put(GroundArt.VeinCracked(f, cracks), 6 + f * 34, y);
                y += 34;
            }
            // The petal wall (arena 9 tiles, 2.5 of wall) and the web curtain (arena 10, 2 of web): the top of each,
            // two frames.
            foreach (var (kind, arena, band) in new[] { (EdgeKind.Petal, 9f, 2.5f), (EdgeKind.Web, 10f, 2f) })
            {
                int outer = (int)(arena * 16), inner = (int)((arena - band) * 16);
                for (int f = 0; f < F; f++)
                    Put(GroundArt.Edge(kind, outer, inner, f), 6 + f % 2 * 104, y + f / 2 * 62, outer - 50, 0, 100, 58);
                y += 126;
            }
            var cut2 = new PixelImage(Width, y);
            cut2.Draw(sheet, 0, 0);
            Png.Save(SkillFxPreview.Scaled(cut2, Scale), Path.Combine(folder, "r2b.png"));
            Png.Save(SkillFxPreview.Scaled(SkillFxPreview.Grey(cut2), Scale), Path.Combine(folder, "r2b_gray.png"));
            foreach (var sound in new[] { Sound.PillarRise, Sound.PillarCrash, Sound.CoreExposed, Sound.VeinCrunch, Sound.Enrage })
                Wav.Save(SoundArt.Make(sound), SoundArt.SampleRate, Path.Combine(folder, sound.ToString().ToLowerInvariant() + ".wav"));
            System.Console.WriteLine($"ground: {Path.Combine(folder, "r2b.png")}");
            return true;
        }
    }
}
