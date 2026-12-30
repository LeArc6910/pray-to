using System;

namespace Game.Client
{
    // The great crab: a wide shell of swellings run together, lit as one from the upper left, with a lip under it,
    // barnacles and weed on it; stalked eyes, one pincer out of all measure held high and one small one low, and jointed
    // legs that each go their own way.
    static partial class CrawlerArt
    {
        // Where its parts are: the shell (how far from its place at rest), the eyes' feet, the great pincer and the small
        // one (top left corners), and which great pincer it is.
        sealed class Crab
        {
            public readonly int ShellX, ShellY, EyeX, EyeY, BigX, BigY, SmallX, SmallY;
            public readonly int[] Far, Near;
            public Crab(int shellX, int shellY, int eyeX, int eyeY, int bigX, int bigY, int smallX, int smallY, int[] far, int[] near)
            {
                ShellX = shellX; ShellY = shellY; EyeX = eyeX; EyeY = eyeY; BigX = bigX; BigY = bigY; SmallX = smallX; SmallY = smallY;
                Far = far; Near = near;
            }
        }

        // The swellings of its shell: middle and half sizes of each.
        static readonly float[] CrabShell = { 12f, 13.5f, 11.2f, 9.6f, 6.5f, 12.5f, 5.6f, 5.8f, 17f, 12.5f, 5.4f, 5.6f, 11.5f, 8.5f, 5f, 4f };
        static readonly float[] CrabShellBack = { 15.5f, 14.5f, 11.2f, 10f, 9.5f, 12.5f, 5.4f, 6f, 21.5f, 12.5f, 5.4f, 6f, 15.5f, 10f, 4.6f, 5.6f };

        static readonly string[] PincerOpen =
        {
            "...4444...",
            "..4555444.",
            ".45543.4mm",
            ".4544...nm",
            ".5443w....",
            ".44433w.w.",
            ".344433mmm",
            "..2333333n",
            "...22222..",
        };

        static readonly string[] PincerGape =
        {
            "....444mm.",
            "...5544.mm",
            "..4543...n",
            ".4544.....",
            ".5443w....",
            ".44433....",
            ".34443w.w.",
            "..23333mmm",
            "...22333n.",
        };

        static readonly string[] PincerShut =
        {
            "..4444....",
            ".45554444.",
            "4554443344m",
            "4544332wmmm",
            "544433www..",
            "444433333mm",
            "3444333333m",
            ".2333333mn.",
            "..222222...",
        };

        static readonly string[] SmallPincer =
        {
            ".444m.",
            "4543.m",
            "3443..",
            ".2333m",
        };

        static readonly string[] Crust =
        {
            ".wo..",
            "wodwo",
            ".oood",
        };

        static readonly string[] SmallCrust =
        {
            "wo.",
            "odw",
        };

        static readonly Crab[] CrabSide =
        {
            new Crab(0, 0, 15, 6, 21, 1, 23, 13,
                new[] { 7, 14, 4, 15, 3, 18, 12, 14, 11, 16, 10, 19, 17, 14, 18, 16, 18, 19 },
                new[] { 6, 14, 2, 13, 1, 20, 9, 14, 7, 16, 6, 20, 15, 14, 15, 16, 14, 20, 18, 13, 22, 15, 22, 20 }),
            new Crab(0, 0, 14, 6, 24, 1, 25, 11,
                new[] { 7, 14, 3, 14, 2, 16, 12, 14, 11, 15, 10, 16, 18, 14, 21, 14, 21, 16 },
                new[] { 6, 14, 1, 12, 1, 17, 9, 14, 6, 14, 5, 17, 15, 14, 16, 15, 15, 17, 19, 13, 24, 14, 25, 17 }),
            new Crab(-1, 2, 14, 8, 18, 7, 22, 17,
                new[] { 6, 16, 4, 17, 4, 21, 11, 16, 11, 18, 11, 21, 16, 16, 16, 18, 17, 21 },
                new[] { 5, 16, 2, 15, 1, 22, 8, 16, 7, 18, 7, 22, 13, 16, 14, 18, 14, 22, 17, 16, 19, 18, 20, 22 }),
            new Crab(1, 0, 16, 6, 23, 1, 25, 10,
                new[] { 8, 14, 3, 14, 1, 15, 13, 14, 12, 16, 12, 17, 18, 14, 20, 15, 22, 17 },
                new[] { 7, 14, 2, 14, 2, 18, 10, 14, 8, 15, 9, 18, 16, 14, 16, 16, 17, 18, 19, 13, 23, 14, 26, 17 }),
        };

        static readonly Crab[] CrabAway =
        {
            new Crab(0, 0, 14, 5, 21, 1, 1, 4,
                new[] { 7, 12, 3, 10, 0, 14, 24, 12, 28, 10, 31, 14 },
                new[] { 6, 13, 2, 13, 1, 18, 8, 15, 4, 16, 4, 20, 11, 16, 9, 17, 9, 20, 25, 13, 28, 13, 29, 18, 23, 15, 26, 16, 26, 20, 20, 16, 21, 17, 21, 20 }),
            new Crab(1, 0, 14, 5, 24, 1, 1, 2,
                new[] { 8, 12, 3, 10, 0, 12, 26, 12, 31, 10, 34, 12 },
                new[] { 7, 13, 2, 13, 1, 16, 9, 15, 4, 15, 3, 17, 12, 16, 9, 16, 8, 17, 26, 13, 31, 13, 32, 16, 24, 15, 28, 15, 29, 17, 21, 16, 23, 16, 24, 17 }),
            new Crab(-1, 2, 13, 7, 17, 1, 1, 6,
                new[] { 6, 14, 3, 13, 0, 18, 23, 14, 26, 13, 29, 18 },
                new[] { 5, 15, 2, 16, 1, 21, 7, 17, 4, 18, 4, 22, 10, 18, 8, 19, 8, 22, 24, 15, 27, 16, 27, 21, 22, 17, 24, 18, 24, 22, 19, 18, 20, 19, 20, 22 }),
            new Crab(1, 0, 15, 5, 23, 1, 2, 1,
                new[] { 8, 12, 3, 9, 1, 9, 25, 12, 30, 9, 32, 9 },
                new[] { 7, 13, 2, 12, 2, 16, 9, 15, 5, 15, 6, 18, 12, 16, 10, 16, 11, 18, 26, 13, 31, 12, 31, 16, 24, 15, 27, 15, 27, 18, 21, 16, 22, 16, 22, 18 }),
        };

        static PixelImage DrawCrab(Rgba color, int frame, bool back, MonsterPose pose)
        {
            int wider = pose == MonsterPose.Windup ? 3 : pose == MonsterPose.Strike ? -2 : pose == MonsterPose.Hurt ? 2 : 0;
            var s = new Shell(32 + wider, 22 - wider, color, Rgba.Hex("#E4F6D8"))
            {
                Mark = Rgba.Hex("#E86A5A"), MarkDark = Rgba.Hex("#A8383A"), Pale = Rgba.Hex("#F0ECDC"), Other = Rgba.Hex("#B4AE98"), OtherDark = Rgba.Hex("#4A4A48"),
            };
            s.Eye = back ? s.Tone[2] : pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s.Tone[1] : s.Mark;
            var at = (back ? CrabAway : CrabSide)[(int)pose];
            var great = pose == MonsterPose.Strike ? PincerShut : pose == MonsterPose.Idle && frame == 0 ? PincerOpen : PincerGape;
            Legs(s, at.Far, frame, true);
            if (back)
            {
                // Its pincers and its eyes are beyond the shell.
                Pincers(s, at, great, at.ShellX + 23, at.ShellX + 7, 10 + at.ShellY);
                Stalks(s, at);
                Shanks(s, at.Near, frame);
                Mound(s, CrabShellBack, at.ShellX, at.ShellY, 17 + at.ShellY, 6f);
                Overgrowth(s, at.ShellX + 4, at.ShellY);
                return s.Image;
            }
            Stalks(s, at);
            Mound(s, CrabShell, at.ShellX, at.ShellY, 14 + at.ShellY, 1.6f);
            Overgrowth(s, at.ShellX, at.ShellY);
            Shanks(s, at.Near, frame);
            Pincers(s, at, great, at.ShellX + 20, at.ShellX + 20, 12 + at.ShellY);
            return s.Image;
        }

        static void Stalks(Shell s, Crab at)
        {
            for (int i = 0; i < 2; i++)
            {
                int x = at.EyeX + i * 4, y = at.EyeY;
                s.Line(x, y, x, y - 2, s.Tone[3]);
                s.Dot(x, y - 3, s.Tone[1]);
                s.Dot(x + 1, y - 3, s.Eye);
                s.Dot(x, y - 4, s.Tone[2]);
                s.Dot(x + 1, y - 4, s.Tone[1]);
                s.Lay(s.Tone[0], s.Tone[0]);
            }
        }

        static void Pincers(Shell s, Crab at, string[] great, int fromBig, int fromSmall, int fromY)
        {
            int toX = at.BigX + 3, toY = Math.Min(at.BigY + 8, fromY);
            for (int i = 0; i < 3; i++) s.Line(fromBig - 1 + i, fromY, toX - 1 + i, toY, s.Tone[4 - i]);
            s.Lay(s.Tone[0], s.Tone[0]);
            s.Stamp(great, at.BigX, at.BigY);
            s.Lay(s.Tone[0], s.Tone[0]);
            for (int i = 0; i < 2; i++) s.Line(fromSmall + 1, fromY + 1 + i, at.SmallX + 1, at.SmallY + 1 + i, s.Tone[3 - i]);
            s.Lay(s.Tone[0], s.Tone[0]);
            s.Stamp(SmallPincer, at.SmallX, at.SmallY);
            s.Lay(s.Tone[0], s.Tone[0]);
        }

        // Its legs on the near side: two dots thick to the last joint and down it, and a sharp dark foot.
        static void Shanks(Shell s, int[] legs, int frame)
        {
            for (int i = 0; i + 5 < legs.Length; i += 6)
            {
                int step = frame == 0 ? 0 : i / 6 % 2 == 0 ? 1 : -1;
                int kneeX = legs[i + 2], kneeY = legs[i + 3], footX = Math.Max(1, Math.Min(s.W - 2, legs[i + 4] + step)), footY = legs[i + 5];
                int side = kneeX < legs[i] ? 1 : -1;
                s.Line(kneeX + side, kneeY + 1, footX + side, footY - 2, s.Tone[1]);
                s.Line(kneeX, kneeY, footX, footY, s.Tone[2]);
                s.Line(legs[i], legs[i + 1] + 1, kneeX, kneeY + 1, s.Tone[2]);
                s.Line(legs[i], legs[i + 1], kneeX, kneeY, s.Tone[3]);
                s.Dot(kneeX, kneeY, s.Tone[5]);
                s.Dot(footX, footY, s.Tone[1]);
                s.Lay(s.Tone[0], s.Tone[0]);
            }
        }

        // A shell: where its swellings overlap the highest is seen, with a crease between, and it ends in a lip that comes
        // up at either end.
        static void Mound(Shell s, float[] lumps, int offX, int offY, int low, float curl)
        {
            for (int x = 1; x < s.W - 1; x++)
            {
                float reach = Math.Abs(x - offX - lumps[0]) / lumps[2];
                int lip = low - (int)(curl * reach * reach * reach + 0.5f);
                for (int y = 1; y <= lip; y++)
                {
                    float best = 0f, second = 0f, light = 0f;
                    for (int i = 0; i < lumps.Length; i += 4)
                    {
                        float dx = (x - offX - lumps[i]) / lumps[i + 2], dy = (y - offY - lumps[i + 1]) / lumps[i + 3], z = 1f - dx * dx - dy * dy;
                        if (z <= 0f) continue;
                        z = (float)Math.Sqrt(z);
                        // The small ones ride on the great one.
                        float high = i == 0 ? z : 0.42f + z * 0.62f;
                        if (high > best) { second = best; best = high; light = -0.46f * dx - 0.62f * dy + 0.42f * z; }
                        else if (high > second) second = high;
                    }
                    if (best <= 0f) continue;
                    int tone = light > 0.80f ? 5 : light > 0.56f ? 4 : light > 0.24f ? 3 : 2;
                    if (best - second < 0.035f && tone > 2) tone--;
                    if (y == lip) tone = 1;
                    else if (y == lip - 1) tone = (x - offX) % 3 == 0 ? 2 : light > 0.1f ? 4 : 3;
                    else if (y == lip - 2) tone = Math.Min(tone, 2);
                    s.Dot(x, y, s.Tone[tone]);
                }
            }
            s.Lay(s.Tone[0], s.Tone[0]);
        }

        // What has settled on the shell.
        static void Overgrowth(Shell s, int x, int y)
        {
            var weed = Rgba.Hex("#7A9A40");
            var weedDark = Rgba.Hex("#4C6A34");
            s.Line(x + 7, y + 5, x + 10, y + 4, weed);
            s.Line(x + 6, y + 6, x + 8, y + 6, weed);
            s.Dot(x + 10, y + 5, weedDark);
            s.Dot(x + 7, y + 7, weedDark);
            s.Dot(x + 17, y + 10, weed);
            s.Line(x + 18, y + 10, x + 18, y + 11, weedDark);
            s.Lay(default, default);
            // Three crusts of barnacles, no two alike (a pair of rings would be a pair of eyes).
            s.Stamp(Crust, x + 11, y + 6);
            s.Stamp(SmallCrust, x + 4, y + 10);
            s.Dot(x + 16, y + 9, s.Pale);
            s.Dot(x + 16, y + 10, s.Other);
            s.Lay(default, default);
        }
    }
}
