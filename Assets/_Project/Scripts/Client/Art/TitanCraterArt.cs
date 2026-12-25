using System;

namespace Game.Client
{
    // Where the lava titan's last finisher is fought (WorldView.LavaTitan.Ultimates.cs, Docs/Bosses.md 화산 폭발): inside
    // the crater itself, an island of cold ash in a crimson lake, the burnt wall of the crater round it and over that a
    // sky full of ash. Lava comes up over the island (Flood) and at the last all of it sets black (Set). Asked for by the
    // pixel from the middle of the hall, y down.
    static class TitanCraterArt
    {
        public const int Across = 5, IslandAcross = 3, Floods = 5, Sets = 4;
        // Tiles from the middle to the island's edge.
        public const float Rim = 8.5f;
        const int Size = UltimateArt.ChunkSize, Outer = 277, Lake = 204;

        static readonly Rgba[] AshTones = { new Rgba(45, 45, 52), new Rgba(53, 53, 60), new Rgba(61, 61, 68), new Rgba(72, 71, 78) };
        static readonly Rgba AshPale = new Rgba(98, 96, 102), AshPit = new Rgba(32, 31, 38);
        static readonly Rgba CrustDark = new Rgba(30, 15, 20), CrustMain = new Rgba(48, 20, 24);
        static readonly Rgba LakeDeep = new Rgba(118, 20, 20), LakeMain = new Rgba(178, 34, 22), LakeHot = new Rgba(232, 76, 30), LakeTip = new Rgba(255, 150, 60);
        static readonly Rgba[] WallTones = { new Rgba(22, 13, 19), new Rgba(34, 18, 24), new Rgba(48, 24, 28), new Rgba(66, 32, 32) };
        static readonly Rgba[] Sky = { new Rgba(34, 29, 40), new Rgba(42, 36, 48), new Rgba(52, 45, 56), new Rgba(64, 55, 64) };
        public static readonly Rgba Beyond = new Rgba(38, 32, 44);

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);
        static float Far(float x, float y) => MathF.Sqrt(x * x + y * y);
        static float Inside(int x, int y) => Rim * 16 + 6 + 6 * (Smooth(x / 8f, y / 8f, 651) - 0.5f) - Far(x, y);

        public static PixelImage Floor(int cx, int cy, bool only = false)
        {
            var image = new PixelImage(Size, Size);
            int left = (int)((cx - Across / 2f) * Size), up = (int)((cy - Across / 2f) * Size);
            for (int py = 0; py < Size; py++)
                for (int px = 0; px < Size; px++)
                {
                    int x = left + px, y = up + py;
                    if (only && Far(x, y) < Outer) continue;
                    image[px, py] = At(x, y);
                }
            return image;
        }

        static Rgba At(int x, int y)
        {
            float inside = Inside(x, y);
            if (inside > 0) return inside < 1.4f ? AshPale.Scale(0.8f) : inside < 3 ? AshPit : Ash(x, y, inside);
            if (y > 0 && inside > -12)
                for (int k = 1; k <= 8; k++) if (Inside(x, y - k) > 0) return Face(x, k);
            float far = Far(x, y), around = MathF.Atan2(y, x);
            float wall = Lake + 20 * (Smooth(around * 5 + 40, 1, 652) - 0.5f) + 9 * (Smooth(around * 19 + 80, 2, 653) - 0.5f);
            if (far < wall) return LakeAt(x, y, wall - far);
            float high = 44 + 26 * (Smooth(around * 7 + 50, 3, 654) - 0.5f) + 12 * (Smooth(around * 23 + 90, 4, 655) - 0.5f), up = (far - wall) / high;
            return up < 1 ? WallAt(around, far, up) : SkyAt(x, y, far - wall - high);
        }

        // Drifts of ash, rippled by the wind.
        public static Rgba Ash(int x, int y, float inside)
        {
            float drift = 0.7f * Smooth(x / 34f + 9, y / 21f + 9, 656) + 0.3f * Smooth(x / 11f, y / 8f, 657);
            float ripple = MathF.Sin(y * 0.62f + 9 * Smooth(x / 19f, y / 27f, 658) + x * 0.07f);
            int tone = Math.Clamp((int)(drift * 3.6f - 0.2f + (ripple > 0.82f ? 1 : 0)), 0, 3);
            uint grain = PixelNoise.Hash(x, y, 659) % 211;
            return grain == 0 ? AshPale : grain < 3 ? AshPit : AshTones[tone];
        }

        // The low black bank of the island.
        public static Rgba Face(int x, int k) => k <= 5 ? CrustDark.Scale(Smooth(x / 3f, k / 5f, 660) > 0.6f ? 1.35f : 1) : k <= 7 ? CrustMain : LakeHot;

        static Rgba LakeAt(int x, int y, float shore)
        {
            float raft = 0.6f * Smooth(x / 15f, y / 11f, 661) + 0.4f * Smooth(x / 6f, y / 4.6f, 662);
            if (raft > 0.55f) return raft < 0.575f ? LakeDeep : raft > 0.7f ? CrustMain : CrustDark;
            float heat = 0.5f * Smooth(x / 8f, y / 6f, 663) + 0.5f * Smooth(x / 3.4f, y / 3f, 664) + (shore < 5 ? 0.16f : 0);
            return heat > 0.78f ? LakeTip : heat > 0.62f ? LakeHot : heat > 0.4f ? LakeMain : LakeDeep;
        }

        // Ribs of burnt rock, reddened at the foot, their broken tops pale with ash.
        static Rgba WallAt(float around, float far, float up)
        {
            float rib = 0.65f * Smooth(around * 27 + 100, far / 30f, 665) + 0.35f * Smooth(around * 61 + 200, far / 13f, 666);
            int tone = Math.Clamp((int)(rib * 5 - 0.6f), 0, 3);
            if (up > 0.93f) return rib > 0.4f ? AshPale : AshTones[3];
            var colour = WallTones[tone];
            return up < 0.3f ? colour.Mix(LakeMain, (rib > 0.5f ? 0.6f : 0.3f) * (1 - up / 0.3f)) : up > 0.8f && tone > 1 ? AshTones[2] : colour;
        }

        static Rgba SkyAt(int x, int y, float over)
        {
            if (PixelNoise.Hash(x / 2, y / 2, 667) % 503 == 0) return LakeHot;
            float cloud = 0.65f * Smooth(x / 38f, y / 17f, 668) + 0.35f * Smooth(x / 13f, y / 7f, 669);
            var colour = Sky[Math.Clamp((int)(cloud * 5.2f - 0.6f), 0, 3)];
            colour = over < 12 ? colour.Mix(LakeDeep, 0.3f * (1 - over / 12)) : colour;
            return colour.Mix(Beyond, Math.Clamp((Far(x, y) - 270) / 45, 0, 1));
        }

        // Lava over the island: up out of its low places (1), a pool between the drifts, and all of it (Floods).
        public static PixelImage Flood(int cx, int cy, int height)
        {
            float cover = new[] { 0, 0.34f, 0.43f, 0.51f, 0.6f, 2 }[height];
            return Over(cx, cy, (x, y, inside) =>
            {
                float low = 0.62f * Smooth(x / 21f, y / 16f, 671) + 0.38f * Smooth(x / 8f, y / 6.4f, 672);
                if (low > cover) return default;
                if (low > cover - 0.018f) return LakeDeep;
                float heat = 0.55f * Smooth(x / 11f, y / 8f, 673) + 0.45f * Smooth(x / 4.4f, y / 3.6f, 674) + (height == Floods ? 0.1f : 0);
                return heat > 0.78f ? new Rgba(255, 232, 140) : heat > 0.63f ? new Rgba(255, 184, 70) : heat > 0.42f ? new Rgba(244, 112, 34) : new Rgba(208, 62, 24);
            });
        }

        // Black crust over it, out from the middle, its front still red; at Sets all of it.
        public static PixelImage Set(int cx, int cy, int far)
        {
            float reach = new[] { 0, 0.36f, 0.68f, 0.95f, 9 }[far];
            return Over(cx, cy, (x, y, inside) =>
            {
                float at = Far(x, y) / (Rim * 16) + 0.34f * (Smooth(x / 13f, y / 11f, 675) - 0.5f);
                if (at > reach) return default;
                if (at > reach - 0.05f) return at > reach - 0.02f ? LakeHot : LakeDeep;
                float seam = MathF.Abs(Smooth(x / 15f, y / 12f, 676) - 0.5f) + 0.5f * MathF.Abs(Smooth(x / 7f, y / 6f, 677) - 0.5f);
                if (seam < 0.022f) return LakeDeep;
                float fold = MathF.Sin(y * 0.7f + 11 * Smooth(x / 14f, y / 14f, 678));
                return fold > 0.8f ? new Rgba(60, 55, 62) : fold < -0.6f ? new Rgba(19, 17, 22) : new Rgba(31, 28, 34);
            });
        }

        static PixelImage Over(int cx, int cy, Func<int, int, float, Rgba> colour)
        {
            var image = new PixelImage(Size, Size);
            int left = (int)((cx - IslandAcross / 2f) * Size), up = (int)((cy - IslandAcross / 2f) * Size);
            for (int py = 0; py < Size; py++)
                for (int px = 0; px < Size; px++)
                {
                    float inside = Inside(left + px, up + py);
                    if (inside > 0) image[px, py] = colour(left + px, up + py, inside);
                }
            return image;
        }

        // ---- what falls out of the sky and what swells up out of the floor ----

        public const int GobFrames = 3, SwellFrames = 6;

        // A lump of molten rock coming down, its fire streaming up behind it. big: one that leaves a crust.
        public static PixelImage Gob(bool big, int frame)
        {
            int w = big ? 44 : 20, h = big ? 74 : 40;
            float r = big ? 13.5f : 5.6f, cx = w / 2f, cy = h - r - 3;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = MathF.Sqrt(dx * dx + dy * dy) / r;
                    float up = -dy / (cy - 2), sway = 0.18f * MathF.Sin(up * 7 + frame * 2.1f) * r * up;
                    float tail = up <= 0 ? 9 : MathF.Abs(dx - sway) / (r * (1.12f - up) * (0.8f + 0.45f * Smooth(x / 3f, y / 5f + frame * 5, 681)));
                    if (d < 1)
                    {
                        float crust = Smooth(x / (big ? 5f : 3f) + frame * 0.35f, y / (big ? 5f : 3f), 682);
                        image[x, y] = d > 0.86f && dy > 0 ? CrustDark : crust > 0.62f ? CrustMain : dx + dy < -0.5f * r ? new Rgba(255, 236, 150) : crust > 0.5f ? LakeHot : new Rgba(255, 168, 56);
                    }
                    else if (tail < 1) image[x, y] = tail < 0.34f && up < 0.5f ? new Rgba(255, 224, 128) : tail < 0.66f && up < 0.78f ? new Rgba(250, 134, 40) : new Rgba(190, 48, 24, 220);
                }
            return image;
        }

        // The floor swelling up before it bursts: a blister of hot rock, wider and brighter.
        public static PixelImage Swell(int frame)
        {
            const int W = 60, H = 40;
            var image = new PixelImage(W, H);
            float u = (frame + 1f) / SwellFrames, a = 9 + 17 * u, b = 5 + 8 * u, high = 3 + 11 * u, cx = W / 2f, cy = H - 16;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - cx) / a, dy = (y + 0.5f - cy) / b, dome = (y + 0.5f - cy) / (b + high);
                    bool on = dx * dx + dy * dy < 1 || y < cy && dx * dx + dome * dome < 1;
                    if (!on) continue;
                    float seam = MathF.Abs(Smooth(x / 6f, y / 5f, 683) - 0.5f), edge = 1 - (y < cy ? dx * dx + dome * dome : dx * dx + dy * dy);
                    var rock = edge < 0.14f ? new Rgba(26, 15, 19) : dome < -0.45f ? new Rgba(92, 58, 48) : new Rgba(58, 34, 34);
                    image[x, y] = seam < 0.03f + 0.11f * u ? seam < 0.05f * u ? new Rgba(255, 226, 128) : new Rgba(246, 116, 36) : rock.Mix(LakeHot, 0.45f * u * u);
                }
            return image;
        }

        // ---- its name ----

        static readonly Rgba Iron = new Rgba(20, 16, 22), Mould = new Rgba(64, 58, 66), Pale = new Rgba(212, 206, 206);
        static readonly Rgba White = new Rgba(255, 246, 196), Yellow = new Rgba(255, 198, 76), Orange = new Rgba(248, 108, 30), Red = new Rgba(212, 36, 20), Low = new Rgba(150, 20, 20);

        // Six of them, on a band of pale ash: the letters hollow, molten iron running down out of the band's edge and
        // filling them from the top; then it sets, black from its edges in, and only the inside of each stroke stays red.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float full = new[] { 0, 0.34f, 0.74f, 2, 2, 2 }[frame];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (words[x, y])
                    {
                        float in_ = words.In(x, y), down = words.Down(y) + 0.2f * (Smooth(x / 6f, 0, 691) - 0.5f);
                        if (down > full) image[x, y] = in_ < 1.5f ? Iron : Mould;
                        else if (frame <= 3) image[x, y] = in_ < 1.5f ? Orange : down > full - 0.1f ? White : Yellow;
                        // Set: a black skin of the same width all along the stroke, and red inside it.
                        else image[x, y] = in_ < 1.5f ? Iron : frame == 4 ? in_ < 2.6f ? Red : Orange : in_ < 2.6f ? Low : Red;
                        continue;
                    }
                    float away = words.Out(x, y);
                    // Outside the strokes: their own dark rim, and a light that dies as it sets.
                    if (away < 2.1f) { image[x, y] = Iron; continue; }
                    if (away < 3.4f) { image[x, y] = frame >= 1 && frame <= 3 ? Pale : Pale.Scale(0.94f); continue; }
                    // What runs down to them from the edge.
                    if (frame < 1 || frame > 3 || y >= words.Top + 6) continue;
                    float stream = Smooth(x / 5f, 7, 692), ends = frame == 3 ? 0.88f : 0.76f;
                    int to = y;
                    while (to < words.Top + 8 && !words[x, to]) to++;
                    if (stream > ends && words[x, to]) image[x, y] = stream > ends + 0.05f ? Yellow : Orange;
                }
            return image;
        }
    }
}
