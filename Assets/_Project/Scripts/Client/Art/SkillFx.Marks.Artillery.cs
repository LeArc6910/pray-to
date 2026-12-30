using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The marks of an artillerist's battery (World.Shown.cs, WorldView.Shown.Artillery.cs; Docs/ClassW3): what leaves each
    // kind of gun's muzzle, a shell on its way over and its shadow growing where it will fall, a gun alive (steam, its fed
    // belt, supplied, about to give out), taken up and put down again, the reach of the ammunition crate, the ring of plates
    // of a bunker, the table laid over a fire mission's ground and the gears locked round the one every gun aims at.
    static partial class SkillFx
    {
        public const string MarkMuzzle = "mark_arty_muzzle", MarkShell = "mark_arty_shell", MarkTurret = "mark_arty_turret", MarkLift = "mark_arty_lift", MarkFolded = "mark_arty_folded",
            MarkCrate = "mark_arty_crate", MarkBunker = "mark_arty_bunker", MarkMission = "mark_arty_mission", MarkFocused = "mark_arty_focused";
        // What a turret's own mark says of it (Mark, bits).
        public const int TurretFed = 1, TurretSupplied = 2, TurretTired = 4;
        // Shells, by World.ShellKind; the mission's come from high up and only a little aside.
        const int ShellMortar = 0, ShellSiege = 1, ShellMission = 2, ShellCluster = 3;

        static float ArtilleryMark(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            float R = c.Radius, face = c.Dir * Deg, dx = Cos(face), dy = Sin(face);
            switch (skill)
            {
                case MarkMuzzle: return ArtyMuzzle((int)c.Mark, (int)c.Span, c.Length > 0, c.MarkX, c.MarkY, face, dx, dy, t, seed, o);
                case MarkShell: return ArtyFalling((int)c.Mark, (int)c.MarkX, c.Length, R, face, dx, dy, Math.Max(0.1f, c.Span), t, seed, o);
                case MarkTurret:
                {
                    int state = (int)c.Mark;
                    // A breath of steam from the breech now and then: it is a machine at work.
                    if ((seed & 1) == 0) ArtySteam(o, 3, t, 0.2f, 0.5f, -dx * 8, 9 - dy * 5, dx >= 0 ? 125 : 55, 13, seed);
                    if ((state & TurretSupplied) != 0)
                        for (int i = 0; i < 4; i++)
                        {
                            float v = Frac(t + i * 0.25f), a = 90 * i + 40 + seed;
                            Put(o, FxShape.Dot, ArtyBrass, 1 + (i & 1), 2, Cos(a) * 14, Sin(a) * 9 + 20 * v, 1 - v);
                        }
                    if ((state & TurretFed) != 0 && In(t, 0.4f, 0.55f)) Put(o, FxShape.Glint, ArtyBrass, t < 0.47f ? 9 : 7, 1, -dx * 6 + dy * 6, 8);
                    if ((state & TurretTired) != 0)
                    {
                        // It is giving out: black smoke, and sparks out of its joints.
                        Puffs(o, FxRamp.Shade, 4, t, 0, 0.9f, 2, 8, seed, 9, 0.75f, 0, 10, 22);
                        ArtySparks(o, 3, t, 0.15f, 3, 9, 60, 120, 20, seed);
                        ArtySparks(o, 3, t, 0.62f, -4, 7, 130, 120, 20, seed + 3);
                    }
                    return MarkSeconds;
                }
                case MarkLift:
                {
                    // Off the ground (0), or down on it again (1), or down for good on purpose (2).
                    bool down = c.Mark > 0;
                    Surge(o, ArtyDust, t, 0, down ? 0.36f : 0.28f, down ? 44 : 30);
                    Roller(o, ArtyDust, down ? 5 : 3, t, 0, 0.5f, 8, down ? 38 : 24, 40, seed, 0, 0, 0.75f);
                    FxLayers.Rubble(o, ArtyDust, down ? 6 : 3, t, 0, down ? 32 : 20, seed, 0, 0);
                    if (down)
                    {
                        ArtySparks(o, 6, t, 0, 0, 3, 90, 260, 32, seed);
                        FxLayers.Splits(o, ArtyBrass, 5, t, 0, 0.7f, 30, seed, 0, 0);
                    }
                    else
                        // Air rushing in under it.
                        for (int i = 0; i < 4; i++)
                            if (In(t, 0.03f * i, 0.03f * i + 0.2f)) Put(o, FxShape.Streak, FxRamp.Mist, 12, 2, (i - 1.5f) * 6, 8 + 46 * U(t, 0.03f * i, 0.03f * i + 0.2f), 0.8f * (1 - U(t, 0.03f * i, 0.03f * i + 0.2f)), 90);
                    return down ? 0.7f : 0.5f;
                }
                case MarkFolded:
                    // Folded up and taken away: a puff of dust, a few screws, its last breath of steam.
                    Puffs(o, ArtyDust, 6, t, 0, 0.45f, 4, 18, seed, 8, 0.7f);
                    ArtyNuts(o, 4, t, 0.02f, 0.55f, 0, 6, 24, seed, 12);
                    ArtySteam(o, 5, t, 0.03f, 0.45f, 0, 8, 90, 24, seed);
                    ArtySparks(o, 5, t, 0.02f, 0, 6, 90, 200, 22, seed);
                    return 0.6f;
                case MarkCrate:
                {
                    // Its reach on the floor, brass teeth going round; what is in it drifts out to the guns.
                    bool blast = c.Mark > 0, last = c.Span < MarkSeconds;
                    float left = last ? 1 - U(t, Math.Max(0, c.Span - 0.3f), Math.Max(0.05f, c.Span)) : 1;
                    var ramp = blast ? ArtyFire : ArtyBrass;
                    for (int i = 0; i < 20; i++)
                    {
                        float a = i * 18 + 18 * t, beat = Frac(t * 2) < 0.5f == (i % 2 == 0) ? 1 : 0.7f;
                        Put(o, FxShape.Streak, ramp, i % 2 == 0 ? 10 : 6, 2, Cos(a) * R, Sin(a) * R, 0.85f * beat * left, i % 2 == 0 ? a + 90 : a, true);
                    }
                    Aura(o, ramp, 80, 0, 6, (0.5f + 0.15f * Sin(t * 360)) * left, true);
                    for (int i = 0; i < 6; i++)
                    {
                        float v = Frac(t + i / 6f), a = i * 60 + 35, d = 8 + (R - 12) * v;
                        ArtyPiece(o, SkillFxArt.ArtyShell, 0, 16, Cos(a) * d, 4 + Sin(a) * d + 14 * GunnerHump(v), a, GunnerHump(v) * left, 0, 0, 0, false);
                    }
                    if (blast)
                    {
                        // A fuse burns on the lid, and the last second everyone can see it.
                        float rate = last ? 26 : 9;
                        Put(o, FxShape.Glint, ArtyFire, (int)(t * rate) % 2 == 0 ? (last ? 15 : 9) : 7, 1, 5, 20);
                        Fly(o, FxShape.Dot, ArtyFire, 1, 2, last ? 7 : 4, t, Frac(t * 4) > 0 ? (int)(t * 4) / 4f : 0, 0.24f, 1, last ? 16 : 9, seed + (int)(t * 4), 5, -3, 5, 20);
                        if (last) Put(o, FxShape.Broken, ArtyFire, SkillFxArt.Even(80 * (1 - 0.5f * U(t, 0, Math.Max(0.1f, c.Span)))), SkillFxArt.BrokenFrame(2, 6, (int)(t * 20) & 7), 0, 0, 0.9f, 0, true);
                    }
                    return MarkSeconds;
                }
                case MarkBunker:
                {
                    // The ring of plates standing, under whoever walks among them: the fight inside has to be seen.
                    int kind = (int)c.Mark;
                    var ramp = kind == 1 ? FxRamp.Bolt : kind == 2 ? FxRamp.Cold : ArtyBrass;
                    float sink = c.Span < MarkSeconds ? U(t, Math.Max(0, c.Span - 0.35f), Math.Max(0.05f, c.Span)) : 0;
                    int stands = 3 - (int)(3.9f * sink);
                    Put(o, FxShape.Broken, ramp, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(2, 8, (int)(t * 4) & 7), 0, 0, 0.75f * (1 - sink), 0, true);
                    const int plates = 8;
                    for (int i = 0; i < plates; i++)
                    {
                        float a = 90 + 360f / plates * i, x = Cos(a) * R, y = Sin(a) * R * 0.86f;
                        if (sink < 1) ArtyPiece(o, SkillFxArt.ArtyPlate, Math.Max(0, stands), 24, x, y + 6, 0, 1, 0, kind);
                        // One after another catches the light, right round.
                        float v = Frac(t * 1.5f - i / (float)plates);
                        if (v < 0.12f && sink <= 0) Put(o, FxShape.Glint, ramp, 7, 1, x + 3, y + 13, 1 - v / 0.12f);
                    }
                    if (kind == 1 && sink <= 0)
                        for (int k = 0; k < 4; k++)
                        {
                            float at = 0.25f * k;
                            if (!In(t, at, at + 0.14f)) continue;
                            int i = (seed + 3 * k) % plates;
                            float a = 90 + 360f / plates * i, b = a + 360f / plates;
                            Zap(o, t, Cos(a) * R, Sin(a) * R * 0.86f + 12, Cos(b) * R, Sin(b) * R * 0.86f + 12, seed + k, k == 0, 1 - U(t, at + 0.06f, at + 0.14f));
                        }
                    if (kind == 2) ArtyPiece(o, SkillFxArt.ArtyTent, sink > 0 ? 2 : 3, 2.5f * R, 0, 18, 0, (0.5f + 0.08f * Sin(t * 360)) * (1 - sink), 0, 0, 0, false);
                    return MarkSeconds;
                }
                case MarkMission:
                {
                    // The ground the battery is laid on, for as long as shells are still to come: amber, turning, ticking.
                    float span = Math.Max(0.2f, c.Span), left = 1 - U(t, span - 0.35f, span), shown = U(t, 0, 0.15f);
                    int teeth = (int)(t * 10) & 7;
                    Aura(o, ArtyFire, 2.2f * R, 0, 0, (0.4f + 0.12f * Sin(t * 500)) * left * shown, true);
                    ArtyPiece(o, SkillFxArt.ArtyTable, 5, 2 * R, 0, 0, 30 * t, 0.85f * left * shown, 0, 1);
                    Put(o, FxShape.Broken, ArtyFire, SkillFxArt.Even(2 * R + 8), SkillFxArt.BrokenFrame(2, 8, teeth), 0, 0, 0.9f * left * shown, 0, true);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = 45 * i - 40 * t, d = R * (1.12f - 0.18f * Frac(t * 2));
                        Put(o, FxShape.Streak, ArtyFire, 10, 3, Cos(a) * d, Sin(a) * d, left * shown, a + 180, true);
                    }
                    for (int k = 0; k < (int)(span / 0.6f); k++) FxLayers.Shock(o, ArtyBrass, t, 0.6f * k, R, 0, 0, 0.5f, true);
                    return span;
                }
                case MarkFocused:
                {
                    // Every gun's sights on this one: gears locked round its feet and a tooth of brass over its head. The
                    // spotter's shell leaves its flare burning there instead.
                    float wide = Math.Max(20, 2 * R + 14), top = c.MarkY;
                    int turn = (int)(t * 8) & 7;
                    if (c.Mark == 1)
                    {
                        float flick = (int)(t * 18) % 2 == 0 ? 1 : 0.8f;
                        Aura(o, ArtyFire, 48, 0, top + 8, 0.8f * flick);
                        Put(o, FxShape.Glint, ArtyFire, flick > 0.9f ? 15 : 11, 2, 0, top + 8);
                        for (int i = 0; i < 5; i++)
                        {
                            float v = Frac(t * 1.5f + i / 5f);
                            Put(o, FxShape.Ember, ArtyFire, 3, v < 0.6f ? 0 : 1, (Rnd(seed, i, 750) - 0.5f) * (6 + 12 * v), top + 6 - 20 * v, 1 - v, 90);
                            Put(o, FxShape.Smoke, ArtySmoke, 6, (int)(v * 3.9f), 4 * v + (Rnd(seed, i, 751) - 0.5f) * 5, top + 12 + 20 * v, 0.6f * (1 - v));
                        }
                        Put(o, FxShape.Broken, ArtyFire, SkillFxArt.Even(wide), SkillFxArt.BrokenFrame(1, 6, turn), 0, 0, 0.7f, 0, true);
                        return MarkSeconds;
                    }
                    ArtyPiece(o, SkillFxArt.ArtyTable, 5, wide + 14, 0, 0, 40 * t, 0.9f);
                    if (c.Mark == 2)
                    {
                        // 무너지는 방어: hot cracks in the floor it stands on, and its armour going off it in flakes.
                        FxLayers.Splits(o, ArtyFire, 5, 0.3f, 0, 1, wide * 0.8f, 11, 0, 0);
                        for (int i = 0; i < 4; i++)
                        {
                            float v = Frac(t * 1.1f + i / 4f), side = i % 2 == 0 ? 1 : -1;
                            ArtyPiece(o, SkillFxArt.ArtyPlate, 3, 14, side * (R * 0.6f + 14 * v), 4 + top * (0.4f + 0.12f * i) * (1 - v * v) + 8 * GunnerHump(v), side * 300 * v, 1 - U(v, 0.75f, 1), 0, 0, 0, false);
                        }
                    }
                    else if (c.Mark == 4)
                        // 이어 겨누기: links feeling round it for whoever is next.
                        for (int i = 0; i < 12; i++)
                        {
                            float a = i * 30 + 150 * t, d = wide / 2 + 18;
                            Put(o, FxShape.Streak, i % 2 == 0 ? ArtyBrass : ArtyIron, 13, 5, Cos(a) * d, 2 + Sin(a) * d * 0.75f, 1, a + 90, Sin(a) > 0);
                        }
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 45 + 90 * i, d = wide / 2 + 6 + 2 * Sin(t * 720);
                        ArtyPiece(o, SkillFxArt.ArtyGear, i % 2 == 0 ? turn : 7 - turn, 16, Cos(a) * d, Sin(a) * d * 0.75f, 0, 1, 0, 0, 0, Sin(a) > 0);
                    }
                    float bob = 2 * Sin(t * 360);
                    ArtyPiece(o, SkillFxArt.ArtyGear, turn, 24, 0, top + 14 + bob, 0, 1, 0, 0, 0, false, ArtyFire);
                    for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Streak, ArtyFire, 8, 3, side * 3, top + 3 + bob, 1, side > 0 ? 225 : 315);
                    return MarkSeconds;
                }
            }
            return 0;
        }

        // What leaves a gun's muzzle. Its look (Span) is its fork's, x and y where the muzzle is from its foot.
        static float ArtyMuzzle(int kind, int look, bool fed, float x, float y, float face, float dx, float dy, float t, int seed, List<FxStamp> o)
        {
            switch (kind)
            {
                case TurretArt.Mortar:
                {
                    // A cough straight up, a ring of dust off its plate and a round puff standing over it.
                    float up = dx >= 0 ? 72 : 108;
                    var ramp = ArtyFire;
                    Aura(o, ramp, 64, x, y + 6, 0.85f * (1 - U(t, 0.08f, 0.35f)));
                    for (int i = 0; i < (look == TurretArt.Twin ? 2 : 1); i++) ArtyBlastAt(o, t, 0.12f * i, 0.26f, 56, x + (i == 0 ? 0 : -4 * dx), y, up, seed + i, 1, false);
                    Surge(o, ArtyDust, t, 0, 0.36f, 34);
                    Puffs(o, ArtyDust, 5, t, 0, 0.45f, 10, 28, seed, 8, 0.65f);
                    ArtySparks(o, 5, t, 0, x, y, up, 60, 38, seed);
                    GunnerBanks(o, 1, t, 0.08f, 0.5f, x, y + 24, 3, 3, 32, seed, 16, 0.75f, true, false);
                    if (fed) Put(o, FxShape.Glint, ArtyBrass, t < 0.06f ? 13 : 7, 1, x, y, 1 - U(t, 0.06f, 0.16f));
                    return 0.6f;
                }
                case TurretArt.Scatter:
                {
                    // The whole fan at once, out to where it bites.
                    bool cold = look == TurretArt.Charged, wide = look == TurretArt.Twin || look == TurretArt.Long;
                    var ramp = cold ? FxRamp.Cold : ArtyFire;
                    if (t < 0.34f)
                    {
                        float u = t / 0.34f;
                        ArtyPiece(o, SkillFxArt.ArtyFan, (int)(4.9f * u), 56, dx * 32, 4 + dy * 32, face, 1 - 0.3f * u, 0, cold ? 2 : wide ? 1 : 0, 0, true, ramp);
                    }
                    Aura(o, ramp, 80, x + dx * 12, y + dy * 12, 0.85f * (1 - U(t, 0.06f, 0.34f)), true);
                    if (t < 0.09f) Put(o, FxShape.Glint, ramp, t < 0.045f ? 17 : 11, 2, x, y);
                    Fly(o, FxShape.Streak, ramp, 7, 2, 8, t, 0, 0.16f, 10, 58, seed, cx: x, cy: y, aimed: true, cone: wide ? 120 : 74, toward: face);
                    Puffs(o, cold ? FxRamp.Mist : ArtySmoke, 5, t, 0.04f, 0.5f, 6, 26, seed, 10, 0.7f, x + dx * 14, y + dy * 14, 10);
                    FxLayers.Rubble(o, ArtyDust, 3, t, 0, 22, seed, 0, 0);
                    return 0.55f;
                }
                case TurretArt.Siege:
                {
                    // The house itself jumps: flame three ways, a wave over the floor, smoke that stays.
                    float up = face + (dx >= 0 ? 16 : -16);
                    Aura(o, ArtyFire, 208, x, y, 0.95f * (1 - U(t, 0.12f, 0.6f)), true);
                    ArtyBlastAt(o, t, 0, 0.42f, 136, x, y, up, seed, 1, false);
                    Flare(o, ArtyFire, t, 0, 0.2f, 128, x, y, seed);
                    Surge(o, ArtyDust, t, 0, 0.5f, 92);
                    Surge(o, ArtyFire, t, 0, 0.34f, 64);
                    Roller(o, ArtyDust, 6, t, 0.02f, 0.7f, 24, 82, 64, seed, 0, 0, 0.8f);
                    GunnerBanks(o, 3, t, 0.08f, 0.85f, x + dx * 40, y + dy * 30, 24, 14, 72, seed, 26, 0.8f, true);
                    ArtySparks(o, 9, t, 0, x, y, up, 80, 90, seed);
                    ArtyCase(o, t, 0.16f, 0.95f, 28, -dx * 20, 14, -dx * 44, -12);
                    Quake(o, t, 0, 0.14f);
                    return 0.95f;
                }
                case TurretArt.Small:
                    // Four of these bark at once: flame, a glint, one curl of smoke.
                    ArtyBlastAt(o, t, 0, 0.13f, 32, x, y, face, seed, 1, false);
                    Aura(o, ArtyFire, 32, x + dx * 5, y + dy * 5, 0.8f * (1 - U(t, 0.05f, 0.16f)));
                    ArtySparks(o, 2, t, 0, x, y, face, 60, 22, seed);
                    Puffs(o, ArtySmoke, 1, t, 0.05f, 0.35f, 3, 8, seed, 7, 0.6f, x + dx * 6, y + dy * 6, 8);
                    return 0.35f;
                default:
                {
                    bool longer = look == TurretArt.Long, twin = look == TurretArt.Twin;
                    Aura(o, ArtyFire, longer ? 64 : 48, x + dx * 8, y + dy * 8, 0.85f * (1 - U(t, 0.05f, 0.2f)));
                    if (twin) for (int side = -1; side <= 1; side += 2) ArtyBlastAt(o, t, side > 0 ? 0.03f : 0, 0.15f, 32, x - 2 * dx - dy * 3 * side, y - 2 * dy + dx * 2 * side, face, seed + side, 1, false);
                    else ArtyBlastAt(o, t, 0, 0.17f, longer ? 56 : 40, x - 3 * dx, y - 3 * dy, face, seed, 1, false);
                    if (longer && t < 0.12f) Put(o, FxShape.Streak, ArtyFire, 40 - (int)(100 * t), 3, x + dx * 22, y + dy * 22, 1, face);
                    if (t < 0.07f) Put(o, FxShape.Glint, ArtyFire, fed ? 15 : 11, 2, x, y);
                    ArtySparks(o, fed ? 6 : 4, t, 0, x, y, face, 60, fed ? 38 : 28, seed);
                    Puffs(o, ArtySmoke, 3, t, 0.04f, 0.45f, 3, 13, seed, 8, 0.65f, x + dx * 8, y + dy * 8, 10);
                    // The case, hopping out of the breech.
                    if (t < 0.4f)
                    {
                        float u = t / 0.4f, aside = dx >= 0 ? -1 : 1;
                        Put(o, FxShape.Streak, ArtyBrass, 5, 2, aside * (3 + 13 * u), 10 + 12 * GunnerHump(U(u, 0, 0.7f)) - 10 * U(u, 0, 0.7f), 1 - U(u, 0.8f, 1), 900 * u);
                    }
                    return 0.5f;
                }
            }
        }

        // A shell over the floor to where it will burst (the origin): it comes from dx, dy back along length, in span
        // seconds. Its shadow and a ring of brass teeth say where; the burst is the host's own (Hit).
        static float ArtyFalling(int kind, int look, float length, float R, float face, float dx, float dy, float span, float t, int seed, List<FxStamp> o)
        {
            float High(float v) => kind switch
            {
                ShellSiege => 26 * (1 - v) + GunnerHump(v) * (120 + 0.25f * length),
                ShellMortar => 15 * (1 - v) + GunnerHump(v) * (52 + 0.3f * length),
                ShellCluster => 6 * (1 - v) + GunnerHump(v) * 26,
                _ => 0,
            };
            void Spot(float v, out float px, out float py)
            {
                // A mission's shell drops the faster the lower it is.
                float along = kind == ShellMission ? 1 - (float)Math.Pow(v, 1.5f) : 1 - v;
                px = -dx * length * along;
                py = -dy * length * along + High(v);
            }
            float u = U(t, 0, span), near = u * u;
            Spot(u, out float x, out float y);
            Spot(Math.Min(1, u + 0.02f), out float nx, out float ny);
            float way = nx == x && ny == y ? 270 : (float)Math.Atan2(ny - y, nx - x) * Deg;
            float size = kind == ShellSiege ? 40 : kind == ShellMission ? 32 : kind == ShellMortar ? 24 : 16;

            Put(o, FxShape.Shadow, ArtySmoke, SkillFxArt.Even(6 + 0.7f * size * near), 0, kind == ShellMission ? 0 : -dx * length * (1 - u), kind == ShellMission ? 0 : -dy * length * (1 - u), 0.45f + 0.5f * near, 0, true);
            if (kind != ShellCluster) ArtyAim(o, t, 0, 0, R * (1.25f - 0.25f * u), (kind == ShellMortar ? 0.55f : 0.8f) * U(u, 0.05f, 0.3f));
            // Smoke hung along the way it came, thicker the bigger it is.
            int puffs = kind == ShellSiege ? 9 : kind == ShellMission ? 7 : kind == ShellMortar ? 6 : 3;
            for (int i = 0; i < puffs; i++)
            {
                float back = (i + 0.6f) * 0.045f / span, v = u - back;
                if (v < 0) break;
                Spot(v, out float sx, out float sy);
                float old = (i + 1f) / (puffs + 1);
                Put(o, FxShape.Smoke, ArtySmoke, (int)(0.24f * size) + 2 + (int)(5 * old), (int)(old * 3.9f), sx + 3 * (Rnd(seed, i, 752) - 0.5f), sy + 4 * old, 0.8f * (1 - 0.7f * old));
            }
            bool hot = kind == ShellMission || kind == ShellSiege || look == TurretArt.Charged;
            float bx = Cos(way), by = Sin(way);
            if (hot)
            {
                Aura(o, ArtyFire, 1.6f * size, x - bx * size * 0.3f, y - by * size * 0.3f, 0.85f);
                for (int i = 0; i < 3; i++) Put(o, FxShape.Streak, ArtyFire, (int)(size * (0.55f - 0.1f * i)), 3, x - bx * size * (0.5f + 0.2f * i), y - by * size * (0.5f + 0.2f * i), 0.95f - 0.25f * i, way);
            }
            ArtyPiece(o, SkillFxArt.ArtyShell, hot ? 1 : 0, size, x, y, way, 1, 0, look == TurretArt.Charged ? 2 : kind == ShellSiege || kind == ShellMission ? 0 : 1, 0, false, ArtyBrass);
            if (u > 0.86f && kind != ShellCluster) Put(o, FxShape.Glint, ArtyFire, 11, 1, x + bx * size * 0.4f, y + by * size * 0.4f);
            return span + 0.02f;
        }
    }
}
