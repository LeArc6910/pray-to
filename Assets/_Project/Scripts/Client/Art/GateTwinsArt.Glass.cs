using System;

namespace Game.Client
{
    // The hall of the pair of the gate as a mirror (Docs/BossPersonality.md): the half that is frozen and the half that
    // has burnt, the seam of broken glass between them, and what each leaves where it treads: Frost a rimed streak and
    // its white breath, Ember a sooty foot with coals in it, and cinders that go on burning where they fell.
    static partial class GateTwinsArt
    {
        // ---- The two halves of the floor ----

        public const int HallPiecePx = 64;

        static float Smooth(float x, float y, int salt)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float u = x - ix, v = y - iy;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            float a = PixelNoise.Value(ix, iy, salt), b = PixelNoise.Value(ix + 1, iy, salt), c = PixelNoise.Value(ix, iy + 1, salt), d = PixelNoise.Value(ix + 1, iy + 1, salt);
            return (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v;
        }

        // A piece of the floor's halves, laid over the hall's own stone. column and row count pieces from the middle tile,
        // so the pieces join; under says which of its tiles (left to right, then upwards) are floor at all.
        // seam is the column of pixels where fire takes over from ice.
        public static PixelImage HallPiece(int column, int row, uint under, int seam)
        {
            const int S = HallPiecePx, tile = TileArt.Size, across = S / TileArt.Size;
            var image = new PixelImage(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int up = S - 1 - y;
                    if ((under >> (up / tile * across + x / tile) & 1) == 0) continue;
                    float wx = column * S + x, wy = row * S + up;
                    var c = wx >= seam ? Burnt(wx, wy) : Frozen(wx, wy);
                    if (c.A > 0) image[x, y] = c;
                }
            return image;
        }

        // Plates of ice with straight cracks between, each a little lighter or darker than the next.
        static Rgba Frozen(float wx, float wy)
        {
            const float cell = 27;
            int cx = (int)Math.Floor(wx / cell), cy = (int)Math.Floor(wy / cell);
            float first = 1e9f, second = 1e9f, own = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    float px = (cx + i + 0.15f + 0.7f * PixelNoise.Value(cx + i, cy + j, 941)) * cell, py = (cy + j + 0.15f + 0.7f * PixelNoise.Value(cx + i, cy + j, 943)) * cell;
                    float d = (float)Math.Sqrt((px - wx) * (px - wx) + (py - wy) * (py - wy));
                    if (d < first)
                    {
                        second = first;
                        first = d;
                        own = PixelNoise.Value(cx + i, cy + j, 947);
                    }
                    else if (d < second) second = d;
                }
            float edge = second - first;
            if (edge < 1.1f) return own > 0.3f ? new Rgba(188, 226, 248, 120) : new Rgba(28, 60, 112, 110);
            if (edge < 2.2f && own > 0.55f) return new Rgba(226, 246, 255, 60);
            float gloss = (wx + wy) % 46;
            if (gloss < 0) gloss += 46;
            if (own > 0.6f && gloss < 3) return new Rgba(206, 236, 252, 64);
            return own < 0.35f ? new Rgba(40, 84, 146, 74) : own < 0.7f ? new Rgba(72, 128, 188, 70) : new Rgba(112, 168, 216, 74);
        }

        // Soot in drifts with veins of dying coal winding through.
        static Rgba Burnt(float wx, float wy)
        {
            float bend = 9 * Smooth(wx / 23, wy / 23, 951);
            float vein = Math.Abs(Smooth((wx + bend) / 31, (wy - bend) / 31, 953) - 0.5f), drift = Smooth(wx / 14, wy / 11, 957);
            float grit = PixelNoise.Value((int)Math.Floor(wx / 2), (int)Math.Floor(wy / 2), 959);
            float alight = Smooth(wx / 40, wy / 40, 961);
            if (vein < 0.012f && alight > 0.45f) return grit > 0.55f ? new Rgba(236, 118, 40, 190) : new Rgba(178, 62, 24, 180);
            if (vein < 0.035f) return new Rgba(24, 8, 10, 150);
            if (grit > 0.965f) return new Rgba(150, 128, 120, 120);
            if (drift + 0.25f * grit > 0.72f) return new Rgba(30, 14, 16, 128);
            return drift < 0.35f ? new Rgba(98, 42, 24, 62) : new Rgba(64, 26, 20, 84);
        }

        // ---- The seam ----

        public const int SeamWidth = 14, SeamKinds = 4, SeamLights = 3;

        // One tile of the broken edge of the mirror, its middle column on the seam. light: 0 asleep, up to alight while
        // something is thrown back across it.
        public static PixelImage Seam(int kind, int light)
        {
            const int S = TileArt.Size;
            var image = new PixelImage(SeamWidth, S);
            float Path(int y) => SeamWidth / 2f + (y < 4 ? y : y < 9 ? 8 - y : y - 13) * (0.35f + 0.25f * (kind % 2)) * (kind < 2 ? 1 : -1);
            for (int y = 0; y < S; y++)
            {
                int mid = (int)Path(y);
                image[mid, y] = light == 0 ? new Rgba(196, 214, 232, 220) : light == 1 ? new Rgba(232, 242, 255) : Rgba.White;
                image[mid - 1, y] = Plain(false).WithAlpha(light == 0 ? 130 : 215);
                image[mid + 1, y] = Plain(true).WithAlpha(light == 0 ? 130 : 215);
                image[mid - 2, y] = Deep(false).WithAlpha(110 + 40 * light);
                image[mid + 2, y] = Deep(true).WithAlpha(110 + 40 * light);
                if (light == 0) continue;
                int glow = light + (PixelNoise.Value(y / 2, kind, 971) > 0.5f ? 1 : 0);
                for (int k = 3; k < 3 + glow; k++)
                {
                    if (mid - k >= 0) image[mid - k, y] = Plain(false).WithAlpha(130 - 25 * (k - 3));
                    if (mid + k < SeamWidth) image[mid + k, y] = Plain(true).WithAlpha(130 - 25 * (k - 3));
                }
            }
            // A splinter lying off it to one side and the other.
            int sy = 3 + kind * 3, side = kind % 2 == 0 ? -1 : 1, sx = SeamWidth / 2 + side * 5;
            for (int k = 0; k < 3; k++)
                if (sy + k < S) image[sx - (k == 1 ? side : 0), sy + k] = k == 0 ? Rgba.White : side < 0 ? Bright(false) : Bright(true);
            return image;
        }

        // ---- The likeness in the glass ----

        // One of them as the glass throws it: its own shape in the one light of the colour it is thrown in, a scratch of
        // the glass across it every few rows.
        public static PixelImage Likeness(PixelImage of, bool ember)
        {
            var image = new PixelImage(of.Width, of.Height);
            for (int y = 0; y < of.Height; y++)
                for (int x = 0; x < of.Width; x++)
                {
                    var c = of[x, y];
                    if (c.A < 40) continue;
                    float light = (c.R * 0.35f + c.G * 0.45f + c.B * 0.2f) / 255f;
                    var tone = light < 0.18f ? Deep(ember).Mix(new Rgba(10, 8, 20), 0.35f) : light < 0.38f ? Deep(ember) : light < 0.62f ? Plain(ember) : light < 0.84f ? Bright(ember) : Rgba.White;
                    int scratch = (x + 2 * y) % 34;
                    if (scratch < 2) tone = tone.Mix(Rgba.White, 0.55f);
                    image[x, y] = tone;
                }
            return image.Outlined(Bright(ember));
        }

        // ---- What a tread leaves ----

        public const int TreadWidth = 26, TreadHeight = 16, TreadSteps = 5;

        // Ember's foot come down: soot flung round the sole, the coals in it going out step by step.
        public static PixelImage SootStep(int step, int variant)
        {
            var image = new PixelImage(TreadWidth, TreadHeight);
            float cool = step / (float)(TreadSteps - 1);
            for (int y = 0; y < TreadHeight; y++)
                for (int x = 0; x < TreadWidth; x++)
                {
                    float dx = (x + 0.5f - TreadWidth / 2f) / 12f, dy = (y + 0.5f - TreadHeight / 2f) / 7f, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    float ray = 0.72f + 0.34f * PixelNoise.Value((int)((Math.Atan2(dy, dx) + Math.PI) * 3), variant, 977);
                    if (d > ray) continue;
                    float grit = PixelNoise.Value(x / 2, y / 2, 979 + variant);
                    bool sole = Math.Abs(dy) < 0.36f && Math.Abs(dx) < 0.55f && Math.Abs(dx - 0.18f) > 0.07f;
                    if (sole) image[x, y] = grit > cool + 0.15f ? Plain(true).Mix(Bright(true), grit * (1 - cool)) : new Rgba(60, 20, 16, 220);
                    else if (grit > 0.25f) image[x, y] = new Rgba(20, 8, 10, d > ray * 0.8f ? 120 : 190);
                }
            return image;
        }

        // Where one of Frost's slides stopped: a rimed streak with needles off its end, melting back.
        public static PixelImage RimeStep(int step, int variant)
        {
            var image = new PixelImage(TreadWidth, TreadHeight);
            float gone = step / (float)(TreadSteps - 1);
            for (int k = -2; k <= 2; k++)
            {
                float reach = (11 - Math.Abs(k) * 2.4f) * (1 - 0.6f * gone);
                for (int i = (int)-reach; i <= (int)reach; i++)
                {
                    int x = TreadWidth / 2 + i, y = TreadHeight / 2 + k * 2 + (int)(i * k * 0.09f);
                    if (!image.Inside(x, y) || PixelNoise.Value(x, y, 983 + variant) < gone * 0.7f) continue;
                    image[x, y] = Math.Abs(k) == 0 ? Rgba.White.WithAlpha(230) : i > reach * 0.4f ? Bright(false).WithAlpha(220) : Plain(false).WithAlpha(170);
                }
            }
            return image;
        }

        public const int BreathSize = 26, BreathSteps = 8;

        // The cloud it breathes out as it stops: round lumps, opening and thinning from the middle.
        public static PixelImage Breath(int step, int variant)
        {
            var image = new PixelImage(BreathSize, BreathSize);
            float t = step / (float)(BreathSteps - 1);
            for (int i = 0; i < 5; i++)
            {
                double a = i * 1.257 + variant;
                float far = 2 + 7 * t, cx = BreathSize / 2f + (float)Math.Cos(a) * far, cy = BreathSize / 2f + (float)Math.Sin(a) * far * 0.6f - 3 * t, r = 3 + 3.2f * (float)Math.Sin(Math.PI * Math.Min(1, t + 0.25f)) + i % 2;
                for (int y = (int)(cy - r); y <= (int)(cy + r) + 1; y++)
                    for (int x = (int)(cx - r); x <= (int)(cx + r) + 1; x++)
                    {
                        if (!image.Inside(x, y)) continue;
                        float d = (float)Math.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy)) / Math.Max(0.5f, r);
                        if (d > 1 || PixelNoise.Value(x / 2, y / 2, 991 + variant) < t * 0.95f - 0.1f) continue;
                        image[x, y] = (d < 0.55f && y < cy ? Rgba.White : new Rgba(196, 226, 244)).WithAlpha((int)(215 * (1 - 0.6f * t)));
                    }
            }
            return image;
        }

        public const int CinderSize = 20, CinderFrames = 4, CinderHeats = 3;

        // A cinder still burning where it fell: a heap of coals under a small flame. heat 2 fresh, 0 nearly out.
        public static PixelImage Cinder(int variant, int heat, int frame)
        {
            var image = new PixelImage(CinderSize, CinderSize);
            for (int y = 11; y < CinderSize - 1; y++)
                for (int x = 2; x < CinderSize - 2; x++)
                {
                    float dx = (x + 0.5f - CinderSize / 2f) / 7.5f, dy = (y + 0.5f - 15) / 3.8f;
                    if (dx * dx + dy * dy > 0.75f + 0.35f * PixelNoise.Value(x / 2, y / 2, 993 + variant)) continue;
                    float glow = PixelNoise.Value(x / 2, y / 2, 997 + variant + frame / 2) + 0.18f * heat;
                    image[x, y] = glow > 0.95f ? Bright(true) : glow > 0.62f ? Plain(true) : glow > 0.4f ? Deep(true) : new Rgba(38, 16, 18);
                }
            float tall = heat == 0 ? 2 : 4 + 3.5f * heat;
            for (int tongue = -1; tongue <= 1; tongue++)
            {
                float high = tall * (tongue == 0 ? 1 : 0.6f) * (0.8f + 0.35f * PixelNoise.Value(frame, tongue + 3, 1009 + variant));
                for (int k = 0; k < (int)high; k++)
                {
                    float u = k / high;
                    int mid = CinderSize / 2 + tongue * 4 + Round((float)Math.Sin(frame * 1.6 + k * 0.7 + tongue) * 1.4f * u), half = u < 0.45f ? 1 : 0;
                    for (int x = mid - half; x <= mid + half; x++)
                        if (image.Inside(x, 14 - k)) image[x, 14 - k] = u < 0.35f && x == mid ? Rgba.White.Mix(Bright(true), 0.4f) : u < 0.65f ? Bright(true) : Plain(true);
                }
            }
            return image.Outlined(new Rgba(26, 8, 12));
        }
    }
}
