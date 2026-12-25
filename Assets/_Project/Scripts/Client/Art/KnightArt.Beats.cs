using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One blow of the black knight's on its way, as its mark tells it (WorldView.BlackKnight.cs).
    sealed class KnightStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly KnightPose Blow;
        // The way he turns for it; none for a blow at his own feet.
        public readonly Game.Core.Vec2 Way;

        public readonly bool Leaps;

        public KnightStroke(int cause, int beat, float shown, float lands, KnightPose blow, Game.Core.Vec2 way, bool leaps = false) =>
            (Cause, Beat, Shown, Lands, Blow, Way, Leaps) = (cause, beat, shown, lands, blow, way, leaps);
    }

    // The black knight on the beats of his attacks (Docs/BossRemake.md 4.1): the hammer hauled up again and brought down
    // on every one of them, however close they come.
    static partial class KnightArt
    {
        // Longest his hammer stays where it struck before it is hauled out for the next.
        const float StaysDown = 0.5f;

        public static KnightPose BlowOfBeat(string attack, string beat) => (attack, beat) switch
        {
            ("sweep", "cut") or ("sweep", "back") => KnightPose.Sweep,
            ("smash", "crack") or ("smash", "crack2") or ("shockwave", "wave") => KnightPose.Smash,
            _ => KnightPose.Pound,
        };

        // A beat that runs on by itself after its first blow, so the hammer does not come down again for it.
        public static bool RunsOn(string beat) => beat == "wave" || beat == "ride" || beat == "red";

        // One the floor does of itself: no blow of his at all, he stands over the hammer where it struck.
        public static bool ByItself(string beat) => beat is "lip" or "slab" or "plate" or "blue" or "stand" or "topple"
            || beat.StartsWith("seam", StringComparison.Ordinal) || beat.StartsWith("shard", StringComparison.Ordinal) || beat.StartsWith("nail", StringComparison.Ordinal) || beat == "fall";

        // One he comes down on out of the air (the knots of his leap).
        public static bool Leaps(string beat) => beat.StartsWith("knot", StringComparison.Ordinal);

        // His pose so far (0 to 1) through a leap from knot to knot: up out of the crouch, over, and down hammer first.
        public static void AloftFrame(float u, out KnightPose pose, out int frame)
        {
            const float swing = 0.8f;
            if (u >= swing)
            {
                pose = KnightPose.Pound;
                frame = Math.Clamp((int)((u - swing) / (1 - swing) * StrikeFrame(pose)), 0, StrikeFrame(pose) - 1);
                return;
            }
            pose = KnightPose.Leap;
            frame = Math.Clamp((int)(9.9f * (float)Math.Sin(Math.PI * Math.Min(1, u / swing * 0.86f))), 2, 9);
        }

        // His pose for the strokes (in the order they land), or false when none has him.
        public static bool StrokeFrame(IReadOnlyList<KnightStroke> strokes, float now, out KnightPose pose, out int frame, out KnightStroke stroke)
        {
            KnightStroke last = null, next = null;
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
                float from = last == null ? next.Shown : Math.Max(next.Shown, last.Lands + Math.Min(StaysDown, 0.55f * (next.Lands - last.Lands)));
                if (next.Leaps)
                {
                    float leaves = next.Lands - Game.Core.World.KnightAloft;
                    stroke = next;
                    if (now >= leaves)
                    {
                        AloftFrame((now - leaves) / Game.Core.World.KnightAloft, out pose, out frame);
                        return true;
                    }
                    from = Math.Min(from, leaves - 0.2f);
                    if (now >= from)
                    {
                        pose = KnightPose.Crouch;
                        frame = Math.Clamp((int)((now - from) / (leaves - from) * FramesOf(pose)), 0, FramesOf(pose) - 1);
                        return true;
                    }
                }
                int strike = StrikeFrame(next.Blow);
                float swing = Math.Min(strike * FrameSeconds(next.Blow, 0), 0.5f * (next.Lands - from));
                if (!next.Leaps && now >= next.Lands - swing)
                {
                    (pose, stroke) = (next.Blow, next);
                    frame = Math.Clamp((int)((now - next.Lands + swing) / swing * strike), 0, strike - 1);
                    return true;
                }
                if (!next.Leaps && now >= from)
                {
                    (pose, stroke) = (next.Blow == KnightPose.Sweep ? KnightPose.Wind : KnightPose.Raise, next);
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
            (pose, frame, stroke) = (KnightPose.Idle, 0, null);
            return false;
        }
    }
}
