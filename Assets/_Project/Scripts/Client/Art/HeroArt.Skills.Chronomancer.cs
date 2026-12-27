using System.Collections.Generic;

namespace Game.Client
{
    // The chronomancer's own motions (Docs/PlayerMotion.md 3): tick, tock. The staff is the clock's axis, or its long hand;
    // the open left palm pushes the hands round, a watch hanging from it. So a motion goes to its place at once and stands
    // there, goes on a notch and stands again, and what turns time back is the same going the other way.
    static partial class HeroArt
    {
        static partial void ChronomancerClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            if (FamilyOf(style) != HeroWeapon.Staff) return;
            switch (what)
            {
                case OwnHurt: clip = ChronomancerHurt(rest); break;
                case "time_bolt": clip = ChronomancerBolt(rest); break;
                case "haste": clip = ChronomancerWind(rest); break;
                case "rewind": clip = ChronomancerRewind(rest); break;
                case "slow_field": clip = ChronomancerSlow(rest); break;
                case "afterimage": clip = ChronomancerImage(rest); break;
                case "stasis": clip = ChronomancerStasis(rest); break;
                case "time_leap": clip = ChronomancerLeap(rest); break;
                case "premonition": clip = ChronomancerForesee(rest); break;
                case "aging": clip = ChronomancerAging(rest); break;
                case "haste_field": clip = ChronomancerSpin(rest); break;
                case "time_stop": clip = ChronomancerStop(rest); break;
                case "regression": clip = ChronomancerRegress(rest); break;
            }
        }

        // Knocked back, and back up again in two notches rather than in one go.
        static Clip ChronomancerHurt(Pose rest)
        {
            var hit = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5.4f, 3, 8.2f); p.HandL = V(-3, 4.6f, 10); p.Pitch = 72; p.Lean = -3.2f; p.Drop = 1.8f; p.Nod = 1.2f; p.Shut = 1; p.Twist = -14;
                p.FootR = V(3, 1, 0); p.FootL = V(-3.2f, -3, 0);
            });
            var half = Lerp(hit, rest, 0.55f);
            return Build(rest,
                St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                St(0.08f, With(hit, (ref Pose p) => p.Lean = -2.6f), least: 2),
                St(0.05f, half, Ease.Out, least: 3),
                St(0.04f, half, least: 1),
                St(0.07f, rest, Ease.Out, least: 3));
        }

        // The palm pushes a hand of the clock off its face, straight ahead; the wrist turns on a notch, and another.
        static Clip ChronomancerBolt(Pose rest)
        {
            var push = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.4f, -2.4f, 8); p.HandL = V(-1.4f, 10.6f, 8.6f); p.Yaw = -120; p.Pitch = 64; p.Lean = 3.6f; p.Drop = 2; p.Twist = -20; p.Nod = 0.4f; p.Glow = 1;
                p.FootR = V(3.4f, -4, 0); p.FootL = V(-3.2f, 4, 0);
            });
            var first = With(push, (ref Pose p) => { p.HandL = V(-5.6f, 9.6f, 10); p.Twist = -12; p.Lean = 2.6f; p.Drop = 1.4f; });
            var second = With(push, (ref Pose p) => { p.HandL = V(-9, 6.4f, 9); p.Twist = -2; p.Lean = 1.4f; p.Drop = 0.8f; p.Pitch = 72; p.Glow = 0.5f; });
            return Build(rest,
                St(0.03f, With(rest, (ref Pose p) => { p.HandL = V(-3, 2, 7.6f); p.Twist = 8; p.Drop = 1; p.Lean = 0.6f; p.FootL = V(-3, 1.6f, 1); }), Ease.Out, Beat.Swing),
                St(0.05f, push, Ease.In, Beat.Strike, least: 2),
                St(0.1f, With(push, (ref Pose p) => p.HandL.F = 10), least: 2),
                St(0.05f, first, Ease.Out, least: 3),
                St(0.06f, first, least: 1),
                St(0.05f, second, Ease.Out, least: 3),
                St(0.05f, second, least: 1),
                St(0.16f, rest, Ease.Both, least: 5));
        }

        // The staff stands before the chest like a watch's stem and the left hand winds it, round and round, then lets go.
        static Clip ChronomancerWind(Pose rest)
        {
            Pose Turn(float side, float ahead) => With(rest, (ref Pose p) =>
            {
                p.HandR = V(1.6f, 5, 6.4f); p.HandL = V(side, 5 + ahead, 15.4f); p.Yaw = 0; p.Pitch = 90; p.Drop = 2.2f; p.Lean = 1; p.Nod = -0.6f; p.Glow = 1; p.Twist = side * 1.6f;
                p.FootR = V(3.2f, -1.4f, 0); p.FootL = V(-3.4f, 1.4f, 0);
            });
            var let = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4.4f, 4.4f, 9.4f); p.HandL = V(-8.6f, 3.4f, 16); p.Yaw = -60; p.Pitch = 84; p.Drop = -1.4f; p.Hop = 1; p.Lean = -1.4f; p.Nod = -1.6f; p.Glow = 1; p.Twist = 10;
                p.FootR = V(2.4f, 0, 0); p.FootL = V(-2.4f, 0, 0);
            });
            return Build(rest,
                St(0.06f, Turn(-3.6f, 0), Ease.Out, Beat.Strike, least: 3),
                St(0.05f, Turn(0, 3), least: 2, beat: Beat.Swing),
                St(0.05f, Turn(4, 0), least: 2, beat: Beat.Swing),
                St(0.05f, Turn(0, -2), least: 2, beat: Beat.Swing),
                St(0.045f, Turn(-3.6f, 0), least: 2, beat: Beat.Swing),
                St(0.045f, Turn(0, 3), least: 2, beat: Beat.Swing),
                St(0.045f, Turn(4, 0), least: 2, beat: Beat.Swing),
                St(0.06f, With(Turn(-2.6f, 0), (ref Pose p) => p.Drop = 3.4f), Ease.Both, Beat.Swing, least: 2),
                St(0.06f, let, Ease.Out, Beat.Swing, least: 3),
                St(0.14f, With(let, (ref Pose p) => { p.Hop = 0; p.Drop = -0.6f; }), Ease.Out, least: 3),
                St(0.18f, rest, Ease.Both, least: 6));
        }

        // A hand laid on what is ahead and drawn back to the hip, the whole body going backward with it, three notches.
        static Clip ChronomancerRewind(Pose rest)
        {
            var hold = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7, -1, 7.4f); p.HandL = V(-2, 10, 11); p.Yaw = -110; p.Pitch = 72; p.Lean = 3; p.Drop = 1.4f; p.Twist = -18; p.Glow = 1;
                p.FootR = V(3.4f, -3.4f, 0); p.FootL = V(-3.2f, 3.6f, 0);
            });
            var one = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.4f, 1.4f, 7.8f); p.HandL = V(-5.6f, 6, 10); p.Yaw = -80; p.Pitch = 78; p.Lean = -0.6f; p.Drop = 2.2f; p.Twist = 0; p.Glow = 1;
                p.FootR = V(3.4f, -3.4f, 0); p.FootL = V(-3.4f, 0.6f, 0);
            });
            var two = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.4f, 4, 8.4f); p.HandL = V(-8.4f, 0.4f, 8.4f); p.Yaw = -50; p.Pitch = 80; p.Lean = -2.8f; p.Drop = 3; p.Twist = 16; p.Nod = -0.6f; p.Glow = 1;
                p.FootR = V(3.4f, -1.4f, 0); p.FootL = V(-3.8f, -3, 0);
            });
            var three = With(two, (ref Pose p) => { p.HandR = V(6.6f, 6, 9); p.HandL = V(-8.8f, -4.4f, 7); p.Lean = -4; p.Drop = 3.6f; p.Twist = 30; p.FootR = V(3.6f, 1.8f, 0); p.FootL = V(-4, -4.4f, 0); });
            return Build(rest,
                St(0.06f, hold, Ease.Out, Beat.Strike, least: 3),
                St(0.04f, hold, least: 1),
                St(0.05f, one, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, one, least: 1),
                St(0.05f, two, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, two, least: 1),
                St(0.05f, three, Ease.Out, Beat.Swing, least: 2),
                St(0.14f, With(three, (ref Pose p) => p.Lean = -3.5f), least: 3),
                St(0.2f, rest, Ease.Both, least: 6));
        }

        // Thrown out ahead like a disc; then the hand is held over the place and sinks, slower and slower, as through honey.
        static Clip ChronomancerSlow(Pose rest)
        {
            var thrown = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8.6f, -1, 9.6f); p.HandL = V(-4, 9.6f, 12.6f); p.Yaw = -130; p.Pitch = 40; p.Lean = 3; p.Drop = 1; p.Twist = -24; p.Nod = -0.4f; p.Glow = 1;
                p.FootR = V(3.8f, -3.6f, 0); p.FootL = V(-3.6f, 4.4f, 0);
            });
            var sunk = With(thrown, (ref Pose p) =>
            {
                p.HandR = V(8.4f, -0.4f, 8); p.HandL = V(-3.6f, 9.6f, 4.6f); p.Pitch = 48; p.Lean = 4.2f; p.Drop = 4.6f; p.Twist = -14; p.Nod = 1.6f;
                p.FootR = V(4.2f, -4.4f, 0); p.FootL = V(-3.8f, 4.8f, 0);
            });
            return Build(rest,
                St(0.03f, With(rest, (ref Pose p) => { p.HandL = V(-8, -2, 9); p.Twist = 22; p.Drop = 1.4f; p.Lean = -0.6f; p.FootL = V(-3.2f, 1, 1); }), Ease.Out, Beat.Swing),
                St(0.06f, thrown, Ease.In, Beat.Strike, least: 3),
                St(0.08f, With(thrown, (ref Pose p) => p.HandL.U = 12), least: 2),
                St(0.42f, sunk, Ease.Out, least: 10),
                St(0.12f, With(sunk, (ref Pose p) => p.HandL.U = 4.2f), least: 2),
                St(0.22f, rest, Ease.Both, least: 6));
        }

        // A step to the right and at once one to the left, arms crossed and then flung wide: where they were, another stands.
        static Clip ChronomancerImage(Pose rest)
        {
            var right = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3, 5, 9); p.HandL = V(2.4f, 5.4f, 7.6f); p.Yaw = -30; p.Pitch = 80; p.Shift = 4; p.Drop = 2.8f; p.Twist = -16; p.Lean = 1; p.Nod = 0.8f; p.Shut = 1; p.Glow = 1;
                p.FootR = V(6.4f, 0, 0); p.FootL = V(-0.6f, -1, 0);
            });
            var left = With(right, (ref Pose p) =>
            {
                p.Shift = -4; p.Twist = 16; p.Drop = 2.4f; p.FootR = V(0.6f, -1, 0); p.FootL = V(-6.4f, 0, 0); p.HandR = V(-1, 5, 9); p.HandL = V(-3.4f, 5.4f, 8);
            });
            var wide = With(rest, (ref Pose p) =>
            {
                p.HandR = V(10, 1, 11); p.HandL = V(-10.4f, 1, 11); p.Yaw = -86; p.Pitch = 56; p.Drop = 0.6f; p.Lean = -1; p.Nod = -1; p.Glow = 1;
                p.FootR = V(4.2f, 0, 0); p.FootL = V(-4.2f, 0, 0);
            });
            return Build(rest,
                St(0.06f, right, Ease.Out, Beat.Strike, least: 3),
                St(0.07f, right, least: 1),
                St(0.09f, left, Ease.Both, Beat.Swing, least: 4),
                St(0.06f, left, least: 1),
                St(0.08f, wide, Ease.Out, Beat.Swing, least: 3),
                St(0.18f, With(wide, (ref Pose p) => { p.HandR.U = 10.2f; p.HandL.U = 10.2f; }), least: 3),
                St(0.2f, rest, Ease.Both, least: 6));
        }

        // The staff stamped down as the axis and the palm thrust out at the side: Stop. Nothing moves; then one breath out.
        static Clip ChronomancerStasis(Pose rest)
        {
            var stop = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.6f, 5.6f, 6.6f); p.HandL = V(-11, 3.2f, 11.6f); p.Yaw = 0; p.Pitch = 90; p.Drop = 3.8f; p.Lean = 1.4f; p.Twist = 14; p.Nod = 0.8f; p.Glow = 1;
                p.FootR = V(4.8f, 1.4f, 0); p.FootL = V(-5, -1.4f, 0);
            });
            var raised = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.6f, 4.6f, 12); p.HandL = V(-3.4f, 3, 10); p.Yaw = 0; p.Pitch = 88; p.Drop = -1; p.Hop = 1; p.Nod = -0.8f; p.Glow = 0.6f;
            });
            return Build(rest,
                St(0.04f, raised, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, stop, Ease.In, Beat.Strike, least: 3),
                St(0.34f, stop, least: 1),
                St(0.06f, With(stop, (ref Pose p) => { p.HandL = V(-9.4f, 4.4f, 9); p.Drop = 2.8f; }), Ease.Out, least: 2),
                St(0.08f, With(stop, (ref Pose p) => { p.HandL = V(-9.4f, 4.4f, 9); p.Drop = 2.8f; p.Glow = 0.4f; }), least: 1),
                St(0.2f, rest, Ease.Both, least: 6));
        }

        // They arrive low and leaning, arms and staff streaming behind; what is left of the way slides them upright.
        static Clip ChronomancerLeap(Pose rest)
        {
            var landed = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.8f, -7, 7.4f); p.HandL = V(-7, -6, 8.6f); p.Yaw = -160; p.Pitch = 14; p.Lean = 5.4f; p.Drop = 5; p.Nod = 1; p.Glow = 1;
                p.FootR = V(3, -6.4f, 0); p.FootL = V(-3, 5, 0);
            });
            var turned = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8.6f, 0, 8); p.HandL = V(-6.4f, 6, 10.6f); p.Yaw = -96; p.Pitch = 60; p.Lean = -1; p.Drop = 1.6f; p.Twist = -10; p.Nod = -0.6f; p.Glow = 0.8f;
                p.FootR = V(3.2f, -2.4f, 0); p.FootL = V(-3, 2.2f, 0);
            });
            return Build(rest,
                St(0.04f, landed, Ease.Out, Beat.Strike, least: 2),
                St(0.12f, With(landed, (ref Pose p) => { p.Lean = 4.6f; p.Drop = 4.4f; p.HandR.F = -6; p.HandL.F = -5; }), least: 3),
                St(0.12f, turned, Ease.Out, Beat.Swing, least: 4),
                St(0.08f, turned, least: 1),
                St(0.18f, rest, Ease.Both, least: 5));
        }

        // The watch held up before one eye like a glass, the other shut; then the hand draws the lid of the coming moment aside.
        static Clip ChronomancerForesee(Pose rest)
        {
            var look = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.4f, -1.4f, 7); p.HandL = V(-1.2f, 5.4f, 16.6f); p.Yaw = -100; p.Pitch = 82; p.Lean = 1.2f; p.Drop = 0.8f; p.Twist = -10; p.Nod = 0.8f; p.Shut = 1; p.Glow = 0.7f;
                p.FootR = V(2.8f, -1.6f, 0); p.FootL = V(-2.8f, 1.6f, 0);
            });
            var seen = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.8f, 0, 8); p.HandL = V(-10.6f, 3.4f, 14.4f); p.Yaw = -86; p.Pitch = 80; p.Lean = -1.8f; p.Drop = 0; p.Twist = 14; p.Nod = -1.2f; p.Glow = 1;
                p.FootR = V(3, 1, 0); p.FootL = V(-3.2f, -1.4f, 0);
            });
            return Build(rest,
                St(0.06f, look, Ease.Out, Beat.Strike, least: 3),
                St(0.2f, With(look, (ref Pose p) => { p.Lean = 1.8f; p.Nod = 1.2f; }), Ease.Out, least: 3),
                St(0.03f, With(look, (ref Pose p) => { p.Lean = 1.8f; p.Nod = 1; p.Shut = 0; }), least: 1),
                St(0.1f, seen, Ease.Out, Beat.Swing, least: 4),
                St(0.2f, With(seen, (ref Pose p) => p.HandL.U = 13.6f), least: 3),
                St(0.2f, rest, Ease.Both, least: 6));
        }

        // A clutch at the air ahead; the fist turns over as an hourglass is turned, and all of them sinks as the sand runs.
        static Clip ChronomancerAging(Pose rest)
        {
            var clutch = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.6f, -3.6f, 9.4f); p.HandL = V(-3, 10, 13); p.Yaw = -150; p.Pitch = 58; p.Lean = 2.6f; p.Drop = 0; p.Twist = -22; p.Nod = -0.8f; p.Glow = 1;
                p.FootR = V(3.2f, -4, 0); p.FootL = V(-3, 3.6f, 0);
            });
            var turned = With(clutch, (ref Pose p) => { p.HandL = V(-6.4f, 7.8f, 14.6f); p.Drop = -0.8f; p.Lean = 1; p.Twist = -8; });
            var over = With(clutch, (ref Pose p) => { p.HandL = V(-2.6f, 9, 9); p.Drop = 1.6f; p.Lean = 2.4f; p.Twist = -18; p.Nod = 0.6f; });
            var run = With(over, (ref Pose p) => { p.HandR = V(7.8f, -2, 7.4f); p.HandL = V(-3, 8, 3.4f); p.Pitch = 66; p.Drop = 5.4f; p.Lean = 3.6f; p.Nod = 2.4f; p.Glow = 0.5f; p.FootR = V(3.8f, -4.4f, 0); });
            return Build(rest,
                St(0.06f, clutch, Ease.Out, Beat.Strike, least: 3),
                St(0.09f, clutch, least: 1),
                St(0.07f, turned, Ease.Both, Beat.Swing, least: 3),
                St(0.06f, over, Ease.In, Beat.Swing, least: 3),
                St(0.06f, over, least: 1),
                St(0.36f, run, Ease.In, least: 9),
                St(0.1f, With(run, (ref Pose p) => p.Drop = 5), least: 2),
                St(0.24f, rest, Ease.Both, least: 7));
        }

        // The staff laid out level as the long hand and swept the whole way round, the body turning with it; then set upright.
        static Clip ChronomancerSpin(Pose rest)
        {
            Pose Hand(float turn, float drop) => With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.4f, 7, 9.4f); p.HandL = V(-8.4f, -4, 10); p.Yaw = 0; p.Pitch = 6; p.Pivot = turn; p.Drop = drop; p.Lean = 0.8f; p.Glow = 1;
                p.FootR = V(4, 1.6f, 0); p.FootL = V(-4, -1.6f, 0);
            });
            var set = With(rest, (ref Pose p) =>
            {
                p.Pivot = -360; p.HandR = V(4.4f, 5, 7); p.HandL = V(-9.6f, 2, 14.6f); p.Yaw = 0; p.Pitch = 90; p.Drop = 1.6f; p.Lean = -0.6f; p.Nod = -1; p.Glow = 1; p.Twist = 8;
                p.FootR = V(3.8f, 0, 0); p.FootL = V(-3.8f, 0, 0);
            });
            var end = With(rest, (ref Pose p) => p.Pivot = -360);
            return Build(rest,
                St(0.06f, Hand(0, 2.6f), Ease.Out, Beat.Strike, least: 3),
                St(0.05f, Hand(-90, 2.8f), Ease.Out, Beat.Swing, least: 3),
                St(0.03f, Hand(-90, 2.8f), least: 1),
                St(0.05f, Hand(-180, 2.8f), Ease.Out, Beat.Swing, least: 3),
                St(0.03f, Hand(-180, 2.8f), least: 1),
                St(0.05f, Hand(-270, 2.6f), Ease.Out, Beat.Swing, least: 3),
                St(0.03f, Hand(-270, 2.6f), least: 1),
                St(0.05f, Hand(-360, 2.2f), Ease.Out, Beat.Swing, least: 3),
                St(0.08f, set, Ease.Out, Beat.Swing, least: 3),
                St(0.24f, With(set, (ref Pose p) => { p.Drop = 1; p.HandL.U = 15.2f; }), least: 4),
                St(0.2f, end, Ease.Both, least: 6));
        }

        // The staff goes into the floor and everything holds its breath. The palm goes up against the great hand coming
        // round, a notch, a notch, and stops it; for as long as nothing moves, neither do they. Then the fingers close.
        static Clip ChronomancerStop(Pose rest)
        {
            var planted = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3, 6, 6.6f); p.HandL = V(-4, 5, 5); p.Yaw = 0; p.Pitch = 90; p.Drop = 5.4f; p.Lean = 2.4f; p.Nod = 2.2f; p.Shut = 1; p.Glow = 0.6f;
                p.FootR = V(4.6f, 0.6f, 0); p.FootL = V(-4.8f, -1, 0);
            });
            var one = With(planted, (ref Pose p) => { p.HandL = V(-9, 3, 8.6f); p.Drop = 3.8f; p.Lean = 1; p.Nod = 0.8f; p.Shut = 0; p.Twist = 6; p.Glow = 0.8f; p.HandR.U = 7.6f; });
            var two = With(one, (ref Pose p) => { p.HandL = V(-11, 1.6f, 13); p.Drop = 1.8f; p.Lean = -0.8f; p.Nod = -0.8f; p.Twist = 14; p.HandR.U = 9; });
            var stop = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4.4f, 4.6f, 10); p.HandL = V(-9, 2, 19); p.Yaw = 0; p.Pitch = 90; p.Drop = -1.2f; p.Lean = -1.4f; p.Nod = -2.6f; p.Twist = -8; p.Glow = 1;
                p.FootR = V(4.6f, -2.6f, 0); p.FootL = V(-4.4f, 2.6f, 0);
            });
            var closing = With(stop, (ref Pose p) => { p.HandL = V(-7.4f, 4.6f, 14); p.Drop = 0.6f; p.Lean = 0; p.Nod = -1; });
            var shut = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.6f, 1, 7); p.HandL = V(-1.6f, 6, 7.6f); p.Yaw = -60; p.Pitch = 84; p.Drop = 3.2f; p.Lean = 2.6f; p.Nod = 2; p.Shut = 1; p.Glow = 1; p.Twist = -10;
                p.FootR = V(4.4f, -2.6f, 0); p.FootL = V(-4.2f, 2.6f, 0);
            });
            return Build(rest,
                St(0.04f, With(planted, (ref Pose p) => { p.HandR.U = 11; p.HandL = V(-3, 5, 9); p.Drop = -0.6f; p.Lean = 0; p.Nod = -0.6f; p.Shut = 0; }), Ease.Out, Beat.Swing, least: 2),
                St(0.06f, planted, Ease.In, Beat.Strike, least: 3),
                St(0.24f, With(planted, (ref Pose p) => { p.Drop = 5.8f; p.Nod = 2.6f; }), least: 4),
                St(0.07f, one, Ease.Out, Beat.Swing, least: 3),
                St(0.13f, one, least: 1),
                St(0.07f, two, Ease.Out, Beat.Swing, least: 3),
                St(0.13f, two, least: 1),
                St(0.08f, stop, Ease.Out, Beat.Swing, least: 4),
                St(1.18f, stop, least: 2),
                St(0.14f, closing, Ease.Both, least: 4),
                St(0.06f, shut, Ease.In, Beat.Swing, least: 3),
                St(0.4f, With(shut, (ref Pose p) => { p.Drop = 2.8f; p.Glow = 0.5f; }), least: 5),
                St(0.34f, rest, Ease.Both, least: 8));
        }

        // The staff held overhead and turned the wrong way round, a notch at a time and then faster, while they lean back
        // against it; what comes home is taken to the breast with both arms and given out again.
        static Clip ChronomancerRegress(Pose rest)
        {
            Pose Over(float yaw, float lean, float drop) => With(rest, (ref Pose p) =>
            {
                float turn = yaw * Deg;
                p.HandR = V(3.4f, 3.4f, 17.6f); p.HandL = V(-8 - 2 * System.MathF.Cos(turn), 3 * System.MathF.Sin(turn), 12); p.Yaw = yaw; p.Pitch = 8; p.Lean = lean; p.Drop = drop; p.Nod = -2.2f; p.Glow = 1;
                p.Twist = 8 * System.MathF.Sin(turn);
                p.FootR = V(4.2f, 1.8f, 0); p.FootL = V(-4.2f, -2.2f, 0);
            });
            var held = With(rest, (ref Pose p) =>
            {
                p.HandR = V(2.4f, 4.4f, 8.6f); p.HandL = V(-1.4f, 5, 9.4f); p.Yaw = -70; p.Pitch = 88; p.Drop = 4.8f; p.Lean = 2; p.Nod = 2.8f; p.Shut = 1; p.Glow = 1;
                p.FootR = V(3.4f, 0.6f, 0); p.FootL = V(-3.6f, -0.6f, 0);
            });
            var given = With(rest, (ref Pose p) =>
            {
                p.HandR = V(9.4f, 2, 14); p.HandL = V(-10, 2.4f, 15.4f); p.Yaw = -84; p.Pitch = 74; p.Drop = -1.4f; p.Hop = 1.6f; p.Lean = -2.4f; p.Nod = -2.6f; p.Glow = 1;
                p.FootR = V(3.4f, 0, 0); p.FootL = V(-3.4f, 0, 0);
            });
            var stood = With(given, (ref Pose p) => { p.Hop = 0; p.Drop = 0; p.HandR.U = 12.8f; p.HandL.U = 14; });
            return Build(rest,
                St(0.08f, Over(60, -1, 1.4f), Ease.Out, Beat.Strike, least: 4),
                St(0.12f, Over(60, -1.4f, 1.6f), least: 1),
                St(0.06f, Over(0, -1.8f, 1.8f), Ease.Out, Beat.Swing, least: 3),
                St(0.12f, Over(0, -1.8f, 1.8f), least: 1),
                St(0.06f, Over(-60, -2.2f, 2), Ease.Out, Beat.Swing, least: 3),
                St(0.12f, Over(-60, -2.2f, 2), least: 1),
                St(0.12f, Over(-150, -2.6f, 2.2f), Ease.In, Beat.Swing, least: 4),
                St(0.14f, Over(-270, -3, 2.4f), least: 5, beat: Beat.Swing),
                St(0.12f, Over(-390, -3.2f, 2.4f), least: 5, beat: Beat.Swing),
                St(0.12f, Over(-510, -3.2f, 2.4f), least: 5, beat: Beat.Swing),
                St(0.1f, With(Over(-540, -2, 1), (ref Pose p) => p.Pitch = 40), Ease.Out, Beat.Swing, least: 3),
                St(0.12f, With(held, (ref Pose p) => p.Yaw = -430), Ease.In, Beat.Swing, least: 4),
                St(0.38f, With(held, (ref Pose p) => { p.Yaw = -430; p.Drop = 5.4f; p.Nod = 3.2f; }), least: 5),
                St(0.08f, With(given, (ref Pose p) => p.Yaw = -444), Ease.Out, Beat.Swing, least: 4),
                St(0.12f, With(stood, (ref Pose p) => p.Yaw = -444), Ease.In, least: 3),
                St(0.4f, With(stood, (ref Pose p) => { p.Yaw = -444; p.HandL.U = 13.2f; p.Glow = 0.6f; }), least: 5),
                St(0.34f, With(rest, (ref Pose p) => p.Yaw = -440), Ease.Both, least: 8));
        }

        static readonly Rgba ChronomancerBrass = Rgba.Hex("#C8A050"), ChronomancerBrassDark = Rgba.Hex("#7A5A28"), ChronomancerFace = Rgba.Hex("#FFF0C0");

        // The watch on its chain under the left hand; near the floor it lies in the palm.
        static partial void ChronomancerWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            if (FamilyOf(gear.Style) != HeroWeapon.Staff) return;
            var image = new PixelImage(Size, Size);
            float x = rig.HandL.X, y = rig.HandL.Y;
            bool palm = pose.HandL.U < 5.5f;
            int hang = palm ? 0 : 3, sway = pose.Twist > 9 ? 1 : pose.Twist < -9 ? -1 : 0;
            if (!palm)
            {
                Dot(image, x, y + 1, ChronomancerBrassDark);
                Dot(image, x + sway * 0.5f, y + 2, ChronomancerBrass);
            }
            float cx = x + sway, cy = y + hang + 1;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++) Dot(image, cx + dx, cy + dy, dx == 0 || dy == 0 ? ChronomancerBrass : ChronomancerBrassDark);
            Dot(image, cx, cy, ChronomancerFace);
            layers.Add((rig.HandL.Depth - 0.01f, 3, image));
        }
    }
}
