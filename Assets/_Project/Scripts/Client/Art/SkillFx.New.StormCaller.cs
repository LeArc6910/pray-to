using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The storm caller's effects (Docs/PlayerMotion.md 3 and 4). Everything is a line that breaks: bolts with branches,
    // rings with teeth, all redrawn every 1/25 s and never lit evenly (on, off, on again). What a bolt leaves is its
    // own path in violet, standing still and falling to pieces. Nothing here is round and smooth, and nothing is faceted
    // or stands about like the cryomancer's ice.
    static partial class SkillFx
    {
        static partial void StormCallerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = StormCallerCast(skill, c, t, o); break;
                case FxProgram.Hit: life = StormCallerHit(skill, c, t, o); break;
                case FxProgram.Shot: life = StormCallerShot(skill, c, t, o); break;
                case FxProgram.Loop: life = StormCallerLoop(skill, c, t, o); break;
            }
        }

        // ---- what the storm is made of ----

        static (float X, float Y) StormCallerHand(string pose, in FxContext c, HeroArt.StormCallerHold hold)
        {
            var (x, y) = HeroArt.StormCallerAt(pose, c.Dir, hold);
            return (x, y - c.Lift);
        }

        // Which 1/25 s it is: what a line is redrawn on.
        static int StormCallerTick(float t) => (int)Math.Floor(t * 25);

        // A bolt's light over its life: on, a blink off, on, off, and a last one thin.
        static float StormCallerBlink(float t) => t < 0 ? 0 : t < 0.07f ? 1 : t < 0.09f ? 0 : t < 0.15f ? 1 : t < 0.18f ? 0 : t < 0.22f ? 0.75f : 0;

        // A bolt that lies on the floor: under whoever stands on it.
        static void StormCallerWire(List<FxStamp> o, float t, float x0, float y0, float x1, float y1, int seed, bool thick, float alpha, bool halo)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 4) return;
            int kind = (int)((uint)(seed * 7 + StormCallerTick(t)) % 6);
            Put(o, FxShape.Bolt, FxRamp.Bolt, SkillFxArt.Step4(length), kind + (thick ? 8 : 0) + (halo ? 16 : 0), (x0 + x1) / 2, (y0 + y1) / 2, alpha, (float)Math.Atan2(dy, dx) * Deg, true);
        }

        // Where a bolt was, in violet: the one shape, not redrawn. It goes in pieces (the dashes), not by fading alone.
        static void StormCallerTrace(List<FxStamp> o, float t, float from, float life, float x0, float y0, float x1, float y1, int seed, bool ground = false)
        {
            if (!In(t, from, from + life)) return;
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy), u = (t - from) / life;
            if (length < 6) return;
            float turn = (float)Math.Atan2(dy, dx) * Deg, x = (x0 + x1) / 2, y = (y0 + y1) / 2;
            if (u < 0.5f) Put(o, FxShape.Bolt, FxRamp.Violet, SkillFxArt.Step4(length), (int)((uint)(seed * 7) % 6), x, y, 0.95f - 0.5f * u, turn, ground);
            else Put(o, FxShape.Tether, FxRamp.Violet, SkillFxArt.Step4(length), (int)(t * 12) & 3, x, y, 0.9f * (1 - (u - 0.5f) / 0.5f), turn, ground);
        }

        // A bolt with two branches that leave it part way: the middle knocked aside, so it is bent however long it is.
        static void StormCallerFork(List<FxStamp> o, float t, float from, float x, float y, float angle, float length, int seed, bool thick = false, float hold = 0)
        {
            float age = t - from;
            if (age < 0) return;
            // Held: it keeps coming back, unevenly, for as long as that.
            float on = age < hold ? (Rnd(seed, StormCallerTick(t), 201) < 0.72f ? 1 : 0) : StormCallerBlink(age - hold);
            float bend = 26 * (Rnd(seed, 0, 202) < 0.5f ? 1 : -1) * (0.7f + 0.5f * Rnd(seed, 1, 202));
            float half = length * (0.42f + 0.16f * Rnd(seed, 2, 202));
            float mx = x + Cos(angle + bend) * half, my = y + Sin(angle + bend) * half;
            float ex = x + Cos(angle) * length, ey = y + Sin(angle) * length;
            if (on > 0)
            {
                Zap(o, t, x, y, mx, my, seed, thick, on, halo: true);
                Zap(o, t, mx, my, ex, ey, seed + 3, false, on, halo: thick);
                float side = angle + bend * 2.2f;
                Zap(o, t, mx, my, mx + Cos(side) * length * 0.34f, my + Sin(side) * length * 0.34f, seed + 5, false, 0.9f * on, FxRamp.Violet);
            }
            StormCallerTrace(o, t, from + hold + 0.1f, 0.34f, mx, my, ex, ey, seed + 3);
        }

        // A bolt out of the sky onto a point: a thick trunk in two lengths with a branch off its bend, then the path it
        // took left standing.
        static void StormCallerSky(List<FxStamp> o, float t, float from, float x, float y, float height, int seed, bool great = false)
        {
            float age = t - from;
            if (!In(age, 0, 0.62f)) return;
            float lean = (Rnd(seed, 0, 203) - 0.5f) * height * 0.5f, kink = (Rnd(seed, 1, 203) - 0.5f) * height * 0.34f;
            float mx = x + kink, my = y + height * 0.44f, tx = x + lean, ty = y + height;
            float on = StormCallerBlink(age);
            if (on > 0)
            {
                Zap(o, t, tx, ty, mx, my, seed, on > 0.8f, on, halo: true);
                Zap(o, t, mx, my, x, y, seed + 1, on > 0.8f, on, halo: true);
                float side = lean > kink ? -1 : 1;
                Zap(o, t, mx, my, mx + side * height * 0.24f, my - height * 0.2f, seed + 2, false, on, FxRamp.Violet);
                if (great)
                {
                    Zap(o, t, tx + 5, ty, mx - 3, my, seed + 4, true, on, halo: true);
                    Zap(o, t, mx - 4, my, x + 2, y, seed + 5, true, on, halo: true);
                    Zap(o, t, tx, ty - height * 0.2f, tx - side * height * 0.3f, ty - height * 0.5f, seed + 6, false, on, FxRamp.Violet);
                }
            }
            StormCallerTrace(o, t, from + 0.16f, 0.4f, tx, ty, mx, my, seed);
            StormCallerTrace(o, t, from + 0.12f, 0.46f, mx, my, x, y, seed + 1);
        }

        // A ring with teeth: a line run zigzag round, in and out, new every 1/25 s. It opens fast, then loses its
        // lengths one by one.
        static void StormCallerSaw(List<FxStamp> o, float t, float from, float R, float life, int teeth, int seed, float cx = 0, float cy = 0, FxRamp ramp = FxRamp.Bolt,
            bool thick = false, float grow = 0.1f, float bite = 0.2f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, r = R * (0.25f + 0.75f * Out(U(t, from, from + grow)));
            int tick = StormCallerTick(t), points = teeth * 2;
            float turn = tick * 37 % 90;
            (float X, float Y) At(int i)
            {
                int k = i % points;
                float reach = r * ((k & 1) == 0 ? 1 : 1 - bite) * (1 - 0.06f * Rnd(seed + tick, k, 204)), angle = turn + (k + 0.5f * Rnd(seed + tick, k, 205)) / points * 360;
                return (cx + Cos(angle) * reach, cy + Sin(angle) * reach);
            }
            for (int i = 0; i < points; i++)
            {
                // Gaps from the start, more of them as it goes.
                if (Rnd(seed + tick / 2, i, 206) < 0.08f + 1.05f * Math.Max(0, u - 0.35f)) continue;
                var a = At(i);
                var b = At(i + 1);
                Zap(o, t, a.X, a.Y, b.X, b.Y, seed + i, thick && u < 0.4f, 1, ramp);
            }
        }

        // Where a bolt goes in: the flash, its roots running out over the floor, sparks and soot.
        static void StormCallerFoot(List<FxStamp> o, float t, float from, float x, float y, float R, int seed, int roots = 3, int sparks = 5, bool light = true)
        {
            float age = t - from;
            if (age < 0) return;
            if (age < 0.08f) Put(o, FxShape.Glint, FxRamp.Bolt, 2 * (int)(R * 0.45f) + 5, 2, x, y);
            else if (age < 0.18f) Put(o, FxShape.Glint, FxRamp.Violet, 2 * (int)(R * 0.25f) + 5, 1, x, y);
            for (int i = 0; i < roots; i++)
            {
                float angle = (i + 0.7f * Rnd(seed, i, 207)) / roots * 360, on = StormCallerBlink(age - 0.02f * i);
                float far = R * (0.7f + 0.35f * Rnd(seed, i, 208));
                if (on > 0) Put(o, FxShape.Bolt, FxRamp.Bolt, SkillFxArt.Step4(far), ((seed + i + StormCallerTick(t)) & 0x7fffffff) % 6, x + Cos(angle) * far / 2, y + Sin(angle) * far / 2, on, angle, true);
                else StormCallerTrace(o, t, from + 0.2f, 0.3f, x, y, x + Cos(angle) * far, y + Sin(angle) * far, seed + i, true);
            }
            FxLayers.Embers(o, FxRamp.Bolt, sparks, t, from + 0.02f, R * 0.8f, seed, x, y);
            FxLayers.Scorch(o, t, from + 0.03f, from + 0.75f, R * 0.7f, seed, x, y);
            if (light) FxLayers.Light(o, FxRamp.Bolt, R * 2.6f, 0.9f * StormCallerBlink(age), x, y);
        }

        // A thunder drum: a dark violet skin in a gold hoop, a three-comma mark on it turned as it hangs. Struck, the
        // skin is pale and the hoop doubled.
        static void StormCallerDrum(List<FxStamp> o, float x, float y, int size, float turn, bool struck, float alpha = 1)
        {
            Put(o, FxShape.Lump, FxRamp.Violet, size, struck ? 1 << 2 : 4 << 2, x, y, alpha, 0, true);
            Put(o, FxShape.Edge, struck ? FxRamp.Bolt : FxRamp.Gold, SkillFxArt.Even(size + (struck ? 4 : 1)), 2, x, y, alpha, 0, true);
            for (int i = 0; i < 3; i++)
            {
                float angle = turn + i * 120;
                Put(o, FxShape.Dot, struck ? FxRamp.Bolt : FxRamp.Gold, size > 12 ? 3 : 2, struck ? 3 : 2, x + Cos(angle) * size * 0.24f, y + Sin(angle) * size * 0.24f, alpha, 0, true);
            }
        }

        // Where the drums hang: eight on a horseshoe behind the body, open below.
        static (float X, float Y) StormCallerDrumAt(int i, float R, float cx, float cy)
        {
            float angle = 214 - i * 248f / 7;
            return (cx + Cos(angle) * R, cy + Body + 6 + Sin(angle) * R * 0.86f);
        }

        // A bank of storm cloud lying on the floor: lumps that heave, dark, never one flat round.
        static void StormCallerBank(List<FxStamp> o, float t, float from, float until, float R, int count, int size, int seed, float cx, float cy)
        {
            if (!In(t, from, until)) return;
            for (int i = 0; i < count; i++)
            {
                Spot(seed, i, count, R, out float x, out float y);
                float born = from + 0.3f * i / count, gone = until - 0.7f * Rnd(seed, i, 209);
                if (!In(t, born, gone)) continue;
                float open = Out(U(t, born, born + 0.35f)), left = U(gone - t, 0, 0.45f);
                float sway = (float)Math.Sin(t * 1.7f + i * 2.1f) * 3;
                int frame = left < 1 ? 3 + (int)((1 - left) * 2.9f) : 2 + ((i + (int)(t * 2.5f)) & 1);
                Put(o, FxShape.Plume, FxRamp.Smoke, SkillFxArt.Even(size * (0.5f + 0.5f * open) * (0.8f + 0.4f * Rnd(seed, i, 210))), frame, cx + x * open + sway, cy + y * open, 0.7f, 0, true);
            }
        }

        // ---- where a skill is used ----

        static float StormCallerCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), way = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed, tick = StormCallerTick(t);
            switch (skill)
            {
                // The whip's crack: the bolt leaves the stone, and the way the stone came is left hanging.
                case "chain_lightning":
                {
                    var (bx, by) = StormCallerHand("chain_back", c, HeroArt.StormCallerHold.Stone);
                    var (sx, sy) = StormCallerHand("chain", c, HeroArt.StormCallerHold.Stone);
                    float ox = (bx + sx) / 2 - dy * 2, oy = Math.Max(by, sy) + 8;
                    if (In(t, 0, 0.05f)) Zap(o, t, bx, by, ox, oy, seed, ramp: FxRamp.Violet);
                    StormCallerTrace(o, t, 0.03f, 0.26f, bx, by, ox, oy, seed);
                    StormCallerTrace(o, t, 0.05f, 0.3f, ox, oy, sx, sy, seed + 2);
                    if (In(t, 0.05f, 0.12f)) Put(o, FxShape.Glint, FxRamp.Bolt, 17, 2, sx, sy);
                    else if (In(t, 0.12f, 0.22f)) Put(o, FxShape.Glint, FxRamp.Violet, 9, 1, sx, sy);
                    StormCallerFork(o, t, 0.05f, sx, sy, way + 24, 24, seed + 4);
                    StormCallerFork(o, t, 0.07f, sx, sy, way - 30, 20, seed + 9);
                    StormCallerSaw(o, t, 0.06f, 9, 0.16f, 4, seed, sx, sy);
                    FxLayers.Embers(o, FxRamp.Bolt, 7, t, 0.06f, 20, seed, sx, sy, 110, way);
                    FxLayers.Light(o, FxRamp.Bolt, 38, 0.9f * StormCallerBlink(t - 0.05f), sx, sy);
                    return 0.62f;
                }

                // Rubbed up the staff and off its end: the charge jumps from the body to the floor all round, and its
                // signs come in to stay.
                case "static_charge":
                {
                    var (sx, sy) = StormCallerHand("charge_up", c, HeroArt.StormCallerHold.Stone);
                    if (t < 0.1f)
                    {
                        float up = t / 0.1f * sy;
                        Zap(o, t, sx - 3, up - 6, sx + 3, up + 3, seed);
                        Zap(o, t, sx + 3, up - 9, sx - 2, up - 1, seed + 2, ramp: FxRamp.Violet);
                        Put(o, FxShape.Glint, FxRamp.Bolt, 7, 1, sx, up);
                    }
                    if (In(t, 0.09f, 0.16f)) Put(o, FxShape.Glint, FxRamp.Bolt, 15, 2, sx, sy);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.09f + 0.045f * i, angle = i * 137 + Rnd(seed, i, 211) * 40, on = StormCallerBlink(t - at);
                        float ex = Cos(angle) * 21, ey = Sin(angle) * 14 + 1;
                        if (on > 0) Zap(o, t, Cos(angle) * 4, Body + 2, ex, ey, seed + i, false, on, halo: true);
                        if (In(t, at + 0.02f, at + 0.1f)) Put(o, FxShape.Glint, FxRamp.Violet, 5, 1, ex, ey);
                    }
                    if (In(t, 0.14f, 0.8f))
                    {
                        float u = U(t, 0.14f, 0.7f);
                        for (int i = 0; i < 5; i++)
                        {
                            float angle = i * 72 + 200 * u, far = 26 - 14 * Out(u);
                            Put(o, FxShape.Plus, i % 2 == 0 ? FxRamp.Bolt : FxRamp.Violet, i % 2 == 0 ? 5 : 3, 0, Cos(angle) * far, Body + 2 + Sin(angle) * far * 0.7f, t > 0.68f ? 0.5f : 1);
                        }
                    }
                    FxLayers.Light(o, FxRamp.Bolt, 34, 0.8f * StormCallerBlink(t - 0.09f), 0, Body);
                    return 0.8f;
                }

                // They were a bolt: where they left, the crooked way between, and where it comes out of the floor.
                case "lightning_leap":
                {
                    float L = c.Length, sx = -dx * L, sy = -dy * L, nx = -dy, ny = dx, r = R > 0 ? R : 26;
                    float bend = Math.Min(14, L * 0.24f);
                    float ax = sx + dx * L * 0.33f + nx * bend, ay = sy + dy * L * 0.33f + ny * bend + 5;
                    float bx = sx + dx * L * 0.68f - nx * bend, by = sy + dy * L * 0.68f - ny * bend + 5;
                    float on = StormCallerBlink(t);
                    if (on > 0)
                    {
                        Zap(o, t, sx, sy + Body, ax, ay, seed, on > 0.8f, on, halo: true);
                        Zap(o, t, ax, ay, bx, by, seed + 1, on > 0.8f, on, halo: true);
                        Zap(o, t, bx, by, 0, 4, seed + 2, on > 0.8f, on, halo: true);
                        Zap(o, t, ax, ay, ax + nx * 14, ay + ny * 14, seed + 3, false, on, FxRamp.Violet);
                        Zap(o, t, bx, by, bx - nx * 14, by - ny * 14, seed + 4, false, on, FxRamp.Violet);
                    }
                    StormCallerTrace(o, t, 0.14f, 0.5f, sx, sy + Body, ax, ay, seed);
                    StormCallerTrace(o, t, 0.18f, 0.5f, ax, ay, bx, by, seed + 1);
                    StormCallerTrace(o, t, 0.22f, 0.5f, bx, by, 0, 4, seed + 2);
                    if (t < 0.2f) Put(o, FxShape.Ghost, FxRamp.Violet, 1, 0, sx, sy, 0.6f * (1 - t / 0.2f));
                    StormCallerSaw(o, t, 0, r, 0.26f, 5, seed + 5, sx, sy, FxRamp.Violet);
                    StormCallerFoot(o, t, 0.04f, 0, 0, r, seed + 6, 3, 6);
                    StormCallerSaw(o, t, 0.05f, r, 0.3f, 6, seed + 7);
                    return 0.76f;
                }

                // Two hands and the noise between them: the ring has teeth, and roots run out under it to its edge.
                case "thunderclap":
                {
                    var (hx, hy) = StormCallerHand("clap", c, HeroArt.StormCallerHold.Both);
                    if (t < 0.06f)
                    {
                        // What stood between the open arms, drawn shut.
                        float open = 13 * (1 - t / 0.06f);
                        Zap(o, t, hx + dy * open, hy - dx * open, hx - dy * open, hy + dx * open, seed, halo: true);
                    }
                    if (In(t, 0.06f, 0.14f)) Put(o, FxShape.Glint, FxRamp.Bolt, 25, 2, hx, hy);
                    else if (In(t, 0.14f, 0.26f)) Put(o, FxShape.Glint, FxRamp.Violet, 13, 1, hx, hy);
                    FxLayers.Shock(o, FxRamp.Violet, t, 0.07f, R / 1.3f, 0, 0, 0.3f, true);
                    StormCallerSaw(o, t, 0.07f, R, 0.32f, 8, seed, thick: true);
                    StormCallerSaw(o, t, 0.17f, R * 0.62f, 0.24f, 5, seed + 3, ramp: FxRamp.Violet);
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = i * 60 + 24 * Rnd(seed, i, 212), age = t - 0.07f - 0.012f * i, on = StormCallerBlink(age);
                        float x = Cos(angle) * R * 0.92f, y = Sin(angle) * R * 0.92f;
                        if (on > 0) StormCallerWire(o, t, Cos(angle) * 6, Sin(angle) * 6 - c.Lift * 0.5f, x, y, seed + i, i % 2 == 0 && on > 0.8f, on, i % 2 == 0);
                        StormCallerTrace(o, t, 0.24f + 0.02f * i, 0.42f, Cos(angle) * 6, Sin(angle) * 6 - c.Lift * 0.5f, x, y, seed + i, true);
                    }
                    FxLayers.Embers(o, FxRamp.Bolt, 8, t, 0.08f, R * 0.8f, seed);
                    FxLayers.Light(o, FxRamp.Bolt, R * 2, StormCallerBlink(t - 0.06f), hx, hy);
                    return 0.8f;
                }

                // The lever down: the current goes out along the floor by five crooked wires, a joint at a time, and
                // each joint blows; a moment later it all surges once more.
                case "overload":
                {
                    var (up, vp) = StormCallerHand("overload_high", c, HeroArt.StormCallerHold.Left);
                    var (hx, hy) = StormCallerHand("overload", c, HeroArt.StormCallerHold.Left);
                    float r = Math.Min(R, 104);
                    if (t < 0.12f) Zap(o, t, up, vp + 4, hx, hy, seed, true, halo: true);
                    StormCallerTrace(o, t, 0.12f, 0.34f, up, vp + 4, hx, hy, seed);
                    if (In(t, 0.06f, 0.14f)) Put(o, FxShape.Glint, FxRamp.Bolt, 17, 2, hx, hy);
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i * 72 + 30 * Rnd(seed, i, 213), px = 0, py = -c.Lift;
                        for (int k = 1; k <= 3; k++)
                        {
                            float turn = angle + ((k & 1) == 0 ? -1 : 1) * (12 + 14 * Rnd(seed, i * 4 + k, 214)), far = r * (k == 1 ? 0.32f : k == 2 ? 0.64f : 0.96f);
                            float x = Cos(turn) * far, y = Sin(turn) * far, born = 0.07f + 0.045f * (k - 1) + 0.012f * i;
                            float on = Math.Max(StormCallerBlink(t - born), 0.9f * StormCallerBlink(t - 0.42f - 0.03f * k));
                            if (on > 0) StormCallerWire(o, t, px, py, x, y, seed + i * 5 + k, k == 1 && on > 0.95f, on, k < 3);
                            else if (k != 2) StormCallerTrace(o, t, 0.62f, 0.36f, px, py, x, y, seed + i * 5 + k, true);
                            if (In(t, born + 0.03f, born + 0.11f)) Put(o, FxShape.Glint, FxRamp.Bolt, 5 + 4 * k, 2, x, y);
                            else if (In(t, 0.44f + 0.03f * k, 0.53f + 0.03f * k)) Put(o, FxShape.Glint, FxRamp.Violet, 7 + 2 * k, 1, x, y);
                            px = x; py = y;
                        }
                    }
                    StormCallerSaw(o, t, 0.2f, r, 0.26f, 9, seed + 40, ramp: FxRamp.Violet, grow: 0.14f, bite: 0.1f);
                    FxLayers.Embers(o, FxRamp.Bolt, 6, t, 0.08f, 24, seed, hx, hy);
                    FxLayers.Scorch(o, t, 0.1f, 1.1f, 20, seed, 0, -c.Lift);
                    FxLayers.Light(o, FxRamp.Bolt, 70, 0.9f * Math.Max(StormCallerBlink(t - 0.07f), 0.7f * StormCallerBlink(t - 0.45f)), 0, 0);
                    return 1.1f;
                }

                // Wound up between the palm and the stone, and pushed off: what the push throws back lies on the floor.
                case "ball_lightning":
                {
                    var (hx, hy) = StormCallerHand("ball_hold", c, HeroArt.StormCallerHold.Both);
                    var (px, py) = StormCallerHand("ball", c, HeroArt.StormCallerHold.Both);
                    if (t < 0.09f)
                    {
                        float u = t / 0.09f, x = hx + (px - hx) * u * u, y = hy + (py - hy) * u * u;
                        Put(o, FxShape.Lump, FxRamp.Violet, SkillFxArt.Even(8 + 8 * u), (2 << 2) + (tick & 3), x, y);
                        Put(o, FxShape.Lump, FxRamp.Bolt, SkillFxArt.Even(4 + 6 * u), (1 << 2) + (tick & 3), x, y);
                        for (int i = 0; i < 4; i++)
                        {
                            float angle = i * 90 + tick * 40;
                            Zap(o, t, x + Cos(angle) * 18 * (1 - 0.5f * u), y + Sin(angle) * 18 * (1 - 0.5f * u), x, y, seed + i, ramp: i % 2 == 0 ? FxRamp.Bolt : FxRamp.Violet);
                        }
                    }
                    StormCallerSaw(o, t, 0.08f, 17, 0.26f, 6, seed, px + dx * 6, py + dy * 6);
                    if (In(t, 0.08f, 0.15f)) Put(o, FxShape.Glint, FxRamp.Bolt, 21, 2, px + dx * 4, py + dy * 4);
                    for (int i = 0; i < 4; i++) StormCallerFork(o, t, 0.09f + 0.03f * i, -dx * 2, -dy * 2, way + 180 + (i - 1.5f) * 34, 22 + 7 * Rnd(seed, i, 215), seed + 11 * i);
                    // The hands still tied to it as it goes.
                    for (int i = 0; i < 2; i++)
                    {
                        float on = StormCallerBlink(t - 0.1f - 0.11f * i);
                        if (on > 0) Zap(o, t, px, py, px + dx * (16 + 14 * i), py + dy * (16 + 14 * i), seed + 60 + i, false, on, halo: true);
                    }
                    FxLayers.Embers(o, FxRamp.Violet, 8, t, 0.09f, 22, seed, px, py, 160, way);
                    FxLayers.Scorch(o, t, 0.1f, 0.8f, 13, seed, 0, 0);
                    FxLayers.Light(o, FxRamp.Violet, 46, 0.9f * (1 - U(t, 0.05f, 0.35f)), px, py);
                    return 0.84f;
                }

                // Spun out of the staff's end overhead and wound down round the body: cloud first, the bolt running
                // round after it, shut with a snap at the feet.
                case "storm_mantle":
                {
                    if (t < 0.46f)
                    {
                        float u = t / 0.4f, down = U(t, 0.16f, 0.4f), height = 26 - 22 * down * down, wide = 17 + 4 * (float)Math.Sin(u * 3.1f);
                        float head = way + 120 - 420 * u;
                        for (int i = 0; i < 9; i++)
                        {
                            float angle = head + i * 22, fall = height + i * 0.5f, k = 1 - i / 9f;
                            float x = Cos(angle) * wide, y = fall + Sin(angle) * wide * 0.42f;
                            if (i < 8) Zap(o, t, x, y, Cos(angle + 22) * wide, fall + 0.5f + Sin(angle + 22) * wide * 0.42f, seed + i, i < 5, 1, i < 5 ? FxRamp.Bolt : FxRamp.Violet, halo: i < 3);
                            Put(o, FxShape.Plume, FxRamp.Smoke, 17 - i, Math.Min(4, i / 2), Cos(angle + 14) * wide * 1.05f, fall - 4 + Sin(angle + 14) * wide * 0.45f, 0.6f * k + 0.4f, 0, Sin(angle + 14) > 0.1f);
                        }
                        Put(o, FxShape.Glint, FxRamp.Bolt, 9, 2, Cos(head) * wide, height + Sin(head) * wide * 0.42f);
                    }
                    StormCallerSaw(o, t, 0.34f, 27, 0.32f, 7, seed, 0, 2, thick: true);
                    StormCallerSaw(o, t, 0.44f, 19, 0.26f, 5, seed + 4, 0, 2, FxRamp.Violet);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (i - 1) * 15 + 5 * Rnd(seed, i, 216), y = i == 1 ? -7 : 5;
                        StormCallerSky(o, t, 0.36f + 0.05f * i, x, y, 36, seed + 7 * i);
                        FxLayers.Embers(o, FxRamp.Bolt, 3, t, 0.38f + 0.05f * i, 9, seed + i, x, y);
                    }
                    Puffs(o, FxRamp.Smoke, 6, t, 0.4f, 1.02f, 10, 30, seed, 9, 0.6f, 0, 3, 3);
                    FxLayers.Light(o, FxRamp.Violet, 44, 0.7f * (1 - U(t, 0.1f, 0.42f)) + StormCallerBlink(t - 0.36f), 0, Body);
                    return 1.05f;
                }

                // A chain of it thrown out, that bites, splits four ways and is hauled tight.
                case "current_chain":
                {
                    var (cx, cy) = StormCallerHand("bind_cast", c, HeroArt.StormCallerHold.Stone);
                    var (bx, by) = StormCallerHand("bind", c, HeroArt.StormCallerHold.Stone);
                    float pull = Out(U(t, 0.12f, 0.24f)), sx = cx + (bx - cx) * pull, sy = cy + (by - cy) * pull;
                    float far = 52, gx = dx * far, gy = dy * far - c.Lift, thrown = Out(U(t, 0.03f, 0.11f));
                    // Slack until the heave, then straight and shaking.
                    float slack = 9 * (1 - pull) * thrown, shake = t > 0.24f && t < 0.6f ? ((tick & 1) == 0 ? 1.3f : -1.3f) : 0;
                    float hold = 0.95f;
                    StormCallerLinks(o, t, sx, sy, sx + (gx - sx) * thrown, sy + (gy + 5 - sy) * thrown, slack, shake, 9, seed, hold);
                    if (In(t, 0.1f, 0.2f)) Put(o, FxShape.Glint, FxRamp.Bolt, 19, 2, gx, gy + 5);
                    StormCallerSaw(o, t, 0.1f, 15, 0.24f, 5, seed, gx, gy + 3, thick: true);
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = way + 45 + i * 90, born = 0.13f + 0.025f * i, out_ = Out(U(t, born, born + 0.09f)) * (1 - 0.14f * U(t, 0.24f, 0.34f));
                        float ex = gx + Cos(angle) * 40 * out_, ey = gy + Sin(angle) * 32 * out_;
                        if (t < born) continue;
                        StormCallerLinks(o, t, gx, gy + 3, ex, ey, 0, -shake, 5, seed + 20 * i, hold - 0.05f * i);
                        // What its end shuts on: two jaws.
                        if (In(t, born + 0.07f, hold - 0.05f * i))
                        {
                            float shut = 9 - 4 * U(t, born + 0.07f, born + 0.14f);
                            Put(o, FxShape.Broken, FxRamp.Violet, SkillFxArt.Even(shut * 2), SkillFxArt.BrokenFrame(2, 3, tick & 7), ex, ey, 1, 0, true);
                        }
                    }
                    if (In(t, 0.24f, 0.34f)) Zap(o, t, sx, sy, gx, gy + 5, seed + 3, true, halo: true);
                    FxLayers.Embers(o, FxRamp.Bolt, 9, t, hold, 34, seed, gx, gy);
                    FxLayers.Embers(o, FxRamp.Violet, 6, t, 0.25f, 16, seed + 2, sx, sy);
                    FxLayers.Scorch(o, t, 0.12f, 1.3f, 22, seed, gx, gy);
                    FxLayers.Light(o, FxRamp.Bolt, 56, 0.4f + 0.6f * StormCallerBlink(t - 0.1f) - U(t, 0.8f, 1.1f), gx, gy);
                    return 1.35f;
                }

                // Planted, and answered: the bolt comes down the staff into the floor, then the hand goes up and the
                // cloud over it is told where to look.
                case "lightning_rod":
                {
                    var (sx, sy) = StormCallerHand("rod", c, HeroArt.StormCallerHold.Stone);
                    var (hx, hy) = StormCallerHand("rod_call", c, HeroArt.StormCallerHold.Left);
                    sy = Math.Min(sy, dy * 14 + 1);
                    if (t < 0.09f) Zap(o, t, sx - dx * 9, sy + 20, sx, sy, seed, ramp: FxRamp.Violet);
                    StormCallerSky(o, t, 0.09f, sx, sy, 112, seed, true);
                    StormCallerFoot(o, t, 0.09f, sx, sy, 28, seed + 3, 5, 8);
                    FxLayers.Splits(o, FxRamp.Bolt, 5, t, 0.1f, 1.3f, 27, seed, sx, sy);
                    StormCallerSaw(o, t, 0.1f, 30, 0.34f, 7, seed + 5, sx, sy, thick: true);
                    // The mark it leaves: three saw rings, one inside the next, closing on the hole.
                    for (int i = 0; i < 2; i++) StormCallerSaw(o, t, 0.5f + 0.16f * i, 24 - 10 * i, 0.3f, 5 - i, seed + 8 + i, sx, sy, i == 0 ? FxRamp.Violet : FxRamp.Bolt);
                    float up = 54;
                    if (In(t, 0.24f, 1.2f))
                    {
                        float open = Out(U(t, 0.24f, 0.44f)), left = U(1.2f - t, 0, 0.3f);
                        for (int i = 0; i < 6; i++)
                            Put(o, FxShape.Plume, FxRamp.Smoke, 20 + 4 * (i & 1), left < 1 ? 2 + (int)((1 - left) * 3.9f) : i & 1, hx + (i - 2.5f) * 11 * open, hy + up + ((i & 1) == 0 ? 3 : -2) + (float)Math.Sin(t * 4 + i), 0.9f * left);
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        float on = StormCallerBlink(t - 0.34f - 0.2f * i);
                        if (on <= 0) continue;
                        Zap(o, t, hx, hy + 2, hx + 5 - 10 * i, hy + up - 4, seed + 12 + i, i == 0 && on > 0.8f, on, halo: true);
                        Zap(o, t, hx - 26, hy + up, hx + 26, hy + up + 2, seed + 14 + i, false, on, FxRamp.Violet);
                        Put(o, FxShape.Glint, FxRamp.Bolt, 9, 2, hx, hy + 2);
                    }
                    return 1.35f;
                }

                // The floor lets go: it lights to its edge, its grit comes up off it, and thin lines stand from the
                // body to the rim.
                case "static_field":
                {
                    if (t < 0.09f) Zap(o, t, -12, 1, 12, 1, seed, halo: true);
                    Floor(o, FxRamp.Violet, 0, t, 0.08f, 1.1f, R, seed);
                    StormCallerSaw(o, t, 0.09f, R, 0.42f, 9, seed, thick: true, grow: 0.16f, bite: 0.13f);
                    if (In(t, 0.24f, 1.3f)) Put(o, FxShape.Dashes, FxRamp.Bolt, SkillFxArt.Even(2 * R), (int)(t * 8) & 1, 0, 0, 1 - U(t, 1f, 1.3f), 0, true);
                    if (In(t, 0.12f, 1.15f))
                    {
                        for (int i = 0; i < 10; i++)
                        {
                            float angle = i * 36 + 14, grown = Out(U(t, 0.12f, 0.3f)), near = 9, end = near + (R * 0.94f - near) * grown;
                            if (Rnd(seed + tick / 3, i, 217) < 0.25f + 0.7f * U(t, 0.7f, 1.15f)) continue;
                            float mid = (near + end) / 2;
                            Put(o, FxShape.Tether, FxRamp.Violet, SkillFxArt.Step4(end - near), 3 - ((int)(t * 14) & 3), Cos(angle) * mid, Sin(angle) * mid, 0.9f, angle, true);
                        }
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        // Grit hung in the air: up with a jerk, a tremble, and down all at once.
                        Spot(seed, i, 8, R * 0.85f, out float x, out float y);
                        float born = 0.1f + 0.02f * i, lift = 13 * Out(U(t, born, born + 0.16f)) * (1 - U(t, 1.02f, 1.12f) * U(t, 1.02f, 1.12f));
                        if (!In(t, born, 1.16f)) continue;
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 6, 0, x, y - 1, 0.5f, 0, true);
                        Put(o, FxShape.Chunk, FxRamp.Smoke, 3 + (i & 1), 4 + (i & 3), x + ((tick + i) % 3 == 0 ? 0.7f : 0), y + lift);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.28f + 0.12f * i, on = StormCallerBlink(t - at), a = i * 137 + 40, b = a + 48;
                        if (on > 0) Zap(o, t, Cos(a) * R, Sin(a) * R, Cos(b) * R * 0.94f, Sin(b) * R * 0.94f, seed + i, false, on, halo: true);
                    }
                    FxLayers.Embers(o, FxRamp.Bolt, 6, t, 0.09f, 26, seed, 0, 2);
                    FxLayers.Light(o, FxRamp.Violet, R * 1.7f, 0.75f * (1 - U(t, 0.7f, 1.2f)), 0, 0);
                    return 1.35f;
                }

                // The arm beats time and the cloud over them answers each beat (the strokes at 0.06, 0.33 and 0.62 s):
                // left, right, left, each one more than the last. The five bolts themselves fall where they fall (Hit).
                case "thunderfall":
                {
                    float cx = dx * 18, cy = 74 + dy * 10;
                    Darken(o, FxRamp.Smoke, t, 0, 0.12f, 1.1f, 0.4f, 72, 0.4f, dx * 20, dy * 20);
                    if (In(t, 0, 1.5f))
                    {
                        float open = 0.55f + 0.45f * Out(U(t, 0, 0.3f)), left = U(1.5f - t, 0, 0.4f);
                        for (int i = 0; i < 9; i++)
                        {
                            float row = i % 3, x = cx + (i - 4) * 15 * open;
                            Put(o, FxShape.Plume, FxRamp.Smoke, 24 + 4 * (i % 3), left < 1 ? 2 + (int)((1 - left) * 3.9f) : i & 1, x + (float)Math.Sin(t * 3 + i) * 2, cy + (row - 1) * 7, 0.95f * left);
                        }
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float at = k == 0 ? 0.06f : k == 1 ? 0.33f : 0.62f, on = StormCallerBlink(t - at);
                        string pose = k == 1 ? "fall_right" : "fall_left";
                        var (hx, hy) = StormCallerHand(pose, c, k == 1 ? HeroArt.StormCallerHold.Stone : HeroArt.StormCallerHold.Left);
                        float side = k == 1 ? 1 : -1;
                        if (on > 0)
                        {
                            Zap(o, t, cx - 58, cy + side * 5, cx, cy - side * 4, seed + k, false, on, halo: true);
                            Zap(o, t, cx, cy - side * 4, cx + 58, cy + side * 5, seed + k + 7, false, on, halo: true);
                            Zap(o, t, cx - side * 22, cy - 6, hx - side * 5, hy + 26, seed + k + 3, on > 0.8f, on, halo: true);
                            Zap(o, t, hx - side * 5, hy + 26, hx, hy, seed + k + 5, on > 0.8f, on, halo: true);
                            Put(o, FxShape.Glint, FxRamp.Bolt, 13 + 4 * k, 2, hx, hy);
                        }
                        StormCallerTrace(o, t, at + 0.14f, 0.36f, cx - side * 22, cy - 6, hx - side * 5, hy + 26, seed + k + 3);
                        StormCallerTrace(o, t, at + 0.12f, 0.36f, hx - side * 5, hy + 26, hx, hy, seed + k + 5);
                        StormCallerSaw(o, t, at + 0.02f, 20 + 9 * k, 0.24f, 5 + k, seed + 9 * k, 0, 0, k == 1 ? FxRamp.Violet : FxRamp.Bolt, k == 2);
                        FxLayers.Embers(o, FxRamp.Bolt, 5, t, at + 0.02f, 17, seed + k, hx, hy);
                    }
                    FxLayers.Light(o, FxRamp.Bolt, 60, Math.Max(StormCallerBlink(t - 0.06f), Math.Max(StormCallerBlink(t - 0.33f), StormCallerBlink(t - 0.62f))), 0, 6);
                    return 1.55f;
                }

                case "thunder_god": return StormCallerGod(c, t, o);
                case "thunder_storm": return StormCallerStorm(c, t, o);
            }
            return -1;
        }

        // A chain of current: links laid along a line that sags, a bolt run through them, going out from its far end.
        static void StormCallerLinks(List<FxStamp> o, float t, float x0, float y0, float x1, float y1, float sag, float shake, int links, int seed, float until)
        {
            if (t >= until + 0.2f) return;
            float turn = (float)Math.Atan2(y1 - y0, x1 - x0) * Deg, nx = -Sin(turn), ny = Cos(turn);
            float gone = U(t, until, until + 0.2f);
            float mx = (x0 + x1) / 2 + nx * shake, my = (y0 + y1) / 2 - sag + ny * shake;
            if (gone <= 0 && Rnd(seed, StormCallerTick(t), 218) < 0.8f)
            {
                Zap(o, t, x0, y0, mx, my, seed, halo: true);
                Zap(o, t, mx, my, x1, y1, seed + 1, halo: true);
            }
            for (int i = 0; i < links; i++)
            {
                float p = (i + 0.5f) / links;
                if (p > 1 - gone) continue;
                float bow = 4 * p * (1 - p), x = x0 + (x1 - x0) * p + nx * shake * bow, y = y0 + (y1 - y0) * p - sag * bow + ny * shake * bow;
                // Links as a chain shows them: one from the front, the next from its side.
                if ((i & 1) == 0) Put(o, FxShape.Edge, FxRamp.Violet, 8, 1, x, y);
                else Put(o, FxShape.Streak, FxRamp.Bolt, 7, 2, x, y, 1, turn);
            }
        }

        // The thunder god's descent: the dark, and out of it eight drums on a horseshoe behind the body; the god comes
        // down into them on a bolt; the foot is stamped and both sticks fall. Then the drums keep the host's beat
        // (0.25 s) in turn, two and two, until the roll: all eight, faster and faster, and one stroke of everything.
        static float StormCallerGod(in FxContext c, float t, List<FxStamp> o)
        {
            const float Stamp = 0.42f, Roll = 2.55f, Last = 3.05f;
            float ax = c.AwayX, ay = c.AwayY, R = c.Radius > 0 ? c.Radius : 38;
            int seed = c.Seed, tick = StormCallerTick(t);
            Darken(o, FxRamp.Violet, t, 0, 0.12f, 3.1f, 1, 120, 0.62f, ax, ay);
            // Drawn in from everywhere to the bowed body.
            Gather(o, FxRamp.Violet, t, 0.09f, 70, 14, seed);

            // The horseshoe. Each drum springs out with its own crack, and after the last stroke is flung off broken.
            float hung = 43, flung = Out(U(t, Last, Last + 0.3f));
            int beat = (int)Math.Floor((t - Stamp) / 0.25f), one = ((beat * 3) % 8 + 8) % 8, other = 7 - one;
            float since = t - Stamp - beat * 0.25f;
            for (int i = 0; i < 8; i++)
            {
                float born = 0.07f + 0.03f * Math.Abs(i - 3.5f);
                if (t < born || t > Last + 0.3f) continue;
                float open = Out(U(t, born, born + 0.12f));
                bool struck = t < Stamp ? t < born + 0.06f : t < Roll ? since < 0.1f && (beat == 0 || i == one || i == other) : t < Last ? (tick + i) % 3 == 0 : t < Last + 0.1f;
                var (x, y) = StormCallerDrumAt(i, hung * open * (1 + 1.1f * flung), ax, ay);
                float shake = struck ? ((tick & 1) == 0 ? 1 : -1) : 0;
                if (t < Last + 0.14f || (i + tick) % 2 == 0) StormCallerDrum(o, x + shake, y, t < Last + 0.12f ? 18 : 12, t * 90 + i * 40, struck);
                // The hoop that carries them.
                if (i < 7 && t > 0.24f && t < Last)
                {
                    var next = StormCallerDrumAt(i + 1, hung, ax, ay);
                    if ((tick + i) % 4 != 0) Put(o, FxShape.Bolt, FxRamp.Violet, SkillFxArt.Step4(12), (tick + i) % 6, (x + next.X) / 2, (y + next.Y) / 2, 0.8f, (float)Math.Atan2(next.Y - y, next.X - x) * Deg, true);
                }
            }

            // Down onto the one who called.
            StormCallerSky(o, t, 0.09f, ax, ay + 12, 118, seed + 3, true);
            StormCallerSaw(o, t, 0.1f, 46, 0.26f, 8, seed + 4, 0, 0, FxRamp.Violet, true);

            // The stamp: rings with teeth one behind the other to past the screen's half, the floor split.
            for (int i = 0; i < 3; i++) StormCallerSaw(o, t, Stamp + 0.02f + 0.07f * i, 112 - 30 * i, 0.4f, 9 - i, seed + 10 + i, 0, 0, i == 1 ? FxRamp.Violet : FxRamp.Bolt, i == 0, 0.2f, 0.14f);
            FxLayers.Splits(o, FxRamp.Bolt, 7, t, Stamp, 2.2f, 44, seed);
            FxLayers.Shock(o, FxRamp.Bolt, t, Stamp, 60, 0, 0, 0.32f, true);
            for (int i = 0; i < 3; i++)
            {
                float angle = 40 + i * 120 + 24 * Rnd(seed, i, 219), x = Cos(angle) * 74, y = Sin(angle) * 48;
                StormCallerSky(o, t, Stamp + 0.02f + 0.05f * i, x, y, 104, seed + 20 + i, i == 0);
                StormCallerFoot(o, t, Stamp + 0.02f + 0.05f * i, x, y, 17, seed + 30 + i, 2, 3, false);
            }
            FxLayers.Embers(o, FxRamp.Bolt, 8, t, Stamp + 0.02f, 62, seed);

            // The beat: from the two drums struck a bolt runs out, over the body to its own reach, and the floor takes it.
            if (In(t, Stamp + 0.25f, Roll))
            {
                for (int k = 0; k < 2; k++)
                {
                    var (x, y) = StormCallerDrumAt(k == 0 ? one : other, hung, ax, ay);
                    float out_ = (float)Math.Atan2(y - ay - Body - 6, x - ax) * Deg;
                    StormCallerFork(o, t, Stamp + beat * 0.25f, x, y, out_ + 20 * (Rnd(seed, beat * 2 + k, 220) - 0.5f), 44 + 14 * Rnd(seed, beat, 221), seed + beat * 5 + k, true);
                }
                StormCallerSaw(o, t, Stamp + beat * 0.25f, R + 10 + 5 * (beat % 3), 0.2f, 6, seed + 40 + beat, ax, ay, (beat & 1) == 0 ? FxRamp.Bolt : FxRamp.Violet);
            }
            // The roll: it all draws tight, ring after ring shutting on the body.
            if (In(t, Roll, Last))
            {
                float u = (t - Roll) / (Last - Roll), p = Frac(u * u * 6);
                StormCallerSaw(o, t, t - 0.11f, 92 - 70 * p, 0.3f, 8, seed + 60, ax, ay, (tick & 2) == 0 ? FxRamp.Bolt : FxRamp.Violet, false, 0.1f);
                for (int i = 0; i < 6; i++)
                {
                    var (x, y) = StormCallerDrumAt((i * 3 + tick) % 8, hung, ax, ay);
                    Zap(o, t, x, y, ax + 2, ay + 14, seed + i, u > 0.6f && i < 2, halo: true);
                }
            }

            // Everything at once. Then the violet paths, coming to bits, and sparks sinking for a long while.
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72 + 18, x = ax + Cos(angle) * 58, y = ay + Sin(angle) * 40;
                StormCallerSky(o, t, Last + 0.02f * (i % 3), x, y, 116, seed + 70 + i, i % 3 == 0);
                if (i % 2 == 0) StormCallerFoot(o, t, Last + 0.02f * i, x, y, 20, seed + 80 + i, 2, 3, false);
            }
            for (int i = 0; i < 2; i++) StormCallerSaw(o, t, Last + 0.02f + 0.1f * i, 124 - 40 * i, 0.5f, 10 - 2 * i, seed + 90 + i, ax, ay, i == 0 ? FxRamp.Bolt : FxRamp.Violet, i == 0, 0.22f, 0.13f);
            FxLayers.Shock(o, FxRamp.Violet, t, Last, 62, ax, ay, 0.36f, true);
            if (In(t, Last, Last + 0.09f)) Put(o, FxShape.Glint, FxRamp.Bolt, 45, 2, ax, ay + 14);
            FxLayers.Splits(o, FxRamp.Violet, 8, t, Last, 4.3f, 60, seed + 5, ax, ay);
            Fly(o, FxShape.Dot, FxRamp.Gold, 3, 2, 10, t, Last + 0.04f, 0.7f, 30, 92, seed, 14, -10, ax, ay + 10);
            for (int i = 0; i < 5; i++)
            {
                float at = Last + 0.42f + 0.17f * i, a = i * 137 + seed % 90, x = ax + Cos(a) * 52, y = ay + Sin(a) * 36;
                StormCallerFork(o, t, at, x, y, a + 90, 22, seed + 100 + i);
            }
            Float(o, FxShape.Dot, FxRamp.Bolt, 1, 2, 12, t, Last + 0.25f, 4.35f, 70, 20, seed, ax, ay);
            Float(o, FxShape.Dot, FxRamp.Violet, 2, 2, 12, t, Last + 0.35f, 4.35f, 84, 14, seed + 6, ax, ay);
            float glow = 0.45f + (t < Stamp ? StormCallerBlink(t - 0.09f) : t < Roll ? 0.5f * StormCallerBlink(since) : t < Last ? 0.4f : StormCallerBlink(t - Last)) - 0.6f * U(t, Last + 0.4f, 4.2f);
            FxLayers.Light(o, FxRamp.Bolt, 120, Math.Min(1, glow), ax, ay + 6);
            return 4.35f;
        }

        // The thunder storm: hushed and dark; the sky strikes the staff held up to it, and out of that one point the
        // cloud pours over the floor with lightning running through it; hauled down, the first volley stands like a
        // wall of trees. Then the rain of it (the host's own bolts, Hit, among thin ones far back), a held breath with
        // every light out, and the last, as wide as the screen.
        static float StormCallerStorm(in FxContext c, float t, List<FxStamp> o)
        {
            const float Struck = 0.24f, Down = 0.7f, Hush = 3f, Last = 3.18f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), cx = dx * 34, cy = dy * 26;
            int seed = c.Seed, tick = StormCallerTick(t);
            var (sx, sy) = StormCallerHand("storm", c, HeroArt.StormCallerHold.Stone);
            Darken(o, FxRamp.Smoke, t, 0, 0.14f, 3.4f, 0.95f, 128, 0.66f, cx, cy);

            // The staff in the sky's way: a finger of light finding it, then all of it.
            for (int i = 0; i < 3; i++) if (In(t, 0.07f + 0.05f * i, 0.11f + 0.05f * i)) Zap(o, t, sx + (i - 1) * 12, sy + 50, sx, sy + 2, seed + i, ramp: FxRamp.Violet);
            StormCallerSky(o, t, Struck, sx, sy, 100, seed + 3, true);
            StormCallerSky(o, t, Struck + 0.14f, sx, sy, 92, seed + 9, true);
            if (In(t, Struck, Struck + 0.09f)) Put(o, FxShape.Glint, FxRamp.Bolt, 33, 2, sx, sy);
            StormCallerFoot(o, t, Struck + 0.02f, 0, 0, 30, seed + 4, 5, 8, false);
            StormCallerSaw(o, t, Struck + 0.03f, 52, 0.3f, 8, seed + 5, thick: true);

            // The cloud over the floor, and what runs through it from lump to lump.
            StormCallerBank(o, t, 0.3f, 4.35f, 122, 18, 40, seed, cx, cy * 0.7f);
            if (In(t, 0.4f, Hush))
            {
                for (int k = 0; k < 3; k++)
                {
                    float step = 0.34f, own = t / step + k / 3f;
                    int turn = (int)Math.Floor(own);
                    float on = StormCallerBlink((own - turn) * step);
                    if (on <= 0) continue;
                    Spot(seed + turn * 3 + k, 1 + turn % 5, 7, 104, out float x, out float y);
                    float a = 360 * Rnd(seed, turn * 3 + k, 222), x1 = x + Cos(a) * 34, y1 = y + Sin(a) * 20, x2 = x1 + Cos(a + 40) * 30, y2 = y1 + Sin(a + 40) * 20;
                    int kind = (int)((uint)(seed + tick + k) % 6);
                    Put(o, FxShape.Bolt, FxRamp.Violet, 36, kind + 8, cx + (x + x1) / 2, cy + (y + y1) / 2, on, (float)Math.Atan2(y1 - y, x1 - x) * Deg, true);
                    Put(o, FxShape.Bolt, FxRamp.Bolt, 32, (kind + 2) % 6, cx + (x1 + x2) / 2, cy + (y1 + y2) / 2, on, (float)Math.Atan2(y2 - y1, x2 - x1) * Deg, true);
                }
            }

            // Hauled down: seven trunks in a sweep from one side of the way to the other.
            for (int i = 0; i < 7; i++)
            {
                float at = Down + 0.035f * i, a = c.Dir * Deg + (i - 3) * 36, far = 62 + 30 * (i & 1), x = Cos(a) * far, y = Sin(a) * far * 0.72f;
                StormCallerSky(o, t, at, x, y, 116, seed + 20 + i * 3, i % 3 == 0);
                StormCallerFoot(o, t, at, x, y, 20, seed + 21 + i * 3, 2, 3, false);
            }
            StormCallerSaw(o, t, Down + 0.02f, 116, 0.42f, 10, seed + 50, cx, cy, thick: true, grow: 0.24f, bite: 0.14f);

            // The rest of the wood, far back and thin: one every 0.09 s, never twice in a place.
            if (In(t, 1.15f, Hush))
            {
                for (int k = 0; k < 5; k++)
                {
                    int n = (int)Math.Floor((t - 1.15f) / 0.09f) - k;
                    if (n < 0) continue;
                    float at = 1.15f + n * 0.09f, x = cx + (Rnd(seed, n, 223) - 0.5f) * 250, y = cy + (Rnd(seed, n, 224) - 0.5f) * 130, on = StormCallerBlink(t - at);
                    float lean = (Rnd(seed, n, 225) - 0.5f) * 40;
                    if (on > 0)
                    {
                        Zap(o, t, x + lean, y + 96, x + lean * 0.2f, y + 44, seed + n, false, on, FxRamp.Violet);
                        Zap(o, t, x + lean * 0.2f, y + 44, x, y, seed + n + 1, false, on, n % 3 == 0 ? FxRamp.Bolt : FxRamp.Violet, n % 3 == 0);
                        Put(o, FxShape.Glint, FxRamp.Bolt, 7, 1, x, y);
                    }
                    else StormCallerTrace(o, t, at + 0.2f, 0.24f, x + lean * 0.2f, y + 44, x, y, seed + n + 1);
                }
            }

            // The breath: only a thread, straight down, where it will be.
            if (In(t, Hush, Last)) Put(o, FxShape.Tether, FxRamp.Violet, 128, (int)(t * 20) & 3, cx, cy + 64, 0.5f + 0.5f * U(t, Hush, Last), 90);
            for (int i = 0; i < 5; i++)
            {
                // One trunk of many, thickest in the middle, standing longer than any bolt before it.
                float off = (i - 2) * 9;
                for (int k = 0; k < 2; k++) StormCallerSky(o, t, Last + 0.21f * k + 0.012f * Math.Abs(i - 2), cx + off, cy + Math.Abs(off) * 0.3f, 122, seed + 60 + i + 11 * k, i % 2 == 0 && k == 0);
            }
            StormCallerFoot(o, t, Last, cx, cy, 58, seed + 70, 8, 14, false);
            StormCallerFoot(o, t, Last + 0.2f, cx, cy, 40, seed + 71, 5, 8, false);
            FxLayers.Splits(o, FxRamp.Bolt, 8, t, Last, 4.35f, 74, seed + 6, cx, cy);
            FxLayers.Shock(o, FxRamp.Violet, t, Last, 62, cx, cy, 0.36f, true);
            for (int i = 0; i < 3; i++) StormCallerSaw(o, t, Last + 0.02f + 0.09f * i, 138 - 38 * i, 0.5f, 11 - 2 * i, seed + 80 + i, cx, cy, i == 1 ? FxRamp.Violet : FxRamp.Bolt, i == 0, 0.26f, 0.12f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72 + 20;
                StormCallerFork(o, t, Last + 0.45f + 0.13f * i, cx + Cos(a) * 60, cy + Sin(a) * 42, a, 30, seed + 90 + i);
            }
            Float(o, FxShape.Dot, FxRamp.Bolt, 1, 2, 12, t, Last + 0.25f, 4.35f, 84, 26, seed, cx, cy);
            Float(o, FxShape.Dot, FxRamp.Violet, 2, 2, 14, t, Last + 0.35f, 4.35f, 100, 18, seed + 6, cx, cy);
            float glow = StormCallerBlink(t - Struck) + StormCallerBlink(t - Down) + 0.8f * StormCallerBlink(t - Down - 0.2f) + StormCallerBlink(t - Last) + StormCallerBlink(t - Last - 0.21f);
            FxLayers.Light(o, FxRamp.Bolt, 130, Math.Min(1, glow), t < Down ? 0 : cx, t < Down ? 0 : cy);
            FxLayers.Light(o, FxRamp.Violet, 110, In(t, 0.4f, Hush) ? 0.3f + 0.25f * Rnd(seed, tick / 2, 226) : 0.4f * U(t, Last, Last + 0.1f) * (1 - U(t, Last + 0.4f, 4.3f)), cx, cy);
            return 4.35f;
        }

        // ---- a projectile on its way ----

        static float StormCallerShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), way = c.Dir * Deg;
            int seed = c.Seed, tick = StormCallerTick(t);
            switch (skill)
            {
                // The bolt itself: a head, two lengths behind it that never lie straight, and its path behind that.
                case "chain_lightning":
                {
                    float gone = Math.Min(62, 10 + t * 224), nx = -dy, ny = dx;
                    float a = 7 * ((tick & 1) == 0 ? 1 : -1) * (0.5f + Rnd(seed, tick, 230)), half = gone * 0.45f;
                    float mx = -dx * half + nx * a, my = -dy * half + ny * a, ex = -dx * gone - nx * a * 0.5f, ey = -dy * gone - ny * a * 0.5f;
                    Zap(o, t, mx, my, 0, 0, seed, true, halo: true);
                    Zap(o, t, ex, ey, mx, my, seed + 1, false, halo: true);
                    if (gone > 24)
                    {
                        Zap(o, t, mx, my, mx - dx * 8 + nx * a * 1.8f, my - dy * 8 + ny * a * 1.8f, seed + 2, false, 1, FxRamp.Violet);
                        Zap(o, t, 0, 0, -dx * 5 - nx * a * 1.6f, -dy * 5 - ny * a * 1.6f, seed + 3, false, 1, FxRamp.Violet);
                        Put(o, FxShape.Tether, FxRamp.Violet, SkillFxArt.Step4(gone * 0.6f), tick & 3, -dx * gone * 1.1f, -dy * gone * 1.1f, 0.6f, way);
                    }
                    Put(o, FxShape.Glint, FxRamp.Bolt, (tick & 1) == 0 ? 13 : 9, 2, 0, 0);
                    FxLayers.Light(o, FxRamp.Bolt, 34, (tick & 3) == 3 ? 0.5f : 0.9f);
                    return 1;
                }

                // Slow and full of itself: three shades that never keep a shape, bolts going round over it, and long
                // ones feeling about for the floor as far as it reaches.
                case "ball_lightning":
                {
                    float R = c.Radius > 0 ? Math.Min(c.Radius, 40) : 32, beat = (tick & 3) < 2 ? 1 : 0, bob = (float)Math.Sin(t * 9) * 1.2f;
                    Put(o, FxShape.Shadow, FxRamp.Smoke, 18, 0, 0, -Body - 2, 0.7f, 0, true);
                    Put(o, FxShape.Broken, FxRamp.Violet, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(1, 6, tick & 7), 0, -4, 0.45f, 0, true);
                    for (int i = 0; i < 4; i++)
                    {
                        int own = (tick + i * 2) / 3;
                        float angle = own * 97 + i * 90 + 40 * Rnd(seed, own, 231), far = R * (0.7f + 0.3f * Rnd(seed, own + i, 232));
                        float ex = Cos(angle) * far, ey = Sin(angle) * far - 4;
                        Zap(o, t, Cos(angle) * 7, Sin(angle) * 7 + bob, ex, ey, seed + i, false, 1, i % 2 == 0 ? FxRamp.Bolt : FxRamp.Violet, i % 2 == 0);
                        if (i % 2 == 0) Put(o, FxShape.Glint, FxRamp.Bolt, 5, 1, ex, ey);
                    }
                    Put(o, FxShape.Lump, FxRamp.Violet, 22, (3 << 2) + (tick & 3), 0, bob);
                    Put(o, FxShape.Lump, FxRamp.Violet, 18, (1 << 2) + ((tick + 1) & 3), 0, bob);
                    Put(o, FxShape.Lump, FxRamp.Bolt, 12 + 2 * (int)beat, (2 << 2) + ((tick + 2) & 3), 0.5f, bob + 0.5f);
                    Put(o, FxShape.Lump, FxRamp.Bolt, 6 + 2 * (int)beat, (1 << 2) + (tick & 3), 1, bob + 1);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = tick * 50 + i * 120, b = a + 100;
                        Zap(o, t, Cos(a) * 11, Sin(a) * 11 + bob, Cos(b) * 11, Sin(b) * 11 + bob, seed + 9 + i);
                    }
                    // Its way so far, in sparks that fall behind.
                    for (int i = 0; i < 4; i++)
                    {
                        float p = Frac(t * 1.6f + i / 4f);
                        if (t * 64 > p * 40) Put(o, FxShape.Dot, FxRamp.Violet, 2, 2, -dx * p * 40 + 5 * (Rnd(seed, i, 233) - 0.5f), -dy * p * 40 - 6 * p, 1 - p);
                    }
                    FxLayers.Light(o, FxRamp.Violet, R * 1.8f, 0.6f + 0.3f * beat);
                    return 1;
                }
            }
            return -1;
        }

        // ---- where it lands ----

        static float StormCallerHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, way = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                case "chain_lightning":
                    for (int i = 0; i < 3; i++) StormCallerFork(o, t, 0.02f * i, 0, 0, way + (i - 1) * 70 + 30 * (Rnd(seed, i, 240) - 0.5f), 21, seed + 7 * i);
                    if (t < 0.07f) Put(o, FxShape.Glint, FxRamp.Bolt, 19, 2, 0, 0);
                    else if (t < 0.16f) Put(o, FxShape.Glint, FxRamp.Violet, 11, 1, 0, 0);
                    StormCallerSaw(o, t, 0, 13, 0.2f, 4, seed);
                    FxLayers.Embers(o, FxRamp.Bolt, 6, t, 0, 18, seed);
                    FxLayers.Light(o, FxRamp.Bolt, 40, StormCallerBlink(t));
                    return 0.52f;

                // One of its pulses, or its end: it reaches out to its edge and lets the ring go.
                case "ball_lightning":
                {
                    float r = R > 0 ? R : 32;
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i * 72 + 40 * Rnd(seed, i, 241), on = StormCallerBlink(t - 0.012f * i);
                        if (on > 0) Zap(o, t, 0, 0, Cos(angle) * r, Sin(angle) * r, seed + i, i == 0 && on > 0.8f, on, halo: i % 2 == 0);
                        StormCallerTrace(o, t, 0.16f, 0.3f, 0, 0, Cos(angle) * r, Sin(angle) * r, seed + i);
                    }
                    StormCallerSaw(o, t, 0.02f, r, 0.24f, 6, seed, ramp: FxRamp.Violet);
                    if (t < 0.07f) Put(o, FxShape.Glint, FxRamp.Bolt, 21, 2, 0, 0);
                    FxLayers.Embers(o, FxRamp.Bolt, 5, t, 0.02f, r * 0.7f, seed);
                    FxLayers.Light(o, FxRamp.Violet, r * 1.8f, StormCallerBlink(t));
                    return 0.5f;
                }

                // What held a charge goes off where it stands: burst from inside, no bolt from anywhere.
                case "overload":
                {
                    float r = R > 0 ? Math.Min(R, 40) : 32;
                    if (t < 0.08f) Put(o, FxShape.Blob, FxRamp.Bolt, 22, t < 0.04f ? 0 : 1, 0, Body);
                    StormCallerSaw(o, t, 0.02f, r, 0.28f, 7, seed, thick: true);
                    StormCallerFoot(o, t, 0.01f, 0, 0, r * 0.8f, seed, 4, 7);
                    for (int i = 0; i < 3; i++) StormCallerFork(o, t, 0.03f * i, 0, Body, 90 + (i - 1) * 55, 24, seed + 7 * i);
                    return 0.8f;
                }

                // The rod's own: tall and single, and the rings shut on where it went in.
                case "lightning_rod":
                {
                    StormCallerSky(o, t, 0, 0, 0, 116, seed, true);
                    StormCallerFoot(o, t, 0.01f, 0, 0, 24, seed + 2, 4, 6);
                    StormCallerSaw(o, t, 0.02f, 25, 0.28f, 6, seed + 3, thick: true);
                    StormCallerSaw(o, t, 0.2f, 15, 0.22f, 4, seed + 4, ramp: FxRamp.Violet);
                    return 0.8f;
                }

                // One of the five: two trunks to the one foot, the floor split where they meet.
                case "thunderfall":
                {
                    float r = R > 0 ? R : 24;
                    StormCallerSky(o, t, 0, 0, 0, 122, seed, true);
                    StormCallerSky(o, t, 0.05f, 0, 0, 108, seed + 5);
                    StormCallerFoot(o, t, 0, 0, 0, r * 1.1f, seed + 2, 4, 8);
                    StormCallerSaw(o, t, 0.02f, r * 1.1f, 0.3f, 7, seed + 3, thick: true);
                    FxLayers.Shock(o, FxRamp.Violet, t, 0.01f, r, 0, 0, 0.28f, true);
                    FxLayers.Splits(o, FxRamp.Bolt, 5, t, 0.02f, 0.95f, r, seed);
                    FxLayers.Plumes(o, 3, t, 0.12f, r * 0.7f, seed, 0, 0, 0.7f);
                    return 0.98f;
                }

                // A beat of the drums, round the body (they come every 0.25 s for eight): two drums seen for as long as
                // they sound, and the reach.
                case "thunder_god":
                {
                    float r = R > 0 ? R : 32;
                    int one = (int)(Rnd(seed, 0, 242) * 8) & 7;
                    if (t < 0.26f)
                    {
                        for (int k = 0; k < 2; k++)
                        {
                            var (x, y) = StormCallerDrumAt(k == 0 ? one : 7 - one, 43, 0, -4);
                            if (t < 0.2f || (StormCallerTick(t) & 1) == 0) StormCallerDrum(o, x, y, 18, seed % 120, t < 0.1f);
                        }
                    }
                    StormCallerSaw(o, t, 0, r, 0.16f, 5, seed);
                    for (int i = 0; i < 2; i++)
                    {
                        float angle = 360 * Rnd(seed, i, 243), on = StormCallerBlink(t);
                        if (on > 0) Zap(o, t, Cos(angle) * r * 0.3f, Sin(angle) * r * 0.3f - 3, Cos(angle) * r, Sin(angle) * r - 3, seed + i, false, on, halo: true);
                    }
                    FxLayers.Light(o, FxRamp.Bolt, r * 2.2f, 0.7f * StormCallerBlink(t), 0, 6);
                    return 0.3f;
                }

                // One tree of the wood. Fifty of them in five seconds, so each is a trunk, a root and its trace.
                case "thunder_storm":
                {
                    float r = R > 0 ? R : 19;
                    StormCallerSky(o, t, 0, 0, 0, 100 + 24 * Rnd(seed, 0, 244), seed);
                    if (t < 0.08f) Put(o, FxShape.Glint, FxRamp.Bolt, 17, 2, 0, 0);
                    StormCallerFoot(o, t, 0.01f, 0, 0, r, seed + 2, 2, 3, seed % 3 == 0);
                    return 0.55f;
                }
            }
            return -1;
        }

        // ---- a buff that is running ----

        static float StormCallerLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed, tick = StormCallerTick(t);
            switch (skill)
            {
                // Its signs going round, each at its own pace; now and then two are near enough and it jumps.
                case "static_charge":
                {
                    (float X, float Y) At(int i)
                    {
                        float a = t * (110 + 34 * i) + i * 120 + 20 * (float)Math.Sin(t * 3 + i);
                        return (Cos(a) * 12, Body + 1 + 4 * i - 4 + Sin(a) * 5);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        var (x, y) = At(i);
                        Put(o, FxShape.Plus, i == 1 ? FxRamp.Violet : FxRamp.Bolt, i == 1 ? 3 : 5, 0, x, y, 0.9f);
                    }
                    float p = t / 0.55f;
                    int n = (int)Math.Floor(p);
                    if ((p - n) * 0.55f < 0.12f)
                    {
                        var a = At(n % 3);
                        var b = At((n + 1) % 3);
                        Zap(o, t, a.X, a.Y, b.X, b.Y, seed + n);
                    }
                    return 1;
                }

                // A torn collar of cloud going round them with a bolt inside it; it drops one to the floor when it can.
                case "storm_mantle":
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float a = -t * 150 + i * 60, x = Cos(a) * 15, y = Body + 1 + Sin(a) * 6;
                        bool behind = Sin(a) > 0.1f;
                        if (i % 2 == 0) Put(o, FxShape.Plume, FxRamp.Smoke, 11, (i + (int)(t * 4)) % 4, x, y, 0.85f, 0, behind);
                        else if ((tick + i) % 5 < 3) Put(o, FxShape.Bolt, i == 3 ? FxRamp.Violet : FxRamp.Bolt, 12, (tick + i) % 6, x, y, 1, (float)Math.Atan2(Cos(a) * 6, -Sin(a) * 15) * Deg, behind);
                    }
                    float p = t / 0.7f;
                    int n = (int)Math.Floor(p);
                    float on = StormCallerBlink((p - n) * 0.7f), at = 360 * Rnd(seed, n, 250);
                    if (on > 0)
                    {
                        Zap(o, t, Cos(at) * 14, Body + 2 + Sin(at) * 6, Cos(at) * 21, Sin(at) * 12 - 1, seed + n, false, on, halo: true);
                        Put(o, FxShape.Glint, FxRamp.Violet, 5, 1, Cos(at) * 21, Sin(at) * 12 - 1);
                    }
                    return 1;
                }

                // The rim at its true reach, grit hung over the floor inside it, and arcs that hop along the edge.
                case "static_field":
                {
                    Put(o, FxShape.Dashes, FxRamp.Bolt, SkillFxArt.Even(2 * FieldReach), (int)(t * 4) & 1, 0, 0, 0.45f, 0, true);
                    for (int i = 0; i < 5; i++)
                    {
                        Spot(seed, i, 5, FieldReach * 0.8f, out float x, out float y);
                        Put(o, FxShape.Chunk, FxRamp.Smoke, 3, 4 + (i & 3), x + ((tick + i) % 5 == 0 ? 0.7f : 0), y + 7 + 2 * (float)Math.Sin(t * 2.4f + i * 1.7f), 0.85f);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float p = t / 0.6f + 0.5f * k;
                        int n = (int)Math.Floor(p);
                        float on = StormCallerBlink((p - n) * 0.6f), a = 360 * Rnd(seed + k, n, 251), b = a + 26;
                        if (on > 0) Zap(o, t, Cos(a) * FieldReach, Sin(a) * FieldReach, Cos(b) * FieldReach, Sin(b) * FieldReach, seed + n, false, on, halo: k == 0);
                        else if (k == 1 && (p - n) * 0.6f < 0.4f) Put(o, FxShape.Tether, FxRamp.Violet, SkillFxArt.Step4(FieldReach * 0.8f), 3 - (tick & 3), Cos(a) * FieldReach * 0.55f, Sin(a) * FieldReach * 0.55f, 0.6f, a, true);
                    }
                    return 1;
                }
            }
            return -1;
        }
    }
}
