using System;

namespace Game.Client
{
    // The plague marshal's rats and what stands on its ground: a small rat, a heap of them, one lying dead in the
    // spores, the caps the flood parts round, the planted banner.
    static partial class PlagueMarshalArt
    {
        static readonly System.Collections.Generic.Dictionary<char, Rgba> RatColors = new System.Collections.Generic.Dictionary<char, Rgba>
        {
            ['k'] = Ink, ['1'] = Fur[1], ['2'] = Fur[2], ['3'] = Fur[3], ['4'] = Fur[4], ['p'] = new Rgba(196, 120, 104), ['t'] = new Rgba(150, 84, 72), ['e'] = new Rgba(255, 84, 48), ['g'] = Rot[3],
        };

        // Running right, four frames.
        static readonly string[][] SmallRats =
        {
            new[] { ".......kk.kk..", "..kkkkk33kpk..", ".k2233332222k.", "t1122g222223ek", "tk11112221k22p", ".kk1k.kk1k.kk.", ".kp...kp......" },
            new[] { ".......kk.kk..", "..kkkkk33kpk..", "tk2233332222k.", "t1122g222223ek", ".k11112221k22p", "..k1k.k1k..kk.", "..kpk.kpk....." },
            new[] { "t......kk.kk..", "t.kkkkk33kpk..", ".k2233332222k.", ".1122g222223ek", ".k11112221k22p", "..kk1k..k1kkk.", "....kp...kp..." },
            new[] { ".......kk.kk..", "t.kkkkk33kpk..", "tk2233332222k.", ".1122g222223ek", ".k11112221k22p", "..k1k.k1k..kk.", ".kp.k..kp....." },
        };

        static readonly PixelImage[] _smallRats = new PixelImage[8];

        public static PixelImage SmallRat(int frame, bool left = false)
        {
            int i = (frame & 3) + (left ? 4 : 0);
            return _smallRats[i] ??= left ? SmallRat(frame).FlippedX() : PixelImage.FromRows(RatColors, SmallRats[frame & 3]);
        }

        // The scrap of the armour a heap runs under, by its number.
        public const int HeapFrames = 6;

        // A heap of rats climbing over one another, one of the plates on top; the copy has the helm, beak and all.
        // Winding up it draws together and stands taller, the eyes lit.
        public static PixelImage Heap(int number, bool helm, int frame, bool aimed)
        {
            const int W = 52, H = 46;
            var image = new PixelImage(W, H);
            float high = aimed ? 26 : 20, wide = aimed ? 17 : 21;
            int ground = H - 5;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - W / 2) / (wide - 3), dy = (ground - y) / (high - 3);
                    if (dy < 0 || dx * dx + dy * dy > 1) continue;
                    float l = 0.3f - dx * 0.2f + dy * 0.2f;
                    image[x, y] = FurAt(dx * 6, dy * 2.4f, l, 201 + number * 7 + frame);
                }
            // Rats over the mound, going round it: those behind first.
            for (int k = 0; k < 15; k++)
            {
                float turn = (k * 0.618f + number * 0.37f) % 1, layer = k / 15f;
                float round = (turn + frame / (float)HeapFrames * (k % 2 == 0 ? 0.16f : -0.16f)) * 6.2832f;
                float up = 1 - layer;
                int x = (int)(W / 2 + Cos(round) * wide * (0.35f + 0.6f * layer) - 7), y = (int)(ground - 6 - up * (high - 6) + Sin(round) * 2);
                image.Draw(SmallRat((frame + k) & 3, k % 2 != 0), x, y);
            }
            int bob = (frame & 1) + (aimed ? 1 : 0), top = ground - (int)high - 2 - bob;
            if (helm)
            {
                var head = HelmPicture(aimed);
                image.Draw(head, W / 2 - head.Width / 2 + 4, Math.Max(0, top - 5));
            }
            else Scrap(image, number, W / 2, top + 3);
            return image.Outlined(Ink);
        }

        // A plate of the armour carried along: a shoulder, a gauntlet, a knee, the breastplate's half.
        static void Scrap(PixelImage image, int number, int x, int y)
        {
            for (int dy = -5; dy <= 6; dy++)
                for (int dx = -9; dx <= 9; dx++)
                {
                    bool inside = (number & 3) switch
                    {
                        0 => dx * dx / 64f + dy * dy / 30f < 1 && dy < 4,
                        1 => Math.Abs(dy) < 4 - Math.Abs(dx) * 0.16f && Math.Abs(dx) < 9,
                        2 => dx * dx + dy * dy < 30,
                        _ => Math.Abs(dx) < 8 - Math.Max(0, dy) * 0.5f && dy > -5,
                    };
                    if (!inside || !image.Inside(x + dx, y + dy)) continue;
                    float l = 0.62f - dx * 0.03f - dy * 0.06f;
                    bool seam = (number & 3) == 1 ? dx == 3 || dx == -2 : dy == 2;
                    image[x + dx, y + dy] = seam ? Brass[0] : PixelNoise.Value(dx + 9, dy + 9, number) > 0.93f ? Rust[3] : Tone(Brass, l);
                }
        }

        static readonly PixelImage[] _helms = new PixelImage[3];

        // The helm by itself, from its right: on the copy, or left on the ground at the end.
        public static PixelImage HelmPicture(bool lit, bool empty = false)
        {
            int i = empty ? 2 : lit ? 1 : 0;
            if (_helms[i] != null) return _helms[i];
            var s = new Sheet(BossView.FrontSide);
            Head(s, new V3(0, 0, 12), new V3(1, 0, empty ? -0.1f : 0).One, lit ? 0.7f : 0, empty ? -1 : 1, lit ? 3 : 1, 0.05f);
            var whole = Inked(s);
            int x0 = Width, y0 = Height, x1 = 0, y1 = 0;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (whole.IsSet(x, y)) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            var image = new PixelImage(x1 - x0 + 1, y1 - y0 + 1);
            image.Draw(whole, -x0, -y0);
            return _helms[i] = image;
        }

        // A rat on its back in the spores: mushrooms grow out of it until it gets up (0 to 1).
        public static PixelImage Carrion(float risen, int frame)
        {
            var image = new PixelImage(30, 24);
            for (int y = 14; y < 23; y++)
                for (int x = 2; x < 28; x++)
                {
                    float dx = (x - 15) / 13f, dy = (y - 18.5f) / 4.4f;
                    if (dx * dx + dy * dy < 1 - 0.3f * PixelNoise.Value(x / 2, y / 2, 5)) image[x, y] = Tone(Rot, 0.12f + 0.4f * risen * PixelNoise.Value(x, y, 6 + frame));
                }
            var rat = SmallRat(1);
            int twitch = risen > 0.6f && (frame & 1) == 0 ? 1 : 0;
            for (int y = 0; y < rat.Height; y++)
                for (int x = 0; x < rat.Width; x++)
                    if (rat.IsSet(x, y)) image[8 + x + twitch, 19 - y] = risen > 0.75f && y == 3 && x == 12 ? Rot[4] : rat[x, y];
            for (int k = 0; k < 4; k++)
            {
                float grown = Clamp01(risen * 1.6f - k * 0.2f);
                if (grown <= 0) continue;
                int x = 9 + k * 4, tall = 2 + (int)(grown * (4 + (k * 7) % 4));
                for (int h = 0; h < tall; h++) image[x, 14 - h] = Brass[3];
                int cap = 1 + (int)(grown * 1.6f);
                for (int dx = -cap; dx <= cap; dx++) for (int dy = 0; dy < 2; dy++) if (Math.Abs(dx) < cap || dy == 1) image[x + dx, 13 - tall + dy] = Rot[dy == 0 ? 4 : 3];
            }
            return image.Outlined(Ink);
        }

        // A great cap, taller than a player's shoulder: lit while a wave's gap is to run over it, dull when it is done,
        // broken down to the stalk when it is trampled.
        public static PixelImage Cap(int number, bool lit, int frame, bool wilted)
        {
            const int W = 46, H = 46;
            var image = new PixelImage(W, H);
            float pulse = lit ? 0.12f * Sin(frame * 1.0472f) : 0;
            int ground = H - 3, top = wilted ? 22 : 8;
            float mid = W / 2f;
            for (int y = top + 8; y <= ground; y++)
            {
                float t = (y - top) / (float)(ground - top), half = 3.6f + t * t * 3.4f;
                for (int x = (int)(mid - half); x <= mid + half; x++)
                {
                    float c = (x - mid) / half, n = PixelNoise.Value(x / 2, y / 3, 11 + number);
                    image[x, y] = n < 0.12f ? Tone(Rot, 0.4f - c * 0.2f) : Tone(Brass, 0.62f - c * 0.34f - (y < top + 15 ? 0.3f : 0) + (n - 0.5f) * 0.1f);
                }
            }
            float rx = 19, ry = wilted ? 8 : 13;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - mid) / rx, dy = (y - (top + ry)) / ry;
                    float rim = 1 - dx * dx;
                    if (rim <= 0) continue;
                    if (dy <= 0.12f * rim && dx * dx + dy * dy <= 1)
                    {
                        float l = 0.52f - dx * 0.24f - dy * 0.3f + pulse;
                        // Spots.
                        float sx = dx * 3.1f + number * 0.7f, sy = dy * 2.6f, fx = sx - (float)Math.Floor(sx) - 0.5f, fy = sy - (float)Math.Floor(sy) - 0.5f;
                        bool spot = fx * fx + fy * fy < 0.07f;
                        image[x, y] = lit ? spot ? Rot[4] : Tone(Rot, l + 0.12f) : spot ? Tone(Brass, l) : Tone(Hide, l - 0.18f);
                    }
                    else if (dy > 0 && dy < 0.3f * rim + 0.1f) image[x, y] = lit ? (x & 1) == 0 ? Rot[3] : Rot[2] : (x & 1) == 0 ? Hide[1] : Hide[0];
                }
            if (lit)
                for (int k = 0; k < 7; k++)
                {
                    // Motes going up off it.
                    float t = (PixelNoise.Value(k, 5, number) + frame / 6f) % 1;
                    int x = (int)(4 + PixelNoise.Value(k, 6, number) * 38), y = (int)(top + 10 - t * 16);
                    if (image.Inside(x, y) && !image.IsSet(x, y)) image[x, y] = Rot[4].WithAlpha((int)(230 * (1 - t)));
                }
            return Rimmed(image);
        }

        // An ink line round what is solid only.
        static PixelImage Rimmed(PixelImage image)
        {
            var solid = image.Copy();
            for (int y = 0; y < image.Height; y++) for (int x = 0; x < image.Width; x++) if (solid[x, y].A < 255) solid[x, y] = Rgba.Clear;
            solid = solid.Outlined(Ink);
            for (int y = 0; y < image.Height; y++) for (int x = 0; x < image.Width; x++) if (!solid.IsSet(x, y)) solid[x, y] = image[x, y];
            return solid;
        }

        // A small mushroom of the floor as it withers: whole, paling, sagging, gone to a smear.
        static readonly string[][] Withers =
        {
            new[] { ".kkkkk.", "kgg4ggk", "kg4gggk", ".kkkkk.", "..k4k..", "..k3k..", "..kkk.." },
            new[] { ".......", ".kkkkk.", "k4gg22k", "kg2222k", ".kk4kk.", "..k3k..", "..kkk.." },
            new[] { ".......", ".......", ".kkkk..", "k2g22k.", "k2222kk", ".kk32k.", "...kkk." },
            new[] { ".......", ".......", ".......", ".......", ".kkkk..", "k1221k.", ".kk1kkk" },
            new[] { ".......", ".......", ".......", ".......", ".......", "..kk...", ".k11kk." },
        };

        public static PixelImage Withering(int step) => PixelImage.FromRows(RatColors, Withers[Math.Max(0, Math.Min(4, step))]);

        // What is left of its banner (the material's icon): a torn green cloth on a broken brass pole, spores on it.
        static readonly string[] BannerRag =
        {
            ".kkk............",
            "kbBbk...........",
            "kBbkkkkkkkk.....",
            ".kbkgg4ggggkkk..",
            ".kBkg44gg3gg3gk.",
            ".kbkgg3kkgg33gk.",
            ".kBkg3kwwkg33k..",
            ".kbkggkwkkg3gk..",
            ".kBkg3gkkg33gk..",
            ".kbk33g3g3k33k..",
            ".kBk3k3g3kk3k...",
            ".kbkk.k3k..kk...",
            ".kBk...k........",
            ".kbk............",
            ".kk.............",
        };

        public static PixelImage BannerScrap() => PixelImage.FromRows(new System.Collections.Generic.Dictionary<char, Rgba>
        {
            ['k'] = Rgba.Hex("#1C1A10"), ['b'] = Rgba.Hex("#8A6A2C"), ['B'] = Rgba.Hex("#C89A48"), ['4'] = Rgba.Hex("#C8DC6A"), ['g'] = Rgba.Hex("#7FA03A"), ['3'] = Rgba.Hex("#56702A"), ['w'] = Rgba.Hex("#E4DDC0"),
        }, BannerRag);

        public const int BannerFrames = 8;

        // Its banner in the ground: the shaft of a spear, the rotten cloth over it, rats' tails for tassels.
        public static PixelImage BannerStand(int frame)
        {
            const int W = 48, H = 84;
            var image = new PixelImage(W, H);
            int pole = 12, ground = H - 4;
            for (int y = 6; y <= ground; y++) for (int x = 0; x < 3; x++) image[pole + x, y] = Tone(Hide, 0.62f - x * 0.22f + (y % 11 == 0 ? 0.25f : 0));
            for (int x = 4; x < 40; x++) for (int y = 0; y < 2; y++) image[x, 13 + y] = Tone(Rust, 0.66f - y * 0.3f);
            for (int t = 0; t < 12; t++)
            {
                int half = t < 8 ? (int)(1 + t * 0.45f) : 3 - (t - 8);
                for (int x = -half; x <= half; x++) image[pole + 1 + x, 1 + t] = x == 0 ? Rust[1] : Tone(Rust, x < 0 ? 0.75f : 0.5f);
            }
            float beat = frame / (float)BannerFrames * 6.2832f;
            for (int v = 0; v < 48; v++)
                for (int u = 0; u < 28; u++)
                {
                    if (v > 45 - 9 * PixelNoise.Value(u / 4, 2, 67)) continue;
                    if (PixelNoise.Value(u / 3, v / 3, 68) > 0.955f) continue;
                    float wave = Sin(v * 0.16f - beat + u * 0.12f);
                    int x = pole - 1 + u + (int)Math.Round(wave * v * 0.05f), y = 15 + v;
                    if (image.Inside(x, y)) image[x, y] = FlagAt(u * 0.78f, v * 0.66f, 0.52f + wave * 0.18f);
                }
            for (int k = 0; k < 14; k++)
            {
                // The ground burst and grown over where it stands.
                int x = pole - 9 + k * 2;
                for (int y = ground - (int)(PixelNoise.Value(k, 1, 77) * 5); y <= ground + 1; y++) image[x, y] = image[x + 1, y] = Tone(Rot, PixelNoise.Value(x, y, 78));
            }
            return image.Outlined(Ink);
        }
    }
}
