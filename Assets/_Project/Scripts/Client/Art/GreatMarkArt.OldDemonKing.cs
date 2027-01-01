using System;
using Game.Core;

namespace Game.Client
{
    // What lies inside the old demon king's warnings, one for each of his attacks.
    enum DemonInk : byte
    {
        Plain,
        // Black fire's embers, as drops of many sizes.
        Fire,
        // Veins out of the wrist of his shadow's hand.
        Hand,
        // Long grooves that narrow the way the spears go.
        Blade,
        // Soot, wound one way.
        Curl, CurlBack,
        // The floor cracking along his shade's road.
        Cracks,
        // Facets of the broken mirror.
        Glass,
        // Prints, their toes the way he went.
        Steps, StepsOut, StepsIn,
        // Ash driven toward the lantern.
        Ash,
        // Broken foam, finer the farther it has come.
        Foam,
    }

    // The old demon king's warnings (Docs/EffectReview/old_demon_king.md): the same shape filling from the same place with
    // the same front as everyone's, the inside quiet enough to see whoever stands there, and no hatching. The edge of the
    // next one is drawn again over his effects (GreatMarkArt.Rim).
    static partial class GreatMarkArt
    {
        static readonly Rgba DemonSoot = new Rgba(24, 9, 38), DemonChar = new Rgba(14, 6, 22), DemonRust = new Rgba(96, 40, 92);

        static float Mix(float low, float high, float part) => low + (high - low) * part;

        // The colours of EffectArt.SakuraSign, the sign over whoever must not be struck.
        static readonly Rgba LouTip = new Rgba(255, 236, 244), LouBody = new Rgba(255, 176, 204), LouDeep = new Rgba(200, 68, 120);

        // The ground round the child, in place of a circle: that blossom lying open, five notched petals drawn in line with a
        // vein up each, opening from her feet outward (open 0 to 1). Nothing is drawn near her, so her face stays clear.
        public static void LouPetals(HazardField field, float open, byte[] buffer)
        {
            int w = field.Width, h = field.Height;
            float whole = w / 2f - 1, size = whole * open;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int at = ((h - 1 - y) * w + x) * 4;
                    buffer[at + 3] = 0;
                    float dx = x + 0.5f - field.OriginX, dy = field.OriginY - y - 0.5f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > size || r < whole * 0.4f) continue;
                    // From the middle of the nearest petal, in degrees.
                    double a = (Math.Atan2(dy, dx) * 180 / Math.PI - 90 + 720) % 72, off = a > 36 ? 72 - a : a;
                    float reach = size * (float)(Math.Pow(Math.Max(0, Math.Cos(off * 2.5 * Math.PI / 180)), 0.45) - (off < 7 ? 0.13 * (1 - off / 7) : 0)), deep = reach - r;
                    if (deep < 0) continue;
                    float line = 2f / field.Scale;
                    if (deep < line) Put(buffer, at, LouTip, 0.9f);
                    else if (deep < line * 2) Put(buffer, at, LouBody, 0.6f);
                    else if (r < reach * 0.74f && r * Math.Sin(off * Math.PI / 180) < line / 2) Put(buffer, at, LouDeep, 0.6f);
                    else Put(buffer, at, LouBody, 0.12f + 0.16f * r / whole);
                }
        }

        // Over what HazardArt.Warn wrote (rows upwards). now is how strongly it stands, from 0 (others
        // land first) to 1 (the next); a wide one shows its whole ground before it has filled. fx, fy is where one's own feet
        // are in the picture.
        public static void Demon(HazardField field, Rgba[] tone, float progress, bool blink, float now, bool wide, bool blades, byte[] ink, float fx, float fy, byte[] join, byte[] buffer)
        {
            int w = field.Width, h = field.Height, filled = (int)(progress * 255), front = Math.Max(1, blades ? field.Front * 2 / 5 : field.Front);
            float near = 20f / field.Scale;
            bool inked = now > 0 && ink != null;
            float full = Mix(0.1f, wide ? 0.34f : 0.26f, now), bare = Mix(0.05f, wide ? 0.26f : 0.1f, now);
            if (blink) full = Mix(full, 0.4f, now);
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4, depth = field.Depth[i];
                    if (depth == 0) continue;
                    int joined = join == null ? 0 : join[i], behind = filled - field.Fill[i];
                    bool filling = progress > 0 && behind >= 0, leads = filling && behind < front;
                    if (joined == 1)
                    {
                        if (leads) Put(buffer, at, tone[1], Mix(0.15f, 0.3f, now));
                        else buffer[at + 3] = 0;
                        continue;
                    }
                    if (depth <= 2 && joined == 0)
                    {
                        if (now < 1 && depth == 2) Put(buffer, at, tone[3], 0.35f);
                        continue;
                    }
                    float dx = x - fx, dy = (y - fy) * 1.3f, d = (dx * dx + dy * dy) / (near * near), clear = d >= 1 ? 1 : 0.35f + 0.65f * d;
                    if (leads)
                    {
                        Put(buffer, at, tone[1], Mix(0.34f, 0.7f, now) * (0.6f + 0.4f * clear));
                        continue;
                    }
                    float alpha = filling ? full : bare;
                    var color = tone[2];
                    if (inked)
                        switch (ink[i])
                        {
                            case 1: (color, alpha) = (DemonSoot, (filling ? 0.46f : 0.24f) * now); break;
                            case 2: if (filling || wide) (color, alpha) = (tone[1], (filling ? 0.5f : 0.3f) * now); break;
                            case 3: if (filling) (color, alpha) = (tone[0], 0.62f * now); break;
                            case 4: alpha += 0.09f * now; break;
                            // In a wide one a piece of dark floor would pass for safe ground: it is only a duller red.
                            case 5: if (wide) alpha *= 0.66f; else (color, alpha) = (DemonSoot, 0.2f * now); break;
                        }
                    Put(buffer, at, color, alpha * clear);
                }
            }
        }

        // The blow on the floor: its edge goes bright and is gone, what was inked inside it burns low after it. The whole of
        // it is never lit, or nobody sees the next. False once over.
        public static bool DemonBlow(HazardField field, Rgba[] ramp, float age, float strength, byte[] ink, byte[] buffer)
        {
            const float Life = 0.5f, Edge = 0.16f, Front = 0.05f;
            if (age >= Life) return false;
            int w = field.Width, h = field.Height;
            // A ring of his goes off all round at once (DemonTide runs along it): a turning wedge would read as another mark.
            bool ring = field.Form == HazardForm.Donut;
            float over = ring ? 0 : HazardArt.SweepSeconds(field.Form), left = 1 - age / Life, edge = Math.Max(0, 1 - age / Edge);
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4, depth = field.Depth[i];
                    if (depth == 0) continue;
                    float since = age - over * field.Sweep[i] / 255f;
                    if (since < 0)
                    {
                        if (depth <= 2) Put(buffer, at, ramp[1], 0.8f * strength);
                        else buffer[at + 3] = 0;
                        continue;
                    }
                    if (depth <= 3)
                    {
                        Put(buffer, at, edge > 0.5f ? ramp[0] : ramp[1], Math.Max(edge, 0.45f * left) * strength);
                        continue;
                    }
                    if (since < Front && !ring)
                    {
                        Put(buffer, at, ramp[1], 0.5f * strength);
                        continue;
                    }
                    switch (ink == null ? 0 : ink[i])
                    {
                        case 1: Put(buffer, at, DemonChar, 0.62f * left); break;
                        case 2: Put(buffer, at, ramp[2], 0.75f * left * strength); break;
                        case 3: Put(buffer, at, left > 0.6f ? ramp[0] : ramp[1], 0.85f * left * strength); break;
                        case 4: Put(buffer, at, ramp[2], 0.3f * left * strength); break;
                        case 5: Put(buffer, at, DemonChar, 0.34f * left); break;
                        default: Put(buffer, at, ramp[3], 0.24f * left * strength); break;
                    }
                }
            }
            return true;
        }

        // What it leaves on the floor: the same inking burnt in, low.
        public static void DemonScar(HazardField field, byte[] ink, byte[] buffer)
        {
            int w = field.Width, h = field.Height;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = ((h - 1 - y) * w + x) * 4, depth = field.Depth[i];
                    if (depth == 0) continue;
                    int mark = ink == null ? 0 : ink[i];
                    if (mark == 1) Put(buffer, at, DemonChar, 0.5f);
                    else if (mark == 2 || mark == 3) Put(buffer, at, DemonRust, 0.36f);
                    else if (depth <= 2) Put(buffer, at, DemonSoot, PixelNoise.Value(x / 5, y / 5, 61) > 0.45f ? 0.4f : 0);
                    else Put(buffer, at, DemonSoot, 0.1f);
                }
        }

        // The inking itself, once for each mark. way is in radians (y up); px, py is where it comes from or runs to, in the
        // world's pixels from the mark's own place.
        public static byte[] DemonInked(HazardField field, DemonInk kind, float way, float px, float py, int seed)
        {
            if (kind == DemonInk.Plain) return null;
            int w = field.Width, h = field.Height;
            var ink = new byte[w * h];
            float cos = MathF.Cos(way), sin = MathF.Sin(way), s = field.Scale;
            bool band = field.Form == HazardForm.Band || field.Form == HazardForm.Gapped;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, depth = field.Depth[i];
                    if (depth <= 2) continue;
                    float dx = (x + 0.5f - field.OriginX) * s, dy = (field.OriginY - y - 0.5f) * s;
                    ink[i] = kind switch
                    {
                        DemonInk.Fire => Ember(dx, dy, seed),
                        DemonInk.Hand => Vein(dx - px, dy - py, MathF.Atan2(-py, -px), seed),
                        DemonInk.Blade => Groove(dx * cos + dy * sin, -dx * sin + dy * cos, seed),
                        DemonInk.Curl => Soot(dx, dy, 1, seed),
                        DemonInk.CurlBack => Soot(dx, dy, -1, seed),
                        DemonInk.Cracks => band ? Road(dx * cos + dy * sin, -dx * sin + dy * cos, seed) : Burst(dx, dy, seed),
                        DemonInk.Glass => Facet(dx, dy, seed, s),
                        DemonInk.Steps => Prints(dx * cos + dy * sin, -dx * sin + dy * cos),
                        DemonInk.StepsOut => Ringed(dx, dy, 1),
                        DemonInk.StepsIn => Ringed(dx, dy, -1),
                        DemonInk.Ash => Drift(dx - px, dy - py, seed),
                        _ => Bubbles(dx, dy, depth, seed),
                    };
                }
            return ink;
        }

        // A drop with its point up on a spot of soot, one to a cell, of its own size.
        static byte Ember(float x, float y, int seed)
        {
            const float Cell = 14;
            byte found = 0;
            for (int below = 0; below >= -1; below--)
            {
                int cx = (int)MathF.Floor(x / Cell), cy = (int)MathF.Floor(y / Cell) + below;
                if (PixelNoise.Value(cx, cy, seed + 5) < 0.3f) continue;
                float size = 1.2f + 3f * PixelNoise.Value(cx, cy, seed + 6) * PixelNoise.Value(cx, cy, seed + 9);
                float tx = x - (cx + 0.3f + 0.4f * PixelNoise.Value(cx, cy, seed + 7)) * Cell, ty = y - (cy + 0.3f + 0.4f * PixelNoise.Value(cx, cy, seed + 8)) * Cell;
                float wide = ty < 0 ? MathF.Sqrt(Math.Max(0, size * size - ty * ty)) : size * (1 - ty / (2.6f * size));
                if (ty > -size && MathF.Abs(tx) < wide) return (byte)(size > 2.4f && ty < size * 0.8f && MathF.Abs(tx) < wide * 0.4f ? 3 : 2);
                if (ty <= 0 && tx * tx / (size * size * 3.2f) + (ty + size) * (ty + size) / (size * size * 0.9f) < 1) found = 1;
            }
            return found;
        }

        static byte Vein(float x, float y, float axis, int seed)
        {
            float r = MathF.Sqrt(x * x + y * y), a = MathF.Atan2(y, x) - axis;
            if (a > MathF.PI) a -= 2 * MathF.PI;
            if (a < -MathF.PI) a += 2 * MathF.PI;
            float many = r > 62 ? 9f : 4.5f, bend = 0.16f * (PixelNoise.Value((int)(r / 9), seed, 31) - 0.5f);
            float at = (a + bend) * many, off = MathF.Abs(at - MathF.Round(at)) / many * r, thick = 1.9f - r / 90;
            return (byte)(off < Math.Max(0.6f, thick) ? 1 : off < thick + 0.9f && PixelNoise.Value((int)(r / 7), (int)MathF.Round(at), seed) > 0.72f ? 2 : 0);
        }

        static byte Groove(float along, float across, int seed)
        {
            const float Lane = 8, Long = 112;
            int lane = (int)MathF.Floor(across / Lane);
            float s = along + Long * PixelNoise.Value(lane, seed, 41), cell = MathF.Floor(s / Long);
            float u = (s - cell * Long) / (Long * (0.5f + 0.35f * PixelNoise.Value(lane, (int)cell, seed + 42)));
            if (u >= 1) return 0;
            // Fat near the haft, a long point the way it goes.
            float half = 2.1f * (1 - u) * Math.Min(1, u * 9), off = across - (lane + 0.5f) * Lane;
            return (byte)(MathF.Abs(off) < half ? 1 : off > 0 && off < half + 1 ? 2 : 0);
        }

        static byte Soot(float x, float y, int turn, int seed)
        {
            float r = MathF.Sqrt(x * x + y * y);
            if (r < 5) return 1;
            float v = turn * MathF.Atan2(y, x) * 3 / (2 * MathF.PI) + MathF.Log(r) * 1.9f, arm = MathF.Floor(v);
            v -= arm;
            float torn = PixelNoise.Value((int)(r / 6), (int)arm & 3, seed + 51);
            return (byte)(torn < 0.25f ? 0 : v < 0.2f * torn ? 1 : v < 0.2f * torn + 0.045f ? 2 : 0);
        }

        static float Jag(float along, int seed)
        {
            float at = along / 15, low = MathF.Floor(at);
            return (PixelNoise.Value((int)low, seed, 61) * (1 - at + low) + PixelNoise.Value((int)low + 1, seed, 61) * (at - low) - 0.5f) * 2;
        }

        static byte Road(float along, float across, int seed)
        {
            float off = MathF.Abs(across - 11 * Jag(along, seed));
            if (off < 1.4f) return 1;
            if (off < 2.3f && PixelNoise.Value((int)(along / 11), seed, 63) > 0.6f) return 2;
            float start = MathF.Floor(along / 30) * 30, far = along - start;
            float side = PixelNoise.Value((int)(start / 30), seed, 64) > 0.5f ? 1 : -1;
            return (byte)(MathF.Abs(across - 11 * Jag(start, seed) - side * (far * 0.75f + 2 * Jag(along * 2, seed + 1))) < 1.1f - far / 45 ? 1 : 0);
        }

        static byte Burst(float x, float y, int seed)
        {
            float r = MathF.Sqrt(x * x + y * y), at = MathF.Atan2(y, x) * 7 / (2 * MathF.PI) + 0.16f * Jag(r, seed), off = MathF.Abs(at - MathF.Round(at)) * 2 * MathF.PI / 7 * r;
            return (byte)(off < 1.7f - r / 60 ? 1 : 0);
        }

        static byte Facet(float x, float y, int seed, float scale)
        {
            const float Cell = 30;
            int gx = (int)MathF.Floor(x / Cell), gy = (int)MathF.Floor(y / Cell), mine = 0;
            float near = float.MaxValue, second = float.MaxValue;
            for (int cy = gy - 1; cy <= gy + 1; cy++)
                for (int cx = gx - 1; cx <= gx + 1; cx++)
                {
                    float ex = (cx + PixelNoise.Value(cx, cy, seed + 71)) * Cell - x, ey = (cy + PixelNoise.Value(cx, cy, seed + 72)) * Cell - y, d = MathF.Sqrt(ex * ex + ey * ey);
                    if (d < near) (second, near, mine) = (near, d, (int)(PixelNoise.Value(cx, cy, seed + 73) * 3));
                    else if (d < second) second = d;
                }
            if (second - near < 1.1f * scale) return 2;
            return (byte)(mine == 0 ? 0 : mine == 1 ? 4 : 5);
        }

        // One print, its toes along.
        static bool Print(float along, float across) =>
            (along - 3) * (along - 3) / 30 + across * across / 11 < 1 || (along + 5) * (along + 5) / 7 + across * across / 6 < 1;

        static byte Prints(float along, float across)
        {
            float pace = MathF.Floor(along / 20 + 0.5f), side = ((int)pace & 1) == 0 ? 6 : -6;
            return (byte)(MathF.Abs(pace) <= 1 && Print(along - pace * 20, across - side) ? 1 : 0);
        }

        static byte Ringed(float x, float y, int way)
        {
            float r = MathF.Sqrt(x * x + y * y), ring = MathF.Floor(r / 26);
            float round = Math.Max(3, MathF.Floor((ring + 0.5f) * 26 * 2 * MathF.PI / 40)), at = MathF.Atan2(y, x) / (2 * MathF.PI) * round + 0.5f * ((int)ring & 1);
            return (byte)(Print((r - (ring + 0.5f) * 26) * way, (at - MathF.Round(at)) / round * 2 * MathF.PI * r) ? 1 : 0);
        }

        static byte Drift(float x, float y, int seed)
        {
            float r = MathF.Sqrt(x * x + y * y), a = MathF.Atan2(y, x), at = r / 13 + 0.5f * MathF.Sin(a * 9 + seed) + 0.25f * MathF.Sin(a * 23), ring = MathF.Floor(at), v = at - ring;
            float torn = PixelNoise.Value((int)(a * 24), (int)ring, seed + 81);
            return (byte)(torn < 0.3f ? 0 : v < 0.18f ? 1 : v < 0.26f && torn > 0.6f ? 2 : 0);
        }

        static byte Bubbles(float x, float y, int depth, int seed)
        {
            float r = MathF.Sqrt(x * x + y * y), at = r / 9, ring = MathF.Floor(at), v = at - ring, a = MathF.Atan2(y, x);
            // Shorter and rarer the farther from where it was said.
            float torn = PixelNoise.Value((int)MathF.Floor(a * (ring + 1) * 9 / (11 - Math.Min(6, ring * 0.4f))), (int)ring, seed + 91);
            return (byte)(torn > 0.62f - 0.02f * Math.Min(14, ring) ? 0 : v < 0.14f ? 2 : v < 0.3f ? 1 : 0);
        }
    }
}
