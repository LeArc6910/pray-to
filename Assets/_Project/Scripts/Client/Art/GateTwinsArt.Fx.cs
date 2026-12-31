namespace Game.Client
{
    // What the gate twins leave in the hall (Docs/EndgameBosses.md 2.3): the cord that binds them, the walls of ice
    // Frost raises, its mirrors, and the ghost left where one stood before the two changed places.
    static partial class GateTwinsArt
    {
        // ---- The bound cord: a strand of cold and a strand of fire twisted round each other. Laid end to end along
        // the line between the two (the tile repeats every CordWidth pixels; its middle row is the line), the strands
        // running along it over CordFrames frames. ----

        public const int CordWidth = 32;
        public const int CordHeight = 12;
        public const int CordFrames = 4;

        // strain: 0 slack and plain, to 1 drawn thin and white (about to break or to burn whoever touches it).
        public static PixelImage Cord(int frame, float strain = 0)
        {
            var image = new PixelImage(CordWidth, CordHeight);
            strain = Clamp01(strain);
            float turn = ((frame % CordFrames) + CordFrames) % CordFrames / (float)CordFrames * 2 * (float)System.Math.PI;
            // Drawn out it winds narrower and wider apart.
            float wide = 3.2f - 2 * strain, wound = strain > 0.5f ? 32 : 16;
            // The strand behind first, then the one in front, column by column.
            for (int pass = 0; pass < 2; pass++)
                for (int x = 0; x < CordWidth; x++)
                {
                    float angle = x / wound * 2 * (float)System.Math.PI - turn;
                    for (int strand = 0; strand < 2; strand++)
                    {
                        bool fire = strand == 1;
                        float a = angle + (fire ? (float)System.Math.PI : 0);
                        bool front = System.Math.Cos(a) >= 0;
                        if (front != (pass == 1)) continue;
                        float y = (CordHeight - 1) * 0.5f + (float)System.Math.Sin(a) * wide;
                        int row = Round(y);
                        var core = Bright(fire).Mix(Rgba.White, strain * 0.7f);
                        var plain = Plain(fire).Mix(Bright(fire), strain * 0.6f);
                        var deep = Deep(fire);
                        if (front)
                        {
                            image[x, row] = core;
                            if (image.Inside(x, row - 1)) image[x, row - 1] = plain;
                            if (image.Inside(x, row + 1)) image[x, row + 1] = plain.Mix(deep, 0.5f);
                        }
                        else
                        {
                            image[x, row] = plain.Mix(deep, 0.6f);
                            if (image.Inside(x, row + 1)) image[x, row + 1] = deep;
                        }
                    }
                }
            // Motes shed along it: ice off one strand, sparks off the other.
            for (int i = 0; i < 4; i++)
            {
                int x = (int)((PixelNoise.Hash(i, 0, 71) + (uint)(frame * 5)) % CordWidth);
                int y = i % 2 == 0 ? (int)(PixelNoise.Hash(i, frame, 73) % 2) : CordHeight - 1 - (int)(PixelNoise.Hash(i, frame, 73) % 2);
                if (image[x, y].A == 0) image[x, y] = Bright(i % 2 == 1).WithAlpha(200);
            }
            return image;
        }

        // ---- A cell of ice wall, seen from above: the pale top, the darker face toward the eye. 16 by 16, one floor
        // cell. variant picks one of four cuts of the facets; crack (0 to 1) is how near it is to breaking. ----

        public const int WallSize = 16;

        public static PixelImage IceWall(int variant, float crack = 0)
        {
            var image = new PixelImage(WallSize, WallSize);
            var top = new Rgba(196, 230, 248);
            var topLight = new Rgba(238, 249, 255);
            var topShade = new Rgba(150, 200, 232);
            var face = new Rgba(84, 140, 196);
            var faceDark = new Rgba(44, 86, 150);
            var edge = new Rgba(14, 30, 64);
            const int faceTop = 10;
            for (int y = 0; y < WallSize; y++)
                for (int x = 0; x < WallSize; x++)
                {
                    if (x == 0 || y == 0 || x == WallSize - 1 || y == WallSize - 1)
                    {
                        image[x, y] = edge;
                        continue;
                    }
                    if (y >= faceTop)
                    {
                        // The face: streaks running down it, darker to the floor.
                        float streak = PixelNoise.Value(x + variant * 11, 0, 83);
                        image[x, y] = (streak > 0.7f ? face.Mix(top, 0.45f) : streak < 0.25f ? faceDark : face).Mix(faceDark, (y - faceTop) / 7f);
                        continue;
                    }
                    // The top: facets cut by slanting lines, each its own shade.
                    int cut = ((x + y * 2 + variant * 5) / 6 + (x * 2 - y + 32 + variant * 3) / 7) % 3;
                    image[x, y] = cut == 0 ? top : cut == 1 ? topShade : top.Mix(topLight, 0.5f);
                    if (y == 1 || x == 1) image[x, y] = topLight;
                    if (y == faceTop - 1) image[x, y] = topLight;
                }
            // A glint or two.
            image[3 + variant % 4 * 2, 3] = Rgba.White;
            image[4 + variant % 4 * 2, 3] = Rgba.White;
            image[3 + variant % 4 * 2, 4] = Rgba.White;
            image[11 - variant % 3, 6] = Rgba.White;
            Cracks(image, crack, variant, 8, 6, 9);
            return image;
        }

        static void Cracks(PixelImage image, float crack, int salt, float ox, float oy, int reach)
        {
            if (crack <= 0.02f) return;
            var dark = new Rgba(20, 48, 100);
            for (int i = 0; i < 5; i++)
            {
                double angle = i * 1.3 + PixelNoise.Value(i, salt, 87) * 0.8;
                float x = ox, y = oy;
                int steps = (int)(Clamp01(crack) * (reach + 3));
                for (int s = 0; s < steps; s++)
                {
                    angle += (PixelNoise.Value(i * 7 + salt, s, 89) - 0.5) * 1.2;
                    x += (float)System.Math.Cos(angle);
                    y += (float)System.Math.Sin(angle);
                    int px = Round(x), py = Round(y);
                    if (px < 1 || py < 1 || px >= image.Width - 1 || py >= image.Height - 1 || image[px, py].A == 0) break;
                    image[px, py] = dark;
                    if (image.Inside(px + 1, py) && px + 1 < image.Width - 1 && s % 3 == 0) image[px + 1, py] = Rgba.White;
                }
            }
        }

        // ---- A cell of wall breaking: the block gone to shards thrown outward and falling, over t from 0 to 1.
        // 32 by 32, the cell in its middle (drawn 8 pixels out on every side). ----

        public const int WallBreakSize = 32;

        public static PixelImage IceWallBreak(float t, int variant = 0)
        {
            var image = new PixelImage(WallBreakSize, WallBreakSize);
            t = Clamp01(t);
            // The first instant: the whole block flashed white, split.
            if (t < 0.12f)
            {
                var block = IceWall(variant, 1);
                for (int y = 0; y < WallSize; y++)
                    for (int x = 0; x < WallSize; x++)
                        if (block[x, y].A > 0) image[x + 8, y + 8] = block[x, y].Mix(Rgba.White, 0.75f);
                return image;
            }
            float u = (t - 0.12f) / 0.88f;
            for (int i = 0; i < 22; i++)
            {
                float a = PixelNoise.Value(i, variant, 97), b = PixelNoise.Value(i, variant + 1, 97);
                double angle = i * 2.4 + a * 0.9;
                float far = (3 + 12 * b) * (float)System.Math.Sqrt(u) + 2;
                // Thrown up a little, then down.
                float drop = -5 * u * (1 - u) * 4 * (0.3f + b) + 7 * u * u;
                int x = Round(16 + (float)System.Math.Cos(angle) * far), y = Round(16 + (float)System.Math.Sin(angle) * far * 0.7f + drop);
                int size = i % 4 == 0 ? 3 : i % 2 == 0 ? 2 : 1;
                if (u > 0.6f) size = System.Math.Max(1, size - 1);
                int alpha = (int)(255 * (1 - System.Math.Max(0, u - 0.55f) / 0.45f));
                var light = (i % 3 == 0 ? new Rgba(240, 250, 255) : i % 3 == 1 ? new Rgba(170, 214, 240) : new Rgba(92, 148, 204)).WithAlpha(alpha);
                // A shard: a small slanted sliver.
                for (int k = 0; k < size; k++)
                {
                    image.Blend(x + k, y - k, light);
                    if (size > 1) image.Blend(x + k, y - k + 1, new Rgba(44, 86, 150, alpha));
                }
            }
            // The cold let out: a ring of mist widening on the floor.
            if (u < 0.7f)
            {
                float ring = 5 + 9 * u;
                for (int i = 0; i < 40; i++)
                {
                    double angle = i / 40.0 * 2 * System.Math.PI;
                    int x = Round(16 + (float)System.Math.Cos(angle) * ring), y = Round(20 + (float)System.Math.Sin(angle) * ring * 0.5f);
                    if (image.Inside(x, y) && image[x, y].A == 0 && i % 3 != 0) image[x, y] = new Rgba(200, 232, 250, (int)(150 * (1 - u / 0.7f)));
                }
            }
            return image;
        }

        // ---- An ice mirror: a tall pillar of clear ice with one polished face, standing on the floor. 24 by 40, its
        // foot at the middle of the bottom row but MirrorFloor. lit: the beam is in it (the face blazes, a halo round
        // it; frame makes it shimmer); otherwise it only glints now and then (frame). rise: 0 to 1 as it grows out of
        // the floor where the sword was planted. ----

        public const int MirrorWidth = 24;
        public const int MirrorHeight = 40;
        public const int MirrorFloor = 2;

        public static PixelImage Mirror(bool lit, int frame, float rise = 1)
        {
            var image = new PixelImage(MirrorWidth, MirrorHeight);
            rise = Clamp01(rise);
            int ground = MirrorHeight - MirrorFloor - 1;
            int tall = System.Math.Max(3, (int)(31 * rise));
            int peak = ground - tall;
            var edge = new Rgba(12, 28, 62);
            var sideDark = new Rgba(40, 84, 150);
            var side = new Rgba(84, 142, 200);
            var glass = new Rgba(150, 204, 238);
            var glassLight = new Rgba(214, 240, 252);
            for (int y = peak; y <= ground; y++)
            {
                // A pillar six-sided: cut to a point at the top, a little wider at the foot.
                int fromTop = y - peak;
                int half = System.Math.Min(6, 1 + fromTop / 2);
                if (ground - y < 2) half += 1;
                for (int x = -half; x <= half; x++)
                {
                    int px = MirrorWidth / 2 + x;
                    Rgba c;
                    if (x < -half + 2) c = side;
                    else if (x > half - 2) c = sideDark;
                    else
                    {
                        // The polished face: the hall's light sliding down it in slanted bands.
                        int band = ((x + y + frame) % 12 + 12) % 12;
                        c = band < 2 ? glassLight : band < 5 ? glass.Mix(glassLight, 0.4f) : glass;
                        if (lit) c = c.Mix(Rgba.White, 0.55f + 0.25f * (float)System.Math.Sin(frame * 1.3f + y * 0.5f));
                    }
                    if (fromTop < 2 && x == 0) c = glassLight;
                    image[px, y] = c;
                }
            }
            // Frost creeping out on the floor at its foot.
            for (int x = -9; x <= 9; x++)
            {
                int px = MirrorWidth / 2 + x;
                if (PixelNoise.Value(x, 0, 101) > 0.35f * (System.Math.Abs(x) / 9f) + 0.2f) image[px, ground + 1] = new Rgba(190, 226, 246, 200);
                if (System.Math.Abs(x) < 6 && image[px, ground].A == 0) image[px, ground] = new Rgba(214, 240, 252, 220);
            }
            Outline(image, edge);
            if (lit)
            {
                Halo(image, new Rgba(170, 228, 255), 3, 0.8f);
                // A star of light at the heart of the face.
                int cx = MirrorWidth / 2, cy = peak + tall / 2;
                for (int k = -4; k <= 4; k++)
                {
                    if (image.Inside(cx + k, cy)) image[cx + k, cy] = Rgba.White;
                    if (image.Inside(cx, cy + k)) image[cx, cy + k] = Rgba.White;
                }
            }
            else if (rise >= 1 && frame % 8 < 2)
            {
                int gy = peak + 6 + frame / 8 % 3 * 6;
                image[MirrorWidth / 2 - 1, gy] = Rgba.White;
                image[MirrorWidth / 2, gy - 1] = Rgba.White;
            }
            return image;
        }

        // ---- The ghost left where a twin stood before the step: its shape in its own light, torn into bands that
        // drift apart and thin out over t from 0 to 1. The same size and footing as Draw; faces right. ----

        public static PixelImage StepGhost(BossView view, bool ember, float t)
        {
            t = Clamp01(t);
            var body = Draw(view, GateTwinsPose.StepFade, FramesOf(GateTwinsPose.StepFade) - 1, ember);
            var image = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
            {
                int band = y / 4;
                int shift = Round((PixelNoise.Value(band, 0, 107) - 0.5f) * 14 * t);
                int lift = Round(t * 5 * PixelNoise.Value(band, 1, 107));
                for (int x = 0; x < Width; x++)
                {
                    var c = body[x, y];
                    if (c.A < 40) continue;
                    if (PixelNoise.Value(x, y, 109) < t * 0.85f) continue;
                    float l = Lum(c);
                    var ghost = Deep(ember).Mix(Bright(ember), Clamp01(l * 1.3f + 0.25f)).WithAlpha((int)(210 * (1 - t * 0.8f)));
                    int px = x + shift, py = y - lift;
                    if (image.Inside(px, py)) image[px, py] = ghost;
                }
            }
            return image;
        }

        // ---- Ember's wall of fire across the hall: the sea serpent's wall of water (ForceArt.WaveBand) burning, its
        // foam the white heat of the flames' tips and its deep the dark red at their feet. ----

        public static PixelImage FireWall(int lengthPx, int frame) => Burnt(ForceArt.WaveBand(lengthPx, frame));

        public static PixelImage FireWallEnd(int frame) => Burnt(ForceArt.WaveEnd(frame));

        static PixelImage Burnt(PixelImage water)
        {
            var image = new PixelImage(water.Width, water.Height);
            for (int y = 0; y < water.Height; y++)
                for (int x = 0; x < water.Width; x++)
                {
                    var c = water[x, y];
                    if (c.A == 0) continue;
                    float light = (c.R * 0.3f + c.G * 0.6f + c.B * 0.1f) / 255f;
                    var fire = light > 0.88f ? new Rgba(255, 248, 214) : light > 0.68f ? Bright(true) : light > 0.46f ? new Rgba(255, 190, 66)
                        : light > 0.34f ? Plain(true) : light > 0.24f ? new Rgba(222, 82, 22) : Deep(true);
                    image[x, y] = fire.WithAlpha(c.A);
                }
            return image;
        }
    }
}
