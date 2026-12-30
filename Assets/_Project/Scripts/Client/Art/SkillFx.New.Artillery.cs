using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The artillerist's effects (Docs/PlayerMotion.md 4): a workshop that goes to war. What the hands do is brass and iron,
    // gears biting tooth by tooth, bolts struck home, a flare over the field; what comes of it is the battery's: shells that
    // fall out of the sky, earth thrown up in columns, craters that glow and go out. The person gives the order and the guns
    // do the shooting, so the caster's own effects are tools and signals and the fire is where the guns are.
    // Here: what is seen round the caster (Cast) and the shell in flight (Shot). The great pieces, what stands up where a gun
    // is put (Later) and the blasts (Hit) are in SkillFx.New.Artillery.Grand.cs. The times are the motions'
    // (HeroArt.Skills.Artillery.cs).
    static partial class SkillFx
    {
        const FxRamp ArtyBrass = FxRamp.Brass, ArtyFire = FxRamp.Powder, ArtyIron = FxRamp.Steel, ArtySmoke = FxRamp.Smoke, ArtyDust = FxRamp.Dust;

        static partial void ArtilleryNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = skill == "siege_cannon" ? ArtillerySiege(c, t, o) : skill == "battery" ? ArtilleryBattery(c, t, o) : ArtilleryCast(skill, c, t, o); break;
                case FxProgram.Later: life = ArtilleryLater(skill, c, t, o); break;
                case FxProgram.Hit: life = ArtilleryHit(skill, c, t, o); break;
                case FxProgram.Shot: life = ArtilleryShot(skill, c, t, o); break;
            }
        }

        // ---- small things ----

        // Sparks a tool strikes off iron: short, bright, away from it and falling.
        static void ArtySparks(List<FxStamp> o, int count, float t, float from, float x, float y, float toward, float cone, float far, int seed)
        {
            Fly(o, FxShape.Streak, ArtyBrass, 7, 2, count, t, from, 0.15f, 2, far, seed, cx: x, cy: y, aimed: true, cone: cone, toward: toward);
            Fly(o, FxShape.Dot, ArtyFire, 1, 2, count, t, from, 0.36f, 2, far * 0.9f, seed + 5, 7, -9, x, y, false, cone * 1.3f, toward);
        }

        // Nuts and small gears flung off and falling back: the class's own rubble.
        static void ArtyNuts(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float far, int seed, int size = 16)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float own = life * (0.75f + 0.25f * Rnd(seed, i, 740)), u = (t - from) / own;
                if (u >= 1) continue;
                float a = (i + Rnd(seed, i, 741)) / count * 360, d = far * (0.5f + 0.5f * Rnd(seed, i, 742)) * Out(U(u, 0, 0.7f)), hop = u < 0.6f ? GunnerHump(u / 0.6f) * far * 0.45f : 5 * GunnerHump((u - 0.6f) / 0.4f);
                // Over the heads as they fly up, then down among the feet.
                ArtyPiece(o, SkillFxArt.ArtyGear, (int)(u * 30 + i) & 7, size + 8 * (i & 1), x + Cos(a) * d, y + Sin(a) * d * 0.7f + hop, 0, 1 - U(u, 0.8f, 1), 0, i % 3 == 0 ? 1 : 0, 0, u > 0.35f);
            }
        }

        // A jet of steam let out of a valve: one way, quick, thinning.
        static void ArtySteam(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float face, float far, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + life * 0.4f * i / count, u = (t - at) / (life * 0.6f);
                if (u < 0 || u >= 1) continue;
                float a = face + 24 * (Rnd(seed, i, 743) - 0.5f), d = far * Out(u);
                Put(o, FxShape.Smoke, FxRamp.Mist, 6 + (int)(4 * u), (int)(u * 3.9f), x + Cos(a) * d, y + Sin(a) * d + 5 * u, 0.75f * (1 - 0.6f * u));
            }
        }

        // The flare climbing off the pistol on a thread of smoke, and the star it leaves burning up there, dripping.
        static void ArtyFlare(List<FxStamp> o, float t, float from, float climb, float until, float x, float y, float tx, float ty, float size, int seed)
        {
            float age = t - from;
            if (age < 0 || t >= until) return;
            float u = Out(U(age, 0, climb)), px = x + (tx - x) * u, py = y + (ty - y) * u;
            for (int i = 0; i < 7; i++)
            {
                float v = i / 7f;
                if (v > u) break;
                float old = U(age - v * climb, 0, 0.85f);
                if (old < 1) Put(o, FxShape.Smoke, ArtySmoke, 6 + (i & 1) * 2, (int)(old * 3.9f), x + (tx - x) * v + 4 * old * (Rnd(seed, i, 744) - 0.3f), y + (ty - y) * v + 6 * old, 0.7f * (1 - 0.6f * old));
            }
            if (age < climb)
            {
                Aura(o, ArtyFire, 48, px, py, 0.9f);
                Put(o, FxShape.Glint, ArtyFire, 9, 1, px, py);
                return;
            }
            float burst = t - from - climb, left = U(until - t, 0, 0.3f), flick = 0.86f + 0.14f * Sin(t * 1900);
            Flare(o, ArtyFire, t, from + climb, 0.28f, size, tx, ty, seed);
            Aura(o, ArtyFire, size * 0.7f, tx, ty - 8 * burst, 0.85f * left * flick);
            Put(o, FxShape.Glint, ArtyFire, burst < 0.1f ? 19 : 13, 2, tx, ty - 8 * burst, left);
            // It drips as it burns.
            for (int i = 0; i < 6; i++)
            {
                float v = Frac(burst * 1.7f + i / 6f);
                Put(o, FxShape.Ember, ArtyFire, v < 0.5f ? 4 : 3, v < 0.6f ? 0 : 1, tx + (Rnd(seed, i, 745) - 0.5f) * (10 + 22 * v), ty - 8 * burst - 40 * v * v, (1 - v) * left, 90);
            }
        }

        // ---- the moment a skill is used ----

        static float ArtilleryCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 13, hy = Body + dy * 13;
            int seed = c.Seed;
            switch (skill)
            {
                case "gun_turret":
                {
                    // The kit slammed down, two pulls of the wrench with the gear under it going round a tooth at a time, a rap.
                    float turn = 4 * Out(U(t, 0.12f, 0.34f)) + 4 * Out(U(t, 0.36f, 0.58f)), gone = U(t, 0.68f, 0.95f), gx = dx * 16, gy = 2 + dy * 14;
                    Aura(o, ArtyBrass, 144, gx, gy, 0.75f * U(t, 0, 0.05f) * (1 - U(t, 0.5f, 0.95f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)turn & 7, 72 * (0.7f + 0.3f * Out(U(t, 0, 0.08f))), gx, gy, 0, 0.95f, gone);
                    ArtyPiece(o, SkillFxArt.ArtyGear, 7 - ((int)turn & 7), 40, gx + 44 * (dx >= 0 ? 1 : -1), gy - 18, 0, U(t, 0.05f, 0.1f), gone, 1);
                    Surge(o, ArtyDust, t, 0.05f, 0.36f, 52, gx, gy);
                    Roller(o, ArtyDust, 5, t, 0.05f, 0.45f, 10, 38, 40, seed, gx, gy, 0.7f);
                    FxLayers.Rubble(o, ArtyDust, 5, t, 0.05f, 34, seed, gx, gy);
                    for (int k = 0; k < 2; k++) ArtySparks(o, 7, t, 0.27f + 0.24f * k, hx, hy - 3, 90 - 50 * dx, 150, 38, seed + k);
                    ArtySteam(o, 5, t, 0.56f, 0.36f, hx, hy - 2, dx >= 0 ? 150 : 30, 26, seed);
                    if (In(t, 0.7f, 0.86f)) Put(o, FxShape.Glint, ArtyBrass, t < 0.76f ? 21 : 13, 2, hx, hy + 1);
                    Ring(o, ArtyBrass, t, 0.7f, 18, 2, cx: hx, cy: hy);
                    Quake(o, t, 0.05f, 0.06f);
                    return 0.95f;
                }
                case "shell_shot":
                {
                    // Heavier than any gun's: the blast goes out ahead and, off the brake, to both sides; the heels plough back.
                    Aura(o, ArtyFire, 208, hx, hy, 0.95f * (1 - U(t, 0.14f, 0.6f)), true);
                    ArtyBlastAt(o, t, 0.02f, 0.4f, 144, hx, hy, face, seed);
                    Surge(o, ArtyFire, t, 0.02f, 0.34f, 60, hx, hy - 4);
                    Surge(o, ArtyDust, t, 0.05f, 0.42f, 46);
                    Roller(o, ArtyDust, 6, t, 0.04f, 0.6f, 10, 44, 44, seed, 0, 0, 0.75f);
                    GunnerBanks(o, 5, t, 0.12f, 0.8f, dx * 52, Body + dy * 52, 34, 22, 72, seed, lit: true);
                    ArtySparks(o, 9, t, 0.02f, hx, hy, face, 80, 66, seed);
                    FxLayers.Embers(o, ArtyFire, 9, t, 0.02f, 72, seed, hx, hy, 60, face, 0.45f);
                    FxLayers.Rubble(o, ArtyDust, 5, t, 0.04f, 40, seed + 3, -dx * 8, -dy * 8);
                    // The spent case, dropped out of the breech and rolling: brass as long as a forearm.
                    ArtyCase(o, t, 0.2f, 0.95f, 24, -dx * 4, Body, (dx >= 0 ? -1 : 1) * 24, -7);
                    Quake(o, t, 0.02f, 0.12f);
                    return 0.95f;
                }
                case "mortar_turret":
                {
                    // The base plate down and stamped in, a bomb let fall down the tube, and the tube coughs straight up.
                    float px = dx * 16, py = dy * 13, gone = U(t, 0.7f, 1f);
                    Aura(o, ArtyFire, 176, px, py + 10, 0.8f * U(t, 0, 0.05f) * (1 - U(t, 0.6f, 1f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(8 * Out(U(t, 0.05f, 0.3f))) & 7, 88, px, py, 0, 0.95f, gone, 2);
                    Surge(o, ArtyDust, t, 0.05f, 0.34f, 44, px, py);
                    Surge(o, ArtyDust, t, 0.29f, 0.42f, 68, px, py);
                    Roller(o, ArtyDust, 6, t, 0.29f, 0.55f, 14, 52, 48, seed, px, py, 0.75f);
                    FxLayers.Splits(o, ArtyBrass, 6, t, 0.29f, 1f, 52, seed, px, py);
                    FxLayers.Rubble(o, ArtyDust, 6, t, 0.29f, 44, seed, px, py);
                    if (In(t, 0.32f, 0.47f))
                    {
                        float u = U(t, 0.32f, 0.47f);
                        ArtyPiece(o, SkillFxArt.ArtyShell, 0, 40, px, py + 74 - 50 * u * u, -90, 1, 0, 1, 0, false);
                    }
                    ArtyBlastAt(o, t, 0.47f, 0.34f, 112, px, py + 14, 90, seed, 0.95f, false);
                    ArtySparks(o, 8, t, 0.47f, px, py + 18, 90, 90, 60, seed);
                    GunnerBanks(o, 3, t, 0.5f, 0.55f, px, py + 60, 16, 12, 48, seed, 26, 0.7f, true, false);
                    Quake(o, t, 0.29f, 0.06f);
                    Quake(o, t, 0.47f, 0.08f);
                    return 1f;
                }
                case "move_turrets":
                {
                    // A crane's hook swung right round overhead on its chain, and let go the way the battery is to fly.
                    const float thrown = 0.31f;
                    float r = 34;
                    Aura(o, ArtyBrass, 176, 0, 26, 0.75f * U(t, 0, 0.06f) * (1 - U(t, 0.55f, 0.95f)), true);
                    if (t < thrown + 0.3f) Put(o, FxShape.Broken, ArtyBrass, SkillFxArt.Even(2 * r + 10), SkillFxArt.BrokenFrame(2, 5, (int)(t * 40) & 7), 0, 30, 0.9f * (1 - U(t, thrown, thrown + 0.3f)));
                    if (t < thrown)
                    {
                        float a = face - 400 * (1 - U(t, 0, thrown));
                        ArtyPiece(o, SkillFxArt.ArtyHook, 0, 88, Cos(a) * r, 30 + Sin(a) * r * 0.55f - 14, 0, 1, 0, 0, 0, Sin(a) > 0);
                        for (int i = 1; i < 6; i++)
                        {
                            float b = a - 16 * i;
                            Put(o, FxShape.Streak, ArtyBrass, 12, i < 3 ? 2 : 1, Cos(b) * r, 30 + Sin(b) * r * 0.55f, 1 - i / 6f, b - 90);
                        }
                    }
                    else
                    {
                        float u = Out(U(t, thrown, thrown + 0.28f)), far = 26 + 92 * u, up = 30 + 26 * GunnerHump(u);
                        ArtyPiece(o, SkillFxArt.ArtyHook, 0, 112, dx * far, up + dy * far, face * 0.12f, 1, U(t, thrown + 0.24f, 0.95f), 0, 0, false);
                        for (int i = 1; i < 9; i++)
                        {
                            float v = i / 9f, d = far * v;
                            if (t < 0.8f) Put(o, FxShape.Edge, ArtyBrass, 6, 2, dx * d, Body + 18 + (up - 26) * v + dy * d + 10 * GunnerHump(v), 1 - U(t, 0.6f, 0.8f));
                        }
                    }
                    // Three chevrons on the floor, one after another: go there.
                    for (int k = 0; k < 3; k++)
                    {
                        float at = thrown + 0.07f * k, d = 40 + 34 * k;
                        if (!In(t, at, at + 0.42f)) continue;
                        float u = (t - at) / 0.42f;
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Streak, ArtyBrass, 26, 3, dx * d - Cos(face + 40 * side) * 10, dy * d - Sin(face + 40 * side) * 10, 1 - u * u, face + 40 * side, true);
                    }
                    Surge(o, ArtyDust, t, 0.02f, 0.34f, 42);
                    Surge(o, ArtyBrass, t, thrown, 0.42f, 84);
                    Roller(o, ArtyDust, 6, t, thrown, 0.6f, 12, 58, 48, seed, 0, 0, 0.7f);
                    ArtySparks(o, 9, t, thrown, dx * 10, Body + 14, face, 90, 60, seed);
                    ArtyNuts(o, 3, t, thrown, 0.6f, 0, Body + 8, 44, seed);
                    Quake(o, t, thrown, 0.08f);
                    return 1f;
                }
                case "scatter_turret":
                {
                    // Kicked down and struck once with a wrench as big as the blow feels: the whole floor rings.
                    const float blow = 0.295f;
                    float px = dx * 16, py = dy * 13;
                    Night(o, FxRamp.Night, t, 0, 0.08f, 0.6f, 0.4f, 0.5f);
                    Aura(o, ArtyFire, 272, px, py + 10, U(t, 0, 0.06f) * (1 - U(t, 0.6f, 1.15f)), true);
                    float lean = dx >= 0 ? 1 : -1, swing = t < blow ? 118 - 96 * (float)Math.Pow(U(t, 0.12f, blow), 3) : 22 + 10 * (float)(Math.Exp(-(t - blow) * 11) * Math.Sin((t - blow) * 46));
                    if (t > 0.06f && t < 1.05f)
                    {
                        float a = lean > 0 ? swing : 180 - swing;
                        ArtyPiece(o, SkillFxArt.ArtyWrench, 0, 192, px - lean * 74 + Cos(a) * 80, py + 4 + Sin(a) * 80, a, U(t, 0.06f, 0.12f), U(t, 0.62f, 1.05f), 0, GunnerFar, true, ArtyIron);
                    }
                    if (In(t, 0.18f, blow + 0.04f)) Sweep(o, ArtyBrass, t, 0.18f, blow - 0.14f, 150, 100, px - lean * 74, py + 4, lean > 0 ? 70 : 110, lean > 0, 0.8f);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(20 * Out(U(t, blow, 1f))) & 7, 128, px, py, 0, U(t, 0.05f, 0.1f), U(t, 0.75f, 1.15f), 1, 0, true, ArtyBrass);
                    Surge(o, ArtyDust, t, 0.05f, 0.34f, 52, px, py);
                    Surge(o, ArtyBrass, t, blow, 0.5f, 136, px, py);
                    Flare(o, ArtyFire, t, blow, 0.24f, 160, px, py + 10, seed);
                    Tide(o, ArtyBrass, t, blow, 0.5f, 0.3f);
                    Roller(o, ArtyDust, 8, t, blow, 0.75f, 24, 104, 80, seed, px, py, 0.8f);
                    FxLayers.Splits(o, ArtyFire, 7, t, blow, 1.15f, 84, seed, px, py);
                    ArtySparks(o, 13, t, blow, px, py + 12, 90, 200, 84, seed);
                    ArtyNuts(o, 4, t, blow, 0.75f, px, py + 8, 70, seed, 24);
                    FxLayers.Rubble(o, ArtyDust, 6, t, blow, 66, seed, px, py);
                    Quake(o, t, blow, 0.16f);
                    return 1.15f;
                }
                case "focus_fire":
                {
                    // A flare up over everyone and the laying table turned out under the feet: the arm comes down, that one.
                    const float chop = 0.45f;
                    Night(o, FxRamp.Night, t, 0, 0.1f, 0.85f, 0.45f, 0.6f);
                    Aura(o, ArtyFire, 304, 0, 40, 0.9f * U(t, 0, 0.08f) * (1 - U(t, 0.8f, 1.3f)), true);
                    int laid = t < 0.05f ? 0 : t < 0.1f ? 1 : t < 0.15f ? 2 : t < 0.2f ? 3 : t < 0.25f ? 4 : 5;
                    ArtyPiece(o, SkillFxArt.ArtyTable, laid, 240, 0, 0, face * U(t, 0.2f, chop), 0.95f, U(t, 0.85f, 1.3f));
                    ArtyFlare(o, t, 0.03f, 0.27f, 1.3f, dx * 5, Body + 12, 6 * dx, 96, 208, seed);
                    Tide(o, ArtyFire, t, 0.3f, 0.7f, 0.3f);
                    // The order runs out along the table's own line.
                    for (int i = 0; i < 6; i++)
                    {
                        float at = chop + 0.03f * i, d = 34 + 24 * i;
                        if (!In(t, at, at + 0.38f)) continue;
                        float u = (t - at) / 0.38f;
                        Put(o, FxShape.Streak, ArtyFire, 30 - 2 * i, 3, dx * d, dy * d + 2, 1 - u * u, face, true);
                    }
                    if (In(t, chop, chop + 0.2f)) Slash(o, ArtyFire, t, chop, 0.2f, 60, 6, dx * 16, Body + 4 + dy * 16, face - 62 * (dx >= 0 ? 1 : -1), 0.9f);
                    Surge(o, ArtyBrass, t, chop, 0.5f, 148);
                    if (c.Mark == 1)
                    {
                        // 무너지는 방어: the order splits the floor the way it is given.
                        FxLayers.Splits(o, ArtyFire, 5, t, chop, 1.3f, 60, seed, dx * 60, dy * 60);
                        FxLayers.Splits(o, ArtyFire, 6, t, chop + 0.06f, 1.3f, 84, seed + 1, dx * 112, dy * 112);
                        FxLayers.Rubble(o, ArtyDust, 7, t, chop, 96, seed, dx * 80, dy * 80);
                    }
                    else if (c.Mark == 2)
                        // 이어 겨누기: three rings down the line, one linked to the next.
                        for (int i = 0; i < 3; i++)
                        {
                            float at = chop + 0.07f * i, d = 52 + 48 * i, u = U(t, at, at + 0.12f), away = 1 - U(t, 1f, 1.3f);
                            if (u <= 0) continue;
                            ArtyPiece(o, SkillFxArt.ArtyTable, 5, 64, dx * d, dy * d, 90 * u + 40 * t, away, U(t, 0.95f, 1.3f));
                            for (int k = 0; k < 3; k++) Put(o, FxShape.Streak, k % 2 == 0 ? ArtyIron : ArtyBrass, 15, 5, dx * (d - 34 + 11 * k), dy * (d - 34 + 11 * k) + 2, away * u, face, true);
                        }
                    Surge(o, ArtySmoke, t, 0.03f, 0.4f, 60, 0, 0, true, 0.7f);
                    Roller(o, ArtySmoke, 6, t, chop, 0.7f, 30, 96, 72, seed, 0, 0, 0.65f);
                    Drift(o, ArtyFire, SkillFxArt.Falling, t, 0.32f, 1.3f, 256, -46, 0, 70, 0.95f);
                    ArtySparks(o, 6, t, 0.03f, dx * 5, Body + 14, 90, 60, 40, seed);
                    Quake(o, t, chop, 0.08f);
                    return 1.3f;
                }
                case "ammo_crate":
                {
                    // The lid heaved up on a chest that could arm a fort: its light, and shells standing up out of it.
                    const float lid = 0.38f;
                    float back = dx >= 0 ? -1 : 1, gone = U(t, 0.95f, 1.35f);
                    Night(o, FxRamp.Night, t, 0, 0.1f, 0.8f, 0.5f, 0.55f);
                    Aura(o, ArtyBrass, 272, 0, 26, 0.95f * U(t, 0, 0.08f) * (1 - U(t, 0.8f, 1.35f)), true);
                    int open = t < 0.24f ? 0 : t < 0.31f ? 1 : t < lid ? 2 : 3;
                    float drop = 60 * (1 - U(t, 0, 0.05f)) * (1 - U(t, 0, 0.05f)), jolt = t > lid ? 5 * (float)(Math.Exp(-(t - lid) * 12) * Math.Sin((t - lid) * 44)) : 0;
                    ArtyPiece(o, SkillFxArt.ArtyChest, open, 192, back * 4, 44 + drop + jolt, 0, 1, gone, c.Mark == 1 ? 1 : 0, t < lid ? GunnerFar : 0);
                    Column(o, ArtyBrass, t, lid, 1.2f, back * 4, 34, 104, 132, 0.75f, true);
                    for (int i = 0; i < 6; i++)
                    {
                        // Each shell out in its own arc and stood on its base round the ring.
                        float at = lid + 0.04f * i, a = i * 60 + 30, u = U(t, at, at + 0.34f), left = U(t, 1f, 1.35f);
                        if (u <= 0) continue;
                        float x = Cos(a) * 92 * u, y = 40 * (1 - u) + Sin(a) * 62 * u + 60 * GunnerHump(u);
                        ArtyPiece(o, SkillFxArt.ArtyShell, 0, 44, x, y + 12, 90 + (1 - u) * (a > 90 && a < 270 ? 70 : -70), 1, left, 0, 0, Sin(a) > 0, ArtyBrass);
                        Surge(o, ArtyDust, t, at + 0.34f, 0.24f, 18, Cos(a) * 92, Sin(a) * 62);
                    }
                    Surge(o, ArtyDust, t, 0.05f, 0.45f, 96);
                    Surge(o, ArtyBrass, t, lid, 0.6f, 150);
                    Blaze(o, ArtyBrass, t, lid, 0.2f, 2);
                    Tide(o, ArtyBrass, t, lid + FlashLife, 0.6f, 0.3f);
                    Roller(o, ArtyDust, 8, t, 0.05f, 0.7f, 40, 112, 80, seed, 0, 0, 0.8f);
                    Drift(o, ArtyBrass, SkillFxArt.Motes, t, lid, 1.35f, 256, 50, 0, 40, 0.95f);
                    ArtySparks(o, 8, t, lid, 0, 48, 90, 140, 70, seed);
                    Quake(o, t, 0.05f, 0.14f);
                    Quake(o, t, lid, 0.08f);
                    return 1.35f;
                }
                case "bunker_field":
                {
                    // A wrench as tall as a tower driven into the ground, the great gear below it going round, and all the
                    // iron there is heaving up out of the floor.
                    const float drive = 0.05f, locked = 0.47f;
                    float gone = U(t, 1.05f, 1.5f), turn = 26 * Out(U(t, drive, locked + 0.1f));
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.95f, 0.5f, 0.68f);
                    Aura(o, ArtyBrass, 304, 0, 20, 0.95f * U(t, 0, 0.05f) * (1 - U(t, 0.9f, 1.5f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)turn & 7, 256, 0, 0, 0, 0.95f * U(t, 0.02f, 0.08f), gone, 1, 0, true);
                    for (int side = -1; side <= 1; side += 2) ArtyPiece(o, SkillFxArt.ArtyGear, 7 - ((int)(turn * 2) & 7), 112, side * 156, -34 + 30 * (side > 0 ? 1 : 0), 0, U(t, 0.1f, 0.16f), gone, 0, 0, true);
                    float fall = 110 * (1 - U(t, 0, drive)), shake = 4 * (float)(Math.Exp(-(t - drive) * 9) * Math.Sin((t - drive) * 60));
                    ArtyPiece(o, SkillFxArt.ArtyWrench, 0, 208, t > drive ? shake : 0, 100 + fall, -90, 1, gone, 0, GunnerFar, true, ArtyIron);
                    Surge(o, ArtyDust, t, drive, 0.5f, 132);
                    Surge(o, ArtyBrass, t, locked, 0.55f, 190);
                    Flare(o, ArtyFire, t, drive, 0.26f, 224, 0, 10, seed, 1, true);
                    Blaze(o, ArtyBrass, t, drive, 0.2f, 2);
                    Tide(o, ArtyBrass, t, locked, 0.6f, 0.34f);
                    Roller(o, ArtyDust, 9, t, drive, 0.9f, 50, 150, 96, seed);
                    FxLayers.Splits(o, ArtyFire, 8, t, drive, 1.4f, 128, seed);
                    ArtySparks(o, 12, t, drive, 0, 14, 90, 180, 96, seed);
                    ArtySparks(o, 12, t, locked, 0, 6, 90, 300, 120, seed + 9);
                    ArtyNuts(o, 5, t, drive, 0.9f, 0, 10, 110, seed, 24);
                    for (int side = -1; side <= 1; side += 2) ArtySteam(o, 5, t, locked, 0.6f, side * 30, 8, side > 0 ? 30 : 150, 60, seed + side);
                    Drift(o, ArtyBrass, SkillFxArt.Shards, t, 0.3f, 1.5f, 224, 50, 0, 40, 0.9f);
                    Quake(o, t, drive, 0.2f, 0.1f);
                    Quake(o, t, locked, 0.12f);
                    return 1.5f;
                }
                case "gunnery":
                {
                    // Full: the needle of a pressure gauge runs round to its stop and the valve lifts.
                    const float full = 0.26f;
                    float y = 40 + 3 * Out(U(t, 0, 0.2f)), gone = U(t, 0.5f, 0.72f);
                    Aura(o, ArtyBrass, 96, 0, y, 0.85f * U(t, 0, 0.05f) * (1 - U(t, 0.45f, 0.72f)));
                    ArtyPiece(o, SkillFxArt.ArtyGauge, t < full ? (int)(6.9f * Out(U(t, 0, full))) : t < 0.5f ? 7 : 6, t < 0.05f ? 32 : 40, 0, y + (t > full ? 2 * Sin((t - full) * 4200) * (1 - U(t, full, 0.45f)) : 0), 0, 1, gone, 0, 0, false);
                    Ring(o, ArtyBrass, t, full, 26, 2, cx: 0, cy: y);
                    Surge(o, ArtyBrass, t, full, 0.36f, 34);
                    for (int side = -1; side <= 1; side += 2) ArtySteam(o, 4, t, full, 0.4f, side * 20, y, side > 0 ? 20 : 160, 22, seed + side);
                    ArtySparks(o, 8, t, full, 0, y + 14, 90, 160, 34, seed);
                    ArtyNuts(o, 3, t, full, 0.44f, 0, y - 6, 26, seed, 12);
                    return 0.72f;
                }
                case "detonate":
                {
                    // The plunger, tall as two, driven down; and fire runs out along the wires to every gun there is.
                    const float push = 0.045f;
                    float gone = U(t, 0.8f, 1.25f);
                    Night(o, FxRamp.Night, t, 0, 0.04f, 0.8f, 0.5f, 0.72f);
                    Aura(o, ArtyFire, 232, 0, 24, U(t, 0, 0.04f) * (1 - U(t, 0.6f, 1.25f)), true);
                    int down = t < 0.015f ? 0 : t < 0.03f ? 1 : t < push ? 2 : 3;
                    ArtyPiece(o, SkillFxArt.ArtyPlunger, down, 176, 0, 66 + (t > push ? 5 * (float)(Math.Exp(-(t - push) * 12) * Math.Sin((t - push) * 50)) : 0), 0, 1, gone, 0, t > 0.3f ? GunnerFar : 0, true, ArtyFire);
                    if (c.Points != null)
                        for (int i = 0; i + 1 < c.Points.Length; i += 2)
                        {
                            float x = c.Points[i], y = c.Points[i + 1];
                            if (t < 0.34f) Zap(o, t, 0, 4, x, y, seed + i, true, 1 - U(t, 0.2f, 0.34f), ArtyFire, true);
                            // The wire's own scorch, left smoking.
                            for (int k = 1; k < 6; k++)
                            {
                                float v = k / 6f, u = U(t, 0.12f + 0.03f * k, 0.95f);
                                if (u > 0 && u < 1) Put(o, FxShape.Smoke, ArtySmoke, 8, (int)(u * 3.9f), x * v, 4 + (y - 4) * v + 12 * u, 0.7f * (1 - u));
                            }
                        }
                    else
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 60 + 20;
                            if (t < 0.3f) Zap(o, t, 0, 4, Cos(a) * 120, Sin(a) * 84, seed + i, true, 1 - U(t, 0.16f, 0.3f), ArtyFire, i % 2 == 0);
                        }
                    Surge(o, ArtyFire, t, push, 0.5f, 112);
                    Surge(o, ArtyDust, t, push, 0.5f, 72);
                    Blaze(o, ArtyFire, t, push, 0.24f, 2);
                    Roller(o, ArtySmoke, 8, t, push, 0.9f, 36, 124, 80, seed, 0, 0, 0.75f);
                    ArtySparks(o, 14, t, push, 0, 12, 90, 320, 88, seed);
                    ArtyNuts(o, 4, t, push, 0.8f, 0, 16, 76, seed, 24);
                    Drift(o, ArtyFire, SkillFxArt.Motes, t, 0.2f, 1.25f, 192, 56, 0, 34, 0.9f);
                    Quake(o, t, push, 0.2f, 0.12f);
                    return 1.25f;
                }
                case "fire_mission":
                {
                    // The flare hangs over the field; two siege guns out behind, great as houses, wait for the arm to fall.
                    const float order = 0.71f;
                    float gone = U(t, 1.3f, 1.75f);
                    Night(o, FxRamp.Night, t, 0, 0.12f, 1.2f, 0.5f, 0.74f);
                    Aura(o, ArtyFire, 304, 0, 60, 0.9f * U(t, 0, 0.1f) * (1 - U(t, 1.1f, 1.75f)), true);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float fires = order + (side > 0 ? 0.13f : 0), rise = Out(U(t, 0.14f, 0.42f)), kick = t > fires ? 12 * (float)Math.Exp(-(t - fires) * 6) : 0;
                        int step = t < fires - 0.12f ? 4 : t < fires ? 5 : t < fires + 0.14f ? 6 : 7;
                        float gx = side * (112 + kick), gy = 34 - 40 * (1 - rise) - kick * 0.4f;
                        if (rise > 0) ArtyPiece(o, SkillFxArt.ArtySiege, step, 208, gx, gy, 0, rise, gone, side > 0 ? 0 : 1, t < fires ? GunnerShade : t < fires + 0.14f ? 0 : GunnerDeep, true, ArtyIron);
                        ArtyBlastAt(o, t, fires, 0.42f, 176, side * 200, 84, side > 0 ? 27 : 153, seed + side);
                        Surge(o, ArtyDust, t, fires, 0.45f, 76, side * 112, -20);
                    }
                    ArtyFlare(o, t, 0.035f, 0.32f, 1.7f, dx * 5, Body + 12, 0, 118, 224, seed);
                    Tide(o, ArtyFire, t, 0.36f, 0.34f, 0.26f);
                    Tide(o, ArtyFire, t, order + FlashLife, 0.6f, 0.34f);
                    Blaze(o, ArtyFire, t, order, 0.24f, 2);
                    Surge(o, ArtyFire, t, order, 0.55f, 120);
                    GunnerBanks(o, 5, t, order + 0.1f, 0.9f, 0, 50, 170, 34, 112, seed, 26, 0.8f, true);
                    for (int i = 0; i < 6; i++)
                    {
                        // Shells already on their way up and over.
                        float at = order + 0.03f + 0.045f * i, u = U(t, at, at + 0.3f);
                        if (u <= 0 || u >= 1) continue;
                        float side = i % 2 == 0 ? -1 : 1, a = side > 0 ? 34 : 146;
                        Put(o, FxShape.Streak, ArtyFire, 30, 3, side * 200 + Cos(a) * 130 * u, 90 + Sin(a) * 150 * u, 1 - u * u, a);
                    }
                    Drift(o, ArtyFire, SkillFxArt.Falling, t, 0.4f, 1.75f, 224, -56, 0, 84, 0.95f);
                    Quake(o, t, order, 0.2f, 0.1f);
                    Quake(o, t, order + 0.13f, 0.18f, 0.1f);
                    return 1.75f;
                }
            }
            return -1;
        }

        // ---- a shell on its way ----

        static float ArtilleryShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            switch (skill)
            {
                case "gun_turret":
                case "battery":
                {
                    // A turret's round: a short thick bolt of hot iron, its wake, a grain or two of powder.
                    // It leaves the muzzle, which stands higher than the line it flies on.
                    bool small = skill == "battery";
                    float up = (small ? 8 : 11) * (1 - U(t, 0, 0.2f));
                    Aura(o, ArtyFire, small ? 16 : 32, 0, up, 0.75f);
                    for (int i = 0; i < 3; i++) Put(o, FxShape.Streak, ArtyFire, (small ? 8 : 12) - 2 * i, 3 - i, -dx * (3 + 5 * i), up - dy * (3 + 5 * i), 0.95f - 0.28f * i, face);
                    Put(o, FxShape.Dot, ArtyBrass, small ? 2 : 3, 3, dx * 2, up + dy * 2);
                    return 9;
                }
                case "shell_shot":
                {
                    // The shell itself, spinning on its nose, fire at its tail and smoke hung all along behind it; where it
                    // is going to burst, a ring of teeth on the floor.
                    Aura(o, ArtyFire, 64, -dx * 4, -dy * 4, 0.9f);
                    float back = Math.Min(64, 256 * t);
                    for (int i = 0; i < 6; i++)
                    {
                        float v = (i + Frac(t * 9)) / 6, d = 10 + back * v;
                        Put(o, FxShape.Smoke, ArtySmoke, 7 + (int)(4 * v), (int)(v * 3.9f), -dx * d + 3 * (Rnd(c.Seed, i, 746) - 0.5f), -dy * d + 5 * v, 0.75f * (1 - 0.7f * v));
                    }
                    for (int i = 0; i < 3; i++) Put(o, FxShape.Streak, ArtyFire, 18 - 4 * i, 3, -dx * (12 + 7 * i), -dy * (12 + 7 * i), 0.95f - 0.25f * i, face);
                    ArtyPiece(o, SkillFxArt.ArtyShell, 1, 32, 0, 0, face, 1, 0, 0, 0, false, ArtyBrass);
                    if (c.Mark > 0) ArtyAim(o, t, c.MarkX, c.MarkY, c.Mark, 0.8f);
                    return 9;
                }
            }
            return -1;
        }

        // Where a shell will land: a toothed ring going round and four ticks closing on the middle.
        static void ArtyAim(List<FxStamp> o, float t, float x, float y, float R, float alpha)
        {
            Put(o, FxShape.Broken, ArtyBrass, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(2, 8, (int)(t * 12) & 7), x, y, alpha, 0, true);
            for (int i = 0; i < 4; i++)
            {
                float a = 45 + 90 * i, d = R * (0.95f - 0.35f * Frac(t * 2.5f));
                Put(o, FxShape.Streak, ArtyBrass, 7, 2, x + Cos(a) * d, y + Sin(a) * d, alpha, a + 180, true);
            }
        }
    }
}
