using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The fire mage's reworked effects (Docs/PlayerMotion.md 4): everything is made of tongues of flame that wind and
    // curl. A fire gathers, bursts, and burns on a long while, leaving soot, smoke and sparks that climb. The berserker's
    // fire lies in cracks in the ground; this one stands up and turns. The times are the motions'
    // (HeroArt.Skills.FireMage.cs), and what is held is drawn where their hands are (HeroArt.FireMageAt).
    static partial class SkillFx
    {
        static partial void FireMageNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = FireMageCast(skill, c, t, o); break;
                case FxProgram.Hit: life = FireMageHit(skill, c, t, o); break;
                case FxProgram.Shot: life = FireMageShot(skill, c, t, o); break;
                case FxProgram.Loop: life = FireMageLoop(skill, c, t, o); break;
            }
        }

        // An effect's origin is the soles, where the hands' places are counted from too.
        static (float X, float Y) FireMageHand(string pose, in FxContext c, HeroArt.FireMageHold hold)
        {
            var (x, y) = HeroArt.FireMageAt(pose, c.Dir, hold);
            return (x, y - c.Lift);
        }

        // ---- pieces ----

        // One tongue of flame with its root at a point, licking some way (90 is up).
        static void FireMageLick(List<FxStamp> o, float size, int frame, float x, float y, float way, float alpha = 1, FxRamp ramp = FxRamp.Fire, bool ground = false)
        {
            int s = 2 * (int)Math.Round(size / 2);
            if (s < 3) return;
            Put(o, FxShape.Flame, ramp, s, frame & 3, x + Cos(way) * s * 0.42f, y + Sin(way) * s * 0.42f, alpha, way == 90 ? 0 : way - 90, ground);
        }

        // Tongues in a ring that winds outward, each trailing behind the way it goes; turn is how far round it winds
        // (its sign which way). Every other one is smaller and further in.
        static void FireMageCurl(List<FxStamp> o, int count, float t, float from, float life, float near, float far, float turn, float size, int seed,
            float cx = 0, float cy = 0, float lean = 58, FxRamp ramp = FxRamp.Fire)
        {
            if (!In(t, from, from + life)) return;
            float sign = turn < 0 ? -1 : 1;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from) / (life * (0.8f + 0.2f * Rnd(seed, i, 401)));
                if (u >= 1) continue;
                bool small = (i & 1) == 1;
                float a = (i + 0.35f * Rnd(seed, i, 402)) / count * 360 + turn * Out(u) + seed * 37;
                float r = near + (far - near) * Out(u) * (small ? 0.78f : 1);
                float s = size * (small ? 0.7f : 1) * (0.55f + 0.45f * U(u, 0, 0.18f)) * (1 - (float)Math.Pow(u, 2.4));
                FireMageLick(o, s, (int)(t * 16) + i, cx + Cos(a) * r, cy + Sin(a) * r * 0.86f, a - sign * lean, 1, ramp);
            }
        }

        // Two ropes of tongues winding up a pillar of air, wide at the foot or the head as told, the whole of it turning;
        // they go behind and come before.
        static void FireMageHelix(List<FxStamp> o, int count, float t, float from, float life, float foot, float head, float high, float turns, float size, int seed,
            float cx = 0, float cy = 0)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float start = i / (float)count * 0.45f, u = ((t - from) / life - start) / 0.55f;
                if (u < 0 || u >= 1) continue;
                float a = i % 2 * 180 + turns * 360 * u + 330 * (t - from) + seed * 53;
                float w = foot + (head - foot) * u, depth = Sin(a), round = turns * 6.283f * w;
                // Laid along the way it climbs, so one runs on into the next.
                float way = (float)Math.Atan2(high + Cos(a) * round * 0.4f, (head - foot) * Cos(a) - depth * round) * Deg;
                FireMageLick(o, size * (0.7f + 0.3f * (1 - Math.Max(0, depth))) * (u < 0.15f ? 0.5f + u * 3.3f : 1 - 0.75f * (u - 0.15f) / 0.85f), (int)(t * 16) + i,
                    cx + Cos(a) * w, cy + depth * w * 0.4f + high * u, way, depth > 0.4f ? 0.7f : 1);
            }
        }

        // Fires left standing on the floor within a reach: they catch one after another from the middle out, sway,
        // sink and go out.
        static void FireMageStanding(List<FxStamp> o, int count, float t, float from, float until, float R, float size, int seed, float cx = 0, float cy = 0, float spread = 0.12f)
        {
            if (!In(t, from, until)) return;
            for (int i = 0; i < count; i++)
            {
                float away = (float)Math.Sqrt((i + 0.4f) / count), born = from + spread * away + 0.04f * Rnd(seed, i, 403);
                float ends = until - (0.35f * Rnd(seed, i, 404)) * (until - from);
                if (!In(t, born, ends)) continue;
                float a = i * 137.5f + seed * 29, own = U(t, born, born + 0.09f) * (1 - (float)Math.Pow(U(t, born, ends), 3));
                FireMageLick(o, size * (0.65f + 0.5f * Rnd(seed, i, 405)) * own, (int)(t * 13) + i, cx + Cos(a) * R * away, cy + Sin(a) * R * away * 0.8f - 2, 90);
            }
        }

        // Sparks that climb and sway long after: the end of nearly everything here.
        static void FireMageMotes(List<FxStamp> o, int count, float t, float from, float until, float R, float rise, int seed, float cx = 0, float cy = 0) =>
            Float(o, FxShape.Ember, FxRamp.Fire, 3, 0, count, t, from, until, R, rise, seed, cx, cy);

        // The burst every one of the mage's fires ends in, larger or smaller: a flash, a ball, and the ball unwinding in
        // curled tongues.
        static void FireMageBurstAt(List<FxStamp> o, float t, float from, float R, int curls, int embers, int seed, float cx = 0, float cy = 0, float soot = 0.9f)
        {
            float age = t - from;
            if (age < 0) return;
            FxLayers.Scorch(o, t, from + 0.03f, from + soot, R, seed, cx, cy);
            // The ball is small: what is seen is the tongues, wound tight and flung open, in two turns when it is large.
            FxLayers.Ball(o, FxRamp.Fire, t, from, R * 0.58f, seed, cx, cy);
            float turn = (seed & 1) == 0 ? 130 : -130;
            FireMageCurl(o, curls, t, from + 0.02f, 0.48f, R * 0.36f, R, turn, 8 + R * 0.32f, seed, cx, cy);
            if (R > 30) FireMageCurl(o, curls / 2, t, from + 0.09f, 0.44f, R * 0.2f, R * 0.62f, turn * 1.3f, 7 + R * 0.22f, seed + 3, cx, cy);
            FxLayers.Embers(o, FxRamp.Fire, embers, t, from, R, seed, cx, cy);
            if (age < 0.4f) FxLayers.Light(o, FxRamp.Fire, R * 2.2f, 0.95f * (1 - age / 0.4f), cx, cy, age < 0.07f ? 3 : 1);
        }

        // A stream of tongues running along the floor from a point.
        static void FireMageRun(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float face, float near, float far, float size, int seed)
        {
            float dx = Cos(face), dy = Sin(face);
            for (int i = 0; i < count; i++)
            {
                float u = (t - from - i * 0.018f) / life;
                if (u < 0 || u >= 1) continue;
                float along = near + (far - near) * Out(u) * (1 - 0.5f * i / count), side = (float)Math.Sin(i * 2.1f + u * 7) * (2 + 5 * u);
                FireMageLick(o, size * (1 - 0.8f * u) * (0.75f + 0.4f * Rnd(seed, i, 406)), (int)(t * 16) + i, x + dx * along - dy * side, y + dy * along + dx * side, face + 180 - Math.Sign(dx == 0 ? 1 : dx) * 38);
            }
        }

        // ---- at the caster ----

        static float FireMageCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            float feet = -c.Lift;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: a handful of fire, thrown.
                case "fireball":
                {
                    var back = FireMageHand("fireball_back", c, HeroArt.FireMageHold.Left);
                    var hand = FireMageHand("fireball", c, HeroArt.FireMageHold.Left);
                    if (t < 0.07f)
                    {
                        float u = Out(t / 0.07f), x = back.X + (hand.X - back.X) * u, y = back.Y + (hand.Y - back.Y) * u;
                        Put(o, FxShape.Lump, FxRamp.Fire, 10, 4 + ((int)(t * 40) & 3), x, y);
                        Put(o, FxShape.Lump, FxRamp.Fire, 6, 0, x, y);
                        for (int i = 0; i < 3; i++) FireMageLick(o, 9, i + (int)(t * 30), x, y, face + 180 + (i - 1) * 35);
                    }
                    if (In(t, 0.05f, 0.34f))
                    {
                        float u = U(t, 0.05f, 0.34f);
                        for (int i = 0; i < 5; i++)
                        {
                            float way = face + (i - 2) * 38, s = (11 - Math.Abs(i - 2) * 2) * (1 - u * u);
                            FireMageLick(o, s, i + (int)(t * 18), hand.X + Cos(way) * 7 * Out(u), hand.Y + Sin(way) * 7 * Out(u), way + (i - 2) * 30 * u);
                        }
                    }
                    FxLayers.Embers(o, FxRamp.Fire, 6, t, 0.05f, 18, seed, hand.X, hand.Y, 90, face);
                    // The palm still smoking.
                    FireMageMotes(o, 4, t, 0.1f, 0.6f, 3, 12, seed, hand.X, hand.Y);
                    if (t < 0.25f) FxLayers.Light(o, FxRamp.Fire, 26, 0.8f * (1 - t / 0.25f), hand.X, hand.Y);
                    return 0.62f;
                }
                // 3: the palm wiped along the staff, the fire running after it, and the staff held up alight.
                case "flame_brand":
                {
                    var from = FireMageHand("brand_low", c, HeroArt.FireMageHold.Right);
                    var to = FireMageHand("brand_low", c, HeroArt.FireMageHold.Stone);
                    if (t < 0.2f)
                    {
                        float reach = U(t, 0, 0.1f);
                        for (int i = 0; i < 6; i++)
                        {
                            float k = i / 5f;
                            if (k > reach + 0.01f) continue;
                            FireMageLick(o, 8 * (1 - U(t, 0.12f, 0.2f)), i + (int)(t * 18), from.X + (to.X - from.X) * k, from.Y + (to.Y - from.Y) * k, 90);
                        }
                        if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Gold, 9, 1, from.X + (to.X - from.X) * reach, from.Y + (to.Y - from.Y) * reach);
                    }
                    var top = FireMageHand("brand", c, HeroArt.FireMageHold.Stone);
                    const float lit = 0.18f;
                    if (In(t, lit, 0.72f))
                    {
                        float u = U(t, lit, 0.72f), s = (0.4f + 0.6f * U(t, lit, lit + 0.05f)) * (1 - u * u * u);
                        FireMageLick(o, 22 * s, (int)(t * 15), top.X, top.Y - 4, 90);
                        FireMageLick(o, 15 * s, (int)(t * 15) + 1, top.X - 3, top.Y - 4, 118);
                        FireMageLick(o, 15 * s, (int)(t * 15) + 2, top.X + 3, top.Y - 4, 62);
                        FireMageLick(o, 10 * s, (int)(t * 15) + 3, top.X, top.Y - 3, 90, 1, FxRamp.Gold);
                    }
                    FireMageCurl(o, 8, t, lit, 0.4f, 6, 20, 150, 9, seed, top.X, top.Y);
                    if (In(t, lit, lit + 0.1f)) Put(o, FxShape.Glint, FxRamp.Gold, 15, 2, top.X, top.Y);
                    Ring(o, FxRamp.Fire, t, lit, 19, 2, 0.14f, 0.34f, c.AwayX, c.AwayY + feet, true);
                    FireMageMotes(o, 7, t, 0.25f, 0.95f, 11, 20, seed, top.X, top.Y - 4);
                    if (In(t, lit, 0.6f)) FxLayers.Light(o, FxRamp.Fire, 44, 0.9f * (1 - U(t, lit, 0.6f)), top.X, top.Y);
                    return 0.95f;
                }
                // 5: spun out of both hands: a wheel of fire, empty in the middle.
                case "fire_ring":
                {
                    FireMageCurl(o, 22, t, 0.02f, 0.58f, 9, R - 2, 250, 22, seed);
                    FireMageCurl(o, 6, t, 0.08f, 0.4f, 6, R * 0.6f, 300, 10, seed + 1, 0, 0, 58, FxRamp.Gold);
                    Ring(o, FxRamp.Fire, t, 0.1f, R, 2, 0.16f, 0.36f);
                    FxLayers.Embers(o, FxRamp.Fire, 10, t, 0.14f, R, seed);
                    if (In(t, 0.2f, 1))
                        Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 1.7f), 4 + (seed & 3), 0, feet, 0.7f * U(1 - t, 0, 0.4f), 0, true);
                    // Small fires left standing where it stopped.
                    for (int i = 0; i < 9; i++)
                    {
                        float born = 0.3f + 0.05f * Rnd(seed, i, 407), ends = 0.7f + 0.3f * Rnd(seed, i, 408);
                        if (!In(t, born, ends)) continue;
                        float a = i * 40 + seed * 17;
                        FireMageLick(o, 10 * (1 - U(t, born, ends)), i + (int)(t * 13), Cos(a) * R * 0.86f, Sin(a) * R * 0.74f - 3, 90);
                    }
                    if (t < 0.45f) FxLayers.Light(o, FxRamp.Fire, R * 1.7f, 0.9f * (1 - t / 0.45f));
                    return 1;
                }
                // 8: poured from high out of the palm; it hits the floor and runs off toward the mark.
                case "burning_ground":
                {
                    var high = FireMageHand("ground_high", c, HeroArt.FireMageHold.Left);
                    var low = FireMageHand("ground", c, HeroArt.FireMageHold.Left);
                    if (t < 0.12f)
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            float k = Math.Max(0, Math.Min(1, t / 0.09f) - i * 0.13f), bend = (float)Math.Sin(k * Math.PI) * 5;
                            FireMageLick(o, 14 - i * 1.6f, i + (int)(t * 24), high.X + (low.X - high.X) * k - dy * bend, high.Y + (low.Y - high.Y) * k + bend, i == 0 ? 90 : face + 150);
                        }
                    }
                    FireMageRun(o, 14, t, 0.07f, 0.5f, low.X, low.Y - 2, face, 2, 70, 15, seed);
                    FireMageCurl(o, 7, t, 0.08f, 0.32f, 4, 17, -120, 10, seed, low.X, low.Y - 2);
                    if (In(t, 0.08f, 0.8f))
                        Put(o, FxShape.Scorch, FxRamp.Smoke, 24, 4 + (seed & 3), low.X + dx * 6, low.Y - 3 + dy * 6, 0.8f * (1 - U(t, 0.4f, 0.8f)), 0, true);
                    FxLayers.Embers(o, FxRamp.Fire, 7, t, 0.08f, 30, seed, low.X, low.Y, 110, face);
                    FireMageMotes(o, 6, t, 0.2f, 0.85f, 12, 20, seed, low.X + dx * 10, low.Y + dy * 10);
                    if (In(t, 0.05f, 0.5f)) FxLayers.Light(o, FxRamp.Fire, 40, 0.9f * (1 - U(t, 0.1f, 0.5f)), low.X + dx * 14, low.Y + dy * 14);
                    return 0.88f;
                }
                // 11: every fire held in the chest, and let go: a breath of heat out to the reach, that lights what burns.
                case "ignite":
                {
                    if (t < 0.05f)
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * 45 + 200 * t / 0.05f, r = 20 * (1 - t / 0.06f);
                            FireMageLick(o, 8, i, Cos(a) * r, Sin(a) * r, a);
                        }
                        Put(o, FxShape.Lump, FxRamp.Fire, 10, 4, 0, 3);
                    }
                    const float open = 0.05f;
                    if (In(t, open, open + 0.42f))
                    {
                        float u = U(t, open, open + 0.42f);
                        float reach = 14 + (R - 14) * Out(u);
                        Put(o, FxShape.Shock, FxRamp.Gold, SkillFxArt.Even(2 * reach), u < 0.4f ? 0 : u < 0.65f ? 1 : u < 0.85f ? 2 : 3, 0, 0, 0.9f - 0.5f * u);
                        // Hot lines through the air, thin, so what they light is seen.
                        for (int i = 0; i < 16; i++)
                        {
                            float a = (i + 0.5f * Rnd(seed, i, 409)) * 22.5f, r = 12 + (R * (0.8f + 0.2f * Rnd(seed, i, 410)) - 12) * Out(U(u, 0, 0.85f));
                            Put(o, FxShape.Streak, (i & 1) == 0 ? FxRamp.Fire : FxRamp.Gold, 6 + 2 * (int)Math.Round(9 * (1 - u)), (i & 1) == 0 ? 2 : 1, Cos(a) * r, Sin(a) * r * 0.92f, 1 - u * u, a);
                        }
                    }
                    FireMageCurl(o, 14, t, open, 0.6f, 8, R * 0.52f, 120, 21, seed, 0, 0, 40);
                    // Behind the breath the floor itself catches here and there, from the middle out.
                    FireMageStanding(o, 13, t, 0.16f, 1.05f, R * 0.86f, 14, seed, 0, feet, 0.26f);
                    if (In(t, open, 0.14f)) Put(o, FxShape.Glint, FxRamp.Gold, 25, 2, 0, 6);
                    // The reach's edge crackles as the breath gets there.
                    for (int i = 0; i < 12; i++)
                    {
                        float at = 0.26f + 0.3f * Rnd(seed, i, 411);
                        if (!In(t, at, at + 0.16f)) continue;
                        float a = i * 30 + 14 * Rnd(seed, i, 412), r = R * (0.88f + 0.1f * Rnd(seed, i, 413));
                        Put(o, FxShape.Glint, FxRamp.Gold, t < at + 0.07f ? 9 : 5, t < at + 0.07f ? 1 : 0, Cos(a) * r, Sin(a) * r);
                    }
                    FireMageMotes(o, 14, t, 0.2f, 1.05f, R * 0.6f, 22, seed);
                    if (In(t, open, 0.5f)) FxLayers.Light(o, FxRamp.Fire, 40 + R * 0.6f * U(t, open, 0.25f), 0.85f * (1 - U(t, 0.1f, 0.5f)));
                    return 1.08f;
                }
                // 15: something in the sky taken hold of and hauled down.
                case "meteor":
                {
                    var high = FireMageHand("meteor_high", c, HeroArt.FireMageHold.Both);
                    var low = FireMageHand("meteor", c, HeroArt.FireMageHold.Both);
                    float pull = Out(U(t, 0.04f, 0.12f)), x = high.X + (low.X - high.X) * pull, y = high.Y + (low.Y - high.Y) * pull;
                    if (t < 0.3f)
                    {
                        // Ropes of fire from the hands up into the dark.
                        float gone = U(t, 0.12f, 0.3f);
                        for (int i = 0; i < 9; i++)
                        {
                            float k = i / 8f, wave = (float)Math.Sin(i * 1.4f + t * 30) * 3;
                            FireMageLick(o, (13 - 7 * k) * (1 - gone), i + (int)(t * 20), x + wave - dx * 10 * k, y + 52 * k * (0.5f + 0.5f * U(t, 0, 0.04f)), 90, 1 - 0.6f * k);
                        }
                    }
                    if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Gold, 17, 2, high.X, high.Y + 8);
                    const float down = 0.11f;
                    FireMageCurl(o, 10, t, down, 0.42f, 7, 27, 130, 14, seed, 0, -1);
                    FxLayers.Shock(o, FxRamp.Fire, t, down, 26, 0, -2, 0.34f, true);
                    FxLayers.Splits(o, FxRamp.Fire, 5, t, down, 0.9f, 26, seed, 0, -2);
                    FxLayers.Embers(o, FxRamp.Fire, 8, t, down, 28, seed);
                    FireMageMotes(o, 8, t, 0.2f, 0.95f, 20, 24, seed);
                    if (t < 0.5f) FxLayers.Light(o, FxRamp.Fire, 50, 0.9f * (1 - U(t, 0.15f, 0.5f)), 0, 4);
                    return 0.98f;
                }
                // 19: three fires dealt off the fingers in one backhand.
                case "flame_burst":
                {
                    if (In(t, 0, 0.36f))
                    {
                        // The hand's own track, right to left, burning.
                        float u = U(t, 0, 0.07f), worn = U(t, 0.07f, 0.36f);
                        for (int i = 0; i < 11; i++)
                        {
                            float k = i / 10f;
                            if (k > u + 0.01f) continue;
                            float a = face - 75 + 150 * k, r = 13 + 6 * Out(worn);
                            FireMageLick(o, (8 + 7 * k) * (1 - worn * worn), i + (int)(t * 18), Cos(a) * r, 5 + Sin(a) * r * 0.9f, a - 62 + 40 * worn);
                        }
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.02f + i * 0.02f, a = face + (i - 1) * 24;
                        if (!In(t, at, at + 0.24f)) continue;
                        float u = U(t, at, at + 0.24f), r = 18 + 10 * Out(u);
                        FireMageLick(o, 15 * (1 - u * u), i + (int)(t * 18), Cos(a) * r, 5 + Sin(a) * r, a);
                        Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(6 + 12 * Out(u)), 1, Cos(a) * 19, 5 + Sin(a) * 19, 1 - u);
                    }
                    FxLayers.Embers(o, FxRamp.Fire, 12, t, 0.04f, 34, seed, 0, 5, 120, face);
                    FireMageMotes(o, 7, t, 0.12f, 0.75f, 16, 18, seed, dx * 12, 5 + dy * 12);
                    if (t < 0.36f) FxLayers.Light(o, FxRamp.Fire, 42, 0.9f * (1 - t / 0.36f), dx * 14, 5 + dy * 14);
                    return 0.78f;
                }
                // 23: the fire rises from the floor in two ropes, winds up the body and closes over it.
                case "flame_shield":
                {
                    if (In(t, 0, 0.5f))
                    {
                        float rise = Out(U(t, 0, 0.26f)), gone = U(t, 0.3f, 0.5f);
                        for (int rope = 0; rope < 2; rope++)
                        for (int i = 0; i < 12; i++)
                        {
                            float k = i / 11f;
                            if (k > rise + 0.01f) continue;
                            float a = rope * 180 + k * 330 + 420 * t, w = 25 - 11 * k, depth = Sin(a), round = 5.76f * w;
                            float way = (float)Math.Atan2(32 + Cos(a) * round * 0.42f, -11 * Cos(a) - depth * round) * Deg;
                            // What is behind the body goes behind it.
                            FireMageLick(o, (17 - 4 * k) * (1 - gone), i + (int)(t * 18), c.AwayX + Cos(a) * w, c.AwayY + 1 + depth * w * 0.42f + 32 * k, way, 1, FxRamp.Fire, depth > 0.15f);
                        }
                    }
                    const float shut = 0.24f;
                    FireMageCurl(o, 12, t, shut, 0.46f, 12, 25, 200, 15, seed, c.AwayX, c.AwayY + Body);
                    FxLayers.Shock(o, FxRamp.Fire, t, shut, 26, c.AwayX, c.AwayY + Body - 6, 0.36f, true);
                    Ring(o, FxRamp.Gold, t, shut, 21, 2, 0.08f, 0.3f, c.AwayX, c.AwayY + Body);
                    if (In(t, shut, shut + 0.1f)) Put(o, FxShape.Glint, FxRamp.Gold, 21, 2, c.AwayX, c.AwayY + 24);
                    FxLayers.Embers(o, FxRamp.Fire, 10, t, shut, 26, seed, c.AwayX, c.AwayY + Body);
                    FireMageMotes(o, 10, t, 0.3f, 1.1f, 17, 30, seed, c.AwayX, c.AwayY + 4);
                    if (t < 0.7f) FxLayers.Light(o, FxRamp.Fire, 52, 0.85f * (1 - U(t, 0.3f, 0.7f)), c.AwayX, c.AwayY + Body);
                    return 1.12f;
                }
                // 28: put into the ground through the palm; it runs under the floor to the mark, and is torn up out of it.
                case "fire_pillar":
                {
                    var palm = FireMageHand("pillar_down", c, HeroArt.FireMageHold.Left);
                    float px = palm.X, py = palm.Y - 1;
                    const float struck = 0.07f, up = 0.57f;
                    // The fire held in the palm on its way down, before it is put in.
                    if (t < struck)
                        for (int i = 0; i < 3; i++) FireMageLick(o, 10 + 5 * U(t, 0, struck) - 2 * Math.Abs(i - 1), i + (int)(t * 40), px + (i - 1) * 4, py + 9 * (1 - U(t, 0, struck)), 90 + (1 - i) * 26);
                    if (In(t, struck, 1.1f))
                    {
                        // The floor split along the way it went, glowing from beneath.
                        float grow = Out(U(t, struck, struck + 0.2f)), fade = U(1.1f - t, 0, 0.4f);
                        for (int i = 0; i < 4; i++)
                        {
                            if (grow * 4 <= i) continue;
                            float a = face + ((i & 1) == 0 ? 9 : -9), mid = 11 + i * 17;
                            Put(o, FxShape.Crack, FxRamp.Fire, 20, SkillFxArt.SplitFrame(i + seed, t < 0.55f ? 0 : t < 0.85f ? 1 : 2), px + dx * mid, py + dy * mid, 0.95f * fade, a, true);
                        }
                        for (int i = 0; i < 4; i++)
                            Put(o, FxShape.Crack, FxRamp.Fire, 12, SkillFxArt.SplitFrame(i + seed + 1, t < 0.6f ? 0 : 1), px + Cos(face + 70 + i * 73) * 7, py + Sin(face + 70 + i * 73) * 6, 0.9f * fade, face + 70 + i * 73, true);
                    }
                    // Pulses of fire going the same way under it, small tongues breaking through.
                    for (int i = 0; i < 9; i++)
                    {
                        float at = struck + 0.03f + i * 0.045f;
                        if (!In(t, at, at + 0.26f)) continue;
                        float u = U(t, at, at + 0.26f), along = 8 + i * 8;
                        FireMageLick(o, 12 * (float)Math.Sin(Math.PI * Math.Min(1, u * 1.3f + 0.1f)), i + (int)(t * 16), px + dx * along - dy * (i % 3 - 1) * 4, py + dy * along + dx * (i % 3 - 1) * 4 - 2, 90);
                    }
                    FireMageCurl(o, 8, t, struck, 0.34f, 4, 16, 110, 11, seed, px, py);
                    FxLayers.Embers(o, FxRamp.Fire, 6, t, struck, 20, seed, px, py);
                    if (In(t, 0.15f, up)) Gather(o, FxRamp.Fire, t, up, 26, 8, seed, px, py);
                    // Up with the hand.
                    var hand = FireMageHand("pillar", c, HeroArt.FireMageHold.Left);
                    if (In(t, up, up + 0.5f))
                    {
                        float u = U(t, up, up + 0.12f), gone = U(t, up + 0.14f, up + 0.5f), top = py + (hand.Y + 6 - py) * Out(u);
                        for (int i = 0; i < 8; i++)
                        {
                            float k = i / 7f, y = py + (top - py) * k;
                            FireMageLick(o, (17 - 7 * Math.Abs(k - 0.4f)) * (1 - gone), i + (int)(t * 18), px + (hand.X - px) * k + (float)Math.Sin(i * 1.7f + t * 22) * 4, y, 90 + (float)Math.Sin(i * 1.7f + t * 22) * 24);
                        }
                    }
                    FireMageCurl(o, 9, t, up + 0.08f, 0.36f, 5, 19, -160, 11, seed + 2, hand.X, hand.Y + 4);
                    FireMageMotes(o, 10, t, up + 0.1f, 1.35f, 14, 26, seed, hand.X, hand.Y - 6);
                    if (In(t, struck, up)) FxLayers.Light(o, FxRamp.Fire, 34, 0.5f + 0.3f * U(t, struck, up), px, py);
                    if (In(t, up, up + 0.4f)) FxLayers.Light(o, FxRamp.Fire, 56, 0.95f * (1 - U(t, up, up + 0.4f)), hand.X, hand.Y);
                    return 1.4f;
                }
                // 32: a spark run down the staff at the mark; what follows is there (the hit).
                case "combustion":
                {
                    var stone = FireMageHand("combustion", c, HeroArt.FireMageHold.Stone);
                    if (In(t, 0, 0.3f))
                    {
                        float u = Out(U(t, 0, 0.12f)), gone = U(t, 0.12f, 0.3f);
                        for (int i = 0; i < 6; i++)
                        {
                            float along = i * 10 * u;
                            Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Gold : FxRamp.Fire, 14, i % 2 == 0 ? 1 : 2, stone.X + dx * along, stone.Y + dy * along, (1 - gone) * (1 - 0.1f * i), face);
                        }
                    }
                    if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Gold, 21, 2, stone.X, stone.Y);
                    FireMageCurl(o, 10, t, 0.03f, 0.42f, 4, 21, 230, 14, seed, stone.X, stone.Y);
                    // The wrist turned: a small wheel of the same fire off the staff's end.
                    FireMageCurl(o, 8, t, 0.26f, 0.44f, 5, 17, -280, 12, seed + 3, stone.X, stone.Y + 6);
                    // Fire trailing from the free hand behind.
                    var free = FireMageHand("combustion", c, HeroArt.FireMageHold.Left);
                    if (In(t, 0.02f, 0.6f))
                        for (int i = 0; i < 4; i++) FireMageLick(o, (12 - 2 * i) * (1 - U(t, 0.25f, 0.6f)), i + (int)(t * 16), free.X - dx * i * 4, free.Y - dy * i * 4 + i, face + 180 - Math.Sign(dx == 0 ? 1 : dx) * 30);
                    FxLayers.Embers(o, FxRamp.Fire, 12, t, 0.03f, 36, seed, stone.X, stone.Y, 80, face);
                    FireMageMotes(o, 10, t, 0.2f, 1.05f, 16, 22, seed, stone.X, stone.Y);
                    if (t < 0.5f) FxLayers.Light(o, FxRamp.Fire, 48, 0.9f * (1 - t / 0.5f), stone.X, stone.Y);
                    return 1.08f;
                }
                // 37: driven into the floor, it goes out along the ground, winds in, and stands up as one whirl with the mage
                // in its eye.
                case "inferno":
                {
                    const float struck = 0.08f, soars = 0.24f;
                    if (t < 0.1f)
                        for (int i = 0; i < 6; i++)
                            FireMageLick(o, 15 - i * 1.5f, i + (int)(t * 24), (float)Math.Sin(i * 1.5f) * 4, 26 + i * 6 - 30 * U(t, 0.02f, 0.08f), 90);
                    FxLayers.Scorch(o, t, struck + 0.04f, 1.56f, R, seed, 0, feet);
                    FxLayers.Splits(o, FxRamp.Fire, 6, t, struck, 1.2f, R * 0.9f, seed, 0, feet);
                    if (In(t, struck, 0.8f))
                    {
                        // Three arms of fire thrown out from the staff's foot and still turning.
                        float u = U(t, struck, 0.8f), grow = Out(U(t, struck, struck + 0.2f));
                        for (int arm = 0; arm < 3; arm++)
                        for (int i = 0; i < 7; i++)
                        {
                            float k = (i + 1) / 7f;
                            if (k > grow + 0.05f) continue;
                            // Bent back from the way it turns, each tongue laid along the arm.
                            float a = arm * 120 + seed * 31 - k * 115 + 290 * u, r = k * (R - 8);
                            FireMageLick(o, (20 - 5 * k) * (1 - (float)Math.Pow(u, 3)), i + arm + (int)(t * 16), Cos(a) * r, feet + 2 + Sin(a) * r * 0.86f, a - (float)Math.Atan(k * 2) * Deg);
                        }
                    }
                    FxLayers.Shock(o, FxRamp.Fire, t, struck, R * 0.8f, 0, feet + 2, 0.36f);
                    // The whirl itself.
                    FireMageHelix(o, 24, t, soars, 1.1f, 12, 36, 84, 1.6f, 23, seed, 0, feet + 2);
                    FxLayers.Embers(o, FxRamp.Fire, 9, t, struck, R, seed);
                    FxLayers.Plumes(o, 5, t, 0.75f, R * 0.7f, seed, 0, 24);
                    FireMageMotes(o, 12, t, 0.7f, 1.58f, R * 0.7f, 34, seed);
                    if (t < 0.2f) FxLayers.Light(o, FxRamp.Fire, R * 2, 1, 0, 0, 3);
                    if (In(t, struck, 1.2f)) FxLayers.Light(o, FxRamp.Fire, R * 1.8f, 0.9f * (1 - U(t, 0.7f, 1.2f)), 0, 10);
                    return 1.6f;
                }
                case "meteor_shower": return FireMageShowerCast(c, t, o);
                case "phoenix_descent": return FireMagePhoenixCast(c, t, o);
            }
            return -1;
        }

        // ---- meteor shower ----

        // The sky over the caster: the light goes, a pillar of fire goes up and opens the clouds, they turn red round
        // the hole while the stones fall (each its own effect, the hits), and at the end the hole closes in sparks.
        static float FireMageShowerCast(in FxContext c, float t, List<FxStamp> o)
        {
            const float shot = 0.1f, opens = 0.34f, shuts = 3.5f, over = 4.3f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed;
            var stone = FireMageHand("shower", c, HeroArt.FireMageHold.Both);
            Darken(o, FxRamp.Fire, t, 0, 0.2f, shuts, 0.8f, 128, 0.72f, dx * 44, 10 + dy * 44);
            // Coiled over it, then let go upward.
            if (t < shot)
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 40 + 500 * t, r = 26 * (1 - t / shot) + 5;
                    FireMageLick(o, 11, i + (int)(t * 24), Cos(a) * r, Body + Sin(a) * r * 0.8f, a);
                }
            if (In(t, shot, 0.62f))
            {
                float u = U(t, shot, shot + 0.12f), gone = U(t, 0.4f, 0.62f);
                for (int i = 0; i < 4; i++)
                    if (u * 4 > i) Put(o, FxShape.Beam, FxRamp.Fire, Math.Max(2, (int)((11 - 2 * i) * (1 - gone))), (int)(t * 20) + i, stone.X, stone.Y + 18 + i * 32, 1 - 0.4f * gone, 90);
                for (int i = 0; i < 10; i++)
                {
                    float k = Frac(i / 10f + t * 2.2f), a = i * 100 + t * 900;
                    if (k > u) continue;
                    FireMageLick(o, (15 - 6 * k) * (1 - gone), i + (int)(t * 20), stone.X + Cos(a) * 9, stone.Y + 4 + 116 * k, 90 + Sin(a + 90) * 34, Sin(a) > 0.3f ? 0.6f : 1);
                }
            }
            FireMageCurl(o, 14, t, shot, 0.5f, 8, 38, 210, 17, seed, 0, 0);
            FxLayers.Shock(o, FxRamp.Fire, t, shot, 40, 0, -2, 0.4f, true);
            FxLayers.Embers(o, FxRamp.Fire, 10, t, shot, 40, seed, 0, Body);
            // The hole in the clouds: smoke going round, lit from inside, tongues on its rim.
            float cx = dx * 30, cy = 78 + dy * 14;
            if (In(t, opens, over))
            {
                float grown = Out(U(t, opens, opens + 0.4f)), left = 1 - U(t, shuts, over), wide = (46 + 14 * grown) * (0.4f + 0.6f * grown);
                float spread = 1 + 0.35f * U(t, shuts, over);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 22.5f + t * 34, puff = Rnd(seed, i, 414);
                    Put(o, FxShape.Plume, FxRamp.Smoke, SkillFxArt.Even((20 + 12 * puff) * (0.5f + 0.5f * grown)), left < 0.35f ? 4 : left < 0.7f ? 3 : 1 + (i & 1), cx + Cos(a) * wide * spread, cy + Sin(a) * wide * 0.34f * spread, 0.72f * left, 0);
                }
                for (int i = 0; i < 14; i++)
                {
                    float a = i * 25.7f + t * 62;
                    FireMageLick(o, (12 + 7 * Rnd(seed, i, 415)) * grown * left, i + (int)(t * 12), cx + Cos(a) * wide * 0.8f, cy + Sin(a) * wide * 0.27f, a - 70, Sin(a) > 0 ? 0.75f : 1);
                }
            }
            // Far off stones, small and dim, going by behind the near ones.
            if (In(t, opens + 0.1f, shuts))
                for (int i = 0; i < 7; i++)
                {
                    float beat = t * 1.5f + i / 7f, k = Frac(beat);
                    int turn = (int)beat * 7 + i;
                    float x = cx + (Rnd(seed, turn, 416) - 0.5f) * 170 + 30 * (1 - k), y = cy - 6 - 74 * k * k + (Rnd(seed, turn, 417) - 0.5f) * 40;
                    float alpha = 0.75f * (float)Math.Sin(Math.PI * k);
                    Put(o, FxShape.Streak, FxRamp.Fire, 14 + 2 * (i % 3), 1 + (i & 1), x, y, alpha, -112);
                    Put(o, FxShape.Dot, FxRamp.Gold, 2, 3, x - 3, y - 7, alpha);
                }
            // Cinders coming down everywhere, and the last of it.
            if (In(t, 0.5f, over))
                for (int i = 0; i < 26; i++)
                {
                    float beat = t * (0.5f + 0.2f * Rnd(seed, i, 418)) + Rnd(seed, i, 419), k = Frac(beat);
                    float x = dx * 44 + (Rnd(seed, i + 30 * (int)beat, 420) - 0.5f) * 220 + (float)Math.Sin(k * 7 + i) * 4, y = dy * 44 + 90 - 120 * k + (Rnd(seed, i + 30 * (int)beat, 421) - 0.5f) * 70;
                    Put(o, FxShape.Ember, FxRamp.Fire, 3, k < 0.6f ? 0 : 1, x, y, (1 - k) * 0.9f * U(over - t, 0, 0.6f) * U(t, 0.5f, 0.9f), -100);
                }
            if (In(t, shuts, over)) FireMageCurl(o, 14, t, shuts, over - shuts, 30, 84, 90, 15, seed + 5, cx, cy);
            if (t < 0.7f) FxLayers.Light(o, FxRamp.Fire, 74, 1 - U(t, 0.2f, 0.7f), 0, Body);
            if (In(t, opens, over)) FxLayers.Light(o, FxRamp.Fire, 96, (0.5f + 0.12f * (float)Math.Sin(t * 9)) * U(over - t, 0, 0.8f), dx * 50, dy * 50);
            return over;
        }

        // One stone of the shower. It is only known of as it lands: the tail it came down with still hangs in the air
        // over it. No two alike in size, in the side they came from, or in what they leave.
        static float FireMageStone(in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed, kind = (int)(Rnd(seed, 0, 422) * 3);
            float R = c.Radius * (kind == 0 ? 1.12f : kind == 1 ? 0.92f : 0.78f), from = 62 + 34 * Rnd(seed, 0, 423), ax = Cos(from), ay = Sin(from);
            if (t < 0.3f)
            {
                float gone = U(t, 0.02f, 0.3f);
                for (int i = 0; i < 9; i++)
                {
                    float far = (6 + i * 10) * (1 - 0.35f * gone), wave = (float)Math.Sin(i * 1.5f + t * 34) * (2 + i * 0.5f);
                    float s = R * (0.86f - 0.075f * i) * (1 - gone);
                    if (i < 3 && t < 0.1f) Put(o, FxShape.Lump, FxRamp.Fire, SkillFxArt.Even(s * 0.8f), i * 4 + ((int)(t * 30) + i & 3), ax * far, ay * far);
                    FireMageLick(o, s, i + (int)(t * 22), ax * far - ay * wave, ay * far + ax * wave, from + wave * 3, 1 - 0.07f * i);
                }
                Put(o, FxShape.Streak, FxRamp.Gold, 44, 2, ax * 30, ay * 30, 1 - gone, from + 180);
            }
            FireMageBurstAt(o, t, 0, R, kind == 1 ? 14 : 10, kind == 2 ? 6 : 9, seed, 0, 0, 1.4f);
            FxLayers.Splits(o, FxRamp.Fire, kind == 0 ? 6 : 4, t, 0.02f, 1.2f, R * 1.1f, seed);
            FxLayers.Rubble(o, FxRamp.Dust, kind == 0 ? 5 : kind == 1 ? 2 : 3, t, 0.04f, R, seed);
            FxLayers.Shock(o, FxRamp.Fire, t, 0.02f, R, 0, 0, 0.34f, true);
            // The gentler ones break up into a second, smaller burst beside the first.
            if (kind == 2)
            {
                float side = from + 100 + 160 * Rnd(seed, 0, 424);
                FireMageBurstAt(o, t, 0.13f, R * 0.55f, 6, 5, seed + 1, Cos(side) * R * 0.75f, Sin(side) * R * 0.6f, 1.2f);
            }
            FireMageStanding(o, kind == 1 ? 7 : 5, t, 0.26f, 1.4f, R * 0.7f, 13, seed);
            FxLayers.Plumes(o, 4, t, 0.2f, R, seed);
            FireMageMotes(o, 5, t, 0.4f, 1.4f, R * 0.7f, 26, seed);
            return 1.42f;
        }

        // ---- the phoenix ----

        // A bird of fire seen from above, flying some way: a hot body, a crested head, two wings of long tongues swept
        // back and beating, and a tail of three streaming plumes. open is how far its wings are out.
        static void FireMageBird(List<FxStamp> o, float t, float x, float y, float face, float scale, float open, float alpha = 1)
        {
            float fx = Cos(face), fy = Sin(face);
            (float X, float Y) At(float ahead, float side) => (x + (fx * ahead - fy * side) * scale, y + (fy * ahead + fx * side) * scale);
            int flick = (int)(t * 18);
            for (int plume = -1; plume <= 1; plume++)
                for (int i = 4; i >= 0; i--)
                {
                    float wave = (float)Math.Sin(t * 17 - i * 0.9f + plume) * (1 + i * 1.3f);
                    var at = At(-9 - i * 8.5f, plume * (3 + i * 3.2f) + wave);
                    FireMageLick(o, (17 - 2.4f * i) * scale, flick + i + plume, at.X, at.Y, face + 180 + plume * 14 + wave * 2, alpha * (1 - 0.13f * i), i == 4 ? FxRamp.Gold : FxRamp.Fire);
                }
            float beat = (float)Math.Sin(t * 15), span = open * (0.86f + 0.14f * beat);
            for (int side = -1; side <= 1; side += 2)
            {
                // The feathers, the longest near the end, then the arm over their roots.
                for (int i = 7; i >= 0; i--)
                {
                    float k = i / 7f, throwX = (6 + 34 * k) * span, back = 3 - 3 * (float)Math.Sin(k * Math.PI) * 2.6f + 9 * k * k + (1 - span) * 12 * k;
                    var at = At(4 - back, side * throwX);
                    FireMageLick(o, (12 + 15 * (float)Math.Sin(0.5f + k * 2.1f)) * scale, flick + i * 2 + side, at.X, at.Y, face + 180 - side * (8 + 52 * k * k), alpha);
                }
                for (int i = 0; i < 5; i++)
                {
                    float k = i / 4f, throwX = (4 + 31 * k) * span, back = -7.8f * (float)Math.Sin(k * Math.PI) + 9 * k * k + (1 - span) * 12 * k;
                    var at = At(5 - back, side * throwX);
                    Put(o, FxShape.Lump, i < 4 ? FxRamp.Gold : FxRamp.Fire, Math.Max(4, SkillFxArt.Even((9 - 1.2f * i) * scale)), (i < 2 ? 0 : 1) * 4 + (flick + i & 3), at.X, at.Y, alpha);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                var at = At(-6 + 7 * i, 0);
                Put(o, FxShape.Lump, i == 0 ? FxRamp.Fire : FxRamp.Gold, SkillFxArt.Even((12 - i) * scale), (i == 0 ? 1 : 0) * 4 + (flick + i & 3), at.X, at.Y, alpha);
            }
            for (int i = -1; i <= 1; i++)
            {
                var at = At(12, i * 2);
                FireMageLick(o, 9 * scale, flick + i + 1, at.X, at.Y, face + 180 + i * 42, alpha, FxRamp.Gold);
            }
            var head = At(14, 0);
            Put(o, FxShape.Lump, FxRamp.Gold, SkillFxArt.Even(8 * scale), flick & 3, head.X, head.Y, alpha);
            var bill = At(20, 0);
            Put(o, FxShape.Shard, FxRamp.Gold, SkillFxArt.Even(8 * scale), 0, bill.X, bill.Y, alpha, face);
        }

        // Out of the breast, down the whole path and back in one beat of the host's (1.2 s), the path standing in flame
        // behind it. Taken back in, it opens as wings on the mage's own shoulders; then the path burns out from its far end.
        static float FireMagePhoenixCast(in FxContext c, float t, List<FxStamp> o)
        {
            const float turns = 0.6f, home = 1.2f, over = 4.35f;
            float reach = c.Length > 1 ? c.Length : 192, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed;
            Darken(o, FxRamp.Fire, t, 0, 0.16f, 2.4f, 1.2f, 112, 0.6f, dx * 40, dy * 40);
            // The floor under the path: a long bed of coals, laid as it goes over.
            float laid = reach * U(t, 0.03f, turns);
            if (laid > 8 && t < over)
                Put(o, FxShape.Strip, FxRamp.Fire, 22, SkillFxArt.StripFrame(laid, (int)(t * 4)), dx * laid / 2, dy * laid / 2 - 3, (0.62f + 0.06f * (float)Math.Sin(t * 8)) * U(over - 0.3f - t, 0, 1.1f), face, true);
            const int fires = 15;
            for (int i = 0; i < fires; i++)
            {
                float k = (i + 0.7f) / fires, lit = turns * k + 0.03f, back = home - turns * k, ends = 4.2f - 0.95f * k;
                if (!In(t, lit, ends)) continue;
                // It leaps as the bird goes over, both ways.
                float leap = 1 + 0.9f * (1 - U(t, lit, lit + 0.3f)) + (t > back ? 0.9f * (1 - U(t, back, back + 0.35f)) : 0);
                float left = 1 - (float)Math.Pow(U(t, ends - 0.9f, ends), 2), away = (Rnd(seed, i, 425) - 0.5f) * 12;
                float x = dx * reach * k - dy * away, y = dy * reach * k + dx * away - 4;
                FireMageLick(o, (15 + 5 * Rnd(seed, i, 426)) * leap * left, i + (int)(t * 13), x, y, 90 + (float)Math.Sin(t * 5 + i) * 8);
                if ((i & 1) == 0) FireMageLick(o, 11 * leap * left, i + 2 + (int)(t * 13), x + dy * away * 1.7f, y - dx * away * 1.7f + 1, 90);
            }
            // Sparks over the path.
            if (In(t, 0.2f, over))
                for (int i = 0; i < 16; i++)
                {
                    float beat = t * 0.9f + Rnd(seed, i, 427), k = Frac(beat), along = Rnd(seed, i + 20 * (int)beat, 428);
                    if (along * turns > t) continue;
                    Put(o, FxShape.Ember, FxRamp.Fire, 3, k < 0.5f ? 0 : 1, dx * reach * along + (float)Math.Sin(k * 6 + i) * 4, dy * reach * along + 4 + 38 * k, (1 - k) * U(over - t, 0, 0.7f), 90);
                }
            // Held in the crossed arms, and out.
            if (t < 0.09f)
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45 + 700 * t, r = 22 * (1 - t / 0.1f) + 3;
                    FireMageLick(o, 11, i, Cos(a) * r, Body + Sin(a) * r, a);
                }
            FireMageCurl(o, 12, t, 0.04f, 0.46f, 8, 34, 160, 17, seed, 0, Body - 2);
            FxLayers.Embers(o, FxRamp.Fire, 10, t, 0.05f, 44, seed, 0, Body, 200, face);
            if (t < home)
            {
                float along = t < turns ? t / turns : (home - t) / turns;
                // It banks about at the far end, wings half folded, the turn as wide as it is long.
                float bank = U(t, turns - 0.09f, turns + 0.09f), turn = bank * bank * (3 - 2 * bank);
                float wide = (float)Math.Sin(Math.PI * turn) * 13, x = dx * reach * along - dy * wide, y = dy * reach * along + dx * wide + Body;
                FireMageBird(o, t, x, y, face + 180 * turn, 0.55f + 0.5f * Out(U(t, 0, 0.16f)), (0.45f + 0.55f * U(t, 0, 0.14f)) * (1 - 0.45f * (float)Math.Sin(Math.PI * turn)) * (1 - 0.5f * U(t, home - 0.08f, home)));
                FxLayers.Light(o, FxRamp.Fire, 58, 0.95f, x, y);
            }
            // Where it turned the path flares.
            if (In(t, turns - 0.02f, turns + 0.5f)) FireMageCurl(o, 10, t, turns - 0.02f, 0.46f, 6, 30, -190, 17, seed + 1, dx * reach, dy * reach);
            // Home: wings on the mage's back (behind the body), up, held, and let go in burning feathers.
            if (In(t, home - 0.02f, 2.3f))
            {
                float u = Out(U(t, home - 0.02f, home + 0.16f)), gone = U(t, 1.75f, 2.3f), beat = (float)Math.Sin((t - home) * 7) * 6 * (1 - gone);
                float x = c.AwayX, y = c.AwayY + 11;
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 9; i++)
                    {
                        float k = i / 8f;
                        float px = x + side * (5 + (30 * (float)Math.Sin(k * 1.45f)) * u), py = y + (24 * (float)Math.Sin(k * 2.2f) + beat * k * 0.5f) * u;
                        FireMageLick(o, (13 + 13 * k) * (0.4f + 0.6f * u) * (1 - gone), i + side + (int)(t * 13), px, py, 90 - side * (30 + 75 * k + beat), 1 - 0.3f * gone, FxRamp.Fire, true);
                        if (i % 2 == 0) Put(o, FxShape.Lump, FxRamp.Gold, SkillFxArt.Even((8 - 0.5f * i) * (1 - gone)), (i < 4 ? 0 : 1) * 4 + (i + (int)(t * 18) & 3), px, py, 1 - gone, 0, true);
                    }
            }
            FxLayers.Shock(o, FxRamp.Gold, t, home, 40, c.AwayX, c.AwayY, 0.42f, true);
            FireMageCurl(o, 12, t, home, 0.5f, 10, 36, 200, 15, seed + 2, c.AwayX, c.AwayY + Body - 4);
            if (In(t, home, home + 0.12f)) Put(o, FxShape.Glint, FxRamp.Gold, 25, 2, c.AwayX, c.AwayY + 14);
            if (In(t, 1.6f, 3.3f))
                for (int i = 0; i < 14; i++)
                {
                    float born = 1.6f + 0.5f * Rnd(seed, i, 429), k = (t - born) / 1.2f;
                    if (k < 0 || k >= 1) continue;
                    float x = c.AwayX + ((i & 1) == 0 ? -1 : 1) * (12 + 26 * Rnd(seed, i, 430)) + (float)Math.Sin(k * 7 + i) * 6, y = c.AwayY + 34 - 38 * k + 8 * Rnd(seed, i, 431);
                    Put(o, FxShape.Petal, FxRamp.Gold, 5, (int)(t * 7) + i & 3, x, y, 1 - k * k, i * 40 + 60 * k);
                }
            if (In(t, home, 2.3f)) FxLayers.Light(o, FxRamp.Gold, 62, 0.9f * (1 - U(t, 1.5f, 2.3f)), c.AwayX, c.AwayY + 12);
            if (In(t, 0.3f, over)) FxLayers.Light(o, FxRamp.Fire, 70, 0.55f * U(over - t, 0, 1.2f), dx * reach * 0.5f, dy * reach * 0.5f);
            return over;
        }

        // ---- where it lands ----

        static float FireMageHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "fireball":
                    FireMageBurstAt(o, t, 0, R, 9, 8, seed, soot: 1);
                    FireMageStanding(o, 3, t, 0.22f, 0.95f, R * 0.5f, 10, seed);
                    FxLayers.Plumes(o, 3, t, 0.18f, R, seed);
                    FireMageMotes(o, 4, t, 0.3f, 1, R * 0.6f, 20, seed);
                    return 1;
                // One beat of the fire that lies there; the host sends them half a second apart, and each hands over to the next.
                case "burning_ground":
                {
                    const float life = 0.86f;
                    float held = U(t, 0, 0.16f) * U(life - t, 0, 0.3f);
                    Put(o, FxShape.Wash, FxRamp.Fire, SkillFxArt.Step4(2 * R), seed & 3, 0, 0, 0.75f * held, 0, true);
                    Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 1.5f), 4 + (seed & 3), 0, 0, 0.6f * held, 0, true);
                    FireMageStanding(o, 15, t, 0, life, R * 0.92f, 17, seed, spread: 0.16f);
                    // The beat itself: a low wave from the middle to the edge.
                    FireMageCurl(o, 10, t, 0, 0.34f, 6, R, 70, 11, seed);
                    Ring(o, FxRamp.Fire, t, 0.02f, R, 1, 0.16f, 0.3f, ground: true);
                    FireMageMotes(o, 6, t, 0.1f, life, R * 0.8f, 26, seed);
                    if (t < life) FxLayers.Light(o, FxRamp.Fire, R * 1.5f, 0.55f * held);
                    return life;
                }
                // One who was already burning goes up from the inside: tongues straight out through them, all at once.
                case "ignite":
                {
                    const float r = 17;
                    if (t < 0.42f)
                    {
                        float u = U(t, 0, 0.42f);
                        for (int i = 0; i < 9; i++)
                        {
                            float a = i * 40 + seed * 23, s = ((i % 3 == 0 ? 25 : 16) + 4 * Rnd(seed, i, 432)) * (0.4f + 0.6f * U(t, 0, 0.05f)) * (1 - u * u);
                            FireMageLick(o, s, i + (int)(t * 18), Cos(a) * 8 * Out(u), Body + Sin(a) * 8 * Out(u), a);
                        }
                    }
                    FxLayers.Ball(o, FxRamp.Fire, t, 0, r * 0.7f, seed, 0, Body);
                    FxLayers.Shock(o, FxRamp.Gold, t, 0.02f, r * 1.2f, 0, Body, 0.3f);
                    FxLayers.Embers(o, FxRamp.Fire, 10, t, 0, r * 1.7f, seed, 0, Body);
                    FxLayers.Scorch(o, t, 0.04f, 0.9f, r, seed);
                    FireMageHelix(o, 7, t, 0.14f, 0.6f, 6, 11, 34, 0.8f, 14, seed);
                    FxLayers.Plumes(o, 3, t, 0.3f, r, seed, 0, 14);
                    FireMageMotes(o, 5, t, 0.3f, 1, r * 0.7f, 26, seed, 0, 8);
                    if (t < 0.4f) FxLayers.Light(o, FxRamp.Fire, 42, 0.9f * (1 - t / 0.4f), 0, Body);
                    return 1;
                }
                case "meteor":
                    FireMageBurstAt(o, t, 0, R, 14, 12, seed, soot: 1.4f);
                    FxLayers.Splits(o, FxRamp.Fire, 6, t, 0.02f, 1.2f, R * 1.05f, seed);
                    FxLayers.Rubble(o, FxRamp.Dust, 6, t, 0.05f, R, seed);
                    FxLayers.Shock(o, FxRamp.Fire, t, 0.02f, R, 0, 0, 0.38f, true);
                    FireMageStanding(o, 8, t, 0.28f, 1.4f, R * 0.75f, 15, seed);
                    FxLayers.Plumes(o, 5, t, 0.2f, R, seed);
                    FireMageMotes(o, 7, t, 0.5f, 1.42f, R * 0.7f, 30, seed);
                    return 1.44f;
                case "flame_burst":
                    // A pinwheel: three at once must not hide each other, so there is no ball.
                    for (int i = 0; t < 0.4f && i < 5; i++)
                    {
                        float u = U(t, 0, 0.4f), a = i * 72 + seed * 41 + 240 * Out(u), r = 3 + (R - 7) * Out(u);
                        FireMageLick(o, 17 * (0.5f + 0.5f * U(t, 0, 0.05f)) * (1 - u * u), i + (int)(t * 18), Cos(a) * r, Sin(a) * r, a - 40);
                    }
                    if (t < 0.12f)
                    {
                        Put(o, FxShape.Lump, FxRamp.Fire, 14, 4, 0, 0);
                        Put(o, FxShape.Glint, FxRamp.Gold, 15, 2, 0, 0);
                    }
                    Ring(o, FxRamp.Gold, t, 0.02f, R, 1, 0.1f, 0.24f);
                    FxLayers.Scorch(o, t, 0.04f, 0.8f, R * 0.8f, seed);
                    FxLayers.Embers(o, FxRamp.Fire, 7, t, 0, R * 1.3f, seed);
                    FireMageStanding(o, 2, t, 0.2f, 0.8f, R * 0.5f, 9, seed);
                    FireMageMotes(o, 4, t, 0.25f, 0.85f, R * 0.6f, 20, seed);
                    if (t < 0.3f) FxLayers.Light(o, FxRamp.Fire, 30, 0.8f * (1 - t / 0.3f));
                    return 0.86f;
                // The coat lashing out, twice a second.
                case "flame_shield":
                {
                    if (t < 0.36f)
                    {
                        float u = t / 0.36f;
                        for (int i = 0; i < 10; i++)
                        {
                            float a = i * 36 + seed * 31 + 80 * Out(u), r = R * (0.84f + 0.16f * Out(u));
                            FireMageLick(o, 11 * (float)Math.Sin(Math.PI * Math.Min(1, 0.25f + 0.75f * u)), i + (int)(t * 18), Cos(a) * r, Body - 2 + Sin(a) * r * 0.85f, a - 72);
                        }
                    }
                    FxLayers.Embers(o, FxRamp.Fire, 5, t, 0.02f, R * 1.2f, seed, 0, Body);
                    return 0.46f;
                }
                case "fire_pillar": return FireMagePillarHit(c, t, o);
                case "combustion": return FireMageCombustionHit(c, t, o);
                case "meteor_shower": return FireMageStone(c, t, o);
                // Many of these stand on the path at once: a small fire each.
                case "phoenix_descent":
                {
                    if (t < 0.5f)
                        for (int i = 0; i < 3; i++)
                        {
                            float u = t / (0.38f + 0.06f * i), a = i * 120 + seed * 47;
                            if (u < 1) FireMageLick(o, (i == 0 ? 15 : 10) * (0.5f + 0.5f * U(u, 0, 0.15f)) * (1 - u * u), i + (int)(t * 16), Cos(a) * R * 0.6f * Out(u), Sin(a) * R * 0.5f * Out(u) - 2, 90 + (i - 1) * 18);
                        }
                    FxLayers.Embers(o, FxRamp.Fire, 3, t, 0, R, seed, 0, 0, 160, 90);
                    return 0.56f;
                }
            }
            return -1;
        }

        // The pillar: the floor gives, a white hot jet stands up in it, tongues wind up round it and spread at its head;
        // it sinks to a fire on the floor before the next beat raises it again.
        static float FireMagePillarHit(in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            const float life = 0.9f;
            float up = Out(U(t, 0, 0.09f)), gone = U(t, 0.26f, 0.46f), high = 84 * up;
            FxLayers.Scorch(o, t, 0.02f, life, R * 1.15f, seed);
            FxLayers.Splits(o, FxRamp.Fire, 5, t, 0, life, R * 1.3f, seed);
            FxLayers.Shock(o, FxRamp.Fire, t, 0, R * 1.05f, 0, 0, 0.32f, true);
            if (t < 0.1f) Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(2 * R), 2, 0, 0);
            if (t < 0.46f)
            {
                int thick = (int)Math.Round(17 * (1 - gone) * (t < 0.04f ? 0.6f : 1));
                for (int i = 0; i < 3; i++)
                    if (high > i * 28) Put(o, FxShape.Beam, FxRamp.Fire, Math.Max(2, thick - 3 * i), (int)(t * 22) + i, (float)Math.Sin(t * 26 + i) * 1.2f, 13 + i * 28, 1 - 0.3f * gone, 90);
                // Its head, falling open.
                for (int i = 0; i < 7; i++)
                {
                    float a = 90 + (i - 3) * (18 + 16 * U(t, 0.05f, 0.4f));
                    FireMageLick(o, (24 - 2.5f * Math.Abs(i - 3)) * (0.4f + 0.6f * up) * (1 - gone), i + (int)(t * 18), Cos(a) * 6, high - 6 + Sin(a) * 6, a);
                }
            }
            FireMageHelix(o, 16, t, 0.02f, 0.72f, R * 0.85f, R * 0.6f, 78, 1.3f, 20, seed);
            FireMageCurl(o, 9, t, 0.02f, 0.4f, R * 0.45f, R * 1.1f, 120, 15, seed);
            FireMageStanding(o, 6, t, 0.2f, life, R * 0.75f, 16, seed);
            FxLayers.Embers(o, FxRamp.Fire, 7, t, 0.04f, R * 1.7f, seed, 0, 30, 220, 90);
            FireMageMotes(o, 6, t, 0.2f, life, R * 0.7f, 50, seed, 0, 20);
            if (t < 0.1f) FxLayers.Light(o, FxRamp.Fire, 76, 1, 0, 14, 3);
            FxLayers.Light(o, FxRamp.Fire, 62, 0.95f * (1 - 0.6f * gone) * U(life - t, 0, 0.35f), 0, 14);
            return life;
        }

        // Set off in the one who was aimed at: drawn in, burst, and then the fire leaps in arcs from there to all about,
        // each arc's end bursting in its turn.
        static float FireMageCombustionHit(in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            if (t < 0.1f)
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45 + 260 * t / 0.1f, r = 26 * (1 - t / 0.11f);
                    FireMageLick(o, 11, i + (int)(t * 24), Cos(a) * r, Body + Sin(a) * r, a);
                }
            const float bursts = 0.08f;
            FireMageBurstAt(o, t, bursts, 25, 10, 7, seed, 0, 4, 1.4f);
            Ring(o, FxRamp.Gold, t, bursts, R, 1, 0.3f, 0.46f);
            const int arcs = 7;
            for (int i = 0; i < arcs; i++)
            {
                float a = (i + 0.5f * Rnd(seed, i, 433)) / arcs * 360 + seed * 13, far = R * (0.68f + 0.18f * Rnd(seed, i, 434));
                float leaves = 0.13f + 0.03f * i, lands = leaves + 0.17f, ex = Cos(a) * far, ey = Sin(a) * far * 0.9f;
                // The leap: a head and the tongues it drags, high in the middle.
                if (In(t, leaves, lands + 0.08f))
                    for (int j = 0; j < 4; j++)
                    {
                        float k = (t - leaves - j * 0.022f) / (lands - leaves);
                        if (k < 0 || k > 1) continue;
                        float bend = (float)Math.Sin(k * Math.PI) * 9 * ((i & 1) == 0 ? 1 : -1), hop = (float)Math.Sin(k * Math.PI) * 20;
                        FireMageLick(o, 14 - 2.6f * j, i + j + (int)(t * 20), ex * k - Sin(a) * bend, ey * k + Cos(a) * bend + hop, a + 180 - (Cos(a) < 0 ? -1 : 1) * (0.5f - k) * 70);
                    }
                if (In(t, lands, lands + 0.34f))
                {
                    float u = U(t, lands, lands + 0.34f);
                    // It splashes: one tall tongue, and lower ones thrown out to its sides.
                    for (int j = 3; j >= 0; j--)
                    {
                        int side = j == 0 ? 0 : (j & 1) == 0 ? 1 : -1;
                        float lean = side * (24 + 16 * Rnd(seed, i * 4 + j, 436) + 40 * Out(u)), throwX = side * (3 + (j == 3 ? 11 : 6) * Out(u));
                        float s = (j == 0 ? 22 : j == 3 ? 9 : 12 + 4 * Rnd(seed, i * 4 + j, 437)) * (1 - u * u);
                        FireMageLick(o, s, i + j + (int)(t * 18), ex + throwX, ey - 3 + (j == 0 ? 3 * Out(u) : 0), 90 - lean);
                    }
                }
                else if (In(t, lands + 0.34f, 1.35f + 0.02f * i))
                    FireMageLick(o, 13 * (1 - U(t, lands + 0.4f, 1.35f + 0.02f * i)), i + (int)(t * 13), ex, ey - 3, 90);
                if (In(t, lands, 1.5f)) Put(o, FxShape.Scorch, FxRamp.Smoke, 20, 4 + (i & 3), ex, ey - 2, 0.7f * U(1.5f - t, 0, 0.4f), 0, true);
            }
            FireMageStanding(o, 5, t, 0.4f, 1.4f, 15, 14, seed);
            FxLayers.Plumes(o, 4, t, 0.34f, 24, seed, 0, 6);
            FireMageMotes(o, 9, t, 0.45f, 1.52f, R * 0.7f, 28, seed);
            if (In(t, 0.24f, 0.8f)) FxLayers.Light(o, FxRamp.Fire, R * 1.5f, 0.7f * (1 - U(t, 0.35f, 0.8f)));
            return 1.54f;
        }

        // ---- in flight ----

        static float FireMageShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                case "fireball":
                    // Two tongues wind about each other behind the ball.
                    for (int i = 5; i >= 0; i--)
                    {
                        float back = 5 + i * 4.2f, wave = (float)Math.Sin(t * 26 - i * 0.9f) * (2.5f + i * 0.7f);
                        FireMageLick(o, 13 - 1.5f * i, i + (int)(t * 18), -dx * back - dy * wave, -dy * back + dx * wave, face + 180 + wave * 4);
                        if (i < 4) FireMageLick(o, 9 - 1.2f * i, i + 2 + (int)(t * 18), -dx * back + dy * wave, -dy * back - dx * wave, face + 180 - wave * 4, 1, FxRamp.Gold);
                    }
                    Comet(o, FxRamp.Fire, t, seed, dx, dy, 4.5f);
                    FxLayers.Light(o, FxRamp.Fire, 24, 0.65f, 0, -6);
                    return 1;
                case "flame_burst":
                {
                    // A small wheel of three tongues, spinning as it goes.
                    for (int i = 0; i < 4; i++)
                        Put(o, FxShape.Lump, FxRamp.Fire, 8 - 2 * (i / 2), Math.Min(4, 1 + i) * 4 + ((int)(t * 25) + i & 3), -dx * (4 + i * 4.5f), -dy * (4 + i * 4.5f), 1 - 0.2f * i);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120 + t * 1100 + seed * 60;
                        FireMageLick(o, 11, i + (int)(t * 18), Cos(a) * 3, Sin(a) * 3, a - 55);
                    }
                    Put(o, FxShape.Lump, FxRamp.Gold, 6, (int)(t * 25) & 3, 0, 0);
                    for (int i = 0; i < 3; i++)
                    {
                        float k = Frac(t * 3 + i / 3f);
                        Put(o, FxShape.Ember, FxRamp.Fire, 3, k < 0.5f ? 0 : 1, -dx * (8 + 20 * k) - dy * (Rnd(seed, i, 435) - 0.5f) * 10, -dy * (8 + 20 * k) + dx * (Rnd(seed, i, 435) - 0.5f) * 10 + 3 * k, 1 - k, face);
                    }
                    FxLayers.Light(o, FxRamp.Fire, 18, 0.5f, 0, -6);
                    return 1;
                }
                case "meteor":
                {
                    // Coming down out of the dark onto the place its flight ends, over a shadow that grows. Only the picture
                    // falls: the host's projectile goes along the floor, and the shadow is where it is.
                    float p = c.Span > 0 ? Math.Min(1, t / c.Span) : 1, fall = (1 - p) * (1 - p), high = 6 + 78 * fall, back = 34 * fall;
                    float rate = c.Span > 0 ? 2 * (1 - p) / c.Span : 0, pace = c.Span > 0 ? c.Length / c.Span : 1;
                    float vx = dx * (pace + 34 * rate), vy = dy * (pace + 34 * rate) - 78 * rate, speed = (float)Math.Sqrt(vx * vx + vy * vy);
                    if (speed < 0.01f) (vx, vy, speed) = (dx, dy, 1);
                    vx /= speed;
                    vy /= speed;
                    float x = -dx * back, y = high - dy * back, way = (float)Math.Atan2(-vy, -vx) * Deg;
                    Put(o, FxShape.Shadow, FxRamp.Smoke, SkillFxArt.Even(8 + 12 * p), 0, 0, -3, 0.6f + 0.4f * p, 0, true);
                    FxLayers.Light(o, FxRamp.Fire, 24 + 30 * p, 0.35f + 0.55f * p, 0, -3);
                    if (c.Mark > 0)
                        Put(o, FxShape.Broken, FxRamp.Gold, SkillFxArt.Even(2 * c.Mark), SkillFxArt.BrokenFrame(1, 8, (int)(t * 5)), c.MarkX, c.MarkY, MarkAlpha(p), 0, true);
                    for (int i = 0; i < 4; i++)
                    {
                        float k = Frac(t * 3 + i / 4f), far = 26 + k * 30;
                        Put(o, FxShape.Plume, FxRamp.Smoke, 8 + 2 * (int)(k * 4), Math.Min(5, 1 + (int)(k * 5)), x - vx * far, y - vy * far + k * 6, 0.75f * (1 - k));
                    }
                    for (int i = 6; i >= 0; i--)
                    {
                        float far = 7 + i * 6, wave = (float)Math.Sin(t * 24 - i * 0.8f) * (3 + i);
                        FireMageLick(o, 22 - 2.2f * i, i + (int)(t * 18), x - vx * far - vy * wave, y - vy * far + vx * wave, way + wave * 2.5f);
                    }
                    Comet(o, FxRamp.Fire, t, seed, vx, vy, 8, x, y, true);
                    // White-hot at the nose, and flame wrapped back over its face from there.
                    Put(o, FxShape.Lump, FxRamp.Fire, 18, 8 + ((int)(t * 25) & 3), x, y);
                    for (int i = 0; i < 5; i++)
                    {
                        int side = i == 4 ? 0 : (i & 1) == 0 ? 1 : -1;
                        float wide = side * (i < 2 ? 7 : 3.5f), far = i < 2 ? 1 : i < 4 ? 4 : 7;
                        FireMageLick(o, i < 2 ? 15 : 18, i + (int)(t * 20), x + vx * far - vy * wide, y + vy * far + vx * wide, way - side * 9);
                    }
                    Put(o, FxShape.Lump, FxRamp.Gold, 8, (int)(t * 25) & 3, x + vx * 4, y + vy * 4);
                    return 1;
                }
            }
            return -1;
        }

        // ---- while it lasts ----

        static float FireMageLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            switch (skill)
            {
                // The staff alight: a tongue on its stone, hot at the root, a spark now and then.
                case "flame_brand":
                {
                    var stone = FireMageHand("rest", c, HeroArt.FireMageHold.Stone);
                    FireMageLick(o, 11, (int)(t * 11), stone.X, stone.Y, 90 + 7 * (float)Math.Sin(t * 5));
                    FireMageLick(o, 6, (int)(t * 11) + 2, stone.X, stone.Y, 90, 1, FxRamp.Gold);
                    for (int i = 0; i < 2; i++)
                    {
                        float k = Frac(t * 0.9f + i * 0.5f);
                        Put(o, FxShape.Ember, FxRamp.Fire, 2, k < 0.5f ? 0 : 1, stone.X + (float)Math.Sin(k * 6 + i * 2) * 3, stone.Y + 4 + 14 * k, 1 - k, 90);
                    }
                    FxLayers.Light(o, FxRamp.Fire, 26, 0.45f + 0.08f * (float)Math.Sin(t * 13), stone.X, stone.Y);
                    return 1;
                }
                // Two streams of fire chasing each other round the body, each a head and the tail it drags, passing behind it.
                case "flame_shield":
                {
                    for (int stream = 0; stream < 2; stream++)
                        for (int i = 4; i >= 0; i--)
                        {
                            float a = stream * 180 + t * 230 - i * 25, depth = Sin(a), high = 9 + 3 * Sin(t * 170 + stream * 180 - i * 20);
                            float way = (float)Math.Atan2(-Cos(a) * 0.45f, depth) * Deg;
                            FireMageLick(o, 14 - 2 * i, i + (int)(t * 13), Cos(a) * 17, high + depth * 8, way, 1, FxRamp.Fire, depth > 0.15f);
                        }
                    for (int i = 0; i < 4; i++)
                    {
                        float k = Frac(t * 0.8f + i / 4f), a = i * 90 + 40 * (int)(t * 0.8f + i / 4f);
                        Put(o, FxShape.Ember, FxRamp.Fire, 3, k < 0.5f ? 0 : 1, Cos(a) * 15, 6 + Sin(a) * 6 + 22 * k, 1 - k, 90);
                    }
                    FxLayers.Light(o, FxRamp.Fire, 34, 0.5f + 0.08f * (float)Math.Sin(t * 11), 0, Body);
                    return 1;
                }
            }
            return -1;
        }
    }
}
