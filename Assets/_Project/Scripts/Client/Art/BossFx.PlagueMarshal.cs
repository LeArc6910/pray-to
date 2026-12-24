using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // The two finishers of the marshal of the plague (Docs/EndgameBosses.md EB4): the banner of pestilence, whose spores
    // rise off the whole floor like smoke, burst, and come down again for a while as withered flakes; and the flood of
    // rats, for which the edge of the room comes alive before it pours in.
    static partial class BossEffects
    {
        static bool FinishersPlague(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.PlagueSpores: PlagueSpores(c, t, o); life = float.MaxValue; return true;
                case BossFx.PlagueRot: life = PlagueRot(c, t, o); return true;
                case BossFx.PlagueFlakes: life = PlagueFlakes(c, t, o); return true;
                case BossFx.FloodGather: FloodGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.FloodRelease: life = FloodRelease(c, t, o); return true;
                case BossFx.FloodAfter: life = FloodAfter(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // Where a piece of one of his two marks lies (SurgeAt): along runs the way the blow does, across is its other side.
        // Down a herd they keep to its two streams and lean as those lean; in a stain they lie out to its ragged edge.
        static (float X, float Y, float Way) PlagueAt(in BossContext c, float along, float across)
        {
            if (c.Form == HazardForm.Blot)
            {
                float a = across * 360, far = 0.95f * (float)Math.Sqrt(along) * PlagueShapes.BlotReach(a * Rad, c.Dir * Rad, c.Size, c.Width);
                return (Cos(a) * far, Sin(a) * far, a);
            }
            int side = across < 0.5f ? 1 : -1;
            float d = along * c.Size, own = (across * 2 % 1f - 0.5f) * 0.86f * PlagueShapes.StreamOf(c.Width);
            float off = side * PlagueShapes.Swung(d, c.Width) + own, on = side * PlagueShapes.Swung(d + 1, c.Width) + own;
            float cos = Cos(c.Dir), sin = Sin(c.Dir);
            return (cos * d - sin * off, sin * d + cos * off, c.Dir + (float)Math.Atan2(on - off, 1) / Rad);
        }

        const float Rad = (float)Math.PI / 180;

        // The edge of the rot creeping out over the floor, u of the way: no ring but fingers, some far ahead, bays between.
        static void Creep(in BossContext c, float reach, float seed, float t, float alpha, List<FxStamp> o)
        {
            for (int i = 0; i < 40; i++)
            {
                float a = i * 9 + 5 * Sin(i * 83), far = PlagueShapes.BlotReach(a * Rad, seed, reach, reach * 0.42f);
                Put(o, FxShape.Wash, FxRamp.Leaf, SkillFxArt.Step4(12 + 8 * Rnd(c.Seed, i, 706) + 0.06f * reach), i & 3, Cos(a) * far, Sin(a) * far, alpha);
                if (i % 2 == 0) Put(o, FxShape.Blob, FxRamp.Leaf, 3 + i % 3, 2, Cos(a) * (far + 4), Sin(a) * (far + 4) + Sin(t * 300 + i * 50), alpha);
            }
        }

        // Spores off the whole floor, a column of them thickening at the banner's foot (the origin), and the rot
        // creeping out along the ground in fingers under the warnings.
        static void PlagueSpores(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(32, c.Inner > 0 ? c.Inner : c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int from = o.Count;
            for (int k = 0; k < 2; k++)
            {
                float u = (t * 0.55f + k * 0.5f) % 1f;
                Creep(c, 12 + (R * 0.85f - 12) * Out(u), c.Seed % 7 + k * 2.1f, t, (1 - u) * Math.Min(1, 6 * u) * (0.25f + 0.45f * p), o);
            }
            // Breath of the floor: low clouds of it that swell and thin.
            for (int i = 0; i < 26; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 701);
                float u = (t * (0.3f + 0.25f * Rnd(c.Seed, i, 702)) + i * 0.618034f) % 1f, far = R * (float)Math.Sqrt(sr);
                float alpha = Math.Min(1, 4 * u) * (1 - u) * (0.15f + 0.6f * p);
                Put(o, FxShape.Wash, FxRamp.Leaf, SkillFxArt.Step4(16 + 26 * u), i & 3, Cos(sa * 360) * far, Sin(sa * 360) * far + 16 * u, alpha);
            }
            Lower(o, from);
            // Spores: slow specks straight up, swaying.
            for (int i = 0; i < 46; i++)
            {
                if (i > 46 * (0.25f + 0.75f * p)) break;
                (float sa, float sr) = Strewn(c.Seed, i, 703);
                float u = (t * (0.4f + 0.3f * Rnd(c.Seed, i, 704)) + i * 0.381966f) % 1f, far = R * (float)Math.Sqrt(sr);
                float x = Cos(sa * 360) * far + 5 * Sin(t * 140 + i * 71), y = Sin(sa * 360) * far + 46 * u;
                Put(o, i % 5 == 0 ? FxShape.Blob : FxShape.Dot, FxRamp.Leaf, 2 + i % 3, 1 + (i & 1), x, y, Math.Min(1, 5 * u) * Math.Min(1, 3 - 3 * u) * 0.9f);
            }
            // The column at the banner, as smoke off damp wood.
            for (int i = 0; i < 14; i++)
            {
                float u = (t * 0.9f + i * 0.0714f) % 1f;
                Put(o, FxShape.Plume, FxRamp.Leaf, Even(8 + 16 * u * (0.5f + 0.5f * p)), Math.Min(5, (int)(u * 6)), 9 * Sin(i * 131 + t * 80) * u, 6 + (34 + 34 * p) * u, (0.25f + 0.6f * p) * Math.Min(1, 6 * u) * (1 - u));
            }
            FxLayers.Light(o, FxRamp.Leaf, R * (0.3f + 0.35f * p), 0.15f + 0.45f * p + 0.06f * Sin(t * 500), 0, 12, 1);
        }

        // The banner struck down: a dull burst at its foot, spores running out over all the floor in fingers, stalks of
        // cloud standing where the wave has passed.
        static float PlagueRot(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f;
            float R = Math.Max(32, c.Inner > 0 ? c.Inner : c.Size), u = t / life;
            if (t < 0.09f)
            {
                Put(o, FxShape.Flame, FxRamp.Leaf, Even(56), 0, 0, 8, 1);
                Put(o, FxShape.Glint, FxRamp.Leaf, Odd(35), 2, 0, 14, 1);
            }
            FxLayers.Light(o, FxRamp.Leaf, R * (0.6f + 0.6f * Out(u)), 0.95f * (1 - u), 0, 0, 2);
            int from = o.Count;
            float wave = R * Out(Math.Min(1, t / 0.6f));
            if (t < 0.65f)
                Creep(c, wave, c.Seed % 7, t, 0.9f * (1 - t / 0.65f), o);
            for (int i = 0; i < 40; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 711);
                float far = R * (float)Math.Sqrt(sr), born = 0.5f * far / R, v = (t - born) / 0.55f;
                if (v < 0 || v >= 1) continue;
                Put(o, FxShape.Wash, FxRamp.Leaf, SkillFxArt.Step4(18 + 26 * Out(v)), i & 3, Cos(sa * 360) * far, Sin(sa * 360) * far + 10 * v, 0.7f * (1 - v));
            }
            Lower(o, from);
            for (int i = 0; i < 26; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 712);
                float far = R * 0.95f * (float)Math.Sqrt(sr), born = 0.5f * far / R, v = (t - born) / 0.6f;
                if (v < 0 || v >= 1) continue;
                Put(o, FxShape.Smoke, FxRamp.Leaf, Even(8 + 14 * Out(v)), Math.Min(3, (int)(v * 4)), Cos(sa * 360) * far, Sin(sa * 360) * far + 30 * Out(v), 0.85f * (1 - v));
            }
            for (int i = 0; i < 22; i++)
            {
                float a = i * 137.5f, v = Math.Min(1, t / 0.55f);
                Put(o, FxShape.Dot, FxRamp.Leaf, 2 + i % 3, 2, Cos(a) * (12 + 60 * Out(v) * (0.4f + Rnd(c.Seed, i, 713))), Sin(a) * (8 + 34 * Out(v)) + 26 * v * (1 - v) * 4 * Rnd(c.Seed, i, 714) + 8, 1 - v);
            }
            return life;
        }

        // Withered caps' dust coming down like snow, slower than anything that falls, and gone where it lies.
        static float PlagueFlakes(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.6f;
            float R = Math.Max(32, c.Size), fade = Math.Min(1, 2.4f - 2.4f * (t / life));
            for (int i = 0; i < 78; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 721);
                float far = R * (float)Math.Sqrt(sr), fall = 0.9f + 1.1f * Rnd(c.Seed, i, 722), born = 0.7f * Rnd(c.Seed, i, 723), v = (t - born) / fall;
                if (v < 0) continue;
                float x = Cos(sa * 360) * far, y = Sin(sa * 360) * far;
                if (v >= 1)
                {
                    // Lying a while.
                    float lain = (t - born - fall) / 0.6f;
                    if (lain < 1) Put(o, FxShape.Dot, i % 3 == 0 ? FxRamp.Dust : FxRamp.Leaf, 2, 0, x, y, 0.5f * (1 - lain) * fade, 0, true);
                    continue;
                }
                float sway = 6 * (1 - v) * Sin(t * 150 + i * 53);
                Put(o, i % 4 == 0 ? FxShape.Petal : FxShape.Dot, i % 3 == 0 ? FxRamp.Dust : FxRamp.Leaf, i % 4 == 0 ? 5 : 2 + (i & 1), i & 1, x + sway, y + 58 * (1 - v), Math.Min(1, 5 * v) * 0.85f * fade, i * 47 + t * 60);
            }
            FxLayers.Light(o, FxRamp.Leaf, R * 0.8f, 0.3f * fade, 0, 0, 1);
            return life;
        }

        // The edge of the room alive: grit shaken off the walls, small dark bodies running along the foot of them
        // faster and faster, their eyes among them; the whole ring closing in a little as the wind-up fills.
        static void FloodGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(32, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int from = o.Count;
            for (int i = 0; i < 40; i++)
            {
                if (i > 40 * (0.3f + 0.7f * p)) break;
                float way = (i & 1) == 0 ? 1 : -1, angle = i * 137.5f + way * t * (26 + 50 * p), far = R * (0.97f - 0.09f * Rnd(c.Seed, i, 731) - 0.05f * p);
                float x = Cos(angle) * far, y = Sin(angle) * far + 1.5f * Math.Abs(Sin(t * 1400 + i * 90));
                Put(o, FxShape.Lump, FxRamp.Smoke, 6 + i % 3, i & 1, x, y, 0.9f);
                if (i % 2 == 0) Put(o, FxShape.Dot, FxRamp.Leaf, 1, 2, x + way * 2 * -Sin(angle), y + 1, 0.6f + 0.4f * Sin(t * 700 + i * 40));
            }
            for (int i = 0; i < 24; i++)
            {
                float u = (t * (0.8f + 0.5f * p) + i * 0.618034f) % 1f, angle = i * 137.5f + 11;
                Put(o, FxShape.Wash, FxRamp.Dust, SkillFxArt.Step4(12 + 16 * u), i & 3, Cos(angle) * R * 0.96f, Sin(angle) * R * 0.96f + 12 * u, (1 - u) * Math.Min(1, 5 * u) * (0.2f + 0.5f * p));
            }
            Lower(o, from);
            float ring = (t * (0.5f + p)) % 1f;
            Put(o, FxShape.Broken, FxRamp.Leaf, Even(2 * R * (1 - 0.35f * ring)), SkillFxArt.BrokenFrame(1, 6, (int)(t * 8)), 0, 0, Math.Min(1, 4 * ring) * (1 - ring) * (0.2f + 0.5f * p), 0, true);
            FxLayers.Light(o, FxRamp.Leaf, R * 0.7f, 0.12f + 0.3f * p, 0, 0, 0);
        }

        // It breaks in: a ring of dust thrown inward from the walls, and the floor jumping.
        static float FloodRelease(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float R = Math.Max(32, c.Size), u = t / life;
            FxLayers.Light(o, FxRamp.Leaf, R * 1.1f, 0.7f * (1 - u), 0, 0, 1);
            int from = o.Count;
            Put(o, FxShape.Broken, FxRamp.Dust, Even(2 * R * (1 - 0.5f * Out(u))), SkillFxArt.BrokenFrame(2, 7, (int)(t * 16)), 0, 0, 0.8f * (1 - u));
            for (int i = 0; i < 44; i++)
            {
                float angle = i * 137.5f, own = 0.6f + 0.4f * Rnd(c.Seed, i, 741), v = u / own;
                if (v >= 1) continue;
                float far = R * (1 - 0.45f * Out(v) * (0.4f + 0.6f * Rnd(c.Seed, i, 742)));
                Put(o, FxShape.Wash, i % 3 == 0 ? FxRamp.Leaf : FxRamp.Dust, SkillFxArt.Step4(14 + 24 * v), i & 3, Cos(angle) * far, Sin(angle) * far + 8 * v, 0.7f * (1 - v));
                if (i % 3 == 0) Put(o, FxShape.Chunk, FxRamp.Dust, 3 + i % 3, i & 1, Cos(angle) * far * 0.96f, Sin(angle) * far * 0.96f + 60 * v * (1 - v), 1 - v, i * 61);
            }
            Lower(o, from);
            return life;
        }

        // Dust hanging where they ran, and a few stragglers crossing it.
        static float FloodAfter(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.2f;
            float R = Math.Max(32, c.Size), u = t / life;
            int from = o.Count;
            for (int i = 0; i < 30; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 751);
                float far = R * (float)Math.Sqrt(sr);
                Put(o, FxShape.Wash, FxRamp.Dust, SkillFxArt.Step4(22 + 20 * u), i & 3, Cos(sa * 360) * far + 10 * u, Sin(sa * 360) * far + 6 * u, 0.4f * Math.Min(1, 5 * u) * (1 - u));
            }
            Lower(o, from);
            for (int i = 0; i < 12; i++)
            {
                float v = (t - 0.12f * i) / 0.9f;
                if (v < 0 || v >= 1) continue;
                float angle = Rnd(c.Seed, i, 752) * 360, off = (Rnd(c.Seed, i, 753) - 0.5f) * R, dx = Cos(angle), dy = Sin(angle), along = R * (2 * v - 1);
                float x = dx * along - dy * off, y = dy * along + dx * off;
                if (x * x + y * y > R * R) continue;
                Put(o, FxShape.Lump, FxRamp.Smoke, 6, i & 1, x, y + 1.5f * Math.Abs(Sin(t * 1400 + i * 50)), 0.9f, 0, true);
            }
            return life;
        }
    }
}
