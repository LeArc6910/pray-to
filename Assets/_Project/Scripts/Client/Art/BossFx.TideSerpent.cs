using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The tide serpent's water on its beats (Docs/BossRemake.md 4). All of it moves one way at a time, the way the tide
    // goes: a front that runs in or drains out, a bed that heaves up, bubbles that burst, and jaws under the lake.
    static partial class BossEffects
    {
        static bool SerpentTides(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SerpentSwell: life = SerpentSwell(c, t, o); return true;
                case BossFx.SerpentHeave: life = SerpentHeave(c, t, o); return true;
                case BossFx.SerpentBubble: life = SerpentBubble(c, t, o); return true;
                case BossFx.SerpentMaw: life = SerpentMaw(c, t, o); return true;
                default: return SerpentWaters(fx, c, t, o, out life);
            }
        }

        // A front of water over the shape. Of a band it goes across (Inner 1: towards the right of the way it lies, -1:
        // the left) or down its length (Inner 0); of a cone, out from its tip. Big: the water leaves, the front going
        // back the way it came and the bed left dripping behind it.
        static float SerpentSwell(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.34f, life = 0.95f;
            bool cone = c.Form == HazardForm.Cone, across = c.Inner != 0;
            float u = Math.Min(1, t / run), p = c.Big ? 1 - u : u, fade = t < run ? 1 : Math.Max(0, 1 - (t - run) / 0.22f);
            float dx = Cos(c.Dir), dy = Sin(c.Dir), side = c.Inner < 0 ? 1 : -1;
            float dir = c.Dir, size = c.Size, width = c.Width;
            // The way the water goes, and how long its front is.
            float way = cone ? c.Dir : across ? c.Dir + 90 * side : c.Dir;
            float front = cone ? size * Math.Min(2.4f, width * 0.01745f) : across ? size : width;
            (float X, float Y) At(float far, float off)
            {
                if (cone)
                {
                    float a = dir + (off - 0.5f) * width * 0.96f, r = size * (0.06f + 0.94f * far);
                    return (Cos(a) * r, Sin(a) * r);
                }
                float along = across ? off * size : far * size, sideways = across ? side * (far - 0.5f) * width : (off - 0.5f) * width;
                return (dx * along - dy * sideways, dy * along + dx * sideways);
            }
            int rows = Math.Clamp((int)(front / 26), 4, 18);
            if (fade > 0)
            {
                float wx = Cos(way), wy = Sin(way);
                for (int i = 0; i < rows; i++)
                {
                    // The crest itself is a picture of its own (SerpentArt.Crest); this is the spray torn off it.
                    float off = (i + 0.5f) / rows, lead = 4 * Sin(i * 131 + t * 500);
                    var (x, y) = At(p, off);
                    float step = (c.Big ? -1 : 1) * lead, rise = 5 + 4 * Sin(i * 77 + t * 700);
                    float reach = cone ? 0.35f + 0.65f * p : 1;
                    // Low, and gone soon: who stands behind the front is seen again at once.
                    if ((i & 1) == 0) Water(o, 13 * reach, c.Big ? 3 : 2, t, i, x - wx * 7, y - wy * 7, 0.7f * fade * fade, true);
                    Put(o, FxShape.Lump, FxRamp.Mist, Even((i % 3 == 0 ? 7 : 4) * reach), ((int)(t * 14) + i) & 3, x + wx * step, y + wy * step + rise, fade);
                }
                for (int i = 0; i < 3; i++)
                {
                    var (x, y) = At(p, (i + 0.5f) / 3);
                    FxLayers.Light(o, FxRamp.Cold, Math.Min(150, front * 0.55f), 0.55f * fade, x, y);
                }
            }
            // Foam left lying where it has been: lines of it coming in, spots running dry going out.
            for (int i = 0; i < 14; i++)
            {
                var (far, off) = SurgeSpot(c.Seed, i, 14, 911);
                float passed = c.Big ? (1 - far) * run : far * run, q = (t - passed) / 0.55f;
                if (q < 0 || q >= 1) continue;
                var (x, y) = At(far, off);
                // Big right behind the crest, drops and thin lines further back.
                if (q < 0.25f) Water(o, (c.Big ? 5 : 8) + 3 * (i & 1), c.Big ? 3 : 1, t, i, x, y, 0.8f, true);
                else if ((i & 1) == 0) Put(o, FxShape.Dot, FxRamp.Mist, 2, 1, x, y, 0.8f * (1 - q), 0, true);
                else Put(o, FxShape.Streak, FxRamp.Mist, 10, 1, x, y, 0.55f * (1 - q), way + (c.Big ? 180 : 0), true);
            }
            // Spray thrown ahead of it.
            for (int i = 0; i < 10; i++)
            {
                float born = run * (0.15f + 0.85f * Rnd(c.Seed, i, 915)), q = (t - born) / 0.42f;
                if (q < 0 || q >= 1) continue;
                var (x, y) = At(c.Big ? 1 - born / run : born / run, (i + 0.5f) / 10);
                float go = (c.Big ? -1 : 1) * 22 * Out(q);
                Put(o, FxShape.Ember, FxRamp.Mist, 3 + (i & 1), 0, x + Cos(way) * go, y + Sin(way) * go + 44 * q * (1 - q), 1 - q * q, way + (c.Big ? 180 : 0));
            }
            return life;
        }

        // The band heaved up in columns, one after another down its length: in a line where it is narrow (the brim),
        // over all of it where it is broad.
        static float SerpentHeave(in BossContext c, float t, List<FxStamp> o)
        {
            const float each = 0.6f, run = 0.16f;
            bool line = c.Width < 170;
            int n = line ? 13 : 12;
            float dx = Cos(c.Dir), dy = Sin(c.Dir), high = line ? 58 : 46;
            for (int i = 0; i < n; i++)
            {
                var (far, off) = SurgeSpot(c.Seed, i, n, 921);
                float sideways = (line ? 0.24f * ((i & 1) * 2 - 1) : off - 0.5f) * c.Width * 0.9f, along = far * c.Size;
                float x = dx * along - dy * sideways, y = dy * along + dx * sideways, q = (t - run * far) / each;
                if (q < 0 || q >= 1) continue;
                float up = high * (0.75f + 0.5f * Rnd(c.Seed, i, 923)) * (q < 0.22f ? Out(q / 0.22f) : 1 - Math.Max(0, q - 0.4f) / 0.6f);
                Put(o, FxShape.Edge, FxRamp.Mist, SkillFxArt.Even(12 + 34 * Out(q)), 1, x, y, 0.8f * (1 - q), 0, true);
                Water(o, 17, 2, t, i, x, y + up * 0.12f, 1 - q * q);
                Water(o, 13, 1, t, i + 1, x + 1.5f * Sin(t * 900 + i * 70), y + up * 0.5f, 1 - q * q);
                Put(o, FxShape.Lump, FxRamp.Mist, Even(12 - 4 * q), ((int)(t * 14) + i) & 3, x, y + up, 1 - q * q);
                if (q > 0.25f)
                {
                    float fall = (q - 0.25f) / 0.75f, to = (i & 1) == 0 ? 1 : -1;
                    Put(o, FxShape.Ember, FxRamp.Cold, 3, 0, x + to * 15 * Out(fall), y + up + 10 * fall * (1 - fall) - 8 * fall, 1 - fall, -90);
                }
            }
            if (t < 0.4f)
                for (int i = 0; i < 3; i++) FxLayers.Light(o, FxRamp.Cold, 120, 0.6f * (1 - t / 0.4f), dx * c.Size * (i + 0.5f) / 3, dy * c.Size * (i + 0.5f) / 3);
            return each + run;
        }

        // A bubble the size of the circle: a thin skin with a glint on it, strained past its rim, then gone in drops.
        static float SerpentBubble(in BossContext c, float t, List<FxStamp> o)
        {
            const float strain = 0.07f, life = 0.6f;
            float R = c.Size, seen = 0.75f;
            if (t < strain)
            {
                float swell = R * (0.92f + 0.14f * t / strain);
                Put(o, FxShape.Edge, FxRamp.Mist, SkillFxArt.Even(2 * swell), 2, 0, 0, 1);
                Put(o, FxShape.Edge, FxRamp.Cold, SkillFxArt.Even(2 * swell - 8), 1, 0, 0, 0.7f);
                Put(o, FxShape.Lump, FxRamp.Mist, Even(R * 0.3f), 1, -R * 0.42f, R * 0.45f, 0.95f);
                Put(o, FxShape.Glint, FxRamp.Mist, Odd(R * 0.5f), 1, -R * 0.42f, R * 0.45f, 1);
                FxLayers.Light(o, FxRamp.Cold, R * 2.4f, 0.8f);
                return life;
            }
            float u = (t - strain) / (life - strain), torn = 360 * Rnd(c.Seed, 1, 930);
            // The skin torn from one side: the rest of it is still there a moment, and goes the way the tear runs.
            for (int i = 0; i < 16; i++)
            {
                float a = torn + ((i & 1) * 2 - 1) * 22.5f * ((i >> 1) + 0.5f), late = (i >> 1) * 0.032f, q = (t - strain - late) / 0.2f;
                if (q >= 1) continue;
                float out_ = q < 0 ? 1.02f : 1.02f + 0.3f * Out(q);
                Put(o, FxShape.Streak, FxRamp.Mist, Even(R * 0.36f * (q < 0 ? 1 : 1 - 0.5f * q)), q < 0.3f ? 2 : 1, Cos(a) * R * out_, Sin(a) * R * out_, q < 0 ? 0.95f : 1 - q, a + ((i & 1) == 0 ? -90 : 90));
            }
            int drops = Math.Clamp((int)(R / 4), 8, 14);
            for (int i = 0; i < drops; i++)
            {
                // Drops straight out from the middle, those by the tear first.
                float a = (i + 0.4f * Rnd(c.Seed, i, 931)) * 360f / drops, away = (float)Math.Abs(Math.IEEERemainder(a - torn, 360)) / 180, q = (u - 0.4f * away) / (1 - 0.4f * away);
                if (q < 0) continue;
                float far = R * (0.95f + (0.3f + 0.45f * Rnd(c.Seed, i, 933)) * Out(q));
                Put(o, FxShape.Ember, (i & 1) == 0 ? FxRamp.Cold : FxRamp.Mist, 3 + (i % 3), 0, Cos(a) * far, Sin(a) * far, 1 - q * q, a);
            }
            // Small ones let go out of it.
            for (int i = 0; i < 6; i++)
            {
                float q = u * (0.8f + 0.4f * Rnd(c.Seed, i, 935));
                if (q >= 1) continue;
                float bx = (Rnd(c.Seed, i, 937) - 0.5f) * 1.5f * R + 3 * Sin(t * 600 + i * 90), by = (Rnd(c.Seed, i, 939) - 0.5f) * 1.2f * R + 30 * q;
                Put(o, FxShape.Edge, FxRamp.Mist, 6 + 2 * (i & 1), 1, bx, by, seen * (1 - q));
            }
            Put(o, FxShape.Puddle, FxRamp.Cold, SkillFxArt.Even(R * 0.9f), c.Seed & 3, 0, 0, 0.35f * (1 - u), 0, true);
            if (u < 0.4f) FxLayers.Light(o, FxRamp.Cold, R * 2.2f, 0.7f * (1 - u / 0.4f));
            return life;
        }

        // Jaws as wide as the circle come up under it and close: teeth in from the rim to the middle, the throat dark
        // below, and the water they shut on thrown up.
        static float SerpentMaw(in BossContext c, float t, List<FxStamp> o)
        {
            const float shut = 0.2f, life = 1.05f;
            const int teeth = 22;
            float R = c.Size, close = U(t, 0, shut), bite = close * close, left = U(life - t, 0, 0.35f);
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 1.7f), 4 + (c.Seed & 3), 0, 0, 0.75f * left, 0, true);
            Put(o, FxShape.Broken, FxRamp.Cold, SkillFxArt.Even(2 * R * (1 - 0.35f * bite)), SkillFxArt.BrokenFrame(3, 7, (int)(t * 10)), 0, 0, 0.9f * left, 0, true);
            for (int i = 0; i < teeth; i++)
            {
                // Two rows of them, the outer longer.
                bool inner = (i & 1) == 1;
                float a = i * 360f / teeth, long_ = inner ? 30 : 44, from = R * (inner ? 0.78f : 1), to = R * (inner ? 0.22f : 0.42f);
                float far = from + (to - from) * bite;
                Put(o, FxShape.Shard, FxRamp.Mist, Even(long_), 1, Cos(a) * far, Sin(a) * far * 0.94f, left, a + 180);
                if (!inner) Water(o, 14, 2, t, i, Cos(a) * (far + 20), Sin(a) * (far + 20) * 0.94f, 0.9f * left, true);
            }
            if (t >= shut)
            {
                float q = (t - shut) / (life - shut), up = 92 * (q < 0.2f ? Out(q / 0.2f) : 1 - (q - 0.2f) / 0.8f);
                for (int i = 0; i < 6; i++) Water(o, 26 - 3 * i, i == 5 ? 0 : 1 + (i & 1), t, i, 2 * Sin(t * 800 + i * 60), up * i / 5f, 1 - q * q);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 22.5f + 11, go = R * (0.35f + 0.75f * Rnd(c.Seed, i, 941)) * Out(q);
                    Put(o, FxShape.Ember, (i & 1) == 0 ? FxRamp.Mist : FxRamp.Cold, 4, 0, Cos(a) * go, Sin(a) * go + 70 * q * (1 - q), 1 - q * q, a);
                }
                if (q < 0.4f) FxLayers.Light(o, FxRamp.Cold, R * 1.8f, 0.9f * (1 - q / 0.4f), 0, 10, q < 0.1f ? 3 : 1);
            }
            return life;
        }
    }
}
