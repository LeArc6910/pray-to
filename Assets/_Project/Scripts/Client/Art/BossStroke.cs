using System;

namespace Game.Client
{
    // What a boss's stroke is made of (Docs/BossRework.md 7.7): each has a shape of its own, so that a cut is told
    // from another's with the colour taken away.
    enum BossStroke : byte
    {
        // Kyle: a cut fat near the hand and drawn out thin, with two lines of it a moment late along one side, broken.
        Echo,
        // The apostle: a feather. A quill, and barbs leaning back off it, split here and there.
        Quill,
        // The marshal: a spear. A straight shaft, splinters along it, and a leaf of a blade at the end.
        Spear,
        // The knight of frost: a ridge of ice, all corners, lit on one face.
        Ice,
        // The knight of embers: a tongue of fire that wavers and lies back along the way it came.
        Flame,
        // The red dragon: three claws side by side, the middle one longest, torn at their ends.
        Claw,
    }

    // The strokes, drawn along +x (Line) or bent round an arc centred on +x (Arc), in white and greys for the view to
    // tint. The samurai keeps the blade of light (EffectArt.Slash).
    static class BossStrokeArt
    {
        // How far from its line a stroke reaches, in pixels.
        const int Half = 9;

        public static PixelImage Line(BossStroke stroke, int length)
        {
            var image = new PixelImage(length, 2 * Half + 1);
            for (int x = 0; x < length; x++)
                for (int y = 0; y < image.Height; y++)
                {
                    var ink = Ink(stroke, x, Half - y, length);
                    if (ink.A > 0) image[x, y] = ink;
                }
            return image;
        }

        public static PixelImage Arc(BossStroke stroke, int radius, int degrees)
        {
            int size = 2 * (radius + Half) + 2;
            var image = new PixelImage(size, size);
            float centre = size / 2f, span = degrees / 2f, length = radius * degrees * (float)Math.PI / 180;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - centre, v = centre - (y + 0.5f);
                    float across = (float)Math.Sqrt(u * u + v * v) - radius;
                    if (Math.Abs(across) > Half + 0.5f) continue;
                    float angle = (float)(Math.Atan2(v, u) * 180 / Math.PI);
                    if (Math.Abs(angle) > span) continue;
                    var ink = Ink(stroke, (angle + span) / degrees * length, across, length);
                    if (ink.A > 0) image[x, y] = ink;
                }
            return image;
        }

        // x along the stroke from where it starts, v across it (up, or out from the middle of an arc).
        static Rgba Ink(BossStroke stroke, float x, float v, float length)
        {
            float u = Math.Clamp(x / length, 0, 1);
            switch (stroke)
            {
                case BossStroke.Quill: return Quill(x, v, u, length);
                case BossStroke.Spear: return Spear(x, v, length);
                case BossStroke.Ice: return Ice(x, v, u);
                case BossStroke.Flame: return Flame(x, v, u);
                case BossStroke.Claw: return Claw(x, v, u);
                default: return Echo(x, v, u);
            }
        }

        static readonly Rgba Pale = new Rgba(226, 226, 232), Body = new Rgba(182, 182, 194, 235), Rim = new Rgba(140, 140, 156, 190);

        static float Noise(int i, int salt) => PixelNoise.Value(i, salt, 37);

        // White at the heart, greyer to the rim, whose last pixels are thinned out.
        static Rgba Shade(float across, float x, float v)
        {
            if (across < 0.35f) return Rgba.White;
            if (across < 0.65f) return Pale;
            if (across < 0.92f) return Body;
            return (((int)Math.Floor(x) + (int)Math.Floor(v)) & 1) == 0 ? Rim : Rgba.Clear;
        }

        static Rgba Echo(float x, float v, float u)
        {
            float full = u < 0.2f ? (float)Math.Sqrt(u / 0.2f) : (float)Math.Pow((1 - u) / 0.8f, 0.85);
            float wide = 4.2f * full, off = Math.Abs(v);
            if (off <= wide + 0.3f) return Shade(off / Math.Max(1, wide), x, v);
            // The same cut a moment ago, and a moment before that.
            if (u > 0.12f && u < 0.8f && Math.Abs(v - 6) < 0.6f && (int)x % 22 < 17) return Body;
            if (u > 0.22f && u < 0.62f && Math.Abs(v - 8.4f) < 0.6f && (int)x % 13 < 7) return Rim;
            return Rgba.Clear;
        }

        static Rgba Quill(float x, float v, float u, float length)
        {
            float off = Math.Abs(v);
            if (off < 0.8f) return Rgba.White;
            // A bare quill at its root, the vane full past it and closing to a point.
            if (u < 0.06f) return Rgba.Clear;
            float t = (u - 0.06f) / 0.94f;
            float vane = (v > 0 ? 8.2f : 6.2f) * (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(t, 0.75)), 0.6);
            if (off > vane) return Rgba.Clear;
            // The barbs lean back: each is one slanting line, with a gap after every third; now and then a split.
            int barb = (int)Math.Floor(x + 1.3f * off);
            if (barb % 4 == 3) return Rgba.Clear;
            if (Noise(barb / 12, v > 0 ? 1 : 2) > 0.72f && barb % 12 < 5 && off > 2) return Rgba.Clear;
            return off < vane * 0.35f ? Pale : off < vane * 0.75f ? Body : Rim;
        }

        static Rgba Spear(float x, float v, float length)
        {
            float blade = Math.Min(length * 0.42f, 64), root = length - blade, off = Math.Abs(v);
            if (x >= root)
            {
                float t = (x - root) / blade;
                float wide = 7.6f * (t < 0.28f ? (float)Math.Pow(t / 0.28f, 0.6) : (float)Math.Pow((1 - t) / 0.72f, 0.8));
                if (off > wide + 0.3f) return Rgba.Clear;
                // A ridge down it, one face lit and the other not.
                return off < 0.9f ? Rgba.White : off > wide - 1.1f ? Rgba.White : v > 0 ? Pale : Rim;
            }
            // The collar under the blade.
            if (root - x < 3) return off < 4 ? Pale : Rgba.Clear;
            if (off < 1.6f) return x < 6 && off > 0.6f ? Rgba.Clear : off < 0.6f ? Rgba.White : Body;
            // Splinters torn off along the shaft, lying forward.
            int cell = (int)(x / 11);
            float lean = v - (Noise(cell, 5) > 0.5f ? 1 : -1) * (2.6f + 0.35f * (x % 11));
            return Noise(cell, 6) > 0.4f && Math.Abs(lean) < 0.6f && x % 11 < 9 ? Rim : Rgba.Clear;
        }

        static Rgba Ice(float x, float v, float u)
        {
            // Corners of uneven length, the two sides out of step.
            float Edge(int salt, float step, float shift)
            {
                float at = (x + shift) / step;
                int cell = (int)Math.Floor(at);
                float part = at - cell, tall = 3.2f + 5.2f * Noise(cell, salt), peak = 0.25f + 0.2f * Noise(cell, salt + 1);
                return part < peak ? 2 + (tall - 2) * part / peak : 2 + (tall - 2) * (1 - part) / (1 - peak);
            }
            float taper = Math.Min(1, Math.Min(u, 1 - u) * 7);
            float wide = (v >= 0 ? Edge(11, 15, 0) : Edge(14, 12, 5)) * taper;
            float off = Math.Abs(v);
            if (off > wide) return Rgba.Clear;
            float spine = 0.9f * (Noise((int)(x / 9), 17) - 0.5f) * 3 * taper;
            if (Math.Abs(v - spine) < 0.7f || off > wide - 0.9f) return Rgba.White;
            return v > spine ? Pale : Rim;
        }

        static Rgba Flame(float x, float v, float u)
        {
            float full = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 1.25)), 0.6);
            float middle = -1.6f + 1.5f * (float)Math.Sin(x * 0.19f), up = v - middle;
            // Tongues along the upper side, each rising from its front and lying back; the under side only wavers.
            float at = (x + 0.9f * Math.Max(0, up)) / 17;
            int cell = (int)Math.Floor(at);
            float part = at - cell, lick = 2 + (3.5f + 5 * Noise(cell, 21)) * (float)Math.Pow(1 - Math.Abs(2 * part - 1), 1.4);
            float wide = (up >= 0 ? lick : 2.4f + 1.1f * (float)Math.Sin(x * 0.33f + 1)) * full, off = Math.Abs(up);
            if (off > wide + 0.2f) return Rgba.Clear;
            return Shade(off / Math.Max(1, wide), x, v);
        }

        static Rgba Claw(float x, float v, float u)
        {
            for (int k = -1; k <= 1; k++)
            {
                // The outer two start later and end sooner, and lean in towards the middle one's end.
                float from = k == 0 ? 0 : 0.1f, to = k == 0 ? 1 : 0.86f;
                if (u <= from || u >= to) continue;
                float own = (u - from) / (to - from), middle = k * (6.1f - 1.6f * own), full = own < 0.16f ? own / 0.16f : (float)Math.Pow((1 - own) / 0.84f, 0.7);
                float wide = 2.1f * full + 0.3f * Noise((int)(x / 5), 31 + k), off = Math.Abs(v - middle);
                if (off <= wide) return Shade(off / Math.Max(1, wide), x, v);
            }
            return Rgba.Clear;
        }
    }
}
