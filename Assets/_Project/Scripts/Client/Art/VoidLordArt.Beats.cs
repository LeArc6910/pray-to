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
            "in" => attack == "grasp" || attack == "event_collapse" ? VoidLordPose.Grasp : VoidLordPose.Cast,
            "close" => VoidLordPose.Grasp,
            "both" or "spit" => VoidLordPose.Smite,
            // His fist shut on the whole floor.
            "drink" => VoidLordPose.Crush,
            "ring" or "wide" or "hoop" => VoidLordPose.Burst,
            "core" => VoidLordPose.Crush,
            "all" => VoidLordPose.Starfall,
            "road" => attack == "gravity_share" ? VoidLordPose.Crush : VoidLordPose.Cast,
            // Thrown straight out of a door, with nothing sent into the other before it.
            "out" => attack == "star_fall" ? VoidLordPose.Starfall : VoidLordPose.Cast,
            _ => VoidLordPose.Cast,
        };

        // What only comes out again of what he sent in: his hand was in the first.
        public static bool RunsOn(string attack, string beat) => WayOf(beat) == "out" && attack != "star_fall" && attack != "blink";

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

        public const int DoorFrames = 4;
        const int DoorWide = 38, DoorTall = 52, DoorUnder = 5;
        // How far up the picture its foot is (a share of its height).
        public static float DoorPivot => DoorUnder / (float)DoorTall;

        static readonly Rgba GemLight = new Rgba(255, 246, 204);
        static readonly Rgba GemMain = new Rgba(255, 206, 92);
        static readonly Rgba GemInk = new Rgba(70, 34, 20);
        static readonly Rgba DoorInk = new Rgba(14, 6, 28);
        static readonly Rgba DoorDeep = new Rgba(8, 4, 20);
        // Dark, main, light and pale: the first pair of the void, the second of the cold.
        static readonly Rgba[][] DoorStuff =
        {
            new[] { new Rgba(56, 24, 100), new Rgba(126, 66, 206), new Rgba(190, 138, 250), new Rgba(238, 216, 255) },
            new[] { new Rgba(18, 54, 96), new Rgba(44, 132, 190), new Rgba(120, 214, 246), new Rgba(220, 250, 255) },
        };

        // One of a pair's doors, standing: an upright ring of horn with a whirl in it and its light on the floor under it.
        // The first pair is violet with one gold stud over it, the second frost with two, so that the pairs are told apart
        // by more than their colour. Lit, it burns: what he is sending goes in there.
        public static PixelImage Door(int turn, int pair, bool lit)
        {
            var stuff = DoorStuff[pair & 1];
            var (dark, main, light, pale) = (stuff[0], stuff[1], stuff[2], stuff[3]);
            var image = new PixelImage(DoorWide, DoorTall);
            const float cx = (DoorWide - 1) / 2f, cy = 25.5f, rx = 15.5f, ry = 21.5f;
            int foot = DoorTall - DoorUnder - 1;
            for (int y = foot - 4; y < DoorTall; y++)
                for (int x = 0; x < DoorWide; x++)
                {
                    float dx = (x - cx) / 18.5f, dy = (y - foot) / 4.6f, d = dx * dx + dy * dy;
                    if (d <= 1 && (lit || d < 0.4f || ((x + y + turn) & 1) == 0)) image[x, y] = (lit ? light : main).WithAlpha(lit ? 170 : 120);
                }
            for (int y = 0; y < DoorTall; y++)
                for (int x = 0; x < DoorWide; x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry, d = MathF.Sqrt(dx * dx + dy * dy);
                    double angle = Math.Atan2(dy, dx), round = angle / (2 * Math.PI);
                    // Thorns standing out of the ring, eight round it.
                    double thorn = Math.Abs(SkillFx.Frac((float)(round * 8 + 8)) - 0.5f) * 2;
                    float edge = 1 + (thorn > 0.7 ? 0.13f * (float)((thorn - 0.7) / 0.3) : 0);
                    if (d > edge) continue;
                    if (d > edge - 0.07f) { image[x, y] = lit ? main : DoorInk; continue; }
                    if (d > 0.74f)
                    {
                        // The ring lit on its upper left, a brightness going round it with the whirl.
                        float side = -(dx + dy) * 0.7071f / d;
                        var c = side > 0.5f ? light : side > -0.25f ? main : dark;
                        double at = SkillFx.Frac((float)(round + 1 - turn / (double)DoorFrames));
                        if (d < 0.82f) c = at < 0.12 ? pale : light;
                        if (lit) c = c.Mix(pale, 0.55f);
                        image[x, y] = c;
                        continue;
                    }
                    if (d > 0.7f) { image[x, y] = DoorInk; continue; }
                    // The whirl: two arms wound in to a white point.
                    float r = d / 0.7f;
                    double arm = Math.Sin(2 * angle + r * 8 - turn * Math.PI / 2);
                    var inside = arm > 0.7 ? light.Mix(pale, 1 - r) : arm > 0.2 ? main : arm > -0.45 ? dark : DoorDeep;
                    if (lit) inside = inside.Mix(pale, 0.75f - 0.45f * r);
                    if (r < 0.14f) inside = pale;
                    image[x, y] = inside;
                }
            int studs = pair + 1;
            for (int k = 0; k < studs; k++)
            {
                int left = DoorWide / 2 - studs * 3 + k * 6;
                for (int y = 0; y < 6; y++)
                    for (int x = 0; x < 6; x++)
                    {
                        bool corner = (x == 0 || x == 5) && (y == 0 || y == 5);
                        if (!corner) image[left + x, y] = x == 0 || y == 0 || x == 5 || y == 5 ? GemInk : x + y <= 3 ? GemLight : GemMain;
                    }
            }
            return image;
        }
    }
}
