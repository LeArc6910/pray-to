using System;

namespace Game.Client
{
    // How the hydra's flesh is coloured (the look trial, Docs/BossLook.md): a wet black hide, violet in its shadows and sea green
    // where it is lit, with marks of a pale green that are few and great on its flanks and small and many elsewhere, and
    // broad pale plates down its throats and breast. How it is laid is FleshCanvas.cs, how it is built BlackHydraArt.Body.cs.
    static partial class BlackHydraArt
    {
        // Off, it is drawn as it was before the trial, dot for dot.
        public static bool Fresh = true;

        // Its eyes, a dull ember that burns only at the middle.
        static readonly Rgba SlitInk = Rgba.Hex("cc5e0a"), SlitRim = Rgba.Hex("6e2406"), SlitHot = Rgba.Hex("ffa422");

        // From its darkest to its brightest.
        static readonly Rgba[] Pelt = Palette("05050d", "090a15", "0e121c", "131b23", "19282d", "243a3b", "365551", "567f78", "92bfa9");
        static readonly Rgba[] Plates = Palette("11192a", "19303e", "274d53", "387068", "4f9581", "6fb898", "95d6b2", "bcebcc", "e8fbe6");
        static readonly Rgba[] Marks = Palette("132c38", "1b4649", "2a6a60", "3f8f77", "5bb38f", "7bd0a7", "9fe6bf", "c4f6d8", "ecfff0");
        static readonly Rgba[] Bony = Palette("06060e", "10111d", "1a1f2c", "26313b", "394b50", "546e6c", "7d9b8f", "adc6b4", "dcebd8");
        static readonly Rgba[] Claw = Palette("171a26", "2b323c", "4b5659", "728079", "9dab9e", "c2ccba", "dfe5d2", "f3f5e6", "ffffff");

        // How its skin lies: smooth, in broad scutes down its back, in small scales over its shoulders and thighs.
        const byte Smooth = 0, Scutes = 1, Scales = 2;

        sealed partial class Canvas
        {
            protected override bool Fresh => BlackHydraArt.Fresh;

            protected override bool Melts(Coat coat) => coat <= Coat.Skull;

            protected override Rgba Colour(ref Dot dot, float light, float dark, bool rim, int x, int y)
            {
                int part = dot.Part;
                switch (dot.Coat)
                {
                    case Coat.Eye: return dot.Along > 0.8f || dot.Along < 0.06f || light < -0.1f ? SlitRim : dot.Along > 0.25f && dot.Along < 0.6f && light > 0.3f ? SlitHot : SlitInk;
                    case Coat.Pupil: return Pupil;
                    case Coat.Tooth: return Claw[Math.Max(3, Rung(0.42f + 0.3f * light - dark * 0.5f + 0.32f * dot.Along, 9))];
                    case Coat.Nail: return Claw[Math.Max(1, Rung(0.36f + 0.4f * light + 0.35f * dot.Along - dark + (rim ? 0.12f : 0), 9))];
                    case Coat.Flesh: return Flesh[Step(light * 0.6f + 0.05f - dark + (PixelNoise.Value(x / 2, y / 2, 61) - 0.5f) * 0.5f)];
                    case Coat.Water: return Water[Step(light * 0.6f + 0.45f)];
                    case Coat.Mouth:
                        return part >= 0 && Look.Water(part) > 0.5f ? Water[Step(light * 0.5f + 0.55f)] : Mouth[Step(light * 0.75f + 0.36f + dot.Tone - dark * 0.9f)];
                    case Coat.Horn:
                    {
                        float ring = dot.Along * 3.2f - MathF.Floor(dot.Along * 3.2f);
                        float tone = dot.Plate ? dot.Tone - dark + (rim ? 0.16f : 0) : (rim ? 0.38f : 0.19f) + 0.42f * light + (ring < 0.3f ? -0.13f : 0.03f) + 0.13f * dot.Along - dark;
                        return Bony[Rung(tone, 9)];
                    }
                }
                return dot.Belly ? Plated(ref dot, light, dark - (rim && dark < 0.2f ? 0.1f : 0)) : Pelted(ref dot, light, dark, rim, x, y);
            }

            // Its hide. Its back toward the light and its belly away from it, whatever the light on each limb by itself.
            Rgba Pelted(ref Dot dot, float light, float dark, bool rim, int x, int y)
            {
                int part = dot.Part;
                float tone = 0.14f + 0.45f * MathF.Max(-0.18f, light) + 0.1f * Up(ref dot) + 0.06f * dot.V - dark * 1.15f + dot.Tone + (rim && dark < 0.2f ? 0.17f : 0);
                // How far round its limb, from its back: 1 at its side, 2 under it.
                float sum = MathF.Abs(dot.U) + MathF.Abs(dot.V) + 1e-4f, round = dot.V >= 0 ? MathF.Abs(dot.U) / sum : 2 - MathF.Abs(dot.U) / sum;
                int left = dot.U < 0 ? 1 : 0;
                float mark = Marked(ref dot, round, left);
                if (mark > 0)
                {
                    // Bright in the middle and dimmer about its rim, so that it lies in the hide and not on it.
                    float lit = 0.36f + 0.44f * light + 0.08f * Up(ref dot) - dark * 1.2f + 0.24f * Look.Glow + (mark > 0.42f ? 0.09f : -0.1f) + dot.Tone;
                    return Marks[Rung(lit, 9)];
                }
                if (dot.Grain != Smooth) tone += Scaly(ref dot, round, left, tone);
                // Wet: where it turns full to the light it shines, in short streaks along it.
                if (light > 0.84f && dot.Thick > 6 && dot.Joint < 0.3f && PixelNoise.Value((int)(dot.Along * 1.6f), (int)(round * 6) + left * 16, 33) > 0.6f) tone += 0.1f;
                var ink = Pelt[Rung(tone, 9)];
                if (part >= 0 && (Look.Lit >> part & 1) != 0) ink = ink.Mix(Water[Math.Min(6, Step(light) + 1)], 0.45f);
                return ink;
            }

            // How deep in a mark a dot lies: 0 for not at all, 1 for its very middle.
            static float Marked(ref Dot dot, float round, int left)
            {
                switch (dot.Coat)
                {
                    case Coat.Trunk: return Blot(dot.Along, round, left, 0.66f, 0.55f, 0.36f, 0.33f, 0.18f, 8);
                    case Coat.Neck: return Blot(dot.Along, round, left, 0.68f, 0.6f, 0.3f, 0.3f, 0.15f, 5);
                    case Coat.Tail: return dot.Thick < 3 ? 0 : Blot(dot.Along, round, left, 0.56f, 0.62f, 0.2f, 0.26f, 0.115f, 7);
                    case Coat.Skull: return dot.Along > 1.6f ? 0 : 0.7f * Blot(dot.Along * 0.9f, round, left, 0.34f, 0.62f, 0.4f, 0.11f, 0.075f, 12);
                    case Coat.Thigh:
                    {
                        // A patch of cobbles, close in its middle and lost at its edge.
                        float a = dot.Along * 5.2f, b = round * (dot.U < 0 ? -1 : 1) * 4.2f;
                        int row = (int)MathF.Floor(a);
                        b += (row & 1) * 0.5f;
                        int column = (int)MathF.Floor(b);
                        float chance = PixelNoise.Value(row, column, 10), grow = 0.24f + 0.24f * PixelNoise.Value(column, row, 11);
                        float ox = a - row - 0.3f - 0.4f * PixelNoise.Value(row, column, 12), oy = b - column - 0.5f;
                        float off = (row + 0.5f) / 5.2f - 0.52f, from = off * off * 3.4f + round * round * 0.75f;
                        if (chance < 0.12f + from || dot.Along > 1.7f) return 0;
                        float d = (ox * ox + oy * oy) / (grow * grow);
                        return d < 1 ? 1 - d * 0.7f : 0;
                    }
                }
                return 0;
            }

            // Marks in a row down each side, `every` so far along and about `at` round, each a size and a crook of its own.
            static float Blot(float along, float round, int left, float every, float at, float loose, float high, float wide, int seed)
            {
                float cell = along / every + left * 0.37f, row = MathF.Floor(cell);
                int n = (int)row;
                float a = PixelNoise.Value(n, left, seed), b = PixelNoise.Value(n, left, seed + 40), c = PixelNoise.Value(n, left, seed + 80);
                if (c < 0.1f) return 0;
                float size = 0.5f + 0.75f * b, off = round - at - (a - 0.5f) * loose, tall = high * size;
                float rise = off / tall;
                if (rise > 1 || rise < -1) return 0;
                // It bends and thins toward its ends, and one side of it is nicked.
                float middle = (0.3f + 0.4f * c) * every + 0.06f * Bow(off * 1.6f + a * 7) + 0.03f * Bow(off * 5 + b * 9), half = wide * (0.7f + 0.5f * a) * (1 - 0.55f * rise * rise - 0.22f * MathF.Max(0, Bow(off * 4 + c * 5)));
                float d = MathF.Abs((cell - row) * every - middle) / half;
                return d < 1 ? (1 - d * d * 0.75f) * (1 - 0.6f * rise * rise) : 0;
            }

            // A sine near enough, of turns.
            static float Bow(float x)
            {
                x -= MathF.Floor(x + 0.5f);
                return 8 * x - 16 * x * MathF.Abs(x);
            }

            // Scales laid over one another toward its tail: what they add to the light at this dot.
            static float Scaly(ref Dot dot, float round, int left, float tone)
            {
                bool broad = dot.Grain == Scutes;
                float across = (left == 1 ? -round : round) * dot.Columns * (broad ? 0.6f : 1), rows = broad ? 2 : 3.2f;
                float cell = dot.Along * rows, row = MathF.Floor(cell), inRow = cell - row;
                float set = across + (((int)row & 1) == 0 ? 0.5f : 0), column = MathF.Floor(set), off = set - column - 0.5f, end = 1 - off * off * 1.6f;
                if (inRow > end)
                {
                    // Each ends in a round tip over the next.
                    row += 1; inRow -= 1;
                    set = across + (((int)row & 1) == 0 ? 0.5f : 0); column = MathF.Floor(set); off = set - column - 0.5f;
                    end = 1 - off * off * 1.6f;
                }
                float rest = end - inRow, chance = PixelNoise.Value((int)row, (int)column, 77), patch = PixelNoise.Value((int)row >> 1, (int)column >> 1, 29);
                // Where they stop, they stop scale by scale.
                float shown = broad ? dot.V - 0.35f : dot.V * 0.5f + patch - 0.62f, keep = MathF.Min(1, (shown + (chance - 0.5f) * 0.4f) * 6);
                if (keep <= 0) return 0;
                keep *= MathF.Max(0, 1 - dot.Joint * 0.6f) * (tone > 0.38f ? 1 : tone > 0.24f ? 0.7f : tone > 0.14f ? 0.35f : 0);
                if (rest < (broad ? 0.17f : 0.24f)) return (broad ? -0.17f : -0.12f) * keep;
                if (rest > (broad ? 0.42f : 0.55f)) return (chance - 0.5f) * 0.06f * keep;
                return (tone > 0.36f && patch > 0.55f ? 0.13f : 0.07f) * keep;
            }

            // The plates of its throats and breast, each broad and pale, hanging a little at its middle, dark where the next begins.
            Rgba Plated(ref Dot dot, float light, float dark)
            {
                float long_ = dot.Along * 1.62f + 0.4f * dot.U * dot.U, band = long_ - MathF.Floor(long_), side = MathF.Abs(dot.U);
                float tone = 0.5f + 0.3f * light - dark * 1.1f + dot.Tone;
                if (band < 0.15f) tone -= 0.34f;
                else if (band > 0.82f) tone -= 0.08f;
                else if (band < 0.45f) tone += 0.1f;
                // A broad plate has a keel: one half of it a little toward the light. At its sides it goes under the hide.
                tone += dot.X < 0.1f ? 0.03f : -0.05f;
                if (side > 0.8f) tone -= 0.16f;
                if (dot.Coat == Coat.Tail) tone -= 0.16f;
                int part = dot.Part;
                // What rises in its throat shines through.
                if (part >= 0 && dot.Coat == Coat.Neck && Look.Water(part) > 0 && dot.Along < NeckRun * Look.Water(part) && dot.Along > NeckRun * Look.Water(part) - 3.2f) return Water[Math.Min(6, Rung(tone, 7) + 1)];
                return Plates[Rung(tone, 9)];
            }
        }
    }
}
