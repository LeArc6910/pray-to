using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The druid's effects anew (Docs/PlayerMotion.md): what grows. Three shapes and no others carry the class - a ring of
    // thorned vine, broad leaves, and three claw marks side by side - in leaf green, moss and the dust of the ground.
    // Everything comes up out of the earth slowly and lets go fast, and what has grown withers (leaf, moss, dust) and
    // falls apart; nothing blows past on a wind, which is the ranger's.
    // The beasts' skills are used by a beast that has two pictures only, so a great paw, a claw or a jaw of leaves does
    // the acting; and a shape is changed inside a husk of leaves, because the body is swapped in a single tick.
    static partial class SkillFx
    {
        static partial void DruidNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = DruidCast(skill, c, t, o); break;
                case FxProgram.Hit: life = DruidHit(skill, c, t, o); break;
                case FxProgram.Loop: life = DruidLoop(skill, c, t, o); break;
            }
        }

        static float DruidCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "thorn_vine": return DruidVineCast(c, t, o);
                case "wolf_form": return DruidWolf(c, t, o);
                case "bear_form": return DruidBear(c, t, o);
                case "regrowth_rain": return DruidRain(c, t, o);
                case "claw": return DruidRake(c, t, o);
                case "maul": return DruidMaul(c, t, o);
                case "entangling_roots": return DruidRootsCast(c, t, o);
                case "pack_howl": return DruidHowl(c, t, o);
                case "pack_hunt": return DruidHunt(c, t, o);
                case "thick_hide": return DruidHide(c, t, o);
                case "nature_wrath": return DruidWrathCast(c, t, o);
                case "ancient_treant": return DruidTreant(c, t, o);
                case "dragon_awakening": return DruidDragon(c, t, o);
                default: return -1;
            }
        }

        static float DruidHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "thorn_vine": return DruidVineHit(c, t, o);
                case "entangling_roots": return DruidRootsHit(c, t, o);
                case "nature_wrath": return DruidWrathHit(c, t, o);
                default: return -1;
            }
        }

        static float DruidLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "pack_howl": return DruidHowlLoop(c, t, o);
                case "thick_hide": return DruidHideLoop(c, t, o);
                default: return -1;
            }
        }

        // ---- what they are made of ----

        // What has grown goes from leaf to moss to dust as it withers.
        static FxRamp DruidWither(float u) => u < 0.3f ? FxRamp.Leaf : u < 0.65f ? FxRamp.Moss : FxRamp.Dust;

        // Vine or root laid end to end along a bend, as far as it has grown; a leaf at each joint once it is passed.
        static void DruidBend(List<FxStamp> o, FxRamp ramp, int kind, float x0, float y0, float mx, float my, float x1, float y1, int pieces, float grown, int seed,
            int leaf = 0, float alpha = 1, bool ground = false, float gone = 0)
        {
            for (int i = 0; i < pieces; i++)
            {
                float a = i / (float)pieces, b = Math.Min((i + 1f) / pieces, grown);
                if (b <= a) return;
                if (gone > 0 && Rnd(seed, i, 61) < gone) continue;
                float ax = (1 - a) * (1 - a) * x0 + 2 * a * (1 - a) * mx + a * a * x1, ay = (1 - a) * (1 - a) * y0 + 2 * a * (1 - a) * my + a * a * y1;
                float bx = (1 - b) * (1 - b) * x0 + 2 * b * (1 - b) * mx + b * b * x1, by = (1 - b) * (1 - b) * y0 + 2 * b * (1 - b) * my + b * b * y1;
                float far = (float)Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                if (far < 3) continue;
                float turn = (float)(Math.Atan2(by - ay, bx - ax) * 180 / Math.PI);
                int variant = kind == SkillFxArt.SprigRoot ? (i + seed) & 3 : (i + seed) & 7;
                Sprig(o, ramp, 2 * (int)Math.Round((far + 3) / 2), kind + variant, (ax + bx) / 2, (ay + by) / 2, alpha, turn, ground);
                if (leaf <= 0 || grown < (i + 1f) / pieces) continue;
                float side = (i + seed & 1) == 0 ? 52 : -52;
                Sprig(o, ramp, leaf, SkillFxArt.SprigLeaf + (i & 1), bx + Cos(turn + side) * leaf * 0.5f, by + Sin(turn + side) * leaf * 0.5f, alpha, turn + side, ground);
            }
        }

        // The class's own ring: thorned vine running round a flattened circle, leaves at its joints. It grows round from
        // one side to the other, turns a little while it stands, withers, and breaks into lengths that fall outward.
        static void DruidRing(List<FxStamp> o, float t, float from, float grow, float wither, float end, float radius, int pieces, int seed, float turn = 0, float flat = 0.62f,
            float cx = 0, float cy = 0, int leaf = 7, bool ground = false, float spin = 0)
        {
            if (!In(t, from, end)) return;
            float grown = Out(U(t, from, from + grow)), old = U(t, wither, end), chord = 2 * radius * (float)Math.Sin(Math.PI / pieces);
            var ramp = DruidWither(old);
            for (int i = 0; i < pieces; i++)
            {
                float step = grown * pieces - i;
                if (step <= 0) return;
                // It breaks a length at a time, none of them at the same moment.
                float fall = U(old, 0.35f + 0.3f * Rnd(seed, i, 62), 1);
                float at = turn + spin * (t - from) + (i + 0.5f) / pieces * 360, r = radius * (1 + 0.16f * fall);
                float x = cx + Cos(at) * r, y = cy + Sin(at) * r * flat - 3 * fall;
                float along = (float)(Math.Atan2(Cos(at) * flat, -Sin(at)) * 180 / Math.PI), squash = (float)Math.Sqrt(Sin(at) * Sin(at) + Cos(at) * Cos(at) * flat * flat);
                int length = 2 * (int)Math.Round((chord * squash + 3) * Math.Min(1, step) * (1 - 0.6f * fall) / 2);
                if (length >= 4) Sprig(o, ramp, length, SkillFxArt.SprigVine + (i + seed & 7), x, y, 1 - fall * fall, along + 50 * fall * (Rnd(seed, i, 63) - 0.5f), ground);
                if (leaf > 0 && step > 1 && (i & 1) == 0)
                    Sprig(o, ramp, leaf, SkillFxArt.SprigLeaf + (i >> 1 & 1), cx + Cos(at) * (r + leaf * 0.6f), cy + Sin(at) * (r + leaf * 0.6f) * flat - 6 * fall, 1 - fall, at + 24, ground);
            }
        }

        // A husk of leaves shut over the body, so that what goes in as one shape comes out as another; it bursts open.
        static void DruidHusk(List<FxStamp> o, float t, float shut, float burst, float end, float wide, float tall, int count, int seed, float cx = 0, float cy = Body, float far = 34)
        {
            if (t >= end) return;
            if (t < burst)
            {
                // The dark between the leaves.
                float swell = 0.9f + 0.18f * U(t, shut, burst);
                Put(o, FxShape.Lump, FxRamp.Moss, SkillFxArt.Even(wide * 1.5f * swell), 13, cx, cy - tall * 0.28f);
                Put(o, FxShape.Lump, FxRamp.Moss, SkillFxArt.Even(wide * 1.35f * swell), 14, cx, cy + tall * 0.3f);
            }
            float away = Out(U(t, burst, end)), closed = shut <= 0 ? 1 : Out(U(t, 0, shut));
            for (int i = 0; i < count; i++)
            {
                float at = (i * 0.382f + 0.1f * Rnd(seed, i, 64)) * 360, ring = 0.35f + 0.65f * ((i * 7 % count) / (float)count);
                float x = Cos(at) * wide * ring, y = Sin(at) * tall * ring;
                float turn = at * 0.35f + 62 + (x < 0 ? 50 : 0) + (t < burst ? 9 * Sin(t * 1500 + i * 70) : 0);
                if (t < burst)
                {
                    float open = 1 + 1.6f * (1 - closed);
                    Sprig(o, i % 3 == 0 ? FxRamp.Moss : FxRamp.Leaf, 13, SkillFxArt.SprigLeaf + (i & 1), cx + x * open, cy + y * open, closed + 0.3f, turn);
                    continue;
                }
                float reach = far * (0.55f + 0.6f * Rnd(seed, i, 65));
                Sprig(o, away > 0.75f ? FxRamp.Moss : FxRamp.Leaf, away < 0.5f ? 12 : away < 0.8f ? 9 : 6, SkillFxArt.SprigLeaf + (i & 1), cx + x + Cos(at) * reach * away,
                    cy + y + Sin(at) * reach * 0.7f * away - 9 * away * away, 1 - 0.8f * U(away, 0.8f, 1), turn + (i % 2 == 0 ? 210 : -210) * away);
            }
        }

        // Three claw marks side by side: they run out along the stroke one after another, stand, and close up from behind.
        static void DruidClaws(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float cx, float cy, float angle, float length, float gap, bool heavy = false, bool ground = false)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < 3; i++)
            {
                float start = from + 0.012f * i, grown = Out(U(t, start, start + 0.07f)), shut = U(t, from + life * 0.5f, from + life);
                float full = length * (i == 1 ? 1 : 0.8f), now = full * (grown - shut * 0.85f);
                if (now < 6) continue;
                float mid = full * (grown + shut * 0.85f - 1) / 2, off = (i - 1) * gap;
                Sprig(o, shut > 0.55f ? FxRamp.Moss : ramp, SkillFxArt.Even(now), SkillFxArt.SprigSlash + (heavy ? 1 : 0), cx + Cos(angle) * mid - Sin(angle) * off,
                    cy + Sin(angle) * mid + Cos(angle) * off, 1 - 0.7f * shut * shut, angle, ground);
            }
        }

        // Leaves let go in the air: they fall rocking from side to side and lie down as they reach the floor.
        static void DruidFall(List<FxStamp> o, float t, float from, float until, int count, float wide, float high, float low, int seed, float cx = 0, float cy = 0, int size = 8)
        {
            for (int i = 0; i < count; i++)
            {
                float start = from + (until - from) * 0.45f * Rnd(seed, i, 66), u = U(t, start, until - 0.12f * Rnd(seed, i, 67));
                if (t < start || u >= 1) continue;
                float rock = Sin(t * 420 + i * 97), x = cx + (Rnd(seed, i, 68) - 0.5f) * 2 * wide + 5 * rock;
                float y = cy + high * (0.7f + 0.45f * Rnd(seed, i, 69)), foot = cy + low + (Rnd(seed, i, 70) - 0.5f) * wide * 0.7f;
                Sprig(o, u > 0.7f ? FxRamp.Moss : i % 5 == 0 ? FxRamp.Heal : FxRamp.Leaf, u > 0.85f ? size - 2 : size, SkillFxArt.SprigLeaf + (i & 1), x, y + (foot - y) * u, u > 0.85f ? 0.6f : 1, 34 * rock + (i & 1) * 180);
            }
        }

        // Leaves thrown out from a point, each turning over as it goes and lost as it slows.
        static void DruidFly(List<FxStamp> o, FxRamp ramp, int size, int count, float t, float from, float life, float near, float far, int seed, float hop = 0, float rise = 0,
            float cx = 0, float cy = 0, bool aimed = false, float cone = 360, float toward = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float lasts = life * (0.75f + 0.25f * Rnd(seed, i, 76)), u = (t - from) / lasts;
                if (u < 0 || u >= 1) continue;
                float at = aimed ? toward + cone * ((i + 0.5f) / count - 0.5f) + 12 * (Rnd(seed, i, 77) - 0.5f) : (i + 0.7f * Rnd(seed, i, 77)) / count * 360;
                float r = near + (far * (0.6f + 0.4f * Rnd(seed, i, 78)) - near) * Out(u);
                Sprig(o, u < 0.6f ? ramp : ramp == FxRamp.Fire ? FxRamp.Dust : FxRamp.Moss, u < 0.7f ? size : Math.Max(4, size - 3), SkillFxArt.SprigLeaf + (i & 1), cx + Cos(at) * r,
                    cy + Sin(at) * r * 0.72f + hop * 4 * u * (1 - u) + rise * u, 1 - U(u, 0.7f, 1), at + ((i & 1) == 0 ? 260 : -260) * Out(u));
            }
        }

        // Small crosses of mending rising from the ground.
        static void DruidMend(List<FxStamp> o, float t, float from, float until, int count, float radius, int seed, float cy = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float start = from + (until - from) * 0.6f * i / count, u = U(t, start, start + 0.4f);
                if (t < start || u >= 1) continue;
                float at = Rnd(seed, i, 71) * 360, r = radius * (0.3f + 0.7f * Rnd(seed, i, 72));
                Put(o, FxShape.Plus, FxRamp.Heal, u < 0.7f ? 5 : 3, 0, Cos(at) * r, cy + Sin(at) * r * 0.6f + 16 * u, 1 - u * u);
            }
        }

        // The prints of something running: left and right by turns, each pressed in and slowly lost.
        static void DruidPrints(List<FxStamp> o, float t, float from, float gap, int count, float near, float stride, float angle, int size, bool bear = false, float life = 0.5f, float cx = 0,
            float cy = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float start = from + gap * i, u = U(t, start, start + life);
                if (t < start || u >= 1) continue;
                float r = near + stride * i, side = (i & 1) == 0 ? size * 0.42f : -size * 0.42f;
                Sprig(o, u < 0.25f ? FxRamp.Leaf : u < 0.6f ? FxRamp.Moss : FxRamp.Dust, size, SkillFxArt.SprigPaw + (bear ? 1 : 0), cx + Cos(angle) * r - Sin(angle) * side,
                    cy + Sin(angle) * r + Cos(angle) * side, 1 - 0.8f * u * u, angle - 90, true);
            }
        }

        // ---- one to eight: a single thing that grows ----

        // A palm on the earth, and one vine runs from it along the ground toward the mark.
        static float DruidVineCast(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 0.72f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed;
            float old = U(t, 0.46f, End);
            Put(o, FxShape.Wash, FxRamp.Moss, SkillFxArt.Even(12 + 16 * Out(U(t, 0, 0.12f))), 1, dx * 8, dy * 6 - 2, 0.6f * (1 - old), 0, true);
            DruidRing(o, t, 0.03f, 0.14f, 0.34f, 0.62f, 11, 6, seed, face, 0.6f, dx * 8, dy * 6 - 2, 5, true);
            // Slow out of the hand, then away.
            float run = U(t, 0.05f, 0.4f);
            DruidBend(o, DruidWither(old), SkillFxArt.SprigVine, dx * 9, dy * 7 - 2, dx * 34 - dy * 13, dy * 34 + dx * 13 - 2, dx * 66, dy * 66 - 2, 5, run * run * (3 - 2 * run), seed, 8, 1 - 0.5f * old, true, old * 0.9f);
            FxLayers.Rubble(o, FxRamp.Dust, 4, t, 0.05f, 14, seed, dx * 9, dy * 7);
            DruidFly(o, FxRamp.Leaf, 7, 4, t, 0.06f, 0.4f, 4, 20, seed, 9, 0, dx * 8, dy * 6);
            return End;
        }

        // Each beat the vines come up again round the spot: a ring, and four thorned whips that lash inward.
        static float DruidVineHit(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 0.62f;
            float R = c.Radius, old = U(t, 0.4f, End);
            int seed = c.Seed;
            float turn = 360 * Rnd(seed, 0, 80);
            Put(o, FxShape.Wash, FxRamp.Moss, Steps(R * 1.8f), 2, 0, 0, 0.55f * Math.Min(1, t * 12) * (1 - old), 0, true);
            DruidRing(o, t, 0, 0.16f, 0.38f, End, R * 0.92f, 9, seed, turn, 0.7f, 0, 0, 7, false, 26);
            for (int i = 0; i < 4; i++)
            {
                float at = turn + 45 + i * 90, grown = Out(U(t, 0.03f + 0.03f * i, 0.17f + 0.03f * i)), curl = 24 * U(t, 0.12f, 0.36f);
                float x = Cos(at) * R * 0.7f, y = Sin(at) * R * 0.48f;
                DruidBend(o, DruidWither(old), SkillFxArt.SprigVine, x, y, x * 1.15f, y + 19, Cos(at + curl) * R * 0.16f, y * 0.3f + 15 - 6 * U(t, 0.2f, 0.4f), 2, grown * (1 - 0.8f * old), seed + i, 6, 1 - 0.6f * old);
            }
            DruidFly(o, FxRamp.Leaf, 6, 4, t, 0.1f, 0.42f, 5, R, seed, 12);
            return End;
        }

        // A wolf comes out of the leaves (or goes back in): the husk is torn from within by claws, and prints run off.
        static float DruidWolf(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 0.8f;
            float face = c.Dir * Deg, ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            Put(o, FxShape.Wash, FxRamp.Moss, SkillFxArt.Even(18 + 22 * Out(U(t, 0, 0.2f))), 0, ax, ay - 2, 0.55f * (1 - U(t, 0.4f, End)), 0, true);
            DruidHusk(o, t, 0, 0.13f, 0.58f, 9, 11, 16, seed, ax, ay + 7, 38);
            DruidClaws(o, FxRamp.Leaf, t, 0.1f, 0.3f, ax, ay + 9, -38, 44, 8);
            for (int side = -1; side <= 1; side += 2) DruidPrints(o, t, 0.16f, 0.055f, 3, 14, 10, face + side * 24, 8, false, 0.42f, ax, ay - 2);
            Ring(o, FxRamp.Leaf, t, 0.13f, 30, 2, 0.12f, 0.24f, ax, ay, true);
            return End;
        }

        // A bear rears up out of the leaves and comes down on both forepaws: two prints, the ground split between them.
        static float DruidBear(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 1, Down = 0.4f;
            float ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            DruidHusk(o, t, 0, 0.16f, 0.46f, 11, 14, 17, seed, ax, ay + 9, 30);
            DruidRing(o, t, 0.02f, 0.2f, 0.26f, Down, 17, 7, seed, 90, 0.6f, ax, ay - 2, 0, true);
            if (t >= Down)
            {
                float u = U(t, Down, End);
                // Both forepaws, to either side of where it stands: under the body they could not be read.
                for (int side = -1; side <= 1; side += 2)
                    Sprig(o, u < 0.3f ? FxRamp.Leaf : u < 0.65f ? FxRamp.Moss : FxRamp.Dust, t < Down + 0.03f ? 32 : 28, SkillFxArt.SprigPaw + 1, ax + side * 27, ay - 7, 1 - 0.8f * u * u, side * -14, true);
            }
            FxLayers.Splits(o, FxRamp.Moss, 5, t, Down, 0.92f, 34, seed, ax, ay - 2);
            Ring(o, FxRamp.Dust, t, Down, 44, 3, 0.14f, 0.32f, ax, ay - 2, true);
            // The roar that calls them on.
            Ring(o, FxRamp.Leaf, t, Down + 0.08f, 78, 2, 0.24f, 0.36f, ax, ay, true);
            FxLayers.Rubble(o, FxRamp.Dust, 6, t, Down, 34, seed, ax, ay);
            Puffs(o, FxRamp.Dust, 4, t, Down, 0.85f, 16, 38, seed, 9, 0.55f, ax, ay);
            return End;
        }

        // The hands lift a bough of leaves overhead and it rains; where the drops land the grass comes up in a ring.
        static float DruidRain(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 1.4f;
            int seed = c.Seed;
            float ax = c.AwayX, ay = c.AwayY, open = Out(U(t, 0.05f, 0.3f)), old = U(t, 1.02f, End);
            Put(o, FxShape.Wash, FxRamp.Heal, SkillFxArt.Even(16 + 48 * Out(U(t, 0, 0.5f))), 3, ax, ay - 2, 0.42f * (1 - old), 0, true);
            DruidRing(o, t, 0.24f, 0.44f, 1, End, 34, 10, seed, 90, 0.6f, ax, ay - 2, 6, true);
            // The bough: leaves laid like tiles in a shallow dome over the hands.
            for (int i = 0; i < 9; i++)
            {
                float side = (i - 4) / 4f, x = side * 25 * open, y = 22 + 12 * open - 7 * side * side + 1.5f * Sin(t * 300 + i * 50), away = U(old, 0.05f * i, 0.5f + 0.05f * i);
                Sprig(o, away > 0.3f ? FxRamp.Moss : FxRamp.Leaf, 5 + (int)(9 * open), SkillFxArt.SprigLeaf + (i & 1), ax + x + 8 * away * side, ay + y - 26 * away, 1 - away, 90 - 78 * side + 80 * away);
            }
            // Drops of light down from it.
            for (int i = 0; i < 7; i++)
            {
                float u = (t * 2.4f + i * 0.375f) % 1, at = (Rnd(seed, i, 74) - 0.5f) * 58, fade = U(t, 0.22f, 0.36f) * (1 - U(t, 0.98f, 1.15f));
                Put(o, u < 0.86f ? FxShape.Streak : FxShape.Dot, FxRamp.Heal, u < 0.86f ? 6 : 3, 1, ax + at, ay + 27 - 34 * u + 10 * (Rnd(seed, i, 75) - 0.5f), 0.9f * fade, 90);
            }
            DruidMend(o, t, 0.36f, 1.3f, 5, 30, seed);
            return End;
        }

        // ---- eleven to nineteen: two beats and the floor ----

        // Left, right, and both together: three rakes of the claws, the last of them left in the ground.
        static float DruidRake(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 0.86f;
            float R = c.Radius, face = c.Dir * Deg, dx = Cos(face), dy = Sin(face);
            int seed = c.Seed;
            float mx = dx * R * 0.45f, my = dy * R * 0.45f + 5;
            DruidClaws(o, FxRamp.Leaf, t, 0.01f, 0.22f, mx, my, face + 52, R * 1.8f, 8);
            DruidClaws(o, FxRamp.Leaf, t, 0.12f, 0.22f, mx, my, face - 52, R * 1.8f, 8);
            // Both paws at once, side by side, closing on what is in front.
            DruidClaws(o, FxRamp.Heal, t, 0.25f, 0.3f, mx * 1.5f - dy * 17, my + dx * 17, face - 17, R * 1.7f, 7, true);
            DruidClaws(o, FxRamp.Leaf, t, 0.27f, 0.3f, mx * 1.5f + dy * 17, my - dx * 17, face + 17, R * 1.7f, 7, true);
            // What they leave in the ground.
            DruidClaws(o, FxRamp.Dust, t, 0.31f, 0.54f, mx * 1.5f - dy * 17, my + dx * 17 - 7, face - 17, R * 1.4f, 7, false, true);
            DruidClaws(o, FxRamp.Dust, t, 0.33f, 0.52f, mx * 1.5f + dy * 17, my - dx * 17 - 7, face + 17, R * 1.4f, 7, false, true);
            Ring(o, FxRamp.Leaf, t, 0.26f, R, 2, 0.1f, 0.26f, 0, 0, true);
            DruidFly(o, FxRamp.Leaf, 7, 5, t, 0.06f, 0.4f, 8, R * 1.1f, seed, 8, 0, 0, 5, true, 110, face + 50);
            DruidFly(o, FxRamp.Leaf, 7, 5, t, 0.16f, 0.4f, 8, R * 1.1f, seed + 1, 8, 0, 0, 5, true, 110, face - 50);
            DruidFly(o, FxRamp.Moss, 8, 9, t, 0.28f, 0.54f, 10, R * 1.5f, seed + 2, 12, 0, 0, 5);
            FxLayers.Rubble(o, FxRamp.Dust, 5, t, 0.27f, R, seed, mx, my - 6);
            return End;
        }

        // One great paw of leaves falls on the spot; the ground breaks, and roots stand up out of the cracks.
        static float DruidMaul(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 1.1f, Down = 0.07f;
            float R = c.Radius, face = c.Dir * Deg;
            int seed = c.Seed;
            float u = U(t, Down, End);
            if (t < Down)
            {
                float fall = U(t, 0, Down);
                Sprig(o, FxRamp.Leaf, 32, SkillFxArt.SprigPaw + 1, 0, 44 * (1 - fall * fall) + 4, 1, face - 90);
            }
            else
            {
                Put(o, FxShape.Wash, FxRamp.Dust, Steps(R * 1.9f), 1, 0, -2, 0.6f * (1 - u), 0, true);
                // Pressed into the earth: a pale lip of it, the print a shade darker within, and five claws ahead of the toes.
                int across = SkillFxArt.Even(R * (t < Down + 0.03f ? 1.6f : 1.4f));
                Sprig(o, FxRamp.Dust, across + 6, SkillFxArt.SprigPaw + 1, 0, 0, 0.75f * (1 - u * u), face - 90, true);
                Sprig(o, t < Down + 0.06f ? FxRamp.Leaf : FxRamp.Moss, across, SkillFxArt.SprigPaw + 1, 0, -2, (t < Down + 0.06f ? 1 : 0.8f) * (1 - u * u), face - 90, true);
                for (int i = -2; i <= 2; i++)
                {
                    float at = face + i * 27, far = R * (0.6f + 0.06f * Out(U(t, Down, Down + 0.08f)));
                    Sprig(o, u < 0.45f ? FxRamp.Leaf : FxRamp.Moss, SkillFxArt.Even(12 * (1 - 0.5f * u)), SkillFxArt.SprigSlash + 1, Cos(at) * far, Sin(at) * far - 2, 1 - u * u, at, true);
                }
            }
            FxLayers.Splits(o, FxRamp.Moss, 5, t, Down, 0.9f, R * 1.1f, seed, 0, -2);
            FxLayers.Shock(o, FxRamp.Dust, t, Down, R * 1.15f, 0, -2, 0.34f, true);
            DruidClaws(o, FxRamp.Leaf, t, 0.03f, 0.24f, 0, 12, face - 90, R * 1.3f, 11, true);
            // The second beat: what lay under the ground comes up round the print.
            Roots(o, t, 0.2f, End - 0.06f, 7, R * 0.95f, 20, seed, 26, 0, -2);
            FxLayers.Rubble(o, FxRamp.Dust, 5, t, Down, R, seed, 0, 0);
            DruidFly(o, FxRamp.Leaf, 8, 9, t, Down, 0.6f, 8, R * 1.3f, seed + 3, 18);
            Puffs(o, FxRamp.Dust, 4, t, Down, 0.8f, R * 0.5f, R * 1.1f, seed, 10, 0.6f);
            if (t < 0.22f) FxLayers.Light(o, FxRamp.Leaf, R * 1.2f, 0.5f * (1 - U(t, 0.05f, 0.22f)), 0, 2);
            return End;
        }

        // The staff in the earth: roots wind round its foot and run away under the ground toward the mark.
        static float DruidRootsCast(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 1.02f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed;
            float old = U(t, 0.7f, End), x = dx * 9, y = dy * 7 - 2;
            Put(o, FxShape.Wash, FxRamp.Moss, SkillFxArt.Even(14 + 26 * Out(U(t, 0, 0.3f))), 2, x, y, 0.6f * (1 - old), 0, true);
            FxLayers.Splits(o, FxRamp.Moss, 5, t, 0.03f, 0.8f, 24, seed, x, y);
            DruidRing(o, t, 0.1f, 0.3f, 0.62f, End, 18 - 5 * U(t, 0.4f, 0.5f), 8, seed, face + 180, 0.6f, x, y, 6, true, 60);
            for (int i = -1; i <= 1; i++)
            {
                float run = U(t, 0.05f + 0.03f * Math.Abs(i), 0.38f), wide = i * 30 + (i == 0 ? 10 : 0), end = 62 + (i == 0 ? 12 : 0);
                DruidBend(o, FxRamp.Leaf, SkillFxArt.SprigRoot, x, y, x + dx * 26 - dy * wide, y + dy * 26 + dx * wide, dx * end - dy * i * 14, dy * end + dx * i * 14 - 2, 3, run * run * (3 - 2 * run) * (1 - old), seed + i + 1,
                    i == 0 ? 8 : 6, 1, true);
            }
            FxLayers.Rubble(o, FxRamp.Dust, 5, t, 0.04f, 18, seed, x, y);
            DruidFly(o, FxRamp.Leaf, 7, 6, t, 0.42f, 0.46f, 6, 26, seed, 12, 0, x, y);
            return End;
        }

        // Roots stand up all round the spot, bend over it like the ribs of a cage, and are pulled tight.
        static float DruidRootsHit(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 1.55f;
            float R = c.Radius, old = U(t, 1.2f, End), tight = Out(U(t, 0.2f, 0.32f));
            int seed = c.Seed;
            float turn = 40 * Rnd(seed, 0, 81);
            Put(o, FxShape.Wash, FxRamp.Moss, Steps(R * 2), 2, 0, -2, 0.6f * Math.Min(1, t * 12) * (1 - old), 0, true);
            DruidRing(o, t, 0.02f, 0.18f, 1.12f, End, R * (1 - 0.1f * tight), 11, seed, turn, 0.66f, 0, -2, 8, false);
            for (int i = 0; i < 7; i++)
            {
                float at = turn + 22 + i * 360f / 7, grown = Out(U(t, 0.012f * i, 0.16f + 0.012f * i)) * (1 - old);
                float x = Cos(at) * R * 0.86f, y = Sin(at) * R * 0.58f - 2, top = 32 - 11 * tight + 1.2f * Sin(t * 500 + i * 40) * (1 - old);
                DruidBend(o, FxRamp.Leaf, SkillFxArt.SprigRoot, x, y, x * (1.2f - 0.2f * tight), y + top, x * 0.12f, y * 0.12f + top * 0.62f, 2, grown, seed + i);
            }
            // A second ring closes on the middle as it is pulled in.
            DruidRing(o, t, 0.2f, 0.12f, 1.05f, End - 0.1f, R * 0.44f, 7, seed + 5, 180 - turn, 0.6f, 0, 7, 0);
            FxLayers.Rubble(o, FxRamp.Dust, 4, t, 0.02f, R, seed);
            Ring(o, FxRamp.Leaf, t, 0.22f, R, 2, 0.08f, 0.24f, 0, -2, true);
            Puffs(o, FxRamp.Dust, 3, t, 0.02f, 0.6f, R * 0.7f, R * 1.1f, seed, 8, 0.5f);
            return End;
        }

        // ---- twenty-three to thirty-seven: three beats, one great shape, light ----

        // A moon with a wreath of vine rises behind the wolf; three calls go out, and prints run from it on every side.
        static float DruidHowl(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 1.4f;
            int seed = c.Seed;
            float up = Out(U(t, 0, 0.24f)), old = U(t, 0.98f, End), my = 26 + 18 * up;
            Darken(o, FxRamp.Moss, t, 0, 0.1f, 0.8f, 0.4f, 74, 0.42f);
            if (old < 1)
            {
                FxLayers.Light(o, FxRamp.Heal, 34, 0.5f * up * (1 - old), 0, my);
                int across = SkillFxArt.Even(30 * (0.5f + 0.5f * up));
                Put(o, FxShape.Lump, FxRamp.Heal, SkillFxArt.Even(across * 0.86f), 4, 0, my, up * (1 - old), 0, true);
                Put(o, FxShape.Edge, FxRamp.Heal, across, 3, 0, my, up * (1 - old), 0, true);
                Put(o, FxShape.Lump, FxRamp.Heal, SkillFxArt.Even(across * 0.6f), 0, -2, my + 2, 0.9f * up * (1 - old), 0, true);
                DruidRing(o, t, 0.06f, 0.28f, 0.92f, End, 20, 10, seed, -90, 1, 0, my, 7, true, 20);
            }
            for (int i = 0; i < 3; i++)
            {
                float at = 0.06f + 0.19f * i;
                Ring(o, i == 1 ? FxRamp.Heal : FxRamp.Leaf, t, at, 42 + 27 * i, 3 - i / 2, 0.26f, 0.42f, 0, i == 0 ? 6 : 0, i > 0);
                DruidFly(o, FxRamp.Leaf, 8, 6, t, at, 0.5f, 12, 44 + 20 * i, seed + i, 6);
            }
            // The pack is off, eight ways.
            for (int i = 0; i < 6; i++) DruidPrints(o, t, 0.28f + 0.02f * i, 0.075f, 4, 22, 17, i * 60 + 30, 10, false, 0.46f, 0, -2);
            DruidClaws(o, FxRamp.Leaf, t, 0.44f, 0.4f, -34, 10, 58, 40, 7);
            DruidClaws(o, FxRamp.Leaf, t, 0.48f, 0.4f, 34, 10, 122, 40, 7);
            DruidFall(o, t, 0.6f, End, 7, 30, 44, 0, seed);
            return End;
        }

        // While the howl lasts: two leaves run round the feet like a pair of wolves, and now and then a print is left.
        static float DruidHowlLoop(in FxContext c, float t, List<FxStamp> o)
        {
            for (int i = 0; i < 2; i++)
            {
                for (int k = 0; k < 3; k++)
                {
                    float at = t * 210 + i * 180 - k * 20;
                    Sprig(o, k == 0 ? FxRamp.Heal : k == 1 ? FxRamp.Leaf : FxRamp.Moss, 8 - 2 * k, SkillFxArt.SprigLeaf + i, Cos(at) * 15, Sin(at) * 8 + 1, 0.95f - 0.25f * k, (float)(Math.Atan2(Cos(at) * 0.55f, -Sin(at)) * 180 / Math.PI));
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float u = (t * 0.8f + i / 3f) % 1, at = 120 * i + 75 * (int)(t * 0.8f + i / 3f);
                Sprig(o, u < 0.5f ? FxRamp.Leaf : FxRamp.Moss, 7, SkillFxArt.SprigPaw, Cos(at) * 13, Sin(at) * 8 - 2, 0.7f * (1 - u), at - 90, true);
            }
            return 1;
        }

        // Two thickets come up where the wolves will stand; eyes open in them, they are clawed apart, and the hunt is on.
        static float DruidHunt(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 1.45f;
            float face = c.Dir * Deg;
            int seed = c.Seed;
            DruidRing(o, t, 0, 0.2f, 0.62f, 1.2f, 30, 12, seed, 135, 0.62f, 0, -2, 7, true, 40);
            for (int i = 0; i < 2; i++)
            {
                // Where the first and second of a summons appear: behind on the left, ahead on the right.
                float at = 135 + 180 * i, x = Cos(at) * 24, y = Sin(at) * 24 - 2, from = 0.05f + 0.14f * i, burst = 0.4f + 0.1f * i;
                if (t < from) continue;
                float s = t - from, open = burst - from;
                Put(o, FxShape.Wash, FxRamp.Moss, SkillFxArt.Even(12 + 24 * Out(U(s, 0, 0.2f))), 1 + i, x, y, 0.6f * (1 - U(t, 0.9f, End)), 0, true);
                DruidHusk(o, s, 0.16f, open, open + 0.5f, 9, 10, 10, seed + i, x, y + 8, 30);
                if (s > 0.16f && t < burst + 0.05f)
                    for (int eye = -1; eye <= 1; eye += 2) Put(o, FxShape.Dot, FxRamp.Gold, t < burst - 0.06f ? 2 : 3, 0, x + 3 * eye, y + 10);
                DruidClaws(o, i == 0 ? FxRamp.Leaf : FxRamp.Heal, t, burst - 0.02f, 0.34f, x, y + 9, i == 0 ? -50 : 230, 46, 8, true);
                Ring(o, FxRamp.Leaf, t, burst, 26, 2, 0.1f, 0.26f, x, y, true);
                DruidPrints(o, t, burst + 0.08f, 0.07f, 6, 12, 14, face, 10, false, 0.5f, x, y);
                if (In(t, burst, burst + 0.16f)) FxLayers.Light(o, FxRamp.Leaf, 30, 0.6f * (1 - U(t, burst, burst + 0.16f)), x, y + 6);
            }
            // The great shape: a jaw's worth of claw marks sweeping past on both sides, the way they run.
            float dx = Cos(face), dy = Sin(face);
            DruidClaws(o, FxRamp.Leaf, t, 0.66f, 0.42f, dx * 56 - dy * 24, dy * 56 + dx * 24, face - 16, 72, 10, true);
            DruidClaws(o, FxRamp.Leaf, t, 0.71f, 0.42f, dx * 56 + dy * 24, dy * 56 - dx * 24, face + 16, 72, 10, true);
            DruidFly(o, FxRamp.Leaf, 8, 10, t, 0.64f, 0.6f, 16, 92, seed + 4, 10, 0, 0, 4, true, 80, face);
            return End;
        }

        // The hide of the wood: plates of leaf and bark come up out of the ground, close about the body and ring like a shield.
        static float DruidHide(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 1.4f, Shut = 0.31f;
            float ax = c.AwayX, ay = c.AwayY, old = U(t, 0.96f, End);
            int seed = c.Seed;
            Put(o, FxShape.Wash, FxRamp.Moss, SkillFxArt.Even(20 + 36 * Out(U(t, 0, 0.3f))), 2, ax, ay - 2, 0.55f * (1 - old), 0, true);
            DruidRing(o, t, 0.02f, 0.26f, 0.9f, End, 27, 11, seed, -90, 0.62f, ax, ay - 2, 8, true, -30);
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 8; i++)
                {
                    // From wide and low to close and in rows, each row over the one below.
                    float start = 0.02f + 0.05f * row + 0.008f * i, shut = U(t, start, Shut + 0.02f * row), pull = shut * shut, away = U(old, 0.2f * Rnd(seed, row * 8 + i, 82), 0.8f);
                    if (t < start) continue;
                    float at = i * 45 + row * 22.5f + 150 * (1 - Out(shut)), ease = Out(U(t, Shut + 0.14f, Shut + 0.36f)) * (Sin(at) > 0.3f ? 0.35f : 1), wide = 36 - (17 + row * 1.5f) * pull + 7 * ease - 2 * (float)Math.Exp(-14 * Math.Max(0, t - Shut)) + 14 * away;
                    float x = Cos(at) * wide, y = Sin(at) * wide * 0.42f + (4 + row * 8.5f) * pull * (1 - 0.85f * ease) - 5 * ease - 14 * away * away;
                    var ramp = away > 0.4f ? FxRamp.Dust : row == 1 ? FxRamp.Moss : t > Shut && t < Shut + 0.12f + 0.05f * row ? FxRamp.Heal : FxRamp.Leaf;
                    // The far ones lie behind the body.
                    Sprig(o, ramp, 15, SkillFxArt.SprigLeaf + (i & 1), ax + x, ay + y, 1 - away, 90 - Cos(at) * (26 + 34 * ease) + 120 * away, Sin(at) > 0.3f);
                }
            }
            FxLayers.Shock(o, FxRamp.Leaf, t, Shut, 46, ax, ay + 4, 0.34f, true);
            if (In(t, Shut, Shut + 0.2f)) FxLayers.Light(o, FxRamp.Leaf, 44, 0.65f * (1 - U(t, Shut, Shut + 0.2f)), ax, ay + 8);
            // It rings a second time, outward, as the chest swells.
            Ring(o, FxRamp.Heal, t, 0.52f, 58, 2, 0.18f, 0.36f, ax, ay, true);
            FxLayers.Rubble(o, FxRamp.Dust, 8, t, 0.04f, 30, seed, ax, ay);
            DruidFall(o, t, 0.7f, End, 6, 26, 30, 0, seed, ax, ay, 7);
            return End;
        }

        // While the hide holds: five plates go slowly round the waist, and a glint runs from one to the next.
        static float DruidHideLoop(in FxContext c, float t, List<FxStamp> o)
        {
            int lit = (int)(t * 3) % 8;
            for (int i = 0; i < 5; i++)
            {
                float at = t * 34 + i * 72, x = Cos(at) * 14, y = Sin(at) * 6 + 6 + 0.8f * Sin(t * 160 + i * 72);
                Sprig(o, i == lit ? FxRamp.Heal : (i & 1) == 0 ? FxRamp.Leaf : FxRamp.Moss, 11, SkillFxArt.SprigLeaf + (i & 1), x, y, 0.95f, 90 - Cos(at) * 24, Sin(at) > 0.2f);
            }
            return 1;
        }

        // Both hands in the earth, then up with all of it: vines climb with the arms, the leaves are stirred into a wheel
        // overhead, and the wheel is thrown.
        static float DruidWrathCast(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 1.6f, Thrown = 1;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed;
            float old = U(t, 1.06f, 1.45f);
            Darken(o, FxRamp.Moss, t, 0, 0.12f, 0.9f, 0.4f, 80, 0.45f);
            FxLayers.Splits(o, FxRamp.Moss, 5, t, 0.04f, 1.1f, 40, seed, 0, -2);
            DruidRing(o, t, 0.03f, 0.3f, 1, 1.5f, 32, 10, seed, face, 0.62f, 0, -2, 8, true, 26);
            // Four vines climbing about the body, leaning in, let go when the wheel is thrown.
            for (int i = 0; i < 4; i++)
            {
                float at = i * 90 + 45, x = Cos(at) * 24, y = Sin(at) * 13 - 2, grown = Out(U(t, 0.2f + 0.012f * i, 0.46f)) * (1 - Out(old));
                float sway = 3 * Sin(t * 330 + i * 72) * U(t, 0.5f, 0.6f);
                DruidBend(o, DruidWither(old), SkillFxArt.SprigVine, x, y, x * 1.35f, y + 26, x * 0.62f + sway, y * 0.5f + 46, 2, grown, seed + i, 8, 1, Sin(at) > 0.3f);
            }
            // The wheel overhead.
            if (In(t, 0.42f, Thrown + 0.34f))
            {
                float s = U(t, 0.42f, 0.6f), spin = 420 * (t - 0.42f) + 620 * Math.Max(0, t - 0.6f), go = U(t, Thrown, Thrown + 0.34f), r = 12 + 18 * Out(s);
                float wx = dx * 100 * go * go, wy = 46 + dy * 100 * go * go - 40 * go;
                for (int i = 0; i < 14; i++)
                {
                    float at = spin + i * 360f / 14, wide = r * ((i & 1) == 0 ? 1 : 0.62f);
                    Sprig(o, i % 4 == 0 ? FxRamp.Heal : (i & 1) == 0 ? FxRamp.Leaf : FxRamp.Moss, 11, SkillFxArt.SprigLeaf + (i & 1), wx + Cos(at) * wide, wy + Sin(at) * wide * 0.5f, s * (1 - go * go), (float)(Math.Atan2(Cos(at) * 0.5f, -Sin(at)) * 180 / Math.PI));
                }
                if (t < Thrown + 0.1f) FxLayers.Light(o, FxRamp.Leaf, 34, 0.55f * s, wx, wy);
            }
            // Thrown: the wave of it goes along the ground.
            Ring(o, FxRamp.Leaf, t, Thrown, 62, 3, 0.14f, 0.34f, 0, 0, true);
            DruidFly(o, FxRamp.Leaf, 9, 7, t, Thrown + 0.02f, 0.5f, 16, 100, seed + 2, 14, 0, 0, 8, true, 70, face);
            FxLayers.Rubble(o, FxRamp.Dust, 5, t, 0.06f, 30, seed);
            Puffs(o, FxRamp.Dust, 3, t, 0.05f, 0.6f, 14, 34, seed, 9, 0.5f);
            return End;
        }

        // Each beat the whole circle comes up as a wheel of thorns, two rings turning against each other, spokes between.
        static float DruidWrathHit(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 0.64f;
            float R = c.Radius, old = U(t, 0.42f, End);
            int seed = c.Seed;
            float turn = 360 * Rnd(seed, 0, 83);
            Put(o, FxShape.Wash, FxRamp.Moss, Steps(R * 1.9f, 16), 2, 0, 0, 0.5f * Math.Min(1, t * 14) * (1 - old), 0, true);
            DruidRing(o, t, 0, 0.16f, 0.38f, End, R * 0.94f, 12, seed, turn, 0.72f, 0, 0, 9, false, 40);
            DruidRing(o, t, 0.04f, 0.14f, 0.36f, End - 0.04f, R * 0.52f, 7, seed + 3, -turn, 0.72f, 0, 0, 7, false, -80);
            for (int i = 0; i < 7; i++)
            {
                float start = 0.02f + 0.014f * i, at = turn + i * 360f / 7 + 30 * (t - start), grown = Out(U(t, start, start + 0.12f)) * (1 - Out(old));
                float x = Cos(at) * R * 0.6f, y = Sin(at) * R * 0.44f;
                // Thorns of root, leaning out.
                DruidBend(o, FxRamp.Leaf, SkillFxArt.SprigRoot, x, y - 3, x * 1.2f, y + 10, x * 1.5f, y * 1.4f + 17, 1, grown, seed + i, 9);
            }
            FxLayers.Shock(o, FxRamp.Leaf, t, 0.02f, R, 0, 0, 0.28f, true);
            DruidFly(o, FxRamp.Leaf, 9, 7, t, 0.05f, 0.5f, 10, R * 1.05f, seed + 1, 22);
            FxLayers.Rubble(o, FxRamp.Dust, 4, t, 0.02f, R * 0.9f, seed);
            if (t < 0.2f) FxLayers.Light(o, FxRamp.Leaf, R * 0.9f, 0.5f * (1 - U(t, 0.04f, 0.2f)), 0, 4);
            return End;
        }

        // ---- the last ones ----

        // Roots go out to every side, and out of them a tree older than the wood stands up over the field, flowers, sheds
        // its light on everyone beneath, and comes down as leaves.
        static float DruidTreant(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 3.9f, Rise = 0.3f, Crown = 0.66f, Falls = 2.55f;
            int seed = c.Seed;
            float old = U(t, Falls, Falls + 0.6f), sway = 2.2f * Sin(t * 130) * U(t, 0.9f, 1.3f);
            Darken(o, FxRamp.Moss, t, 0, 0.16f, 0.7f, 0.5f, 124, 0.6f);
            Put(o, FxShape.Wash, FxRamp.Moss, Steps(30 + 120 * Out(U(t, 0.05f, 0.5f)), 16), 2, 0, -2, 0.55f * (1 - U(t, 3.1f, End)), 0, true);
            // The roots along the floor.
            for (int i = 0; i < 8; i++)
            {
                float at = i * 45 + 20, bend = (i & 1) == 0 ? 24 : -24, run = U(t, 0.05f + 0.012f * i, 0.42f), far = 78 + 14 * Rnd(seed, i, 84);
                DruidBend(o, FxRamp.Leaf, SkillFxArt.SprigRoot, Cos(at) * 10, Sin(at) * 6 - 2, Cos(at + bend) * far * 0.55f, Sin(at + bend) * far * 0.36f - 2, Cos(at) * far, Sin(at) * far * 0.62f - 2, 3,
                    run * run * (3 - 2 * run) * (1 - U(t, 2.9f, 3.5f)), seed + i, 0, 1, true);
            }
            DruidRing(o, t, 0.34f, 0.4f, Falls, Falls + 0.7f, 92, 20, seed, 90, 0.62f, 0, -2, 10, true, 5);
            // The trunk: roots twisted together, drawn behind whoever stands before it.
            for (int i = 0; i < 7; i++)
            {
                float side = i - 3, start = Rise + 0.02f * Math.Abs(side), grown = Out(U(t, start, start + 0.3f)) * (1 - Out(old));
                DruidBend(o, FxRamp.Leaf, SkillFxArt.SprigRoot, side * 6.5f, 2 - 1.6f * (3 - Math.Abs(side)), side * 2.4f, 12, side * 2.6f + sway * 0.4f, 44, 2, grown, seed + i, 0, 1, true);
            }
            // The boughs.
            for (int i = 0; i < 5; i++)
            {
                float side = (i - 2) / 2f, start = 0.56f + 0.025f * i, grown = Out(U(t, start, start + 0.2f)) * (1 - Out(old));
                DruidBend(o, FxRamp.Leaf, SkillFxArt.SprigRoot, side * 4, 30, side * 16, 44, side * 44 + sway, 64 - 20 * Math.Abs(side), 1, grown, seed + i, 0, 1, true);
            }
            DruidCrown(o, t, Crown, Falls, sway, seed);
            // Breath held, light opened: the first ring as the crown comes out.
            FxLayers.Shock(o, FxRamp.Leaf, t, Crown + 0.04f, 104, 0, -2, 0.42f, true);
            if (In(t, Crown, 1.05f)) FxLayers.Light(o, FxRamp.Heal, 76, 0.75f * (1 - U(t, Crown + 0.05f, 1.05f)), 0, 54);
            // What it gives: three slow rings of mending, light coming down through the leaves, crosses rising.
            Waves(o, FxRamp.Heal, t, 1.1f, 3, 0.46f, 90, 0.6f, -2, true);
            DruidMend(o, t, 1.05f, 2.7f, 18, 76, seed, -2);
            Float(o, FxShape.Dot, FxRamp.Gold, 2, 0, 12, t, 0.95f, 2.7f, 54, 26, seed, 0, 24);
            DruidFall(o, t, 1, 2.7f, 10, 60, 52, 0, seed + 1);
            // The body changes inside the leaves at the foot of it.
            DruidHusk(o, t, 0, 0.26f, 0.8f, 11, 14, 18, seed, c.AwayX, c.AwayY + 9, 46);
            FxLayers.Rubble(o, FxRamp.Dust, 12, t, Rise, 54, seed);
            Puffs(o, FxRamp.Dust, 7, t, Rise, 0.95f, 16, 52, seed, 13, 0.6f);
            // The last of it: the crown lets go all at once.
            FxLayers.Shock(o, FxRamp.Heal, t, Falls, 112, 0, 0, 0.44f, true);
            DruidFly(o, FxRamp.Leaf, 11, 18, t, Falls, 0.72f, 14, 108, seed + 5, 10, 0, 0, 54);
            if (In(t, Falls, Falls + 0.24f)) FxLayers.Light(o, FxRamp.Leaf, 80, 0.7f * (1 - U(t, Falls, Falls + 0.24f)), 0, 54);
            DruidFall(o, t, Falls + 0.06f, End, 34, 92, 72, 0, seed + 2, 0, 0, 9);
            return End;
        }

        // The crown: eight heads of leaves, each dark beneath and bright above, blossom between them. They open from the
        // middle outward and at the end burst apart.
        static void DruidCrown(List<FxStamp> o, float t, float from, float falls, float sway, int seed)
        {
            const int Heads = 9;
            for (int layer = 0; layer < 3; layer++)
            {
                for (int i = 0; i < Heads; i++)
                {
                    DruidHead(i, out float x, out float y);
                    float start = from + 0.022f * i, grown = U(t, start, start + 0.16f), gone = U(t, falls + 0.01f * i, falls + 0.26f + 0.01f * i);
                    if (grown <= 0 || gone >= 1) continue;
                    // A little too large, then right.
                    float size = grown < 0.7f ? 1.14f * Out(grown / 0.7f) : 1.14f - 0.14f * (grown - 0.7f) / 0.3f;
                    size *= 1 - 0.75f * gone;
                    float drift = sway * (0.6f + y / 100), lift = 1.4f * Sin(t * 150 + i * 60);
                    x = x * (1 + 0.5f * gone) + drift;
                    y = y + lift + 12 * gone;
                    if (layer == 0) Put(o, FxShape.Lump, FxRamp.Moss, SkillFxArt.Even(32 * size), 12 + (i & 3), x + 2, y - 5);
                    else if (layer == 1) Put(o, FxShape.Lump, FxRamp.Leaf, SkillFxArt.Even(27 * size), 8 + (i + 1 & 3), x, y);
                    else Put(o, FxShape.Lump, FxRamp.Leaf, SkillFxArt.Even(14 * size), 4 + (i + 2 & 3), x - 5, y + 5);
                }
            }
            for (int i = 0; i < 7; i++)
            {
                DruidHead(i, out float x, out float y);
                Flower(o, (i & 1) == 0 ? FxRamp.Gold : FxRamp.Heal, t, 0.98f + 0.07f * i, falls - 0.98f - 0.07f * i, 12, x + 6 + sway, y - 3, i * 40);
            }
        }

        static void DruidHead(int i, out float x, out float y)
        {
            switch (i)
            {
                case 0: x = 0; y = 58; break;
                case 1: x = -24; y = 54; break;
                case 2: x = 25; y = 54; break;
                case 3: x = -14; y = 73; break;
                case 4: x = 15; y = 74; break;
                case 5: x = -46; y = 45; break;
                case 6: x = 47; y = 44; break;
                case 7: x = -38; y = 64; break;
                default: x = 39; y = 64; break;
            }
        }

        // The leaves close on a curled body and lie down as scales; two wings of bone and leaf open over half the field,
        // the roar runs through them and turns them to fire from the root to the edge, and they are beaten apart.
        static float DruidDragon(in FxContext c, float t, List<FxStamp> o)
        {
            const float End = 3.5f, Open = 0.44f, Roar = 0.86f, Falls = 2.2f;
            float ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            Darken(o, FxRamp.Moss, t, 0, 0.14f, 0.84f, 0.4f, 120, 0.62f, ax, ay);
            Put(o, FxShape.Wash, t < Roar ? FxRamp.Moss : FxRamp.Fire, Steps(30 + 80 * Out(U(t, 0.05f, 0.5f)), 16), 1, ax, ay - 2, 0.5f * (1 - U(t, 1.7f, 2.6f)), 0, true);
            DruidRing(o, t, 0.02f, 0.36f, Roar, 1.5f, 44, 14, seed, 90, 0.62f, ax, ay - 2, 9, true, 50);
            // Leaves drawn in from all round to the body, faster and faster.
            for (int i = 0; i < 26; i++)
            {
                float start = 0.012f * i, u = U(t, start, start + 0.2f);
                if (t < start || u >= 1) continue;
                float at = i * 137.5f + 190 * u * u, r = 78 * (1 - u * u) + 8;
                Sprig(o, (i & 1) == 0 ? FxRamp.Leaf : FxRamp.Moss, 12, SkillFxArt.SprigLeaf + (i & 1), ax + Cos(at) * r, ay + 8 + Sin(at) * r * 0.62f, Math.Min(1, 0.3f + 3 * u), at + 200);
            }
            DruidHusk(o, t, 0, Open, Open + 0.46f, 12, 13, 20, seed, ax, ay + 8, 60);
            // The scales on the husk catch light row by row before it opens.
            if (In(t, 0.16f, Open))
            {
                float row = U(t, 0.16f, Open);
                for (int i = -2; i <= 2; i++) Sprig(o, FxRamp.Gold, 9, SkillFxArt.SprigLeaf + (i & 1), ax + i * 4.5f, ay - 3 + 24 * row - Math.Abs(i) * 1.5f, 1, 90 - i * 14);
            }
            FxLayers.Shock(o, FxRamp.Leaf, t, Open, 84, ax, ay, 0.36f, true);
            if (In(t, Open, Open + 0.24f)) FxLayers.Light(o, FxRamp.Leaf, 70, 0.7f * (1 - U(t, Open, Open + 0.24f)), ax, ay + 14);
            if (t < Falls + 0.5f)
                for (int side = -1; side <= 1; side += 2) DruidWing(o, t, side, Open, Roar, Falls, seed, ax, ay);
            // The roar: fire in three rings, claws tearing the ground on both sides, embers off the wings.
            for (int i = 0; i < 3; i++) Ring(o, i == 1 ? FxRamp.Gold : FxRamp.Fire, t, Roar + 0.1f * i, 62 + 24 * i, 4 - i, 0.18f, 0.4f, ax, ay, true);
            if (In(t, Roar, Roar + 0.36f)) FxLayers.Light(o, FxRamp.Fire, 92, 0.8f * (1 - U(t, Roar + 0.06f, Roar + 0.36f)), ax, ay + 14);
            for (int side = -1; side <= 1; side += 2)
            {
                DruidClaws(o, FxRamp.Fire, t, Roar + 0.04f, 0.6f, ax + side * 58, ay - 22, side > 0 ? -34 : 214, 78, 13, true, true);
            }
            FxLayers.Splits(o, FxRamp.Fire, 7, t, Roar, 1.7f, 64, seed, ax, ay - 2);
            FxLayers.Embers(o, FxRamp.Fire, 14, t, Roar, 90, seed, ax, ay + 10, 360, 0, 0.8f);
            FxLayers.Rubble(o, FxRamp.Dust, 8, t, Roar, 60, seed, ax, ay);
            // Stillness: the wings held, heat going up from them.
            Float(o, FxShape.Dot, FxRamp.Fire, 2, 0, 14, t, 1.2f, 2.5f, 66, 44, seed, ax, ay + 10);
            // One beat of the wings, and they are leaves again, half of them burning.
            FxLayers.Shock(o, FxRamp.Gold, t, Falls, 110, ax, ay, 0.44f, true);
            if (In(t, Falls, Falls + 0.26f)) FxLayers.Light(o, FxRamp.Fire, 84, 0.7f * (1 - U(t, Falls, Falls + 0.26f)), ax, ay + 14);
            DruidFly(o, FxRamp.Fire, 10, 16, t, Falls, 0.8f, 20, 112, seed + 6, 20, 0, ax, ay + 18);
            Puffs(o, FxRamp.Smoke, 6, t, Falls, 3, 30, 80, seed, 11, 0.4f, ax, ay, 18);
            DruidFall(o, t, Falls + 0.08f, End, 30, 92, 62, -4, seed + 3, ax, ay, 9);
            return End;
        }

        // One wing: an arm, three fingers of root, and three rows of leaves laid like scales between each two. It unfolds,
        // breathes, is thrown wide in the roar and beaten down at the end.
        static void DruidWing(List<FxStamp> o, float t, int side, float open, float roar, float falls, int seed, float ax, float ay)
        {
            if (t < open) return;
            float w = U(t, open, open + 0.15f), gone = U(t, falls + 0.04f, falls + 0.5f);
            w = w < 0.75f ? 1.12f * Out(w / 0.75f) : 1.12f - 0.12f * (w - 0.75f) / 0.25f;
            // Up in the roar, slow breathing after it, hard down at the last.
            float beat = 9 * U(t, 0.76f, roar) * (1 - U(t, roar + 0.3f, roar + 0.6f)) + 3 * Sin((t - roar) * 200) * U(t, 1.2f, 1.5f) - 34 * Out(U(t, falls - 0.06f, falls + 0.1f));
            float wide = w * (1 + 0.08f * U(t, roar - 0.04f, roar) - 0.08f * U(t, roar + 0.2f, roar + 0.5f));
            float sx = side * 4, sy = 13, wx = side * (7 + 21 * wide), wy = 15 + 27 * w + beat * 0.5f;
            Span<float> tx = stackalloc float[4], ty = stackalloc float[4];
            tx[0] = side * (10 + 80 * wide); ty[0] = 14 + 48 * w + beat;
            tx[1] = side * (10 + 84 * wide); ty[1] = 8 + 12 * w + beat * 0.8f;
            tx[2] = side * (8 + 56 * wide); ty[2] = 4 - 16 * w + beat * 0.5f;
            tx[3] = side * (5 + 12 * wide); ty[3] = 3 - 7 * w + beat * 0.2f;
            int k = 0;
            for (int row = 2; row >= 0; row--)
            {
                for (int gap = 0; gap < 3; gap++)
                {
                    int many = row == 0 ? 2 : 3;
                    for (int i = 0; i < many; i++, k++)
                    {
                        float f = (i + 0.5f) / many, along = 0.4f + 0.26f * row;
                        // The edge hangs in from finger to finger.
                        if (row == 2) along -= 0.1f * (1 - Math.Abs(2 * f - 1));
                        float ex = tx[gap] + (tx[gap + 1] - tx[gap]) * f, ey = ty[gap] + (ty[gap + 1] - ty[gap]) * f;
                        float x = wx + (ex - wx) * along, y = wy + (ey - wy) * along, turn = (float)(Math.Atan2(ey - wy, ex - wx) * 180 / Math.PI);
                        float lit = roar + 0.09f * row + 0.03f * gap;
                        var ramp = t < lit ? ((k & 1) == 0 ? FxRamp.Leaf : FxRamp.Moss) : t < lit + 0.12f ? FxRamp.Gold : row == 2 ? FxRamp.Fire : row == 1 && gap < 2 ? FxRamp.Gold : FxRamp.Leaf;
                        float away = U(gone, 0.4f * Rnd(seed, k, 85), 1);
                        if (away >= 1) continue;
                        int size = SkillFxArt.Even((row == 2 ? 24 : 20) * Math.Min(1, 0.3f + 0.7f * w) * (1 - 0.5f * away));
                        Sprig(o, ramp, size, SkillFxArt.SprigLeaf + (k & 1), ax + x + side * 26 * away, ay + y + 14 * away, 1 - away * away, turn + 120 * away * side, true);
                    }
                }
            }
            float bones = 1 - Out(gone);
            DruidBend(o, FxRamp.Leaf, SkillFxArt.SprigRoot, sx + ax, sy + ay, sx + ax + side * 6, wy + ay - 4, wx + ax, wy + ay, 2, bones, seed, 0, 1, true);
            for (int i = 0; i < 3; i++) DruidBend(o, FxRamp.Leaf, SkillFxArt.SprigRoot, wx + ax, wy + ay, (wx + tx[i]) / 2 + ax + side * 4, (wy + ty[i]) / 2 + ay + 5, tx[i] + ax, ty[i] + ay, 2, bones, seed + i, 0, 1, true);
            Put(o, FxShape.Glint, t < roar ? FxRamp.Heal : FxRamp.Gold, 7, 0, wx + ax, wy + ay + 2, bones * U(t, open + 0.1f, open + 0.2f));
        }
    }
}
