using System;

namespace Game.Client
{
    // The small prowlers (Docs/BossLook.md, 2026-12-31): the frost wolf, the two rats, the two stalkers of the abyss, the
    // void eye and the tide spirits' chief. They were smooth boxes on combs of legs, told apart by colour alone; here each
    // is put together from the parts it has (a brush, a haunch, a muzzle, a lid), every part painted in what it is made of
    // and rimmed against the one behind it, the far side dark and the near side lit. Every pose is painted at its own size
    // (CreatureArt.Monster made them by doubling or dropping rows), and that size is the one it always had.
    static partial class ProwlerArt
    {
        // Off, each is drawn as it was, dot for dot.
        public static bool Wolf = true, Rats = true, Stalkers = true, VoidEye = true, TideChief = true;

        // The picture of one of them, or null for another kind (or one that is off).
        public static PixelImage Draw(string id, Rgba color, int frame, MonsterView view, MonsterPose pose)
        {
            frame &= 1;
            bool back = view == MonsterView.Back;
            switch (id)
            {
                case "frost_wolf": return Wolf ? DrawWolf(color, frame, back, pose) : null;
                case "cave_rat": return Rats ? DrawCaveRat(color, frame, back, pose) : null;
                case "plague_rat": return Rats ? DrawPlagueRat(color, frame, back, pose) : null;
                case "abyss_stalker": return Stalkers ? DrawAbyssStalker(color, frame, back, pose) : null;
                case "shadow_stalker": return Stalkers ? DrawShadowStalker(color, frame, back, pose) : null;
                case "void_eye": return VoidEye ? DrawVoidEye(color, frame, back, pose) : null;
                case "tide_chief": return TideChief ? DrawTideChief(color, frame, back, pose) : null;
                default: return null;
            }
        }

        static readonly Rgba Rage = Rgba.Hex("#FF4A3A"), Night = Rgba.Hex("#141040");

        // A sheet for one of them in a pose, out of its size at rest with the rim: lower and wider drawing back or struck,
        // a dot taller and narrower striking. Those are the sizes CreatureArt.Monster made, which the pictures' places on
        // the ground and over the head hang on: fourteen rows of body crouch by two.
        static Hide Sheet(int width, int height, Rgba color, Rgba light, MonsterPose pose)
        {
            int grow = pose == MonsterPose.Strike ? 1 : pose == MonsterPose.Idle ? 0 : pose == MonsterPose.Windup && height >= 16 ? -2 : -1;
            return new Hide(width - grow, height + grow, color, light);
        }

        // One picture being made, a part at a time: each part is painted on a sheet of its own and laid over what is there
        // with a rim about it.
        sealed class Hide
        {
            public readonly PixelImage Image;
            public readonly int W, H;
            // Its colour from dark to light: the rim, then five that turn cold going down and towards the light going up.
            public readonly Rgba[] Tone = new Rgba[6];
            readonly PixelImage _part;
            // What else it is painted in, by letter.
            readonly Rgba[] _other = new Rgba[26];

            public Hide(int width, int height, Rgba color, Rgba light)
            {
                W = width; H = height;
                Image = new PixelImage(width, height);
                _part = new PixelImage(width, height);
                Tone[0] = color.Scale(0.17f).Mix(Night, 0.18f);
                Tone[1] = color.Scale(0.42f).Mix(Night, 0.24f);
                Tone[2] = color.Scale(0.70f).Mix(Night, 0.12f);
                Tone[3] = color;
                Tone[4] = color.Mix(light, 0.30f);
                Tone[5] = color.Mix(light, 0.62f);
            }

            public Rgba this[char letter]
            {
                get => letter >= 'a' ? _other[letter - 'a'] : Tone[letter - '0'];
                set => _other[letter - 'a'] = value;
            }

            public void Dot(int x, int y, Rgba color)
            {
                if (_part.Inside(x, y)) _part[x, y] = color;
            }

            // Rows of letters, '.' for nothing.
            public Hide Stamp(int x, int y, params string[] rows)
            {
                for (int row = 0; row < rows.Length; row++)
                    for (int at = 0; at < rows[row].Length; at++)
                        if (rows[row][at] != '.') Dot(x + at, y + row, this[rows[row][at]]);
                return this;
            }

            // A line bent at its corners (x, y after x, y), in one colour or in one for each stretch.
            public Hide Bend(string letters, params int[] at)
            {
                for (int i = at.Length - 4; i >= 0; i -= 2) Line(at[i], at[i + 1], at[i + 2], at[i + 3], this[letters[Math.Min(i / 2, letters.Length - 1)]]);
                return this;
            }

            void Line(int x0, int y0, int x1, int y1, Rgba color)
            {
                int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
                if (steps == 0) { Dot(x0, y0, color); return; }
                for (int i = 0; i <= steps; i++)
                    Dot(x0 + Turn((x1 - x0) * i, steps), y0 + Turn((y1 - y0) * i, steps), color);
            }

            static int Turn(int value, int steps) => value >= 0 ? (value * 2 + steps) / (steps * 2) : -((-value * 2 + steps) / (steps * 2));

            // A round of flesh in the box from (x, y), lit from over the left shoulder, its light in bands and not in dots.
            public Hide Ball(int x, int y, int width, int height)
            {
                for (int row = 0; row < height; row++)
                    for (int at = 0; at < width; at++)
                    {
                        float across = (at * 2 + 1 - width) / (float)width, down = (row * 2 + 1 - height) / (float)height;
                        if (across * across + down * down > 1f) continue;
                        float lit = -0.45f * across - 0.85f * down;
                        Dot(x + at, y + row, Tone[lit > 0.62f ? 5 : lit > 0.28f ? 4 : lit > -0.30f ? 3 : lit > -0.66f ? 2 : 1]);
                    }
                return this;
            }

            // Lay down the part painted so far: its rim, dark outside the body and in the given tone over it ('.' for none),
            // then the part itself.
            public Hide Lay(char inside = '0')
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        if (_part.IsSet(x, y) || !Beside(x, y)) continue;
                        if (!Image.IsSet(x, y)) Image[x, y] = Tone[0];
                        else if (inside != '.') Image[x, y] = this[inside];
                    }
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (_part.IsSet(x, y)) Image[x, y] = _part[x, y];
                _part.Wipe();
                return this;
            }

            bool Beside(int x, int y) => _part.IsSet(x - 1, y) || _part.IsSet(x + 1, y) || _part.IsSet(x, y - 1) || _part.IsSet(x, y + 1);
        }
    }
}
