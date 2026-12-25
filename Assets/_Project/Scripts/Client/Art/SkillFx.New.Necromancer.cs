using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The necromancer's reworked effects (Docs/PlayerMotion.md 3, 4): the dead do the work. Hands, ribs and skulls of
    // bone come up out of the floor, pale souls are always being drawn in rather than thrown out, and what is poisoned is
    // a murky green. The times are the motions' (HeroArt.Skills.Necromancer.cs).
    static partial class SkillFx
    {
        static partial void NecromancerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = NecromancerCast(skill, c, t, o); break;
                case FxProgram.Hit: life = NecromancerHit(skill, c, t, o); break;
                case FxProgram.Shot: life = NecromancerShot(skill, c, t, o); break;
                case FxProgram.Loop: life = NecromancerLoop(skill, c, t, o); break;
            }
        }

        // A hand of bone, as big as it is asked to be: the wrist at (x, y), the palm along `angle`, every finger of three
        // bones bending toward `side` (1 counter-clockwise) by `curl` (0 open, 1 a fist). What is under `floor` is still in
        // the earth. `broken` (0..1) lets it come apart.
        static void NecromancerHand(List<FxStamp> o, FxRamp ramp, float x, float y, float angle, float scale, float curl, int side, float alpha = 1, float spread = 1,
            float floor = -999, float broken = 0, int seed = 1, int fingers = 4, int joints = 3)
        {
            int n = 0;
            void Joint(float ax, float ay, float along, float length)
            {
                n++;
                float mx = ax + Cos(along) * length / 2, my = ay + Sin(along) * length / 2;
                if (my < floor) return;
                float seen = alpha;
                if (broken > 0)
                {
                    // Each bone lets go in its own time, drops, turns and is gone.
                    float u = U(broken, 0.45f * Rnd(seed, n, 71), 0.55f + 0.45f * Rnd(seed, n, 72));
                    mx += (Rnd(seed, n, 73) - 0.5f) * 26 * u;
                    my += 7 * u - 26 * u * u;
                    along += (Rnd(seed, n, 74) - 0.5f) * 260 * u;
                    seen *= u < 0.7f ? 1 : 1 - (u - 0.7f) / 0.3f;
                    if (u >= 1) return;
                }
                Put(o, FxShape.Bone, ramp, Math.Clamp((int)Math.Round(length + 2), 5, 20), LongBone, mx, my, seen, along);
            }
            for (int i = 0; i < fingers; i++)
            {
                float at = fingers == 1 ? 0 : i / (float)(fingers - 1) * 2 - 1;
                float palm = 13 * scale * (1 - 0.1f * Math.Abs(at)), along = angle + at * 24 * spread;
                Joint(x, y, along, palm);
                float px = x + Cos(along) * palm, py = y + Sin(along) * palm;
                along = angle + at * 17 * spread;
                for (int k = 0; k < joints; k++)
                {
                    float length = scale * (joints == 3 ? 9.5f - 2 * k : 12 - 3 * k) * (1 - 0.12f * Math.Abs(at));
                    along += side * curl * (joints == 3 ? 62 : 80);
                    Joint(px, py, along, length);
                    px += Cos(along) * length;
                    py += Sin(along) * length;
                }
            }
            // The thumb, on the side the fingers close to, coming to meet them.
            float thumb = angle + side * (62 * spread + 6), tx = x + Cos(angle + side * 40) * 3 * scale, ty = y + Sin(angle + side * 40) * 3 * scale;
            Joint(tx, ty, thumb, 9 * scale);
            tx += Cos(thumb) * 9 * scale;
            ty += Sin(thumb) * 9 * scale;
            Joint(tx, ty, thumb - side * (18 + 46 * curl), 8 * scale);
        }

        // A rib standing up out of the floor at (x, y), its tip curved over toward `inward`.
        static void NecromancerRib(List<FxStamp> o, FxRamp ramp, float x, float y, float height, int inward, float alpha = 1)
        {
            int size = Math.Min(24, 4 * (int)Math.Round(height / 4));
            if (size >= 4) Put(o, FxShape.Bone, ramp, size, inward > 0 ? RibRight : RibLeft, x, y + size / 2f, alpha);
        }

        // Bones flying in to the body from out of the floor round it, each on its own bend, and stopping where it belongs.
        static void NecromancerBonesIn(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float until, float reach, float cy, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float start = from + (until - from) * 0.4f * Rnd(seed, i, 81), u = (t - start) / (until - start);
                if (u < 0 || u >= 1) continue;
                float angle = i * 360f / count + 30 * Rnd(seed, i, 82), e = u * u * u, r = reach * (0.75f + 0.25f * Rnd(seed, i, 83)) * (1 - e);
                float lift = 13 * (float)Math.Sin(Math.PI * Math.Min(1, u * 1.1f));
                Put(o, FxShape.Bone, ramp, 7 + 2 * (i % 3), LongBone, Cos(angle + 90 * e) * r, cy * e + Sin(angle + 90 * e) * r * 0.6f + lift, Math.Min(1, u * 8), angle + 420 * u);
            }
        }

        // The skull of whatever keeps the dead, drawn in soul light in the air: a dome, two burning eyes, a jaw of bones that
        // drops open once and shakes. It comes up out of the dark and goes the same way, piece by piece.
        static void NecromancerGreatSkull(List<FxStamp> o, float t, float from, float until, float x, float y, int seed)
        {
            if (!In(t, from, until)) return;
            float rise = Out(U(t, from, from + 0.16f)), gone = U(t, until - 0.5f, until), jaw = 11 * Out(U(t, from + 0.14f, from + 0.3f)) * (1 - U(t, from + 0.62f, from + 0.72f)) + 3 * U(gone, 0, 0.6f);
            float shake = In(t, from + 0.16f, from + 0.62f) ? (float)Math.Sin(t * 100) : 0;
            x += shake;
            y += -26 * (1 - rise);
            float dome = rise * (1 - U(gone, 0.4f, 1));
            Put(o, FxShape.Moon, Wraith, 32, 250, x, y - 1, dome, 90);
            for (int side = -1; side <= 1; side += 2)
            {
                float lit = rise * (1 - U(gone, 0.7f, 1));
                Put(o, FxShape.Fireball, FxRamp.Violet, 18, ((int)(t * 13) + side) & 3, x + side * 12, y - 3, 0.85f * lit, 90 + side * 24);
                Put(o, FxShape.Fireball, Wraith, 11, ((int)(t * 16) + side) & 3, x + side * 12, y - 4, lit, 90 + side * 24);
                // The socket's rim, the cheek under it, and the corner of the jaw.
                Put(o, FxShape.Edge, Wraith, 22, 1, x + side * 12, y - 3, dome);
                Put(o, FxShape.Bone, Wraith, 14, LongBone, x + side * 21, y - 15, dome, side * 40);
                Put(o, FxShape.Bone, Wraith, 14, LongBone, x + side * 17, y - 27 - 0.6f * jaw, dome, side * 72);
            }
            Put(o, FxShape.Shard, FxRamp.Violet, 7, 2, x, y - 13, dome, 90);
            for (int i = 0; i < 6; i++)
            {
                float own = 1 - U(gone, 0.1f * i, 0.1f * i + 0.3f), at = (i - 2.5f) * 5;
                Put(o, FxShape.Bone, Wraith, 8, LongBone, x + at, y - 22 - 0.12f * at * at * 0.3f, rise * own, 90);
                if (i < 5) Put(o, FxShape.Bone, Wraith, 7, LongBone, x + at + 2.5f, y - 30 - jaw, rise * own, 90);
            }
            Put(o, FxShape.Bone, Wraith, 20, LongBone, x - 7, y - 35 - jaw, dome, -10);
            Put(o, FxShape.Bone, Wraith, 20, LongBone, x + 7, y - 35 - jaw, dome, 10);
        }

        // Souls let go: wisps rising from about a place, swaying, thinning to nothing.
        static void NecromancerSoulsUp(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float until, float radius, float rise, int seed, float cx = 0, float cy = 0, int size = 5)
        {
            for (int i = 0; i < count; i++)
            {
                float start = from + (until - from) * 0.5f * Rnd(seed, i, 91), own = (until - from) * (0.35f + 0.15f * Rnd(seed, i, 92)), u = (t - start) / own;
                if (u < 0 || u >= 1) continue;
                float angle = Rnd(seed, i, 93) * 360, r = radius * (float)Math.Sqrt(Rnd(seed, i, 94)), sway = (float)Math.Sin(t * 7 + i * 1.7f);
                Put(o, FxShape.Wisp, ramp, u < 0.6f ? size : Math.Max(3, size - 2), ((int)(t * 12) + i) & 3, cx + Cos(angle) * r + sway * 3, cy + Sin(angle) * r * 0.6f + rise * Out(u),
                    Math.Min(1, u * 8) * (1 - U(u, 0.55f, 1)), 90 + 24 * (float)Math.Cos(t * 7 + i * 1.7f));
            }
        }

        static float NecromancerCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            // Where the claw goes into the earth: ahead and to the left, on the floor.
            float gx = dx * 8 - dy * 4, gy = -3 + (dy * 8 + dx * 4) * 0.8f;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: a soul torn up out of the floor into the claw and thrown.
                case "soul_bolt":
                {
                    float hx = dx * 11, hy = Body + dy * 10;
                    SoulsIn(o, Wraith, 5, t, -0.02f, 0.12f, 9, 20, seed, -dx * 4, Body + 3, 5, 80);
                    if (In(t, 0.05f, 0.12f)) Put(o, FxShape.Bone, Wraith, 9, LitSkull, hx, hy);
                    Ring(o, Wraith, t, 0.06f, 8, 1, 0.08f, 0.2f, hx, hy);
                    Fly(o, FxShape.Wisp, Wraith, 3, 0, 5, t, 0.06f, 0.3f, 3, 20, seed, cx: hx, cy: hy, aimed: true, cone: 80, toward: face);
                    Fly(o, FxShape.Bone, Ivory, 5, LongBone, 3, t, 0.06f, 0.36f, 2, 13, seed + 2, hop: 6, cx: hx, cy: hy - 2, aimed: true, cone: 150, toward: face);
                    if (In(t, 0.03f, 0.3f)) FxLayers.Light(o, Wraith, 26, 0.7f * (1 - U(t, 0.08f, 0.3f)), hx, hy);
                    return 0.6f;
                }
                // 3: every soul kept is drunk down in one draught: a funnel of them turning into the open mouth.
                case "soul_drink":
                {
                    const float sup = 0.11f, done = 0.62f;
                    float mouth = 15;
                    for (int i = 0; i < 16; i++)
                    {
                        float start = i * 0.022f, u = (t - start) / 0.3f;
                        if (u < 0 || u >= 1) continue;
                        float turn = i * 67 + 330 * u, wide = 30 * (1 - u) * (1 - u) + 1.5f, x = Cos(turn) * wide, y = mouth + 30 * (1 - u) + Sin(turn) * wide * 0.4f;
                        bool lost = i % 5 == 2;
                        if (lost) Put(o, FxShape.Bone, Wraith, u < 0.7f ? 9 : 7, LitSkull, x, y, Math.Min(1, u * 7));
                        else Put(o, FxShape.Wisp, Wraith, u < 0.45f ? 7 : u < 0.8f ? 5 : 3, (int)(t * 12 + i) & 3, x, y, Math.Min(1, u * 7), turn + 90 - 40 * u);
                    }
                    if (t < 0.36f) Put(o, FxShape.Broken, Wraith, SkillFxArt.Even(70 - 50 * U(t, 0, 0.36f)), SkillFxArt.BrokenFrame(1, 5, (int)(t * 20)), 0, -2, 0.4f + 0.5f * U(t, 0, 0.2f), 0, true);
                    if (In(t, sup, sup + 0.14f)) Put(o, FxShape.Glint, Wraith, 7, 1, 0, mouth, 1 - U(t, sup + 0.06f, sup + 0.14f));
                    // What each swallow does further down.
                    for (int k = 0; k < 3; k++) Ring(o, FxRamp.Heal, t, 0.24f + 0.12f * k, 8 + 3 * k, k == 2 ? 2 : 1, 0.1f, 0.28f, 0, Body - k);
                    Float(o, FxShape.Plus, FxRamp.Heal, 5, 0, 5, t, 0.34f, 0.9f, 10, 16, seed, 0, 6);
                    Float(o, FxShape.Dot, Wraith, 1, 2, 6, t, 0.3f, 0.9f, 12, 14, seed + 3, 0, 4);
                    FxLayers.Light(o, Wraith, 30, 0.75f * (1 - U(t, 0.35f, done)), 0, mouth);
                    if (t >= 0.22f) FxLayers.Light(o, FxRamp.Heal, 26, 0.6f * (1 - U(t, 0.5f, 0.85f)), 0, Body);
                    return 0.92f;
                }
                // 5: the claw goes in, the floor splits from it, and what it has hold of comes up by the soul.
                case "raise_skeleton":
                {
                    const float grip = 0.05f, up = 0.24f, high = 0.41f;
                    // The claw is lit on its way down.
                    if (t < grip) Put(o, FxShape.Glint, Wraith, 9, 1, gx, gy + 14 * (1 - U(t, 0, grip)));
                    FxLayers.Splits(o, Wraith, 5, t, grip, 0.78f, 18, seed, gx, gy);
                    FxLayers.Rubble(o, Ivory, 3, t, grip, 12, seed, gx, gy);
                    Ring(o, Wraith, t, grip, 13, 2, 0.1f, 0.3f, gx, gy, true);
                    Puffs(o, Ivory, 3, t, grip, 0.45f, 2, 10, seed, 6, 0.6f, gx, gy, 5);
                    if (In(t, up, 0.7f))
                    {
                        // A rope of soul, floor to claw, twisting as it is drawn out.
                        float lift = 22 * Out(U(t, up, high)), gone = U(t, 0.55f, 0.7f);
                        for (int i = 0; i < 6; i++)
                        {
                            float k = i / 5f;
                            if (k < gone) continue;
                            float s = (float)Math.Sin(k * 7 - t * 22) * 3 * (1 - k * 0.5f);
                            Put(o, FxShape.Wisp, Wraith, i == 5 ? 7 : 5, ((int)(t * 14) + i) & 3, gx + s, gy + lift * k, 1, 90 + 30 * (float)Math.Cos(k * 7 - t * 22));
                        }
                    }
                    NecromancerSoulsUp(o, Wraith, 5, t, 0.36f, 0.85f, 9, 20, seed, gx, gy + 6, 3);
                    FxLayers.Light(o, Wraith, 28, 0.7f * U(t, 0, grip) * (1 - U(t, 0.5f, 0.8f)), gx, gy + 4);
                    return 0.85f;
                }
                // 8: the staff's foot turns the lock; a spine of ribs runs out through the floor to where it is wanted.
                case "bone_prison":
                {
                    const float slam = 0.065f;
                    float sx = dx * 7, sy = -3 + dy * 6;
                    // The foot of the staff catches the light before it lands.
                    if (t < slam) Put(o, FxShape.Glint, Wraith, 9, 1, sx, sy + 8 * (1 - U(t, 0, slam)));
                    FxLayers.Shock(o, Ivory, t, slam, 13, sx, sy, 0.28f, true);
                    FxLayers.Splits(o, Ivory, 3, t, slam, 0.68f, 14, seed, sx, sy);
                    for (int i = 5; i >= 0; i--)
                    {
                        int k = dy > 0 ? i : 5 - i;
                        float from = slam + 0.022f * k, age = t - from, far = 17 + 10 * k;
                        if (age < 0 || age >= 0.32f) continue;
                        int hand = (k & 1) == 0 ? 1 : -1;
                        NecromancerRib(o, Ivory, sx + dx * far - dy * 4 * hand, sy + dy * far + dx * 4 * hand, (10 + k) * Out(U(age, 0, 0.06f)) * (1 - U(age, 0.2f, 0.32f)), -hand * (dy < -0.3f ? -1 : 1));
                        if (age < 0.2f) Put(o, FxShape.Smoke, Ivory, 6, (int)(age * 20), sx + dx * far, sy + dy * far - 1, 0.5f);
                    }
                    if (In(t, 0.115f, 0.36f)) Put(o, FxShape.Broken, Wraith, SkillFxArt.Even(26), SkillFxArt.BrokenFrame(2, 4, (int)(U(t, 0.115f, 0.245f) * 6)), sx, sy, 1 - U(t, 0.26f, 0.36f), 0, true);
                    FxLayers.Light(o, Wraith, 24, 0.55f * (1 - U(t, 0.15f, 0.45f)), sx, sy + 6);
                    return 0.7f;
                }
                // 11: the stone writes the sign in the air, and the sign goes out after the one it names.
                case "curse":
                {
                    float px = dx * 25, py = Body + 3 + dy * 22;
                    if (In(t, 0.06f, 0.6f))
                    {
                        float drawn = U(t, 0.1f, 0.38f), off = U(t, 0.44f, 0.6f);
                        Put(o, FxShape.Broken, FxRamp.Violet, SkillFxArt.Even(22 + 14 * off), SkillFxArt.BrokenFrame(2, 6, (int)(t * 18)), px, py, 1 - off);
                        if (drawn > 0) Put(o, FxShape.Rune, FxRamp.Violet, 20, 0, px, py, drawn * (1 - off), -t * 160);
                        if (In(t, 0.14f, 0.5f)) Put(o, FxShape.Bone, Gloom, 9, LitSkull, px, py, U(t, 0.14f, 0.24f) * (1 - U(t, 0.42f, 0.5f)));
                        // The stone's own spark, going round.
                        if (In(t, 0.14f, 0.38f)) Put(o, FxShape.Glint, FxRamp.Violet, 5, 1, px + 11 * Cos(face - 90 + 1500 * (t - 0.14f)), py + 11 * Sin(face - 90 + 1500 * (t - 0.14f)));
                    }
                    SoulsIn(o, Gloom, 8, t, 0, 0.42f, 14, 30, seed, px, py, 5, 100);
                    Fly(o, FxShape.Wisp, Gloom, 5, 1, 6, t, 0.4f, 0.32f, 6, 46, seed + 4, cx: px, cy: py, aimed: true, cone: 26, toward: face);
                    Ring(o, FxRamp.Violet, t, 0.06f, 12, 1, 0.1f, 0.3f, 0, -2, true);
                    FxLayers.Light(o, FxRamp.Violet, 30, 0.65f * U(t, 0.03f, 0.1f) * (1 - U(t, 0.4f, 0.7f)), px, py);
                    return 0.76f;
                }
                // 15: the fists come apart and something between them tears.
                case "corpse_explosion":
                {
                    const float rip = 0.07f;
                    if (t < rip) Put(o, FxShape.Bone, Ivory, 9, Skull, dx * 6, Body + dy * 5);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (!In(t, rip, 0.42f)) continue;
                        // Half the ribs in each fist, trailing threads of what held them.
                        float u = U(t, rip, 0.14f), px = -dy * side * 13 * Out(u), py = Body + 2 + dx * side * 11 * Out(u);
                        float seen = 1 - U(t, 0.3f, 0.42f);
                        for (int k = 0; k < 3; k++) Put(o, FxShape.Bone, Ivory, 9, LongBone, px + (k - 1) * 3, py + 3 - 3 * k - 30 * U(t, 0.2f, 0.42f) * U(t, 0.2f, 0.42f), seen, face + 90 + side * (k - 1) * 34);
                    }
                    if (In(t, rip, 0.2f)) Put(o, FxShape.Cut, Murk, 22, t < 0.12f ? 1 : 5, dx * 4, Body + 1 + dy * 3, 1, face + 90);
                    Fly(o, FxShape.Dot, FxRamp.Blood, 1, 2, 8, t, rip, 0.36f, 3, 24, seed, hop: 6, cx: dx * 3, cy: Body);
                    Ring(o, Murk, t, rip, 17, 2, 0.1f, 0.3f, 0, Body);
                    // What was in it goes up off the hands.
                    NecromancerSoulsUp(o, Murk, 4, t, 0.16f, 0.6f, 11, 16, seed, 0, Body, 3);
                    FxLayers.Light(o, Murk, 30, 0.7f * U(t, rip - 0.03f, rip) * (1 - U(t, 0.14f, 0.4f)), 0, Body);
                    return 0.6f;
                }
                // 19: bones out of the floor all round, in to the body at once, and shut on it.
                case "bone_armor":
                {
                    const float shut = 0.29f, fist = 0.34f;
                    FxLayers.Splits(o, Wraith, 5, t, 0.02f, 0.6f, 30, seed, 0, -3);
                    if (t < shut) Put(o, FxShape.Broken, Ivory, SkillFxArt.Even(68 - 44 * U(t, 0, shut)), SkillFxArt.BrokenFrame(2, 6, (int)(t * 26)), 0, -3, 0.9f, 0, true);
                    NecromancerBonesIn(o, Ivory, 14, t, 0.02f, shut, 34, Body, seed);
                    if (In(t, shut - 0.03f, 0.8f))
                    {
                        // The plates, too big for a moment, then home.
                        float big = 1 + 0.5f * (1 - U(t, shut - 0.03f, fist)), seen = 1 - U(t, 0.6f, 0.8f);
                        NecromancerPlates(o, t, big, seen);
                    }
                    if (In(t, fist, fist + 0.16f)) Put(o, FxShape.Glint, Wraith, t < fist + 0.06f ? 11 : 7, 2, dx * 4, Body + dy * 3, 1 - U(t, fist + 0.08f, fist + 0.16f));
                    Ring(o, Ivory, t, shut, 17, 2, 0.08f, 0.28f, 0, Body);
                    FxLayers.Shock(o, Wraith, t, fist, 22, 0, -3, 0.34f, true);
                    Fly(o, FxShape.Chunk, Ivory, 2, 0, 8, t, shut, 0.34f, 9, 26, seed + 5, hop: 7, cy: 5);
                    NecromancerSoulsUp(o, Wraith, 6, t, fist, 0.98f, 12, 18, seed, 0, 2, 3);
                    FxLayers.Light(o, Wraith, 34, 0.75f * U(t, 0.05f, fist) * (1 - U(t, 0.42f, 0.8f)), 0, Body);
                    return 1;
                }
                case "life_drain": return NecromancerDrainFx(c, t, o);
                case "skeleton_mage": return NecromancerMageFx(c, t, o);
                case "plague": return NecromancerPlagueFx(c, t, o);
                case "army_of_dead": return NecromancerArmyFx(c, t, o);
                case "soul_harvest": return NecromancerHarvestFx(c, t, o);
                default: return -1;
            }
        }

        // The armour as it is worn: ribs shut round the trunk from both sides, two spurs of bone standing off either shoulder.
        static void NecromancerPlates(List<FxStamp> o, float t, float big, float alpha)
        {
            float breath = 0.5f * (float)Math.Sin(t * 4.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = 0; k < 2; k++)
                    Put(o, FxShape.Bone, Ivory, 7, LongBone, side * (5.5f + breath * 0.6f - k) * big, 3.2f + 3.4f * k * big, alpha, side * (24 - 6 * k));
                for (int k = 0; k < 2; k++)
                    Put(o, FxShape.Bone, Ivory, 7 - 2 * k, side > 0 ? RibRight : RibLeft, side * (6.5f + 2.5f * k + breath * 0.6f) * big, Body + 2.5f - 1.5f * k + 4 * (big - 1) + breath * 0.4f, alpha, -side * (14 + 22 * k));
            }
        }

        // 23: a hand as big as they are, all soul, shot out to the full reach on an arm of bones; it shuts, and it is
        // hauled home in three pulls with what it has torn out.
        static float NecromancerDrainFx(in FxContext c, float t, List<FxStamp> o)
        {
            const float shot = 0.03f, there = 0.11f, home = 0.655f;
            float L = c.Length > 0 ? c.Length : 128, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 9, hy = Body + dy * 8;
            int seed = c.Seed, side = dx >= 0 ? -1 : 1;
            float full = L - 44;
            // Three pulls, a stop after each.
            float held = 1 - 0.3f * Out(U(t, 0.155f, 0.245f)) - 0.32f * Out(U(t, 0.295f, 0.385f)) - 0.38f * Out(U(t, 0.435f, 0.535f));
            float wrist = 6 + (full - 6) * (t < there ? Out(U(t, shot, there)) : held);
            float shutting = U(t, there, 0.165f), seen = 1 - U(t, 0.56f, home), shake = t > there && t < 0.54f ? 1.2f * (float)Math.Sin(t * 95) : 0;
            float wx = hx + dx * wrist - dy * shake, wy = hy + dy * wrist + dx * shake;

            FxLayers.Splits(o, FxRamp.Blood, 3, t, there, 0.8f, 16, seed, dx * L, dy * L);
            if (In(t, shot, 0.62f))
            {
                float k = U(t, shot, there);
                // Its shadow, and a cold wind along the arm.
                for (float d = 16; d < wrist + 10; d += 32) Put(o, FxShape.Beam, Gloom, 9, (int)(t * 14) & 3, hx + dx * d, dy * d - 2, 0.6f * k * seen, face, true);
                // The arm: two bones side by side, link after link, turning about each other.
                int links = (int)(wrist / 17) + 1;
                for (int i = 0; i < links; i++)
                {
                    float d = wrist - 8 - 17 * i;
                    if (d < -6) break;
                    d = Math.Max(d, 4);
                    float s = (float)Math.Sin(i * 1.3f + t * 16) * 2.6f;
                    for (int pass = -1; pass <= 1; pass += 2)
                        Put(o, FxShape.Bone, Wraith, 18, LongBone, hx + dx * d - dy * s * pass, hy + dy * d + dx * s * pass, (pass < 0 ? 0.6f : 0.95f) * seen, face + pass * 9 * (float)Math.Cos(i * 1.3f + t * 16));
                }
                // What is torn out, dark red under the pale fingers.
                if (t >= there)
                {
                    float px = wx + dx * 26 - dy * side * 9, py = wy + dy * 26 + dx * side * 9, beat = 9 + 2 * (float)Math.Sin(t * 26);
                    Put(o, FxShape.Fireball, FxRamp.Blood, (int)beat, (int)(t * 14) & 3, px, py, seen, face);
                    Put(o, FxShape.Bone, Wraith, 18, LitSkull, px, py, 0.9f * seen);
                }
                NecromancerHand(o, Wraith, wx, wy, face, 1.45f, 0.06f + 0.8f * shutting, side, seen, 1.15f - 0.25f * shutting);
            }
            // The blow of its shutting, and each pull's share running back up the arm.
            Ring(o, FxRamp.Blood, t, there + 0.02f, 17, 2, 0.1f, 0.3f, dx * L * 0.9f, hy + dy * L * 0.9f);
            Fly(o, FxShape.Dot, FxRamp.Blood, 1, 2, 9, t, there + 0.02f, 0.36f, 4, 24, seed, hop: 6, cx: dx * L * 0.9f, cy: hy + dy * L * 0.9f);
            for (int i = 0; i < 12; i++)
            {
                float start = 0.16f + 0.13f * (i / 4) + 0.02f * (i % 4), u = (t - start) / 0.24f;
                if (u < 0 || u >= 1) continue;
                float d = (full * (1 - 0.3f * (i / 4))) * (1 - u * u), s = (Rnd(seed, i, 5) - 0.5f) * 18 * (1 - u) + 5 * (float)Math.Sin(u * 9 + i);
                Put(o, FxShape.Wisp, i % 3 == 0 ? Wraith : FxRamp.Blood, i % 3 == 0 ? 5 : 7, ((int)(t * 12) + i) & 3, hx * (1 - u) + dx * d - dy * s, hy + dy * d + dx * s, Math.Min(1, u * 6), face + 180);
            }
            // The blow at each pull: the arm's root jerks and rings.
            for (int k = 0; k < 3; k++) Ring(o, Wraith, t, 0.165f + 0.14f * k, 10 + 2 * k, 1, 0.08f, 0.2f, hx, hy);
            // Home: into the breast.
            if (In(t, home, home + 0.14f)) Put(o, FxShape.Glint, FxRamp.Blood, 13, 2, 0, Body, 1 - U(t, home + 0.05f, home + 0.14f));
            FxLayers.Shock(o, FxRamp.Heal, t, home + 0.05f, 24, 0, -3, 0.36f, true);
            for (int i = 0; i < 6; i++)
            {
                // The last of it winds in round them, one thread after another.
                float u = (t - home + 0.06f - 0.035f * i) / 0.26f;
                if (u < 0 || u >= 1) continue;
                float turn = i * 137 + 200 * u, r = 21 * (1 - u * u) + 2;
                Put(o, FxShape.Wisp, FxRamp.Blood, u < 0.6f ? 7 : 5, ((int)(t * 12) + i) & 3, Cos(turn) * r, Body + Sin(turn) * r * 0.8f, Math.Min(1, u * 6), turn + 110);
            }
            SoulsIn(o, FxRamp.Blood, 8, t, 0.44f, 0.28f, 14, 30, seed + 1, 0, Body, 5, 90);
            Float(o, FxShape.Plus, FxRamp.Heal, 5, 0, 7, t, home + 0.03f, 1.24f, 12, 20, seed, 0, 5);
            FxLayers.Light(o, Wraith, 34, 0.7f * U(t, shot, there) * seen, wx + dx * 14, wy + dy * 14);
            if (t >= 0.5f) FxLayers.Light(o, FxRamp.Blood, 36, 0.8f * U(t, 0.5f, home) * (1 - U(t, 0.75f, 1.15f)), 0, Body);
            return 1.26f;
        }

        // 28: a grave dressed for somebody of rank: the seal, an arch of ribs taller than a man, a column of soul fire in
        // it, and a great skull that lights its eyes before it comes down on the one it belongs to.
        static float NecromancerMageFx(in FxContext c, float t, List<FxStamp> o)
        {
            const float knock = 0.05f, lift = 0.15f, crown = 0.42f, wake = 0.6f;
            // The first of them stands up behind on the left, whichever way the caster faces (World.WaitOffset).
            float px = -17, py = 14;
            int seed = c.Seed;
            Darken(o, Gloom, t, 0, 0.08f, 0.7f, 0.5f, 56, 0.6f, px, py);
            if (In(t, knock, 1.3f)) Put(o, FxShape.Rune, FxRamp.Violet, SkillFxArt.Even(52 * Out(U(t, knock, 0.2f))), 0, px, py, 1 - U(t, 0.95f, 1.3f), t * 60, true);
            FxLayers.Splits(o, Wraith, 6, t, knock, 1.2f, 26, seed, px, py);
            FxLayers.Rubble(o, Ivory, 4, t, lift, 18, seed, px, py);
            // The arch: the pair behind first; they lean out as they fall, once it is awake.
            float falls = U(t, 0.8f, 1.1f);
            for (int k = 0; k < 3; k++)
            {
                float up = Out(U(t, lift + 0.05f * k, lift + 0.05f * k + 0.12f)) * (1 - falls * falls);
                for (int side = -1; side <= 1; side += 2) NecromancerRib(o, Ivory, px + side * (9 + 4 * k + 8 * falls), py + 6 - 5 * k, (24 - 3 * k) * up, -side);
            }
            // Soul fire up the middle.
            if (In(t, lift, 0.95f))
            {
                float up = Out(U(t, lift, crown)), out_ = 1 - U(t, wake + 0.05f, 0.95f);
                for (int k = 0; k < 2; k++) Put(o, FxShape.Beam, k == 0 ? FxRamp.Violet : Wraith, k == 0 ? 9 : 5, ((int)(t * 16) + k) & 3, px, py + 16, up * out_ * (k == 0 ? 0.7f : 1), 90);
                for (int i = 0; i < 5; i++)
                    Put(o, FxShape.Flame, Wraith, (int)((9 + 7 * Rnd(seed, i, 3)) * up * out_), ((int)(t * 14) + i) & 3, px + (i - 2) * 5, py + 4 + 2 * (i & 1), 0.95f);
            }
            SoulsIn(o, Wraith, 12, t, 0.08f, 0.55f, 26, 46, seed, px, py + 14, 5, 120);
            if (In(t, 0.24f, 0.86f))
            {
                float rise = Out(U(t, 0.24f, crown)), fall = U(t, wake + 0.06f, 0.86f);
                bool lit = t >= crown + 0.03f;
                Put(o, FxShape.Bone, lit ? Wraith : Ivory, 18, lit ? LitSkull : Skull, px, py + 6 + 24 * rise - 18 * fall * fall, U(t, 0.24f, 0.28f) * (1 - U(t, 0.78f, 0.86f)));
                if (In(t, crown + 0.03f, wake + 0.1f))
                    for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Glint, FxRamp.Violet, t < crown + 0.1f ? 9 : 5, 1, px + side * 4, py + 31, 1 - U(t, wake, wake + 0.1f));
            }
            // Awake.
            FxLayers.Shock(o, Wraith, t, 0.8f, 30, px, py, 0.36f, true);
            Fly(o, FxShape.Bone, Ivory, 7, LongBone, 8, t, 0.82f, 0.5f, 6, 34, seed, hop: 14, cx: px, cy: py + 6, aimed: true);
            NecromancerSoulsUp(o, Wraith, 9, t, 0.8f, 1.5f, 20, 30, seed + 2, px, py + 4);
            FxLayers.Light(o, FxRamp.Violet, 50, 0.8f * U(t, 0.04f, crown) * (1 - U(t, 0.85f, 1.4f)), px, py + 14);
            FxLayers.Light(o, Wraith, 30, 0.7f * U(t, crown, wake) * (1 - U(t, 0.9f, 1.2f)), px, py + 26);
            return 1.52f;
        }

        // 32: the fog goes where the staff's stone has been, round and out, thick and low, with faces in it; the floor
        // sweats and boils under it to the very edge.
        static float NecromancerPlagueFx(in FxContext c, float t, List<FxStamp> o)
        {
            const float swept = 0.33f;
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            float seep = Out(U(t, 0.06f, 0.6f));
            Put(o, FxShape.Puddle, Murk, SkillFxArt.Even(2 * R * (0.25f + 0.73f * seep)), (int)(t * 5) & 3, 0, 0, 0.75f * U(t, 0.02f, 0.12f) * (1 - U(t, 1.2f, 1.58f)), 0, true);
            if (In(t, 0.3f, 1.4f)) Put(o, FxShape.Broken, Murk, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(2, 6, (int)(t * 5)), 0, 0, U(t, 0.3f, 0.45f) * (1 - U(t, 1.1f, 1.4f)), 0, true);
            // A bank of fog: low clouds in two shades, each born as the stone goes by, rolling out to the rim and thinning.
            for (int i = 0; i < 15; i++)
            {
                float born = swept * i / 15f, u = (t - born) / (1 + 0.25f * Rnd(seed, i, 1));
                if (u < 0 || u >= 1) continue;
                float angle = face - 30 + 390 * i / 15f + 34 * Out(u), r = 14 + (R * (i % 2 == 0 ? 0.78f : 0.5f) - 14) * Out(u);
                float swell = (9 + 11 * Out(U(u, 0, 0.5f)) + 4 * Rnd(seed, i, 3)) * (1 - 0.55f * U(u, 0.6f, 1)), fade = Math.Min(1, u * 9) * (1 - U(u, 0.55f, 1));
                float x = Cos(angle) * r, y = 1 + Sin(angle) * r * 0.9f + 5 * u;
                int waver = ((int)(t * 6) + i) & 3;
                Put(o, FxShape.Lump, Murk, SkillFxArt.Even(swell * 1.25f), 12 + waver, x, y, 0.6f * fade);
                Put(o, FxShape.Lump, i % 3 == 1 ? FxRamp.Moss : Murk, SkillFxArt.Even(swell * 0.75f), 8 + (waver + 1 & 3), x - 2 + 2 * (float)Math.Sin(t * 5 + i), y + swell * 0.28f, 0.6f * fade);
            }
            // The stone's own trail.
            if (t < swept)
            {
                float head = face - 30 + 390 * U(t, 0, swept);
                Put(o, FxShape.Smear, Murk, 28, 130, 0, 2, 0.95f, head - 65);
            }
            // Faces that come up in it, look, and are fog again.
            for (int i = 0; i < 7; i++)
            {
                float from = 0.28f + 0.1f * i, u = (t - from) / 0.5f;
                if (u < 0 || u >= 1) continue;
                float angle = face + i * 154, r = R * (0.42f + 0.34f * Rnd(seed, i, 12)) + 6 * u;
                Put(o, FxShape.Bone, Murk, i % 3 == 0 ? 18 : 9, LitSkull, Cos(angle) * r, 4 + Sin(angle) * r * 0.85f + 8 * Out(u), U(u, 0, 0.2f) * (1 - U(u, 0.6f, 1)));
            }
            // Bubbles in the floor.
            for (int i = 0; i < 9; i++)
            {
                float u = Frac(t * 1.7f + Rnd(seed, i, 21)), angle = Rnd(seed, i + (int)(t * 1.7f + Rnd(seed, i, 21)) * 9, 22) * 360, r = R * (0.2f + 0.7f * Rnd(seed, i, 23)) * seep;
                if (t < 0.2f || t > 1.35f) continue;
                Put(o, FxShape.Edge, Murk, u < 0.4f ? 4 : u < 0.8f ? 6 : 8, 1, Cos(angle) * r, Sin(angle) * r * 0.9f, u < 0.8f ? 1 : 0.5f, 0, true);
            }
            // Flies.
            if (In(t, 0.2f, 1.5f))
                for (int k = 0; k < 2; k++) Put(o, FxShape.Swarm, Gloom, SkillFxArt.Even(R * (0.6f + 0.35f * k)), (int)(t * 12) + k & 3, 0, 5, 0.9f * U(t, 0.2f, 0.4f) * (1 - U(t, 1.2f, 1.5f)), face + (k == 0 ? 170 : -120) * t + 150 * k);
            // The breath let out over it.
            for (int i = 0; i < 8; i++)
            {
                float u = (t - 0.4f - 0.03f * i) / 0.42f;
                if (u < 0 || u >= 1) continue;
                float turn = face + (Rnd(seed, i, 31) - 0.5f) * 50, r = 10 + (R - 14) * Out(u);
                Put(o, FxShape.Wisp, Murk, 5 + 2 * (i & 1), ((int)(t * 12) + i) & 3, Cos(turn) * r, Body + 4 + Sin(turn) * r - 6 * u, 1 - U(u, 0.6f, 1), turn);
            }
            FxLayers.Light(o, Murk, R * 0.9f, 0.7f * U(t, 0.02f, 0.3f) * (1 - U(t, 1, 1.5f)), 0, 4, 2);
            return 1.6f;
        }

        // The army of the dead. The light goes, and for a breath nothing answers; then two hands as big as houses come up
        // out of the earth either side with the caster hauling between them, hold there shaking, and are thrown down. Where
        // they strike the floor opens and every grave about lets its soul go.
        static float NecromancerArmyFx(in FxContext c, float t, List<FxStamp> o)
        {
            const float grip = 0.06f, give = 0.40f, high = 0.76f, down = 1.10f, slam = 1.17f, crumble = 1.6f;
            const float Ends = 3.3f;
            int seed = c.Seed;
            Darken(o, Gloom, t, 0, 0.12f, 2.1f, 1.1f, 128, 0.85f);
            // The seal under it all, only once it has given.
            if (In(t, give, 2.7f))
                Put(o, FxShape.Rune, Wraith, SkillFxArt.Even(168 * (0.35f + 0.65f * Out(U(t, give, high)))), 0, 0, -3, 0.75f * U(t, give, 0.55f) * (1 - U(t, 2.1f, 2.7f)), t * 22, true);
            // First: the claw goes in, and the cracks run out. Two beats of a heart, inward.
            FxLayers.Shock(o, Wraith, t, grip, 18, 0, -3, 0.3f, true);
            FxLayers.Splits(o, Wraith, 7, t, grip, 1.15f, 54, seed, 0, -3);
            for (int k = 0; k < 3; k++)
            {
                float u = (t - 0.1f - 0.11f * k) / 0.24f;
                if (In(u, 0, 1)) Put(o, FxShape.Edge, Wraith, SkillFxArt.Even(190 * (1 - 0.8f * u * u)), 1, 0, -3, 0.2f + 0.7f * u, 0, true);
            }
            // The small ones: hands all round, reaching up as the great ones do; at the blow they are blown out.
            for (int i = 0; i < 12; i++)
            {
                float from = give + 0.32f * Rnd(seed, i, 51), angle = i * 30 + 14 * Rnd(seed, i, 52), r = 38 + 58 * Rnd(seed, i, 53);
                float x = Cos(angle) * r * 1.15f, y = Sin(angle) * r * 0.8f - 4, gone = 2 + 0.7f * Rnd(seed, i, 54);
                if (!In(t, from, gone)) continue;
                float up = Out(U(t, from, from + 0.16f)) * (1 - U(t, gone - 0.2f, gone));
                Put(o, FxShape.Shadow, Wraith, 12, 0, x, y - 4, 0.6f * up, 0, true);
                Put(o, FxShape.Bone, i % 3 == 0 ? Wraith : Ivory, 9, BoneHand, x + 0.8f * (float)Math.Sin(t * 19 + i), y - 3 + 7 * up, U(up, 0, 0.3f));
            }
            // The great hands.
            if (In(t, give - 0.02f, 2.15f))
            {
                float up = U(t, give, high), rise = up * up * (3 - 2 * up), fall = U(t, down, slam), broken = U(t, crumble, 2.15f);
                float strain = t > high && t < down ? 1.3f * (float)Math.Sin(t * 70) : 0;
                for (int side = -1; side <= 1; side += 2)
                {
                    // Out of the floor fingers first; at the blow the wrist goes over and the palm comes down flat.
                    float x = side * (50 + 6 * fall), y = -56 + 66 * rise - 13 * fall * fall + strain, turn = 90 + side * (10 - 4 * rise) - side * 72 * fall * fall;
                    float curl = fall > 0 ? 0.34f * (1 - fall) + 0.04f : 0.12f + 0.22f * U(t, 0.62f, high);
                    float floor = -9 - 12 * fall;
                    if (fall < 0.5f && y > -4)
                        for (int k = -1; k <= 1; k += 2) Put(o, FxShape.Bone, Ivory, 20, LongBone, x + k * 3, y - 9, 1, 90 + k * 5);
                    NecromancerHand(o, Ivory, x, y, turn, 1.75f, curl, side, 1, 1.05f + 0.25f * fall, floor, broken, seed + side);
                    Put(o, FxShape.Shadow, Wraith, 30, 0, x, -9, 0.8f * U(t, give, 0.5f) * (1 - U(t, 1.6f, 2)), 0, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 3, t, give + 0.03f, 26, seed + side, x, -8);
                    // Where it lands.
                    FxLayers.Shock(o, Wraith, t, slam, 40, side * 84, -4, 0.42f, true);
                    FxLayers.Splits(o, Wraith, 4, t, slam, 2.5f, 34, seed + side * 3, side * 84, -4);
                }
            }
            // Everything is drawn toward the caster while they haul.
            SoulsIn(o, Wraith, 16, t, 0.36f, 0.86f, 60, 118, seed, 0, 16, 7, 80);
            // The blow: one white moment, a wall of dust and soul out over the floor, a shaft out of every grave.
            if (In(t, slam, slam + 0.07f)) Put(o, FxShape.Glint, FxRamp.Steel, 25, 2, 0, 12);
            FxLayers.Shock(o, Wraith, t, slam, 104, 0, -3, 0.5f, true);
            Ring(o, Wraith, t, slam, 118, 3, 0.22f, 0.5f, 0, -3, true);
            Ring(o, FxRamp.Violet, t, slam + 0.1f, 100, 2, 0.26f, 0.5f, 0, -3, true);
            for (int i = 0; i < 9; i++)
            {
                float from = slam + 0.02f + 0.05f * (i % 5), u = (t - from) / 0.5f;
                if (u < 0 || u >= 1) continue;
                float angle = i * 40 + 12, r = 44 + 46 * Rnd(seed, i, 57), x = Cos(angle) * r * 1.2f, y = Sin(angle) * r * 0.75f;
                Put(o, FxShape.Beam, i % 3 == 1 ? FxRamp.Violet : Wraith, u < 0.5f ? 9 : 5, ((int)(t * 16) + i) & 3, x, y + 14, 1 - u * u, 90);
                if (u < 0.6f) Put(o, FxShape.Bone, Wraith, 9, LitSkull, x, y + 6 + 40 * Out(u), 1 - U(u, 0.35f, 0.6f));
            }
            Fly(o, FxShape.Bone, Ivory, 8, LongBone, 16, t, slam, 0.62f, 20, 116, seed, hop: 22, aimed: true);
            // After: the cold comes down again, and the souls go up out of it for a long time.
            NecromancerGreatSkull(o, t, slam - 0.02f, 2.3f, 0, 60, seed);
            for (int i = 0; i < 9; i++)
            {
                // A light left standing on each grave; they go out one after another.
                float from = slam + 0.5f + 0.04f * i, gone = 2.35f + 0.1f * i, angle = i * 40 + 12, r = 44 + 46 * Rnd(seed, i, 57);
                if (!In(t, from, gone)) continue;
                float seen = U(t, from, from + 0.15f) * (1 - U(t, gone - 0.18f, gone));
                Put(o, FxShape.Flame, Wraith, (int)(4 + 7 * seen), ((int)(t * 11) + i) & 3, Cos(angle) * r * 1.2f, Sin(angle) * r * 0.75f + 3, 0.4f + 0.6f * seen);
            }
            NecromancerSoulsUp(o, Wraith, 26, t, slam + 0.1f, Ends, 96, 46, seed + 9, 0, 0, 7);
            Float(o, FxShape.Dot, Wraith, 1, 2, 16, t, slam + 0.3f, Ends, 90, 34, seed + 11);
            FxLayers.Light(o, Wraith, 90, 0.85f * U(t, give, high) * (1 - U(t, 1.5f, 2.6f)), 0, 6, 2);
            for (int side = -1; side <= 1; side += 2) FxLayers.Light(o, side < 0 ? Wraith : FxRamp.Violet, 46, 0.8f * U(t, slam - 0.03f, slam) * (1 - U(t, 1.4f, 2.1f)), side * 84, 4);
            return Ends;
        }

        // The harvest. A scythe with a haft of bones as long as the field is wide goes six times round, once to each beat;
        // the first two with the caster's own body behind it, the rest of itself. What it cuts loose runs in to a ball of
        // souls over their head that grows with every turn, and on the last the blade comes apart and the ball lets go.
        static float NecromancerHarvestFx(in FxContext c, float t, List<FxStamp> o)
        {
            const float Turn = 0.5f, Last = 3.02f, Ends = 4;
            float R = c.Radius, face = c.Dir * Deg, ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            // The body is at 45 degrees at 0.1 s and turns once in half a second from there.
            float angle = face + (t < 0.1f ? -50 + 95 * U(t, 0, 0.1f) * U(t, 0, 0.1f) : 45 + 720 * (Math.Min(t, Last) - 0.1f)), beat = Math.Min(t, Last) / Turn;
            int turns = Math.Min(5, (int)beat);
            bool final = turns == 5;
            float cy = ay + 5;
            Darken(o, Gloom, t, 0, 0.12f, Last, 0.9f, 128, 0.8f, ax, ay);
            if (t < Last + 0.3f)
            {
                float edge = 0.8f * U(t, 0, 0.2f) * (1 - U(t, Last, Last + 0.3f));
                Put(o, FxShape.Dashes, Wraith, SkillFxArt.Even(2 * R), 0, ax, ay, edge, 0, true);
                Put(o, FxShape.Rune, FxRamp.Violet, SkillFxArt.Even(R * 1.1f), 0, ax, ay, 0.6f * edge, -t * 40, true);
            }
            // The field: hands standing in rows, bent over as the blade goes by.
            for (int i = 0; i < 14; i++)
            {
                float at = i * 360f / 14, r = R * (i % 2 == 0 ? 0.86f : 0.58f), from = 0.05f + 0.25f * Rnd(seed, i, 61), gone = 2.55f + 0.5f * i / 14f;
                if (!In(t, from, gone)) continue;
                float since = Frac((angle - at) / 360) * Turn, bent = since < 0.2f ? 1 - since / 0.2f : 0, up = Out(U(t, from, from + 0.15f)) * (1 - U(t, gone - 0.15f, gone));
                Put(o, FxShape.Bone, i % 4 == 0 ? Wraith : Ivory, 9, BoneHand, ax + Cos(at) * r, ay + Sin(at) * r * 0.95f - 4 + 6 * up, 0.9f * U(up, 0, 0.4f), 62 * bent);
            }
            // Where the edge has been the floor burns, and has nearly gone out when it comes round again.
            for (int i = 0; i < 18 && t > 0.1f && t < Last + 0.2f; i++)
            {
                float at = i * 20, since = Frac((angle - at) / 360) * Turn + Math.Max(0, t - Last), left = 1 - since / 0.42f;
                if (left <= 0 || t - since < 0) continue;
                float r = R * (0.72f + 0.16f * Rnd(seed, i + 18 * turns, 67));
                Put(o, FxShape.Flame, i % 3 == 0 ? FxRamp.Violet : Wraith, (int)(4 + (7 + turns) * left), ((int)(t * 14) + i) & 3, ax + Cos(at) * r, ay + Sin(at) * r * 0.97f + 2, 0.4f + 0.6f * left);
            }
            // The scythe.
            float seen = U(t, 0, 0.04f) * (t < Last ? 1 : 0), reach = R * (0.88f + 0.02f * turns);
            if (seen > 0)
            {
                // The wind of it: broad and pale behind the blade, a violet one inside, and on the last turn the whole ring.
                int span = t < 0.1f ? 60 : final ? 210 : 150;
                Put(o, FxShape.Smear, Wraith, SkillFxArt.Even(reach), span, ax, cy, 0.95f, angle + 8 - span / 2f);
                Put(o, FxShape.Smear, FxRamp.Violet, SkillFxArt.Even(reach * 0.74f), Math.Min(span, 120), ax, cy, 0.8f, angle - Math.Min(span, 120) / 2f);
                if (final) Put(o, FxShape.Smear, Wraith, SkillFxArt.Even(reach * 0.5f), 120, ax, cy, 0.7f, angle - 60);
                // The haft, bone after bone.
                for (float d = 17; d < reach - 6; d += 15) Put(o, FxShape.Bone, Ivory, 19, LongBone, ax + Cos(angle) * d, cy + Sin(angle) * d, seen, angle);
                // The blade: a crescent hung from the haft's end, its point curving back in; twice, for the edge.
                float r = reach * 0.6f, bx = ax + Cos(angle) * (reach - r), by = cy + Sin(angle) * (reach - r);
                Put(o, FxShape.Moon, FxRamp.Shade, SkillFxArt.Even(r + 2), 110, bx, by, seen, angle + 41);
                Put(o, FxShape.Moon, FxRamp.Plain, SkillFxArt.Even(r - 1), 120, bx, by, seen, angle + 44);
                Put(o, FxShape.Bone, Ivory, 18, LitSkull, ax + Cos(angle) * (reach - 2), cy + Sin(angle) * (reach - 2), seen);
                float tip = angle + 98;
                Put(o, FxShape.Glint, Wraith, final ? 13 : 9, 1, bx + Cos(tip) * (r - 5), by + Sin(tip) * (r - 5), seen);
                FxLayers.Light(o, Wraith, 40, 0.8f, ax + Cos(angle + 16) * reach * 0.86f, cy + Sin(angle + 16) * reach * 0.86f);
            }
            // From the fourth turn on it is not alone: the scythes of those already reaped come round behind it.
            if (t >= 3 * Turn && t < Last)
            {
                float there = U(t, 3 * Turn, 3 * Turn + 0.2f);
                for (int k = 1; k <= (turns >= 4 ? 2 : 1); k++)
                {
                    float at = angle - (turns >= 4 ? 120 : 180) * k, far = reach * 0.8f, r = far * 0.6f, bx = ax + Cos(at) * (far - r), by = cy + Sin(at) * (far - r);
                    Put(o, FxShape.Moon, k == 1 ? Wraith : FxRamp.Violet, SkillFxArt.Even(r), 110, bx, by, 0.75f * there, at + 43);
                    for (float d = 26; d < far - 6; d += 18) Put(o, FxShape.Bone, k == 1 ? Wraith : FxRamp.Violet, 18, LongBone, ax + Cos(at) * d, cy + Sin(at) * d, 0.6f * there, at);
                }
            }
            // The reaped: torn up where the blade has just been, and in to the ball.
            float ballY = ay + 33 + (float)Math.Sin(t * 5);
            for (int i = 0; i < 40; i++)
            {
                float from = 0.06f + i * 0.0755f, u = (t - from) / 0.62f;
                if (u < 0 || u >= 1) continue;
                float at = (from < 0.1f ? face : face + 45 + 720 * (from - 0.1f)) - 12, far = R * (0.55f + 0.4f * Rnd(seed, i, 64)), e = u * u;
                float turn = at + 95 * e, x = Cos(turn) * far * (1 - e), y = ay + Sin(turn) * far * (1 - e) + (ballY - ay) * e + 9 * (float)Math.Sin(Math.PI * u);
                if (i % 5 == 0) Put(o, FxShape.Bone, Wraith, 9, LitSkull, ax + x, y, Math.Min(1, u * 8));
                else Put(o, FxShape.Wisp, i % 7 == 3 ? FxRamp.Violet : Wraith, u < 0.6f ? 7 : 5, ((int)(t * 12) + i) & 3, ax + x, y, Math.Min(1, u * 8), (float)Math.Atan2(ballY - y, -x) * Deg);
            }
            // The ball over their head, a size bigger for every turn.
            if (In(t, 0.4f, Last + 0.04f))
            {
                float swell = beat * 3.4f + 2 * (1 - Frac(beat));
                Put(o, FxShape.Edge, FxRamp.Violet, SkillFxArt.Even(swell + 12), 1, ax, ballY, 0.8f);
                Put(o, FxShape.Fireball, Wraith, (int)(6 + swell), (int)(t * 14) & 3, ax, ballY, 1, 90);
                if (turns >= 2) Put(o, FxShape.Bone, Wraith, turns >= 4 ? 18 : 9, LitSkull, ax, ballY, 0.9f);
            }
            for (int k = 0; k < 6; k++)
            {
                float u = (t - Turn * k) / 0.4f;
                if (In(u, 0, 1)) Put(o, FxShape.Broken, Wraith, SkillFxArt.Even(2 * R * (0.94f - 0.7f * u * u)), SkillFxArt.BrokenFrame(k == 5 ? 2 : 1, 6, (int)(t * 14)), ax, ay, 0.75f * (1 - 0.5f * u), 0, true);
            }
            Fly(o, FxShape.Bone, Ivory, 6, LongBone, 8, t, 0.08f, 0.5f, R * 0.5f, R, seed, hop: 12, cx: ax, cy: ay);
            // Let go: white for a moment, the haft and the blade in pieces, everything that was in the ball up and out.
            if (t >= Last)
            {
                if (t < Last + 0.07f) Put(o, FxShape.Glint, FxRamp.Steel, 29, 2, ax, ballY);
                FxLayers.Ball(o, Wraith, t, Last, 30, 1, ax, ballY);
                FxLayers.Shock(o, Wraith, t, Last, R, ax, ay, 0.5f, true);
                Ring(o, Wraith, t, Last, R + 8, 3, 0.2f, 0.5f, ax, ay, true);
                Ring(o, FxRamp.Violet, t, Last + 0.08f, 62, 2, 0.2f, 0.44f, ax, ballY);
                // Skulls flying out of it in a crown.
                for (int i = 0; i < 9; i++)
                {
                    float u = (t - Last) / (0.55f + 0.2f * Rnd(seed, i, 66));
                    if (u >= 1) continue;
                    float at = i * 40 + 10, r = 8 + 74 * Out(u);
                    Put(o, FxShape.Bone, Wraith, i % 3 == 0 ? 18 : 9, LitSkull, ax + Cos(at) * r, ballY + Sin(at) * r * 0.8f, 1 - U(u, 0.55f, 1));
                    Put(o, FxShape.Wisp, Wraith, 7, ((int)(t * 12) + i) & 3, ax + Cos(at) * (r - 9), ballY + Sin(at) * (r - 9) * 0.8f, 0.8f * (1 - U(u, 0.4f, 0.9f)), at);
                }
                Fly(o, FxShape.Bone, Ivory, 9, LongBone, 14, t, Last, 0.6f, 14, R, seed + 3, hop: 18, cx: ax, cy: ay + 6, aimed: true);
                NecromancerSoulsUp(o, Wraith, 26, t, Last + 0.05f, Ends, 88, 50, seed + 5, ax, ay, 7);
                Float(o, FxShape.Dot, Wraith, 1, 2, 18, t, Last + 0.1f, Ends, 80, 34, seed + 7, ax, ay);
            }
            FxLayers.Light(o, Wraith, final || t >= Last ? 80 : 44 + 5 * turns, 0.85f * U(t, 0, 0.3f) * (1 - U(t, Last + 0.1f, Ends - 0.2f)), ax, ballY - 8, 2);
            return Ends;
        }

        static float NecromancerHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            switch (skill)
            {
                // The skull shuts its jaws on them, and what it bites off runs back to its owner.
                case "soul_bolt":
                {
                    float shut = Out(U(t, 0, 0.05f)), gone = U(t, 0.2f, 0.34f);
                    if (gone < 1)
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Bone, Wraith, 16, side < 0 ? RibRight : RibLeft, side * (13 - 7 * shut + 6 * gone), 1 - 4 * gone, 1 - gone, side * 12 * gone);
                    if (In(t, 0.03f, 0.12f)) Put(o, FxShape.Glint, Wraith, 9, 2, 0, 1);
                    Ring(o, Wraith, t, 0.04f, 12, 2, 0.08f, 0.24f);
                    Fly(o, FxShape.Bone, Ivory, 5, LongBone, 4, t, 0.05f, 0.36f, 3, 16, seed, hop: 7, aimed: true);
                    for (int i = 0; i < 4; i++)
                    {
                        float u = (t - 0.08f - 0.04f * i) / 0.3f;
                        if (u < 0 || u >= 1) continue;
                        float s = 6 * (float)Math.Sin(u * 5 + i * 1.6f);
                        Put(o, FxShape.Wisp, Wraith, 5, ((int)(t * 12) + i) & 3, -dx * 34 * u * u - dy * s, 2 - dy * 34 * u * u + dx * s, 1 - U(u, 0.6f, 1), face + 180);
                    }
                    FxLayers.Light(o, Wraith, 26, 0.75f * (1 - U(t, 0.06f, 0.3f)));
                    return 0.54f;
                }
                // The grave opens: earth thrown over it, ribs folding back like a lid, a hand at its lip.
                case "raise_skeleton":
                {
                    float open = Out(U(t, 0.02f, 0.18f)), shut = U(t, 0.6f, 0.82f);
                    FxLayers.Splits(o, Wraith, 4, t, 0, 0.9f, 16, seed, 0, -4);
                    if (t < 0.85f) Put(o, FxShape.Shadow, Wraith, 24, 0, 0, -4, 0.8f * (1 - U(t, 0.5f, 0.85f)), 0, true);
                    if (t < 0.34f) FxLayers.Ball(o, FxRamp.Dust, t, -0.03f, 11, 0, 0, 1);
                    FxLayers.Rubble(o, FxRamp.Dust, 3, t, 0, 18, seed, 0, -3);
                    for (int k = 0; k < 2; k++)
                        for (int side = -1; side <= 1; side += 2)
                            NecromancerRib(o, Ivory, side * (4 + (5 + 4 * k) * open), -5 + 5 * (1 - k), (16 - 3 * k) * open * (1 - shut), side);
                    if (In(t, 0.04f, 0.6f)) Put(o, FxShape.Bone, Ivory, 9, BoneHand, -10 + (float)Math.Sin(t * 26), -11 + 9 * Out(U(t, 0.04f, 0.16f)) - 9 * U(t, 0.46f, 0.6f));
                    if (t < 0.42f) Put(o, FxShape.Beam, Wraith, t < 0.2f ? 9 : 5, (int)(t * 16) & 3, 0, 11, 0.85f * (1 - U(t, 0.18f, 0.42f)), 90);
                    NecromancerSoulsUp(o, Wraith, 6, t, 0.1f, 0.94f, 11, 24, seed, 0, 0);
                    FxLayers.Light(o, Wraith, 28, 0.7f * (1 - U(t, 0.35f, 0.85f)), 0, 4);
                    return 0.95f;
                }
                // Up in a ring, those behind first; shut over the head with a skull for a lock; tightened once; and splinters.
                case "bone_prison":
                {
                    const float turn = 0.13f, falls = 1.12f;
                    float tight = Out(U(t, turn, turn + 0.07f));
                    FxLayers.Splits(o, Wraith, 4, t, 0, falls, 22, seed, 0, -4);
                    if (t < falls) Put(o, FxShape.Broken, Wraith, 36, SkillFxArt.BrokenFrame(1, 4, (int)(t * 4)), 0, -4, 0.8f * (1 - U(t, falls - 0.2f, falls)), 0, true);
                    if (t < falls)
                    {
                        float shake = In(t, 0.5f, 0.62f) || In(t, 0.85f, 0.97f) ? (float)Math.Sin(t * 120) : 0;
                        for (int pass = 0; pass < 2; pass++)
                        {
                            for (int i = 0; i < 8; i++)
                            {
                                float angle = i * 45 + 22.5f, depth = Sin(angle);
                                if (depth > 0 != (pass == 0)) continue;
                                float up = Out(U(t, 0.01f * ((i * 3) % 8), 0.01f * ((i * 3) % 8) + 0.09f)), x = Cos(angle) * (19 - 5 * tight) + shake;
                                NecromancerRib(o, Ivory, x, -6 + depth * 7, (Math.Abs(Cos(angle)) > 0.7f ? 24 : 20) * up, x > 0 ? -1 : 1, pass == 0 ? 0.8f : 1);
                            }
                        }
                        if (t >= turn) Put(o, FxShape.Bone, Ivory, 9, t < 0.3f || shake != 0 ? LitSkull : Skull, shake, 21 + 12 * (1 - tight));
                    }
                    if (In(t, turn + 0.05f, turn + 0.2f)) Put(o, FxShape.Glint, Wraith, 11, 2, 0, 21, 1 - U(t, turn + 0.1f, turn + 0.2f));
                    Ring(o, Ivory, t, turn + 0.05f, 20, 2, 0.08f, 0.26f, 0, 4);
                    Puffs(o, Ivory, 5, t, 0, 0.4f, 8, 22, seed, 7, 0.55f, 0, -4, 4);
                    Fly(o, FxShape.Bone, Ivory, 7, LongBone, 10, t, falls, 0.32f, 6, 26, seed, hop: 10, cy: 4, aimed: true);
                    FxLayers.Light(o, Wraith, 28, 0.6f * (1 - U(t, 0.3f, 0.7f)), 0, 4);
                    return 1.46f;
                }
                // The sign comes down on the floor, and over it a great dark skull that opens its mouth.
                case "curse":
                {
                    const float land = 0.14f, sink = 1.0f;
                    float up = U(t, 0, 0.1f), over = 1 - U(t, 1.25f, 1.6f);
                    Put(o, FxShape.Wash, Gloom, SkillFxArt.Even(2 * R), 0, 0, 0, 0.7f * up * over, 0, true);
                    Put(o, FxShape.Rune, FxRamp.Violet, SkillFxArt.Even(2 * R * (1.25f - 0.25f * Out(U(t, 0, land)))), 0, 0, 0, up * over, -t * 34, true);
                    if (t < 1.3f) Put(o, FxShape.Broken, FxRamp.Violet, SkillFxArt.Even(R * 1.1f), SkillFxArt.BrokenFrame(1, 5, (int)(t * 8)), 0, 0, 0.8f * up * (1 - U(t, 1, 1.3f)), 0, true);
                    // The shriek: three waves, each breaking.
                    for (int k = 0; k < 3; k++)
                    {
                        float u = (t - 0.26f - 0.16f * k) / 0.36f;
                        if (In(u, 0, 1)) Put(o, FxShape.Broken, k == 1 ? FxRamp.Violet : Gloom, SkillFxArt.Even(20 + 2 * (R - 8) * Out(u)), SkillFxArt.BrokenFrame(u < 0.5f ? 3 : 1, 6, k + (int)(t * 10)), 0, 16 * (1 - u), 1 - u * u);
                    }
                    for (int i = 0; i < 9; i++)
                    {
                        // Threads of the dark drawn down out of the air on to everyone inside.
                        float u = (t - 0.2f - 0.07f * i) / 0.3f, angle = i * 137, r = R * (0.3f + 0.6f * Rnd(seed, i, 6));
                        if (In(u, 0, 1)) Put(o, FxShape.Wisp, Gloom, 7, ((int)(t * 12) + i) & 3, Cos(angle) * r, Sin(angle) * r * 0.9f + 30 * (1 - u) * (1 - u), Math.Min(1, u * 6) * (1 - U(u, 0.75f, 1)), -90);
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // Two hands of the dark, holding the skull's place.
                        float g = Out(U(t, 0.08f, 0.22f)) * (1 - U(t, sink, 1.3f));
                        NecromancerHand(o, Gloom, side * (R * 0.78f), -20 + 14 * g, 90 - side * 4, 1, 0.02f + 0.24f * U(t, 0.2f, 0.8f), side, g, 0.9f, -12, 0, seed, 4, 2);
                    }
                    if (t < 1.35f)
                    {
                        float y = 46 - 28 * Out(U(t, 0, land)) - 20 * U(t, sink, 1.35f) + (float)Math.Sin(t * 9) * 1.2f, shake = In(t, 0.26f, 0.74f) ? (float)Math.Sin(t * 110) : 0;
                        Put(o, FxShape.Bone, FxRamp.Violet, 18, LitSkull, shake, y, up * (1 - U(t, 1.15f, 1.35f)));
                        for (int side = -1; side <= 1; side += 2)
                            if (In(t, 0.24f, 0.8f)) Put(o, FxShape.Glint, FxRamp.Violet, 5, 1, side * 4 + shake, y + 1);
                    }
                    Puffs(o, Gloom, 6, t, land, 0.8f, 8, R * 0.7f, seed, 9, 0.5f, 0, 0, 5);
                    FxLayers.Light(o, FxRamp.Violet, R * 0.9f, 0.75f * up * (1 - U(t, 0.9f, 1.5f)), 0, 6, 2);
                    return 1.6f;
                }
                // A body swells, and is a flower of its own ribs.
                case "corpse_explosion":
                {
                    const float bang = 0.06f;
                    FxLayers.Scorch(o, t, bang, 1.35f, R, seed);
                    if (In(t, bang, 1.4f)) Put(o, FxShape.Puddle, Murk, SkillFxArt.Even(R * (0.6f + 0.5f * Out(U(t, bang, 0.5f)))), (int)(t * 5) & 3, 0, -2, 0.8f * (1 - U(t, 0.9f, 1.4f)), 0, true);
                    if (t < bang) Put(o, FxShape.Lump, FxRamp.Blood, (int)(14 + 160 * t), 8, 0, 3);
                    FxLayers.Shock(o, Murk, t, bang, R * 0.8f, 0, 0, 0.32f, true);
                    FxLayers.Ball(o, Murk, t, bang, R * 0.5f, 1, 0, 3);
                    // The petals: ribs thrown out flat, all at one reach, curving the same way.
                    if (In(t, bang, 0.62f))
                    {
                        float u = U(t, bang, 0.24f), r = 5 + (R - 12) * Out(u), fades = U(t, 0.36f, 0.62f);
                        for (int i = 0; i < 9; i++)
                        {
                            float angle = i * 40 + 30 * Out(u);
                            Put(o, FxShape.Bone, Ivory, 20, RibRight, Cos(angle) * r, 2 + Sin(angle) * r * 0.9f - 9 * fades * fades, 1 - fades * fades, angle - 90);
                        }
                    }
                    Fly(o, FxShape.Bone, Ivory, 8, LongBone, 7, t, bang, 0.5f, 6, R + 6, seed, hop: 16, cy: 2, aimed: true);
                    Fly(o, FxShape.Lump, FxRamp.Blood, 4, 6, 7, t, bang, 0.42f, 5, R - 4, seed + 1, hop: 12, cy: 2);
                    if (In(t, bang, 0.7f))
                    {
                        // The skull goes straight up, turning, and comes down a little way off.
                        float u = U(t, bang, 0.7f), side = (seed & 1) == 0 ? 1 : -1;
                        Put(o, FxShape.Bone, Ivory, 9, LitSkull, side * 20 * u, 4 + 150 * u * (1 - u), 1 - U(u, 0.88f, 1), side * -400 * u);
                    }
                    NecromancerSoulsUp(o, Wraith, 5, t, 0.2f, 1.2f, 16, 30, seed);
                    for (int i = 0; i < 4; i++)
                    {
                        float u = (t - 0.2f - 0.06f * i) / 0.8f;
                        if (In(u, 0, 1)) Put(o, FxShape.Smoke, Murk, 2 * (int)(6 + 4 * u), Math.Min(3, (int)(u * 4)), (Rnd(seed, i, 8) - 0.5f) * R, 2 + 16 * u, 0.7f * (1 - u));
                    }
                    FxLayers.Light(o, Murk, R * 1.1f, 0.9f * U(t, 0.02f, bang) * (1 - U(t, 0.16f, 0.5f)), 0, 4, 2);
                    return 1.4f;
                }
                // Three nails of the hand, and a red soul off down the line.
                case "life_drain":
                {
                    for (int k = -1; k <= 1; k++)
                        if (In(t, 0.02f, 0.24f)) Put(o, FxShape.Cut, FxRamp.Blood, 16, t < 0.1f ? 2 : t < 0.16f ? 5 : 9, -dy * 5 * k, 2 + dx * 5 * k, 1, face + 14 * k);
                    Fly(o, FxShape.Dot, FxRamp.Blood, 1, 2, 5, t, 0.02f, 0.3f, 2, 13, seed, hop: 4);
                    for (int i = 0; i < 3; i++)
                    {
                        float u = (t - 0.08f - 0.06f * i) / 0.34f;
                        if (In(u, 0, 1)) Put(o, FxShape.Wisp, i == 1 ? Wraith : FxRamp.Blood, 5, ((int)(t * 12) + i) & 3, -dx * 40 * u * u, 2 - dy * 40 * u * u + 4 * (float)Math.Sin(u * 6 + i), 1 - U(u, 0.6f, 1), face + 180);
                    }
                    Ring(o, FxRamp.Blood, t, 0.02f, 9, 1, 0.08f, 0.22f);
                    return 0.55f;
                }
                // One of the army, up to a dozen at once: earth over it as it stands, a hand, and at the blow its soul lit.
                case "army_of_dead":
                {
                    const float slam = 1.17f;
                    FxLayers.Splits(o, Wraith, 3, t, 0, 0.9f, 11, seed, 0, -4);
                    for (int i = 0; i < 4; i++)
                    {
                        // Clods thrown off its shoulders.
                        float u = t / (0.3f + 0.14f * Rnd(seed, i, 71));
                        if (u < 1) Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i & 1), 4 + (i & 3), (i - 1.5f) * (3 + 5 * u), -5 + 20 * (float)Math.Sin(Math.PI * Math.Min(1, 0.15f + 0.85f * u)) * (0.6f + 0.4f * Rnd(seed, i, 72)), 1 - U(u, 0.8f, 1));
                    }
                    if (t < 1.5f) Put(o, FxShape.Shadow, Wraith, 20, 0, 0, -4, 0.8f * U(t, 0, 0.1f) * (1 - U(t, 1.1f, 1.5f)), 0, true);
                    Fly(o, FxShape.Bone, Ivory, 6, LongBone, 3, t, 0.02f, 0.45f, 2, 13, seed, hop: 12, aimed: true);
                    if (In(t, 0.04f, 0.6f)) Put(o, FxShape.Bone, Ivory, 9, BoneHand, ((seed & 1) == 0 ? 9 : -9) + (float)Math.Sin(t * 26), -11 + 9 * Out(U(t, 0.04f, 0.16f)) - 9 * U(t, 0.46f, 0.6f));
                    if (In(t, slam, slam + 0.34f))
                    {
                        float u = U(t, slam, slam + 0.34f);
                        Put(o, FxShape.Beam, Wraith, u < 0.4f ? 5 : 2, (int)(t * 16) & 3, 0, 13, 1 - u, 90);
                        Put(o, FxShape.Edge, Wraith, SkillFxArt.Even(10 + 18 * Out(u)), 1, 0, -4, 1 - u, 0, true);
                    }
                    return 1.55f;
                }
                // One beat of the reaping, and the breast it goes to.
                case "soul_harvest":
                {
                    SoulsIn(o, Wraith, 6, t, 0, 0.44f, Math.Min(R, 96) * 0.5f, Math.Min(R, 96) * 0.95f, seed, 0, Body, 5, 80);
                    if (In(t, 0.3f, 0.5f)) Put(o, FxShape.Edge, Wraith, SkillFxArt.Even(26 - 16 * U(t, 0.3f, 0.5f)), 1, 0, Body, 1 - U(t, 0.42f, 0.5f));
                    return 0.5f;
                }
                default: return -1;
            }
        }

        static float NecromancerShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "soul_bolt") return -1;
            // A small skull, its jaw going, at the head of the soul it came out of.
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            for (int i = 4; i >= 1; i--)
            {
                float s = 2.6f * (float)Math.Sin(t * 20 - i * 1.1f) * i * 0.4f, far = i * 6.5f;
                Put(o, FxShape.Wisp, i == 3 ? FxRamp.Violet : Wraith, i < 2 ? 9 : i < 3 ? 7 : 5, ((int)(t * 12) + i) & 3, -dx * far - dy * s, -dy * far + dx * s, 1 - i * 0.15f, face);
            }
            for (int i = 0; i < 3; i++)
            {
                float u = Frac(t * 2.6f + i / 3f);
                Put(o, FxShape.Dot, Ivory, 1, 2, -dx * (8 + 26 * u) - dy * 5 * (i - 1), -dy * (8 + 26 * u) + dx * 5 * (i - 1) - 5 * u, 1 - u);
            }
            Put(o, FxShape.Bone, Wraith, 9, LitSkull, 0, (int)(t * 11) & 1);
            FxLayers.Light(o, Wraith, 20, 0.6f);
            return 0;
        }

        static float NecromancerLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "bone_armor") return -1;
            NecromancerPlates(o, t, 1, 1);
            for (int i = 0; i < 4; i++)
            {
                float u = Frac(t * 0.8f + i * 0.25f);
                Put(o, FxShape.Dot, Wraith, 1, 2, (i - 1.5f) * 6 + 2 * (float)Math.Sin(t * 5 + i), -2 + 18 * u, 0.9f * (1 - u));
            }
            return 0;
        }
    }
}
