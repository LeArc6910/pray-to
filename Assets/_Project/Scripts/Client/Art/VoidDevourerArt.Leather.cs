using System;

namespace Game.Client
{
    // The light on the whale and the leather it falls on (VoidDevourerArt.Flesh.cs lays the flesh). One light from over it,
    // so that its back is bright and its underside dark, with the shadows its own fins and head throw on it; under that, the
    // light of the void from below, which only catches the very lowest of it. Its hide has no scales: it is wrinkled where it
    // folds, scarred, blotched in places and bare in others, and wet along its back.
    static partial class VoidDevourerArt
    {
        // From the dark, a black with violet in it, through the navy of its hide to the cold blue of its wet back.
        static readonly Rgba[] HideTones = Tones("#04020E", "#080618", "#0A0B26", "#0C112F", "#0F193C", "#142750", "#1E4577", "#4A8CC0", "#A9DDF4");
        // The white of its throat and belly: indigo where it turns away, a warm white where it is lit.
        static readonly Rgba[] PaleTones = Tones("#0D0E33", "#191F55", "#2B3B80", "#4760AE", "#6E8FD4", "#98B8EE", "#C0D9FA", "#E4F0FF", "#FFFFFF");
        // The light from under it on its hide.
        static readonly Rgba[] UnderTones = Tones("#0E1440", "#182A6C", "#2A4DA4", "#4C82D8", "#9CC8F6");
        static readonly Rgba[] FleshTones = Tones("#050417", "#0C0A2A", "#151644", "#212A6B", "#36479A", "#5C78CC", "#94B2EC");

        static Rgba[] Tones(params string[] hexes)
        {
            var all = new Rgba[hexes.Length];
            for (int i = 0; i < all.Length; i++) all[i] = Rgba.Hex(hexes[i]);
            return all;
        }

        static int Step(float tone, int count)
        {
            int step = (int)(tone * count);
            return tone < 0 ? 0 : step >= count ? count - 1 : step;
        }

        // ---- The map of its hide ----

        // So many to a tile along it, and so many round it (from its back over its left side).
        const int LeatherLong = 272, LeatherRound = 256;
        const float LeatherFrom = -3.5f, LeatherPer = 20, LeatherTurn = LeatherRound / (2 * MathF.PI);
        // How much brighter or darker each point of it is by itself, and how wet.
        static readonly float[] Worn = new float[LeatherLong * LeatherRound], Wet = new float[LeatherLong * LeatherRound];
        static readonly bool Tanned = Tan();

        // Slow clouds, 0 to 1.
        static float Cloud(float x, float y, int salt)
        {
            float fx = MathF.Floor(x), fy = MathF.Floor(y), u = x - fx, v = y - fy;
            int ix = (int)fx, iy = (int)fy;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            float a = PixelNoise.Value(ix, iy, salt), b = PixelNoise.Value(ix + 1, iy, salt), c = PixelNoise.Value(ix, iy + 1, salt), d = PixelNoise.Value(ix + 1, iy + 1, salt);
            return (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v;
        }

        static bool Tan()
        {
            for (int a = 0; a < LeatherRound; a++)
            {
                // Round it from its back: 0 to 1 at its belly, the two sides not alike.
                float round = a / (LeatherRound * 0.5f);
                int side = round > 1 ? 1 : 0;
                float down = side == 1 ? 2 - round : round;
                for (int k = 0; k < LeatherLong; k++)
                {
                    float l = LeatherFrom + k / LeatherPer;
                    int i = a * LeatherLong + k;
                    // Blotched on its flanks behind the shoulder and over its tail, and round its jaw; its great back bare.
                    float where = MathF.Max(Smooth(3.2f, 5f, l) * Smooth(0.12f, 0.4f, down), Smooth(6.2f, 7.6f, l));
                    where = MathF.Max(where, 0.7f * Smooth(-0.9f, -2.2f, l) * Smooth(0.18f, 0.32f, down));
                    float cloud = 0.62f * Cloud(l * 1.7f, down * 7 + side * 40, 401) + 0.38f * Cloud(l * 4.4f, down * 17 + side * 40, 402);
                    float blotch = cloud > 0.60f ? 0.075f : cloud > 0.55f ? 0.03f : cloud < 0.34f ? -0.06f : 0;
                    Worn[i] = blotch * where + (Cloud(l * 1.1f, down * 4 + side * 9, 403) - 0.5f) * 0.05f + (Cloud(l * 5.5f, down * 21 + side * 9, 406) - 0.5f) * 0.05f;
                    // Water runs back along it in long tongues.
                    float run = Cloud(l * 0.75f + 3, down * 30 + side * 30 + MathF.Sin(l * 1.3f) * 0.5f, 404), broken = Cloud(l * 3.1f, down * 24 + side * 30, 405);
                    Wet[i] = Math.Clamp((run - 0.55f) * 5, 0, 1) * (broken > 0.42f ? 1 : 0.2f);
                }
            }
            for (int side = 0; side < 2; side++)
            {
                int salt = 420 + side * 40;
                // The folds of its neck behind the jaw, long ones and short ones between them.
                Fold(side, 0.98f, 52, 1.16f, 104, 0.10f, 1.5f, 0.17f);
                Fold(side, 0.72f, 88, 0.95f, 122, 0.08f, 1.2f, 0.13f);
                Fold(side, 1.12f, 34, 1.2f, 58, 0.03f, 1f, 0.09f);
                // Round the eye: the bags under it and the crow's feet behind.
                Fold(side, 0.02f, 88, 0.62f, 86, 0.17f, 1.2f, 0.16f);
                Fold(side, 0.10f, 95, 0.58f, 93, 0.12f, 1f, 0.11f);
                Fold(side, 0.68f, 74, 1.0f, 66, 0.03f, 1f, 0.12f);
                Fold(side, 0.70f, 79, 1.05f, 78, 0.02f, 1f, 0.12f);
                // Out from under its fin.
                Fold(side, 2.95f, 98, 4.3f, 84, -0.12f, 1.5f, 0.16f);
                Fold(side, 3.0f, 108, 4.0f, 100, -0.08f, 1.3f, 0.14f);
                Fold(side, 2.9f, 88, 3.6f, 72, -0.10f, 1.1f, 0.11f);
                Fold(side, 1.75f, 84, 2.5f, 70, 0.16f, 1.3f, 0.10f);
                // Down its flank, the long lines of the muscles.
                Fold(side, 4.5f, 88, 7.4f, 82, 0.12f, 1.4f, 0.13f);
                Fold(side, 5.4f, 104, 7.9f, 99, 0.10f, 1.3f, 0.12f);
                Fold(side, 3.7f, 58, 5.2f, 52, 0.08f, 1.1f, 0.08f);
                // Across the thin of its tail, close together, where it bends the most.
                for (int k = 0; k < 9; k++)
                {
                    float l = 7.05f + k * 0.25f + 0.1f * PixelNoise.Value(k, 1, salt), a = 35 + 50 * PixelNoise.Value(k, 2, salt);
                    Fold(side, l, a, l + 0.12f, a + 28 + 40 * PixelNoise.Value(k, 3, salt), 0.05f, 1, 0.09f + 0.05f * PixelNoise.Value(k, 4, salt));
                }
                // Old wounds: three claws raked over its flank, the ring of something's mouth, single cuts.
                float at = side == 0 ? 4.55f : 5.1f;
                for (int k = 0; k < 3; k++) Scar(side, at + k * 0.26f, 38 + k * 4, at + 0.75f + k * 0.3f, 72 + k * 3 - (k == 2 ? 14 : 0), 0.1f, 1.3f, 0.30f);
                if (side == 0)
                {
                    Scar(side, -1.9f, 24, -1.1f, 47, -0.05f, 1.2f, 0.27f);
                    Scar(side, 2.1f, 22, 3.1f, 33, 0.05f, 1.1f, 0.2f);
                }
                else
                {
                    Scar(side, -0.75f, 20, 0.0f, 40, 0.06f, 1.2f, 0.25f);
                    Scar(side, -0.62f, 34, -0.12f, 27, 0, 1, 0.2f);
                    for (int k = 0; k < 14; k++)
                    {
                        float turn = k * 0.449f;
                        if (k is 3 or 8 or 9) continue;
                        Scar(side, 3.35f + 0.24f * MathF.Cos(turn), 44 + 9 * MathF.Sin(turn), 3.35f + 0.24f * MathF.Cos(turn + 0.3f), 44 + 9 * MathF.Sin(turn + 0.3f), 0, 1, 0.17f);
                    }
                }
                for (int k = 0; k < 7; k++)
                {
                    float l = 3.4f + 5.2f * PixelNoise.Value(k, 5, salt), a = 25 + 70 * PixelNoise.Value(k, 6, salt), far = 0.15f + 0.4f * PixelNoise.Value(k, 7, salt);
                    Scar(side, l, a, l + far, a + 16 * (PixelNoise.Value(k, 8, salt) - 0.4f), 0.02f, 1, 0.13f);
                }
                // The knobs on its snout and along its jaw, each a bump that catches the light.
                for (int k = 0; k < 13; k++)
                {
                    float l = -2.75f + k * 0.2f + 0.06f * PixelNoise.Value(k, 9, salt), a = k % 2 == 0 ? 60 - k * 0.6f : 34 + 12 * PixelNoise.Value(k, 10, salt);
                    Knob(side, l, a, 0.05f + 0.04f * PixelNoise.Value(k, 11, salt));
                }
            }
            return true;
        }

        // A groove in the hide between two points of it (along it, degrees from its back), bowed: dark, its lower lip lit.
        static void Fold(int side, float l0, float a0, float l1, float a1, float bow, float wide, float deep) => Cut(side, l0, a0, l1, a1, bow, wide, -deep, deep * 0.62f);

        // A scar: skin grown over pale, a dark line under it.
        static void Scar(int side, float l0, float a0, float l1, float a1, float bow, float wide, float pale) => Cut(side, l0, a0, l1, a1, bow, wide, pale, -pale * 0.45f);

        static void Cut(int side, float l0, float a0, float l1, float a1, float bow, float wide, float middle, float under)
        {
            float dl = l1 - l0, da = (a1 - a0) / 28, far = MathF.Sqrt(dl * dl + da * da);
            int steps = Math.Max(2, (int)(far * LeatherPer * 2.2f));
            for (int k = 0; k <= steps; k++)
            {
                float t = k / (float)steps, bend = 4 * t * (1 - t) * bow, keep = MathF.Min(1, 4.5f * MathF.Min(t + 0.06f, 1.04f - t));
                float l = l0 + dl * t - bend * da / far, a = a0 + (a1 - a0) * t + bend * dl / far * 28;
                float x = (l - LeatherFrom) * LeatherPer, y = a / 360 * LeatherRound, half = wide * 0.5f * (0.55f + 0.45f * keep);
                for (int v = -2; v <= 4; v++)
                    for (int u = -2; u <= 2; u++)
                    {
                        int px = (int)MathF.Round(x) + u, py = (int)MathF.Round(y) + v;
                        if (px < 0 || px >= LeatherLong || py < 0 || py > LeatherRound / 2) continue;
                        float ox = px - x, oy = py - y, d = MathF.Sqrt(ox * ox + oy * oy);
                        int i = (side == 0 ? py : (LeatherRound - py) % LeatherRound) * LeatherLong + px;
                        float on = Math.Clamp(half + 0.7f - d, 0, 1) * keep;
                        if (on > 0)
                        {
                            float to = middle * on;
                            Worn[i] = middle < 0 ? MathF.Min(Worn[i], to) : MathF.Max(Worn[i], to);
                            Wet[i] *= 1 - on;
                            continue;
                        }
                        // Just below it.
                        float dy = oy - wide - 0.4f, e = Math.Clamp(1.1f - MathF.Sqrt(ox * ox + dy * dy), 0, 1) * keep;
                        if (e > 0 && MathF.Abs(Worn[i]) < MathF.Abs(under)) Worn[i] = Worn[i] * (1 - e) + under * e;
                    }
            }
        }

        static void Knob(int side, float l, float a, float size)
        {
            float x = (l - LeatherFrom) * LeatherPer, y = a / 360 * LeatherRound, r = size * LeatherPer + 0.7f;
            for (int v = -3; v <= 3; v++)
                for (int u = -3; u <= 3; u++)
                {
                    int px = (int)MathF.Round(x) + u, py = (int)MathF.Round(y) + v;
                    if (px < 0 || px >= LeatherLong || py < 0 || py > LeatherRound / 2) continue;
                    float ox = px - x, oy = py - y, d = MathF.Sqrt(ox * ox + oy * oy);
                    if (d > r) continue;
                    Worn[(side == 0 ? py : (LeatherRound - py) % LeatherRound) * LeatherLong + px] = oy < 0 ? 0.17f : -0.12f;
                }
        }

        static float Read(float[] map, float l, float a)
        {
            float x = Math.Clamp((l - LeatherFrom) * LeatherPer, 0, LeatherLong - 1.001f), y = a * LeatherTurn;
            float fy = MathF.Floor(y);
            int ix = (int)x, iy = (int)fy & (LeatherRound - 1), jy = (iy + 1) & (LeatherRound - 1);
            float u = x - ix, v = y - fy;
            int p = iy * LeatherLong + ix, q = jy * LeatherLong + ix;
            return (map[p] * (1 - u) + map[p + 1] * u) * (1 - v) + (map[q] * (1 - u) + map[q + 1] * u) * v;
        }

        // ---- The light ----

        // Toward the light, half way between it and the camera, and how far a step of a tile toward it goes in the picture.
        // (Not from Eye3: this file's fields may be set before those of the other are.)
        static readonly V3 Sun = new V3(-0.36f, -0.24f, 0.9f).Unit, Gleam = (Sun + new V3(0, -Toward, Down)).Unit;
        static readonly float SunX = Sun.X * Ppu, SunY = -(Sun.Y + Sun.Z * HeightShown) * Ppu, SunNear = Sun.Dot(new V3(0, -Toward, Down));
        static readonly float[] Reach = { 0.3f, 0.6f, 1f, 1.5f, 2.2f, 3.1f, 4.2f };
        // How far each two pixels by two lie in the shadow of the rest of it, and how deep in a hollow.
        static readonly float[] Shadowed = new float[Size / 2 * (Size / 2)], Hollowed = new float[Size / 2 * (Size / 2)];

        static void Shades()
        {
            for (int by = _top / 2; by <= _bottom / 2; by++)
                for (int bx = _left / 2; bx <= _right / 2; bx++)
                {
                    int x = bx * 2, y = by * 2, i = y * Size + x;
                    if (What[i] == Kind.None) { i++; x++; }
                    if (What[i] == Kind.None) { i += Size - 1; x--; y++; }
                    if (What[i] == Kind.None) { i++; x++; }
                    if (What[i] == Kind.None) continue;
                    float depth = Near[i], shade = 0;
                    foreach (float far in Reach)
                    {
                        int sx = x + (int)(SunX * far), sy = y + (int)(SunY * far);
                        if (sx < 0 || sy < 0 || sx >= Size || sy >= Size) break;
                        float over = Near[sy * Size + sx] - (depth + SunNear * far) - 0.1f;
                        // Not from what is so far in front that the light goes by behind it.
                        if (over > 0 && over < 3.2f) shade = MathF.Max(shade, MathF.Min(1, over * 3.5f) * (1 - far * 0.12f));
                    }
                    float hollow = 0;
                    for (int k = 0; k < 8; k++)
                    {
                        int far = k < 4 ? 5 : 9, sx = x + (k is 0 or 4 ? far : k is 1 or 5 ? -far : 0), sy = y + (k is 2 or 6 ? far : k is 3 or 7 ? -far : 0);
                        if (sx < 0 || sy < 0 || sx >= Size || sy >= Size) continue;
                        float over = Near[sy * Size + sx] - depth - far / (float)Ppu * 0.55f;
                        if (over > 0) hollow += MathF.Min(0.8f, over) * 0.3f;
                    }
                    int at = by * (Size / 2) + bx;
                    Shadowed[at] = shade;
                    Hollowed[at] = MathF.Min(1, hollow);
                }
        }

        // Its lip, from the nose level back to under its eye, where it turns down to the corner of its mouth.
        static float LipLine(float l) => Is(Trait.Shape) ? 0.13f + 0.09f * Smooth(Nose + 0.4f, -1.1f, l) - 0.30f * Smooth(-0.75f, Corner + 0.1f, l) : Lip(l);

        static void Lit(in WhalePose p)
        {
            bool lit = Is(Trait.Light);
            if (lit) Shades();
            for (int y = _top; y <= _bottom; y++)
                for (int x = _left; x <= _right; x++)
                {
                    int i = y * Size + x;
                    var kind = What[i];
                    if (kind == Kind.None || kind == Kind.Tooth) continue;
                    ref var f = ref Flecks[i];
                    float n = 1 / MathF.Sqrt(f.X * f.X + f.Y * f.Y + f.Z * f.Z + 1e-6f);
                    f.X *= n; f.Y *= n; f.Z *= n;
                    int at = (y >> 1) * (Size / 2) + (x >> 1);
                    float shade = lit ? Shadowed[at] : 0, hollow = lit ? Hollowed[at] : 0;
                    Rgba c;
                    if (kind == Kind.Back || kind == Kind.Jaw) c = Hided(f, kind, shade, hollow, p);
                    else if (kind == Kind.Fin || kind == Kind.Fluke) c = Bladed(f, kind, shade, hollow, p);
                    else c = Mouthed(f, kind, hollow, p);
                    Paint[i] = c;
                }
        }

        // How bright the light from over it leaves a face of it.
        static float Bright(in Fleck f, float shade, float hollow)
        {
            float to = f.X * Sun.X + f.Y * Sun.Y + f.Z * Sun.Z;
            return 0.15f + 0.355f * MathF.Max(0, to) * (1 - 0.8f * shade) + 0.07f * f.Z - 0.16f * hollow - 0.05f * shade;
        }

        static Rgba Hided(in Fleck f, Kind kind, float shade, float hollow, in WhalePose p)
        {
            bool lit = Is(Trait.Light), cut = Is(Trait.Leather);
            float up = MathF.Cos(f.A), l = f.L, lip = LipLine(l);
            float worn = cut ? Read(Worn, l, f.A) : 0;
            float tone = lit ? Bright(f, shade, hollow) : up > 0.8f ? 0.5f : up < 0.05f ? 0.15f : 0.27f;
            bool mouth = l < Corner;
            float wave = cut ? worn * 0.8f : 0;
            // Where the white of its throat begins: at its lip, and behind the mouth lower and lower toward its belly.
            float edge = mouth ? lip : lip - 0.13f * Smooth(Corner, 0.5f, l) - 0.62f * Smooth(0.5f, 3.6f, l) + wave;
            if (mouth && up >= lip)
            {
                // Its upper lip: a pale line along the edge, the flesh over it rolled and dark.
                float off = (up - lip) * Thick(l);
                if (off < 0.075f) return Hurted(PaleTones[Step(tone + 0.42f + (worn > 0.02f ? 0.1f : 0), 9)], p);
                if (off < 0.17f) return Hurted(UnderTones[tone > 0.3f ? 2 : 1], p);
                if (off < 0.27f) tone -= 0.07f;
            }
            if (l < 3.9f && up < edge && !(l > 1f && l < 2.45f && Scaled(f, tone, p, out _))) return Throated(f, up, edge, mouth && kind == Kind.Back, tone, shade, hollow, p);
            // The white of its belly, torn into streaks, and gone before its tail.
            float white = -0.80f - 0.16f * Smooth(4.6f, 7f, l) + (cut ? 0.12f * (Read(Wet, l * 1.6f, f.A) - 0.4f) : 0);
            if (up < white && l < 7) return Hurted(PaleTones[Step(tone + 0.36f - 0.2f * hollow, 9)], p);
            tone += worn * (0.35f + 1.5f * MathF.Max(0, tone));
            if (l > 1f && l < 2.45f && Scaled(f, tone, p, out var scale)) return Hurted(scale, p);
            if (cut && lit)
            {
                float shine = f.X * Gleam.X + f.Y * Gleam.Y + f.Z * Gleam.Z;
                if (shine > 0.86f && shade < 0.4f)
                {
                    float s = (shine - 0.86f) / 0.14f, wet = Read(Wet, l, f.A);
                    tone += wet * (s * s * 0.34f - 0.02f) * (Read(Wet, l * 1.9f + 1, f.A) > 0.12f ? 0.75f : 1.1f);
                }
            }
            if (lit)
            {
                // The light of the void under it.
                float under = (-f.Z - 0.42f) * 1.75f - hollow * 0.7f + worn * 1.6f;
                if (under > 0.12f) return Hurted(UnderTones[Step(under, 5)].Mix(RedDeep, p.Red * 0.5f), p);
            }
            return Hurted(HideTones[Step(tone, 9)], p);
        }

        // The scales over its throat, the only ones it has: three uneven rows of them laid over one another round its neck,
        // the largest at its side, a pulse of light running down their edges.
        static bool Scaled(in Fleck f, float tone, in WhalePose p, out Rgba color)
        {
            color = default;
            int side = f.A > MathF.PI ? 1 : 0;
            float round = side == 1 ? 2 * MathF.PI - f.A : f.A;
            if (round < 0.8f) return false;
            // From the row nearest its head back, bowed round the neck; each scale ends in a round tip toward its tail.
            float across = (round - 0.8f) * 5.2f + 0.5f * MathF.Sin(round * 2.4f + side), bow = 0.20f * MathF.Sin((round - 0.7f) * 1.5f);
            float cell = (f.L - 1.05f - bow) / 0.37f, row = 0, off = 0, column = 0, rest = -1, under = 9;
            for (int k = 2; k >= 0; k--)
            {
                float at = across + (k & 1) * 0.5f, c = MathF.Floor(at), o = at - c - 0.5f, own = PixelNoise.Value((int)c + 9, k * 2 + side, 73);
                float to = cell - k - (own - 0.5f) * 0.24f, end = 1.22f + 0.2f * (own - 0.5f) - o * o * 2.2f;
                if (to < 0 || to > end || own < (c < 2 ? 0.45f + 0.15f * k : c > 9 ? 0.35f : k != 1 ? 0.16f : 0.05f)) continue;
                (row, off, column, rest, under) = (k, o, c, end - to, to);
            }
            if (rest < 0) return false;
            float pulse = 0.5f + 0.5f * MathF.Sin(p.Swim * 2.2f - row * 0.9f - column * 0.45f);
            float lit = Math.Clamp(p.Throat * (0.45f + 0.75f * pulse) + (p.Full ? 0.45f : 0), 0, 1);
            var dim = GlowDeep.Mix(RedDeep, p.Red);
            var hue = (p.Full ? Pale : Glow).Mix(RedStar, p.Red * 0.85f);
            // Each grows out of the hide at its root and stands clear of it only at its tip, where it throws a shadow.
            float grown = Smooth(0.25f, 0.95f, under);
            if (rest < 0.2f) color = HideTones[Step(tone + 0.12f, 9)].Mix(dim, 0.55f * grown + 0.3f * lit).Mix(hue, lit * (off < 0.1f ? 1 : 0.75f));
            else if (under < 0.13f) color = HideTones[Step(tone - 0.12f, 9)].Mix(dim, 0.5f * lit);
            else color = HideTones[Step(tone + 0.12f * grown - 0.20f * MathF.Abs(off + 0.15f), 9)].Mix(dim, 0.10f * grown + 0.6f * lit).Mix(hue, 0.35f * lit * lit * grown);
            return true;
        }

        static Rgba Hurted(Rgba c, in WhalePose p) => p.Hurt ? c.Mix(Rim, 0.42f) : c;

        // The pleats of its throat: long folds from its chin to its belly, broad ones and narrow ones, some of them running
        // into the next before the end; over them, in a shut mouth, its teeth.
        static Rgba Throated(in Fleck f, float up, float edge, bool shut, float tone, float shade, float hollow, in WhalePose p)
        {
            float l = f.L, thick = Thick(l);
            bool cut = Is(Trait.Leather), lit = Is(Trait.Light);
            float below = (edge - up) * thick;
            if (shut)
            {
                // Its teeth, hanging over the throat: small and sharp, no two alike, in twos and threes with gaps between.
                float cell = cut ? l * 2.9f + 0.2f * MathF.Sin(l * 5.1f) : l * 2.2f;
                float index = MathF.Floor(cell), on = cell - index, chance = cut ? PixelNoise.Value((int)index + 40, f.A > MathF.PI ? 1 : 0, 71) : 0.5f;
                float size = (0.20f + 0.24f * chance) * (0.6f + 0.4f * Smooth(Nose, -1.8f, l)) * (1 - 0.35f * Smooth(-0.9f, Corner, l));
                float lean = on * 2 - 1 + (cut ? below * 0.9f : 0), drop = size * (1 - MathF.Abs(lean) * (cut ? 1.25f : 1));
                if (below < 0.075f) return Edge;
                if (chance > 0.14f && below < 0.05f + drop) return Hurted(lean > 0.25f ? PaleTones[5] : Pale, p);
                if (chance > 0.14f && below < 0.05f + drop + 0.10f) return PaleTones[0];
                if (below < 0.2f) tone -= 0.12f;
            }
            else if (below < 0.09f && l > Corner) return Hurted(UnderTones[1], p);
            // Round from the middle of its belly.
            float around = f.A > MathF.PI ? f.A - MathF.PI : MathF.PI - f.A;
            float fold = cut ? around * 3.5f + 0.42f * MathF.Sin(around * 3.1f + 0.6f) + 0.24f * MathF.Sin(l * 0.9f + around * 2) + l * 0.1f : around * 4.6f + l * 0.5f;
            float which = MathF.Floor(fold), in_ = fold - which;
            float groove = 0.2f;
            if (cut)
            {
                float own = PixelNoise.Value((int)which, f.A > MathF.PI ? 3 : 4, 83);
                groove = 0.13f + 0.13f * own;
                // Some of them end early and lie flat in the next.
                float ends = own > 0.6f ? -0.3f + 3.4f * (1 - own) : 9;
                groove *= 1 - Smooth(ends - 0.7f, ends, l);
                tone += (own - 0.5f) * 0.08f;
            }
            float white = lit ? tone * 1.05f + 0.36f + 0.16f * MathF.Max(0, -f.Z) - 0.16f * shade - 0.3f * hollow : 0.6f;
            if (in_ < groove) white = lit ? white * 0.42f : 0.15f;
            else
            {
                // Each rounded: the light on its upper side.
                float t = (in_ - groove) / (1 - groove);
                white += (t - 0.45f) * 0.36f;
            }
            // It runs out into the hide behind.
            white -= 0.4f * Smooth(2.4f, 3.9f, l);
            float gone = 0;
            if (cut)
            {
                // On its flanks each fold tapers off into the hide before the scales begin, some sooner than others; along
                // its belly they go on.
                float ends = 4.2f - 3.35f * Smooth(0.15f, 0.95f, around) + 0.7f * (PixelNoise.Value((int)which, 7, 84) - 0.5f);
                gone = Smooth(ends - 1.3f, ends, l + 0.7f * MathF.Abs(in_ - 0.6f));
                white *= 1 - 0.85f * gone;
            }
            var c = PaleTones[Step(white, 9)];
            if (gone > 0.4f) c = c.Mix(HideTones[Step(tone - 0.05f, 9)], MathF.Min(1, MathF.Ceiling((gone - 0.4f) * 5) / 3));
            if (p.Full && l > -1.6f) c = c.Mix(p.Red > 0.5f ? RedStar : Glow, (0.3f + 0.22f * MathF.Sin(p.Swim * 5)) * (1 - gone));
            return Hurted(c, p);
        }

        static Rgba Bladed(in Fleck f, Kind kind, float shade, float hollow, in WhalePose p)
        {
            bool lit = Is(Trait.Light), cut = Is(Trait.Leather), fluke = kind == Kind.Fluke;
            float length = fluke ? 2.7f : 4.6f, t = f.L / length, v = 0.5f + 0.5f * MathF.Cos(f.A);
            float tone = lit ? Bright(f, shade, hollow) : 0.24f;
            float worn = 0;
            if (cut)
            {
                worn = Read(Worn, 3.6f + f.L * 1.1f, v * 1.5f + (f.A > MathF.PI ? 0.4f : 3.6f));
                // The bones of its hand under the skin, spreading toward the tip.
                float bone = v * (3.4f + t) + t * 0.6f, on = bone - MathF.Floor(bone);
                float strong = Smooth(0.12f, 0.4f, t) * (1 - Smooth(0.85f, 1, t));
                tone += (on < 0.22f ? -0.055f : on < 0.5f ? 0.05f : 0) * strong + worn * (0.35f + 1.2f * MathF.Max(0, tone));
            }
            // Its front edge, pale where it is worn, broken where it is not; none where it grows out of the body.
            float grown = Smooth(0.1f, 0.26f, t);
            float rim = (0.035f + (cut ? 0.035f * MathF.Sin(t * 31 + 1) * MathF.Sin(t * 13) : 0)) * grown;
            if (v < rim) return Hurted(PaleTones[Step(0.44f + tone * 0.7f + worn, 9)].Mix(RedStar, p.Red * 0.25f), p);
            if (v < rim + 0.07f * grown) tone += 0.07f;
            var c = HideTones[Step(tone, 9)];
            // The aurora along its back edge, in rays between the bones.
            float ray = MathF.Sin(t * 9 - p.Swim * 2) * 0.12f + (cut ? 0.09f * MathF.Sin(t * 41 + v * 3) * MathF.Sin(t * 17) : 0);
            float glow = Smooth(0.60f + ray, 1.08f, v) * Smooth(0.1f, 0.35f, t);
            if (glow > 0.12f)
            {
                var hue = p.Red > 0.5f ? RedDeep.Mix(AuroraB, t * 0.6f) : AuroraA.Mix(AuroraB, Math.Clamp(t + ray, 0, 1));
                c = c.Mix(hue, MathF.Round(glow * 5) / 5 * 0.72f);
            }
            else if (lit && f.Z < -0.55f && v > 0.2f) c = UnderTones[0].Mix(c, 0.4f);
            return Hurted(c, p);
        }

        static Rgba Mouthed(in Fleck f, Kind kind, float hollow, in WhalePose p)
        {
            float deep = Smooth(Nose - 0.2f, Corner, f.L), across = f.A;
            bool lit = Is(Trait.Light), cut = Is(Trait.Leather);
            if (kind == Kind.Stump)
            {
                // Its hide hangs in tatters round the wound; the light of it runs out from the middle.
                float ragged = 0.34f + 0.12f * MathF.Sin(across * 5) + 0.08f * MathF.Sin(across * 11);
                if (f.L < ragged - 0.12f) return Hurted(HideTones[Step(0.42f + 0.2f * f.Z, 9)], p);
                if (f.L < ragged) return RimBright.Mix(RedStar, p.Red);
                return GlowDeep.Mix(RedDeep, p.Red).Mix(Pale, 0.75f * Smooth(0.6f, 1, f.L)).Mix(FleshTones[1], MathF.Sin(across * 7 + f.L * 4) > 0.5f ? 0.6f : 0);
            }
            if (kind == Kind.Web)
            {
                // Stretched: strands of it from jaw to jaw.
                float strand = MathF.Sin(f.L * 21);
                return Hurted(FleshTones[strand > 0.5f ? 4 : strand > -0.4f ? 2 : 1], p);
            }
            // Under the new light it sinks into the dark from the teeth back, so an open mouth is a hole and not a flat plate.
            float tone = lit ? 0.6f - 0.62f * MathF.Sqrt(deep) - 0.45f * hollow + 0.14f * f.Z : 0.6f - 0.5f * deep;
            Rgba c;
            if (kind == Kind.Palate)
            {
                // The comb of its roof: plates hanging in rows from the ridge down its middle.
                float side = MathF.Abs(across), plate = f.L * 4.6f + side * 1.3f, on = plate - MathF.Floor(plate);
                if (side < 0.1f) tone -= 0.12f;
                else tone += (on < 0.3f ? -0.2f : on > 0.72f ? 0.2f : 0.05f) * (cut ? 1 : 0.7f);
                if (side > 0.86f) tone += 0.25f;
                c = side > 0.2f && on > 0.3f ? PaleTones[Step(tone, 9)] : FleshTones[Step(tone, 7)];
            }
            else
            {
                float side = MathF.Abs(across);
                if (side < 0.05f && f.L < Corner - 0.4f) tone -= 0.16f;
                else if (side < 0.36f) tone += 0.13f;
                else if (side < 0.46f) tone -= 0.14f;
                if (side > 0.88f) tone += 0.3f;
                c = FleshTones[Step(tone, 7)];
            }
            if (lit)
            {
                c = c.Mix(MawDeep, 0.72f * Smooth(0.12f, 0.6f, deep));
                // Its light wells up out of the gullet: the more of it, the nearer to the teeth it comes and the whiter its heart, in steps as pixels have it.
                float from = 0.8f - 0.75f * p.Maw, near = MathF.Round(5 * Smooth(from, from + 0.42f, deep + 0.14f * (1 - MathF.Abs(across)))) / 5;
                var hue = p.Red > 0.5f ? RedStar : MawLit;
                return c.Mix(hue.Mix(Pale, 0.55f * p.Maw * MathF.Round(3 * Smooth(from + 0.4f, from + 0.85f, deep)) / 3), MathF.Min(1, 1.3f * p.Maw) * 0.85f * near);
            }
            return c.Mix(p.Red > 0.5f ? RedStar : MawLit, p.Maw * (0.2f + 0.55f * deep) * (kind == Kind.Palate ? 0.7f : 1));
        }

        // ---- Lights on it, under the new light ----

        // A point of its skin, wherever it stands out to there (OnHide).
        static bool OnSkin(in WhalePose p, float l, float up, int which, out int x, out int y, float under = 0.3f)
        {
            var s = l < Corner && p.Mouth > 0.02f ? Tilted(p, SliceAt(l), Corner - l, (up > LipLine(l) ? UpperSwing : -LowerSwing) * p.Mouth, 0) : SliceAt(l);
            float side = which * MathF.Sqrt(MathF.Max(0, 1 - up * up));
            Skinned(l, up, side, out float high, out float wide);
            Where(s.At, s.Up * (high * s.R) + s.Side * (wide * s.R), out float sx, out float sy, out float depth);
            x = (int)sx;
            y = (int)sy;
            if ((s.Up * up + s.Side * side).Dot(Eye3) < 0.1f || x < 3 || y < 3 || x >= Size - 3 || y >= Size - 3) return false;
            return depth >= Near[y * Size + x] - under;
        }

        // Light over what is there already.
        static void Shine(int x, int y, Rgba color, float much)
        {
            int i = y * Size + x;
            if (x < 0 || y < 0 || x >= Size || y >= Size || What[i] == Kind.None || What[i] == Kind.Palate || What[i] == Kind.Tongue || What[i] == Kind.Stump) return;
            Paint[i] = Paint[i].Mix(color, Math.Clamp(much, 0, 1));
        }

        static void LightsOn(in WhalePose p)
        {
            var star = Pale.Mix(RedStar, p.Red);
            for (int k = 0; k < 110; k++)
            {
                float l = Nose + 1.2f + PixelNoise.Value(k, 1, 61) * (TailRoot - Nose - 1.6f), up = -0.1f + 1.08f * PixelNoise.Value(k, 2, 61);
                int which = k % 2 == 0 ? 1 : -1;
                float beat = 0.5f + 0.5f * MathF.Sin(p.Swim * (0.6f + PixelNoise.Value(k, 3, 61)) + k * 1.7f);
                float lit = p.Stars * (0.35f + 0.65f * beat) * (k % 5 == 0 ? 1.5f : 0.8f);
                if (lit < 0.12f || PixelNoise.Value(k, 4, 61) > 0.35f + 0.65f * p.Stars || !OnSkin(p, l, up, which, out int x, out int y)) continue;
                var hue = (k % 3 == 0 ? Glow : k % 3 == 1 ? Pale : MawLit).Mix(RedStar, p.Red);
                Shine(x, y, hue, lit);
                if (k % 5 != 0 || p.Stars < 0.6f) continue;
                Shine(x - 1, y, hue, lit * 0.45f);
                Shine(x + 1, y, hue, lit * 0.45f);
                Shine(x, y - 1, hue, lit * 0.45f);
                Shine(x, y + 1, hue, lit * 0.45f);
            }
            for (int which = -1; which <= 1; which += 2)
            {
                // The line of lights down its flank, large and small as they come.
                int n = 0;
                for (float l = 1.05f; l < 8.5f; l += 0.36f + 0.2f * PixelNoise.Value(n, 1, 67), n++)
                {
                    if (!OnSkin(p, l, 0.34f - 0.15f * Smooth(1, 7, l) + 0.03f * MathF.Sin(l * 1.7f), which, out int x, out int y)) continue;
                    float size = PixelNoise.Value(n, 2, 67);
                    Shine(x, y, star, 1);
                    if (size > 0.3f) Shine(x + 1, y, star, size > 0.6f ? 1 : 0.5f);
                    if (size > 0.6f) { Shine(x, y + 1, star, 0.9f); Shine(x + 1, y + 1, star, 0.7f); }
                    Shine(x, y - 1, GlowDeep, 0.35f);
                    Shine(x - 1, y, GlowDeep, 0.35f);
                    Shine(x, y + (size > 0.6f ? 2 : 1), GlowDeep, 0.3f);
                }
                Eyed(p, which, star);
            }
        }

        // Its eye: a crescent under the brow, thick in the middle and drawn out to two points, a bright point in it.
        static readonly string[] Crescent =
        {
            "..11.......",
            "...221.....",
            "....332....",
            ".....333...",
            ".12...333..",
            ".23...333..",
            "......333..",
            ".....333...",
            "...3332....",
            ".2332......",
            "11.........",
        };

        static void Eyed(in WhalePose p, int which, Rgba star)
        {
            // Set under its brow on a bulge of its own, so that it still looks out from the side of its head when the head is
            // seen from the front: there it sits a little higher, and narrower.
            var head = SliceAt(0.33f);
            float full = (head.Up * 0.24f + head.Side * (which * 0.97f)).Dot(Eye3), slant = 1 - Smooth(0.2f, 0.7f, full), slim = 1 - 0.35f * slant;
            if (!OnSkin(p, 0.33f, 0.24f + 0.12f * slant, which, out int ex, out int ey, 0.3f + 0.45f * slant)) return;
            // Which way its nose is from its eye, in the picture.
            int dir = MathF.Cos(p.Facing) >= 0 ? 1 : -1;
            // The socket: dark, deepest under the brow.
            bool shut = p.Blind || p.Blink;
            for (int yy = -6; yy <= 6; yy++)
                for (int xx = -8; xx <= 8; xx++)
                {
                    float d = xx * xx / (52f * slim * slim) + yy * yy / 30f;
                    if (d < 1) Shine(ex + xx, ey + yy, Edge, shut ? 0.55f : d < 0.72f ? 1 : 0.6f);
                }
            if (p.Blind)
            {
                // Sealed by a wound: a long scar from its brow down over the shut lid, light running out of it.
                for (int k = -9; k <= 9; k++)
                {
                    int x = ex + (k * 5 / 9 + (k > 2 ? 1 : 0)) * dir, y = ey + k;
                    bool end = Math.Abs(k) > 6;
                    Shine(x, y, end ? Rim : RimBright, 1);
                    if (!end) Shine(x + 1, y, Pale, 0.8f);
                    Shine(x - 1, y, Edge, 0.8f);
                    if (Math.Abs(k) is 2 or 5) for (int j = -3; j <= 3; j++) if (j is < 0 or > 1) Shine(x + j, y - j * dir / 3, Rim, 0.95f);
                }
                for (int k = -6; k <= 6; k++) Shine(ex + k, ey + (Math.Abs(k) > 4 ? 1 : 2), RimDim, 1);
                Shine(ex - dir, ey + 4, star, 1);
                Shine(ex - dir, ey + 5, star, 0.8f);
                Shine(ex - dir, ey + 8, star, 0.6f);
                return;
            }
            if (p.Blink)
            {
                for (int k = -6; k <= 6; k++) Shine(ex + k, ey + (Math.Abs(k) > 4 ? 0 : Math.Abs(k) > 2 ? 1 : 2), Rim.Mix(star, Math.Abs(k) < 3 ? 0.35f : 0), 1);
                return;
            }
            for (int yy = 0; yy < 11; yy++)
                for (int at = -5; at <= 5; at++)
                {
                    int xx = (int)MathF.Round(5 + at / slim);
                    char c = xx < 0 || xx > 10 ? '.' : Crescent[yy][xx];
                    if (c == '.') continue;
                    Shine(ex - at * dir, ey + yy - 5, c == '3' ? star : c == '2' ? Pleat.Mix(RedStar, p.Red) : Rim.Mix(RedDeep, p.Red), 1);
                }
        }

        // ---- Its outline ----

        static void Edged(in WhalePose p, PixelImage image)
        {
            var rim = Rim.Mix(RedDeep, p.Red * 0.7f);
            var bright = RimBright.Mix(RedStar, p.Red * 0.6f);
            bool one = Is(Trait.OneBody), cut = Is(Trait.Leather);
            float jump = one ? 0.75f : 0.35f;
            for (int y = 1; y < Size - 1; y++)
            {
                bool there = y >= _top - 1 && y <= _bottom + 1;
                for (int x = 1; x < Size - 1; x++)
                {
                    int i = y * Size + x;
                    var kind = What[i];
                    if (kind == Kind.None)
                    {
                        image[x, y] = there && (What[i - 1] != Kind.None || What[i + 1] != Kind.None || What[i - Size] != Kind.None || What[i + Size] != Kind.None) ? Edge : Rgba.Clear;
                        continue;
                    }
                    var c = Paint[i];
                    if (kind != Kind.Palate && kind != Kind.Tongue && kind != Kind.Tooth && kind != Kind.Stump)
                    {
                        float near = Near[i];
                        bool low = What[i + Size] == Kind.None, high = What[i - Size] == Kind.None, aside = What[i - 1] == Kind.None || What[i + 1] == Kind.None;
                        ref var f = ref Flecks[i];
                        // The light from below runs along its lower edge, thick and thin, and breaks off here and there.
                        float run = cut ? Cloud(x * 0.13f, y * 0.13f, 88) : 0.6f;
                        if (low) c = run > 0.38f ? bright : rim;
                        else if (aside) c = f.Z < 0.15f ? run > 0.55f ? bright.Mix(rim, 0.5f) : rim : RimDim;
                        else if (high) c = c.Mix(RimDim, 0.6f);
                        else if (What[i + Size * 2] == Kind.None && run > 0.55f && f.Z < 0.2f) c = c.Mix(rim, 0.6f);
                        else
                        {
                            // Where a part of it lies clear of another, a dark line behind the nearer one.
                            float over = MathF.Max(MathF.Max(Near[i - 1], Near[i + 1]), MathF.Max(Near[i - Size], Near[i + Size])) - near;
                            if (over > jump) c = Edge;
                            else if (near - Near[i + Size] > jump) c = c.Mix(rim, 0.75f);
                        }
                    }
                    if (p.Gone > 0 && PixelNoise.Value(x / 2, y / 2, 17) < p.Gone * 1.15f)
                    {
                        float s = PixelNoise.Value(x, y, 23);
                        c = s < 0.06f ? Pale.Mix(RedStar, p.Red) : s < 0.12f ? Glow : Rgba.Clear;
                    }
                    image[x, y] = c;
                }
            }
        }
    }
}
