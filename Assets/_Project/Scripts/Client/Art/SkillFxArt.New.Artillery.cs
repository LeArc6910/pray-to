using System;

namespace Game.Client
{
    // The artillerist's shapes (Docs/PlayerMotion.md 4): what an engineer's guns are made of and what they do. A toothed
    // bed, a shell, a crane's hook, the plates of a bunker, a gauge, the pieces a gun comes apart in; the great gun from its
    // side, for the dark far off where a fire mission's battery stands; a muzzle's blast, and earth thrown up in a column.
    // The guns themselves are TurretArt's: nothing here stands in for one that is really there.
    static partial class SkillFxArt
    {
        public const int ArtyGear = 0, ArtyShell = 2, ArtySiege = 3, ArtyPlate = 7, ArtyBlast = 9, ArtyFountain = 10, ArtyCrater = 11,
            ArtyFan = 12, ArtyGauge = 14, ArtyHook = 15, ArtyTent = 16, ArtyWall = 17, ArtyPart = 18;

        // Step: how far along it is, by kind (0 to 7). Fill: its other state (0 to 7); of what is seen from the side, 1 looks
        // the other way. Worn: 0 whole to 3 in pieces.
        public static int ArtyFrame(int kind, int step = 0, int fill = 0, int worn = 0) => kind * 256 + (step & 7) + 8 * Math.Clamp(fill, 0, 7) + 64 * Math.Clamp(worn, 0, 3);

        static partial void ArtilleryArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int step = frame & 7, fill = frame >> 3 & 7, worn = frame >> 6 & 3;
            switch (frame >> 8)
            {
                case ArtyGear: image = ArtyGearArt(r, size, step, fill, worn); break;
                case ArtyShell: image = ArtyShellArt(r, size, step, fill, worn); break;
                case ArtySiege: image = ArtyMirrored(ArtySiegeArt(r, size, step, worn), fill == 1); break;
                case ArtyPlate: image = ArtyPlateArt(r, size, step, fill, worn); break;
                case ArtyBlast: image = ArtyBlastArt(r, size, step, fill); break;
                case ArtyFountain: image = ArtyFountainArt(r, size, step, fill); break;
                case ArtyCrater: image = ArtyCraterArt(r, size, step, fill); break;
                case ArtyFan: image = ArtyFanArt(r, size, step, fill); break;
                case ArtyGauge: image = ArtyGaugeArt(r, size, step, worn); break;
                case ArtyHook: image = ArtyHookArt(r, size, worn); break;
                case ArtyWall: image = ArtyWallArt(r, size, step, fill, worn); break;
                case ArtyPart: image = ArtyPartArt(r, size, step, fill); break;
                default: image = ArtyTentArt(r, size, step); break;
            }
        }

        // Whatever is turned on a lathe: every pixel has its height, its light and what it is made of. Hot things are not lit
        // but give light.
        sealed class ArtyForge
        {
            public const byte Iron = 0, Brass = 1, Wood = 2, Hot = 3;

            public readonly int Width, Height;
            readonly float[] _z, _light;
            readonly byte[] _stuff;
            readonly float _lx, _ly, _lz;

            // `turned`: the picture is turned on the ground with the aim, so it is lit from straight above and not from a side.
            public ArtyForge(int width, int height, bool turned = false)
            {
                Width = width;
                Height = height;
                _z = new float[width * height];
                _light = new float[width * height];
                _stuff = new byte[width * height];
                for (int i = 0; i < _z.Length; i++) _z[i] = float.MinValue;
                (_lx, _ly, _lz) = turned ? (0f, 0f, 1f) : (-0.45f, -0.62f, 0.64f);
            }

            // Whether something is there already.
            public bool Holds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && _z[y * Width + x] > float.MinValue;

            public void Set(int x, int y, float z, float light, byte stuff)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height || _z[y * Width + x] > z) return;
                _z[y * Width + x] = z;
                _light[y * Width + x] = light;
                _stuff[y * Width + x] = stuff;
            }

            public void Cut(int x, int y)
            {
                if (x >= 0 && y >= 0 && x < Width && y < Height) _z[y * Width + x] = float.MinValue;
            }

            float Lit(float nx, float ny, float nz) => Math.Clamp(0.12f + 0.88f * (nx * _lx + ny * _ly + nz * _lz), 0, 1);

            // A tube from end to end, straight or tapered, `dim` darker (0 to 1); flutes cut along it.
            public void Tube(float x0, float y0, float x1, float y1, float r0, float r1, float z, byte stuff, float dim = 0, int flutes = 0)
            {
                float dx = x1 - x0, dy = y1 - y0, length = Math.Max(0.01f, (float)Math.Sqrt(dx * dx + dy * dy)), reach = Math.Max(r0, r1) + 1;
                dx /= length;
                dy /= length;
                for (int y = (int)(Math.Min(y0, y1) - reach); y <= Math.Max(y0, y1) + reach; y++)
                    for (int x = (int)(Math.Min(x0, x1) - reach); x <= Math.Max(x0, x1) + reach; x++)
                    {
                        float px = x + 0.5f - x0, py = y + 0.5f - y0, along = px * dx + py * dy, across = -px * dy + py * dx;
                        if (along < 0 || along > length) continue;
                        float wide = r0 + (r1 - r0) * along / length;
                        if (Math.Abs(across) > wide) continue;
                        float n = across / Math.Max(0.5f, wide), up = (float)Math.Sqrt(Math.Max(0, 1 - n * n));
                        float light = Lit(-dy * n, dx * n, up) * (1 - dim);
                        if (flutes > 0) light *= 0.72f + 0.28f * Math.Abs((float)Math.Cos(Math.Asin(n) * flutes));
                        Set(x, y, z + wide * up, light, stuff);
                    }
            }

            public void Ball(float cx, float cy, float R, float z, byte stuff, float dim = 0)
            {
                for (int y = (int)(cy - R); y <= cy + R; y++)
                    for (int x = (int)(cx - R); x <= cx + R; x++)
                    {
                        float u = (x + 0.5f - cx) / R, v = (y + 0.5f - cy) / R, far = u * u + v * v;
                        if (far > 1) continue;
                        float up = (float)Math.Sqrt(1 - far);
                        Set(x, y, z + R * up, Lit(u, v, up) * (1 - dim), stuff);
                    }
            }

            // A rounded rim between two circles; `flat` (0 to 1) irons its top out.
            public void Rim(float cx, float cy, float outer, float inner, float z, byte stuff, float dim = 0, float flat = 0, float squash = 1)
            {
                float mid = (outer + inner) / 2, half = Math.Max(0.5f, (outer - inner) / 2);
                for (int y = (int)(cy - outer); y <= cy + outer; y++)
                    for (int x = (int)(cx - outer * squash); x <= cx + outer * squash; x++)
                    {
                        float u = (x + 0.5f - cx) / squash, v = y + 0.5f - cy, far = (float)Math.Sqrt(u * u + v * v);
                        if (far > outer || far < inner) continue;
                        float n = (far - mid) / half * (1 - flat), up = (float)Math.Sqrt(Math.Max(0, 1 - n * n)), over = Math.Max(0.01f, far);
                        Set(x, y, z + half * up, Lit(u / over * n, v / over * n, up) * (1 - dim), stuff);
                    }
            }

            // A flat face of its own light, straight-sided.
            public void Slab(float z, float light, byte stuff, params float[] xy)
            {
                float top = float.MaxValue, bottom = float.MinValue;
                for (int i = 1; i < xy.Length; i += 2) { top = Math.Min(top, xy[i]); bottom = Math.Max(bottom, xy[i]); }
                for (int y = (int)top; y <= bottom; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        bool inside = false;
                        float px = x + 0.5f, py = y + 0.5f;
                        for (int i = 0, j = xy.Length - 2; i < xy.Length; j = i, i += 2)
                            if (xy[i + 1] > py != xy[j + 1] > py && px < (xy[j] - xy[i]) * (py - xy[i + 1]) / (xy[j + 1] - xy[i + 1]) + xy[i]) inside = !inside;
                        if (inside) Set(x, y, z, light, stuff);
                    }
            }

            // The dark down a barrel: black at the near lip above, the far wall just seen below; heat (0 to 1) lights it from the bottom.
            public void Bore(float cx, float cy, float R, float z, float heat)
            {
                for (int y = (int)(cy - R); y <= cy + R; y++)
                    for (int x = (int)(cx - R); x <= cx + R; x++)
                    {
                        float u = (x + 0.5f - cx) / R, v = (y + 0.5f - cy) / R, far = (float)Math.Sqrt(u * u + v * v);
                        if (far > 1) continue;
                        float glow = heat <= 0 ? 0 : Math.Clamp(1.5f * heat - far * (1.35f - 0.75f * heat), 0, 1);
                        if (glow > 0.1f) Set(x, y, z, glow, Hot);
                        else Set(x, y, z, 0.02f + 0.2f * Math.Max(0, far - 0.55f) * (1 + v), Iron);
                    }
            }

            // Its steel, brass and wood in their own colours; `worn` (0 to 1) breaks it out in lumps with hot edges, `fade` ends it above
            // the bottom.
            public void Draw(PixelImage image, Rgba[] r, float worn = 0, float fade = 1, int grain = 5)
            {
                grain = Math.Max(grain, Width / 24);
                Rgba[] iron = ArtySteelTones, wood = ArtyTimberTones;
                for (int y = 0; y < Height; y++)
                {
                    float left = y < Height * fade ? 1 : 1 - (y - Height * fade) / (Height * (1 - fade));
                    for (int x = 0; x < Width; x++)
                    {
                        int at = y * Width + x;
                        float z = _z[at];
                        if (z == float.MinValue) continue;
                        float gone = worn <= 0 ? 1 : ArtyLump(x, y, grain) - worn;
                        if (gone < 0) continue;
                        float light = _light[at];
                        byte stuff = _stuff[at];
                        if (stuff == Hot)
                        {
                            Soft(image, x, y, light > 0.8f ? r[0] : light > 0.5f ? Shade5(r, (0.8f - light) * 0.8f, x, y) : Shade5(r, 0.75f - light, x, y), left);
                            continue;
                        }
                        var ramp = stuff == Iron ? iron : stuff == Wood ? wood : r;
                        // A dark line wherever it stands over what is behind it, a pale one along the top edges.
                        float step = 3 + 0.02f * Width;
                        bool under = Gap(x, y + 1, z, step) || Gap(x + 1, y, z, step), over = Gap(x, y - 1, z, step) || Gap(x - 1, y, z, step);
                        Rgba colour = under ? ramp[4] : over ? ramp[light > 0.35f ? 1 : 3] : Shade5(ramp, 1.02f - light * 0.98f, x, y);
                        if (worn > 0 && gone < 0.05f) colour = r[gone < 0.02f ? 1 : 2];
                        Soft(image, x, y, colour, left);
                    }
                }
            }

            bool Gap(int x, int y, float z, float step) => x < 0 || y < 0 || x >= Width || y >= Height || _z[y * Width + x] < z - step;
        }

        static Rgba[] _artySteel, _artyTimber;
        static Rgba[] ArtySteelTones => _artySteel ??= new[] { new Rgba(226, 230, 232), new Rgba(158, 164, 176), new Rgba(98, 102, 120), new Rgba(58, 58, 76), new Rgba(28, 26, 38) };
        static Rgba[] ArtyTimberTones => _artyTimber ??= new[] { new Rgba(226, 180, 124), new Rgba(176, 122, 76), new Rgba(126, 80, 52), new Rgba(80, 48, 38), new Rgba(38, 24, 26) };

        // Noise in lumps with ragged edges and not in squares.
        static float ArtyLump(int x, int y, int grain)
        {
            x += (int)(grain * 0.5f * (PixelNoise.Value(y / 2, x / (2 * grain), 313) - 0.5f) + grain * 0.5f * (PixelNoise.Value(x / 2, y / 2, 314) - 0.5f)) + grain;
            y += (int)(grain * 0.8f * (PixelNoise.Value(x / 2, y / (2 * grain), 315) - 0.5f)) + grain;
            x += y / grain % 2 * (grain / 2);
            return PixelNoise.Value(x / grain, y / grain, 311) * 0.75f + PixelNoise.Value(x / (2 * grain + 1), y / (2 * grain + 1), 312) * 0.25f;
        }

        static float ArtyWorn(int worn) => worn == 0 ? 0 : 0.16f + 0.2f * worn;

        static PixelImage ArtyMirrored(PixelImage image, bool turn)
        {
            if (!turn) return image;
            var other = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) other[x, y] = image[image.Width - 1 - x, y];
            return other;
        }

        static float ArtyCos(double degrees) => (float)Math.Cos(degrees * Math.PI / 180);
        static float ArtySin(double degrees) => (float)Math.Sin(degrees * Math.PI / 180);

        // A toothed wheel seen from its side, on the forge. `slip`: how much of a tooth it has turned (0 to 1).
        static void ArtyWheel(ArtyForge forge, float cx, float cy, float R, int teeth, float slip, float z, byte stuff, int spokes, float dim = 0)
        {
            float tooth = R * 0.13f;
            for (int y = (int)(cy - R); y <= cy + R; y++)
                for (int x = (int)(cx - R); x <= cx + R; x++)
                {
                    float u = x + 0.5f - cx, v = y + 0.5f - cy, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > R || far < R - tooth * 1.2f) continue;
                    double turn = Math.Atan2(v, u) / (2 * Math.PI) * teeth - slip;
                    float off = Math.Abs((float)(turn - Math.Floor(turn)) - 0.5f) * 2, reach = off < 0.46f ? 1 : off < 0.66f ? 1 - (off - 0.46f) / 0.2f : 0;
                    if (far > R - tooth + tooth * reach) continue;
                    float light = 0.5f - 0.34f * (u + v) / R + (far > R - 1.6f ? 0.2f : 0);
                    forge.Set(x, y, z + 1, Math.Clamp(light, 0.05f, 0.95f) * (1 - dim), stuff);
                }
            forge.Rim(cx, cy, R - tooth, R * 0.7f, z + 2, stuff, 0.12f + dim, 0.6f);
            forge.Rim(cx, cy, R * 0.74f, R * 0.68f, z + 3, stuff, dim);
            double lean = slip * 360.0 / teeth;
            for (int i = 0; i < spokes; i++)
            {
                double a = i * 360.0 / spokes + lean;
                forge.Tube(cx + ArtyCos(a) * R * 0.2f, cy + ArtySin(a) * R * 0.2f, cx + ArtyCos(a) * R * 0.72f, cy + ArtySin(a) * R * 0.72f, R * 0.085f, R * 0.06f, z, stuff, 0.1f + dim);
            }
            forge.Rim(cx, cy, R * 0.27f, R * 0.12f, z + 5, stuff, dim, 0.3f);
            forge.Rim(cx, cy, R * 0.12f, 0, z + 6, ArtyForge.Iron, 0.2f + dim, 0.4f);
        }

        // A great gear looked at square on. Step turns it an eighth of a tooth. Fill: 0 brass, 1 iron with a brass hub, 2 a gun's
        // round bed: a flat turning plate with a toothed edge and bolts.
        static PixelImage ArtyGearArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            var forge = new ArtyForge(size, size, fill == 2);
            float R = size / 2f - 1, c = size / 2f, slip = step / 8f;
            if (fill == 2)
            {
                ArtyWheel(forge, c, c, R, 28, slip, 0, ArtyForge.Iron, 0);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = x + 0.5f - c, v = y + 0.5f - c, far = (float)Math.Sqrt(u * u + v * v) / R;
                        if (far > 0.72f) continue;
                        // Plates of tread iron, cut in four.
                        bool seam = Math.Abs(u) < R * 0.016f || Math.Abs(v) < R * 0.016f;
                        int cell = Math.Max(4, size / 26), gx = (int)(u + 4 * size) % cell, gy = (int)(v + 4 * size) % cell;
                        bool stud = Math.Abs(gx - gy) < 1.2f * size / 160 || Math.Abs(gx + gy - cell) < 1.2f * size / 160;
                        forge.Set(x, y, 0, seam ? 0.05f : 0.3f + (stud ? 0.17f : 0) - 0.1f * (u + v) / R, ArtyForge.Iron);
                    }
                for (int i = 0; i < 12; i++)
                {
                    double a = i * 30 + 15 + slip * 360 / 28;
                    forge.Ball(c + ArtyCos(a) * R * 0.795f, c + ArtySin(a) * R * 0.795f, Math.Max(1.6f, R * 0.032f), 6, ArtyForge.Brass);
                }
                forge.Rim(c, c, R * 0.73f, R * 0.68f, 5, ArtyForge.Brass, 0.1f);
                forge.Rim(c, c, R * 0.26f, R * 0.18f, 6, ArtyForge.Brass, 0.05f);
                forge.Rim(c, c, R * 0.17f, 0, 4, ArtyForge.Iron, 0.4f, 0.5f);
            }
            else
            {
                ArtyWheel(forge, c, c, R, 16, slip, 0, fill == 1 ? ArtyForge.Iron : ArtyForge.Brass, 6);
                forge.Rim(c, c, R * 0.27f, R * 0.13f, 12, fill == 1 ? ArtyForge.Brass : ArtyForge.Iron, 0.1f, 0.2f);
            }
            var image = new PixelImage(size, size);
            forge.Draw(image, r, ArtyWorn(worn));
            return image;
        }

        // A shell along +x, nose first. Step: 0 cold, 1 its nose hot, 2 white hot all along. Fill: 0 a siege shell with driving bands, 1
        // a mortar bomb with a tail of fins, 2 one that burns: glowing slots in its waist.
        static PixelImage ArtyShellArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            int high = 2 * (int)(size * 0.2f);
            var forge = new ArtyForge(size, high, true);
            float L = size, mid = high / 2f, w = high * 0.42f;
            if (fill == 0)
            {
                forge.Tube(0, mid, 0.06f * L, mid, w * 0.86f, w * 0.94f, 0, ArtyForge.Iron, 0.4f);
                forge.Tube(0.06f * L, mid, 0.6f * L, mid, w * 0.94f, w * 0.94f, 0, ArtyForge.Iron, 0.05f);
                forge.Tube(0.1f * L, mid, 0.17f * L, mid, w, w, 1, ArtyForge.Brass);
                forge.Tube(0.52f * L, mid, 0.57f * L, mid, w, w, 1, ArtyForge.Brass);
                for (int i = 0; i < 8; i++)
                {
                    float a = 0.6f + 0.036f * i, b = a + 0.037f, na = 1 - (float)Math.Pow(i / 8f, 1.8), nb = 1 - (float)Math.Pow((i + 1) / 8f, 1.8);
                    forge.Tube(a * L, mid, b * L, mid, w * 0.94f * (0.2f + 0.8f * na), w * 0.94f * (0.2f + 0.8f * nb), 0, i > 5 ? ArtyForge.Brass : ArtyForge.Iron, 0);
                }
                forge.Tube(0.88f * L, mid, 0.96f * L, mid, w * 0.2f, w * 0.1f, 1, ArtyForge.Brass);
            }
            else
            {
                // Tail, waist, belly, nose.
                forge.Tube(0.04f * L, mid, 0.34f * L, mid, w * 0.2f, w * 0.26f, 2, ArtyForge.Iron, 0.2f);
                foreach (float side in new[] { -1f, 1f }) forge.Slab(1, 0.42f + 0.12f * side, ArtyForge.Iron, 0.02f * L, mid + side * w, 0.16f * L, mid + side * w, 0.26f * L, mid + side * w * 0.15f, 0.06f * L, mid + side * w * 0.15f);
                forge.Slab(4, 0.8f, ArtyForge.Iron, 0.03f * L, mid - w * 0.08f, 0.24f * L, mid - w * 0.08f, 0.24f * L, mid + w * 0.08f, 0.03f * L, mid + w * 0.08f);
                for (int i = 0; i < 14; i++)
                {
                    float a = 0.3f + 0.045f * i, b = a + 0.046f;
                    float Wide(float at) { float u = Math.Clamp((at - 0.3f) / 0.63f, 0, 1); return w * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1, 0.09f + 0.91f * u)), 0.55) * (u > 0.94f ? 0.9f : 1); }
                    forge.Tube(a * L, mid, b * L, mid, Wide(a), Wide(b), 0, i > 11 ? ArtyForge.Brass : ArtyForge.Iron, i == 4 ? 0.5f : 0);
                }
                forge.Tube(0.91f * L, mid, 0.99f * L, mid, w * 0.24f, w * 0.12f, 1, ArtyForge.Brass);
                forge.Tube(0.545f * L, mid, 0.585f * L, mid, w, w, 1, ArtyForge.Brass);
                if (fill == 2)
                    for (int i = -1; i <= 1; i++) forge.Slab(40, 0.7f + 0.2f * (i == 0 ? 1 : 0), ArtyForge.Hot, 0.62f * L, mid + i * w * 0.5f - w * 0.13f, 0.78f * L, mid + i * w * 0.42f - w * 0.09f, 0.78f * L, mid + i * w * 0.42f + w * 0.09f, 0.62f * L, mid + i * w * 0.5f + w * 0.13f);
            }
            if (step > 0)
                for (int y = 0; y < high; y++)
                    for (int x = (int)(L * (step == 1 ? 0.74f : 0.1f)); x < size; x++)
                    {
                        float u = x / L, v = Math.Abs(y + 0.5f - mid) / w, heat = (step == 1 ? (u - 0.74f) / 0.26f : 0.35f + 0.65f * u) - 0.3f * v * v;
                        if (heat > 0.12f && forge.Holds(x, y)) forge.Set(x, y, 90, Math.Min(1, heat + 0.1f), ArtyForge.Hot);
                    }
            var image = new PixelImage(size, high);
            forge.Draw(image, r, ArtyWorn(worn));
            return image;
        }

        // The siege gun from its side, looking right and up. Step says how much of it is there: 0 the bed and its jacks, 1 the wheels
        // and gears, 2 the breech in its cradle, 3 the barrel, 4 all of it with its brake and the crane post, 5 the bore glowing, 6
        // going off and driven back in its cradle, 7 smoking.
        static PixelImage ArtySiegeArt(Rgba[] r, int size, int step, int worn)
        {
            int high = (int)(size * 0.68f);
            var forge = new ArtyForge(size, high);
            float s = size / 256f;
            float X(float x) => x * s;
            float Y(float y) => y * s;
            // The bed: a riveted girder on two jacks, a step up at the back.
            forge.Slab(0, 0.42f, ArtyForge.Iron, X(24), Y(138), X(196), Y(138), X(212), Y(152), X(16), Y(152));
            forge.Slab(1, 0.62f, ArtyForge.Iron, X(24), Y(138), X(196), Y(138), X(198), Y(142), X(22), Y(142));
            forge.Slab(0, 0.26f, ArtyForge.Iron, X(16), Y(152), X(212), Y(152), X(208), Y(158), X(20), Y(158));
            for (int i = 0; i < 12; i++) forge.Ball(X(26 + 15.5f * i), Y(147), 2.2f * s, 4 * s, ArtyForge.Brass);
            foreach (float x in new[] { 34f, 190f })
            {
                forge.Tube(X(x), Y(150), X(x), Y(168), 5 * s, 5 * s, 3 * s, ArtyForge.Iron, 0.1f);
                forge.Slab(4 * s, 0.5f, ArtyForge.Iron, X(x - 12), Y(166), X(x + 12), Y(166), X(x + 16), Y(172), X(x - 16), Y(172));
                forge.Tube(X(x - 7), Y(156), X(x + 7), Y(156), 2.4f * s, 2.4f * s, 8 * s, ArtyForge.Brass);
            }
            if (step >= 1)
            {
                // Two great wheels under it, and the train of gears that lifts the barrel.
                foreach (float x in new[] { 70f, 146f })
                {
                    forge.Rim(X(x), Y(142), 28 * s, 22 * s, 12 * s, ArtyForge.Iron, 0.15f, 0.2f);
                    forge.Rim(X(x), Y(142), 23 * s, 19 * s, 13 * s, ArtyForge.Wood, 0, 0.4f);
                    for (int i = 0; i < 8; i++) forge.Tube(X(x), Y(142), X(x) + ArtyCos(i * 45 + 12) * 20 * s, Y(142) + ArtySin(i * 45 + 12) * 20 * s, 2.6f * s, 2.2f * s, 11 * s, ArtyForge.Wood, 0.1f);
                    forge.Rim(X(x), Y(142), 7 * s, 0, 18 * s, ArtyForge.Brass, 0, 0.3f);
                }
                ArtyWheel(forge, X(108), Y(116), 21 * s, 14, 0.2f, 16 * s, ArtyForge.Brass, 5);
                ArtyWheel(forge, X(82), Y(98), 13 * s, 9, 0.6f, 20 * s, ArtyForge.Brass, 4);
                forge.Slab(2 * s, 0.36f, ArtyForge.Iron, X(66), Y(138), X(88), Y(88), X(124), Y(84), X(150), Y(138));
                forge.Slab(1 * s, 0.55f, ArtyForge.Iron, X(62), Y(138), X(85), Y(84), X(127), Y(80), X(154), Y(138));
            }
            // The barrel's own way: up to the right, and driven back down it when it goes off.
            float ax = ArtyCos(-27), ay = ArtySin(-27), back = step == 6 ? 15 : step == 7 ? 5 : 0, px = 106 - ax * back, py = 82 - ay * back;
            void Along(float a, float b, float ra, float rb, float z, byte stuff, float dim = 0) => forge.Tube(X(px + ax * a), Y(py + ay * a), X(px + ax * b), Y(py + ay * b), ra * s, rb * s, z * s, stuff, dim);
            if (step >= 2)
            {
                Along(-52, -44, 15, 20, 12, ArtyForge.Iron, 0.1f);
                Along(-44, 6, 24, 23, 12, ArtyForge.Iron);
                Along(-40, -33, 26, 26, 13, ArtyForge.Brass);
                Along(-6, 1, 25.5f, 25.5f, 13, ArtyForge.Brass);
                // The breech's own wheel and lever.
                forge.Rim(X(px - ax * 54), Y(py - ay * 54), 10 * s, 6 * s, 30 * s, ArtyForge.Brass);
                forge.Tube(X(px - ax * 54 - 9), Y(py - ay * 54 - 6), X(px - ax * 54 + 9), Y(py - ay * 54 + 6), 1.8f * s, 1.8f * s, 32 * s, ArtyForge.Iron);
                // Two springs' tubes under it: they stay while the barrel goes back.
                for (int k = 0; k < 2; k++) forge.Tube(X(106 - ax * 34 - ay * -(22 + 7 * k)), Y(82 - ay * 34 + ax * (22 + 7 * k)), X(106 + ax * 44 - ay * -(20 + 7 * k)), Y(82 + ay * 44 + ax * (20 + 7 * k)), 4.2f * s, 4.2f * s, (20 - 6 * k) * s, k == 0 ? ArtyForge.Brass : ArtyForge.Iron, 0.05f);
            }
            if (step >= 3)
            {
                Along(6, 60, 20, 17, 11, ArtyForge.Iron);
                Along(60, 116, 16, 14, 10, ArtyForge.Iron);
                Along(30, 36, 20.5f, 20.5f, 12, ArtyForge.Brass);
                Along(58, 65, 19, 19, 12, ArtyForge.Brass);
                Along(90, 95, 17, 17, 12, ArtyForge.Brass);
            }
            if (step >= 4)
            {
                // The brake at the lip: three thick rings with slots between, and the mouth.
                for (int k = 0; k < 3; k++) Along(114 + 9 * k, 120 + 9 * k, 20, 20, 12, k == 2 ? ArtyForge.Brass : ArtyForge.Iron, 0);
                Along(112, 140, 14, 14, 10, ArtyForge.Iron, 0.55f);
                float mx = px + ax * 141, my = py + ay * 141, heat = step == 5 ? 0.6f : step == 6 ? 1 : step == 7 ? 0.35f : 0;
                for (int y = (int)Y(my - 20); y <= Y(my + 20); y++)
                    for (int x = (int)X(mx - 20); x <= X(mx + 20); x++)
                    {
                        float u = (x + 0.5f) / s - mx, v = (y + 0.5f) / s - my, along = u * ax + v * ay, across = -u * ay + v * ax, far = (float)Math.Sqrt(along * along * 7 + across * across);
                        if (far > 19.5f) continue;
                        float into = far / 14;
                        if (into > 1) forge.Set(x, y, 60 * s, 0.75f - 0.3f * across / 20, ArtyForge.Brass);
                        else if (heat > 0) forge.Set(x, y, 61 * s, Math.Clamp(1.35f * heat - into * 0.6f, 0.05f, 1), ArtyForge.Hot);
                        else forge.Set(x, y, 61 * s, 0.03f + 0.12f * Math.Max(0, across / 14), ArtyForge.Iron);
                    }
                // Rings along it lit from within as the charge is gathered.
                if (step == 5 || step == 6)
                    foreach (float at in new[] { -20f, 16f, 46f, 78f }) Along(at, at + 4, 12, 12, 26, ArtyForge.Hot);
                // A crane post behind the breech with its arm and a shell on the chain.
                forge.Tube(X(38), Y(140), X(38), Y(38), 4.6f * s, 3.6f * s, -4 * s, ArtyForge.Iron, 0.15f);
                forge.Tube(X(26), Y(46), X(76), Y(22), 3.4f * s, 2.6f * s, -2 * s, ArtyForge.Iron, 0.05f);
                forge.Tube(X(38), Y(64), X(58), Y(32), 2 * s, 2 * s, -5 * s, ArtyForge.Iron, 0.3f);
                forge.Rim(X(74), Y(24), 6 * s, 2 * s, 2 * s, ArtyForge.Brass);
                forge.Rim(X(38), Y(44), 8 * s, 3 * s, 2 * s, ArtyForge.Brass, 0.1f);
            }
            var image = new PixelImage(size, high);
            forge.Draw(image, r, ArtyWorn(worn), 1, 4);
            return image;
        }

        // An armour plate stood up out of the ground, seen from before: its top shaped to be looked over, a slot, rivets, two struts.
        // Step 0 to 3: how much of it is up. Fill: 0 iron; 1 live, coils along its top; 2 with a bar of glass set over it.
        static PixelImage ArtyPlateArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            int high = (int)(size * 0.9f);
            var forge = new ArtyForge(size, high);
            float s = size / 128f, sink = (3 - Math.Min(3, step)) * 26;
            float X(float x) => x * s;
            float Y(float y) => (y + sink) * s;
            float floor = 106 * s;
            forge.Slab(0, 0.46f, ArtyForge.Iron, X(14), Y(106), X(10), Y(40), X(26), Y(22), X(46), Y(22), X(52), Y(30), X(76), Y(30), X(82), Y(22), X(102), Y(22), X(118), Y(40), X(114), Y(106));
            // Bent faces: the wings turned from the light and to it.
            forge.Slab(1, 0.66f, ArtyForge.Iron, X(14), Y(106), X(10), Y(40), X(26), Y(22), X(34), Y(24), X(34), Y(106));
            forge.Slab(1, 0.28f, ArtyForge.Iron, X(94), Y(106), X(94), Y(24), X(102), Y(22), X(118), Y(40), X(114), Y(106));
            forge.Slab(3, 0.86f, ArtyForge.Iron, X(26), Y(22), X(46), Y(22), X(52), Y(30), X(76), Y(30), X(82), Y(22), X(102), Y(22), X(102), Y(26), X(83), Y(26), X(77), Y(34), X(51), Y(34), X(45), Y(26), X(26), Y(26));
            forge.Slab(4, 0.03f, ArtyForge.Iron, X(44), Y(46), X(84), Y(46), X(84), Y(53), X(44), Y(53));
            forge.Slab(3, 0.8f, ArtyForge.Brass, X(41), Y(43), X(87), Y(43), X(87), Y(56), X(41), Y(56));
            foreach (float y in new[] { 66f, 90f }) forge.Slab(3, 0.62f, ArtyForge.Iron, X(12), Y(y), X(116), Y(y), X(116), Y(y + 6), X(12), Y(y + 6));
            foreach (float y in new[] { 36f, 69f, 93f })
                foreach (float x in new[] { 20f, 40f, 64f, 88f, 108f }) if (y > 40 || x < 30 || x > 100) forge.Ball(X(x), Y(y), 2.6f * s, 5, ArtyForge.Brass);
            if (fill == 1)
                for (int i = 0; i < 4; i++)
                {
                    float x = 30 + 22.6f * i;
                    forge.Tube(X(x), Y(6), X(x), Y(26), 2 * s, 3 * s, 2, ArtyForge.Iron);
                    for (int k = 0; k < 3; k++) forge.Tube(X(x), Y(10 + 5 * k), X(x), Y(12.6f + 5 * k), 5 * s, 5 * s, 3, ArtyForge.Brass);
                    forge.Ball(X(x), Y(5), 4.6f * s, 6, ArtyForge.Hot);
                }
            if (fill == 2)
            {
                forge.Tube(X(18), Y(8), X(110), Y(8), 4 * s, 4 * s, 4, ArtyForge.Brass);
                foreach (float x in new[] { 20f, 108f }) forge.Tube(X(x), Y(8), X(x), Y(30), 2.4f * s, 2.4f * s, 3, ArtyForge.Iron);
                forge.Tube(X(24), Y(8), X(104), Y(8), 1.8f * s, 1.8f * s, 12, ArtyForge.Hot);
            }
            for (int y = (int)floor; y < high; y++)
                for (int x = 0; x < size; x++) forge.Cut(x, y);
            var image = new PixelImage(size, high);
            forge.Draw(image, r, ArtyWorn(worn), 1, 4);
            return image;
        }

        // What comes out of a barrel, thrown to +x from the left edge: one ball forward on a neck, nothing to the sides, so that it says
        // which way the shot went. Step 0 to 4: the flash, the fire, torn, soot, wisps. Fill picks its rags.
        static PixelImage ArtyBlastArt(Rgba[] r, int size, int step, int variant)
        {
            var image = new PixelImage(size, size);
            float grown = step == 0 ? 0.7f : step == 1 ? 0.9f : 1, hot = 1.05f - 0.27f * step, c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size / grown, v = (y + 0.5f - c) / c / grown;
                    float rag = ArtyLump(x + variant * 73 - step * 7, y + variant * 31, Math.Max(3, size / 26)) - 0.5f;
                    // The ball, driven forward on a neck.
                    float bu = (u - 0.58f) / 0.4f, bv = v / 0.4f, ball = (float)Math.Sqrt(bu * bu + bv * bv), neck = u < 0.62f ? Math.Abs(v) / (0.09f + 0.34f * u) : 9;
                    float off = Math.Min(ball, neck) + 0.55f * rag;
                    // (Ragged at the back too, not cut off by the picture's edge.)
                    float lip = (x + 0.5f) / size;
                    if (lip < 0.12f) off += (0.12f - lip) * 9 * Math.Min(1, Math.Abs(v) * 5);
                    if (off > 1) continue;
                    float heat = hot * (1.2f - off * 0.75f) - 0.15f * u + 0.2f * rag;
                    if (step >= 2 && ArtyLump(x + variant * 41, y + step * 9, Math.Max(4, size / 20)) < 0.14f + 0.17f * (step - 2)) continue;
                    Rgba colour = heat > 0.84f ? r[0] : heat > 0.62f ? r[1] : heat > 0.36f ? Shade5(r, 0.4f + (0.62f - heat), x, y) : heat > 0.16f ? r[3] : r[4];
                    Soft(image, x, y, colour, off > 0.88f ? 0.7f : 1);
                }
            return image;
        }

        // A shell going in: earth and stone thrown up out of one place in spikes, fire at the root of it. Its foot is a fifth above the
        // picture's bottom. Step 0 to 5: the flash low and wide, up, at its height, falling, dust, wisps. Fill: 0 earth, 4 all fire; the rest picks.
        static PixelImage ArtyFountainArt(Rgba[] r, int size, int step, int fill)
        {
            var image = new PixelImage(size, size);
            bool fire = fill >= 4;
            int variant = fill & 3;
            float tall = step == 0 ? 0.42f : step == 1 ? 0.78f : step == 2 ? 0.98f : step == 3 ? 0.9f : 0.78f, wide = step == 0 ? 0.62f : step == 1 ? 0.74f : 0.8f + 0.04f * step, cx = size / 2f, foot = size * 0.8f;
            var earth = new[] { new Rgba(226, 196, 150), new Rgba(168, 132, 98), new Rgba(116, 88, 72), new Rgba(74, 56, 54), new Rgba(40, 32, 38) };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - cx) / (size / 2f), v = (foot - y - 0.5f) / foot;
                    float rag = ArtyLump(x + variant * 57, y + step * 11 + variant * 23, Math.Max(3, size / 24)) - 0.5f;
                    float off;
                    if (v < 0) off = (float)Math.Sqrt(u * u / (wide * wide * 0.72f) + v * v * 22) + 0.35f * rag;
                    else
                    {
                        // Spikes fanning out of the root: each its own height.
                        double a = Math.Atan2(v, u) * 180 / Math.PI;
                        float far = (float)Math.Sqrt(u * u / (wide * wide) + v * v / (tall * tall));
                        float spikes = 0.68f + 0.32f * Math.Abs((float)Math.Sin((a + variant * 17) * Math.PI / 180 * 5.5)) * (0.6f + 0.8f * PixelNoise.Value((int)((a + variant * 17) / 32.7), variant, 340));
                        float upright = 0.55f + 0.45f * (float)Math.Pow(Math.Sin(a * Math.PI / 180), 1.3);
                        off = far / Math.Max(0.1f, spikes * upright) + 0.42f * rag;
                    }
                    if (off > 1) continue;
                    if (step >= 3 && ArtyLump(x + variant * 29, y - step * 13, Math.Max(4, size / 18)) < 0.2f + 0.16f * (step - 3) + 0.18f * v) continue;
                    float root = (float)Math.Sqrt(u * u * 2.2f + Math.Max(0, v) * Math.Max(0, v) * (fire ? 1 : 2.6f)), heat = (step == 0 ? 1.3f : step == 1 ? 1.08f : step == 2 ? 0.82f : step == 3 ? 0.46f : 0.1f) - root * (fire ? 0.85f : 1.35f) + 0.25f * rag;
                    Rgba colour;
                    if (heat > 0.16f) colour = heat > 0.86f ? r[0] : heat > 0.64f ? r[1] : heat > 0.38f ? Shade5(r, 0.42f + (0.64f - heat), x, y) : r[3];
                    else if (fire) colour = heat > -0.1f ? r[3] : r[4];
                    else colour = Shade5(earth, 0.3f + 0.5f * off * off + 0.2f * (u + 0.4f) - 0.2f * rag, x, y);
                    Soft(image, x, y, colour, (off > 0.88f ? 0.75f : 1) * (step == 5 ? 0.7f : 1));
                }
            return image;
        }

        // What a shell leaves in the floor: a bowl with a broken rim and cracks out of it. Step: 0 white hot, 1 glowing, 2 dull, 3 cold and grown over.
        static PixelImage ArtyCraterArt(Rgba[] r, int size, int step, int variant)
        {
            int high = (int)(size * 0.8f);
            var image = new PixelImage(size, high);
            var earth = new[] { new Rgba(150, 126, 108), new Rgba(104, 84, 78), new Rgba(70, 56, 58), new Rgba(42, 34, 40), new Rgba(20, 16, 24) };
            for (int y = 0; y < high; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2 - 1, v = (y + 0.5f) / high * 2 - 1, far = (float)Math.Sqrt(u * u + v * v);
                    double a = Math.Atan2(v, u);
                    float edge = 0.56f + 0.05f * (float)Math.Sin(a * 5 + variant) + 0.04f * (float)Math.Sin(a * 11 + 2 * variant), rag = ArtyLump(x + variant * 37, y, Math.Max(3, size / 22)) - 0.5f;
                    if (far < edge)
                    {
                        float deep = far / edge, heat = (step == 0 ? 1.15f : step == 1 ? 0.8f : step == 2 ? 0.36f : -1) - deep * 0.8f + 0.5f * rag;
                        Rgba colour = heat > 0.7f ? r[0] : heat > 0.48f ? r[1] : heat > 0.26f ? r[2] : heat > 0.08f ? r[3] : earth[deep > 0.8f && v > 0 ? 2 : deep > 0.6f ? 3 : 4];
                        Soft(image, x, y, colour, step == 3 ? 0.75f : 0.95f);
                        continue;
                    }
                    if (far < edge + 0.12f + 0.16f * rag) { Soft(image, x, y, earth[v < -0.1f ? 0 : v < 0.3f ? 1 : 2], step == 3 ? 0.6f : 0.95f); continue; }
                    double ray = a / (2 * Math.PI) * 9 + variant * 0.3 + 0.5f * Math.Sin(far * 7 + variant);
                    float line = Math.Abs((float)(ray - Math.Round(ray))) * far * 0.7f;
                    float reach = 0.74f + 0.26f * PixelNoise.Value((int)Math.Round(ray), variant, 341);
                    if (far < reach && line < 0.022f * (1 - 0.6f * (far - edge) / 0.45f)) Soft(image, x, y, step <= 1 ? r[step == 0 ? 1 : 2] : earth[4], step == 3 ? 0.6f : 0.9f);
                }
            return image;
        }

        // Case shot out of three mouths, to +x from the left edge: a fan of hot strokes each with its ball at the head, further out as
        // step goes 0 to 4. Fill 0: 80 degrees across; 1: 130; 2: 80 and cold, each ball with splinters.
        static PixelImage ArtyFanArt(Rgba[] r, int size, int step, int fill)
        {
            float half = fill == 1 ? 65 : 40;
            int high = Math.Min(2 * size, (int)(2 * size * ArtySin(half)) + 8), count = fill == 1 ? 21 : 15;
            var image = new PixelImage(size, high);
            float cy = high / 2f, line = Math.Max(1, size / 70f);
            // The powder behind them, thick at the mouths.
            for (int y = 0; y < high; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f - cy) / size, far = (float)Math.Sqrt(u * u + v * v);
                    double a = Math.Atan2(v, u) * 180 / Math.PI;
                    if (Math.Abs(a) > half) continue;
                    float rag = ArtyLump(x + step * 9, y + 50, Math.Max(3, size / 20)), front = step == 0 ? 0.45f : step == 1 ? 0.72f : 0.8f, tail = step < 2 ? 0 : 0.2f * (step - 1);
                    if (far > front * (0.75f + 0.4f * rag) || far < tail * rag) continue;
                    float heat = (step == 0 ? 1.1f : step == 1 ? 0.86f : step == 2 ? 0.55f : 0.3f) - far * 0.85f + 0.35f * (rag - 0.5f);
                    if (step >= 2 && rag < 0.3f + 0.12f * (step - 2)) continue;
                    Rgba colour = heat > 0.66f ? r[0] : heat > 0.46f ? r[1] : heat > 0.24f ? r[2] : r[3];
                    Soft(image, x, y, colour, 0.85f - 0.14f * step);
                }
            for (int i = 0; i < count; i++)
            {
                double a = -half * 0.96 + (i + 0.5) * 2 * half * 0.96 / count + 3 * (PixelNoise.Value(i, 3, 342) - 0.5);
                float pace = 0.8f + 0.2f * PixelNoise.Value(i, 5, 342), head = size * Math.Min(0.96f, (0.34f + 0.2f * step) * pace), tail = step >= 3 ? head * 0.72f : step == 2 ? head * 0.5f : size * 0.08f;
                if (step == 4 && i % 3 == 0) continue;
                for (float d = tail; d <= head; d += 0.5f)
                {
                    float u = (d - tail) / Math.Max(1, head - tail), wide = line * (0.3f + 0.9f * u);
                    for (float w = -wide; w <= wide; w += 0.5f) Soft(image, (int)(ArtyCos(a) * d - ArtySin(a) * w), (int)(cy + ArtySin(a) * d + ArtyCos(a) * w), u > 0.86f ? r[0] : u > 0.55f ? r[1] : r[2], 0.35f + 0.65f * u);
                }
                float bx = ArtyCos(a) * head, by = cy + ArtySin(a) * head, R = line * 2.2f;
                for (int y = (int)(by - R); y <= by + R; y++)
                    for (int x = (int)(bx - R); x <= bx + R; x++)
                    {
                        float q = ((x + 0.5f - bx) * (x + 0.5f - bx) + (y + 0.5f - by) * (y + 0.5f - by)) / (R * R);
                        if (q < 1) Soft(image, x, y, q < 0.4f ? r[0] : q < 0.75f ? r[1] : r[3], 1);
                    }
                if (fill == 2)
                    for (int k = 0; k < 6; k++)
                        for (float d = R; d < R * 2.8f; d += 0.5f) Soft(image, (int)(bx + ArtyCos(k * 60 + 17 * i) * d), (int)(by + ArtySin(k * 60 + 17 * i) * d), d < R * 1.9f ? r[0] : r[1], 0.9f);
            }
            return image;
        }

        // A round gauge with a needle: step 0 empty to 6 full, 7 past full and all its glass alight.
        static PixelImage ArtyGaugeArt(Rgba[] r, int size, int step, int worn)
        {
            var forge = new ArtyForge(size, size);
            float R = size / 2f - 1, c = size / 2f;
            forge.Rim(c, c, R, R * 0.8f, 4, ArtyForge.Brass);
            for (int i = 0; i < 8; i++) forge.Ball(c + ArtyCos(i * 45 + 22) * R * 0.9f, c + ArtySin(i * 45 + 22) * R * 0.9f, Math.Max(1.2f, R * 0.05f), 12, ArtyForge.Iron);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - c) / R, v = (y + 0.5f - c) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > 0.8f) continue;
                    // 0 at the lower left, round over the top to the lower right.
                    double turn = (Math.Atan2(v, u) * 180 / Math.PI + 360 - 135 + 360) % 360 / 270;
                    bool dial = turn <= 1 && far > 0.6f;
                    if (dial && turn <= step / 6.0 + 0.01) forge.Set(x, y, 3, step == 7 ? 1 : 0.55f + 0.4f * (float)turn, ArtyForge.Hot);
                    else if (dial) forge.Set(x, y, 2, 0.24f, ArtyForge.Iron);
                    else forge.Set(x, y, 1, step == 7 && far < 0.6f ? 0.62f - 0.2f * far : 0.1f + 0.05f * v, step == 7 && far < 0.6f ? ArtyForge.Brass : ArtyForge.Iron);
                }
            for (int i = 0; i <= 6; i++)
            {
                double a = 135 + 45 * i;
                forge.Tube(c + ArtyCos(a) * R * 0.52f, c + ArtySin(a) * R * 0.52f, c + ArtyCos(a) * R * 0.6f, c + ArtySin(a) * R * 0.6f, R * 0.03f, R * 0.03f, 6, ArtyForge.Brass);
            }
            double needle = 135 + 45 * Math.Min(6.3, step);
            forge.Tube(c - ArtyCos(needle) * R * 0.16f, c - ArtySin(needle) * R * 0.16f, c + ArtyCos(needle) * R * 0.66f, c + ArtySin(needle) * R * 0.66f, R * 0.07f, R * 0.02f, 14, ArtyForge.Iron);
            forge.Rim(c, c, R * 0.12f, 0, 20, ArtyForge.Brass, 0, 0.3f);
            var image = new PixelImage(size, size);
            forge.Draw(image, r, ArtyWorn(worn), 1, 4);
            return image;
        }

        // A crane's hook on its chain, seen from its side: the block with its two wheels, and the hook as thick as an arm.
        static PixelImage ArtyHookArt(Rgba[] r, int size, int worn)
        {
            int wide = size / 2;
            var forge = new ArtyForge(wide, size);
            float s = size / 160f, c = wide / 2f;
            float X(float x) => x * s;
            for (int i = 0; i < 5; i++)
            {
                float y = X(7 + 13 * i);
                if (i % 2 == 0) forge.Rim(c, y, 8 * s, 4.4f * s, 0, ArtyForge.Iron, 0.05f, 0, 0.62f);
                else forge.Tube(c, y - 7 * s, c, y + 7 * s, 2.6f * s, 2.6f * s, 2, ArtyForge.Iron, 0.1f);
            }
            forge.Slab(4, 0.5f, ArtyForge.Iron, c - X(17), X(66), c + X(17), X(66), c + X(13), X(98), c - X(13), X(98));
            forge.Slab(5, 0.8f, ArtyForge.Iron, c - X(17), X(66), c + X(17), X(66), c + X(16.4f), X(70), c - X(16.4f), X(70));
            forge.Rim(c, X(82), 10 * s, 3 * s, 8, ArtyForge.Brass);
            forge.Rim(c, X(82), 4 * s, 0, 10, ArtyForge.Iron, 0.2f);
            forge.Tube(c, X(96), c, X(108), 5 * s, 5 * s, 3, ArtyForge.Brass);
            // The hook: most of a ring, thickest at the bottom and drawn out to a point.
            for (int i = 0; i < 34; i++)
            {
                double a = -90 + i * 7.2;
                float u = i / 33f, R = 20 * s, thick = (u < 0.5f ? 4.6f + 4.4f * u * 2 : 9 - 6.6f * (u - 0.5f) * 2) * s;
                forge.Ball(c + ArtyCos(a) * R, X(127) + ArtySin(a) * R, thick, 2, ArtyForge.Iron, 0.05f);
            }
            var image = new PixelImage(wide, size);
            forge.Draw(image, r, ArtyWorn(worn), 1, 4);
            return image;
        }

        // A screen of wire and light let down round a place, looked at from before: arched, a net of links, brightest at the edge. Step 0 to 3
        // it is raised; 4 struck: the links about the middle white.
        static PixelImage ArtyTentArt(Rgba[] r, int size, int step)
        {
            int high = (int)(size * 0.62f);
            var image = new PixelImage(size, high);
            float up = Math.Min(1, (step + 1) / 4f), cell = Math.Max(5, size / 22f);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2 - 1, v = 1 - (y + 0.5f) / high, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > 1 || v > up) continue;
                    float edge = 1 - far, a = (x + y) % cell, b = (x - y + 8 * size) % cell;
                    bool wire = a < 1 || b < 1, knot = a < 1.6f && b < 1.6f;
                    float hit = step == 4 ? Math.Max(0, 1 - (float)Math.Sqrt(u * u + (v - 0.45f) * (v - 0.45f)) / 0.5f) : 0;
                    if (edge < 0.035f) Soft(image, x, y, r[0], 0.95f);
                    else if (edge < 0.08f) Soft(image, x, y, r[1], 0.7f);
                    else if (knot) Soft(image, x, y, r[hit > 0.2f ? 0 : 1], 0.6f + 0.4f * hit);
                    else if (wire) Soft(image, x, y, r[hit > 0.3f ? 0 : 2], 0.3f + 0.35f * (1 - edge) + 0.4f * hit);
                    else if (hit > 0.1f || edge < 0.22f) Soft(image, x, y, r[2], 0.12f + 0.4f * hit + 0.3f * Math.Max(0, 0.22f - edge));
                }
            return image;
        }

        // ---- pieces at their own size ----

        public const int PartLeg = 0, PartBarrel = 1, PartBell = 2, PartBelt = 3, PartBase = 4, PartTube = 5, PartCrate = 6, PartPlate = 7;

        // One of a bunker's plates, standing along the ring (step: where on it, in sixteenths; a half turn on it is the same
        // again), its foot two thirds down the picture. Fill: 1 the far side, low, its inside and its struts to be seen; 2 live;
        // 4 with a bar of glass. Worn: how far it is still in the ground.
        static PixelImage ArtyWallArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            var forge = new ArtyForge(size, size);
            bool back = (fill & 1) != 0;
            float a = step * 22.5f * (float)Math.PI / 180, tx = -(float)Math.Sin(a), ty = -(float)Math.Cos(a) * 0.86f, nx = (float)Math.Cos(a), ny = -(float)Math.Sin(a) * 0.86f;
            if (back) { nx = -nx; ny = -ny; }
            // (For the picture's y goes down: n now looks out of the ring on the near side and into it on the far one.)
            int high = (back ? 9 : 13) * (3 - worn) / 3;
            float cx = size / 2f, cy = size * 0.6875f, half = 6.4f, thick = 1.6f;
            float face = 0.5f - 0.3f * nx * (back ? -0.5f : 1);
            for (int h = 0; h <= high; h++)
            {
                // Its top corners are cut off.
                float w = half - Math.Max(0, h - high + 2) * 0.9f;
                bool top = h == high, band = h == 3 || h == high - 3;
                forge.Slab(h, top ? 0.95f : band ? face + 0.2f : face, ArtyForge.Iron, cx - tx * w - nx * thick, cy - h - ty * w - ny * thick, cx + tx * w - nx * thick, cy - h + ty * w - ny * thick,
                    cx + tx * w + nx * thick, cy - h + ty * w + ny * thick, cx - tx * w + nx * thick, cy - h - ty * w + ny * thick);
            }
            if (high > 6)
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = cx + tx * 3.6f * side + nx * (thick + 0.5f), y = cy + ty * 3.6f * side + ny * (thick + 0.5f);
                    // Struts, on whichever side leans on the ground inside; rivets on the face turned to us.
                    if (back) forge.Tube(x, y - high * 0.7f, x + nx * 4, y + ny * 4 + 1, 0.8f, 0.8f, high + 2, ArtyForge.Wood);
                    else forge.Ball(x, y - high * 0.55f, 1, high + 2, ArtyForge.Brass);
                }
            if ((fill & 2) != 0 && high > 6) { forge.Tube(cx, cy - high - 4, cx, cy - high, 1, 1.4f, high + 2, ArtyForge.Brass); forge.Ball(cx, cy - high - 4, 1.8f, high + 3, ArtyForge.Hot); }
            if ((fill & 4) != 0 && high > 6) forge.Tube(cx - tx * half, cy - high - 2 - ty * half, cx + tx * half, cy - high - 2 + ty * half, 1, 1, high + 2, ArtyForge.Hot);
            var image = new PixelImage(size, size);
            forge.Draw(image, r);
            return image;
        }

        // What is left of a gun (MarkWreck): a leg, a barrel, a torn bell, a belt box, the scorched foot it stood on, a mortar's tube,
        // half a crate, a plate. Laid along x, to be turned as it flies. Fill 1: still glowing.
        static PixelImage ArtyPartArt(Rgba[] r, int size, int step, int fill)
        {
            bool flat = step == PartBase;
            var forge = new ArtyForge(size, size, !flat);
            float m = size / 2f, s = size / 16f;
            byte iron = fill == 1 ? ArtyForge.Hot : ArtyForge.Iron, brass = fill == 1 ? ArtyForge.Hot : ArtyForge.Brass;
            switch (step)
            {
                case PartLeg:
                    forge.Tube(m - 6 * s, m + s, m + 5 * s, m - s, 1.3f * s, 1.5f * s, 0, ArtyForge.Wood);
                    forge.Ball(m + 5 * s, m - s, 1.9f * s, 1, iron);
                    break;
                case PartBarrel:
                    forge.Tube(m - 7 * s, m, m + 7 * s, m, 1.7f * s, 1.3f * s, 0, iron);
                    forge.Tube(m + 5 * s, m, m + 7.4f * s, m, 2 * s, 2 * s, 1, brass);
                    forge.Tube(m - 7 * s, m, m - 4 * s, m, 2.6f * s, 2.6f * s, 1, iron);
                    break;
                case PartBell:
                    forge.Tube(m - 4 * s, m, m + 2 * s, m, 1.8f * s, 3 * s, 0, iron);
                    forge.Tube(m + 2 * s, m, m + 5 * s, m, 3 * s, 5.4f * s, 1, ArtyForge.Hot);
                    for (int y = 0; y < size; y++) for (int x = (int)(m + 3 * s); x < size; x++) if ((y / (int)Math.Max(1, 2 * s) & 1) == 0 && x > m + 4 * s) forge.Cut(x, y);
                    break;
                case PartBelt:
                    forge.Slab(0, 0.55f, brass, m - 6 * s, m - 3 * s, m + 6 * s, m - 4 * s, m + 5 * s, m + 3 * s, m - 5 * s, m + 4 * s);
                    for (int i = -2; i <= 2; i++) forge.Tube(m + 2.2f * i * s, m - 3 * s, m + 2.2f * i * s, m + 3 * s, 0.8f * s, 0.8f * s, 1, iron);
                    break;
                case PartBase:
                    forge.Rim(m, m, 7.5f * s, 4 * s, 0, ArtyForge.Iron, 0.72f, 0.7f);
                    forge.Ball(m, m, 3.4f * s, -2, ArtyForge.Iron, 0.85f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (45 + 90 * i) * (float)Math.PI / 180;
                        forge.Tube(m + 4 * s * (float)Math.Cos(a), m + 4 * s * (float)Math.Sin(a), m + 7.6f * s * (float)Math.Cos(a), m + 7.6f * s * (float)Math.Sin(a), 1.2f * s, 0.8f * s, 3, fill == 1 ? ArtyForge.Hot : ArtyForge.Iron, 0.5f);
                    }
                    break;
                case PartTube:
                    forge.Tube(m - 5 * s, m, m + 5 * s, m, 3 * s, 2.6f * s, 0, iron);
                    forge.Tube(m + 3.6f * s, m, m + 5.4f * s, m, 3.4f * s, 3.4f * s, 1, brass);
                    break;
                case PartCrate:
                    forge.Slab(0, 0.55f, ArtyForge.Wood, m - 6 * s, m - 4 * s, m + 4 * s, m - 4 * s, m + 6 * s, m, m + 3 * s, m + s, m + 4 * s, m + 4 * s, m - 6 * s, m + 4 * s);
                    forge.Slab(1, 0.9f, ArtyForge.Iron, m - 6 * s, m - 4 * s, m - 4 * s, m - 4 * s, m - 4 * s, m + 4 * s, m - 6 * s, m + 4 * s);
                    break;
                default:
                    forge.Slab(0, 0.5f, iron, m - 5 * s, m - 4 * s, m + 4 * s, m - 5 * s, m + 5 * s, m + 2 * s, m, m + 4 * s, m - 6 * s, m + 3 * s);
                    break;
            }
            var image = new PixelImage(size, size);
            forge.Draw(image, r);
            return image;
        }
    }
}
