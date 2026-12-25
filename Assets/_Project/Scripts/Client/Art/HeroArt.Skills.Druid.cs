using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The druid's motions (Docs/PlayerMotion.md 3): a hand goes to the earth and what grows there is raised by it. The
    // left palm is always the one that works; the staff is a walking stick they lean on. Slow while it grows, quick at
    // the end. A shift is a body curled up small and let out again: the beast itself is not drawn here (DruidFormArt), so
    // the two shifts are made to be seen coming back, up from all fours.
    static partial class HeroArt
    {
        // At ease: the feet apart on the ground, the knees soft, the palm turned down over the grass.
        static Pose DruidEase(Pose rest) => With(rest, (ref Pose p) =>
        {
            // The staff leans out ahead: its stone stays off the face from the side.
            p.HandR = V(7.2f, 4.6f, 7.6f);
            p.HandL = V(-6.4f, 2.4f, 5.2f);
            p.Yaw = -36;
            p.Pitch = 66;
            p.Twist = -5;
            p.Lean = 0.8f;
            p.Drop = 0.6f;
            p.FootR = V(3.4f, -0.8f, 0);
            p.FootL = V(-3.4f, 0.8f, 0);
        });

        // The palm on the earth: down over the leading left foot, the staff taking the weight.
        static Pose DruidEarth(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(7.6f, 5, 9.4f);
            p.HandL = V(-3.6f, 7, -0.6f);
            p.Yaw = -38;
            p.Pitch = 66;
            p.Twist = -18;
            p.Lean = 3.8f;
            p.Drop = 4.8f;
            p.Nod = 1.2f;
            p.FootL = V(-3.6f, 3.8f, 0);
            p.FootR = V(3.6f, -3.6f, 0);
            p.Glow = 0.5f;
        });

        // On all fours, the staff laid along the ground under the right hand: a beast's way to stand.
        static Pose DruidFours(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(5.2f, 6.5f, 0.8f);
            p.HandL = V(-5.2f, 6.5f, 0);
            p.Yaw = -62;
            p.Pitch = 12;
            p.Lean = 4.6f;
            p.Drop = 5.8f;
            p.Nod = 0.4f;
            p.FootR = V(3.6f, -3.4f, 0);
            p.FootL = V(-3.6f, -2.6f, 0);
        });

        static Clip DruidBuild(Pose from, params Stage[] stages)
        {
            var clip = Build(from, stages);
            clip.AtEase = true;
            return clip;
        }

        static partial void DruidClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // All of it leans on a staff: with anything else in hand the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Staff) return;
            var ease = DruidEase(rest);
            switch (what)
            {
                case OwnStand: clip = Standing(ease); break;
                case OwnWalk: clip = DruidWalk(ease); break;
                case OwnEase:
                    // The staff set down again, the hand let sink over the grass.
                    clip = DruidBuild(rest,
                        St(0.13f, With(ease, (ref Pose p) => { p.HandR.U = 8.6f; p.HandL = V(-6, 3.2f, 7); p.Drop = 0; }), Ease.Both, least: 3),
                        St(0.17f, ease, Ease.Out, least: 4));
                    break;
                case OwnHurt:
                {
                    // Bent like a branch and back.
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.HandL = V(-7, 0, 8); p.HandR = V(7, 0.8f, 8.4f); p.Lean = -2.8f; p.Drop = 1.8f; p.Nod = 1.2f; p.Shut = 1; p.Twist = 12;
                        p.FootR = V(3.6f, -2.8f, 0); p.FootL = V(-3.4f, 1, 0);
                    });
                    clip = DruidBuild(ease,
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.08f, With(hit, (ref Pose p) => { p.Lean = -2; p.Drop = 1.5f; }), least: 2),
                        St(0.08f, With(ease, (ref Pose p) => { p.Lean = 1.6f; p.Drop = 1; }), Ease.Both, least: 3),
                        St(0.08f, ease, Ease.Both, least: 2));
                    break;
                }
                case OwnRoll: clip = DruidBound(ease); break;
                case "thorn_vine": clip = DruidVine(rest, ease); break;
                case "wolf_form": clip = DruidWolf(rest, ease); break;
                case "bear_form": clip = DruidBear(rest, ease); break;
                case "regrowth_rain": clip = DruidRain(rest, ease); break;
                case "claw": clip = DruidClaw(rest, ease); break;
                case "maul": clip = DruidMaul(rest, ease); break;
                case "entangling_roots": clip = DruidRoots(rest, ease); break;
                case "pack_howl": clip = DruidHowl(rest, ease); break;
                case "pack_hunt": clip = DruidHunt(rest, ease); break;
                case "thick_hide": clip = DruidHide(rest, ease); break;
                case "nature_wrath": clip = DruidWrath(rest, ease); break;
                case "ancient_treant": clip = DruidTreant(rest, ease); break;
                case "dragon_awakening": clip = DruidDragon(rest, ease); break;
            }
        }

        // Padding along with the knees soft and the shoulders rolling, the staff set down with every other step, the palm
        // brushing over the grass.
        static Clip DruidWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(3, 3.2f * swing, MathF.Max(0, lift) * 1.6f);
                    p.FootL = V(-3, -3.2f * swing, MathF.Max(0, -lift) * 1.6f);
                    p.HandR.F += -swing * 1.6f;
                    p.HandR.U += MathF.Max(0, -lift) * 1;
                    p.Pitch = 67 - swing * 4;
                    p.HandL.F += swing * 2;
                    p.HandL.U += -MathF.Abs(lift) * 0.4f;
                    p.Twist = -5 - 7 * swing;
                    p.Lean = 1.8f;
                    p.Drop = 0.9f - MathF.Abs(swing) * 0.5f;
                    p.Hop = MathF.Abs(swing) > 0.8f ? 1 : 0;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // The dodge: a low bound like a beast's, the hands reaching for the ground ahead and the legs drawn up after.
        static Clip DruidBound(Pose ease)
        {
            var sprung = With(ease, (ref Pose p) =>
            {
                p.Hop = 2.6f; p.Lean = 4.4f; p.Drop = 2.2f; p.Nod = -0.4f;
                p.HandL = V(-4, 8, 7); p.HandR = V(6, 4, 7); p.Yaw = -150; p.Pitch = 16;
                p.FootR = V(3, -4.6f, 1.4f); p.FootL = V(-3, -4, 1);
            });
            var landing = With(sprung, (ref Pose p) => { p.Hop = 0; p.Drop = 4.2f; p.HandL = V(-4.4f, 7, 2.4f); p.FootR = V(3.2f, -1, 0); p.FootL = V(-3.2f, 1.6f, 0); p.Yaw = -120; p.Pitch = 34; });
            return DruidBuild(ease,
                St(0.05f, sprung, Ease.Out, Beat.Swing, least: 3),
                St(0.1f, With(sprung, (ref Pose p) => { p.Hop = 3.2f; p.HandL.U = 6; }), Ease.Even, least: 2),
                St(0.07f, landing, Ease.In, Beat.Swing, least: 3),
                St(0.09f, ease, Ease.Both, Beat.Swing, least: 4));
        }

        // Thorn vines: the palm slapped down on the earth ahead, a beat of stillness while it takes, and the hand turned up
        // and drawn out of the ground with the fingers open.
        static Clip DruidVine(Pose rest, Pose ease)
        {
            var above = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-5, 4.5f, 10.5f); p.HandR = V(7.4f, 4.6f, 8.4f); p.Yaw = -38; p.Pitch = 66; p.Twist = 10; p.Drop = 1.4f; p.Lean = 0.6f;
                p.FootL = V(-3.5f, 2, 0); p.FootR = V(3.5f, -1.8f, 0);
            });
            var earth = DruidEarth(rest);
            var drawn = With(earth, (ref Pose p) => { p.HandL = V(-4.6f, 6.6f, 8.8f); p.Twist = -4; p.Lean = 1.6f; p.Drop = 1.8f; p.Nod = -0.2f; p.Glow = 1; });
            return DruidBuild(above,
                St(0.05f, earth, Ease.In, Beat.Strike, least: 4),
                St(0.1f, With(earth, (ref Pose p) => { p.Drop = 5.3f; p.Lean = 4.1f; }), Ease.Out, least: 2),
                St(0.17f, drawn, Ease.In, Beat.Swing, least: 5),
                St(0.1f, With(drawn, (ref Pose p) => { p.HandL.U = 9.8f; p.Drop = 1.4f; }), Ease.Out, least: 2),
                St(0.2f, ease, Ease.Both, least: 6));
        }

        // Up from a wolf: off the front feet with a spring, the whole coat shaken out as a wet dog's, and quiet.
        static Clip DruidWolf(Pose rest, Pose ease)
        {
            var fours = DruidFours(rest);
            var up = With(ease, (ref Pose p) => { p.HandR = V(7.6f, 2.4f, 8.4f); p.HandL = V(-7.4f, 2, 8); p.Drop = 1.6f; p.Lean = 1.6f; p.Nod = 1; p.Shut = 1; });
            Pose Shaken(float way) => With(up, (ref Pose p) =>
            {
                p.Head = way * 26; p.Twist = -way * 13; p.Shift = way * 0.8f; p.HandL.S += -way * 0.9f; p.HandR.S += -way * 0.7f; p.Drop = 1.9f;
            });
            return DruidBuild(fours,
                St(0.04f, With(fours, (ref Pose p) => { p.Drop = 6.3f; p.Lean = 4.2f; }), Ease.Out, least: 1),
                St(0.07f, up, Ease.Out, Beat.Strike, least: 5),
                St(0.05f, Shaken(1), Ease.Both, least: 2),
                St(0.06f, Shaken(-1), Ease.Both, least: 3),
                St(0.06f, Shaken(0.9f), Ease.Both, least: 3),
                St(0.06f, Shaken(-0.6f), Ease.Both, least: 3),
                St(0.2f, ease, Ease.Both, least: 5));
        }

        // Up from a bear: the great weight on the hands, heaved back over the heels with the chest out and the arms hanging
        // wide, and a breath let go that brings the shoulders down.
        static Clip DruidBear(Pose rest, Pose ease)
        {
            var fours = With(DruidFours(rest), (ref Pose p) => { p.HandR = V(6.4f, 5.4f, 1); p.HandL = V(-6.4f, 5.4f, 0.4f); p.Drop = 5.4f; p.FootR = V(4, -3, 0); p.FootL = V(-4, -3, 0); });
            var reared = With(ease, (ref Pose p) =>
            {
                p.HandR = V(9, 1.6f, 9.5f); p.HandL = V(-9, 1.6f, 9.5f); p.Yaw = -76; p.Pitch = 58; p.Lean = -2.2f; p.Drop = -1; p.Nod = -1;
                p.FootR = V(4.2f, -1, 0); p.FootL = V(-4.2f, 0.6f, 0);
            });
            var sunk = With(reared, (ref Pose p) => { p.HandR = V(8.4f, 2.4f, 7.4f); p.HandL = V(-8, 2.4f, 6); p.Lean = 1.6f; p.Drop = 2.6f; p.Nod = 1.2f; p.Shut = 1; });
            return DruidBuild(fours,
                St(0.04f, With(fours, (ref Pose p) => p.Drop = 6), Ease.Out, least: 1),
                St(0.07f, With(reared, (ref Pose p) => { p.Drop = 0.6f; p.Lean = -0.6f; p.HandR.U = 7.4f; p.HandL.U = 7.4f; }), Ease.Out, Beat.Strike, least: 5),
                St(0.14f, reared, Ease.Out, least: 3),
                St(0.08f, With(reared, (ref Pose p) => p.HandL.U = 10.2f), least: 2),
                St(0.16f, sunk, Ease.In, least: 5),
                St(0.1f, With(sunk, (ref Pose p) => p.Drop = 3), Ease.Out, least: 2),
                St(0.2f, ease, Ease.Both, least: 5));
        }

        // Healing rain: the cupped palm carried up from the belly to the sky, the face turned up to it with the eyes shut,
        // swaying as a tree does under the drops; then the palm turned over and let down onto the earth's back.
        static Clip DruidRain(Pose rest, Pose ease)
        {
            var cupped = With(ease, (ref Pose p) => { p.HandL = V(-2, 5, 6); p.Drop = 2.8f; p.Nod = 1.2f; p.Lean = 1.6f; p.Glow = 0.5f; });
            var high = With(ease, (ref Pose p) =>
            {
                p.HandL = V(-6.5f, 3, 16.5f); p.HandR = V(8, 1.6f, 10.5f); p.Yaw = -70; p.Pitch = 72; p.Drop = -1; p.Lean = -1.8f; p.Nod = -1.6f; p.Shut = 1; p.Glow = 1;
                p.FootR = V(3.6f, -1.6f, 0); p.FootL = V(-3.6f, 1.6f, 0);
            });
            Pose Swayed(float way) => With(high, (ref Pose p) => { p.Shift = way * 1.1f; p.HandL.S += way * 1.4f; p.HandR.S += way * 0.8f; p.Pivot = way * 4; p.HandL.U = 17; });
            var given = With(ease, (ref Pose p) => { p.HandL = V(-8, 4, 7.4f); p.Drop = 2; p.Nod = 0.8f; p.Lean = 1.2f; p.Glow = 0.8f; });
            return DruidBuild(rest,
                St(0.06f, cupped, Ease.Out, Beat.Strike, least: 3),
                St(0.2f, high, Ease.Both, Beat.Swing, least: 6),
                St(0.17f, Swayed(1), Ease.Both, least: 4),
                St(0.24f, Swayed(-1), Ease.Both, least: 6),
                St(0.17f, high, Ease.Both, least: 4),
                St(0.2f, given, Ease.Both, Beat.Swing, least: 6),
                St(0.18f, ease, Ease.Both, least: 4));
        }

        // Claw: a rake across from the left, one back from the right, and both hands down together.
        static Clip DruidClaw(Pose rest, Pose ease)
        {
            var coiled = With(ease, (ref Pose p) => { p.HandL = V(-8, 0.5f, 12); p.HandR = V(6.5f, 2, 7); p.Twist = 26; p.Drop = 2.4f; p.Lean = 1; p.FootL = V(-3.6f, -1.6f, 0); p.FootR = V(3.6f, 2, 0); });
            var left = With(ease, (ref Pose p) => { p.HandL = V(2, 7.5f, 6); p.HandR = V(7.4f, -0.5f, 9.5f); p.Yaw = -100; p.Pitch = 48; p.Twist = -28; p.Lean = 3.6f; p.Drop = 3; p.FootL = V(-3.6f, 4.6f, 0); p.FootR = V(3.6f, -3, 0); });
            var right = With(left, (ref Pose p) => { p.HandR = V(-0.5f, 7.5f, 6.4f); p.HandL = V(-7, 1.5f, 9.5f); p.Yaw = 34; p.Pitch = 22; p.Twist = 24; });
            var both = With(left, (ref Pose p) => { p.HandR = V(4, 7.4f, 3.4f); p.HandL = V(-4, 7.6f, 3); p.Yaw = -30; p.Pitch = 16; p.Twist = 0; p.Lean = 4.4f; p.Drop = 4.6f; });
            return DruidBuild(coiled,
                St(0.05f, left, Ease.In, Beat.Strike, least: 3),
                St(0.05f, With(left, (ref Pose p) => p.Drop = 3.4f), least: 1),
                St(0.08f, right, Ease.In, Beat.Swing, least: 4),
                St(0.05f, With(right, (ref Pose p) => p.Drop = 3.4f), least: 1),
                St(0.09f, both, Ease.In, Beat.Swing, least: 4),
                St(0.12f, With(both, (ref Pose p) => p.Drop = 5), Ease.Out, least: 2),
                St(0.2f, ease, Ease.Both, least: 6));
        }

        // Maul: reared up with both arms overhead and the whole weight let fall on them.
        static Clip DruidMaul(Pose rest, Pose ease)
        {
            var reared = With(ease, (ref Pose p) => { p.HandR = V(6, 1, 16.5f); p.HandL = V(-6, 1, 16.5f); p.Yaw = -70; p.Pitch = 62; p.Lean = -2.4f; p.Drop = -1; p.Nod = -1; p.Hop = 2.4f; p.FootR = V(4, 0, 0); p.FootL = V(-4, 0, 0); });
            var down = With(ease, (ref Pose p) => { p.HandR = V(5, 6.8f, 1.6f); p.HandL = V(-5, 6.8f, 0.6f); p.Yaw = -46; p.Pitch = 14; p.Lean = 4.8f; p.Drop = 6; p.Nod = 1; p.Hop = 0; p.FootR = V(4.4f, -2.4f, 0); p.FootL = V(-4.4f, -1.4f, 0); });
            return DruidBuild(reared,
                St(0.03f, With(reared, (ref Pose p) => p.Hop = 3), least: 1),
                St(0.05f, down, Ease.In, Beat.Strike, least: 4),
                St(0.2f, With(down, (ref Pose p) => { p.Drop = 6.5f; p.Lean = 4.5f; }), Ease.Out, least: 3),
                St(0.14f, With(down, (ref Pose p) => { p.Drop = 3; p.Lean = 2.4f; p.HandL.U = 4; p.HandR.U = 5.4f; p.Pitch = 44; }), Ease.Both, least: 4),
                St(0.16f, ease, Ease.Both, least: 5));
        }

        // Entangling roots: the staff's foot driven into the ground with both hands and the knees under it; a slow heave
        // round against something that holds, as a rope is wound on a post; and the last quick turn that pulls it tight.
        static Clip DruidRoots(Pose rest, Pose ease)
        {
            var lifted = With(rest, (ref Pose p) => { p.HandR = V(4.6f, 4.5f, 14.5f); p.HandL = V(0.6f, 4.8f, 12.6f); p.Yaw = -48; p.Pitch = 80; p.Lean = -0.8f; p.Drop = -1; p.Nod = -0.4f; p.FootR = V(3.4f, -1, 0); p.FootL = V(-3.4f, 1, 0); });
            var driven = With(lifted, (ref Pose p) => { p.HandR = V(5, 6.4f, 8); p.HandL = V(1.6f, 6.6f, 6); p.Pitch = 76; p.Lean = 3; p.Drop = 4.4f; p.Nod = 1.4f; p.Glow = 1; p.FootR = V(4, -3.4f, 0); p.FootL = V(-4, 3, 0); });
            var wound = With(driven, (ref Pose p) => { p.Twist = 24; p.Pivot = 6; p.Yaw = -10; p.Pitch = 66; p.Drop = 3.6f; p.Lean = 2; p.HandR = V(3.4f, 7, 9); p.HandL = V(-1, 6.4f, 7); });
            var tight = With(driven, (ref Pose p) => { p.Twist = -30; p.Pivot = -6; p.Yaw = -76; p.Pitch = 60; p.Drop = 5.2f; p.Lean = 0.4f; p.HandR = V(6.8f, 4.4f, 7.6f); p.HandL = V(2.6f, 5.2f, 6); p.Nod = 0.6f; });
            return DruidBuild(lifted,
                St(0.03f, With(lifted, (ref Pose p) => p.HandR.U = 15.4f), least: 1),
                St(0.045f, driven, Ease.In, Beat.Strike, least: 3),
                St(0.09f, With(driven, (ref Pose p) => p.Drop = 5), Ease.Out, least: 2),
                St(0.24f, wound, Ease.Both, least: 6),
                St(0.09f, tight, Ease.In, Beat.Swing, least: 4),
                St(0.17f, With(tight, (ref Pose p) => { p.Drop = 5.6f; p.HandR.U = 7; }), Ease.Out, least: 3),
                St(0.26f, ease, Ease.Both, Beat.Swing, least: 7));
        }

        // Pack howl: sunk on the haunches, and the throat drawn out long to the sky with the arms left behind.
        static Clip DruidHowl(Pose rest, Pose ease)
        {
            var sunk = With(DruidFours(rest), (ref Pose p) => { p.HandR = V(5.6f, 5, 3); p.HandL = V(-5.6f, 5, 2.4f); p.Drop = 5; p.Lean = 3; p.Nod = 1.6f; p.Pitch = 24; });
            var howl = With(ease, (ref Pose p) => { p.HandR = V(7.6f, -1.6f, 6.4f); p.HandL = V(-7.6f, -1.6f, 6); p.Yaw = -120; p.Pitch = 40; p.Lean = -1.6f; p.Drop = 1; p.Nod = -2; p.Shut = 1; p.FootR = V(3.8f, -2, 0); p.FootL = V(-3.8f, 2, 0); });
            return DruidBuild(sunk,
                St(0.04f, With(sunk, (ref Pose p) => p.Drop = 5.6f), Ease.Out, least: 1),
                St(0.07f, howl, Ease.Out, Beat.Strike, least: 5),
                St(0.2f, With(howl, (ref Pose p) => { p.Lean = -2.4f; p.Drop = 0.2f; }), Ease.Out, least: 4),
                St(0.12f, With(howl, (ref Pose p) => { p.Lean = -2.1f; p.Drop = 0.6f; p.Head = 7; }), Ease.Both, least: 2),
                St(0.12f, With(howl, (ref Pose p) => { p.Lean = -2.4f; p.Drop = 0.2f; p.Head = -7; }), Ease.Both, least: 3),
                St(0.22f, ease, Ease.Both, Beat.Swing, least: 6));
        }

        // Pack hunt: low over the ground, one arm flung ahead and then the other, a wolf let go with each.
        static Clip DruidHunt(Pose rest, Pose ease)
        {
            var low = With(DruidFours(rest), (ref Pose p) => { p.HandL = V(-6.6f, -1.5f, 5); p.HandR = V(6.2f, 2, 6); p.Yaw = -80; p.Pitch = 36; p.Drop = 4; p.Lean = 2.4f; p.Twist = 22; });
            var first = With(low, (ref Pose p) => { p.HandL = V(-3.6f, 8.6f, 7.4f); p.HandR = V(7.4f, -0.5f, 6.6f); p.Yaw = -120; p.Twist = -24; p.Lean = 4.2f; p.Drop = 3.4f; p.FootL = V(-3.6f, 4.4f, 0); p.FootR = V(3.6f, -4, 0); });
            var second = With(first, (ref Pose p) => { p.HandR = V(4.6f, 7.8f, 8); p.Yaw = -12; p.Pitch = 20; p.HandL = V(-7, 1, 6.4f); p.Twist = 22; });
            return DruidBuild(low,
                St(0.06f, first, Ease.In, Beat.Strike, least: 4),
                St(0.12f, With(first, (ref Pose p) => p.Drop = 3.8f), Ease.Out, least: 2),
                St(0.12f, second, Ease.In, Beat.Swing, least: 5),
                St(0.16f, With(second, (ref Pose p) => p.Drop = 3.9f), Ease.Out, least: 3),
                St(0.24f, ease, Ease.Both, Beat.Swing, least: 7));
        }

        // Thick hide: the arms crossed over the chest and the head drawn in, and the back swelled against it.
        static Clip DruidHide(Pose rest, Pose ease)
        {
            var crossed = With(ease, (ref Pose p) => { p.HandR = V(-1.4f, 4.6f, 10); p.HandL = V(1.4f, 4.2f, 8.6f); p.Yaw = 40; p.Pitch = 58; p.Drop = 4.4f; p.Lean = 2; p.Nod = 2; p.Shut = 1; p.FootR = V(4, -0.8f, 0); p.FootL = V(-4, 0.8f, 0); });
            var swelled = With(ease, (ref Pose p) => { p.HandR = V(8.4f, 2.4f, 8.4f); p.HandL = V(-8.4f, 2.4f, 7.6f); p.Yaw = -64; p.Pitch = 60; p.Drop = 1.4f; p.Lean = -1; p.Nod = 0.2f; p.FootR = V(4.4f, -0.8f, 0); p.FootL = V(-4.4f, 0.8f, 0); p.Glow = 1; });
            return DruidBuild(rest,
                St(0.07f, crossed, Ease.Out, Beat.Strike, least: 4),
                St(0.18f, With(crossed, (ref Pose p) => p.Drop = 5), Ease.Out, least: 3),
                St(0.12f, swelled, Ease.In, Beat.Swing, least: 5),
                St(0.2f, With(swelled, (ref Pose p) => { p.Drop = 1; p.Lean = -1.4f; }), Ease.Out, least: 3),
                St(0.24f, ease, Ease.Both, least: 6));
        }

        // Nature's wrath: both hands to the ground; what is under it hauled up from the heels to the full stretch of the arms,
        // slowly and then all at once; stirred once round overhead; and thrown down again.
        static Clip DruidWrath(Pose rest, Pose ease)
        {
            var earth = With(DruidEarth(rest), (ref Pose p) => { p.HandR = V(5.4f, 6, 6); p.HandL = V(-5, 7, -0.4f); p.Yaw = -40; p.Pitch = 58; p.Twist = 0; p.Drop = 5.6f; p.Lean = 4.2f; p.Nod = 1.6f; });
            var heaved = With(ease, (ref Pose p) => { p.HandR = V(7.6f, 4, 8.6f); p.HandL = V(-7.6f, 4, 8.6f); p.Yaw = -60; p.Pitch = 58; p.Drop = 2.8f; p.Lean = 0.6f; p.Nod = 0.6f; p.Glow = 0.8f; p.FootR = V(4.2f, -1.4f, 0); p.FootL = V(-4.2f, 1.4f, 0); });
            var high = With(heaved, (ref Pose p) => { p.HandR = V(7, 1.6f, 17); p.HandL = V(-7, 1.6f, 17); p.Yaw = -72; p.Pitch = 70; p.Drop = -1; p.Lean = -2; p.Nod = -1.4f; p.Hop = 2; p.Glow = 1; });
            Pose Stirred(float way) => With(high, (ref Pose p) => { p.Hop = 0; p.Shift = way * 1.4f; p.HandR.S += way * 2; p.HandL.S += way * 2; p.Pivot = -way * 9; p.HandR.U = 16 + way; p.HandL.U = 16 - way; p.Pitch = 70 - way * 10; });
            var thrown = With(earth, (ref Pose p) => { p.HandR = V(6.4f, 6.8f, 5); p.HandL = V(-6.4f, 6.8f, 4); p.Yaw = -30; p.Pitch = 22; p.Drop = 5; p.Lean = 4.4f; p.Nod = 0.8f; p.Glow = 1; p.FootR = V(4.2f, -3.4f, 0); p.FootL = V(-4.2f, 3, 0); });
            return DruidBuild(rest,
                St(0.07f, earth, Ease.In, Beat.Strike, least: 5),
                St(0.14f, With(earth, (ref Pose p) => p.Drop = 6.2f), Ease.Out, least: 3),
                St(0.16f, heaved, Ease.In, least: 6),
                St(0.09f, high, Ease.In, Beat.Swing, least: 4),
                St(0.14f, With(high, (ref Pose p) => { p.Hop = 2.6f; p.HandR.U = 17.8f; p.HandL.U = 17.8f; }), Ease.Out, least: 3),
                St(0.14f, Stirred(1), Ease.Both, Beat.Swing, least: 4),
                St(0.2f, Stirred(-1), Ease.Both, Beat.Swing, least: 5),
                St(0.1f, thrown, Ease.In, Beat.Swing, least: 5),
                St(0.22f, With(thrown, (ref Pose p) => p.Drop = 5.6f), Ease.Out, least: 4),
                St(0.3f, ease, Ease.Both, Beat.Swing, least: 8));
        }

        // The tree spirit: the feet set wide and the palm on the earth; drawn up out of it as a trunk is, hand over hand,
        // till the arms stand out like boughs; and there it stands, moving no more than a tree does.
        static Clip DruidTreant(Pose rest, Pose ease)
        {
            var earth = With(DruidEarth(rest), (ref Pose p) => { p.FootR = V(4.4f, -1, 0); p.FootL = V(-4.4f, 1, 0); p.HandL = V(-3, 6, 0); p.Drop = 6; });
            var trunk = With(ease, (ref Pose p) => { p.HandR = V(5, 4, 12); p.HandL = V(-3, 4.6f, 10); p.Pitch = 84; p.Drop = 1.6f; p.Lean = 0.4f; p.Nod = 0.8f; p.Shut = 1; p.Glow = 0.8f; p.FootR = V(4.4f, -1, 0); p.FootL = V(-4.4f, 1, 0); });
            var boughs = With(trunk, (ref Pose p) => { p.HandR = V(9.4f, 1.4f, 14.5f); p.HandL = V(-9.4f, 1.4f, 15); p.Yaw = -78; p.Pitch = 66; p.Drop = -1; p.Lean = -1.2f; p.Nod = -1; p.Glow = 1; });
            Pose Bent(float way) => With(boughs, (ref Pose p) => { p.Shift = way; p.HandR.U += way * 0.9f; p.HandL.U -= way * 0.9f; p.HandR.S += way * 0.8f; p.HandL.S += way * 0.8f; });
            return DruidBuild(rest,
                St(0.07f, earth, Ease.In, Beat.Strike, least: 5),
                St(0.24f, With(earth, (ref Pose p) => p.Drop = 6.5f), Ease.Out, least: 3),
                St(0.34f, trunk, Ease.Both, least: 8),
                St(0.22f, boughs, Ease.In, Beat.Swing, least: 6),
                St(0.3f, Bent(1), Ease.Both, least: 5),
                St(0.4f, Bent(-1), Ease.Both, least: 7),
                St(0.26f, boughs, Ease.Both, least: 4),
                St(0.36f, ease, Ease.Both, least: 9));
        }

        // The dragon: curled down over itself and shaking with what is in it; the back opened and both arms thrown behind
        // like wings; and the neck stretched out ahead for the roar.
        static Clip DruidDragon(Pose rest, Pose ease)
        {
            var curled = With(ease, (ref Pose p) => { p.HandR = V(2.6f, 4.4f, 7); p.HandL = V(-1.4f, 4.4f, 6); p.Yaw = -30; p.Pitch = 66; p.Drop = 5.4f; p.Lean = 2.6f; p.Nod = 2; p.Shut = 1; p.Glow = 0.6f; p.FootR = V(3.8f, -1, 0); p.FootL = V(-3.8f, 1, 0); });
            var wings = With(ease, (ref Pose p) => { p.HandR = V(9.6f, -2, 14); p.HandL = V(-9.6f, -2, 14); p.Yaw = -110; p.Pitch = 50; p.Drop = -1; p.Lean = -2; p.Nod = -1.2f; p.Hop = 3; p.Glow = 1; p.FootR = V(4, -0.6f, 0); p.FootL = V(-4, 0.6f, 0); });
            var roar = With(wings, (ref Pose p) => { p.HandR = V(9, -3, 10); p.HandL = V(-9, -3, 10); p.Yaw = -130; p.Pitch = 34; p.Hop = 0; p.Drop = 3.4f; p.Lean = 4.8f; p.Nod = -0.8f; p.FootR = V(4.2f, -3.6f, 0); p.FootL = V(-4.2f, 3.8f, 0); });
            Pose Shaking(float way) => With(curled, (ref Pose p) => { p.Shift = way * 0.6f; p.Drop = 5.6f; });
            return DruidBuild(rest,
                St(0.07f, curled, Ease.Out, Beat.Strike, least: 4),
                St(0.1f, Shaking(1), least: 2), St(0.1f, Shaking(-1), least: 2), St(0.08f, Shaking(1), least: 2), St(0.08f, Shaking(-1), least: 2),
                St(0.14f, wings, Ease.In, Beat.Swing, least: 6),
                St(0.24f, With(wings, (ref Pose p) => { p.Hop = 4; p.HandR.U = 15.4f; p.HandL.U = 15.4f; }), Ease.Out, least: 4),
                St(0.12f, roar, Ease.In, Beat.Swing, least: 5),
                St(0.14f, With(roar, (ref Pose p) => { p.Head = 8; p.Drop = 3.8f; }), Ease.Both, least: 3),
                St(0.16f, With(roar, (ref Pose p) => { p.Head = -8; p.Drop = 3.8f; }), Ease.Both, least: 3),
                St(0.14f, roar, Ease.Both, least: 2),
                St(0.36f, ease, Ease.Both, Beat.Swing, least: 9));
        }
    }
}
