using System;

namespace Game.Client
{
    // The place of the tide serpent's tsunami (Docs/BossUltimate.md): a bank of wet sand in a storm, the sea standing
    // round it like walls, and its name left wet where a wave ran over the sand.
    static class SerpentStormArt
    {
        public static readonly Rgba Deep = new Rgba(14, 22, 30);
        static readonly Rgba Slate = new Rgba(24, 38, 48), Sea = new Rgba(38, 62, 72), Swell = new Rgba(66, 100, 106), Pale = new Rgba(132, 168, 166), Foam = new Rgba(222, 236, 230);
        static readonly Rgba Mud = new Rgba(54, 54, 54), Wet = new Rgba(72, 70, 66), Sand = new Rgba(92, 88, 79), Dry = new Rgba(114, 107, 92);

        static float Bayer(int x, int y) => ((((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3)) + 0.5f) / 16;

        // The sea there: steep ridges running one behind another, their tops torn white.
        static Rgba SeaAt(float x, float y)
        {
            float ridge = MathF.Sin(y * 0.2f + x * 0.045f + 5.5f * UltimateArt.Smooth(x / 30 + 90, y / 22 + 90, 6203)), tall = UltimateArt.Smooth(x / 18 + 70, y / 12 + 70, 6204);
            if (ridge > 0.93f && tall > 0.52f) return PixelNoise.Value((int)MathF.Floor(x / 2), (int)MathF.Floor(y), 6206) > 0.3f ? Pale : Swell;
            if (ridge > 0.72f) return Swell.Mix(Sea, 0.35f);
            return ridge > 0 ? Sea : ridge > -0.7f ? Sea.Mix(Slate, 0.6f) : Slate;
        }

        // The bank: darker and wetter toward its edge, marked by the waves that ran up it before, and the sea lapping
        // at it all round.
        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = across * S + i + 0.5f - UltimateArt.Whole / 2f, y = down * S + j + 0.5f - UltimateArt.Whole / 2f;
                    float far = MathF.Sqrt(x * x + y * y) + 13 * (UltimateArt.Smooth(x / 24 + 50, y / 24 + 50, 6201) - 0.5f);
                    int px = (int)MathF.Floor(x), py = (int)MathF.Floor(y);
                    Rgba color;
                    if (far > Shore) color = far < Shore + 2.5f ? Foam.Mix(Pale, 0.3f) : far < Shore + 6 ? Swell : SeaAt(x, y);
                    else
                    {
                        float ripple = MathF.Sin(y * 0.42f - x * 0.1f + 6 * UltimateArt.Smooth(x / 34 + 50, y / 26 + 50, 6205));
                        float tone = 0.86f - far / 205 + 0.3f * (UltimateArt.Smooth(x / 40 + 50, y / 40 + 50, 6207) - 0.5f) + 0.07f * ripple + 0.05f * (Bayer(i, j) - 0.5f);
                        color = tone < 0.14f ? Mud : tone < 0.36f ? Wet : tone < 0.62f ? Sand : Dry;
                        // How far up others came: thin lines of foam gone dry, broken.
                        foreach (float line in Lines)
                            if (MathF.Abs(far + 9 * MathF.Sin(MathF.Atan2(y, x) * 5 + line) - line) < 0.8f && PixelNoise.Value(px / 5, py / 5, 6209) > 0.42f) color = color.Mix(Foam, 0.34f);
                        float grain = PixelNoise.Value(px, py, 6211);
                        if (grain > 0.992f) color = color.Mix(Foam, 0.28f);
                        else if (grain < 0.02f) color = color.Mix(Slate, 0.4f);
                    }
                    image[i, j] = color;
                }
            return image;
        }

        const float Shore = 158;
        public const int OpenSize = 170;

        // Open sea, a square of it that many across and down from the middle; the four at the middle are open where the
        // bank is.
        public static PixelImage Open(int across, int down)
        {
            var image = new PixelImage(OpenSize, OpenSize);
            for (int j = 0; j < OpenSize; j++)
                for (int i = 0; i < OpenSize; i++)
                {
                    float x = across * OpenSize + i + 0.5f, y = down * OpenSize + j + 0.5f, far = MathF.Sqrt(x * x + y * y) + 8 * (UltimateArt.Smooth(x / 24 + 50, y / 24 + 50, 6201) - 0.5f);
                    if (far < Shore + 6 || far < Shore + 14 && (far - Shore - 6) / 8 < Bayer(i, j)) continue;
                    image[i, j] = SeaAt(x, y).Mix(Deep, 0.36f);
                }
            return image;
        }

        static readonly float[] Lines = { 78, 112, 140 };

        // ---- round it ----

        public const int WallWidth = 96, Walls = 2, WallFrames = 3, WallLevels = 4;
        static readonly int[] Heights = { 50, 70, 92, 116 };
        public static int WallHeight(int level) => Heights[level];

        // A length of the sea stood on end: its foot at the bottom, its crest leaning over at the top, the water drawn
        // up it in long threads. Its two sides meet the next one's.
        public static PixelImage Wall(int variant, int frame, int level)
        {
            int tall = Heights[level];
            var image = new PixelImage(WallWidth, tall);
            for (int x = 0; x < WallWidth; x++)
            {
                // Whole turns across it, so that they join.
                float turn = x * 2 * MathF.PI / WallWidth, crest = 16 + 6 * MathF.Sin(turn + variant * 2) + 4 * MathF.Sin(turn * 2 + variant + frame * 2.1f);
                for (int y = 0; y < tall; y++)
                {
                    float down = y - crest;
                    if (down < 0)
                    {
                        // Spray torn off the top.
                        if (down > -11 && PixelNoise.Value(x / 2, (y + frame * 5) / 2, 6221 + variant) < 0.2f * (1 + down / 11)) image[x, y] = Foam.WithAlpha(210);
                        continue;
                    }
                    float u = down / (tall - crest), lip = 7 + 4 * MathF.Sin(turn * 3 + variant * 1.7f + frame);
                    float thread = MathF.Sin(turn * 9 + 3 * MathF.Sin(turn * 2 + u * 3) + variant) + 0.7f * MathF.Sin(turn * 5 - u * 5 + frame * 2.1f);
                    Rgba color = u < 0.34f ? Swell : u < 0.66f ? Sea : Slate;
                    if (thread > 1.05f) color = color.Mix(Pale, 0.5f * (1 - u) + 0.08f);
                    else if (thread < -1.1f) color = color.Mix(Deep, 0.5f);
                    if (down < lip) color = PixelNoise.Value(x / 3, y / 2, 6223 + variant + frame) > 0.24f ? Foam : Pale;
                    // Under the lip it is in its own shadow.
                    else if (down < lip + 6) color = Slate;
                    // At its foot it churns.
                    float foot = tall - 13 + 5 * MathF.Sin(turn * 2 + frame * 2.1f + variant) + 3 * MathF.Sin(turn * 5 + frame), under = tall - 4 + 3 * MathF.Sin(turn * 3 + frame * 1.3f + variant);
                    if (y > under) continue;
                    if (y > foot) color = PixelNoise.Value(x / 3, y / 3, 6225 + frame) > 0.45f ? Foam : Pale;
                    image[x, y] = color;
                }
            }
            return image;
        }

        public const int RainWidth = 11, RainHeight = 30;
        public static PixelImage Rain()
        {
            var image = new PixelImage(RainWidth, RainHeight);
            for (int y = 0; y < RainHeight; y++) image[RainWidth - 1 - y * RainWidth / RainHeight, y] = Foam.WithAlpha(60 + 130 * y / RainHeight);
            return image;
        }

        // Where a drop strikes.
        public static PixelImage Drop(int frame)
        {
            var image = new PixelImage(9, 5);
            int r = 1 + frame;
            for (int a = 0; a < 16; a++)
            {
                int x = 4 + (int)MathF.Round(r * MathF.Cos(a * 0.393f)), y = 2 + (int)MathF.Round(r * 0.5f * MathF.Sin(a * 0.393f));
                if (image.Inside(x, y)) image[x, y] = Pale.WithAlpha(210 - 60 * frame);
            }
            return image;
        }

        // The last of the dry sand, once the well has gone up round it: a low bank, light, foam along its foot.
        public const int BankSize = 68;
        public static PixelImage Bank()
        {
            var image = new PixelImage(BankSize, BankSize);
            float c = BankSize / 2f;
            for (int y = 0; y < BankSize; y++)
                for (int x = 0; x < BankSize; x++)
                {
                    float d = MathF.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) + 3 * (UltimateArt.Smooth(x / 7f, y / 7f, 6231) - 0.5f);
                    if (d > 32) continue;
                    image[x, y] = d > 30 ? Foam : d > 27 ? Wet : MathF.Sin(y * 0.6f + 3 * UltimateArt.Smooth(x / 9f, y / 9f, 6233)) > 0.6f ? new Rgba(176, 164, 132) : new Rgba(156, 145, 118);
                }
            return image;
        }

        public const int CurlWidth = 64, CurlHeight = 26;

        // A front of water running out over the sand, toward the top of the picture.
        public static PixelImage Curl(int frame)
        {
            var image = new PixelImage(CurlWidth, CurlHeight);
            for (int x = 0; x < CurlWidth; x++)
            {
                float turn = x * 2 * MathF.PI / CurlWidth, front = 5 + 2.5f * MathF.Sin(turn * 2 + frame * 1.6f) + 1.5f * MathF.Sin(turn * 5 + frame);
                for (int y = (int)front; y < CurlHeight; y++)
                {
                    float back = (y - front) / (CurlHeight - front);
                    if (back > 0.42f && 1.3f - back < Bayer(x, y) * 1.1f + 0.15f) continue;
                    image[x, y] = back < 0.16f ? Foam : back < 0.34f ? Pale : PixelNoise.Value(x / 4, y / 2, 6241 + frame) > 0.7f ? Pale : Swell.WithAlpha(210);
                }
            }
            return image;
        }

        // ---- its name ----

        // How far along the sand the wave has run; past its end it is gone.
        static readonly float[] Run = { 0.1f, 0.34f, 0.58f, 0.82f, 1.06f, 1.3f, 1.3f };

        // A wave runs along a strip of dry sand, and where it has been its name is wet.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, Run.Length - 1);
            Rgba bright = new Rgba(182, 170, 136), sand = new Rgba(164, 152, 120), low = new Rgba(144, 132, 104), damp = new Rgba(108, 100, 86), ink = new Rgba(16, 32, 46), sheen = new Rgba(98, 146, 158);
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                // Its front is a tongue: ahead in the middle, behind at the sides.
                float front = Run[frame] * w - 34 * (2 * v - 1) * (2 * v - 1) + 7 * MathF.Sin(y * 0.21f + frame * 1.7f);
                for (int x = 0; x < w; x++)
                {
                    // As a wave leaves it: round at the ends, its edge a row of lobes.
                    float cx = MathF.Abs(x + 0.5f - w / 2f) - (w / 2f - h * 0.5f), cy = MathF.Abs(y + 0.5f - h / 2f) * 0.92f;
                    float lobes = 5 * MathF.Abs(MathF.Sin(x * 0.085f + (y < h / 2 ? 0.6f : 2.1f) + 2 * UltimateArt.Smooth(x / 30f, y < h / 2 ? 3 : 9, 6253))) + 3 * UltimateArt.Smooth(x / 6f, y / 6f, 6255);
                    float rim = h / 2f - 8 + lobes - (cx > 0 ? MathF.Sqrt(cx * cx * 0.7f + cy * cy) : cy);
                    float gone = front - x;
                    if (gone < 0 || rim < 0)
                    {
                        // Its curl stands up over the strip, and spray goes before it.
                        if (gone < 0 && gone > -12 && rim > -3 && PixelNoise.Value(x / 2, y / 2, 6259 + frame) < 0.3f * (1 + gone / 12)) image[x, y] = Foam;
                        continue;
                    }
                    if (gone < 30 && frame < 5)
                    {
                        float curl = gone / 30;
                        image[x, y] = curl < 0.22f ? Foam : curl < 0.34f ? Pale : MathF.Sin(gone * 0.9f + y * 0.16f) > 0.55f ? Pale : curl < 0.7f ? Swell : Sea.Mix(damp, 0.4f);
                        continue;
                    }
                    Rgba color;
                    if (words[x, y])
                    {
                        // Cut into the sand, water standing in it: dark, with the sky along its lower edge.
                        color = ink;
                        if (!words[x, y + 1] || !words[x, y + 2]) color = sheen;
                        else if (!words[x, y - 1]) color = new Rgba(6, 14, 24);
                    }
                    else
                    {
                        float near = words.Out(x, y), tone = UltimateArt.Smooth(x / 30f, y / 11f, 6261) + 0.12f * (Bayer(x, y) - 0.5f), grain = PixelNoise.Value(x, y, 6263);
                        color = tone > 0.66f ? bright : tone < 0.3f ? low : sand;
                        if (grain > 0.985f) color = bright;
                        else if (grain < 0.03f) color = low;
                        if (near < 3.4f) color = near < 1.5f ? new Rgba(236, 226, 194) : bright;
                        if (rim < 8) color = rim < 2.6f ? Foam : rim < 4.2f ? Pale : rim > 5.8f && rim < 7 && PixelNoise.Value(x / 4, y / 4, 6265) > 0.4f ? Foam.Mix(sand, 0.3f) : low;
                        // It dries slowly.
                        if (gone < 74 && frame < 6 && near > 3.4f && Bayer(x, y) > gone / 74) color = damp;
                    }
                    image[x, y] = color;
                }
            }
            return image;
        }
    }
}
