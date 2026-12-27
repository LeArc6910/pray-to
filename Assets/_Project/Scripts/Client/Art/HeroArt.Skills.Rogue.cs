using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The rogue's motions (Docs/PlayerMotion.md 3): low to the floor, the blade held the wrong way round along the forearm,
    // a second knife in the other hand and a scarf that trails. Two beats, the second one off time, and then no pose at
    // the end: a skill stops short and they are already gone from where it ended.
    static partial class HeroArt
    {
        // At ease: crouched a little over the leading left foot, the empty guard ahead, the blade back past the elbow. How
        // many turns the blade (and the body) have gone round, so that a motion ending on the far side does not unwind.
        static Pose RogueEase(Pose rest, int blade = 0, int body = 0) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(6.5f, 0.5f, 5.5f);
            p.HandL = V(-4.8f, 4, 6.8f);
            p.Yaw = -158 + 360 * blade;
            p.Pitch = 10;
            p.Pivot = 360 * body;
            p.Twist = -14;
            p.Lean = 2;
            p.Drop = 1.8f;
            p.FootR = V(3.2f, -2.5f, 0);
            p.FootL = V(-3.2f, 2.5f, 0);
        });

        // Coiled to spring: the chest over the knee, the blade hidden behind the hip.
        static Pose RogueCoil(Pose rest) => With(RogueEase(rest), (ref Pose p) =>
        {
            p.HandR = V(6.5f, -3, 6);
            p.HandL = V(-3.5f, 6, 6.5f);
            p.Yaw = -172;
            p.Pitch = 4;
            p.Twist = -34;
            p.Lean = 4.5f;
            p.Drop = 5;
            p.FootR = V(3.2f, -5.5f, 0);
            p.FootL = V(-3.2f, 5, 0);
        });

        // Across from the right to the left, low, the trunk wound after it.
        static Pose RogueAcross(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(-3.5f, 7, 7.5f);
            p.HandL = V(-7, -2, 6);
            p.Yaw = 78;
            p.Pitch = 2;
            p.Twist = 40;
            p.Lean = 4.5f;
            p.Drop = 4.5f;
            p.FootR = V(3.5f, 6.5f, 0);
            p.FootL = V(-3.2f, -5, 0);
        });

        // And torn back from the left to the right, lower still, ending with the arm far behind.
        static Pose RogueBack(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(9.5f, 0, 5);
            p.HandL = V(-3, 6, 7);
            p.Yaw = -118;
            p.Pitch = -14;
            p.Twist = -42;
            p.Lean = 4;
            p.Drop = 6.5f;
            p.FootR = V(4, -5.5f, 0);
            p.FootL = V(-4, 6.5f, 0);
        });

        // Run through: everything along one line from the back heel to the point.
        static Pose RogueThrust(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(2, 10.5f, 7);
            p.HandL = V(-7, -4.5f, 8.5f);
            p.Yaw = 0;
            p.Pitch = 3;
            p.Twist = 42;
            p.Lean = 6.5f;
            p.Drop = 5.5f;
            p.FootR = V(3, 8.5f, 0);
            p.FootL = V(-3, -8, 0);
        });

        static Clip RogueBuild(Pose from, params Stage[] stages)
        {
            var clip = Build(from, stages);
            clip.AtEase = true;
            return clip;
        }

        static partial void RogueClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // A blade's own ways: with a bow, a staff or a pick in hand the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Sword) return;
            var ease = RogueEase(rest);
            switch (what)
            {
                case OwnStand: clip = Standing(ease); break;
                case OwnWalk: clip = RogueWalk(ease); break;
                case OwnEase:
                {
                    // The blade spun over in the fingers from its ordinary grip to the other one.
                    var spun = With(rest, (ref Pose p) => { p.HandR = V(6.5f, 3.5f, 7.5f); p.Yaw = -95; p.Pitch = 10; p.Drop = 1; p.Lean = 1; });
                    clip = RogueBuild(rest,
                        St(0.07f, spun, Ease.In, Beat.Swing, least: 2),
                        St(0.08f, With(ease, (ref Pose p) => { p.Drop = 3; p.Lean = 3; }), Ease.Out, Beat.Swing, least: 3),
                        St(0.12f, ease, Ease.Both, least: 3));
                    break;
                }
                case OwnHurt:
                {
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.Lean = -3; p.Drop = 3; p.Nod = 1; p.Shut = 1; p.Twist = 26;
                        p.HandL = V(-2, 4.5f, 9);
                        p.FootR = V(3.4f, -4, 0); p.FootL = V(-3.2f, 0.5f, 0);
                    });
                    clip = RogueBuild(ease,
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.09f, With(hit, (ref Pose p) => { p.Lean = -2; p.Drop = 4; }), least: 2),
                        St(0.12f, ease, Ease.Both, least: 5));
                    break;
                }
                case OwnRoll: clip = RogueRoll(ease); break;
                case "vital_stab": clip = RogueVital(rest); break;
                case "stealth": clip = RogueStealth(rest); break;
                case "poison_coat": clip = RogueCoat(rest); break;
                case "shadow_step": clip = RogueStep(rest); break;
                case "smoke_bomb": clip = RogueBomb(rest); break;
                case "fan_of_knives": clip = RogueFan(rest); break;
                case "rend": clip = RogueRend(rest); break;
                case "shadow_clone": clip = RogueClone(rest); break;
                case "assassinate": clip = RogueAssassinate(rest); break;
                case "death_mark": clip = RogueMark(rest); break;
                case "shadow_execution": clip = RogueExecution(rest); break;
                case "smoke_storm": clip = RogueStorm(rest); break;
            }
        }

        // A run on the balls of the feet: leaning, the head level, both arms trailed behind instead of swinging.
        static Clip RogueWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(2.4f, 3.6f * swing, MathF.Max(0, lift) * 1.4f);
                    p.FootL = V(-2.4f, -3.6f * swing, MathF.Max(0, -lift) * 1.4f);
                    p.HandR = V(6.6f, -2.2f - 0.7f * swing, 6);
                    p.HandL = V(-6.2f, -1.2f + 0.9f * swing, 6);
                    p.Yaw = -166;
                    p.Pitch = 6;
                    p.Twist = -5 * swing;
                    p.Lean = 3.2f;
                    p.Drop = 2.2f;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Dived under what comes at them, the blade tucked along the arm the whole way round.
        static Clip RogueRoll(Pose ease)
        {
            var dive = With(ease, (ref Pose p) =>
            {
                p.Roll = 55; p.Lean = 3.5f; p.Drop = 6; p.Nod = 2.5f; p.Twist = 0;
                p.HandR = V(4, 3.5f, 4); p.HandL = V(-3.5f, 5, 3);
                p.FootR = V(2.5f, -3, 0.5f); p.FootL = V(-2.5f, -0.5f, 0);
            });
            var tucked = With(dive, (ref Pose p) =>
            {
                p.Roll = 185; p.Lean = 0; p.Drop = 9; p.Nod = 4.5f; p.Hop = 1.2f;
                p.HandR = V(3, 2.5f, 3); p.HandL = V(-3, 2.5f, 3);
                p.FootR = V(1.5f, 1, 2); p.FootL = V(-1.5f, 1, 2);
            });
            var over = With(tucked, (ref Pose p) =>
            {
                p.Roll = 305; p.Drop = 8.5f; p.Hop = 0; p.Nod = 3.5f;
                p.FootR = V(2.5f, -1, 0.5f); p.FootL = V(-2.5f, 2, 0.5f);
            });
            return RogueBuild(ease,
                St(0.05f, dive, Ease.Out, Beat.Swing, least: 2),
                St(0.09f, tucked, Ease.Even, Beat.Swing, least: 4),
                St(0.08f, over, Ease.Even, Beat.Swing, least: 4),
                St(0.08f, With(ease, (ref Pose p) => p.Roll = 360), Ease.Out, Beat.Swing, least: 3));
        }

        // 급소 찌르기: in under the guard and straight through; the blade turned in the wound and torn out sideways, off
        // the beat, with a skip back.
        static Clip RogueVital(Pose rest)
        {
            var thrust = RogueThrust(rest);
            var torn = With(rest, (ref Pose p) =>
            {
                p.HandR = V(9, 1.5f, 9); p.HandL = V(-4, 5, 6.5f); p.Yaw = -98; p.Pitch = 18; p.Twist = -30; p.Lean = -0.5f; p.Drop = 3; p.Hop = 1.6f;
                p.FootR = V(3.4f, -1.5f, 0.5f); p.FootL = V(-3.4f, 3.5f, 0);
            });
            return RogueBuild(RogueCoil(rest),
                St(0.06f, thrust, Ease.In, Beat.Strike, least: 2),
                St(0.13f, With(thrust, (ref Pose p) => { p.HandR.F = 9.5f; p.Lean = 7; p.Drop = 6; }), Ease.Out, least: 3),
                St(0.06f, torn, Ease.Out, Beat.Swing, least: 3),
                St(0.07f, With(torn, (ref Pose p) => { p.Hop = 0; p.Drop = 4.5f; }), Ease.In, least: 2),
                St(0.16f, RogueEase(rest), Ease.Both, least: 4));
        }

        // 은신: an arm drawn over the face, and the whole of them folded away under it.
        static Clip RogueStealth(Pose rest)
        {
            var veiled = With(RogueEase(rest), (ref Pose p) =>
            {
                p.HandL = V(2, 5, 10.5f); p.HandR = V(5, -3, 5.5f); p.Yaw = -185; p.Pitch = -6; p.Twist = 34; p.Lean = 2; p.Drop = 4; p.Nod = 0.8f;
                p.FootR = V(3, -2, 0); p.FootL = V(-3, 2, 0);
            });
            var folded = With(veiled, (ref Pose p) => { p.HandL = V(1, 4.5f, 8); p.Drop = 8.5f; p.Lean = 3; p.Nod = 2; p.Shut = 1; p.Twist = 44; });
            return RogueBuild(RogueEase(rest),
                St(0.08f, veiled, Ease.Out, Beat.Swing, least: 3),
                St(0.08f, With(veiled, (ref Pose p) => p.Drop = 4.6f), least: 2),
                St(0.1f, folded, Ease.In, least: 4),
                St(0.16f, With(folded, (ref Pose p) => p.Drop = 9), least: 2),
                St(0.24f, RogueEase(rest), Ease.Both, least: 6));
        }

        // 독 바르기: the blade laid across the chest, the other one drawn along it from guard to point, and the drops
        // flicked off.
        static Clip RogueCoat(Pose rest)
        {
            var laid = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5, 5, 7); p.HandL = V(1.5f, 6, 8.5f); p.Yaw = 82; p.Pitch = 10; p.Twist = 8; p.Lean = 1; p.Drop = 2.2f; p.Nod = 1;
                p.FootR = V(3.4f, -1.5f, 0); p.FootL = V(-3.4f, 1.5f, 0);
            });
            var drawn = With(laid, (ref Pose p) => { p.HandL = V(-8, 5.5f, 9.5f); p.Twist = -8; p.Drop = 2.6f; });
            var flicked = With(laid, (ref Pose p) => { p.HandR = V(9, 2, 4.5f); p.HandL = V(-6, 2, 7); p.Yaw = -70; p.Pitch = -32; p.Twist = -26; p.Drop = 3.6f; p.Nod = 0; });
            return RogueBuild(RogueEase(rest),
                St(0.09f, laid, Ease.Out, Beat.Swing, least: 4),
                St(0.24f, drawn, Ease.Both, least: 6),
                St(0.07f, With(drawn, (ref Pose p) => p.Nod = 0.4f), least: 1),
                St(0.06f, flicked, Ease.In, Beat.Swing, least: 3),
                St(0.1f, With(flicked, (ref Pose p) => p.Drop = 4), Ease.Out, least: 2),
                St(0.16f, RogueEase(rest), Ease.Both, least: 4));
        }

        // 그림자 걸음: out of the floor already turning, down on one hand behind them, the blade up for what comes next.
        static Clip RogueStep(Pose rest)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.5f, -4, 11); p.HandL = V(-4.5f, 6, 1.5f); p.Yaw = -160; p.Pitch = 34; p.Twist = -36; p.Lean = 4; p.Drop = 8;
                p.FootR = V(4.5f, -7, 0); p.FootL = V(-3.5f, 4, 0);
            });
            return RogueBuild(With(low, (ref Pose p) => { p.Pivot = -210; p.Drop = 9; p.Lean = 1; p.HandR = V(6, 1, 6); p.HandL = V(-5, 2, 5); p.Pitch = 5; p.Nod = 2; p.FootR = V(3, -1, 0); p.FootL = V(-3, 1, 0); }),
                St(0.1f, low, Ease.Out, Beat.Swing, least: 5),
                St(0.16f, With(low, (ref Pose p) => { p.Drop = 8.5f; p.Lean = 4.5f; }), Ease.Out, least: 2),
                St(0.08f, With(RogueCoil(rest), (ref Pose p) => p.Drop = 6), Ease.In, Beat.Swing, least: 3),
                St(0.2f, RogueEase(rest), Ease.Both, least: 5));
        }

        // 연막탄: slapped down at their own feet, and back out of the burst with a sleeve over the mouth.
        static Clip RogueBomb(Pose rest)
        {
            var up = With(RogueEase(rest), (ref Pose p) =>
            {
                p.HandL = V(-4, 1, 15); p.HandR = V(6.5f, -2, 6); p.Twist = 24; p.Lean = -1; p.Drop = 0; p.Hop = 1.5f;
            });
            var down = With(RogueEase(rest), (ref Pose p) =>
            {
                p.HandL = V(-1.5f, 6.5f, 1.5f); p.HandR = V(8, -3, 9.5f); p.Pitch = 26; p.Twist = -32; p.Lean = 5.5f; p.Drop = 7; p.Nod = 1;
                p.FootR = V(4, -5, 0); p.FootL = V(-4, 4, 0);
            });
            var away = With(RogueEase(rest), (ref Pose p) =>
            {
                p.HandL = V(0.5f, 4.5f, 10); p.HandR = V(8, -1, 7); p.Twist = 22; p.Lean = -2.5f; p.Drop = 0.5f; p.Hop = 4;
                p.FootR = V(3, -3.5f, 1); p.FootL = V(-3, 2.5f, 1.5f);
            });
            return RogueBuild(up,
                St(0.06f, down, Ease.In, Beat.Strike, least: 3),
                St(0.12f, With(down, (ref Pose p) => p.Drop = 7.5f), Ease.Out, least: 2),
                St(0.1f, away, Ease.Out, Beat.Swing, least: 4),
                St(0.1f, With(away, (ref Pose p) => { p.Hop = 0; p.Drop = 6; p.Lean = 0; p.FootR.U = 0; p.FootL.U = 0; }), Ease.In, Beat.Swing, least: 4),
                St(0.12f, With(away, (ref Pose p) => { p.Hop = 0; p.Drop = 5.5f; p.Lean = 1; p.FootR.U = 0; p.FootL.U = 0; }), least: 2),
                St(0.18f, RogueEase(rest), Ease.Both, least: 5));
        }

        // 칼날 부채: side on, the off hand flung open from the far shoulder; the arm stays out, every finger empty.
        static Clip RogueFan(Pose rest)
        {
            var wound = With(RogueEase(rest), (ref Pose p) =>
            {
                p.HandL = V(4.5f, 4.5f, 9.5f); p.HandR = V(6, -3.5f, 6); p.Twist = 34; p.Lean = 0; p.Drop = 3;
                p.FootR = V(3.4f, -4, 0); p.FootL = V(-3.4f, 3, 0);
            });
            var open = With(wound, (ref Pose p) =>
            {
                p.HandL = V(-6.5f, 9.5f, 10); p.HandR = V(6.5f, -5.5f, 8.5f); p.Pitch = 22; p.Twist = -52; p.Lean = 2.5f; p.Drop = 2;
                p.FootR = V(3.6f, -6, 0); p.FootL = V(-3.6f, 6, 0);
            });
            return RogueBuild(wound,
                St(0.05f, open, Ease.In, Beat.Strike, least: 3),
                St(0.17f, With(open, (ref Pose p) => { p.HandL = V(-8, 8.5f, 9.5f); p.Twist = -58; p.Drop = 2.8f; }), Ease.Out, least: 3),
                // The off beat: the arm whipped back in and the blade shown again.
                St(0.07f, With(RogueCoil(rest), (ref Pose p) => p.Drop = 4), Ease.In, Beat.Swing, least: 3),
                St(0.16f, RogueEase(rest), Ease.Both, least: 4));
        }

        // 출혈: across, a blink of nothing, and the same way torn open again.
        static Clip RogueRend(Pose rest)
        {
            var first = RogueAcross(rest);
            var second = RogueBack(rest);
            return RogueBuild(RogueCoil(rest),
                St(0.06f, first, Ease.In, Beat.Strike, least: 3),
                St(0.09f, With(first, (ref Pose p) => { p.Yaw = 92; p.Twist = 46; p.Drop = 5; }), Ease.Out, least: 2),
                St(0.06f, second, Ease.In, Beat.Swing, least: 3),
                St(0.17f, With(second, (ref Pose p) => { p.Yaw = -130; p.Twist = -47; p.Drop = 7; p.HandR.F = -1.5f; }), Ease.Out, least: 3),
                St(0.18f, RogueEase(rest), Ease.Both, least: 5));
        }

        // 그림자 분신: the sign made before the face, dead still and upright for once; then they part from themselves.
        static Clip RogueClone(Pose rest)
        {
            var sign = With(rest, (ref Pose p) =>
            {
                p.HandR = V(1.2f, 5.5f, 9); p.HandL = V(-1.2f, 5.5f, 8); p.Yaw = 0; p.Pitch = 86; p.Lean = 0; p.Drop = 0; p.Nod = 0.8f; p.Shut = 1;
                p.FootR = V(1.8f, 0, 0); p.FootL = V(-1.8f, 0, 0);
            });
            var apart = With(rest, (ref Pose p) =>
            {
                p.HandR = V(9.5f, 0.5f, 7.5f); p.HandL = V(-9.5f, 0.5f, 8.5f); p.Yaw = -98; p.Pitch = 16; p.Shift = 2.5f; p.Lean = 1.5f; p.Drop = 5.5f;
                p.FootR = V(6, 0, 0); p.FootL = V(-5, 0, 0);
            });
            return RogueBuild(RogueEase(rest),
                St(0.08f, sign, Ease.Out, Beat.Swing, least: 4),
                St(0.16f, With(sign, (ref Pose p) => p.Nod = 1), least: 2),
                St(0.06f, apart, Ease.In, Beat.Swing, least: 3),
                St(0.2f, With(apart, (ref Pose p) => { p.Drop = 6; p.Shift = 3; }), Ease.Out, least: 3),
                St(0.2f, RogueEase(rest), Ease.Both, least: 5));
        }

        // 암습: off the floor with both hands over the head, and down with the whole weight behind the point. Held there; then
        // the blade comes out behind them as they pass.
        static Clip RogueAssassinate(Pose rest)
        {
            var above = With(rest, (ref Pose p) =>
            {
                p.HandR = V(2, 1, 15); p.HandL = V(-2, 1, 14); p.Yaw = -20; p.Pitch = 10; p.Both = 1; p.Lean = -1.5f; p.Drop = -1; p.Hop = 6;
                p.FootR = V(3, -3, 2); p.FootL = V(-3, 1, 3);
            });
            var driven = With(rest, (ref Pose p) =>
            {
                p.HandR = V(1, 8.5f, 4); p.HandL = V(-1, 8, 5); p.Yaw = 0; p.Pitch = -48; p.Both = 1; p.Lean = 7; p.Drop = 8; p.Nod = 0.5f;
                p.FootR = V(3.5f, 7.5f, 0); p.FootL = V(-3.5f, -8, 0);
            });
            var passed = With(RogueBack(rest), (ref Pose p) =>
            {
                p.HandR = V(8.5f, -4, 8); p.Yaw = -150; p.Pitch = 24; p.Lean = 5; p.Drop = 7; p.Nod = 1.5f; p.Shut = 1;
            });
            return RogueBuild(above,
                St(0.07f, driven, Ease.In, Beat.Strike, least: 3),
                St(0.24f, With(driven, (ref Pose p) => { p.Drop = 8.8f; p.Lean = 7.6f; p.HandR.U = 3.2f; }), Ease.Out, least: 4),
                St(0.07f, passed, Ease.In, Beat.Swing, least: 4),
                St(0.2f, With(passed, (ref Pose p) => p.Drop = 7.5f), Ease.Out, least: 2),
                St(0.24f, RogueEase(rest), Ease.Both, least: 6));
        }

        // 죽음의 표식: drawn up to their full height, the point levelled at the one chosen; then it is drawn past their own throat.
        static Clip RogueMark(Pose rest)
        {
            var levelled = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.5f, 10, 10); p.HandL = V(-4.5f, -3.5f, 5.5f); p.Yaw = 0; p.Pitch = 4; p.Twist = 38; p.Lean = 0.5f; p.Drop = -0.5f;
                p.FootR = V(2.6f, 3, 0); p.FootL = V(-2.6f, -3, 0);
            });
            var throat = With(levelled, (ref Pose p) =>
            {
                p.HandR = V(3, 4.5f, 9); p.Yaw = 88; p.Pitch = 2; p.Twist = 12; p.Drop = 0.5f; p.Nod = -0.5f;
            });
            var drawn = With(levelled, (ref Pose p) =>
            {
                p.HandR = V(9.5f, 1.5f, 8.5f); p.HandL = V(-5, 2, 6); p.Yaw = -84; p.Pitch = 0; p.Twist = -28; p.Drop = 2; p.Nod = 0.8f; p.Shut = 1;
                p.FootR = V(3, -1, 0); p.FootL = V(-3, 1.5f, 0);
            });
            return RogueBuild(RogueEase(rest),
                St(0.08f, levelled, Ease.Out, Beat.Strike, least: 4),
                St(0.24f, With(levelled, (ref Pose p) => p.Drop = 0), least: 2),
                St(0.09f, throat, Ease.Both, Beat.Swing, least: 3),
                St(0.08f, throat, least: 1),
                St(0.05f, drawn, Ease.In, Beat.Swing, least: 3),
                St(0.2f, With(drawn, (ref Pose p) => { p.Yaw = -92; p.Drop = 2.6f; }), Ease.Out, least: 2),
                St(0.2f, RogueEase(rest), Ease.Both, least: 5));
        }

        // 그림자 처형: six bodies, six poses, one every 0.15 seconds (ExecuteBeatSeconds) as the host puts them behind each;
        // no way between them, only the next one. Then nothing moves for a long while.
        static Clip RogueExecution(Pose rest)
        {
            const float cut = 0.05f, held = 0.1f;
            var across = RogueAcross(rest);
            var back = RogueBack(rest);
            var thrust = RogueThrust(rest);
            var rising = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.5f, 4, 14.5f); p.HandL = V(-7, -1, 5.5f); p.Yaw = -20; p.Pitch = 66; p.Twist = -20; p.Lean = -1.5f; p.Drop = -1; p.Hop = 4;
                p.FootR = V(3, 2, 1); p.FootL = V(-3, -2.5f, 2);
            });
            // Right round on one heel, the blade out level.
            var round = With(back, (ref Pose p) => { p.Pivot = 360; p.Yaw = -80; p.Pitch = 0; p.HandR = V(10, 2, 7); p.HandL = V(-8, 0, 8); p.Drop = 5; p.Twist = -20; });
            var last = With(rest, (ref Pose p) =>
            {
                p.Pivot = 360; p.HandR = V(1, 8.5f, 4); p.HandL = V(-1, 8, 5); p.Yaw = 0; p.Pitch = -46; p.Both = 1; p.Lean = 7; p.Drop = 8;
                p.FootR = V(3.5f, 7.5f, 0); p.FootL = V(-3.5f, -8, 0);
            });
            // On one knee, the blade away behind, not looking at any of them.
            var still = With(rest, (ref Pose p) =>
            {
                p.Pivot = 360; p.HandR = V(8.5f, -4, 6.5f); p.HandL = V(-4, 5.5f, 2); p.Yaw = -155; p.Pitch = 20; p.Twist = -30; p.Lean = 4; p.Drop = 8; p.Nod = 2; p.Shut = 1;
                p.FootR = V(4, -7, 0); p.FootL = V(-3.5f, 4.5f, 0);
            });
            return RogueBuild(RogueCoil(rest),
                St(cut, across, Ease.In, Beat.Strike, least: 2), St(held, With(across, (ref Pose p) => p.Yaw = 88), Ease.Out, least: 2),
                St(cut, back, Ease.In, Beat.Swing, least: 2), St(held, With(back, (ref Pose p) => p.Yaw = -128), Ease.Out, least: 2),
                St(cut, thrust, Ease.In, Beat.Swing, least: 2), St(held, With(thrust, (ref Pose p) => p.Lean = 7), Ease.Out, least: 2),
                St(cut, rising, Ease.In, Beat.Swing, least: 2), St(held, With(rising, (ref Pose p) => p.Hop = 4.6f), Ease.Out, least: 2),
                St(0.09f, round, Ease.In, Beat.Swing, least: 5), St(0.06f, With(round, (ref Pose p) => p.Drop = 5.6f), Ease.Out, least: 1),
                St(cut, last, Ease.In, Beat.Swing, least: 2), St(0.22f, With(last, (ref Pose p) => p.Drop = 8.6f), Ease.Out, least: 3),
                St(0.09f, still, Ease.In, Beat.Swing, least: 4),
                St(0.62f, With(still, (ref Pose p) => { p.Drop = 8.6f; p.Nod = 2.4f; }), Ease.Both, least: 2),
                St(0.26f, RogueEase(rest, 0, 1), Ease.Both, least: 6));
        }

        // 연막 폭풍: both hands struck on the floor, then up through the smoke turning twice with a blade out at each side, and
        // down on their heels in the middle of it, where only the eyes show.
        static Clip RogueStorm(Pose rest)
        {
            var down = With(RogueEase(rest), (ref Pose p) =>
            {
                p.HandR = V(4, 6, 2); p.HandL = V(-4, 6, 1.5f); p.Yaw = -110; p.Pitch = 0; p.Twist = 0; p.Lean = 5; p.Drop = 8.5f; p.Nod = 1.5f;
                p.FootR = V(4, -4, 0); p.FootL = V(-4, -1, 0);
            });
            var wide = With(rest, (ref Pose p) =>
            {
                p.Pivot = 170; p.HandR = V(10, 1, 7.5f); p.HandL = V(-10, 1, 8.5f); p.Yaw = -92; p.Pitch = 4; p.Lean = 0.5f; p.Drop = 4; p.Hop = 0;
                p.FootR = V(3, 1, 0); p.FootL = V(-3, -1, 0);
            });
            var high = With(wide, (ref Pose p) => { p.Pivot = 540; p.Hop = 3; p.Drop = 1; p.HandR.U = 9; p.HandL.U = 10; p.FootR.U = 0.5f; p.FootL.U = 1.5f; });
            var sunk = With(RogueCoil(rest), (ref Pose p) =>
            {
                p.Pivot = 720; p.HandR = V(8, -3, 9); p.HandL = V(-3.5f, 5.5f, 9.5f); p.Yaw = -165; p.Pitch = 26; p.Drop = 8; p.Lean = 3; p.Twist = -36;
            });
            return RogueBuild(RogueEase(rest),
                St(0.08f, down, Ease.In, Beat.Strike, least: 4),
                St(0.12f, With(down, (ref Pose p) => p.Drop = 9), Ease.Out, least: 2),
                St(0.12f, wide, Ease.In, Beat.Swing, least: 5),
                St(0.24f, high, Ease.Even, Beat.Swing, least: 10),
                St(0.14f, sunk, Ease.Out, Beat.Swing, least: 6),
                St(0.4f, With(sunk, (ref Pose p) => p.Drop = 8.6f), Ease.Out, least: 2),
                St(0.24f, RogueEase(rest, 0, 2), Ease.Both, least: 6));
        }

        // ---- The scarf and the other knife ----

        static readonly Rgba RogueCloth = Rgba.Hex("#6A4CB0"), RogueClothDark = Rgba.Hex("#3A2A5E"), RogueSteel = Rgba.Hex("#C4CEDC"), RogueSteelDark = Rgba.Hex("#5A6478");

        static partial void RogueWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            // Which way is behind them on the screen: the way a scabbard at the hip would lie.
            float bx = rig.SheathX, by = rig.SheathY;
            float nx = (rig.ShoulderR.X + rig.ShoulderL.X) / 2, ny = (rig.ShoulderR.Y + rig.ShoulderL.Y) / 2 - 1.2f;
            var scarf = new PixelImage(Size, Size);
            // Streaming when they lean into a run or a lunge, hanging when they stand.
            float out_ = Math.Max(0, Math.Min(1, 0.35f + pose.Lean * 0.09f + pose.Hop * 0.1f)), sway = pose.FootR.F * 0.22f;
            float midX = nx + bx * 4.5f, midY = ny + 1.5f - out_ * 1.2f + sway * 0.4f;
            float endX = nx + bx * (6 + 4 * out_), endY = ny + 4.5f - out_ * 4 - sway * 0.6f + by * 1.5f;
            Line(scarf, nx, ny, midX, midY, 0.7f, RogueCloth);
            Thin(scarf, midX, midY, endX, endY, RogueCloth);
            Thin(scarf, midX, midY + 1, endX - bx * 2, endY + 1.6f, RogueClothDark);
            layers.Add((rig.SheathDepth + (by < -0.2f ? 2 : by > 0.2f ? -2 : 0), 2, scarf));

            if (gear.Kind != HeroWeapon.Sword || gear.Shape == "gauntlet" || pose.Both > 0.5f) return;
            // The left hand's knife, the wrong way round as well: back along the forearm and a little down.
            var knife = new PixelImage(Size, Size);
            float kx = bx * 0.9f, ky = by * 0.5f + 0.45f, k = MathF.Sqrt(kx * kx + ky * ky);
            (kx, ky) = (kx / k, ky / k);
            Thin(knife, rig.HandL.X, rig.HandL.Y, rig.HandL.X + kx * 5, rig.HandL.Y + ky * 5, RogueSteel);
            Dot(knife, rig.HandL.X + kx * 5, rig.HandL.Y + ky * 5, RogueSteelDark);
            Dot(knife, rig.HandL.X - kx, rig.HandL.Y - ky, RogueClothDark);
            layers.Add((ArmDepth(rig.ShoulderL, rig.HandL), 0, knife));
        }
    }
}
