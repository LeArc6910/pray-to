using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The splendour of the gunner's, the hunter's and the artillery's skills (Docs/PlayerMotion.md 4): loud where nothing is
    // hidden by it. Light lies on the floor under every body and mark, fire is large and gone in a few frames, sparks fly out
    // past the reach, smoke goes up off the place, and nothing closes round the one who did it.
    internal static partial class SkillFx
    {
        // Coloured light thrown on the floor: up at once, half gone in a third of its life, and then a long low glow.
        static void Warmth(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float diameter, float x, float y, float strength, bool hollow = false)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, left = (1 - u) * (1 - u);
            Lit(o, ramp, diameter * (0.8f + 0.2f * Out(U(u, 0, 0.3f))), x, y, strength * left, hollow);
        }

        // That light at one moment, hollow to keep it off whoever stands in the middle. Powder's own heart is cream, which over dark ground goes grey as it fades: it is amber here.
        static void Lit(List<FxStamp> o, FxRamp ramp, float diameter, float x, float y, float strength, bool hollow = false) =>
            Put(o, FxShape.Halo, ramp, SkillFxArt.Wide(diameter), hollow ? 2 : 0, x, y, strength, 0, true, ramp == FxRamp.Powder ? 0xFFAE5Cu : ramp == FxRamp.Hide ? 0xFFD294u : 0);

        // Burning bits thrown a long way: quick ones straight out with tails, slow ones that arc over and come down.
        static void Burning(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float far, int seed, float x, float y, float cone = 360, float toward = 90)
        {
            FxLayers.Embers(o, ramp, count - count / 2, t, from, far, seed, x, y, cone, toward, 0.26f);
            Fly(o, FxShape.Ember, ramp, 3, 0, count / 2, t, from + 0.02f, 0.55f, 4, far * 1.15f, seed + 11, 16, -6, x, y, true, cone, toward);
        }

        // Light along a line on the floor, lit as what made it goes by and dying behind it.
        static void Wake(List<FxStamp> o, FxRamp ramp, float t, float speed, float length, float diameter, float x, float y, float dx, float dy, float life, float strength)
        {
            int count = Math.Max(1, Math.Min(7, (int)(length / (diameter * 0.45f))));
            for (int i = 0; i < count; i++)
            {
                float d = length * (i + 0.5f) / count;
                Warmth(o, ramp, t, d / speed, life, diameter, x + dx * d, y + dy * d, strength);
            }
        }

        // ---- what only an ultimate does ----

        // The ground heaved up by one great blow: a flood of light, cracks running out with fire in them, the dust rolled out
        // past the reach in one thick bank, and a field of sparks that swells over the floor. All of it lies under every body
        // and mark; hollow keeps the light off the middle. R is as far as the cracks go.
        static void Upheaval(List<FxStamp> o, FxRamp ramp, FxRamp earth, float t, float from, float R, int seed, float x, float y, float strength = 1, bool hollow = false, int banks = 14, int cracks = 10)
        {
            Warmth(o, ramp, t, from, 0.9f, 3.6f * R, x, y, strength, hollow);
            // A second, hotter light inside the first, gone in a quarter of a second.
            if (!hollow) Warmth(o, ramp, t, from, 0.34f, 2 * R, x, y, strength);
            FxLayers.Splits(o, ramp, cracks, t, from, from + 1f, R, seed, x, y);
            Roller(o, earth, banks, t, from, 0.75f, 0.55f * R, 1.5f * R, 0.5f * R, seed + 21, x, y, 0.85f);
            Spray(o, ramp, SkillFxArt.Outward, t, from, 0.6f, 3.4f * R, x, y, seed, 0.95f, true);
            Spray(o, ramp, SkillFxArt.Motes, t, from + 0.08f, 0.9f, 2.6f * R, x, y, seed + 1, 0.9f, true);
        }

        // Banks of earth thrown up along a line on both sides of it, as what flies down it goes by: the line itself stays clear.
        static void Furrow(List<FxStamp> o, FxRamp earth, float t, float speed, float length, float half, float width, float x, float y, float dx, float dy, int seed)
        {
            int count = Math.Min(9, (int)(length / 26));
            for (int i = 0; i < count; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float d = (i + 0.5f + 0.3f * (Rnd(seed, 2 * i + s, 771) - 0.5f)) * length / count, u = (t - d / speed) / (0.6f + 0.25f * Rnd(seed, 2 * i + s, 772));
                    if (u < 0 || u >= 1) continue;
                    float off = s * (half + width * (0.55f + 0.8f * Out(u)));
                    Bank(o, earth, width * (0.55f + 0.5f * Out(u)), x + dx * d - dy * off, y + dy * d + dx * off + 6 * u, i + seed, (int)(u * 3.9f), 0.85f * (1 - 0.6f * u), true, u < 0.25f);
                }
        }
    }
}
