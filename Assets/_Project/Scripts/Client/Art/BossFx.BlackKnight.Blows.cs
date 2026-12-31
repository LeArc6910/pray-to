using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The black knight's hammer itself (Docs/EffectReview/black_knight.md): the print of its flat face where it met the floor,
    // the furrow of its head going round, and the floor it beats on passing the blow on to the stones round it. Everything
    // heavy stays where it hurts, and the middle clears first.
    static partial class BossEffects
    {
        // Whose blow it is, in BossContext.Count of his own effects: each shows its way with something else.
        public const int KnightPlainLook = 0, KnightWaveLook = 1, KnightTideLook = 2, KnightIronLook = 3, KnightSplitLook = 4, KnightKnotLook = 5, KnightNailLook = 6, KnightRoofLook = 7;

        // The hammer's face along Dir's right angle, half as deep as it is wide.
        const int HammerWide = 17, HammerDeep = 9;

        // The face of the hammer as it meets the floor: white for a moment, then the four corners of it pressed into the
        // stone, still hot; stone dust shoved out to both sides and nowhere else. Big: twice the hammer.
        static float KnightHammer(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            float grown = c.Big ? 1.7f : 1, dx = Cos(c.Dir), dy = Sin(c.Dir), wide = HammerWide * grown, deep = HammerDeep * grown;
            (float X, float Y) At(float along, float across) => (dx * along - dy * across, (dy * along + dx * across));
            if (t < 0.1f)
            {
                // White along the face, ragged: tongues of it out of both long sides, thinner to the ends.
                float big = t < 0.05f ? 1 : 0.6f;
                for (int i = -3; i <= 3; i++)
                {
                    var (x, y) = At(0, i * wide * 0.29f);
                    int size = Math.Max(3, (int)((7 - Math.Abs(i)) * big * grown));
                    Put(o, FxShape.Dot, FxRamp.Gold, size + 2, 2, x, y, 0.8f, c.Dir);
                    Put(o, FxShape.Dot, FxRamp.Plain, size, 3, x, y, 1, c.Dir);
                    if (Math.Abs(i) == 3) continue;
                    float out_ = (7 + 7 * Rnd(c.Seed, i + 4, 16)) * big * grown;
                    Put(o, FxShape.Streak, FxRamp.Gold, Even(out_ + 4), 1, x + ((i & 1) == 0 ? dx : -dx) * out_ * 0.7f, y + ((i & 1) == 0 ? dy : -dy) * out_ * 0.7f, 1, (i & 1) == 0 ? c.Dir : c.Dir + 180);
                }
                Put(o, FxShape.Glint, FxRamp.Gold, 21, 2, 0, 0);
            }
            FxLayers.Light(o, FxRamp.Gold, 52 * grown, 0.8f * (1 - U(t, 0.02f, 0.22f)), 0, 0, 3);
            // Its corners, two strokes each.
            float hot = 1 - U(t, 0.05f, 0.4f), left = 1 - U(t, 0.6f, life);
            for (int k = 0; k < 4; k++)
            {
                int su = (k & 1) == 0 ? 1 : -1, sv = k < 2 ? 1 : -1;
                for (int part = 0; part < 4; part++)
                {
                    var (x, y) = At(su * (deep - (part == 3 ? 3 : 0)), sv * (wide - (part == 1 ? 3 : part == 2 ? 6 : 0)));
                    Put(o, FxShape.Dot, FxRamp.Smoke, 4, 0, x, y - 1, left, c.Dir, true);
                    if (hot > 0.05f) Put(o, FxShape.Dot, hot > 0.5f ? FxRamp.Fire : FxRamp.Blood, 2, hot > 0.5f ? 2 : 1, x, y, hot, c.Dir, true);
                }
            }
            // Shoved out to both sides.
            for (int i = 0; i < 12; i++)
            {
                float u = t / (0.28f + 0.16f * Rnd(c.Seed, i, 11));
                if (u >= 1) continue;
                int side = (i & 1) == 0 ? 1 : -1;
                var (x, y) = At((Rnd(c.Seed, i, 12) - 0.5f) * 2.2f * deep, side * (wide + (6 + 26 * Rnd(c.Seed, i, 13)) * Out(u) * grown));
                if (i % 3 == 0) Put(o, FxShape.Smoke, FxRamp.Smoke, Even(9 + 7 * u), Math.Min(3, (int)(u * 4)), x, y, 0.6f * (1 - u), 0, true);
                else Put(o, FxShape.Chunk, FxRamp.Smoke, 3 + i % 3, 4 + (i & 3), x, y + 4 * 9 * u * (1 - u), 1 - u * u);
            }
            // A few sparks off the steel.
            for (int i = 0; i < 6; i++)
            {
                float u = t / (0.22f + 0.12f * Rnd(c.Seed, i, 14)), way = 30 + 120 * (i + Rnd(c.Seed, i, 15)) / 6;
                if (u < 1) Put(o, FxShape.Ember, FxRamp.Gold, 6, u < 0.5f ? 0 : 1, Cos(way) * 26 * Out(u) * grown, Sin(way) * 22 * Out(u) * grown - 8 * u * u, 1 - u, way);
            }
            return life;
        }

        // The hammer's head going round through a wedge (Dir its middle, Width degrees, Size its reach), from the right hand to
        // the left: sparks flung along the way it goes, a furrow scraped where the head was and only there, hot and then
        // dark, and a short red shade behind it. A small spark where it starts, a large one where it stops.
        static float KnightReap(in BossContext c, float t, List<FxStamp> o)
        {
            const float sweep = 0.17f, life = 1.15f;
            float R = c.Size, wide = Math.Clamp(c.Width, 20, 300), from = c.Dir - wide / 2, swept = U(t, 0, sweep), head = from + wide * swept;
            if (t < sweep + 0.12f)
            {
                float fade = 1 - U(t, sweep, sweep + 0.12f);
                int span = 10 * Math.Clamp((int)(wide * swept / 10), 1, 5);
                Put(o, FxShape.Smear, FxRamp.Blood, Even(R * 0.93f), span, 0, 0, 0.75f * fade, head - span / 2f);
                Put(o, FxShape.Smear, FxRamp.Danger, Even(R * 0.78f), span, 0, 0, 0.45f * fade, head - span / 2f);
                FxLayers.Light(o, FxRamp.Fire, 44, fade, Cos(head) * R * 0.86f, Sin(head) * R * 0.86f, 2);
            }
            // The furrow, two teeth of it.
            int n = Math.Clamp((int)(wide / 9), 4, 15);
            for (int i = 0; i < n; i++)
            {
                float turn = (i + 0.5f) / n, own = t - sweep * turn;
                if (own < 0) continue;
                for (int tooth = 0; tooth < 2; tooth++)
                {
                    float at = from + wide * turn, far = R * (tooth == 0 ? 0.9f : 0.76f) + 2 * (Rnd(c.Seed, i, 21 + tooth) - 0.5f), x = Cos(at) * far, y = Sin(at) * far;
                    Put(o, FxShape.Streak, own < 0.12f ? FxRamp.Fire : own < 0.3f ? FxRamp.Blood : FxRamp.Smoke, Even(R * wide / n * 0.0175f * 0.8f + 4), own < 0.3f ? 2 : 1, x, y, own < 0.3f ? 1 : 0.7f * (1 - U(own, 0.5f, 0.95f)), at + 90, true);
                }
                // Iron filings, orange, lying beside it.
                float u = own / (0.5f + 0.3f * Rnd(c.Seed, i, 23)), dust = from + wide * (turn + 0.02f), out_ = R * (0.83f + 0.1f * Rnd(c.Seed, i, 24));
                if (u < 1) Put(o, FxShape.Ember, u < 0.6f ? FxRamp.Fire : FxRamp.Blood, 2, u < 0.3f ? 0 : 1, Cos(dust) * out_, Sin(dust) * out_ + 5 * u * (1 - u), 1 - u * u, dust + 90);
            }
            // Flung off the head the way it goes.
            for (int i = 0; i < 12; i++)
            {
                float turn = (i + 0.7f) / 12, u = (t - sweep * turn) / (0.16f + 0.1f * Rnd(c.Seed, i, 25));
                if (u < 0 || u >= 1) continue;
                float at = from + wide * turn, way = at + 90, run = (14 + 18 * Rnd(c.Seed, i, 26)) * Out(u), far = R * (0.8f + 0.1f * Rnd(c.Seed, i, 27));
                Put(o, FxShape.Streak, FxRamp.Gold, Even(12 - 6 * u), 1, Cos(at) * far + Cos(way) * run, Sin(at) * far + Sin(way) * run, 1 - u * u, way - 12 * u);
            }
            if (t < 0.1f) Put(o, FxShape.Glint, FxRamp.Gold, 9, 1, Cos(from) * R * 0.86f, Sin(from) * R * 0.86f, 1 - t / 0.1f);
            if (In(t, sweep - 0.02f, sweep + 0.2f)) Put(o, FxShape.Glint, FxRamp.Gold, 25, 2, Cos(from + wide) * R * 0.86f, Sin(from + wide) * R * 0.86f, 1 - U(t, sweep + 0.08f, sweep + 0.2f));
            return life;
        }

        // All round where he struck, Size out: how the blow gets from the hammer to the rim. By Count: splits running to the
        // foot of each stone, sparks swept round, or light let down through the hammer and out over the water. Its middle
        // is clear again before the stones are down.
        static float KnightPound(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.0f;
            float R = c.Size, far = Math.Max(10, R - 18);
            int stones = Math.Max(5, (int)Math.Round(2 * Math.PI * (R / 16 - 1.1f) / 2.4f));
            bool tide = c.Count == KnightTideLook, iron = c.Count == KnightIronLook, nail = c.Count == KnightNailLook;
            // Dust off the middle, out from under the hammer and gone.
            int puffs = nail ? 6 : 9;
            for (int i = 0; i < puffs; i++)
            {
                float u = (t - 0.02f) / (0.26f + 0.1f * Rnd(c.Seed, i, 31)), at = 360f * (i + 0.6f * Rnd(c.Seed, i, 32)) / puffs;
                if (u < 0 || u >= 1) continue;
                float r = R * (0.25f + 0.5f * Out(u));
                Put(o, FxShape.Smoke, tide ? FxRamp.Mist : FxRamp.Smoke, Even(8 + 8 * u), Math.Min(3, (int)(u * 4)), Cos(at) * r, Sin(at) * r, 0.5f * (1 - u), 0, true);
            }
            if (!iron && !tide)
            {
                // To each stone's foot.
                const float run = 0.09f;
                for (int i = 0; i < stones; i++)
                    for (int part = 0; part < 2; part++)
                    {
                        float own = t - run * part;
                        if (own < 0) continue;
                        float at = 360f * i / stones, from = nail ? 6 : 16, r = from + (far - from) * (0.25f + 0.5f * part);
                        int cool = own < 0.1f ? 0 : own < 0.26f ? 1 : 2;
                        Put(o, FxShape.Crack, c.Ramp == FxRamp.Smoke && own > 0.3f ? FxRamp.Smoke : FxRamp.Blood, SkillFxArt.Step4((int)((far - from) / 2) + 4), SkillFxArt.SplitFrame(c.Seed + i * 2 + part, cool), Cos(at) * r, Sin(at) * r, 1 - U(own, 0.5f, 0.85f), at, true);
                    }
            }
            if (iron)
            {
                // Round and round the rim, tails behind them.
                for (int i = 0; i < 7; i++)
                {
                    float u = t / (0.42f + 0.1f * Rnd(c.Seed, i, 33));
                    if (u >= 1) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        float at = 360f * i / 7 + 150 * Out(u) - 5.5f * k * (1 - 0.5f * u), r = R * (0.92f - 0.05f * (i % 3));
                        Put(o, k == 0 ? FxShape.Streak : FxShape.Ember, k < 2 ? FxRamp.Fire : FxRamp.Blood, k == 0 ? 14 : 6, k == 0 ? 2 : k - 1, Cos(at) * r, Sin(at) * r, (1 - 0.2f * k) * (1 - u * u), at + 90);
                    }
                }
                // Filings hot on the stones, then ash.
                for (int i = 0; i < 18; i++)
                {
                    float own = t - 0.05f - 0.2f * i / 18, at = 360f * SkillFx.Frac(i * 0.618034f), r = R * (0.62f + 0.3f * Rnd(c.Seed, i, 34));
                    if (own < 0) continue;
                    if (own < 0.35f) Put(o, FxShape.Dot, FxRamp.Fire, 2, own < 0.15f ? 2 : 1, Cos(at) * r, Sin(at) * r + 5, 1);
                    else Put(o, FxShape.Dot, FxRamp.Smoke, 2, 0, Cos(at) * r, Sin(at) * r + 5 - 6 * U(own, 0.35f, 0.8f), 1 - U(own, 0.5f, 0.8f));
                }
            }
            if (tide)
            {
                // From the sign on him down the hammer, and out: crests one behind another, each broken where another starts.
                if (t < 0.09f)
                {
                    float down = t / 0.09f;
                    for (int k = 0; k < 4; k++) Put(o, FxShape.Dot, FxRamp.Cold, 5 - k, 3 - Math.Min(2, k), 0, 46 * (1 - down) + 7 * k, 1 - 0.2f * k);
                    Put(o, FxShape.Glint, FxRamp.Cold, 17, 2, 0, 46 * (1 - down));
                }
                for (int ring = 0; ring < 2; ring++)
                {
                    float u = (t - 0.07f - 0.11f * ring) / 0.34f;
                    if (u < 0 || u >= 1) continue;
                    int r = SkillFxArt.Step4((int)(14 + (R - 20) * Out(u)));
                    for (int k = 0; k < 5; k++) Put(o, FxShape.Crescent, FxRamp.Cold, r, 40, 0, 0, (ring == 0 ? 1 : 0.6f) * (1 - u * u), 72 * k + 36 * ring);
                }
                // What of it froze there stands a moment.
                for (int i = 0; i < 9; i++)
                {
                    float own = t - 0.3f - 0.02f * i, at = 40 * i + 14 * Rnd(c.Seed, i, 35), r = R * (0.72f + 0.16f * Rnd(c.Seed, i, 36));
                    if (own < 0) continue;
                    int tall = Even((7 + 6 * Rnd(c.Seed, i, 37)) * Math.Min(1, own / 0.06f));
                    if (tall >= 4) Put(o, FxShape.Shard, FxRamp.Cold, tall, 0, Cos(at) * r, Sin(at) * r + tall * 0.45f, 1 - U(own, 0.28f, 0.45f), 90 + 14 * (Rnd(c.Seed, i, 38) - 0.5f));
                }
            }
            return life;
        }

        // His shoulder at the front of the charge: gold bent round it (a loop while he runs, Progress 0), and thrown to both
        // sides where he stops (Progress 1). Before he runs (Progress -1) only its rim and rivets catch the light.
        static float KnightShoulder(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.42f;
            float dx = Cos(c.Dir), dy = Sin(c.Dir);
            if (c.Progress < 0)
            {
                // The round of the shoulder as he braces behind it, over his middle.
                float shine = 0.75f + 0.25f * Sin(t * 1500);
                for (int i = -5; i <= 5; i++)
                {
                    float at = c.Dir + i * 11;
                    Put(o, FxShape.Dot, FxRamp.Gold, Math.Abs(i) < 3 ? 2 : 1, Math.Abs(i) < 2 ? 3 : 2, Cos(at) * 12, 30 + Sin(at) * 12, shine);
                }
                for (int i = -1; i <= 1; i++) Put(o, FxShape.Dot, FxRamp.Plain, 2, 3, Cos(c.Dir + i * 42) * 8, 30 + Sin(c.Dir + i * 42) * 8, shine);
                return 0.12f;
            }
            if (c.Progress < 1)
            {
                float left = 1 - U(t, 0, 0.16f);
                for (int i = -4; i <= 4; i++)
                {
                    float across = i * 3.4f, along = 14 - across * across * 0.055f - 6 * (1 - left);
                    Put(o, FxShape.Streak, Math.Abs(i) < 2 ? FxRamp.Gold : FxRamp.Fire, Even(14 - Math.Abs(i)), Math.Abs(i) < 2 ? 2 : 1, dx * along - dy * across, dy * along + dx * across + 12, left, c.Dir);
                }
                return 0.16f;
            }
            FxLayers.Light(o, FxRamp.Gold, 60, 1 - U(t, 0, 0.2f), dx * 10, dy * 10 + 12, 3);
            if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Gold, 23, 2, dx * 14, dy * 14 + 12);
            for (int i = 0; i < 14; i++)
            {
                int side = (i & 1) == 0 ? 1 : -1;
                float u = t / (0.24f + 0.16f * Rnd(c.Seed, i, 51));
                if (u >= 1) continue;
                float way = c.Dir + side * (72 + 30 * Rnd(c.Seed, i, 52)), run = 8 + 34 * Out(u) * (0.5f + 0.5f * Rnd(c.Seed, i, 53));
                Put(o, i % 3 == 2 ? FxShape.Chunk : FxShape.Streak, i % 3 == 2 ? FxRamp.Smoke : FxRamp.Gold, i % 3 == 2 ? 4 : Even(14 - 8 * u), i % 3 == 2 ? 4 + (i & 3) : 1, dx * 12 + Cos(way) * run, dy * 12 + Sin(way) * run + 12 * (1 - u), 1 - u * u, i % 3 == 2 ? 0 : way);
            }
            return life;
        }

        // A row of stone broken off and driven along in front of a wave, bowed forward in the middle; nothing past its end.
        static void KnightDebris(in BossContext c, float head, float fade, float W, List<FxStamp> o)
        {
            float dx = Cos(c.Dir), dy = Sin(c.Dir), L = c.Size;
            int n = Math.Clamp((int)(W / 6), 4, 12);
            for (int i = 0; i < n; i++)
            {
                float across = ((i + 0.5f) / n - 0.5f) * W * 0.94f, along = Math.Min(L - 4, L * head - across * across / W * 0.8f);
                if (along < 0) continue;
                float x = dx * along - dy * across, y = dy * along + dx * across, hop = 3 + 4 * Rnd(c.Seed, i, 61);
                Put(o, FxShape.Dot, FxRamp.Smoke, 4, 0, x, y, 0.7f * fade, 0, true);
                Put(o, FxShape.Chunk, FxRamp.Steel, 4 + i % 2, i % 4, x, y + hop, fade);
                Put(o, FxShape.Dot, FxRamp.Plain, 2, 3, x + 1, y + hop + 1, fade);
            }
        }

        // The crest of a cold wave where it is now: one white line across the band, spray off the top of it.
        static void KnightCrest(in BossContext c, float head, float fade, float W, List<FxStamp> o)
        {
            float dx = Cos(c.Dir), dy = Sin(c.Dir), L = c.Size;
            int n = Math.Clamp((int)(W / 4), 5, 20);
            for (int i = 0; i < n; i++)
            {
                float across = ((i + 0.5f) / n - 0.5f) * W * 0.96f, bow = 3 * Sin(across * 16), along = Math.Clamp(L * head + bow - 4, 0, L - 3);
                float x = dx * along - dy * across, y = dy * along + dx * across;
                Put(o, FxShape.Dot, FxRamp.Cold, 5, 1, x - dx * 3, y - dy * 3, 0.7f * fade, c.Dir);
                Put(o, FxShape.Dot, FxRamp.Cold, i % 2 == 0 ? 4 : 3, 3, x, y, fade, c.Dir);
                if (i % 3 == 0) Put(o, FxShape.Ember, FxRamp.Cold, 5, 0, x + dx * 2, y + dy * 2 + 5, fade, c.Dir + 40 * Sin(across * 9));
            }
        }
    }
}
