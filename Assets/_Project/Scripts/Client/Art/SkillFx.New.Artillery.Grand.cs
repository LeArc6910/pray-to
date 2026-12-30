using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The artillerist's great pieces (Docs/PlayerMotion.md 4): what the floor does where a gun is put up or a skill is laid
    // over it (Later), what every shell of the battery does where it comes down (Hit), and the two ultimates, a siege gun as
    // big as a house bolted together blow by blow, and a battery unfolded to the four corners and fired all at once.
    static partial class SkillFx
    {
        // One of the class's great shapes (SkillFxArt.New.Artillery.cs), breaking up as it goes.
        static void ArtyPiece(List<FxStamp> o, int kind, int step, float size, float x, float y, float angle = 0, float alpha = 1, float gone = 0, int fill = 0, uint tint = 0, bool ground = true, FxRamp? ramp = null)
        {
            if (gone >= 1 || alpha <= 0) return;
            int worn = gone <= 0 ? 0 : 1 + (int)(2.9f * gone);
            Put(o, FxShape.OfArtillery, ramp ?? ArtyRamp(kind), SkillFxArt.Wide(size), SkillFxArt.ArtyFrame(kind, step, fill, worn), x, y, alpha * (1 - 0.4f * gone), angle, ground, tint);
        }

        static FxRamp ArtyRamp(int kind) => kind switch
        {
            SkillFxArt.ArtySiege or SkillFxArt.ArtyGun or SkillFxArt.ArtyPlate or SkillFxArt.ArtyMortar or SkillFxArt.ArtyTent => FxRamp.Steel,
            SkillFxArt.ArtyBlast or SkillFxArt.ArtyFountain or SkillFxArt.ArtyCrater or SkillFxArt.ArtyFan => FxRamp.Powder,
            _ => FxRamp.Brass,
        };

        // The three-way blast out of a muzzle brake, its root at the muzzle.
        static void ArtyBlastAt(List<FxStamp> o, float t, float from, float life, float size, float x, float y, float face, int seed, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int step = u < 0.12f ? 0 : u < 0.3f ? 1 : u < 0.52f ? 2 : u < 0.76f ? 3 : 4;
            size = SkillFxArt.Wide(size);
            ArtyPiece(o, SkillFxArt.ArtyBlast, step, size, x + Cos(face) * size / 2, y + Sin(face) * size / 2, face, alpha * (1 - 0.35f * U(u, 0.76f, 1)), 0, seed & 1, 0, ground || step > 1);
        }

        // Earth (or all fire) thrown up in a column from a spot on the floor.
        static void ArtyFountainAt(List<FxStamp> o, float t, float from, float life, float size, float x, float y, int fill = 0, FxRamp ramp = FxRamp.Powder, float alpha = 1, bool ground = false)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int step = u < 0.07f ? 0 : u < 0.18f ? 1 : u < 0.36f ? 2 : u < 0.57f ? 3 : u < 0.78f ? 4 : 5;
            size = SkillFxArt.Wide(size);
            // (Its flash is over all; the earth and smoke after it hang behind whoever stands there.)
            ArtyPiece(o, SkillFxArt.ArtyFountain, step, size, x, y + 0.3f * size, 0, alpha * (1 - 0.4f * U(u, 0.8f, 1)), 0, fill, 0, ground || step > 1, ramp);
        }

        // The hole it leaves: white hot, then red, then cold, then gone.
        static void ArtyCraterAt(List<FxStamp> o, float t, float from, float until, float size, float x, float y, int fill = 0, FxRamp ramp = FxRamp.Powder)
        {
            if (!In(t, from, until)) return;
            float u = (t - from) / (until - from);
            ArtyPiece(o, SkillFxArt.ArtyCrater, u < 0.14f ? 0 : u < 0.34f ? 1 : u < 0.6f ? 2 : 3, size, x, y, 0, 1 - U(u, 0.72f, 1), 0, fill, 0, true, ramp);
        }

        // A spent case hopping away over the floor, brass and as long as a forearm.
        static void ArtyCase(List<FxStamp> o, float t, float from, float until, float size, float x, float y, float toX, float toY)
        {
            if (!In(t, from, until)) return;
            float u = U(t, from, from + 0.34f), roll = U(t, from + 0.34f, until), px = x + (toX - x) * (0.8f * u + 0.2f * Out(roll));
            float py = y + (toY - y) * u + (u < 1 ? 16 * GunnerHump(u) : 4 * GunnerHump(U(roll, 0, 0.3f)));
            ArtyPiece(o, SkillFxArt.ArtyShell, 0, size, px, py, 420 * u + 60 * Out(roll), 1 - U(t, until - 0.2f, until), 0, 0, 0, false);
        }

        // ---- where a gun goes up, or a skill is laid over the floor ----

        // Mark: the gun's look (TurretArt), the forks. Dir: the way it faces.
        static float ArtilleryLater(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed, look = (int)c.Mark;
            switch (skill)
            {
                case "gun_turret":
                {
                    // It drops on its turntable, the ring under it bites round and four bolts are struck home.
                    float gone = U(t, 0.55f, 0.85f);
                    Aura(o, ArtyBrass, 160, 0, 4, 1f * (1 - U(t, 0.3f, 0.85f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(9 * Out(U(t, 0.04f, 0.5f))) & 7, 80, 0, 0, 0, 0.95f, gone, 2);
                    if (look == TurretArt.Twin) for (int side = -1; side <= 1; side += 2) ArtyPiece(o, SkillFxArt.ArtyGear, (int)(14 * Out(U(t, 0.1f, 0.5f))) & 7, 32, -dy * 34 * side, dx * 26 * side, 0, U(t, 0.08f, 0.14f), gone);
                    if (look == TurretArt.Long)
                        for (int i = 0; i < 5; i++)
                            if (In(t, 0.1f + 0.04f * i, 0.5f + 0.04f * i)) Put(o, FxShape.Edge, ArtyBrass, 9, 2, dx * (44 + 14 * i), dy * (44 + 14 * i), 1 - U(t, 0.3f + 0.04f * i, 0.5f + 0.04f * i), face, true);
                    for (int i = 0; i < 4; i++)
                    {
                        float at = 0.12f + 0.06f * i, a = 45 + 90 * i, x = Cos(a) * 27, y = Sin(a) * 19;
                        if (In(t, at, at + 0.14f)) Put(o, FxShape.Glint, ArtyBrass, t < at + 0.05f ? 15 : 9, 2, x, y);
                        ArtySparks(o, 3, t, at, x, y, a, 90, 18, seed + i);
                    }
                    // The last bolt: it stands.
                    Flare(o, ArtyBrass, t, 0.3f, 0.26f, 176, 0, 8, seed, 1, true);
                    Surge(o, ArtyBrass, t, 0.3f, 0.4f, 60);
                    Surge(o, ArtyDust, t, 0.05f, 0.36f, 44);
                    Roller(o, ArtyDust, 5, t, 0.05f, 0.5f, 10, 40, 40, seed, 0, 0, 0.75f);
                    FxLayers.Rubble(o, ArtyDust, 5, t, 0.05f, 32, seed, 0, 0);
                    ArtySteam(o, 4, t, 0.3f, 0.4f, -dx * 10, 8, dx >= 0 ? 140 : 40, 24, seed);
                    return 0.85f;
                }
                case "mortar_turret":
                {
                    // Heavier: the plate bites into the ground and cracks it; the burning kind already smoulders.
                    float gone = U(t, 0.65f, 1f);
                    var hot = look == TurretArt.Charged ? ArtyFire : ArtyBrass;
                    Aura(o, hot, 144, 0, 6, 0.8f * (1 - U(t, 0.35f, 1f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(6 * Out(U(t, 0.04f, 0.4f))) & 7, look == TurretArt.Twin ? 112 : 96, 0, 0, 0, 0.95f, gone, 1);
                    Surge(o, ArtyDust, t, 0.05f, 0.42f, 58);
                    Surge(o, hot, t, 0.05f, 0.34f, 44);
                    FxLayers.Splits(o, hot, look == TurretArt.Twin ? 8 : 6, t, 0.05f, 0.95f, 50, seed, 0, 0);
                    Roller(o, ArtyDust, 6, t, 0.05f, 0.6f, 12, 50, 48, seed, 0, 0, 0.8f);
                    FxLayers.Rubble(o, ArtyDust, 7, t, 0.05f, 44, seed, 0, 0);
                    ArtySparks(o, 7, t, 0.05f, 0, 4, 90, 220, 40, seed);
                    if (look == TurretArt.Charged) Flames(o, 6, t, 0.08f, 0.95f, 34, seed);
                    return 1f;
                }
                case "scatter_turret":
                {
                    // It is kicked open and tries its whole fan once on the air: this much of the floor is taken.
                    var ramp = look == TurretArt.Charged ? FxRamp.Cold : ArtyFire;
                    float gone = U(t, 0.8f, 1.15f), at = 0.18f;
                    bool wide = look == TurretArt.Twin || look == TurretArt.Long;
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.55f, 0.4f, 0.42f);
                    Aura(o, ramp, 232, dx * 40, dy * 40, 0.9f * (1 - U(t, 0.4f, 1.15f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(12 * Out(U(t, 0.04f, 0.5f))) & 7, 104, 0, 0, 0, 0.95f, gone);
                    if (In(t, at, at + 0.42f))
                    {
                        float u = (t - at) / 0.42f;
                        ArtyPiece(o, SkillFxArt.ArtyFan, (int)(4.9f * u), 144, dx * 72, dy * 72, face, 1 - 0.3f * u, 0, look == TurretArt.Charged ? 2 : wide ? 1 : 0, 0, true, ramp);
                    }
                    Surge(o, ramp, t, at, 0.5f, 120, dx * 30, dy * 30);
                    Surge(o, ArtyDust, t, 0.05f, 0.4f, 56);
                    Tide(o, ramp, t, at, 0.5f, 0.28f);
                    Roller(o, ArtyDust, 7, t, 0.05f, 0.7f, 16, 72, 64, seed, 0, 0, 0.8f);
                    GunnerBanks(o, 5, t, at + 0.1f, 0.8f, dx * 72, dy * 72, 44, 30, 80, seed, 18, 0.75f, true);
                    ArtySparks(o, 10, t, at, dx * 10, 6 + dy * 10, face, wide ? 130 : 80, 80, seed);
                    ArtyNuts(o, 4, t, 0.05f, 0.7f, 0, 4, 52, seed);
                    return 1.15f;
                }
                case "focus_fire":
                {
                    // Round the one that was named the table draws in and its gears lock.
                    float gone = U(t, 0.75f, 1.1f), lockAt = 0.2f, size = 240 - 112 * Out(U(t, 0, lockAt));
                    Aura(o, ArtyFire, 192, 0, 8, 0.9f * (1 - U(t, 0.5f, 1.1f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyTable, 5, size, 0, 0, 120 * (1 - Out(U(t, 0, lockAt))), 0.95f, gone, look == 1 ? 1 : 0);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 45 + 90 * i, d = 104 - 58 * Out(U(t, 0.02f, lockAt));
                        ArtyPiece(o, SkillFxArt.ArtyGear, (int)(14 * Out(U(t, 0, 0.4f))) & 7, 40, Cos(a) * d, 6 + Sin(a) * d * 0.72f, 0, 1, gone, i & 1, 0, false);
                        if (In(t, lockAt, lockAt + 0.12f)) Put(o, FxShape.Glint, ArtyFire, 13, 2, Cos(a) * d, 6 + Sin(a) * d * 0.72f);
                    }
                    Surge(o, ArtyFire, t, lockAt, 0.45f, 92);
                    Flare(o, ArtyFire, t, lockAt, 0.24f, 128, 0, 10, seed);
                    Tide(o, ArtyFire, t, lockAt, 0.5f, 0.26f);
                    ArtySparks(o, 10, t, lockAt, 0, 10, 90, 360, 64, seed);
                    if (look == 1)
                    {
                        // Its armour, shown as plates about it, gives way when the gears lock.
                        FxLayers.Splits(o, ArtyFire, 8, t, lockAt, 1.1f, 84, seed, 0, 0);
                        for (int i = 0; i < 6; i++)
                        {
                            float a = 60 * i + 30, u = U(t, lockAt, 0.95f), d = 26 + 62 * Out(u);
                            ArtyPiece(o, SkillFxArt.ArtyPlate, 3, 32, Cos(a) * d, 8 + Sin(a) * d * 0.72f + 18 * GunnerHump(u), 260 * u * (i % 2 == 0 ? 1 : -1), 1, U(t, 0.55f, 1f), 0, 0, Sin(a) > 0 || u > 0.4f);
                        }
                    }
                    if (look == 2)
                        // Chains flung out six ways from it, a ring at each end for the next to be named.
                        for (int k = 0; k < 6; k++)
                        {
                            float a = 60 * k + 15, far = 104 * Out(U(t, lockAt, 0.5f));
                            if (t < lockAt) break;
                            for (int i = 1; i <= 5; i++)
                                Put(o, FxShape.Streak, i % 2 == 0 ? ArtyBrass : ArtyIron, 15, 5, Cos(a) * far * i / 6, Sin(a) * far * i / 6 * 0.8f, 1 - gone, a, true);
                            Put(o, FxShape.Broken, ArtyFire, 32, SkillFxArt.BrokenFrame(1, 6, (int)(t * 12) & 7), Cos(a) * far, Sin(a) * far * 0.8f, 1 - gone, 0, true);
                        }
                    Roller(o, ArtySmoke, 6, t, lockAt, 0.7f, 26, 78, 56, seed, 0, 0, 0.65f);
                    return 1.1f;
                }
                case "ammo_crate":
                {
                    // The crate comes down on the spot and the light in it stands up; its reach is run round once.
                    float gone = U(t, 0.95f, 1.35f), at = 0.16f;
                    var ramp = look == 1 ? ArtyFire : ArtyBrass;
                    Aura(o, ramp, 176, 0, 10, 0.95f * (1 - U(t, 0.5f, 1.35f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(12 * Out(U(t, 0.04f, 0.8f))) & 7, SkillFxArt.Wide(2 * R * Out(U(t, 0, 0.24f)) + 24), 0, 0, 0, 0.9f, gone, 2);
                    Column(o, ramp, t, at, 1.1f, 0, 0, 72, 144, 0.75f);
                    for (int i = 0; i < 8; i++)
                    {
                        float from = at + 0.03f * i, a = i * 45 + 22, u = U(t, from, from + 0.4f);
                        if (u <= 0 || u >= 1) continue;
                        float d = Math.Min(R, 60) * u;
                        ArtyPiece(o, SkillFxArt.ArtyShell, look == 1 ? 1 : 0, 28, Cos(a) * d, 8 + Sin(a) * d * 0.7f + 46 * GunnerHump(u), 90 + 500 * u * (i % 2 == 0 ? 1 : -1), 1, 0, 0, 0, false);
                    }
                    Surge(o, ramp, t, at, 0.6f, Math.Max(80, R));
                    Surge(o, ArtyDust, t, 0.05f, 0.42f, 60);
                    Roller(o, ArtyDust, 8, t, 0.05f, 0.7f, 20, Math.Max(70, R), 64, seed, 0, 0, 0.75f);
                    FxLayers.Rubble(o, ArtyDust, 6, t, 0.05f, 48, seed, 0, 0);
                    ArtySparks(o, 9, t, at, 0, 12, 90, 160, 60, seed);
                    Drift(o, ramp, SkillFxArt.Motes, t, at, 1.3f, 136, 40, 0, 20, 0.9f);
                    Quake(o, t, 0.05f, 0.1f);
                    return 1.35f;
                }
                case "bunker_field":
                {
                    // Round every gun eight plates come up out of the floor one after another, and lock.
                    float gone = U(t, 1.0f, 1.4f), lockAt = 0.42f, ring = Math.Max(24, R);
                    var ramp = look == 1 ? FxRamp.Bolt : look == 2 ? FxRamp.Cold : ArtyBrass;
                    Aura(o, ramp, 104, 0, 8, 0.9f * (1 - U(t, 0.6f, 1.4f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(16 * Out(U(t, 0, 0.6f))) & 7, 2 * ring + 16, 0, 0, 0, 0.95f, gone, 1);
                    for (int i = 0; i < 8; i++)
                    {
                        float at = 0.04f + 0.04f * i, a = 90 + 45 * i, x = Cos(a) * ring, y = Sin(a) * ring * 0.8f;
                        if (t < at) continue;
                        float up = U(t, at, at + 0.14f);
                        ArtyPiece(o, SkillFxArt.ArtyPlate, Math.Min(3, (int)(up * 3.99f)), 32, x, y + 8 + (up < 1 ? 3 * GunnerHump(up) : 0), 0, 1, gone, look == 1 ? 1 : look == 2 ? 2 : 0);
                        Puffs(o, ArtyDust, 1, t, at, at + 0.35f, 2, 9, seed + i, 7, 0.6f, x, y, 5);
                        if (In(t, lockAt, lockAt + 0.12f)) Put(o, FxShape.Glint, ramp, 11, 1, x, y + 16);
                        if (look == 1 && In(t, lockAt, lockAt + 0.3f)) Zap(o, t, x, y + 14, Cos(a + 45) * ring, Sin(a + 45) * ring * 0.8f + 14, seed + i, i % 2 == 0, 1 - U(t, lockAt + 0.12f, lockAt + 0.3f));
                    }
                    if (look == 2) ArtyPiece(o, SkillFxArt.ArtyTent, Math.Min(3, (int)(3.99f * U(t, 0.2f, lockAt))), 2.5f * ring, 0, 14, 0, 0.85f * U(t, 0.2f, 0.26f), gone, 0, 0, false);
                    Surge(o, ramp, t, lockAt, 0.5f, 1.8f * ring);
                    Surge(o, ArtyDust, t, 0.04f, 0.45f, 1.5f * ring);
                    FxLayers.Splits(o, ramp, 6, t, 0.05f, 1.3f, 1.4f * ring, seed, 0, 0);
                    ArtySparks(o, 8, t, lockAt, 0, 6, 90, 360, 56, seed);
                    return 1.4f;
                }
                case "fire_mission":
                {
                    // The place is laid: a table drawn out over it, its six marks, and the flare's light on the ground.
                    float gone = U(t, 1.1f, 1.5f), reach = Math.Max(28, R);
                    Aura(o, ArtyFire, 2.6f * reach, 0, 0, 0.8f * U(t, 0, 0.06f) * (1 - U(t, 0.8f, 1.5f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyTable, Math.Min(5, (int)(t / 0.07f)), 2 * reach + 8, 0, 0, -40 * (1 - Out(U(t, 0, 0.4f))), 0.95f, gone, 1);
                    Surge(o, ArtyFire, t, 0.05f, 0.5f, 1.2f * reach);
                    Flare(o, ArtyFire, t, 0.35f, 0.24f, 144, 0, 0, seed, 0.9f, true);
                    Surge(o, ArtyBrass, t, 0.35f, 0.5f, 1.4f * reach);
                    ArtySparks(o, 9, t, 0.35f, 0, 0, 90, 360, reach, seed);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60 + 20, at = 0.3f + 0.05f * i;
                        if (In(t, at, at + 0.3f)) Put(o, FxShape.Glint, ArtyFire, t < at + 0.08f ? 15 : 9, 2, Cos(a) * reach * 0.62f, Sin(a) * reach * 0.62f, 1 - U(t, at + 0.15f, at + 0.3f));
                    }
                    Drift(o, ArtyFire, SkillFxArt.Falling, t, 0.1f, 1.5f, 2 * reach, -40, 0, 30, 0.9f);
                    return 1.5f;
                }
                case "siege_cannon":
                {
                    // The real gun, put down where it was asked for: the floor under it gives.
                    float gone = U(t, 1.5f, 2f);
                    Aura(o, ArtyFire, 288, 0, 12, 0.95f * (1 - U(t, 0.8f, 2f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(20 * Out(U(t, 0, 1.2f))) & 7, 192, 0, 0, 0, 0.95f, gone, 1);
                    ArtyPiece(o, SkillFxArt.ArtyGear, 7 - ((int)(28 * Out(U(t, 0, 1.2f))) & 7), 128, 0, 0, 0, 0.95f, gone, 0);
                    FxLayers.Splits(o, ArtyFire, 9, t, 0.06f, 1.9f, 118, seed, 0, 0);
                    Surge(o, ArtyDust, t, 0.06f, 0.6f, 124);
                    Surge(o, ArtyFire, t, 0.06f, 0.45f, 88);
                    Roller(o, ArtyDust, 9, t, 0.06f, 1f, 24, 110, 88, seed, 0, 0, 0.85f);
                    for (int k = 0; k < 4; k++)
                    {
                        float at = 0.2f + 0.2f * k, a = 45 + 90 * k;
                        ArtySparks(o, 6, t, at, Cos(a) * 40, 6 + Sin(a) * 26, 90, 140, 46, seed + k);
                        if (In(t, at, at + 0.14f)) Put(o, FxShape.Glint, ArtyFire, 17, 2, Cos(a) * 40, 6 + Sin(a) * 26);
                    }
                    ArtyNuts(o, 5, t, 0.06f, 1f, 0, 10, 90, seed, 24);
                    for (int side = -1; side <= 1; side += 2) ArtySteam(o, 6, t, 0.9f, 0.8f, side * 26, 12, side > 0 ? 25 : 155, 56, seed + side);
                    FxLayers.Rubble(o, ArtyDust, 7, t, 0.06f, 84, seed, 0, 0);
                    Quake(o, t, 0.06f, 0.2f, 0.12f);
                    return 2f;
                }
                case "battery":
                {
                    // One of the four, small: it is up before the dust is.
                    float gone = U(t, 0.4f, 0.65f);
                    Aura(o, ArtyBrass, 80, 0, 4, 0.8f * (1 - U(t, 0.2f, 0.65f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(10 * Out(U(t, 0, 0.4f))) & 7, 56, 0, 0, 0, 0.95f, gone, 2);
                    Surge(o, ArtyDust, t, 0.04f, 0.32f, 34);
                    ArtySparks(o, 6, t, 0.04f, 0, 3, 90, 240, 28, seed);
                    Puffs(o, ArtyDust, 5, t, 0.04f, 0.5f, 5, 24, seed, 7, 0.65f);
                    return 0.65f;
                }
            }
            return -1;
        }

        // ---- where a shell comes down ----

        static float ArtilleryHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed, look = (int)c.Mark;
            switch (skill)
            {
                case "gun_turret":
                case "battery":
                {
                    // A turret's round striking: a spark and a pinch of dust, there are hundreds of them.
                    if (t < 0.09f) Put(o, FxShape.Glint, ArtyFire, t < 0.045f ? 13 : 9, 2, 0, 0);
                    Aura(o, ArtyFire, 32, 0, 0, 0.8f * (1 - U(t, 0.05f, 0.18f)));
                    ArtySparks(o, skill == "battery" ? 3 : 5, t, 0, 0, 0, face + 180, 110, 18, seed);
                    Puffs(o, ArtySmoke, 2, t, 0.03f, 0.3f, 1, 6, seed, 6, 0.6f, 0, 0, 5);
                    return 0.4f;
                }
                case "shell_shot":
                {
                    if (R < 20)
                    {
                        // One of the four small ones it scatters.
                        Aura(o, ArtyFire, 64, 0, 4, 0.9f * (1 - U(t, 0.1f, 0.4f)), true);
                        ArtyCraterAt(o, t, 0, 0.7f, 40, 0, 0, seed & 1);
                        ArtyFountainAt(o, t, 0, 0.5f, 64, 0, 0, seed & 1);
                        Surge(o, ArtyFire, t, 0, 0.28f, 1.3f * R);
                        ArtySparks(o, 5, t, 0, 0, 3, 90, 200, 26, seed);
                        Puffs(o, ArtySmoke, 3, t, 0.08f, 0.7f, 3, 14, seed, 9, 0.7f);
                        return 0.7f;
                    }
                    ArtyBurst(o, t, R, 128, 88, seed, 1);
                    if (look == 1)
                    {
                        // The spotter's shell leaves a star burning over the place for the battery to see.
                        Flare(o, ArtyFire, t, 0.06f, 0.3f, 144, 0, 26, seed);
                        if (In(t, 0.1f, 1f)) Put(o, FxShape.Glint, ArtyFire, (int)(t * 16) % 2 == 0 ? 17 : 13, 2, 0, 26, 1 - U(t, 0.8f, 1f));
                    }
                    return 1.05f;
                }
                case "mortar_turret":
                {
                    ArtyBurst(o, t, R, 128, 96, seed, 1, look == TurretArt.Charged);
                    if (look == TurretArt.Charged) Flames(o, 9, t, 0.08f, 1.2f, R, seed);
                    return look == TurretArt.Charged ? 1.2f : 1.05f;
                }
                case "fire_mission":
                {
                    // Six or ten in two seconds, so each is lean: the column, the hole and the smoke.
                    Aura(o, ArtyFire, 96, 0, 8, 0.95f * (1 - U(t, 0.15f, 0.8f)), true);
                    ArtyCraterAt(o, t, 0, 1f, 80, 0, 0, seed & 1);
                    Surge(o, ArtyFire, t, 0, 0.36f, 1.5f * R);
                    if (t < 0.08f) Put(o, FxShape.Glint, ArtyFire, 19, 2, 0, 8);
                    Roller(o, ArtyDust, 5, t, 0.03f, 0.7f, 12, 1.6f * R, 40, seed, 0, 0, 0.75f);
                    ArtyFountainAt(o, t, 0, 0.7f, 128, 0, 0, seed & 3);
                    ArtySparks(o, 6, t, 0, 0, 5, 90, 170, 52, seed);
                    FxLayers.Rubble(o, ArtyDust, 5, t, 0, 1.6f * R, seed, 0, 0);
                    GunnerBanks(o, 2, t, 0.25f, 0.75f, 0, 26, 12, 8, 64, seed, 24, 0.7f, true);
                    Quake(o, t, 0, 0.12f);
                    return 1f;
                }
                case "siege_cannon":
                {
                    // The siege gun's own shell: the column goes up twice a house's height.
                    Aura(o, ArtyFire, 288, 0, 14, 1 - U(t, 0.2f, 1.1f), true);
                    ArtyBurst(o, t, R, 208, 144, seed, 2);
                    Flare(o, ArtyFire, t, 0, 0.22f, 208, 0, 16, seed);
                    ArtyFountainAt(o, t, 0.06f, 0.75f, 112, -0.7f * R, -6, 4 + (seed & 3));
                    ArtyFountainAt(o, t, 0.1f, 0.75f, 112, 0.7f * R, -4, 4 + (seed + 1 & 3));
                    Tide(o, ArtyFire, t, 0, 0.5f, 0.22f);
                    ArtyNuts(o, 3, t, 0.02f, 0.9f, 0, 10, 1.6f * R, seed, 16);
                    Quake(o, t, 0, 0.3f, 0.1f);
                    return 1.25f;
                }
                case "ammo_crate":
                {
                    // The chest goes up with all that was in it.
                    ArtyBurst(o, t, R, 144, 104, seed, 2, true);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 51 + 14, u = U(t, 0.02f, 0.5f + 0.05f * (i & 1)), d = 1.9f * R * Out(u);
                        if (u <= 0 || u >= 1) continue;
                        ArtyPiece(o, SkillFxArt.ArtyShell, 1, 28, Cos(a) * d, 6 + Sin(a) * d * 0.7f + 30 * GunnerHump(u), a + 700 * u * (i % 2 == 0 ? 1 : -1), 1 - U(u, 0.85f, 1), 0, 0, 0, false);
                    }
                    ArtyNuts(o, 4, t, 0.02f, 0.8f, 0, 6, 1.4f * R, seed);
                    Quake(o, t, 0, 0.16f);
                    return 1.15f;
                }
                case "move_turrets":
                {
                    // The battery comes down on its new place; dropped on purpose, it breaks the floor.
                    bool heavy = look == 1;
                    float gone = U(t, 0.55f, 0.95f);
                    Aura(o, heavy ? ArtyFire : ArtyBrass, 160, 0, 6, 0.9f * (1 - U(t, 0.25f, 0.95f)), true);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(6 * Out(U(t, 0, 0.4f))) & 7, heavy ? 136 : 104, 0, 0, 0, 0.95f, gone, 1);
                    Surge(o, ArtyDust, t, 0, 0.45f, 1.7f * R);
                    Surge(o, heavy ? ArtyFire : ArtyBrass, t, 0, 0.36f, 1.2f * R);
                    if (t < 0.12f) Put(o, FxShape.Glint, ArtyFire, 19, 2, 0, 6);
                    FxLayers.Splits(o, heavy ? ArtyFire : ArtyBrass, heavy ? 9 : 6, t, 0, 0.95f, (heavy ? 1.8f : 1.2f) * R, seed, 0, 0);
                    Roller(o, ArtyDust, 7, t, 0.02f, 0.7f, 14, 1.7f * R, 64, seed, 0, 0, 0.8f);
                    FxLayers.Rubble(o, ArtyDust, heavy ? 10 : 6, t, 0, 1.6f * R, seed, 0, 0);
                    ArtySparks(o, 9, t, 0, 0, 5, 90, 260, 56, seed);
                    if (heavy) ArtyFountainAt(o, t, 0, 0.6f, 112, 0, 0, seed & 3);
                    Quake(o, t, 0, heavy ? 0.18f : 0.1f);
                    return 0.95f;
                }
                case "detonate":
                {
                    // A gun and all its powder at once: fire as high as a tree, and the gun in pieces.
                    bool full = look == 2;
                    // (The flash and the night are the caster's: there may be a gun more than one.)
                    Aura(o, ArtyFire, full ? 96 : 120, 0, 16, 1 - U(t, 0.25f, 1.3f), true);
                    ArtyCraterAt(o, t, 0, 1.4f, (full ? 2.2f : 2.7f) * R + 16, 0, 0, seed & 1);
                    Flare(o, ArtyFire, t, 0, 0.22f, 128, 0, 14, seed);
                    Surge(o, ArtyFire, t, 0, 0.5f, 2f * R);
                    Roller(o, ArtyDust, full ? 7 : 8, t, 0.03f, 0.95f, 20, 2.5f * R, full ? 72 : 88, seed, 0, 0, 0.8f);
                    ArtyFountainAt(o, t, 0, 0.85f, 208, 0, 0, 4 + (seed & 3));
                    if (full) { ArtyFountainAt(o, t, 0.08f, 0.8f, 112, -36, -8, 5); ArtyFountainAt(o, t, 0.12f, 0.8f, 112, 38, -6, 6); }
                    ArtyNuts(o, look == 1 ? 6 : 5, t, 0.02f, 1f, 0, 10, 1.9f * R, seed, 24);
                    if (look == 1)
                        // The good parts come back to the hand that will use them again.
                        for (int i = 0; i < 5; i++)
                        {
                            float at = 0.5f + 0.05f * i, u = U(t, at, at + 0.4f);
                            if (u > 0 && u < 1) Put(o, FxShape.Glint, ArtyBrass, 11, 1, (i - 2) * 14 * (1 - u), 8 + 90 * u * u, 1 - u * u);
                        }
                    ArtyPiece(o, SkillFxArt.ArtyWrench, 0, 48, 1.2f * R * Out(U(t, 0.02f, 0.6f)), 10 + 44 * GunnerHump(U(t, 0.02f, 0.6f)), 700 * U(t, 0.02f, 0.6f), 1 - U(t, 0.9f, 1.2f), 0, 0, 0, false, ArtyIron);
                    ArtySparks(o, 11, t, 0, 0, 10, 90, 260, 96, seed);
                    FxLayers.Rubble(o, ArtyDust, 8, t, 0, 2.2f * R, seed, 0, 0);
                    GunnerBanks(o, full ? 3 : 4, t, 0.28f, 1f, 0, 44, 34, 18, full ? 80 : 96, seed, 30, 0.8f, true);
                    Quake(o, t, 0, 0.22f, 0.1f);
                    return 1.4f;
                }
            }
            return -1;
        }

        // The common burst of a shell on the ground: flash, column, hole, ring, dust going out and smoke going up. Weight 1
        // for a shell, 2 for what shakes the floor.
        static void ArtyBurst(List<FxStamp> o, float t, float R, float column, float hole, int seed, int weight, bool fire = false)
        {
            float life = weight == 2 ? 1.15f : 1.05f;
            if (weight == 1) Aura(o, ArtyFire, 1.3f * column, 0, 8, 0.95f * (1 - U(t, 0.15f, 0.8f)), true);
            ArtyCraterAt(o, t, 0, life, hole, 0, 0, seed & 1);
            if (t < 0.09f) Put(o, FxShape.Glint, ArtyFire, t < 0.045f ? 21 : 15, 2, 0, 8);
            Surge(o, ArtyFire, t, 0, 0.36f, 1.5f * R);
            Surge(o, ArtyDust, t, 0.04f, 0.5f, 1.9f * R);
            Roller(o, ArtyDust, 5 + weight, t, 0.03f, 0.75f, 12, 1.8f * R, 48 + 16 * weight, seed, 0, 0, 0.8f);
            ArtyFountainAt(o, t, 0, 0.68f + 0.1f * weight, column, 0, 0, (fire ? 4 : 0) + (seed & 3));
            ArtySparks(o, 5 + 2 * weight, t, 0, 0, 6, 90, 180, 40 + 20 * weight, seed);
            FxLayers.Rubble(o, ArtyDust, 5 + weight, t, 0, 1.7f * R, seed, 0, 0);
            FxLayers.Embers(o, ArtyFire, 6, t, 0.05f, 1.8f * R, seed);
            GunnerBanks(o, 1 + weight, t, 0.25f, life - 0.3f, 0, 28, 8 + 8 * weight, 10, 56 + 16 * weight, seed, 26, 0.75f, true);
            Quake(o, t, 0, 0.06f * weight);
        }

        // ---- 거대 공성포: bolted together over four blows of the wrench, loaded, silent, and fired ----

        static float ArtillerySiege(in FxContext c, float t, List<FxStamp> o)
        {
            const float life = 4.3f, fire = 2.06f, hush = 1.86f, size = 320;
            float dx = (float)Math.Cos(c.Dir), way = dx >= 0 ? 1 : -1;
            int seed = c.Seed, fill = way > 0 ? 0 : 1;
            float gone = U(t, 3.35f, life), quiet = U(t, hush, hush + 0.06f) * (1 - U(t, fire, fire + 0.02f));
            // Behind the caster and over them, as a tower is.
            float kick = t > fire ? 30 * (float)Math.Exp(-(t - fire) * 3.2f) * U(t, fire, fire + 0.05f) : 0;
            float gx = -way * (18 + kick), gy = 96 - 0.4f * kick, mx = gx + way * 0.40f * size, my = gy + 0.27f * size, muzzle = way > 0 ? 30 : 150;

            Night(o, FxRamp.Night, t, 0, 0.12f, 3.5f, 0.8f, 0.86f + 0.1f * quiet);
            Aura(o, ArtyFire, 352, 0, 60, 0.95f * U(t, 0, 0.1f) * (1 - quiet) * (1 - U(t, 3.2f, life)), true);
            // The ground plan: drawn out under everything as the arms go up.
            float drawn = U(t, 0.05f, 0.55f);
            ArtyPiece(o, SkillFxArt.ArtyTable, Math.Min(5, (int)(drawn * 5.99f)), 352, 0, 0, -way * 60 * (1 - Out(U(t, 0.05f, 1.5f))), 0.95f * (1 - 0.4f * quiet), U(t, 2.9f, 3.6f), 0);
            float turn = 40 * Out(U(t, 0.6f, 1.8f)) + 12 * U(t, 2.1f, 3f);
            if (t > 0.5f) for (int side = -1; side <= 1; side += 2)
                ArtyPiece(o, SkillFxArt.ArtyGear, side > 0 ? (int)turn & 7 : 7 - ((int)turn & 7), 144, side * 150, 28, 0, U(t, 0.5f, 0.6f) * (1 - 0.5f * quiet), gone, 1, GunnerShade);

            // It is there piece by piece: bed, wheels, breech, barrel; each dropped into place under a blow.
            int built = t < 0.74f ? -1 : t < 0.98f ? 0 : t < 1.22f ? 1 : t < 1.46f ? 2 : t < 1.6f ? 3 : t < 1.72f ? 4 : t < fire ? 5 : t < fire + 0.3f ? 6 : 7;
            if (built >= 0)
            {
                float last = built <= 3 ? 0.74f + 0.24f * built : 1.46f, drop = built <= 3 ? 26 * (1 - Out(U(t, last, last + 0.07f))) : 0;
                ArtyPiece(o, SkillFxArt.ArtySiege, built, size, gx, gy + drop, 0, 1, gone, fill, quiet > 0.5f ? GunnerShade : built >= 6 && t < fire + 0.35f ? 0 : GunnerFar);
            }
            for (int k = 0; k < 4; k++)
            {
                float at = 0.74f + 0.24f * k, bx = gx + way * (-70 + 46 * k), by = 34 + 34 * k;
                if (!In(t, at, at + 0.7f)) continue;
                Flare(o, ArtyFire, t, at, 0.2f, 144 + 16 * k, bx, by, seed + k);
                Surge(o, k == 3 ? ArtyFire : ArtyDust, t, at, 0.42f, 110 + 26 * k, 0, 10);
                ArtySparks(o, 9, t, at, bx, by, 90, 220, 92, seed + k);
                ArtyNuts(o, 2, t, at, 0.6f, bx, by, 60, seed + k, 24);
                Blaze(o, ArtyBrass, t, at, 0.12f, 2);
                Quake(o, t, at, 0.2f + 0.04f * k);
            }
            // The wrench that does it, as long as the gun, down at every blow.
            if (In(t, 0.56f, 1.72f))
            {
                float beat = (t - 0.74f) / 0.24f, f = beat < 0 ? 1 - U(t, 0.62f, 0.74f) : Frac(beat), up = beat < 0 ? f : f < 0.3f ? 0.25f * f / 0.3f : f < 0.7f ? 0.25f + 0.75f * (f - 0.3f) / 0.4f : (float)Math.Pow((1 - f) / 0.3f, 0.6f);
                if (beat >= 3) up = U(t, 1.5f, 1.7f);
                float a = way > 0 ? 160 - 62 * up : 20 + 62 * up;
                ArtyPiece(o, SkillFxArt.ArtyWrench, 0, 208, way * 128 + Cos(a) * 92, 34 + Sin(a) * 92, a, U(t, 0.56f, 0.64f) * (1 - U(t, 1.6f, 1.72f)), 0, 0, 0, false, ArtyIron);
            }
            // A crane lets a shell down to the breech.
            if (In(t, 1.3f, 1.84f))
            {
                float u = U(t, 1.3f, 1.74f), hx = gx - way * 84, hy = gy + 190 - 130 * Out(u);
                ArtyPiece(o, SkillFxArt.ArtyHook, 0, 176, hx, hy + 62, 0, U(t, 1.3f, 1.4f) * (1 - U(t, 1.74f, 1.84f)), 0, 0, GunnerFar, false);
                if (t < 1.76f) ArtyPiece(o, SkillFxArt.ArtyShell, 1, 104, hx, hy - 26, muzzle, U(t, 1.3f, 1.4f), 0, 0, 0, false);
            }
            // Its breath goes in at the muzzle, and then nothing at all for a sixth of a second.
            Gather(o, ArtyFire, t - 1.5f, hush - 1.5f, 96, 9, seed, mx, my);
            if (quiet > 0) Put(o, FxShape.Glint, ArtyFire, 13, 1, mx, my, quiet);
            Drift(o, ArtyBrass, SkillFxArt.Motes, t, 0.15f, hush, 320, 60, 0, 40, 0.9f);

            if (t >= fire)
            {
                // The shot: it goes three ways out of the brake and takes the whole field's air with it.
                Blaze(o, ArtyFire, t, fire, 0.38f, 3);
                Quake(o, t, fire, 0.75f, 0.12f);
                ArtyBlastAt(o, t, fire, 0.62f, 320, mx + way * 6, my + 4, muzzle, seed, 1, false);
                ArtyBlastAt(o, t, fire + 0.05f, 0.5f, 224, mx, my, muzzle + 180, seed + 1, 0.8f);
                Flare(o, ArtyFire, t, fire, 0.3f, 320, mx, my, seed);
                for (int k = 0; k < 3; k++) Surge(o, k == 1 ? ArtyDust : ArtyFire, t, fire + 0.07f * k, 0.6f, 230 + 40 * k, 0, 14);
                Tide(o, ArtyFire, t, fire, 1f, 0.4f);
                Tide(o, ArtyFire, t, fire + 0.75f, 0.8f, 0.26f);
                Roller(o, ArtyDust, 11, t, fire, 1.2f, 50, 210, 128, seed, 0, 0, 0.9f);
                FxLayers.Splits(o, ArtyFire, 10, t, fire, 3.9f, 170, seed, 0, 4);
                Spray(o, ArtyFire, SkillFxArt.Shards, t, fire, 0.7f, 320, mx, my, seed, 1, false);
                ArtySparks(o, 16, t, fire, mx, my, muzzle, 110, 200, seed);
                ArtyCase(o, t, fire + 0.42f, 3.7f, 72, gx - way * 96, gy, -way * 150, -46);
                ArtyNuts(o, 5, t, fire, 1f, 0, 30, 150, seed, 24);
                // What it was fired at, far off, one after another.
                for (int k = 0; k < 5; k++)
                {
                    float at = fire + 0.3f + 0.15f * k, x = way * (60 + 34 * k) * (k % 2 == 0 ? 1 : -1), y = 150 - 44 * k + (k % 2 == 0 ? 0 : 26);
                    if (k == 4) { x = way * 176; y = -40; }
                    if (!In(t, at, at + 1.5f)) continue;
                    ArtyCraterAt(o, t, at, at + 1.5f, 112, x, y, k & 1);
                    ArtyFountainAt(o, t, at, 0.85f, 176 + 16 * (k & 1), x, y, 4 + (k & 3));
                    Surge(o, ArtyFire, t, at, 0.4f, 84, x, y);
                    ArtySparks(o, 5, t, at, x, y + 6, 90, 180, 70, seed + 20 + k);
                    Quake(o, t, at, 0.22f);
                }
                GunnerBanks(o, 8, t, fire + 0.14f, 1.7f, way * 40, 80, 170, 80, 144, seed, 36, 0.85f, true);
                GunnerBanks(o, 4, t, fire + 0.9f, 1.2f, 0, 30, 150, 40, 128, seed + 7, 30, 0.7f);
                Drift(o, ArtyFire, SkillFxArt.Falling, t, fire + 0.2f, life, 320, -80, 0, 80, 1, 0.9f);
                // The bore smokes on.
                for (int i = 0; i < 6; i++)
                {
                    float v = Frac((t - fire) * 0.8f + i / 6f);
                    if (t > fire + 0.4f && t < 4f) Put(o, FxShape.Smoke, ArtySmoke, 10 + (int)(8 * v), (int)(v * 3.9f), mx + way * 14 * v, my + 60 * v, 0.7f * (1 - v) * (1 - gone));
                }
            }
            Surge(o, ArtyDust, t, 0.05f, 0.6f, 150);
            Roller(o, ArtyDust, 8, t, 0.05f, 0.9f, 40, 150, 96, seed + 3, 0, 0, 0.85f);
            FxLayers.Rubble(o, ArtyDust, 6, t, 0.05f, 90, seed, 0, 0);
            Quake(o, t, 0.05f, 0.25f);
            return life;
        }

        // ---- 포대 전개: four guns to the four corners, one at each point of the arm, and then all of them ----

        static float ArtilleryBattery(in FxContext c, float t, List<FxStamp> o)
        {
            const float life = 4.3f, order = 1.32f, last = 3.0f, size = 176;
            float dx = (float)Math.Cos(c.Dir), way = dx >= 0 ? 1 : -1;
            int seed = c.Seed;
            float gone = U(t, 3.5f, life), hush = U(t, 2.68f, 2.74f) * (1 - U(t, last, last + 0.02f));

            Night(o, FxRamp.Night, t, 0, 0.1f, 3.5f, 0.8f, 0.82f + 0.12f * hush);
            Aura(o, ArtyFire, 352, 0, 30, 0.95f * U(t, 0, 0.08f) * (1 - hush) * (1 - U(t, 3.2f, life)), true);
            // One great ring gear under the four, a notch round at each point and running once they fire.
            float notch = 0;
            for (int k = 0; k < 4; k++) notch += 3 * Out(U(t, 0.27f + 0.19f * k, 0.37f + 0.19f * k));
            notch += t > order ? 22 * (t - order) * (1 - U(t, 2.6f, 3.6f) * 0.5f) : 0;
            ArtyPiece(o, SkillFxArt.ArtyGear, (int)notch & 7, 288, 0, 0, 0, 0.95f * U(t, 0.03f, 0.12f) * (1 - 0.4f * hush), U(t, 3.3f, 4f), 2);
            ArtyPiece(o, SkillFxArt.ArtyGear, 7 - ((int)notch & 7), 160, 0, 0, 0, 0.95f * U(t, 0.05f, 0.14f) * (1 - 0.4f * hush), U(t, 3.2f, 3.9f), 0);

            for (int k = 0; k < 4; k++)
            {
                // Behind first, so those in front stand over them.
                int spot = k switch { 0 => way > 0 ? 0 : 1, 1 => way > 0 ? 3 : 2, 2 => way > 0 ? 2 : 3, _ => way > 0 ? 1 : 0 };
                ArtyCorner(spot, out float x, out float y);
                float at = 0.27f + 0.19f * k, side = x > 0 ? 1 : -1;
                bool back = y > 0;
                float fires = -1;
                if (t >= order && t < order + 0.24f) fires = order;
                else if (t >= last) fires = last;
                else if (t >= 1.62f && t < 2.68f)
                {
                    // Rolling round the ring, a gun every eighth of a second.
                    float roll = (t - 1.62f - 0.12f * spot) / 0.48f;
                    if (roll >= 0) fires = 1.62f + 0.12f * spot + 0.48f * (int)roll;
                }
                float since = fires < 0 ? 9 : t - fires, kick = 14 * (float)Math.Exp(-since * 9);
                float up = U(t, at, at + 0.24f);
                if (up > 0)
                {
                    int step = up < 0.3f ? 0 : up < 0.6f ? 1 : up < 1 ? 2 : since < 0.1f ? 4 : since < 0.5f || t > last ? 5 : 3;
                    float drop = 40 * (1 - U(t, at, at + 0.06f));
                    ArtyPiece(o, SkillFxArt.ArtyGun, step, size, x - side * kick, y + drop, 0, 1, gone, side > 0 ? 0 : 1, since < 0.12f ? 0 : hush > 0.5f ? GunnerShade : back ? GunnerDeep : GunnerFar, back);
                }
                float mx = x + side * 0.42f * size, my = y + 0.12f * size, face = side > 0 ? (back ? 16 : -6) : (back ? 164 : 186);
                Surge(o, ArtyDust, t, at + 0.04f, 0.42f, 84, x, y - 34);
                Flare(o, ArtyBrass, t, at, 0.2f, 128, x, y - 10, seed + k, 1, back);
                ArtySparks(o, 7, t, at + 0.04f, x, y - 26, 90, 200, 62, seed + k);
                Quake(o, t, at + 0.04f, 0.2f);
                if (since < 0.45f)
                {
                    bool great = fires >= last || fires == order;
                    ArtyBlastAt(o, t, fires, great ? 0.45f : 0.24f, great ? 208 : 128, mx, my, face, seed + spot, 1, back);
                    if (great) Flare(o, ArtyFire, t, fires, 0.24f, 176, mx, my, seed + spot, 1, back);
                    ArtySparks(o, great ? 8 : 4, t, fires, mx, my, face, 70, great ? 120 : 70, seed + spot + (int)(fires * 50));
                    if (!great) Puffs(o, ArtySmoke, 2, t, fires + 0.05f, fires + 0.45f, 4, 20, seed + (int)(fires * 60), 11, 0.75f, mx, my, 14);
                }
            }
            Quake(o, t, order, 0.45f, 0.1f);
            Blaze(o, ArtyFire, t, order, 0.28f, 3);
            Tide(o, ArtyFire, t, order, 0.7f, 0.32f);
            Surge(o, ArtyFire, t, order, 0.6f, 230);
            // What the rolling fire does out there: a column a beat, round and round.
            for (int i = 0; i < 9; i++)
            {
                float at = 1.68f + 0.12f * i, a = 40 + 97 * i, R = 150 + 26 * (i % 3);
                if (!In(t, at, at + 0.95f)) continue;
                float x = Cos(a) * R, y = Sin(a) * R * 0.66f;
                ArtyCraterAt(o, t, at, at + 0.95f, 72, x, y, i & 1);
                ArtyFountainAt(o, t, at, 0.62f, 112 + 16 * (i & 1), x, y, i & 7, FxRamp.Powder, 1, y > 0);
                Surge(o, ArtyFire, t, at, 0.3f, 48, x, y);
                Quake(o, t, at, 0.14f);
            }
            // The arms up: everything goes in, and one breath of nothing.
            Gather(o, ArtyBrass, t - 0.98f, 0.32f, 120, 9, seed);
            Gather(o, ArtyFire, t - 2.5f, 0.42f, 150, 10, seed + 4);
            if (hush > 0) for (int i = 0; i < 4; i++) { ArtyCorner(i, out float x, out float y); Put(o, FxShape.Glint, ArtyFire, 13, 1, x + (x > 0 ? 1 : -1) * 0.42f * size, y + 0.12f * size, hush); }
            Drift(o, ArtyBrass, SkillFxArt.Motes, t, 0.12f, 2.7f, 320, 60, 0, 40, 0.9f);
            Tide(o, ArtyFire, t, 1.75f, 0.9f, 0.24f);

            if (t >= last)
            {
                Blaze(o, ArtyFire, t, last, 0.38f, 3);
                Quake(o, t, last, 0.75f, 0.12f);
                Tide(o, ArtyFire, t, last, 1f, 0.4f);
                for (int k = 0; k < 3; k++) Surge(o, k == 1 ? ArtyDust : ArtyFire, t, last + 0.07f * k, 0.6f, 220 + 44 * k, 0, 6);
                // A wall of thrown earth right round them.
                for (int i = 0; i < 10; i++)
                {
                    float a = 18 + 36 * i, at = last + 0.06f + 0.018f * (i % 5), x = Cos(a) * 176, y = Sin(a) * 118;
                    ArtyFountainAt(o, t, at, 0.95f, i % 2 == 0 ? 192 : 144, x, y, i % 2 == 0 ? 4 + (i & 3) : i & 3, FxRamp.Powder, 1, y > 0);
                    if (i % 2 == 0) ArtyCraterAt(o, t, at, 4.2f, 112, x, y, i & 1);
                }
                Roller(o, ArtyDust, 11, t, last + 0.03f, 1.1f, 60, 230, 128, seed + 5, 0, 0, 0.9f);
                FxLayers.Splits(o, ArtyFire, 10, t, last, 4.2f, 176, seed, 0, 2);
                Spray(o, ArtyFire, SkillFxArt.Shards, t, last, 0.7f, 320, 0, 20, seed, 1, false);
                ArtyNuts(o, 6, t, last, 1f, 0, 14, 150, seed, 24);
                GunnerBanks(o, 8, t, last + 0.2f, 1.1f, 0, 60, 190, 90, 144, seed, 36, 0.85f, true);
                Drift(o, ArtyFire, SkillFxArt.Falling, t, last + 0.2f, life, 320, -70, 0, 70, 1, 0.8f);
            }
            Surge(o, ArtyDust, t, 0.045f, 0.5f, 130);
            Roller(o, ArtyDust, 7, t, 0.045f, 0.8f, 30, 130, 80, seed + 3, 0, 0, 0.85f);
            Quake(o, t, 0.045f, 0.22f);
            return life;
        }

        // Where the four stand: ahead and up, behind and up, behind and down, ahead and down.
        static void ArtyCorner(int k, out float x, out float y)
        {
            x = k == 0 || k == 3 ? 124 : -124;
            y = k < 2 ? 78 : -48;
        }
    }
}
