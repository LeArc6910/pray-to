using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The bard's motions (Docs/PlayerMotion.md 4): a lute always at hand, the body swaying to the beat. At ease the
    // lute is held across the chest and plucked, with whatever weapon they carry slung on the back; while the weapon is
    // in hand the lute hangs there instead. Every song is played another way, so which one it is can be told by the
    // body alone: the foot stamping, the lute hugged, the turn on the heel, the hand held out.
    static partial class HeroArt
    {
        // The lute in both hands (Empty hides the weapon, Arrow says how far round from the back the lute is: 0..1).
        // The neck up to the left in the left hand, the right hand over the strings.
        static Pose BardEase(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.Empty = 1;
            p.Arrow = 1;
            p.HandL = V(-5.5f, 4, 11);
            p.HandR = V(3, 4, 8);
            p.Yaw = 80;
            p.Pitch = 26;
        });

        // A stroke: the hand above the strings, and below them.
        static Pose BardAbove(Pose pose, float more = 0) => With(pose, (ref Pose p) => p.HandR = V(3 + more * 0.5f, 4, 10.5f + more));

        static Pose BardBelow(Pose pose, float more = 0) => With(pose, (ref Pose p) => p.HandR = V(3.5f + more * 0.5f, 4.5f, 6 - more));

        static Stage[] BardThen(params Stage[] stages) => stages;

        static Clip BardBuild(Pose from, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = true;
            return clip;
        }

        static partial void BardClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            var ease = BardEase(rest);
            switch (what)
            {
                case OwnStand: clip = BardStand(ease); break;
                case OwnWalk: clip = BardWalk(ease); break;
                case OwnEase: clip = BardTakeUp(rest, ease); break;
                case OwnHurt: clip = BardHurt(ease); break;
                case OwnRoll: clip = BardRoll(ease); break;
                case "sound_note": clip = BardNote(ease); break;
                case "war_song": clip = BardWarSong(ease); break;
                case "guard_song": clip = BardGuardSong(ease); break;
                case "discord": clip = BardDiscord(ease); break;
                case "lullaby": clip = BardLullaby(ease); break;
                case "gale_song": clip = BardGaleSong(ease); break;
                case "encore": clip = BardEncore(ease); break;
                case "echo": clip = BardEcho(ease); break;
                case "ballad": clip = BardBallad(ease); break;
                case "calm_song": clip = BardCalmSong(ease); break;
                case "grand_chorus": clip = BardChorus(ease); break;
                case "requiem": clip = BardRequiem(ease); break;
            }
        }

        // ---- Habits ----

        // Two bars of nothing in particular: the weight from foot to foot, a stroke on each beat, a toe tapping the
        // time and the head going with it.
        static Clip BardStand(Pose ease)
        {
            const int count = 16;
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < count; i++)
            {
                float bar = i / (float)count * 2 * MathF.PI, sway = MathF.Sin(bar);
                int beat = i % 4;
                float stroke = beat == 0 ? 1.4f : beat == 1 ? -1.6f : beat == 2 ? -0.8f : 0.6f;
                bool tap = beat == 3;
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.Shift = sway * 1.4f;
                    p.Twist = sway * 7;
                    p.Drop = beat == 1 ? 0.8f : 0;
                    p.HandR.U += stroke;
                    p.HandL.U += sway * 0.5f;
                    p.Pitch += sway * 5;
                    p.Nod = beat == 1 ? 0.8f : 0;
                    // The toe of the foot the weight is off.
                    if (tap && sway < 0) p.FootR = V(3.2f, 1, 1.3f);
                    if (tap && sway > 0) p.FootL = V(-3.2f, 1, 1.3f);
                }));
                seconds.Add(0.125f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Playing as they go: a stroke down on each footfall, the lute swinging with the hips.
        static Clip BardWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase), step = MathF.Cos(phase * 2);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(2.5f, 3 * swing, MathF.Max(0, lift) * 1.8f);
                    p.FootL = V(-2.5f, -3 * swing, MathF.Max(0, -lift) * 1.8f);
                    p.HandR.U += step * 1.5f;
                    p.HandL.U += swing * 0.5f;
                    p.Pitch += swing * 6;
                    p.Twist = -7 * swing;
                    p.Shift = swing * 0.7f;
                    p.Lean = 0.8f;
                    p.Hop = MathF.Abs(swing) > 0.8f ? 1 : 0;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // The weapon over the shoulder onto the back, the lute round from there into the hands, one stroke to hear it.
        static Clip BardTakeUp(Pose rest, Pose ease)
        {
            var over = With(rest, (ref Pose p) => { p.HandR = V(5, -1.5f, 12.5f); p.HandL = V(-6, 0, 6); p.Yaw = 100; p.Pitch = 70; p.Twist = -14; p.Head = 6; });
            var slung = With(over, (ref Pose p) => { p.Empty = 1; p.Arrow = 0; });
            var round = With(ease, (ref Pose p) => { p.Arrow = 0.75f; p.HandR = V(4.5f, 2, 8.5f); p.HandL = V(-6.5f, 2, 7.5f); p.Twist = 12; });
            return BardBuild(rest, BardThen(
                St(0.13f, over, Ease.Both, Beat.Swing, least: 3),
                St(0.02f, slung, Ease.Even, least: 1),
                St(0.14f, round, Ease.In, Beat.Swing, least: 4),
                St(0.08f, BardAbove(ease, 1), Ease.Out, Beat.Swing, least: 3),
                St(0.06f, BardBelow(ease, 0.5f), Ease.In, Beat.Swing, least: 2),
                St(0.14f, ease, Ease.Both, least: 4)));
        }

        // Struck: the lute is what they look after, turned away from the blow and hugged.
        static Clip BardHurt(Pose ease)
        {
            var hit = With(ease, (ref Pose p) =>
            {
                p.Lean = -3; p.Drop = 1.5f; p.Nod = 1; p.Shut = 1; p.Twist = -24;
                p.HandL = V(-4, 3, 10); p.HandR = V(1.5f, 4, 5.5f); p.Pitch = 45;
                p.FootR = V(3, 1, 0); p.FootL = V(-3, -2.5f, 0);
            });
            return BardBuild(ease, BardThen(
                St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                St(0.09f, With(hit, (ref Pose p) => { p.Lean = -2.5f; p.Drop = 1; }), least: 2),
                St(0.12f, ease, Ease.Both, least: 5)));
        }

        // Over the shoulder with the lute held in to the belly.
        static Clip BardRoll(Pose ease)
        {
            var dive = With(ease, (ref Pose p) =>
            {
                p.Roll = 50; p.Lean = 2.5f; p.Drop = 5.5f; p.Nod = 2.5f;
                p.HandR = V(2, 3.5f, 5); p.HandL = V(-3, 3.5f, 6.5f); p.Pitch = 40;
                p.FootR = V(2.5f, -1.5f, 0.5f); p.FootL = V(-2.5f, 0.5f, 0);
            });
            var tuck = With(dive, (ref Pose p) => { p.Roll = 180; p.Drop = 9; p.Lean = 1; p.FootR = V(2, 0.5f, 1); p.FootL = V(-2, 0.5f, 1); });
            var over = With(tuck, (ref Pose p) => { p.Roll = 300; p.Drop = 8; });
            var up = With(ease, (ref Pose p) => { p.Roll = 360; p.Drop = 2.5f; p.Lean = 1.5f; p.FootR = V(3, 2, 0); p.FootL = V(-3, -1.5f, 0); });
            var clip = BardBuild(ease, BardThen(
                St(0.05f, dive, Ease.Out, Beat.Swing, least: 2),
                St(0.09f, tuck, Ease.Even, Beat.Swing, least: 3),
                St(0.09f, over, Ease.Even, Beat.Swing, least: 3),
                St(0.07f, up, Ease.Out, Beat.Swing, least: 2)));
            return clip;
        }

        // ---- Skills ----

        // Sound note (1): the lute's neck brought round to point at them and the note flicked off the strings.
        static Clip BardNote(Pose ease)
        {
            var draw = With(ease, (ref Pose p) =>
            {
                p.Twist = 24; p.Head = -4; p.Lean = -1; p.Yaw = 62; p.Pitch = 34;
                p.HandR = V(3.5f, 2, 10); p.HandL = V(-5, 4, 10);
                p.FootR = V(3, -1.5f, 0); p.FootL = V(-3, 2, 0);
            });
            var let = With(ease, (ref Pose p) =>
            {
                p.Twist = -24; p.Lean = 3; p.Drop = 1.5f; p.Yaw = 34; p.Pitch = 14;
                p.HandR = V(6.5f, 5.5f, 5.5f); p.HandL = V(-3, 7, 9.5f); p.Glow = 1;
                p.FootR = V(3, 4.5f, 0); p.FootL = V(-3, -3, 0);
            });
            return BardBuild(ease, BardThen(
                St(0.05f, draw, Ease.Out, Beat.Swing, least: 3),
                St(0.04f, let, Ease.In, Beat.Strike, true, 3),
                St(0.12f, With(let, (ref Pose p) => { p.HandR = V(7.5f, 4.5f, 7); p.Lean = 3.4f; p.Glow = 0.6f; }), Ease.Out, least: 3),
                St(0.2f, ease, Ease.Both, least: 6)));
        }

        // Song of war (3): a march. The knee up and the foot stamped down with a full stroke, then the other foot, the
        // head thrown with both, and the fist up at the end.
        static Clip BardWarSong(Pose ease)
        {
            var knee = With(ease, (ref Pose p) =>
            {
                p.FootR = V(3.5f, 3.5f, 4.5f); p.Lean = -2; p.Twist = 14; p.HandR = V(5, 2, 13.5f); p.HandL = V(-6, 3.5f, 11); p.Pitch = 38; p.Hop = 1;
            });
            var stamp = With(ease, (ref Pose p) =>
            {
                p.FootR = V(4, 4.5f, 0); p.FootL = V(-3.5f, -3, 0); p.Lean = 4; p.Drop = 3.5f; p.Twist = -16; p.Nod = 1.5f;
                p.HandR = V(5, 4.5f, 2.5f); p.HandL = V(-5.5f, 4, 8); p.Pitch = 16; p.Glow = 1;
            });
            var other = With(knee, (ref Pose p) => { p.FootR = V(3.5f, 1, 0); p.FootL = V(-3.5f, 3, 4.5f); p.Twist = -10; p.Lean = -1; });
            var again = With(stamp, (ref Pose p) => { p.FootR = V(4, -3, 0); p.FootL = V(-4, 4, 0); p.Twist = 12; });
            var fist = With(ease, (ref Pose p) =>
            {
                p.HandR = V(5.5f, 2.5f, 15); p.HandL = V(-5.5f, 3.5f, 8.5f); p.Lean = -1; p.Twist = -10; p.Glow = 1;
                p.FootR = V(4, 0, 0); p.FootL = V(-4, 2.5f, 0); p.Nod = -0.8f;
            });
            return BardBuild(ease, BardThen(
                St(0.06f, knee, Ease.Out, Beat.Swing, least: 3),
                St(0.04f, stamp, Ease.In, Beat.Strike, true, 3),
                St(0.1f, With(stamp, (ref Pose p) => p.Drop = 2.8f), least: 2),
                St(0.1f, other, Ease.Out, Beat.Swing, least: 4),
                St(0.05f, again, Ease.In, Beat.Swing, least: 3),
                St(0.09f, With(again, (ref Pose p) => p.Drop = 2.6f), least: 2),
                St(0.1f, fist, Ease.Out, Beat.Swing, least: 4),
                St(0.14f, With(fist, (ref Pose p) => p.HandR.U = 14.4f), least: 2),
                St(0.2f, ease, Ease.Both, least: 6)));
        }

        // Song of guarding (5): the lute stood upright before the chest and hugged, feet set wide; the arm then opens
        // outwards as if to put everyone behind it.
        static Clip BardGuardSong(Pose ease)
        {
            var gather = With(ease, (ref Pose p) => { p.HandR = V(6, 3, 9.5f); p.HandL = V(-5.5f, 4, 10.5f); p.Pitch = 45; p.Lean = -1; });
            var hug = With(ease, (ref Pose p) =>
            {
                p.Yaw = 60; p.Pitch = 74; p.HandL = V(-1.8f, 4.5f, 11.5f); p.HandR = V(2, 5, 4.5f); p.Drop = 4; p.Lean = 1; p.Nod = 1.2f; p.Shut = 1; p.Glow = 1;
                p.FootR = V(5, 1, 0); p.FootL = V(-5, 1, 0);
            });
            var open = With(hug, (ref Pose p) => { p.HandR = V(8.5f, 3, 8.5f); p.Drop = 2.5f; p.Nod = 0; p.Shut = 0; p.Twist = -14; });
            return BardBuild(ease, BardThen(
                St(0.05f, gather, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, hug, Ease.In, Beat.Strike, true, 3),
                St(0.18f, With(hug, (ref Pose p) => p.Drop = 3.4f), least: 3),
                St(0.16f, open, Ease.Both, Beat.Swing, least: 5),
                St(0.16f, With(open, (ref Pose p) => p.HandR.U = 8), least: 3),
                St(0.22f, ease, Ease.Both, least: 6)));
        }

        // Discord (8): the lute swung up over the shoulder and wrenched down, the hand clawed over the strings; a
        // shudder runs through the body with it.
        static Clip BardDiscord(Pose ease)
        {
            var up = With(ease, (ref Pose p) =>
            {
                p.HandL = V(-4, 1.5f, 14.5f); p.HandR = V(4.5f, 1, 14); p.Pitch = 58; p.Yaw = 95; p.Lean = -2.5f; p.Twist = 22; p.Hop = 2.5f; p.Shut = 1;
                p.FootR = V(3, -1, 0); p.FootL = V(-3, 2, 0.8f);
            });
            var claw = With(ease, (ref Pose p) =>
            {
                p.HandL = V(-5, 5.5f, 7); p.HandR = V(7, 1, 3); p.Pitch = -8; p.Yaw = 62; p.Lean = 5; p.Drop = 4.5f; p.Twist = -34; p.Nod = 1.2f; p.Shut = 1; p.Glow = 1;
                p.FootR = V(4, 5.5f, 0); p.FootL = V(-4, -4, 0);
            });
            return BardBuild(ease, BardThen(
                St(0.07f, up, Ease.Out, Beat.Swing, least: 3),
                St(0.04f, claw, Ease.In, Beat.Strike, true, 3),
                St(0.05f, With(claw, (ref Pose p) => { p.Twist = -22; p.Head = 10; p.Shift = 0.9f; p.Drop = 4; }), least: 1),
                St(0.05f, With(claw, (ref Pose p) => { p.Twist = -38; p.Head = -8; p.Shift = -0.9f; }), least: 1),
                St(0.05f, With(claw, (ref Pose p) => { p.Twist = -26; p.Head = 6; p.Shift = 0.6f; p.Drop = 4; }), least: 1),
                St(0.09f, With(claw, (ref Pose p) => { p.Shut = 0; p.HandR = V(7.5f, 1.5f, 4.5f); }), least: 2),
                St(0.24f, ease, Ease.Both, least: 7)));
        }

        // Lullaby (11): the lute laid level like a child in the arms and rocked, eyes shut, the head going over with it.
        static Clip BardLullaby(Pose ease)
        {
            var cradle = With(ease, (ref Pose p) =>
            {
                p.HandL = V(-5.5f, 4.5f, 7.5f); p.HandR = V(3.5f, 4.5f, 6); p.Pitch = 6; p.Yaw = 84; p.Shut = 1; p.Drop = 1.5f; p.Nod = 1; p.Glow = 1;
                p.FootR = V(3.5f, 1, 0); p.FootL = V(-3.5f, 0, 0);
            });
            Pose Rock(float side) => With(cradle, (ref Pose p) =>
            {
                p.Shift = side * 2.2f; p.Twist = side * 13; p.Head = side * 7; p.HandL.U -= side * 1.4f; p.HandR.U += side * 1.4f; p.Pitch = 6 - side * 13;
                if (side > 0) p.FootL = V(-3.5f, 0, 0.8f);
                else p.FootR = V(3.5f, 1, 0.8f);
            });
            return BardBuild(ease, BardThen(
                St(0.1f, Rock(-0.8f), Ease.Both, Beat.Strike, true, 4),
                St(0.3f, Rock(1), Ease.Both, least: 7),
                St(0.06f, Rock(1), least: 1),
                St(0.32f, Rock(-1), Ease.Both, least: 7),
                St(0.05f, Rock(-1), least: 1),
                St(0.28f, ease, Ease.Both, least: 7)));
        }

        // Song of the gale (15): once round on the heel with the lute flying out, and off on the front foot.
        static Clip BardGaleSong(Pose ease)
        {
            var wound = With(ease, (ref Pose p) => { p.Pivot = 0; p.Twist = 30; p.Drop = 2.5f; p.HandR = V(4, 3, 9); p.FootL = V(-3, 2, 0); });
            var off = With(ease, (ref Pose p) =>
            {
                p.Pivot = -70; p.Twist = -10; p.Hop = 1; p.HandR = V(6.5f, 3.5f, 5.5f); p.HandL = V(-6.5f, 4, 9.5f); p.Pitch = 16; p.Glow = 1;
                p.FootR = V(2.5f, 1, 0); p.FootL = V(-2.5f, 0, 1.5f);
            });
            var half = With(ease, (ref Pose p) =>
            {
                p.Pivot = -180; p.Twist = -20; p.Hop = 2.5f; p.HandR = V(8, 2, 10); p.HandL = V(-7, 3, 9); p.Pitch = 10; p.Glow = 1;
                p.FootR = V(1.5f, 0, 0); p.FootL = V(-2, -3, 2.5f);
            });
            var landed = With(ease, (ref Pose p) =>
            {
                p.Pivot = -360; p.Twist = -14; p.Lean = 4; p.Drop = 2; p.HandR = V(8, -2, 9.5f); p.HandL = V(-5.5f, 5, 9.5f); p.Pitch = 20; p.Glow = 1;
                p.FootR = V(2.5f, 6, 0); p.FootL = V(-2.5f, -5, 0);
            });
            return BardBuild(ease, BardThen(
                St(0.04f, wound, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, off, Ease.In, Beat.Strike, true, 2),
                St(0.08f, half, Ease.Even, Beat.Swing, least: 3),
                St(0.14f, landed, Ease.Out, Beat.Swing, least: 5),
                St(0.2f, With(landed, (ref Pose p) => { p.Lean = 4.5f; p.HandR.U = 10.5f; }), least: 4),
                St(0.22f, With(ease, (ref Pose p) => p.Pivot = -360), Ease.Both, least: 6)));
        }

        // Encore (19): up on the toes with the hand thrown high for the applause, then a deep bow, the arm swept in.
        static Clip BardEncore(Pose ease)
        {
            var dip = With(ease, (ref Pose p) => { p.Drop = 3; p.HandR = V(4.5f, 4, 4.5f); p.Nod = 0.5f; });
            var call = With(ease, (ref Pose p) =>
            {
                p.Hop = 3.5f; p.Lean = -1.5f; p.HandR = V(6.5f, 0.5f, 15); p.HandL = V(-6.5f, 2.5f, 9.5f); p.Pitch = 52; p.Twist = -16; p.Nod = -1; p.Glow = 1;
                p.FootL = V(-3.5f, -3, 2.5f);
            });
            var stood = With(call, (ref Pose p) => { p.Hop = 0; p.HandR = V(7.5f, 0.5f, 14); p.FootL = V(-3.5f, -1.5f, 0); });
            var bow = With(ease, (ref Pose p) =>
            {
                p.Lean = 5.5f; p.Drop = 3; p.Nod = 2.5f; p.Shut = 1; p.HandR = V(-1, 5, 5.5f); p.HandL = V(-7.5f, -1, 8); p.Pitch = 48; p.Twist = 14;
                p.FootR = V(2.5f, 4, 0); p.FootL = V(-3, -3.5f, 0);
            });
            return BardBuild(ease, BardThen(
                St(0.05f, dip, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, call, Ease.In, Beat.Strike, true, 4),
                St(0.09f, With(call, (ref Pose p) => p.Hop = 3), least: 2),
                St(0.07f, stood, Ease.In, least: 2),
                St(0.16f, With(stood, (ref Pose p) => p.HandR = V(8, 0.5f, 13.4f)), least: 3),
                St(0.2f, bow, Ease.Both, Beat.Swing, least: 6),
                St(0.22f, With(bow, (ref Pose p) => p.Lean = 5), least: 3),
                St(0.24f, ease, Ease.Both, least: 7)));
        }

        // Echo (23): one hard pluck, then quite still with a hand behind the ear, nodding as each answer comes back.
        static Clip BardEcho(Pose ease)
        {
            var pinch = With(ease, (ref Pose p) => { p.HandR = V(1.5f, 4.5f, 7.5f); p.Lean = -1; p.Twist = 16; p.Drop = 1; });
            var pluck = With(ease, (ref Pose p) =>
            {
                p.HandR = V(8, 3, 11); p.HandL = V(-5.5f, 4.5f, 8.5f); p.Twist = -26; p.Lean = 2; p.Drop = 1.5f; p.Glow = 1; p.Pitch = 18;
                p.FootR = V(4, 2.5f, 0); p.FootL = V(-3.5f, -2.5f, 0);
            });
            var listen = With(ease, (ref Pose p) =>
            {
                p.HandR = V(5.8f, 1, 13); p.HandL = V(-5.5f, 3.5f, 7.5f); p.Pitch = 34; p.Lean = 2.5f; p.Shift = 2; p.Twist = 10; p.Head = -12; p.Shut = 1; p.Drop = 1;
                p.FootR = V(4.5f, 2, 0); p.FootL = V(-3.5f, -2, 0.8f);
            });
            var nod = With(listen, (ref Pose p) => { p.Nod = 1.2f; p.Drop = 1.8f; });
            return BardBuild(ease, BardThen(
                St(0.06f, pinch, Ease.Out, Beat.Swing, least: 2),
                St(0.04f, pluck, Ease.In, Beat.Strike, true, 3),
                St(0.12f, With(pluck, (ref Pose p) => p.HandR = V(8.5f, 3, 11.8f)), Ease.Out, least: 2),
                St(0.14f, listen, Ease.Both, least: 5),
                St(0.08f, nod, Ease.Both, least: 2), St(0.12f, listen, Ease.Both, least: 2),
                St(0.08f, nod, Ease.Both, least: 2), St(0.12f, listen, Ease.Both, least: 2),
                St(0.24f, ease, Ease.Both, least: 7)));
        }

        // Ballad (28): a chord, the hand held out to them with a step after it, and brought back to the heart.
        static Clip BardBallad(Pose ease)
        {
            var chord = With(ease, (ref Pose p) => { p.HandR = V(4.5f, 4, 4); p.Twist = -12; p.Lean = 1; p.Drop = 2; p.Glow = 1; });
            var give = With(ease, (ref Pose p) =>
            {
                p.HandR = V(5, 9, 10.5f); p.HandL = V(-6, 2.5f, 8); p.Pitch = 42; p.Lean = 3; p.Twist = 22; p.Drop = 2; p.Nod = -0.6f; p.Glow = 1;
                p.FootR = V(3, 6, 0); p.FootL = V(-3, -4.5f, 0);
            });
            var heart = With(ease, (ref Pose p) =>
            {
                p.HandR = V(-0.5f, 4, 9); p.HandL = V(-6.5f, 2, 7.5f); p.Pitch = 44; p.Shut = 1; p.Nod = 1.2f; p.Drop = 1; p.Lean = -0.5f; p.Twist = 8; p.Glow = 0.8f;
                p.FootR = V(2.5f, 2, 0); p.FootL = V(-2.5f, -1.5f, 0);
            });
            return BardBuild(ease, BardThen(
                St(0.04f, BardAbove(ease, 2), Ease.Out, Beat.Swing, least: 2),
                St(0.05f, chord, Ease.In, Beat.Strike, true, 3),
                St(0.2f, give, Ease.Both, Beat.Swing, least: 6),
                St(0.34f, With(give, (ref Pose p) => { p.HandR = V(6.2f, 8.5f, 11.3f); p.Lean = 3.5f; }), Ease.Both, least: 5),
                St(0.22f, heart, Ease.Both, least: 6),
                St(0.24f, With(heart, (ref Pose p) => p.Drop = 1.6f), least: 3),
                St(0.26f, ease, Ease.Both, least: 7)));
        }

        // Song of stillness (37): the lute stood up along the shoulder, the hand raised open and let down like a leaf
        // until it lies on the strings and nothing sounds.
        static Clip BardCalmSong(Pose ease)
        {
            var upright = With(ease, (ref Pose p) =>
            {
                p.Yaw = 88; p.Pitch = 80; p.HandL = V(-4, 3.5f, 11.5f); p.FootR = V(1.8f, 0, 0); p.FootL = V(-1.8f, 0, 0); p.Shut = 1; p.Glow = 1;
            });
            var raised = With(upright, (ref Pose p) => { p.HandR = V(5.5f, 3.5f, 14); p.Drop = -0.5f; });
            var half = With(upright, (ref Pose p) => { p.HandR = V(7, 5, 9.5f); p.Drop = 1.5f; p.Nod = 0.8f; });
            var hushed = With(upright, (ref Pose p) => { p.HandR = V(0.5f, 5, 5.5f); p.Drop = 3; p.Nod = 2.2f; p.Lean = 1.5f; });
            return BardBuild(ease, BardThen(
                St(0.1f, raised, Ease.Out, Beat.Strike, true, 4),
                St(0.14f, With(raised, (ref Pose p) => p.HandR.U = 14.6f), least: 2),
                St(0.3f, half, Ease.In, least: 6),
                St(0.24f, hushed, Ease.Out, least: 6),
                St(0.4f, With(hushed, (ref Pose p) => p.Drop = 3.4f), Ease.Both, least: 4),
                St(0.32f, ease, Ease.Both, least: 8)));
        }

        // Grand chorus: a chord off the ground, three great turns of the arm over the strings with a stride to each,
        // the lute lifted to the sky while everything holds its breath, and down on both feet with the last of it.
        static Clip BardChorus(Pose ease)
        {
            var crouch = With(ease, (ref Pose p) => { p.Drop = 4; p.HandR = V(5.5f, 1, 12); p.Lean = 1.5f; p.Twist = 18; });
            var leap = With(ease, (ref Pose p) =>
            {
                p.Hop = 4; p.HandL = V(-5.5f, 3, 12.5f); p.HandR = V(6, 3.5f, 4); p.Pitch = 44; p.Lean = -2; p.Twist = -18; p.Glow = 1;
                p.FootR = V(4, 2, 1.5f); p.FootL = V(-4, -3, 2.5f);
            });
            var land = With(leap, (ref Pose p) => { p.Hop = 0; p.Drop = 3.5f; p.Lean = 3; p.Pitch = 26; p.HandL = V(-5.5f, 4, 9.5f); p.FootR = V(4.5f, 3, 0); p.FootL = V(-4.5f, -2, 0); p.Nod = 1; });
            Pose Wheel(float side) => With(ease, (ref Pose p) =>
            {
                p.HandR = V(7, 0, 14.5f); p.HandL = V(-5.5f, 4, 10.5f); p.Pitch = 34; p.Lean = -1.5f; p.Twist = side * 14; p.Shift = side * 1.6f; p.Glow = 1; p.Nod = -0.6f;
                p.FootR = side > 0 ? V(4, 2, 0) : V(4, 3, 3); p.FootL = side > 0 ? V(-4, 3, 3) : V(-4, 2, 0);
            });
            Pose Chord(float side) => With(ease, (ref Pose p) =>
            {
                p.HandR = V(6, 4.5f, 3); p.HandL = V(-5.5f, 4.5f, 8.5f); p.Pitch = 16; p.Lean = 3; p.Drop = 3; p.Twist = side * -16; p.Shift = -side * 1.4f; p.Glow = 1; p.Nod = 1.2f;
                p.FootR = V(4.5f, side > 0 ? -1 : 3.5f, 0); p.FootL = V(-4.5f, side > 0 ? 3.5f : -1, 0);
            });
            var sky = With(ease, (ref Pose p) =>
            {
                p.HandL = V(-3.5f, 2.5f, 15); p.HandR = V(4.5f, 2, 14); p.Pitch = 72; p.Lean = -3; p.Hop = 1; p.Nod = -1.2f; p.Glow = 1; p.Shut = 1;
                p.FootR = V(3, 1, 0); p.FootL = V(-3, -1.5f, 0);
            });
            var last = With(ease, (ref Pose p) =>
            {
                p.HandL = V(-6, 4, 8.5f); p.HandR = V(8.5f, 1, 6); p.Pitch = 10; p.Lean = 4.5f; p.Drop = 5; p.Twist = -24; p.Glow = 1;
                p.FootR = V(5.5f, 4.5f, 0); p.FootL = V(-5.5f, -3, 0);
            });
            Stage[] Turn(float side) => BardThen(
                St(0.15f, Wheel(side), Ease.Out, Beat.Swing, least: 5),
                St(0.08f, Chord(side), Ease.In, Beat.Swing, least: 4),
                St(0.17f, With(Chord(side), (ref Pose p) => p.Drop = 2.2f), Ease.Out, least: 2));
            return BardBuild(ease,
                BardThen(
                    St(0.06f, crouch, Ease.Out, Beat.Swing, least: 2),
                    St(0.05f, leap, Ease.In, Beat.Strike, true, 3),
                    St(0.1f, With(leap, (ref Pose p) => p.Hop = 4.6f), Ease.Out, least: 2),
                    St(0.07f, land, Ease.In, Beat.Swing, least: 3),
                    St(0.12f, With(land, (ref Pose p) => p.Drop = 2.8f), least: 2)),
                Turn(1), Turn(-1), Turn(1),
                BardThen(
                    St(0.26f, sky, Ease.Both, least: 7),
                    St(0.3f, With(sky, (ref Pose p) => { p.HandR.U = 15; p.HandL.U = 15.6f; p.Hop = 1.6f; }), least: 4),
                    St(0.06f, last, Ease.In, Beat.Swing, least: 4),
                    St(0.34f, With(last, (ref Pose p) => { p.Drop = 4; p.HandR = V(8.5f, 1.5f, 7.5f); }), Ease.Out, least: 4),
                    St(0.34f, ease, Ease.Both, least: 8)));
        }

        // Requiem: down on one knee, the hand lifted as if by a rope and let fall on the strings, once for each of the
        // first three tolls (a second apart), then up slowly with the head still bowed.
        static Clip BardRequiem(Pose ease)
        {
            var kneel = With(ease, (ref Pose p) =>
            {
                p.Drop = 6; p.FootR = V(3.5f, 4.5f, 0); p.FootL = V(-3, -4.5f, 0); p.Lean = 2; p.Shut = 1; p.HandL = V(-5, 4, 9); p.Pitch = 34; p.Glow = 1;
            });
            var pull = With(kneel, (ref Pose p) => { p.HandR = V(5, 2, 14.5f); p.Lean = -0.5f; p.Drop = 4.8f; p.Twist = 12; p.Nod = -0.6f; });
            var toll = With(kneel, (ref Pose p) => { p.HandR = V(5, 4.5f, 2.5f); p.Lean = 3.5f; p.Drop = 6.5f; p.Twist = -12; p.Nod = 2; p.Pitch = 20; });
            var hang = With(toll, (ref Pose p) => { p.HandR = V(5.5f, 4, 4); p.Lean = 3; p.Drop = 6; p.Nod = 1.6f; });
            var bowed = With(ease, (ref Pose p) => { p.Nod = 1.6f; p.Shut = 1; p.Drop = 1; p.FootR = V(3, 2, 0); p.FootL = V(-3, -1.5f, 0); });
            Stage[] Toll(float hold) => BardThen(
                St(0.42f, pull, Ease.Both, least: 8),
                St(0.08f, toll, Ease.In, Beat.Swing, least: 4),
                St(hold, hang, Ease.Out, least: 3));
            return BardBuild(ease,
                BardThen(
                    St(0.06f, With(ease, (ref Pose p) => { p.HandR = V(5, 2, 13); p.Lean = -1; p.Drop = 1.5f; }), Ease.Out, Beat.Swing, least: 3),
                    St(0.06f, toll, Ease.In, Beat.Strike, true, 4),
                    St(0.4f, hang, Ease.Out, least: 4)),
                Toll(0.5f), Toll(0.44f),
                BardThen(
                    St(0.4f, bowed, Ease.Both, least: 8),
                    St(0.24f, ease, Ease.Both, least: 5)));
        }

        // ---- What they carry ----

        // (Made when first asked for: what it is made of is in another file of this class, and which file's fields are set
        // first is not the same on every platform. DevTools/InitOrder looks for these.)
        static HeroGear? _bardLute;
        static HeroGear BardLute => _bardLute ??= new HeroGear(HeroWeapon.Staff, "bard_lute", String, Gold, GoldDark, Gold, GoldDark, "lute");

        // The lute, in the hands or on the back or on its way between them, and the weapon on the back while they play.
        static partial void BardWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            bool playing = pose.Empty >= 0.99f, own = gear.Shape == "lute";
            // The trunk's right and ahead on the ground, from its shoulders.
            float rx = (rig.ShoulderR.X - rig.ShoulderL.X) / (2 * ShoulderWide), ry = (rig.ShoulderR.Depth - rig.ShoulderL.Depth) / (2 * ShoulderWide);
            float fx = -ry, fy = rx;
            float midX = (rig.ShoulderR.X + rig.ShoulderL.X) / 2, midY = (rig.ShoulderR.Y + rig.ShoulderL.Y) / 2;
            // Facing the viewer or across, what is on the back is behind the body and the lute before it; facing away,
            // the other way about. By where the hips face, so a turn of the shoulders does not swap them.
            float turn = -pose.Twist * Deg, cos = MathF.Cos(turn), sin = MathF.Sin(turn);
            float hipX = fx * cos - fy * sin, hipY = fx * sin + fy * cos, hipLength = MathF.Max(0.01f, MathF.Sqrt(hipX * hipX + hipY * hipY));
            hipX /= hipLength;
            hipY /= hipLength;
            bool away = hipY > 0.5f;
            float backDepth = away ? -4 : 4, frontDepth = away ? 4 : -4;
            // The lute's way on the screen. Less of what points away from the viewer is shown as height than for a
            // weapon: seen from the side it would stand on end.
            float yaw = pose.Yaw * Deg, pitch = pose.Pitch * Deg;
            float ahead = MathF.Cos(pitch) * MathF.Cos(yaw), aside = -MathF.Cos(pitch) * MathF.Sin(yaw);
            float lx = hipY * aside + hipX * ahead, ly = -(-hipX * aside + hipY * ahead) * 0.4f - MathF.Sin(pitch), long_ = MathF.Sqrt(lx * lx + ly * ly);
            if (long_ < 0.05f) (lx, ly, long_) = (0, -1, 1);
            else (lx, ly) = (lx / long_, ly / long_);
            float reach = MathF.Max(0.7f, MathF.Min(1, long_));

            // Where something slung over the back goes: a point on it, and its way up toward one shoulder.
            (float X, float Y, float WX, float WY) Slung(float side, float down, float toward)
            {
                float wx = rx * toward, wy = -1, shown = MathF.Sqrt(wx * wx + wy * wy);
                return (midX - fx * 3.2f + rx * side, midY + down, wx / shown, wy / shown);
            }

            if (!own || playing)
            {
                var back = own ? (rig.Grip.X, rig.Grip.Y, rig.WayX, rig.WayY) : Slung(1.4f, 4, -0.75f);
                float round = playing ? Math.Max(0, Math.Min(1, pose.Arrow)) : 0;
                // By the neck in the left hand.
                const float neck = 4.6f * GearScale;
                float hx = rig.HandL.X - lx * neck * reach, hy = rig.HandL.Y - ly * neck * reach;
                // Held on the far side it is mostly hidden: kept in against the chest, or the bowl would hang in the air.
                if (away) (hx, hy) = (hx + (midX + fx * 3 - hx) * 0.45f, hy + (midY + 3 - hy) * 0.3f);
                float x = back.Item1 + (hx - back.Item1) * round, y = back.Item2 + (hy - back.Item2) * round;
                float wx = back.Item3 + (lx - back.Item3) * round, wy = back.Item4 + (ly - back.Item4) * round;
                float shown = MathF.Sqrt(wx * wx + wy * wy);
                if (shown < 0.01f) (wx, wy, shown) = (0, -1, 1);
                var lute = new PixelImage(Size, Size);
                Weapon(lute, own ? gear : BardLute, x, y, wx / shown, wy / shown, round > 0.5f ? reach : 0.9f, pose, 0, 0);
                layers.Add((round > 0.5f ? frontDepth : backDepth, 0, lute));
            }
            if (playing && !own && gear.Kind != HeroWeapon.None && gear.Shape != "gauntlet")
            {
                var at = Slung(-0.6f, 4.5f, 0.6f);
                var plain = pose;
                plain.Glow = 0;
                plain.Draw = 0;
                plain.Arrow = 0;
                var weapon = new PixelImage(Size, Size);
                Weapon(weapon, gear, at.X, at.Y, at.WX, at.WY, 0.95f, plain, at.X, at.Y);
                layers.Add((backDepth + 0.02f, 0, weapon));
            }
        }
    }
}
