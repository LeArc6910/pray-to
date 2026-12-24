using System;

namespace Game.Client
{
    // ---- What is round the void devourer (EB6): the void its isles hang in, the band of its breath, the mark over its
    // throat and the inside of its belly. ----
    static partial class VoidDevourerArt
    {
        // How far from the middle of the arena the void is drawn (tiles).
        public const int SeaReach = 19;
        public const int BellyFrames = 4, BreathFrames = 6;

        static readonly Rgba SeaDeep = Rgba.Hex("#03040F"), SeaMid = Rgba.Hex("#080D28"), SeaLit = Rgba.Hex("#101C4A"), SeaCloud = Rgba.Hex("#1E3676");
        static readonly Rgba CliffTop = Rgba.Hex("#8C88B4"), CliffLit = Rgba.Hex("#565078"), Cliff = Rgba.Hex("#38325A"), CliffDark = Rgba.Hex("#1A1532");
        static readonly Rgba Flesh = Rgba.Hex("#3A1440"), FleshDeep = Rgba.Hex("#1A0A26"), FleshLit = Rgba.Hex("#6E2A5E"), Rib = Rgba.Hex("#B8A8C8"), RibDim = Rgba.Hex("#6E5C86");

        // The void where it is open (columns from the left, rows from the bottom): clouds of dim light, stars far down,
        // and the undersides of the isles hanging over it.
        public static PixelImage Sea(bool[,] open)
        {
            int wide = open.GetLength(0), high = open.GetLength(1);
            var image = new PixelImage(wide * Ppu, high * Ppu);
            bool Open(int x, int y) => x >= 0 && y >= 0 && x < wide && y < high && open[x, y];
            for (int py = 0; py < image.Height; py++)
            {
                int ty = high - 1 - py / Ppu;
                for (int px = 0; px < image.Width; px++)
                {
                    int tx = px / Ppu;
                    if (!Open(tx, ty)) continue;
                    float cloud = 0.6f * Smooth(px / 46f, py / 30f, 611) + 0.4f * Smooth(px / 17f, py / 12f, 612);
                    var c = cloud > 0.72f ? SeaCloud : cloud > 0.58f ? SeaLit : cloud > 0.4f ? SeaMid : SeaDeep;
                    // Bands meet in a checker, as the rest of the ground does.
                    if ((px + py) % 2 == 0 && (Math.Abs(cloud - 0.58f) < 0.02f || Math.Abs(cloud - 0.72f) < 0.02f)) c = SeaMid;
                    int star = (px * 73856093 ^ py * 19349663) & 0x3FF;
                    if (star == 7) c = Pale;
                    else if (star == 8 || star == 9) c = GlowDeep;
                    else if (star == 10) c = Rim;
                    // The rock under an isle's near edge: a lit lip, then a face going ragged into the dark.
                    int below = -1;
                    for (int up = 1; up <= 3; up++)
                        if (ty + up < high && !Open(tx, ty + up))
                        {
                            below = (up - 1) * Ppu + py % Ppu;
                            break;
                        }
                    if (below >= 0)
                    {
                        float ragged = 15 + 20 * Smooth(px / 6f, ty * 0.1f, 613) + 7 * Smooth(px / 2f, 0, 614);
                        if (below < 1) c = CliffTop;
                        else if (below < ragged)
                        {
                            float grain = Smooth(px / 4f, py / 7f, 615);
                            c = below < 3 ? CliffLit : grain > 0.62f && below < ragged * 0.6f ? CliffLit : below < ragged * 0.55f ? Cliff : CliffDark;
                        }
                    }
                    // A thin light along the other edges.
                    else if (px % Ppu == 0 && !Open(tx - 1, ty) || px % Ppu == Ppu - 1 && !Open(tx + 1, ty)) c = Cliff;
                    else if (py % Ppu == Ppu - 1 && !Open(tx, ty - 1)) c = CliffDark;
                    image[px, py] = c;
                }
            }
            return image;
        }

        // Its breath, along to the right: a white heart, blue round it, and stars carried out in it.
        public static PixelImage BreathBand(int length, int wide, int frame)
        {
            int high = wide + 8;
            var image = new PixelImage(length, high);
            float middle = (high - 1) / 2f, half = wide / 2f;
            for (int x = 0; x < length; x++)
            {
                float open = Math.Min(1, 0.35f + x / 40f);
                // Its far end comes to ragged tongues, not to a cut.
                float end = Math.Min(1, (length - x) / 26f);
                float edge = half * open * MathF.Sqrt(end) * (0.92f + 0.16f * Smooth((x - frame * 11) / 9f, 0, 621));
                if (end < 1 && edge < 1) continue;
                for (int y = 0; y < high; y++)
                {
                    float off = Math.Abs(y - middle);
                    if (off > edge + 2) continue;
                    float share = off / Math.Max(1, edge);
                    float flow = Smooth((x - frame * 13) / 14f, y / 3.2f, 622);
                    var c = share < 0.3f + 0.12f * flow ? Pale : share < 0.62f ? flow > 0.5f ? RimBright.Mix(Pale, 0.4f) : Glow : share < 0.9f ? flow > 0.55f ? Glow : GlowDeep : AuroraB;
                    int alpha = share < 0.62f ? 240 : share < 0.95f ? 205 : 120;
                    // Ragged at the sides.
                    if (share > 1 && ((x - frame * 7) % 5 + 5) % 5 > 1) continue;
                    image[x, y] = c.WithAlpha((byte)alpha);
                }
            }
            // The stars it ate, going by.
            for (int i = 0; i < length / 14; i++)
            {
                int x = ((i * 37 + frame * 16) % length + length) % length;
                int y = (int)(middle + (PixelNoise.Value(i, 3, 623) - 0.5f) * wide * 0.8f);
                Spark(image, x, y, i % 3 == 0 ? 2 : 1, i % 4 == 0 ? AuroraA : Pale);
            }
            return image;
        }

        // Noise without corners: between the four values round a spot.
        static float Smooth(float x, float y, int salt)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float top = PixelNoise.Value(ix, iy, salt) * (1 - fx) + PixelNoise.Value(ix + 1, iy, salt) * fx;
            float low = PixelNoise.Value(ix, iy + 1, salt) * (1 - fx) + PixelNoise.Value(ix + 1, iy + 1, salt) * fx;
            return top * (1 - fy) + low * fy;
        }

        static void Spark(PixelImage image, int x, int y, int arm, Rgba color)
        {
            for (int i = -arm; i <= arm; i++)
            {
                if (image.Inside(x + i, y)) image[x + i, y] = color;
                if (image.Inside(x, y + i)) image[x, y + i] = color;
            }
        }

        // What it strained the starlight through (its material): a fan of plates hanging off a strip of gum, light left
        // between them.
        public static PixelImage Baleen()
        {
            var image = new PixelImage(16, 16);
            for (int k = 0; k < 6; k++)
            {
                int x = 2 + k * 2, tall = 11 - Math.Abs(k - 2) - (k > 3 ? 1 : 0);
                for (int y = 3; y < 3 + tall; y++)
                {
                    int bend = (y - 3) * (k - 2) / 9;
                    image[x + bend, y] = y > tall ? Pale : Pleat;
                    image[x + bend + 1, y] = y % 4 == k % 4 ? Glow : PleatDeep;
                }
            }
            for (int x = 1; x < 15; x++)
            {
                image[x, 1] = RimBright;
                image[x, 2] = Rim;
                image[x, 3] = RimDim;
            }
            return image.Outlined(Edge);
        }

        // As the book and the previews show a boss (CreatureArt.Boss): from its front quarter, half as big.
        public static PixelImage Portrait(int frame, BossView view, BossPose pose)
        {
            float facing = (view == BossView.Side ? 0 : view == BossView.FrontSide ? -45 : view == BossView.Back ? 90 : view == BossView.BackSide ? 45 : -60) * MathF.PI / 180;
            var motion = pose == BossPose.Windup ? WhaleMotion.SwallowWind : pose == BossPose.Strike ? WhaleMotion.Scatter : pose == BossPose.Charge ? WhaleMotion.Pass : pose == BossPose.Roar ? WhaleMotion.Roar : WhaleMotion.Idle;
            var whole = Draw(Pose(motion, motion == WhaleMotion.SwallowWind ? 0.8f : motion == WhaleMotion.Roar ? 0.5f : 0.1f, frame * 0.4f, facing, facing + MathF.PI));
            int left = Size, right = 0, top = Size, bottom = 0;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (whole.IsSet(x, y))
                    {
                        left = Math.Min(left, x);
                        right = Math.Max(right, x);
                        top = Math.Min(top, y);
                        bottom = Math.Max(bottom, y);
                    }
            var image = new PixelImage((right - left) / 2 + 1, (bottom - top) / 2 + 1);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) image[x, y] = whole[left + x * 2, top + y * 2];
            return image;
        }

        // Four corners closing on the scales to strike, and a heart of light behind them.
        public static PixelImage ThroatMark(int frame)
        {
            const int size = 44;
            var image = new PixelImage(size, size);
            int reach = 19 - (frame < 2 ? frame : 4 - frame) * 2;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int i = 0; i < 8; i++)
                        for (int thick = 0; thick < 3; thick++)
                        {
                            var c = thick == 1 ? Glow : Edge;
                            int ax = size / 2 + sx * (reach - i), ay = size / 2 + sy * (reach + 1 - thick);
                            int bx = size / 2 + sx * (reach + 1 - thick), by = size / 2 + sy * (reach - i);
                            if (image.Inside(ax, ay) && (thick == 1 || !image.IsSet(ax, ay))) image[ax, ay] = c;
                            if (image.Inside(bx, by) && (thick == 1 || !image.IsSet(bx, by))) image[bx, by] = c;
                        }
            return image;
        }

        // From inside: the walls of it round the edge of the screen, ribs arching up them, stars it swallowed stuck in
        // them; open in the middle.
        public static PixelImage Belly(int wide, int high, int frame)
        {
            var image = new PixelImage(wide, high);
            float breath = 0.03f * MathF.Sin(frame / (float)BellyFrames * 2 * MathF.PI);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    float u = (x + 0.5f) / wide * 2 - 1, v = (y + 0.5f) / high * 2 - 1;
                    float r = MathF.Pow(MathF.Pow(Math.Abs(u), 2.6f) + MathF.Pow(Math.Abs(v), 2.6f), 1 / 2.6f);
                    float way = MathF.Atan2(v, u);
                    float fold = Smooth(MathF.Cos(way) * 3.5f + 20, MathF.Sin(way) * 3.5f + r * 4, 631);
                    float edge = 0.74f + breath + 0.09f * fold;
                    if (r < edge)
                    {
                        // The dark of it, thinner toward the middle, in a checker.
                        float dim = Math.Clamp((r - 0.42f) / 0.32f, 0, 1);
                        if (dim > 0 && (dim > 0.66f || (x + y) % 2 == 0)) image[x, y] = FleshDeep.WithAlpha((byte)(60 + 110 * dim));
                        continue;
                    }
                    float into = r - edge;
                    var c = into < 0.025f ? FleshLit : fold > 0.6f ? FleshLit.Mix(Flesh, 0.5f) : into < 0.2f ? Flesh : FleshDeep;
                    // Ribs: thick bows from the top and the bottom, lit on their inner side.
                    float rib = MathF.Abs(MathF.IEEERemainder(way + 0.12f, MathF.PI / 7));
                    if (into > 0.03f && rib < 0.05f) c = rib < 0.022f ? Rib : RibDim;
                    image[x, y] = c;
                }
            for (int i = 0; i < 26; i++)
            {
                float way = i * 2.39996f;
                float r = 0.92f + 0.35f * PixelNoise.Value(i, 1, 632);
                int x = (int)((MathF.Cos(way) * r + 1) / 2 * wide), y = (int)((MathF.Sin(way) * r + 1) / 2 * high);
                if (!image.Inside(x, y)) continue;
                bool lit = (i + frame) % 4 != 0;
                Spark(image, x, y, lit && i % 3 == 0 ? 2 : lit ? 1 : 0, lit ? i % 2 == 0 ? Glow : Pale : GlowDeep);
            }
            return image;
        }
    }
}
