using System;

namespace Game.Client
{
    // The gunner's great shapes (Docs/PlayerMotion.md 4): everything a powder magazine holds, as tall as the screen. Cannon
    // seen down the bore, a revolver's drum, a cartridge longer than a man, a belt of them running overhead, a keg going
    // to pieces, a rampart of baskets and stakes, the spades a gun is dug in with, and one rifle that lies across the
    // whole ground. Turned iron and brass, lit as round things are; and the blast itself, torn and white at the heart.
    static partial class SkillFxArt
    {
        // What a frame draws, in its upper bits.
        public const int GunMuzzle = 0, GunTongue = 1, GunDrum = 2, GunRound = 3, GunRifle = 4, GunKeg = 5, GunRampart = 6, GunFan = 7,
            GunBelt = 8, GunSpades = 9, GunPlate = 10, GunFlash = 11, GunRing = 12, GunFurrow = 13;

        // Step: how far along it is, by kind (0 to 7). Fill: rounds in the drum, or its other state (0 to 7). Worn: 0 whole to
        // 3 in pieces.
        public static int GunFrame(int kind, int step = 0, int fill = 0, int worn = 0) => kind * 256 + (step & 7) + 8 * Math.Clamp(fill, 0, 7) + 64 * Math.Clamp(worn, 0, 3);

        static partial void GunnerArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int step = frame & 7, fill = frame >> 3 & 7, worn = frame >> 6 & 3;
            switch (frame >> 8)
            {
                case GunMuzzle: image = GunMuzzleArt(r, size, step, worn); break;
                case GunTongue: image = GunTongueArt(r, size, step, fill); break;
                case GunDrum: image = GunDrumArt(r, size, step, fill, worn); break;
                case GunRound: image = GunRoundArt(r, size, step, worn); break;
                case GunRifle: image = GunRifleArt(r, size, step, fill, worn); break;
                case GunKeg: image = GunKegArt(r, size, step, worn); break;
                case GunRampart: image = GunRampartArt(r, size, worn); break;
                case GunFan: image = GunFanArt(r, size, step); break;
                case GunBelt: image = GunBeltArt(r, size, step, worn); break;
                case GunSpades: image = GunSpadesArt(r, size, step, worn); break;
                case GunPlate: image = GunPlateArt(r, size, step, worn); break;
                case GunFlash: image = GunFlashArt(r, size, step); break;
                case GunRing: image = GunRingArt(r, size, step); break;
                default: image = GunFurrowArt(r, size, step, worn); break;
            }
        }

        // Whatever is turned on a lathe: every pixel has its height, its light and what it is made of. Hot things are not lit
        // but give light.
        sealed class GunnerForge
        {
            public const byte Iron = 0, Brass = 1, Wood = 2, Hot = 3;

            public readonly int Width, Height;
            readonly float[] _z, _light;
            readonly byte[] _stuff;
            readonly float _lx, _ly, _lz;

            // `turned`: the picture is turned on the ground with the aim, so it is lit from straight above and not from a side.
            public GunnerForge(int width, int height, bool turned = false)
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
                Rgba[] iron = GunSteel, wood = GunTimber;
                for (int y = 0; y < Height; y++)
                {
                    float left = y < Height * fade ? 1 : 1 - (y - Height * fade) / (Height * (1 - fade));
                    for (int x = 0; x < Width; x++)
                    {
                        int at = y * Width + x;
                        float z = _z[at];
                        if (z == float.MinValue) continue;
                        float gone = worn <= 0 ? 1 : GunLump(x, y, grain) - worn;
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

        static Rgba[] _gunSteel, _gunTimber;
        static Rgba[] GunSteel => _gunSteel ??= new[] { new Rgba(226, 230, 232), new Rgba(158, 164, 176), new Rgba(98, 102, 120), new Rgba(58, 58, 76), new Rgba(28, 26, 38) };
        static Rgba[] GunTimber => _gunTimber ??= new[] { new Rgba(226, 180, 124), new Rgba(176, 122, 76), new Rgba(126, 80, 52), new Rgba(80, 48, 38), new Rgba(38, 24, 26) };

        // Noise in lumps with ragged edges and not in squares.
        static float GunLump(int x, int y, int grain)
        {
            x += (int)(grain * 0.5f * (PixelNoise.Value(y / 2, x / (2 * grain), 313) - 0.5f) + grain * 0.5f * (PixelNoise.Value(x / 2, y / 2, 314) - 0.5f)) + grain;
            y += (int)(grain * 0.8f * (PixelNoise.Value(x / 2, y / (2 * grain), 315) - 0.5f)) + grain;
            x += y / grain % 2 * (grain / 2);
            return PixelNoise.Value(x / grain, y / grain, 311) * 0.75f + PixelNoise.Value(x / (2 * grain + 1), y / (2 * grain + 1), 312) * 0.25f;
        }

        static float GunWorn(int worn) => worn == 0 ? 0 : 0.16f + 0.2f * worn;

        // A great cannon looked at down the bore, on its two wheels. Step: 0 cold, 1 the fire coming up, 2 going off, 3 smoking hot.
        static PixelImage GunMuzzleArt(Rgba[] r, int size, int step, int worn)
        {
            var forge = new GunnerForge(size, size);
            float s = size / 128f, cx = size / 2f, cy = size * 0.44f;
            // The wheels, nearly edge on, and the axle and cheeks between them.
            foreach (int side in new[] { -1, 1 })
            {
                float wx = cx + side * 47 * s, wy = size * 0.66f;
                forge.Rim(wx, wy, 40 * s, 32 * s, 0, GunnerForge.Wood, 0.1f, 0.3f, 0.34f);
                forge.Rim(wx + side * 3 * s, wy, 41 * s, 37 * s, -4 * s, GunnerForge.Iron, 0.2f, 0, 0.34f);
                for (int i = 0; i < 10; i++)
                {
                    double a = i * Math.PI / 5 + 0.2;
                    forge.Tube(wx, wy, wx + (float)Math.Sin(a) * 11.5f * s, wy + (float)Math.Cos(a) * 33 * s, 2.4f * s, 1.8f * s, -2, GunnerForge.Wood, 0.2f);
                }
                forge.Rim(wx, wy, 8 * s, 0, 4 * s, GunnerForge.Brass, 0.15f, 0, 0.6f);
                forge.Slab(-6 * s, 0.34f, GunnerForge.Wood, cx + side * 14 * s, size * 0.5f, cx + side * 34 * s, size * 0.52f, cx + side * 36 * s, size * 0.86f, cx + side * 20 * s, size * 0.92f);
            }
            forge.Tube(cx - 46 * s, size * 0.68f, cx + 46 * s, size * 0.68f, 5 * s, 5 * s, -8 * s, GunnerForge.Iron, 0.25f);
            // The breech swelling out behind, then ring on ring forward to the lip.
            forge.Ball(cx, cy, 44 * s, -30 * s, GunnerForge.Iron, 0.45f);
            forge.Rim(cx, cy, 43 * s, 36 * s, 12 * s, GunnerForge.Brass, 0.25f);
            forge.Rim(cx, cy, 38 * s, 26 * s, 18 * s, GunnerForge.Iron, 0.2f);
            forge.Rim(cx, cy, 34 * s, 22 * s, 26 * s, GunnerForge.Iron, 0);
            forge.Rim(cx, cy, 24.5f * s, 19 * s, 36 * s, GunnerForge.Brass, 0, 0.2f);
            forge.Bore(cx, cy, 19.5f * s, 30 * s, step == 0 ? 0 : step == 1 ? 0.34f : step == 2 ? 1 : 0.18f);
            if (step == 1 || step == 2)
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    forge.Ball(cx + (float)Math.Cos(a) * 28.5f * s, cy + (float)Math.Sin(a) * 28.5f * s, 2.2f * s, 44 * s, GunnerForge.Hot);
                }
            var image = new PixelImage(size, size);
            forge.Draw(image, r, GunWorn(worn), 0.88f);
            return image;
        }

        // The blast out of a barrel, thrown to +x from the left edge: a white spike, fire round it in lobes, smoke at the outside. Step
        // 0 to 3 it grows, tears and goes dark; fill picks which.
        static PixelImage GunTongueArt(Rgba[] r, int size, int step, int variant)
        {
            int high = Math.Max(8, size / 2);
            var image = new PixelImage(size, high);
            float grown = 0.62f + 0.38f * Math.Min(1, step / 1.5f), hot = 1 - step * 0.27f;
            for (int y = 0; y < high; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size / grown, v = (y + 0.5f - high / 2f) / (high / 2f);
                    if (u > 1) continue;
                    // Narrow at the lip, broadest two thirds out, and forked at the tip.
                    float body = 0.16f + 0.8f * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1, 0.06f + 0.94f * Math.Pow(u, 0.8))), 0.8);
                    float lobes = 0.16f * (float)Math.Sin(u * 17 + variant * 2.1f + Math.Sign(v) * 0.9f) + 0.1f * (float)Math.Sin(u * 31 + variant);
                    float rag = GunLump(x + variant * 91 - step * 5, y + 40, Math.Max(3, size / 34)) - 0.5f, fork = 0.3f * u * u * (1 - Math.Abs((float)Math.Cos(v * 7 + variant)));
                    float off = Math.Abs(v) / Math.Max(0.05f, (body + lobes * body) * (1 - 0.1f * step)) + 0.36f * rag * (0.5f + u) + fork;
                    if (off > 1) continue;
                    float heat = hot * (1.18f - off * (0.55f + 0.7f * u)) - 0.12f * u + 0.16f * rag;
                    if (step >= 2 && GunLump(x + variant * 57, y, Math.Max(4, size / 26)) < 0.16f + 0.17f * (step - 2) + 0.1f * u) continue;
                    Rgba colour = heat > 0.78f ? r[0] : heat > 0.56f ? r[1] : heat > 0.3f ? Shade5(r, 0.42f + (0.56f - heat), x, y) : heat > 0.12f ? r[3] : r[4];
                    Soft(image, x, y, colour, off > 0.86f ? 0.7f : 1);
                }
            return image;
        }

        // The drum of a revolver from behind: six chambers in fluted steel round a pin. Step turns it an eighth of the way to the next
        // chamber; fill of the six are loaded, brass with a hot primer.
        static PixelImage GunDrumArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            var forge = new GunnerForge(size, size);
            float R = size / 2f, turn = step * (float)Math.PI / 24;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    double angle = Math.Atan2(v, u) - turn, sixth = angle * 6 / (2 * Math.PI);
                    float off = Math.Abs((float)(sixth - Math.Floor(sixth)) - 0.5f) * 2;
                    // Flutes scooped out of the edge between the chambers.
                    float scoop = Math.Max(0, 1 - (1 - off) * 2.6f), edge = 0.98f - 0.15f * scoop * scoop * (3 - 2 * scoop);
                    if (far > edge) continue;
                    float lit = 0.5f - 0.3f * (u + v) * far, brim = far > edge - 0.05f ? -0.25f : far > edge - 0.1f ? 0.25f : 0;
                    float brushed = 0.06f * PixelNoise.Value((int)(far * R / 2), 0, 330);
                    forge.Set(x, y, 0, Math.Clamp(lit + brim + brushed, 0.05f, 0.95f), GunnerForge.Iron);
                }
            for (int i = 0; i < 6; i++)
            {
                double a = turn + (i + 0.5) * Math.PI / 3 - Math.PI / 2 - Math.PI / 6;
                float x = R + (float)Math.Cos(a) * R * 0.6f, y = R + (float)Math.Sin(a) * R * 0.6f, wide = R * 0.235f;
                forge.Rim(x, y, wide * 1.12f, wide * 0.86f, 4, GunnerForge.Iron, 0.3f);
                if (i >= fill) { forge.Bore(x, y, wide * 0.95f, 6, 0); continue; }
                forge.Rim(x, y, wide, 0, 10, GunnerForge.Brass, 0.1f, 0.75f);
                forge.Rim(x, y, wide, wide * 0.74f, 14, GunnerForge.Brass);
                forge.Ball(x, y, wide * 0.4f, 16, GunnerForge.Hot);
                forge.Rim(x, y, wide * 0.4f, 0, 30, GunnerForge.Hot);
            }
            forge.Rim(R, R, R * 0.24f, R * 0.12f, 8, GunnerForge.Iron, 0.1f);
            forge.Rim(R, R, R * 0.13f, 0, 10, GunnerForge.Brass, 0, 0.3f);
            // The ratchet's teeth round the pin.
            for (int i = 0; i < 6; i++)
            {
                double a = turn + i * Math.PI / 3;
                forge.Tube(R + (float)Math.Cos(a) * R * 0.2f, R + (float)Math.Sin(a) * R * 0.2f, R + (float)Math.Cos(a + 0.5) * R * 0.32f, R + (float)Math.Sin(a + 0.5) * R * 0.32f, R * 0.05f, R * 0.02f, 9, GunnerForge.Iron);
            }
            var image = new PixelImage(size, size);
            forge.Draw(image, r, GunWorn(worn));
            return image;
        }

        // A cartridge lying along +x, `size` long. Step 0: whole, brass with a steel point; 1: the empty, its mouth still hot; 2: the
        // slug alone, white where it drives the air; 3: the empty with a dent and gone dull.
        static PixelImage GunRoundArt(Rgba[] r, int size, int step, int worn)
        {
            int high = Math.Max(6, 2 * (int)(size * 0.17f));
            var forge = new GunnerForge(size, high, true);
            float mid = high / 2f, wide = high * 0.44f, L = size;
            if (step != 2)
            {
                float end = step == 0 ? 0.62f : 0.72f, dim = step == 3 ? 0.32f : 0;
                forge.Tube(0, mid, 0.045f * L, mid, wide * 1.12f, wide * 1.12f, 2, GunnerForge.Brass, dim);
                forge.Tube(0.045f * L, mid, 0.085f * L, mid, wide * 0.84f, wide * 0.84f, 0, GunnerForge.Brass, 0.5f);
                forge.Tube(0.085f * L, mid, (end - 0.1f) * L, mid, wide, wide * 0.95f, 1, GunnerForge.Brass, dim);
                forge.Tube((end - 0.1f) * L, mid, (end - 0.04f) * L, mid, wide * 0.95f, wide * 0.76f, 1, GunnerForge.Brass, dim);
                forge.Tube((end - 0.04f) * L, mid, end * L, mid, wide * 0.76f, wide * 0.76f, 2, GunnerForge.Brass, dim);
                forge.Tube(0.3f * L, mid, 0.33f * L, mid, wide * 0.96f, wide * 0.96f, 3, GunnerForge.Iron, 0.2f);
                if (step == 1)
                    for (int y = 0; y < high; y++)
                        for (int x = (int)((end - 0.05f) * L); x < end * L; x++)
                            if (Math.Abs(y + 0.5f - mid) < wide * 0.6f) forge.Set(x, y, 40, 0.9f - Math.Abs(y + 0.5f - mid) / wide * 0.6f, GunnerForge.Hot);
            }
            if (step == 0 || step == 2)
            {
                float from = step == 0 ? 0.62f : 0.2f, neck = step == 0 ? 0.7f : 0.92f, long_ = 1 - from;
                const int slices = 12;
                forge.Tube(from * L, mid, (from + long_ * 0.3f) * L, mid, wide * neck, wide * neck, 1, GunnerForge.Iron);
                for (int i = 0; i < slices; i++)
                {
                    float a = i / (float)slices, b = (i + 1f) / slices;
                    forge.Tube((from + long_ * (0.3f + 0.7f * a)) * L, mid, (from + long_ * (0.3f + 0.7f * b)) * L + 0.6f, mid, wide * neck * (float)Math.Sqrt(1 - a * a * 0.98f), wide * neck * (float)Math.Sqrt(Math.Max(0.004, 1 - b * b * 0.98f)), 1, GunnerForge.Iron, 0.04f);
                }
                forge.Tube((from + long_ * 0.1f) * L, mid, (from + long_ * 0.16f) * L, mid, wide * neck * 1.04f, wide * neck * 1.04f, 2, GunnerForge.Brass);
                if (step == 2)
                    for (int y = 0; y < high; y++)
                        for (int x = 0; x < size; x++)
                        {
                            float v = Math.Abs(y + 0.5f - mid) / wide, u = x / L, shell = (float)Math.Sqrt(Math.Max(0, (u - 0.36f) / 0.64f));
                            // Fire blown back round the point, and the tail burning behind it.
                            if (u > 0.36f && Math.Abs(v - 0.98f * (float)Math.Sqrt(Math.Max(0, 1.02f - shell * shell * shell * shell))) < 0.13f) forge.Set(x, y, 40, 0.95f - 0.4f * (1 - u), GunnerForge.Hot);
                            if (u < 0.24f && v < 0.85f * u / 0.24f + 0.2f * (PixelNoise.Value(x / 2, y / 2, 333) - 0.5f)) forge.Set(x, y, 40, 0.35f + 2.4f * u - 0.3f * v, GunnerForge.Hot);
                        }
            }
            var image = new PixelImage(size, high);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // Where along its length the great rifle's hammer and its muzzle are.
        public const float GunRifleBreech = 0.24f;

        // The rifle that lies along the aim, looked down on: the stock at the left, the lock with its two hammers, the long eight-sided
        // barrel bound in brass, the glass on top of it. Step: how much of it there is yet, from the stock out (0 a fifth to 4 all of
        // it), 5 lit down its length, 6 its muzzle peeled open. Fill 1: the hammers back.
        static PixelImage GunRifleArt(Rgba[] r, int size, int step, int fill, int worn)
        {
            int high = Math.Max(12, 2 * (int)(size * 0.085f));
            var forge = new GunnerForge(size, high, true);
            float L = size, mid = high / 2f, w = high / 2f;
            const byte iron = GunnerForge.Iron, brass = GunnerForge.Brass, wood = GunnerForge.Wood;
            // Stock: broad at the butt, drawn in at the wrist.
            forge.Tube(0.004f * L, mid, 0.02f * L, mid, w * 0.62f, w * 0.64f, 4, brass, 0.1f);
            forge.Tube(0.02f * L, mid, 0.13f * L, mid, w * 0.62f, w * 0.34f, 0, wood);
            forge.Tube(0.13f * L, mid, 0.18f * L, mid, w * 0.34f, w * 0.42f, 0, wood);
            forge.Tube(0.18f * L, mid, 0.5f * L, mid, w * 0.52f, w * 0.42f, -2, wood, 0.1f);
            // Lock plates and the hammers beside the breech, laid back when they are cocked.
            forge.Slab(6, 0.55f, iron, 0.17f * L, mid - w * 0.66f, 0.29f * L, mid - w * 0.56f, 0.29f * L, mid + w * 0.56f, 0.17f * L, mid + w * 0.66f);
            foreach (int side in new[] { -1, 1 })
            {
                float px = 0.2f * L, py = mid + side * w * 0.62f, hx = fill > 0 ? 0.15f * L : 0.245f * L, hy = mid + side * w * (fill > 0 ? 0.86f : 0.36f);
                forge.Tube(px, py, hx, hy, w * 0.13f, w * 0.1f, 16, iron);
                forge.Ball(hx, hy, w * 0.17f, 18, brass);
                forge.Ball(px, py, w * 0.15f, 18, brass);
                forge.Tube(0.27f * L, mid + side * w * 0.3f, 0.29f * L, mid + side * w * 0.3f, w * 0.1f, w * 0.1f, 14, fill > 0 ? GunnerForge.Hot : brass);
            }
            // Barrel: its flats, its bands, the swell at the muzzle.
            forge.Tube(0.22f * L, mid, 0.98f * L, mid, w * 0.4f, w * 0.3f, 8, iron, 0, 4);
            foreach (float band in new[] { 0.32f, 0.5f, 0.66f, 0.82f }) forge.Tube(band * L, mid, (band + 0.014f) * L, mid, w * 0.46f, w * 0.44f, 12, brass);
            forge.Tube(0.94f * L, mid, 0.995f * L, mid, w * 0.38f, w * 0.44f, 12, iron);
            forge.Tube(0.985f * L, mid, L, mid, w * 0.46f, w * 0.46f, 16, brass);
            // The glass over the breech.
            forge.Tube(0.25f * L, mid, 0.42f * L, mid, w * 0.17f, w * 0.17f, 26, iron, 0.1f);
            forge.Tube(0.235f * L, mid, 0.26f * L, mid, w * 0.24f, w * 0.22f, 28, brass);
            forge.Tube(0.41f * L, mid, 0.45f * L, mid, w * 0.2f, w * 0.27f, 28, brass);
            forge.Tube(0.45f * L, mid, 0.456f * L, mid, w * 0.24f, w * 0.24f, 30, GunnerForge.Hot);
            if (step == 5)
                for (int y = 0; y < high; y++)
                    for (int x = (int)(0.46f * L); x < L; x++)
                    {
                        float v = Math.Abs(y + 0.5f - mid) / w;
                        if (v < 0.1f + 0.05f * PixelNoise.Value(x / 5, 0, 335)) forge.Set(x, y, 60, 1 - v * 2, GunnerForge.Hot);
                    }
            if (step == 6)
            {
                // Burst: the end of it opened out in long strips, hot inside.
                for (int y = 0; y < high; y++) for (int x = (int)(0.72f * L); x < size; x++) forge.Cut(x, y);
                for (int i = -2; i <= 2; i++)
                {
                    float x0 = 0.71f * L, bend = i * w * 0.34f, y0 = mid + i * w * 0.14f;
                    float x1 = 0.8f * L, y1 = y0 + bend * 0.7f, x2 = (0.9f - 0.028f * Math.Abs(i)) * L, y2 = Math.Clamp(y1 + bend * 1.1f, 2, high - 2);
                    forge.Tube(x0, y0, x1, y1, w * 0.13f, w * 0.12f, 14, iron);
                    forge.Tube(x1, y1, x2, y2, w * 0.12f, w * 0.03f, 14, iron);
                    forge.Tube(x0, y0, x1, y1, w * 0.05f, w * 0.03f, 40, GunnerForge.Hot);
                }
                for (int y = 0; y < high; y++)
                    for (int x = (int)(0.66f * L); x < 0.76f * L; x++)
                    {
                        float v = Math.Abs(y + 0.5f - mid) / w, u = (x - 0.66f * L) / (0.1f * L);
                        if (v < 0.34f * u) forge.Set(x, y, 50, 0.4f + 0.6f * u - v, GunnerForge.Hot);
                    }
            }
            var image = new PixelImage(size, high);
            float seen = step >= 4 ? 2 : 0.24f + 0.2f * step;
            if (seen < 1)
                for (int y = 0; y < high; y++)
                    for (int x = 0; x < size; x++)
                        if (x / L > seen + 0.05f * (PixelNoise.Value(x / 6, y / 4, 336) - 0.5f)) forge.Cut(x, y);
            forge.Draw(image, r, GunWorn(worn), 1, 6);
            return image;
        }

        // A powder keg, standing. Step 0: whole, but swollen and lit between its staves; 1: the staves springing; 2: thrown open like a
        // flower round the fire, its hoops coming off; 3: staves and hoops flying.
        static PixelImage GunKegArt(Rgba[] r, int size, int step, int worn)
        {
            var forge = new GunnerForge(size, size);
            float s = size / 128f, cx = size / 2f, cy = size * 0.56f;
            if (step <= 1)
            {
                const int staves = 9;
                float swell = step == 0 ? 1 : 1.16f, gap = step == 0 ? 0.5f : 2.4f;
                for (int i = 0; i < staves; i++)
                {
                    float a = (i - (staves - 1) / 2f) / (staves / 2f) * 1.35f, off = (float)Math.Sin(a), up = (float)Math.Cos(a);
                    float belly = 38 * swell * off * s, end = 29 * off * s * (step == 0 ? 1 : 1.2f), wide = (6.4f * up + 1) * s - gap * 0.4f;
                    float dim = 0.3f * Math.Max(0, off) + 0.1f;
                    forge.Tube(cx + end, cy - 42 * s, cx + belly, cy, wide * 0.85f, wide, 10 * up, GunnerForge.Wood, dim);
                    forge.Tube(cx + belly, cy, cx + end, cy + 40 * s, wide, wide * 0.85f, 10 * up, GunnerForge.Wood, dim);
                }
                for (int y = (int)(cy - 40 * s); y < cy + 38 * s; y++)
                    for (int x = (int)(cx - 36 * s); x < cx + 36 * s; x++)
                        if (Math.Abs(x - cx) < (34 - 0.0062f * (y - cy) * (y - cy) / (s * s)) * s * swell - 4 * s) forge.Set(x, y, -20, 0.95f - Math.Abs(y - cy) / (60 * s), GunnerForge.Hot);
                foreach (float at in new[] { -30f, -14f, 14f, 29f })
                    for (int k = -20; k < 20; k++)
                    {
                        float a0 = k / 20f * 1.4f, a1 = (k + 1) / 20f * 1.4f, wide = (39.5f - 0.0105f * at * at) * swell * s;
                        forge.Tube(cx + (float)Math.Sin(a0) * wide, cy + at * s + (float)Math.Cos(a0) * 4 * s, cx + (float)Math.Sin(a1) * wide, cy + at * s + (float)Math.Cos(a1) * 4 * s, 2.6f * s, 2.6f * s, 24 * (float)Math.Cos(a0) + 4, GunnerForge.Iron, 0.15f);
                    }
                forge.Rim(cx, cy - 42 * s, 9 * s, 0, 2, GunnerForge.Wood, 0.1f, 0.6f, 3.2f);
                forge.Ball(cx + 5 * s, cy - 46 * s, 5 * s, 6, GunnerForge.Hot);
            }
            else
            {
                bool flying = step == 3;
                float inner = flying ? 24 : 9, outer = flying ? 58 : 50;
                for (int i = 0; i < 11; i++)
                {
                    double a = (i + 0.3) * 2 * Math.PI / 11 + 0.24 * (PixelNoise.Value(i, 0, 337) - 0.5);
                    float far = outer * (0.86f + 0.2f * PixelNoise.Value(i, 1, 337)), dx = (float)Math.Cos(a), dy = (float)Math.Sin(a) * 0.92f, bow = (i % 2 == 0 ? 1 : -1) * 5 * s;
                    float x0 = cx + dx * inner * s, y0 = cy - 4 * s + dy * inner * s, x2 = cx + dx * far * s, y2 = cy - 4 * s + dy * far * s, x1 = (x0 + x2) / 2 - dy * bow, y1 = (y0 + y2) / 2 + dx * bow;
                    float wide = (flying ? 4.4f : 6.2f) * s;
                    forge.Tube(x0, y0, x1, y1, wide * 0.8f, wide, 6, GunnerForge.Wood);
                    forge.Tube(x1, y1, x2, y2, wide, wide * 0.7f, 6, GunnerForge.Wood);
                    forge.Tube(x1 - dy * wide, y1 + dx * wide, x1 + dy * wide, y1 - dx * wide, 1.8f * s, 1.8f * s, 12, GunnerForge.Iron);
                }
                forge.Rim(cx + 18 * s, cy - 34 * s, 19 * s, 15.5f * s, 30, GunnerForge.Iron, 0, 0, flying ? 0.5f : 0.9f);
                forge.Rim(cx - 27 * s, cy + 14 * s, 18 * s, 14.5f * s, 30, GunnerForge.Iron, 0, 0, flying ? 1 : 0.6f);
                if (!flying)
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                        {
                            float u = (x + 0.5f - cx) / (24 * s), v = (y + 0.5f - cy + 4 * s) / (24 * s), far = (float)Math.Sqrt(u * u + v * v), jag = 0.7f + 0.3f * Math.Abs((float)Math.Sin(Math.Atan2(v, u) * 5.5));
                            if (far < jag) forge.Set(x, y, 40, 1.25f - far / jag * 0.9f, GunnerForge.Hot);
                        }
            }
            var image = new PixelImage(size, size);
            forge.Draw(image, r, GunWorn(worn), 1, 4);
            return image;
        }

        // A field work, looked at from in front and a little above: wicker baskets of earth in a row, two high in the middle, sharpened
        // stakes leaning out of the foot of it and a gun port. Half as high as it is wide.
        static PixelImage GunRampartArt(Rgba[] r, int size, int worn)
        {
            int high = size / 2;
            var forge = new GunnerForge(size, high);
            float s = size / 192f, floor = high - 5 * s;
            void Basket(float x, float foot, float wide, float tall, float z, float dim)
            {
                forge.Tube(x, foot - tall, x, foot, wide, wide * 0.92f, z, GunnerForge.Wood, dim);
                // Woven: every other rod in front of the withies.
                for (int row = 0; row < tall / (4 * s); row++)
                    for (int rod = -3; rod <= 3; rod++)
                    {
                        if ((row + rod & 1) != 0) continue;
                        float a = rod / 3.4f * 1.4f, bx = x + (float)Math.Sin(a) * wide * 0.96f, by = foot - tall + (row + 0.5f) * 4 * s;
                        forge.Ball(bx, by, 2.5f * s, z + wide * (float)Math.Cos(a), GunnerForge.Wood, dim * 0.5f);
                    }
                // Earth heaped over the top.
                forge.Ball(x, foot - tall + 1 * s, wide * 0.8f, z - 4 * s, GunnerForge.Wood, 0.55f);
            }
            for (int i = 0; i < 4; i++) Basket(size / 2f + (i - 1.5f) * 31 * s + (i > 1 ? 7 : -7) * s, floor - 34 * s, 15 * s, 30 * s, -30 * s, 0.35f);
            for (int i = 0; i < 6; i++) if (i != 2 && i != 3) Basket(size / 2f + (i - 2.5f) * 30 * s, floor - 2 * s, 16 * s, 40 * s, 0, 0.1f);
            Basket(size / 2f - 20 * s, floor, 14 * s, 26 * s, 0, 0.1f);
            Basket(size / 2f + 20 * s, floor, 14 * s, 26 * s, 0, 0.1f);
            // The port, a barrel run out of it.
            forge.Bore(size / 2f, floor - 32 * s, 12 * s, 14 * s, 0);
            forge.Rim(size / 2f, floor - 30 * s, 10 * s, 6 * s, 26 * s, GunnerForge.Iron);
            forge.Bore(size / 2f, floor - 30 * s, 6.4f * s, 30 * s, 0.4f);
            for (int i = 0; i < 9; i++)
            {
                float x = size / 2f + (i - 4) * 21 * s, lean = (i - 4) * 2.6f * s;
                forge.Tube(x, floor + 2 * s, x + lean * 0.8f, floor - 13 * s, 2.8f * s, 2.6f * s, 34 * s, GunnerForge.Wood);
                forge.Tube(x + lean * 0.8f, floor - 13 * s, x + lean * 1.3f, floor - 22 * s, 2.6f * s, 0.4f, 34 * s, GunnerForge.Wood, -0.25f);
            }
            var image = new PixelImage(size, high);
            forge.Draw(image, r, GunWorn(worn), 0.92f, 5);
            return image;
        }

        // The sixty degrees shot sweeps, its point at the left edge: the shot itself in front, each with its streak, and burnt powder
        // hanging behind. Step 0 to 3: how far out the shot is, and then only smoke.
        static PixelImage GunFanArt(Rgba[] r, int size, int step)
        {
            var image = new PixelImage(size, size);
            float front = step == 0 ? 0.55f : step == 1 ? 0.92f : 1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f, v = y + 0.5f - size / 2f, far = (float)Math.Sqrt(u * u + v * v) / size;
                    float angle = (float)(Math.Atan2(v, u) * 180 / Math.PI);
                    if (far > 1 || Math.Abs(angle) > 30) continue;
                    // Nineteen streaks, each its own reach.
                    float lane = (angle + 30) / 60 * 19, off = Math.Abs(lane - (float)Math.Floor(lane) - 0.5f) * 2;
                    int which = (int)lane;
                    float reach = front * (0.8f + 0.2f * PixelNoise.Value(which, 0, 341)), tail = reach - 0.34f - 0.22f * PixelNoise.Value(which, 1, 341);
                    float width = 0.75f - 0.3f * far;
                    if (step < 3 && far < reach && far > tail && off < width * (float)Math.Sqrt((far - tail) / Math.Max(0.01f, reach - tail)))
                    {
                        float hot = (far - tail) / (reach - tail) - 0.5f * off - (step == 2 ? 0.45f : 0);
                        Soft(image, x, y, hot > 0.6f ? r[0] : hot > 0.35f ? r[1] : hot > 0.05f ? r[2] : r[3], 1);
                        continue;
                    }
                    // Powder: billows thinning toward the edge, holes growing in them.
                    float puff = PixelNoise.Value((int)(angle / 5 + 40), (int)(far * 13 - step), 342) * 0.6f + PixelNoise.Value(x / 3, y / 3, 343) * 0.4f;
                    float thick = (front - far * 0.75f) - 0.18f * step - 0.35f * Math.Abs(angle) / 30;
                    if (far > front || puff > thick + 0.25f) continue;
                    Soft(image, x, y, puff < thick - 0.3f && step < 2 ? r[2] : puff < thick - 0.05f ? r[3] : r[4], step == 3 ? 0.6f : 0.8f);
                }
            return image;
        }

        // A belt of cartridges running over in an arch, wider than it is high, points outward. Step: an eighth of the way to the next one.
        static PixelImage GunBeltArt(Rgba[] r, int size, int step, int worn)
        {
            int high = Math.Max(16, 2 * (int)(size * 0.31f));
            var forge = new GunnerForge(size, high);
            float s = size / 256f, cx = size / 2f, foot = high - 6 * s, Rx = size * 0.4f, Ry = high * 0.72f;
            const int rounds = 21;
            for (int i = -1; i <= rounds; i++)
            {
                double a = Math.PI * (1 - (i + step / 8.0) / rounds);
                if (a < -0.02 || a > Math.PI + 0.02) continue;
                float px = (float)Math.Cos(a), py = -(float)Math.Sin(a), x = cx + px * Rx, y = foot + py * Ry;
                float nx = px / Rx, ny = py / Ry, n = (float)Math.Sqrt(nx * nx + ny * ny);
                nx /= n;
                ny /= n;
                float wide = 5.2f * s, inside = 15 * s;
                forge.Tube(x - nx * inside, y - ny * inside, x + nx * 6 * s, y + ny * 6 * s, wide, wide * 0.94f, 8, GunnerForge.Brass, 0.04f);
                forge.Tube(x - nx * inside, y - ny * inside, x - nx * (inside - 3 * s), y - ny * (inside - 3 * s), wide * 1.14f, wide * 1.14f, 9, GunnerForge.Brass);
                forge.Tube(x + nx * 6 * s, y + ny * 6 * s, x + nx * 13 * s, y + ny * 13 * s, wide * 0.78f, wide * 0.6f, 7, GunnerForge.Iron);
                forge.Tube(x + nx * 13 * s, y + ny * 13 * s, x + nx * 19 * s, y + ny * 19 * s, wide * 0.6f, 0.5f, 7, GunnerForge.Iron, -0.1f);
                // The link that holds it to the next.
                forge.Tube(x - ny * 6.8f * s, y + nx * 6.8f * s, x + ny * 6.8f * s, y - nx * 6.8f * s, 3 * s, 3 * s, 14, GunnerForge.Iron, 0.25f);
            }
            var image = new PixelImage(size, high);
            forge.Draw(image, r, GunWorn(worn), 0.84f, 5);
            return image;
        }

        // What a gun is dug in with, looked down on: a riveted ring and four legs splayed from it, each with a spade at its end. Step 0 to
        // 3: how far the legs are run out.
        static PixelImage GunSpadesArt(Rgba[] r, int size, int step, int worn)
        {
            var forge = new GunnerForge(size, size);
            float s = size / 192f, mid = size / 2f, reach = (36 + 13.4f * Math.Min(3, step)) * s;
            for (int i = 0; i < 4; i++)
            {
                double a = Math.PI / 4 + i * Math.PI / 2 + (i % 2 == 0 ? -0.13 : 0.13);
                float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
                float x1 = mid + dx * reach, y1 = mid + dy * reach;
                forge.Tube(mid + dx * 22 * s, mid + dy * 22 * s, x1, y1, 6.4f * s, 4.6f * s, 4, GunnerForge.Iron);
                forge.Tube(mid + dx * 26 * s, mid + dy * 26 * s, mid + dx * 40 * s, mid + dy * 40 * s, 8 * s, 8 * s, 6, GunnerForge.Brass, 0.1f);
                float wide = 13 * s, deep = 12 * s;
                forge.Slab(20, 0.72f, GunnerForge.Iron, x1 - dy * wide * 0.5f, y1 + dx * wide * 0.5f, x1 + dy * wide * 0.5f, y1 - dx * wide * 0.5f, x1 + dx * deep + dy * wide, y1 + dy * deep - dx * wide, x1 + dx * (deep + 6 * s), y1 + dy * (deep + 6 * s), x1 + dx * deep - dy * wide, y1 + dy * deep + dx * wide);
                forge.Tube(x1, y1, x1 + dx * (deep + 2 * s), y1 + dy * (deep + 2 * s), 2.4f * s, 1.4f * s, 24, GunnerForge.Iron, -0.1f);
            }
            forge.Rim(mid, mid, 32 * s, 22 * s, 12, GunnerForge.Iron);
            forge.Rim(mid, mid, 24 * s, 20 * s, 16, GunnerForge.Brass);
            for (int i = 0; i < 12; i++) forge.Ball(mid + (float)Math.Cos(i * Math.PI / 6) * 28.5f * s, mid + (float)Math.Sin(i * Math.PI / 6) * 28.5f * s, 1.9f * s, 26, GunnerForge.Iron, -0.2f);
            var image = new PixelImage(size, size);
            forge.Draw(image, r, GunWorn(worn), 1, 5);
            return image;
        }

        // A plate of armour standing on its corner, riveted, that a ball has just rung off. Step 0: whole; 1: the dent white hot; 2: cooling,
        // cracked from it.
        static PixelImage GunPlateArt(Rgba[] r, int size, int step, int worn)
        {
            var forge = new GunnerForge(size, size);
            float s = size / 96f, cx = size / 2f, cy = size / 2f;
            float X(float x, float y) => cx + (x * 0.94f + y * 0.2f) * s;
            float Y(float x, float y) => cy + (y * 0.94f - x * 0.26f) * s;
            void Face(float z, float light, byte stuff, float grow)
            {
                float a = 34 + grow, b = 40 + grow, cut = 11;
                forge.Slab(z, light, stuff, X(-a + cut, -b), Y(-a + cut, -b), X(a - cut, -b), Y(a - cut, -b), X(a, -b + cut), Y(a, -b + cut), X(a, b - cut), Y(a, b - cut), X(a - cut, b), Y(a - cut, b), X(-a + cut, b), Y(-a + cut, b), X(-a, b - cut), Y(-a, b - cut), X(-a, -b + cut), Y(-a, -b + cut));
            }
            Face(0, 0.24f, GunnerForge.Iron, 0);
            Face(1, 0.78f, GunnerForge.Iron, -2.4f);
            Face(2, 0.3f, GunnerForge.Iron, -8);
            Face(3, 0.52f, GunnerForge.Iron, -9.4f);
            // Hammered: broad flat marks a little paler or darker.
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - cx) / s, v = (y + 0.5f - cy) / s;
                    if (Math.Abs(u) + Math.Abs(v) * 0.8f < 34 && PixelNoise.Value((int)(x / (5 * s)), (int)(y / (5 * s)), 345) > 0.55f) forge.Set(x, y, 3.5f, 0.42f + 0.012f * (-u - v), GunnerForge.Iron);
                }
            for (int i = 0; i < 10; i++)
            {
                float a = i < 5 ? -29 : 29, b = -28 + 14 * (i % 5);
                forge.Ball(X(a, b), Y(a, b), 2.8f * s, 8, GunnerForge.Brass);
            }
            float hx = X(3, -5), hy = Y(3, -5);
            if (step > 0)
            {
                forge.Rim(hx, hy, 15 * s, 8 * s, 6, GunnerForge.Iron, -0.1f);
                forge.Bore(hx, hy, 10 * s, 30, step == 1 ? 1 : 0.4f);
                for (int i = 0; i < 6; i++)
                {
                    double a = i * Math.PI / 3 + 0.4;
                    float far = (step == 1 ? 21 : 30) * s * (0.7f + 0.5f * PixelNoise.Value(i, 0, 346)), bend = 0.35f * (PixelNoise.Value(i, 1, 346) - 0.5f);
                    float mx = hx + (float)Math.Cos(a) * far * 0.55f, my = hy + (float)Math.Sin(a) * far * 0.55f;
                    forge.Tube(hx + (float)Math.Cos(a) * 8 * s, hy + (float)Math.Sin(a) * 8 * s, mx, my, 1.7f * s, 1.1f * s, 34, GunnerForge.Hot);
                    forge.Tube(mx, my, hx + (float)Math.Cos(a + bend) * far, hy + (float)Math.Sin(a + bend) * far, 1.1f * s, 0.6f, 34, GunnerForge.Hot);
                }
            }
            var image = new PixelImage(size, size);
            forge.Draw(image, r, GunWorn(worn), 1, 5);
            return image;
        }

        // Magnesium: a hard white star with four long and eight short points. Step 0 to 3: it opens, and then only its outline is left, which
        // is what stays in the eye.
        static PixelImage GunFlashArt(Rgba[] r, int size, int step)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, open = step == 0 ? 0.62f : step == 1 ? 1 : 0.94f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > 1) continue;
                    float Star(double turn, int points, float longest, float body)
                    {
                        double a = (Math.Atan2(v, u) - turn) * points / (2 * Math.PI);
                        float off = Math.Abs((float)(a - Math.Floor(a + 0.5))) * 2;
                        return far / (body + (longest - body) * (float)Math.Pow(1 - off, 3.4));
                    }
                    float star = Math.Min(Star(0, 4, open, 0.2f * open), Star(Math.PI / 8, 8, 0.62f * open, 0.26f * open));
                    float disc = far / (0.34f * open);
                    if (step < 2)
                    {
                        if (disc < 1 || star < 0.72f) Soft(image, x, y, r[0], 1);
                        else if (star < 1) Soft(image, x, y, r[1], 1);
                        else if (star < 1.22f) Soft(image, x, y, r[2], 0.7f);
                        continue;
                    }
                    // Burnt into the eye: the edges of the star and a ring, the inside gone.
                    float broken = PixelNoise.Value(x / 3, y / 3, 347);
                    if (star > 0.8f && star < (step == 2 ? 1.05f : 0.96f) && broken > (step == 2 ? 0.1f : 0.4f)) Soft(image, x, y, step == 2 ? r[1] : r[2], 1);
                    else if (Math.Abs(far - 0.5f) < (step == 2 ? 0.03f : 0.018f) && broken > 0.3f) Soft(image, x, y, r[2], 0.9f);
                }
            return image;
        }

        // A ring of air burst open by something that went through it along x, seen nearly edge on: tall and thin, ragged. Step 0 to 3.
        static PixelImage GunRingArt(Rgba[] r, int size, int step)
        {
            int wide = Math.Max(6, 2 * (int)(size * 0.17f));
            var image = new PixelImage(wide, size);
            float a = wide / 2f - 1, b = size / 2f - 1, thick = 0.34f - 0.07f * step;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < wide; x++)
                {
                    float u = (x + 0.5f - wide / 2f) / a, v = (y + 0.5f - size / 2f) / b, far = (float)Math.Sqrt(u * u + v * v);
                    float rag = PixelNoise.Value((int)((Math.Atan2(v, u) + 4) * 6), step, 348);
                    if (far > 1 - 0.06f * rag || far < 1 - thick * (0.6f + 0.7f * rag)) continue;
                    if (step > 1 && rag < 0.18f * (step - 1)) continue;
                    // Bright on the near side, the side that is left behind.
                    float lit = 0.62f - 0.34f * u - 0.12f * step + 0.2f * (far - 0.8f);
                    Soft(image, x, y, lit > 0.75f ? r[0] : lit > 0.5f ? r[1] : lit > 0.28f ? r[2] : r[3], 1);
                }
            return image;
        }

        // A furrow ploughed along x: black down the middle, its lips thrown up on both sides, hot at step 0 and cooling to earth by 3.
        static PixelImage GunFurrowArt(Rgba[] r, int size, int step, int worn)
        {
            int high = Math.Max(8, 2 * (int)(size * 0.06f));
            var image = new PixelImage(size, high);
            var earth = GunTimber;
            for (int y = 0; y < high; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = Math.Abs(y + 0.5f - high / 2f) / (high / 2f);
                    float taper = Math.Min(1, Math.Min(u * 7, (1 - u) * 5)), jag = PixelNoise.Value(x / 4, y < high / 2 ? 0 : 1, 349), fine = PixelNoise.Value(x / 2, y / 2, 350);
                    float half = taper * (0.42f + 0.34f * jag);
                    if (worn > 0 && PixelNoise.Value(x / 5, y / 3, 351) < worn * 0.26f) continue;
                    if (v < half * 0.6f)
                    {
                        float heat = 1 - step * 0.34f - v / Math.Max(0.05f, half) * 1.1f;
                        Soft(image, x, y, heat > 0.72f ? r[0] : heat > 0.45f ? r[1] : heat > 0.2f ? r[2] : heat > 0 ? r[3] : earth[4], 0.95f);
                    }
                    else if (v < half) Soft(image, x, y, step < 2 && fine > 0.5f ? r[2] : y < high / 2 ? earth[1] : earth[3], 0.95f);
                    else if (v < half + 0.24f * fine) Soft(image, x, y, earth[fine > 0.7f ? 2 : 4], 0.7f);
                }
            return image;
        }
    }
}
