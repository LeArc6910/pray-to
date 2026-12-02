using System.Collections.Generic;
using System.IO;

namespace Game.Client
{
    // The fallen apostle's motions (2026-12-03, FallenApostleArt, a first pass with no part map or attack-specific
    // wind-ups yet, Docs/PostEndingBosses.md EB10): a column a BossPose (idle, wind-up, strike, charge, roar), a row
    // a view (front, front three-quarter, side, back three-quarter, back). Idle breathes over its two frames; every
    // other pose holds its one still frame (anim/fallen_apostle.gif).
    static partial class Motions
    {
        static void FallenApostle(string folder, PixelImage arena)
        {
            Directory.CreateDirectory(folder);
            var poses = new[] { BossPose.Idle, BossPose.Windup, BossPose.Strike, BossPose.Charge, BossPose.Roar };
            var views = new[] { BossView.Front, BossView.FrontSide, BossView.Side, BossView.BackSide, BossView.Back };
            const int scale = 4;
            int cellWidth = FallenApostleArt.Width * scale, cellHeight = FallenApostleArt.Height * scale;
            int width = cellWidth * poses.Length, height = cellHeight * views.Length;
            var cache = new Dictionary<(BossView, BossPose, int), PixelImage>();
            PixelImage Drawn(BossView view, BossPose pose, int frame)
            {
                if (!cache.TryGetValue((view, pose, frame), out var image))
                    cache[(view, pose, frame)] = image = OnGround(FallenApostleArt.Draw(view, pose, frame), arena);
                return image;
            }
            var frames = new List<(Rgba[] Pixels, int Centiseconds)>();
            for (int tick = 0; tick < 20; tick++)
            {
                var pixels = new Rgba[width * height];
                for (int row = 0; row < views.Length; row++)
                {
                    for (int column = 0; column < poses.Length; column++)
                    {
                        var pose = poses[column];
                        int frame = pose == BossPose.Idle ? (tick / 10) % FallenApostleArt.FramesOf(pose) : 0;
                        var image = Drawn(views[row], pose, frame);
                        for (int y = 0; y < cellHeight; y++)
                            for (int x = 0; x < cellWidth; x++)
                                pixels[(row * cellHeight + y) * width + column * cellWidth + x] = image[x / scale, y / scale];
                    }
                }
                frames.Add((pixels, 15));
            }
            Gif.Save(Path.Combine(folder, "fallen_apostle.gif"), width, height, frames);

            // Every pose and view once over, side by side, for a still look at each (fallen_apostle_sheet.png).
            var sheet = new PixelImage(poses.Length * FallenApostleArt.Width, views.Length * FallenApostleArt.Height);
            for (int row = 0; row < views.Length; row++)
                for (int column = 0; column < poses.Length; column++)
                {
                    var image = FallenApostleArt.Draw(views[row], poses[column], 0);
                    for (int y = 0; y < FallenApostleArt.Height; y++)
                        for (int x = 0; x < FallenApostleArt.Width; x++)
                            sheet[column * FallenApostleArt.Width + x, row * FallenApostleArt.Height + y] = image[x, y];
                }
            Png.Save(sheet, Path.Combine(folder, "fallen_apostle_sheet.png"));
        }
    }
}
