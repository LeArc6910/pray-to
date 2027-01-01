using System;
using Game.Core;

namespace Game.Client
{
    // What the front of a warning's filling leaves behind it.
    enum GreatStuff : byte
    {
        Stars,
        Embers,
        Water,
        // The crown wraith's: short wisps that lean and thin out, a grain of gold here and there.
        Souls,
        // The silk mother's: straight threads along the way it fills, tied across by a few.
        Silk,
        // Frost's: slanted needles of rime.
        Rime,
        // The fallen apostle's: none here, each attack draws its own (FallenApostleArt.Reads.cs).
        Feathers,
        // The crown wraith's own beats (GreatMarkArt.Crown.cs), last.
        Nails, Blade, Steps, Flakes, Hem, Pool,
    }

    // The great bosses' warnings (WorldView.GreatMarks.cs): the same shape filling from the same place with the same
    // front as everyone's, the boss's own stuff trailing behind that front, and the edge alone for over the effects.
    static partial class GreatMarkArt
    {
        public const int Notches = 8;
        // How deep from the edge nothing trails.
        const int Side = 8;

        // Over what HazardArt.Warn wrote (rows upwards). The front itself stays as that drew it: a warning is read by how it
        // grows. Where another mark draws the floor they share (join 1) it still goes through, faint.
        public static void Trail(HazardField field, Rgba[] tone, float progress, GreatStuff stuff, byte[] join, byte[] buffer)
        {
            int w = field.Width, h = field.Height, filled = (int)(progress * 255), front = Math.Max(1, field.Front);
            bool band = field.Form == HazardForm.Band || field.Form == HazardForm.Gapped;
            // How far behind the front its stuff goes, in fronts.
            int trail = TrailOf(stuff);
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4, depth = field.Depth[i];
                    if (depth == 0) continue;
                    int joined = join == null ? 0 : join[i];
                    int behind = filled - field.Fill[i];
                    bool filling = progress > 0 && behind >= 0, leads = filling && behind < field.Front;
                    if (joined == 1)
                    {
                        if (leads) Put(buffer, at, tone[1], 0.3f);
                        else buffer[at + 3] = 0;
                        continue;
                    }
                    // An edge that lies inside another mark is filled like the rest.
                    if (joined == 2) Put(buffer, at, leads ? tone[1] : tone[2], leads ? 0.7f : !filling ? 0.14f : ((x + y) & 3) == 0 ? 0.42f : 0.26f);
                    if (!filling || leads || joined == 0 && depth <= Side) continue;
                    float far = (behind - field.Front) / (float)front;
                    if (far < trail && Lit(field, x, y, far, stuff, band, out bool bright)) Put(buffer, at, bright ? tone[0] : tone[1], bright ? 0.8f : 0.5f);
                }
            }
        }

        static bool Lit(HazardField field, int x, int y, float far, GreatStuff stuff, bool band, out bool bright)
        {
            bright = false;
            if (stuff == GreatStuff.Feathers) return false;
            if (IsCrown(stuff)) return CrownLit(field, x, y, far, stuff, out bright);
            float wx = x + 0.5f - field.OriginX, wy = field.OriginY - (y + 0.5f);
            float along = wx * field.Cos + wy * field.Sin, across = -wx * field.Sin + wy * field.Cos;
            // A circle's or a cone's front is an arc: what runs along it is the way round.
            float u = band ? across : (float)Math.Atan2(across, along) * Math.Max(12, (float)Math.Sqrt(wx * wx + wy * wy));
            int part = (int)Math.Floor(u / 11);
            float own = PixelNoise.Value(part, 3, 71);
            switch (stuff)
            {
                case GreatStuff.Embers:
                {
                    // Falling streaks, all leaning the same way, each its own length.
                    float slant = u + far * 5;
                    int one = (int)Math.Floor(slant / 7);
                    float length = 0.5f + 2.3f * PixelNoise.Value(one, 5, 71), side = slant - one * 7;
                    bright = far < 0.35f;
                    return side < 2 && far < length && PixelNoise.Value(one, 9, 71) > 0.3f;
                }
                case GreatStuff.Stars:
                {
                    // A crest that rises and falls, with a point of light on some of its tops.
                    float crest = 0.7f + 0.6f * (float)Math.Sin(u * 0.28f);
                    bright = own > 0.72f && Math.Abs(u - (part + 0.5f) * 11) < 1.6f && far < 1.5f;
                    return bright || own > 0.22f && Math.Abs(far - crest) < 0.22f;
                }
                case GreatStuff.Souls:
                {
                    // A wisp leans over as it falls behind, and is gone sooner at its thin end.
                    float sway = u + 2.4f * (float)Math.Sin(far * 2.2f + 6 * own), length = 0.9f + 1.8f * own;
                    float off = Math.Abs(sway - (part + 0.5f) * 11);
                    bright = own > 0.7f && off < 1.2f && Math.Abs(far - length) < 0.16f;
                    return bright || own > 0.2f && far < length && off < 1.7f * (1 - far / length) + 0.4f;
                }
                case GreatStuff.Silk:
                {
                    float off = Math.Abs(u - (part + 0.5f) * 11), tie = 0.5f + 0.9f * (part & 1);
                    bright = off < 1.2f && Math.Abs(far - tie) < 0.14f;
                    return bright || off < 0.7f && far < 2.4f || own > 0.45f && Math.Abs(far - tie - off * 0.03f) < 0.07f;
                }
                case GreatStuff.Rime:
                {
                    // Two needles from one root, leaning apart.
                    float lean = Math.Abs(u - (part + 0.5f) * 11), length = 0.8f + 1.4f * own;
                    bright = lean < 0.9f && far < 0.5f;
                    return own > 0.15f && far < length && Math.Abs(lean - far * 2.1f) < 0.8f;
                }
                default:
                {
                    // Short and long strokes of light on water, at uneven depths.
                    float at = 0.2f + 1.9f * PixelNoise.Value(part, 7, 71), swell = 0.2f * (float)Math.Sin(u * 0.5f);
                    bright = far < 0.5f;
                    return own > 0.25f && Math.Abs(far - at - swell) < 0.2f && Math.Abs(u - (part + 0.5f) * 11) < 2.5f + 4 * own;
                }
            }
        }

        // The edge alone, with short marks inward: eight round a circle or on a band's sides, lit one after another.
        public static void Rim(HazardField field, Rgba[] tone, int lit, bool blink, byte[] join, byte[] buffer)
        {
            int w = field.Width, h = field.Height;
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4, depth = field.Depth[i];
                    buffer[at + 3] = 0;
                    if (depth == 0 || depth > 7 || join != null && join[i] != 0) continue;
                    if (depth == 1) Put(buffer, at, blink ? Rgba.White : tone[0], 1);
                    else if (depth == 2) Put(buffer, at, tone[4], 0.85f);
                    else
                    {
                        int notch = Notch(field, x, y);
                        // Bands that part from one point do not heap their first notches there.
                        if (join != null && notch == 0 && field.Form != HazardForm.Circle && field.Form != HazardForm.Donut) continue;
                        if (notch >= 0 && notch < lit) Put(buffer, at, tone[0], 0.95f);
                    }
                }
            }
        }

        static int Notch(HazardField field, int x, int y)
        {
            if (field.Form == HazardForm.Circle || field.Form == HazardForm.Donut || field.Form == HazardForm.Blot)
            {
                float wx = x + 0.5f - field.OriginX, wy = field.OriginY - (y + 0.5f);
                double turn = (Math.PI / 2 - Math.Atan2(wy, wx)) / (2 * Math.PI) * Notches;
                turn = (turn % Notches + Notches) % Notches;
                int near = (int)Math.Round(turn) % Notches;
                double off = Math.Abs(turn - Math.Round(turn)) * 2 * Math.PI / Notches * Math.Sqrt(wx * wx + wy * wy);
                return off < 1.3 ? near : -1;
            }
            // Along the way it fills, so the pair on both sides runs with the front.
            float step = 256f / Notches, value = field.Fill[y * field.Width + x] / step;
            int part = (int)Math.Floor(value);
            return value - part < Math.Max(0.08f, field.Front / step * 0.25f) ? part : -1;
        }

        // The double ring under one's own feet: white with a dark one round it, open at the sides.
        public static PixelImage Foot()
        {
            const int w = 25, h = 15;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x - (w - 1) / 2f, dy = (y - (h - 1) / 2f) * 1.75f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > 9.2f && r <= 10.6f) image[x, y] = Rgba.White;
                    else if (r > 7.6f && r <= 9.2f || r > 10.6f && r <= 12.1f) image[x, y] = new Rgba(16, 18, 30, 215);
                }
            return image;
        }

        static void Put(byte[] buffer, int at, Rgba color, float alpha)
        {
            buffer[at] = color.R;
            buffer[at + 1] = color.G;
            buffer[at + 2] = color.B;
            buffer[at + 3] = (byte)(255 * alpha);
        }
    }
}
