using System;
using Game.Core;

namespace Game.Client
{
    // The places of the old demon king's two finishers and the pictures of their names (WorldView.OldDemonKing.Ultimates.cs):
    // the throne in a broken mirror, and the hill the morning comes down.
    static partial class OldDemonKingArt
    {
        // Both floors are four by four pictures: wider than the shared three by three (UltimateArt.Whole), as the hall is.
        public const int PlaceSides = 4, PlaceChunk = 108, PlaceWhole = PlaceSides * PlaceChunk;

        static PixelImage PlacePart(int cx, int cy, Func<int, int, Rgba> color)
        {
            var image = new PixelImage(PlaceChunk, PlaceChunk);
            for (int y = 0; y < PlaceChunk; y++)
                for (int x = 0; x < PlaceChunk; x++)
                {
                    var c = color(cx * PlaceChunk + x, cy * PlaceChunk + y);
                    if (c.A > 0) image[x, y] = c;
                }
            return image;
        }

        // Whether the floor is gone at a cell from the middle once the hall has broken for its phase (LairGenerator).
        static bool Gone(int phase, int dx, int dy)
        {
            if (phase < 2) return false;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (phase == 2) return Math.Abs(dx) > World.DreamCorridor;
            if (Math.Abs(dx) > World.DreamCorridor && d > World.DreamHalf + 0.5f) return true;
            float off = (MathF.Atan2(dy, dx) * 180 / MathF.PI + 360) % 90;
            return d >= World.DreamHoleIn && d <= World.DreamHoleOut && MathF.Min(off, 90 - off) > World.DreamBridge;
        }

        static bool GoneAt(int phase, int x, int y) => Gone(phase, (int)MathF.Floor((x - PlaceWhole / 2) / 16f + 0.5f), (int)MathF.Floor((y - PlaceWhole / 2) / 16f + 0.5f));

        // The holes over one of the two floors: nothing where there is ground, a lit lip round what is gone, and under a
        // lip above it the thickness of the floor.
        public static PixelImage PlaceHoles(bool hill, int phase, int cx, int cy) => PlacePart(cx, cy, (x, y) =>
        {
            if (!GoneAt(phase, x, y)) return default;
            var deep = hill ? new Rgba(12, 10, 34) : new Rgba(6, 4, 14);
            int up = 0;
            while (up < 12 && GoneAt(phase, x, y - up - 1)) up++;
            bool side = !GoneAt(phase, x - 1, y) || !GoneAt(phase, x + 1, y) || !GoneAt(phase, x, y + 1);
            var lip = hill ? new Rgba(120, 112, 176) : new Rgba(196, 190, 240);
            if (up < 1 || side) return lip;
            if (up < 11)
            {
                // Glass breaks in slanted faces, the hill in roots and earth.
                float shade = hill ? 0.5f + 0.5f * PixelNoise.Value(x / 2, y / 4, 611) : (x + up) / 7 % 2 == 0 ? 0.95f : 0.55f;
                return deep.Mix(hill ? new Rgba(74, 58, 104) : new Rgba(116, 104, 178), shade * (1 - up / 12f));
            }
            uint star = PixelNoise.Hash(x, y, 613);
            return star % 211 == 0 ? hill ? new Rgba(214, 206, 255) : new Rgba(120, 104, 190) : deep;
        });

        // The whole of what may be seen from the hall, pixel for pixel.
        public const int NightSide = 640;

        // A night drawing in on the light at (lx, ly) from the middle (y up), lit pixels round: rows from the bottom up. Red
        // stripes on the dark where it has come, tongues of it at its front with a bright line before them, and a faint wash
        // where it is yet to come. fallen: how many nights are over, each lighter; black: just fallen, 1 to 0.
        public static void Nightfall(byte[] buffer, int lx, int ly, float lit, float progress, bool blink, int fallen, float black)
        {
            var ramp = HazardArt.Tone(WarnTone.Danger);
            Rgba dark = new Rgba(30, 10, 40), ash = new Rgba(96, 70, 112);
            float front = lit + (28 * 16 - lit) * (1 - progress), shade = 0.44f - 0.09f * Math.Min(3, fallen);
            const int middle = NightSide / 2;
            for (int y = 0; y < NightSide; y++)
            {
                int row = y * NightSide * 4;
                float dy = y + 0.5f - middle - ly;
                for (int x = 0; x < NightSide; x++)
                {
                    int at = row + x * 4;
                    float dx = x + 0.5f - middle - lx, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < lit)
                    {
                        buffer[at + 3] = 0;
                        continue;
                    }
                    if (black > 0)
                    {
                        Put(buffer, at, d < lit + 2 ? ramp[0] : new Rgba(8, 4, 18), d < lit + 2 ? black : 0.86f * black);
                        continue;
                    }
                    float end = Math.Min(1, (middle - Math.Max(Math.Abs(x + 0.5f - middle), Math.Abs(dy + ly))) / 56);
                    if (d < lit + 1) Put(buffer, at, blink ? ramp[0] : ramp[1], 0.95f);
                    else if (d < lit + 2) Put(buffer, at, ramp[3], 0.75f);
                    else if (d < front) Put(buffer, at, ramp[2], 0.12f * end);
                    else if (d < front + 3) Put(buffer, at, ramp[1], 0.8f * end);
                    // Stripes at its front only; behind it waves of ash, one after another toward the light.
                    else if (d < front + 12 && ((x + y) & 7) < 2) Put(buffer, at, ramp[2], 0.5f);
                    else if (Wave(dx, dy, d - front) is var wave && wave < 0.2f && d < front + 150) Put(buffer, at, wave < 0.08f ? ramp[2] : ash, (blink ? 0.42f : 0.34f) * (1 - (d - front) / 170));
                    else if (blink) Put(buffer, at, ramp[3], 0.26f * end);
                    // Its tongues: thick behind the line, torn further back.
                    else if (d < front + 26 && PixelNoise.Value((int)(MathF.Atan2(dy, dx) * 40) + 200, (int)(d - front) / 9, 617) > (d - front) / 30) Put(buffer, at, dark, 0.72f);
                    else Put(buffer, at, dark, shade * end);
                }
            }

            // 0 at the head of a wave, 1 at its end: broken along its length.
            static float Wave(float dx, float dy, float behind)
            {
                float a = MathF.Atan2(dy, dx), at = behind / 26 + 0.22f * MathF.Sin(a * 9) + 0.14f * MathF.Sin(a * 23 + behind * 0.05f);
                return MathF.Sin(a * 31 + MathF.Floor(at) * 2.4f) > 0.35f ? 1 : at - MathF.Floor(at);
            }

            static void Put(byte[] to, int at, Rgba c, float alpha) => (to[at], to[at + 1], to[at + 2], to[at + 3]) = (c.R, c.G, c.B, (byte)(alpha * 255));
        }

        // ---- the throne in the broken mirror ----

        const int ShardRings = 6;
        static (float X, float Y)[] _shards;

        // The shards run out from under the throne, longer the farther out.
        static (float X, float Y)[] Shards
        {
            get
            {
                if (_shards != null) return _shards;
                var made = new System.Collections.Generic.List<(float, float)>();
                float[] far = { 26, 66, 112, 166, 228, 292 };
                int[] many = { 5, 9, 12, 15, 17, 18 };
                for (int r = 0; r < ShardRings; r++)
                    for (int i = 0; i < many[r]; i++)
                    {
                        float a = (i + 0.35f * (r % 2) + 0.7f * PixelNoise.Value(i, r, 621)) * MathF.PI * 2 / many[r], d = far[r] * (0.86f + 0.3f * PixelNoise.Value(i, r, 622));
                        made.Add((PlaceWhole / 2f + MathF.Cos(a) * d, PlaceWhole / 2f + MathF.Sin(a) * d));
                    }
                return _shards = made.ToArray();
            }
        }

        // Which of the shards holds a place, and how far it is from the crack to the next.
        static (int Which, float Edge) ShardAt((float X, float Y)[] shards, float x, float y)
        {
            int which = 0, next = 0;
            float near = float.MaxValue, second = float.MaxValue;
            for (int i = 0; i < shards.Length; i++)
            {
                float dx = shards[i].X - x, dy = shards[i].Y - y, d = dx * dx + dy * dy;
                if (d < near) (second, next, near, which) = (near, which, d, i);
                else if (d < second) (second, next) = (d, i);
            }
            float ax = shards[next].X - shards[which].X, ay = shards[next].Y - shards[which].Y;
            return (which, (second - near) / (2 * MathF.Max(1, MathF.Sqrt(ax * ax + ay * ay))));
        }

        static PixelImage _seenThrone;

        // What the glass shows: the hall upside down, his throne hanging in the middle of it with the light of its fires
        // falling the wrong way.
        static Rgba ThroneSeen(float x, float y)
        {
            _seenThrone ??= Throne(true);
            float u = x - PlaceWhole / 2f, v = y - PlaceWhole / 2f, far = MathF.Sqrt(u * u + v * v);
            var color = new Rgba(30, 27, 58).Mix(new Rgba(74, 76, 124), MathF.Max(0, 1 - far / 250));
            // Shafts of light from the braziers, and the tall windows between them.
            float fan = MathF.Atan2(v + 230, u) * 9;
            float shaft = fan - MathF.Floor(fan);
            if (shaft < 0.34f) color = color.Mix(new Rgba(126, 116, 186), 0.26f);
            int tx = (int)MathF.Floor(u / 2.2f + ThroneWidth / 2f), ty = (int)MathF.Floor(ThroneHeight * 0.5f - v / 2.2f);
            if (_seenThrone.Inside(tx, ty) && _seenThrone.IsSet(tx, ty)) color = _seenThrone[tx, ty].Mix(new Rgba(96, 84, 158), 0.38f);
            return color;
        }

        public static PixelImage MirrorFloor(int cx, int cy) => PlacePart(cx, cy, (x, y) =>
        {
            var (which, edge) = ShardAt(Shards, x + 0.5f, y + 0.5f);
            if (edge < 0.9f) return new Rgba(12, 9, 24);
            float tilt = PixelNoise.Value(which, 1, 631), ox = (PixelNoise.Value(which, 2, 631) - 0.5f) * 46, oy = (PixelNoise.Value(which, 3, 631) - 0.5f) * 46;
            var color = ThroneSeen(x + ox, y + oy).Scale(0.66f + 0.52f * tilt);
            // Some hold colder light, some his violet.
            color = color.Mix(which % 3 == 0 ? new Rgba(86, 58, 150) : new Rgba(64, 88, 138), 0.2f);
            var (sx, sy) = Shards[which];
            float across = (x - sx) * 0.8f + (y - sy) * 0.6f + 14 * tilt;
            if (across > 0 && across < 5 || across > 8 && across < 10) color = color.Mix(new Rgba(206, 208, 248), 0.16f);
            // Each lies a little higher on its lit side.
            if (edge < 2.1f) color = color.Mix(new Rgba(204, 198, 246), (x - sx) + (y - sy) < 0 ? 0.6f : 0.2f);
            return color;
        });

        public const int GlassKinds = 5;

        // One of the bits that come down at the end.
        public static PixelImage GlassBit(int kind)
        {
            int w = 9 + kind * 3, h = 12 + (kind * 5) % 9;
            var image = new PixelImage(w + 2, h + 2);
            float lean = 0.25f + 0.5f * PixelNoise.Value(kind, 1, 641);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float down = (y + 0.5f) / h, left = w * lean * (1 - down), right = w * (1 - (1 - lean) * down * 0.9f);
                    if (down < 0.25f) right = MathF.Min(right, w * lean + w * down * 3.2f);
                    if (x + 0.5f < left || x + 0.5f > right) continue;
                    image[x + 1, y + 1] = x + 0.5f - left < 1.3f ? new Rgba(244, 242, 255) : (x + y) % 9 < 3 ? new Rgba(176, 184, 236) : new Rgba(98, 92, 164);
                }
            return Inked(image);
        }

        // ---- its name ----

        public const int CrownNameFrames = 6;

        // The name of it (boss_attacks.csv) in a mirror in pieces: every piece shows another part of it, they draw nearer
        // (0 to 3), meet with a flash (4), and the cracks are left across the whole (5).
        public static PixelImage CrownName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            const int cell = 27;
            int wide = w / cell + 1, high = h / cell + 1;
            var shards = new (float X, float Y)[wide * high];
            for (int i = 0; i < shards.Length; i++) shards[i] = ((i % wide + 0.1f + 0.8f * PixelNoise.Value(i, 1, 651)) * cell, (i / wide + 0.1f + 0.8f * PixelNoise.Value(i, 2, 651)) * cell);
            float apart = frame switch { 0 => 1, 1 => 0.66f, 2 => 0.38f, 3 => 0.16f, _ => 0 };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var (which, edge) = ShardAt(shards, x + 0.5f, y + 0.5f);
                    float ox = shards[which].X / w * 2 - 1, oy = shards[which].Y / h * 2 - 1;
                    // The plate is as broken at its rim as in the middle: whole shards, none cut off.
                    bool plate = ox * ox * ox * ox + oy * oy < 0.86f;
                    int sx = x + (int)MathF.Round((PixelNoise.Value(which, 3, 651) - 0.5f) * 52 * apart), sy = y + (int)MathF.Round((PixelNoise.Value(which, 4, 651) - 0.5f) * 34 * apart);
                    bool crack = edge < (frame < 4 ? 1.1f : 0.6f);
                    float tone = PixelNoise.Value(which, 5, 651);
                    if (words[sx, sy])
                    {
                        float down = words.Down(sy);
                        if (frame == 4) image[x, y] = Rgba.White;
                        else if (crack) image[x, y] = new Rgba(108, 70, 190);
                        else
                        {
                            var silver = down < 0.45f ? new Rgba(252, 251, 255) : down < 0.75f ? new Rgba(208, 210, 246) : new Rgba(160, 146, 222);
                            image[x, y] = words.In(sx, sy) <= 1 && down > 0.5f ? new Rgba(126, 104, 200) : silver.Mix(new Rgba(150, 110, 226), frame < 4 ? 0.34f * tone : 0.12f * tone);
                        }
                    }
                    else if (words.Out(sx, sy) <= 2.6f) image[x, y] = frame == 4 ? new Rgba(150, 104, 240) : new Rgba(10, 6, 22);
                    else if (plate)
                    {
                        float across = (x - shards[which].X) * 0.8f + (y - shards[which].Y) * 0.6f;
                        var glass = new Rgba(34, 28, 70).Mix(new Rgba(84, 84, 146), 0.75f * tone);
                        if (across > 1 && across < 5) glass = glass.Mix(new Rgba(210, 210, 250), 0.22f);
                        image[x, y] = crack ? frame == 4 ? new Rgba(230, 224, 255) : new Rgba(14, 10, 30) : edge < 2.1f ? glass.Mix(new Rgba(200, 192, 248), 0.45f) : glass;
                    }
                }
            return image;
        }

        // ---- the hill the morning comes down ----

        static readonly Rgba[] NightGrass = { new Rgba(24, 24, 58), new Rgba(34, 36, 78), new Rgba(48, 52, 100), new Rgba(70, 74, 130), new Rgba(108, 108, 172) };
        static readonly Rgba[] MornGrass = { new Rgba(122, 56, 78), new Rgba(170, 86, 80), new Rgba(212, 124, 82), new Rgba(246, 172, 98), new Rgba(255, 224, 148) };

        // The same ground twice over, the night's and the morning's, so that one can be let in over the other: long folds
        // of the hill, grass in tufts lying one way, small flowers shut and open.
        public static PixelImage Hill(bool morning, int cx, int cy)
        {
            var grass = morning ? MornGrass : NightGrass;
            return PlacePart(cx, cy, (x, y) =>
            {
                float roll = UltimateArt.Smooth(x / 74f, y / 40f, 661) + 0.35f * UltimateArt.Smooth(x / 21f, y / 12f, 662);
                float fold = roll * 5.2f - MathF.Floor(roll * 5.2f);
                int tone = fold < 0.14f ? 3 : fold < 0.62f ? 2 : 1;
                // Blades: short strokes leaning with the wind, kept in clumps.
                if (UltimateArt.Smooth(x / 17f, y / 13f, 663) > 0.5f)
                {
                    int column = x + y / 2, row = (y + (int)(PixelNoise.Hash(column, 1, 664) % 11)) / 7;
                    uint blade = PixelNoise.Hash(column, row, 665);
                    if (blade % 5 == 0) tone++;
                    else if (blade % 5 == 1) tone--;
                }
                var color = grass[Math.Clamp(tone, 0, 4)];
                // A flower to a patch, five pixels.
                int gx = x / 26, gy = y / 22;
                uint at = PixelNoise.Hash(gx, gy, 666);
                if (at % 3 == 0)
                {
                    int fx = x - gx * 26 - 4 - (int)(at / 3 % 17), fy = y - gy * 22 - 4 - (int)(at / 71 % 13);
                    if (Math.Abs(fx) + Math.Abs(fy) <= 1)
                        color = fx == 0 && fy == 0 ? morning ? new Rgba(255, 246, 200) : new Rgba(158, 148, 220) : morning ? at % 2 == 0 ? new Rgba(250, 158, 160) : new Rgba(252, 214, 236) : new Rgba(98, 88, 168);
                }
                return color;
            });
        }

        public const int DawnNameFrames = 7;

        // The name of it (boss_attacks.csv) in the dark, only its edge seen (0); the morning rises in it from its feet
        // (1 to 5) with the sun behind it, and it is whole in the light (6).
        public static PixelImage DawnName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float up = frame / (float)(DawnNameFrames - 1), line = 1 - 1.12f * up;
            float cx = w / 2f, cy = h * (1.24f - 0.62f * up), round = h * 0.46f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float down = words.Down(y), wave = 0.03f * MathF.Sin(x * 0.11f) + 0.02f * MathF.Sin(x * 0.27f + 1.3f);
                    bool lit = down > line + wave;
                    if (words[x, y])
                    {
                        bool rim = words.In(x, y) <= 1;
                        if (!lit) image[x, y] = rim ? new Rgba(124, 104, 190) : new Rgba(38, 30, 78);
                        else if (frame < DawnNameFrames - 1 && down < line + wave + 0.09f) image[x, y] = Rgba.White;
                        else
                        {
                            var warm = down < 0.34f ? new Rgba(255, 252, 236) : down < 0.66f ? new Rgba(255, 226, 158) : new Rgba(255, 172, 134);
                            image[x, y] = rim && down > 0.5f ? new Rgba(236, 116, 124) : warm;
                        }
                        continue;
                    }
                    float outside = words.Out(x, y);
                    if (outside <= 2.6f) image[x, y] = new Rgba(14, 8, 32);
                    else if (outside <= 3.8f && lit) image[x, y] = new Rgba(214, 92, 112);
                    else if (frame > 0)
                    {
                        // The sun, in bands as it stands in haze, cut off by the ground under the letters.
                        float far = MathF.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        if (far < round && y < h - 3 && (y % 7 != 5 || y < cy)) image[x, y] = far > round - 1.7f ? new Rgba(255, 196, 150) : new Rgba(190, 78, 104).Mix(new Rgba(244, 150, 110), Math.Clamp((cy + round - y) / (2 * round), 0, 1));
                    }
                }
            return image;
        }
    }
}
