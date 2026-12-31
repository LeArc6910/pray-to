using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What the mad general's ghosts do to the floor they stand on (Docs/BossRemake.md 4), all of it in the soul green
    // and pale steel of the dead, never the red of a warning: a rank's spears driven the way it faces, its archers'
    // arrows left standing, boots stamped on a square, two walls of shields shut on each other and a ring of lances
    // meeting. And what his beats are made of (SurgeMotif.Pike): pikes that rise leaning the way the company marches.
    static partial class BossEffects
    {
        static bool GhostFx(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.GhostSpears: life = GhostSpears(c, t, o); return true;
                case BossFx.GhostVolley: life = GhostVolley(c, t, o); return true;
                case BossFx.GhostStamp: life = GhostStamp(c, t, o); return true;
                case BossFx.GhostShut: life = GhostShut(c, t, o); return true;
                case BossFx.GhostPikes: life = GhostPikes(c, t, o); return true;
                case BossFx.GhostRide: life = GhostRide(c, t, o); return true;
                case BossFx.GhostCore: life = GhostCore(c, t, o); return true;
                case BossFx.GhostOrder: life = GhostOrder(c, t, o); return true;
                case BossFx.GhostSign: GhostSign(c, t, o); life = float.MaxValue; return true;
                case BossFx.GhostLeap: life = GhostLeap(c, t, o); return true;
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Pike: PikeGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Pike: life = PikeBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Pike: life = PikeAsh(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // From a place along (0..Size) and across (-0.5..0.5 of Width) a band to pixels.
        static (float X, float Y) InBand(in BossContext c, float along, float off) =>
            (Cos(c.Dir) * along - Sin(c.Dir) * off * c.Width, Sin(c.Dir) * along + Cos(c.Dir) * off * c.Width);

        // The rank thrusts: a row of spears run out from the men to the front edge of their floor and a little past, a
        // pale line drawn behind each, the front edge lit where the points stop, and dust off their back feet.
        static float GhostSpears(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f;
            int n = Math.Clamp((int)(c.Width / 17), 4, 9);
            float outward = Out(U(t, 0, 0.09f)), back = U(t, 0.2f, 0.5f), fade = 1 - U(t, 0.26f, 0.55f);
            for (int i = 0; i < n; i++)
            {
                float off = (i + 0.5f) / n - 0.5f + 0.03f * (Rnd(c.Seed, i, 901) - 0.5f);
                float reach = c.Size * (0.42f + 0.5f * outward - 0.14f * back) + 5 * Rnd(c.Seed, i, 902);
                var (x, y) = InBand(c, reach, off);
                Put(o, FxShape.Spear, FxRamp.Soul, Even(26), t < 0.12f ? 0 : 1, x, y + 8, fade, c.Dir);
                if (t < 0.16f)
                {
                    var (sx, sy) = InBand(c, reach - 20, off);
                    Put(o, FxShape.Streak, FxRamp.Mist, Even(22), 2, sx, sy + 8, 0.9f - 4 * t, c.Dir);
                }
                if (In(t, 0.05f, 0.24f)) 
                {
                    var (gx, gy) = InBand(c, c.Size * 0.98f, off);
                    Put(o, FxShape.Glint, FxRamp.Mist, Odd(9 - 26 * (t - 0.05f)), 0, gx, gy + 8, 1);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                var (x, y) = InBand(c, c.Size * (0.14f + 0.3f * Rnd(c.Seed, i, 904)), (i + 0.5f) / 5 - 0.5f);
                float u = U(t, 0.02f * i, 0.5f);
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(8 + 5 * u), Math.Min(3, (int)(4 * u)), x - Cos(c.Dir) * 10 * Out(u), y - Sin(c.Dir) * 10 * Out(u) + 4 * u, 0.7f * (1 - u));
                Put(o, FxShape.Wisp, FxRamp.Soul, 9, i & 1, x + Cos(c.Dir) * 24 * u, y + 6 + 18 * u, 0.8f * (1 - u), 90);
            }
            return life;
        }

        // Long pikes run out from men who do not move: whole shafts from their feet to the far edge, a pale edge where the
        // points stop, held out over the floor a moment and drawn in again.
        static float GhostPikes(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            int n = Math.Clamp((int)(c.Width / 13), 4, 9);
            float run = Out(U(t, 0, 0.1f)), drawn = U(t, 0.34f, 0.62f), fade = 1 - U(t, 0.5f, 0.72f);
            for (int i = 0; i < n; i++)
            {
                float off = (i + 0.5f) / n - 0.5f, own = 1 - 0.05f * Rnd(c.Seed, i, 981);
                // In lengths of sixteen pixels while it runs: each is a picture of its own.
                float tall = c.Size * own * (0.35f + 0.65f * run) * (1 - 0.6f * drawn);
                tall = 16 * Math.Max(1, (int)(tall / 16));
                var (x, y) = InBand(c, tall / 2, off);
                Put(o, FxShape.Spear, i % 3 == 0 ? FxRamp.Mist : FxRamp.Soul, (int)tall, t < 0.4f ? 0 : 1, x, y + 8, fade, c.Dir);
                // The point, broader than so thin a shaft would show.
                var (px, py) = InBand(c, tall - 11, off);
                Put(o, FxShape.Spear, FxRamp.Mist, 26, t < 0.4f ? 0 : 1, px, py + 8, fade, c.Dir);
                Put(o, FxShape.Spear, FxRamp.Mist, 26, t < 0.4f ? 0 : 1, px, py + 9, fade, c.Dir);
                if (t < 0.14f)
                {
                    var (sx, sy) = InBand(c, tall * 0.72f, off + 0.25f / n);
                    Put(o, FxShape.Streak, FxRamp.Mist, 40, 2, sx, sy + 8, 1 - 5 * t, c.Dir);
                }
                if (In(t, 0.07f, 0.3f))
                {
                    var (gx, gy) = InBand(c, c.Size * own, off);
                    Put(o, FxShape.Glint, FxRamp.Mist, Odd(13 - 34 * (t - 0.07f)), i & 1, gx, gy + 8, 1);
                }
                // The floor grazed under it, from the men outward.
                float u = U(t, 0.02f + 0.02f * (i % 3), 0.5f);
                for (int k = 0; k < 2 && u < 1; k++)
                {
                    var (dx, dy) = InBand(c, c.Size * (0.25f + 0.5f * k + 0.2f * Rnd(c.Seed, i * 2 + k, 982)), off);
                    Put(o, FxShape.Smoke, k == 0 ? FxRamp.Soul : FxRamp.Dust, Even(7 + 5 * u), Math.Min(3, (int)(4 * u)), dx + Cos(c.Dir) * 14 * Out(u), dy + Sin(c.Dir) * 14 * Out(u) + 3 * u, 0.7f * (1 - u));
                }
            }
            return life;
        }

        // The column goes over: dust thrown up and out at both sides of its way and dragged along it, clods off the hooves,
        // and the tracks they leave.
        static float GhostRide(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f;
            for (int i = 0; i < 8; i++)
            {
                float along = (i / 2 + 0.5f) / 4, late = 0.14f * along, u = U(t, late, late + 0.6f);
                if (t < late || u >= 1) continue;
                float side = i % 2 == 0 ? 1 : -1;
                var (x, y) = InBand(c, c.Size * along + 22 * Out(u), side * (0.3f + 0.2f * Out(u)));
                Put(o, FxShape.Smoke, i % 4 < 2 ? FxRamp.Dust : c.Ramp, Even(11 + 11 * u), Math.Min(3, (int)(4 * u)), x, y + 9 * u, 0.85f * (1 - u));
                for (int k = 0; k < 2; k++)
                {
                    float v = U(t, late, late + 0.35f + 0.1f * k), wide = side * (0.16f + 0.3f * v * Rnd(c.Seed, i * 2 + k, 991));
                    var (lx, ly) = InBand(c, c.Size * along + 26 * v, wide);
                    if (v < 1) Put(o, FxShape.Lump, FxRamp.Dust, 4, 4 + k, lx, ly + 52 * v * (1 - v), 1 - 0.5f * v);
                }
                if (u < 0.35f) Put(o, FxShape.Streak, FxRamp.Mist, 26, 2, x, y + 10, 0.8f - 2 * u, c.Dir);
            }
            for (int i = 0; i < 6; i++)
            {
                float along = (i + 0.5f) / 6, late = 0.14f * along;
                if (t < late) continue;
                var (x, y) = InBand(c, c.Size * along, (i % 2 == 0 ? 0.22f : -0.22f) + 0.06f * (Rnd(c.Seed, i, 992) - 0.5f));
                Put(o, FxShape.Crack, c.Ramp, SkillFxArt.Step4(14), SkillFxArt.SplitFrame(i & 3, t < late + 0.12f ? 0 : t < late + 0.4f ? 1 : 2), x, y - 4, 1 - U(t, 0.5f, 1.05f), c.Dir + 180, true);
            }
            return life;
        }

        // Arrows of the row behind come over low and flat the way the company faces, and stay in the floor leaning back
        // toward whoever loosed them.
        static float GhostVolley(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f;
            const int n = 14;
            float fly = 70, high = 46, lean = (float)(Math.Atan2(Sin(c.Dir) * fly - high, Cos(c.Dir) * fly) * 180 / Math.PI);
            if (c.Plain)
            {
                // Still in the air: they hang back where they were loosed from and come on with the mark.
                float p = Math.Clamp(c.Progress, 0, 1), off = 1.7f - 1.1f * p;
                for (int i = 0; i < n; i++)
                {
                    (float along, float across) = SurgeSpot(c.Seed, i, n, 911);
                    float a = across * 360, far = c.Size * 0.9f * (float)Math.Sqrt(along), u = off + 0.2f * Rnd(c.Seed, i, 915);
                    float x = Cos(a) * far - Cos(c.Dir) * fly * u, y = Sin(a) * far - Sin(c.Dir) * fly * u + high * u;
                    Put(o, FxShape.Arrow, FxRamp.Soul, 18, 0, x, y, Math.Min(1, 0.25f + 1.6f * p), lean);
                    if (p > 0.6f && i % 2 == 0) Put(o, FxShape.Streak, FxRamp.Mist, 18, 2, x - Cos(c.Dir) * fly * 0.22f, y - Sin(c.Dir) * fly * 0.22f + high * 0.22f, 0.7f * (p - 0.6f) / 0.4f, lean);
                }
                return float.MaxValue;
            }
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 911);
                float a = across * 360, far = c.Size * 0.9f * (float)Math.Sqrt(along), hit = 0.12f * Rnd(c.Seed, i, 913);
                float x = Cos(a) * far, y = Sin(a) * far;
                if (t < hit)
                {
                    float u = (hit - t) / 0.12f;
                    Put(o, FxShape.Arrow, FxRamp.Soul, 18, 0, x - Cos(c.Dir) * fly * u, y - Sin(c.Dir) * fly * u + high * u, 1, lean);
                    Put(o, FxShape.Streak, FxRamp.Mist, 20, 2, x - Cos(c.Dir) * fly * (u + 0.25f), y - Sin(c.Dir) * fly * (u + 0.25f) + high * (u + 0.25f), 0.7f, lean);
                    continue;
                }
                float stood = t - hit, fade = 1 - U(stood, 0.7f + 0.5f * Rnd(c.Seed, i, 914), 1.3f);
                // It quivers where it struck.
                Put(o, FxShape.Arrow, FxRamp.Soul, 18, 0, x, y + 4, fade, lean + 9 * Sin(stood * 5200) * Math.Max(0, 1 - 5 * stood));
                if (stood < 0.25f)
                {
                    Put(o, FxShape.Smoke, FxRamp.Dust, Even(7 + 16 * stood), Math.Min(3, (int)(stood * 16)), x, y + 1 + 10 * stood, 0.8f - 3 * stood);
                    if (i % 2 == 0) Put(o, FxShape.Glint, FxRamp.Mist, Odd(8 - 24 * stood), 0, x, y, 1);
                }
            }
            if (t < 0.4f) FxLayers.Shock(o, FxRamp.Soul, t, 0.04f, c.Size * 0.8f, 0, 0, 0.3f, true);
            return life;
        }

        // Boots on a square: dust thrown out along its four sides, splits from under each man, his spear's foot struck.
        static float GhostStamp(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float u = U(t, 0, 0.55f), thrown = Out(u);
            for (int side = 0; side < 4; side++)
                for (int i = 0; i < 4; i++)
                {
                    float along = (i + 0.5f) / 4 - 0.5f, edge = 0.36f + 0.12f * thrown;
                    var (x, y) = side < 2 ? InBand(c, c.Size * (0.5f + along * 0.9f), side == 0 ? edge : -edge) : InBand(c, c.Size * (0.5f + (side == 2 ? edge : -edge)), along * 0.9f);
                    if (u < 1) Put(o, FxShape.Smoke, i % 2 == 0 ? FxRamp.Dust : FxRamp.Smoke, Even(9 + 7 * u), Math.Min(3, (int)(u * 4)), x, y + 5 * u, 0.85f * (1 - u));
                }
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120;
                var (x, y) = InBand(c, c.Size * (0.5f + 0.25f * Cos(a)), 0.25f * Sin(a));
                Put(o, FxShape.Crack, FxRamp.Fire, SkillFxArt.Step4(26), SkillFxArt.SplitFrame(i, t < 0.12f ? 0 : t < 0.45f ? 1 : 2), x, y - 4, 1 - U(t, 0.4f, 0.9f), c.Dir + a, true);
                if (t < 0.3f) Put(o, FxShape.Shock, FxRamp.Mist, Even(8 + 26 * Out(t / 0.3f)), t < 0.1f ? 0 : t < 0.2f ? 1 : 2, x, y - 4, 0.9f - 2.6f * t, 0, true);
                for (int k = 0; k < 3; k++)
                {
                    float v = U(t, 0, 0.4f + 0.1f * k), way = a + 40 * (k - 1) + 60 * (Rnd(c.Seed, i * 3 + k, 921) - 0.5f);
                    if (v < 1) Put(o, FxShape.Lump, FxRamp.Dust, 4, 4 + k, x + Cos(way) * 20 * v, y - 4 + Sin(way) * 10 * v + 44 * v * (1 - v), 1 - 0.6f * v);
                }
            }
            return life;
        }

        // The two walls shut: shields run in from both long sides and meet on the middle line, where the rims grind out
        // sparks and a pale seam stands a moment.
        static float GhostShut(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            const int n = 7;
            float shut = Out(U(t, 0, 0.1f)), rebound = 0.07f * Sin(180 * U(t, 0.1f, 0.3f)), fade = 1 - U(t, 0.12f, 0.26f);
            for (int i = 0; i < n; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    var (x, y) = InBand(c, c.Size * (i + 0.5f) / n, side * (0.44f - 0.36f * shut + rebound));
                    Put(o, FxShape.Shield, FxRamp.Soul, 12, 2, x, y + 7, fade);
                    if (t < 0.12f)
                    {
                        var (sx, sy) = InBand(c, c.Size * (i + 0.5f) / n, side * (0.62f - 0.36f * shut));
                        Put(o, FxShape.Streak, FxRamp.Mist, 18, 2, sx, sy + 7, 0.8f, c.Dir + 90);
                    }
                }
            float seam = U(t, 0.07f, 0.12f) * (1 - U(t, 0.16f, 0.4f));
            for (int i = 0; i < 5 && seam > 0; i++)
            {
                var (x, y) = InBand(c, c.Size * (i + 0.5f) / 5, 0);
                Put(o, FxShape.Cut, FxRamp.Mist, Even(c.Size / 5 * 1.3f), t < 0.18f ? 2 : t < 0.28f ? 5 : 9, x, y + 8, seam, c.Dir);
            }
            for (int i = 0; i < 18; i++)
            {
                float v = U(t, 0.08f, 0.4f + 0.3f * Rnd(c.Seed, i, 931));
                if (v <= 0 || v >= 1) continue;
                var (x, y) = InBand(c, c.Size * Rnd(c.Seed, i, 932), 0);
                float way = c.Dir + (i % 2 == 0 ? 90 : -90) + 70 * (Rnd(c.Seed, i, 933) - 0.5f);
                Put(o, FxShape.Ember, FxRamp.Mist, 5, v < 0.5f ? 0 : 1, x + Cos(way) * 34 * Out(v), y + 8 + Sin(way) * 20 * Out(v) + 60 * v * (1 - v), 1 - v, way);
            }
            FxLayers.Light(o, FxRamp.Mist, Math.Min(150, c.Size), 0.8f * seam, Cos(c.Dir) * c.Size / 2, Sin(c.Dir) * c.Size / 2, 2);
            return life;
        }

        // All of them into the middle: lances driven in from the rim meet there, and stand crossed over one another.
        static float GhostCore(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f;
            const int n = 12;
            float drive = Out(U(t, 0, 0.12f)), fade = 1 - U(t, 0.6f, 1.05f);
            for (int i = 0; i < n; i++)
            {
                float a = c.Dir + i * 360f / n + 8 * (Rnd(c.Seed, i, 941) - 0.5f), far = c.Size * (1.05f - 0.72f * drive) + 5 * Rnd(c.Seed, i, 942);
                Put(o, FxShape.Spear, i % 3 == 0 ? FxRamp.Mist : FxRamp.Soul, Even(30), t < 0.14f ? 0 : 1, Cos(a) * far, Sin(a) * far + 5, fade, a + 180);
                if (t < 0.16f) Put(o, FxShape.Streak, FxRamp.Mist, 26, 2, Cos(a) * (far + 22), Sin(a) * (far + 22) + 5, 0.9f - 4 * t, a + 180);
            }
            if (t > 0.08f)
            {
                float v = U(t, 0.08f, 0.4f);
                if (v < 1) Put(o, FxShape.Glint, FxRamp.Mist, Odd(30 - 22 * v), 0, 0, 6, 1);
                FxLayers.Shock(o, FxRamp.Soul, t, 0.08f, c.Size * 0.9f, 0, 0, 0.34f, true);
                FxLayers.Embers(o, FxRamp.Mist, 12, t, 0.08f, c.Size * 0.8f, c.Seed);
                FxLayers.Light(o, FxRamp.Mist, c.Size * 1.2f, 0.9f * (1 - v), 0, 0, 2);
            }
            for (int i = 0; i < 3; i++) Put(o, FxShape.Crack, FxRamp.Soul, SkillFxArt.Step4(30), SkillFxArt.SplitFrame(i, t < 0.2f ? 0 : t < 0.6f ? 1 : 2), 0, 0, fade, c.Dir + i * 120, true);
            return life;
        }

        // His mark fills: the tread of the company raises mist off it, moving the way it marches, and near the moment pale
        // darts run along it so that the way it will strike is on the floor too.
        static void PikeGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = Math.Min(12, 5 + SurgeCount(c, 900) / 3);
            for (int i = 0; i < n; i++)
            {
                float own = 0.55f, u = (t + own * Rnd(c.Seed, i, 951)) / own;
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 17 * round, 952) > 0.4f + 0.6f * p) continue;
                (float along, float across) = SurgeSpot(c.Seed + round, i, n, 953);
                var (x, y, _) = SurgeAt(c, along, across);
                x += Cos(c.Dir) * 12 * u;
                y += Sin(c.Dir) * 12 * u;
                if (i % 3 == 0 && p > 0.45f) Put(o, FxShape.Streak, FxRamp.Mist, Even(8 + 8 * p), 1, x, y, (1 - u) * p, c.Dir);
                else Put(o, FxShape.Smoke, c.Ramp, Even(7 + 4 * p), Math.Min(3, (int)(u * 4)), x, y + 5 * u, 0.6f * Math.Min(1, 3 * u) * (1 - u) * (0.6f + 0.6f * p));
            }
            if (p < 0.8f) return;
            float last = (p - 0.8f) / 0.2f;
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, c.Glow, Math.Min(130, SurgeReach(c)) * (0.5f + 0.6f * last), 0.5f * last, middle.X, middle.Y, 2);
        }

        // It lands: a thicket of pikes comes up out of the floor leaning the way the company marches, from its rear to its
        // front, and sinks away.
        static float PikeBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = SurgeSeconds, run = 0.12f;
            int n = Math.Max(5, SurgeCount(c, 420) / 2);
            // How a pike leans on the screen: up, and along the way.
            float lean = (float)(Math.Atan2(1.1f + Sin(c.Dir) * 0.8f, Cos(c.Dir)) * 180 / Math.PI);
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, c.Glow, Math.Min(150, SurgeReach(c) * 1.1f), 0.8f * (1 - U(t, 0.06f, 0.45f)), middle.X, middle.Y, t < 0.07f ? 3 : 1);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 961);
                var (x, y, _) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.26f + 0.1f * Rnd(c.Seed, i, 963));
                if (u < 0 || u >= 1) continue;
                float up = u < 0.18f ? Out(u / 0.18f) : 1 - U(u, 0.55f, 1), tall = 20 + 8 * Rnd(c.Seed, i, 964), own = lean + 10 * (Rnd(c.Seed, i, 965) - 0.5f);
                Put(o, FxShape.Spear, i % 4 == 0 ? c.Glow : c.Ramp, Even(tall), 0, x + Cos(own) * tall * 0.4f * up, y + Sin(own) * tall * 0.4f * up, Math.Min(1, 2.2f * (1 - u)), own);
                if (u < 0.4f) Put(o, FxShape.Lump, FxRamp.Dust, 4, 4 + (i & 3), x + 8 * (Rnd(c.Seed, i, 966) - 0.5f), y + 30 * u * (1 - 2 * u), 1 - 2 * u);
            }
            return life;
        }

        // What is left: broken shafts lying the way they were driven, soon gone one by one, and a little grave mist: the next mark is what is to be read.
        static float PikeAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? c.Progress : 0.75f, left = c.Big ? 1 : 1 - U(t, 0.15f, life);
            int n = Math.Min(8, 3 + SurgeCount(c, 700) / 4);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 971);
                var (x, y, _) = SurgeAt(c, along, across);
                float stays = (i + 0.5f) / n, fade = c.Big ? 1 : U(left, stays * 0.8f, stays * 0.8f + 0.2f);
                if (i % 2 == 0)
                {
                    if (fade > 0) Put(o, FxShape.Shard, c.Ramp, Even(11), i % 4 == 0 ? 1 : 2, x, y, 0.8f * fade, c.Dir + 50 * (Rnd(c.Seed, i, 973) - 0.5f), true);
                    continue;
                }
                float u = (t / 1.3f + Rnd(c.Seed, i, 974)) % 1;
                Put(o, FxShape.Smoke, c.Ramp, 12, Math.Min(3, (int)(u * 4)), x + Cos(c.Dir) * 10 * u, y + 8 * u, 0.4f * left * Math.Min(1, 4 * u) * (1 - u));
            }
            return life;
        }
    }
}
