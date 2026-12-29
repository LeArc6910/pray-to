using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The gunner's effects (Docs/PlayerMotion.md 4): powder and iron. A shot is a tongue of fire one way and a push the
    // other; what it leaves is brass on the floor and smoke that hangs. Orange for the powder, pale steel for the gun, and
    // everything heavy: it falls, it bounces and it stays where it fell. The great pieces are in SkillFx.New.Gunner.Grand.cs;
    // here are the empties, sparks, grit and smoke. The times are the motions' (HeroArt.Skills.Gunner.cs). The round at the
    // muzzle has its own small flash (SkillFx.Marks.Hunt.cs), so none is drawn here.
    static partial class SkillFx
    {
        static partial void GunnerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: GunnerGrand(skill, c, t, o); life = Math.Max(GunnerCast(skill, c, t, o), GunnerGrandLife(skill)); break;
                case FxProgram.Hit: GunnerGrandHit(skill, c, t, o); life = GunnerHit(skill, c, t, o); break;
                case FxProgram.Later: GunnerGrandLater(skill, c, t, o); life = GunnerLater(skill, c, t, o); break;
                case FxProgram.Shot: GunnerGrandShot(skill, c, t, o); life = GunnerShot(skill, c, t, o); break;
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
                    for (int k = 0; k < 3; k++)
                    {
                        GunnerBrass(o, t, 0.03f + 0.1f * k, 0.85f, dx * 2, Body + 3, side * (12 + 7 * k) + 3 * dy, -3 - 3 * (k % 2) - dy * 4, 20, seed + k);
                        GunnerGrains(o, 4, t, 0.1f * k, 0.3f, hx, hy, face, 34, 46 + 10 * k, seed + 10 * k);
                    }
                    return 0.85f;
                case "recoil_leap":
                    GunnerGrains(o, 9, t, 0.01f, 0.4f, hx, hy, face, 60, 88, seed);
                    GunnerBrass(o, t, 0.06f, 1f, dx * 2, Body + 4, side * 14 - dx * 6, -4, 16, seed);
                    // Grit off the heels all along the skid.
                    for (int k = 0; k < 4; k++)
                    {
                        float at = 0.12f + 0.05f * k, d = 14 + 13 * k;
                        Puffs(o, GunnerDust, 2, t, at, at + 0.3f, 1, 7, seed + k, 6, 0.6f, -dx * d, 1 - dy * d, 6);
                        Fly(o, FxShape.Chunk, GunnerDust, 3, 4 + (k & 3), 2, t, at, 0.3f, 2, 12, seed + 20 + k, 7, 0, -dx * d, -dy * d, false, 120, face + 180);
                    }
                    return 1f;
                case "buckshot":
                    GunnerGrains(o, 14, t, 0.01f, 0.32f, dx * 10, Body + dy * 10, face, 60, 58, seed);
                    // The big empty, out when the fore-end comes back.
                    GunnerBrass(o, t, 0.28f, 0.95f, dx * 2, Body + 3, side * 16, -4, 20, seed);
                    Puffs(o, GunnerSmoke, 3, t, 0.27f, 0.6f, 2, 8, seed + 2, 6, 0.6f, hx * 0.5f, hy, 10);
                    return 0.95f;
                case "instant_reload":
                {
                    float x = c.AwayX, y = c.AwayY;
                    // The old ones tipped out as the new go in.
                    for (int i = 0; i < 5; i++) GunnerBrass(o, t, 0.02f + 0.02f * i, 0.8f, x + side * 3, y + Body, x + side * (8 + 6 * i), y - 2 - 3 * (i % 3), 12, seed + i);
                    GunnerSparks(o, 9, t, 0.27f, x, y + Body + 6, 90, 360, 60, seed);
                    Float(o, FxShape.Ember, GunnerPowder, 3, 0, 6, t, 0.32f, 0.95f, 16, 26, seed + 4, x, y + Body);
                    return 1f;
                }
                case "cover":
                {
                    float wx = dx * 21, wy = dy * 21;
                    FxLayers.Rubble(o, GunnerDust, 7, t, 0.08f, 50, seed, wx, wy);
                    Puffs(o, GunnerDust, 6, t, 0.08f, 0.6f, 8, 34, seed, 8, 0.65f, wx, wy + 2, 5);
                    // The weapon laid over the top of it, and the light along its sight.
                    if (In(t, 0.42f, 0.62f)) Put(o, FxShape.Glint, GunnerPowder, t < 0.5f ? 13 : 9, 1, dx * 17, Body + 4 + dy * 17, 1 - U(t, 0.5f, 0.62f));
                    return 1.5f;
                }
                case "snipe":
                {
                    float stay = GunnerStood(c);
                    if (stay <= 0.03f) return 0.78f;
                    GunnerSparks(o, 6, t, 0.26f, 0, Body, face + 180, 100, 30, seed);
                    // The eye's own light coming to a point at the sight.
                    float u = U(t, 0.3f, GunnerSights);
                    if (u > 0) Put(o, FxShape.Glint, GunnerPowder, u < 0.5f ? 7 : u < 0.9f ? 9 : 13, u < 0.9f ? 1 : 2, dx * 12, Body + 2 + dy * 12, stay * u);
                    // Smoke of the match, straight up: nothing here stirs it.
                    for (int i = 0; i < 4; i++)
                    {
                        float v = Frac(t * 1.5f + i * 0.25f);
                        Put(o, FxShape.Smoke, GunnerSmoke, 6, (int)(v * 3.9f), dx * 6 + (float)Math.Sin(v * 6) * 1.5f, Body + 4 + dy * 6 + 24 * v, 0.55f * stay * (1 - v));
                    }
                    return 0.78f;
                }
                case "flash_round":
                    GunnerGrains(o, 7, t, 0.01f, 0.36f, hx, hy + 4, 90 - 40 * dx, 70, 44, seed);
                    GunnerBrass(o, t, 0.06f, 0.95f, 0, Body + 2, side * 15, -4, 16, seed);
                    Puffs(o, GunnerSmoke, 5, t, 0.02f, 0.6f, 3, 16, seed, 8, 0.65f, hx, hy + 5, 12);
                    return 0.95f;
                case "powder_keg":
                    // Powder spilt from the bung all the way, and it is alight.
                    for (int i = 0; i < 9; i++)
                    {
                        float at = 0.1f + 0.05f * i, d = 14 + 12 * i;
                        if (!In(t, at, at + 0.55f)) continue;
                        float v = (t - at) / 0.55f;
                        Put(o, FxShape.Ember, GunnerPowder, v < 0.4f ? 4 : 3, v < 0.5f ? 0 : 1, dx * d + 3 * (Rnd(seed, i, 731) - 0.5f), dy * d + 2 + 7 * v, 1 - v, 90);
                        if (i % 2 == 0) Put(o, FxShape.Smoke, GunnerSmoke, 8, (int)(v * 3.9f), dx * d, dy * d + 5 + 14 * v, 0.6f * (1 - v));
                    }
                    FxLayers.Rubble(o, GunnerDust, 4, t, 0.3f, 26, seed, dx * 72, dy * 72);
                    return 1.2f;
                case "rapid_stance":
                {
                    float x = c.AwayX, y = c.AwayY;
                    FxLayers.Rubble(o, GunnerDust, 8, t, 0.27f, 56, seed, x, y);
                    GunnerSparks(o, 10, t, 0.58f, x, y + Body + 22, 90, 360, 72, seed);
                    // Links and empties raining out of the belt.
                    for (int i = 0; i < 9; i++)
                    {
                        float a = 20 + 140 * Rnd(seed, i, 732), at = 0.6f + 0.055f * i;
                        GunnerBrass(o, t, at, at + 0.66f, x + Cos(a) * 100, y + 34 + Sin(a) * 88, x + Cos(a) * 116, y - 8 + 12 * (Rnd(seed, i, 733) - 0.5f), 20, seed + i);
                    }
                    return 1.75f;
                }
                case "ricochet":
                    GunnerGrains(o, 6, t, 0, 0.3f, hx, hy, face, 40, 56, seed);
                    GunnerBrass(o, t, 0.05f, 0.9f, 0, Body + 3, side * 14, -4, 16, seed);
                    for (int k = 0; k < 3; k++)
                    {
                        GunnerPlateAt(k, dx, dy, out float x, out float y);
                        GunnerSparks(o, 7 + k, t, 0.13f + 0.15f * k, x, y, face + (k % 2 == 0 ? -100 : 100), 150, 48 + 10 * k, seed + k);
                    }
                    return 1.5f;
                case "barrage":
                {
                    float stay = GunnerStood(c);
                    if (stay <= 0.03f) return 5;
                    // Brass off the gunner's own weapon the whole while, heaping up round the feet.
                    for (int i = 0; i < 20; i++)
                    {
                        float at = GunnerOpens + 0.17f * i, a = Rnd(seed, i, 734), s = i % 3 == 0 ? -side : side;
                        GunnerBrass(o, t, at, Math.Min(4.95f, at + 1.5f), 0, Body + 3, s * (10 + 20 * a), -7 + 12 * Rnd(seed, i, 735), 14, seed + i);
                    }
                    // Soil thrown up where the feet dig in, and grit off the floor with each third blow.
                    for (int k = 0; k < GunnerBlows; k += 3) Puffs(o, GunnerDust, 3, t, GunnerOpens + GunnerBeat * k, GunnerOpens + GunnerBeat * k + 0.4f, 4, 14, seed + k, 7, 0.55f, 0, 0, 5);
                    GunnerGrains(o, 12, t, GunnerAll, 0.5f, dx * 14, Body + dy * 14, face, 70, 170, seed + 2);
                    FxLayers.Rubble(o, GunnerDust, 7, t, GunnerAll + 0.1f, 110, seed + 1, dx * 70, dy * 70);
                    Float(o, FxShape.Ember, GunnerPowder, 3, 0, 8, t, GunnerAll + 0.2f, 4.95f, 90, 40, seed + 5, 0, Body + 10);
                    return 5;
                }
                case "decisive_shot":
                {
                    float stay = GunnerStood(c);
                    if (stay <= 0.03f) return GunnerDraws + 0.04f;
                    // Motes going in until there is nothing left to move; then the one light on the sight.
                    if (t < 1.18f) Gather(o, GunnerPowder, Frac(t / 0.6f) * 0.6f, 0.6f, 84, 9, seed + (int)(t / 0.6f), 0, Body);
                    for (int k = 0; k < 4; k++)
                    {
                        float joint = (k - 1.4f) / 4 * GunnerLong + GunnerLies;
                        GunnerSparks(o, 5, t, 0.16f + 0.14f * k, dx * joint, Body + dy * joint, 90, 200, 30 + 5 * k, seed + k);
                    }
                    float u = U(t, 1.2f, GunnerDraws);
                    if (u > 0) Put(o, FxShape.Glint, GunnerPowder, u < 0.3f ? 9 : u < 0.8f ? 13 : 17, u < 0.8f ? 1 : 2, dx * 13, Body + 3 + dy * 13, stay * (0.4f + 0.6f * u));
                    return GunnerDraws + 0.04f;
                }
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
                case "flash_round":
                    // The true edge of it, on the floor.
                    Reach(o, GunnerPowder, t, 0, R, 3, 0.5f, true);
                    FxLayers.Light(o, GunnerPowder, R * 3, 1 - U(t, 0, 0.4f), 0, Body, 3);
                    GunnerSparks(o, 12, t, 0, 0, Body, 0, 360, R + 30, seed);
                    Fly(o, FxShape.Glint, GunnerPowder, 7, 1, 7, t, 0.1f, 0.7f, R * 0.4f, R * 1.4f, seed + 1, 8, -6, 0, Body);
                    return 1.3f;
                case "powder_keg":
                    FxLayers.Blast(o, t, R, GunnerPowder, seed, 14, 7, true, 1.7f);
                    Reach(o, GunnerPowder, t, 0.02f, R, 3, 0.42f, true);
                    Float(o, FxShape.Ember, GunnerPowder, 3, 0, 8, t, 0.5f, 1.65f, R * 1.5f, 44, seed + 5, 0, 8);
                    return 1.75f;
                case "ricochet":
                    GunnerSparks(o, 9, t, 0, 0, Body, face + 180, 150, 40, seed);
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, GunnerPowder, t < 0.07f ? 17 : 13, 2, 0, Body, 1 - U(t, 0.07f, 0.14f));
                    Puffs(o, GunnerSmoke, 3, t, 0.05f, 0.5f, 3, 10, seed, 7, 0.55f, 0, Body, 12);
                    return 0.75f;
            }
            return -1;
        }

        // ---- when the aim is over ----

        static float GunnerLater(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 13, hy = Body + dy * 13, far = Math.Max(48, c.Length);
            int seed = c.Seed;
            switch (skill)
            {
                case "snipe":
                    GunnerGrains(o, 8, t, 0, 0.4f, hx, hy, face, 40, 96, seed);
                    // Grit lifted all along the line, just after.
                    for (int k = 0; k < 6; k++)
                    {
                        float at = 0.05f + 0.035f * k, d = far * (k + 0.5f) / 6;
                        Fly(o, FxShape.Chunk, GunnerDust, 3, 4 + (k & 3), 2, t, at, 0.4f, 2, 13, seed + k, 9, 0, hx + dx * d, dy * d, false, 180, 90);
                    }
                    GunnerSparks(o, 9, t, 0.2f, hx + dx * far, hy + dy * far, face + 180, 130, 40, seed + 9);
                    return 1.25f;
                case "decisive_shot":
                    GunnerGrains(o, 14, t, 0, 0.5f, hx, hy, face, 56, 170, seed);
                    FxLayers.Rubble(o, GunnerDust, 7, t, 0.02f, 60, seed, -dx * 20, -dy * 20);
                    for (int k = 0; k < 6; k++)
                    {
                        float at = 0.56f + 0.06f * k, d = 22 + far * (k + 0.3f) / 6;
                        Fly(o, FxShape.Chunk, GunnerDust, 4, 4 + (k & 3), 3, t, at, 0.6f, 3, 26, seed + k, 24, 0, dx * d, dy * d);
                    }
                    if (In(t, 0.88f, 1.4f)) GunnerSparks(o, 12, t, 0.88f, dx * far, Body + dy * far, 0, 360, 80, seed + 2);
                    GunnerSparks(o, 10, t, 1.42f, -dx * 84 + (Math.Abs(dx) < 0.3f ? 84 : 0), 2 - dy * 56, 90, 180, 54, seed + 3);
                    // The barrel smoking, and one last curl of it when all the rest is gone.
                    for (int i = 0; i < 6; i++)
                    {
                        float v = Frac(t * 0.9f + i / 6f);
                        if (t > 0.35f) Put(o, FxShape.Smoke, GunnerSmoke, 8 + (int)(4 * v), (int)(v * 3.9f), c.AwayX + dx * 9 + (float)Math.Sin(v * 6 + i) * 3, c.AwayY + Body + 6 + 34 * v, 0.6f * (1 - v) * U(3.05f - t, 0, 0.4f));
                    }
                    Float(o, FxShape.Ember, GunnerPowder, 3, 0, 9, t, 1f, 2.95f, 100, 44, seed + 5, dx * 50, Body + dy * 50);
                    return 3.1f;
            }
            return -1;
        }

        // ---- a round in the air ----

        static float GunnerShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                case "ricochet":
                    // It tumbles, having been struck, and screams: a slug end over end in its own ring of sparks.
                    for (int k = 4; k >= 1; k--) Put(o, FxShape.Streak, GunnerPowder, 12 - k, k < 3 ? 2 : 1, -dx * (4 + 7 * k), -dy * (4 + 7 * k), 0.95f - 0.18f * k, face);
                    Put(o, FxShape.OfGunner, GunnerPowder, 24, SkillFxArt.GunFrame(SkillFxArt.GunRound, 2), 0, 0, 1, face + t * 1500);
                    Put(o, FxShape.Glint, GunnerPowder, (int)(t * 30) % 2 == 0 ? 13 : 9, 1, dx * 3, dy * 3);
                    for (int i = 0; i < 4; i++)
                    {
                        float u = Frac(t * 7 + i * 0.25f), a = face + 180 + (i % 2 == 0 ? 50 : -50) * (0.5f + u);
                        Put(o, FxShape.Ember, GunnerPowder, 3, u < 0.5f ? 0 : 1, Cos(a) * 16 * u, Sin(a) * 16 * u, 1 - u, a);
                    }
                    return 1;
                case "flash_round":
                {
                    // A fat canister lobbed, its fuse fizzing white, with the light of it already showing at the seams.
                    float span = c.Span > 0 ? c.Span : 0.53f, p = U(t, 0, span), high = 16 * GunnerHump(p);
                    Put(o, FxShape.Shadow, GunnerSmoke, 8, 0, 0, -6, 0.6f, 0, true);
                    for (int k = 3; k >= 1; k--) Put(o, FxShape.Smoke, GunnerSmoke, 6 + k, k, -dx * 7 * k, high - dy * 7 * k - 2 * k * (0.5f - p), 0.65f - 0.13f * k);
                    Put(o, FxShape.OfGunner, GunnerPowder, 24, SkillFxArt.GunFrame(SkillFxArt.GunRound, 0), 0, high, 1, face - t * 900 * (dx < 0 ? -1 : 1));
                    Put(o, FxShape.Glint, GunnerPowder, 9 + 4 * ((int)(t * 26) & 1) + (p > 0.75f ? 4 : 0), 2, 0, high);
                    return 1;
                }
            }
            return -1;
        }

        // ---- while a stance is held ----

        static float GunnerLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "rapid_stance") return -1;
            int seed = c.Seed;
            // The carriage's legs in the floor under the feet, the belt running in over the shoulders, and links falling.
            GunnerPiece(o, SkillFxArt.GunSpades, 3, 64, 0, 0, 0, 0.75f, 0, 0, GunnerDeep);
            GunnerPiece(o, SkillFxArt.GunBelt, (int)(t * 14) & 7, 64, 0, 19, 0, 0.8f, 0, 0, GunnerFar);
            for (int i = 0; i < 4; i++)
            {
                float at = t * 1.6f + i * 0.25f, u = Frac(at), s = i % 2 == 0 ? 1 : -1;
                int n = (int)at * 4 + i;
                float far = 13 + 9 * Rnd(seed, n, 736);
                Put(o, FxShape.OfGunner, GunnerPowder, 16, SkillFxArt.GunFrame(SkillFxArt.GunRound, 1), s * (7 + (far - 7) * u), 9 - 11 * u + 9 * GunnerHump(Math.Min(1, u * 1.3f)), U(1 - u, 0, 0.2f), s * -700 * u);
            }
            // Heat coming off it.
            for (int i = 0; i < 3; i++)
            {
                float u = Frac(t * 0.9f + i / 3f);
                Put(o, FxShape.Smoke, GunnerSmoke, 6 + (int)(4 * u), (int)(u * 3.9f), (i - 1) * 7 + (float)Math.Sin(u * 5 + i) * 2, Body + 8 + 18 * u, 0.4f * (1 - u));
                float v = Frac(t * 1.3f + i / 3f + 0.2f);
                Put(o, FxShape.Ember, GunnerPowder, 2, v < 0.5f ? 0 : 1, (Rnd(seed, i + (int)(t * 1.3f + i / 3f + 0.2f) * 3, 737) - 0.5f) * 26, 3 + 22 * v, 0.9f * (1 - v), 90);
            }
            return 1;
        }
    }
}
