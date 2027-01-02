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
    }
}
