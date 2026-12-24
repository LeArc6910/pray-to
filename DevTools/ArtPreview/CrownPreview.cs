using System.IO;

namespace Game.Client
{
    // --only crown: the crown wraith's crown off its head (CrownWraithArt.Beats.cs) over the cave floor. The crown
    // turning, burning and sunk; the seat set down round its safe place; and the wraith's body with and without it, in
    // the views and poses its beats use. sheet.png at 4x, small.png at game size.
    static class CrownPreview
    {
        public static bool Write(string folder, PixelImage floor)
        {
            Directory.CreateDirectory(folder);
            const int Width = 400, Height = 640;
            var sheet = new PixelImage(Width, Height);
            for (int ty = 0; ty < Height; ty++)
                for (int tx = 0; tx < Width; tx++)
                    sheet[tx, ty] = floor[tx % floor.Width, ty % floor.Height];
            void Put(PixelImage image, int x, int top)
            {
                for (int iy = 0; iy < image.Height; iy++)
                    for (int ix = 0; ix < image.Width; ix++)
                        if (image[ix, iy].A != 0 && sheet.Inside(x + ix, top + iy)) sheet.Blend(x + ix, top + iy, image[ix, iy]);
            }
            for (int turn = 0; turn < CrownWraithArt.CrownFrames; turn++)
            {
                Put(CrownWraithArt.Loose(turn, false), 4 + turn * 50, 2);
                Put(CrownWraithArt.Loose(turn, true), 4 + turn * 50, 48);
                Put(CrownWraithArt.Loose(turn, true, true), 4 + turn * 50, 88);
            }
            Put(CrownWraithArt.Seat(40, 0), 4, 134);
            Put(CrownWraithArt.Seat(40, 3), 134, 134);
            var views = new[] { BossView.Side, BossView.Front, BossView.Back };
            for (int i = 0; i < views.Length; i++)
            {
                Put(CrownWraithArt.Draw(views[i], CrownWraithPose.Idle, 0, 1), i * 130, 256);
                Put(CrownWraithArt.Draw(views[i], CrownWraithPose.Idle, 0, 1, true), i * 130 + 62, 256);
                var pose = i == 0 ? CrownWraithPose.Rake : i == 1 ? CrownWraithPose.Call : CrownWraithPose.Hurl;
                Put(CrownWraithArt.Draw(views[i], pose, CrownWraithArt.StrikeFrame(pose), 3), i * 130, 356);
                Put(CrownWraithArt.Draw(views[i], pose, CrownWraithArt.StrikeFrame(pose), 3, true), i * 130 + 62, 356);
            }
            // The couples of its ball, pale and lit, dancing and running, and the prints of its waltz.
            for (int i = 0; i < CrownWraithArt.DancerFrames; i++)
            {
                Put(CrownWraithArt.Dancer(false, i % 2 == 1, i), 4 + i * 48, 458);
                Put(CrownWraithArt.Dancer(true, i % 2 == 1, i), 204 + i * 48, 458);
            }
            for (int i = 0; i < 4; i++) Put(CrownWraithArt.Dancer(i % 2 == 1, i < 2, 0, true), 4 + i * 48, 508);
            for (int i = 0; i < 8; i++) Put(CrownWraithArt.Step(i * 2, i % 3 != 0, i < 4), 4 + i * 36, 560);
            Png.Save(sheet, Path.Combine(folder, "small.png"));
            Png.Save(SkillFxPreview.Scaled(sheet, 4), Path.Combine(folder, "sheet.png"));
            return true;
        }
    }
}
