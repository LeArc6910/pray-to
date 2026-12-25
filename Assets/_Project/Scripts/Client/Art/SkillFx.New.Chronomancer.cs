using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The chronomancer's reworked effects (Docs/PlayerMotion.md 4): a clock's face, its two unequal hands, its gear and
    // the sand of an hourglass. Everything goes by the tick: a hand stands, snaps on with a hair too much, and stands
    // again, and never glides like a halo. Clockwise is time going on, counterclockwise time going back; what is held
    // turns to crystal, and what is stopped loses its colour. The times are the motions' (HeroArt.Skills.Chronomancer.cs).
    static partial class SkillFx
    {
        static partial void ChronomancerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = ChronoCast(skill, c, t, o); break;
                case FxProgram.Hit: life = ChronoHit(skill, c, t, o); break;
                case FxProgram.Shot: life = ChronoShot(skill, c, t, o); break;
                case FxProgram.Loop: life = ChronoLoop(skill, t, o); break;
            }
        }

        const FxRamp ChronoSand = FxRamp.Sand, ChronoDawn = FxRamp.Dawn, ChronoHeld = FxRamp.Crystal, ChronoGrey = FxRamp.Plain;
        // Twelve o'clock.
        const float ChronoTop = 90;

        // A tick's own movement: nothing, a snap a little too far, and back into its place, all within 0.06 s.
        static float ChronoSnap(float t, float at)
        {
            float u = (t - at) / 0.06f;
            return u <= 0 ? 0 : u >= 1 ? 1 : u < 0.55f ? 1.18f * u / 0.55f : 1.18f - 0.18f * (u - 0.55f) / 0.45f;
        }

        // How many ticks have gone by at one every `per` seconds, the last one still snapping.
        static float ChronoTicks(float t, float per)
        {
            if (t <= 0) return 0;
            int n = (int)(t / per);
            return n == 0 ? 0 : n - 1 + ChronoSnap(t, n * per);
        }

        static void ChronoLine(List<FxStamp> o, FxRamp ramp, float x0, float y0, float x1, float y1, int thick, float alpha, bool ground = false)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 2) return;
            Put(o, FxShape.Cut, ramp, CutLength(length + 1), thick, (x0 + x1) / 2, (y0 + y1) / 2, alpha, (float)Math.Atan2(dy, dx) * Deg, ground);
        }

        // A clock's hand from its hub out; frame 1 is the faint one a quick hand leaves behind.
        static void ChronoHand(List<FxStamp> o, FxRamp ramp, float cx, float cy, float angle, float length, float alpha = 1, int frame = 0, bool ground = false)
        {
            if (length < 6) return;
            int size = Math.Max(8, SkillFxArt.Even(length));
            float out0 = length / 2 - length * 0.08f;
            Put(o, FxShape.Spear, ramp, size, frame, cx + Cos(angle) * out0, cy + Sin(angle) * out0, alpha, angle, ground);
        }

        // A great hand: a broad blade of crystal on a shaft, for a clock as wide as the screen.
        static void ChronoGreatHand(List<FxStamp> o, FxRamp ramp, float cx, float cy, float angle, float length, float alpha = 1, bool ground = false)
        {
            float tip = length * 0.46f, mid = length - tip / 2;
            ChronoLine(o, ramp, cx - Cos(angle) * length * 0.16f, cy - Sin(angle) * length * 0.16f, cx + Cos(angle) * length * 0.66f, cy + Sin(angle) * length * 0.66f, 2, alpha, ground);
            Put(o, FxShape.Shard, ramp, SkillFxArt.Even(tip), 1, cx + Cos(angle) * mid, cy + Sin(angle) * mid, alpha, angle, ground);
            if (length > 40) Put(o, FxShape.Edge, ramp, SkillFxArt.Even(length * 0.12f), 1, cx + Cos(angle) * length * 0.36f, cy + Sin(angle) * length * 0.36f, alpha, 0, ground);
        }

        // The face: a rim, a thinner one inside it, the hours (four, or all twelve), a gear, two unequal hands and their
        // hub. worn takes it apart: the rim breaks into arcs and the hours drift off.
        static void ChronoDial(List<FxStamp> o, float cx, float cy, float R, float hour, float minute, float alpha, FxRamp rim, FxRamp inner, int marks = 4, int gear = -1,
            float worn = 0, bool ground = true, int thick = 2, bool hands = true)
        {
            if (alpha <= 0.03f || R < 4) return;
            float a = alpha * (1 - worn);
            if (worn <= 0) Put(o, FxShape.Edge, rim, SkillFxArt.Even(2 * R), thick, cx, cy, alpha, 0, ground);
            else Put(o, FxShape.Broken, rim, SkillFxArt.Even(2 * R * (1 + 0.14f * worn)), SkillFxArt.BrokenFrame(worn < 0.5f ? thick : 1, 6, (int)(worn * 5) & 7), cx, cy, a, 0, ground);
            if (R >= 60 && worn < 0.5f) Put(o, FxShape.Edge, inner, SkillFxArt.Even(2 * R * 0.72f), 1, cx, cy, a * 0.55f, 0, ground);
            if (gear >= 0) Put(o, FxShape.Broken, inner, SkillFxArt.Even(2 * R * 0.44f), SkillFxArt.BrokenFrame(3, 8, gear & 7), cx, cy, a * 0.85f, 0, ground);
            for (int i = 0; i < 12; i++)
            {
                bool quarter = i % 3 == 0;
                if (!quarter && marks < 12) continue;
                float turn = ChronoTop - i * 30, far = R * (0.86f + 0.35f * worn);
                if (quarter) Put(o, FxShape.Streak, rim, Math.Max(3, (int)(R * 0.26f)), R > 20 ? 3 : 2, cx + Cos(turn) * far, cy + Sin(turn) * far, a, turn, ground);
                else Put(o, FxShape.Dot, rim, R > 30 ? 2 : 1, 2, cx + Cos(turn) * far, cy + Sin(turn) * far, a, 0, ground);
            }
            if (!hands) return;
            if (R < 16)
            {
                ChronoHand(o, inner, cx, cy, hour, R * 0.6f, a, 0, ground);
                ChronoHand(o, rim, cx, cy, minute, R * 0.9f, a, 0, ground);
            }
            else
            {
                ChronoGreatHand(o, inner, cx, cy, hour, R * 0.6f, a, ground);
                ChronoGreatHand(o, rim, cx, cy, minute, R * 0.92f, a, ground);
            }
            Put(o, FxShape.Dot, rim, R > 30 ? 4 : R > 12 ? 3 : 2, 3, cx, cy, a, 0, ground);
        }

        // The body of another moment, standing with its staff. (The caster's own picture is only handed to a dash's effect
        // and to what is worn, so elsewhere it is made up of plain shapes.)
        static void ChronoShade(List<FxStamp> o, FxRamp ramp, float x, float y, float alpha, bool ground = false, float side = 1)
        {
            Put(o, FxShape.Dot, ramp, 4, 1, x, y - 3, alpha, 0, ground);
            Put(o, FxShape.Dot, ramp, 6, 1, x, y + 1, alpha, 0, ground);
            Put(o, FxShape.Lump, ramp, 11, 12, x, y + 9, alpha, 0, ground);
            ChronoLine(o, ramp, x + side * 6, y - 3, x + side * 6, y + 12, 1, alpha, ground);
        }

        // Sand called back: grains far off, one after another, curling in the wrong way round and ending at a point.
        static void ChronoHome(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float until, float far, float near, int seed, float cx, float cy, float curl = 110, int size = 7)
        {
            if (!In(t, from, until)) return;
            float span = until - from;
            for (int i = 0; i < count; i++)
            {
                float own = span * (0.4f + 0.15f * Rnd(seed, i, 61)), start = from + (span - own) * (i + Rnd(seed, i, 62) * 0.6f) / count;
                float u = (t - start) / own;
                if (u < 0 || u >= 1) continue;
                float pull = (float)Math.Pow(u, 1.7), reach = far * (0.7f + 0.3f * Rnd(seed, i, 63));
                float angle = Rnd(seed, i, 64) * 360 + curl * pull, d = near + (reach - near) * (1 - pull);
                float heading = angle + 180 - 60 * (1 - pull);
                Put(o, i % 3 == 0 ? FxShape.Grains : FxShape.Streak, ramp, i % 3 == 0 ? size + 5 : size, i % 3 == 0 ? i & 3 : 1, cx + Cos(angle) * d, cy + Sin(angle) * d * 0.9f, Math.Min(1, u * 5), heading);
            }
        }

        // Sand let fall from a height: each grain drops in little steps, as if the air counted them.
        static void ChronoFall(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float until, float radius, float height, int seed, float cx, float cy, float tick = 0.08f)
        {
            if (!In(t, from, until)) return;
            float span = until - from;
            for (int i = 0; i < count; i++)
            {
                float own = span * 0.6f, start = from + (span - own) * Rnd(seed, i, 71);
                float u = (t - start) / own;
                if (u < 0 || u >= 1) continue;
                float steps = own / tick, fallen = Math.Min(1, ChronoTicks(u * own, tick) / Math.Max(1, steps - 1));
                float angle = Rnd(seed, i, 72) * 360, d = radius * (float)Math.Sqrt(Rnd(seed, i, 73));
                Put(o, FxShape.Dot, ramp, 1 + (i & 1), 2 + (i % 3 == 0 ? 1 : 0), cx + Cos(angle) * d, cy + Sin(angle) * d * 0.6f + height * (1 - fallen), 1 - u * u * 0.8f);
            }
        }

        // An hourglass W wide and H high, turned by angle; run is how much of the sand has gone from the upper bulb.
        static void ChronoGlass(List<FxStamp> o, float cx, float cy, float W, float H, float angle, float run, float alpha, FxRamp frame, FxRamp glass, FxRamp sand, bool pouring)
        {
            float cos = Cos(angle), sin = Sin(angle);
            void Local(FxRamp ramp, float x0, float y0, float x1, float y1, int thick, float a) =>
                ChronoLine(o, ramp, cx + x0 * cos - y0 * sin, cy + x0 * sin + y0 * cos, cx + x1 * cos - y1 * sin, cy + x1 * sin + y1 * cos, thick, a);
            float w = W / 2, h = H / 2, bulb = w * 0.78f;
            const int rows = 5;
            for (int k = 0; k < rows; k++)
            {
                // The upper bulb empties from its top, the lower one fills from its floor.
                float at = (k + 0.8f) / (rows + 0.4f), wide = 1 + (bulb - 2) * at;
                if (at < 1 - run + 0.02f) Local(sand, -wide, h * at, wide, h * at, 3, alpha);
                float low = (k + 0.5f) / (rows + 0.4f), heap = (bulb - 1) * (1 - low * 0.8f);
                if (low < run) Local(sand, -heap, -h + h * low, heap, -h + h * low, 3, alpha);
            }
            Local(glass, -bulb, h, -1, 0, 1, alpha);
            Local(glass, bulb, h, 1, 0, 1, alpha);
            Local(glass, -bulb, -h, -1, 0, 1, alpha);
            Local(glass, bulb, -h, 1, 0, 1, alpha);
            Local(frame, -w, h, w, h, 3, alpha);
            Local(frame, -w, -h, w, -h, 3, alpha);
            if (pouring) Local(sand, 0, 0, 0, -h * (1 - run * 0.7f), 1, alpha);
        }

        static float ChronoCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            switch (skill)
            {
                // 1: a small clock stands at the palm and its long hand is pushed off it; what is left ticks twice and goes.
                case "time_bolt":
                {
                    float px = dx * 12, py = Body - 1 + dy * 11;
                    if (In(t, 0, 0.55f))
                    {
                        float open = 0.55f + 0.45f * Out(U(t, 0, 0.07f)), worn = U(t, 0.38f, 0.55f);
                        float tick = 40 * (ChronoSnap(t, 0.23f) + ChronoSnap(t, 0.34f));
                        ChronoDial(o, px, py, 11 * open, face + 150 - tick, face, 1, ChronoSand, ChronoDawn, 4, -1, worn, false, 2, false);
                        ChronoHand(o, ChronoDawn, px, py, face + 150 - tick, 8, 1 - worn);
                        if (t < 0.09f) ChronoHand(o, ChronoSand, px, py, face, 12 * open);
                    }
                    if (In(t, 0.07f, 0.3f))
                    {
                        float u = U(t, 0.07f, 0.3f);
                        for (int k = -1; k <= 1; k++)
                            Put(o, FxShape.Grains, ChronoSand, 18 - 4 * Math.Abs(k), k + 1, px + dx * (8 + 30 * Out(u)) - dy * k * 5, py + dy * (8 + 30 * Out(u)) + dx * k * 5, 1 - u * u, face);
                    }
                    if (In(t, 0.07f, 0.18f)) Put(o, FxShape.Glint, ChronoSand, t < 0.12f ? 11 : 7, 1, px + dx * 5, py + dy * 5, 1 - U(t, 0.12f, 0.18f));
                    FxLayers.Embers(o, ChronoSand, 6, t, 0.08f, 13, seed, px, py, 110, face, 0.3f);
                    if (In(t, 0.05f, 0.25f)) FxLayers.Light(o, ChronoSand, 22, 0.6f * (1 - U(t, 0.1f, 0.25f)), px, py);
                    return 0.6f;
                }
                // 3: wound up like a watch: tick, tick, tick-tick-tick, and the spring is let go under the feet.
                case "haste":
                {
                    const float go = 0.47f;
                    float D = 24 * Out(U(t, 0, 0.1f));
                    // The winding: ticks that come closer and closer.
                    float wound = U(t, 0.06f, go), minute = ChronoTop - 30 * (float)Math.Floor(24 * wound * wound), hour = ChronoTop - 60 - 60 * wound;
                    if (t < go)
                    {
                        ChronoDial(o, 0, 0, D, hour, minute, 0.95f, ChronoSand, ChronoDawn, 12, (int)(16 * wound * wound));
                        for (int k = 1; k <= 3; k++) ChronoHand(o, ChronoSand, 0, 0, minute + k * 14 * (0.4f + wound), D * 0.86f, 0.55f - 0.14f * k, 1, true);
                        float tight = Frac(wound * wound * 6);
                        Put(o, FxShape.Edge, ChronoDawn, SkillFxArt.Even(2 * (30 - 18 * tight)), 1, 0, 0, 0.8f * tight, 0, true);
                    }
                    else
                    {
                        float u = U(t, go, 0.85f);
                        ChronoDial(o, 0, 0, 24 + 12 * Out(u), hour, ChronoTop - 720 * Out(u), 1, ChronoSand, ChronoDawn, 12, (int)(12 * u), Math.Max(0.01f, u));
                        for (int i = 0; i < 8; i++)
                        {
                            float turn = i * 45 + 20, v = U(t, go + 0.02f * (i & 3), go + 0.3f + 0.02f * (i & 3));
                            if (v > 0 && v < 1) Put(o, FxShape.Streak, (i & 1) == 0 ? ChronoSand : ChronoDawn, 14, 2 - (i & 1), Cos(turn) * 11, Sin(turn) * 5 - 2 + 26 * Out(v), 1 - v * v, 90);
                        }
                        if (In(t, go, go + 0.14f)) Put(o, FxShape.Glint, ChronoSand, t < go + 0.05f ? 21 : 13, 2, 0, Body + 14, 1 - U(t, go + 0.06f, go + 0.14f));
                        // Quicker from here: the two arrowheads of a clock run forward.
                        Put(o, FxShape.Sign, ChronoSand, 1, SkillFxArt.SignBack, 0, Body + 22 + 5 * Out(u), 1 - U(u, 0.6f, 1), 180);
                    }
                    FxLayers.Shock(o, ChronoSand, t, go, 28, 0, 0, 0.34f, true);
                    FxLayers.Light(o, ChronoSand, 34, 0.35f * wound + (t >= go ? 0.4f * (1 - U(t, go, 0.8f)) - 0.35f * U(t, go, 0.8f) : 0), 0, 4);
                    return 0.9f;
                }
                // 5: three notches the wrong way round, and with each a ring closes and the sand comes back up into the hand.
                case "rewind":
                {
                    float back = 40 * (ChronoSnap(t, 0.15f) + ChronoSnap(t, 0.25f) + ChronoSnap(t, 0.35f)), D = 26 * Out(U(t, 0, 0.08f));
                    float worn = U(t, 0.62f, 0.9f);
                    ChronoDial(o, 0, 0, D, ChronoTop - 120 + back / 3, ChronoTop + 3 * back, 0.95f, ChronoSand, ChronoHeld, 12, 7 - (int)(back / 16), worn);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = 0.15f + 0.1f * k;
                        // The hand's way back, a faint one at each hour it has left.
                        for (int j = 1; j <= 2; j++)
                            if (In(t, at, at + 0.12f)) ChronoHand(o, ChronoSand, 0, 0, ChronoTop + 120 * (k + 1) - 32 * j, D * 0.86f, 0.7f - 0.22f * j - 0.3f * U(t, at, at + 0.12f), 1, true);
                        if (In(t, at, at + 0.2f))
                        {
                            float u = U(t, at, at + 0.2f);
                            Put(o, FxShape.Edge, k == 2 ? ChronoSand : ChronoHeld, SkillFxArt.Even(2 * (36 - 27 * Out(u))), 1 + (k == 2 ? 1 : 0), 0, u * Body, 0.35f + 0.65f * u, 0, u < 0.6f);
                        }
                        // Where one stood a moment ago, coming home.
                        if (In(t, at - 0.06f, at + 0.1f))
                        {
                            float u = U(t, at - 0.06f, at + 0.1f), far = (12 + 9 * (2 - k)) * (1 - u);
                            ChronoShade(o, (k & 1) == 0 ? ChronoHeld : ChronoSand, dx * far, dy * far, 0.6f - 0.3f * u);
                        }
                    }
                    ChronoHome(o, ChronoSand, 9, t, 0.05f, 0.5f, 40, 4, seed, 0, Body);
                    if (In(t, 0.35f, 0.75f)) Put(o, FxShape.Sign, ChronoSand, 2, SkillFxArt.SignBack, 0, Body + 24, 1 - U(t, 0.55f, 0.75f));
                    if (In(t, 0.41f, 0.55f)) Put(o, FxShape.Glint, ChronoHeld, t < 0.46f ? 17 : 11, 2, 0, Body, 1 - U(t, 0.46f, 0.55f));
                    Float(o, FxShape.Dot, ChronoSand, 1, 3, 6, t, 0.42f, 0.95f, 10, 18, seed, 0, Body);
                    if (In(t, 0.1f, 0.7f)) FxLayers.Light(o, ChronoHeld, 30, 0.5f * U(t, 0.1f, 0.35f) * (1 - U(t, 0.42f, 0.7f)), 0, Body);
                    return 0.98f;
                }
                // 8: a coin of a clock is tossed where they aim; at the sinking palm the sand comes down slower and slower.
                case "slow_field":
                {
                    // The small face lights in the hand, and is thrown.
                    if (In(t, 0, 0.24f))
                    {
                        float u = U(t, 0.05f, 0.24f), far = 10 + 34 * u, hop = 14 * (float)Math.Sin(u * Math.PI);
                        ChronoDial(o, dx * far, Body * (1 - u) + dy * far + hop, 7 - 1.5f * u, 0, face + 600 * u, 1 - U(u, 0.75f, 1), ChronoSand, ChronoDawn, 4, -1, 0, false, 1);
                    }
                    float hx = dx * 11, hy = Body + 3 + dy * 9, sink = 9 * U(t, 0.17f, 0.59f);
                    if (In(t, 0.14f, 0.95f))
                    {
                        float a = Math.Min(1, (t - 0.14f) / 0.05f) * (1 - U(t, 0.78f, 0.95f));
                        // Its hand hardly moves any more.
                        float slow = 150 * Out(U(t, 0.14f, 0.7f));
                        ChronoDial(o, hx, hy - sink, 9, ChronoTop - 60, ChronoTop - slow, a, ChronoSand, ChronoDawn, 4, -1, 0, false, 1);
                        for (int i = 0; i < 9; i++)
                        {
                            float start = 0.16f + 0.045f * i, u = U(t, start, start + 0.42f);
                            if (u <= 0 || u >= 1) continue;
                            Put(o, FxShape.Dot, ChronoSand, 1 + (i & 1), 2 + (i % 3 == 0 ? 1 : 0), hx + (Rnd(seed, i, 81) - 0.5f) * 11, hy - sink - 6 - 13 * Out(u), 1 - u * u);
                        }
                    }
                    if (In(t, 0.05f, 0.4f)) FxLayers.Light(o, ChronoSand, 20, 0.4f * (1 - U(t, 0.15f, 0.4f)), hx, hy);
                    return 1f;
                }
                // 11: tick to one side, tock to the other: half a clock and a body left standing on each, and then both hands flung wide.
                case "afterimage":
                {
                    // The wheel under the feet that the two halves are ticked out of.
                    if (In(t, 0, 0.4f)) Put(o, FxShape.Broken, ChronoSand, SkillFxArt.Even(12 + 16 * Out(U(t, 0, 0.06f))), SkillFxArt.BrokenFrame(3, 6, 2 * (int)(ChronoSnap(t, 0.05f) + ChronoSnap(t, 0.21f) + 0.5f) & 7), 0, 0, 0.9f * (1 - U(t, 0.36f, 0.4f)), 0, true);
                    for (int k = 0; k < 2; k++)
                    {
                        float at = k == 0 ? 0.05f : 0.21f, side = k == 0 ? 1 : -1, u = U(t, at, at + 0.1f), gone = U(t, 0.44f, 0.72f);
                        if (t < at || gone >= 1) continue;
                        float x = side * (17 + 7 * Out(U(t, 0.36f, 0.6f))) * Out(u), y = 0;
                        var ramp = k == 0 ? ChronoDawn : ChronoSand;
                        ChronoShade(o, ramp, x, y, 0.7f * (1 - gone));
                        Put(o, FxShape.Edge, ramp, 22, 1, x, y, 0.9f * (1 - gone), 0, true);
                        for (int i = 0; i < 2; i++) Put(o, FxShape.Dot, ramp, 2, 3, x + Cos(90 + i * 180) * 11, y + Sin(90 + i * 180) * 11, 1 - gone, 0, true);
                        ChronoHand(o, ramp, x, y, ChronoTop - (k == 0 ? 0 : 180) - 90 * ChronoSnap(t, at + 0.12f), 9, 1 - gone, 0, true);
                        if (In(t, at, at + 0.16f)) for (int i = 0; i < 3; i++) Put(o, FxShape.Streak, ramp, 12 - 2 * i, 1, x * 0.45f, 1 + 6 * i, 1 - U(t, at, at + 0.16f), side > 0 ? 0 : 180);
                    }
                    const float wide = 0.36f;
                    if (In(t, wide, 1f))
                    {
                        float u = U(t, wide, 1f);
                        ChronoDial(o, 0, 0, 30 + 4 * Out(u), ChronoTop - 90 * ChronoSnap(t, wide), ChronoTop + 90 * ChronoSnap(t, wide), 1, ChronoSand, ChronoDawn, 12, 0, U(u, 0.35f, 1));
                    }
                    FxLayers.Shock(o, ChronoSand, t, wide, 26, 0, 0, 0.3f, true);
                    if (In(t, wide, wide + 0.15f)) Put(o, FxShape.Glint, ChronoSand, t < wide + 0.05f ? 19 : 11, 2, 0, Body, 1 - U(t, wide + 0.05f, wide + 0.15f));
                    FxLayers.Embers(o, ChronoSand, 6, t, wide, 16, seed, 0, Body);
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, ChronoSand, 32, t < wide ? 0.3f : 0.65f * (1 - U(t, wide, 0.7f)), 0, Body);
                    return 1.02f;
                }
                // 15: one stamp and the whole face lies on the floor at once, both hands stuck where they were; the dust hangs, and nothing
                // moves until the breath is let go. Then everything breaks at the same tick.
                case "stasis":
                {
                    const float stamp = 0.09f, free = 0.86f;
                    if (R < 10) R = 70;
                    float snap = Out(U(t, stamp, stamp + 0.07f)), worn = U(t, free, 1.2f);
                    if (t < stamp)
                    {
                        Put(o, FxShape.Edge, ChronoSand, SkillFxArt.Even(16 + 60 * U(t, 0, stamp)), 1, 0, 0, 0.8f, 0, true);
                        for (int i = 0; i < 6; i++) Put(o, FxShape.Streak, ChronoHeld, 8, 1, Cos(i * 60) * (34 - 240 * t), Sin(i * 60) * (34 - 240 * t), 0.9f, i * 60 + 180, true);
                        return 1.2f;
                    }
                    ChronoDial(o, 0, 0, R * snap, ChronoTop, ChronoTop, 1, ChronoHeld, ChronoSand, 12, 0, worn, true, 3, false);
                    ChronoGreatHand(o, ChronoHeld, 0, 0, 28 + 40 * worn, R * 0.84f * snap, 1 - worn, true);
                    ChronoGreatHand(o, ChronoSand, 0, 0, 150 - 60 * worn, R * 0.54f * snap, 1 - worn, true);
                    // Splinters of the moment hung in the air; they fall when it is let go.
                    for (int i = 0; i < 13; i++)
                    {
                        float turn = i * 137.5f, far = R * (0.28f + 0.62f * Frac(i * 0.618f)) * snap, fall = worn * worn * 30;
                        bool big = i % 3 == 0;
                        float y = Sin(turn) * far * 0.85f + 9 + 7 * Rnd(seed, i, 92) - fall;
                        Put(o, big ? FxShape.Shard : FxShape.Dot, big ? ChronoHeld : ChronoSand, big ? 9 : 2, big ? 2 : 3, Cos(turn) * far, y, 1 - worn, big ? 90 + 40 * (Rnd(seed, i, 93) - 0.5f) + 200 * worn : 0);
                    }
                    if (t < free) Put(o, FxShape.Sign, ChronoHeld, 2, SkillFxArt.SignPause, 0, Body + 26, 1);
                    if (In(t, stamp, stamp + 0.12f)) Put(o, FxShape.Glint, ChronoHeld, t < stamp + 0.05f ? 25 : 15, 2, 0, 2, 1 - U(t, stamp + 0.05f, stamp + 0.12f));
                    FxLayers.Shock(o, ChronoSand, t, stamp, R * 0.8f, 0, 0, 0.26f, true);
                    Ring(o, ChronoHeld, t, free, R * 1.06f, 2, 0.1f, 0.3f, 0, 0, true);
                    FxLayers.Embers(o, ChronoHeld, 9, t, free, R * 0.45f, seed, 0, 4);
                    FxLayers.Light(o, ChronoHeld, R, t < free ? 0.55f : 0.7f * (1 - U(t, free, 1.1f)));
                    return 1.22f;
                }
                // 19: five tiles are left out. Where they come out a clock a quarter further on, and the air of the way torn in ticks.
                case "time_leap":
                {
                    for (int k = 0; k < 4; k++)
                    {
                        // The moments jumped over, still standing behind, going out one by one from the far end.
                        float far = 15 + 17 * k, from = 0.06f * (3 - k), u = U(t, from, from + 0.2f);
                        if (u >= 1) continue;
                        ChronoShade(o, (k & 1) == 0 ? ChronoHeld : ChronoSand, -dx * far, -dy * far, (0.7f - 0.1f * k) * (1 - u));
                        Put(o, FxShape.Edge, ChronoSand, SkillFxArt.Even(18 - 2 * k), 1, -dx * far, -dy * far, 0.9f * (1 - u), 0, true);
                    }
                    if (In(t, 0, 0.3f))
                        for (int i = 0; i < 6; i++)
                        {
                            float side = (i - 2.5f) * 4.6f, far = 10 + 46 * Rnd(seed, i, 95);
                            Put(o, FxShape.Streak, i % 2 == 0 ? ChronoSand : ChronoHeld, 18, 1 + (i & 1), -dx * far - dy * side, Body + -dy * far + dx * side, 1 - U(t, 0.05f + 0.02f * i, 0.18f + 0.02f * i), face);
                        }
                    float worn = U(t, 0.62f, 0.95f), D = 26 * Out(U(t, 0, 0.06f));
                    ChronoDial(o, 0, 0, D, ChronoTop - 30 * ChronoSnap(t, 0.28f), ChronoTop - 270 * Out(U(t, 0, 0.24f)) - 90 * ChronoSnap(t, 0.28f), 1, ChronoSand, ChronoHeld, 12, (int)(8 * Out(U(t, 0, 0.3f))), worn);
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, ChronoHeld, t < 0.05f ? 23 : 13, 2, 0, Body, 1 - U(t, 0.05f, 0.12f));
                    FxLayers.Shock(o, ChronoSand, t, 0.28f, 24, 0, 0, 0.3f, true);
                    ChronoFall(o, ChronoSand, 7, t, 0.2f, 0.95f, 18, 22, seed, 0, 0, 0.06f);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, ChronoHeld, 36, 0.7f * (1 - U(t, 0.1f, 0.5f)), 0, Body);
                    return 1f;
                }
                case "premonition": return ChronoForesee(c, t, o);
                // 28: what the fist does. The glass itself stands over the one it is turned on (ChronoHit).
                case "aging":
                {
                    float px = dx * 11, py = Body + 2 + dy * 10, turned = 180 * Out(U(t, 0.15f, 0.28f));
                    if (In(t, 0, 0.8f))
                    {
                        float a = Math.Min(1, t / 0.04f) * (1 - U(t, 0.62f, 0.8f));
                        ChronoDial(o, px, py, 12, 0, 0, a, ChronoSand, ChronoHeld, 4, (int)(turned / 30), 0, false, 1, false);
                        Put(o, FxShape.Sign, ChronoSand, 1, SkillFxArt.SignGlass, px, py, a, turned);
                    }
                    ChronoHome(o, ChronoGrey, 10, t, 0, 0.34f, 34, 5, seed, px, py, -90, 6);
                    // The years go from the fist into the floor.
                    for (int i = 0; i < 9; i++)
                    {
                        float start = 0.32f + 0.035f * i, u = U(t, start, start + 0.32f);
                        if (u > 0 && u < 1) Put(o, i % 3 == 0 ? FxShape.Grains : FxShape.Dot, i % 2 == 0 ? ChronoSand : ChronoGrey, i % 3 == 0 ? 9 : 2, i % 3 == 0 ? i & 3 : 2, px + (Rnd(seed, i, 97) - 0.5f) * 7, py - 6 - 14 * u * u, 1 - u * u, i % 3 == 0 ? -90 : 0);
                    }
                    Ring(o, ChronoSand, t, 0.28f, 16, 1, 0.08f, 0.24f, px, py);
                    Ring(o, ChronoGrey, t, 0.66f, 20, 1, 0.1f, 0.3f, 0, 0, true);
                    if (In(t, 0.05f, 0.7f)) FxLayers.Light(o, ChronoHeld, 24, 0.45f * (1 - U(t, 0.35f, 0.7f)), px, py);
                    return 1.02f;
                }
                case "haste_field": return ChronoGreatSweep(c, t, o);
                case "time_stop": return ChronoStop(c, t, o);
                case "regression": return ChronoRegress(c, t, o);
            }
            return -1;
        }

        // 23: an eye whose iris is a clock. It is a closed line first; it opens, looks at the three ways the next moment can
        // go, and the hand sweeps away the two that hurt.
        static float ChronoForesee(in FxContext c, float t, List<FxStamp> o)
        {
            const float open = 0.29f, choose = 0.39f, shut = 1.05f, end = 1.42f;
            float face = c.Dir * Deg;
            int seed = c.Seed;
            const float ex = 0, ey = Body + 38, wide = 27;
            float lid = t < open ? 0 : t < shut ? Math.Min(1.12f, 1.12f * Out(U(t, open, open + 0.07f))) - 0.12f * U(t, open + 0.07f, open + 0.14f) : 1 - U(t, shut, shut + 0.1f);
            float line = Out(U(t, 0.06f, 0.24f)) * (1 - U(t, shut + 0.16f, end - 0.04f));
            // The watch brought to the eye: a glint, and threads of what is to come drawn into the line.
            if (In(t, 0.02f, 0.16f)) Put(o, FxShape.Glint, ChronoSand, t < 0.08f ? 7 : 11, 1, 0, Body + 7, 1 - U(t, 0.1f, 0.16f));
            ChronoHome(o, ChronoDawn, 12, t, 0, open + 0.02f, 46, 6, seed, ex, ey, 70);
            const int bits = 8;
            for (int s = -1; s <= 1 && line > 0.03f; s += 2)
            {
                if (lid <= 0.02f && s > 0) break;
                float px = 0, py = 0;
                for (int i = 0; i <= bits; i++)
                {
                    float v = -1 + 2f * i / bits, x = ex + v * wide * line, y = ey + s * 14 * lid * (1 - v * v);
                    if (i > 0) ChronoLine(o, s > 0 ? ChronoSand : ChronoDawn, px, py, x, y, s > 0 ? 2 : 1, 1);
                    px = x;
                    py = y;
                }
            }
            if (lid > 0.3f)
            {
                // The iris looks where they do.
                float ix = ex + 4 * Cos(face) * ChronoSnap(t, choose), iy = ey + 1.5f * Sin(face);
                ChronoDial(o, ix, iy, 11 * Math.Min(1, lid), ChronoTop - 60 - 30 * ChronoTicks(t - 0.5f, 0.18f), ChronoTop - 90 * ChronoTicks(t - 0.5f, 0.18f), 1, ChronoSand, ChronoHeld, 4, -1, 0, false, 2);
                // Lashes of light, uneven, longest over the middle.
                for (int i = 0; i < 5; i++)
                {
                    float v = -0.7f + 0.35f * i, up = 14 * lid * (1 - v * v);
                    Put(o, FxShape.Streak, ChronoSand, i == 2 ? 11 : 8, 1, ex + v * wide, ey + up + 7, 0.9f * (1 - U(t, 0.8f, shut)), 90 - v * 40);
                }
            }
            if (In(t, open, open + 0.13f)) Put(o, FxShape.Glint, ChronoSand, t < open + 0.05f ? 27 : 15, 2, ex, ey, 1 - U(t, open + 0.05f, open + 0.13f));
            // Under them the face of the next moment: three hands for three ways it can go.
            if (In(t, open, end))
            {
                float worn = U(t, shut, end), D = 34 * Out(U(t, open, open + 0.1f));
                ChronoDial(o, 0, 0, D, 0, 0, 0.95f, ChronoSand, ChronoDawn, 12, (int)ChronoTicks(t - open, 0.18f), worn, true, 2, false);
                for (int k = -1; k <= 1; k++)
                {
                    bool kept = k == 0;
                    float away = kept ? 0 : U(t, choose, choose + 0.22f), turn = face + k * (42 + 40 * Out(away));
                    float a = kept ? 1 - worn : 1 - away;
                    ChronoHand(o, kept ? ChronoSand : ChronoHeld, 0, 0, turn, D * 0.9f, a, 0, true);
                    float far = D * 0.95f;
                    if (t < choose + 0.3f || kept)
                        ChronoShade(o, kept ? ChronoSand : ChronoHeld, Cos(turn) * far, Sin(turn) * far, (kept ? 0.55f * (1 - U(t, 0.7f, 1f)) : 0.6f * (1 - away)));
                }
            }
            Fly(o, FxShape.Shard, ChronoHeld, 6, 0, 8, t, choose, 0.35f, 26, 52, seed, 5, 0, 0, 2, true);
            FxLayers.Shock(o, ChronoSand, t, choose, 34, 0, 0, 0.34f, true);
            Float(o, FxShape.Dot, ChronoSand, 1, 3, 8, t, 0.6f, end, 26, 20, seed, 0, 0);
            if (In(t, 0.1f, end)) FxLayers.Light(o, ChronoSand, 42, (t < open ? 0.25f : 0.7f) * (1 - U(t, 0.6f, end)), 0, Body + 8);
            return end + 0.02f;
        }

        // 37: the great hand swept round the whole field in four strokes; each quarter it passes is wound up and stays lit,
        // and with the last the works run.
        static float ChronoGreatSweep(in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius < 10 ? 70 : c.Radius;
            const float run = 0.43f, end = 1.5f;
            int seed = c.Seed;
            float strokes = 0;
            for (int k = 0; k < 4; k++) strokes += ChronoSnap(t, 0.06f + 0.08f * k);
            float start = c.Dir * Deg, minute = start - 90 * strokes, worn = U(t, 1.1f, end);
            if (t >= run) minute -= 60 * ChronoTicks(t - run, 0.07f);
            float opened = Out(U(t, 0, 0.06f)), a = 1 - worn;
            for (int k = 0; k < 4; k++)
            {
                float at = 0.06f + 0.08f * k;
                // The stroke itself, then its quarter of the rim left alight.
                Sweep(o, (k & 1) == 0 ? ChronoSand : ChronoDawn, t, at, 0.26f, R * 0.94f, 90, 0, 0, start - 90 * k - 45, true, 0.8f);
                if (t < at + 0.03f || t >= run) continue;
                Put(o, FxShape.Crescent, ChronoSand, (int)R, 84, 0, 0, 0.9f, start - 90 * k - 45, true);
                for (int i = 0; i < 3; i++)
                {
                    float turn = start - 90 * k - 30 * (i + 1);
                    Put(o, FxShape.Streak, ChronoSand, i == 2 ? 13 : 7, i == 2 ? 3 : 2, Cos(turn) * R * 0.86f, Sin(turn) * R * 0.86f, 1, turn, true);
                }
            }
            if (t >= run)
            {
                int gear = (int)ChronoTicks(t - run, 0.07f);
                ChronoDial(o, 0, 0, R, 0, 0, 1, ChronoSand, ChronoDawn, 12, gear, worn, true, 3, false);
                // Two smaller wheels in the works, driven the other way.
                for (int k = 0; k < 2; k++)
                {
                    float turn = start + 140 + 180 * k, x = Cos(turn) * R * 0.5f, y = Sin(turn) * R * 0.5f;
                    int size = k == 0 ? 30 : 22;
                    Put(o, FxShape.Broken, ChronoDawn, size, SkillFxArt.BrokenFrame(3, 8, 7 - (gear & 7)), x, y, 0.9f * a, 0, true);
                    Put(o, FxShape.Edge, ChronoSand, size - 10, 1, x, y, 0.9f * a, 0, true);
                }
                // Light running round the rim the way the hand goes.
                for (int i = 0; i < 6; i++)
                {
                    float turn = start - i * 60 - 420 * (t - run);
                    Put(o, FxShape.Streak, i % 2 == 0 ? ChronoSand : ChronoDawn, 16, 2, Cos(turn) * R * 0.95f, Sin(turn) * R * 0.95f, a, turn - 90, true);
                }
                for (int i = 0; i < 10; i++)
                {
                    float at = run + 0.05f * (i % 5) + 0.3f * (i / 5), u = U(t, at, at + 0.36f), turn = i * 137.5f, far = R * (0.25f + 0.65f * Frac(i * 0.618f));
                    if (u > 0 && u < 1) Put(o, FxShape.Streak, ChronoSand, 14, 1 + (i & 1), Cos(turn) * far, Sin(turn) * far * 0.9f + 28 * Out(u), 1 - u * u, 90);
                }
            }
            ChronoGreatHand(o, ChronoSand, 0, 0, minute, R * 0.88f * opened, a, true);
            for (int k = 1; k <= 3 && t < 0.95f; k++) ChronoHand(o, ChronoSand, 0, 0, minute + k * 13, R * 0.86f * opened, (0.6f - 0.14f * k) * (t < run ? 1 - U(Frac((t - 0.06f) / 0.08f), 0.7f, 1) * 0.6f : 0.8f), 1, true);
            ChronoHand(o, ChronoDawn, 0, 0, start - 90 - (start - minute) / 12, R * 0.5f * opened, a, 0, true);
            Put(o, FxShape.Dot, ChronoSand, 5, 3, 0, 0, a, 45, true);
            FxLayers.Shock(o, ChronoSand, t, run, R * 0.85f, 0, 0, 0.36f, true);
            if (In(t, run, run + 0.14f)) Put(o, FxShape.Glint, ChronoSand, t < run + 0.05f ? 29 : 17, 2, 0, Body + 12, 1 - U(t, run + 0.06f, run + 0.14f));
            FxLayers.Embers(o, ChronoSand, 8, t, run, 26, seed, 0, Body);
            FxLayers.Light(o, ChronoSand, R, t < run ? 0.25f + 0.09f * strokes : 0.75f * (1 - U(t, 0.8f, end)));
            return end;
        }

        // 42, 시간 정지. The floor goes dark and a clock as wide as the room comes up out of it, tick by tick. The palm goes up
        // against its hand. At that the colour leaves everything and nothing moves: the sand hangs, the hands stand. Then the
        // fist closes, the glass of the moment breaks, and the sand comes down, and one small hand begins to tick again.
        static float ChronoStop(in FxContext c, float t, List<FxStamp> o)
        {
            const float plant = 0.1f, one = 0.41f, two = 0.61f, stop = 0.82f, shut = 2.2f, end = 4.2f, R = 80;
            int seed = c.Seed;
            bool held = t >= stop && t < shut;
            FxRamp rim = t < stop ? ChronoSand : held ? ChronoGrey : ChronoSand, inner = t < stop ? ChronoDawn : held ? ChronoGrey : ChronoHeld;
            Darken(o, FxRamp.Night, t, 0, 0.3f, shut, 0.9f, 128, 0.78f);
            float ticks = ChronoSnap(t, one) + ChronoSnap(t, two), last = ChronoSnap(t, stop);
            float minute = ChronoTop - 210 - 60 * ticks - 30 * last, hour = ChronoTop + 40 - 20 * ticks - 0 * last;
            if (t < shut)
            {
                float grown = Out(U(t, plant, plant + 0.14f));
                // The works first, then the hours, then the rim: each with a tick.
                if (t >= plant)
                {
                    Put(o, FxShape.Broken, inner, SkillFxArt.Even(2 * R * 0.3f * grown), SkillFxArt.BrokenFrame(3, 8, (int)(2 * ticks) & 7), 0, 0, 1, 0, true);
                    Put(o, FxShape.Edge, rim, SkillFxArt.Even(2 * R * 0.38f * grown), 1, 0, 0, 0.8f, 0, true);
                    for (int k = 0; k < 3; k++)
                    {
                        float turn = 30 + 120 * k, at = R * 0.55f;
                        if (t < one) break;
                        Put(o, FxShape.Broken, inner, 26 - 4 * k, SkillFxArt.BrokenFrame(3, 8, 7 - ((int)(2 * ticks) & 7)), Cos(turn) * at, Sin(turn) * at, 0.75f, 0, true);
                        Put(o, FxShape.Edge, rim, 14 - 2 * k, 1, Cos(turn) * at, Sin(turn) * at, 0.75f, 0, true);
                    }
                }
                if (t >= one)
                    for (int i = 0; i < 12; i++)
                    {
                        float turn = ChronoTop - 30 * i, far = R * 0.85f, born = one + 0.012f * i;
                        if (t < born) continue;
                        bool quarter = i % 3 == 0;
                        Put(o, FxShape.Shard, rim, quarter ? 22 : 12, quarter ? 1 : 0, Cos(turn) * far, Sin(turn) * far, 1, turn + 180, true);
                    }
                if (t >= two)
                {
                    float wide = Out(U(t, two, two + 0.09f));
                    Put(o, FxShape.Edge, rim, SkillFxArt.Even(2 * R * wide), 3, 0, 0, 1, 0, true);
                    Put(o, FxShape.Edge, inner, SkillFxArt.Even(2 * R * 1.07f * wide), 1, 0, 0, 0.8f, 0, true);
                    for (int i = 0; i < 24; i++)
                        if (i % 2 == 1) Put(o, FxShape.Dot, rim, 2, 2, Cos(i * 15) * R * 0.95f * wide, Sin(i * 15) * R * 0.95f * wide, 0.9f, 0, true);
                }
                if (t >= plant)
                {
                    float jolt = held && t < stop + 0.12f ? 3 * Sin((t - stop) * 9000) * (1 - U(t, stop, stop + 0.12f)) : 0;
                    ChronoGreatHand(o, rim, 0, 0, minute + jolt, R * 0.86f * grown, 1, true);
                    ChronoGreatHand(o, inner, 0, 0, hour, R * 0.52f * grown, 1, true);
                    for (int k = 1; k <= 2 && t < stop; k++) ChronoHand(o, ChronoSand, 0, 0, minute + 12 * k, R * 0.8f * grown, 0.5f - 0.15f * k, 1, true);
                    Put(o, FxShape.Dot, rim, 6, 3, 0, 0, 1, 45, true);
                }
            }
            // The sand: round and round with the clock, slower each tick; stopped, every grain hangs where it was.
            float when = Math.Min(t, stop), flow = 170 * Out(U(when, 0, stop + 0.05f));
            for (int i = 0; i < 34 && t < shut + 0.9f; i++)
            {
                if (t < 0.02f * i) break;
                float turn = i * 137.5f - flow, far = R * (0.22f + 0.95f * Frac(i * 0.618f)), up = 6 + 18 * Rnd(seed, i, 101);
                float fall = t < shut ? 0 : U(t, shut + 0.3f * Rnd(seed, i, 102), shut + 0.55f + 0.35f * Rnd(seed, i, 102));
                if (fall >= 1) continue;
                bool shard = i % 4 == 0;
                Put(o, shard ? FxShape.Shard : FxShape.Dot, held ? ChronoGrey : shard ? ChronoHeld : ChronoSand, shard ? 10 : 1 + (i & 1), shard ? 2 : 3,
                    Cos(turn) * far, Sin(turn) * far * 0.85f + up * (1 - fall * fall), t < stop ? 0.9f : 1 - 0.5f * fall, shard ? 60 + 60 * Rnd(seed, i, 103) : 0);
            }
            // The stop: one ring of drained light to the end of its reach, and the two bars.
            if (In(t, stop, stop + 0.12f)) Put(o, FxShape.Glint, ChronoGrey, t < stop + 0.05f ? 39 : 23, 2, -6, Body + 16, 1 - U(t, stop + 0.06f, stop + 0.12f));
            FxLayers.Shock(o, ChronoGrey, t, stop, 88, 0, 0, 0.4f, true);
            Ring(o, ChronoGrey, t, stop, 118, 3, 0.2f, 0.42f, 0, 0, true);
            if (In(t, stop, shut))
                for (int k = -1; k <= 1; k += 2)
                    for (int j = 0; j < 2; j++) ChronoLine(o, ChronoGrey, k * 5 + j * 2 - 1, Body + 28, k * 5 + j * 2 - 1, Body + 28 + 15 * Out(U(t, stop, stop + 0.07f)), 2, 1);
            // The stillness does not last: on three ticks that nothing else hears, a crack runs out from the hub, bends, and runs
            // further. They lie where the light will break through.
            if (held)
            {
                float grown = 0.36f * ChronoSnap(t, 1.44f) + 0.34f * ChronoSnap(t, 1.76f) + 0.3f * ChronoSnap(t, 2.02f);
                bool fresh = In(t, 1.44f, 1.52f) || In(t, 1.76f, 1.84f) || In(t, 2.02f, shut);
                for (int i = 0; i < 10 && grown > 0.02f; i++)
                {
                    float turn = i * 36 + 14 * Rnd(seed, i, 105), length = R * (0.75f + 0.4f * Rnd(seed, i, 106)), px = Cos(turn) * 8, py = Sin(turn) * 8;
                    for (int j = 0; j < 3; j++)
                    {
                        float from = j * 0.33f, reach = Math.Min(grown, from + 0.34f);
                        if (grown <= from + 0.05f || (j == 2 && i % 2 == 1)) break;
                        float bent = turn + (j == 2 ? 0 : (Rnd(seed, i * 3 + j, 107) - 0.5f) * 26), x = Cos(bent) * length * reach, y = Sin(bent) * length * reach;
                        ChronoLine(o, fresh ? ChronoHeld : ChronoGrey, px, py, x, y, fresh && j == 0 ? 2 : 1, fresh ? 1 : 0.8f, true);
                        px = x;
                        py = y;
                    }
                }
            }
            // The fist shuts.
            if (t >= shut)
            {
                float u = U(t, shut, shut + 0.75f);
                if (u < 1)
                {
                    for (int k = 0; k < 3; k++)
                        Put(o, FxShape.Broken, k == 1 ? ChronoHeld : ChronoSand, SkillFxArt.Even(2 * R * (1.02f - 0.3f * k) * (1 + (0.22f + 0.1f * k) * Out(u))), SkillFxArt.BrokenFrame(u < 0.5f ? 3 : u < 0.75f ? 2 : 1, 5 + k, (int)(u * 6) + k & 7), 0, 0, 1 - u * u, 0, true);
                    for (int i = 0; i < 12; i++)
                    {
                        float turn = ChronoTop - 30 * i + 12 * Out(u), far = R * (0.85f + 0.55f * Out(u));
                        Put(o, FxShape.Shard, i % 3 == 0 ? ChronoSand : ChronoHeld, i % 3 == 0 ? 22 : 12, i % 3 == 0 ? 1 : 0, Cos(turn) * far, Sin(turn) * far - 10 * u * u, 1 - u * u, turn + 180 + 220 * u * (i % 2 == 0 ? 1 : -1), true);
                    }
                    ChronoGreatHand(o, ChronoSand, Cos(minute) * 30 * Out(u), Sin(minute) * 30 * Out(u), minute - 150 * u, R * 0.8f, 1 - u, true);
                    ChronoGreatHand(o, ChronoHeld, Cos(hour) * 26 * Out(u), Sin(hour) * 26 * Out(u), hour + 170 * u, R * 0.5f, 1 - u, true);
                }
                if (In(t, shut, shut + 0.42f))
                    for (int i = 0; i < 10; i++)
                    {
                        // The moment itself is what breaks: cracks white through the middle, then the colours of what comes back.
                        float turn = i * 36 + 14 * Rnd(seed, i, 105), length = R * (0.75f + 0.4f * Rnd(seed, i, 106)) * Out(U(t, shut, shut + 0.08f)), a = 1 - U(t, shut + 0.16f, shut + 0.42f);
                        ChronoLine(o, t < shut + 0.08f ? ChronoGrey : i % 2 == 0 ? ChronoHeld : ChronoSand, Cos(turn) * 8, Sin(turn) * 8, Cos(turn) * length, Sin(turn) * length, t < shut + 0.1f ? 3 : 1, a);
                    }
                if (In(t, shut, shut + 0.16f)) Put(o, FxShape.Glint, ChronoSand, t < shut + 0.06f ? 47 : 27, 2, 0, Body, 1 - U(t, shut + 0.07f, shut + 0.16f));
                FxLayers.Shock(o, ChronoSand, t, shut, 86, 0, 0, 0.45f, true);
                Ring(o, ChronoHeld, t, shut + 0.08f, 124, 3, 0.22f, 0.5f, 0, 0, true);
                Fly(o, FxShape.Shard, ChronoHeld, 12, 2, 14, t, shut, 0.7f, 12, 104, seed, 18, 0, 0, 4, true);
                FxLayers.Embers(o, ChronoSand, 16, t, shut, 58, seed, 0, 4, 360, 0, 0.6f);
                // Afterwards: sand coming down everywhere, and a pale face whose hand starts to go again, tick by tick.
                ChronoFall(o, ChronoSand, 30, t, shut + 0.5f, end, 92, 46, seed + 3, 0, -4, 0.1f);
                float back = U(t, shut + 0.6f, shut + 0.9f) * (1 - U(t, end - 0.45f, end));
                if (back > 0)
                {
                    float beat = ChronoTicks(t - shut - 0.75f, 0.3f);
                    ChronoDial(o, 0, 0, 40, ChronoTop - 5 * beat, ChronoTop - 30 * beat, 0.85f * back, ChronoSand, ChronoDawn, 12, (int)beat, t > end - 0.45f ? 0.3f : 0);
                    float since = t - shut - 0.75f - 0.3f * (int)Math.Max(0, (t - shut - 0.75f) / 0.3f);
                    if (t > shut + 1 && since < 0.24f) Put(o, FxShape.Edge, ChronoSand, SkillFxArt.Even(80 + 40 * Out(since / 0.24f)), 1, 0, 0, 0.7f * back * (1 - since / 0.24f), 0, true);
                }
            }
            if (t < stop) FxLayers.Light(o, ChronoSand, 70, 0.3f + 0.25f * ticks / 2);
            else if (held) FxLayers.Light(o, ChronoGrey, 120, t < stop + 0.1f ? 1 : 0.5f);
            else FxLayers.Light(o, ChronoSand, 120, 0.95f * (1 - U(t, shut + 0.1f, shut + 1.2f)) + 0.2f * (1 - U(t, end - 0.6f, end)));
            return end;
        }

        // 42, 회귀. The clock is dragged back: a notch, a notch, a notch, and then it runs. Everything that was comes home the
        // wrong way round, sand and bodies both, into one small face at the breast. A breath in which nothing is. Then it is
        // given out to all of them, a morning opening on the floor, and the clock goes on from there the right way.
        static float ChronoRegress(in FxContext c, float t, List<FxStamp> o)
        {
            const float race = 0.56f, home = 1.28f, give = 1.74f, end = 4f, R = 80;
            int seed = c.Seed;
            Darken(o, FxRamp.Night, t, 0, 0.35f, give, 0.5f, 128, 0.74f);
            float notches = ChronoSnap(t, 0.08f) + ChronoSnap(t, 0.26f) + ChronoSnap(t, 0.44f), run = U(t, race, home);
            float back = 30 * notches + 1440 * run * run * (1.6f - 0.6f * run);
            if (t < home + 0.12f)
            {
                float opened = Out(U(t, 0, 0.12f)), gone = U(t, home - 0.12f, home + 0.12f), D = R * opened * (1 - 0.75f * gone * gone), minute = ChronoTop + back, hour = ChronoTop - 150 + back / 6;
                ChronoDial(o, 0, Body * gone, D, 0, 0, 1, ChronoSand, ChronoHeld, 12, 7 - ((int)(back / 15) & 7), 0, true, 3, false);
                ChronoGreatHand(o, ChronoSand, 0, Body * gone, minute, D * 0.86f, 1, true);
                ChronoGreatHand(o, ChronoHeld, 0, Body * gone, hour, D * 0.52f, 1, true);
                // The faster it runs back, the longer the trail of hands on the side it came from.
                int trail = t < race ? 2 : 3 + (int)(5 * run);
                for (int k = 1; k <= trail; k++) ChronoHand(o, k % 2 == 0 ? ChronoHeld : ChronoSand, 0, Body * gone, minute - (t < race ? 11 : 9 + 9 * run) * k, D * 0.84f, 0.65f * (1 - (k - 1f) / trail), 1, true);
            }
            // With each notch, and then ever closer together, a ring closes on them.
            for (int k = 0; k < 9; k++)
            {
                float at = k < 3 ? 0.08f + 0.18f * k : race + (home - race) * (1 - (float)Math.Pow(1 - (k - 3) / 6f, 1.5));
                if (!In(t, at, at + 0.26f)) continue;
                float u = U(t, at, at + 0.26f);
                Put(o, FxShape.Edge, k % 2 == 0 ? ChronoSand : ChronoHeld, SkillFxArt.Even(2 * (96 - 84 * u * u)), k < 3 ? 1 : 2, 0, Body * u, 0.3f + 0.7f * u, 0, true);
            }
            ChronoHome(o, ChronoSand, 46, t, 0.1f, home + 0.02f, 116, 5, seed, 0, Body, 200, 10);
            ChronoHome(o, ChronoHeld, 20, t, race, home + 0.02f, 104, 5, seed + 7, 0, Body, 230, 12);
            // The bodies they were, from all round, each a little nearer the one they are.
            for (int k = 0; k < 8; k++)
            {
                float start = 0.3f + 0.085f * k, u = U(t, start, start + 0.38f);
                if (u <= 0 || u >= 1) continue;
                float turn = 25 + 135 * k + 70 * u, far = 62 * (1 - u * u);
                ChronoShade(o, k % 2 == 0 ? ChronoHeld : ChronoSand, Cos(turn) * far, Sin(turn) * far * 0.7f, 0.25f + 0.5f * u);
            }
            // All of it in the hands: one small bright face, and it beats once.
            if (In(t, home - 0.02f, give + 0.02f))
            {
                float beat = 1 + 0.25f * (ChronoSnap(t, 1.46f) - U(t, 1.52f, 1.64f)), r = 11 * beat * Out(U(t, home - 0.02f, home + 0.06f));
                ChronoDial(o, 0, Body + 2, r, ChronoTop - 60, ChronoTop, 1, ChronoSand, ChronoHeld, 4, -1, 0, false, 2);
                if (t < home + 0.12f) Put(o, FxShape.Glint, ChronoHeld, t < home + 0.05f ? 31 : 19, 2, 0, Body + 2, 1 - U(t, home + 0.04f, home + 0.12f));
                for (int i = 0; i < 6; i++) Put(o, FxShape.Dot, ChronoSand, 2, 3, Cos(i * 60 + 15) * (r + 5), Body + 2 + Sin(i * 60 + 15) * (r + 5), 0.9f);
                Put(o, FxShape.Edge, ChronoSand, SkillFxArt.Even(150 + 10 * beat), 1, 0, 0, 0.4f, 0, true);
            }
            if (t >= give)
            {
                float u = U(t, give, give + 0.8f), after = U(t, end - 0.7f, end);
                // Twelve hours thrown open at once, long hands and short in turn, no two neighbours alike.
                if (u < 1)
                    for (int i = 0; i < 12; i++)
                    {
                        float turn = ChronoTop - 30 * i, reach = (i % 3 == 0 ? 66 : 40) * Out(U(u, 0, 0.3f)), near = 14 + 34 * Out(u);
                        Put(o, FxShape.Shard, i % 3 == 0 ? ChronoSand : i % 2 == 0 ? ChronoHeld : ChronoDawn, Math.Max(6, SkillFxArt.Even(reach * (1 - 0.4f * u))), 1, Cos(turn) * (near + reach / 2), Sin(turn) * (near + reach / 2), 1 - u * u, turn, i % 3 != 0);
                    }
                if (In(t, give, give + 0.17f)) Put(o, FxShape.Glint, ChronoSand, t < give + 0.06f ? 49 : 29, 2, 0, Body, 1 - U(t, give + 0.07f, give + 0.17f));
                Sweep(o, ChronoSand, t, give, 0.4f, 72, 200, 0, 0, 20, true, 0.85f);
                Sweep(o, ChronoHeld, t, give + 0.06f, 0.42f, 56, 200, 0, 0, 200, true, 0.8f);
                FxLayers.Shock(o, ChronoSand, t, give, 88, 0, 0, 0.45f, true);
                Ring(o, ChronoHeld, t, give + 0.08f, 122, 3, 0.2f, 0.45f, 0, 0, true);
                Ring(o, ChronoDawn, t, give + 0.2f, 126, 2, 0.24f, 0.5f, 0, 0, true);
                FxLayers.Embers(o, ChronoSand, 28, t, give, 60, seed, 0, Body, 360, 0, 0.6f);
                // Given up out of the floor: light rising in ones and twos.
                for (int i = 0; i < 32; i++)
                {
                    float at = give + 0.08f + 1.3f * (i / 32f), v = U(t, at, at + 0.6f), turn = i * 137.5f, far = 92 * (float)Math.Sqrt((i + 0.5f) / 32f);
                    if (v > 0 && v < 1) Put(o, i % 4 == 0 ? FxShape.Glint : FxShape.Streak, i % 3 == 0 ? ChronoHeld : ChronoSand, i % 4 == 0 ? 7 : 12, 1, Cos(turn) * far, Sin(turn) * far * 0.8f + 34 * Out(v), 1 - v * v, i % 4 == 0 ? 0 : 90);
                }
                // And the clock goes on, the right way round.
                float shown = Out(U(t, give + 0.1f, give + 0.4f)), ticks = ChronoTicks(t - give - 0.5f, 0.26f);
                ChronoDial(o, 0, 0, R * shown, ChronoTop - 60 - 5 * ticks, ChronoTop - 30 * ticks, 0.95f, ChronoSand, ChronoDawn, 12, (int)ticks, after, true, 2);
                float since = t - give - 0.5f - 0.26f * (int)Math.Max(0, (t - give - 0.5f) / 0.26f);
                if (In(t, give + 0.76f, end - 0.5f) && since < 0.22f) Put(o, FxShape.Edge, ChronoDawn, SkillFxArt.Even(2 * R * (1 + 0.2f * Out(since / 0.22f))), 1, 0, 0, 0.7f * (1 - since / 0.22f), 0, true);
                Float(o, FxShape.Dot, ChronoSand, 2, 3, 16, t, give + 0.6f, end + 0.2f, 84, 30, seed + 5, 0, 0);
            }
            if (t < give) FxLayers.Light(o, t < home ? ChronoSand : ChronoHeld, t < home ? 70 : 46, t < home ? 0.3f + 0.4f * run : 0.8f, 0, Body);
            else FxLayers.Light(o, ChronoSand, 124, 1 - 0.6f * U(t, give + 0.1f, give + 0.8f) - 0.4f * U(t, end - 0.8f, end));
            return end;
        }

        // Where the skill lands: a field's own place, the one grown old, either end of a leap, each of those put back.
        static float ChronoHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                // The hand of the clock sticks in them, and a face closes round it whose ticks come slower and slower.
                case "time_bolt":
                {
                    float slow = 90 * ChronoSnap(t, 0.06f) + 60 * ChronoSnap(t, 0.18f) + 30 * ChronoSnap(t, 0.34f), worn = U(t, 0.44f, 0.62f);
                    ChronoDial(o, 0, Body, 13 * (1.35f - 0.35f * Out(U(t, 0, 0.1f))), face + 180, face + 180 - slow, 1, ChronoSand, ChronoHeld, 4, -1, worn, false, 2);
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, ChronoSand, t < 0.05f ? 17 : 9, 2, 0, Body, 1 - U(t, 0.05f, 0.12f));
                    Ring(o, ChronoHeld, t, 0, 18, 1, 0.1f, 0.26f, 0, Body);
                    FxLayers.Embers(o, ChronoSand, 7, t, 0, 15, seed, 0, Body, 130, face, 0.3f);
                    ChronoFall(o, ChronoSand, 6, t, 0.1f, 0.62f, 9, 14, seed, 0, 0, 0.09f);
                    if (In(t, 0, 0.25f)) FxLayers.Light(o, ChronoSand, 22, 0.6f * (1 - U(t, 0, 0.25f)), 0, Body);
                    return 0.64f;
                }
                // The coin lands and is as wide as the field: its hand flies round, and drags, and all but stands.
                case "slow_field":
                {
                    float R = c.Radius < 10 ? 48 : c.Radius, grown = 0.25f + 0.75f * Out(U(t, 0.02f, 0.2f)), slow = Out(U(t, 0, 0.8f)), worn = U(t, 0.8f, 1f);
                    float minute = ChronoTop - 30 * (float)Math.Floor(17 * slow);
                    ChronoDial(o, 0, 0, R * grown, ChronoTop - 40 * slow, minute, 1, ChronoSand, ChronoDawn, 12, (int)(10 * slow), worn, true, 2);
                    for (int k = 1; k <= 3; k++) ChronoHand(o, ChronoSand, 0, 0, minute + 15 * k, R * 0.84f * grown, (0.6f - 0.15f * k) * (1 - U(t, 0.2f, 0.45f)), 1, true);
                    ChronoFall(o, ChronoSand, 12, t, 0.08f, 1f, R * 0.8f, 26, seed, 0, 0, 0.12f);
                    Ring(o, ChronoSand, t, 0.02f, R, 2, 0.14f, 0.34f, 0, 0, true);
                    if (In(t, 0, 0.13f)) Put(o, FxShape.Glint, ChronoSand, t < 0.05f ? 19 : 11, 2, 0, 2, 1 - U(t, 0.05f, 0.13f));
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, ChronoSand, R, 0.55f * (1 - U(t, 0.2f, 0.7f)));
                    return 1.02f;
                }
                case "stasis":
                    ChronoFall(o, ChronoHeld, 6, t, 0, 0.7f, 26, 24, seed, 0, 0);
                    Ring(o, ChronoHeld, t, 0, 20, 1, 0.1f, 0.3f, 0, 0, true);
                    return 0.7f;
                // Both ends of the skip: a slit of light where a body was a moment ago, or is from now.
                case "time_leap":
                {
                    if (In(t, 0, 0.26f))
                    {
                        float u = U(t, 0, 0.26f);
                        for (int k = -1; k <= 1; k++) ChronoLine(o, k == 0 ? ChronoSand : ChronoHeld, k * 7 * Out(u), Body - 14 + Math.Abs(k) * 5, k * 7 * Out(u), Body + 20 - Math.Abs(k) * 5, k == 0 && u < 0.5f ? 3 : 1, 1 - u);
                    }
                    ChronoDial(o, 0, 0, 17, ChronoTop, ChronoTop - 90 * ChronoSnap(t, 0.12f), 0.9f, ChronoHeld, ChronoSand, 4, -1, U(t, 0.24f, 0.5f), true, 1);
                    FxLayers.Embers(o, ChronoSand, 6, t, 0, 10, seed, 0, Body);
                    return 0.5f;
                }
                case "aging": return ChronoYears(t, seed, o);
                case "haste_field":
                    Float(o, FxShape.Dot, ChronoSand, 2, 3, 8, t, 0, 0.8f, 40, 24, seed, 0, 0);
                    Ring(o, ChronoSand, t, 0, 18, 1, 0.1f, 0.3f, 0, 0, true);
                    return 0.8f;
                case "time_stop":
                    Ring(o, ChronoSand, t, 0.05f, 20, 1, 0.12f, 0.4f, 0, 0, true);
                    ChronoFall(o, ChronoSand, 4, t, 0, 0.6f, 14, 20, seed, 0, 0);
                    return 0.6f;
                // Each of them has a small face of their own under the feet, wound back while they wait, and given back with the rest.
                case "regression":
                {
                    const float give = 1.74f;
                    if (t < give)
                    {
                        float back = 30 * ChronoTicks(t, 0.18f);
                        ChronoDial(o, 0, 0, 18 * Out(U(t, 0, 0.1f)), ChronoTop + back / 4, ChronoTop + back, 0.9f, ChronoHeld, ChronoSand, 4, -1, 0, true, 1);
                        if (t < 1.3f) ChronoHome(o, ChronoSand, 8, t, 0, 1.3f, 34, 4, seed, 0, Body, 120, 6);
                    }
                    else
                    {
                        float u = U(t, give, 2.3f);
                        ChronoDial(o, 0, 0, 18 + 8 * Out(u), ChronoTop - 30, ChronoTop - 360 * Out(u), 1, ChronoSand, ChronoHeld, 4, -1, Math.Max(0.01f, u), true, 2);
                        for (int i = 0; i < 6; i++) Put(o, FxShape.Streak, i % 2 == 0 ? ChronoSand : ChronoHeld, 12, 1, Cos(i * 60) * 9, Sin(i * 60) * 4 + 4 + 30 * Out(U(u, 0.04f * i, 0.8f)), 1 - u * u, 90);
                        if (t < give + 0.13f) Put(o, FxShape.Glint, ChronoSand, t < give + 0.05f ? 17 : 11, 2, 0, Body, 1 - U(t, give + 0.05f, give + 0.13f));
                    }
                    return 2.3f;
                }
                default: return -1;
            }
        }

        // 노화 on the one it takes: an hourglass over their head is turned over, the sand runs, the clock under them flies
        // through its years, and what falls on them is dust. When the last grain is down the glass cracks.
        static float ChronoYears(float t, int seed, List<FxStamp> o)
        {
            const float turned = 0.3f, dry = 0.78f, end = 1.4f, cy = Body + 38;
            float run = U(t, turned + 0.02f, dry), angle = 180 * (1 - ChronoSnap(Math.Min(t, 0.26f), 0.2f)), worn = U(t, dry + 0.05f, 1.12f);
            if (t < 0.2f) angle = 180 - 14 * U(t, 0.1f, 0.2f) * -1;
            float grown = Out(U(t, 0, 0.08f));
            if (t < dry + 0.05f)
                ChronoGlass(o, 0, cy, 25 * grown, 36 * grown, angle, t < turned ? 0 : run, 1, ChronoSand, ChronoHeld, ChronoSand, In(t, turned, dry));
            else if (worn < 1)
            {
                for (int i = 0; i < 12; i++)
                {
                    float turn = i * 30 + 20 * Rnd(seed, i, 111), far = 6 + 20 * Out(worn) * (0.6f + 0.4f * Rnd(seed, i, 112));
                    Put(o, FxShape.Shard, i % 3 == 0 ? ChronoSand : ChronoHeld, i % 3 == 0 ? 11 : 8, i % 3 == 0 ? 0 : 2, Cos(turn) * far, cy + Sin(turn) * far * 1.2f - 22 * worn * worn, 1 - worn, turn + 160 * worn);
                }
            }
            if (In(t, dry + 0.03f, dry + 0.15f)) Put(o, FxShape.Glint, ChronoHeld, t < dry + 0.08f ? 23 : 13, 2, 0, cy, 1 - U(t, dry + 0.08f, dry + 0.15f));
            // The years under them: the short hand goes as fast as the long one should.
            if (t < 1.25f)
            {
                float fly = U(t, turned, dry), gone = U(t, 0.95f, 1.25f), minute = ChronoTop - 30 * (float)Math.Floor(60 * fly * fly * (3 - 2 * fly));
                bool old = t >= dry;
                ChronoDial(o, 0, 0, 28 * Out(U(t, 0, 0.12f)), ChronoTop - 300 * fly, minute, 1, old ? ChronoGrey : ChronoSand, old ? ChronoGrey : ChronoHeld, 12, (int)(20 * fly), gone);
                for (int k = 1; k <= 3 && In(t, turned, dry); k++) ChronoHand(o, ChronoSand, 0, 0, minute + 16 * k, 24, 0.6f - 0.15f * k, 1, true);
            }
            ChronoFall(o, ChronoSand, 10, t, turned, dry + 0.2f, 8, 26, seed, 0, 4, 0.05f);
            // Dust: they are older by all of that.
            Puffs(o, FxRamp.Dust, 6, t, dry, end, 4, 24, seed, 9, 0.6f, 0, 4, 12);
            Ring(o, ChronoGrey, t, dry, 30, 2, 0.12f, 0.36f, 0, 0, true);
            ChronoFall(o, ChronoGrey, 10, t, dry, end, 16, 24, seed + 9, 0, 0, 0.09f);
            if (t < 1.1f) FxLayers.Light(o, ChronoHeld, 40, 0.6f * (1 - U(t, dry, 1.1f)), 0, Body + 12);
            return end;
        }

        // A clock's long hand flown off its face, the hub's ring still on its butt, ticking as it goes.
        static float ChronoShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "time_bolt") return -1;
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            float tick = 45 * ChronoTicks(Frac(t / 0.8f) * 0.8f, 0.1f);
            Put(o, FxShape.Spear, ChronoHeld, 22, 1, -dx * 16, -dy * 16, 0.55f, face);
            Put(o, FxShape.Spear, ChronoSand, 22, 1, -dx * 8, -dy * 8, 0.8f, face);
            Put(o, FxShape.Grains, ChronoSand, 20, (int)(t * 12) & 3, -dx * 20, -dy * 20, 0.9f, face);
            Put(o, FxShape.Edge, ChronoSand, 12, 2, -dx * 7, -dy * 7);
            for (int i = 0; i < 4; i++) Put(o, FxShape.Dot, ChronoSand, 1, 3, -dx * 7 + Cos(i * 90 - tick) * 8, -dy * 7 + Sin(i * 90 - tick) * 8);
            ChronoHand(o, ChronoDawn, -dx * 7, -dy * 7, face - tick, 8);
            Put(o, FxShape.Spear, ChronoSand, 24, 0, dx * 5, dy * 5, 1, face);
            FxLayers.Light(o, ChronoSand, 22, 0.5f);
            return 0;
        }

        // 잔상 worn: a small face at the feet, and beside it, now on one hand and now on the other, the body of a moment ago.
        static float ChronoLoop(string skill, float t, List<FxStamp> o)
        {
            if (skill != "afterimage") return -1;
            const float per = 0.5f;
            int beat = (int)(t / per);
            float since = t - beat * per, side = (beat & 1) == 0 ? 1 : -1, tick = 30 * ChronoTicks(t, per);
            Put(o, FxShape.Edge, ChronoSand, 26, 1, 0, 0, 0.75f, 0, true);
            for (int i = 0; i < 4; i++) Put(o, FxShape.Dot, ChronoSand, 2, 3, Cos(i * 90) * 13, Sin(i * 90) * 13, 0.8f, 0, true);
            ChronoHand(o, ChronoSand, 0, 0, ChronoTop - tick, 12, 0.85f, 0, true);
            ChronoHand(o, ChronoDawn, 0, 0, ChronoTop + 120 - tick / 4, 8, 0.85f, 0, true);
            Put(o, FxShape.Ghost, side > 0 ? ChronoSand : ChronoDawn, 1, 0, side * (4 + 6 * Out(U(since, 0, 0.16f))), 0, 0.8f * (1 - U(since, 0.1f, per)), 0, true);
            return 0;
        }
    }
}
