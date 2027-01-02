using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // The hunter's larger pieces (Docs/PlayerMotion.md 4, Docs/EffectReview/hunter.md): the hoop, the net, the stakes, the
    // rope and the pack, and the two finishers made of them. Each is no wider than what it does: the hunting ground's
    // stakes stand on its real edge from first to last, and the drive shows the ring it will shut on before it shuts.
    // The iron hoop is the bear trap's and the drive's; everything else holds with rope, cord, thorn or fire.
    static partial class SkillFx
    {
        // Seen as deep in the ground or behind, so the hunter stands out before it.
        const uint HunterFar = 0xB4BED2u, HunterDeep = 0x8E9AB4u;

        // ---- the class's great pieces ----

        // One great piece. How far it has worn away is 0 to 1; it comes apart in the picture and only pales a little.
        static void HunterPiece(List<FxStamp> o, FxRamp ramp, int kind, float size, float x, float y, float alpha = 1, float gone = 0, float angle = 0, bool ground = true, uint tint = 0)
        {
            if (gone >= 1 || alpha <= 0) return;
            int worn = gone <= 0 ? 0 : 1 + (int)(2.9f * gone);
            Put(o, FxShape.OfHunter, ramp, SkillFxArt.Wide(size), SkillFxArt.HunterFrame(kind, worn), x, y, alpha * (1 - 0.45f * gone), angle, ground, tint);
        }

        // A piece stood with its foot at x, y.
        static void HunterStands(List<FxStamp> o, FxRamp ramp, int kind, float size, float x, float y, float alpha = 1, float gone = 0, bool ground = true, uint tint = 0) =>
            HunterPiece(o, ramp, kind, size, x, y + SkillFxArt.HunterFoot(kind) * SkillFxArt.Wide(size), alpha, gone, 0, ground, tint);

        // A length of chain from one place to another; drawn taut it shivers.
        static void HunterLink(List<FxStamp> o, FxRamp ramp, int weight, float t, float x0, float y0, float x1, float y1, float alpha = 1, float gone = 0, float shiver = 0, bool ground = true, uint tint = 0)
        {
            float w = x1 - x0, h = y1 - y0, long_ = (float)Math.Sqrt(w * w + h * h);
            if (long_ < 12) return;
            float angle = (float)Math.Atan2(h, w) * Deg, off = shiver * Sin(t * 3600);
            HunterPiece(o, ramp, SkillFxArt.HunterChain + weight + ((int)(t * 24) % 2 == 0 && shiver > 0 ? 4 : 0), long_, (x0 + x1) / 2 - Sin(angle) * off, (y0 + y1) / 2 + Cos(angle) * off, alpha, gone, angle, ground, tint);
        }

        // A hoop forced open where it lies (or, going the other way, bitten shut): its foot at x, y.
        static void HunterJaws(List<FxStamp> o, FxRamp ramp, float t, float from, float takes, bool shuts, float until, float back, float size, float x, float y, float alpha = 1, uint tint = 0, bool ground = true)
        {
            if (!In(t, from, until + back)) return;
            int step = Math.Min(3, (int)(4 * U(t, from, from + takes)));
            HunterStands(o, ramp, SkillFxArt.HunterHoop + (shuts ? step : 3 - step), size, x, y, alpha, U(t, until, until + back), ground, tint);
        }

        // A stake that comes down out of the air and is in the ground at the time given.
        static void HunterDriven(List<FxStamp> o, FxRamp ramp, int variant, float t, float at, float until, float back, float tall, float x, float y, float alpha = 1, uint tint = 0, bool ground = true)
        {
            if (!In(t, at - 0.09f, until + back)) return;
            float left = 1 - U(t, at - 0.09f, at), kick = t < at ? 0 : 3 * (float)(Math.Sin((t - at) * 70) * Math.Exp(-(t - at) * 16));
            HunterStands(o, ramp, SkillFxArt.HunterStake + variant, tall, x + kick, y + 90 * left * left, alpha * Math.Min(1, 1.3f - left), U(t, until, until + back), ground, tint);
        }

        // One of the pack, going from one place to another. It has no colour of its own; it is seen by the edge of the light.
        static void HunterRuns(List<FxStamp> o, float t, float from, float until, float x0, float y0, float x1, float y1, float size, int seed, float alpha = 1, uint tint = 0, bool ground = true)
        {
            if (!In(t, from, until)) return;
            float u = U(t, from, until), stride = (t - from) * 13 + seed;
            int kind = SkillFxArt.HunterHound + ((int)stride & 3) + (x1 < x0 ? 4 : 0);
            // Nose and forefeet toward where it drives them: the picture is turned up to half a right angle that way.
            float way = (float)Math.Atan2(y1 - y0, Math.Abs(x1 - x0)) * Deg, lean = Math.Clamp(way, -48, 48) * (x1 < x0 ? -1 : 1);
            HunterPiece(o, HunterHide, kind, size, x0 + (x1 - x0) * u, y0 + (y1 - y0) * u + SkillFxArt.HunterFoot(kind) * SkillFxArt.Wide(size) + 3 * Math.Abs(Sin(stride * 90)), alpha * Math.Min(1, 6 * u + 0.2f), U(u, 0.8f, 1), lean, ground, tint);
        }

        // A rope from one place to another, hanging (or lying) off the straight by the bend given. From and to are the
        // share of it that is there.
        static void HunterRope(List<FxStamp> o, float x0, float y0, float x1, float y1, float bend = 0, float alpha = 1, float from = 0, float to = 1, bool ground = true, uint tint = 0)
        {
            float w = x1 - x0, h = y1 - y0, long_ = (float)Math.Sqrt(w * w + h * h) * (to - from);
            if (long_ < 5 || alpha <= 0) return;
            int parts = Math.Abs(bend) < 1.5f ? 1 : long_ < 30 ? 2 : 4;
            float px = 0, py = 0;
            for (int i = 0; i <= parts; i++)
            {
                float u = from + (to - from) * i / parts, off = bend * 4 * u * (1 - u), x = x0 + w * u, y = y0 + h * u - off;
                if (i > 0)
                {
                    float dx = x - px, dy = y - py;
                    HunterPiece(o, HunterHide, SkillFxArt.HunterChain + 3, Math.Max(8, (float)Math.Sqrt(dx * dx + dy * dy) + 2), (x + px) / 2, (y + py) / 2, alpha, 0, (float)Math.Atan2(dy, dx) * Deg, ground, tint);
                }
                px = x;
                py = y;
            }
        }

        // ---- the hunting ground ----

        const int HunterPosts = 8;

        // Where a stake of the hunting ground stands: on its real edge, and never anywhere else.
        static (float X, float Y) HunterPost(int i, float R) => (Cos(90 - 45 * i) * R, Sin(90 - 45 * i) * R);

        // The ground as it stands: a thin edge, the stakes with a knot and a short shadow each, rope from each to the next,
        // and the lines across to the stake over against it. Shiver is how hard the stakes are shaking now.
        static void HunterGround(List<FxStamp> o, float R, float t, float alpha, float shiver, float taut = 1)
        {
            if (alpha <= 0) return;
            for (int i = 0; i < HunterPosts; i++)
            {
                var (x, y) = HunterPost(i, R);
                var (nx, ny) = HunterPost(i + 1, R);
                float shake = shiver * Sin(t * 5200 + 90 * i);
                if (taut > 0) HunterRope(o, x, y + 9, nx, ny + 9, 3 - 2 * shiver, 0.85f * alpha * taut, tint: HunterFar);
                if (i < HunterPosts / 2 && taut > 0) Put(o, FxShape.Streak, HunterHide, SkillFxArt.Wide(2 * R - 12), 0, shake * 0.5f, 0, 0.2f * alpha * taut, 90 - 45 * i, true);
                Put(o, FxShape.Shadow, FxRamp.Smoke, 9, 0, x + 3, y - 1, 0.55f * alpha, 0, true);
                HunterStands(o, HunterHide, SkillFxArt.HunterStake + (i & 3), 32, x + shake, y, alpha, 0, true);
                Put(o, FxShape.Dot, HunterHide, 4, 2, x + shake, y + 10, alpha, 0, true);
            }
        }

        // It is made once: ropes run out from the fists, the stakes come down on the ends of them one after another, and
        // when the last is in, the rope between them is drawn taut and each stake takes its own share of the light.
        static void HunterGroundMade(List<FxStamp> o, float t, float R, int seed)
        {
            const float runs = 0.08f, stakes = 0.4f, each = 0.075f, set = 1.25f;
            float gone = U(t, 1.55f, 1.8f);
            if (In(t, runs, 0.95f))
                for (int i = 0; i < HunterPosts; i++)
                {
                    var (x, y) = HunterPost(i, R);
                    HunterRope(o, 0, 2, x, y, 0, 0.8f * (1 - U(t, 0.7f, 0.95f)), U(t, 0.5f, 0.95f) * 0.9f, Out(U(t, runs + 0.02f * i, runs + 0.28f)));
                }
            // The edge, grown out from the middle to where it stays.
            float edge = Out(U(t, 0.12f, 0.5f));
            if (edge > 0) HunterEdge(o, R * edge, 0.5f * (1 - gone));
            for (int k = 0; k < HunterPosts; k++)
            {
                int i = (k & 1) == 0 ? k / 2 : HunterPosts - (k + 1) / 2;
                float at = stakes + each * k;
                var (x, y) = HunterPost(i, R);
                if (t < set) HunterDriven(o, HunterHide, i & 3, t, at, set, 0.01f, 32, x, y);
                HunterLow(o, t, at, x, y, 14, seed + k, 4);
                // Each stake is a blow of its own: the floor lit round it, splinters and earth up.
                Warmth(o, HunterHide, t, at, 0.5f, 176, x, y, 1);
                FxLayers.Splits(o, FxRamp.Gold, 3, t, at, set + 0.1f, 30, seed + 60 + k, x, y);
                FxLayers.Rubble(o, HunterDust, 2, t, at, 34, seed + 20 + k, x, y);
                Spray(o, FxRamp.Gold, SkillFxArt.Outward, t, at, 0.4f, 96, x, y + 4, seed + k, 0.95f, true);
                Burning(o, FxRamp.Gold, 3, t, at, 40, seed + 30 + k, x, y + 8, 160, 90);
                if (In(t, set, set + 0.16f)) Put(o, FxShape.Glint, HunterHide, 9, 2, x, y + 12, 1 - U(t, set + 0.06f, set + 0.16f));
            }
            if (t >= set) HunterGround(o, R, t, 1 - gone, t < set + 0.3f ? 1.4f * (1 - U(t, set, set + 0.3f)) : 0, U(t, set - 0.02f, set + 0.08f));
            // Hauled tight all at once: gold runs along the floor at the edge, not over the middle, and dust rolls out past it.
            Night(o, FxRamp.Night, t, 0.1f, 0.35f, set, 0.3f, 0.32f);
            Warmth(o, FxRamp.Gold, t, set - 0.02f, 0.55f, R * 4.2f, 0, 0, 1, true);
            Roller(o, HunterDust, 18, t, set, 0.55f, R + 10, R + 62, 48, seed + 40, alpha: 0.85f);
            Spray(o, FxRamp.Gold, SkillFxArt.Motes, t, set, 0.55f, R * 3.4f, 0, 0, seed + 41, 0.9f, true);
            for (int i = 0; i < HunterPosts; i++)
            {
                var (x, y) = HunterPost(i, R);
                // Every stake answers in gold where it stands: a shaft of light as tall as itself and half again, its ground lit, sparks outward.
                Column(o, FxRamp.Gold, t, set, set + 0.42f, x, y, 26, 60, 0.95f, true);
                Warmth(o, FxRamp.Gold, t, set, 0.5f, 144, x, y, 1);
                Burning(o, FxRamp.Gold, 4, t, set, 76, seed + 50 + i, x, y + 10, 120, (float)Math.Atan2(y, x) * Deg);
            }
            Quake(o, t, 1.0f, 0.1f);
            Quake(o, t, set, 0.6f, 0.15f);
        }

        // A thin true edge at the radius given, with gaps in it.
        static void HunterEdge(List<FxStamp> o, float R, float alpha, FxRamp ramp = HunterHide)
        {
            if (R < 6 || alpha <= 0) return;
            if (2 * R <= 160) Put(o, FxShape.Broken, ramp, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(1, 8, 0), 0, 0, alpha, 0, true);
            else
                for (int i = 0; i < 24; i++) Put(o, FxShape.Streak, ramp, 12, 1, Cos(15 * i) * R, Sin(15 * i) * R, alpha, 15 * i + 90, true);
        }

        static float HunterLater(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(24, c.Radius);
            switch (skill)
            {
                case "hunting_field": HunterGroundMade(o, t, R, c.Seed); return 1.8f;
                case "drive_hunt": HunterPack(c, t, o, R); return 1.6f;
                default: return -1;
            }
        }

        // ---- the drive ----

        // How wide the drive's jaws shut, in pixels (World.DriveJaws), and when.
        const float HunterJawR = World.DriveJaws * 16, HunterShutAt = World.DriveSeconds;

        // The teeth that will shut, lying ready round the place: points in, a little out of the ground. Ready goes to 1.
        static void HunterTeeth(List<FxStamp> o, float R, float ready, float alpha, int count = 16)
        {
            for (int i = 0; i < count; i++)
            {
                float way = 360f * (i + 0.5f) / count, far = R + 1 - 3 * ready;
                Put(o, FxShape.Shard, HunterIron, i % 2 == 0 ? 9 : 7, 0, Cos(way) * far, Sin(way) * far, alpha, way + 180, true);
            }
        }

        // The pack comes in from the whole width of the drive, in three waves, each nearer than the last, and every print it
        // leaves is shorter than the one before. Where the jaws will shut is shown from the first, and the middle is left dark.
        static void HunterPack(in FxContext c, float t, List<FxStamp> o, float R)
        {
            float end = c.Span > 0.2f ? Math.Min(c.Span, HunterShutAt) : HunterShutAt;
            int seed = c.Seed;
            if (t >= end) return;
            float ring = Out(U(t, 0.04f, 0.26f)), ready = U(t, 0.3f, end);
            // Dusk over the hunting ground, and the one place lit in it, warmer as they near.
            Night(o, FxRamp.Night, t, 0, 0.3f, end, 0.05f, 0.34f);
            Lit(o, HunterHide, HunterJawR * 4.4f, 0, 0, ring * (0.3f + 0.4f * ready), true);
            HunterEdge(o, HunterJawR * ring, 0.4f + 0.3f * ready, HunterIron);
            if (ring > 0.4f) HunterTeeth(o, HunterJawR * ring, ready, 0.45f + 0.5f * ready);

            // Prints, from the edge in, until just short of the ring: shorter and closer as they come.
            for (int i = 0; i < 8; i++)
            {
                float way = 45 * i + 10 + 12 * Rnd(seed, i, 861), far = R;
                for (int k = 0; k < 7; k++)
                {
                    float at = 0.12f + 0.15f * k + 0.02f * (i * 3 % 8);
                    if (k > 0) far -= (R - HunterJawR - 8) * (0.25f - 0.0278f * k);
                    if (!In(t, at, Math.Min(end, at + 0.42f))) continue;
                    float side = (k & 1) == 0 ? 4 : -4, u = U(t, at, at + 0.42f);
                    Put(o, Sg, HunterHide, 1, SkillFxArt.SignStep, Cos(way) * far - Sin(way) * side, Sin(way) * far + Cos(way) * side, 1 - u * u, way + 90, true);
                }
            }
            for (int wave = 0; wave < 3; wave++)
                for (int i = 0; i < 6; i++)
                {
                    float at = 0.1f + 0.36f * wave + 0.02f * (i * 5 % 6), way = 60 * i + 30 * wave + 14, from = R * (1.04f - 0.2f * wave), to = Math.Max(HunterJawR + 14, R * (0.74f - 0.16f * wave));
                    HunterRuns(o, t, at, Math.Min(at + 0.42f, end - 0.02f), Cos(way) * from, Sin(way) * from, Cos(way) * to, Sin(way) * to, 40, seed + i, 1, wave == 0 ? HunterFar : 0xFFFFFFu);
                    // Each of them lights the ground it runs over, more the nearer it is.
                    Warmth(o, HunterHide, t, at + 0.1f, 0.4f, 72 + 16 * wave, Cos(way) * (from + to) / 2, Sin(way) * (from + to) / 2, 0.6f + 0.15f * wave);
                    // Dust at the heels, and none after the last stride.
                    if (t < 1.25f) Puffs(o, HunterDust, 3, t, at + 0.06f, at + 0.44f, 3, 18, seed + i, 11, 0.7f, Cos(way) * (from + to) / 2, Sin(way) * (from + to) / 2, 2);
                }
            Quake(o, t, 0.4f, 0.16f);
            Quake(o, t, 0.76f, 0.2f);
            Quake(o, t, 1.12f, 0.28f);
        }

        // The jaws shut, once: the teeth go in from the ring, one light where the last two meet, and then the outside goes
        // dark first. What they hold is shown on the held (MarkCaught).
        static void HunterBite(float t, List<FxStamp> o, float R, int seed)
        {
            const float shut = 0.05f;
            float size = 2 * R * 1.08f, gone = U(t, 0.24f, 0.7f), rim = 1 - U(t, 0.1f, 0.34f), in_ = Out(U(t, 0, shut));
            // The ground gives under it: lit, split, and its dust thrown outward from the edge.
            Night(o, FxRamp.Night, t, 0, 0.02f, 0.16f, 0.4f, 0.34f);
            Warmth(o, HunterHide, t, shut, 0.7f, R * 9.5f, 0, 0, 1, true);
            Warmth(o, FxRamp.Gold, t, shut, 0.45f, R * 6, 0, 0, 1, true);
            FxLayers.Splits(o, FxRamp.Gold, 10, t, shut, 0.5f, R * 2.6f, seed);
            Roller(o, HunterDust, 11, t, shut, 0.66f, R * 1.35f, R * 2.7f, 48, seed);
            Roller(o, HunterDust, 15, t, shut + 0.05f, 0.64f, R * 2.2f, R * 4.1f, 64, seed + 7, alpha: 0.8f);
            Spray(o, HunterIron, SkillFxArt.Outward, t, shut, 0.5f, R * 7, 0, 0, seed, 0.95f, true);
            Spray(o, FxRamp.Gold, SkillFxArt.Motes, t, shut + 0.05f, 0.65f, R * 7, 0, 0, seed + 1, 0.9f, true);
            HunterBits(o, 18, t, shut, 0.6f, R, R * 2.8f, seed, 0, 6, 26, size: 10);
            HunterEdge(o, R, 0.9f * rim, HunterIron);
            for (int i = 0; i < 16; i++)
            {
                float way = 22.5f * (i + 0.5f), far = R * (1 - 0.16f * in_);
                Put(o, FxShape.Shard, HunterIron, 9, 0, Cos(way) * far, Sin(way) * far, rim, way + 180, true);
            }
            HunterStands(o, HunterHide, SkillFxArt.HunterHoop + (t < 0.025f ? 1 : t < shut ? 2 : 3), size, 0, -4, 1 - 0.4f * gone, gone, true, t < 0.16f ? 0xFFFFFFu : HunterDeep);
            if (In(t, shut, shut + 0.12f))
            {
                float hot = 1 - U(t, shut + 0.04f, shut + 0.12f);
                for (int k = -1; k < 2; k += 2) 
                {
                    Put(o, FxShape.Glint, HunterIron, 27, 2, k * R * 0.86f, 2, hot);
                    Flare(o, HunterIron, t, shut, 0.2f, 112, k * R * 1.05f, 2, seed + k, 1, true);
                }
                FxLayers.Light(o, HunterIron, 30, 0.5f * hot, 0, 8);
            }
            for (int k = -1; k < 2; k += 2) Burning(o, HunterIron, 20, t, shut, R * 3.2f, seed + k, k * R * 0.9f, 2, 130, k > 0 ? 20 : 160);
            HunterLow(o, t, shut, -R * 0.9f, -2, 10, seed, 3);
            HunterLow(o, t, shut, R * 0.9f, -2, 10, seed + 1, 3);
            Quake(o, t, shut, 0.7f, 0.14f);
        }
    }
}
