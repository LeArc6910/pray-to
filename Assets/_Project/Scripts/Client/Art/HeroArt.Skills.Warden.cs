using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The warden's motions (Docs/PlayerMotion.md 3 and 4): the staff stood on the floor and two fingers of the left hand
    // that draw, or the staff's head for a brush. A square is drawn as it is written, a corner a beat; what is raised is lifted from the knees, what is
    // pulled is pulled with the whole weight. Between skills the fingers wait before the chest.
    static partial class HeroArt
    {
        // At ease: weight on the staff, the left hand's two fingers up before the chest.
        static Pose WardenEase(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(6.2f, 2, 7.6f);
            p.HandL = V(-2.2f, 4.2f, 8.2f);
            p.Yaw = -80;
            p.Pitch = 84;
            p.Twist = -5;
            p.FootR = V(3, 0.8f, 0);
            p.FootL = V(-3, -0.8f, 0);
        });

        // The drawing hand somewhere before the body, the staff left standing where it is.
        static Pose WardenPoint(Pose rest, float right, float ahead, float up, float twist, float lean = 1, float drop = 1) => With(WardenEase(rest), (ref Pose p) =>
        {
            p.HandL = V(right, ahead, up);
            p.Twist = twist;
            p.Lean = lean;
            p.Drop = drop;
            p.Head = -twist * 0.4f;
            p.Glow = 1;
            p.FootL = V(-3, 2.4f, 0);
            p.FootR = V(3, -1.8f, 0);
        });

        // The staff's head laid where it is to draw (yaw to the left, pitch up), one hand on it and two fingers of the
        // other before the chest.
        static Pose WardenBrush(Pose rest, float yaw, float pitch, float right, float ahead, float up, float twist, float lean, float drop) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(right, ahead, up);
            p.HandL = V(-3, 5, 9);
            p.Yaw = yaw;
            p.Pitch = pitch;
            p.Twist = twist;
            p.Head = -twist * 0.4f;
            p.Lean = lean;
            p.Drop = drop;
            p.Glow = 1;
            p.FootL = V(-3.2f, 2.6f, 0);
            p.FootR = V(3.2f, -2, 0);
        });

        // Both hands on the staff, level across the body.
        static Pose WardenLevel(Pose rest, float ahead, float up, float lean, float drop) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(5, ahead, up);
            p.HandL = V(-5, ahead, up);
            p.Yaw = 90;
            p.Pitch = 3;
            p.Both = 1;
            p.Lean = lean;
            p.Drop = drop;
            p.Glow = 1;
            p.FootL = V(-3.4f, 2.5f, 0);
            p.FootR = V(3.4f, -2, 0);
        });

        // Both hands on the staff, upright before the body.
        static Pose WardenUpright(Pose rest, float ahead, float up, float lean, float drop) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(2, ahead, up);
            p.HandL = V(-1.6f, ahead, up - 1.6f);
            p.Yaw = 0;
            p.Pitch = 87;
            p.Both = 1;
            p.Lean = lean;
            p.Drop = drop;
            p.Glow = 1;
            p.FootL = V(-3.4f, 1.5f, 0);
            p.FootR = V(3.4f, -1.5f, 0);
        });

        static Stage[] WardenThen(params Stage[] stages) => stages;

        // The way back: the weapon brought upright, then the weight let down on it and the fingers up.
        static Stage[] WardenBack(Pose rest, Pose from, float upright = 0.09f, float settle = 0.17f) => new[]
        {
            St(upright, With(Upright(WardenEase(rest), from), (ref Pose p) => { p.Glow = from.Glow * 0.5f; p.Nod = from.Nod * 0.5f; }), Ease.In, least: 3),
            St(settle, WardenEase(rest), Ease.Out, least: 5),
        };

        static Clip WardenBuild(Pose from, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = true;
            return clip;
        }

        static partial void WardenClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // Everything is told by the staff that stands on the floor: with another weapon the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Staff) return;
            var ease = WardenEase(rest);
            switch (what)
            {
                case OwnStand: clip = Standing(ease); break;
                case OwnWalk: clip = WardenWalk(ease); break;
                case OwnEase:
                    clip = WardenBuild(rest, WardenThen(
                        St(0.12f, With(ease, (ref Pose p) => { p.HandL = V(-4, 4.5f, 10.5f); p.Drop = -0.4f; }), Ease.Both, least: 4),
                        St(0.2f, ease, Ease.Both, least: 5)));
                    break;
                case OwnHurt:
                {
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.Lean = -3; p.Drop = 1.5f; p.Nod = 1; p.Shut = 1; p.Twist = 12;
                        p.HandL = V(-4.5f, 3, 10);
                        p.FootR = V(3, -2.5f, 0); p.FootL = V(-3, 1, 0);
                    });
                    clip = WardenBuild(ease, WardenThen(
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.09f, With(hit, (ref Pose p) => { p.Lean = -2.4f; p.Drop = 1; }), least: 2),
                        St(0.12f, ease, Ease.Both, least: 5)));
                    break;
                }
                case "ward_bolt": clip = WardenBoltClip(rest); break;
                case "protect_sign": clip = WardenProtectClip(rest); break;
                case "raise_barrier": clip = WardenBarrierClip(rest); break;
                case "recall_wards": clip = WardenRecallClip(rest); break;
                case "reflect_veil": clip = WardenVeilClip(rest); break;
                case "seal_circle": clip = WardenSealClip(rest); break;
                case "drawing_ward": clip = WardenDrawingClip(rest); break;
                case "resonance": clip = WardenResonanceClip(rest); break;
                case "ward_burst": clip = WardenBurstClip(rest); break;
                case "guardian_circle": clip = WardenGuardianClip(rest); break;
                case "sanctuary": clip = WardenSanctuaryClip(rest); break;
                case "net_of_heaven": clip = WardenNetClip(rest); break;
            }
        }

        // Walking: the staff put down with every other step, the fingers kept before the chest.
        static Clip WardenWalk(Pose ease)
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
                    // The staff goes with the left foot: lifted as it comes forward, its foot trailing as it is passed.
                    p.HandR.F -= swing * 1.8f;
                    p.HandR.U += MathF.Max(0, -lift) * 1.4f;
                    p.Pitch = 84 + 5 * swing;
                    p.HandL.U += MathF.Abs(swing) * 0.4f;
                    p.Twist = -5 - 5 * swing;
                    p.Lean = 1;
                    p.Hop = MathF.Abs(swing) > 0.8f ? 1 : 0;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // A charm pinched beside the ear and put through the air at arm's length: a long lunge, the staff thrown out
        // behind to balance it.
        static Clip WardenBoltClip(Pose rest)
        {
            var pinched = WardenBrush(rest, -60, 74, 5.5f, 2.5f, 9.5f, 26, -1, 1);
            pinched.HandL = V(-4.5f, 1, 12);
            var thrust = WardenBrush(rest, -152, 14, 7.5f, -3, 8.5f, -28, 3.6f, 2.6f);
            thrust.HandL = V(1, 11, 9.6f);
            thrust.FootL = V(-2.6f, 5.5f, 0);
            thrust.FootR = V(3, -5, 0);
            var flick = With(thrust, (ref Pose p) => { p.HandL = V(-0.5f, 9, 12.4f); p.Lean = 2.4f; p.Drop = 2; p.Twist = -20; p.Pitch = 24; });
            return WardenBuild(pinched, WardenThen(
                St(0.05f, thrust, Ease.In, Beat.Strike, least: 3),
                St(0.09f, With(thrust, (ref Pose p) => { p.HandL.F = 11.6f; p.Lean = 4; p.Pitch = 10; }), Ease.Out, least: 2),
                St(0.08f, flick, Ease.Out, least: 3)),
                WardenBack(rest, flick, 0.1f, 0.16f));
        }

        // A square drawn in the air with the staff's head, a corner a beat; lifted to stand, both hands high; then the
        // staff set down and the palm laid on the heart.
        static Clip WardenProtectClip(Pose rest)
        {
            Pose Corner(float right, float up) => WardenBrush(rest, -58 * right, 14 + 34 * up, 2.5f + 3 * right, 5.5f, 9 + 2.5f * up, -16 * right, 0.8f - 0.6f * up, 1.2f - 1.4f * up);
            var lifted = With(WardenUpright(rest, 3.4f, 15, -1, -1.6f), (ref Pose p) => p.Nod = -1);
            var heart = With(WardenPoint(rest, 0.5f, 3.8f, 8, -8, 1.6f, 2.4f), (ref Pose p) => { p.HandR = V(6.8f, 1.5f, 7.4f); p.Nod = 1.4f; p.Shut = 1; p.Head = 0; });
            return WardenBuild(Corner(0.2f, 1.3f), WardenThen(
                St(0.055f, Corner(1, 1), Ease.Even, Beat.Strike, least: 2),
                St(0.055f, Corner(-1, 1), Ease.Even, Beat.Swing, least: 2),
                St(0.055f, Corner(-1, -1), Ease.Even, Beat.Swing, least: 2),
                St(0.055f, Corner(1, -1), Ease.Even, Beat.Swing, least: 2),
                St(0.06f, WardenUpright(rest, 5, 7, 1.6f, 3), Ease.Both, Beat.Swing, least: 2),
                St(0.14f, lifted, Ease.Out, Beat.Swing, least: 4),
                St(0.17f, With(lifted, (ref Pose p) => { p.HandR.U = 15.8f; p.HandL.U = 14.2f; p.Drop = -2; }), Ease.Both, least: 3),
                St(0.15f, heart, Ease.Both, Beat.Swing, least: 5),
                St(0.14f, heart, least: 2),
                St(0.18f, WardenEase(rest), Ease.Both, least: 5)));
        }

        // The staff's foot driven in; down on the knees for the line it has drawn; the wall heaved up over the head and
        // shoved on its way.
        static Clip WardenBarrierClip(Pose rest)
        {
            var driven = With(WardenUpright(rest, 5.5f, 7.5f, 2.5f, 3), (ref Pose p) => { p.FootL = V(-3.4f, 4, 0); p.FootR = V(3.4f, -3, 0); });
            var low = WardenLevel(rest, 5.5f, 4, 3, 4.6f);
            var high = With(WardenLevel(rest, 4, 15, -1.2f, -1.6f), (ref Pose p) => p.Nod = -0.8f);
            var shoved = With(WardenLevel(rest, 8.6f, 9.5f, 3.4f, 2), (ref Pose p) => { p.FootL = V(-3.4f, 5, 0); p.FootR = V(3.4f, -4, 0); });
            return WardenBuild(WardenUpright(rest, 4, 12.5f, 0, -0.5f), WardenThen(
                St(0.06f, driven, Ease.In, Beat.Strike, least: 3),
                St(0.04f, driven, least: 1),
                St(0.13f, low, Ease.Both, Beat.Swing, least: 5),
                St(0.14f, high, Ease.Out, Beat.Swing, least: 5),
                St(0.12f, With(high, (ref Pose p) => { p.HandR.U = 15.5f; p.HandL.U = 15.5f; p.Drop = -1.8f; }), least: 3),
                St(0.1f, shoved, Ease.In, Beat.Swing, least: 4),
                St(0.14f, With(shoved, (ref Pose p) => { p.HandR.F = 9; p.HandL.F = 9; p.Lean = 3.7f; }), Ease.Out, least: 3)),
                WardenBack(rest, shoved));
        }

        // Thread wound on a spindle: the staff flung out level, taken round once across the front and once over the head,
        // each turn closer in; caught against the chest; then opened out again with the arms.
        static Clip WardenRecallClip(Pose rest)
        {
            var flung = WardenBrush(rest, -86, 4, 9, 2.5f, 9, -22, 1.4f, 1.8f);
            flung.HandL = V(-7, 3, 8);
            var across = WardenBrush(rest, 62, 8, 0.5f, 6.5f, 9, 24, 1.2f, 1.6f);
            var over = WardenBrush(rest, 150, 40, 3, 0.5f, 14.5f, 10, -0.6f, -0.6f);
            var round = WardenBrush(rest, 250, 46, 7, 1.5f, 12.5f, -14, 0, 0.6f);
            var caught = With(WardenUpright(rest, 3.2f, 8.5f, -1.6f, 3.6f), (ref Pose p) => { p.Yaw = 360; p.Nod = 1; p.Shut = 1; });
            var given = WardenBrush(rest, 290, 60, 8, 3.5f, 11.5f, -6, 0.6f, -0.6f);
            given.HandL = V(-7.5f, 4.5f, 11.5f);
            var home = With(WardenEase(rest), (ref Pose p) => p.Yaw = 280);
            return WardenBuild(WardenBrush(rest, -60, 30, 6, 5, 10, 8, 1, 0.6f), WardenThen(
                St(0.04f, flung, Ease.In, Beat.Strike, least: 2),
                St(0.1f, across, Ease.Even, Beat.Swing, least: 4),
                St(0.08f, over, Ease.Even, Beat.Swing, least: 3),
                St(0.06f, round, Ease.Even, Beat.Swing, least: 3),
                St(0.08f, caught, Ease.In, Beat.Swing, least: 3),
                St(0.1f, caught, least: 2),
                St(0.11f, given, Ease.Out, Beat.Swing, least: 3),
                St(0.12f, With(given, (ref Pose p) => { p.HandL.U = 12.2f; p.HandR.U = 12; }), least: 2),
                St(0.19f, home, Ease.Both, least: 6)));
        }

        // The staff drawn across the front from left to right as a curtain is, then stood up behind it with the palm
        // against the screen. Two blows on it are felt and pushed back.
        static Clip WardenVeilClip(Pose rest)
        {
            var left = With(rest, (ref Pose p) =>
            {
                p.HandR = V(-1.5f, 6, 9.5f); p.HandL = V(-5, 3.5f, 9); p.Yaw = 62; p.Pitch = 14; p.Twist = 30; p.Lean = 1.5f; p.Drop = 1.6f; p.Glow = 1;
                p.FootR = V(3, 2, 0); p.FootL = V(-3, -2, 0);
            });
            var middle = With(left, (ref Pose p) => { p.HandR = V(3, 8, 9.5f); p.HandL = V(-5.5f, 3, 8.5f); p.Yaw = 10; p.Twist = 6; });
            var right = With(left, (ref Pose p) => { p.HandR = V(8.6f, 4.5f, 10); p.HandL = V(-5.5f, 1.5f, 8); p.Yaw = -58; p.Pitch = 18; p.Twist = -28; p.Lean = 2; });
            var braced = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4.2f, 5, 8.5f); p.HandL = V(-3.5f, 7.5f, 10.5f); p.Yaw = -30; p.Pitch = 86; p.Twist = -12; p.Lean = 2.4f; p.Drop = 2.6f; p.Glow = 1;
                p.FootL = V(-3.4f, 4, 0); p.FootR = V(3.4f, -4, 0);
            });
            var felt = With(braced, (ref Pose p) => { p.HandL.F = 5.6f; p.Lean = 0.2f; p.Drop = 3.2f; p.Twist = -2; });
            return WardenBuild(left, WardenThen(
                St(0.06f, middle, Ease.In, Beat.Strike, least: 2),
                St(0.1f, right, Ease.Out, Beat.Swing, least: 4),
                St(0.12f, braced, Ease.Both, Beat.Swing, least: 5),
                St(0.06f, felt, Ease.Out, Beat.Swing, least: 2),
                St(0.14f, braced, Ease.Out, least: 4),
                St(0.14f, braced, least: 2),
                St(0.06f, felt, Ease.Out, Beat.Swing, least: 2),
                St(0.14f, braced, Ease.Out, least: 4),
                St(0.14f, braced, least: 2)),
                WardenBack(rest, braced, 0.08f, 0.18f));
        }

        // The seal written on the floor with the staff's head as a brush, a stroke to each corner; the staff lifted in
        // both hands and stamped down from the knees; and what is written shoved off level with the point.
        static Clip WardenSealClip(Pose rest)
        {
            Pose Stroke(float yaw, float pitch, float right, float ahead, float up, float twist) => With(WardenBrush(rest, yaw, pitch, right, ahead, up, twist, 2.6f, 2.6f), (ref Pose p) => p.Nod = 0.6f);
            var above = With(WardenUpright(rest, 3.6f, 14.5f, -1, -1.6f), (ref Pose p) => p.Nod = -0.8f);
            var stamped = With(WardenUpright(rest, 6, 6, 3.6f, 5), (ref Pose p) => { p.Nod = 1.2f; p.Shut = 1; p.FootL = V(-3.8f, 4, 0); p.FootR = V(3.8f, -3.5f, 0); });
            var sent = With(WardenUpright(rest, 9, 8, 4, 2.6f), (ref Pose p) => { p.Yaw = 0; p.Pitch = 6; p.HandL = V(-1, 5, 7.6f); p.Twist = -22; p.FootL = V(-3, 6, 0); p.FootR = V(3.4f, -5, 0); });
            return WardenBuild(WardenBrush(rest, 10, 40, 4, 4, 11, 6, 0.6f, 0.6f), WardenThen(
                St(0.07f, Stroke(-34, -10, 6, 7, 7.5f, -20), Ease.In, Beat.Strike, least: 3),
                St(0.07f, Stroke(40, -10, 2, 7.5f, 7.5f, 14), Ease.Both, Beat.Swing, least: 3),
                St(0.07f, Stroke(62, -30, 0, 5, 7.5f, 22), Ease.Both, Beat.Swing, least: 2),
                St(0.08f, Stroke(-58, -30, 6.5f, 4, 7.5f, -18), Ease.Both, Beat.Swing, least: 3),
                St(0.08f, above, Ease.Out, Beat.Swing, least: 4),
                St(0.05f, stamped, Ease.In, Beat.Swing, least: 3),
                St(0.1f, stamped, least: 2),
                St(0.09f, sent, Ease.Out, Beat.Swing, least: 4),
                St(0.14f, With(sent, (ref Pose p) => { p.HandR.F = 9.6f; p.Lean = 4.4f; }), Ease.Out, least: 3)),
                WardenBack(rest, sent, 0.11f, 0.18f));
        }

        // Both arms thrown wide to let the lines out; the lines gathered on the staff as it comes round level; then it
        // is rowed: hauled in to the hips, reached out, and hauled again right back on the heels; and planted.
        static Clip WardenDrawingClip(Pose rest)
        {
            var thrown = With(rest, (ref Pose p) =>
            {
                p.HandR = V(9, 4, 10.5f); p.HandL = V(-9, 4, 10.5f); p.Yaw = -80; p.Pitch = 16; p.Lean = 2.2f; p.Drop = 1; p.Glow = 1;
                p.FootL = V(-4, 2, 0); p.FootR = V(4, -1, 0);
            });
            var taken = With(WardenLevel(rest, 8.6f, 11, 2.6f, 1), (ref Pose p) => { p.FootL = V(-3.6f, 4.5f, 0); p.FootR = V(3.6f, -2, 0); });
            var first = With(taken, (ref Pose p) => { p.HandR = V(5, 2.6f, 7.5f); p.HandL = V(-5, 2.6f, 7.5f); p.Lean = -2.8f; p.Drop = 3.4f; p.Shut = 1; });
            var again = With(taken, (ref Pose p) => { p.HandR = V(5, 8, 9.5f); p.HandL = V(-5, 8, 9.5f); p.Lean = 1.8f; p.Drop = 2.4f; });
            var second = With(taken, (ref Pose p) => { p.HandR = V(5, 1.4f, 6); p.HandL = V(-5, 1.4f, 6); p.Lean = -4.6f; p.Drop = 5.4f; p.Shut = 1; p.Nod = -0.6f; p.FootL = V(-4, 6, 0); p.FootR = V(4, -2, 0); });
            var down = With(WardenUpright(rest, 5, 7, 2.4f, 3.4f), (ref Pose p) => p.Nod = 0.8f);
            return WardenBuild(With(rest, (ref Pose p) => { p.HandR = V(3.5f, 4, 9); p.HandL = V(-3, 4, 9); p.Yaw = -50; p.Pitch = 60; p.Drop = 2.4f; p.Lean = 1; p.Glow = 1; }), WardenThen(
                St(0.05f, thrown, Ease.In, Beat.Strike, least: 2),
                St(0.06f, thrown, least: 1),
                St(0.17f, taken, Ease.Both, Beat.Swing, least: 6),
                St(0.11f, first, Ease.Out, Beat.Swing, least: 4),
                St(0.1f, again, Ease.Both, Beat.Swing, least: 4),
                St(0.14f, second, Ease.Out, Beat.Swing, least: 5),
                St(0.09f, down, Ease.In, Beat.Swing, least: 4),
                St(0.16f, down, least: 2)),
                WardenBack(rest, down));
        }

        // The staff's foot struck on the floor three times, each from higher and with more of the body in it.
        static Clip WardenResonanceClip(Pose rest)
        {
            Pose Up(float high, float drop) => With(WardenEase(rest), (ref Pose p) =>
            {
                p.HandR = V(4.8f, 4.2f, high); p.HandL = V(-3, 5, 11); p.Yaw = -60; p.Pitch = 87; p.Glow = 1; p.Drop = drop; p.Lean = -0.4f; p.Nod = -0.4f; p.Twist = 6;
            });
            Pose Down(float drop, float left) => With(WardenEase(rest), (ref Pose p) =>
            {
                p.HandR = V(4.8f, 4.2f, 6.4f); p.HandL = V(left, 5, 9.5f); p.Yaw = -60; p.Pitch = 87; p.Glow = 1; p.Drop = drop; p.Lean = 1.4f; p.Nod = 0.5f; p.Twist = -8;
                p.FootL = V(-3.4f, 1, 0); p.FootR = V(3.4f, -1, 0);
            });
            var last = With(WardenUpright(rest, 4.6f, 6.6f, 2, 3.4f), (ref Pose p) => { p.Nod = 1; p.Shut = 1; });
            return WardenBuild(Up(11, -0.4f), WardenThen(
                St(0.07f, Down(1.4f, -3), Ease.In, Beat.Strike, least: 3),
                St(0.1f, With(Down(1.4f, -3), (ref Pose p) => p.Drop = 1), least: 2),
                St(0.13f, Up(12.5f, -1), Ease.Out, Beat.Swing, least: 4),
                St(0.07f, Down(2.2f, -5), Ease.In, Beat.Swing, least: 3),
                St(0.08f, With(Down(2.2f, -5), (ref Pose p) => p.Drop = 1.8f), least: 2),
                St(0.15f, With(WardenUpright(rest, 3.6f, 14.5f, -1, -1.8f), (ref Pose p) => { p.Nod = -0.8f; }), Ease.Out, Beat.Swing, least: 5),
                St(0.07f, last, Ease.In, Beat.Swing, least: 4),
                St(0.36f, With(last, (ref Pose p) => p.Drop = 2.6f), Ease.Out, least: 5)),
                WardenBack(rest, last, 0.12f, 0.22f));
        }

        // The whole of it gathered between the hands and crushed; then thrown open, the back arched, and the breath let
        // go as the paper falls.
        static Clip WardenBurstClip(Pose rest)
        {
            var wide = With(rest, (ref Pose p) => { p.HandR = V(9, 3, 9); p.HandL = V(-9, 3, 9.5f); p.Yaw = -50; p.Pitch = 60; p.Lean = 0; p.Drop = 0.6f; p.Glow = 1; });
            var crushed = With(WardenUpright(rest, 5.6f, 8.6f, 2.6f, 4), (ref Pose p) => { p.Nod = 1.2f; p.Shut = 1; });
            var open = With(rest, (ref Pose p) =>
            {
                p.HandR = V(9.4f, 0.5f, 13); p.HandL = V(-9.4f, 0.5f, 13.5f); p.Yaw = -88; p.Pitch = 48; p.Lean = -2.4f; p.Drop = -1; p.Nod = -1; p.Glow = 1;
                p.FootL = V(-4.2f, 1, 0); p.FootR = V(4.2f, -1, 0);
            });
            var spent = With(rest, (ref Pose p) => { p.HandR = V(7.4f, 1.5f, 8); p.HandL = V(-7, 2.5f, 6.5f); p.Yaw = -84; p.Pitch = 74; p.Lean = 1.6f; p.Drop = 1.6f; p.Nod = 1; p.Shut = 1; p.Glow = 0.6f; });
            return WardenBuild(wide, WardenThen(
                St(0.08f, crushed, Ease.In, Beat.Strike, least: 3),
                St(0.03f, crushed, least: 1),
                St(0.09f, open, Ease.Out, Beat.Swing, least: 4),
                St(0.34f, With(open, (ref Pose p) => { p.HandR.U = 12; p.HandL.U = 12.4f; p.Lean = -1.6f; p.Drop = -0.4f; }), Ease.Out, least: 5),
                St(0.26f, spent, Ease.Both, least: 6),
                St(0.14f, spent, least: 2)),
                WardenBack(rest, spent, 0.1f, 0.22f));
        }

        // A whole turn on the heel with the staff held out low, a stake struck in at every eighth; the staff stood up in
        // both hands from the knees and the walls raised with it to the toes; and locked with one blow.
        static Clip WardenGuardianClip(Pose rest)
        {
            Pose Round(float pivot, float drop) => With(WardenBrush(rest, -30, -8, 8, 5, 7.5f, -14, 1.6f, drop), (ref Pose p) => { p.Pivot = pivot; p.HandL = V(-7, -1, 9); });
            Pose Faced(Pose pose) => With(pose, (ref Pose p) => p.Pivot = 360);
            var low = Faced(With(WardenUpright(rest, 5.4f, 6, 3, 5.4f), (ref Pose p) => { p.Nod = 1.2f; p.Shut = 1; }));
            var lifted = Faced(With(WardenUpright(rest, 3, 15.6f, -1.2f, -2), (ref Pose p) => p.Nod = -1.2f));
            var locked = Faced(With(WardenUpright(rest, 5.4f, 6.8f, 2.4f, 3.8f), (ref Pose p) => { p.Nod = 0.8f; p.FootL = V(-4, 3, 0); p.FootR = V(4, -2.5f, 0); }));
            return WardenBuild(Round(-40, 1), WardenThen(
                St(0.08f, Round(40, 2.6f), Ease.In, Beat.Strike, least: 3),
                St(0.32f, Round(350, 2.6f), Ease.Even, Beat.Swing, least: 10),
                St(0.09f, low, Ease.Both, Beat.Swing, least: 4),
                St(0.06f, low, least: 1),
                St(0.2f, lifted, Ease.Both, Beat.Swing, least: 7),
                St(0.05f, With(lifted, (ref Pose p) => p.HandR.U = 16), least: 1),
                St(0.06f, locked, Ease.In, Beat.Swing, least: 4),
                St(0.32f, With(locked, (ref Pose p) => p.Drop = 3), Ease.Out, least: 4),
                St(0.12f, Faced(Upright(WardenEase(rest), locked)), Ease.In, least: 4),
                St(0.2f, Faced(WardenEase(rest)), Ease.Out, least: 5)));
        }

        // Sanctuary: the four corners paced round, the staff's foot struck down at each; the roof carried
        // up on the staff in both hands, slowly, to the toes; held with the eyes shut; and the staff brought down once.
        static Clip WardenSanctuaryClip(Pose rest)
        {
            // Turned to each of the four corners in order, and the staff's foot struck down at it.
            Pose Struck(float pivot) => With(WardenUpright(rest, 6, 6.4f, 2.6f, 3.6f), (ref Pose p) => { p.Pivot = pivot; p.Nod = 0.8f; });
            Pose Raised(float pivot) => With(WardenUpright(rest, 4, 12.5f, 0, -0.4f), (ref Pose p) => p.Pivot = pivot);
            Pose Faced(Pose pose) => With(pose, (ref Pose p) => p.Pivot = 360);
            var gathered = With(WardenUpright(rest, 4.6f, 6.5f, 2.4f, 4), (ref Pose p) => { p.Nod = 1.2f; p.Shut = 1; });
            var raised = With(WardenUpright(rest, 3, 15.4f, -1, -1.8f), (ref Pose p) => { p.Nod = -1.2f; });
            var borne = With(raised, (ref Pose p) => { p.HandR.U = 16.4f; p.HandL.U = 14.8f; p.Drop = -2.2f; p.Hop = 1; });
            var still = With(raised, (ref Pose p) => { p.HandR.U = 16; p.HandL.U = 14.4f; p.Drop = -1.6f; p.Shut = 1; p.Nod = -0.6f; });
            var rung = With(WardenUpright(rest, 5, 6.4f, 2.6f, 4.4f), (ref Pose p) => { p.Nod = 1.4f; p.Shut = 1; p.FootL = V(-3.8f, 3, 0); p.FootR = V(3.8f, -3, 0); });
            gathered = Faced(gathered); raised = Faced(raised); borne = Faced(borne); still = Faced(still); rung = Faced(rung);
            return WardenBuild(Raised(20), WardenThen(
                St(0.09f, Struck(45), Ease.In, Beat.Strike, least: 3),
                St(0.09f, Raised(100), Ease.Both, Beat.Swing, least: 4),
                St(0.07f, Struck(135), Ease.In, Beat.Swing, least: 3),
                St(0.1f, Raised(190), Ease.Both, Beat.Swing, least: 4),
                St(0.07f, Struck(225), Ease.In, Beat.Swing, least: 3),
                St(0.1f, Raised(280), Ease.Both, Beat.Swing, least: 4),
                St(0.07f, Struck(315), Ease.In, Beat.Swing, least: 3),
                St(0.06f, Struck(318), least: 1),
                St(0.15f, gathered, Ease.Both, Beat.Swing, least: 5),
                St(0.62f, raised, Ease.Both, least: 10),
                St(0.3f, borne, Ease.In, least: 4),
                St(0.08f, still, Ease.Out, Beat.Swing, least: 3),
                St(0.78f, With(still, (ref Pose p) => p.Drop = -1.3f), Ease.Both, least: 5),
                St(0.08f, With(still, (ref Pose p) => { p.HandR.U = 16.6f; p.HandL.U = 15; p.Drop = -2.2f; p.Shut = 0; }), Ease.Out, least: 2),
                St(0.08f, rung, Ease.In, Beat.Swing, least: 5),
                St(0.5f, With(rung, (ref Pose p) => p.Drop = 3.6f), Ease.Out, least: 5),
                St(0.16f, Faced(Upright(WardenEase(rest), rung)), Ease.In, least: 4),
                St(0.3f, Faced(WardenEase(rest)), Ease.Out, least: 6)));
        }

        // The net of heaven: four lines caught out of the air in both hands; hauled down to the hips; held, wrung a
        // notch tighter each second; and the knot cut with the staff, one stroke from left to right.
        static Clip WardenNetClip(Pose rest)
        {
            var reach = With(rest, (ref Pose p) => { p.HandR = V(9, 3, 14); p.HandL = V(-9, 3, 14.5f); p.Yaw = -70; p.Pitch = 62; p.Lean = -1; p.Drop = -1.4f; p.Nod = -1; p.Glow = 1; });
            var clasped = WardenUpright(rest, 5.4f, 10.5f, 1.4f, 2);
            var hauled = With(WardenUpright(rest, 4.2f, 6.8f, 0.4f, 5), (ref Pose p) => { p.Nod = 0.6f; p.FootL = V(-4.4f, 3, 0); p.FootR = V(4.4f, -2.5f, 0); });
            // The staff is the bar of a windlass: each notch lays it further over, and the weight goes down on it.
            Pose Wrung(float pitch, float drop, float twist) => With(hauled, (ref Pose p) => { p.Yaw = 90; p.Pitch = pitch; p.Twist = twist; p.Head = -twist * 0.6f; p.Drop = drop; p.HandR = V(4, 4.6f, 7.6f); p.HandL = V(-4, 4.6f, 7.6f); p.Shut = 1; });
            var drawn = With(rest, (ref Pose p) =>
            {
                p.HandR = V(-2, 4.5f, 11.5f); p.HandL = V(-5.5f, 3, 10.5f); p.Yaw = 78; p.Pitch = 22; p.Twist = 34; p.Lean = 0; p.Drop = 1; p.Glow = 1; p.Head = -16;
                p.FootR = V(3.6f, 3, 0); p.FootL = V(-3.6f, -2.5f, 0);
            });
            var cut = With(drawn, (ref Pose p) => { p.HandR = V(9, 4, 8); p.HandL = V(-6.5f, 0, 8.5f); p.Yaw = -66; p.Pitch = 8; p.Twist = -30; p.Lean = 3; p.Drop = 3.4f; p.Head = 12; p.FootR = V(3.6f, 5, 0); p.FootL = V(-3.6f, -4.5f, 0); });
            return WardenBuild(reach, WardenThen(
                St(0.08f, clasped, Ease.In, Beat.Strike, least: 3),
                St(0.3f, hauled, Ease.Out, Beat.Swing, least: 6),
                St(0.55f, With(hauled, (ref Pose p) => p.Drop = 4.4f), Ease.Both, least: 4),
                St(0.08f, Wrung(52, 5, 10), Ease.In, Beat.Swing, least: 3),
                St(0.6f, Wrung(56, 4.4f, 8), Ease.Out, least: 4),
                St(0.08f, Wrung(14, 5.6f, 16), Ease.In, Beat.Swing, least: 4),
                St(0.6f, Wrung(18, 5, 14), Ease.Out, least: 4),
                St(0.08f, Wrung(-26, 6.2f, 24), Ease.In, Beat.Swing, least: 4),
                St(0.36f, Wrung(-22, 5.8f, 22), Ease.Out, least: 3),
                St(0.18f, drawn, Ease.Both, Beat.Swing, least: 6),
                St(0.06f, drawn, least: 1),
                St(0.06f, cut, Ease.In, Beat.Swing, least: 4),
                St(0.42f, With(cut, (ref Pose p) => { p.HandR = V(9.4f, 2.8f, 7.6f); p.Yaw = -76; p.Drop = 3; }), Ease.Out, least: 5)),
                WardenBack(rest, cut, 0.14f, 0.28f));
        }
    }
}
