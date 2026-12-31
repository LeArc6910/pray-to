using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the shrine samurai's alone on her beats (Docs/BossRemake.md 4.4, Docs/BossPersonality.md): the blade going
    // through and leaving its line hanging, the same line coming apart once the blade is home, and its blossom blown on.
    static partial class BossEffects
    {
        // Which of her attacks an effect is of (BossContext.Count: its place here, from 1; 0 for none), so that no two of them
        // leave the same thing behind.
        public static readonly string[] SamuraiBlades = { "iai", "issen", "juji", "sanren", "getsuei", "kaiten", "noto", "sakura", "shunpo", "ougi", "renka", "zanzetsu" };

        static string BladeOf(in BossContext c) => c.Count > 0 && c.Count <= SamuraiBlades.Length ? SamuraiBlades[c.Count - 1] : "";

        // A place on a cut, along from its middle and off to its side, and which way it runs there. Inner is the radius of
        // a crescent about the origin (Dir its crown), 0 for a straight one through it.
        static (float X, float Y, float Way) OnCut(in BossContext c, float along, float off)
        {
            if (c.Inner <= 0) return (Cos(c.Dir) * along - Sin(c.Dir) * off, Sin(c.Dir) * along + Cos(c.Dir) * off, c.Dir);
            float a = c.Dir + along / c.Inner * 180 / (float)Math.PI, r = c.Inner - off;
            return (Cos(a) * r, Sin(a) * r, a + 90);
        }

        // The whole of it as one blade of light, or as a chain of them round a crescent.
        static void CutLine(in BossContext c, List<FxStamp> o, FxRamp ramp, float length, int frame, float off, float alpha)
        {
            int n = c.Inner <= 0 ? 1 : Math.Max(5, Math.Min(12, (int)(length / 26)));
            for (int i = 0; i < n; i++)
            {
                var (x, y, way) = OnCut(c, length * ((i + 0.5f) / n - 0.5f), off);
                Put(o, FxShape.Cut, ramp, Even(n == 1 ? length : length / n * 1.7f), frame, x, y, alpha, way);
            }
        }

        // Along a line through the origin (OnCut): Size its length, Dir its way. A white blade of light gone as soon as it is
        // seen, closing to the thread that hangs there after.
        static float SamuraiHang(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            float L = Math.Max(32, c.Size);
            var heart = OnCut(c, 0, 0);
            if (t < 0.08f) FxLayers.Light(o, c.Ramp, Math.Min(140, L * 0.5f), 0.7f, heart.X, heart.Y, 3);
            float open = Out(U(t, 0, 0.05f));
            if (t < 0.24f) CutLine(c, o, c.Ramp, L * (0.4f + 0.6f * open), t < 0.07f ? 3 : t < 0.14f ? 2 : 5, 0, t < 0.14f ? 1 : 0.8f);
            // Petals in the way of it, each cut in two: the halves slip apart along either side of the line. Most where the attack
            // is made of blossom, few where another blade is to follow over the same floor.
            string blade = BladeOf(c);
            int petals = blade is "sakura" or "juji" ? 10 : blade is "sanren" or "zanzetsu" or "renka" ? 4 : 7;
            for (int i = 0; i < petals; i++)
            {
                float at = 2 * SkillFx.Frac(i * 0.618034f + 0.13f * (c.Seed & 7)) - 1;
                // The three draws burst from the scabbard outward, the nearest first.
                if (blade == "sanren") at = -1 + 0.4f * i;
                float along = L * 0.46f * at, own = t - 0.02f - (blade == "sanren" ? 0.05f * i : 0.05f * Rnd(c.Seed, i, 951));
                if (own < 0) continue;
                float u = own / 0.42f;
                if (u >= 1) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    float off = side * (2 + 9 * Out(u)), slide = side * 5 * u;
                    var (x, y, way) = OnCut(c, along + slide, off);
                    Put(o, FxShape.Petal, i % 4 == 0 ? FxRamp.Steel : FxRamp.Blossom, 3 + (i & 1), (int)(u * 6 + i) & 3, x, y - 5 * u * u, Math.Min(1, 2.5f * (1 - u)), way);
                }
            }
            return life;
        }

        // Along a line through the origin (OnCut): Size its length, Width how wide it bursts, Dir its way. The air comes apart in
        // two edges that part as far as the mark was wide, dark between them, and the blossom held in it is let go.
        static float SamuraiOpen(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f, part = 0.2f;
            float L = Math.Max(32, c.Size), W = Math.Clamp(c.Width, 16, 90);
            var heart = OnCut(c, 0, 0);
            if (t < 0.3f) FxLayers.Light(o, FxRamp.Crystal, Math.Min(150, L * 0.5f), 0.9f * (1 - t / 0.3f), heart.X, heart.Y, 2);
            // The first white of it, full width, for two frames.
            if (t < 0.07f) CutLine(c, o, FxRamp.Steel, L, 3, 0, 1);
            string blade = BladeOf(c);
            float gap = W * 0.5f * Out(U(t, 0.02f, part)), fade = 1 - U(t, 0.22f, blade is "zanzetsu" or "getsuei" or "ougi" ? 0.36f : 0.5f);
            // The arms of the cross are drawn in from outside; the moon's keeps the edge in front only.
            float whole = 1 - (blade == "juji" ? 0.7f : 0.1f) * U(t, part, 0.5f);
            if (fade > 0)
                for (int side = -1; side <= 1; side += 2)
                {
                    bool front = blade != "getsuei" || side < 0;
                    if (front) CutLine(c, o, FxRamp.Steel, L * whole, t < 0.16f ? 2 : t < 0.3f ? 5 : 9, side * gap, fade);
                    if (blade is "sakura" or "juji" or "noto" or "") CutLine(c, o, FxRamp.Blossom, L * 0.86f * whole, t < 0.2f ? 1 : 9, side * gap * 0.55f, 0.6f * fade);
                }
            SamuraiNicks(c, blade, t, L, W, o);
            // The blossom: thrown out to both sides, then blown down and along.
            int petals = blade is "sakura" or "" ? 26 : blade is "noto" or "juji" ? 18 : blade is "zanzetsu" or "getsuei" ? 9 : 13;
            for (int i = 0; i < petals; i++)
            {
                float own = t - 0.05f - 0.06f * Rnd(c.Seed, i, 961), u = own / (0.5f + 0.24f * Rnd(c.Seed, i, 962));
                if (own < 0 || u >= 1) continue;
                float along = L * 0.48f * (2 * SkillFx.Frac(i * 0.618034f + 0.11f * (c.Seed & 7)) - 1), side = (i & 1) == 0 ? 1 : -1;
                // Of a flash step it is gathered where she set off and strung out toward where she comes to.
                if (blade == "shunpo") along = L * (0.98f * (i / (float)petals) * (i / (float)petals) - 0.48f);
                float off = side * W * (0.2f + (0.45f + 0.35f * Rnd(c.Seed, i, 963)) * Out(u));
                var (x, y, _) = OnCut(c, along + 9 * u, off);
                Put(o, FxShape.Petal, i % 5 == 0 ? FxRamp.Steel : FxRamp.Blossom, 3 + i % 3, (int)(own * 14 + i) & 3, x - 4 * u, y - 12 * u * u, Math.Min(1, 2.4f * (1 - u)), 0);
            }
            return life;
        }

        // The small cuts in the one (own: since it was cut, lean: from the line's way), where and how many each attack has them:
        // where the draw leaves the band, three out from the corner of the three, short at both ends of the ougi's, dwindling and
        // bending one way for the waning moon. None where blossom or moonlight is to be seen.
        static void SamuraiNicks(in BossContext c, string blade, float t, float L, float W, List<FxStamp> o)
        {
            if (blade is "issen" or "sakura" or "getsuei" or "shunpo") return;
            int n = blade is "iai" or "zanzetsu" ? 5 : blade == "ougi" ? 6 : blade is "juji" or "noto" or "sanren" or "kaiten" ? 3 : Math.Clamp((int)(L / 26), 4, 12);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, own = t - 0.03f - 0.12f * i / n;
                if (own < 0 || own > 0.2f) continue;
                float place = blade switch
                {
                    "iai" => 0.3f + 0.19f * u,
                    "juji" => 0.3f * (u - 0.5f),
                    "noto" => i == 1 ? 0.44f : i == 0 ? -0.44f : 0.36f,
                    "sanren" => -0.42f + 0.3f * u,
                    "kaiten" => 0.4f * u,
                    "ougi" => (i & 1) == 0 ? 0.47f - 0.05f * i : -0.47f + 0.05f * (i - 1),
                    _ => u - 0.5f,
                };
                float lean = blade switch { "iai" => 35 + 10 * i, "zanzetsu" => 78 - 13 * i, "ougi" => (i & 1) == 0 ? 25 : 155, _ => (i & 1) == 0 ? 58 : 122 };
                float size = blade switch { "zanzetsu" => 0.85f - 0.55f * u, "ougi" or "kaiten" => 0.55f, "iai" => 0.75f, _ => 0.8f };
                var (x, y, way) = OnCut(c, L * place, 0);
                Put(o, FxShape.Cut, i % 3 == 0 ? FxRamp.Blossom : FxRamp.Steel, Even(W * size), own < 0.07f ? 2 : own < 0.13f ? 5 : 9, x, y, (blade == "zanzetsu" ? 0.7f : 0.9f) * (1 - own / 0.24f), way + lean);
            }
        }

        // A strip through the origin (Size long, Width wide, Dir its way) swept by blossom, Inner being which way the wind
        // blows: streaks of air first, then sheets of petals tumbling over it from its upwind side, and a few left behind.
        static float SamuraiGust(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float L = Math.Max(24, c.Size), W = Math.Max(16, c.Width), wx = Cos(c.Inner), wy = Sin(c.Inner);
            if (t < 0.18f) FxLayers.Light(o, FxRamp.Blossom, Math.Min(150, L * 0.5f), 0.55f * (1 - t / 0.18f), 0, 0, 2);
            int streaks = Math.Clamp((int)(L / 50), 3, 8);
            for (int i = 0; i < streaks; i++)
            {
                float own = t - 0.1f * Rnd(c.Seed, i, 971), u = own / 0.26f;
                if (own < 0 || u >= 1) continue;
                float along = L * ((i + 0.5f) / streaks - 0.5f), go = W * (u - 0.5f);
                Put(o, FxShape.Cut, i % 3 == 0 ? FxRamp.Steel : FxRamp.Blossom, Even(W * (0.9f + 0.5f * Rnd(c.Seed, i, 972))), u < 0.4f ? 2 : u < 0.7f ? 5 : 9,
                    Cos(c.Dir) * along + wx * go, Sin(c.Dir) * along + wy * go, 0.85f * (1 - u * u), c.Inner);
            }
            int petals = Math.Clamp((int)(L / 13), 10, 30);
            for (int i = 0; i < petals; i++)
            {
                float own = t - 0.16f * Rnd(c.Seed, i, 973), u = own / (0.42f + 0.2f * Rnd(c.Seed, i, 974));
                if (own < 0 || u >= 1) continue;
                float along = L * (SkillFx.Frac(i * 0.618034f + 0.17f * (c.Seed & 7)) - 0.5f), go = W * (1.5f * Out(u) - 0.8f);
                float sway = 4 * (float)Math.Sin(u * 7 + i);
                Put(o, FxShape.Petal, i % 6 == 0 ? FxRamp.Steel : FxRamp.Blossom, 3 + i % 3, (int)(own * 16 + i) & 3,
                    Cos(c.Dir) * along + wx * go - wy * sway, Sin(c.Dir) * along + wy * go + wx * sway - 3 * u, Math.Min(1, 2.6f * (1 - u)), 0);
            }
            return life;
        }

        static bool SamuraiCuts(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SamuraiHang: life = SamuraiHang(c, t, o); return true;
                case BossFx.SamuraiOpen: life = SamuraiOpen(c, t, o); return true;
                case BossFx.SamuraiGust: life = SamuraiGust(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
