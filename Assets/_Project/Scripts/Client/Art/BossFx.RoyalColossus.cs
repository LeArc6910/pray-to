using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The royal colossus's finishers' own light (Docs/BossRework.md 7.7): not a fire but a clock and a bell. The hours
    // light one by one round its chest until the hands meet, the bell rings out over the hall in thin rings, and the
    // face is left on the floor with its hands stopped. The noon bell is gold all through; when time is stopped (Count
    // 1) the hours go cold behind the hand. The hands lie the way the first blow does (Dir), so they never point at a
    // danger that is not there.
    static partial class BossEffects
    {
        static bool FinishersColossus(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.ColossusHours: ColossusHours(c, t, o); life = float.MaxValue; return true;
                case BossFx.ColossusToll: life = ColossusToll(c, t, o); return true;
                case BossFx.ColossusStopped: life = ColossusStopped(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // A hand of the clock from the middle: a stem, a broad part near its end and a point.
        static void ClockHand(List<FxStamp> o, FxRamp ramp, float x, float y, float way, float length, int thick, float alpha)
        {
            if (alpha <= 0.03f || length < 8) return;
            float dx = Cos(way), dy = Sin(way);
            LineB(o, ramp, x - dx * length * 0.14f, y - dy * length * 0.14f, x + dx * length * 0.6f, y + dy * length * 0.6f, Math.Max(1, thick - 1), alpha);
            LineB(o, ramp, x + dx * length * 0.42f, y + dy * length * 0.42f, x + dx * length, y + dy * length, thick, alpha);
            Put(o, FxShape.Shard, ramp, Even(6 + 3 * thick), 1, x + dx * length, y + dy * length, alpha, way);
        }

        // Round its chest (the origin): twelve hours lit one after another from the top as it winds up, two hands
        // coming together there, a toothed wheel turning a notch at a time behind them, light running in along each
        // hour that is lit. At the end the bell in the middle swings.
        static void ColossusHours(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(24, c.Size) * 0.9f, p = Math.Clamp(c.Progress, 0, 1);
            bool stops = c.Count == 1, last = p > 0.85f;
            var lit = FxRamp.Gold;
            var cold = stops ? FxRamp.Cold : FxRamp.Dust;
            Put(o, FxShape.Glow, lit, Even(R * (0.7f + 0.5f * p)), 0, 0, 0, 0.2f + 0.35f * p, 0, true);
            int from = o.Count;
            Put(o, FxShape.Edge, lit, Even(2 * R * 0.98f), 1, 0, 0, 0.35f + 0.45f * p);
            Put(o, FxShape.Edge, lit, Even(2 * R * 0.72f), 1, 0, 0, 0.2f + 0.3f * p);
            // The wheel: a notch every quarter of a second, faster at the end.
            float beat = t * (3 + 5 * p), notch = (float)Math.Floor(beat) + Out(Math.Min(1, (beat - (float)Math.Floor(beat)) * 3));
            for (int i = 0; i < 10; i++)
            {
                float a = 36 * i + 12 * notch;
                Put(o, FxShape.Streak, FxRamp.Sand, 8, 3, Cos(a) * R * 0.5f, Sin(a) * R * 0.5f, 0.5f + 0.3f * p, a);
            }
            Put(o, FxShape.Edge, FxRamp.Sand, Even(R * 0.88f), 2, 0, 0, 0.45f + 0.3f * p);
            Lower(o, from);
            float hours = 12 * Math.Min(1, p / 0.85f);
            for (int i = 0; i < 12; i++)
            {
                float a = 90 - 30 * i, own = hours - i;
                bool quarter = i % 3 == 0;
                int long_ = quarter ? 14 : 8;
                bool on = own > 0;
                Put(o, FxShape.Streak, on ? stops && own > 2 ? cold : lit : FxRamp.Smoke, long_, quarter ? 3 : 2, Cos(a) * R * 0.85f, Sin(a) * R * 0.85f, on ? 1 : 0.4f, a);
                if (!on) continue;
                if (own < 0.9f) Put(o, FxShape.Glint, lit, Odd(17 - 11 * own), 1, Cos(a) * R * 0.85f, Sin(a) * R * 0.85f, 1 - 0.5f * own);
                float u = (t * 1.3f + Rnd(c.Seed, i, 901)) % 1f, far = R * (0.78f - 0.66f * u * u);
                Put(o, FxShape.Dot, stops ? cold : lit, 2, 2, Cos(a) * far, Sin(a) * far, Math.Min(1, 4 * u) * 0.9f);
            }
            // The long hand goes round with the hours, the short one comes up behind to meet it.
            float hand = 90 - 360 * Math.Min(1, p / 0.85f), slow = 90 + 150 * (1 - Math.Min(1, p / 0.85f));
            ClockHand(o, lit, 0, 0, slow, R * 0.46f, 3, 0.9f);
            ClockHand(o, lit, 0, 0, hand, R * 0.74f, 2, 1);
            // The bell.
            float swing = last ? 5 * Sin(t * 1500) : 0;
            Put(o, FxShape.Lump, lit, Even(8 + 8 * p), (p > 0.6f ? 0 : 4) + ((int)(t * 8) & 3), swing, 0, 0.9f);
            Put(o, FxShape.Glint, lit, Odd(9 + 16 * p), p > 0.6f ? 2 : 1, swing, 0, 0.5f + 0.5f * p);
            if (last)
                for (int k = 0; k < 2; k++)
                {
                    float u = (t * 2.2f + 0.5f * k) % 1f;
                    int low = o.Count;
                    Put(o, FxShape.Edge, lit, Even(2 * R * (0.2f + 0.85f * u)), 2, 0, 0, 0.8f * (1 - u));
                    Lower(o, low);
                }
            FxLayers.Light(o, lit, R * (0.7f + 0.8f * p), 0.35f + 0.5f * p, 0, 0, p > 0.7f ? 2 : 1);
        }

        // The bell struck, from its feet out over the hall (Size). A white glint in the chest and no fire: the sound is
        // seen, three rings running out one behind another; the hours of the whole hall struck one after another as the
        // first reaches them; two hands flung out the way the blow goes; its own wheels shaken loose.
        static float ColossusToll(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f;
            float R = Math.Max(48, c.Size), heart = 0.17f * R;
            var after = c.Count == 1 ? FxRamp.Cold : FxRamp.Gold;
            if (t < 0.08f) FxLayers.Light(o, FxRamp.Gold, R * 1.2f, 1, 0, heart, 3);
            FxLayers.Light(o, FxRamp.Gold, R * 0.8f, 0.85f * U(1.1f - t, 0, 0.9f), 0, heart, 2);
            if (t < 0.24f)
            {
                float u = t / 0.24f;
                Put(o, FxShape.Glint, FxRamp.Gold, Odd(R * 0.46f * (1 - u) + 11), 2, 0, heart);
                for (int i = 0; i < 6; i++)
                {
                    float x = (i - 2.5f) * 7, tall = R * (0.36f - 0.05f * Math.Abs(i - 2.5f));
                    Put(o, FxShape.Streak, FxRamp.Gold, Even(tall * (1 - 0.6f * u)), i is 2 or 3 ? 3 : 2, x, heart + tall * (0.3f + 0.8f * Out(u)), 1 - u, 90);
                }
            }
            // The bell white for a moment, and the whole face lit from it: a ray to every hour.
            Put(o, FxShape.Glow, FxRamp.Gold, Even(R * (0.7f + 0.7f * Out(U(t, 0, 0.25f)))), 0, 0, heart * (1 - U(t, 0, 0.3f)), 0.8f * (1 - U(t, 0.15f, 0.8f)), 0, true);
            if (t < 0.2f) Put(o, FxShape.Lump, FxRamp.Gold, Even(R * 0.26f * (1 - 0.6f * t / 0.2f)), (int)(t * 20) & 3, 0, heart);
            int from = o.Count;
            if (t < 0.42f)
                for (int i = 0; i < 12; i++)
                {
                    float a = 90 - 30 * i, u = U(t, 0.02f, 0.42f), near = R * (0.12f + 0.6f * u), far = R * (0.2f + 0.66f * Out(u));
                    LineB(o, FxRamp.Gold, Cos(a) * near, Sin(a) * near, Cos(a) * far, Sin(a) * far, i % 3 == 0 ? 3 : 2, 0.9f * (1 - u * u));
                }
            // The sound: the first whole and double, the second thinner, the third only where the hours stand.
            for (int ring = 0; ring < 3; ring++)
            {
                float u = (t - 0.2f * ring) / 0.75f;
                if (u < 0 || u >= 1) continue;
                float far = R * (0.1f + 0.92f * Out(u)), fade = (0.95f - 0.2f * ring) * (1 - u * u);
                if (ring == 2)
                {
                    for (int i = 0; i < 24; i++) Put(o, FxShape.Streak, after, 10, 1, Cos(15 * i) * far, Sin(15 * i) * far, fade, 15 * i + 90);
                    continue;
                }
                Front(o, FxRamp.Gold, far, 3 - ring, fade, 24);
                if (ring == 0) Front(o, FxRamp.Sand, far * 0.93f, 3, 0.6f * fade, 24);
            }
            // The hours, clockwise from the top.
            for (int i = 0; i < 12; i++)
            {
                float own = t - 0.16f - 0.035f * i, a = 90 - 30 * i;
                if (own < 0) continue;
                bool quarter = i % 3 == 0;
                float x = Cos(a) * R * 0.88f, y = Sin(a) * R * 0.88f, fade = 1 - U(own, 0.45f, 0.95f);
                if (fade <= 0) continue;
                Put(o, FxShape.Streak, own < 0.2f ? FxRamp.Gold : after, quarter ? 30 : 18, quarter ? 3 : 2, x, y, fade, a);
                if (quarter) Put(o, FxShape.Streak, own < 0.2f ? FxRamp.Gold : after, 14, 2, x, y, fade, a + 90);
                if (own < 0.22f) Put(o, FxShape.Glint, FxRamp.Gold, Odd((quarter ? 29 : 19) * (1 - own / 0.3f)), 1, x, y);
            }
            Lower(o, from);
            // The hands: out along the blow and back over it, gone before the next one.
            float run = Out(U(t, 0.02f, 0.14f)), gone = 1 - U(t, 0.22f, 0.5f);
            ClockHand(o, FxRamp.Gold, 0, 0, c.Dir, R * 0.86f * run, 3, gone);
            ClockHand(o, FxRamp.Gold, 0, 0, c.Dir + 180, R * 0.55f * run, 3, gone);
            // Its wheels: small toothed rounds spinning off, bouncing once.
            for (int i = 0; i < 8; i++)
            {
                float u = (t - 0.03f - 0.02f * Rnd(c.Seed, i, 911)) / (0.8f + 0.35f * Rnd(c.Seed, i, 912));
                if (u < 0 || u >= 1) continue;
                float a = 45 * i + 24 * Rnd(c.Seed, i, 913), far = R * (0.16f + 0.34f * Rnd(c.Seed, i, 914)) * Out(u);
                float hop = Math.Abs(Sin(270 * u)) * (1 - u) * 34, x = Cos(a) * far, y = heart * (1 - u) + Sin(a) * far * 0.8f + hop;
                int wide = i % 3 == 0 ? 14 : 10;
                Put(o, FxShape.Edge, i % 2 == 0 ? FxRamp.Gold : FxRamp.Sand, wide, 2, x, y, 1 - u * u);
                for (int k = 0; k < 2; k++) Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Gold : FxRamp.Sand, wide + 4, 1, x, y, 1 - u * u, 90 * k + 500 * u + 30 * i);
            }
            return life;
        }

        // The face left on the floor round its feet (Size): the hours glowing down to nothing, the hands stopped where
        // they struck, gold dust hanging in the air that has stopped with them, and the bell twice more, far off.
        static float ColossusStopped(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4.6f;
            float R = Math.Max(24, c.Size), fade = 1 - U(t, 2.6f, life), start = Math.Min(1, t / 0.3f);
            var cool = c.Count == 1 || t > 1.8f ? FxRamp.Cold : FxRamp.Gold;
            FxLayers.Light(o, cool, R * 0.9f, 0.45f * fade * start, 0, 0, 1);
            int from = o.Count;
            Put(o, FxShape.Edge, cool, Even(Math.Min(158, 2 * R * 0.8f)), 1, 0, 0, 0.6f * fade * start);
            for (int i = 0; i < 12; i++)
            {
                float a = 90 - 30 * i, own = Math.Clamp(fade * 1.3f - 0.025f * i, 0, 1) * start;
                Put(o, FxShape.Crack, t < 1.2f + 0.05f * i ? FxRamp.Gold : cool, SkillFxArt.Step4(i % 3 == 0 ? R * 0.34f : R * 0.2f), SkillFxArt.SplitFrame(i, t < 0.6f ? 0 : t < 1.6f ? 1 : 2),
                    Cos(a) * R * 0.8f, Sin(a) * R * 0.8f, own, a, true);
            }
            ClockHand(o, cool, 0, 0, c.Dir, R * 0.7f, 2, 0.75f * fade * start);
            ClockHand(o, cool, 0, 0, c.Dir + 180, R * 0.42f, 2, 0.75f * fade * start);
            for (int k = 0; k < 2; k++)
            {
                float u = (t - 0.5f - 1.1f * k) / 0.9f;
                if (u >= 0 && u < 1) Front(o, cool, R * (0.3f + 1.1f * Out(u)), 1, (0.5f - 0.2f * k) * (1 - u), 20);
            }
            Lower(o, from);
            // Dust that hangs, and only falls once the hands have cooled.
            for (int i = 0; i < 22; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 921);
                float far = R * 1.15f * (float)Math.Sqrt(sr), fall = U(t, 1.9f, life), wink = 0.55f + 0.45f * Sin(t * 260 + i * 77);
                Put(o, i % 4 == 0 ? FxShape.Glint : FxShape.Dot, i % 3 == 0 ? cool : FxRamp.Gold, i % 4 == 0 ? 5 : 1 + (i & 1), i % 4 == 0 ? 0 : 2,
                    Cos(sa * 360) * far, Sin(sa * 360) * far * 0.9f + 12 + 14 * sr - 22 * fall * fall, start * wink * fade);
            }
            return life;
        }
    }
}
