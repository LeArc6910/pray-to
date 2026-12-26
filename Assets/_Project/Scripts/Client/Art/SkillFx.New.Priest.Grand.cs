using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the priest's effects (Docs/PlayerMotion.md 4): laid before the fine light itself. What is wide here
    // is always a piece of heaven or of a church: an angel's wings, windows, a bell, the round window as light on the floor,
    // the scalloped ring of a bell's note; it is let down or it rises, never thrown, and it is rung twice.
    static partial class SkillFx
    {
        // ---- the class's great pieces ----

        // Pale things behind a body are held under it by these.
        const uint PriestSoft = 0xA9B3CCu, PriestDim = 0x8088A8u;

        static void PriestPut(List<FxStamp> o, FxRamp ramp, int kind, float size, int variant, int worn, float x, float y, float alpha = 1, bool ground = true, uint tint = 0, float turn = 0)
        {
            if (alpha <= 0.03f || worn > 3) return;
            Put(o, FxShape.OfPriest, ramp, SkillFxArt.Wide(size), SkillFxArt.PriestFrame(kind, variant, worn), x, y, alpha, turn, ground);
            if (tint == 0) return;
            var last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // How far a thing has come together or apart: 3 at from down to 0 after born, and up again to 3 from until on, 4 when it is gone.
        static int PriestWorn(float t, float from, float born, float until, float dying)
        {
            if (t < from || t >= until + dying) return 4;
            return t < from + born ? 3 - (int)(3.99f * (t - from) / born) : t < until ? 0 : 1 + (int)(2.99f * (t - until) / dying);
        }

        // The ring of a bell's note, going out: scalloped, whole while it runs, in flakes as it dies.
        static void PriestNote(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x = 0, float y = 0, float alpha = 1, bool ground = true, float start = 0.22f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            PriestPut(o, ramp, SkillFxArt.PriestNote, 2 * R * (start + (1 - start) * Out(U(u, 0, 0.75f))), 0, u < 0.5f ? 0 : u < 0.68f ? 1 : u < 0.84f ? 2 : 3, x, y, alpha * (u < 0.6f ? 1 : 1.6f - u), ground);
        }

        // Rung twice: the second a little wider, and of the other colour.
        static void PriestPeal(List<FxStamp> o, FxRamp first, FxRamp second, float t, float from, float life, float R, float x = 0, float y = 0, float alpha = 1)
        {
            PriestNote(o, first, t, from, life, R, x, y, alpha);
            PriestNote(o, second, t, from + Again, life, R * 1.18f, x, y, alpha);
        }

        // A crown of rays opening to its size, its rays drawn out one step after another, then breaking.
        static void PriestCrown(List<FxStamp> o, FxRamp ramp, float t, float from, float until, float size, float x, float y, float alpha = 1, bool ground = false, float turn = 0, float dying = 0.24f)
        {
            float u = U(t, from, from + 0.16f);
            PriestPut(o, ramp, SkillFxArt.PriestCrown, size * (0.5f + 0.5f * Out(u)), (int)(u * 3), PriestWorn(t, from, 0.03f, until, dying), x, y, alpha, ground, 0, turn);
        }

        // The round window on the floor, its light let in a step at a time: lines, dim, lit, and blazing from each beat for a moment.
        static void PriestFloor(List<FxStamp> o, float t, float from, float until, float size, float x, float y, float alpha, int lit, float beat, float dying = 0.4f, float turn = 0)
        {
            if (t >= beat && t < beat + 0.12f) lit = 3;
            PriestPut(o, FxRamp.Gold, SkillFxArt.PriestRose, size * (0.55f + 0.45f * Out(U(t, from, from + 0.2f))), lit, PriestWorn(t, from, 0.1f, until, dying), x, y, alpha, true, lit == 3 ? 0u : PriestSoft, turn);
        }

        // One window rising out of the floor to its height, dark at first; lit is when its light comes on.
        static void PriestPane(List<FxStamp> o, float t, float from, float until, float width, float x, float foot, float lit, float beat, float alpha = 1, float dying = 0.4f)
        {
            if (t < from) return;
            float tall = SkillFxArt.Wide(width) * SkillFxArt.PriestPaneTall;
            int glow = t < lit ? (t < lit - 0.2f ? 0 : 1) : t < lit + 0.14f || t >= beat && t < beat + 0.16f ? 3 : 2;
            PriestPut(o, FxRamp.Gold, SkillFxArt.PriestPane, width, glow, PriestWorn(t, from, 0.14f, until, dying), x, foot + tall / 2 - 22 * (1 - Out(U(t, from, from + 0.22f))), alpha, true, glow == 3 ? 0xE0E2EAu : PriestSoft);
        }

        // The bell, hanging from nothing: it swings, and its clapper is at one side or the other; white for a moment where struck.
        static void PriestBell(List<FxStamp> o, float t, float from, float until, float width, float x, float y, float struck, float every, float alpha = 1, float dying = 0.36f)
        {
            if (t < from) return;
            float since = t - struck, calm = since < 0 ? 0.4f : (float)Math.Exp(-1.3f * since), swing = (float)Math.Cos((t - struck) * Math.PI / every) * 15 * calm;
            int clapper = since >= 0 && (since < 0.08f || In(since, Again, Again + 0.07f)) ? 3 : swing > 4 ? 2 : swing < -4 ? 0 : 1;
            PriestPut(o, FxRamp.Gold, SkillFxArt.PriestBell, width, clapper, PriestWorn(t, from, 0.1f, until, dying), x + swing * width * 0.009f, y + 26 * (1 - Out(U(t, from, from + 0.2f))), alpha, true, clapper == 3 ? 0u : 0xC4C8D8u, swing);
        }

        // From one pose of the angel or the wings to another, between two moments; they are chained, the later over the earlier.
        static float PriestInto(float pose, float to, float t, float from, float over)
        {
            float u = U(t, from, from + over);
            return pose + (to - pose) * u * u * (3 - 2 * u);
        }

        // The painted wings are drawn a little smaller on their canvas than the others were.
        static void PriestSpan(List<FxStamp> o, float width, float pose, int worn, float x, float y, uint tint, bool behind = true, float turn = 0) =>
            PriestPut(o, Holy, SkillFxArt.PriestSpan, SkillFxArt.PriestPainted ? width * 1.12f : width, SkillFxArt.PriestPose(pose), worn, x, y, 1, behind, tint, turn);

        // What the painted ones are dimmed by: warm, for they are gold and not silver.
        static uint PriestWarm => SkillFxArt.PriestPainted ? 0xC8BCA6u : PriestSoft;

        // The angel: its pose, and how far it has come together.
        static void PriestSeraph(List<FxStamp> o, float width, float pose, int worn, float x, float y, float alpha = 1, bool bright = false) =>
            PriestPut(o, Holy, SkillFxArt.PriestAngel, width, SkillFxArt.PriestPose(pose), worn, x, y, alpha, true, bright ? SkillFxArt.PriestPainted ? 0xE4DAC8u : 0xD8DCE8u : PriestWarm);

        // Clouds of an opened heaven: gold from within, drawn apart to either side.
        static void PriestClouds(List<FxStamp> o, float t, float from, float until, float x, float y, float apart, float width, int seed, float alpha = 0.8f, float dying = 0.7f)
        {
            if (!In(t, from, until + dying)) return;
            float open = Out(U(t, from, from + 0.6f)), worn = U(t, until, until + dying);
            for (int i = 0; i < 6; i++)
            {
                int side = i % 2 == 0 ? -1 : 1, row = i / 2;
                Bank(o, FxRamp.Gold, width * (1 - 0.14f * row), x + side * (apart * (0.35f + 0.65f * open) + row * 26 + 3 * (float)Math.Sin(t * 1.3f + i)), y - row * 20 + 2 * (float)Math.Sin(t + i * 2), seed + i, (int)(worn * 3.9f), alpha * U(t, from, from + 0.2f) * (1 - 0.5f * worn), true, (row & 1) == 0);
                var last = o[o.Count - 1];
                last.Tint = PriestDim;
                o[o.Count - 1] = last;
            }
        }

        // ---- a skill's great layer ----

        static void PriestGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), R = c.Radius;
            float sx = dx * 15, sy = Body + 4 + dy * 12;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: the crown the arrow is let go through.
                case "holy_bolt":
                    Aura(o, FxRamp.Gold, 144, sx, 2, 0.9f * U(t, 0, 0.04f) * (1 - U(t, 0.16f, 0.6f)), true, true);
                    PriestCrown(o, FxRamp.Gold, t, 0, 0.3f, 88, sx, sy, 0.95f, true, 20 * t);
                    PriestNote(o, Holy, t, 0.02f, 0.4f, 44, sx, 2);
                    PriestNote(o, FxRamp.Gold, t, 0.02f + Again, 0.44f, 54, sx, 2);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.05f, 0.66f, 64, 26, sx, 8, 0.9f);
                    break;
                // 3: green light let down on the open hand, and two notes along the floor.
                case "heal":
                    Aura(o, FxRamp.Heal, 144, 0, 0, 0.9f * PriestSwell(t, 0, 0.12f, 0.42f, 0.82f), true, true);
                    Column(o, FxRamp.Heal, t, 0.1f, 0.74f, 0, -4, 52, 112, 0.6f, true);
                    PriestPeal(o, FxRamp.Heal, Holy, t, 0.14f, 0.46f, 52);
                    PriestCrown(o, FxRamp.Heal, t, 0.06f, 0.56f, 80, 0, 44, 0.9f, true, 24 * t);
                    Drift(o, FxRamp.Heal, SkillFxArt.Motes, t, 0.12f, 0.82f, 80, 40, 0, 14);
                    break;
                // 5: a crown as wide as a room comes down over the head and settles on the floor.
                case "blessing":
                {
                    float set = U(t, 0.34f, 0.5f);
                    Aura(o, FxRamp.Gold, 160, 0, 0, 0.85f * PriestSwell(t, 0, 0.14f, 0.55f, 0.92f), true, true);
                    Column(o, FxRamp.Gold, t, 0.12f, 0.72f, 0, -4, 44, 112, 0.55f, true);
                    PriestCrown(o, FxRamp.Gold, t, 0.04f, 0.66f, 128, 0, 40 * (1 - set * set), 1, true, 30 * t);
                    PriestPeal(o, Holy, FxRamp.Gold, t, 0.5f - Again, 0.42f, 56);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.3f, 0.92f, 96, 36, 0, 10);
                    break;
                }
                // 8: a pair of wings shut round the body, and open again as the ring stands.
                case "holy_shield":
                {
                    float pose = PriestInto(PriestInto(2, 0, t, 0.02f, 0.2f), 1.75f, t, 0.46f, 0.2f);
                    Aura(o, FxRamp.Gold, 152, 0, 0, 0.85f * PriestSwell(t, 0, 0.1f, 0.5f, 0.82f), true, true);
                    PriestSpan(o, 144, pose, PriestWorn(t, 0, 0.06f, 0.56f, 0.24f), 0, Body + 14, PriestWarm);
                    PriestPeal(o, FxRamp.Gold, Holy, t, 0.26f, 0.4f, 50);
                    PriestCrown(o, FxRamp.Gold, t, 0.26f, 0.58f, 120, 0, 0, 0.8f, true, -30 * t);
                    Spray(o, FxRamp.Gold, SkillFxArt.Outward, t, 0.28f, 0.36f, 112, 0, Body, seed, 0.9f, true);
                    break;
                }
                // 11: the round window's lines run out under the ring that sweeps the floor clean.
                case "purify":
                {
                    float r = Math.Min(R > 0 ? R : 80, 110);
                    Night(o, FxRamp.Night, t, 0, 0.1f, 0.42f, 0.4f, 0.5f);
                    Tide(o, FxRamp.Gold, t, 0.3f, 0.5f, 0.4f, 2);
                    Quake(o, t, 0.3f, 0.2f);
                    PriestFloor(o, t, 0.08f, 0.72f, 2.1f * r, 0, 0, 0.75f, t < 0.3f ? 0 : 1, 0.3f, 0.34f, -40 * Out(U(t, 0.05f, 0.4f)));
                    PriestPeal(o, Holy, FxRamp.Gold, t, 0.3f, 0.52f, r * 1.12f);
                    Aura(o, FxRamp.Gold, 2.6f * r, 0, 0, 0.8f * PriestSwell(t, 0.05f, 0.32f, 0.44f, 0.9f), true);
                    Roller(o, Holy, 9, t, 0.32f, 0.62f, r * 0.7f, r * 1.5f, 44, seed, 0, 0, 0.42f);
                    Spray(o, Holy, SkillFxArt.Outward, t, 0.31f, 0.46f, 2.2f * r, 0, 0, seed, 1, true);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.4f, 1.08f, 160, 44, 0, 10);
                    break;
                }
                // 15: the staff struck down: the floor answers in rings.
                case "holy_spring":
                    Night(o, FxRamp.Night, t, 0, 0.08f, 0.5f, 0.45f, 0.48f);
                    Tide(o, FxRamp.Gold, t, 0.07f, 0.42f, 0.3f);
                    Quake(o, t, 0.07f, 0.2f);
                    Aura(o, FxRamp.Gold, 208, 0, 0, 0.85f * PriestSwell(t, 0.04f, 0.1f, 0.4f, 0.95f), true, true);
                    PriestPeal(o, FxRamp.Gold, Holy, t, 0.07f, 0.52f, 84);
                    PriestCrown(o, FxRamp.Gold, t, 0.07f, 0.5f, 144, 0, 0, 0.85f, true, 20 * t);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.12f, 0.95f, 144, 44, 0, 8);
                    break;
                // 19: the bell itself, over the head, and its two notes.
                case "holy_nova":
                {
                    const float go = 0.05f;
                    Night(o, FxRamp.Night, t, 0, 0.05f, 0.62f, 0.45f, 0.5f);
                    Tide(o, FxRamp.Gold, t, go, 0.3f, 0.36f);
                    Tide(o, FxRamp.Gold, t, go + Again, 0.5f, 0.42f, 2);
                    Quake(o, t, go, 0.25f);
                    Quake(o, t, go + Again, 0.2f);
                    Aura(o, FxRamp.Gold, 256, 0, 0, 0.9f * U(t, 0, go) * (1 - U(t, 0.5f, 1.05f)), true);
                    PriestPeal(o, Holy, FxRamp.Gold, t, go, 0.6f, R * 1.3f);
                    PriestNote(o, Holy, t, go + 2 * Again, 0.55f, R * 1.5f, 0, 0, 0.7f);
                    Flare(o, FxRamp.Gold, t, go, 0.26f, 144, 0, 30, seed, 1, true);
                    Roller(o, Holy, 8, t, go + 0.02f, 0.75f, R * 0.8f, R * 1.7f, 44, seed, 0, 0, 0.42f);
                    PriestBell(o, t, 0, 0.8f, 96, 0, 60, go, Again);
                    Spray(o, FxRamp.Gold, SkillFxArt.Outward, t, go + 0.02f, 0.46f, 2.4f * R, 0, 0, seed, 1, true);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.3f, 1.15f, 176, 48, 0, 10);
                    break;
                }
                // 23: the angel as tall as a house, come down behind whoever asked for it, and its wings opened over them.
                case "guardian_angel":
                {
                    const float come = 0.12f, opened = 0.5f;
                    // The painted one is seen whole, face and halo, on a screen lying on its side too.
                    bool whole = SkillFxArt.PriestPainted;
                    Night(o, FxRamp.Night, t, 0, 0.12f, 1.05f, 0.4f, 0.6f);
                    Tide(o, FxRamp.Gold, t, come, 0.35f, 0.3f);
                    Tide(o, FxRamp.Gold, t, opened, 0.55f, 0.42f);
                    Quake(o, t, opened, 0.25f);
                    Column(o, FxRamp.Gold, t, 0.05f, 1.2f, 0, -6, 96, 144, 0.6f, true);
                    Aura(o, FxRamp.Gold, 256, 0, 0, 0.85f * PriestSwell(t, 0.05f, 0.3f, 0.95f, 1.38f), true, true);
                    PriestPeal(o, FxRamp.Gold, Holy, t, opened, 0.6f, 104);
                    Flare(o, FxRamp.Gold, t, opened, 0.26f, 176, 0, 46, seed, 1, true);
                    Roller(o, Holy, 8, t, opened + 0.02f, 0.75f, 64, 140, 52, seed, 0, -4, 0.45f);
                    PriestSeraph(o, whole ? 176 : 232, PriestInto(PriestInto(0, 2, t, 0.36f, 0.2f), 3, t, 0.72f, 0.4f), PriestWorn(t, come - 0.06f, 0.2f, 1.02f, 0.34f), 0, (whole ? 0 : 40) + 34 * (1 - Out(U(t, 0.06f, 0.4f))) + 12 * U(t, 1, 1.38f), 1, In(t, opened, opened + 0.16f));
                    PriestFeathers(o, 14, t, opened, 1.38f, 96, 54, seed + 3, 0, 0, 14);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.2f, 1.38f, 208, 46, 0, 14);
                    break;
                }
                // 28: a chapel raised round one who kneels: its floor, then window after window, lit from the middle out.
                case "faith_aura":
                {
                    const float full = 0.42f;
                    Night(o, FxRamp.Night, t, 0, 0.12f, 1.16f, 0.39f, 0.62f);
                    Tide(o, FxRamp.Gold, t, full, 0.6f, 0.4f);
                    Quake(o, t, full, 0.25f);
                    PriestFloor(o, t, 0.04f, 1.14f, 288, 0, -4, 0.8f, t < full - 0.2f ? 0 : t < full ? 1 : 2, full, 0.4f);
                    for (int k = 2; k >= 0; k--)
                        for (int side = -1; side <= (k == 0 ? -1 : 1); side += 2)
                            PriestPane(o, t, 0.08f + 0.07f * k, 1.1f + 0.05f * k, 56 - 8 * k, side * k * 50, 10 - 5 * k, full + 0.1f * k, full + 0.36f, 0.95f, 0.34f);
                    for (int side = -1; side <= 1; side += 2) Column(o, FxRamp.Gold, t, full + 0.1f, 1.4f, side * 74, -34, 36, 128, 0.7f, true);
                    Column(o, FxRamp.Gold, t, full, 1.45f, 0, -6, 60, 144, 0.55f, true);
                    PriestPeal(o, FxRamp.Gold, Holy, t, full, 0.66f, 128);
                    PriestNote(o, FxRamp.Gold, t, full + 0.5f, 0.56f, 150, 0, 0, 0.8f);
                    Roller(o, Holy, 8, t, full, 0.8f, 76, 150, 52, seed, 0, -4, 0.4f);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.2f, 1.55f, 256, 52, 0, 10);
                    break;
                }
                // 32: hoops of chain as wide as the field, hauled shut.
                case "light_chain":
                {
                    const float haul = 0.18f, tight = 0.3f;
                    float shut = Out(U(t, haul - 0.04f, tight)), aim = 46;
                    Night(o, FxRamp.Night, t, 0, 0.08f, 0.8f, 0.4f, 0.6f);
                    Tide(o, FxRamp.Gold, t, tight, 0.5f, 0.44f);
                    Quake(o, t, tight, 0.3f, 0.1f);
                    Aura(o, FxRamp.Gold, 288, dx * aim, dy * aim * 0.8f, 0.9f * PriestSwell(t, 0, 0.12f, 0.6f, 1.1f), true);
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.03f * i, r = (92 - 22 * i) * (1.35f - 0.35f * Out(U(t, at, at + 0.14f)) - (0.42f - 0.07f * i) * shut);
                        PriestPut(o, i == 1 ? Holy : FxRamp.Gold, SkillFxArt.PriestLinks, 2 * r, (int)(t * 12 + i) & 1, PriestWorn(t, at, 0.05f, 0.78f + 0.05f * i, 0.3f), dx * aim, dy * aim * 0.8f, 1, true, i == 1 ? PriestSoft : 0u, (i % 2 == 0 ? 60 : -60) * shut);
                    }
                    Flare(o, FxRamp.Gold, t, tight, 0.26f, 192, dx * aim, dy * aim * 0.8f, seed, 1, true);
                    PriestPeal(o, Holy, FxRamp.Gold, t, tight, 0.56f, 116, dx * aim, dy * aim * 0.8f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = c.Dir * Deg + 45 + 90 * i;
                        Column(o, FxRamp.Gold, t, tight + 0.04f * i, 1f + 0.05f * i, dx * aim + Cos(a) * 74, dy * aim * 0.8f + Sin(a) * 44, 36, 136, 0.8f, true);
                    }
                    Roller(o, Holy, 8, t, tight, 0.7f, 70, 140, 48, seed, dx * aim, dy * aim * 0.8f, 0.42f);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, tight, 1.2f, 224, 46, dx * aim, dy * aim * 0.8f + 8);
                    break;
                }
                // 37: wings as wide as the field thrown up with the arms, and beaten down: green light over everything, twice.
                case "great_heal":
                {
                    const float top = 0.28f, down = 0.66f;
                    float r = Math.Min(R > 0 ? R : 90, 110);
                    // Up with the arms, down over everyone, and slowly shut.
                    float pose = PriestInto(PriestInto(PriestInto(0, 3, t, 0.04f, top - 0.02f), 1.5f, t, down - 0.12f, 0.16f), 0, t, 1, 0.5f);
                    Night(o, FxRamp.Night, t, 0, 0.12f, 1.1f, 0.5f, 0.64f);
                    Tide(o, FxRamp.Heal, t, top, 0.36f, 0.34f);
                    Tide(o, FxRamp.Heal, t, down, 0.75f, 0.5f);
                    Quake(o, t, top, 0.15f);
                    Quake(o, t, down, 0.3f, 0.1f);
                    Blaze(o, FxRamp.Heal, t, down, 0.2f, 2);
                    Column(o, FxRamp.Heal, t, 0.14f, 1.4f, 0, -8, 72, 144, 0.6f, true);
                    Aura(o, FxRamp.Heal, 1.9f * r, 0, 0, 0.95f * PriestSwell(t, 0.05f, 0.25f, 1.05f, 1.55f), true, true);
                    PriestSpan(o, SkillFxArt.PriestPainted ? 214 : 256, pose, PriestWorn(t, 0, 0.12f, 1.14f, 0.38f), 0, SkillFxArt.PriestPainted ? 4 + 2 * pose : Body + 18 + 8 * pose, t >= down && t < down + 0.14f ? 0u : PriestWarm);
                    PriestNote(o, Holy, t, top, 0.45f, r * 0.9f);
                    PriestPeal(o, FxRamp.Heal, Holy, t, down, 0.68f, r * 1.15f);
                    PriestNote(o, FxRamp.Heal, t, down + 2.4f * Again, 0.6f, r * 1.5f, 0, 0, 0.8f);
                    Flare(o, FxRamp.Heal, t, down, 0.3f, 208, 0, 10, seed, 1, true);
                    for (int i = 0; i < 6; i++) Column(o, i % 2 == 0 ? FxRamp.Heal : FxRamp.Gold, t, down + 0.05f * i, 1.36f + 0.03f * i, Cos(i * 60 + 30) * r, Sin(i * 60 + 30) * r * 0.62f, 28, 120, 0.8f, true);
                    PriestFeathers(o, 5, t, down, 1.6f, 100, 56, seed + 3, 0, 0, 14);
                    Drift(o, FxRamp.Heal, SkillFxArt.Motes, t, 0.3f, 1.6f, 208, 56, 0, 12);
                    break;
                }
                case "resurrection": PriestHeavenGrand(t, o, seed); break;
                case "heavens_grace": PriestCallingGrand(t, o, seed); break;
            }
        }

        // 부활의 빛. The world goes dark. Heaven is opened and an angel of six wings comes down out of it, shut; its wings go
        // out pair by pair. Three times it is rung, and each time more of the floor is a church's and more pillars stand.
        // It shuts its wings, and it is dark. Then all of it at once, and it goes up again in feathers.
        static void PriestHeavenGrand(float t, List<FxStamp> o, int seed)
        {
            bool whole = SkillFxArt.PriestPainted;
            const float open = 0.3f, wings = 0.62f, still = 2.2f, last = 2.45f, leave = 3.35f, life = 4.3f;
            float hush = U(t, still, still + 0.12f) * (1 - U(t, last, last + 0.03f)), ay = (whole ? -8 : 46) + 40 * (1 - Out(U(t, open, wings + 0.1f))) + 26 * U(t, leave, life);
            Night(o, FxRamp.Night, t, 0, 0.26f, 3.5f, 0.75f, 0.8f);
            Tide(o, FxRamp.Gold, t, open, 0.4f, 0.3f);
            Tide(o, FxRamp.Gold, t, wings, 0.45f, 0.42f);

            // Drawn up out of the floor: a crown shut on the staff.
            if (t < open + 0.06f)
            {
                PriestPut(o, FxRamp.Gold, SkillFxArt.PriestNote, 320 * (1 - 0.85f * U(t, 0, open)), 0, 0, 0, 6, U(t, 0, 0.1f));
                PriestPut(o, Holy, SkillFxArt.PriestNote, 224 * (1 - 0.85f * U(t, 0.05f, open)), 0, 0, 0, 6, U(t, 0.05f, 0.12f));
                Aura(o, FxRamp.Gold, 160, 0, Body + 8, 0.9f * U(t, 0, open));
            }
            // The floor: the great window, a step more of it at every stroke.
            int stroke = t < wings ? -1 : Math.Min(3, (int)((t - wings) / 0.4f));
            float struck = stroke < 0 ? 99 : wings + 0.4f * stroke;
            if (t < still + 0.1f) PriestFloor(o, t, open + 0.1f, still, 256 + 64 * Math.Max(0, stroke), 0, -8, 0.85f, stroke < 1 ? stroke + 1 : 2, struck, 0.12f);
            PriestClouds(o, t, open, 3.2f, 0, 84, 96, 152, seed, 0.85f);
            // The light it comes down in, and what stands round it.
            Column(o, FxRamp.Gold, t, open, still + 0.16f, 0, -14, 132, 200, 0.62f, true);
            if (t < last)
                for (int i = 0; i < 8; i++)
                {
                    // Two more at each stroke, from the outside in front to the far side.
                    int pair = i / 2, side = i % 2 == 0 ? -1 : 1;
                    float from = wings + 0.4f * pair, far = pair == 0 ? 84 : pair == 1 ? 126 : pair == 2 ? 58 : 104, deep = pair == 0 ? -18 : pair == 1 ? 6 : pair == 2 ? -46 : -54;
                    Column(o, pair % 2 == 0 ? FxRamp.Gold : Holy, t, from, still + 0.14f, side * far, deep, 34, 176, 0.75f, true);
                }
            // The strokes: its wings opened, then three more.
            Blaze(o, FxRamp.Gold, t, wings, 0.24f, 2);
            Flare(o, FxRamp.Gold, t, open, 0.36f, 224, 0, 70, seed, 1, true);
            for (int i = 0; i < 4; i++)
            {
                float at = wings + 0.4f * i;
                Quake(o, t, at, i == 0 ? 0.4f : 0.2f + 0.05f * i, 0.1f);
                PriestPeal(o, i % 2 == 0 ? FxRamp.Gold : Holy, i % 2 == 0 ? Holy : FxRamp.Gold, t, at, 0.5f, 116 + 22 * i, 0, -4);
                if (i > 0) Tide(o, FxRamp.Gold, t, at, 0.34f, 0.24f + 0.05f * i);
            }
            Roller(o, Holy, 9, t, wings + 0.02f, 0.9f, 72, 170, 64, seed, 0, -6, 0.42f);
            Drift(o, FxRamp.Gold, SkillFxArt.Falling, t, open + 0.1f, still, 320, -80, 0, 20, 0.8f, 0.5f, true);

            // Dark, and a ring going in instead of out.
            if (In(t, still, last)) PriestPut(o, FxRamp.Gold, SkillFxArt.PriestNote, 384 * (1 - 0.8f * U(t, still, last)), 0, 0, 0, 0, 0.9f);

            // The last.
            Blaze(o, FxRamp.Gold, t, last, 0.38f, 2);
            Tide(o, FxRamp.Gold, t, last, 1.1f, 0.7f, 2);
            Quake(o, t, last, 0.8f, 0.3f);
            if (t >= last)
            {
                PriestFloor(o, t, last - 0.2f, leave + 0.15f, 448, 0, -8, 1, t < last + 0.4f ? 3 : t < last + 0.75f ? 2 : 1, last, 0.75f);
                Column(o, FxRamp.Gold, t, last, last + 0.95f, 0, -18, 176, 224, 0.62f, true);
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36 + 18, far = i % 2 == 0 ? 132 : 84;
                Column(o, i % 2 == 0 ? FxRamp.Gold : Holy, t, last + 0.02f * i, last + 0.9f + 0.03f * i, Cos(a) * far, Sin(a) * far * 0.5f - 10, 36, 184, 0.85f, true);
            }
            Flare(o, FxRamp.Gold, t, last, 0.45f, 384, 0, 30, seed + 1, 1, true);
            for (int i = 0; i < 3; i++) PriestNote(o, i % 2 == 0 ? Holy : FxRamp.Gold, t, last + Again * i, 0.75f, 216 - 26 * i, 0, -4);
            Roller(o, Holy, 10, t, last + 0.03f, 1.1f, 96, 210, 80, seed + 1, 0, -6, 0.42f);
            Spray(o, Holy, SkillFxArt.Outward, t, last + 0.02f, 0.6f, 384, 0, 6, seed, 1, true);
            // The angel, before all of its light.
            float pose = PriestInto(0, 2, t, wings - 0.12f, 0.2f);
            // Thrown up at every stroke and let down again.
            if (stroke > 0) pose += PriestSwell(t, struck - 0.02f, struck + 0.08f, struck + 0.12f, struck + 0.36f);
            pose = PriestInto(PriestInto(pose, 0, t, still - 0.04f, 0.16f), 3, t, last - 0.02f, 0.12f);
            if (t > last + 0.5f) pose -= 0.3f * (1 - (float)Math.Cos((t - last - 0.5f) * 5));
            PriestSeraph(o, t >= last ? (whole ? 256 : 312) : whole ? 224 : 272, pose, PriestWorn(t, open, 0.26f, leave, 0.8f), 0, ay + pose + 2 * (float)Math.Sin(t * 3) + (t >= last ? (whole ? -6 : 6) : 0), 1 - 0.45f * hush, t - struck < 0.12f && t >= wings || In(t, last, last + 0.3f));
            PriestFeathers(o, 26, t, last + 0.1f, life, 150, 80, seed + 5, 0, -6, 16);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, open + 0.2f, still, 288, 60, 0, 10);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, last + 0.1f, life, 384, 64, 0, 10, 1, 0.8f);
        }

        // 천상의 은총, where the priest stands. A bell comes down out of the dark and is rung; at that a cathedral stands up round
        // the priest, window by window, still unlit. Rung again, its light comes on from one side to the other while pillars
        // of light walk round the nave. All of it goes out, but the bell. The last stroke is every window at once.
        static void PriestCallingGrand(float t, List<FxStamp> o, int seed)
        {
            const float open = 0.12f, sent = 0.4f, again = 0.98f, hushed = 2.3f, last = 2.5f, leave = 3.3f, life = 4.3f;
            float hush = U(t, hushed, hushed + 0.1f) * (1 - U(t, last, last + 0.03f));
            Night(o, FxRamp.Night, t, 0, 0.2f, 3.5f, 0.75f, 0.8f);
            Tide(o, FxRamp.Gold, t, sent, 0.45f, 0.4f);
            Tide(o, FxRamp.Gold, t, again, 0.5f, 0.44f);
            Aura(o, FxRamp.Gold, 224, 0, 62, 0.95f * PriestSwell(t, 0, open + 0.1f, sent, sent + 0.4f), true);

            // The floor of the church.
            if (t < last) PriestFloor(o, t, sent, hushed, t < again ? 288 : 384, 0, -12, 0.85f, t < again ? 0 : t < again + 0.4f ? 1 : 2, t < again ? 99 : again, 0.12f, 8 * t);
            else PriestFloor(o, t, last - 0.2f, leave + 0.15f, 448, 0, -12, 1, t < last + 0.4f ? 3 : t < last + 0.75f ? 2 : 1, last, 0.75f, 8 * t);

            // The windows: seven, the middle ones the tallest; behind the bell nothing but light.
            for (int k = 3; k >= 0; k--)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (k == 3 && t < again) continue;
                    int along = side < 0 ? 3 - k : 4 + k;
                    float from = k == 3 ? again : sent + 0.09f * k, lit = again + 0.08f + 0.14f * along, x = side * (28 + 42 * k), foot = 4 - 8 * k;
                    float beat = t >= last ? last : again + 0.28f * (float)Math.Floor((t - again) / 0.28f) + 0.035f * along;
                    if (hush > 0.4f) lit = 99;
                    PriestPane(o, t, from, leave + 0.06f * k, 56 - 4 * k, x, foot, lit, t < last && along % 3 != (int)(t / 0.28f) % 3 ? 99 : beat, 1 - 0.3f * hush, 0.7f);
                }

            // The pillars walking round the nave, more of them after the second stroke.
            int pillars = t < again ? 4 : 6;
            if (In(t, sent + 0.1f, hushed + 0.15f))
                for (int i = 0; i < pillars; i++)
                {
                    float a = 70 * (t - sent) + i * 360f / pillars, from = i % 2 == 0 && t >= again ? sent + 0.1f : t < again ? sent + 0.1f : again;
                    Column(o, i % 2 == 0 ? FxRamp.Gold : Holy, t, from, hushed + 0.14f, Cos(a) * 118, Sin(a) * 52 - 18, 28, 168, 0.7f, true);
                }
            Column(o, FxRamp.Gold, t, open, hushed + 0.14f, 0, -14, 72, 176, 0.6f, true);

            Flare(o, FxRamp.Gold, t, open, 0.3f, 192, 0, 62, seed, 1, true);
            Blaze(o, FxRamp.Gold, t, sent, 0.22f, 2);
            Quake(o, t, sent, 0.4f, 0.12f);
            PriestPeal(o, FxRamp.Gold, Holy, t, sent, 0.6f, 124, 0, -4);
            Roller(o, Holy, 7, t, sent + 0.02f, 0.85f, 72, 160, 60, seed, 0, -8, 0.42f);
            Blaze(o, FxRamp.Gold, t, again, 0.26f, 2);
            Quake(o, t, again, 0.45f, 0.14f);
            PriestNote(o, Holy, t, again, 0.66f, 156, 0, -4);
            Quake(o, t, again + 0.7f, 0.3f, 0.1f);
            Tide(o, FxRamp.Gold, t, again + 0.7f, 0.5f, 0.4f);
            PriestNote(o, FxRamp.Gold, t, again + 0.7f, 0.56f, 176, 0, -4);
            Drift(o, FxRamp.Gold, SkillFxArt.Falling, t, open, again + 0.7f, 320, -80, 0, 20, 0.8f, 0.5f, true);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, sent, hushed, 224, 60, 0, 10);

            // The last.
            Blaze(o, FxRamp.Gold, t, last, 0.38f, 2);
            Tide(o, FxRamp.Gold, t, last, 1.1f, 0.7f, 2);
            Quake(o, t, last, 0.8f, 0.3f);
            Column(o, FxRamp.Gold, t, last, last + 0.95f, 0, -18, 104, 224, 0.6f, true);
            for (int i = 0; i < 6; i++)
            {
                float a = 70 * (t - sent) + i * 60;
                Column(o, i % 2 == 0 ? FxRamp.Gold : Holy, t, last + 0.02f * i, last + 0.95f, Cos(a) * (118 + 60 * U(t, last, last + 0.9f)), Sin(a) * 56 - 18, 40, 184, 0.85f, true);
            }
            Flare(o, FxRamp.Gold, t, last, 0.45f, 320, 0, 30, seed + 1, 1, true);
            for (int i = 0; i < 2; i++) PriestNote(o, i % 2 == 0 ? FxRamp.Gold : Holy, t, last + Again * i, 0.75f, 206 - 34 * i, 0, -4);
            Roller(o, Holy, 7, t, last + 0.03f, 1.1f, 96, 210, 72, seed + 1, 0, -8, 0.4f);
            Spray(o, FxRamp.Gold, SkillFxArt.Outward, t, last + 0.02f, 0.6f, 304, 0, 6, seed, 1, true);
            // The bell over it all.
            float struck = t < again - 0.05f ? sent : t < again + 0.7f ? again : t < last ? again + 0.7f : last;
            PriestBell(o, t, open, leave, t >= last ? 128 : 112, 0, 74 + 24 * U(t, leave, life), struck, t >= last ? 0.4f : 0.29f, 1, 0.7f);
            PriestFeathers(o, 22, t, last + 0.1f, life, 150, 80, seed + 5, 0, -6, 16);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, last + 0.1f, life, 384, 64, 0, 10, 1, 0.8f);
        }

        // The great layer of what flies: the arrow in a crown of its own, wings at its back.
        static void PriestGrandShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "holy_bolt") return;
            float way = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            Aura(o, FxRamp.Gold, 104, 0, -Body, 0.9f, true, true);
            Aura(o, FxRamp.Gold, 72, 0, 0, 0.8f);
            PriestSpan(o, 64, 2.5f + 0.5f * (float)Math.Sin(t * 28), 0, -dx * 9, -dy * 9, 0, false, way - 90);
            PriestPut(o, FxRamp.Gold, SkillFxArt.PriestCrown, 40, 2, 0, dx * 2, dy * 2, 0.9f, false, 0, 200 * t);
        }

        // The great layer of where it lands. A skill that lands on many lays less for each.
        static void PriestGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "holy_bolt":
                    Aura(o, FxRamp.Gold, 136, 0, -4, 0.95f * (1 - U(t, 0.12f, 0.6f)), true, true);
                    PriestCrown(o, FxRamp.Gold, t, 0, 0.26f, 96, 0, 0, 1, false, 40 * t);
                    PriestPeal(o, Holy, FxRamp.Gold, t, 0, 0.42f, 46, 0, -6);
                    Column(o, FxRamp.Gold, t, 0.02f, 0.5f, 0, -8, 32, 104, 0.7f, true);
                    Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.06f, 0.8f, 72, 34, 0, 4);
                    break;
                case "heal":
                    Aura(o, FxRamp.Heal, 144, 0, 0, 0.9f * PriestSwell(t, 0, 0.08f, 0.5f, 0.9f), true, true);
                    Column(o, FxRamp.Heal, t, 0, 0.7f, 0, -4, 48, 120, 0.7f, true);
                    PriestPeal(o, FxRamp.Heal, Holy, t, 0.06f, 0.46f, 48);
                    Drift(o, FxRamp.Heal, SkillFxArt.Motes, t, 0.1f, 0.9f, 72, 44, 0, 12);
                    break;
                case "blessing":
                    Aura(o, FxRamp.Gold, 136, 0, 0, 0.85f * PriestSwell(t, 0, 0.08f, 0.5f, 0.9f), true, true);
                    PriestCrown(o, FxRamp.Gold, t, 0, 0.6f, 88, 0, 0, 0.9f, true, 30 * t);
                    Column(o, FxRamp.Gold, t, 0, 0.6f, 0, -4, 36, 112, 0.6f, true);
                    break;
                case "holy_shield":
                    Aura(o, FxRamp.Gold, 128, 0, 0, 0.85f * PriestSwell(t, 0, 0.08f, 0.4f, 0.8f), true, true);
                    PriestSpan(o, 104, PriestInto(PriestInto(1.5f, 0, t, 0, 0.16f), 1.5f, t, 0.44f, 0.2f), PriestWorn(t, 0, 0.05f, 0.5f, 0.24f), 0, Body + 10, PriestWarm);
                    PriestNote(o, FxRamp.Gold, t, 0.12f, 0.42f, 42);
                    break;
                // The spring: a lily of light twice as tall as a man, once a second for as long as it stands.
                case "holy_spring":
                {
                    const float breath = 1.12f;
                    float r = R > 0 ? R : 48, show = PriestSwell(t, 0, 0.12f, 1, breath), leap = PriestSwell(t, 0, 0.12f, 0.3f, 0.7f);
                    Aura(o, FxRamp.Gold, 3 * r, 0, 0, 0.8f * show * (0.7f + 0.3f * leap), true, true);
                    PriestPut(o, FxRamp.Gold, SkillFxArt.PriestRose, 2 * r, leap > 0.8f ? 2 : 1, 0, 0, 0, 0.7f * show, true, PriestSoft);
                    PriestPut(o, FxRamp.Gold, SkillFxArt.PriestFont, 104, (int)(t * 25 / 7) & 3, 0, 0, 104 * SkillFxArt.PriestFontTall / 2 - 10, show, true, 0xD0D4E0u);
                    PriestPeal(o, FxRamp.Heal, FxRamp.Gold, t, 0.02f, 0.56f, r * 1.15f);
                    Drift(o, FxRamp.Heal, SkillFxArt.Motes, t, 0, breath, 1.8f * r, 48, 0, 16, 0.9f);
                    break;
                }
                case "holy_nova":
                    Aura(o, FxRamp.Gold, 104, 0, 0, 0.9f * (1 - U(t, 0.1f, 0.5f)), true, true);
                    PriestNote(o, Holy, t, 0, 0.4f, 36);
                    break;
                case "guardian_angel":
                {
                    const float down = 0.3f, opened = 0.66f;
                    bool whole = SkillFxArt.PriestPainted;
                    Tide(o, FxRamp.Gold, t, opened, 0.45f, 0.24f);
                    Column(o, FxRamp.Gold, t, 0, 1.3f, 0, -6, 60, 144, 0.6f, true);
                    PriestSeraph(o, whole ? 152 : 194, PriestInto(PriestInto(0, 2, t, 0.52f, 0.2f), 2.5f, t, 0.9f, 0.5f), PriestWorn(t, 0, down, 1.15f, 0.36f), 0, (whole ? 6 : 34) + 30 * (1 - Out(U(t, 0, down))) + 10 * U(t, 1.1f, 1.5f), 1, In(t, opened, opened + 0.14f));
                    PriestPeal(o, FxRamp.Gold, Holy, t, opened, 0.56f, 76);
                    break;
                }
                case "great_heal":
                    Aura(o, FxRamp.Heal, 120, 0, 0, 0.9f * PriestSwell(t, 0.05f, 0.2f, 0.8f, 1.4f), true, true);
                    Column(o, FxRamp.Heal, t, 0.1f, 1.1f, 0, -6, 56, 144, 0.7f, true);
                    PriestSpan(o, SkillFxArt.PriestPainted ? 88 : 112, PriestInto(PriestInto(1, 3, t, 0.16f, 0.24f), 2, t, 0.62f, 0.4f), PriestWorn(t, 0.1f, 0.14f, 1, 0.36f), 0, SkillFxArt.PriestPainted ? Body : Body + 16, PriestWarm);
                    PriestPeal(o, FxRamp.Heal, Holy, t, 0.2f, 0.52f, 56);
                    break;
                case "resurrection":
                    Aura(o, FxRamp.Gold, 176, 0, 0, 0.9f * PriestSwell(t, 0, 0.2f, 1.6f, 2.2f), true, true);
                    Column(o, FxRamp.Gold, t, 0, 2.1f, 0, -8, 72, 168, 0.7f, true);
                    PriestSpan(o, 160, PriestInto(PriestInto(0, 3, t, 0.36f, 0.26f), 2.25f + 0.25f * (float)Math.Sin(t * 5), t, 0.8f, 0.3f), PriestWorn(t, 0.1f, 0.2f, 1.75f, 0.5f), 0, Body + 22, PriestWarm);
                    PriestPeal(o, FxRamp.Gold, Holy, t, 0.1f, 0.6f, 72);
                    PriestPeal(o, Holy, FxRamp.Gold, t, 0.6f, 0.6f, 88);
                    break;
                case "heavens_grace": PriestChurchGrand(c, t, o); break;
            }
        }

        // 천상의 은총, the place. It stands for ten seconds, a breath a second, and there are warnings to be read on it: glass one
        // can see through, white only at the stroke; six pillars walking round (one in six on at the next breath).
        static void PriestChurchGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float breath = 1.12f;
            float R = c.Radius, show = PriestSwell(t, 0, 0.12f, 1, breath), strike = PriestSwell(t, 0, 0.05f, 0.14f, 0.5f);
            Aura(o, FxRamp.Gold, 2.2f * R, 0, 0, show * (0.55f + 0.4f * strike), true, true);
            PriestPut(o, FxRamp.Gold, SkillFxArt.PriestRose, 2 * R + 8, strike > 0.75f ? 3 : 2, 0, 0, 0, show * (0.62f + 0.3f * strike), true, strike > 0.75f ? 0xE0E2EAu : PriestSoft, 30 * t);
            for (int i = 0; i < 6; i++)
            {
                float a = 90 + 60 * t + i * 60;
                Put(o, FxShape.Pillar, FxRamp.Gold, 24, SkillFxArt.PillarFrame(144, 0, (int)(t * 16)), Cos(a) * R * 0.76f, Sin(a) * R * 0.76f + (SkillFxArt.PillarFrame(144, 0) & 63) * 4 - 4, 0.6f * show, 0, true);
            }
            Put(o, FxShape.Pillar, FxRamp.Gold, 4 * (int)Math.Round(10 + 6 * strike), SkillFxArt.PillarFrame(168, 0, (int)(t * 16)), 0, (SkillFxArt.PillarFrame(168, 0) & 63) * 4 - 6, show * (0.4f + 0.4f * strike), 0, true);
            // The game's own mark of the place lies over what is on the floor, so its rings are laid over everyone: lines only.
            PriestPut(o, FxRamp.Gold, SkillFxArt.PriestCrown, 2 * R, 1, 0, 0, 0, 0.7f * show, false, 0, -15 * t);
            PriestNote(o, Holy, t, 0, 0.6f, R * 1.1f, 0, 0, 0.9f, false);
            PriestNote(o, FxRamp.Gold, t, Again, 0.6f, R * 1.2f, 0, 0, 0.9f, false);
        }

        // The great layer of the chain between two: a hoop shut on each, light along the floor under it.
        static void PriestGrandLink(in FxContext c, float t, List<FxStamp> o)
        {
            const float tight = 0.3f, off = 0.9f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), L = Math.Max(10, c.Length);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = dx * L / 2 * side, y = dy * L / 2 * side;
                Aura(o, FxRamp.Gold, 96, x, y - 6, 0.8f * PriestSwell(t, 0, 0.1f, off - 0.1f, off + 0.2f), true, true);
                PriestPut(o, FxRamp.Gold, SkillFxArt.PriestLinks, 72 - 32 * Out(U(t, 0.1f, tight)), (int)(t * 12) & 1, PriestWorn(t, 0, 0.05f, off, 0.26f), x, y - 4, 1, true, 0, 90 * side * U(t, 0.1f, tight));
                PriestNote(o, Holy, t, tight, 0.4f, 34, x, y - 4);
            }
        }
    }
}
