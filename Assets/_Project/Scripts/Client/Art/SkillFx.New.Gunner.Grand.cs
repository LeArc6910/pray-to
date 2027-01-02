using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The gunner's pieces of ironwork and the two great skills (Docs/PlayerMotion.md 4, Docs/EffectReview/gunner.md). The
    // battery of 일제 사격 and the long gun of 결정적 한 발 stand back from the fight, dark and smaller than they might be:
    // they say what is firing, and the rounds themselves say where.
    static partial class SkillFx
    {
        const FxRamp GunnerPowder = FxRamp.Powder, GunnerSmoke = FxRamp.Smoke, GunnerDust = FxRamp.Dust;
        // Seen as far off or deep in the dark, so the gunner stands out before it.
        const uint GunnerFar = 0xB4BED2u, GunnerDeep = 0x8E9AB4u, GunnerShade = 0x646E8Cu;

        // From the breath to the shot, in seconds: the great shot's aim (skills.csv), and how long the lesser takes.
        const float GunnerDraws = 1.5f;

        // ---- the class's pieces ----

        // One piece. How far it has worn away is 0 to 1; it comes apart in the picture and only pales a little.
        static void GunnerPiece(List<FxStamp> o, int kind, int step, float size, float x, float y, float angle = 0, float alpha = 1, float gone = 0, int fill = 0, uint tint = 0, bool ground = true)
        {
            if (gone >= 1 || alpha <= 0) return;
            int worn = gone <= 0 ? 0 : 1 + (int)(2.9f * gone);
            Put(o, FxShape.OfGunner, GunnerPowder, SkillFxArt.Wide(size), SkillFxArt.GunFrame(kind, step, fill, worn), x, y, alpha * (1 - 0.4f * gone), angle, ground, tint);
        }

        // Fire thrown from a lip at x, y: at its longest at once, torn, and gone dark.
        static void GunnerTongue(List<FxStamp> o, float t, float from, float life, float size, float x, float y, float face, int variant = 0, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, wide = SkillFxArt.Wide(size);
            int step = u < 0.18f ? 0 : u < 0.45f ? 1 : u < 0.72f ? 2 : 3;
            float drift = wide * (0.5f + 0.06f * u);
            Put(o, FxShape.OfGunner, GunnerPowder, (int)wide, SkillFxArt.GunFrame(SkillFxArt.GunTongue, step, variant & 7), x + Cos(face) * drift, y + Sin(face) * drift, alpha * (u < 0.72f ? 1 : 1 - 0.5f * (u - 0.72f) / 0.28f), face, ground);
        }

        // A great empty thrown out: end over end, down onto its side with a bounce, hot and then dull, and broken up.
        static void GunnerEmpty(List<FxStamp> o, float t, float from, float land, float until, float size, float x0, float y0, float x1, float y1, float hop, float spin, bool ground = true, uint tint = 0)
        {
            if (!In(t, from, until)) return;
            float u = U(t, from, land), after = t - land, x = x0 + (x1 - x0) * u, y = y0 + (y1 - y0) * u + 4 * hop * u * (1 - u), turn = spin * (1 - u);
            if (after > 0)
            {
                float bounce = U(after, 0, 0.18f), roll = Out(U(after, 0, 0.5f));
                y += hop * 0.5f * 4 * bounce * (1 - bounce) * 0.5f;
                x += Math.Sign(x1 - x0) * size * 0.12f * roll;
                turn = 14 * bounce * (1 - bounce) * 4 * -Math.Sign(spin);
            }
            GunnerPiece(o, SkillFxArt.GunRound, after < 0.25f ? 1 : 3, size, x, y, turn + (spin < 0 ? 180 : 0) + 6, 1, U(t, until - 0.45f, until), 0, tint, ground);
        }

        // Powder smoke hanging over a place in banks, lifting and wearing away.
        static void GunnerBanks(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float spreadX, float spreadY, float width, int seed, float rise = 14, float alpha = 0.8f, bool lit = false, bool ground = true)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + life * 0.25f * Rnd(seed, i, 700), u = (t - at) / (life * 0.75f);
                if (u < 0 || u >= 1) continue;
                float w = width * (0.7f + 0.5f * Rnd(seed, i, 701)) * (0.6f + 0.4f * Out(u));
                Bank(o, GunnerSmoke, w, x + (Rnd(seed, i, 702) - 0.5f) * 2 * spreadX, y + (Rnd(seed, i, 703) - 0.5f) * 2 * spreadY + rise * u, i + seed, (int)(u * 3.9f), alpha * (1 - 0.6f * u), ground, lit && u < 0.3f);
            }
        }

        static float GunnerHump(float u) => 4 * u * (1 - u);

        // An aim or a stand holds only where it was taken: 1 on the place and 0 a tile off it.
        static float GunnerStood(in FxContext c) => 1 - U((float)Math.Sqrt(c.AwayX * c.AwayX + c.AwayY * c.AwayY), 5, 18);

        // ---- Barrage: the battery behind the back ----

        // The order the seven of the rank speak in, outward and back across, so no two neighbours follow each other.
        static readonly int[] GunnerOrder = { 3, 1, 5, 0, 4, 2, 6 };
        // When the first speaks, how far apart the blows are, how many there are, and when they all speak at once: the
        // motion's own (GunnerBarrage); and how long what is left lies there.
        const float GunnerOpens = 0.4f, GunnerBeat = 0.25f, GunnerAll = 3.88f, GunnerStays = 4.8f;
        const int GunnerBlows = 13;
        // How far apart the rank stands, in points: the whole of it is narrower than a telephone held upright.
        const float GunnerRank = 40;

        static void GunnerBattery(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), stay = GunnerStood(c), left = 1 - stay;
            int seed = c.Seed;
            // Dusk over the field while the stand lasts, so that every blow is seen to light it; it lifts as the whole rank speaks.
            Night(o, FxRamp.Night, t, 0.06f, 0.3f, GunnerAll, 0.5f, 0.34f * stay);
            if (stay > 0.5f) GunnerStand(c, t, o);
            // Above the gunner, out of the way of the rounds; fired up the screen, below.
            float bx = -dx * 16, by = dy > 0.4f ? -72 : 92;
            for (int n = 6; n >= 0; n--)
            {
                // The wings are drawn before the middle, which stands in front of them.
                int i = n % 2 == 0 ? 3 + n / 2 : 3 - (n + 1) / 2, out_ = Math.Abs(i - 3);
                float rise = 0.1f + 0.05f * out_, up = Out(U(t, rise, rise + 0.14f));
                if (t < rise) continue;
                float mx = bx + (i - 3) * GunnerRank, my = by - 5 * out_, kick = 0, near = 9;
                int step = 0;
                for (int k = 0; k < GunnerBlows; k++)
                {
                    if (!GunnerSpeaks(k, i)) continue;
                    float age = t - GunnerOpens - GunnerBeat * k;
                    near = Math.Min(near, age < 0 ? -age * 1.6f : age);
                    if (age >= -0.07f && age < 0) step = 1;
                    if (age < 0 || age > 0.4f) continue;
                    step = age < 0.07f ? 2 : 3;
                    kick = 4 * (float)Math.Exp(-age * 15);
                    // Every blow lights the floor before its own mouth and spits fire down off it.
                    if (stay > 0.5f)
                    {
                        Warmth(o, GunnerPowder, age, 0, 0.4f, 176, mx, my - 14, 0.95f * stay);
                        GunnerTongue(o, age, 0, 0.13f, 40, mx, my - 2, 270, k + i, 0.95f);
                        FxLayers.Embers(o, GunnerPowder, 7, age, 0, 48, seed + k * 11 + i, mx, my - 2, 150, 270, 0.3f);
                    }
                    if (stay > 0.5f && age < 0.1f) Put(o, FxShape.Glint, GunnerPowder, age < 0.05f ? 17 : 11, 2, mx, my, 0.9f * (1 - U(age, 0.05f, 0.1f)), 0, true);
                    if (stay > 0.5f) Puffs(o, GunnerSmoke, 1, age, 0.04f, 0.4f, 0, 3, seed + k * 7 + i, 8, 0.45f, mx, my + 12, 16);
                }
                if (t >= GunnerAll)
                {
                    float age = t - GunnerAll - 0.02f * out_;
                    near = 0;
                    step = age < 0.08f ? 2 : 3;
                    kick = 5 * (float)Math.Exp(-Math.Max(0, age) * 10);
                    if (stay > 0.5f && In(age, 0, 0.1f)) Put(o, FxShape.Glint, GunnerPowder, 17, 2, mx, my, 1 - age * 6, 0, true);
                    // Every mouth at once, the middle one longest: a wall of fire hanging off the rank.
                    if (stay > 0.5f) GunnerTongue(o, age, 0, 0.3f, 72 - 8 * out_, mx, my - 2, 270 + 5 * (i - 3), i, 0.95f);
                }
                // Broken off, the fire goes out of it with the rest.
                if (stay < 0.5f) step = 0;
                float gone = Math.Max(left, U(t, GunnerAll + 0.25f + 0.04f * out_, GunnerAll + 0.75f));
                // The whole rank is seen as it comes; after that, the ones whose turn it is.
                float shown = t < 0.9f ? 0.9f : 0.28f + 0.55f * (1 - U(near, 0.1f, 0.4f));
                if (t is > 0.9f and < 1.1f) shown = Math.Max(shown, 0.9f - 3.1f * (t - 0.9f));
                GunnerPiece(o, SkillFxArt.GunMuzzle, step, 72 - 8 * out_, mx, my + kick - 24 * (1 - up), 0, shown * up, gone, 0, step == 2 ? GunnerFar : step == 1 ? GunnerDeep : GunnerShade);
            }
            // The gunner's own brass, heaping up on the floor behind the heels; it lies there whether the stand is broken or not.
            for (int i = 0; i < 20; i++)
            {
                float at = GunnerOpens + 0.17f * i, far = 8 + 18 * Rnd(seed, i, 734), wide = 12 * (Rnd(seed, i, 735) - 0.5f);
                if (left > 0.5f) break;
                GunnerBrass(o, t, at, Math.Min(GunnerStays - 0.05f, at + 1.6f), 0, Body + 3, -dx * far - dy * wide, -5 - dy * far * 0.7f + dx * wide * 0.6f, 14, seed + i);
            }
            // The whole rank at once: one broad light under it, sparks out over the field from both wings, smoke going up.
            if (stay > 0.5f)
            {
                Warmth(o, GunnerPowder, t, GunnerAll, 0.85f, 448, bx, by - 20, stay);
                Warmth(o, GunnerPowder, t, GunnerAll, 0.5f, 288, bx, by - 10, stay);
                for (int s = -1; s <= 1; s += 2) Burning(o, GunnerPowder, 16, t, GunnerAll, 130, seed + 60 + s, bx + s * GunnerRank * 1.5f, by, 200, 270);
                FxLayers.Plumes(o, 8, t, GunnerAll + 0.08f, 120, seed + 63, bx, by + 18);
            }
            if (stay > 0.5f)
            {
                for (int k = 0; k < GunnerBlows; k += 2) Quake(o, t, GunnerOpens + GunnerBeat * k, 0.12f, 0.05f);
                Quake(o, t, GunnerAll, 0.6f, 0.16f);
            }
        }

        // What the gunner's own gun does in the stand: every blow throws fire and light down the fan it really fires over (15
        // degrees to each side), longer from one to the next, and the last one fills it. It lies on the floor: the rounds and
        // whoever they strike are seen over it.
        static void GunnerStand(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 14, hy = Body + dy * 14;
            int seed = c.Seed;
            for (int k = 0; k < GunnerBlows; k++)
            {
                float at = GunnerOpens + GunnerBeat * k, grown = k / (GunnerBlows - 1f), lean = k % 3 == 0 ? 0 : k % 3 == 1 ? 9 : -9;
                if (t < at || t > at + 0.5f) continue;
                Warmth(o, GunnerPowder, t, at, 0.42f, 144 + 112 * grown, dx * (34 + 18 * grown), dy * (34 + 18 * grown), 0.8f + 0.2f * grown);
                GunnerTongue(o, t, at, 0.15f, 40 + 40 * grown, hx, hy, face + lean, k, 0.95f);
                FxLayers.Embers(o, GunnerPowder, 4 + (int)(4 * grown), t, at, 50 + 50 * grown, seed + 200 + k, hx, hy, 34, face, 0.26f);
                // The heels give a little more each time.
                Puffs(o, GunnerDust, 2, t, at, at + 0.3f, 3, 12 + 8 * grown, seed + k, 7, 0.55f, -dx * 7, -dy * 7 - 1, 2);
            }
            if (t < GunnerAll) return;
            for (int i = -1; i <= 1; i++) GunnerTongue(o, t, GunnerAll + 0.015f * Math.Abs(i), 0.3f, i == 0 ? 128 : 104, hx, hy, face + 15 * i, 3 + i, 0.95f);
            GunnerTongue(o, t, GunnerAll, 0.1f, 48, hx, hy, face, 2, 1, false);
            Warmth(o, GunnerPowder, t, GunnerAll, 0.8f, 352, dx * 76, dy * 76, 1);
            Burning(o, GunnerPowder, 26, t, GunnerAll, 170, seed + 231, hx, hy, 44, face);
            Spray(o, GunnerPowder, SkillFxArt.Motes, t, GunnerAll, 0.85f, 288, dx * 70, dy * 70, seed, 0.9f, true);
            // Dust rolled off to both sides and behind, and the floor cracked under the feet that held.
            FxLayers.Splits(o, GunnerPowder, 7, t, GunnerAll, GunnerAll + 0.8f, 46, seed + 5, -dx * 6, -dy * 6 - 2);
            Roller(o, GunnerDust, 11, t, GunnerAll, 0.7f, 30, 92, 44, seed + 6, -dx * 10, -dy * 10, 0.8f);
            FxLayers.Rubble(o, GunnerDust, 7, t, GunnerAll, 56, seed + 7, -dx * 12, -dy * 12);
        }

        // Whether the i-th of the rank speaks at the k-th blow: one at a time, two from the sixth, three from the tenth.
        static bool GunnerSpeaks(int k, int i)
        {
            int many = k < 5 ? 1 : k < 9 ? 2 : 3;
            for (int j = 0; j < many; j++) if (GunnerOrder[(k * many + j * (many == 3 ? 2 : 3) + (k > 4 ? 2 : 0)) % 7] == i) return true;
            return false;
        }

        // ---- The decisive shot: a long gun laid along the sight ----

        // How long the gun is and where its middle lies ahead of the one who holds it.
        const float GunnerLong = 256, GunnerLies = 10;

        static void GunnerGreatAim(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, stay = GunnerStood(c);
            if (stay <= 0.03f) return;
            const float cocked = 0.86f, locks = 1f, apart = 0.11f;
            Night(o, FxRamp.Night, t, 0, 0.3f, GunnerDraws, 0.04f, 0.45f * stay);
            // The gun: laid down piece by piece from the butt, each driven up against the last. Dark and half seen: the
            // gunner is in front of it.
            float seat = 0;
            int step = 0;
            for (int k = 0; k < 4; k++)
            {
                float age = t - 0.16f - 0.14f * k;
                if (age < 0) break;
                step = k + 1;
                seat = -6 * (float)Math.Exp(-age * 22);
            }
            if (t >= 0.1f)
            {
                float shiver = In(t, cocked, cocked + 0.2f) ? 2 * (float)(Math.Exp(-(t - cocked) * 20) * Math.Cos((t - cocked) * 70)) : 0, at = GunnerLies + seat + shiver;
                GunnerPiece(o, SkillFxArt.GunRifle, step, GunnerLong, dx * at, Body + dy * at, face, 0.72f * U(t, 0.1f, 0.2f) * stay, 1 - stay, t >= cocked ? 1 : 0, GunnerShade);
            }
            // Its locks, from the breech to the mouth, one after another: when the last is lit it goes.
            for (int k = 0; k < 4; k++)
            {
                float at = locks + apart * k, u = t - at, d = GunnerLies + GunnerLong * (-0.2f + 0.2f * k);
                if (u < 0) break;
                float glow = u < 0.07f ? 1 : 0.6f;
                Put(o, FxShape.Streak, GunnerPowder, 9, u < 0.07f ? 3 : 2, dx * d, Body + dy * d, stay * glow, face + 90);
                if (u < 0.09f) Put(o, FxShape.Glint, GunnerPowder, 13, 2, dx * d, Body + dy * d, stay);
                // Each throws sparks up and lays its light on the floor, and the light stays.
                GunnerSparks(o, 5, t, at, dx * d, Body + dy * d, 90, 150, 26, c.Seed + k);
                Lit(o, GunnerPowder, 72, dx * d, dy * d, stay * (u < 0.07f ? 0.9f : 0.5f));
            }
            // Where the hands' own gun meets the line.
            float near = U(t, 1.3f, GunnerDraws);
            // Motes drawn along the barrel to the mouth, quicker and quicker.
            if (t > 0.3f)
                for (int i = 0; i < 9; i++)
                {
                    float go = Frac(t * (0.9f + 0.5f * U(t, 0.3f, GunnerDraws)) + i / 9f), d = GunnerLies + GunnerLong * (-0.5f + 0.5f * go), off = (i % 2 == 0 ? 1 : -1) * (14 + 8 * Rnd(c.Seed, i, 748)) * (1 - go);
                    Put(o, FxShape.Streak, GunnerPowder, 5 + (int)(4 * go), go > 0.6f ? 2 : 1, dx * d - dy * off, Body + dy * d + dx * off, stay * go * U(t, 0.3f, 0.6f), face);
                }
            if (near > 0) Put(o, FxShape.Glint, GunnerPowder, near < 0.5f ? 9 : 15, 2, dx * 16, Body + 2 + dy * 16, stay * (0.5f + 0.5f * near));
        }

        static void GunnerGreatShot(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 16, hy = Body + dy * 16, far = Math.Max(64, c.Length);
            // Points the slug flies in a second (24 tiles), and half the width it strikes over (0.75 tile).
            const float speed = 384, half = 12;
            int seed = c.Seed;
            Night(o, FxRamp.Night, t, 0.06f, 0.1f, 0.3f, 0.4f, 0.35f);
            // The field lit once, and no longer than the line.
            Blaze(o, GunnerPowder, t, 0, 0.1f, 1);
            // The gun leaps back and goes to pieces where it stops, still behind the gunner.
            float at = GunnerLies - 26 * Out(U(t, 0, 0.1f)) + 8 * U(t, 0.2f, 0.6f);
            GunnerPiece(o, SkillFxArt.GunRifle, 6, GunnerLong, dx * at, Body + dy * at, face, 0.72f, U(t, 0.4f, 0.95f), 0, t < 0.08f ? GunnerFar : GunnerShade);
            // One thin white line.
            Slash(o, GunnerPowder, t, 0, 0.1f, far, 1, hx + dx * far / 2, hy + dy * far / 2, face);
            // The floor takes the fire's colour at the mouth and then all along the way it went.
            Warmth(o, GunnerPowder, t, 0, 0.95f, 448, hx + dx * 30, hy - Body + dy * 30, 1);
            Warmth(o, GunnerPowder, t, 0, 0.4f, 256, hx + dx * 24, hy - Body + dy * 24, 1);
            Wake(o, GunnerPowder, t, speed, far, 192, dx * 16, dy * 16, dx, dy, 0.85f, 1);
            // The ground goes up along both sides of it, and where the slug ends it breaks.
            Furrow(o, GunnerDust, t, speed, far, half + 4, 48, dx * 16, dy * 16, dx, dy, seed + 30);
            Spray(o, GunnerPowder, SkillFxArt.Outward, t, 0, 0.55f, 320, hx + dx * 40, hy - Body + dy * 40, seed, 0.95f, true);
            Spray(o, GunnerPowder, SkillFxArt.Motes, t, 0.1f, 1.1f, 320, hx + dx * 90, hy - Body + dy * 90, seed + 1, 0.9f, true);
            FxLayers.Splits(o, GunnerPowder, 9, t, 0, 1.2f, 74, seed + 2, -dx * 4, -dy * 4 - 2);
            for (int s = -1; s <= 1; s += 2)
            {
                GunnerTongue(o, t, 0, 0.26f, 128, hx, hy, face + 24 * s, 4 + s, 0.95f);
                GunnerTongue(o, t, 0, 0.16f, 56, hx, hy, face + 75 * s, 1 + s, 0.9f, false);
                GunnerTongue(o, t, 0.01f, 0.2f, 56, hx, hy, face + 62 * s, 5 + s, 0.95f);
            }
            GunnerTongue(o, t, 0, 0.3f, 192, hx, hy, face);
            GunnerTongue(o, t, 0, 0.1f, 56, hx, hy, face, 0, 1, false);
            Burning(o, GunnerPowder, 34, t, 0, 190, seed, hx, hy, 80, face);
            Roller(o, GunnerDust, 11, t, 0, 0.8f, 30, 84, 52, seed + 9, -dx * 62, -dy * 62, 0.8f);
            GunnerBanks(o, 5, t, 0.08f, 1.1f, -dx * 30, 14 - dy * 24, 40, 10, 64, seed, 34, 0.6f, true);
            FxLayers.Rubble(o, GunnerDust, 10, t, 0.02f, 78, seed, -dx * 18, -dy * 18);
            // What still burns when it is over, floating up off both sides of the line.
            for (int i = 0; i < 14; i++)
            {
                float d = 20 + (far - 20) * Rnd(seed, i, 749), when = 0.3f + 0.5f * Rnd(seed, i, 750), u = U(t, when, when + 0.9f);
                if (u <= 0 || u >= 1) continue;
                float off = (i % 2 == 0 ? 1 : -1) * (half + 10 * Rnd(seed, i, 751));
                Put(o, FxShape.Ember, GunnerPowder, 3, u < 0.5f ? 0 : 1, hx + dx * d - dy * off + 3 * (float)Math.Sin(u * 6 + i), hy + dy * d + dx * off + 30 * u, 1 - u * u, 90);
            }
            GunnerGrains(o, 7, t, 0, 0.3f, hx, hy, face, 44, 60, seed);
            // What the slug leaves: the middle clears behind it, and heat lies in pieces along both edges of its true width.
            int count = Math.Min(28, (int)(far / 9));
            for (int i = 0; i < count; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float d = (i + 0.3f + 0.6f * Rnd(seed, i * 2 + s, 742)) * far / count, when = d / speed, until = when + 0.34f + 0.4f * Rnd(seed, i * 2 + s, 743);
                    if (!In(t, when, until)) continue;
                    float u = U(t, when, until);
                    Put(o, FxShape.Streak, GunnerPowder, 7 + (int)(11 * Rnd(seed, i * 2 + s, 744)), u < 0.3f ? 3 : u < 0.65f ? 2 : 1, hx + dx * d - dy * half * s, hy + dy * d + dx * half * s, 1 - u * u, face);
                }
            // Smoke over and under it, never along it.
            for (int i = 0; i < 10; i++)
            {
                float d = (i + 0.5f) * Math.Min(far, 200) / 10, when = 0.12f + d / speed, u = U(t, when, when + 0.75f);
                if (u <= 0 || u >= 1) continue;
                float off = (i % 2 == 0 ? 1 : -1) * (half + 4 + 14 * Out(u));
                Put(o, FxShape.Smoke, GunnerSmoke, 11, (int)(u * 3.9f), hx + dx * d - dy * off, hy + dy * d + dx * off + 4 * u, 0.5f * (1 - u));
            }
            // The empty, thrown out over the shoulder.
            float ex = -dx * 34 + (Math.Abs(dx) < 0.3f ? 34 : 0), ey = -6 - dy * 26;
            GunnerEmpty(o, t, 0.96f, 1.42f, 1.9f, 48, -dx * 8, Body + 8, ex, ey, 30, dx < 0 ? -560 : 560, false, 0);
            Puffs(o, GunnerDust, 4, t, 1.42f, 1.8f, 3, 12, seed + 4, 6, 0.5f, ex, ey - 4, 3);
            Quake(o, t, 0, 0.7f, 0.15f);
            Quake(o, t, 1.42f, 0.12f);
        }
    }
}
