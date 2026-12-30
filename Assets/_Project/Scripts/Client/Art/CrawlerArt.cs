using System;

namespace Game.Client
{
    // The small many-legged monsters (Docs/BossLook.md, 2026-12-31): the two spiderlings, the scorpions, the great crab
    // and the crystal mimic. Their legs were one leg set down again and again a dot apart, a comb under a smooth oval; here
    // each leg has its own reach and its own bend, those on the far side dark and thin, those on the near side lit and
    // rimmed, and the body is painted in the parts it has. Every pose is painted at its own size (CreatureArt.Monster made
    // them by doubling or dropping rows), and that size is the one it always had.
    static partial class CrawlerArt
    {
        // Off, each is drawn as it was, dot for dot.
        public static bool Spiderlings = true, Scorpions = true, Queen = true, GreatCrab = true, Mimic = true;

        // The picture of one of them, or null for another kind (or one that is off).
        public static PixelImage Draw(string id, Rgba color, int frame, MonsterView view, MonsterPose pose)
        {
            frame &= 1;
            bool back = view == MonsterView.Back;
            switch (id)
            {
                case "silk_spiderling": return Spiderlings ? DrawSpiderling(color, frame, back, pose, false) : null;
                case "crystal_hatchling": return Spiderlings ? DrawSpiderling(color, frame, back, pose, true) : null;
                case "sand_scorpion": return Scorpions ? DrawScorpion(color, frame, back, pose, false) : null;
                case "comet_stalker": return Scorpions ? DrawScorpion(color, frame, back, pose, true) : null;
                case "scorpion_queen": return Queen ? DrawQueen(color, frame, back, pose) : null;
                case "great_crab": return GreatCrab ? DrawCrab(color, frame, back, pose) : null;
                case "crystal_mimic": return Mimic ? DrawMimic(color, frame, back, pose) : null;
                default: return null;
            }
        }

        // How one stands: where its two halves lie (top left corners), and its legs, front to rear, each a hip, a knee and
        // a foot (x, y).
        sealed class Stance
        {
            public readonly int BodyX, BodyY, HeadX, HeadY;
            public readonly int[] Far, Near;
            public Stance(int bodyX, int bodyY, int headX, int headY, int[] far, int[] near)
            {
                BodyX = bodyX; BodyY = bodyY; HeadX = headX; HeadY = headY; Far = far; Near = near;
            }
        }

        static readonly Rgba Rage = Rgba.Hex("#FF4A3A"), Cold = Rgba.Hex("#1A1648");

        // A sheet for one of them in a pose, out of its size at rest with the rim: a dot lower and wider drawing back or
        // struck, a dot taller and narrower striking. Those are the sizes CreatureArt.Monster made, which the pictures'
        // places on the ground and over the head hang on.
        static Shell Sheet(int width, int height, Rgba color, string light, MonsterPose pose)
        {
            int grow = pose == MonsterPose.Strike ? 1 : pose == MonsterPose.Idle ? 0 : -1;
            return new Shell(width - grow, height + grow, color, Rgba.Hex(light));
        }

        // One picture being made, a part at a time: each part is painted on a sheet of its own and laid over what is there
        // with a rim about it.
        sealed class Shell
        {
            public readonly PixelImage Image;
            public readonly int W, H;
            // Its colour from dark to light: the rim, then five that turn cold going down and warm going up.
            public readonly Rgba[] Tone = new Rgba[6];
            // What else it is painted in, by letter.
            public Rgba Mark, MarkDark, Eye, Other, OtherDark, Pale, Maw;
            readonly PixelImage _part;

            public Shell(int width, int height, Rgba color, Rgba warm)
            {
                W = width; H = height;
                Image = new PixelImage(width, height);
                _part = new PixelImage(width, height);
                Tone[0] = color.Scale(0.17f).Mix(Cold, 0.18f);
                Tone[1] = color.Scale(0.42f).Mix(Cold, 0.24f);
                Tone[2] = color.Scale(0.70f).Mix(Cold, 0.12f);
                Tone[3] = color;
                Tone[4] = color.Mix(warm, 0.30f);
                Tone[5] = color.Mix(warm, 0.62f);
            }

            Rgba Of(char letter)
            {
                switch (letter)
                {
                    case '0': case '1': case '2': case '3': case '4': case '5': return Tone[letter - '0'];
                    case 'm': return Mark;
                    case 'n': return MarkDark;
                    case 'e': return Eye;
                    case 'o': return Other;
                    case 'd': return OtherDark;
                    case 'w': return Pale;
                    case 'r': return Maw;
                    default: return default;
                }
            }

            public void Dot(int x, int y, Rgba color)
            {
                if (_part.Inside(x, y)) _part[x, y] = color;
            }

            public void Stamp(string[] rows, int x, int y)
            {
                for (int row = 0; row < rows.Length; row++)
                    for (int at = 0; at < rows[row].Length; at++)
                    {
                        char letter = rows[row][at];
                        if (letter != '.') Dot(x + at, y + row, Of(letter));
                    }
            }

            public void Line(int x0, int y0, int x1, int y1, Rgba color)
            {
                int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
                if (steps == 0) { Dot(x0, y0, color); return; }
                for (int i = 0; i <= steps; i++)
                    Dot(x0 + Turn((x1 - x0) * i, steps), y0 + Turn((y1 - y0) * i, steps), color);
            }

            static int Turn(int value, int steps) => value >= 0 ? (value * 2 + steps) / (steps * 2) : -((-value * 2 + steps) / (steps * 2));

            // Lay down the part painted so far: its rim outside the body in one colour, over the body in another (clear
            // for none), then the part itself.
            public void Lay(Rgba outside, Rgba inside)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        if (_part.IsSet(x, y) || !Beside(x, y)) continue;
                        var rim = Image.IsSet(x, y) ? inside : outside;
                        if (rim.A > 0) Image[x, y] = rim;
                    }
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (_part.IsSet(x, y)) Image[x, y] = _part[x, y];
                _part.Wipe();
            }

            bool Beside(int x, int y) => _part.IsSet(x - 1, y) || _part.IsSet(x + 1, y) || _part.IsSet(x, y - 1) || _part.IsSet(x, y + 1);
        }
    }
}
