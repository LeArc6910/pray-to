using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One blow of the crystal queen's on its way, as its mark tells it (WorldView.CrystalQueen.Light.cs).
    sealed class QueenStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly CrystalQueenPose Blow;
        // The way she turns for it; none for a blow round herself.
        public readonly Game.Core.Vec2 Way;

        public QueenStroke(int cause, int beat, float shown, float lands, CrystalQueenPose blow, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Blow, Way) = (cause, beat, shown, lands, blow, way);
    }

    // The crystal queen on the beats of her attacks (Docs/Bosses.md 수정 거미 여왕): the whole body wound up again for
    // each blow she makes herself. Light once let go runs from crystal to crystal without her.
    static partial class CrystalQueenArt
    {
        // Longest she stays where she struck before she winds up for the next.
        const float StaysDown = 0.3f;

        // Her blow for a beat; null for what comes of itself.
        public static CrystalQueenPose? BlowOfBeat(string beat) => beat switch
        {
            "fang" or "snap" or "chew" or "gulp" => CrystalQueenPose.Bite,
            // The front legs driven into the floor: what grows out of it and what bursts from under.
            "plant" or "heart" or "spine" or "even" or "inside" => CrystalQueenPose.Stomp,
            // Every shard of her body thrown off at once.
            "cut" or "cutback" or "rail" or "odd" or "chord" or "flare" or "inside_again" => CrystalQueenPose.Burst,
            // The crown's light let go.
            "ray" or "back" or "split" or "prism" or "prism_back" or "tone" or "wall" or "flash" or "star" => CrystalQueenPose.Flash,
            _ => (CrystalQueenPose?)null,
        };

        // Light that runs on by itself after she has let it go.
        public static bool RunsOn(string beat) => beat is "ray" or "prism" or "prism_back" or "tone" or "wall" or "star";

        // Her pose for the strokes (in the order they land), or false when none has her.
        public static bool StrokePose(IReadOnlyList<QueenStroke> strokes, float now, out CrystalQueenPose pose, out int frame, out QueenStroke stroke)
        {
            QueenStroke last = null, next = null;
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
            (pose, frame, stroke) = (CrystalQueenPose.Idle, 0, null);
            return false;
        }
    }
}
