using System;

namespace Game.Client
{
    // The finish on a boss in armour (Docs/BossLook.md 2, 2026-12-31): its small picture, drawn as pieces with a black
    // line round each in two or three flat tones, looked at once more. What each pixel is made of is told apart; the
    // black inside the body becomes the shade of what lies beside it; one light falls over the whole of it from the upper
    // left; and each stuff takes the light in its own way (a plate has a worn bright lip and a dark foot, cloth hangs in
    // folds, hair runs in strands, straw in ribs). The silhouette stays as it is to the pixel, and so do the lights and
    // darks of the picture, so who it is does not change.
    //
    // Each boss keeps its own colours and says what is what (SamuraiArt.Plate.cs, GeneralArt.Plate.cs, KnightArt.Plate.cs,
    // GateTwinsArt.Plate.cs). A view is studied once and kept; what is done each frame is only the shadow of one part on
    // another and the dark edge where a part has come away from the body.
    static class PlateWork
    {
        [Flags]
        public enum Trait
        {
            None = 0,
            // The black lines inside the body gone into the shade of what they part.
            Joined = 1,
            // One light over the whole body, its shadows cold and its lights warm.
            Light = 2,
            // The outline in the colour of what it goes round, paler toward the light.
            Edge = 4,
            // Plate, lacquer, cloth, leather, hair, straw and skin each with a surface of their own.
            Grain = 8,
            All = Joined | Light | Edge | Grain,
        }

        public enum Stuff : byte
        {
            None,
            // Left just as it is in the picture (an eye, a tooth).
            Keep,
            Ink,
            Plate,
            // Rows of small lacquered plates laced together.
            Lacquer,
            Cloth,
            Leather,
            Straw,
            Hair,
            Skin,
            Bone,
        }

        // A view looked at once: what each pixel is, how lit (0 the ramp's darkest, 1 its brightest), and whether it is the
        // outline.
        public sealed class Study
        {
            public int Width, Height;
            public Stuff[,] Of;
            public float[,] Lit;
            public bool[,] Rim;
            // What the picture has black.
            public bool[,] Black;
        }

        public static float Lum(Rgba c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

        public static float Clamp(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        // A colour of a ramp. Held to steps, so a surface is made of a few clear tones and not of a smear.
        public static Rgba Tone(Rgba[] ramp, float v, int steps = 3)
        {
            int top = (ramp.Length - 1) * steps;
            int k = (int)(Clamp(v) * top + 0.5f);
            int i = Math.Min(ramp.Length - 2, k / steps);
            return ramp[i].Mix(ramp[i + 1], (k - i * steps) / (float)steps);
        }

        // How far along a ramp a brightness lies.
        public static float Along(Rgba[] ramp, float lum)
        {
            for (int i = 0; i < ramp.Length - 1; i++)
            {
                float a = Lum(ramp[i]), b = Lum(ramp[i + 1]);
                if (lum <= b || i == ramp.Length - 2) return Clamp((i + (b > a ? (lum - a) / (b - a) : 0)) / (ramp.Length - 1));
            }
            return 1;
        }

        static readonly (int X, int Y)[] Round = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1) };

        // fine: where the picture is small and exact (a face), and is not smoothed.
        public static Study Look(int width, int height, Func<int, int, Stuff> stuff, Func<int, int, float> lit, Trait traits, int salt, float light = 1, Func<int, int, bool> fine = null)
        {
            var s = new Study { Width = width, Height = height, Of = new Stuff[width, height], Lit = new float[width, height], Rim = new bool[width, height] };
            var ink = s.Black = new bool[width, height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    s.Of[x, y] = stuff(x, y);
                    ink[x, y] = s.Of[x, y] == Stuff.Ink;
                    if (s.Of[x, y] != Stuff.None) s.Lit[x, y] = lit(x, y);
                }
            Stuff At(int x, int y) => x >= 0 && y >= 0 && x < width && y < height ? s.Of[x, y] : Stuff.None;
            bool Inked(int x, int y) => x >= 0 && y >= 0 && x < width && y < height && ink[x, y];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    s.Rim[x, y] = ink[x, y] && (At(x - 1, y) == Stuff.None || At(x + 1, y) == Stuff.None || At(x, y - 1) == Stuff.None || At(x, y + 1) == Stuff.None);

            // A lone pixel of one stuff in the middle of another is a speck the picture was drawn with: it goes. And along a
            // row of small plates the tone runs on, not from pixel to pixel.
            if ((traits & Trait.Grain) != 0)
            {
                var specks = new System.Collections.Generic.List<(int X, int Y, Stuff Of, float Lit)>();
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        var of = s.Of[x, y];
                        if (of <= Stuff.Ink) continue;
                        var best = Stuff.None;
                        int most = 0;
                        for (int i = 0; i < 8; i++)
                        {
                            var a = At(x + Round[i].X, y + Round[i].Y);
                            if (a <= Stuff.Ink) continue;
                            int count = 0;
                            for (int k = 0; k < 8; k++) if (At(x + Round[k].X, y + Round[k].Y) == a) count++;
                            if (a == of) count += 8;
                            if (count > most) (best, most) = (a, count);
                        }
                        if (best != of)
                        {
                            float sum = 0;
                            for (int k = 0; k < 8; k++) if (At(x + Round[k].X, y + Round[k].Y) == best) sum += s.Lit[x + Round[k].X, y + Round[k].Y];
                            if (most >= 3) specks.Add((x, y, best, sum / most));
                        }
                        else if (of == Stuff.Lacquer || of == Stuff.Plate)
                        {
                            float sum = s.Lit[x, y] * 2;
                            int n = 2;
                            if (At(x - 1, y) == of) (sum, n) = (sum + s.Lit[x - 1, y], n + 1);
                            if (At(x + 1, y) == of) (sum, n) = (sum + s.Lit[x + 1, y], n + 1);
                            if (n > 2) specks.Add((x, y, of, sum / n));
                        }
                        else if (of == Stuff.Skin && (fine == null || !fine(x, y)))
                        {
                            // Skin is smooth: its blotches run into each other, its muscles stay.
                            float sum = s.Lit[x, y] * 5;
                            int n = 5;
                            for (int k = 0; k < 4; k++)
                                if (At(x + Round[k].X, y + Round[k].Y) == of) (sum, n) = (sum + s.Lit[x + Round[k].X, y + Round[k].Y], n + 1);
                            specks.Add((x, y, of, sum / n));
                        }
                    }
                foreach (var (x, y, of, v) in specks) (s.Of[x, y], s.Lit[x, y]) = (of, v);
            }

            // The black inside: from its edges inward it takes the stuff beside it, in shade; the wider the black the darker
            // its middle. A line between two pieces of one stuff is a groove, between two stuffs a deeper one.
            if ((traits & Trait.Joined) != 0)
            {
                for (int pass = 0; pass < 6; pass++)
                {
                    var next = new System.Collections.Generic.List<(int X, int Y, Stuff Of, float Lit)>();
                    for (int y = 0; y < height; y++)
                        for (int x = 0; x < width; x++)
                        {
                            if (s.Of[x, y] != Stuff.Ink) continue;
                            // The stuff most of its neighbours are, those straight beside it counting double.
                            var best = Stuff.None;
                            float most = 0, sum = 0, all = 0;
                            int kinds = 0;
                            for (int i = 0; i < 8; i++)
                            {
                                var a = At(x + Round[i].X, y + Round[i].Y);
                                if (a <= Stuff.Ink) continue;
                                float count = 0;
                                bool first = true;
                                for (int k = 0; k < 8; k++)
                                    if (At(x + Round[k].X, y + Round[k].Y) == a)
                                    {
                                        count += k < 4 ? 2 : 1;
                                        if (k < i) first = false;
                                    }
                                if (first) kinds++;
                                if (count > most) (best, most) = (a, count);
                                float w = i < 4 ? 2 : 1;
                                sum += s.Lit[x + Round[i].X, y + Round[i].Y] * w;
                                all += w;
                            }
                            if (best == Stuff.None || most < 2) continue;
                            next.Add((x, y, best, sum / all * (s.Rim[x, y] ? 0.4f : pass == 0 ? kinds > 1 ? 0.2f : 0.3f : 0.72f)));
                        }
                    foreach (var (x, y, of, v) in next) (s.Of[x, y], s.Lit[x, y]) = (of, v);
                    if (next.Count == 0) break;
                }
            }

            // How deep in the body each pixel lies, smoothed: the body's roundness as one thing, for the light on it.
            var deep = new float[width, height];
            const float Deepest = 6;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    deep[x, y] = At(x, y) == Stuff.None ? 0 : Math.Min(Deepest, 1 + Math.Min(x > 0 ? deep[x - 1, y] : 0, y > 0 ? deep[x, y - 1] : 0));
            for (int y = height - 1; y >= 0; y--)
                for (int x = width - 1; x >= 0; x--)
                    if (deep[x, y] > 0) deep[x, y] = Math.Min(deep[x, y], 1 + Math.Min(x < width - 1 ? deep[x + 1, y] : 0, y < height - 1 ? deep[x, y + 1] : 0));
            float Deep(int x, int y)
            {
                float sum = 0;
                for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                        if (x + ox >= 0 && y + oy >= 0 && x + ox < width && y + oy < height) sum += deep[x + ox, y + oy];
                return sum / 9;
            }

            int topRow = height, footRow = 0;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (s.Of[x, y] != Stuff.None) (topRow, footRow) = (Math.Min(topRow, y), Math.Max(footRow, y));

            var done = (float[,])s.Lit.Clone();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var of = s.Of[x, y];
                    if (of <= Stuff.Ink || s.Rim[x, y]) continue;
                    float v = s.Lit[x, y];
                    if ((traits & Trait.Grain) != 0) v += Surface(s, ink, of, x, y, salt, Inked, At);
                    if ((traits & Trait.Light) != 0)
                    {
                        // The light comes from the upper left: how much of it by which way the body turns away there, the
                        // legs a little less lit than the shoulders.
                        float gx = Deep(x + 2, y) - Deep(x - 2, y), gy = Deep(x, y + 2) - Deep(x, y - 2);
                        float faces = (gx * 0.62f + gy * 0.78f) / 5f;
                        float down = (y - topRow) / (float)Math.Max(1, footRow - topRow);
                        v += light * (fine != null && fine(x, y) ? 0.5f : 1) * (0.16f * faces + 0.05f - 0.11f * down) * (0.4f + 0.6f * Math.Min(1, v * 2.2f));
                    }
                    done[x, y] = Clamp(v);
                }
            s.Lit = done;
            return s;
        }

        // What a stuff does with the light at a pixel, on top of how the picture has it.
        static float Surface(Study s, bool[,] ink, Stuff of, int x, int y, int salt, Func<int, int, bool> inked, Func<int, int, Stuff> at)
        {
            bool groove = ink[x, y];
            bool under = inked(x, y - 1) || at(x, y - 1) != of, over = inked(x, y + 1) || at(x, y + 1) != of;
            bool leftEdge = inked(x - 1, y) || at(x - 1, y) != of;
            float chance = PixelNoise.Value(x, y, salt);
            switch (of)
            {
                case Stuff.Plate:
                    // The lip that faces the light is worn bright, here and there right down to the metal and here and there
                    // not at all; its foot is dark; between, a dint now and then.
                    if (groove) return 0;
                    if (under) return chance > 0.8f ? 0.24f : chance > 0.22f ? 0.12f : 0.02f;
                    if (over) return -0.07f;
                    if (leftEdge) return 0.05f;
                    return chance > 0.93f ? 0.1f : chance < 0.08f ? -0.1f : 0;
                case Stuff.Lacquer:
                    // A bead of light along the top of each row of plates, broken where the lacing goes through.
                    if (groove) return x % 3 == 0 ? 0.05f : 0;
                    if (under) return x % 3 == 0 ? 0.03f : 0.09f;
                    if (over) return x % 3 == 0 ? -0.09f : -0.03f;
                    return 0;
                case Stuff.Cloth:
                {
                    // Folds that hang from what holds the cloth, a little aslant, deeper toward the hem.
                    float fold = (float)Math.Sin((x + y * 0.22f) * 1.55f + PixelNoise.Value(x / 5, 3, salt) * 2.4f);
                    return fold * 0.075f + (chance > 0.92f ? -0.05f : 0);
                }
                case Stuff.Leather:
                    if (groove) return 0;
                    return (under ? 0.06f : 0) + (chance > 0.86f ? 0.06f : chance < 0.16f ? -0.06f : 0);
                case Stuff.Straw:
                    return (PixelNoise.Value(x, y / 2, salt) - 0.5f) * 0.12f;
                case Stuff.Hair:
                    return (PixelNoise.Value(x + (y & 7) / 5, y / 4, salt) - 0.5f) * 0.22f;
                case Stuff.Skin:
                    return under && !groove ? 0.05f : 0;
                case Stuff.Bone:
                    return under && !groove ? 0.1f : (PixelNoise.Value(x / 2, y, salt) - 0.5f) * 0.08f;
                default:
                    return 0;
            }
        }

        // A studied view in a boss's own colours. The picture's own pixel where the stuff is left as it is.
        public static PixelImage Paint(Study s, PixelImage picture, Func<Stuff, Rgba[]> ramps, Rgba ink, Trait traits)
        {
            var image = new PixelImage(s.Width, s.Height);
            for (int y = 0; y < s.Height; y++)
                for (int x = 0; x < s.Width; x++)
                {
                    var of = s.Of[x, y];
                    if (of == Stuff.None) continue;
                    if (of == Stuff.Keep) image[x, y] = picture[x, y];
                    else if (of == Stuff.Ink) image[x, y] = ink;
                    else if (s.Rim[x, y]) image[x, y] = Outline(ink, ramps(of), s.Lit[x, y], s.Width, x, y, s, traits);
                    else image[x, y] = Tone(ramps(of), s.Lit[x, y]);
                }
            return image;
        }

        // The outline: black where the body turns from the light, in the dark of what it goes round where it turns to it.
        static Rgba Outline(Rgba ink, Rgba[] ramp, float lit, int width, int x, int y, Study s, Trait traits)
        {
            if ((traits & Trait.Edge) == 0) return ink;
            bool open = x == 0 || s.Of[x - 1, y] == Stuff.None || y == 0 || s.Of[x, y - 1] == Stuff.None;
            return ink.Mix(Tone(ramp, 0.12f + lit * 0.8f), open ? 0.5f : 0.2f);
        }

        // The shadow a part just laid throws on what lies under it: down and to the right of it. laid: the part's pixels.
        // mirrored: down and to the left, for a picture that is turned over afterwards.
        public static void Cast(PixelImage to, bool[,] laid, Rgba shadow, float strength = 0.5f, bool mirrored = false)
        {
            int behind = mirrored ? 1 : -1;
            bool At(int x, int y) => x >= 0 && y >= 0 && x < to.Width && y < to.Height && laid[x, y];
            for (int y = 1; y < to.Height; y++)
                for (int x = 0; x < to.Width; x++)
                {
                    if (laid[x, y] || to[x, y].A < 255) continue;
                    float k = At(x, y - 1) || At(x + behind, y - 1) ? 1 : At(x, y - 2) || At(x + behind, y) ? 0.5f : 0;
                    if (k > 0) to[x, y] = to[x, y].Mix(shadow, strength * k);
                }
        }

        // What was changed on a canvas since it was copied: the pixels of the part drawn in between.
        public static bool[,] Changed(PixelImage before, PixelImage now)
        {
            var laid = new bool[now.Width, now.Height];
            for (int y = 0; y < now.Height; y++)
                for (int x = 0; x < now.Width; x++)
                {
                    var a = before[x, y];
                    var b = now[x, y];
                    laid[x, y] = b.A == 255 && (a.R != b.R || a.G != b.G || a.B != b.B || a.A != b.A);
                }
            return laid;
        }

        // The body's own dark line where a part has moved away from it: what the picture had black and was shaded as the
        // inside of the body is now against the floor, and is the outline again.
        public static void Edge(PixelImage canvas, PixelImage view, Study study, int left, int top, Rgba ink)
        {
            bool Open(int x, int y) => !canvas.Inside(x, y) || canvas[x, y].A < 200;
            for (int y = 0; y < study.Height; y++)
                for (int x = 0; x < study.Width; x++)
                {
                    if (!study.Black[x, y] || study.Rim[x, y]) continue;
                    int px = x + left, py = y + top;
                    if (!canvas.Inside(px, py) || !canvas[px, py].Equals(view[x, y])) continue;
                    if (Open(px + 1, py) || Open(px, py + 1) || Open(px - 1, py) || Open(px, py - 1)) canvas[px, py] = ink.Mix(canvas[px, py], 0.25f);
                }
        }
    }
}
