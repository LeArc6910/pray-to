using System.IO;

namespace Game.Client
{
    // --only ghosts: the mad general's company (GhostSoldierArt) over his warcamp's floor: every way they face (columns)
    // in every pose (rows; under them the drummer's three frames), then a squad drawn up on a warned stretch of floor
    // facing up, down and right, and the general's two new blows in three views. sheet.png at 3x, small.png at game size.
    static class GhostPreview
    {
        public static bool Write(string folder, PixelImage floor)
        {
            Directory.CreateDirectory(folder);
            const int Cell = GhostSoldierArt.Size, Sectors = 8, Poses = 11, Squads = 170;
            int width = Sectors * Cell, height = Poses * 56 + Squads + 2 * GeneralArt.Height + 2 * Cell;
            var sheet = new PixelImage(width, height);
            for (int ty = 0; ty < height; ty++)
                for (int tx = 0; tx < width; tx++)
                    sheet[tx, ty] = floor[tx % floor.Width, ty % floor.Height];
            void Put(PixelImage image, int x, int top, bool flip = false)
            {
                for (int iy = 0; iy < image.Height; iy++)
                    for (int ix = 0; ix < image.Width; ix++)
                    {
                        var c = image[flip ? image.Width - 1 - ix : ix, iy];
                        if (c.A != 0 && sheet.Inside(x + ix, top + iy)) sheet.Blend(x + ix, top + iy, c);
                    }
            }
            for (int pose = 0; pose < Poses - 1; pose++)
                for (int sector = 0; sector < Sectors; sector++)
                    Put(GhostSoldierArt.Draw(sector, (GhostSoldierArt.Pose)pose), sector * Cell, pose * 56 - 8);
            for (int frame = 0; frame < 3; frame++) Put(GhostSoldierArt.Drummer(frame), frame * Cell, (Poses - 1) * 56 - 8);
            var red = new Rgba(226, 48, 44, 96);
            for (int squad = 0; squad < 3; squad++)
            {
                int left = 20 + squad * 190, top = Poses * 56 + 20;
                for (int y = 0; y < 116; y++)
                    for (int x = 0; x < 150; x++)
                        sheet.Blend(left + x, top + y, red);
                int sector = squad == 0 ? 2 : squad == 1 ? 6 : 0;
                for (int row = 0; row < 3; row++)
                    for (int man = 0; man < 6; man++)
                        Put(GhostSoldierArt.Draw(sector, squad == 1 ? GhostSoldierArt.Pose.Thrust : GhostSoldierArt.Pose.Levelled),
                            left + 12 + man * 25 - Cell / 2, top + 20 + row * 36 - (Cell - GhostSoldierArt.Floor));
            }
            var views = new[] { BossView.Side, BossView.Front, BossView.Back };
            for (int row = 0; row < 2; row++)
            {
                var pose = row == 0 ? GeneralPose.Stamp : GeneralPose.About;
                var windUp = GeneralArt.WindUpOf(pose);
                for (int i = 0; i < views.Length; i++)
                {
                    int top = Poses * 56 + Squads + row * GeneralArt.Height;
                    Put(GeneralArt.Draw(views[i], windUp, GeneralArt.FramesOf(windUp) - 1, 1), i * 2 * 96, top);
                    Put(GeneralArt.Draw(views[i], pose, GeneralArt.StrikeFrame(pose), 1), (i * 2 + 1) * 96, top);
                }
            }
            // The riders, every way, in both frames of the gallop.
            for (int frame = 0; frame < 2; frame++)
                for (int sector = 0; sector < Sectors; sector++)
                    Put(GhostRiderArt.Draw(sector, frame == 1), sector * Cell, height - (2 - frame) * Cell);
            Png.Save(sheet, Path.Combine(folder, "small.png"));
            Png.Save(SkillFxPreview.Scaled(sheet, 3), Path.Combine(folder, "sheet.png"));
            return true;
        }
    }
}
