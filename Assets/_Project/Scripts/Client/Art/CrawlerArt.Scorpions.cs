namespace Game.Client
{
    // The scorpions: a low back of plates, a pair of pincers held up before it and a tail of beads curled over it, each
    // pose with the tail somewhere else (cocked, lashed over the head, thrown back). The sand scorpion is worn hide; the
    // comet stalker is a scorched stone with fire in its seams and a comet for a sting.
    static partial class CrawlerArt
    {
        // How a scorpion stands, on top of the rest: its pincers (top left corners, near then far) and its tail, bead by
        // bead from the root (top left corners), the last being its sting.
        sealed class Curl
        {
            public readonly Stance At;
            public readonly int ClawX, ClawY, FarX, FarY;
            public readonly int[][] Tails;
            public Curl(Stance at, int clawX, int clawY, int farX, int farY, params int[][] tails)
            {
                At = at; ClawX = clawX; ClawY = clawY; FarX = farX; FarY = farY; Tails = tails;
            }
        }

        static readonly string[] SandBack =
        {
            "..455544.",
            ".45434433",
            "344244233",
            "233133122",
            ".2212211.",
        };

        static readonly string[] SandRear =
        {
            "...34543..",
            ".344554433",
            ".112222111",
            "3445544332",
            "1122222111",
            ".23344321.",
            "..112211..",
        };

        static readonly string[] SandHead =
        {
            "443.",
            "344e",
            "2332",
            ".11.",
        };

        static readonly string[] SandNape =
        {
            ".343.",
            "23432",
        };

        static readonly string[] CometBack =
        {
            "..433.32.",
            ".4332m322",
            "332mm2m22",
            "221122121",
            ".1111111.",
        };

        static readonly string[] CometRear =
        {
            "...4332...",
            ".43322332.",
            "332mm22m22",
            "22n222mm21",
            "32222n2221",
            ".1m221122.",
            "..111111..",
        };

        static readonly string[] CometHead =
        {
            ".43.",
            "432e",
            "32m2",
            ".11.",
        };

        static readonly string[] CometNape =
        {
            ".432.",
            "23322",
        };

        static readonly string[] Claw =
        {
            "o..o",
            "5..4",
            "4434",
            "3443",
            ".32.",
        };

        static readonly string[] FarClaw =
        {
            "2.2",
            "222",
            ".1.",
        };

        static readonly string[] CometSting =
        {
            ".w.",
            "wwm",
            ".m.",
        };

        static readonly string[] SandSting =
        {
            "om",
            ".n",
        };

        static readonly Curl[] ScorpionSide =
        {
            new Curl(new Stance(3, 5, 10, 5,
                    new[] { 10, 8, 11, 8, 12, 10, 7, 8, 8, 9, 8, 10 },
                    new[] { 10, 9, 11, 9, 13, 11, 8, 9, 9, 10, 9, 11, 6, 9, 5, 9, 5, 11, 4, 8, 2, 8, 1, 11 }),
                13, 1, 14, 7,
                new[] { 3, 5, 1, 4, 1, 2, 3, 1, 5, 1, 7, 2 }),
            new Curl(new Stance(3, 5, 10, 5,
                    new[] { 10, 8, 12, 8, 13, 9, 7, 8, 8, 8, 8, 9 },
                    new[] { 11, 8, 12, 9, 15, 10, 9, 9, 10, 9, 10, 10, 6, 9, 5, 9, 4, 10, 4, 8, 2, 7, 1, 10 }),
                14, 1, 12, 1,
                new[] { 3, 5, 1, 5, 0, 3, 1, 1, 3, 0, 5, 1 }),
            new Curl(new Stance(2, 6, 9, 7,
                    new[] { 10, 9, 11, 10, 12, 11, 7, 10, 7, 11, 7, 11 },
                    new[] { 9, 10, 11, 10, 12, 12, 7, 11, 8, 11, 8, 12, 5, 11, 4, 11, 4, 12, 3, 10, 2, 10, 1, 12 }),
                12, 7, 13, 4,
                new[] { 2, 6, 1, 4, 2, 2, 4, 1, 6, 1, 8, 2, 10, 3 }),
            new Curl(new Stance(4, 5, 11, 4,
                    new[] { 11, 7, 13, 8, 15, 8, 8, 8, 9, 8, 9, 9 },
                    new[] { 12, 8, 13, 9, 14, 10, 9, 9, 10, 9, 11, 10, 7, 9, 6, 9, 7, 10, 5, 8, 3, 8, 3, 10 }),
                14, 1, 15, 6,
                new[] { 4, 5, 2, 5, 1, 7, 0, 9 }),
        };

        static readonly Curl[] ScorpionBack =
        {
            new Curl(new Stance(4, 4, 8, 3,
                    new[] { 5, 6, 2, 6, 0, 8, 13, 6, 15, 6, 17, 8 },
                    new[] { 5, 8, 2, 8, 1, 10, 6, 9, 4, 9, 4, 11, 13, 8, 15, 8, 16, 10, 12, 9, 13, 9, 13, 11 }),
                13, 1, 1, 1,
                new[] { 8, 9, 8, 7, 7, 5, 6, 3, 7, 1, 9, 1 }),
            new Curl(new Stance(4, 4, 9, 3,
                    new[] { 5, 6, 2, 6, 0, 7, 14, 6, 16, 6, 18, 7 },
                    new[] { 5, 8, 2, 8, 1, 9, 6, 9, 4, 9, 3, 10, 14, 8, 16, 8, 17, 9, 13, 9, 14, 9, 15, 10 }),
                14, 1, 9, 0,
                new[] { 9, 9, 7, 8, 5, 7, 3, 6, 1, 4, 1, 2, 3, 1 }),
            new Curl(new Stance(3, 5, 7, 4,
                    new[] { 4, 7, 2, 7, 0, 10, 12, 7, 14, 7, 16, 10 },
                    new[] { 4, 9, 2, 9, 1, 12, 5, 10, 4, 10, 4, 12, 12, 9, 14, 9, 15, 12, 11, 10, 12, 10, 12, 12 }),
                12, 2, 2, 2,
                new[] { 7, 11, 7, 9, 7, 7, 7, 5, 7, 3, 8, 1, 10, 1 }),
            new Curl(new Stance(5, 4, 9, 3,
                    new[] { 6, 6, 3, 5, 1, 5, 14, 6, 16, 5, 18, 5 },
                    new[] { 6, 8, 3, 7, 2, 9, 7, 9, 5, 9, 5, 10, 14, 8, 16, 7, 17, 9, 13, 9, 14, 9, 14, 10 }),
                14, 1, 2, 1,
                new[] { 8, 8, 6, 8, 4, 9, 2, 8, 1, 6 }),
        };

        static PixelImage DrawScorpion(Rgba color, int frame, bool back, MonsterPose pose, bool comet)
        {
            var s = Sheet(18, 13, color, comet ? "#FFF0A8" : "#FFE8B4", pose);
            s.Mark = Rgba.Hex(comet ? "#FFD45A" : "#F0B040");
            s.MarkDark = Rgba.Hex(comet ? "#D8502C" : "#B8641E");
            s.Other = Rgba.Hex(comet ? "#FFE69A" : "#F0D090");
            s.Pale = Rgba.Hex("#FFFBE0");
            s.Eye = pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s.Tone[1] : Rgba.Hex(comet ? "#7A1E14" : "#5A1E10");
            var curl = (back ? ScorpionBack : ScorpionSide)[(int)pose];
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
                s.Stamp(comet ? CometNape : SandNape, at.HeadX, at.HeadY);
                s.Lay(s.Tone[0], s.Tone[0]);
                Legs(s, at.Near, frame, false, 3);
                s.Stamp(comet ? CometRear : SandRear, at.BodyX, at.BodyY);
                s.Lay(s.Tone[0], s.Tone[0]);
                Tail(s, curl.Tails[0], comet ? CometSting : SandSting);
                return s.Image;
            }
            s.Stamp(FarClaw, curl.FarX, curl.FarY);
            s.Lay(s.Tone[0], s.Tone[0]);
            Tail(s, curl.Tails[0], comet ? CometSting : SandSting);
            s.Stamp(comet ? CometBack : SandBack, at.BodyX, at.BodyY);
            s.Lay(s.Tone[0], s.Tone[0]);
            Legs(s, at.Near, frame, false, 3);
            Arm(s, at.HeadX + 1, at.HeadY + 3, curl.ClawX + 1, curl.ClawY + 4);
            s.Stamp(comet ? CometHead : SandHead, at.HeadX, at.HeadY);
            s.Lay(s.Tone[0], s.Tone[0]);
            s.Stamp(Claw, curl.ClawX, curl.ClawY);
            s.Lay(s.Tone[0], s.Tone[0]);
            return s.Image;
        }

        // The arm a pincer is on, bent at the elbow.
        static void Arm(Shell s, int x0, int y0, int x1, int y1)
        {
            s.Line(x0, y0, x1, y0, s.Tone[2]);
            s.Line(x1, y0, x1, y1, s.Tone[3]);
        }

        // A tail of beads two dots across, each with its own light above and seam below, and what it ends in.
        static void Tail(Shell s, int[] beads, string[] sting)
        {
            int last = beads.Length - 2;
            for (int i = 0; i < last; i += 2)
            {
                int light = i % 4 == 0 ? 5 : 4;
                s.Dot(beads[i], beads[i + 1], s.Tone[light]);
                s.Dot(beads[i] + 1, beads[i + 1], s.Tone[light - 1]);
                s.Dot(beads[i], beads[i + 1] + 1, s.Tone[3]);
                s.Dot(beads[i] + 1, beads[i + 1] + 1, s.Tone[2]);
            }
            s.Stamp(sting, beads[last], beads[last + 1]);
            s.Lay(s.Tone[0], s.Tone[0]);
        }
    }
}
