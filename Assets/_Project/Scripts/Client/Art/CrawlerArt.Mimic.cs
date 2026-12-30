namespace Game.Client
{
    // The crystal mimic: a lump of ore that got up. Shards of every length lean out of its back, the front of it splits
    // into a maw of teeth that gapes, bites shut or grits by the pose, and six legs hold it, three to a side.
    static partial class CrawlerArt
    {
        static readonly string[] Ore =
        {
            "...4433..",
            ".4554333.",
            "455443322",
            "444433332",
            "455443322",
            ".4433221.",
        };

        static readonly string[] OreBack =
        {
            "..444..443..",
            ".4554434432.",
            "455433244332",
            "443322233221",
            "333244322111",
            ".32243322121",
            "..221..2211.",
        };

        static readonly string[] Cluster =
        {
            "....w......",
            "....mn...w.",
            ".w..mn..od.",
            ".od.mmn.od.",
            "..odmmn.od.",
            "w.od.mnood.",
            ".o....n.d..",
        };

        static readonly string[] ClusterBack =
        {
            "....w......",
            "....mn...w.",
            ".w..mn..wd.",
            ".od.mmn.od.",
            "..odmmn.od.",
            "w.odmmnood.",
            "ood.mmnod.w",
            ".ood.mn..od",
            "..........d",
        };

        static readonly string[] MawIdle =
        {
            ".4443...",
            "454443e.",
            "34433333",
            ".wrwrwrw",
            ".rrrrrr.",
            ".wrwrwr.",
            ".233322.",
        };

        static readonly string[] MawWide =
        {
            "....444.",
            ".4454433",
            "4443e333",
            "433wrwrw",
            ".rrrrr..",
            ".rrrr...",
            ".rrrrwrw",
            ".2wrw333",
            "..23332.",
        };

        static readonly string[] MawBite =
        {
            ".44433..",
            "4554433.",
            "34444e33",
            "33333333",
            ".wrwrwrw",
            ".rwrwrw.",
            ".2333333",
            "..22222.",
        };

        static readonly string[] MawGrit =
        {
            ".4443...",
            "4544e33.",
            "33433333",
            ".wwrwwr.",
            ".233322.",
        };

        static readonly Stance[] MimicSide =
        {
            new Stance(1, 5, 9, 5,
                new[] { 14, 11, 15, 11, 15, 12, 8, 10, 9, 11, 9, 12, 3, 10, 4, 10, 4, 12 },
                new[] { 12, 12, 13, 12, 13, 13, 7, 10, 7, 11, 6, 13, 2, 9, 1, 10, 1, 13 }),
            new Stance(1, 5, 9, 3,
                new[] { 14, 10, 16, 10, 16, 11, 8, 10, 9, 10, 9, 11, 3, 9, 3, 10, 3, 11 },
                new[] { 11, 11, 13, 11, 13, 12, 7, 10, 6, 10, 5, 12, 2, 9, 1, 9, 1, 12 }),
            new Stance(1, 5, 8, 6,
                new[] { 13, 13, 14, 13, 14, 13, 7, 11, 8, 11, 8, 13, 3, 9, 3, 11, 3, 13 },
                new[] { 11, 13, 12, 13, 12, 14, 7, 10, 7, 11, 6, 14, 2, 9, 1, 10, 1, 14 }),
            new Stance(2, 5, 10, 4,
                new[] { 13, 9, 15, 10, 17, 10, 9, 10, 10, 10, 11, 11, 4, 9, 1, 9, 0, 10 },
                new[] { 12, 9, 14, 10, 15, 12, 8, 10, 8, 11, 9, 12, 5, 9, 2, 9, 3, 12 }),
        };

        static readonly Stance[] MimicBack =
        {
            new Stance(3, 6, 4, 1,
                new[] { 4, 8, 2, 6, 0, 9, 14, 8, 15, 6, 17, 9 },
                new[] { 4, 9, 2, 8, 1, 12, 5, 11, 3, 11, 4, 13, 14, 9, 15, 8, 16, 12, 12, 11, 14, 11, 13, 13 }),
            new Stance(3, 5, 4, 1,
                new[] { 4, 7, 2, 6, 0, 8, 14, 7, 16, 6, 18, 8 },
                new[] { 4, 8, 2, 8, 1, 11, 5, 10, 3, 10, 3, 12, 14, 8, 16, 8, 17, 11, 12, 10, 14, 10, 15, 12 }),
            new Stance(3, 6, 3, 1,
                new[] { 3, 8, 2, 6, 0, 10, 13, 8, 14, 6, 16, 10 },
                new[] { 4, 9, 2, 9, 1, 13, 5, 11, 3, 12, 4, 14, 13, 9, 14, 9, 15, 13, 11, 11, 13, 12, 12, 14 }),
            new Stance(4, 5, 4, 1,
                new[] { 5, 7, 2, 5, 1, 5, 14, 7, 16, 5, 18, 5 },
                new[] { 5, 8, 2, 7, 2, 11, 6, 10, 4, 10, 5, 12, 15, 8, 16, 7, 17, 11, 13, 10, 15, 10, 14, 12 }),
        };

        static PixelImage DrawMimic(Rgba color, int frame, bool back, MonsterPose pose)
        {
            var s = Sheet(18, 15, color, "#EEF0FF", pose);
            // Drawing back it flares, one picture white and the next deep.
            bool flare = pose == MonsterPose.Windup;
            s.Mark = Rgba.Hex(flare && frame == 0 ? "#FFE0F4" : "#FF9ADC");
            s.MarkDark = Rgba.Hex(flare && frame == 0 ? "#FF9ADC" : "#C8509E");
            s.Other = Rgba.Hex(flare && frame == 0 ? "#F0FFFF" : "#9AF6FF");
            s.OtherDark = Rgba.Hex(flare && frame == 0 ? "#9AF6FF" : "#3AA8C8");
            s.Pale = Rgba.Hex("#F4F0FF");
            s.Maw = Rgba.Hex(flare ? "#7A1A50" : "#3A1030");
            s.Eye = flare ? Rage : pose == MonsterPose.Hurt ? s.Tone[0] : Rgba.Hex("#B8285A");
            var at = (back ? MimicBack : MimicSide)[(int)pose];
            Legs(s, at.Far, frame, true);
            if (back)
            {
                Legs(s, at.Near, frame, false);
                s.Stamp(OreBack, at.BodyX, at.BodyY);
                s.Lay(s.Tone[0], s.Tone[0]);
                s.Stamp(ClusterBack, at.HeadX, at.HeadY);
                s.Lay(s.Tone[0], s.Tone[1]);
                return s.Image;
            }
            s.Stamp(Ore, at.BodyX, at.BodyY);
            s.Lay(s.Tone[0], s.Tone[0]);
            s.Stamp(Cluster, at.BodyX + 1, at.BodyY - 4);
            s.Lay(s.Tone[0], s.Tone[1]);
            Legs(s, at.Near, frame, false);
            s.Stamp(pose == MonsterPose.Windup ? MawWide : pose == MonsterPose.Strike ? MawBite : pose == MonsterPose.Hurt ? MawGrit : MawIdle, at.HeadX, at.HeadY);
            s.Lay(s.Tone[0], s.Tone[0]);
            return s.Image;
        }
    }
}
