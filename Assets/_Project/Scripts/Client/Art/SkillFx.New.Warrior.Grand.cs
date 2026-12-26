using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the warrior's effects (Docs/PlayerMotion.md 4): laid before the plates and sparks themselves, so
    // what is fine is seen over what is wide. Everything here is stone or iron, has straight sides, and arrives with its
    // whole weight and stops: it stands up out of the floor or comes down on it, and is never blown or floats.
    static partial class SkillFx
    {
        // ---- the class's great pieces ----

        // The last piece laid, in a darker metal or stone.
        static void Shaded(List<FxStamp> o, uint tint)
        {
            FxStamp last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // A piece standing with its foot at y.
        static void WarStand(List<FxStamp> o, FxRamp ramp, int kind, float width, float x, float foot, float alpha = 1, int worn = 0, int sunk = 0, bool ground = true)
        {
            int wide = SkillFxArt.Wide(width), tall = Math.Max(2, 2 * (SkillFxArt.WarHeight(kind, wide) * (8 - sunk) / 16));
            Put(o, FxShape.OfWarrior, ramp, wide, SkillFxArt.WarFrame(kind, worn, sunk), x, foot + tall / 2f, alpha, 0, ground);
        }

        // It comes up out of the floor in one heave, stands, and from until on falls apart stone by stone, or goes back down.
        static void WarRise(List<FxStamp> o, FxRamp ramp, int kind, float width, float t, float at, float until, float x, float foot, int seed, bool sinks = false, float alpha = 1)
        {
            const float up = 0.1f;
            float last = until + (sinks ? 0.16f : 0.42f);
            if (!In(t, at, last)) return;
            float u = U(t, at, at + up), v = U(t, until, last);
            int sunk = u < 1 ? (int)(7.9f * (1 - u) * (1 - u)) : sinks ? (int)(8 * v) : 0;
            bool slab = kind >= SkillFxArt.WarSlab && kind < SkillFxArt.WarCleave;
            float jolt = In(t, at + up, at + up + 0.05f) ? 3 : 0;
            WarStand(o, ramp, kind, width, x, foot + jolt, alpha * (sinks ? 1 : 1 - 0.5f * v), sinks ? 0 : v <= 0 ? 0 : 1 + (int)(2.9f * v), sunk);
            // Broken floor is darker than the dust it throws up, so what stands before it is seen.
            if (slab) Shaded(o, 0xB8A48Cu);
            // The dust it stands up in hides its foot.
            if (In(t, at, at + 0.5f))
            {
                float w = U(t, at, at + 0.5f);
                for (int i = -1; i <= (slab ? -1 : 1); i += 2) Bank(o, FxRamp.Dust, width * (slab ? 0.4f : 0) + width * (0.5f + 0.3f * Out(w)), x + (slab ? 0 : i * width * (0.2f + 0.3f * Out(w))), foot + 2 + 5 * w, seed + i, (int)(w * 4), 0.85f * (1 - 0.6f * w), true);
            }
        }

        // The wave of a blow, six-sided, out to its reach and gone.
        static void WarWave(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x = 0, float y = 0, float start = 0.25f, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Put(o, FxShape.OfWarrior, ramp, SkillFxArt.Wide(2 * R * (start + (1 - start) * Out(U(u, 0, 0.75f)))), SkillFxArt.WarFrame(SkillFxArt.WarWave, (int)(u * 4)), x, y, alpha * (u < 0.55f ? 1 : 1 - (u - 0.55f) / 0.5f), 0, ground);
        }

        // The crest of the order on the floor: struck into it all at once, wearing away after.
        static void WarCrest(List<FxStamp> o, FxRamp ramp, float t, float from, float until, float R, float x = 0, float y = 0, float alpha = 0.9f)
        {
            const float gone = 0.4f;
            if (!In(t, from, until + gone)) return;
            float land = U(t, from, from + 0.06f), v = U(t, until, until + gone);
            Put(o, FxShape.OfWarrior, ramp, SkillFxArt.Wide(2 * R * (1.25f - 0.25f * land)), SkillFxArt.WarFrame(SkillFxArt.WarCrest, v <= 0 ? 0 : 1 + (int)(2.9f * v)), x, y, alpha * (0.4f + 0.6f * land) * (1 - 0.6f * v), 0, true);
        }

        // His shield, great, hanging in the air with its middle at x, y.
        static void WarShieldAt(List<FxStamp> o, float width, float x, float y, float alpha, int worn = 0, float turn = 0, bool ground = true, FxRamp ramp = FxRamp.Steel) =>
            Put(o, FxShape.OfWarrior, ramp, SkillFxArt.Wide(width), SkillFxArt.WarFrame(SkillFxArt.WarShield, worn), x, y, alpha, turn, ground);

        // The track of a blade: out along where turn points.
        static void WarCleave(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x, float y, float turn, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Put(o, FxShape.OfWarrior, ramp, SkillFxArt.Wide(2 * R * (0.72f + 0.28f * Out(U(u, 0, 0.35f)))), SkillFxArt.WarFrame(SkillFxArt.WarCleave, u < 0.4f ? 0 : 1 + (int)((u - 0.4f) * 4.9f)), x, y, alpha * (u < 0.4f ? 1 : 1 - (u - 0.4f)), turn, ground);
        }

        // Where a great weight lands: its light, the flash, iron splinters.
        static void WarBlow(List<FxStamp> o, float t, float from, float x, float y, float size, int seed)
        {
            if (t >= from) Aura(o, FxRamp.Gold, size * 1.5f, x, y, 0.95f * (1 - U(t, from + 0.1f, from + 0.55f)), true, true);
            Flare(o, FxRamp.Gold, t, from, 0.24f, size * 0.85f, x, y + 2, seed);
            Spray(o, FxRamp.Steel, SkillFxArt.Shards, t, from + 0.02f, 0.42f, size * 1.2f, x, y + 2, seed);
        }

        // Slabs of the floor stood on edge in a ring, one after another round it, and broken down.
        static void WarSlabs(List<FxStamp> o, float t, float at, float until, float R, int count, float width, int seed, float x = 0, float y = 0, float from = 0, float step = 0.012f)
        {
            // The far ones first, so the near ones stand before them.
            for (int n = 0; n < count; n++)
            {
                int pair = (n + 1) / 2;
                float a = 90 + from + (n % 2 == 0 ? 1 : -1) * pair * 360f / count;
                WarRise(o, FxRamp.Dust, SkillFxArt.WarSlab + ((seed + n) & 3), width * (0.85f + 0.3f * Rnd(seed, n, 761)), t, at + step * pair, until + 0.015f * pair, x + Cos(a) * R, y + Sin(a) * R * WarriorLie - 6, seed + n);
            }
        }

        // The knight who stands behind him, this wide and his foot so high; of the painted one that is where
        // he goes thin, at the knees. Step is how far his sword is up.
        static void WarKnightAt(List<FxStamp> o, int pose, bool left, float wide, float x, float foot, float alpha, int worn, int step, uint tint)
        {
            if (!SkillFxArt.WarPainted)
            {
                WarStand(o, FxRamp.Steel, SkillFxArt.WarKnight + pose + (left ? 4 : 0), SkillFxArt.KnightWide(pose, wide), x, foot, alpha, worn);
                return;
            }
            if (alpha <= 0.03f) return;
            int own = SkillFxArt.Wide(wide), size = SkillFxArt.WarKnightRoom(pose, own);
            float raised = pose == SkillFxArt.KnightRaises ? own : 0;
            Put(o, FxShape.OfWarrior, FxRamp.Steel, size, SkillFxArt.WarKnightFrame(pose, left, worn, step), x + (left ? -1 : 1) * raised * SkillFxArt.WarRaisedLeft, foot + SkillFxArt.WarKnightTall(own) / 2f + raised * SkillFxArt.WarRaisedLow, alpha, 0, true);
            var last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // Up between the first two, held, and down again by the last.
        static int WarLift(float t, float from, float up, float hold, float down) =>
            (int)(0.5f + (SkillFxArt.WarKnightSteps - 1) * Out(U(t, from, up)) * (1 - (float)Math.Pow(U(t, hold, down), 2)));

        // His armour is dimmer than the light about him, but as painted while the stroke of his sword lights it.
        static uint WarStruck(float t, float at) => In(t, at - 0.02f, at + 0.16f) ? 0x1FFFFFFu : 0x1D8CCC4u;

        // ---- a skill's great layer ----

        static void WarriorGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "shield_bash":
                {
                    float go = t < 0.09f ? (float)Math.Pow(t / 0.09f, 2) : 1, far = 4 + 26 * go, x = dx * 30, y = Body + dy * 30;
                    if (In(t, 0, 0.44f)) WarShieldAt(o, 72, dx * far, Body + 4 + dy * far, 1 - 0.5f * U(t, 0.26f, 0.44f), t < 0.2f ? 0 : 1 + (int)(2.9f * U(t, 0.2f, 0.44f)));
                    WarBlow(o, t, 0.09f, x, y, 88, seed);
                    WarWave(o, FxRamp.Gold, t, 0.09f, 0.36f, 50, x, y - 6);
                    break;
                }
                case "block_stance":
                {
                    if (In(t, 0.03f, 0.66f))
                    {
                        float drop = 1 - Out(U(t, 0.03f, 0.09f)), v = U(t, 0.46f, 0.66f);
                        int worn = v <= 0 ? 0 : 1 + (int)(2.9f * v);
                        for (int i = -1; i <= 1; i += 2) WarShieldAt(o, 44, dx * 12 - dy * i * 34, Body + dy * 12 + dx * i * 26 + 18 * drop, 1 - 0.5f * v, worn);
                        WarShieldAt(o, 64, dx * 20, Body + 6 + dy * 18 + 30 * drop, 1 - 0.5f * v, worn);
                    }
                    WarCrest(o, FxRamp.Gold, t, 0.09f, 0.4f, 40);
                    WarWave(o, FxRamp.Steel, t, 0.09f, 0.34f, 48);
                    Flare(o, FxRamp.Gold, t, 0.09f, 0.2f, 72, dx * 20, Body + dy * 18, seed);
                    break;
                }
                case "taunt":
                {
                    WarWave(o, FxRamp.Steel, t, 0.08f, 0.26f, R * 0.7f);
                    WarWave(o, FxRamp.Steel, t, 0.22f, 0.28f, R);
                    // The shield they are all to look at, raised over him.
                    if (In(t, 0.3f, 1f))
                    {
                        float up = Out(U(t, 0.3f, 0.36f)), v = U(t, 0.76f, 1f);
                        Aura(o, FxRamp.Gold, 160, 0, 26, 0.9f * up * (1 - v), true);
                        WarShieldAt(o, 80, 0, 8 + 26 * up, up * (1 - 0.5f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v));
                    }
                    WarCrest(o, FxRamp.Gold, t, 0.34f, 0.6f, R * 0.92f, 0, 0, 0.8f);
                    WarWave(o, FxRamp.Gold, t, 0.34f, 0.46f, R * 1.4f);
                    Flare(o, FxRamp.Gold, t, 0.34f, 0.26f, 120, 0, 30, seed, 1, true);
                    Tide(o, FxRamp.Gold, t, 0.34f, 0.3f, 0.2f);
                    break;
                }
                case "charge":
                {
                    float L = Math.Max(24, c.Length), x = dx * 16, y = dy * 14;
                    Quake(o, t, 0.05f, 0.15f);
                    // The floor thrown up on both sides of the way he came.
                    for (int i = 0; i < 6; i++)
                    {
                        float far = L * (0.95f - 0.19f * i), side = i % 2 == 0 ? 1 : -1;
                        WarRise(o, FxRamp.Dust, SkillFxArt.WarSlab + ((seed + i) & 3), 30, t, 0.012f * i, 0.3f + 0.03f * i, -dx * far - dy * side * 19, -dy * far + dx * side * 15 - 8, seed + i);
                    }
                    for (int i = 2; i >= 0; i--)
                        if (In(t, 0, 0.2f + 0.05f * (2 - i))) WarShieldAt(o, 56, -dx * L * (0.2f + 0.28f * i), Body + 4 - dy * L * (0.2f + 0.28f * i), (0.8f - 0.2f * i) * (1 - U(t, 0.05f, 0.2f + 0.05f * (2 - i))));
                    if (In(t, 0, 0.5f)) WarShieldAt(o, 80, x, Body + 8 + y, 1 - 0.5f * U(t, 0.25f, 0.5f), t < 0.22f ? 0 : 1 + (int)(2.9f * U(t, 0.22f, 0.5f)));
                    WarBlow(o, t, 0.05f, x, Body + y, 112, seed);
                    WarWave(o, FxRamp.Gold, t, 0.05f, 0.42f, 66, x, y);
                    Roller(o, FxRamp.Dust, 7, t, 0.06f, 0.6f, 10, 50, 40, seed, x, y, 0.8f);
                    break;
                }
                case "guardian_oath":
                {
                    float x = dx * 46, y = dy * 46;
                    Night(o, FxRamp.Night, t, 0, 0.12f, 0.8f, 0.4f, 0.4f);
                    WarCrest(o, FxRamp.Gold, t, 0.29f, 0.8f, 52);
                    WarWave(o, FxRamp.Gold, t, 0.29f, 0.42f, 74);
                    // The knight whose oath it is, standing behind him while he gives it.
                    if (In(t, 0.05f, 1.15f))
                    {
                        float v = U(t, 0.8f, 1.15f);
                        Aura(o, FxRamp.Gold, 192, 0, 24, 0.8f * U(t, 0.05f, 0.15f) * (1 - v), true);
                        // His sword goes up between his hands, and into the floor as the crest is struck.
                        WarKnightAt(o, SkillFxArt.KnightGuards, false, SkillFxArt.WarPainted ? 160 : 144, 0, (SkillFxArt.WarPainted ? -96 : -34) + 6 * Out(U(t, 0.05f, 0.14f)), U(t, 0.05f, 0.1f) * (1 - 0.6f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v), WarLift(t, 0.08f, 0.2f, 0.24f, 0.29f), WarStruck(t, 0.29f));
                    }
                    WarCrest(o, FxRamp.Gold, t, 0.44f, 0.84f, 34, x, y);
                    if (In(t, 0.44f, 1.1f))
                    {
                        float land = Out(U(t, 0.44f, 0.5f)), v = U(t, 0.86f, 1.1f);
                        WarShieldAt(o, 64, x, y + 14 + 34 * (1 - land), 1 - 0.5f * v, v <= 0 ? 0 : 1 + (int)(2.9f * v));
                    }
                    WarBlow(o, t, 0.48f, x, y, 88, seed);
                    WarWave(o, FxRamp.Steel, t, 0.48f, 0.4f, 52, x, y);
                    break;
                }
                case "whirlwind":
                {
                    float turn = face - 120 + 360 * Out(U(t, 0.03f, 0.2f));
                    Quake(o, t, 0.26f, 0.2f);
                    WarCleave(o, FxRamp.Steel, t, 0.03f, 0.34f, R + 38, 0, 2, turn);
                    WarCleave(o, FxRamp.Gold, t, 0.05f, 0.3f, R + 18, 0, 2, turn + 180);
                    if (In(t, 0.03f, 0.3f)) Aura(o, FxRamp.Steel, 160, 0, 2, 0.8f * (1 - U(t, 0.12f, 0.3f)), true);
                    WarCrest(o, FxRamp.Gold, t, 0.26f, 0.42f, R * 1.5f);
                    WarSlabs(o, t, 0.25f, 0.5f, R + 28, 8, 34, seed, 0, 0, 22);
                    WarWave(o, FxRamp.Gold, t, 0.26f, 0.42f, R + 58);
                    WarWave(o, FxRamp.Steel, t, 0.32f, 0.42f, R + 30);
                    Roller(o, FxRamp.Dust, 8, t, 0.26f, 0.56f, R * 0.6f, R + 40, 40, seed, 0, 0, 0.7f);
                    Spray(o, FxRamp.Steel, SkillFxArt.Shards, t, 0.08f, 0.4f, 144, 0, 4, seed);
                    break;
                }
                case "counter_strike":
                {
                    Night(o, FxRamp.Night, t, 0, 0.05f, 0.4f, 0.4f, 0.4f);
                    Quake(o, t, 0.12f, 0.2f);
                    Quake(o, t, 0.24f, 0.2f);
                    if (In(t, 0, 0.3f)) WarShieldAt(o, 80, dx * 14 - dy * (4 + 24 * Out(U(t, 0.05f, 0.3f))), Body + 6 + dy * 12 + dx * (4 + 20 * Out(U(t, 0.05f, 0.3f))), 1 - 0.6f * U(t, 0.14f, 0.3f), t < 0.12f ? 0 : 1 + (int)(2.9f * U(t, 0.12f, 0.3f)), -10 * U(t, 0.05f, 0.2f));
                    WarCleave(o, FxRamp.Gold, t, 0.12f, 0.3f, 56, -dx * 10, Body - dy * 10, face);
                    WarCleave(o, FxRamp.Steel, t, 0.09f, 0.4f, 84, -dx * 14, Body - dy * 14, face - 6);
                    WarBlow(o, t, 0.12f, dx * 34, dy * 34, 128, seed);
                    // The floor answers down the same line, higher the further it goes.
                    for (int i = 0; i < 9; i++)
                    {
                        int row = i / 3, one = i % 3 - 1;
                        float a = face + one * (30 - 4 * row), far = 30 + 24 * row;
                        WarRise(o, FxRamp.Dust, SkillFxArt.WarSlab + ((seed + i) & 3), 28 + 9 * row, t, 0.24f + 0.035f * row, 0.66f + 0.03f * i, Cos(a) * far, Sin(a) * far * WarriorLie - 8, seed + i);
                    }
                    WarWave(o, FxRamp.Gold, t, 0.24f, 0.5f, 88, dx * 40, dy * 40);
                    Roller(o, FxRamp.Dust, 8, t, 0.26f, 0.7f, 10, 64, 48, seed, dx * 40, dy * 40, 0.75f);
                    break;
                }
                case "iron_skin":
                {
                    Night(o, FxRamp.Night, t, 0, 0.08f, 0.7f, 0.38f, 0.46f);
                    Quake(o, t, 0.12f, 0.25f);
                    Quake(o, t, 0.4f, 0.15f);
                    // A gate goes up behind him and bars itself.
                    WarRise(o, FxRamp.Steel, SkillFxArt.WarTower, 44, t, 0.09f, 0.68f, -76, 0, seed + 1);
                    WarRise(o, FxRamp.Steel, SkillFxArt.WarTower, 44, t, 0.11f, 0.7f, 76, 0, seed + 2);
                    WarRise(o, FxRamp.Steel, SkillFxArt.WarGate, 112, t, 0.03f, 0.66f, 0, 2, seed);
                    WarCrest(o, FxRamp.Gold, t, 0.12f, 0.68f, 72);
                    // Six of his shields from every side, home at once.
                    if (In(t, 0, 0.62f))
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 60 + 30, u = U(t, 0.014f * i, 0.09f + 0.014f * i), far = 120 - 74 * u * u, v = U(t, 0.42f, 0.62f);
                            WarShieldAt(o, 44, Cos(a) * far, 4 + Sin(a) * far * 0.8f, U(u, 0, 0.3f) * (1 - 0.5f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v));
                        }
                    WarBlow(o, t, 0.14f, 0, Body, 144, seed);
                    WarWave(o, FxRamp.Steel, t, 0.13f, 0.44f, 108);
                    WarWave(o, FxRamp.Gold, t, 0.4f, 0.5f, 128);
                    Tide(o, FxRamp.Steel, t, 0.4f, 0.3f, 0.24f);
                    Flare(o, FxRamp.Steel, t, 0.42f, 0.3f, 136, 0, 20, seed + 1, 0.9f, true);
                    Roller(o, FxRamp.Dust, 9, t, 0.14f, 0.7f, 20, 96, 52, seed, 0, 0, 0.7f);
                    break;
                }
                case "shield_throw":
                {
                    float ax = c.AwayX, ay = c.AwayY, x = dx * 60, y = dy * 60;
                    Night(o, FxRamp.Night, t, 0, 0.08f, 0.6f, 0.3f, 0.42f);
                    Quake(o, t, 0.1f, 0.15f);
                    Quake(o, t, 0.42f, 0.25f);
                    WarCleave(o, FxRamp.Steel, t, 0.05f, 0.3f, 60, 0, Body, face + 30 - 60 * U(t, 0.05f, 0.14f));
                    // The shield goes out as great as a gate.
                    if (In(t, 0.08f, 0.44f))
                        for (int i = 2; i >= 0; i--)
                        {
                            float u = Out(U(t - 0.03f * i, 0.08f, 0.36f)), far = 16 + 130 * u, v = U(t, 0.24f, 0.44f);
                            WarShieldAt(o, 96, dx * far, Body + dy * far, (1 - 0.32f * i) * (1 - v), i > 0 ? i : v <= 0 ? 0 : 1 + (int)(2.9f * v));
                        }
                    WarBlow(o, t, 0.1f, dx * 18, Body + dy * 18, 112, seed);
                    WarWave(o, FxRamp.Gold, t, 0.1f, 0.44f, 92, x * 0.6f, y * 0.6f);
                    WarSlabs(o, t, 0.12f, 0.36f, 62, 6, 34, seed, x * 0.4f, y * 0.4f, 30);
                    // And comes home, and the floor knows it.
                    if (In(t, 0.33f, 0.9f))
                    {
                        float u = U(t, 0.33f, 0.42f), v = U(t, 0.62f, 0.9f), far = 90 * (1 - u * u);
                        WarShieldAt(o, 96, ax + dx * far, ay + 14 + dy * far + 20 * (1 - u), U(u, 0, 0.3f) * (1 - 0.5f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v));
                    }
                    WarCrest(o, FxRamp.Gold, t, 0.42f, 0.6f, 62, ax, ay);
                    WarBlow(o, t, 0.42f, ax, ay + Body, 136, seed + 1);
                    WarWave(o, FxRamp.Gold, t, 0.42f, 0.46f, 112, ax, ay);
                    WarWave(o, FxRamp.Steel, t, 0.47f, 0.42f, 74, ax, ay);
                    Roller(o, FxRamp.Dust, 8, t, 0.43f, 0.46f, 16, 76, 48, seed, ax, ay, 0.75f);
                    break;
                }
                case "war_cry":
                {
                    float r = Math.Min(R, 84);
                    Night(o, FxRamp.Night, t, 0, 0.1f, 0.9f, 0.4f, 0.5f);
                    Tide(o, FxRamp.Gold, t, 0.11f, 0.4f, 0.26f);
                    Quake(o, t, 0.11f, 0.25f);
                    Quake(o, t, 0.86f, 0.2f);
                    WarCrest(o, FxRamp.Gold, t, 0.11f, 0.86f, r * 1.1f);
                    // The knight lifts his sword over the field with him.
                    if (In(t, 0.04f, 1.26f))
                    {
                        float v = U(t, 0.88f, 1.26f), up = Out(U(t, 0.04f, 0.13f));
                        Aura(o, FxRamp.Gold, 256, 0, 20, 0.9f * up * (1 - v), true);
                        WarKnightAt(o, SkillFxArt.KnightRaises, false, SkillFxArt.WarPainted ? 160 : 144, 0, (SkillFxArt.WarPainted ? -110 : -52) + 10 * up, up * (1 - 0.6f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v), WarLift(t, 0.08f, 0.24f, 0.76f, 0.86f), WarStruck(t, 0.86f));
                    }
                    for (int n = 0; n < 6; n++)
                    {
                        // Six swords stood in the floor at the corners, the far ones first.
                        int i = n < 3 ? n : 8 - n;
                        float a = i * 60, at = 0.24f + 0.045f * i, x = Cos(a) * r, y = Sin(a) * r * WarriorLie, u = U(t, at - 0.08f, at), v = U(t, 0.86f + 0.02f * i, 1.2f);
                        if (!In(t, at - 0.08f, 1.2f)) continue;
                        WarStand(o, FxRamp.Steel, SkillFxArt.WarSword, 32, x, y - 8 + 90 * (1 - u * u), U(u, 0, 0.3f) * (1 - 0.5f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v));
                        WarBlow(o, t, at, x, y, 40, seed + i);
                    }
                    WarWave(o, FxRamp.Gold, t, 0.11f, 0.55f, R * 1.7f);
                    WarWave(o, FxRamp.Steel, t, 0.2f, 0.5f, R * 1.2f);
                    WarWave(o, FxRamp.Gold, t, 0.86f, 0.42f, R * 1.5f, 0, 0, 0.6f);
                    Flare(o, FxRamp.Gold, t, 0.11f, 0.3f, 176, 0, 40, seed, 1, true);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.2f, 1.25f, 176, 30, 0, 6);
                    break;
                }
                case "ground_slam":
                {
                    Night(o, FxRamp.Night, t, 0, 0.09f, 0.9f, 0.45f, 0.5f);
                    Quake(o, t, 0.11f, 0.25f);
                    Quake(o, t, 0.24f, 0.2f);
                    Quake(o, t, 0.86f, 0.2f);
                    WarCrest(o, FxRamp.Gold, t, 0.11f, 0.8f, R * 1.3f);
                    if (In(t, 0, 0.5f))
                    {
                        float u = U(t, 0.02f, 0.11f), v = U(t, 0.2f, 0.5f);
                        WarShieldAt(o, 128, 0, 14 + 70 * (1 - u * u), U(u, 0, 0.3f) * (1 - 0.5f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v));
                    }
                    // Two rings of the floor stood on end, the far one higher.
                    WarSlabs(o, t, 0.2f, 0.86f, R * 1.75f, 12, 48, seed, 0, 0, 15, 0.016f);
                    WarSlabs(o, t, 0.15f, 0.8f, R * 0.95f, 8, 36, seed + 5, 0, 0, 0, 0.01f);
                    WarBlow(o, t, 0.11f, 0, 0, 176, seed);
                    WarWave(o, FxRamp.Gold, t, 0.11f, 0.5f, R * 2.5f);
                    WarWave(o, FxRamp.Steel, t, 0.2f, 0.5f, R * 1.8f);
                    WarWave(o, FxRamp.Gold, t, 0.86f, 0.42f, R * 2.2f, 0, 0, 0.5f);
                    Roller(o, FxRamp.Dust, 5, t, 0.13f, 0.8f, 20, R * 2.1f, 68, seed, 0, 0, 0.75f);
                    Roller(o, FxRamp.Dust, 6, t, 0.86f, 0.5f, 20, R * 1.8f, 60, seed + 3, 0, 0, 0.7f);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.3f, 1.3f, 160, 26, 0, 4);
                    break;
                }
            }
        }

        static void WarriorGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "block_stance":
                    if (In(t, 0, 0.24f)) WarShieldAt(o, 56, 0, Body, 1 - 0.5f * U(t, 0.08f, 0.24f), t < 0.08f ? 0 : 1 + (int)(2.9f * U(t, 0.08f, 0.24f)));
                    WarBlow(o, t, 0, 0, Body, 72, c.Seed);
                    WarWave(o, FxRamp.Gold, t, 0, 0.32f, 40);
                    break;
                case "shield_throw":
                    if (In(t, 0, 0.26f)) WarShieldAt(o, 72, 0, Body, 1 - 0.5f * U(t, 0.08f, 0.26f), t < 0.08f ? 0 : 1 + (int)(2.9f * U(t, 0.08f, 0.26f)));
                    WarBlow(o, t, 0, 0, Body, 104, c.Seed);
                    WarWave(o, FxRamp.Gold, t, 0, 0.4f, 58);
                    break;
            }
        }

        // ---- the last arts ----

        // The wall, in five acts: the sword goes in and the crest burns; the fortress stands up, a pair of its parts at a time; the gate
        // goes down and the lord of it stands there; he strikes the floor once; it all comes down as light.
        static void WarriorBulwarkGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float plant = 0.11f, first = 0.34f, crown = 1.24f, strike = 1.72f, fall = 2.3f, life = 3.2f;
            float R = c.Radius;
            int seed = c.Seed;
            Night(o, FxRamp.Night, t, 0, 0.12f, 2.6f, 0.6f, 0.68f);
            Tide(o, FxRamp.Gold, t, plant, 0.4f, 0.3f);
            Quake(o, t, plant, 0.4f);
            WarCrest(o, FxRamp.Gold, t, plant, 2.7f, R * 1.15f);
            WarBlow(o, t, plant, 0, 0, 160, seed);
            WarWave(o, FxRamp.Gold, t, plant, 0.5f, R * 1.5f);

            // Light at the back of it all, up from the floor once it stands.
            if (In(t, first, fall + 0.5f)) Aura(o, FxRamp.Gold, 416, 0, 10, (0.35f + 0.45f * U(t, first, crown)) * (1 - U(t, fall, fall + 0.5f)), true);
            // The parts, from the middle out, "one, two, three": beat, then beat.
            const float beat = 0.15f;
            for (int side = -1; side <= 1; side += 2)
            {
                float late = side > 0 ? 0.02f : 0;
                WarRise(o, FxRamp.Steel, SkillFxArt.WarKeep, 64, t, first + 4 * beat + late, fall + 0.16f + late, side * 212, -14, seed + 6);
                WarRise(o, FxRamp.Steel, SkillFxArt.WarWall, 96, t, first + 3 * beat + late, fall + 0.12f + late, side * 158, 8, seed + 5);
                WarRise(o, FxRamp.Steel, SkillFxArt.WarKeep, 56, t, first + 2 * beat + late, fall + 0.08f + late, side * 126, -2, seed + 4);
                WarRise(o, FxRamp.Steel, SkillFxArt.WarWall, 80, t, first + beat + late, fall + 0.04f + late, side * 88, 18, seed + 3);
            }
            if (In(t, crown - 0.06f, 2.75f))
            {
                // The lord of the place: he comes up behind the gate, and the gate goes down before him.
                float up = Out(U(t, crown - 0.06f, crown + 0.1f)), v = U(t, fall, 2.75f), blow = In(t, strike, strike + 0.12f) ? -5 : In(t, strike - 0.16f, strike) ? 7 * U(t, strike - 0.16f, strike - 0.04f) : 0;
                Aura(o, FxRamp.Gold, 288, 0, 34, up * (1 - v), true);
                WarKnightAt(o, SkillFxArt.KnightGuards, false, SkillFxArt.WarPainted ? 208 : 192, 0, (SkillFxArt.WarPainted ? -180 : -112) + 40 * up + blow, up * (1 - 0.6f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v), WarLift(t, strike - 0.34f, strike - 0.12f, strike - 0.08f, strike), WarStruck(t, strike));
            }
            WarRise(o, FxRamp.Steel, SkillFxArt.WarGate, 96, t, first, crown, 0, 12, seed, true);
            for (int side = -1; side <= 1; side += 2) WarRise(o, FxRamp.Steel, SkillFxArt.WarTower, 44, t, first + 0.06f, fall, side * 62, 4, seed + 2);
            // The near side of it: low walls below, broad and dark, that he looks out over; open before the painted one, whose
            // sword stands there.
            float open = SkillFxArt.WarPainted ? 24 : 0;
            for (int side = -1; side <= 1; side += 2)
            {
                if (open == 0) WarRise(o, FxRamp.Steel, SkillFxArt.WarWall, 96, t, 1.0f, fall + 0.06f, side * 62, -96, seed + 7);
                WarRise(o, FxRamp.Steel, SkillFxArt.WarTower, 40, t, 1.06f, fall + 0.02f, side * (122 - open), -98, seed + 8);
                WarRise(o, FxRamp.Steel, SkillFxArt.WarWall, 96, t, 1.1f, fall + 0.1f, side * (186 - open), -90, seed + 9);
            }
            for (int k = 0; k < 5; k++)
            {
                Quake(o, t, first + 0.08f + beat * k, 0.3f + 0.05f * k);
                WarWave(o, k % 2 == 0 ? FxRamp.Gold : FxRamp.Steel, t, first + 0.08f + beat * k, 0.4f, 90 + 22 * k, 0, 0, 0.5f, 0.8f);
            }
            Blaze(o, FxRamp.Gold, t, crown, 0.26f, 2);
            Flare(o, FxRamp.Gold, t, crown, 0.4f, 256, 0, 40, seed, 1, true);
            // He strikes the floor: the seal of the whole place.
            Quake(o, t, strike, 0.6f, 0.12f);
            Tide(o, FxRamp.Gold, t, strike, 0.45f, 0.34f);
            for (int k = 0; k < 3; k++) WarWave(o, k == 1 ? FxRamp.Steel : FxRamp.Gold, t, strike + 0.07f * k, 0.6f, 208 - 40 * k, 0, 0, 0.15f);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, first, fall + 0.2f, 304, 44, 0, 6);
            // It comes down: the wave of it to the edge of the sight, and the gold of it falling after.
            Blaze(o, FxRamp.Gold, t, fall, 0.36f, 2);
            Quake(o, t, fall, 0.7f, 0.14f);
            Flare(o, FxRamp.Gold, t, fall, 0.36f, 288, 0, 0, seed + 1, 1, true);
            WarWave(o, FxRamp.Gold, t, fall, 0.7f, 220, 0, 0, 0.3f);
            WarWave(o, FxRamp.Steel, t, fall + 0.08f, 0.64f, 170, 0, 0, 0.3f);
            Roller(o, FxRamp.Dust, 12, t, fall, 0.85f, 60, 190, 80, seed, 0, 0, 0.7f);
            Spray(o, FxRamp.Gold, SkillFxArt.Shards, t, fall + 0.02f, 0.7f, 320, 0, 6, seed);
            Drift(o, FxRamp.Gold, SkillFxArt.Falling, t, fall + 0.1f, life, 320, -60, 0, 14, 1, 0.8f);
        }

        // The sword of judgement where he stands: the knight at his back lifts the sword, and at the word lays it on the place.
        static void WarriorRaiseGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float word = 0.38f, gone = 1.5f, end = 1.95f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), v = U(t, gone, end);
            int seed = c.Seed;
            bool left = dx < 0;
            WarCrest(o, FxRamp.Gold, t, 0.09f, 1.3f, 64);
            Quake(o, t, 0.09f, 0.3f);
            WarBlow(o, t, 0.09f, 0, 0, 120, seed);
            WarWave(o, FxRamp.Gold, t, 0.09f, 0.4f, 110);
            if (In(t, 0, end))
            {
                float up = Out(U(t, 0.01f, 0.1f));
                Aura(o, FxRamp.Gold, 288, -dx * 24, 20, 0.95f * up * (1 - v), true);
                // He leans into the word, and settles.
                float lean = t < word ? -4 * U(t, 0.24f, word) : 12 * Out(U(t, word, word + 0.06f));
                if (SkillFxArt.WarPainted)
                    // His sword up between his hands, and into the floor at the word.
                    WarKnightAt(o, SkillFxArt.KnightGuards, left, 208, -dx * 26, -162 + 22 * up - 0.4f * lean, up * (1 - 0.6f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v), WarLift(t, 0.08f, 0.26f, word - 0.07f, word), WarStruck(t, word));
                else WarKnightAt(o, t < word ? SkillFxArt.KnightRaises : SkillFxArt.KnightPoints, left, 176, -dx * 26 + (left ? -1 : 1) * lean, -86 + 22 * up, up * (1 - 0.6f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v), 0, 0);
            }
            WarCleave(o, FxRamp.Steel, t, word - 0.03f, 0.36f, 96, 0, 14, c.Dir * Deg);
            WarCleave(o, FxRamp.Gold, t, word, 0.3f, 68, 0, 14, c.Dir * Deg);
        }

        // Where it falls, in five acts: the place is ruled and the night opens over it; the sword; six more; the light that was in it breaks it;
        // the gold of it comes down over a floor stood on end.
        static void WarriorJudgementGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float drop = 0.3f, land = 0.42f, crack = 1.5f, burst = 1.76f, life = 2.9f;
            float R = c.Radius;
            int seed = c.Seed;
            Night(o, FxRamp.Night, t, 0, 0.12f, 2.3f, 0.6f, 0.7f);
            WarCrest(o, FxRamp.Gold, t, 0.03f, 2.4f, R * 1.35f);
            // The light it hangs in.
            Column(o, FxRamp.Gold, t, 0.04f, 0.9f, 0, 0, t < land ? 56 : 112, 168, 0.8f, true);
            if (In(t, 0.04f, burst + 0.1f)) Aura(o, FxRamp.Gold, 320, 0, 30, (t < land ? 0.6f * U(t, 0.04f, 0.2f) : 1) * (1 - U(t, burst, burst + 0.1f)), true);
            // The floor it strikes: rings of slabs, each further and higher.
            WarSlabs(o, t, land + 0.12f, burst, R * 2.5f, 14, 56, seed + 2, 0, 0, 13, 0.014f);
            WarSlabs(o, t, land + 0.05f, burst + 0.03f, R * 1.6f, 12, 44, seed, 0, 0, 0, 0.01f);
            if (In(t, 0.04f, burst + 0.42f))
            {
                float foot = t < drop ? 62 + 20 * U(t, 0.12f, drop) : t < land ? 82 - 106 * (float)Math.Pow(U(t, drop, land), 2) : -24 + (In(t, land, land + 0.12f) ? 2.5f * Cos(t * 3600) : 0), v = U(t, burst, burst + 0.42f);
                WarStand(o, FxRamp.Steel, SkillFxArt.WarSword, 96, 0, foot, (t < drop ? 0.2f + 0.8f * U(t, 0.04f, 0.2f) : 1) * (1 - 0.4f * v), t < crack ? 0 : t < burst ? 1 : 2 + (int)(1.9f * v));
                if (In(t, drop, land)) for (int i = -1; i <= 1; i++) Column(o, FxRamp.Gold, t, drop - 0.05f, land + 0.1f, i * 26, foot + 40, 12, 128, 0.8f, true);
            }
            // The stroke.
            Blaze(o, FxRamp.Gold, t, land, 0.38f, 2);
            Quake(o, t, land, 0.8f, 0.16f);
            WarBlow(o, t, land, 0, 0, 256, seed);
            Tide(o, FxRamp.Gold, t, land + 0.05f, 0.5f, 0.36f);
            for (int k = 0; k < 3; k++) WarWave(o, k == 1 ? FxRamp.Steel : FxRamp.Gold, t, land + 0.08f * k, 0.62f, 216 - 44 * k, 0, 0, 0.12f);
            Roller(o, FxRamp.Dust, 12, t, land + 0.03f, 0.9f, 20, 170, 76, seed, 0, 0, 0.75f);
            // Six more at the corners, and each of them shakes the floor again.
            for (int n = 0; n < 6; n++)
            {
                int i = n < 2 ? n : n == 2 ? 2 : 8 - n;
                float a = i * 60 + 30, at = 0.66f + 0.1f * n, x = Cos(a) * R * 1.35f, y = Sin(a) * R * 1.35f * WarriorLie, u = U(t, at - 0.09f, at), v = U(t, burst + 0.02f * n, burst + 0.4f);
                if (!In(t, at - 0.09f, burst + 0.4f)) continue;
                WarStand(o, FxRamp.Steel, SkillFxArt.WarSword, 36, x, y - 14 + 120 * (1 - u * u), U(u, 0, 0.3f) * (1 - 0.5f * v), v <= 0 ? t > crack ? 1 : 0 : 1 + (int)(2.9f * v));
                WarBlow(o, t, at, x, y, 88, seed + n);
                WarWave(o, n % 2 == 0 ? FxRamp.Steel : FxRamp.Gold, t, at, 0.4f, 74, x, y);
                Quake(o, t, at, 0.3f);
            }
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, land + 0.2f, burst + 0.2f, 288, 48, 0, 10);
            // The light in it: it swells, and breaks out.
            if (In(t, crack, burst)) Aura(o, FxRamp.Gold, 176 + 48 * U(t, crack, burst), 0, 40, U(t, crack, burst), true);
            Blaze(o, FxRamp.Gold, t, burst, 0.38f, 2);
            Quake(o, t, burst, 0.8f, 0.16f);
            Flare(o, FxRamp.Gold, t, burst, 0.42f, 320, 0, 30, seed + 1, 1, true);
            WarWave(o, FxRamp.Gold, t, burst, 0.75f, 220, 0, 0, 0.1f);
            WarWave(o, FxRamp.Steel, t, burst + 0.08f, 0.7f, 168, 0, 0, 0.1f);
            Spray(o, FxRamp.Gold, SkillFxArt.Shards, t, burst + 0.02f, 0.75f, 336, 0, 20, seed);
            Roller(o, FxRamp.Dust, 10, t, burst, 0.9f, 30, 160, 72, seed + 4, 0, 0, 0.7f);
            Drift(o, FxRamp.Gold, SkillFxArt.Falling, t, burst + 0.15f, life, 320, -64, 0, 16, 1, 0.8f);
        }
    }
}
