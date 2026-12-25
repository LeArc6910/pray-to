using System;

namespace Game.Client
{
    // The place of the void devourer's world_swallow (Docs/BossUltimate.md): the inside of its jaws. Folds of dark flesh
    // run back to the throat, and where the sky met the ground there are teeth, above and below, closing in to the corners
    // of the mouth at the sides.
    static class DevourerJawsArt
    {
        static readonly Rgba Black = Rgba.Hex("#07040F"), Deep0 = Rgba.Hex("#120A22"), Flesh = Rgba.Hex("#221038"), FleshLit = Rgba.Hex("#371A52"), Wet = Rgba.Hex("#6A3C86"), Gum = Rgba.Hex("#4A1F58"), GumLit = Rgba.Hex("#7E3A7E"), GumDark = Rgba.Hex("#260E34");
        static readonly Rgba Ivory = Rgba.Hex("#F1EEDC"), IvoryMid = Rgba.Hex("#C6BEB4"), IvoryDim = Rgba.Hex("#8A7F92"), IvoryDark = Rgba.Hex("#4C4260"), Shine = Rgba.Hex("#FFFFFF");
        public static readonly Rgba Deep = Rgba.Hex("#0A0516");

        const int S = UltimateArt.ChunkSize;
        public const int Chunks = 5;

        // How high the gum stands over the middle, so far to the side (tiles): the mouth narrows to its corners.
        public static float Gumline(float across) => 13.4f - 0.022f * across * across;

        public static PixelImage Floor(int across, int down)
        {
            const float mid = Chunks * S / 2f;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = across * S + i + 0.5f - mid, y = down * S + j + 0.5f - mid, far = MathF.Sqrt(x * x + y * y);
                    int px = across * S + i, py = down * S + j;
                    float dither = PixelNoise.Value(px / 2, py / 2, 531) - 0.5f, gum = MathF.Abs(y) / 16 - Gumline(x / 16);
                    Rgba color;
                    if (gum > 0)
                    {
                        // The gum: lit at its edge, then into the dark behind.
                        float swell = 0.5f + 0.5f * MathF.Cos(x / 16 * MathF.PI) * MathF.Max(0, 1 - gum);
                        float light = 1 - gum / 3 + 0.25f * swell + 0.2f * dither;
                        color = light > 1.1f ? GumLit : light > 0.75f ? Gum : light > 0.35f ? GumDark : Black;
                    }
                    else
                    {
                        // Folds round the throat, one behind another, darker the nearer they lie to it.
                        float bent = far + 15 * (UltimateArt.Smooth(x / 44, y / 30, 532) - 0.5f) + 6 * MathF.Abs(MathF.Sin(MathF.Atan2(y, x) * 5)), fold = bent / 22 - MathF.Floor(bent / 22);
                        float light = 0.2f + 0.55f * Math.Clamp(far / 230, 0, 1) + (fold > 0.86f ? 0.42f : fold > 0.7f ? 0.2f : fold < 0.16f ? -0.3f : 0) + 0.12f * dither;
                        if (gum > -1.2f) light -= 0.4f;
                        color = light > 0.95f ? Wet : light > 0.72f ? FleshLit : light > 0.42f ? Flesh : light > 0.15f ? Deep0 : Black;
                        // The stars it has swallowed lie in the folds.
                        float star = PixelNoise.Value(px, py, 533);
                        if (fold < 0.16f && star < 0.012f) color = star < 0.004f ? Shine : Rgba.Hex("#7FD8F0");
                    }
                    image[i, j] = color;
                }
            return image;
        }

        static readonly Rgba Slab = Rgba.Hex("#1A1C30"), SlabAlt = Rgba.Hex("#1F2138"), Seam = Rgba.Hex("#0F1020"), Lip = Rgba.Hex("#D8D0E4"), LipDim = Rgba.Hex("#645C86"), Face = Rgba.Hex("#33304E"), FaceDark = Rgba.Hex("#191630");

        // The isles it has in its mouth.
        public static PixelImage Isles(bool[,] open) => DevourerGalaxyArt.Ground(open, Slab, SlabAlt, Seam, Lip, LipDim, Face, FaceDark, 541);

        // A tooth, point down, its root in a cuff of gum; the last two, for the corners of the mouth, are short.
        public const int Teeth = 6, Corner = 4, ToothWidth = 34, ToothHeight = 84;

        public static PixelImage Tooth(int variant)
        {
            var image = new PixelImage(ToothWidth, ToothHeight);
            float lean = (variant % 4 - 1.5f) * 2.2f, tall = (variant >= Corner ? 50 : ToothHeight - 4) - variant % 2 * 12;
            for (int y = 0; y < ToothHeight; y++)
                for (int x = 0; x < ToothWidth; x++)
                {
                    float down = y / tall;
                    if (down > 1) continue;
                    float mid = ToothWidth / 2f + lean * down * down * 1.6f, half = (ToothWidth / 2f - 2) * MathF.Pow(1 - down, 0.62f), side = (x + 0.5f - mid) / MathF.Max(half, 0.8f);
                    float cuff = 17 + 5 * MathF.Cos(side * 2.2f) + 2 * (PixelNoise.Value(x / 3, variant, 551) - 0.5f);
                    if (y < cuff && MathF.Abs(x + 0.5f - ToothWidth / 2f) < ToothWidth / 2f - 0.5f)
                    {
                        image[x, y] = y > cuff - 2 ? GumDark : y > cuff - 7 && side < 0.2f ? GumLit : Gum;
                        continue;
                    }
                    if (MathF.Abs(side) > 1) continue;
                    float groove = PixelNoise.Value((int)(side * 5 + 20), variant, 552);
                    var color = side < -0.8f ? IvoryMid : side < -0.15f ? Ivory : side < 0.35f ? groove < 0.4f ? IvoryMid : Ivory : side < 0.75f ? IvoryDim : IvoryDark;
                    if (side is > -0.6f and < -0.42f && down is > 0.3f and < 0.75f) color = Shine;
                    if (y < cuff + 5) color = color.Mix(IvoryDark, 0.55f);
                    image[x, y] = color;
                }
            // Dark all round it, off whatever lies behind.
            var edged = new PixelImage(ToothWidth, ToothHeight);
            for (int y = 0; y < ToothHeight; y++)
                for (int x = 0; x < ToothWidth; x++)
                {
                    bool near = image.IsSet(x, y);
                    if (near) edged[x, y] = image[x, y];
                    else if (image.IsSet(x - 1, y) || image.IsSet(x + 1, y) || image.IsSet(x, y - 1)) edged[x, y] = Black;
                }
            return edged;
        }

        // ---- Its name: bitten together out of an upper and a lower half. ----

        public const int NameFrames = 7;

        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, NameFrames - 1);
            // How far apart the halves stand; they meet, sink into one another, and settle.
            float apart = new[] { 1.15f, 0.95f, 0.62f, 0.2f, -0.05f, 0, 0 }[frame], line = (words.Bottom - words.Top) / (float)words.Rows;
            int gap = (int)MathF.Round(apart * line * 0.62f);
            bool met = frame >= 4;
            // Where a row of the word is bitten through: a run of teeth, so far down it.
            const int tooth = 14;
            float Bite(int x, int row) => words.Top + line * (row + 0.5f) + (MathF.Abs((x + 4000) % tooth - tooth / 2f) / (tooth / 2f) - 0.5f) * MathF.Min(line * 0.3f, 13);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Each half is asked for where it would have stood.
                    int row = Math.Clamp((int)((y - words.Top) / line), 0, words.Rows - 1);
                    bool Upper(int sy) => sy >= 0 && sy < h && sy < Bite(x, Math.Clamp((int)((sy - words.Top) / line), 0, words.Rows - 1));
                    int up = y + gap, low = y - gap;
                    bool top = up >= 0 && up < h && Upper(up), bottom = low >= 0 && low < h && !Upper(low);
                    int source = top && words[x, up] ? up : bottom && words[x, low] ? low : -1;
                    float near = Math.Min(top ? words.Out(x, up) : 99, bottom ? words.Out(x, low) : 99);
                    if (source < 0)
                    {
                        if (near < 2.6f) image[x, y] = Black;
                        else if (near < 5.2f) image[x, y] = Gum;
                        else if (near < 7) image[x, y] = Black.WithAlpha(230);
                        continue;
                    }
                    float rim = words.In(x, source), down = words.Down(source), seam = MathF.Abs(source - Bite(x, row));
                    // Ivory, dark at both roots and whitest where the halves meet.
                    float to = MathF.Abs(down - 0.5f) * 2;
                    var color = to < 0.36f ? Shine : to < 0.66f ? Ivory : to < 0.88f ? IvoryMid : IvoryDim;
                    if (rim <= 1.2f) color = to < 0.6f ? Ivory : IvoryDim;
                    if (words.In(x, source) > 2 && PixelNoise.Value(x / 2, source / 7, 553) < 0.12f) color = color.Mix(IvoryDim, 0.5f);
                    if (met && seam < 1.1f) color = frame == 4 ? Shine : GumDark;
                    image[x, y] = color;
                }
            if (frame == 4)
                // The spark of it.
                for (int k = 0; k < 26; k++)
                {
                    int x = (int)(w * PixelNoise.Value(k, 1, 554)), row = k % words.Rows;
                    int y = (int)(Bite(x, row) + (PixelNoise.Value(k, 2, 555) - 0.5f) * line * 0.7f), reach = 2 + k % 4;
                    for (int d = -reach; d <= reach; d++) if (image.Inside(x, y + d)) image[x, y + d] = Shine;
                }
            return image;
        }
    }
}
