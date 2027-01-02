using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What the artillerist's guns do to the ground (Docs/PlayerMotion.md 4): what happens at a gun's own foot where it is put
    // up or a skill is laid over the floor (Later), and what every shell of the battery does where it comes down (Hit). The
    // guns themselves are the picture (TurretArt); what is here is sized to them.
    static partial class SkillFx
    {
        // What stands in shade or further off, darkened by a wash.
        const uint ArtyFar = 0xB4BED2u, ArtyDeep = 0x8E9AB4u, ArtyShade = 0x646E8Cu;

        // Up and down again over 0 to 1.
        static float ArtyHump(float u) => 4 * u * (1 - u);

        // One of the class's great shapes (SkillFxArt.New.Artillery.cs), breaking up as it goes.
        static void ArtyPiece(List<FxStamp> o, int kind, int step, float size, float x, float y, float angle = 0, float alpha = 1, float gone = 0, int fill = 0, uint tint = 0, bool ground = true, FxRamp? ramp = null)
        {
            if (gone >= 1 || alpha <= 0) return;
            int worn = gone <= 0 ? 0 : 1 + (int)(2.9f * gone);
            Put(o, FxShape.OfArtillery, ramp ?? ArtyRamp(kind), SkillFxArt.Wide(size), SkillFxArt.ArtyFrame(kind, step, fill, worn), x, y, alpha * (1 - 0.4f * gone), angle, ground, tint);
        }

        static FxRamp ArtyRamp(int kind) => kind switch
        {
            SkillFxArt.ArtySiege or SkillFxArt.ArtyPlate or SkillFxArt.ArtyTent => FxRamp.Steel,
            SkillFxArt.ArtyBlast or SkillFxArt.ArtyFountain or SkillFxArt.ArtyCrater or SkillFxArt.ArtyFan => FxRamp.Powder,
            _ => FxRamp.Brass,
        };

        // The blast out of a muzzle, its root there and its whole length the way the shot goes.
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
            float py = y + (toY - y) * u + (u < 1 ? 16 * ArtyHump(u) : 4 * ArtyHump(U(roll, 0, 0.3f)));
            ArtyPiece(o, SkillFxArt.ArtyShell, 0, size, px, py, 420 * u + 60 * Out(roll), 1 - U(t, until - 0.2f, until), 0, 0, 0, false, ArtyBrass);
        }

        // ---- where a gun goes up, or a skill is laid over the floor ----
        // (Sized to the gun, never to the screen: a gun's foot is some fourteen pixels off its middle, and everything here
        // either happens at that foot or is one thin line that says how far it reaches.)

        // What belongs to no skill: shown under the name of the class's passive (an effect is looked up by a skill's), by Mark.
        public const int ArtyTreadRight = 0, ArtyTreadLeft = 1, ArtyToes = 2, ArtyTumble = 3, ArtyMuzzleGun = 4, ArtyMuzzleCannon = 5, ArtyBurst = 6;

        static float ArtyPlain(int what, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed;
            switch (what)
            {
                case ArtyToes:
                case ArtyTumble:
                {
                    // A roll. Thick where the shoulder and its load go down, a wisp where the toes leave the floor.
                    bool down = what == ArtyTumble;
                    ArtyPush(o, ArtyDust, down ? 7 : 2, t, 0, down ? 0.42f : 0.3f, dx * 4, dy * 4, face + 180, down ? 200 : 50, 3, down ? 19 : 9, seed, down ? 8 : 4, down ? 0.75f : 0.5f);
                    if (down) FxLayers.Rubble(o, ArtyDust, 3, t, 0, 15, seed, dx * 4, dy * 4);
                    return down ? 0.6f : 0.3f;
                }
                case ArtyMuzzleGun:
                case ArtyMuzzleCannon:
                {
                    // A plain shot let go: a tongue no longer than the barrel and gone at once, a thread of smoke going up off the
                    // mouth, and a cannon's kick in the dust behind. The one who fired is never lit out.
                    bool heavy = what == ArtyMuzzleCannon;
                    float tip = heavy ? 17 : 12, tx = dx * tip, ty = Body + 1 + dy * tip;
                    ArtyBlastAt(o, t, 0, heavy ? 0.1f : 0.06f, heavy ? 32 : 16, tx, ty, face, seed, 1, false);
                    ArtySparks(o, heavy ? 4 : 2, t, 0, tx, ty, face, 34, heavy ? 26 : 15, seed);
                    ArtyRise(o, ArtySmoke, heavy ? 3 : 1, t, 0.06f, heavy ? 0.45f : 0.3f, tx, ty + 2, heavy ? 17 : 11, seed, heavy ? 5 : 4, 0.5f);
                    if (heavy) ArtyPush(o, ArtyDust, 4, t, 0.02f, 0.4f, -dx * 5, -dy * 4, face + 180, 70, 3, 17, seed, 6, 0.65f);
                    return heavy ? 0.6f : 0.4f;
                }
                case ArtyBurst:
                {
                    // Where a plain shell ends: its edge out to what it hits, and low enough to see over. A skill's is the tall one.
                    ArtyCraterAt(o, t, 0, 0.5f, 32, 0, 0, seed & 1);
                    Reach(o, ArtyFire, t, 0, c.Radius, 1, 0.22f, true);
                    ArtyFountainAt(o, t, 0, 0.3f, 40, 0, 0, seed & 1);
                    for (int side = 0; side < 2; side++) ArtyPush(o, ArtyDust, 2, t, 0.03f, 0.36f, 0, 0, 25 * (seed & 3) + 180 * side, 100, 0.4f * c.Radius, c.Radius, seed + side, 5, 0.6f);
                    ArtySparks(o, 4, t, 0, 0, 4, 90, 170, 0.9f * c.Radius, seed);
                    FxLayers.Rubble(o, ArtyDust, 2, t, 0, 0.9f * c.Radius, seed, 0, 0);
                    return 0.6f;
                }
                default:
                {
                    // A loaded step: a little dust at the heel that came down, left behind.
                    float side = what == ArtyTreadRight ? 3 : -3;
                    ArtyPush(o, ArtyDust, 2, t, 0, 0.32f, -dx * 2 + dy * side, -dy * 2 - dx * side, face + 180, 70, 1, 7, seed, 4, 0.5f);
                    return 0.32f;
                }
            }
        }

        // Mark: the gun's look (TurretArt), the forks. Dir: the way it faces.
        static float ArtilleryLater(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed, look = (int)c.Mark;
            switch (skill)
            {
                case "gunnery": return ArtyPlain(look, c, t, o);
                case "gun_turret":
                {
                    // Its four legs splay and each foot bites in turn, iron on iron; the dust of it goes outward, clear of the feet, and
                    // the thin ring they stood up in is gone as soon as the last one holds.
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i == 0 ? 40 : i == 1 ? 140 : i == 2 ? 220 : 320, at = 0.08f + 0.07f * i, x = 13 * Cos(a), y = 13 * Sin(a) * 0.62f;
                        if (In(t, at - 0.08f, at + 0.12f))
                        {
                            // Two pieces run together and lock there.
                            float apart = 9 * (1 - U(t, at - 0.08f, at));
                            for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Streak, ArtyIron, 6, 3, x + Cos(a + 90) * side * (apart + 2), y + Sin(a + 90) * side * (apart + 2) * 0.7f, 1 - U(t, at + 0.04f, at + 0.12f), a + 90);
                        }
                        if (In(t, at, at + 0.07f)) Put(o, FxShape.Glint, ArtyBrass, 7, 1, x, y + 1);
                        ArtySparks(o, 2, t, at, x, y + 1, a, 80, 14, seed + i);
                        ArtyPush(o, ArtyDust, 2, t, at, 0.32f, x, y, a, 70, 5, 17, seed + i, 5, 0.6f);
                    }
                    // The last one holds: light and sparks out past the legs, and the dust of the whole gun settling.
                    Warmth(o, ArtyFire, t, 0.06f, 0.6f, 144, 0, 0, 0.8f);
                    Burning(o, ArtyFire, 10, t, 0.29f, 48, seed, 0, 5);
                    ArtyPush(o, ArtyDust, 6, t, 0.29f, 0.45f, 0, 0, 30, 360, 15, 32, seed + 9, 7, 0.65f);
                    if (t < 0.4f) Put(o, FxShape.Broken, ArtyBrass, SkillFxArt.Even(12 + 24 * Out(U(t, 0, 0.18f))), SkillFxArt.BrokenFrame(1, 8, (int)(t * 20) & 7), 0, 0, 0.75f * (1 - U(t, 0.22f, 0.4f)), 0, true);
                    if (look == TurretArt.Long)
                        // The long gun finds its range: three ticks out along the barrel.
                        for (int i = 0; i < 3; i++)
                            if (In(t, 0.3f + 0.05f * i, 0.62f)) Put(o, FxShape.Streak, ArtyBrass, 7 - i, 2, dx * (30 + 9 * i), 8 + dy * (30 + 9 * i), 0.9f * (1 - U(t, 0.5f, 0.62f)), face + 90, true);
                    if (look == TurretArt.Twin && In(t, 0.36f, 0.46f)) for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Glint, ArtyBrass, 7, 1, dx * 12 - dy * 3 * side, 12 + dy * 12 + dx * 3 * side);
                    return 0.85f;
                }
                case "mortar_turret":
                {
                    // The round plate is stamped into the ground: only what was right beside it is thrown up.
                    var hot = look == TurretArt.Charged ? ArtyFire : ArtyBrass;
                    for (int i = 0; i < 8; i++)
                    {
                        float u = (t - 0.05f) / 0.4f, a = 45 * i + 20 * Rnd(seed, i, 764), d = 13 + 6 * Out(U(u, 0, 1)) * (0.6f + 0.6f * Rnd(seed, i, 765));
                        if (u >= 0 && u < 1) Put(o, FxShape.Chunk, ArtyDust, 4 + (i & 1), i & 3, Cos(a) * d, Sin(a) * d * 0.65f + 7 * ArtyHump(u) * (0.5f + 0.5f * Rnd(seed, i, 766)), 1 - U(u, 0.75f, 1), 300 * u);
                    }
                    if (In(t, 0.03f, 0.5f)) Put(o, FxShape.Broken, ArtyDust, 32, SkillFxArt.BrokenFrame(3, 6, seed & 7), 0, -1, 0.9f * (1 - U(t, 0.25f, 0.5f)), 0, true);
                    Warmth(o, ArtyFire, t, 0.04f, 0.6f, 160, 0, 0, 0.85f);
                    ArtyPush(o, ArtyDust, 8, t, 0.05f, 0.5f, 0, 0, 20, 360, 16, 38, seed + 9, 8, 0.7f);
                    ArtySparks(o, 9, t, 0.05f, 0, 3, 90, 230, 42, seed);
                    Burning(o, hot, 8, t, 0.3f, 44, seed, 0, 15, 120, 90);
                    if (In(t, 0.3f, 0.39f)) Put(o, FxShape.Glint, hot, 9, 1, dx * 5, 17);
                    if (look == TurretArt.Twin && In(t, 0.38f, 0.47f)) Put(o, FxShape.Glint, hot, 9, 1, dx * 5 + 4, 17);
                    if (look == TurretArt.Charged) Flames(o, 2, t, 0.1f, 0.9f, 12, seed);
                    return 1f;
                }
                case "scatter_turret":
                {
                    // The plates that hide the bell drop off it; then it is open, and clears its throat: one short fan of sparks.
                    const float at = 0.18f;
                    var ramp = look == TurretArt.Charged ? FxRamp.Cold : ArtyFire;
                    bool wide = look == TurretArt.Twin || look == TurretArt.Long;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float u = (t - 0.04f) / 0.36f;
                        if (u < 0 || u >= 1) continue;
                        float d = 5 + 15 * u;
                        ArtyPiece(o, SkillFxArt.ArtyPlate, 3, 12, dx * 9 - dy * d * side, 9 + dy * 9 + dx * d * side + 9 * ArtyHump(u) - 8 * u, side * 320 * u, 1 - U(u, 0.75f, 1), 0, 0, 0, false);
                    }
                    if (t < 0.34f) Put(o, FxShape.Broken, ArtyBrass, SkillFxArt.Even(10 + 20 * Out(U(t, 0, 0.14f))), SkillFxArt.BrokenFrame(1, 6, (int)(t * 20) & 7), 0, 0, 0.75f * (1 - U(t, 0.18f, 0.34f)), 0, true);
                    if (In(t, at, at + 0.2f))
                    {
                        float u = (t - at) / 0.2f;
                        ArtyPiece(o, SkillFxArt.ArtyFan, (int)(4.9f * u), 72, dx * 46, 6 + dy * 46, face, 1 - 0.4f * u, 0, look == TurretArt.Charged ? 2 : wide ? 1 : 0, 0, true, ramp);
                    }
                    for (int side = -1; side <= 1; side += 2) if (In(t, at, at + 0.07f)) Put(o, FxShape.Glint, ramp, 7, 1, dx * 15 - dy * 5 * side, 9 + dy * 15 + dx * 5 * side);
                    Warmth(o, ramp, t, at, 0.5f, 160, dx * 26, dy * 26, 0.9f);
                    ArtySparks(o, 10, t, at, dx * 14, 8 + dy * 14, face, wide ? 110 : 70, 56, seed);
                    Burning(o, ramp, 10, t, at, 70, seed + 3, dx * 14, 8 + dy * 14, wide ? 120 : 80, face);
                    ArtyPush(o, ArtyDust, 7, t, 0.03f, 0.42f, 0, 0, 0, 360, 13, 30, seed, 7, 0.65f);
                    return 1.15f;
                }
                case "focus_fire":
                {
                    // Four sights far out, once: they close on the one that was named and hand over to the small ones it wears (MarkFocused).
                    const float lockAt = 0.2f;
                    float half = Math.Max(13, R), d = 44 + (half - 44) * Out(U(t, 0, lockAt)), left = 1 - U(t, 0.32f, 0.5f);
                    if (left > 0) ArtySights(o, ArtyFire, 0, 8, d, left, t < lockAt ? 11 : 8, 3);
                    if (In(t, lockAt, lockAt + 0.08f)) Put(o, FxShape.Broken, ArtyBrass, SkillFxArt.Even(2 * half + 8), SkillFxArt.BrokenFrame(1, 4, 0), 0, 8, 0.9f);
                    // The one that was named stands on a lit floor, and sparks are struck off all four sights as they lock.
                    Warmth(o, ArtyFire, t, 0.02f, 0.8f, 144, 0, 0, 0.8f, true);
                    for (int i = 0; i < 4; i++) ArtySparks(o, 4, t, lockAt, Cos(90 * i) * (half + 5), 8 + Sin(90 * i) * (half + 5), 90 * i, 90, 30, seed + i);
                    if (look == 1)
                        // 무너지는 방어: flakes of its armour come away, and drop.
                        for (int i = 0; i < 4; i++)
                        {
                            float u = (t - lockAt - 0.03f * i) / 0.45f, side = i % 2 == 0 ? 1 : -1;
                            if (u >= 0 && u < 1) ArtyPiece(o, SkillFxArt.ArtyPlate, 3, 12, side * (5 + 17 * u), 12 - 3 * i + 12 * ArtyHump(u) - 8 * u, side * 300 * u, 1 - U(u, 0.75f, 1), 0, 0, 0, false);
                        }
                    if (look == 2 && In(t, lockAt, 0.7f))
                        // 이어 겨누기: a short chain whips once round it.
                        for (int i = 0; i < 9; i++)
                        {
                            float a = 200 * Out(U(t, lockAt, 0.45f)) - 16 * i;
                            Put(o, FxShape.Streak, i % 2 == 0 ? ArtyBrass : ArtyIron, 7, 3, Cos(a) * (half + 5), 5 + Sin(a) * (half + 5) * 0.5f, 1 - U(t, 0.5f, 0.7f), a + 90, Sin(a) > 0);
                        }
                    return 1.1f;
                }
                case "ammo_crate":
                {
                    // Down it comes, the catches spring, and the light of what is in it stands up once out of the open lid.
                    const float at = 0.3f;
                    var ramp = look == 1 ? ArtyFire : ArtyBrass;
                    ArtyPush(o, ArtyDust, 8, t, 0.03f, 0.45f, 0, 0, 0, 360, 12, 32, seed, 8, 0.65f);
                    Warmth(o, ArtyFire, t, at - 0.02f, 0.7f, 160, 0, 0, 0.9f);
                    Burning(o, ramp, 10, t, at, 48, seed + 3, 0, 12, 130, 90);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (In(t, at - 0.1f, at - 0.02f)) Put(o, FxShape.Glint, ArtyBrass, 7, 1, side * 6, 5);
                        ArtySparks(o, 2, t, at - 0.1f, side * 6, 5, side > 0 ? 30 : 150, 60, 14, seed + side);
                    }
                    for (int i = -1; i <= 1; i++)
                        if (In(t, at, at + 0.25f)) Put(o, FxShape.Streak, ramp, 24 - 6 * Math.Abs(i), 3, i * 6, 22 + 14 * U(t, at, at + 0.25f), 0.85f * (1 - U(t, at + 0.06f, at + 0.25f)), 90 - 12 * i);
                    FxLayers.Embers(o, ramp, 6, t, at, 32, seed, 0, 12, 100, 90, 0.5f);
                    // The line it reaches to, run out from the crate once; the mark keeps it.
                    Reach(o, ramp, t, at, R, 2, 0.34f, true);
                    return 1.35f;
                }
                case "bunker_field":
                {
                    // Plate after plate stands up out of the floor along the line, edge to edge, and is stamped fast.
                    float ring = Math.Max(24, R);
                    for (int i = 0; i < ArtyWalls; i++)
                    {
                        float at = 0.02f + 0.022f * ArtyTurnOf(i), up = Out(U(t, at, at + 0.14f)), a = 360f / ArtyWalls * i;
                        // (The mark stands in the same place by then.)
                        if (t < at || t > 1.15f || ArtyShared(c.Points, a, ring)) continue;
                        ArtyWallAt(o, a, ring, up, look);
                        ArtyPush(o, ArtyDust, 1, t, at + 0.06f, 0.4f, Cos(a) * ring, Sin(a) * ring * 0.86f, a, 40, 4, 20, seed + i, 7, 0.65f);
                        // Each other plate strikes fire as it is stamped fast, outward.
                        if (i % 2 == 0) ArtySparks(o, 2, t, at + 0.12f, Cos(a) * ring, Sin(a) * ring * 0.86f + 6, a, 80, 28, seed + i);
                        if (i % 4 == 0 && In(t, at + 0.14f, at + 0.21f)) Put(o, FxShape.Glint, ArtyBrass, 7, 1, Cos(a) * ring, Sin(a) * ring * 0.86f + 9);
                    }
                    Warmth(o, look == 1 ? FxRamp.Bolt : look == 2 ? FxRamp.Cold : ArtyFire, t, 0.02f, 0.9f, 2.7f * ring, 0, 0, 0.85f, true);
                    Reach(o, look == 1 ? FxRamp.Bolt : look == 2 ? FxRamp.Cold : ArtyBrass, t, 0, ring, 2, 0.4f, true);
                    if (look == 1 && In(t, 0.5f, 0.64f))
                        for (int i = 0; i < 4; i++) Zap(o, t, Cos(90 * i) * ring, Sin(90 * i) * ring * 0.86f + 10, Cos(90 * i + 45) * ring, Sin(90 * i + 45) * ring * 0.86f + 10, seed + i, i == 0, 0.9f);
                    return 1.4f;
                }
                case "fire_mission":
                {
                    // The ground that is named: one line, run out from the middle to where the shells may still fall.
                    float reach = Math.Max(28, R);
                    Warmth(o, ArtyFire, t, 0.02f, 1.3f, 2.3f * reach, 0, 0, 0.75f);
                    Reach(o, ArtyFire, t, 0.02f, reach, 2, 0.5f, true);
                    if (In(t, 0, 0.3f)) Put(o, FxShape.Glint, ArtyFire, t < 0.08f ? 11 : 7, 1, 0, 2, 1 - U(t, 0.15f, 0.3f));
                    FxLayers.Embers(o, ArtyFire, 4, t, 0.02f, 16, seed, 0, 2, 140, 90, 0.5f);
                    return 1.5f;
                }
                case "siege_cannon":
                {
                    // Bolted down on teeth no wider than its own carriage: they turn while it is built and are gone with the last bolt, before it first fires.
                    const float built = 0.36f;
                    float gone = U(t, built, built + 0.12f);
                    Warmth(o, ArtyFire, t, 0.02f, 0.9f, 208, 0, 0, 0.9f);
                    // The last bolt takes the weight: the ground splits under the trail and its dust is pressed out flat.
                    Upheaval(o, ArtyFire, ArtyDust, t, built, 62, seed + 11, 0, -4, 1, banks: 12, cracks: 8);
                    Burning(o, ArtyFire, 16, t, built, 96, seed + 12, 0, 6);
                    Quake(o, t, built, 0.45f, 0.14f);
                    ArtyPiece(o, SkillFxArt.ArtyGear, (int)(10 * Out(U(t, 0, built))) & 7, 64, 0, -2, 0, 0.9f, gone, 1);
                    for (int k = 0; k < 4; k++)
                    {
                        float at = 0.06f + 0.09f * k, a = 45 + 90 * (k * 3 % 4), x = Cos(a) * 22, y = 2 + Sin(a) * 13;
                        ArtySparks(o, 7, t, at, x, y, 90, 140, 42, seed + k);
                        if (In(t, at, at + 0.08f)) Put(o, FxShape.Glint, ArtyBrass, 9, 1, x, y);
                        ArtyPush(o, ArtyDust, 2, t, at, 0.3f, x, y, a, 80, 4, 15, seed + k, 6, 0.6f);
                    }
                    for (int side = -1; side <= 1; side += 2) ArtySteam(o, 3, t, built - 0.1f, 0.45f, side * 14, 8, side > 0 ? 20 : 160, 20, seed + side);
                    return 2f;
                }
                case "battery":
                {
                    // One small gun down on its square plate: a puff, a glint, and a stroke of brass on the side it looks to.
                    ArtyPush(o, ArtyDust, 5, t, 0.02f, 0.38f, 0, 0, 45, 360, 9, 24, seed, 6, 0.6f);
                    Warmth(o, ArtyFire, t, 0.02f, 0.5f, 152, 0, 0, 0.9f);
                    FxLayers.Splits(o, ArtyFire, 5, t, 0.02f, 0.62f, 32, seed + 4, 0, -2);
                    Spray(o, ArtyFire, SkillFxArt.Outward, t, 0.02f, 0.42f, 112, 0, 0, seed, 0.95f, true);
                    Burning(o, ArtyFire, 7, t, 0.02f, 56, seed + 5, 0, 4);
                    ArtySparks(o, 8, t, 0.04f, 0, 3, 90, 210, 40, seed);
                    for (int i = -1; i <= 1; i++)
                        if (In(t, 0.1f, 0.5f)) Put(o, FxShape.Streak, ArtyBrass, 6, 2, Cos(face + 24 * i) * 15, 1 + Sin(face + 24 * i) * 15 * 0.8f, 0.95f * (1 - U(t, 0.3f, 0.5f)), face + 24 * i + 90, true);
                    if (In(t, 0.1f, 0.18f)) Put(o, FxShape.Glint, ArtyBrass, 7, 1, dx * 8, 8 + dy * 8);
                    return 0.65f;
                }
            }
            return -1;
        }

        // ---- the walls of a bunker ----

        const int ArtyWalls = 16;

        // They come up from both ends at once: the order of the i-th.
        static int ArtyTurnOf(int i) => Math.Min(i, ArtyWalls - i);

        // Whether another bunker (points, from this one's middle) does away with this one's plate at a: inside another there is no
        // edge at all, and of two that touch the one further on keeps its plates.
        static bool ArtyShared(float[] points, float a, float R)
        {
            for (int k = 0; points != null && k + 1 < points.Length; k += 2)
            {
                float ox = points[k], oy = points[k + 1], ax = Cos(a) * R - ox, ay = (Sin(a) * R * 0.86f - oy) / 0.86f, far = (float)Math.Sqrt(ax * ax + ay * ay);
                if (far < R - 7 || far < R + 9 && (ox > 0 || ox == 0 && oy > 0)) return true;
            }
            return false;
        }

        // One plate of the ring, set along it and not across: the near ones stand high and catch the light, the far ones are low and
        // dark behind the guns. up: how much of it is out of the ground. look: 1 live, 2 glass.
        static void ArtyWallAt(List<FxStamp> o, float a, float ring, float up, int look, float alpha = 1, bool lit = false)
        {
            float half = a % 180 / 22.5f;
            int step = (int)(half + 0.5f) & 7, sunk = 3 - Math.Clamp((int)(up * 3.99f), 0, 3);
            bool back = Sin(a) > 0.1f;
            Put(o, FxShape.OfArtillery, look == 1 ? FxRamp.Bolt : look == 2 ? FxRamp.Cold : ArtyBrass, 32, SkillFxArt.ArtyFrame(SkillFxArt.ArtyWall, step, (back ? 1 : 0) + (look == 1 ? 2 : look == 2 ? 4 : 0), sunk),
                Cos(a) * ring, Sin(a) * ring * 0.86f + 6, alpha, 0, true, back && !lit ? 0xB0B8C8u : 0);
        }

        // ---- where a shell comes down ----

        // The way a shell was going when it burst, put behind the point of Mark by whoever sets the burst going (ArtyWay, WorldView):
        // the whole part is the look.
        public static float ArtyWay(int look, float dir)
        {
            float round = dir / 360;
            return look + 0.05f + 0.9f * (round - (float)Math.Floor(round));
        }

        // Every burst of the class: one line that says how far it bit, a flash no bigger than a man and gone at once, earth or fire
        // out of the middle, the dust, a few stones. weight: 1 a mortar's, 2 a field gun's, 3 the great one's. way: the way it was
        // going (the fire and the dust then go on that way), or below 0 straight down.
        static void ArtyImpact(List<FxStamp> o, float t, float R, float way, int seed, int weight, bool hot = false)
        {
            ArtyCraterAt(o, t, 0, 0.55f + 0.2f * weight, weight == 3 ? 64 : weight == 2 ? 48 : 40, 0, 0, seed & 1);
            Reach(o, ArtyFire, t, 0, R, 1 + Math.Min(2, weight), 0.26f + 0.03f * weight, true);
            // A mortar's is brief, for there are many; the field gun's and the great one's light the ground past their reach.
            if (weight == 1)
            {
                Warmth(o, ArtyFire, t, 0, 0.36f, 2.9f * R, 0, 0, 0.85f);
                Burning(o, ArtyFire, 7, t, 0, 1.25f * R, seed + 3, 0, 4);
            }
            if (weight > 1)
            {
                Warmth(o, ArtyFire, t, 0, 0.35f + 0.1f * weight, (2.6f + 0.5f * weight) * R, 0, 0, 1);
                Burning(o, ArtyFire, 6 + 4 * weight, t, 0, (1.1f + 0.15f * weight) * R, seed + 3, 0, 4);
                if (t < 0.4f) FxLayers.Light(o, ArtyFire, 2 * R, 0.9f * (1 - t / 0.4f), 0, 4);
            }
            if (t < 0.07f) Put(o, FxShape.Glint, ArtyFire, t < 0.035f ? 11 + 3 * weight : 9, 2, 0, 5, 0.9f);
            if (way >= 0)
            {
                // Torn forward along the way it came in, and the dust swept after it: nothing round about this one.
                ArtyBlastAt(o, t, 0, 0.34f, 96, -Cos(way) * 16, 4 - Sin(way) * 16, way, seed);
                ArtyFountainAt(o, t, 0.02f, 0.4f, 80, 0, 0, 4 + (seed & 1), ground: true);
                ArtyPush(o, ArtyDust, 7, t, 0.03f, 0.55f, 0, 0, way, 110, 8, 1.15f * R, seed, 9, 0.8f);
                ArtyPush(o, ArtySmoke, 5, t, 0.1f, 0.6f, 0, 4, way, 70, 4, 0.8f * R, seed + 5, 11, 0.7f);
                ArtySparks(o, 6, t, 0, 0, 4, way, 80, 1.1f * R, seed);
            }
            else
            {
                float size = weight == 3 ? 144 : weight == 2 ? 112 : 80;
                ArtyFountainAt(o, t, 0, 0.36f + 0.05f * weight, size, 0, 0, hot ? 4 + (seed & 1) : seed & 1, ground: true);
                if (weight > 1)
                    // Fire beside the earth, lower and a moment behind it, to each side.
                    for (int s = -1; s <= 1; s += 2) ArtyFountainAt(o, t, 0.03f + 0.02f * (s + 1), 0.34f, size * 0.55f, s * R * 0.5f, -2, 4 + (seed + s & 1), ground: true);
                // Two banks of dust, and a gap between them.
                for (int side = 0; side < 2; side++) ArtyPush(o, ArtyDust, 2 + weight, t, 0.03f, 0.45f + 0.08f * weight, 0, 0, 25 * (seed & 3) + 180 * side, 120, 0.35f * R, R, seed + side, 6 + weight, 0.7f);
                ArtySparks(o, 3 + weight, t, 0, 0, 4, 90, 170, 0.9f * R, seed);
            }
            FxLayers.Rubble(o, ArtyDust, 2 + 2 * weight, t, 0, 0.9f * R, seed, 0, 0);
            if (weight > 1) Quake(o, t, 0, 0.04f * weight);
        }

        static float ArtilleryHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed, look = (int)c.Mark;
            float behind = c.Mark - look;
            switch (skill)
            {
                case "gun_turret":
                case "battery":
                {
                    // A round going home. Small, and never white for long: eight guns on one enemy must still leave it to be seen.
                    if (t < 0.06f) Put(o, FxShape.Glint, ArtyFire, skill == "battery" ? 7 : 9, 1, 0, 0, 0.85f);
                    Warmth(o, ArtyFire, t, 0, 0.16f, skill == "battery" ? 48 : 64, 0, -6, 0.6f);
                    ArtySparks(o, skill == "battery" ? 3 : 5, t, 0, 0, 0, face + 180, 120, 26, seed);
                    ArtyPush(o, ArtySmoke, 1, t, 0.03f, 0.25f, 0, 0, face, 40, 2, 7, seed, 5, 0.5f);
                    return 0.4f;
                }
                case "shell_shot":
                {
                    if (R < 20)
                    {
                        // One of the four small ones it scatters.
                        ArtyCraterAt(o, t, 0, 0.6f, 24, 0, 0, seed & 1);
                        Reach(o, ArtyFire, t, 0, R, 2, 0.24f, true);
                        ArtyFountainAt(o, t, 0, 0.32f, 40, 0, 0, seed & 1);
                        ArtySparks(o, 4, t, 0, 0, 3, 90, 200, 20, seed);
                        FxLayers.Rubble(o, ArtyDust, 2, t, 0, R, seed, 0, 0);
                        return 0.7f;
                    }
                    ArtyImpact(o, t, R, behind > 0.01f ? 360 * (behind - 0.05f) / 0.9f : 90, seed, 2);
                    if (look == 1)
                        // The ground stays broken where the heavy one went in.
                        FxLayers.Splits(o, ArtyFire, 5, t, 0.03f, 1f, 0.9f * R, seed, 0, 0);
                    return 1.05f;
                }
                case "mortar_turret":
                {
                    bool fire = look == TurretArt.Charged;
                    ArtyImpact(o, t, R, -1, seed, 1, fire);
                    if (fire) Flames(o, 5, t, 0.08f, 1.15f, 0.8f * R, seed);
                    return fire ? 1.2f : 1.05f;
                }
                case "fire_mission":
                {
                    // (They come one after another into the same ground: each is over before the next but one.)
                    ArtyImpact(o, t, R, -1, seed, 2);
                    return 1f;
                }
                case "siege_cannon":
                {
                    ArtyImpact(o, t, R, -1, seed, 3);
                    // The one shell that turns the ground over: cracks past its reach, a bank of earth rolled outward, sparks over the floor.
                    Upheaval(o, ArtyFire, ArtyDust, t, 0.01f, 1.35f * R, seed, 0, 0, 1, banks: 15, cracks: 11);
                    for (int s = -1; s <= 1; s += 2) ArtyFountainAt(o, t, 0.04f, 0.3f, 72, s * 0.95f * R, -2, 4 + (seed + s & 1), ground: true);
                    Burning(o, ArtyFire, 16, t, 0.02f, 2.1f * R, seed + 9, 0, 6);
                    Quake(o, t, 0.02f, 0.4f, 0.14f);
                    ArtyRise(o, ArtySmoke, 4, t, 0.25f, 0.7f, 0, 8, 40, seed, 9, 0.6f);
                    return 1.25f;
                }
                case "ammo_crate":
                {
                    // The crate itself: fire, and what was in it going off as it flies.
                    ArtyImpact(o, t, R, -1, seed, 2, true);
                    for (int i = 0; i < 5; i++)
                    {
                        float u = (t - 0.02f) / (0.4f + 0.06f * i), a = 72 * i + 40 * Rnd(seed, i, 767), d = R * (0.5f + 0.5f * Rnd(seed, i, 768)) * u;
                        if (u >= 0 && u < 1) ArtyPiece(o, SkillFxArt.ArtyShell, 1, 16, Cos(a) * d, 6 + Sin(a) * d * 0.7f + 20 * ArtyHump(u), a + 600 * u * (i % 2 == 0 ? 1 : -1), 1 - U(u, 0.8f, 1), 0, 1, 0, false);
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float u = (t - 0.02f) / 0.5f;
                        if (u >= 0 && u < 1) ArtyPiece(o, SkillFxArt.ArtyPart, SkillFxArt.PartCrate, 16, side * 30 * u, 6 + 18 * ArtyHump(u), side * 420 * u, 1 - U(u, 0.8f, 1), 0, 0, 0, false);
                    }
                    return 1.15f;
                }
                case "move_turrets":
                {
                    // The battery is down on its new ground: one line for how far the blow went; dropped on purpose, the floor gives.
                    bool heavy = look == 1;
                    Reach(o, heavy ? ArtyFire : ArtyBrass, t, 0, R, heavy ? 3 : 2, 0.3f, true);
                    Warmth(o, ArtyFire, t, 0, 0.5f, 2.6f * R, 0, 0, heavy ? 1 : 0.85f);
                    Burning(o, ArtyFire, heavy ? 14 : 10, t, 0, 1.2f * R, seed + 3, 0, 4);
                    FxLayers.Splits(o, heavy ? ArtyFire : ArtyDust, heavy ? 6 : 4, t, 0, heavy ? 0.9f : 0.6f, (heavy ? 0.95f : 0.7f) * R, seed, 0, 0);
                    ArtyPush(o, ArtyDust, heavy ? 10 : 8, t, 0, 0.5f, 0, 0, 0, 360, 0.5f * R, 1.15f * R, seed, heavy ? 10 : 8, 0.7f);
                    FxLayers.Rubble(o, ArtyDust, heavy ? 6 : 3, t, 0, 0.8f * R, seed, 0, 0);
                    ArtySparks(o, 5, t, 0, 0, 4, 90, 260, 24, seed);
                    if (heavy) Quake(o, t, 0, 0.12f);
                    return 0.95f;
                }
                case "detonate":
                {
                    // One gun and its powder. Its own line, its own column of fire, and the dark left between it and the next one. (The
                    // pieces of the gun itself, leg and barrel, are thrown by MarkWreck, which knows what stood here.)
                    bool full = look == 2;
                    ArtyCraterAt(o, t, 0, 1.3f, 40, 0, 0, seed & 1);
                    Reach(o, ArtyFire, t, 0.02f, R, 3, 0.34f, true);
                    Warmth(o, ArtyFire, t, 0, 0.7f, 3.2f * R, 0, 0, 1);
                    Burning(o, ArtyFire, 12, t, 0, 1.35f * R, seed + 3, 0, 6);
                    if (t < 0.07f) Put(o, FxShape.Glint, ArtyFire, 17, 2, 0, 8);
                    ArtyFountainAt(o, t, 0, 0.4f, full ? 96 : 80, 0, 0, 4 + (seed & 1), ground: true);
                    for (int s = -1; s <= 1; s += 2) FxLayers.Ball(o, ArtyFire, t, 0.03f + 0.03f * (s + 1), R * (full ? 0.36f : 0.3f), seed + s + 1, s * R * 0.5f, -2 * s, true);
                    for (int side = 0; side < 2; side++) ArtyPush(o, ArtySmoke, 3, t, 0.12f, 0.6f, 0, 4, 40 * (seed & 3) + 180 * side, 90, 6, 0.6f * R, seed + side, 9, 0.65f);
                    // What burns longest is small.
                    for (int i = 0; i < 6; i++)
                    {
                        float u = (t - 0.2f - 0.05f * i) / 0.7f, a = 60 * i + 50 * Rnd(seed, i, 769), d = R * (0.2f + 0.6f * Rnd(seed, i, 770));
                        if (u >= 0 && u < 1) Put(o, FxShape.Ember, ArtyFire, 3, u < 0.5f ? 0 : 1, Cos(a) * d, Sin(a) * d * 0.8f + 10 * u, 1 - u, 90);
                    }
                    if (look == 1)
                        // 되쓰는 부품: what can be used again turns round in the air and comes back to one spot.
                        for (int i = 0; i < 4; i++)
                        {
                            float u = U(t, 0.35f + 0.05f * i, 0.95f), a = 90 * i + 30, d = 0.7f * R * (1 - u * u);
                            if (t > 0.35f + 0.05f * i && u < 1) Put(o, FxShape.Glint, ArtyBrass, 7, 1, Cos(a) * d, 8 + Sin(a) * d * 0.7f + 14 * ArtyHump(u), 1);
                        }
                    Quake(o, t, 0, 0.1f);
                    return 1.4f;
                }
            }
            return -1;
        }
    }
}
