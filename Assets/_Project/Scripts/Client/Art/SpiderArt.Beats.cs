using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One blow of the silk mother's on its way, as its mark tells it (WorldView.SilkMother.cs).
    sealed class SpiderStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly SpiderPose Blow;
        // The way she turns for it; none for one all round her.
        public readonly Game.Core.Vec2 Way;

        public SpiderStroke(int cause, int beat, float shown, float lands, SpiderPose blow, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Blow, Way) = (cause, beat, shown, lands, blow, way);
    }

    // The silk mother on the beats of her attacks (Docs/BossRemake.md 3): silk shot into the floor for every peg, and her
    // front feet hooked in the threads and drawn back again for every time they fall. And the peg itself.
    static partial class SpiderArt
    {
        // Longest a blow is held where it struck before she draws back for the next.
        const float StaysDown = 0.3f;

        public static bool OfThreads(string beat) => Begins(beat, "pull") || Begins(beat, "snap") || Begins(beat, "sway") || Begins(beat, "weave") || Begins(beat, "lace") || Begins(beat, "rush") || Begins(beat, "knot");

        // Those a peg's own thread to someone falls by: it is drawn tight for them.
        public static bool Tautens(string beat) => OfThreads(beat) && !Begins(beat, "weave") && !Begins(beat, "lace");

        static bool Begins(string beat, string name) => beat.StartsWith(name, StringComparison.Ordinal);

        public static SpiderPose BlowOfBeat(string attack, string beat) =>
            OfThreads(beat) ? SpiderPose.Snap
            // The feet of the eight legs are the pegs: they are driven by the same stamp.
            : Begins(beat, "leg") || attack == "eight_legs" || beat == "under" || beat == "land" || beat == "crash" ? SpiderPose.Slam
            : beat == "bite" ? SpiderPose.Bite
            : beat == "near" || beat == "seep" || Begins(beat, "reel") || Begins(beat, "swell") ? SpiderPose.Spit
            : beat == "arc" || attack == "leg_stab" ? SpiderPose.Stab
            : SpiderPose.Shoot;

        // A beat that runs on by itself after its first blow: she lets the threads go once and it runs down them.
        public static bool RunsOn(string beat) => Begins(beat, "rush") || Begins(beat, "reel");

        static SpiderPose WindUpOf(SpiderPose blow) => blow switch
        {
            SpiderPose.Snap => SpiderPose.Tug,
            SpiderPose.Slam => SpiderPose.Splay,
            SpiderPose.Spit => SpiderPose.Gape,
            SpiderPose.Stab => SpiderPose.Cock,
            SpiderPose.Shoot => SpiderPose.Spin,
            _ => SpiderPose.Rear,
        };

        // Her pose for the strokes (in the order they land), or false when none has her.
        public static bool StrokeFrame(IReadOnlyList<SpiderStroke> strokes, float now, out SpiderPose pose, out int frame, out SpiderStroke stroke)
        {
            SpiderStroke last = null, next = null;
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
                if (strike > 0 && swing > 0 && now >= next.Lands - swing)
                {
                    (pose, stroke) = (next.Blow, next);
                    frame = Math.Clamp((int)((now - next.Lands + swing) / swing * strike), 0, strike - 1);
                    return true;
                }
                if (now >= from)
                {
                    (pose, stroke) = (WindUpOf(next.Blow), next);
                    int count = FramesOf(pose);
                    frame = Math.Clamp((int)((now - from) / Math.Max(0.01f, next.Lands - swing - from) * count), 0, count - 1);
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
            (pose, frame, stroke) = (SpiderPose.Idle, 0, null);
            return false;
        }

        // ---- The peg a thread runs from ----

        public const int PegWidth = 26, PegHeight = 24;
        // How high over the bottom of its tile its thread is tied (tiles).
        public const float PegTied = 0.95f;

        // A black barb of her own leg driven into the floor and lashed down with silk: strands pegged out round its foot,
        // the lump of silk about it, the sickly bead in the knot winking as its thread hums.
        public static PixelImage PegTile(int variant, int frame)
        {
            var image = new PixelImage(PegWidth, PegHeight);
            Rgba dark = new Rgba(12, 6, 18), shell = new Rgba(48, 32, 58), edge = new Rgba(98, 72, 112), silk = new Rgba(206, 214, 212), pale = new Rgba(244, 248, 240), dim = new Rgba(128, 138, 146), bead = new Rgba(159, 227, 93);
            const int cx = PegWidth / 2, foot = PegHeight - 8;
            for (int x = -7; x <= 7; x++)
                for (int y = -3; y <= 3; y++)
                    if (x * x / 49f + y * y / 9f <= 1) image[cx + x, foot + y] = dark.WithAlpha(120);
            for (int i = 0; i < 8; i++)
            {
                float way = (i + 0.35f * (variant % 3)) * MathF.PI / 4, far = 9 + (i * 5 + variant) % 4;
                for (float d = 2; d < far; d += 0.5f)
                {
                    int x = cx + (int)MathF.Round(MathF.Cos(way) * d), y = foot + (int)MathF.Round(MathF.Sin(way) * d * 0.6f);
                    image[x, y] = d > far - 1.5f ? pale : i % 2 == 0 ? silk : dim;
                }
            }
            int lean = variant % 2 == 0 ? 1 : -1;
            for (int k = 0; k < 15; k++)
            {
                int y = foot - k, x = cx + lean * (k / 5);
                int half = k < 9 ? 1 : 0;
                for (int w = -half - 1; w <= half + 1; w++) image[x + w, y] = Math.Abs(w) > half ? dark : w < 0 ? edge : shell;
            }
            image[cx + lean * 3, foot - 15] = dark;
            // The lump of silk, and the turns of it.
            for (int y = -4; y <= 1; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float r = x * x / 18f + (y + 1.5f) * (y + 1.5f) / 8f;
                    if (r <= 1) image[cx + x, foot + y] = r > 0.72f ? dim : (x + 2 * y + 12) % 3 == 0 ? pale : silk;
                }
            for (int x = -2; x <= 2; x++) image[cx + x + lean * 1, foot - 8 - (x + 2) / 3] = x % 2 == 0 ? pale : silk;
            image[cx, foot - 2] = frame == 1 ? pale : bead;
            image[cx + 1, foot - 2] = frame == 2 ? bead : bead.WithAlpha(170);
            return image;
        }
    }
}
