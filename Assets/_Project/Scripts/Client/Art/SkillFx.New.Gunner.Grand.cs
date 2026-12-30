using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the gunner's effects (Docs/PlayerMotion.md 4): laid before the brass and sparks themselves. It
    // is all ironwork and powder: things that are heavy, stand where they are put and are thrown back by what they fire. A
    // bore as wide as the screen, a drum taller than a man, a keg, a wall. The ranger's great things hang in the air; these
    // stand on the ground, drop onto it and leave furrows in it.
    static partial class SkillFx
    {
        const FxRamp GunnerPowder = FxRamp.Powder, GunnerSmoke = FxRamp.Smoke, GunnerDust = FxRamp.Dust;
        // Seen as far off or deep in the dark, so the gunner stands out before it.
        const uint GunnerFar = 0xB4BED2u, GunnerDeep = 0x8E9AB4u, GunnerShade = 0x646E8Cu;

        // ---- the class's great pieces ----

        // One great piece. How far it has worn away is 0 to 1; it comes apart in the picture and only pales a little.
        static void GunnerPiece(List<FxStamp> o, int kind, int step, float size, float x, float y, float angle = 0, float alpha = 1, float gone = 0, int fill = 0, uint tint = 0, bool ground = true)
        {
            if (gone >= 1 || alpha <= 0) return;
            int worn = gone <= 0 ? 0 : 1 + (int)(2.9f * gone);
            Put(o, FxShape.OfGunner, GunnerPowder, SkillFxArt.Wide(size), SkillFxArt.GunFrame(kind, step, fill, worn), x, y, alpha * (1 - 0.4f * gone), angle, ground, tint);
        }

        // Fire thrown from a lip at x, y: at its longest at once, torn, and gone dark.
        static void GunnerTongue(List<FxStamp> o, float t, float from, float life, float size, float x, float y, float face, int variant = 0, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, wide = SkillFxArt.Wide(size);
            int step = u < 0.18f ? 0 : u < 0.45f ? 1 : u < 0.72f ? 2 : 3;
            float drift = wide * (0.5f + 0.06f * u);
            Put(o, FxShape.OfGunner, GunnerPowder, (int)wide, SkillFxArt.GunFrame(SkillFxArt.GunTongue, step, variant & 7), x + Cos(face) * drift, y + Sin(face) * drift, alpha * (u < 0.72f ? 1 : 1 - 0.5f * (u - 0.72f) / 0.28f), face, ground);
        }

        // Vapour rings strung on a shot's path, each after the one before and wider than it.
        static void GunnerRings(List<FxStamp> o, float t, float from, float gap, int count, float x, float y, float face, float near, float apart, float size, float grow, float life = 0.5f, bool ground = true)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + gap * i;
                if (!In(t, at, at + life)) continue;
                float u = (t - at) / life, far = near + apart * i + 7 * Out(u);
                int step = u < 0.2f ? 0 : u < 0.45f ? 1 : u < 0.72f ? 2 : 3;
                GunnerPiece(o, SkillFxArt.GunRing, step, (size + grow * i) * (0.5f + 0.5f * Out(U(u, 0, 0.5f))), x + Cos(face) * far, y + Sin(face) * far, face, u < 0.72f ? 1 : 1 - (u - 0.72f) / 0.3f, 0, 0, 0, ground);
            }
        }

        // The slug itself, as great as it feels, down the line from near to far.
        static void GunnerSlug(List<FxStamp> o, float t, float from, float life, float size, float x, float y, float face, float near, float far, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, at = near + (far - near) * u;
            GunnerPiece(o, SkillFxArt.GunTongue, 1, size * 1.5f, x + Cos(face) * (at - size * 0.7f), y + Sin(face) * (at - size * 0.7f), face + 180, 0.8f, 0, 1, 0, ground);
            GunnerPiece(o, SkillFxArt.GunRound, 2, size, x + Cos(face) * at, y + Sin(face) * at, face, 1, 0, 0, 0, ground);
        }

        // A furrow ploughed from x, y on: it runs out in run seconds, glows, and goes to bare earth.
        static void GunnerFurrow(List<FxStamp> o, float t, float from, float run, float until, float x, float y, float face, float length)
        {
            if (!In(t, from, until)) return;
            float age = t - from, long_ = SkillFxArt.Wide(Math.Max(16, length * U(age, -run * 0.2f, run)));
            int step = age < run + 0.1f ? 0 : age < run + 0.3f ? 1 : age < run + 0.55f ? 2 : 3;
            GunnerPiece(o, SkillFxArt.GunFurrow, step, long_, x + Cos(face) * long_ / 2, y + Sin(face) * long_ / 2, face, 1, U(t, until - 0.35f, until));
        }

        // A great empty thrown out: end over end, down onto its side with a bounce, hot and then dull, and broken up.
        static void GunnerEmpty(List<FxStamp> o, float t, float from, float land, float until, float size, float x0, float y0, float x1, float y1, float hop, float spin, bool ground = true, uint tint = 0)
        {
            if (!In(t, from, until)) return;
            float u = U(t, from, land), after = t - land, x = x0 + (x1 - x0) * u, y = y0 + (y1 - y0) * u + 4 * hop * u * (1 - u), turn = spin * (1 - u);
            if (after > 0)
            {
                float bounce = U(after, 0, 0.18f), roll = Out(U(after, 0, 0.5f));
                y += hop * 0.5f * 4 * bounce * (1 - bounce) * 0.5f;
                x += Math.Sign(x1 - x0) * size * 0.12f * roll;
                turn = 14 * bounce * (1 - bounce) * 4 * -Math.Sign(spin);
            }
            GunnerPiece(o, SkillFxArt.GunRound, after < 0.25f ? 1 : 3, size, x, y, turn + (spin < 0 ? 180 : 0) + 6, 1, U(t, until - 0.45f, until), 0, tint, ground);
        }

        // Powder smoke hanging over a place in banks, lifting and wearing away.
        static void GunnerBanks(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float spreadX, float spreadY, float width, int seed, float rise = 14, float alpha = 0.8f, bool lit = false, bool ground = true)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + life * 0.25f * Rnd(seed, i, 700), u = (t - at) / (life * 0.75f);
                if (u < 0 || u >= 1) continue;
                float w = width * (0.7f + 0.5f * Rnd(seed, i, 701)) * (0.6f + 0.4f * Out(u));
                Bank(o, GunnerSmoke, w, x + (Rnd(seed, i, 702) - 0.5f) * 2 * spreadX, y + (Rnd(seed, i, 703) - 0.5f) * 2 * spreadY + rise * u, i + seed, (int)(u * 3.9f), alpha * (1 - 0.6f * u), ground, lit && u < 0.3f);
            }
        }

        // How long the great layer of a skill lasts from its use, when that is longer than the fine one.
        static float GunnerGrandLife(string skill) => skill switch
        {
            "quick_shot" => 0.85f, "recoil_leap" => 1f, "buckshot" => 0.95f, "instant_reload" => 1f, "cover" => 1.5f, "snipe" => 0.78f, "flash_round" => 0.95f,
            "powder_keg" => 1.2f, "rapid_stance" => 1.75f, "ricochet" => 1.5f, "barrage" => 5f, "decisive_shot" => GunnerDraws + 0.04f, _ => -1,
        };

        // From the breath to the shot, in seconds: the great shot's aim (skills.csv), and how long the lesser takes.
        const float GunnerDraws = 1.5f, GunnerSights = 0.6f;

        static void GunnerGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 13, hy = Body + dy * 13;
            int seed = c.Seed;
            switch (skill)
            {
                case "quick_shot":
                {
                    // Three claws of fire, each longer than the last.
                    Aura(o, GunnerPowder, 144, hx, hy, 0.8f * (1 - U(t, 0.2f, 0.6f)), true);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = 0.1f * k;
                        GunnerTongue(o, t, at, 0.3f, 80 + 32 * k, hx, hy, face + (k == 0 ? 10 : k == 1 ? -10 : 0), k);
                        Surge(o, GunnerPowder, t, at, 0.3f, 32 + 12 * k, hx, hy - 4, true, 0.9f);
                    }
                    GunnerBanks(o, 4, t, 0.16f, 0.66f, dx * 44, Body + dy * 44, 26, 16, 56, seed);
                    break;
                }
                case "recoil_leap":
                {
                    // One great tongue the one way and the gunner the other, and two furrows where the heels went.
                    Aura(o, GunnerPowder, 192, hx, hy, 0.9f * (1 - U(t, 0.12f, 0.6f)), true);
                    GunnerTongue(o, t, 0.02f, 0.3f, 112, hx, hy, face + 32, 3, 0.9f);
                    GunnerTongue(o, t, 0.02f, 0.3f, 112, hx, hy, face - 32, 4, 0.9f);
                    GunnerTongue(o, t, 0, 0.42f, 192, hx, hy, face, 1);
                    GunnerRings(o, t, 0.04f, 0.05f, 3, hx, hy, face, 34, 34, 64, 24, 0.44f);
                    for (int side = -1; side <= 1; side += 2)
                        GunnerFurrow(o, t, 0.1f, 0.16f, 0.98f, -dx * 14 - dy * 5 * side, -dy * 14 + dx * 5 * side, face + 180, 56);
                    Surge(o, GunnerPowder, t, 0, 0.36f, 72, hx, hy - 4);
                    Surge(o, GunnerDust, t, 0.2f, 0.4f, 44, c.AwayX, c.AwayY);
                    GunnerBanks(o, 5, t, 0.1f, 0.8f, dx * 62, Body + dy * 62, 40, 22, 72, seed);
                    Roller(o, GunnerDust, 5, t, 0.2f, 0.5f, 8, 30, 40, seed, c.AwayX, c.AwayY, 0.75f);
                    Quake(o, t, 0, 0.14f);
                    break;
                }
                case "buckshot":
                {
                    // The fan is the reach itself; behind it three tongues, and a wall of smoke past its edge.
                    float R = Math.Max(16, c.Radius > 0 ? c.Radius : 56), fan = SkillFxArt.Wide(R);
                    Aura(o, GunnerPowder, 192, dx * 30, Body + dy * 30, 0.9f * (1 - U(t, 0.12f, 0.6f)), true);
                    for (int k = -1; k <= 1; k++) GunnerTongue(o, t, 0.012f * (k + 1), 0.28f, R * 1.45f, dx * 6, Body + dy * 6, face + 20 * k, k + 2, 0.95f);
                    for (int k = -1; k <= 1; k += 2) GunnerTongue(o, t, 0, 0.24f, R * 1.3f, dx * 6, Body + dy * 6, face + 44 * k, 5 + k, 0.95f);
                    if (In(t, 0, 0.5f))
                    {
                        int step = t < 0.05f ? 0 : t < 0.2f ? 1 : t < 0.36f ? 2 : 3;
                        GunnerPiece(o, SkillFxArt.GunFan, step, fan, dx * fan / 2, Body - 4 + dy * fan / 2, face, 1, 0, 0, 0, false);
                    }
                    for (int k = 0; k < 5; k++)
                    {
                        float a = face + (k - 2) * 15, u = U(t, 0.05f, 0.85f), far = R * (0.75f + 0.45f * Out(u));
                        if (In(t, 0.05f, 0.85f)) Bank(o, GunnerSmoke, 64 + 24 * Out(u), Cos(a) * far, Body + Sin(a) * far + 8 * u, k + seed, (int)(u * 3.9f), 0.8f * (1 - 0.6f * u), true, u < 0.15f);
                    }
                    Surge(o, GunnerPowder, t, 0, 0.4f, 72, dx * 24, dy * 24);
                    Surge(o, GunnerSmoke, t, 0.3f, 0.35f, 48, 0, 0, true, 0.8f);
                    Quake(o, t, 0, 0.14f);
                    break;
                }
                case "instant_reload":
                {
                    // The drum, as great as the hands that fill it make it feel: six home, spun, and shut.
                    const float shut = 0.27f;
                    float x = c.AwayX, y = c.AwayY + Body + 6, gone = U(t, 0.62f, 1f), size = 128;
                    float spun = t < 0.16f ? 0 : t < shut ? 46 * (t - 0.16f) / (shut - 0.16f) : 48 + 8 * (float)(Math.Exp(-(t - shut) * 12) * Math.Sin((t - shut) * 40)) * 0.4f;
                    float kick = t < shut ? 0 : 5 * (float)(Math.Exp(-(t - shut) * 14) * Math.Cos((t - shut) * 50));
                    Aura(o, GunnerPowder, 208, x, y, 0.75f * U(t, 0, 0.06f) * (1 - U(t, 0.6f, 0.95f)), true);
                    int fill = 0;
                    for (int i = 0; i < 6; i++) if (t >= 0.05f + 0.022f * i) fill++;
                    GunnerPiece(o, SkillFxArt.GunDrum, ((int)spun & 7), size * (0.85f + 0.15f * Out(U(t, 0, 0.05f))), x, y + kick, 0, 0.95f, gone, fill, In(t, shut, shut + 0.1f) ? 0 : t < 0.5f ? GunnerFar : GunnerDeep);
                    for (int i = 0; i < 6; i++)
                    {
                        // Each round in from its own side, nose first, into its own chamber.
                        float home = 0.05f + 0.022f * i, u = U(t, home - 0.06f, home);
                        if (t >= home || t < home - 0.06f) continue;
                        float a = 90 - 60 * i, far = 116 - 76 * u * u;
                        GunnerPiece(o, SkillFxArt.GunRound, 0, 48, x + Cos(a) * far, y + Sin(a) * far, a + 180);
                    }
                    Surge(o, GunnerSmoke, t, 0.06f, 0.24f, 48, x, y - Body, true, 0.8f);
                    Surge(o, GunnerPowder, t, shut, 0.42f, 88, x, y - Body);
                    Flare(o, GunnerPowder, t, shut, 0.26f, 144, x, y, seed, 0.95f, true);
                    Roller(o, GunnerSmoke, 5, t, shut, 0.55f, 26, 62, 48, seed, x, y - Body, 0.7f);
                    Quake(o, t, shut, 0.1f);
                    break;
                }
                case "cover":
                {
                    // A field work dropped out of the sky onto the place: the little wall is what is left of it.
                    const float down = 0.08f, over = 0.44f;
                    float wx = dx * 21, wy = dy * 21, fall = U(t, 0.01f, down), gone = U(t, 0.85f, 1.45f), jolt = t < down ? 0 : 4 * (float)(Math.Exp(-(t - down) * 16) * Math.Cos((t - down) * 60));
                    Night(o, FxRamp.Night, t, 0, 0.05f, 0.7f, 0.5f, 0.5f);
                    Aura(o, GunnerPowder, 224, wx, wy + 10, 0.7f * U(t, 0, down) * (1 - U(t, 0.6f, 1.2f)), true);
                    // The loose powder under it goes off to both sides as it lands.
                    for (int k = -1; k <= 1; k += 2) GunnerTongue(o, t, down, 0.32f, 224, wx + 30 * k, wy + 12, k < 0 ? 180 : 0, 3 + k, 0.95f);
                    if (t >= 0.01f) GunnerPiece(o, SkillFxArt.GunRampart, 0, 224, wx, wy + 44 + 90 * (1 - fall * fall) + jolt, 0, 1, gone, 0, GunnerFar);
                    GunnerSplits(o, t, down, wx, wy, 80, seed);
                    Surge(o, GunnerDust, t, down, 0.5f, 140, wx, wy);
                    Surge(o, GunnerPowder, t, over, 0.45f, 80, 0, 0, true, 0.8f);
                    Tide(o, GunnerPowder, t, down, 0.42f, 0.24f);
                    Roller(o, GunnerDust, 8, t, down, 0.7f, 34, 100, 72, seed, wx, wy);
                    GunnerBanks(o, 4, t, down, 0.6f, wx, wy + 4, 84, 6, 64, seed + 3, 16);
                    Drift(o, GunnerDust, SkillFxArt.Falling, t, down + 0.05f, 1f, 192, -26, wx, wy + 34, 0.9f);
                    Quake(o, t, down, 0.2f);
                    break;
                }
                case "snipe":
                {
                    // One great round laid in behind the eye and driven home, and then nothing moves.
                    const float home = 0.26f;
                    float stay = GunnerStood(c), slide = -64 - 96 * (1 - Out(U(t, 0, home))), knock = t < home ? 0 : 6 * (float)(Math.Exp(-(t - home) * 18) * Math.Cos((t - home) * 55));
                    Night(o, FxRamp.Night, t, 0, 0.12f, 0.6f, 0.18f, 0.54f * stay);
                    Aura(o, GunnerPowder, 224, -dx * 24, Body - dy * 24, stay * (0.45f + 0.35f * U(t, home, GunnerSights)) * U(t, 0, 0.1f) * (1 - U(t, 0.68f, 0.78f)), true);
                    if (t < GunnerSights + 0.06f)
                        GunnerPiece(o, SkillFxArt.GunRound, 0, 192, dx * (slide + knock), Body + dy * (slide + knock), face, (0.5f + 0.5f * U(t, 0, 0.12f)) * stay, 0, 0, t < home ? GunnerDeep : GunnerFar);
                    Surge(o, GunnerPowder, t, home, 0.34f, 72, 0, 0, true, stay);
                    // The breath: the floor's light drawn in once, and held.
                    if (In(t, 0.02f, GunnerSights)) Put(o, FxShape.Wave, GunnerSmoke, SkillFxArt.Wide(224 * (1 - 0.72f * U(t, 0.02f, 0.5f))), 1, 0, 0, 0.55f * stay * U(t, 0.02f, 0.16f), 0, true);
                    break;
                }
                case "flash_round":
                {
                    // Thumped out high: a ring of smoke at the lip and the dark drawn in round the one who turns away.
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.42f, 0.4f, 0.52f);
                    Aura(o, GunnerPowder, 192, hx, hy + 6, 0.85f * (1 - U(t, 0.1f, 0.55f)), true);
                    GunnerTongue(o, t, 0, 0.28f, 160, hx, hy + 4, face, 5);
                    GunnerRings(o, t, 0.02f, 0.07f, 2, hx, hy + 4, face, 20, 26, 80, 48, 0.62f);
                    Surge(o, GunnerSmoke, t, 0, 0.5f, 112);
                    Tide(o, GunnerPowder, t, 0, 0.3f, 0.2f);
                    Roller(o, GunnerSmoke, 6, t, 0.02f, 0.75f, 16, 66, 64, seed);
                    Quake(o, t, 0, 0.12f);
                    break;
                }
                case "powder_keg":
                {
                    // Bowled away: the great keg goes over and over, down and up again, and rolls out into the dark.
                    const float let = 0.08f, second = 0.3f, third = 0.5f;
                    float u = U(t, let, 0.9f), far = 14 + 112 * Out(u), hop = t < second ? 20 * GunnerHump(U(t, let, second)) : t < third ? 11 * GunnerHump(U(t, second, third)) : 5 * GunnerHump(U(t, third, 0.66f));
                    float side = dx < 0 ? 1 : -1;
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.75f, 0.45f, 0.58f);
                    Aura(o, GunnerPowder, 256, dx * far, dy * far + 10, 0.75f * U(t, 0, 0.1f) * (1 - U(t, 0.7f, 1.15f)), true);
                    GunnerFurrow(o, t, let, 0.45f, 1.18f, dx * 10, dy * 10, face, 120);
                    // Every knock against the floor spits fire out of its seams, across the way it rolls.
                    for (int k = -1; k <= 1; k += 2)
                    {
                        GunnerTongue(o, t, let, 0.24f, 144, dx * 14, dy * 14 + 10, face + 78 * k, 3 + k, 0.95f);
                        GunnerTongue(o, t, second, 0.32f, 256, dx * far, dy * far + 12, face + 66 * k, 4 + k, 0.95f);
                        GunnerTongue(o, t, second + 0.02f, 0.32f, 208, dx * far, dy * far + 12, face + 114 * k, 1 + k, 0.95f);
                    }
                    if (t >= let - 0.05f) GunnerPiece(o, SkillFxArt.GunKeg, 0, 160, dx * far, dy * far + 26 + hop, side * 400 * Out(u), 0.95f, U(t, 0.72f, 1.18f), 0, GunnerFar);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = k == 0 ? let : k == 1 ? second : third, d = 14 + 112 * Out(U(at, let, 0.9f));
                        Surge(o, k == 1 ? GunnerPowder : GunnerDust, t, at, 0.4f, 96 - 20 * k, dx * d, dy * d);
                        Roller(o, GunnerDust, 5 - k, t, at, 0.5f, 18, 66 - 12 * k, 56, seed + k, dx * d, dy * d, 0.75f);
                        Quake(o, t, at, 0.2f - 0.05f * k);
                    }
                    Tide(o, GunnerPowder, t, let, 0.4f, 0.28f);
                    Tide(o, GunnerPowder, t, second, 0.3f, 0.18f);
                    Drift(o, GunnerPowder, SkillFxArt.Motes, t, 0.3f, 1.15f, 256, 26, dx * 60, Body + dy * 60);
                    break;
                }
                case "rapid_stance":
                {
                    // One foot, the other, and it is a gun on its carriage: the legs bite and the belt runs over the head.
                    const float one = 0.05f, two = 0.27f, fed = 0.58f;
                    float x = c.AwayX, y = c.AwayY, bite = t < two ? 0 : 3 * (float)(Math.Exp(-(t - two) * 14) * Math.Cos((t - two) * 60)), gone = U(t, 1.2f, 1.72f);
                    Night(o, FxRamp.Night, t, 0, 0.06f, 1.05f, 0.55f, 0.6f);
                    Aura(o, GunnerPowder, 288, x, y + 24, 0.75f * U(t, one, two) * (1 - U(t, 1.1f, 1.7f)), true);
                    if (t >= one) GunnerPiece(o, SkillFxArt.GunSpades, t < 0.12f ? 0 : t < 0.2f ? 1 : t < two ? 2 : 3, 224, x, y + bite, 0, 1, gone, 0, GunnerFar);
                    if (t >= one + 0.07f)
                    {
                        float up = Out(U(t, one + 0.07f, two)), run = t < two ? 0 : t < fed ? 10 * (t - two) : 22 * (t - fed) + 3;
                        GunnerPiece(o, SkillFxArt.GunBelt, (int)run & 7, 320, x, y + 74 - 70 * (1 - up), 0, 0.6f + 0.4f * up, U(t, 1.25f, 1.74f), 0, t >= fed && t < fed + 0.1f ? 0 : GunnerFar);
                    }
                    GunnerSplits(o, t, two, x, y, 96, seed);
                    Surge(o, GunnerDust, t, one, 0.34f, 72, x, y);
                    Surge(o, GunnerPowder, t, two, 0.6f, 172, x, y);
                    Surge(o, GunnerPowder, t, fed, 0.5f, 120, x, y);
                    Tide(o, GunnerPowder, t, two, 0.45f, 0.3f);
                    Tide(o, GunnerPowder, t, fed, 0.35f, 0.2f);
                    Flare(o, GunnerPowder, t, fed, 0.26f, 208, x, y + 26, seed, 0.95f, true);
                    Roller(o, GunnerDust, 5, t, one, 0.45f, 12, 50, 48, seed, x, y);
                    Roller(o, GunnerDust, 9, t, two, 0.75f, 30, 124, 72, seed + 1, x, y);
                    Drift(o, GunnerPowder, SkillFxArt.Motes, t, two, 1.65f, 288, 34, x, y + Body + 20);
                    Quake(o, t, one, 0.12f);
                    Quake(o, t, two, 0.25f);
                    break;
                }
                case "ricochet":
                {
                    // Three plates thrown up one after another for it to go between: left, right and left, each struck louder.
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.85f, 0.5f, 0.6f);
                    Aura(o, GunnerPowder, 256, dx * 60, Body + dy * 60, 0.75f * U(t, 0, 0.08f) * (1 - U(t, 0.6f, 1.2f)), true);
                    GunnerTongue(o, t, 0, 0.26f, 144, hx, hy, face, 6);
                    float px = hx, py = hy, was = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        GunnerPlateAt(k, dx, dy, out float x, out float y);
                        float at = 0.13f + 0.15f * k, size = 112 + 24 * k, up = Out(U(t, at - 0.1f, at - 0.02f)), age = t - at;
                        float shove = age < 0 ? 0 : 7 * (float)(Math.Exp(-age * 12) * Math.Cos(age * 45)), gone = U(t, 0.92f + 0.12f * k, 1.36f + 0.06f * k), drop = 18 * gone * gone;
                        float way = (float)Math.Atan2(y - py, x - px), long_ = (float)Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                        if (t >= at - 0.1f)
                            GunnerPiece(o, SkillFxArt.GunPlate, age < 0 ? 0 : age < 0.12f ? 1 : 2, size, x + (float)Math.Cos(way) * (shove + 10), y + (float)Math.Sin(way) * (shove + 10) - 40 * (1 - up) - drop, (k % 2 == 0 ? -1 : 1) * (4 + 5 * U(age, 0, 0.1f) + 16 * gone), 1, gone, 0, age < 0 ? GunnerDeep : GunnerFar);
                        // The line between, as hot as the shot was and gone with the next.
                        if (In(t, was, at + 0.2f))
                        {
                            float run = U(t, at - 0.05f, at), shown = long_ * run;
                            if (shown > 8) Slash(o, GunnerPowder, t, at - 0.045f, 0.3f, shown, 4, px + (float)Math.Cos(way) * shown / 2, py + (float)Math.Sin(way) * shown / 2, way * Deg);
                        }
                        Flare(o, GunnerPowder, t, at, 0.24f, 112 + 32 * k, x, y, seed + k, 1);
                        // The last plate turns it out of the picture for good, and all of its fire with it.
                        if (k == 2) for (int j = -1; j <= 1; j++) GunnerTongue(o, t, at, 0.34f, j == 0 ? 224 : 160, x, y, way * Deg + 180 + 48 * j, 3 + j, 0.95f);
                        Surge(o, GunnerPowder, t, at, 0.45f, 80 + 34 * k, x, y - 10);
                        Tide(o, GunnerPowder, t, at, 0.22f, 0.16f + 0.05f * k);
                        Quake(o, t, at, 0.1f + 0.06f * k);
                        px = x; py = y; was = at - 0.05f;
                    }
                    GunnerBanks(o, 5, t, 0.4f, 0.95f, dx * 66, dy * 66, 80, 40, 80, seed);
                    Drift(o, GunnerPowder, SkillFxArt.Shards, t, 0.4f, 1.4f, 288, -20, dx * 66, Body + dy * 66, 0.9f);
                    break;
                }
                case "barrage": GunnerBattery(c, t, o); break;
                case "decisive_shot": GunnerGreatAim(c, t, o); break;
            }
        }

        static float GunnerHump(float u) => 4 * u * (1 - u);

        // The gunner's own floor broken: Splits in the powder's glow, for as long as a stand lasts.
        static void GunnerSplits(List<FxStamp> o, float t, float at, float x, float y, float R, int seed) => FxLayers.Splits(o, GunnerPowder, 7, t, at, at + 1.1f, R, seed, x, y);

        // Where the k-th plate of the ricochet stands: to the left of the way, the right, and further off to the left again.
        static void GunnerPlateAt(int k, float dx, float dy, out float x, out float y)
        {
            float far = k == 0 ? 58 : k == 1 ? 84 : 128, side = k == 0 ? 52 : k == 1 ? -58 : 34;
            x = dx * far - dy * side;
            y = Body + dy * far * 0.9f + dx * side * 0.9f;
        }

        // An aim or a stand holds only where it was taken: 1 on the place and 0 a tile off it.
        static float GunnerStood(in FxContext c) => 1 - U((float)Math.Sqrt(c.AwayX * c.AwayX + c.AwayY * c.AwayY), 5, 18);

        // ---- what a shot does where it goes and where it ends ----

        static void GunnerGrandShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "ricochet") return;
            Aura(o, GunnerPowder, 48, 0, 0, 0.7f, true);
        }

        static void GunnerGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            switch (skill)
            {
                case "flash_round":
                {
                    // White, and then what white leaves in the eye: the star's own outline burnt in the dark, hanging on.
                    float R = Math.Max(8, c.Radius);
                    Night(o, FxRamp.Night, t, 0.1f, 0.1f, 0.6f, 0.65f, 0.55f);
                    Aura(o, GunnerPowder, 224, 0, Body, 1 - U(t, 0.12f, 0.6f), true);
                    if (t < 0.24f) GunnerPiece(o, SkillFxArt.GunFlash, t < 0.05f ? 0 : 1, 256 * (0.6f + 0.4f * Out(U(t, 0, 0.08f))), 0, Body, 0, 1);
                    else if (t < 1.25f)
                    {
                        float u = U(t, 0.24f, 1.25f);
                        GunnerPiece(o, SkillFxArt.GunFlash, u < 0.45f ? 2 : 3, 256 + 32 * u, 3 * Sin(t * 260), Body + 3 * Sin(t * 190), 0, 0.95f * (1 - U(u, 0.7f, 1)));
                        for (int i = 0; i < 4; i++)
                        {
                            float a = i * 90 + 45 + 30 * Rnd(seed, i, 710), far = 58 + 30 * Rnd(seed, i, 711) + 10 * u, v = U(t, 0.24f + 0.05f * i, 0.9f + 0.08f * i);
                            if (v > 0 && v < 1) GunnerPiece(o, SkillFxArt.GunFlash, v < 0.5f ? 2 : 3, 80, Cos(a) * far, Body + Sin(a) * far * 0.8f, 0, 0.8f * (1 - U(v, 0.6f, 1)));
                        }
                    }
                    Blaze(o, GunnerPowder, t, 0, 0.32f, 2);
                    Surge(o, GunnerPowder, t, 0, 0.45f, 132);
                    Surge(o, GunnerSmoke, t, 0.24f, 0.5f, Math.Max(40, R * 2), 0, 0, true, 0.7f);
                    Tide(o, GunnerPowder, t, 0, 0.36f, 0.34f);
                    Roller(o, GunnerSmoke, 7, t, 0.04f, 0.8f, R * 0.6f, R + 50, 72, seed);
                    Quake(o, t, 0, 0.2f);
                    break;
                }
                case "powder_keg":
                {
                    // It swells, its staves spring, it opens like a flower round the fire, and hoops and staves come down.
                    float R = Math.Max(12, c.Radius), k = Math.Clamp(R / 40, 0.6f, 1.15f);
                    Night(o, FxRamp.Night, t, 0, 0.03f, 0.9f, 0.6f, 0.62f);
                    Aura(o, GunnerPowder, 352 * k, 0, 8, 1 - U(t, 0.25f, 0.95f), true);
                    if (t < 0.035f) GunnerPiece(o, SkillFxArt.GunKeg, 1, 176 * k, 0, 18);
                    else if (t < 0.3f) GunnerPiece(o, SkillFxArt.GunKeg, 2, (208 + 96 * Out(U(t, 0.035f, 0.2f))) * k, 0, 18 + 8 * U(t, 0.035f, 0.3f));
                    else if (t < 1.2f)
                    {
                        float u = U(t, 0.3f, 1.2f);
                        GunnerPiece(o, SkillFxArt.GunKeg, 3, (304 + 64 * Out(u)) * k, 0, 26 + 14 * GunnerHump(U(u, 0, 0.6f)) - 26 * u * u, 10 * u, 1, U(u, 0.45f, 1));
                    }
                    for (int i = 0; i < 6; i++) GunnerTongue(o, t, 0.02f + 0.012f * (i % 3), 0.34f, (112 + 24 * (i % 2)) * k, 0, 6, i * 60 + 22, i, 0.95f);
                    Blaze(o, GunnerPowder, t, 0.02f, 0.26f * k, 2);
                    Surge(o, GunnerPowder, t, 0.02f, 0.5f, 176 * k);
                    Surge(o, GunnerDust, t, 0.22f, 0.6f, 150 * k);
                    Flare(o, GunnerPowder, t, 0.02f, 0.3f, 288 * k, 0, 10, seed, 1, true);
                    Tide(o, GunnerPowder, t, 0.02f, 0.5f, 0.34f);
                    Roller(o, GunnerSmoke, 9, t, 0.05f, 0.95f, R * 0.6f, R + 84 * k, 88, seed);
                    GunnerBanks(o, 5, t, 0.25f, 1.2f, 0, 14, 44 * k, 20, 104 * k, seed + 2, 40, 0.85f, true);
                    FxLayers.Splits(o, GunnerPowder, 8, t, 0.02f, 1.6f, R * 1.7f, seed);
                    Drift(o, GunnerPowder, SkillFxArt.Motes, t, 0.4f, 1.6f, 288 * k, 40, 0, Body + 10);
                    Quake(o, t, 0.02f, 0.25f, 0.12f);
                    break;
                }
                case "ricochet":
                {
                    // Steel stood up behind whatever it struck, rung and thrown down.
                    float x = -(float)Math.Cos(c.Dir), gone = U(t, 0.3f, 0.7f), shove = 6 * (float)(Math.Exp(-t * 13) * Math.Cos(t * 45));
                    Aura(o, GunnerPowder, 144, 0, Body, 0.9f * (1 - U(t, 0.1f, 0.5f)), true);
                    GunnerPiece(o, SkillFxArt.GunPlate, t < 0.1f ? 1 : 2, 112, -x * (8 + shove), Body - 14 * gone * gone, (x < 0 ? 1 : -1) * (6 + 20 * gone), 1, gone, 0, GunnerFar);
                    Surge(o, GunnerPowder, t, 0, 0.42f, 72);
                    Flare(o, GunnerPowder, t, 0, 0.2f, 96, 0, Body, seed);
                    Tide(o, GunnerPowder, t, 0, 0.2f, 0.12f);
                    break;
                }
            }
        }

        // ---- the shot itself, when the aim is over ----

        static void GunnerGrandLater(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill == "decisive_shot")
            {
                GunnerGreatShot(c, t, o);
                return;
            }
            if (skill != "snipe") return;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 13, hy = Body + dy * 13, far = Math.Max(48, c.Length);
            const float cross = 0.2f;
            Night(o, FxRamp.Night, t, 0, 0.02f, 0.45f, 0.5f, 0.54f);
            Aura(o, GunnerPowder, 224, hx, hy, 0.95f * (1 - U(t, 0.12f, 0.6f)), true);
            GunnerFurrow(o, t, 0.02f, cross, 1.2f, hx, hy - 6, face, far);
            GunnerTongue(o, t, 0, 0.36f, 192, hx, hy, face, 2);
            GunnerRings(o, t, 0.04f, cross / 5, 5, hx, hy, face, 26, far / 5.4f, 72, 14, 0.6f);
            GunnerSlug(o, t, 0.01f, cross, 160, hx, hy, face, 40, far);
            GunnerEmpty(o, t, 0.04f, 0.42f, 1.15f, 112, -dx * 30, Body + 6 - dy * 30, -dx * 74 + (Math.Abs(dx) < 0.3f ? 44 : 0), 2 - dy * 40, 34, dx < 0 ? -420 : 420, true, GunnerFar);
            Surge(o, GunnerPowder, t, 0, 0.45f, 120);
            Surge(o, GunnerDust, t, 0.42f, 0.34f, 48, -dx * 74 + (Math.Abs(dx) < 0.3f ? 44 : 0), -dy * 40);
            Surge(o, GunnerPowder, t, cross, 0.5f, 96, hx + dx * far, dy * far);
            Tide(o, GunnerPowder, t, 0, 0.42f, 0.3f);
            Roller(o, GunnerSmoke, 6, t, 0.02f, 0.75f, 18, 62, 64, seed: c.Seed, cx: -dx * 10, cy: -dy * 10);
            GunnerBanks(o, 5, t, 0.12f, 0.95f, hx + dx * 60, hy + dy * 60, 26 + 44 * Math.Abs(dx), 18 + 40 * Math.Abs(dy), 72, c.Seed);
            Quake(o, t, 0, 0.22f);
        }

        // ---- Barrage: the battery behind the back ----

        // The order the seven of the rank speak in, outward and back across, so no two neighbours follow each other.
        static readonly int[] GunnerOrder = { 3, 1, 5, 0, 4, 2, 6 };
        // When the first speaks, how far apart the blows are, how many there are, and when they all speak at once: the
        // motion's own (GunnerBarrage).
        const float GunnerOpens = 0.4f, GunnerBeat = 0.25f, GunnerAll = 3.88f;
        // The blow that goes down the whole rank from end to end.
        const int GunnerVolley = 8;
        const int GunnerBlows = 13;

        static void GunnerBattery(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, stay = GunnerStood(c);
            int seed = c.Seed;
            // Broken off, the battery comes apart where it stands: what has gone by is not taken back.
            float left = 1 - stay, silence = GunnerOpens + GunnerBeat * GunnerBlows;
            float bx = -dx * 30, by = 62 - dy * 14;
            // One: the light goes and the powder is drawn in. It thins between the two sweeps and shuts before the end.
            Night(o, FxRamp.Night, t, 0, 0.16f, 4.35f, 0.6f, (0.7f + 0.06f * U(t, silence, silence + 0.1f)) * (1 - 0.6f * left));
            Aura(o, GunnerPowder, 448, bx, by, stay * 0.5f * U(t, 0.1f, 0.4f) * (1 - U(t, 4.2f, 4.9f)), true);
            Gather(o, GunnerPowder, t, 0.2f, 110, 12, seed, bx, by);
            // Two: the rank comes up out of the floor, the middle one first.
            for (int n = 6; n >= 0; n--)
            {
                // The wings are drawn before the middle, which stands in front of them.
                int i = n % 2 == 0 ? 3 + n / 2 : 3 - (n + 1) / 2, out_ = Math.Abs(i - 3);
                float rise = 0.1f + 0.05f * out_, up = Out(U(t, rise, rise + 0.14f)), size = 144 - 16 * out_;
                if (t < rise) continue;
                float mx = bx + (i - 3) * 62, my = by - 9 * out_ + (out_ == 0 ? -4 : 0), kick = 0;
                int step = 0;
                for (int k = 0; k < GunnerBlows; k++)
                {
                    if (!GunnerSpeaks(k, i)) continue;
                    float at = GunnerOpens + GunnerBeat * k + (k == GunnerVolley ? 0.016f * i : 0), age = t - at;
                    if (age >= -0.07f && age < 0) step = 1;
                    if (age < 0 || age > 0.5f) continue;
                    step = age < 0.09f ? 2 : 3;
                    kick = 9 * (float)Math.Exp(-age * 13);
                }
                if (In(t, silence + 0.02f, GunnerAll)) step = 1;
                if (t >= GunnerAll) { step = t < GunnerAll + 0.12f ? 2 : 3; kick = 14 * (float)Math.Exp(-(t - GunnerAll) * 9); }
                float gone = Math.Max(left, U(t, GunnerAll + 0.4f + 0.05f * out_, 4.9f));
                GunnerPiece(o, SkillFxArt.GunMuzzle, step, size, mx, my + kick - 70 * (1 - up), 0, 0.5f + 0.5f * up, gone, 0, step == 2 ? 0 : step == 1 ? GunnerFar : out_ > 1 ? GunnerShade : GunnerDeep);
            }
            Surge(o, GunnerDust, t, 0.23f, 0.45f, 150, bx, by - 50);
            Roller(o, GunnerDust, 7, t, 0.12f, 0.6f, 40, 130, 64, seed, bx, by - 46, 0.75f);
            Quake(o, t, 0.23f, 0.3f);
            if (stay <= 0.03f) return;
            // Three: they speak in turn, one at a time; from the sixth blow two together, at the ninth the whole rank
            // from end to end, and then three.
            for (int k = 0; k < GunnerBlows; k++)
            {
                float at = GunnerOpens + GunnerBeat * k, age = t - at;
                if (age < 0 || age > 0.8f) continue;
                float loud = k < 5 ? 0.6f : k < 9 ? 0.8f : 1;
                for (int i = 0; i < 7; i++)
                {
                    if (!GunnerSpeaks(k, i)) continue;
                    int out_ = Math.Abs(i - 3);
                    float mx = bx + (i - 3) * 62, my = by - 9 * out_ + 8;
                    Flare(o, GunnerPowder, t, at, 0.2f, 112 + 64 * loud, mx, my, seed + k + i, 0.95f, true);
                    if (In(t, at + 0.05f, at + 0.75f)) Bank(o, GunnerSmoke, 72 + 40 * U(age, 0.05f, 0.5f), mx, my + 10 + 34 * U(age, 0.05f, 0.75f), k + i, (int)(U(age, 0.05f, 0.75f) * 3.9f), 0.75f * (1 - U(age, 0.3f, 0.75f)), true, age < 0.14f);
                    if (k == GunnerVolley)
                    {
                        GunnerTongue(o, t, at + 0.016f * i, 0.3f, 240 - 12 * out_, mx, my, -90 + (i - 3) * 5, i, 0.95f);
                        continue;
                    }
                    // The ball over the head, and what it does where it comes down.
                    GunnerFalls(k, i, face, seed, out float ix, out float iy);
                    float fly = U(age, 0.02f, 0.13f);
                    if (fly > 0 && fly < 1)
                    {
                        float reach = Math.Max(1, (float)Math.Sqrt((ix - mx) * (ix - mx) + (iy - my) * (iy - my)));
                        Comet(o, GunnerPowder, t, seed + k, (ix - mx) / reach, (iy - my) / reach, 9, mx + (ix - mx) * fly, my + (iy - my) * fly + 14 * GunnerHump(fly), true);
                    }
                    Surge(o, GunnerPowder, t, at + 0.13f, 0.36f, 40 + 26 * loud, ix, iy, true, 0.95f);
                    if (In(t, at + 0.13f, at + 0.41f)) GunnerTongue(o, t, at + 0.13f, 0.28f, 64 + 40 * loud, ix, iy, 90, k + i, 0.95f);
                }
                if (k % 4 == 0 || k >= 9) Tide(o, GunnerPowder, t, at, 0.2f, 0.1f + 0.14f * loud);
                Quake(o, t, at, 0.16f + 0.3f * loud * (k % 2 == 0 ? 1 : 0.6f), 0.06f);
            }
            GunnerBanks(o, 8, t, 1.2f, 2.9f, bx + dx * 60, 4, 210, 60, 112, seed + 5, 26, 0.5f);
            // Four: nothing, every bore lit. Five: all of them.
            Blaze(o, GunnerPowder, t, GunnerAll, 0.38f, 2);
            Quake(o, t, GunnerAll, 0.8f, 0.18f);
            if (t >= GunnerAll)
            {
                for (int i = 0; i < 7; i++)
                {
                    int out_ = Math.Abs(i - 3);
                    float mx = bx + (i - 3) * 62, my = by - 9 * out_ + 8, late = GunnerAll + 0.02f * out_;
                    if (i % 2 == 1) Flare(o, GunnerPowder, t, late, 0.3f, 224, mx, my, seed + i, 1, true);
                    GunnerFalls(20 + i, i, face, seed, out float ix, out float iy);
                    GunnerTongue(o, t, late + 0.05f, 0.42f, 144, ix, iy, 90, i);
                    // Down out of each mouth, over the heads and onto the floor in front.
                    GunnerTongue(o, t, late, 0.34f, 224 - 16 * out_, mx, my, -90 + (i - 3) * 5, i, 0.95f);
                }
                GunnerTongue(o, t, GunnerAll, 0.5f, 320, dx * 14, Body + dy * 14, face + 24, 2);
                GunnerTongue(o, t, GunnerAll, 0.5f, 320, dx * 14, Body + dy * 14, face - 24, 3);
                GunnerTongue(o, t, GunnerAll, 0.6f, 384, dx * 14, Body + dy * 14, face, 1);
                Surge(o, GunnerPowder, t, GunnerAll, 0.6f, 224);
                Surge(o, GunnerSmoke, t, GunnerAll + 0.16f, 0.8f, 224);
                Tide(o, GunnerPowder, t, GunnerAll, 0.6f, 0.4f);
                Roller(o, GunnerSmoke, 11, t, GunnerAll + 0.12f, 1f, 50, 190, 104, seed + 9);
                // Six: what is left is smoke, and it hides the rank as it goes.
                GunnerBanks(o, 7, t, GunnerAll + 0.12f, 1.1f, bx, by, 220, 26, 128, seed + 11, 34, 0.8f);
                Drift(o, GunnerPowder, SkillFxArt.Motes, t, GunnerAll + 0.1f, 4.98f, 448, 40, 0, 40);
            }
        }

        // Whether the i-th of the rank speaks at the k-th blow.
        static bool GunnerSpeaks(int k, int i)
        {
            if (k == GunnerVolley) return true;
            int many = k < 5 ? 1 : k < 9 ? 2 : 3;
            for (int j = 0; j < many; j++) if (GunnerOrder[(k * many + j * (many == 3 ? 2 : 3) + (k > 4 ? 2 : 0)) % 7] == i) return true;
            return false;
        }

        // Where a ball from the i-th of the rank comes down: out before the gunner, in a sweep from side to side.
        static void GunnerFalls(int k, int i, float face, int seed, out float x, out float y)
        {
            float a = face + 26 * Sin(k * 52) + 14 * (Rnd(seed, k * 7 + i, 720) - 0.5f) + (i - 3) * 5, far = 84 + 76 * Rnd(seed, k * 7 + i, 721);
            x = Cos(a) * far;
            y = Sin(a) * far * 0.85f;
        }

        // ---- The decisive shot: a gun as long as the screen ----

        // How long the great gun is and where its middle lies ahead of the one who holds it.
        const float GunnerLong = 352, GunnerLies = 10;

        static void GunnerGreatAim(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, stay = GunnerStood(c);
            if (stay <= 0.03f) return;
            const float cocked = 0.86f, still = 1.2f;
            // The breath: darker than anything else gets, and what light there is goes in.
            Night(o, FxRamp.Night, t, 0, 0.3f, GunnerDraws, 0.04f, (0.66f + 0.1f * U(t, still, still + 0.15f)) * stay);
            Aura(o, GunnerPowder, 256, 0, Body, stay * 0.6f * U(t, 0, 0.3f) * (1 - 0.65f * U(t, still, still + 0.12f)), true);
            for (int k = 0; k < 2; k++)
            {
                float from = 0.02f + 0.5f * k, u = U(t, from, from + 0.5f);
                if (u > 0 && u < 1) Put(o, FxShape.Wave, GunnerSmoke, SkillFxArt.Wide(384 - 80 * k - (300 - 80 * k) * u * u), 1, 0, 0, 0.6f * stay * U(u, 0, 0.3f), 0, true);
            }
            // The gun: laid down piece by piece from the butt, each driven up against the last.
            float seat = 0;
            int step = 0;
            for (int k = 0; k < 4; k++)
            {
                float at = 0.16f + 0.14f * k, age = t - at;
                if (age < 0) break;
                step = k + 1;
                seat = -10 * (float)Math.Exp(-age * 22);
                float joint = (k - 1.4f) / 4 * GunnerLong + GunnerLies;
                Surge(o, GunnerPowder, t, at, 0.3f, 40 + 12 * k, dx * joint, Body - 6 + dy * joint, true, 0.8f * stay);
                Quake(o, t, at, 0.08f + 0.04f * k, 0.05f);
            }
            if (t >= 0.1f)
            {
                float shiver = In(t, cocked, cocked + 0.2f) ? 3 * (float)(Math.Exp(-(t - cocked) * 20) * Math.Cos((t - cocked) * 70)) : 0, at = GunnerLies + seat + shiver;
                GunnerPiece(o, SkillFxArt.GunRifle, t >= still ? 5 : step, GunnerLong, dx * at, Body + dy * at, face, U(t, 0.1f, 0.2f) * stay, 1 - stay, t >= cocked ? 1 : 0, t >= still ? 0 : t >= cocked ? GunnerFar : GunnerDeep);
            }
            float breech = GunnerLies - GunnerLong * (0.5f - SkillFxArt.GunRifleBreech);
            Flare(o, GunnerPowder, t, cocked, 0.24f, 128, dx * breech, Body + dy * breech, c.Seed, stay, true);
            Surge(o, GunnerPowder, t, cocked, 0.42f, 112, dx * breech, dy * breech, true, stay);
            Tide(o, GunnerPowder, t, cocked, 0.26f, 0.2f * stay);
            Quake(o, t, cocked, 0.22f);
        }

        static void GunnerGreatShot(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 13, hy = Body + dy * 13, far = Math.Max(64, c.Length);
            const float cross = 0.26f, burst = 0.56f, clang = 1.42f;
            int seed = c.Seed;
            // For a blink there is no dark at all: the shot lights the whole field, and the night comes back after it.
            Night(o, FxRamp.Night, t, 0.14f, 0.2f, 2.05f, 0.9f, 0.74f);
            Aura(o, GunnerPowder, 448, hx, hy, 1 - U(t, 0.2f, 1.1f), true);
            Aura(o, GunnerPowder, 448, dx * 190, Body + dy * 190, 1 - U(t, 0.12f, 0.6f), true);
            // The gun leaps back the length of an arm, its mouth peeled open, and goes to pieces where it stops.
            float back = -44 * Out(U(t, 0, 0.12f)) + 14 * U(t, 0.2f, 0.7f), at = GunnerLies + back, mouth = at + GunnerLong * 0.48f;
            GunnerFurrow(o, t, 0.02f, cross, 2.9f, -dx * 150, Body - 8 - dy * 150, face, 448);
            GunnerPiece(o, SkillFxArt.GunRifle, 6, GunnerLong, dx * at, Body + dy * at, face, 1, U(t, 0.95f, 1.75f), 0, t < 0.1f ? 0 : GunnerFar);
            // The line, from the mouth to the edge of the world: never over the one who fired it.
            Tear(o, GunnerPowder, t, 0, 0.5f, 512, 24, dx * 276, Body + dy * 276, face, 1);
            GunnerTongue(o, t, 0, 0.5f, 320, hx, hy, face + 40, 3, 0.95f);
            GunnerTongue(o, t, 0, 0.5f, 320, hx, hy, face - 40, 4, 0.95f);
            for (int k = -1; k <= 1; k += 2) GunnerTongue(o, t, 0.01f, 0.36f, 224, hx, hy, face + 78 * k, 6 + k, 0.95f);
            GunnerTongue(o, t, 0, 0.6f, 384, hx, hy, face, 0);
            GunnerSlug(o, t, 0.01f, cross, 224, hx, hy, face, 40, far + 80);
            GunnerRings(o, t, 0.04f, cross / 5, 5, hx, hy, face, 24, far / 5.2f, 112, 32, 0.95f);
            Blaze(o, GunnerPowder, t, 0, 0.38f, 2);
            Quake(o, t, 0, 0.8f, 0.17f);
            Surge(o, GunnerPowder, t, 0, 0.6f, 224);
            Surge(o, GunnerDust, t, 0.12f, 0.7f, 190);
            Tide(o, GunnerPowder, t, 0, 0.5f, 0.42f, 2);
            Roller(o, GunnerSmoke, 9, t, 0.09f, 1.05f, 26, 120, 96, seed, -dx * 16, -dy * 16);
            // A held moment; then the ground along the line understands what went over it, and goes up from here to there.
            for (int k = 0; k < 6; k++)
            {
                float when = burst + 0.06f * k, d = 22 + far * (k + 0.3f) / 6, x = dx * d, y = dy * d;
                if (!In(t, when, when + 0.7f)) continue;
                GunnerTongue(o, t, when, 0.44f, 112 + 16 * k, x, y - 4, 90 + (k % 2 == 0 ? 8 : -8), k);
                Surge(o, GunnerPowder, t, when, 0.5f, 56 + 14 * k, x, y);
                GunnerBanks(o, 1, t, when + 0.08f, 0.6f, x, y + 10, 6, 4, 88, seed + 20 + k, 26);
                Quake(o, t, when, 0.2f + 0.06f * k, 0.05f);
            }
            Tide(o, GunnerPowder, t, burst, 0.6f, 0.3f);
            Flare(o, GunnerPowder, t, burst + 0.32f, 0.36f, 288, dx * far, Body + dy * far, seed + 1, 1, true);
            Surge(o, GunnerPowder, t, burst + 0.32f, 0.7f, 190, dx * far, dy * far);
            // The empty, thrown out over the shoulder: it comes down like a bell and breaks.
            float ex = -dx * 84 + (Math.Abs(dx) < 0.3f ? 84 : 0), ey = -10 - dy * 56;
            GunnerEmpty(o, t, 0.96f, clang, 2.85f, 176, -dx * 26, Body + 20, ex, ey + 14, 74, dx < 0 ? -560 : 560, true, 0);
            Surge(o, GunnerPowder, t, clang, 0.55f, 128, ex, ey);
            Roller(o, GunnerDust, 7, t, clang, 0.7f, 30, 92, 64, seed + 4, ex, ey);
            Tide(o, GunnerPowder, t, clang, 0.3f, 0.18f);
            Quake(o, t, clang, 0.4f);
            Surge(o, GunnerDust, t, clang + 0.18f, 0.36f, 64, ex, ey);
            GunnerBanks(o, 8, t, 0.5f, 2.3f, dx * 50, Body + dy * 50, 60 + 130 * Math.Abs(dx), 30 + 90 * Math.Abs(dy), 112, seed + 7, 34, 0.6f);
            Drift(o, GunnerPowder, SkillFxArt.Motes, t, 0.7f, 2.95f, 448, 46, dx * 40, 30 + dy * 40);
        }
    }
}
