using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer of the necromancer's effects (Docs/PlayerMotion.md 4): the light goes, what is dead gets up as tall
    // as a house behind him, and everything there is is drawn in to him before it is let go. It lies under the layer in
    // SkillFx.New.Necromancer.cs and keeps its times. Shapes are in SkillFxArt.New.Necromancer.cs.
    static partial class SkillFx
    {
        // The dead are seen by the light behind them: a little darker than those who fight before them.
        const uint DeathDim = 0xC2CAD8, KingDim = 0xAEB8CA;

        static void DeathPut(List<FxStamp> o, FxRamp ramp, int kind, int variant, float width, float x, float y, float alpha = 1, int worn = 0, int sunk = 0, bool ground = true, float angle = 0, uint tint = 0)
        {
            if (alpha <= 0.01f) return;
            Put(o, FxShape.OfNecromancer, ramp, SkillFxArt.Wide(width), SkillFxArt.DeathFrame(kind, variant, worn, sunk), x, y, Math.Min(1, alpha), angle, ground);
            if (tint == 0) return;
            FxStamp last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // One of the painted figures (SkillFxArt.New.Necromancer.Figures.cs) at a pose, dimmed as all the dead are, with its eyes
        // alight over it by glow.
        static void DeathFigure(List<FxStamp> o, FxRamp ramp, int kind, int pose, float width, float x, float y, float alpha = 1, float glow = 0, int worn = 0, int sunk = 0, uint tint = DeathDim)
        {
            DeathPut(o, ramp, kind, pose, width, x, y, alpha, worn, sunk, true, 0, tint);
            if (glow <= 0.01f || worn > 0 || sunk > 0) return;
            var (ex, ey) = SkillFxArt.DeathEyesAt(kind, SkillFxArt.Wide(width));
            DeathPut(o, ramp, kind, SkillFxArt.DeathEyes, width, x + ex, y + ey, alpha * glow);
        }

        // A piece standing with its foot at y.
        static void DeathStand(List<FxStamp> o, FxRamp ramp, int kind, int variant, float width, float x, float foot, float alpha = 1, int worn = 0, int sunk = 0, bool ground = true)
        {
            int wide = SkillFxArt.Wide(width), tall = Math.Max(2, 2 * (SkillFxArt.DeathHeight(kind, wide) * (8 - sunk) / 16));
            DeathPut(o, ramp, kind, variant, wide, x, foot + tall / 2f, alpha, worn, sunk, ground, 0, DeathDim);
        }

        // It claws its way up out of the floor, stands, and from until on comes apart upward, or goes back down.
        static void DeathRise(List<FxStamp> o, FxRamp ramp, int kind, int variant, float width, float t, float at, float until, float x, float foot, int seed, float up = 0.14f, bool sinks = false, float alpha = 1)
        {
            float last = until + (sinks ? 0.2f : 0.45f);
            if (!In(t, at, last)) return;
            float u = U(t, at, at + up), v = U(t, until, last), left = 1 - u;
            int sunk = u < 1 ? (int)(7.9f * left * left) : sinks ? (int)(7.9f * v) : 0;
            DeathStand(o, ramp, kind, variant, width, x, foot + (sinks ? 0 : 7 * v), alpha * (sinks ? 1 : 1 - 0.55f * v), sinks || v <= 0 ? 0 : 1 + (int)(2.9f * v), sunk);
            if (In(t, at, at + 0.45f))
            {
                float w = U(t, at, at + 0.45f);
                Bank(o, width >= 128 ? FxRamp.Shade : FxRamp.Dust, width * (0.7f + 0.4f * Out(w)), x, foot + 1 + 4 * w, seed, (int)(w * 4), 0.7f * (1 - 0.7f * w), true);
            }
        }

        // The souls of a place in a ring, drawn in to its middle (or, let go, out of it), going round as they come.
        static void DeathWave(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x, float y, int seed, bool inward = true, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, r = inward ? R * (1 - 0.86f * u * u) : R * (0.16f + 0.84f * Out(u)), left = inward ? 1 - 0.35f * U(u, 0.85f, 1) : 1 - U(u, 0.45f, 1);
            DeathPut(o, ramp, SkillFxArt.DeathSouls, seed & 3, 2 * r, x, y, alpha * U(u, -0.1f, 0.12f) * left, inward ? 0 : (int)(u * 3.6f), 0, ground, ((seed & 1) == 0 ? 1 : -1) * 70 * (inward ? u * u : u));
        }

        // The floor breaks open under a grave, and closes.
        static void DeathCrack(List<FxStamp> o, FxRamp ramp, float t, float from, float until, float size, float x, float y, int seed, float alpha = 1)
        {
            if (!In(t, from, until)) return;
            float land = U(t, from, from + 0.07f), v = U(t, from + 0.12f, until);
            DeathPut(o, ramp, SkillFxArt.DeathGrave, seed & 3, size * (0.55f + 0.45f * land), x, y, alpha * (1 - 0.8f * v * v), (int)(v * 3.9f));
        }

        // The track of the scythe, its edge along turn.
        static void DeathTrackAt(List<FxStamp> o, FxRamp ramp, float R, float x, float y, float turn, float alpha, int worn = 0, bool clockwise = false) =>
            DeathPut(o, ramp, SkillFxArt.DeathTrack, clockwise ? 1 : 0, 2 * R, x, y, alpha, worn, 0, true, turn);

        // The scythe with its heel at (x, y) and its head R away along turn, the blade before it.
        static void DeathScytheAt(List<FxStamp> o, FxRamp ramp, float R, float x, float y, float turn, float alpha, int worn = 0, bool ground = false)
        {
            float size = SkillFxArt.Wide(R * 1.24f), out_ = R - 0.34f * size, off = 0.14f * size;
            DeathPut(o, ramp, SkillFxArt.DeathScythe, 1, size, x + Cos(turn) * out_ - Sin(turn) * off, y + Sin(turn) * out_ + Cos(turn) * off, alpha, worn, 0, ground, turn);
        }

        static void NecromancerGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "soul_bolt":
                {
                    // A hand of bone opens behind him and closes on the soul as it is thrown.
                    float hx = dx * 11, hy = 8 + dy * 10, gone = 1 - U(t, 0.3f, 0.6f);
                    Aura(o, FxRamp.Soul, 112, 0, 6, 0.95f * U(t, 0, 0.05f) * gone, true);
                    DeathRise(o, FxRamp.Soul, SkillFxArt.DeathHand, (t < 0.06f ? 0 : 1) + (dx < 0 ? 4 : 0), 56, t, 0, 0.26f, -dx * 10, -10, seed, 0.05f);
                    DeathWave(o, FxRamp.Soul, t, 0.05f, 0.4f, 44, hx, hy, seed, false);
                    Flare(o, FxRamp.Soul, t, 0.05f, 0.22f, 72, hx, hy, seed);
                    Drift(o, FxRamp.Soul, SkillFxArt.Motes, t, 0.1f, 0.6f, 88, 20, 0, 8);
                    break;
                }
                case "soul_drink":
                {
                    // A skull over his shoulders with its mouth open: it is that which drinks.
                    const float shut = 0.62f;
                    float gulp = Math.Max(Math.Max(1 - Math.Abs(t - 0.24f) / 0.06f, 1 - Math.Abs(t - 0.36f) / 0.06f), 1 - Math.Abs(t - 0.48f) / 0.06f);
                    Aura(o, FxRamp.Soul, 120 + 8 * (int)Math.Max(0, gulp * 1.9f), 0, 14, 0.9f * U(t, 0, 0.06f) * (1 - U(t, 0.66f, 0.92f)), true);
                    float up = Out(U(t, 0, 0.09f)), agape = t < shut ? U(t, 0.02f, 0.12f) * (0.5f + 0.5f * Math.Max(0, gulp)) : 0.5f * (1 - U(t, shut, shut + 0.05f));
                    if (t < 0.92f) DeathFigure(o, FxRamp.Soul, SkillFxArt.PaintSkull, SkillFxArt.SkullPose(agape), 72, 0, 12 + 8 * up, U(t, -0.02f, 0.03f) * (1 - 0.5f * U(t, 0.7f, 0.92f)), 0.4f + 0.6f * Math.Max(0, gulp), t < 0.7f ? 0 : 1 + (int)(U(t, 0.7f, 0.92f) * 2.9f));
                    for (int k = 0; k < 3; k++) DeathWave(o, k == 1 ? FxRamp.Violet : FxRamp.Soul, t, 0.02f + 0.12f * k, 0.24f, 66, 0, 14, seed + k);
                    Flare(o, FxRamp.Soul, t, shut, 0.24f, 136, 0, 15, seed);
                    Flare(o, FxRamp.Soul, t, shut + 0.02f, 0.2f, 88, 0, 15, seed + 1);
                    Surge(o, FxRamp.Soul, t, shut, 0.28f, 48, 0, 0, true, 0.8f);
                    break;
                }
                case "raise_skeleton":
                {
                    // The grave breaks, a hand as tall as he is comes out, and with it the light.
                    float gx = dx * 8 - dy * 4, gy = -3 + (dy * 8 + dx * 4) * 0.8f;
                    Aura(o, FxRamp.Soul, 120, gx, gy + 6, 0.95f * U(t, 0.03f, 0.1f) * (1 - U(t, 0.55f, 0.85f)), true);
                    DeathCrack(o, FxRamp.Soul, t, 0.05f, 0.85f, 96, gx, gy, seed);
                    DeathWave(o, FxRamp.Soul, t, 0.03f, 0.22f, 60, gx, gy, seed);
                    Column(o, FxRamp.Soul, t, 0.22f, 0.62f, gx, gy, 32, 72, 0.75f, true);
                    DeathRise(o, FxRamp.Soul, SkillFxArt.DeathHand, t < 0.41f ? 0 : 1, 56, t, 0.2f, 0.52f, gx, gy - 4, seed, 0.18f);
                    Surge(o, FxRamp.Soul, t, 0.41f, 0.34f, 56, gx, gy);
                    Flare(o, FxRamp.Soul, t, 0.24f, 0.2f, 72, gx, gy + 6, seed);
                    Drift(o, FxRamp.Soul, SkillFxArt.Motes, t, 0.3f, 0.85f, 88, 34, gx, gy + 8);
                    break;
                }
                case "bone_prison":
                {
                    // Where his staff goes in the floor opens, and ribs taller than he is run from it both ways.
                    float px = dx * 7, py = -3 + dy * 6;
                    Aura(o, FxRamp.Soul, 120, px, py + 8, 0.9f * U(t, 0.03f, 0.08f) * (1 - U(t, 0.4f, 0.7f)), true);
                    DeathCrack(o, FxRamp.Soul, t, 0.065f, 0.7f, 112, px, py, seed);
                    for (int i = 0; i < 4; i++)
                    {
                        float side = i % 2 == 0 ? -1 : 1, far = 16 + 15 * (i / 2), x = px + dx * 8 - dy * far * side * 0.7f + side * far * 0.5f, y = py + dy * 8 + dx * far * side * 0.35f - 4;
                        DeathRise(o, FxRamp.Soul, SkillFxArt.DeathRib, side < 0 ? 0 : 1, 32 - 6 * (i / 2), t, 0.065f + 0.05f * (i / 2), 0.36f, x, y, seed + i, 0.09f, true);
                    }
                    Flare(o, FxRamp.Soul, t, 0.065f, 0.22f, 80, px, py + 3, seed);
                    Surge(o, FxRamp.Soul, t, 0.08f, 0.36f, 56, px, py);
                    break;
                }
                case "curse":
                {
                    const float flies = 0.44f;
                    float up = Out(U(t, 0, 0.13f)), worn = U(t, 0.5f, 0.76f);
                    Night(o, FxRamp.Violet, t, 0, 0.1f, flies, 0.14f, 0.6f);
                    Aura(o, FxRamp.Violet, 208, 0, 24, U(t, 0.02f, 0.12f) * (1 - U(t, flies, 0.62f)), true);
                    if (t < 0.76f) DeathFigure(o, FxRamp.Violet, SkillFxArt.PaintSkull, SkillFxArt.SkullPose(0.25f * U(t, 0.12f, 0.2f) + 0.75f * U(t, flies - 0.07f, flies)), t < flies - 0.05f ? 88 : 96, 0, 2 + 10 * up, U(t, -0.02f, 0.04f) * (1 - 0.5f * worn), U(t, 0.1f, 0.3f), worn <= 0 ? 0 : 1 + (int)(2.9f * worn));
                    for (int k = 0; k < 2; k++) DeathWave(o, FxRamp.Violet, t, 0.05f + 0.15f * k, 0.28f, 84, 0, 8, seed + k);
                    Tide(o, FxRamp.Violet, t, flies, 0.3f, 0.55f, 2);
                    Surge(o, FxRamp.Violet, t, flies, 0.32f, 104, 0, 0);
                    Flare(o, FxRamp.Violet, t, flies, 0.24f, 144, dx * 25, 11 + dy * 22, seed);
                    Drift(o, FxRamp.Violet, SkillFxArt.Motes, t, 0.1f, 0.76f, 160, 26, 0, 10);
                    break;
                }
                case "corpse_explosion":
                {
                    // The command: a fist of bone closes behind him on what is about to burst.
                    // Both are gone by the time it bursts: they would lie over it.
                    Night(o, FxRamp.Leaf, t, 0, 0.05f, 0.09f, 0.07f, 0.5f);
                    Aura(o, FxRamp.Leaf, 176, 0, 14, 0.9f * U(t, 0, 0.05f) * (1 - U(t, 0.09f, 0.2f)), true);
                    DeathRise(o, FxRamp.Leaf, SkillFxArt.DeathHand, (t < 0.07f ? 1 : 2) + (dx < 0 ? 4 : 0), 56, t, 0, 0.2f, -dx * 10, -10, seed, 0.05f);
                    DeathWave(o, FxRamp.Leaf, t, 0, 0.12f, 72, 0, 4, seed);
                    Surge(o, FxRamp.Leaf, t, 0.07f, 0.36f, 88, 0, 0);
                    Flare(o, FxRamp.Leaf, t, 0.07f, 0.22f, 104, 0, 14, seed, 1, true);
                    break;
                }
                case "bone_armor":
                {
                    // Ribs as tall as trees come up all round him and shut over his head.
                    const float shut = 0.29f, fist = 0.34f;
                    Night(o, FxRamp.Soul, t, 0, 0.1f, 0.5f, 0.35f, 0.56f);
                    Aura(o, FxRamp.Soul, 208, 0, 14, 0.95f * U(t, 0.02f, 0.12f) * (1 - U(t, 0.6f, 1)), true);
                    DeathCrack(o, FxRamp.Soul, t, 0.02f, 1, 176, 0, -4, seed);
                    for (int i = 0; i < 6; i++)
                    {
                        // Open as they come, then in, together.
                        float side = i % 2 == 0 ? -1 : 1, row = i / 2, open = 1 - 0.36f * Out(U(t, 0.2f, shut));
                        DeathRise(o, FxRamp.Soul, SkillFxArt.DeathRib, side < 0 ? 0 : 1, 58 - 7 * row, t, 0.03f + 0.04f * row, 0.62f, side * (34 + 27 * row) * open, 6 - 13 * row, seed + i, 0.12f);
                    }
                    for (int k = 0; k < 2; k++) DeathWave(o, FxRamp.Soul, t, 0.02f + 0.1f * k, 0.22f, 96, 0, 0, seed + k);
                    Quake(o, t, fist, 0.25f, 0.12f);
                    Tide(o, FxRamp.Soul, t, fist, 0.35f, 0.4f);
                    Flare(o, FxRamp.Soul, t, shut, 0.28f, 144, 0, 10, seed, 1, true);
                    Surge(o, FxRamp.Soul, t, fist, 0.45f, 120, 0, -3);
                    Roller(o, FxRamp.Dust, 8, t, fist, 0.6f, 20, 88, 40, seed, 0, -4, 0.75f);
                    Drift(o, FxRamp.Soul, SkillFxArt.Motes, t, 0.3f, 1, 176, 36, 0, 10);
                    break;
                }
                case "life_drain":
                {
                    const float there = 0.11f, home = 0.655f, End = 1.26f;
                    float far = c.Length > 0 ? c.Length : 128, tx = dx * far, ty = dy * far;
                    float up = Out(U(t, 0, 0.12f)), worn = U(t, 0.82f, End), pull = Frac((t - 0.155f) / 0.14f);
                    // It swallows with each pull, and shuts on the last.
                    float agape = t < 0.155f ? U(t, 0.04f, 0.14f) : t < home - 0.03f ? 0.55f + 0.45f * Math.Abs(2 * pull - 1) : 1 - U(t, home - 0.03f, home + 0.03f);
                    Night(o, FxRamp.Soul, t, 0, 0.08f, 0.78f, 0.45f, 0.7f);
                    Aura(o, FxRamp.Soul, 256, 0, 20, up * (1 - U(t, 0.8f, End)), true);
                    Aura(o, FxRamp.Violet, 144, tx, ty + 6, U(t, there, there + 0.05f) * (1 - U(t, 0.5f, 0.75f)), true);
                    // The skull that drinks, over him; hands that hold what it drinks from.
                    if (t < End) DeathFigure(o, FxRamp.Soul, SkillFxArt.PaintSkull, SkillFxArt.SkullPose(agape), t >= home && t < home + 0.08f ? 96 : 88, 0, 1 + 10 * up, U(t, -0.02f, 0.04f) * (1 - 0.5f * worn), 0.4f + 0.6f * U(t, there, there + 0.1f), worn <= 0 ? 0 : 1 + (int)(2.9f * worn));
                    DeathCrack(o, FxRamp.Violet, t, there, 0.9f, 128, tx, ty - 4, seed);
                    for (int side = -1; side <= 1; side += 2) DeathRise(o, FxRamp.Violet, SkillFxArt.DeathHand, 1 + (side < 0 ? 4 : 0), 64, t, there - 0.02f, 0.5f, tx + side * 25, ty - 16, seed + side, 0.09f, true);
                    for (int k = 0; k < 3; k++)
                    {
                        // Each pull comes off it and in to him.
                        float at = 0.155f + 0.14f * k, u = U(t, at, at + 0.22f), w = u * u;
                        Tide(o, FxRamp.Soul, t, at, 0.14f, 0.3f);
                        if (In(t, at, at + 0.22f)) DeathPut(o, k == 1 ? FxRamp.Violet : FxRamp.Soul, SkillFxArt.DeathSouls, k, 104 - 44 * w, tx * (1 - w), ty * (1 - w) + 14 * w, 1, 0, 0, true, 90 * u);
                        DeathWave(o, FxRamp.Soul, t, at, 0.24f, 112, 0, 14, seed + k);
                    }
                    Quake(o, t, home, 0.25f, 0.14f);
                    Tide(o, FxRamp.Soul, t, home, 0.45f, 0.5f);
                    Flare(o, FxRamp.Soul, t, home, 0.3f, 176, 0, 15, seed, 1, true);
                    Surge(o, FxRamp.Soul, t, home, 0.5f, 132, 0, 0);
                    DeathWave(o, FxRamp.Soul, t, home + 0.02f, 0.5f, 104, 0, 4, seed, false);
                    Drift(o, FxRamp.Soul, SkillFxArt.Motes, t, 0.4f, End, 256, 40, 0, 12);
                    break;
                }
                case "skeleton_mage":
                {
                    // What answers is the reaper, as wide as the field: it is its scythe that opens the grave.
                    const float knock = 0.05f, lift = 0.15f, crown = 0.42f, wake = 0.6f, land = 0.8f, End = 1.52f;
                    float gx = -17, gy = 10, up = Out(U(t, 0.02f, 0.18f)), worn = U(t, 1.02f, End);
                    // The scythe goes up as he lifts, hangs there trembling, and is cut down on the grave as it gives.
                    float swing = t < land - 0.05f ? -0.8f * Out(U(t, lift, crown)) + (t > wake ? 0.07f * (float)Math.Sin(t * 90) : 0) : -0.8f + 1.8f * U(t, land - 0.05f, land + 0.02f) - 0.5f * U(t, land + 0.12f, 1.1f);
                    Night(o, FxRamp.Violet, t, 0, 0.12f, 0.98f, 0.5f, 0.7f);
                    Aura(o, FxRamp.Violet, 288, 0, 26, U(t, 0.05f, 0.25f) * (1 - U(t, 1, End)), true);
                    if (In(t, 0.02f, End)) DeathFigure(o, FxRamp.Violet, SkillFxArt.PaintReaper, SkillFxArt.ReaperPose(swing), 168, 0, 13 - 20 * (1 - up) - 9 * Math.Max(0, -swing) + 8 * worn, U(t, 0, 0.07f) * (1 - 0.55f * worn), 0.35f + 0.65f * U(t, crown - 0.04f, crown), worn <= 0 ? 0 : 1 + (int)(2.9f * worn));
                    DeathCrack(o, FxRamp.Violet, t, knock, 1.3f, 192, gx, gy - 8, seed);
                    Surge(o, FxRamp.Violet, t, knock, 0.35f, 72, gx, gy - 6);
                    for (int k = 0; k < 3; k++) DeathWave(o, k == 1 ? FxRamp.Soul : FxRamp.Violet, t, lift + 0.12f * k, 0.26f, 118, gx, gy, seed + k);
                    Tide(o, FxRamp.Violet, t, crown, 0.3f, 0.35f);
                    Flare(o, FxRamp.Violet, t, crown, 0.24f, 112, gx, gy + 12, seed, 1, true);
                    Column(o, FxRamp.Violet, t, wake - 0.04f, 0.98f, gx, gy - 6, 80, 152, 0.9f, true);
                    Tide(o, FxRamp.Violet, t, wake, 0.4f, 0.65f, 2);
                    Flare(o, FxRamp.Violet, t, wake, 0.32f, 240, gx, gy + 10, seed + 1, 1, true);
                    Quake(o, t, land, 0.25f, 0.14f);
                    for (int i = 0; i < 2; i++) Surge(o, i == 0 ? FxRamp.Violet : FxRamp.Soul, t, land + 0.08f * i, 0.55f, 150 - 34 * i, gx, gy - 6);
                    Roller(o, FxRamp.Violet, 8, t, land, 0.66f, 24, 130, 64, seed, gx, gy - 8, 0.6f);
                    Flare(o, FxRamp.Violet, t, land, 0.3f, 176, gx, gy, seed + 2, 1, true);
                    Drift(o, FxRamp.Violet, SkillFxArt.Motes, t, 0.5f, End, 288, 46, 0, 14);
                    break;
                }
                case "plague":
                {
                    // The sickness has a face: it breathes out over all of the floor, and the sick reach up out of it.
                    const float swept = 0.33f, End = 1.6f;
                    float r = R > 0 ? R : 96, up = Out(U(t, 0, 0.16f)), worn = U(t, 1.05f, End), blow = Pulse(t, swept, 0.12f);
                    float agape = t < 0.7f ? U(t, swept - 0.09f, swept) * (1 - 0.75f * U(t, 0.52f, 0.7f)) : 0.25f + 0.75f * U(t, 0.79f, 0.85f);
                    Night(o, FxRamp.Leaf, t, 0, 0.12f, 1.05f, 0.5f, 0.66f);
                    Aura(o, FxRamp.Leaf, 288, 0, 22, U(t, 0.03f, 0.2f) * (1 - U(t, 1, End)), true);
                    if (t < End) DeathFigure(o, FxRamp.Leaf, SkillFxArt.PaintSkull, SkillFxArt.SkullPose(agape), blow > 0.3f ? 104 : 96, 0, -3 + 12 * up, U(t, -0.02f, 0.05f) * (1 - 0.55f * worn), 0.4f + 0.6f * U(t, swept - 0.1f, swept), worn <= 0 ? 0 : 1 + (int)(2.9f * worn));
                    for (int k = 0; k < 2; k++) DeathWave(o, FxRamp.Leaf, t, 0.02f + 0.12f * k, 0.24f, 110, 0, 6, seed + k);
                    Tide(o, FxRamp.Leaf, t, swept, 0.5f, 0.55f, 2);
                    Quake(o, t, swept, 0.25f, 0.14f);
                    // It breathes a second time.
                    Tide(o, FxRamp.Leaf, t, 0.85f, 0.4f, 0.4f);
                    Surge(o, FxRamp.Leaf, t, 0.85f, 0.5f, 1.3f * r, 0, 0, true, 0.8f);
                    Flare(o, FxRamp.Leaf, t, swept, 0.34f, 256, 0, 6, seed, 1, true);
                    // It bursts out of the ground on both sides of the face.
                    for (int i = 0; i < 4; i++) Column(o, FxRamp.Leaf, t, swept + 0.04f * i, 0.86f + 0.04f * i, (i % 2 == 0 ? -1 : 1) * (62 + 36 * (i / 2)), -4 - 18 * (i / 2), 36, 136, 0.85f, true);
                    for (int i = 0; i < 2; i++) Surge(o, FxRamp.Leaf, t, swept + 0.1f * i, 0.6f, 1.4f * r - 26 * i, 0, 0);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = 24 + i * 60, x = Cos(a) * r * 0.86f, y = Sin(a) * r * 0.6f - 12;
                        DeathRise(o, FxRamp.Leaf, SkillFxArt.DeathHand, (i % 2 == 0 ? 0 : 1) + (x < 0 ? 4 : 0), 44, t, swept + 0.05f + 0.035f * i, 1 + 0.05f * i, x, y, seed + i, 0.14f, true);
                    }
                    Roller(o, FxRamp.Leaf, 10, t, swept, 1.1f, 20, 1.35f * r, 72, seed, 0, -2, 0.72f);
                    Drift(o, FxRamp.Leaf, SkillFxArt.Motes, t, 0.4f, End, 288, 44, 0, 10);
                    break;
                }
                case "army_of_dead": NecromancerArmyGrand(c, t, o); break;
                case "soul_harvest": NecromancerHarvestGrand(c, t, o); break;
            }
        }

        // 1 at a moment, gone a little after it.
        static float Pulse(float t, float at, float life) => In(t, at, at + life) ? 1 - (t - at) / life : 0;

        // The king of the dead gets up. The light sinks into the ground and it breaks; out of it at once
        // stands the crowned one, and as he hauls it hauls: up come its ranks on both sides, spears high. Everything holds its
        // breath. Then it all comes down at once, and the ranks stand burning until they go, one after another, as dust.
        static void NecromancerArmyGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float grip = 0.06f, give = 0.40f, high = 0.76f, down = 1.10f, slam = 1.17f, rot = 2.1f, End = 3.3f;
            int seed = c.Seed;
            float hush = U(t, high + 0.22f, down - 0.02f) * (1 - U(t, slam, slam + 0.02f));
            Night(o, FxRamp.Soul, t, 0, 0.12f, 2.5f, 0.7f, 0.76f);
            Tide(o, FxRamp.Soul, t, grip, 0.3f, 0.35f);
            Tide(o, FxRamp.Soul, t, give, 0.4f, 0.45f);
            Tide(o, FxRamp.Violet, t, slam, 0.8f, 0.7f);
            Tide(o, FxRamp.Soul, t, rot, 0.5f, 0.35f);
            Aura(o, FxRamp.Soul, 304, 0, 24, U(t, give - 0.1f, high) * (1 - 0.6f * hush) * (1 - U(t, 2, 3)), true);

            // The breath in, and the floor going.
            for (int k = 0; k < 3; k++) DeathWave(o, k == 1 ? FxRamp.Violet : FxRamp.Soul, t, 0.02f + 0.12f * k, 0.3f, 150, 0, 0, seed + k);
            DeathCrack(o, FxRamp.Soul, t, grip, slam, 256, 0, -4, seed);
            Quake(o, t, grip, 0.25f, 0.1f);

            // Behind them all, what the blow throws up: they stand black before it.
            Flare(o, FxRamp.Soul, t, slam, 0.5f, 320, 0, 6, seed, 1, true);
            Roller(o, FxRamp.Soul, 8, t, slam + 0.02f, 1f, 30, 180, 80, seed, 0, -4, 0.7f);
            for (int i = 0; i < 5; i++) Column(o, i % 2 == 0 ? FxRamp.Soul : FxRamp.Violet, t, slam + 0.05f * i, slam + 0.45f + 0.05f * i, (i - 2) * 62, 12 - 14 * Math.Abs(i - 2), 40, 160, 0.8f, true);
            DeathCrack(o, FxRamp.Soul, t, slam, 2.4f, 288, 0, -4, seed + 1, 0.8f);

            // The ranks: far ones first, up as he hauls, burning after the blow.
            float spears = U(t, high - 0.06f, high + 0.1f) * (1 - U(t, down, slam)) + U(t, slam + 0.12f, slam + 0.3f);
            for (int i = 0; i < 6; i++)
            {
                int row = i / 2;
                float side = i % 2 == 0 ? -1 : 1, at = give + 0.05f * i, x = side * (94 - 6 * row), foot = 24 - 36 * row, gone = 1.75f + 0.13f * ((5 * i + seed % 6) % 6);
                float jolt = In(t, slam, slam + 0.1f) ? 3 : t > high && t < down ? (float)Math.Sin(t * 60 + i) : 0;
                DeathRise(o, i % 4 == 1 ? FxRamp.Violet : FxRamp.Soul, SkillFxArt.PaintRank, SkillFxArt.RankPose((int)(t * (t < slam ? 10 : 5)) + i, spears), 128, t, at, gone, x, foot + jolt, seed + i, 0.24f);
            }

            // It: there at once with its arms spread, then down into the earth with them, up in one haul, and over in one blow.
            float up = Out(U(t, grip, 0.24f)), fall = U(t, down, slam), worn = U(t, rot, 2.95f);
            float lift = t < give ? -0.55f * U(t, give - 0.14f, give - 0.02f) : t < down ? -0.55f + 1.55f * Out(U(t, give, high - 0.06f)) + (t > high ? 0.08f * ((float)Math.Sin(t * 70) - 1) : 0) : t < 1.6f ? 1 - 2 * fall * fall : -1 + 0.8f * U(t, 1.6f, rot);
            if (In(t, 0.03f, 2.95f))
                DeathFigure(o, In(t, slam, slam + 0.26f) ? FxRamp.Plain : FxRamp.Soul, SkillFxArt.PaintKing, SkillFxArt.KingPose(lift), 208, 0, 13 - 22 * (1 - up) + 4 * U(t, give, high) * (1 - fall) - 6 * fall * (1 - U(t, slam + 0.1f, 1.6f)) + 6 * worn * worn, U(t, 0, 0.09f) * (1 - 0.55f * worn),
                    0.35f + 0.65f * U(t, high - 0.1f, high), worn <= 0 ? 0 : 1 + (int)(2.9f * worn), 0, In(t, slam, slam + 0.26f) ? 0 : KingDim);

            // Where its hands go into the earth, and where they come down.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 66;
                DeathCrack(o, FxRamp.Soul, t, give, 1.6f, 112, x, -36, seed + side + 1);
                Column(o, FxRamp.Soul, t, give, high + 0.1f, x, -34, 56, 128, 0.7f, true);
                Column(o, FxRamp.Soul, t, slam, slam + 0.45f, side * 100, -28, 80, 168, 1, true);
                Flare(o, FxRamp.Soul, t, slam, 0.4f, 160, side * 100, -20, seed + side, 1, true);
                DeathCrack(o, FxRamp.Soul, t, slam, 2.1f, 128, side * 92, -22, seed + side + 2);
            }
            for (int k = 0; k < 2; k++) DeathWave(o, FxRamp.Soul, t, give + 0.04f + 0.16f * k, 0.3f, 130, 0, 8, seed + 3 + k);
            Quake(o, t, give, 0.35f, high - give);

            // The blow.
            Blaze(o, FxRamp.Soul, t, slam, 0.38f);
            Quake(o, t, slam, 0.8f, 0.34f);
            for (int i = 0; i < 2; i++) Surge(o, i == 1 ? FxRamp.Violet : FxRamp.Soul, t, slam + 0.12f * i, 0.62f, 184 - 56 * i, 0, 0);
            DeathWave(o, FxRamp.Soul, t, slam + 0.02f, 0.9f, 140, 0, 0, seed, false);
            DeathWave(o, FxRamp.Soul, t, rot, 0.8f, 130, 0, 10, seed + 2, false, 0.9f);
            Surge(o, FxRamp.Soul, t, rot, 0.5f, 130, 0, 0, true, 0.7f);
            DeathWave(o, FxRamp.Violet, t, slam + 0.16f, 0.9f, 96, 0, 0, seed + 1, false);
            Spray(o, FxRamp.Dust, SkillFxArt.Shards, t, slam, 0.6f, 256, 0, 4, seed);
            Drift(o, FxRamp.Soul, SkillFxArt.Motes, t, high, End, 256, 60, 0, 10, 1, 0.8f);
            Drift(o, FxRamp.Violet, SkillFxArt.Motes, t, slam + 0.4f, End, 208, 40, 0, 0, 0.9f);
        }

        // The reaper stands behind him from the first, and does as he does: with each turn of his its scythe goes to the other
        // side and what it has reaped runs in to his hands. At the sixth all of it holds still, the scythe up. Then one
        // last cut across the whole field, everything reaped goes up, and it goes after them.
        static void NecromancerHarvestGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Turn = 0.5f, Hush = 2.84f, Last = 3.02f, Rot = 3.4f, End = 4;
            float ax = c.AwayX, ay = c.AwayY, R = c.Radius > 0 ? c.Radius : 96, face = c.Dir * Deg;
            int seed = c.Seed, turns = Math.Min(5, (int)(t / Turn));
            float angle = face + (t < 0.1f ? -50 + 95 * U(t, 0, 0.1f) * U(t, 0, 0.1f) : 45 + 720 * (Math.Min(t, Last) - 0.1f)), beat = Frac(t / Turn), grown = 1 + 0.04f * turns, hush = U(t, Hush, Hush + 0.06f) * (1 - U(t, Last, Last + 0.02f));
            Night(o, FxRamp.Soul, t, 0, 0.1f, 3.35f, 0.6f, 0.66f + 0.1f * U(t, 1, 3));
            Tide(o, FxRamp.Soul, t, Last, 0.85f, 0.75f);
            Aura(o, FxRamp.Soul, 288, ax, ay + 28, U(t, 0.04f, 0.3f) * (1 - 0.55f * hush) * (1 - U(t, Rot, End)), true);

            // Behind it, what the last cut lets go.
            Flare(o, FxRamp.Soul, t, Last, 0.5f, 352, ax, ay + 20, seed, 1, true);
            Roller(o, FxRamp.Soul, 10, t, Last + 0.03f, 0.9f, 30, 180, 88, seed, ax, ay - 4, 0.7f);
            for (int i = 0; i < 5; i++) Column(o, i % 2 == 0 ? FxRamp.Soul : FxRamp.Violet, t, Last + 0.04f * i, Last + 0.42f + 0.04f * i, ax + (i - 2) * 58, ay + 8 - 12 * Math.Abs(i - 2), 40, 160, 0.8f, true);
            DeathCrack(o, FxRamp.Soul, t, Last, 3.6f, 288, ax, ay - 4, seed + 1, 0.7f);

            // It.
            if (In(t, 0.02f, End))
            {
                // With every turn of his the scythe goes to the other end in one stroke; the last of them leaves it raised.
                float up = Out(U(t, 0.02f, 0.2f)), worn = U(t, Rot, End), stroke = t >= 5.8f * Turn ? 1 : U(beat, turns == 0 ? 0.12f : 0, 0.4f), side = turns % 2 == 0 ? 1 : -1;
                float swing = t >= Last ? -1 + 2 * U(t, Last, Last + 0.08f) - 0.4f * U(t, Last + 0.3f, Rot) : side * (2 * stroke * stroke * (3 - 2 * stroke) - 1) + (t > Hush ? 0.08f * (1 + (float)Math.Sin(t * 80)) : 0);
                float sway = In(t, 0.3f, Hush) ? -side * 6 * (float)Math.Sin(Math.PI * beat) : 0;
                bool burning = Pulse(t, Last, 0.24f) > 0;
                DeathFigure(o, burning ? FxRamp.Plain : turns >= 3 && t < Hush && turns % 2 == 1 ? FxRamp.Violet : FxRamp.Soul, SkillFxArt.PaintReaper, SkillFxArt.ReaperPose(swing), turns < 3 ? 192 : 208, ax + sway, ay + 22 - 24 * (1 - up) - 10 * Math.Max(0, -swing) + 10 * worn, U(t, 0, 0.07f) * (1 - 0.55f * worn),
                    0.4f + 0.12f * turns, worn <= 0 ? 0 : 1 + (int)(2.9f * worn));
            }

            // Every turn: the floor lit, the reaped drawn in, a shudder.
            DeathCrack(o, FxRamp.Soul, t, 0.02f, 0.7f, 224, ax, ay - 4, seed, 0.75f);
            for (int k = 0; k < 6; k++)
            {
                float at = Turn * k;
                if (!In(t, at, at + 0.5f)) continue;
                Tide(o, k % 2 == 0 ? FxRamp.Soul : FxRamp.Violet, t, at + 0.06f, 0.3f, 0.26f + 0.04f * k);
                Quake(o, t, at + 0.06f, 0.14f + 0.03f * k, 0.08f);
                DeathWave(o, k % 2 == 0 ? FxRamp.Soul : FxRamp.Violet, t, at, 0.46f, R * 1.4f * grown, ax, ay + 6, seed + k);
                if (k >= 2) DeathWave(o, FxRamp.Soul, t, at + 0.14f, 0.34f, R * 1.05f, ax, ay + 14, seed + k + 1);
                Surge(o, k % 2 == 0 ? FxRamp.Soul : FxRamp.Violet, t, at + 0.04f, 0.4f, R * 1.35f * grown, ax, ay, true, 0.7f, 0.5f);
            }

            // The scythe itself, and the wind of it, wider with every turn; from the fourth on others come round after it.
            if (t < Last)
            {
                float seen = U(t, 0, 0.04f), wide = R * 1.06f * grown;
                DeathTrackAt(o, FxRamp.Soul, wide, ax, ay + 4, angle + 26, 0.95f * seen * (1 - 0.7f * hush));
                DeathTrackAt(o, FxRamp.Violet, wide * 0.7f, ax, ay + 4, angle + 6, 0.8f * seen * (1 - 0.7f * hush), 1);
                for (int k = turns >= 4 ? 2 : turns >= 3 ? 1 : 0; k >= 1; k--) DeathScytheAt(o, k == 1 ? FxRamp.Violet : FxRamp.Soul, wide * 0.86f, ax, ay + 4, angle - (turns >= 4 ? 120 : 180) * k, 0.6f * U(t, 3 * Turn, 3 * Turn + 0.2f) * (1 - hush), 1, true);
                DeathScytheAt(o, FxRamp.Soul, wide, ax, ay + 4, angle, seen);
            }

            // The last cut, right across.
            float face2 = face - 70;
            Blaze(o, FxRamp.Soul, t, Last, 0.38f);
            Quake(o, t, Last, 0.8f, 0.34f);
            if (In(t, Last, Last + 0.5f))
            {
                float u = U(t, Last, Last + 0.5f), turn = face2 + 250 * Out(U(u, 0, 0.4f));
                DeathTrackAt(o, FxRamp.Soul, 208 * (0.8f + 0.2f * Out(u)), ax, ay + 2, turn, 1 - U(u, 0.5f, 1), (int)(u * 3.6f));
                DeathTrackAt(o, FxRamp.Violet, 150 * (0.8f + 0.2f * Out(u)), ax, ay + 2, turn - 40, 1 - U(u, 0.4f, 1), (int)(u * 3.6f));
                if (u < 0.7f) DeathScytheAt(o, FxRamp.Soul, 176, ax, ay + 2, turn - 20, 1 - U(u, 0.45f, 0.7f), (int)(u * 4), true);
            }
            for (int i = 0; i < 2; i++) Surge(o, i == 1 ? FxRamp.Violet : FxRamp.Soul, t, Last + 0.02f + 0.13f * i, 0.68f, 184 - 40 * i, ax, ay);
            DeathWave(o, FxRamp.Soul, t, Last + 0.02f, 0.85f, 170, ax, ay + 10, seed, false);
            DeathWave(o, FxRamp.Violet, t, Last + 0.12f, 0.8f, 120, ax, ay + 20, seed + 1, false);
            Spray(o, FxRamp.Soul, SkillFxArt.Outward, t, Last + 0.02f, 0.55f, 256, ax, ay + 10, seed);
            Drift(o, FxRamp.Soul, SkillFxArt.Motes, t, 0.3f, Hush, 256, 40, ax, ay + 12, 0.8f, 0.5f);
            Drift(o, FxRamp.Soul, SkillFxArt.Motes, t, Last + 0.1f, End, 288, 60, ax, ay + 6, 1, 0.8f);
            Drift(o, FxRamp.Violet, SkillFxArt.Motes, t, Last + 0.25f, End, 256, 44, ax, ay + 6, 0.9f, 0.6f);
        }

        // The great layer of the soul that flies.
        static void NecromancerGrandShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "soul_bolt") return;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            Aura(o, FxRamp.Soul, 88, -dx * 6, -Body - dy * 6, 0.95f, true, true);
            for (int i = 3; i >= 1; i--) DeathPut(o, i == 2 ? FxRamp.Violet : FxRamp.Soul, SkillFxArt.PaintSkull, SkillFxArt.SkullPose(1, true), 32 - 4 * i, -dx * 13 * i, -dy * 13 * i, 0.6f - 0.14f * i, i);
            DeathPut(o, FxRamp.Soul, SkillFxArt.PaintSkull, SkillFxArt.SkullPose(0.5f + 0.5f * (float)Math.Sin(t * 32), true), 34, 0, 0, 0.95f, 0, 0, false);
        }

        // The great layer of where it lands. What lands many times at once lays little for each.
        static void NecromancerGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "soul_bolt":
                    Aura(o, FxRamp.Soul, 112, 0, 4, 0.95f * (1 - U(t, 0.12f, 0.5f)), true, true);
                    Flare(o, FxRamp.Soul, t, 0, 0.22f, 80, 0, 8, seed);
                    if (t < 0.5f) DeathPut(o, FxRamp.Soul, SkillFxArt.PaintSkull, SkillFxArt.SkullPose(0.25f + 2.5f * t, true), 48 + 26 * Out(U(t, 0, 0.3f)), 0, 12 + 12 * U(t, 0, 0.5f), 0.95f - 0.6f * U(t, 0.2f, 0.5f), (int)(U(t, 0.06f, 0.5f) * 3.9f));
                    DeathWave(o, FxRamp.Soul, t, 0.02f, 0.4f, 48, 0, 4, seed, false);
                    Surge(o, FxRamp.Soul, t, 0.01f, 0.32f, 48, 0, 0);
                    break;
                case "raise_skeleton":
                    Aura(o, FxRamp.Soul, 88, 0, 4, 0.85f * (1 - U(t, 0.4f, 0.8f)), true, true);
                    DeathCrack(o, FxRamp.Soul, t, 0.02f, 0.9f, 80, 0, -3, seed);
                    Surge(o, FxRamp.Soul, t, 0.18f, 0.34f, 44, 0, -2);
                    break;
                case "bone_prison":
                {
                    // The cage: ribs up on both sides, bent over until they meet.
                    const float turn = 0.13f, falls = 1.12f;
                    Aura(o, FxRamp.Soul, 104, 0, 6, 0.85f * U(t, 0, 0.05f) * (1 - U(t, falls, 1.4f)), true, true);
                    DeathCrack(o, FxRamp.Soul, t, 0, falls + 0.2f, 104, 0, -4, seed);
                    for (int i = 0; i < 4; i++)
                    {
                        float side = i % 2 == 0 ? -1 : 1, in_ = 1 - 0.25f * Out(U(t, 0.06f, turn));
                        DeathRise(o, FxRamp.Soul, SkillFxArt.DeathRib, side < 0 ? 0 : 1, 34, t, 0.01f + 0.03f * (i / 2), falls, side * (20 + 5 * (i / 2)) * in_, i < 2 ? 0 : -14, seed + i, 0.08f);
                    }
                    Flare(o, FxRamp.Soul, t, turn, 0.22f, 80, 0, 8, seed, 1, true);
                    Surge(o, FxRamp.Soul, t, turn, 0.36f, 56, 0, -2);
                    break;
                }
                case "curse":
                {
                    // It hangs over them and screams; the souls of all who hear run to it.
                    const float land = 0.14f, sink = 1f;
                    float r = R > 0 ? R : 48, up = Out(U(t, 0, land)), gone = U(t, sink, 1.5f);
                    bool screams = In(t, 0.26f, 0.74f);
                    Aura(o, FxRamp.Violet, 3.4f * r + 32, 0, 6, U(t, 0, 0.1f) * (1 - gone), true);
                    // The light it comes down in, and two lesser ones where its scream breaks the ground.
                    Column(o, FxRamp.Violet, t, land - 0.04f, 0.8f, 0, -6, 88, 160, 0.9f, true);
                    for (int side = -1; side <= 1; side += 2) Column(o, FxRamp.Violet, t, 0.26f, 0.84f, side * 1.15f * r, -10, 32, 112, 0.85f, true);
                    if (t < 1.5f) DeathFigure(o, FxRamp.Violet, SkillFxArt.PaintSkull, SkillFxArt.SkullPose(screams ? U(t, 0.2f, 0.3f) * (0.88f + 0.12f * (float)Math.Sin(t * 75)) : 0.25f), screams ? 88 : 80, screams ? (int)(t * 24 % 2) * 2 - 1 : 0, 16 + 26 * (1 - up) - 10 * gone, up * (1 - 0.55f * gone), screams ? 1 : 0.5f, gone <= 0 ? 0 : 1 + (int)(2.9f * gone));
                    Tide(o, FxRamp.Violet, t, land, 0.4f, 0.5f, 2);
                    Flare(o, FxRamp.Violet, t, land, 0.26f, 176, 0, 10, seed, 1, true);
                    for (int k = 0; k < 3; k++) Surge(o, FxRamp.Violet, t, 0.26f + 0.16f * k, 0.42f, 1.9f * r, 0, 0, true, 0.85f);
                    DeathWave(o, FxRamp.Violet, t, land, 0.4f, 1.7f * r, 0, 0, seed);
                    DeathWave(o, FxRamp.Violet, t, 0.54f, 0.5f, 1.7f * r, 0, 0, seed + 1);
                    Drift(o, FxRamp.Violet, SkillFxArt.Motes, t, 0.3f, 1.6f, 3 * r, 30, 0, 6);
                    break;
                }
                case "corpse_explosion":
                {
                    const float bang = 0.06f;
                    float r = R > 0 ? R : 40, u = U(t, bang, 0.62f), w = U(t, bang + 0.1f, 0.8f);
                    Aura(o, FxRamp.Leaf, 4.4f * r, 0, 4, 1 - U(t, 0.35f, 1.1f), true);
                    Tide(o, FxRamp.Leaf, t, bang, 0.4f, 0.5f, 2);
                    Quake(o, t, bang, 0.25f, 0.14f);
                    DeathCrack(o, FxRamp.Leaf, t, bang, 1.3f, 3.6f * r, 0, -3, seed);
                    for (int i = -1; i <= 1; i++) Column(o, FxRamp.Leaf, t, bang, 0.5f, i * 1.3f * r, -8, i == 0 ? 72 : 44, i == 0 ? 144 : 112, 1, true);
                    // Its own ribs thrown open.
                    if (In(t, bang, 0.62f))
                        for (int i = 0; i < 6; i++)
                        {
                            float side = i % 2 == 0 ? -1 : 1, row = i / 2 - 1, far = (14 + 1.1f * r * Out(u));
                            DeathPut(o, FxRamp.Leaf, SkillFxArt.DeathRib, side < 0 ? 1 : 0, 34, side * far, 12 + row * 22 * Out(u) + 14 * (float)Math.Sin(Math.PI * u), 1 - U(u, 0.6f, 1), (int)(u * 3.2f), 0, true, -side * (24 + 70 * u) + row * 30, DeathDim);
                        }
                    Flare(o, FxRamp.Leaf, t, bang, 0.36f, 5 * r, 0, 6, seed, 1, true);
                    Roller(o, FxRamp.Leaf, 7, t, bang + 0.06f, 0.85f, 18, 2 * r, 52, seed, 0, -2, 0.6f);
                    // White at the heart of it.
                    Flare(o, FxRamp.Plain, t, bang + 0.04f, 0.26f, 2.8f * r, 0, 6, seed + 1, 0.9f, true);
                    for (int i = 0; i < 2; i++) Surge(o, FxRamp.Leaf, t, bang + 0.08f * i, 0.5f, 2.4f * r - 16 * i, 0, 0);
                    // What bursts out of it, before all the rest: the skull, its mouth torn open.
                    if (In(t, bang, 0.95f)) DeathFigure(o, FxRamp.Leaf, SkillFxArt.PaintSkull, SkillFxArt.SkullPose(U(t, bang, 0.22f)), 60 + 36 * Out(U(t, bang, 0.26f)), 0, 8 + 12 * Out(w), 1 - 0.6f * U(t, 0.5f, 0.95f), 1, (int)(U(t, 0.42f, 0.95f) * 3.9f));
                    Spray(o, FxRamp.Dust, SkillFxArt.Shards, t, bang, 0.5f, 3.6f * r, 0, 4, seed);
                    Drift(o, FxRamp.Leaf, SkillFxArt.Motes, t, 0.3f, 1.4f, 3 * r, 30, 0, 6);
                    break;
                }
                case "life_drain":
                    DeathWave(o, FxRamp.Violet, t, 0, 0.3f, 44, 0, 4, seed);
                    Flare(o, FxRamp.Violet, t, 0, 0.2f, 64, 0, 8, seed);
                    break;
                case "army_of_dead":
                    if (seed % 3 == 0) Flare(o, FxRamp.Soul, t, 1.17f, 0.2f, 64, 0, 10, seed);
                    break;
                case "soul_harvest":
                    if (seed % 2 == 0) DeathWave(o, FxRamp.Soul, t, 0, 0.3f, 32, 0, 4, seed);
                    break;
            }
        }
    }
}
