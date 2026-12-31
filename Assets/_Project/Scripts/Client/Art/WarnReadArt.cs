using System;

namespace Game.Client
{
    // How the inside of a warning tells its time (WarnReadArt): each blow of the lava titan's and the void lord's its own.
    internal enum WarnFill
    {
        // Stripes behind a bright front, as every warning (HazardArt.Warn).
        Plain,
        // Four rays run in from the corners and a square on its corner shrinks onto the middle (the stars).
        Rays,
        // Heat gathers from the rim inward, notches on the rim growing shorter (the rings of lava).
        Rim,
        // Notches light along both long sides from where the bands cross; the crossing itself stays clean.
        Cross,
        // A thin light runs down the middle of a road (the beams).
        Axis,
        // Both sides of a wedge close on its middle, the grain bent as fingers are (the hand).
        Fingers,
        // Sand runs one way in steps, gold notches at the corners go out (what is given back).
        Sand,
        // Two halves draw in toward each other, their marks leaning that way (what is folded together).
        Pair,
        // Bright only close to its border, with one line coming on: most of the hall is inside it.
        Border,
        // Lines run together on one far point.
        Depths,
        // Slabs go one row after another.
        Slabs,
        // A crack lights from its root to its tip.
        Crack,
        // Tongues of fire run out from the vent.
        Vent,
        // The front bulges ahead in the middle, as what flows does.
        Flow,
        // Safe ground: its border lights as its time comes, nothing crosses it.
        Shelter,
    }

    // The warnings of the lava titan and the void lord drawn so that one screen of many tells its order (the external review of
    // 2026-12, Docs/EffectReview): the blow that lands next has a bright border on a dark one and is laid once more over
    // the effects, the ones after it only a thin border and a breath of colour, and marks that land together are one shape:
    // what they share is painted once and only the outside of them all has a border. The shape is the judged one as ever
    // (HazardArt's field); only what is drawn in it is new.
    internal static class WarnReadArt
    {
        // What another mark that lands with it leaves a pixel to be (Share).
        public const byte Own = 0, Inside = 1, Theirs = 2, Crossed = 3, Foot = 4;

        static readonly Rgba Under = new Rgba(14, 7, 14, 255);
        static readonly Rgba Gold = new Rgba(255, 214, 106, 255), Sand = new Rgba(196, 158, 255, 255), Tick = new Rgba(255, 132, 92, 255);

        static void Put(byte[] b, int at, Rgba c, float alpha)
        {
            b[at] = c.R;
            b[at + 1] = c.G;
            b[at + 2] = c.B;
            b[at + 3] = (byte)(alpha >= 1 ? 255 : alpha <= 0 ? 0 : (int)(alpha * 255));
        }

        // Marks on mask what of a field another one covers. dx, dy: the other's middle from this one's in pixels (y up).
        // leaves: what it makes of that (Theirs: the other comes first, and paints what both cover; Crossed: a blow goes
        // over this safe ground before it is of use).
        internal static void Share(HazardField field, HazardField other, float dx, float dy, byte leaves, byte[] mask)
        {
            int w = field.Width, h = field.Height;
            float scale = field.Scale / (float)other.Scale;
            for (int y = 0; y < h; y++)
            {
                float py = (field.OriginY - (y + 0.5f)) * scale - dy / other.Scale;
                int oy = (int)Math.Floor(other.OriginY - py);
                if (oy < 0 || oy >= other.Height) continue;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (field.Depth[i] == 0 || mask[i] == Theirs) continue;
                    int ox = (int)Math.Floor((x + 0.5f - field.OriginX) * scale - dx / other.Scale + other.OriginX);
                    if (ox < 0 || ox >= other.Width) continue;
                    if (other.Depth[oy * other.Width + ox] <= 2) continue;
                    mask[i] = leaves;
                }
            }
        }

        // Its own measures, from the picture itself: how long, half how wide, how far out, how far its hole, half how open.
        static void Measure(HazardField field, WarnFill fill, out float length, out float half, out float rim, out float hole, out float open)
        {
            int w = field.Width, h = field.Height, scale = field.Scale;
            (length, half, rim, hole, open) = (0, 0, 0, float.MaxValue, 0);
            for (int y = 0; y < h; y += 2)
                for (int x = 0; x < w; x += 2)
                {
                    if (field.Depth[y * w + x] == 0) continue;
                    float wx = (x + 0.5f - field.OriginX) * scale, wy = (field.OriginY - (y + 0.5f)) * scale;
                    float r = (float)Math.Sqrt(wx * wx + wy * wy), u = wx * field.Cos + wy * field.Sin, v = -wx * field.Sin + wy * field.Cos;
                    length = Math.Max(length, u);
                    half = Math.Max(half, Math.Abs(v));
                    rim = Math.Max(rim, r);
                    hole = Math.Min(hole, r);
                    if (fill == WarnFill.Fingers && r > 20) open = Math.Max(open, (float)Math.Abs(Math.Atan2(v, u)));
                }
            if (hole < 12) hole = 0;
        }

        // One moment of a warning (0 to 1). next: it is of those that land next. mask: Share's, or null. top: what is laid
        // over the effects, the border and the marks that tell the time (null: not wanted). far: where Depths' lines run
        // together, in pixels from the field's middle.
        internal static void Draw(HazardField field, WarnTone tone, WarnFill fill, float progress, bool blink, bool next, byte[] mask, byte[] buffer, byte[] top, float farX = 0, float farY = 0)
        {
            var ramp = HazardArt.Tone(tone);
            int w = field.Width, h = field.Height, filled = (int)(progress * 255), scale = field.Scale;
            Measure(field, fill, out float length, out float half, out float rim, out float hole, out float open);
            bool safe = fill == WarnFill.Shelter;
            float wash = !next ? 0.09f : blink ? 0.3f : 0.15f, hot = !next ? 0.17f : blink ? 0.42f : 0.3f;
            // What covers the whole floor from its rim in says so from the start: its rim is off the screen.
            if (fill == WarnFill.Rim && hole == 0 && rim > 200) (wash, hot) = (Math.Max(wash, 0.2f), Math.Max(hot, 0.32f));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = ((h - 1 - y) * w + x) * 4;
                    if (top != null) top[at + 3] = 0;
                    int depth = field.Depth[i];
                    byte share = mask == null ? Own : mask[i];
                    if (share == Foot) (depth, share) = (1, Own);
                    if (depth == 0 || share == Theirs)
                    {
                        buffer[at + 3] = 0;
                        continue;
                    }
                    float wx = (x + 0.5f - field.OriginX) * scale, wy = (field.OriginY - (y + 0.5f)) * scale;
                    float u = wx * field.Cos + wy * field.Sin, v = -wx * field.Sin + wy * field.Cos;
                    if (depth <= 2 && (share == Own || share == Crossed))
                    {
                        Rgba c;
                        float a;
                        if (safe)
                        {
                            // Lit so far round (or so far along) as its time has come.
                            float way = half * 2 > length * 1.6f || hole == 0 && Math.Abs(length - rim) < 3 && Math.Abs(half - rim) < 3
                                ? (float)(0.5 + Math.Atan2(wx, wy) / (2 * Math.PI)) : u / Math.Max(1, length);
                            bool lit = way <= progress || blink;
                            c = depth == 1 ? blink ? ramp[0] : lit ? ramp[1] : ramp[2] : lit ? ramp[2] : Under;
                            a = depth == 1 ? 1 : 0.85f;
                        }
                        else if (!next) (c, a) = depth == 1 ? (ramp[2], 0.8f) : (Under, 0.4f);
                        else (c, a) = depth == 1 ? (blink ? ramp[0] : ramp[1], 1f) : (Under, 0.85f);
                        Put(buffer, at, c, a);
                        if (top != null) Put(top, at, c, a);
                        continue;
                    }
                    if (safe)
                    {
                        if (share == Crossed) buffer[at + 3] = 0;
                        else
                        {
                            // What stands before it throws its shadow into it, longer as the time comes; past that, small arrows
                            // tell the way in from the end that is on the screen.
                            bool strip = length > half * 2.2f;
                            float shade = 1 - u / Math.Max(1, length * (0.25f + 0.55f * progress)), dv = Math.Abs(v);
                            float arrow = (u + dv - progress * 48) % 48;
                            if (strip && shade > 0 && dv < half * (0.55f + 0.3f * shade)) Put(buffer, at, ramp[4], 0.35f + 0.45f * shade);
                            else if (strip && dv < 9 && (arrow + 48) % 48 < 4) Put(buffer, at, ramp[1], 0.75f);
                            else Put(buffer, at, ramp[3], ((x + y) & 3) == 0 ? 0.62f : 0.48f);
                        }
                        continue;
                    }
                    // 0: not reached; 1: reached; 2: its front; 3: a mark that is kept over the effects; 4: cut out; 5: a mark that is not.
                    int kind = Mark(field, fill, progress, next, i, x, y, wx, wy, u, v, length, half, rim, hole, open, filled, farX, farY, out var own);
                    switch (kind)
                    {
                        case 0: Put(buffer, at, ramp[2], wash); break;
                        case 1: Put(buffer, at, ramp[2], ((x + y) & 3) == 0 ? hot + 0.1f : hot); break;
                        case 2: Put(buffer, at, next ? ramp[1] : ramp[2], next ? 0.62f : 0.24f); break;
                        case 4: Put(buffer, at, ramp[3], next ? 0.1f : 0.05f); break;
                        case 5: Put(buffer, at, own ?? Under, 0.38f); break;
                        default:
                            Put(buffer, at, own ?? ramp[0], next ? 0.95f : 0.35f);
                            if (top != null) Put(top, at, own ?? ramp[0], 0.9f);
                            break;
                    }
                }
        }

        // How long a blow burns where it has come to, and how long it takes over its whole shape, in seconds.
        const float Burns = 0.3f, Crosses = 0.13f;

        // The blow of one of these at an age in seconds, over (false) once it is out. Not the whole shape white as an
        // ordinary one is (HazardArt.Blast): its border for a moment, and the light only where this blow has its weight, so
        // that several at once leave the next border and whoever stands there to be seen.
        internal static bool Blow(HazardField field, Rgba[] ramp, WarnFill fill, float age, int seed, float strength, byte[] mask, byte[] buffer, float farX = 0, float farY = 0)
        {
            int w = field.Width, h = field.Height, scale = field.Scale, flicker = seed * 31 + (int)(age * 20);
            if (age > Burns + Crosses) return false;
            Measure(field, fill, out float length, out float half, out float rim, out float hole, out float open);
            float line = 1 - age / 0.2f, wide = Math.Max(length, rim) > 300 || half > 150 ? 0.45f : 1;
            bool strip = (fill == WarnFill.Axis || fill == WarnFill.Plain) && length > half * 3;
            // What covers most of the hall lights it only a little.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = ((h - 1 - y) * w + x) * 4, depth = field.Depth[i];
                    buffer[at + 3] = 0;
                    byte share = mask == null ? Own : mask[i];
                    if (share == Foot) (depth, share) = (1, Own);
                    if (depth == 0 || share == Theirs) continue;
                    if (depth <= 2 && share == Own && line > 0)
                    {
                        Put(buffer, at, depth == 1 ? ramp[0] : ramp[1], (depth == 1 ? 1 : 0.6f) * line * Math.Min(1, strength * 1.6f));
                        continue;
                    }
                    float wx = (x + 0.5f - field.OriginX) * scale, wy = (field.OriginY - (y + 0.5f)) * scale;
                    float u = wx * field.Cos + wy * field.Sin, v = -wx * field.Sin + wy * field.Cos;
                    // The ends of a line stay lit till it is over, at the doors or gaps it runs between.
                    if (strip && (u < 3 || u > length - 3))
                    {
                        Put(buffer, at, ramp[1], 0.9f * (1 - age / (Burns + Crosses)));
                        continue;
                    }
                    Strike(field, fill, i, wx, wy, u, v, length, half, rim, hole, open, farX, farY, seed, out float arrives, out float weight);
                    float tau = age - Crosses * Math.Clamp(arrives, 0, 1);
                    if (tau < 0) continue;
                    float level = (1 - tau / Burns) * weight + (PixelNoise.Value(x >> 1, y >> 1, flicker) - 0.5f) * 0.16f * weight;
                    if (level > 0.74f) Put(buffer, at, ramp[0], 0.95f * strength);
                    else if (level > 0.55f) Put(buffer, at, ramp[1], 0.85f * strength);
                    else if (level > 0.36f) Put(buffer, at, ramp[2], 0.62f * strength * wide);
                    else if (level > 0.18f) Put(buffer, at, ramp[3], 0.42f * strength * wide);
                    // (No lattice left where a hand has shut or a thing been taken back.)
                    else if (level > 0.07f && ((x + y) & 1) == 0 && fill != WarnFill.Fingers && fill != WarnFill.Sand) Put(buffer, at, ramp[4], 0.35f * strength * wide);
                }
            return true;
        }

        // When a blow comes to a place in it (0 to 1 of Crosses) and how much of its light falls there (0 to 1).
        static void Strike(HazardField field, WarnFill fill, int i, float wx, float wy, float u, float v, float length, float half, float rim, float hole, float open, float farX, float farY, int seed, out float arrives, out float weight)
        {
            float r = (float)Math.Sqrt(wx * wx + wy * wy), dv = Math.Abs(v), across = dv / Math.Max(1, half), along = u / Math.Max(1, length);
            switch (fill)
            {
                case WarnFill.Rays:
                {
                    // Four points, long ones to the corners' middles cut off at its sides, round a middle that stays dark.
                    float du = Math.Abs(u - length / 2), reach = Math.Max(1, length / 2), d = du + dv;
                    float spike = Math.Min(du, dv), thick = 5 * (1 - Math.Max(du, dv) / (reach * 1.05f)) + 0.6f;
                    arrives = 0.7f * d / (2 * reach);
                    weight = d < 5 ? 0 : d < 15 ? 1 : spike < thick ? 0.95f : Math.Abs(du - dv * reach / Math.Max(1, half)) < 1.4f && d < reach ? 0.7f : 0.24f;
                    break;
                }
                case WarnFill.Rim:
                {
                    // In from the rim, and out of the middle once it is all there.
                    float band = Math.Max(1, rim - hole), inward = (rim - r) / band;
                    arrives = inward;
                    weight = hole > 0 ? 0.3f + 0.5f * (1 - Math.Abs(2 * inward - 1)) : 0.3f + 0.7f * inward * inward;
                    break;
                }
                case WarnFill.Cross:
                {
                    float du = Math.Abs(u - length / 2) / Math.Max(1, length / 2);
                    arrives = du;
                    // The crossing goes up by itself (Magma): bright only at its very middle.
                    float core = Math.Abs(u - length / 2) + dv;
                    weight = core < half ? 0.2f + 0.8f * Math.Max(0, 1 - core / 16) : (0.6f - 0.3f * du) * (1 - 0.65f * across);
                    break;
                }
                case WarnFill.Axis:
                    arrives = along;
                    // A white core in a pale sheath, all of it as wide as it was warned of.
                    weight = across < 0.24f ? 1 : across > 0.86f ? 0.75f : 0.66f - 0.26f * across;
                    break;
                case WarnFill.Fingers:
                {
                    // Both sides shut on the middle, which is where it is brightest; the grain is that of bent fingers.
                    float a = (float)Math.Abs(Math.Atan2(v, u)), shut = a / Math.Max(0.1f, open);
                    arrives = 1 - shut;
                    weight = (a * r < 7 ? 1 : 0.24f + 0.3f * (1 - shut)) + (Frac(r / 26 + a * a * 1.6f) < 0.14f ? 0.3f : 0);
                    break;
                }
                case WarnFill.Sand:
                {
                    arrives = 1 - (float)Math.Floor(Math.Min(1, r / Math.Max(1, length)) * 14) / 14;
                    weight = PixelNoise.Hash((int)Math.Floor(u / 5), (int)Math.Floor(v / 5), 71) % 5 == 0 ? 0.9f : 0.24f;
                    break;
                }
                case WarnFill.Pair:
                    // Drawn together on the line between the two.
                    arrives = 1 - across;
                    weight = 0.2f + 0.8f * (1 - across) * (1 - across);
                    break;
                case WarnFill.Border:
                {
                    float side = Side(u, dv, r, length, half, rim, hole);
                    arrives = side / 90;
                    weight = side < 22 ? 1 - 0.7f * side / 22 : 0.2f;
                    break;
                }
                case WarnFill.Depths:
                {
                    double turn = Math.Atan2(wy - farY, wx - farX) / (2 * Math.PI) * 48;
                    arrives = field.Sweep[i] / 255f;
                    weight = Math.Abs(turn - Math.Round(turn)) < 0.09 ? 0.8f : field.Depth[i] < 12 ? 0.6f : 0.2f;
                    break;
                }
                case WarnFill.Slabs:
                    arrives = along;
                    weight = Frac(u / 32) < 0.07f || Frac(v / 32) < 0.07f ? 0.95f : field.Depth[i] < 8 ? 0.6f : 0.22f;
                    break;
                case WarnFill.Crack:
                {
                    float bend = half * 0.34f * ((float)Math.Sin(u * 0.045f) + 0.6f * (float)Math.Sin(u * 0.11f + 1.7f)) * Math.Min(1, u / 30), off = Math.Abs(v - bend) / Math.Max(1, half);
                    arrives = along;
                    weight = off < 0.16f ? 1 : 0.5f * (1 - off) + 0.12f;
                    break;
                }
                case WarnFill.Vent:
                {
                    float a = (float)Math.Atan2(v, u), far = r / Math.Max(1, rim);
                    arrives = far;
                    weight = (0.42f + 0.3f * (float)Math.Sin(a * 13 + seed)) * (1 - 0.35f * far) + (r < 22 ? 0.6f : 0);
                    break;
                }
                case WarnFill.Flow:
                    // Its middle ahead of its sides, and its sides the first to cool.
                    arrives = along + 0.25f * across * across;
                    weight = 0.5f * (1 - 0.7f * across * across);
                    break;
                default:
                    arrives = field.Sweep[i] / 255f;
                    weight = field.Depth[i] < 10 ? 0.62f : 0.34f;
                    break;
            }
        }

        // Whether a shape is a whole circle or a ring; how far in from its side a place is, whatever it is.
        static bool Round(float length, float half, float rim) => half > rim * 0.9f && length > rim * 0.9f;

        static float Side(float u, float dv, float r, float length, float half, float rim, float hole) =>
            Round(length, half, rim) ? Math.Min(rim - r, hole > 0 ? r - hole : rim) : Math.Min(half - dv, Math.Min(u, length - u));

        static float Frac(float v) => v - (float)Math.Floor(v);

        static int Mark(HazardField field, WarnFill fill, float p, bool next, int i, int x, int y, float wx, float wy, float u, float v, float length, float half, float rim, float hole, float open, int filled, float farX, float farY, out Rgba? own)
        {
            own = null;
            float s = Math.Max(1, field.Scale);
            switch (fill)
            {
                case WarnFill.Rays:
                {
                    float du = Math.Abs(u - length / 2), dv = Math.Abs(v), reach = length / 2, left = reach * (1 - p);
                    // The middle: a small cross, there from the first.
                    if (next && (du < 5 && dv < 1 || dv < 5 && du < 1)) return 3;
                    float square = du + dv;
                    if (next && Math.Abs(square - (left * 0.9f + 7)) < 1.3f) return 3;
                    float corner = Math.Abs(du - dv * reach / Math.Max(1, half));
                    if (corner < 1.6f && du > left && du > 6) return next && du < left + 14 ? 3 : 2;
                    return square > left * 2 + 7 ? 1 : 0;
                }
                case WarnFill.Rim:
                {
                    float r = (float)Math.Sqrt(wx * wx + wy * wy), band = rim - hole;
                    // Notches on the rim, shorter as the time runs out: the bigger the circle the more of them.
                    double notches = Math.Max(8, Math.Round(2 * Math.PI * rim / 20)), way = Math.Atan2(wy, wx) / (2 * Math.PI);
                    double off = Math.Abs(way * notches - Math.Round(way * notches)) / notches * 2 * Math.PI * r;
                    if (off < 1.1 && rim - r < 3 + Math.Min(8, band * 0.16f) * (1 - p))
                    {
                        own = Tick;
                        return next ? 3 : 2;
                    }
                    // The heat's inner side is uneven, as fire is; what comes later has none.
                    float left = rim - band * p, edge = left + Math.Min(1.6f, left * 0.02f) * (float)Math.Sin(way * 2 * Math.PI * Math.Max(5, Math.Round(left / 9)) + r * 0.05f);
                    return r > edge ? r < edge + 1.4f * s && next ? 2 : 1 : 0;
                }
                case WarnFill.Cross:
                {
                    float du = Math.Abs(u - length / 2), side = half - Math.Abs(v);
                    if (du + Math.Abs(v) < half) return 4;
                    bool come = du < p * length / 2;
                    if (side < 7 && Frac(du / 16) < 0.13f) return come && next ? 3 : 2;
                    return come ? 1 : 0;
                }
                case WarnFill.Axis:
                {
                    float gone = p * length;
                    if (Math.Abs(v) < 1.2f && u < gone) return next ? 3 : 2;
                    return Math.Abs(v) < half * 0.45f && u < gone ? 1 : 0;
                }
                case WarnFill.Fingers:
                {
                    float r = (float)Math.Sqrt(wx * wx + wy * wy), a = (float)Math.Abs(Math.Atan2(v, u)), shut = open * (1 - p);
                    if (a < shut) return Frac(r / 26 + a * a * 1.6f) < 0.07f ? 2 : 0;
                    if (next && (a - shut) * r < 1.6f && r > rim * 0.55f) return r > rim * 0.8f ? 3 : 2;
                    // Bent the way fingers are, four to a side.
                    return Frac(r / 26 + a * a * 1.6f) < 0.12f ? 2 : 1;
                }
                case WarnFill.Sand:
                {
                    float r = (float)Math.Sqrt(wx * wx + wy * wy), far = Math.Max(length, 1), along = Math.Min(1, r / far);
                    // Back the way it went: from the far end to the near one, a step at a time.
                    float step = (float)Math.Floor(along * 14) / 14;
                    // Gold notches in the corners, going out one after another.
                    float cu = Math.Min(u, length - u), cv = half - Math.Abs(v);
                    if (cu > 2 && cv > 2 && cu < 10 && cv < 10 && (cu < 5 || cv < 5) && p < 0.85f)
                    {
                        own = Gold;
                        return 3;
                    }
                    if (step < 1 - p) return Frac(along * 14) < 0.06f ? 2 : 0;
                    int cx = (int)Math.Floor(u / 6 + p * 9), cy = (int)Math.Floor(v / 6);
                    if (PixelNoise.Hash(cx, cy, 71) % 7 == 0 && Frac(u / 6 + p * 9) < 0.34f && Frac(v / 6) < 0.34f)
                    {
                        own = Sand;
                        return next ? 3 : 2;
                    }
                    return 1;
                }
                case WarnFill.Pair:
                {
                    // Drawn in from both ends of each half toward its middle line, arrow by arrow.
                    float dv = Math.Abs(v), left = half * (1 - p);
                    if (next && half - dv < 5) return 3;
                    if (next && Math.Abs(dv - left) < 1) return 2;
                    // The half of a square on the side it is folded over to: the other one lies there.
                    float from = v + half, mid = Math.Abs(u - length / 2);
                    if (half < length && Math.Max(mid, from) is > 11 and < 14 && from < 14) return next ? 3 : 2;
                    if (dv < left) return 0;
                    return Frac((dv - Math.Abs(u - length / 2) * 0.7f) / 14) < 0.14f ? 2 : 1;
                }
                case WarnFill.Border:
                {
                    // Bright close to the sides, the wide inside almost bare.
                    float r = (float)Math.Sqrt(wx * wx + wy * wy), side = Side(u, Math.Abs(v), r, length, half, rim, hole);
                    if (Round(length, half, rim))
                    {
                        // A ring: a plain line comes out from its inner side.
                        float line = hole + p * (rim - hole);
                        if (next && Math.Abs(r - line) < 1.4f * s) return 2;
                        return side < 8 + 8 * p ? 1 : r < line ? 0 : 4;
                    }
                    if (next && Math.Abs(u - p * length) < 2.2f) return 3;
                    // Specks near the side, drawn out toward it.
                    int cx = (int)Math.Floor(u / 11), cy = (int)Math.Floor(v / 11);
                    if (side < 26 && PixelNoise.Hash(cx, cy, 37) % 5 == 0 && (half - Math.Abs(v) < Math.Min(u, length - u) ? Frac(u / 11) < 0.12f : Frac(v / 11) < 0.12f)) return 2;
                    return side < 8 + 8 * p ? 1 : u < p * length ? 0 : 4;
                }
                case WarnFill.Depths:
                {
                    double turn = Math.Atan2(wy - farY, wx - farX) / (2 * Math.PI) * 48;
                    bool come = field.Fill[i] <= filled;
                    if (next && come && field.Fill[i] > filled - field.Front) return 3;
                    return Math.Abs(turn - Math.Round(turn)) < 0.1 ? come ? 2 : 1 : come ? 1 : 0;
                }
                case WarnFill.Slabs:
                {
                    // Row after row of slabs, the seams dark; the line that comes on is apart from them.
                    const float Slab = 32;
                    if (next && Math.Abs(u - p * length) < 1.6f) return 3;
                    if (Frac(u / Slab) < 0.05f || Frac(v / Slab) < 0.05f) return 4;
                    return (float)Math.Floor(u / Slab) * Slab + Slab < p * length ? 1 : 0;
                }
                case WarnFill.Crack:
                {
                    // The crack the fire comes out of, dark where it has not come yet.
                    float bend = half * 0.34f * ((float)Math.Sin(u * 0.045f) + 0.6f * (float)Math.Sin(u * 0.11f + 1.7f)) * Math.Min(1, u / 30);
                    float off = Math.Abs(v - bend), thick = 0.8f + 1.3f * (1 - u / Math.Max(1, length));
                    bool come = u < p * length;
                    if (off < thick)
                    {
                        // White only where it is opening just now, the fire standing in it behind that.
                        if (come && next && p * length - u < 26) return 3;
                        if (come) return 2;
                        own = Under;
                        return next ? 5 : 1;
                    }
                    // A branch every so far, one side and the other.
                    float br = Frac(u / 44), side = ((int)(u / 44) & 1) == 0 ? 1 : -1;
                    if (br < 0.45f && Math.Abs((v - bend) * side - br * 44 * 0.9f) < 1.1f) return come ? 2 : 1;
                    return come ? 1 : 0;
                }
                case WarnFill.Vent:
                {
                    float r = (float)Math.Sqrt(wx * wx + wy * wy), a = (float)Math.Atan2(v, u);
                    float gone = p * rim * (1 + 0.012f * (float)Math.Sin(a * 9 + 1));
                    // The vent's own lip, hot from the first.
                    if (next && r > 9 && r < 11.5f) return 3;
                    if (r > gone) return 0;
                    return gone - r < 2 * s && next ? 2 : 1;
                }
                case WarnFill.Flow:
                {
                    float gone = p * (length + half * 0.6f) - v * v / Math.Max(1, half) * 0.6f;
                    if (u > gone) return 0;
                    if (gone - u < 2.6f) return next ? 3 : 2;
                    return 1;
                }
                default:
                    if (field.Fill[i] > filled || p <= 0) return 0;
                    return next && field.Fill[i] > filled - Math.Min(field.Front, 255 * 2.6f / Math.Max(26, Math.Max(length, rim))) ? 2 : 1;
            }
        }
    }
}
