using System;

namespace Game.Client
{
    // The black knight between his poses (Docs/BossMotion.md): the hammer hauled straight up again out of the floor for the
    // next blow of a row, a blow felt, his fall, and the frames drawn between two poses that do not follow on by themselves.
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

        // ---- A blow felt while he stands: rocked back over his heels, and down onto them again. ----

        public const int FlinchFrames = 5;

        static Pose FlinchPose(int frame) => Keys((frame + 1) / (float)FlinchFrames,
            (0, Rest),
            (0.4f, P(2, -4, RestAngle + 5, lean: -4, stretch: -0.02f, stepA: -1, stepB: 2, shove: -1.5f)),
            (0.7f, P(0, -3, RestAngle + 1, lean: 1, stretch: -0.05f, stepA: 0, stepB: 1, drop: 1.2f, shove: -0.5f)),
            (1, Rest));

        // ---- The end: staggered back, caught on the hammer, down on both knees, one try at getting up, and gone over it. ----

        public const int FallFrames = 24;
        // The frames his knees and then the hammer and the rest of him come down on.
        public const int FallKneels = 13, FallSlumps = 22;

        public static float FallSeconds(int frame) => frame == FallKneels ? 0.3f : frame > FallKneels && frame < FallKneels + 5 ? 0.12f : frame >= FallSlumps - 1 ? 0.05f : 0.07f;

        static Pose FallPose(int frame)
        {
            var kneels = P(-2, 9, -396, lean: 8, stretch: -0.27f, together: 1, stepA: 6, stepB: -6, drop: 5);
            var tries = P(1, 7, -398, lean: 4, stretch: -0.17f, together: 1, stepA: 6, stepB: -5, drop: 3.5f);
            var down = P(-5, 12, -372, lean: 13, stretch: -0.42f, together: 0.7f, stepA: 7, stepB: -7, drop: 7);
            var rest = Rested;
            return frame <= FallKneels
                ? Keys(frame / (float)FallKneels,
                    (0, rest),
                    (0.3f, P(0, -4, -506, lean: -7, stretch: 0.01f, stepA: -3, stepB: 4, shove: -2)),
                    (0.55f, P(4, 4, -448, lean: 2, stretch: -0.05f, together: 0.85f, stepA: 3, stepB: -2, drop: 1, fore: 0.55f)),
                    (0.75f, P(-1, 9, -400, lean: 5, stretch: -0.12f, together: 1, stepA: 5, stepB: -4, drop: 2)),
                    (1, kneels))
                : Keys((frame - FallKneels) / (float)(FallFrames - 1 - FallKneels), (0, kneels), (0.55f, tries), (0.7f, tries), (1, down));
        }

        // ---- Between two poses that do not follow on: how many frames it takes, by how far the hammer and the body have to
        // go, and each of them. The hammer goes the shorter way round. ----

        public static int JointsBetween(KnightPose from, int at, KnightPose to, int then)
        {
            var (a, b) = Ends(from, at, to, then);
            float far = Math.Max(Math.Abs(a.Angle - b.Angle) / 30, Math.Max(Math.Abs(a.Raise - b.Raise) / 6,
                Math.Max(Math.Abs(a.Reach - b.Reach) / 5, Math.Max(Math.Abs(a.Stretch - b.Stretch) / 0.06f, Math.Max(Math.Abs(a.Lean - b.Lean) / 4, Math.Abs(a.StepA - b.StepA) / 4)))));
            return far <= 1 ? 0 : Math.Min(5, (int)Math.Ceiling(far) - 1);
        }

        static (Pose From, Pose To) Ends(KnightPose from, int at, KnightPose to, int then)
        {
            var a = PoseOf(from, at);
            var b = PoseOf(to, then);
            a.SmearFrom = a.SmearTo = b.SmearFrom = b.SmearTo = null;
            while (b.Angle - a.Angle > 180) b.Angle -= 360;
            while (b.Angle - a.Angle < -180) b.Angle += 360;
            return (a, b);
        }

        static Pose JointPose(KnightPose from, int at, KnightPose to, int then, int step, int steps)
        {
            var (a, b) = Ends(from, at, to, then);
            float u = step / (float)(steps + 1);
            var p = Lerp(a, b, u * u * (3 - 2 * u));
            // Going by in front of him the hammer points at the viewer, so its head does not sink into the floor.
            float down = Math.Abs(((p.Angle + 90) % 360 + 540) % 360 - 180);
            if (down < 60) p.Foreshorten = Math.Min(p.Foreshorten, 0.5f + 0.5f * down / 60);
            return p;
        }

        public static PixelImage DrawJoint(BossView view, KnightPose from, int at, KnightPose to, int then, int step, int steps, int phase) =>
            Render(view, to, JointPose(from, at, to, then, step, steps), phase, out _);
    }
}
