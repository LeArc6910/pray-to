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
            "beast_call", "phantom_call", "swap", "wild", "command", "phantom_king", "spirit_legion",
        };

        static bool IsCall(string skill) => Calls.Contains(skill);

        // Where a called beast or phantom shows itself: beside the caster, so nothing is drawn over them.
        const float SideX = -22, SideY = 2;

        static float CallCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            int seed = c.Seed;
            const float A = Lead;
            switch (skill)
            {
                case "beast_call":
                {
                    // 마수 부르기: the beast breaks out of the earth beside the caster. The floor there darkens and
                    // splits, rubble and dust are thrown up, a brown shape leaps out and lands, three claws rake the
                    // air and a howl rings out over it.
                    const float X = SideX, Y = SideY;
                    Gather(o, FxRamp.Dust, t, A, 14, 5, seed, X, Y + 2);
                    if (In(t, 0, 0.5f)) Put(o, FxShape.Shadow, FxRamp.Dust, 24, 0, X, Y, 0.8f * U(t, 0, A) * (1 - U(t, 0.3f, 0.5f)), 0, true);
                    FxLayers.Splits(o, FxRamp.Sand, 5, t, A, 0.75f, 15, seed, X, Y);
                    FxLayers.Shock(o, FxRamp.Sand, t, A, 13, X, Y, 0.26f, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 6, t, A, 13, seed, X, Y + 2);
                    if (In(t, A, 0.55f))
                    {
                        float u = U(t, A, 0.55f);
                        for (int i = 0; i < 4; i++)
                        {
                            float angle = 110 + i * 50, far = 5 + 9 * Out(u);
                            Put(o, FxShape.Smoke, FxRamp.Dust, 9, Math.Min(3, (int)(u * 4)), X + Cos(angle) * far, Y + 1 + Math.Abs(Sin(angle)) * far * 0.4f + 5 * u, 0.85f * (1 - u * u));
                        }
                    }
                    // The leap: up out of the ground and down again a step further out.
                    if (In(t, A, 0.42f))
                    {
                        float u = U(t, A, 0.42f), x = X - 8 * u, y = Y + 44 * u * (1 - u) + 4 * u;
                        float slope = (float)Math.Atan2(44 * (1 - 2 * u) + 4, -8) * Deg;
                        Put(o, FxShape.Wisp, FxRamp.Sand, 9, (int)(t * 12), x, y, u < 0.8f ? 1 : 1 - U(u, 0.8f, 1), slope);
                    }
                    // Three claws, raked down one after another, on the far side of the hole.
                    for (int i = 0; i < 3; i++)
                    {
                        float from = 0.2f + i * 0.03f;
                        if (!In(t, from, from + 0.3f)) continue;
                        float u = U(t, from, from + 0.1f), fade = 1 - U(t, from + 0.14f, from + 0.3f);
                        float cx = X - 16 + i * 5, top = Y + 24, length = 16 * Out(u);
                        Put(o, FxShape.Streak, FxRamp.Sand, SkillFxArt.Step4(Math.Max(4, length)), fade > 0.6f ? 3 : 1, cx - length * 0.2f, top - length * 0.45f, fade, -114);
                    }
                    // The howl: rings going up and widening from where it lands.
                    for (int i = 0; i < 2; i++)
                    {
                        float from = 0.42f + i * 0.1f;
                        if (!In(t, from, from + 0.3f)) continue;
                        float u = U(t, from, from + 0.3f);
                        Put(o, FxShape.Edge, FxRamp.Sand, SkillFxArt.Step4(8 + 14 * Out(u)), 1, X - 8, Y + 10 + 12 * u, 0.9f * (1 - u));
                    }
                    FxLayers.Embers(o, FxRamp.Sand, 5, t, 0.42f, 12, seed, X - 8, Y + 4, life: 0.24f);
                    if (In(t, A, 0.7f)) FxLayers.Light(o, FxRamp.Sand, 30, 0.6f * U(t, A, A + 0.06f) * (1 - U(t, 0.4f, 0.7f)), X, Y + 2);
                    return 0.85f;
                }
                case "phantom_call":
                {
                    // 환수 부르기: a tear opens in the air beside the caster and the phantom comes down through it. A
                    // violet seam splits open high up, the phantom drops out of it trailing motes, and where it stops
                    // a ring bursts and its mark turns on the floor.
                    const float X = SideX, Y = SideY, High = 40;
                    // The seam: a glint, then two edges parting.
                    if (In(t, 0, 0.5f))
                    {
                        float open = Out(U(t, 0.04f, 0.2f)), shut = 1 - U(t, 0.36f, 0.5f);
                        Put(o, FxShape.Glint, FxRamp.Violet, 9, t < A ? 1 : 2, X, Y + High, shut);
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Streak, FxRamp.Violet, 16, 2, X + side * (1 + 4 * open * shut), Y + High, shut, side > 0 ? 90 : -90);
                    }
                    Gather(o, FxRamp.Violet, t, A, 12, 5, seed, X, Y + High);
                    // The floor under it darkens and takes its mark.
                    if (In(t, 0.06f, 0.9f))
                    {
                        float alpha = 0.85f * U(t, 0.06f, 0.2f) * (1 - U(t, 0.6f, 0.9f));
                        Put(o, FxShape.Shadow, FxRamp.Violet, 20, 0, X, Y, alpha * 0.7f, 0, true);
                        Put(o, FxShape.Rune, FxRamp.Violet, 28, 15 - (int)(t * 12) % 16, X, Y, alpha, 0, true);
                    }
                    // The fall, head first, and motes shed on the way.
                    if (In(t, A, 0.42f))
                    {
                        float u = U(t, A, 0.42f), y = Y + High - (High - 10) * u * u;
                        Put(o, FxShape.Wisp, FxRamp.Violet, 9, (int)(t * 12), X, y, 1, -90);
                        for (int i = 1; i <= 3; i++)
                        {
                            float back = Math.Max(0, u - i * 0.12f);
                            Put(o, FxShape.Dot, FxRamp.Violet, 2, i, X + (i - 2) * 2, Y + High - (High - 10) * back * back + 4, 0.8f - i * 0.2f);
                        }
                    }
                    // It stops over the mark: a ball, a ring, sparks, and motes sinking after it.
                    FxLayers.Ball(o, FxRamp.Violet, t, 0.4f, 7, seed, X, Y + 10);
                    Ring(o, FxRamp.Violet, t, 0.4f, 13, 2, 0.1f, 0.28f, X, Y + 10);
                    FxLayers.Shock(o, FxRamp.Violet, t, 0.4f, 14, X, Y, 0.3f, true);
                    FxLayers.Embers(o, FxRamp.Violet, 6, t, 0.4f, 14, seed, X, Y + 10, life: 0.26f);
                    Float(o, FxShape.Dot, FxRamp.Violet, 1, 2, 6, t, 0.2f, 0.85f, 9, -14, seed, X, Y + 30);
                    if (In(t, 0, 0.8f)) FxLayers.Light(o, FxRamp.Violet, 32, 0.65f * U(t, 0, A) * (1 - U(t, 0.5f, 0.8f)), X, Y + 8);
                    return 0.9f;
                }
                case "phantom_king":
                {
                    // 환수왕: the king comes down in a pillar of light beside the caster. A wide mark and a broken ring
                    // turn on the floor, beams fall from above, a crown of gold glints rides down over the king, and
                    // the landing throws a wave out to the true reach.
                    const float X = -26, Y = SideY, Land = 0.46f;
                    Gather(o, FxRamp.Gold, t, A, 22, 7, seed, X, Y + 14);
                    if (In(t, 0.04f, 1.05f))
                    {
                        float alpha = 0.9f * U(t, 0.04f, 0.16f) * (1 - U(t, 0.75f, 1.05f));
                        Put(o, FxShape.Wash, FxRamp.Violet, 40, seed & 3, X, Y, alpha, 0, true);
                        Put(o, FxShape.Rune, FxRamp.Violet, 40, (int)(t * 16) % 16, X, Y, alpha, 0, true);
                        Put(o, FxShape.Broken, FxRamp.Gold, 48, SkillFxArt.BrokenFrame(1, 6, (int)(t * 10)), X, Y, alpha, 0, true);
                    }
                    // The pillar: beams from high above, laid end to end, flickering out after the landing.
                    if (In(t, A, 0.7f))
                    {
                        float alpha = U(t, A, A + 0.06f) * (1 - U(t, 0.5f, 0.7f));
                        int thick = t < Land ? 10 : 6;
                        for (int i = 0; i < 2; i++) Put(o, FxShape.Beam, FxRamp.Violet, thick, (int)(t * 16) & 3, X, Y + 16 + i * 32, alpha, 90);
                    }
                    // The king, and the crown's three points over it, coming down.
                    if (In(t, A, Land + 0.2f))
                    {
                        float u = Out(U(t, A, Land)), y = Y + 56 - 42 * u, gone = 1 - U(t, Land + 0.06f, Land + 0.2f);
                        Put(o, FxShape.Wisp, FxRamp.Violet, 13, (int)(t * 12), X, y, gone, -90);
                        for (int i = -1; i <= 1; i++) Put(o, FxShape.Glint, FxRamp.Gold, i == 0 ? 7 : 5, 1, X + i * 6, y + 12 + (i == 0 ? 2 : 0), gone);
                    }
                    // The landing: the wave to the true reach, a ball, a shock on the floor, gold sparks.
                    FxLayers.Ball(o, FxRamp.Violet, t, Land, 12, seed, X, Y + 10);
                    Ring(o, FxRamp.Violet, t, Land, R, 3, 0.2f, 0.4f, X, Y, true);
                    FxLayers.Shock(o, FxRamp.Violet, t, Land, Math.Min(R, 70) / 1.4f, X, Y, 0.34f, true);
                    Ring(o, FxRamp.Gold, t, Land + 0.04f, 22, 2, 0.12f, 0.3f, X, Y, true);
                    FxLayers.Embers(o, FxRamp.Gold, 9, t, Land, 22, seed, X, Y + 10, life: 0.32f);
                    Float(o, FxShape.Glint, FxRamp.Gold, 3, 0, 6, t, Land, 1.1f, 20, 18, seed, X, Y + 4);
                    if (In(t, Land, Land + 0.08f)) FxLayers.Light(o, FxRamp.Violet, 80, 1, X, Y + 6, 3);
                    if (In(t, 0, 1.05f)) FxLayers.Light(o, FxRamp.Violet, 56, 0.75f * U(t, 0, A) * (1 - U(t, 0.7f, 1.05f)), X, Y + 8);
                    return 1.1f;
                }
                case "spirit_legion":
                {
                    // 정령 군세: rank after rank of spirits pours out ahead of the caster across the half circle they
                    // sweep. Each rank is an arc of wisps running out to the true reach;
                    // nothing is drawn behind the caster or over them.
                    Gather(o, FxRamp.Spirit, t, A, 18, 6, seed);
                    const int Ranks = 4, Row = 8;
                    for (int rank = 0; rank < Ranks; rank++)
                    {
                        float from = A + rank * 0.2f, life = 0.42f;
                        if (!In(t, from, from + life)) continue;
                        float u = (t - from) / life, far = 16 + (R - 16) * Out(u), alpha = u < 0.7f ? 1 : 1 - U(u, 0.7f, 1);
                        for (int i = 0; i < Row; i++)
                        {
                            float angle = face - 84 + (i + 0.5f * (rank & 1) + 0.25f) * 168f / Row;
                            float wobble = 3 * Sin(t * 900 + i * 70 + rank * 40);
                            Put(o, FxShape.Wisp, FxRamp.Spirit, (i + rank) % 3 == 0 ? 7 : 5, (int)(t * 12) + i, Cos(angle) * (far + wobble), Body - 4 + Sin(angle) * (far + wobble), alpha, angle);
                        }
                    }
                    // The edge of the half circle, and the floor ahead in the spirits' light.
                    if (In(t, A, 1.1f))
                    {
                        float alpha = U(t, A, A + 0.15f) * (1 - U(t, 0.85f, 1.1f));
                        for (int i = 0; i < 11; i++)
                        {
                            float angle = face - 90 + i * 18;
                            Put(o, FxShape.Streak, FxRamp.Spirit, 12, 1, Cos(angle) * R, Sin(angle) * R, 0.8f * alpha, angle + 90 + ((int)(t * 10) & 1) * 180, true);
                        }
                        FxLayers.Light(o, FxRamp.Spirit, R * 1.2f, 0.7f * alpha, Cos(face) * R * 0.45f, Sin(face) * R * 0.45f);
                    }
                    FxLayers.Embers(o, FxRamp.Spirit, 8, t, 0.9f, R * 0.5f, seed, Cos(face) * R * 0.6f, Body + Sin(face) * R * 0.6f, life: 0.3f);
                    return 1.2f;
                }
                case "swap":
                {
                    // 자리 바꾸기: two shapes change places round the middle. Two arcs wheel half a turn, a wisp on
                    // each crossing to where the other was; then the slowing ring opens on the floor to the true reach.
                    const float turn = 0.26f;
                    float spin = 200 * Out(U(t, 0, turn)), wide = Math.Min(R * 0.7f, 20);
                    if (In(t, 0, turn + 0.14f))
                    {
                        float alpha = 1 - U(t, turn, turn + 0.14f);
                        for (int i = 0; i < 2; i++)
                        {
                            float angle = face + i * 180 - spin;
                            Put(o, FxShape.Crescent, i == 0 ? FxRamp.Spirit : FxRamp.Steel, SkillFxArt.Step4(wide), 110, 0, Body - 4, alpha, angle - 50);
                            Put(o, FxShape.Wisp, i == 0 ? FxRamp.Spirit : FxRamp.Steel, 7, (int)(t * 12) + i, Cos(angle) * wide, Body - 4 + Sin(angle) * wide * 0.8f, alpha, angle - 90);
                        }
                    }
                    // Where each was, a pale ring left behind.
                    for (int i = 0; i < 2; i++) Ring(o, i == 0 ? FxRamp.Spirit : FxRamp.Steel, t, 0.02f, 6, 1, 0.06f, 0.22f, Cos(face + i * 180) * wide, Body - 4 + Sin(face + i * 180) * wide * 0.8f);
                    // The slow: the floor takes the spirits' colour inside a ring of dashes.
                    if (In(t, turn, 0.8f))
                    {
                        float alpha = 0.85f * U(t, turn, turn + 0.08f) * (1 - U(t, 0.55f, 0.8f));
                        Put(o, FxShape.Wash, FxRamp.Spirit, SkillFxArt.Step4(2 * R), seed & 3, 0, 0, alpha, 0, true);
                        Put(o, FxShape.Dashes, FxRamp.Spirit, SkillFxArt.Step4(2 * R), (int)(t * 8) & 1, 0, 0, alpha, 0, true);
                    }
                    Ring(o, FxRamp.Spirit, t, turn, R, 2, 0.12f, 0.3f, ground: true);
                    FxLayers.Embers(o, FxRamp.Spirit, 6, t, turn, R * 0.8f, seed, 0, 2, life: 0.26f);
                    Float(o, FxShape.Dot, FxRamp.Spirit, 1, 2, 6, t, turn, 0.8f, R * 0.8f, 10, seed);
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, FxRamp.Spirit, R * 1.5f, 0.6f * (1 - U(t, 0.35f, 0.7f)));
                    return 0.8f;
                }
                case "command":
                {
                    // 군주의 명령: the order is given and the summons fall on the spot. A gold mark closes on the
                    // floor, six arrowheads run in from all round to its middle, and where they meet the blow lands:
                    // a glint, a shock and the ring at the true reach.
                    const float strike = 0.3f;
                    if (In(t, 0, 0.6f))
                    {
                        float close = Out(U(t, 0, strike)), alpha = U(t, 0, 0.05f) * (1 - U(t, 0.4f, 0.6f));
                        Put(o, FxShape.Reticle, FxRamp.Gold, SkillFxArt.Step4(2 * R * (1.6f - 0.6f * close)), 0, 0, 0, alpha, 45 * close, true);
                    }
                    if (In(t, 0.04f, strike + 0.04f))
                    {
                        float u = U(t, 0.04f, strike), far = R * 2.2f - (R * 2.2f - 5) * u * u;
                        for (int i = 0; i < 6; i++)
                        {
                            float angle = i * 60 + 30;
                            float x = Cos(angle) * far, y = Sin(angle) * far * 0.85f + 3;
                            Put(o, FxShape.Wisp, i % 3 == 0 ? FxRamp.Sand : i % 3 == 1 ? FxRamp.Violet : FxRamp.Spirit, 5, (int)(t * 12) + i, x, y, 0.4f + 0.6f * u, angle + 180);
                            if (u < 0.75f) Put(o, FxShape.Arrow, FxRamp.Gold, 8, 0, Cos(angle) * (far - 9), Sin(angle) * (far - 9) * 0.85f + 3, 0.9f, angle + 180);
                        }
                    }
                    if (In(t, strike, strike + 0.16f)) Put(o, FxShape.Glint, FxRamp.Gold, 13, 2, 0, 4, 1 - U(t, strike + 0.06f, strike + 0.16f));
                    FxLayers.Shock(o, FxRamp.Gold, t, strike, R / 1.3f, 0, 0, 0.3f, true);
                    Ring(o, FxRamp.Gold, t, strike, R, 3, 0.12f, 0.34f, ground: true);
                    FxLayers.Embers(o, FxRamp.Gold, 9, t, strike, R * 0.9f, seed, 0, 3, life: 0.3f);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 1, 2, 8, t, strike, 0.3f, 3, R, seed, cy: 3);
                    if (In(t, strike, strike + 0.07f)) FxLayers.Light(o, FxRamp.Gold, R * 1.8f, 1, 0, 0, 3);
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, FxRamp.Gold, R * 1.6f, 0.6f * U(t, 0, 0.1f) * (1 - U(t, 0.4f, 0.7f)));
                    return 0.75f;
                }
                case "wild":
                {
                    // 야성: the summons are roused. A hot ring breaks round the caster's feet and runs out along the
                    // floor; at each summon claws rake, sparks fly and marks of haste climb.
                    int summons = c.Points == null ? 0 : c.Points.Length / 2;
                    if (In(t, 0, 0.5f)) Put(o, FxShape.Broken, FxRamp.Fire, 28, SkillFxArt.BrokenFrame(1, 6, (int)(t * 20)), 0, 0, U(t, 0, 0.06f) * (1 - U(t, 0.3f, 0.5f)), 0, true);
                    Ring(o, FxRamp.Fire, t, A, 22, 2, 0.14f, 0.3f, ground: true);
                    // Haste: streaks climbing on either side of the caster, never over them.
                    for (int i = 0; i < 6; i++)
                    {
                        float from = A + i * 0.04f;
                        if (!In(t, from, from + 0.24f)) continue;
                        float u = U(t, from, from + 0.24f), x = (i % 2 == 0 ? -1 : 1) * (11 + i / 2 * 3);
                        Put(o, FxShape.Streak, FxRamp.Fire, 8, 1, x, 2 + 22 * u, 1 - u, 90);
                    }
                    for (int i = 0; i < summons; i++)
                    {
                        float px = c.Points[i * 2], py = c.Points[i * 2 + 1];
                        float angle = (float)Math.Atan2(py, px) * Deg;
                        // The rousing runs out along the floor to it.
                        if (In(t, A, 0.3f))
                        {
                            float u = Out(U(t, A, 0.3f));
                            Put(o, FxShape.Ember, FxRamp.Fire, 8, 0, px * u, py * u + 2, 1, angle);
                        }
                        // Claws across it, then sparks and a mark of haste over it.
                        for (int k = 0; k < 3; k++)
                        {
                            float from = 0.28f + k * 0.025f;
                            if (!In(t, from, from + 0.24f)) continue;
                            float fade = 1 - U(t, from + 0.1f, from + 0.24f), length = 12 * Out(U(t, from, from + 0.08f));
                            Put(o, FxShape.Streak, FxRamp.Fire, SkillFxArt.Step4(Math.Max(4, length)), fade > 0.6f ? 2 : 1, px - 5 + k * 4 - length * 0.15f, py + Body + 12 - length * 0.45f, fade, -110);
                        }
                        Ring(o, FxRamp.Fire, t, 0.28f, 9, 1, 0.08f, 0.24f, px, py, true);
                        if (In(t, 0.34f, 0.7f))
                        {
                            float u = U(t, 0.34f, 0.7f);
                            Put(o, FxShape.Arrow, FxRamp.Fire, 8, 0, px + 8, py + Body + 4 + 10 * Out(u), 1 - u * u, 90);
                        }
                        FxLayers.Embers(o, FxRamp.Fire, 3, t, 0.3f, 9, seed + i, px, py + Body, life: 0.22f);
                    }
                    Float(o, FxShape.Dot, FxRamp.Fire, 1, 2, 5, t, 0.2f, 0.7f, 14, 12, seed);
                    if (In(t, 0, 0.55f)) FxLayers.Light(o, FxRamp.Fire, 34, 0.55f * U(t, 0, A) * (1 - U(t, 0.3f, 0.55f)));
                    return 0.75f;
                }
            }
            return 0;
        }
    }
}
