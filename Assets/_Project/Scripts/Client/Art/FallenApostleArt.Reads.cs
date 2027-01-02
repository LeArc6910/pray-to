using System;

namespace Game.Client
{
    // What lies inside each of the apostle's warnings, and the small signs beside them (WorldView.FallenApostle.Reads.cs).
    // A warning's shape, its start and the way it fills are everyone's (HazardArt.Warn): only the grain between its lines
    // is its own, faint ahead of the front and lit behind it, so that one attack is told from another before it lands.
    enum ApostleGrain : byte
    {
        None,
        // Thrown feathers: a shaft down the middle, barbs laid back from it, the front drawn out to a nib.
        Quill,
        // The path of the sword: barbs laid along it toward its point.
        Blade,
        // A slash: barbs bent the way it sweeps.
        Slash,
        // Both wings round: feathers lying along the ring, lit one after another the one way round.
        Turning,
        // The wings shut: feathers bent in to the breast, that come in and stop.
        Folding,
        // The wings thrown open: the same, running outward.
        Opening,
        // A lamp landed on: its roof, and the shadows of feathers closing in under it.
        Lamp,
        // One feather come down on its point: barbs closing in to where it stands.
        Point,
        // Rows of feathers side by side; the odd rows half a feather over.
        Row, RowOver,
        // A wing laid on the floor, bending round at its end to the next way (to the other hand when hand is -1).
        Wing,
        // To a lamp: its shape at the far end, sparks running in, the feathers overlapping near the middle.
        Snuff,
        // A wing folding in: long feathers far out, short ones over them nearer, one nib running in.
        Coverts,
        // The light of a lamp: rays, with the lamp itself left bare.
        Rays,
    }

    static partial class FallenApostleArt
    {
        static readonly Rgba GrainLit = new Rgba(255, 214, 236), GrainDark = new Rgba(34, 10, 44);

        static float Wrap(float value, float by) => value - by * (float)Math.Floor(value / by);

        static void Over(byte[] buffer, int at, Rgba color, float alpha)
        {
            float under = buffer[at + 3] / 255f, all = alpha + under * (1 - alpha);
            if (all <= 0) return;
            buffer[at] = (byte)((color.R * alpha + buffer[at] * under * (1 - alpha)) / all);
            buffer[at + 1] = (byte)((color.G * alpha + buffer[at + 1] * under * (1 - alpha)) / all);
            buffer[at + 2] = (byte)((color.B * alpha + buffer[at + 2] * under * (1 - alpha)) / all);
            buffer[at + 3] = (byte)(255 * all);
        }

        // Over what the shared warning wrote (rows upwards). length is how far the shape reaches in the world's pixels, wide
        // a band's width or a ring's hole.
        public static void Grain(HazardField field, ApostleGrain grain, float progress, float length, float wide, float hand, float lampX, float lampY, Rgba[] tone, byte[] join, byte[] buffer)
        {
            if (grain == ApostleGrain.None) return;
            int w = field.Width, h = field.Height, scale = field.Scale;
            bool band = field.Form == HazardForm.Band;
            float filled = progress * 255, half = wide / 2;
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4, depth = field.Depth[i];
                    if (depth <= 2 || buffer[at + 3] == 0 || join != null && join[i] == 1) continue;
                    float wx = (x + 0.5f - field.OriginX) * scale, wy = (field.OriginY - y - 0.5f) * scale;
                    float along = wx * field.Cos + wy * field.Sin, aside = (-wx * field.Sin + wy * field.Cos) * hand;
                    if (grain == ApostleGrain.Rays) (along, aside) = (wx - lampX, wy - lampY);
                    float ahead = field.Fill[i] - filled;
                    // 1 lit, -1 dark, 0 nothing; over 1 it is as bright ahead of the front as behind it.
                    float told = band ? Banded(grain, along, aside, length, half, ahead * length / 255, progress) : Rounded(grain, along, aside, length, wide, scale, progress);
                    if (told == 0) continue;
                    if (told <= -2) { buffer[at + 3] = (byte)(buffer[at + 3] * 0.25f); continue; }
                    if (told > 1) Over(buffer, at, tone[0], 0.95f);
                    else if (told > 0) Over(buffer, at, ahead <= 0 ? GrainLit : tone[1], (ahead <= 0 ? 0.62f : 0.3f) * told);
                    else Over(buffer, at, GrainDark, (ahead <= 0 ? 0.6f : 0.34f) * -told);
                }
            }
        }

        static float Banded(ApostleGrain grain, float along, float aside, float length, float half, float ahead, float progress)
        {
            float far = Math.Abs(aside), u = along / length;
            switch (grain)
            {
                case ApostleGrain.Quill:
                {
                    // The bar that tells the width stays where it is; only its middle runs ahead, to a nib.
                    if (progress > 0 && ahead > 0 && ahead < 13 - far * 1.7f) return 2;
                    if (far < 0.8f) return 1;
                    return far < half - 3 && Wrap(along + far * 1.5f, 8) < 1.5f ? (aside > 0 ? 0.7f : -0.9f) : 0;
                }
                case ApostleGrain.Blade:
                {
                    if (progress > 0 && ahead > 0 && ahead < 20 - far * 1.3f) return 2;
                    if (far < 0.8f) return 1;
                    // Laid flat along it, longer toward the point.
                    return Wrap(along - far * 3.2f, 26) < 3 + 5 * u && far < half * (0.45f + 0.5f * u) ? (Wrap(along - far * 3.2f, 52) < 26 ? 0.75f : -1) : 0;
                }
                case ApostleGrain.Row:
                case ApostleGrain.RowOver:
                {
                    const float each = 13;
                    float over = Wrap(aside + half + (grain == ApostleGrain.RowOver ? each / 2 : 0), each) - each / 2, off = Math.Abs(over);
                    int one = (int)Math.Floor((aside + half + (grain == ApostleGrain.RowOver ? each / 2 : 0)) / each);
                    // Each a little further on than the one beside it, its nib first.
                    float nib = length - 6 - 5 * (one & 1);
                    if (along > nib || along < 5) return 0;
                    if (off < 0.8f) return 1;
                    if (off > Math.Min(4.6f, (nib - along) * 0.45f)) return 0;
                    return Wrap(along + off * 1.6f, 6) < 1.6f ? 0.5f : -0.8f;
                }
                case ApostleGrain.Wing:
                {
                    float v = (aside + half) / (2 * half);
                    // Bends round as it nears its end: the grain winds toward the way it goes next.
                    float bend = Math.Max(0, (along - (length - half * 2.6f)) / (half * 2.6f)), line = along + (1 - v) * 20 + bend * bend * (v - 0.5f) * 90;
                    if (v > 0.9f) return 0.9f;
                    // One nib at a time down the leading edge, only on the road whose filling has begun.
                    if (progress > 0)
                    {
                        float nib = length * Wrap(progress * 2.5f, 1), back = nib - along, off = Math.Abs(v - 0.72f) * 2 * half;
                        if (back > 0 && back < 16 && off < back * 0.4f && off < 4.5f) return 2;
                    }
                    float cell = Wrap(line, 17);
                    return cell < 1.6f ? 0.8f : cell < 7 && v < 0.82f ? -0.75f : 0;
                }
                case ApostleGrain.Snuff:
                {
                    float end = length - along;
                    // A lamp at the far end: its roof, its glass, the flame in it.
                    if (end < 30)
                    {
                        float body = end > 24 ? 0 : end > 20 ? 5 : end > 7 ? 9 + 3 * (float)Math.Sin((end - 7) / 13 * Math.PI) : end > 4 ? 12 : 6;
                        if (far < body - 1.6f) return end > 9 && end < 19 && far < 4 - Math.Abs(end - 14) * 0.5f ? 1.5f : -1;
                        if (far < body) return 1.5f;
                    }
                    // Sparks running in from it.
                    float spark = Wrap(along + progress * 110, 27);
                    if (far < 2.2f - Math.Abs(spark - 3) && along > 14 && end > 30) return 1.5f;
                    // Closer together and wider the nearer they are to the middle.
                    float gap = 5 + 9 * u;
                    return far > 2.4f && far < half * (1 - 0.55f * u) && Wrap(along + far * 1.5f, gap) < 2.4f ? -1 : 0;
                }
                case ApostleGrain.Coverts:
                {
                    // One nib on each, running in to where they all meet.
                    float nib = length * (1 - Wrap(progress * 2, 1)), back = along - nib;
                    if (progress > 0 && back > 0 && back < 20 && far < Math.Min(5.5f, back * 0.5f)) return 2;
                    if (far < 0.8f) return 0.9f;
                    // Short rounded ones over the root, long ones past them.
                    float one = u < 0.25f ? 11 : u < 0.5f ? 19 : 34, lean = u < 0.25f ? 0.06f * aside * aside : far * (u < 0.5f ? 0.9f : 1.9f);
                    float cell = Wrap(along - lean, one);
                    return cell < 1.7f ? 0.75f : cell < one * 0.45f ? -0.7f : 0;
                }
            }
            return 0;
        }

        static float Rounded(ApostleGrain grain, float along, float aside, float reach, float hole, int scale, float progress)
        {
            float r = (float)Math.Sqrt(along * along + aside * aside), way = (float)Math.Atan2(aside, along), round = (float)(way / (2 * Math.PI) + 1) % 1;
            switch (grain)
            {
                case ApostleGrain.Slash:
                {
                    float bent = Wrap(way * 9 - r * 0.035f, 1);
                    return r > reach * 0.3f && bent * r / 9 < Math.Max(0.9f * scale, r * 0.008f) ? 0.8f : r > reach * 0.3f && bent < 0.3f && Wrap(r + bent * 60, 16) < 6 ? -0.7f : 0;
                }
                case ApostleGrain.Turning:
                {
                    // Lying along the ring: a spiral so flat that it has only one way round.
                    float middle = (reach + hole) / 2, each = 15, flat = (r - hole) - round * each * 6;
                    float cell = Wrap(flat, each), feather = Wrap(round * 18 + (float)Math.Floor(flat / each) * 0.37f, 1);
                    float behind = Wrap(progress * 2.2f - round, 1);
                    bool lit = progress > 0 && behind < 0.3f;
                    if (r > reach - 5 || r < hole + 4) return 0;
                    if (Math.Abs(cell - each / 2) < 0.9f && feather > 0.06f) return lit ? 1.5f : 0.7f;
                    float off = Math.Abs(cell - each / 2), vane = 5.4f * (float)Math.Sin(Math.PI * Math.Min(1, feather * 1.04f));
                    return off < vane ? Wrap(feather * middle * 0.35f - off, 7) < 1.8f ? (lit ? 0.8f : 0.35f) : -0.8f : 0;
                }
                case ApostleGrain.Folding:
                case ApostleGrain.Opening:
                {
                    bool folds = grain == ApostleGrain.Folding;
                    // Comes in for the first half of the warning and stops there; the other runs out to the end of it.
                    float run = folds ? 1 - (1 - Math.Min(1, progress * 1.8f)) * (1 - Math.Min(1, progress * 1.8f)) : progress;
                    float bend = (r - hole) * (folds ? 0.008f : 0.006f), one = Wrap(round * 22 + bend * 3.5f, 1), off = Math.Abs(one - 0.5f) * 2 * (float)Math.PI * r / 22;
                    float span = Math.Max(1, reach - hole), deep = folds ? (reach - r) / span : (r - hole) / span;
                    float nib = 0.2f + 0.72f * run;
                    if (deep > nib || deep < nib - 0.85f) return 0;
                    if (off < 0.9f) return deep > nib - 0.1f ? 1.5f : 0.9f;
                    float vane = Math.Min(5.5f, (nib - deep) * span * 0.5f);
                    return off < vane ? Wrap(r + off * (folds ? 1.5f : -1.5f), 7) < 1.7f ? 0.45f : -0.8f : 0;
                }
                case ApostleGrain.Lamp:
                case ApostleGrain.Point:
                {
                    // along and aside are turned with the shape's way; a circle's is 0, so the roof stands upright.
                    if (grain == ApostleGrain.Lamp)
                    {
                        // A stone lamp's shadow under it: a knob, a roof with its eaves turned up, the fire's box, a post, a foot.
                        float up = aside + 2, side = Math.Abs(along);
                        bool In(float u, float s) => u < 22 && u >= 17 && s < 2.2f || u < 17 && u >= 7 && s < 4.5f + (17 - u) * (17 - u) * 0.1f
                            || u < 7 && u >= -3 && s < 7 || u < -3 && u >= -14 && s < 3.6f || u < -14 && u >= -19 && s < 9;
                        if (In(up, side)) return up < 5 && up > -1 && side < 3.4f ? 1.5f : -1.6f;
                        if (In(up - 1.2f, side) || In(up + 1.2f, side) || In(up, side - 1.2f)) return 1.2f;
                    }
                    int many = reach > 40 ? 8 : 5;
                    float one = Wrap(round * many + 0.25f, 1), off = Math.Abs(one - 0.5f) * 2 * (float)Math.PI * r / many;
                    // Feathers' shadows drawing in from the line to the middle.
                    float near = reach * (0.62f - 0.44f * progress), tail = near + reach * 0.36f;
                    if (r < near || r > Math.Min(tail, reach - 4)) return 0;
                    if (off < 0.8f) return 0.9f;
                    return off < Math.Min(reach * 0.09f, (r - near) * 0.5f) ? -1 : 0;
                }
                case ApostleGrain.Rays:
                {
                    // The lamp itself, its roof and its flame, are left bare. A ray is never thinner than the mark's own
                    // points (a far-reaching cone is drawn coarsely), and dies away with the distance.
                    if (r < 22) return -2;
                    const float rays = 5;
                    float off = Math.Abs(Wrap(way * rays, 1) - 0.5f) * r / rays;
                    return off < 0.9f * scale + 0.006f * r ? Math.Max(0.18f, 0.6f - r * 0.0022f) : 0;
                }
            }
            return 0;
        }

        // The edge of a shape alone for over the blow that lands on it: a pale line between two dark ones, thinner than a
        // warning's.
        public static void Outline(HazardField field, Rgba color, byte[] buffer)
        {
            int w = field.Width, h = field.Height;
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int depth = field.Depth[y * w + x], at = row + x * 4;
                    buffer[at + 3] = 0;
                    if (depth == 1) (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = (color.R, color.G, color.B, 255);
                    else if (depth == 2 || depth == 3) (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = (14, 8, 28, 230);
                }
            }
        }

        // Ground a feather spares from the light: a closed line, pale between two dark ones, and in it the dark of the feather
        // with its barbs. inside tells how far in from the line a pixel lies, in pixels. The line stands whole from the first;
        // within it the barbs light up from the feather outward as the warning fills (fill and front as the shared marks have
        // them), and what is not filled yet is the same shade with its barbs unlit, so it never looks cut off from the rest.
        public static void Spared(byte[] buffer, int at, float inside, float along, float aside, float progress, byte fill, int front)
        {
            int filled = (int)(progress * 255);
            bool full = progress > 0 && fill <= filled, head = full && progress < 1 && fill > filled - front;
            bool barb = Math.Abs(aside) < 0.9f || Wrap(along - Math.Abs(aside) * 1.5f, 7) < 1.5f;
            if (inside < 1) (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = (10, 22, 26, 255);
            else if (inside < 2.2f) (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = (150, 255, 196, 255);
            else if (inside < 3.4f) (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = (10, 22, 26, 255);
            else if (head) (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = (124, 226, 176, 220);
            else if (full) (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = barb ? ((byte)92, (byte)196, (byte)156, (byte)205) : ((byte)16, (byte)58, (byte)58, (byte)180);
            else (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = barb ? ((byte)34, (byte)78, (byte)78, (byte)176) : ((byte)12, (byte)34, (byte)44, (byte)168);
        }

        // A feather spent where it was thrown: its shaft whole from end to end, the barbs broken off shorter and shorter toward
        // the point, lying along +x.
        public static PixelImage SpentQuill(int length, int width)
        {
            length = Math.Max(24, length);
            width = Math.Max(7, width | 1);
            var image = new PixelImage(length, width);
            int mid = width / 2;
            for (int x = 0; x < length; x++)
            {
                float u = (x + 0.5f) / length;
                for (int y = 0; y < width; y++)
                {
                    int v = y - mid, far = Math.Abs(v);
                    if (v == 0) { image[x, y] = u > 0.9f ? Rgba.White : Lilac; continue; }
                    int slant = x + far * 2, barb = slant / 5;
                    float grows = u < 0.06f ? 0 : (1 - u) * (0.55f + 0.45f * PixelNoise.Value(barb, v > 0 ? 1 : 0, 97)) * 1.1f * mid;
                    if (far == 1 && u < 0.5f) { image[x, y] = BlackVane[3]; continue; }
                    if (far > grows || slant % 5 > 2) continue;
                    image[x, y] = far > grows - 1.5f ? Violet : slant % 5 == 0 ? BlackVane[2] : BlackVane[1];
                }
            }
            return image;
        }

        // One wing laid on the floor as a shadow: the arm along its top, seven long feathers hanging from it, spread to the
        // right. Mirrored by the one who draws it.
        public const int WingShadeWidth = 92, WingShadeHeight = 56;
        public static PixelImage WingShade()
        {
            var image = new PixelImage(WingShadeWidth, WingShadeHeight);
            Rgba dark = new Rgba(14, 6, 30, 200), barb = new Rgba(44, 24, 78, 210), edge = new Rgba(150, 118, 232, 220);
            var on = new byte[WingShadeWidth, WingShadeHeight];
            void Feather(float x0, float y0, float x1, float y1, float half)
            {
                float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
                dx /= length;
                dy /= length;
                for (int y = 0; y < WingShadeHeight; y++)
                    for (int x = 0; x < WingShadeWidth; x++)
                    {
                        float along = (x - x0) * dx + (y - y0) * dy, off = Math.Abs((x - x0) * -dy + (y - y0) * dx), u = along / length;
                        if (u < 0 || u > 1 || off > half * Math.Pow(Math.Sin(Math.PI * (0.15 + 0.82 * u)), 0.5)) continue;
                        on[x, y] = (byte)(off < 0.7f || ((int)(along + off * 1.5f)) % 7 == 0 ? 2 : 1);
                    }
            }
            for (int i = 0; i < 7; i++)
            {
                float u = i / 6f, rootX = 8 + 44 * u, rootY = 16 - 8 * (float)Math.Sin(u * 2.2f);
                Feather(rootX, rootY, rootX + 6 + 32 * u * u, 50 - 30 * u * u, 4.6f);
            }
            Feather(2, 20, 54, 5, 5);
            Feather(40, 7, 90, 12, 4.4f);
            for (int y = 0; y < WingShadeHeight; y++)
                for (int x = 0; x < WingShadeWidth; x++)
                {
                    if (on[x, y] == 0) continue;
                    bool rim = x == 0 || y == 0 || x == WingShadeWidth - 1 || y == WingShadeHeight - 1 || on[x - 1, y] == 0 || on[x + 1, y] == 0 || on[x, y - 1] == 0 || on[x, y + 1] == 0;
                    image[x, y] = rim ? edge : on[x, y] == 2 ? barb : dark;
                }
            return image;
        }

        // A flame over a lamp that is to be put out, in a dark line of its own. grown from 0 (a spark) to FlameSteps.
        public const int FlameSteps = 5;
        public static PixelImage LampFlame(int grown, int beat)
        {
            const int w = 17, h = 21;
            var image = new PixelImage(w, h);
            float tall = 4 + 2.4f * grown, wide = 1.1f + 0.62f * grown;
            bool In(int x, int y, float more)
            {
                float up = h - 3 - y, u = (up + more) / (tall + 2 * more);
                if (u < 0 || u > 1) return false;
                float sway = (beat == 0 ? 0.5f : -0.5f) * u * 1.6f;
                return Math.Abs(x - w / 2 - sway) <= (wide + more) * Math.Pow(Math.Sin(Math.PI * Math.Min(1, 0.3 + 0.7 * u)), 1.2) + 0.2;
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (In(x, y, -1.6f)) image[x, y] = Rgba.White;
                    else if (In(x, y, 0)) image[x, y] = new Rgba(255, 208, 112);
                    else if (In(x, y, 1.6f)) image[x, y] = new Rgba(24, 12, 30);
                }
            return image;
        }

        // Over a lamp that is to be put out: as many sparks in a row as its turn, each in a dark line of its own.
        public static PixelImage LampTurn(int turn)
        {
            const int step = 6, h = 7;
            var image = new PixelImage(step * turn + 1, h);
            for (int i = 0; i < turn; i++)
                for (int x = -3; x <= 3; x++)
                    for (int y = -3; y <= 3; y++)
                    {
                        int off = Math.Abs(x) + Math.Abs(y);
                        if (off > 3) continue;
                        int px = 3 + step * i + x, py = 3 + y;
                        if (off == 3 && image[px, py].A > 0) continue;
                        image[px, py] = off == 0 ? Rgba.White : off < 3 ? new Rgba(255, 208, 112) : new Rgba(24, 12, 30);
                    }
            return image;
        }

        // Light pressed out from under a lamp's roof: a low tongue running to the right, thinner toward its end.
        public static PixelImage LampLeak()
        {
            const int w = 22, h = 7;
            var image = new PixelImage(w, h);
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    float half = 2.6f * (1 - x / (float)w), off = Math.Abs(y - h / 2);
                    if (off > half) continue;
                    image[x, y] = off < half - 1.4f ? Rgba.White : x > w / 2 && (x + y) % 3 == 0 ? Rgba.Clear : new Rgba(255, 208, 112);
                }
            return image;
        }

        // A black feather on its point with a pale line round it, over the lamp it marks.
        public static PixelImage LampFeather()
        {
            var feather = Plume(21, false);
            int w = feather.Height + 4, h = feather.Width + 4;
            var image = new PixelImage(w, h);
            bool On(int x, int y) => x >= 0 && y >= 0 && x < feather.Width && y < feather.Height && feather[x, y].A > 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int fx = y - 2, fy = x - 2;
                    if (On(fx, fy)) image[x, y] = feather[fx, fy];
                    else if (On(fx - 1, fy) || On(fx + 1, fy) || On(fx, fy - 1) || On(fx, fy + 1)) image[x, y] = new Rgba(232, 214, 255);
                    else if (On(fx - 2, fy) || On(fx + 2, fy) || On(fx, fy - 2) || On(fx, fy + 2)) image[x, y] = new Rgba(20, 10, 40, 220);
                }
            return image;
        }

        // A point of light for each slash still to come.
        public static PixelImage SlashPoint()
        {
            var image = new PixelImage(9, 9);
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 9; x++)
                {
                    int far = Math.Abs(x - 4) + Math.Abs(y - 4);
                    if (far <= 1) image[x, y] = Rgba.White;
                    else if (far == 2) image[x, y] = Lilac;
                    else if (far <= 4) image[x, y] = new Rgba(24, 12, 44, 235);
                }
            return image;
        }

        // At the edge of the screen: what is about to come from out of sight lies this way. Violet, so that it is not the gold
        // one that points to the burning lamp.
        public static PixelImage EdgePointer(int turn)
        {
            double angle = turn * 2 * Math.PI / PointerTurns;
            float ux = (float)Math.Cos(angle), uy = -(float)Math.Sin(angle);
            const int size = 27, m = size / 2;
            var image = new PixelImage(size, size);
            // Three nibs one behind another.
            int At(int x, int y)
            {
                float along = (x - m) * ux + (y - m) * uy, side = Math.Abs((x - m) * -uy + (y - m) * ux);
                for (int i = 0; i < 2; i++)
                {
                    float back = 9 - i * 8 - along;
                    if (back >= side * 1.05f && back <= side * 0.45f + 6.5f && side <= 7.5f - i * 1.5f) return i + 1;
                }
                return 0;
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int here = At(x, y);
                    if (here != 0) image[x, y] = here == 1 ? Rgba.White.Mix(Lilac, 0.25f) : new Rgba(178, 138, 250);
                    else if (At(x - 1, y) + At(x + 1, y) + At(x, y - 1) + At(x, y + 1) + At(x - 1, y - 1) + At(x + 1, y + 1) + At(x + 1, y - 1) + At(x - 1, y + 1) > 0) image[x, y] = new Rgba(18, 8, 36);
                }
            return image;
        }

        // A lamp's shadow on the white floor told by a pair: the long feathered dark from its foot, with a line round it.
        public const int PairShadeLength = 64, PairShadeTall = 15;
        public static PixelImage PairShade()
        {
            var image = new PixelImage(PairShadeLength, PairShadeTall);
            float m = PairShadeTall / 2;
            for (int y = 0; y < PairShadeTall; y++)
                for (int x = 0; x < PairShadeLength; x++)
                {
                    float u = (x + 0.5f) / PairShadeLength, wide = m * (float)Math.Pow(Math.Sin(Math.PI * (0.1 + 0.87 * u)), 0.5), off = Math.Abs(y - m);
                    if (off > wide) continue;
                    image[x, y] = off > wide - 1.2f ? new Rgba(70, 52, 120) : off < 0.6f || Wrap(x + off * 1.5f, 6) < 1.3f ? new Rgba(88, 76, 132, 220) : new Rgba(26, 18, 48, 215);
                }
            return image;
        }

        // A line of ink under a halo, where the white room would swallow it: an open bow, heavier in its middle.
        public static PixelImage InkBow()
        {
            const int w = 21, h = 6;
            var image = new PixelImage(w, h);
            for (int x = 0; x < w; x++)
            {
                float u = (x - w / 2) / (w / 2f), y = 3.6f * (1 - u * u);
                int top = (int)Math.Round(y);
                image[x, Math.Min(h - 1, top)] = new Rgba(30, 18, 52);
                if (Math.Abs(u) < 0.6f && top > 0) image[x, top - 1] = new Rgba(30, 18, 52, 200);
            }
            return image;
        }
    }
}
