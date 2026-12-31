using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One gesture of the crown wraith's on its way, as its mark tells it (WorldView.WanderingCrown.cs).
    sealed class WraithStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly CrownWraithPose Blow;
        // The way it turns for it; none when the blow is the crown's.
        public Game.Core.Vec2 Way;

        public WraithStroke(int cause, int beat, float shown, float lands, CrownWraithPose blow, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Blow, Way) = (cause, beat, shown, lands, blow, way);
    }

    // The crown wraith on the beats of its attacks (Docs/BossRemake.md 4): a gesture for each thing it has its crown do,
    // and the crown itself, off its head for good: turning in the air, burning as it is about something, grown wide and
    // set down on the floor, or sunk in it with only its points showing.
    static partial class CrownWraithArt
    {
        // Longest it stays bent over a blow before it gathers itself for the next.
        const float StaysDown = 0.3f;

        // A beat's name without the run further on at its end (claw2).
        public static string WayOf(string beat) => beat.Length > 0 && char.IsDigit(beat[beat.Length - 1]) ? beat.Substring(0, beat.Length - 1) : beat;

        public static CrownWraithPose BlowOfBeat(string beat) => WayOf(beat) switch
        {
            "claw" => CrownWraithPose.Rake,
            // It never runs itself: it waves a couple through each other, or throws an arm out for them.
            "bend" or "drag" or "cut" or "back" or "fore" => CrownWraithPose.Hurl,
            "seat" or "swap" or "waltz" => CrownWraithPose.Flare,
            "brand" => CrownWraithPose.Brand,
            "meet" or "close" or "hold" or "eye" => CrownWraithPose.Smite,
            _ => CrownWraithPose.Call,
        };

        // What only follows from a blow, or is another's: its hand was in the first.
        public static bool RunsOn(string beat) => WayOf(beat) is "fork" or "twig" or "image" or "toe" or "core" or "rim";

        // Its pose for the strokes (in the order they land), or false when none has it.
        public static bool StrokeFrame(IReadOnlyList<WraithStroke> strokes, float now, out CrownWraithPose pose, out int frame, out WraithStroke stroke)
        {
            WraithStroke last = null, next = null;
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
                int strike = Math.Max(1, StrikeFrame(next.Blow));
                float swing = Math.Min(strike * FrameSeconds(next.Blow, 0), 0.5f * (next.Lands - from));
                if (now >= next.Lands - swing)
                {
                    (pose, stroke) = (next.Blow, next);
                    frame = Math.Clamp((int)((now - next.Lands + swing) / swing * strike), 0, strike - 1);
                    return true;
                }
                if (now >= from)
                {
                    (pose, stroke) = (WindUpOf(next.Blow), next);
                    int count = FramesOf(pose);
                    frame = Math.Clamp((int)((now - from) / (next.Lands - swing - from) * count), 0, count - 1);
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
                    (pose, frame, stroke) = (last.Blow, f, last);
                    return true;
                }
            }
            (pose, frame, stroke) = (CrownWraithPose.Idle, 0, null);
            return false;
        }

        // ---- The crown. ----

        public const int CrownFrames = 6;
        const int LooseWide = 46, LooseTall = 44, LooseUnder = 7;
        // How far up the picture its foot is (a share of its height).
        public static float CrownPivot => LooseUnder / (float)LooseTall;
        const int Points = 8;

        static readonly Rgba CrownInk = new Rgba(38, 20, 6);
        static readonly Rgba CrownPit = new Rgba(20, 22, 34);
        static readonly Rgba[] SeaGem = { new Rgba(14, 84, 86), new Rgba(60, 206, 184), new Rgba(214, 255, 240) };

        // One point of it: a tapering tine from its foot up, a bead on its tip. Lit from the upper left; the far ones darker.
        static void Tine(PixelImage image, float x, float y, float high, float lean, float half, float light, bool hot)
        {
            int rows = Math.Max(3, R(high));
            for (int k = 0; k <= rows; k++)
            {
                float u = k / (float)rows, wide = half * (1 - u * 0.86f), cx = x + lean * u * u;
                int py = R(y - k), from = R(cx - wide), to = R(cx + wide);
                for (int px = from - 1; px <= to + 1; px++)
                {
                    if (!image.Inside(px, py)) continue;
                    if (px < from || px > to) { image[px, py] = CrownInk; continue; }
                    float side = to == from ? 0.5f : (px - from) / (float)(to - from);
                    var c = Along(CrownGold, light + 0.42f * (1 - side) + 0.16f * u - 0.12f);
                    if (!hot && PixelNoise.Hash(px, py, 131) % 9 == 0) c = c.Mix(CrownRust, 0.6f);
                    image[px, py] = c;
                }
            }
            int tx = R(x + lean), ty = R(y - high) - 1;
            foreach (var (ox, oy) in new[] { (0, 0), (1, 0), (0, -1), (1, -1), (-1, 0), (2, 0), (0, 1), (1, 1), (-1, -1), (2, -1), (0, -2), (1, -2) })
                if (image.Inside(tx + ox, ty + oy))
                    image[tx + ox, ty + oy] = ox < 0 || ox > 1 || oy > 0 || oy < -1 ? CrownInk : ox == 0 && oy == -1 ? EyeHot : hot ? BoltCore : Along(CrownGold, 0.8f);
        }

        // Only the loose crown's stones, the first `count` of them burning blue (over the crown, on the same picture).
        public static PixelImage BlueStones(int turn, int count)
        {
            var image = new PixelImage(LooseWide, LooseTall);
            const float cx = (LooseWide - 1) / 2f, rx = 13.5f, ry = 4.6f, band = 8, foot = LooseTall - LooseUnder - 1 - ry;
            for (int k = 0; k < Points && k / 2 < count; k += 2)
            {
                double a = 360f / Points * (k + turn / (float)CrownFrames) * Math.PI / 180;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                if (s < -0.1f) continue;
                int gx = R(cx + rx * 0.96f * c), gy = R(foot - band * 0.45f + ry * s);
                for (int oy = -4; oy <= 3; oy++)
                    for (int ox = -3; ox <= 3; ox++)
                    {
                        int far = Math.Abs(ox) + Math.Abs(oy);
                        if (far > 4 || !image.Inside(gx + ox, gy + oy)) continue;
                        image[gx + ox, gy + oy] = far == 0 ? Rgba.White : far < 3 ? new Rgba(120, 220, 255) : far == 3 ? new Rgba(38, 104, 178) : new Rgba(10, 18, 34);
                    }
            }
            return image;
        }

        // It standing in the air (its foot on the pivot), turned a step of CrownFrames of the way from point to point. Lit,
        // it burns: light round it and small lightning off its points. Sunk, only its points stand out of the floor, a
        // ring of sea light round them.
        public static PixelImage Loose(int turn, bool lit, bool sunk = false)
        {
            var image = new PixelImage(LooseWide, LooseTall);
            const float cx = (LooseWide - 1) / 2f, rx = 13.5f, ry = 4.6f, band = 8;
            const float foot = LooseTall - LooseUnder - 1 - ry;
            float Turn(int k) => 360f / Points * (k + turn / (float)CrownFrames);
            void Side(bool near)
            {
                for (int k = 0; k < Points; k++)
                {
                    double a = Turn(k) * Math.PI / 180;
                    float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                    if (s >= 0 != near) continue;
                    Tine(image, cx + rx * c, foot - band + ry * s, (k & 1) == 0 ? 13 : 8, 3.4f * c, (k & 1) == 0 ? 2.7f : 2.1f, near ? 0.42f : 0.12f, lit);
                }
            }
            Side(false);
            // The band: the far inside dark, the near side gold with a sea stone under every other point.
            for (int y = 0; y < LooseTall; y++)
                for (int x = 0; x < LooseWide; x++)
                {
                    float dx = (x - cx) / rx;
                    if (Math.Abs(dx) > 1.06f) continue;
                    float arc = ry * MathF.Sqrt(Math.Max(0, 1 - dx * dx)), top = foot - band;
                    if (y >= top - arc && y < top + arc) image[x, y] = lit ? CrownPit.Mix(BoltCore, 0.35f) : CrownPit;
                    if (y < top + arc - 0.5f || y > foot + arc + 0.5f) continue;
                    bool edge = Math.Abs(dx) > 0.97f || y > foot + arc - 0.6f;
                    float up = (y - top - arc) / band;
                    var gold = Along(CrownGold, 0.62f - 0.4f * dx - (up > 0.35f && up < 0.75f ? 0.26f : 0) + (up < 0.16f ? 0.2f : 0));
                    if (!lit && PixelNoise.Hash(x, y, 133) % 7 == 0) gold = gold.Mix(CrownRust, 0.55f);
                    image[x, y] = edge ? CrownInk : gold;
                }
            for (int k = 0; k < Points; k += 2)
            {
                double a = Turn(k) * Math.PI / 180;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                if (s < 0.2f) continue;
                int gx = R(cx + rx * 0.96f * c), gy = R(foot - band * 0.45f + ry * s);
                for (int oy = -2; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                        if (image.Inside(gx + ox, gy + oy))
                            image[gx + ox, gy + oy] = ox == 0 && oy == -1 ? SeaGem[2] : oy == -2 || oy == 1 ? CrownInk : lit ? SeaGem[2] : ox < 0 ? SeaGem[1] : SeaGem[0];
            }
            Side(true);
            if (sunk)
            {
                int floor = R(foot - band - 1);
                for (int y = 0; y < LooseTall; y++)
                    for (int x = 0; x < LooseWide; x++)
                    {
                        float dx = (x - cx) / (rx + 5), dy = (y - floor) / (ry + 4f), d = dx * dx + dy * dy;
                        bool ring = d <= 1.05f && d > 0.72f && ((x + y + turn) % 3 != 0);
                        if (y > floor + ry * MathF.Sqrt(Math.Max(0, 1 - (x - cx) * (x - cx) / (rx * rx)))) image[x, y] = default;
                        if (ring && image[x, y].A == 0) image[x, y] = SeaGem[(x + turn) % 4 == 0 ? 2 : 1].WithAlpha(210);
                        else if (d <= 0.72f && image[x, y].A == 0) image[x, y] = CrownPit.WithAlpha(150);
                    }
            }
            // Gold light on the empty pixels round it.
            var edgeOf = new List<(int X, int Y, bool Far)>();
            for (int y = 0; y < LooseTall; y++)
                for (int x = 0; x < LooseWide; x++)
                {
                    if (image[x, y].A != 0) continue;
                    bool near = false, far = false;
                    foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        near |= image.Inside(x + ox, y + oy) && image[x + ox, y + oy].A == 255;
                        far |= image.Inside(x + ox * 2, y + oy * 2) && image[x + ox * 2, y + oy * 2].A == 255;
                    }
                    if (near || lit && far) edgeOf.Add((x, y, !near));
                }
            foreach (var (x, y, far) in edgeOf) image[x, y] = CrownShine.WithAlpha(far ? 90 : lit ? 200 : 110);
            if (lit)
                for (int i = 0; i < 4; i++)
                {
                    float x = cx + (PixelNoise.Value(i, turn, 134) - 0.5f) * 2 * (rx + 4);
                    Zigzag(image, x, foot - band - 11, -90 + (x - cx) * 3 + (PixelNoise.Value(i, turn, 135) - 0.5f) * 70, 5 + 5 * PixelNoise.Value(i, turn, 136), i * 19 + turn * 7, i == 0);
                }
            return image;
        }

        // ---- Grown wide and set down: a wall of its points round the one safe place, seen from above. ----

        const int SeatOver = 20;
        public static int SeatSide(int radius) => 2 * radius + 2 * SeatOver;

        // Radius in pixels: the inside of it, all of it clear floor. The middle of the picture is the middle of it.
        public static PixelImage Seat(int radius, int turn)
        {
            int side = SeatSide(radius);
            var image = new PixelImage(side, side);
            float middle = (side - 1) / 2f, outer = radius + 6;
            int count = Math.Max(10, R(radius * 6.28f / 17));
            float Turn(int k) => 360f / count * (k + turn / (float)CrownFrames);
            void Side(bool near)
            {
                for (int k = 0; k < count; k++)
                {
                    double a = Turn(k) * Math.PI / 180;
                    float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                    if (s >= 0 != near) continue;
                    // The near ones lean out and down so as not to stand over the floor inside.
                    if (near) Tine(image, middle + (radius + 3) * c, middle + (radius + 3) * s + 5, 7, 4 * c, 3, 0.45f, true);
                    else Tine(image, middle + (radius + 3) * c, middle + (radius + 3) * s, (k & 1) == 0 ? 16 : 11, 6 * c, 3.2f, 0.3f, true);
                }
            }
            Side(false);
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float dx = x - middle, dy = y - middle, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < radius || d > outer) continue;
                    bool edge = d < radius + 1 || d > outer - 1;
                    float lit = -(dx + dy) * 0.7071f / d, across = (d - radius) / 6;
                    image[x, y] = edge ? CrownInk : Along(CrownGold, 0.55f + 0.3f * lit + (across > 0.35f && across < 0.7f ? -0.2f : 0.08f));
                }
            for (int k = 0; k < count; k += 2)
            {
                double a = Turn(k) * Math.PI / 180;
                int gx = R(middle + (radius + 3) * (float)Math.Cos(a)), gy = R(middle + (radius + 3) * (float)Math.Sin(a));
                for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                        if (image.Inside(gx + ox, gy + oy)) image[gx + ox, gy + oy] = ox == 0 && oy == 0 ? SeaGem[2] : SeaGem[ox + oy < 0 ? 1 : 0];
            }
            Side(true);
            return image;
        }
    }
}
