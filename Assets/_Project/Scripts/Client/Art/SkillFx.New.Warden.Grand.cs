using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the warden's effects (Docs/PlayerMotion.md 4): laid before the fine lines and charms, so they are read
    // over it. Charms as tall as a house are slapped down at corners, the seal is ruled on the floor a corner a beat, waves
    // have four sides; behind the greatest of them stand the gate and the tower. All of it goes as burnt or scattered paper.
    static partial class SkillFx
    {
        // What stands behind bodies is darker than they are, so they are seen before it.
        const uint WardenDusk = 0x1D8D2F0, WardenPaperDusk = 0x1D6CEE0;

        // ---- the class's great pieces ----

        // How far gone something is between two moments: 0 whole, then 1 to 3.
        static int WardenWorn(float t, float from, float to) => t <= from ? 0 : 1 + (int)(2.9f * U(t, from, to));

        static void WardenGreat(List<FxStamp> o, FxRamp ramp, int kind, float width, float x, float y, float alpha = 1, int worn = 0, int variant = 0, float angle = 0, bool ground = true, uint tint = 0)
        {
            if (alpha <= 0.02f) return;
            Put(o, FxShape.OfWarden, ramp, SkillFxArt.Wide(width), SkillFxArt.WardenFrame(kind, worn, 0, variant), x, y, alpha, angle, ground);
            if (tint == 0) return;
            var last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // A building with its foot at a height, so much of it (0 to 1) up out of the floor.
        static void WardenBuilt(List<FxStamp> o, int kind, float width, float x, float foot, float up, float alpha = 1, int worn = 0, int variant = 0, uint tint = WardenDusk)
        {
            int wide = SkillFxArt.Wide(width), sunk = (int)(15.9f * (1 - up)), tall = Math.Max(2, 2 * (SkillFxArt.WardenHeight(kind, wide) * (16 - sunk) / 32));
            Put(o, FxShape.OfWarden, WardenLine, wide, SkillFxArt.WardenFrame(kind, worn, sunk, variant), x, foot + tall / 2f, alpha, 0, true);
            var last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // A wave with four sides, going out and wearing thin; inward, it closes on the middle instead.
        static void WardenWave(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x = 0, float y = 0, bool diamond = false, float alpha = 1, float start = 0.2f, bool inward = false)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, open = inward ? 1 - (1 - start) * u * u : start + (1 - start) * Out(U(u, 0, 0.8f));
            WardenGreat(o, ramp, diamond ? SkillFxArt.WardenDiamond : SkillFxArt.WardenSquare, 2 * R * open, x, y, alpha * (inward ? U(u, 0, 0.2f) : u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.45f), inward ? 0 : (int)(u * 4));
        }

        // The seal ruled on the floor, a quarter a beat (none: all at once), worn away from until on.
        static void WardenRuled(List<FxStamp> o, FxRamp ramp, float t, float from, float beat, float until, float R, float x = 0, float y = 0, float alpha = 0.9f, float fade = 0.4f, float angle = 0)
        {
            if (!In(t, from, until + fade)) return;
            int drawn = beat <= 0 ? 0 : 1 + (int)((t - from) / beat);
            float land = beat <= 0 ? U(t, from, from + 0.07f) : 1;
            WardenGreat(o, ramp, SkillFxArt.WardenSeal, 2 * R * (1.3f - 0.3f * land), x, y, alpha * (0.4f + 0.6f * land) * (1 - 0.5f * U(t, until, until + fade)), WardenWorn(t, until, until + fade), drawn >= 4 ? 0 : drawn, angle);
        }

        // A charm as tall as a house slapped down with its foot at a spot: alight as it lands, then hanging there, then burnt from below.
        static void WardenSlap(List<FxStamp> o, float t, float at, float until, float width, float x, float foot, int seed, float alpha = 1, float drop = 90, float burns = 0.34f, bool wave = true, bool ground = true)
        {
            const float falls = 0.07f;
            if (!In(t, at - falls, until + burns)) return;
            float u = U(t, at - falls, at), sway = t < at ? 0 : 2 * Sin((t - at) * 300 + seed * 70) * U(t, at, at + 0.2f), v = U(t, until, until + burns);
            int wide = SkillFxArt.Wide(width), tall = SkillFxArt.WardenHeight(SkillFxArt.WardenSlip, wide);
            if (wave && t >= at) WardenWave(o, WardenLive, t, at, 0.34f, width * 0.95f, x, foot + 4, true);
            WardenGreat(o, WardenPaper, SkillFxArt.WardenSlip, wide, x + sway, foot + tall / 2f + drop * (1 - u * u) + 10 * v, alpha * U(u, 0, 0.25f), WardenWorn(t, until, until + burns), (seed & 3) + (In(t, at, at + 0.12f) || t > until - 0.08f ? 4 : 0), 0, ground, WardenPaperDusk);
        }

        // A band of script run out from one point to another, the letters going along it.
        static void WardenBandAt(List<FxStamp> o, FxRamp ramp, float t, float from, float grow, float until, float x0, float y0, float x1, float y1, float alpha = 1, bool ground = true, bool lit = false)
        {
            const float fade = 0.25f;
            if (!In(t, from, until + fade)) return;
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy), u = Out(U(t, from, from + grow));
            int size = SkillFxArt.Wide(length * u);
            if (length < 8) return;
            float k = Math.Min(1.2f, size / length) / 2;
            WardenGreat(o, ramp, SkillFxArt.WardenBand, size, x0 + dx * k, y0 + dy * k, alpha, WardenWorn(t, until, until + fade), 3 - ((int)(t * 16) & 3) + (lit ? 4 : 0), (float)Math.Atan2(dy, dx) * Deg, ground);
        }

        // One leaf of the screen stood up at a place, lit as it comes.
        static void WardenLeaf(List<FxStamp> o, float t, float at, float until, float width, float x, float y, float angle = 0, float alpha = 1, float gleam = -1, bool ground = true)
        {
            const float gone = 0.3f;
            if (!In(t, at, until + gone)) return;
            float up = Out(U(t, at, at + 0.09f)), v = U(t, until, until + gone);
            bool lit = In(t, at, at + 0.1f) || gleam >= 0 && In(t, gleam, gleam + 0.1f);
            WardenGreat(o, WardenLive, SkillFxArt.WardenScreen, width, x, y - 14 * (1 - up), alpha * (0.3f + 0.7f * up) * (1 - 0.4f * v), WardenWorn(t, until, until + gone), lit ? 1 : 0, angle, ground, lit ? 0 : WardenDusk);
        }

        // Where the force of a thing is: its light, spikes, paper flung out.
        static void WardenBurstAt(List<FxStamp> o, FxRamp ramp, float t, float from, float x, float y, float size, int seed, bool ground = true)
        {
            if (In(t, from, from + 0.5f)) Aura(o, ramp, size * 1.4f, x, y, 0.9f * (1 - U(t, from + 0.08f, from + 0.5f)), true);
            Flare(o, ramp, t, from, 0.26f, size, x, y, seed, 1, ground);
            Spray(o, WardenPaper, SkillFxArt.Shards, t, from + 0.02f, 0.5f, size * 1.25f, x, y, seed, 1, ground);
        }

        // ---- a skill's great layer ----

        static void WardenGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "ward_bolt":
                {
                    const float hit = 0.05f;
                    float x = dx * 22, y = Body + dy * 22, go = Out(U(t, hit, 0.26f));
                    if (In(t, 0, 0.5f)) Aura(o, WardenLine, 112, x, y, 0.9f * U(t, 0, hit) * (1 - U(t, 0.16f, 0.5f)), true);
                    WardenWave(o, WardenLine, t, 0, hit, 34, x, y, true, 1, 0.3f, true);
                    // The charm goes out of the diamond as great as a door.
                    if (In(t, hit, 0.4f)) WardenGreat(o, WardenPaper, SkillFxArt.WardenSlip, 32, x + dx * 34 * go, y + dy * 34 * go, 1, WardenWorn(t, 0.16f, 0.4f), seed & 3 | 4, face - 90, true, WardenPaperDusk);
                    WardenWave(o, WardenLive, t, hit, 0.34f, 38, x, y, true);
                    WardenWave(o, WardenLine, t, hit + 0.06f, 0.36f, 46, x, y);
                    Flare(o, WardenPaper, t, hit, 0.18f, 64, x, y, seed, 1, true);
                    break;
                }
                case "protect_sign":
                {
                    const float hit = 0.06f, up = 0.3f, shut = 0.44f, sinks = 0.7f;
                    float x = c.AwayX, y = c.AwayY;
                    WardenRuled(o, WardenLine, t, hit, 0.055f, sinks, 40, x, y, 0.9f, 0.28f);
                    if (In(t, hit, 0.95f)) Aura(o, WardenLive, 128, x, y + 8, 0.8f * U(t, hit, up) * (1 - U(t, sinks, 0.95f)), true);
                    // A great charm on each side, closing on them as the box shuts.
                    for (int side = -1; side <= 1; side += 2)
                        WardenSlap(o, t, hit + 0.1f + (side > 0 ? 0.055f : 0), sinks, 24, x + side * (34 - 6 * Out(U(t, up, shut))), y - 16, seed + side + 1, 1, 60, 0.26f);
                    WardenWave(o, WardenLive, t, shut, 0.4f, 58, x, y);
                    WardenWave(o, WardenPaper, t, shut + 0.05f, 0.36f, 42, x, y, true);
                    Flare(o, WardenPaper, t, shut, 0.2f, 72, x, y + 16, seed, 1, true);
                    break;
                }
                case "raise_barrier":
                {
                    const float hit = 0.06f, beat = 0.05f, up = 0.24f, goes = 0.56f;
                    float far = 38, px = -dy, py = dx;
                    if (In(t, hit, 0.9f)) Aura(o, WardenLive, 144, dx * far, dy * far + 8, 0.85f * U(t, hit, up) * (1 - U(t, goes, 0.9f)), true);
                    // Five leaves of a screen across the way, the far ones laid first.
                    for (int n = 0; n < 5; n++)
                    {
                        int i = py * (n - 2) > 0 || py == 0 ? 4 - n : n;
                        float off = (i - 2) * 25, at = hit + beat * Math.Abs(i - 2);
                        WardenLeaf(o, t, at, goes + 0.03f * Math.Abs(i - 2), 24, dx * far + px * off, 12 + dy * far + py * off * 0.8f, 0, 1, up + 0.06f + 0.03f * i);
                    }
                    WardenWave(o, WardenLine, t, up, 0.42f, 66, dx * far, dy * far);
                    WardenWave(o, WardenLive, t, up + 0.05f, 0.38f, 48, dx * far, dy * far, true);
                    Flare(o, WardenPaper, t, up, 0.2f, 88, dx * far, dy * far + 14, seed, 0.9f, true);
                    Roller(o, FxRamp.Dust, 6, t, hit, 0.5f, 12, 46, 32, seed, dx * far, dy * far, 0.6f);
                    break;
                }
                case "recall_wards":
                {
                    const float hit = 0.04f, home = 0.37f;
                    float far = Math.Max(24, R - 4);
                    // Squares close on him one inside another; the charms come home with them.
                    for (int k = 0; k < 3; k++) WardenWave(o, k % 2 == 0 ? WardenLive : WardenLine, t, hit + 0.09f * k, 0.2f, far * 1.5f, 0, 2, k % 2 == 1, 1, 0.2f, true);
                    if (In(t, hit, home + 0.02f))
                        for (int k = 0; k < 4; k++)
                        {
                            float u = U(t, hit + 0.02f * k, home), reach = far * 1.5f * (1 - u * u);
                            WardenGreat(o, WardenPaper, SkillFxArt.WardenSlip, 24, Cos(45 + 90 * k) * reach, 10 + Sin(45 + 90 * k) * reach * 0.8f, U(u, 0, 0.2f), 0, k + 4, 0, true, WardenPaperDusk);
                        }
                    if (In(t, home - 0.15f, 0.8f)) Aura(o, WardenLive, 144, 0, Body, 0.95f * U(t, home - 0.15f, home) * (1 - U(t, home + 0.08f, 0.8f)), true);
                    WardenWave(o, WardenPaper, t, home, 0.4f, far * 1.55f, 0, 2);
                    WardenWave(o, WardenLive, t, home + 0.04f, 0.4f, far * 1.2f, 0, 2, true);
                    Flare(o, WardenPaper, t, home, 0.22f, 88, 0, Body, seed, 1, true);
                    break;
                }
                case "reflect_veil":
                {
                    const float hit = 0.06f, open = 0.26f, shuts = 0.98f;
                    float far = Math.Max(26, R - 6) + 14;
                    Night(o, WardenLine, t, 0, 0.1f, 0.84f, 0.34f, 0.5f);
                    Quake(o, t, open, 0.15f);
                    if (In(t, hit, 1.15f)) Aura(o, WardenLive, 224, dx * 26, 8 + dy * 26, 0.8f * U(t, hit, open) * (1 - U(t, 0.9f, 1.15f)), true);
                    WardenRuled(o, WardenLine, t, hit, 0.05f, 0.86f, 72, 0, 0, 0.85f, 0.32f);
                    // Five leaves of the screen stood round the side he faces, opened like a fan from the middle, clear of one another.
                    for (int n = 0; n < 5; n++)
                    {
                        // The highest on the screen first.
                        int i = Sin(face) > 0.7f ? (n % 2 == 0 ? 2 + n / 2 : 1 - n / 2) : Cos(face) >= 0 ? 4 - n : n;
                        float a = face + (i - 2) * 38, lag = 0.045f * Math.Abs(i - 2), gleam = (t < 0.5f ? 0.3f : 0.64f) + 0.03f * i;
                        WardenLeaf(o, t, hit + lag, shuts - 0.12f + 0.03f * i, 32, 10 * dx + Cos(a) * far * 1.5f, 12 + Sin(a) * far * 1.35f, 0, 1, gleam);
                    }
                    WardenWave(o, WardenLive, t, open, 0.46f, 104, dx * 14, dy * 14);
                    WardenWave(o, WardenLine, t, open + 0.07f, 0.46f, 84, dx * 14, dy * 14, true);
                    WardenWave(o, WardenPaper, t, 0.64f, 0.44f, 92, dx * 14, dy * 14, true, 0.9f);
                    Flare(o, WardenPaper, t, open, 0.26f, 144, dx * far, 10 + dy * far, seed, 1, true);
                    Drift(o, WardenPaper, SkillFxArt.Shards, t, open, 1.2f, 144, 22, dx * 20, 10 + dy * 20);
                    break;
                }
                case "seal_circle":
                {
                    const float hit = 0.07f, beat = 0.07f, stamp = 0.42f, wear = 0.86f;
                    float L = c.Length > 0 ? c.Length : 46, x = dx * L, y = dy * L, half = Math.Max(20, R * 0.72f);
                    Night(o, WardenLine, t, 0, 0.1f, 0.8f, 0.36f, 0.5f);
                    WardenRuled(o, WardenLine, t, hit, beat, 0.36f, 34, dx * 30, dy * 30, 0.9f, 0.08f);
                    // The charm comes down flat on the spot, twice the height of a man, and the seal is stamped under it.
                    WardenSlap(o, t, stamp, wear, 56, x, y - 14, seed, 1, 120, 0.3f);
                    WardenRuled(o, WardenLine, t, stamp, 0, wear, half * 1.9f, x, y, 0.95f, 0.34f);
                    if (In(t, stamp, 1.15f)) Aura(o, WardenLive, 208, x, y + 6, 0.9f * (1 - U(t, stamp + 0.2f, 1.15f)), true);
                    Quake(o, t, stamp, 0.22f);
                    for (int k = 0; k < 4; k++)
                        WardenSlap(o, t, stamp + 0.1f + 0.045f * k, wear + 0.02f * k, 24, x + WardenX(k, half * 1.35f, 0), y + WardenY(k, half * 1.35f, 0) - 8, seed + k, 1, 60, 0.28f, false);
                    WardenWave(o, WardenLive, t, stamp, 0.46f, 100, x, y);
                    WardenWave(o, WardenLine, t, stamp + 0.07f, 0.48f, 116, x, y, true);
                    WardenWave(o, WardenPaper, t, wear, 0.34f, 84, x, y, false, 0.8f);
                    Flare(o, WardenPaper, t, stamp, 0.26f, 144, x, y, seed, 1, true);
                    Roller(o, FxRamp.Dust, 7, t, stamp, 0.6f, 14, 72, 44, seed, x, y, 0.65f);
                    break;
                }
                case "drawing_ward":
                {
                    const float hit = 0.05f, taut = 0.14f, haul = 0.3f, again = 0.5f, home = 0.7f;
                    float far = Math.Max(36, R);
                    Night(o, WardenLine, t, 0, 0.08f, 0.78f, 0.36f, 0.5f);
                    WardenRuled(o, WardenLine, t, hit, 0.03f, 0.84f, far * 1.5f, 0, 0, 0.85f, 0.32f);
                    // Bands of script from four corners, hauled in hand over hand.
                    float pull = 0.42f * Out(U(t, haul, haul + 0.12f)) + 0.42f * Out(U(t, again, again + 0.12f));
                    for (int k = 0; k < 4; k++)
                    {
                        float a = 45 + 90 * k, reach = far * 2.5f * (1 - pull);
                        WardenBandAt(o, WardenLive, t, hit, 0.09f, home, Cos(a) * 8, 2 + Sin(a) * 8, Cos(a) * reach, 2 + Sin(a) * reach, 1, true, t < taut + 0.05f || In(t, haul, haul + 0.07f) || In(t, again, again + 0.07f));
                        if (In(t, taut, home + 0.05f)) WardenGreat(o, WardenPaper, SkillFxArt.WardenSlip, 32, Cos(a) * reach, 12 + Sin(a) * reach, U(t, taut, taut + 0.05f), 0, k + (t > again ? 4 : 0), 0, true, WardenPaperDusk);
                    }
                    Quake(o, t, haul, 0.12f);
                    Quake(o, t, home, 0.22f);
                    WardenWave(o, WardenLive, t, haul - 0.05f, 0.22f, far * 2.6f, 0, 0, false, 1, 0.4f, true);
                    WardenWave(o, WardenLine, t, again - 0.03f, 0.23f, far * 2.3f, 0, 0, true, 1, 0.2f, true);
                    if (In(t, haul, 1.15f)) Aura(o, WardenLive, 208, 0, Body, 0.95f * U(t, haul, home) * (1 - U(t, home + 0.08f, 1.15f)), true);
                    WardenWave(o, WardenPaper, t, home, 0.46f, far * 2.3f);
                    WardenWave(o, WardenLive, t, home + 0.05f, 0.44f, far * 1.8f, 0, 0, true);
                    WardenBurstAt(o, WardenPaper, t, home, 0, Body, 136, seed);
                    break;
                }
                case "resonance":
                {
                    const float hit = 0.07f, gap = 0.3f;
                    float far = Math.Max(40, R);
                    Night(o, WardenLine, t, 0, 0.1f, 1.02f, 0.44f, 0.54f);
                    int beats = t < hit ? 0 : Math.Min(3, 1 + (int)((t - hit) / gap));
                    float since = t - hit - gap * (beats - 1), ring = beats > 0 ? 1 - U(since, 0, 0.26f) : 0;
                    // The gate stands up behind him, and opens one notch at each stroke.
                    if (In(t, 0, 1.4f))
                    {
                        float up = Out(U(t, 0, hit + 0.05f)), v = U(t, 1.0f, 1.4f);
                        Aura(o, WardenPaper, 192 + 32 * beats, 0, 30, (0.35f + 0.5f * ring) * (1 - v), true);
                        WardenBuilt(o, SkillFxArt.WardenGate, 144, 0, -18 + (beats > 0 && since < 0.05f ? 3 : 0), up, 1 - 0.4f * v, WardenWorn(t, 1.0f, 1.4f), beats);
                    }
                    WardenRuled(o, WardenLine, t, hit, 0, 1.0f, far * 1.6f, 0, 0, 0.85f, 0.4f);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = hit + gap * k;
                        Quake(o, t, at, 0.12f + 0.05f * k);
                        WardenWave(o, k % 2 == 0 ? WardenLive : WardenLine, t, at, 0.5f, far * (2.1f + 0.35f * k), 0, 0, k % 2 == 1);
                        WardenWave(o, WardenPaper, t, at + 0.06f, 0.44f, far * (1.5f + 0.3f * k), 0, 0, k % 2 == 0, 0.9f);
                        Flare(o, WardenPaper, t, at, 0.22f, 96 + 32 * k, 0, 20, seed + k, 0.9f, true);
                        // Two more charms at every stroke, further out each time.
                        for (int side = -1; side <= 1; side += 2)
                            WardenSlap(o, t, at + 0.05f, 1.0f + 0.04f * k, 32, side * (64 + 34 * (k == 2 ? 0.1f : k)), k == 2 ? -74 : -28 - 4 * k, seed + k * 2 + side + 1, 1, 90, 0.34f);
                    }
                    Tide(o, WardenLive, t, hit + 2 * gap, 0.36f, 0.22f);
                    Drift(o, WardenPaper, SkillFxArt.Shards, t, hit + 0.1f, 1.5f, 208, 30, 0, 10);
                    break;
                }
                case "ward_burst":
                {
                    const float hit = 0.09f;
                    float far = Math.Max(40, R);
                    Night(o, WardenLine, t, 0, 0.07f, 0.96f, 0.48f, 0.56f);
                    // A great charm stands up behind him, three times a man; it goes, and all the wards with it.
                    WardenRuled(o, WardenLine, t, 0, 0, 0.9f, far * 1.5f, 0, 0, 0.95f, 0.42f);
                    if (In(t, 0, 1.2f)) Aura(o, WardenPaper, 256, 0, 16, 0.9f * U(t, 0, hit) * (1 - U(t, 0.4f, 1.2f)), true);
                    WardenSlap(o, t, 0.06f, 0.62f, 72, 0, -34, seed | 1, 1, 50, 0.5f, false);
                    for (int k = 0; k < 6; k++)
                    {
                        // Leaves of the broken ward blown out from round him, turning.
                        float u = U(t, hit, hit + 0.62f + 0.05f * (k % 3)), a = 30 + 60 * k, reach = 20 + far * 2.1f * Out(u);
                        if (t < hit || u >= 1) continue;
                        WardenGreat(o, WardenLive, SkillFxArt.WardenScreen, 32, Cos(a) * reach, 6 + Sin(a) * reach * 0.85f, 1 - 0.5f * u, (int)(u * 3.9f), u < 0.2f ? 1 : 0, (k % 2 == 0 ? 1 : -1) * 90 * (int)(u * 2.4f));
                    }
                    Quake(o, t, hit, 0.25f);
                    Quake(o, t, hit + 0.34f, 0.18f);
                    Blaze(o, WardenPaper, t, hit, 0.22f, 2);
                    WardenWave(o, WardenPaper, t, hit, 0.5f, far * 2.6f);
                    WardenWave(o, WardenLive, t, hit + 0.17f, 0.5f, far * 2.7f, 0, 0, true);
                    WardenWave(o, WardenLine, t, hit + 0.34f, 0.54f, far * 2.8f);
                    WardenWave(o, WardenPaper, t, 0.68f, 0.5f, far * 2.2f, 0, 0, true, 0.8f);
                    WardenBurstAt(o, WardenPaper, t, hit, 0, Body, 176, seed);
                    WardenBurstAt(o, WardenLive, t, 0.66f, 0, 30, 160, seed + 1);
                    Roller(o, FxRamp.Dust, 7, t, hit, 0.8f, 16, far * 2, 60, seed, 0, 0, 0.6f);
                    Drift(o, WardenPaper, SkillFxArt.Shards, t, 0.4f, 1.5f, 208, -26, 0, 12);
                    break;
                }
                case "guardian_circle":
                {
                    const float hit = 0.08f, beat = 0.045f, rises = 0.5f, locks = 0.8f, sinks = 1.2f, life = 1.6f;
                    float far = Math.Max(48, R), half = far * 0.68f;
                    Night(o, WardenLine, t, 0, 0.12f, 1.14f, 0.44f, 0.5f);
                    WardenRuled(o, WardenLine, t, hit, beat * 2, sinks, half * 1.5f, 0, 0, 0.9f, life - sinks);
                    // The tower comes up out of the middle of it, a storey a beat, and goes back down as they do.
                    if (In(t, hit, life))
                    {
                        float step = 0.18f, n = U(t, hit, hit + 4 * step) * 4, up = Math.Min(1, ((int)n + Out(U(n - (int)n, 0, 0.6f))) / 4);
                        Aura(o, WardenPaper, 256, 0, 26, 0.8f * U(t, hit, locks) * (1 - U(t, sinks, life)), true);
                        WardenBuilt(o, SkillFxArt.WardenTower, 104, 0, -26, up, 1 - 0.4f * U(t, sinks, life), WardenWorn(t, sinks, life));
                        for (int k = 0; k < 4; k++)
                        {
                            Quake(o, t, hit + step * k, 0.1f + 0.04f * k);
                            WardenWave(o, k % 2 == 0 ? WardenLive : WardenLine, t, hit + step * k, 0.44f, half * (1.3f + 0.35f * k), 0, 0, k % 2 == 1, 0.9f);
                        }
                    }
                    // Charms at the four sides, facing out.
                    for (int k = 0; k < 4; k++)
                    {
                        float a = 90 * k + 45;
                        WardenSlap(o, t, rises + 0.06f * k, sinks + 0.03f * k, 32, Cos(a) * half * 1.7f, Sin(a) * half * 1.15f - 26, seed + k, 1, 80, 0.32f);
                    }
                    WardenWave(o, WardenPaper, t, locks, 0.5f, far * 2);
                    WardenWave(o, WardenLive, t, locks + 0.06f, 0.5f, far * 1.6f, 0, 0, true);
                    Flare(o, WardenPaper, t, locks, 0.3f, 176, 0, 40, seed, 1, true);
                    Tide(o, WardenLive, t, locks, 0.36f, 0.22f);
                    Drift(o, WardenLive, SkillFxArt.Motes, t, rises, life, 176, 40, 0, 8);
                    break;
                }
                case "sanctuary": WardenSanctuaryGrand(c, t, o); break;
                case "net_of_heaven": WardenNetGrand(c, t, o); break;
            }
        }

        static void WardenGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "ward_bolt":
                    if (In(t, 0, 0.44f)) Aura(o, WardenLive, 88, 0, Body, 0.9f * (1 - U(t, 0.1f, 0.44f)), true);
                    if (In(t, 0, 0.36f)) WardenGreat(o, WardenPaper, SkillFxArt.WardenSlip, 24, 0, 14, 1, WardenWorn(t, 0.1f, 0.36f), c.Seed & 3 | 4, 0, true, WardenPaperDusk);
                    WardenWave(o, WardenLive, t, 0, 0.34f, 34, 0, 2);
                    WardenWave(o, WardenLine, t, 0.06f, 0.36f, 40, 0, 2, true);
                    break;
                case "ward_burst":
                    WardenWave(o, WardenLive, t, 0, 0.36f, 38, 0, 2, true);
                    Flare(o, WardenPaper, t, 0, 0.2f, 64, 0, Body, c.Seed, 1, true);
                    break;
                case "seal_circle":
                    WardenWave(o, WardenLine, t, 0, 0.3f, 32, 0, 2);
                    break;
            }
        }

        // ---- the last arts ----

        // The sanctuary, in six acts: the light goes out and the floor is ruled, a charm as tall as a house struck down at each corner;
        // the tower comes up a storey a beat, two more beside it; every window is lit; nothing moves; the bell is struck once and
        // all of it is paper; and it snows.
        static void WardenSanctuaryGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.1f, beat = 0.17f, climb = 0.8f, locks = 1.5f, roof = 1.78f, still = 2.58f, rings = 2.75f, life = 4.3f;
            float R = Math.Max(80, c.Radius), half = R * 0.7f, step = (locks - climb) / 4;
            int seed = c.Seed;
            Night(o, WardenLine, t, 0, 0.12f, 3.5f, 0.75f, 0.66f);
            if (In(t, still, rings)) Night(o, WardenLine, t, still, 0.05f, rings - 0.02f, 0.02f, 0.4f);
            WardenRuled(o, WardenLine, t, hit, beat, 3.2f, R * 1.35f, 0, 0, 0.95f, 0.8f);
            if (In(t, 0, hit + 0.05f)) WardenWave(o, WardenPaper, t, 0, hit + 0.05f, R * 1.6f, 0, 0, true, 1, 0.1f, true);
            for (int k = 0; k < 4; k++)
            {
                Quake(o, t, hit + beat * k, 0.25f);
                WardenWave(o, k % 2 == 0 ? WardenLive : WardenLine, t, hit + beat * k, 0.5f, 56, WardenX(k, half, 0), WardenY(k, half, 0), k % 2 == 1);
            }
            float glow = t < rings ? U(t, climb, roof) * (1 - 0.6f * U(t, still, still + 0.05f)) : 1 - U(t, rings + 0.2f, 3.7f);
            if (In(t, climb, 3.7f)) Aura(o, WardenPaper, 384, 0, 18, 0.85f * glow, true);

            // The towers: the great one a storey a beat, the two beside it while it is finished.
            float worn = U(t, rings, rings + 0.75f);
            for (int side = -1; side <= 1; side += 2)
            {
                float at = locks - 0.12f + (side > 0 ? 0.1f : 0);
                if (In(t, at, rings + 0.7f)) WardenBuilt(o, SkillFxArt.WardenTower, 88, side * 116, -40 + (In(t, at + 0.12f, at + 0.17f) ? 3 : 0), Out(U(t, at, at + 0.14f)), 1 - 0.4f * worn, WardenWorn(t, rings + 0.04f, rings + 0.7f));
                if (In(t, at, at + 0.5f)) Bank(o, FxRamp.Dust, 96 + 40 * U(t, at, at + 0.5f), side * 112, -40, seed + side + 1, (int)(3.9f * U(t, at, at + 0.5f)), 0.7f, true);
            }
            if (In(t, climb, rings + 0.75f))
            {
                float n = U(t, climb, locks) * 4, up = Math.Min(1, ((int)n + Out(U(n - (int)n, 0, 0.6f))) / 4);
                WardenBuilt(o, SkillFxArt.WardenTower, 128, 0, -70 + (In(n - (int)n, 0.6f, 0.8f) && n < 4 ? 3 : 0), up, 1 - 0.4f * worn, WardenWorn(t, rings + 0.02f, rings + 0.75f));
            }
            for (int k = 0; k < 4; k++)
            {
                float at = climb + step * k;
                Quake(o, t, at, 0.25f + 0.08f * k);
                WardenWave(o, k % 2 == 0 ? WardenLine : WardenLive, t, at, 0.5f, R * (0.9f + 0.25f * k), 0, -20, k % 2 == 1);
                if (In(t, at, at + 0.5f))
                    for (int side = -1; side <= 1; side += 2) Bank(o, FxRamp.Dust, 80 + 50 * U(t, at, at + 0.5f), side * (30 + 40 * Out(U(t, at, at + 0.5f))), -66, seed + k + side, (int)(3.9f * U(t, at, at + 0.5f)), 0.7f, true);
            }
            // Four charms at the corners, the near pair before everything else that stands.
            for (int n = 0; n < 4; n++)
            {
                int k = n < 2 ? n : 5 - n;
                WardenSlap(o, t, hit + beat * k, rings + 0.04f * k, 48, WardenX(k, half, 0) * 1.35f, WardenY(k, half, 0) - 24, seed + k, 1, 120, 0.5f, false);
            }
            // Every window lit: light up through the spire, and square after square of it going out over the land.
            if (In(t, roof, rings)) Column(o, WardenPaper, t, roof, still + 0.05f, 0, 40, 56, 240, 0.7f, true);
            Blaze(o, WardenPaper, t, roof, 0.24f, 2);
            Quake(o, t, roof, 0.4f);
            Flare(o, WardenPaper, t, roof, 0.4f, 288, 0, 60, seed, 1, true);
            for (int k = 0; k < 3; k++)
            {
                WardenWave(o, k % 2 == 0 ? WardenPaper : WardenLive, t, roof + 0.25f * k, 0.55f, R * (2.0f + 0.2f * k), 0, 0, k % 2 == 1);
                if (k > 0) Tide(o, WardenLive, t, roof + 0.25f * k, 0.22f, 0.2f);
            }
            Drift(o, WardenLive, SkillFxArt.Motes, t, 1.2f, rings, 288, 60, 0, 10);

            // The bell.
            Blaze(o, WardenPaper, t, rings, 0.38f, 2);
            Quake(o, t, rings, 0.8f, 0.14f);
            Quake(o, t, rings + 0.16f, 0.4f);
            Tide(o, WardenPaper, t, rings, 0.7f, 0.42f);
            WardenWave(o, WardenPaper, t, rings, 0.7f, 224);
            WardenWave(o, WardenLive, t, rings + 0.1f, 0.75f, 224, 0, 0, true);
            WardenWave(o, WardenLine, t, rings + 0.22f, 0.8f, 208);
            WardenWave(o, WardenPaper, t, rings + 0.4f, 0.8f, 192, 0, 0, true, 0.8f);
            Flare(o, WardenPaper, t, rings, 0.5f, 416, 0, 24, seed + 2, 1, true);
            Spray(o, WardenPaper, SkillFxArt.Shards, t, rings, 0.9f, 416, 0, 20, seed, 1, true);
            // Paper and light coming down over all of it.
            Drift(o, WardenPaper, SkillFxArt.Shards, t, rings + 0.3f, life, 352, -46, 0, 14, 1, 0.9f);
            Drift(o, WardenLive, SkillFxArt.Motes, t, rings + 0.5f, life, 352, -34, 0, 6, 0.9f, 1f);
        }

        // The net of heaven, in six acts: four bands of script are let down from the corners of the sky; the net falls on them and is shut;
        // the gate it hangs from stands up behind, and opens a notch each time the net is drawn tight; silence; it is cut, and
        // gate and net fly apart; the seal is left burning on the floor, and paper comes down.
        static void WardenNetGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.09f, woven = 0.42f, stands = 0.5f, still = 2.84f, cut = 3f, life = 4.4f;
            float R = Math.Max(90, c.Radius), cy = 4, grip = 0, since = 9;
            int seed = c.Seed, drawn = 0;
            for (int k = 0; k < 3; k++)
            {
                float at = 0.95f + 0.7f * k;
                grip += Out(U(t, at, at + 0.1f));
                if (t >= at) { since = t - at; drawn = k + 1; }
            }
            float ring = drawn > 0 ? 1 - U(since, 0, 0.4f) : 0;
            Night(o, WardenLine, t, 0, 0.08f, 3.6f, 0.75f, 0.68f);
            if (In(t, still, cut)) Night(o, WardenLine, t, still, 0.05f, cut - 0.02f, 0.02f, 0.42f);
            WardenRuled(o, WardenLine, t, hit + 0.06f, 0.07f, 3.5f, R * 1.4f, 0, cy, 0.75f, 0.8f);

            // The gate, screen high, and what is behind it.
            float opened = t < cut ? (0.25f + 0.2f * drawn + 0.3f * ring) * (1 - 0.6f * U(t, still, still + 0.05f)) : 1 - U(t, cut + 0.2f, 3.9f);
            if (In(t, stands, 3.9f)) Aura(o, WardenPaper, 288 + 32 * drawn, 0, 30, U(t, stands, stands + 0.2f) * opened, true);
            if (In(t, stands, cut + 0.75f))
                WardenBuilt(o, SkillFxArt.WardenGate, 224, 0, -58 + (since < 0.05f ? 4 : 0), Out(U(t, stands, stands + 0.2f)), 1 - 0.4f * U(t, cut, cut + 0.75f), WardenWorn(t, cut + 0.02f, cut + 0.75f), drawn);
            if (In(t, stands, stands + 0.6f))
                for (int side = -1; side <= 1; side += 2) Bank(o, FxRamp.Dust, 112 + 48 * U(t, stands, stands + 0.6f), side * (60 + 40 * Out(U(t, stands, stands + 0.6f))), -52, seed + side + 1, (int)(3.9f * U(t, stands, stands + 0.6f)), 0.75f, true);
            Quake(o, t, stands + 0.12f, 0.45f);
            WardenWave(o, WardenLine, t, stands + 0.12f, 0.5f, R * 1.7f, 0, 0, true);

            // The bands, from beyond the corners of the picture to the corners of the net.
            float shut = Out(U(t, hit, woven)), width = t < cut ? (448 - 128 * shut) - 42 * grip : 192 + 192 * Out(U(t, cut, cut + 0.5f)), corner;
            // In steps of 64, so that few pictures of it are kept.
            width = 64 * (float)Math.Round(width / 64);
            corner = width / 2;
            for (int k = 0; k < 4; k++)
            {
                float a = 45 + 90 * k, x = Cos(a) * 1.414f * corner, y = cy + Sin(a) * 1.414f * corner * 0.8f, ex = Cos(a) * 330, ey = cy + Sin(a) * 280;
                if (t < hit) WardenBandAt(o, WardenPaper, t, 0, hit, hit, ex, ey, 0, cy, 1, true, true);
                WardenBandAt(o, k % 2 == 0 ? WardenLive : WardenLine, t, hit, 0.02f, cut, x, y, ex, ey, 1, true, since < 0.12f);
            }
            // The net itself: down out of the sky, then a notch smaller at every haul.
            if (In(t, hit, cut + 0.55f))
                WardenGreat(o, WardenLine, SkillFxArt.WardenNet, width, 0, cy, (In(t, hit + 0.1f, still) && since > 0.12f ? 0.7f : 1) * (t < cut ? 1 : 1 - 0.4f * U(t, cut, cut + 0.55f)), WardenWorn(t, cut, cut + 0.55f), t < hit + 0.08f || since < 0.09f || In(t, still, cut + 0.05f) ? 1 : 0);
            WardenBurstAt(o, WardenPaper, t, hit, 0, cy, 256, seed);
            Quake(o, t, hit, 0.4f);
            WardenWave(o, WardenLive, t, hit, 0.36f, 208, 0, cy, false, 1, 0.45f, true);
            Quake(o, t, woven, 0.3f);
            WardenWave(o, WardenPaper, t, woven, 0.5f, R * 1.8f, 0, cy);
            for (int k = 0; k < 3; k++)
            {
                float at = 0.95f + 0.7f * k;
                // A haul: a square closing from the edge of the world, and as it shuts, one going out.
                WardenWave(o, k % 2 == 0 ? WardenLive : WardenLine, t, at - 0.16f, 0.24f, 208, 0, cy, k % 2 == 1, 1, 0.35f, true);
                Quake(o, t, at + 0.06f, 0.3f + 0.12f * k);
                Blaze(o, WardenPaper, t, at + 0.06f, 0.14f + 0.05f * k, 2);
                WardenWave(o, WardenPaper, t, at + 0.08f, 0.5f, R * (1.5f + 0.25f * k), 0, cy, k % 2 == 0);
                Flare(o, WardenPaper, t, at + 0.06f, 0.34f, 176 + 48 * k, 0, 24, seed + k, 0.9f, true);
                for (int side = -1; side <= 1; side += 2)
                    WardenSlap(o, t, at + 0.08f + (side > 0 ? 0.06f : 0), cut + 0.03f * k, 48, side * (k == 0 ? 132 : k == 1 ? 96 : 44), k == 0 ? -40 : k == 1 ? -92 : -118, seed + 2 * k + side + 1, 1, 120, 0.5f, false);
            }
            Drift(o, WardenPaper, SkillFxArt.Motes, t, 0.7f, still, 288, 50, 0, 10);

            // Cut.
            Blaze(o, WardenPaper, t, cut, 0.38f, 2);
            Quake(o, t, cut, 0.8f, 0.14f);
            Quake(o, t, cut + 0.16f, 0.4f);
            Tide(o, WardenLive, t, cut, 0.7f, 0.42f);
            WardenWave(o, WardenPaper, t, cut, 0.7f, 224, 0, cy, true);
            WardenWave(o, WardenLive, t, cut + 0.1f, 0.75f, 224, 0, cy);
            WardenWave(o, WardenLine, t, cut + 0.22f, 0.8f, 208, 0, cy, true);
            WardenWave(o, WardenPaper, t, cut + 0.42f, 0.8f, 192, 0, cy, false, 0.8f);
            Flare(o, WardenPaper, t, cut, 0.5f, 416, 0, 10, seed + 4, 1, true);
            Spray(o, WardenPaper, SkillFxArt.Shards, t, cut + 0.05f, 0.95f, 416, 0, 14, seed + 1, 1, true);
            Drift(o, WardenPaper, SkillFxArt.Shards, t, cut + 0.35f, life, 352, -46, 0, 14, 1, 0.9f);
            Drift(o, WardenLine, SkillFxArt.Motes, t, cut + 0.5f, life, 352, 36, 0, 6, 0.9f, 1f);
        }
    }
}
