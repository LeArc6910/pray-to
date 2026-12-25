using System;

namespace Game.Client
{
    // The place of 이름 없는 심판 (Docs/BossUltimate.md 5): a room so full of light that only what stands in its way can
    // be told from it. Nothing in it but the faintest joints of a floor, and past its edge the shadows of pillars thrown
    // outward. Plain white with no grain: the samurai's is paper, this is light. And its name, which is never seen itself,
    // only the shadow of it.
    static partial class FallenApostleArt
    {
        static readonly Rgba RoomWhite = new Rgba(250, 250, 253), RoomJoint = new Rgba(224, 225, 235), RoomBlack = new Rgba(12, 9, 20);

        // One of the nine pictures of its floor (UltimateArt); how bright it is is the view's to say.
        public static PixelImage Whiteout(int across, int down)
        {
            const int Size = UltimateArt.ChunkSize, Slab = 48;
            var image = new PixelImage(Size, Size);
            for (int py = 0; py < Size; py++)
                for (int px = 0; px < Size; px++)
                {
                    int x = across * Size + px - UltimateArt.Whole / 2, y = down * Size + py - UltimateArt.Whole / 2;
                    float r = (float)Math.Sqrt(x * x + y * y) / 16;
                    var c = RoomWhite;
                    int ix = ((x % Slab) + Slab) % Slab, iy = ((y % Slab) + Slab) % Slab;
                    // Joints that come and go: eaten by the light, less of them toward the middle.
                    if ((ix == 0 || iy == 0) && UltimateArt.Smooth(x / 18f, y / 18f, 831) < 0.3f + 0.035f * r) c = RoomJoint;
                    // Twelve pillars stood round it: of each only its shadow is left, thrown straight out and wider as it goes.
                    if (r > 10.75f)
                    {
                        double turn = Math.Atan2(y, x) / (2 * Math.PI) * 12 + 12.5;
                        float aside = (float)Math.Abs(turn - Math.Floor(turn) - 0.5) * 2 * r * 0.26f, wide = 0.42f + (r - 10.75f) * 0.12f;
                        if (aside < wide && r > 10.75f + 0.5f * (aside / wide) * (aside / wide)) c = RoomBlack;
                        else if (aside < wide + 0.1f && ((x + y) & 1) == 0) c = RoomBlack;
                    }
                    image[px, py] = c;
                }
            return image;
        }

        // The room's light in one round piece, for the end, when it is drawn back in: its edge breaks up as it goes.
        public const int GlareSize = 192;
        public static PixelImage RoundGlare()
        {
            var image = new PixelImage(GlareSize, GlareSize);
            const float Mid = (GlareSize - 1) / 2f;
            for (int y = 0; y < GlareSize; y++)
                for (int x = 0; x < GlareSize; x++)
                {
                    float dx = x - Mid, dy = y - Mid, r = (float)Math.Sqrt(dx * dx + dy * dy) / Mid;
                    if (r > 1 || r > 0.9f && PixelNoise.Value(x / 2, y / 2, 832) < (r - 0.9f) * 10) continue;
                    image[x, y] = r > 0.94f ? Lilac : Rgba.White;
                }
            return image;
        }

        // A thin shadow lying along +x, for what stands there and shades nobody: far paler and thinner than a feather's.
        public const int PostShadeLength = 40, PostShadeTall = 5;
        public static PixelImage PostShade()
        {
            var image = new PixelImage(PostShadeLength, PostShadeTall);
            for (int x = 0; x < PostShadeLength; x++)
                for (int y = 0; y < PostShadeTall; y++)
                {
                    float u = x / (PostShadeLength - 1f);
                    if (Math.Abs(y - PostShadeTall / 2) > 1 + u || u > 0.55f && ((x + y) & 1) == 0) continue;
                    image[x, y] = new Rgba(150, 148, 172, (int)(170 * (1 - 0.6f * u)));
                }
            return image;
        }

        // ---- Its name ----

        public static readonly float[] ShadowNameComes = { 0, 0.09f, 0.17f, 0.25f, 0.33f, 0.62f, 0.8f };

        // The light comes round behind the letters: their shadow sweeps in long, closes up to them, and they stand black in
        // the white; then it goes on round, and the shadow with it. The light eats a little of what lies behind them all
        // round, so that neither a pillar's shadow nor a lamp grows into a stroke.
        public static PixelImage ShadowName(NameWords words, int frame)
        {
            var image = new PixelImage(words.Width, words.Height);
            var (dx, dy, length, letters) = frame switch
            {
                0 => (1f, 0.5f, 30, 0f), 1 => (0.95f, 0.6f, 23, 0.35f), 2 => (0.8f, 0.75f, 16, 0.7f), 3 => (0.6f, 0.9f, 10, 1f), 4 => (0.35f, 1f, 6, 1f), 5 => (0f, 1f, 5, 1f), _ => (-0.35f, 1f, 6, 1f),
            };
            for (int y = 0; y < words.Height; y++)
                for (int x = 0; x < words.Width; x++)
                {
                    if (words[x, y] && letters > 0 && (letters >= 1 || Bayer(x, y) < letters)) { image[x, y] = RoomBlack; continue; }
                    bool eaten = letters >= 1 && Near(words, x, y);
                    if (eaten) image[x, y] = RoomWhite;
                    for (int k = 1; k <= length; k++)
                    {
                        if (!words[(int)Math.Round(x - dx * k), (int)Math.Round(y - dy * k)]) continue;
                        float left = 1 - (k - 1f) / length;
                        // Long, it is a thin veil; short, dark at the letters' foot.
                        if (Bayer(x, y) < left * (frame < 3 ? 0.8f : 0.9f)) image[x, y] = eaten ? new Rgba(127, 121, 149) : new Rgba(74, 66, 104, frame < 3 ? 150 : 175);
                        break;
                    }
                }
            return image;
        }

        // Whether a stroke is within four pixels of here.
        static bool Near(NameWords words, int x, int y)
        {
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                    if (dx * dx + dy * dy <= 18 && words[x + dx, y + dy]) return true;
            return false;
        }

        static float Bayer(int x, int y)
        {
            int at = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);
            return (at + 0.5f) / 16;
        }
    }
}
