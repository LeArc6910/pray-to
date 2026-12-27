using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the summoner's effects (Docs/PlayerMotion.md 4): laid before the doors and wisps themselves,
    // so what is fine is seen over what is wide. A call and its answer: a door opens in the floor, and what comes out of
    // it is a beast of ghost fire. Nothing here is a plain ring: a wave is will-o'-wisps chasing each other outward.
    static partial class SkillFx
    {
        // ---- the class's great pieces ----

        // The last piece laid, seen through a darker air.
        static void SummonerDim(List<FxStamp> o, uint tint)
        {
            FxStamp last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // The great door: struck into the floor shut, its leaves drawn apart over open seconds, and from until on closed
        // again (or, left open, simply worn away).
        static void SummonerGate(List<FxStamp> o, FxRamp ramp, float t, float from, float until, float R, float cx, float cy, float open = 0.3f, float turn = 0, bool closes = true, float alpha = 1, float under = 9)
        {
            const float shut = 0.16f, gone = 0.34f;
            float last = until + (closes ? shut : 0) + gone;
            if (!In(t, from, last)) return;
            float grow = 0.55f + 0.45f * Out(U(t, from, from + 0.08f)), u = U(t, from + 0.06f, from + 0.06f + open);
            int leaf = Math.Min(3, (int)(u * 3.99f));
            if (closes && t >= until) leaf = Math.Min(leaf, (int)(2.99f * (1 - U(t, until, until + shut))));
            float w = U(t, last - gone, last);
            Put(o, FxShape.OfSummoner, ramp, SkillFxArt.Wide(2 * R * grow), SkillFxArt.CallFrame(SkillFxArt.CallDoor, leaf, w <= 0 ? 0 : 1 + (int)(2.9f * w)), cx, cy, alpha * (1 - 0.5f * w), turn, true);
            // From under on something stands before it: it falls back into the dark.
            if (t >= under) SummonerDim(o, 0x8C8894u);
        }

        // A ring of will-o'-wisps running round and out to R, and coming to bits there.
        static void SummonerFireRing(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float cx = 0, float cy = 0, float start = 0.25f, float spin = 90, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            // The fires flicker in a small ring. A great one is only turned: every frame of it is a large picture.
            int flicker = R > 100 ? 0 : (int)(t * 12) & 3;
            Put(o, FxShape.OfSummoner, ramp, SkillFxArt.Wide(2 * R * (start + (1 - start) * Out(U(u, 0, 0.8f)))), SkillFxArt.CallFrame(SkillFxArt.CallFires, flicker, (int)(U(u, 0.35f, 1) * 3.9f)), cx, cy, alpha * (u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.6f), spin * u, ground);
        }

        // One beast's spirit flying the way of heading. It is a face from the side: it leans into a climb or a dive, but
        // never so far that it stands on its ear.
        static void SummonerSpirit(List<FxStamp> o, FxRamp ramp, float t, float size, float x, float y, float heading, int worn, float alpha, bool ground = true)
        {
            const float Most = 52;
            bool left = Cos(heading) < -0.01f;
            float lean = Math.Max(-Most, Math.Min(Most, (float)Math.Asin(Math.Max(-1, Math.Min(1, Sin(heading)))) * Deg));
            Put(o, FxShape.OfSummoner, ramp, SkillFxArt.Wide(size), SkillFxArt.BeastFrame(SkillFxArt.PaintBeastWraith, SkillFxArt.BeastStep((int)(t * 11), left), worn), x, y, alpha, left ? 180 - lean : lean, ground);
        }

        // It is flung out from the middle along a, from near to far, and burns out.
        static void SummonerFling(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float size, float a, float near, float far, float cx = 0, float cy = 0, float alpha = 1, bool ground = true, float bend = 0)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, r = near + (far - near) * Out(u), b = a + bend * u;
            SummonerSpirit(o, ramp, t, size * (0.6f + 0.4f * U(u, 0, 0.25f)), cx + Cos(b) * r, cy + Sin(b) * r, b + bend * 0.5f, u < 0.5f ? 0 : 1 + (int)((u - 0.5f) * 5.9f), alpha * (u < 0.7f ? 1 : 1 - (u - 0.7f) * 2), ground);
        }

        // It runs round the middle: from a0 by sweep, at r, from its birth to its end.
        static void SummonerCircle(List<FxStamp> o, FxRamp ramp, float t, float from, float until, float size, float a0, float sweep, float r0, float r1, float cx = 0, float cy = 0, float alpha = 1, bool ground = true, float squash = 0.8f)
        {
            if (!In(t, from, until)) return;
            float u = U(t, from, until), a = a0 + sweep * u, r = r0 + (r1 - r0) * Out(u), x = Cos(a) * r, y = Sin(a) * r * squash, side = Math.Sign(sweep);
            float heading = (float)Math.Atan2(Cos(a) * side * squash, -Sin(a) * side) * Deg;
            SummonerSpirit(o, ramp, t, size, cx + x, cy + y, heading, u < 0.68f ? 0 : 1 + (int)((u - 0.68f) * 9.2f), alpha * U(u, 0, 0.1f), ground);
        }

        // One that faces us, foot at y. It is up out of the door whole and at once, and goes down into it again. Until its eyes
        // are open it stands in the dark.
        static void SummonerStands(List<FxStamp> o, FxRamp ramp, int kind, float width, float t, float from, float until, float x, float foot, int pose, bool shut, uint tint, float climb = 0.15f, float fall = 0.24f, float alpha = 1)
        {
            if (!In(t, from, until + fall)) return;
            float u = U(t, from, from + climb), v = U(t, until, until + fall), up = v > 0 ? 1 - v * v : 0.12f + 0.88f * Out(u);
            int wide = SkillFxArt.Wide(width);
            // Its paws are a little above the end of the picture.
            float end = foot - wide * 0.03f;
            Put(o, FxShape.OfSummoner, ramp, wide, SkillFxArt.BeastRising(kind, pose, up), x, end + SkillFxArt.BeastTall(kind, wide, up) / 2f, alpha * U(u, 0, 0.3f) * (1 - 0.6f * v), 0, true);
            if (shut) SummonerDim(o, 0xA8A8C0u); else if (tint != 0) SummonerDim(o, tint);
            // The eyes burn: they are what is found first in so large a shape.
            if (shut || up < 1) return;
            var eyes = SkillFxArt.BeastEyes(kind);
            float middle = end + SkillFxArt.BeastHeight(kind, wide) / 2f;
            for (int side = -1; side <= 1; side += 2)
                Put(o, FxShape.Glint, FxRamp.Holy, wide > 200 ? 13 : 9, 2, x + wide * (eyes.X + side * eyes.Apart), middle + wide * eyes.Y, 0.9f, 0, true);
        }

        // A paw drawn up over a tenth of a second and brought down at a moment.
        static int SummonerPaw(float t, float at) =>
            t < at - 0.13f || t >= at + 0.2f ? SkillFxArt.PawDown : t < at - 0.08f ? SkillFxArt.PawUp : t < at ? SkillFxArt.PawHigh : t < at + 0.13f ? SkillFxArt.PawStruck : SkillFxArt.PawUp;

        // How loud: up in a twentieth of a second, and dying away before until.
        static int SummonerRoar(float t, float at, float until) =>
            t < at - 0.03f || t >= until ? 0 : t < at ? 1 : t < at + 0.03f || t >= until - 0.05f ? 2 : 3;

        // A beast bounding to the left or right.
        static void SummonerRun(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float size, float x0, float x1, float y, float hop, float alpha = 1, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int stride = (int)(t * 13) & 3;
            Put(o, FxShape.OfSummoner, ramp, SkillFxArt.Wide(size), SkillFxArt.BeastFrame(SkillFxArt.PaintBeastRun, SkillFxArt.BeastStep(stride, x1 < x0), u < 0.76f ? 0 : 1 + (int)((u - 0.76f) * 12.4f)), x0 + (x1 - x0) * Out(u), y + hop * (float)Math.Sin(u * Math.PI), alpha * U(u, 0, 0.12f) * (u < 0.75f ? 1 : 1 - (u - 0.75f) * 2.5f), 0, ground);
        }

        // The furrows of a paw as wide as the view.
        static void SummonerRend(List<FxStamp> o, FxRamp ramp, float t, float at, float life, float size, float x, float y, float turn, bool ground = false)
        {
            if (!In(t, at, at + life)) return;
            float u = (t - at) / life;
            Put(o, FxShape.OfSummoner, ramp, SkillFxArt.Wide(size * (0.72f + 0.28f * Out(U(u, 0, 0.3f)))), SkillFxArt.CallFrame(SkillFxArt.CallClaw, 0, (int)(u * 3.9f)), x, y, u < 0.5f ? 1 : 1.7f * (1 - u) + 0.1f, turn, ground);
        }

        static void SummonerGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            const float A = Lead;
            const FxRamp Blue = FxRamp.Spirit, Veil = FxRamp.Violet;
            float R = c.Radius, dir = c.Dir * Deg, dx = Cos(dir), dy = Sin(dir);
            int seed = c.Seed;
            switch (skill)
            {
                // ---- To level 8: something beyond the body, a second of it at most ----

                case "spirits":
                    Aura(o, Blue, 160, 0, 4, 0.5f * U(t, 0, 0.1f) * (1 - U(t, 0.4f, 0.85f)), true, true);
                    for (int i = 0; i < 2; i++)
                    {
                        SummonerPlace(i, 2, out float x, out float y);
                        SummonerGate(o, Blue, t, i * 0.04f, 0.56f, 25, x * 1.5f, (y - 6) * 1.5f, 0.2f);
                        SummonerCircle(o, Blue, t, 0.1f + i * 0.04f, 0.66f, 72, 130 + i * 180, 300, 16, 46);
                    }
                    SummonerFireRing(o, Blue, t, 0.42f, 0.42f, 58, 0, 0, 0.35f);
                    Flare(o, Blue, t, 0.42f, 0.22f, 80, 0, Body, seed, 0.7f, true);
                    break;

                case "spirit_pact":
                    Aura(o, Veil, 144, 0, 6, 0.5f * U(t, 0, 0.1f) * (1 - U(t, 0.4f, 0.9f)), true, true);
                    SummonerFireRing(o, Veil, t, A, 0.4f, 44, 0, 2, 0.3f, -90);
                    SummonerFireRing(o, Blue, t, 0.4f, 0.46f, 60, 0, 2, 0.4f);
                    for (int i = 0; i < 2; i++) SummonerCircle(o, i == 0 ? Blue : Veil, t, 0.1f, 0.66f, 64, 90 + i * 180, 340, 54, 22, 0, 4);
                    Flare(o, FxRamp.Gold, t, 0.6f, 0.26f, 96, 0, 10, seed, 0.8f, true);
                    Spray(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.6f, 0.38f, 112, 0, 8, seed);
                    break;

                case "life_spring":
                {
                    const FxRamp Green = FxRamp.Heal;
                    float reach = Math.Max(48, R * 1.15f);
                    Aura(o, Green, 144, 0, 4, 0.5f * U(t, 0, 0.12f) * (1 - U(t, 0.5f, 0.95f)), true, true);
                    SummonerGate(o, Green, t, 0, 0.5f, 30, 0, 0, 0.18f);
                    Column(o, Green, t, 0.16f, 0.56f, 0, 0, 34, 120, 0.75f, true);
                    SummonerFireRing(o, Green, t, 0.44f, 0.46f, reach, 0, 0, 0.3f);
                    Flare(o, Green, t, 0.42f, 0.24f, 96, 0, Body, seed, 0.8f, true);
                    Spray(o, Green, SkillFxArt.Motes, t, 0.44f, 0.5f, reach * 2, 0, 4, seed);
                    break;
                }

                case "beast_call":
                {
                    const FxRamp Tan = FxRamp.Sand;
                    SummonerPlace(0, 1, out float x, out float y);
                    Aura(o, Tan, 160, x * 0.5f, y * 0.5f, 0.45f * U(t, 0, 0.1f) * (1 - U(t, 0.5f, 0.9f)), true, true);
                    SummonerGate(o, Tan, t, 0, 0.5f, 34, x, y - 6, 0.14f);
                    SummonerRun(o, Tan, t, 0.12f, 0.6f, 128, x - 26, x + 74, y + 10, 26);
                    Roller(o, FxRamp.Dust, 5, t, 0.14f, 0.6f, 14, 46, 40, seed, x, y - 6, 0.7f);
                    SummonerFireRing(o, Tan, t, 0.18f, 0.44f, 58, x, y - 6, 0.35f);
                    Quake(o, t, 0.18f, 0.1f);
                    break;
                }

                // ---- From level 11: a third of the view and the floor under all of it ----

                case "spirit_horde":
                    Night(o, FxRamp.Night, t, 0, 0.1f, 0.8f, 0.35f, 0.5f);
                    Aura(o, Blue, 224, 0, 4, 0.55f * U(t, 0.05f, 0.2f) * (1 - U(t, 0.7f, 1.1f)), true, true);
                    SummonerGate(o, Veil, t, 0, 0.72f, 64, 0, 0, 0.26f);
                    Quake(o, t, 0.06f, 0.12f);
                    Quake(o, t, 0.42f, 0.22f);
                    for (int i = 0; i < 6; i++)
                        SummonerCircle(o, i % 3 == 2 ? Veil : Blue, t, 0.12f + i * 0.035f, 0.92f, 80 + 16 * (i % 3), i * 60, 230, 14, 78 + 10 * (i % 2));
                    Surge(o, Blue, t, 0.42f, 0.5f, 140, 0, 0);
                    SummonerFireRing(o, Blue, t, 0.42f, 0.6f, 112, 0, 0, 0.35f);
                    Roller(o, FxRamp.Shade, 6, t, 0.42f, 0.7f, 40, 104, 70, seed, 0, 0, 0.6f);
                    Drift(o, Blue, SkillFxArt.Motes, t, 0.4f, 1.15f, 224, 40);
                    break;

                case "spirit_blast":
                {
                    const float B = 0.1f;
                    float reach = Math.Max(48, R);
                    Night(o, FxRamp.Night, t, 0, 0.08f, 0.66f, 0.45f, 0.5f);
                    Tide(o, Blue, t, B, 0.3f, 0.35f, 2);
                    Quake(o, t, B, 0.24f, 0.1f);
                    Aura(o, Blue, 256, 0, 0, 0.8f * (1 - U(t, 0.2f, 0.9f)) * U(t, 0.04f, B), true);
                    for (int i = 0; i < 6; i++)
                        SummonerFling(o, i % 3 == 2 ? Veil : Blue, t, B + 0.02f * (i & 1), 0.62f, 80, i * 60 + 10, 18, reach * 1.9f, 0, 0, 1, true, 28);
                    Surge(o, Blue, t, B, 0.45f, reach * 2.4f);
                    SummonerFireRing(o, Blue, t, B + 0.06f, 0.66f, reach * 2, 0, 0, 0.3f);
                    Roller(o, FxRamp.Shade, 5, t, B + 0.05f, 0.8f, 30, reach * 1.8f, 72, seed, 0, 0, 0.6f);
                    Drift(o, Blue, SkillFxArt.Motes, t, 0.5f, 1.15f, 224, 40);
                    break;
                }

                case "phantom_call":
                {
                    const float Seam = 0.11f, Eyes = 0.56f, Gone = 0.94f;
                    SummonerPlace(0, 1, out float x, out float y);
                    Night(o, FxRamp.Night, t, 0, 0.12f, Gone, 0.35f, 0.56f);
                    Aura(o, Veil, 224, x, y, 0.6f * U(t, Seam, 0.3f) * (1 - U(t, Gone, 1.25f)), true, true);
                    SummonerGate(o, Veil, t, 0.02f, Gone, 60, x * 0.6f, y - 6, 0.34f, 0, true, 1, 0.36f);
                    Quake(o, t, Seam, 0.12f);
                    for (int i = 0; i < 3; i++) SummonerCircle(o, i == 1 ? Blue : Veil, t, 0.24f + i * 0.06f, Gone, 80, 60 + i * 120, 330, 30, 88);
                    Blaze(o, Veil, t, Eyes, 0.2f);
                    Quake(o, t, Eyes, 0.24f);
                    SummonerFireRing(o, Veil, t, Eyes, 0.6f, 112, x * 0.6f, y - 6, 0.35f, -90);
                    Surge(o, Veil, t, Eyes, 0.48f, 140, x * 0.6f, y - 6);
                    Roller(o, FxRamp.Shade, 6, t, Eyes, 0.7f, 44, 108, 72, seed, x * 0.6f, y - 6, 0.6f);
                    // The horned one comes up through it whole; its eyes open, and it roars with a paw up.
                    SummonerStands(o, Veil, SkillFxArt.PaintBeastKing, 176, t, 0.2f, Gone, x * 0.6f, -62 + (In(t, Eyes, Eyes + 0.05f) ? 3 : 0),
                        SkillFxArt.BeastPose(SummonerPaw(t, 0.72f), 0, SummonerRoar(t, Eyes, 0.84f), t > 0.44f && t < Eyes), t < Eyes, 0xECE8F4u);
                    Drift(o, Veil, SkillFxArt.Motes, t, Eyes, 1.3f, 224, 40);
                    break;
                }

                // ---- From level 23: the whole floor, in three beats, and something far bigger than a man ----

                // The two places are one another's: a teal beast and a violet one chase round and through, and land.
                case "swap":
                {
                    const float Land = 0.3f;
                    Night(o, FxRamp.Night, t, 0, 0.08f, 0.8f, 0.25f, 0.62f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        FxRamp own = side < 0 ? Blue : Veil, other = side < 0 ? Veil : Blue;
                        Aura(o, other, 192, side * 58, 0, 0.6f * U(t, 0.04f, 0.2f) * (1 - U(t, 0.7f, 1)), true, true);
                        SummonerGate(o, own, t, 0, 0.62f, 52, side * 62, 0, 0.18f);
                        SummonerCircle(o, own, t, 0.05f, 0.72f, 144, side < 0 ? 180 : 0, 400, 60, 74);
                        SummonerFireRing(o, other, t, Land + (side > 0 ? 0.12f : 0), 0.6f, 112, side * 50, 0, 0.3f, side * 90);
                        Surge(o, own, t, Land + (side > 0 ? 0.12f : 0), 0.5f, 150, side * 50, 0);
                    }
                    Blaze(o, Blue, t, Land, 0.26f);
                    Quake(o, t, 0.02f, 0.12f);
                    Quake(o, t, Land, 0.25f);
                    Quake(o, t, Land + 0.12f, 0.2f);
                    Flare(o, FxRamp.Holy, t, Land, 0.3f, 160, 0, Body, seed, 0.9f, true);
                    Roller(o, FxRamp.Shade, 6, t, Land + 0.1f, 0.6f, 40, 120, 76, seed, 0, 0, 0.55f);
                    Drift(o, Veil, SkillFxArt.Motes, t, 0.45f, 1.05f, 256, 44);
                    break;
                }

                // A guardian as big as a house rises at the caster's back, closes its paws, and roars once.
                case "guardian":
                {
                    const float Rise = 0.3f, Clasp = 0.62f, Rests = 1.05f;
                    const FxRamp Au = FxRamp.Gold;
                    Night(o, FxRamp.Night, t, 0, 0.12f, Rests + 0.05f, 0.35f, 0.62f);
                    Aura(o, Au, 256, 0, 20, 0.5f * U(t, 0.05f, Rise) * (1 - U(t, Rests, 1.4f)), true);
                    SummonerGate(o, Au, t, 0, Rests, 78, 0, 0, 0.28f, 0, true, 1, Rise);
                    Quake(o, t, 0.03f, 0.14f);
                    Surge(o, Au, t, Rise, 0.45f, 120);
                    Quake(o, t, Rise, 0.18f);
                    Roller(o, FxRamp.Dust, 5, t, Rise, 0.6f, 60, 110, 70, seed, 0, -10, 0.7f);
                    Blaze(o, Au, t, Clasp, 0.3f, 2);
                    Quake(o, t, Clasp, 0.25f, 0.12f);
                    Surge(o, FxRamp.Holy, t, Clasp, 0.5f, 170);
                    SummonerFireRing(o, Au, t, Clasp, 0.7f, 124, 0, 0, 0.35f);
                    int arms = SummonerPaw(t, Clasp);
                    SummonerStands(o, Au, SkillFxArt.PaintBeastGuard, 160, t, 0.14f, Rests, 0, -64 + (In(t, Clasp, Clasp + 0.05f) ? -3 : 0), SkillFxArt.BeastPose(arms, arms, SummonerRoar(t, Clasp, 0.95f), t > 0.95f), false, 0xECE8E0u);
                    Drift(o, Au, SkillFxArt.Motes, t, Clasp, 1.45f, 256, 50);
                    break;
                }

                // The wolf in all of them: its head over the fire, one claw, the other, and the howl.
                case "wild":
                {
                    const float Roar = 0.32f, Hush = 0.86f;
                    const FxRamp Hot = FxRamp.Fire;
                    Night(o, FxRamp.Blackfire, t, 0, 0.1f, Hush + 0.2f, 0.35f, 0.6f);
                    Aura(o, Hot, 288, 0, 10, 0.55f * U(t, 0.05f, Roar) * (1 - U(t, Hush, 1.35f)), true);
                    SummonerGate(o, Hot, t, 0, Hush, 72, 0, 0, 0.22f, 0, true, 1, 0.24f);
                    Blaze(o, Hot, t, Roar, 0.28f, 2);
                    Quake(o, t, Roar, 0.25f, 0.12f);
                    Surge(o, Hot, t, Roar, 0.5f, 165);
                    SummonerFireRing(o, Hot, t, Roar, 0.66f, 120, 0, 0, 0.35f);
                    int pose = SkillFxArt.BeastPose(SummonerPaw(t, 0.58f), SummonerPaw(t, 0.72f), SummonerRoar(t, Roar, 0.9f), t > 0.92f);
                    SummonerStands(o, Hot, SkillFxArt.PaintBeastWolf, 160, t, 0.08f, Hush + 0.1f, 0, -74 + (In(t, Roar, Roar + 0.05f) ? 3 : 0), pose, false, 0xECE4E0u);
                    SummonerRend(o, Hot, t, 0.58f, 0.34f, 176, -54, 10, -52, true);
                    SummonerRend(o, Hot, t, 0.72f, 0.36f, 176, 54, 10, -128, true);
                    Quake(o, t, 0.58f, 0.16f);
                    Quake(o, t, 0.72f, 0.2f);
                    Drift(o, Hot, SkillFxArt.Motes, t, 0.5f, 1.45f, 256, 60);
                    break;
                }

                // Go: a pack of spirits as tall as houses runs past the caster, line after line, the way of the finger.
                case "command":
                {
                    const FxRamp Au = FxRamp.Gold;
                    Night(o, FxRamp.Night, t, 0, 0.08f, 0.95f, 0.35f, 0.62f);
                    Aura(o, Au, 256, dx * 40, dy * 40, 0.55f * U(t, 0.02f, 0.12f) * (1 - U(t, 0.8f, 1.25f)), true, true);
                    SummonerGate(o, Au, t, 0, 0.7f, 58, -dx * 34, -dy * 34, 0.12f);
                    // Three lines: one, two, three abreast.
                    for (int line = 0; line < 3; line++)
                        for (int k = 0; k <= line; k++)
                        {
                            float at = A + line * 0.16f, off = (k - line / 2f) * 58, size = 128 + 16 * line;
                            if (!In(t, at, at + 0.62f)) continue;
                            float u = (t - at) / 0.62f, far = -60 + 230 * (0.35f * u + 0.65f * Out(u));
                            SummonerSpirit(o, k == 1 && line == 2 ? FxRamp.Holy : Au, t + k * 0.05f, size, dx * far - dy * off, dy * far + dx * off, dir, u < 0.55f ? 0 : 1 + (int)((u - 0.55f) * 6.6f), U(u, 0, 0.12f) * (1 - 0.6f * U(u, 0.6f, 1)));
                        }
                    for (int i = 0; i < 3; i++) Quake(o, t, A + i * 0.16f, 0.15f + 0.05f * i);
                    Blaze(o, Au, t, A, 0.24f, 2);
                    Surge(o, Au, t, A, 0.5f, 150);
                    SummonerFireRing(o, Au, t, 0.66f, 0.6f, 116, dx * 20, dy * 20, 0.35f);
                    Surge(o, FxRamp.Holy, t, 0.66f, 0.45f, 165, dx * 20, dy * 20);
                    Drift(o, Au, SkillFxArt.Motes, t, 0.6f, 1.35f, 256, 44);
                    break;
                }

                case "phantom_king": SummonerKingGrand(c, t, o); break;
                case "spirit_legion": SummonerLegionGrand(c, t, o); break;
            }
        }

        // The king, six acts: a seam in the dark; the door dragged open in three heaves, wider each time; he comes up
        // through it, taller than the view, and opens his eyes; one paw, the other; then he is gone, and it
        // is still; and the door is slammed, and his roar goes over everything.
        static void SummonerKingGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Crowned = 1.42f, Swipe = 1.93f, Again = 2.24f, Sinks = 2.5f, Slam = 3.05f, Life = 4.2f;
            const FxRamp Veil = FxRamp.Violet, Blue = FxRamp.Spirit;
            int seed = c.Seed;
            float dir = c.Dir * Deg;
            Night(o, FxRamp.Night, t, 0, 0.22f, 3.75f, 0.45f, 0.74f);
            Tide(o, Veil, t, Crowned, 0.5f, 0.4f, 2);
            Tide(o, Veil, t, Slam, 0.6f, 0.6f, 2);

            // The light under the door grows as it opens.
            float open = 0.3f * U(t, 0.05f, 0.3f) + 0.35f * U(t, 0.3f, 1.1f) + 0.2f * U(t, Crowned, Crowned + 0.1f);
            Aura(o, Veil, 384, 0, 0, open * (1 - U(t, Sinks, 2.85f)), true, true);
            if (In(t, 0.04f, Slam))
            {
                // Three heaves. It sinks back a little between them.
                int step = t < 0.3f ? 0 : t < 0.62f ? 1 : t < 0.96f ? 2 : 3;
                float at = step == 0 ? 0.04f : step == 1 ? 0.3f : step == 2 ? 0.62f : 0.96f, kick = 1 - U(t, at, at + 0.1f);
                int leaf = t < Sinks + 0.2f ? step : t < 2.78f ? 2 : t < 2.86f ? 1 : 0;
                float R = 88 + 18 * step;
                Put(o, FxShape.OfSummoner, Veil, SkillFxArt.Wide(2 * R * (step == 0 ? 0.6f + 0.4f * (1 - kick) : 1 + 0.04f * kick)), SkillFxArt.CallFrame(SkillFxArt.CallDoor, leaf, 0), 0, 0, U(t, 0.04f, 0.12f), 0, true);
                // Darker once he stands before it.
                if (In(t, 0.96f, Sinks + 0.2f)) SummonerDim(o, 0x9088B0u);
            }
            float[] heave = { 0.3f, 0.62f, 0.96f };
            for (int i = 0; i < 3; i++)
            {
                Quake(o, t, heave[i], 0.25f + 0.12f * i, 0.1f);
                Surge(o, i == 1 ? Blue : Veil, t, heave[i], 0.55f, 120 + 35 * i);
                Roller(o, FxRamp.Shade, 6, t, heave[i], 0.8f, 70 + 14 * i, 130 + 20 * i, 88, seed + i, 0, 0, 0.55f);
            }
            for (int i = 0; i < 5; i++) SummonerCircle(o, i % 2 == 0 ? Blue : Veil, t, 0.5f + i * 0.08f, 1.5f, 112, i * 72, 420, 24, 128);

            // His eyes open: the gold of it, and the roar.
            Blaze(o, FxRamp.Gold, t, Crowned, 0.34f, 2);
            Quake(o, t, Crowned, 0.55f, 0.16f);
            Flare(o, FxRamp.Gold, t, Crowned, 0.4f, 256, 0, 70, seed, 0.9f, true);
            Surge(o, FxRamp.Gold, t, Crowned, 0.6f, 200, 0, 30);
            SummonerFireRing(o, Blue, t, Crowned + 0.06f, 0.8f, 170, 0, 10, 0.3f);
            SummonerFireRing(o, Veil, t, Crowned + 0.2f, 0.8f, 200, 0, 10, 0.3f, -90);

            // Himself. Between two blows a paw goes up.
            int pose = SkillFxArt.BeastPose(SummonerPaw(t, Swipe), SummonerPaw(t, Again), Math.Max(SummonerRoar(t, Crowned, 1.78f), SummonerRoar(t, Swipe, Again + 0.14f)));
            // It is seen to breathe only where it does nothing else.
            if (pose == 0) pose = SkillFxArt.BeastPose(0, 0, 0, Frac(t * 0.9f) > 0.5f);
            float jolt = In(t, Crowned, Crowned + 0.06f) || In(t, Swipe, Swipe + 0.06f) || In(t, Again, Again + 0.06f) ? 4 : 0;
            if (In(t, 0.7f, Sinks + 0.42f)) Aura(o, Blue, 320, 0, 74, 0.5f * U(t, 0.8f, Crowned) * (1 - U(t, Sinks, Sinks + 0.3f)), true);
            SummonerStands(o, Veil, SkillFxArt.PaintBeastKing, 224, t, 0.96f, Sinks, 0, -90 - jolt, pose, t < Crowned, 0xF0ECF8u, 0.24f, 0.34f);

            // One paw across the whole front, and the other, wider.
            for (int i = 0; i < 2; i++)
            {
                float at = i == 0 ? Swipe : Again;
                SummonerRend(o, i == 0 ? Veil : Blue, t, at, 0.42f, 256 + 64 * i, Cos(dir) * 34, Sin(dir) * 34, dir + (i == 0 ? -62 : 62), true);
                Quake(o, t, at, 0.5f + 0.1f * i, 0.12f);
                Surge(o, i == 0 ? Veil : Blue, t, at, 0.55f, 190 + 20 * i);
                Roller(o, FxRamp.Shade, 7, t, at, 0.7f, 60, 150, 96, seed + 5 + i, 0, 0, 0.55f);
                for (int k = 0; k < 4; k++) SummonerFling(o, k % 2 == 0 ? Blue : Veil, t, at + 0.02f * k, 0.55f, 112, dir + (k - 1.5f) * 34, 30, 190);
            }
            Blaze(o, Veil, t, Again, 0.26f);
            Drift(o, Veil, SkillFxArt.Motes, t, 0.4f, 2.85f, 320, 60);

            // Still, and then the slam.
            if (t >= Slam)
            {
                float v = U(t, Slam + 0.35f, Life - 0.1f);
                Put(o, FxShape.OfSummoner, Veil, SkillFxArt.Wide(288), SkillFxArt.CallFrame(SkillFxArt.CallDoor, 0, (int)(v * 3.9f)), 0, 0, 1 - 0.6f * v, 0, true);
            }
            Blaze(o, FxRamp.Holy, t, Slam, MostFlash);
            Quake(o, t, Slam, 0.8f, 0.2f);
            Aura(o, Veil, 416, 0, 0, 0.9f * U(t, Slam - 0.01f, Slam) * (1 - U(t, Slam + 0.1f, Slam + 0.8f)), true);
            Surge(o, FxRamp.Gold, t, Slam, 0.6f, 224);
            Surge(o, Veil, t, Slam + 0.1f, 0.7f, 224);
            SummonerFireRing(o, Blue, t, Slam + 0.05f, 0.9f, 215, 0, 0, 0.25f);
            Roller(o, FxRamp.Shade, 10, t, Slam, 1, 70, 170, 104, seed + 9, 0, 0, 0.7f);
            for (int k = 0; k < 8; k++) SummonerFling(o, k % 2 == 0 ? Blue : Veil, t, Slam + 0.03f * (k & 1), 0.7f, 112, k * 45 + 12, 30, 200, 0, 0, 1, true, 24);
            // What is left of him goes up over the shut door, larger than he was, roaring.
            if (In(t, Slam, Slam + 0.75f))
            {
                float u = U(t, Slam, Slam + 0.75f);
                Put(o, FxShape.OfSummoner, Blue, SkillFxArt.Wide(288), SkillFxArt.BeastFrame(SkillFxArt.PaintBeastKing, SkillFxArt.BeastPose(SkillFxArt.PawHigh, SkillFxArt.PawHigh, 3), u < 0.4f ? 0 : 1 + (int)((u - 0.4f) * 4.9f)), 0, -46 + 20 * Out(u), 0.95f * (1 - 0.7f * U(u, 0.35f, 1)), 0, true);
                SummonerDim(o, 0xC4DCDCu);
            }
            Drift(o, Veil, SkillFxArt.Falling, t, Slam + 0.2f, Life, 320, -46);
            Drift(o, Blue, SkillFxArt.Motes, t, Slam + 0.4f, Life, 288, 50);
        }

        // The legion, six acts: lanterns in the dark; two doors, one at each end; the river pours out, a beast's head as
        // wide as a street before it, across the front and, greater, back again; drawn into one place, and still; and it
        // goes up as a single beast that fills the sky, and what it was made of rains down.
        static void SummonerLegionGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Gate = 0.3f, Final = 2.68f, Last = 3.1f, Life = 4.2f;
            const FxRamp Blue = FxRamp.Spirit, Veil = FxRamp.Violet;
            int seed = c.Seed;
            float R = c.Radius < 40 ? 102 : c.Radius, dir = c.Dir * Deg, dx = Cos(dir), dy = Sin(dir), fx = dx * R * 0.62f, fy = dy * R * 0.62f;
            Night(o, FxRamp.Night, t, 0, 0.22f, 3.7f, 0.5f, 0.74f);
            Tide(o, Blue, t, 0.52f, 0.5f, 0.35f, 2);
            Tide(o, Blue, t, 1.28f, 0.5f, 0.42f, 2);
            Tide(o, Blue, t, Final, 0.7f, 0.65f, 2);
            Aura(o, Blue, 384, dx * 30, dy * 30, (0.3f * U(t, 0.05f, 0.4f) + 0.35f * U(t, 0.5f, 0.8f)) * (1 - U(t, 2.3f, 2.55f)), true, true);
            SummonerFireRing(o, Blue, t, 0.06f, 0.6f, R * 1.35f, 0, 0, 0.7f, 60);

            // The doors, and one opened in the middle for all of them at the end.
            for (int side = -1; side <= 1; side += 2)
                SummonerGate(o, side < 0 ? Blue : Veil, t, Gate + (side > 0 ? 0.08f : 0), 2.2f, 64, Cos(dir + side * 90) * R * 0.95f, Sin(dir + side * 90) * R * 0.95f, 0.24f);
            for (int side = 0; side < 2; side++) Quake(o, t, Gate + 0.08f * side, 0.25f);
            SummonerGate(o, Blue, t, 2.1f, 3.3f, 84, fx, fy, 0.3f);

            // The river. Two passes, the second deeper and louder; the greatest head leads.
            float gather = U(t, 1.98f, 2.4f);
            gather = gather * gather * (3 - 2 * gather);
            float pass = t < 1.24f ? 0 : 1;
            if (In(t, 0.44f, 2.62f))
            {
                for (int i = 8; i >= 0; i--)
                {
                    float lag = i == 0 ? 0 : 0.03f + 0.028f * i, born = 0.44f + i * 0.025f;
                    if (t < born) continue;
                    float r = i == 0 ? R * 0.78f : R * (0.42f + 1.05f * Rnd(seed, i, 81));
                    float Way(float time, bool across)
                    {
                        float a = dir + SummonerLantern(time - lag) * 1.06f + 5 * (float)Math.Sin(time * 8 + i * 1.9f), far = r + (R * 0.62f - r) * gather + 4 * (float)Math.Sin(time * 7 + i);
                        return across ? Cos(a) * far : Sin(a) * far;
                    }
                    float x = Way(t, true), y = Way(t, false), bx = Way(t - 0.03f, true), by = Way(t - 0.03f, false), sx = x - bx, sy = y - by;
                    float speed = (float)Math.Sqrt(sx * sx + sy * sy), heading = speed > 0.4f ? (float)Math.Atan2(sy, sx) * Deg : dir + (pass == 0 ? 90 : -90);
                    float size = (i == 0 ? 192 + 32 * pass : 96 + 40 * Rnd(seed, i, 82) + 16 * pass) * (1 - 0.45f * gather);
                    SummonerSpirit(o, i == 0 || i % 3 != 1 ? Blue : Veil, t + i * 0.03f, size, x, y, heading, gather < 0.7f ? 0 : 1 + (int)((gather - 0.7f) * 9), U(t, born, born + 0.08f) * (1 - U(t, 2.35f, 2.6f)));
                    // The ones behind are darker, or the river is one glare with no head.
                    if (i > 0) SummonerDim(o, i % 3 != 1 ? 0x7C98A8u : 0x9C8CB8u);
                }
            }
            // Where it breaks: at the end of each pass, a wave and smoke, the second time the larger.
            for (int i = 0; i < 3; i++)
            {
                float at = i == 0 ? 0.52f : i == 1 ? 1.24f : 1.88f, a = dir + (i == 1 ? 80 : -80), x = Cos(a) * R * 0.8f, y = Sin(a) * R * 0.8f;
                Surge(o, i == 1 ? Veil : Blue, t, at, 0.6f, 150 + 30 * i, x, y);
                SummonerFireRing(o, i == 1 ? Veil : Blue, t, at, 0.7f, 110 + 25 * i, x, y, 0.3f, i == 1 ? -90 : 90);
                Roller(o, FxRamp.Shade, 6, t, at, 0.8f, 40, 120, 92, seed + i, x, y, 0.55f);
                Quake(o, t, at, 0.3f + 0.12f * i, 0.12f);
                Blaze(o, Blue, t, at, 0.16f + 0.06f * i);
            }
            Drift(o, Blue, SkillFxArt.Motes, t, 0.4f, 2.5f, 320, 60);

            // Up.
            Blaze(o, FxRamp.Holy, t, Final, MostFlash);
            Quake(o, t, Final, 0.8f, 0.2f);
            Aura(o, Blue, 416, fx, fy, 0.95f * U(t, Final - 0.01f, Final) * (1 - U(t, Final + 0.15f, Final + 0.9f)), true);
            Column(o, Blue, t, Final, Final + 0.62f, fx, fy - 6, 116, 250, 0.9f, true);
            Surge(o, Blue, t, Final, 0.6f, 224, fx, fy);
            Surge(o, FxRamp.Holy, t, Final + 0.08f, 0.7f, 224, fx, fy);
            SummonerFireRing(o, Veil, t, Final + 0.05f, 0.9f, 200, fx, fy, 0.25f, -90);
            SummonerFireRing(o, Blue, t, Final + 0.2f, 1, 215, 0, 0, 0.35f);
            Roller(o, FxRamp.Shade, 10, t, Final, 1, 60, 170, 104, seed + 9, fx, fy, 0.65f);
            for (int k = 0; k < 8; k++) SummonerFling(o, k % 2 == 0 ? Blue : Veil, t, Final + 0.03f * (k & 1), 0.75f, 120, k * 45 + 22, 30, 190, fx, fy, 1, true, 30);
            // All of them are one: the wolf that stands up out of the light, and howls.
            if (In(t, Final, Final + 0.95f))
            {
                float u = U(t, Final, Final + 0.95f);
                Put(o, FxShape.OfSummoner, Blue, SkillFxArt.Wide(192), SkillFxArt.BeastFrame(SkillFxArt.PaintBeastWolf, SkillFxArt.BeastPose(u < 0.12f ? 0 : SkillFxArt.PawHigh, u < 0.12f ? 0 : SkillFxArt.PawHigh, u < 0.06f ? 0 : u < 0.12f ? 2 : 3), u < 0.5f ? 0 : 1 + (int)((u - 0.5f) * 5.9f)), fx * 0.6f, fy * 0.6f - 36 + 20 * Out(u), 1 - 0.7f * U(u, 0.5f, 1), 0, true);
                SummonerDim(o, 0xCCE0E4u);
            }
            Drift(o, Blue, SkillFxArt.Falling, t, Last, Life, 320, -50);
            Drift(o, Veil, SkillFxArt.Motes, t, Last, Life, 288, 46);
        }

        // Under what bursts at its own place (SimEventType.Burst). Eight can go off at once: small, and on the floor.
        static void SummonerGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(20, c.Radius);
            switch (skill)
            {
                case "spirit_blast":
                    Aura(o, FxRamp.Spirit, R * 2.6f, 0, 0, 0.8f * (1 - U(t, 0.05f, 0.4f)), true, true);
                    SummonerFireRing(o, FxRamp.Spirit, t, 0.02f, 0.5f, R * 1.3f, 0, 0, 0.35f);
                    SummonerFling(o, FxRamp.Spirit, t, 0.02f, 0.5f, 72, 80, 0, 40, 0, 0, 0.9f);
                    break;

                case "phantom_king":
                    Aura(o, FxRamp.Violet, 224, 0, -8, 0.8f * (1 - U(t, 0.1f, 0.7f)), true, true);
                    SummonerGate(o, FxRamp.Violet, t, 0, 0.35f, 60, 0, -8, 0.12f);
                    Column(o, FxRamp.Violet, t, 0, 0.4f, 0, -6, 60, 200, 0.8f, true);
                    Surge(o, FxRamp.Violet, t, 0, 0.5f, 120, 0, -8);
                    SummonerFireRing(o, FxRamp.Spirit, t, 0.04f, 0.65f, 96, 0, -8, 0.3f);
                    Roller(o, FxRamp.Shade, 6, t, 0.02f, 0.7f, 30, 84, 60, c.Seed, 0, -8, 0.6f);
                    break;
            }
        }
    }
}
