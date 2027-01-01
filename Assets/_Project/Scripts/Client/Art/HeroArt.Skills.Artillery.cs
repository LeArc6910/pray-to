using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The artillerist's motions (Docs/PlayerMotion.md 4): one who works for the guns and is seldom the one that shoots. The
    // weapon lies back over the left shoulder out of the way, and the right hand does the work: a wrench as long as the
    // forearm, or a flare pistol. Everything has weight in it, set down from the knees, leaned on, hammered home, and then
    // the hand goes up and the guns do the rest. Where the gunner is planted behind a barrel, this one is bent over an
    // engine or stood upright giving orders.
    static partial class HeroArt
    {
        // What the right hand holds, in Pose.Loose (it means nothing else for what shoots): over a half the wrench, over one
        // and a half a shell; under minus a half the flare pistol, under minus one and a half the bar of a plunger. What is
        // let go of is let go in a single frame, or the numbers between would show the other thing.
        const float ArtWrench = 1, ArtFlare = -1, ArtRound = 2, ArtPlunger = -2;

        // What hangs on it, the shell across the back and the head of the wrench, comes down after the body does: how many
        // pixels lower it still is than where it rests, in Pose.VialTip (only a bottle in the hand reads that otherwise).

        // The weapon out of the way: over the left shoulder, or a bow held low behind the hip.
        static void ArtSling(ref Pose p, HeroStyle style)
        {
            (p.HandL, p.Yaw, p.Pitch) = style switch
            {
                HeroStyle.Gun => (V(-4.6f, 2.6f, 8.2f), 166f, 58f),
                HeroStyle.Cannon => (V(-4.8f, 2.4f, 9.4f), 170f, 44f),
                HeroStyle.Crossbow => (V(-4.8f, 2.6f, 8), 164f, 56f),
                _ => (V(-5, -0.6f, 5), 150f, 24f),
            };
            p.Draw = 0;
            p.Arrow = 0;
        }

        // At ease: the weight on the right leg, the wrench carried at the hip, looking over the work.
        static Pose ArtEase(Pose rest, HeroStyle style) => With(rest, (ref Pose p) =>
        {
            ArtSling(ref p, style);
            p.HandR = V(4.8f, 3.2f, 6.4f);
            p.Loose = ArtWrench;
            p.Drop = 0.6f;
            p.Lean = 0.4f;
            p.Shift = 1;
            p.Twist = 12;
            p.FootL = V(-3.6f, 1.6f, 0);
            p.FootR = V(3, -0.8f, 0);
        });

        // Down on the right knee over something set on the ground ahead.
        static Pose ArtKnelt(Pose rest, HeroStyle style, float low = 1) => With(ArtEase(rest, style), (ref Pose p) =>
        {
            p.Drop = 6 * low;
            p.Lean = 2.8f * low;
            p.Nod = 1.6f;
            p.Shift = 0;
            p.Twist = -6;
            p.FootL = V(-3.8f, 4.6f, 0);
            p.FootR = V(3.8f, -5, 0);
            p.HandR = V(2.4f, 6.8f, 4.4f);
            // Down there the weapon is let hang flat behind the hip, off the face.
            (p.HandL, p.Yaw, p.Pitch) = style switch
            {
                HeroStyle.Gun => (V(-6, -2, 5.4f), 172f, 12f),
                HeroStyle.Cannon => (V(-7, -3, 6), 176f, 6f),
                HeroStyle.Crossbow => (V(-6, -2, 5.4f), 170f, 10f),
                _ => (V(-6, -2.4f, 5), 156f, 10f),
            };
        });

        // Stood tall with the right arm up: `up` how high the hand, `ahead` how far before the face.
        static Pose ArtSignal(Pose rest, HeroStyle style, float up, float ahead, float hold) => With(ArtEase(rest, style), (ref Pose p) =>
        {
            p.HandR = V(3.4f, ahead, up);
            p.Loose = hold;
            p.Drop = 0.4f;
            p.Lean = -0.8f;
            p.Nod = -1;
            p.Twist = -10;
            p.FootL = V(-4, 2.4f, 0);
            p.FootR = V(3.8f, -2.2f, 0);
        });

        // One pull on a bolt: the wrench run round from the far side to the near one, the whole back in it.
        static Stage[] ArtCrank(Pose knelt, int turns, float seconds)
        {
            var stages = new List<Stage>();
            for (int i = 0; i < turns; i++)
            {
                stages.Add(St(seconds * 0.45f, With(knelt, (ref Pose p) => { p.HandR = V(-0.6f, 7.4f, 7); p.Twist = 26; p.Lean += 0.8f; p.Drop -= 1; }), Ease.Both, least: 3));
                stages.Add(St(seconds * 0.35f, With(knelt, (ref Pose p) => { p.HandR = V(5.6f, 4.6f, 3.4f); p.Twist = -28; p.Lean -= 0.4f; p.Drop += 0.4f; }), Ease.In, Beat.Swing, least: 3));
                stages.Add(St(seconds * 0.2f, With(knelt, (ref Pose p) => { p.HandR = V(6, 4.2f, 3.2f); p.Twist = -30; }), Ease.Out, least: 1));
            }
            return stages.ToArray();
        }

        // Home: straightened up from the back, the wrench turned over once in the hand and back at the hip.
        static Stage[] ArtHome(Pose rest, HeroStyle style, bool flip = true, float slow = 1)
        {
            var ease = ArtEase(rest, style);
            if (!flip) return new[] { St(0.24f * slow, ease, Ease.Both, least: 5) };
            var up = With(ease, (ref Pose p) => { p.HandR = V(6, 3.6f, 7); p.Twist = -6; p.Drop = 0.2f; p.Lean = -0.8f; p.Nod = -0.4f; });
            var laid = With(ease, (ref Pose p) => { p.Drop = 1.5f; p.Twist = 12; p.HandR.U -= 0.4f; });
            return new[]
            {
                St(0.15f * slow, up, Ease.Both, least: 5),
                St(0.08f, laid, Ease.In, Beat.Step, least: 3),
                St(0.14f * slow, ease, Ease.Both, least: 4),
            };
        }

        static Clip ArtBuild(Pose from, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = true;
            return clip;
        }

        static Stage[] ArtPart(params Stage[] stages) => stages;

        static partial void ArtilleryClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // Something that shoots has to be in hand: with anything else the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Bow) return;
            var ease = ArtEase(rest, style);
            switch (what)
            {
                case OwnStand: clip = ArtStand(ease); break;
                case OwnWalk: clip = ArtWalk(ease); break;
                case OwnEase: clip = ArtBuild(rest, ArtHome(rest, style)); break;
                case OwnHurt:
                {
                    // Taken behind the raised wrench, one heavy step back.
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.HandR = V(1, 5.4f, 11.6f); p.Lean = -2.2f; p.Drop = 2.6f; p.Nod = 1.8f; p.Shut = 1; p.Twist = 24; p.Shift = -0.6f;
                        p.FootL = V(-4.4f, -3.4f, 0); p.FootR = V(3.8f, 1.8f, 0);
                    });
                    clip = ArtBuild(ease, ArtPart(
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.1f, With(hit, (ref Pose p) => { p.Lean = -0.8f; p.Drop = 2.8f; p.Shut = 0; }), least: 2),
                        St(0.14f, ease, Ease.Both, least: 5)));
                    break;
                }
                case OwnRoll: clip = ArtRoll(ease, style); break;
                // (WorldView.Shown.Artillery plays it.)
                case OwnLoose: clip = style == HeroStyle.Gun ? ArtFire(rest, style) : style == HeroStyle.Cannon ? ArtBlast(rest) : null; break;
                case OwnTurnLeft: clip = TurnClip(ease, 1, ArtTurned); break;
                case OwnTurnRight: clip = TurnClip(ease, -1, ArtTurned); break;
                case "gun_turret": clip = ArtGun(rest, style); break;
                case "shell_shot": clip = ArtShell(rest, style); break;
                case "mortar_turret": clip = ArtMortar(rest, style); break;
                case "move_turrets": clip = ArtMove(rest, style); break;
                case "scatter_turret": clip = ArtScatter(rest, style); break;
                case "focus_fire": clip = ArtFocus(rest, style); break;
                case "ammo_crate": clip = ArtCrate(rest, style); break;
                case "bunker_field": clip = ArtBunker(rest, style); break;
                case "detonate": clip = ArtDetonate(rest, style); break;
                case "fire_mission": clip = ArtMission(rest, style); break;
                case "siege_cannon": clip = ArtSiege(rest, style); break;
                case "battery": clip = ArtBattery(rest, style); break;
            }
        }

        // Breathing, leaned away from the nose of the shell on the back; the wrench goes down a breath's step after the chest.
        static Clip ArtStand(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            float[] breath = { 0, 0, 0.5f, 1, 1, 0.5f };
            for (int i = 0; i < breath.Length; i++)
            {
                float b = breath[i], late = breath[(i + breath.Length - 1) % breath.Length];
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.Drop -= b;
                    p.HandR.U += 0.4f * b;
                    p.HandL.U += 0.5f * b;
                    p.VialTip = 1.2f * (0.5f - late);
                }));
                seconds.Add(0.27f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // A carrier's tread: a long step onto the heel and the hips let down as it lands, over to that foot and up again; the
        // shell on the back comes down half a step after them. The wrench hand keeps its place at the hip and only the head
        // of the wrench nods; the arm that has the weapon goes against the legs.
        static Clip ArtWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase), late = MathF.Sin(phase - 0.8f);
                float down = MathF.Abs(swing), after = MathF.Abs(late);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(2.7f, 4.2f * swing, MathF.Max(0, lift) * 2 + MathF.Max(0, -swing) * 0.7f);
                    p.FootL = V(-2.7f, -4.2f * swing, MathF.Max(0, -lift) * 2 + MathF.Max(0, swing) * 0.7f);
                    p.Shift = lift * -1.4f;
                    p.Twist = 6 - 13 * swing;
                    p.Lean = 2.2f;
                    p.Nod = 0.3f;
                    p.Drop = 0.3f + 2 * down * down;
                    p.HandR.U += 0.3f * late;
                    p.HandL.F += 1.3f * swing;
                    p.Pitch += 4 * late;
                    p.VialTip = 2 * (after * after - 0.5f);
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Turning, the shoulders and the shell on them come round after the hips, and the wrench is held in by the hip the
        // whole way: only its head goes round, in a short curve.
        static void ArtTurned(ref Pose p, int way, float left)
        {
            p.Twist += 14 * way * left;
            p.Shift += 1.2f * way * left;
            p.HandR.S += (4 - p.HandR.S) * 0.6f * left;
            p.HandR.F += (3.2f - p.HandR.F) * 0.6f * left;
            p.VialTip += 1.2f * left;
        }

        // Thrown over its own load: chin in and the wrench hugged to the chest, over the shoulder with the shell on the back
        // the highest thing there is, and out of it onto the leading foot with the knees low before anything is picked up.
        static Clip ArtRoll(Pose ease, HeroStyle style)
        {
            var knelt = ArtKnelt(ease, style);
            var dive = With(ease, (ref Pose p) =>
            {
                p.Roll = 42; p.Lean = 3.2f; p.Drop = 6; p.Nod = 4; p.Twist = 0; p.Shift = 0;
                p.HandR = V(1.4f, 3.6f, 6.4f); p.HandL = V(-3.2f, 2.4f, 6); p.Yaw = knelt.Yaw; p.Pitch = knelt.Pitch;
                p.FootR = V(2.6f, -3, 0.6f); p.FootL = V(-2.6f, 0.6f, 0);
            });
            var back = With(dive, (ref Pose p) => { p.Roll = 120; p.Drop = 8.6f; p.Nod = 5; p.Lean = 1; p.FootR = V(1.6f, 0.8f, 2); p.FootL = V(-1.6f, 0.8f, 2); });
            var under = With(back, (ref Pose p) => { p.Roll = 220; p.Drop = 9; });
            var over = With(under, (ref Pose p) => { p.Roll = 312; p.Drop = 8.4f; p.Nod = 3.4f; p.FootL = V(-3, 2.6f, 0.6f); p.FootR = V(2.8f, -1, 0.6f); });
            var planted = With(ease, (ref Pose p) => { p.Roll = 360; p.Drop = 5.4f; p.Lean = 2.8f; p.Nod = 1; p.HandR = V(3.4f, 4, 4.6f); p.VialTip = 1.6f; p.FootL = V(-3.6f, 5, 0); p.FootR = V(3.6f, -3.8f, 0); });
            return ArtBuild(ease, ArtPart(
                St(0.04f, dive, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, back, Ease.Even, Beat.Swing, least: 2),
                St(0.06f, under, Ease.Even, Beat.Swing, least: 2),
                St(0.05f, over, Ease.Even, Beat.Swing, least: 2),
                St(0.04f, planted, Ease.Out, Beat.Swing, least: 1),
                St(0.05f, With(ease, (ref Pose p) => { p.Roll = 360; p.Drop = 2.4f; p.Lean = 1.2f; p.VialTip = 0.6f; }), Ease.Both, Beat.Swing, least: 2)));
        }

        // A round of one's own: the gun pulled up off the hip onto the left palm, the shoulder driven back by it and the
        // knee behind giving, and only then the muzzle let sink. No blow is marked in it, so the legs run on under it as they
        // do under any gun's.
        static Clip ArtFire(Pose rest, HeroStyle style)
        {
            var hip = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.6f, 0.6f, 7.4f); p.HandL = V(-2, 5, 7.6f); p.Yaw = 0; p.Pitch = -14; p.Twist = -18; p.Lean = 1.4f; p.Drop = 2;
                p.FootL = V(-3.4f, 3.6f, 0); p.FootR = V(3.4f, -2.6f, 0);
            });
            var aimed = With(hip, (ref Pose p) => { p.HandL = V(-1, 7, 10.4f); p.HandR = V(1.8f, 2.8f, 9.8f); p.Pitch = 0; p.Twist = -22; p.Drop = 1.4f; });
            var driven = With(aimed, (ref Pose p) => { p.HandL.F -= 2.4f; p.HandR.F -= 2.6f; p.HandL.U += 0.8f; p.Pitch = 18; p.Twist = -36; p.Lean = -2.4f; p.Drop = 1.6f; p.Glow = 1; });
            var taken = With(aimed, (ref Pose p) => { p.HandL.F -= 1.4f; p.HandR.F -= 1.4f; p.Pitch = 6; p.Twist = -30; p.Lean = -1.4f; p.Drop = 3.6f; p.FootR.F -= 1; p.Glow = 0.4f; });
            var sunk = With(aimed, (ref Pose p) => { p.HandL.U -= 1.6f; p.HandR.U -= 1; p.Pitch = -12; p.Lean = 0.6f; p.Drop = 2.2f; });
            return Build(hip,
                St(0.02f, aimed, Ease.Out, Beat.Swing, least: 1),
                St(0.025f, driven, Ease.Even, Beat.Swing, chain: true, least: 1),
                St(0.06f, taken, Ease.Out, Beat.Swing, least: 2),
                St(0.12f, sunk, Ease.Both, least: 3),
                St(0.16f, hip, Ease.Both, least: 3),
                St(0.14f, rest, Ease.Both, least: 4));
        }

        // A cannon let go of (the first two of its three; the third, knelt behind, is the shared one): hauled up off the
        // hip with the left hand under the tube, the kick driven into the shoulder and caught on the back knee, and only
        // then the muzzle sinking. Loaded with the tube stood up against the hip. The feet are never held: it is fired walking.
        static Clip ArtBlast(Pose rest)
        {
            var hip = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-5.6f, 4.2f, 7); p.HandR = V(0.4f, 0.6f, 7); p.Yaw = 0; p.Pitch = -12; p.Twist = -8; p.Lean = 1.8f; p.Drop = 2.6f; p.Arrow = 1;
                p.FootL = V(-3.5f, 3.5f, 0); p.FootR = V(3.5f, -3, 0);
            });
            var aimed = With(hip, (ref Pose p) => { p.HandL = V(-6.5f, 5, 9.5f); p.HandR = V(-1.5f, 2, 9.5f); p.Pitch = 0; p.Twist = -16; p.Drop = 1.4f; p.Glow = 0.4f; });
            var driven = With(aimed, (ref Pose p) => { p.HandL.F -= 3.2f; p.HandR.F -= 3.4f; p.HandL.U += 1.4f; p.HandR.U += 0.6f; p.Pitch = 24; p.Twist = -32; p.Lean = -3.2f; p.Nod = -0.6f; p.Arrow = 0; p.Glow = 1; });
            var taken = With(aimed, (ref Pose p) => { p.HandL.F -= 2.2f; p.HandR.F -= 2.2f; p.Pitch = 12; p.Twist = -26; p.Lean = -2; p.Drop = 4.6f; p.FootR.F -= 1.6f; p.Arrow = 0; p.Glow = 0.4f; });
            var sunk = With(aimed, (ref Pose p) => { p.HandL.U -= 2.6f; p.HandR.U -= 1.6f; p.Pitch = -14; p.Lean = 0.8f; p.Drop = 2.8f; p.Arrow = 0; p.Glow = 0; });
            var stood = With(rest, (ref Pose p) => { p.HandL = V(-1.5f, 4.5f, 5.5f); p.HandR = V(4, 1.5f, 10); p.Yaw = 10; p.Pitch = 74; p.Twist = -8; p.Drop = 1; });
            var dropped = With(stood, (ref Pose p) => { p.HandR = V(1, 5, 14.5f); p.Twist = 6; p.Drop = 0; p.Arrow = 1; });
            var rammed = With(stood, (ref Pose p) => { p.HandR = V(0.5f, 5, 11.5f); p.Drop = 2; p.Lean = 1.2f; p.Arrow = 1; });
            return Build(hip,
                St(0.03f, aimed, Ease.Out, Beat.Swing, least: 2),
                St(0.025f, driven, Ease.Even, Beat.Swing, chain: true, least: 2),
                St(0.09f, taken, Ease.Out, Beat.Swing, least: 3),
                St(0.13f, sunk, Ease.Both, least: 4),
                St(0.14f, stood, Ease.Both, least: 4),
                St(0.12f, dropped, Ease.Both, least: 4),
                St(0.07f, rammed, Ease.In, least: 3),
                St(0.06f, With(rammed, (ref Pose p) => { p.HandR.U += 2; p.Drop = 1; }), Ease.Out, least: 2),
                St(0.06f, rammed, Ease.In, least: 2),
                St(0.17f, With(rest, (ref Pose p) => p.Arrow = 1), Ease.Both, least: 5));
        }

        // 기관 포탑: the folded kit swung off the back and slammed down before the feet, two pulls on its bolt, and a rap on
        // top that sets it going.
        static Clip ArtGun(Pose rest, HeroStyle style)
        {
            var knelt = ArtKnelt(rest, style);
            var high = With(knelt, (ref Pose p) => { p.HandR = V(3, 4, 15); p.Drop = 2; p.Lean = 0; p.Nod = 0; p.Twist = 14; });
            var down = With(knelt, (ref Pose p) => { p.HandR = V(1.4f, 7.6f, 3); p.Lean = 4.2f; p.Drop = 6.8f; p.Nod = 2.4f; });
            var rap = With(knelt, (ref Pose p) => { p.HandR = V(1.6f, 7, 8.4f); p.Lean = 2.4f; p.Drop = 3.4f; p.Twist = 14; });
            return ArtBuild(high, ArtPart(
                St(0.05f, down, Ease.In, Beat.Strike, least: 2),
                St(0.07f, With(down, (ref Pose p) => { p.Drop = 6; p.HandR.U += 1; }), Ease.Out, least: 2)),
                ArtCrank(knelt, 2, 0.24f),
                ArtPart(
                    St(0.07f, With(rap, (ref Pose p) => { p.HandR.U = 13; p.HandR.F = 4; p.Twist = -8; }), Ease.Both, least: 3),
                    St(0.04f, rap, Ease.In, Beat.Swing, least: 2),
                    St(0.07f, With(rap, (ref Pose p) => p.HandR.U = 10), Ease.Out, least: 2)),
                ArtHome(rest, style, false));
        }

        // 고폭탄: the one time the shoulder gives up its weapon, and even then it is worked as a gun is: the muzzle propped up
        // over the left arm, a cord pulled back hard with the right hand, and the head already turned to watch it fall.
        static Clip ArtShell(Pose rest, HeroStyle style)
        {
            var laid = With(rest, (ref Pose p) =>
            {
                (p.HandL, p.HandR) = style switch
                {
                    HeroStyle.Gun => (V(-2.4f, 6.2f, 7.6f), V(2.4f, 2.6f, 7)),
                    HeroStyle.Cannon => (V(-6.2f, 5, 8.6f), V(0, 2.4f, 7.4f)),
                    HeroStyle.Crossbow => (V(-2.4f, 6.2f, 7.6f), V(2.4f, 2.4f, 7)),
                    _ => (V(-3, 7, 9), V(3, -1.6f, 7.4f)),
                };
                p.Pitch = 34; p.Yaw = 0; p.Twist = style == HeroStyle.Bow ? -40 : -12; p.Draw = 1; p.Arrow = 1; p.Loose = 0;
                p.Drop = 4.4f; p.Lean = -0.6f; p.Nod = -0.8f; p.FootL = V(-4.2f, 4.4f, 0); p.FootR = V(4.2f, -4.6f, 0);
            });
            var pulled = With(laid, (ref Pose p) =>
            {
                p.HandR = V(6.6f, -4.4f, 9.4f); p.Twist -= 26; p.Lean = -3.2f; p.Drop = 5.6f; p.Pitch = 46; p.HandL.F -= 1.8f; p.HandL.U += 0.8f; p.Draw = 0; p.Arrow = 0;
                p.Glow = style == HeroStyle.Bow ? 0 : 1;
            });
            var watch = With(pulled, (ref Pose p) => { p.HandR = V(3.6f, 3.4f, 14.4f); p.Twist = -10; p.Lean = 0.6f; p.Drop = 2.6f; p.Nod = -1.6f; p.Pitch = 20; p.Glow = 0.4f; });
            return ArtBuild(laid, ArtPart(
                St(0.03f, pulled, Ease.Out, Beat.Strike, least: 2),
                St(0.11f, With(pulled, (ref Pose p) => { p.Lean = -2.4f; p.Pitch = 40; p.HandR.U += 1.4f; }), Ease.Out, least: 3),
                St(0.14f, watch, Ease.Both, Beat.Swing, least: 4),
                St(0.2f, With(watch, (ref Pose p) => { p.Drop = 2; p.Nod = -1; }), Ease.Both, least: 3)),
                ArtHome(rest, style));
        }

        // 박격 포탑: the plate dropped flat and stamped into the ground with the heel, a shell let go down the mouth, and
        // away from it at once with a hand over the ear.
        static Clip ArtMortar(Pose rest, HeroStyle style)
        {
            var low = With(ArtKnelt(rest, style), (ref Pose p) => { p.HandR = V(2, 7, 2.6f); p.Loose = ArtRound; p.Lean = 4; p.Drop = 6.6f; });
            var stamp = With(ArtEase(rest, style), (ref Pose p) => { p.Loose = ArtRound; p.FootR = V(2.4f, 5, 4.2f); p.Drop = 0.4f; p.Lean = -1; p.HandR = V(6, 1, 8); p.Shift = -1.2f; });
            var stamped = With(stamp, (ref Pose p) => { p.FootR = V(2.4f, 5.4f, 0); p.Drop = 3.6f; p.Lean = 2.4f; p.Nod = 1.2f; });
            var fed = With(stamped, (ref Pose p) => { p.HandR = V(1.4f, 7, 12.4f); p.Drop = 1.8f; p.Lean = 2; p.Nod = 0; });
            var ear = With(ArtEase(rest, style), (ref Pose p) => { p.Loose = 0; p.HandR = V(4.6f, 0.4f, 13.4f); p.Twist = -40; p.Head = -30; p.Shut = 1; p.Drop = 4.6f; p.Lean = -1.4f; p.Nod = 2.2f; p.FootL = V(-4, 3, 0); p.FootR = V(4.4f, -4, 0); });
            return ArtBuild(With(low, (ref Pose p) => { p.HandR.U = 8; p.Drop = 3; p.Lean = 2; }), ArtPart(
                St(0.05f, low, Ease.In, Beat.Strike, least: 2),
                St(0.06f, With(low, (ref Pose p) => p.Drop = 6), Ease.Out, least: 2),
                St(0.13f, stamp, Ease.Both, least: 4),
                St(0.05f, stamped, Ease.In, Beat.Strike, least: 2),
                St(0.14f, fed, Ease.Both, Beat.Swing, least: 4),
                St(0.02f, With(fed, (ref Pose p) => { p.Loose = 0; p.HandR.U = 11; }), Ease.Even, least: 1),
                St(0.09f, ear, Ease.In, Beat.Swing, least: 4),
                St(0.18f, With(ear, (ref Pose p) => { p.Drop = 5.2f; p.Nod = 2.6f; }), Ease.Out, least: 3)),
                ArtHome(rest, style, false, 1.1f));
        }

        // 포대 이동: the arm swung in a great ring over the head, twice, gathering them all, and thrown out flat at the place.
        static Clip ArtMove(Pose rest, HeroStyle style)
        {
            Pose Ring(float turn) => With(ArtSignal(rest, style, 17, 0, ArtWrench), (ref Pose p) =>
            {
                float a = turn * 2 * MathF.PI;
                p.HandR = V(2.6f + 4 * MathF.Cos(a), 3.6f * MathF.Sin(a), 17.4f);
                p.Shift = -0.9f * MathF.Cos(a);
                p.Twist = -14 * MathF.Sin(a);
                p.Hop = 0.3f;
            });
            var thrown = With(ArtSignal(rest, style, 10.6f, 8, ArtWrench), (ref Pose p) => { p.HandR.S = 1.6f; p.Lean = 4.4f; p.Drop = 4; p.Twist = 34; p.Nod = 0; p.FootR = V(3.4f, 5.6f, 0); p.FootL = V(-3.8f, -4.6f, 0); });
            return ArtBuild(Ring(-0.12f), ArtPart(
                St(0.04f, Ring(0.12f), Ease.Out, Beat.Strike, least: 2),
                St(0.05f, Ring(0.37f), Ease.Even, least: 2),
                St(0.05f, Ring(0.62f), Ease.Even, least: 2),
                St(0.05f, Ring(0.87f), Ease.Even, least: 2),
                St(0.05f, Ring(1.15f), Ease.Even, Beat.Swing, least: 2),
                St(0.07f, thrown, Ease.In, Beat.Strike, least: 3),
                St(0.2f, With(thrown, (ref Pose p) => { p.Drop = 4.6f; p.Lean = 4.8f; }), Ease.Out, least: 3)),
                ArtHome(rest, style, false));
        }

        // 산탄 포탑: kicked out across the floor ahead, and the wrench brought down on its lid so its legs spring.
        static Clip ArtScatter(Pose rest, HeroStyle style)
        {
            var cocked = With(ArtEase(rest, style), (ref Pose p) => { p.FootR = V(2.4f, -4.4f, 2.6f); p.Lean = 1.4f; p.Drop = 1.6f; p.Twist = 18; });
            var kicked = With(cocked, (ref Pose p) => { p.FootR = V(2, 8, 3.4f); p.Lean = -2.6f; p.Twist = -20; p.HandR = V(6.2f, -1.6f, 9); p.Drop = 1.4f; });
            var raised = With(ArtKnelt(rest, style, 0.5f), (ref Pose p) => { p.HandR = V(3.4f, 0.6f, 17); p.Twist = -26; p.Lean = -0.4f; p.Nod = 0; p.FootR = V(3.4f, 4.8f, 0); p.FootL = V(-3.8f, -3.6f, 0); });
            var struck = With(raised, (ref Pose p) => { p.HandR = V(1.2f, 8, 5); p.Twist = 26; p.Lean = 4.4f; p.Drop = 5; p.Nod = 1.4f; });
            return ArtBuild(cocked, ArtPart(
                St(0.05f, kicked, Ease.In, Beat.Strike, least: 2),
                St(0.08f, With(kicked, (ref Pose p) => { p.FootR.U = 2.6f; p.Lean = -2; }), Ease.Out, least: 2),
                St(0.12f, raised, Ease.Both, Beat.Swing, least: 4),
                St(0.045f, struck, Ease.In, Beat.Strike, least: 2),
                St(0.05f, With(struck, (ref Pose p) => { p.HandR.U = 8; p.Drop = 4; }), Ease.Out, least: 2),
                St(0.14f, With(struck, (ref Pose p) => { p.HandR.U = 7; p.Drop = 4.4f; p.Lean = 3.4f; }), Ease.Both, least: 2)),
                ArtHome(rest, style));
        }

        // 집중 사격: the flare pistol out at the full length of the arm, fired at the one to be shot, and the hand left there
        // pointing while they turn to it; then chopped down.
        static Clip ArtFocus(Pose rest, HeroStyle style)
        {
            var aim = With(ArtSignal(rest, style, 11.6f, 7.4f, ArtFlare), (ref Pose p) => { p.HandR.S = 2; p.Lean = 0.8f; p.Twist = 38; p.Nod = 0; p.Drop = 1.6f; p.FootR = V(3, 4, 0); p.FootL = V(-3.6f, -3.6f, 0); });
            var fired = With(aim, (ref Pose p) => { p.HandR = V(3, 5.4f, 15.4f); p.Lean = -1.6f; p.Twist = 26; });
            var chop = With(aim, (ref Pose p) => { p.HandR = V(3, 6.4f, 5.4f); p.Lean = 3; p.Drop = 3.4f; p.Nod = 0.8f; p.Twist = 26; });
            return ArtBuild(aim, ArtPart(
                St(0.03f, fired, Ease.Out, Beat.Strike, least: 2),
                St(0.12f, With(fired, (ref Pose p) => { p.HandR.U = 14; p.Lean = -1; }), Ease.Out, least: 3),
                St(0.08f, With(aim, (ref Pose p) => p.HandR.U = 12.4f), Ease.Both, least: 3),
                St(0.16f, aim, Ease.Even, least: 2),
                St(0.06f, chop, Ease.In, Beat.Swing, least: 3),
                St(0.12f, With(chop, (ref Pose p) => p.Drop = 3.8f), Ease.Out, least: 2)),
                ArtHome(rest, style));
        }

        // 탄약 보급: a chest off the shoulder and down with both knees, the wrench under its lid, the lid heaved up.
        static Clip ArtCrate(Pose rest, HeroStyle style)
        {
            var carried = With(ArtEase(rest, style), (ref Pose p) => { p.HandR = V(2, 5.4f, 14); p.Loose = 0; p.Lean = -1.2f; p.Drop = 2; });
            var put = With(ArtKnelt(rest, style), (ref Pose p) => { p.HandR = V(2.4f, 7.4f, 2.4f); p.Loose = 0; p.Lean = 4.2f; p.Drop = 6.8f; p.FootR = V(4, -2.4f, 0); p.FootL = V(-4, 2.4f, 0); });
            var under = With(put, (ref Pose p) => { p.Loose = ArtWrench; p.HandR = V(3.4f, 5.6f, 3); p.Twist = -16; });
            var heaved = With(under, (ref Pose p) => { p.HandR = V(3.8f, 5.2f, 13); p.Lean = -1.4f; p.Drop = 2; p.Nod = -0.4f; p.Twist = 10; });
            return ArtBuild(carried, ArtPart(
                St(0.05f, put, Ease.In, Beat.Strike, least: 3),
                St(0.09f, With(put, (ref Pose p) => p.Drop = 6), Ease.Out, least: 2),
                St(0.11f, under, Ease.Both, least: 3),
                St(0.07f, With(under, (ref Pose p) => { p.Drop = 7; p.Lean = 4.6f; }), Ease.Out, least: 2),
                St(0.06f, heaved, Ease.In, Beat.Strike, least: 3),
                St(0.2f, With(heaved, (ref Pose p) => { p.Drop = 1.4f; p.HandR.U = 14; }), Ease.Out, least: 3)),
                ArtHome(rest, style, false));
        }

        // 엄폐 진지: the wrench stood on its end and driven into the ground with the whole weight, and held there, the head
        // down between the arms while the plates come up.
        static Clip ArtBunker(Pose rest, HeroStyle style)
        {
            var high = With(ArtEase(rest, style), (ref Pose p) => { p.HandR = V(1.4f, 4.4f, 16.6f); p.Lean = -1.6f; p.Drop = 0; p.Hop = 1.2f; p.Nod = -0.6f; });
            var driven = With(ArtKnelt(rest, style), (ref Pose p) => { p.HandR = V(0.8f, 6, 5.4f); p.Drop = 7; p.Lean = 3.6f; p.Nod = 2.8f; p.Twist = 6; p.Shut = 1; });
            return ArtBuild(high, ArtPart(
                St(0.05f, driven, Ease.In, Beat.Strike, least: 3),
                St(0.08f, With(driven, (ref Pose p) => { p.Drop = 6; p.Shut = 0; }), Ease.Out, least: 2),
                St(0.34f, With(driven, (ref Pose p) => { p.Drop = 6.6f; p.Lean = 3; p.Nod = 2; p.Shut = 0; }), Ease.Both, Beat.Swing, least: 5)),
                ArtHome(rest, style, true, 1.1f));
        }

        // 자폭 명령: both hands on the plunger, thrown down with the whole back; and the face turned off from what follows.
        static Clip ArtDetonate(Pose rest, HeroStyle style)
        {
            var up = With(ArtKnelt(rest, style), (ref Pose p) => { p.Loose = ArtPlunger; p.HandR = V(1, 6, 11.4f); p.Lean = 1; p.Drop = 4; p.Nod = 0; });
            var pushed = With(up, (ref Pose p) => { p.HandR = V(1, 6.4f, 2.6f); p.Lean = 5; p.Drop = 7.4f; p.Nod = 2.6f; });
            var away = With(up, (ref Pose p) => { p.Loose = 0; p.HandR = V(2, 4.6f, 13.6f); p.Twist = -46; p.Head = -36; p.Shut = 1; p.Lean = -2.2f; p.Drop = 6; p.Nod = 2.4f; });
            var look = With(ArtKnelt(rest, style, 0.6f), (ref Pose p) => { p.Loose = 0; p.HandR = V(3.8f, 4, 13.6f); p.Nod = -0.6f; p.Lean = 0.4f; });
            return ArtBuild(up, ArtPart(
                St(0.045f, pushed, Ease.In, Beat.Strike, least: 3),
                St(0.07f, With(pushed, (ref Pose p) => p.Drop = 7), Ease.Out, least: 2),
                St(0.02f, With(pushed, (ref Pose p) => { p.Loose = 0; p.HandR.U = 4; }), Ease.Even, least: 1),
                St(0.09f, away, Ease.Out, Beat.Swing, least: 3),
                St(0.34f, With(away, (ref Pose p) => { p.Drop = 6.6f; p.Lean = -1.4f; }), Ease.Both, least: 4),
                St(0.16f, look, Ease.Both, Beat.Swing, least: 4),
                St(0.18f, With(look, (ref Pose p) => p.Drop = 3), Ease.Both, least: 3)),
                ArtHome(rest, style, false, 1.1f));
        }

        // 포격 요청: the flare pistol straight up and fired, the eyes after it, a hand raised to count; then dropped, and
        // the ground is hit where it points.
        static Clip ArtMission(Pose rest, HeroStyle style)
        {
            var up = With(ArtSignal(rest, style, 17, 1, ArtFlare), (ref Pose p) => { p.Drop = 1.4f; p.Lean = -0.4f; });
            var fired = With(up, (ref Pose p) => { p.HandR.U = 14.6f; p.Drop = 3.4f; p.Nod = -1.8f; p.Lean = -1; });
            var wait = With(up, (ref Pose p) => { p.HandR.U = 18; p.Drop = 0; p.Hop = 0.4f; p.Nod = -2; p.Lean = -1.8f; });
            var fall = With(up, (ref Pose p) => { p.HandR = V(2.2f, 8, 8); p.Lean = 4; p.Drop = 4.4f; p.Nod = 0.6f; p.Twist = 30; p.FootR = V(3.4f, 5, 0); p.FootL = V(-4, -4.4f, 0); });
            return ArtBuild(up, ArtPart(
                St(0.035f, fired, Ease.Out, Beat.Strike, least: 2),
                St(0.12f, With(fired, (ref Pose p) => p.Drop = 2.4f), Ease.Out, least: 3),
                St(0.16f, wait, Ease.Both, Beat.Swing, least: 4),
                St(0.34f, With(wait, (ref Pose p) => p.HandR.U = 17.2f), Ease.Both, least: 4),
                St(0.06f, fall, Ease.In, Beat.Strike, least: 3),
                St(0.34f, With(fall, (ref Pose p) => { p.Drop = 5; p.Lean = 4.6f; }), Ease.Out, least: 4)),
                ArtHome(rest, style, true, 1.1f));
        }

        // 공성포: both arms flung up to call it out of the ground; four great pulls as its bolts go in, each deeper than the
        // last; back to back with it, the cord round the fist; one breath; and hauled down to the floor.
        static Clip ArtSiege(Pose rest, HeroStyle style)
        {
            var call = With(ArtSignal(rest, style, 18.4f, 1.6f, ArtWrench), (ref Pose p) => { p.HandL.U += 3; p.Hop = 1.4f; p.Drop = 0; p.Lean = -2; });
            var slam = With(ArtKnelt(rest, style), (ref Pose p) => { p.HandR = V(1, 7.4f, 2.8f); p.Lean = 4.8f; p.Drop = 7.2f; p.Nod = 2.4f; });
            var stages = new List<Stage>
            {
                St(0.05f, slam, Ease.In, Beat.Strike, least: 3),
                St(0.1f, With(slam, (ref Pose p) => p.Drop = 6), Ease.Out, least: 3),
                St(0.16f, call, Ease.Both, Beat.Swing, least: 5),
                St(0.24f, With(call, (ref Pose p) => { p.Hop = 0; p.HandR.U = 19; }), Ease.Out, least: 4),
            };
            for (int i = 0; i < 4; i++)
            {
                float deep = i / 3f;
                var far = With(ArtKnelt(rest, style, 0.5f + 0.2f * deep), (ref Pose p) => { p.HandR = V(-1.4f, 7.6f, 12 + deep); p.Twist = 34; p.Lean = 3.4f; p.Nod = 0; p.Loose = ArtWrench; });
                var near = With(ArtKnelt(rest, style, 0.9f + 0.15f * deep), (ref Pose p) => { p.HandR = V(6.4f, 1.4f, 3.4f); p.Twist = -40 - 8 * deep; p.Lean = -1.2f - deep; p.Loose = ArtWrench; });
                stages.Add(St(0.12f, far, Ease.Both, least: 4));
                stages.Add(St(0.07f, near, Ease.In, i == 3 ? Beat.Strike : Beat.Swing, least: 3));
                stages.Add(St(0.05f, With(near, (ref Pose p) => p.Drop += 0.4f), Ease.Out, least: 1));
            }
            var cord = With(ArtSignal(rest, style, 16.4f, 3.4f, 0), (ref Pose p) => { p.Drop = 1; p.Lean = 1; p.Twist = 24; p.Nod = -1.4f; p.FootL = V(-4.6f, 4.4f, 0); p.FootR = V(4.4f, -4.4f, 0); });
            var hauled = With(cord, (ref Pose p) => { p.HandR = V(5.4f, -3.6f, 2.8f); p.Twist = -50; p.Drop = 7; p.Lean = -3.4f; p.Nod = 1.8f; p.Shut = 1; });
            stages.Add(St(0.2f, cord, Ease.Both, least: 5));
            stages.Add(St(0.3f, With(cord, (ref Pose p) => { p.HandR.U = 17.4f; p.Drop = 0.2f; }), Ease.Both, least: 4));
            stages.Add(St(0.05f, hauled, Ease.In, Beat.Strike, least: 3));
            stages.Add(St(0.4f, With(hauled, (ref Pose p) => { p.Drop = 6; p.Lean = -2.4f; p.Shut = 0; p.Nod = 0; }), Ease.Out, least: 5));
            return ArtBuild(With(slam, (ref Pose p) => { p.HandR = V(3, 3, 15); p.Lean = 0; p.Drop = 2; }), stages.ToArray(), ArtHome(rest, style, true, 1.4f));
        }

        // 포대 전개: a stamp, and four places struck out about the feet one after another, before, right, behind and left,
        // the body swung round with each; then both arms up in the middle of them and down.
        static Clip ArtBattery(Pose rest, HeroStyle style)
        {
            var stamp = With(ArtEase(rest, style), (ref Pose p) => { p.FootR = V(4.6f, 2, 0); p.Drop = 4.4f; p.Lean = 2; p.HandR = V(5.6f, 4.4f, 5); p.Nod = 1; });
            var stages = new List<Stage> { St(0.045f, stamp, Ease.In, Beat.Strike, least: 2), St(0.09f, With(stamp, (ref Pose p) => p.Drop = 3.4f), Ease.Out, least: 2) };
            foreach (int turn in new[] { 45, -45, -135, -225 })
            {
                var point = With(ArtEase(rest, style), (ref Pose p) => { p.Pivot = turn; p.HandR = V(1.8f, 7.8f, 8); p.Lean = 3; p.Drop = 3.4f; p.Twist = 24; p.FootR = V(3.8f, 3.2f, 0); p.FootL = V(-3.8f, -3, 0); });
                stages.Add(St(0.09f, With(point, (ref Pose p) => { p.HandR = V(4.4f, 2.4f, 14.6f); p.Lean = 0; p.Drop = 0.8f; p.Twist = -14; }), Ease.Both, least: 3));
                stages.Add(St(0.05f, point, Ease.In, Beat.Swing, least: 3));
                stages.Add(St(0.05f, With(point, (ref Pose p) => p.Drop = 3.8f), Ease.Out, least: 1));
            }
            var gather = With(ArtSignal(rest, style, 18.4f, 1, ArtWrench), (ref Pose p) => { p.Pivot = -360; p.HandL.U += 2; p.Hop = 0.8f; p.Lean = -1.6f; });
            var order = With(gather, (ref Pose p) => { p.HandR = V(2, 7.8f, 5.4f); p.Hop = 0; p.Drop = 6; p.Lean = 4.4f; p.Nod = 1.6f; p.FootL = V(-4.6f, 4, 0); p.FootR = V(4.6f, -4.4f, 0); });
            stages.Add(St(0.16f, gather, Ease.Both, Beat.Swing, least: 5));
            stages.Add(St(0.22f, With(gather, (ref Pose p) => { p.HandR.U = 19; p.Hop = 0; }), Ease.Out, least: 4));
            stages.Add(St(0.05f, order, Ease.In, Beat.Strike, least: 3));
            stages.Add(St(0.36f, With(order, (ref Pose p) => { p.Drop = 5; p.Lean = 3.4f; }), Ease.Out, least: 5));
            stages.Add(St(0.24f, With(ArtEase(rest, style), (ref Pose p) => p.Pivot = -360), Ease.Both, least: 5));
            return ArtBuild(With(stamp, (ref Pose p) => { p.FootR.U = 4; p.Drop = 0; p.Lean = 0; }), stages.ToArray());
        }

        // ---- What it wears ----

        static readonly Rgba ArtApron = new Rgba(92, 62, 44), ArtApronLight = new Rgba(134, 94, 62), ArtApronDark = new Rgba(58, 38, 34),
            ArtSteel = new Rgba(150, 160, 176), ArtSteelLight = new Rgba(220, 228, 238), ArtSteelDark = new Rgba(78, 86, 104),
            ArtGilt = new Rgba(244, 200, 98), ArtGiltDark = new Rgba(178, 122, 50), ArtFlareRed = new Rgba(216, 96, 48);

        static readonly Rgba ArtGlass = new Rgba(96, 196, 204);
        static readonly string[][] ArtGoggles =
        {
            new[] { "..dgg..dgg..", ".sglwssglws." },
            new[] { "...dgg..dgg.", ".ssglwssglw." },
            new[] { ".......dgg..", ".ssssssglw.." },
            new[] { "............", ".sssssssssd." },
            new[] { "............", ".ssssssssss." },
        };

        // A smith's apron down the front with brass at its corners, a belt of tools, a shell as long as the back slung across
        // it, goggles pushed up on the brow, and whatever the right hand holds.
        static partial void ArtilleryWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            float wide = 2 * ShoulderWide;
            float rx = (rig.ShoulderR.X - rig.ShoulderL.X) / wide, ry = (rig.ShoulderR.Depth - rig.ShoulderL.Depth) / wide;
            float fx = -ry, fy = rx;
            float mx = (rig.ShoulderR.X + rig.ShoulderL.X) / 2, my = (rig.ShoulderR.Y + rig.ShoulderL.Y) / 2, md = (rig.ShoulderR.Depth + rig.ShoulderL.Depth) / 2;
            (float X, float Y, float Away) At(float side, float down, float ahead)
            {
                float gx = rx * side + fx * ahead, gy = ry * side + fy * ahead;
                return (mx + gx, my + down - gy * BodyDepth, gy);
            }

            // The apron: strips from the chest to the knees, swinging out ahead as the trunk leans.
            float hem = MathF.Min(6.6f, FeetY - 1.4f - (my + 3.4f));
            var apron = new PixelImage(Size, Size);
            bool front = false;
            for (int i = 0; i < 5; i++)
            {
                float side = (i - 2) * 1.35f;
                var top = At(side * 0.85f, i == 0 || i == 4 ? 2.4f : 0.6f, 2.1f);
                var low = At(side * 1.25f, 3.4f + hem, 2.6f + MathF.Max(0, pose.Lean) * 0.2f);
                if (low.Away > 0.5f) continue;
                front = true;
                Line(apron, top.X, top.Y, low.X, low.Y, 0.8f, i == 1 ? ArtApronLight : i == 4 ? ArtApronDark : ArtApron);
                if (i == 0 || i == 4) Dot(apron, low.X, low.Y, ArtGiltDark);
            }
            if (front) layers.Add((0, -3, apron));

            // The belt, its buckle and the tools hung at the left hip.
            var belt = new PixelImage(Size, Size);
            var right = At(3.6f, 4.4f, 1.2f);
            var left = At(-3.6f, 4.4f, 1.2f);
            Thin(belt, right.X, right.Y, left.X, left.Y, ArtApronDark);
            var buckle = At(0, 4.4f, 2.4f);
            if (buckle.Away < 0.5f) Dot(belt, buckle.X, buckle.Y, ArtGilt);
            for (int i = 0; i < 2; i++)
            {
                var tool = At(-4, 5, -0.6f + i * 1.6f);
                if (tool.Away > 1.4f) continue;
                Dot(belt, tool.X, tool.Y, i == 0 ? ArtSteel : ArtGiltDark);
                Dot(belt, tool.X, tool.Y + 1, i == 0 ? ArtSteelDark : ArtGilt);
            }
            layers.Add((0, -2, belt));

            // The shell across the back, brass with an iron nose over the right shoulder.
            float trail = pose.VialTip;
            var tail = At(-3.2f, 5.2f + 0.7f * trail, -3.4f);
            var nose = At(3.4f, -2.8f + 0.7f * trail, -3.4f);
            var shell = new PixelImage(Size, Size);
            float sx = nose.X - tail.X, sy = nose.Y - tail.Y;
            Line(shell, tail.X, tail.Y, tail.X + sx * 0.72f, tail.Y + sy * 0.72f, 1.3f, ArtGiltDark);
            Line(shell, tail.X - 0.4f, tail.Y - 0.4f, tail.X + sx * 0.66f - 0.4f, tail.Y + sy * 0.66f - 0.4f, 0.6f, ArtGilt);
            Line(shell, tail.X + sx * 0.78f, tail.Y + sy * 0.78f, tail.X + sx * 0.92f, tail.Y + sy * 0.92f, 1, ArtSteelDark);
            Dot(shell, nose.X, nose.Y, ArtSteelLight);
            Dot(shell, tail.X + sx * 0.7f, tail.Y + sy * 0.7f, ArtFlareRed);
            layers.Add((md - fy * 6 + 2.4f, 0, shell));

            // Goggles pushed up into the hair: a strap about the head and two round glasses in brass over the brow.
            string[] rows = ArtGoggles[(int)(rig.HeadLook == Look.Down ? 0 : rig.HeadLook == Look.DownSide ? 1 : rig.HeadLook == Look.Side ? 2 : rig.HeadLook == Look.UpSide ? 3 : 4)];
            int from = HeadX + rig.HeadDx + (rig.HeadLook == Look.Side ? rig.HeadFlip ? 1 : -1 : 0), over = HeadY + rig.HeadDy;
            var goggles = new PixelImage(Size, Size);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 12; x++)
                {
                    char ch = rows[y][rig.HeadFlip ? 11 - x : x];
                    if (ch == '.' || !goggles.Inside(from + x, over + y)) continue;
                    goggles[from + x, over + y] = ch == 'g' ? ArtGilt : ch == 'd' ? ArtGiltDark : ch == 'l' ? ArtGlass : ch == 'w' ? ArtSteelLight : ArtApronDark;
                }
            layers.Add((-40, 0, goggles));

            // What the right hand has hold of, along the forearm and on.
            if (MathF.Abs(pose.Loose) < 0.5f) return;
            float dx = rig.HandR.X - rig.ShoulderR.X, dy = rig.HandR.Y - rig.ShoulderR.Y, length = MathF.Sqrt(dx * dx + dy * dy);
            // An arm seen from the end still holds its tool up.
            bool end = length < 2.2f;
            if (end) (dx, dy, length) = (rx * 0.5f, -1, MathF.Sqrt(rx * rx * 0.25f + 1));
            dx /= length;
            dy /= length;
            // Rolling, it is hugged across the chest. At rest the hand is by the hip: the wrench is carried out ahead and a
            // little up, its head no higher than the chest from any side, and nodding after the step.
            if (pose.Loose > 0 && Rolls(pose.Roll)) (dx, dy) = (-rx * 0.5f + fx * 0.2f, -0.84f);
            else if (pose.Loose > 0 && (end || dy > -0.5f) && pose.HandR.U < 9 && pose.HandR.F < 4.4f && pose.HandR.F > 0)
            {
                (dx, dy) = (rx * 0.5f + fx * 0.9f, -0.3f + 0.16f * trail);
                float full = MathF.Sqrt(dx * dx + dy * dy);
                (dx, dy) = (dx / full, dy / full);
            }
            float px = -dy, py = dx, hx = rig.HandR.X, hy = rig.HandR.Y;
            var held = new PixelImage(Size, Size);
            if (pose.Loose > 1.5f)
            {
                // A mortar shell held by the waist, its nose up.
                Line(held, hx, hy + 1.4f, hx, hy - 2, 1.5f, ArtGiltDark);
                Line(held, hx - 0.6f, hy + 1, hx - 0.6f, hy - 1.6f, 0.6f, ArtGilt);
                Line(held, hx, hy - 3, hx, hy - 4.2f, 0.9f, ArtSteel);
                Dot(held, hx, hy - 5, ArtFlareRed);
                Line(held, hx - 1.6f, hy + 3, hx + 1.6f, hy + 3, 0.5f, ArtSteelDark);
            }
            else if (pose.Loose < -1.5f)
            {
                // The plunger: a box on the floor ahead with a rod out of it, and the bar the hands are on.
                float bx = mx + rx * 0.8f + fx * 6.4f, by = FeetY - 1 - (ry * 0.8f + fy * 6.4f) * BodyDepth;
                Line(held, bx, MathF.Min(by - 3, hy), bx, by - 2, 0.5f, ArtSteelLight);
                Line(held, bx - 2, by - 0.6f, bx + 2, by - 0.6f, 1.6f, ArtApronLight);
                Thin(held, bx - 3, by - 2, bx + 3, by - 2, ArtGilt);
                Thin(held, bx - 3, by + 1, bx + 3, by + 1, ArtApronDark);
                Line(held, bx - 2.6f, MathF.Min(by - 3, hy), bx + 2.6f, MathF.Min(by - 3, hy), 0.7f, ArtFlareRed);
            }
            else if (pose.Loose > 0)
            {
                Line(held, hx - dx * 2, hy - dy * 2, hx + dx * 6, hy + dy * 6, 0.75f, ArtSteel);
                Thin(held, hx + dx * 1.4f, hy + dy * 1.4f, hx + dx * 5, hy + dy * 5, ArtSteelLight);
                Dot(held, hx - dx * 2.4f, hy - dy * 2.4f, ArtGilt);
                // Its open jaw.
                foreach (float s in new[] { -1f, 1f })
                {
                    Line(held, hx + dx * 6 + px * s * 1.2f, hy + dy * 6 + py * s * 1.2f, hx + dx * 7.4f + px * s * 1.9f, hy + dy * 7.4f + py * s * 1.9f, 0.7f, s < 0 ? ArtSteelLight : ArtSteel);
                    Dot(held, hx + dx * 8.6f + px * s * 1.7f, hy + dy * 8.6f + py * s * 1.7f, ArtSteelDark);
                }
            }
            else
            {
                Line(held, hx, hy, hx + dx * 3, hy + dy * 3, 0.8f, ArtGilt);
                Line(held, hx + dx * 3.4f, hy + dy * 3.4f, hx + dx * 4.4f, hy + dy * 4.4f, 1.3f, ArtFlareRed);
                Dot(held, hx - dx + px * 0.8f, hy - dy + 1, ArtApronDark);
            }
            layers.Add((rig.HandR.Depth - 0.2f, rig.HandR.Depth > Behind + 2 ? 0 : 1, held));
        }
    }
}
