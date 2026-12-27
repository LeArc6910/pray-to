using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The storm caller's motions (Docs/PlayerMotion.md 4). The staff is a conductor: it is whipped, driven, spun and
    // held up to be struck, and the arm strikes down with the bolt. Nothing flows. The body is thrown into a pose and
    // then jolts in it, once or twice and never evenly, as the current goes through.
    static partial class HeroArt
    {
        static partial void StormCallerClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // Written for a staff's hold: with a blade in hand the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Staff) return;
            switch (what)
            {
                case OwnHurt: clip = StormCallerHurt(rest); break;
                case "chain_lightning": clip = StormCallerChain(rest); break;
                case "static_charge": clip = StormCallerCharge(rest); break;
                case "lightning_leap": clip = StormCallerLeap(rest); break;
                case "thunderclap": clip = StormCallerClap(rest); break;
                case "overload": clip = StormCallerOverload(rest); break;
                case "ball_lightning": clip = StormCallerBall(rest); break;
                case "storm_mantle": clip = StormCallerMantle(rest); break;
                case "current_chain": clip = StormCallerBind(rest); break;
                case "lightning_rod": clip = StormCallerRod(rest); break;
                case "static_field": clip = StormCallerField(rest); break;
                case "thunderfall": clip = StormCallerFall(rest); break;
                case "thunder_god": clip = StormCallerGod(rest); break;
                case "thunder_storm": clip = StormCallerStorm(rest); break;
            }
        }

        internal enum StormCallerHold { Left, Right, Both, Stone }

        // Where a pose holds its lightning, in pixels from the feet (up is up): what the effects are drawn from
        // (SkillFx.New.StormCaller.cs), so a bolt leaves the staff whichever way the caster faces.
        internal static (float X, float Y) StormCallerAt(string pose, float dir, StormCallerHold hold)
        {
            var (look, flip) = WayOf(dir / Deg);
            var j = Solve(look, StormCallerPose(pose, RestOf(HeroWeapon.Staff)), HeroWeapon.Staff).Joints;
            var (x, y) = hold switch
            {
                StormCallerHold.Left => (j.LeftX, j.LeftY),
                StormCallerHold.Right => (j.RightX, j.RightY),
                StormCallerHold.Stone => (j.TipX, j.TipY),
                _ => ((j.LeftX + j.RightX) / 2, (j.LeftY + j.RightY) / 2),
            };
            return ((flip ? -1 : 1) * (x - FeetX), FeetY - y);
        }

        static Pose StormCallerPose(string pose, Pose rest)
        {
            switch (pose)
            {
                // The staff laid back over the shoulder like a whip, the left hand out measuring the way.
                case "chain_back":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -30; p.Lean = -2.5f; p.Drop = 1.5f; p.Glow = 1;
                        p.HandR = V(6, -2, 14.5f); p.Yaw = 0; p.Pitch = 134; p.HandL = V(-4, 7.5f, 9.5f);
                        p.FootR = V(3, -4.5f, 0); p.FootL = V(-3, 3.5f, 0);
                    });
                // Cracked: the stone out ahead at the end of the arm, the left arm flung behind.
                case "chain":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 32; p.Lean = 4.5f; p.Drop = 3.2f; p.Glow = 1;
                        p.HandR = V(2.5f, 8.5f, 9.5f); p.Yaw = 0; p.Pitch = 12; p.HandL = V(-8, -5, 8);
                        p.FootR = V(3, 7, 0); p.FootL = V(-3, -5, 0);
                    });
                // Shut up small round the staff, everything drawn in.
                case "charge":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -6; p.Lean = 1.5f; p.Drop = 4.2f; p.Nod = 2; p.Shut = 1; p.Glow = 1;
                        p.HandR = V(1.8f, 5.5f, 7.5f); p.Yaw = 0; p.Pitch = 88; p.HandL = V(-1.8f, 5.5f, 11);
                        p.FootR = V(2.2f, 0.5f, 0); p.FootL = V(-2.2f, -0.5f, 0);
                    });
                // The left hand run up the staff to its stone, and off it, the body drawn up on its toes.
                case "charge_up":
                    return With(StormCallerPose("charge", rest), (ref Pose p) =>
                    {
                        p.Drop = -0.6f; p.Hop = 1.2f; p.Lean = -1; p.Nod = -0.6f; p.Shut = 0; p.Twist = 8;
                        p.HandR = V(2.8f, 5, 9); p.HandL = V(-3.5f, 4, 16.5f);
                    });
                // Where a bolt comes out of the ground: one knee down, the palm on the floor, the staff thrown back.
                case "leap":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -26; p.Lean = 5.5f; p.Drop = 7; p.Nod = 1.5f; p.Glow = 0.6f;
                        p.HandL = V(-2, 7.5f, 1.5f); p.HandR = V(8.5f, -4, 11); p.Yaw = -140; p.Pitch = 34;
                        p.FootL = V(-3.5f, 4.5f, 0); p.FootR = V(3.5f, -7, 0);
                    });
                // Still coming down onto it.
                case "leap_high":
                    return With(StormCallerPose("leap", rest), (ref Pose p) =>
                    {
                        p.Hop = 6; p.Drop = 3; p.Lean = 2.5f; p.HandL = V(-5, 6, 9); p.HandR = V(8, -3, 14);
                        p.FootL = V(-3, 2, 2.5f); p.FootR = V(3, -4, 2);
                    });
                // Arms thrown apart as far as they go, the chest open.
                case "clap_wide":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Lean = -3; p.Drop = 0.4f; p.Hop = 1; p.Nod = -1; p.Glow = 0.5f;
                        p.HandR = V(9.5f, -1, 12.5f); p.Yaw = -86; p.Pitch = 60; p.HandL = V(-9.5f, -1, 12.5f);
                        p.FootR = V(4, 0.5f, 0); p.FootL = V(-4, -0.5f, 0);
                    });
                // Shut on the staff, bowed over the noise.
                case "clap":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Lean = 3.8f; p.Drop = 4.6f; p.Nod = 1.8f; p.Shut = 1; p.Glow = 1;
                        p.HandR = V(1.2f, 8, 8.5f); p.Yaw = 0; p.Pitch = 84; p.HandL = V(-1.2f, 8, 8.5f);
                        p.FootR = V(4.5f, 1, 0); p.FootL = V(-4.5f, 0, 0);
                    });
                // The left hand up on a lever that is not there.
                case "overload_high":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -14; p.Shift = -0.6f; p.Lean = 0.6f; p.Hop = 1.4f; p.Drop = -0.6f; p.Glow = 0.6f; p.Nod = -1;
                        p.HandL = V(-8, 2, 16.5f); p.HandR = V(7.5f, 1, 7);
                        p.FootR = V(3.5f, 0, 0); p.FootL = V(-3, 1.5f, 0);
                    });
                // Hauled down shut to the hip, and everything that holds a charge goes off.
                case "overload":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 30; p.Shift = -1.2f; p.Lean = 1.5f; p.Drop = 5; p.Nod = 0.8f; p.Glow = 1;
                        p.HandL = V(-7, -1.5f, 5.5f); p.HandR = V(8.5f, 3.5f, 10.5f); p.Yaw = -70; p.Pitch = 84;
                        p.FootR = V(5, 2, 0); p.FootL = V(-5, -1.5f, 0);
                    });
                // The ball between the palm and the stone, held at the hip.
                case "ball_hold":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -36; p.Lean = -0.5f; p.Drop = 3.6f; p.Nod = 0.8f; p.Glow = 1;
                        p.HandR = V(7.5f, -2.5f, 11); p.Yaw = 30; p.Pitch = -24; p.HandL = V(4.5f, 3.5f, 4.5f);
                        p.FootR = V(3.5f, -3.5f, 0); p.FootL = V(-3, 3, 0);
                    });
                // Pushed off, heavy: both arms straight behind it.
                case "ball":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 0; p.Lean = 5.2f; p.Drop = 4.2f; p.Glow = 1;
                        p.HandR = V(4.5f, 9, 10); p.Yaw = 58; p.Pitch = 34; p.HandL = V(-4, 9, 7.5f);
                        p.FootR = V(3.5f, -5.5f, 0); p.FootL = V(-3.5f, 6, 0);
                    });
                // Under the staff as it goes round overhead, the left arm out for balance.
                case "mantle":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Lean = -0.6f; p.Drop = 2.8f; p.Nod = -0.8f; p.Glow = 1;
                        p.HandR = V(3.5f, 2.5f, 17.5f); p.Yaw = 180; p.Pitch = 6; p.HandL = V(-8.5f, 1.5f, 8);
                        p.FootR = V(4.5f, 1.5f, 0); p.FootL = V(-4.5f, -1, 0);
                    });
                // And brought round shut under the arm.
                case "mantle_shut":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 26; p.Lean = 1; p.Drop = 4; p.Nod = 0.8f; p.Glow = 1;
                        p.HandR = V(6.5f, 4.5f, 8.5f); p.Yaw = -150; p.Pitch = 10; p.HandL = V(-1.5f, 7, 13);
                        p.FootR = V(4.5f, 3, 0); p.FootL = V(-4, -3, 0);
                    });
                // The line cast: the staff out low over the front knee.
                case "bind_cast":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 18; p.Lean = 4.8f; p.Drop = 4.4f; p.Glow = 1; p.Both = 1;
                        p.HandR = V(2.5f, 8.5f, 7); p.Yaw = 0; p.Pitch = 4; p.HandL = V(-1, 5, 6);
                        p.FootR = V(3, 6, 0); p.FootL = V(-3, -4.5f, 0);
                    });
                // Caught, and heaved on: hung back off it with the heels dug in.
                case "bind":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -24; p.Lean = -5; p.Drop = 5; p.Nod = 0.5f; p.Glow = 1; p.Both = 1;
                        p.HandR = V(5.5f, 1, 9.5f); p.Yaw = 8; p.Pitch = 30; p.HandL = V(1, 4.5f, 10.5f);
                        p.FootR = V(3.5f, 4.5f, 0); p.FootL = V(-3.5f, 6.5f, 0);
                    });
                // The staff turned over in the hand, stone down, like a spear to be planted.
                case "rod_high":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -28; p.Lean = -2; p.Hop = 2.4f; p.Drop = -0.4f; p.Glow = 1;
                        p.HandR = V(6.5f, 0, 17); p.Yaw = 0; p.Pitch = -40; p.HandL = V(-5, 7, 12);
                        p.FootR = V(3, -4, 0); p.FootL = V(-3, 2.5f, 1);
                    });
                // Planted a long step ahead, the whole body down behind it.
                case "rod":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 22; p.Lean = 5; p.Drop = 5.8f; p.Nod = 1; p.Glow = 1;
                        p.HandR = V(3, 8.5f, 8.5f); p.Yaw = 0; p.Pitch = -58; p.HandL = V(-7.5f, -3, 9);
                        p.FootR = V(3.2f, 7.5f, 0); p.FootL = V(-3.2f, -6, 0);
                    });
                // Left to stand, and the sky shown where it is.
                case "rod_call":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -22; p.Lean = -2.2f; p.Drop = 1.6f; p.Nod = -1.2f; p.Glow = 1;
                        p.HandR = V(6.5f, 4, 9); p.Yaw = -20; p.Pitch = 78; p.HandL = V(-8, 2, 16.5f);
                        p.FootR = V(3.2f, 3.5f, 0); p.FootL = V(-3.2f, -3, 0);
                    });
                // Drawn together low before the field lets go of the ground.
                case "field_low":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Lean = 3.2f; p.Drop = 6; p.Nod = 1.8f; p.Glow = 0.6f;
                        p.HandR = V(5, 4, 5); p.Yaw = -70; p.Pitch = 70; p.HandL = V(-4, 5, 4);
                        p.FootR = V(3.5f, 1, 0); p.FootL = V(-3.5f, -1, 0);
                    });
                // Off the floor: hung in it with the palms down and the toes trailing.
                case "field":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Lean = -1.8f; p.Hop = 5.5f; p.Drop = -0.4f; p.Nod = -1; p.Glow = 1;
                        p.HandR = V(9, 0.5f, 7); p.Yaw = -84; p.Pitch = 44; p.HandL = V(-9, 0.5f, 6.5f);
                        p.FootR = V(2.2f, -2, -0.6f); p.FootL = V(-2.2f, -0.5f, 0.8f);
                    });
                // Beating the sky's time: the left arm up, then down, and the staff up as it falls.
                case "fall_left":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -24; p.Shift = -1; p.Lean = 3; p.Drop = 4.8f; p.Nod = 0.8f; p.Glow = 1;
                        p.HandL = V(-5, 8, 4.5f); p.HandR = V(7, 0, 15); p.Yaw = -40; p.Pitch = 72;
                        p.FootL = V(-4, 5, 0); p.FootR = V(4, -4, 0);
                    });
                case "fall_up":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 14; p.Lean = -1.6f; p.Drop = 0.4f; p.Hop = 1; p.Nod = -1; p.Glow = 1;
                        p.HandL = V(-8.5f, 2, 16); p.HandR = V(7, 2.5f, 9); p.Yaw = -50; p.Pitch = 60;
                        p.FootL = V(-3.8f, 3, 0); p.FootR = V(3.8f, -2.5f, 0);
                    });
                case "fall_right":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 24; p.Shift = 1; p.Lean = 3; p.Drop = 4.8f; p.Nod = 0.8f; p.Glow = 1;
                        p.HandR = V(5, 8, 8); p.Yaw = 0; p.Pitch = 2; p.HandL = V(-8.8f, 0, 15);
                        p.FootL = V(-4, 2, 0); p.FootR = V(4, 3, 0);
                    });
                // The god of the drums: one arm over the head and one across low, one knee up, the other bent under it.
                case "god":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 16; p.Shift = 1; p.Lean = -1.2f; p.Drop = 3; p.Nod = -0.8f; p.Glow = 1;
                        p.HandR = V(7.5f, 2, 16.5f); p.Yaw = 60; p.Pitch = 26; p.HandL = V(-9, 2.5f, 7);
                        p.FootR = V(4.5f, 0, 0); p.FootL = V(-4.5f, 3, 5);
                    });
                // The foot stamped and the arms changed over: both drums at once.
                case "god_stamp":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -20; p.Shift = -1.2f; p.Lean = 2.4f; p.Drop = 6; p.Nod = 0.6f; p.Glow = 1;
                        p.HandR = V(9, 3.5f, 6.5f); p.Yaw = -58; p.Pitch = 6; p.HandL = V(-8.8f, 1.5f, 15.5f);
                        p.FootR = V(6, -0.5f, 0); p.FootL = V(-6, 1, 0);
                    });
                // Everything gathered in low before it.
                case "god_low":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Lean = 2.5f; p.Drop = 5.5f; p.Nod = 1.8f; p.Shut = 1; p.Glow = 0.4f;
                        p.HandR = V(4.5f, 5, 7); p.Yaw = 50; p.Pitch = 26; p.HandL = V(-4.5f, 5, 7);
                        p.FootR = V(5, 0, 0); p.FootL = V(-5, 0.5f, 0);
                    });
                // The staff straight up in one hand at the end of the arm: struck.
                case "storm":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 12; p.Lean = -2.6f; p.Hop = 1.6f; p.Drop = -1; p.Nod = -1.8f; p.Glow = 1;
                        p.HandR = V(4, 2, 17.5f); p.Yaw = -10; p.Pitch = 86; p.HandL = V(-7, -3.5f, 6);
                        p.FootR = V(2.8f, 1, 0); p.FootL = V(-2.8f, -1.5f, 0);
                    });
                case "storm_low":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -20; p.Lean = 2.5f; p.Drop = 5; p.Nod = 1; p.Glow = 0.5f;
                        p.HandR = V(6, 3, 10); p.Yaw = -30; p.Pitch = 74; p.HandL = V(-5, 4, 6);
                        p.FootR = V(3.5f, -2, 0); p.FootL = V(-3.5f, 2, 0);
                    });
                // Hauled down across the body, the whole sky with it.
                case "storm_down":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 34; p.Lean = 5.5f; p.Drop = 6.4f; p.Nod = 1.2f; p.Glow = 1;
                        p.HandR = V(0.5f, 8.5f, 6); p.Yaw = 34; p.Pitch = -14; p.HandL = V(-8.5f, -3, 10);
                        p.FootR = V(4, 6.5f, 0); p.FootL = V(-4, -5.5f, 0);
                    });
            }
            throw new ArgumentException(pose);
        }

        // The current going through a held pose: a small jerk out of it and back, the second one smaller.
        static Pose StormCallerJolt(Pose p, float much) => With(p, (ref Pose q) =>
        {
            q.Hop += 0.9f * Math.Max(0, much); q.Drop -= 0.7f * much; q.Shift += 0.9f * much; q.Lean -= 1.1f * much; q.Nod -= 0.8f * much;
            q.HandL.U += 1.4f * much; q.HandR.U += 1.1f * much; q.HandL.S -= 0.7f * much; q.HandR.S += 0.7f * much;
        });

        static Clip StormCallerHurt(Pose rest)
        {
            // Jarred stiff, twice, as if it were their own current.
            var hit = With(rest, (ref Pose p) =>
            {
                p.Lean = -3; p.Drop = 0.6f; p.Nod = -1; p.Shut = 1; p.Twist = 12;
                p.HandL = V(-7, 1, 11); p.HandR = V(8, 0.5f, 9); p.Pitch = 68;
                p.FootR = V(3, -2, 0); p.FootL = V(-3, 1.5f, 0);
            });
            return Build(rest,
                St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                St(0.03f, StormCallerJolt(hit, -0.8f), least: 1),
                St(0.04f, StormCallerJolt(hit, 0.6f), least: 1),
                St(0.14f, rest, Ease.Both, least: 5));
        }

        static Clip StormCallerChain(Pose rest)
        {
            var cracked = StormCallerPose("chain", rest);
            return Build(StormCallerPose("chain_back", rest),
                St(0.06f, cracked, Ease.In, Beat.Strike, least: 3),
                // The whip's end kicks back up the arm.
                St(0.04f, With(cracked, (ref Pose p) => { p.HandR = V(3.2f, 7, 11.5f); p.Pitch = 27; p.Lean = 3; p.Drop = 2.4f; }), Ease.Out, least: 2),
                St(0.11f, With(cracked, (ref Pose p) => { p.HandR = V(2.8f, 8, 9); p.Pitch = 9; p.Lean = 4; }), Ease.Both, least: 3),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip StormCallerCharge(Pose rest)
        {
            var up = StormCallerPose("charge_up", rest);
            return Build(StormCallerPose("charge", rest),
                St(0.03f, StormCallerJolt(StormCallerPose("charge", rest), -0.5f), least: 1),
                St(0.06f, up, Ease.Out, Beat.Strike, least: 3),
                St(0.04f, StormCallerJolt(up, -0.9f), least: 1),
                St(0.04f, StormCallerJolt(up, 0.5f), least: 1),
                St(0.1f, With(up, (ref Pose p) => { p.Hop = 0; p.Drop = 0; p.HandL = V(-4.5f, 4, 15); }), Ease.Out, least: 3),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip StormCallerLeap(Pose rest)
        {
            var down = StormCallerPose("leap", rest);
            return Build(StormCallerPose("leap_high", rest),
                St(0.05f, down, Ease.In, Beat.Strike, least: 3),
                St(0.04f, StormCallerJolt(down, 0.7f), least: 1),
                St(0.1f, With(down, (ref Pose p) => { p.Drop = 7.3f; p.Nod = 2; }), Ease.Out, least: 3),
                St(0.08f, With(Upright(rest, down), (ref Pose p) => { p.Drop = 2.4f; p.Lean = 2; p.HandL = V(-5.5f, 3.5f, 6); p.FootL = V(-3, 3, 0); p.FootR = V(3, -3.5f, 0); }), Ease.Both, Beat.Swing, least: 4),
                St(0.13f, rest, Ease.Out, Beat.Swing, least: 4));
        }

        static Clip StormCallerClap(Pose rest)
        {
            var shut = StormCallerPose("clap", rest);
            return Build(StormCallerPose("clap_wide", rest),
                St(0.02f, With(StormCallerPose("clap_wide", rest), (ref Pose p) => { p.Hop = 1.8f; p.Lean = -3.5f; }), least: 1),
                St(0.06f, shut, Ease.In, Beat.Strike, least: 3),
                // Thrown apart again by what they made.
                St(0.07f, With(shut, (ref Pose p) => { p.HandL = V(-7.5f, 5, 9.5f); p.HandR = V(7.5f, 5, 9.5f); p.Yaw = -40; p.Pitch = 70; p.Lean = 0; p.Drop = 3; p.Nod = 0; p.Shut = 0; }), Ease.Out, Beat.Swing, least: 3),
                St(0.14f, With(shut, (ref Pose p) => { p.HandL = V(-8.2f, 4, 8.5f); p.HandR = V(8.2f, 4, 8.5f); p.Yaw = -46; p.Pitch = 72; p.Lean = 0.6f; p.Drop = 3.4f; p.Nod = 0.4f; p.Shut = 0; }), Ease.Out, least: 4),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip StormCallerOverload(Pose rest)
        {
            var hauled = StormCallerPose("overload", rest);
            return Build(StormCallerPose("overload_high", rest),
                St(0.07f, hauled, Ease.In, Beat.Strike, least: 4),
                St(0.05f, StormCallerJolt(hauled, 0.8f), least: 2),
                St(0.04f, StormCallerJolt(hauled, -0.4f), least: 1),
                St(0.14f, With(hauled, (ref Pose p) => { p.Drop = 5.3f; p.HandL = V(-7.2f, -2.2f, 6); }), Ease.Out, least: 4),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip StormCallerBall(Pose rest)
        {
            var pushed = StormCallerPose("ball", rest);
            return Build(StormCallerPose("ball_hold", rest),
                St(0.09f, pushed, Ease.In, Beat.Strike, least: 4),
                // It is slow, and the arms go after it.
                St(0.22f, With(pushed, (ref Pose p) => { p.HandL = V(-4.8f, 10.5f, 8.5f); p.HandR = V(5.2f, 10.3f, 10.8f); p.Lean = 6; p.Drop = 4.8f; }), Ease.Out, least: 6),
                St(0.24f, rest, Ease.Both, Beat.Swing, least: 8));
        }

        static Clip StormCallerMantle(Pose rest)
        {
            var over = StormCallerPose("mantle", rest);
            Pose At(float yaw, float drop, float side) => With(over, (ref Pose p) => { p.Yaw = yaw; p.Drop = drop; p.Shift = side; p.HandR.S = 3.5f + side; });
            return Build(At(120, 2, 0),
                St(0.08f, At(0, 3, 0.6f), Ease.In, Beat.Strike, least: 4),
                St(0.08f, At(-120, 3.4f, 0), Ease.Even, Beat.Swing, least: 4),
                St(0.09f, At(-240, 3, -0.6f), Ease.Even, Beat.Swing, least: 4),
                St(0.08f, With(StormCallerPose("mantle_shut", rest), (ref Pose p) => p.Yaw = -350), Ease.In, Beat.Swing, least: 4),
                St(0.14f, With(StormCallerPose("mantle_shut", rest), (ref Pose p) => { p.Yaw = -360; p.Drop = 4.3f; }), Ease.Out, least: 3),
                St(0.2f, With(rest, (ref Pose p) => p.Yaw = -440), Ease.Both, Beat.Swing, least: 7));
        }

        static Clip StormCallerBind(Pose rest)
        {
            var heave = StormCallerPose("bind", rest);
            return Build(With(StormCallerPose("bind_cast", rest), (ref Pose p) => { p.HandR = V(6, 1, 12); p.HandL = V(2, 0, 11); p.Pitch = 60; p.Lean = -1; p.Drop = 1.5f; p.Twist = -14; }),
                St(0.06f, StormCallerPose("bind_cast", rest), Ease.In, Beat.Strike, least: 3),
                St(0.06f, With(StormCallerPose("bind_cast", rest), (ref Pose p) => { p.HandR.F = 9.2f; p.Drop = 4.7f; }), Ease.Out, least: 2),
                St(0.09f, heave, Ease.In, Beat.Swing, least: 4),
                St(0.06f, StormCallerJolt(heave, 0.8f), least: 2),
                St(0.05f, With(heave, (ref Pose p) => { p.Lean = -5.6f; p.Drop = 5.5f; }), least: 2),
                St(0.16f, With(heave, (ref Pose p) => { p.Lean = -5.2f; p.Drop = 5.7f; }), Ease.Out, least: 3),
                St(0.22f, rest, Ease.Both, Beat.Swing, least: 8));
        }

        static Clip StormCallerRod(Pose rest)
        {
            var planted = StormCallerPose("rod", rest);
            var call = StormCallerPose("rod_call", rest);
            return Build(StormCallerPose("rod_high", rest),
                St(0.07f, planted, Ease.In, Beat.Strike, least: 4),
                St(0.12f, With(planted, (ref Pose p) => p.Drop = 6.2f), Ease.Out, least: 3),
                St(0.12f, call, Ease.Both, Beat.Swing, least: 5),
                St(0.04f, StormCallerJolt(call, 0.6f), least: 1),
                St(0.2f, With(call, (ref Pose p) => { p.HandL.U = 16.6f; p.Lean = -1.8f; }), Ease.Out, least: 4),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip StormCallerField(Pose rest)
        {
            var hung = StormCallerPose("field", rest);
            return Build(StormCallerPose("field_low", rest),
                St(0.09f, hung, Ease.Out, Beat.Strike, least: 4),
                St(0.05f, StormCallerJolt(hung, 0.7f), least: 2),
                St(0.14f, With(hung, (ref Pose p) => { p.Hop = 6.2f; p.HandL.U = 7.4f; p.HandR.U = 7.8f; p.Shift = -0.4f; }), Ease.Both, least: 4),
                St(0.16f, With(hung, (ref Pose p) => { p.Hop = 4.6f; p.HandL.U = 8; p.HandR.U = 8.4f; p.Shift = 0.3f; }), Ease.Both, least: 4),
                St(0.09f, With(rest, (ref Pose p) => { p.Drop = 3; p.Lean = 1.5f; p.HandL = V(-7.5f, 2, 6); p.HandR = V(8, 2, 6.5f); p.Pitch = 66; p.FootR = V(3, 0, 0); p.FootL = V(-3, 0, 0); }), Ease.In, Beat.Swing, least: 4),
                St(0.16f, rest, Ease.Out, Beat.Swing, least: 5));
        }

        // Down with the first bolt, and the beat kept for the ones after it (the host's 0.3 s): left, right, left.
        static Clip StormCallerFall(Pose rest)
        {
            var left = StormCallerPose("fall_left", rest);
            var right = StormCallerPose("fall_right", rest);
            return Build(StormCallerPose("fall_up", rest),
                St(0.06f, left, Ease.In, Beat.Strike, least: 3),
                St(0.12f, With(left, (ref Pose p) => { p.Drop = 5; p.HandR.U = 15.8f; }), Ease.Out, least: 3),
                St(0.12f, right, Ease.In, Beat.Swing, least: 4),
                St(0.17f, With(right, (ref Pose p) => { p.Drop = 5; p.HandL.U = 16.4f; }), Ease.Out, least: 3),
                St(0.13f, left, Ease.In, Beat.Swing, least: 4),
                St(0.16f, With(left, (ref Pose p) => p.Drop = 5.2f), Ease.Out, least: 3),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip StormCallerGod(Pose rest)
        {
            var god = StormCallerPose("god", rest);
            var stamp = StormCallerPose("god_stamp", rest);
            return Build(StormCallerPose("god_low", rest),
                St(0.09f, god, Ease.Out, Beat.Strike, least: 4),
                St(0.24f, With(god, (ref Pose p) => { p.HandR.U = 17.3f; p.FootL.U = 5.8f; p.Lean = -1.8f; }), Ease.Out, least: 5),
                St(0.09f, stamp, Ease.In, Beat.Strike, least: 4),
                St(0.05f, StormCallerJolt(stamp, 0.8f), least: 2),
                St(0.36f, With(stamp, (ref Pose p) => { p.Drop = 6.3f; p.HandL.U = 17.2f; }), Ease.Out, least: 5),
                St(0.24f, rest, Ease.Both, Beat.Swing, least: 8));
        }

        static Clip StormCallerStorm(Pose rest)
        {
            var up = StormCallerPose("storm", rest);
            var down = StormCallerPose("storm_down", rest);
            return Build(StormCallerPose("storm_low", rest),
                St(0.08f, up, Ease.Out, Beat.Strike, least: 4),
                St(0.14f, With(up, (ref Pose p) => p.HandR.U = 18.2f), Ease.Out, least: 2),
                // The bolt comes down the staff.
                St(0.04f, StormCallerJolt(up, -1.5f), least: 1),
                St(0.05f, StormCallerJolt(up, 0.8f), least: 2),
                St(0.05f, StormCallerJolt(up, -0.7f), least: 1),
                St(0.24f, With(up, (ref Pose p) => { p.Hop = 2; p.HandR.U = 18.2f; }), Ease.Out, least: 3),
                St(0.1f, down, Ease.In, Beat.Strike, least: 5),
                St(0.26f, With(down, (ref Pose p) => p.Drop = 6.9f), Ease.Out, least: 3),
                St(0.22f, rest, Ease.Both, Beat.Swing, least: 7));
        }
    }
}
