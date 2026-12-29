using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The knight's motions (Docs/PlayerMotion.md 3): the shield goes first, the weight stays low, and everything ends
    // with a stamp and a stop. A kite shield hangs on the left arm all the time; at ease it is held before the body and
    // the sword is carried low behind it.
    // The shield is the knight's own layer (WarriorWear), so three fields of the pose that a sword does not use say how it
    // is held: Draw is how far it is turned in its own plane (degrees, clockwise as the viewer sees it), Arrow whether it
    // is out of the hand (thrown, over a half), Glow how brightly it is lit (0 to 1).
    static partial class HeroArt
    {
        // At ease: the shield before the chest, the sword low behind, one foot ahead.
        static Pose WarriorEase(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.Twist = -16;
            p.Drop = 0.8f;
            p.Lean = 0.4f;
            p.HandL = V(-2.8f, 6, 6.2f);
            p.HandR = V(6, -1.4f, 5);
            p.Yaw = -150;
            p.Pitch = -24;
            p.FootL = V(-3, 2, 0);
            p.FootR = V(3, -1.6f, 0);
        });

        // Behind the shield: knees deep, the shield square ahead, the sword drawn back.
        static Pose WarriorBrace(Pose rest) => With(WarriorEase(rest), (ref Pose p) =>
        {
            p.Twist = -20;
            p.Drop = 3.5f;
            p.Lean = 1.5f;
            p.HandL = V(-1.6f, 6, 6.5f);
            p.HandR = V(6.4f, -3, 6);
            p.FootL = V(-3, 4, 0);
            p.FootR = V(3.4f, -4, 0);
        });

        static Clip WarriorBuild(Pose from, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = true;
            return clip;
        }

        static Stage[] WarriorBeats(params Stage[] stages) => stages;

        // Up again from wherever a blow stopped: the weight comes back over the feet first, then the arms.
        static Stage[] WarriorRise(Pose rest, Pose last, float seconds = 0.18f)
        {
            var ease = WarriorEase(rest);
            var half = Lerp(last, ease, 0.45f);
            half.Drop = last.Drop * 0.75f;
            return WarriorBeats(St(seconds * 0.45f, half, Ease.In, least: 2), St(seconds * 0.55f, ease, Ease.Out, least: 3));
        }

        static partial void WarriorClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // The shield goes with a sword; with anything else in hand the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Sword) return;
            var ease = WarriorEase(rest);
            var brace = WarriorBrace(rest);
            switch (what)
            {
                case OwnStand:
                {
                    // A slow breath: the shield sinks and is lifted again.
                    var low = With(ease, (ref Pose p) => { p.Drop += 0.7f; p.HandL.U -= 0.5f; p.HandR.U -= 0.6f; p.Pitch -= 4; });
                    clip = Build(ease, St(0.9f, low, Ease.Both, least: 4), St(0.8f, ease, Ease.Both, least: 4));
                    clip.Loops = true;
                    clip.AtEase = true;
                    break;
                }
                case OwnWalk:
                {
                    // Heavy steps, a stamp at each; the shield stays where it is and the body moves behind it.
                    var frames = new List<Pose>();
                    var seconds = new List<float>();
                    var beats = new List<Beat>();
                    for (int i = 0; i < WalkFrames; i++)
                    {
                        float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                        frames.Add(With(ease, (ref Pose p) =>
                        {
                            p.FootR = V(3, 3.2f * swing, Math.Max(0, lift) * 2);
                            p.FootL = V(-3, -3.2f * swing, Math.Max(0, -lift) * 2);
                            p.HandR.F -= swing * 1.8f;
                            p.HandL.F -= swing * 0.5f;
                            p.Twist -= 5 * swing;
                            p.Lean = 1.2f;
                            p.Drop = 1.1f - MathF.Abs(lift) * 1.1f;
                            p.Shift = swing * 0.3f;
                        }));
                        seconds.Add(0.0625f);
                        beats.Add(Beat.Step);
                    }
                    clip = Finish(frames, seconds, beats, 0, true);
                    clip.AtEase = true;
                    break;
                }
                case OwnEase:
                    clip = WarriorBuild(rest, WarriorBeats(St(0.2f, ease, Ease.Both, least: 5)));
                    break;
                case OwnHurt:
                {
                    // Taken on the shield: it is driven back into the chest and the heels dig in.
                    var hit = With(ease, (ref Pose p) => { p.Lean = -3; p.Drop = 2.6f; p.Twist = 6; p.Nod = 1; p.HandL = V(-3, 2.6f, 7.5f); p.HandR = V(7, -2, 6); p.FootR = V(3.4f, -4, 0); });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.04f, hit, Ease.Out, Beat.Strike), St(0.09f, hit)), WarriorRise(rest, hit, 0.14f));
                    break;
                }
                case "shield_bash":
                {
                    // One step in and the whole weight behind the shield's face.
                    var back = With(brace, (ref Pose p) => { p.Twist = 14; p.Lean = -1.5f; p.HandL = V(-3.5f, 2, 6.5f); });
                    var hit = With(brace, (ref Pose p) =>
                    {
                        p.Twist = -46; p.Lean = 5; p.Drop = 2.8f; p.Head = 0;
                        p.HandL = V(-0.6f, 9, 7.8f); p.HandR = V(6.5f, -5, 5); p.Yaw = -60; p.Pitch = -8;
                        p.FootL = V(-2.5f, 7, 0); p.FootR = V(3.4f, -5.5f, 0); p.Glow = 1;
                    });
                    var stop = With(hit, (ref Pose p) => { p.Lean = 4; p.HandL.F = 8; p.Glow = 0.3f; });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.04f, back, Ease.Out, Beat.Swing), St(0.05f, hit, Ease.In, Beat.Strike), St(0.05f, hit), St(0.08f, stop, Ease.Out)), WarriorRise(rest, stop));
                    break;
                }
                case "block_stance":
                {
                    // Sinks behind the shield and stays: only the eyes over its rim, the sword levelled past it.
                    var lift = With(brace, (ref Pose p) => { p.Drop = 0; p.HandL = V(-1.6f, 4.5f, 10); p.FootL.U = 2; });
                    var set = With(brace, (ref Pose p) =>
                    {
                        p.Twist = -30; p.Drop = 5; p.Lean = 1; p.Nod = 0.5f;
                        p.HandL = V(-0.8f, 6, 7.5f); p.HandR = V(5.5f, -3.5f, 9.5f); p.Yaw = 4; p.Pitch = 8;
                        p.FootL = V(-3.4f, 5, 0); p.FootR = V(3.8f, -5, 0); p.Glow = 0.8f;
                    });
                    var held = With(set, (ref Pose p) => { p.Drop = 4.5f; p.Glow = 0; });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.04f, lift, Ease.Out, Beat.Swing), St(0.05f, set, Ease.In, Beat.Strike), St(0.1f, set), St(0.16f, held, Ease.Both, least: 3), St(0.14f, held)), WarriorRise(rest, held));
                    break;
                }
                case "taunt":
                {
                    // The flat of the sword on the shield, twice, and the arms thrown wide: here I am.
                    var up = With(brace, (ref Pose p) => { p.Drop = 1; p.Twist = -14; p.Lean = 0; p.HandL = V(-3, 6, 7.5f); p.HandR = V(6.5f, 3, 11); p.Yaw = 10; p.Pitch = 70; });
                    var clang = With(up, (ref Pose p) => { p.Drop = 2.4f; p.Twist = 12; p.Lean = 1.5f; p.Nod = 0.6f; p.HandL = V(-2.5f, 6.5f, 7.5f); p.HandR = V(2.5f, 5.5f, 8); p.Yaw = 62; p.Pitch = 22; p.Glow = 1; });
                    var off = With(up, (ref Pose p) => { p.HandR = V(6, 4, 9.5f); p.Yaw = 25; p.Pitch = 50; });
                    var wide = With(ease, (ref Pose p) =>
                    {
                        p.Twist = 0; p.Lean = -1.6f; p.Drop = 1.5f; p.Nod = -1;
                        p.HandL = V(-9, 2, 9); p.HandR = V(9, 1.5f, 8.5f); p.Yaw = -70; p.Pitch = 34;
                        p.FootL = V(-4.2f, 1, 0); p.FootR = V(4.2f, -1, 0);
                    });
                    clip = WarriorBuild(ease, WarriorBeats(
                        St(0.04f, up, Ease.Out, Beat.Swing), St(0.04f, clang, Ease.In, Beat.Strike), St(0.05f, clang),
                        St(0.05f, off, Ease.Out, Beat.Swing), St(0.04f, clang, Ease.In, Beat.Strike), St(0.05f, clang),
                        St(0.07f, wide, Ease.Out, Beat.Swing, least: 2), St(0.2f, wide)), WarriorRise(rest, wide));
                    break;
                }
                case "charge":
                {
                    // Arrives sliding, folded behind the shield, the back leg trailing long; then heaves it up under
                    // whoever stands there.
                    var slide = With(brace, (ref Pose p) =>
                    {
                        p.Twist = -40; p.Lean = 7; p.Drop = 5.5f; p.Nod = 1;
                        p.HandL = V(-0.8f, 9, 6); p.HandR = V(6, -6, 5.5f); p.Yaw = 172; p.Pitch = 6;
                        p.FootL = V(-2.5f, 7.5f, 0); p.FootR = V(3, -8, 0); p.Glow = 0.5f; p.Draw = 12;
                    });
                    var heave = With(slide, (ref Pose p) => { p.Lean = 4; p.Drop = 1; p.Nod = -0.6f; p.HandL = V(-0.8f, 8.5f, 12); p.FootR = V(3, -5, 0); p.Glow = 1; p.Draw = -14; });
                    var stop = With(heave, (ref Pose p) => { p.Drop = 2; p.HandL.U = 10; p.Lean = 3; p.Glow = 0; p.Draw = 0; });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.03f, slide, Ease.Out, Beat.Strike), St(0.05f, slide), St(0.05f, heave, Ease.In, Beat.Strike), St(0.09f, heave), St(0.08f, stop, Ease.Both, least: 2)), WarriorRise(rest, stop, 0.2f));
                    break;
                }
                case "guardian_oath":
                {
                    // The sword upright before the face, the shield over the heart; then down on one knee and the blade
                    // laid toward the one it is sworn to.
                    var salute = With(ease, (ref Pose p) =>
                    {
                        p.Twist = 0; p.Lean = -0.6f; p.Drop = 0;
                        p.HandR = V(1.2f, 4.5f, 8.5f); p.Yaw = 0; p.Pitch = 88; p.HandL = V(-3, 4, 6.5f);
                        p.FootL = V(-2.4f, 0, 0); p.FootR = V(2.4f, 0, 0); p.Glow = 0.5f;
                    });
                    var kneel = With(salute, (ref Pose p) =>
                    {
                        p.Lean = 1.5f; p.Drop = 6; p.Nod = 1.6f; p.Shut = 1;
                        p.HandR = V(3.5f, 7.5f, 8); p.Yaw = 0; p.Pitch = 12; p.HandL = V(-1, 4.4f, 7);
                        p.FootL = V(-3, 5, 0); p.FootR = V(3, -4.5f, 0); p.Glow = 1;
                    });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.09f, salute, Ease.Out, Beat.Swing, least: 2), St(0.12f, salute), St(0.08f, kneel, Ease.In, Beat.Swing, least: 2), St(0.26f, kneel)), WarriorRise(rest, With(kneel, (ref Pose p) => p.Shut = 0), 0.22f));
                    break;
                }
                case "whirlwind":
                {
                    // Round once with the sword at arm's length and the shield flung out against it, down into a wide
                    // stance with the blade past the body.
                    var wind = With(brace, (ref Pose p) => { p.Twist = -46; p.Drop = 3; p.HandR = V(7, -4, 7); p.Yaw = -110; p.Pitch = 0; p.HandL = V(-5, 5, 7.5f); });
                    var turn = With(brace, (ref Pose p) =>
                    {
                        p.Twist = 0; p.Lean = 0; p.Drop = 3; p.HandR = V(9, 3, 8); p.Yaw = -60; p.Pitch = 2; p.HandL = V(-8.5f, -1, 8);
                        p.FootL = V(-4, 1.5f, 0); p.FootR = V(4, -1.5f, 0); p.Glow = 0.4f;
                    });
                    Pose At(float degrees) => With(turn, (ref Pose p) => { p.Pivot = degrees; p.FootR.U = degrees < 300 ? 1.4f : 0; });
                    var end = With(turn, (ref Pose p) =>
                    {
                        p.Pivot = 360; p.Twist = 34; p.Drop = 5; p.Lean = 2.5f; p.HandR = V(2, 7.5f, 6); p.Yaw = 58; p.Pitch = -6; p.HandL = V(-7.5f, -1, 7.5f);
                        p.FootL = V(-4, -4, 0); p.FootR = V(4, 5, 0); p.Glow = 0;
                    });
                    var up = new List<Stage>();
                    foreach (var stage in WarriorRise(rest, end)) up.Add(new Stage { Seconds = stage.Seconds, To = With(stage.To, (ref Pose p) => p.Pivot = 360), Ease = stage.Ease, Beat = stage.Beat, Least = stage.Least });
                    clip = WarriorBuild(ease, WarriorBeats(
                        St(0.04f, wind, Ease.Out, Beat.Swing), St(0.05f, At(110), Ease.In, Beat.Strike), St(0.06f, At(220), Ease.Even, Beat.Swing), St(0.06f, At(310), Ease.Even, Beat.Swing),
                        St(0.05f, end, Ease.Out, Beat.Strike), St(0.14f, end)), up.ToArray());
                    break;
                }
                case "counter_strike":
                {
                    // The shield throws the blow aside to the left, and the sword comes down through the opening.
                    var parry = With(brace, (ref Pose p) => { p.Twist = 24; p.Lean = 0.5f; p.Drop = 1.5f; p.HandL = V(-8, 5, 10); p.HandR = V(6, -1.5f, 13.5f); p.Yaw = -30; p.Pitch = 105; p.Glow = 1; p.Draw = -28; });
                    var cut = With(brace, (ref Pose p) =>
                    {
                        p.Twist = 40; p.Lean = 5; p.Drop = 4; p.Nod = 0.8f; p.HandR = V(1, 8.5f, 4); p.Yaw = 34; p.Pitch = -32; p.HandL = V(-8, 0, 7);
                        p.FootR = V(3, 7, 0); p.FootL = V(-3.4f, -5.5f, 0);
                    });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.05f, parry, Ease.Out, Beat.Strike), St(0.05f, cut, Ease.In, Beat.Strike), St(0.16f, cut)), WarriorRise(rest, cut, 0.2f));
                    break;
                }
                case "iron_skin":
                {
                    // Closed up with the arms crossed, then opened with a stamp: chest out, both fists down.
                    var shut = With(ease, (ref Pose p) => { p.Twist = 0; p.Drop = 4.5f; p.Lean = 1; p.Nod = 2; p.Shut = 1; p.HandL = V(1, 4.6f, 8); p.HandR = V(-0.5f, 4, 6); p.Yaw = 60; p.Pitch = 60; p.FootL = V(-2.6f, 0, 0); p.FootR = V(2.6f, 0, 0); });
                    var open = With(ease, (ref Pose p) =>
                    {
                        p.Twist = 0; p.Drop = 2.5f; p.Lean = -1; p.Nod = -0.8f; p.HandL = V(-8, 1, 4.6f); p.HandR = V(8, 1, 4.6f); p.Yaw = -40; p.Pitch = -40;
                        p.FootL = V(-5, 0, 0); p.FootR = V(5, 0, 0); p.Glow = 1;
                    });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.05f, shut, Ease.Out, Beat.Swing, least: 2), St(0.02f, shut), St(0.04f, open, Ease.In, Beat.Strike), St(0.26f, open)), WarriorRise(rest, open, 0.2f));
                    break;
                }
                case "shield_throw":
                {
                    // Wound up across the chest and let go with the whole left side; the arm stays out where it threw, and
                    // the shield comes back onto it with a jolt.
                    var wind = With(brace, (ref Pose p) => { p.Twist = -52; p.Drop = 3.5f; p.Lean = -1; p.HandL = V(4, 4.5f, 7.5f); p.HandR = V(7, -3, 5.5f); p.Pitch = 0; p.Yaw = -80; p.Draw = 25; });
                    var loose = With(brace, (ref Pose p) =>
                    {
                        p.Twist = 26; p.Drop = 2.5f; p.Lean = 4; p.HandL = V(-5.5f, 8.5f, 9); p.HandR = V(7, -4, 6.5f); p.Yaw = -120; p.Pitch = 0; p.Arrow = 1;
                        p.FootL = V(-3, 6.5f, 0); p.FootR = V(3.4f, -5, 0);
                    });
                    var wait = With(loose, (ref Pose p) => { p.Lean = 2; p.Drop = 1.6f; p.Twist = 0; p.HandL = V(-4, 8, 10); });
                    var caught = With(brace, (ref Pose p) => { p.Lean = -1.5f; p.Drop = 3; p.Twist = 8; p.HandL = V(-3.5f, 4, 8.5f); p.Glow = 1; });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.05f, wind, Ease.Out, Beat.Swing), St(0.05f, loose, Ease.In, Beat.Strike), St(0.14f, loose), St(0.12f, wait, Ease.Both, least: 3), St(0.06f, wait),
                        St(0.04f, caught, Ease.Out, Beat.Strike), St(0.08f, caught)), WarriorRise(rest, caught));
                    break;
                }
                case "war_cry":
                {
                    // Up on the toes, the sword straight at the sky, the shield out for all to see.
                    var crouch = With(brace, (ref Pose p) => { p.Drop = 4.5f; p.Nod = 1.2f; p.HandR = V(5, 1, 5); p.Pitch = 60; p.Yaw = 0; });
                    var cry = With(ease, (ref Pose p) =>
                    {
                        p.Twist = 10; p.Drop = -1; p.Lean = -1.2f; p.Nod = -1.4f; p.HandR = V(4.5f, 1, 17); p.Yaw = 0; p.Pitch = 90; p.HandL = V(-8.5f, 3, 9);
                        p.FootL = V(-4, 2.5f, 0); p.FootR = V(4, -2, 0); p.Glow = 1;
                    });
                    var shake = With(cry, (ref Pose p) => { p.HandR.U = 15.5f; p.Drop = 0; p.Glow = 0.4f; });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.05f, crouch, Ease.Out, Beat.Swing), St(0.06f, cry, Ease.In, Beat.Strike), St(0.14f, cry), St(0.06f, shake, Ease.Both, least: 2), St(0.06f, cry, Ease.Both, least: 2), St(0.16f, cry)), WarriorRise(rest, cry, 0.22f));
                    break;
                }
                case "ground_slam":
                {
                    // Off the ground with the shield over the head, and down on its point with everything there is.
                    var high = With(brace, (ref Pose p) =>
                    {
                        p.Twist = 8; p.Drop = 0; p.Hop = 6; p.Lean = -1.5f; p.Nod = -1; p.HandL = V(-2, 3, 17); p.HandR = V(6, -2, 12); p.Yaw = 180; p.Pitch = 40;
                        p.FootL = V(-3, 1, 1); p.FootR = V(3, -3, 2);
                    });
                    var slam = With(brace, (ref Pose p) =>
                    {
                        p.Twist = -30; p.Hop = 0; p.Drop = 7.5f; p.Lean = 5.5f; p.Nod = 1.6f; p.HandL = V(-1, 7, 4.5f); p.HandR = V(7.5f, -5.5f, 8.5f); p.Yaw = 200; p.Pitch = 34;
                        p.FootL = V(-4, 5.5f, 0); p.FootR = V(4, -6, 0); p.Glow = 1;
                    });
                    var hold = With(slam, (ref Pose p) => { p.Drop = 6.8f; p.Glow = 0; });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.06f, high, Ease.Out, Beat.Strike), St(0.05f, slam, Ease.In, Beat.Strike), St(0.16f, slam), St(0.12f, hold, Ease.Both, least: 2)), WarriorRise(rest, hold, 0.26f));
                    break;
                }
                case "bulwark":
                {
                    // The sword's point into the ground and both hands on it: the wall stands while the knight does.
                    var lift = With(ease, (ref Pose p) => { p.Twist = 0; p.Drop = -0.5f; p.Nod = -1; p.HandR = V(1, 5, 14.5f); p.HandL = V(-3, 4.5f, 11); p.Yaw = 0; p.Pitch = -88; });
                    var plant = With(ease, (ref Pose p) =>
                    {
                        p.Twist = 0; p.Drop = 4.5f; p.Lean = 1.6f; p.Nod = 1.8f; p.HandR = V(0.8f, 5, 9); p.HandL = V(-2.6f, 4.5f, 8.5f); p.Yaw = 0; p.Pitch = -88;
                        p.FootL = V(-5, 0.5f, 0); p.FootR = V(5, 0.5f, 0); p.Glow = 1; p.Shut = 1;
                    });
                    var stand = With(plant, (ref Pose p) => { p.Drop = 2; p.Lean = 0; p.Nod = 0; p.Shut = 0; p.HandR.U = 8; p.HandL.U = 7.5f; p.Glow = 0.4f; });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.06f, lift, Ease.Out, Beat.Swing, least: 2), St(0.05f, plant, Ease.In, Beat.Strike), St(0.5f, plant), St(0.3f, stand, Ease.Both, least: 5), St(0.6f, stand)), WarriorRise(rest, stand, 0.26f));
                    break;
                }
                case "judgement_sword":
                {
                    // Calls it down: the sword held up at the sky in both hands, then swept down with the one that falls.
                    var call = With(ease, (ref Pose p) =>
                    {
                        p.Twist = 0; p.Drop = -0.6f; p.Lean = -1.5f; p.Nod = -1.6f; p.HandR = V(2, 2.5f, 16.5f); p.HandL = V(-3, 3, 14); p.Yaw = 0; p.Pitch = 92;
                        p.FootL = V(-3.4f, 3, 0); p.FootR = V(3.4f, -3, 0); p.Glow = 1;
                    });
                    var back = With(call, (ref Pose p) => { p.Twist = -20; p.Drop = 1; p.Lean = -3; p.Pitch = 125; p.HandR = V(3.5f, 0, 16); });
                    var fall = With(brace, (ref Pose p) =>
                    {
                        p.Twist = 26; p.Lean = 6; p.Drop = 6; p.Nod = 1; p.HandR = V(2, 9, 4.5f); p.Yaw = 6; p.Pitch = -24; p.HandL = V(-7.5f, 0, 8);
                        p.FootR = V(3, 7.5f, 0); p.FootL = V(-3.4f, -6, 0);
                    });
                    clip = WarriorBuild(ease, WarriorBeats(St(0.09f, call, Ease.Out, Beat.Strike), St(0.16f, call), St(0.08f, back, Ease.Both, least: 2), St(0.05f, fall, Ease.In, Beat.Strike), St(0.45f, fall)), WarriorRise(rest, fall, 0.3f));
                    break;
                }
            }
        }

        // ---- The shield ----

        static readonly Rgba WarriorSteel = Rgba.Hex("#A8B4C8"), WarriorSteelLight = Rgba.Hex("#DCE4F0"), WarriorSteelDark = Rgba.Hex("#5A6478"), WarriorSteelDeep = Rgba.Hex("#3C4354");
        static readonly Rgba WarriorGold = Rgba.Hex("#F2C14E"), WarriorGoldLight = Rgba.Hex("#FFE99A"), WarriorStrap = Rgba.Hex("#7A5234");

        // How wide the kite is at each row from its top, of its full half width.
        static readonly float[] WarriorKite = { 0.7f, 1, 1, 1, 1, 0.9f, 0.76f, 0.56f, 0.3f };

        static partial void WarriorWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            // Gauntlets want both hands, as a bow, a staff and a pick do; a bare hand carries only a shield that is worn.
            if (gear.Kind != HeroWeapon.Sword && (gear.Kind != HeroWeapon.None || gear.Shield == null) || gear.Shape == "gauntlet" || pose.Arrow > 0.5f) return;
            // The metal of the one in the shield's slot, or the class's own steel.
            Rgba steel = gear.Shield?.Main ?? WarriorSteel, steelLight = gear.Shield?.Light ?? WarriorSteelLight, steelDark = gear.Shield?.Shade ?? WarriorSteelDark, steelDeep = gear.Shield?.Dark ?? WarriorSteelDeep;

            // Which way the hips face, from the view the trunk is drawn in.
            float facing = 0;
            foreach (var look in new[] { Look.Down, Look.DownSide, Look.Side, Look.UpSide, Look.Up })
                if (WayOf(AngleOf(look) + pose.Pivot + pose.Twist) == (rig.TrunkLook, rig.TrunkFlip)) facing = AngleOf(look) + pose.Pivot;
            // Hanging at the side its face is to the left; the further ahead the arm reaches, the more it faces ahead.
            float ahead = Math.Max(0, Math.Min(1, (pose.HandL.F + 1) / 6));
            float face = (facing + 75 * (1 - ahead)) * Deg;
            float toRight = MathF.Cos(face), away = MathF.Sin(face);
            bool front = away < 0.35f;

            const float half = 3.6f;
            float wide = half * MathF.Max(0.5f, MathF.Abs(away));
            // An arm at full stretch over the head carries it higher than the hand is drawn.
            float cx = rig.HandL.X + toRight * 1.4f, cy = rig.HandL.Y - away * 0.6f - Math.Max(0, Math.Min(5, pose.HandL.U - 12));
            // Beside the body and seen from its far side (the shared fighting stance), the whole of it would be hidden: it is
            // carried a little ahead there, so its rim shows before the chest.
            float sideways = MathF.Cos(facing * Deg);
            cx += sideways * MathF.Abs(sideways) * 5 * Math.Max(0, Math.Min(1, (5.5f - MathF.Abs(pose.HandL.F)) / 2.5f)) * Math.Max(0, Math.Min(1, 8 + pose.HandL.S)) * Math.Max(0, Math.Min(1, 8.5f - pose.HandL.U));
            float turn = pose.Draw * Deg, cos = MathF.Cos(turn), sin = MathF.Sin(turn);
            // The rib and the cross's upright stand out toward the side it faces.
            float rib = toRight * (half - wide) * 0.6f;
            bool lit = pose.Glow > 0.5f;

            var image = new PixelImage(Size, Size);
            int rows = WarriorKite.Length;
            for (int y = Round(cy) - 7; y <= Round(cy) + 7; y++)
                for (int x = Round(cx) - 7; x <= Round(cx) + 7; x++)
                {
                    if (!image.Inside(x, y)) continue;
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float u = dx * cos + dy * sin, v = dy * cos - dx * sin;
                    int row = (int)MathF.Floor(v + 4);
                    if (row < 0 || row >= rows) continue;
                    float edge = MathF.Max(0.5f, wide * WarriorKite[row]);
                    if (MathF.Abs(u) > edge) continue;
                    Rgba color;
                    if (!front) color = row == 3 || row == 4 ? WarriorStrap : MathF.Abs(u) > edge - 1 || row == 0 ? steelDark : steelDeep;
                    else if (MathF.Abs(u - rib) <= 0.55f && row > 0) color = lit ? WarriorGoldLight : WarriorGold;
                    else if (row == 3) color = lit ? WarriorGoldLight : WarriorGold;
                    else if (row == 0 || u < -edge + 1) color = lit ? White : steelLight;
                    else if (u > edge - 1) color = steelDark;
                    else color = lit ? steelLight : steel;
                    image[x, y] = color;
                }
            // Its face toward the viewer, it covers the arm that holds it; from behind, the arm lies over it.
            float depth = MathF.Min(rig.HandL.Depth, ArmDepth(rig.ShoulderL, rig.HandL)) + away * 0.5f;
            layers.Add((depth, front ? 2 : 0, image));
        }
    }
}
