using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One blow of the cave warden's on its way, as its mark tells it (WorldView.Warden.Pillars.cs).
    sealed class WardenStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly WardenPose Blow;
        // The way it turns for it; none for a blow round itself.
        public readonly Game.Core.Vec2 Way;

        public WardenStroke(int cause, int beat, float shown, float lands, WardenPose blow, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Blow, Way) = (cause, beat, shown, lands, blow, way);
    }

    // The cave warden on the beats of its attacks (Docs/Bosses.md 동굴 수호자): the whole body wound up again for each blow
    // it makes itself, and the temple's pillars it raises and topples.
    static partial class WardenArt
    {
        // Longest it stays down where it struck before it winds up for the next.
        const float StaysDown = 0.3f;

        // Its blow for a beat; null for what comes of itself (a foot kicking up, the next one on its way).
        public static WardenPose? BlowOfBeat(string attack, string beat)
        {
            bool Is(string name) => beat.StartsWith(name, StringComparison.Ordinal);
            if (attack == "charge" || Is("butt") || Is("pair") || Is("fall_key")) return null;
            // A pillar driven up out of the floor: punched loose of it, thrown up, or shaken up by both fists.
            if (Is("rise"))
                return (attack, beat) switch
                {
                    ("slam", _) or ("shockwave", _) => WardenPose.Slam,
                    ("rock_trail", _) => WardenPose.Gouge,
                    ("meteor", _) or ("rockfall", "rise_a") => WardenPose.Uppercut,
                    ("core_burst", _) => WardenPose.Burst,
                    _ => WardenPose.Punch,
                };
            // Its arms round one that stands or lies, and its weight behind it.
            if (Is("fall") || Is("onto") || Is("next") || Is("you") || Is("roll")) return WardenPose.Shove;
            if (Is("drag")) return WardenPose.Haul;
            if (Is("flip")) return WardenPose.Uppercut;
            if (Is("arm") || Is("swing")) return WardenPose.Sweep;
            // The floor shaken under them: a foot for its own surroundings, both fists for the whole hall, its core for the last.
            if (Is("shatter")) return attack == "core_burst" ? WardenPose.Burst : WardenPose.Pound;
            if (Is("stomp")) return attack == "shockwave" ? WardenPose.Pound : WardenPose.Stomp;
            return null;
        }

        // One blow that runs on by itself after it has begun: the line goes over, the pillar rolls on.
        public static bool RunsOn(string beat) => beat == "next" || beat.StartsWith("roll", StringComparison.Ordinal);

        // Its pose for the strokes (in the order they land; with the blow it comes out of, WardenArt.Motion.cs), or false when
        // none has it.
        public static bool StrokePose(IReadOnlyList<WardenStroke> strokes, float now, out int what, out int frame, out WardenStroke stroke)
        {
            WardenStroke last = null, next = null;
            foreach (var one in strokes)
            {
                if (one.Lands <= now) last = one;
                else
                {
                    next = one;
                    break;
                }
            }
            if (next != null)
            {
                float from = last == null ? next.Shown : Math.Max(next.Shown, last.Lands + Math.Min(StaysDown, 0.4f * (next.Lands - last.Lands)));
                int strike = StrikeFrame(next.Blow);
                float swing = Math.Min(strike * FrameSeconds(next.Blow, 0), 0.5f * (next.Lands - from));
                if (now >= next.Lands - swing)
                {
                    (what, stroke) = ((int)next.Blow, next);
                    frame = Math.Clamp((int)((now - next.Lands + swing) / swing * strike), 0, strike - 1);
                    return true;
                }
                if (now >= from)
                {
                    stroke = next;
                    var windUp = WindUpOf(next.Blow);
                    frame = WindFrame(windUp, (now - from) / (next.Lands - swing - from), now);
                    // Hauled straight up out of the last one while its fists are still down.
                    what = Linked(windUp, frame, last != null && from <= last.Lands + HeldSeconds(last.Blow) ? last.Blow : (WardenPose?)null);
                    return true;
                }
            }
            if (last != null)
            {
                float left = now - last.Lands;
                for (int f = StrikeFrame(last.Blow); f < FramesOf(last.Blow); f++)
                {
                    left -= FrameSeconds(last.Blow, f);
                    if (left >= 0) continue;
                    (what, frame, stroke) = ((int)last.Blow, f, last);
                    return true;
                }
            }
            (what, frame, stroke) = ((int)WardenPose.Idle, 0, null);
            return false;
        }

        // ---- The pillars ----

        // Ways one falls, steps from upright to lying, steps of a whole turn on its side, and its drums from foot to head.
        public const int ColumnWays = 48, ColumnLeans = 12, ColumnTurns = 16, ColumnDrums = 5;
        const float ColumnRadius = 13, DrumHigh = 21;
        // Its length lying, in pixels.
        public const float ColumnLies = ColumnDrums * DrumHigh;

        static readonly Rgba ColumnInk = new Rgba(15, 9, 5), ColumnDeep = new Rgba(46, 41, 41), ColumnDark = new Rgba(74, 68, 65), ColumnShade = new Rgba(104, 98, 90),
            ColumnMain = new Rgba(136, 130, 118), ColumnLight = new Rgba(168, 162, 147), ColumnPale = new Rgba(198, 193, 176), ColumnWorn = new Rgba(222, 218, 202),
            ColumnMossDark = new Rgba(36, 90, 31), ColumnMossLight = new Rgba(101, 124, 82), ColumnHot = new Rgba(241, 144, 46), ColumnHotter = new Rgba(252, 208, 110);
        static readonly Rgba[] ColumnTones = { ColumnDeep, ColumnDark, ColumnShade, ColumnMain, ColumnLight, ColumnPale };

        // How the picture is laid round the foot (a loose drum: round its middle): its size, and where that point is, from
        // the left and from the bottom.
        public static (int Width, int Height, int X, int Y) ColumnBox(int way, int lean, int drums)
        {
            float a = way * 2 * MathF.PI / ColumnWays, phi = lean * MathF.PI / 2 / ColumnLeans, length = drums * DrumHigh, floor = Foreshort(phi).Floor;
            float ax = length * MathF.Sin(phi) * MathF.Cos(a), ay = length * (MathF.Sin(phi) * MathF.Sin(a) * floor + MathF.Cos(phi) * Foreshort(phi).High);
            const int Edge = (int)ColumnRadius + 5;
            int left = Edge + (int)MathF.Ceiling(Math.Max(0, -ax)), right = Edge + (int)MathF.Ceiling(Math.Max(0, ax)), down = Edge + (int)MathF.Ceiling(Math.Max(0, -ay)), up = Edge + (int)MathF.Ceiling(Math.Max(0, ay));
            return (left + right + 1, down + up + 1, left, down);
        }

        // How far the floor and what is high on it are drawn up the screen: a standing one is seen well from the side, a
        // lying one along the floor's own measure.
        static (float Floor, float High) Foreshort(float phi) => (0.48f + 0.52f * MathF.Sin(phi), 0.9f - 0.2f * MathF.Sin(phi));

        // A pillar of the old temple: fluted drums set one on another, mossy, broken off at the head, with the warden's
        // amber in the seams (hot 0 to 2). way: the way it falls (ColumnWays round), lean: how far over (0 upright to
        // ColumnLeans lying), turn: how far it has rolled on its side, up: how much of it is out of the floor (of 4),
        // drums: how many drums long, from: the first of them.
        public static PixelImage Column(int way, int lean, int turn = 0, int hot = 0, int up = 4, int drums = ColumnDrums, int from = 0)
        {
            var (width, height, footX, footY) = ColumnBox(way, lean, drums);
            var image = new PixelImage(width, height);
            float a = way * 2 * MathF.PI / ColumnWays, phi = lean * MathF.PI / 2 / ColumnLeans, length = drums * DrumHigh, spin = turn * 2 * MathF.PI / ColumnTurns;
            var (floor, high) = Foreshort(phi);
            float sin = MathF.Sin(phi), cos = MathF.Cos(phi), ca = MathF.Cos(a), sa = MathF.Sin(a);
            // Its axis, and two ways square to it: along the floor, and up out of it.
            (float X, float Y, float Z) axis = (sin * ca, sin * sa, cos), side = (-sa, ca, 0), over = (-cos * ca, -cos * sa, sin);
            // Which way each point of the picture is looked along: nearer is down the floor and up off it.
            (float X, float Y, float Z) look = (0, -high, floor);
            float norm = MathF.Sqrt(look.Y * look.Y + look.Z * look.Z);
            look = (0, look.Y / norm, look.Z / norm);
            static float Dot((float X, float Y, float Z) p, (float X, float Y, float Z) q) => p.X * q.X + p.Y * q.Y + p.Z * q.Z;
            float la = Dot(look, axis), ls = Dot(look, side), lo = Dot(look, over);
            float sunk = (4 - up) / 4f * length, lie = ColumnRadius * 0.45f * sin;
            var solid = new bool[width, height];
            for (int py = 0; py < height; py++)
                for (int px = 0; px < width; px++)
                {
                    // Any point the pixel shows; the pillar's foot is at the foot of the picture.
                    (float X, float Y, float Z) at = (px - footX, 0, ((height - 1 - py) - footY) / high - lie + sunk * cos);
                    float pa = Dot(at, axis), ps = Dot(at, side), po = Dot(at, over), best = float.MinValue;
                    int cap = 0;
                    float qa = 0, qs = 0, qo = 0;
                    float A = ls * ls + lo * lo, B = ps * ls + po * lo, C = ps * ps + po * po - ColumnRadius * ColumnRadius;
                    if (A > 1e-5f && B * B - A * C >= 0)
                    {
                        float t = (-B + MathF.Sqrt(B * B - A * C)) / A, h = pa + t * la;
                        if (h >= 0 && h <= length) (best, qa, qs, qo) = (t, h, ps + t * ls, po + t * lo);
                    }
                    if (Math.Abs(la) > 1e-5f)
                        for (int end = 0; end < 2; end++)
                        {
                            float t = ((end == 0 ? 0 : length) - pa) / la, s = ps + t * ls, o = po + t * lo;
                            // The head is broken: its edge is not even.
                            float worn = end == 1 ? ColumnRadius - 1.6f * PixelNoise.Value((int)(MathF.Atan2(o, s) * 3 + 20), from + drums, 811) : ColumnRadius - 0.6f;
                            if (s * s + o * o > worn * worn || t <= best) continue;
                            (best, qa, qs, qo, cap) = (t, end == 0 ? 0 : length, s, o, end + 1);
                        }
                    if (best == float.MinValue) continue;
                    // Still in the floor.
                    if (up < 4 && at.Z + best * look.Z - sunk * cos < -1) continue;
                    solid[px, py] = true;
                    float around = MathF.Atan2(qo, qs) + spin, radius = MathF.Sqrt(qs * qs + qo * qo);
                    Rgba c;
                    if (cap != 0)
                    {
                        // The broken face: pale stone, rough, darker to its rim, a ring where the drums were pinned.
                        float rough = PixelNoise.Value((int)(qs * 0.5f + 40), (int)(qo * 0.5f + 40), 821);
                        int tone = (cap == 2 ? 4 : 3) + (rough > 0.62f ? 1 : rough < 0.25f ? -1 : 0) - (radius > ColumnRadius - 2.5f ? 1 : 0);
                        c = tone >= 5 && cap == 2 && rough > 0.8f ? ColumnWorn : ColumnTones[Math.Clamp(tone, 1, 5)];
                        if (radius < 3) c = hot > 0 ? ColumnHot : ColumnDark;
                    }
                    else
                    {
                        // Lit from up on the left.
                        float ns = qs / ColumnRadius, no = qo / ColumnRadius;
                        float nx = side.X * ns + over.X * no, ny = side.Y * ns + over.Y * no, nz = side.Z * ns + over.Z * no;
                        float light = -0.55f * nx + 0.2f * ny + 0.68f * nz + 0.12f * -ny;
                        int drum = (int)Math.Clamp(qa / DrumHigh, 0, drums - 1) + from;
                        float inDrum = qa - (drum - from) * DrumHigh, flute = (around / (2 * MathF.PI) * 11 + drum * 0.12f) % 1;
                        if (flute < 0) flute += 1;
                        float tone = 2.55f + 2.3f * light + (flute < 0.34f ? -1.6f : flute > 0.8f ? 0.7f : 0);
                        int cell = (int)MathF.Floor((around / (2 * MathF.PI) % 1 + 1) % 1 * 10);
                        float stain = PixelNoise.Value(cell, (int)(qa / 5) + from * 3, 831);
                        if (stain > 0.8f) tone -= 0.8f;
                        c = ColumnTones[Math.Clamp((int)MathF.Round(tone), 0, 5)];
                        // Moss from the foot up, thick on the lower drums, hanging off the seams.
                        float moss = PixelNoise.Value(cell, drum, 841) - 0.11f * drum;
                        if (moss > 0.22f && inDrum > DrumHigh - 2 - 11 * moss * PixelNoise.Value((int)(around * 7 + 90), drum, 843)) c = tone > 3.2f ? ColumnMossLight : tone > 1.6f ? Moss : ColumnMossDark;
                        // The seam between two drums, with its amber.
                        if (inDrum < 1.1f && drum > from) c = hot > 0 && PixelNoise.Value(cell, drum, 851) < 0.35f + 0.3f * hot ? hot > 1 ? ColumnHotter : ColumnHot : ColumnDark;
                        else if (inDrum < 2.1f && drum > from && tone > 2) c = ColumnTones[Math.Clamp((int)MathF.Round(tone) + 1, 0, 5)];
                    }
                    image[px, py] = c;
                }
            // An outline inside its edge, as the warden's own.
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (!solid[x, y]) continue;
                    bool Open(int ox, int oy) => ox < 0 || oy < 0 || ox >= width || oy >= height || !solid[ox, oy];
                    if (Open(x - 1, y) || Open(x + 1, y) || Open(x, y - 1) || Open(x, y + 1)) image[x, y] = ColumnInk;
                }
            return image;
        }
    }
}
