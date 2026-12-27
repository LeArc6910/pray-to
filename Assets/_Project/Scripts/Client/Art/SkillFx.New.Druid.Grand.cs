using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the druid's effects (Docs/PlayerMotion.md 4): laid before the leaves themselves, so what is fine
    // is seen over what is wide. Everything wide here has grown: rings are briar or a crown of leaves, light comes with a
    // flower, a beast is made of the wood. It comes slowly, does its work fast, and withers; it is never blown by a wind
    // (the ranger's) nor a smooth wave (the fire mage's).
    static partial class SkillFx
    {
        // ---- the class's great pieces ----

        const uint WildDim = 0xC2CCB4u;

        // A great shape with its middle at x, y. Tint darkens what stands behind people.
        static void Wild(List<FxStamp> o, FxRamp ramp, int kind, float size, float x, float y, int variant, int stage = 3, int worn = 0, bool other = false, float alpha = 1, bool ground = true, uint tint = 0, float angle = 0)
        {
            if (alpha <= 0.02f || size < 8) return;
            Put(o, FxShape.OfDruid, ramp, SkillFxArt.Wide(size), SkillFxArt.WildFrame(kind, variant, stage, worn, other), x, y, Math.Min(1, alpha), angle, ground);
            if (tint == 0) return;
            var last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // A painted figure with the end of it at foot. Up: how much of it is out of the floor. Side turns it the other way round.
        static void Wood(List<FxStamp> o, FxRamp ramp, int kind, float size, float x, float foot, int pose, bool turned = false, float up = 1, int worn = 0, float alpha = 1, uint tint = 0)
        {
            if (alpha <= 0.02f || up <= 0.04f) return;
            int wide = SkillFxArt.Wide(size);
            Put(o, FxShape.OfDruid, ramp, wide, up < 1 ? SkillFxArt.WoodRising(kind, pose, turned, up) : SkillFxArt.WoodFrame(kind, pose, turned, worn), x, foot + SkillFxArt.WoodTall(kind, wide, up) / 2f, Math.Min(1, alpha), 0, true);
            if (tint == 0) return;
            var last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // How worn at u (0 to 1) once it has begun to go: 0, then 1 to 3.
        static int Worn(float u) => u <= 0 ? 0 : 1 + (int)(Math.Min(0.99f, u) * 3);

        // Briar running out to its reach, held a moment, eaten away.
        static void WildBriar(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x, float y, int seed, float start = 0.3f, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Wild(o, ramp, SkillFxArt.WildBriar, 2.3f * R * (start + (1 - start) * Out(U(u, 0, 0.5f))), x, y, seed, 3, Worn(U(u, 0.6f, 1)), false, alpha * (1 - 0.6f * U(u, 0.75f, 1)), ground);
        }

        // A crown of leaves thrown outward: the druid's wave.
        static void WildFronds(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x, float y, int seed, float start = 0.25f, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Wild(o, ramp, SkillFxArt.WildFronds, 2 * R * (start + (1 - start) * Out(u)), x, y, seed, 3, Worn(U(u, 0.4f, 1)), false, alpha * (1 - 0.75f * U(u, 0.6f, 1)), ground);
        }

        // Roots with a body breaking out from a point, sprouting at their ends, and rotting back.
        static void WildRoots(List<FxStamp> o, FxRamp ramp, float t, float from, float grow, float until, float R, float x, float y, int seed, float alpha = 1)
        {
            if (!In(t, from, until)) return;
            float gone = U(t, until - 0.45f, until);
            Wild(o, ramp, SkillFxArt.WildRoots, 2 * R, x, y, seed, (int)(3.99f * Out(U(t, from, from + grow))), Worn(gone), false, alpha * (1 - 0.7f * gone), true, WildDim);
        }

        // A flower opening on the floor, petal round by petal round, and closing no more: it is eaten away. Gold: in its own pale gold.
        static void WildFlower(List<FxStamp> o, FxRamp ramp, float t, float from, float open, float until, float width, float x, float y, bool gold = true, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, until)) return;
            float gone = U(t, until - 0.4f, until), u = U(t, from, from + open);
            Wild(o, ramp, SkillFxArt.WildBloom, width, x, y, gold ? 1 : 0, (int)(3.99f * Out(u)), Worn(gone), false, alpha * (1 - 0.7f * gone), ground);
        }

        // Undergrowth standing up out of the floor round a place, flat by the way it is seen; it sinks and withers at the end.
        // Half: 1 only what stands behind, -1 only what stands before, so a great shape can be set between.
        static void WildHedge(List<FxStamp> o, FxRamp ramp, float t, float from, float until, int count, float rx, float ry, float width, float x, float y, int seed, float turn = 0, float alpha = 1, int half = 0)
        {
            if (!In(t, from, until)) return;
            for (int i = 0; i < count; i++)
            {
                float a = turn + i * 360f / count + 14 * Rnd(seed, i, 401), at = from + 0.16f * Rnd(seed, i, 402), up = Out(U(t, at, at + 0.22f)), gone = U(t, until - 0.45f, until);
                if (up <= 0) continue;
                float sy = Sin(a);
                if (half != 0 && sy > 0 != half > 0) continue;
                float wide = width * (0.8f + 0.4f * Rnd(seed, i, 403)) * (0.5f + 0.5f * up);
                Wild(o, ramp, SkillFxArt.WildThicket, wide, x + Cos(a) * rx + 1.5f * (float)Math.Sin(t * 5 + i), y + sy * ry + wide * 0.12f * up - 6 * gone, seed + i, 3, Worn(gone), (i & 1) == 0, alpha * up * (1 - 0.6f * gone), true, sy < 0 ? 0xD8E0CCu : WildDim);
            }
        }

        // Claws as long as a room dragged across: a flash, the wound of it, splinters. Way is where they go, in degrees.
        static void WildRend(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float size, float x, float y, float way, int seed, bool ground = false, float alpha = 1)
        {
            float age = t - from;
            if (!In(age, 0, life)) return;
            float u = age / life;
            int worn = age < 0.09f ? 0 : u < 0.45f ? 1 : u < 0.75f ? 2 : 3;
            Wild(o, ramp, SkillFxArt.WildRend, size * (age < 0.03f ? 0.7f : 1), x, y, seed, 3, worn, false, alpha * (1 - 0.5f * U(u, 0.6f, 1)), ground, 0, way);
        }

        // ---- a skill's great layer ----

        static void DruidGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "ancient_treant": DruidOakGrand(c, t, o); break;
                case "dragon_awakening": DruidDragonGrand(c, t, o); break;
                case "thorn_vine": DruidVineCastGrand(c, t, o); break;
                case "wolf_form": DruidWolfGrand(c, t, o); break;
                case "bear_form": DruidBearGrand(c, t, o); break;
                case "regrowth_rain": DruidRainGrand(c, t, o); break;
                case "claw": DruidRakeGrand(c, t, o); break;
                case "maul": DruidMaulGrand(c, t, o); break;
                case "entangling_roots": DruidRootsCastGrand(c, t, o); break;
                case "pack_howl": DruidHowlGrand(c, t, o); break;
                case "pack_hunt": DruidHuntGrand(c, t, o); break;
                case "thick_hide": DruidHideGrand(c, t, o); break;
                case "nature_wrath": DruidWrathCastGrand(c, t, o); break;
            }
        }

        static void DruidGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "thorn_vine": DruidVineHitGrand(c, t, o); break;
                case "entangling_roots": DruidRootsHitGrand(c, t, o); break;
                case "nature_wrath": DruidWrathHitGrand(c, t, o); break;
            }
        }

        // ---- one to eight: one great piece of growth ----

        static void DruidVineCastGrand(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            Aura(o, FxRamp.Leaf, 96, dx * 12, dy * 9, 0.7f * U(t, 0, 0.08f) * (1 - U(t, 0.3f, 0.6f)), true, true);
            WildFronds(o, FxRamp.Leaf, t, 0.03f, 0.42f, 34, dx * 9, dy * 7 - 2, c.Seed);
        }

        // Briar thrown up round the spot, then a crown of leaves as it tightens.
        static void DruidVineHitGrand(in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(26, c.Radius);
            Aura(o, FxRamp.Leaf, R * 4, 0, 0, 0.95f * U(t, 0, 0.05f) * (1 - U(t, 0.3f, 0.6f)), true, true);
            WildRoots(o, FxRamp.Leaf, t, 0, 0.12f, 0.6f, R * 1.35f, 0, -2, c.Seed);
            WildBriar(o, FxRamp.Heal, t, 0, 0.6f, R * 1.45f, 0, 0, c.Seed);
            WildFronds(o, FxRamp.Heal, t, 0.14f, 0.44f, R * 2.1f, 0, 0, c.Seed + 1);
        }

        // The wolf itself leaps out of the leaves, larger than the body it becomes, and is leaves again.
        static void DruidWolfGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Out1 = 0.12f;
            float ax = c.AwayX, ay = c.AwayY, side = Math.Cos(c.Dir) < -0.01 ? -1 : 1, u = U(t, Out1, 0.72f);
            Aura(o, FxRamp.Leaf, 160, ax, ay + 4, 0.85f * U(t, 0, 0.1f) * (1 - U(t, 0.3f, 0.7f)), true, true);
            WildFronds(o, FxRamp.Leaf, t, Out1, 0.45f, 62, ax, ay - 2, c.Seed);
            if (In(t, Out1 - 0.04f, 0.74f))
                Wood(o, FxRamp.Leaf, SkillFxArt.WoodBite, 128, ax + side * (-26 + 34 * Out(u)), ay - 50 + 5 * Out(u), t < 0.17f ? SkillFxArt.BiteOpen : t < 0.3f ? SkillFxArt.BiteWide : t < 0.44f ? SkillFxArt.BiteShut : SkillFxArt.BiteGrowl, side > 0, 1,
                    Worn(U(t, 0.46f, 0.74f)), U(t, Out1 - 0.04f, Out1 + 0.02f) * (1 - 0.5f * U(t, 0.56f, 0.74f)));
            WildRend(o, FxRamp.Heal, t, 0.16f, 0.4f, 72, ax + side * 34, ay - 16, side > 0 ? -36 : 216, c.Seed);
        }

        // The bear rears up behind, higher than the view of it, and the ground answers when it comes down.
        static void DruidBearGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Down = 0.4f;
            float ax = c.AwayX, ay = c.AwayY, up = Out(U(t, 0.1f, 0.3f)), fall = U(t, Down - 0.07f, Down);
            Aura(o, FxRamp.Leaf, 176, ax, ay + 6, 0.8f * U(t, 0, 0.12f) * (1 - U(t, 0.5f, 0.9f)), true, true);
            // The leaves go out behind it: its face stays clear.
            WildFronds(o, FxRamp.Leaf, t, Down, 0.5f, 104, ax, ay - 8, c.Seed);
            if (In(t, 0.1f, 0.92f))
                Wood(o, FxRamp.Leaf, SkillFxArt.WoodBear, 144, ax, ay - 58 - 12 * fall + 4 * U(t, Down + 0.06f, Down + 0.2f),
                    SkillFxArt.BearPose(t < 0.26f ? SkillFxArt.BearHigh : t < Down - 0.05f ? SkillFxArt.BearHigher : t < Down ? SkillFxArt.BearFalling : t < 0.7f ? SkillFxArt.BearDown : SkillFxArt.BearHigh, t < 0.2f ? 0 : t < 0.72f ? 2 : 1), false, up,
                    Worn(U(t, 0.66f, 0.92f)), 1 - 0.5f * U(t, 0.76f, 0.92f), t < Down ? 0xE4E8DCu : 0);
            WildRoots(o, FxRamp.Moss, t, Down, 0.1f, 0.98f, 58, ax, ay - 4, c.Seed);
            Roller(o, FxRamp.Dust, 7, t, Down, 0.55f, 20, 62, 40, c.Seed, ax, ay - 4, 0.7f);
            Quake(o, t, Down, 0.14f);
        }

        // Light let down through a bough; flowers come up where it rains.
        static void DruidRainGrand(in FxContext c, float t, List<FxStamp> o)
        {
            float ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            Aura(o, FxRamp.Heal, 192, ax, ay, 0.7f * U(t, 0.05f, 0.35f) * (1 - U(t, 1, 1.4f)), true, true);
            WildFronds(o, FxRamp.Leaf, t, 0.24f, 0.55f, 72, ax, ay - 2, seed);
            for (int i = 0; i < 5; i++)
            {
                float a = 90 + 72 * i + 10;
                WildFlower(o, FxRamp.Heal, t, 0.34f + 0.07f * i, 0.22f, 1.34f, 30 + 6 * (i % 3), ax + Cos(a) * 46, ay + Sin(a) * 28 - 4, i % 3 != 2);
            }
            for (int i = 0; i < 3; i++) Column(o, i == 1 ? FxRamp.Gold : FxRamp.Heal, t, 0.24f + 0.12f * i, 1f + 0.12f * i, ax + (i - 1) * 34, ay - 8, 28, 92, 0.42f, true);
            WildFronds(o, FxRamp.Heal, t, 0.78f, 0.5f, 84, ax, ay - 2, seed + 1);
            Drift(o, FxRamp.Heal, SkillFxArt.Falling, t, 0.2f, 1.2f, 128, -40, ax, ay + 24, 0.8f, 0.6f);
        }

        // ---- eleven to nineteen: the floor, two beats ----

        // Three wounds torn across everything before it, each longer than the last.
        static void DruidRakeGrand(in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(24, c.Radius), face = c.Dir * Deg, dx = Cos(face), dy = Sin(face), x = dx * R * 0.9f, y = dy * R * 0.9f + 4;
            int seed = c.Seed;
            Night(o, FxRamp.Moss, t, 0, 0.05f, 0.5f, 0.3f, 0.4f);
            Aura(o, FxRamp.Leaf, 256, x, y, 0.9f * U(t, 0, 0.06f) * (1 - U(t, 0.45f, 0.85f)), true, true);
            WildRend(o, FxRamp.Leaf, t, 0.01f, 0.42f, 144, x, y, face + 48, seed, true);
            WildRend(o, FxRamp.Leaf, t, 0.12f, 0.44f, 160, x, y, face - 48, seed + 1, true);
            // Both paws at once: the great one, straight out.
            WildRend(o, FxRamp.Heal, t, 0.25f, 0.62f, 208, dx * 48, dy * 48 + 4, face, seed + 2, true);
            Spray(o, FxRamp.Leaf, SkillFxArt.Outward, t, 0.03f, 0.34f, 176, x, y, seed);
            Spray(o, FxRamp.Heal, SkillFxArt.Outward, t, 0.27f, 0.5f, 256, x, y, seed + 1);
            WildHedge(o, FxRamp.Leaf, t, 0.24f, 0.86f, 5, 58, 44, 56, x + dx * 20, y - 6 + dy * 20, seed, face);
            Roller(o, FxRamp.Dust, 8, t, 0.27f, 0.55f, 26, 92, 48, seed, x, y - 6, 0.6f);
            Flare(o, FxRamp.Heal, t, 0.25f, 0.18f, 112, dx * 40, dy * 40 + 4, seed, 0.7f);
            Quake(o, t, 0.26f, 0.2f);
        }

        // A paw as big as a house comes down on the spot; then what lay under the ground comes up all round.
        static void DruidMaulGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Down = 0.07f, Up = 0.24f;
            int seed = c.Seed;
            float gone = U(t, 0.34f, 0.8f);
            Night(o, FxRamp.Moss, t, 0, 0.05f, 0.62f, 0.36f, 0.42f);
            Tide(o, FxRamp.Leaf, t, Down, 0.3f, 0.2f);
            Aura(o, FxRamp.Leaf, 256, 0, 0, 0.9f * U(t, 0.02f, Down) * (1 - U(t, 0.6f, 1.05f)), true, true);
            WildRoots(o, FxRamp.Leaf, t, Down, 0.14f, 1.06f, 108, 0, -4, seed);
            WildHedge(o, FxRamp.Moss, t, Up, 1.06f, 8, 96, 54, 68, 0, -6, seed, 20);
            WildFronds(o, FxRamp.Leaf, t, Down, 0.5f, 96, 0, -3, seed);
            Spray(o, FxRamp.Leaf, SkillFxArt.Outward, t, Up, 0.6f, 256, 0, 0, seed);
            Roller(o, FxRamp.Dust, 9, t, Down, 0.7f, 28, 104, 56, seed, 0, -5, 0.75f);
            if (t < 0.82f)
            {
                float drop = U(t, 0, Down);
                Wood(o, In(t, Down, Down + 0.04f) ? FxRamp.Heal : FxRamp.Leaf, SkillFxArt.WoodPaw, 128, 0, -34 + 90 * (1 - drop * drop) + (In(t, Down + 0.04f, Down + 0.12f) ? 3 : 0) + 14 * Out(gone), 0, false, 1, Worn(U(t, 0.46f, 0.82f)), Math.Min(1, 0.3f + t * 14) * (1 - 0.6f * U(gone, 0.6f, 1)));
            }
            WildRend(o, FxRamp.Heal, t, Down, 0.5f, 112, -52, 8, -70, seed, true);
            WildRend(o, FxRamp.Heal, t, Down + 0.02f, 0.5f, 112, 52, 8, -110, seed + 1, true);
            Quake(o, t, Down, 0.25f, 0.12f);
            Quake(o, t, Up, 0.15f);
        }

        static void DruidRootsCastGrand(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            Aura(o, FxRamp.Leaf, 176, dx * 9, dy * 7 - 2, 0.7f * U(t, 0, 0.1f) * (1 - U(t, 0.6f, 1)), true, true);
            WildRoots(o, FxRamp.Leaf, t, 0.02f, 0.26f, 1, 64, dx * 9, dy * 7 - 4, c.Seed);
        }

        // The floor breaks open in roots; two hoops of briar are pulled shut on the middle, and it blooms on what it holds.
        static void DruidRootsHitGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Shut = 0.32f, End = 1.5f;
            float R = Math.Max(40, c.Radius);
            int seed = c.Seed;
            Night(o, FxRamp.Moss, t, 0, 0.08f, 0.95f, 0.45f, 0.42f);
            Tide(o, FxRamp.Leaf, t, Shut, 0.3f, 0.2f);
            Aura(o, FxRamp.Leaf, 256, 0, 0, 0.9f * U(t, 0, 0.1f) * (1 - U(t, 1, 1.5f)), true, true);
            WildRoots(o, FxRamp.Leaf, t, 0, 0.18f, End, R * 1.75f, 0, -4, seed);
            WildHedge(o, FxRamp.Moss, t, 0.04f, End, 8, R * 1.7f, R, 64, 0, -6, seed, 10);
            for (int k = 0; k < 2; k++)
            {
                float from = 0.06f + 0.1f * k, u = U(t, from, Shut + 0.02f * k), gone = U(t, 1.05f, End);
                if (t < from || t >= End) continue;
                Wild(o, FxRamp.Leaf, SkillFxArt.WildBriar, 2.3f * R * (1.9f - 0.45f * k - (1.05f - 0.2f * k) * u * u), 0, -2 + 5 * k * u, seed + k, 3, Worn(gone), k > 0, U(t, from, from + 0.06f) * (1 - 0.6f * gone), k == 0);
            }
            WildBriar(o, FxRamp.Heal, t, Shut, 0.7f, R * 2, 0, -2, seed + 2, 0.4f);
            for (int i = 0; i < 5; i++) WildFlower(o, FxRamp.Heal, t, Shut + 0.12f + 0.06f * i, 0.18f, End, 30 + 5 * (i % 3), Cos(i * 72 + 30) * R * 1.12f, Sin(i * 72 + 30) * R * 0.72f - 4, i % 3 != 2);
            Roller(o, FxRamp.Dust, 8, t, 0.02f, 0.6f, R * 0.6f, R * 1.8f, 52, seed, 0, -4, 0.65f);
            Quake(o, t, 0.02f, 0.14f);
            Quake(o, t, Shut, 0.22f);
        }

        // ---- twenty-three to thirty-seven: a shape larger than a person, three beats, what is left in the air ----

        // The moon comes up, and against it the wolf of the wood, head back. It calls three times; each time the wood stirs further out,
        // and at the third two more answer from either side.
        static void DruidHowlGrand(in FxContext c, float t, List<FxStamp> o)
        {
            float up = Out(U(t, 0, 0.2f)), gone = U(t, 1.02f, 1.5f), left = 1 - gone, side = Math.Cos(c.Dir) < -0.01 ? -1 : 1;
            int seed = c.Seed;
            Night(o, FxRamp.Moss, t, 0, 0.1f, 1.05f, 0.45f, 0.6f);
            Tide(o, FxRamp.Heal, t, 0.44f, 0.3f, 0.28f);
            Blaze(o, FxRamp.Heal, t, 0.44f, 0.2f, 2);
            Aura(o, FxRamp.Leaf, 224, 0, -14, 0.8f * up * left, true, true);
            WildHedge(o, FxRamp.Moss, t, 0.02f, 1.5f, 8, 124, 70, 78, 0, -8, seed, 22, 1, 1);
            for (int i = 0; i < 3; i++)
            {
                float at = i == 0 ? 0.06f : i == 1 ? 0.25f : 0.44f;
                WildFronds(o, i == 1 ? FxRamp.Heal : FxRamp.Leaf, t, at, 0.6f, 74 + 36 * i, 0, -4, seed + i, 0.4f);
                Quake(o, t, at, 0.08f + 0.07f * i);
            }
            if (t < 1.5f)
            {
                // A moon behind, brighter for each call.
                float call = 1 - U(t < 0.25f ? t - 0.06f : t < 0.44f ? t - 0.25f : t - 0.44f, 0.05f, 0.3f), my = 8 + 22 * up;
                Aura(o, FxRamp.Heal, 176, side * 14, my, (0.5f + 0.4f * call) * up * left, true);
                if (call > 0.1f) Put(o, FxShape.Rays, FxRamp.Holy, 192, (int)(t * 10) & 3, side * 14, my, 0.4f * call * up * left, 0, true);
                Wild(o, FxRamp.Leaf, SkillFxArt.WildMoon, 128 * (0.6f + 0.4f * up), side * 14, my, 0, 3, Worn(gone), false, up * (1 - 0.6f * gone), true, call > 0.5f ? 0u : 0xDCE2D8u);
                // Head level between the calls, thrown back at each.
                int loud = t < 0.02f || t > 1.1f ? 0 : call > 0.75f ? 3 : call > 0.4f ? 2 : t > 0.44f && t < 0.95f ? 2 : 1;
                for (int s = -1; s <= 1; s += 2)
                    if (t > 0.42f) Wood(o, FxRamp.Moss, SkillFxArt.WoodHowl, 96, s * 100, -66, t < 0.5f ? 1 : t < 0.98f ? 3 : 0, s < 0, 0.1f + 0.9f * Out(U(t, 0.42f, 0.58f)), Worn(gone), 1 - 0.6f * gone, 0xB4C2B0u);
                Wood(o, FxRamp.Leaf, SkillFxArt.WoodHowl, 128, side * -12, -100, loud, side > 0, 0.1f + 0.9f * up, Worn(gone), 1 - 0.6f * gone, call > 0.6f ? 0u : 0xE4EADCu);
            }
            WildHedge(o, FxRamp.Moss, t, 0.02f, 1.5f, 8, 112, 62, 76, 0, -8, seed, 22, 1, -1);
            Drift(o, FxRamp.Heal, SkillFxArt.Motes, t, 0.1f, 0.7f, 224, 36, 0, 6, 0.85f, 1f);
            Drift(o, FxRamp.Leaf, SkillFxArt.Falling, t, 0.75f, 1.5f, 224, -36, 0, 16, 0.9f, 1f);
        }

        // Two wolves of the wood break out of the undergrowth, cross before the caller and close their jaws the way the hunt goes.
        static void DruidHuntGrand(in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = Cos(face), dy = Sin(face), gone = U(t, 1.08f, 1.5f), left = 1 - gone;
            int seed = c.Seed;
            Night(o, FxRamp.Moss, t, 0, 0.1f, 1.1f, 0.4f, 0.55f);
            Tide(o, FxRamp.Leaf, t, 0.4f, 0.3f, 0.22f);
            Tide(o, FxRamp.Heal, t, 0.68f, 0.45f, 0.32f);
            Blaze(o, FxRamp.Gold, t, 0.68f, 0.2f, 2);
            Aura(o, FxRamp.Leaf, 288, 0, 0, 0.85f * U(t, 0, 0.15f) * left, true, true);
            WildRoots(o, FxRamp.Leaf, t, 0.02f, 0.24f, 1.4f, 104, 0, -4, seed);
            WildHedge(o, FxRamp.Moss, t, 0.02f, 1.45f, 8, 118, 66, 88, 0, -8, seed, 12, 1, 1);
            // What the bite tears up goes out behind the two of them.
            WildFronds(o, FxRamp.Leaf, t, 0.68f, 0.7f, 150, 0, -4, seed + 4);
            WildRend(o, FxRamp.Heal, t, 0.7f, 0.55f, 176, dx * 50, dy * 50 - 34, face + 8, seed + 1, true);
            for (int i = 0; i < 2; i++)
            {
                float burst = 0.38f + 0.1f * i, s = i == 0 ? 1 : -1;
                Spray(o, FxRamp.Leaf, SkillFxArt.Outward, t, burst, 0.4f, 176, s * -70, 0, seed + i);
                Quake(o, t, burst, 0.14f);
                if (t < burst - 0.1f || t >= 1.5f) continue;
                // Out of the hedge, a crouch, then the spring.
                float come = Out(U(t, burst - 0.1f, burst + 0.08f)), spring = U(t, 0.58f, 0.68f), lunge = spring * spring;
                Wood(o, FxRamp.Leaf, SkillFxArt.WoodBite, 160, s * (124 - 26 * come + 6 * U(t, burst + 0.08f, 0.58f) - 26 * lunge) + dx * 7 * lunge, -84 + 8 * come + 5 * lunge + dy * 10 * lunge,
                    t < burst + 0.04f ? SkillFxArt.BiteOpen : t < 0.57f ? SkillFxArt.BiteGrowl : t < 0.68f ? SkillFxArt.BiteWide : t < 0.86f ? SkillFxArt.BiteShut : t < 1 ? SkillFxArt.BiteOpen : SkillFxArt.BiteGrowl, s < 0, 1, Worn(gone), come * (1 - 0.6f * gone),
                    t < burst + 0.06f || In(t, 0.62f, 0.78f) ? 0u : 0xE4EADCu);
            }
            WildHedge(o, FxRamp.Moss, t, 0.02f, 1.45f, 5, 112, 62, 80, 0, -8, seed, 22, 1, -1);
            Quake(o, t, 0.68f, 0.25f, 0.12f);
            Roller(o, FxRamp.Dust, 4, t, 0.4f, 0.7f, 40, 120, 56, seed, 0, -6, 0.55f);
            Spray(o, FxRamp.Leaf, SkillFxArt.Outward, t, 0.7f, 0.5f, 256, 0, 4, seed);
            Drift(o, FxRamp.Leaf, SkillFxArt.Falling, t, 1f, 1.55f, 224, -30, 0, 12, 0.9f, 1f);
        }

        // The bear of the wood stands up behind and folds its arms about the caller; hoops of briar shut like a gate, ring once,
        // and once more outward.
        static void DruidHideGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Shut = 0.31f, Second = 0.54f;
            float ax = c.AwayX, ay = c.AwayY, up = Out(U(t, 0.02f, 0.26f)), gone = U(t, 1.08f, 1.55f), left = 1 - gone, ring = t < Shut ? 0 : 1 - U(t < Second ? t - Shut : t - Second, 0.06f, 0.3f);
            int seed = c.Seed;
            Night(o, FxRamp.Moss, t, 0, 0.1f, 1.1f, 0.45f, 0.55f);
            Tide(o, FxRamp.Leaf, t, Shut, 0.24f, 0.26f);
            Tide(o, FxRamp.Heal, t, Second, 0.5f, 0.3f);
            Blaze(o, FxRamp.Heal, t, Shut, 0.2f, 2);
            Aura(o, FxRamp.Leaf, 320, ax, ay, (0.65f + 0.3f * ring) * U(t, 0, 0.15f) * left, true, true);
            WildRoots(o, FxRamp.Leaf, t, 0.02f, 0.26f, 1.5f, 120, ax, ay - 6, seed);
            WildHedge(o, FxRamp.Moss, t, 0.06f, 1.5f, 10, 122, 70, 88, ax, ay - 8, seed, 12, 1, 1);
            WildFronds(o, FxRamp.Heal, t, Second, 0.7f, 200, ax, ay + 8, seed + 1);
            if (t < 1.55f)
            {
                Aura(o, FxRamp.Heal, 176, ax, ay + 40, (0.4f + 0.4f * ring) * up * left, true);
                int arms = t < 0.22f ? SkillFxArt.BearHigh : t < Shut - 0.05f ? SkillFxArt.BearHigher : t < Shut ? SkillFxArt.BearFalling : t < Second - 0.06f ? SkillFxArt.BearDown : t < Second ? SkillFxArt.BearFalling : t < Second + 0.24f ? SkillFxArt.BearHigher : SkillFxArt.BearHigh;
                Wood(o, FxRamp.Leaf, SkillFxArt.WoodBear, 176, ax, ay - 88 - 5 * U(t, Shut - 0.06f, Shut) * (1 - U(t, Second - 0.06f, Second)), SkillFxArt.BearPose(arms, t < Shut ? 0 : t < Second ? 1 : t < 1 ? 2 : 0, (int)(t * 3.5f) % 2 == 1), false, 0.1f + 0.9f * up,
                    Worn(gone), 1 - 0.6f * gone, ring > 0.5f ? 0u : 0xDCE4D8u);
            }
            WildHedge(o, FxRamp.Moss, t, 0.06f, 1.5f, 8, 114, 64, 80, ax, ay - 8, seed, 22, 1, -1);
            // Two hoops, from wide to tight, drawn round its body below the jaw.
            for (int k = 0; k < 2; k++)
            {
                float from = 0.04f + 0.05f * k, u = U(t, from, Shut);
                if (t < from || t >= 1.5f) continue;
                Wild(o, k == 1 ? FxRamp.Heal : FxRamp.Leaf, SkillFxArt.WildBriar, 288 - (130 - 34 * k) * u * u - 20 * k + 10 * ring, ax, ay - 4 - (32 + 16 * k) * u * u, seed + k, 3, Worn(U(t, 1f, 1.5f)), (k & 1) == 1, U(t, from, from + 0.06f) * (1 - 0.6f * gone), true, ring > 0.4f ? 0u : WildDim);
            }
            WildBriar(o, FxRamp.Gold, t, Shut, 0.5f, 110, ax, ay - 36, seed + 4, 0.5f);
            Roller(o, FxRamp.Dust, 9, t, Shut, 0.7f, 40, 118, 56, seed, ax, ay - 5, 0.55f);
            Quake(o, t, Shut, 0.25f, 0.12f);
            Quake(o, t, Second, 0.16f);
            Drift(o, FxRamp.Heal, SkillFxArt.Motes, t, 0.62f, 1.2f, 224, 36, ax, ay + 6, 0.85f, 1f);
            Drift(o, FxRamp.Leaf, SkillFxArt.Falling, t, 1.05f, 1.65f, 224, -30, ax, ay + 14, 0.85f, 1f);
        }

        // All of the wood lifted with both hands: a young oak stands up behind, a wheel of leaves turns round it wider and wider,
        // and is thrown.
        static void DruidWrathCastGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Lift = 0.42f, Thrown = 1, End = 1.72f;
            float gone = U(t, Thrown + 0.12f, End), left = 1 - gone, up = Out(U(t, 0.1f, 0.5f));
            int seed = c.Seed;
            Night(o, FxRamp.Moss, t, 0, 0.12f, 1.25f, 0.45f, 0.62f);
            Tide(o, FxRamp.Leaf, t, Lift, 0.4f, 0.26f);
            Tide(o, FxRamp.Heal, t, Thrown, 0.5f, 0.42f);
            Blaze(o, FxRamp.Heal, t, Thrown, 0.24f, 2);
            Aura(o, FxRamp.Leaf, 272, 0, 0, 0.9f * U(t, 0, 0.3f) * (1 - U(t, Thrown - 0.1f, Thrown)), true, true);
            WildRoots(o, FxRamp.Leaf, t, 0.03f, 0.34f, 1.65f, 136, 0, -6, seed);
            WildHedge(o, FxRamp.Moss, t, 0.1f, 1.65f, 9, 128, 76, 72, 0, -8, seed, 10);
            WildFronds(o, FxRamp.Leaf, t, 0.06f, 0.5f, 80, 0, -4, seed);
            Quake(o, t, 0.06f, 0.12f);
            if (In(t, 0.1f, End))
                Wood(o, In(t, 0.3f, 0.34f) ? FxRamp.Heal : FxRamp.Leaf, SkillFxArt.WoodOak, 176, 2, -34, SkillFxArt.OakPose(t < 0.32f ? SkillFxArt.OakStump : t < Lift + 0.06f || t > Thrown + 0.4f ? SkillFxArt.OakYoung : SkillFxArt.OakYoungCalls, t < Lift ? 0 : (int)(t * 7) % 3 - 1), false,
                    0.1f + 0.9f * Out(U(t, 0.1f, 0.28f)), Worn(gone), 1 - 0.6f * gone, In(t, Thrown, Thrown + 0.1f) ? 0u : 0xE4EADCu);
            Quake(o, t, Lift, 0.16f);
            // The wheel.
            if (In(t, Lift, Thrown + 0.06f))
            {
                // It lies round the tree, not over its face, and widens as it gathers speed; seeds run in it.
                float go = U(t, Thrown, Thrown + 0.06f), r = 54 + 58 * U(t, Lift, Thrown), turn = 300 * (t - Lift) + 500 * (t - Lift) * (t - Lift);
                Wild(o, (int)(t * 12) % 3 == 0 ? FxRamp.Heal : FxRamp.Leaf, SkillFxArt.WildFronds, 2 * r, 0, 4, (int)(t * 14), 3, 0, false, U(t, Lift, Lift + 0.1f) * (1 - 0.7f * go), true);
                for (int i = 0; i < 6; i++)
                    Aura(o, (i & 1) == 0 ? FxRamp.Gold : FxRamp.Heal, 40, Cos(turn + i * 60) * r * 0.82f, 4 + Sin(turn + i * 60) * r * 0.56f, U(t, Lift, Lift + 0.1f) * (1 - go), true);
            }
            WildFronds(o, FxRamp.Heal, t, Thrown, 0.7f, 146, 0, -4, seed + 5, 0.66f);
            WildFronds(o, FxRamp.Gold, t, Thrown + 0.12f, 0.5f, 80, 0, -4, seed + 6);
            Roller(o, FxRamp.Dust, 7, t, Thrown, 0.6f, 60, 128, 56, seed, 0, -5, 0.6f);
            Quake(o, t, Thrown, 0.25f, 0.14f);
            Drift(o, FxRamp.Leaf, SkillFxArt.Motes, t, 0.05f, 0.6f, 200, 40, 0, 6, 0.85f, 0.9f);
            Drift(o, FxRamp.Leaf, SkillFxArt.Falling, t, Thrown + 0.3f, 1.75f, 224, -36, 0, 14, 0.9f, 0.6f);
        }

        // Each beat where it lands: roots, a hoop of briar, a crown of leaves, and undergrowth left standing between beats.
        static void DruidWrathHitGrand(in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(40, c.Radius);
            int seed = c.Seed;
            WildRoots(o, FxRamp.Leaf, t, 0, 0.12f, 0.64f, R * 1.1f, 0, -4, seed);
            WildBriar(o, FxRamp.Leaf, t, 0.02f, 0.6f, R * 1.05f, 0, -2, seed, 0.4f);
            WildFronds(o, FxRamp.Heal, t, 0.06f, 0.52f, R * 1.35f, 0, -2, seed);
            Quake(o, t, 0.02f, 0.12f);
        }

        // The old tree. The floor goes dark and stirs; roots break out of it right across the view and the trunk heaves up behind
        // the one who called it, opens its eyes and puts out its crown. Four breaths, each a wider crown of leaves over the floor
        // and more in flower; it holds the fifth; then all of it lets go at once and comes down as leaves.
        static void DruidOakGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Rise = 0.3f, Crown = 0.8f, Last = 3.2f, Gone = 4.5f;
            int seed = c.Seed;
            float beat = -1, since = 9;
            for (int k = 0; k < 4; k++) if (t >= 1.15f + 0.48f * k) { beat = k; since = t - 1.15f - 0.48f * k; }
            float breath = beat < 0 || t > Last - 0.2f ? 0 : 1 - U(since, 0.05f, 0.4f), left = 1 - U(t, Last + 0.1f, Gone);
            Night(o, FxRamp.Moss, t, 0, 0.16f, 3.7f, 0.9f, 0.62f);
            Tide(o, FxRamp.Leaf, t, Crown, 0.5f, 0.34f);
            Tide(o, FxRamp.Heal, t, Last, 0.8f, 0.6f);
            Blaze(o, FxRamp.Heal, t, Crown + 0.02f, 0.18f, 2);
            Blaze(o, FxRamp.Gold, t, Last, 0.36f, 2);
            Quake(o, t, Rise, 0.3f, 0.3f);
            Quake(o, t, Crown - 0.1f, 0.45f, 0.14f);
            Quake(o, t, Last, 0.8f, 0.2f);
            // The light under it all, breathing with it.
            Aura(o, FxRamp.Leaf, 416, 0, 0, U(t, 0.05f, 0.5f) * (0.5f + 0.35f * breath) * left, true, true);
            // The wood comes in from the edges of the view.
            WildHedge(o, FxRamp.Moss, t, 0.42f, 3.9f, 12, 168, 92, 112, 0, -8, seed, 15);
            WildRoots(o, FxRamp.Leaf, t, 0.12f, 0.5f, 4.2f, 176, 0, -8, seed);
            WildRoots(o, FxRamp.Leaf, t, 0.3f, 0.4f, 4f, 112, 0, -6, seed + 1);
            // Flowers on the floor, one more ring of them with each breath.
            for (int k = 0; k < 4; k++)
                for (int i = 0; i < 3 + k; i++)
                {
                    float a = 360f * i / (3 + k) + 40 * k + 20, far = 52 + 30 * k, at = 1.15f + 0.48f * k + 0.03f * i;
                    WildFlower(o, (i & 1) == 0 ? FxRamp.Heal : FxRamp.Leaf, t, at, 0.24f, Last + 0.5f + 0.05f * i, 40 + 8 * ((i + k) % 3), Cos(a) * far, Sin(a) * far * 0.6f - 12, (i + k) % 3 != 0);
                }
            for (int k = 0; k < 4; k++)
            {
                float at = 1.15f + 0.48f * k;
                WildFronds(o, (k & 1) == 0 ? FxRamp.Leaf : FxRamp.Heal, t, at, 0.62f, 104 + 30 * k, 0, -6, seed + k);
                Quake(o, t, at, 0.12f + 0.05f * k);
            }
            if (In(t, Rise, Gone))
            {
                float sway = 1.5f * (float)Math.Sin(t * 2.1f) * U(t, 1, 1.3f);
                int worn = t < Last + 0.12f ? 0 : Worn(U(t, Last + 0.12f, Gone));
                const float Size = 192, Foot = -20;
                // Light behind the crown, so it stands off the dark.
                Aura(o, FxRamp.Leaf, 320, 0, 62, 0.55f * U(t, Crown - 0.1f, Crown + 0.1f) * (0.7f + 0.3f * breath) * left, true);
                if (t >= Crown && breath > 0.4f) Put(o, FxShape.Rays, FxRamp.Heal, 288, (int)beat & 3, 0, 60, 0.4f * breath, 0, true);
                // A stump, then a young tree, then what it has been all along.
                int grown = t < 0.5f ? SkillFxArt.OakStump : t < 0.62f ? SkillFxArt.OakYoung : t < Crown ? SkillFxArt.OakYoungCalls : t < Crown + 0.3f || breath > 0.3f || In(t, Last - 0.18f, Last + 0.4f) ? SkillFxArt.OakOldCalls : SkillFxArt.OakOld;
                bool lit = In(t, 0.5f, 0.54f) || In(t, Crown, Crown + 0.05f) || In(t, Last, Last + 0.1f);
                Wood(o, lit ? FxRamp.Heal : FxRamp.Leaf, SkillFxArt.WoodOak, Size, 3, Foot, SkillFxArt.OakPose(grown, sway > 0.6f ? 1 : sway < -0.6f ? -1 : 0), false, 0.08f + 0.92f * Out(U(t, Rise, Rise + 0.18f)), worn, 1 - 0.6f * U(t, 3.9f, Gone), breath > 0.5f || t < Crown + 0.08f ? 0u : 0xE8ECE0u);
                // Its eyes.
                float gaze = U(t, Crown, Crown + 0.06f) * (0.5f + 0.4f * breath) * (t < Last + 0.3f ? 1 : 0);
                if (gaze > 0) for (int side = -1; side <= 1; side += 2) Aura(o, FxRamp.Heal, 16, side * 5, Foot + 62, gaze, true);
            }
            // Light let down through the leaves.
            for (int i = 0; i < 5; i++)
                Column(o, (i & 1) == 0 ? FxRamp.Gold : FxRamp.Heal, t, 1.2f + 0.36f * i, 1.9f + 0.36f * i, (i * 71 + 30) % 250 - 125, -40 + (i * 37) % 50, 40, 160, 0.5f, true);
            Roller(o, FxRamp.Dust, 12, t, Rise, 0.9f, 24, 130, 64, seed, 0, -6, 0.8f);
            Drift(o, FxRamp.Leaf, SkillFxArt.Motes, t, 0, 0.95f, 224, -36, 0, 10, 0.9f, 0.5f);
            Drift(o, FxRamp.Heal, SkillFxArt.Motes, t, 1.1f, 3.3f, 288, 40, 0, 10, 0.9f, 0.9f);
            // The end: three crowns of leaves, one gold, go out past the edges.
            WildFronds(o, FxRamp.Gold, t, Last, 0.55f, 176, 0, -4, seed + 9, 0.5f);
            WildFronds(o, FxRamp.Leaf, t, Last, 0.75f, 224, 0, -4, seed + 7, 0.3f);
            WildFronds(o, FxRamp.Heal, t, Last + 0.14f, 0.8f, 216, 0, -4, seed + 8, 0.2f);
            Spray(o, FxRamp.Gold, SkillFxArt.Outward, t, Last + 0.03f, 0.7f, 352, 0, 20, seed);
            Roller(o, FxRamp.Dust, 12, t, Last + 0.05f, 1, 50, 170, 72, seed + 1, 0, -6, 0.7f);
            Drift(o, FxRamp.Leaf, SkillFxArt.Falling, t, Last + 0.1f, 4.7f, 352, -50, 0, 30, 1, 0.9f);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, Last + 0.2f, 4.7f, 288, 44, 0, 0, 0.9f, 0.9f);
        }

        // The dragon. Leaves close over the caller in the dark; the husk breaks and it stands up behind them, wings unfolding right
        // across the view. It roars, and its throat turns to autumn. Twice the wings beat and it
        // breathes burning leaves along the floor; they are lifted and held; then one stroke down, and all of it catches and is gone.
        static void DruidDragonGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Open = 0.44f, Roar = 0.92f, Second = 1.6f, Third = 2.15f, Last = 2.95f, Gone = 4.1f;
            float ax = c.AwayX, ay = c.AwayY, side = Math.Cos(c.Dir) < -0.01 ? -1 : 1;
            int seed = c.Seed;
            float since = t < Roar ? 9 : t < Second ? t - Roar : t < Third ? t - Second : t - Third, call = 1 - U(since, 0.12f, 0.46f), left = 1 - U(t, Last + 0.1f, Gone);
            var hot = t < Roar ? FxRamp.Leaf : t < Last ? FxRamp.Gold : FxRamp.Fire;
            Night(o, FxRamp.Moss, t, 0, 0.14f, 3.4f, 0.8f, 0.7f);
            Tide(o, FxRamp.Leaf, t, Open, 0.4f, 0.3f);
            Tide(o, FxRamp.Gold, t, Roar, 0.6f, 0.42f);
            Tide(o, FxRamp.Gold, t, Last, 0.8f, 0.85f);
            Blaze(o, FxRamp.Gold, t, Roar, 0.24f, 2);
            Blaze(o, FxRamp.Gold, t, Last, 0.36f, 2);
            Quake(o, t, Open, 0.3f);
            Quake(o, t, Roar, 0.6f, 0.3f);
            Quake(o, t, Second, 0.3f);
            Quake(o, t, Third, 0.4f);
            Quake(o, t, Last, 0.8f, 0.2f);
            // Two rings of briar drawn in tight on the husk, then burst.
            for (int k = 0; k < 2; k++)
                if (In(t, 0.02f + 0.1f * k, Open)) Wild(o, FxRamp.Leaf, SkillFxArt.WildBriar, 300 - 220 * Out(U(t, 0.02f + 0.1f * k, Open)) + 40 * k, ax, ay - 2, seed + k + (int)(t * 16), 3, 0, k > 0, U(t, 0, 0.1f), true, WildDim);
            Aura(o, hot, 384, ax, ay + 6, U(t, 0.05f, 0.4f) * (0.5f + 0.4f * (t < Roar ? 0 : call)) * left, true, true);
            WildRoots(o, FxRamp.Leaf, t, Open, 0.3f, 3.5f, 150, ax, ay - 6, seed);
            WildHedge(o, FxRamp.Moss, t, 0.3f, 3.5f, 12, 164, 88, 100, ax, ay - 6, seed, 10, 1, 1);
            // What each roar throws over the floor.
            for (int k = 0; k < 3; k++)
            {
                float at = k == 0 ? Roar : k == 1 ? Second : Third;
                WildFronds(o, k == 1 ? FxRamp.Leaf : FxRamp.Gold, t, at, 0.6f, 130 + 30 * k, ax, ay - 4, seed + k);
                for (int s = -1; s <= 1; s += 2) WildRend(o, FxRamp.Gold, t, at + 0.03f, 0.6f, 120 + 20 * k, ax + s * (84 + 14 * k), ay - 34, s > 0 ? -24 : 204, seed + k + s, true);
            }
            WildFronds(o, FxRamp.Leaf, t, Open, 0.5f, 130, ax, ay - 4, seed + 5);

            // The wings and the neck.
            if (In(t, Open, Gone))
            {
                float up = Out(U(t, Open, Roar - 0.1f)), breath = 2.5f * (float)Math.Sin(t * 4.2f);
                bool stroke = In(t, Second - 0.12f, Second) || In(t, Third - 0.12f, Third) || In(t, Last - 0.34f, Last);
                // How far the wings are raised, in degrees, and how open the hand of them is.
                float beatAt = t < Third - 0.12f ? Second : t < Last - 0.34f ? Third : Last, lift = (beatAt == Last ? 0.34f : 0.12f), raise = t < Open + 0.3f ? -58 + 66 * Out(U(t, Open, Open + 0.3f)) : 8 + 3 * (float)Math.Sin(t * 4.2f);
                raise += (24 - raise) * U(t, beatAt - lift, beatAt - 0.03f) * (1 - U(t, beatAt - 0.03f, beatAt + 0.03f)) - 34 * U(t, beatAt - 0.03f, beatAt + 0.03f) * (1 - U(t, beatAt + 0.1f, beatAt + 0.4f));
                int hand = t < Open + 0.16f ? 1 : stroke ? 2 : In(t, beatAt, beatAt + 0.14f) ? 1 : 0;
                int worn = t < Last + 0.14f ? 0 : Worn(U(t, Last + 0.14f, Gone - 0.1f));
                // It keeps its own colours: a dragon of leaves, not of fire. All of it is gold for a moment on each stroke, and burns only at the last.
                var body = In(t, Roar, Roar + 0.05f) || In(t, Last - 0.04f, Last + 0.14f) ? FxRamp.Gold : t < Last ? FxRamp.Leaf : FxRamp.Fire;
                uint dim = call > 0.5f && t >= Roar && t < Last || t >= Last && t < Last + 0.12f ? 0u : 0xB8C0B4u;
                float alpha = U(t, Open, Open + 0.06f) * (1 - 0.6f * U(t, 3.6f, Gone));
                Aura(o, hot, 320, ax, ay + 50, 0.6f * up * (t < Roar ? 0.7f : 0.6f + 0.4f * call) * left, true);
                if (t >= Roar && t < Last && call > 0.45f) Put(o, FxShape.Rays, FxRamp.Gold, 288, (int)(t * 12) & 3, ax, ay + 56, 0.45f * call, 0, true);
                const int Wing = 160, Head = 160;
                float sink = 60 * (1 - up) + (stroke ? -4 : 0);
                for (int s = -1; s <= 1; s += 2)
                {
                    // Turned about its root behind the shoulder, not about its middle.
                    float tall = SkillFxArt.WoodHeight(SkillFxArt.WoodWing, Wing), mx = Wing / 2f, my = -(tall / 2 - tall * 0.33f), cos = Cos(raise), sin = Sin(raise);
                    Put(o, FxShape.OfDruid, body, Wing, SkillFxArt.WoodFrame(SkillFxArt.WoodWing, hand, s < 0, worn), ax + s * (26 + mx * cos - my * sin), ay + 16 - sink * 0.6f + breath + mx * sin + my * cos, alpha, s * raise, true);
                    if (dim != 0)
                    {
                        var last = o[o.Count - 1];
                        last.Tint = dim;
                        o[o.Count - 1] = last;
                    }
                }
                bool roar = t >= Roar && t < Last && call > 0.05f || In(t, Last, Last + 0.3f), pours = In(t, Second, Second + 0.42f) || In(t, Third, Third + 0.42f);
                Wood(o, body, SkillFxArt.WoodDragon, Head, ax - side * 14, ay - 84 - sink + breath * 0.6f, pours ? SkillFxArt.DragonPours : roar ? SkillFxArt.DragonRoars : stroke || In(t, Roar - 0.14f, Roar) ? SkillFxArt.DragonBack : (int)(t * 2.4f) % 2 == 0 ? SkillFxArt.DragonStill : SkillFxArt.DragonDraws, side < 0, 1, worn, alpha, dim == 0 ? 0u : 0xE4EADCu);
            }
            WildHedge(o, FxRamp.Moss, t, 0.3f, 3.5f, 12, 164, 88, 100, ax, ay - 6, seed, 10, 1, -1);
            // Its breath: burning leaves poured from its jaws down along the floor before it.
            for (int k = 0; k < 2; k++)
            {
                float at = k == 0 ? Second : Third;
                for (int i = 0; i < 9; i++)
                {
                    float go = U(t, at + 0.025f * i, at + 0.025f * i + 0.5f);
                    if (go <= 0 || go >= 1) continue;
                    float along = Out(go), x = side * (46 + along * (40 + 12 * i)), y = -14 - 20 * along * along + (6 + 22 * along) * (Rnd(seed, i + k * 9, 404) - 0.5f);
                    Wild(o, go < 0.3f ? FxRamp.Gold : FxRamp.Fire, SkillFxArt.WildThicket, 24 + 64 * along, ax + x, ay + y, i + k, 3, Worn(U(go, 0.5f, 1)), (i & 1) == 0, 1 - 0.6f * U(go, 0.6f, 1), true);
                }
                Flare(o, FxRamp.Fire, t, at, 0.3f, 80, ax + side * 46, ay - 14, seed + k, 0.8f, true);
                Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, at + 0.05f, 0.5f, 224, ax + side * 60, ay, seed + k, 1, true);
            }
            Roller(o, FxRamp.Smoke, 12, t, Roar, 0.9f, 30, 150, 64, seed, ax, ay - 4, 0.7f);
            Drift(o, FxRamp.Leaf, SkillFxArt.Motes, t, 0, 0.8f, 256, -30, ax, ay + 10, 0.9f, 0.4f);
            Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, Roar, 3f, 288, 56, ax, ay + 10, 0.9f, 0.7f);
            // One stroke down.
            WildFronds(o, FxRamp.Gold, t, Last, 0.55f, 176, ax, ay - 4, seed + 9, 0.5f);
            WildFronds(o, FxRamp.Gold, t, Last, 0.7f, 224, ax, ay - 4, seed + 7, 0.3f);
            WildFronds(o, FxRamp.Fire, t, Last + 0.12f, 0.8f, 216, ax, ay - 4, seed + 8, 0.2f);
            Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, Last + 0.03f, 0.7f, 352, ax, ay + 20, seed);
            Roller(o, FxRamp.Smoke, 12, t, Last + 0.05f, 1, 50, 170, 72, seed + 1, ax, ay - 6, 0.7f);
            Drift(o, FxRamp.Fire, SkillFxArt.Falling, t, Last + 0.1f, 4.4f, 352, -50, ax, ay + 30, 1, 0.9f);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, Last + 0.2f, 4.4f, 288, 50, ax, ay, 0.9f, 0.9f);
        }
    }
}
