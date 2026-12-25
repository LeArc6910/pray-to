using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One gesture of the void lord's on its way, as its mark tells it (WorldView.VoidDoors.cs).
    sealed class VoidStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly VoidLordPose Blow;
        // The way he turns for it; none for one all round him.
        public readonly Game.Core.Vec2 Way;

        public VoidStroke(int cause, int beat, float shown, float lands, VoidLordPose blow, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Blow, Way) = (cause, beat, shown, lands, blow, way);
    }

    // The void lord on the beats of his attacks (Docs/BossRemake.md 4): a gesture for each thing he sends through his
    // doors, and the doors themselves, a violet pair and a frost one.
    static partial class VoidLordArt
    {
        // Longest he stays stooped over a blow before he gathers himself for the next.
        const float StaysDown = 0.32f;

        // A beat's name without the way through at its end (in2, out2).
        public static string WayOf(string beat) => beat.Length > 0 && char.IsDigit(beat[beat.Length - 1]) ? beat.Substring(0, beat.Length - 1) : beat;

        public static VoidLordPose BlowOfBeat(string attack, string beat) => WayOf(beat) switch
        {
            "in" => attack == "grasp" ? VoidLordPose.Grasp : VoidLordPose.Cast,
            "both" or "spit" => VoidLordPose.Smite,
            // His fist shut on the whole floor, or on the two sides of it he folds together.
            "drink" or "fold" or "well" => VoidLordPose.Crush,
            // Half of the room struck out of its place.
            "half" => VoidLordPose.Crush,
            "hoop" => VoidLordPose.Burst,
            "all" => attack == "black_holes" ? VoidLordPose.Burst : VoidLordPose.Starfall,
            "star" => VoidLordPose.Starfall,
            // Gone through, and struck from where he is not.
            "behind" => VoidLordPose.Grasp,
            "road" => attack == "gravity_share" ? VoidLordPose.Crush : attack == "blink" ? VoidLordPose.Blink : VoidLordPose.Cast,
            "trail" => VoidLordPose.Cast,
            "retrace" => VoidLordPose.Crush,
            _ => VoidLordPose.Cast,
        };

        // What only comes out again of what he sent in: his hand was in the first.
        public static bool RunsOn(string attack, string beat) => WayOf(beat) == "out" && attack != "blink";

        // His pose for the strokes (in the order they land), or false when none has him.
        public static bool StrokeFrame(IReadOnlyList<VoidStroke> strokes, float now, out VoidLordPose pose, out int frame, out VoidStroke stroke)
        {
            VoidStroke last = null, next = null;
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
            (pose, frame, stroke) = (VoidLordPose.Idle, 0, null);
            return false;
        }

        // ---- The doors. ----

        // What a door is doing: standing, drinking what he sends, letting it out.
        public const int DoorRests = 0, DoorDrinks = 1, DoorSpills = 2;
        public const int DoorFrames = 4;
        const int DoorUnder = 6;

        // The one he stands in is taller than he is; the others come to his chest.
        static (int Wide, int Tall, int Head) DoorSize(bool his) => his ? (54, 78, 12) : (34, 48, 10);

        // How far up the picture its foot is (a share of its height).
        public static float DoorPivot(bool his)
        {
            var (_, tall, head) = DoorSize(his);
            return DoorUnder / (float)(tall + head + DoorUnder);
        }

        static readonly Rgba DoorInk = new Rgba(12, 8, 22);
        static readonly Rgba DoorDeep = new Rgba(8, 4, 20);
        // The jambs are neither violet nor blue, so that the only colour at a door is what it is doing: ink, dark, main,
        // light.
        static readonly Rgba[] Jamb = { new Rgba(30, 26, 40), new Rgba(70, 66, 84), new Rgba(122, 118, 136), new Rgba(196, 194, 208) };
        // Dark, main, light, pale: what goes in, and what comes out.
        static readonly Rgba[][] DoorLight =
        {
            new[] { new Rgba(50, 18, 96), new Rgba(118, 54, 206), new Rgba(186, 128, 252), new Rgba(240, 220, 255) },
            new[] { new Rgba(16, 58, 104), new Rgba(40, 140, 204), new Rgba(118, 218, 250), new Rgba(224, 252, 255) },
        };
        static readonly Rgba[] Gold = { new Rgba(84, 46, 16), new Rgba(232, 170, 58), new Rgba(255, 238, 168) };
        static readonly Rgba[] Silver = { new Rgba(44, 52, 66), new Rgba(168, 184, 200), new Rgba(246, 252, 255) };

        // One of a pair's doors: a square frame of black iron with nothing behind it. The first pair has a flat lintel and
        // one gold stud, the second a gable and two silver ones, so that the pairs are told apart by their outline. Standing
        // it holds a night with stars in it; drinking, squares of violet shrink away into it one within the other; letting
        // out, squares of ice grow out of it to its edges, and its light lies in a square on the floor before it.
        public static PixelImage Door(int turn, int pair, int side, bool his)
        {
            var (wide, tall, head) = DoorSize(his);
            var stud = pair == 0 ? Gold : Silver;
            var image = new PixelImage(wide, tall + head + DoorUnder);
            int thick = his ? 6 : 5, foot = head + tall;
            float cx = (wide - 1) / 2f;
            var glow = side == DoorRests ? null : DoorLight[side - 1];
            // The sill's light on the floor, wider the farther from it.
            if (glow != null)
                for (int y = foot - 1; y < image.Height; y++)
                    for (int x = 0; x < wide; x++)
                        if (Math.Abs(x - cx) < wide / 2f - 5 + (y - foot) && ((x + y & 1) == 0 || y < foot + 2)) image[x, y] = glow[2].WithAlpha(170);
            // What is in it.
            int left = thick, right = wide - 1 - thick, top = head + thick, bottom = foot - 1;
            float my = (top + bottom) / 2f, hx = (right - left + 1) / 2f, hy = (bottom - top + 1) / 2f;
            for (int y = top; y <= bottom; y++)
                for (int x = left; x <= right; x++)
                {
                    // How far from the middle, by squares: 0 there, 1 at the frame.
                    float d = Math.Max(Math.Abs(x - cx) / hx, Math.Abs(y - my) / hy);
                    Rgba c;
                    if (glow == null)
                    {
                        float star = PixelNoise.Value(x, y, 61 + pair);
                        c = star > 0.975f && PixelNoise.Value(x, y, 70 + turn) > 0.3f ? Jamb[3] : star > 0.955f ? DoorLight[0][1] : d > 0.86f ? DoorLight[0][0] : DoorDeep;
                    }
                    else
                    {
                        // Three squares at once, going in as the frames go by, or coming out.
                        double wave = SkillFx.Frac((float)(3 * Math.Pow(d, 0.7) + (side == DoorDrinks ? 1 : -1) * turn / (double)DoorFrames + 4));
                        c = wave < 0.22 ? glow[3] : wave < 0.5 ? glow[2] : wave < 0.72 ? glow[1] : glow[0];
                        // The heart of it black where things go, white where they come from.
                        if (d < 0.2f) c = side == DoorDrinks ? DoorDeep : glow[3];
                        else if (side == DoorDrinks && d < 0.45f) c = c.Mix(DoorDeep, 0.45f);
                    }
                    image[x, y] = c;
                }
            // The frame, lit from its upper left; a block at each corner stands out of it.
            for (int y = head; y < foot; y++)
                for (int x = 0; x < wide; x++)
                {
                    int edge = Math.Min(Math.Min(x, wide - 1 - x), y - head);
                    if (edge >= thick) continue;
                    if (x == 0 || x == wide - 1) { if (y - head > 9 && y < foot - 7) continue; }
                    bool rim = edge == 0 || x == 1 && y - head > 9 && y < foot - 7 || x == wide - 2 && y - head > 9 && y < foot - 7;
                    bool lintel = y - head < thick && x >= thick && x <= wide - 1 - thick;
                    var c = rim ? DoorInk : edge == thick - 1 ? (glow != null ? glow[2] : Jamb[0]) : lintel ? (y - head <= 2 ? Jamb[3] : Jamb[2]) : x < wide / 2 ? (edge <= 2 ? Jamb[3] : Jamb[2]) : edge <= 2 ? Jamb[1] : Jamb[2];
                    // Joints in the iron.
                    if (!rim && edge < thick - 1 && !lintel && (y - head) % 13 == 12) c = Jamb[0];
                    if (!rim && lintel && edge < thick - 1 && (x + 3) % 14 == 0) c = Jamb[0];
                    image[x, y] = c;
                }
            // Its head: a slab laid across, or a gable.
            int half = wide / 2;
            for (int y = 0; y < head; y++)
                for (int x = 0; x < wide; x++)
                {
                    float off = Math.Abs(x - cx), up = head - 1 - y;
                    float reach = pair == 0 ? (up < 4 ? half : -1) : half - up * half / (float)head;
                    if (off > reach) continue;
                    bool rim = off > reach - 1.5f || pair == 0 && up == 3 || up == 0;
                    image[x, y] = rim ? DoorInk : x < cx - 2 ? Jamb[3] : x < cx + 6 ? Jamb[2] : Jamb[1];
                }
            int studs = pair + 1, size = his ? 6 : 5, at = pair == 0 ? head - 6 : head - 5;
            for (int k = 0; k < studs; k++)
            {
                int from = (int)Math.Round(cx - studs * (size + 1) / 2f + k * (size + 1)) + (pair == 0 ? 1 : 0);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        if (image.Inside(from + x, at + y)) image[from + x, at + y] = x == 0 || y == 0 || x == size - 1 || y == size - 1 ? stud[0] : x + y <= size - 2 ? stud[2] : stud[1];
            }
            return image;
        }

        // ---- Half of him, out of a door. ----

        // How high over the floor a door cuts him seen from before or behind (his hem never comes out of it).
        const int CutAt = 25;

        // He never walks: the half of him that has come out of the door, a line of its light where it cuts him. From the
        // side it cuts him down his middle and what is behind it is still in there; from before or behind it cuts his hem.
        public static PixelImage Draw(BossView view, VoidLordPose pose, int frame, int phase, bool halfOut)
        {
            var image = Draw(view, pose, frame, phase);
            if (!halfOut) return image;
            var cut = new PixelImage(Width, Height);
            bool side = view == BossView.Side;
            // The back of him goes, all but what he throws up high; at a slant both go a little.
            float back = side ? Width / 2f - 5 : view == BossView.FrontSide || view == BossView.BackSide ? Width / 2f - 15 : -1;
            int under = Height - Floor - (side ? 7 : CutAt);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0) continue;
                    // The edge is the door's: straight, with a step in it now and then as squares of him come through.
                    int step = (int)(3 * PixelNoise.Value(x >> 2, frame, 41)), stepped = (int)(3 * PixelNoise.Value(y >> 2, frame, 43));
                    float left = under + step - y, clear = back < 0 ? 99 : x - back - stepped;
                    float d = Math.Min(left, clear);
                    if (d < 0) continue;
                    cut[x, y] = d < 1 ? FrostHot : d < 2 ? Frost : d < 4 ? c.Mix(Frost, 0.5f) : c;
                }
            return cut;
        }
    }
}
