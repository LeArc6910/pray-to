using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The bard's reworked effects (Docs/PlayerMotion.md 4): everything is a staff, five strings that ripple as they
    // spread, with notes riding on them. A song is told from the next by what the staff does: marches, bends into a
    // dome, snaps, rocks to sleep, winds round the body, lies down still. Gold, violet and dawn, with one colour of
    // its own for each song. Never a single ripple (the monk's). The times are the motions' (HeroArt.Skills.Bard.cs).
    static partial class SkillFx
    {
        static partial void BardNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = BardCast(skill, c, t, o); break;
                case FxProgram.Hit: life = BardHit(skill, c, t, o); break;
                case FxProgram.Shot: life = BardShot(skill, c, t, o); break;
                case FxProgram.Loop: life = BardLoop(skill, c, t, o); break;
            }
        }

        // The height the lute is held at, above the origin.
        const float BardLap = 5;

        // The way five strings run: along a line that may bend, or round a centre. Points are asked for by string
        // (0..4) and by how far along (0..1).
        struct BardPath
        {
            public bool Round, Pinned, Jagged;
            public float X, Y, Angle, Length, Bend, Radius, Sweep, Squash, Near, Far, Swell, Waves, Phase;

            public void At(int k, float s, int step, out float x, out float y)
            {
                float hold = Pinned ? (float)Math.Sin(Math.PI * s) : Round ? 1 : Math.Min(1, s * 2.5f);
                float wave = Jagged ? ((step & 1) == 0 ? 1 : -1) : (float)Math.Sin(2 * Math.PI * Waves * s - Phase + k * 0.45f);
                float off = (k - 2) * (Near + (Far - Near) * s) + Swell * hold * wave;
                if (Round)
                {
                    float at = Angle + Sweep * s, far = Radius + off;
                    x = X + Cos(at) * far;
                    y = Y + Sin(at) * far * Squash;
                    return;
                }
                float b = Bend / Deg, along = Length * s, side = 0;
                if (Math.Abs(b) > 0.02f)
                {
                    along = Length * (float)Math.Sin(b * s) / b;
                    side = Length * (1 - (float)Math.Cos(b * s)) / b;
                }
                float turn = Angle + Bend * s;
                x = X + Cos(Angle) * along - Sin(Angle) * side - Sin(turn) * off;
                y = Y + Sin(Angle) * along + Cos(Angle) * side + Cos(turn) * off;
            }
        }

        static BardPath BardLine(float x, float y, float angle, float length, float near, float far, float swell, float waves, float phase, float bend = 0, bool pinned = false) =>
            new BardPath { X = x, Y = y, Angle = angle, Length = length, Near = near, Far = far, Swell = swell, Waves = waves, Phase = phase, Bend = bend, Pinned = pinned, Squash = 1 };

        static BardPath BardRound(float x, float y, float radius, float angle, float sweep, float gap, float swell, float waves, float phase, float squash = 1) =>
            new BardPath { Round = true, X = x, Y = y, Radius = radius, Angle = angle, Sweep = sweep, Near = gap, Far = gap, Swell = swell, Waves = waves, Phase = phase, Squash = squash };

        // Five strings along a path: they run out from its start with a light running along each, and break up piece by
        // piece, never all at once.
        static void BardStaff(List<FxStamp> o, FxRamp a, FxRamp b, float t, float from, float life, in BardPath path, int pieces, float grow, int seed, int thick = 1, float alpha = 1, bool ground = false, int strings = 5)
        {
            if (!In(t, from, from + life)) return;
            float head = Out(U(t, from, from + grow)) * pieces, u = (t - from) / life;
            for (int n = 0; n < strings; n++)
            {
                int k = strings == 5 ? n : strings == 1 ? 2 : n * 2 + (strings == 3 ? 0 : 1);
                for (int j = 0; j < pieces; j++)
                {
                    float grown = Math.Min(1, head - j + 0.35f);
                    float end = 0.66f + 0.34f * Rnd(seed, k * 37 + j, 61);
                    if (grown <= 0 || u >= end) continue;
                    path.At(k, j / (float)pieces, j, out float x0, out float y0);
                    path.At(k, (j + grown) / pieces, j + 1, out float x1, out float y1);
                    float dx = x1 - x0, dy = y1 - y0, left = end - u;
                    // The light of the pluck, once along the string and a second time weaker.
                    float lit = Math.Abs(j + 0.5f - Frac((t - from) * 1.9f - n * 0.05f) * (pieces + 2));
                    int worn = left > 0.12f ? lit < 1 || t < from + 0.07f ? 0 : 4 : 8;
                    Put(o, FxShape.Cut, (k & 1) == 0 ? a : b, CutLength((float)Math.Sqrt(dx * dx + dy * dy) * 1.08f + 1), (left > 0.12f ? thick : 1) + worn,
                        (x0 + x1) / 2, (y0 + y1) / 2, alpha, (float)Math.Atan2(dy, dx) * Deg, ground);
                }
            }
        }

        // Five thin rings, one behind the other.
        static void BardRings(List<FxStamp> o, FxRamp a, FxRamp b, float t, float from, float radius, float life, float cx, float cy, float lag = 0.03f, float gap = 4, bool ground = false, int count = 5, float alpha = 1)
        {
            for (int k = 0; k < count; k++)
            {
                float start = from + k * lag;
                if (!In(t, start, start + life)) continue;
                float u = (t - start) / life, far = (Math.Min(radius, 80) - k * gap) * (0.18f + 0.82f * Out(u));
                if (far < 3) continue;
                Put(o, FxShape.Edge, (k & 1) == 0 ? a : b, SkillFxArt.Even(2 * far), k == 0 && u < 0.35f ? 2 : 1, cx, cy, alpha * (u < 0.45f ? 1 : 1 - (u - 0.45f) / 0.55f), 0, ground);
            }
        }

        // The staff closed into circles about a point: five round strings, each a step behind the last in swelling and
        // drawing in, so that a wave runs through them. Apart sets their middles off from each other, a chord out of tune.
        static void BardCircles(List<FxStamp> o, FxRamp a, FxRamp b, float t, float from, float life, float radius, float gap, float swell, float speed, float cx, float cy, float apart = 0, float lean = 0, bool ground = false, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            for (int k = 0; k < 5; k++)
            {
                float u = (t - from - k * 0.025f) / life, end = 0.78f + 0.055f * ((k * 3) % 5);
                if (u < 0 || u >= end) continue;
                float far = Math.Min(80, radius + (k - 4) * gap + swell * (float)Math.Sin(t * speed - k * 1.1f)), left = end - u;
                if (far < 4) continue;
                float x = cx + Cos(k * 144 + 40) * apart + lean * (4 - k), y = cy + Sin(k * 144 + 40) * apart;
                FxRamp own = (k & 1) == 0 ? a : b;
                // Worn, it comes apart into arcs that turn.
                if (left > 0.2f) Put(o, FxShape.Edge, own, SkillFxArt.Even(2 * far), Frac((t - from) * 2.2f - k * 0.13f) < 0.22f ? 2 : 1, x, y, alpha, 0, ground);
                else Put(o, FxShape.Broken, own, SkillFxArt.Even(2 * far), SkillFxArt.BrokenFrame(1, 5 + k % 3, (int)(t * 9 + k * 3) & 7), x, y, alpha * Math.Min(1, left / 0.14f), 0, ground);
            }
        }

        static void BardNote(List<FxStamp> o, FxRamp ramp, int i, int size, float x, float y, float alpha = 1, float angle = 0) =>
            Put(o, FxShape.Sign, ramp, size, i % 3 == 1 ? SkillFxArt.SignNotes : SkillFxArt.SignNote, x, y, alpha, angle);

        // Notes sitting on a path's strings and carried along it.
        static void BardRiders(List<FxStamp> o, FxRamp a, FxRamp b, float t, float from, float to, in BardPath path, int count, float speed, int seed, int size = 1, float lift = 3)
        {
            if (!In(t, from, to)) return;
            for (int i = 0; i < count; i++)
            {
                float s = Frac((i + 0.5f * Rnd(seed, i, 62)) / count + (t - from) * speed);
                float end = to - (to - from) * 0.25f * Rnd(seed, i, 63);
                if (t >= end) continue;
                path.At((int)(Rnd(seed, i, 64) * 4.99f), s, 0, out float x, out float y);
                float shown = Math.Min(U(t, from, from + 0.08f), 1 - U(t, end - 0.14f, end));
                if (!path.Round || Math.Abs(path.Sweep) < 350) shown *= Math.Min(1, Math.Min(s, 1 - s) * 7);
                if (shown > 0.05f) BardNote(o, (i & 1) == 0 ? a : b, i, size, x, y + lift * size, shown);
            }
        }

        // Notes thrown out, that bob as they slow and go out one by one.
        static void BardNotes(List<FxStamp> o, FxRamp a, FxRamp b, int count, float t, float from, float life, float near, float far, int seed, float cx, float cy, float rise = 8, float cone = 360, float toward = 0, int big = 0)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float own = life * (0.7f + 0.3f * Rnd(seed, i, 65)), u = (t - from) / own;
                if (u >= 1) continue;
                float angle = toward + ((i + 0.2f + 0.6f * Rnd(seed, i, 66)) / count - 0.5f) * cone, away = near + (far * (0.65f + 0.35f * Rnd(seed, i, 67)) - near) * Out(u);
                BardNote(o, (i & 1) == 0 ? a : b, i, i < big ? 2 : 1, cx + Cos(angle) * away, cy + Sin(angle) * away + rise * u + 2 * (float)Math.Sin(u * 11 + i), u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f);
            }
        }

        // A bell hung from a point and tipped: rows of dark metal, wider to the lip, a light down one side.
        static readonly int[] BellRows = { 12, 20, 24, 24, 24, 24, 28, 28, 32, 40 };
        static readonly float[] BellSide = { 5, 0, 11, 4, 13, 18, 20, 30 };

        static void BardBell(List<FxStamp> o, float x, float y, float tilt, float swing, float alpha, bool struck)
        {
            float down = tilt - 90, ax = Cos(down), ay = Sin(down), bx = Cos(tilt), by = Sin(tilt);
            Put(o, FxShape.Edge, FxRamp.Gold, 10, 2, x - ax * 4, y - ay * 4, alpha);
            for (int i = 0; i < BellRows.Length; i++)
                Put(o, FxShape.Strip, FxRamp.Night, 5, SkillFxArt.StripFrame(BellRows[i] - 7, 0), x + ax * (1 + i * 3), y + ay * (1 + i * 3), alpha, tilt);
            // A point of the bell: so far to its side, so far down from where it hangs.
            void Line(FxRamp ramp, float s0, float d0, float s1, float d1, int frame)
            {
                float x0 = x + ax * d0 + bx * s0, y0 = y + ay * d0 + by * s0, x1 = x + ax * d1 + bx * s1, y1 = y + ay * d1 + by * s1;
                Put(o, FxShape.Cut, ramp, CutLength((float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) + 2), frame, (x0 + x1) / 2, (y0 + y1) / 2, alpha, (float)Math.Atan2(y1 - y0, x1 - x0) * Deg);
            }
            FxRamp rim = struck ? FxRamp.Holy : FxRamp.Violet;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i + 3 < BellSide.Length; i += 2)
                    Line(rim, side * BellSide[i], BellSide[i + 1], side * BellSide[i + 2], BellSide[i + 3], struck ? 2 : 6);
            Line(rim, -5, 0, 5, 0, 6);
            Line(FxRamp.Holy, -7, 7, -8, 17, 1);
            Line(FxRamp.Gold, -12, 21, 12, 21, 5);
            Line(FxRamp.Gold, -21, 30, 21, 30, 2);
            float cd = 34, cs = swing;
            Put(o, FxShape.Dot, FxRamp.Holy, 5, 0, x + ax * cd + bx * cs, y + ay * cd + by * cs, alpha);
        }

        static float BardCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Gold = FxRamp.Gold, Violet = FxRamp.Violet, Dawn = FxRamp.Dawn;
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            float lx = dx * 5, ly = BardLap + dy * 3, ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: a pluck. The strings fan out the way the note goes.
                case "sound_note":
                {
                    if (In(t, 0, 0.08f)) Put(o, FxShape.Glint, Gold, t < 0.04f ? 5 : 9, 1, lx, ly);
                    BardStaff(o, Gold, Violet, t, 0.07f, 0.42f, BardLine(lx, ly, face, 40, 1.2f, 5.5f, 2.5f, 1.1f, t * 22), 4, 0.1f, seed);
                    BardNotes(o, Gold, Dawn, 3, t, 0.1f, 0.5f, 10, 36, seed, lx, ly, 13, 130, face);
                    if (In(t, 0.07f, 0.24f)) FxLayers.Light(o, Gold, 20, 0.5f * (1 - U(t, 0.1f, 0.24f)), lx, ly, 2);
                    return 0.62f;
                }
                // 3: a march. Two stamps and a fist: the staff strides out low to both sides, then the note goes up.
                case "war_song":
                {
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Gold, 7, 1, lx, ly);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float at = side > 0 ? 0.1f : 0.35f;
                        BardStaff(o, Gold, FxRamp.Fire, t, at, 0.5f, BardLine(side * 6, 0, side > 0 ? 10 : 170, 50, 2, 6, 3, 0.9f, (t - at) * 20 * side), 4, 0.12f, seed + side);
                        Ring(o, Gold, t, at, 34, 2, 0.14f, 0.34f, 0, -3, true);
                        FxLayers.Rubble(o, FxRamp.Dust, 3, t, at, 20, seed + side, side * 5, -3);
                    }
                    if (In(t, 0.54f, 0.98f))
                    {
                        float u = U(t, 0.54f, 0.98f);
                        BardNote(o, Gold, 1, 2, 3, 18 + 16 * Out(u), u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f);
                    }
                    BardNotes(o, FxRamp.Fire, Gold, 5, t, 0.54f, 0.42f, 6, 30, seed, 0, 14, 6, 150, 90);
                    if (In(t, 0.54f, 0.64f)) Put(o, FxShape.Glint, Gold, t < 0.58f ? 15 : 9, 2, 3, 20);
                    if (In(t, 0.1f, 0.62f)) FxLayers.Light(o, Gold, 34, 0.5f * (1 - U(t < 0.35f ? t : t - 0.25f, 0.1f, 0.36f)), 0, 2, 2);
                    return 0.98f;
                }
                // 5: hugged close, then opened: the staff bends over everyone into a dome.
                case "guard_song":
                {
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, FxRamp.Holy, 7, 1, lx, ly);
                    if (In(t, 0.08f, 0.3f)) Put(o, FxShape.Edge, FxRamp.Holy, SkillFxArt.Even(30 - 12 * Out(U(t, 0.08f, 0.2f))), 2, 0, 5, 0.9f);
                    float open = Out(U(t, 0.27f, 0.46f)), far = 18 + 30 * open;
                    BardPath dome = BardRound(0, -2, far, 0, 180, 2 + 2.5f * open, 1.6f, 2, t * 6, 0.95f);
                    BardStaff(o, FxRamp.Holy, Gold, t, 0.26f, 0.7f, dome, 7, 0.12f, seed);
                    BardRiders(o, Gold, FxRamp.Holy, t, 0.36f, 0.92f, dome, 3, 0.25f, seed);
                    if (In(t, 0.3f, 0.86f)) Put(o, FxShape.Edge, FxRamp.Holy, SkillFxArt.Even(2 * far + 6), 1, 0, -3, 0.7f * (1 - U(t, 0.5f, 0.86f)), 0, true);
                    Fly(o, FxShape.Dot, FxRamp.Holy, 3, 0, 3, t, 0.66f, 0.34f, 40, 48, seed + 5, 0, -14, 0, 4, false, 170, 90);
                    if (In(t, 0.26f, 0.6f)) FxLayers.Light(o, FxRamp.Holy, 44, 0.5f * (1 - U(t, 0.32f, 0.6f)), 0, 6, 2);
                    return 1f;
                }
                // 8: a wrong chord. The strings go out kinked, shudder, and snap.
                case "discord":
                {
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, Violet, t < 0.05f ? 5 : 9, 0, lx, ly);
                    float go = Out(U(t, 0.1f, 0.24f)), shake = t < 0.42f ? ((int)(t * 40) & 1) == 0 ? 2 : -2 : 0;
                    // No two of the five share a middle.
                    BardCircles(o, Violet, FxRamp.Shade, t, 0.1f, 0.5f, 12 + (R - 14) * go, 7, 0, 0, ax + shake, ay + 2, 3 + 5 * go);
                    // And the staff itself, kinked right through the body.
                    BardPath saw = BardLine(ax - 40, ay - 1, 4, 80, 4, 4, 5, 0, 0);
                    saw.Jagged = true;
                    saw.X += shake;
                    BardStaff(o, Violet, FxRamp.Holy, t, 0.1f, 0.36f, saw, 6, 0.02f, seed, 1, 1, true, 3);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.3f + 0.12f * Rnd(seed, i, 71), u = U(t, at, at + 0.34f);
                        if (u <= 0 || u >= 1) continue;
                        float turn = i * 60 + 20 * Rnd(seed, i, 72), away = R - 14 + 14 * Out(u);
                        Put(o, FxShape.Cut, (i & 1) == 0 ? Violet : FxRamp.Shade, 12, u < 0.6f ? 2 : 5, ax + Cos(turn) * away, ay + Sin(turn) * away * 0.94f + 10 * (float)Math.Sin(u * 3), 1, turn + 90 + 260 * u * ((i & 1) == 0 ? 1 : -1));
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        float u = U(t, 0.12f, 0.62f + 0.12f * Rnd(seed, i, 73));
                        if (u <= 0 || u >= 1) continue;
                        float turn = i * 72 + 20, away = 10 + (R * 0.62f) * Out(u);
                        BardNote(o, (i & 1) == 0 ? Violet : FxRamp.Shade, i, 1, ax + Cos(turn) * away, ay + 4 + Sin(turn) * away * 0.9f - 6 * u * u, 1 - u * u, 180);
                    }
                    FxLayers.Shock(o, Violet, t, 0.1f, R * 0.7f, ax, ay, 0.3f, true);
                    if (In(t, 0.1f, 0.4f)) FxLayers.Light(o, Violet, R * 0.6f, 0.55f * (1 - U(t, 0.14f, 0.4f)), ax, ay + 4, 2);
                    return 0.8f;
                }
                // 11: rocked to sleep: slow swells going right, then left, under a thin moon.
                case "lullaby":
                {
                    float sway = t < 0.4f ? -7 + 14 * Out(U(t, 0.1f, 0.45f)) : 7 - 14 * Out(U(t, 0.5f, 0.95f));
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, FxRamp.Mist, 7, 1, ax + lx, ay + ly, 1 - U(t, 0.08f, 0.14f));
                    Darken(o, FxRamp.Night, t, 0.04f, 0.2f, 0.75f, 0.4f, R, 0.32f, ax, ay);
                    float go = 14 + (Math.Min(R - 4, 80) - 14) * Out(U(t, 0.1f, 0.85f));
                    // The circles lean the way it rocks, like water in a bowl.
                    BardCircles(o, FxRamp.Mist, Violet, t, 0.1f, 1.05f, go, 6.5f, 1.8f, 7, ax, ay + 2, 0, sway * 0.55f);
                    if (In(t, 0.2f, 1.08f))
                    {
                        float shown = Math.Min(U(t, 0.2f, 0.36f), 1 - U(t, 0.86f, 1.08f));
                        Put(o, FxShape.Moon, FxRamp.Holy, 9, 200, ax + sway, ay + 35 + 3 * shown, shown, 25 + sway * 2);
                        for (int i = 0; i < 5; i++)
                            Put(o, FxShape.Glint, FxRamp.Holy, 5, ((int)(t * 6) + i) % 3, ax + sway * 0.6f - 34 + i * 17, ay + 42 - (i & 1) * 11, shown * (0.6f + 0.4f * (float)Math.Sin(t * 8 + i * 2)));
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.28f + 0.09f * i, u = U(t, at, at + 0.5f);
                        if (u <= 0 || u >= 1) continue;
                        float turn = i * 60 + 30;
                        Put(o, FxShape.Sign, (i & 1) == 0 ? FxRamp.Mist : Violet, 1, SkillFxArt.SignZ, ax + Cos(turn) * go * 0.72f + 4 * (float)Math.Sin(u * 5), ay + 4 + Sin(turn) * go * 0.6f + 14 * u, 1 - u * u);
                    }
                    BardNotes(o, FxRamp.Mist, Violet, 6, t, 0.34f, 0.8f, 16, go, seed + 4, ax, ay + 4, 10, 360, 0, 3);
                    if (In(t, 0.1f, 0.9f)) FxLayers.Light(o, FxRamp.Mist, 40, 0.35f * (1 - U(t, 0.4f, 0.9f)), ax, ay + 6, 2);
                    return 1.18f;
                }
                // 15: the turn winds the staff round the body, and the landing lets it go along the ground.
                case "gale_song":
                {
                    if (In(t, 0, 0.09f)) Put(o, FxShape.Glint, FxRamp.Wind, 7, 1, lx, ly);
                    float spin = t < 0.31f ? 620 * U(t, 0.05f, 0.31f) : 620 + 240 * Out(U(t, 0.31f, 0.8f)), go = Out(U(t, 0.31f, 0.6f));
                    BardPath coil = BardRound(0, -1, 19 + 19 * go, face - spin, -290 + 70 * go, 2.2f + 1.4f * go, 1.6f, 1.5f, t * 14, 0.5f + 0.32f * go);
                    coil.Far = 3.4f + 2.5f * go;
                    BardStaff(o, FxRamp.Wind, Gold, t, 0.06f, 0.78f, coil, 9, 0.12f, seed);
                    BardRiders(o, Gold, FxRamp.Wind, t, 0.14f, 0.82f, coil, 4, 0.5f, seed);
                    Sweep(o, FxRamp.Wind, t, 0.09f, 0.22f, 30, 200, 0, 1, face, false, 0.55f);
                    Sweep(o, FxRamp.Wind, t, 0.31f, 0.26f, 46, 160, 0, 0, face + 160, false, 0.7f);
                    Ring(o, FxRamp.Wind, t, 0.31f, 50, 2, 0.16f, 0.36f, 0, -3, true);
                    for (int i = 0; i < 8; i++)
                    {
                        float at = 0.12f + 0.04f * i, u = U(t, at, at + 0.5f);
                        if (u <= 0 || u >= 1) continue;
                        float turn = face - 45 * i - 320 * u, away = 14 + 40 * u;
                        Put(o, FxShape.Leaf, FxRamp.Leaf, 5, ((int)(t * 12) + i) & 3, Cos(turn) * away, 5 + Sin(turn) * away * 0.7f + 8 * (float)Math.Sin(u * 3), 1 - u * u, turn);
                    }
                    if (In(t, 0.31f, 0.55f)) FxLayers.Light(o, FxRamp.Wind, 46, 0.45f * (1 - U(t, 0.34f, 0.55f)), 0, 2, 2);
                    return 0.92f;
                }
                // 19: one more! Streamers of five strings thrown up to both sides, paper raining, and stars for the bow.
                case "encore":
                {
                    if (In(t, 0, 0.12f)) Gather(o, Gold, t, 0.12f, 24, 6, seed);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        BardPath streamer = BardLine(side * 3, 9, 90 - side * 8, 88 * (0.85f + 0.15f * U(t, 0.1f, 0.5f)), 1, 5, 2.5f, 1.4f, t * 12, -side * 165);
                        streamer.Y -= 14 * U(t, 0.45f, 0.95f) * U(t, 0.45f, 0.95f);
                        BardStaff(o, side < 0 ? Violet : Gold, Dawn, t, 0.1f, 0.78f, streamer, 5, 0.18f, seed + side);
                    }
                    FxLayers.Shock(o, Gold, t, 0.1f, 40, 0, 10, 0.26f);
                    for (int i = 0; i < 10; i++)
                    {
                        float at = 0.12f + 0.05f * Rnd(seed, i, 74), u = U(t, at, at + 0.7f + 0.3f * Rnd(seed, i, 75));
                        if (u <= 0 || u >= 1) continue;
                        float turn = 90 + (i / 9f - 0.5f) * 170, go = Out(Math.Min(1, u * 1.8f));
                        float x = Cos(turn) * (22 + 30 * Rnd(seed, i, 76)) * go + 3 * (float)Math.Sin(u * 14 + i), y = 10 + Sin(turn) * (24 + 22 * Rnd(seed, i, 77)) * go - 34 * u * u;
                        Put(o, FxShape.Petal, i % 3 == 0 ? Gold : i % 3 == 1 ? Dawn : Violet, i % 4 == 0 ? 3 : 5, ((int)(t * 12) + i) & 3, x, y, u < 0.7f ? 1 : 1 - (u - 0.7f) / 0.3f, i * 40);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float at = 0.5f + 0.09f * i;
                        if (In(t, at, at + 0.16f)) Put(o, FxShape.Glint, (i & 1) == 0 ? Gold : FxRamp.Holy, t < at + 0.08f ? 9 : 5, 2, -30 + 60 * Rnd(seed, i, 78), 8 + 34 * Rnd(seed, i, 79));
                    }
                    BardRings(o, Gold, Dawn, t, 0.5f, 34, 0.42f, 0, -3, 0.05f, 5, true, 3);
                    BardNotes(o, Gold, Violet, 4, t, 0.5f, 0.6f, 6, 30, seed + 2, 0, 12, 12, 160, 90, 1);
                    if (In(t, 0.1f, 0.36f)) FxLayers.Light(o, Gold, 44, 0.6f * (1 - U(t, 0.14f, 0.36f)), 0, 14, 2);
                    if (In(t, 0.5f, 0.8f)) FxLayers.Light(o, Dawn, 34, 0.45f * (1 - U(t, 0.55f, 0.8f)), 0, 6, 2);
                    return 1.15f;
                }
                // 23: said three times over, each fainter and further, with the same notes behind themselves.
                case "echo":
                {
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Violet, t < 0.05f ? 5 : 9, 1, ax + lx, ay + ly);
                    for (int say = 0; say < 3; say++)
                    {
                        float at = 0.1f + 0.24f * say, faint = 1 - 0.28f * say;
                        BardRings(o, say == 0 ? Gold : Violet, say == 2 ? FxRamp.Mist : Dawn, t, at, Math.Min(80, R * (0.62f + 0.19f * say)), 0.56f, ax, ay + 3, 0.035f, 4, false, 5 - say, faint);
                        for (int i = 0; i < 7; i++)
                        {
                            float u = U(t, at, at + 0.62f);
                            if (u <= 0 || u >= 1) continue;
                            float turn = i * 360 / 7f + 15, away = 8 + (R - 8) * Out(u) * (0.8f + 0.2f * Rnd(seed, i, 81));
                            BardNote(o, say == 0 ? Gold : say == 1 ? Violet : FxRamp.Mist, i, say == 0 && i % 3 == 0 ? 2 : 1, ax + Cos(turn) * away, ay + 5 + Sin(turn) * away * 0.92f + 3 * (float)Math.Sin(u * 9 + i), faint * (u < 0.55f ? 1 : 1 - (u - 0.55f) / 0.45f));
                        }
                    }
                    BardStaff(o, Gold, Violet, t, 0.1f, 0.5f, BardLine(ax - 34, ay + ly, 0, 68, 3, 3, 9 * (1 - U(t, 0.1f, 0.55f)), 1.5f, t * 34, 0, true), 6, 0.05f, seed, 1, 1, true);
                    if (In(t, 0.1f, 0.9f)) FxLayers.Light(o, Violet, 50, 0.5f * (1 - Frac((t - 0.1f) / 0.24f)) * (1 - U(t, 0.2f, 0.9f)), ax, ay + 5, 2);
                    return 1.24f;
                }
                // 28: the song leaves the open hand as a long ribbon, goes round the friends, and comes home to the heart.
                case "ballad":
                {
                    float hx = dx * 9, hy = Body + dy * 6;
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, FxRamp.Blossom, t < 0.06f ? 5 : 9, 1, lx, ly);
                    BardPath ribbon = BardLine(hx, hy, face, 84, 0.8f, 5, 7, 1.3f, t * 7, 24 * (float)Math.Sin(t * 2.4f));
                    BardStaff(o, FxRamp.Blossom, Dawn, t, 0.09f, 0.95f, ribbon, 7, 0.34f, seed);
                    BardRiders(o, Gold, FxRamp.Blossom, t, 0.2f, 0.98f, ribbon, 5, 0.75f, seed);
                    for (int i = 0; i < 14; i++)
                    {
                        float at = 0.14f + 0.05f * i, u = U(t, at, at + 0.62f);
                        if (u <= 0 || u >= 1) continue;
                        float turn = face + 26 * i + 150 * u, away = 16 + 26 * (float)Math.Sin(u * Math.PI) + 6 * Rnd(seed, i, 82);
                        Put(o, FxShape.Petal, i % 3 == 0 ? Dawn : FxRamp.Blossom, i % 3 == 0 ? 3 : 5, ((int)(t * 8) + i) & 3, Cos(turn) * away, 6 + Sin(turn) * away * 0.7f + 6 * u, 1 - u * u, turn);
                    }
                    BardRings(o, FxRamp.Blossom, Gold, t, 0.12f, 44, 0.6f, 0, -3, 0.05f, 5, true, 3, 0.8f);
                    // The hand on the heart.
                    Gather(o, FxRamp.Blossom, t > 0.62f ? t - 0.62f : -1, 0.23f, 34, 7, seed + 4);
                    Flower(o, FxRamp.Blossom, t, 0.85f, 0.5f, 44, 0, -1, 0, true);
                    BardRings(o, FxRamp.Blossom, Dawn, t, 0.86f, 40, 0.5f, 0, Body, 0.04f, 5, false, 5, 0.9f);
                    BardNotes(o, Gold, FxRamp.Blossom, 6, t, 0.87f, 0.54f, 8, 40, seed + 6, 0, Body, 12, 360, 0, 2);
                    if (In(t, 0.09f, 0.6f)) FxLayers.Light(o, Dawn, 34, 0.45f * (1 - U(t, 0.2f, 0.6f)), hx, hy, 2);
                    if (In(t, 0.85f, 1.2f)) FxLayers.Light(o, FxRamp.Blossom, 46, 0.6f * (1 - U(t, 0.9f, 1.2f)), 0, Body, 2);
                    return 1.44f;
                }
                // 37: a storm of strings all round, and a palm laid on them: they lie down straight and round and still.
                case "calm_song":
                {
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, FxRamp.Cold, t < 0.06f ? 7 : 11, 1, lx, ly);
                    float calm = U(t, 0.24f, 0.76f), wild = (1 - calm) * (1 - calm), far = Math.Min(R - 6, 80);
                    BardCircles(o, FxRamp.Cold, FxRamp.Mist, t, 0.1f, 1.42f, 16 + (far - 16) * Out(U(t, 0.1f, 0.42f)), 8, 6 * wild, 20, 0, 1, 7 * wild);
                    // The staff under the palm: a storm at first, and by the hush five straight lines.
                    BardPath sea = BardLine(-60, -1, 0, 120, 5, 5, 13 * wild, 2, t * 18, 0, true);
                    BardStaff(o, FxRamp.Cold, FxRamp.Mist, t, 0.1f, 1.36f, sea, 9, 0.08f, seed, 1, 1, true);
                    for (int i = 0; i < 8; i++)
                    {
                        sea.At(i * 3 % 5, (i + 0.5f) / 8, 0, out float x, out float y);
                        float shown = Math.Min(U(t, 0.16f, 0.26f), 1 - U(t, 1.1f + 0.04f * i, 1.26f + 0.04f * i));
                        if (shown <= 0) continue;
                        // Each note falls quiet in its turn.
                        if (t < 0.34f + 0.05f * i) BardNote(o, (i & 1) == 0 ? Gold : Violet, i, 1, x, y + 4, shown);
                        else Put(o, FxShape.Sign, FxRamp.Holy, 1, SkillFxArt.SignRest, x, y + 1, shown);
                    }
                    if (In(t, 0.76f, 1.16f))
                    {
                        float u = U(t, 0.76f, 1.16f);
                        Put(o, FxShape.Edge, FxRamp.Cold, SkillFxArt.Even(70 - 40 * Out(u)), 1, 0, -2, 0.5f * u, 0, true);
                    }
                    // One drop into the quiet.
                    if (In(t, 1.0f, 1.16f)) Put(o, FxShape.Dot, FxRamp.Cold, 4, 0, 0, 34 - 34 * U(t, 1.0f, 1.16f) * U(t, 1.0f, 1.16f));
                    BardRings(o, FxRamp.Cold, FxRamp.Holy, t, 1.16f, 62, 0.36f, 0, -2, 0.03f, 9, true, 3);
                    if (In(t, 1.16f, 1.34f)) Put(o, FxShape.Glint, FxRamp.Cold, t < 1.24f ? 15 : 9, 2, 0, 1);
                    if (In(t, 0.1f, 0.6f)) FxLayers.Light(o, FxRamp.Cold, 60, 0.45f * (1 - U(t, 0.2f, 0.6f)), 0, 4, 2);
                    if (In(t, 1.16f, 1.5f)) FxLayers.Light(o, FxRamp.Holy, 60, 0.5f * (1 - U(t, 1.2f, 1.5f)), 0, 2, 2);
                    return 1.56f;
                }
                case "grand_chorus": return BardChorus(c, t, o);
                case "requiem": return BardRequiem(c, t, o);
            }
            return -1;
        }

        // The great chorus: the staff goes round the whole screen with the notes on it, a chord at each sweep of the
        // arm, everything drawn into the lute, and one last stroke that throws it all to the sky.
        static float BardChorus(in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Gold = FxRamp.Gold, Violet = FxRamp.Violet, Dawn = FxRamp.Dawn;
            const float last = 2.22f;
            int seed = c.Seed;
            float far = Math.Max(c.Radius + 8, 112);
            Darken(o, FxRamp.Night, t, 0, 0.16f, last, 0.9f, 128, 0.5f, 0, 6);
            if (t < 0.11f)
            {
                Gather(o, Gold, t, 0.11f, 60, 16, seed);
                Put(o, FxShape.Glint, Gold, t < 0.06f ? 7 : 13, 1, 0, Body);
                return 4.2f;
            }
            if (t < last)
            {
                // Drawn in at the end, faster and faster.
                float draw = U(t, 1.9f, last), beat = 0;
                foreach (float at in BardChords) if (t >= at) beat = 1 - U(t, at, at + 0.3f);
                float radius = 14 + (far - 14) * Out(U(t, 0.11f, 0.6f)) + 7 * beat;
                radius += (16 - radius) * draw * draw;
                float turn = 60 * t + 26 * Out(U(t, 0.63f, 0.9f)) + 26 * Out(U(t, 1.03f, 1.3f)) + 26 * Out(U(t, 1.43f, 1.7f)) + 200 * draw * draw;
                BardPath staff = BardRound(0, 8, radius, 90 - turn, 310, 6 - 3.5f * draw, (2.5f + 2.5f * beat) * (1 - draw), 3, t * 9, 0.84f);
                // It never breaks up before the last stroke: its life is counted well past it.
                BardStaff(o, Gold, Violet, t, 0.11f, 3.6f, staff, 19, 0.42f, seed, beat > 0.4f ? 2 : 1);
                for (int i = 0; i < 12; i++)
                {
                    if (t < 0.2f + 0.03f * i) continue;
                    staff.At(i % 5, (i + 0.5f) / 12, 0, out float x, out float y);
                    BardNote(o, i % 3 == 0 ? Dawn : (i & 1) == 0 ? Gold : FxRamp.Holy, i, draw < 0.5f ? 2 : 1, x, y + 6 + 3 * (float)Math.Sin(t * 8 + i * 1.7f), U(t, 0.2f + 0.03f * i, 0.28f + 0.03f * i));
                }
            }
            FxLayers.Shock(o, Gold, t, 0.11f, 56, 0, Body, 0.34f);
            BardNotes(o, Gold, Dawn, 8, t, 0.12f, 0.6f, 8, 70, seed, 0, Body, 10, 360, 0, 3);
            FxLayers.Rubble(o, FxRamp.Dust, 5, t, 0.28f, 26, seed, 0, -3);
            for (int n = 0; n < BardChords.Length; n++)
            {
                float at = BardChords[n];
                if (!In(t, at, at + 0.6f)) continue;
                FxRamp own = n == 0 ? Dawn : n == 1 ? Violet : Gold;
                BardRings(o, own, FxRamp.Holy, t, at, 78, 0.5f, 0, 6, 0.03f, 6);
                Fly(o, FxShape.Streak, own, 18, 2, 10, t, at, 0.34f, 14, 84, seed + n, 0, 0, 0, 7, true);
                BardNotes(o, own, Gold, 6, t, at, 0.56f, 12, 86, seed + 10 + n, 0, 8, 10, 360, n * 30, 2);
                if (In(t, at, at + 0.1f)) Put(o, FxShape.Glint, FxRamp.Holy, t < at + 0.05f ? 17 : 11, 2, 0, 12);
            }
            // Up to the sky: a column of notes climbing from the raised hand.
            for (int i = 0; i < 8; i++)
            {
                float at = 1.8f + 0.04f * i, u = U(t, at, at + 0.4f);
                if (u > 0 && u < 1) BardNote(o, (i & 1) == 0 ? Gold : Dawn, i, 1, 8 * (float)Math.Sin(u * 7 + i * 1.6f), 22 + 62 * u, 1 - u * u);
            }
            if (t < last)
            {
                float glow = 0.35f;
                foreach (float at in BardChords) if (t >= at) glow = 0.35f + 0.4f * (1 - U(t, at, at + 0.3f));
                FxLayers.Light(o, Gold, 80, glow, 0, 8, 2);
                return 4.2f;
            }

            // The last stroke.
            float s = t - last;
            for (int i = 0; i < 12; i++)
            {
                float u = U(s, 0, 0.42f + 0.1f * (i & 1));
                if (u >= 1) continue;
                float turn = i * 30 + 8, near = 16 + 90 * u * u, end = 34 + 104 * Out(Math.Min(1, u * 2.2f));
                if (end - near < 6) continue;
                Put(o, FxShape.Cut, i % 3 == 0 ? FxRamp.Holy : i % 3 == 1 ? Gold : Dawn, CutLength(end - near), (u < 0.4f ? 3 : u < 0.7f ? 2 : 5), Cos(turn) * (near + end) / 2, 8 + Sin(turn) * (near + end) / 2 * 0.9f, 1, (float)Math.Atan2(Sin(turn) * 0.9f, Cos(turn)) * Deg);
            }
            if (s < 0.1f) Put(o, FxShape.Glint, FxRamp.Holy, 17, 2, 0, 9);
            FxLayers.Shock(o, FxRamp.Holy, t, last, 78, 0, 7, 0.4f);
            BardRings(o, Gold, Dawn, t, last + 0.04f, 80, 0.62f, 0, 2, 0.05f, 8, true);
            Flower(o, Dawn, t, last + 0.02f, 0.6f, 52, 0, 0, 0, true);
            // The staff flung back out over the screen, coming apart into notes that drift down.
            BardPath wide = BardRound(0, 8, 18 + (far + 6) * Out(U(s, 0, 0.45f)), 90 + 40 * s, 360, 2 + 5 * Out(U(s, 0, 0.45f)), 5 * (1 - U(s, 0.2f, 1.2f)), 3, t * 7, 0.84f);
            BardStaff(o, Gold, Violet, t, last, 1.5f, wide, 19, 0.02f, seed + 1, s < 0.25f ? 2 : 1);
            for (int i = 0; i < 24; i++)
            {
                float at = 0.02f + 0.3f * Rnd(seed, i, 83), u = U(s, at, at + 1.25f + 0.4f * Rnd(seed, i, 84));
                if (u <= 0 || u >= 1) continue;
                float turn = i * 137.5f, reach = (26 + 88 * Rnd(seed, i, 85)) * Out(Math.Min(1, u * 2.4f));
                float x = Cos(turn) * reach + 5 * (float)Math.Sin(u * 8 + i), y = 10 + Sin(turn) * reach * 0.8f + 26 * (float)Math.Sin(Math.Min(1, u * 1.6f) * Math.PI) - 22 * u * u;
                float shown = u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f;
                if (i % 2 == 0) BardNote(o, i % 4 == 0 ? Gold : Dawn, i / 2, i % 6 == 0 ? 2 : 1, x, y, shown);
                else Put(o, FxShape.Petal, i % 3 == 0 ? Gold : i % 3 == 1 ? Violet : Dawn, 5, ((int)(t * 10) + i) & 3, x, y, shown, i * 40);
            }
            Float(o, FxShape.Glint, Gold, 5, 0, 14, t, last + 0.5f, 4.2f, 84, 26, seed + 9, 0, 4);
            FxLayers.Light(o, Gold, 100, 0.85f * (1 - U(s, 0.08f, 0.9f)), 0, 8, 1);
            return 4.2f;
        }

        static readonly float[] BardChords = { 0.63f, 1.03f, 1.43f };

        // The requiem's own ground: the dark comes down for as long as it kneels, with a black staff lying round it and
        // the dead rising out of it. The bell belongs to each toll (BardToll).
        static float BardRequiem(in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Violet = FxRamp.Violet, Shade = FxRamp.Shade;
            int seed = c.Seed;
            float R = Math.Max(c.Radius, 100);
            Darken(o, FxRamp.Night, t, 0, 0.3f, 3.7f, 0.7f, 128, 0.55f, 0, 2);
            if (t < 0.12f) Gather(o, Violet, t, 0.12f, 50, 12, seed);
            if (t < 0.1f) Put(o, FxShape.Glint, Violet, 9, 1, 0, 5);
            // The staff lies round it on the floor, and breathes.
            BardCircles(o, Violet, Shade, t, 0.12f, 4.2f, 20 + 24 * Out(U(t, 0.12f, 0.8f)), 4, 1.2f, 3, 0, -2, 0, 0, true, 0.6f);
            for (int i = 0; i < 6; i++)
            {
                float turn = 60 * i + 16 * t;
                float shown = Math.Min(U(t, 0.4f + 0.1f * i, 0.6f + 0.1f * i), 1 - U(t, 3.7f + 0.05f * i, 4f + 0.05f * i));
                if (shown > 0) BardNote(o, Violet, i, 2, Cos(turn) * 38, 2 + Sin(turn) * 36 + 2 * (float)Math.Sin(t * 3 + i), shown);
            }
            // The dead: they rise all through it, thickest at the end.
            for (int i = 0; i < 34; i++)
            {
                float at = 0.25f + 3.0f * i / 34, u = U(t, at, at + 1.0f);
                if (u <= 0 || u >= 1) continue;
                float turn = i * 137.5f, away = 22 + (R - 26) * Rnd(seed, i, 86);
                Put(o, FxShape.Wisp, i % 3 == 0 ? FxRamp.Soul : Violet, i % 6 == 0 ? 13 : i % 3 == 0 ? 9 : 7, ((int)(t * 9) + i) & 3, Cos(turn) * away + 4 * (float)Math.Sin(u * 7 + i), Sin(turn) * away * 0.8f + 46 * u, Math.Min(1, u * 6) * (1 - u * u), 90);
            }
            // It gets up, and what is left goes up with it.
            BardNotes(o, Violet, FxRamp.Holy, 14, t, 3.1f, 1.2f, 20, 90, seed + 7, 0, 4, 40, 360, 0, 4);
            BardRings(o, Violet, FxRamp.Soul, t, 3.1f, 80, 0.8f, 0, 0, 0.06f, 7, true);
            // The staff stands up out of the floor on both sides of it and carries the dead away.
            for (int side = -1; side <= 1; side += 2)
                BardStaff(o, Violet, FxRamp.Soul, t, 3.06f + 0.03f * (side + 1), 1.1f, BardLine(side * 16, -6, 90 - side * 6, 92, 1.5f, 6, 3, 1.3f, t * 9 * side, -side * 34), 6, 0.3f, seed + 11 + side);
            FxLayers.Shock(o, FxRamp.Soul, t, 3.1f, 78, 0, 2, 0.5f);
            if (In(t, 0.05f, 4.2f)) FxLayers.Light(o, Violet, 60, 0.4f * Math.Min(U(t, 0.05f, 0.3f), 1 - U(t, 3.4f, 4.2f)), 0, 6, 2);
            return 4.4f;
        }

        // One toll: a bell as tall as a man swings over the bard's head, and the sound goes out as five black strings.
        static float BardToll(in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Violet = FxRamp.Violet, Shade = FxRamp.Shade;
            int seed = c.Seed;
            float R = c.Radius, tilt = 24 * (float)Math.Cos(t * 7.2f) * (1 - 0.45f * U(t, 0, 0.9f)), hung = 74;
            float shown = Math.Min(0.45f + U(t, 0, 0.06f), 1 - U(t, 0.78f, 0.95f));
            if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Holy, t < 0.06f ? 17 : 11, 2, Sin(tilt) * 33, hung - 34);
            float go = Out(U(t, 0.02f, 0.62f));
            BardCircles(o, Violet, FxRamp.Soul, t, 0.02f, 0.72f, 16 + 64 * go, 9 * go + 1, 2.5f, 14, 0, 4);
            // Its furthest reach, one black string.
            BardStaff(o, Violet, Shade, t, 0.04f, 0.8f, BardRound(0, 0, 20 + (R - 20) * go, 90, 360, 0, 2 * (1 - go), 4, t * 12), 26, 0.01f, seed, t < 0.3f ? 3 : 2, 1, false, 1);
            BardNotes(o, Violet, FxRamp.Soul, 12, t, 0.08f, 1.0f, 14, R, seed + 1, 0, 6, 8, 360, 0, 3);
            // What the bell leaves when it goes: notes and splinters of dark.
            Fly(o, FxShape.Shard, Shade, 5, 0, 8, t, 0.8f, 0.5f, 6, 34, seed + 2, 0, -16, 0, hung - 18);
            BardNotes(o, Violet, FxRamp.Holy, 6, t, 0.8f, 0.62f, 6, 34, seed + 3, 0, hung - 18, 14);
            FxLayers.Shock(o, Shade, t, 0.04f, R * 0.7f, 0, -2, 0.5f, true);
            if (shown > 0) BardBell(o, 0, hung, tilt, -tilt * 0.35f, shown, t < 0.14f);
            if (t < 0.6f) FxLayers.Light(o, Violet, 80, 0.7f * (1 - U(t, 0.05f, 0.6f)), 0, 22, 2);
            return 1.44f;
        }

        static float BardHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Gold = FxRamp.Gold, Violet = FxRamp.Violet, Dawn = FxRamp.Dawn;
            float face = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                // The five strings twang where the note struck.
                case "sound_note":
                    BardStaff(o, Gold, Violet, t, 0, 0.4f, BardLine(-Cos(face) * 16, -Sin(face) * 16, face, 32, 3, 3, 7 * (1 - U(t, 0, 0.32f)), 1, t * 50, 0, true), 4, 0.02f, seed, 1, 1, false, 3);
                    BardRings(o, Gold, Dawn, t, 0, 18, 0.28f, 0, 0, 0.05f, 5, false, 2);
                    if (t < 0.12f) Put(o, FxShape.Glint, Gold, t < 0.05f ? 13 : 7, 2, 0, 0);
                    BardNotes(o, Gold, Dawn, 3, t, 0.03f, 0.5f, 8, 26, seed, 0, 0, 10);
                    if (t < 0.2f) FxLayers.Light(o, Gold, 20, 0.5f * (1 - U(t, 0.05f, 0.2f)), 0, 0, 2);
                    return 0.55f;
                // The far edge of the wrong chord: it splits the ground it ends on.
                case "discord":
                {
                    float R = c.Radius;
                    if (t < 0.1f) Put(o, FxShape.Glint, Violet, 11, 0, 0, 4);
                    if (In(t, 0, 0.5f)) Put(o, FxShape.Broken, FxRamp.Shade, SkillFxArt.Even(Math.Min(160, 2 * R * (0.4f + 0.6f * Out(U(t, 0, 0.16f))))), SkillFxArt.BrokenFrame(2, 6, (int)(t * 10) & 7), 0, 0, 1 - U(t, 0.2f, 0.5f), 0, true);
                    Fly(o, FxShape.Shard, Violet, 5, 0, 8, t, 0.14f, 0.36f, R * 0.7f, R + 8, seed, 6, 0, 0, 0, true);
                    return 0.56f;
                }
                // Heard again by the one it touched, small, three times.
                case "echo":
                    if (t < 0.12f) Put(o, FxShape.Glint, Violet, t < 0.05f ? 11 : 7, 2, 0, 0);
                    for (int say = 0; say < 3; say++)
                        BardRings(o, say == 0 ? Gold : Violet, FxRamp.Mist, t, 0.16f * say, 14 + 5 * say, 0.34f, 0, 0, 0.04f, 4, false, 3, 1 - 0.25f * say);
                    BardNotes(o, Violet, Gold, 4, t, 0.04f, 0.62f, 5, 26, seed, 0, 2, 12);
                    return 0.74f;
                case "requiem":
                    return BardToll(c, t, o);
                // The songs that strike nothing of their own still answer a blow with a chord.
                default:
                    BardRings(o, Gold, Violet, t, 0, 16, 0.3f, 0, 0, 0.04f, 4, false, 3);
                    BardNotes(o, Gold, Dawn, 3, t, 0.02f, 0.44f, 4, 20, seed, 0, 0, 9);
                    if (t < 0.1f) Put(o, FxShape.Glint, Gold, 9, 2, 0, 0);
                    return 0.48f;
            }
        }

        // The note in flight: it bobs, and a little staff streams behind it.
        static float BardShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), bob = 1.5f * (float)Math.Sin(t * 16);
            BardStaff(o, FxRamp.Gold, FxRamp.Violet, 0.3f, 0, 1, BardLine(-dx * 3, -dy * 3 - 2, face + 180, 26, 2.2f, 1.2f, 2.5f, 1, t * 26), 3, 0.01f, c.Seed);
            for (int i = 0; i < 2; i++)
            {
                float u = Frac(t * 2.4f + i * 0.5f);
                BardNote(o, FxRamp.Dawn, i, 1, -dx * (8 + 22 * u) - dy * (i == 0 ? 5 : -5), -dy * (8 + 22 * u) + dx * (i == 0 ? 5 : -5) + 3 * u, 1 - u);
            }
            Put(o, FxShape.Sign, FxRamp.Gold, 2, SkillFxArt.SignNote, dx * 2, dy * 2 + bob);
            Put(o, FxShape.Glint, FxRamp.Holy, 5, (int)(t * 12) % 3, dx * 6 + 2, dy * 6 + bob - 3);
            FxLayers.Light(o, FxRamp.Gold, 14, 0.5f, 0, 0, 2);
            return 0;
        }

        // While a song lasts: the beat at the feet for war, a dome's ribs for the guard, a wind at the heels for the gale,
        // a still staff for the calm. All of it low or thin, so that the body reads.
        static float BardLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            const FxRamp Gold = FxRamp.Gold, Violet = FxRamp.Violet, Dawn = FxRamp.Dawn;
            int seed = c.Seed;
            switch (skill)
            {
                case "war_song":
                {
                    float beat = Frac(t * 2);
                    int side = ((int)(t * 2) & 1) == 0 ? 1 : -1;
                    Put(o, FxShape.Edge, Gold, SkillFxArt.Even(16 + 20 * Out(beat)), beat < 0.3f ? 2 : 1, 0, -3, 0.8f * (1 - beat), 0, true);
                    BardNote(o, Gold, 1, 1, side * 13, 2 + 12 * (float)Math.Sin(Math.Min(1, beat * 1.2f) * Math.PI), 1 - beat * beat);
                    BardNote(o, Dawn, 0, 1, -side * 12, 4 + 9 * beat, 0.8f * (1 - beat));
                    return 0;
                }
                case "guard_song":
                    BardStaff(o, FxRamp.Holy, Gold, 0.3f, 0, 1, BardRound(0, 0, 19, 40 + 50 * t, 100, 2.4f, 0.8f, 1, t * 5, 0.8f), 5, 0.01f, seed, 1, 0.8f, false, 2);
                    BardStaff(o, FxRamp.Holy, Gold, 0.3f, 0, 1, BardRound(0, 0, 19, 220 + 50 * t, 100, 2.4f, 0.8f, 1, t * 5, 0.8f), 5, 0.01f, seed, 1, 0.8f, false, 2);
                    Put(o, FxShape.Edge, FxRamp.Holy, 34, 1, 0, -3, 0.45f + 0.15f * (float)Math.Sin(t * 4), 0, true);
                    return 0;
                case "gale_song":
                    BardStaff(o, FxRamp.Wind, Gold, 0.3f, 0, 1, BardRound(0, -2, 15, -320 * t, -200, 1.8f, 1.5f, 1.5f, t * 12, 0.5f), 5, 0.01f, seed, 1, 0.8f, false, 3);
                    for (int i = 0; i < 2; i++)
                    {
                        float u = Frac(t * 1.1f + i * 0.5f), turn = -420 * t - 180 * i;
                        Put(o, FxShape.Leaf, FxRamp.Leaf, 5, ((int)(t * 10) + i) & 3, Cos(turn) * 17, -2 + 16 * u + Sin(turn) * 7, 1 - u, turn);
                    }
                    return 0;
                case "calm_song":
                    for (int k = 0; k < 5; k++) Put(o, FxShape.Cut, (k & 1) == 0 ? FxRamp.Cold : FxRamp.Mist, 36 - 4 * Math.Abs(k - 2), 1, 0, -9 + k * 3, 0.55f + 0.2f * (float)Math.Sin(t * 1.6f - k * 0.5f), 0, true);
                    for (int i = 0; i < 2; i++)
                    {
                        float u = Frac(t * 0.4f + i * 0.5f);
                        Put(o, FxShape.Sign, FxRamp.Cold, 1, SkillFxArt.SignRest, (i == 0 ? -14 : 14), 20 - 20 * u, (float)Math.Sin(u * Math.PI));
                    }
                    return 0;
                case "encore":
                    for (int i = 0; i < 5; i++)
                    {
                        float u = Frac(t * 0.7f + i * 0.2f), x = -14 + 7 * i + 3 * (float)Math.Sin(t * 4 + i);
                        Put(o, FxShape.Petal, i % 3 == 0 ? Gold : i % 3 == 1 ? Dawn : Violet, i % 2 == 0 ? 5 : 3, ((int)(t * 9) + i) & 3, x, 30 - 30 * u, Math.Min(1, u * 5) * (1 - u), i * 50);
                    }
                    Put(o, FxShape.Glint, Gold, 5, (int)(t * 8) % 3, 11 * (float)Math.Cos(t * 3), 24 + 3 * (float)Math.Sin(t * 5), 0.9f);
                    return 0;
                case "ballad":
                    BardStaff(o, FxRamp.Blossom, Dawn, 0.3f, 0, 1, BardLine(-17, 4 + 2 * (float)Math.Sin(t * 2), 0, 34, 2.5f, 2.5f, 4, 1, t * 4), 4, 0.01f, seed, 1, 0.7f, false, 2);
                    for (int i = 0; i < 3; i++)
                    {
                        float u = Frac(t * 0.5f + i / 3f), turn = 120 * i + 90 * t;
                        Put(o, FxShape.Petal, FxRamp.Blossom, 5, ((int)(t * 7) + i) & 3, Cos(turn) * 14, 22 * u - 2, (float)Math.Sin(u * Math.PI), turn);
                    }
                    return 0;
                case "grand_chorus":
                {
                    BardPath ring = BardRound(0, 3, 22, -70 * t, 360, 2.2f, 1.4f, 2, t * 6, 0.62f);
                    BardStaff(o, Gold, Violet, 0.3f, 0, 1, ring, 11, 0.01f, seed, 1, 0.7f, false, 3);
                    for (int i = 0; i < 4; i++)
                    {
                        ring.At(2, i / 4f, 0, out float x, out float y);
                        BardNote(o, (i & 1) == 0 ? Gold : Dawn, i, 1, x, y + 5 + 2 * (float)Math.Sin(t * 7 + i));
                    }
                    float beat = Frac(t * 1.5f);
                    Put(o, FxShape.Edge, Gold, SkillFxArt.Even(20 + 44 * Out(beat)), 1, 0, -3, 0.6f * (1 - beat), 0, true);
                    FxLayers.Light(o, Gold, 26, 0.3f, 0, 5, 2);
                    return 0;
                }
                case "requiem":
                    Put(o, FxShape.Edge, Violet, 40, 1, 0, -3, 0.6f, 0, true);
                    Put(o, FxShape.Edge, FxRamp.Shade, 32, 1, 0, -3, 0.7f, 0, true);
                    for (int i = 0; i < 4; i++)
                    {
                        float u = Frac(t * 0.6f + i * 0.25f), turn = 90 * i + 30 * t;
                        Put(o, FxShape.Wisp, (i & 1) == 0 ? Violet : FxRamp.Soul, 7, ((int)(t * 8) + i) & 3, Cos(turn) * 17, -3 + Sin(turn) * 9 + 20 * u, Math.Min(1, u * 5) * (1 - u), 90);
                    }
                    return 0;
            }
            return -1;
        }
    }
}
