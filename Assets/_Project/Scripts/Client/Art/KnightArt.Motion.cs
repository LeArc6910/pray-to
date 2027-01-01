using System;

namespace Game.Client
{
    // The black knight between his poses (Docs/BossMotion.md): the hammer hauled straight up again out of the floor for the
    // next blow of a row, and the frames drawn between two poses that do not follow on by themselves.
    static partial class KnightArt
    {
        // ---- The next blow of a row: the hammer hauled up from where the last one left it, never by way of rest. ----

        // Frames of each haul (from the smash, the pound or the sweep; up overhead or drawn back for a sweep).
        public const int HaulFrames = 12;

        public static int HaulOf(KnightPose last, KnightPose next) =>
            ((last == KnightPose.Smash ? 0 : last == KnightPose.Pound ? 1 : 2) + (next == KnightPose.Sweep ? 3 : 0)) * HaulFrames;

        static Pose HaulPose(int frame)
        {
            int kind = frame / HaulFrames;
            float t = (frame % HaulFrames + 1) / (float)HaulFrames;
            // Where the last blow left him (the held stage of each).
            var from = kind % 3 == 0 ? P(-2, 13, -384, lean: 7, stretch: -0.11f, together: 0.9f, stepA: 6, stepB: -4, drop: 2, shove: 5)
                : kind % 3 == 1 ? P(-1, 8, -404, lean: 4, stretch: -0.11f, together: 0.95f, stepA: 4, stepB: -4, drop: 2)
                : P(0, 10, -376, lean: 5, stretch: -0.04f, together: 0.75f, stepA: 4, stepB: -3, shove: 4);
            if (kind < 3)
                // Leaning back against its weight till it gives, then up ahead of him and over.
                return Keys(t, (0, from),
                    (0.35f, P(2, 8, from.Angle + 14, lean: 1, stretch: -0.03f, together: 0.95f, stepA: 5, stepB: -4, drop: 1.5f, shove: from.Shove * 0.6f)),
                    (0.75f, P(18, 2, -292, lean: -2.5f, stretch: 0.05f, together: 1, stepA: 4, stepB: -3)),
                    (1, RaiseTop));
            var back = WindBack;
            back.Angle -= 360;
            // Dragged back past his feet and behind him, pointing at the viewer as it goes by.
            return Keys(t, (0, from),
                (0.5f, P(5, 2, -455, lean: 1, stretch: -0.06f, together: 0.8f, stepA: 4, stepB: -4, drop: 1.5f, fore: 0.5f)),
                (1, back));
        }

        // ---- Between two poses that do not follow on: how many frames it takes, by how far the hammer and the body have to
        // go, and each of them. The hammer goes the shorter way round. ----

        public static int JointsBetween(KnightPose from, int at, KnightPose to, int then)
        {
            var (a, b) = Ends(from, at, to, then);
            float far = Math.Max(Math.Abs(a.Angle - b.Angle) / 30, Math.Max(Math.Abs(a.Raise - b.Raise) / 6,
                Math.Max(Math.Abs(a.Reach - b.Reach) / 5, Math.Max(Math.Abs(a.Stretch - b.Stretch) / 0.06f, Math.Max(Math.Abs(a.Lean - b.Lean) / 4, Math.Max(Math.Abs(a.StepA - b.StepA) / 4, Bend.Apart(a.Bend, b.Bend)))))));
            if (a.Folds || b.Folds) far = Math.Max(far, Math.Abs(a.StepB - b.StepB) / 4);
            return far <= 1 ? 0 : Math.Min(5, (int)Math.Ceiling(far) - 1);
        }

        static (Pose From, Pose To) Ends(KnightPose from, int at, KnightPose to, int then, BossView view = BossView.Side)
        {
            var a = PoseOf(from, at, view);
            var b = PoseOf(to, then, view);
            a.SmearFrom = a.SmearTo = b.SmearFrom = b.SmearTo = null;
            // Let go of the way a turn carries the hammer, not turned to another.
            if (a.Bend.Set == 0) a.Bend.Way = b.Bend.Way;
            if (b.Bend.Set == 0) b.Bend.Way = a.Bend.Way;
            while (b.Angle - a.Angle > 180) b.Angle -= 360;
            while (b.Angle - a.Angle < -180) b.Angle += 360;
            return (a, b);
        }

        static Pose JointPose(BossView view, KnightPose from, int at, KnightPose to, int then, int step, int steps)
        {
            var (a, b) = Ends(from, at, to, then, view);
            float u = step / (float)(steps + 1);
            var p = Lerp(a, b, u * u * (3 - 2 * u));
            // Going by in front of him the hammer points at the viewer, so its head does not sink into the floor.
            float down = Math.Abs(((p.Angle + 90) % 360 + 540) % 360 - 180);
            if (down < 60) p.Foreshorten = Math.Min(p.Foreshorten, 0.5f + 0.5f * down / 60);
            return p;
        }

        public static PixelImage DrawJoint(BossView view, KnightPose from, int at, KnightPose to, int then, int step, int steps, int phase) =>
            Render(view, to, JointPose(view, from, at, to, then, step, steps), phase, out _);
    }
}
