using System;

namespace Game.Client
{
    // The places of the black hydra's two finishers (Docs/BossUltimate.md), both of water that hides nothing of the marks
    // laid on it. The black pillar's: the face of the lake lying black and still, with the sky and what is coming down out
    // of it upside down in it. The mother's tide's: the same lake gone round and round, and its bed dry behind what lies in it.
    // And the necks of water, the stumps and the necks that lie along it, which are in no other fight.
    static class HydraWaterArt
    {
        const int S = UltimateArt.ChunkSize;
        public const int Chunks = 5;
        const float Mid = Chunks * S / 2f;

        public static readonly Rgba MirrorDeep = Rgba.Hex("#04090C"), WhirlDeep = Rgba.Hex("#050B0D");
        static readonly Rgba[] Sky = { Rgba.Hex("#060C10"), Rgba.Hex("#091318"), Rgba.Hex("#0D1B21"), Rgba.Hex("#13272D"), Rgba.Hex("#1C393C"), Rgba.Hex("#2C5552") };
        static readonly Rgba[] Water = { Rgba.Hex("#0B2A30"), Rgba.Hex("#13505A"), Rgba.Hex("#1F7F86"), Rgba.Hex("#38B1AC"), Rgba.Hex("#6BDCC9"), Rgba.Hex("#AEF5E0"), Rgba.Hex("#F0FFFA") };
        static readonly Rgba[] Rock = { Rgba.Hex("#070C0D"), Rgba.Hex("#0D1415"), Rgba.Hex("#141E1E"), Rgba.Hex("#1D2A29"), Rgba.Hex("#2A3B38") };
        static readonly Rgba[] Strand = { Rgba.Hex("#081517"), Rgba.Hex("#0B2024"), Rgba.Hex("#0F2D32"), Rgba.Hex("#163F44"), Rgba.Hex("#235A5B") };
        static readonly Rgba[] Dry = { Rgba.Hex("#1B1D1A"), Rgba.Hex("#282A24"), Rgba.Hex("#36372E"), Rgba.Hex("#47473B"), Rgba.Hex("#5E5B4A") };

        static float Grain(int x, int y) => ((x & 1) * 2 ^ (y & 1) * 3) / 4f - 0.375f;

        // ---- 검은 물기둥: 검은 호수의 수면 ----

        // Storm cloud lying in the water: long flat rolls of it, every row of them drawn aside by the swell, with a rent
        // where the light comes through, and the dark of the far shore hanging down from the top of it.
        public static PixelImage MirrorFloor(int across, int down)
        {
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
            {
                int py = down * S + j;
                float y = py + 0.5f - Mid;
                // Rows drawn aside together, two or three at a time, as a picture in water is.
                int band = (int)MathF.Floor(py / 3f);
                float pull = 5 * MathF.Sin(band * 0.55f) + 7 * (UltimateArt.Smooth(band / 4f, 2, 801) - 0.5f) + 3 * (PixelNoise.Value(band, 1, 802) - 0.5f);
                for (int i = 0; i < S; i++)
                {
                    int px = across * S + i;
                    float x = px + 0.5f - Mid + pull, dither = Grain(px, py) * 0.09f;
                    float roll = 0.6f * UltimateArt.Smooth(x / 120 + 40, y / 19 + 40, 803) + 0.4f * UltimateArt.Smooth(x / 46 + 40, y / 8 + 40, 804);
                    // The rent: a long tear from the upper left down to the right.
                    float tear = MathF.Abs(y + 70 - x * 0.24f + 34 * (UltimateArt.Smooth(x / 60 + 40, 3, 805) - 0.5f)), open = 14 + 34 * UltimateArt.Smooth(x / 90 + 40, 7, 806);
                    float light = (roll - 0.5f) * 1.45f + 0.38f + (tear < open ? 0.42f * (1 - tear / MathF.Max(1, open)) : 0) + dither;
                    var pixel = Sky[Math.Clamp((int)(light * 5.4f), 0, 5)];
                    // The far shore, upside down: dead trees and the rock they stand on.
                    float shore = 34 + 26 * UltimateArt.Smooth(x / 38 + 40, 9, 807), trunk = PixelNoise.Value((int)MathF.Floor(x / 9), 5, 808);
                    float hangs = y + 292, thin = MathF.Abs(x / 9 - MathF.Floor(x / 9) - 0.5f) * 9;
                    if (hangs < shore || trunk > 0.72f && hangs < shore + 60 * (trunk - 0.5f) * 2 && thin < 1.6f) pixel = MirrorDeep;
                    // Where a row slides over the next it catches the light: short level strokes.
                    if (py % 3 == 0 && UltimateArt.Smooth(x / 15 + 60, band * 0.7f, 809) > 0.77f) pixel = Sky[Math.Min(5, Math.Max(2, (int)(light * 5.4f) + 1))];
                    image[i, j] = pixel;
                }
            }
            return image;
        }

        // What is coming down, as the water has it: on its head, thin where it stands and wide at its far end, wound about
        // itself, and cut into slices by the swell.
        public const int PillarWide = 120, PillarTall = 250, PillarFrames = 4;

        public static PixelImage Pillar(int frame)
        {
            var image = new PixelImage(PillarWide, PillarTall);
            for (int y = 0; y < PillarTall; y++)
            {
                float far = y / (float)PillarTall;
                int band = y / 3;
                float pull = (2 + 5 * far) * MathF.Sin(band * 0.7f + frame * MathF.PI / 2) + 3 * (PixelNoise.Value(band, frame, 811) - 0.5f);
                float half = 9 + 13 * far + 26 * far * far * far, m = PillarWide / 2f + pull + 7 * MathF.Sin(far * 6 + 1);
                // Every so many rows the water shows through it.
                if (y % 6 == 5 && far > 0.3f && PixelNoise.Value(band, 3, 812) > 0.45f) continue;
                for (int x = 0; x < PillarWide; x++)
                {
                    float at = (x + 0.5f - m) / half;
                    if (MathF.Abs(at) > 1) continue;
                    if (far > 0.7f && PixelNoise.Value(x / 2, band, 813) < (far - 0.7f) * 2.6f) continue;
                    // The winding: bands that climb round it.
                    float wind = MathF.Sin(at * 1.9f + y * 0.16f + frame * MathF.PI / 2 + 0.5f * MathF.Sin(y * 0.05f));
                    int tone = MathF.Abs(at) > 0.86f ? 3 : wind > 0.78f ? 3 : wind > 0.35f ? 1 : 0;
                    var pixel = tone == 3 ? Water[2] : tone == 1 ? Water[1] : at < -0.4f ? Water[0] : Sky[0];
                    if (tone == 3 && at < 0 && wind > 0.5f) pixel = Water[3];
                    image[x, y] = pixel.WithAlpha((int)(225 - 90 * far));
                }
            }
            return image;
        }

        // A ring in it, seen a little from the side.
        public const int RingWide = 64, RingTall = 40, RingFrames = 5;

        public static PixelImage Ring(int step)
        {
            var image = new PixelImage(RingWide, RingTall);
            float size = 0.16f + 0.2f * step;
            for (int y = 0; y < RingTall; y++)
                for (int x = 0; x < RingWide; x++)
                {
                    float dx = (x + 0.5f - RingWide / 2f) / (RingWide / 2f), dy = (y + 0.5f - RingTall / 2f) / (RingTall / 2f), far = MathF.Sqrt(dx * dx + dy * dy);
                    for (int k = 0; k < 2; k++)
                    {
                        float off = MathF.Abs(far - size * (1 - 0.42f * k)) * RingTall / 2f;
                        if (off < 0.8f) image[x, y] = (k == 0 ? Water[dy > 0 ? 4 : 3] : Water[2]).WithAlpha(230 - 38 * step);
                    }
                }
            return image;
        }

        // The lake struck: swells going out one after another, each lit along the inside and broken here and there, and what
        // lay in it torn up between them. A quarter, its corner (left bottom) the middle.
        public const int SwellSize = 180;

        public static PixelImage Swell()
        {
            var image = new PixelImage(SwellSize, SwellSize);
            for (int y = 0; y < SwellSize; y++)
                for (int x = 0; x < SwellSize; x++)
                {
                    float dx = x + 0.5f, dy = SwellSize - y - 0.5f, far = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Atan2(dy, dx) / (MathF.PI / 2), wrap = Math.Clamp(MathF.Min(way, 1 - way) * 8, 0, 1);
                    far += 7 * wrap * (UltimateArt.Smooth(way * 9, 1, 821) - 0.5f);
                    for (int k = 0; k < 4; k++)
                    {
                        float at = 172 - k * (26 + 5 * k) - far, thick = 9 - 1.6f * k;
                        if (at < 0 || at > thick) continue;
                        if (UltimateArt.Smooth(way * 14, k * 3 + 1, 822) < 0.24f * wrap) continue;
                        var pixel = at < 1.5f ? Water[6 - k] : at < 3.5f ? Water[4 - Math.Min(k, 2)] : Water[1];
                        image[x, y] = pixel.WithAlpha(at < 3.5f ? 240 - 30 * k : 150);
                    }
                }
            return image;
        }

        // ---- 솟은 목과 그루터기 ----

        // A neck as black water has it: its own drawing, told over in the water's tones, the light coming through at its edge.
        public static PixelImage Wet(PixelImage from)
        {
            var image = new PixelImage(from.Width, from.Height);
            for (int y = 0; y < from.Height; y++)
                for (int x = 0; x < from.Width; x++)
                {
                    var own = from[x, y];
                    if (own.A < 40) continue;
                    float light = (own.R * 0.3f + own.G * 0.55f + own.B * 0.15f) / 255 * 1.7f + 0.12f + Grain(x, y) * 0.07f;
                    bool rim = from[x - 1, y].A < 40 || from[x, y - 1].A < 40, shade = from[x + 1, y].A < 40 || from[x, y + 1].A < 40;
                    // Runs of it, going down.
                    if (UltimateArt.Smooth(x / 2.2f + 9, y / 13f, 881) > 0.68f) light += 0.16f;
                    var pixel = rim ? Water[5] : shade ? Water[0] : Water[Math.Clamp((int)(light * 6), 0, 5)];
                    image[x, y] = pixel.WithAlpha(rim ? 255 : 236);
                }
            return image;
        }

        // Where a neck was: a ring of torn scales round wet flesh, and the lake kept off about it. The first of all is the
        // thickest, and pale at its rim.
        public static PixelImage Stump(bool root)
        {
            const int w = 80, h = 80;
            var image = new PixelImage(w, h);
            // The bed of the lake, dry, as far as it keeps the water off.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - w / 2f, dy = y + 0.5f - h / 2f, far = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Atan2(dy, dx);
                    float edge = 37.6f + 0.9f * MathF.Sin(way * 3 + 1);
                    if (far > edge) continue;
                    float lit = 0.36f + 0.55f * (UltimateArt.Smooth(x / 8f, y / 6f, 891) - 0.5f) + Grain(x, y) * 0.14f - 0.006f * MathF.Max(0, 26 - far);
                    image[x, y] = far > edge - 1.6f ? Water[dy < 0 ? 4 : 3] : far > edge - 3.4f ? Water[1] : Dry[Math.Clamp((int)(lit * 5), 0, 3)];
                }
            float rx = root ? 21 : 15, ry = root ? 12.5f : 9, high = root ? 9 : 6, cx = w / 2f, cy = h / 2f - 1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / rx;
                    if (MathF.Abs(dx) >= 1) continue;
                    // The side of it under the cut, scales in rows, torn at its foot.
                    float half = ry * MathF.Sqrt(1 - dx * dx), top = cy, low = cy + half + high + 2 * MathF.Sin(x * 1.1f);
                    if (y > top && y < low)
                    {
                        bool seam = (y + (x / 4 % 2) * 2) % 5 == 0 || x % 4 == 0;
                        image[x, y] = y > low - 1.5f ? Sky[0] : seam ? Strand[1] : dx < -0.35f ? Strand[4] : dx < 0.4f ? Strand[3] : Strand[2];
                    }
                    float dy = (y + 0.5f - cy) / ry, far = MathF.Sqrt(dx * dx + dy * dy);
                    if (far > 1) continue;
                    // The cut: a pale rim, dark red flesh in rings, black water standing in the middle.
                    float ring = far + 0.05f * MathF.Sin(MathF.Atan2(dy, dx) * 7);
                    image[x, y] = ring > 0.86f ? (root ? Water[dy < 0 ? 6 : 5] : Water[dy < 0 ? 4 : 3]) : ring > 0.72f ? Flesh[3] : ring > 0.6f ? Flesh[1] : ring > 0.46f ? Flesh[2] : ring > 0.34f ? Flesh[0] : dx < -0.08f && dy < 0 ? Water[2] : Sky[0];
                }
            return image;
        }

        static readonly Rgba[] Flesh = { Rgba.Hex("#2A1118"), Rgba.Hex("#451B24"), Rgba.Hex("#6B2A33"), Rgba.Hex("#9A4648") };

        // A neck of water that lies along the lake, from above, its head at the far end. It points right, its root at the
        // middle of the left side.
        public const int LierLong = 164, LierTall = 60;

        public static PixelImage Lier()
        {
            var image = new PixelImage(LierLong, LierTall);
            for (int x = 6; x < LierLong; x++)
            {
                float far = x / 158f, bow = 3.5f * MathF.Sin(far * 7.5f) * MathF.Min(1, far * 4);
                // The neck, thinner outward, then the skull: wide at the jaws, narrow at the nose.
                float half = far < 0.76f ? 14.5f - 5.5f * far : far < 0.87f ? 10.3f + 7.5f * MathF.Sin((far - 0.76f) / 0.11f * 1.9f) : 17 * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((far - 0.87f) / 0.15f, 2))) * 0.82f + 2;
                for (int y = 0; y < LierTall; y++)
                {
                    float off = (y + 0.5f - LierTall / 2f - bow) / half;
                    if (MathF.Abs(off) > 1) continue;
                    float light = 0.52f - 0.42f * off + 0.3f * (UltimateArt.Smooth(x / 12f, y / 2.6f, 901) - 0.5f) + Grain(x, y) * 0.12f;
                    // Rows of scales across it, bent back.
                    float row = x + 5 * MathF.Abs(off);
                    if (far < 0.8f && row % 8 < 1.4f) light -= 0.24f;
                    if (MathF.Abs(off) < 0.12f && far < 0.84f && x % 8 < 5) light += 0.24f;
                    var pixel = off < -0.88f ? Water[5] : off > 0.86f ? Water[0] : Water[Math.Clamp((int)(light * 5.4f), 0, 4)];
                    // Its eyes.
                    if (far > 0.88f && far < 0.915f && MathF.Abs(MathF.Abs(off) - 0.52f) < 0.14f) pixel = Water[6];
                    image[x, y] = pixel.WithAlpha(244);
                }
                // The water heaped against it on both sides.
                for (int side = -1; side <= 1; side += 2)
                    if (PixelNoise.Value(x / 2, side + 4, 902) > 0.3f)
                    {
                        int y = (int)(LierTall / 2f + bow + side * (half + 2 + 2 * PixelNoise.Value(x / 3, side + 7, 903)));
                        image[x, y] = Water[6].WithAlpha(225);
                    }
            }
            return image;
        }

        // ---- 어미의 해일: 도는 호수 ----

        // The lake gone round: ring after ring of it, torn into long strokes that lie along the way it goes, darker toward the
        // middle where it goes down. Which way it goes is not to be seen in it: that is the arms' (Arm).
        public static PixelImage WhirlFloor(int across, int down)
        {
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int px = across * S + i, py = down * S + j;
                    float x = px + 0.5f - Mid, y = py + 0.5f - Mid, far = MathF.Sqrt(x * x + y * y), way = MathF.Atan2(y, x) / (2 * MathF.PI) + 0.5f, dither = Grain(px, py) * 0.1f;
                    int ring = (int)MathF.Floor(far / 5.5f);
                    float girth = MathF.Max(5, ring * 0.55f), at = (way + PixelNoise.Value(ring, 1, 911)) % 1 * MathF.Floor(girth);
                    // Joined where the round closes.
                    float a = PixelNoise.Value(ring, (int)at, 912), b = PixelNoise.Value(ring, ((int)at + 1) % (int)MathF.Floor(girth), 912), run = at - MathF.Floor(at), stroke = a + (b - a) * run * run * (3 - 2 * run);
                    float slow = UltimateArt.Smooth(x / 48 + 40, y / 48 + 40, 913);
                    float light = 0.1f + 0.34f * Math.Clamp(far / 300, 0, 1) + 0.42f * (stroke - 0.42f) + 0.3f * (slow - 0.5f) + dither;
                    if (far < 34) light -= (34 - far) / 90;
                    var pixel = Sky[Math.Clamp((int)(light * 6), 0, 4)];
                    float lip = far / 5.5f - ring;
                    if (stroke > 0.74f && lip < 0.3f && far > 26) pixel = far > 150 ? Water[1] : Water[0];
                    image[i, j] = pixel;
                }
            return image;
        }

        // One arm of the whirl, a quarter of it, its corner (left bottom) the middle: a long crest that falls behind as it
        // goes out, white on its lip where it breaks, threads of foam let out after it. It goes round left about (up from the
        // right); turned over it goes the other way.
        public const int ArmSize = 290;

        public static PixelImage Arm()
        {
            var image = new PixelImage(ArmSize, ArmSize);
            for (int y = 0; y < ArmSize; y++)
                for (int x = 0; x < ArmSize; x++)
                {
                    float dx = x + 0.5f, dy = ArmSize - y - 0.5f, far = MathF.Sqrt(dx * dx + dy * dy);
                    if (far > ArmSize - 2 || far < 22) continue;
                    // How far behind the lip this is, along the round (pixels): the lip is at 80 degrees in the middle, 12 at the rim.
                    float lip = 80 - 68 * MathF.Pow(far / ArmSize, 0.75f) + 0.7f * MathF.Sin(far * 0.045f), behind = (lip - MathF.Atan2(dy, dx) * 180 / MathF.PI) * MathF.PI / 180 * far;
                    float thick = 7 + far * 0.06f, thin = far > ArmSize - 40 ? (ArmSize - far) / 40 : 1;
                    if (behind < 0 || thin < Grain(x, y) + 0.375f) continue;
                    float torn = UltimateArt.Smooth(far / 6, behind / 30, 921);
                    if (behind < 2.4f) image[x, y] = Water[torn > 0.25f ? 6 : 4].WithAlpha(245);
                    else if (behind < thick) image[x, y] = Water[torn > 0.6f ? 4 : 3].WithAlpha(225);
                    else if (behind < thick * 2.3f) image[x, y] = Water[torn > 0.5f ? 2 : 1].WithAlpha(190);
                    else
                    {
                        float trail = 1 - (behind - thick * 2.3f) / (60 + far * 0.35f);
                        if (trail > 0 && torn > 0.92f - 0.36f * trail && ((x + y) & 1) == 0) image[x, y] = Water[torn > 0.8f ? 3 : 2].WithAlpha(180);
                    }
                }
            return image;
        }

        // Behind a neck: the bed of the lake, dry, pale and split, the water running by along its three sides. So many degrees
        // of the round; it points right, its corner at the middle of the left side.
        public const int LeeLong = 160;

        public static PixelImage LeeStone(float wide)
        {
            int tall = (int)(2 * LeeLong * MathF.Sin(wide * MathF.PI / 360)) + 6;
            var image = new PixelImage(LeeLong, tall);
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < LeeLong; x++)
                {
                    float dx = x + 0.5f, dy = y + 0.5f - tall / 2f, far = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Abs(MathF.Atan2(dy, dx)) * 180 / MathF.PI;
                    float side = MathF.Min((wide / 2 - way) * MathF.PI / 180 * far, LeeLong - far);
                    if (side < 0 || far < 10) continue;
                    int gx = (int)MathF.Floor(x / 20f), gy = (int)MathF.Floor(y / 20f), who = 0;
                    float first = 1e9f, second = 1e9f;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            float ax = (gx + ox + PixelNoise.Value(gx + ox, gy + oy, 852)) * 20, ay = (gy + oy + PixelNoise.Value(gx + ox, gy + oy, 853)) * 20, d = MathF.Sqrt((ax - x) * (ax - x) + (ay - y) * (ay - y));
                            if (d < first) (second, first, who) = (first, d, (gx + ox) * 57 + gy + oy);
                            else if (d < second) second = d;
                        }
                    float lit = 0.5f + 0.4f * (PixelNoise.Value(who, 1, 854) - 0.5f) + 0.4f * (UltimateArt.Smooth(x / 9f, y / 9f, 855) - 0.5f) + Grain(x, y) * 0.12f;
                    int tone = Math.Clamp((int)(lit * 5), 0, 4);
                    var pixel = second - first < 1.2f ? Rock[1] : Dry[tone];
                    if (side < 1.6f) pixel = Water[5];
                    else if (side < 3.4f) pixel = Water[2];
                    else if (side < 6) pixel = Rock[2];
                    image[x, y] = pixel;
                }
            return image;
        }

        // ---- 이름 ----

        // 검은 물기둥: a drop falls into black water, and as far as its rings have gone the name is seen in it, shaken at
        // first and then still; under it, upside down and dim, the name once more.
        public const int MirrorNameFrames = 7;

        public static PixelImage MirrorName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float cx = w / 2f, cy = (words.Top + words.Bottom) / 2f, half = w / 2f;
            float ring = new[] { 0f, 0.14f, 0.4f, 0.68f, 0.96f, 1.24f, 1.6f }[frame] * half, shakes = new[] { 0, 6, 5, 3.4f, 1.8f, 0, 0 }[frame];
            for (int y = 0; y < h; y++)
            {
                // Two rows go together, each pair its own way.
                float pull = shakes * MathF.Sin(y / 2 * 0.9f + frame * 1.7f);
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = (y + 0.5f - cy) * 1.9f, far = MathF.Sqrt(dx * dx + dy * dy);
                    if (frame == 0)
                    {
                        // The drop, a finger's breadth over the water, and its own light in it.
                        float up = y + 0.5f - (cy - 15), wide = up < 0 ? 3.4f * (1 + up / 13) : MathF.Sqrt(MathF.Max(0, 14 - up * up));
                        if (up > -13 && up < 3.8f && MathF.Abs(dx) < wide) image[x, y] = dx < -0.6f ? Water[6] : Water[4];
                        else if (MathF.Abs(dy) < 2 && MathF.Abs(dx) < 11) image[x, y] = Water[3];
                        else if (far < 26) image[x, y] = MirrorDeep.WithAlpha(210);
                        continue;
                    }
                    int sx = (int)MathF.Floor(x + pull);
                    bool seen = far < ring;
                    if (seen && words[sx, y])
                    {
                        float down = words.Down(y), rim = words.In(sx, y);
                        image[x, y] = ring - far < 13 && frame < 5 ? Water[6] : rim <= 1.2f && down < 0.45f ? Water[6] : down < 0.36f ? Water[6] : down < 0.6f ? Water[5] : down < 0.82f ? Water[4] : Water[3];
                        continue;
                    }
                    float away = words.Out(sx, y);
                    if (seen && away < 2.4f) { image[x, y] = MirrorDeep; continue; }
                    // The rings themselves, three of them, going out past the letters.
                    bool drawn = false;
                    for (int k = 0; k < 3 && frame < 6; k++)
                    {
                        float at = ring - k * (9 + 5 * k) - far;
                        if (at < 0 || at > 2.6f - 0.5f * k) continue;
                        image[x, y] = k == 0 ? Water[5] : k == 1 ? Water[3].WithAlpha(235) : Water[2].WithAlpha(215);
                        drawn = true;
                        break;
                    }
                    if (drawn) continue;
                    if (seen && away < 5.4f) { image[x, y] = Water[0].WithAlpha(238); continue; }
                    if (!seen) continue;
                    // The name over again under itself.
                    int over = 2 * words.Bottom + 7 - y, lies = (int)MathF.Floor(x + pull + 2.2f * MathF.Sin(y * 0.8f + (frame == 6 ? 1.6f : 0)));
                    if (y > words.Bottom + 3 && words[lies, over] && y % 4 != 0)
                    {
                        float low = (y - words.Bottom - 3) / (float)MathF.Max(1, h - words.Bottom - 3);
                        image[x, y] = (low < 0.35f ? Water[2] : Water[1]).WithAlpha((int)(235 - 130 * low));
                        continue;
                    }
                    // The water it lies in: level strokes, thinning outward.
                    float edge = MathF.Max(MathF.Abs(dx) / half, MathF.Abs(y + 0.5f - h / 2f) / (h / 2f));
                    if (UltimateArt.Smooth(x / 17f + 9, y * 0.5f, 861) > 0.42f + 0.5f * edge) image[x, y] = (y % 3 == 0 ? Water[1] : MirrorDeep).WithAlpha(y % 3 == 0 ? 190 : 205);
                }
            }
            return image;
        }

        // 어미의 해일: water comes down over all of it, and parts over the letters and nowhere else, so that they are left dry
        // in it: bare dark stone, white where the water breaks on their shoulders.
        public const int FallsNameFrames = 7;

        public static PixelImage FallsName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float front = new[] { 0.2f, 0.45f, 0.72f, 1, 1.4f, 1.4f, 1.4f }[frame] * h;
            for (int x = 0; x < w; x++)
            {
                // The sheet is thick in the middle and comes apart into threads at its two ends.
                float end = MathF.Min(x, w - 1 - x), own = PixelNoise.Value(x / 2, 1, 871);
                bool thread = end >= 22 || own < 0.12f + end / 25;
                float foot = front - 15 * own - 5 * PixelNoise.Value(x, 2, 872), ends = h - 1 - 11 * PixelNoise.Value(x / 2, 3, 873), begins = 9 * PixelNoise.Value(x / 3, 4, 874);
                for (int y = 0; y < h; y++)
                {
                    if (y > foot) break;
                    if (words[x, y])
                    {
                        float rim = words.In(x, y);
                        // Lit from the water round it; the stone in it still.
                        image[x, y] = rim <= 1.2f ? Rock[0] : words.Down(y) < 0.3f ? Rock[3] : words.Down(y) < 0.7f ? Rock[2] : Rock[1];
                        continue;
                    }
                    float away = words.Out(x, y);
                    // What it breaks on: a letter a few pixels under this one.
                    int under = 0;
                    for (int d = 1; d <= 5 && under == 0; d++) if (words[x, y + d]) under = d;
                    if (under > 0 && (under <= 3 || PixelNoise.Value(x, y + frame * 5, 875) > 0.4f)) { image[x, y] = Water[6]; continue; }
                    if (away < 2.2f) { image[x, y] = Water[6]; continue; }
                    if (!thread && away > 8 || y < begins || y > ends) continue;
                    if (foot - y < 4 && frame < 4) { image[x, y] = Water[6]; continue; }
                    // Threads of it, each a tone, with brighter runs going down them.
                    float run = UltimateArt.Smooth(x * 0.8f, (y - frame * 11) / 15f + 60, 876), tone = 0.55f * PixelNoise.Value(x / 2, 5, 877) + 0.6f * run;
                    image[x, y] = away < 4.2f ? Water[4] : tone > 0.86f ? Water[5] : tone > 0.62f ? Water[4] : tone > 0.36f ? Water[3] : Water[2];
                }
            }
            return image;
        }
    }
}
