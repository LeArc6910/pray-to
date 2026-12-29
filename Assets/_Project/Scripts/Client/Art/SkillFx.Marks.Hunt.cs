using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The marks of what a gunner and a hunter leave standing or have on them (World.Shown.cs, WorldView.Shown.Hunt.cs;
    // Docs/ClassW3): the flash at the muzzle for each round of a skill, the sight closing while a shot is aimed, the hot
    // rounds left, the burning fuse of a keg, the poison off a fence, the bell of a decoy, dust as a thing is set down,
    // the iron on a caught monster, and the floors of the hunting field and the drive.
    static partial class SkillFx
    {
        public const string MarkRound = "mark_round", MarkAim = "mark_aim", MarkHot = "mark_hot", MarkFuse = "mark_fuse", MarkVenom = "mark_venom", MarkBell = "mark_bell",
            MarkSet = "mark_set", MarkCaught = "mark_caught", MarkHuntField = "mark_hunt_field", MarkDrive = "mark_drive";
        // How often what changes from moment to moment (the rounds left) is drawn anew.
        public const float MarkBeatSeconds = 0.2f;

        static float HuntMark(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            float R = c.Radius, face = c.Dir * 57.29578f, dx = Cos(face), dy = Sin(face);
            switch (skill)
            {
                case MarkRound:
                {
                    // A skill's round let go: a broad star of powder at the muzzle, tongues of fire out of it and to its
                    // sides, burning grains thrown on ahead, and smoke that hangs and drifts back.
                    float tipX = dx * 15, tipY = Body + dy * 15;
                    if (In(t, 0, 0.09f))
                    {
                        float u = t / 0.09f;
                        int tongue = 22 - (int)(7 * u);
                        FxLayers.Light(o, c.Main, 34, 0.8f * (1 - u * 0.6f), tipX, tipY, 2);
                        Put(o, FxShape.Streak, c.Main, tongue, u < 0.6f ? 3 : 2, tipX + dx * tongue / 2, tipY + dy * tongue / 2, 1 - u * u * 0.4f, face);
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Streak, c.Main, 11, 2, tipX + Cos(face + side * 38) * 7, tipY + Sin(face + side * 38) * 7, 1 - u, face + side * 38);
                        Put(o, FxShape.Glint, c.Main, 15 - (int)(5 * u), u < 0.5f ? 2 : 1, tipX, tipY);
                    }
                    FxLayers.Embers(o, c.Main, 5, t, 0, 20, seed, tipX, tipY, 30, face, 0.18f);
                    Puffs(o, FxRamp.Smoke, 3, t, 0.04f, 0.42f, 1, 6, seed, 5, 0.5f, tipX + dx * 4, tipY + dy * 4, 8);
                    return 0.45f;
                }
                case MarkAim:
                {
                    // Aiming: a sight on the ground round the feet closing until the shot, ticks running in with it, and a
                    // glint at the sights as it is ready. Span is how long the aim takes, Mark 1 for the great shot.
                    float span = Math.Max(0.1f, c.Span), u = U(t, 0, span), wide = c.Mark > 0 ? 58 : 40;
                    float far = wide - (wide - 16) * Out(u);
                    Put(o, FxShape.Reticle, c.Main, SkillFxArt.Even(far), 0, 0, 0, 0.35f + 0.5f * u, 0, true);
                    if (c.Mark > 0) Put(o, FxShape.Broken, c.Main, SkillFxArt.Even(far * 1.3f), SkillFxArt.BrokenFrame(1, 8, (int)(t * 14) & 7), 0, 0, 0.5f * u, 0, true);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 45 + i * 90, at = far * 0.5f + 5 * Frac(t * 4);
                        Put(o, FxShape.Streak, c.Main, 5, 1, Cos(a) * at, Sin(a) * at * 0.7f, 0.6f * u, a + 180, true);
                    }
                    if (u > 0.72f) Put(o, FxShape.Glint, c.Main, 5 + (int)(8 * U(u, 0.72f, 1)), 1, 0, Body + 5, U(u, 0.72f, 0.85f));
                    return span;
                }
                case MarkHot:
                {
                    // Hot rounds left in the drum: small brass standing in a row over the head, each with its glow.
                    int left = (int)c.Length;
                    for (int i = 0; i < left; i++)
                    {
                        float x = (i - (left - 1) / 2f) * 4;
                        Put(o, FxShape.Dot, FxRamp.Gold, 2, 1, x, 1, 1);
                        Put(o, FxShape.Dot, c.Main, 2, 2, x, 3, 1);
                        if ((seed + i) % 3 == 0) Put(o, FxShape.Dot, c.Main, 1, 3, x, 5 + 6 * t, 0.8f);
                    }
                    return MarkBeatSeconds;
                }
                case MarkFuse:
                {
                    // A keg's fuse: a spitting spark where it burns, smoke off it, and how far the blast will reach as a
                    // broken ring, quicker and brighter in its last second (Mark 1).
                    float x = c.MarkX, y = c.MarkY;
                    bool last = c.Mark > 0;
                    int beat = (int)(t * 20);
                    Put(o, FxShape.Glint, c.Main, 5 + (beat + seed & 1) * 2, beat % 3 == 0 ? 2 : 1, x, y);
                    FxLayers.Light(o, c.Main, last ? 22 : 14, 0.35f + 0.2f * Sin(t * 1400), x, y, 2);
                    for (int i = 0; i < 4; i++)
                    {
                        float u = Frac(t * 3.4f + i * 0.25f), a = Rnd(seed, i + (int)(t * 3.4f + i * 0.25f) * 7, 1) * 360;
                        Put(o, FxShape.Ember, c.Main, 3, u < 0.5f ? 0 : 1, x + Cos(a) * 8 * u, y + Sin(a) * 6 * u + 3 * u, 1 - u, a);
                    }
                    Puffs(o, FxRamp.Smoke, 2, t, 0, MarkSeconds, 1, 4, seed, 3, 0.4f, x, y + 3, 9);
                    if (R > 0) Put(o, FxShape.Broken, c.Main, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(1, 6, (int)(t * (last ? 12 : 4)) & 7), 0, 0, last ? 0.65f : 0.3f, 0, true);
                    return MarkSeconds;
                }
                case MarkVenom:
                    // Poison off a fence's points: drops running down along its line and a thin mist at its foot.
                    for (int i = 0; i < 6; i++)
                    {
                        float along = (i + Rnd(seed, i, 1)) / 6 * c.Length, u = Frac(t * 1.3f + Rnd(seed, i, 3));
                        Put(o, FxShape.Dot, FxRamp.Leaf, u < 0.7f ? 2 : 1, 2, dx * along, dy * along + 13 * (1 - u * u), 0.9f * (1 - u * 0.5f));
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float along = (i + 0.5f) / 3 * c.Length, u = U(t, 0, MarkSeconds);
                        Put(o, FxShape.Smoke, FxRamp.Leaf, 12, (int)(u * 3.9f), dx * along + 4 * u, dy * along + 3, 0.3f * Sin(u * 180), 0, true);
                    }
                    return MarkSeconds;
                case MarkBell:
                    // The decoy's bell: swung, a ring of its sound over the ground, straw shaken loose.
                    Put(o, FxShape.Glint, FxRamp.Gold, 7, 1, 0, 16, 1 - U(t, 0, 0.16f));
                    Sound(o, c.Main, t, 0, Math.Max(18, R), 0.6f);
                    Sound(o, c.Main, t, 0.18f, Math.Max(18, R) * 0.8f, 0.4f);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 1, 1, 4, t, 0.02f, 0.5f, 2, 9, seed, 6, -8, 0, 13);
                    return 0.65f;
                case MarkSet:
                    // A thing set down: dust pushed out from under it.
                    Puffs(o, FxRamp.Dust, 5, t, 0, 0.32f, 2, Math.Max(8, R), seed, 5, 0.6f, 0, 1, 2);
                    Put(o, FxShape.Edge, FxRamp.Dust, SkillFxArt.Even(2 * Math.Max(8, R) * (0.4f + 0.6f * Out(U(t, 0, 0.18f)))), 1, 0, 0, 0.6f * (1 - U(t, 0.02f, 0.2f)), 0, true);
                    return 0.35f;
                case MarkCaught:
                {
                    // Caught: iron teeth closed round its feet, the chain pulling taut, and a notch over it opening and
                    // closing (everyone hurts it the more).
                    float at = Math.Max(6, R), beat = Frac(t * 2);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = 15 + i * 30, x = Cos(a) * at, y = -Sin(a) * at * 0.45f;
                        Put(o, FxShape.Shard, FxRamp.Steel, 6, 0, x, y + 2, 0.95f, 90 + (90 - a) * -0.35f);
                    }
                    Put(o, FxShape.Broken, c.Main, SkillFxArt.Even(at * 2 + 4), SkillFxArt.BrokenFrame(2, 4, (int)(t * 3) & 7), 0, 0, 0.6f, 0, true);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float gap = 7 - 3 * Out(Math.Min(1, beat * 2));
                        Put(o, FxShape.Shard, c.Main, 7, 0, side * gap, c.MarkY + 3, 0.95f, side > 0 ? 180 : 0);
                    }
                    if (beat < 0.3f) Put(o, FxShape.Glint, c.Main, 7, 0, 0, c.MarkY + 3, 1 - beat / 0.3f);
                    return MarkSeconds;
                }
                case MarkHuntField:
                {
                    // The hunting ground while it stands: its rim staked and roped, tracks going round inside it, and iron
                    // catching the light here and there.
                    float turn = t * 20;
                    Put(o, FxShape.Broken, c.Main, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(2, 8, (int)(t * 3) & 7), 0, 0, 0.7f, 0, true);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 36 + 9;
                        Put(o, FxShape.Shard, c.Main, 9, 0, Cos(a) * R, Sin(a) * R + 4, 0.85f, 90);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float a = Rnd(seed, i, 1) * 360, far = R * (0.25f + 0.6f * Rnd(seed, i, 2)), from = Rnd(seed, i, 3) * 0.6f;
                        if (In(t, from, from + 0.35f)) Put(o, FxShape.Glint, FxRamp.Steel, 9, 1, Cos(a) * far, Sin(a) * far, 1 - U(t, from, from + 0.35f), 0, true);
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        float a = turn + i * 72 + 360 * Rnd(7, i, 1);
                        Put(o, Sg, c.Main, 1, SkillFxArt.SignStep, Cos(a) * R * 0.62f, Sin(a) * R * 0.62f, 0.5f * Sin(U(t, 0, MarkSeconds) * 180), a, true);
                    }
                    return MarkSeconds;
                }
                case MarkDrive:
                {
                    // The drive while it runs: dust and streaks pressing in from its edge toward the jaws in the middle.
                    Put(o, FxShape.Broken, c.Main, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(2, 6, (int)(t * 8) & 7), 0, 0, 0.45f, 0, true);
                    for (int i = 0; i < 14; i++)
                    {
                        float u = Frac(t * 1.6f + Rnd(seed, i, 1)), a = Rnd(seed, i, 2) * 360, far = R * (1 - 0.75f * u);
                        Put(o, FxShape.Streak, i % 3 == 0 ? c.Main : FxRamp.Dust, 12 + (int)(8 * u), 2, Cos(a) * far, Sin(a) * far, 0.8f * Sin(u * 180), a + 180, true);
                    }
                    Puffs(o, FxRamp.Dust, 8, t, 0, MarkSeconds, R * 0.9f, R * 0.35f, seed, 9, 0.4f, 0, 3, 3);
                    return MarkSeconds;
                }
            }
            return 0;
        }
    }
}
