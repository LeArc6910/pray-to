using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The samurai's motions (Docs/PlayerMotion.md 4): stillness, one line, and the click of the guard. A scabbard hangs
    // at the left hip all the time; at ease the sword is in it. A drawing cut goes from there and back into it, so most
    // of a skill's time is its end: the blade held where it stopped, then home.
    static partial class HeroArt
    {
        // At ease: the sword in its scabbard, the left hand resting on its mouth, the right arm hanging.
        static Pose SamuraiEase(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.Sheathed = 1;
            p.Loose = 1;
            p.HandR = V(5.8f, 0.5f, 4.6f);
            p.HandL = V(-5, 2.8f, 5.6f);
            p.Yaw = 157;
            p.Pitch = -14;
        });

        // Ready to draw: low over the leading right foot, the right shoulder round, the hand on the hilt, eyes ahead.
        static Pose SamuraiReady(Pose rest) => With(SamuraiEase(rest), (ref Pose p) =>
        {
            p.Loose = 0;
            p.Twist = 32;
            p.Head = 0;
            p.Lean = 2.5f;
            p.Drop = 3;
            p.HandL = V(-5, 2, 5.5f);
            p.FootR = V(3, 4.5f, 0);
            p.FootL = V(-3, -4, 0);
        });

        // The hilt pushed out by the thumb, a hand's width of steel showing.
        static Pose SamuraiLoosed(Pose rest) => With(SamuraiReady(rest), (ref Pose p) =>
        {
            p.Sheathed = 0.6f;
            p.Twist = 24;
            p.Lean = 3;
        });

        // Where a level drawing cut stops: the arm out to the right, the blade past ahead, the left hand back with the
        // scabbard.
        static Pose SamuraiCut(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(8.5f, 4, 8);
            p.HandL = V(-6, -1.5f, 5);
            p.Yaw = -52;
            p.Pitch = 6;
            p.Twist = -28;
            p.Lean = 3;
            p.Drop = 3.5f;
            p.FootR = V(3, 6, 0);
            p.FootL = V(-3, -5, 0);
        });

        // The flick that throws the blood off, down to the right.
        static Pose SamuraiFlick(Pose rest) => With(SamuraiCut(rest), (ref Pose p) =>
        {
            p.HandR = V(8.5f, 1, 5);
            p.Yaw = -75;
            p.Pitch = -30;
            p.Twist = -18;
            p.Lean = 1;
            p.Drop = 2;
        });

        // The blade's back laid on the scabbard's mouth, about to slide home.
        static Pose SamuraiHome(Pose rest) => With(SamuraiReady(rest), (ref Pose p) =>
        {
            p.Sheathed = 0.35f;
            p.Twist = 20;
            p.Lean = 1;
            p.Drop = 2;
        });

        // From wherever a cut ended: flicked, laid on the mouth, slid home slowly, the click, and up at ease.
        static Stage[] SamuraiPutUp(Pose rest, float flick = 0.08f, float slide = 0.16f, float held = 0.06f)
        {
            var home = SamuraiHome(rest);
            var shut = With(home, (ref Pose p) => { p.Sheathed = 1; p.Drop = 2.4f; p.Nod = 0.8f; });
            return new[]
            {
                St(flick, SamuraiFlick(rest), Ease.Out, Beat.Swing, least: 2),
                St(0.05f, home, Ease.In, Beat.Swing, least: 2),
                St(slide, With(home, (ref Pose p) => p.Sheathed = 0.92f), Ease.Out, least: 4),
                St(0.03f, shut, Ease.In, least: 1),
                St(held, shut, least: 1),
                St(0.16f, SamuraiEase(rest), Ease.Both, least: 5),
            };
        }

        static Clip SamuraiBuild(Pose from, bool ease, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = ease;
            return clip;
        }

        static Stage[] Then(params Stage[] stages) => stages;

        static partial void SamuraiClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // The scabbard is a sword's: with anything else in hand the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Sword) return;
            var ease = SamuraiEase(rest);
            var ready = SamuraiReady(rest);
            var loosed = SamuraiLoosed(rest);
            var cut = SamuraiCut(rest);
            switch (what)
            {
                case OwnStand: clip = Standing(ease); break;
                case OwnWalk: clip = SamuraiWalk(ease); break;
                case OwnEase:
                {
                    var before = With(rest, (ref Pose p) => { p.HandR = V(5, 4, 8); p.Yaw = -10; p.Pitch = 40; });
                    clip = SamuraiBuild(rest, true, Then(
                        St(0.12f, before, Ease.Both, least: 3),
                        St(0.1f, With(SamuraiHome(rest), (ref Pose p) => { p.Drop = 0.5f; p.Lean = 0.5f; p.FootR = rest.FootR; p.FootL = rest.FootL; }), Ease.In, Beat.Swing, least: 3),
                        St(0.2f, With(SamuraiHome(rest), (ref Pose p) => { p.Sheathed = 0.95f; p.Drop = 0.5f; p.Lean = 0.5f; p.FootR = rest.FootR; p.FootL = rest.FootL; }), Ease.Out, least: 5),
                        St(0.05f, With(ease, (ref Pose p) => { p.Loose = 0; p.Nod = 0.6f; p.Twist = 12; }), least: 2),
                        St(0.15f, ease, Ease.Both, least: 4)));
                    break;
                }
                case OwnAnswer: clip = SamuraiAnswer(rest); break;
                case OwnHurt:
                {
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.Lean = -3; p.Drop = 1.5f; p.Nod = 1; p.Shut = 1; p.Loose = 0; p.Twist = 14;
                        p.FootR = V(3, -2.5f, 0); p.FootL = V(-3, 1, 0);
                    });
                    clip = SamuraiBuild(ease, true, Then(
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.09f, With(hit, (ref Pose p) => { p.Lean = -2.5f; p.Drop = 1; }), least: 2),
                        St(0.12f, ease, Ease.Both, least: 5)));
                    break;
                }
                case OwnRoll: clip = SamuraiRoll(ease); break;
                case "iaido": clip = SamuraiIaido(rest); break;
                case "sheathe": clip = SamuraiSheathe(rest); break;
                case "waning_moon": clip = SamuraiMoon(rest); break;
                case "retreat_slash": clip = SamuraiRetreat(rest); break;
                case "foresight": clip = SamuraiForesight(rest); break;
                case "gale_slash": clip = SamuraiGale(rest); break;
                case "blossom_cut": clip = SamuraiBlossom(rest); break;
                case "still_water": clip = SamuraiStill(rest); break;
                case "flying_swallow": clip = SamuraiSwallow(rest); break;
                case "triple_draw": clip = SamuraiTriple(rest); break;
                case "no_mind": clip = SamuraiNoMind(rest); break;
                case "issen": clip = SamuraiIssen(rest); break;
                case "senbonzakura": clip = SamuraiSenbon(rest); break;
            }
        }

        // Walking at ease: the left hand stays on the scabbard, the right arm swings by itself.
        static Clip SamuraiWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(2.5f, 3 * swing, MathF.Max(0, lift) * 1.6f);
                    p.FootL = V(-2.5f, -3 * swing, MathF.Max(0, -lift) * 1.6f);
                    p.HandR.F -= swing * 2.6f;
                    p.HandR.U += MathF.Abs(swing) * 0.6f;
                    p.Twist = -6 * swing;
                    p.Lean = 1;
                    p.Hop = MathF.Abs(swing) > 0.8f ? 1 : 0;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        static Clip SamuraiRoll(Pose ease)
        {
            var dive = With(ease, (ref Pose p) =>
            {
                p.Roll = 50; p.Lean = 2.5f; p.Drop = 5.5f; p.Nod = 2.5f;
                p.HandR = V(3.5f, 4, 4);
                p.FootR = V(2.5f, -1.5f, 0.5f);
                p.FootL = V(-2.5f, 0.5f, 0);
            });
            var tucked = With(dive, (ref Pose p) =>
            {
                p.Roll = 180; p.Lean = 0; p.Drop = 9; p.Nod = 4.5f; p.Hop = 1.5f;
                p.HandR = V(2.5f, 2.5f, 3);
                p.FootR = V(1.5f, 1, 2);
                p.FootL = V(-1.5f, 1, 2);
            });
            var over = With(tucked, (ref Pose p) =>
            {
                p.Roll = 300; p.Drop = 8; p.Hop = 0; p.Nod = 4;
                p.FootR = V(2, 1.5f, 0.5f);
                p.FootL = V(-2, 0, 0.5f);
            });
            return SamuraiBuild(ease, true, Then(
                St(0.05f, dive, Ease.Out, Beat.Swing, least: 2),
                St(0.09f, tucked, Ease.Even, Beat.Swing, least: 4),
                St(0.09f, over, Ease.Even, Beat.Swing, least: 4),
                St(0.07f, With(ease, (ref Pose p) => p.Roll = 360), Ease.Out, Beat.Swing, least: 3)));
        }

        // Drawn and cut in one: ready for a blink, the blade out level across, held, flicked and home.
        static Clip SamuraiIaido(Pose rest)
        {
            var cut = SamuraiCut(rest);
            return SamuraiBuild(SamuraiReady(rest), true, Then(
                St(0.03f, SamuraiLoosed(rest), Ease.In, Beat.Swing, least: 1),
                St(0.03f, cut, Ease.Even, Beat.Strike, least: 2),
                St(0.12f, With(cut, (ref Pose p) => { p.HandR = V(8.8f, 3, 7.6f); p.Yaw = -62; p.Drop = 3.2f; p.Twist = -31; }), Ease.Out, least: 3)),
                SamuraiPutUp(rest));
        }

        // The blade stood up before the face in both hands, turned over and put away with great care: the click, a bow of
        // the head, and the low stance from which the first draw is the stronger.
        static Clip SamuraiSheathe(Pose rest)
        {
            var upright = With(rest, (ref Pose p) =>
            {
                p.HandR = V(1, 5, 9); p.HandL = V(-1.5f, 4.5f, 7.5f);
                p.Yaw = 0; p.Pitch = 88; p.Both = 1; p.Lean = 0.5f; p.Drop = 1;
                p.FootR = V(3, 2, 0); p.FootL = V(-3, -2, 0);
            });
            var home = With(SamuraiHome(rest), (ref Pose p) => { p.Drop = 1; p.Lean = 0.5f; });
            var shut = With(SamuraiReady(rest), (ref Pose p) => { p.Nod = 1.5f; p.Shut = 1; });
            return SamuraiBuild(rest, true, Then(
                St(0.1f, upright, Ease.Out, Beat.Swing, least: 3),
                St(0.14f, With(upright, (ref Pose p) => p.Drop = 1.4f), least: 2),
                St(0.1f, home, Ease.In, Beat.Swing, least: 3),
                St(0.26f, With(home, (ref Pose p) => { p.Sheathed = 0.94f; p.Drop = 2.2f; p.Lean = 1.6f; }), Ease.Out, least: 7),
                St(0.05f, shut, Ease.In, least: 2),
                St(0.2f, shut, least: 2),
                St(0.12f, SamuraiReady(rest), Ease.Both, least: 2),
                St(0.18f, SamuraiEase(rest), Ease.Both, least: 5)));
        }

        // Three moons: across from the scabbard, back over from the right, and the last one down from overhead with a
        // step, each slower to end than the one before.
        static Clip SamuraiMoon(Pose rest)
        {
            var first = SamuraiCut(rest);
            var wound = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7, -1, 10); p.HandL = V(-3, 3, 8); p.Yaw = -120; p.Pitch = 30; p.Twist = -34; p.Lean = 1; p.Drop = 2;
                p.FootR = V(3, 2, 0); p.FootL = V(-3, -2, 0);
            });
            var second = With(rest, (ref Pose p) =>
            {
                p.HandR = V(-3, 6, 7); p.HandL = V(-6, 0, 6); p.Yaw = 80; p.Pitch = 4; p.Twist = 34; p.Lean = 3; p.Drop = 2.5f;
                p.FootR = V(3, -2, 0); p.FootL = V(-3, 5, 0);
            });
            var raised = With(rest, (ref Pose p) =>
            {
                p.HandR = V(1.5f, 0, 14); p.HandL = V(-1.5f, 0, 13); p.Yaw = 160; p.Pitch = 60; p.Both = 1; p.Twist = 6; p.Lean = -1.5f; p.Drop = -1.5f; p.Hop = 0.8f;
                p.FootR = V(3, 2, 1); p.FootL = V(-3, 0, 0);
            });
            var down = With(rest, (ref Pose p) =>
            {
                p.HandR = V(1, 7, 4.5f); p.HandL = V(-1.5f, 6, 4.5f); p.Yaw = 0; p.Pitch = -24; p.Both = 1; p.Lean = 4; p.Drop = 4.5f;
                p.FootR = V(3, 6.5f, 0); p.FootL = V(-3, -4.5f, 0);
            });
            return SamuraiBuild(SamuraiLoosed(rest), true, Then(
                St(0.05f, first, Ease.Even, Beat.Strike, least: 2),
                St(0.05f, wound, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, second, Ease.Even, Beat.Swing, least: 3),
                St(0.08f, raised, Ease.Out, Beat.Swing, least: 3),
                St(0.05f, down, Ease.In, Beat.Swing, least: 3),
                St(0.16f, With(down, (ref Pose p) => { p.Pitch = -28; p.Drop = 4.8f; }), Ease.Out, least: 3)),
                SamuraiPutUp(rest, 0.1f));
        }

        // Cut upward while already leaving: thrown back off the leading foot, down low with the blade trailing behind.
        static Clip SamuraiRetreat(Pose rest)
        {
            var up = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6, 5, 12.5f); p.HandL = V(-6, 0, 6); p.Yaw = -30; p.Pitch = 58; p.Twist = -22; p.Lean = -2.5f; p.Drop = -1; p.Hop = 3;
                p.FootR = V(3, 4.5f, 1); p.FootL = V(-3, 0.5f, 0);
            });
            var air = With(up, (ref Pose p) => { p.HandR = V(8, 1, 10); p.Yaw = -80; p.Pitch = 40; p.Hop = 3.5f; p.Lean = -3.5f; p.Drop = 1; p.FootR = V(3, 5, 1); p.FootL = V(-3, 2, 0); });
            var landed = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8.5f, -3, 6); p.HandL = V(-5, 5, 5); p.Yaw = -140; p.Pitch = 8; p.Twist = -30; p.Lean = 3; p.Drop = 5;
                p.FootR = V(3, -5, 0); p.FootL = V(-3, 4.5f, 0);
            });
            return SamuraiBuild(SamuraiLoosed(rest), true, Then(
                St(0.04f, up, Ease.Out, Beat.Strike, least: 2),
                St(0.11f, air, Ease.Out, Beat.Swing, least: 4),
                St(0.06f, landed, Ease.In, Beat.Swing, least: 3),
                St(0.14f, With(landed, (ref Pose p) => { p.Drop = 4.4f; p.HandR = V(8.5f, -2.5f, 6); p.FootR = V(3, -5.5f, 0); }), Ease.Out, least: 3)),
                SamuraiPutUp(rest, 0.09f, 0.14f));
        }

        // The blade level before the eyes, its tip on the foe.
        static Pose SamuraiKept(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(6.5f, -1, 11.5f); p.HandL = V(-1, 4.5f, 10.5f); p.Yaw = 12; p.Pitch = 2; p.Twist = -38; p.Lean = -0.5f; p.Drop = 3;
            p.FootR = V(3, -4, 0); p.FootL = V(-3, 4, 0);
        });

        // Waiting to be struck at: nothing moving but a breath.
        static Clip SamuraiForesight(Pose rest)
        {
            var kept = SamuraiKept(rest);
            return SamuraiBuild(rest, false, Then(
                St(0.09f, kept, Ease.Out, Beat.Swing, least: 3),
                St(0.22f, With(kept, (ref Pose p) => { p.Drop = 3.6f; p.HandR.U = 11; p.HandL.U = 10; }), Ease.Out, least: 3),
                St(0.22f, kept, Ease.Both, least: 3),
                St(0.16f, rest, Ease.Both, Beat.Swing, least: 5)));
        }

        // The blow turned aside, and two cuts through it that cross: across to the right with the back foot coming through,
        // and up from there to the left; then home, as after any drawing cut.
        static Clip SamuraiAnswer(Pose rest)
        {
            var across = With(SamuraiCut(rest), (ref Pose p) => { p.HandR = V(8.5f, 3, 6); p.Yaw = -62; p.Pitch = -10; p.Lean = 4.5f; p.Drop = 4.5f; p.FootR = V(3, 7, 0); p.FootL = V(-3, -5, 0); });
            var up = With(across, (ref Pose p) => { p.HandR = V(0, 7, 13); p.HandL = V(-6, 0, 6); p.Yaw = 48; p.Pitch = 34; p.Twist = 30; p.Lean = 3; p.Drop = 2.5f; });
            return SamuraiBuild(SamuraiKept(rest), true, Then(
                St(0.04f, across, Ease.Out, Beat.Strike, least: 3),
                St(0.05f, With(across, (ref Pose p) => p.Drop = 4.8f), Ease.Out, least: 2),
                St(0.07f, up, Ease.Out, Beat.Swing, least: 4),
                St(0.16f, With(up, (ref Pose p) => { p.HandR.U = 12.4f; p.Drop = 2.8f; }), Ease.Out, least: 3),
                St(0.12f, With(SamuraiCut(rest), (ref Pose p) => p.Drop = 2.5f), Ease.Both, Beat.Swing, least: 4)),
                SamuraiPutUp(rest, 0.07f, 0.14f));
        }

        // Gone and already there: low and long past the foe, the back to it, the blade still out behind; it goes home
        // before the cuts open.
        static Clip SamuraiGale(Pose rest)
        {
            var through = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8.5f, 1.5f, 7); p.HandL = V(-6, -4, 6); p.Yaw = -95; p.Pitch = 4; p.Twist = -30; p.Lean = 6; p.Drop = 5.5f; p.Nod = 0.5f;
                p.FootR = V(3, 8, 0); p.FootL = V(-3, -7, 0);
            });
            var stopped = With(through, (ref Pose p) => { p.HandR = V(8.5f, -2, 7.5f); p.Yaw = -128; p.Pitch = 10; p.Lean = 4; p.Drop = 5; p.FootR = V(3, 6.5f, 0); p.FootL = V(-3, -6, 0); });
            return SamuraiBuild(SamuraiLoosed(rest), true, Then(
                St(0.04f, through, Ease.Even, Beat.Strike, least: 2),
                St(0.1f, stopped, Ease.Out, Beat.Swing, least: 3),
                St(0.12f, With(stopped, (ref Pose p) => p.Drop = 4.6f), least: 2)),
                SamuraiPutUp(rest, 0.08f, 0.16f, 0.1f));
        }

        // One whole turn on the ball of the foot with the blade level, opening like a flower, and shut again.
        static Clip SamuraiBlossom(Pose rest)
        {
            var open = With(SamuraiCut(rest), (ref Pose p) => { p.HandL = V(-7, 1, 8); p.Yaw = -70; p.Pitch = 3; p.Drop = 2; p.Lean = 0.5f; p.FootR = V(3, 2, 0); p.FootL = V(-3, -2, 0); });
            Pose Turned(float degrees, float drop) => With(open, (ref Pose p) =>
            {
                p.Pivot = degrees; p.Drop = drop;
                p.FootL = V(-3, -1.5f, 1.4f);
                p.FootR = V(1.5f, 0.5f, 0);
            });
            var home = With(open, (ref Pose p) => { p.Pivot = 360; p.HandR = V(8.8f, 0, 8.5f); p.Yaw = -90; p.Drop = 3.4f; p.FootR = V(3.5f, 4, 0); p.FootL = V(-3.5f, -4, 0); });
            var end = SamuraiPutUp(rest, 0.09f, 0.18f, 0.08f);
            for (int i = 0; i < end.Length; i++) end[i].To = With(end[i].To, (ref Pose p) => p.Pivot += 360);
            return SamuraiBuild(SamuraiLoosed(rest), true, Then(
                St(0.05f, open, Ease.Even, Beat.Strike, least: 2),
                St(0.07f, Turned(120, 1.4f), Ease.Even, Beat.Swing, least: 4),
                St(0.07f, Turned(240, 1.4f), Ease.Even, Beat.Swing, least: 4),
                St(0.09f, home, Ease.Out, Beat.Swing, least: 4),
                St(0.14f, With(home, (ref Pose p) => p.Drop = 3), Ease.Out, least: 3)),
                end);
        }

        // Down on the knees, the hands on the lap, eyes shut, three breaths' worth of nothing; and up again.
        static Clip SamuraiStill(Pose rest)
        {
            var knelt = With(SamuraiEase(rest), (ref Pose p) =>
            {
                p.HandR = V(3, 2.5f, 4.5f); p.HandL = V(-3, 2.5f, 4.5f); p.Drop = 6.5f; p.Nod = 1; p.Shut = 1; p.Lean = 0;
                p.FootR = V(3.4f, -1, 0); p.FootL = V(-3.4f, -1, 0);
            });
            return SamuraiBuild(SamuraiEase(rest), true, Then(
                St(0.16f, knelt, Ease.Both, least: 5),
                St(0.22f, With(knelt, (ref Pose p) => { p.Drop = 6; p.HandR.U = 4.8f; p.HandL.U = 4.8f; }), Ease.Both, least: 2),
                St(0.22f, knelt, Ease.Both, least: 2),
                St(0.24f, SamuraiEase(rest), Ease.Both, least: 6)));
        }

        // The swallow: struck down, and back up along another line before the first has ended; the cut flies off.
        static Clip SamuraiSwallow(Pose rest)
        {
            var raised = With(rest, (ref Pose p) => { p.HandR = V(5.5f, 0, 13.5f); p.HandL = V(-5, 2, 7); p.Yaw = -150; p.Pitch = 62; p.Twist = -20; p.Lean = -1; p.Drop = -1; });
            var low = With(rest, (ref Pose p) =>
            {
                p.HandR = V(-2, 5.5f, 4); p.HandL = V(-6, -1, 6); p.Yaw = 62; p.Pitch = -30; p.Twist = 34; p.Lean = 3; p.Drop = 4;
                p.FootR = V(3, 5, 0); p.FootL = V(-3, -3.5f, 0);
            });
            var up = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8, 3.5f, 13); p.HandL = V(-6.5f, -2, 6); p.Yaw = -40; p.Pitch = 48; p.Twist = -34; p.Lean = 1; p.Drop = -0.5f; p.Hop = 1;
                p.FootR = V(3, 5, 0); p.FootL = V(-3, -4, 0.5f);
            });
            return SamuraiBuild(raised, true, Then(
                St(0.035f, low, Ease.In, Beat.Swing, least: 3),
                St(0.045f, up, Ease.Out, Beat.Strike, least: 4),
                St(0.14f, With(up, (ref Pose p) => { p.Hop = 0; p.Drop = 1; p.HandR = V(8.3f, 2.5f, 12.5f); p.Yaw = -48; }), Ease.Out, least: 4)),
                SamuraiPutUp(rest, 0.1f, 0.14f));
        }

        // Three draws in three beats, each from the scabbard: level, down across, and the last with the whole body.
        static Clip SamuraiTriple(Pose rest)
        {
            var level = SamuraiCut(rest);
            var rising = With(level, (ref Pose p) => { p.HandR = V(7, 4, 12.5f); p.Yaw = -35; p.Pitch = 50; p.Drop = 1.5f; p.Lean = 2; p.Twist = -30; });
            var deep = With(level, (ref Pose p) => { p.HandR = V(9, 3, 6.5f); p.Yaw = -72; p.Pitch = -4; p.Drop = 5.5f; p.Lean = 5; p.Twist = -38; p.FootR = V(3, 8, 0); p.FootL = V(-3, -7, 0); });
            var again = With(SamuraiLoosed(rest), (ref Pose p) => { p.Sheathed = 0.8f; p.Drop = 3.4f; });
            return SamuraiBuild(SamuraiLoosed(rest), true, Then(
                St(0.04f, level, Ease.Even, Beat.Strike, least: 2),
                St(0.045f, again, Ease.In, Beat.Swing, least: 2),
                St(0.045f, rising, Ease.Even, Beat.Swing, least: 2),
                St(0.045f, again, Ease.In, Beat.Swing, least: 2),
                St(0.045f, deep, Ease.Even, Beat.Swing, least: 2),
                St(0.18f, With(deep, (ref Pose p) => { p.HandR = V(9, 1.5f, 6.5f); p.Yaw = -86; p.Drop = 5; }), Ease.Out, least: 4)),
                SamuraiPutUp(rest, 0.09f, 0.16f, 0.09f));
        }

        // Both hands let down, the blade's tip to the floor, eyes shut: nobody there. Then they open.
        static Clip SamuraiNoMind(Pose rest)
        {
            var empty = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.8f, 1.5f, 4.8f); p.HandL = V(-6.2f, 0.5f, 4.6f); p.Yaw = -28; p.Pitch = -42; p.Nod = 1.5f; p.Shut = 1; p.Drop = 0.5f;
                p.FootR = V(3.5f, 0, 0); p.FootL = V(-3.5f, 0, 0);
            });
            var woken = With(empty, (ref Pose p) => { p.Nod = 0; p.Shut = 0; p.Drop = -0.5f; p.HandR.U = 5.4f; p.HandL.U = 5.4f; p.Pitch = -30; });
            return SamuraiBuild(rest, false, Then(
                St(0.18f, empty, Ease.Both, Beat.Swing, least: 5),
                St(0.24f, With(empty, (ref Pose p) => p.Drop = 1), Ease.Both, least: 2),
                St(0.1f, woken, Ease.Out, least: 2),
                St(0.2f, woken, least: 1),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 6)));
        }

        // The one line. Down until the hair hides the eyes; then the blade is simply out, the whole body laid along the
        // cut. It does not move while nothing seems to have happened, goes home at its leisure, and with the click
        // (0.55 seconds in) everything behind the line opens. Still kneeling when the petals come down.
        static Clip SamuraiIssen(Pose rest)
        {
            var coiled = With(SamuraiReady(rest), (ref Pose p) =>
            {
                p.Twist = 46; p.Drop = 6; p.Lean = 4; p.Nod = 1.5f; p.Shut = 1;
                p.FootR = V(3.5f, 6, 0); p.FootL = V(-3.5f, -6, 0);
            });
            var line = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8, 6.5f, 8); p.HandL = V(-7, -5, 6.5f); p.Yaw = -22; p.Pitch = 3; p.Twist = -36; p.Lean = 6.5f; p.Drop = 6; p.Nod = 0;
                p.FootR = V(3.5f, 9, 0); p.FootL = V(-3.5f, -8.5f, 0);
            });
            var home = With(coiled, (ref Pose p) => { p.Sheathed = 0.3f; p.Twist = 26; p.Shut = 0; p.Nod = 0.5f; p.Lean = 2; p.Drop = 6; });
            var shut = With(home, (ref Pose p) => { p.Sheathed = 1; p.Nod = 2; p.Shut = 1; p.Drop = 6.6f; });
            return SamuraiBuild(coiled, true, Then(
                St(0.06f, With(coiled, (ref Pose p) => { p.Sheathed = 0.85f; p.Shut = 0; p.Nod = 0; }), Ease.In, least: 2),
                St(0.04f, line, Ease.Even, Beat.Strike, least: 2),
                St(0.16f, With(line, (ref Pose p) => { p.HandR = V(8.4f, 5.5f, 7.8f); p.Yaw = -30; }), Ease.Out, least: 3),
                St(0.07f, home, Ease.Both, Beat.Swing, least: 4),
                St(0.19f, With(home, (ref Pose p) => p.Sheathed = 0.9f), Ease.Out, least: 5),
                St(0.03f, shut, Ease.In, least: 1),
                St(0.5f, With(shut, (ref Pose p) => p.Drop = 6.2f), Ease.Both, least: 3),
                St(0.24f, SamuraiEase(rest), Ease.Both, least: 6)));
        }

        // A thousand blossoms: the blade stood up to the sky in both hands, let go of as petals and turned point down;
        // the samurai stands in the middle of it with a hand held out until the first bloom, then is free to move.
        static Clip SamuraiSenbon(Pose rest)
        {
            var sky = With(rest, (ref Pose p) =>
            {
                p.HandR = V(1.2f, 3.5f, 14.5f); p.HandL = V(-1.2f, 3.5f, 13.5f); p.Yaw = 0; p.Pitch = 86; p.Both = 1; p.Lean = -0.5f; p.Drop = -1.5f; p.Nod = -0.5f;
                p.FootR = V(3.4f, 0, 0); p.FootL = V(-3.4f, 0, 0);
            });
            var turned = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5.5f, 4, 9); p.HandL = V(-3.5f, 4, 9.5f); p.Yaw = -20; p.Pitch = -72; p.Lean = 0; p.Drop = 0.5f;
                p.FootR = V(3.4f, 1, 0); p.FootL = V(-3.4f, -1, 0);
            });
            var planted = With(turned, (ref Pose p) =>
            {
                p.HandR = V(5.2f, 3.5f, 6.5f); p.HandL = V(-7.5f, 3, 12.5f); p.Drop = 1.5f; p.Shut = 1; p.Nod = 0.5f; p.Twist = 14;
            });
            return SamuraiBuild(rest, false, Then(
                St(0.06f, sky, Ease.Out, Beat.Swing, least: 3),
                St(0.2f, With(sky, (ref Pose p) => { p.Hop = 0; p.Drop = -2; }), Ease.Out, least: 2),
                St(0.12f, turned, Ease.Both, Beat.Swing, least: 5),
                St(0.06f, planted, Ease.In, Beat.Swing, least: 3),
                St(0.5f, With(planted, (ref Pose p) => { p.HandL.U = 13.5f; p.Drop = 1; }), Ease.Both, least: 5),
                St(0.24f, rest, Ease.Both, Beat.Swing, least: 7)));
        }

        // ---- The scabbard ----

        static readonly Rgba SamuraiLacquer = Rgba.Hex("#2C2540"), SamuraiLacquerLight = Rgba.Hex("#5A4C82"), SamuraiCord = Rgba.Hex("#E87A9E"), SamuraiBrass = Rgba.Hex("#E2B45A");

        static partial void SamuraiWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            if (gear.Kind != HeroWeapon.Sword || gear.Shape == "gauntlet") return;
            var image = new PixelImage(Size, Size);
            float length = (BladeLong + 1) * GearScale * rig.SheathReach;
            float x0 = rig.MouthX, y0 = rig.MouthY, x1 = x0 + rig.SheathX * length, y1 = y0 + rig.SheathY * length;
            Line(image, x0, y0, x1, y1, 0.8f, SamuraiLacquer);
            // A line of light along its upper side.
            float nx = rig.SheathY, ny = -rig.SheathX;
            if (ny > 0) (nx, ny) = (-nx, -ny);
            Thin(image, x0 + nx * 0.5f + rig.SheathX * 2.5f, y0 + ny * 0.5f + rig.SheathY * 2.5f, x1 + nx * 0.5f - rig.SheathX, y1 + ny * 0.5f - rig.SheathY, SamuraiLacquerLight);
            Dot(image, x0, y0, SamuraiBrass);
            Dot(image, x0 + rig.SheathX * 2, y0 + rig.SheathY * 2, SamuraiCord);
            Dot(image, x0 + rig.SheathX * 2, y0 + rig.SheathY * 2 + 1, SamuraiCord);
            // Under the sword's own layer when they are at one depth, so the hilt shows past the mouth.
            layers.Add((rig.SheathDepth + 0.01f, 0, image));
        }
    }
}
