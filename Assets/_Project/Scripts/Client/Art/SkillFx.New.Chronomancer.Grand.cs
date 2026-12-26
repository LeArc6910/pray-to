using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the chronomancer's effects (Docs/PlayerMotion.md 4): laid before the small clocks, so what is
    // fine is seen over what is wide. Everything great here is a clockwork: wheels that go by the tooth, a face with its
    // numerals, two hands, a tower, a glass. Waves are the minute marks of a face thrown open, never a smooth ring, and
    // time going back is always told by the hands and the spring turning the other way. The times are the first draft's.
    static partial class SkillFx
    {
        // ---- the class's great pieces ----

        static void ChronomancerPiece(List<FxStamp> o, FxRamp ramp, float size, int frame, float x, float y, float alpha, float angle, bool ground, uint tint = 0)
        {
            if (alpha <= 0.03f || size < 12) return;
            Put(o, FxShape.OfChronomancer, ramp, SkillFxArt.Wide(size), frame, x, y, Math.Min(1, alpha), angle, ground);
            if (tint == 0 || o.Count == 0) return;
            var last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // A wheel turned by so many steps (an eighth of a sixth of a round each): clockwise is on, less is back.
        static void ChronomancerWheel(List<FxStamp> o, FxRamp ramp, float D, float x, float y, float steps, float alpha = 1, int worn = 0, bool ground = true, uint tint = 0) =>
            ChronomancerPiece(o, ramp, D, SkillFxArt.ClockFrame(SkillFxArt.ClockWheel, (int)Math.Round(steps) & 7, 0, worn), x, y, alpha, 0, ground, tint);

        static void ChronomancerFace(List<FxStamp> o, FxRamp ramp, float D, float x, float y, float alpha = 1, int worn = 0, bool ground = true, uint tint = 0) =>
            ChronomancerPiece(o, ramp, D, SkillFxArt.ClockFrame(SkillFxArt.ClockFace, 0, 0, worn), x, y, alpha, 0, ground, tint);

        // A hand from its hub at x, y: the long one, or the short one with the spade.
        static void ChronomancerHand(List<FxStamp> o, FxRamp ramp, float x, float y, float angle, float length, float alpha = 1, bool hour = false, bool ground = true, uint tint = 0)
        {
            float to = (0.5f - SkillFxArt.ClockHub) * SkillFxArt.Wide(length);
            ChronomancerPiece(o, ramp, length, SkillFxArt.ClockFrame(SkillFxArt.ClockHand, hour ? 1 : 0), x + Cos(angle) * to, y + Sin(angle) * to, alpha, angle, ground, tint);
        }

        // What a hand has just passed over, lit: its leading edge at the angle, the rest dying behind it.
        static void ChronomancerSlice(List<FxStamp> o, FxRamp ramp, float D, float x, float y, float angle, float wide, float alpha = 1, bool back = false, bool ground = true)
        {
            if (wide < 8) return;
            ChronomancerPiece(o, ramp, D, SkillFxArt.ClockFrame(SkillFxArt.ClockSlice, back ? 1 : 0, Math.Min(7, (int)(wide / 20))), x, y, alpha, angle, ground);
        }

        // The class's wave: sixty minute marks thrown open to R and falling off one by one there. Shut, they come in instead.
        static void ChronomancerMarks(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x = 0, float y = 0, float alpha = 1, bool shut = false, bool ground = true, float start = 0.25f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, open = shut ? 1 - (1 - start) * u * u : start + (1 - start) * Out(u);
            int worn = shut ? u < 0.2f ? 2 : u < 0.4f ? 1 : 0 : u < 0.45f ? 0 : u < 0.65f ? 1 : u < 0.85f ? 2 : 3;
            ChronomancerPiece(o, ramp, 2 * R * open, SkillFxArt.ClockFrame(SkillFxArt.ClockMarks, 0, 0, worn), x, y, alpha * (shut ? Math.Min(1, 0.4f + u) : u < 0.6f ? 1 : 1.9f * (1 - u) + 0.2f), 0, ground);
        }

        // A pendulum hung at x, y; 0 is at rest, more swings it to the right.
        static void ChronomancerPendulum(List<FxStamp> o, FxRamp ramp, float x, float y, float swing, float length, float alpha = 1, bool ground = true, uint tint = 0)
        {
            float half = SkillFxArt.Wide(length) / 2f;
            ChronomancerPiece(o, ramp, length, SkillFxArt.ClockFrame(SkillFxArt.ClockPendulum), x + Sin(swing) * half, y - Cos(swing) * half, alpha, swing, ground, tint);
        }

        static void ChronomancerSpring(List<FxStamp> o, FxRamp ramp, float D, float x, float y, float steps, float alpha = 1, bool back = false, int worn = 0, bool ground = true) =>
            ChronomancerPiece(o, ramp, D, SkillFxArt.ClockFrame(SkillFxArt.ClockSpring, (int)Math.Round(steps) & 7, back ? 1 : 0, worn), x, y, alpha, 0, ground);

        // The great glass with its sand: gone is how much has run down.
        static void ChronomancerGlass(List<FxStamp> o, FxRamp ramp, float height, float x, float y, float turn, float gone, float alpha = 1, int worn = 0, bool ground = true, uint tint = 0) =>
            ChronomancerPiece(o, ramp, height, SkillFxArt.ClockFrame(SkillFxArt.ClockGlass, 0, (int)Math.Round(7 * Math.Clamp(gone, 0, 1)), worn), x, y, alpha, turn, ground, tint);

        // How far a thing has come apart by u.
        static int ChronomancerWorn(float u) => u <= 0 ? 0 : u < 0.35f ? 1 : u < 0.7f ? 2 : 3;

        // Great things stand behind the bodies and are kept a shade under them.
        const uint ChronomancerSunk = 0xB4BED2, ChronomancerDeep = 0x8C96B4;

        // ---- the casts ----

        static void ChronomancerGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: a face with numerals at the palm; its hand comes round a third and is let go, and the marks fly off after it.
                case "time_bolt":
                {
                    const float go = 0.07f;
                    float x = dx * 12, y = Body - 1 + dy * 11, worn = U(t, 0.36f, 0.56f);
                    Aura(o, ChronoSand, 136, x, y, 0.9f * U(t, 0, 0.05f) * (1 - U(t, 0.16f, 0.5f)), true, true);
                    ChronomancerFace(o, ChronoSand, 68, x, y, U(t, 0, 0.03f) * (1 - worn), ChronomancerWorn(worn), true, ChronomancerSunk);
                    float swept = 130 * Out(U(t, 0, go));
                    ChronomancerSlice(o, ChronoSand, 80, x, y, face, swept, 1 - U(t, 0.12f, 0.32f));
                    ChronomancerMarks(o, ChronoSand, t, go, 0.34f, 46, x, y);
                    Flare(o, ChronoSand, t, go, 0.2f, 76, x + dx * 8, y + dy * 8, seed);
                    // The second beat: what is left of it ticks on once.
                    ChronomancerMarks(o, ChronoDawn, t, 0.23f, 0.3f, 38, x, y, 0.9f);
                    return;
                }
                // 3: two wheels in mesh under the feet, wound quicker and quicker, and the spring let go.
                case "haste":
                {
                    const float go = 0.47f;
                    float wound = U(t, 0.06f, go), after = U(t, go, 0.86f);
                    Aura(o, ChronoSand, 136, 0, 0, 0.8f * (t < go ? U(t, 0, 0.15f) * (0.4f + 0.6f * wound) : 1 - after), true, true);
                    float steps = t < go ? 16 * wound * wound : 16 + 14 * Out(after);
                    ChronomancerWheel(o, ChronoSand, 92, 0, 0, steps, Math.Min(1, t / 0.05f) * (1 - after), ChronomancerWorn(after - 0.2f), true, ChronomancerSunk);
                    ChronomancerWheel(o, ChronoDawn, 56, 57, -30, 1 - steps, Math.Min(1, t / 0.05f) * (1 - after), ChronomancerWorn(after - 0.2f), true, ChronomancerSunk);
                    if (t >= go) ChronomancerSpring(o, ChronoSand, 60 + 60 * Out(after), 0, 0, 14 * Out(after), 1 - after * after);
                    ChronomancerMarks(o, ChronoSand, t, go, 0.38f, 64);
                    Flare(o, ChronoSand, t, go, 0.2f, 84, 0, Body, seed, 1, true);
                    Drift(o, ChronoSand, SkillFxArt.Motes, t, go, 0.88f, 72, 26, 0, 6, 0.9f, 0.4f);
                    return;
                }
                // 5: the face gives up three hours the wrong way round, and the marks come in.
                case "rewind":
                {
                    const float done = 0.41f;
                    float notches = ChronoSnap(t, 0.15f) + ChronoSnap(t, 0.25f) + ChronoSnap(t, 0.35f), worn = U(t, 0.62f, 0.92f), turn = ChronoTop + 120 * notches;
                    Aura(o, ChronoHeld, 144, 0, 0, 0.9f * U(t, 0, 0.12f) * (1 - U(t, 0.5f, 0.9f)), true, true);
                    ChronomancerFace(o, ChronoHeld, 104, 0, 0, Math.Min(1, t / 0.05f) * (1 - worn), ChronomancerWorn(worn), true, ChronomancerSunk);
                    if (t < 0.7f) ChronomancerSlice(o, ChronoSand, 104, 0, 0, turn, 120 * Math.Min(1, notches), 1 - U(t, 0.46f, 0.7f), true);
                    ChronomancerHand(o, ChronoSand, 0, 0, turn, 58, Math.Min(1, t / 0.05f) * (1 - worn));
                    for (int k = 0; k < 3; k++) ChronomancerMarks(o, k == 1 ? ChronoSand : ChronoHeld, t, 0.09f + 0.1f * k, 0.24f, 66, 0, 2, 1, true);
                    Flare(o, ChronoHeld, t, done, 0.22f, 92, 0, Body, seed, 1, true);
                    ChronomancerMarks(o, ChronoSand, t, done, 0.36f, 60);
                    return;
                }
                // 8: the coin thrown is only half of it: before the palm hangs a pendulum, and its swing dies as the palm sinks.
                case "slow_field":
                {
                    float x = dx * 11, y = Body + 3 + dy * 9, a = U(t, 0.1f, 0.18f) * (1 - U(t, 0.74f, 0.98f));
                    Aura(o, ChronoSand, 120, x, y, 0.75f * U(t, 0, 0.06f) * (1 - U(t, 0.4f, 0.9f)), true, true);
                    ChronomancerFace(o, ChronoSand, 60, x, y, 0.9f * U(t, 0, 0.05f) * (1 - U(t, 0.6f, 0.9f)), ChronomancerWorn(U(t, 0.62f, 0.95f)), true, ChronomancerSunk);
                    ChronomancerMarks(o, ChronoSand, t, 0.05f, 0.32f, 44, x, y);
                    ChronomancerPendulum(o, ChronoSand, x, y + 22, 34 * (1 - U(t, 0.1f, 0.8f)) * Cos(620 * Out(U(t, 0.1f, 0.9f))), 56, a);
                    ChronomancerMarks(o, ChronoDawn, t, 0.42f, 0.4f, 36, x, y, 0.8f);
                    return;
                }
                // 11: two wheels in mesh, tick one way and tock the other, each with its body on it; then both hands flung wide.
                case "afterimage":
                {
                    const float wide = 0.36f;
                    float ticks = ChronoSnap(t, 0.05f) + ChronoSnap(t, 0.21f), gone = U(t, 0.4f, 0.72f), after = U(t, 0.6f, 1f);
                    Night(o, FxRamp.Night, t, 0, 0.12f, wide, 0.5f, 0.62f);
                    Tide(o, ChronoSand, t, wide, 0.5f, 0.42f, 2);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float at = side > 0 ? 0.05f : 0.21f, x = side * (56 + 26 * Out(gone));
                        if (t < at) continue;
                        ChronomancerWheel(o, side > 0 ? ChronoDawn : ChronoSand, 116, x, 0, side * 2 * ticks + (side > 0 ? 0 : 1) + side * 6 * Out(gone), Math.Min(1, (t - at) / 0.03f) * (1 - gone), ChronomancerWorn(gone), true, ChronomancerSunk);
                        ChronomancerMarks(o, side > 0 ? ChronoDawn : ChronoSand, t, at, 0.34f, 74, side * 40, 0);
                    }
                    if (t >= wide)
                    {
                        float flung = 90 * ChronoSnap(t, wide);
                        ChronomancerFace(o, ChronoSand, 176, 0, 0, 1 - after, ChronomancerWorn(after), true, ChronomancerSunk);
                        ChronomancerSlice(o, ChronoSand, 192, 0, 0, ChronoTop - flung, 90, 1 - U(t, wide + 0.12f, 0.8f));
                        ChronomancerSlice(o, ChronoDawn, 192, 0, 0, ChronoTop + flung, 90, 1 - U(t, wide + 0.12f, 0.8f), true);
                        ChronomancerHand(o, ChronoSand, 0, 0, ChronoTop - flung, 104, 1 - after);
                        ChronomancerHand(o, ChronoDawn, 0, 0, ChronoTop + flung, 104, 1 - after);
                    }
                    ChronomancerMarks(o, ChronoSand, t, wide, 0.42f, 118);
                    ChronomancerMarks(o, ChronoDawn, t, wide + 0.08f, 0.44f, 92);
                    Flare(o, ChronoSand, t, wide, 0.26f, 136, 0, Body, seed);
                    Roller(o, ChronoSand, 7, t, wide, 0.6f, 24, 92, 44, seed, 0, -2, 0.45f);
                    Quake(o, t, wide, 0.2f);
                    return;
                }
                // 15: the great face struck into the floor, all crystal; it holds, and then goes to pieces with everything it held.
                case "stasis":
                {
                    const float stamp = 0.09f, free = 0.86f;
                    if (R < 10) R = 70;
                    float worn = U(t, free, 1.2f), D = 2.7f * R;
                    Night(o, FxRamp.Night, t, 0, stamp, free, 0.3f, 0.7f);
                    Tide(o, ChronoHeld, t, stamp, 0.6f, 0.45f, 2);
                    if (t >= stamp)
                    {
                        float open = Out(U(t, stamp, stamp + 0.06f));
                        ChronomancerFace(o, ChronoHeld, D * (0.55f + 0.45f * open) * (1 + 0.16f * Out(worn)), 0, 0, 1 - worn, ChronomancerWorn(worn), true, t < stamp + 0.1f ? 0 : ChronomancerSunk);
                        for (int k = 0; k < 2; k++)
                            ChronomancerWheel(o, ChronoHeld, k == 0 ? 96 : 72, k == 0 ? -R - 34 : R + 26, k == 0 ? -34 : 38, 0, 0.95f * (1 - worn), ChronomancerWorn(worn), true, ChronomancerDeep);
                    }
                    else ChronomancerMarks(o, ChronoSand, t, 0, stamp, R * 1.2f, 0, 0, 1, true);
                    ChronomancerMarks(o, ChronoHeld, t, stamp, 0.4f, R * 1.5f);
                    Flare(o, ChronoHeld, t, stamp, 0.24f, 140, 0, 2, seed, 1, true);
                    // A breath that wants to move on, and cannot: the marks shiver once.
                    ChronomancerMarks(o, ChronoSand, t, 0.5f, 0.36f, R * 1.1f, 0, 0, 0.8f);
                    ChronomancerMarks(o, ChronoSand, t, free, 0.34f, R * 1.6f);
                    Spray(o, ChronoHeld, SkillFxArt.Shards, t, free, 0.36f, 200, 0, 4, seed);
                    Tide(o, ChronoSand, t, free, 0.34f, 0.4f, 2);
                    Quake(o, t, stamp, 0.24f);
                    Quake(o, t, free, 0.18f);
                    return;
                }
                // 19: a face at either end of the way and one hand laid along it; where they come out it has gone on by three quarters.
                case "time_leap":
                {
                    float fled = U(t, 0.08f, 0.42f), worn = U(t, 0.6f, 0.96f), turn = ChronoTop - 270 * Out(U(t, 0, 0.24f)) - 90 * ChronoSnap(t, 0.28f);
                    Night(o, FxRamp.Night, t, 0, 0.05f, 0.4f, 0.4f, 0.66f);
                    Tide(o, ChronoHeld, t, 0, 0.42f, 0.42f, 2);
                    if (fled < 1)
                    {
                        ChronomancerFace(o, ChronoHeld, 112, -dx * 80, -dy * 80, 1 - fled, ChronomancerWorn(fled), true, ChronomancerSunk);
                        ChronomancerHand(o, ChronoSand, -dx * 84, -dy * 84, face, 128, 1 - fled);
                        ChronomancerMarks(o, ChronoHeld, t, 0, 0.36f, 70, -dx * 80, -dy * 80, 1, true);
                    }
                    ChronomancerFace(o, ChronoSand, 148, 0, 0, Math.Min(1, 0.4f + t / 0.05f) * (1 - worn), ChronomancerWorn(worn), true, ChronomancerSunk);
                    ChronomancerSlice(o, ChronoSand, 148, 0, 0, turn, t < 0.28f ? 30 + 700 * Math.Min(t, 0.2f) : 90, 1 - U(t, 0.42f, 0.7f));
                    ChronomancerHand(o, ChronoSand, 0, 0, turn, 84, 1 - worn);
                    ChronomancerMarks(o, ChronoHeld, t, 0, 0.36f, 96);
                    Flare(o, ChronoHeld, t, 0, 0.24f, 128, 0, Body, seed);
                    ChronomancerMarks(o, ChronoSand, t, 0.28f, 0.44f, 124);
                    Tide(o, ChronoSand, t, 0.28f, 0.4f, 0.34f, 2);
                    Quake(o, t, 0.01f, 0.2f);
                    return;
                }
                case "premonition": ChronomancerForesee(c, t, o); return;
                // 28: behind them stands the glass as tall as a gate. The fist turns, and the glass goes over with it.
                case "aging":
                {
                    const float over = 0.15f, down = 0.28f, dry = 0.66f;
                    float turned = 180 * Out(U(t, over, down)), a = Math.Min(1, t / 0.06f) * (1 - U(t, 0.8f, 1.02f)), worn = U(t, 0.74f, 1.02f);
                    Night(o, FxRamp.Night, t, 0, 0.12f, 0.72f, 0.3f, 0.78f);
                    Tide(o, ChronoSand, t, down, 0.55f, 0.36f, 2);
                    Aura(o, ChronoHeld, 260, 0, 16, 0.8f * a, true);
                    // Before it goes over all the sand lies below; after, it runs.
                    ChronomancerGlass(o, ChronoSand, 144, 0, 14, t < down ? turned - 180 : 0, t < down ? 0 : Out(U(t, down, dry)), a, ChronomancerWorn(worn), true, ChronomancerSunk);
                    for (int side = -1; side <= 1; side += 2)
                        ChronomancerWheel(o, ChronoGrey, side < 0 ? 128 : 104, side * 98, side < 0 ? 18 : 34, side * (turned / 22.5f + 14 * U(t, down, dry)), 0.95f * a, ChronomancerWorn(worn), true, ChronomancerSunk);
                    ChronomancerMarks(o, ChronoSand, t, down, 0.44f, 128);
                    Flare(o, ChronoSand, t, down, 0.24f, 168, 0, 14, seed, 1, true);
                    Drift(o, ChronoSand, SkillFxArt.Falling, t, down, 0.94f, 160, -34, 0, 34, 0.9f, 0.36f, true);
                    // The last grain: grey years rolling out over the floor.
                    Tide(o, ChronoGrey, t, dry, 0.36f, 0.4f, 2);
                    ChronomancerMarks(o, ChronoGrey, t, dry, 0.36f, 150);
                    Roller(o, ChronoGrey, 9, t, dry - 0.02f, 0.38f, 30, 120, 60, seed, 0, 0, 0.7f);
                    Quake(o, t, down, 0.2f);
                    Quake(o, t, dry, 0.24f);
                    return;
                }
                case "haste_field": ChronomancerSweep(c, t, o); return;
                case "time_stop": ChronomancerStop(c, t, o); return;
                case "regression": ChronomancerRegress(c, t, o); return;
            }
        }

        // 23: the eye itself, as wide as six of them, over a face on the floor with a hand for each way the moment can go.
        static void ChronomancerForesee(in FxContext c, float t, List<FxStamp> o)
        {
            const float open = 0.29f, choose = 0.39f, shut = 1.05f, end = 1.42f, ey = Body + 46;
            float face = c.Dir * Deg, a = U(t, 0, 0.1f) * (1 - U(t, shut + 0.08f, end));
            int seed = c.Seed;
            Night(o, FxRamp.Night, t, 0, open, shut, 0.34f, 0.8f);
            Tide(o, ChronoDawn, t, open, 0.5f, 0.46f, 2);
            Aura(o, ChronoDawn, 216, 0, ey, a * (t < open ? 0.5f : 0.9f), true);
            float worn = U(t, shut, end);
            ChronomancerFace(o, ChronoDawn, 184, 0, 0, U(t, 0.04f, 0.14f) * (1 - worn), ChronomancerWorn(worn), true, ChronomancerSunk);
            // Three hands for three ways; two are struck out, the third stays and is lit.
            if (t >= open)
                for (int k = 1; k >= -1; k--)
                {
                    bool kept = k == 0;
                    float away = kept ? worn : U(t, choose, choose + 0.24f), turn = face + k * (42 + 50 * Out(kept ? 0 : away));
                    ChronomancerSlice(o, kept ? ChronoSand : ChronoHeld, kept ? 200 : 168, 0, 0, turn, kept ? 60 : 40, (kept ? 0.95f : 0.8f) * (1 - away), k > 0);
                    ChronomancerHand(o, kept ? ChronoSand : ChronoHeld, 0, 0, turn, 124, 1 - away);
                }
            // The eye: a line, then wide open with a snap, and shut again.
            float lid = t < open ? 0 : t < shut ? Out(U(t, open, open + 0.08f)) : 1 - U(t, shut, shut + 0.12f);
            int looks = (int)Math.Round((face - 90) / -45 + ChronoTicks(t - 0.5f, 0.18f)) & 7;
            ChronomancerPiece(o, t < open ? ChronoDawn : ChronoSand, 168, SkillFxArt.ClockFrame(SkillFxArt.ClockEye, looks, (int)Math.Round(7 * lid)), 0, ey, U(t, 0.05f, 0.16f) * (1 - U(t, shut + 0.12f, end - 0.06f)), 0, true, ChronomancerSunk);
            ChronomancerMarks(o, ChronoDawn, t, 0.04f, open - 0.04f, 130, 0, ey, 0.9f, true);
            ChronomancerMarks(o, ChronoDawn, t, open, 0.46f, 150, 0, ey);
            Flare(o, ChronoSand, t, open, 0.26f, 200, 0, ey, seed, 1, true);
            // The choice, and what was not chosen in splinters.
            ChronomancerMarks(o, ChronoSand, t, choose, 0.5f, 140);
            Spray(o, ChronoHeld, SkillFxArt.Shards, t, choose, 0.5f, 190, 0, 6, seed, 0.9f, true);
            Drift(o, ChronoSand, SkillFxArt.Motes, t, choose + 0.2f, end, 170, 34, 0, 10, 0.8f, 0.5f, true);
            ChronomancerMarks(o, ChronoHeld, t, 0.74f, 0.5f, 120, 0, 0, 0.8f);
            Tide(o, ChronoSand, t, shut, 0.34f, 0.36f, 2);
            Quake(o, t, open, 0.22f);
            Quake(o, t, choose, 0.16f);
        }

        // 37: the whole works of a tower laid open on the floor. Four strokes light its four quarters; with the last it runs.
        static void ChronomancerSweep(in FxContext c, float t, List<FxStamp> o)
        {
            const float run = 0.43f, end = 1.5f;
            float R = c.Radius < 10 ? 70 : c.Radius, start = c.Dir * Deg, strokes = 0;
            int seed = c.Seed;
            for (int k = 0; k < 4; k++) strokes += ChronoSnap(t, 0.06f + 0.08f * k);
            float on = t < run ? 0 : ChronoTicks(t - run, 0.05f), worn = U(t, 1.14f, end), a = 1 - worn, steps = 2 * strokes + 2 * on;
            Night(o, FxRamp.Night, t, 0, 0.1f, 1.02f, 0.46f, 0.8f);
            for (int k = 0; k < 4; k += 2) Tide(o, k == 0 ? ChronoSand : ChronoDawn, t, 0.06f + 0.08f * k, 0.15f, 0.22f + 0.05f * k, 2);
            Tide(o, ChronoSand, t, run, 0.6f, 0.5f, 2);
            // The train of wheels, each driving the next the other way.
            if (t >= 0.05f) ChronomancerWheel(o, ChronoDawn, 156, -R - 40, 26, -steps, a, ChronomancerWorn(worn), true, ChronomancerDeep);
            if (t >= 0.13f) ChronomancerWheel(o, ChronoSand, 116, R + 38, -34, -steps, a, ChronomancerWorn(worn), true, ChronomancerDeep);
            if (t >= 0.21f) ChronomancerWheel(o, ChronoHeld, 96, R + 14, 60, steps, a, ChronomancerWorn(worn), true, ChronomancerDeep);
            if (t >= 0.29f) ChronomancerWheel(o, ChronoSand, 104, -R + 6, -66, steps, a, ChronomancerWorn(worn), true, ChronomancerDeep);
            ChronomancerFace(o, ChronoSand, 2.7f * R, 0, 0, Math.Min(1, t / 0.06f) * a, ChronomancerWorn(worn), true, ChronomancerSunk);
            float minute = start - 90 * strokes;
            if (t < run)
            {
                for (int k = 0; k < 4; k++)
                {
                    float at = 0.06f + 0.08f * k;
                    if (t < at) break;
                    if (t > at + 0.17f) continue;
                    ChronomancerSlice(o, k % 2 == 0 ? ChronoSand : ChronoDawn, 2.5f * R, 0, 0, start - 90 * k - 90 * ChronoSnap(t, at), 90, 1 - 0.5f * U(t, at + 0.05f, run));
                }
            }
            else
            {
                minute = start - 60 * on;
                ChronomancerSlice(o, ChronoSand, 2.5f * R, 0, 0, minute, 150, 0.95f * a * (1 - 0.4f * U(t, 0.8f, 1.2f)));
                ChronomancerSlice(o, ChronoDawn, 2.1f * R, 0, 0, minute + 180, 70, 0.9f * a * (1 - 0.4f * U(t, 0.8f, 1.2f)));
            }
            ChronomancerHand(o, ChronoSand, 0, 0, minute, 1.6f * R, a);
            for (int k = 0; k < 4; k++) ChronomancerMarks(o, k % 2 == 0 ? ChronoSand : ChronoDawn, t, 0.06f + 0.08f * k, 0.2f, R * (0.9f + 0.18f * k), 0, 0, 0.8f);
            // It runs: three waves of marks, light standing up from the four quarters, and everything rising.
            for (int k = 0; k < 3; k++) ChronomancerMarks(o, k == 1 ? ChronoDawn : ChronoSand, t, run + 0.22f * k, 0.44f, R * (1.95f - 0.3f * k), 0, 0, 1 - 0.15f * k);
            for (int k = 0; k < 4; k++)
            {
                float turn = start - 45 - 90 * k;
                Column(o, k % 2 == 0 ? ChronoSand : ChronoDawn, t, run + 0.03f * k, run + 0.44f + 0.03f * k, Cos(turn) * R * 1.12f, Sin(turn) * R * 0.95f, 26, 96, 0.8f, true);
            }
            Flare(o, ChronoSand, t, run, 0.28f, 180, 0, Body, seed, 1, true);
            Drift(o, ChronoSand, SkillFxArt.Motes, t, run + 0.2f, end, 176, 46, 0, 4, 1, 0.5f, true);
            Quake(o, t, 0.14f, 0.12f);
            Quake(o, t, 0.3f, 0.16f);
            Quake(o, t, run, 0.25f);
        }

        // When the stopped moment cracks (ChronoStop).
        static readonly float[] ChronomancerCracks = { 1.44f, 1.76f, 2.02f };

        // 42, 시간 정지. A clock tower comes up out of the night behind them in three ticks, its wheels in the floor on either
        // side. At the fourth everything goes grey and stands, sand and light and all. It cracks three times, and bursts.
        static void ChronomancerStop(in FxContext c, float t, List<FxStamp> o)
        {
            const float plant = 0.1f, one = 0.41f, two = 0.61f, stop = 0.82f, shut = 2.2f, end = 4.2f, feet = -46;
            int seed = c.Seed;
            bool held = t >= stop && t < shut;
            float ticks = ChronoSnap(t, one) + ChronoSnap(t, two) + ChronoSnap(t, stop), broken = U(t, shut, shut + 0.7f);
            var lit = held ? ChronoGrey : ChronoSand;
            var cool = held ? ChronoGrey : t < stop ? ChronoDawn : ChronoHeld;
            int cracks = held ? t < 1.44f ? 0 : t < 1.76f ? 1 : t < 2.02f ? 2 : 3 : t < shut ? 0 : 3;
            Night(o, FxRamp.Night, t, 0, 0.3f, shut, 1.2f, 0.9f);
            Tide(o, ChronoSand, t, plant, 0.3f, 0.26f, 2);
            Tide(o, ChronoDawn, t, one, 0.24f, 0.34f, 2);
            Tide(o, ChronoSand, t, two, 0.24f, 0.42f, 2);
            // The held moment has a light of its own, without colour; it lies still, and jumps at each crack.
            if (held) Put(o, FxShape.Veil, ChronoGrey, 1, 2, 0, 0, 0.3f + 0.3f * (1 - U(t, stop, stop + 0.35f)) + 0.16f * (In(t, 1.44f, 1.54f) || In(t, 1.76f, 1.86f) || In(t, 2.02f, 2.12f) ? 1 : 0), 0, true);
            Tide(o, ChronoHeld, t, shut, 0.9f, 0.6f, 2);
            Tide(o, ChronoSand, t, shut + 0.3f, 1.2f, 0.4f, 2);
            // The floor is a face from wall to wall once it is struck.
            if (t >= one && broken < 1)
            {
                float grown = t < two ? 0.62f : t < stop ? 0.8f : 1, burst = 1 + 0.2f * Out(broken);
                ChronomancerFace(o, lit, 336 * grown * burst, 0, 0, (t < stop ? 0.85f : 1) * (1 - broken), t < shut ? Math.Min(2, cracks) : ChronomancerWorn(0.4f + broken), true, held ? ChronomancerSunk : ChronomancerDeep);
            }
            // Two pairs of wheels with their teeth in one another, by the tick.
            for (int k = 0; k < 4 && broken < 1; k++)
            {
                bool left = k % 2 == 0;
                float at = k < 2 ? plant : one, D = k < 2 ? 168 : 112, x = (left ? -1 : 1) * (k < 2 ? 112 : 58), y = k < 2 ? 34 : -58;
                if (t < at) continue;
                x += (left ? -1 : 1) * 46 * Out(broken);
                y -= 24 * broken * broken;
                float way = (left ? 1 : -1) * (k < 2 ? 1 : -1);
                ChronomancerWheel(o, k < 2 ? lit : cool, D, x, y, way * (2 * ticks + 12 * broken), Math.Min(1, (t - at) / 0.06f) * (1 - broken * broken), t < shut ? cracks > 2 ? 1 : 0 : ChronomancerWorn(broken), true, ChronomancerDeep);
            }
            // The tower.
            if (t >= plant && broken < 1)
            {
                float height = t < one ? 72 + 32 * Out(U(t, plant, plant + 0.1f)) : t < two ? 104 + 28 * ChronoSnap(t, one) : 132 + 28 * ChronoSnap(t, two), jolt = 0;
                if (In(t, stop, stop + 0.1f)) jolt = 2 * Sin((t - stop) * 9000) * (1 - U(t, stop, stop + 0.1f));
                foreach (float at in ChronomancerCracks) if (In(t, at, at + 0.1f)) jolt = 2 * Sin((t - at) * 9000) * (1 - U(t, at, at + 0.1f));
                Aura(o, lit, 260, 0, feet + height * 0.68f, (held ? 0.55f : 0.9f) * (1 - broken), true);
                ChronomancerPiece(o, lit, height, SkillFxArt.ClockFrame(SkillFxArt.ClockTower, (int)Math.Round(2 * ticks) & 7, 0, t < shut ? Math.Max(0, cracks - 1) : ChronomancerWorn(0.2f + broken)), jolt, feet + SkillFxArt.Wide(height) / 2f, Math.Min(1, (t - plant) / 0.08f) * (1 - broken * broken), 0, true, held ? 0xD2D8E6 : ChronomancerSunk);
            }
            // The hands on the floor go by the same ticks, and stick.
            if (t >= one && t < shut)
            {
                float minute = ChronoTop - 120 - 60 * ChronoSnap(t, two) - 30 * ChronoSnap(t, stop);
                if (t < stop + 0.3f) ChronomancerSlice(o, t < stop ? ChronoSand : ChronoGrey, 300, 0, 0, minute, 90, 0.8f * (1 - U(t, stop + 0.05f, stop + 0.3f)));
                ChronomancerHand(o, lit, 0, 0, minute, 172, 1, false, true, held ? ChronomancerSunk : 0);
                ChronomancerHand(o, cool, 0, 0, ChronoTop + 35 - 10 * ticks, 116, 1, true, true, held ? ChronomancerSunk : 0);
            }
            Roller(o, ChronoSand, 8, t, plant, 0.5f, 16, 78, 48, seed, 0, feet + 6, 0.6f);
            ChronomancerMarks(o, ChronoSand, t, plant, 0.4f, 120);
            ChronomancerMarks(o, ChronoDawn, t, one, 0.4f, 160);
            ChronomancerMarks(o, ChronoSand, t, two, 0.4f, 200);
            Flare(o, ChronoSand, t, two, 0.2f, 150, 0, feet + 109, seed, 0.9f, true);
            // The stop: one flash with no colour in it, the marks out to the walls and there they stay.
            Blaze(o, ChronoGrey, t, stop, 0.38f, 3);
            ChronomancerMarks(o, ChronoGrey, t, stop, 0.5f, 224);
            if (held)
            {
                if (t > stop + 0.12f) ChronomancerPiece(o, ChronoGrey, 408, SkillFxArt.ClockFrame(SkillFxArt.ClockMarks, 0, 0, cracks), 0, 0, 0.8f, 0, true);
                // Motes hang where they were.
                Put(o, FxShape.Field, ChronoGrey, SkillFxArt.Wide(256), SkillFxArt.Motes, -60, 30, 0.8f, 0, true);
                Put(o, FxShape.Field, ChronoGrey, SkillFxArt.Wide(256), SkillFxArt.Motes + 1, 70, 10, 0.8f, 0, true);
            }
            foreach (float at in ChronomancerCracks)
            {
                ChronomancerMarks(o, ChronoHeld, t, at, 0.3f, at < 1.5f ? 90 : at < 1.8f ? 130 : 180);
                Quake(o, t, at, at < 1.5f ? 0.2f : at < 1.8f ? 0.3f : 0.4f);
            }
            // The fist shuts, and it all comes in the same breath.
            Blaze(o, ChronoSand, t, shut, 0.38f, 2);
            Flare(o, ChronoSand, t, shut, 0.34f, 340, 0, 30, seed, 1, true);
            Flare(o, ChronoHeld, t, shut + 0.06f, 0.32f, 240, 0, 30, seed + 1, 1, true);
            for (int k = 0; k < 3; k++) ChronomancerMarks(o, k == 1 ? ChronoHeld : ChronoSand, t, shut + 0.09f * k, 0.6f, 224 - 24 * k);
            Spray(o, ChronoHeld, SkillFxArt.Shards, t, shut, 0.7f, 360, 0, 20, seed, 1, true);
            Spray(o, ChronoSand, SkillFxArt.Outward, t, shut, 0.6f, 320, 0, 10, seed + 2);
            Roller(o, ChronoSand, 10, t, shut, 0.9f, 30, 170, 76, seed + 5, 0, 0, 0.6f);
            Quake(o, t, stop, 0.6f, 0.1f);
            Quake(o, t, shut, 0.8f, 0.14f);
            // Colour comes back with the morning, sand coming down in it; and the tower stands, whole, and goes on.
            if (t > shut + 0.5f)
            {
                float back = U(t, shut + 0.5f, shut + 0.8f) * (1 - U(t, end - 0.6f, end)), beat = ChronoTicks(t - shut - 0.75f, 0.3f);
                Aura(o, ChronoDawn, 260, 0, feet + 109, 0.9f * back, true);
                ChronomancerPiece(o, ChronoSand, 160, SkillFxArt.ClockFrame(SkillFxArt.ClockTower, (int)Math.Round(2 * beat) & 7, 0, ChronomancerWorn(U(t, end - 0.5f, end))), 0, feet + 80, back, 0, true, ChronomancerSunk);
                for (int side = -1; side <= 1; side += 2)
                    ChronomancerWheel(o, ChronoDawn, 112, side * 104, -16, side * 2 * beat, 0.8f * back, ChronomancerWorn(U(t, end - 0.5f, end)), true, ChronomancerDeep);
                // It strikes, and the morning goes out from its face.
                for (int k = 0; k < 4; k++) ChronomancerMarks(o, k % 2 == 0 ? ChronoSand : ChronoDawn, t, shut + 0.75f + 0.3f * k, 0.55f, 150 + 14 * k, 0, feet + 109, 0.9f - 0.12f * k);
            }
            Drift(o, ChronoSand, SkillFxArt.Falling, t, shut + 0.25f, end, 300, -50, 0, 34, 0.9f, 0.8f, true);
        }

        // 42, 회귀. The glass of the whole fight stands behind them, run dry. Three notches back rock it, and
        // then the hands run and the sand climbs up through its neck. When it is full there is a breath of nothing; then the morning.
        static void ChronomancerRegress(in FxContext c, float t, List<FxStamp> o)
        {
            const float race = 0.56f, home = 1.28f, beat = 1.46f, give = 1.74f, end = 4f, gy = 32;
            int seed = c.Seed;
            float notches = ChronoSnap(t, 0.08f) + ChronoSnap(t, 0.26f) + ChronoSnap(t, 0.44f), run = U(t, race, home);
            float back = 30 * notches + 1440 * run * run * (1.6f - 0.6f * run), gone = U(t, home - 0.1f, home + 0.1f), given = U(t, give, give + 0.5f), last = U(t, end - 0.7f, end);
            Night(o, FxRamp.Night, t, 0, 0.3f, give, 0.9f, 0.9f);
            for (int k = 0; k < 3; k++) Tide(o, k % 2 == 0 ? ChronoHeld : ChronoSand, t, 0.08f + 0.18f * k, 0.22f, 0.26f + 0.06f * k, 2);
            if (In(t, race, home)) Put(o, FxShape.Veil, ChronoHeld, 1, 2, 0, 0, 0.12f + 0.4f * run * run, 0, true);
            Tide(o, ChronoSand, t, home, 0.2f, 0.5f, 2);
            Tide(o, ChronoSand, t, give, 1f, 0.7f, 2);
            Tide(o, ChronoDawn, t, give + 0.4f, 1.6f, 0.5f, 2);
            if (gone < 1)
            {
                float D = 336 * (0.6f + 0.4f * Out(U(t, 0, 0.12f))) * (1 - 0.8f * gone * gone), a = Math.Min(1, t / 0.06f) * (1 - gone);
                ChronomancerFace(o, ChronoHeld, D, 0, 0, a, 0, true, ChronomancerDeep);
                ChronomancerSpring(o, ChronoSand, D * (0.62f - 0.2f * run), 0, 0, -(int)(back / 22), 0.9f * a, true);
                for (int side = -1; side <= 1; side += 2)
                    ChronomancerWheel(o, side < 0 ? ChronoSand : ChronoHeld, side < 0 ? 144 : 120, side * (132 - 60 * gone), side < 0 ? -30 : 38, -side * back / 15, a, 0, true, ChronomancerDeep);
                // The quicker it runs back, the more of the round is lit behind the hand.
                ChronomancerSlice(o, ChronoSand, D, 0, 0, ChronoTop + back, 50 + 100 * run, 0.95f * a, true);
                if (t > race) ChronomancerSlice(o, ChronoHeld, D, 0, 0, ChronoTop + 180 + back, 40 + 90 * run, 0.9f * a, true);
                ChronomancerHand(o, ChronoSand, 0, 0, ChronoTop + back, D * 0.52f, a);
                ChronomancerHand(o, ChronoHeld, 0, 0, ChronoTop - 150 + back / 6, D * 0.34f, a, true);
            }
            // The glass, rocked back at each notch; when the hands run, its sand goes up.
            {
                float turn = 0;
                for (int k = 0; k < 3; k++) turn += 16 * ChronoSnap(t, 0.08f + 0.18f * k) * (1 - U(t, 0.14f + 0.18f * k, 0.25f + 0.18f * k));
                float a = Math.Min(1, t / 0.1f) * (t < home ? 1 : t < give ? 1 - 0.55f * U(t, home, home + 0.12f) + 0.35f * (In(t, beat, beat + 0.1f) ? 1 : 0) : 1 - last), sway = t < race ? 0 : In(t, race, home) ? 2 * Sin(2400 * t) * run : 0;
                float size = 156 * (In(t, beat, beat + 0.08f) ? 1.05f : 1);
                Aura(o, t < give ? ChronoHeld : ChronoSand, 280, 0, gy, a * (0.6f + 0.4f * run), true);
                if (t < end) ChronomancerGlass(o, ChronoSand, size, sway, gy, turn, t < give ? 1 - run : 0.9f * U(t, give + 0.5f, end), a, last > 0 ? ChronomancerWorn(last) : 0, true, 0xD2D8E6);
            }
            // Marks closing, three slow and then faster and faster.
            for (int k = 0; k < 8; k++)
            {
                float at = k < 3 ? 0.08f + 0.18f * k : race + (home - race - 0.1f) * (1 - (float)Math.Pow(1 - (k - 3) / 5f, 1.5));
                ChronomancerMarks(o, k % 2 == 0 ? ChronoHeld : ChronoSand, t, at, 0.3f, 210 - 8 * k, 0, 0, 1, true);
            }
            for (int k = 0; k < 3; k++) Quake(o, t, 0.08f + 0.18f * k, 0.18f + 0.06f * k);
            // Home. A flash, and it is dark and still but for one beat.
            Blaze(o, ChronoHeld, t, home, 0.32f, 2);
            Flare(o, ChronoHeld, t, home, 0.2f, 220, 0, Body, seed);
            Quake(o, t, home, 0.45f);
            ChronomancerMarks(o, ChronoSand, t, beat, 0.26f, 130, 0, 0, 0.9f);
            ChronomancerMarks(o, ChronoHeld, t, give - 0.14f, 0.14f, 200, 0, 0, 1, true);
            // Given back.
            Blaze(o, ChronoSand, t, give, 0.38f, 2);
            Flare(o, ChronoSand, t, give, 0.36f, 360, 0, 30, seed + 1, 1, true);
            Flare(o, ChronoHeld, t, give + 0.07f, 0.34f, 260, 0, 30, seed + 2, 1, true);
            Quake(o, t, give, 0.8f, 0.14f);
            for (int k = 0; k < 3; k++) ChronomancerMarks(o, k == 0 ? ChronoSand : k == 1 ? ChronoHeld : ChronoDawn, t, give + 0.1f * k, 0.65f, 224 - 14 * k);
            Spray(o, ChronoSand, SkillFxArt.Outward, t, give, 0.6f, 340, 0, 10, seed);
            Roller(o, ChronoSand, 10, t, give, 0.9f, 30, 170, 72, seed + 5, 0, 0, 0.5f);
            for (int k = 0; k < 6; k++)
            {
                float turn = 15 + 60 * k, from = give + 0.05f * k;
                Column(o, k % 3 == 0 ? ChronoHeld : k % 3 == 1 ? ChronoSand : ChronoDawn, t, from, from + 0.75f, Cos(turn) * 118, Sin(turn) * 62 - 8, 34, 128, 0.8f, true);
            }
            if (t >= give)
            {
                // And on it goes, the right way round, over the whole floor.
                float ticks = ChronoTicks(t - give - 0.5f, 0.26f), D = 336 * (0.4f + 0.6f * Out(given)), first = 360 * Out(given);
                ChronomancerFace(o, t < give + 0.5f ? ChronoSand : ChronoDawn, D, 0, 0, 1 - last, ChronomancerWorn(last), true, ChronomancerDeep);
                ChronomancerSlice(o, ChronoSand, D, 0, 0, ChronoTop - first - 30 * ticks, given < 1 ? 160 : 70, (given < 1 ? 1 : 0.8f) * (1 - last));
                ChronomancerHand(o, ChronoSand, 0, 0, ChronoTop - first - 30 * ticks, 172, 1 - last);
                ChronomancerHand(o, ChronoDawn, 0, 0, ChronoTop - 60 - 5 * ticks, 112, 1 - last, true);
                for (int k = 0; k < 6; k++) ChronomancerMarks(o, k % 2 == 0 ? ChronoDawn : ChronoSand, t, give + 0.76f + 0.26f * k, 0.5f, 170 + 6 * k, 0, 0, 0.9f - 0.1f * k);
            }
            Drift(o, ChronoSand, SkillFxArt.Motes, t, give + 0.15f, end, 300, 60, 0, 6, 1, 0.8f, true);
        }

        // ---- where it lands ----

        static void ChronomancerGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                // The hand is in them: a face shuts on it, and its ticks go slower and slower.
                case "time_bolt":
                {
                    float slow = 90 * ChronoSnap(t, 0.06f) + 60 * ChronoSnap(t, 0.18f) + 30 * ChronoSnap(t, 0.34f), worn = U(t, 0.42f, 0.64f);
                    Aura(o, ChronoSand, 144, 0, Body, 1 - U(t, 0.1f, 0.5f), true, true);
                    ChronomancerFace(o, ChronoSand, 84, 0, Body, 1 - worn, ChronomancerWorn(worn), true, ChronomancerSunk);
                    ChronomancerSlice(o, ChronoHeld, 84, 0, Body, face + 180 - slow, slow, 1 - U(t, 0.36f, 0.6f));
                    ChronomancerMarks(o, ChronoSand, t, 0, 0.32f, 58, 0, Body);
                    ChronomancerMarks(o, ChronoHeld, t, 0.18f, 0.34f, 50, 0, Body, 0.9f);
                    Flare(o, ChronoSand, t, 0, 0.2f, 88, 0, Body, seed);
                    return;
                }
                // The coin is as wide as the field, and over it one swing of a pendulum that does not get to its end.
                case "slow_field":
                {
                    if (R < 10) R = 48;
                    float open = Out(U(t, 0.02f, 0.14f)), slow = Out(U(t, 0, 0.8f)), worn = U(t, 0.78f, 1.02f), D = 2.5f * R * (0.4f + 0.6f * open);
                    Aura(o, ChronoSand, 3 * R, 0, 0, 0.8f * (1 - U(t, 0.4f, 0.95f)), true, true);
                    ChronomancerFace(o, ChronoSand, D, 0, 0, 1 - worn, ChronomancerWorn(worn), true, ChronomancerSunk);
                    ChronomancerSlice(o, ChronoDawn, D, 0, 0, ChronoTop - 30 * (float)Math.Floor(17 * slow), 150 * (1 - slow) + 24, 1 - worn);
                    ChronomancerPendulum(o, ChronoSand, 0, 88, -38 + 58 * Out(U(t, 0.04f, 0.9f)), 104, U(t, 0, 0.06f) * (1 - U(t, 0.8f, 1f)), true, ChronomancerSunk);
                    ChronomancerMarks(o, ChronoSand, t, 0.02f, 0.4f, R * 1.35f);
                    ChronomancerMarks(o, ChronoDawn, t, 0.4f, 0.55f, R * 1.15f, 0, 0, 0.9f);
                    return;
                }
                case "stasis":
                    ChronomancerFace(o, ChronoHeld, 52, 0, 0, 1 - U(t, 0.3f, 0.7f), ChronomancerWorn(U(t, 0.35f, 0.7f)), true, ChronomancerSunk);
                    return;
                // Either end of the skip.
                case "time_leap":
                    ChronomancerFace(o, ChronoHeld, 72, 0, 0, 1 - U(t, 0.2f, 0.5f), ChronomancerWorn(U(t, 0.2f, 0.5f)), true, ChronomancerSunk);
                    ChronomancerSlice(o, ChronoSand, 72, 0, 0, ChronoTop - 90 * ChronoSnap(t, 0.12f), 90, 1 - U(t, 0.2f, 0.45f));
                    ChronomancerMarks(o, ChronoHeld, t, 0, 0.36f, 52);
                    return;
                // The glass over the one it takes: over it goes, dry it runs, and it breaks.
                case "aging":
                {
                    const float turned = 0.3f, dry = 0.78f, end = 1.4f, cy = Body + 36;
                    float worn = U(t, dry + 0.05f, 1.16f), a = U(t, 0, 0.06f) * (1 - worn), old = U(t, 1.0f, end);
                    Night(o, FxRamp.Night, t, 0, 0.16f, dry, 0.4f, 0.72f);
                    Tide(o, ChronoSand, t, turned, 0.5f, 0.3f, 2);
                    Aura(o, ChronoHeld, 200, 0, cy, 0.9f * a, true);
                    ChronomancerFace(o, t < dry ? ChronoSand : ChronoGrey, 148, 0, 0, U(t, 0, 0.1f) * (1 - old), ChronomancerWorn(old), true, ChronomancerSunk);
                    if (In(t, turned, dry)) ChronomancerSlice(o, ChronoSand, 148, 0, 0, ChronoTop - 30 * (float)Math.Floor(50 * U(t, turned, dry)), 150, 0.9f);
                    ChronomancerGlass(o, ChronoSand, 112, 0, cy, -180 * (1 - ChronoSnap(t, 0.2f)), U(t, turned, dry), a, ChronomancerWorn(worn), true, 0xD2D8E6);
                    ChronomancerMarks(o, ChronoSand, t, 0.2f, 0.4f, 104);
                    Tide(o, ChronoGrey, t, dry, 0.5f, 0.45f, 2);
                    Flare(o, ChronoHeld, t, dry + 0.04f, 0.24f, 136, 0, cy, seed, 1, true);
                    ChronomancerMarks(o, ChronoGrey, t, dry + 0.04f, 0.46f, 128);
                    Roller(o, ChronoGrey, 7, t, dry + 0.04f, 0.56f, 16, 82, 52, seed, 0, 0, 0.7f);
                    return;
                }
                case "haste_field":
                    ChronomancerWheel(o, ChronoSand, 60, 0, 0, 2 * ChronoTicks(t, 0.06f), 1 - U(t, 0.45f, 0.8f), ChronomancerWorn(U(t, 0.45f, 0.8f)), true, ChronomancerSunk);
                    ChronomancerMarks(o, ChronoSand, t, 0, 0.4f, 44);
                    return;
                case "time_stop":
                    ChronomancerFace(o, ChronoGrey, 60, 0, 0, 1 - U(t, 0.3f, 0.6f), ChronomancerWorn(U(t, 0.3f, 0.6f)), true, ChronomancerSunk);
                    return;
                case "regression":
                {
                    const float give = 1.74f;
                    if (t < give) ChronomancerSpring(o, ChronoHeld, 60, 0, 0, -ChronoTicks(t, 0.09f), 0.9f * U(t, 0, 0.1f), true);
                    else
                    {
                        float u = U(t, give, 2.3f);
                        ChronomancerFace(o, ChronoSand, 76, 0, 0, 1 - u * u, ChronomancerWorn(u - 0.3f), true, ChronomancerSunk);
                        ChronomancerSlice(o, ChronoSand, 76, 0, 0, ChronoTop - 360 * Out(u), 140, 1 - u);
                        ChronomancerMarks(o, ChronoSand, t, give, 0.5f, 58);
                        Flare(o, ChronoSand, t, give, 0.22f, 84, 0, Body, seed);
                    }
                    return;
                }
            }
        }
    }
}
