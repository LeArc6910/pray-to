using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The cryomancer's reworked effects (Docs/PlayerMotion.md 4): ice grows, stands dead still, and breaks. Six-sided
    // crystals and standing spikes, never the warden's square signs; nothing burns or flickers, and what is broken falls
    // to the floor as splinters. The times are the motions' (HeroArt.Skills.Cryomancer.cs): the fist that closes is the
    // moment the ice goes.
    static partial class SkillFx
    {
        static partial void CryomancerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = CryomancerCast(skill, c, t, o); break;
                case FxProgram.Hit: life = CryomancerHit(skill, c, t, o); break;
                case FxProgram.Shot: life = CryomancerShot(skill, c, t, o); break;
                case FxProgram.Loop: life = CryomancerLoop(skill, c, t, o); break;
            }
        }

        const FxRamp CryomancerIce = FxRamp.Cold, CryomancerMist = FxRamp.Mist;

        // ---- What everything here is made of ----

        // How far a crystal has grown: it shoots up a little past its size and settles.
        static float CryomancerGrow(float t, float from, float life)
        {
            float u = U(t, from, from + life);
            return Out(u) * (1 + 0.16f * (float)Math.Sin(u * Math.PI));
        }

        // Degrees between two directions, 0 to 180.
        static float CryomancerApart(float a, float b)
        {
            float d = Math.Abs(a - b) % 360;
            return d > 180 ? 360 - d : d;
        }

        // A line from one point to another, pointed at both ends.
        static void CryomancerLine(List<FxStamp> o, FxRamp ramp, float x0, float y0, float x1, float y1, int frame, float alpha, bool ground)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 3 || alpha <= 0.03f) return;
            Put(o, FxShape.Cut, ramp, CutLength(length), frame, (x0 + x1) / 2, (y0 + y1) / 2, alpha, (float)Math.Atan2(dy, dx) * Deg, ground);
        }

        // A six-sided crystal's outline drawn a side at a time (grow 0 to 1). Burst, its sides fly apart turning.
        static void CryomancerHex(List<FxStamp> o, FxRamp ramp, float reach, float grow, float alpha, float turn, float cx, float cy, int frame = 1, bool ground = false,
            float burst = 0, float squash = 1)
        {
            if (alpha <= 0.03f) return;
            for (int i = 0; i < 6; i++)
            {
                float own = U(grow * 6, i, i + 1);
                if (own <= 0) continue;
                float a = turn + i * 60, b = a + 60, away = burst * reach * (0.5f + 0.2f * (i % 3));
                float ox = Cos(a + 30) * away, oy = Sin(a + 30) * away * squash;
                float x0 = Cos(a) * reach, y0 = Sin(a) * reach * squash, x1 = Cos(b) * reach, y1 = Sin(b) * reach * squash;
                if (burst > 0)
                {
                    float mx = (x0 + x1) / 2, my = (y0 + y1) / 2, spin = burst * (i % 2 == 0 ? 80 : -110), k = 1 - 0.5f * burst;
                    float hx = (x1 - x0) / 2 * k, hy = (y1 - y0) / 2 * k;
                    float rx = hx * Cos(spin) - hy * Sin(spin), ry = hx * Sin(spin) + hy * Cos(spin);
                    (x0, y0, x1, y1) = (mx - rx, my - ry, mx + rx, my + ry);
                }
                CryomancerLine(o, ramp, cx + ox + x0, cy + oy + y0, cx + ox + x0 + (x1 - x0) * own, cy + oy + y0 + (y1 - y0) * own, frame, alpha, ground);
            }
        }

        // A snow crystal: six arms growing out of the middle with barbs coming out along them, in pairs.
        static void CryomancerFlake(List<FxStamp> o, FxRamp ramp, float reach, float grow, float alpha, float turn, float cx, float cy, int barbs = 1, int frame = 1, bool ground = false)
        {
            if (grow <= 0.02f || alpha <= 0.03f) return;
            for (int arm = 0; arm < 6; arm++)
            {
                float a = turn + arm * 60, long_ = reach * Math.Min(1, grow * 1.15f);
                CryomancerLine(o, ramp, cx + Cos(a) * 2, cy + Sin(a) * 2, cx + Cos(a) * long_, cy + Sin(a) * long_, frame, alpha, ground);
                for (int k = 0; k < barbs; k++)
                {
                    float at = barbs == 1 ? 0.55f : 0.4f + 0.3f * k, own = U(grow, at, Math.Min(1, at + 0.3f));
                    if (own <= 0) continue;
                    float bx = cx + Cos(a) * reach * at, by = cy + Sin(a) * reach * at, size = reach * (0.34f - 0.08f * k) * own;
                    for (int side = -1; side <= 1; side += 2)
                        CryomancerLine(o, ramp, bx, by, bx + Cos(a + side * 60) * size, by + Sin(a + side * 60) * size, frame & ~3 | 1, alpha, ground);
                }
            }
        }

        // One spike standing on the floor at a point, its foot there and its point up, leaning to the right by so many
        // degrees. Kind 1 is a slim lance, 2 a stout gem.
        static void CryomancerSpike(List<FxStamp> o, float x, float y, float tall, float lean, int kind, float alpha = 1)
        {
            int size = 2 * (int)Math.Round(tall / 2);
            if (size < 4) return;
            float a = 90 - lean;
            Put(o, FxShape.Shard, CryomancerIce, size, kind, x + Cos(a) * size * 0.42f, y + Sin(a) * size * 0.42f, alpha, a);
        }

        // A growth of ice from its first moment to its splinters: it shoots up (born), stands, trembles just before it
        // goes, and breaks (gone) into chips that fly toward an angle and drop. Sides: how many small spikes beside it.
        // Topple is how far it falls over that way (in pixels to the right) in the moment before it breaks.
        static void CryomancerPillar(List<FxStamp> o, float t, float born, float gone, float x, float y, float tall, float lean, int kind, int sides, int chips, float toward, int seed,
            float topple = 0)
        {
            if (t < born) return;
            if (t < gone)
            {
                float up = CryomancerGrow(t, born, 0.1f), height = tall * up;
                if (t > gone - 0.14f && topple == 0) x += ((int)(t * 50) & 1) == 0 ? 0.7f : -0.7f;
                if (topple != 0)
                {
                    float fall = U(t, gone - 0.2f, gone);
                    lean += topple * 62 * fall * fall;
                    height *= 1 - 0.35f * (1 - Math.Abs(topple)) * fall * fall;
                }
                float beside = U(t, born + 0.05f, born + 0.14f);
                int hand = (seed & 1) == 0 ? 1 : -1;
                float wide = 1 + tall * 0.05f;
                if (sides > 1) CryomancerSpike(o, x - hand * wide, y + 1, height * 0.6f * beside, lean - hand * 27, 1);
                CryomancerSpike(o, x, y, height, lean, kind);
                if (sides > 0) CryomancerSpike(o, x + hand * wide, y - 1, height * 0.52f * beside, lean + hand * 25, 2);
                if (sides > 2) CryomancerSpike(o, x - hand * wide * 0.8f, y - 2, height * 0.38f * beside, lean - hand * 14, 2);
                return;
            }
            for (int j = 0; j < chips; j++)
            {
                float own = 0.36f + 0.16f * Rnd(seed, j, 801), u = (t - gone) / own;
                if (u >= 1) continue;
                float a = toward + (Rnd(seed, j, 802) - 0.5f) * 130, far = (8 + 16 * Rnd(seed, j, 803)) * Out(u), high = tall * (0.2f + 0.6f * j / Math.Max(1, chips - 1f));
                float px = x + topple * tall * 0.5f + Cos(a) * far, py = y + Sin(a) * far * 0.7f + high * (1 - u * u) * (1 - 0.6f * Math.Abs(topple)) + 7 * (float)Math.Sin(u * Math.PI);
                Put(o, FxShape.Shard, CryomancerIce, 4 + (int)(tall * 0.12f) + (j & 1) * 2, j % 3 == 0 ? 2 : 0, px, py, Math.Min(1, 2.4f - 2.4f * u), a + u * (j % 2 == 0 ? 220 : -260));
            }
        }

        // Growths standing in a ring round the middle (or part of one: cone), leaning outward, the furthest up the
        // screen drawn first. They come up spreading from one side (start) and go the same way.
        static void CryomancerCrown(List<FxStamp> o, int count, float t, float from, float spread, float until, float wave, float R, float tall, int seed, float start, float cone = 360,
            int sides = 0, int chips = 2)
        {
            for (int k = 0; k < count; k++)
            {
                float a = 90 + ((k & 1) == 0 ? 1 : -1) * ((k + 1) / 2) * 360f / count, apart = CryomancerApart(a, start);
                if (apart * 2 > cone + 1) continue;
                a += (Rnd(seed, k, 811) - 0.5f) * 120 / count;
                float far = R * (0.94f + 0.12f * Rnd(seed, k, 812)), high = tall * (0.78f + 0.44f * Rnd(seed, k, 813));
                CryomancerPillar(o, t, from + spread * apart / 180, until + wave * apart / 180, Cos(a) * far, Sin(a) * far, high, Cos(a) * 22, k % 3 == 0 && tall < 26 ? 2 : 1, sides, chips, a, seed + k * 7);
            }
        }

        // Snow in the air that does not fall: each grain where it was, winking one after another.
        static void CryomancerHung(List<FxStamp> o, int count, float t, float from, float until, float R, int seed, float cy)
        {
            if (!In(t, from, until)) return;
            for (int i = 0; i < count; i++)
            {
                Spot(seed + 17, i, count, R, out float x, out float y);
                float born = from + 0.4f * Rnd(seed, i, 821), high = cy + 14 * Rnd(seed, i, 822);
                if (t < born) continue;
                bool winks = Frac(t * 0.9f + Rnd(seed, i, 823)) < 0.14f;
                if (winks) Put(o, FxShape.Glint, CryomancerIce, 5, 0, x, y * 0.85f + high);
                else Put(o, FxShape.Dot, CryomancerIce, 1 + i % 2, 3, x, y * 0.85f + high, 0.85f);
            }
        }

        // Diamond dust: what broken ice comes down as, slowly, turning into the light.
        static void CryomancerDust(List<FxStamp> o, int count, float t, float from, float until, float R, float high, int seed, float cx = 0, float cy = 0)
        {
            if (!In(t, from, until)) return;
            for (int i = 0; i < count; i++)
            {
                float start = from + (until - from) * 0.4f * Rnd(seed, i, 831), u = (t - start) / ((until - from) * 0.6f);
                if (u < 0 || u >= 1) continue;
                Spot(seed + 5, i, count, R, out float x, out float y);
                float px = cx + x + 2.5f * (float)Math.Sin(u * 5 + i), py = cy + y * 0.85f + high * (1 - u), alpha = Math.Min(1, 3 - 3 * u);
                if (Frac(t * 1.7f + i * 0.37f) < 0.2f) Put(o, FxShape.Glint, CryomancerIce, i % 4 == 0 ? 7 : 5, 0, px, py, alpha);
                else Put(o, FxShape.Dot, CryomancerIce, i % 3 == 0 ? 2 : 1, i % 2 + 2, px, py, 0.9f * alpha);
            }
        }

        // Cold breath: powder snow blown out from the middle, slowing and going out grain by grain. (A smoke puff in ice
        // colours reads as a stone.)
        static void CryomancerBreath(List<FxStamp> o, int count, float t, float from, float to, float near, float far, int seed, int size, float alpha, float cx = 0, float cy = 0, float rise = 6)
        {
            if (!In(t, from, to)) return;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from) / ((to - from) * (0.6f + 0.4f * Rnd(seed, i, 851)));
                if (u >= 1) continue;
                float a = (i + Rnd(seed, i, 852)) / count * 360, at = near + (far - near) * Out(u) * (0.6f + 0.4f * Rnd(seed, i, 853)), dim = Math.Min(1, (0.5f + alpha) * (2 - 2 * u));
                float px = cx + Cos(a) * at, py = cy + Sin(a) * at * 0.8f + rise * u;
                if (u < 0.35f && i % 2 == 0) Put(o, FxShape.Streak, CryomancerIce, size + 2, 1, px, py, dim, a);
                else Put(o, FxShape.Dot, CryomancerIce, i % 3 == 0 ? 3 : 2, 2 + (i & 1), px, py, dim);
            }
        }

        // The floor white with rime, spreading out fast and going off slowly.
        static void CryomancerRime(List<FxStamp> o, float t, float from, float until, float R, int seed, float cx = 0, float cy = 0, float alpha = 1)
        {
            if (!In(t, from, until)) return;
            Put(o, FxShape.Wash, CryomancerIce, SkillFxArt.Step4(2 * R * (0.3f + 0.7f * Out(U(t, from, from + 0.22f)))), seed & 3, cx, cy, alpha * U(until - t, 0, 0.3f), 0, true);
        }

        // ---- Used ----

        static float CryomancerCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            // The staff's stone when it is thrust out.
            float hx = dx * 15, hy = Body + dy * 13;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: a small crystal is whole at the staff's end for a blink, and the bolt goes through it.
                case "ice_bolt":
                {
                    const float loose = 0.08f;
                    Gather(o, CryomancerIce, t, loose, 14, 5, seed, hx, hy);
                    if (t < loose) Put(o, FxShape.Shard, CryomancerIce, 4 + 2 * (int)(t / loose * 3), 2, hx, hy, 1, face);
                    float burst = Out(U(t, loose + 0.08f, 0.44f));
                    CryomancerHex(o, CryomancerIce, 9, t / loose, 1 - burst, face, hx, hy, burst: burst);
                    if (In(t, loose, loose + 0.12f)) Put(o, FxShape.Glint, CryomancerIce, t < loose + 0.06f ? 11 : 7, 2, hx, hy);
                    Fly(o, FxShape.Shard, CryomancerIce, 5, 0, 6, t, loose, 0.34f, 4, 24, seed, hop: 4, cx: hx, cy: hy, aimed: true, cone: 110, toward: face);
                    CryomancerBreath(o, 3, t, loose, 0.6f, 2, 9, seed, 6, 0.45f, hx - dx * 4, hy - dy * 4, 4);
                    if (In(t, loose, 0.25f)) FxLayers.Light(o, CryomancerIce, 30, 0.8f * (1 - U(t, loose, 0.25f)), hx, hy);
                    return 0.6f;
                }
                // 3: the staff's foot knocks once and a low crown of rime comes up round it, then snaps.
                case "rime_ring":
                {
                    const float knock = 0.09f;
                    if (t < knock) Put(o, FxShape.Glint, CryomancerIce, 7, 1, 5, Body + 10);
                    Gather(o, CryomancerIce, t, knock, 22, 5, seed, 0, 0);
                    CryomancerRime(o, t, knock, 0.9f, R * 0.94f, seed, alpha: 0.9f);
                    if (In(t, knock, 0.4f)) Put(o, FxShape.Edge, CryomancerIce, SkillFxArt.Even(2 * R * (0.25f + 0.75f * Out(U(t, knock, 0.22f)))), t < 0.2f ? 2 : 1, 0, 0, 1 - U(t, 0.24f, 0.4f), 0, true);
                    CryomancerCrown(o, 11, t, 0.13f, 0.1f, 0.52f, 0.06f, R - 6, 16, seed, face, sides: 1);
                    if (In(t, knock, 0.4f)) FxLayers.Light(o, CryomancerIce, R * 1.4f, 0.7f * (1 - U(t, knock, 0.4f)));
                    CryomancerDust(o, 5, t, 0.5f, 0.95f, R * 0.8f, 9, seed);
                    return 0.95f;
                }
                // 5: plates of ice come in from all round and shut on the body, one outline round them; it stays.
                case "ice_armor":
                {
                    const float shut = 0.3f;
                    float ax = c.AwayX, ay = c.AwayY + Body;
                    if (t < shut + 0.24f)
                    {
                        float u = U(t, 0, shut), far = 32 - 21 * u * u, alpha = 0.35f + 0.65f * u;
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 60 + 30 + 40 * (1 - u);
                            Put(o, FxShape.Shard, CryomancerIce, 12, 2, ax + Cos(a) * far, ay + Sin(a) * far, alpha * (1 - U(t, shut + 0.1f, shut + 0.24f)), a + 90);
                        }
                    }
                    if (t < 0.12f) CryomancerFlake(o, CryomancerIce, 12, 1, 1 - U(t, 0.02f, 0.12f), 0, ax, ay, 0);
                    if (In(t, shut, 0.8f))
                    {
                        CryomancerHex(o, CryomancerIce, 15, 1, 1 - U(t, 0.5f, 0.8f), 30, ax, ay, t < shut + 0.08f ? 2 : 1);
                        if (t < shut + 0.18f) Put(o, FxShape.Glint, CryomancerIce, t < shut + 0.08f ? 13 : 7, 2, ax + 5, ay + 6);
                    }
                    FxLayers.Shock(o, CryomancerIce, t, shut, 20, c.AwayX, c.AwayY, 0.3f, true);
                    Fly(o, FxShape.Shard, CryomancerIce, 4, 0, 6, t, shut, 0.4f, 12, 26, seed, hop: 6, cx: ax, cy: ay, aimed: true);
                    CryomancerBreath(o, 4, t, shut, 0.84f, 8, 17, seed, 6, 0.4f, ax, ay - 6, 2);
                    if (In(t, shut, 0.55f)) FxLayers.Light(o, CryomancerIce, 40, 0.8f * (1 - U(t, shut, 0.55f)), ax, ay);
                    return 0.84f;
                }
                // 8: the staff's end drags rime across the floor; it runs off that way, spikes coming up along it.
                case "ice_field":
                {
                    const float swept = 0.09f;
                    Sweep(o, CryomancerIce, t, 0.0f, 0.24f, 20, 130, 0, 2, face, false, 0.9f);
                    float run = Out(U(t, swept, 0.34f));
                    for (int i = 0; i < 4; i++)
                    {
                        float at = 14 + i * 16;
                        if (!In(t, swept + i * 0.05f, 0.95f) || run * 70 < at - 8) continue;
                        Put(o, FxShape.Wash, CryomancerIce, 20 + 4 * i, (seed + i) & 3, dx * at, dy * at, U(0.95f - t, 0, 0.25f), 0, true);
                    }
                    CryomancerLine(o, CryomancerIce, dx * 8, dy * 8, dx * (8 + 62 * run), dy * (8 + 62 * run), t < 0.4f ? 2 : 1, t < swept ? 0 : 1 - U(t, 0.45f, 0.8f), true);
                    for (int k = 0; k < 9; k++)
                    {
                        // From the top of the screen down, so the near ones stand in front.
                        int i = dy > 0 ? 8 - k : k;
                        float at = 16 + i * 6.5f, side = (i % 2 == 0 ? 1 : -1) * (3 + i * 0.9f), born = swept + 0.02f + i * 0.026f;
                        float x = dx * at - dy * side, y = dy * at + dx * side;
                        CryomancerPillar(o, t, born, 0.56f + i * 0.02f, x, y, 9 + i * 1.1f, dx * 24 + (dx * side > 0 ? 8 : -8), i % 3 == 0 ? 1 : 2, 0, 2, face, seed + i);
                    }
                    CryomancerFlake(o, CryomancerIce, 15, U(t, swept, 0.24f), 1 - U(t, 0.5f, 0.75f), face + 30, dx * 66, dy * 66, ground: true);
                    CryomancerBreath(o, 4, t, swept, 0.7f, 4, 15, seed, 7, 0.4f, dx * 26, dy * 26, 3);
                    if (In(t, swept, 0.5f)) FxLayers.Light(o, CryomancerIce, 48, 0.7f * (1 - U(t, 0.25f, 0.5f)), dx * 36, dy * 36);
                    return 1.0f;
                }
                // 11: two palms press the cold into the floor: one great snow crystal and a ring of ice, and the fist breaks it.
                case "deep_freeze":
                {
                    const float press = 0.1f, fist = 0.78f;
                    Gather(o, CryomancerIce, t, press, 34, 9, seed, 0, 14);
                    if (t < press) Put(o, FxShape.Glint, CryomancerIce, 9, 1, 0, 24);
                    CryomancerRime(o, t, press, 1.2f, Math.Min(64, R * 0.76f), seed);
                    float grow = Out(U(t, press, 0.32f)), off = 1 - U(t, fist, 1.05f);
                    CryomancerFlake(o, CryomancerIce, R * 0.92f, grow, t < press ? 0 : off, 30, 0, 0, 1, t < 0.3f ? 2 : t < fist ? 1 : 5, true);
                    CryomancerHex(o, CryomancerIce, R * 0.36f, U(t, 0.16f, 0.32f), t < 0.16f ? 0 : off, 30, 0, 0, 1, true);
                    CryomancerCrown(o, 11, t, 0.2f, 0.14f, fist, 0.05f, R * 0.66f, 23, seed, face, sides: 1);
                    Reach(o, CryomancerIce, t, press, R, 2, 0.4f, true, 0);
                    FxLayers.Shock(o, CryomancerIce, t, fist, R * 0.7f, life: 0.32f, ground: true);
                    if (In(t, press, 0.5f)) FxLayers.Light(o, CryomancerIce, R * 1.2f, 0.8f * (1 - U(t, 0.2f, 0.5f)));
                    if (In(t, fist, fist + 0.2f)) FxLayers.Light(o, CryomancerIce, R, 0.8f * (1 - U(t, fist, fist + 0.2f)), 0, 0, 3);
                    CryomancerDust(o, 9, t, fist, 1.2f, R * 0.7f, 12, seed);
                    return 1.2f;
                }
                // 15: the spear is thrown through three crystals set in its way, and they ring apart one by one.
                case "frost_spear":
                {
                    const float thrown = 0.09f;
                    Gather(o, CryomancerIce, t, thrown, 22, 7, seed, -dx * 4, Body + 5 - dy * 4);
                    if (t < thrown) Put(o, FxShape.Spear, CryomancerIce, 14 + 4 * (int)(t / thrown * 4), 0, dx * 2, Body + 5 + dy * 2, 1, face);
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 16 + i * 15, through = thrown + i * 0.045f, reach = 8 + i * 3;
                        if (!In(t, through - 0.03f, through + 0.5f)) continue;
                        float burst = Out(U(t, through + 0.12f, through + 0.5f)), alpha = 1 - burst;
                        // Seen from the side: flat along the way it is thrown.
                        for (int s = 0; s < 6; s++)
                        {
                            float a = s * 60, b = a + 60, ox = Cos(a + 30) * burst * reach;
                            float across0 = Cos(a) * reach, along0 = Sin(a) * reach * 0.35f, across1 = Cos(b) * reach, along1 = Sin(b) * reach * 0.35f;
                            float px = dx * (at + burst * 8) - dy * ox, py = Body + dy * (at + burst * 8) + dx * ox;
                            CryomancerLine(o, CryomancerIce, px + dx * along0 - dy * across0, py + dy * along0 + dx * across0, px + dx * along1 - dy * across1, py + dy * along1 + dx * across1,
                                t < through + 0.06f ? 2 : 1, alpha, false);
                        }
                        if (In(t, through, through + 0.09f)) Put(o, FxShape.Glint, CryomancerIce, 9, 2, dx * at, Body + dy * at);
                    }
                    Fly(o, FxShape.Streak, CryomancerIce, 14, 2, 5, t, thrown, 0.22f, 8, 46, seed, cy: Body, aimed: true, cone: 22, toward: face);
                    Fly(o, FxShape.Shard, CryomancerIce, 6, 0, 8, t, thrown + 0.05f, 0.45f, 12, 46, seed + 3, hop: 7, cy: Body, aimed: true, cone: 70, toward: face);
                    CryomancerBreath(o, 5, t, thrown, 0.75f, 3, 14, seed, 7, 0.45f, -dx * 7, 2 - dy * 7, 3);
                    CryomancerLine(o, CryomancerIce, dx * 6, dy * 6, dx * 54, dy * 54, t < 0.3f ? 1 : 5, t < thrown ? 0 : 1 - U(t, 0.3f, 0.8f), true);
                    if (In(t, thrown, 0.35f)) FxLayers.Light(o, CryomancerIce, 46, 0.9f * (1 - U(t, thrown, 0.35f)), dx * 24, Body + dy * 24);
                    return 0.86f;
                }
                // 19: nothing grows here. The fist closes and everything is broken at once, twice.
                case "shatter":
                {
                    const float fist = 0.1f, again = 0.36f;
                    // The floor under them is a pane struck once: spokes, and the pieces between them, which slide apart.
                    const int spokes = 7;
                    float slid = Out(U(t, fist, 0.6f)), pane = 1 - U(t, 0.35f, 0.95f);
                    int thin = t < 0.22f ? 2 : t < 0.5f ? 1 : 5;
                    for (int i = 0; i < spokes; i++)
                    {
                        float a0 = i * 360f / spokes + 24 * Rnd(seed, i, 841), a1 = (i + 1) * 360f / spokes + 24 * Rnd(seed, (i + 1) % spokes, 841);
                        float far = R * (0.62f + 0.3f * Rnd(seed, i, 842)) * (t < fist ? 0.5f + 0.5f * t / fist : 1);
                        CryomancerLine(o, CryomancerIce, Cos(a0) * 5, Sin(a0) * 5, Cos(a0) * far, Sin(a0) * far, thin, pane, true);
                        // Each spoke forks once, and out at the rim a slab of the pane comes loose.
                        float fork = far * (0.42f + 0.16f * Rnd(seed, i, 843)), aside = a0 + ((i & 1) == 0 ? 34 : -34);
                        CryomancerLine(o, CryomancerIce, Cos(a0) * fork, Sin(a0) * fork, Cos(a0) * fork + Cos(aside) * far * 0.4f, Sin(a0) * fork + Sin(aside) * far * 0.4f, thin, pane, true);
                        if (t < fist) continue;
                        float mid = (a0 + a1) / 2, half = (a1 - a0) * 0.3f, away = slid * 11, turn = slid * (i % 2 == 0 ? 7 : -9), rim = R * (0.6f + 0.1f * Rnd(seed, i, 844));
                        float ox = Cos(mid) * away, oy = Sin(mid) * away;
                        CryomancerLine(o, CryomancerIce, Cos(mid - half) * (rim + turn) + ox, Sin(mid - half) * (rim + turn) + oy, Cos(mid + half) * (rim - turn) + ox, Sin(mid + half) * (rim - turn) + oy, thin, pane, true);
                    }
                    CryomancerHex(o, CryomancerIce, 24, 1, t < fist ? 1 : 1 - U(t, 0.2f, 0.5f), 0, 0, Body, 2, false, Out(U(t, fist, 0.5f)));
                    if (In(t, fist, fist + 0.1f)) Put(o, FxShape.Glint, CryomancerIce, 17, 2, dx * 3, Body + 2);
                    FxLayers.Shock(o, CryomancerIce, t, fist, R / 1.3f, life: 0.36f);
                    Fly(o, FxShape.Shard, CryomancerIce, 14, 2, 10, t, fist, 0.42f, 10, R * 0.95f, seed, hop: 8, cy: Body, aimed: true);
                    Fly(o, FxShape.Shard, CryomancerIce, 8, 0, 12, t, fist + 0.03f, 0.5f, 8, R * 0.75f, seed + 9, hop: 14, cy: Body, aimed: true);
                    // And what lies about goes a second time, in five places.
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72 + 36, x = Cos(a) * R * 0.6f, y = Sin(a) * R * 0.6f, at = again + i * 0.035f;
                        if (In(t, at, at + 0.09f)) Put(o, FxShape.Glint, CryomancerIce, 11, 2, x, y + 4);
                        Fly(o, FxShape.Shard, CryomancerIce, 6, 0, 5, t, at, 0.4f, 2, 24, seed + i * 5, hop: 9, cx: x, cy: y + 3, aimed: true);
                    }
                    if (In(t, fist, 0.35f)) FxLayers.Light(o, CryomancerIce, R * 1.3f, 1 - U(t, fist, 0.35f), 0, 0, 3);
                    if (In(t, again, 0.7f)) FxLayers.Light(o, CryomancerIce, R, 0.6f * (1 - U(t, again, 0.7f)));
                    CryomancerDust(o, 8, t, 0.6f, 1.15f, R * 0.7f, 12, seed);
                    return 1.15f;
                }
                // 23: heaved up out of the floor from the middle outward: five growths where the wall is, a crest of light along it.
                case "ice_wall":
                {
                    const float heave = 0.1f, sinks = 1.2f;
                    CryomancerLine(o, CryomancerIce, dx * 6, dy * 6, dx * WallAhead * Math.Min(1, t / heave), dy * WallAhead * Math.Min(1, t / heave), 2, 1 - U(t, 0.4f, 0.7f), true);
                    float half = 2.5f * WallStep * Out(U(t, heave * 0.4f, 0.28f)), wx = dx * WallAhead, wy = dy * WallAhead;
                    CryomancerLine(o, CryomancerIce, wx + dy * half, wy - dx * half, wx - dy * half, wy + dx * half, t < 0.4f ? 3 : 1, 1 - U(t, 1.0f, 1.4f), true);
                    for (int i = -1; i <= 1; i++) CryomancerRime(o, t, heave, 1.5f, 22, seed + i + 1, wx - dy * i * 26, wy + dx * i * 26);
                    for (int k = 0; k < 5; k++)
                    {
                        int from = dx >= 0 ? 2 - k : k - 2;
                        float born = heave + Math.Abs(from) * 0.05f, x = wx - dy * from * WallStep + dx * ((from & 1) == 0 ? 3 : -4), y = wy + dx * from * WallStep - 5;
                        if (!In(t, born, 1.52f)) continue;
                        // It settles into the wall that stands there, from the ends in.
                        float left = 1 - U(t, sinks - Math.Abs(from) * 0.05f, 1.5f), tall = (44 - 5 * Math.Abs(from)) * (0.7f + 0.3f * Math.Abs(dy)) * left, jut = Math.Sign(from) * -dy * 6 + dx * ((from & 1) == 0 ? 7 : -7);
                        CryomancerPillar(o, t, born, 9, x, y, tall, jut, from % 2 == 0 ? 2 : 1, 3, 0, 0, seed + k);
                        if (In(t, born + 0.08f, born + 0.24f)) Put(o, FxShape.Glint, CryomancerIce, t < born + 0.15f ? 11 : 7, 2, x, y + (32 + 8 * Math.Abs(dy)));
                        if (In(t, born, born + 0.4f))
                            for (int side = -1; side <= 1; side += 2)
                                Put(o, FxShape.Smoke, CryomancerIce, 8, Math.Min(3, (int)(U(t, born, born + 0.4f) * 4)), x + side * (5 + 7 * U(t, born, born + 0.4f)), y + 2, 0.5f * (1 - U(t, born, born + 0.4f)));
                        // The crest.
                        float gleam = 0.62f + (from + 2) * 0.05f;
                        if (In(t, gleam, gleam + 0.12f)) Put(o, FxShape.Glint, CryomancerIce, 9, 1, x + 2, y + 24);
                    }
                    Fly(o, FxShape.Shard, CryomancerIce, 7, 0, 12, t, heave, 0.55f, 6, 44, seed, hop: 22, cx: wx, cy: wy, aimed: true);
                    float sign = U(t, 0.02f, 0.14f);
                    CryomancerHex(o, CryomancerIce, 13, sign, 1 - U(t, 0.2f, 0.5f), 0, dx * 13, 14 + dy * 8, burst: Out(U(t, 0.2f, 0.5f)));
                    if (In(t, heave, 0.5f)) FxLayers.Light(o, CryomancerIce, 70, 1 - U(t, 0.2f, 0.5f), wx, wy, 2);
                    if (In(t, 0.3f, 1.4f)) FxLayers.Light(o, CryomancerIce, 60, 0.5f * (1 - U(t, 0.9f, 1.4f)), wx, wy);
                    CryomancerDust(o, 8, t, 0.7f, 1.55f, 34, 22, seed, wx, wy);
                    return 1.56f;
                }
                // 28: a crystal is grown in the air beside the hand, and what was in it comes out on wings.
                case "frost_spirit":
                {
                    const float hatch = 0.62f;
                    float sx = c.AwayX - 11, sy = c.AwayY + 18;
                    // Snow winding in.
                    if (t < hatch)
                        for (int i = 0; i < 14; i++)
                        {
                            float u = Frac(t * 1.7f + i / 14f), a = i * 137.5f + 260 * u, far = 34 * (1 - u) + 4;
                            Put(o, FxShape.Dot, CryomancerIce, u < 0.5f ? 1 : 2, u < 0.4f ? 2 : 3, sx + Cos(a) * far, sy + Sin(a) * far * 0.75f, Math.Min(1, 0.3f + 1.2f * u));
                        }
                    // The crystal: six slim lances round a stout one, set one at a time.
                    if (In(t, 0.04f, hatch))
                    {
                        CryomancerHex(o, CryomancerIce, 15, U(t, 0.04f, 0.36f), 1, 30, sx, sy);
                        for (int i = 0; i < 6; i++)
                        {
                            float up = CryomancerGrow(t, 0.1f + i * 0.05f, 0.09f), a = 90 + i * 60;
                            int size = 2 * (int)Math.Round(6 * up);
                            if (size >= 4) Put(o, FxShape.Shard, CryomancerIce, size, 1, sx + Cos(a) * (3 + size * 0.42f), sy + Sin(a) * (3 + size * 0.42f), 1, a);
                        }
                        float shake = t > hatch - 0.12f ? (((int)(t * 50) & 1) == 0 ? 0.8f : -0.8f) : 0;
                        int core = 2 * (int)Math.Round((4 + 6 * U(t, 0.1f, 0.5f)) * 1f);
                        Put(o, FxShape.Shard, CryomancerIce, core, 2, sx + shake, sy, 1, 90);
                    }
                    // Out of it.
                    if (In(t, hatch, 1.42f))
                    {
                        float open = CryomancerGrow(t, hatch, 0.16f), beat = 14 * (float)Math.Sin((t - hatch) * 11), gone = 1 - U(t, 1.12f, 1.42f), lift = 5 * U(t, hatch, 1.2f);
                        for (int side = -1; side <= 1; side += 2)
                            for (int k = 3; k >= 0; k--)
                            {
                                float a = side > 0 ? 58 - k * 27 + beat : 122 + k * 27 - beat;
                                int size = 2 * (int)Math.Round((11 - k * 1.6f) * open);
                                if (size >= 4) Put(o, FxShape.Shard, CryomancerIce, size, 1, sx + Cos(a) * (3 + size * 0.42f), sy + lift + Sin(a) * (3 + size * 0.42f), gone, a);
                            }
                        Put(o, FxShape.Shard, CryomancerIce, 14, 2, sx, sy + lift - 3, gone, -90);
                        Put(o, FxShape.Glint, CryomancerIce, t < hatch + 0.12f ? 17 : ((int)(t * 8) & 1) == 0 ? 7 : 5, t < hatch + 0.12f ? 2 : 1, sx, sy + lift + 5, gone);
                    }
                    if (t >= hatch) CryomancerHex(o, CryomancerIce, 15, 1, 1 - U(t, hatch, 1.05f), 30, sx, sy, burst: Out(U(t, hatch, 1.05f)));
                    FxLayers.Shock(o, CryomancerIce, t, hatch, 26, sx, sy, 0.34f);
                    Fly(o, FxShape.Shard, CryomancerIce, 6, 0, 10, t, hatch, 0.5f, 6, 34, seed, hop: 6, cx: sx, cy: sy, aimed: true);
                    CryomancerRime(o, t, 0.1f, 1.4f, 22, seed, c.AwayX, c.AwayY, 0.8f);
                    CryomancerFlake(o, CryomancerIce, 22, U(t, 0.12f, 0.4f), 1 - U(t, 0.9f, 1.3f), 30, c.AwayX, c.AwayY, 1, t < 0.9f ? 1 : 5, true);
                    if (t < hatch) FxLayers.Light(o, CryomancerIce, 34, 0.3f + 0.5f * t / hatch, sx, sy);
                    else FxLayers.Light(o, CryomancerIce, 56, 1 - U(t, hatch + 0.05f, 1.3f), sx, sy, 2);
                    CryomancerDust(o, 12, t, hatch + 0.1f, 1.5f, 24, 24, seed, c.AwayX - 6, c.AwayY);
                    return 1.5f;
                }
                // 32: one long breath out. The cold goes over the floor in three waves to where it will keep, and a
                // great six-sided line freezes there with a crystal at every corner.
                case "chill_aura":
                {
                    const float breath = 0.1f;
                    float ax = c.AwayX, ay = c.AwayY;
                    Gather(o, CryomancerMist, t, breath, 26, 8, seed, ax, ay + 12);
                    for (int i = 0; i < 3; i++)
                    {
                        float from = breath + i * 0.16f, u = U(t, from, from + 0.5f);
                        if (u <= 0 || u >= 1) continue;
                        Put(o, FxShape.Edge, i == 1 ? CryomancerMist : CryomancerIce, SkillFxArt.Even(2 * AuraReach * (0.12f + 0.88f * Out(u))), i == 0 ? 3 : 2, ax, ay, 1 - u * u, 0, true);
                    }
                    CryomancerRime(o, t, breath, 1.5f, AuraReach, seed, ax, ay, 0.85f);
                    CryomancerBreath(o, 10, t, breath, 0.9f, 6, AuraReach * 0.8f, seed, 9, 0.5f, ax, ay + 3, 3);
                    CryomancerBreath(o, 7, t, breath + 0.2f, 1.2f, 6, AuraReach * 0.95f, seed + 4, 8, 0.45f, ax, ay + 3, 4);
                    CryomancerHex(o, CryomancerIce, AuraReach, U(t, 0.36f, 0.66f), 1 - U(t, 1.2f, 1.5f), 0, ax, ay, t < 0.75f ? 2 : 1, true);
                    CryomancerFlake(o, CryomancerIce, AuraReach * 0.94f, U(t, 0.2f, 0.6f), 0.8f * (1 - U(t, 0.9f, 1.3f)), 0, ax, ay, 1, 1, true);
                    // The corners, from the top of the screen down.
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k switch { 0 => 60, 1 => 120, 2 => 0, 3 => 180, 4 => -60, _ => -120 };
                        float born = 0.4f + (k == 2 ? 0 : k < 2 ? 0.05f + 0.05f * k : 0.05f * k), x = ax + Cos(a) * AuraReach, y = ay + Sin(a) * AuraReach;
                        float left = 1 - U(t, 1.25f, 1.5f);
                        CryomancerPillar(o, t, born, 9, x, y, 24 * left, Cos(a) * 14, 2, 2, 0, a, seed + k);
                        if (In(t, born + 0.08f, born + 0.22f)) Put(o, FxShape.Glint, CryomancerIce, 9, 2, x, y + 20);
                    }
                    if (In(t, breath, 1.3f)) FxLayers.Light(o, CryomancerIce, AuraReach * 1.2f, 0.75f * (1 - U(t, 0.5f, 1.3f)), ax, ay);
                    return 1.54f;
                }
                // 37: the staff winds the air up. Three arms of driven snow turn round the body, crystals carried along in them.
                case "snowstorm":
                {
                    const float wound = 0.1f;
                    float gale = U(t, 0, 0.3f), off = 1 - U(t, 1.28f, 1.6f), turn = 420 * t - 60 * t * t;
                    CryomancerRime(o, t, wound, 1.6f, R, seed);
                    if (In(t, 0, 1.6f)) Put(o, FxShape.Broken, CryomancerIce, SkillFxArt.Even(2 * R * (0.3f + 0.7f * Out(U(t, 0, 0.24f)))), SkillFxArt.BrokenFrame(2, 6, (int)(t * 20)), 0, 0, off, 0, true);
                    for (int arm = 0; arm < 3; arm++)
                        for (int j = 0; j < 9; j++)
                        {
                            float far = (0.16f + 0.1f * j) * R * (0.25f + 0.75f * Out(gale)), a = arm * 120 + j * 17 + turn;
                            if (far > R) continue;
                            Put(o, FxShape.Streak, j % 3 == 2 ? CryomancerMist : CryomancerIce, 8 + j * 2, j < 6 ? 2 : 1, Cos(a) * far, 6 + Sin(a) * far * 0.92f, off * (j == 8 ? 0.7f : 1), a + 98);
                        }
                    // Snow crystals and splinters carried round.
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 90 + turn * 0.72f + 40, far = R * (0.45f + 0.14f * i) * Out(gale), size = 7 + (i % 2) * 3;
                        CryomancerFlake(o, CryomancerIce, size, 1, off * gale, t * 200 + i * 20, Cos(a) * far, 10 + Sin(a) * far * 0.9f, 0);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45 + turn * 0.86f, far = R * (0.55f + 0.42f * Rnd(seed, i, 851)) * Out(gale);
                        Put(o, FxShape.Shard, CryomancerIce, 6 + (i & 1) * 3, i & 1, Cos(a) * far, 8 + 8 * Rnd(seed, i, 852) + Sin(a) * far * 0.9f, off, a + 90 + 30 * (i & 1));
                    }
                    if (In(t, wound, wound + 0.12f)) Put(o, FxShape.Glint, CryomancerIce, 15, 2, 0, 26);
                    FxLayers.Shock(o, CryomancerIce, t, wound, R / 1.3f, life: 0.34f, ground: true);
                    if (In(t, wound, 1.6f)) FxLayers.Light(o, CryomancerIce, R * 1.3f, 0.7f * off);
                    if (In(t, wound, 0.3f)) FxLayers.Light(o, CryomancerIce, R * 1.6f, 1 - U(t, wound, 0.3f), 0, 0, 3);
                    CryomancerDust(o, 8, t, 1.0f, 1.6f, R * 0.8f, 16, seed);
                    return 1.6f;
                }
                case "absolute_zero": return CryomancerZero(c, t, o);
                case "glacier": return CryomancerGlacier(c, t, o);
                default: return -1;
            }
        }

        // The end of all movement. The palm touches the floor and everything there is stops: a snow crystal over the
        // whole floor, three rings of ice, snow hung in the air. It stays so, without a sound, for as long as they are
        // frozen; then the fist closes and all of it goes in the same instant, and comes down as dust for a long while.
        static float CryomancerZero(in FxContext c, float t, List<FxStamp> o)
        {
            const float touch = 0.1f, cracks = 2.2f, fist = 2.92f, over = 4.4f;
            float R = c.Radius, face = c.Dir * Deg;
            int seed = c.Seed;
            // The hush: the light goes out of the floor, and only the ice is seen until it is gone.
            Darken(o, FxRamp.Night, t, 0, 0.12f, fist, 0.7f, R * 1.25f, 0.75f);
            Gather(o, CryomancerIce, t, touch, 60, 16, seed, 0, 2);
            if (t < touch) Put(o, FxShape.Glint, CryomancerIce, 9, 1, 0, 2);
            CryomancerRime(o, t, touch, 3.9f, 64, seed);
            float grow = Out(U(t, touch, 0.55f)), off = 1 - U(t, fist + 0.1f, 3.9f);
            int line = t < 0.45f ? 3 : t < 0.7f ? 2 : t < fist ? 1 : 5;
            CryomancerFlake(o, CryomancerIce, R * 0.98f, grow, t < touch ? 0 : off, 30, 0, 0, 2, line, true);
            if (t < fist + 0.8f)
            {
                float burst = Out(U(t, fist, fist + 0.8f)), alpha = 1 - burst;
                CryomancerHex(o, CryomancerIce, R * 0.3f, U(t, 0.14f, 0.3f), alpha, 30, 0, 0, t < 0.45f ? 2 : 1, true, burst);
                CryomancerHex(o, CryomancerIce, R * 0.6f, U(t, 0.26f, 0.46f), alpha, 30, 0, 0, t < 0.6f ? 2 : 1, true, burst * 0.7f);
                CryomancerHex(o, CryomancerIce, R * 0.95f, U(t, 0.4f, 0.64f), alpha, 30, 0, 0, t < 0.8f ? 2 : 1, true, burst * 0.4f);
            }
            // Outer ring, middle, inner: each is on the floor behind nothing but its own.
            CryomancerCrown(o, 16, t, 0.42f, 0.16f, fist, 0.04f, R * 0.88f, 40, seed, face, sides: 1, chips: 2);
            CryomancerCrown(o, 12, t, 0.26f, 0.12f, fist, 0.03f, R * 0.6f, 29, seed + 31, face, sides: 1, chips: 2);
            CryomancerCrown(o, 6, t, 0.14f, 0.08f, fist, 0.02f, R * 0.34f, 17, seed + 57, face, chips: 1);
            // Nothing moves. Snow hangs where it was; once in a while a point catches the light.
            CryomancerHung(o, 22, t, 0.6f, fist, R * 0.95f, seed, 10);
            // It starts to give: white hairs run through the floor, one, then more.
            if (In(t, cracks, fist + 0.3f))
                for (int i = 0; i < 9; i++)
                {
                    float born = cracks + 0.7f * (float)Math.Sqrt(i / 9f);
                    if (t < born) continue;
                    float a = i * 137.5f, far = R * (0.25f + 0.55f * Rnd(seed, i, 861)), run = R * 0.3f * Out(U(t, born, born + 0.08f)), b = a + 70 + 40 * Rnd(seed, i, 862);
                    CryomancerLine(o, CryomancerIce, Cos(a) * far, Sin(a) * far, Cos(a) * far + Cos(b) * run, Sin(a) * far + Sin(b) * run, 1, 1 - U(t, fist, fist + 0.3f), true);
                    if (t < born + 0.1f) Put(o, FxShape.Glint, CryomancerIce, 7, 0, Cos(a) * far, Sin(a) * far + 4);
                }
            // All of it.
            if (In(t, fist, fist + 0.1f)) Put(o, FxShape.Glint, CryomancerIce, 25, 2, c.AwayX, c.AwayY + Body);
            FxLayers.Shock(o, CryomancerIce, t, fist, R * 0.55f, life: 0.34f);
            FxLayers.Shock(o, CryomancerIce, t, fist + 0.07f, R, life: 0.5f, ground: true);
            Fly(o, FxShape.Shard, CryomancerIce, 18, 1, 12, t, fist, 0.6f, 12, R * 1.25f, seed, hop: 14, cy: Body, aimed: true);
            // And down it comes.
            CryomancerDust(o, 40, t, fist + 0.35f, over, R * 0.95f, 34, seed);
            if (In(t, touch, 0.3f)) FxLayers.Light(o, CryomancerIce, R * 1.6f, 1 - U(t, touch, 0.3f), 0, 0, 3);
            if (In(t, touch, fist)) FxLayers.Light(o, CryomancerIce, R * 1.2f, 0.65f - 0.25f * U(t, 0.6f, cracks));
            if (In(t, fist, 3.4f)) FxLayers.Light(o, CryomancerIce, R * 1.8f, 1 - U(t, fist, 3.4f), 0, 0, 3);
            if (In(t, fist, over)) FxLayers.Light(o, CryomancerIce, R, 0.5f * (1 - U(t, 3.4f, over)));
            return over;
        }

        // A glacier: the staff drags it up out of the floor, a horseshoe of ice round what stands ahead and behind it a
        // range as wide as the screen. It leans over them for three seconds, and then it is pushed over: the range from
        // its ends in, and the horseshoe after it. The rank and the gear make the ice last from 3 to some 3.6 seconds and
        // the cast is not told, so the blow itself, the front and the white, is drawn where and when it falls (the Hit);
        // what goes down here covers the real wall for all of that time.
        static float CryomancerGlacier(in FxContext c, float t, List<FxStamp> o)
        {
            const float slam = 0.1f, cracks = 2.3f, push = 2.8f, falls = 3.0f, last = 3.56f, over = 4.4f;
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            Darken(o, FxRamp.Night, t, 0, 0.12f, last, 0.6f, 128, 0.6f, dx * R * 0.7f, dy * R * 0.7f);
            Gather(o, CryomancerIce, t, slam, 50, 12, seed, dx * 14, dy * 14);
            if (t < slam) Put(o, FxShape.Glint, CryomancerIce, 11, 2, dx * 12, 22);
            for (int k = -1; k <= 1; k++) CryomancerRime(o, t, slam, 4.0f, R * 0.62f, seed + k + 1, Cos(face + k * 52) * R * 0.55f, Sin(face + k * 52) * R * 0.55f);
            // The floor split toward the ice.
            for (int i = -2; i <= 2; i++)
            {
                float a = face + i * 32, far = (R + 4) * Out(U(t, slam * 0.5f, 0.24f));
                CryomancerLine(o, CryomancerIce, Cos(a) * 8, Sin(a) * 8, Cos(a) * far, Sin(a) * far, t < 0.4f ? 3 : t < falls ? 1 : 5, 1 - U(t, 3.2f, 3.8f), true);
            }
            // The range: behind the horseshoe, straight across, its peaks highest in the middle. It and the horseshoe are
            // set down the screen in order, so what is nearer stands in front.
            const int wide = 13, bow = 11;
            Span<int> order = stackalloc int[wide + bow];
            Span<float> xs = stackalloc float[wide + bow], ys = stackalloc float[wide + bow];
            for (int i = 0; i < wide + bow; i++)
            {
                order[i] = i;
                if (i < wide)
                {
                    float across = (i - wide / 2) * 21 + 6 * (Rnd(seed, i, 871) - 0.5f), ahead = R + 24 + (5 + 9 * Math.Abs(dx)) * (i & 1) - 0.0016f * across * across;
                    xs[i] = dx * ahead - dy * across;
                    ys[i] = dy * ahead + dx * across;
                }
                else
                {
                    float a = face + (i - wide - bow / 2) * 17.5f;
                    xs[i] = Cos(a) * (R + 8);
                    ys[i] = Sin(a) * (R + 8) - 4;
                }
            }
            for (int i = 1; i < order.Length; i++)
                for (int j = i; j > 0 && ys[order[j]] > ys[order[j - 1]]; j--) (order[j], order[j - 1]) = (order[j - 1], order[j]);
            foreach (int i in order)
            {
                bool range = i < wide;
                int from = range ? i - wide / 2 : i - wide - bow / 2;
                float born = range ? 0.3f + Math.Abs(from) * 0.05f : slam + 0.02f + Math.Abs(from) * 0.035f;
                float tall = range ? (64 - 4 * Math.Abs(from) + 10 * (Rnd(seed, i, 872) - 0.5f)) * (0.68f + 0.32f * Math.Abs(dy)) : 38 - 2 * Math.Abs(from) + ((i & 1) == 0 ? 4 : -4);
                // The range goes from its ends in, then the horseshoe, its middle last.
                float gone = range ? falls + 0.05f + (wide / 2 - Math.Abs(from)) * 0.05f : last - Math.Abs(from) * 0.05f;
                float shake = t > cracks && t < falls - 0.2f && Frac(t * 2.3f + i * 0.31f) < 0.16f ? (((int)(t * 50) & 1) == 0 ? 0.8f : -0.8f) : 0;
                CryomancerPillar(o, t, born, gone, xs[i] + shake, ys[i], tall, dx * -6 + from * -dy * 2.5f + (range ? dx * ((i & 1) == 0 ? -8 : 10) : 0), range ? 1 : 2, range ? 2 : 1, range ? 4 : 3, face, seed + i * 11, topple: Math.Abs(dx) < 0.05f ? 0.05f : dx);
                if (In(t, born + 0.08f, born + 0.22f) && (i & 1) == 0) Put(o, FxShape.Glint, CryomancerIce, range ? 13 : 9, 2, xs[i], ys[i] + tall * 0.85f);
                if (In(t, born, born + 0.45f)) Put(o, FxShape.Smoke, CryomancerIce, range ? 11 : 8, Math.Min(3, (int)(U(t, born, born + 0.45f) * 4)), xs[i], ys[i] + 2, 0.55f * (1 - U(t, born, born + 0.45f)));
            }
            Fly(o, FxShape.Shard, CryomancerIce, 9, 0, 14, t, slam, 0.6f, 10, R * 1.7f, seed, hop: 26, aimed: true, cone: 190, toward: face);
            FxLayers.Shock(o, CryomancerIce, t, slam, R, life: 0.36f, ground: true);
            // It stands: a gleam goes along the crest, grains slide off it.
            if (In(t, 0.95f, cracks))
                for (int k = 0; k < 2; k++)
                {
                    float across = -120 + 240 * Frac((t - 0.95f) * 0.75f + k * 0.5f), ahead = R + 24 - 0.0016f * across * across;
                    Put(o, FxShape.Glint, CryomancerIce, 9, 1, dx * ahead - dy * across, dy * ahead + dx * across + 48 - Math.Abs(across) * 0.2f);
                }
            CryomancerHung(o, 14, t, 0.7f, push, R * 0.9f, seed, 8);
            // It gives: splinters off the faces.
            for (int i = 0; i < 5; i++)
            {
                float at = cracks + i * 0.11f, a = face + (Rnd(seed, i, 873) - 0.5f) * 150, x = Cos(a) * (R + 10), y = Sin(a) * (R + 10) + 18;
                if (In(t, at, at + 0.1f)) Put(o, FxShape.Glint, CryomancerIce, 9, 0, x, y);
                Fly(o, FxShape.Shard, CryomancerIce, 5, 0, 3, t, at, 0.4f, 2, 14, seed + i, hop: 5, rise: -14, cx: x, cy: y, aimed: true);
            }
            // Over it goes, and it is a long while coming down.
            CryomancerDust(o, 36, t, falls + 0.2f, over, 96, 36, seed, dx * R, dy * R);
            if (In(t, slam, 0.4f)) FxLayers.Light(o, CryomancerIce, R * 2.4f, 1 - U(t, slam, 0.4f), dx * R, dy * R, 3);
            if (In(t, slam, last)) FxLayers.Light(o, CryomancerIce, R * 2, 0.6f, dx * R, dy * R);
            if (In(t, last, over)) FxLayers.Light(o, CryomancerIce, R * 2, 0.6f * (1 - U(t, last, over)), dx * R, dy * R);
            return over;
        }

        // ---- In flight ----

        static float CryomancerShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            switch (skill)
            {
                // A stout crystal with two small ones beside it, and rime coming off behind.
                case "ice_bolt":
                    Put(o, FxShape.Streak, CryomancerIce, 16, 2, -dx * 13, -dy * 13, 0.75f, face);
                    for (int side = -1; side <= 1; side += 2)
                        Put(o, FxShape.Shard, CryomancerIce, 7, 0, -dx * 6 - dy * side * 4, -dy * 6 + dx * side * 4, 1, face + side * 14);
                    Trail(o, FxShape.Dot, CryomancerIce, t, c, 4, 8, 16, 6, -2, true);
                    Put(o, FxShape.Shard, CryomancerIce, 14, 2, 0, 0, 1, face);
                    FxLayers.Light(o, CryomancerIce, 20, 0.6f);
                    return 0;
                // A long lance with a barbed head; crystals come whole in its wake and hang there going out.
                case "frost_spear":
                {
                    Put(o, FxShape.Streak, CryomancerMist, 44, 3, -dx * 34, -dy * 34, 0.55f, face);
                    Put(o, FxShape.Streak, CryomancerIce, 32, 2, -dx * 22, -dy * 22, 0.9f, face);
                    for (int k = 0; k < 3; k++)
                    {
                        // Left behind: it slides back as fast as the spear goes on, then the next is made.
                        float u = Frac(t * 3.4f + k / 3f), back = 6 + 44 * u;
                        CryomancerHex(o, CryomancerIce, 4 + 5 * u, 1, 0.9f * (1 - u), face, -dx * back, -dy * back);
                    }
                    Put(o, FxShape.Spear, CryomancerIce, 30, 0, -dx * 8, -dy * 8, 1, face);
                    for (int side = -1; side <= 1; side += 2)
                        Put(o, FxShape.Shard, CryomancerIce, 10, 1, dx * 1 - dy * side * 3, dy * 1 + dx * side * 3, 1, face + side * 150);
                    Put(o, FxShape.Shard, CryomancerIce, 18, 1, dx * 6, dy * 6, 1, face);
                    Put(o, FxShape.Glint, CryomancerIce, ((int)(t * 12) & 1) == 0 ? 7 : 5, 1, dx * 14, dy * 14);
                    FxLayers.Light(o, CryomancerIce, 30, 0.75f);
                    return 0;
                }
                default: return -1;
            }
        }

        // ---- Where it lands ----

        static float CryomancerHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            switch (skill)
            {
                // A fan of small spikes grown out of what it struck, there for a blink, then chips.
                case "ice_bolt":
                {
                    const float breaks = 0.24f;
                    if (t < 0.07f) Put(o, FxShape.Glint, CryomancerIce, 11, 2, 0, 0);
                    if (t < breaks)
                        for (int i = 0; i < 5; i++)
                        {
                            float a = face + (i - 2) * 38, up = CryomancerGrow(t + 0.02f, i * 0.008f, 0.07f);
                            int size = 2 * (int)Math.Round((i == 2 ? 7 : 5) * up);
                            if (size >= 4) Put(o, FxShape.Shard, CryomancerIce, size, i == 2 ? 2 : 1, Cos(a) * (2 + size * 0.42f), Sin(a) * (2 + size * 0.42f), 1, a);
                        }
                    CryomancerRime(o, t, 0, 0.55f, 9, seed, 0, -5, 0.9f);
                    Fly(o, FxShape.Shard, CryomancerIce, 5, 0, 7, t, breaks, 0.3f, 5, 17, seed, hop: 5, aimed: true, cone: 220, toward: face);
                    if (t < 0.3f) FxLayers.Light(o, CryomancerIce, 26, 0.8f * (1 - t / 0.3f));
                    return 0.56f;
                }
                // It goes through: lances out of the far side, a crystal rung apart where it went in.
                case "frost_spear":
                {
                    const float breaks = 0.28f;
                    if (t < 0.08f) Put(o, FxShape.Glint, CryomancerIce, 15, 2, 0, 0);
                    CryomancerHex(o, CryomancerIce, 11, 1, 1 - U(t, 0.08f, 0.45f), face, 0, 0, t < 0.1f ? 2 : 1, burst: Out(U(t, 0.06f, 0.45f)));
                    if (t < breaks)
                        for (int i = 0; i < 5; i++)
                        {
                            float a = face + (i - 2) * 17, up = CryomancerGrow(t + 0.02f, Math.Abs(i - 2) * 0.015f, 0.08f);
                            int size = 2 * (int)Math.Round((14 - 3 * Math.Abs(i - 2)) * up);
                            if (size >= 4) Put(o, FxShape.Shard, CryomancerIce, size, i == 2 ? 2 : 1, Cos(a) * (4 + size * 0.42f), Sin(a) * (4 + size * 0.42f), 1, a);
                        }
                    Fly(o, FxShape.Streak, CryomancerIce, 12, 2, 5, t, 0, 0.22f, 6, 36, seed, aimed: true, cone: 30, toward: face);
                    Fly(o, FxShape.Shard, CryomancerIce, 7, 0, 10, t, breaks, 0.36f, 8, 30, seed, hop: 7, cx: dx * 6, cy: dy * 6, aimed: true, cone: 140, toward: face);
                    FxLayers.Shock(o, CryomancerIce, t, 0, 13, life: 0.24f);
                    CryomancerBreath(o, 3, t, 0.04f, 0.6f, 2, 10, seed, 7, 0.4f, rise: 4);
                    if (t < 0.35f) FxLayers.Light(o, CryomancerIce, 36, 0.9f * (1 - t / 0.35f), 0, 0, 2);
                    return 0.68f;
                }
                // Each frozen one goes off for two tiles round it.
                case "shatter":
                {
                    if (t < 0.09f) Put(o, FxShape.Glint, CryomancerIce, 15, 2, 0, 4);
                    CryomancerHex(o, CryomancerIce, 13, 1, 1 - U(t, 0.06f, 0.42f), 30, 0, 4, 2, burst: Out(U(t, 0, 0.42f)));
                    FxLayers.Shock(o, CryomancerIce, t, 0, Pop / 1.3f, life: 0.3f);
                    Fly(o, FxShape.Shard, CryomancerIce, 11, 2, 7, t, 0, 0.36f, 5, Pop, seed, hop: 7, cy: 4, aimed: true);
                    Fly(o, FxShape.Shard, CryomancerIce, 5, 0, 7, t, 0.02f, 0.44f, 3, Pop * 0.8f, seed + 3, hop: 12, cy: 4, aimed: true);
                    CryomancerRime(o, t, 0, 0.66f, 18, seed, alpha: 0.8f);
                    if (t < 0.3f) FxLayers.Light(o, CryomancerIce, 44, 0.9f * (1 - t / 0.3f), 0, 0, 2);
                    return 0.66f;
                }
                // Where the glacier comes down on them: the ice itself is the cast's (CryomancerGlacier); this is the blow.
                case "glacier":
                {
                    float R = c.Radius;
                    if (t < 0.1f) Put(o, FxShape.Glint, CryomancerIce, 27, 2, 0, 8);
                    CryomancerHex(o, CryomancerIce, 24, 1, 1 - U(t, 0.1f, 0.6f), 30, 0, 6, 2, burst: Out(U(t, 0, 0.6f)));
                    CryomancerFlake(o, CryomancerIce, R * 0.95f, U(t, 0, 0.1f), 1 - U(t, 0.35f, 0.9f), 0, 0, 0, 1, t < 0.2f ? 3 : t < 0.4f ? 1 : 5, true);
                    FxLayers.Shock(o, CryomancerIce, t, 0, R, life: 0.36f);
                    FxLayers.Shock(o, CryomancerIce, t, 0.08f, R * 1.35f, life: 0.44f, ground: true);
                    Fly(o, FxShape.Shard, CryomancerIce, 20, 2, 12, t, 0, 0.55f, 8, R * 1.7f, seed, hop: 16, cy: 4, aimed: true);
                    Fly(o, FxShape.Shard, CryomancerIce, 9, 0, 16, t, 0.04f, 0.7f, 6, R * 1.3f, seed + 7, hop: 30, cy: 4, aimed: true);
                    CryomancerDust(o, 26, t, 0.2f, 1.2f, R * 1.1f, 28, seed);
                    if (t < 0.5f) FxLayers.Light(o, CryomancerIce, R * 2.4f, 1 - t / 0.5f, 0, 0, 3);
                    return 1.2f;
                }
                default: return -1;
            }
        }

        // ---- While it lasts ----

        static float CryomancerLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                // Close to the body: five plates that go round a step at a time, clicking into place, and a gleam on one.
                case "ice_armor":
                {
                    float beat = t * 0.9f + Rnd(c.Seed, 0, 881), step = (float)Math.Floor(beat), move = U(Frac(beat), 0, 0.22f);
                    float turn = (step + move * move * (3 - 2 * move)) * 36;
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72 + turn, front = -Sin(a), x = Cos(a) * 12, y = Body - 1 + Sin(a) * 4.5f;
                        Put(o, FxShape.Shard, CryomancerIce, front > 0.2f ? 12 : 10, 2, x, y, front > -0.3f ? 0.95f : 0.5f, 90);
                    }
                    float gleam = Frac(beat);
                    if (gleam > 0.24f && gleam < 0.38f)
                    {
                        float a = ((int)step % 5) * 72 + turn;
                        Put(o, FxShape.Glint, CryomancerIce, gleam < 0.31f ? 7 : 5, 1, Cos(a) * 12, Body + 3 + Sin(a) * 4.5f);
                    }
                    return 0;
                }
                // Out at its reach: the six-sided line on the floor with a crystal at each corner, breath creeping out to it.
                case "chill_aura":
                {
                    float breath = 0.5f + 0.5f * (float)Math.Sin(t * 1.8f);
                    CryomancerHex(o, CryomancerIce, AuraReach, 1, 0.4f + 0.25f * breath, 0, 0, 0, 1, true);
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 60, tall = 11 + 2 * (float)Math.Sin(t * 1.8f - k);
                        int size = 2 * (int)Math.Round(tall / 2);
                        Put(o, FxShape.Shard, CryomancerIce, size, 2, Cos(a) * AuraReach, Sin(a) * AuraReach + 4, 0.85f, 90 - Cos(a) * 14, true);
                    }
                    for (int k = 0; k < 6; k++)
                    {
                        float turn = t * 0.45f + k / 6f, u = Frac(turn), a = Rnd(c.Seed, (int)Math.Floor(turn) * 6 + k, 882) * 360, far = 10 + (AuraReach - 14) * Out(u);
                        if (k % 2 == 0) Put(o, FxShape.Smoke, CryomancerIce, 7, Math.Min(3, (int)(u * 4)), Cos(a) * far, Sin(a) * far, 0.35f * (1 - u), 0, true);
                        else Put(o, FxShape.Dot, CryomancerIce, 1, 3, Cos(a) * far, Sin(a) * far + 10 * (1 - u), 0.8f * (1 - u));
                    }
                    return 0;
                }
                default: return -1;
            }
        }
    }
}
