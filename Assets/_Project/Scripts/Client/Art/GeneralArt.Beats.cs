namespace Game.Client
{
    // The mad general giving orders to his company of ghosts (Docs/BossRemake.md 4): the banner's pole and his boot
    // brought down together for each step of the march (Lift, Stamp), and the sword wound back behind him and flung out
    // level with his other arm thrown wide, the order that turns the company (Cross, About).
    static partial class GeneralArt
    {
        static readonly Pose LiftTop = P(-60, lean: -3, stretch: 0.06f, stepA: 1, stepB: -1, liftA: 5, banner: 1).A(4, 3).B(20, 5, 0.2f);
        static readonly Pose StampHit = P(-62, lean: 4, stretch: -0.11f, stepA: 3, stepB: -2, drop: 3, banner: 1).A(-1, 4, 0.1f).B(-3, 9, 0.2f);

        static readonly (Pose[] Frames, Stage[] Stages) Stamp = Expand(LiftTop,
            (Stage.Swing, 2, P(-60, lean: 1, stretch: 0.02f, stepA: 2, stepB: -1, liftA: 2, banner: 1).A(2, 4).B(9, 7, 0.2f)),
            (Stage.Strike, 1, StampHit),
            (Stage.Rebound, 1, P(-60, lean: 3, stretch: -0.06f, stepA: 3, stepB: -2, drop: 2, banner: 1).B(-1, 8, 0.2f)),
            (Stage.Held, 2, StampHit),
            (Stage.Haul, 3, OffPole),
            (Stage.Return, 2, ToPole),
            (Stage.Return, 4, Rest));

        static readonly Pose CrossTop = P(165, lean: -5, stretch: 0.07f, stepA: -2, stepB: 2).A(22, -12, -0.3f).B(16, 10, 0.6f);
        static readonly Pose AboutHit = P(2, lean: 6, stretch: -0.07f, stepA: 5, stepB: -4, drop: 1, shove: 3).A(13, 16, -0.2f).B(18, -10, -0.8f);

        static readonly (Pose[] Frames, Stage[] Stages) About = Expand(CrossTop,
            (Stage.Swing, 3, P(75, lean: 0, stretch: 0.03f, stepA: 2, stepB: -1).A(24, 6, -0.3f).B(14, 0, -0.2f)),
            (Stage.Strike, 1, AboutHit),
            (Stage.Rebound, 1, P(8, lean: 5, stretch: -0.04f, stepA: 5, stepB: -4, shove: 3).A(14, 15, -0.2f).B(18, -9, -0.8f)),
            (Stage.Held, 4, AboutHit),
            (Stage.Return, 8, Rest));

        static Pose LiftPose(float t) => Keys(t,
            (0, Rest),
            (0.3f, ToPole),
            (0.55f, OffPole),
            (1, LiftTop));

        static Pose CrossPose(float t) => Keys(t,
            (0, Rest),
            (0.5f, P(80, lean: -2, stretch: 0.04f, stepA: -1, stepB: 1).A(20, -2, -0.2f).B(8, 8, 0.4f)),
            (1, CrossTop));

        // Broken: thrown back with the blade flying up, then down over it, and there the shoulders heave.
        public const int BrokenFall = 9, BrokenHold = 8;
        static readonly Pose Thrown = P(120, lean: -8, stretch: 0.05f, stepA: -3, stepB: 2, shove: -4).A(14, -8, -0.2f).B(16, -6, 0.5f);
        static readonly Pose Sunk = P(-90, lean: 8, stretch: -0.28f, stepA: 4, stepB: -4, drop: 9, shove: 2).A(2, 9, 0.45f).B(2, 9, 0.45f);
        static readonly Pose Heaved = P(-90, lean: 6, stretch: -0.23f, stepA: 4, stepB: -4, drop: 8, shove: 2).A(5, 8, 0.45f).B(5, 8, 0.45f);

        static Pose BrokenPose(int f) => f < BrokenFall
            ? Keys(f / (float)(BrokenFall - 1), (0, Rest), (0.3f, Thrown.Flies(12)), (0.8f, Sunk.Flies(16)), (1, Sunk.Flies(9)))
            : Keys((f - BrokenFall) / (float)BrokenHold, (0, Sunk.Flies(9)), (0.45f, Heaved.Flies(6)), (0.6f, Heaved.Flies(7)), (1, Sunk.Flies(9)));
    }
}
