using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The monk's motions (Docs/PlayerMotion.md 4): the most postures of any class, each planted on the ground before the
    // hands go. The hands do it all: gauntlets stay on them, and any other weapon is slung on the back meanwhile
    // (MonkWear). Blows come in threes, two quick and one that stays.
    static partial class HeroArt
    {
        // The feet, the hips and the hands given; the right fist points where its forearm does when it wears a gauntlet,
        // and straight ahead when it is drawn in to the side.
        static Pose MonkPose(Pose from, Edit change)
        {
            var p = With(from, change);
            if (p.Empty > 0.5f)
            {
                p.Yaw = p.Pitch = 0;
                return p;
            }
            float s = p.HandR.S - 4.5f, f = p.HandR.F, u = p.HandR.U - 9;
            if (f < 3 && f > -2 && u < 1 && u > -4) (p.Yaw, p.Pitch) = (0, 0);
            else
            {
                p.Yaw = Math.Clamp(MathF.Atan2(-s, MathF.Max(0.01f, f)) / Deg, -80, 80);
                p.Pitch = MathF.Atan2(u, MathF.Sqrt(s * s + f * f)) / Deg;
            }
            return p;
        }

        // At ease: the left side a little ahead, an open palm before the chest, the right fist at the hip.
        static Pose MonkEase(Pose rest, HeroStyle style)
        {
            rest.Empty = style == HeroStyle.Gauntlet ? 0 : 1;
            return MonkPose(rest, (ref Pose p) =>
            {
                p.Both = p.Draw = p.Arrow = p.Glow = 0;
                p.HandR = V(5.2f, 0.8f, 6.2f);
                p.HandL = V(-2.6f, 5, 8.6f);
                p.Twist = -14;
                p.Lean = 0.5f;
                p.Drop = 1.2f;
                p.FootR = V(3, -2, 0);
                p.FootL = V(-2.6f, 2.2f, 0);
            });
        }

        // Both fists drawn in to the ribs over bent knees: what most blows start from.
        static Pose MonkCoil(Pose ease) => MonkPose(ease, (ref Pose p) =>
        {
            p.HandR = V(5.6f, -1.5f, 6.5f);
            p.HandL = V(-3, 4.5f, 8.5f);
            p.Twist = -36;
            p.Lean = 1;
            p.Drop = 3;
            p.FootR = V(3.4f, -3.5f, 0);
            p.FootL = V(-3, 3, 0);
        });

        // Low over the left leg and the right hand driven straight out, the left drawn back to the ribs.
        static Pose MonkRight(Pose ease) => MonkPose(ease, (ref Pose p) =>
        {
            p.HandR = V(2.5f, 9.5f, 9);
            p.HandL = V(-5.5f, -1, 6.5f);
            p.Twist = 34;
            p.Lean = 3;
            p.Drop = 2.5f;
            p.FootR = V(3.2f, -4, 0);
            p.FootL = V(-3, 4, 0);
        });

        // The other way about.
        static Pose MonkLeft(Pose ease) => MonkPose(ease, (ref Pose p) =>
        {
            p.HandR = V(5.5f, -1, 6.5f);
            p.HandL = V(-2.5f, 9.5f, 9.5f);
            p.Twist = -34;
            p.Lean = 3;
            p.Drop = 2.5f;
            p.FootR = V(3.2f, -4, 0);
            p.FootL = V(-3, 4, 0);
        });

        // The horse stance: feet wide, sunk between them.
        static Pose MonkHorse(Pose ease) => MonkPose(ease, (ref Pose p) =>
        {
            p.HandR = V(5.5f, 0.5f, 6);
            p.HandL = V(-5.5f, 0.5f, 6);
            p.Twist = 0;
            p.Lean = 0.5f;
            p.Drop = 4.5f;
            p.FootR = V(6, 0.5f, 0);
            p.FootL = V(-6, 0.5f, 0);
        });

        static Clip MonkBuild(Pose from, bool ease, params Stage[] stages)
        {
            var clip = Build(from, stages);
            clip.AtEase = ease;
            return clip;
        }

        static partial void MonkClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            var ease = MonkEase(rest, style);
            switch (what)
            {
                case OwnStand: clip = Standing(ease); break;
                case OwnWalk: clip = MonkWalk(ease); break;
                case OwnEase: clip = MonkSettle(rest, ease); break;
                case OwnHurt: clip = MonkHurt(ease); break;
                case OwnRoll: clip = MonkRoll(ease); break;
                case OwnAnswer: clip = MonkAnswer(ease); break;
                case "flurry_fist": clip = MonkFlurry(ease); break;
                case "deflect": clip = MonkDeflect(ease); break;
                case "beckon": clip = MonkBeckon(ease); break;
                case "afterimage_step": clip = MonkStep(ease); break;
                case "redirect": clip = MonkRedirect(ease); break;
                case "iron_mountain": clip = MonkMountain(ease); break;
                case "whirlwind_kick": clip = MonkWhirl(ease); break;
                case "collapse_fist": clip = MonkCollapse(ease); break;
                case "ki_wave": clip = MonkWave(ease); break;
                case "flow_stance": clip = MonkFlow(ease); break;
                case "ki_burst": clip = MonkBurst(ease); break;
                case "hundred_fists": clip = MonkHundred(ease); break;
                case "shadowless_step": clip = MonkShadowless(ease); break;
            }
        }

        // ---- What the monk does besides the skills ----

        // A springy walk, up on the toes, the fists kept by the ribs.
        static Clip MonkWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(MonkPose(ease, (ref Pose p) =>
                {
                    p.FootR = V(2.5f, 3.2f * swing, MathF.Max(0, lift) * 2);
                    p.FootL = V(-2.5f, -3.2f * swing, MathF.Max(0, -lift) * 2);
                    p.HandR = V(5.2f, 1 - swing * 2.4f, 6.4f - swing * 0.5f);
                    p.HandL = V(-5, 1.4f + swing * 2.4f, 6.6f + swing * 0.5f);
                    p.Twist = -9 * swing;
                    p.Lean = 1.2f;
                    p.Drop = 0.4f;
                    p.Hop = MathF.Abs(swing) > 0.8f ? 1 : 0;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // From the shared stance: a weapon is slung on the back over the right shoulder; gauntlets are knocked together.
        static Clip MonkSettle(Pose rest, Pose ease)
        {
            if (ease.Empty < 0.5f)
            {
                var knock = MonkPose(ease, (ref Pose p) => { p.HandR = V(1.5f, 4.5f, 8.5f); p.HandL = V(-1.5f, 4.5f, 8.5f); p.Twist = 0; p.Nod = 0.6f; });
                return MonkBuild(rest, true,
                    St(0.12f, knock, Ease.In, least: 3),
                    St(0.1f, knock, least: 1),
                    St(0.2f, ease, Ease.Both, least: 5));
            }
            var over = With(rest, (ref Pose p) => { p.HandR = V(4.5f, 0, 13.5f); p.Yaw = 175; p.Pitch = 40; p.Twist = -12; p.HandL = V(-4.5f, 2, 6.5f); p.Both = p.Draw = p.Arrow = p.Glow = 0; });
            var slung = MonkPose(over, (ref Pose p) => p.Empty = 1);
            return MonkBuild(rest, true,
                St(0.18f, over, Ease.Both, Beat.Swing, least: 4),
                St(0.02f, slung, least: 1),
                St(0.06f, slung, least: 1),
                St(0.22f, ease, Ease.Both, least: 5));
        }

        // Struck: rocked back over the rear leg, the arms closing before the face.
        static Clip MonkHurt(Pose ease)
        {
            var hit = MonkPose(ease, (ref Pose p) =>
            {
                p.Lean = -3; p.Drop = 2; p.Nod = 1; p.Shut = 1; p.Twist = 10;
                p.HandR = V(2.8f, 4, 10); p.HandL = V(-2.8f, 4, 9.5f);
                p.FootR = V(3, -3.5f, 0); p.FootL = V(-3, 1.5f, 0);
            });
            return MonkBuild(ease, true,
                St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                St(0.09f, With(hit, (ref Pose p) => { p.Lean = -2.4f; p.Drop = 1.6f; }), least: 2),
                St(0.12f, ease, Ease.Both, least: 5));
        }

        // Over one shoulder and up into the guard, low first.
        static Clip MonkRoll(Pose ease)
        {
            var dive = MonkPose(ease, (ref Pose p) =>
            {
                p.Roll = 50; p.Lean = 3; p.Drop = 5.5f; p.Nod = 2.5f; p.Twist = 0;
                p.HandR = V(3, 5, 3.5f); p.HandL = V(-3, 5, 3.5f);
                p.FootR = V(2.5f, -2, 0.5f); p.FootL = V(-2.5f, 0.5f, 0);
            });
            var tucked = MonkPose(dive, (ref Pose p) =>
            {
                p.Roll = 180; p.Lean = 0; p.Drop = 9; p.Nod = 4.5f; p.Hop = 1.5f;
                p.HandR = V(2.5f, 2.5f, 3); p.HandL = V(-2.5f, 2.5f, 3);
                p.FootR = V(1.5f, 1, 2); p.FootL = V(-1.5f, 1, 2);
            });
            var over = MonkPose(tucked, (ref Pose p) =>
            {
                p.Roll = 300; p.Drop = 8; p.Hop = 0; p.Nod = 4;
                p.FootR = V(2, 1.5f, 0.5f); p.FootL = V(-2, 0, 0.5f);
            });
            return MonkBuild(ease, true,
                St(0.05f, dive, Ease.Out, Beat.Swing, least: 2),
                St(0.09f, tucked, Ease.Even, Beat.Swing, least: 4),
                St(0.09f, over, Ease.Even, Beat.Swing, least: 4),
                St(0.07f, MonkPose(ease, (ref Pose p) => { p.Roll = 360; p.Drop = 2.4f; }), Ease.Out, Beat.Swing, least: 3),
                St(0.06f, With(ease, (ref Pose p) => p.Roll = 360), Ease.Both, least: 2));
        }

        // The blow that was slipped goes back where it came from: round on the heel and both palms through it.
        static Clip MonkAnswer(Pose ease)
        {
            var slipped = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(5.5f, 0, 7.5f); p.HandL = V(2, 4, 7);
                p.Twist = -58; p.Lean = -1; p.Drop = 3.5f;
                p.FootR = V(3, -4, 0); p.FootL = V(-3, 2, 0);
            });
            var push = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(2, 9.5f, 10); p.HandL = V(-1.6f, 8.5f, 7);
                p.Twist = 26; p.Lean = 4; p.Drop = 3.5f;
                p.FootR = V(3, 6, 0); p.FootL = V(-3, -5.5f, 0);
            });
            return MonkBuild(slipped, true,
                St(0.05f, push, Ease.In, Beat.Strike, least: 3),
                St(0.18f, With(push, (ref Pose p) => { p.Lean = 4.6f; p.Drop = 3.8f; }), Ease.Out, least: 3),
                St(0.2f, ease, Ease.Both, Beat.Swing, least: 6));
        }

        // ---- The skills ----

        // Right, left, and the right again with the whole step behind it: the third is the one that stays out.
        static Clip MonkFlurry(Pose ease)
        {
            var third = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(2.2f, 10, 9); p.HandL = V(-5.8f, -2.5f, 6.5f);
                p.Twist = 46; p.Lean = 4.5f; p.Drop = 3.8f;
                p.FootR = V(3, 7, 0); p.FootL = V(-3, -5, 0);
            });
            return MonkBuild(MonkCoil(ease), true,
                St(0.03f, MonkRight(ease), Ease.In, Beat.Strike, least: 2),
                St(0.03f, MonkRight(ease), least: 1),
                St(0.04f, MonkLeft(ease), Ease.In, Beat.Strike, least: 2),
                St(0.03f, MonkPose(MonkLeft(ease), (ref Pose p) => { p.FootR = V(3.2f, 0, 1.5f); p.Twist = -40; }), Ease.Out, least: 2),
                St(0.05f, third, Ease.In, Beat.Swing, least: 3),
                St(0.15f, With(third, (ref Pose p) => { p.Lean = 5; p.Twist = 49; }), Ease.Out, least: 2),
                St(0.18f, ease, Ease.Both, Beat.Swing, least: 6));
        }

        // The weight goes back onto the rear leg and the left palm wipes a half circle across, leading the blow by.
        static Clip MonkDeflect(Pose ease)
        {
            var back = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(4, 2, 7); p.HandL = V(2.5f, 6, 11);
                p.Twist = 30; p.Lean = -2; p.Drop = 2.5f;
                p.FootR = V(3.2f, -4, 0); p.FootL = V(-2.4f, 3, 0.8f);
            });
            var wiped = MonkPose(back, (ref Pose p) => { p.HandL = V(-6.5f, 4.5f, 9.5f); p.Twist = -30; p.Lean = -2.8f; p.Drop = 3; });
            var low = MonkPose(wiped, (ref Pose p) => { p.HandL = V(-5.5f, 3, 4.5f); p.HandR = V(3, 5.5f, 8.5f); p.Twist = -20; p.Lean = -2; });
            return MonkBuild(ease, true,
                St(0.05f, back, Ease.Out, Beat.Swing, least: 2),
                St(0.11f, wiped, Ease.Both, Beat.Swing, least: 4),
                St(0.12f, low, Ease.Both, Beat.Swing, least: 3),
                St(0.08f, low, least: 1),
                St(0.18f, ease, Ease.Both, least: 5));
        }

        // Side on, one hand out with the palm up: come here, and again.
        static Clip MonkBeckon(Pose ease)
        {
            var out_ = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(5.5f, -2, 6.5f); p.HandL = V(-2.5f, 9.5f, 8.5f);
                p.Twist = -52; p.Lean = -0.5f; p.Drop = 3.2f; p.Nod = -0.5f;
                p.FootR = V(3.2f, -4.5f, 0); p.FootL = V(-2.6f, 4, 0);
            });
            var curled = MonkPose(out_, (ref Pose p) => { p.HandL = V(-3, 5.5f, 11.5f); p.Lean = -1.4f; p.Drop = 2.6f; p.Nod = 0.8f; });
            return MonkBuild(ease, true,
                St(0.1f, out_, Ease.Out, Beat.Swing, least: 4),
                St(0.06f, out_, least: 1),
                St(0.07f, curled, Ease.Both, least: 3),
                St(0.07f, out_, Ease.Both, least: 3),
                St(0.07f, curled, Ease.Both, least: 3),
                St(0.12f, out_, Ease.Both, least: 3),
                St(0.18f, ease, Ease.Both, least: 5));
        }

        // Low and long as if still running, sliding to a stop on the outside foot, and up.
        static Clip MonkStep(Pose ease)
        {
            var run = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(6, -5.5f, 7); p.HandL = V(-6, -5, 6);
                p.Twist = 0; p.Lean = 6; p.Drop = 5; p.Nod = -1;
                p.FootR = V(2.5f, 6.5f, 0); p.FootL = V(-2.5f, -6.5f, 1);
            });
            var skid = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(6.5f, -4, 9.5f); p.HandL = V(-4, 6.5f, 4.5f);
                p.Twist = -34; p.Lean = -1.5f; p.Drop = 6; p.Nod = 0;
                p.FootR = V(4, -3.5f, 0); p.FootL = V(-3.5f, 8, 0);
            });
            return MonkBuild(run, true,
                St(0.05f, With(run, (ref Pose p) => p.Lean = 5), least: 2),
                St(0.07f, skid, Ease.Out, Beat.Swing, least: 4),
                St(0.14f, With(skid, (ref Pose p) => { p.FootL = V(-3.5f, 7.2f, 0); p.Drop = 5.5f; }), Ease.Out, least: 3),
                St(0.2f, ease, Ease.Both, Beat.Swing, least: 6));
        }

        // Sunk between wide feet, the arms turn a great ball over: what falls on it is carried round. For as long as the
        // stance lasts.
        static Clip MonkRedirect(Pose ease)
        {
            Pose Held(float turn, float twist, float drop) => MonkPose(MonkHorse(ease), (ref Pose p) =>
            {
                float a = turn * Deg, s = MathF.Cos(a), u = MathF.Sin(a);
                p.HandR = V(4.8f * s, 6.2f, 8.2f + 3.6f * u);
                p.HandL = V(-4.8f * s, 6.2f, 8.2f - 3.6f * u);
                p.Twist = twist;
                p.Drop = drop;
                p.Lean = 0;
            });
            return MonkBuild(ease, true,
                St(0.07f, Held(80, -26, 4), Ease.Out, Beat.Swing, least: 3),
                St(0.13f, Held(0, 0, 5), Ease.Even, Beat.Swing, least: 4),
                St(0.13f, Held(-80, 26, 4.4f), Ease.Even, Beat.Swing, least: 4),
                St(0.13f, Held(0, 0, 5), Ease.Even, Beat.Swing, least: 4),
                St(0.13f, Held(80, -26, 4.4f), Ease.Out, Beat.Swing, least: 4),
                St(0.08f, Held(80, -26, 4.8f), least: 1),
                St(0.2f, ease, Ease.Both, Beat.Swing, least: 6));
        }

        // The back of the shoulder driven in from a low run: the foot stamps, the body stops dead, side on and wide.
        static Clip MonkMountain(Pose ease)
        {
            var low = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(1, 3.5f, 5.5f); p.HandL = V(1.5f, 3.5f, 9);
                p.Twist = 44; p.Lean = 5.5f; p.Drop = 5; p.Nod = 1.5f;
                p.FootR = V(2.8f, 5.5f, 1.5f); p.FootL = V(-2.8f, -5, 0);
            });
            var struck = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(5.5f, 4.5f, 3.5f); p.HandL = V(-5.5f, -5.5f, 9.5f);
                p.Twist = 82; p.Lean = 5; p.Drop = 5.6f; p.Nod = 0;
                p.FootR = V(3.5f, 8.5f, 0); p.FootL = V(-3.5f, -5.5f, 0);
            });
            return MonkBuild(low, true,
                St(0.04f, struck, Ease.In, Beat.Strike, least: 3),
                St(0.05f, With(struck, (ref Pose p) => { p.Drop = 6.6f; p.Lean = 6; }), Ease.Out, least: 2),
                St(0.2f, struck, Ease.Out, least: 3),
                St(0.24f, ease, Ease.Both, Beat.Swing, least: 7));
        }

        // Off the ground and twice round with one leg out, down low with it still stretched to the side.
        static Clip MonkWhirl(Pose ease)
        {
            Pose Spun(float pivot, float hop) => MonkPose(ease, (ref Pose p) =>
            {
                p.Pivot = pivot; p.Hop = hop; p.Drop = -2.4f; p.Lean = -0.5f; p.Twist = -20;
                p.HandR = V(6.5f, -1.5f, 9); p.HandL = V(-6.5f, 2, 9.5f);
                p.FootR = V(4.5f, 8, 4.2f); p.FootL = V(-1.5f, -1, 0.6f);
            });
            var wound = MonkPose(ease, (ref Pose p) =>
            {
                p.Pivot = -70; p.Drop = 4; p.Twist = -30; p.Lean = 1;
                p.HandR = V(4, 4, 7); p.HandL = V(-6.5f, -2, 8);
                p.FootR = V(3, -3, 0); p.FootL = V(-3, 3, 0);
            });
            var landed = MonkPose(ease, (ref Pose p) =>
            {
                p.Pivot = 720; p.Drop = 6.2f; p.Lean = 1.5f; p.Twist = -24;
                p.HandR = V(6.5f, -3, 9.5f); p.HandL = V(-3.5f, 5.5f, 7);
                p.FootR = V(8.5f, 1.5f, 0); p.FootL = V(-2.5f, 0, 0);
            });
            var home = With(ease, (ref Pose p) => p.Pivot = 720);
            return MonkBuild(wound, true,
                St(0.05f, Spun(60, 2.5f), Ease.In, Beat.Strike, least: 3),
                St(0.15f, Spun(360, 4.5f), Ease.Even, Beat.Swing, least: 6),
                St(0.17f, Spun(660, 2.5f), Ease.Even, Beat.Swing, least: 6),
                St(0.05f, landed, Ease.Out, Beat.Swing, least: 3),
                St(0.16f, With(landed, (ref Pose p) => p.Drop = 5.8f), Ease.Out, least: 3),
                St(0.2f, home, Ease.Both, Beat.Swing, least: 6));
        }

        // Half a step and one fist, straight from the ground through the hip: everything stops with it, the breath goes
        // out, and the hands press down.
        static Clip MonkCollapse(Pose ease)
        {
            var drawn = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(5.8f, -3.5f, 5.5f); p.HandL = V(-1.5f, 7, 9);
                p.Twist = -60; p.Lean = 0; p.Drop = 4.5f;
                p.FootR = V(3.5f, -4, 0); p.FootL = V(-3, 3.5f, 1.5f);
            });
            var blow = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(1.2f, 10.5f, 8); p.HandL = V(-6, -4, 6);
                p.Twist = 54; p.Lean = 5.5f; p.Drop = 5.5f; p.Nod = -0.5f;
                p.FootR = V(3.2f, -7, 0); p.FootL = V(-3.2f, 7.5f, 0);
            });
            var breath = MonkPose(MonkHorse(ease), (ref Pose p) => { p.HandR = V(3.5f, 4, 9); p.HandL = V(-3.5f, 4, 9); p.Drop = 2; p.FootR = V(4, -1.5f, 0); p.FootL = V(-4, 2, 0); p.Shut = 1; });
            var pressed = MonkPose(breath, (ref Pose p) => { p.HandR.U = 4.5f; p.HandL.U = 4.5f; p.Drop = 3.2f; });
            return MonkBuild(drawn, true,
                St(0.03f, With(drawn, (ref Pose p) => { p.Twist = -64; p.Drop = 5; }), least: 1),
                St(0.03f, blow, Ease.In, Beat.Strike, least: 2),
                St(0.05f, With(blow, (ref Pose p) => { p.Lean = 6.5f; p.Drop = 6.3f; }), Ease.Out, least: 2),
                St(0.25f, blow, Ease.Out, least: 3),
                St(0.16f, breath, Ease.Both, Beat.Swing, least: 5),
                St(0.16f, pressed, Ease.Both, least: 4),
                St(0.16f, ease, Ease.Both, least: 5));
        }

        // The hands cupped at the hip round a light, and both palms out: pushed back along the floor by what they let go.
        static Clip MonkWave(Pose ease)
        {
            var cupped = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(6, -2.5f, 6.5f); p.HandL = V(4, 0.5f, 5);
                p.Twist = -58; p.Lean = 0; p.Drop = 4.5f;
                p.FootR = V(3.4f, -4.5f, 0); p.FootL = V(-3.4f, 4, 0);
            });
            var out_ = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(1.8f, 9.5f, 9.8f); p.HandL = V(-1.8f, 9.5f, 7.6f);
                p.Twist = 6; p.Lean = 5; p.Drop = 4.6f; p.Nod = -0.5f;
                p.FootR = V(3.4f, -6, 0); p.FootL = V(-3.4f, 6.5f, 0);
            });
            var shoved = With(out_, (ref Pose p) => { p.Shift = 0; p.Lean = 2.8f; p.FootR = V(3.4f, -7.5f, 0); p.FootL = V(-3.4f, 5, 0); p.HandR.F = 9; p.HandL.F = 9; });
            return MonkBuild(cupped, true,
                St(0.03f, With(cupped, (ref Pose p) => p.Drop = 5), least: 1),
                St(0.03f, out_, Ease.In, Beat.Strike, least: 2),
                St(0.34f, shoved, Ease.Out, least: 6),
                St(0.22f, ease, Ease.Both, Beat.Swing, least: 6));
        }

        // A breath: the arms open and rise round to meet overhead, sink before the chest with the knees, and the guard
        // snaps up.
        static Clip MonkFlow(Pose ease)
        {
            var open = MonkPose(MonkHorse(ease), (ref Pose p) => { p.HandR = V(8, 1, 8); p.HandL = V(-8, 1, 8); p.Drop = 1.5f; p.FootR = V(4.5f, 0.5f, 0); p.FootL = V(-4.5f, 0.5f, 0); p.Nod = -0.6f; });
            var above = MonkPose(open, (ref Pose p) => { p.HandR = V(2.2f, 2.5f, 15.5f); p.HandL = V(-2.2f, 2.5f, 15.5f); p.Drop = -1; p.Shut = 1; p.Nod = -1; });
            var sunk = MonkPose(MonkHorse(ease), (ref Pose p) => { p.HandR = V(2.4f, 5.5f, 6); p.HandL = V(-2.4f, 5.5f, 6); p.Shut = 1; p.Nod = 0.8f; });
            var set = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(4.5f, 2.5f, 11); p.HandL = V(-2.5f, 8, 9.5f); p.Twist = -40; p.Drop = 4; p.Lean = 1.5f;
                p.FootR = V(3.5f, -4.5f, 0); p.FootL = V(-3, 4.5f, 0);
            });
            return MonkBuild(ease, true,
                St(0.12f, open, Ease.Both, Beat.Swing, least: 4),
                St(0.16f, above, Ease.Both, Beat.Swing, least: 5),
                St(0.24f, sunk, Ease.Both, Beat.Swing, least: 7),
                St(0.1f, sunk, least: 1),
                St(0.06f, set, Ease.In, Beat.Swing, least: 3),
                St(0.2f, With(set, (ref Pose p) => p.Drop = 3.6f), Ease.Out, least: 3),
                St(0.2f, ease, Ease.Both, least: 5));
        }

        // Folded up small round it, and flung open: arms, chest and chin, the feet off the ground for a moment.
        static Clip MonkBurst(Pose ease)
        {
            var folded = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(-1.5f, 4.5f, 9.5f); p.HandL = V(1.5f, 4.8f, 8.5f);
                p.Twist = 0; p.Lean = 2.5f; p.Drop = 6.5f; p.Nod = 2.5f; p.Shut = 1;
                p.FootR = V(4, 0.5f, 0); p.FootL = V(-4, 0.5f, 0);
            });
            var open = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(8.5f, -1.5f, 12); p.HandL = V(-8.5f, -1.5f, 12);
                p.Twist = 0; p.Lean = -2; p.Drop = -1.5f; p.Hop = 3; p.Nod = -1.5f; p.Shut = 0;
                p.FootR = V(4.5f, -0.5f, 0); p.FootL = V(-4.5f, -0.5f, 0);
            });
            var landed = MonkPose(MonkHorse(ease), (ref Pose p) => { p.HandR = V(7, 0.5f, 5); p.HandL = V(-7, 0.5f, 5); p.Drop = 5.5f; p.Lean = 1; p.Nod = 0.5f; });
            return MonkBuild(folded, true,
                St(0.03f, With(folded, (ref Pose p) => p.Drop = 7), least: 1),
                St(0.03f, open, Ease.In, Beat.Strike, least: 2),
                St(0.18f, With(open, (ref Pose p) => { p.Hop = 4; p.HandR.U = 13; p.HandL.U = 13; }), Ease.Out, least: 4),
                St(0.08f, landed, Ease.In, Beat.Swing, least: 3),
                St(0.18f, With(landed, (ref Pose p) => p.Drop = 4.8f), Ease.Out, least: 3),
                St(0.22f, ease, Ease.Both, Beat.Swing, least: 6));
        }

        // Two seconds of fists: ten a second, right and left, high, middle and low, the body turning over planted feet
        // that work forward bit by bit. Then drawn all the way back, and one more.
        static Clip MonkHundred(Pose ease)
        {
            var stages = new List<Stage>();
            for (int i = 0; i < 19; i++)
            {
                bool right = i % 2 == 0;
                float high = (i % 3) switch { 0 => 9, 1 => 11.5f, _ => 6.5f }, aside = 1.5f + (i * 7 % 5 - 2) * 0.9f, deep = 3 + i % 4 * 0.4f, ahead = i % 6 < 3 ? 0 : 1;
                var blow = MonkPose(right ? MonkRight(ease) : MonkLeft(ease), (ref Pose p) =>
                {
                    if (right) p.HandR = V(aside, 9.8f, high); else p.HandL = V(-aside, 9.8f, high);
                    p.Drop = deep + 1; p.Lean = 3.5f + (i % 3) * 0.4f;
                    p.FootR = V(3.8f, -4.5f + ahead, 0); p.FootL = V(-3.6f, 5 + ahead, 0);
                });
                stages.Add(St(i == 0 ? 0.03f : 0.045f, blow, Ease.In, i == 0 ? Beat.Strike : Beat.Swing, least: 2));
                stages.Add(St(i == 0 ? 0.07f : 0.055f, With(blow, (ref Pose p) => p.Twist *= 0.8f), least: 1));
            }
            var drawn = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(6.5f, -5, 8); p.HandL = V(-2, 7.5f, 9);
                p.Twist = -74; p.Lean = -1.5f; p.Drop = 4; p.Shut = 1;
                p.FootR = V(3.6f, -4.5f, 0); p.FootL = V(-3.4f, 4, 2.5f);
            });
            var last = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(1, 11, 9); p.HandL = V(-6.5f, -5, 7);
                p.Twist = 62; p.Lean = 7; p.Drop = 6; p.Nod = -0.5f;
                p.FootR = V(3.4f, -8, 0); p.FootL = V(-3.4f, 8.5f, 0);
            });
            var bow = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(1, 5, 9); p.HandL = V(-1, 5, 9); p.Twist = 0; p.Lean = 1.5f; p.Drop = 0; p.Nod = 1.5f; p.Shut = 1;
                p.FootR = V(2.6f, 0, 0); p.FootL = V(-2.6f, 0, 0);
            });
            stages.Add(St(0.13f, drawn, Ease.Out, Beat.Swing, least: 4));
            stages.Add(St(0.04f, last, Ease.In, Beat.Swing, least: 3));
            stages.Add(St(0.06f, With(last, (ref Pose p) => { p.Lean = 8; p.Drop = 6.8f; }), Ease.Out, least: 2));
            stages.Add(St(0.4f, last, Ease.Out, least: 4));
            stages.Add(St(0.24f, bow, Ease.Both, Beat.Swing, least: 7));
            stages.Add(St(0.3f, bow, least: 1));
            stages.Add(St(0.2f, ease, Ease.Both, least: 5));
            return MonkBuild(MonkCoil(ease), true, stages.ToArray());
        }

        // Six postures in the time of two, each cut short by the next, and the seventh perfectly still: one leg drawn up,
        // the arms spread, waiting for whoever comes.
        static Clip MonkShadowless(Pose ease)
        {
            var low = MonkPose(ease, (ref Pose p) =>
            {
                p.HandR = V(6, -4, 10); p.HandL = V(-3, 6, 4); p.Twist = -30; p.Lean = 1; p.Drop = 6.5f;
                p.FootR = V(3, -3, 0); p.FootL = V(-4, 8.5f, 0);
            });
            var kick = MonkPose(ease, (ref Pose p) =>
            {
                p.Pivot = 90; p.HandR = V(5, -3, 8); p.HandL = V(-5, 3, 9); p.Twist = 20; p.Lean = -3; p.Drop = -2.4f;
                p.FootR = V(2, 8, 4.5f); p.FootL = V(-1.5f, -1, 0);
            });
            var palms = MonkPose(MonkHorse(ease), (ref Pose p) => { p.Pivot = 180; p.HandR = V(9, 2, 9); p.HandL = V(-9, 2, 9); });
            var elbow = MonkPose(ease, (ref Pose p) =>
            {
                p.Pivot = 270; p.HandR = V(2.5f, 5, 11); p.HandL = V(-5, -3, 6); p.Twist = 60; p.Lean = 4; p.Drop = 4;
                p.FootR = V(3, 6, 0); p.FootL = V(-3, -5, 0);
            });
            var rise = MonkPose(ease, (ref Pose p) =>
            {
                p.Pivot = 330; p.HandR = V(2, 5, 15.5f); p.HandL = V(-5.5f, -2, 6); p.Twist = 40; p.Drop = -1.5f; p.Hop = 3;
                p.FootR = V(2.5f, 1.5f, 1); p.FootL = V(-2.5f, 2.5f, 3);
            });
            var crane = MonkPose(ease, (ref Pose p) =>
            {
                p.Pivot = 360; p.HandR = V(8, 1.5f, 13); p.HandL = V(-8, 2.5f, 12); p.Twist = 0; p.Lean = 0; p.Drop = -0.8f; p.Shut = 1;
                p.FootR = V(1.2f, 0, 0); p.FootL = V(-2, 3.5f, 3.4f);
            });
            var home = With(ease, (ref Pose p) => p.Pivot = 360);
            return MonkBuild(MonkCoil(ease), true,
                St(0.05f, low, Ease.In, Beat.Strike, least: 2), St(0.06f, low, least: 1),
                St(0.05f, kick, Ease.In, Beat.Swing, least: 3), St(0.06f, kick, least: 1),
                St(0.05f, palms, Ease.In, Beat.Swing, least: 3), St(0.06f, palms, least: 1),
                St(0.05f, elbow, Ease.In, Beat.Swing, least: 3), St(0.06f, elbow, least: 1),
                St(0.05f, rise, Ease.In, Beat.Swing, least: 3), St(0.06f, rise, least: 1),
                St(0.1f, crane, Ease.Out, Beat.Swing, least: 4),
                St(0.55f, With(crane, (ref Pose p) => { p.HandR.U = 11.5f; p.HandL.U = 10.5f; p.Drop = -0.3f; }), Ease.Both, least: 5),
                St(0.22f, home, Ease.Both, Beat.Swing, least: 6));
        }

        // ---- What the monk wears ----

        static readonly Rgba MonkSash = Rgba.Hex("#E08A2E"), MonkSashLight = Rgba.Hex("#FFC860"), MonkSashDark = Rgba.Hex("#A4551F");

        // The two tails of the sash, tied behind and lifted by what the body does; and, while the hands are empty, the
        // weapon slung across the back.
        static partial void MonkWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            // Which way the trunk faces, from the line of the shoulders.
            float rx = rig.ShoulderR.X - rig.ShoulderL.X, ry = rig.ShoulderR.Depth - rig.ShoulderL.Depth, wide = MathF.Sqrt(rx * rx + ry * ry);
            if (wide < 0.01f) return;
            rx /= wide;
            ry /= wide;
            float fx = -ry, fy = rx, midX = (rig.ShoulderR.X + rig.ShoulderL.X) / 2, midY = (rig.ShoulderR.Y + rig.ShoulderL.Y) / 2;
            // Behind the body unless the back is turned to the viewer.
            float depth = 1.4f - fy * 3;

            // The tails: out behind, higher the more the body turns, leans or leaves the floor.
            var sash = new PixelImage(Size, Size);
            float lift = Math.Clamp(MathF.Abs(pose.Twist) / 40 + MathF.Max(0, pose.Hop) / 3 + MathF.Abs(pose.Lean) / 6, 0, 2.2f), sway = Math.Clamp(-pose.Twist / 30, -1.5f, 1.5f);
            // The knot sits over the left hip, so from the front the tails hang beside the leg, not between the two.
            float knotX = midX - fx * 2.8f - rx * 3.6f, knotY = rig.HipY - 0.5f;
            for (int k = 0; k < 2; k++)
            {
                float away = 0.6f + lift * 1.5f + k * 0.8f, down = 4.2f - lift * 1.4f - k * 1.4f;
                float x1 = knotX - fx * away - rx * (0.6f + k * 0.9f + lift * 0.8f - sway), y1 = knotY + down - MathF.Max(0, fy) * 0.5f;
                Thin(sash, knotX, knotY, x1, y1, k == 0 ? MonkSash : MonkSashDark);
                Dot(sash, x1, y1, MonkSashLight);
            }
            layers.Add((depth, 0, sash));

            if (gear.Kind == HeroWeapon.None || gear.Shape == "gauntlet" || gear.Shape == "boomerang" || pose.Empty < 0.99f) return;
            var slung = new PixelImage(Size, Size);
            float wx = -rx * 0.62f - fx * 0.12f, wy = 0.8f, length = MathF.Sqrt(wx * wx + wy * wy);
            var bare = pose;
            bare.Glow = bare.Draw = bare.Arrow = 0;
            Weapon(slung, gear, midX - fx * 3.2f + rx * 3.4f, midY - 2.6f, wx / length, wy / length, 1, bare, midX - fx * 3.2f, midY + 3);
            // Over the back when it is turned this way, but never over the face: the grip stays behind the head unless the
            // head is turned away too.
            if (depth <= Behind && rig.HeadLook != Look.Up)
                for (int y = 0; y < Math.Min(Size, HeadY + (int)MathF.Round(rig.HeadDy) + 9); y++)
                    for (int x = 0; x < Size; x++) slung[x, y] = default;
            layers.Add((depth + 0.05f, 0, slung));
        }
    }
}
