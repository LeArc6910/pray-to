using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The berserker's motions (Docs/PlayerMotion.md 3): the whole body thrown into every blow and carried past it, a
    // stumble, and the weight caught again. At ease the blade lies on the right shoulder and the back is bent; every
    // motion ends by heaving it up there.
    static partial class HeroArt
    {
        // At ease: hunched, the blade over the right shoulder, the left arm hanging loose and heavy.
        static Pose BerserkerEase(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(5.5f, 3.2f, 8.4f);
            p.HandL = V(-6.6f, 1.6f, 4.4f);
            p.Yaw = -156;
            p.Pitch = 34;
            p.Twist = -8;
            p.Head = 6;
            p.Lean = 1.6f;
            p.Drop = 1.2f;
            p.Nod = 0.5f;
            p.FootR = V(3.6f, -0.8f, 0);
            p.FootL = V(-3.6f, 1, 0);
        });

        // The blade hauled round behind the right side, both hands on it, the back turned to the blow.
        static Pose BerserkerWound(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(7.5f, -2.5f, 8.5f);
            p.HandL = V(3, 2, 8);
            p.Yaw = -142;
            p.Pitch = 14;
            p.Twist = -46;
            p.Head = 38;
            p.Lean = 1.5f;
            p.Drop = 3;
            p.FootR = V(4, -3.5f, 0);
            p.FootL = V(-3.5f, 3, 0);
        });

        // Where a wide swing from the right ends: far past the left side, the trunk dragged round after it.
        static Pose BerserkerPast(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(-3, 7, 6.5f);
            p.HandL = V(-7, 0.5f, 5);
            p.Yaw = 78;
            p.Pitch = 4;
            p.Twist = 44;
            p.Head = -30;
            p.Lean = 5.5f;
            p.Shift = -1.5f;
            p.Drop = 4;
            p.FootR = V(3, 5, 0);
            p.FootL = V(-4, -3, 0);
        });

        // Both hands high, the blade hanging down the back, the chest open.
        static Pose BerserkerHigh(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(2, 0.5f, 17);
            p.HandL = V(-1.5f, 0.5f, 16);
            p.Both = 1;
            p.Yaw = 0;
            p.Pitch = 128;
            p.Lean = -2.5f;
            p.Nod = -1;
            p.FootR = V(3.5f, -2.5f, 0);
            p.FootL = V(-3.5f, 2.5f, 0);
        });

        // The blade buried ahead, the body folded over it.
        static Pose BerserkerBuried(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(1.5f, 7, 3.6f);
            p.HandL = V(-1.5f, 6, 4.2f);
            p.Both = 1;
            p.Yaw = 0;
            p.Pitch = -26;
            p.Lean = 6;
            p.Drop = 6;
            p.Nod = 1;
            p.FootR = V(4.2f, 4.5f, 0);
            p.FootL = V(-4.2f, -4, 0);
        });

        // Arms flung wide, head back, the chest thrown at the sky.
        static Pose BerserkerRoar(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(10, 0, 11);
            p.HandL = V(-10, 0.5f, 11);
            p.Yaw = -78;
            p.Pitch = 38;
            p.Lean = -2;
            p.Nod = -2;
            p.Drop = 1.5f;
            p.FootR = V(5, -0.5f, 0);
            p.FootL = V(-5, 0.5f, 0);
        });

        static Clip BerserkerBuild(Pose from, params Stage[] stages)
        {
            var clip = Build(from, stages);
            clip.AtEase = true;
            return clip;
        }

        static partial void BerserkerClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // Anything long and heavy goes on the shoulder; a bow, a wand or bare hands keep the shared motions.
            var family = FamilyOf(style);
            if (family != HeroWeapon.Sword && family != HeroWeapon.Pick && style != HeroStyle.Spear) return;
            var ease = BerserkerEase(rest);
            switch (what)
            {
                case OwnStand: clip = BerserkerStand(ease); break;
                case OwnWalk: clip = BerserkerWalk(ease); break;
                case OwnEase:
                    // Dropped to the side, swung up with a heave of the knees, caught on the shoulder.
                    clip = BerserkerBuild(rest,
                        St(0.12f, With(rest, (ref Pose p) => { p.HandR = V(7, 2, 5.5f); p.Yaw = -70; p.Pitch = 30; p.Drop = 2.2f; p.Lean = 2; p.Twist = -14; }), Ease.Both, least: 3),
                        St(0.13f, With(ease, (ref Pose p) => { p.HandR.U += 1.6f; p.Pitch = 62; p.Drop = -0.4f; p.Lean = 0.6f; }), Ease.In, Beat.Swing, least: 3),
                        St(0.06f, With(ease, (ref Pose p) => { p.Drop = 2.2f; p.Pitch = 26; }), Ease.Out, least: 2),
                        St(0.16f, ease, Ease.Both, least: 3));
                    break;
                case OwnHurt:
                {
                    // Knocked half round and straight back at it, head down: they do not give ground.
                    var hit = With(ease, (ref Pose p) => { p.Lean = -2; p.Twist = 26; p.Drop = 2.5f; p.Shut = 1; p.HandL = V(-7.5f, -2, 7); p.FootL = V(-3.6f, -2, 0); });
                    clip = BerserkerBuild(ease,
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 2),
                        St(0.07f, With(hit, (ref Pose p) => { p.Lean = -1.2f; p.Twist = 18; }), least: 2),
                        St(0.09f, With(ease, (ref Pose p) => { p.Lean = 3.5f; p.Drop = 2.5f; p.Nod = 1.5f; }), Ease.In, least: 3),
                        St(0.1f, ease, Ease.Both, least: 3));
                    break;
                }
                case "blood_slash": clip = BerserkerSlash(rest, ease); break;
                case "berserk_cry": clip = BerserkerCry(rest, ease); break;
                case "leap_strike": clip = BerserkerLeap(rest, ease); break;
                case "bloodthirst": clip = BerserkerThirst(rest, ease); break;
                case "berserk_whirl": clip = BerserkerWhirl(rest, ease); break;
                case "ignore_pain": clip = BerserkerIgnore(rest, ease); break;
                case "crush": clip = BerserkerCrush(rest, ease); break;
                case "chain_pull": clip = BerserkerChain(rest, ease); break;
                case "last_stand": clip = BerserkerLastStand(rest, ease); break;
                case "blood_frenzy": clip = BerserkerFrenzy(rest, ease); break;
                case "ground_rift": clip = BerserkerRift(rest, ease); break;
            }
        }

        // Breathing hard: the shoulders heave and the blade rides on them.
        static Clip BerserkerStand(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            float[] breath = { 0, 0.35f, 0.8f, 1, 0.75f, 0.3f };
            foreach (float b in breath)
            {
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.Drop -= b * 1.4f;
                    p.Lean -= b * 0.7f;
                    p.HandR.U += b * 0.8f;
                    p.HandL.U += b * 0.7f;
                    p.HandL.S -= b * 0.5f;
                    p.Pitch += b * 4;
                }));
                seconds.Add(0.2f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // A heavy swagger: the trunk rolls from foot to foot and the free arm swings wide.
        static Clip BerserkerWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(3.2f, 3.4f * swing, MathF.Max(0, lift) * 1.8f);
                    p.FootL = V(-3.2f, -3.4f * swing, MathF.Max(0, -lift) * 1.8f);
                    p.HandL.F += swing * 3.2f;
                    p.HandL.U += MathF.Abs(swing) * 0.8f;
                    p.HandR.U += MathF.Abs(lift) * 0.5f;
                    p.Twist = -8 + 9 * swing;
                    p.Head = 6 - 7 * swing;
                    p.Shift = -0.9f * lift;
                    p.Lean = 2.4f;
                    p.Drop = 1.2f + 0.8f * MathF.Abs(swing);
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // One swing from behind the right side clean past the left, a step dragged after it, and the blade heaved up.
        static Clip BerserkerSlash(Pose rest, Pose ease)
        {
            var past = BerserkerPast(rest);
            var stumble = With(past, (ref Pose p) =>
            {
                p.Twist = 54; p.Lean = 6; p.Shift = -2.5f; p.Drop = 5; p.Yaw = 112; p.Pitch = -12;
                p.HandR = V(-4, 6, 5); p.HandL = V(-8.5f, -2, 7);
                p.FootR = V(1.5f, 7, 0);
            });
            return BerserkerBuild(ease,
                St(0.03f, BerserkerWound(rest), Ease.Out, Beat.Swing, least: 1),
                St(0.06f, past, Ease.In, Beat.Strike, least: 3),
                St(0.08f, stumble, Ease.Out, Beat.Swing, least: 2),
                St(0.1f, With(stumble, (ref Pose p) => { p.Drop = 4.4f; p.Twist = 50; }), least: 2),
                St(0.14f, With(ease, (ref Pose p) => { p.HandR = V(4, 6, 7); p.Yaw = 20; p.Pitch = 60; p.Twist = 12; p.Drop = 2.6f; p.Lean = 3; }), Ease.Both, Beat.Swing, least: 4),
                St(0.09f, With(ease, (ref Pose p) => { p.Yaw = -110; p.Pitch = 66; p.HandR.U += 1.5f; }), Ease.In, Beat.Swing, least: 3),
                St(0.12f, ease, Ease.Out, Beat.Swing, least: 3));
        }

        // Gathered small, then flung open: the roar held shaking, the breath let out over the knees.
        static Clip BerserkerCry(Pose rest, Pose ease)
        {
            var roar = BerserkerRoar(rest);
            var stages = new List<Stage>
            {
                St(0.04f, With(rest, (ref Pose p) => { p.HandR = V(4.5f, 4, 6); p.HandL = V(-4.5f, 4, 6); p.Yaw = -40; p.Pitch = 60; p.Lean = 4.5f; p.Drop = 5; p.Nod = 2; p.Shut = 1; }), Ease.Out, Beat.Swing, least: 2),
                St(0.05f, roar, Ease.In, Beat.Strike, least: 2),
            };
            for (int i = 0; i < 6; i++)
            {
                float shake = i % 2 == 0 ? 0.8f : -0.8f;
                stages.Add(St(0.055f, With(roar, (ref Pose p) => { p.Shift = shake; p.HandR.U += shake * 0.6f; p.HandL.U -= shake * 0.6f; p.Drop = 1.5f + 0.25f * shake; p.Lean = -2.6f; }), least: 1));
            }
            stages.Add(St(0.14f, With(ease, (ref Pose p) => { p.Lean = 4; p.Drop = 4; p.Nod = 1.8f; p.HandR = V(7.5f, 3, 5.5f); p.Yaw = -90; p.Pitch = 34; }), Ease.Both, Beat.Swing, least: 4));
            stages.Add(St(0.2f, ease, Ease.Both, Beat.Swing, least: 4));
            return BerserkerBuild(ease, stages.ToArray());
        }

        // Already in the air as it starts: knees up, the blade behind the head, and down with everything on it.
        static Clip BerserkerLeap(Pose rest, Pose ease)
        {
            var air = With(BerserkerHigh(rest), (ref Pose p) =>
            {
                p.Hop = 9; p.Drop = 2.5f; p.Lean = -1; p.Pitch = 118;
                p.FootR = V(3, -2.5f, 3.5f); p.FootL = V(-3, 2, 4.5f);
            });
            var down = With(BerserkerBuried(rest), (ref Pose p) => { p.Drop = 7; p.Lean = 6.5f; p.FootR = V(5, 2, 0); p.FootL = V(-5, -2.5f, 0); });
            return BerserkerBuild(ease,
                St(0.05f, air, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, down, Ease.In, Beat.Strike, least: 3),
                St(0.05f, With(down, (ref Pose p) => { p.Drop = 6; p.Hop = 0.8f; }), Ease.Out, least: 1),
                St(0.14f, down, Ease.In, least: 2),
                // Wrenched loose: a tug that does not take, and one that does and throws them back a step.
                St(0.08f, With(down, (ref Pose p) => { p.Lean = 3; p.Drop = 5; p.HandR.U += 1; p.Pitch = -22; }), Ease.Both, least: 2),
                St(0.1f, With(rest, (ref Pose p) => { p.HandR = V(5, 3, 13); p.HandL = V(-6, 2, 8); p.Yaw = -20; p.Pitch = 84; p.Lean = -2.5f; p.Drop = 1.5f; p.FootR = V(4, -4, 0); p.FootL = V(-4, 2, 0); }), Ease.In, Beat.Swing, least: 3),
                St(0.18f, ease, Ease.Out, Beat.Swing, least: 4));
        }

        // The blade laid across before the face, the palm dragged along its edge, the fist closed over the heart: two
        // beats that go through the whole body.
        static Clip BerserkerThirst(Pose rest, Pose ease)
        {
            var across = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.5f, 5, 10); p.HandL = V(2, 7, 10.5f); p.Yaw = 82; p.Pitch = 6;
                p.Lean = 2.5f; p.Drop = 2.5f; p.Nod = 1; p.Twist = 10; p.FootR = V(4, -1.5f, 0); p.FootL = V(-4, 1.5f, 0);
            });
            var fist = With(across, (ref Pose p) => { p.HandR = V(8.5f, 1.5f, 5); p.Yaw = -70; p.Pitch = -12; p.HandL = V(-0.5f, 4.2f, 9); p.Drop = 4; p.Lean = 3.5f; p.Nod = 2; p.Shut = 1; p.Twist = -6; });
            var beat = With(fist, (ref Pose p) => { p.Drop = 1; p.Lean = -0.5f; p.Nod = -0.5f; p.Shut = 0; p.HandR = V(9.5f, 0.5f, 6.5f); p.Pitch = 6; });
            return BerserkerBuild(ease,
                St(0.06f, across, Ease.Out, Beat.Swing, least: 3),
                St(0.12f, With(across, (ref Pose p) => { p.HandL = V(-6.5f, 5.5f, 10); p.Twist = 20; }), Ease.In, Beat.Swing, least: 4),
                St(0.1f, fist, Ease.Both, Beat.Swing, least: 3),
                St(0.05f, fist, least: 1),
                St(0.05f, beat, Ease.Out, Beat.Swing, least: 2),
                St(0.09f, fist, Ease.In, least: 2),
                St(0.05f, beat, Ease.Out, Beat.Swing, least: 2),
                St(0.12f, With(beat, (ref Pose p) => p.Drop = 1.4f), least: 2),
                St(0.2f, ease, Ease.Both, Beat.Swing, least: 5));
        }

        // Round and round on the spot for as long as the skill cuts (two seconds, a beat every half turn), leaning out
        // against the blade's pull; then it lets them go, and the floor is not where they left it.
        const float BerserkerWhirlSeconds = 2, BerserkerTurnSeconds = 0.5f;

        static Clip BerserkerWhirl(Pose rest, Pose ease)
        {
            var round = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4, 8, 7); p.HandL = V(-1, 7, 7); p.Both = 1; p.Yaw = 4; p.Pitch = 2;
                p.Twist = 24; p.Head = 10; p.Lean = -1.5f; p.Drop = 3.5f;
                p.FootR = V(4, 2.5f, 0); p.FootL = V(-4, -2, 0);
            });
            int turns = (int)(BerserkerWhirlSeconds / BerserkerTurnSeconds);
            var stages = new List<Stage> { St(0.04f, With(BerserkerWound(rest), (ref Pose p) => p.Both = 1), Ease.Out, Beat.Swing, least: 1) };
            // The blade is already out and cutting a tenth of a second in.
            stages.Add(St(0.06f, With(round, (ref Pose p) => { p.Pivot = 56; p.Drop = 4; p.Pitch = 6; }), Ease.In, Beat.Strike, least: 2));
            for (int i = 1; i <= turns * 2; i++)
            {
                float turn = i * 180, dip = i % 2 == 0 ? 0.9f : -0.6f;
                stages.Add(St(BerserkerTurnSeconds / 2 - (i == 1 ? 0.1f : 0), With(round, (ref Pose p) =>
                {
                    p.Pivot = turn; p.Drop = 3.5f + dip; p.Pitch = 2 + 7 * dip; p.Shift = dip;
                    // The feet cross under them, one up at every half turn.
                    if (i % 2 == 0) { p.FootR = V(4, -1.5f, 1.6f); p.FootL = V(-4, 1.5f, 0); }
                }), Ease.Even, Beat.Swing, least: 5));
            }
            float full = turns * 360;
            // Thrown on past the last turn, a foot flung out to catch it, swaying once.
            stages.Add(St(0.12f, With(BerserkerPast(rest), (ref Pose p) => { p.Pivot = full + 40; p.Shift = -3; p.FootL = V(-6, -2, 0); p.Pitch = -14; }), Ease.Out, Beat.Swing, least: 4));
            stages.Add(St(0.13f, With(ease, (ref Pose p) => { p.Pivot = full + 14; p.HandR = V(6.5f, 4, 5); p.Yaw = -60; p.Pitch = -10; p.Shift = 2.4f; p.Lean = 3.5f; p.Drop = 3; p.Nod = 1.5f; p.Twist = 0; }), Ease.Both, Beat.Swing, least: 4));
            stages.Add(St(0.2f, With(ease, (ref Pose p) => p.Pivot = full), Ease.Both, Beat.Swing, least: 5));
            return BerserkerBuild(ease, stages.ToArray());
        }

        // The fist beaten on the chest, twice, the second harder; then the head comes up and the shoulders square.
        static Clip BerserkerIgnore(Pose rest, Pose ease)
        {
            var open = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8.5f, 0, 6); p.Yaw = -80; p.Pitch = -14; p.HandL = V(-9.5f, 2.5f, 11); p.Twist = 24; p.Lean = -1; p.Drop = 2;
                p.FootR = V(4.8f, -1, 0); p.FootL = V(-4.8f, 1, 0);
            });
            var struck = With(open, (ref Pose p) => { p.HandL = V(0.5f, 4, 8.5f); p.Twist = -14; p.Lean = 2.5f; p.Drop = 4; p.Nod = 1.5f; });
            var hard = With(struck, (ref Pose p) => { p.HandL = V(1, 4, 8); p.Twist = -22; p.Lean = 3.5f; p.Drop = 5; p.Nod = 2; p.Shut = 1; });
            var square = With(open, (ref Pose p) => { p.HandL = V(-8.5f, 1.5f, 6); p.HandR = V(8.8f, 1.5f, 6); p.Pitch = 0; p.Twist = 0; p.Lean = -2.2f; p.Nod = -1; p.Drop = 0; });
            return BerserkerBuild(ease,
                St(0.04f, open, Ease.Out, Beat.Swing, least: 2),
                St(0.04f, struck, Ease.In, Beat.Strike, least: 2),
                St(0.05f, struck, least: 1),
                St(0.09f, With(open, (ref Pose p) => p.HandL.U = 13), Ease.Both, Beat.Swing, least: 3),
                St(0.04f, hard, Ease.In, Beat.Strike, least: 2),
                St(0.12f, With(hard, (ref Pose p) => p.Drop = 4.6f), least: 2),
                St(0.12f, square, Ease.Both, Beat.Swing, least: 4),
                St(0.16f, With(square, (ref Pose p) => p.Lean = -1.8f), least: 2),
                St(0.2f, ease, Ease.Both, Beat.Swing, least: 5));
        }

        // Off both feet and down on it, a boot stamped beside the blade, and the blade levered out of the broken floor.
        static Clip BerserkerCrush(Pose rest, Pose ease)
        {
            var high = With(BerserkerHigh(rest), (ref Pose p) => { p.HandR = V(4.5f, -0.5f, 16); p.HandL = V(1, 0, 15); p.Yaw = -24; p.Pitch = 136; p.Twist = -22; p.Hop = 2.5f; p.FootL = V(-3.5f, 4, 2); });
            var buried = With(BerserkerBuried(rest), (ref Pose p) => p.Twist = 14);
            var stamp = With(buried, (ref Pose p) => { p.Lean = 2.5f; p.Drop = 4; p.FootR = V(4.5f, 6, 5); p.Pitch = -30; });
            return BerserkerBuild(ease,
                St(0.04f, high, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, buried, Ease.In, Beat.Strike, least: 3),
                St(0.12f, With(buried, (ref Pose p) => { p.Drop = 6.6f; p.Lean = 6.6f; }), Ease.Out, least: 2),
                St(0.08f, stamp, Ease.Both, Beat.Swing, least: 3),
                St(0.04f, With(buried, (ref Pose p) => { p.FootR = V(4.5f, 7, 0); p.Lean = 4.5f; p.Drop = 6; p.Pitch = -34; }), Ease.In, Beat.Strike, least: 2),
                St(0.12f, With(buried, (ref Pose p) => { p.FootR = V(4.5f, 7, 0); p.Lean = 4; p.Drop = 5.5f; p.Pitch = -30; }), least: 2),
                St(0.1f, With(rest, (ref Pose p) => { p.HandR = V(6.5f, 4, 12); p.HandL = V(-7, 1, 7); p.Yaw = -40; p.Pitch = 74; p.Lean = -2; p.Drop = 1; p.Twist = -20; p.FootR = V(4.5f, 3, 0); p.FootL = V(-4, -3, 0); }), Ease.In, Beat.Swing, least: 4),
                St(0.2f, ease, Ease.Out, Beat.Swing, least: 5));
        }

        // Thrown from the left hand with the whole side behind it; set back on the heels; hauled in hand over fist.
        static Clip BerserkerChain(Pose rest, Pose ease)
        {
            var back = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.5f, 2, 5.5f); p.Yaw = -96; p.Pitch = -8; p.HandL = V(-7.5f, -5, 11); p.Twist = 42; p.Head = -36; p.Lean = -1.5f; p.Drop = 3;
                p.FootR = V(3.5f, 3, 0); p.FootL = V(-3.5f, -4, 0);
            });
            var thrown = With(back, (ref Pose p) => { p.HandL = V(-2, 10, 8.5f); p.Twist = -38; p.Head = 30; p.Lean = 5.5f; p.Drop = 4; p.FootL = V(-3.5f, 5, 0); p.FootR = V(3.5f, -4, 0); });
            var taut = With(thrown, (ref Pose p) => { p.Lean = 0.5f; p.Drop = 5; p.HandL = V(-2, 9.5f, 7); p.Twist = -26; p.FootL = V(-4, 6, 0); });
            var hauled = With(taut, (ref Pose p) => { p.HandL = V(-7.5f, -3.5f, 7); p.Twist = 40; p.Head = -34; p.Lean = -4; p.Drop = 5.5f; });
            var cut = With(BerserkerPast(rest), (ref Pose p) => { p.FootL = V(-4, 6, 0); p.FootR = V(3.5f, -4, 0); p.Drop = 5; });
            return BerserkerBuild(ease,
                St(0.04f, back, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, thrown, Ease.In, Beat.Strike, least: 3),
                St(0.09f, With(thrown, (ref Pose p) => p.Lean = 6), least: 2),
                St(0.05f, taut, Ease.Out, least: 2),
                St(0.07f, hauled, Ease.In, Beat.Swing, least: 3),
                St(0.07f, With(taut, (ref Pose p) => { p.HandL = V(-2, 8.5f, 8); p.Lean = -1; }), Ease.Both, Beat.Swing, least: 3),
                St(0.07f, With(hauled, (ref Pose p) => { p.HandL.U = 5; p.Drop = 6; p.Lean = -4.5f; }), Ease.In, Beat.Swing, least: 3),
                // It is in reach: the trailing blade comes round with the trunk that hauled it.
                St(0.06f, cut, Ease.In, Beat.Strike, least: 3),
                St(0.1f, With(cut, (ref Pose p) => { p.Lean += 0.6f; p.Yaw += 8; }), least: 2),
                St(0.24f, ease, Ease.Both, Beat.Swing, least: 6));
        }

        // Down on a knee, the blade driven into the floor to hang on to; up off it shaking; and torn out to stand again.
        static Clip BerserkerLastStand(Pose rest, Pose ease)
        {
            var raised = With(rest, (ref Pose p) => { p.HandR = V(2, 5, 16.5f); p.HandL = V(-1, 5, 15.5f); p.Both = 1; p.Yaw = 0; p.Pitch = -84; p.Lean = -1; p.Drop = 0; p.FootR = V(3.5f, -2, 0); p.FootL = V(-3.5f, 2, 0); });
            var kneel = With(raised, (ref Pose p) => { p.HandR = V(1.5f, 6.5f, 8.5f); p.HandL = V(-1, 6.5f, 7.5f); p.Lean = 4; p.Drop = 8; p.Nod = 2.5f; p.Shut = 1; p.FootR = V(3.5f, -4.5f, 0); p.FootL = V(-3.8f, 4, 0); });
            var up = With(kneel, (ref Pose p) => { p.Drop = 2.5f; p.Lean = 2.5f; p.Nod = 0; p.Shut = 0; p.HandR.U = 9.5f; p.HandL.U = 8.5f; });
            var stages = new List<Stage>
            {
                St(0.04f, raised, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, kneel, Ease.In, Beat.Strike, least: 3),
                St(0.22f, With(kneel, (ref Pose p) => { p.Drop = 8.6f; p.Nod = 3; }), least: 3),
            };
            for (int i = 1; i <= 4; i++)
            {
                float rise = i / 4f, shake = i % 2 == 0 ? 0.7f : -0.7f;
                stages.Add(St(0.055f, With(Lerp(kneel, up, rise), (ref Pose p) => { p.Shift = shake; p.Shut = i < 3 ? 1 : 0; }), least: 1));
            }
            stages.Add(St(0.07f, With(BerserkerRoar(rest), (ref Pose p) => { p.HandR = V(8.5f, 1, 15); p.Pitch = 62; p.Drop = 0; }), Ease.In, Beat.Strike, least: 3));
            stages.Add(St(0.2f, With(BerserkerRoar(rest), (ref Pose p) => { p.HandR = V(8.5f, 1, 14.6f); p.Pitch = 60; p.Drop = 0.6f; }), least: 3));
            stages.Add(St(0.24f, ease, Ease.Both, Beat.Swing, least: 5));
            return BerserkerBuild(ease, stages.ToArray());
        }

        // When the frenzy breaks out of them, each of its wild cuts, and the last blow into the floor (SkillFx draws to
        // the same moments).
        internal const float BerserkerBreaks = 0.4f, BerserkerFinal = 1.36f;
        internal static readonly float[] BerserkerCuts = { 0.56f, 0.72f, 0.88f, 1.06f };

        // Curled over what is coming; burst open by it; four cuts, none of them aimed; and the blade brought down on
        // whatever is left. Then only the breathing.
        static Clip BerserkerFrenzy(Pose rest, Pose ease)
        {
            var curled = With(rest, (ref Pose p) => { p.HandR = V(4.5f, 4.5f, 8); p.HandL = V(-3, 4, 12); p.Yaw = -50; p.Pitch = -24; p.Lean = 5; p.Drop = 6; p.Nod = 3; p.Shut = 1; p.FootR = V(4, -1.5f, 0); p.FootL = V(-4, 1.5f, 0); });
            var burst = With(BerserkerRoar(rest), (ref Pose p) => { p.Hop = 2; p.Drop = 0; p.Lean = -3; p.Nod = -2.5f; p.HandR.U = 14; p.HandL.U = 14; p.Pitch = 50; });
            var past = BerserkerPast(rest);
            var backhand = With(BerserkerWound(rest), (ref Pose p) => { p.HandR = V(9, 1, 9); p.HandL = V(-8, 3, 8); p.Yaw = -118; p.Pitch = 22; p.Twist = -50; p.Lean = 4; p.Shift = 2; p.FootL = V(-3, 5.5f, 0); p.FootR = V(4, -4, 0); });
            var low = With(past, (ref Pose p) => { p.Pitch = -20; p.Drop = 6.5f; p.Shift = -3; p.FootR = V(2.5f, 6.5f, 0); });
            var stages = new List<Stage>
            {
                St(0.06f, curled, Ease.Out, Beat.Swing, least: 3),
            };
            for (int i = 0; i < 6; i++)
            {
                float shake = i % 2 == 0 ? 0.6f : -0.6f;
                stages.Add(St(0.0475f, With(curled, (ref Pose p) => { p.Shift = shake; p.Drop = 6 + i * 0.25f; }), least: 1));
            }
            stages.Add(St(0.055f, burst, Ease.In, Beat.Swing, least: 3));
            stages.Add(St(0.09f, With(burst, (ref Pose p) => p.Hop = 1.2f), least: 2));
            // Right to left, back again, low, and right round.
            stages.Add(St(0.07f, past, Ease.In, Beat.Swing, least: 4));
            stages.Add(St(0.09f, With(past, (ref Pose p) => p.Twist = 52), Ease.Out, least: 1));
            stages.Add(St(0.07f, backhand, Ease.In, Beat.Swing, least: 4));
            stages.Add(St(0.09f, With(backhand, (ref Pose p) => p.Twist = -58), Ease.Out, least: 1));
            stages.Add(St(0.07f, low, Ease.In, Beat.Swing, least: 4));
            stages.Add(St(0.17f, With(low, (ref Pose p) => { p.Pivot = 200; p.Drop = 3; p.Pitch = 4; p.FootR = V(4, 1, 1.5f); p.FootL = V(-4, -1, 0); }), Ease.Even, Beat.Swing, least: 6));
            var high = With(BerserkerHigh(rest), (ref Pose p) => { p.Pivot = 360; p.Hop = 5; p.FootR = V(3.5f, -2, 2.5f); p.FootL = V(-3.5f, 2, 3); });
            stages.Add(St(0.12f, high, Ease.Out, Beat.Swing, least: 5));
            stages.Add(St(0.13f, With(high, (ref Pose p) => { p.Hop = 6.5f; p.Pitch = 138; p.Lean = -3.5f; }), Ease.Out, least: 3));
            var buried = With(BerserkerBuried(rest), (ref Pose p) => { p.Pivot = 360; p.Drop = 7; });
            stages.Add(St(0.06f, buried, Ease.In, Beat.Swing, least: 4));
            stages.Add(St(0.3f, With(buried, (ref Pose p) => { p.Drop = 7.5f; p.Nod = 2.5f; }), Ease.Out, least: 3));
            stages.Add(St(0.2f, With(buried, (ref Pose p) => { p.Drop = 5.5f; p.Lean = 4.5f; p.Nod = 0.5f; }), Ease.Both, least: 3));
            stages.Add(St(0.14f, With(ease, (ref Pose p) => { p.Pivot = 360; p.HandR = V(6, 4, 11); p.Yaw = -40; p.Pitch = 76; p.Lean = -1; }), Ease.In, Beat.Swing, least: 4));
            stages.Add(St(0.22f, With(ease, (ref Pose p) => p.Pivot = 360), Ease.Out, Beat.Swing, least: 5));
            return BerserkerBuild(ease, stages.ToArray());
        }

        // When the blade goes in, and when what it opened is torn up again (the host's second blow).
        internal const float BerserkerSplits = 0.11f, BerserkerErupts = 1.5f;

        // The blade held up at its full height and brought down; leaned on while the floor runs open; then both hands
        // under the hilt and the whole of it levered up.
        static Clip BerserkerRift(Pose rest, Pose ease)
        {
            var high = With(BerserkerHigh(rest), (ref Pose p) => { p.HandR.U = 18.5f; p.HandL.U = 17.5f; p.Pitch = 100; p.Lean = -3; p.Hop = 3.5f; });
            var buried = With(BerserkerBuried(rest), (ref Pose p) => { p.Drop = 7; p.Lean = 7; p.Pitch = -38; p.FootR = V(4.5f, 5, 0); p.FootL = V(-4.5f, -5, 0); });
            var leaned = With(buried, (ref Pose p) => { p.Pitch = -52; p.HandR = V(1.5f, 7, 6); p.HandL = V(-1.5f, 6.5f, 6.5f); p.Drop = 5.5f; p.Lean = 5; });
            var under = With(leaned, (ref Pose p) => { p.Drop = 8.5f; p.Lean = 4; p.HandR.U = 4.5f; p.HandL.U = 4.5f; p.Pitch = -44; p.Nod = 2; p.Shut = 1; p.FootR = V(5, 2, 0); p.FootL = V(-5, -2, 0); });
            var torn = With(BerserkerRoar(rest), (ref Pose p) => { p.HandR = V(4, 3, 18); p.HandL = V(-7.5f, 2, 13); p.Yaw = -30; p.Pitch = 86; p.Lean = -4; p.Nod = -2.5f; p.Hop = 2.5f; p.Drop = 0; p.FootR = V(4.5f, 1, 0); p.FootL = V(-4.5f, -2, 0); });
            var stages = new List<Stage>
            {
                St(0.05f, high, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, buried, Ease.In, Beat.Strike, least: 4),
                St(0.3f, With(buried, (ref Pose p) => { p.Drop = 7.6f; p.Lean = 7.4f; }), Ease.Out, least: 3),
                St(0.34f, leaned, Ease.Both, least: 5),
                St(0.2f, under, Ease.Both, least: 5),
            };
            for (int i = 0; i < 8; i++)
            {
                float shake = i % 2 == 0 ? 0.7f : -0.7f;
                stages.Add(St(0.06f, With(under, (ref Pose p) => { p.Shift = shake; p.Drop = 8.5f - i * 0.22f; p.HandR.U = 4.5f + i * 0.16f; }), least: 1));
            }
            stages.Add(St(0.07f, torn, Ease.In, Beat.Swing, least: 5));
            stages.Add(St(0.34f, With(torn, (ref Pose p) => { p.Hop = 0; p.Lean = -3.4f; p.HandR.U = 17.4f; }), Ease.Out, least: 4));
            stages.Add(St(0.16f, With(ease, (ref Pose p) => { p.HandR = V(7, 3, 6); p.Yaw = -84; p.Pitch = 10; p.Lean = 4.5f; p.Drop = 4.5f; p.Nod = 2; p.Shift = 1.5f; }), Ease.In, Beat.Swing, least: 5));
            stages.Add(St(0.16f, With(ease, (ref Pose p) => { p.HandR = V(7, 3, 6); p.Yaw = -84; p.Pitch = 8; p.Lean = 4; p.Drop = 4; p.Nod = 1.6f; p.Shift = 0.5f; }), least: 2));
            stages.Add(St(0.24f, ease, Ease.Both, Beat.Swing, least: 6));
            return BerserkerBuild(ease, stages.ToArray());
        }
    }
}
