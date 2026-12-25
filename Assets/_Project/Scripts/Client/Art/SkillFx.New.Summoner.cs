using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The summoner's reworked effects (Docs/PlayerMotion.md 3 and 4): a call and its answer. A round door lies in the
    // floor, a seam of light down its middle; its two leaves draw apart and something comes out of the night below —
    // will-o'-wisps, a beast, a mask with claws. No bones and nothing dragged inward: that is the necromancer's. The
    // times are the motions' (HeroArt.Skills.Summoner.cs). The summons themselves stand there from the first moment, so
    // every door opens at once and what comes out winds round them.
    static partial class SkillFx
    {
        static partial void SummonerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = SummonerCast(skill, c, t, o); break;
                case FxProgram.Hit: life = SummonerHit(skill, c, t, o); break;
                case FxProgram.Loop: life = SummonerLoop(skill, c, t, o); break;
            }
        }

        // Where a summon first stands (World.Summoning: round its master from the upper left), its middle, from the feet.
        static void SummonerPlace(int i, int count, out float x, out float y)
        {
            float angle = 135 + i * 360f / count;
            x = Cos(angle) * 14.4f; y = 7 + Sin(angle) * 14.4f;
        }

        // ---- What everything here is made of ----

        static void SummonerLine(List<FxStamp> o, FxRamp ramp, float x0, float y0, float x1, float y1, int frame, float alpha, bool ground = false)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 3) return;
            Put(o, FxShape.Cut, ramp, CutLength(length), frame, (x0 + x1) / 2, (y0 + y1) / 2, alpha, (float)Math.Atan2(dy, dx) * Deg, ground);
        }

        // The door in the floor: shut with its seam alight, its leaves drawn apart over open seconds, and at the end
        // brought together again over shut seconds; the seam is the last of it.
        static void SummonerDoor(List<FxStamp> o, FxRamp ramp, float t, float from, float until, float R, float cx, float cy, float turn = 0, float open = 0.12f, float shut = 0.18f)
        {
            if (!In(t, from, until)) return;
            float age = t - from, left = until - t;
            // The leaves are dark, only stained with their light: the caster and what comes out are to be the bright ones.
            float leaf = R > 40 ? 0.3f : 0.5f;
            int size = SkillFxArt.Even(2 * R);
            if (age < 0.05f)
            {
                int grown = SkillFxArt.Even(2 * R * (0.6f + 0.4f * age / 0.05f));
                Put(o, FxShape.Dusk, FxRamp.Night, grown, 0, cx, cy, 0.95f, 0, true);
                Put(o, FxShape.Luna, ramp, grown, 0, cx, cy, leaf, turn, true);
                Put(o, FxShape.Cut, FxRamp.Holy, CutLength(2 * R * (0.6f + 8 * age)), 3, cx, cy, 1, turn + 90, true);
                return;
            }
            if (left < 0.05f)
            {
                Put(o, FxShape.Cut, ramp, CutLength(2 * R * left / 0.05f), 3, cx, cy, 1, turn + 90, true);
                return;
            }
            float u = Math.Min(U(age, 0.05f, 0.05f + open), U(left, 0.05f, 0.05f + shut));
            Put(o, FxShape.Dusk, FxRamp.Night, SkillFxArt.Even(2.2f * R), 0, cx, cy, 0.95f, 0, true);
            Put(o, FxShape.Luna, ramp, size + 2, 8, cx, cy, 1, turn, true);
            int phase = 2 + Math.Min(3, (int)(u * 4));
            Put(o, FxShape.Luna, ramp, size, phase, cx, cy, leaf, turn, true);
            Put(o, FxShape.Luna, ramp, size, phase, cx, cy, leaf, turn + 180, true);
        }

        // A point on the winding way out: round from a0 by sweep, from r0 out to r1, rising; squash flattens it to the floor.
        static void SummonerWay(float u, float a0, float sweep, float r0, float r1, float rise, float squash, float cx, float cy, out float x, out float y)
        {
            float angle = a0 + sweep * u, r = r0 + (r1 - r0) * Out(u);
            x = cx + Cos(angle) * r; y = cy + Sin(angle) * r * squash + rise * u;
        }

        // A will-o'-wisp on that way, headed along it, with the lights it lets fall behind.
        static void SummonerWisp(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float a0, float sweep, float r0, float r1, float rise, float squash, float cx, float cy,
            int head, int tail, float alpha = 1)
        {
            float u = (t - from) / life;
            if (u < 0 || u >= 1) return;
            float strength = alpha * Math.Min(1, u * 8) * (u > 0.75f ? (1 - u) * 4 : 1);
            SummonerWay(u, a0, sweep, r0, r1, rise, squash, cx, cy, out float x, out float y);
            SummonerWay(u + 0.02f, a0, sweep, r0, r1, rise, squash, cx, cy, out float ax, out float ay);
            Put(o, FxShape.Wisp, ramp, head, (int)(t * 14 + a0) & 3, x, y, strength, (float)Math.Atan2(ay - y, ax - x) * Deg);
            for (int k = 1; k <= tail; k++)
            {
                float v = u - 0.03f - k * 0.055f;
                if (v <= 0) break;
                SummonerWay(v, a0, sweep, r0, r1, rise, squash, cx, cy, out float bx, out float by);
                Put(o, FxShape.Lump, ramp, Math.Max(2, head - 2 - k), 4 * Math.Min(3, k) + (k & 3), bx, by - k * 0.5f, strength * (0.8f - 0.17f * k));
            }
        }

        // A beast's mask of light: ears, slanted brows and eyes, cheeks, fangs over a dropping jaw. W is half its width; loose
        // 0 to 1 flies it apart. Fifteen pieces, none of them large and filled.
        static void SummonerMask(List<FxStamp> o, FxRamp ramp, FxRamp eyes, float cx, float cy, float W, float jaw, float open, float alpha, float loose = 0, float ear = 0.95f)
        {
            if (alpha <= 0.03f) return;
            float k = 1 + 0.9f * loose, drop = jaw * 0.55f * W;
            for (int side = -1; side <= 1; side += 2)
            {
                float turn = side * loose * 50;
                Put(o, FxShape.Shard, ramp, SkillFxArt.Even(W * ear), 2, cx + side * 0.66f * W * k, cy + (0.45f + 0.43f * ear) * W * k, alpha, 90 - side * 16 - turn);
                Put(o, FxShape.Moon, ramp, SkillFxArt.Even(W), 96, cx + side * 0.3f * W * (k - 1), cy, alpha, side > 0 ? -14 - turn : 194 - turn);
                SummonerLine(o, ramp, cx + side * 0.12f * W * k, cy + 0.2f * W * k, cx + side * 0.8f * W * k, cy + 0.56f * W * k, 3, alpha);
                if (open > 0)
                {
                    Put(o, FxShape.Cut, eyes, CutLength(W * 0.55f), open > 0.5f ? 3 : 1, cx + side * 0.44f * W * k, cy + 0.16f * W * k, alpha, side * 24);
                    if (open >= 1) Put(o, FxShape.Dot, eyes, W > 20 ? 3 : 2, 0, cx + side * 0.42f * W * k, cy + 0.16f * W * k, alpha);
                }
                Put(o, FxShape.Shard, ramp, SkillFxArt.Even(W * 0.5f), 1, cx + side * 0.28f * W * k, cy - 0.5f * W * k, alpha, -90 + side * 6 + turn);
                if (jaw > 0.1f) Put(o, FxShape.Shard, ramp, SkillFxArt.Even(W * 0.36f), 1, cx + side * 0.16f * W * k, cy - 0.5f * W * k - drop, alpha, 90 - side * 6);
            }
            Put(o, FxShape.Lump, ramp, Math.Max(3, (int)(W * 0.24f)), 12, cx, cy - 0.22f * W * k, alpha);
            Put(o, FxShape.Crescent, ramp, SkillFxArt.Even(W * 0.62f), 120, cx, cy - 0.3f * W * k - drop, alpha, -90);
        }

        // A clawed hand laid over an edge: four talons fanned round toward, from a knuckle.
        static void SummonerClaw(List<FxStamp> o, FxRamp ramp, float x, float y, float size, float toward, float alpha)
        {
            if (alpha <= 0.03f) return;
            Put(o, FxShape.Lump, ramp, Math.Max(4, (int)(size * 0.6f)), 12, x, y, alpha);
            for (int k = 0; k < 4; k++)
            {
                float angle = toward + (k - 1.5f) * 24, reach = size * (k == 0 || k == 3 ? 0.62f : 0.76f);
                Put(o, FxShape.Shard, ramp, SkillFxArt.Even(size), 2, x + Cos(angle) * reach, y + Sin(angle) * reach, alpha, angle);
            }
        }

        // The king's crown: a band and five points, a glint on the middle one.
        static void SummonerCrown(List<FxStamp> o, float t, float cx, float cy, float W, float alpha)
        {
            if (alpha <= 0.03f) return;
            SummonerLine(o, FxRamp.Gold, cx - W * 0.62f, cy, cx + W * 0.62f, cy, 3, alpha);
            for (int k = -2; k <= 2; k++)
                Put(o, FxShape.Shard, FxRamp.Gold, SkillFxArt.Even(W * (k == 0 ? 0.7f : 0.5f)), 2, cx + k * W * 0.25f, cy + W * (k == 0 ? 0.34f : 0.24f), alpha, 90 - k * 9);
            Put(o, FxShape.Glint, FxRamp.Gold, 9 + ((int)(t * 9) & 1) * 4, 1, cx, cy + W * 0.72f, alpha);
        }

        // Tongues of ghost fire standing round a circle.
        static void SummonerFires(List<FxStamp> o, FxRamp ramp, float t, float from, float until, int count, float r, float cx, float cy, float squash, int size, int seed)
        {
            if (!In(t, from, until)) return;
            for (int i = 0; i < count; i++)
            {
                float own = from + 0.06f * Rnd(seed, i, 11), end = until - 0.2f * Rnd(seed, i, 12);
                if (!In(t, own, end)) continue;
                float k = Math.Min(U(t, own, own + 0.07f), U(end - t, 0, 0.14f)), angle = (i + 0.4f * Rnd(seed, i, 13)) / count * 360;
                int tall = Math.Max(4, SkillFxArt.Even(size * (0.75f + 0.35f * Rnd(seed, i, 14)) * (0.35f + 0.65f * k)));
                Put(o, FxShape.Flame, ramp, tall, (int)(t * 12 + i) & 3, cx + Cos(angle) * r, cy + Sin(angle) * r * squash + tall / 2f, 0.4f + 0.6f * k);
            }
        }

        // ---- Where a skill is used ----

        static float SummonerCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            const float A = Lead;
            const FxRamp Blue = FxRamp.Spirit, Veil = FxRamp.Violet;
            float R = c.Radius, dir = c.Dir * Deg, dx = Cos(dir), dy = Sin(dir);
            int seed = c.Seed;
            switch (skill)
            {
                // Two small doors, one on either hand; a wisp climbs out of each, winds once round the spirit standing
                // there and comes when it is beckoned.
                case "spirits":
                {
                    const float Life = 0.95f;
                    Ring(o, Blue, t, A, 13, 1, 0.1f, 0.24f, dx * 6, dy * 4, true);
                    for (int i = 0; i < 2; i++)
                    {
                        SummonerPlace(i, 2, out float x, out float y);
                        SummonerDoor(o, Blue, t, i * 0.03f, 0.66f + i * 0.05f, 11, x, y - 6);
                        SummonerWisp(o, Blue, t, 0.07f + i * 0.04f, 0.62f, i * 180 - 60, 430, 2, 15, 15, 0.55f, x, y - 5, 8, 3);
                        Fly(o, FxShape.Dot, Blue, 2, 1, 3, t, 0.08f + i * 0.03f, 0.4f, 3, 13, seed + i, 9, 6, x, y - 5);
                        Ring(o, Blue, t, 0.44f + i * 0.05f, 11, 1, 0.1f, 0.26f, x, y);
                        if (In(t, 0.44f, 0.62f)) Put(o, FxShape.Glint, FxRamp.Gold, 7, 1, x, y + 11, 1 - U(t, 0.52f, 0.62f));
                        Float(o, FxShape.Dot, Blue, 1, 0, 3, t, 0.5f, Life, 8, 14, seed + 5 + i, x, y - 5);
                    }
                    FxLayers.Light(o, Blue, 34, 0.7f * (1 - U(t, 0.3f, 0.8f)), 0, 6);
                    return Life;
                }

                // The heart gives a beat; a thread of light runs out from it to each of them, a gold bead slides along,
                // and the thread is tied. With nobody near, three wisps carry the threads and tie them round the caster.
                case "spirit_pact":
                {
                    const float Life = 1.0f, Give = 0.4f;
                    int count = c.Points != null ? c.Points.Length / 2 : 0;
                    Gather(o, Blue, t, A, 22, 6, seed, 0, 10);
                    Ring(o, FxRamp.Gold, t, A, 9, 2, 0.08f, 0.22f, 0, 10);
                    Ring(o, Blue, t, A + 0.14f, 13, 1, 0.08f, 0.24f, 0, 10);
                    if (In(t, A, 0.42f)) Put(o, FxShape.Glint, FxRamp.Gold, t < 0.26f ? 11 : 7, 1, 0, 10, 1 - U(t, 0.3f, 0.42f));
                    int threads = count > 0 ? count : 3;
                    for (int i = 0; i < threads; i++)
                    {
                        float x, y;
                        if (count > 0) { x = c.Points[2 * i]; y = c.Points[2 * i + 1] + 8; }
                        else { float a = 90 + i * 120 + 240 * Out(U(t, Give, 0.95f)); float r = 27 - 9 * U(t, 0.6f, 0.95f); x = Cos(a) * r; y = 7 + Sin(a) * r * 0.62f; }
                        float run = Out(U(t, 0.2f, Give)), left = 1 - U(t, 0.8f, Life);
                        if (run <= 0) continue;
                        float ex = x * run, ey = 10 + (y - 10) * run;
                        SummonerLine(o, Blue, 0, 10, ex, ey, t < 0.6f ? 2 : 1, 0.9f * left);
                        if (run < 1) Put(o, FxShape.Wisp, Blue, 7, (int)(t * 14) & 3, ex, ey, 1, (float)Math.Atan2(y - 10, x) * Deg);
                        float bead = U(t, Give, Give + 0.22f);
                        if (bead > 0 && bead < 1) Put(o, FxShape.Lump, FxRamp.Gold, 5, 4 + i, x * bead, 10 + (y - 10) * bead);
                        if (bead >= 1)
                        {
                            Ring(o, FxRamp.Gold, t, Give + 0.22f, 9, 2, 0.08f, 0.3f, x, y);
                            Put(o, FxShape.Glint, FxRamp.Gold, 9, 2, x, y, left);
                        }
                    }
                    if (In(t, Give, Life))
                        Put(o, FxShape.Broken, Blue, 44, SkillFxArt.BrokenFrame(1, 0, (int)(t * 12)), 0, 0, 0.8f * (1 - U(t, 0.75f, Life)), 0, true);
                    Float(o, FxShape.Dot, FxRamp.Gold, 2, 1, 6, t, 0.55f, Life, 20, 16, seed, 0, 2);
                    FxLayers.Light(o, Blue, 40, 0.6f * (1 - U(t, 0.5f, Life)), 0, 8);
                    return Life;
                }

                // A spring wells up where the hand went in: it is lifted in a column with the hand and comes down in
                // drops all round, each opening a ring of its own, out to the skill's reach.
                case "life_spring":
                {
                    const float Life = 1.0f, Up = 0.2f, Down = 0.44f;
                    float sx = dx * 9, sy = dy * 7;
                    if (t < 0.86f) Put(o, FxShape.Puddle, Blue, SkillFxArt.Even(8 + 26 * Out(U(t, 0, 0.3f)) * (1 - 0.5f * U(t, 0.62f, 0.86f))), (int)(t * 7) & 3, sx, sy, 0.85f * (1 - U(t, 0.62f, 0.86f)), 0, true);
                    Ring(o, Blue, t, A, R * 0.42f, 1, 0.24f, 0.34f, sx, sy, true);
                    Ring(o, FxRamp.Heal, t, 0.24f, R * 0.72f, 1, 0.3f, 0.42f, sx, sy, true);
                    Ring(o, FxRamp.Heal, t, Down, R, 2, 0.26f, 0.5f, 0, 0, true);
                    // The column: lumps climbing one behind another, wider at the foot.
                    if (In(t, A, 0.62f))
                        for (int k = 0; k < 7; k++)
                        {
                            float own = (t - A - k * 0.025f) / 0.42f;
                            if (own <= 0 || own >= 1) continue;
                            float high = 40 * Out(own) * (1 - k * 0.1f);
                            Put(o, FxShape.Lump, Blue, 10 - k, 4 * (k / 2) + (k & 3), sx + (float)Math.Sin(t * 16 + k) * 2, sy + 2 + high, 1 - own * own);
                        }
                    // The drops: over in an arc, a ring and a green cross where each lands.
                    for (int i = 0; i < 8; i++)
                    {
                        Spot(seed, i, 8, R * 0.8f, out float x, out float y);
                        float own = U(t, Up + 0.14f + 0.02f * i, Down + 0.12f + 0.02f * i);
                        if (own <= 0) continue;
                        if (own < 1)
                        {
                            float px = sx + (x - sx) * own, py = sy + 36 + (y - sy - 36) * own + (float)Math.Sin(own * Math.PI) * 18;
                            Put(o, FxShape.Lump, Blue, 4, 4 + (i & 3), px, py);
                            continue;
                        }
                        float land = Down + 0.12f + 0.02f * i;
                        Ring(o, Blue, t, land, 8, 1, 0.1f, 0.26f, x, y, true);
                        float u = U(t, land, Life);
                        Put(o, FxShape.Plus, FxRamp.Heal, 5, 0, x, y + 3 + 12 * u, 1 - u * u);
                    }
                    FxLayers.Light(o, FxRamp.Heal, R * 0.8f, 0.55f * U(t, 0, 0.2f) * (1 - U(t, 0.6f, Life)), 0, 8);
                    return Life;
                }

                // The whistle goes out from the lips; a dusty door bangs open, a wolf's mask bursts out of it howling,
                // and its prints run one lap round the caster.
                case "beast_call":
                {
                    const float Life = 1.0f, Out1 = 0.16f;
                    const FxRamp Hide = FxRamp.Sand;
                    SummonerPlace(0, 1, out float x, out float y);
                    for (int k = 0; k < 2; k++)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float u = U(t, 0.02f + k * 0.09f, 0.26f + k * 0.09f);
                            if (u > 0 && u < 1) Put(o, FxShape.Crescent, FxRamp.Holy, SkillFxArt.Even(6 + 16 * u), 70, 0, 20, 1 - u * u, side > 0 ? 25 : 155);
                        }
                    SummonerDoor(o, Hide, t, 0, 0.7f, 17, x, y - 6, 20, 0.08f);
                    Puffs(o, FxRamp.Dust, 6, t, 0.08f, 0.6f, 8, 24, seed, 9, 0.7f, x, y - 6);
                    if (In(t, 0.1f, 0.68f))
                    {
                        float rise = Out(U(t, 0.1f, 0.24f)), gone = U(t, 0.5f, 0.68f);
                        SummonerMask(o, Hide, FxRamp.Gold, x, y - 4 + 20 * rise, 8 + 6 * rise, U(t, Out1, 0.26f), 1, 1 - gone, gone, 0.72f);
                    }
                    for (int k = 0; k < 7; k++)
                    {
                        float born = 0.22f + k * 0.045f, a = 150 - k * 46;
                        if (!In(t, born, Life)) continue;
                        Put(o, FxShape.Sprig, FxRamp.Dust, 8, SkillFxArt.SprigPaw, Cos(a) * (27 + (k & 1) * 6), Sin(a) * (22 + (k & 1) * 5), 0.95f * (1 - U(t, Life - 0.26f + k * 0.02f, Life)), a - 180, true);
                        if (t < born + 0.12f) Put(o, FxShape.Smoke, FxRamp.Dust, 6, 1, Cos(a) * 28, Sin(a) * 23 + 3, 0.6f);
                    }
                    FxLayers.Light(o, Hide, 30, 0.6f * (1 - U(t, 0.2f, 0.5f)), x, y);
                    return Life;
                }

                // One wide door under the caster's own feet: the staff stirs it and a whirl of small spirits pours out,
                // four of them to stay; with the staff lifted the rest go up all together.
                case "spirit_horde":
                {
                    const float Life = 1.15f, Lift = 0.42f;
                    SummonerDoor(o, Veil, t, 0, 0.8f, 32, 0, 1, 45, 0.1f);
                    if (In(t, 0.02f, 0.42f))
                    {
                        float u = U(t, 0.02f, 0.42f);
                        Put(o, FxShape.Moon, Blue, 22, 130, 0, 3, 1 - u * u, dir + 360 * u);
                        Put(o, FxShape.Moon, Veil, 26, 90, 0, 3, 0.7f * (1 - u * u), dir + 360 * u - 40);
                    }
                    for (int i = 0; i < 4; i++)
                        SummonerWisp(o, Blue, t, 0.05f + i * 0.02f, 0.66f, i * 90 + 100, 330, 6, 40, 8, 0.75f, 0, 2, 9, 3);
                    for (int i = 0; i < 8; i++)
                        SummonerWisp(o, i % 2 == 0 ? Veil : Blue, t, 0.09f + i * 0.02f, 0.5f + 0.1f * Rnd(seed, i, 1), i * 45 + 20, 260, 4, 26 + 22 * Rnd(seed, i, 2), 10, 0.75f, 0, 2, 5, 1, 0.9f);
                    Reach(o, Veil, t, A, 36, 1, 0.3f, true, 16);
                    for (int i = 0; i < 10; i++)
                    {
                        float born = Lift + 0.02f * i, u = (t - born) / 0.46f;
                        if (u < 0 || u >= 1) continue;
                        Spot(seed + 3, i, 10, 30, out float x, out float y);
                        Put(o, FxShape.Wisp, i % 3 == 0 ? Veil : Blue, 5, (int)(t * 14 + i) & 3, x, y * 0.7f + 58 * Out(u), 1 - u * u, 90);
                    }
                    FxLayers.Light(o, Blue, 54, 0.8f * (1 - U(t, 0.4f, 0.9f)), 0, 6);
                    return Life;
                }

                // They all come home into the arms, and are let go: ghost fire leaps out to the reach and stands there
                // burning while the wisps go on past it.
                case "spirit_blast":
                {
                    const float Life = 1.15f, B = 0.1f;
                    if (R < 1) R = 48;
                    for (int i = 0; i < 6 && t < B; i++)
                    {
                        float a = i * 60 + 200 * t / B, r = 34 * (1 - t / B) + 4;
                        Put(o, FxShape.Wisp, Blue, 7, i & 3, Cos(a) * r, 8 + Sin(a) * r * 0.8f, 0.5f + 0.5f * t / B, a + 130);
                    }
                    if (t < B) { FxLayers.Light(o, Blue, 40, t / B, 0, 8); return Life; }
                    if (t < B + 0.05f) Put(o, FxShape.Glint, FxRamp.Holy, 25, 2, 0, 10);
                    // It goes off under and round the caster, never over: the arms flung wide are to be seen.
                    if (In(t, B, B + 0.34f))
                    {
                        float u = U(t, B, B + 0.34f);
                        int wide = SkillFxArt.Even(R * (0.6f + 0.9f * Out(u)));
                        for (int side = 0; side < 2; side++) Put(o, FxShape.Luna, Blue, wide, 1 + (int)(u * 5.9f), 0, 2, 0.75f, side * 180 + 90, true);
                        for (int k = 0; k < 6; k++)
                        {
                            float a = k * 60 + 30, r = R * (0.25f + 0.5f * Out(u));
                            Put(o, FxShape.Moon, k % 2 == 0 ? Blue : Veil, SkillFxArt.Even(14 + 10 * u), 84, Cos(a) * r, 6 + Sin(a) * r * 0.92f, 1 - u * u, a);
                        }
                    }
                    FxLayers.Shock(o, Blue, t, B, R * 1.05f, 0, 0, 0.34f, true);
                    FxLayers.Splits(o, Blue, 6, t, B, 0.95f, R * 0.8f, seed);
                    // The fire runs out and stands at the edge.
                    float far = R * (0.35f + 0.62f * Out(U(t, B, B + 0.2f)));
                    SummonerFires(o, Blue, t, B, 0.82f, 12, far, 0, 0, 0.92f, 17, seed);
                    SummonerFires(o, Veil, t, B + 0.1f, 0.6f, 6, far * 0.55f, 0, 0, 0.92f, 12, seed + 1);
                    for (int i = 0; i < 9; i++)
                        SummonerWisp(o, i % 3 == 0 ? Veil : Blue, t, B + 0.01f * i, 0.5f, i * 40 + 20 * Rnd(seed, i, 1), 70, 8, R * 1.25f, 6, 0.95f, 0, 4, i % 3 == 0 ? 9 : 7, 1);
                    // The answer: the fires go up as sparks.
                    Float(o, FxShape.Dot, Blue, 2, 0, 12, t, 0.6f, Life, R, 26, seed + 2);
                    Ring(o, Veil, t, 0.66f, R * 0.9f, 1, 0.12f, 0.36f, 0, 0, true);
                    FxLayers.Light(o, Blue, R * 1.5f, 1 - U(t, 0.2f, 0.9f), 0, 6);
                    return Life;
                }

                // The staff's cut hangs in the air and goes down into the floor as the seam of a door. The leaves are drawn
                // aside with the hand; claws come over the edge, and a horned mask climbs out and opens its eyes.
                case "phantom_call":
                {
                    const float Life = 1.3f, Seam = 0.11f, Eyes = 0.56f, Gone = 0.94f;
                    SummonerPlace(0, 1, out float x, out float y);
                    y -= 6;
                    Darken(o, FxRamp.Night, t, 0, 0.1f, 0.8f, 0.4f, 52, 0.55f, x, y);
                    if (t < 0.3f) Put(o, FxShape.Cut, t < Seam ? FxRamp.Holy : Veil, CutLength(18 + 46 * U(t, 0, Seam)), 3, x, y + 48 - 32 * U(t, 0, Seam), 1 - U(t, Seam, 0.3f), 90);
                    SummonerDoor(o, Veil, t, 0.05f, 1.05f, 27, x, y, 0, 0.26f, 0.12f);
                    if (In(t, 0.04f, 1.1f)) Put(o, FxShape.Broken, Veil, 68, SkillFxArt.BrokenFrame(1, 1, (int)(t * 8)), x, y, 0.85f * (1 - U(t, 0.9f, 1.1f)), 0, true);
                    float grip = Math.Min(U(t, 0.2f, 0.28f), 1 - U(t, 0.8f, Gone));
                    float pull = 3 * (float)Math.Sin(U(t, 0.28f, 0.5f) * Math.PI);
                    SummonerClaw(o, Veil, x - 25 - pull, y + 2 - 5 * U(t, 0.2f, 0.28f), 11, -110, grip);
                    SummonerClaw(o, Veil, x + 25 + pull, y + 2 - 5 * U(t, 0.2f, 0.28f), 11, -70, grip);
                    if (In(t, 0.28f, 1.12f))
                    {
                        float rise = Out(U(t, 0.28f, 0.66f)), gone = U(t, Gone, 1.12f);
                        float my = y + 2 + 30 * rise + (float)Math.Sin(t * 7) * 1.2f;
                        SummonerMask(o, Veil, FxRamp.Holy, x, my, 12 + 6 * rise, 0.8f * U(t, Eyes, Eyes + 0.1f), t >= Eyes ? 1 : 0, 0.5f + 0.5f * rise - gone, gone);
                        // Its two long horns.
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Moon, Veil, 14, 110, x + side * (6 + 7 * rise), my + 25 * rise, (rise - gone) * 0.9f, side > 0 ? -30 : 210);
                    }
                    if (In(t, Eyes, Eyes + 0.16f)) Put(o, FxShape.Glint, FxRamp.Holy, 17, 1, x, y + 36, 1 - U(t, Eyes, Eyes + 0.16f));
                    for (int i = 0; i < 6; i++)
                        SummonerWisp(o, Veil, t, 0.22f + i * 0.07f, 0.66f, i * 60, 220, 22, 12, 44, 0.45f, x, y, 6, 1, 0.9f);
                    Fly(o, FxShape.Shard, Veil, 7, 1, 8, t, Gone, 0.3f, 6, 34, seed, 0, 6, x, y + 30, true);
                    Puffs(o, FxRamp.Shade, 6, t, 0.12f, 0.8f, 16, 34, seed, 9, 0.6f, x, y);
                    FxLayers.Light(o, Veil, 60, 0.85f * U(t, 0.05f, 0.3f) * (1 - U(t, 0.9f, Life)), x, y + 10);
                    return Life;
                }

                // Two halves of one door, one teal and one violet, whirl round under the feet and change sides while two
                // wisps cross from hand to hand; on the landing the whole wheel stops dead and pops.
                case "swap":
                {
                    const float Life = 1.05f, Land = 0.3f;
                    float spin = 640 * Out(U(t, 0, Land)) + 30 * U(t, Land, 0.7f), left = 1 - U(t, 0.62f, 0.84f);
                    int size = SkillFxArt.Even((24 + 32 * Out(U(t, 0, 0.12f))) * (0.2f + 0.8f * left * (2 - left)));
                    if (left > 0) Put(o, FxShape.Dusk, FxRamp.Night, size + 8, 0, 0, 0, 0.95f, 0, true);
                    if (left > 0)
                    {
                        Put(o, FxShape.Luna, Blue, size, 3, 0, 0, 0.7f, dir + spin - 200 * (1 - left), true);
                        Put(o, FxShape.Luna, Veil, size, 3, 0, 0, 0.7f, dir + spin + 180 - 200 * (1 - left), true);
                        Put(o, FxShape.Luna, FxRamp.Holy, size + 4, 8, 0, 0, 0.8f, 0, true);
                    }
                    if (t < Land + 0.1f)
                        for (int side = 0; side < 2; side++)
                        {
                            float a = dir + spin * 1.15f + side * 180, fade = 1 - U(t, Land - 0.04f, Land + 0.1f);
                            Put(o, FxShape.Arc, side == 0 ? Blue : Veil, SkillFxArt.Even(26 + 14 * U(t, 0, Land)), SkillFxArt.ArcFrame(130, t < 0.2f ? 0 : 2), 0, 7, fade, a);
                            Put(o, FxShape.Glint, FxRamp.Holy, 9, 1, Cos(a + 60) * (26 + 12 * U(t, 0, Land)), 7 + Sin(a + 60) * (26 + 12 * U(t, 0, Land)), fade);
                        }
                    // The trade: each goes over to where the other was.
                    for (int side = 0; side < 2; side++)
                    {
                        FxRamp mine = side == 0 ? Blue : Veil;
                        SummonerWisp(o, mine, t, 0.02f, 0.5f, dir + side * 180, 200, 44, 40, 0, 0.6f, 0, 8, 11, 4);
                        Ring(o, mine, t, Land + 0.12f, 12, 2, 0.08f, 0.32f, Cos(dir + side * 180 + 180) * 40, 6 + Sin(dir + side * 180 + 180) * 24);
                        if (In(t, Land + 0.12f, 0.8f)) Put(o, FxShape.Glint, mine, 13, 2, Cos(dir + side * 180 + 180) * 40, 8 + Sin(dir + side * 180 + 180) * 24, 1 - U(t, 0.6f, 0.8f));
                    }
                    Reach(o, FxRamp.Holy, t, Land, Math.Max(R, 24), 2, 0.3f, false, 16);
                    FxLayers.Shock(o, Veil, t, Land, 40, 0, 2, 0.3f, true);
                    Fly(o, FxShape.Shard, Blue, 8, 1, 7, t, Land, 0.36f, 12, 46, seed, 0, 4, 0, 8, true);
                    Fly(o, FxShape.Shard, Veil, 8, 1, 7, t, Land, 0.36f, 12, 42, seed + 1, 0, 4, 0, 8, true);
                    Puffs(o, FxRamp.Dust, 5, t, Land, 0.8f, 14, 30, seed, 8, 0.6f);
                    if (In(t, 0.82f, 0.92f)) Put(o, FxShape.Glint, FxRamp.Holy, 13, 2, 0, 4);
                    Float(o, FxShape.Dot, Blue, 2, 1, 6, t, 0.55f, Life, 26, 20, seed);
                    FxLayers.Light(o, Blue, 48, 0.9f * (1 - U(t, 0.35f, 0.8f)), 0, 6);
                    return Life;
                }

                // Sworn on one knee, a seal turns under the caster; a mask with quiet eyes rises behind, and its two great
                // arms come round from both sides and close. What they leave is a ring of keepers going round.
                case "guardian":
                {
                    const float Life = 1.45f, Rise = 0.3f, Clasp = 0.62f;
                    SummonerDoor(o, Blue, t, 0, 1.0f, 30, 0, 0, 90, 0.2f, 0.14f);
                    if (In(t, 0.02f, 1.3f))
                    {
                        float seal = Math.Min(U(t, 0, 0.1f), 1 - U(t, 1.05f, 1.3f));
                        Put(o, FxShape.Rune, FxRamp.Gold, 84, (int)(t * 9) & 15, 0, 0, 0.85f * seal, 0, true);
                        Put(o, FxShape.Reticle, FxRamp.Gold, SkillFxArt.Even(66 - 10 * U(t, Rise, Clasp)), 0, 0, 0, 0.7f * seal, 0, true);
                    }
                    if (In(t, 0.24f, 1.16f))
                    {
                        float rise = Out(U(t, 0.24f, 0.5f)), gone = U(t, 0.98f, 1.16f), my = 8 + 38 * rise;
                        SummonerMask(o, Blue, FxRamp.Gold, 0, my, 13 + 4 * rise, 0, t > 0.46f ? 1 : 0.4f, rise * (1 - gone), gone);
                        Put(o, FxShape.Glint, FxRamp.Gold, 9, 2, 0, my + 15, U(t, 0.46f, 0.54f) * (1 - gone));
                    }
                    if (In(t, Rise, 0.9f))
                    {
                        float close = U(t, Rise, Clasp), eased = close * close * (3 - 2 * close), fade = Math.Min(U(t, Rise, Rise + 0.08f), 1 - U(t, 0.74f, 0.9f));
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float ax = side * (34 - 32 * eased), turn = side > 0 ? 28 * (1 - eased) : 180 - 28 * (1 - eased);
                            Put(o, FxShape.Moon, Blue, 34, 128, ax, 10, fade, turn);
                            Put(o, FxShape.Moon, FxRamp.Gold, 28, 104, ax, 10, 0.75f * fade, turn);
                            SummonerClaw(o, Blue, side * (52 - 42 * eased), -4 - 14 * eased, 10, side > 0 ? 200 : -20, fade);
                        }
                    }
                    if (In(t, Clasp, Clasp + 0.14f)) Put(o, FxShape.Glint, FxRamp.Holy, 21, 2, 0, -8, 1 - U(t, Clasp + 0.05f, Clasp + 0.14f));
                    FxLayers.Shock(o, FxRamp.Gold, t, Clasp, 48, 0, 2, 0.34f, true);
                    Ring(o, Blue, t, Clasp, 34, 2, 0.1f, 0.36f, 0, 6);
                    for (int i = 0; i < 6; i++)
                        SummonerWisp(o, i % 2 == 0 ? Blue : FxRamp.Gold, t, Clasp + 0.02f, 0.78f, i * 60, 330, 24, 32, 6, 0.55f, 0, 6, 8, 1);
                    Float(o, FxShape.Dot, FxRamp.Gold, 2, 1, 8, t, 0.7f, Life, 30, 28, seed);
                    FxLayers.Light(o, Blue, 62, 0.85f * U(t, 0, 0.2f) * (1 - U(t, 0.9f, Life)), 0, 10);
                    return Life;
                }

                // Palms down and the floor splits red; up out of it, over the caster, a burning beast's head opens its jaws
                // and roars, the sound going out in waves. Fire catches on every summon at the same moment.
                case "wild":
                {
                    const float Life = 1.45f, Roar = 0.32f, Hush = 0.86f;
                    const FxRamp Hot = FxRamp.Fire;
                    SummonerDoor(o, Hot, t, 0, 0.95f, 26, 0, 0, 0, 0.1f, 0.12f);
                    FxLayers.Splits(o, Hot, 8, t, 0.08f, 1.2f, 54, seed);
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k < 3 ? 200 - k * 9 : -20 + (k - 3) * 9, u = U(t, 0.08f, 0.15f);
                        if (u > 0 && t < 0.7f) Put(o, FxShape.Sprig, Hot, 22, SkillFxArt.SprigSlash + 1, Cos(a) * (20 + 16 * u) , Sin(a) * 30 - 2 + (k % 3) * 7, 1 - U(t, 0.4f, 0.7f), k < 3 ? 200 : -20, true);
                    }
                    if (In(t, 0.18f, 1.06f))
                    {
                        float rise = Out(U(t, 0.18f, Roar)), jaw = U(t, Roar - 0.04f, Roar + 0.05f) * (1 - 0.6f * U(t, 0.7f, Hush)), gone = U(t, Hush, 1.06f);
                        float shake = In(t, Roar, 0.72f) ? (float)Math.Sin(t * 90) * 1.2f : 0;
                        SummonerMask(o, Hot, FxRamp.Holy, shake, 16 + 31 * rise, 14 + 9 * rise, jaw, 1, rise * (1 - gone), gone, 0.7f);
                        // Its mane.
                        for (int k = 0; k < 7; k++)
                        {
                            float a = 90 + (k - 3) * 27, r = (18 + 12 * rise) * (1 + 0.5f * gone);
                            Put(o, FxShape.Flame, Hot, SkillFxArt.Even(12 + 6 * Rnd(seed, k, 1)), (int)(t * 13 + k) & 3, shake + Cos(a) * r, 20 + 28 * rise + Sin(a) * r, rise * (1 - gone), a - 90);
                        }
                    }
                    for (int k = 0; k < 3; k++)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float u = U(t, Roar + k * 0.11f, Roar + 0.32f + k * 0.11f);
                            if (u > 0 && u < 1) Put(o, FxShape.Crescent, k == 1 ? FxRamp.Gold : Hot, SkillFxArt.Even(20 + 54 * Out(u)), 80, 0, 26, 1 - u * u, side > 0 ? -6 : 186);
                        }
                    FxLayers.Shock(o, Hot, t, Roar, 66, 0, 0, 0.36f, true);
                    FxLayers.Embers(o, Hot, 12, t, Roar, 60, seed, 0, 26);
                    SummonerFires(o, Hot, t, Roar, 1.15f, 8, 34, 0, 0, 0.7f, 14, seed);
                    int count = c.Points != null ? c.Points.Length / 2 : 0;
                    for (int i = 0; i < count; i++)
                    {
                        float x = c.Points[2 * i], y = c.Points[2 * i + 1] + 8;
                        Ring(o, Hot, t, Roar + 0.05f * i, 13, 2, 0.08f, 0.3f, x, y);
                        if (In(t, Roar + 0.05f * i, 1.2f)) Put(o, FxShape.Flame, Hot, 16, (int)(t * 13 + i) & 3, x, y + 10, 1 - U(t, 0.95f, 1.2f));
                    }
                    Float(o, FxShape.Dot, Hot, 2, 1, 8, t, 0.8f, Life, 40, 34, seed + 4);
                    FxLayers.Light(o, Hot, 74, (0.5f + 0.5f * U(t, Roar - 0.05f, Roar)) * (1 - U(t, 0.8f, Life)), 0, 14);
                    return Life;
                }

                // The order given: a gate stands at the staff's end and the chevrons of the road light one after another;
                // down it goes a pack of three, a gold mask in front, and stragglers after the wave of the hand.
                case "command":
                {
                    const float Life = 1.35f, Far = 128;
                    const FxRamp Gilt = FxRamp.Gold;
                    float px = -dy, py = dx;
                    SummonerDoor(o, Gilt, t, 0, 0.7f, 20, 0, 0, dir + 90, 0.06f, 0.14f);
                    Ring(o, Gilt, t, A, 30, 2, 0.1f, 0.3f, 0, 0, true);
                    if (In(t, A, A + 0.12f)) Put(o, FxShape.Glint, FxRamp.Holy, 21, 2, dx * 22, 8 + dy * 22, 1 - U(t, A + 0.04f, A + 0.12f));
                    for (int k = 0; k < 5; k++)
                    {
                        float at = 26 + k * 21, born = A + 0.035f * k, end = 0.95f + 0.04f * k;
                        if (!In(t, born, end)) continue;
                        float bright = t < born + 0.08f ? 1 : 0.75f * (1 - U(t, end - 0.25f, end)), wing = 11 - k * 0.6f;
                        int thick = t < born + 0.08f ? 3 : 2;
                        for (int side = -1; side <= 1; side += 2)
                            SummonerLine(o, Gilt, dx * (at + 7), dy * (at + 7), dx * (at - 4) + px * side * wing, dy * (at - 4) + py * side * wing, thick, bright, true);
                    }
                    // The pack: the mask first, a smaller one on either flank half a length behind, prints in the dust.
                    float run = U(t, A, 0.62f), ahead = 14 + Far * (0.25f * run + 0.75f * run * run * (3 - 2 * run));
                    if (In(t, 0.04f, 0.78f))
                    {
                        float gone = U(t, 0.6f, 0.78f), bound = Math.Abs((float)Math.Sin(run * 9)) * 6;
                        SummonerMask(o, Gilt, FxRamp.Holy, dx * ahead, 8 + dy * ahead + bound, 15, 0.4f + 0.6f * U(run, 0.6f, 0.9f), 1, U(t, 0.04f, 0.1f) * (1 - gone), gone);
                        for (int k = 1; k <= 4; k++)
                        {
                            float back = ahead - k * 11;
                            if (back > 6) Put(o, FxShape.Streak, k % 2 == 0 ? Blue : Gilt, 20 - 2 * k, 2, dx * back + px * (k % 2 * 2 - 1) * 7, 8 + dy * back + py * (k % 2 * 2 - 1) * 7, (0.9f - 0.15f * k) * (1 - gone), dir);
                        }
                    }
                    for (int side = -1; side <= 1; side += 2)
                        for (int k = 0; k < 3; k++)
                        {
                            float at = ahead - 18 - k * 9, wave = (float)Math.Sin(t * 18 + side + k * 0.7f) * 3 + side * 19;
                            if (at < 4 || t > 0.86f) continue;
                            float x = dx * at + px * wave, y = 8 + dy * at + py * wave, fade = 1 - U(t, 0.68f, 0.86f);
                            if (k == 0) SummonerMask(o, Blue, FxRamp.Holy, x, y, 9, 0, 0.6f, fade, 1 - fade, 0.8f);
                            else Put(o, FxShape.Lump, Blue, 9 - 2 * k, 4 * k, x, y, fade * (0.85f - 0.2f * k));
                        }
                    for (int k = 0; k < 5; k++)
                    {
                        float at = 32 + k * 20, side = k % 2 * 2 - 1;
                        if (ahead < at + 10 || t > Life) continue;
                        Put(o, FxShape.Sprig, FxRamp.Dust, 8, SkillFxArt.SprigPaw, dx * at + px * side * 5, dy * at + py * side * 5, 0.8f * (1 - U(t, 0.9f, 1.2f)), dir - 90, true);
                    }
                    Puffs(o, FxRamp.Dust, 3, t, A, 0.6f, 6, 22, seed, 8, 0.6f, -dx * 6, -dy * 6);
                    // The wave of the hand, and the last of them away.
                    Ring(o, Blue, t, 0.66f, 22, 2, 0.1f, 0.3f, 0, 0, true);
                    for (int i = 0; i < 5; i++)
                    {
                        float u = (t - 0.66f - 0.05f * i) / 0.42f;
                        if (u <= 0 || u >= 1) continue;
                        float at = 8 + 86 * u, off = (i - 2) * 9 * (1 - 0.4f * u);
                        Put(o, FxShape.Wisp, i % 2 == 0 ? Gilt : Blue, 9, (int)(t * 14 + i) & 3, dx * at + px * off, 8 + dy * at + py * off + (float)Math.Sin(u * Math.PI) * 9, 1 - u * u, dir);
                    }
                    FxLayers.Light(o, Gilt, 50, 0.9f * (1 - U(t, 0.3f, 0.7f)), 0, 6);
                    if (t < 0.78f) FxLayers.Light(o, Gilt, 46, 0.8f * (1 - U(t, 0.55f, 0.78f)), dx * ahead, 8 + dy * ahead);
                    return Life;
                }

                case "phantom_king": return SummonerKingComes(c, t, o);
                case "spirit_legion": return SummonerRiver(c, t, o);
            }
            return -1;
        }

        // The king of phantoms, four acts. The light goes and a seam runs across the whole floor; the leaves are heaved
        // apart, claws take hold of the edge and the king climbs out, crowned as his eyes open; one sweep of his hand; then
        // quiet, he goes down again (the one who stays is the king of the game's size), and the door is slammed over him.
        static float SummonerKingComes(in FxContext c, float t, List<FxStamp> o)
        {
            const float Life = 4.2f, Heave = 0.3f, Risen = 1.3f, Crowned = 1.42f, Swipe = 1.93f, Sinks = 2.45f, Slam = 3.05f, D = 88;
            const FxRamp Veil = FxRamp.Violet;
            int seed = c.Seed;
            float dir = c.Dir * Deg;
            Darken(o, FxRamp.Night, t, 0, 0.3f, 3.1f, 0.7f, 128, 0.72f);

            // Breath held: the seam, the floor shaking, motes going down into it.
            Gather(o, Veil, t, 0.1f, 60, 10, seed, 0, 6);
            if (In(t, 0.02f, 0.45f))
            {
                float grow = Out(U(t, 0.02f, 0.3f));
                Put(o, FxShape.Cut, FxRamp.Holy, CutLength(2 * D * grow), 3, 0, 0, 1 - U(t, 0.36f, 0.45f), 90, true);
                Put(o, FxShape.Cut, Veil, CutLength(2 * D * grow), 7, (float)Math.Sin(t * 80) * 2, 0, 0.8f * (1 - U(t, 0.36f, 0.45f)), 90, true);
            }
            FxLayers.Splits(o, Veil, 10, t, 0.1f, 0.95f, D * 1.1f, seed);
            FxLayers.Shock(o, Veil, t, 0.1f, 56, 0, 0, 0.3f, true);
            FxLayers.Rubble(o, FxRamp.Dust, 8, t, 0.12f, 70, seed);

            // The door, as wide as the floor there is.
            SummonerDoor(o, Veil, t, Heave - 0.05f, Slam + 0.05f, D, 0, 0, 0, 0.5f, 0.07f);
            if (In(t, 0.12f, Slam))
            {
                float seal = U(t, 0.12f, 0.4f);
                Put(o, FxShape.Broken, FxRamp.Gold, 206, SkillFxArt.BrokenFrame(1, 1, (int)(t * 5)), 0, 0, 0.8f * seal, 0, true);
                Put(o, FxShape.Broken, Veil, 220, SkillFxArt.BrokenFrame(2, 2, 60 - (int)(t * 5)), 0, 0, 0.7f * seal, 0, true);
                for (int k = 0; k < 8; k++)
                    Put(o, FxShape.Glint, FxRamp.Gold, 7 + ((int)(t * 6) + k & 1) * 2, 1, Cos(k * 45 + 22 + t * 14) * 103, Sin(k * 45 + 22 + t * 14) * 103, seal, 0, true);
            }

            // What comes up before him: wisps from all over the opening, winding up round where he will stand.
            for (int i = 0; i < 16; i++)
                SummonerWisp(o, i % 4 == 0 ? FxRamp.Spirit : Veil, t, 0.45f + i * 0.055f, 0.95f, i * 67, 250, 74, 26, 78, 0.6f, 0, -4, i % 4 == 0 ? 7 : 9, 1, 0.95f);

            // The king.
            float rise = U(t, 0.7f, Risen);
            rise = rise * rise * (3 - 2 * rise);
            float sink = U(t, Sinks, Slam - 0.1f);
            sink *= sink;
            float there = Math.Min(U(t, 0.7f, 0.85f), 1 - U(t, Slam - 0.25f, Slam - 0.08f)), up = rise * (1 - sink);
            float ky = -14 + 60 * up + (float)Math.Sin(t * 3.2f) * 1.6f * up, W = 20 + 9 * up;
            bool swung = In(t, Swipe - 0.02f, Swipe + 0.4f);
            if (there > 0)
            {
                // His shoulders and mantle: long curves falling away on both sides.
                for (int side = -1; side <= 1; side += 2)
                {
                    float turn = side > 0 ? 18 : 162;
                    Put(o, FxShape.Moon, Veil, 58, 84, side * 4, ky - 38, 0.95f * there * up, turn);
                    Put(o, FxShape.Moon, Veil, 46, 78, side * 4, ky - 34, 0.7f * there * up, turn);
                    Put(o, FxShape.Moon, FxRamp.Gold, 38, 40, side * 2, ky - 24, 0.9f * there * up, side > 0 ? 40 : 140);
                }
                float roar = swung ? 1 : 0.25f * U(t, Crowned, Crowned + 0.1f);
                SummonerMask(o, Veil, FxRamp.Holy, 0, ky, W, roar, t >= Crowned ? 1 : 0, there);
            }
            // The claws on the door's edge: over it, hauling, and let go for the blow.
            float hold = Math.Min(U(t, 0.55f, 0.66f), 1 - U(t, Swipe - 0.12f, Swipe));
            for (int side = -1; side <= 1; side += 2)
                SummonerClaw(o, Veil, side * (74 - 8 * U(t, 0.7f, Risen)), -14 + 12 * U(t, 0.55f, 0.66f), 18, side > 0 ? -60 : -120, hold);
            // The crown comes down onto him and his eyes open.
            if (t >= 1.1f && there > 0)
            {
                float fall = U(t, 1.1f, Crowned);
                SummonerCrown(o, t, 0, ky + W * 0.8f + 40 * (1 - fall) * (1 - fall), W, fall * there);
            }
            if (In(t, Crowned, Crowned + 0.1f)) Put(o, FxShape.Glint, FxRamp.Holy, 41, 2, 0, ky + W);
            Ring(o, FxRamp.Gold, t, Crowned, 60, 2, 0.14f, 0.4f, 0, ky);
            FxLayers.Embers(o, FxRamp.Gold, 12, t, Crowned, 60, seed + 1, 0, ky + 20);

            // The blow: four claws' width across the whole front, and the floor answers.
            if (In(t, Swipe - 0.02f, Swipe + 0.42f))
            {
                float u = U(t, Swipe - 0.02f, Swipe + 0.12f), fade = 1 - U(t, Swipe + 0.12f, Swipe + 0.42f);
                int worn = t < Swipe + 0.1f ? 0 : t < Swipe + 0.22f ? 1 : t < Swipe + 0.32f ? 2 : 3;
                for (int k = 0; k < 4; k++)
                    Put(o, FxShape.Arc, k == 1 ? FxRamp.Holy : Veil, 96 - k * 14, SkillFxArt.ArcFrame((int)(40 + 130 * u), worn), 0, 4, fade * (1 - 0.12f * k), dir - 60 + 60 * u + k * 5);
            }
            FxLayers.Shock(o, Veil, t, Swipe, 116, 0, 0, 0.42f, true);
            FxLayers.Splits(o, Veil, 8, t, Swipe, 2.75f, 104, seed + 2);
            FxLayers.Rubble(o, FxRamp.Shade, 6, t, Swipe, 90, seed + 3);
            Fly(o, FxShape.Shard, Veil, 11, 1, 14, t, Swipe, 0.55f, 40, 118, seed + 4, 8, 0, 0, 6, true, 170, dir);
            // Quiet: ash of light drifting down over him.
            if (In(t, 2.1f, Slam))
                for (int i = 0; i < 12; i++)
                {
                    float u = Frac((t - 2.1f) * 0.8f + Rnd(seed, i, 21));
                    Put(o, FxShape.Dot, i % 3 == 0 ? FxRamp.Gold : Veil, 2, 1, (Rnd(seed, i, 22) - 0.5f) * 150 + (float)Math.Sin(u * 6 + i) * 4, 84 - 100 * u, (float)Math.Sin(u * Math.PI) * U(t, 2.1f, 2.3f));
                }

            // Slammed: the two leaves are one again, and break up in their own light.
            if (t >= Slam)
            {
                float u = U(t, Slam, Life);
                if (t < Slam + 0.5f)
                {
                    Put(o, FxShape.Luna, Veil, (int)(2 * D), 0, 0, 0, 0.55f * (1 - U(t, Slam + 0.1f, Slam + 0.34f)), 0, true);
                    Put(o, FxShape.Cut, FxRamp.Holy, CutLength(2 * D), 3, 0, 0, 1 - U(t, Slam + 0.2f, Slam + 0.5f), 90, true);
                }
                if (t < Slam + 0.08f) Put(o, FxShape.Glint, FxRamp.Holy, 45, 2, 0, 6);
                FxLayers.Splits(o, Veil, 10, t, Slam + 0.04f, Slam + 0.8f, D, seed + 8);
                FxLayers.Shock(o, FxRamp.Gold, t, Slam, 124, 0, 0, 0.5f, true);
                FxLayers.Shock(o, Veil, t, Slam + 0.08f, 100, 0, 0, 0.5f, true);
                Puffs(o, FxRamp.Dust, 14, t, Slam, Slam + 0.7f, D * 0.8f, D * 1.25f, seed + 5, 13, 0.75f);
                Fly(o, FxShape.Shard, Veil, 9, 2, 12, t, Slam + 0.04f, 0.7f, 20, 110, seed + 6, 26, 0, 0, 0, true);
                // The seam goes on breathing out lights for a while.
                for (int i = 0; i < 22; i++)
                {
                    float born = Slam + 0.12f + 0.5f * Rnd(seed, i, 31), own = (t - born) / (0.5f + 0.15f * Rnd(seed, i, 32));
                    if (own <= 0 || own >= 1) continue;
                    float y = (Rnd(seed, i, 33) - 0.5f) * 2 * D * 0.9f, x = (Rnd(seed, i, 34) - 0.5f) * 26;
                    Put(o, i % 4 == 0 ? FxShape.Wisp : FxShape.Dot, i % 5 == 0 ? FxRamp.Gold : Veil, i % 4 == 0 ? 6 : 2, i & 1, x + (float)Math.Sin(own * 5 + i) * 3, y + 46 * Out(own), 1 - own * own, i % 4 == 0 ? 90 : 0);
                }
                Ring(o, Veil, t, Slam + 0.45f, 70, 1, 0.3f, 0.6f, 0, 0, true);
                if (u > 0.5f && u < 0.97f) Put(o, FxShape.Broken, FxRamp.Gold, 60, SkillFxArt.BrokenFrame(1, 2, (int)(t * 6)), 0, 0, 0.7f * (1 - U(u, 0.6f, 0.97f)), 0, true);
            }
            FxLayers.Light(o, Veil, 150, U(t, 0.1f, 0.5f) * (1 - U(t, Slam + 0.1f, Life)) * (swung ? 1 : 0.7f), 0, 10);
            if (In(t, Crowned, Slam)) FxLayers.Light(o, FxRamp.Gold, 60, 0.6f, 0, ky + 20);
            return Life;
        }

        // Where the staff's lantern points across the front, degrees from straight ahead: right, over to the left, back,
        // and home to the middle (HeroArt.SummonerLegion's own times).
        static float SummonerLantern(float t)
        {
            float a = U(t, 0.5f, 1.2f), b = U(t, 1.25f, 1.9f), d = U(t, 1.95f, 2.25f);
            a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); d = d * d * (3 - 2 * d);
            return -86 + 172 * a - 166 * b + 80 * d;
        }

        // The legion, four acts. The light goes and lanterns of ghost fire are lit one by one round the half circle; a door
        // opens at each end of it and the river pours out, following the staff across the front and back; it draws together
        // straight ahead and stands up as one pillar of lights; then the lanterns are blown out, one by one, and it is dark.
        static float SummonerRiver(in FxContext c, float t, List<FxStamp> o)
        {
            const float Life = 4.2f, Gate = 0.3f, Final = 2.68f, Last = 3.1f;
            const FxRamp Blue = FxRamp.Spirit, Veil = FxRamp.Violet;
            int seed = c.Seed;
            float R = c.Radius < 40 ? 102 : c.Radius, dir = c.Dir * Deg, dx = Cos(dir), dy = Sin(dir);
            Darken(o, FxRamp.Night, t, 0, 0.3f, Last, 0.8f, 128, 0.7f, dx * 30, dy * 30);
            Ring(o, Blue, t, 0.1f, 30, 2, 0.12f, 0.34f, 0, 0, true);
            Gather(o, Blue, t, 0.1f, 40, 8, seed, 0, 8);

            // The lanterns on the rim.
            for (int i = 0; i < 13; i++)
            {
                float born = 0.06f + 0.028f * i, end = Last + 0.12f + 0.045f * i;
                if (!In(t, born, end + 0.2f)) continue;
                float a = dir - 90 + i * 15, x = Cos(a) * R, y = Sin(a) * R;
                if (t >= end) { Put(o, FxShape.Smoke, FxRamp.Mist, 7, 1 + (int)(U(t, end, end + 0.2f) * 2.9f), x, y + 6 + 14 * U(t, end, end + 0.2f), 0.6f); continue; }
                float near = 1 - U(Math.Abs(SummonerLantern(t) - (a - dir)), 6, 34);
                int tall = SkillFxArt.Even((t < born + 0.08f ? 18 : 12) + 8 * near * U(t, 0.5f, 0.6f));
                Put(o, FxShape.Flame, Blue, tall, (int)(t * 11 + i) & 3, x, y + tall / 2f, 0.9f);
                Put(o, FxShape.Dashes, Blue, 14, (int)(t * 6) & 1, x, y, 0.7f, 0, true);
            }
            // The two gates.
            for (int side = -1; side <= 1; side += 2)
                SummonerDoor(o, side < 0 ? Blue : Veil, t, Gate + (side > 0 ? 0.08f : 0), 2.5f, 26, Cos(dir + side * 90) * R * 0.52f, Sin(dir + side * 90) * R * 0.52f, dir + 90, 0.16f);

            // The river: each keeps its own distance and its own place behind the lantern.
            float gather = U(t, 2.0f, 2.45f);
            gather = gather * gather * (3 - 2 * gather);
            if (In(t, 0.42f, Final + 0.12f))
                for (int i = 0; i < 34; i++)
                {
                    float lag = 0.02f + 0.3f * Rnd(seed, i, 41), born = 0.42f + 0.4f * Rnd(seed, i, 42);
                    if (t < born) continue;
                    float r = R * (0.24f + 0.74f * (i + Rnd(seed, i, 43)) / 34);
                    float In1(float time, bool acrossWay, float close)
                    {
                        float wave = (float)Math.Sin(time * 9 + i * 1.7f), a = dir + SummonerLantern(time - lag) + wave * 4 + (Rnd(seed, i, 44) - 0.5f) * 26 * (1 - close);
                        float far = r + (R * 0.62f - r) * 0.7f * close + wave * 3;
                        return acrossWay ? Cos(a) * far : Sin(a) * far + 5;
                    }
                    float x = In1(t, true, gather), y = In1(t, false, gather), bx = In1(t - 0.03f, true, gather), by = In1(t - 0.03f, false, gather);
                    float strength = U(t, born, born + 0.1f) * (1 - U(t, Final, Final + 0.12f)), heading = (float)Math.Atan2(y - by, x - bx) * Deg;
                    FxRamp ramp = i % 5 == 0 ? Veil : i % 11 == 3 ? FxRamp.Holy : Blue;
                    int head = 7 + 2 * (i % 3);
                    Put(o, FxShape.Wisp, ramp, head, (int)(t * 14 + i) & 3, x, y, strength, heading);
                    if (i % 2 == 0) Put(o, FxShape.Lump, ramp, head - 3, 8 + (i & 3), In1(t - 0.07f, true, gather), In1(t - 0.07f, false, gather) - 1, 0.7f * strength);
                }
            // The front of the wave: long crests of light, the way it is going.
            float swing = SummonerLantern(t) - SummonerLantern(t - 0.04f);
            if (In(t, 0.55f, 2.2f) && Math.Abs(swing) > 1.5f)
            {
                float strong = Math.Min(1, Math.Abs(swing) / 8), a = dir + SummonerLantern(t);
                for (int k = 0; k < 3; k++)
                    Put(o, FxShape.Arc, k == 1 ? Veil : Blue, SkillFxArt.Even(R * (0.96f - 0.24f * k)), SkillFxArt.ArcFrame(74 - 8 * k, 1, swing < 0), 0, 4, strong * (0.8f - 0.15f * k), a - Math.Sign(swing) * (22 + 7 * k));
            }
            // The floor under it.
            for (int k = 0; k < 6; k++)
            {
                float at = 0.62f + k * 0.26f;
                float a = dir + SummonerLantern(at), r = R * (0.45f + 0.4f * Rnd(seed, k, 51));
                Ring(o, Blue, t, at, 20, 2, 0.12f, 0.4f, Cos(a) * r, Sin(a) * r, true);
            }

            // All of them at one place, and up.
            float fx = dx * R * 0.62f, fy = dy * R * 0.62f;
            if (In(t, 2.2f, Final)) Put(o, FxShape.Luna, Blue, SkillFxArt.Even(76 - 50 * U(t, 2.2f, Final)), 8, fx, fy, 0.9f * U(t, 2.2f, 2.35f), 0, true);
            if (t >= Final)
            {
                if (t < Final + 0.07f) Put(o, FxShape.Glint, FxRamp.Holy, 45, 2, fx, fy + 10);
                if (t < Final + 0.42f)
                {
                    float u = U(t, Final, Final + 0.42f);
                    int thick = Math.Max(4, SkillFxArt.Even(30 * (1 - u * u)));
                    for (int k = 0; k < 5; k++)
                        Put(o, FxShape.Beam, k == 4 ? Veil : Blue, Math.Max(3, thick - 4 * k), (int)(t * 16) & 3, fx, fy + 16 + 32 * k, 1 - u * u, 90);
                }
                FxLayers.Shock(o, Blue, t, Final, R * 0.95f, fx, fy, 0.45f, true);
                FxLayers.Shock(o, Veil, t, Final + 0.1f, R * 0.7f, fx, fy, 0.45f, true);
                FxLayers.Splits(o, Blue, 8, t, Final, 3.7f, R * 0.6f, seed, fx, fy);
                SummonerFires(o, Blue, t, Final, 3.4f, 10, 16 + 34 * Out(U(t, Final, Final + 0.25f)), fx, fy, 0.85f, 18, seed + 7);
                for (int i = 0; i < 22; i++)
                    SummonerWisp(o, i % 4 == 0 ? Veil : Blue, t, Final + 0.012f * i, 0.7f + 0.2f * Rnd(seed, i, 61), i * 49, 200 + 80 * Rnd(seed, i, 62), 6, 22 + 46 * Rnd(seed, i, 63), 70 + 50 * Rnd(seed, i, 64), 0.5f, fx, fy, i % 3 == 0 ? 9 : 7, 1);
                // The last of them, long after: motes going up from the whole field.
                for (int i = 0; i < 20; i++)
                {
                    float born = Last - 0.1f + 0.45f * Rnd(seed, i, 71), u = (t - born) / 0.72f;
                    if (u <= 0 || u >= 1) continue;
                    float a = dir + (Rnd(seed, i, 72) - 0.5f) * 170, r = R * (float)Math.Sqrt(Rnd(seed, i, 73));
                    Put(o, i % 5 == 0 ? FxShape.Wisp : FxShape.Dot, i % 3 == 0 ? Veil : Blue, i % 5 == 0 ? 5 : 2, i % 2, Cos(a) * r + (float)Math.Sin(u * 5 + i) * 3, Sin(a) * r + 34 * u, (float)Math.Sin(u * Math.PI), i % 5 == 0 ? 90 : 0);
                }
            }
            float lead = dir + SummonerLantern(t);
            FxLayers.Light(o, Blue, 120, 0.7f * U(t, 0.05f, 0.4f) * (1 - U(t, Last, Life)), dx * 40, dy * 40);
            if (In(t, 0.5f, 2.2f)) FxLayers.Light(o, Blue, 60, 0.9f, Cos(lead) * R * 0.6f, Sin(lead) * R * 0.6f);
            if (In(t, Final, 3.3f)) FxLayers.Light(o, FxRamp.Holy, 90, 1 - U(t, Final, 3.3f), fx, fy + 10);
            return Life;
        }

        // ---- Where one of them bursts or lands (SimEventType.Burst: laid at its own place) ----

        static float SummonerHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Blue = FxRamp.Spirit, Veil = FxRamp.Violet;
            float R = Math.Max(20, c.Radius);
            int seed = c.Seed;
            switch (skill)
            {
                // A summon going off: a flat burst of ghost fire and its wisps flung out. Kept small, for eight can go at
                // once, and low: one goes off at the caster's own feet, and the arms flung wide are to be seen.
                case "spirit_blast":
                {
                    const float Life = 0.72f;
                    if (t < 0.05f) Put(o, FxShape.Glint, FxRamp.Holy, 17, 2, 0, 0);
                    if (t < 0.26f)
                    {
                        float u = U(t, 0, 0.26f);
                        int wide = SkillFxArt.Even(R * (0.6f + 0.6f * Out(u)));
                        for (int side = 0; side < 2; side++) Put(o, FxShape.Luna, Blue, wide, 1 + (int)(u * 5.9f), 0, 0, 0.75f, side * 180, true);
                        for (int k = 0; k < 3; k++)
                        {
                            float a = k * 120 + 90, r = R * (0.2f + 0.45f * Out(u));
                            Put(o, FxShape.Moon, Blue, SkillFxArt.Even(12 + 8 * u), 84, Cos(a) * r, Sin(a) * r * 0.92f, 1 - u * u, a);
                        }
                    }
                    FxLayers.Shock(o, Blue, t, 0.02f, R, 0, 0, 0.32f, true);
                    SummonerFires(o, Blue, t, 0.04f, 0.6f, 7, R * (0.3f + 0.6f * Out(U(t, 0, 0.18f))), 0, -4, 0.9f, 14, seed);
                    for (int i = 0; i < 6; i++)
                        SummonerWisp(o, i % 3 == 0 ? Veil : Blue, t, 0.01f * i, 0.44f, i * 60 + 30 * Rnd(seed, i, 1), 60, 5, R * 1.1f, 6, 0.95f, 0, 0, 7, 0);
                    Float(o, FxShape.Dot, Blue, 2, 0, 5, t, 0.36f, Life, R * 0.7f, 20, seed);
                    FxLayers.Light(o, Blue, R * 1.4f, 1 - U(t, 0.1f, 0.6f));
                    return Life;
                }

                // The king sets foot on the floor: a pillar comes down on him, and the shock goes out the four tiles he
                // strikes (World.Summoning: KingOpeningReach).
                case "phantom_king":
                {
                    const float Life = 0.95f, Reach4 = 64;
                    if (t < 0.05f) Put(o, FxShape.Glint, FxRamp.Holy, 37, 2, 0, 2);
                    if (t < 0.34f)
                    {
                        float u = U(t, 0, 0.34f);
                        int thick = Math.Max(3, SkillFxArt.Even(24 * (1 - u * u)));
                        for (int k = 0; k < 4; k++) Put(o, FxShape.Beam, Veil, Math.Max(3, thick - 3 * k), (int)(t * 16) & 3, 0, 8 + 32 * k, 1 - u * u, 90);
                    }
                    FxLayers.Ball(o, Veil, t, 0, 17, seed & 3, 0, -4);
                    FxLayers.Shock(o, Veil, t, 0, Reach4, 0, -8, 0.36f, true);
                    Ring(o, FxRamp.Gold, t, 0.04f, Reach4, 2, 0.12f, 0.4f, 0, -8, true);
                    FxLayers.Splits(o, Veil, 8, t, 0.02f, 0.85f, 56, seed, 0, -8);
                    FxLayers.Rubble(o, FxRamp.Shade, 6, t, 0.02f, 50, seed, 0, -8);
                    Fly(o, FxShape.Shard, Veil, 9, 1, 12, t, 0.02f, 0.42f, 12, 62, seed, 6, 0, 0, 0, true);
                    Float(o, FxShape.Dot, Veil, 2, 1, 8, t, 0.35f, Life, 40, 30, seed + 1);
                    FxLayers.Light(o, Veil, 90, 1 - U(t, 0.1f, 0.7f));
                    return Life;
                }
            }
            return -1;
        }

        // ---- What stays on the caster while a promise holds ----

        static float SummonerLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                // The threads of the pact, slack and swaying, a gold bead going out along each now and then; and one small
                // wisp keeping by the caster so that it shows with nobody near.
                case "spirit_pact":
                {
                    int count = c.Points != null ? c.Points.Length / 2 : 0;
                    for (int i = 0; i < count; i++)
                    {
                        float x = c.Points[2 * i], y = c.Points[2 * i + 1] + 8, dx = x, dy = y - 10, length = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (length > 6)
                            Put(o, FxShape.Tether, FxRamp.Spirit, SkillFxArt.Step4(length), (int)(t * 6) & 3, x / 2, (10 + y) / 2, 0.55f + 0.15f * (float)Math.Sin(t * 3 + i), (float)Math.Atan2(dy, dx) * Deg);
                        float u = Frac(t * 0.6f + i * 0.31f);
                        Put(o, FxShape.Lump, FxRamp.Gold, 3, 4, x * u, 10 + dy * u, (float)Math.Sin(u * Math.PI));
                    }
                    float a = t * 150;
                    Put(o, FxShape.Wisp, FxRamp.Spirit, 5, (int)(t * 12) & 3, Cos(a) * 14, 5 + Sin(a) * 6, 0.85f, (float)Math.Atan2(Cos(a) * 6, -Sin(a) * 14) * Deg);
                    Put(o, FxShape.Dot, FxRamp.Gold, 2, 1, Cos(a + 180) * 14, 5 + Sin(a + 180) * 6, 0.8f);
                    return 0;
                }

                // Unleashed: two brands chase each other low round the heels, and sparks go up off the shoulders.
                case "wild":
                {
                    for (int k = 0; k < 2; k++)
                    {
                        float a = -t * 260 + k * 180;
                        Put(o, FxShape.Wisp, FxRamp.Fire, 5, (int)(t * 14 + k) & 3, Cos(a) * 15, 2 + Sin(a) * 7, 0.9f, (float)Math.Atan2(-Cos(a) * 7, Sin(a) * 15) * Deg);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float u = Frac(t * 1.1f + k / 3f);
                        int beat = (int)Math.Floor(t * 1.1f + k / 3f);
                        Put(o, FxShape.Dot, FxRamp.Fire, 2, u < 0.4f ? 0 : 1, (Rnd(c.Seed, beat * 3 + k, 1) - 0.5f) * 18, 8 + 18 * u, 1 - u);
                    }
                    return 0;
                }
            }
            return -1;
        }
    }
}
