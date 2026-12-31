using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the void lord's alone on his beats (Docs/BossRemake.md 4): what he sends drawn down into a door, the same
    // thing let out of its pair over the floor in front, the two doors of a pair run together, a door gone from one place
    // to stand in another, his stars, and the altar gone into the dark and back. All of it is cut square, as his doors
    // are: no ring and no curve is his. Violet goes in, ice comes out.
    static partial class BossEffects
    {
        // A square of light: four sides, each brightest where it meets the next, so that it seems to turn. Turned by turn
        // degrees; its sides w and h long.
        static void Pane(List<FxStamp> o, FxRamp ramp, float w, float h, float x, float y, float alpha, float turn = 0, int thick = 2, bool low = false)
        {
            for (int k = 0; k < 4; k++)
            {
                float way = turn + 90 * k, along = k % 2 == 0 ? w : h, off = (k % 2 == 0 ? h : w) / 2;
                if (along < 3) continue;
                Put(o, FxShape.Streak, ramp, Even(Math.Min(120, along)), thick, x + Sin(way) * off, y - Cos(way) * off, alpha, way, low);
            }
        }

        // The corners of a square alone, coming apart from it by far.
        static void Corners(List<FxStamp> o, FxRamp ramp, float w, float h, float x, float y, float alpha, float turn, float long_, float far, bool low = false)
        {
            for (int k = 0; k < 4; k++)
            {
                float sx = k == 0 || k == 3 ? 1 : -1, sy = k < 2 ? 1 : -1, px = sx * (w / 2 + far), py = sy * (h / 2 + far);
                float ax = px - sx * long_ / 2, ay = py - sy * long_ / 2;
                Put(o, FxShape.Streak, ramp, Even(long_), 2, x + Cos(turn) * ax - Sin(turn) * py, y + Sin(turn) * ax + Cos(turn) * py, alpha, turn + (sx > 0 ? 0 : 180), low);
                Put(o, FxShape.Streak, ramp, Even(long_), 2, x + Cos(turn) * px - Sin(turn) * ay, y + Sin(turn) * px + Cos(turn) * ay, alpha, turn + (sy > 0 ? 90 : 270), low);
            }
        }

        // Along a line from the origin into the door at its end: Size its length, Width how wide, Dir its way.
        static float VoidSwallow(in BossContext c, float t, List<FxStamp> o)
        {
            const float drawn = 0.4f, life = 0.75f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 12, 48), dx = Cos(c.Dir), dy = Sin(c.Dir), ex = dx * L, ey = dy * L;
            // Everything on the way goes, slowly and then all at once, narrowing as it nears the door.
            int n = Math.Clamp((int)(L / 9), 8, 20);
            for (int i = 0; i < n; i++)
            {
                float start = Rnd(c.Seed, i, 81), own = U(t, 0.1f * Rnd(c.Seed, i, 82), drawn);
                if (own >= 1) continue;
                float along = L * (start + (1 - start) * own * own), side = (Rnd(c.Seed, i, 83) - 0.5f) * W * (1 - along / L);
                float x = dx * along - dy * side, y = dy * along + dx * side;
                Put(o, FxShape.Streak, (i & 1) == 0 ? FxRamp.Violet : FxRamp.Cold, Math.Clamp((int)(10 + 26 * own), 8, 36), 1 + (i % 3), x, y, 0.5f + 0.5f * own, c.Dir);
                if (i % 3 == 0) Mote(o, FxRamp.Violet, 9 - 4 * own, 3, t, i, x, y, 0.8f, true);
            }
            // The door shutting on it: squares closing one within the other, then one bright point.
            for (int k = 0; k < 3; k++)
            {
                float p = U(t, 0.07f * k, 0.3f + 0.07f * k);
                if (p > 0 && p < 1) Pane(o, FxRamp.Violet, 60 * (1 - p) + 8, 88 * (1 - p) + 10, ex, ey + 26, 0.4f + 0.6f * p);
            }
            if (t > 0.26f)
            {
                float p = U(t, 0.26f, life);
                Put(o, FxShape.Glint, FxRamp.Violet, Odd(38 * (1 - p)), 1, ex, ey + 26, 1 - p);
                Corners(o, FxRamp.Violet, 14, 22, ex, ey + 26, 1 - p, 0, 9, 14 * Out(p));
            }
            FxLayers.Light(o, FxRamp.Violet, 70, 0.7f * (1 - t / life), ex, ey, 2);
            return life;
        }

        // Out of the door at the origin over a wedge: Size its reach, Width its angle, Dir its middle. Big: a line, Width
        // its width in pixels. Weak: little of it left lying (a hand comes out with it).
        static float VoidSpill(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.34f, life = 0.95f;
            float R = Math.Clamp(c.Size, 24, 300), head = R * Out(U(t, 0, run));
            float wide = c.Big ? 0 : Math.Clamp(c.Width, 20, 160), thick = c.Big ? Math.Clamp(c.Width, 14, 60) : 0;
            // The front of it: slabs of the dark cut square, driven out side by side over the floor, ice along their edge.
            if (t < run + 0.12f)
            {
                float left = 1 - U(t, run, run + 0.12f);
                int slabs = c.Big ? 1 : c.Weak ? 5 : 9;
                for (int i = 0; i < slabs; i++)
                {
                    float way = c.Dir + (slabs == 1 ? 0 : wide * 0.46f * (2f * i / (slabs - 1) - 1)), far = head * (0.93f + 0.07f * Sin(i * 140 + t * 900));
                    float x = Cos(way) * far, y = Sin(way) * far, broad = c.Big ? thick * 0.9f : 18 + 4 * (i % 3), deep = 12 + 4 * (i % 2);
                    Pane(o, i % 2 == 0 ? FxRamp.Cold : FxRamp.Violet, deep, broad, x - Cos(way) * 10, y - Sin(way) * 10, left, way, 3);
                    Pane(o, FxRamp.Violet, deep * 0.7f, broad * 0.7f, x - Cos(way) * 26, y - Sin(way) * 26, 0.6f * left, way);
                    Put(o, FxShape.Shard, FxRamp.Cold, c.Big ? 18 : 10 + 2 * (i % 2), 1, x + Cos(way) * 6, y + Sin(way) * 6, left, way);
                }
            }
            // What it leaves lying behind it, near the door first: dark lumps, ice standing up, stars.
            int n = c.Weak ? 12 : c.Big ? 15 : 34;
            for (int i = 0; i < n; i++)
            {
                float share = c.Big ? (i + 0.5f) / n : MathF.Sqrt((i + 0.5f) / n), far = R * share;
                float own = t - run * (1 - MathF.Sqrt(Math.Max(0, 1 - share)));
                if (own < 0) continue;
                float u = own / 0.55f;
                if (u >= 1) continue;
                float way = c.Dir + wide * 0.47f * (2 * SkillFx.Frac(i * 0.618034f) - 1), off = (Rnd(c.Seed, i, 84) - 0.5f) * thick * 0.8f;
                float x = Cos(way) * far - Sin(way) * off, y = Sin(way) * far + Cos(way) * off, fade = Math.Min(1, 2.5f * (1 - u));
                switch (i % 3)
                {
                    case 0: Put(o, FxShape.Shard, FxRamp.Cold, Even((12 + 8 * Rnd(c.Seed, i, 85)) * Out(Math.Min(1, u * 5))), 2, x, y + 5, fade, 90 + 40 * (Rnd(c.Seed, i, 86) - 0.5f)); break;
                    case 1: Put(o, FxShape.Dot, FxRamp.Violet, Even(11 * (1 - u) + 2), i % 2, x + Cos(way) * 14 * u, y + Sin(way) * 14 * u, fade * 0.9f, way, true); break;
                    default: Put(o, FxShape.Glint, i % 2 == 0 ? FxRamp.Violet : FxRamp.Cold, Odd(9 * (1 - u) + 4), i & 1, x, y + 10 * u, fade); break;
                }
            }
            // The door itself burst open.
            if (t < 0.4f)
            {
                float p = t / 0.4f;
                for (int k = 0; k < 2; k++) Pane(o, FxRamp.Cold, 22 + (30 + 22 * k) * Out(p), 34 + (36 + 26 * k) * Out(p), 0, 28, 1 - p, 0, 3 - k);
                Put(o, FxShape.Glint, FxRamp.Cold, Odd(44 * (1 - p)), 2, 0, 28, 1 - p);
            }
            FxLayers.Light(o, FxRamp.Violet, Math.Min(150, R * 0.8f), 0.8f * (1 - t / life), Cos(c.Dir) * Math.Min(60, R * 0.3f), Sin(c.Dir) * Math.Min(60, R * 0.3f), 2);
            return life;
        }

        // From the door at the origin to its pair: Size how far, Width how wide, Dir its way. A strand from each wound
        // about the other, the floor between them open. Plain: nothing of it left lying in the middle.
        static float VoidRoad(in BossContext c, float t, List<FxStamp> o)
        {
            const float met = 0.2f, open = 0.55f, life = 0.95f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 16, 90), dx = Cos(c.Dir), dy = Sin(c.Dir);
            float reach = Out(U(t, 0, met)), left = 1 - U(t, open, life);
            int n = Math.Clamp((int)(L / 11), 8, 22);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n;
                // The two strands start at the two doors and pass each other in the middle.
                for (int strand = 0; strand < 2; strand++)
                {
                    float gone = strand == 0 ? along : 1 - along;
                    if (gone > reach) continue;
                    float wave = Sin(along * 540 + t * 700 + strand * 180) * W * 0.34f * MathF.Sqrt(Math.Max(0, 1 - Math.Abs(2 * along - 1) * 0.7f));
                    float x = dx * L * along - dy * wave, y = dy * L * along + dx * wave;
                    // Squares tumbling along, the one strand going in and the other coming out.
                    if (c.Plain && t > met && along > 0.2f && along < 0.8f) continue;
                    if (i % 2 == strand) Pane(o, strand == 0 ? FxRamp.Violet : FxRamp.Cold, 8 + 6 * left, 8 + 6 * left, x, y, left, c.Dir + 45 * i + 260 * t, 1, wave < 0);
                    else Put(o, FxShape.Dot, strand == 0 ? FxRamp.Violet : FxRamp.Cold, Even(3 + 4 * left), 1 + strand, x, y, left, c.Dir, wave < 0);
                }
                if (i % 2 == 0 && t > met && !c.Plain)
                {
                    float p = U(t, met + 0.02f * i, open + 0.3f), off = (Rnd(c.Seed, i, 87) - 0.5f) * W;
                    if (p > 0 && p < 1) Put(o, FxShape.Shard, FxRamp.Cold, Even(14 * Math.Min(1, p * 6)), 2, dx * L * along - dy * off, dy * L * along + dx * off + 5, Math.Min(1, 3 * (1 - p)), 90 + 30 * (Rnd(c.Seed, i, 88) - 0.5f));
                }
            }
            for (int end = 0; end < 2; end++)
            {
                float p = U(t, 0, 0.45f), x = dx * L * end, y = dy * L * end + 7;
                if (p < 1) Pane(o, end == 0 ? FxRamp.Violet : FxRamp.Cold, 14 + 30 * Out(p), 20 + 46 * Out(p), x, y + 18, 1 - p);
            }
            FxLayers.Light(o, FxRamp.Violet, Math.Min(150, L), 0.6f * left, dx * L / 2, dy * L / 2, 2);
            return life;
        }

        // A door shut up into itself (Big: opened out of nothing) where it stands.
        static float VoidShift(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.55f;
            float u = U(t, 0, life), p = c.Big ? Out(u) : 1 - u * u;
            // Its frame shut to a line and gone, or thrown open from one: tall squares one within the other.
            for (int k = 0; k < 2; k++) Pane(o, c.Ramp, (44 + 12 * k) * p + 2, 66 + 12 * k, 0, 36, c.Big ? 1 - u : 0.4f + 0.6f * p, 0, 3 - k);
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 == 0 ? 1 : -1, high = 6 + 62 * (i + 0.5f) / 10, far = (c.Big ? 10 + 34 * p : 40 * p) * (0.7f + 0.3f * Rnd(c.Seed, i, 89));
                Put(o, FxShape.Dot, c.Ramp, 3 + 2 * (i % 3), 1 + i % 3, side * far, high, c.Big ? 1 - u : 1 - 0.7f * u);
                Put(o, FxShape.Streak, c.Ramp, 12, 1, side * (far + 5), high, 0.7f * (c.Big ? 1 - u : p), side > 0 == c.Big ? 0 : 180);
            }
            if (c.Big || u > 0.6f) Put(o, FxShape.Glint, c.Ramp, Odd(c.Big ? 30 * (1 - u) : 40 * (1 - u)), 1, 0, 36, c.Big ? 1 - u : 1);
            return life;
        }

        // ---- The layers every beat gets (BossFx.Surge.cs), broken off his doors: SurgeMotif.Frame. Violet where a thing
        // goes in, ice where it comes out. ----

        // The view says which side of a door the mark is on (WorldView.VoidDoors.cs VoidSide); a road goes in at its near end
        // and comes out of its far one, and so does the light over it (Ramp and Glow differ).
        static FxRamp DoorSide(in BossContext c, float along) => along < 0.5f ? c.Ramp : c.Glow;

        // Filling: squares standing over the mark, each turning straight and shutting onto the floor as the moment comes.
        // A loop.
        static void FrameGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = Math.Min(9, 4 + SurgeCount(c, 1000) / 4);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 803);
                var (x, y, way) = SurgeAt(c, along, across);
                float shown = U(p, 0.5f * i / n, 0.5f * i / n + 0.2f);
                if (shown <= 0) continue;
                var ramp = DoorSide(c, along);
                float up = 20 * (1 - p) * (1 - p) + 2 * Sin(t * 260 + i * 70), turn = way + (i % 2 == 0 ? 1 : -1) * 240 * (1 - p) * (1 - p);
                if (i % 3 == 2) Put(o, FxShape.Dot, ramp, 3 + (int)(2 * p), 2, x, y + up, shown * (0.4f + 0.5f * p), turn);
                else if (i % 2 == 0) Pane(o, ramp, 15 - 5 * p, 15 - 5 * p, x, y + up, shown * (0.35f + 0.5f * p), turn, 1);
                else Corners(o, ramp, 16, 16, x, y + up, shown * (0.35f + 0.5f * p), turn, 5, 6 * (1 - p));
            }
            if (p < 0.8f) return;
            float last = (p - 0.8f) / 0.2f;
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, DoorSide(c, 0.75f), Math.Min(150, SurgeReach(c)) * (0.5f + 0.7f * last), 0.7f * last, middle.X, middle.Y, 2);
        }

        // It lands: door frames shoot up out of the floor along it, stand an instant with the light in them, and come apart
        // at their corners.
        static float FrameBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f;
            int n = Math.Min(16, 5 + SurgeCount(c) / 3);
            var front = c.Form == HazardForm.Band || c.Form == HazardForm.Cone ? SurgeAt(c, 0.6f * Out(U(t, 0, run)), 0.5f) : default;
            FxLayers.Light(o, DoorSide(c, 0.75f), Math.Min(190, SurgeReach(c) * 1.3f), 1 - U(t, 0.1f, 0.6f), front.X, front.Y, t < 0.07f ? 3 : 1);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 811);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.44f + 0.1f * Rnd(c.Seed, i, 813));
                if (u < 0 || u >= 1) continue;
                var ramp = DoorSide(c, along);
                float tall = (c.Big ? 20 : 15) + 7 * Rnd(c.Seed, i, 814), grown = Out(Math.Min(1, u / 0.18f)), fade = Math.Min(1, 2.4f * (1 - u)), lean = 24 * (Rnd(c.Seed, i, 815) - 0.5f);
                if (i % 3 == 2)
                {
                    // A square of it thrown up, turning over.
                    float up = 4 * 20 * u * (1 - u);
                    Put(o, FxShape.Dot, ramp, 4 + i % 3, 2, x + Cos(way) * 14 * u, y + Sin(way) * 14 * u + up, fade, lean * 2 + (i % 2 == 0 ? 1 : -1) * 320 * u);
                }
                else if (u < 0.5f)
                {
                    float high = tall * 1.5f * grown;
                    Pane(o, ramp, tall, high, x, y + high / 2 - 2, 1, 0, 2);
                    if (u < 0.2f) Put(o, FxShape.Dot, ramp, Even(tall * 0.5f), 3, x, y + high / 2 - 2, 1 - 4 * u);
                }
                else
                {
                    float fall = (u - 0.5f) / 0.5f;
                    Corners(o, ramp, tall, tall * 1.5f * (1 - 0.5f * fall), x, y + tall * 0.75f * (1 - fall), fade, lean * fall, 7, 8 * fall);
                }
            }
            return SurgeSeconds;
        }

        // Left there: bits of the frame lying as they fell, their light going out one by one; or (Big) all of them till it
        // falls again.
        static float FrameAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? c.Progress : SurgeAshSeconds, left = c.Big ? 1 : 1 - U(t, 0.4f, life);
            int n = Math.Min(10, 4 + SurgeCount(c, 700) / 4);
            for (int i = 0; i < n; i++)
            {
                float stays = (i + 0.5f) / n, fade = c.Big ? 1 : U(left, stays * 0.8f, stays * 0.8f + 0.2f);
                if (fade <= 0) continue;
                (float along, float across) = SurgeSpot(c.Seed, i, n, 834);
                var (x, y, way) = SurgeAt(c, along, across);
                var ramp = DoorSide(c, along);
                float dim = fade * (0.6f + 0.25f * Sin(t * 260 + i * 70)), turn = way + 300 * Rnd(c.Seed, i, 835);
                if (i % 3 == 2) Put(o, FxShape.Dot, ramp, 3 + i % 2, 2, x, y, dim, turn);
                else if (i % 3 == 1) Put(o, FxShape.Streak, ramp, 10 + 2 * (i % 2), 1, x, y, dim, turn);
                else Corners(o, ramp, 9, 9, x, y, dim * 0.9f, turn, 4, 0, true);
            }
            return life;
        }

        // A door drinking: everything within Size drawn round and into the door at the origin, and none of it left on the
        // floor within Inner. Violet, for it goes in.
        static float VoidDrink(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float R = Math.Clamp(c.Size, 60, 230), I = Math.Clamp(c.Inner, 12, R - 20);
            for (int i = 0; i < 40; i++)
            {
                float own = U(t, 0.3f * Rnd(c.Seed, i, 91), 0.45f + 0.35f * Rnd(c.Seed, i, 92));
                if (own <= 0 || own >= 1) continue;
                float from = I + (R - I) * MathF.Sqrt((i + 0.5f) / 40), far = from * (1 - own * own) + 4, way = i * 137.5f + 130 * own * own;
                float x = Cos(way) * far, y = Sin(way) * far + 14 * own;
                if (i % 4 == 3) Put(o, FxShape.Dot, FxRamp.Violet, Even(4 + 5 * (1 - own)), 1 + i % 3, x, y, Math.Min(1, 3 * (1 - own)), 300 * own);
                else Put(o, FxShape.Streak, FxRamp.Violet, Even(10 + 24 * own), 1 + i % 3, x, y, 0.5f + 0.5f * own, way + 180 - 30 * (1 - own));
            }
            for (int k = 0; k < 4; k++)
            {
                float p = U(t, 0.1f * k, 0.34f + 0.1f * k);
                if (p > 0 && p < 1) Pane(o, FxRamp.Violet, 2 * (I + 60 * (1 - p)) * (1 - 0.75f * p) + 8, 2 * (I + 60 * (1 - p)) * (1 - 0.6f * p) + 12, 0, 26 * p + 8, 0.3f + 0.7f * p, 0, 3);
            }
            if (t > 0.5f)
            {
                float p = U(t, 0.5f, life);
                Put(o, FxShape.Glint, FxRamp.Violet, Odd(46 * (1 - p)), 2, 0, 36, 1 - p);
            }
            FxLayers.Light(o, FxRamp.Violet, Math.Min(150, R * 0.7f), 0.8f * (1 - t / life), 0, 0, 2);
            return life;
        }

        // An empty door frame thrown out and tumbling end over end down the floor: Size how far it reaches, Dir its way. Ice,
        // for it has come out. A point of the door's light runs round from this square into the next one, violet behind it,
        // so that they are all one thing's way.
        static float VoidHoop(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f, gone = 0.32f;
            float R = Math.Clamp(c.Size, 20, 110), fx = Cos(c.Dir), fy = Sin(c.Dir), u = U(t, 0, gone), left = 1 - u * u;
            if (left > 0)
            {
                float on = 14 * Out(u), x = fx * (on + R * 0.5f), y = fy * (on + R * 0.5f), turn = c.Dir + 90 * Out(u);
                Pane(o, FxRamp.Cold, R * 0.8f, R * 0.8f, x, y, left, turn, 3);
                Pane(o, FxRamp.Violet, R * 0.58f, R * 0.58f, x, y, 0.8f * left, turn, 2);
                Corners(o, FxRamp.Cold, R * 0.7f, R * 0.7f, x, y, left, turn, 8, 5 * Out(u));
                FxLayers.Light(o, FxRamp.Cold, R * 1.2f, 0.6f * left, x, y, 1);
            }
            float gets = Out(U(t, 0.04f, 0.34f)), fade = 1 - U(t, 0.34f, life);
            for (int i = 0; i < 9; i++)
            {
                float at = i / 8f;
                if (at > gets) break;
                float along = R * (0.5f + at), out_ = R * 0.42f * Sin(180 * at);
                bool leads = gets < 1 && at + 0.125f > gets;
                float x = fx * along - fy * out_, y = fy * along + fx * out_;
                Put(o, FxShape.Dot, FxRamp.Violet, leads ? 6 : 4, leads ? 3 : 2, x, y, fade, c.Dir + 90 - 180 * at);
                if (leads) Put(o, FxShape.Glint, FxRamp.Cold, 15, 2, x, y, 1);
            }
            return life;
        }

        // Before a beam: a slit opening across its start, the light it is to come out of filling it. Size how wide the beam
        // is, Dir its way.
        static float VoidGap(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = VoidGapSeconds + 0.12f;
            float p = U(t, 0, VoidGapSeconds), W = Math.Clamp(c.Size, 10, 60), fade = 1 - U(t, VoidGapSeconds, life), tall = W * (0.35f + 0.55f * Out(p));
            Put(o, FxShape.Dot, FxRamp.Violet, Even(4 + 4 * p), 0, 0, 0, fade, c.Dir);
            Pane(o, FxRamp.Violet, 5 + 7 * Out(p), tall, 0, 0, fade, c.Dir, 2);
            Pane(o, FxRamp.Cold, 2 + 5 * p, tall * 0.7f * p, 0, 0, fade * p, c.Dir, 2);
            // The light leaning out of it down the way it will go.
            Put(o, FxShape.Streak, FxRamp.Cold, Even(6 + 22 * p * p), 1 + (int)(2 * p), Cos(c.Dir) * (6 + 10 * p * p), Sin(c.Dir) * (6 + 10 * p * p), fade * (0.4f + 0.6f * p), c.Dir);
            if (p > 0.6f) Put(o, FxShape.Glint, FxRamp.Cold, Odd(9 + 12 * p), 1, 0, 0, fade);
            return life;
        }

        public const float VoidGapSeconds = 0.38f;

        // Before he goes from the door at the origin to its pair (Size how far, Dir its way): the hoop at the one shuts flat and
        // the stars in it fold away one after another; at the other they unfold in the same order, the hoop opens again, and
        // the points of his crown are there before he is.
        static float VoidPass(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = VoidPassSeconds + 0.14f;
            float ex = Cos(c.Dir) * c.Size, ey = Sin(c.Dir) * c.Size, fade = 1 - U(t, VoidPassSeconds, life);
            for (int end = 0; end < 2; end++)
            {
                float x = end * ex, y = end * ey + 30, p = end == 0 ? 1 - U(t, 0, VoidPassSeconds * 0.75f) : U(t, VoidPassSeconds * 0.3f, VoidPassSeconds);
                float open = Out(p), a = end == 0 ? 0.4f + 0.6f * (1 - p) : Math.Min(1, 0.3f + p);
                var ramp = end == 0 ? FxRamp.Violet : FxRamp.Cold;
                if (end == 1 && p <= 0) continue;
                Pane(o, ramp, 34 * open + 3, 48, x, y, a * fade, 0, 3);
                for (int i = 0; i < 5; i++)
                {
                    float own = Math.Clamp(p * 5 - i, 0, 1);
                    if (own <= 0) continue;
                    float way = 90 - 72 * i;
                    Put(o, FxShape.Glint, ramp, Odd(5 + 6 * own), 1, x + Cos(way) * 12 * own * open, y + Sin(way) * 17 * own, a * fade);
                }
            }
            float crown = U(t, VoidPassSeconds * 0.2f, VoidPassSeconds * 0.6f);
            if (crown <= 0) return life;
            float head = ey + 62;
            Put(o, FxShape.Streak, FxRamp.Cold, 14, 3, ex, head, crown * fade, 0);
            for (int k = -1; k <= 1; k++) Put(o, FxShape.Shard, FxRamp.Cold, k == 0 ? 11 : 8, 1, ex + 6 * k, head + (k == 0 ? 6 : 4), crown * fade, 90 - 14 * k);
            return life;
        }

        public const float VoidPassSeconds = 0.42f;

        // What was drawn in given back over a wedge: three thin afterimages of its edge folding in from the outside to his hand
        // one after another, what lay scattered going back with them, and the two gold bars of the glass at the hand.
        static float VoidReturn(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            float R = Math.Clamp(c.Size, 40, 250), wide = Math.Clamp(c.Width, 20, 160);
            for (int k = 0; k < 3; k++)
            {
                float p = U(t, 0.09f * k, 0.36f + 0.09f * k);
                if (p <= 0 || p >= 1) continue;
                float far = R * (1 - 0.86f * p * p), open = wide * (1 - 0.35f * p);
                int bits = 9;
                for (int i = 0; i < bits; i++)
                {
                    float way = c.Dir + open * ((i + 0.5f) / bits - 0.5f), long_ = far * open / bits * MathF.PI / 180 * 0.9f;
                    Put(o, FxShape.Streak, k == 1 ? FxRamp.Violet : FxRamp.Cold, Even(Math.Clamp(long_, 4, 40)), 1, Cos(way) * far, Sin(way) * far, (0.95f - 0.2f * k) * Math.Min(1, 4 * (1 - p)), way + 90);
                }
            }
            for (int i = 0; i < 16; i++)
            {
                float p = U(t, 0.16f * Rnd(c.Seed, i, 98), 0.45f + 0.16f * Rnd(c.Seed, i, 98));
                if (p <= 0 || p >= 1) continue;
                float far = R * (0.35f + 0.6f * Rnd(c.Seed, i, 99)) * (1 - p * p), way = c.Dir + wide * 0.9f * (SkillFx.Frac(i * 0.618034f) - 0.5f);
                if (i % 4 == 0) Pane(o, FxRamp.Violet, 7, 7, Cos(way) * far, Sin(way) * far, Math.Min(1, 4 * (1 - p)), way + 300 * (1 - p), 1);
                else Put(o, FxShape.Dot, i % 4 == 1 ? FxRamp.Gold : FxRamp.Violet, 3 + i % 2, 2, Cos(way) * far, Sin(way) * far, Math.Min(1, 4 * (1 - p)), 300 * (1 - p));
            }
            float bar = Math.Min(1, 6 * (1 - t / life)), shut = Out(U(t, 0.1f, 0.5f));
            for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Streak, FxRamp.Gold, 22, 3, 0, 26 + side * (16 - 6 * shut), bar, 0);
            if (t > 0.4f) Put(o, FxShape.Glint, FxRamp.Gold, Odd(22 * (1 - U(t, 0.4f, life))), 1, 0, 26, 1 - U(t, 0.4f, life));
            FxLayers.Light(o, FxRamp.Violet, 70, 0.6f * (1 - t / life), 0, 20, 2);
            return life;
        }

        // A star let out of a door, on its way to the mark at the origin: from Inner pixels off, on the side Dir points to.
        // It comes over in a low arc, and the way it has come stays drawn from the door to the mark. Ended by its landing.
        static float VoidStar(in BossContext c, float t, List<FxStamp> o)
        {
            float life = VoidStarSeconds, u = U(t, 0, life), dir = c.Dir, from = Math.Clamp(c.Inner, 20, 260);
            (float, float) At(float p)
            {
                float far = from * (1 - p);
                return (Cos(dir) * far, Sin(dir) * far + 30 * (1 - p) + 4 * 34 * p * (1 - p));
            }
            var (x, y) = At(u);
            var (bx, by) = At(Math.Max(0, u - 0.08f));
            float way = MathF.Atan2(y - by, x - bx) * 180 / MathF.PI;
            Put(o, FxShape.Shadow, FxRamp.Smoke, Even(8 + 10 * u), 0, Cos(c.Dir) * from * (1 - u), Sin(c.Dir) * from * (1 - u), 0.5f, 0, true);
            int steps = Math.Clamp((int)(from / 8), 8, 30);
            for (int i = 0; i < steps; i++)
            {
                float at = (i + 0.5f) / steps, back = u - at;
                if (back < 0) break;
                var (px, py) = At(at);
                float near = Math.Max(0, 1 - back * 2.4f);
                Put(o, FxShape.Dot, i % 3 == 0 ? FxRamp.Violet : FxRamp.Cold, 2 + (int)(5 * near), near > 0.6f ? 3 : near > 0.3f ? 2 : 1, px, py, 0.35f + 0.65f * near, 40 * i);
            }
            Put(o, FxShape.Streak, FxRamp.Cold, 34, 3, x - Cos(way) * 14, y - Sin(way) * 14, 0.9f, way);
            Pane(o, FxRamp.Cold, 11, 11, x, y, 1, 45 + 500 * u, 3);
            Put(o, FxShape.Dot, FxRamp.Cold, 7, 3, x, y, 1, 45 + 500 * u);
            Put(o, FxShape.Glint, FxRamp.Cold, 17 + 4 * ((int)(t * 20) & 1), 2, x, y, 1);
            FxLayers.Light(o, FxRamp.Cold, 46, 0.7f, x, y, 2);
            return life;
        }

        // How long it is on its way.
        public const float VoidStarSeconds = 0.45f;

        // It strikes: four long points along the sides of its own square and four short ones between, none of it over the
        // next square; a dark speck at the middle, a short pillar of light standing on it, and after that only dots.
        static float VoidStarBreak(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            float side = c.Width > 8 ? Math.Min(c.Size, c.Width) : c.Size, H = Math.Clamp(side, 24, 120) / 2;
            float u = U(t, 0, life), open = Out(U(t, 0, 0.12f)), left = 1 - U(t, 0.06f, 0.36f);
            if (left > 0)
            {
                for (int k = 0; k < 8; k++)
                {
                    bool point = k % 2 == 0;
                    float way = c.Dir + 45 * k, tip = H * (point ? 0.9f : 0.58f) * open, length = tip * (1 - 0.6f * u), far = tip - length / 2;
                    Put(o, FxShape.Streak, point ? FxRamp.Cold : FxRamp.Violet, Even(length), point ? 3 : 2, Cos(way) * far, Sin(way) * far, left, way);
                }
                Pane(o, FxRamp.Violet, H * 1.1f * open, H * 1.1f * open, 0, 0, 0.7f * left, c.Dir + 45, 2, true);
                Put(o, FxShape.Dot, FxRamp.Cold, Even(H * 0.5f * (1 - u)), 3, 0, 0, left, c.Dir + 45);
                Put(o, FxShape.Glint, FxRamp.Cold, Odd(Math.Min(33, H * 1.1f * (1 - u))), 2, 0, 0, left);
                for (int k = 0; k < 2; k++) Put(o, FxShape.Streak, k == 0 ? FxRamp.Violet : FxRamp.Cold, Even((50 - 12 * k) * (1 - 0.4f * u)), 3 - k, 0, 22, 0.9f * left, 90);
                Put(o, FxShape.Dot, FxRamp.Violet, 5, 0, 0, 0, left, c.Dir + 45);
            }
            for (int i = 0; i < 7; i++)
            {
                float p = u / (0.7f + 0.3f * Rnd(c.Seed, i, 94));
                if (p >= 1) continue;
                float way = 51 * i + 30 * Rnd(c.Seed, i, 95), go = H * (0.25f + 0.6f * Out(p));
                Put(o, FxShape.Dot, i % 2 == 0 ? FxRamp.Cold : FxRamp.Violet, 2 + i % 3, 2, Cos(way) * go, Sin(way) * go * 0.85f + 26 * p * (1 - p), 1 - p * p, 300 * p);
            }
            FxLayers.Light(o, FxRamp.Cold, H * 2, 0.7f * (1 - u) * (1 - u), 0, 0, t < 0.08f ? 3 : 1);
            return life;
        }

        // Where a side of the floor is folded over onto the way between two doors: slats of it standing up along the mark
        // one after another and going over towards the way. Dir along the mark, Size how long, Width how wide. Big: the
        // floor before a door, both its sides going over onto the line down its middle, as the first two did.
        static float VoidFold(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float L = Math.Clamp(c.Size, 24, 320), W = Math.Clamp(c.Width, 24, 200);
            int n = c.Big ? 8 : 7;
            for (int i = 0; i < n; i++)
            {
                // The far slat first (Big: the outermost of each side).
                int turn = c.Big ? i / 2 : i;
                float own = U(t, 0.05f * turn, 0.3f + 0.05f * turn);
                if (own <= 0 || own >= 1) continue;
                float side = c.Big && i % 2 == 1 ? -1 : 1, across = c.Big ? side * W * (0.5f - (turn + 0.5f) / n) : W * (0.5f - (i + 0.5f) / n), go = side * W / n * own * (c.Big ? 1.6f : 1);
                float up = 26 * Sin(180 * own), x = Cos(c.Dir) * L / 2 - Sin(c.Dir) * (across - go), y = Sin(c.Dir) * L / 2 + Cos(c.Dir) * (across - go) + up;
                // Its ends go first, so that the mark that comes next is not hidden under them.
                Pane(o, own < 0.5f ? FxRamp.Violet : FxRamp.Cold, L * (0.94f - 0.34f * own), Math.Max(4, W / n * Math.Abs(Cos(180 * own)) * 1.6f), x, y, 0.85f * Math.Min(1, 2.4f * (1 - own)), c.Dir, 3);
            }
            for (int i = 0; i < 14; i++)
            {
                float p = U(t, 0.015f * i, 0.32f + 0.015f * i);
                if (p <= 0 || p >= 1) continue;
                // What is broken off is swept to the end it is nearer to; what lies on the floor leans to the way.
                float along = Rnd(c.Seed, i, 96), across = W * (Rnd(c.Seed, i, 97) - 0.5f);
                along = L * (along + ((along < 0.5f ? 0 : 1) - along) * 0.8f * p * p);
                across -= (c.Big ? across : W * 0.3f) * p;
                float x = Cos(c.Dir) * along - Sin(c.Dir) * across, y = Sin(c.Dir) * along + Cos(c.Dir) * across + 40 * p * (1 - p);
                if (i % 3 == 2) Put(o, FxShape.Streak, FxRamp.Violet, 10, 1, x, y, 1 - p, c.Dir + 90);
                else Put(o, FxShape.Dot, i % 2 == 0 ? FxRamp.Violet : FxRamp.Cold, 3 + i % 3, 1 + i % 3, x, y, 1 - p, 260 * p);
            }
            FxLayers.Light(o, FxRamp.Violet, Math.Min(130, L * 0.5f), 0.55f * (1 - t / life), Cos(c.Dir) * L / 2, Sin(c.Dir) * L / 2, 2);
            return life;
        }

        // Their own steps come back: footprints running the length of the mark, violet as they are drawn in, ice as they
        // are given back (Big), a thin square closing after the last.
        static float VoidSteps(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.28f, life = 0.9f;
            float L = Math.Clamp(c.Size, 10, 200), W = Math.Clamp(c.Width, 14, 80);
            var ramp = c.Big ? FxRamp.Cold : FxRamp.Violet;
            int n = Math.Clamp((int)(L / 9), 3, 16);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, own = t - run * along;
                if (own < 0) continue;
                float side = i % 2 == 0 ? 4 : -4, u = U(own, 0, life - run), x = Cos(c.Dir) * L * along - Sin(c.Dir) * side, y = Sin(c.Dir) * L * along + Cos(c.Dir) * side;
                Put(o, FxShape.Dot, ramp, 5, 3, x, y, 1 - u, c.Dir, true);
                Put(o, FxShape.Dot, ramp, 3, 2, x - Cos(c.Dir) * 5, y - Sin(c.Dir) * 5, 1 - u, c.Dir, true);
                if (own >= 0.18f) continue;
                float p2 = own / 0.18f;
                if (!c.Big) Pane(o, ramp, 8 + 60 * own, 8 + 60 * own, x, y + 4, 1 - p2, c.Dir, 1);
                // What flew off as they were drawn in comes back to where it was.
                else for (int k = 0; k < 2; k++) Put(o, FxShape.Dot, k == 0 ? FxRamp.Violet : ramp, 3, 2, x + Cos(140 * i + 180 * k) * 16 * (1 - p2), y + 3 + Sin(140 * i + 180 * k) * 16 * (1 - p2), 1, 200 * p2);
            }
            float p = U(t, 0, run);
            if (p < 1) Pane(o, ramp, 16, W * 0.8f, Cos(c.Dir) * L * p, Sin(c.Dir) * L * p, 1, c.Dir, 3);
            FxLayers.Light(o, ramp, Math.Min(110, L), 0.5f * (1 - t / life), Cos(c.Dir) * L / 2, Sin(c.Dir) * L / 2, 1);
            return life;
        }

        // ---- His finishers: the altar cut out square, gone, and put back. Middle of the arena, Size its reach. ----

        // The dark coming in from the four sides as the wind-up fills: squares shrinking in from the walls one after
        // another, the floor between them going out tile by tile, stars seen through where it is gone. A loop.
        static void VoidMaw(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            for (int k = 0; k < 4; k++)
            {
                float u = SkillFx.Frac(t * (0.45f + 0.35f * p) + k / 4f), half = R * (1.02f - 0.85f * u * u);
                Pane(o, k % 2 == 0 ? FxRamp.Violet : FxRamp.Cold, Math.Min(118, 2 * half), Math.Min(118, 2 * half), 0, 0, Math.Min(1, 4 * u) * (0.3f + 0.4f * p), 0, 2, true);
                Corners(o, FxRamp.Violet, 2 * half, 2 * half, 0, 0, Math.Min(1, 4 * u) * (0.45f + 0.5f * p), 0, 26, 0, true);
            }
            // Tiles going out, from the walls in.
            for (int i = 0; i < 44; i++)
            {
                float x = (Rnd(c.Seed, i, 181) - 0.5f) * 2 * R, y = (Rnd(c.Seed, i, 182) - 0.5f) * 2 * R, d = Math.Max(Math.Abs(x), Math.Abs(y)) / R;
                float gone = U(p, 0.85f * (1 - d), 0.85f * (1 - d) + 0.15f);
                if (gone <= 0) continue;
                float gx = 16 * MathF.Round(x / 16), gy = 16 * MathF.Round(y / 16);
                Put(o, FxShape.Dot, FxRamp.Violet, Even(4 + 11 * gone), 0, gx, gy, 0.75f * gone, 0, true);
                if (i % 3 == 0 && Sin(t * 300 + i * 80) > 0) Put(o, FxShape.Glint, FxRamp.Cold, 5, 0, gx + 2, gy + 2, gone);
            }
            // Bits of the floor dragged to the middle along straight lines.
            for (int i = 0; i < 18; i++)
            {
                float u = SkillFx.Frac(t * (0.5f + 0.5f * p) + Rnd(c.Seed, i, 183)), way = 90 * (i % 4), off = (Rnd(c.Seed, i, 184) - 0.5f) * 1.4f * R * (1 - u), far = R * (1 - u * u);
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Cold : FxRamp.Violet, Even(8 + 14 * u), 1 + i % 2, Cos(way) * far - Sin(way) * off, Sin(way) * far + Cos(way) * off, Math.Min(1, 5 * u) * (0.4f + 0.5f * p), way + 180);
            }
            float beat = 10 + 16 * p + (p > 0.8f ? 4 * Sin(t * 1300) : 0);
            Put(o, FxShape.Dot, FxRamp.Violet, Even(beat), 0, 0, 0, 0.9f, 45 * t);
            Pane(o, FxRamp.Cold, beat + 8, beat + 8, 0, 0, 0.5f + 0.5f * p, 45 * t, 2);
            FxLayers.Light(o, FxRamp.Violet, R * (0.3f + 0.4f * p), 0.3f + 0.4f * p, 0, 0, p > 0.7f ? 2 : 1);
        }

        // It shuts, and opens: for an instant everything falls to a point, then square on square of ice thrown out to the
        // walls, the pieces of the floor turning over in the air on their way back.
        static float VoidMawOpen(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f, shut = 0.12f;
            float R = Math.Max(48, c.Size);
            if (t < shut)
            {
                float p = t / shut;
                for (int k = 0; k < 4; k++) Corners(o, FxRamp.Violet, 2 * R * (1 - p) * (1 - 0.2f * k) + 10, 2 * R * (1 - p) * (1 - 0.2f * k) + 10, 0, 0, 1, 0, 30, 0);
                Put(o, FxShape.Dot, FxRamp.Violet, Even(60 * p + 4), 0, 0, 0, 1);
                return life;
            }
            float a = t - shut, u = a / (life - shut);
            if (a < 0.3f)
            {
                Put(o, FxShape.Dot, FxRamp.Cold, Even(64 * (1 - a / 0.3f)), 3, 0, 6, 1 - a / 0.3f);
                Put(o, FxShape.Glint, FxRamp.Cold, Odd(41 * (1 - a / 0.3f)), 2, 0, 6, 1);
            }
            for (int k = 0; k < 4; k++)
            {
                float p = U(a, 0.07f * k, 0.5f + 0.07f * k);
                if (p <= 0 || p >= 1) continue;
                float w = 2 * R * Out(p) * (1 - 0.12f * k) + 10;
                Corners(o, k % 2 == 0 ? FxRamp.Cold : FxRamp.Violet, w, w, 0, 0, 1 - p * p, 0, 24 + 60 * p, 0);
                if (w < 118) Pane(o, FxRamp.Cold, w, w, 0, 0, 1 - p, 0, 3);
            }
            for (int i = 0; i < 40; i++)
            {
                float from = Rnd(c.Seed, i, 185), p = U(a, 0.1f * from, 0.7f + 0.5f * from);
                if (p >= 1) continue;
                float gx = 16 * MathF.Round((Rnd(c.Seed, i, 186) - 0.5f) * 1.9f * R / 16), gy = 16 * MathF.Round((Rnd(c.Seed, i, 187) - 0.5f) * 1.9f * R / 16), o1 = Out(Math.Min(1, p * 1.5f));
                float x = gx * o1, y = gy * o1 + 150 * p * (1 - p), s = 5 + 9 * from;
                if (i % 3 == 0) Pane(o, FxRamp.Cold, s + 3, (s + 3) * Math.Abs(Cos(540 * p)) + 3, x, y, 1 - p * p, 0, 2);
                else Put(o, FxShape.Dot, i % 2 == 0 ? FxRamp.Cold : FxRamp.Violet, Even(s), 1 + i % 3, x, y, 1 - p * p, 270 * p);
            }
            FxLayers.Light(o, FxRamp.Cold, R * 1.2f, 1 - u, 0, 0, a < 0.08f ? 3 : 1);
            return life;
        }

        // What did not come back: tiles of the floor still missing, square and black with a star or two in them, put back one
        // at a time, each with a blink of ice round it.
        static float VoidHollow(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4.5f;
            float R = Math.Max(48, c.Size);
            for (int i = 0; i < 34; i++)
            {
                float back = 0.9f + 3.4f * Rnd(c.Seed, i, 188), a = t - back;
                if (a > 0.35f) continue;
                float gx = 16 * MathF.Round((Rnd(c.Seed, i, 186) - 0.5f) * 1.9f * R / 16), gy = 16 * MathF.Round((Rnd(c.Seed, i, 187) - 0.5f) * 1.9f * R / 16);
                if (a < 0)
                {
                    int size = i % 4 == 0 ? 30 : 14;
                    Put(o, FxShape.Dot, FxRamp.Violet, size, 0, gx, gy, 0.8f * Math.Min(1, 6 * t), 0, true);
                    if (i % 2 == 0) Pane(o, FxRamp.Violet, size + 2, size + 2, gx, gy, 0.55f * Math.Min(1, 6 * t), 0, 1, true);
                    if (Sin(t * 220 + i * 71) > -0.2f) Put(o, FxShape.Dot, FxRamp.Cold, 1 + i % 2, 3, gx - 3 + i % 6, gy + 3 - i % 5, 0.9f);
                }
                else Pane(o, FxRamp.Cold, 14 + 40 * a, 14 + 40 * a, gx, gy, 1 - a / 0.35f, 0, 1);
            }
            FxLayers.Light(o, FxRamp.Violet, R * 0.7f, 0.35f * U(2.5f - t, 0, 2.5f));
            return life;
        }

        static bool VoidDoorsFx(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.VoidSwallow: life = VoidSwallow(c, t, o); return true;
                case BossFx.VoidSpill: life = VoidSpill(c, t, o); return true;
                case BossFx.VoidRoad: life = VoidRoad(c, t, o); return true;
                case BossFx.VoidShift: life = VoidShift(c, t, o); return true;
                case BossFx.VoidDrink: life = VoidDrink(c, t, o); return true;
                case BossFx.VoidHoop: life = VoidHoop(c, t, o); return true;
                case BossFx.VoidStar: life = VoidStar(c, t, o); return true;
                case BossFx.VoidStarBreak: life = VoidStarBreak(c, t, o); return true;
                case BossFx.VoidFold: life = VoidFold(c, t, o); return true;
                case BossFx.VoidSteps: life = VoidSteps(c, t, o); return true;
                case BossFx.VoidGap: life = VoidGap(c, t, o); return true;
                case BossFx.VoidPass: life = VoidPass(c, t, o); return true;
                case BossFx.VoidReturn: life = VoidReturn(c, t, o); return true;
                case BossFx.VoidMaw: VoidMaw(c, t, o); life = float.MaxValue; return true;
                case BossFx.VoidMawOpen: life = VoidMawOpen(c, t, o); return true;
                case BossFx.VoidHollow: life = VoidHollow(c, t, o); return true;
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Frame: FrameGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Frame: life = FrameBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Frame: life = FrameAsh(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
