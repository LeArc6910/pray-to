using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the silk mother's alone on her beats (Docs/BossRemake.md 3): a thread falling down its line and, given way,
    // whipping back in pieces; one swung round its peg; a peg's knot bursting; the thread she runs down torn up; a cell of
    // the web shaken; the wind of her swing; and the
    // layers every beat gets, as strands.
    static partial class BossEffects
    {
        // A loose length of silk about a place: long, lying along way, bent into an S by curl (degrees from end to end)
        // and flying in the air. Everything torn off her threads is this, never a blade or a splinter.
        static void Wisp(List<FxStamp> o, FxRamp ramp, float x, float y, float way, float length, float curl, float alpha, int thick = 1, bool ground = false)
        {
            curl = Math.Clamp(curl, -240, 240);
            int parts = Math.Abs(curl) < 40 ? 2 : Math.Abs(curl) < 90 ? 3 : 4;
            float part = Math.Max(3.2f, length / parts);
            // One long bend that lets go near its end, worked out first so that the middle of it lies on the place.
            Span<float> px = stackalloc float[parts + 1], py = stackalloc float[parts + 1];
            float mx = 0, my = 0;
            for (int k = 0; k < parts; k++)
            {
                float u = (k + 0.5f) / parts, bend = way + curl * (u < 0.7f ? u - 0.35f : 1.05f - u);
                px[k + 1] = px[k] + Cos(bend) * part;
                py[k + 1] = py[k] + Sin(bend) * part;
                mx += px[k + 1] / parts;
                my += py[k + 1] / parts;
            }
            for (int k = 0; k < parts; k++)
                LineB(o, ramp, x + px[k] - mx, y + py[k] - my, x + px[k + 1] - mx, y + py[k + 1] - my, thick, alpha, ground);
        }

        // Along a line from its peg: Size its length, Width how broad it falls, Dir its way. White and dead straight for a
        // blink, then ringing side to side like a plucked string while silk is thrown off both sides. Big: it gives, and
        // its lengths spring back toward the peg, curling.
        static float SilkLash(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? 0.95f : 0.6f;
            float L = Math.Max(32, c.Size), W = Math.Clamp(c.Width, 12, 60), dx = Cos(c.Dir), dy = Sin(c.Dir);
            if (t < 0.12f) FxLayers.Light(o, FxRamp.Mist, Math.Min(170, L * 0.5f), 0.8f * (1 - t / 0.12f), dx * L * 0.5f, dy * L * 0.5f, 2);
            if (t < 0.06f)
            {
                LineB(o, FxRamp.Steel, 0, 0, dx * L, dy * L, 3, 1);
                for (int side = -1; side <= 1; side += 2) LineB(o, FxRamp.Mist, -dy * side * W * 0.42f, dx * side * W * 0.42f, dx * L - dy * side * W * 0.42f, dy * L + dx * side * W * 0.42f, 1, 0.9f);
            }
            else if (!c.Big || t < 0.12f)
            {
                // Ringing: one belly, then two, smaller each time.
                float u = U(t, 0.06f, life), swing = W * 0.42f * (1 - u) * Cos((t - 0.06f) * 2900);
                const int parts = 10;
                float X(int k) => dx * L * k / parts - dy * swing * Sin(180f * k / parts);
                float Y(int k) => dy * L * k / parts + dx * swing * Sin(180f * k / parts);
                for (int k = 0; k < parts; k++) LineB(o, k % 3 == 0 ? FxRamp.Steel : FxRamp.Mist, X(k), Y(k), X(k + 1), Y(k + 1), u < 0.3f ? 2 : 1, 1 - u);
            }
            if (c.Big && t >= 0.12f)
            {
                // Given way: from the far end the lengths come whipping back, turning over.
                const int parts = 9;
                for (int k = 0; k < parts; k++)
                {
                    float own = (t - 0.12f - 0.12f * (1 - k / (float)parts)) / (0.45f + 0.25f * Rnd(c.Seed, k, 61));
                    if (own >= 1) continue;
                    float u = Math.Max(0, own), far = L * (k + 0.5f) / parts * (1 - 0.4f * Out(u)), side = (Rnd(c.Seed, k, 62) - 0.5f) * 2;
                    float off = side * W * 1.1f * Out(u), hop = 26 * u * (1 - u);
                    Wisp(o, u < 0.25f ? FxRamp.Steel : FxRamp.Mist, dx * far - dy * off, dy * far + dx * off + hop, c.Dir + side * 120 * Out(u), Math.Min(44, L / parts) * (1.1f - 0.4f * u), side * 250 * Out(u), 1 - u * u, u < 0.3f ? 2 : 1);
                }
                if (t < 0.34f) Put(o, FxShape.Glint, FxRamp.Heal, Odd(15 - 30 * (t - 0.12f)), 1, 0, 0, 1 - U(t, 0.12f, 0.34f));
            }
            // Silk off it: loose lengths thrown square to the line, curling as they float down.
            int bits = Math.Clamp((int)(L / 40), 4, c.Big ? 8 : 12);
            for (int i = 0; i < bits; i++)
            {
                float u = (t - 0.03f - 0.05f * Rnd(c.Seed, i, 63)) / (0.35f + 0.22f * Rnd(c.Seed, i, 64));
                if (u < 0 || u >= 1) continue;
                float along = L * (i + Rnd(c.Seed, i, 65)) / bits, side = (i & 1) == 0 ? 1 : -1, off = side * W * (0.3f + (0.4f + 0.6f * Rnd(c.Seed, i, 66)) * Out(u));
                Wisp(o, i % 4 == 0 ? FxRamp.Heal : FxRamp.Mist, dx * along - dy * off, dy * along + dx * off - 8 * u * u, c.Dir + 60 * side * u, 14 + 8 * (i % 3), side * (60 + 150 * u), 1 - u * u);
            }
            return life;
        }

        // Swung once round its peg: Size how far the band's outside is, Inner its inside, Dir where it starts. The thread
        // itself round and round, thinner copies of it behind, and the end of it drawing the band.
        static float SilkWhirl(in BossContext c, float t, List<FxStamp> o)
        {
            const float round = 0.3f, life = 0.7f;
            float R = Math.Max(16, c.Size), inner = Math.Clamp(c.Inner, 0, R - 4), mid = (R + inner) / 2;
            float turned = Math.Min(1, t / round), fade = 1 - U(t, round, life);
            if (t < round + 0.06f)
                for (int k = 0; k < 7; k++)
                {
                    float way = c.Dir + 360 * Out(turned) - 9 * k * (1 - 0.4f * turned);
                    LineB(o, k == 0 ? FxRamp.Steel : FxRamp.Mist, Cos(way) * 5, Sin(way) * 5, Cos(way) * (R - 2), Sin(way) * (R - 2), k == 0 ? 2 : 1, (k == 0 ? 1 : 0.6f - 0.08f * k) * (1 - U(t, round - 0.04f, round + 0.06f)), k > 0);
                }
            Put(o, FxShape.Broken, FxRamp.Mist, Even(2 * mid), SkillFxArt.BrokenFrame(1, 8 - (int)(5 * U(t, 0.2f, life)), (int)(t * 18)), 0, 0, 0.85f * fade, 0, true);
            // Silk flung off where the end of it went.
            const int bits = 12;
            for (int i = 0; i < bits; i++)
            {
                float at = i / (float)bits, u = (t - round * at * 0.8f) / (0.3f + 0.15f * Rnd(c.Seed, i, 71));
                if (u < 0 || u >= 1) continue;
                float way = c.Dir + 360 * at + 26 * Out(u), far = inner + (R - inner) * Rnd(c.Seed, i, 72) + 12 * Out(u);
                Wisp(o, i % 4 == 0 ? FxRamp.Heal : FxRamp.Mist, Cos(way) * far, Sin(way) * far, way + 90 - 60 * u, 12 + 6 * (i % 3), 60 + 120 * u, 1 - u * u);
            }
            return life;
        }

        // A peg's knot burst: Size how far. The lump swells white and splits; its strands fly out and their ends curl; the
        // venom in it goes up in drops; the barb thrown out of the floor.
        static float SilkKnot(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float R = Math.Max(20, c.Size);
            FxLayers.Light(o, FxRamp.Heal, R * 1.1f, 0.8f * (1 - U(t, 0, 0.35f)), 0, 0, 2);
            if (t < 0.09f) Put(o, FxShape.Glow, FxRamp.Mist, Even(R * (0.6f + 6 * t)), 0, 0, 0, 0.9f);
            // No ring: great rings are the humming net's alone.
            const int strands = 14;
            for (int i = 0; i < strands; i++)
            {
                float u = t / (0.42f + 0.3f * Rnd(c.Seed, i, 81));
                if (u >= 1) continue;
                float way = 360f * (i + 0.5f * Rnd(c.Seed, i, 82)) / strands, far = R * (0.15f + 0.75f * Out(u)), bend = (Rnd(c.Seed, i, 83) - 0.5f) * 170 * u;
                Wisp(o, u < 0.3f ? FxRamp.Steel : i % 3 == 0 ? FxRamp.Heal : FxRamp.Mist, Cos(way) * far, Sin(way) * far + 14 * u * (1 - u), way + bend * 0.4f, R * 0.5f * (1 - 0.4f * u), bend * 1.6f, 1 - u * u, u < 0.35f ? 2 : 1);
            }
            for (int i = 0; i < 12; i++)
            {
                float u = (t - 0.02f) / (0.5f + 0.2f * Rnd(c.Seed, i, 84));
                if (u < 0 || u >= 1) continue;
                float way = 360 * Rnd(c.Seed, i, 85), far = R * 0.7f * Rnd(c.Seed, i, 86) * u;
                Put(o, FxShape.Dot, FxRamp.Heal, 2 + i % 2, 3, Cos(way) * far, Sin(way) * far * 0.7f + 4 * 30 * u * (1 - u), 1 - u * u);
            }
            float p = t / 0.75f;
            if (p < 1) Put(o, FxShape.Shard, FxRamp.Violet, 14, 2, R * 0.3f * p * ((c.Seed & 1) == 0 ? 1 : -1), 4 * 34 * p * (1 - p), Math.Min(1, 4 - 4 * p), 90 + 540 * p);
            return life;
        }

        // One cell of the web shaken: Size from spoke to spoke, Width from band to band, Dir along it. Four threads side by
        // side across it, all plucked at once and ringing against each other, sagging toward one side like the threads of a
        // web; the dew jumps off them.
        static float SilkCell(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.42f;
            const int threads = 4, parts = 6;
            float L = Math.Max(16, c.Size), W = Math.Clamp(c.Width, 12, 90), dx = Cos(c.Dir), dy = Sin(c.Dir), u = U(t, 0, life);
            if (t < 0.1f) FxLayers.Light(o, FxRamp.Mist, Math.Min(120, L * 0.8f), 0.6f * (1 - t / 0.1f), dx * L * 0.5f, dy * L * 0.5f, 2);
            for (int i = 0; i < threads; i++)
            {
                float side = ((i + 0.5f) / threads - 0.5f) * W * 0.9f, ring = 9 * (1 - u) * (1 - u) * Cos(t * 3400 + i * 90), tight = 1 - 0.07f * i;
                float Off(int k) => side + (ring - 5) * Sin(180f * k / parts);
                float Along(int k) => L * (0.5f + (k / (float)parts - 0.5f) * tight);
                for (int k = 0; k < parts; k++)
                    LineB(o, i % 2 == 0 ? FxRamp.Steel : FxRamp.Mist, dx * Along(k) - dy * Off(k), dy * Along(k) + dx * Off(k), dx * Along(k + 1) - dy * Off(k + 1), dy * Along(k + 1) + dx * Off(k + 1), t < 0.08f ? 2 : 1, 1 - u * u, true);
            }
            for (int i = 0; i < 5; i++)
            {
                float own = t / (0.26f + 0.14f * Rnd(c.Seed, i, 101));
                if (own >= 1) continue;
                float along = L * (0.12f + 0.76f * Rnd(c.Seed, i, 102)), off = W * (Rnd(c.Seed, i, 103) - 0.5f) * 0.8f;
                Put(o, FxShape.Dot, i % 2 == 0 ? FxRamp.Heal : FxRamp.Steel, 2 + i % 2, 3, dx * along - dy * off, dy * along + dx * off + 4 * 16 * own * (1 - own), 1 - own * own);
            }
            return life;
        }

        // She has swung through: Size how far, Width how broad, Dir her way. Long bowed threads of wind one inside another,
        // lowest in the middle, with torn silk dragged along after her and let fall where she turns.
        static float SilkSwing(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 16, 100), dx = Cos(c.Dir), dy = Sin(c.Dir), u = U(t, 0, life);
            for (int i = 0; i < 5; i++)
            {
                const int parts = 8;
                float side = (i / 4f - 0.5f) * W * 0.8f, from = Math.Min(0.9f, 0.1f * Math.Abs(i - 2) + 0.75f * u);
                for (int k = 0; k < parts; k++)
                {
                    float a = from + (1 - from) * k / parts, b = from + (1 - from) * (k + 1) / parts;
                    // Up at the ends, down in the middle, as she went.
                    float ha = 22 * (2 * a - 1) * (2 * a - 1), hb = 22 * (2 * b - 1) * (2 * b - 1);
                    LineB(o, i == 2 ? FxRamp.Steel : FxRamp.Mist, dx * L * a - dy * side, dy * L * a + dx * side + ha, dx * L * b - dy * side, dy * L * b + dx * side + hb, i == 2 && u < 0.4f ? 2 : 1, (1 - u) * (0.35f + 0.65f * a));
                }
            }
            for (int i = 0; i < 10; i++)
            {
                float own = (t - 0.02f * (i % 4)) / (0.34f + 0.14f * Rnd(c.Seed, i, 111));
                if (own < 0 || own >= 1) continue;
                float along = L * (0.15f + 0.8f * Rnd(c.Seed, i, 112)) + 26 * Out(own), off = W * (Rnd(c.Seed, i, 113) - 0.5f) * 0.9f;
                Wisp(o, i % 4 == 0 ? FxRamp.Heal : FxRamp.Mist, dx * along - dy * off, dy * along + dx * off + 12 * (1 - own), c.Dir + (off > 0 ? 40 : -40) * own, 18, (off > 0 ? 1 : -1) * (30 + 140 * own), 1 - own * own);
            }
            return life;
        }

        // Run down a thread: Size the stretch it goes, Width how broad it tears, Dir its way. She has gone by it herself: the
        // floor's silk is ripped off both sides of her way like the wake of a boat, marks of eight feet along it, and the
        // thread is left ringing behind.
        static float SilkRush(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.1f, life = 0.62f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 16, 110), dx = Cos(c.Dir), dy = Sin(c.Dir);
            // The thread behind it, dead straight and then ringing.
            float ring = W * 0.16f * (1 - U(t, run, life)) * Cos((t - run) * 3100);
            for (int k = 0; k < 6; k++)
            {
                float a = L * k / 6f, b = L * (k + 1) / 6f, sa = t < run ? 0 : ring * Sin(180f * k / 6), sb = t < run ? 0 : ring * Sin(180f * (k + 1) / 6);
                LineB(o, FxRamp.Mist, dx * a - dy * sa, dy * a + dx * sa, dx * b - dy * sb, dy * b + dx * sb, t < run ? 2 : 1, 1 - U(t, run, life));
            }
            // Torn up on both sides as it passes, farther out the longer ago that was.
            const int each = 8;
            for (int i = 0; i < each * 2; i++)
            {
                float at = (i / 2 + Rnd(c.Seed, i, 91)) / each, u = (t - run * at * at) / (0.3f + 0.12f * Rnd(c.Seed, i, 92));
                if (u < 0 || u >= 1) continue;
                float side = (i & 1) == 0 ? 1 : -1, off = side * W * (0.1f + 0.42f * Out(u)), along = L * at - 10 * u;
                Wisp(o, u < 0.25f ? FxRamp.Steel : i % 5 == 0 ? FxRamp.Heal : FxRamp.Mist, dx * along - dy * off, dy * along + dx * off + 20 * u * (1 - u), c.Dir + side * (150 - 40 * u), 20 - 6 * u, side * (40 + 130 * u), 1 - u * u, u < 0.3f ? 2 : 1);
            }
            // Where her feet went: a point each side, four and four, going out one after another.
            int steps = Math.Clamp((int)(L / 14), 3, 12);
            for (int i = 0; i < steps * 2; i++)
            {
                float at = (i / 2 + 0.5f) / steps, u = t / (0.3f + 0.3f * at);
                if (u >= 1) continue;
                float off = ((i & 1) == 0 ? 1 : -1) * W * 0.3f, along = L * at + (i & 1) * 5;
                Put(o, FxShape.Dot, u < 0.3f ? FxRamp.Steel : FxRamp.Dust, 3, 2, dx * along - dy * off, dy * along + dx * off, 1 - u, 0, true);
            }
            if (t < 0.14f) FxLayers.Light(o, FxRamp.Mist, W * 1.2f, 0.75f * (1 - t / 0.14f), dx * L, dy * L, 2);
            return life;
        }

        // ---- The layers every beat gets (BossFx.Surge.cs), spun of silk: SurgeMotif.Strand ----

        // Filling: slack strands over the mark, drawn straight the way it will strike as the moment comes. A loop.
        static void StrandGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = Math.Min(10, 4 + SurgeCount(c, 1100) / 3);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 803);
                var (x, y, way) = SurgeAt(c, along, across);
                float shown = U(p, 0.5f * i / n, 0.5f * i / n + 0.2f), loose = (1 - p) * (1 - p), side = (i & 1) == 0 ? 1 : -1;
                if (shown <= 0) continue;
                float hum = 1.4f * p * Sin(t * 2600 + i * 90);
                Wisp(o, i % 4 == 0 ? c.Glow : c.Ramp, x - Sin(way) * hum, y + Cos(way) * hum + 3 * loose * Sin(t * 200 + i * 70), way + side * 50 * loose, 14 + 14 * p, side * 170 * loose + 12 * Sin(t * 170 + i * 50), shown * (0.35f + 0.5f * p));
            }
            if (p < 0.8f) return;
            float last = (p - 0.8f) / 0.2f;
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, c.Glow, Math.Min(150, SurgeReach(c)) * (0.5f + 0.7f * last), 0.7f * last, middle.X, middle.Y, 2);
        }

        // It lands: strands jump off the floor all along it, straight at first, then curling over as they come down, with
        // drops of dew shaken off them.
        static float StrandBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f;
            int n = Math.Min(14, 5 + SurgeCount(c) / 3);
            var front = c.Form == HazardForm.Band || c.Form == HazardForm.Cone ? SurgeAt(c, 0.6f * Out(U(t, 0, run)), 0.5f) : default;
            FxLayers.Light(o, c.Glow, Math.Min(190, SurgeReach(c) * 1.3f), 1 - U(t, 0.1f, 0.6f), front.X, front.Y, t < 0.07f ? 3 : 1);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 811);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.42f + 0.12f * Rnd(c.Seed, i, 813));
                if (u < 0 || u >= 1) continue;
                float side = Rnd(c.Seed, i, 815) < 0.5f ? -1 : 1, up = (c.Big ? 26 : 18) * 4 * u * (1 - u) * (0.6f + 0.4f * Rnd(c.Seed, i, 814));
                Wisp(o, u < 0.2f ? FxRamp.Steel : c.Ramp, x + 8 * Out(u) * Cos(way), y + 8 * Out(u) * Sin(way) + up, way + side * 110 * u, (c.Big ? 30 : 23) * (1 - 0.3f * u), side * 230 * Out(u), Math.Min(1, 2.2f * (1 - u)), u < 0.25f ? 2 : 1);
            }
            int drops = Math.Max(4, 10 - 2 * c.Count);
            for (int i = 0; i < drops; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, drops, 821);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.35f + 0.25f * Rnd(c.Seed, i, 823));
                if (u < 0 || u >= 1) continue;
                Put(o, FxShape.Dot, c.Glow, 2 + i % 2, 3, x + Cos(way) * 20 * Out(u), y + Sin(way) * 20 * Out(u) + 4 * 14 * u * (1 - u), 1 - u);
            }
            return SurgeSeconds;
        }

        // Left there: slack ends lying on the floor, stirring, gone one by one; or (Big) all of them till it falls again.
        static float StrandAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? c.Progress : SurgeAshSeconds, left = c.Big ? 1 : 1 - U(t, 0.4f, life);
            int n = Math.Min(7, 3 + SurgeCount(c, 700) / 6);
            for (int i = 0; i < n; i++)
            {
                float stays = (i + 0.5f) / n, fade = c.Big ? 0.7f + 0.3f * Sin(t * 300 + i * 70) : U(left, stays * 0.8f, stays * 0.8f + 0.2f);
                if (fade <= 0) continue;
                (float along, float across) = SurgeSpot(c.Seed, i, n, 834);
                var (x, y, way) = SurgeAt(c, along, across);
                Wisp(o, c.Ramp, x, y, way + 160 * (Rnd(c.Seed, i, 835) - 0.5f), 16 + 10 * Rnd(c.Seed, i, 836), ((i & 1) == 0 ? 1 : -1) * (130 + 50 * Rnd(c.Seed, i, 837)) + 14 * Sin(t * 150 + i * 60), 0.75f * fade, 1, true);
            }
            return life;
        }

        static bool SilkBreaks(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Strand: StrandGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Strand: life = StrandBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Strand: life = StrandAsh(c, t, o); return true;
                case BossFx.SilkLash: life = SilkLash(c, t, o); return true;
                case BossFx.SilkWhirl: life = SilkWhirl(c, t, o); return true;
                case BossFx.SilkKnot: life = SilkKnot(c, t, o); return true;
                case BossFx.SilkCell: life = SilkCell(c, t, o); return true;
                case BossFx.SilkSwing: life = SilkSwing(c, t, o); return true;
                case BossFx.SilkRush: life = SilkRush(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
