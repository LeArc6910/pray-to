namespace Game.Client
{
    // The spiderlings: a round belly with its mark carried behind a small low head, on eight legs bent high at the knee.
    // The silk one is soft and downy; the crystal one, on the same legs, is cut in faces and grows shards.
    static partial class CrawlerArt
    {
        static readonly string[] SilkBelly =
        {
            "..3443..",
            ".345543.",
            "234mmm32",
            "2333m322",
            "223mmm21",
            "12222211",
            ".111111.",
        };

        static readonly string[] SilkRump =
        {
            "..33443..",
            ".3445443.",
            "234mmm432",
            "2333m3322",
            "123mmm221",
            ".1222211.",
            "..11211..",
        };

        static readonly string[] SilkHead =
        {
            ".343.",
            "24443",
            "2333e",
            ".1221",
        };

        static readonly string[] SilkNape =
        {
            ".343.",
            "23443",
            "12332",
        };

        // The crystal one: a belly cut in flat faces, each lit whole, with three shards standing out of it.
        static readonly string[] CutBelly =
        {
            ".w......",
            ".mw..w..",
            ".5mn.mw.",
            "544mn4n3",
            "5444n332",
            "43333221",
            ".132211.",
        };

        static readonly string[] CutRump =
        {
            "....w....",
            ".w..mw...",
            ".mw.mn.w.",
            ".5m4mn4m3",
            "5444n43n2",
            "443333221",
            ".1332211.",
        };

        static readonly string[] CutHead =
        {
            ".543.",
            "54332",
            "4332e",
            ".2211",
        };

        static readonly string[] CutNape =
        {
            ".543.",
            "54332",
            "23221",
        };

        static readonly Stance[] SpiderSide =
        {
            new Stance(3, 1, 10, 4,
                new[] { 12, 4, 14, 1, 17, 5, 11, 4, 12, 2, 14, 3, 4, 5, 1, 3, 0, 7 },
                new[] { 12, 7, 15, 5, 16, 9, 11, 7, 13, 8, 12, 9, 9, 8, 7, 8, 6, 9, 4, 6, 2, 5, 1, 9 }),
            new Stance(2, 1, 9, 4,
                new[] { 11, 4, 12, 1, 16, 0, 12, 5, 15, 5, 16, 7, 3, 4, 0, 2, 0, 6 },
                new[] { 12, 6, 14, 4, 17, 2, 11, 7, 13, 7, 14, 8, 8, 7, 6, 7, 5, 8, 3, 6, 1, 5, 1, 8 }),
            new Stance(2, 1, 9, 6,
                new[] { 12, 6, 14, 3, 16, 8, 10, 6, 11, 3, 13, 4, 3, 5, 0, 4, 0, 8 },
                new[] { 12, 9, 14, 7, 15, 10, 10, 9, 11, 9, 11, 10, 7, 8, 6, 8, 4, 10, 4, 7, 2, 7, 1, 10 }),
            new Stance(4, 1, 11, 3,
                new[] { 13, 3, 16, 1, 18, 3, 12, 3, 13, 1, 14, 0, 5, 3, 2, 1, 0, 2 },
                new[] { 13, 6, 16, 6, 17, 8, 12, 6, 13, 7, 15, 8, 9, 7, 8, 7, 9, 8, 5, 6, 2, 6, 1, 8 }),
        };

        static readonly Stance[] SpiderBack =
        {
            new Stance(4, 2, 10, 1,
                new[] { 7, 4, 4, 1, 1, 3, 12, 3, 14, 0, 17, 3 },
                new[] { 6, 6, 2, 4, 1, 8, 6, 8, 4, 8, 4, 9, 12, 5, 15, 4, 16, 8, 11, 8, 13, 7, 13, 9 }),
            new Stance(3, 2, 10, 1,
                new[] { 6, 4, 3, 1, 0, 2, 13, 2, 15, 0, 18, 1 },
                new[] { 5, 6, 2, 5, 1, 8, 5, 8, 4, 8, 3, 8, 12, 4, 15, 3, 17, 6, 11, 7, 13, 6, 14, 8 }),
            new Stance(3, 3, 9, 1,
                new[] { 6, 4, 3, 2, 1, 4, 11, 2, 14, 0, 16, 2 },
                new[] { 5, 7, 2, 5, 1, 9, 5, 9, 4, 9, 3, 10, 11, 5, 14, 4, 15, 8, 10, 9, 12, 8, 12, 10 }),
            new Stance(5, 2, 11, 1,
                new[] { 7, 4, 4, 1, 2, 0, 13, 3, 16, 1, 18, 2 },
                new[] { 6, 6, 2, 5, 1, 7, 6, 8, 4, 8, 4, 8, 13, 5, 16, 5, 17, 7, 12, 8, 14, 7, 14, 8 }),
        };

        static PixelImage DrawSpiderling(Rgba color, int frame, bool back, MonsterPose pose, bool crystal)
        {
            var s = Sheet(18, 11, color, crystal ? "#EAF6FF" : "#E6C4F0", pose);
            s.Mark = Rgba.Hex(crystal ? "#8FE4FF" : "#9FE35D");
            s.MarkDark = Rgba.Hex("#4FA8DC");
            s.Pale = Rgba.Hex("#F2FDFF");
            s.Eye = pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s.Tone[0] : Rgba.Hex(crystal ? "#7A1C4E" : "#D8443A");
            var at = (back ? SpiderBack : SpiderSide)[(int)pose];
            Legs(s, at.Far, frame, true);
            if (back)
            {
                s.Stamp(crystal ? CutNape : SilkNape, at.HeadX, at.HeadY);
                s.Lay(s.Tone[0], s.Tone[0]);
                Legs(s, at.Near, frame, false);
                s.Stamp(crystal ? CutRump : SilkRump, at.BodyX, at.BodyY);
                s.Lay(s.Tone[0], s.Tone[0]);
                return s.Image;
            }
            s.Stamp(crystal ? CutBelly : SilkBelly, at.BodyX, at.BodyY);
            s.Lay(s.Tone[0], s.Tone[0]);
            // The head goes over the hips, or the legs would hide its eye.
            Legs(s, at.Near, frame, false);
            s.Stamp(crystal ? CutHead : SilkHead, at.HeadX, at.HeadY);
            s.Lay(s.Tone[0], s.Tone[0]);
            return s.Image;
        }

        // The legs of one side. The second picture is the other half of the step: every other leg reaches on while the
        // rest draw back.
        static void Legs(Shell s, int[] legs, int frame, bool far, int tone = 4)
        {
            for (int i = 0; i + 5 < legs.Length; i += 6)
            {
                int step = frame == 0 ? 0 : (i / 6 + (far ? 1 : 0)) % 2 == 0 ? 1 : -1;
                int footX = System.Math.Max(far ? 0 : 1, System.Math.Min(s.W - (far ? 1 : 2), legs[i + 4] + step)), footY = legs[i + 5];
                s.Line(legs[i + 2], legs[i + 3], footX, footY, s.Tone[far ? 1 : System.Math.Max(2, tone - 1)]);
                s.Line(legs[i], legs[i + 1], legs[i + 2], legs[i + 3], s.Tone[far ? 1 : tone]);
                if (far) { s.Lay(default, default); continue; }
                s.Dot(legs[i + 2], legs[i + 3], s.Tone[tone + 1]);
                s.Lay(s.Tone[0], s.Tone[0]);
            }
        }
    }
}
