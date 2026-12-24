using System;

namespace Game.Client
{
    // The apostle's light and what stands in it (Docs/BossPersonality.md): the great black feathers its marks are, the
    // rays a lantern throws, the plain shade a feather lays on the floor at all times, and the faint light behind its own
    // back.
    static partial class FallenApostleArt
    {
        static readonly Rgba PlumeRim = new Rgba(150, 118, 232);
        static readonly Rgba RayGold = new Rgba(255, 222, 150);

        // One feather as long and as wide as the mark it falls on, lying along +x, its point to the right: a thick shaft,
        // barbs laid back from it in bands, the vane parted here and there, its edge lit violet so that it reads on the
        // dark floor.
        public static PixelImage GreatPlume(int length, int width)
        {
            length = Math.Max(24, length);
            width = Math.Max(9, width | 1);
            var image = new PixelImage(length, width);
            int mid = width / 2;
            float half = width / 2f;
            var on = new bool[length, width];
            for (int x = 0; x < length; x++)
            {
                float u = (x + 0.5f) / length;
                // Bare at the quill, full for most of the way, drawn in to the point; the lower side a little narrower.
                float full = u < 0.07f ? 0 : (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(Math.Min(1, (u - 0.07f) / 0.93f), 0.8f)), 0.45f);
                for (int y = 0; y < width; y++)
                {
                    int v = y - mid, far = Math.Abs(v);
                    if (far <= (u < 0.5f ? 1 : 0)) { on[x, y] = true; continue; }
                    if (far > full * half * (v > 0 ? 0.84f : 1)) continue;
                    // Where the vane has parted: a slit slanting back from the edge.
                    int barb = x + far * 2, slit = barb / 23;
                    if (barb % 23 < 2 && far > half * (0.35f + 0.4f * PixelNoise.Value(slit, v > 0 ? 1 : 0, 71))) continue;
                    on[x, y] = true;
                }
            }
            for (int y = 0; y < width; y++)
                for (int x = 0; x < length; x++)
                {
                    if (!on[x, y]) continue;
                    int v = y - mid, far = Math.Abs(v);
                    float u = (x + 0.5f) / length;
                    if (far <= (u < 0.5f ? 1 : 0)) { image[x, y] = v < 0 ? Rgba.White.Mix(Lilac, 0.35f) : v == 0 ? BlackVane[3] : BlackVane[2]; continue; }
                    bool edge = x == 0 || y == 0 || x == length - 1 || y == width - 1 || !on[x - 1, y] || !on[x + 1, y] || !on[x, y - 1] || !on[x, y + 1];
                    int band = (x + far * 2) % 9;
                    image[x, y] = edge ? PlumeRim : band == 0 ? BlackVane[0] : band < 3 && v < 0 ? BlackVane[2] : v < 0 || band < 4 ? BlackVane[1] : BlackVane[0];
                }
            return image;
        }

        // A straight ray, thin at the lantern (left) and opening a little toward its far end, where it breaks up.
        public const int RayTall = 9;
        public static PixelImage Ray(int length)
        {
            var image = new PixelImage(length, RayTall);
            for (int x = 0; x < length; x++)
            {
                float u = x / (float)(length - 1), wide = 0.6f + 3.2f * u;
                for (int y = 0; y < RayTall; y++)
                {
                    float off = Math.Abs(y - RayTall / 2);
                    if (off > wide) continue;
                    if (u > 0.72f && PixelNoise.Value(x, y, 83) < (u - 0.72f) * 3) continue;
                    image[x, y] = off < 0.6f + u ? Rgba.White.WithAlpha(235) : RayGold.WithAlpha((int)(190 * (1 - 0.5f * u)));
                }
            }
            return image;
        }

        // The shade a standing feather has at all times: the shape of the one under a beam, plain and dark, with nothing
        // round it. Which way it lies is where to stand when the light comes.
        public static PixelImage SoftShade()
        {
            var image = new PixelImage(ShadeLength, ShadeTall);
            float m = (ShadeTall - 1) / 2f;
            for (int y = 0; y < ShadeTall; y++)
                for (int x = 0; x < ShadeLength; x++)
                {
                    float u = (x + 0.5f) / ShadeLength, wide = m * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1, 0.12f + 0.84f * u)), 0.42), off = Math.Abs(y - m);
                    if (off > wide) continue;
                    // Thinner toward its end and its edge, in a checker rather than a blur.
                    if ((off > wide - 1.6f || u > 0.8f) && ((x + y) & 1) == 0) continue;
                    image[x, y] = new Rgba(8, 5, 24, off < 0.6f ? 190 : 150);
                }
            return image;
        }

        // What is left of its own light, behind its back: a thin broken ring and short rays from it.
        public const int NimbusSize = 73;
        public static PixelImage Nimbus(int step)
        {
            var image = new PixelImage(NimbusSize, NimbusSize);
            int mid = NimbusSize / 2;
            for (int y = 0; y < NimbusSize; y++)
                for (int x = 0; x < NimbusSize; x++)
                {
                    float dx = x - mid, dy = y - mid, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    double way = Math.Atan2(dy, dx) / (2 * Math.PI) * 24 + 24;
                    int spoke = (int)Math.Floor(way + 0.5) % 24;
                    float aside = (float)Math.Abs(way - Math.Floor(way + 0.5)) * r * 0.26f;
                    float far = (spoke % 2 == 0 ? 33 : 28) + ((spoke + step) % 3 == 0 ? 2 : 0);
                    if (Math.Abs(r - 23) < 0.8f && spoke % 6 != 5) image[x, y] = new Rgba(255, 240, 208, 210);
                    else if (r > 26 && r < far && aside < 0.75f) image[x, y] = new Rgba(226, 206, 255, (int)(190 * (far - r) / 8 + 40));
                    else if (r < 22 && ((x + y) & 1) == 0) image[x, y] = new Rgba(196, 176, 255, (int)(50 * r / 22));
                }
            return image;
        }
    }
}
