using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // What is the vein eater's alone on his beats (Docs/Bosses.md, 그룸): the ore in him coming out over the whole of the
    // mark. Lumps of iron slam down with sparks off them; crystals run up out of the floor one after another and break;
    // coal goes off in several balls and leaves soot; and what comes whatever he ate is the mine itself, its roof.
    static partial class BossEffects
    {
        // The mark's size in squares of a tile, for how much is thrown over it.
        static float VeinArea(in BossContext c)
        {
            const float tile = 16 * 16;
            switch (c.Form)
            {
                case HazardForm.Band: return 2 * c.Width * c.Size / tile;
                case HazardForm.Cone: return MathF.PI * c.Size * c.Size * Math.Clamp(c.Width, 10, 360) / 360 / tile;
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    float outer = VeinOuter(c);
                    return MathF.PI * (outer * outer - c.Inner * c.Inner) / tile;
                }
                default: return MathF.PI * c.Size * c.Size / tile;
            }
        }

        // A ring that covers the rest of the floor is thrown over only as far as is seen.
        static float VeinOuter(in BossContext c) => Math.Min(c.Size, c.Inner + 6 * 16);

        // The i-th of n places spread evenly over the mark, in the order they are far along it.
        static (float X, float Y) VeinSpot(in BossContext c, int i, int n)
        {
            float u = (i + 0.5f) / n, side = SkillFx.Frac(i * 0.618034f + (c.Seed & 15) * 0.077f);
            float far, way;
            switch (c.Form)
            {
                case HazardForm.Band:
                {
                    float off = (2 * side - 1) * c.Width * 0.85f;
                    return (Cos(c.Dir) * c.Size * u - Sin(c.Dir) * off, Sin(c.Dir) * c.Size * u + Cos(c.Dir) * off);
                }
                case HazardForm.Cone:
                    (far, way) = (c.Size * MathF.Sqrt(u) * 0.95f, c.Dir + Math.Clamp(c.Width, 10, 360) * 0.45f * (2 * side - 1));
                    break;
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    float outer = VeinOuter(c);
                    (far, way) = (MathF.Sqrt(c.Inner * c.Inner + (outer * outer - c.Inner * c.Inner) * (0.06f + 0.88f * u)), 360 * side);
                    break;
                }
                default:
                    (far, way) = (c.Size * 0.9f * MathF.Sqrt(u), 360 * side);
                    break;
            }
            return (Cos(way) * far, Sin(way) * far);
        }

        // A lump lit from above, in an element's colours.
        static void VeinLump(List<FxStamp> o, FxRamp ramp, float size, int i, float x, float y, float alpha)
        {
            Put(o, FxShape.Lump, FxRamp.Smoke, Even(size + 3), 4 * 4 + (i & 3), x, y - 1, alpha);
            Put(o, FxShape.Lump, ramp, Even(size), 4 * 3 + (i & 3), x, y, alpha);
            Put(o, FxShape.Lump, ramp, Even(size * 0.6f), 4 + ((i + 1) & 3), x - size * 0.1f, y + size * 0.14f, alpha);
        }

        static void VeinLight(in BossContext c, FxRamp ramp, float strength, List<FxStamp> o)
        {
            var (x, y) = c.Form == HazardForm.Band || c.Form == HazardForm.Cone ? (Cos(c.Dir) * c.Size * 0.5f, Sin(c.Dir) * c.Size * 0.5f) : (0, 0);
            FxLayers.Light(o, ramp, Math.Min(170, c.Form == HazardForm.Band ? c.Size * 0.5f : c.Size), strength, x, y, 2);
        }

        // A lump of iron as big as a man, let fall and left lying (Progress: for so many seconds) for a shock to break on:
        // sunk in cracked floor, a glint going over it, and shaking as it is about to burst.
        static float VeinLumpLying(in BossContext c, float t, List<FxStamp> o)
        {
            float life = Math.Max(0.4f, c.Progress), size = Math.Clamp(c.Size * 0.95f, 28, 48), left = life - t;
            float drop = 40 * (1 - U(t, 0, 0.06f)), shake = left < 0.5f ? ((int)(t * 30) & 1) * 2 - 1 : 0;
            Put(o, FxShape.Crack, FxRamp.Smoke, SkillFxArt.Step4(size * 1.7f), SkillFxArt.SplitFrame(c.Seed, 2), 0, -size * 0.2f, 0.9f, 180 * Rnd(c.Seed, 0, 91), true);
            for (int i = 0; i < 3; i++)
            {
                float side = i == 0 ? -0.42f : i == 1 ? 0.44f : 0;
                VeinLump(o, FxRamp.Steel, size * (i == 2 ? 1 : 0.6f), i + c.Seed, side * size + shake, (i == 2 ? size * 0.2f : -size * 0.12f) + drop, 1);
            }
            float glint = t * 0.8f % 1;
            if (glint < 0.2f) Put(o, FxShape.Glint, FxRamp.Gold, 14, 1 + (int)(glint * 10) % 2, size * (0.25f - glint), size * 0.45f, 1);
            // Red in its cracks before it goes.
            if (left < 0.6f) FxLayers.Light(o, FxRamp.Fire, size * 1.6f, 0.7f * (1 - left / 0.6f), 0, 0, 2);
            return life;
        }

        // ---- the earth he digs ----

        // Brown earth, dark to pale, multiplied over the plain greys (FxStamp.Tint).
        static readonly uint[] EarthTints = { 0x1745038, 0x18A6648, 0x1B48C62 };

        static void Clod(List<FxStamp> o, FxShape shape, int tint, int size, int frame, float x, float y, float alpha = 1, float angle = 0, bool ground = false)
        {
            int from = o.Count;
            Put(o, shape, FxRamp.Plain, size, frame, x, y, alpha, angle, ground);
            for (int i = from; i < o.Count; i++)
            {
                var one = o[i];
                one.Tint = EarthTints[tint];
                o[i] = one;
            }
        }

        // A clod of earth lit from above.
        static void EarthLump(List<FxStamp> o, float size, int i, float x, float y, float alpha)
        {
            Clod(o, FxShape.Lump, 0, Even(size + 3), 4 * 3 + (i & 3), x, y - 1, alpha);
            Clod(o, FxShape.Lump, 1, Even(size), 4 * 2 + (i & 3), x, y, alpha);
            Clod(o, FxShape.Lump, 2, Even(size * 0.55f), 4 + ((i + 1) & 3), x - size * 0.1f, y + size * 0.16f, alpha);
        }

        static bool VeinOres(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.VeinLump: life = VeinLumpLying(c, t, o); return true;
                default: return VeinRocks(fx, c, t, o, out life);
            }
        }
    }
}
