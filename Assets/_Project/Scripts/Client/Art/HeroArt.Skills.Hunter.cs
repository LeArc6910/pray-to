using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The hunter's motions (Docs/PlayerMotion.md 4): one who lives near the ground. They stand and go bent low on wide
    // feet, the weapon trailing behind in the left hand and the right one by the pouch of traps at the hip, and every
    // blow is struck downwards or along the floor. Only twice do they stand up to their full height: to haul on the
    // chain of the hunting field, and to blow the horn. What shoots is held as the thing it is, whichever of the four.
    static partial class HeroArt
    {
        // A gun and a cannon are held in two hands at the shoulder or the hip and never drawn like a string.
        static bool HunterHeavy(HeroStyle style) => style == HeroStyle.Gun || style == HeroStyle.Cannon;

        // The left hand carrying what shoots by itself, out of the right one's way: down along the side and behind.
        static void HunterCarry(ref Pose p, HeroStyle style, float forward = -1.5f, float up = 5.2f)
        {
            bool heavy = HunterHeavy(style);
            p.HandL = V(-6.2f, forward, up);
            p.Yaw = heavy ? 28 : 104;
            p.Pitch = heavy ? -16 : 8;
        }

        // At ease: crouched, the feet wide and one ahead, the head low between the shoulders, a hand at the pouch.
        static Pose HunterEase(Pose rest, HeroStyle style) => With(rest, (ref Pose p) =>
        {
            p.Drop = 3;
            p.Lean = 2.6f;
            p.Nod = 0.3f;
            p.FootL = V(-3.8f, 2.8f, 0);
            p.FootR = V(3.6f, -2.6f, 0);
            if (HunterHeavy(style))
            {
                // Across the knees in both hands, the muzzle to the floor.
                p.Twist = -10;
                p.HandL.U -= 1.8f;
                p.HandR.U -= 2;
                p.Pitch = style == HeroStyle.Cannon ? 12 : -24;
                p.Yaw += 6;
                return;
            }
            p.Twist = 12;
            // Down along the thigh and out behind, so its bright end looks out past the arm and the back.
            p.HandL = V(-6.6f, -1.2f, 5.2f);
            p.Yaw = 142;
            p.Pitch = -4;
            p.HandR = V(5, 2.4f, 3.6f);
        });

        // Down on the knee over a place on the floor, the right hand on it.
        static Pose HunterDown(Pose rest, HeroStyle style, float reach = 6.8f) => With(rest, (ref Pose p) =>
        {
            p.Lean = 4.8f; p.Drop = 6.6f; p.Nod = 2; p.Twist = 28;
            p.HandR = V(1.2f, reach, 0.9f);
            HunterCarry(ref p, style, -2.6f, 6.4f);
            p.FootR = V(3.4f, 3, 0); p.FootL = V(-3.2f, -5, 0);
        });

        // A hand in the pouch, for the next one.
        static Pose HunterPouch(Pose rest, HeroStyle style) => With(HunterEase(rest, style), (ref Pose p) =>
        {
            p.HandR = V(4, -2, 4.4f); p.Twist = -14; p.Head = 12; p.Drop = 3.6f; p.Nod = 1.2f; HunterCarry(ref p, style, 1, 5);
        });

        static Stage[] HunterPart(params Stage[] stages) => stages;

        // Home: by way of the pouch, or straight.
        static Stage[] HunterHome(Pose rest, HeroStyle style, bool pouch = true, float slow = 1)
        {
            var ease = HunterEase(rest, style);
            if (!pouch) return HunterPart(St(0.18f * slow, ease, Ease.Both, least: 5));
            // The weight goes onto the foot that stays and what they carry is drawn in to the flank, and from there down.
            var hand = With(HunterPouch(rest, style), (ref Pose p) => { p.HandL = V(-4.6f, 1.6f, 6.4f); p.Yaw = 96; p.Pitch = 4; p.Shift = -0.9f; });
            return HunterPart(
                St(0.12f * slow, hand, Ease.Both, least: 4),
                St(0.06f, With(hand, (ref Pose p) => { p.HandR.U -= 0.8f; p.Nod = 1.5f; }), Ease.Out, least: 1),
                St(0.15f * slow, ease, Ease.Both, least: 4));
        }

        static Clip HunterBuild(Pose from, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = true;
            return clip;
        }

        static partial void HunterClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            if (FamilyOf(style) != HeroWeapon.Bow) return;
            var ease = HunterEase(rest, style);
            switch (what)
            {
                case OwnStand: clip = Standing(ease); break;
                case OwnWalk: clip = HunterWalk(ease, HunterHeavy(style)); break;
                case OwnTurnLeft: clip = TurnClip(ease, 1, HunterHeavy(style) ? HunterTurnedHeavy : HunterTurned); break;
                case OwnTurnRight: clip = TurnClip(ease, -1, HunterHeavy(style) ? HunterTurnedHeavy : HunterTurned); break;
                case OwnEase: clip = HunterBuild(rest, HunterHome(rest, style, !HunterHeavy(style))); break;
                case OwnHurt:
                {
                    // Struck, they go lower, not back: a hand to the floor, and up from it.
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.Drop = 6; p.Lean = 0.4f; p.Shift = -2; p.Nod = 2.2f; p.Shut = 1; p.Twist = -24; p.HandR = V(6.4f, 2.6f, 0.8f);
                        HunterCarry(ref p, style, 1.5f, 6.6f); p.FootR = V(4.6f, -2.6f, 0); p.FootL = V(-4.2f, 2.6f, 0);
                    });
                    clip = HunterBuild(ease, HunterPart(
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.09f, With(hit, (ref Pose p) => { p.Drop = 5.2f; p.Shift = -1.4f; p.Shut = 0; p.Nod = 0.6f; }), least: 2),
                        St(0.13f, ease, Ease.Both, least: 5)));
                    break;
                }
                case OwnRoll:
                    {
                        // Up onto one knee first; what they carry comes away from the breast a beat after.
                        var up = With(ease, (ref Pose p) => p.Roll = 360);
                        var knee = With(up, (ref Pose p) => { p.Drop = 5.8f; p.Lean = 3.6f; p.Nod = 1; p.HandL = V(-3.4f, 3, 5.6f); p.Yaw = 120; p.Pitch = 30; p.FootL = V(-3.4f, 4, 0); p.FootR = V(3.4f, -3.8f, 0); });
                        clip = HunterBuild(ease, HunterOver(rest, style), HunterPart(
                            St(0.03f, knee, Ease.Out, Beat.Swing, least: 1),
                            St(0.04f, With(up, (ref Pose p) => { p.Drop = 4; p.HandL = V(-5, 1.6f, 5.6f); p.Yaw = 128; p.Pitch = 12; }), Ease.Out, Beat.Swing, least: 2)));
                    }
                    break;
                case "snare": clip = HunterSnare(rest, style); break;
                case "bear_trap": clip = HunterBear(rest, style); break;
                case "hunters_shot": clip = HunterShot(rest, style); break;
                case "net_throw": clip = HunterNet(rest, style); break;
                case "thorn_fence": clip = HunterFence(rest, style); break;
                case "decoy": clip = HunterDecoy(rest, style); break;
                case "hunter_roll": clip = HunterTumble(rest, style); break;
                case "blast_trap": clip = HunterFuse(rest, style); break;
                case "hunting_instinct": clip = HunterInstinct(rest, style); break;
                case "trap_volley": clip = HunterScatter(rest, style); break;
                case "hunting_field": clip = HunterField(rest, style); break;
                case "drive_hunt": clip = HunterDrive(rest, style); break;
            }
        }

        // Turning, the head goes first and the shoulders after it, and the grip is carried past the front of the waist at the
        // one height, so the bow goes round with them and is not all at once on the other side.
        static void HunterTurned(ref Pose p, int way, float left)
        {
            p.Head -= 14 * way * left;
            p.Twist += 16 * way * left;
            p.HandL.S += (-1.8f - p.HandL.S) * left;
            p.HandL.F += (4.2f - p.HandL.F) * left;
            p.Yaw += (104 - p.Yaw) * left;
            p.HandR.F -= 1.4f * left;
            p.HandR.U += 0.8f * left;
        }

        static void HunterTurnedHeavy(ref Pose p, int way, float left)
        {
            p.Head -= 14 * way * left;
            p.Twist += 10 * way * left;
            p.Yaw -= 20 * way * left;
        }

        // A stalk: the back stays level and low, each foot lifted clear and set down ahead, the free hand near the floor.
        static Clip HunterWalk(Pose ease, bool heavy)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    // Widest where they are lowest; up again as one foot goes by the other.
                    p.FootR = V(3.2f, 4.3f * swing, MathF.Max(0, lift) * 2.2f);
                    p.FootL = V(-3.2f, -4.3f * swing, MathF.Max(0, -lift) * 2.2f);
                    p.Lean = 3.8f;
                    p.Drop = 0.8f + 1.5f * MathF.Abs(swing);
                    p.Nod = -0.4f;
                    p.Shift = -0.9f * lift;
                    p.Twist += -9 * swing;
                    if (heavy) return;
                    p.HandR.F -= swing * 2.6f;
                    p.HandR.U = 4.6f + 0.5f * MathF.Abs(swing);
                    p.HandL.F += swing * 0.9f;
                    p.Pitch -= swing * 3;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Head over heels with what they carry held in close along the back.
        static Stage[] HunterOver(Pose rest, HeroStyle style)
        {
            var dive = With(rest, (ref Pose p) =>
            {
                p.Roll = 60; p.Lean = 3.6f; p.Drop = 6.4f; p.Nod = 4; p.HandR = V(2.4f, 4.6f, 3.4f); p.HandL = V(-2.6f, 3.4f, 5); p.Yaw = 120; p.Pitch = 58; p.Twist = 20;
                p.FootR = V(2.6f, -2, 1); p.FootL = V(-2.6f, 0.5f, 0);
            });
            var tucked = With(dive, (ref Pose p) =>
            {
                p.Roll = 180; p.Lean = 0.8f; p.Drop = 9.4f; p.Nod = 5.4f; p.Hop = 1.2f; p.Twist = 0; p.HandR = V(2, 3.2f, 3.4f); p.HandL = V(-1.8f, 3, 4); p.FootR = V(1.6f, 1, 2); p.FootL = V(-1.6f, 1, 2);
            });
            return HunterPart(
                St(0.05f, dive, Ease.Out, Beat.Swing, least: 2),
                St(0.08f, tucked, Ease.Even, Beat.Swing, least: 4),
                St(0.08f, With(tucked, (ref Pose p) => { p.Roll = 300; p.Drop = 8.4f; p.Hop = 0; p.Nod = 4.8f; p.FootR = V(2.4f, 1.5f, 0.5f); p.FootL = V(-2.4f, 0, 0.5f); }), Ease.Even, Beat.Swing, least: 4));
        }

        // ---- Setting things down ----

        // The noose: once round over the head, let out low along the floor, and the end of the rope hauled in tight, the
        // whole body going back with it.
        static Clip HunterSnare(Pose rest, HeroStyle style)
        {
            var round = With(rest, (ref Pose p) =>
            {
                p.Drop = 1.2f; p.Lean = -0.6f; p.Twist = -30; p.HandR = V(5.5f, -3.6f, 14.4f); HunterCarry(ref p, style); p.FootL = V(-3.4f, 3, 0); p.FootR = V(3.4f, -3, 0);
            });
            var thrown = With(rest, (ref Pose p) =>
            {
                p.Drop = 5; p.Lean = 4.8f; p.Nod = 0.6f; p.Twist = 40; p.HandR = V(0.6f, 9.4f, 3.4f); HunterCarry(ref p, style, -3.4f, 6.8f); p.FootR = V(3.4f, 5, 0); p.FootL = V(-3.4f, -4.2f, 0);
            });
            var hauled = With(thrown, (ref Pose p) =>
            {
                p.Drop = 4.6f; p.Lean = -3.4f; p.Nod = 0; p.Twist = -34; p.HandR = V(4.6f, -2.8f, 6.4f); HunterCarry(ref p, style, 3.4f, 7);
            });
            return HunterBuild(round, HunterPart(
                St(0.05f, With(round, (ref Pose p) => { p.HandR = V(2, 2.4f, 15.6f); p.Twist = 0; p.Lean = 0.6f; }), Ease.Even, Beat.Swing, least: 2),
                St(0.05f, thrown, Ease.In, Beat.Strike, least: 3),
                St(0.09f, With(thrown, (ref Pose p) => { p.HandR.F = 9.8f; p.HandR.U = 2.6f; p.Drop = 5.4f; }), least: 2),
                St(0.07f, hauled, Ease.Out, Beat.Swing, least: 3),
                St(0.09f, With(hauled, (ref Pose p) => { p.Drop = 5; p.HandR.F = -3.4f; }), least: 2)),
                HunterHome(rest, style));
        }

        // Slapped down on the floor with the whole arm, and a boot stamped on the spring of it till it holds.
        static Clip HunterBear(Pose rest, HeroStyle style)
        {
            var up = With(rest, (ref Pose p) =>
            {
                p.Drop = 2; p.Lean = 0; p.Twist = -26; p.HandR = V(4.4f, 0.6f, 13.4f); HunterCarry(ref p, style); p.FootR = V(4, -2.4f, 0); p.FootL = V(-4, 2.4f, 0);
            });
            var slap = With(HunterDown(rest, style), (ref Pose p) => { p.FootR = V(4.4f, 1.6f, 0); p.FootL = V(-4.4f, -2.4f, 0); });
            var raised = With(slap, (ref Pose p) =>
            {
                p.Drop = 1.2f; p.Lean = -1.4f; p.Nod = 1.8f; p.Twist = -10; p.HandR = V(6.6f, 0.4f, 8.4f); p.FootR = V(2, 5.4f, 5.4f); p.FootL = V(-3, -1.6f, 0); HunterCarry(ref p, style, 0.4f, 6.6f);
            });
            var stamp = With(raised, (ref Pose p) => { p.Drop = 3.8f; p.Lean = 2.4f; p.Twist = 14; p.FootR = V(1.6f, 6, 0); p.HandR = V(6.8f, -1.6f, 6); });
            return HunterBuild(up, HunterPart(
                St(0.05f, slap, Ease.In, Beat.Strike, least: 3),
                St(0.08f, With(slap, (ref Pose p) => { p.Drop = 7; p.HandR.U = 0.5f; }), least: 1),
                St(0.08f, raised, Ease.Out, Beat.Swing, least: 3),
                St(0.04f, stamp, Ease.In, Beat.Strike, least: 2),
                St(0.12f, With(stamp, (ref Pose p) => { p.Drop = 4.4f; p.Lean = 2.8f; }), Ease.Out, least: 2)),
                HunterHome(rest, style));
        }

        // Set down with care, two strikes of the flint over it, and back from it on the heels with an arm before the face.
        static Clip HunterFuse(Pose rest, HeroStyle style)
        {
            var over = With(HunterDown(rest, style, 5), (ref Pose p) => { p.HandR.U = 4; p.Drop = 5.6f; });
            var down = With(HunterDown(rest, style, 7.2f), (ref Pose p) => { p.Drop = 7.2f; p.Nod = 2.4f; });
            var flint = With(down, (ref Pose p) => { p.HandR = V(4.6f, 4.4f, 4.4f); p.Twist = 6; p.Drop = 6.4f; });
            var struck = With(down, (ref Pose p) => { p.HandR = V(-1.4f, 6.2f, 2.6f); p.Twist = 40; });
            var back = With(rest, (ref Pose p) =>
            {
                p.Drop = 3.4f; p.Lean = -4; p.Nod = 1.6f; p.Twist = 34; p.Hop = 3; p.HandR = V(0.8f, 4.6f, 12.2f); HunterCarry(ref p, style, -4, 6.4f); p.FootR = V(3, 3.6f, 2); p.FootL = V(-3.4f, -3.4f, 1); p.Shut = 1;
            });
            var crouched = With(back, (ref Pose p) => { p.Hop = 0; p.Drop = 5.8f; p.Lean = -2.6f; p.FootR = V(3.6f, 3.6f, 0); p.FootL = V(-3.6f, -4.4f, 0); });
            return HunterBuild(over, HunterPart(
                St(0.05f, down, Ease.In, Beat.Strike, least: 2),
                St(0.06f, flint, Ease.Out, Beat.Swing, least: 2),
                St(0.04f, struck, Ease.In, Beat.Strike, least: 2),
                St(0.05f, flint, Ease.Out, Beat.Swing, least: 2),
                St(0.04f, struck, Ease.In, Beat.Strike, least: 2),
                St(0.07f, With(struck, (ref Pose p) => p.Drop = 6.8f), least: 1),
                St(0.08f, back, Ease.Out, Beat.Swing, least: 4),
                St(0.05f, crouched, Ease.In, Beat.Swing, least: 2),
                St(0.16f, With(crouched, (ref Pose p) => { p.Drop = 6.4f; p.HandR.U = 11.4f; }), Ease.Out, least: 2)),
                HunterHome(rest, style, false));
        }

        // Out of the pouch in one sweep from the left hip to as far right as the arm goes, the body turning under it, and
        // the fist shut on the ends of the ropes.
        static Clip HunterScatter(Pose rest, HeroStyle style)
        {
            var wound = With(rest, (ref Pose p) =>
            {
                p.Drop = 4.6f; p.Lean = 1.6f; p.Twist = 62; p.HandR = V(-5.6f, 2.4f, 6.4f); HunterCarry(ref p, style, -4.4f, 7.4f); p.FootR = V(3.4f, 3, 0); p.FootL = V(-3.6f, -3.4f, 0);
            });
            var ahead = With(wound, (ref Pose p) => { p.Twist = 14; p.Lean = 4.4f; p.HandR = V(0.8f, 9.6f, 6.4f); p.Drop = 5; });
            var flung = With(wound, (ref Pose p) =>
            {
                p.Twist = -44; p.Lean = 2.6f; p.Drop = 4; p.HandR = V(9.6f, 1.6f, 9.4f); p.FootR = V(4.6f, 2.2f, 0); p.FootL = V(-4.4f, -2, 0); HunterCarry(ref p, style, 3.6f, 6.4f);
            });
            var shut = With(flung, (ref Pose p) => { p.HandR = V(4.8f, -1.8f, 5.4f); p.Twist = -20; p.Lean = -1; p.Drop = 6; p.Nod = 0.8f; });
            return HunterBuild(wound, HunterPart(
                St(0.04f, With(wound, (ref Pose p) => { p.Twist = 70; p.Drop = 5.4f; }), Ease.Out, Beat.Swing, least: 1),
                St(0.04f, ahead, Ease.In, Beat.Strike, least: 3),
                St(0.05f, flung, Ease.Out, Beat.Swing, least: 3),
                St(0.16f, With(flung, (ref Pose p) => { p.HandR.U = 10.2f; p.Twist = -50; }), Ease.Out, least: 2),
                St(0.06f, shut, Ease.In, Beat.Strike, least: 3),
                St(0.16f, With(shut, (ref Pose p) => { p.Drop = 6.6f; p.HandR.F = -2.6f; }), Ease.Out, least: 2)),
                HunterHome(rest, style));
        }

        // ---- What is loosed ----

        // Three off one knee, close to the floor: a bow laid flat across the body, a crossbow over the raised knee, a gun
        // and a cannon off the hip, each thrown back by what it is.
        static Clip HunterShot(Pose rest, HeroStyle style)
        {
            void Knee(ref Pose p) { p.Drop = 5.4f; p.FootL = V(-3.4f, 4.8f, 0); p.FootR = V(3.6f, -4.4f, 0); }
            Pose Aim(float yaw) => With(rest, (ref Pose p) =>
            {
                Knee(ref p);
                p.Yaw = yaw;
                switch (style)
                {
                    case HeroStyle.Gun: p.HandL = V(-1.5f, 6.8f, 6.6f); p.HandR = V(3.4f, 1.8f, 6.4f); p.Twist = -16; p.Lean = 3; p.Nod = 0.6f; p.Pitch = 0; break;
                    case HeroStyle.Cannon: p.HandL = V(-4.6f, 5.4f, 6.2f); p.HandR = V(1.4f, 1.6f, 6.4f); p.Twist = -14; p.Lean = 2.4f; p.Pitch = 4; p.Arrow = 1; p.Glow = 0.4f; break;
                    case HeroStyle.Crossbow: p.HandL = V(-0.8f, 7, 7.6f); p.HandR = V(2.4f, 2, 7.4f); p.Twist = -20; p.Lean = 2.8f; p.Nod = 0.8f; p.Pitch = 0; p.Draw = 1; p.Arrow = 1; break;
                    default: p.HandL = V(-1.6f, 7.4f, 7); p.HandR = V(3.4f, -2.2f, 7.2f); p.Twist = -58; p.Lean = 1.6f; p.Pitch = 2; p.Draw = 1; p.Arrow = 1; break;
                }
            });
            Pose Gone(Pose aim, float yaw) => With(aim, (ref Pose p) =>
            {
                p.Draw = 0; p.Arrow = 0; p.Yaw = yaw;
                switch (style)
                {
                    case HeroStyle.Gun: p.HandL.F -= 2.2f; p.HandR.F -= 2.2f; p.HandL.U += 0.8f; p.Pitch = 20; p.Lean = 0; p.Glow = 1; break;
                    case HeroStyle.Cannon: p.HandL.F -= 3; p.HandR.F -= 3; p.HandL.U += 1.4f; p.Pitch = 28; p.Lean = -2; p.Glow = 1; p.FootR.F -= 1; break;
                    case HeroStyle.Crossbow: p.HandL.F -= 1.4f; p.HandR.F -= 1.4f; p.Pitch = 14; p.Lean = 1; break;
                    default: p.HandR = V(5.6f, -5.4f, 7.6f); p.Pitch = 6; p.Lean = 0.6f; break;
                }
            });
            Pose first = Aim(0), second = Aim(9), third = Aim(-9);
            bool heavy = HunterHeavy(style);
            return HunterBuild(first, HunterPart(
                St(0.03f, With(first, (ref Pose p) => p.Drop = 5.8f), Ease.Out, Beat.Swing, least: 1),
                St(0.03f, Gone(first, 4), Ease.Out, Beat.Strike, least: 1),
                St(0.06f, second, Ease.Both, Beat.Swing, least: 3),
                St(0.03f, Gone(second, 13), Ease.Out, Beat.Strike, least: 1),
                St(0.06f, third, Ease.Both, Beat.Swing, least: 3),
                St(0.03f, With(Gone(third, -5), (ref Pose p) => { p.Lean -= 1.4f; p.Pitch += heavy ? 10 : 6; }), Ease.Out, Beat.Strike, least: 1),
                St(0.14f, With(Gone(third, -5), (ref Pose p) => { p.Drop = 4.8f; p.Glow = 0; }), Ease.Out, least: 3)),
                HunterHome(rest, style, !heavy));
        }

        // The net swung once round with the whole weight behind it, and opened by the hand that lets it go last.
        static Clip HunterNet(Pose rest, HeroStyle style)
        {
            var back = With(rest, (ref Pose p) =>
            {
                p.Pivot = -70; p.Twist = -50; p.Drop = 3.4f; p.Lean = 1; p.HandR = V(8.6f, -3.6f, 6.4f); HunterCarry(ref p, style, 2.4f, 6.6f); p.FootL = V(-4, 3.2f, 0); p.FootR = V(4, -3.4f, 0);
            });
            var hurled = With(rest, (ref Pose p) =>
            {
                p.Pivot = 14; p.Twist = 34; p.Drop = 2.6f; p.Lean = 4.6f; p.HandR = V(2, 9.6f, 11.6f); HunterCarry(ref p, style, -4.6f, 8); p.FootR = V(3.6f, 5, 0); p.FootL = V(-3.4f, -4.6f, 0.6f);
            });
            var after = With(hurled, (ref Pose p) => { p.Pivot = 46; p.Twist = 52; p.HandR = V(-4, 7, 7); p.Drop = 4.6f; p.Lean = 3.6f; p.FootL = V(-3.4f, -4.6f, 0); });
            return HunterBuild(back, HunterPart(
                St(0.03f, With(back, (ref Pose p) => { p.Pivot = -84; p.HandR.U = 5.2f; p.Drop = 4.2f; }), Ease.Out, Beat.Swing, least: 1),
                St(0.06f, hurled, Ease.In, Beat.Strike, least: 4),
                St(0.09f, With(hurled, (ref Pose p) => { p.HandR.U = 12.4f; p.Lean = 5; }), Ease.Out, least: 2),
                St(0.09f, after, Ease.Out, Beat.Swing, least: 3),
                St(0.1f, With(after, (ref Pose p) => p.Drop = 5.2f), Ease.Out, least: 1)),
                HunterHome(rest, style));
        }

        // A stake driven into the floor from over the head, and the rest of the row pulled up by the rope between them:
        // from the floor to as high as the hand goes.
        static Clip HunterFence(Pose rest, HeroStyle style)
        {
            var high = With(rest, (ref Pose p) =>
            {
                p.Drop = 0; p.Lean = -2; p.Hop = 1.6f; p.HandR = V(2.4f, 0.6f, 16.4f); p.Nod = -0.4f; HunterCarry(ref p, style, 0, 7.4f); p.FootL = V(-3.4f, 3, 0.6f); p.FootR = V(3.4f, -2.4f, 1);
            });
            var driven = With(HunterDown(rest, style, 6.4f), (ref Pose p) => { p.Hop = 0; p.FootL = V(-4.4f, -2.8f, 0); p.FootR = V(4.4f, 2.8f, 0); });
            var pulled = With(rest, (ref Pose p) =>
            {
                p.Drop = 1; p.Lean = -4; p.Nod = -1; p.Twist = -30; p.HandR = V(4, 1.4f, 15.6f); HunterCarry(ref p, style, 3, 7.4f); p.FootL = V(-4.2f, 3.6f, 0); p.FootR = V(4.2f, -3.6f, 0);
            });
            return HunterBuild(high, HunterPart(
                St(0.06f, driven, Ease.In, Beat.Strike, least: 4),
                St(0.09f, With(driven, (ref Pose p) => { p.Drop = 7.2f; p.HandR = V(3, 5.4f, 1.2f); }), Ease.Out, least: 2),
                St(0.1f, pulled, Ease.In, Beat.Swing, least: 4),
                St(0.2f, With(pulled, (ref Pose p) => { p.Lean = -4.6f; p.Drop = 1.8f; p.HandR.U = 14.8f; }), Ease.Out, least: 3)),
                HunterHome(rest, style));
        }

        // Lobbed underarm from beside the knee; then flat to the floor, a finger to the lips, while it is looked at.
        static Clip HunterDecoy(Pose rest, HeroStyle style)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.Drop = 4.4f; p.Lean = 2; p.Twist = -46; p.HandR = V(6.4f, -5, 3.4f); HunterCarry(ref p, style, 2.6f, 6.4f); p.FootL = V(-3.4f, 4, 0); p.FootR = V(3.6f, -3.6f, 0);
            });
            var lobbed = With(rest, (ref Pose p) =>
            {
                p.Drop = -0.6f; p.Lean = -1; p.Nod = -1.4f; p.Twist = 26; p.HandR = V(2.8f, 6.4f, 16.4f); HunterCarry(ref p, style, -2.4f, 7); p.FootL = V(-3.2f, 2.4f, 0); p.FootR = V(3.2f, -2.4f, 1.6f); p.Hop = 1.2f;
            });
            var hid = With(rest, (ref Pose p) =>
            {
                p.Drop = 7.4f; p.Lean = 3.4f; p.Nod = 0.6f; p.Twist = 14; p.HandR = V(1.6f, 4.6f, 6.6f); HunterCarry(ref p, style, -2, 4); p.FootL = V(-4.4f, 3, 0); p.FootR = V(4.4f, -3.6f, 0);
            });
            return HunterBuild(low, HunterPart(
                St(0.03f, With(low, (ref Pose p) => { p.HandR.F = -6; p.Drop = 5; }), Ease.Out, Beat.Swing, least: 1),
                St(0.07f, lobbed, Ease.In, Beat.Strike, least: 4),
                St(0.13f, With(lobbed, (ref Pose p) => { p.HandR.U = 17; p.Hop = 0; p.Drop = 0; }), Ease.Out, least: 2),
                St(0.1f, hid, Ease.In, Beat.Swing, least: 4),
                St(0.28f, With(hid, (ref Pose p) => { p.Drop = 7.8f; p.Head = 16; }), Ease.Both, least: 3)),
                HunterHome(rest, style, false));
        }

        // Over once with the hand open behind, over again, and up facing back at what was left lying.
        static Clip HunterTumble(Pose rest, HeroStyle style)
        {
            var landed = With(rest, (ref Pose p) =>
            {
                p.Roll = 360; p.Drop = 6.4f; p.Lean = 3.4f; p.Nod = -0.6f; p.Twist = -50; p.Head = -40; p.HandR = V(7.6f, -4, 1.4f); HunterCarry(ref p, style, 3.6f, 6.6f); p.FootL = V(-4, 4.6f, 0); p.FootR = V(4.2f, -4.4f, 0);
            });
            var drop = With(rest, (ref Pose p) =>
            {
                p.Drop = 5; p.Lean = 4; p.Twist = -30; p.HandR = V(6.4f, -4.6f, 3); HunterCarry(ref p, style, 1, 5); p.FootL = V(-3, 3.4f, 0); p.FootR = V(3, -3.6f, 0.8f);
            });
            return HunterBuild(drop, HunterPart(St(0.04f, With(drop, (ref Pose p) => { p.HandR = V(7.4f, -6, 5); p.Lean = 5; }), Ease.Out, Beat.Strike, least: 1)),
                HunterOver(rest, style), HunterPart(
                St(0.06f, landed, Ease.Out, Beat.Swing, least: 3),
                St(0.18f, With(landed, (ref Pose p) => { p.Drop = 5.8f; p.HandR.U = 0.8f; p.Head = -46; }), Ease.Out, least: 2)),
                HunterPart(St(0.18f, With(HunterEase(rest, style), (ref Pose p) => p.Roll = 360), Ease.Both, least: 5)));
        }

        // ---- What is called ----

        // The palm struck flat on the floor and kept there, listening: the head goes slowly one way, then the other; and
        // up only as far as the crouch, the fist closed.
        static Clip HunterInstinct(Pose rest, HeroStyle style)
        {
            var up = With(rest, (ref Pose p) => { p.Drop = 3.6f; p.Lean = 1; p.HandR = V(4.4f, 3.4f, 10.4f); p.Twist = -18; HunterCarry(ref p, style); p.FootL = V(-4.2f, 2.6f, 0); p.FootR = V(4.2f, -2.6f, 0); });
            var flat = With(up, (ref Pose p) => { p.Drop = 8; p.Lean = 4.8f; p.Nod = 1; p.Twist = 20; p.HandR = V(2.4f, 6.4f, 0.6f); HunterCarry(ref p, style, -2.8f, 5.6f); p.FootL = V(-4.8f, 2, 0); p.FootR = V(4.8f, -3.6f, 0); });
            var risen = With(up, (ref Pose p) => { p.Drop = 2.4f; p.Lean = 0; p.Nod = -1.2f; p.Twist = -8; p.HandR = V(4.8f, 3.4f, 8.6f); });
            return HunterBuild(up, HunterPart(
                St(0.05f, flat, Ease.In, Beat.Strike, least: 3),
                St(0.14f, With(flat, (ref Pose p) => { p.Drop = 8.4f; p.Shut = 1; p.Nod = 1.6f; }), Ease.Out, least: 1),
                St(0.14f, With(flat, (ref Pose p) => { p.Head = 38; p.Nod = -0.6f; p.Shift = -1; }), Ease.Both, least: 4),
                St(0.18f, With(flat, (ref Pose p) => { p.Head = -38; p.Nod = -0.6f; p.Shift = 1; }), Ease.Both, least: 5),
                St(0.1f, risen, Ease.Out, Beat.Swing, least: 4),
                St(0.14f, With(risen, (ref Pose p) => { p.HandR.U = 9.2f; p.Drop = 2; }), Ease.Out, least: 1)),
                HunterHome(rest, style, false));
        }

        // The field: both fists brought down on the floor with the ends of the chains in them, once more, deeper; then up
        // off it hand over hand, hauling, until they stand straight for the first time, leaning back on all of it; and
        // it gives, and they go down with it.
        static Clip HunterField(Pose rest, HeroStyle style)
        {
            var high = With(rest, (ref Pose p) =>
            {
                p.Drop = -0.6f; p.Hop = 3; p.Lean = -2.4f; p.Nod = -0.8f; p.HandR = V(3.6f, 0.4f, 17); HunterCarry(ref p, style, 0.4f, 12); p.Pitch = 50; p.FootL = V(-4, 1.6f, 1.4f); p.FootR = V(4, -1.6f, 1.4f);
            });
            var down = With(HunterDown(rest, style, 6), (ref Pose p) => { p.Hop = 0; p.Drop = 7.4f; p.FootL = V(-5, 0.6f, 0); p.FootR = V(5, -0.6f, 0); p.HandR.S = 2.4f; });
            Pose Haul(float up, bool far) => With(rest, (ref Pose p) =>
            {
                p.Drop = 6 - 5 * up; p.Lean = 2 - 6 * up; p.Nod = 0.8f - 1.6f * up; p.Twist = far ? 24 : -34; p.HandR = far ? V(1.4f, 8.2f, 5 + 4 * up) : V(4.8f, -2.4f, 7 + 4 * up);
                HunterCarry(ref p, style, far ? -2 : 3, 6.4f); p.FootL = V(-4.8f, 4, 0); p.FootR = V(4.8f, -3.6f, 0);
            });
            var held = With(Haul(1, false), (ref Pose p) => { p.HandR = V(4.6f, -3.4f, 12.4f); p.Lean = -5.4f; p.Drop = 1.8f; });
            return HunterBuild(high, HunterPart(
                St(0.07f, down, Ease.In, Beat.Strike, least: 4),
                St(0.12f, With(down, (ref Pose p) => p.Drop = 8), Ease.Out, least: 2),
                St(0.12f, Haul(0, true), Ease.Both, Beat.Swing, least: 3),
                St(0.12f, Haul(0.3f, false), Ease.In, Beat.Swing, least: 4),
                St(0.1f, Haul(0.5f, true), Ease.Both, Beat.Swing, least: 3),
                St(0.12f, Haul(0.8f, false), Ease.In, Beat.Swing, least: 4),
                St(0.1f, Haul(1, true), Ease.Both, Beat.Swing, least: 3),
                St(0.12f, held, Ease.In, Beat.Swing, least: 4),
                St(0.2f, With(held, (ref Pose p) => { p.Drop = 2.6f; p.Lean = -6; }), Ease.Out, least: 3),
                St(0.06f, With(down, (ref Pose p) => { p.HandR = V(4.4f, 3, 1); p.Twist = -10; }), Ease.In, Beat.Strike, least: 4),
                St(0.26f, With(down, (ref Pose p) => { p.HandR = V(4.4f, 3, 0.7f); p.Twist = -10; p.Drop = 7.8f; p.Nod = 0.4f; }), Ease.Out, least: 3)),
                HunterHome(rest, style, false, 1.4f));
        }

        // The drive: the horn. They straighten, the head goes back, and it is blown twice, the second longer; the arm goes
        // out over the ground and round, bringing everything in; and the fist comes down as the jaws shut (1.5 s in).
        static Clip HunterDrive(Pose rest, HeroStyle style)
        {
            var raised = With(rest, (ref Pose p) =>
            {
                p.Drop = 1.4f; p.Lean = 1; p.Twist = 10; p.HandR = V(3.4f, 5, 9); HunterCarry(ref p, style, -1, 5.4f); p.FootL = V(-3.8f, 2.6f, 0); p.FootR = V(3.8f, -2.4f, 0);
            });
            var blown = With(raised, (ref Pose p) => { p.Drop = -0.6f; p.Lean = -2.6f; p.Nod = -2; p.HandR = V(1, 5, 14.6f); p.Twist = 22; });
            var long_ = With(blown, (ref Pose p) => { p.Lean = -4.4f; p.Nod = -2.6f; p.HandR = V(0.6f, 4.6f, 16.4f); p.Drop = 0.6f; });
            var called = With(rest, (ref Pose p) =>
            {
                p.Drop = 2; p.Lean = 3.4f; p.Twist = 44; p.HandR = V(-2.4f, 9, 11); HunterCarry(ref p, style, -4, 7); p.FootR = V(4.2f, 3.6f, 0); p.FootL = V(-4, -3.6f, 0);
            });
            var wide = With(called, (ref Pose p) => { p.Twist = -46; p.HandR = V(9.6f, 0.6f, 11.4f); p.Lean = 0.6f; HunterCarry(ref p, style, 3.4f, 7); });
            var over = With(wide, (ref Pose p) => { p.Twist = -20; p.HandR = V(4.6f, -2, 16.4f); p.Lean = -4; p.Drop = 0; p.Nod = -0.6f; });
            var shut = With(HunterDown(rest, style, 7.4f), (ref Pose p) => { p.Drop = 7.6f; p.FootR = V(4.4f, 3.4f, 0); p.FootL = V(-4.4f, -4.4f, 0); });
            return HunterBuild(raised, HunterPart(
                St(0.06f, blown, Ease.Out, Beat.Strike, least: 4),
                St(0.18f, With(blown, (ref Pose p) => { p.Lean = -3.2f; p.Nod = -2.4f; }), Ease.Out, least: 2),
                St(0.07f, With(blown, (ref Pose p) => { p.Drop = 2.2f; p.Lean = 0.4f; p.Nod = -0.4f; p.HandR.U = 12; }), Ease.Both, Beat.Swing, least: 2),
                St(0.08f, long_, Ease.Out, Beat.Swing, least: 3),
                St(0.36f, With(long_, (ref Pose p) => { p.Lean = -5; p.Drop = 1; }), Ease.Out, least: 4),
                St(0.12f, called, Ease.In, Beat.Swing, least: 5),
                St(0.18f, wide, Ease.Both, Beat.Swing, least: 5),
                St(0.14f, over, Ease.Out, Beat.Swing, least: 4),
                St(0.21f, With(over, (ref Pose p) => { p.Drop = 1; p.Lean = -5; p.HandR.U = 17; }), Ease.Out, least: 3),
                St(0.06f, shut, Ease.In, Beat.Strike, least: 4),
                St(0.34f, With(shut, (ref Pose p) => { p.Drop = 8; p.HandR.U = 0.6f; }), Ease.Out, least: 3)),
                HunterHome(rest, style, false, 1.4f));
        }

        // ---- What they wear ----

        static readonly Rgba HunterBootFar = new Rgba(104, 72, 58), HunterBootNear = new Rgba(150, 104, 74), HunterBootToe = new Rgba(178, 126, 88);
        static readonly Rgba HunterFur = new Rgba(126, 92, 62), HunterFurLight = new Rgba(182, 146, 104), HunterFurDark = new Rgba(76, 54, 42),
            HunterRope = new Rgba(222, 192, 132), HunterRopeDark = new Rgba(150, 112, 64), HunterIron = new Rgba(168, 180, 200), HunterIronLight = new Rgba(226, 234, 244), HunterIronDark = new Rgba(74, 82, 100),
            HunterBag = new Rgba(116, 74, 44), HunterBagLight = new Rgba(164, 112, 68), HunterEar = new Rgba(196, 122, 96);

        // The beast's head worn over the crown, from two rows above the hero's own: from before, turned half, from the
        // side, half from behind, from behind.
        static readonly string[][] HunterCap =
        {
            new[] { ".MM......MM.", ".MPM.LL.MPM.", ".MMMLLLLMMM.", "MMLLLMMLLLMM", "MLLMDMMDMLLM", "MMD.DLLD.DMM", ".D...DD...D." },
            new[] { ".MM.....MM..", ".MPM.LL.MPM.", ".MMMLLLLMMM.", "MMMLLLMMLLMM", "MMLLLMDMMDLM", "DMML.DDLLD.M", ".DM....DD..." },
            new[] { "...MM.......", "...MPM.LL...", "..MMMMLLLM..", ".MMLLLLLLLM.", ".MLLMMLLDMLM", ".MMLMD.DDMMD", ".DMMD....DD.", "..DM........" },
            new[] { ".MM.....MM..", ".MDM.LL.MDM.", ".MMMLLLLMMM.", "MMMLLLLLLMMM", "MMLLMLLLMLMM", "DMMLLLMLLMMD", ".DMMMLLMMMD.", "..DMMMMMMD..", "...DMMMD...." },
            new[] { ".MM......MM.", ".MDM.LL.MDM.", ".MMMLLLLMMM.", "MMLLLLLLLLMM", "MMLLMLLMLLMM", "DMMLLLLLLMMD", ".DMMLMMLMMD.", "..DMMLLMMD..", "...DMMMMD...", "....DMMD...." }
        };

        // A pelt round the shoulders, wider than they are; an iron trap and a coil of rope slung on the back; the pouch at
        // the right hip.
        static partial void HunterWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            float wide = 2 * ShoulderWide;
            float rx = (rig.ShoulderR.X - rig.ShoulderL.X) / wide, ry = (rig.ShoulderR.Depth - rig.ShoulderL.Depth) / wide;
            float fx = -ry, fy = rx;
            float mx = (rig.ShoulderR.X + rig.ShoulderL.X) / 2, my = (rig.ShoulderR.Y + rig.ShoulderL.Y) / 2, md = (rig.ShoulderR.Depth + rig.ShoulderL.Depth) / 2;
            (float X, float Y) At(float side, float down, float behind)
            {
                float gx = rx * side - fx * behind, gy = ry * side - fy * behind;
                return (mx + gx, my + down - gy * BodyDepth);
            }

            // The trap on the back: a round of hide with a hoop of iron about it, the teeth turned in, the rope coiled over.
            var iron = new PixelImage(Size, Size);
            var hub = At(0.2f, 3.6f, 3.4f);
            // Low as they go, what hangs on them stays at the hip: the two boots are to be seen.
            hub.Y = MathF.Min(hub.Y, rig.HipY - (rig.HeadLook == Look.Side ? 3 : 1));
            float across = MathF.Max(0.36f, MathF.Abs(rx));
            for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float d = MathF.Sqrt(x * x / (across * across) + y * y);
                    if (d > 4.3f) continue;
                    Dot(iron, hub.X + x, hub.Y + y, d > 3.1f ? y < 0 ? HunterIron : HunterIronDark : ((x + y) & 1) == 0 && d > 2 ? HunterIronLight : d < 1.3f ? HunterRope : HunterBag);
                }
            // From the side the bow carried behind lies over it, or its bright end is lost among the teeth.
            float under = md - fy * 6 + 2.4f;
            if (rig.HeadLook == Look.Side && !HunterHeavy(gear.Style)) under = MathF.Max(under, rig.WeaponDepth + 0.5f);
            layers.Add((under, 0, iron));

            // The pelt round the shoulders, wider than they are: a pale ruff over dark, its ends hanging on the breast.
            var fur = new PixelImage(Size, Size);
            for (int i = -5; i <= 5; i++)
            {
                float side = i * 1.16f, drop = MathF.Abs(i) * 0.3f;
                var back = At(side, drop + 0.8f, 1.2f);
                Line(fur, back.X, back.Y, back.X, back.Y + 1.2f, 0.6f, HunterFurDark);
                var front = At(side, drop + 0.5f + (MathF.Abs(i) == 2 ? 1.6f : 0), -1);
                Line(fur, front.X, front.Y, front.X, front.Y + 0.4f, 0.6f, HunterFur);
                if (MathF.Abs(i) == 2) Dot(fur, front.X, front.Y + 1.4f, HunterFurDark);
            }
            for (int i = -5; i <= 5; i++)
            {
                var top = At(i * 1.16f, MathF.Abs(i) * 0.3f - 0.4f, 0);
                Dot(fur, top.X, top.Y, HunterFurLight);
                if ((i & 1) != 0) Dot(fur, top.X, top.Y + 1, HunterFurLight);
            }
            layers.Add((md - 1.6f - 6 * MathF.Max(0, fy), 0, fur));

            // The head of the same beast drawn over the crown, ears up, the brow and the hair at the sides left bare.
            var cap = new PixelImage(Size, Size);
            string[] rows = HunterCap[(int)(rig.HeadLook == Look.Down ? 0 : rig.HeadLook == Look.DownSide ? 1 : rig.HeadLook == Look.Side ? 2 : rig.HeadLook == Look.UpSide ? 3 : 4)];
            int left = HeadX + rig.HeadDx + (rig.HeadLook == Look.Side ? rig.HeadFlip ? 1 : -1 : 0), over = HeadY + rig.HeadDy - 2;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 12; x++)
                {
                    char ch = rows[y][rig.HeadFlip ? 11 - x : x];
                    if (ch != '.' && cap.Inside(left + x, over + y)) cap[left + x, over + y] = ch == 'L' ? HunterFurLight : ch == 'M' ? HunterFur : ch == 'P' ? HunterEar : HunterFurDark;
                }
            layers.Add((-40, 0, cap));

            // The pouch, with the ends of iron looking out of it, and its strap.
            var bag = new PixelImage(Size, Size);
            var hip = At(3.9f, 7.4f, 0.4f);
            hip.Y = MathF.Min(hip.Y, rig.HipY - 0.6f);
            Line(bag, hip.X - 0.6f, hip.Y, hip.X + 0.6f, hip.Y, 1.3f, HunterBag);
            Thin(bag, hip.X - 1.2f, hip.Y - 1, hip.X + 1.2f, hip.Y - 1, HunterBagLight);
            Dot(bag, hip.X - 0.8f, hip.Y - 2, HunterIronLight);
            Dot(bag, hip.X + 0.8f, hip.Y - 2, HunterIron);
            Dot(bag, hip.X, hip.Y, HunterRope);
            layers.Add((rig.ShoulderR.Depth - fy * 0.5f - 2, 0, bag));

            // Seen from the side the two boots are one lump: the far one a tone darker, and the toe of the one ahead further out.
            if (rig.Toe != 0)
            {
                var boots = new PixelImage(Size, Size);
                var (far, near) = rig.FootR.Depth > rig.FootL.Depth ? (rig.FootR, rig.FootL) : (rig.FootL, rig.FootR);
                int farX = Round(far.X), farY = Round(far.Y) - 1, nearX = Round(near.X), nearY = Round(near.Y) - 1;
                if (farX != nearX || farY != nearY)
                    for (int x = farX - 1; x <= farX; x++)
                        if ((farY != nearY || x < nearX - 1 || x > nearX) && boots.Inside(x, farY)) boots[x, farY] = HunterBootFar;
                for (int x = nearX - 1; x <= nearX; x++)
                    if (boots.Inside(x, nearY)) boots[x, nearY] = HunterBootNear;
                bool farAhead = (farX - nearX) * rig.Toe > 0;
                int toeX = (farAhead ? farX : nearX) + (rig.Toe > 0 ? 1 : -2), toeY = farAhead ? farY : nearY;
                if (Math.Abs(farX - nearX) >= 2 && boots.Inside(toeX, toeY)) boots[toeX, toeY] = farAhead ? HunterBootFar : HunterBootToe;
                layers.Add((Behind, -1, boots));
            }

            // Drawing: the elbow out behind the back, in hide, so the pull is seen; and one bright feather on the arrow.
            if (gear.Kind != HeroWeapon.Bow || HunterHeavy(gear.Style) || pose.Empty > 0.5f) return;
            bool bow = gear.Style == HeroStyle.Bow;
            if (bow && pose.Draw > 0.35f && MathF.Abs(fx) > 0.5f)
            {
                var sleeve = new PixelImage(Size, Size);
                float ex = rig.ShoulderR.X - MathF.Sign(rig.WayX) * (2.4f + 2 * pose.Draw), ey = rig.ShoulderR.Y - 0.4f;
                Thin(sleeve, rig.ShoulderR.X, rig.ShoulderR.Y, ex, ey, HunterFur);
                Dot(sleeve, ex, ey, HunterFurLight);
                Dot(sleeve, ex, ey + 1, HunterFurDark);
                layers.Add((-30, 1, sleeve));
            }
            if (pose.Arrow > 0.5f)
            {
                var feather = new PixelImage(Size, Size);
                float tail = (bow ? 1.4f : 1.2f) * GearScale * rig.Reach, baseX = bow ? rig.NockX : rig.Grip.X, baseY = bow ? rig.NockY : rig.Grip.Y;
                Dot(feather, baseX + rig.WayX * tail + rig.WayY * 0.9f, baseY + rig.WayY * tail - rig.WayX * 0.9f, White);
                layers.Add((bow ? MathF.Min(rig.WeaponDepth, rig.HandR.Depth) : rig.WeaponDepth, 2, feather));
            }
        }
    }
}
