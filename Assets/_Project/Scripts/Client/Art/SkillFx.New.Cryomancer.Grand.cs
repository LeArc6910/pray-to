using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the cryomancer's effects (Docs/PlayerMotion.md 4): laid before the fine ice, so that is seen over
    // it. All of it grows, stands still, and breaks: a flake opening over the floor, stands of crystal as tall as trees, and
    // at the end everything gone in one crown of spikes. Nothing here swells smoothly for long, and none of it is a wall of squares.
    static partial class SkillFx
    {
        // ---- the class's great pieces ----

        static void CryomancerShape(List<FxStamp> o, int kind, int variant, int spent, float size, float x, float y, float alpha, float angle = 0, bool ground = true, uint tint = 0, FxRamp ramp = FxRamp.Cold)
        {
            int n = o.Count;
            Put(o, FxShape.OfCryomancer, ramp, SkillFxArt.Wide(size), SkillFxArt.IceFrame(kind, variant, spent), x, y, alpha, angle, ground);
            if (tint == 0 || o.Count == n) return;
            var last = o[n];
            last.Tint = tint;
            o[n] = last;
        }

        // How big something grown stands: in four jumps, the third past its size, then still.
        static float CryomancerJump(float t, float born) => t < born + 0.03f ? 0.4f : t < born + 0.06f ? 0.75f : t < born + 0.12f ? 1.1f : 1;

        // A stand of crystal, its foot at x, y: up in jumps, still, cracked for a while before it goes, then falling to pieces.
        // Turn swings it round its foot (0 straight up, 90 to the left).
        static void CryomancerSpire(List<FxStamp> o, float t, float born, float gone, float x, float y, float tall, int seed, float cracked = 0.16f, float turn = 0, bool ground = true, float alpha = 1, uint tint = 0x1A0B4D4)
        {
            if (!In(t, born, gone + 0.34f)) return;
            int spent = t < gone - cracked ? 0 : t < gone ? 1 : t < gone + 0.12f ? 2 : 3;
            float size = SkillFxArt.Wide(tall * CryomancerJump(t, born)), sink = t < gone ? 0 : -6 * U(t, gone, gone + 0.34f);
            CryomancerShape(o, SkillFxArt.IceSpire, seed, spent, size, x - Sin(turn) * size / 2, y + Cos(turn) * size / 2 + sink, alpha * (t < gone + 0.12f ? 1 : 1 - U(t, gone + 0.12f, gone + 0.4f)), turn, ground, t < born + 0.12f || spent > 0 ? 0 : tint);
        }

        // The flake over the floor: its arms run out in four steps, it lies, its plates crack, and drift apart.
        static void CryomancerSheet(List<FxStamp> o, float t, float from, float grows, float cracks, float breaks, float until, float size, float x, float y, float alpha = 1, float turn = 0, uint tint = 0x16078AA)
        {
            if (!In(t, from, until)) return;
            int grown = Math.Min(3, (int)(U(t, from, from + grows) * 4)), spent = t < cracks ? 0 : t < breaks ? 1 : t < breaks + (until - breaks) * 0.35f ? 2 : 3;
            float gone = U(t, breaks, until);
            CryomancerShape(o, SkillFxArt.IceFlake, grown, spent, size * (1 + 0.14f * Out(gone)), x, y, alpha * (gone < 0.4f ? 1 : 1 - (gone - 0.4f) * 1.4f), turn, true, t < from + grows * 0.75f || In(t, breaks, breaks + 0.08f) ? 0 : tint);
        }

        // Everything thrown outward: a crown of spikes that leaps to its reach and breaks there.
        static void CryomancerBloom(List<FxStamp> o, float t, float from, float life, float size, float x, float y, int seed, bool ground = true, float start = 0.4f, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int spent = u < 0.3f ? 0 : u < 0.5f ? 1 : u < 0.75f ? 2 : 3;
            CryomancerShape(o, SkillFxArt.IceBurst, seed, spent, size * (start + (1 - start) * Out(U(u, 0, 0.7f))), x, y, alpha * (u < 0.6f ? 1 : 1 - (u - 0.6f) * 2), 0, ground);
        }

        // Where ice breaks: light, the crown, splinters, cold fog rolling off.
        static void CryomancerBlow(List<FxStamp> o, float t, float from, float size, float x, float y, int seed, float life = 0.5f)
        {
            Aura(o, FxRamp.Cold, size * 1.4f, x, y, t < from ? 0 : 0.95f * (1 - U(t, from + 0.08f, from + life)), true, true);
            CryomancerBloom(o, t, from, life, size, x, y, seed);
            Flare(o, FxRamp.Cold, t, from, 0.26f, size * 0.75f, x, y, seed, 1, true);
            Spray(o, FxRamp.Cold, SkillFxArt.Shards, t, from + 0.02f, life, size * 1.2f, x, y, seed);
        }

        // Cold fog lying on the floor.
        static void CryomancerFog(List<FxStamp> o, int count, float t, float from, float life, float near, float far, float width, int seed, float x = 0, float y = 0, float alpha = 0.6f)
        {
            int n = o.Count;
            Roller(o, FxRamp.Mist, count, t, from, life, near, far, width, seed, x, y, alpha);
            for (int i = n; i < o.Count; i++) { var one = o[i]; one.Tint = 0x18FA6CCu; o[i] = one; }
        }

        // ---- a skill's great layer ----

        static void CryomancerGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), way = c.Dir * Deg, R = c.Radius, hx = dx * 15, hy = Body + dy * 13, ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            switch (skill)
            {
                case "ice_bolt":
                {
                    const float loose = 0.08f;
                    Aura(o, FxRamp.Cold, 144, 0, 0, 0.8f * U(t, 0, 0.05f) * (1 - U(t, 0.16f, 0.5f)), true, true);
                    CryomancerSheet(o, t, 0.02f, 0.08f, 0.2f, 0.34f, 0.6f, 80, 0, 0, 0.9f);
                    CryomancerBloom(o, t, loose, 0.42f, 88, hx, hy, seed);
                    CryomancerSpire(o, t, loose, 0.26f, dx * 10, Body + dy * 10, 64, seed, 0.06f, way - 90, true);
                    Flare(o, FxRamp.Cold, t, loose, 0.22f, 72, hx, hy, seed);
                    Spray(o, FxRamp.Cold, SkillFxArt.Shards, t, loose, 0.42f, 104, hx + dx * 10, hy + dy * 10, seed);
                    break;
                }
                case "rime_ring":
                {
                    const float knock = 0.09f, snap = 0.52f;
                    Aura(o, FxRamp.Cold, 160, 0, 0, 0.85f * U(t, 0.04f, knock) * (1 - U(t, 0.5f, 0.85f)), true, true);
                    CryomancerSheet(o, t, knock, 0.12f, 0.4f, snap, 0.95f, 2 * R + 26, 0, 0);
                    CryomancerBloom(o, t, knock, 0.4f, 2 * R + 40, 0, 0, seed);
                    for (int i = 0; i < 4; i++) CryomancerSpire(o, t, 0.14f + 0.03f * i, snap, Cos(150 - i * 40) * R * 0.95f, Sin(150 - i * 40) * R * 0.6f, 44 + 8 * (i & 1), seed + i, 0.1f);
                    CryomancerBlow(o, t, snap, 2 * R + 32, 0, 0, seed + 1, 0.4f);
                    CryomancerFog(o, 6, t, knock, 0.6f, 10, R * 1.2f, 32, seed);
                    break;
                }
                case "ice_armor":
                {
                    const float shut = 0.3f;
                    Aura(o, FxRamp.Cold, 160, ax, ay, 0.85f * U(t, 0, 0.1f) * (1 - U(t, 0.42f, 0.8f)), true, true);
                    CryomancerSheet(o, t, 0.04f, 0.2f, shut + 0.16f, 0.56f, 0.84f, 96, ax, ay);
                    // Spikes drawn in out of the air, and thrown off again once it has shut.
                    if (t < shut) CryomancerShape(o, SkillFxArt.IceBurst, seed, 0, 128 - 72 * U(t, 0.02f, shut) * U(t, 0.02f, shut), ax, ay + 4, 0.35f + 0.65f * U(t, 0, 0.12f));
                    CryomancerSpire(o, t, shut - 0.03f, 0.56f, ax, ay - 6, 80, seed, 0.12f);
                    for (int i = -1; i <= 1; i += 2) CryomancerSpire(o, t, shut, 0.54f, ax + i * 12, ay - 5, 56, seed + i + 1, 0.12f, -i * 24);
                    CryomancerBlow(o, t, shut, 112, ax, ay + 2, seed, 0.46f);
                    break;
                }
                case "ice_field":
                {
                    const float swept = 0.09f;
                    float fx = dx * 66, fy = dy * 66;
                    Aura(o, FxRamp.Cold, 176, dx * 40, dy * 40, 0.8f * U(t, 0.05f, 0.12f) * (1 - U(t, 0.5f, 0.9f)), true, true);
                    CryomancerSheet(o, t, 0.02f, 0.1f, 0.5f, 0.62f, 0.95f, 64, dx * 14, dy * 14);
                    CryomancerSheet(o, t, 0.2f, 0.16f, 0.55f, 0.7f, 1f, 2 * R + 32, fx, fy);
                    CryomancerFog(o, 6, t, 0.22f, 0.6f, 12, R * 1.2f, 36, seed, fx, fy);
                    // The farther up the screen, the earlier laid.
                    for (int k = 0; k < 4; k++)
                    {
                        int i = dy > 0 ? 3 - k : k;
                        CryomancerSpire(o, t, swept + 0.045f * i, 0.62f + 0.03f * i, dx * (20 + 17 * i) - dy * ((i & 1) == 0 ? 7 : -7), dy * (20 + 17 * i) + dx * ((i & 1) == 0 ? 7 : -7), 40 + 12 * i, seed + i, 0.14f, -dx * 14);
                    }
                    CryomancerBloom(o, t, 0.22f, 0.4f, 2 * R + 36, fx, fy, seed);
                    CryomancerBlow(o, t, 0.68f, 80, fx, fy, seed + 2, 0.32f);
                    break;
                }
                case "deep_freeze":
                {
                    const float press = 0.1f, fist = 0.78f;
                    Night(o, FxRamp.Cold, t, 0, 0.08f, 0.8f, 0.36f, 0.4f);
                    Tide(o, FxRamp.Cold, t, press, 0.4f, 0.34f);
                    Tide(o, FxRamp.Cold, t, fist, 0.38f, 0.4f);
                    Quake(o, t, press, 0.12f);
                    Quake(o, t, fist, 0.25f, 0.12f);
                    Aura(o, FxRamp.Cold, 2.6f * R, 0, 0, 0.7f * U(t, 0.05f, 0.14f) * (1 - U(t, 0.85f, 1.15f)), true);
                    CryomancerSheet(o, t, press, 0.16f, 0.6f, fist, 1.2f, 2 * R + 16, 0, 0);
                    Surge(o, FxRamp.Cold, t, press, 0.42f, R * 1.25f);
                    // The ring stands up from the back round to the front.
                    for (int i = 0; i < 7; i++)
                    {
                        float a = 90 + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 50;
                        CryomancerSpire(o, t, 0.2f + 0.035f * i, fist, Cos(a) * R * 0.95f, Sin(a) * R * 0.62f - 6, 72 - 3 * i, seed + i, 0.2f, -Cos(a) * 12);
                    }
                    CryomancerBlow(o, t, fist, 2 * R + 48, 0, 0, seed, 0.4f);
                    CryomancerFog(o, 8, t, press, 0.75f, 16, R * 1.3f, 48, seed);
                    break;
                }
                case "frost_spear":
                {
                    const float thrown = 0.09f;
                    Night(o, FxRamp.Cold, t, 0, 0.07f, 0.45f, 0.38f, 0.42f);
                    Tide(o, FxRamp.Cold, t, thrown, 0.4f, 0.34f);
                    Quake(o, t, thrown, 0.2f);
                    Aura(o, FxRamp.Cold, 208, dx * 30, dy * 30, U(t, 0.03f, thrown) * (1 - U(t, 0.3f, 0.75f)), true, true);
                    CryomancerSheet(o, t, 0.02f, 0.08f, 0.3f, 0.48f, 0.96f, 128, -dx * 4, -dy * 4);
                    CryomancerFog(o, 7, t, thrown, 0.62f, 12, 62, 44, seed);
                    // The spear itself, as long as a house, driven out of the floor behind them; and it leaves its broken length on the way.
                    if (In(t, 0.02f, thrown + 0.16f))
                    {
                        float shot = U(t, thrown, thrown + 0.16f), at = -18 + 22 * U(t, 0.02f, thrown) + 150 * shot * shot;
                        CryomancerSpire(o, 0.2f, 0, 9, dx * at, Body + dy * at, 128, seed, 0, way - 90, true, 1 - 0.5f * shot, 0);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 24 + 32 * i, born = thrown + 0.03f + 0.045f * i;
                        CryomancerBloom(o, t, born, 0.42f, 72 + 16 * i, dx * at, Body + dy * at, seed + i);
                        for (int side = -1; side <= 1; side += 2) CryomancerSpire(o, t, born, 0.52f + 0.05f * i, dx * at - dy * side * 8, dy * at + dx * side * 8, 56 + 8 * i, seed + i + side + 1, 0.1f, way - 90 + side * 48);
                    }
                    Flare(o, FxRamp.Cold, t, thrown, 0.26f, 136, hx, hy, seed);
                    Spray(o, FxRamp.Cold, SkillFxArt.Shards, t, thrown + 0.02f, 0.6f, 176, dx * 40, Body + dy * 40, seed);
                    break;
                }
                case "shatter":
                {
                    const float fist = 0.1f, again = 0.36f;
                    float gy = 26;
                    Night(o, FxRamp.Cold, t, 0, 0.07f, 0.62f, 0.45f, 0.46f);
                    Tide(o, FxRamp.Cold, t, fist, 0.3f, 0.4f);
                    Tide(o, FxRamp.Cold, t, again, 0.45f, 0.4f);
                    Quake(o, t, fist, 0.2f);
                    Quake(o, t, again, 0.25f, 0.14f);
                    Aura(o, FxRamp.Cold, 2.7f * R, 0, 0, 0.8f * U(t, 0.02f, fist) * (1 - U(t, 0.6f, 1.05f)), true);
                    CryomancerSheet(o, t, 0, 0.05f, fist, again, 1.15f, 2 * R + 32, 0, 0);
                    Surge(o, FxRamp.Cold, t, fist, 0.36f, R * 1.2f);
                    // The hand over it all: it shuts as theirs does, cracks through, and is what goes the second time.
                    if (In(t, 0, again + 0.3f))
                    {
                        int closed = t < 0.05f ? 0 : t < fist ? 1 : t < 0.24f ? 2 : 3, spent = t < again ? 0 : t < again + 0.1f ? 2 : 3;
                        CryomancerShape(o, SkillFxArt.IceHand, closed, spent, 112, (In(t, 0.24f, again) ? (((int)(t * 50) & 1) == 0 ? 1 : -1) : 0), gy - (t < fist ? 6 : 0), 1 - U(t, again + 0.12f, again + 0.36f), 0, true, t < fist + 0.06f || t > 0.24f ? 0 : 0x1CAD6E8u);
                    }
                    CryomancerBloom(o, t, fist, 0.32f, 2 * R, 0, 4, seed);
                    CryomancerBlow(o, t, again, 2 * R + 64, 0, 4, seed + 1, 0.56f);
                    CryomancerFog(o, 8, t, again, 0.7f, 20, R * 1.4f, 52, seed);
                    for (int i = 0; i < 5; i++) CryomancerBloom(o, t, again + i * 0.035f, 0.36f, 64, Cos(i * 72 + 36) * R * 0.7f, Sin(i * 72 + 36) * R * 0.6f, seed + i);
                    Drift(o, FxRamp.Cold, SkillFxArt.Motes, t, again, 1.15f, 160, -22, 0, 10);
                    break;
                }
                case "ice_wall":
                {
                    const float heave = 0.1f, sinks = 1.2f;
                    float wx = dx * WallAhead, wy = dy * WallAhead;
                    Night(o, FxRamp.Cold, t, 0, 0.09f, 1.05f, 0.5f, 0.5f);
                    Tide(o, FxRamp.Cold, t, heave, 0.4f, 0.4f);
                    Tide(o, FxRamp.Cold, t, 0.42f, 0.4f, 0.36f);
                    Tide(o, FxRamp.Cold, t, sinks, 0.34f, 0.4f);
                    Quake(o, t, heave, 0.2f);
                    Quake(o, t, 0.42f, 0.25f, 0.12f);
                    Quake(o, t, sinks, 0.2f);
                    Aura(o, FxRamp.Cold, 256, wx, wy + 10, 0.85f * U(t, 0.06f, 0.14f) * (1 - U(t, 1.1f, 1.5f)), true);
                    CryomancerSheet(o, t, 0.04f, 0.16f, 1f, sinks, 1.54f, 208, wx, wy);
                    // Behind the wall, the mountain it was pulled out of.
                    CryomancerRange(o, t, 0.4f, sinks, wx * 0.6f, Math.Max(wy, -8) - 8, 256, seed, 0.2f);
                    CryomancerFog(o, 8, t, heave, 0.8f, 14, 84, 56, seed, wx, wy);
                    for (int k = 0; k < 5; k++)
                    {
                        int from = dx >= 0 ? 2 - k : k - 2;
                        CryomancerSpire(o, t, heave + Math.Abs(from) * 0.05f, sinks + 0.02f * (2 - Math.Abs(from)), wx - dy * from * WallStep, wy + dx * from * WallStep - 6, 88 - 10 * Math.Abs(from), seed + k, 0.2f, dy * from * 7);
                    }
                    CryomancerBloom(o, t, heave, 0.42f, 176, wx, wy, seed);
                    Spray(o, FxRamp.Cold, SkillFxArt.Shards, t, 0.42f, 0.5f, 208, wx, wy + 16, seed);
                    CryomancerBlow(o, t, sinks, 192, wx, wy, seed + 1, 0.36f);
                    Drift(o, FxRamp.Cold, SkillFxArt.Motes, t, 0.3f, 1.54f, 176, -30, wx * 0.6f, 14);
                    break;
                }
                case "frost_spirit":
                {
                    const float hatch = 0.62f, folds = 1.16f;
                    float sx = ax - 11, sy = ay + 18;
                    Night(o, FxRamp.Cold, t, 0, 0.12f, 1.05f, 0.45f, 0.5f);
                    Tide(o, FxRamp.Cold, t, 0.12f, 0.36f, 0.3f);
                    Tide(o, FxRamp.Cold, t, hatch, 0.5f, 0.5f);
                    Blaze(o, FxRamp.Cold, t, hatch, 0.2f);
                    Quake(o, t, hatch, 0.25f, 0.12f);
                    Aura(o, FxRamp.Cold, 208 + 80 * U(t, hatch, hatch + 0.05f), sx, sy, (0.4f + 0.5f * U(t, 0.1f, hatch)) * (1 - U(t, folds, 1.5f)) * U(t, 0, 0.1f), true);
                    CryomancerSheet(o, t, 0.06f, 0.36f, hatch, hatch + 0.1f, 1.25f, 192, ax, ay);
                    // Snow wound in from the edges while the egg grows, a stand of crystal round it.
                    if (t < hatch)
                        for (int i = 0; i < 5; i++)
                        {
                            float a = i * 72 + 300 * U(t, 0, hatch), far = 96 - 58 * U(t, 0, hatch);
                            Bank(o, FxRamp.Mist, 56, sx + Cos(a) * far, sy - 8 + Sin(a) * far * 0.6f, i, 0, 0.6f * U(t, 0, 0.1f), true);
                        }
                    for (int i = -2; i <= 2; i++) CryomancerSpire(o, t, 0.1f + 0.08f * (2 - Math.Abs(i)) , hatch, sx + i * 11, ay - 6, 104 - 22 * Math.Abs(i), seed + i + 2, 0.14f, -i * 13);
                    CryomancerBloom(o, t, hatch, 0.3f, 176, sx, sy, seed);
                    Flare(o, FxRamp.Cold, t, hatch, 0.28f, 176, sx, sy, seed, 1, true);
                    Spray(o, FxRamp.Cold, SkillFxArt.Shards, t, hatch + 0.02f, 0.5f, 208, sx, sy, seed);
                    // Wings as wide as the room, the spirit between them: three great feathers a side, the lowest behind,
                    // that open, beat twice and go. Under them there is only the dark floor.
                    if (t >= hatch)
                        for (int k = 2; k >= 0; k--)
                            for (int side = -1; side <= 1; side += 2)
                            {
                                float beat = 13 * (float)Math.Sin((t - hatch) * 14) * (1 - U(t, hatch, folds)), open = 34 * (1 - Out(U(t, hatch, hatch + 0.16f)));
                                CryomancerSpire(o, t, hatch + 0.025f * k, folds + 0.03f * k, sx + side * 6, sy + 2 - 5 * k, 112 - 14 * k, k, 0.14f, side * -(57 + 27 * k - beat - open), true, 1, k == 0 ? 0x1D2E0F2u : k == 1 ? 0x1A8BCDCu : 0x17C94BCu);
                            }
                    Surge(o, FxRamp.Cold, t, hatch, 0.45f, 120, sx, ay);
                    CryomancerBlow(o, t, folds, 128, sx, sy, seed + 1, 0.34f);
                    CryomancerFog(o, 7, t, hatch, 0.75f, 16, 96, 60, seed, ax, ay);
                    Drift(o, FxRamp.Cold, SkillFxArt.Motes, t, 0.2f, 1.5f, 176, -30, ax, ay + 12);
                    break;
                }
                case "chill_aura":
                {
                    const float breath = 0.1f, bound = 0.62f, sinks = 1.2f;
                    Night(o, FxRamp.Cold, t, 0, 0.1f, 1.1f, 0.44f, 0.52f);
                    for (int i = 0; i < 3; i++)
                    {
                        float at = breath + i * 0.17f;
                        Tide(o, FxRamp.Cold, t, at, 0.3f, 0.24f + 0.06f * i);
                        Surge(o, i == 1 ? FxRamp.Mist : FxRamp.Cold, t, at, 0.5f, AuraReach * (1.3f + 0.35f * i), ax, ay);
                    }
                    Tide(o, FxRamp.Cold, t, bound, 0.4f, 0.4f);
                    Quake(o, t, bound, 0.25f, 0.1f);
                    Aura(o, FxRamp.Cold, 288, ax, ay, 0.75f * U(t, 0.04f, 0.14f) * (1 - U(t, sinks, 1.54f)), true);
                    CryomancerSheet(o, t, 0.14f, 0.5f, 1.06f, sinks, 1.54f, 2 * AuraReach + 60, ax, ay);
                    CryomancerFog(o, 9, t, breath, 0.85f, 12, 112, 64, seed, ax, ay);
                    // One at each corner of where it will keep, from the back to the front, leaning out.
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k switch { 0 => 60, 1 => 120, 2 => 0, 3 => 180, 4 => -60, _ => -120 };
                        CryomancerSpire(o, t, 0.36f + 0.05f * k, sinks, ax + Cos(a) * AuraReach, ay + Sin(a) * AuraReach - 5, 88, seed + k, 0.2f, -Cos(a) * 20);
                    }
                    CryomancerBloom(o, t, bound, 0.46f, 2 * AuraReach + 80, ax, ay, seed);
                    CryomancerBlow(o, t, sinks, 192, ax, ay, seed + 1, 0.34f);
                    Drift(o, FxRamp.Cold, SkillFxArt.Motes, t, 0.3f, 1.54f, 192, -26, ax, ay + 10);
                    break;
                }
                case "snowstorm":
                {
                    const float wound = 0.1f, gust = 0.55f, burst = 1.12f;
                    float turn = 420 * t - 60 * t * t, open = Out(U(t, 0, 0.32f)), blown = Out(U(t, burst, 1.6f));
                    Night(o, FxRamp.Cold, t, 0, 0.1f, 1.15f, 0.45f, 0.56f);
                    Tide(o, FxRamp.Cold, t, wound, 0.4f, 0.4f);
                    Tide(o, FxRamp.Cold, t, gust, 0.4f, 0.36f);
                    Tide(o, FxRamp.Cold, t, burst, 0.45f, 0.5f);
                    Blaze(o, FxRamp.Cold, t, burst, 0.22f);
                    Quake(o, t, wound, 0.2f);
                    Quake(o, t, gust, 0.18f);
                    Quake(o, t, burst, 0.25f, 0.14f);
                    CryomancerSheet(o, t, 0.06f, 0.2f, 0.9f, burst, 1.58f, 240, 0, 0);
                    Aura(o, FxRamp.Cold, 192, 0, 6, 0.8f * open * (1 - U(t, 1.2f, 1.58f)), true);
                    // The wheel of it: two rims of driven cloud round them, flung wide at the end.
                    for (int i = 0; i < 8; i++)
                    {
                        bool inner = i >= 6;
                        float a = inner ? i * 180 + turn * 1.15f : i * 60 + turn * 0.7f, far = (inner ? 50 : 100) * (0.35f + 0.65f * open + 0.6f * blown);
                        int n = o.Count;
                        Bank(o, FxRamp.Mist, inner ? 72 : 96, Cos(a) * far, 6 + Sin(a) * far * 0.66f, i, (int)(3.9f * blown), 0.7f * U(t, 0, 0.12f) * (1 - 0.6f * blown), true);
                        if (o.Count > n) { var one = o[n]; one.Tint = inner ? 0x18CA2C6u : 0x16C80A8u; o[n] = one; }
                    }
                    for (int i = 0; i < 2; i++) CryomancerBloom(o, t, i == 0 ? wound : gust, 0.44f, 144 + 32 * i, 0, 4, seed + i);
                    // Trees of ice stand up through it, one after another, round the way it turns.
                    for (int i = 0; i < 5; i++)
                    {
                        float a = 150 - i * 72, x = Cos(a) * 88, y = Sin(a) * 40 - 14;
                        CryomancerSpire(o, t, 0.3f + 0.07f * i, burst, x, y, 88 + 8 * (i & 1), seed + i, 0.18f, -Cos(a) * 14);
                    }
                    // Flakes as big as shields, carried round on edge of the gale.
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120 + turn * 0.9f, far = 62 * open + 60 * blown;
                        CryomancerShape(o, SkillFxArt.IceFlake, 3, (int)(3.9f * blown), 40, Cos(a) * far, 10 + Sin(a) * far * 0.7f, U(t, 0.05f, 0.2f) * (1 - U(t, 1.3f, 1.58f)), turn * 1.4f, true, 0x1B8D0EC);
                    }
                    CryomancerBlow(o, t, burst, 208, 0, 4, seed + 2, 0.46f);
                    Drift(o, FxRamp.Cold, SkillFxArt.Falling, t, 0.05f, 1.58f, 192, -70, 0, 10, 0.9f, 0.4f);
                    break;
                }
                case "absolute_zero": CryomancerZeroGrand(c, t, o); break;
                case "glacier": CryomancerGlacierGrand(c, t, o); break;
            }
        }

        // A range of ice, its foot at x, y: heaved up out of the floor in jumps, then cracked, then coming down where it stands.
        static void CryomancerRange(List<FxStamp> o, float t, float born, float gone, float x, float y, float width, int seed, float cracked, float alpha = 1, float lean = 0, uint tint = 0x1A6B4CE)
        {
            if (!In(t, born, gone + 0.5f)) return;
            float jump = t < born + 0.04f ? 0.35f : t < born + 0.08f ? 0.7f : t < born + 0.14f ? 1.06f : 1, down = U(t, gone, gone + 0.5f);
            int spent = t < gone - cracked ? 0 : t < gone ? 1 : down < 0.4f ? 2 : 3, size = SkillFxArt.Wide(width);
            float tall = size * SkillFxArt.BergTall, shake = spent == 1 ? (((int)(t * 50) & 1) == 0 ? 0.7f : -0.7f) : 0;
            CryomancerShape(o, SkillFxArt.IceBerg, seed, spent, size, x + shake, y + tall / 2 - tall * 0.55f * (1 - Math.Min(1.06f, jump)) - 0.3f * tall * down * down, alpha * (t < born + 0.04f ? 0.7f : 1) * (down < 0.5f ? 1 : 2 - 2 * down), lean, true, t < born + 0.1f || spent == 1 && Frac(t * 6) < 0.3f ? 0 : tint);
        }

        // The end of all movement. Every light goes out, and out of the fog behind them she stands up, bowed, as high as the
        // screen. She opens her eyes and lifts her arms, and ice comes up all round the hall; she presses her palms down, and
        // nothing moves. It cracks. She shuts her hand. Then a long fall of dust.
        static void CryomancerZeroGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Touch = 0.1f, Wakes = 0.72f, Still = 1.3f, More = 1.76f, Cracks = 2.2f, Hush = 2.76f, Fist = 2.92f, Over = 4.38f;
            float ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            float beat = t < Wakes ? t - Touch : t < Still ? t - Wakes : t < More ? t - Still : t < Cracks ? t - More : t < 2.5f ? t - Cracks : t - 2.5f, pulse = t < Touch ? 0 : 1 - U(beat, 0.04f, 0.4f);
            float hush = U(t, Hush, Hush + 0.06f) * (1 - U(t, Fist, Fist + 0.02f));
            Night(o, FxRamp.Cold, t, 0, 0.12f, 3.5f, 0.85f, 0.78f);
            Tide(o, FxRamp.Cold, t, Touch, 0.4f, 0.4f);
            Tide(o, FxRamp.Cold, t, Wakes, 0.5f, 0.42f);
            Tide(o, FxRamp.Cold, t, Still, 0.45f, 0.5f);
            Tide(o, FxRamp.Cold, t, More, 0.4f, 0.4f);
            Tide(o, FxRamp.Cold, t, Fist, 0.85f, 0.7f, 0);
            Aura(o, FxRamp.Cold, 288 + 32 * pulse, ax, ay + 26, U(t, 0.05f, 0.2f) * (0.25f + 0.6f * pulse) * (1 - hush) * (1 - U(t, Fist + 0.4f, 4f)), true);

            // The floor: her flake, dim once it lies, so that she and the ice round her are the lighter.
            CryomancerSheet(o, t, Touch, 0.3f, Cracks, Fist, 4f, 256, ax, ay - 4, 1 - 0.35f * U(t, 0.4f, 0.7f), 0, 0x14A5C8C);

            // Behind her the range, from both sides in.
            for (int i = 0; i < 2; i++) CryomancerRange(o, t, Wakes + 0.08f + 0.1f * i, Fist + 0.04f * i, ax + (i == 0 ? -112 : 112), ay - 8, 224, seed + i, 0.5f, 1, 0, 0x16478A4);

            // Her.
            if (In(t, 0.16f, 4.1f))
            {
                float up = Out(U(t, 0.16f, 0.5f));
                int pose = t < Wakes ? 0 : t < Still ? 1 : t < Hush ? 2 : 3, worn = t < 0.44f ? 3 - (int)(U(t, 0.16f, 0.44f) * 3.9f) : t < Fist + 0.3f ? 0 : 1 + (int)(U(t, Fist + 0.3f, 4.1f) * 2.9f);
                bool burning = In(t, Wakes, Wakes + 0.12f) || In(t, Still, Still + 0.1f) || In(t, More, More + 0.08f) || t >= Hush && t < Fist + 0.3f;
                float drop = t >= Still && t < Hush ? -3 : 0;
                int n = o.Count;
                Put(o, FxShape.OfCryomancer, FxRamp.Cold, SkillFxArt.Wide(208), SkillFxArt.IceQueen + pose + (burning ? 4 : 0) + 8 * Math.Clamp(worn, 0, 3), ax, ay + 10 - 30 * (1 - up) + drop, 1 - 0.6f * U(t, Fist + 0.6f, 4.1f), 0, true);
                if (!burning && o.Count > n) { var she = o[n]; she.Tint = 0x1F0F4FF; o[n] = she; }
            }

            // The hall fills with it: four at her waking, four as her palms come down, four more in the stillness.
            for (int i = 0; i < 12; i++)
            {
                int rank = i / 4, k = i % 4;
                float side = k % 2 == 0 ? -1 : 1, born = (rank == 0 ? Wakes : rank == 1 ? Still : More) + 0.04f * k, x = side * (rank == 0 ? 94 + 36 * (k / 2) : rank == 1 ? 78 + 42 * (k / 2) : 46 + 60 * (k / 2)), y = rank == 0 ? 4 - 10 * (k / 2) : rank == 1 ? -44 - 12 * (k / 2) : -74 - 8 * (k / 2);
                CryomancerSpire(o, t, born, Fist + 0.012f * i, ax + x, ay + y, rank == 0 ? 112 : rank == 1 ? 88 : 56, seed + i, 0.4f, -side * (8 + 5 * (k / 2)), true, 1, rank == 0 ? 0x18398BCu : rank == 1 ? 0x19DB2D0u : 0x1B4C6DEu);
            }

            // Fog, drawn in, then pressed out along the floor by every beat.
            CryomancerFog(o, 8, t, Touch, 0.75f, 20, 150, 88, seed, ax, ay, 0.7f);
            CryomancerFog(o, 8, t, Still, 0.8f, 30, 170, 88, seed + 1, ax, ay, 0.6f);
            for (int i = 0; i < 4; i++)
            {
                float at = i == 0 ? Touch : i == 1 ? Wakes : i == 2 ? Still : More;
                Surge(o, i % 2 == 0 ? FxRamp.Cold : FxRamp.Mist, t, at, 0.5f, 120 + 26 * i, ax, ay);
                CryomancerBloom(o, t, at, 0.42f, 144 + 48 * i, ax, ay, seed + i);
                Quake(o, t, at, 0.25f + 0.07f * i, 0.1f);
            }
            Flare(o, FxRamp.Cold, t, Touch, 0.26f, 144, ax, ay, seed, 1, true);
            Blaze(o, FxRamp.Cold, t, Wakes, 0.18f);
            Blaze(o, FxRamp.Cold, t, Still, 0.24f);
            for (int i = 0; i < 3; i++) Quake(o, t, Cracks + 0.2f * i, 0.2f + 0.08f * i, 0.06f);

            // Her hand shuts.
            Blaze(o, FxRamp.Cold, t, Fist, 0.38f);
            Quake(o, t, Fist, 0.8f, 0.3f);
            Flare(o, FxRamp.Cold, t, Fist, 0.45f, 384, ax, ay + 16, seed, 1, true);
            for (int i = 0; i < 2; i++)
            {
                Surge(o, i == 0 ? FxRamp.Cold : FxRamp.Mist, t, Fist + 0.1f * i, 0.62f, 220 - 40 * i, ax, ay);
                CryomancerBloom(o, t, Fist + 0.09f * i, 0.75f, 448 - 160 * i, ax, ay, seed + 2 + i, true, 0.3f);
            }
            for (int i = 0; i < 6; i++) CryomancerBloom(o, t, Fist + 0.05f + 0.025f * i, 0.5f, 96, ax + Cos(i * 60 + 20) * 112, ay + Sin(i * 60 + 20) * 60, seed + i);
            CryomancerFog(o, 8, t, Fist + 0.08f, 1.1f, 30, 180, 112, seed + 2, ax, ay, 0.75f);
            Spray(o, FxRamp.Cold, SkillFxArt.Shards, t, Fist + 0.02f, 0.8f, 384, ax, ay, seed);
            Spray(o, FxRamp.Cold, SkillFxArt.Outward, t, Fist, 0.5f, 288, ax, ay, seed + 1);
            Drift(o, FxRamp.Cold, SkillFxArt.Motes, t, 0.4f, Hush, 256, -16, ax, ay + 10, 0.7f, 1.1f);
            Drift(o, FxRamp.Cold, SkillFxArt.Motes, t, Fist + 0.15f, Over, 320, -60, ax, ay + 10, 1, 0.9f);
        }

        // A mountain hauled up. The floor splits; the range stands up behind, as wide as the screen; its flanks come up either side of
        // it, then teeth before it. It hangs there grinding, everything else gone dark, and then it comes down on them.
        static void CryomancerGlacierGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Slam = 0.1f, Range = 0.4f, Flanks = 0.88f, Teeth = 1.36f, Gleam = 1.84f, Cracks = 2.3f, Push = 2.8f, Falls = 3f, Last = 3.56f, Over = 4.38f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), way = c.Dir * Deg, R = c.Radius, gx = dx * R, gy = dy * R;
            int seed = c.Seed;
            float mx = dx * 44, my = Math.Max(-14, dy * 40 - 14), beat = t < Range ? t - Slam : t < Flanks ? t - Range : t < Teeth ? t - Flanks : t < Gleam ? t - Teeth : t < Cracks ? t - Gleam : (t - Cracks) % 0.25f, pulse = t < Slam ? 0 : 1 - U(beat, 0.04f, 0.4f);
            float hush = U(t, Push, Push + 0.08f) * (1 - U(t, Falls, Falls + 0.03f));
            Night(o, FxRamp.Cold, t, 0, 0.12f, 3.62f, 0.74f, 0.76f);
            Tide(o, FxRamp.Cold, t, Slam, 0.36f, 0.4f);
            Tide(o, FxRamp.Cold, t, Range, 0.5f, 0.46f);
            Tide(o, FxRamp.Cold, t, Flanks, 0.45f, 0.4f);
            Tide(o, FxRamp.Cold, t, Teeth, 0.45f, 0.42f);
            Tide(o, FxRamp.Cold, t, Gleam, 0.4f, 0.36f);
            Tide(o, FxRamp.Cold, t, Falls, 0.5f, 0.5f);
            Tide(o, FxRamp.Cold, t, Last, 0.7f, 0.66f, 0);
            Aura(o, FxRamp.Cold, 288 + 32 * pulse, mx, my + 50, U(t, 0.05f, 0.2f) * (0.45f + 0.5f * pulse) * (1 - hush) * (1 - U(t, Last + 0.2f, 4.1f)), true);
            CryomancerSheet(o, t, Slam, 0.2f, Range, Range + 0.08f, 0.95f, 224, gx, gy);

            // The range and its flanks, and a paler one low before them. They lean before they fall, away from the one who pushes.
            float leans = -dx * (3 * U(t, Push, Falls) + 9 * U(t, Falls, Last));
            CryomancerRange(o, t, Range, Falls + 0.34f, dx * 16, my - 4, 448, seed, Falls + 0.34f - Cracks, 1, leans, 0x14E6090);
            for (int i = 0; i < 2; i++) CryomancerRange(o, t, Flanks + 0.1f * i, Falls + 0.14f * i, dx * 16 + (i == 0 ? -100 : 100), my - 24, 256, seed + 1 + i, 0.55f, 1, leans, 0x16E84B0);
            CryomancerRange(o, t, Teeth, Falls + 0.4f, dx * 30, my - 40, 224, seed + 3, 0.9f, 1, leans, 0x192A6C8);
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1 : 1, far = 64 + 34 * (i / 2);
                CryomancerSpire(o, t, Gleam + 0.04f * i, Falls + 0.06f * i, dx * 20 + side * far, my - 54 - 6 * (i / 2), 88 - 8 * (i / 2), seed + i, 0.5f, -side * (10 + 4 * (i / 2)));
            }

            // The split: teeth driven along the floor to it.
            for (int i = 0; i < 4; i++) CryomancerSpire(o, t, Slam + 0.045f * i, 0.52f + 0.05f * i, dx * (16 + 15 * i) - dy * ((i & 1) == 0 ? 8 : -8), dy * (16 + 15 * i) + dx * ((i & 1) == 0 ? 8 : -8) - 4, 56 + 10 * i, seed + i, 0.12f, -dx * 16);

            for (int i = 0; i < 5; i++)
            {
                float at = i == 0 ? Slam : i == 1 ? Range : i == 2 ? Flanks : i == 3 ? Teeth : Gleam;
                Quake(o, t, at, 0.28f + 0.07f * i, 0.12f);
                Surge(o, i % 2 == 0 ? FxRamp.Cold : FxRamp.Mist, t, at, 0.48f, 104 + 22 * i, gx, gy);
                CryomancerFog(o, 5, t, at + 0.02f, 0.7f, 24, 130 + 10 * i, 88, seed + i, mx, my - 6, 0.7f);
                Spray(o, FxRamp.Cold, SkillFxArt.Shards, t, at, 0.5f, 192 + 32 * i, mx, my + 20, seed + i);
            }
            CryomancerBloom(o, t, Slam, 0.42f, 160, gx, gy, seed);
            Blaze(o, FxRamp.Cold, t, Range, 0.2f);
            Blaze(o, FxRamp.Cold, t, Teeth, 0.22f);
            // Light runs along the crests while it stands.
            for (int k = 0; k < 3; k++)
                Flare(o, FxRamp.Cold, t, Gleam + 0.1f * k, 0.3f, 112, mx - 90 + 90 * k, my + 62 + 24 * (k & 1), seed + k, 1, true);
            for (int i = 0; i < 4; i++) Quake(o, t, Cracks + 0.13f * i, 0.18f + 0.06f * i, 0.06f);

            // Down it comes: the flanks, the range, and all at once what is left.
            for (int i = 0; i < 3; i++)
            {
                float at = Falls + 0.17f * i, x = i == 2 ? gx : mx + (i == 0 ? -96 : 96);
                Quake(o, t, at, 0.5f + 0.1f * i, 0.12f);
                CryomancerBloom(o, t, at, 0.5f, 208, x, my - 10, seed + i);
                Flare(o, FxRamp.Cold, t, at, 0.26f, 160, x, my - 10, seed + i, 1, true);
            }
            Blaze(o, FxRamp.Cold, t, Last, 0.36f);
            Quake(o, t, Last, 0.8f, 0.26f);
            CryomancerBloom(o, t, Last, 0.7f, 448, gx, gy, seed + 1, true, 0.3f);
            Flare(o, FxRamp.Cold, t, Last, 0.4f, 352, gx, gy + 10, seed, 1, true);
            Surge(o, FxRamp.Cold, t, Last, 0.6f, 210, gx, gy);
            CryomancerFog(o, 7, t, Falls + 0.1f, 1.2f, 30, 170, 112, seed + 7, mx, my, 0.8f);
            Spray(o, FxRamp.Cold, SkillFxArt.Shards, t, Last + 0.02f, 0.7f, 384, gx, gy, seed + 2);
            Drift(o, FxRamp.Cold, SkillFxArt.Motes, t, 0.6f, Push, 256, -24, mx, my + 24, 0.7f, 1f);
            Drift(o, FxRamp.Cold, SkillFxArt.Motes, t, Falls + 0.2f, Over, 352, -56, mx, my + 20, 1, 0.9f);
        }

        // ---- where it lands ----

        static void CryomancerGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), way = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                case "ice_bolt":
                    CryomancerSheet(o, t, 0, 0.05f, 0.16f, 0.24f, 0.56f, 64, 0, -4);
                    CryomancerSpire(o, t, 0, 0.24f, 0, -8, 56, seed, 0.08f);
                    CryomancerBlow(o, t, 0, 72, 0, 0, seed, 0.4f);
                    break;
                case "frost_spear":
                    CryomancerSheet(o, t, 0, 0.05f, 0.18f, 0.28f, 0.66f, 104, 0, -4);
                    for (int i = -1; i <= 1; i++) CryomancerSpire(o, t, 0.02f * Math.Abs(i), 0.3f, 0, -4, 88 - 20 * Math.Abs(i), seed + i + 1, 0.1f, way - 90 + i * 32);
                    CryomancerBlow(o, t, 0, 120, 0, 0, seed, 0.4f);
                    CryomancerBlow(o, t, 0.28f, 88, dx * 20, dy * 20, seed + 1, 0.34f);
                    break;
                case "shatter":
                    CryomancerBlow(o, t, 0, 2 * Pop + 24, 0, 2, seed, 0.44f);
                    break;
                case "glacier":
                    Tide(o, FxRamp.Cold, t, 0, 0.5f, 0.5f);
                    Quake(o, t, 0, 0.8f, 0.2f);
                    CryomancerSheet(o, t, 0, 0.06f, 0.06f, 0.2f, 1f, 256, 0, 0);
                    CryomancerBloom(o, t, 0, 0.6f, 288, 0, 4, seed);
                    Spray(o, FxRamp.Cold, SkillFxArt.Shards, t, 0.02f, 0.6f, 288, 0, 4, seed);
                    Surge(o, FxRamp.Cold, t, 0.04f, 0.5f, 160);
                    for (int i = 0; i < 4; i++) CryomancerBloom(o, t, 0.06f + 0.05f * i, 0.45f, 112, Cos(i * 90 + 45) * 70, Sin(i * 90 + 45) * 44, seed + i);
                    break;
            }
        }
    }
}
