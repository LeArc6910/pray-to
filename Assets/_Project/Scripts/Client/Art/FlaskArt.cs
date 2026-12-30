using System;

namespace Game.Client
{
    // An alchemist's bottles and what they leave on the floor (Docs/ClassW3/alchemist.md, World.Alchemist.cs). Nine
    // bottles, each a shape and a liquid of its own, turned about as they fly. Six pools, each told apart by what moves on
    // it as much as by its colour: acid blisters and eats its own rim, the healing one rings outward, the strong one beats
    // like a heart under a jagged crown, the quick one turns, the guarding one is a comb of cells, and the great circle is
    // all five about one figure. A pool spreads as it is laid, moves while it lies and dries up from the rim before it
    // goes. All of them lie thin and see-through inside a ring of chalk strokes, which nothing of an enemy's has.
    static class FlaskArt
    {
        // World.FlaskKind, and what else is thrown (ShownKind.Flask).
        public const int Acid = 0, Heal = 1, Power = 2, Haste = 3, Guard = 4, Grand = 5, Blast = 6, Aid = 7, Bounce = 8, Bottles = 9, Pools = 6;

        // A pool's pictures in order: spreading, then lying (a loop), then drying.
        public const int Spreads = 4, Lies = 8, Dries = 4, PoolLooks = Spreads + Lies + Dries;

        public const int Turns = 8;

        public static FxRamp RampOf(int kind) => kind switch
        {
            Acid => FxRamp.Vitriol, Heal => FxRamp.Balm, Power => FxRamp.Vigor, Haste => FxRamp.Gale, Guard => FxRamp.Bulwark,
            Blast => FxRamp.Vigor, Aid => FxRamp.Balm, _ => FxRamp.Elixir,
        };

        static Rgba Thin(Rgba c, float alpha) => new Rgba(c.R, c.G, c.B, (byte)Math.Clamp((int)(alpha * 255 + 0.5f), 0, 255));

        // ---- Bottles ----

        const int Out = 0, Glass = 1, Liquid = 2, Second = 3, Stopper = 4, Mark = 5, Wire = 6;

        static readonly Rgba GlassLight = Rgba.Hex("#E8FFFC"), GlassMain = Rgba.Hex("#A8DCDC"), GlassDark = Rgba.Hex("#1D4A56"), CorkMain = Rgba.Hex("#C08A52"), CorkLight = Rgba.Hex("#E6BC84"),
            CorkDark = Rgba.Hex("#7A5030"), Brass = Rgba.Hex("#E8BE58"), Label = Rgba.Hex("#FFF8E6");

        // What of a bottle is at a place on it: u across, v up it from its middle, in pixels of the plain size.
        static int PartAt(int kind, float u, float v)
        {
            float a = MathF.Abs(u);
            bool Ball(float x, float y, float r) => (u - x) * (u - x) + (v - y) * (v - y) <= r * r;
            switch (kind)
            {
                case Acid:
                    // A cone on a broad foot.
                    if (v > 3.6f) return a <= 1.7f && v <= 5.6f ? Stopper : Out;
                    if (v < -4.6f || a > (v > 1.6f ? 1.5f : 1.5f + (1.6f - v) * 0.56f)) return Out;
                    return v < -0.4f ? Liquid : Glass;
                case Heal:
                    // A round belly under a long neck with a lip.
                    if (v > 4.2f) return a <= 1.4f && v <= 5.8f ? Stopper : Out;
                    if (v > 3.2f) return a <= 2.2f ? Glass : Out;
                    if (Ball(0, -1.2f, 4.1f)) return v < 0.3f ? Liquid : Glass;
                    return a <= 1.4f && v > 0 ? Glass : Out;
                case Power:
                    // A cut stone of a bottle: a lozenge.
                    if (v > 4) return a <= 1.6f && v <= 5.8f ? Stopper : Out;
                    if (a / 4.4f + MathF.Abs(v + 0.8f) / 4.8f <= 1) return v < 0.6f ? Liquid : Glass;
                    return a <= 1.4f && v > 0 ? Glass : Out;
                case Haste:
                    // A slim tube, flared at the mouth.
                    if (v > 4.6f) return a <= 1.3f && v <= 6 ? Stopper : Out;
                    if (v > 3.6f) return a <= 2.4f ? Glass : Out;
                    if (v < -5.4f || a > 1.9f || v < -4.4f && a > 1.2f) return Out;
                    return v < 1.8f ? Liquid : Glass;
                case Guard:
                    // A squat jar with a broad stopper, bound in brass.
                    if (v > 2.4f) return a <= (v > 3.8f ? 1.8f : 3) && v <= 5 ? Stopper : Out;
                    if (v < -4.6f || a > (v > 1.4f || v < -3.6f ? 3.4f : 4.3f)) return Out;
                    if (v > -1.7f && v < -0.6f) return Wire;
                    return v < 1 ? Liquid : Glass;
                case Grand:
                    // The great one: a globe with a star in it, two rings of brass for ears.
                    if (v > 5.6f) return a <= 1.9f && v <= 8 ? Stopper : Out;
                    if (v > 4.4f) return a <= 3 ? Wire : Out;
                    if (Ball(0, -1.4f, 5.8f))
                    {
                        float du = a, dv = MathF.Abs(v + 1.6f);
                        if (du * dv < 0.5f && du + dv < 3.6f || du + dv < 1.8f) return Mark;
                        return v < 1.4f ? Liquid : Glass;
                    }
                    if (a <= 1.9f && v > 0) return Glass;
                    float ear = (a - 6) * (a - 6) + (v - 0.6f) * (v - 0.6f);
                    return ear <= 5.4f && ear >= 1.6f ? Wire : Out;
                case Blast:
                    // A globe in a cage of wire, two liquids that must not meet, a spark at its neck.
                    if (v > 3) return a <= 1.3f && v <= 4.6f ? Wire : Ball(0.6f, 5.4f, 1.2f) ? Mark : Out;
                    if (!Ball(0, -0.8f, 4)) return Out;
                    if (a < 0.5f) return Wire;
                    return v > -0.8f ? Second : Liquid;
                case Aid:
                    // An ampoule, both ends round, a white band with a cross on it.
                    if (a > 2 || MathF.Abs(v) > 5.4f || MathF.Abs(v) > 4.2f && a > 1.2f) return Out;
                    if (MathF.Abs(v) <= 2.2f) return a < 0.6f && MathF.Abs(v) < 1.7f || MathF.Abs(v) < 0.6f && a < 1.6f ? Second : Mark;
                    return Liquid;
                default:
                    // A gourd: two bellies, one of balm and one of acid.
                    if (v > 4.6f) return a <= 1.3f && v <= 6 ? Stopper : Out;
                    if (Ball(0, -2.4f, 3.4f)) return Liquid;
                    return Ball(0, 2.2f, 2.6f) ? Second : Out;
            }
        }

        // A bottle on a picture with its middle at (cx, cy), turned by degrees (counterclockwise on the screen).
        public static void PutBottle(PixelImage image, int kind, float cx, float cy, float degrees, float scale = 1)
        {
            var r = SkillFxArt.Ramp(RampOf(kind));
            var other = SkillFxArt.Ramp(kind == Blast ? FxRamp.Elixir : kind == Bounce ? FxRamp.Vitriol : FxRamp.Balm);
            float cos = MathF.Cos(degrees * MathF.PI / 180), sin = MathF.Sin(degrees * MathF.PI / 180);
            int reach = (int)(9.5f * scale) + 1;
            int Part(int x, int y)
            {
                float dx = (x - cx) / scale, up = (cy - y) / scale;
                return PartAt(kind, dx * cos + up * sin, -dx * sin + up * cos);
            }
            for (int y = (int)cy - reach; y <= (int)cy + reach; y++)
                for (int x = (int)cx - reach; x <= (int)cx + reach; x++)
                {
                    int part = Part(x, y);
                    if (part == Out) continue;
                    // The light comes from above on the left whichever way it has turned.
                    bool lit = Part(x - 1, y) == Out || Part(x, y - 1) == Out, shaded = Part(x + 1, y) == Out || Part(x, y + 1) == Out;
                    Rgba c;
                    switch (part)
                    {
                        case Stopper: c = shaded ? CorkDark : lit ? CorkLight : CorkMain; break;
                        case Wire: c = shaded ? CorkDark : Brass; break;
                        case Mark: c = kind == Aid ? Label : kind == Grand ? Label : r[3]; break;
                        case Glass: c = shaded ? GlassDark : lit ? GlassLight : GlassMain; break;
                        default:
                        {
                            var of = part == Second ? other : r;
                            c = shaded ? of[0] : lit ? GlassLight : Part(x - 2, y) == Out || Part(x, y - 2) == Out ? of[2] : of[1];
                            // The top of the liquid.
                            if (!shaded && !lit && Part(x, y - 1) == Glass) c = of[3];
                            break;
                        }
                    }
                    image[x, y] = c;
                }
        }

        public static PixelImage Bottle(int kind, int turn)
        {
            int size = kind == Grand ? 21 : 15;
            var image = new PixelImage(size, size);
            PutBottle(image, kind, size / 2, size / 2, turn * 360f / Turns);
            return image;
        }

        // The bottle's shadow on the floor under it as it flies: near: 0 high up to 2 about to land.
        public static PixelImage Shadow(int near)
        {
            int wide = 5 + near * 2, high = 3;
            var image = new PixelImage(wide, high);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    float dx = (x - wide / 2) / (wide / 2f + 0.3f), dy = (y - 1) / 1.4f;
                    if (dx * dx + dy * dy <= 1) image[x, y] = new Rgba(16, 22, 34, (byte)(60 + near * 22));
                }
            return image;
        }

        // ---- Pools ----

        static float Hash(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        // Soft lumps about `cell` pixels wide, 0 to 1.
        static float Lumps(float x, float y, float cell, int seed)
        {
            x = x / cell + 64;
            y = y / cell + 64;
            int ix = (int)x, iy = (int)y;
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float top = Hash(ix, iy, seed) * (1 - fx) + Hash(ix + 1, iy, seed) * fx, low = Hash(ix, iy + 1, seed) * (1 - fx) + Hash(ix + 1, iy + 1, seed) * fx;
            return top * (1 - fy) + low * fy;
        }

        static float Wrap(float x) => x - MathF.Floor(x);

        const float Tau = 2 * MathF.PI;

        // How far out the liquid goes at an angle, as a share of the pool: each kind has a rim of its own, and it stirs.
        static float RimAt(int kind, float angle, float t)
        {
            float turn = Tau * t;
            switch (kind)
            {
                case Acid:
                    // Eaten into: many small bites, never still.
                    return 0.9f + 0.03f * MathF.Sin(3 * angle + 1) + 0.028f * MathF.Sin(11 * angle + turn) + 0.024f * MathF.Sin(17 * angle - turn);
                case Heal:
                    // A few round lobes, breathing.
                    return 0.92f + 0.022f * MathF.Sin(4 * angle + 0.4f) + 0.014f * MathF.Sin(turn);
                case Power:
                    // Drawn up into points.
                    return 0.88f + 0.055f * (1 - 2 * MathF.Abs(2 * Wrap(angle * 9 / Tau) - 1)) * (0.8f + 0.2f * MathF.Sin(turn));
                case Haste:
                    // Three lobes swept round.
                    return 0.88f + 0.05f * Wrap(-angle * 3 / Tau + t) + 0.01f * MathF.Sin(9 * angle);
                case Guard:
                {
                    // Six straight sides.
                    float side = Wrap(angle * 6 / Tau) - 0.5f;
                    return 0.86f / MathF.Cos(side * Tau / 6);
                }
                default:
                    return 0.955f + 0.006f * MathF.Sin(20 * angle + turn);
            }
        }

        // One pool's picture: half its width in pixels, and which look (PoolLooks). The middle of the picture is the
        // middle of the pool and the chalk ring is as wide as it reaches.
        public static PixelImage Pool(int kind, int half, int look)
        {
            half = Math.Max(8, half);
            int size = 2 * half + 1;
            var image = new PixelImage(size, size);
            var r = SkillFxArt.Ramp(kind == Grand ? FxRamp.Elixir : RampOf(kind));
            bool drying = look >= Spreads + Lies, spreading = look < Spreads;
            float t = spreading ? look / (float)Lies : drying ? (look - Spreads - Lies) / (float)Lies : (look - Spreads) / (float)Lies;
            float spread = spreading ? new[] { 0.42f, 0.68f, 0.87f, 0.97f }[look] : 1;
            int dry = drying ? look - Spreads - Lies + 1 : 0;
            float dried = dry / (float)(Dries + 1);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half, dy = y - half, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > half + 0.4f) continue;
                    float angle = MathF.Atan2(-dy, dx);
                    float rim = RimAt(kind, angle, t) * half * spread;
                    // As it is thrown down it runs out in fingers.
                    if (spreading) rim *= 1 + (0.16f - 0.04f * look) * MathF.Sin(7 * angle + kind * 1.7f) + 0.06f * MathF.Sin(13 * angle + 2);
                    rim = MathF.Min(rim, half - 1.6f);
                    float inner = rim - d;
                    if (inner < 0)
                    {
                        if (kind != Grand && !spreading && d < half - 1.2f && drying && RimAt(kind, angle, 0) * half > d) Stain(image, x, y, r, dried);
                        continue;
                    }
                    float lump = Lumps(x, y, 6, kind);
                    if (drying)
                    {
                        // It goes from the rim in, and in patches; a dark line stays where its edge was.
                        float keep = 0.62f * lump + 0.62f * (1 - d / half);
                        if (keep < dried * 0.95f)
                        {
                            if (inner < 1.3f || keep > dried * 0.95f - 0.05f) image[x, y] = Thin(r[0], 0.5f * (1 - dried * 0.7f));
                            else if (Hash(x, y, kind) < 0.05f) image[x, y] = Thin(r[1], 0.5f);
                            continue;
                        }
                        if (keep < dried * 0.95f + 0.04f)
                        {
                            image[x, y] = Thin(r[1], 0.62f);
                            continue;
                        }
                    }
                    // The liquid itself: thin in the middle, deeper to the rim, its near lip dark and its far one bright.
                    float deep = Math.Clamp(1 - inner / (half * 0.3f), 0, 1);
                    float slosh = Lumps(x + 5 * MathF.Sin(Tau * t), y + 4 * MathF.Cos(Tau * t), 9, kind + 20);
                    var c = r[1];
                    float a = 0.24f + 0.1f * deep;
                    // Light gathered in thin crests that shift as it sloshes, and the hollows between a shade darker.
                    if (slosh > 0.6f && slosh < 0.67f) { c = r[2]; a += 0.1f; }
                    else if (slosh < 0.26f) { c = r[0]; a += 0.02f; }
                    if (inner < 1.1f) { c = dy < -0.2f * half ? r[2] : r[1]; a = 0.86f; }
                    else if (inner < 2.2f) { c = dy > 0.15f * half ? r[0] : r[1]; a = 0.5f; }
                    if (a < 0.5f && !(spreading && look < 2))
                    {
                        float mark = Pattern(kind, dx, dy, d / half, angle, t, half, out var tone);
                        if (mark > 0) { c = kind == Grand && tone < 0 ? NodeColour(tone) : r[Math.Clamp(tone, 0, 3)]; a = MathF.Max(a, mark * (drying ? 1 - dried : 1)); }
                    }
                    image[x, y] = Thin(c, a);
                }
            if (!spreading || look == Spreads - 1) Chalk(image, half, kind, t, drying ? dried : 0);
            if (!drying) Blisters(image, half, kind, t, r);
            return image;
        }

        static void Stain(PixelImage image, int x, int y, Rgba[] r, float dried)
        {
            if (Hash(x, y, 77) < 0.12f) image[x, y] = Thin(r[0], 0.4f * (1 - dried));
        }

        static Rgba NodeColour(int tone) => SkillFxArt.Ramp(RampOf(-tone - 1))[2];

        // The ring of chalk strokes round every pool, as wide as it reaches: the alchemist's own hand.
        static void Chalk(PixelImage image, int half, int kind, float t, float dried)
        {
            var light = SkillFxArt.Ramp(FxRamp.Elixir)[2];
            int strokes = Math.Max(16, half * 2 / 3);
            int points = (int)(Tau * half * 1.5f);
            for (int i = 0; i < points; i++)
            {
                float angle = Tau * i / points, along = Wrap(angle * strokes / Tau);
                if (along > 0.55f || dried > 0 && Hash((int)(angle * strokes / Tau), 3, kind) < dried) continue;
                int x = half + (int)MathF.Round(MathF.Cos(angle) * half), y = half - (int)MathF.Round(MathF.Sin(angle) * half);
                image[x, y] = Thin(light, 0.62f);
            }
            if (dried > 0) return;
            // Four short strokes across it, one to each quarter.
            for (int k = 0; k < 4; k++)
            {
                float angle = Tau * (k + 0.5f) / 4;
                for (int j = 0; j < 3; j++)
                    image[half + (int)MathF.Round(MathF.Cos(angle) * (half - j)), half - (int)MathF.Round(MathF.Sin(angle) * (half - j))] = Thin(SkillFxArt.Ramp(FxRamp.Elixir)[3], 0.75f);
            }
        }

        // What moves on a pool: how strongly it shows at a place (0 not at all) and in which of the ramp's four colours.
        static float Pattern(int kind, float dx, float dy, float far, float angle, float t, int half, out int tone)
        {
            tone = 2;
            switch (kind)
            {
                case Acid:
                {
                    // A net of scum, broken and closing again; the blisters are laid after.
                    float net = MathF.Abs(Lumps(dx + 3 * MathF.Sin(Tau * t) + 40, dy + 40, 7, 5) - 0.5f);
                    tone = 2;
                    return net < 0.035f ? 0.5f : 0;
                }
                case Heal:
                {
                    // Two rings going outward from the middle, thinning as they go, and the sign of water.
                    for (int k = 0; k < 2; k++)
                    {
                        float at = Wrap(t + k * 0.5f) * 0.86f;
                        if (MathF.Abs(far - at) * half < 0.75f) return 0.75f * (1 - at);
                    }
                    if (Triangle(dx, -dy, half * 0.4f)) { tone = 3; return 0.55f; }
                    return 0;
                }
                case Power:
                {
                    // A jagged ring that beats twice in the loop, the sign of fire within.
                    float beat = MathF.Max(0, MathF.Sin(2 * Tau * t)) * 0.06f;
                    float saw = 0.6f + beat + 0.07f * (1 - 2 * MathF.Abs(2 * Wrap(angle * 9 / Tau) - 1));
                    if (MathF.Abs(far - saw) * half < 0.85f) return 0.6f + beat * 4;
                    if (Triangle(dx, dy, half * (0.38f + beat))) { tone = 3; return 0.65f; }
                    return 0;
                }
                case Haste:
                {
                    // Three arms wound out from the middle, turning a third of the way round each loop.
                    if (far < 0.12f || far > 0.8f) return 0;
                    float arm = Wrap(angle * 3 / Tau + far * 1.15f - t);
                    float thick = 0.055f + 0.13f * far * (1 - far);
                    if (arm < thick) { tone = arm < thick * 0.45f ? 3 : 2; return 0.62f; }
                    // Short dashes chasing them.
                    return MathF.Abs(arm - 0.5f) < 0.03f && Wrap(far * 5 + t) < 0.5f ? 0.4f : 0;
                }
                case Guard:
                {
                    // A comb of cells, a gleam passing over it corner to corner.
                    float cell = MathF.Max(6, half * 0.24f);
                    float edge = Comb(dx, dy, cell, out float cx, out float cy);
                    float gleam = Wrap((cx + cy) / (half * 2.6f) - t);
                    if (edge < 0.62f) { tone = gleam < 0.18f ? 3 : 2; return gleam < 0.18f ? 0.8f : 0.42f; }
                    return gleam < 0.12f ? 0.34f : 0;
                }
                default:
                    return Great(dx, dy, far, angle, t, half, out tone);
            }
        }

        // On the outline of a triangle, point up, its corners `reach` from the middle.
        static bool Triangle(float dx, float dy, float reach)
        {
            // Inside: under two slopes and over a base.
            float low = reach * 0.5f - dy, slope = (dy + reach) * 0.5f - MathF.Abs(dx) * 0.866f;
            float inside = MathF.Min(low, slope);
            return inside >= 0 && inside < 1.15f;
        }

        // How far a place is from the nearest edge of a six-sided cell, and that cell's middle.
        static float Comb(float x, float y, float cell, out float cx, out float cy)
        {
            float high = cell * 0.866f * 2, best = 1e9f, next = 1e9f;
            cx = cy = 0;
            int row = (int)MathF.Round(y / (high * 0.5f)), column = (int)MathF.Round(x / (cell * 1.5f));
            for (int j = -1; j <= 1; j++)
                for (int i = -2; i <= 2; i++)
                {
                    int c = column + j;
                    float mx = c * cell * 1.5f, my = (MathF.Round((y - ((c & 1) * high * 0.5f)) / high) + i) * high + (c & 1) * high * 0.5f;
                    float d = MathF.Sqrt((x - mx) * (x - mx) + (y - my) * (y - my));
                    if (d < best) { next = best; best = d; cx = mx; cy = my; }
                    else if (d < next) next = d;
                }
            return row == int.MaxValue ? 0 : (next - best) * 0.5f;
        }

        // The great circle: three rings, five discs of the five bottles' colours, the star between them, marks running
        // round the outer band, and a light going along the star.
        static float Great(float dx, float dy, float far, float angle, float t, int half, out int tone)
        {
            tone = 2;
            float px = 1f / half;
            if (MathF.Abs(far - 0.86f) < 0.7f * px || MathF.Abs(far - 0.4f) < 0.6f * px) return 0.62f;
            if (far > 0.88f && far < 0.94f)
            {
                // Marks in the band: a stroke, a dot, a stroke; two steps of twenty round in a loop.
                float along = Wrap(angle * 20 / Tau - t);
                tone = 3;
                return along < 0.22f || along > 0.5f && along < 0.62f && far > 0.9f && far < 0.925f ? 0.6f : 0;
            }
            for (int k = 0; k < 5; k++)
            {
                float at = Tau * (k / 5f + 0.25f), nx = MathF.Cos(at) * 0.68f * half, ny = -MathF.Sin(at) * 0.68f * half;
                float d = MathF.Sqrt((dx - nx) * (dx - nx) + (dy - ny) * (dy - ny)), disc = MathF.Max(5, half * 0.12f);
                if (d > disc + 1) continue;
                tone = -k - 1;
                float lit = 0.5f + 0.5f * MathF.Sin(Tau * (t + k / 5f));
                if (d > disc - 0.6f) return 0.8f;
                if (d > disc - 2) return 0;
                return d < 1.6f + lit * (disc - 4.6f) ? 0.62f : 0.24f;
            }
            // The star: each corner joined to the next but one.
            for (int k = 0; k < 5; k++)
            {
                float a0 = Tau * (k / 5f + 0.25f), a1 = Tau * ((k + 2) / 5f + 0.25f), reach = 0.68f * half;
                float x0 = MathF.Cos(a0) * reach, y0 = -MathF.Sin(a0) * reach, x1 = MathF.Cos(a1) * reach, y1 = -MathF.Sin(a1) * reach;
                float lx = x1 - x0, ly = y1 - y0, length = MathF.Sqrt(lx * lx + ly * ly);
                float along = ((dx - x0) * lx + (dy - y0) * ly) / length, off = MathF.Abs((dx - x0) * ly - (dy - y0) * lx) / length;
                if (off > 0.62f || along < 0 || along > length) continue;
                float run = Wrap(along / length - t);
                tone = run > 0.86f ? 3 : 2;
                return run > 0.86f ? 0.9f : 0.42f;
            }
            return 0;
        }

        // Blisters: on acid many and large, elsewhere a few beads. Each swells through the loop and bursts to a ring.
        static void Blisters(PixelImage image, int half, int kind, float t, Rgba[] r)
        {
            int count = kind == Acid ? 5 + half / 5 : kind == Grand ? 14 : 2 + half / 16;
            for (int i = 0; i < count; i++)
            {
                float angle = Tau * Hash(i, 1, kind + 9), far = MathF.Sqrt(Hash(i, 2, kind + 9)) * 0.74f * half, age = Wrap(t + Hash(i, 3, kind + 9));
                int x = half + (int)(MathF.Cos(angle) * far), y = half + (int)(MathF.Sin(angle) * far);
                float most = kind == Acid ? 1.6f + 2 * Hash(i, 4, kind + 9) : 1.3f;
                if (age < 0.75f)
                {
                    float round = most * (0.35f + 0.65f * age / 0.75f);
                    int n = (int)MathF.Ceiling(round);
                    for (int by = -n; by <= n; by++)
                        for (int bx = -n; bx <= n; bx++)
                        {
                            float d = MathF.Sqrt(bx * bx + by * by);
                            if (d > round + 0.3f || image[x + bx, y + by].A == 0) continue;
                            image[x + bx, y + by] = d > round - 0.8f ? Thin(by > 0 ? r[0] : r[2], 0.75f) : Thin(r[1], 0.5f);
                        }
                    if (image[x, y].A == 0) continue;
                    if (round > 1.4f) image[x - 1, y - 1] = Thin(r[3], 0.95f);
                    else image[x, y] = Thin(r[3], 0.7f);
                }
                else if (age < 0.9f)
                {
                    // Burst: four flecks thrown out.
                    int n = (int)most + 1;
                    foreach (var (bx, by) in new[] { (n, 0), (-n, 0), (0, -n), (0, n - 1) })
                        if (image[x + bx, y + by].A > 0) image[x + bx, y + by] = Thin(r[3], 0.8f);
                }
            }
        }
    }
}
