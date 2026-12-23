using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the void lord's alone on his beats (Docs/BossRemake.md 4): what he sends drawn down into a door, the same
    // thing let out of its pair over the floor in front, the two doors of a pair run together, and a door gone from one
    // place to stand in another.
    static partial class BossEffects
    {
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
            // The door shutting on it: rings closing, then one bright point.
            for (int ring = 0; ring < 3; ring++)
            {
                float p = U(t, 0.07f * ring, 0.3f + 0.07f * ring);
                if (p > 0 && p < 1) Put(o, FxShape.Edge, ring == 1 ? FxRamp.Cold : FxRamp.Violet, SkillFxArt.Even(72 * (1 - p) + 10), 2, ex, ey + 16, 0.4f + 0.6f * p);
            }
            if (t > 0.26f)
            {
                float p = U(t, 0.26f, life);
                Put(o, FxShape.Glint, FxRamp.Violet, Odd(38 * (1 - p)), 1, ex, ey + 16, 1 - p);
                Put(o, FxShape.Broken, FxRamp.Violet, SkillFxArt.Even(24 + 20 * Out(p)), SkillFxArt.BrokenFrame(1, 5, (int)(t * 12)), ex, ey + 16, 1 - p);
            }
            FxLayers.Light(o, FxRamp.Violet, 70, 0.7f * (1 - t / life), ex, ey, 2);
            return life;
        }

        // Out of the door at the origin over a wedge: Size its reach, Width its angle, Dir its middle. Big: a line, Width
        // its width in pixels.
        static float VoidSpill(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.34f, life = 0.95f;
            float R = Math.Clamp(c.Size, 24, 300), head = R * Out(U(t, 0, run));
            float wide = c.Big ? 0 : Math.Clamp(c.Width, 20, 160), thick = c.Big ? Math.Clamp(c.Width, 14, 60) : 0;
            // The front of it rolling out over the floor: crests of the void with ice along their edge.
            if (t < run + 0.12f)
            {
                float left = 1 - U(t, run, run + 0.12f);
                int crests = c.Big ? 1 : 9;
                for (int i = 0; i < crests; i++)
                {
                    float way = c.Dir + (crests == 1 ? 0 : wide * 0.46f * (2f * i / (crests - 1) - 1)), far = head * (0.93f + 0.07f * Sin(i * 140 + t * 900));
                    float x = Cos(way) * far, y = Sin(way) * far;
                    Put(o, FxShape.Crescent, FxRamp.Violet, c.Big ? Even(thick * 0.6f) : 20 + 4 * (i % 3), c.Big ? 120 : 70, x - Cos(way) * 16, y - Sin(way) * 16, left, way);
                    Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Cold : FxRamp.Violet, c.Big ? 40 : 20 + 8 * (i % 3), 2, x - Cos(way) * 12, y - Sin(way) * 12, left, way);
                    Put(o, FxShape.Shard, FxRamp.Cold, c.Big ? 18 : 10 + 2 * (i % 2), 1, x + Cos(way) * 6, y + Sin(way) * 6, left, way);
                }
            }
            // What it leaves lying behind it, near the door first: dark lumps, ice standing up, stars.
            int n = c.Big ? 15 : 34;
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
                    case 1: Mote(o, FxRamp.Violet, 14 - 6 * u, 2, t, i, x + Cos(way) * 14 * u, y + Sin(way) * 14 * u, fade * 0.9f, true); break;
                    default: Put(o, FxShape.Glint, i % 2 == 0 ? FxRamp.Violet : FxRamp.Cold, Odd(9 * (1 - u) + 4), i & 1, x, y + 10 * u, fade); break;
                }
            }
            // The door itself burst open.
            if (t < 0.4f)
            {
                float p = t / 0.4f;
                for (int ring = 0; ring < 2; ring++) Put(o, FxShape.Shock, ring == 0 ? FxRamp.Violet : FxRamp.Cold, SkillFxArt.Even(20 + (44 + 24 * ring) * Out(p)), (int)(p * 4), 0, 12, 1 - p);
                Put(o, FxShape.Glint, FxRamp.Cold, Odd(44 * (1 - p)), 2, 0, 16, 1 - p);
            }
            FxLayers.Light(o, FxRamp.Violet, Math.Min(150, R * 0.8f), 0.8f * (1 - t / life), Cos(c.Dir) * Math.Min(60, R * 0.3f), Sin(c.Dir) * Math.Min(60, R * 0.3f), 2);
            return life;
        }

        // From the door at the origin to its pair: Size how far, Width how wide, Dir its way. A strand from each wound
        // about the other, the floor between them open.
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
                    Mote(o, strand == 0 ? FxRamp.Violet : FxRamp.Cold, 7 + 5 * left, strand == 0 ? 1 : 2, t, i, x, y, left, wave < 0);
                }
                if (i % 2 == 0 && t > met)
                {
                    float p = U(t, met + 0.02f * i, open + 0.3f), off = (Rnd(c.Seed, i, 87) - 0.5f) * W;
                    if (p > 0 && p < 1) Put(o, FxShape.Shard, FxRamp.Cold, Even(14 * Math.Min(1, p * 6)), 2, dx * L * along - dy * off, dy * L * along + dx * off + 5, Math.Min(1, 3 * (1 - p)), 90 + 30 * (Rnd(c.Seed, i, 88) - 0.5f));
                }
            }
            for (int end = 0; end < 2; end++)
            {
                float p = U(t, 0, 0.45f), x = dx * L * end, y = dy * L * end + 7;
                if (p < 1) Put(o, FxShape.Edge, end == 0 ? FxRamp.Violet : FxRamp.Cold, SkillFxArt.Even(14 + 40 * Out(p)), 2, x, y, 1 - p);
            }
            FxLayers.Light(o, FxRamp.Violet, Math.Min(150, L), 0.6f * left, dx * L / 2, dy * L / 2, 2);
            return life;
        }

        // A door shut up into itself (Big: opened out of nothing) where it stands.
        static float VoidShift(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            float u = U(t, 0, life), p = c.Big ? Out(u) : 1 - u * u;
            Put(o, FxShape.Edge, c.Ramp, SkillFxArt.Even(10 + 52 * p), 2, 0, 16, c.Big ? 1 - u : 0.4f + 0.6f * p);
            for (int i = 0; i < 10; i++)
            {
                float way = i * 36 + 200 * (c.Big ? u : -u), far = 8 + 32 * p;
                Put(o, FxShape.Streak, c.Ramp, 8, 1 + (i & 1), Cos(way) * far, 16 + Sin(way) * far * 1.1f, c.Big ? 1 - u : 1 - 0.7f * u, way + (c.Big ? 0 : 180));
            }
            if (c.Big || u > 0.6f) Put(o, FxShape.Glint, c.Ramp, Odd(c.Big ? 26 * (1 - u) : 40 * (1 - u)), 1, 0, 16, c.Big ? 1 - u : 1);
            return life;
        }

        // ---- The layers every beat gets (BossFx.Surge.cs), broken off his doors: SurgeMotif.Frame. Violet where a thing
        // goes in, ice where it comes out. ----

        // What a mark is, by its shape: the ring a door drinks in and the narrow way he sends along go in; a road goes in
        // at its near end and comes out of its far one; everything else comes out. The widths are the sheet's
        // (boss_beats.csv): what he sends is under 2.4 tiles wide, and what comes straight out of a door 28 long.
        static FxRamp DoorSide(in BossContext c, float along)
        {
            if (c.Form == HazardForm.Donut) return FxRamp.Violet;
            if (c.Form != HazardForm.Band || c.Size > 24 * TileArt.Size) return FxRamp.Cold;
            return c.Width < 2.3f * TileArt.Size || along < 0.5f ? FxRamp.Violet : FxRamp.Cold;
        }

        // Filling: bits of frame turning over the mark, closing up on the floor as the moment comes. A loop.
        static void FrameGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = Math.Min(12, 4 + SurgeCount(c, 1000) / 3);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 803);
                var (x, y, way) = SurgeAt(c, along, across);
                float shown = U(p, 0.5f * i / n, 0.5f * i / n + 0.2f);
                if (shown <= 0) continue;
                var ramp = DoorSide(c, along);
                float up = 20 * (1 - p) * (1 - p) + 2 * Sin(t * 260 + i * 70), turn = way + (i % 2 == 0 ? 1 : -1) * 240 * (1 - p) * (1 - p);
                if (i % 3 == 2) Put(o, FxShape.Shard, ramp, Even(7 + 5 * p), i % 2, x, y + up, shown * (0.4f + 0.5f * p), turn);
                else Put(o, FxShape.Crescent, ramp, Even(8 + 4 * p), 70, x, y + up, shown * (0.4f + 0.5f * p), turn);
            }
            if (p < 0.8f) return;
            float last = (p - 0.8f) / 0.2f;
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, DoorSide(c, 0.75f), Math.Min(150, SurgeReach(c)) * (0.5f + 0.7f * last), 0.7f * last, middle.X, middle.Y, 2);
        }

        // It lands: arches of frame heave up out of the floor along it with thorns between them, then break in two and
        // fall apart.
        static float FrameBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f;
            int n = Math.Min(26, 6 + SurgeCount(c) / 2);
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
                    // A thorn off the ring, thrown up and turning over.
                    float up = 4 * 20 * u * (1 - u);
                    Put(o, FxShape.Shard, ramp, Even(tall * 0.8f), i % 2, x + Cos(way) * 14 * u, y + Sin(way) * 14 * u + up, fade, 90 + lean * 2 + (i % 2 == 0 ? 1 : -1) * 320 * u);
                }
                else if (u < 0.5f)
                {
                    Put(o, FxShape.Crescent, ramp, Even(tall * grown), 120, x, y - 4 + 5 * grown, 1, 90 + lean);
                    if (u < 0.2f) Put(o, FxShape.Glint, ramp, Odd(tall * 0.6f), 0, x, y + tall * grown, 1 - 3 * u);
                }
                else
                {
                    float fall = (u - 0.5f) / 0.5f;
                    for (int side = -1; side <= 1; side += 2)
                        Put(o, FxShape.Crescent, ramp, Even(tall), 50, x + side * 9 * fall, y + 1 - 7 * fall * fall, fade, 90 + lean - side * (34 + 80 * fall));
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
                if (i % 3 == 2) Put(o, FxShape.Shard, ramp, 8 + 2 * (i % 2), 1, x, y, dim, turn);
                else Put(o, FxShape.Crescent, ramp, 10 + 2 * (i % 3), 70, x, y, dim, turn);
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
                if (i % 4 == 3) Put(o, FxShape.Crescent, FxRamp.Violet, 12, 70, x, y, Math.Min(1, 3 * (1 - own)), way + 300 * own);
                else Put(o, FxShape.Streak, FxRamp.Violet, Even(10 + 24 * own), 1 + i % 3, x, y, 0.5f + 0.5f * own, way + 180 - 30 * (1 - own));
            }
            for (int ring = 0; ring < 3; ring++)
            {
                float p = U(t, 0.12f * ring, 0.36f + 0.12f * ring);
                if (p > 0 && p < 1) Put(o, FxShape.Edge, FxRamp.Violet, SkillFxArt.Even(2 * (I + 60 * (1 - p)) * (1 - 0.6f * p) + 8), 2, 0, 10, 0.3f + 0.7f * p);
            }
            if (t > 0.5f)
            {
                float p = U(t, 0.5f, life);
                Put(o, FxShape.Glint, FxRamp.Violet, Odd(46 * (1 - p)), 2, 0, 18, 1 - p);
            }
            FxLayers.Light(o, FxRamp.Violet, Math.Min(150, R * 0.7f), 0.8f * (1 - t / life), 0, 0, 2);
            return life;
        }

        // A hoop of frame rolled over the floor: Size how far it reaches, Dir the way it rolls. Ice, for it has come out.
        static float VoidHoop(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.55f;
            float u = U(t, 0, life), R = Math.Clamp(c.Size, 20, 80), left = 1 - u * u, on = 14 * Out(u);
            float x = Cos(c.Dir) * on, y = Sin(c.Dir) * on;
            for (int k = 0; k < 4; k++)
            {
                float turn = c.Dir + k * 90 - 300 * u, far = 5 * u * u;
                Put(o, FxShape.Crescent, k == 0 ? FxRamp.Violet : FxRamp.Cold, Even(R * (0.72f + 0.2f * Out(u))), 70, x + Cos(turn) * far, y + Sin(turn) * far, left, turn);
                Put(o, FxShape.Shard, FxRamp.Cold, 12, k % 2, x + Cos(turn + 45) * (R * 0.8f + 12 * u), y + Sin(turn + 45) * (R * 0.8f + 12 * u), left, turn + 45);
            }
            Put(o, FxShape.Shock, FxRamp.Cold, SkillFxArt.Even(20 + R * 1.5f * Out(u)), Math.Min(3, (int)(u * 4)), x, y, 0.8f * (1 - u));
            FxLayers.Light(o, FxRamp.Cold, R * 1.4f, 0.6f * (1 - u), x, y, 1);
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
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Frame: FrameGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Frame: life = FrameBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Frame: life = FrameAsh(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
