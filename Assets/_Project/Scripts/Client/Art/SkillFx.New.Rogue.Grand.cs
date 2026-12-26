using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the rogue's effects (Docs/PlayerMotion.md 4): laid before the small cuts, so what is fine is seen
    // over what is wide. The dark comes first and is the colour of everything; what moves in it is a hooded shadow and its
    // two blades, and what they leave is a pair of cuts right across. Nothing here glows for long: it is there, whole, and
    // then it is in slices.
    static partial class SkillFx
    {
        // ---- the class's great pieces ----

        static void RogueShaded(List<FxStamp> o, uint tint)
        {
            if (o.Count == 0) return;
            var last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        static void RoguePiece(List<FxStamp> o, FxRamp ramp, int kind, int one, int worn, float size, float x, float y, float alpha, float angle = 0, bool ground = true) =>
            Put(o, FxShape.OfRogue, ramp, SkillFxArt.Wide(size), SkillFxArt.RogueFrame(kind, one, worn), x, y, alpha, angle, ground);

        // The pair of cuts, right across: whole at once and white, then violet, then rags of itself.
        static void RogueGreatCut(List<FxStamp> o, FxRamp ramp, float t, float from, float x, float y, float angle, float length, int seed, float life = 0.34f, bool ground = true, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float age = t - from, u = age / life;
            int worn = u < 0.36f ? 0 : u < 0.54f ? 1 : u < 0.76f ? 2 : 3;
            RoguePiece(o, ramp, SkillFxArt.RogueGash, seed & 3, worn, length * (age < 0.025f ? 0.6f : 1), x, y, alpha * (u < 0.7f ? 1 : 0.75f), angle, ground);
        }

        // Two of them crossed, the second off the beat.
        static void RogueGreatCross(List<FxStamp> o, FxRamp ramp, float t, float from, float x, float y, float lean, float length, int seed, float life = 0.38f, bool ground = true, float alpha = 1)
        {
            RogueGreatCut(o, ramp, t, from, x, y, 34 + lean, length, seed, life, ground, alpha);
            RogueGreatCut(o, ramp, t, from + RogueOff, x, y, 146 + lean, length, seed + 1, life, ground, alpha);
        }

        // The wheel of slices, thrown open to its reach (start under 1) or drawn in to a point (start over 1), turning as it goes.
        static void RogueWheelOut(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x, float y, int seed, float start = 0.25f, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, k = Out(Math.Min(1, u * 1.4f));
            int worn = u < 0.45f ? 0 : u < 0.65f ? 1 : u < 0.84f ? 2 : 3;
            RoguePiece(o, ramp, SkillFxArt.RogueWheel, seed & 1, worn, 2 * R * (start + (1 - start) * k), x, y, alpha * (u < 0.65f ? 1 : 0.8f), -70 * k, ground);
        }

        // Shadow spilt on the floor: out at once, lying there with its fingers feeling about, and drawn back in at the end.
        static void RogueSpillOut(List<FxStamp> o, FxRamp ramp, float t, float from, float until, float width, float x, float y, int seed, float alpha = 1)
        {
            if (!In(t, from, until)) return;
            float left = U(until - t, 0, Math.Min(0.35f, (until - from) * 0.5f)), open = Out(U(t, from, from + 0.14f)) * (0.7f + 0.3f * left);
            int worn = left > 0.99f ? 0 : left > 0.6f ? 1 : left > 0.3f ? 2 : 3;
            RoguePiece(o, ramp, SkillFxArt.RogueSpill, seed + (int)(t * 6), worn, width * (0.3f + 0.7f * open), x, y, alpha);
        }

        // The hooded shadow, with its eyes at a height over the floor: out of slices, whole, and to slices again.
        static void RogueHoodUp(List<FxStamp> o, float t, float from, float until, float wide, float x, float eyes, int pose, bool blind = false, float alpha = 1, float comes = 0.12f, float goes = 0.32f, FxRamp ramp = FxRamp.Shade)
        {
            if (!In(t, from, until)) return;
            float came = U(t, from, from + comes), left = U(until - t, 0, goes);
            int worn = Math.Max((int)((1 - came) * 3.9f), (int)((1 - left) * 3.9f)), size = SkillFxArt.Wide(wide);
            // A slice out of place on its way in and out.
            float slip = worn == 0 ? 0 : ((int)(t * 30) & 1) == 0 ? worn : -worn;
            if (SkillFxArt.RoguePainted)
            {
                // The painted one: its cloth blown about. Its face is the thing: as large as the view holds, hood to daggers, and no larger.
                int frame = SkillFxArt.RogueFrame(SkillFxArt.RogueHood, pose + (blind ? SkillFxArt.HoodBlind : 0), worn) + (((int)(t * 7) & 1) != 0 ? SkillFxArt.RogueBlown : 0);
                Put(o, FxShape.OfRogue, ramp, size, frame, x + slip, eyes - size * SkillFxArt.RogueHoodEyes, alpha * (0.55f + 0.45f * Math.Min(came, left)), 0, true);
                RogueShaded(o, 0xD6D8EA);
                return;
            }
            RoguePiece(o, ramp, SkillFxArt.RogueHood, pose + (blind ? SkillFxArt.HoodBlind : 0), worn, size, x + slip, eyes - size * 0.184f, alpha * (0.55f + 0.45f * Math.Min(came, left)));
            // What it holds is behind whoever stands before it: no brighter than they are.
            if (pose != SkillFxArt.HoodLooms) RogueShaded(o, 0xB4B8D2);
        }

        // What a measure of the hooded one is: as it was drawn, and painted, when its hood and its daggers are both to be in view.
        static float RogueTall(float drawn, float painted) => SkillFxArt.RoguePainted ? painted : drawn;

        // Its eyes with nothing round them: a line, open, a line.
        static void RogueGreatEyes(List<FxStamp> o, float t, float from, float until, float wide, float x, float y, bool ground = true, float alpha = 1)
        {
            if (!In(t, from, until)) return;
            int one = t < from + 0.03f || t > until - 0.03f ? 2 : t < from + 0.06f || t > until - 0.06f ? 1 : 0;
            RoguePiece(o, Dusk, SkillFxArt.RogueStare, one, 0, wide, x, y, alpha, 0, ground);
        }

        // One of its blades, its point the way of angle and its middle here.
        static void RogueBlade(List<FxStamp> o, FxRamp ramp, float length, float x, float y, float angle, int worn = 0, float alpha = 1, bool ground = true, uint tint = 0xB4BED2)
        {
            int before = o.Count;
            RoguePiece(o, ramp, SkillFxArt.RogueKnife, 0, worn, length, x, y, alpha, angle, ground);
            if (o.Count > before) RogueShaded(o, tint);
        }

        // ---- a skill's great layer, and how long it goes on ----

        static float RogueGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, R = c.Radius, ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            switch (skill)
            {
                case "vital_stab":
                {
                    const float tear = 0.2f;
                    float tx = dx * (R - 2), ty = RogueLow + dy * (R - 2);
                    Aura(o, Dusk, 144, tx * 0.6f, 0, 0.9f * U(t, 0, 0.04f) * (1 - U(t, 0.3f, 0.6f)), true, true);
                    RogueSpillOut(o, Dusk, t, 0, 0.68f, 96, 0, -1, seed);
                    // Straight in, and then the wound turned over.
                    RogueGreatCut(o, Dusk, t, 0.03f, tx * 0.9f, ty, face, 224, seed, 0.26f);
                    RogueWheelOut(o, Dusk, t, 0.06f, 0.3f, 34, tx, ty, seed);
                    Flare(o, Dusk, t, 0.05f, 0.2f, 104, tx, ty, seed, 1, true);
                    RogueGreatCut(o, Dusk, t, tear, tx, ty, face + 72, 224, seed + 1, 0.4f);
                    Flare(o, Dusk, t, tear, 0.2f, 144, tx, ty, seed + 1, 1, true);
                    Spray(o, Gore, SkillFxArt.Outward, t, tear, 0.36f, 88, tx, ty, seed, 0.9f);
                    return 0.7f;
                }
                case "stealth":
                {
                    Aura(o, Dusk, 160, 0, 0, 0.9f * U(t, 0, 0.1f) * (1 - U(t, 0.4f, 0.8f)), true);
                    // The dark they stand in comes up behind them as somebody, and shuts over them.
                    RogueSpillOut(o, Dusk, t, 0, 0.86f, 144, 0, -1, seed);
                    RogueHoodUp(o, t, 0.02f, 0.6f, 144, 0, RogueTall(34, 44) - 14 * U(t, 0.24f, 0.5f), SkillFxArt.HoodLooms, false, 1, 0.12f, 0.24f);
                    RogueWheelOut(o, Dusk, t, 0, 0.3f, 22, 0, 0, seed, 3.4f);
                    RogueWheelOut(o, Dusk, t, 0.26f, 0.42f, 62, 0, 0, seed + 1);
                    Flare(o, Dusk, t, 0.25f, 0.24f, 160, 0, Body, seed, 1, true);
                    // Shut with one stroke, level, right over them: and there is nobody.
                    RogueGreatCut(o, Dusk, t, 0.27f, 0, Body, 0, 224, seed, 0.34f);
                    Roller(o, Dusk, 6, t, 0.26f, 0.56f, 12, 46, 40, seed, 0, 0, 0.7f);
                    return 0.88f;
                }
                case "poison_coat":
                {
                    const float done = 0.33f;
                    Aura(o, Venom, 144, 0, 0, 0.8f * U(t, 0.06f, 0.2f) * (1 - U(t, 0.6f, 0.95f)), true, true);
                    RogueSpillOut(o, Venom, t, done, 0.98f, 128, 0, -1, seed);
                    // Two great blades of it, points down, let fall one after the other to either side of them.
                    for (int k = 0; k < 2; k++)
                    {
                        float at = 0.08f + 0.09f * k, falls = done + 0.07f * k, side = k == 0 ? -1 : 1, down = U(t, falls - 0.05f, falls + 0.02f), gone = U(t, 0.62f, 0.9f);
                        if (!In(t, at, 0.9f)) continue;
                        RogueBlade(o, Venom, 112, side * (28 - 4 * down), 62 - 24 * down * down + 3 * (1 - Out(U(t, at, at + 0.12f))), -90 + side * 8, Math.Max((int)(3.9f * gone), (int)(3.9f * (1 - U(t, at, at + 0.1f)))), 1, true, 0xC8DCB4);
                        RogueWheelOut(o, Venom, t, falls + 0.02f, 0.34f, 32, side * 24, -4, seed + k);
                        Spray(o, Venom, SkillFxArt.Outward, t, falls + 0.02f, 0.4f, 72, side * 24, -2, seed + k);
                    }
                    Flare(o, Venom, t, done + 0.08f, 0.24f, 144, 0, Body, seed, 0.9f, true);
                    Drift(o, Venom, SkillFxArt.Falling, t, 0.1f, 0.95f, 96, -30, 0, 22, 0.9f, 0.5f);
                    return 1f;
                }
                case "shadow_step":
                {
                    float L = c.Length, bx = -dx * L, by = -dy * L;
                    Aura(o, Dusk, 152, 0, 0, 0.9f * U(t, 0.04f, 0.1f) * (1 - U(t, 0.35f, 0.7f)), true, true);
                    RogueSpillOut(o, Dusk, t, 0, 0.5f, 104, bx, by - 1, seed);
                    RogueSpillOut(o, Dusk, t, 0.06f, 0.72f, 128, 0, -1, seed + 1);
                    RogueWheelOut(o, Dusk, t, 0, 0.26f, 14, bx, by, seed, 3.2f);
                    RogueGreatCut(o, Dusk, t, 0.03f, bx / 2, by / 2, face, Math.Max(96, L + 48), seed, 0.34f);
                    RogueHoodUp(o, t, 0.08f, 0.5f, 144, 0, RogueTall(34, 44), SkillFxArt.HoodFlings, false, 1, 0.08f, 0.2f);
                    RogueWheelOut(o, Dusk, t, 0.1f, 0.42f, 58, 0, 0, seed + 1);
                    Flare(o, Dusk, t, 0.1f, 0.22f, 128, 0, Body, seed, 1, true);
                    RogueGreatCross(o, Dusk, t, 0.3f, dx * 12, RogueLow + dy * 10, 0, 176, seed, 0.36f);
                    return 0.76f;
                }
                case "smoke_bomb":
                {
                    const float burst = 0.05f;
                    float wide = Math.Max(208, 3.1f * R), left = 1 - U(t, 0.85f, 1.36f);
                    Night(o, Dusk, t, 0, 0.08f, 0.7f, 0.6f, 0.4f);
                    Quake(o, t, burst, 0.2f);
                    Aura(o, Dusk, wide * 1.1f, 0, 0, 0.9f * U(t, burst, burst + 0.08f) * left, true);
                    if (In(t, burst, burst + 0.16f)) Aura(o, FxRamp.Violet, wide, 0, 0, 1 - U(t, burst + 0.06f, burst + 0.16f), true);
                    Blaze(o, Dusk, t, burst, 0.16f);
                    if (t >= burst)
                        RoguePiece(o, Dusk, SkillFxArt.RogueCoil, 0, (int)((1 - left) * 3.9f), wide * (0.45f + 0.55f * Out(U(t, burst, 0.45f))), 0, 0, 0.55f + 0.45f * left, 200 * Out(U(t, burst, 1.36f)));
                    RogueWheelOut(o, Dusk, t, burst, 0.4f, wide * 0.46f, 0, 0, seed);
                    RogueWheelOut(o, Dusk, t, burst + 0.16f, 0.46f, wide * 0.6f, 0, 0, seed + 1);
                    Flare(o, Dusk, t, burst, 0.26f, 208, 0, 2, seed, 1, true);
                    if (!SkillFxArt.RoguePainted) RogueHoodUp(o, t, 0.36f, 0.98f, 224, ax, ay + 32, SkillFxArt.HoodLooms, true, 0.9f, 0.14f, 0.3f);
                    Roller(o, FxRamp.Smoke, 9, t, burst + 0.05f, 1f, 20, wide * 0.52f, 72, seed, 0, 0, 0.8f);
                    // Somebody in it, for a look.
                    if (SkillFxArt.RoguePainted) RogueGreatEyes(o, t, 0.2f, 0.86f, 144, ax, ay + 38);
                    else RogueGreatEyes(o, t, 0.44f, 0.86f, 88, ax, ay + 32, false);
                    // And as they shut, what was in there is gone out through the side of it.
                    RogueGreatCut(o, Dusk, t, 0.86f, ax, ay + 14, 14, 352, seed, 0.4f);
                    Drift(o, Dusk, SkillFxArt.Motes, t, 0.2f, 1.36f, wide * 0.8f, 26, 0, 6, 0.8f);
                    return 1.36f;
                }
                case "fan_of_knives":
                {
                    const float life = 1f, again = 0.24f;
                    Night(o, Dusk, t, 0, 0.06f, 0.4f, 0.4f, 0.38f);
                    Tide(o, Dusk, t, 0.03f, 0.3f, 0.3f);
                    Quake(o, t, 0.04f, 0.15f);
                    Aura(o, Dusk, 240, dx * 24, dy * 24, U(t, 0, 0.06f) * (1 - U(t, 0.4f, 0.9f)), true);
                    RogueSpillOut(o, Dusk, t, 0, 0.98f, 144, 0, -1, seed);
                    // Seven blades as long as a room opened like a hand; and off the beat their shadows, further out.
                    for (int wave = 0; wave < 2; wave++)
                        for (int i = 0; i < 7; i++)
                        {
                            float from = wave * again + 0.02f + 0.012f * i, turn = face + (wave == 0 ? 54 - i * 18 : 63 - i * 21), age = t - from;
                            if (!In(age, 0, 0.5f)) continue;
                            float far = 36 + (wave == 0 ? 62 : 84) * Out(U(age, 0, 0.42f));
                            int worn = age < 0.2f ? 0 : age < 0.3f ? 1 : age < 0.4f ? 2 : 3;
                            RogueBlade(o, Dusk, wave == 0 ? 88 : 72, Cos(turn) * far, Body + Sin(turn) * far, turn, worn, 1, true, wave == 0 ? 0xC4CCDCu : 0x6A5C96u);
                        }
                    RogueWheelOut(o, Dusk, t, 0.03f, 0.36f, 74, 0, 2, seed);
                    RogueWheelOut(o, Dusk, t, again + 0.02f, 0.46f, 112, 0, 2, seed + 1);
                    RogueGreatCut(o, Dusk, t, 0.03f, dx * 34, Body + dy * 34, face + 90, 208, seed, 0.3f);
                    RogueGreatCut(o, Dusk, t, again + 0.04f, dx * 62, Body + dy * 62, face + 90, 240, seed + 1, 0.34f);
                    Flare(o, Dusk, t, 0.03f, 0.22f, 176, dx * 10, Body + dy * 10, seed, 1, true);
                    Roller(o, Dusk, 7, t, 0.1f, 0.8f, 16, 80, 56, seed, 0, 0, 0.7f);
                    return life;
                }
                case "rend":
                {
                    const float again = 0.18f;
                    float wx = dx * R * 0.68f, wy = RogueLow + dy * R * 0.68f;
                    Night(o, Dusk, t, 0, 0.07f, 0.6f, 0.45f, 0.42f);
                    Quake(o, t, again + 0.03f, 0.22f);
                    Aura(o, Dusk, 224, wx, wy, U(t, 0, 0.06f) * (1 - U(t, 0.5f, 1f)), true);
                    RogueSpillOut(o, Dusk, t, again, 1.04f, 176, wx, wy - 5, seed);
                    RogueGreatCut(o, Dusk, t, 0.02f, wx, wy, face + 76, 224, seed, 0.28f);
                    // And back: three rents side by side, as wide as the view.
                    for (int k = -1; k <= 1; k++)
                        RogueGreatCut(o, k == 0 ? Gore : Dusk, t, again + 0.03f * (k + 2), wx + dx * k * 30, wy + dy * k * 30, face + 104, 240 - 32 * Math.Abs(k), seed + k + 1, 0.56f);
                    RogueWheelOut(o, Dusk, t, again + 0.02f, 0.44f, 96, wx, wy, seed + 1);
                    Flare(o, Dusk, t, again + 0.02f, 0.24f, 144, wx, wy, seed, 1, true);
                    Spray(o, Gore, SkillFxArt.Outward, t, again + 0.04f, 0.5f, 208, wx, wy, seed);
                    Drift(o, Dusk, SkillFxArt.Falling, t, 0.4f, 1.1f, 144, -26, wx, wy + 8, 0.8f, 0.5f);
                    return 1.12f;
                }
                case "shadow_clone":
                {
                    const float part = 0.25f, strike = 0.62f;
                    Night(o, Dusk, t, 0, 0.1f, 0.9f, 0.45f, 0.5f);
                    Quake(o, t, part, 0.16f);
                    Quake(o, t, strike, 0.25f);
                    Aura(o, Dusk, 288, 0, 0, U(t, 0.05f, part) * (1 - U(t, 0.8f, 1.3f)), true);
                    RogueSpillOut(o, Dusk, t, 0.04f, 1.2f, 272, 0, -2, seed);
                    RogueWheelOut(o, Dusk, t, 0, part, 26, 0, 0, seed, 4);
                    // Out of the one, two, taller than any of them; and both cut at once.
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float from = part + (k > 0 ? RogueOff : 0), far = 72 * Out(U(t, from, from + 0.16f));
                        int pose = t < strike - 0.06f ? SkillFxArt.HoodCrosses : SkillFxArt.HoodFlings;
                        RogueHoodUp(o, t, from, 1.16f, 176, k * far, 46, pose, false, 1, 0.1f, 0.34f);
                        RogueWheelOut(o, Dusk, t, from, 0.4f, 60, k * 66, -2, seed + k);
                    }
                    RogueGreatCut(o, Dusk, t, part, 0, 24, 90, 208, seed, 0.3f);
                    Flare(o, Dusk, t, part, 0.24f, 176, 0, Body, seed, 1, true);
                    RogueGreatCross(o, Dusk, t, strike, 0, Body, 0, 320, seed, 0.44f);
                    Blaze(o, Dusk, t, strike + RogueOff, 0.16f);
                    RogueWheelOut(o, Dusk, t, strike + RogueOff, 0.5f, 136, 0, 0, seed + 3);
                    Roller(o, Dusk, 9, t, strike + 0.06f, 0.64f, 30, 116, 72, seed, 0, 0, 0.75f);
                    Drift(o, Dusk, SkillFxArt.Shards, t, 0.3f, 1.34f, 208, 34, 0, 10, 0.8f);
                    return 1.36f;
                }
                case "assassinate":
                {
                    const float down = 0.05f, drawn = 0.34f;
                    float tx = dx * R * 0.62f, ty = dy * R * 0.62f, open = drawn + 0.02f;
                    Night(o, Dusk, t, 0, 0.05f, 0.85f, 0.5f, 0.6f);
                    Quake(o, t, down, 0.16f);
                    Quake(o, t, open, 0.25f, 0.12f);
                    Aura(o, Dusk, 288, tx, ty, U(t, 0.02f, 0.08f) * (t < drawn ? 0.7f : 1) * (1 - U(t, 0.8f, 1.35f)), true);
                    RogueSpillOut(o, Dusk, t, down, 1.3f, RogueTall(256, 176), tx, ty - 1, seed);
                    // It stands over the place with its hand up while the blade is in; then both arms out.
                    RogueHoodUp(o, t, 0, 1.2f, RogueTall(288, 208), tx, ty + RogueTall(48, 40), t < drawn - 0.03f ? SkillFxArt.HoodStabs : SkillFxArt.HoodFlings, false, 1, 0.08f, 0.4f);
                    if (t < drawn + 0.24f && !SkillFxArt.RoguePainted)
                    {
                        float fall = U(t, 0, down), up = Out(U(t, drawn - 0.02f, drawn + 0.2f));
                        RogueBlade(o, Dusk, 144, tx, ty + 72 + 60 * (1 - fall * fall) + 26 * up, -90, (int)(3.9f * U(t, drawn, drawn + 0.24f)), U(t, 0, 0.02f));
                    }
                    RogueWheelOut(o, Dusk, t, down, 0.3f, 62, tx, ty, seed);
                    Flare(o, Dusk, t, down, 0.2f, 128, tx, ty + 2, seed, 1, true);
                    RogueWheelOut(o, Dusk, t, drawn - 0.14f, 0.14f, 24, tx, ty, seed + 1, 4);
                    RogueGreatCross(o, Dusk, t, open, tx, ty + Body, 0, 352, seed, 0.5f);
                    Blaze(o, Dusk, t, open + RogueOff, 0.2f);
                    RogueWheelOut(o, Dusk, t, open + 0.04f, 0.56f, 150, tx, ty, seed + 2);
                    Spray(o, Dusk, SkillFxArt.Outward, t, open + 0.02f, 0.5f, 272, tx, ty + Body, seed);
                    Roller(o, Dusk, 10, t, open + 0.04f, 0.86f, 30, 130, 80, seed, tx, ty, 0.75f);
                    Drift(o, Dusk, SkillFxArt.Shards, t, 0.45f, 1.38f, 240, 36, tx, ty + 8, 0.8f);
                    return 1.4f;
                }
                case "death_mark":
                {
                    const float throat = 0.45f;
                    float gx = dx * 60, gy = dy * 60 - c.Lift;
                    Night(o, Dusk, t, 0, 0.1f, 1.15f, 0.5f, 0.64f);
                    Quake(o, t, throat + 0.03f, 0.25f, 0.14f);
                    Aura(o, Dusk, 256, 0, 0, U(t, 0.04f, 0.2f) * (1 - U(t, 1.1f, 1.6f)), true);
                    RogueSpillOut(o, Dusk, t, 0, 0.4f, 288, 0, -2, seed);
                    // Behind the one who points, the one who comes for it.
                    RogueHoodUp(o, t, 0.06f, 1.5f, RogueTall(320, 224), 0, RogueTall(54, 42), t < 0.2f ? SkillFxArt.HoodLooms : t < throat ? SkillFxArt.HoodCrosses : SkillFxArt.HoodFlings, false, 1, 0.14f, 0.5f);
                    RogueGreatCut(o, Dusk, t, 0.09f, gx * 1.4f, Body + dy * 84, face, 240, seed, 0.34f);
                    RogueWheelOut(o, Dusk, t, 0.06f, throat - 0.06f, 30, 0, 0, seed, 4.6f);
                    // Across the throat, across everything.
                    RogueGreatCut(o, Dusk, t, throat + 0.03f, 0, 14, 8, 448, seed + 1, 0.5f);
                    RogueGreatCut(o, Dusk, t, throat + 0.03f + RogueOff, 0, 2, 172, 384, seed + 2, 0.5f);
                    Blaze(o, Dusk, t, throat + 0.04f, 0.2f);
                    Flare(o, Dusk, t, throat + 0.03f, 0.26f, 208, 0, 10, seed, 1, true);
                    RogueWheelOut(o, Dusk, t, throat + 0.05f, 0.3f, 140, 0, 0, seed + 1);
                    RogueWheelOut(o, Dusk, t, throat + 0.35f, 0.6f, 190, 0, 0, seed + 2);
                    Roller(o, Dusk, 9, t, throat + 0.16f, 0.85f, 44, 140, 80, seed, 0, 0, 0.75f);
                    Drift(o, Dusk, SkillFxArt.Shards, t, 0.8f, 1.6f, 224, 40, 0, 8, 0.8f);
                    return 1.6f;
                }
                case "shadow_execution": return RogueExecutionGrand(c, t, o);
                case "smoke_storm": return RogueStormGrand(c, t, o);
            }
            return -1;
        }

        // The ultimate of the blade, in the dark. The light sinks and shadow runs out over the whole floor; the hooded one
        // stands up in it, eyes first; at each of the six beats its arms go and a cross as wide as the last and wider is
        // there; then nothing, blades crossed, only the eyes; then the two cuts from corner to corner, and it is all slices.
        static float RogueExecutionGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float beat = 0.15f, open = 1.12f, life = 3.1f;
            int seed = c.Seed, one = (int)Math.Floor((t - 0.02f) / beat);
            float since = t - 0.02f - one * beat;
            Night(o, Dusk, t, 0, 0.08f, 2.1f, 0.9f, 0.76f);
            RogueSpillOut(o, Dusk, t, 0, 0.5f, 384, 0, -2, seed);
            Aura(o, Dusk, 320, 0, 20, U(t, 0.06f, 0.2f) * (In(t, 0.92f, open) ? 0.45f : 1) * (1 - U(t, 1.9f, 2.7f)), true);
            RogueWheelOut(o, Dusk, t, 0, 0.16f, 40, 0, 0, seed, 5);

            // It stays where it stood up, whoever leaps about before it, and only its arms go.
            bool struck = one >= 1 && one < 6 && since < 0.075f;
            int pose = t < 0.17f ? SkillFxArt.HoodLooms : t < open - 0.02f ? struck ? (one & 1) == 0 ? SkillFxArt.HoodStabs : SkillFxArt.HoodFlings : SkillFxArt.HoodCrosses : SkillFxArt.HoodFlings;
            float shaken = In(t, open, open + 0.12f) ? ((int)(t * 40) & 1) == 0 ? 3 : -3 : 0;
            RogueHoodUp(o, t, 0.05f, 2.45f, RogueTall(320, 272), shaken, RogueTall(40, 52), pose, false, 1, 0.14f, 0.75f);
            // The air itself lit behind the last of it.
            if (In(t, open, open + 0.2f)) Aura(o, FxRamp.Violet, 448, 0, Body, 1 - U(t, open + 0.08f, open + 0.2f), true);

            // The six, each somewhere else and wider, and each left there in rags till the last.
            for (int i = 0; i < 6; i++)
            {
                float at = 0.02f + i * beat, turn = 90 + i * 144, far = i == 5 ? 0 : 44, x = Cos(turn) * far, y = Body + Sin(turn) * far * 0.6f, lean = 26 * (Rnd(seed, i, 421) - 0.5f), length = 208 + 40 * i;
                RogueGreatCross(o, Dusk, t, at, x, y, lean, length, seed + i, 0.22f);
                RogueWheelOut(o, Dusk, t, at + 0.02f, 0.24f, 66 + 16 * i, x, y, seed + i, 0.3f, 0.9f);
                if (In(t, at, at + 0.1f)) Flare(o, Dusk, t, at, 0.12f, 112 + 16 * i, x, y, seed + i, 1, true);
                Quake(o, t, at, 0.12f + 0.05f * i);
                for (int k = 0; k < 2; k++)
                    if (In(t, at + 0.24f, open)) RoguePiece(o, Dusk, SkillFxArt.RogueGash, seed + i + k & 3, 3, length * 0.8f, x, y, 0.4f, (k == 0 ? 34 : 146) + lean);
            }

            // Corner to corner, and once more each side of it.
            RogueGreatCross(o, Dusk, t, open, 0, Body, -4, 448, seed, 0.7f);
            RogueGreatCut(o, Dusk, t, open + 0.02f, 0, Body + 44, 27, 448, seed + 2, 0.44f);
            RogueGreatCut(o, Dusk, t, open + 0.06f, 0, Body - 44, 153, 448, seed + 3, 0.4f);
            Blaze(o, Dusk, t, open + 0.02f, 0.38f);
            Quake(o, t, open, 0.8f, 0.22f);
            Flare(o, Dusk, t, open, 0.3f, 352, 0, Body, seed, 1, true);
            RogueWheelOut(o, Dusk, t, open + 0.1f, 0.4f, 170, 0, 0, seed);
            RogueWheelOut(o, Dusk, t, open + 0.5f, 0.7f, 224, 0, 0, seed + 1);
            Spray(o, Dusk, SkillFxArt.Outward, t, open + 0.2f, 0.7f, 352, 0, Body, seed);
            Roller(o, Dusk, 10, t, open + 0.3f, 1.5f, 70, 190, 112, seed, 0, 0, 0.8f);
            Drift(o, Dusk, SkillFxArt.Shards, t, open + 0.1f, life, 320, 56, 0, 10);
            Drift(o, Dusk, SkillFxArt.Motes, t, 0.2f, life, 288, 40, 0, 10, 0.7f, 0.9f);
            return life;
        }

        // The ultimate of the smoke. It comes out from under two hands and stands up into a coil as wide as the view, turning
        // faster; eyes open in it, larger each time, and where they shut a cut goes right across; it holds its breath with every
        // eye open, the hooded one's over all; every cut there is; and the coil comes undone.
        static float RogueStormGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float rise = 0.18f, all = 2.05f, life = 3.5f;
            float left = 1 - U(t, all + 0.35f, 3.3f);
            int seed = c.Seed;
            Night(o, Dusk, t, 0, 0.12f, 2.6f, 0.8f, 0.72f);
            RogueSpillOut(o, Dusk, t, 0, 0.7f, 288, 0, -2, seed);
            if (In(t, all, all + 0.22f)) Aura(o, FxRamp.Violet, 448, 0, Body, 1 - U(t, all + 0.1f, all + 0.22f), true);
            else Aura(o, Dusk, 256, 0, 6, U(t, 0.1f, 0.5f) * (In(t, all - 0.16f, all) ? 0.5f : 1) * left, true);
            Quake(o, t, 0.08f, 0.35f);
            RogueWheelOut(o, Dusk, t, 0.08f, 0.5f, 150, 0, 0, seed);
            Flare(o, Dusk, t, 0.07f, 0.28f, 208, 0, 2, seed, 1, true);

            // The coil: two of them, the inner one faster; still for the held breath.
            if (In(t, rise * 0.6f, 3.4f))
            {
                float now = t < all - 0.16f ? t : t < all ? all - 0.16f : t - 0.16f, spin = -(90 * now + 70 * now * now - (now > 2 ? 110 * (now - 2) * (now - 2) : 0)), up = Out(U(t, rise * 0.6f, 0.75f));
                int worn = (int)((1 - left) * 3.9f);
                RoguePiece(o, Dusk, SkillFxArt.RogueCoil, 0, worn, 448 * (0.3f + 0.7f * up), 0, 0, U(t, rise * 0.6f, 0.26f) * (0.6f + 0.4f * left), spin);
                RoguePiece(o, FxRamp.Violet, SkillFxArt.RogueCoil, 1, Math.Max(1, worn), 256 * (0.35f + 0.65f * up), 0, 2, 0.75f * up * left, spin * 1.6f + 40);
                // Banks of it standing up round the rim, going the same way.
                for (int i = 0; i < 6; i++)
                {
                    float turn = i * 60 + spin * 0.6f, far = 186 * up + 40 * (1 - left);
                    Bank(o, Dusk, 128, Cos(turn) * far, Sin(turn) * far * 0.62f + 6, i, worn, 0.85f * up * (0.3f + 0.7f * left), true);
                }
            }

            // The one in it. Painted, it keeps to its eyes till the end, and then it is there with both arms out.
            if (!SkillFxArt.RoguePainted) RogueHoodUp(o, t, 0.5f, 1.5f, 288, 0, 38, SkillFxArt.HoodLooms, false, 0.95f, 0.3f, 0.3f);

            // Eyes, larger each time, and where they shut, the pair.
            for (int i = 0; i < 7; i++)
            {
                float at = 0.46f + i * 0.2f + (i & 1) * RogueOff, turn = i * 137.5f + 50 * Rnd(seed, i, 431), x = Cos(turn) * (52 + 6 * i), y = 10 + Sin(turn) * (34 + 3 * i), shut = at + 0.2f;
                RogueGreatEyes(o, t, at, shut, SkillFxArt.RoguePainted ? 104 + 10 * i : 64 + 8 * i, x, y);
                RogueGreatCut(o, Dusk, t, shut, x * 0.6f, y * 0.7f, Rnd(seed, i, 433) * 180, 256 + 32 * i, seed + i, 0.34f);
                RogueWheelOut(o, Dusk, t, shut + 0.02f, 0.32f, 64 + 12 * i, x * 0.6f, y * 0.7f, seed + i);
                Quake(o, t, shut, 0.12f + 0.04f * i);
                RogueGreatEyes(o, t, all - 0.18f, all, SkillFxArt.RoguePainted ? 96 + 8 * (i & 3) : 72 + 8 * (i & 3), x * 1.5f, y * 1.4f);
            }

            RogueHoodUp(o, t, all - 0.3f, RogueTall(2.95f, 3.25f), RogueTall(320, 272), 0, RogueTall(40, 52), t < all ? SkillFxArt.HoodCrosses : SkillFxArt.HoodFlings, false, 1, 0.14f, 0.5f);

            // Every cut there is.
            for (int i = 0; i < 4; i++) RogueGreatCut(o, Dusk, t, all + 0.03f * i, 0, Body, 22 + i * 45, 448, seed + i, 0.55f);
            Blaze(o, Dusk, t, all + 0.05f, 0.38f);
            Quake(o, t, all, 0.8f, 0.24f);
            Flare(o, Dusk, t, all + 0.02f, 0.3f, 320, 0, Body, seed, 1, true);
            RogueWheelOut(o, Dusk, t, all + 0.12f, 0.4f, 170, 0, 0, seed);
            RogueWheelOut(o, Dusk, t, all + 0.52f, 0.7f, 224, 0, 0, seed + 1);
            Spray(o, Dusk, SkillFxArt.Outward, t, all + 0.25f, 0.7f, 352, 0, Body, seed);
            Drift(o, Dusk, SkillFxArt.Motes, t, 0.3f, all, 224, 44, 0, 10, 0.8f, 0.8f);
            Drift(o, Dusk, SkillFxArt.Shards, t, all + 0.5f, life, 320, 50, 0, 10);
            return life;
        }

        // ---- the great layer on the one struck ----

        static float RogueGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                case "fan_of_knives":
                    RogueGreatCut(o, Dusk, t, 0, 0, 0, face + 70, 80, seed, 0.24f);
                    RogueWheelOut(o, Dusk, t, 0.02f, 0.26f, 26, 0, 0, seed);
                    return 0.3f;
                case "assassinate":
                    RogueGreatCross(o, Dusk, t, 0.32f, 0, Body, 24 * (Rnd(seed, 0, 440) - 0.5f), 160, seed, 0.36f);
                    Spray(o, Gore, SkillFxArt.Outward, t, 0.33f, 0.44f, 112, 0, Body, seed);
                    return 0.98f;
                // The blade hung over the one named is as long as a tree, and comes down.
                case "death_mark":
                {
                    const float falls = 0.48f, life = 1.5f;
                    float hung = 1.5f * (float)Math.Sin(t * 10), down = U(t, falls - 0.05f, falls + 0.03f), gone = U(t, 1.1f, life);
                    Aura(o, Dusk, 160, 0, 0, U(t, 0.02f, 0.2f) * (1 - U(t, 1f, life)), true);
                    RogueSpillOut(o, Dusk, t, 0.1f, life, 144, 0, -2, seed);
                    if (t > 0.08f) RogueBlade(o, Dusk, RogueTall(112, 80), 0, 84 + hung - 26 * down * down, -90, Math.Max((int)(3.9f * gone), (int)(3.9f * (1 - U(t, 0.08f, 0.24f)))), 1, false, 0xD2D6E6);
                    RogueWheelOut(o, Dusk, t, 0.1f, 0.34f, 22, 0, 0, seed, 3);
                    RogueWheelOut(o, Dusk, t, falls + 0.03f, 0.5f, 78, 0, 0, seed + 1);
                    Flare(o, Dusk, t, falls + 0.03f, 0.24f, 144, 0, 2, seed, 1, true);
                    RogueGreatCross(o, Dusk, t, falls + 0.05f, 0, 4, 0, 192, seed, 0.5f);
                    return life;
                }
                case "shadow_execution":
                    RogueGreatCross(o, Dusk, t, 0, 0, Body, 50 * (Rnd(seed, 0, 441) - 0.5f), 128, seed, 0.26f);
                    RogueWheelOut(o, Dusk, t, 0.5f, 0.36f, 52, 0, 0, seed);
                    Spray(o, Gore, SkillFxArt.Outward, t, 0.02f, 0.34f, 72, 0, Body, seed, 0.9f);
                    return 0.9f;
                // A beat of the storm after the first: the coil still going, quieter, and one great cut in it.
                case "smoke_storm":
                {
                    const float life = 0.86f;
                    float fade = Math.Min(1, t / 0.14f) * (1 - U(t, 0.5f, life)), wide = Math.Min(224, 3 * c.Radius);
                    RoguePiece(o, Dusk, SkillFxArt.RogueCoil, 0, fade > 0.6f ? 0 : fade > 0.3f ? 1 : 2, wide, 0, 0, 0.7f * fade, 360 * Rnd(seed, 0, 442) - 190 * t);
                    float turn = 360 * Rnd(seed, 0, 443);
                    RogueGreatCut(o, Dusk, t, 0.2f, Cos(turn) * 20, Body + Sin(turn) * 14, 180 * Rnd(seed, 0, 445), 192, seed, 0.3f, true, 0.9f);
                    return life;
                }
            }
            return -1;
        }
    }
}
