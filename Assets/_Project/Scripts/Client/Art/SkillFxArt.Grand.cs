using System;

namespace Game.Client
{
    // The widest pieces of the players' effects (Docs/PlayerMotion.md 4), for every class: one of these is light, cloud
    // or a wave as large as the screen, for the price of one sprite. They are drawn soft by a pattern in steps, never by a
    // smooth fade, so they stay pixel art. Sizes go in wide steps: a growing wave makes few pictures.
    static partial class SkillFxArt
    {
        // The widest a piece may be: a phone's long side at the game's zoom is some 400 to 480 pixels.
        public const int Widest = 448;

        // A wide piece's size, in steps of eight below 160, sixteen to 256 and thirty-two above: each size is a picture to
        // draw and keep, and at that width a wave opens so fast that no eye counts its steps.
        public static int Wide(float diameter)
        {
            int step = diameter < 160 ? 8 : diameter < 256 ? 16 : 32;
            return Math.Clamp(step * (int)Math.Round(diameter / step), 8, Widest);
        }

        // A veil's colour: frames 0 to 3 the ramp's, dark to core, 4 its night (the ramp's darkest, sunk).
        public static Rgba VeilColour(FxRamp ramp, int frame)
        {
            if (frame < 4) return Ramp(ramp)[frame & 3];
            var dark = Ramp5(ramp)[4];
            return new Rgba((byte)(dark.R * 0.3f), (byte)(dark.G * 0.22f), (byte)(dark.B * 0.42f));
        }

        // One pixel at a strength from nought to one, in six steps run together by the pattern.
        internal static void Soft(PixelImage image, int x, int y, Rgba colour, float level)
        {
            if (level <= 0 || x < 0 || y < 0 || x >= image.Width || y >= image.Height) return;
            float steps = Math.Min(1, level) * 6;
            int step = Math.Min(6, (int)steps + (Thin(x, y, steps - (int)steps) ? 1 : 0));
            if (step > 0) image[x, y] = A(colour, step * 255 / 6);
        }

        // Which of the five colours by how far from the heart (0 to 1), the borders run together by the pattern.
        internal static Rgba Shade5(Rgba[] r, float dim, int x, int y)
        {
            float at = Math.Max(0, dim) * 5;
            int i = (int)at + (Thin(x, y, (at - (int)at) * 1.3f - 0.3f) ? 1 : 0);
            return r[Math.Min(4, i)];
        }

        // Soft light round a point, size its diameter: frame 0 round, 1 lying on the floor (half as tall), 2 with an empty heart.
        static PixelImage Halo(Rgba[] r, int diameter, int frame)
        {
            int tall = frame == 1 ? diameter / 2 : diameter;
            var image = new PixelImage(diameter, tall);
            for (int y = 0; y < tall; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = (x + 0.5f) / diameter * 2 - 1, v = (y + 0.5f) / tall * 2 - 1, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    float level = (1 - far) * (1 - far) * 1.15f;
                    if (frame == 2) level *= Math.Min(1, far * far * 5);
                    Soft(image, x, y, Shade5(r, far * 0.95f, x, y), level);
                }
            }
            return image;
        }

        // Spikes of light thrown out from a point, size their span: frames 0 to 3 four throws, +4 thin and going out.
        static PixelImage Rays(Rgba[] r, int size, int frame)
        {
            var image = new PixelImage(size, size);
            bool thin = (frame & 4) != 0;
            int variant = frame & 3, count = 14 + size / 40;
            float centre = size / 2f;
            for (int i = 0; i < count; i++)
            {
                double angle = (i + 0.7 * Noise(i, variant, 201)) / count * Math.PI * 2;
                float length = centre * (0.42f + 0.58f * Noise(i, variant, 202) * Noise(i, variant, 203) + (i % 4 == 0 ? 0.3f : 0));
                length = Math.Min(centre - 1, length);
                float wide = (thin ? 0.018f : 0.045f) * size * (0.5f + 0.7f * Noise(i, variant, 204)) + 0.5f;
                float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle), near = thin ? length * 0.35f : 0;
                for (float d = near; d < length; d += 0.6f)
                {
                    float k = d / length, half = wide * (thin ? (float)Math.Sin(Math.PI * (d - near) / (length - near)) : (1 - k) * Math.Min(1, 0.3f + k * 5));
                    for (float s = -half; s <= half; s += 0.6f)
                    {
                        int x = (int)(centre + cos * d - sin * s), y = (int)(centre + sin * d + cos * s);
                        float across = half < 0.7f ? 0 : Math.Abs(s) / half;
                        if (x < 0 || y < 0 || x >= size || y >= size) continue;
                        Soft(image, x, y, r[across < 0.35f && k < 0.75f ? 0 : across < 0.7f ? 1 : 2], thin ? 0.9f : 1.25f - 0.75f * k - 0.3f * across);
                    }
                }
            }
            return image;
        }

        // A great wave seen from above, size its diameter: a bright rim and a broad comb of light behind it. Frames 0 to 3 as it spends itself.
        static PixelImage Wave(Rgba[] r, int diameter, int frame)
        {
            frame = Math.Clamp(frame, 0, 3);
            var image = new PixelImage(diameter, diameter);
            float R = diameter / 2f - 0.5f, thick = Math.Max(5, R * (0.34f - 0.04f * frame));
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float u = x + 0.5f - diameter / 2f, v = y + 0.5f - diameter / 2f, depth = R - (float)Math.Sqrt(u * u + v * v);
                    if (depth < 0 || depth > thick) continue;
                    // Each narrow slice of the ring reaches in a different way.
                    int slice = (int)(Math.Atan2(v, u) / (Math.PI * 2) * R * 2.2 + 4000);
                    float comb = 0.45f + 0.55f * Noise(slice, diameter / 16, 205), across = depth / (thick * comb);
                    if (across > 1) continue;
                    if (depth < 2.6f - 0.5f * frame)
                    {
                        if (frame < 2 || Noise(slice / 3, frame, 206) > 0.25f * (frame - 1)) image[x, y] = r[depth < 1.3f ? 0 : 1];
                        continue;
                    }
                    Soft(image, x, y, Shade5(r, 0.2f + across * 0.8f, x, y), (1 - across) * (0.85f - 0.2f * frame));
                }
            }
            return image;
        }

        // A column of light standing on its round foot: size its width, frame from PillarFrame.
        public static int PillarFrame(float height, int worn, int variant = 0) => Math.Clamp((int)Math.Round(height / 8), 2, 63) + 64 * Math.Clamp(worn, 0, 3) + 256 * (variant & 1);

        static PixelImage Pillar(Rgba[] r, int width, int frame)
        {
            int tall = (frame & 63) * 8, worn = frame >> 6 & 3, variant = frame >> 8 & 1;
            var image = new PixelImage(width, tall);
            float middle = width / 2f, half = middle * (1 - 0.24f * worn), foot = Math.Min(tall / 2f, middle * 0.5f);
            for (int y = 0; y < tall; y++)
            {
                float up = tall - (y + 0.5f), top = (y + 0.5f) / tall;
                float now = up < foot ? half * (float)Math.Sqrt(Math.Max(0, 1 - (1 - up / foot) * (1 - up / foot))) : half;
                for (int x = 0; x < width; x++)
                {
                    float off = x + 0.5f - middle, across = Math.Abs(off) / Math.Max(1, now);
                    if (across >= 1) continue;
                    float grain = Noise(x / 2, variant, 207) * 0.6f + Noise(x, y / 24 + variant * 9, 208) * 0.4f;
                    float level = (across < 0.3f ? 1.1f : 1.1f - (across - 0.3f) * 1.35f) - 0.22f * worn * (0.4f + grain) - 0.25f * grain * across;
                    level *= Math.Min(1, top * 7);
                    Soft(image, x, y, Shade5(r, across * 0.9f + 0.12f * grain + 0.1f * worn - 0.12f, x, y), level);
                }
            }
            return image;
        }

        // A bank of cloud, smoke or dust, size its width (it is six tenths as tall): lumps lit from the upper left. Frame: which of
        // four, how worn (0 to 3) and whether light burns within it.
        public static int BillowFrame(int variant, int worn, bool lit = false) => (variant & 3) + 4 * Math.Clamp(worn, 0, 3) + (lit ? 16 : 0);

        static PixelImage Billow(Rgba[] r, int width, int frame)
        {
            int variant = frame & 3, worn = frame >> 2 & 3, tall = width * 6 / 10, count = 18 + width / 16;
            bool lit = (frame & 16) != 0;
            var image = new PixelImage(width, tall);
            var lump = new (float X, float Y, float R)[count];
            // Big lumps behind along the crown, small ones in front and below: a heap, not a row.
            for (int i = 0; i < count; i++)
            {
                bool back = i < count / 3;
                int row = back ? i : i - count / 3, all = back ? count / 3 : count - count / 3;
                float along = (row + 0.2f + 0.6f * Noise(i, variant, 215)) / all * 2 - 1, crown = (float)Math.Sqrt(Math.Max(0, 1 - along * along));
                float size = tall * (back ? 0.17f + 0.17f * crown : 0.1f + 0.11f * crown) * (0.8f + 0.45f * Noise(i, variant, 211));
                float high = back ? 0.52f - 0.2f * crown : 0.6f + 0.26f * crown * (Noise(i, variant, 212) * 1.7f - 0.75f);
                lump[i] = (width / 2f + along * (width / 2f - size), Math.Clamp(tall * high, size, tall - size), size);
            }
            for (int y = 0; y < tall; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float high = -1, nx = 0, ny = 0, inside = 0;
                    foreach (var one in lump)
                    {
                        float u = (x + 0.5f - one.X) / one.R, v = (y + 0.5f - one.Y) / one.R, far = u * u + v * v;
                        if (far >= 1) continue;
                        float up = (float)Math.Sqrt(1 - far);
                        inside = Math.Max(inside, up);
                        up = up * one.R + one.Y * 0.9f;
                        if (up > high) { high = up; nx = u; ny = v; }
                    }
                    if (high < 0) continue;
                    if (worn > 0 && PixelNoise.Value(x / 3, y / 3, 213 + variant) * 0.7f + PixelNoise.Value(x, y, 214) * 0.3f < worn * 0.2f + 0.25f * (1 - inside)) continue;
                    float light = 0.5f - 0.32f * nx - 0.5f * ny;
                    if (lit)
                    {
                        float u = (x + 0.5f) / width * 2 - 1, v = (y + 0.5f) / tall * 2 - 1.1f;
                        light = light * 0.6f + 0.95f * Math.Max(0, 1 - (float)Math.Sqrt(u * u + v * v) * 1.15f);
                    }
                    Soft(image, x, y, Shade5(r, 0.98f - light * (lit ? 0.95f : 0.72f), x, y), Math.Min(1, inside * 2.4f) * (0.95f - 0.12f * worn));
                }
            }
            return image;
        }

        // Dozens of bits in one picture, size its diameter: motes, upright streaks, shards, or streaks flying outward.
        public const int Motes = 0, Falling = 4, Shards = 8, Outward = 12;

        static PixelImage Field(Rgba[] r, int diameter, int frame)
        {
            int kind = frame & 12, variant = frame & 3, count = Math.Min(170, 12 + diameter * diameter / (kind == Motes ? 260 : 420));
            var image = new PixelImage(diameter, diameter);
            void Dot(int x, int y, int shade) { if (x >= 0 && y >= 0 && x < diameter && y < diameter) image[x, y] = r[shade]; }
            for (int i = 0; i < count; i++)
            {
                double angle = Noise(i, variant, 221) * Math.PI * 2;
                float far = diameter / 2f * (kind == Outward ? 0.3f + 0.65f * Noise(i, variant, 222) : 0.97f * (float)Math.Sqrt(Noise(i, variant, 222)));
                int x = (int)(diameter / 2f + Math.Cos(angle) * far), y = (int)(diameter / 2f + Math.Sin(angle) * far), shade = (int)(Noise(i, variant, 223) * 3);
                float big = Noise(i, variant, 224);
                if (kind == Motes)
                {
                    Dot(x, y, shade);
                    if (big > 0.55f) { Dot(x + 1, y, shade); Dot(x, y + 1, shade); Dot(x + 1, y + 1, shade + 1); }
                    if (big > 0.9f) { Dot(x - 1, y, shade + 1); Dot(x, y - 1, shade + 1); Dot(x + 2, y, shade + 1); Dot(x, y + 2, shade + 1); }
                }
                else if (kind == Falling)
                {
                    int length = 4 + (int)(big * 12);
                    for (int k = 0; k < length; k++) Dot(x, y - k, Math.Min(4, shade + k * 3 / length));
                }
                else if (kind == Shards)
                {
                    int reach = 1 + (int)(big * 3);
                    float lean = Noise(i, variant, 225) * 2 - 1;
                    for (int k = -reach; k <= reach; k++)
                        for (int w = 0; w <= (reach - Math.Abs(k)) / 2; w++) Dot(x + w + (int)(k * lean), y + k, w == 0 ? shade : shade + 1);
                }
                else
                {
                    int length = 3 + (int)(big * 14);
                    for (int k = 0; k < length; k++) Dot((int)(x - Math.Cos(angle) * k), (int)(y - Math.Sin(angle) * k), Math.Min(4, shade + k * 3 / length));
                }
            }
            return image;
        }

        // A class's own great shape (a castle, a god in the clouds), drawn in a file of the class's own, SkillFxArt.New.<Class>.cs, so
        // no two classes touch the same lines. Size and frame mean what the class says; leave image null for nothing.
        static PixelImage Own(FxShape shape, Rgba[] r, int size, int frame)
        {
            PixelImage image = null;
            switch (shape)
            {
                case FxShape.OfWarrior: WarriorArt(ref image, r, size, frame); break;
                case FxShape.OfFireMage: FireMageArt(ref image, r, size, frame); break;
                case FxShape.OfArcher: ArcherArt(ref image, r, size, frame); break;
                case FxShape.OfPriest: PriestArt(ref image, r, size, frame); break;
                case FxShape.OfSummoner: SummonerArt(ref image, r, size, frame); break;
                case FxShape.OfStormCaller: StormCallerArt(ref image, r, size, frame); break;
                case FxShape.OfCryomancer: CryomancerArt(ref image, r, size, frame); break;
                case FxShape.OfBerserker: BerserkerArt(ref image, r, size, frame); break;
                case FxShape.OfRogue: RogueArt(ref image, r, size, frame); break;
                case FxShape.OfSamurai: SamuraiArt(ref image, r, size, frame); break;
                case FxShape.OfNecromancer: NecromancerArt(ref image, r, size, frame); break;
                case FxShape.OfDruid: DruidArt(ref image, r, size, frame); break;
                case FxShape.OfMonk: MonkArt(ref image, r, size, frame); break;
                case FxShape.OfWarden: WardenArt(ref image, r, size, frame); break;
                case FxShape.OfBard: BardArt(ref image, r, size, frame); break;
                case FxShape.OfChronomancer: ChronomancerArt(ref image, r, size, frame); break;
                case FxShape.OfGunner: GunnerArt(ref image, r, size, frame); break;
                case FxShape.OfHunter: HunterArt(ref image, r, size, frame); break;
                case FxShape.OfAlchemist: AlchemistArt(ref image, r, size, frame); break;
                case FxShape.OfArtillery: ArtilleryArt(ref image, r, size, frame); break;
            }
            return image;
        }

        static partial void WarriorArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void FireMageArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void ArcherArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void PriestArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void SummonerArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void StormCallerArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void CryomancerArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void BerserkerArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void RogueArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void SamuraiArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void NecromancerArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void DruidArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void MonkArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void WardenArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void BardArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void ChronomancerArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void GunnerArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void HunterArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void AlchemistArt(ref PixelImage image, Rgba[] r, int size, int frame);
        static partial void ArtilleryArt(ref PixelImage image, Rgba[] r, int size, int frame);
    }
}
