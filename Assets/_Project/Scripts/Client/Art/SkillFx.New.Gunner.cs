using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The gunner's effects (Docs/PlayerMotion.md 4, Docs/EffectReview/gunner.md): powder and iron, and small. What is seen
    // is what happens: a short flash at the muzzle, the round itself flying where the host says it is, a chip where it
    // ends, brass on the floor and a little smoke going up. Nothing rings the body and nothing lies over the way of the
    // shot, so the reach, those struck and the gunner's own things stay in sight on a telephone as well. The white is the
    // round's alone. The times are the motions' (HeroArt.Skills.Gunner.cs); the two great ones are in
    // SkillFx.New.Gunner.Grand.cs, each round's flash at the muzzle in SkillFx.Marks.Hunt.cs.
    static partial class SkillFx
    {
        static partial void GunnerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast:
                    life = GunnerCast(skill, c, t, o);
                    if (skill == "powder_keg" || skill == "rapid_stance") Heels(o, GunnerDust, c, t);
                    break;
                case FxProgram.Hit: life = GunnerHit(skill, c, t, o); break;
                case FxProgram.Later: life = GunnerLater(skill, c, t, o); break;
                case FxProgram.Shot: life = GunnerShot(skill, c, t, o); break;
                case FxProgram.Loop: life = GunnerLoop(skill, c, t, o); break;
            }
        }

        // ---- small things ----

        // One empty flung out of the breech: end over end, a bounce, a second, and it lies there cooling until it goes.
        static void GunnerBrass(List<FxStamp> o, float t, float from, float until, float x, float y, float toX, float toY, int size, int seed)
        {
            float age = t - from;
            if (age < 0 || t >= until) return;
            const float first = 0.3f, second = 0.17f;
            float along = Out(U(age, 0, first + second)), up = age < first ? 15 * GunnerHump(age / first) + 6 * (1 - age / first) : age < first + second ? 5 * GunnerHump((age - first) / second) : 0;
            float spin = age < first + second ? age * (900 + 400 * Rnd(seed, 0, 730)) * (toX < x ? 1 : -1) : 40 * Rnd(seed, 1, 730) - 20;
            Put(o, FxShape.OfGunner, GunnerPowder, size, SkillFxArt.GunFrame(SkillFxArt.GunRound, age < 0.42f ? 1 : 3), x + (toX - x) * along, y + (toY - y) * along + up, U(until - t, 0, 0.14f), spin, age >= first + second);
            // The ring it makes when it lands.
            if (In(age, first, first + 0.1f)) Put(o, FxShape.Glint, GunnerPowder, 5, 1, toX * 0.8f + x * 0.2f, toY * 0.8f + y * 0.2f + 1, 0.9f);
        }

        // Grains of powder still burning, thrown down the way of the shot and falling out of it.
        static void GunnerGrains(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float face, float cone, float far, int seed)
        {
            FxLayers.Embers(o, GunnerPowder, count, t, from, far, seed, x, y, cone, face, life);
            Fly(o, FxShape.Dot, GunnerPowder, 1, 2, count / 2, t, from + 0.02f, life * 1.3f, far * 0.3f, far * 1.1f, seed + 3, 4, -7, x, y, false, cone * 1.2f, face);
        }

        // Sparks struck off steel: short bright strokes, away from it.
        static void GunnerSparks(List<FxStamp> o, int count, float t, float from, float x, float y, float toward, float cone, float far, int seed)
        {
            Fly(o, FxShape.Streak, GunnerPowder, 8, 2, count, t, from, 0.16f, 3, far, seed, cx: x, cy: y, aimed: true, cone: cone, toward: toward);
            Fly(o, FxShape.Dot, Gold, 1, 2, count, t, from, 0.36f, 3, far * 0.9f, seed + 5, 7, -10, x, y, false, cone * 1.3f, toward);
        }

        // The round in the air: white at its nose, with a short tail of heat that never reaches back past the muzzle.
        static void GunnerRound(List<FxStamp> o, in FxContext c, float t, int tail, int nose = 3)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            float flown = c.Span > 0 && c.Length > 0 ? t * c.Length / c.Span : tail;
            int long_ = (int)Math.Min(tail, Math.Max(4, flown));
            Put(o, FxShape.Streak, GunnerPowder, long_, 1, -dx * long_ / 2, -dy * long_ / 2, 0.55f, face);
            Put(o, FxShape.Streak, GunnerPowder, Math.Max(4, long_ / 2), 3, -dx * long_ / 4, -dy * long_ / 4, 0.95f, face);
            Put(o, FxShape.Dot, GunnerPowder, nose, 3, 0, 0);
        }

        // Where a plain round stops: a chip or two back the way it came, and gone.
        static void GunnerChip(List<FxStamp> o, in FxContext c, float t, int count, float far)
        {
            float face = c.Dir * Deg;
            // It ran out in the air: a speck of spent light and no more.
            if (c.Mark <= 0)
            {
                if (t < 0.08f) Put(o, FxShape.Dot, GunnerPowder, 1, 2, 0, 0, 0.6f * (1 - t / 0.08f));
                return;
            }
            if (t < 0.06f) Put(o, FxShape.Glint, GunnerPowder, (t < 0.03f ? 9 : 5) + (far > 15 ? 6 : 0), 2, 0, 0);
            if (far > 15)
            {
                // The heavy rounds: fire on the floor under the one it struck, and sparks carried on past.
                Warmth(o, GunnerPowder, t, 0, 0.34f, far * 5, 0, -Body, 0.8f);
                Burning(o, GunnerPowder, count + 4, t, 0, far * 2.2f, c.Seed + 9, 0, 0, 80, face);
            }
            Fly(o, FxShape.Dot, GunnerPowder, 1, 2, count, t, 0, 0.22f, 2, far, c.Seed, 4, -6, 0, 0, false, 110, face + 180);
            Fly(o, FxShape.Dot, GunnerDust, 2, 1, count / 2 + 1, t, 0.02f, 0.28f, 1, far * 0.7f, c.Seed + 4, 3, -6, 0, 0, false, 140, face + 180);
        }

        // ---- the moment a skill is used ----

        static float GunnerCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 13, hy = Body + dy * 13;
            int seed = c.Seed;
            // The side the brass goes out: over the right shoulder, away from where the shot went.
            float side = dx >= 0 ? -1 : 1;
            switch (skill)
            {
                case "quick_shot":
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float at = 0.1f * k;
                        // A big fire low on the floor each time, and the small one at the mouth over it.
                        Warmth(o, GunnerPowder, t, at, 0.26f, 120 + 16 * k, dx * 26, dy * 26, 0.8f);
                        GunnerTongue(o, t, at, 0.1f, 56, hx, hy, face, k);
                        GunnerTongue(o, t, at, 0.07f, 32, hx, hy, face, k, 1, false);
                        Burning(o, GunnerPowder, 6, t, at, 52, seed + 20 * k, hx, hy, 44, face);
                        // The air shoved out at both sides of the muzzle.
                        if (In(t, at, at + 0.06f))
                            for (int s = -1; s <= 1; s += 2)
                                Put(o, FxShape.Streak, GunnerPowder, 6, 2, hx + Cos(face + 90 * s) * (5 + 50 * (t - at)), hy + Sin(face + 90 * s) * (5 + 50 * (t - at)), 0.8f, face + 90 * s);
                        GunnerBrass(o, t, at + 0.03f, 0.85f, dx * 2, Body + 3, side * (12 + 7 * k) + 3 * dy, -3 - 3 * (k % 2) - dy * 4, 20, seed + k);
                        GunnerGrains(o, 2, t, at, 0.2f, hx, hy, face, 26, 26, seed + 10 * k);
                    }
                    Ring(o, GunnerPowder, t, 0, 8, 1, 0.05f, 0.12f, hx, hy);
                    // Smoke only when the last has gone, and up off the line.
                    GunnerBanks(o, 2, t, 0.24f, 0.55f, dx * 15, Body + 7 + dy * 15, 3, 2, 24, seed, 18, 0.6f, false, false);
                    return 0.85f;
                }
                case "recoil_leap":
                {
                    float gone = (float)Math.Sqrt(c.AwayX * c.AwayX + c.AwayY * c.AwayY), back = gone > 2 ? (float)Math.Atan2(-c.AwayY, -c.AwayX) * Deg : face;
                    // One tongue, from just ahead of the muzzle, so the arms and the gun are not in it.
                    Warmth(o, GunnerPowder, t, 0, 0.45f, 184, dx * 34, dy * 34, 0.95f);
                    for (int s = -1; s <= 1; s += 2) GunnerTongue(o, t, 0, 0.13f, 48, dx * 15, Body + dy * 15, face + 30 * s, 4 + s, 0.9f);
                    GunnerTongue(o, t, 0, 0.17f, 104, dx * 17, Body + dy * 17, face, 1);
                    GunnerTongue(o, t, 0, 0.09f, 48, dx * 17, Body + dy * 17, face, 1, 1, false);
                    Burning(o, GunnerPowder, 14, t, 0.01f, 84, seed + 8, hx, hy, 60, face);
                    GunnerGrains(o, 5, t, 0.01f, 0.26f, hx, hy, face, 40, 62, seed);
                    GunnerBanks(o, 2, t, 0.1f, 0.7f, dx * 30, Body + 6 + dy * 24, 9, 4, 32, seed, 16, 0.6f, false, false);
                    GunnerBrass(o, t, 0.06f, 1f, dx * 2, Body + 4, side * 12 - dx * 4, -4, 16, seed);
                    // Two short lines of earth running off the boots as they slide.
                    if (In(t, 0.04f, 0.36f) && gone > 3)
                    {
                        int long_ = (int)Math.Min(22, gone);
                        float u = U(t, 0.2f, 0.36f);
                        for (int s = -1; s <= 1; s += 2)
                            Put(o, FxShape.Streak, GunnerDust, long_, u < 0.5f ? 2 : 1, c.AwayX - Sin(back) * 4 * s + Cos(back) * (long_ / 2f + 2), c.AwayY + Cos(back) * 3 * s + Sin(back) * (long_ / 2f + 2) - 3, 0.9f * (1 - u), back, true);
                    }
                    // And the dust of stopping, low, behind the heels alone.
                    Fly(o, FxShape.Dot, GunnerDust, 2, 2, 9, t, 0.26f, 0.34f, 4, 17, seed + 5, 3, 0, c.AwayX, c.AwayY - 3, false, 140, back + 180);
                    Puffs(o, GunnerDust, 5, t, 0.26f, 0.7f, 3, 14, seed + 6, 8, 0.6f, c.AwayX - Cos(back) * 15, c.AwayY - 4 - Sin(back) * 12, 5);
                    FxLayers.Rubble(o, GunnerDust, 3, t, 0.26f, 22, seed + 7, c.AwayX - Cos(back) * 14, c.AwayY - 3);
                    return 1f;
                }
                case "buckshot":
                {
                    // Seven lines out of one point at once, and all of them stop at the true reach at once.
                    float R = Math.Max(16, c.Radius > 0 ? c.Radius : 56), sx = dx * 12, sy = Body + dy * 12;
                    const float there = 0.1f;
                    Warmth(o, GunnerPowder, t, 0, 0.42f, 3f * R, dx * R * 0.55f, dy * R * 0.55f, 0.85f);
                    // Three tongues out of the one mouth, the middle the longest.
                    for (int s = -1; s <= 1; s += 2) GunnerTongue(o, t, 0, 0.13f, 48, sx, sy, face + 24 * s, 4 + s, 0.9f);
                    GunnerTongue(o, t, 0, 0.15f, 88, sx, sy, face, 2);
                    GunnerTongue(o, t, 0, 0.08f, 40, sx, sy, face, 2, 1, false);
                    Burning(o, GunnerPowder, 14, t, 0.02f, R * 1.25f, seed, sx, sy, c.Mark > 0 ? c.Mark : 60, face);
                    GunnerBanks(o, 4, t, 0.06f, 0.56f, sx + dx * 8, sy + 8, 10, 4, 36, seed, 26, 0.6f, true);
                    if (t < 0.24f)
                    {
                        float cone = c.Mark > 0 ? c.Mark / 2 : 30;
                        for (int k = -3; k <= 3; k++)
                        {
                            float a = face + cone * k / 3, ex = Cos(a) * R, ey = Body - 4 + Sin(a) * R, way = (float)Math.Atan2(ey - sy, ex - sx), long_ = (float)Math.Sqrt((ex - sx) * (ex - sx) + (ey - sy) * (ey - sy));
                            bool edge = k == -3 || k == 3;
                            float at = long_ * U(t, 0, there), cx = (float)Math.Cos(way), cy = (float)Math.Sin(way);
                            if (at < 3) continue;
                            // The two outside lines show the width from the first; those within differ in tail and light.
                            int tail = (int)Math.Min(at, edge ? long_ : 9 + 6 * Rnd(seed, k + 3, 738));
                            float pale = t < there ? 1 : 1 - U(t, there, edge ? 0.22f : 0.15f);
                            if (pale <= 0) continue;
                            for (int done = 0; done < tail; done += 20)
                            {
                                int piece = Math.Min(20, tail - done);
                                float mid = at - done - piece / 2f;
                                Put(o, FxShape.Streak, GunnerPowder, Math.Max(3, piece), edge ? (done == 0 ? 3 : 2) : k % 2 == 0 ? 2 : 1, sx + cx * mid, sy + cy * mid, pale * (edge ? 1 : 0.85f), way * Deg);
                            }
                            Put(o, FxShape.Dot, GunnerPowder, edge ? 3 : 2, 3, sx + cx * at, sy + cy * at, pale);
                            if (t >= there) Put(o, FxShape.Glint, GunnerPowder, edge ? 7 : 5, 1, ex, ey, pale);
                        }
                    }
                    // What it pushes: a few sparks on, past where it stopped.
                    Fly(o, FxShape.Dot, GunnerPowder, 1, 2, 8, t, there, 0.22f, R * 0.85f, R + 9, seed + 3, 3, -4, 0, Body - 4, false, 56, face);
                    Puffs(o, GunnerSmoke, 2, t, 0.1f, 0.6f, 1, 4, seed + 2, 6, 0.55f, hx, hy + 4, 14);
                    // The big empty, out when the gun comes down.
                    GunnerBrass(o, t, 0.28f, 0.95f, dx * 2, Body + 3, side * 16, -4, 20, seed);
                    return 0.95f;
                }
                case "instant_reload":
                {
                    // The drum at the hand, on the side the brass goes: six in, each bright only as it seats; shut with one
                    // turn; then it goes dark with the gun's own colour. The six over the head are the count (MarkHot).
                    const float shut = 0.27f;
                    float x = c.AwayX + side * 17, y = c.AwayY + Body - 4, pale = 1 - U(t, 0.44f, 0.6f);
                    int fill = 0;
                    for (int i = 0; i < 6; i++) if (t >= 0.04f + 0.02f * i) fill++;
                    float knock = t < shut ? 0 : 2 * (float)(Math.Exp(-(t - shut) * 20) * Math.Cos((t - shut) * 60));
                    GunnerPiece(o, SkillFxArt.GunDrum, t < shut ? 0 : 1, 24, x - side * knock, y, 0, U(t, 0, 0.03f) * pale, 0, fill, t < shut + 0.06f ? GunnerFar : t < 0.44f ? GunnerDeep : GunnerShade, false);
                    for (int i = 0; i < 6; i++)
                    {
                        float home = 0.04f + 0.02f * i, a = 90 - 60 * i, u = U(t, home - 0.05f, home);
                        if (In(t, home - 0.05f, home)) Put(o, FxShape.OfGunner, GunnerPowder, 10, SkillFxArt.GunFrame(SkillFxArt.GunRound, 0), x + Cos(a) * (15 - 9 * u * u), y + Sin(a) * (15 - 9 * u * u), 1, a + 180);
                        if (In(t, home, home + 0.06f)) Put(o, FxShape.Glint, GunnerPowder, 5, 2, x + Cos(a) * 6, y + Sin(a) * 6);
                    }
                    // The last of the light is the count's: it runs once along the six as the drum locks.
                    if (In(t, shut, shut + 0.12f)) Put(o, FxShape.Glint, GunnerPowder, 7, 2, c.AwayX - 12 + 24 * U(t, shut, shut + 0.12f), c.AwayY + HeroArt.Tall + 4, 0.9f);
                    // Six seat with a spark each; the lock throws its own fire off to the drum's side and lights the floor there.
                    for (int i = 0; i < 6; i += 2) GunnerSparks(o, 2, t, 0.04f + 0.02f * i, x, y, side > 0 ? 30 : 150, 120, 22, seed + i);
                    Warmth(o, GunnerPowder, t, 0.04f, 0.24f, 80, x, c.AwayY, 0.5f);
                    Warmth(o, GunnerPowder, t, shut, 0.42f, 136, x + side * 6, c.AwayY, 0.9f);
                    if (In(t, shut, shut + 0.06f)) Put(o, FxShape.Glint, GunnerPowder, 13, 2, x + side * 9, y, 1);
                    Burning(o, GunnerPowder, 12, t, shut, 44, seed + 30, x + side * 6, y, 130, side > 0 ? 30 : 150);
                    for (int i = 0; i < 4; i++) GunnerBrass(o, t, 0.02f + 0.02f * i, 0.75f, c.AwayX + side * 3, c.AwayY + Body - 3, c.AwayX + side * (8 + 6 * i), c.AwayY - 2 - 3 * (i % 3), 12, seed + i);
                    return 0.8f;
                }
                case "cover":
                {
                    // Where the wall will stand, from its two ends in (the bags themselves are the world's: WorldView).
                    float wx = dx * 21, wy = dy * 21;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float ex = wx - dy * 19 * s, ey = wy + dx * 19 * s;
                        if (t < 0.16f) Put(o, FxShape.Shard, GunnerPowder, 8, 0, ex, ey + 2, 1 - U(t, 0.1f, 0.16f), 90);
                        for (int i = 1; i <= 4; i++)
                        {
                            float at = 0.02f + 0.012f * i, v = 1 - i / 4.5f;
                            if (In(t, at, 0.18f)) Put(o, FxShape.Dot, GunnerPowder, 2, 2, wx - dy * 19 * s * v, wy + dx * 19 * s * v, 0.9f, 0, true);
                        }
                        // The lowest row down: its dust goes off past both ends, not over the wall.
                        Puffs(o, GunnerDust, 3, t, 0.08f, 0.46f, 2, 10, seed + s, 7, 0.6f, ex, ey - 1, 3);
                    }
                    // The weight of it: earth rolled out past both ends, stones with it, and the floor lit along its foot.
                    Warmth(o, GunnerDust, t, 0.06f, 0.4f, 136, wx, wy, 0.8f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float ex = wx - dy * 22 * s, ey = wy + dx * 22 * s, off = (float)Math.Atan2(dx * s, -dy * s) * Deg;
                        for (int i = 0; i < 3; i++) Puffs(o, GunnerDust, 2, t, 0.08f + 0.04f * i, 0.54f + 0.04f * i, 1, 6, seed + 5 * i + s, 9 - i, 0.6f, ex + Cos(off) * 8 * i, ey - 1 + Sin(off) * 7 * i, 5);
                        FxLayers.Rubble(o, GunnerDust, 4, t, 0.08f, 24, seed + 11 + s, ex, ey);
                    }
                    // The top row still: grit off it, and the gun laid over it.
                    Fly(o, FxShape.Chunk, GunnerDust, 2, 4, 6, t, 0.3f, 0.3f, 4, 20, seed, 4, 0, wx, wy + 6, false, 360);
                    // The gun home on it: a few sparks off the barrel and its light on the sacks.
                    Warmth(o, GunnerPowder, t, 0.42f, 0.22f, 96, wx, wy, 0.6f);
                    GunnerSparks(o, 5, t, 0.42f, dx * 17, Body + 4 + dy * 17, 90, 150, 24, seed + 14);
                    if (In(t, 0.42f, 0.62f)) Put(o, FxShape.Glint, GunnerPowder, t < 0.5f ? 11 : 7, 1, dx * 17, Body + 4 + dy * 17, 1 - U(t, 0.5f, 0.62f));
                    return 0.64f;
                }
                case "snipe":
                {
                    // One round laid in behind the breech and driven home. The line it will take is the aim's (MarkAim).
                    const float home = 0.26f;
                    float stay = GunnerStood(c);
                    if (stay <= 0.03f) return home + 0.1f;
                    if (t < home + 0.08f)
                    {
                        float at = -36 + 26 * Out(U(t, 0, home));
                        GunnerPiece(o, SkillFxArt.GunRound, 0, 32, dx * at, Body + 1 + dy * at, face, U(t, 0, 0.05f) * (1 - U(t, home, home + 0.08f)) * stay, 0, 0, GunnerFar, false);
                    }
                    if (In(t, home, home + 0.1f)) Put(o, FxShape.Glint, GunnerPowder, 7, 2, -dx * 3, Body + 2 - dy * 3, stay * (1 - U(t, home, home + 0.1f)));
                    return home + 0.1f;
                }
                case "flash_round":
                    Warmth(o, GunnerPowder, t, 0, 0.34f, 128, dx * 24, dy * 24, 0.85f);
                    GunnerTongue(o, t, 0, 0.13f, 56, hx, hy + 1, face, 5);
                    GunnerTongue(o, t, 0, 0.1f, 28, hx, hy + 1, face, 5, 1, false);
                    Burning(o, GunnerPowder, 8, t, 0, 46, seed + 4, hx, hy, 60, face);
                    GunnerBanks(o, 2, t, 0.05f, 0.6f, hx, hy + 6, 4, 3, 24, seed, 16, 0.6f, false, false);
                    GunnerBrass(o, t, 0.06f, 0.95f, 0, Body + 2, side * 15, -4, 16, seed);
                    return 0.95f;
                case "powder_keg":
                    // The keg itself comes down where the host stands it, which may be tiles away (MarkKeg); here only the
                    // dust off the boot that stepped after the swing.
                    Puffs(o, GunnerDust, 5, t, 0.06f, 0.42f, 3, 15, seed, 7, 0.55f, dx * 6, dy * 6 - 3, 3);
                    // Its fuse spits as it leaves the hand.
                    Warmth(o, GunnerPowder, t, 0, 0.3f, 88, dx * 12, dy * 12, 0.7f);
                    Burning(o, GunnerPowder, 8, t, 0, 34, seed + 2, hx, hy, 90, face);
                    return 0.42f;
                case "rapid_stance":
                {
                    // The feet go down one and the other; the carriage itself is what stays on (the loop below).
                    float x = c.AwayX, y = c.AwayY;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float at = s < 0 ? 0.05f : 0.27f;
                        // Each spade bites: sparks off the iron, earth rolled away from it, and the floor lit under that leg.
                        Warmth(o, GunnerPowder, t, at, 0.36f, 136, x + 22 * s, y - 4, 1);
                        GunnerSparks(o, 5, t, at, x + 22 * s, y - 3, s > 0 ? 30 : 150, 90, 32, seed + 9 + s);
                        FxLayers.Rubble(o, GunnerDust, 3, t, at, 20, seed + 12 + s, x + 22 * s, y - 5);
                        Puffs(o, GunnerDust, 5, t, at, at + 0.46f, 3, 17, seed + s, 9, 0.6f, x + 24 * s, y - 5, 4);
                        Fly(o, FxShape.Chunk, GunnerDust, 2, 5, 4, t, at, 0.3f, 2, 12, seed + 3 + s, 5, 0, x + 22 * s, y - 5, false, 150, s > 0 ? 0 : 180);
                    }
                    // The belt's first round home.
                    Warmth(o, GunnerPowder, t, 0.56f, 0.19f, 152, x + dx * 14, y + dy * 14, 1);
                    GunnerSparks(o, 5, t, 0.58f, x + dx * 4, y + Body + 2, dx >= 0 ? 150 : 30, 90, 26, seed + 16);
                    if (In(t, 0.58f, 0.7f)) Put(o, FxShape.Glint, GunnerPowder, t < 0.64f ? 11 : 7, 2, x + dx * 4, y + Body + 2, 1 - U(t, 0.64f, 0.7f));
                    return 0.75f;
                }
                case "ricochet":
                    Warmth(o, GunnerPowder, t, 0, 0.32f, 136, dx * 28, dy * 28, 0.85f);
                    GunnerTongue(o, t, 0, 0.12f, 64, hx, hy, face, 6);
                    GunnerTongue(o, t, 0, 0.08f, 32, hx, hy, face, 6, 1, false);
                    Burning(o, GunnerPowder, 8, t, 0, 54, seed + 4, hx, hy, 46, face);
                    GunnerBrass(o, t, 0.05f, 0.9f, 0, Body + 3, side * 14, -4, 16, seed);
                    return 0.9f;
                case "barrage":
                    GunnerBattery(c, t, o);
                    return GunnerStays;
                case "decisive_shot":
                    GunnerGreatAim(c, t, o);
                    return GunnerDraws + 0.04f;
            }
            return -1;
        }

        // ---- where a round ends ----

        static float GunnerHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(8, c.Radius), face = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                case "quick_shot": GunnerChip(o, c, t, 4, 11); return 0.35f;
                case "recoil_leap":
                case "snipe": GunnerChip(o, c, t, 6, 16); return 0.35f;
                case "barrage": GunnerChip(o, c, t, 5, 14); return 0.35f;
                case "decisive_shot": GunnerChip(o, c, t, 9, 24); return 0.4f;
                case "flash_round":
                {
                    // White, once; and how far it truly went. Who is left standing dazed is shown on them (MarkDazed).
                    if (t < 0.09f) GunnerPiece(o, SkillFxArt.GunFlash, t < 0.05f ? 0 : 1, 72, 0, 6, 0, 1, 0, 0, 0, false);
                    // The glare goes over the floor well past it, in rays, and white sparks rain off it; it stays under everyone.
                    Warmth(o, FxRamp.Steel, t, 0, 0.5f, R * 4.4f, 0, 0, 1);
                    if (t < 0.14f) Put(o, FxShape.Rays, GunnerPowder, SkillFxArt.Wide(R * 3), seed & 3, 0, 2, 0.95f * (1 - U(t, 0.05f, 0.14f)), 0, true);
                    Burning(o, FxRamp.Steel, 16, t, 0.01f, R * 1.7f, seed + 3, 0, 6);
                    FxLayers.Light(o, GunnerPowder, R * 2.2f, 1 - U(t, 0.02f, 0.22f), 0, 6, 3);
                    Reach(o, GunnerPowder, t, 0, R, 3, 0.3f, true);
                    Puffs(o, GunnerSmoke, 6, t, 0.1f, 0.62f, R * 0.35f, R * 0.85f, seed, 7, 0.4f, 0, 2, 9);
                    return 0.65f;
                }
                case "powder_keg":
                {
                    // It swells, its staves spring and it opens; the middle clears first and the rim of the blast, at its true
                    // reach, last. Past the rim only a splinter here and there.
                    float k = R / 40;
                    const float open = 0.16f;
                    if (t < 0.03f) GunnerPiece(o, SkillFxArt.GunKeg, 1, 48 * k, 0, 6, 0, 1, 0, 0, 0, false);
                    else if (t < open) GunnerPiece(o, SkillFxArt.GunKeg, 2, (64 + 20 * Out(U(t, 0.03f, open))) * k, 0, 4, 0, 1 - 0.5f * U(t, 0.1f, open), 0, 0, 0, false);
                    // The floor is lit far past the rim, great fire opens under everyone, and two smaller ones go off at its sides.
                    Warmth(o, GunnerPowder, t, 0, 0.65f, R * 4.6f, 0, 0, 1);
                    FxLayers.Ball(o, GunnerPowder, t, 0.02f, R * 0.7f, seed, 0, 2, true);
                    for (int i = 0; i < 2; i++)
                    {
                        float a = 30 + 180 * i + 50 * Rnd(seed, i, 742);
                        FxLayers.Ball(o, GunnerPowder, t, 0.05f + 0.03f * i, R * 0.34f, seed + i + 1, Cos(a) * R * 0.6f, 2 + Sin(a) * R * 0.5f, true);
                    }
                    Burning(o, GunnerPowder, 16, t, 0.03f, R * 1.6f, seed + 8, 0, 4);
                    FxLayers.Plumes(o, 5, t, 0.24f, R * 0.9f, seed + 7, 0, 10, ground: true);
                    FxLayers.Light(o, GunnerPowder, R * 1.8f, 1 - U(t, 0.04f, 0.3f), 0, 4, 3);
                    if (t < 0.12f) Put(o, FxShape.Rays, GunnerPowder, SkillFxArt.Wide(R * 3), seed & 3, 0, 2, 0.9f * (1 - U(t, 0.05f, 0.12f)), 0, true);
                    Reach(o, GunnerPowder, t, 0.02f, R, 3, 0.46f, true);
                    // The fire runs out to the rim and burns there in separate tongues.
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 36 + 20 * Rnd(seed, i, 740), run = Out(U(t, 0.03f, 0.18f)), until = 0.3f + 0.16f * Rnd(seed, i, 741), far = R * (0.35f + 0.55f * run);
                        if (!In(t, 0.03f, until)) continue;
                        float w = U(t, 0.16f, until);
                        Put(o, FxShape.Blob, GunnerPowder, 9 - (int)(5 * w), w < 0.4f ? 2 : 1, Cos(a) * far, Sin(a) * far, 1 - w * w);
                    }
                    // Iron hoops go up and come down; the staves are lighter and down sooner.
                    for (int i = 0; i < 2; i++)
                    {
                        float u = U(t, 0.06f, 0.62f + 0.1f * i), s = i == 0 ? -1 : 1;
                        if (u > 0 && u < 1) Put(o, FxShape.Edge, FxRamp.Steel, 12, 2, s * R * 0.55f * u, 4 + 30 * GunnerHump(u), 1 - U(u, 0.85f, 1), s * 300 * u);
                    }
                    Fly(o, FxShape.Shard, FxRamp.Hide, 6, 0, 8, t, 0.05f, 0.34f, 6, R * 1.15f, seed + 2, 10, -6, 0, 2, true);
                    Fly(o, FxShape.Ember, GunnerPowder, 3, 0, 7, t, 0.1f, 0.5f, R * 0.5f, R * 1.1f, seed + 4, 9, 0, 0, 2);
                    Puffs(o, GunnerSmoke, 5, t, 0.2f, 0.9f, R * 0.2f, R * 0.6f, seed + 6, 9, 0.42f, 0, 6, 18);
                    FxLayers.Scorch(o, t, 0.05f, 1f, R * 0.5f, seed, 0, 0);
                    Quake(o, t, 0.02f, 0.25f, 0.12f);
                    return 1.05f;
                }
                case "ricochet":
                {
                    // Only what it struck: the line it came by cooling behind it, and a small cracked hole.
                    float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
                    if (t < 0.2f)
                    {
                        float pale = 1 - U(t, 0.04f, 0.2f);
                        for (int i = 0; i < 2; i++) Put(o, FxShape.Streak, Gold, 20, i == 0 && t < 0.08f ? 2 : 1, -dx * (12 + 20 * i), -dy * (12 + 20 * i), pale * (0.7f - 0.3f * i), face);
                    }
                    if (t < 0.07f) Put(o, FxShape.Glint, GunnerPowder, 9, 2, 0, 0);
                    // Each wall or body it rings off throws a sheaf of brass fire, and lights the floor at its foot.
                    Warmth(o, Gold, t, 0, 0.36f, 112, 0, -6, 0.9f);
                    GunnerSparks(o, 7, t, 0, 0, 0, face + 180, 120, 34, seed);
                    Burning(o, Gold, 8, t, 0, 42, seed + 6, 0, 0, 150, face + 180);
                    if (In(t, 0.04f, 0.4f)) Put(o, FxShape.Crack, FxRamp.Steel, 9, seed & 3, 0, 0, 0.8f * (1 - U(t, 0.2f, 0.4f)));
                    return 0.45f;
                }
            }
            return -1;
        }

        // ---- when the aim is over ----

        static float GunnerLater(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "snipe":
                {
                    float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 15, hy = Body + dy * 15, far = Math.Max(48, c.Length);
                    // One thin white line along the whole of it, once; a ring at the muzzle alone.
                    Warmth(o, GunnerPowder, t, 0, 0.45f, 144, hx + dx * 16, hy - Body + dy * 16, 0.9f);
                    Wake(o, GunnerPowder, t, 1600, far, 80, dx * 15, dy * 15, dx, dy, 0.4f, 0.6f);
                    Slash(o, GunnerPowder, t, 0, 0.16f, far, t < 0.05f ? 2 : 1, hx + dx * far / 2, hy + dy * far / 2, face, 0.95f);
                    // Out of the mouth, and out of its two side vents.
                    for (int s = -1; s <= 1; s += 2) GunnerTongue(o, t, 0, 0.12f, 32, hx, hy, face + 68 * s, 4 + s, 0.9f);
                    GunnerTongue(o, t, 0, 0.15f, 80, hx, hy, face, 2);
                    GunnerTongue(o, t, 0, 0.09f, 40, hx, hy, face, 2, 1, false);
                    Burning(o, GunnerPowder, 10, t, 0, 64, c.Seed, hx, hy, 50, face);
                    // Heat in short pieces either side of the line, going out from the near end.
                    for (int i = 0; i < 18; i++)
                    {
                        float d = 12 + (far - 16) * (i + Rnd(c.Seed, i, 745)) / 18, until = 0.16f + 0.34f * Rnd(c.Seed, i, 746), u = t / until;
                        if (u >= 1) continue;
                        float off = (i % 2 == 0 ? 1 : -1) * (3 + 5 * u);
                        Put(o, FxShape.Streak, GunnerPowder, 5 + (int)(7 * Rnd(c.Seed, i, 747)), u < 0.4f ? 2 : 1, hx + dx * d - dy * off, hy + dy * d + dx * off, 1 - u * u, face);
                    }
                    Puffs(o, GunnerDust, 5, t, 0.02f, 0.5f, 4, 24, c.Seed, 8, 0.6f, -dx * 6, -dy * 5 - 2, 4);
                    Ring(o, GunnerPowder, t, 0, 8, 1, 0.05f, 0.16f, hx, hy);
                    GunnerGrains(o, 4, t, 0, 0.24f, hx, hy, face, 30, 34, c.Seed);
                    // The smoke goes up and down off the line, which stays clear at the height of the barrel.
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.1f + 0.03f * i, d = 8 + (Math.Min(far, 120) - 8) * (i + 0.3f) / 6, u = U(t, at, at + 0.6f);
                        if (u <= 0 || u >= 1) continue;
                        float off = (i % 2 == 0 ? 1 : -1) * (6 + 9 * Out(u));
                        Put(o, FxShape.Smoke, GunnerSmoke, 8, (int)(u * 3.9f), hx + dx * d - dy * off, hy + dy * d + dx * off + 3 * u, 0.5f * (1 - u));
                    }
                    GunnerBrass(o, t, 0.16f, 1f, -dx * 2, Body + 3, -dx * 12 + (Math.Abs(dx) < 0.3f ? 12 : 0), -4 - dy * 6, 24, c.Seed);
                    Quake(o, t, 0, 0.16f);
                    return 1f;
                }
                case "decisive_shot":
                    GunnerGreatShot(c, t, o);
                    return 1.95f;
            }
            return -1;
        }

        // ---- a round in the air: one for each the host has flying ----

        static float GunnerShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "quick_shot":
                case "recoil_leap": GunnerRound(o, c, t, 14); return 1;
                case "barrage": GunnerRound(o, c, t, 18); return 1;
                case "snipe": GunnerRound(o, c, t, 22, 4); return 1;
                case "decisive_shot":
                {
                    // The one place where its true width is lit: three quarters of a tile to each side of the slug itself.
                    float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
                    GunnerRound(o, c, t, 30, 5);
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 1; i <= 3; i++)
                            Put(o, FxShape.Streak, GunnerPowder, 6, i == 3 ? 3 : 2, -dx * (16 - 5 * i) - dy * 4 * i * s, -dy * (16 - 5 * i) + dx * 4 * i * s, 0.95f, face + 35 * s + 180);
                    FxLayers.Light(o, GunnerPowder, 40, 0.8f, 0, 0, 3);
                    return 1;
                }
                case "ricochet":
                {
                    // Each bounce is a new round: where it leaves from it throws a few sparks back, and only the stretch it is on
                    // now shows, thin and brass.
                    float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, speed = c.Span > 0 ? c.Length / c.Span : 288, flown = t * speed;
                    for (float d = 12; d < Math.Min(flown, 72); d += 18) Put(o, FxShape.Streak, Gold, 16, 1, -dx * d, -dy * d, 0.55f * (1 - d / 90), face);
                    GunnerSparks(o, 4, t, 0, -dx * flown, -dy * flown, face + 180, 100, 14, c.Seed);
                    GunnerRound(o, c, t, 12);
                    return 1;
                }
                case "flash_round":
                {
                    // A canister lobbed: white, a short tail, its shadow under it.
                    float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, span = c.Span > 0 ? c.Span : 0.53f, high = 12 * GunnerHump(U(t, 0, span));
                    Put(o, FxShape.Shadow, GunnerSmoke, 8, 0, 0, -6, 0.6f, 0, true);
                    Put(o, FxShape.Streak, GunnerPowder, 12, 1, -dx * 9, high - dy * 9, 0.6f, face);
                    Put(o, FxShape.OfGunner, GunnerPowder, 16, SkillFxArt.GunFrame(SkillFxArt.GunRound, 0), 0, high, 1, face - t * 900 * (dx < 0 ? -1 : 1));
                    Put(o, FxShape.Dot, GunnerPowder, 3, 3, 0, high);
                    return 1;
                }
            }
            return -1;
        }

        // ---- while a stance is held ----

        // The carriage of 연사 자세, held open while it lasts. Span is how long it has been on, Mark 1 while the gun is being
        // fired: the belt moves only then, so a gunner at rest is at rest.
        static float GunnerLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "rapid_stance") return -1;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), age = c.Span > 0 ? c.Span : 9;
            bool fires = c.Mark > 0;
            GunnerCarriage(o, age, 0);
            GunnerFeed(o, dx, dy, fires ? t * 9 : 0, fires, U(age, 0.3f, 0.55f));
            if (fires)
            {
                // The fire of it flickers on the floor ahead.
                Lit(o, GunnerPowder, 112, dx * 24, dy * 24, 0.5f * (1 - Frac(t * 9)));
                float side = dx >= 0 ? -1 : 1, u = Frac(t * 3);
                int n = (int)(t * 3);
                Put(o, FxShape.OfGunner, GunnerPowder, 12, SkillFxArt.GunFrame(SkillFxArt.GunRound, 1), side * (4 + (9 + 6 * Rnd(c.Seed, n, 736)) * u), Body - 11 * u + 8 * GunnerHump(Math.Min(1, u * 1.3f)), U(1 - u, 0, 0.2f), side * 700 * u);
            }
            return 1;
        }

        // Its legs under the feet: they open as they come down from wide to their own size, and on leaving (shut, 0 to 1)
        // close the same way.
        static void GunnerCarriage(List<FxStamp> o, float age, float shut)
        {
            float u = Out(U(age, 0, 0.3f));
            int step = shut > 0 ? 3 - (int)(3.9f * shut) : age < 0.1f ? 1 : age < 0.2f ? 2 : 3;
            GunnerPiece(o, SkillFxArt.GunSpades, step, 96 - 32 * u - 16 * shut, 0, -1, 0, 0.9f * (1 - 0.8f * shut), 0, 0, shut > 0 ? GunnerShade : GunnerDeep);
        }

        // The belt: seven small rounds up from behind the back, over the shoulder and into the breech.
        static void GunnerFeed(List<FxStamp> o, float dx, float dy, float run, bool hot, float shown)
        {
            if (shown <= 0) return;
            float side = dx >= 0 ? 1 : -1, x0 = -side * 15, y0 = -1, x1 = -side * 9, y1 = Body + 11, x2 = dx * 4, y2 = Body + 1 + dy * 3;
            for (int i = 0; i < 7; i++)
            {
                float u = (i + Frac(run)) / 7, v = 1 - u;
                if (u > shown) continue;
                float x = v * v * x0 + 2 * v * u * x1 + u * u * x2, y = v * v * y0 + 2 * v * u * y1 + u * u * y2;
                float way = (float)Math.Atan2(2 * v * (y1 - y0) + 2 * u * (y2 - y1), 2 * v * (x1 - x0) + 2 * u * (x2 - x1)) * Deg;
                Put(o, FxShape.OfGunner, GunnerPowder, 12, SkillFxArt.GunFrame(SkillFxArt.GunRound, 0), x, y, U(u, 0, 0.1f) * (hot ? 1 : 0.85f), way + 90, true, hot && u > 0.8f ? 0 : GunnerFar);
            }
        }
    }
}
