using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the shrine samurai's alone on her beats (Docs/BossRemake.md 4.4): the blade going through and leaving its
    // line hanging, and the same line coming apart once the blade is home.
    static partial class BossEffects
    {
        // Along a line through the origin: Size its length, Dir its way. A white blade of light gone as soon as it is
        // seen, closing to the thread that hangs there after.
        static float SamuraiHang(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            float L = Math.Max(32, c.Size), dx = Cos(c.Dir), dy = Sin(c.Dir);
            if (t < 0.08f) FxLayers.Light(o, FxRamp.Steel, Math.Min(140, L * 0.5f), 0.7f, 0, 0, 3);
            float open = Out(U(t, 0, 0.05f));
            if (t < 0.24f) Put(o, FxShape.Cut, FxRamp.Steel, Even(L * (0.4f + 0.6f * open)), t < 0.07f ? 3 : t < 0.14f ? 2 : 5, 0, 0, t < 0.14f ? 1 : 0.8f, c.Dir);
            // Petals in the way of it, each cut in two: the halves slip apart along either side of the line.
            for (int i = 0; i < 10; i++)
            {
                float along = L * 0.46f * (2 * SkillFx.Frac(i * 0.618034f + 0.13f * (c.Seed & 7)) - 1), own = t - 0.02f - 0.05f * Rnd(c.Seed, i, 951);
                if (own < 0) continue;
                float u = own / 0.42f;
                if (u >= 1) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    float off = side * (2 + 9 * Out(u)), slide = side * 5 * u;
                    Put(o, FxShape.Petal, i % 4 == 0 ? FxRamp.Steel : FxRamp.Blossom, 3 + (i & 1), (int)(u * 6 + i) & 3, dx * (along + slide) - dy * off, dy * (along + slide) + dx * off - 5 * u * u, Math.Min(1, 2.5f * (1 - u)), c.Dir);
                }
            }
            return life;
        }

        // Along a line through the origin: Size its length, Width how wide it bursts, Dir its way. The air comes apart in
        // two edges that part as far as the mark was wide, dark between them, and the blossom held in it is let go.
        static float SamuraiOpen(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f, part = 0.2f;
            float L = Math.Max(32, c.Size), W = Math.Clamp(c.Width, 16, 90), dx = Cos(c.Dir), dy = Sin(c.Dir), nx = -dy, ny = dx;
            if (t < 0.3f) FxLayers.Light(o, FxRamp.Crystal, Math.Min(150, L * 0.5f), 0.9f * (1 - t / 0.3f), 0, 0, 2);
            // The first white of it, full width, for two frames.
            if (t < 0.07f) Put(o, FxShape.Cut, FxRamp.Steel, Even(L), 3, 0, 0, 1, c.Dir);
            float gap = W * 0.5f * Out(U(t, 0.02f, part)), fade = 1 - U(t, 0.22f, 0.5f);
            if (fade > 0)
                for (int side = -1; side <= 1; side += 2)
                {
                    Put(o, FxShape.Cut, FxRamp.Steel, Even(L * (1 - 0.1f * U(t, part, 0.5f))), t < 0.16f ? 2 : t < 0.3f ? 5 : 9, nx * side * gap, ny * side * gap, fade, c.Dir);
                    Put(o, FxShape.Cut, FxRamp.Blossom, Even(L * 0.86f), t < 0.2f ? 1 : 9, nx * side * gap * 0.55f, ny * side * gap * 0.55f, 0.8f * fade, c.Dir);
                }
            // Short cuts across it, one after another from end to end: the thousand small ones inside the one.
            int n = Math.Clamp((int)(L / 26), 4, 12);
            for (int i = 0; i < n; i++)
            {
                float own = t - 0.03f - 0.12f * i / n;
                if (own < 0 || own > 0.2f) continue;
                float along = L * ((i + 0.5f) / n - 0.5f), lean = (i & 1) == 0 ? 58 : 122;
                Put(o, FxShape.Cut, i % 3 == 0 ? FxRamp.Blossom : FxRamp.Steel, Even(W * 0.95f), own < 0.07f ? 2 : own < 0.13f ? 5 : 9, dx * along, dy * along, 1 - own / 0.24f, c.Dir + lean);
            }
            // The blossom: thrown out to both sides, then blown down and along.
            for (int i = 0; i < 26; i++)
            {
                float own = t - 0.05f - 0.06f * Rnd(c.Seed, i, 961), u = own / (0.5f + 0.24f * Rnd(c.Seed, i, 962));
                if (own < 0 || u >= 1) continue;
                float along = L * 0.48f * (2 * SkillFx.Frac(i * 0.618034f + 0.11f * (c.Seed & 7)) - 1), side = (i & 1) == 0 ? 1 : -1;
                float off = side * W * (0.2f + (0.45f + 0.35f * Rnd(c.Seed, i, 963)) * Out(u));
                Put(o, FxShape.Petal, i % 5 == 0 ? FxRamp.Steel : FxRamp.Blossom, 3 + i % 3, (int)(own * 14 + i) & 3, dx * (along + 9 * u) + nx * off - 4 * u, dy * (along + 9 * u) + ny * off - 12 * u * u, Math.Min(1, 2.4f * (1 - u)), 0);
            }
            return life;
        }

        static bool SamuraiCuts(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SamuraiHang: life = SamuraiHang(c, t, o); return true;
                case BossFx.SamuraiOpen: life = SamuraiOpen(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
