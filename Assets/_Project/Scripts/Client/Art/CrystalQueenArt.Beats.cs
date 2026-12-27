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

        // A beat's name without the mark that it is the same again, or of which act of a finisher it is.
        public static string Plain(string beat) => beat.EndsWith("_again", StringComparison.Ordinal) ? beat.Substring(0, beat.Length - 6)
            : beat.Length > 1 && char.IsDigit(beat[beat.Length - 1]) ? beat.Substring(0, beat.Length - 1) : beat;

        // Come down out of the air onto a seat of crystal: how her every attack begins.
        public static bool LeapsOn(string beat) => beat is "land" or "drop";

        // Light along lines, from her seat or from a crystal to the next.
        public static bool RayOf(string beat) => Plain(beat) is "gleam" or "spoke" or "ring" or "sides" or "median" or "spray" or "ray" or "back" or "cross" or "split" or "white" or "call" or "wall" or "flash" or "star" or "crown" or "rim" or "blaze" or "glint" or "sign";

        // Light opened into a fan.
        public static bool FanOf(string beat) => Plain(beat) is "prism" or "part" or "bloom" or "flare" or "ripe" or "full" or "lone";

        // Her blow for a beat; null for what comes of itself, and for coming down on a seat (Leap).
        public static CrystalQueenPose? BlowOfBeat(string beat) => (beat.EndsWith("_again", StringComparison.Ordinal) ? beat : Plain(beat)) switch
        {
            "fang" or "fang_again" => CrystalQueenPose.Bite,
            // The front legs driven into the seat, which rings through the floor to the others.
            "ring" or "median" or "median_again" or "even" or "inside" or "meet" or "within" => CrystalQueenPose.Stomp,
            // Every shard of her body thrown off at once.
            "chord" or "odd" or "flare" or "inside_again" or "spray" or "beyond" or "full" or "lone" => CrystalQueenPose.Burst,
            // The crown's light let go.
            "gleam" or "spoke" or "sides" or "sides_again" or "ray" or "back" or "cross" or "split" or "white" or "white_again" or "prism" or "part" or "call" or "wall" or "flash" or "star" or "crown" or "crown_again" or "rim" or "blaze" or "glint" or "sign" or "ripe" => CrystalQueenPose.Flash,
            _ => (CrystalQueenPose?)null,
        };

        // Light that runs on by itself after she has let it go.
        public static bool RunsOn(string beat) => Plain(beat) is "ray" or "split" or "prism" or "part" or "call" or "wall" or "star" or "rim" or "sign" or "ripe";

        // How long she is in the air (World.CrystalQueen's LeapSeconds), gathers for it, and settles after it.
        public const float LeapSeconds = 0.45f, GatherSeconds = 0.4f, SettleSeconds = 0.26f;

        // Her pose for a leap that lands so long from now (negative: landed so long ago); false when it is not her time yet.
        public static bool LeapPose(float left, out CrystalQueenPose pose, out int frame)
        {
            (pose, frame) = (CrystalQueenPose.Idle, 0);
            if (left > LeapSeconds + GatherSeconds || left < -SettleSeconds) return false;
            float through;
            if (left > LeapSeconds) (pose, through) = (CrystalQueenPose.Crouch, 1 - (left - LeapSeconds) / GatherSeconds);
            else if (left > 0) (pose, through) = (CrystalQueenPose.Aloft, 1 - left / LeapSeconds);
            else (pose, through) = (CrystalQueenPose.Perch, -left / SettleSeconds);
            int count = FramesOf(pose);
            frame = Math.Clamp((int)(through * count), 0, count - 1);
            return true;
        }

        // How long she stays down on a crystal she came to before she winds up for a blow so long after.
        public static float PerchFor(float until) => Math.Min(SettleSeconds, 0.35f * until);

        // Her pose for the strokes (in the order they land), or false when none has her. free: from when on she can wind up
        // for a blow landing then (she is on her way to a crystal, or has just come down on it). pace: how long each of the
        // frames of that pose is shown.
        public static bool StrokePose(IReadOnlyList<QueenStroke> strokes, float now, Func<float, float> free, out CrystalQueenPose pose, out int frame, out QueenStroke stroke, out float pace)
        {
            pace = 0;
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
                from = Math.Min(next.Lands, Math.Max(from, free(next.Lands)));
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
                    pace = (next.Lands - swing - from) / count;
                    frame = Math.Clamp((int)((now - from) / pace), 0, count - 1);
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
