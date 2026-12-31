using System;

namespace Game.Client
{
    // The insides of the mad general's warnings and blows (a company at his order), by the rules of WarnReadArt: what is ahead of the front is
    // the same from the first moment to the front's coming, on the front there is only the front, and what is a blow's own is
    // what it leaves behind it. The same men march in most of his orders, so each order's floor is its own: a crack under the
    // march, crossed spears in black fog, embers bent over to the next rank, burnt footprints, fire curling to the banner,
    // mist a crest to each horse, arrowheads round an empty middle, arrows' shadows, hoof prints in brown dust.
    internal static partial class WarnReadArt
    {
        static readonly Rgba Char = new Rgba(22, 9, 13, 255), Flame = new Rgba(255, 164, 62, 255), Coal = new Rgba(255, 112, 42, 255),
            Steel = new Rgba(255, 238, 216, 255), Haze = new Rgba(246, 206, 200, 255), Dirt = new Rgba(150, 98, 56, 255), Ash = new Rgba(150, 118, 112, 255);

        // A head pointing along u, its tip at a place: 0 off it, 1 its edge, 2 inside.
        static int Head(float u, float v, float deep, float wide)
        {
            float back = -u, side = back / deep * wide - Math.Abs(v);
            return back < 0 || back >= deep || side < 0 ? 0 : side < 1.3f || back > deep - 1.3f ? 1 : 2;
        }

        // Which of so many lanes across a band a place is in, and how far from that lane's middle.
        static int LaneOf(float v, float half, int lanes, out float off)
        {
            float wide = 2 * half / lanes;
            int lane = Math.Clamp((int)((v + half) / wide), 0, lanes - 1);
            off = v + half - (lane + 0.5f) * wide;
            return lane;
        }

        static int Lanes(float half, float wide, int least, int most) => Math.Clamp((int)Math.Round(2 * half / wide), least, most);

        // Where the crack under a march runs, across it.
        static float CrackAt(float u, float half) => half * 0.3f * (float)(Math.Sin(u * 0.05) + 0.6 * Math.Sin(u * 0.13 + 1.7)) * Math.Min(1, u / 24);

        // Where the ember line of the counter-march runs: from the middle of the near end over to the corner the next comes by.
        static float BendAt(float u, float length, float half) => half * (0.86f * (float)Math.Pow(Math.Clamp(u / length, 0, 1), 2.4) - 0.08f);

        // Pairs of footprints one after another along a line: whether a place is in one (2: its heel), and where that one is.
        static int Print(float u, float v, float step, float apart, out float middle, out float side)
        {
            int n = (int)Math.Floor(u / step);
            (middle, side) = ((n + 0.5f) * step, (n & 1) == 0 ? apart : -apart);
            float du = u - middle, dv = v - side;
            if (du > -1.5f && du * du / 16 + dv * dv / 6.5f < 1) return 1;
            return du > -6 && du < -2.5f && Math.Abs(dv) < 1.9f ? 2 : 0;
        }

        // A horseshoe, open the way it came from.
        static bool Hoof(float u, float v, float step, float apart, out int n)
        {
            n = (int)Math.Floor(u / step);
            float du = u - (n + 0.5f) * step, dv = v - ((n & 1) == 0 ? apart : -apart), r2 = du * du + dv * dv;
            return r2 < 17 && r2 > 5 && du > -2.4f;
        }

        // A small flame that stands up on the screen from a place in the band.
        static bool Lick(in Spot s, float u, float v, float tall)
        {
            float dx = s.X - (u * s.Field.Cos - v * s.Field.Sin), dy = s.Y - (u * s.Field.Sin + v * s.Field.Cos);
            return dy >= -1 && dy < tall && Math.Abs(dx) < 2.6f * (1 - Math.Max(0, dy) / tall) + 0.3f;
        }

        // Black fog lying in rags.
        static bool Fog(float x, float y, float more) =>
            Math.Sin(x * 0.085 + 1.9 * Math.Sin(y * 0.061)) + Math.Sin(y * 0.12 + 1.4 * Math.Sin(x * 0.043)) + 0.5 * PixelNoise.Value((int)x >> 1, (int)y >> 1, 77) > 1.15 - more;

        // What a warning's pixel is (the numbers: Draw's kinds).
        static int GeneralMark(in Spot s, WarnFill fill, out Rgba? own)
        {
            own = null;
            if (s.Come && s.Behind < s.Field.Front) return 2;
            int plain = s.Come ? 1 : 0;
            bool round = Round(s.Length, s.Half, s.Rim);
            // How far the front has gone on from here, in pixels.
            float gone = s.Behind / 255f * (round ? s.Rim : s.Length), left = s.Length - s.U;
            switch (fill)
            {
                case WarnFill.GeneralCrack:
                {
                    int lanes = Lanes(s.Half, 13, 3, 12), lane = LaneOf(s.V, s.Half, lanes, out float off);
                    if (Head(-(left - 3), off, 8, 3.6f) is int tip && tip > 0) { own = Steel; return s.Next || tip == 1 ? 3 : 5; }
                    float d = Math.Abs(s.V - CrackAt(s.U, s.Half)), wide = 1.2f + 1.8f * PixelNoise.Value((int)s.U >> 2, 3, 61);
                    if (d < 0.9f) { own = s.Come ? Steel : Char; return s.Come ? 3 : 7; }
                    if (d < wide + 1.6f) { own = Char; return s.Come ? 7 : 5; }
                    // The spears' own lengths behind the front in place of a veil, no two alike.
                    float from = 4 + s.Length * 0.35f * PixelNoise.Value(lane, 1, 62), dash = 22 + 26 * PixelNoise.Value(lane, 2, 62);
                    if (s.Come && Math.Abs(off) < 0.8f && s.U > from && s.U < from + dash) return 6;
                    return s.Come && gone < 22 ? 1 : 0;
                }
                case WarnFill.GeneralPike:
                case WarnFill.GeneralTrap:
                {
                    bool trap = fill == WarnFill.GeneralTrap;
                    LaneOf(s.V, s.Half, Lanes(s.Half, trap ? 21 : 14, 3, 9), out float off);
                    float deep = trap ? 12 : 8, thick = trap ? 5.5f : 3.8f;
                    // From both ends of the axis.
                    int head = Math.Max(Head(-(left - 3), off, deep, thick), Head(s.U - 4 - deep, off, deep, thick));
                    if (head > 0) { own = Steel; return s.Next || head == 1 ? 3 : 5; }
                    if (s.Come && Math.Abs(off) < (trap ? 1.3f : 0.8f)) return 6;
                    if (Fog(s.U + s.Half, s.V, trap ? 0.35f : 0)) { own = Char; return s.Come ? 7 : 5; }
                    return s.Come && gone < 26 ? 1 : 0;
                }
                case WarnFill.GeneralBend:
                {
                    // The corner over which the next rank comes first, and a smaller one across from it.
                    float over = s.Half - s.V, under = s.Half + s.V;
                    if (Math.Max(left, over) < 22 && Math.Min(left, over) < 5) { own = Flame; return 3; }
                    if (Math.Max(left, under) < 10 && Math.Min(left, under) < 4) return s.Next ? 3 : 5;
                    LaneOf(s.V, s.Half, 3, out float off);
                    if (Head(s.U - 14, off, 9, 5) == 1) return s.Next ? 3 : 5;
                    float d = s.V - BendAt(s.U, s.Length, s.Half);
                    for (int strand = 0; strand < 3; strand++)
                    {
                        float at = Math.Abs(d + strand * (7 + 7 * s.U / s.Length)), bead = Frac(s.U / 10f + strand * 0.37f);
                        if (at < (strand == 0 ? 1.7f : 0.9f) && bead < (strand == 0 ? 0.68f : 0.45f)) { own = strand == 0 ? Flame : Coal; return !s.Come ? 5 : strand == 0 ? 3 : 7; }
                    }
                    // Behind the front the light lies over toward the turn.
                    return s.Come && gone < 30 && d > -s.Half * 0.7f ? 1 : 0;
                }
                case WarnFill.GeneralWake:
                {
                    float along = Math.Min(s.U, left), side = s.Half - s.Dv;
                    if (Math.Max(along, side) < 15 && Math.Min(along, side) < 4.5f) return s.Next ? 3 : 5;
                    int print = Print(s.U, s.V, 15, 6, out float middle, out float at);
                    if (s.Come)
                    {
                        float since = (s.Behind + (s.U - middle) / s.Length * 255) / 255f * s.Length;
                        // Only the last few prints still burn.
                        if (since > 3 && since < 40 && Lick(s, middle, at, 9 - since * 0.12f)) { own = since < 18 ? Flame : Coal; return 7; }
                        if (print > 0) { own = since < 40 ? Coal : Char; return 7; }
                        // Soot on one line, narrower the longer ago.
                        float wide = 3 - 2 * Math.Min(1, gone / s.Length) + 1.8f * PixelNoise.Value((int)s.U >> 1, 1, 63);
                        if (s.Dv < wide) { own = Char; return 7; }
                        if (PixelNoise.Value((int)s.X >> 1, ((int)s.Y >> 1) - (int)(s.P * 26), 64) > 0.985f && s.Dv < 34) { own = Ash; return 7; }
                        return gone < 24 ? 1 : 0;
                    }
                    if (print > 0) { own = Char; return 5; }
                    return s.Dv < 1.2f ? 5 : 0;
                }
                case WarnFill.GeneralBanner:
                {
                    // His colours where they will be planted: a pole and its cloth, torn at the end.
                    if (Math.Abs(s.X + 4) < 1.2f && s.Y > -12 && s.Y < 13) { own = Steel; return 3; }
                    if (s.X > -3 && s.X < 9 - (Math.Abs(s.Y - 7) < 2 ? 4 : 0) && s.Y > 2 && s.Y < 12) { own = Coal; return 3; }
                    return plain;
                }
                case WarnFill.GeneralRally:
                {
                    // The gap beside it is read by its long sides.
                    if (s.Half - s.Dv < 4.5f && Frac(s.U / 23.4f) is float notch && notch > 0.3f && notch < 0.7f) return s.Next ? 3 : 5;
                    int lanes = Lanes(s.Half, 13, 4, 12);
                    if (!s.Come) return 0;
                    // Tongues off the front, bent in to the line the banner stands on.
                    float bent = s.V + (s.V > 0 ? -1 : 1) * gone * 0.35f * Math.Min(1, s.Dv / 12);
                    int lane = LaneOf(bent, s.Half * 1.05f, lanes, out float off);
                    float tall = 14 + 20 * PixelNoise.Value(lane, 4 + (int)(s.P * 14), 65), thin = 5.4f * (1 - gone / tall);
                    if (gone < tall && Math.Abs(off) < thin) { own = Math.Abs(off) < thin - 3.6f ? Flame : Coal; return 7; }
                    return gone < 40 ? 1 : 0;
                }
                case WarnFill.GeneralMist:
                case WarnFill.GeneralLane:
                {
                    bool field = fill == WarnFill.GeneralLane;
                    // The lane's own lines, over the mist and the horses from its first moment.
                    if (s.Half - s.Dv < (field ? 4 : 3.4f)) return s.Next || s.Half - s.Dv < 3 ? 3 : 5;
                    if (left < 5 && Frac(s.V / 9f) < 0.6f) return s.Next ? 3 : 5;
                    if (!s.Come) return 0;
                    int files = s.Half < 30 ? 1 : s.Half < 50 ? 2 : 3, file = LaneOf(s.V, s.Half, files, out float off);
                    // A crest of mist to each horse, the middle one's longest; torn smoke after it.
                    float deep = (field ? 26 : 18) + (files == 3 && file == 1 ? 14 : 0), wide = Math.Min(13, s.Half / files * 0.7f), d = Math.Abs(off);
                    float crest = deep * (1 - d * d / (wide * wide));
                    if (gone < crest) { own = Haze; return gone < 4 || crest - gone < 3 ? 6 : 7; }
                    float torn = PixelNoise.Value((int)s.U / 5, (int)s.V / 3, 66);
                    if (gone < deep * 2.6f && d < wide * 0.8f && torn > 0.45f + 0.5f * gone / (deep * 2.6f)) { own = Haze; return 5; }
                    return gone < 34 ? 1 : 0;
                }
                case WarnFill.GeneralHeart:
                case WarnFill.GeneralSpark:
                {
                    if (fill == WarnFill.GeneralHeart)
                    {
                        // An ember in the middle.
                        if (s.R < 3) { own = Steel; return 3; }
                        if (s.R < 6.2f && (s.R < 4.8f || Frac((float)Math.Atan2(s.Y, s.X) * 0.955f) < 0.6f)) { own = Flame; return 3; }
                    }
                    else if (Head(-s.Y - 9, s.X, 10, 6) is int head && head > 0 || Math.Abs(s.X) < 1 && s.Y > 0 && s.Y < 11) { own = Flame; return 3; }
                    return Tongues(s, gone, 9, 0.55f, plain, out own);
                }
                case WarnFill.GeneralArrow:
                {
                    // An arrow coming down on it; notches on its rim.
                    if (Head(-s.Y - 13, s.X, 12, 6.5f) > 0 || Math.Abs(s.X) < 1.2f && s.Y >= -2 && s.Y < 15
                        || s.Y > 8 && s.Y < 17 && Math.Abs(Math.Abs(s.X) - (s.Y - 8) * 0.55f) < 1.1f) { own = Steel; return s.Next ? 3 : 5; }
                    if (s.Rim - s.R < 7 && Frac((float)(Math.Atan2(s.Y, s.X) / (Math.PI / 6)) + 0.5f) is float turn && turn > 0.4f && turn < 0.6f) return s.Next ? 3 : 5;
                    // A low fill till it is close.
                    return Tongues(s, gone, 16, 0.42f, s.P > 0.7f ? plain : 0, out own);
                }
                case WarnFill.GeneralQuarrel:
                {
                    LaneOf(s.V, s.Half, Math.Max(2, 2 * (int)Math.Round(s.Half / 46)), out float off);
                    int head = Head(-(left - 4), off, 17, 9);
                    if (head > 0) { own = Steel; return s.Next ? 3 : head == 1 ? 3 : 5; }
                    float back = left - 21;
                    if (back > 0 && back < 26 && Math.Abs(off) < 1.1f) return s.Come ? 6 : 5;
                    // Its feathers.
                    if (back > 20 && back < 34 && Math.Abs(Math.Abs(off) - (back - 20) * 0.45f) < 1.2f) return s.Come ? 6 : 5;
                    return s.Come && gone < 26 ? 1 : 0;
                }
                case WarnFill.GeneralAimed:
                {
                    // Room for one in the middle, and four heads that point at it.
                    float inner = s.Rim > 60 ? 21 : 13, far = Math.Max(Math.Abs(s.X), Math.Abs(s.Y)), near = Math.Min(Math.Abs(s.X), Math.Abs(s.Y));
                    int head = Head(inner - far, near, s.Rim > 60 ? 18 : 12, s.Rim > 60 ? 9.5f : 6.5f);
                    if (head > 0) { own = Steel; return 3; }
                    if (s.R < inner - 1) return 4;
                    if (near < 1.1f && far > inner + 12) return s.Come ? 6 : 5;
                    return s.Come && gone < 24 ? 1 : 0;
                }
                case WarnFill.GeneralFalling:
                {
                    // Arrows' shadows in rows the way they come down, sparks between them close behind the front.
                    int row = (int)Math.Floor(s.U / 34);
                    float across = s.V + ((row & 1) == 0 ? 0 : 13) + 5 * PixelNoise.Value(row, 7, 67), off = Frac(across / 26) * 26 - 13, on = s.U - row * 34 - 30 + 7 * PixelNoise.Value(row, (int)Math.Floor(across / 26), 68);
                    if (Head(on, off, 9, 4.6f) > 0 || on < -8 && on > -24 && Math.Abs(off) < 1)
                    {
                        own = s.Come && gone < 48 ? Steel : Char;
                        return !s.Come ? 5 : 7;
                    }
                    if (s.Come && gone < 70 && on < -4 && on > -10 && Math.Abs(Math.Abs(off) - 8) < 1.2f && PixelNoise.Value((int)s.U >> 1, (int)s.V >> 1, 69) > 0.45f) { own = Flame; return 7; }
                    if (s.Next && s.Half - s.Dv < 4) return 3;
                    return s.Come && gone < 60 ? 1 : 0;
                }
                case WarnFill.GeneralHooves:
                {
                    if (left < 5) return s.Next ? 3 : 5;
                    // The way it comes, large at the end it comes in by.
                    float sign = s.U - 0.62f * (s.Half - s.Dv);
                    if (s.Dv < s.Half - 7 && (sign > 4 && sign < 9 || sign > 17 && sign < 22)) { own = Steel; return s.Next ? 3 : 5; }
                    LaneOf(s.V, s.Half, 2, out float off);
                    bool hoof = Hoof(s.U, off, 11, 5, out _);
                    if (!s.Come) { own = Char; return hoof ? 5 : 0; }
                    // Dust in rags after the hooves.
                    float d = Math.Abs(off), rag = 46 * PixelNoise.Value((int)s.V >> 2, 5, 70) + 12;
                    if (hoof) { own = gone < 60 ? Steel : Char; return 7; }
                    if (gone < rag && d < 14 && PixelNoise.Value((int)s.U / 3, (int)s.V / 3, 71) > 0.25f + 0.6f * gone / rag) { own = Dirt; return 7; }
                    return gone < 30 ? 1 : 0;
                }
                case WarnFill.GeneralTeeth:
                {
                    // Spears shut on the middle from both its long sides.
                    float step = s.Length / Math.Max(3, (int)Math.Round(s.Length / 17)), off = Frac(s.U / step) * step - step / 2, tip = 5 + 3 * PixelNoise.Value((int)(s.U / step), s.V > 0 ? 1 : 0, 72);
                    int head = Head(tip - s.Dv, off, 11, 5);
                    if (head > 0) { own = Steel; return s.Next ? 3 : head == 1 ? 3 : 5; }
                    if (s.Dv > tip + 10 && Math.Abs(off) < 0.9f) return s.Come ? 6 : 5;
                    if (s.Come && gone < 34 && PixelNoise.Value((int)s.U / 3, (int)s.V / 3, 73) > 0.45f + 0.5f * gone / 34) { own = Dirt; return 7; }
                    return s.Come && gone < 24 ? 1 : 0;
                }
            }
            return plain;
        }

        // Tongues of fire behind a round front, no two as tall, and their smoke after them.
        static int Tongues(in Spot s, float gone, int many, float tallest, int plain, out Rgba? own)
        {
            own = null;
            if (!s.Come) return 0;
            float turn = (float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI) + 0.5) * many, off = Math.Abs(Frac(turn) - 0.5f) * 2;
            float tall = s.Rim * tallest * (0.45f + 0.55f * PixelNoise.Value((int)turn % many, (int)(s.P * 12), 74));
            if (gone < tall && off < 0.9f * (1 - gone / tall)) { own = off < 0.45f * (1 - gone / tall) ? Flame : Coal; return 7; }
            if (gone < tall * 1.9f && off < 0.5f && PixelNoise.Value((int)s.X >> 1, (int)s.Y >> 1, 75) > 0.5f) { own = Char; return 5; }
            return plain;
        }

        // When its blow comes to a place (0 to 1) and how much of its light falls there: on what the order's mark was, and
        // hardly between, so that who stands there and the next border are seen through it.
        static void GeneralStrike(in Spot s, WarnFill fill, int seed, ref float arrives, ref float weight)
        {
            float along = s.U / s.Length, left = s.Length - s.U, off;
            switch (fill)
            {
                case WarnFill.GeneralCrack:
                {
                    float d = Math.Abs(s.V - CrackAt(s.U, s.Half));
                    LaneOf(s.V, s.Half, Lanes(s.Half, 13, 3, 12), out off);
                    (arrives, weight) = (along, d < 2.5f ? 1 : d < 6 ? 0.5f : left < 12 && Math.Abs(off) < 3 ? 0.9f : 0.13f);
                    break;
                }
                case WarnFill.GeneralPike:
                case WarnFill.GeneralTrap:
                {
                    LaneOf(s.V, s.Half, Lanes(s.Half, fill == WarnFill.GeneralTrap ? 21 : 14, 3, 9), out off);
                    (arrives, weight) = (Math.Min(along, 1 - along) * 2, Math.Abs(off) < 1.6f ? 0.72f : 0.1f);
                    break;
                }
                case WarnFill.GeneralBend:
                {
                    float d = Math.Abs(s.V - BendAt(s.U, s.Length, s.Half));
                    (arrives, weight) = (along, d < 3 ? 1 : d < 9 ? 0.42f : 0.12f);
                    break;
                }
                case WarnFill.GeneralWake:
                {
                    int print = Print(s.U, s.V, 15, 6, out _, out _);
                    (arrives, weight) = (along, print > 0 ? 1 : s.Dv < 12 ? 0.45f : 0.1f);
                    break;
                }
                case WarnFill.GeneralRally:
                {
                    int lane = LaneOf(s.V, s.Half, Lanes(s.Half, 13, 4, 12), out off);
                    float tall = 0.5f + 0.5f * PixelNoise.Value(lane, seed, 65);
                    (arrives, weight) = (along, along < tall && Math.Abs(off) < 5 * (1 - along / tall) + 0.6f ? 0.75f : 0.12f);
                    break;
                }
                case WarnFill.GeneralMist:
                case WarnFill.GeneralLane:
                {
                    LaneOf(s.V, s.Half, s.Half < 30 ? 1 : s.Half < 50 ? 2 : 3, out off);
                    (arrives, weight) = (along, Math.Abs(off) < 7 && PixelNoise.Value((int)s.U / 6, (int)s.V / 3, 66) > 0.4f ? 0.6f : 0.1f);
                    break;
                }
                case WarnFill.GeneralHeart:
                case WarnFill.GeneralSpark:
                    (arrives, weight) = (s.R / s.Rim, 0.24f + 0.6f * (1 - s.R / s.Rim));
                    break;
                case WarnFill.GeneralArrow:
                {
                    float turn = Math.Abs(Frac((float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI)) * 9 + 0.13f * (seed & 7)) - 0.5f) * s.R * 0.7f;
                    (arrives, weight) = (s.R / s.Rim, s.R < 9 ? 0.8f : turn < 2.6f * (1 - s.R / s.Rim) + 0.5f ? 0.72f : 0.15f);
                    break;
                }
                case WarnFill.GeneralQuarrel:
                    LaneOf(s.V, s.Half, Math.Max(2, 2 * (int)Math.Round(s.Half / 46)), out off);
                    (arrives, weight) = (along, Math.Abs(off) < 2 ? 0.85f : Math.Abs(off) < 6 && left < 22 ? 0.5f : 0.1f);
                    break;
                case WarnFill.GeneralAimed:
                {
                    float near = Math.Min(Math.Abs(s.X), Math.Abs(s.Y));
                    (arrives, weight) = (1 - s.R / s.Rim, s.R < 12 ? 0.3f : near < 2.2f ? 0.9f : 0.13f);
                    break;
                }
                case WarnFill.GeneralFalling:
                {
                    int row = (int)Math.Floor(s.U / 34);
                    float across = s.V + ((row & 1) == 0 ? 0 : 13) + 5 * PixelNoise.Value(row, 7, 67);
                    (arrives, weight) = (Frac(along * 3), Math.Abs(Frac(across / 26) * 26 - 13) < 2.4f ? 0.7f : 0.08f);
                    break;
                }
                case WarnFill.GeneralHooves:
                {
                    LaneOf(s.V, s.Half, 2, out off);
                    (arrives, weight) = (along, Hoof(s.U, off, 11, 5, out _) ? 0.95f : Math.Abs(off) < 10 && PixelNoise.Value((int)s.U / 5, (int)s.V / 3, 71) > 0.5f ? 0.4f : 0.09f);
                    break;
                }
                case WarnFill.GeneralTeeth:
                {
                    float step = s.Length / Math.Max(3, (int)Math.Round(s.Length / 17)), d = Math.Abs(Frac(s.U / step) * step - step / 2);
                    (arrives, weight) = (1 - s.Dv / s.Half, d < 1.8f ? 0.85f : s.Dv < 5 ? 0.6f : 0.12f);
                    break;
                }
            }
        }
    }
}
