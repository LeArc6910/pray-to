using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the hunter's effects (Docs/PlayerMotion.md 4), laid before the dust and bits. What the hunter
    // sets is small and lies low; what it means to whoever walks there is drawn here: hoops as wide as a room, a net over
    // the whole of a clearing, a ring of stakes with chain between them, and jaws of iron out of the ground.
    // All of it is made: riveted, hinged, knotted. Nothing here is a beast but the pack, and the pack only drives.
    static partial class SkillFx
    {
        // Seen as deep in the ground or behind, so the hunter stands out before it.
        const uint HunterFar = 0xB4BED2u, HunterDeep = 0x8E9AB4u, HunterShade = 0x646E8Cu;

        // ---- the class's great pieces ----

        // One great piece. How far it has worn away is 0 to 1; it comes apart in the picture and only pales a little.
        static void HunterPiece(List<FxStamp> o, FxRamp ramp, int kind, float size, float x, float y, float alpha = 1, float gone = 0, float angle = 0, bool ground = true, uint tint = 0)
        {
            if (gone >= 1 || alpha <= 0) return;
            int worn = gone <= 0 ? 0 : 1 + (int)(2.9f * gone);
            Put(o, FxShape.OfHunter, ramp, SkillFxArt.Wide(size), SkillFxArt.HunterFrame(kind, worn), x, y, alpha * (1 - 0.45f * gone), angle, ground, tint);
        }

        // The ground lit by a blow, brightest at once and gone soon after: hide is a dark thing, and this is what shows it.
        static void HunterGlow(List<FxStamp> o, FxRamp ramp, float t, float at, float life, float wide, float x, float y, float alpha = 1)
        {
            if (In(t, at, at + life)) Aura(o, ramp, wide * (0.8f + 0.2f * Out(U(t, at, at + 0.08f))), x, y, alpha * (1 - U(t, at + 0.06f, at + life)), true);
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
            HunterStands(o, HunterHide, kind, size, x0 + (x1 - x0) * u, y0 + (y1 - y0) * u + 5 * Math.Abs(Sin(stride * 90)), alpha * Math.Min(1, 6 * u + 0.2f), U(u, 0.8f, 1), ground, tint);
        }

        // ---- the use of a skill ----

        static void HunterGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 9, hy = Body + dy * 8;
            int seed = c.Seed;
            switch (skill)
            {
                case "snare":
                {
                    // The loop goes out open, turning, and lies down round the place; its end comes back to the hand.
                    float out_ = Out(U(t, 0.03f, 0.14f)), far = 12 + 26 * out_, gone = U(t, 0.36f, 0.72f);
                    Aura(o, HunterHide, 128, dx * far, dy * far, 0.8f * (1 - U(t, 0.2f, 0.6f)), true, true);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterNoose + (t < 0.26f ? 0 : 1), 64 + 48 * out_, dx * far, dy * far, 1, gone, face + 180 + 70 * (1 - U(t, 0.03f, 0.16f)));
                    Surge(o, HunterHide, t, 0.12f, 0.36f, 58, dx * 34, dy * 34);
                    Flare(o, HunterHide, t, 0.26f, 0.2f, 64, dx * 36, dy * 36 + 2, seed, 0.9f, true);
                    break;
                }
                case "bear_trap":
                {
                    // Forced open against its springs, and the boot sets the catch.
                    float x = dx * 22, y = dy * 22;
                    Aura(o, HunterHide, 144, x, y, 0.85f * (1 - U(t, 0.3f, 0.7f)), true, true);
                    HunterJaws(o, HunterHide, t, 0.02f, 0.24f, false, 0.42f, 0.36f, 128, x, y);
                    Surge(o, HunterHide, t, 0.05f, 0.3f, 44, x, y);
                    Surge(o, HunterIron, t, 0.25f, 0.4f, 70, x, y);
                    Flare(o, HunterIron, t, 0.25f, 0.2f, 88, x, y + 6, seed, 0.9f, true);
                    Quake(o, t, 0.25f, 0.08f);
                    break;
                }
                case "hunters_shot":
                {
                    // Three barbs, and the chain that runs out after each of them.
                    Aura(o, HunterHide, 128, hx + dx * 18, hy + dy * 18, 0.8f * (1 - U(t, 0.24f, 0.58f)), true);
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.05f + 0.09f * i, turn = face + (i == 0 ? 0 : i == 1 ? 9 : -9), out_ = Out(U(t, at, at + 0.09f)), gone = U(t, at + 0.12f, at + 0.34f), far = 14 + 74 * out_;
                        if (!In(t, at, at + 0.34f)) continue;
                        HunterLink(o, HunterHide, 1, t, hx + Cos(turn) * (10 + 30 * gone), hy + Sin(turn) * (10 + 30 * gone), hx + Cos(turn) * far, hy + Sin(turn) * far, 1, gone, 1.2f);
                        HunterPiece(o, HunterHide, SkillFxArt.HunterScrap + SkillFxArt.ScrapTooth, 24, hx + Cos(turn) * (far + 8), hy + Sin(turn) * (far + 8), 1, gone, turn);
                        Flare(o, HunterHide, t, at, 0.14f, 48 + 14 * i, hx + dx * 12, hy + dy * 12, seed + i, 0.8f, true);
                    }
                    Surge(o, HunterHide, t, 0.05f, 0.36f, 48);
                    Surge(o, HunterHide, t, 0.23f, 0.4f, 66);
                    break;
                }
                case "net_throw":
                {
                    // It swells as it leaves the hands, and is gone out of them.
                    float out_ = Out(U(t, 0.05f, 0.26f)), far = 12 + 26 * out_;
                    Aura(o, HunterHide, 144, hx + dx * 26, hy + dy * 26, 0.85f * (1 - U(t, 0.2f, 0.6f)), true);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterNet + (t < 0.08f ? SkillFxArt.NetRolled : SkillFxArt.NetFlies), t < 0.08f ? 48 : 64 + 48 * out_, hx + dx * far, hy + dy * far, 0.95f, U(t, 0.16f, 0.46f), face);
                    Surge(o, HunterHide, t, 0.09f, 0.4f, 62);
                    Surge(o, HunterHide, t, 0.22f, 0.42f, 78, dx * 24, dy * 24);
                    break;
                }
                case "thorn_fence":
                {
                    // A palisade bursts up along the line, from the middle outward, and what is left of it is the fence.
                    float x = dx * 32, y = dy * 32;
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.62f, 0.4f, 0.52f);
                    Aura(o, HunterHide, 192, x, y, 0.85f * (1 - U(t, 0.4f, 0.95f)), true, true);
                    HunterGlow(o, HunterHide, t, 0.16f, 0.36f, 256, x, y + 8);
                    HunterGlow(o, HunterIron, t, 0.16f, 0.26f, 256, x, y + 8);
                    int down = dx >= 0 ? -1 : 1;
                    for (int k = -3; k <= 3; k++)
                    {
                        // From the back forward, whichever way the line runs.
                        int i = k * down;
                        float side = i * (15 - 3 * Math.Abs(dx)), at = 0.1f + 0.03f * Math.Abs(i), up = Out(U(t, at, at + 0.08f)), tall = 80 - 14 * Math.Abs(dx) - 8 * Math.Abs(i) + 8 * Rnd(seed, i + 4, 841), px = x - dy * side, py = y + dx * side;
                        if (t < at) continue;
                        // Seen end on they would stand one behind another, so they are crossed, as a barrier's are.
                        float cross = (i & 1) == 0 ? 34 * Math.Abs(dx) : -34 * Math.Abs(dx);
                        HunterPiece(o, HunterHide, SkillFxArt.HunterStake + ((i + 7) & 3), tall, px - Sin(cross) * tall * 0.3f, py + tall * (0.42f - 0.4f * (1 - up)) * Cos(cross), Math.Min(1, 0.3f + up), U(t, 0.46f + 0.03f * Math.Abs(i), 0.95f), cross, true, HunterFar);
                    }
                    Surge(o, HunterHide, t, 0.06f, 0.3f, 46, dx * 10, dy * 10);
                    Surge(o, HunterHide, t, 0.16f, 0.5f, 120, x, y);
                    Tide(o, HunterHide, t, 0.16f, 0.4f, 0.4f, 2);
                    Flare(o, HunterHide, t, 0.16f, 0.24f, 128, x, y + 8, seed, 0.8f, true);
                    Roller(o, HunterDust, 7, t, 0.18f, 0.65f, 20, 66, 48, seed, x, y);
                    Quake(o, t, 0.16f, 0.16f);
                    break;
                }
                case "decoy":
                {
                    // A man of straw three times their height gets up behind the small one, and shakes its bell at all of them.
                    float x = dx * 26, y = 4 + dy * 20, up = Out(U(t, 0.1f, 0.24f));
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.72f, 0.42f, 0.52f);
                    Aura(o, FxRamp.Gold, 176, x, y + 30, 0.7f * U(t, 0.08f, 0.2f) * (1 - U(t, 0.6f, 1.1f)), true);
                    if (t > 0.1f) HunterStands(o, HunterHide, SkillFxArt.HunterStraw + (t < 0.24f ? 0 : (int)((t - 0.24f) / 0.12f) % 4 == 0 ? 1 : (int)((t - 0.24f) / 0.12f) % 4 == 2 ? 2 : 0), 32 + 24 * up, x, y - 6 - 30 * (1 - up), 0.4f + 0.6f * up, U(t, 0.76f, 1.16f), true, HunterFar);
                    HunterGlow(o, FxRamp.Gold, t, 0.24f, 0.34f, 224, x, y);
                    HunterGlow(o, FxRamp.Gold, t, 0.48f, 0.26f, 176, x, y, 0.8f);
                    Surge(o, HunterHide, t, 0.1f, 0.36f, 56, x, dy * 26);
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.24f + 0.24f * i;
                        Surge(o, FxRamp.Gold, t, at, 0.42f, 80 + 28 * i, x, y, true, 0.85f);
                        if (i < 2) Tide(o, FxRamp.Gold, t, at, 0.22f, 0.27f + 0.04f * i, 2);
                    }
                    Roller(o, HunterDust, 6, t, 0.12f, 0.6f, 16, 58, 44, seed, x, dy * 26);
                    Flare(o, FxRamp.Gold, t, 0.24f, 0.24f, 80, x, y + 4, seed, 0.6f, true);
                    Quake(o, t, 0.12f, 0.1f);
                    break;
                }
                case "hunter_roll":
                {
                    // One hoop after another falls open where the roll has been.
                    float L = Math.Max(24, c.Length);
                    Night(o, FxRamp.Night, t, 0, 0.05f, 0.5f, 0.42f, 0.5f);
                    Aura(o, HunterHide, 160, -dx * L * 0.4f, -dy * L * 0.4f, 0.8f * (1 - U(t, 0.3f, 0.85f)), true, true);
                    HunterLink(o, HunterHide, 0, t, -dx * L, -dy * L, -dx * L * (1 - Out(U(t, 0.02f, 0.24f))), -dy * L * (1 - Out(U(t, 0.02f, 0.24f))), 0.9f, U(t, 0.4f, 0.8f));
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.05f + 0.1f * i, far = -L * (1 - 0.36f * i);
                        HunterJaws(o, HunterHide, t, at, 0.12f, false, 0.52f + 0.05f * i, 0.36f, 80 + 16 * i, dx * far, dy * far, 1, HunterFar);
                        Surge(o, i == 1 ? HunterIron : HunterHide, t, at + 0.08f, 0.36f, 44 + 12 * i, dx * far, dy * far);
                    }
                    Bank(o, HunterDust, 72, -dx * L * 0.5f, -dy * L * 0.5f + 8, seed & 3, Math.Min(3, (int)(t * 5)), In(t, 0.04f, 0.8f) ? 0.7f * (1 - U(t, 0.1f, 0.8f)) : 0, true);
                    HunterGlow(o, HunterHide, t, 0.3f, 0.3f, 176, -dx * 8, -dy * 8, 0.9f);
                    Surge(o, HunterHide, t, 0.3f, 0.45f, 92);
                    Tide(o, HunterHide, t, 0.05f, 0.24f, 0.2f);
                    Tide(o, HunterHide, t, 0.3f, 0.3f, 0.22f, 2);
                    Roller(o, HunterDust, 6, t, 0.29f, 0.6f, 12, 52, 44, seed);
                    Quake(o, t, 0.3f, 0.12f);
                    break;
                }
                case "blast_trap":
                {
                    // The hoop under the lid of powder: opened, struck twice, and the spark let go round it.
                    float x = dx * 22, y = dy * 22;
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.95f, 0.42f, 0.58f);
                    Aura(o, HunterHide, 240, x, y, 0.9f * (1 - U(t, 0.8f, 1.35f)), true, true);
                    HunterJaws(o, HunterHide, t, 0.01f, 0.13f, false, 0.98f, 0.4f, 224, x, y, 1, HunterFar);
                    Surge(o, HunterHide, t, 0.05f, 0.4f, 90, x, y);
                    Tide(o, HunterHide, t, 0.05f, 0.3f, 0.22f);
                    for (int i = 0; i < 2; i++)
                    {
                        float at = 0.15f + 0.09f * i;
                        Flare(o, HunterIron, t, at, 0.22f, 96 + 56 * i, x, y + 8, seed + i, 0.9f, true);
                        Surge(o, HunterIron, t, at, 0.4f, 70 + 44 * i, x, y);
                    }
                    // The catch goes down: it is set.
                    Surge(o, HunterHide, t, 1.0f, 0.4f, 150, x, y);
                    Tide(o, HunterHide, t, 1.0f, 0.36f, 0.26f);
                    Flare(o, HunterIron, t, 1.0f, 0.22f, 112, x, y + 6, seed + 3, 0.9f, true);
                    Roller(o, HunterDust, 6, t, 0.06f, 0.6f, 30, 92, 48, seed, x, y);
                    Drift(o, HunterHide, SkillFxArt.Motes, t, 0.7f, 1.4f, 192, 30, x, y + Body);
                    Quake(o, t, 0.05f, 0.14f);
                    Quake(o, t, 1.0f, 0.2f);
                    break;
                }
                case "hunting_instinct":
                {
                    // A print far too large for anything that could have left it, and a heart that goes with it: three beats.
                    float x = c.AwayX, y = c.AwayY;
                    Night(o, FxRamp.Night, t, 0, 0.07f, 1.08f, 0.5f, 0.6f);
                    Aura(o, HunterHide, 320, x, y, 0.95f * (1 - U(t, 0.9f, 1.55f)), true, true);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = k == 0 ? 0.05f : k == 1 ? 0.36f : 0.7f, swell = 1 - U(t, at, at + 0.22f);
                        if (In(t, at, k == 0 ? 0.36f : k == 1 ? 0.7f : 1.58f))
                        {
                            HunterPiece(o, HunterHide, SkillFxArt.HunterPaw, 144 + 16 * k + 16 * swell, x, y - 6, 0.62f + 0.3f * swell, k < 2 ? 0 : U(t, 0.98f, 1.56f), 0, true, HunterDeep);
                            Aura(o, HunterHide, 176 + 24 * k, x, y, 0.75f * swell, true, true);
                        }
                        HunterGlow(o, HunterHide, t, at, 0.34f, 176 + 40 * k, x, y, 0.8f + 0.1f * k);
                        Surge(o, HunterHide, t, at, 0.46f + 0.08f * k, 84 + 44 * k, x, y);
                        Tide(o, HunterHide, t, at, 0.32f, 0.22f + 0.07f * k, 2);
                        Quake(o, t, at, 0.08f + 0.06f * k);
                    }
                    // Two of the old pack go by at the edge of sight.
                    HunterRuns(o, t, 0.4f, 1.15f, x - 150, y + 38, x + 40, y + 56, 64, seed, 0.8f, HunterDeep);
                    HunterRuns(o, t, 0.55f, 1.3f, x + 150, y + 30, x - 30, y + 62, 56, seed + 2, 0.8f, HunterDeep);
                    Drift(o, HunterHide, SkillFxArt.Motes, t, 0.4f, 1.6f, 256, 34, x, y + Body);
                    break;
                }
                case "trap_volley":
                {
                    // Three at once out of one fist, each on its chain; they bite the ground one after another.
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.95f, 0.42f, 0.56f);
                    Aura(o, HunterHide, 288, dx * 40, dy * 40, 0.9f * (1 - U(t, 0.8f, 1.35f)), true, true);
                    for (int k = -1; k <= 1; k++)
                    {
                        // The farthest back is laid first.
                        int i = dx >= 0 ? -k : k;
                        float way = face + 30 * i, land = 0.36f + 0.09f * (i + 1), u = U(t, 0.12f, land), far = 14 + 50 * u, x = Cos(way) * far, y = Sin(way) * far, up = 26 * 4 * u * (1 - u);
                        if (t < 0.12f) continue;
                        HunterLink(o, HunterHide, 0, t, hx, hy, x, y + 4 + up, 0.95f, U(t, land + 0.08f, land + 0.5f), t > land ? 0 : 1);
                        if (t < land) HunterPiece(o, HunterHide, SkillFxArt.HunterHoop + 2, 56 + 24 * u, x, y + 8 + up, 1, 0, 540 * u * (i < 0 ? -1 : 1), true, HunterFar);
                        else
                        {
                            // The rope that came with it lies round it, and is drawn a little tighter.
                            HunterPiece(o, HunterHide, SkillFxArt.HunterNoose + (t < land + 0.3f ? 0 : 1), 72 + 24 * Out(U(t, land, land + 0.1f)), x, y, 0.9f, U(t, 0.86f + 0.06f * i, 1.34f), way + 180, true, HunterDeep);
                            HunterJaws(o, HunterHide, t, land, 0.1f, false, 0.92f + 0.06f * i, 0.42f, 88, x, y, 1, HunterFar);
                        }
                        Surge(o, i == 0 ? HunterIron : HunterHide, t, land, 0.46f, 70 + 24 * (i + 1), x, y);
                        Flare(o, HunterIron, t, land, 0.2f, 88, x, y + 6, seed + i, 0.85f, true);
                        Tide(o, HunterHide, t, land, 0.28f, 0.16f + 0.05f * (i + 1), i == 1 ? 2 : 1);
                        Quake(o, t, land, 0.1f + 0.05f * (i + 1), 0.07f);
                        Roller(o, HunterDust, 3, t, land, 0.55f, 14, 44, 44, seed + 5 * i, x, y);
                    }
                    HunterGlow(o, HunterHide, t, 0.54f, 0.32f, 240, dx * 48, dy * 48);
                    Surge(o, HunterHide, t, 0.12f, 0.36f, 66);
                    Drift(o, HunterHide, SkillFxArt.Motes, t, 0.5f, 1.4f, 224, 30, dx * 40, Body + dy * 40);
                    break;
                }
                case "hunting_field":
                {
                    // Six chains come up out of the ground to the two fists, and are hauled, three pulls, and thrown down.
                    float x = c.AwayX, y = c.AwayY, let = 1.25f, gone = U(t, let, let + 0.4f);
                    Aura(o, HunterHide, 192, x, y, 0.8f * U(t, 0, 0.08f) * (1 - U(t, 1.3f, 1.9f)), true, true);
                    float pull = t < 0.31f ? 0.4f * U(t, 0.07f, 0.12f) : t < 0.55f ? 0.4f + 0.2f * Out(U(t, 0.36f, 0.46f)) : t < 0.8f ? 0.6f + 0.2f * Out(U(t, 0.6f, 0.7f)) : 0.8f + 0.2f * Out(U(t, 0.84f, 0.96f));
                    if (In(t, 0.07f, let + 0.4f))
                        for (int i = 0; i < 6; i++)
                        {
                            float way = 30 + 60 * i, far = 22 + 62 * pull;
                            HunterLink(o, HunterHide, 1, t, x + Cos(way) * 8, y + 6 + Sin(way) * 4, x + Cos(way) * far, y + Sin(way) * far * 0.7f, 1, gone, t < let ? 0.8f : 0, true, HunterFar);
                            FxLayers.Splits(o, HunterHide, 1, t, 0.1f + 0.02f * i, 1.4f, 14, seed + i, x + Cos(way) * far, y + Sin(way) * far * 0.7f);
                        }
                    for (int i = 0; i < 3; i++) Surge(o, HunterHide, t, 0.36f + 0.24f * i, 0.36f, 44 + 14 * i, x, y);
                    Surge(o, HunterHide, t, let, 0.55f, 120, x, y);
                    break;
                }
                case "drive_hunt":
                {
                    // The horn over them, blown twice; then the fist that calls the jaws.
                    float x = c.AwayX, y = c.AwayY, blow = In(t, 0.06f, 0.33f) || In(t, 0.39f, 0.78f) ? 1 : 0;
                    Aura(o, HunterHide, 192, x, y + 44, 0.85f * U(t, 0, 0.06f) * (1 - U(t, 0.8f, 1.2f)), true);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterHorn + (blow > 0 ? 1 : 0), 144 + 8 * blow, x, y + 52 + blow * Sin(t * 2600), U(t, -0.02f, 0.06f), U(t, 0.8f, 1.2f), 0, true, HunterFar);
                    for (int i = 0; i < 2; i++)
                    {
                        float at = 0.06f + 0.34f * i;
                        Surge(o, HunterHide, t, at, 0.5f, 100 + 50 * i, x, y + 40);
                        Flare(o, HunterHide, t, at, 0.24f, 112, x + 56, y + 78, seed + i, 0.8f, true);
                    }
                    Surge(o, HunterIron, t, 1.46f, 0.42f, 64, x, y);
                    Flare(o, HunterIron, t, 1.46f, 0.22f, 80, x, y + 14, seed, 0.9f, true);
                    break;
                }
            }
        }

        static float HunterGrandLife(string skill)
        {
            switch (skill)
            {
                case "thorn_fence": case "hunter_roll": return 1.0f;
                case "decoy": return 1.18f;
                case "blast_trap": case "trap_volley": return 1.4f;
                case "hunting_instinct": return 1.6f;
                case "hunting_field": return 1.95f;
                case "drive_hunt": return 1.9f;
                default: return -1;
            }
        }

        // ---- what it does to them ----

        static void HunterGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(8, c.Radius);
            int seed = c.Seed;
            switch (skill)
            {
                case "snare":
                {
                    int tight = Math.Min(3, (int)(4 * U(t, 0.01f, 0.14f)));
                    Aura(o, HunterHide, R * 5, 0, 0, 0.8f * (1 - U(t, 0.2f, 0.6f)), true, true);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterNoose + tight, Math.Max(80, R * 5), 0, 2, 1, U(t, 0.4f, 0.74f), 25 + 40 * (1 - U(t, 0, 0.14f)));
                    Surge(o, HunterHide, t, 0.14f, 0.36f, R * 2.2f);
                    break;
                }
                case "bear_trap":
                {
                    float size = Math.Max(80, R * 3.6f);
                    Aura(o, HunterHide, size * 1.3f, 0, 2, 0.85f * (1 - U(t, 0.25f, 0.7f)), true, true);
                    HunterJaws(o, HunterHide, t, 0, 0.07f, true, 0.46f, 0.4f, size * (1 + 0.1f * (1 - U(t, 0.06f, 0.14f))), 0, -2);
                    Surge(o, HunterIron, t, 0.06f, 0.4f, R * 2.4f);
                    Flare(o, HunterIron, t, 0.06f, 0.2f, size, 0, 8, seed, 0.9f, true);
                    Quake(o, t, 0.06f, Math.Min(0.2f, 0.06f + R / 320));
                    break;
                }
                case "hunters_shot":
                    Aura(o, HunterHide, 56, 0, 0, 0.8f * (1 - U(t, 0.05f, 0.4f)), true);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterNoose + Math.Min(3, 1 + (int)(3 * U(t, 0, 0.1f))), 48, 0, 0, 0.9f, U(t, 0.18f, 0.46f), c.Dir * Deg + 180);
                    break;
                case "net_throw":
                {
                    // Wide open an instant over all of them, then down on their backs, then drawn in.
                    float size = R * 2.35f;
                    Aura(o, HunterHide, R * 3, 0, 0, 0.8f * (1 - U(t, 0.3f, 0.8f)), true, true);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterNet + (t < 0.09f ? SkillFxArt.NetOpen : SkillFxArt.NetFallen), size * (1 - 0.1f * U(t, 0.3f, 0.42f)), 0, 12 * (1 - U(t, 0, 0.09f)), 1, U(t, 0.56f, 0.94f), 0, t >= 0.09f);
                    Surge(o, HunterHide, t, 0.06f, 0.42f, R * 1.7f);
                    Surge(o, HunterHide, t, 0.4f, 0.34f, R * 1.1f);
                    Roller(o, HunterDust, 6, t, 0.08f, 0.5f, R * 0.7f, R * 1.2f, 40, seed);
                    break;
                }
                case "decoy":
                {
                    // It goes up as it stood: one great man of straw, coming to pieces.
                    Aura(o, HunterHide, R * 4, 0, 10, 0.9f * (1 - U(t, 0.15f, 0.7f)), true);
                    HunterStands(o, HunterHide, SkillFxArt.HunterStraw + 1 + ((int)(t * 20) & 1), R * (1.7f + 0.5f * Out(U(t, 0, 0.3f))), 0, -4 + 10 * Out(U(t, 0, 0.4f)), 1, U(t, 0.06f, 0.6f), true, HunterFar);
                    Surge(o, HunterHide, t, 0, 0.5f, R * 2);
                    Surge(o, FxRamp.Gold, t, 0.12f, 0.5f, R * 2.5f, 0, 0, true, 0.8f);
                    Flare(o, FxRamp.Gold, t, 0, 0.26f, R * 3, 0, 10, seed, 0.9f, true);
                    Tide(o, HunterHide, t, 0, 0.34f, 0.24f);
                    Roller(o, HunterDust, 7, t, 0.03f, 0.7f, R * 0.4f, R * 1.5f, 48, seed);
                    Quake(o, t, 0, 0.2f);
                    break;
                }
                case "blast_trap":
                {
                    // The hoop is what flies: burst open, turned over in its own fire.
                    Aura(o, FxRamp.Powder, R * 6, 0, 6, 0.95f * (1 - U(t, 0.2f, 0.9f)), true);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterHoop + ((int)(t * 16) & 1), R * (3.2f + 1.4f * Out(U(t, 0, 0.4f))), 0, 8 + 60 * U(t, 0, 0.7f) * (1 - U(t, 0, 0.7f)) * 2, 1, U(t, 0.1f, 0.7f), 34 * Out(U(t, 0, 0.6f)), true, HunterFar);
                    Surge(o, FxRamp.Powder, t, 0, 0.5f, R * 2.4f);
                    Surge(o, HunterHide, t, 0.2f, 0.5f, R * 3);
                    Flare(o, FxRamp.Powder, t, 0, 0.28f, R * 5, 0, 8, seed, 1, true);
                    Column(o, FxRamp.Powder, t, 0.02f, 0.42f, 0, 0, R * 1.1f, 110, 0.85f, true);
                    Tide(o, FxRamp.Powder, t, 0, 0.36f, 0.4f, 2);
                    Roller(o, FxRamp.Smoke, 7, t, 0.05f, 0.95f, R * 0.5f, R * 2, 56, seed);
                    Quake(o, t, 0, 0.25f);
                    break;
                }
                case "drive_hunt":
                    HunterBite(c, t, o, R);
                    break;
            }
        }

        // ---- where it was put down ----

        static float HunterLater(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(24, c.Radius);
            switch (skill)
            {
                case "hunting_field": HunterGround(c, t, o, R); return 3.6f;
                case "drive_hunt": HunterPack(c, t, o, R); return 1.75f;
                default: return -1;
            }
        }

        // The hunting ground. It is made flat and made round: chain runs out to the rim, stakes come down on the ends of it,
        // the floor between them turns out to be a wheel of teeth, and when all is still the catch in the middle is set.
        static void HunterGround(in FxContext c, float t, List<FxStamp> o, float R)
        {
            const float runs = 0.08f, stakes = 0.4f, each = 0.075f, set = 1.25f, wears = 2.55f;
            const int posts = 8;
            int seed = c.Seed;
            float flat = 0.8f;
            Night(o, FxRamp.Night, t, 0, 0.16f, 2.3f, 0.7f, 0.68f);
            Aura(o, HunterHide, R * 3.6f, 0, 0, (t < set ? 0.35f + 0.4f * U(t, stakes, 1.1f) : 1) * U(t, 0, 0.2f) * (1 - U(t, 2.4f, 3.3f)), true, true);

            // The wheel under all of it: a seam, half drawn, all its teeth, and then the light in the pan.
            if (t > 0.3f)
            {
                int open = t < 0.62f ? 0 : t < 0.94f ? 1 : t < set ? 2 : 3;
                float wheel = R * 2.46f * (1 + (In(t, 0.62f, 0.68f) || In(t, 0.94f, 1.0f) ? 0.04f : In(t, set, set + 0.08f) ? 0.08f : 0));
                HunterPiece(o, HunterHide, SkillFxArt.HunterWheel + open, wheel, 0, R * 0.09f, U(t, 0.3f, 0.45f), U(t, wears, 3.4f), 0, true, t < set ? HunterFar : 0xFFFFFFu);
            }

            // Chain out along the ground, eight ways, then from stake to stake.
            for (int i = 0; i < posts / 2; i++)
            {
                float way = 22.5f + 90 * i, far = R * Out(U(t, runs + 0.03f * i, runs + 0.26f));
                if (t > runs) HunterLink(o, HunterHide, 1, t, Cos(way) * 6, Sin(way) * 5, Cos(way) * far, Sin(way) * far * flat, 1, U(t, 0.62f, 0.95f), t < 0.4f ? 1.2f : 0);
            }
            for (int k = 0; k < posts; k++)
            {
                // From the top of the ring down either side, so the near ones stand before the far.
                int i = (k & 1) == 0 ? k / 2 : -(k + 1) / 2;
                float way = 90 - 45 * i, next = way - 45, at = stakes + each * k, x = Cos(way) * R, y = Sin(way) * R * flat, taut = stakes + each * posts;
                float after = wears + 0.08f * (k * 3 % posts) / 2;
                if (t > taut) HunterLink(o, HunterHide, 1, t, x, y + 26, Cos(next) * R, Sin(next) * R * flat + 26, 1, U(t, after, after + 0.6f), In(t, taut, taut + 0.12f) || In(t, set, set + 0.3f) ? 1.6f : 0, true, t < set ? HunterFar : 0xFFFFFFu);
                // They are struck once more, all together, when it is set.
                float deep = t < set ? 0 : 8 * Out(U(t, set, set + 0.05f));
                HunterDriven(o, HunterHide, 4 + (k & 3), t, at, after, 0.6f, 80, x, y - deep, 1, HunterFar);
                Surge(o, k % 2 == 0 ? HunterHide : HunterIron, t, at, 0.34f, 26 + 3 * k, x, y);
                if (In(t, at, at + 0.4f)) Bank(o, HunterDust, 40, x, y + 6 * U(t, at, at + 0.4f), k, Math.Min(3, (int)((t - at) * 10)), 0.8f * (1 - U(t, at + 0.1f, at + 0.4f)), true);
                if (k % 2 == 1) Quake(o, t, at, 0.12f + 0.04f * k, 0.06f);
            }
            Tide(o, HunterHide, t, 0.62f, 0.3f, 0.2f);
            Tide(o, HunterHide, t, 0.94f, 0.26f, 0.28f);
            Surge(o, HunterIron, t, 0.62f, 0.44f, R * 1.15f);
            Surge(o, HunterHide, t, 0.94f, 0.3f, R * 1.4f);

            // Set: the one great blow, and then the hoops it woke, near the middle first.
            Blaze(o, HunterHide, t, set, 0.36f);
            Tide(o, HunterHide, t, set, 0.8f, 0.46f, 2);
            Tide(o, HunterIron, t, set, 0.26f, 0.1f, 2);
            Flare(o, HunterHide, t, set, 0.4f, R * 3.4f, 0, 6, seed, 1, true);
            HunterGlow(o, HunterHide, t, set, 0.6f, 448, 0, 4);
            Surge(o, HunterHide, t, set, 0.8f, R * 2.7f);
            Surge(o, HunterIron, t, set + 0.09f, 0.7f, R * 1.9f);
            Roller(o, HunterDust, 12, t, set, 1.0f, R * 0.7f, R * 1.9f, 64, seed);
            Quake(o, t, set, 0.75f, 0.16f);
            Quake(o, t, set + 0.16f, 0.35f, 0.14f);
            for (int i = 0; i < 9; i++)
            {
                bool near = i < 3;
                float at = near ? 1.62f + 0.03f * i : 1.94f + 0.035f * (i * 5 % 6), way = near ? 90 + 120 * i : 30 + 60 * (i - 3), far = R * (near ? 0.34f : 0.7f);
                HunterJaws(o, HunterIron, t, at, 0.1f, false, wears - 0.05f + 0.05f * i, 0.5f, near ? 56 : 48, Cos(way) * far, Sin(way) * far * flat - 4);
                if (In(t, at + 0.06f, at + 0.2f)) Put(o, FxShape.Glint, HunterIron, 11, 2, Cos(way) * far, Sin(way) * far * flat + 6, 1);
            }
            Surge(o, HunterHide, t, 1.66f, 0.5f, R * 0.8f);
            Tide(o, HunterHide, t, 1.66f, 0.3f, 0.2f);
            Surge(o, HunterHide, t, 2.0f, 0.6f, R * 1.4f);
            Tide(o, HunterHide, t, 2.0f, 0.4f, 0.24f);
            Quake(o, t, 1.66f, 0.2f);
            Quake(o, t, 2.0f, 0.3f);
            Spray(o, HunterHide, SkillFxArt.Shards, t, set, 0.7f, R * 4, 0, 6, seed);
            Drift(o, HunterHide, SkillFxArt.Motes, t, 1.5f, 3.6f, R * 3.4f, 40, 0, Body);
            HunterBits(o, 14, t, set, 0.9f, R * 0.3f, R * 1.7f, seed, 0, 4, 36, size: 10);
            HunterBits(o, 12, t, wears, 0.9f, R * 0.7f, R * 1.3f, seed + 3, 0, 10, 14, size: 12);
        }

        // The drive. It stands up and comes in: the horn, the pack out of the dark on every side, nearer at each blast,
        // the ground splitting between them, and two arms of iron rising out of it. The bite is its own (below).
        static void HunterPack(in FxContext c, float t, List<FxStamp> o, float R)
        {
            float end = c.Span > 0.2f ? Math.Min(c.Span, 1.5f) : 1.5f, late = end - 1.5f;
            int seed = c.Seed;
            // Lifted as they shut, so that the bite is seen in its own light.
            Night(o, FxRamp.Night, t, 0, 0.14f, end + 0.03f, 0.03f, 0.7f);
            Aura(o, HunterHide, 224, 0, 0, 0.6f * U(t, 0.3f, 0.9f) * (1 - U(t, end, end + 0.2f)), true, true);

            // The blasts go in, not out: they start at the edge of the drive and close on the middle.
            for (int i = 0; i < 4; i++)
            {
                float at = i == 0 ? 0.06f : i == 1 ? 0.4f : i == 2 ? 0.72f : 0.98f, u = U(t, at, at + 0.42f);
                if (u <= 0 || u >= 1) continue;
                float r = R * (1.25f - 0.2f * i) * (1 - 0.72f * u * u);
                Put(o, FxShape.Wave, HunterHide, SkillFxArt.Wide(2 * r), u < 0.7f ? 0 : 1, 0, 0, 0.45f + 0.5f * u, 0, true);
                for (int k = 0; k < 8; k++) if (i > 0) Put(o, FxShape.Streak, HunterHide, 14 + 2 * i, 2, Cos(45 * k + 20 * i) * r, Sin(45 * k + 20 * i) * r * 0.8f, 0.9f * u, 45 * k + 20 * i + 180, true);
            }
            Tide(o, HunterHide, t, 0.06f, 0.3f, 0.16f);
            Tide(o, HunterHide, t, 0.4f, 0.3f, 0.22f);
            Tide(o, HunterHide, t, 0.72f, 0.28f, 0.28f);
            Quake(o, t, 0.4f, 0.14f);
            Quake(o, t, 0.72f, 0.22f);

            // The arms of the trap, up out of the split ground behind the last of the pack; then nothing moves.
            float up = Out(U(t, 0.98f + late, 1.2f + late));
            FxLayers.Splits(o, HunterHide, 7, t, 0.66f, 1.7f, 74, seed);
            // They are gone the instant they shut: the bite has its own pair.
            if (In(t, 0.98f + late, end + 0.05f))
            {
                HunterStands(o, HunterHide, SkillFxArt.HunterClaw + (t < 1.22f + late ? 0 : 1), 352, 0, -18 - 90 * (1 - up), Math.Min(1, 0.4f + up), 0, true, HunterDeep);
                Roller(o, HunterDust, 9, t, 0.98f + late, 0.6f, 40, 104, 56, seed, 0, -14);
                // The earth they pushed up lies along the foot of them.
                for (int i = 0; i < 7; i++) Bank(o, HunterDust, 40 + 32 * Rnd(seed, i, 853), -108 + 36 * i + 14 * Rnd(seed, i, 852), -40 + 6 * Rnd(seed, i, 851), i, 1, 0.9f * up, true, false, HunterShade);
            }
            Surge(o, HunterIron, t, 0.98f + late, 0.4f, 120, 0, -6);
            Tide(o, HunterIron, t, 0.98f + late, 0.26f, 0.22f);
            Quake(o, t, 0.98f + late, 0.4f, 0.12f);

            for (int wave = 0; wave < 3; wave++)
                for (int i = 0; i < 6; i++)
                {
                    // Each wave starts nearer than the one before it, and between those.
                    float at = 0.16f + 0.3f * wave + 0.02f * (i * 5 % 6), way = 60 * i + 30 * wave + 14, from = R * (1.2f - 0.22f * wave), to = R * (0.72f - 0.16f * wave);
                    HunterRuns(o, t, at, at + 0.44f, Cos(way) * from, Sin(way) * from * 0.75f, Cos(way) * to, Sin(way) * to * 0.75f, 72 + 8 * wave, seed + i, 1, wave == 2 ? HunterFar : HunterDeep);
                    if (In(t, at + 0.1f, at + 0.56f) && i % 2 == wave % 2)
                    {
                        float u = U(t, at + 0.1f, at + 0.56f), back = from - (from - to) * 0.5f * u;
                        Bank(o, HunterDust, 40, Cos(way) * back, Sin(way) * back * 0.75f, i, Math.Min(3, (int)(u * 4)), 0.6f * (1 - u), true);
                    }
                }
            for (int i = 0; i < 8; i++) HunterTracks(o, HunterHide, 4, t, 0.3f + 0.03f * i, 0.13f, 0.7f, Cos(45 * i) * R * 0.8f, Sin(45 * i) * R * 0.62f, 45 * i + 180, 0, 16);
        }

        // The jaws: two arms of iron taller than a house, shut on the middle. They bite, are drawn tight on their chains a
        // second time, stand an instant, and rust apart.
        static void HunterBite(in FxContext c, float t, List<FxStamp> o, float R)
        {
            const float shut = 0.05f, again = 0.46f, wears = 1.2f;
            int seed = c.Seed;
            float size = Math.Max(224, R * 7.3f), gone = U(t, wears, 2.3f), jolt = (In(t, shut, shut + 0.14f) || In(t, again, again + 0.12f) ? 2.4f : 0) * Sin(t * 5200);
            Night(o, FxRamp.Night, t, 0.1f, 0.12f, 1.25f, 0.75f, 0.7f);
            Aura(o, HunterHide, R * 6, 0, 20, 0.95f * (1 - U(t, 0.7f, 1.8f)), true);
            FxLayers.Splits(o, HunterHide, 9, t, 0, 2.3f, R * 2, seed);
            for (int k = -1; k < 2; k += 2)
                for (int i = 0; i < 2; i++)
                {
                    // Chain from the arms to the ground on either side, slack before the second pull.
                    float x = k * R * (3f - 0.5f * i), y = i == 0 ? -R * 0.2f : -R * 0.95f, hold = k * R * 1.15f;
                    HunterLink(o, HunterHide, i == 0 ? 2 : 1, t, hold, R * (1.2f - 0.7f * i) - (t < again ? 5 : 0), x, y, Math.Min(1, t * 14), U(t, wears - 0.1f + 0.1f * i, 1.9f), In(t, again, again + 0.3f) ? 2 : 0, true, HunterFar);
                }
            HunterStands(o, HunterHide, SkillFxArt.HunterClaw + (t < shut ? 2 : 3), size, jolt, -18 - (t < again ? 0 : 4 * U(t, again, again + 0.04f)), 1, gone, true, In(t, shut, shut + 0.12f) || In(t, again, again + 0.1f) ? 0xFFFFFFu : HunterFar);

            Blaze(o, HunterIron, t, shut, 0.34f);
            Tide(o, HunterHide, t, shut, 0.7f, 0.4f, 2);
            Flare(o, HunterIron, t, shut, 0.36f, R * 5, 0, 24, seed, 1);
            HunterGlow(o, HunterIron, t, shut, 0.34f, 448, 0, 10, 0.7f);
            HunterGlow(o, HunterHide, t, again, 0.5f, 352, 0, 20);
            Surge(o, HunterHide, t, shut, 0.8f, R * 4.6f);
            Surge(o, HunterIron, t, shut + 0.08f, 0.66f, R * 3.2f);
            Roller(o, HunterDust, 11, t, shut, 1.0f, R * 0.8f, R * 3, 64, seed, 0, -8);
            Quake(o, t, shut, 0.8f, 0.16f);
            Quake(o, t, shut + 0.16f, 0.4f, 0.12f);
            Surge(o, HunterIron, t, again, 0.6f, R * 2.6f);
            Tide(o, HunterIron, t, again, 0.4f, 0.26f);
            Flare(o, HunterIron, t, again, 0.26f, R * 3, 0, 40, seed + 1, 0.9f);
            Quake(o, t, again, 0.45f, 0.1f);
            Spray(o, HunterIron, SkillFxArt.Shards, t, shut, 0.6f, R * 6, 0, 24, seed);
            Drift(o, HunterHide, SkillFxArt.Motes, t, 0.7f, 2.5f, R * 6, 40, 0, 22);
        }
    }
}
