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
            MarkCrate = "mark_arty_crate", MarkBunker = "mark_arty_bunker", MarkMission = "mark_arty_mission", MarkFocused = "mark_arty_focused",
            MarkWreck = "mark_arty_wreck", MarkSight = "mark_arty_sight", MarkBunkerStruck = "mark_arty_bunker_struck";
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
                case MarkShell:
                {
                    // (Points: where the middle of a fire mission is from here, MarkY how far it reaches. The side this one falls to is
                    // ticked on its line.)
                    float falls = Math.Max(0.1f, c.Span);
                    if (c.MarkY > 0 && c.Points != null)
                    {
                        float mx = c.Points[0], my = c.Points[1], side = (float)Math.Atan2(-my, -mx) * Deg, drawn = U(t, 0, 0.08f) * (1 - U(t, falls - 0.06f, falls));
                        for (int i = -1; i <= 1; i++)
                        {
                            float a = side + 9 * i;
                            Put(o, FxShape.Streak, ArtyFire, i == 0 ? 12 : 8, 3, mx + Cos(a) * (c.MarkY - 5), my + Sin(a) * (c.MarkY - 5), drawn, a + 180, true);
                        }
                    }
                    return ArtyFalling((int)c.Mark, (int)c.MarkX, c.Length, R, face, dx, dy, falls, t, seed, o);
                }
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
                    float toX = dx * c.Length, toY = dy * c.Length;
                    if (c.Mark <= 0)
                    {
                        // Off the ground: a scuff where it stood, one chain from there to where it is going, paid in from behind the gun
                        // as it goes, its end at the gun's own ring; and where it is going, a thin plate laid ready that is gone when it
                        // is down. (A gun newly put up has neither chain nor plate.)
                        ArtyPush(o, ArtyDust, 4, t, 0, 0.3f, 0, 0, face + 180, 200, 4, 13, seed, 5, 0.6f);
                        const float flown = 0.45f;
                        if (c.Length > 4 && t < flown)
                        {
                            float u = t / flown;
                            ArtyChain(o, toX * u, toY * u + 8 + 30 * ArtyHump(u), toX, toY + 3, 0.9f);
                            Put(o, FxShape.Broken, ArtyIron, 30, SkillFxArt.BrokenFrame(3, 5, 0), toX, toY, 0.9f * U(t, 0, 0.06f), 0, true);
                            for (int i = 0; i < 4; i++) Put(o, FxShape.Dot, ArtyBrass, 2, 3, toX + 10 * Cos(45 + 90 * i), toY + 7 * Sin(45 + 90 * i), 1, 0, true);
                        }
                        return 0.5f;
                    }
                    // Down on it again (1), or down for good on purpose (2): one short knock, over at once.
                    bool heavy = c.Mark > 1;
                    if (t < 0.2f) Put(o, FxShape.Broken, heavy ? ArtyFire : ArtyBrass, SkillFxArt.Even(18 + (heavy ? 22 : 14) * Out(t / 0.2f)), SkillFxArt.BrokenFrame(3, 7, seed & 7), 0, 0, 1 - U(t, 0.08f, 0.2f), 0, true);
                    for (int side = 0; side < 2; side++) ArtyPush(o, ArtyDust, 3, t, 0, 0.35f, 0, 0, 180 * side, 110, 11, heavy ? 28 : 21, seed + side, 6, 0.65f);
                    FxLayers.Rubble(o, ArtyDust, heavy ? 5 : 3, t, 0, heavy ? 26 : 18, seed, 0, 0);
                    ArtySparks(o, 4, t, 0, 0, 2, 90, 260, 18, seed);
                    return 0.6f;
                }
                case MarkFolded:
                    // Folded up and taken away: a puff of dust, a few screws, its last breath of steam.
                    ArtyPush(o, ArtyDust, 5, t, 0, 0.4f, 0, 0, 0, 360, 5, 16, seed, 6, 0.65f);
                    ArtyNuts(o, 3, t, 0.02f, 0.5f, 0, 6, 18, seed, 8);
                    ArtySteam(o, 3, t, 0.03f, 0.45f, 0, 8, 90, 18, seed);
                    return 0.6f;
                case MarkSight:
                {
                    // The great barrel has stopped: one short line out of its mouth, for as long as it takes to read.
                    float shown = U(t, 0, 0.04f) * (1 - U(t, 0.2f, 0.32f));
                    for (int i = 0; i < 3; i++) Put(o, FxShape.Streak, ArtyFire, 8 - 2 * i, 2, c.MarkX + dx * (8 + 11 * i), c.MarkY + dy * (8 + 11 * i), 0.9f * shown, face);
                    if (t < 0.1f) Put(o, FxShape.Glint, ArtyFire, 7, 1, c.MarkX, c.MarkY);
                    return 0.34f;
                }
                case MarkWreck:
                {
                    // A gun blown up under its own powder: for a blink it glows through, then what it was made of goes up and out in one
                    // short arc, each piece to be known (a leg, the long barrel, the torn bell, the belt), and where it stood its foot
                    // lies scorched.
                    int kind = (int)c.Mark;
                    if (t < 0.08f)
                    {
                        ArtyPiece(o, SkillFxArt.ArtyPart, kind == TurretArt.Scatter ? SkillFxArt.PartBelt : SkillFxArt.PartTube, 24, 0, 10, 0, 1, 0, 1, 0, false, ArtyFire);
                        ArtyPiece(o, SkillFxArt.ArtyPart, kind == TurretArt.Scatter ? SkillFxArt.PartBell : SkillFxArt.PartBarrel, 24, dx * 12, 12 + dy * 12, face, 1, 0, 1, 0, false, ArtyFire);
                    }
                    ArtyPiece(o, SkillFxArt.ArtyPart, SkillFxArt.PartBase, kind == TurretArt.Siege ? 48 : 24, 0, -1, 0, 0.75f * (1 - U(t, 1f, 1.3f)), 0, t < 0.35f ? 1 : 0);
                    int big = kind switch { TurretArt.Scatter => SkillFxArt.PartBell, TurretArt.Mortar => SkillFxArt.PartTube, _ => SkillFxArt.PartBarrel };
                    int other = kind switch { TurretArt.Scatter => SkillFxArt.PartBelt, TurretArt.Gun => SkillFxArt.PartLeg, _ => SkillFxArt.PartPlate };
                    float size = kind == TurretArt.Siege ? 32 : kind == TurretArt.Small ? 16 : 24, toSelf = (float)Math.Atan2(c.MarkY, c.MarkX) * Deg;
                    bool near = c.MarkX * c.MarkX + c.MarkY * c.MarkY is > 1 and < 64 * 64;
                    for (int i = 0; i < 5; i++)
                    {
                        float life = 0.46f + 0.06f * i, u = (t - 0.03f) / life, a = 72 * i + 30 * Rnd(seed, i, 771) + 20, far = (kind == TurretArt.Siege ? 52 : 34) * (0.7f + 0.3f * Rnd(seed, i, 772));
                        if (u < 0) continue;
                        // (None of it across whoever set it off.)
                        if (near && Cos(a - toSelf) > 0.45f) a += 180;
                        float rest = Math.Min(1, u), left = 1 - U(t, 0.85f, 1.15f);
                        int part = i == 0 ? big : i == 1 ? other : kind == TurretArt.Gun || kind == TurretArt.Scatter ? i == 2 && kind == TurretArt.Scatter ? SkillFxArt.PartPlate : SkillFxArt.PartLeg : SkillFxArt.PartPlate;
                        ArtyPiece(o, SkillFxArt.ArtyPart, part, i == 0 ? size : 16, Cos(a) * far * rest, 8 * (1 - rest) + Sin(a) * far * 0.7f * rest + (i < 2 ? 26 : 18) * ArtyHump(rest), a + (i % 2 == 0 ? 1 : -1) * 400 * rest, left, 0, u < 0.25f ? 1 : 0, 0, u >= 0.55f, ArtyFire);
                    }
                    ArtyRise(o, ArtySmoke, 3, t, 0.2f, 0.6f, 0, 6, 24, seed, 6, 0.5f);
                    return 1.3f;
                }
                case MarkCrate:
                {
                    // Its reach on the floor, one thin line that does not move; what is in it goes, round by round, to every gun it reaches
                    // and is taken in there with a spark.
                    bool blast = c.Mark > 0, last = c.Span < MarkSeconds;
                    float left = last ? 1 - U(t, Math.Max(0, c.Span - 0.3f), Math.Max(0.05f, c.Span)) : 1;
                    var ramp = blast ? ArtyFire : ArtyBrass;
                    for (int i = 0; i < 24; i++) Put(o, FxShape.Streak, ramp, 7, 2, Cos(i * 15) * R, Sin(i * 15) * R, 0.75f * left, i * 15 + 90, true);
                    int guns = c.Points == null ? 0 : Math.Min(5, c.Points.Length / 2);
                    for (int i = 0; i < guns; i++)
                        for (int k = 0; k < 2; k++)
                        {
                            float gx = c.Points[2 * i], gy = c.Points[2 * i + 1] + 8, v = (t - 0.5f * k - 0.08f * i) / 0.34f;
                            if (v < 0) continue;
                            if (v < 1) ArtyPiece(o, SkillFxArt.ArtyShell, 0, 12, gx * v, 9 + (gy - 9) * v + 16 * ArtyHump(v), (float)Math.Atan2(gy - 9 + 16 * 4 * (1 - 2 * v), gx) * Deg, left, 0, 1, 0, false);
                            else if (v < 1.3f)
                            {
                                Put(o, FxShape.Glint, ArtyBrass, v < 1.15f ? 9 : 7, 1, gx, gy, left);
                                for (int j = 0; j < 3; j++) Put(o, FxShape.Dot, ArtyBrass, 2, 3, gx + Cos(90 + 60 * (j - 1)) * 26 * (v - 1), gy + Sin(90 + 60 * (j - 1)) * 26 * (v - 1), left);
                            }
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
                    // The ring of plates standing along its own line, which is as thin as it can be and does not move: the near plates high
                    // and bright, the far ones low and dark, earth at their feet, a little light in the cracks between. Where two bunkers
                    // meet (Points: the others) only one of them stands.
                    int kind = (int)c.Mark;
                    var ramp = kind == 1 ? FxRamp.Bolt : kind == 2 ? FxRamp.Cold : ArtyBrass;
                    float sink = c.Span < MarkSeconds ? U(t, Math.Max(0, c.Span - 0.35f), Math.Max(0.05f, c.Span)) : 0;
                    for (int i = 0; i < ArtyWalls; i++)
                    {
                        float a = 360f / ArtyWalls * i, between = a + 180f / ArtyWalls;
                        bool shared = ArtyShared(c.Points, a, R);
                        Put(o, FxShape.Streak, ramp, 8, 1, Cos(between) * R, Sin(between) * R * 0.86f, (shared ? 0.35f : 0.8f) * (1 - sink), (float)Math.Atan2(Cos(between) * 0.86f, -Sin(between)) * Deg, true);
                        if (shared || sink >= 1) continue;
                        ArtyWallAt(o, a, R, 1 - sink, kind);
                        // The light in the crack runs slowly round.
                        float lit = Frac(t - i / (float)ArtyWalls);
                        if (i % 2 == 0 && lit < 0.2f && sink <= 0) Put(o, FxShape.Dot, ramp, 2, 3, Cos(between) * R, Sin(between) * R * 0.86f + 4, 0.8f * (1 - lit / 0.2f), 0, true);
                    }
                    if (kind == 1 && sink <= 0)
                        for (int k = 0; k < 4; k++)
                        {
                            float at = 0.25f * k;
                            if (!In(t, at, at + 0.14f)) continue;
                            float a = 45 * ((seed + 3 * k) % 8), b = a + 45;
                            Zap(o, t, Cos(a) * R, Sin(a) * R * 0.86f + 12, Cos(b) * R, Sin(b) * R * 0.86f + 12, seed + k, k == 0, 0.9f * (1 - U(t, at + 0.06f, at + 0.14f)));
                        }
                    if (kind == 2) ArtyPiece(o, SkillFxArt.ArtyTent, sink > 0 ? 2 : 3, 2.5f * R, 0, 18, 0, (0.3f + 0.05f * Sin(t * 360)) * (1 - sink), 0, 0, 0, false);
                    return MarkSeconds;
                }
                case MarkBunkerStruck:
                {
                    // Struck from that side (Dir): only the plates there flash along their upper edge and go out again.
                    const float lasts = 0.3f;
                    int kind = (int)c.Mark;
                    var ramp = kind == 1 ? FxRamp.Bolt : kind == 2 ? FxRamp.Cold : ArtyBrass;
                    float left = 1 - U(t, 0.1f, lasts);
                    for (int i = 0; i < ArtyWalls; i++)
                    {
                        float a = 360f / ArtyWalls * i, off = Math.Abs(Frac((a - face) / 360 + 0.5f) - 0.5f) * 360;
                        if (off > 50 || ArtyShared(c.Points, a, R)) continue;
                        float x = Cos(a) * R, y = Sin(a) * R * 0.86f, along = (float)Math.Atan2(Cos(a) * 0.86f, -Sin(a)) * Deg, near = (1 - off / 90) * left;
                        Put(o, FxShape.Streak, ramp, 14, 3, x, y + 12, near, along, true);
                        Put(o, FxShape.Streak, ramp, 12, 1, x, y + 2, 0.7f * near, along, true);
                        if (off < 20 && t < 0.1f) Put(o, FxShape.Glint, ramp, 9, 1, x, y + 10);
                    }
                    ArtySparks(o, 3, t, 0.01f, dx * R, dy * R * 0.86f + 10, c.Dir * Deg, 90, 26, seed);
                    return lasts;
                }
                case MarkMission:
                {
                    // The ground the battery is laid on, for as long as shells are still to come: one line, and nothing inside it but the
                    // next shell's own ring (ArtyFalling, which also says on this line which side it falls to).
                    float span = Math.Max(0.2f, c.Span), left = 1 - U(t, span - 0.35f, span), shown = U(t, 0, 0.15f);
                    for (int i = 0; i < 32; i++) Put(o, FxShape.Streak, ArtyFire, 8, 2, Cos(i * 11.25f) * R, Sin(i * 11.25f) * R, 0.85f * left * shown, i * 11.25f + 90, true);
                    return span;
                }
                case MarkFocused:
                {
                    // The one every gun is on: four small sights over its head and a spot between them, that go where it goes. At the
                    // word the line of every gun runs in to it once; after that there is only what the guns do.
                    float top = c.MarkY + 1 + Sin(t * 360), turn = (int)(t * 8) & 7;
                    int guns = c.Points == null ? 0 : Math.Min(8, c.Points.Length / 2);
                    if (t < 0.35f)
                        for (int i = 0; i < guns; i++)
                        {
                            float gx = c.Points[2 * i], gy = c.Points[2 * i + 1] + 10, length = (float)Math.Sqrt(gx * gx + (gy - 10) * (gy - 10)), line = (float)Math.Atan2(10 - gy, -gx) * Deg;
                            if (length < 16) continue;
                            for (int k = 0; k < 6; k++)
                            {
                                float v = (k + 0.5f) / 6, lit = U(t, 0.14f * v, 0.14f * v + 0.03f) * (1 - U(t, 0.2f, 0.35f));
                                Put(o, FxShape.Streak, ArtyFire, 9, 2, gx * (1 - v), gy + (10 - gy) * v, 0.8f * lit, line);
                            }
                        }
                    if (c.Mark == 1)
                    {
                        // The spotter's shell leaves its flare burning there instead.
                        Put(o, FxShape.Glint, ArtyFire, (int)(t * 18) % 2 == 0 ? 11 : 9, 2, 0, top);
                        for (int i = 0; i < 4; i++)
                        {
                            float v = Frac(t * 1.5f + i / 4f);
                            Put(o, FxShape.Ember, ArtyFire, 2, v < 0.6f ? 0 : 1, (Rnd(seed, i, 750) - 0.5f) * (4 + 10 * v), top - 14 * v, 1 - v, 90);
                            Put(o, FxShape.Smoke, ArtySmoke, 4, (int)(v * 3.9f), 3 * v, top + 5 + 14 * v, 0.5f * (1 - v));
                        }
                        return MarkSeconds;
                    }
                    float open = 3 + 1.2f * Math.Abs(Sin(t * 360));
                    ArtySights(o, ArtyBrass, 0, top, open, 1, 7, 3);
                    for (int i = 0; i < 4; i++) Put(o, FxShape.Dot, ArtyFire, 3, 3, Cos(90 * i) * (open + 1), top + Sin(90 * i) * (open + 1));
                    Put(o, FxShape.Dot, ArtyFire, 3, 3, 0, top);
                    // Its feet are only lit at the four corners: whose it is stands over its head.
                    float wide = Math.Max(18, 2 * R + 10);
                    Put(o, FxShape.Broken, ArtyBrass, SkillFxArt.Even(wide), SkillFxArt.BrokenFrame(1, 4, 0), 0, 0, 0.7f, 0, true);
                    if (c.Mark == 2)
                        // 무너지는 방어: its armour going off it in flakes.
                        for (int i = 0; i < 3; i++)
                        {
                            float v = Frac(t * 1.1f + i / 3f), side = i % 2 == 0 ? 1 : -1;
                            ArtyPiece(o, SkillFxArt.ArtyPlate, 3, 10, side * (R * 0.6f + 10 * v), 4 + c.MarkY * (0.4f + 0.12f * i) * (1 - v * v) + 6 * ArtyHump(v), side * 300 * v, 1 - U(v, 0.75f, 1), 0, 0, 0, false);
                        }
                    else if (c.Mark == 4)
                        // 이어 겨누기: a short chain feeling round it for whoever is next.
                        for (int i = 0; i < 7; i++)
                        {
                            float a = 180 * t - 17 * i, d = wide / 2 + 4;
                            Put(o, FxShape.Streak, i % 2 == 0 ? ArtyBrass : ArtyIron, 7, 3, Cos(a) * d, 2 + Sin(a) * d * 0.7f, 1 - i * 0.08f, a + 90, Sin(a) > 0);
                        }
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
                    // A cough straight up: a short flame, and its smoke goes after the shell.
                    float up = dx >= 0 ? 78 : 102;
                    for (int i = 0; i < (look == TurretArt.Twin ? 2 : 1); i++) ArtyBlastAt(o, t, 0.12f * i, 0.16f, 32, x + (i == 0 ? 0 : -4 * dx), y, up, seed + i, 1, false);
                    Warmth(o, ArtyFire, t, 0, 0.32f, 112, 0, 0, 0.8f);
                    ArtyPush(o, ArtyDust, 6, t, 0, 0.4f, 0, 0, 0, 360, 14, 30, seed, 7, 0.65f);
                    ArtySparks(o, 6, t, 0, x, y, up, 50, 44, seed);
                    ArtyRise(o, ArtySmoke, 3, t, 0.05f, 0.45f, x, y + 6, 24, seed, 6, 0.6f);
                    if (fed && t < 0.12f) Put(o, FxShape.Glint, ArtyBrass, t < 0.06f ? 9 : 7, 1, x, y);
                    return 0.6f;
                }
                case TurretArt.Scatter:
                {
                    // Both lips of the bell flash, and the whole fan is out at once: its two outermost pellets draw the edges of what it
                    // can hit, every pellet a bright head and an orange tail.
                    bool cold = look == TurretArt.Charged, wide = look == TurretArt.Twin || look == TurretArt.Long;
                    var ramp = cold ? FxRamp.Cold : ArtyFire;
                    float half = wide ? 60 : 40;
                    Warmth(o, ramp, t, 0, 0.3f, 144, dx * 30, dy * 30, 0.85f);
                    Burning(o, ramp, 6, t, 0.02f, 62, seed, x, y, 2 * half, face);
                    if (t < 0.05f) for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Glint, ramp, 9, 1, x - dy * 6 * side, y + dx * 6 * side);
                    if (In(t, 0.02f, 0.2f))
                    {
                        float u = (t - 0.02f) / 0.18f;
                        ArtyPiece(o, SkillFxArt.ArtyFan, (int)(4.9f * u), 64, x + dx * 30, y + dy * 30, face, 0.9f - 0.4f * u, 0, cold ? 2 : wide ? 1 : 0, 0, true, ramp);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float u = (t - 0.02f) / 0.17f, a = face - half + 2 * half * i / 7f;
                        if (u < 0 || u >= 1) break;
                        bool edge = i == 0 || i == 7;
                        float d = (edge ? 42 : 34 + 8 * Rnd(seed, i, 773)) * Out(u), cx = Cos(a), cy = Sin(a);
                        Put(o, FxShape.Streak, ramp, edge ? 15 : 8, 2, x + cx * (d - (edge ? 8 : 4)), y + cy * (d - (edge ? 8 : 4)), (edge ? 0.9f : 0.75f) * (1 - U(u, 0.7f, 1)), a);
                        Put(o, FxShape.Dot, cold ? FxRamp.Cold : ArtyBrass, 2, 3, x + cx * d, y + cy * d, 1 - U(u, 0.8f, 1));
                    }
                    ArtyRise(o, cold ? FxRamp.Mist : ArtySmoke, 3, t, 0.1f, 0.4f, x, y + 2, 16, seed, 6, 0.6f);
                    ArtyPush(o, ArtyDust, 3, t, 0, 0.35f, -dx * 9, -dy * 7, face + 180, 80, 3, 14, seed, 5, 0.6f);
                    return 0.55f;
                }
                case TurretArt.Siege:
                {
                    // One heavy shot: all the flame forward, all the dust back where the wheels ran to.
                    Warmth(o, ArtyFire, t, 0, 0.65f, 352, dx * 40, dy * 40, 1);
                    ArtyBlastAt(o, t, 0, 0.34f, 176, x - 6 * dx, y - 6 * dy, face, seed);
                    for (int side = -1; side <= 1; side += 2) ArtyBlastAt(o, t, 0.02f, 0.26f, 80, x - 4 * dx, y - 4 * dy, face + 52 * side, seed + side);
                    Spray(o, ArtyFire, SkillFxArt.Outward, t, 0, 0.5f, 256, x + dx * 30, y + dy * 30, seed, 0.95f, true);
                    // The ground cracks under the trail, and what it was standing on is thrown out behind.
                    FxLayers.Splits(o, ArtyFire, 7, t, 0, 0.9f, 58, seed + 6, -dx * 14, -dy * 14 - 2);
                    Roller(o, ArtyDust, 9, t, 0.01f, 0.6f, 20, 66, 40, seed + 7, -dx * 44, -dy * 44, 0.8f);
                    ArtyBlastAt(o, t, 0, 0.16f, 56, x - 6 * dx, y - 6 * dy, face, seed, 1, false);
                    Burning(o, ArtyFire, 24, t, 0, 160, seed + 3, x, y, 64, face);
                    if (t < 0.06f) Put(o, FxShape.Glint, ArtyFire, 15, 3, x, y);
                    for (int side = -1; side <= 1; side += 2) ArtyPush(o, ArtyDust, 4, t, 0.01f, 0.5f, -dx * 14 - dy * 11 * side, -dy * 10 + dx * 9 * side, face + 180, 50, 4, 40, seed + side, 9, 0.8f);
                    ArtyRise(o, ArtySmoke, 5, t, 0.1f, 0.6f, x + dx * 6, y + dy * 6, 30, seed, 8, 0.6f);
                    ArtySparks(o, 7, t, 0, x, y, face, 50, 64, seed);
                    ArtyCase(o, t, 0.16f, 0.95f, 24, -dx * 16, 14, -dx * 40, -12);
                    Quake(o, t, 0, 0.3f);
                    return 0.95f;
                }
                case TurretArt.Small:
                    // Four of these bark one after another: a lick of flame and a curl of smoke.
                    Warmth(o, ArtyFire, t, 0, 0.24f, 112, dx * 16, dy * 16, 0.9f);
                    ArtySparks(o, 4, t, 0, x, y, face, 50, 42, seed);
                    ArtyBlastAt(o, t, 0, 0.13f, 48, x - 2 * dx, y - 2 * dy, face, seed);
                    ArtyBlastAt(o, t, 0, 0.09f, 24, x - 2 * dx, y - 2 * dy, face, seed, 1, false);
                    if (t < 0.05f) Put(o, FxShape.Glint, ArtyFire, 7, 1, x, y);
                    ArtyRise(o, ArtySmoke, 1, t, 0.06f, 0.3f, x, y + 2, 10, seed, 4, 0.5f);
                    return 0.35f;
                default:
                {
                    bool longer = look == TurretArt.Long, twin = look == TurretArt.Twin;
                    Warmth(o, ArtyFire, t, 0, 0.2f, longer ? 96 : 80, dx * 14, dy * 14, 0.7f);
                    if (twin) for (int side = -1; side <= 1; side += 2) ArtyBlastAt(o, t, side > 0 ? 0.03f : 0, 0.08f, 24, x - 2 * dx - dy * 3 * side, y - 2 * dy + dx * 2 * side, face, seed + side, 1, false);
                    else ArtyBlastAt(o, t, 0, longer ? 0.1f : 0.08f, longer ? 32 : 24, x - 2 * dx, y - 2 * dy, face, seed, 1, false);
                    // The line of its fire, thin, for a blink.
                    int line = longer ? 38 : 26;
                    if (t < 0.07f) Put(o, FxShape.Streak, ArtyFire, line, 1, x + dx * (line / 2 + 6), y + dy * (line / 2 + 6), 0.9f * (1 - U(t, 0.03f, 0.07f)), face);
                    if (t < 0.05f) Put(o, FxShape.Glint, ArtyFire, fed ? 11 : 9, 1, x, y);
                    ArtySparks(o, fed ? 6 : 4, t, 0, x, y, face, 50, fed ? 40 : 32, seed);
                    ArtyRise(o, ArtySmoke, 2, t, 0.07f, 0.38f, x - dx * 3, y - dy * 3 + 3, 15, seed, 5, 0.5f);
                    // The case, hopping out of the breech.
                    if (t < 0.4f)
                    {
                        float u = t / 0.4f, aside = dx >= 0 ? -1 : 1;
                        Put(o, FxShape.Streak, ArtyBrass, 5, 2, aside * (3 + 13 * u), 10 + 12 * ArtyHump(U(u, 0, 0.7f)) - 10 * U(u, 0, 0.7f), 1 - U(u, 0.8f, 1), 900 * u);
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
                ShellSiege => 26 * (1 - v) + ArtyHump(v) * (120 + 0.25f * length),
                ShellMortar => 15 * (1 - v) + ArtyHump(v) * (52 + 0.3f * length),
                ShellCluster => 6 * (1 - v) + ArtyHump(v) * 26,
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

            Put(o, FxShape.Shadow, ArtySmoke, SkillFxArt.Even(6 + 0.7f * size * near), 0, kind == ShellMission ? 0 : -dx * length * (1 - u), kind == ShellMission ? 0 : -dy * length * (1 - u), 0.35f + 0.3f * near, 0, true);
            // Just before it lands the very middle goes dark: that is where.
            if (kind != ShellCluster && u > 0.5f) Put(o, FxShape.Shadow, FxRamp.Shade, SkillFxArt.Even(8 + 0.55f * size * U(u, 0.5f, 1)), 0, 0, 0, 0.9f * U(u, 0.5f, 0.85f), 0, true);
            if (kind != ShellCluster) ArtyAim(o, t, 0, 0, R * (1.25f - 0.25f * u), kind == ShellMortar ? 0.55f * U(u, 0.3f, 0.45f) : 0.8f * U(u, 0.05f, 0.3f));
            // Going up it leaves a thread of smoke; coming down, a short bright streak and nothing that could hide where.
            bool rising = kind != ShellMission && kind != ShellCluster && u < 0.5f;
            int puffs = rising ? kind == ShellSiege ? 6 : 4 : 0;
            for (int i = 0; i < puffs; i++)
            {
                float v = u - (i + 0.6f) * 0.045f / span;
                if (v < 0) break;
                Spot(v, out float sx, out float sy);
                float old = (i + 1f) / (puffs + 1);
                Put(o, FxShape.Smoke, ArtySmoke, 4 + (kind == ShellSiege ? 2 : 0) + (int)(2 * old), (int)(old * 3.9f), sx, sy + 3 * old, 0.55f * (1 - 0.8f * old));
            }
            bool hot = kind == ShellMission || kind == ShellSiege || look == TurretArt.Charged;
            float bx = Cos(way), by = Sin(way);
            if (hot)
            {
                for (int i = 0; i < 3; i++) Put(o, FxShape.Streak, ArtyFire, (int)(size * (0.5f - 0.12f * i)), 3 - i, x - bx * size * (0.5f + 0.25f * i), y - by * size * (0.5f + 0.25f * i), 0.9f - 0.25f * i, way);
            }
            else if (!rising) Put(o, FxShape.Streak, ArtyBrass, (int)(0.7f * size), 2, x - bx * size * 0.7f, y - by * size * 0.7f, 0.9f, way);
            ArtyPiece(o, SkillFxArt.ArtyShell, hot ? 1 : 0, size, x, y, way, 1, 0, look == TurretArt.Charged ? 2 : kind == ShellSiege || kind == ShellMission ? 0 : 1, 0, false, ArtyBrass);
            if (u > 0.5f && kind != ShellCluster) Put(o, FxShape.Glint, ArtyFire, u > 0.86f ? 11 : 7, 1, x + bx * size * 0.4f, y + by * size * 0.4f);
            return span + 0.02f;
        }
    }
}
