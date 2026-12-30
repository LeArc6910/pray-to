using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The slime king, the big slime and the void splitter (SlimeArt.cs).
    static partial class SlimeArt
    {
        // ---- The slime king ----

        static readonly string[] Crown =
        {
            "..y.....g.....y.",
            "..Y....gyo....Y.",
            ".gyo..gyyyo..gyo",
            ".gyyogyyryyogyyo",
            ".gyyyyyrRryyyyyo",
            ".oyyyyyyryyyyoo.",
            ".OooyyoooooooOO.",
        };
        // His wide mouth, a fang at either end of it.
        static readonly string[] Grin =
        {
            "ee.............ee",
            ".eefeeeeeeeeefee.",
            "..kefeeeeeeefek..",
            ".....kkkkkkk.....",
        };
        static readonly string[] Page =
        {
            "..LLL...",
            ".LwlMMm.",
            "LlMMMMMm",
            "lMeMeMms",
            "MMMMMmms",
        };
        static readonly string[] Sword =
        {
            "........gg",
            ".......gyo",
            "...g..ko..",
            "...ogko...",
            "...iog....",
            "..iIs.og..",
            ".iIs......",
            "iIs.......",
            "Is........",
        };
        static readonly string[] Coin = { ".gy.", "gyyo", ".oo." };

        static PixelImage DrawKing(Jelly j)
        {
            j.Tones = Eight(j.Color, LeafWarm, LeafCold);
            float s = j.Frame;
            var lumps = new[]
            {
                // Broad shoulders under the crown, jowls either side, and the hem spread like a robe.
                new Lump(0, 0.46f, 0.70f, 0.54f, 1.0f),
                new Lump(-0.42f, 0.34f, 0.54f, 0.42f, 0.86f),
                new Lump(0.44f, 0.32f, 0.54f, 0.40f, 0.86f),
                new Lump(0.02f, 0.22f, 0.66f, 0.26f, 1.0f),
                new Lump(-0.80f, 0.13f, 0.20f, 0.18f, 0.38f),
                new Lump(0.80f, 0.13f, 0.20f, 0.18f, 0.38f),
            };
            var runs = j.Back
                ? new[] { new Run(-0.10f, 0.86f, -0.16f, 0.50f - 0.03f * s, 1.3f, 2.4f), new Run(0.26f, 0.84f, 0.34f, 0.60f + 0.03f * s, 1.1f, 1.9f), new Run(-0.52f, 0.68f, -0.64f, 0.36f, 1.0f, 2.0f) }
                : new[] { new Run(-0.70f, 0.56f, -0.80f, 0.28f - 0.03f * s, 1.1f, 2.1f), new Run(0.72f, 0.60f, 0.80f, 0.36f + 0.03f * s, 1.1f, 2.0f) };
            var toes = new[]
            {
                new Toe(-0.82f, 3.4f, 4.4f), new Toe(-0.49f - 0.02f * s, 3.0f, 3.2f), new Toe(-0.17f, 3.4f, 5.0f), new Toe(0.17f, 3.1f, 3.4f),
                new Toe(0.51f + 0.02f * s, 3.7f, 5.2f), new Toe(0.86f, 2.9f, 3.4f),
            };
            j.Lay(lumps, runs, toes, 547, 0.19f);

            var gold = new Dictionary<char, Rgba>
            {
                ['g'] = Rgba.Hex("#FFF0A8"), ['y'] = Rgba.Hex("#FFD04C"), ['Y'] = Rgba.Hex("#F6FBFF"), ['o'] = Rgba.Hex("#CC8A2A"), ['O'] = Rgba.Hex("#8A5220"),
                ['r'] = Rgba.Hex("#F0586A"), ['R'] = Rgba.Hex("#FFC8C0"),
                ['i'] = Rgba.Hex("#E6F2F0"), ['I'] = Rgba.Hex("#A9BEC4"), ['s'] = Rgba.Hex("#6E868E"), ['k'] = Rgba.Hex("#6A4428"),
            };
            int bob = j.Frame;
            // What was a knight's, and his purse.
            j.Sunk(Sword, gold, j.X(0.50f), j.Y(0.17f) - bob, 0.22f, j.Back);
            j.Sunk(Coin, gold, j.X(-0.58f), j.Y(0.22f), 0.20f);
            j.Sunk(Coin, gold, j.X(-0.36f), j.Y(0.17f), 0.30f);
            j.Bubble(j.X(0.16f), j.Y(0.16f) - bob, 1);
            j.Bubble(j.X(-0.10f), j.Y(0.20f), 0);
            Face(j, 0.60f, -0.31f, 0.27f, true);
            if (!j.Back) j.Put(Grin, new Dictionary<char, Rgba> { ['e'] = j.EyeInk, ['f'] = Rgba.Hex("#F2FFD8"), ['k'] = j.Tones[2] }, j.X(-0.02f) - 8, j.Y(0.42f) + (j.Pose == MonsterPose.Hurt ? 1 : 0));
            Gloss(j, true);
            var page = new Dictionary<char, Rgba>
            {
                ['L'] = j.Tones[6], ['l'] = j.Tones[5], ['M'] = j.Tones[4], ['m'] = j.Tones[3], ['s'] = j.Tones[2], ['w'] = Rgba.White, ['e'] = j.Back ? j.Tones[4] : j.EyeInk,
            };
            foreach (var (at, mirrored) in new[] { (-0.62f, false), (0.62f, false) })
            {
                int cx = j.X(at), foot = 0;
                while (foot < j.H + j.Top - 1 && !j.In(cx, foot)) foot++;
                j.Put(Page, page, cx - 4, foot - 3, mirrored, true);
            }
            j.Put(Crown, gold, j.W / 2 - 8, 0, j.Back, true);
            return j.Outlined();
        }

        // ---- The big slime ----

        // What is left of its last meal.
        static readonly string[] Bone =
        {
            ".....hhk",
            "....khhh",
            "..khhhHk",
            "hhhhHk..",
            "hhHkk...",
            "khHk....",
        };

        static PixelImage DrawBig(Jelly j)
        {
            j.Tones = Eight(j.Color, LeafWarm, LeafCold);
            float s = j.Frame;
            var lumps = new[]
            {
                new Lump(-0.06f, 0.46f, 0.76f, 0.54f, 1.0f),
                new Lump(0.36f, 0.38f, 0.62f, 0.52f, 0.92f),
                new Lump(-0.46f, 0.32f, 0.54f, 0.44f, 0.80f),
                new Lump(0.0f, 0.20f, 0.68f, 0.26f, 0.96f),
                new Lump(0.80f, 0.15f, 0.20f, 0.20f, 0.38f),
            };
            var runs = j.Back
                ? new[] { new Run(-0.16f, 0.80f, -0.26f, 0.42f - 0.04f * s, 1.0f, 1.9f), new Run(0.42f, 0.66f, 0.52f, 0.42f, 0.9f, 1.5f) }
                : new[] { new Run(0.56f, 0.66f, 0.70f, 0.42f - 0.04f * s, 0.9f, 1.7f) };
            var toes = new[] { new Toe(-0.78f, 2.5f, 2.6f), new Toe(-0.28f - 0.03f * s, 3.4f, 3.8f), new Toe(0.27f + 0.03f * s, 2.8f, 2.6f), new Toe(0.76f, 2.7f, 3.4f) };
            j.Lay(lumps, runs, toes, 823, 0.19f);
            var bone = new Dictionary<char, Rgba> { ['h'] = Rgba.Hex("#EFF3D2"), ['H'] = Rgba.Hex("#B4C096"), ['k'] = j.Tones[2] };
            j.Sunk(Bone, bone, j.X(j.Back ? 0.40f : -0.54f), j.Y(0.17f) + (j.Back ? -j.Frame : 1), 0.10f, !j.Back);
            j.Bubble(j.X(0.52f), j.Y(0.24f) - j.Frame, 0);
            j.Bubble(j.X(j.Back ? -0.52f : 0.14f), j.Y(0.22f), 1);
            j.Bubble(j.X(-0.36f), j.Y(0.38f) - j.Frame, 0);
            Face(j, 0.50f, -0.32f, 0.26f, false);
            Gloss(j, false);
            return j.Outlined();
        }

        // ---- The void splitter ----

        static PixelImage DrawSplitter(Jelly j)
        {
            j.Tones = Eight(j.Color, VoidWarm, VoidCold);
            float s = j.Frame == 0 ? -0.02f : 0.02f;
            var lumps = new[]
            {
                // Two that are still one: a cleft over the seam, the right half the heavier.
                new Lump(-0.24f - s, 0.56f, 0.50f, 0.43f, 0.92f),
                new Lump(0.25f + s, 0.56f, 0.51f, 0.44f, 0.94f),
                new Lump(-0.42f, 0.42f, 0.50f, 0.30f, 0.84f),
                new Lump(0.42f, 0.42f, 0.51f, 0.30f, 0.84f),
                new Lump(0.0f, 0.34f, 0.92f, 0.20f, 0.90f),
                // What it creeps on.
                new Lump(-0.72f + 2 * s, 0.13f, 0.13f, 0.17f, 0.24f),
                new Lump(-0.38f - 2 * s, 0.12f, 0.12f, 0.17f, 0.26f),
                new Lump(-0.02f + 2 * s, 0.13f, 0.11f, 0.15f, 0.26f),
                new Lump(0.36f - 2 * s, 0.12f, 0.13f, 0.17f, 0.26f),
                new Lump(0.72f + 2 * s, 0.13f, 0.12f, 0.16f, 0.24f),
            };
            j.Lay(lumps, Array.Empty<Run>(), Array.Empty<Toe>(), 977, 0.13f, 0.03f);
            var star = new Dictionary<char, Rgba> { ['s'] = Rgba.Hex("#F4ECFF"), ['S'] = Rgba.Hex("#B48CFF"), ['v'] = Rgba.Hex("#7A4CD0"), ['e'] = j.EyeInk };
            for (int y = j.H - 3; y < j.H; y++)
                for (int x = 0; x < j.W; x++) j.Turn(x, y, y == j.H - 3 ? -1 : -2);
            // A kernel in either half, already two.
            string[] kernel = { ".vv.", "vSSv", "vvSv", ".vv." };
            j.Sunk(kernel, star, j.X(-0.46f), j.Y(0.30f), 0.35f);
            j.Sunk(kernel, star, j.X(0.50f), j.Y(0.33f), 0.35f, true);
            // Stars in its dark, turning on and off.
            var stars = new (float X, float Y)[] { (-0.22f, 0.80f), (0.40f, 0.84f), (0.78f, 0.60f), (-0.78f, 0.40f), (0.24f, 0.34f) };
            for (int i = 0; i < stars.Length; i++)
                if (j.In(j.X(stars[i].X), j.Y(stars[i].Y))) j.Image[j.X(stars[i].X), j.Y(stars[i].Y)] = star[(i + j.Frame) % 2 == 0 ? 's' : 'S'];
            // The seam: a tear with light in it, running down in a zigzag; it widens in one step and closes in the next.
            int bottom = j.Y(0.22f);
            for (int y = 0; y <= bottom; y++)
            {
                int turn = y % 8, x = j.W / 2 + (turn < 2 ? 0 : turn < 4 ? 1 : turn < 6 ? 0 : -1);
                if (!j.In(x, y)) continue;
                bool wide = (y / 4 + j.Frame) % 2 == 0 && y > 4 && y < bottom - 2;
                j.Image[x, y] = star['s'];
                if (j.In(x - 1, y)) j.Image[x - 1, y] = wide ? star['S'] : j.Tones[1];
                if (j.In(x + 1, y)) j.Image[x + 1, y] = wide ? star['v'] : j.Tones[1];
            }
            // A paler skin round its eyes, which are as dark as it is.
            if (!j.Back)
                foreach (float at in new[] { -0.44f, 0.40f })
                    for (int y = -1; y <= 3; y++)
                        for (int x = -2; x <= 2; x++)
                            if (y is >= 0 and < 3 || x is > -2 and < 2) j.Turn(j.X(at) + x, j.Y(0.60f) + y, 1);
            Face(j, 0.60f, -0.44f, 0.40f, false);
            Gloss(j, false);
            return j.Outlined();
        }
    }
}
