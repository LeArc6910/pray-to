using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The fire mage's great layer (Docs/PlayerMotion.md 5), laid under everything in SkillFx.New.FireMage.cs: towers and
    // whirls and rings of fire taller and wider than who calls them, the burning stone out of the sky, and the firebird. It
    // gathers inward, bursts, and burns on. The covering pieces lie on the floor, behind bodies; what comes over
    // them stands above their heads or has gaps.
    static partial class SkillFx
    {
        static int FireMageTick(float t) => (int)(t * 13);

        // ---- the class's great pieces ----

        // One great shape. shade darkens it, so that what lies behind bodies is not brighter than they are.
        static void FireMageShape(List<FxStamp> o, FxRamp ramp, int kind, int variant, int spent, float size, float x, float y, float alpha, float turn = 0, bool ground = true, uint shade = 0xFFFFFF)
        {
            if (alpha <= 0.02f || size < 8) return;
            Put(o, FxShape.OfFireMage, ramp, SkillFxArt.Wide(size), SkillFxArt.FireFrame(kind, variant, spent), x, y, Math.Min(1, alpha), turn, ground);
            if (shade == 0xFFFFFF) return;
            var last = o[o.Count - 1];
            last.Tint = shade;
            o[o.Count - 1] = last;
        }

        // Fire standing up out of the floor at (x, y): it leaps past its height, burns there, and goes in scraps. Turn swings
        // it round its foot: 0 straight up, else its foot leads where (turn - 90) points.
        static void FireMageTower(List<FxStamp> o, float t, float from, float until, float x, float y, float height, int seed, bool ground = true, float turn = 0, float alpha = 1, FxRamp ramp = FxRamp.Fire, uint shade = 0xFFFFFF)
        {
            if (!In(t, from, until)) return;
            float age = t - from, u = age / (until - from), tall = height * (0.35f + 0.65f * Out(U(age, 0, 0.1f)));
            int spent = u < 0.55f ? 0 : u < 0.72f ? 1 : u < 0.87f ? 2 : 3, size = SkillFxArt.Wide(tall);
            // What is going rises off its foot.
            float off = size / 2f + 10 * U(u, 0.6f, 1);
            FireMageShape(o, ramp, SkillFxArt.FireTower, seed + FireMageTick(t), spent, size, x - Sin(turn) * off, y + Cos(turn) * off, alpha, turn, ground, shade);
        }

        // Fire turning on the floor: it opens as it turns, then comes apart. A start over 1 draws it in instead.
        static void FireMageWhirl(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float size, float x, float y, int seed, float spin = 300, float start = 0.35f, float alpha = 1, uint shade = 0xFFFFFF)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int spent = start > 1 || u < 0.4f ? 0 : u < 0.6f ? 1 : u < 0.8f ? 2 : 3;
            FireMageShape(o, ramp, SkillFxArt.FireWhirl, seed, spent, size * (start + (1 - start) * Out(U(u, 0, start > 1 ? 1 : 0.5f))), x, y, alpha * (u < 0.6f || start > 1 ? 1 : 1.6f - u), seed * 37 + spin * (t - from) * (1 - 0.4f * u), true, shade);
        }

        // A ring of tongues opening to its reach.
        static void FireMageRing(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x, float y, int seed, bool ground = true, float start = 0.25f, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int spent = u < 0.4f ? 0 : u < 0.6f ? 1 : u < 0.8f ? 2 : 3;
            FireMageShape(o, ramp, SkillFxArt.FireRing, seed + FireMageTick(t), spent, 2 * R * (start + (1 - start) * Out(U(u, 0, 0.7f))), x, y, alpha * (u < 0.7f ? 1 : 1.7f - u), 0, ground);
        }

        // A burst: light on the floor, fire turning out of it, the flash, bits thrown.
        static void FireMageBlow(List<FxStamp> o, float t, float from, float x, float y, float size, int seed, float life = 0.8f)
        {
            if (t < from) return;
            Aura(o, FxRamp.Fire, size * 1.5f, x, y, 0.95f * (1 - U(t, from + 0.12f, from + life * 0.8f)), true, true);
            FireMageWhirl(o, FxRamp.Fire, t, from, life, size * 1.1f, x, y, seed);
            Flare(o, FxRamp.Fire, t, from, 0.26f, size * 0.8f, x, y, seed);
            Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, from + 0.03f, 0.42f, size * 1.15f, x, y, seed);
        }

        // A bank of smoke with fire behind it while lit.
        static void FireMageBank(List<FxStamp> o, float x, float y, float width, int variant, int worn, bool lit, float alpha, bool ground = true)
        {
            if (alpha <= 0.02f) return;
            Bank(o, lit ? FxRamp.Fire : FxRamp.Smoke, width, x, y, variant, worn, alpha, ground, lit);
            var last = o[o.Count - 1];
            last.Tint = lit ? 0xC89090u : 0xA8807Cu;
            o[o.Count - 1] = last;
        }

        // A firebird, its middle at (x, y), its wings as SkillFxArt.FireWing counts them.
        static void FireMageGreatBird(List<FxStamp> o, int kind, float wing, int spent, float size, float x, float y, float alpha, float turn = 0, bool ground = true, uint shade = 0xFFFFFF)
        {
            if (alpha <= 0.02f) return;
            // The widest go by every other hold: they are large pictures to keep, and only ever beat fast.
            int step = size < 224 ? (int)(wing + 0.5f) : 2 * (int)(wing / 2 + 0.5f);
            Put(o, FxShape.OfFireMage, FxRamp.Fire, SkillFxArt.Wide(size), SkillFxArt.FireWing(kind, step, spent), x, y, Math.Min(1, alpha), turn, ground);
            var last = o[o.Count - 1];
            last.Tint = shade;
            o[o.Count - 1] = last;
        }

        // From one hold of the wings to another between two moments, quick at first.
        static float FireMageWing(float t, float from, float until, float a, float b) => a + (b - a) * Out(U(t, from, until));

        // A feather coming off it at (x, y), alight, swinging as it falls.
        static void FireMageShed(List<FxStamp> o, float t, float born, float life, float x, float y, float size, int i, float fall = 40)
        {
            float k = (t - born) / life;
            if (k < 0 || k >= 1) return;
            FireMageShape(o, (i & 1) == 0 ? FxRamp.Gold : FxRamp.Fire, SkillFxArt.FireFeather, i, k < 0.6f ? 0 : k < 0.8f ? 1 : 2, size, x + 9 * (float)Math.Sin(k * 6 + i), y + 10 * Out(U(k, 0, 0.3f)) - fall * k, 1, 90 * (float)Math.Sin(k * 6 + i) + i * 50, false);
        }

        // The stone at (x, y), its rock there; way is where it has come from.
        static void FireMageGreatStone(List<FxStamp> o, float t, float x, float y, float width, int spent, float alpha, float way = 90, bool ground = false, uint shade = 0xFFFFFF)
        {
            int size = SkillFxArt.Wide(width);
            float back = size * 0.34f;
            FireMageShape(o, FxRamp.Fire, SkillFxArt.FireStone, FireMageTick(t), spent, size, x + Cos(way) * back, y + Sin(way) * back, alpha, way - 90, ground, shade);
        }

        // ---- a skill's great layer ----

        static void FireMageGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), way = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "fireball":
                {
                    var hand = FireMageHand("fireball", c, HeroArt.FireMageHold.Left);
                    Aura(o, FxRamp.Fire, 160, 0, 0, 0.9f * U(t, 0, 0.04f) * (1 - U(t, 0.12f, 0.55f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0.05f, 0.5f, 96, 0, 0, seed);
                    FireMageTower(o, t, 0.05f, 0.34f, hand.X + dx * 62, hand.Y + dy * 62, 72, seed, false, way + 90);
                    FireMageRing(o, FxRamp.Gold, t, 0.05f, 0.3f, 44, hand.X + dx * 6, hand.Y + dy * 6, seed, false);
                    Flare(o, FxRamp.Fire, t, 0.05f, 0.22f, 80, hand.X + dx * 6, hand.Y + dy * 6, seed);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, 0.06f, 0.4f, 104, hand.X + dx * 20, hand.Y + dy * 20, seed);
                    break;
                }
                case "flame_brand":
                {
                    const float lit = 0.18f;
                    Aura(o, FxRamp.Fire, 160, 0, 0, 0.9f * U(t, 0, lit) * (1 - U(t, 0.45f, 0.9f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0, lit, 40, 0, 0, seed, 500, 2.6f, 0.8f);
                    FireMageWhirl(o, FxRamp.Fire, t, lit, 0.6f, 104, 0, 0, seed);
                    FireMageTower(o, t, lit, 0.78f, 0, -2, 112, seed);
                    FireMageRing(o, FxRamp.Gold, t, lit, 0.36f, 46, 0, 0, seed);
                    var top = FireMageHand("brand", c, HeroArt.FireMageHold.Stone);
                    Flare(o, FxRamp.Gold, t, lit, 0.24f, 72, top.X, top.Y, seed);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.2f, 0.94f, 88, 40, 0, 16, 1, 0.5f);
                    break;
                }
                case "fire_ring":
                {
                    float r = Math.Max(40, R);
                    Aura(o, FxRamp.Fire, 3.2f * r, 0, 0, 0.95f * U(t, 0, 0.04f) * (1 - U(t, 0.2f, 0.7f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0.02f, 0.66f, 2.1f * r, 0, 0, seed);
                    FireMageRing(o, FxRamp.Fire, t, 0.03f, 0.55f, r * 1.12f, 0, 0, seed);
                    FireMageRing(o, FxRamp.Gold, t, 0.12f, 0.4f, r * 0.8f, 0, 0, seed + 1);
                    Flare(o, FxRamp.Fire, t, 0.02f, 0.22f, 88, 0, 0, seed, 1, true);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, 0.05f, 0.42f, 2.8f * r, 0, 0, seed);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.3f, 0.98f, 104, 30, 0, 10, 0.9f, 0.6f);
                    break;
                }
                case "burning_ground":
                {
                    var low = FireMageHand("ground", c, HeroArt.FireMageHold.Left);
                    Aura(o, FxRamp.Fire, 160, dx * 16, dy * 16, 0.9f * U(t, 0, 0.08f) * (1 - U(t, 0.2f, 0.7f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0.06f, 0.6f, 104, dx * 14, dy * 14, seed);
                    for (int i = 0; i < 3; i++) FireMageTower(o, t, 0.08f + 0.06f * i, 0.46f + 0.07f * i, dx * (22 + 20 * i), dy * (20 + 18 * i) - 2, 48 + 16 * i, seed + i);
                    FireMageRing(o, FxRamp.Gold, t, 0.08f, 0.36f, 46, low.X, low.Y - 4, seed);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, 0.09f, 0.4f, 112, dx * 26, dy * 26, seed);
                    break;
                }
                case "ignite":
                {
                    const float open = 0.05f;
                    float r = Math.Max(56, R);
                    Night(o, FxRamp.Fire, t, 0, 0.05f, 0.42f, 0.5f, 0.4f);
                    FireMageWhirl(o, FxRamp.Fire, t, open, 0.8f, 1.7f * r, 0, 0, seed, 420);
                    FireMageRing(o, FxRamp.Fire, t, open, 0.5f, r * 1.1f, 0, 0, seed);
                    FireMageRing(o, FxRamp.Gold, t, open + 0.12f, 0.46f, r * 0.72f, 0, 0, seed + 1);
                    Surge(o, FxRamp.Fire, t, open, 0.5f, r * 1.2f);
                    Roller(o, FxRamp.Smoke, 8, t, open + 0.06f, 0.75f, 16, r, 48, seed, 0, 0, 0.7f);
                    FireMageTower(o, t, open, 0.62f, 0, -2, 128, seed);
                    Flare(o, FxRamp.Fire, t, open, 0.24f, 112, 0, 0, seed, 1, true);
                    Quake(o, t, open, 0.18f);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, open + 0.03f, 0.5f, 208, 0, 0, seed);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.2f, 1.06f, 176, 40, 0, 10, 1, 0.6f);
                    break;
                }
                case "meteor":
                {
                    const float down = 0.11f;
                    Night(o, FxRamp.Fire, t, 0, 0.1f, 0.62f, 0.34f, 0.42f);
                    Aura(o, FxRamp.Fire, 160, 0, 0, U(t, 0, 0.1f) * (1 - U(t, down, 0.24f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0, down, 48, 0, 0, seed, 600, 2.8f, 0.9f);
                    FireMageRing(o, FxRamp.Gold, t, down, 0.42f, 72, 0, 0, seed);
                    // The clouds it is called out of.
                    for (int i = 0; i < 4; i++)
                        FireMageBank(o, dx * 24 + (i - 1.5f) * 66, 66 + 8 * (i & 1), 112, i + seed, (int)(3.9f * U(t, 0.5f, 0.96f)), In(t, down, 0.5f), 0.85f * U(t, 0, 0.14f) * (1 - U(t, 0.7f, 0.96f)));
                    Quake(o, t, down, 0.15f);
                    break;
                }
                case "flame_burst":
                {
                    Night(o, FxRamp.Fire, t, 0, 0.05f, 0.4f, 0.36f, 0.38f);
                    Tide(o, FxRamp.Fire, t, 0.06f, 0.3f, 0.3f);
                    Aura(o, FxRamp.Fire, 208, dx * 20, dy * 20, U(t, 0, 0.04f) * (1 - U(t, 0.2f, 0.7f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0.03f, 0.66f, 144, dx * 8, dy * 8, seed, 420);
                    for (int i = -1; i <= 1; i++)
                    {
                        float a = way + i * 24;
                        FireMageTower(o, t, 0.02f + 0.025f * (i + 1), 0.42f + 0.025f * (i + 1), Cos(a) * 118, Sin(a) * 118 + Body, 112, seed + i, i == 0, a + 90);
                    }
                    FireMageRing(o, FxRamp.Gold, t, 0.04f, 0.4f, 60, dx * 12, dy * 12, seed);
                    Flare(o, FxRamp.Fire, t, 0.03f, 0.24f, 112, dx * 16, dy * 16 + Body, seed);
                    Quake(o, t, 0.04f, 0.15f);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, 0.05f, 0.45f, 192, dx * 44, dy * 44, seed);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.34f, 0.8f, 144, 30, dx * 40, dy * 40 + 8, 0.9f, 0.6f);
                    break;
                }
                case "flame_shield":
                {
                    // Wings come up round them and shut: the bird itself, half its size, behind their back.
                    const float shut = 0.24f, thrown = 0.52f;
                    float ax = c.AwayX, ay = c.AwayY;
                    Night(o, FxRamp.Fire, t, 0, 0.1f, 0.76f, 0.4f, 0.44f);
                    Aura(o, FxRamp.Fire, 224, ax, ay, U(t, 0, 0.12f) * (1 - U(t, 0.6f, 1.05f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0, shut, 64, ax, ay, seed, 500, 3f, 0.9f);
                    float up = Out(U(t, 0.02f, shut));
                    // It rises with its wings high, shuts them round the mage, and throws them open.
                    float wing = t < shut - 0.06f ? FireMageWing(t, 0.02f, shut - 0.06f, 8, 0) : t < thrown ? FireMageWing(t, shut - 0.06f, shut + 0.1f, 0, 15) : t < thrown + 0.16f ? FireMageWing(t, thrown, thrown + 0.14f, 15, 0) : 4 * U(t, thrown + 0.16f, thrown + 0.4f);
                    int spent = t < thrown + 0.26f ? 0 : 1 + (int)(2.9f * U(t, thrown + 0.26f, 1.1f));
                    bool hot = In(t, shut, shut + 0.08f) || In(t, thrown, thrown + 0.14f);
                    for (int i = 0; i < 6; i++) FireMageShed(o, t, thrown + 0.04f + 0.03f * i, 0.5f, ax + ((i & 1) == 0 ? -1 : 1) * (26 + 11 * i), ay + 34 + 14 * Rnd(seed, i, 441), 16, i, 34);
                    FireMageRing(o, FxRamp.Gold, t, shut, 0.4f, 52, ax, ay, seed);
                    Surge(o, FxRamp.Fire, t, shut, 0.4f, 84, ax, ay);
                    FireMageRing(o, FxRamp.Fire, t, thrown, 0.54f, 100, ax, ay, seed + 1);
                    FireMageWhirl(o, FxRamp.Fire, t, thrown, 0.56f, 192, ax, ay, seed + 1);
                    FireMageRing(o, FxRamp.Gold, t, thrown + 0.08f, 0.44f, 64, ax, ay, seed + 2);
                    Flare(o, FxRamp.Fire, t, thrown, 0.26f, 128, ax, ay + 20, seed, 1, true);
                    // Over the whirl it lets go.
                    if (In(t, 0.02f, 1.1f)) FireMageGreatBird(o, SkillFxArt.FireBird, wing, spent, 176, ax, ay + 4 + 14 * up + 6 * U(t, thrown, 1.1f), 1, 0, true, hot ? 0xFFFFFFu : 0xE4CCB0u);
                    Blaze(o, FxRamp.Gold, t, thrown, 0.16f, 2);
                    Quake(o, t, shut, 0.15f);
                    Quake(o, t, thrown, 0.2f);
                    Roller(o, FxRamp.Smoke, 7, t, thrown + 0.04f, 0.54f, 20, 90, 48, seed, ax, ay, 0.7f);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, thrown + 0.02f, 0.5f, 208, ax, ay + 8, seed);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.2f, 1.1f, 176, 50, ax, ay + 14, 1, 0.6f);
                    break;
                }
                case "fire_pillar":
                {
                    const float struck = 0.07f, up = 0.57f;
                    float ex = dx * 70, ey = dy * 70;
                    Night(o, FxRamp.Fire, t, 0, 0.08f, 1f, 0.36f, 0.46f);
                    FireMageBlow(o, t, struck, 0, 0, 104, seed, 0.6f);
                    FireMageRing(o, FxRamp.Fire, t, struck, 0.4f, 56, 0, 0, seed);
                    Quake(o, t, struck, 0.15f);
                    // It runs to where it will stand, a taller fire each step.
                    for (int i = 0; i < 4; i++)
                    {
                        float k = (i + 1) / 5f, at = struck + 0.05f + (up - struck - 0.1f) * k;
                        FireMageTower(o, t, at, at + 0.36f, ex * k, ey * k - 2, 40 + 16 * i, seed + i);
                    }
                    FireMageWhirl(o, FxRamp.Fire, t, 0.3f, up - 0.3f, 56, ex, ey, seed, 600, 2.8f, 0.9f);
                    Tide(o, FxRamp.Fire, t, up, 0.4f, 0.34f);
                    Blaze(o, FxRamp.Fire, t, up, 0.18f);
                    Quake(o, t, up, 0.25f, 0.12f);
                    Surge(o, FxRamp.Fire, t, up, 0.55f, 120, ex, ey);
                    FireMageRing(o, FxRamp.Fire, t, up, 0.6f, 100, ex, ey, seed + 1);
                    FireMageRing(o, FxRamp.Gold, t, up + 0.06f, 0.5f, 80, ex, ey, seed + 2);
                    Flare(o, FxRamp.Gold, t, up, 0.3f, 128, ex, ey, seed);
                    Roller(o, FxRamp.Smoke, 8, t, up + 0.05f, 0.75f, 20, 100, 56, seed, ex, ey, 0.75f);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, up + 0.02f, 0.5f, 224, ex, ey, seed);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, up, 1.38f, 192, 60, ex, ey + 20, 1, 0.6f);
                    break;
                }
                case "combustion":
                {
                    const float wheel = 0.26f;
                    var stone = FireMageHand("combustion", c, HeroArt.FireMageHold.Stone);
                    Night(o, FxRamp.Fire, t, 0, 0.08f, 0.62f, 0.44f, 0.48f);
                    Aura(o, FxRamp.Fire, 224, 0, 0, U(t, 0, 0.08f) * (1 - U(t, 0.5f, 1)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0, wheel, 72, 0, 0, seed, 700, 3f, 0.95f);
                    FireMageTower(o, t, 0.03f, 0.4f, stone.X, stone.Y - 14, 96, seed);
                    Blaze(o, FxRamp.Fire, t, wheel, 0.18f);
                    Quake(o, t, wheel, 0.22f, 0.1f);
                    FireMageWhirl(o, FxRamp.Fire, t, wheel, 0.8f, 224, 0, 0, seed + 1, 520);
                    FireMageRing(o, FxRamp.Fire, t, wheel, 0.5f, 100, 0, 0, seed);
                    FireMageRing(o, FxRamp.Gold, t, wheel + 0.12f, 0.44f, 66, 0, 0, seed + 1);
                    FireMageTower(o, t, wheel, 0.86f, 0, -2, 160, seed + 1);
                    Roller(o, FxRamp.Smoke, 5, t, wheel + 0.06f, 0.7f, 20, 100, 56, seed, 0, 0, 0.7f);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, wheel + 0.02f, 0.5f, 240, 0, 0, seed);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.2f, 1.06f, 192, 46, 0, 14, 1, 0.6f);
                    break;
                }
                case "inferno":
                {
                    const float struck = 0.08f, soars = 0.24f, bursts = 0.9f;
                    float r = Math.Max(72, R), breath = U(t, bursts - 0.12f, bursts - 0.03f) * (1 - U(t, bursts, bursts + 0.03f));
                    Night(o, FxRamp.Fire, t, 0, 0.06f, 1.12f, 0.46f, 0.54f);
                    Aura(o, FxRamp.Fire, 3.4f * r, 0, 0, U(t, 0, struck) * (1 - U(t, 1.05f, 1.55f)) * (1 - 0.6f * breath), true, true);
                    FireMageBlow(o, t, struck, 0, 0, 144, seed, 0.5f);
                    Blaze(o, FxRamp.Fire, t, struck, 0.16f);
                    Quake(o, t, struck, 0.2f, 0.1f);
                    // The floor is one wheel of fire, faster and faster, and towers go round on it.
                    if (In(t, soars - 0.1f, bursts))
                    {
                        float open = Out(U(t, soars - 0.1f, soars + 0.3f)), spin = 260 * (t - soars) + 260 * (t - soars) * (t - soars);
                        FireMageShape(o, FxRamp.Fire, SkillFxArt.FireWhirl, seed, 0, 2.6f * r * (0.3f + 0.7f * open) * (1 - 0.35f * breath), 0, 0, 1, spin, true, 0xE0C4A8);
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 60 + spin * 0.6f + 20, far = r * (0.4f + 0.5f * open) * (1 - 0.5f * breath);
                            FireMageTower(o, t, soars + 0.03f * i, bursts + 0.3f, Cos(a) * far, Sin(a) * far * 0.72f - 6, 72 + 24 * (i & 1), seed + i, Sin(a) > -0.2f || (i & 1) == 0);
                        }
                    }
                    FireMageTower(o, t, soars, bursts, 0, 0, 176, seed + 1, true, 0, 1, FxRamp.Fire, 0xE0C4A8);
                    FireMageRing(o, FxRamp.Fire, t, soars, 0.5f, r * 1.1f, 0, 0, seed);
                    // Drawn in, and let go.
                    Tide(o, FxRamp.Fire, t, bursts, 0.5f, 0.42f);
                    Blaze(o, FxRamp.Fire, t, bursts, 0.24f);
                    Quake(o, t, bursts, 0.25f, 0.16f);
                    FireMageTower(o, t, bursts, 1.5f, 0, -4, 208, seed + 2);
                    FireMageWhirl(o, FxRamp.Fire, t, bursts, 0.68f, 320, 0, 0, seed + 2, 420, 0.5f);
                    FireMageRing(o, FxRamp.Fire, t, bursts, 0.6f, 150, 0, 0, seed + 1);
                    FireMageRing(o, FxRamp.Gold, t, bursts + 0.1f, 0.5f, 104, 0, 0, seed + 2);
                    Flare(o, FxRamp.Fire, t, bursts, 0.3f, 224, 0, 0, seed, 1, true);
                    Roller(o, FxRamp.Smoke, 9, t, bursts + 0.05f, 0.64f, 30, 140, 72, seed, 0, 0, 0.75f);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, bursts + 0.02f, 0.55f, 320, 0, 0, seed);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.24f, 1.58f, 256, 60, 0, 16, 1, 0.6f);
                    break;
                }
                case "meteor_shower": FireMageShowerGrand(c, t, o); break;
                case "phoenix_descent": FireMagePhoenixGrand(c, t, o); break;
            }
        }

        // The sky comes down. The screen goes dark and what fire there is is drawn in; a tower goes up from the staff and the clouds
        // it goes into catch; behind them hangs a stone as wide as a house, lower and brighter with every beat, while the smaller
        // ones fall before it (the host's twelve, and others far off). Everything goes dark a moment. Then that one falls.
        static void FireMageShowerGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Shot = 0.1f, Opens = 0.36f, Hush = 2.78f, Falls = 2.92f, Last = 3.08f, End = 4.2f;
            float cx = (float)Math.Cos(c.Dir) * 40, cy = (float)Math.Sin(c.Dir) * 34;
            int seed = c.Seed, tick = FireMageTick(t), beat = (int)Math.Floor((t - Opens) / 0.55f);
            float since = t - Opens - beat * 0.55f, grown = U(t, Opens, Hush), hush = U(t, Hush - 0.06f, Hush) * (1 - U(t, Last, Last + 0.03f));
            Night(o, FxRamp.Fire, t, 0, 0.12f, 3.5f, 0.7f, 0.74f);
            // The sky's red, breathing with the beats, gone at the hush.
            Tide(o, FxRamp.Fire, t, Shot, 0.4f, 0.36f);
            if (t < Hush) Tide(o, FxRamp.Fire, t, Opens + beat * 0.55f, 0.6f, t < Opens ? 0 : 0.3f + 0.16f * grown);
            Tide(o, FxRamp.Fire, t, Last, 0.88f, 0.75f);

            // The great stone, behind everything.
            float loom = 92 - 26 * grown, wide = 120 + 72 * grown;
            if (In(t, Opens, Falls))
            {
                float near = since < 0.12f ? 1 : 0;
                Aura(o, FxRamp.Fire, wide * 2, cx * 0.5f, loom - 6, (0.6f + 0.4f * grown) * (1 - 0.8f * hush), true);
                FireMageGreatStone(o, t, cx * 0.5f, loom + 26 * (1 - Out(U(t, Opens, Opens + 0.4f))) - 2 * near, wide, 0, U(t, Opens, Opens + 0.2f), 90, true, hush > 0.5f ? 0x806058u : near > 0 ? 0xF0D8C0u : 0xC8A488u);
            }
            if (In(t, Falls, Last))
            {
                float p = U(t, Falls, Last), y = loom + (cy + 26 - loom) * p * p;
                FireMageGreatStone(o, t, cx * 0.5f + cx * 0.5f * p, y + 14, 208, 0, 1, 90, false);
            }

            // Clouds all along the top, and a few low at the sides; lit in turn by each beat.
            float open = Out(U(t, 0.06f, Opens + 0.2f)), blown = Out(U(t, Last, End));
            for (int i = 0; i < 9; i++)
            {
                float side = i - 4, x = cx * 0.4f + side * 46 * (0.6f + 0.4f * open) + side * 26 * blown + 7 * (float)Math.Sin(t * 1.2f + i * 1.7f), y = 98 + 6 * (i % 3) - 7f * Math.Abs(side) + 18 * blown;
                bool lit = hush < 0.5f && (In(t, Shot + 0.08f, Opens + 0.1f) || t > Opens && t < Hush && (beat + i) % 3 == 0 && since < 0.3f || In(t, Last, Last + 0.3f));
                FireMageBank(o, x, y, 144, i + seed, (int)(3.9f * U(t, Last + 0.2f, End)), lit, U(t, 0.02f, 0.2f) * (1 - 0.6f * U(t, Last + 0.3f, End)));
            }

            // Gathered, and sent up.
            FireMageWhirl(o, FxRamp.Fire, t, 0, Shot, 80, 0, 0, seed, 700, 3.4f, 0.9f);
            FireMageTower(o, t, Shot, 0.72f, 0, 0, 224, seed);
            FireMageBlow(o, t, Shot, 0, 0, 176, seed, 0.6f);
            FireMageRing(o, FxRamp.Fire, t, Shot, 0.46f, 110, 0, 0, seed);
            Blaze(o, FxRamp.Fire, t, Shot, 0.2f);
            Quake(o, t, Shot, 0.35f, 0.12f);

            // The far ones: twelve or so, no two of a size, each with its ring where it goes in.
            for (int i = 0; i < 11; i++)
            {
                float lands = 0.75f + 0.19f * i, x = cx + (((i * 5) % 11) / 10f - 0.5f) * 300, y = cy - 70 + 150 * Rnd(seed, i, 440), size = 32 + 40 * Rnd(seed, i, 441) + 14 * grown;
                if (In(t, lands - 0.34f, lands))
                {
                    float p = (t - lands + 0.34f) / 0.34f, far = 190 * (1 - p * p);
                    FireMageGreatStone(o, t, x + Cos(74) * far, y + Sin(74) * far, size, 0, 1, 74, true, 0xD8B498);
                }
                if (In(t, lands, lands + 0.55f))
                {
                    FireMageRing(o, FxRamp.Fire, t, lands, 0.5f, size * 0.9f, x, y, seed + i);
                    FireMageTower(o, t, lands, lands + 0.5f, x, y - 2, size * 1.5f, seed + i, true, 0, 1, FxRamp.Fire, 0xE0C4A8);
                }
            }
            for (int k = 1; k < 5; k++) Quake(o, t, Opens + 0.55f * k, 0.14f + 0.05f * k);
            Drift(o, FxRamp.Fire, SkillFxArt.Falling, t, 0.5f, Hush, 352, -80, cx, cy + 10, 0.9f, 0.5f);

            // The last.
            Aura(o, FxRamp.Fire, 448, cx, cy, 1 - U(t, Last + 0.3f, End), true, true);
            if (t < Last) o.RemoveAt(o.Count - 1);
            Blaze(o, FxRamp.Fire, t, Last, 0.38f);
            Quake(o, t, Last, 0.8f, 0.34f);
            FireMageWhirl(o, FxRamp.Fire, t, Last, 0.88f, 416, cx, cy, seed + 1, 240, 0.4f);
            for (int i = 0; i < 2; i++) FireMageRing(o, i == 0 ? FxRamp.Fire : FxRamp.Gold, t, Last + 0.02f + 0.13f * i, 0.7f, 208 - 60 * i, cx, cy, seed + i);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51.4f + 14, far = i % 2 == 0 ? 118 : 66;
                FireMageTower(o, t, Last + 0.03f * i, Last + 0.62f + 0.03f * i, cx + Cos(a) * far, cy + Sin(a) * far * 0.6f - 4, i % 2 == 0 ? 144 : 192, seed + i);
            }
            Flare(o, FxRamp.Fire, t, Last, 0.45f, 384, cx, cy, seed, 1, true);
            Roller(o, FxRamp.Smoke, 10, t, Last + 0.06f, 0.82f, 40, 170, 96, seed, cx, cy, 0.75f);
            if (In(t, Last, End)) FireMageGreatStone(o, t, cx, cy + 10, 160, 1 + (int)(2.9f * U(t, Last + 0.12f, End - 0.1f)), 1 - 0.5f * U(t, 3.8f, End), 90, true, 0xD8BCA0);
            Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, Last + 0.02f, 0.65f, 384, cx, cy, seed);
            Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, Last + 0.15f, End, 320, 60, cx, cy + 10, 1, 0.8f);
        }

        // The firebird. It breaks out of the arms that held it and goes down the path as wide as the screen is tall, banks, and
        // comes back over its own fire; it goes in, and stands up behind them with its wings across the whole view. It beats them,
        // each beat a wider wave; it folds them and everything goes dark; it throws them open and burns away into feathers.
        static void FireMagePhoenixGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Out0 = 0.05f, Turns = 0.6f, Home = 1.2f, Fold = 2.78f, Last = 2.98f, End = 4.33f;
            float reach = c.Length > 1 ? c.Length : 192, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            float hush = U(t, Fold, Fold + 0.06f) * (1 - U(t, Last, Last + 0.03f));
            Night(o, FxRamp.Fire, t, 0, 0.1f, 3.5f, 0.8f, 0.72f);
            Tide(o, FxRamp.Fire, t, Out0, 0.4f, 0.36f);
            Tide(o, FxRamp.Fire, t, Turns, 0.4f, 0.4f);
            Tide(o, FxRamp.Fire, t, Home, 0.5f, 0.5f);
            Tide(o, FxRamp.Gold, t, Last, 0.9f, 0.6f);

            // Out.
            FireMageBlow(o, t, Out0, 0, 0, 176, seed, 0.6f);
            FireMageRing(o, FxRamp.Fire, t, Out0, 0.45f, 104, 0, 0, seed);
            Blaze(o, FxRamp.Fire, t, Out0, 0.2f);
            Quake(o, t, Out0, 0.35f, 0.12f);
            // Its path goes up behind it: a wall of fire along either side, twice.
            for (int i = 0; i < 6; i++)
            {
                float k = (i + 0.6f) / 6, lit = Out0 + (Turns - Out0) * k, back = Home - (Home - Turns) * k, x = dx * reach * k, y = dy * reach * k;
                float side = (i & 1) == 0 ? 14 : -14;
                FireMageTower(o, t, lit, lit + 0.5f, x - dy * side, y + dx * side - 4, 96, seed + i, true, 0, 1, FxRamp.Fire, 0xE0C4A8);
                FireMageTower(o, t, back, back + 0.5f, x + dy * side, y - dx * side - 4, 128, seed + i + 1, true, 0, 1, FxRamp.Fire, 0xE0C4A8);
            }
            // The turn.
            float ex = dx * reach, ey = dy * reach;
            FireMageBlow(o, t, Turns, ex * 0.94f, ey * 0.94f, 192, seed + 1, 0.6f);
            FireMageRing(o, FxRamp.Gold, t, Turns, 0.45f, 96, ex * 0.94f, ey * 0.94f, seed + 1);
            Quake(o, t, Turns, 0.35f, 0.1f);

            // It, flying: over everything, but thinned as it passes over a body's place.
            if (In(t, 0.02f, Home))
            {
                float along = t < Turns ? t / Turns : (Home - t) / (Home - Turns), bank = U(t, Turns - 0.09f, Turns + 0.09f), turn = bank * bank * (3 - 2 * bank), wide = (float)Math.Sin(Math.PI * turn) * 13;
                float x = dx * reach * along - dy * wide, y = dy * reach * along + dx * wide + Body, size = 176 + 64 * Out(U(t, 0, 0.14f));
                // It strokes twice each way, and tucks its wings to come about.
                float wing = 6 - 5 * (float)Math.Cos(along * Math.PI * 4), tuck = (float)Math.Sin(Math.PI * turn);
                Aura(o, FxRamp.Fire, 256, x, y - Body, 0.95f, true, true);
                FireMageGreatBird(o, SkillFxArt.FireSoar, wing + (15 - wing) * tuck, 0, size, x, y, 1, face + 180 * turn, false);
            }

            // What it sheds on the way.
            for (int i = 0; i < 10; i++)
            {
                float k = (i % 5 + 0.7f) / 5, side = (Rnd(seed, i, 445) - 0.5f) * 90;
                FireMageShed(o, t, i < 5 ? Turns * k : Home - (Home - Turns) * k, 0.8f, dx * reach * k - dy * side, dy * reach * k + dx * side + Body, i % 3 == 0 ? 32 : 24, i);
            }

            Blaze(o, FxRamp.Gold, t, Home, 0.26f, 2);
            Quake(o, t, Home, 0.5f, 0.18f);
            FireMageWhirl(o, FxRamp.Fire, t, Home, 0.8f, 288, ax, ay, seed + 2, 300, 0.3f, 1, 0xE0C4A8);
            Flare(o, FxRamp.Fire, t, Home, 0.3f, 192, ax, ay, seed, 1, true);
            for (int i = 0; i < 2; i++) FireMageRing(o, i == 0 ? FxRamp.Gold : FxRamp.Fire, t, Home + 0.09f * i, 0.5f, 120 + 44 * i, ax, ay, seed + i);
            // Its wings: three strokes.
            for (int k = 0; k < 3; k++)
            {
                float at = 1.62f + 0.39f * k;
                if (!In(t, at, at + 0.7f)) continue;
                Quake(o, t, at, 0.2f + 0.08f * k);
                Tide(o, FxRamp.Fire, t, at, 0.36f, 0.26f + 0.08f * k);
                FireMageRing(o, FxRamp.Fire, t, at + 0.04f, 0.5f, 120 + 34 * k, ax, ay, seed + k);
                Surge(o, FxRamp.Fire, t, at + 0.06f, 0.5f, 130 + 36 * k, ax, ay);
                Roller(o, FxRamp.Smoke, 6, t, at + 0.05f, 0.62f, 40, 150, 64, seed + k, ax, ay - 8, 0.6f);
            }

            // Thrown open.
            Blaze(o, FxRamp.Gold, t, Last, 0.38f, 2);
            Quake(o, t, Last, 0.8f, 0.32f);
            FireMageWhirl(o, FxRamp.Fire, t, Last, 1.1f, 384, ax, ay, seed + 3, 220, 0.4f, 1, 0xE0C4A8);
            for (int i = 0; i < 6; i++)
            {
                float side = i < 3 ? -1 : 1, k = i % 3;
                FireMageTower(o, t, Last + 0.05f * k, Last + 0.66f + 0.05f * k, ax + side * (52 + 40 * k), ay - 10 - 10 * k, 128 + 24 * k, seed + i);
            }
            Flare(o, FxRamp.Gold, t, Last, 0.45f, 384, ax, ay + 10, seed, 1, true);
            for (int i = 0; i < 2; i++) FireMageRing(o, i == 0 ? FxRamp.Gold : FxRamp.Fire, t, Last + 0.02f + 0.14f * i, 0.7f, 214 - 50 * i, ax, ay, seed + 4 + i);
            Spray(o, FxRamp.Gold, SkillFxArt.Outward, t, Last + 0.02f, 0.65f, 384, ax, ay + 10, seed);
            Roller(o, FxRamp.Smoke, 8, t, Last + 0.08f, 0.9f, 50, 170, 88, seed + 5, ax, ay, 0.65f);
            // Home, and up behind them.
            if (In(t, Home, End))
            {
                float up = Out(U(t, Home - 0.02f, Home + 0.24f)), since = t < 1.62f ? 9 : (t - 1.62f) % 0.39f, wing;
                int stroke = (int)((t - 1.62f) / 0.39f), spent = 0;
                // Folded as it rises, thrown high, and held; then each stroke down fast and up slow; shut; open.
                if (t < Home + 0.08f) wing = 15;
                else if (t < 1.62f) wing = t < Home + 0.28f ? FireMageWing(t, Home + 0.08f, Home + 0.28f, 15, 0) : 0;
                else if (t < Fold - 0.06f) wing = since < 0.14f ? 11 * Out(since / 0.14f) : 11 * (0.5f + 0.5f * (float)Math.Cos(Math.PI * U(since, 0.14f, 0.39f)));
                else if (t < Last) wing = FireMageWing(t, Fold - 0.06f, Fold + 0.08f, 1, 15);
                else wing = t < Last + 0.14f ? FireMageWing(t, Last, Last + 0.14f, 15, 0) : 4 * U(t, Last + 0.4f, Last + 0.6f);
                if (t > Last + 0.5f) spent = 1 + (int)(2.9f * U(t, Last + 0.5f, End - 0.1f));
                bool hot = In(t, Home, Home + 0.08f) || t > 1.62f && t < Fold && since < 0.12f || In(t, Last, Last + 0.4f);
                float sink = t > Last ? 10 * U(t, Last + 0.3f, End) : 0.4f * Math.Min(wing, 11) + 2 * (float)Math.Sin(t * 7);
                Aura(o, FxRamp.Fire, 352, ax, ay + 20, up * (0.75f + 0.25f * (hot ? 1 : 0)) * (1 - 0.7f * hush) * (1 - U(t, Last + 0.5f, End)), true);
                if (hot) Put(o, FxShape.Rays, FxRamp.Gold, 288, (stroke & 3) + 4, ax, ay + 30, 0.7f, 0, true);
                FireMageGreatBird(o, SkillFxArt.FireBird, wing, spent, 288, ax, ay - 7 - 30 * (1 - up) + sink, 1 - 0.5f * U(t, Last + 0.9f, End), 0, true, hush > 0.5f ? 0x90705Cu : hot ? 0xFFFFFFu : 0xDCC4A4u);
            }
            // What is left of it: feathers, alight, swinging down.
            if (t > Last)
                for (int i = 0; i < 12; i++)
                {
                    float born = Last + 0.02f + 0.3f * Rnd(seed, i, 442), k = (t - born) / 1.05f;
                    if (k < 0 || k >= 1) continue;
                    float x = ax + (Rnd(seed, i, 443) - 0.5f) * 270 + 12 * (float)Math.Sin(k * 6 + i), y = ay + 20 + 60 * Rnd(seed, i, 444) + 24 * Out(U(k, 0, 0.3f)) - 76 * k;
                    FireMageShape(o, (i & 1) == 0 ? FxRamp.Gold : FxRamp.Fire, SkillFxArt.FireFeather, i, k < 0.6f ? 0 : k < 0.8f ? 1 : 2, i % 3 == 0 ? 40 : 24, x, y, 1, 90 * (float)Math.Sin(k * 6 + i) + i * 50, false);
                }
            Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.3f, End, 288, 56, ax, ay + 16, 0.9f);
            Drift(o, FxRamp.Gold, SkillFxArt.Falling, t, Last + 0.1f, End, 320, -60, ax, ay + 20, 1, 0.8f);
        }

        // ---- the great layer of what flies ----

        static void FireMageGrandShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), way = c.Dir * Deg;
            int seed = c.Seed, tick = FireMageTick(t);
            switch (skill)
            {
                case "fireball":
                case "flame_burst":
                {
                    int size = SkillFxArt.Wide(Math.Min(skill == "fireball" ? 80 : 64, 24 + t * 260));
                    Aura(o, FxRamp.Fire, 104, 0, -Body, 0.9f, true, true);
                    FireMageShape(o, FxRamp.Fire, SkillFxArt.FireTower, tick, 0, size, -dx * size * 0.38f, -dy * size * 0.38f, 1, way + 90, false);
                    if (skill == "fireball") FireMageShape(o, FxRamp.Gold, SkillFxArt.FireRing, tick, 0, 24, 0, 0, 1, 0, false);
                    break;
                }
                case "meteor":
                {
                    float p = c.Span > 0 ? Math.Min(1, t / c.Span) : 1, fall = (1 - p) * (1 - p), back = 34 * fall, y = 6 + 118 * fall - dy * back;
                    Aura(o, FxRamp.Fire, 80 + 112 * p, 0, -3, 0.3f + 0.7f * p, true, true);
                    FireMageRing(o, FxRamp.Fire, t, 0, c.Span > 0 ? c.Span : 0.5f, 30, 0, -3, seed, true, 2.6f);
                    FireMageGreatStone(o, t, -dx * back, y + 14, 88 + 32 * p, 0, 1, (float)Math.Atan2(118, -34 * dx) * Deg);
                    break;
                }
            }
        }

        // ---- the great layer of where it lands: a skill that lands many times lays less for each ----

        static void FireMageGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "fireball":
                    FireMageBlow(o, t, 0, 0, 0, 104, seed, 0.7f);
                    FireMageTower(o, t, 0, 0.6f, 0, -4, 96, seed);
                    FireMageRing(o, FxRamp.Gold, t, 0, 0.36f, 48, 0, 0, seed);
                    break;
                case "burning_ground":
                {
                    float r = R > 0 ? R : 32;
                    Aura(o, FxRamp.Fire, 3 * r, 0, 0, 0.7f * U(t, 0, 0.1f) * (1 - U(t, 0.5f, 0.84f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0, 0.84f, 2 * r, 0, 0, seed, 160, 0.5f, 0.85f, 0xD0A8A0);
                    for (int i = 0; i < 2; i++)
                    {
                        float a = seed * 67 + i * 170;
                        FireMageTower(o, t, 0.06f * i, 0.5f + 0.1f * i, Cos(a) * r * 0.6f, Sin(a) * r * 0.5f - 4, 64, seed + i);
                    }
                    break;
                }
                case "ignite":
                    FireMageBlow(o, t, 0, 0, 0, 80, seed, 0.7f);
                    FireMageTower(o, t, 0, 0.7f, 0, -4, 128, seed);
                    FireMageRing(o, FxRamp.Gold, t, 0.02f, 0.4f, 38, 0, 0, seed);
                    break;
                case "meteor":
                {
                    float r = Math.Max(30, R);
                    Tide(o, FxRamp.Fire, t, 0, 0.4f, 0.34f);
                    Quake(o, t, 0, 0.24f, 0.14f);
                    FireMageBlow(o, t, 0, 0, 0, 5f * r, seed, 1.1f);
                    Surge(o, FxRamp.Fire, t, 0.02f, 0.5f, 3 * r);
                    FireMageRing(o, FxRamp.Fire, t, 0.01f, 0.6f, 2.8f * r, 0, 0, seed);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = 60 + i * 120;
                        FireMageTower(o, t, 0.02f + 0.03f * i, 0.62f + 0.04f * i, Cos(a) * r * 1.2f, Sin(a) * r * 0.9f - 4, Sin(a) > 0 ? 144 : 88, seed + i);
                    }
                    Roller(o, FxRamp.Smoke, 6, t, 0.06f, 0.9f, 24, 2.9f * r, 60, seed, 0, 0, 0.8f);
                    FireMageGreatStone(o, t, 0, 24, 112, Math.Min(3, (int)(4 * U(t, 0.2f, 1.3f))), 1 - U(t, 1.1f, 1.42f), 90, true);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.2f, 1.42f, 152, 50, 0, 14, 1, 0.7f);
                    break;
                }
                case "flame_burst":
                    FireMageBlow(o, t, 0, 0, 0, 80, seed, 0.6f);
                    FireMageTower(o, t, 0, 0.5f, 0, -4, 88, seed);
                    FireMageRing(o, FxRamp.Fire, t, 0, 0.34f, 38, 0, 0, seed);
                    break;
                case "flame_shield":
                    FireMageRing(o, FxRamp.Fire, t, 0, 0.44f, Math.Max(28, R * 1.2f), 0, 0, seed, true, 0.5f);
                    break;
                case "fire_pillar":
                {
                    float r = R > 0 ? R : 28;
                    Aura(o, FxRamp.Fire, 6 * r, 0, 0, 0.95f * (1 - U(t, 0.2f, 0.8f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0, 0.7f, 4 * r, 0, 0, seed, 460);
                    for (int side = -1; side <= 1; side += 2) FireMageTower(o, t, 0.03f, 0.52f, side * r * 0.9f, -2, 144, seed + side + 1);
                    FireMageTower(o, t, 0, 0.62f, 0, -6, 224, seed);
                    FireMageRing(o, FxRamp.Fire, t, 0, 0.42f, 2.2f * r, 0, 0, seed);
                    Flare(o, FxRamp.Fire, t, 0, 0.22f, 144, 0, 0, seed, 1, true);
                    Quake(o, t, 0, 0.14f);
                    break;
                }
                case "combustion":
                {
                    const float bursts = 0.08f;
                    Quake(o, t, bursts, 0.22f, 0.12f);
                    FireMageWhirl(o, FxRamp.Fire, t, 0, bursts, 40, 0, 0, seed, 700, 3, 0.9f);
                    FireMageBlow(o, t, bursts, 0, 0, 160, seed, 0.9f);
                    FireMageTower(o, t, bursts, 0.86f, 0, -4, 192, seed);
                    FireMageRing(o, FxRamp.Fire, t, bursts, 0.5f, 84, 0, 0, seed);
                    Surge(o, FxRamp.Fire, t, bursts, 0.5f, 88);
                    Roller(o, FxRamp.Smoke, 5, t, bursts + 0.06f, 0.9f, 14, 84, 52, seed, 0, 0, 0.75f);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.3f, 1.52f, 144, 50, 0, 14, 1, 0.7f);
                    break;
                }
                case "inferno":
                    FireMageTower(o, t, 0, 0.5f, 0, -4, 96, seed);
                    break;
                case "meteor_shower":
                {
                    // The host's own: each its size, the stone still whole as it goes in.
                    int kind = (int)(Rnd(seed, 0, 422) * 3);
                    float size = kind == 0 ? 96 : kind == 1 ? 72 : 56, from = 62 + 34 * Rnd(seed, 0, 423);
                    Quake(o, t, 0, kind == 0 ? 0.35f : 0.2f);
                    Aura(o, FxRamp.Fire, size * 2, 0, 0, 0.95f * (1 - U(t, 0.15f, 0.8f)), true, true);
                    FireMageWhirl(o, FxRamp.Fire, t, 0, 0.8f, size * 1.7f, 0, 0, seed);
                    FireMageRing(o, FxRamp.Fire, t, 0, 0.5f, size, 0, 0, seed);
                    FireMageTower(o, t, 0.02f, 0.6f, 0, -4, size * 1.7f, seed);
                    Flare(o, FxRamp.Fire, t, 0, 0.24f, size * 1.4f, 0, 0, seed, 1, kind != 0);
                    if (t < 0.5f) FireMageGreatStone(o, t, 0, 6, size, t < 0.05f ? 0 : Math.Min(3, 1 + (int)(3 * U(t, 0.05f, 0.45f))), 1, from, t > 0.05f);
                    break;
                }
                case "phoenix_descent":
                    if (seed % 3 == 0) FireMageTower(o, t, 0, 0.5f, 0, -4, 72, seed);
                    break;
            }
        }
    }
}
