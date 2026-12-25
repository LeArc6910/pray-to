using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The warden's effects (Docs/PlayerMotion.md 3): square paper charms, stakes at four corners and bands of script.
    // Lines join, fold and open, one corner a beat. Violet is the line, teal a ward come alive, cream the paper.
    // Nothing here is round except a light on the floor: circles are the priest's.
    static partial class SkillFx
    {
        const FxRamp WardenLine = FxRamp.Violet, WardenLive = FxRamp.Spirit, WardenPaper = FxRamp.Holy;
        // How high above the floor the top of a box about a person is.
        const float WardenTall = 24;

        static partial void WardenNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = WardenCast(skill, c, t, o); break;
                case FxProgram.Hit: life = WardenHit(skill, c, t, o); break;
                case FxProgram.Shot:
                    if (skill != "ward_bolt") break;
                    WardenShot(c, t, o);
                    life = 0;
                    break;
            }
        }

        static float WardenCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "ward_bolt": return WardenBolt(c, t, o);
                case "protect_sign": return WardenProtect(c, t, o);
                case "raise_barrier": return WardenBarrier(c, t, o);
                case "recall_wards": return WardenRecall(c, t, o);
                case "reflect_veil": return WardenVeil(c, t, o);
                case "seal_circle": return WardenSealing(c, t, o);
                case "drawing_ward": return WardenDrawing(c, t, o);
                case "resonance": return WardenResonance(c, t, o);
                case "ward_burst": return WardenBurst(c, t, o);
                case "guardian_circle": return WardenGuardian(c, t, o);
                case "sanctuary": return WardenSanctuary(c, t, o);
                case "net_of_heaven": return WardenNet(c, t, o);
            }
            return -1;
        }

        // ---- What everything is made of ----

        // A straight line from one point to another, drawn from its first end as far as grown (0 to 1).
        static void WardenThread(List<FxStamp> o, FxRamp ramp, float x0, float y0, float x1, float y1, float grown = 1, float alpha = 1, int thick = 1, bool ground = false)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy) * grown;
            if (length < 3 || alpha <= 0.02f) return;
            // A cut's ends are long points: a little over, so that two lines meet at a corner.
            Put(o, FxShape.Cut, ramp, CutLength(length + 5), thick, x0 + dx * grown / 2, y0 + dy * grown / 2, alpha, (float)Math.Atan2(dy, dx) * Deg, ground);
        }

        // The place of a square's corner k, the square's half side given and turned (0 stands on its side, 45 on a point).
        static float WardenX(int k, float half, float turn) => half * 1.414f * Cos(turn + 45 + 90 * k);

        static float WardenY(int k, float half, float turn) => half * 1.414f * Sin(turn + 45 + 90 * k);

        // A whole square at once. worn 0 to 1: whole, thinner, then breaking up.
        static void WardenFrame(List<FxStamp> o, FxRamp ramp, float half, float turn, float cx, float cy, int thick = 1, float worn = 0, float alpha = 1, bool ground = false)
        {
            if (worn >= 1) return;
            int frame = thick + (worn > 0.66f ? 8 : worn > 0.33f ? 4 : 0);
            for (int k = 0; k < 4; k++)
                WardenThread(o, ramp, cx + WardenX(k, half, turn), cy + WardenY(k, half, turn), cx + WardenX(k + 1, half, turn), cy + WardenY(k + 1, half, turn), 1, alpha, frame, ground);
        }

        // A square drawn a corner a beat from its first corner round, alight as it closes, gone from until on.
        static void WardenDrawn(List<FxStamp> o, float t, float from, float beat, float until, float half, float turn, float cx, float cy, int thick = 2, bool ground = false, FxRamp ramp = WardenLine, float fade = 0.24f)
        {
            float closes = from + 4 * beat;
            if (!In(t, from, until + fade)) return;
            bool flash = In(t, closes, closes + 0.08f), live = t >= closes + 0.08f;
            float worn = U(t, until, until + fade);
            int frame = (flash ? 3 : thick) + (worn > 0.6f ? 8 : worn > 0 ? 4 : 0);
            for (int k = 0; k < 4; k++)
            {
                float grown = Out(U(t, from + beat * k, from + beat * (k + 1)));
                WardenThread(o, flash || live && k % 2 == 0 ? WardenLive : ramp, cx + WardenX(k, half, turn), cy + WardenY(k, half, turn), cx + WardenX(k + 1, half, turn), cy + WardenY(k + 1, half, turn), grown, 1, frame, ground);
                if (In(t, from + beat * k, from + beat * k + 0.09f))
                    Put(o, FxShape.Glint, WardenPaper, 9, 2, cx + WardenX(k, half, turn), cy + WardenY(k, half, turn));
            }
        }

        // A stake driven in at a spot: down from above in a blink, standing, then gone in two slivers.
        static void WardenStake(List<FxStamp> o, float t, float from, float until, float x, float y, int tall = 14, FxRamp ramp = WardenLine)
        {
            const float falls = 0.06f;
            if (!In(t, from - falls, until + 0.22f)) return;
            float up = t < from ? (from - t) / falls * 26 : 0;
            if (t < until) Put(o, FxShape.Spear, ramp, tall, 0, x, y + tall / 2f - 2 + up, 1, -90);
            else
            {
                float u = U(t, until, until + 0.22f);
                Put(o, FxShape.Sign, ramp, 1, SkillFxArt.SignSliver, x - 5 * u, y + 5 + 7 * u, 1 - u, 90);
                Put(o, FxShape.Sign, ramp, 1, SkillFxArt.SignSliver, x + 5 * u, y + 2 + 4 * u, 1 - u, 270);
            }
        }

        // One letter of the script: strokes that cross, bend and lie level, told by its number.
        static void WardenLetter(List<FxStamp> o, FxRamp ramp, int letter, float x, float y, float alpha = 1, bool ground = false)
        {
            switch (((letter % 5) + 5) % 5)
            {
                case 0: Put(o, FxShape.Plus, ramp, 5, 0, x, y, alpha, 0, ground); break;
                case 1: Put(o, FxShape.Sign, ramp, 1, SkillFxArt.SignZ, x, y, alpha, 0, ground); break;
                case 2: Put(o, FxShape.Plus, ramp, 5, 0, x, y, alpha, 45, ground); break;
                case 3: Put(o, FxShape.Sign, ramp, 1, SkillFxArt.SignZ, x, y, alpha, 90, ground); break;
                default: Put(o, FxShape.Edge, ramp, 4, 1, x, y, alpha, 45, ground); break;
            }
        }

        // A band of script from one point to another: written letter by letter, and put out the same way.
        static void WardenScript(List<FxStamp> o, FxRamp ramp, float t, float from, float write, float until, float x0, float y0, float x1, float y1, int count, int seed, float alpha = 1, bool ground = false)
        {
            for (int i = 0; i < count; i++)
            {
                float at = (i + 0.5f) / count, on = from + write * at, off = until + 0.18f * at;
                if (!In(t, on, off)) continue;
                WardenLetter(o, t < on + 0.06f ? WardenPaper : ramp, seed + i * 3, x0 + (x1 - x0) * at, y0 + (y1 - y0) * at, alpha * (t > off - 0.08f ? 0.5f : 1), ground);
            }
        }

        // Paper thrown out and coming down, turning over; at the end each burns away to a sliver.
        static void WardenPapers(List<FxStamp> o, int count, float t, float from, float life, float near, float far, int seed, float cx = 0, float cy = Body, float rise = 10, float cone = 360, float toward = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float u = (t - from - 0.05f * Rnd(seed, i, 911)) / (life * (0.7f + 0.3f * Rnd(seed, i, 912)));
                if (u < 0 || u >= 1) continue;
                float angle = toward + cone * ((i + 0.6f * Rnd(seed, i, 913)) / count - (cone < 360 ? 0.5f : 0));
                float reach = near + (far - near) * Out(u) * (0.6f + 0.4f * Rnd(seed, i, 914));
                float x = cx + Cos(angle) * reach + 3 * Sin(u * 400 + i * 80), y = cy + Sin(angle) * reach + rise * Sin(u * 180) - 9 * u * u;
                int turn = ((int)(u * 9) + i) % 4 * 45;
                if (u < 0.72f) Put(o, FxShape.Sign, WardenPaper, 1, SkillFxArt.SignCharm, x, y, 1, turn);
                else Put(o, FxShape.Sign, i % 2 == 0 ? WardenLine : WardenLive, 1, SkillFxArt.SignSliver, x, y, 1.6f - 1.6f * (u - 0.72f) / 0.28f, turn * 2);
            }
        }

        static void WardenCharm(List<FxStamp> o, float x, float y, float alpha = 1, float angle = 0, int size = 1, FxRamp ramp = WardenPaper) =>
            Put(o, FxShape.Sign, ramp, size, SkillFxArt.SignCharm, x, y, alpha, angle);

        // Splinters of a broken pane of ward.
        static void WardenSplinters(List<FxStamp> o, int count, float t, float from, float life, float near, float far, int seed, float cx = 0, float cy = Body, FxRamp ramp = WardenLive)
        {
            float u = (t - from) / life;
            if (u < 0 || u >= 1) return;
            for (int i = 0; i < count; i++)
            {
                float angle = 360f * (i + Rnd(seed, i, 921)) / count, reach = near + (far - near) * Out(u) * (0.55f + 0.45f * Rnd(seed, i, 922));
                Put(o, FxShape.Sign, i % 3 == 0 ? WardenLine : ramp, 1, i % 2 == 0 ? SkillFxArt.SignShard : SkillFxArt.SignSliver, cx + Cos(angle) * reach, cy + Sin(angle) * reach - 6 * u * u,
                    u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f, ((int)(u * 6) + i) % 8 * 45);
            }
        }

        // ---- Tier one ----

        // A diamond drawn at the finger tips, and the charm shot through it.
        static float WardenBolt(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.05f, life = 0.62f;
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 13, hy = dy * 13 + Body;
            if (t < hit)
            {
                WardenFrame(o, WardenLine, 11 - 120 * t, 45, hx, hy);
                WardenCharm(o, hx - dx * 4, hy - dy * 4, 1, face - 90);
            }
            float open = Out(U(t, hit, 0.2f)), worn = U(t, 0.16f, 0.46f);
            if (t >= hit)
            {
                WardenFrame(o, In(t, hit, hit + 0.07f) ? WardenPaper : WardenLive, 4 + 9 * open, 45, hx, hy, t < hit + 0.07f ? 2 : 1, worn);
                WardenFrame(o, WardenLine, 3 + 8 * open, 0, hx, hy, 1, worn * 1.15f);
            }
            if (In(t, hit, hit + 0.1f)) Put(o, FxShape.Glint, WardenPaper, 11, 2, hx, hy);
            // The way it went, spelled out and going out after it.
            for (int i = 0; i < 4; i++)
            {
                float on = hit + 0.02f + 0.025f * i;
                if (In(t, on, on + 0.3f)) WardenLetter(o, i % 2 == 0 ? WardenLine : WardenLive, c.Seed + i * 2, hx + dx * (10 + 9 * i), hy + dy * (10 + 9 * i) + 6 * U(t, on, on + 0.3f), 1 - 0.6f * U(t, on + 0.15f, on + 0.3f));
            }
            Fly(o, FxShape.Streak, WardenLine, 10, 1, 4, t, hit, 0.22f, 5, 26, c.Seed, 0, 0, hx, hy, true, 70, face);
            WardenPapers(o, 2, t, hit + 0.03f, 0.5f, 4, 15, c.Seed, hx, hy, 6, 130, face + 180);
            if (In(t, hit, 0.3f)) FxLayers.Light(o, WardenLive, 26, 1 - U(t, 0.1f, 0.3f), hx, hy);
            return life;
        }

        // The charm in flight, head first, a diamond turning about it and letters falling behind.
        static void WardenShot(in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            Put(o, FxShape.Streak, WardenLine, 30, 3, -dx * 15, -dy * 15, 0.9f, face);
            for (int side = -1; side <= 1; side += 2)
                Put(o, FxShape.Streak, WardenLive, 18, 1, -dx * 12 - dy * 5 * side, -dy * 12 + dx * 5 * side, 0.8f, face);
            WardenFrame(o, WardenLive, 8, (int)(t * 16) * 22.5f, 0, 0);
            WardenCharm(o, 0, 0, 1, face - 90, 2);
            for (int i = 0; i < 3; i++)
            {
                float u = Frac(t * 2.6f + i / 3f), aside = (i - 1) * 4;
                WardenLetter(o, WardenLine, (int)(t * 2.6f + i / 3f) * 3 + i, -dx * (14 + 26 * u) - dy * aside, -dy * (14 + 26 * u) + dx * aside, 1 - u);
            }
            FxLayers.Light(o, WardenLive, 24, 0.8f);
        }

        // Four corners and four charms pull a box up about the one it guards; it closes, then sinks into them.
        static float WardenProtect(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.06f, beat = 0.055f, up = 0.3f, shut = 0.44f, sinks = 0.7f, life = 1f;
            float cx = c.AwayX, cy = c.AwayY - 1, u = Out(U(t, up, shut)), s = U(t, sinks, life), half = 14 - 9 * s * s, tall = WardenTall * u;
            if (t < 0.12f) Gather(o, WardenLine, t, 0.12f, 20, 5, c.Seed, cx, cy);
            if (t < sinks) WardenDrawn(o, t, hit, beat, sinks, half, 0, cx, cy, 2, true);
            else WardenFrame(o, WardenLive, half, 0, cx, cy + 6 * s, 1, s, 1, true);
            for (int k = 0; k < 4; k++)
            {
                float on = hit + beat * k;
                if (t < on || t >= life - 0.05f) continue;
                float x = cx + WardenX(k, half, 0), y = cy + WardenY(k, half, 0) + 8 * s;
                if (u > 0) WardenThread(o, WardenLine, x, y, x, y + tall, 1, 1, s > 0.4f ? 5 : 1);
                WardenCharm(o, x, y + tall + 3 + (t < on + 0.05f ? 5 : 0), 1 - s * s);
            }
            if (u > 0.3f) WardenFrame(o, In(t, shut, shut + 0.08f) ? WardenPaper : WardenLive, half, 0, cx, cy + tall + 8 * s, In(t, shut, shut + 0.08f) ? 2 : 1, s);
            if (In(t, shut, 0.86f))
            {
                // The sign itself, over the head, stamped as the box shuts.
                float v = U(t, shut, shut + 0.06f);
                WardenCharm(o, cx, cy + WardenTall + 17 - 5 * v, 1 - U(t, 0.76f, 0.86f), 0, 2);
                WardenFrame(o, WardenLine, 11 + 3 * U(t, shut, sinks), 45, cx, cy + WardenTall + 12, 1, U(t, shut + 0.1f, 0.86f));
            }
            if (In(t, shut, shut + 0.1f)) Put(o, FxShape.Glint, WardenPaper, 13, 2, cx, cy + WardenTall + 12);
            Float(o, FxShape.Plus, WardenLive, 3, 0, 5, t, sinks - 0.05f, life, 11, 14, c.Seed, cx, cy + 6);
            if (In(t, shut, life)) FxLayers.Light(o, WardenLive, 34, 0.9f * (1 - U(t, sinks, life)), cx, cy + Body);
            return life;
        }

        // A folding wall: four stakes across the way, a beat each, then paper and script heaved up out of the line. It is
        // sent on toward where it will stand (the effect is told the way, not how far).
        static float WardenBarrier(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.06f, beat = 0.05f, up = 0.24f, stands = 0.38f, goes = 0.56f, life = 1f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), ax = -dy, ay = dx;
            float g = U(t, goes, life), at = 20 + 30 * g * (2 - g), bx = dx * at, by = dy * at;
            float u = Out(U(t, up, stands)), tall = 22 * u;
            // The top leans away a little, so that the wall shows its face from the side as well.
            float lx = dx * 15 * u, worn = g;
            int wear = worn > 0.6f ? 8 : worn > 0.25f ? 4 : 0;
            if (t < 0.12f) Gather(o, WardenLine, t, 0.12f, 18, 5, c.Seed, dx * 16, dy * 16 + 4);
            for (int i = 0; i < 4; i++)
            {
                float on = hit + beat * i, side = -24 + 16 * i, x = bx + ax * side, y = by + ay * side;
                if (u <= 0) WardenStake(o, t, on, up, x, y);
                else if (worn < 0.8f)
                {
                    WardenThread(o, WardenLine, x, y, x + lx, y + tall, 1, 1, 2 + wear);
                    WardenCharm(o, x + lx, y + tall + 3, 1 - 0.5f * worn);
                }
                if (In(t, on, on + 0.08f)) Put(o, FxShape.Glint, WardenPaper, 9, 2, x, y);
                if (i == 3) continue;
                if (t < stands || worn > 0.6f) continue;
                // Two rows of letters in each leaf of it.
                float mx = x + ax * 8, my = y + ay * 8;
                for (int row = 0; row < 2; row++)
                    WardenLetter(o, In(t, stands, stands + 0.08f) ? WardenPaper : WardenLine, i * 2 + row * 3 + c.Seed + (int)(t * 6), mx + lx * (0.3f + 0.42f * row), my + tall * (0.3f + 0.42f * row));
            }
            float x0 = bx - ax * 24, y0 = by - ay * 24, x1 = bx + ax * 24, y1 = by + ay * 24;
            bool flash = In(t, stands - 0.03f, stands + 0.06f);
            WardenThread(o, WardenLive, x0, y0, x1, y1, U(t, hit, hit + 3 * beat), 1, (flash ? 3 : 2) + wear, true);
            if (u > 0.2f) WardenThread(o, flash ? WardenPaper : WardenLive, x0 + lx, y0 + tall, x1 + lx, y1 + tall, 1, 1, (flash ? 3 : 2) + wear);
            Puffs(o, FxRamp.Dust, 5, t, up, up + 0.32f, 6, 24, c.Seed, 7, 0.5f, bx, by);
            WardenPapers(o, 5, t, goes + 0.02f, 0.42f, 8, 26, c.Seed, bx, by + 8, 5, 120, c.Dir * Deg);
            if (In(t, stands - 0.03f, goes + 0.1f)) FxLayers.Light(o, WardenLive, 38, 1 - U(t, stands, goes + 0.1f), bx, by + 10);
            return life;
        }

        // Everything folded up: a square halved and turned over three times, its papers reeled in to the hand.
        static float WardenRecall(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.04f, fold = 0.11f, life = 0.86f;
            float R = Math.Max(24, c.Radius - 4), home = hit + 3 * fold;
            float hx = c.AwayX, hy = c.AwayY + Body + 3;
            for (int k = 0; k < 3; k++)
            {
                float from = k == 0 ? 0 : hit + fold * k - 0.04f, to = hit + fold * (k + 1);
                if (!In(t, from, to)) continue;
                float u = Out(U(t, from, to)), big = R * (k == 0 ? 0.8f : k == 1 ? 0.52f : 0.3f), small = R * (k == 0 ? 0.52f : k == 1 ? 0.3f : 0.08f);
                WardenFrame(o, k == 1 ? WardenLive : WardenLine, big + (small - big) * u, 45 * k + 45 * u, hx, hy, k == 2 ? 2 : 1 + k);
                if (k > 0) WardenFrame(o, WardenLine, big, 45 * k, hx, hy, 1, 0.3f + 0.7f * u);
            }
            for (int i = 0; i < 8; i++)
            {
                // The charms come in from all round on their threads, bending as they come.
                float late = 0.035f * (i % 4), u = U(t, late, home - 0.05f + late);
                if (u >= 1) continue;
                float angle = 45 * i + 22 + 60 * u, reach = R * (1.05f - u * u) + 2, x = hx + Cos(angle) * reach, y = hy + Sin(angle) * reach;
                WardenCharm(o, x, y, 1, i % 4 * 45);
                if (i % 2 == 0) Put(o, FxShape.Streak, WardenLive, 14, 1, x + Cos(angle) * 9, y + Sin(angle) * 9, 0.9f, angle + 180);
            }
            if (In(t, home, home + 0.12f)) Put(o, FxShape.Glint, WardenPaper, t < home + 0.06f ? 15 : 9, 2, hx, hy);
            if (t >= home)
            {
                // Given back: a little square of teal opens from the hand and comes to rest in small lights.
                float u = U(t, home, 0.74f);
                WardenFrame(o, WardenLive, 5 + 13 * Out(u), 45, hx, hy, 2, u);
                WardenFrame(o, WardenPaper, 3 + 8 * Out(u), 0, hx, hy, 1, u);
                Fly(o, FxShape.Dot, WardenPaper, 2, 1, 6, t, home, 0.3f, 4, 20, c.Seed, 0, 0, hx, hy);
            }
            Float(o, FxShape.Plus, WardenLive, 5, 0, 5, t, home + 0.04f, life, 12, 18, c.Seed, hx, hy - 4);
            if (In(t, home, 0.7f)) FxLayers.Light(o, WardenLive, 32, 1 - U(t, home, 0.7f), hx, hy);
            return life;
        }

        // ---- Tier two ----

        // A folding screen of five charms opened across the front, a gleam running over it and back.
        static float WardenVeil(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.06f, leaf = 0.035f, open = 0.26f, shuts = 0.98f, life = 1.2f;
            float R = Math.Max(26, c.Radius - 6), face = c.Dir * Deg, cx = c.AwayX, cy = c.AwayY + 3;
            float Angle(int i) => face + 60 - 30 * i;
            if (t < 0.1f) Put(o, FxShape.Glint, WardenPaper, 9, 1, cx + Cos(face + 60) * 14, cy + Body + Sin(face + 60) * 14);
            // The ground it covers: two sides and its threshold.
            float ends = U(t, 1, life);
            WardenThread(o, WardenLine, cx, cy - 4, cx + Cos(face + 60) * R, cy - 4 + Sin(face + 60) * R, Out(U(t, hit, 0.2f)), 0.8f, ends > 0.5f ? 9 : ends > 0 ? 5 : 1, true);
            WardenThread(o, WardenLine, cx, cy - 4, cx + Cos(face - 60) * R, cy - 4 + Sin(face - 60) * R, Out(U(t, open - 0.1f, open + 0.04f)), 0.8f, ends > 0.5f ? 9 : ends > 0 ? 5 : 1, true);
            for (int i = 0; i < 5; i++)
            {
                float on = hit + leaf * i, off = shuts + 0.03f * i;
                if (!In(t, on, off + 0.06f)) continue;
                float u = Out(U(t, on, on + 0.09f)), x = cx + Cos(Angle(i)) * R * (0.5f + 0.5f * u), y = cy + Sin(Angle(i)) * R * (0.5f + 0.5f * u);
                WardenCharm(o, x, y + 8, t < off ? 1 : 0.5f, 0, 2);
                if (In(t, on, on + 0.07f)) Put(o, FxShape.Glint, WardenPaper, 9, 2, x, y + 14);
                if (i == 4 || t < on + leaf + 0.04f || t >= off) continue;
                // The leaves are joined top and bottom, and a letter stands in each.
                float nx = cx + Cos(Angle(i + 1)) * R, ny = cy + Sin(Angle(i + 1)) * R;
                bool flash = In(t, open, open + 0.07f);
                WardenThread(o, flash ? WardenPaper : WardenLive, x, y + 19, nx, ny + 19, 1, 1, flash ? 3 : 2);
                WardenThread(o, WardenLive, x, y - 3, nx, ny - 3, 1, 1, flash ? 2 : 1);
                WardenLetter(o, WardenLine, i + c.Seed + (int)(t * 7), (x + nx) / 2, (y + ny) / 2 + 8);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                // The gleam of a mirror, over and back.
                float from = 0.3f + 0.34f * pass, u = U(t, from, from + 0.24f);
                if (u <= 0 || u >= 1) continue;
                float angle = pass == 0 ? face + 60 - 120 * u : face - 60 + 120 * u, x = cx + Cos(angle) * R, y = cy + Sin(angle) * R + 8;
                Put(o, FxShape.Cut, WardenPaper, 24, 2, x, y, 1, 80);
                Put(o, FxShape.Glint, WardenPaper, 11, 2, x, y + 8);
                // What struck it goes back where it came from.
                for (int k = 0; k < 3; k++) Put(o, FxShape.Streak, WardenLive, 12, 1, x + Cos(angle) * (8 + 14 * u + 7 * k), y + Sin(angle) * (8 + 14 * u + 7 * k), 1 - u, angle);
            }
            WardenSplinters(o, 7, t, shuts + 0.03f, 0.18f, R * 0.7f, R + 10, c.Seed, cx, cy + 6);
            if (In(t, open - 0.05f, shuts)) FxLayers.Light(o, WardenLive, 36, 0.8f - 0.4f * U(t, open + 0.1f, shuts), cx + Cos(face) * R * 0.7f, cy + Sin(face) * R * 0.7f + 6);
            return life;
        }

        // The seal drawn small on the floor before the warden, four stakes a beat apart, crossed out, stamped, and thrown
        // to where it was aimed. Told how far (Length) it opens to its size there; not told, it goes that way and wears off.
        static float WardenSealing(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.07f, beat = 0.07f, stamp = 0.42f, life = 1.2f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), full = Math.Max(20, c.Radius * 0.72f);
            float g = Out(U(t, stamp + 0.08f, 0.8f)), far = c.Length > 0 ? c.Length : 46, half = 17 + (full - 17) * g;
            float at = 30 + (far - 30) * g, cx = dx * at, cy = dy * at - 1, worn = U(t, 0.86f, life);
            if (t < stamp + 0.06f)
            {
                WardenDrawn(o, t, hit, beat, stamp + 0.06f, half, 0, cx, cy, 2, true, WardenLine, 0.01f);
                for (int k = 0; k < 4; k++)
                {
                    WardenStake(o, t, hit + beat * k, 2, cx + WardenX(k, half, 0), cy + WardenY(k, half, 0));
                    // The finger's stroke that calls each one.
                    if (In(t, hit + beat * k, hit + beat * k + 0.1f)) WardenThread(o, WardenPaper, dx * 9, dy * 9 + Body, cx + WardenX(k, half, 0), cy + WardenY(k, half, 0) + 6, 1, 1 - U(t, hit + beat * k + 0.04f, hit + beat * k + 0.1f));
                }
            }
            else
            {
                WardenFrame(o, WardenLive, half, 0, cx, cy, 2, worn, 1, true);
                WardenFrame(o, WardenLine, half * 0.7f, 45 + 90 * g, cx, cy, 1, worn, 1, true);
                for (int k = 0; k < 4; k++)
                    if (worn < 0.7f) WardenCharm(o, cx + WardenX(k, half, 0), cy + WardenY(k, half, 0) + 5 + 5 * Sin(180 * g), 1);
            }
            // Crossed out from corner to corner.
            float cross = U(t, stamp - 0.08f, stamp);
            if (cross > 0)
                for (int k = 0; k < 2; k++)
                    WardenThread(o, t < stamp + 0.06f ? WardenPaper : WardenLine, cx + WardenX(k, half, 0), cy + WardenY(k, half, 0), cx + WardenX(k + 2, half, 0), cy + WardenY(k + 2, half, 0), cross, 1, (t < stamp + 0.06f ? 2 : 1) + (worn > 0.6f ? 8 : worn > 0 ? 4 : 0), true);
            if (In(t, stamp - 0.05f, 1.02f)) WardenCharm(o, cx, cy + 4 + 22 * (1 - U(t, stamp - 0.05f, stamp)), 1 - U(t, 0.94f, 1.02f), 0, 2);
            if (In(t, stamp, stamp + 0.09f)) Put(o, FxShape.Glint, WardenPaper, 15, 2, cx, cy + 5);
            for (int k = 0; k < 4; k++)
                WardenScript(o, WardenLine, t, stamp + 0.05f + 0.03f * k, 0.1f, 0.86f, cx + WardenX(k, half - 5, 0), cy + WardenY(k, half - 5, 0), cx + WardenX(k + 1, half - 5, 0), cy + WardenY(k + 1, half - 5, 0), 3, c.Seed + k * 5, 1, true);
            Puffs(o, FxRamp.Dust, 6, t, stamp, stamp + 0.35f, 8, 26, c.Seed, 7, 0.5f, cx, cy);
            WardenPapers(o, 6, t, 0.84f, 0.36f, half * 0.6f, half * 1.2f, c.Seed, cx, cy + 2, 8);
            if (In(t, stamp, 1)) FxLayers.Light(o, WardenLive, 40, 1 - U(t, stamp + 0.1f, 1), cx, cy + 4);
            return life;
        }

        // Threads shot out all round, taut for a breath, then hauled in hand over hand with whatever they hold.
        static float WardenDrawing(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.05f, taut = 0.14f, haul = 0.3f, again = 0.5f, home = 0.7f, life = 1.2f;
            float R = Math.Max(36, c.Radius), cy = 3;
            float one = Out(U(t, haul, haul + 0.14f)), two = Out(U(t, again, home));
            float reach = t < haul ? R * Out(U(t, 0, taut)) : R * (1 - 0.42f * one - 0.44f * two);
            for (int i = 0; i < 8; i++)
            {
                if (t >= home + 0.04f) break;
                float angle = 45 * i + 22.5f, shake = In(t, taut, haul) ? 1.2f * Sin(t * 4200 + i * 90) : 0, x = Cos(angle) * reach - Sin(angle) * shake, y = Sin(angle) * reach + cy + Cos(angle) * shake;
                Put(o, FxShape.Tether, WardenLine, SkillFxArt.Step4(Math.Max(4, reach - 6)), 3 - ((int)(t * 18) & 3), x / 2, (y + cy) / 2, 1, angle);
                WardenCharm(o, x, y, 1, i % 2 == 0 ? 0 : 45);
                if (In(t, taut, taut + 0.08f)) Put(o, FxShape.Glint, WardenPaper, 7, 1, x, y);
                if (i % 2 == 0 && (In(t, haul, haul + 0.12f) || In(t, again, again + 0.14f)))
                    Put(o, FxShape.Streak, WardenLive, 18, 2, x + Cos(angle) * 11, y + Sin(angle) * 11, 0.9f, angle + 180);
            }
            // The square they pull shut, a size smaller each haul.
            WardenFrame(o, WardenLine, R * 0.72f, 0, 0, cy, 1, U(t, taut, haul + 0.1f) * 0.6f + (t > haul ? 0.5f * one : 0), t < hit ? 0 : 1, true);
            if (t >= haul) WardenFrame(o, WardenLive, R * (0.72f - 0.3f * one), 45 * one, 0, cy, 2, U(t, again, again + 0.12f), 1, true);
            if (t >= again) WardenFrame(o, WardenLive, R * (0.42f - 0.24f * two), 45 + 45 * two, 0, cy, 2, U(t, home + 0.12f, 1.05f), 1, true);
            Fly(o, FxShape.Dot, FxRamp.Dust, 2, 1, 8, t, haul, 0.26f, R * 0.95f, R * 0.5f, c.Seed, 5, 0, 0, cy);
            Fly(o, FxShape.Dot, FxRamp.Dust, 2, 1, 6, t, again, 0.22f, R * 0.6f, R * 0.2f, c.Seed + 3, 5, 0, 0, cy);
            if (t >= home)
            {
                float u = U(t, home, 1);
                if (t < home + 0.1f) Put(o, FxShape.Glint, WardenPaper, 15, 2, 0, cy + 5);
                for (int k = 0; k < 4; k++) WardenStake(o, t, home + 0.02f * k, 1, WardenX(k, R * 0.18f, 0), cy + WardenY(k, R * 0.18f, 0));
                WardenFrame(o, WardenLine, R * 0.18f + 14 * Out(u), 0, 0, cy, 2, u, 1, true);
            }
            Puffs(o, FxRamp.Dust, 6, t, home, home + 0.34f, 5, 24, c.Seed, 7, 0.55f, 0, 0);
            WardenPapers(o, 5, t, home + 0.02f, life - home - 0.04f, 4, 20, c.Seed, 0, cy + 6, 10);
            if (In(t, haul, 1)) FxLayers.Light(o, WardenLive, 42, t < home ? 0.6f : 1 - U(t, home, 1), 0, cy);
            return life;
        }

        // ---- Tier three ----

        // The staff struck on the floor three times: squares ring out one through another, letters riding the front, and
        // four charms hum at the corners.
        static float WardenResonance(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.07f, gap = 0.3f, life = 1.5f;
            float R = Math.Max(40, c.Radius);
            if (t < hit) Put(o, FxShape.Glint, WardenPaper, 7, 1, 4, 14 - 150 * t);
            for (int k = 0; k < 3; k++)
            {
                float from = hit + gap * k, u = U(t, from, from + 0.56f), turn = k % 2 == 0 ? 45 : 0;
                if (u <= 0) continue;
                float half = 6 + (R * (0.62f + 0.1f * k) - 6) * Out(u);
                WardenFrame(o, t < from + 0.07f ? WardenPaper : k == 1 ? WardenLine : WardenLive, half, turn, 0, 0, t < from + 0.18f ? 3 : 2, u, 1, true);
                if (u > 0.08f) WardenFrame(o, k == 1 ? WardenLive : WardenLine, half * 0.72f, turn, 0, 0, 1, u, 1, true);
                if (In(t, from, from + 0.1f)) Put(o, FxShape.Glint, WardenPaper, 13, 2, 4, 1);
                for (int i = 0; i < 4 && u < 0.8f; i++)
                {
                    // In the middle of each side, carried out with it.
                    float angle = turn + 90 * i, along = half + 6;
                    WardenLetter(o, k == 1 ? WardenLive : WardenLine, i + k + c.Seed, Cos(angle) * along, Sin(angle) * along, u < 0.6f ? 1 : 0.5f, true);
                }
                Puffs(o, FxRamp.Dust, 4, t, from, from + 0.24f, 4, 15, c.Seed + k, 6, 0.5f, 4, -2);
            }
            for (int i = 0; i < 4; i++)
            {
                // Each beat jolts them higher; they shiver as a struck string does, and settle.
                float on = hit + 0.05f * i;
                if (!In(t, on, 1.3f)) continue;
                float since = Frac(Math.Max(0, t - hit) / gap) * gap, hum = t < hit + gap * 3 ? 2.2f * (1 - since / gap) : 0, step = Math.Min(2, (int)((t - hit) / gap));
                float x = WardenX(i, 17, 0) + hum * Sin(t * 5200 + i * 90), y = WardenY(i, 13, 0) + 12 + 4 * step;
                WardenCharm(o, x, y, 1 - U(t, 1.2f, 1.3f), 0, step == 2 ? 2 : 1);
                if (t > hit + gap) Put(o, FxShape.Tether, WardenLine, SkillFxArt.Step4(12 + 4 * step), (int)(t * 12) & 3, x, y - 11 - 2 * step, 0.9f, 90);
            }
            Float(o, FxShape.Plus, WardenLive, 3, 0, 8, t, hit + 2 * gap, life, 30, 24, c.Seed, 0, 2);
            WardenPapers(o, 5, t, 1.02f, 0.46f, 10, 34, c.Seed, 0, 12, 8);
            for (int k = 0; k < 3; k++)
                if (In(t, hit + gap * k, hit + gap * k + 0.28f)) FxLayers.Light(o, WardenLive, 34 + 8 * k, 1 - U(t, hit + gap * k, hit + gap * k + 0.28f), 0, 6);
            return life;
        }

        // Crushed between the palms and let go: the square caves in on itself, breaks outward in splinters, and its two
        // echoes go off after it. Burnt paper comes down over the mark.
        static float WardenBurst(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.09f, life = 1.5f;
            float R = Math.Max(40, c.Radius), cy = Body - 2;
            if (t < hit)
            {
                float u = t / hit;
                WardenFrame(o, WardenLine, R * (0.74f - 0.62f * u * u), 45 * u, 0, cy, 2);
                WardenFrame(o, WardenLive, R * (0.52f - 0.44f * u * u), -45 * u, 0, cy, 1);
                for (int k = 0; k < 4; k++) WardenCharm(o, WardenX(k, R * (0.74f - 0.62f * u * u), 0), cy + WardenY(k, R * (0.74f - 0.62f * u * u), 0));
                return life;
            }
            for (int k = 0; k < 3; k++)
            {
                // The first about the warden, the echoes to either side and wider.
                float from = hit + 0.17f * k, u = U(t, from, from + 0.42f), half = 7 + R * (0.7f + 0.1f * k) * Out(u), turn = k == 1 ? 0 : 45;
                if (u <= 0) continue;
                WardenFrame(o, t < from + 0.06f ? WardenPaper : k == 1 ? WardenLine : WardenLive, half, turn, 0, cy, u < 0.3f ? 3 : 2, u);
                WardenFrame(o, k == 1 ? WardenLive : WardenLine, half * 0.62f, turn + 45, 0, cy, 2, u * 1.1f);
            }
            if (In(t, hit, hit + 0.1f))
            {
                Put(o, FxShape.Glint, WardenPaper, 25, 2, 0, cy);
                for (int k = 0; k < 4; k++) Put(o, FxShape.Streak, WardenPaper, 28, 3, Cos(45 + 90 * k) * (18 + 200 * (t - hit)), cy + Sin(45 + 90 * k) * (18 + 200 * (t - hit)), 1, 45 + 90 * k);
            }
            WardenSplinters(o, 10, t, hit, 0.5f, 6, R + 8, c.Seed, 0, cy);
            WardenSplinters(o, 5, t, hit + 0.17f, 0.45f, 12, R * 0.9f, c.Seed + 5, 0, cy, WardenLine);
            for (int i = 0; i < 6; i++)
            {
                // Letters blown out of the square, spinning to nothing.
                float u = U(t, hit + 0.02f, hit + 0.46f), angle = 60 * i + 20;
                if (u > 0 && u < 1) WardenLetter(o, WardenPaper, i + (int)(u * 5), Cos(angle) * (8 + R * 0.7f * Out(u)), cy + Sin(angle) * (8 + R * 0.7f * Out(u)) + 6 * Sin(u * 180), 1 - 0.6f * u);
            }
            // The mark of it stays on the floor, smouldering.
            float worn = U(t, 0.5f, 1.25f);
            WardenFrame(o, WardenLine, R * 0.42f, 0, 0, -1, t < 0.6f ? 2 : 1, worn, 0.9f, true);
            if (t > 0.3f) WardenFrame(o, FxRamp.Shade, R * 0.42f - 4, 0, 0, -1, 1, worn, 0.8f, true);
            WardenPapers(o, 11, t, hit + 0.1f, 1.24f, 12, R * 0.95f, c.Seed, 0, cy + 4, 20);
            FxLayers.Shock(o, WardenLine, t, hit, R, 0, 0, 0.3f, true);
            FxLayers.Embers(o, WardenPaper, 5, t, hit, R * 0.8f, c.Seed, 0, cy);
            if (In(t, hit, 0.55f)) FxLayers.Light(o, WardenPaper, R, 1 - U(t, hit + 0.05f, 0.55f), 0, cy, 2);
            if (In(t, hit + 0.17f, 0.9f)) FxLayers.Light(o, WardenLive, R * 0.8f, 0.8f * (1 - U(t, hit + 0.2f, 0.9f)), 0, cy);
            return life;
        }

        // Eight stakes for two squares laid one across the other, walls of script rising along them, and a second star
        // locked on top.
        static float WardenGuardian(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.08f, beat = 0.045f, rises = 0.5f, locks = 0.8f, sinks = 1.2f, life = 1.6f;
            float R = Math.Max(48, c.Radius), half = R * 0.68f, tall = 20 * Out(U(t, rises, locks)), s = U(t, sinks, life), cy = -1;
            if (t < 0.08f) Put(o, FxShape.Glint, WardenPaper, 11, 1, 0, 4);
            WardenDrawn(o, t, hit, beat * 2, sinks, half, 0, 0, cy, 2, true, WardenLine, life - sinks);
            WardenDrawn(o, t, hit + beat, beat * 2, sinks, half, 45, 0, cy, 2, true, WardenLine, life - sinks);
            for (int i = 0; i < 8; i++)
            {
                float turn = i % 2 == 0 ? 0 : 45, on = hit + beat * i, x = WardenX(i / 2, half, turn), y = cy + WardenY(i / 2, half, turn);
                if (t < on - 0.06f) continue;
                if (t < rises) WardenStake(o, t, on, rises, x, y, 18);
                else if (s < 0.75f)
                {
                    float h = tall * (1 - s);
                    if (h > 4) WardenThread(o, WardenLine, x, y, x, y + h, 1, 1, s > 0.3f ? 6 : 2);
                    WardenCharm(o, x, y + h + 4, 1 - 0.6f * s, 0, In(t, locks, sinks) ? 2 : 1);
                }
                // The script that stands between them, two letters to a side and rising line by line.
                for (int row = 0; row < 2; row++)
                {
                    float from = rises + 0.08f * row + 0.02f * i, off = sinks + 0.02f * i - 0.05f * row;
                    if (!In(t, from, off)) continue;
                    float along = i / 2 + (row == 0 ? 0.32f : 0.68f);
                    int k = (int)along;
                    float f = along - k, gx = WardenX(k, half, turn) * (1 - f) + WardenX(k + 1, half, turn) * f, gy = WardenY(k, half, turn) * (1 - f) + WardenY(k + 1, half, turn) * f;
                    WardenLetter(o, t < from + 0.07f ? WardenPaper : i % 2 == 0 ? WardenLive : WardenLine, i * 2 + row + c.Seed + (int)(t * 4), gx, cy + gy + 4 + tall * (0.2f + 0.5f * row));
                }
            }
            if (t >= locks)
                for (int k = 0; k < 2; k++) WardenFrame(o, t < locks + 0.08f ? WardenPaper : k == 0 ? WardenLive : WardenLine, half, 45 * k, 0, cy + tall * (1 - s), t < locks + 0.08f ? 3 : 1, s);
            if (In(t, locks, locks + 0.11f)) Put(o, FxShape.Glint, WardenPaper, 17, 2, 0, tall + 14);
            if (t >= sinks) Float(o, FxShape.Plus, WardenLive, 5, 0, 8, t, sinks, life, R * 0.7f, 20, c.Seed, 0, 2);
            Puffs(o, FxRamp.Dust, 6, t, hit, hit + 0.3f, 8, 28, c.Seed, 7, 0.5f, 0, 0);
            if (In(t, rises, life)) FxLayers.Light(o, WardenLive, R * 0.9f, t < locks ? 0.5f * U(t, rises, locks) : 1 - 0.95f * U(t, locks, life), 0, 6);
            return life;
        }

        // ---- What it leaves on the one it hits ----

        // A charm slapped on, a square shut about it. The ones that bind keep the square on for longer, crossed.
        static float WardenHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "ward_bolt":
                {
                    const float life = 0.62f;
                    float u = Out(U(t, 0, 0.07f)), worn = U(t, 0.12f, 0.4f);
                    for (int k = 0; k < 4 && t < 0.18f; k++) WardenCharm(o, WardenX(k, 12 - 5 * u, 0), Body + WardenY(k, 12 - 5 * u, 0), 1 - U(t, 0.12f, 0.18f));
                    WardenFrame(o, t < 0.09f ? WardenPaper : WardenLive, 12 - 5 * u, 0, 0, Body, 1, worn);
                    // What an ally beside it is given: a square as wide as the shield reaches.
                    float w = U(t, 0.08f, 0.5f);
                    if (w > 0) WardenFrame(o, WardenLine, 6 + 9 * Out(w), 45, 0, Body - 4, 1, w, 1, true);
                    if (In(t, 0.02f, 0.1f)) Put(o, FxShape.Glint, WardenPaper, 13, 2, 0, Body);
                    if (In(t, 0.05f, 0.4f)) WardenCharm(o, 0, Body + 1, 1 - U(t, 0.3f, 0.4f));
                    WardenSplinters(o, 5, t, 0.06f, 0.36f, 5, 20, c.Seed);
                    WardenPapers(o, 2, t, 0.1f, 0.48f, 5, 16, c.Seed);
                    if (t < 0.3f) FxLayers.Light(o, WardenLive, 28, 1 - U(t, 0.06f, 0.3f), 0, Body);
                    return life;
                }
                case "ward_burst":
                {
                    const float life = 0.6f;
                    WardenFrame(o, t < 0.06f ? WardenPaper : WardenLine, 5 + 14 * Out(U(t, 0, 0.3f)), 45, 0, Body, t < 0.12f ? 3 : 2, U(t, 0.08f, 0.42f));
                    if (t < 0.1f) Put(o, FxShape.Glint, WardenPaper, 15, 2, 0, Body);
                    WardenSplinters(o, 9, t, 0.01f, 0.4f, 4, 26, c.Seed);
                    WardenPapers(o, 4, t, 0.06f, 0.52f, 5, 22, c.Seed, 0, Body, 12);
                    if (t < 0.3f) FxLayers.Light(o, WardenPaper, 28, 1 - U(t, 0.05f, 0.3f), 0, Body);
                    return life;
                }
                case "seal_circle":
                {
                    // Held: the square drops over them and is crossed.
                    const float life = 0.6f;
                    float half = 18 - 8 * Out(U(t, 0, 0.09f)), worn = U(t, life - 0.24f, life);
                    WardenFrame(o, t < 0.12f ? WardenPaper : WardenLive, half, 0, 0, 3, 2, worn);
                    for (int k = 0; k < 2; k++)
                        WardenThread(o, WardenLine, WardenX(k, half, 0), 3 + WardenY(k, half, 0), WardenX(k + 2, half, 0), 3 + WardenY(k + 2, half, 0), 1, 1, 1 + (worn > 0.3f ? 4 : 0));
                    for (int k = 0; k < 4 && t < life - 0.1f; k++) WardenCharm(o, WardenX(k, half, 0), 4 + WardenY(k, half, 0));
                    WardenSplinters(o, 4, t, life - 0.24f, 0.24f, 6, 16, c.Seed, 0, 4);
                    return life;
                }
                case "net_of_heaven":
                case "drawing_ward":
                {
                    // It falls in the middle, where the warden stands: only the floor is marked.
                    const float life = 0.5f;
                    float u = Out(U(t, 0, 0.12f)), worn = U(t, 0.2f, 0.46f);
                    WardenFrame(o, t < 0.06f ? WardenPaper : WardenLive, 6 + 9 * u, 0, 0, -1, 2, worn, 1, true);
                    WardenFrame(o, WardenLine, 4 + 6 * u, 45, 0, -1, 1, worn, 1, true);
                    return life;
                }
                case "protect_sign":
                {
                    // The one it is given to: a single sign settles on them. What is built about them is the cast's to show.
                    const float life = 0.5f;
                    float u = Out(U(t, 0, 0.12f)), worn = U(t, 0.2f, 0.46f);
                    WardenFrame(o, WardenLive, 15 - 6 * u, 45, 0, Body, 1, worn);
                    if (t < 0.4f) WardenCharm(o, 0, Body + 14 - 13 * u, 1 - U(t, 0.3f, 0.4f));
                    return life;
                }
                default:
                {
                    const float life = 0.5f;
                    WardenFrame(o, t < 0.07f ? WardenPaper : WardenLive, 13 - 6 * Out(U(t, 0, 0.07f)), 45, 0, Body, 2, U(t, 0.08f, 0.34f));
                    if (t < 0.32f) WardenCharm(o, 0, Body, 1 - U(t, 0.24f, 0.32f), 0, t < 0.08f ? 2 : 1);
                    WardenSplinters(o, 5, t, 0.04f, 0.4f, 5, 18, c.Seed);
                    WardenPapers(o, 2, t, 0.08f, 0.42f, 5, 16, c.Seed);
                    return life;
                }
            }
        }

        // ---- The ultimates ----

        // Sanctuary: night falls; four great stakes at the corners, a beat each; three squares of charms climb turning
        // one against another and lock; ridges meet over them in a roof. Held, all gold and still. Then it rings once,
        // and the roof comes down as paper snow.
        static float WardenSanctuary(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.1f, beat = 0.17f, climb = 0.8f, locks = 1.5f, roof = 1.78f, rings = 2.75f, life = 4.3f;
            float R = Math.Max(80, c.Radius), half = R * 0.7f;
            int seed = c.Seed;
            Darken(o, FxRamp.Shade, t, 0, 0.1f, rings - 0.05f, 0.6f, R + 40, 0.6f);
            Darken(o, FxRamp.Shade, t, 0, 0.3f, roof, 0.3f, R * 0.7f, 0.4f, 0, 14);
            // First act: four corners.
            WardenDrawn(o, t, hit, beat, rings, half, 0, 0, 0, 3, true, WardenLine, 0.5f);
            if (t > hit + 4 * beat) WardenFrame(o, WardenPaper, half - 6, 0, 0, 0, 1, U(t, rings, rings + 0.4f), 0.8f, true);
            for (int k = 0; k < 4; k++)
            {
                float on = hit + beat * k, x = WardenX(k, half, 0), y = WardenY(k, half, 0);
                WardenStake(o, t, on, rings, x, y, 40, WardenPaper);
                if (In(t, on, on + 0.1f)) Put(o, FxShape.Glint, WardenPaper, 19, 2, x, y + 2);
                float u = U(t, on, on + 0.4f);
                if (u > 0) WardenFrame(o, WardenLive, 4 + 18 * Out(u), 45, x, y, 2, u, 1, true);
                Puffs(o, FxRamp.Dust, 3, t, on, on + 0.35f, 4, 16, seed + k, 7, 0.5f, x, y);
                WardenScript(o, WardenLive, t, on + 0.1f, 0.2f, rings, WardenX(k, half - 12, 0), WardenY(k, half - 12, 0), WardenX(k + 1, half - 12, 0), WardenY(k + 1, half - 12, 0), 5, seed + k * 3, 1, true);
            }
            // Second act: three squares climb, each turning against the last, slower and slower until they lock.
            for (int layer = 0; layer < 3 && t < rings + 0.02f; layer++)
            {
                float from = climb + 0.12f * layer, u = U(t, from, locks);
                if (u <= 0) continue;
                float side = half * (1 - 0.2f * layer), high = (18 + 17 * layer) * Out(u), turn = (layer % 2 == 0 ? 180 : -180) * (1 - Out(u));
                bool flash = In(t, locks, locks + 0.09f);
                WardenFrame(o, flash ? WardenPaper : layer == 1 ? WardenLine : WardenLive, side, turn, 0, high, flash ? 3 : 2);
                for (int k = 0; k < 4; k++)
                {
                    float x = WardenX(k, side, turn), y = high + WardenY(k, side, turn);
                    WardenCharm(o, x, y + 4, 1, 0, 2);
                    if (u < 0.75f && layer < 2) Put(o, FxShape.Streak, WardenPaper, 16, 1, x - Cos(turn + 135 + 90 * k) * (layer % 2 == 0 ? -9 : 9), y - Sin(turn + 135 + 90 * k) * (layer % 2 == 0 ? -9 : 9), 0.8f, turn + 135 + 90 * k + (layer % 2 == 0 ? 180 : 0));
                }
            }
            // Third act: the ridges run up and meet. Then stillness under a finished roof.
            float top = 52 + half * 0.6f;
            if (t < rings)
                for (int k = 0; k < 4; k++)
                {
                    float x = WardenX(k, half * 0.6f, 0), y = 52 + WardenY(k, half * 0.6f, 0), g = Out(U(t, locks + 0.04f, roof));
                    WardenThread(o, WardenPaper, x, y, 0, top, g, 1, In(t, roof, roof + 0.09f) ? 3 : 2);
                    WardenThread(o, WardenLive, WardenX(k, half, 0), WardenY(k, half, 0) + 18, x, y, g, 0.9f, 1);
                }
            if (In(t, roof, rings))
            {
                float calm = U(t, roof, rings);
                Put(o, FxShape.Glint, WardenPaper, t < roof + 0.1f ? 33 : 15 + 2 * ((int)(t * 5) & 1), 2, 0, top);
                WardenCharm(o, 0, top + 14, 1, 0, 2);
                for (int i = 0; i < 12; i++)
                {
                    // Small charms strung along the ridges, one after another, swaying a pixel.
                    if (t < roof + 0.03f * i) continue;
                    int k = i % 4;
                    float along = 0.25f + 0.22f * (i / 4), x = WardenX(k, half * 0.6f, 0), y = 52 + WardenY(k, half * 0.6f, 0);
                    WardenCharm(o, x * (1 - along) + ((int)(t * 4) + i) % 2, y + (top - y) * along - 5);
                }
                WardenFrame(o, WardenPaper, 10 + 26 * Out(U(t, roof, roof + 0.4f)), 45, 0, top, 2, U(t, roof, roof + 0.5f));
                for (int i = 0; i < 10; i++)
                {
                    // Motes going straight up, very slowly.
                    float v = Frac(calm * 1.1f + Rnd(seed, i, 931)), x = (Rnd(seed, i, 932) - 0.5f) * half * 1.8f, y = (Rnd(seed, i, 933) - 0.5f) * half * 1.4f;
                    Put(o, FxShape.Dot, i % 3 == 0 ? WardenLive : WardenPaper, 2, 1, x, y + 30 * v, Sin(180 * v));
                }
            }
            // Last act: one stroke of a bell. Squares go out past the corners, the roof is paper, and it snows.
            for (int k = 0; k < 4; k++)
            {
                float from = rings + 0.12f * k, u = U(t, from, from + 0.7f);
                if (u > 0) WardenFrame(o, t < from + 0.07f ? WardenPaper : k % 2 == 0 ? WardenPaper : WardenLive, half * 0.3f + (R * 0.95f - half * 0.3f) * Out(u), 45 * (k % 2), 0, 6 + 10 * (1 - u), u < 0.25f ? 3 : 2, u, 1, k > 0);
            }
            if (In(t, rings, rings + 0.12f))
            {
                Put(o, FxShape.Glint, WardenPaper, 41, 2, 0, top - 14);
                for (int k = 0; k < 8; k++) Put(o, FxShape.Streak, WardenPaper, 34, 2, Cos(45 * k) * (24 + 300 * (t - rings)), top - 14 + Sin(45 * k) * (24 + 300 * (t - rings)), 1, 45 * k);
            }
            FxLayers.Shock(o, WardenPaper, t, rings, R, 0, 0, 0.5f, true);
            WardenSplinters(o, 16, t, rings, 0.6f, 14, R * 0.8f, seed, 0, 44, WardenPaper);
            for (int i = 0; i < 44; i++)
            {
                float late = 0.35f * Rnd(seed, i, 941), u = (t - rings - 0.03f - late) / (1.15f - 0.15f * Rnd(seed, i, 942));
                if (u < 0 || u >= 1) continue;
                float spread = Out(Math.Min(1, u * 1.6f)), x = (Rnd(seed, i, 943) - 0.5f) * 2.1f * R * (0.35f + 0.65f * spread), ground = (Rnd(seed, i, 944) - 0.5f) * 1.5f * R;
                float y = ground + (62 - ground * 0.6f) * (1 - u) * (1 - u * 0.2f);
                int turn = ((int)(u * 11) + i) % 4 * 45;
                if (u < 0.8f) WardenCharm(o, x + 5 * Sin(u * 500 + i * 40), y, 1, turn, i % 7 == 0 ? 2 : 1);
                else Put(o, FxShape.Sign, i % 3 == 0 ? WardenLine : WardenLive, 1, SkillFxArt.SignSliver, x, y, 1 - (u - 0.8f) / 0.2f * 0.6f, turn * 2);
            }
            Float(o, FxShape.Plus, WardenLive, 5, 0, 10, t, rings + 0.3f, life, R * 0.75f, 26, seed, 0, 2);
            if (t > hit && t < rings) FxLayers.Light(o, WardenLive, R * 0.8f, 0.25f + 0.35f * U(t, hit, locks), 0, 10);
            if (In(t, locks, rings)) FxLayers.Light(o, WardenPaper, R, 0.75f * U(t, locks, roof), 0, 30, 2);
            if (In(t, rings, life)) FxLayers.Light(o, WardenPaper, R * 1.2f, 1 - U(t, rings + 0.08f, life - 0.4f), 0, 14, 2);
            return life;
        }

        // The net of heaven: four lines come in from the corners of the world and are one crossing; the net woven on them
        // snaps down to a fist's width with all it holds. Silence, tightened three times. Then it is cut.
        static float WardenNet(in FxContext c, float t, List<FxStamp> o)
        {
            const float hit = 0.09f, woven = 0.42f, cut = 3f, life = 4.4f;
            const int Strands = 4;
            float R = Math.Max(90, c.Radius), cy = 4;
            int seed = c.Seed;
            Darken(o, FxRamp.Night, t, 0, 0.08f, cut - 0.06f, 0.5f, R + 24, 0.62f);
            Darken(o, FxRamp.Night, t, 0.5f, 0.6f, cut - 0.1f, 0.14f, R * 0.7f, 0.45f, 0, cy);
            // Held, it is drawn a notch tighter each second with a click.
            float grip = 0, click = 9;
            for (int k = 0; k < 3; k++)
            {
                float at = 0.95f + 0.7f * k;
                grip += Out(U(t, at, at + 0.1f));
                if (t >= at) click = t - at;
            }
            float shrink = Out(U(t, hit + 0.06f, woven)), half = R * (1 - 0.44f * shrink) * (1 - 0.1f * grip);
            for (int k = 0; k < 4; k++)
            {
                // From the corners of the picture to the middle.
                float angle = 45 + 90 * k, from = R * 1.7f, u = U(t, 0, hit);
                if (t < hit)
                {
                    WardenThread(o, WardenPaper, Cos(angle) * from, cy + Sin(angle) * from, 0, cy, 0.25f + 0.75f * u, 1, 2);
                    Put(o, FxShape.Streak, WardenPaper, 40, 3, Cos(angle) * from * (1 - 0.86f * u), cy + Sin(angle) * from * (1 - 0.86f * u), 1, angle + 180);
                }
            }
            if (In(t, hit, hit + 0.12f))
            {
                for (int k = 0; k < 2; k++)
                {
                    float x = Cos(45 + 90 * k) * R * 1.6f, y = Sin(45 + 90 * k) * R * 1.6f;
                    WardenThread(o, t < hit + 0.06f ? WardenPaper : WardenLine, -x, cy - y, x, cy + y, 1, 1, 3);
                }
                Put(o, FxShape.Glint, WardenPaper, 37, 2, 0, cy);
            }
            if (In(t, hit, cut))
            {
                // The strands: a lattice laid slantwise, cut off by the square it hangs in.
                bool flash = t < hit + 0.08f || click < 0.07f;
                float sag = In(t, woven, 0.95f) ? 1.5f * Sin((t - woven) * 900) * (1 - U(t, woven, 0.95f)) : 0;
                for (int i = 0; i < Strands; i++)
                {
                    float grown = Out(U(t, hit + 0.02f * i, hit + 0.12f + 0.02f * i)), off = half * (-0.6f + 0.4f * i) * 1.0f;
                    WardenThread(o, flash ? WardenPaper : i % 2 == 0 ? WardenLine : WardenLive, off, cy - half + sag, off, cy + half + sag, grown, 1, 1);
                    WardenThread(o, flash ? WardenPaper : i % 2 == 0 ? WardenLive : WardenLine, half, cy + off - sag, -half, cy + off - sag, grown, 1, 1);
                    for (int j = 0; j < Strands; j++)
                        if (t > hit + 0.12f && (i + j) % 2 == 0) WardenLetter(o, click < 0.12f ? WardenPaper : WardenLive, i * 4 + j + seed + (int)(t * 3), off, cy + half * (-0.6f + 0.4f * j));
                }
                WardenFrame(o, flash ? WardenPaper : WardenLine, half, 0, 0, cy, flash ? 3 : 2);
                for (int k = 0; k < 4; k++)
                {
                    // The four lines still run out to the dark, taut.
                    float x = WardenX(k, half, 0), y = cy + WardenY(k, half, 0), ex = WardenX(k, R * 1.15f, 0), ey = cy + WardenY(k, R * 1.15f, 0), angle = 45 + 90 * k;
                    float long1 = Math.Min(128, (float)Math.Sqrt((ex - x) * (ex - x) + (ey - y) * (ey - y)));
                    if (long1 > 8) Put(o, FxShape.Tether, WardenPaper, SkillFxArt.Step4(long1), 3 - ((int)(t * 14) & 3), (x + ex) / 2, (y + ey) / 2, 0.9f, angle);
                    WardenCharm(o, x, y + 3 + (click < 0.06f ? 3 : 0), 1, 0, 2);
                    if (click < 0.12f) Put(o, FxShape.Glint, WardenPaper, 13, 2, x, y);
                    if (t < woven) Put(o, FxShape.Streak, WardenLive, 26, 2, x + Cos(angle) * 16, y + Sin(angle) * 16, 0.9f, angle + 180);
                    // The script writes itself down the outside as the seconds go.
                    WardenScript(o, WardenLine, t, 0.6f + 0.25f * k, 0.6f, cut - 0.1f, WardenX(k, half + 7, 0), cy + WardenY(k, half + 7, 0), WardenX(k + 1, half + 7, 0), cy + WardenY(k + 1, half + 7, 0), 7, seed + k * 4);
                }
                if (click < 0.35f) WardenFrame(o, WardenLive, half * (1.3f - 0.3f * Out(click / 0.35f)), 0, 0, cy, 1, click / 0.35f, 1, true);
                // The last breath before it goes: a white hair from corner to corner.
                if (t > cut - 0.22f)
                    for (int k = 0; k < 2; k++) WardenThread(o, WardenPaper, WardenX(k, half, 0), cy + WardenY(k, half, 0), WardenX(k + 2, half, 0), cy + WardenY(k + 2, half, 0), Out(U(t, cut - 0.22f, cut - 0.12f)));
            }
            Fly(o, FxShape.Dot, FxRamp.Dust, 3, 1, 14, t, hit + 0.05f, 0.34f, R, R * 0.5f, seed, 6, 0, 0, 0);
            if (t >= cut)
            {
                float v = t - cut;
                // Two slashes of light through the knot; every strand flies off the way it was pulled.
                Tear(o, WardenLine, t, cut, 0.62f, R * 1.9f, 10, 0, cy, 45, seed);
                Tear(o, WardenLive, t, cut + 0.05f, 0.62f, R * 1.9f, 9, 0, cy, 135, seed + 1);
                if (v < 0.1f) Put(o, FxShape.Glint, WardenPaper, 45, 2, 0, cy);
                for (int k = 0; k < 4; k++)
                {
                    float from = 0.09f * k, u = U(v, from, from + 0.6f);
                    if (u > 0) WardenFrame(o, v < from + 0.06f ? WardenPaper : k % 2 == 0 ? WardenLive : WardenLine, R * 0.2f + R * 0.85f * Out(u), k % 2 * 45, 0, cy, u < 0.25f ? 3 : 2, u, 1, k > 0);
                }
                for (int i = 0; i < 12; i++)
                {
                    float u = U(v, 0, 0.55f), angle = 30 * i + 8, reach = R * (0.25f + 0.85f * Out(u));
                    if (u < 1) Put(o, FxShape.Cut, i % 2 == 0 ? WardenLine : WardenLive, 24, u > 0.6f ? 9 : u > 0.3f ? 5 : 1, Cos(angle) * reach, cy + Sin(angle) * reach, 1, angle + 90 + 200 * u);
                }
                WardenSplinters(o, 22, t, cut, 0.7f, 10, R, seed, 0, cy);
                WardenPapers(o, 26, t, cut + 0.06f, 1.3f, 14, R * 1.05f, seed, 0, cy + 6, 26);
                WardenFrame(o, WardenLine, R * 0.4f, 0, 0, 0, 2, U(t, cut + 0.75f, life - 0.05f), 0.9f, true);
                WardenFrame(o, FxRamp.Shade, R * 0.4f - 5, 0, 0, 0, 1, U(t, cut + 0.75f, life - 0.05f), 0.8f, true);
                Float(o, FxShape.Dot, WardenLive, 2, 1, 12, t, cut + 0.5f, life, R * 0.8f, 26, seed, 0, 4);
                FxLayers.Shock(o, WardenLive, t, cut, R * 1.1f, 0, 0, 0.45f, true);
                FxLayers.Embers(o, WardenPaper, 12, t, cut, R * 0.9f, seed, 0, cy);
                FxLayers.Light(o, WardenPaper, R * 1.2f, 1 - U(t, cut + 0.06f, cut + 0.5f), 0, cy, 2);
                FxLayers.Light(o, WardenLive, R, 0.9f * (1 - U(t, cut + 0.2f, life)), 0, cy);
            }
            else if (t > hit) FxLayers.Light(o, WardenLive, half * 1.2f, click < 0.2f ? 0.9f : 0.5f, 0, cy);
            return life;
        }
    }
}
