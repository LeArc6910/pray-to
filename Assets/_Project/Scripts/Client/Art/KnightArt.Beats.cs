using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One blow of the black knight's on its way, as its mark tells it (WorldView.BlackKnight.cs).
    sealed class KnightStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown;
        public float Lands;
        public readonly KnightPose Blow;
        // The way he turns for it; none for a blow at his own feet.
        public readonly Game.Core.Vec2 Way;

        public readonly bool Leaps;
        // The mark it was read from; one beat can have several, landing one after another.
        public int Mark = -1;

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

        // Longest the hammer takes from the floor to overhead in a row of blows; and how long after a blow it still lies there.
        const float HaulSeconds = 0.5f;

        // The closer the next blow, the smaller the share of the time between that the hammer lies there, so there is time
        // to see it go up.
        static float StaysFor(float gap) => Math.Min(StaysDown, gap * (0.3f + 0.25f * Math.Clamp((gap - 0.3f) / 0.5f, 0, 1)));

        static float HeldSeconds(KnightPose blow)
        {
            float held = 0;
            var stages = StagesOf(blow);
            for (int f = StrikeFrame(blow); f < FramesOf(blow) && (stages[f] == Stage.Strike || stages[f] == Stage.Rebound || stages[f] == Stage.Held); f++) held += FrameSeconds(blow, f);
            return held + 0.1f;
        }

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

        // His pose for the strokes (in the order they land), or false when none has him. The hammer goes up no earlier than
        // free (he is still turning round, or running), but the swing is never late for it.
        public static bool StrokeFrame(IReadOnlyList<KnightStroke> strokes, float now, float free, out KnightPose pose, out int frame, out KnightStroke stroke)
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
                float from = last == null ? next.Shown : Math.Max(next.Shown, last.Lands + StaysFor(next.Lands - last.Lands));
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
                float hauls = from;
                from = Math.Min(Math.Max(from, free), Math.Max(from, next.Lands - 0.3f));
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
                    if (last != null && !last.Leaps && hauls - last.Lands < HeldSeconds(last.Blow))
                    {
                        // Straight out of the floor again for the next of the row, and held up there when there is time.
                        float up = Math.Min(HaulSeconds, next.Lands - swing - from);
                        if (now < from + up)
                        {
                            int haul = HaulOf(last.Blow, next.Blow);
                            pose = KnightPose.Haul;
                            frame = haul + Math.Clamp((int)((now - from) / up * HaulFrames), 0, HaulFrames - 1);
                        }
                        else frame = Math.Clamp(count - 3 + (int)((now - from - up) / (next.Lands - swing - from - up) * 3), count - 3, count - 1);
                        return true;
                    }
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
