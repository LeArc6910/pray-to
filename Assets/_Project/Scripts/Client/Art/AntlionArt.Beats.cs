using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One blow of the antlion's on its way, as its marks tell it (WorldView.AntlionSand.cs).
    sealed class AntlionStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly AntlionPose Blow;
        // The way it turns for it; none for a blow all round it.
        public readonly Game.Core.Vec2 Way;

        public AntlionStroke(int cause, int beat, float shown, float lands, AntlionPose blow, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Blow, Way) = (cause, beat, shown, lands, blow, way);
    }

    // A ring whose inner edge runs while its outer one stays (gush, jaw): its own copy of the field, told anew from how far
    // each pixel is from the middle, since the field of a ring this wide costs too much to make for every step of it.
    sealed class RunningRing
    {
        const int Fine = 16;
        public readonly HazardField Field;
        readonly ushort[] _far;
        readonly byte[] _depth, _fill;
        readonly float _r;
        int _inner;

        public RunningRing(HazardField from, float size)
        {
            _r = Math.Max(8, (int)Math.Round(size * 2 * TileArt.Size / 4f) * 4) / 2f / from.Scale;
            Field = new HazardField
            {
                Width = from.Width, Height = from.Height, OriginX = from.OriginX, OriginY = from.OriginY, Scale = from.Scale, Form = from.Form, Depth = (byte[])from.Depth.Clone(), Fill = (byte[])from.Fill.Clone(),
                Sweep = from.Sweep, Core = from.Core, Front = from.Front, Cos = from.Cos, Sin = from.Sin,
            };
            Field.Spine.AddRange(from.Spine);
            _far = new ushort[from.Width * from.Height];
            int most = 0;
            for (int i = 0; i < _far.Length; i++)
            {
                float x = i % from.Width + 0.5f - from.OriginX, y = i / from.Width + 0.5f - from.OriginY;
                _far[i] = (ushort)(Math.Sqrt(x * x + y * y) * Fine);
                most = Math.Max(most, _far[i]);
            }
            (_depth, _fill) = (new byte[most + 1], new byte[most + 1]);
            _inner = -1;
        }

        // Its inner edge so many tiles out; whether that changed it.
        public bool Opens(float width)
        {
            int inner = Math.Max(0, (int)Math.Round(width * TileArt.Size / Field.Scale));
            if (inner == _inner) return false;
            _inner = inner;
            float band = Math.Max(1, _r - inner);
            for (int k = 0; k < _depth.Length; k++)
            {
                float d = k / (float)Fine, inside = Math.Max(d - _r, inner - d), along = (d - inner) / band;
                _depth[k] = inside >= 0 ? (byte)0 : (byte)Math.Min(255, (int)Math.Ceiling(-inside));
                _fill[k] = (byte)(along <= 0 ? 0 : along >= 1 ? 255 : (int)(along * 255));
            }
            for (int i = 0; i < _far.Length; i++) (Field.Depth[i], Field.Fill[i]) = (_depth[_far[i]], _fill[_far[i]]);
            Field.Front = (int)Math.Max(9, 255 * 1.6f / band);
            return true;
        }
    }

    // The antlion on the beats of its attacks (Docs/BossRemake.md 4): its body for every one of them, and the one new
    // thing it does, raking the slope down: reaching as far up it as it goes, twice, then hauling all of itself back so
    // the sand comes down after it.
    static partial class AntlionArt
    {
        // Longest it lies where it struck before it gathers itself for the next.
        const float StaysDown = 0.3f;

        // Stretched out up the slope, the jaws wide and flat on the sand, the front legs hooked in it.
        static readonly Pose Reached = P(9, -3, 40, abdAhead: 3, abdUp: -1, stepA: 3, stepB: 3, stretch: -0.1f, sink: 2);
        // Dragged back from there, low, the sand it caught heaped before it.
        static readonly Pose Raked = P(-3, -3, 14, abdAhead: -3, abdUp: 2, swell: 0.05f, stepA: -3, stepB: -2, stretch: 0.02f, sink: 3, sand: 0.4f);

        // Hauled back with everything: the abdomen dug in, the head thrown up over the sand coming down.
        static readonly (Pose[] Frames, Stage[] Stages) HeaveBlow = Expand(Reached,
            (Stage.Swing, 3, P(-2, -4, 24, abdAhead: -2, stepA: -2, stepB: -2, stretch: -0.02f, sink: 3)),
            (Stage.Strike, 1, P(-7, 8, 10, abdAhead: -5, abdUp: -2, swell: 0.08f, stepA: -3, stepB: -3, stretch: 0.1f, sink: 2, sand: 1)),
            (Stage.Rebound, 1, P(-6, 5, 16, abdAhead: -4, abdUp: -1, swell: 0.04f, stepA: -3, stepB: -3, stretch: 0.06f, sink: 2, sand: 0.6f)),
            (Stage.Held, 2, P(-6, 4, 14, abdAhead: -4, stepA: -2, stepB: -2, stretch: 0.05f, sink: 1)),
            (Stage.Recover, 7, Rest));

        // Two rakes, the second further and slower, ending stretched out for the haul.
        const int HaulFrames = 16;

        static Pose Haul(float t) => Keys(t, (0, Rest), (0.2f, Lerp(Rest, Reached, 0.8f)), (0.4f, Raked), (0.72f, Reached), (0.84f, P(8, -4, 34, abdAhead: 2, stepA: 2, stepB: 3, stretch: -0.1f, sink: 3, shake: 0.5f)), (1, Reached));

        // A beat's name without the number that tells it from another of the same kind.
        public static string BeatName(string beat) => beat.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9');

        // Whether the sand of a beat comes down the slope (World.RunningSand).
        public static bool RunsDown(string beat) => BeatName(beat) is "heap" or "spill" or "arm" or "coil" or "ripple" or "chute" or "sluice" or "tongue" or "slough" or "gush" or "spout" or "jaw";

        public static AntlionPose BlowOfBeat(string attack, string beat) => BeatName(beat) switch
        {
            "jaws" => AntlionPose.Snap,
            "snap" => attack == "bite" ? AntlionPose.Clap : AntlionPose.Crash,
            "gape" => AntlionPose.Clap,
            "flick" => AntlionPose.Flick,
            "heap" or "spill" or "rain" => AntlionPose.Toss,
            "tongue" => AntlionPose.Crash,
            // Raking round and round, the sand going round with it.
            "arm" or "coil" or "sluice" or "hump" or "slough" or "trod" => AntlionPose.Churn,
            // The middle going down: with all of it under for a finisher, else churned.
            "drain" => attack is "maw" or "swallow" ? AntlionPose.Erupt : AntlionPose.Churn,
            // What it took thrown up again, and its jaws shut on all that is left.
            "gush" => AntlionPose.Erupt,
            "spout" => AntlionPose.Toss,
            "jaw" or "gulp" => AntlionPose.Clap,
            _ => AntlionPose.Heave,
        };

        // Its pose for the strokes (in the order they land), or false when none has it.
        public static bool StrokeFrame(IReadOnlyList<AntlionStroke> strokes, float now, out AntlionPose pose, out int frame, out AntlionStroke stroke)
        {
            AntlionStroke last = null, next = null;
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
                from = Math.Min(from, next.Lands - 0.2f);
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
            (pose, frame, stroke) = (AntlionPose.Idle, 0, null);
            return false;
        }
    }
}
