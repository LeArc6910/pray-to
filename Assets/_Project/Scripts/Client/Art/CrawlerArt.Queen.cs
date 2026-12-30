namespace Game.Client
{
    // The scorpion queen: three tails fanned over a heavy back trimmed with gold, each with its own drop of poison, and
    // a crown over a low head. Her tails spread, whip over together and fall apart by the pose.
    static partial class CrawlerArt
    {
        static readonly string[] QueenBack =
        {
            "..455543.",
            ".45444433",
            "345333332",
            "23o332o22",
            ".1222211.",
        };

        static readonly string[] QueenRear =
        {
            "..344443..",
            ".34455433.",
            "23444433o2",
            "2344444332",
            "1o333333o1",
            ".12222221.",
            "..111111..",
        };

        static readonly string[] QueenHead =
        {
            ".443.",
            "2344e",
            "13332",
            ".222.",
        };

        static readonly string[] QueenNape =
        {
            ".343.",
            "23432",
        };

        static readonly string[] Crown =
        {
            "w.w",
            "wow",
        };

        // Her stings, curling forward and curling back.
        static readonly string[] DropFore =
        {
            "mm",
            ".n",
        };

        static readonly string[] DropAft =
        {
            "mm",
            "n.",
        };

        // Her pincers, held out low so that the crown is seen over them.
        static readonly string[] QueenClaw =
        {
            ".44o",
            "453.",
            "344.",
            ".33o",
        };

        static readonly Curl[] QueenSide =
        {
            new Curl(new Stance(2, 5, 9, 5,
                    new[] { 10, 8, 11, 9, 12, 10, 6, 9, 7, 9, 7, 10 },
                    new[] { 9, 9, 11, 9, 11, 11, 7, 9, 8, 10, 8, 11, 5, 9, 4, 9, 4, 11, 3, 8, 1, 8, 1, 11 }),
                13, 7, 14, 4,
                new[] { 5, 6, 7, 4, 8, 3, 9, 1 },
                new[] { 4, 6, 4, 4, 4, 3, 5, 1 },
                new[] { 3, 6, 1, 5, 1, 4, 1, 2 }),
            new Curl(new Stance(2, 5, 9, 5,
                    new[] { 10, 8, 12, 8, 13, 9, 6, 8, 7, 8, 7, 9 },
                    new[] { 9, 9, 11, 9, 12, 10, 7, 9, 8, 9, 9, 10, 5, 9, 4, 9, 3, 10, 3, 8, 1, 7, 1, 10 }),
                14, 7, 15, 2,
                new[] { 6, 6, 7, 4, 7, 3, 8, 1 },
                new[] { 4, 6, 4, 5, 4, 4, 4, 2 },
                new[] { 2, 7, 1, 7, 1, 6, 1, 4 }),
            new Curl(new Stance(1, 7, 8, 7,
                    new[] { 9, 10, 10, 10, 11, 11, 5, 11, 6, 11, 6, 11 },
                    new[] { 8, 11, 10, 11, 10, 12, 6, 11, 7, 11, 7, 12, 4, 11, 3, 11, 3, 12, 2, 10, 1, 10, 1, 12 }),
                12, 9, 13, 5,
                new[] { 6, 7, 8, 5, 9, 4, 10, 2 },
                new[] { 4, 7, 5, 4, 7, 2, 8, 1 },
                new[] { 2, 8, 2, 5, 2, 3, 3, 1 }),
            new Curl(new Stance(3, 5, 10, 4,
                    new[] { 11, 7, 13, 8, 15, 8, 7, 8, 8, 8, 8, 9 },
                    new[] { 10, 9, 12, 9, 13, 10, 8, 9, 9, 9, 10, 10, 6, 9, 5, 9, 6, 10, 4, 8, 2, 8, 3, 10 }),
                14, 4, 15, 1,
                new[] { 5, 6, 7, 4, 8, 3, 8, 1 },
                new[] { 4, 6, 4, 4, 3, 3, 3, 1 },
                new[] { 3, 7, 2, 6, 1, 6, 1, 7 }),
        };

        static readonly Curl[] QueenAway =
        {
            new Curl(new Stance(4, 5, 8, 4,
                    new[] { 5, 7, 2, 5, 0, 7, 13, 7, 15, 5, 17, 7 },
                    new[] { 5, 9, 2, 9, 1, 11, 6, 10, 4, 10, 4, 11, 13, 9, 15, 9, 16, 11, 12, 10, 13, 10, 13, 11 }),
                13, 4, 1, 4,
                new[] { 9, 8, 11, 6, 12, 3, 13, 1 },
                new[] { 8, 8, 5, 6, 4, 3, 3, 1 },
                new[] { 8, 8, 8, 6, 8, 3, 8, 1 }),
            new Curl(new Stance(4, 4, 9, 3,
                    new[] { 5, 6, 2, 6, 0, 7, 14, 6, 16, 6, 18, 7 },
                    new[] { 5, 8, 2, 8, 1, 9, 6, 9, 4, 9, 3, 10, 14, 8, 16, 8, 17, 9, 13, 9, 14, 9, 15, 10 }),
                14, 3, 1, 4,
                new[] { 9, 7, 12, 5, 14, 2, 14, 1 },
                new[] { 8, 7, 4, 5, 2, 4, 1, 3 },
                new[] { 8, 7, 7, 5, 7, 3, 6, 1 }),
            new Curl(new Stance(3, 6, 8, 5,
                    new[] { 4, 8, 2, 8, 0, 11, 12, 8, 14, 8, 16, 11 },
                    new[] { 4, 10, 2, 10, 1, 12, 5, 11, 4, 11, 4, 12, 12, 10, 14, 10, 15, 12, 11, 11, 12, 11, 12, 12 }),
                12, 4, 1, 4,
                new[] { 8, 9, 11, 7, 11, 4, 12, 2 },
                new[] { 7, 9, 5, 7, 5, 3, 6, 1 },
                new[] { 7, 9, 8, 7, 8, 4, 9, 1 }),
            new Curl(new Stance(5, 4, 9, 3,
                    new[] { 6, 6, 3, 5, 1, 5, 14, 6, 16, 5, 18, 5 },
                    new[] { 6, 8, 3, 7, 2, 9, 7, 9, 5, 9, 5, 10, 14, 8, 16, 7, 17, 9, 13, 9, 14, 9, 14, 10 }),
                14, 1, 2, 1,
                new[] { 11, 7, 13, 7, 14, 8, 15, 9 },
                new[] { 7, 7, 5, 7, 4, 8, 2, 9 },
                new[] { 9, 8, 9, 9, 9, 9, 9, 9 }),
        };

        static PixelImage DrawQueen(Rgba color, int frame, bool back, MonsterPose pose)
        {
            var s = Sheet(18, 13, color, "#FFD9A0", pose);
            s.Mark = Rgba.Hex("#C8FF60");
            s.MarkDark = Rgba.Hex("#6FA82E");
            s.Other = Rgba.Hex("#E0A83C");
            s.Pale = Rgba.Hex("#FFD860");
            s.Eye = pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s.Tone[0] : Rgba.Hex("#C8FF60");
            var curl = (back ? QueenAway : QueenSide)[(int)pose];
            var at = curl.At;
            Legs(s, at.Far, frame, true);
            if (back)
            {
                Arm(s, at.HeadX, at.HeadY + 2, curl.FarX + 2, curl.FarY + 4);
                s.Stamp(Claw, curl.FarX, curl.FarY);
                s.Lay(s.Tone[0], s.Tone[0]);
                Arm(s, at.HeadX + 3, at.HeadY + 2, curl.ClawX + 1, curl.ClawY + 4);
                s.Stamp(Claw, curl.ClawX, curl.ClawY);
                s.Lay(s.Tone[0], s.Tone[0]);
                s.Stamp(QueenNape, at.HeadX, at.HeadY);
                s.Stamp(Crown, at.HeadX + 1, at.HeadY - 2);
                s.Lay(s.Tone[0], s.Tone[0]);
                Legs(s, at.Near, frame, false, 2);
                s.Stamp(QueenRear, at.BodyX, at.BodyY);
                s.Lay(s.Tone[0], s.Tone[0]);
                for (int i = 0; i < 3; i++) Whip(s, curl.Tails[i], i == 0 ? DropFore : DropAft);
                return s.Image;
            }
            s.Stamp(FarClaw, curl.FarX, curl.FarY);
            s.Lay(s.Tone[0], s.Tone[0]);
            for (int i = 2; i >= 0; i--) Whip(s, curl.Tails[i], i == 0 || pose == MonsterPose.Strike ? DropFore : DropAft);
            s.Stamp(QueenBack, at.BodyX, at.BodyY);
            s.Lay(s.Tone[0], s.Tone[1]);
            Legs(s, at.Near, frame, false, 3);
            s.Stamp(QueenHead, at.HeadX, at.HeadY);
            s.Stamp(Crown, at.HeadX + 1, at.HeadY - 2);
            s.Lay(s.Tone[0], s.Tone[0]);
            s.Line(at.HeadX + 2, at.HeadY + 4, curl.ClawX, curl.ClawY + 2, s.Tone[3]);
            s.Stamp(QueenClaw, curl.ClawX, curl.ClawY);
            s.Lay(s.Tone[0], s.Tone[0]);
            return s.Image;
        }

        // One of her tails, a dot across: light and dark by turns up to the drop.
        static void Whip(Shell s, int[] line, string[] drop)
        {
            int last = line.Length - 2;
            for (int i = 0; i + 2 < last; i += 2) s.Line(line[i], line[i + 1], line[i + 2], line[i + 3], s.Tone[5]);
            for (int i = 0; i < last; i += 2) s.Dot(line[i], line[i + 1], s.Tone[4]);
            s.Stamp(drop, line[last], line[last + 1]);
            s.Lay(s.Tone[0], s.Tone[1]);
        }
    }
}
