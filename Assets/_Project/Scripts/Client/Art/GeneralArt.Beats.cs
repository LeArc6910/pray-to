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

        // Broken: knocked back, the sword's weight brings its point down in an arc before him and it is on the floor first; he
        // hangs on its hilt, his knees come down, his shoulders sink once more after them, and there he breathes, less than he
        // would: his chin on his chest and the free arm hanging by his knee. He gets up by it again: his elbow straightens over
        // the sword, one knee comes up, and when he is on his feet the sword comes out of the floor.
        public const int BrokenFall = 12, BrokenHold = 8, BrokenRise = 12;
        public const float RiseSeconds = 0.85f;

        static Pose Kneeling(float stretch, float drop, float bend, float fold, float nod)
        {
            var p = P(-90, lean: 6, stretch: stretch, drop: drop, shove: 2).Steps(4, -4).Bends(bend, fold).Heads(nod);
            p.Hem = 0.3f;
            return p;
        }

        static readonly Pose Sunk = Kneeling(-0.24f, 9, 5, 3, 26).A(1, 9, 0.45f).B(-5, 1).Flies(9);
        static readonly Pose Heaved = Kneeling(-0.22f, 9, 4.4f, 2.2f, 23).A(2, 9, 0.45f).B(-4, 1).Flies(7);

        static Pose BrokenPose(int f)
        {
            Pose Feet(Pose p, float a, float b, float liftA = 0)
            {
                p = p.Steps(a, b, liftA);
                p.Hem = 0.3f;
                return p;
            }
            if (f < BrokenFall)
                return Keys(f / (float)(BrokenFall - 1), (0, Rest),
                    (0.16f, Feet(P(35, lean: -5, shove: -2).A(12, 2).B(10, -3).Bends(-7, 2).Heads(10).Hairs(4, 1).Flies(12), -1, -4)),
                    (0.34f, Feet(P(-25, lean: 0).A(9, 10, 0.2f).B(5, 2).Bends(1, 1, 1).Heads(8).Hairs(-1, 1).Flies(4), 3, -4)),
                    (0.48f, Feet(P(-80, lean: 4, stretch: -0.03f).A(4, 11, 0.45f).B(2, 6, 0.3f).Bends(5, 2, 3).Heads(14).Hairs(-3, 2).Flies(-4), 4, -4)),
                    (0.72f, Kneeling(-0.18f, 8, 4, 1, 14).A(6, 9, 0.45f).B(2, 2).Hairs(-2, 3).Flies(10)),
                    (0.86f, Kneeling(-0.28f, 9, 7, 5, 32).A(1, 9, 0.45f).B(-6, 1).Hairs(1, -1).Flies(18)),
                    (1, Sunk));
            f -= BrokenFall;
            if (f < BrokenHold)
                return Keys(f / (float)BrokenHold, (0, Sunk), (0.45f, Heaved.Hairs(0, 0.5f)), (0.6f, Heaved.Hairs(0, 0.8f)), (1, Sunk));
            return Keys((f - BrokenHold + 1) / (float)BrokenRise, (0, Sunk),
                // His weight on the sword, both hands to it, and the elbows straight.
                (0.14f, Kneeling(-0.25f, 9, 6, 3, 20).A(3, 9, 0.45f).B(4, 9, 0.45f).Flies(4)),
                (0.34f, Kneeling(-0.13f, 8, 4, -0.5f, 12).A(-1, 9, 0.45f).B(-1, 9, 0.45f).Flies(-3)),
                // One knee up, the foot under it.
                (0.52f, Feet(P(-90, lean: 5, stretch: -0.1f, drop: 5, shove: 2).A(2, 9, 0.45f).B(2, 9, 0.45f).Bends(5, 1).Heads(10).Flies(5), 7, -4, 1.5f)),
                (0.7f, Feet(P(-90, lean: 2, stretch: -0.02f).A(4, 9, 0.45f).B(4, 9, 0.45f).Bends(3, 0, 2).Heads(5).Flies(-4), 5, -4)),
                // The sword out of the floor and back to his side.
                (0.84f, StandAt(-1.5f).A(9, 7, 0.1f).B(3, 3).Blade(-74, 0.3f).Hairs(1, 0).Flies(3)),
                (1, Stand));
        }
    }
}
