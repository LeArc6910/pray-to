using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The summoner's calls of the class rework (Docs/ClassW1/summoner.md), each with a motion of its own rather than
    // the spirits' rune circle. Same rules as the rest of SkillFx: a short gathering, the blow, what is left; nothing
    // keeps state.
    static partial class SkillFx
    {
        static readonly HashSet<string> Calls = new HashSet<string>
        {
            "beast_call",
        };

        static bool IsCall(string skill) => Calls.Contains(skill);

        static float CallCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            const float A = Lead;
            switch (skill)
            {
                case "beast_call":
                {
                    // 마수 부르기: the beast breaks out of the earth. The floor darkens and splits, rubble and dust
                    // are thrown up, a brown shape leaps out in an arc to where it will wait, three claws rake the
                    // air and a howl rings out over it.
                    Gather(o, FxRamp.Dust, t, A, 16, 5, seed, cy: 2);
                    if (In(t, 0, 0.5f)) Put(o, FxShape.Shadow, FxRamp.Dust, 28, 0, 0, 0, 0.8f * U(t, 0, A) * (1 - U(t, 0.3f, 0.5f)), 0, true);
                    FxLayers.Splits(o, FxRamp.Sand, 5, t, A, 0.75f, 20, seed);
                    FxLayers.Shock(o, FxRamp.Sand, t, A, 16, 0, 0, 0.26f, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 7, t, A, 18, seed, 0, 2);
                    if (In(t, A, 0.55f))
                    {
                        float u = U(t, A, 0.55f);
                        for (int i = 0; i < 5; i++)
                        {
                            float angle = i * 72 + 30, far = 6 + 12 * Out(u);
                            Put(o, FxShape.Smoke, FxRamp.Dust, 10, Math.Min(3, (int)(u * 4)), Cos(angle) * far, 1 + Sin(angle) * far * 0.5f + 5 * u, 0.85f * (1 - u * u));
                        }
                    }
                    // The leap: up out of the ground and down to the caster's side.
                    if (In(t, A, 0.42f))
                    {
                        float u = U(t, A, 0.42f), x = -14 * u, y = 2 + 26 * u * (1 - u) * 2 + 4 * u;
                        float slope = (float)Math.Atan2(52 * (1 - 2 * u) + 4, -14) * Deg;
                        Put(o, FxShape.Wisp, FxRamp.Sand, 9, (int)(t * 12), x, y, u < 0.8f ? 1 : 1 - U(u, 0.8f, 1), slope);
                    }
                    // Three claws, raked down one after another.
                    for (int i = 0; i < 3; i++)
                    {
                        float from = 0.2f + i * 0.03f;
                        if (!In(t, from, from + 0.3f)) continue;
                        float u = U(t, from, from + 0.1f), fade = 1 - U(t, from + 0.14f, from + 0.3f);
                        float cx = 6 + i * 6, top = 24, length = 18 * Out(u);
                        Put(o, FxShape.Streak, FxRamp.Sand, SkillFxArt.Step4(Math.Max(4, length)), fade > 0.6f ? 3 : 1, cx - length * 0.2f, top - length * 0.45f, fade, -114);
                    }
                    // The howl: rings going up and widening from where it lands.
                    for (int i = 0; i < 2; i++)
                    {
                        float from = 0.42f + i * 0.1f;
                        if (!In(t, from, from + 0.3f)) continue;
                        float u = U(t, from, from + 0.3f);
                        Put(o, FxShape.Edge, FxRamp.Sand, SkillFxArt.Step4(8 + 14 * Out(u)), 1, -14, 12 + 12 * u, 0.9f * (1 - u));
                    }
                    FxLayers.Embers(o, FxRamp.Sand, 5, t, 0.42f, 12, seed, -14, 6, life: 0.24f);
                    if (In(t, A, 0.7f)) FxLayers.Light(o, FxRamp.Sand, 34, 0.6f * U(t, A, A + 0.06f) * (1 - U(t, 0.4f, 0.7f)), 0, 4);
                    return 0.85f;
                }
            }
            return 0;
        }
    }
}
