using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the ranger's effects (Docs/PlayerMotion.md 4): laid before the arrows and leaves themselves, so
    // what is fine is seen over what is wide. Everything here is drawn tight and then let go at once: a bow hung in the
    // sky, a hawk over it, lines as long as the screen and the rings of cloud they leave behind them.
    static partial class SkillFx
    {
        // Seen as far off or deep in the dark, so the ranger stands out before it.
        const uint ArcherFar = 0xB4BED2u, ArcherDeep = 0x8E9AB4u, ArcherShade = 0x646E8Cu;

        // ---- the class's great pieces ----

        // One great piece. How far it has worn away is 0 to 1; it comes apart in the picture and only pales a little.
        static void ArcherPiece(List<FxStamp> o, FxRamp ramp, int kind, float size, float x, float y, float alpha = 1, float gone = 0, float angle = 0, bool ground = true, uint tint = 0)
        {
            if (gone >= 1 || alpha <= 0) return;
            int worn = gone <= 0 ? 0 : 1 + (int)(2.9f * gone);
            Put(o, FxShape.OfArcher, ramp, SkillFxArt.Wide(size), SkillFxArt.ArcFrame(kind, worn), x, y, alpha * (1 - 0.45f * gone), angle, ground, tint);
        }

        // The great bow, its grip at x, y: it is there half drawn, comes to the full, is loosed, and its string sings a
        // while before it wears away from until on.
        static void ArcherBow(List<FxStamp> o, float t, float loose, float until, float x, float y, float face, float span, float alpha = 1, uint tint = 0, bool ground = true, float from = 0, float back = 0.36f)
        {
            if (!In(t, from, until + back)) return;
            float back32 = SkillFxArt.Wide(span) * (32f / 224), kick = 0;
            int one;
            if (t < loose) one = Math.Min(3, 1 + (int)(3 * U(t, from, from + 0.8f * (loose - from)))) + 4;
            else
            {
                float age = t - loose;
                kick = span * 0.05f * (float)(Math.Cos(age * 60) * Math.Exp(-age * 11));
                one = age < 0.16f && (int)(age * 60) % 4 == 2 ? 1 : 0;
            }
            ArcherPiece(o, ArcherGold, SkillFxArt.ArcBow + one, span, x + Cos(face) * (kick - back32), y + Sin(face) * (kick - back32), alpha * (0.6f + 0.4f * U(t, from, from + 0.05f)), U(t, until, until + back), face, ground, tint);
        }

        // The air the string throws: bowed arcs that open as they go forward.
        static void ArcherThrow(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float x, float y, float face, float size, float travel, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, far = travel * Out(u);
            ArcherPiece(o, ramp, SkillFxArt.ArcSnap, size * (0.55f + 0.45f * Out(u)), x + Cos(face) * far, y + Sin(face) * far, alpha, U(u, 0.35f, 1), face, ground);
        }

        // A line of light from x, y on: whole at once, frayed from behind.
        static void ArcherBeam(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float x, float y, float face, float length, float alpha = 1, bool ground = false, float hold = 0.25f, int seed = 0)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, long_ = length * (0.5f + 0.5f * U(t, from, from + 0.05f));
            ArcherPiece(o, ramp, SkillFxArt.ArcLine + ((seed + (int)(t * 14)) & 7), long_, x + Cos(face) * long_ / 2, y + Sin(face) * long_ / 2, alpha, U(u, hold, 1), face, ground);
        }

        // A ring of cloud a shot has gone through: it opens, stands, and is blown out.
        static void ArcherHoop(List<FxStamp> o, float t, float from, float life, float x, float y, float face, float size, float alpha = 1, FxRamp ramp = ArcherWind, bool ground = true, float hold = 0.45f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            ArcherPiece(o, ramp, SkillFxArt.ArcRing, size * (0.45f + 0.55f * Out(U(t, from, from + 0.22f))) * (1 + 0.12f * u), x, y, alpha, U(u, hold, 1), face, ground);
        }

        // Something great in flight, from one place to another, its head the way it goes.
        static void ArcherFlown(List<FxStamp> o, FxRamp ramp, int kind, float t, float from, float life, float x, float y, float face, float start, float travel, float size, float alpha = 1, bool ground = false, uint tint = 0, float fade = 0.75f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, far = start + travel * u;
            ArcherPiece(o, ramp, kind, size, x + Cos(face) * far, y + Sin(face) * far, alpha * Math.Min(1, 0.4f + 8 * u), U(u, fade, 1), face, ground, tint);
        }

        // Arrows past counting, side by side over the width asked, all falling (or passing) one way: middle to middle.
        static void ArcherHost(List<FxStamp> o, FxRamp ramp, bool shadow, int count, float t, float from, float life, float x, float y, float way, float travel, float width, float size, int seed, float alpha = 1, bool ground = false, uint tint = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float side = count == 1 ? 0 : ((i + 0.5f) / count - 0.5f) * width, late = life * 0.3f * Rnd(seed, i, 771);
                ArcherFlown(o, ramp, SkillFxArt.ArcFlock + ((seed + i) & 3) + (shadow ? 4 : 0), t, from + late, life * 0.7f, x - Sin(way) * side, y + Cos(way) * side, way, -travel / 2, travel, size, alpha, ground, tint, 0.8f);
            }
        }

        // The hawk with its breast at x, y; dark, it is its shadow on the ground.
        static void ArcherHawk(List<FxStamp> o, int pose, float width, float x, float y, float alpha = 1, float gone = 0, uint tint = 0, FxRamp ramp = ArcherGold, bool ground = true) =>
            ArcherPiece(o, ramp, SkillFxArt.ArcHawk + pose, width, x, y, alpha, gone, 0, ground, tint);

        // Great feathers rocking down over a wide place.
        static void ArcherPlumes(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float width, float drop, int seed, float size = 40, FxRamp ramp = FxRamp.Plain)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float late = 0.3f * Rnd(seed, i, 781), u = (t - from - life * late) / (life * 0.7f);
                if (u < 0 || u >= 1) continue;
                float rock = u * 7 + i * 2.3f;
                ArcherPiece(o, i % 3 == 2 ? ArcherGold : ramp, SkillFxArt.ArcFeather, size * (0.7f + 0.5f * Rnd(seed, i, 782)), x + ((i + Rnd(seed, i, 783)) / count - 0.5f) * width + 9 * (float)Math.Sin(rock),
                    y + 30 * (Rnd(seed, i, 784) - 0.5f) - drop * u, Math.Min(1, 6 * u), U(u, 0.65f, 1), 32 * (float)Math.Cos(rock) + (i & 1) * 180, i % 2 == 0, ArcherFar);
            }
        }

        // ---- the use of a skill ----

        static void ArcherGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 9, hy = Body + dy * 8;
            int seed = c.Seed;
            switch (skill)
            {
                case "volley":
                {
                    const float loose = 0.04f;
                    Aura(o, ArcherGold, 112, hx + dx * 10, hy + dy * 10, 0.8f * (1 - U(t, 0.12f, 0.5f)), true);
                    ArcherBow(o, t, loose, 0.26f, hx + dx * 8, hy + dy * 8, face, 96, 0.9f, ArcherFar);
                    ArcherThrow(o, ArcherGold, t, loose, 0.34f, hx + dx * 14, hy + dy * 14, face, 104, 46);
                    for (int i = -1; i <= 1; i++) ArcherBeam(o, i == 0 ? ArcherGold : ArcherWind, t, loose + 0.02f * Math.Abs(i), 0.4f, hx + dx * 12, hy + dy * 12, face + 11 * i, i == 0 ? 144 : 112, 0.95f, false, 0.2f, seed + i);
                    ArcherThrow(o, ArcherWind, t, 0.16f, 0.4f, hx + dx * 40, hy + dy * 40, face, 128, 50, 0.8f);
                    break;
                }
                case "hunters_mark":
                {
                    // The eye that has found it, and the sight closing in two turns of a screw.
                    float far = 40, x = dx * far, y = Body + dy * far, shut = 0.24f;
                    Aura(o, ArcherLeaf, 144, x, y, 0.75f * U(t, 0, 0.05f) * (1 - U(t, 0.35f, 0.62f)), true);
                    ArcherPiece(o, t < shut ? ArcherLeaf : ArcherGold, SkillFxArt.ArcSight + ((int)(t * 22) & 7), t < shut ? 136 - 40 * U(t, 0, shut) : 96, x, y, U(t, -0.03f, 0.05f), U(t, 0.42f, 0.7f));
                    Surge(o, ArcherLeaf, t, 0, 0.3f, 54, 0, 0);
                    Flare(o, ArcherGold, t, shut, 0.22f, 96, x, y, seed);
                    Surge(o, ArcherGold, t, shut, 0.36f, 62, x, y - 4);
                    break;
                }
                case "gale_step":
                {
                    // A hawk's wings open where they stood and close where they come to.
                    float go = Out(U(t, 0, 0.2f)), from = -c.Length, x = dx * from * (1 - go), y = Body + 6 + dy * from * (1 - go);
                    Aura(o, ArcherWind, 144, x, y, 0.85f * (1 - U(t, 0.2f, 0.55f)), true);
                    ArcherThrow(o, ArcherWind, t, 0, 0.4f, dx * from, Body + dy * from, face + 180, 116, 28);
                    ArcherBeam(o, ArcherWind, t, 0.02f, 0.46f, dx * (from - 20), Body - 4 + dy * (from - 20), face, Math.Max(96, c.Length + 60), 0.9f, true, 0.2f, seed);
                    ArcherHawk(o, t < 0.06f ? SkillFxArt.ArcRears : t < 0.12f ? SkillFxArt.ArcHalf : t < 0.22f ? SkillFxArt.ArcBeats : SkillFxArt.ArcGlides, 112 + 28 * go, x, y + 8, 0.95f, U(t, 0.24f, 0.56f), 0, ArcherLeaf);
                    ArcherThrow(o, ArcherLeaf, t, 0.2f, 0.36f, 0, Body, face, 124, 36);
                    Surge(o, ArcherWind, t, 0.2f, 0.4f, 58);
                    ArcherPlumes(o, 4, t, 0.2f, 0.7f, 0, Body + 26, 90, 34, seed, 24);
                    break;
                }
                case "power_shot":
                {
                    const float loose = 0.08f;
                    Aura(o, ArcherGold, 144, hx + dx * 8, hy + dy * 8, 0.9f * U(t, 0, 0.05f) * (1 - U(t, 0.2f, 0.6f)), true);
                    ArcherBow(o, t, loose, 0.36f, hx + dx * 10, hy + dy * 10, face, 128, 0.95f, ArcherFar);
                    ArcherThrow(o, ArcherGold, t, loose, 0.36f, hx + dx * 16, hy + dy * 16, face, 128, 56);
                    ArcherBeam(o, ArcherGold, t, loose, 0.5f, hx + dx * 14, hy + dy * 14, face, 192, 1, false, 0.2f, seed);
                    ArcherHoop(o, t, loose + 0.05f, 0.5f, hx + dx * 44, hy + dy * 44, face, 72);
                    ArcherHoop(o, t, loose + 0.16f, 0.52f, hx + dx * 92, hy + dy * 92, face, 104, 1, ArcherGold);
                    Quake(o, t, loose, 0.15f);
                    break;
                }
                case "chase_arrows":
                {
                    // Five great swoops of light, bowed out to every side and all come round to the one point.
                    const float loose = 0.05f;
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.55f, 0.45f, 0.5f);
                    Aura(o, ArcherGold, 224, hx + dx * 16, hy + dy * 16, 0.85f * (1 - U(t, 0.2f, 0.8f)), true);
                    ArcherBow(o, t, loose, 0.34f, hx + dx * 8, hy + dy * 8, face, 144, 1, ArcherFar);
                    for (int i = 0; i < 5; i++)
                    {
                        int side = i - 2, bow = side < 0 ? 1 : 0;
                        float at = loose + 0.03f * Math.Abs(side), long_ = side == 0 ? 176 : 144 + 16 * Math.Abs(side), turn = face + 24 * side;
                        if (!In(t, at, at + 0.72f)) continue;
                        int grown = Math.Min(3, (int)((t - at) / 0.045f));
                        ArcherPiece(o, side == 0 ? ArcherWind : Math.Abs(side) == 1 ? ArcherGold : ArcherLeaf, SkillFxArt.ArcSwoop + bow + 2 * grown, long_, hx + Cos(turn) * long_ * 0.52f, hy + Sin(turn) * long_ * 0.52f, 1, U(t, at + 0.3f, at + 0.72f), turn - 8 * side, Math.Abs(side) == 2);
                    }
                    ArcherThrow(o, ArcherGold, t, loose, 0.38f, hx + dx * 14, hy + dy * 14, face, 144, 60);
                    float px = hx + dx * 128, py = hy + dy * 128;
                    Flare(o, ArcherGold, t, 0.26f, 0.28f, 144, px, py, seed);
                    Surge(o, ArcherWind, t, loose, 0.4f, 100);
                    Surge(o, ArcherGold, t, 0.26f, 0.56f, 150, px * 0.6f, py * 0.6f);
                    Tide(o, ArcherGold, t, loose, 0.26f, 0.22f);
                    Tide(o, ArcherLeaf, t, 0.26f, 0.38f, 0.26f);
                    Roller(o, FxRamp.Dust, 4, t, loose, 0.6f, 20, 70, 48, seed, -dx * 10, -dy * 10);
                    ArcherPlumes(o, 3, t, 0.24f, 0.84f, dx * 60, Body + 30 + dy * 40, 180, 44, seed, 26);
                    Quake(o, t, loose, 0.15f);
                    break;
                }
                case "eagle_eye":
                {
                    // The hawk's face alone, opening its eyes above the one it lends them to; no hawk flies in before it.
                    const float open = 0.18f, EagleUp = 38;
                    float x = c.AwayX, y = c.AwayY;
                    Night(o, FxRamp.Night, t, 0, 0.1f, 0.9f, 0.4f, 0.55f);
                    Aura(o, ArcherGold, 256, x, y + 46, 0.85f * U(t, open - 0.1f, open + 0.05f) * (1 - U(t, 0.8f, 1.25f)), true);
                    if (t >= 0.04f)
                    {
                        int lid = t < open - 0.04f ? 0 : t < open ? 1 : t < open + 0.05f ? 2 : In(t, 0.7f, 0.76f) ? 1 : 3;
                        ArcherPiece(o, ArcherGold, SkillFxArt.ArcEye + lid, 224, x, y + EagleUp, U(t, 0.02f, 0.1f), U(t, 0.94f, 1.3f), 0, true, ArcherFar);
                    }
                    if (SkillFxArt.ArcPainted && t >= open + 0.05f && !In(t, 0.7f, 0.76f))
                    {
                        // Its eyes, brighter than its face, and a spark in each as they open.
                        float look = 1 - U(t, 0.94f, 1.15f);
                        for (int k = -1; k < 2; k += 2) Aura(o, ArcherGold, 64, x + 28 * k + 3, y + EagleUp + 5, look * 0.8f, true);
                        ArcherPiece(o, ArcherGold, SkillFxArt.ArcEye + SkillFxArt.ArcGaze, 224, x, y + EagleUp, look, 0, 0, true, 0xFFFFFF);
                        for (int k = -1; k < 2; k += 2) Flare(o, ArcherGold, t, open + 0.05f, 0.26f, 72, x + 28 * k + 3, y + EagleUp + 5, seed + k, 1);
                    }
                    Flare(o, ArcherGold, t, open + 0.03f, 0.3f, 192, x, y + EagleUp + 6, seed, 0.9f, true);
                    Surge(o, ArcherLeaf, t, 0, 0.36f, 74, x, y);
                    Surge(o, ArcherGold, t, open + 0.03f, 0.6f, 160, x, y);
                    Tide(o, ArcherGold, t, open + 0.03f, 0.45f, 0.26f);
                    Surge(o, ArcherLeaf, t, 0.74f, 0.44f, 120, x, y);
                    break;
                }
                case "explosive_arrow":
                {
                    const float loose = 0.06f;
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.5f, 0.5f, 0.5f);
                    Aura(o, FxRamp.Fire, 224, hx + dx * 8, hy + dy * 8, 0.9f * (1 - U(t, 0.2f, 0.8f)), true);
                    ArcherBow(o, t, loose, 0.44f, hx + dx * 12, hy + dy * 12, face, 160, 1, ArcherFar);
                    ArcherThrow(o, FxRamp.Fire, t, loose, 0.42f, hx + dx * 18, hy + dy * 18, face, 160, 70);
                    ArcherBeam(o, FxRamp.Fire, t, loose, 0.55f, hx + dx * 14, hy + dy * 14, face, 256, 1, false, 0.2f, seed);
                    Tide(o, FxRamp.Fire, t, loose, 0.4f, 0.26f);
                    Surge(o, FxRamp.Fire, t, loose, 0.5f, 132);
                    Flare(o, FxRamp.Fire, t, loose, 0.26f, 128, hx + dx * 16, hy + dy * 16, seed);
                    ArcherHoop(o, t, 0.2f, 0.6f, hx + dx * 66, hy + dy * 66, face, 112, 1, FxRamp.Fire);
                    Roller(o, FxRamp.Smoke, 4, t, loose + 0.04f, 0.55f, 24, 72, 48, seed, -dx * 12, -dy * 12);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.5f, 1.1f, 192, 40, 0, Body);
                    Quake(o, t, loose, 0.18f);
                    break;
                }
                case "piercing_arrow":
                {
                    const float loose = 0.07f;
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.85f, 0.45f, 0.58f);
                    Aura(o, ArcherGold, 256, hx + dx * 10, hy + dy * 10, 0.9f * (1 - U(t, 0.25f, 0.9f)), true);
                    ArcherBow(o, t, loose, 0.62f, hx + dx * 14, hy + dy * 14, face, 208, 1, ArcherFar);
                    ArcherThrow(o, ArcherGold, t, loose, 0.44f, hx + dx * 20, hy + dy * 20, face, 208, 90);
                    ArcherBeam(o, ArcherWind, t, loose, 0.9f, hx - dx * 60, hy - dy * 60, face, 448, 0.9f, true, 0.35f, seed + 3);
                    ArcherBeam(o, ArcherGold, t, loose, 0.75f, hx + dx * 12, hy + dy * 12, face, 320, 1, false, 0.3f, seed);
                    for (int k = 0; k < 3; k++)
                    {
                        // Each ring rings louder than the one before it.
                        float at = loose + 0.05f + 0.15f * k, d = 40 + 46 * k;
                        ArcherHoop(o, t, at, 0.85f, hx + dx * d, hy + dy * d, face, 96 + 32 * k, 1, k == 1 ? ArcherGold : ArcherWind);
                        Flare(o, k == 1 ? ArcherWind : ArcherGold, t, at, 0.2f, 72 + 28 * k, hx + dx * d, hy + dy * d, seed + k, 0.9f);
                    }
                    Surge(o, ArcherWind, t, loose, 0.42f, 110);
                    Surge(o, ArcherGold, t, loose + 0.35f, 0.6f, 170, dx * 60, dy * 60);
                    Tide(o, ArcherGold, t, loose, 0.24f, 0.3f);
                    Tide(o, ArcherGold, t, loose + 0.35f, 0.4f, 0.32f);
                    Roller(o, FxRamp.Dust, 7, t, loose, 0.7f, 20, 80, 56, seed, -dx * 14, -dy * 14);
                    Drift(o, ArcherGold, SkillFxArt.Motes, t, 0.3f, 1.35f, 288, 36, dx * 50, Body + dy * 50);
                    ArcherPlumes(o, 6, t, 0.4f, 1.0f, dx * 70, Body + 40 + dy * 50, 230, 60, seed, 32);
                    Quake(o, t, loose, 0.25f);
                    break;
                }
                case "hunting_hawk":
                {
                    // It rises out of the glove as great as the sky lets it, beats twice, and goes over.
                    const float up = 0.07f, beat = 0.42f, gone = 0.86f;
                    float x = c.AwayX, y = c.AwayY, rise = Out(U(t, up, 0.3f));
                    Night(o, FxRamp.Night, t, 0, 0.08f, 1.05f, 0.45f, 0.58f);
                    Aura(o, ArcherLeaf, 320, x, y + 40, 0.8f * U(t, 0, 0.12f) * (1 - U(t, 0.9f, 1.3f)), true);
                    Aura(o, ArcherGold, 128, x, y + Body, 0.8f * (1 - U(t, 0.1f, 0.4f)), true);
                    if (t >= 0.02f && t < beat) ArcherHawk(o, SkillFxArt.ArcRears, 112 + 80 * rise, x, y + 18 + 4 * rise, 0.95f, 0, ArcherDeep);
                    else if (t >= beat && t < gone) ArcherHawk(o, SkillFxArt.ArcBeating(t - beat, gone - beat), 224, x, y + 2 + 8 * U(t, beat, gone), 0.95f, 0, ArcherShade);
                    else if (t >= gone) ArcherHawk(o, SkillFxArt.ArcBeating(t - gone, gone - beat), 224, x, y + 10 + 54 * U(t, gone, 1.36f), 0.95f, U(t, gone + 0.1f, 1.36f), ArcherDeep);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = k == 0 ? up : k == 1 ? beat : gone;
                        Surge(o, k == 1 ? ArcherGold : ArcherLeaf, t, at, 0.44f + 0.06f * k, 90 + 44 * k, x, y);
                        Tide(o, k == 1 ? ArcherGold : ArcherLeaf, t, at, 0.34f, 0.24f + 0.05f * k);
                        Quake(o, t, at, 0.1f + 0.07f * k);
                    }
                    Flare(o, ArcherGold, t, beat, 0.28f, 192, x, y + 20, seed, 0.9f, true);
                    ArcherThrow(o, ArcherWind, t, beat, 0.4f, x, y - 4, 270, 192, 40, 0.8f);
                    ArcherThrow(o, ArcherWind, t, gone, 0.44f, x, y - 4, 270, 256, 48, 0.8f);
                    Roller(o, FxRamp.Dust, 9, t, beat, 0.7f, 40, 124, 56, seed, x, y);
                    ArcherPlumes(o, 10, t, 0.36f, 1.25f, x, y + 70, 290, 90, seed, 32);
                    break;
                }
                case "running_shot":
                {
                    // Wings open at the heels, as wide as a house, beat twice, and the wind they raise goes round and out.
                    const float beat = 0.23f, last = 0.52f;
                    float x = c.AwayX, y = c.AwayY, back = dx < 0 ? 0 : 180;
                    Night(o, FxRamp.Night, t, 0, 0.07f, 1.0f, 0.42f, 0.56f);
                    Aura(o, ArcherWind, 288, x, y + 4, 0.9f * (1 - U(t, 0.8f, 1.4f)), true, true);
                    Aura(o, ArcherLeaf, 176, x, y + 14, 0.8f * U(t, 0, 0.06f) * (1 - U(t, 0.6f, 1.1f)), true);
                    int open = t < 0.05f ? 0 : t < 0.12f ? 1 : t < beat ? 2 : t < beat + 0.1f ? 1 : t < last ? 2 : t < last + 0.06f ? 1 : t < last + 0.12f ? 0 : 2;
                    if (t >= 0.02f) ArcherPiece(o, ArcherGold, SkillFxArt.ArcHeel + open, t < 0.08f ? 144 : 224, x, y + 24 + (open == 0 ? -4 : 0), 0.95f, U(t, last + 0.24f, 1.4f), 0, true, ArcherFar);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = k == 0 ? 0.03f : k == 1 ? beat : last;
                        ArcherPiece(o, k == 1 ? ArcherLeaf : ArcherWind, SkillFxArt.ArcGale + ((int)((t - at) * 18) & 3), 128 + 48 * k + 90 * Out(U(t, at, at + 0.5f)), x, y, In(t, at, at + 0.6f) ? 1 : 0, U(t, at + 0.2f, at + 0.6f));
                        Surge(o, k == 1 ? ArcherGold : ArcherWind, t, at, 0.44f + 0.08f * k, 90 + 46 * k, x, y);
                        Tide(o, k == 1 ? ArcherLeaf : ArcherWind, t, at, 0.36f, 0.22f + 0.05f * k);
                        Quake(o, t, at, 0.08f + 0.06f * k);
                    }
                    for (int k = -1; k <= 1; k++) ArcherBeam(o, k == 0 ? ArcherGold : ArcherWind, t, last, 0.52f, x - Cos(back) * 140, y + 4 + 26 * k, back, k == 0 ? 240 : 176, 0.6f, true, 0.14f, seed + k);
                    Flare(o, ArcherGold, t, last, 0.28f, 144, x, y + 8, seed, 0.9f, true);
                    Roller(o, FxRamp.Dust, 7, t, beat, 0.7f, 24, 104, 48, seed, x, y);
                    ArcherPlumes(o, 7, t, 0.5f, 1.05f, x, y + 60, 240, 70, seed, 30);
                    Drift(o, ArcherWind, SkillFxArt.Motes, t, 0.7f, 1.5f, 224, 34, x, y + Body);
                    break;
                }
                case "arrow_rain":
                {
                    const float loose = 0.06f, passes = 0.36f, falls = 0.72f;
                    Night(o, FxRamp.Night, t, 0, 0.06f, 1.1f, 0.45f, 0.6f);
                    Aura(o, ArcherGold, 256, 0, Body + 30, 0.85f * (1 - U(t, 0.3f, 0.9f)), true);
                    ArcherBow(o, t, loose, 0.5f, 0, Body + 46, 90, 256, 1, ArcherFar);
                    ArcherThrow(o, ArcherGold, t, loose, 0.42f, 0, Body + 40, 90, 224, 70);
                    ArcherHost(o, ArcherGold, false, 1, t, loose, 0.42f, dx * 10, Body + 100, 90 - dx * 8, 260, 0, 224, seed);
                    Surge(o, ArcherGold, t, loose, 0.44f, 110);
                    Tide(o, ArcherGold, t, loose, 0.26f, 0.28f);
                    Flare(o, ArcherGold, t, loose, 0.26f, 144, 0, Body + 46, seed, 1, true);
                    ArcherHost(o, FxRamp.Night, true, 3, t, passes, 0.62f, dx * 20, dy * 20, face, 420, 260, 256, seed + 1, 0.9f, true);
                    Tide(o, ArcherWind, t, passes, 0.3f, 0.22f);
                    ArcherHost(o, ArcherGold, false, 3, t, falls, 0.56f, dx * 40, 10 + dy * 20, 270 + dx * 14, 330, 330, 224, seed + 2, 0.95f, true, ArcherFar);
                    Surge(o, ArcherGold, t, falls + 0.2f, 0.6f, 176, dx * 40, dy * 30);
                    Tide(o, ArcherGold, t, falls + 0.2f, 0.4f, 0.32f);
                    Roller(o, FxRamp.Dust, 8, t, falls + 0.24f, 0.7f, 60, 140, 56, seed, dx * 40, dy * 30);
                    Drift(o, ArcherGold, SkillFxArt.Motes, t, 0.8f, 1.6f, 288, 34, dx * 30, Body);
                    Quake(o, t, loose, 0.15f);
                    Quake(o, t, falls + 0.2f, 0.25f);
                    break;
                }
                case "arrow_storm": ArcherStormGrand(c, t, o, face, dx, dy, seed); break;
                case "sky_piercer": ArcherSkyGrand(c, t, o, face, dx, dy, seed); break;
            }
        }

        // How long the great layer of a skill lasts, where that is longer than its fine one.
        static float ArcherGrandLife(string skill) => skill switch
        {
            "volley" => 0.72f, "hunters_mark" => 0.74f, "gale_step" => 0.9f, "power_shot" => 0.9f,
            "chase_arrows" => 1.12f, "eagle_eye" => 1.36f, "explosive_arrow" => 1.14f,
            "piercing_arrow" => 1.42f, "hunting_hawk" => 1.64f, "running_shot" => 1.56f, "arrow_rain" => 1.66f,
            "arrow_storm" => 4.6f, "sky_piercer" => 3.7f, _ => 0,
        };

        // Arrow storm. The light goes and a bow is seen to hang across the whole sky; it is loosed three times with the
        // ranger's own; the shadow of what it loosed goes over the ground; then it falls, wave after wave, each wider.
        // One breath of nothing. And the last arrow of all, as long as the screen is high.
        const float StormDown = 1.24f, StormLast = 3.2f, StormEnd = 4.6f;

        static void ArcherStormGrand(in FxContext c, float t, List<FxStamp> o, float face, float dx, float dy, int seed)
        {
            float ax = c.AwayX, ay = c.AwayY, lean = 270 + dx * 13, fx = ax + dx * 30, fy = ay + dy * 20;
            Night(o, FxRamp.Night, t, 0, 0.1f, 3.6f, 0.95f, 0.7f);
            Aura(o, ArcherGold, 320, ax * 0.5f, ay * 0.5f + 54, 0.8f * U(t, 0, 0.2f) * (1 - U(t, 0.6f, 1.2f)), true);
            Drift(o, ArcherGold, SkillFxArt.Motes, t, 0, 0.7f, 288, 60, 0, 30, 1, 0.4f, true);
            // The bow of the sky, loosed with every one of the ranger's own.
            const float by = 68;
            if (t < 0.19f) ArcherBow(o, t, 0.17f, 9, 0, by, 90, 352, 1, ArcherFar);
            else ArcherBow(o, t, 0.37f, StormDown, 0, by, 90, 352, 1, ArcherFar, true, 0.19f, 0.5f);
            for (int k = 0; k < 2; k++)
            {
                float at = k == 0 ? 0.17f : 0.37f;
                ArcherThrow(o, ArcherGold, t, at, 0.4f, 0, by - 20, 90, 256 + 96 * k, 60);
                ArcherHost(o, ArcherGold, false, 1 + k, t, at, 0.36f, 0, 90, 90, 300, 150, 256, seed + k, 1, true);
                Surge(o, k == 0 ? ArcherWind : ArcherGold, t, at, 0.4f + 0.14f * k, 100 + 80 * k, 0, 0);
                Tide(o, ArcherGold, t, at, 0.2f + 0.1f * k, 0.26f + 0.12f * k);
            }
            Flare(o, ArcherGold, t, 0.37f, 0.3f, 256, 0, by, seed, 1, true);
            Blaze(o, ArcherGold, t, 0.37f, 0.26f, 2);
            Quake(o, t, 0.17f, 0.2f);
            Quake(o, t, 0.37f, 0.45f);
            // Their shadows, and nothing yet to be seen of them.
            ArcherHost(o, FxRamp.Night, true, 3, t, 0.5f, 0.6f, 0, 0, face, 520, 300, 320, seed + 3, 0.95f, true);
            ArcherHost(o, FxRamp.Night, true, 3, t, 0.72f, 0.6f, 0, 0, face, 520, 300, 320, seed + 6, 0.95f, true);
            // It falls: five waves, more and closer each time.
            for (int k = 0; k < 5; k++)
            {
                float at = StormDown + 0.36f * k, hit = at + 0.24f, grow = k / 4f;
                ArcherHost(o, ArcherGold, false, 2 + (k + 1) / 2, t, at, 0.5f, fx, fy + 10, lean, 420, 340, 256 + 64 * grow, seed + 9 + 3 * k, 0.95f, true, k < 2 ? ArcherFar : 0);
                Surge(o, k % 2 == 0 ? ArcherGold : ArcherWind, t, hit, 0.5f, 110 + 80 * grow, fx, fy);
                Tide(o, ArcherGold, t, hit, 0.3f, 0.2f + 0.2f * grow);
                Flare(o, ArcherGold, t, hit, 0.26f, 144 + 80 * grow, fx + 70 * (Rnd(seed, k, 791) - 0.5f), fy + 40 * (Rnd(seed, k, 792) - 0.5f), seed + k, 0.9f, true);
                Quake(o, t, hit, 0.2f + 0.25f * grow);
                if (k % 2 == 0) Roller(o, FxRamp.Dust, 7, t, hit, 0.6f, 40, 120 + 40 * grow, 56, seed + k, fx, fy);
            }
            // The breath: only what light there is, and the last one coming.
            Aura(o, ArcherGold, 192, fx, fy + 60, 0.7f * U(t, StormLast - 0.3f, StormLast - 0.06f) * (1 - U(t, StormLast, StormLast + 0.1f)), true);
            Blaze(o, ArcherGold, t, StormLast, 0.38f, 2);
            Quake(o, t, StormLast, 0.8f, 0.16f);
            Tide(o, ArcherGold, t, StormLast, 0.6f, 0.5f);
            if (t >= StormLast) Aura(o, ArcherGold, 448, fx, fy + 8, 0.95f * (1 - U(t, StormLast + 0.2f, StormLast + 1.1f)), true, true);
            Flare(o, ArcherGold, t, StormLast, 0.36f, 352, fx, fy + 6, seed + 7, 1, true);
            Surge(o, ArcherGold, t, StormLast, 0.7f, 224, fx, fy);
            Surge(o, ArcherWind, t, StormLast + 0.1f, 0.7f, 200, fx, fy);
            Roller(o, FxRamp.Dust, 12, t, StormLast, 1.0f, 40, 170, 72, seed + 5, fx, fy);
            ArcherFlown(o, ArcherGold, SkillFxArt.ArcArrow, t, StormLast - 0.09f, 0.09f, fx, fy + 120, 270, -200, 200, 256, 1, true, 0, 1);
            if (In(t, StormLast, StormEnd))
            {
                // It stands where it struck, as a tower does, and comes apart into gold.
                float age = t - StormLast, shake = 2.2f * (float)(Math.Sin(age * 60) * Math.Exp(-age * 7));
                Column(o, ArcherGold, t, StormLast, StormLast + 0.7f, fx, fy, 72, 220, 0.8f, true);
                ArcherPiece(o, ArcherGold, SkillFxArt.ArcArrow, 256, fx, fy + 120, 1, U(t, StormLast + 0.6f, StormEnd - 0.2f), 270 + shake, true);
            }
            Drift(o, ArcherGold, SkillFxArt.Motes, t, StormLast + 0.2f, StormEnd, 352, 50, fx, fy + 20);
            ArcherPlumes(o, 12, t, StormLast + 0.1f, 1.3f, ax, ay + 76, 310, 100, seed + 4, 36);
        }

        // The sky pierced. The string is let go almost at once: one line from edge to edge, and in its wake three rings of
        // cloud, each wider. The hawk that was in the arrow opens over the line; the rings answer one by one; everything
        // stands; then the whole line goes up in light.
        const float SkyLoose = 0.09f, SkyLast = 2.0f, SkyEnd = 3.7f;

        static void ArcherSkyGrand(in FxContext c, float t, List<FxStamp> o, float face, float dx, float dy, int seed)
        {
            float hx = dx * 9, hy = Body + dy * 9;
            Night(o, FxRamp.Night, t, 0, 0.05f, 2.7f, 0.95f, 0.74f);
            Aura(o, ArcherGold, 320, hx, hy, 0.95f * (1 - U(t, 0.2f, 1.0f)), true);
            // The bow, as high as the screen, already at the full.
            if (t < SkyLoose) ArcherPiece(o, ArcherGold, SkillFxArt.ArcBow + (t < 0.03f ? 6 : 7), 288, hx + dx * 18 - dx * 41, hy + dy * 18 - dy * 41, 1, 0, face, true, ArcherFar);
            else ArcherBow(o, t, SkyLoose, 0.95f, hx + dx * 18, hy + dy * 18, face, 288, 1, ArcherFar, true, 0, 0.55f);
            ArcherThrow(o, ArcherGold, t, SkyLoose, 0.5f, hx + dx * 26, hy + dy * 26, face, 288, 120);
            ArcherThrow(o, ArcherWind, t, SkyLoose + 0.09f, 0.55f, hx + dx * 26, hy + dy * 26, face, 352, 140, 0.8f);
            ArcherThrow(o, ArcherWind, t, SkyLoose, 0.4f, -dx * 10, Body - dy * 10, face + 180, 176, 40, 0.9f);
            Blaze(o, ArcherGold, t, SkyLoose, 0.34f, 2);
            Quake(o, t, SkyLoose, 0.6f, 0.12f);
            Tide(o, ArcherGold, t, SkyLoose, 0.4f, 0.42f);
            Flare(o, ArcherGold, t, SkyLoose, 0.32f, 256, hx + dx * 14, hy + dy * 14, seed);
            Surge(o, ArcherGold, t, SkyLoose, 0.6f, 190);
            Roller(o, FxRamp.Dust, 9, t, SkyLoose, 0.8f, 24, 110, 64, seed, -dx * 16, -dy * 16);
            // The line, from behind them to past the edge.
            ArcherBeam(o, ArcherWind, t, SkyLoose, 1.5f, hx - dx * 70, hy - dy * 70, face, 448, 0.9f, true, 0.4f, seed + 3);
            ArcherBeam(o, ArcherGold, t, SkyLoose, 1.3f, hx + dx * 8, hy + dy * 8, face, 448, 1, true, 0.4f, seed);
            for (int k = 0; k < 3; k++)
            {
                float d = 34 + 46 * k, x = hx + dx * d, y = hy + dy * d, size = 96 + 32 * k, first = 0.18f + 0.14f * k, again = 1.0f + 0.22f * k;
                FxRamp ramp = k == 1 ? ArcherGold : ArcherWind;
                // It opens as the shot goes through, and rings when its turn comes; all stand till the last.
                if (In(t, first, SkyLast)) ArcherHoop(o, t, first, 9, x, y, face, size * (1 + 0.1f * U(t, again, again + 0.08f)), 0.9f, ramp, true, 0.99f);
                Flare(o, ramp, t, first, 0.24f, 112 + 32 * k, x, y, seed + k, 0.9f, true);
                Flare(o, ArcherGold, t, again, 0.3f, 176 + 56 * k, x, y, seed + 3 + k, 1, true);
                Surge(o, ramp, t, again, 0.55f, 120 + 40 * k, x, y);
                Tide(o, ArcherGold, t, again, 0.26f, 0.24f + 0.08f * k);
                Quake(o, t, first, 0.15f + 0.05f * k);
                Quake(o, t, again, 0.25f + 0.12f * k);
                // The last: every ring is thrown wide.
                ArcherHoop(o, t, SkyLast + 0.03f * k, 0.9f, x, y, face, size * 1.45f, 1, ramp, true, 0.2f);
            }
            // The hawk over it, dim, its wings from edge to edge.
            if (In(t, 0.5f, SkyLast)) ArcherHawk(o, SkillFxArt.ArcBeating(t - 0.16f, 0.68f), 224, 0, 2 + 6 * U(t, 0.5f, SkyLast), 0.9f * U(t, 0.5f, 0.75f), 0, ArcherShade, ArcherGold);
            else if (In(t, SkyLast, SkyEnd)) ArcherHawk(o, t < SkyLast + 0.08f ? SkillFxArt.ArcBeats : t < SkyLast + 0.15f ? SkillFxArt.ArcHalf : SkillFxArt.ArcRears, 256, 0, 10 + 22 * U(t, SkyLast, SkyEnd), 0.95f, U(t, SkyLast + 0.35f, SkyEnd - 0.4f), ArcherDeep, ArcherGold);
            Drift(o, ArcherGold, SkillFxArt.Falling, t, 0.6f, SkyLast - 0.1f, 320, 40, dx * 40, Body + dy * 40, 0.9f, 0.7f, true);
            // The whole line at once.
            ArcherBeam(o, ArcherWind, t, SkyLast, 0.9f, hx - dx * 110, hy - dy * 110, face, 448, 1, true, 0.3f, seed + 5);
            ArcherBeam(o, ArcherGold, t, SkyLast, 0.8f, hx + dx * 6, hy + dy * 6, face, 448, 1, true, 0.3f, seed + 1);
            Aura(o, ArcherGold, 448, hx + dx * 60, hy + dy * 60, t < SkyLast ? 0 : 0.95f * (1 - U(t, SkyLast + 0.15f, SkyLast + 1f)), true);
            Blaze(o, ArcherGold, t, SkyLast, 0.38f, 2);
            Quake(o, t, SkyLast, 0.8f, 0.16f);
            Tide(o, ArcherGold, t, SkyLast, 0.6f, 0.5f);
            Surge(o, ArcherGold, t, SkyLast, 0.7f, 224, dx * 50, dy * 50);
            Surge(o, ArcherWind, t, SkyLast + 0.1f, 0.75f, 224, dx * 50, dy * 50);
            Flare(o, ArcherGold, t, SkyLast, 0.36f, 352, hx + dx * 88, hy + dy * 88, seed + 9, 1, true);
            Roller(o, FxRamp.Dust, 10, t, SkyLast, 1.0f, 40, 160, 72, seed + 5);
            Drift(o, ArcherGold, SkillFxArt.Motes, t, SkyLast + 0.2f, SkyEnd, 352, 44, dx * 40, Body);
            ArcherPlumes(o, 13, t, SkyLast, SkyEnd - SkyLast, 0, 84, 320, 110, seed + 4, 36);
        }

        // ---- where a shot goes ----

        static void ArcherGrandShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), speed = c.Span > 0 ? c.Length / c.Span : 320, come = speed * t;
            FxRamp ramp = skill == "explosive_arrow" ? FxRamp.Fire : ArcherGold;
            float size = skill switch { "power_shot" => 72, "explosive_arrow" => 88, "piercing_arrow" => 128, "sky_piercer" => 192, _ => 0 };
            if (size <= 0) return;
            // The great arrow about the small one. It is no longer than the way it has come.
            size = Math.Min(size, Math.Max(32, come + 24));
            Aura(o, ramp, size * 0.9f, -dx * 6, -dy * 6, 0.8f);
            ArcherPiece(o, ramp, SkillFxArt.ArcArrow, size, -dx * size * 0.36f, -dy * size * 0.36f, 1, 0, face, false);
            ArcherPiece(o, ArcherWind, SkillFxArt.ArcSnap, size * 0.7f, -dx * 4, -dy * 4, 0.6f, 0.2f + 0.6f * Frac(t * 7), face);
        }

        // ---- where it strikes ----

        static void ArcherGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), R = Math.Max(c.Radius, 24);
            int seed = c.Seed;
            switch (skill)
            {
                case "volley":
                    Flare(o, ArcherGold, t, 0, 0.18f, 48, 0, 0, seed);
                    break;
                case "hunters_mark":
                    Aura(o, ArcherLeaf, 112, 0, 0, 0.7f * (1 - U(t, 0.4f, 0.8f)), true);
                    ArcherPiece(o, t < 0.16f ? ArcherLeaf : ArcherGold, SkillFxArt.ArcSight + ((int)(Math.Min(t, 0.16f) * 24) & 7), t < 0.16f ? 128 - 48 * U(t, 0, 0.16f) : 80, 0, 0, 0.95f, U(t, 0.5f, 0.82f));
                    Flare(o, ArcherGold, t, 0.16f, 0.22f, 80, 0, 0, seed);
                    Surge(o, ArcherGold, t, 0.16f, 0.36f, 52);
                    break;
                case "power_shot":
                    Flare(o, ArcherGold, t, 0, 0.24f, 96, 0, 0, seed);
                    Surge(o, ArcherGold, t, 0, 0.4f, 58);
                    ArcherThrow(o, ArcherWind, t, 0.02f, 0.36f, dx * 6, dy * 6, face, 80, 40);
                    break;
                case "chase_arrows":
                    // The swoop's last turn, coming down on it from whichever side.
                    ArcherPiece(o, ArcherGold, SkillFxArt.ArcSwoop + 6 + (seed & 1), 80, -dx * 34, -dy * 34, 0.95f, U(t, 0.06f, 0.34f), face, false);
                    Flare(o, ArcherGold, t, 0, 0.22f, 80, 0, 0, seed);
                    Surge(o, ArcherLeaf, t, 0, 0.36f, 46);
                    break;
                case "explosive_arrow":
                    Aura(o, FxRamp.Fire, 176, 0, 4, 0.95f * (1 - U(t, 0.15f, 0.7f)), true);
                    Tide(o, FxRamp.Fire, t, 0, 0.42f, 0.32f);
                    Flare(o, FxRamp.Fire, t, 0, 0.32f, 208, 0, 4, seed);
                    Surge(o, FxRamp.Fire, t, 0, 0.5f, 128);
                    Surge(o, FxRamp.Gold, t, 0.12f, 0.46f, 84);
                    Roller(o, FxRamp.Smoke, 6, t, 0.05f, 0.7f, 16, 88, 44, seed);
                    Spray(o, FxRamp.Fire, SkillFxArt.Outward, t, 0.02f, 0.5f, 176, 0, 4, seed);
                    Drift(o, FxRamp.Fire, SkillFxArt.Motes, t, 0.3f, 1.2f, 176, 40, 0, 10);
                    Quake(o, t, 0, 0.25f);
                    break;
                case "piercing_arrow":
                    Flare(o, ArcherGold, t, 0, 0.26f, 144, 0, 0, seed);
                    Surge(o, ArcherGold, t, 0, 0.46f, 90);
                    ArcherThrow(o, ArcherWind, t, 0, 0.42f, dx * 8, dy * 8, face, 128, 60);
                    ArcherHoop(o, t, 0.06f, 0.7f, dx * 24, dy * 24, face, 104, 1, ArcherGold);
                    Quake(o, t, 0, 0.2f);
                    break;
                case "hunting_hawk":
                {
                    // It comes down on the prey head first, its beak where the prey is, long enough to be seen, and opens its wings as it takes hold.
                    const float strike = 0.12f;
                    if (t < strike) ArcherHawk(o, SkillFxArt.ArcStoops, 96, 0, 80 * (1 - t / strike) + 46, 0.95f, 0, ArcherFar, ArcherGold, false);
                    else ArcherHawk(o, SkillFxArt.ArcRears, 144, 0, 22 + 24 * U(t, strike, 0.6f), 0.9f, U(t, strike + 0.12f, 0.56f), ArcherFar);
                    Flare(o, ArcherGold, t, strike, 0.22f, 96, 0, 0, seed);
                    Surge(o, ArcherLeaf, t, strike, 0.42f, 72);
                    break;
                }
                case "arrow_rain":
                    ArcherHost(o, ArcherGold, false, 1, t, 0, 0.34f, 0, 26, 270 + dx * 14, 150, 0, R * 3.4f, seed, 0.9f, true);
                    Aura(o, ArcherGold, 2.6f * R, 0, 0, 0.55f * (1 - U(t, 0.2f, 0.8f)), true, true);
                    Surge(o, ArcherGold, t, 0.2f, 0.5f, R * 1.25f);
                    break;
                case "arrow_storm":
                    // Each beat falls on its own ground; the sky and the dark are the cast's.
                    ArcherHost(o, ArcherGold, false, 2, t, 0, 0.36f, 0, 40, 270 + dx * 13, 240, R * 1.1f, R * 2.1f, seed, 0.95f, true);
                    Aura(o, ArcherGold, 2.4f * R, 0, 0, 0.5f * (1 - U(t, 0.25f, 0.9f)), true, true);
                    Surge(o, seed % 2 == 0 ? ArcherGold : ArcherWind, t, 0.2f, 0.56f, R * 1.15f);
                    Flare(o, ArcherGold, t, 0.2f, 0.24f, R * 1.3f, R * (Rnd(seed, 0, 795) - 0.5f), R * 0.7f * (Rnd(seed, 1, 795) - 0.5f), seed, 0.8f, true);
                    break;
                case "sky_piercer":
                    Aura(o, ArcherGold, 256, 0, 0, 0.9f * (1 - U(t, 0.2f, 0.9f)), true);
                    Flare(o, ArcherGold, t, 0, 0.36f, 256, 0, 0, seed);
                    Surge(o, ArcherGold, t, 0, 0.6f, 160);
                    Surge(o, ArcherWind, t, 0.12f, 0.6f, 130);
                    ArcherThrow(o, ArcherWind, t, 0.02f, 0.5f, dx * 10, dy * 10, face, 208, 80);
                    ArcherHoop(o, t, 0.06f, 1.1f, dx * 20, dy * 20, face, 160, 1, ArcherGold);
                    Roller(o, FxRamp.Dust, 8, t, 0.02f, 0.8f, 20, 96, 56, seed);
                    Quake(o, t, 0, 0.5f, 0.12f);
                    break;
            }
        }
    }
}
