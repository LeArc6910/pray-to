using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The ranger's motions (Docs/PlayerMotion.md 4): the pull and the snap. The string is drawn to the end and held for a
    // breath, and the hand that lets it go flies back past the ear; afterwards that hand goes over the shoulder to the
    // quiver for the next arrow. The skills that are not shots are told apart by what the right hand does: it points,
    // shades the eyes, leads five arrows round by a thread, goes up for the hawk.
    static partial class HeroArt
    {
        // At ease: the bow hanging low from the left hand, its upper end ahead, the right arm loose, the weight on one leg.
        static Pose ArcherEase(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandL = V(-5, 4.2f, 5.4f);
            p.HandR = V(5.4f, 0.3f, 4.6f);
            p.Yaw = 14;
            p.Pitch = -36;
            p.Twist = -8;
            p.Shift = 0.4f;
            p.FootL = V(-3, 1, 0);
            p.FootR = V(2.8f, -0.6f, 0);
        });

        // The string at the cheek: sideways on to the target, the left arm straight, the right elbow high. `deep` (0 to 1)
        // sits lower and leans back further into it.
        static Pose ArcherDrawn(Pose rest, float deep, float pitch = 0, float yaw = 0) => With(rest, (ref Pose p) =>
        {
            p.HandL = V(-2, 7.5f, 10 + pitch * 0.05f);
            p.HandR = V(2.5f, -1.5f - 2.5f * deep, 10.5f - pitch * 0.03f);
            p.Draw = 1;
            p.Arrow = 1;
            p.Yaw = yaw;
            p.Pitch = pitch;
            p.Twist = -52 - 14 * deep;
            p.Lean = -0.8f - 2 * deep;
            p.Drop = 0.4f + 2 * deep;
            p.FootL = V(-3, 3 + 1.8f * deep, 0);
            p.FootR = V(3, -2 - 2.4f * deep, 0);
        });

        // Let go: the hand thrown back past the ear, the bow kicking up in the other.
        static Pose ArcherLoosed(Pose drawn, float kick, float back) => With(drawn, (ref Pose p) =>
        {
            p.Draw = 0;
            p.Arrow = 0;
            p.HandR = V(3.2f, p.HandR.F - 2.5f - 2 * back, 11.6f + back);
            p.Pitch += kick;
            p.Lean -= 0.6f + 0.6f * back;
            p.Twist -= 6;
        });

        // The hand over the shoulder at the quiver, the bow let down in front.
        static Pose ArcherReach(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(3.6f, -2.2f, 13.6f);
            p.HandL = V(-3.6f, 4.6f, 7.4f);
            p.Yaw = 16;
            p.Pitch = 4;
            p.Twist = -22;
            p.Lean = 0.4f;
            p.Nod = 0.4f;
            p.FootL = V(-3, 1.6f, 0);
            p.FootR = V(3, -1.2f, 0);
        });

        static Stage[] ArcherPart(params Stage[] stages) => stages;

        // Home: by way of the quiver, a tap on the feathers there, or straight.
        static Stage[] ArcherHome(Pose rest, bool quiver = true, float slow = 1)
        {
            var ease = ArcherEase(rest);
            if (!quiver) return ArcherPart(St(0.2f * slow, ease, Ease.Both, least: 5));
            var reach = ArcherReach(rest);
            return ArcherPart(
                St(0.13f * slow, reach, Ease.Both, least: 4),
                St(0.06f, With(reach, (ref Pose p) => { p.HandR.U -= 0.9f; p.HandR.F += 0.5f; p.Nod = 0.7f; }), Ease.Out, least: 2),
                St(0.19f * slow, ease, Ease.Both, least: 5));
        }

        static Clip ArcherBuild(Pose from, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = true;
            return clip;
        }

        static partial void ArcherClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // A string is a bow's (and a crossbow's): with anything else in hand the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Bow) return;
            var ease = ArcherEase(rest);
            switch (what)
            {
                case OwnStand: clip = Standing(ease); break;
                case OwnWalk: clip = ArcherWalk(ease); break;
                case OwnEase: clip = ArcherBuild(rest, ArcherHome(rest)); break;
                case OwnHurt:
                {
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.Lean = -3; p.Drop = 1.6f; p.Nod = 1; p.Shut = 1; p.Twist = 16;
                        p.HandL = V(-4.5f, 4, 7.5f); p.Yaw = -10; p.Pitch = 20; p.HandR = V(6, -2, 7);
                        p.FootR = V(3, -2.8f, 0); p.FootL = V(-3, 1, 0);
                    });
                    clip = ArcherBuild(ease, ArcherPart(
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.09f, With(hit, (ref Pose p) => { p.Lean = -2.4f; p.Drop = 1; p.Shut = 0; }), least: 2),
                        St(0.12f, ease, Ease.Both, least: 5)));
                    break;
                }
                case OwnRoll:
                    clip = Sliding(rest);
                    break;
                case "volley": clip = ArcherVolley(rest); break;
                case "hunters_mark": clip = ArcherMark(rest); break;
                case "gale_step": clip = ArcherGale(rest); break;
                case "power_shot": clip = ArcherPower(rest); break;
                case "chase_arrows": clip = ArcherChase(rest, style); break;
                case "eagle_eye": clip = ArcherEagle(rest); break;
                case "explosive_arrow": clip = ArcherExplosive(rest); break;
                case "piercing_arrow": clip = ArcherPiercing(rest); break;
                case "hunting_hawk": clip = ArcherHawk(rest); break;
                case "running_shot": clip = ArcherRunning(rest, style); break;
                case "arrow_rain": clip = ArcherRain(rest); break;
                case "arrow_storm": clip = ArcherStorm(rest); break;
                case "sky_piercer": clip = ArcherSky(rest); break;
            }
        }

        // Light on the feet: the bow carried low and nearly still, only the free arm swinging.
        static Clip ArcherWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(2.4f, 3.2f * swing, MathF.Max(0, lift) * 1.7f);
                    p.FootL = V(-2.4f, -3.2f * swing, MathF.Max(0, -lift) * 1.7f);
                    p.HandR.F -= swing * 3;
                    p.HandR.U += MathF.Abs(swing) * 0.7f;
                    p.HandL.F += swing * 0.7f;
                    p.Pitch += swing * 4;
                    p.Twist = -6 - 6 * swing;
                    p.Shift = 0;
                    p.Lean = 1.2f;
                    p.Hop = MathF.Abs(swing) > 0.8f ? 1 : 0;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Five arrows between the fingers: low and wide, let go in one strum while the bow is drawn across from the left
        // to the right, the open hand flung out to the side.
        static Clip ArcherVolley(Pose rest)
        {
            var drawn = With(ArcherDrawn(rest, 0.5f, 0, 24), (ref Pose p) =>
            {
                p.Drop = 3; p.Lean = 0.6f; p.FootL = V(-4, 3.6f, 0); p.FootR = V(4.2f, -3, 0);
            });
            var loosed = With(ArcherLoosed(drawn, 2, 0.2f), (ref Pose p) => { p.Yaw = 6; p.HandR = V(6.5f, -3, 9.5f); p.Lean = 1.4f; p.Twist = -44; });
            var strummed = With(loosed, (ref Pose p) => { p.Yaw = -26; p.HandR = V(8.6f, -1.5f, 9); p.HandL = V(-1, 7.6f, 9.5f); p.Twist = -26; p.Lean = 2; p.Drop = 2.6f; });
            return ArcherBuild(drawn, ArcherPart(
                St(0.04f, With(drawn, (ref Pose p) => { p.HandR.F -= 1; p.Drop = 3.6f; }), Ease.Out, Beat.Swing, least: 1),
                St(0.03f, loosed, Ease.Out, Beat.Strike, least: 1),
                St(0.09f, strummed, Ease.Out, Beat.Swing, least: 4),
                St(0.08f, With(strummed, (ref Pose p) => { p.Yaw = -29; p.HandR.U = 8.2f; p.Drop = 2.2f; }), Ease.Out, least: 2)),
                ArcherHome(rest));
        }

        // No shot: the bow dropped behind, two fingers run out straight from the brow at the one that is hunted, and a
        // flick at the end of it.
        static Clip ArcherMark(Pose rest)
        {
            var brow = With(rest, (ref Pose p) =>
            {
                p.HandR = V(2.4f, 3, 13); p.HandL = V(-6, -1.5f, 5.2f); p.Yaw = 55; p.Pitch = -24;
                p.Twist = 22; p.Lean = 0.2f; p.Drop = 0.8f; p.FootR = V(3, 1.5f, 0); p.FootL = V(-3, -2, 0);
            });
            var point = With(brow, (ref Pose p) =>
            {
                p.HandR = V(1.6f, 9.5f, 11); p.Twist = 38; p.Lean = 3; p.Drop = 1.6f; p.HandL = V(-6, -3.5f, 6);
                p.FootR = V(3, 4.4f, 0); p.FootL = V(-3, -3, 0);
            });
            return ArcherBuild(brow, ArcherPart(
                St(0.03f, With(brow, (ref Pose p) => { p.HandR.F = 2; p.Lean = -0.4f; }), Ease.Out, Beat.Swing, least: 1),
                St(0.05f, point, Ease.In, Beat.Strike, least: 3),
                St(0.13f, With(point, (ref Pose p) => { p.HandR.U = 10.6f; p.Lean = 2.7f; }), least: 2),
                St(0.05f, With(point, (ref Pose p) => { p.HandR = V(2.2f, 7.5f, 14); p.Lean = 1.6f; p.Nod = 0.6f; }), Ease.Out, Beat.Swing, least: 2),
                St(0.06f, With(point, (ref Pose p) => { p.HandR = V(2.4f, 7, 13.6f); p.Lean = 1.4f; p.Nod = 0.8f; }), least: 1)),
                ArcherHome(rest, false));
        }

        // Low under the wind with both arms streaming behind; the leading foot catches it, and the slide ends with an
        // arrow already on the string.
        static Clip ArcherGale(Pose rest)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.Lean = 5; p.Drop = 4; p.Nod = -0.6f; p.Twist = 14;
                p.HandR = V(6, -5.5f, 7); p.HandL = V(-6, -5, 7.5f); p.Yaw = 165; p.Pitch = 8;
                p.FootR = V(2.5f, 4.5f, 0); p.FootL = V(-2.5f, -6, 1.5f);
            });
            var stride = With(low, (ref Pose p) => { p.Lean = 5.6f; p.Drop = 3; p.Hop = 1.4f; p.FootR = V(2.5f, -5.5f, 2); p.FootL = V(-2.5f, 6, 0.8f); p.HandR.U = 8.4f; p.HandL.U = 9; });
            var skid = With(rest, (ref Pose p) =>
            {
                p.Lean = -2.4f; p.Drop = 4.4f; p.Twist = -38; p.HandL = V(-3, 6.4f, 8.5f); p.HandR = V(1.5f, 2.5f, 9);
                p.Yaw = 6; p.Pitch = -6; p.Arrow = 1; p.Draw = 0.2f; p.FootL = V(-3, 6.5f, 0); p.FootR = V(3.4f, -3.5f, 0);
            });
            var set = With(skid, (ref Pose p) => { p.Lean = -0.6f; p.Drop = 2.4f; p.Draw = 0.55f; p.HandR = V(2, 0.5f, 9.6f); p.FootL = V(-3, 5, 0); });
            return ArcherBuild(low, ArcherPart(
                St(0.05f, low, Ease.Even, Beat.Strike, least: 2),
                St(0.08f, stride, Ease.Even, Beat.Swing, least: 4),
                St(0.07f, skid, Ease.In, Beat.Swing, least: 3),
                St(0.14f, set, Ease.Out, least: 4),
                St(0.08f, With(set, (ref Pose p) => p.Drop = 2.2f), least: 1),
                St(0.2f, ArcherEase(rest), Ease.Both, least: 5)));
        }

        // Everything the bow has: sat deep into the draw, shaking at the end of it, and thrown back a step by the shot.
        static Clip ArcherPower(Pose rest)
        {
            var drawn = ArcherDrawn(rest, 1, 2);
            var full = With(drawn, (ref Pose p) => { p.HandR.F = -5; p.Drop = 3.2f; p.Lean = -3.2f; p.Twist = -72; p.Draw = 1.08f; });
            var loosed = With(ArcherLoosed(full, 14, 1), (ref Pose p) => { p.Hop = 1.2f; p.Drop = 1.6f; p.Lean = -4.4f; });
            var kicked = With(loosed, (ref Pose p) =>
            {
                p.Hop = 0; p.Pitch = 40; p.HandL = V(-2, 6.8f, 12.4f); p.HandR = V(4.5f, -6.5f, 9.5f); p.Lean = -4; p.Drop = 3;
                p.FootL = V(-3, 3, 0); p.FootR = V(3.2f, -6.5f, 0);
            });
            var stood = With(kicked, (ref Pose p) => { p.Pitch = 10; p.HandL = V(-2, 7, 9.6f); p.HandR = V(5.5f, -4.5f, 7); p.Lean = -1.4f; p.Drop = 2; });
            return ArcherBuild(drawn, ArcherPart(
                St(0.05f, full, Ease.Out, Beat.Swing, least: 2),
                St(0.02f, With(full, (ref Pose p) => p.HandR.F = -4.6f), least: 1),
                St(0.03f, loosed, Ease.Out, Beat.Strike, least: 1),
                St(0.06f, kicked, Ease.Out, Beat.Swing, least: 3),
                St(0.13f, stood, Ease.Both, least: 4),
                St(0.08f, With(stood, (ref Pose p) => p.Drop = 1.8f), least: 1)),
                ArcherHome(rest));
        }

        // What shoots held out before them, whichever of the four it is: a string has the hand at the cheek, a gun and a
        // cannon have it at the grip.
        static Pose ArcherLevelled(Pose rest, HeroStyle style, float deep, float pitch, float yaw)
        {
            var drawn = ArcherDrawn(rest, deep, pitch, yaw);
            if (style != HeroStyle.Gun && style != HeroStyle.Cannon) return drawn;
            bool heavy = style == HeroStyle.Cannon;
            return With(drawn, (ref Pose p) =>
            {
                p.HandL = heavy ? V(-6.5f, 5, 9.5f) : V(-1, 7, 10.4f);
                p.HandR = heavy ? V(-1.5f, 2, 9.5f) : V(1.8f, 2.8f, 9.8f);
                p.Draw = 0; p.Twist = -20; p.Lean = 1 - deep; p.Arrow = heavy ? 1 : 0;
            });
        }

        // Five loosed at once from low and slanted across the body; then the empty hand goes round after them in a great
        // bow, out and over and down, as if it had every one on a thread. With a gun it is the barrel that leads them.
        static Clip ArcherChase(Pose rest, HeroStyle style)
        {
            bool held = style == HeroStyle.Gun || style == HeroStyle.Cannon;
            var drawn = With(ArcherLevelled(rest, style, 0.9f, 10, held ? -22 : -14), (ref Pose p) => { p.Drop += 1.6f; p.Tip = held ? 0 : 38; });
            var loosed = held ? With(drawn, (ref Pose p) => { p.HandL.F -= 2; p.HandR.F -= 2; p.Pitch += 14; p.Lean -= 2; p.Glow = 1; p.Arrow = 0; }) : ArcherLoosed(drawn, 8, 0.6f);
            var wide = With(rest, (ref Pose p) =>
            {
                p.Twist = 26; p.Lean = 0.6f; p.Drop = 2.6f; p.Nod = -0.4f; p.Head = 14;
                p.HandL = held ? V(-0.5f, 6.6f, 9.4f) : V(-6.4f, 1.4f, 7); p.HandR = held ? V(3.6f, 2.6f, 9) : V(8.4f, 3.4f, 10.5f);
                p.Yaw = held ? 34 : 70; p.Pitch = held ? 12 : -16;
                p.FootL = V(-3.4f, -2.4f, 0); p.FootR = V(3.4f, 3.2f, 0);
            });
            var over = With(wide, (ref Pose p) =>
            {
                p.Twist = -4; p.Drop = 0.4f; p.Lean = 1.4f; p.Head = 0; p.Nod = -0.8f;
                p.HandR = held ? V(3.2f, 3, 11) : V(3.4f, 5.4f, 15.6f); p.Yaw = held ? 4 : 60; p.Pitch = held ? 30 : -22;
                if (held) p.HandL = V(-1, 6.6f, 11.4f);
            });
            var home = With(over, (ref Pose p) =>
            {
                p.Twist = -34; p.Drop = 3; p.Lean = 3; p.Nod = 0.6f;
                p.HandR = held ? V(1.6f, 3.4f, 8.4f) : V(-1.6f, 8.2f, 7); p.Yaw = held ? -18 : 66; p.Pitch = held ? -8 : -10;
                if (held) p.HandL = V(-2, 7.4f, 8);
            });
            return ArcherBuild(drawn, ArcherPart(
                St(0.04f, With(drawn, (ref Pose p) => { p.HandR.F -= held ? 0.4f : 1.2f; p.Drop += 0.6f; }), Ease.Out, Beat.Swing, least: 1),
                St(0.03f, loosed, Ease.Out, Beat.Strike, least: 1),
                St(0.1f, wide, Ease.Out, Beat.Swing, least: 4),
                St(0.1f, With(wide, (ref Pose p) => { p.HandR.U += 1.2f; p.Twist = 30; }), least: 2),
                St(0.1f, over, Ease.In, Beat.Swing, least: 4),
                St(0.06f, home, Ease.In, Beat.Swing, least: 3),
                St(0.12f, With(home, (ref Pose p) => { p.Drop = 2.6f; p.Lean = 2.6f; }), least: 2)),
                ArcherHome(rest, !held));
        }

        // The hand flat over the brow, up on the toes, the head going slowly from one side to the other.
        static Clip ArcherEagle(Pose rest)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.6f, 3.4f, 11.5f); p.HandL = V(-6, 0, 4.6f); p.Yaw = 40; p.Pitch = -40; p.Drop = 1.4f; p.Nod = 0.8f; p.Lean = 0.8f; p.Head = 24;
                p.FootR = V(3, 1.6f, 0); p.FootL = V(-3, -1, 0);
            });
            var shade = With(low, (ref Pose p) => { p.HandR = V(2.2f, 3.8f, 14.6f); p.Drop = -0.6f; p.Nod = -0.8f; p.Lean = 1.8f; p.Twist = 10; });
            return ArcherBuild(low, ArcherPart(
                St(0.07f, shade, Ease.Out, Beat.Strike, least: 3),
                St(0.12f, shade, least: 1),
                St(0.2f, With(shade, (ref Pose p) => { p.Head = -26; p.Twist = -4; }), Ease.Both, least: 5),
                St(0.1f, With(shade, (ref Pose p) => { p.Head = -26; p.Twist = -5; }), least: 1),
                St(0.06f, With(shade, (ref Pose p) => { p.Head = 0; p.HandR = V(5, 5, 11); p.Drop = 0.6f; p.Nod = 0; p.Lean = 1; }), Ease.In, Beat.Swing, least: 2)),
                ArcherHome(rest, false));
        }

        // Shot a little high with the load on its tip, and at once turned away from it: down behind the shoulder, eyes shut.
        static Clip ArcherExplosive(Pose rest)
        {
            var drawn = With(ArcherDrawn(rest, 0.6f, 16), (ref Pose p) => p.Head = -10);
            var loosed = ArcherLoosed(drawn, 12, 0.7f);
            var away = With(rest, (ref Pose p) =>
            {
                p.Twist = 52; p.Head = 46; p.Lean = -2.6f; p.Drop = 5; p.Nod = 2; p.Shut = 1;
                p.HandR = V(2, 5.5f, 12.4f); p.HandL = V(-5.5f, -1, 6); p.Yaw = 95; p.Pitch = -10;
                p.FootR = V(3.4f, 2.6f, 0); p.FootL = V(-3.4f, -3, 0);
            });
            return ArcherBuild(drawn, ArcherPart(
                St(0.05f, With(drawn, (ref Pose p) => { p.HandR.F -= 1.4f; p.Pitch = 20; p.Drop = 2.4f; }), Ease.Out, Beat.Swing, least: 2),
                St(0.03f, loosed, Ease.Out, Beat.Strike, least: 1),
                St(0.07f, With(loosed, (ref Pose p) => { p.Pitch = 44; p.HandR.F -= 0.6f; }), Ease.Out, least: 2),
                St(0.1f, away, Ease.Both, Beat.Swing, least: 4),
                St(0.14f, With(away, (ref Pose p) => { p.Drop = 5.6f; p.Lean = -3; }), Ease.Out, least: 2),
                St(0.08f, With(away, (ref Pose p) => { p.Shut = 0; p.Head = 10; p.Nod = 0; p.Drop = 4; p.HandR = V(3, 4.5f, 10); }), Ease.Both, least: 3),
                St(0.22f, ArcherEase(rest), Ease.Both, least: 6)));
        }

        // One long line from hand to hand: down on the back knee, the arrow level, and after it both arms left where the
        // string threw them, straight out ahead and straight out behind.
        static Clip ArcherPiercing(Pose rest)
        {
            var drawn = With(ArcherDrawn(rest, 1, 0), (ref Pose p) =>
            {
                p.Drop = 5.4f; p.Lean = -1; p.Twist = -78; p.HandL = V(-1, 8.5f, 9.5f); p.HandR = V(1.5f, -4.5f, 10); p.FootL = V(-2.4f, 6.4f, 0); p.FootR = V(2.8f, -6, 0);
            });
            var line = With(drawn, (ref Pose p) =>
            {
                p.Draw = 0; p.Arrow = 0; p.HandR = V(0.5f, -9.5f, 9.6f); p.HandL = V(-0.5f, 9.8f, 9.6f); p.Twist = -88; p.Lean = 1.2f; p.Pitch = -4; p.Drop = 5;
            });
            return ArcherBuild(drawn, ArcherPart(
                St(0.06f, With(drawn, (ref Pose p) => { p.HandR.F = -5.8f; p.Lean = -2; p.Drop = 5.9f; }), Ease.Out, Beat.Swing, least: 2),
                St(0.03f, line, Ease.Out, Beat.Strike, least: 2),
                St(0.22f, With(line, (ref Pose p) => { p.Lean = 1.8f; p.Pitch = -12; p.Drop = 5.3f; }), Ease.Out, least: 4),
                St(0.12f, With(line, (ref Pose p) => { p.Pitch = -30; p.HandR = V(4.5f, -5, 6.5f); p.HandL = V(-2.5f, 7, 7.5f); p.Drop = 3.6f; p.Twist = -50; }), Ease.Both, least: 4)),
                ArcherHome(rest));
        }

        // The forearm held out for a perch, dipped, and thrown straight up; the head goes up after the bird.
        static Clip ArcherHawk(Pose rest)
        {
            var perch = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5.5f, 5.5f, 8); p.HandL = V(-5.8f, -1, 5); p.Yaw = 60; p.Pitch = -26; p.Drop = 2.8f; p.Lean = 1.4f; p.Nod = 0.8f; p.Twist = 20;
                p.FootR = V(3.4f, 2.8f, 0); p.FootL = V(-3.4f, -2.4f, 0);
            });
            var thrown = With(perch, (ref Pose p) =>
            {
                p.HandR = V(5, 2, 19); p.Drop = -1; p.Hop = 0.8f; p.Lean = -1.4f; p.Nod = -1.6f; p.Twist = 6; p.HandL = V(-6.4f, -2, 6.4f);
            });
            var watch = With(thrown, (ref Pose p) => { p.Hop = 0; p.Drop = -0.4f; p.HandR = V(5.2f, 2.4f, 18); p.Lean = -1; });
            return ArcherBuild(perch, ArcherPart(
                St(0.04f, With(perch, (ref Pose p) => { p.HandR.U = 6.4f; p.Drop = 3.8f; }), Ease.Out, Beat.Swing, least: 1),
                St(0.06f, thrown, Ease.In, Beat.Strike, least: 3),
                St(0.2f, watch, Ease.Out, least: 3),
                St(0.1f, With(watch, (ref Pose p) => { p.HandR = V(4, 8.5f, 12); p.Lean = 2; p.Drop = 1; p.Nod = -0.2f; p.FootR = V(3.2f, 3.8f, 0); }), Ease.In, Beat.Swing, least: 4),
                St(0.12f, With(watch, (ref Pose p) => { p.HandR = V(3.8f, 8.8f, 11.4f); p.Lean = 2.2f; p.Drop = 1.2f; p.Nod = 0; p.FootR = V(3.2f, 3.8f, 0); }), least: 2)),
                ArcherHome(rest, false));
        }

        // Off the ground and running on the wind: a skip off one foot with the knee up, once round in the air with what they
        // hold flung wide, down on the other foot a stride further, and a last quick patter of the feet.
        static Clip ArcherRunning(Pose rest, HeroStyle style)
        {
            bool held = style == HeroStyle.Gun || style == HeroStyle.Cannon;
            var crouch = With(rest, (ref Pose p) =>
            {
                p.Drop = 3.6f; p.Lean = 3; p.Nod = 0.8f; p.Twist = -24; p.FootL = V(-2.6f, 4.4f, 0); p.FootR = V(3, -4.6f, 0.6f);
                if (!held) { p.HandR = V(5.6f, -3.4f, 5.6f); p.HandL = V(-5.4f, 4.4f, 7); p.Yaw = 24; p.Pitch = -24; }
            });
            var skip = With(crouch, (ref Pose p) =>
            {
                p.Drop = -1; p.Hop = 4.4f; p.Lean = 2; p.Nod = -0.8f; p.Twist = 24; p.FootR = V(2.4f, 4.6f, 4.2f); p.FootL = V(-2.6f, -4.2f, 1);
                if (!held) { p.HandR = V(6, 3.6f, 10.5f); p.HandL = V(-6.6f, -2.6f, 8); p.Yaw = 60; p.Pitch = -30; }
                else { p.HandR.U += 2.5f; p.HandL.U += 3; p.Pitch += 24; }
            });
            var whirl = With(skip, (ref Pose p) =>
            {
                p.Pivot = 190; p.Hop = 6.4f; p.Lean = 0; p.Twist = 0; p.FootR = V(2.2f, 1.4f, 3.4f); p.FootL = V(-2, -2, 2.2f);
                if (!held) { p.HandR = V(7.6f, 0.6f, 11); p.HandL = V(-7.8f, 0.6f, 10); }
            });
            var landed = With(crouch, (ref Pose p) =>
            {
                p.Pivot = 360; p.Drop = 4.4f; p.Lean = 3.8f; p.Twist = 20; p.FootR = V(3, 5, 0); p.FootL = V(-3, -5, 0.8f);
                if (!held) { p.HandR = V(5, 4, 7.4f); p.HandL = V(-6.6f, -3.4f, 6.4f); p.Yaw = 80; p.Pitch = -20; }
            });
            Pose Patter(bool right, float drop) => With(landed, (ref Pose p) =>
            {
                p.Drop = drop; p.Hop = 0.8f; p.Lean = 2.6f; p.Twist = right ? 12 : -12;
                p.FootR = right ? V(2.6f, 3.4f, 2) : V(2.6f, -3, 0); p.FootL = right ? V(-2.6f, -3, 0) : V(-2.6f, 3.4f, 2);
                if (!held) { p.HandR.F = right ? -2 : 3; p.HandL = V(-6, 1.6f, 6.4f); p.Yaw = 50; p.Pitch = -26; }
            });
            var clip = ArcherBuild(crouch, ArcherPart(
                St(0.05f, skip, Ease.Out, Beat.Strike, least: 3),
                St(0.09f, whirl, Ease.Even, Beat.Swing, least: 4),
                St(0.09f, landed, Ease.In, Beat.Swing, least: 4),
                St(0.09f, With(landed, (ref Pose p) => { p.Drop = 5; p.Lean = 4; }), least: 1),
                St(0.07f, Patter(false, 1.6f), Ease.Both, least: 3),
                St(0.07f, Patter(true, 1.2f), Ease.Both, least: 3),
                St(0.07f, Patter(false, 0.8f), Ease.Both, least: 3),
                St(0.16f, With(ArcherEase(rest), (ref Pose p) => p.Pivot = 360), Ease.Both, least: 4)));
            return clip;
        }

        // Bent right back and shot up over the brow; the head stays up with it, and the bow comes down as they do.
        static Clip ArcherRain(Pose rest)
        {
            var up = With(ArcherDrawn(rest, 0.8f, 62), (ref Pose p) => { p.HandL = V(-2, 5, 15.5f); p.HandR = V(3, -2.5f, 8.5f); p.Lean = -3.6f; p.Nod = -1.2f; p.Drop = 2.6f; });
            var loosed = With(ArcherLoosed(up, 8, 0.6f), (ref Pose p) => { p.HandR = V(5.5f, -5, 7); p.Hop = 1; p.Drop = 0.6f; });
            var after = With(loosed, (ref Pose p) => { p.Hop = 0; p.Drop = 1.2f; p.Pitch = 78; p.HandL = V(-3, 4, 16); p.HandR = V(7, -3.5f, 6); p.Nod = -1.6f; });
            var swept = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-5, 6.5f, 5.5f); p.HandR = V(6.5f, -3, 6); p.Yaw = 10; p.Pitch = -48; p.Lean = 3; p.Drop = 3.6f; p.Twist = -30; p.FootL = V(-3.4f, 5, 0); p.FootR = V(3.2f, -3.6f, 0);
            });
            return ArcherBuild(up, ArcherPart(
                St(0.05f, With(up, (ref Pose p) => { p.HandR.F -= 1.2f; p.HandR.U -= 1; p.Drop = 3.6f; p.Lean = -4.2f; }), Ease.Out, Beat.Swing, least: 2),
                St(0.03f, loosed, Ease.Out, Beat.Strike, least: 1),
                St(0.08f, after, Ease.Out, Beat.Swing, least: 3),
                St(0.16f, With(after, (ref Pose p) => { p.HandR.U = 5.4f; p.Drop = 1; }), least: 2),
                St(0.08f, swept, Ease.In, Beat.Swing, least: 4),
                St(0.16f, With(swept, (ref Pose p) => { p.Drop = 4; p.Pitch = -54; }), Ease.Out, least: 2)),
                ArcherHome(rest));
        }

        // Three into the sky, each from lower and thrown higher than the last, the third off the ground; then down on the
        // knee with both arms open under what is coming, and the bow swept down as the last of it lands.
        static Clip ArcherStorm(Pose rest)
        {
            Pose Up(float deep, float yaw) => With(ArcherDrawn(rest, deep, 66, yaw), (ref Pose p) => { p.HandL = V(-2, 4.6f, 16); p.HandR = V(3, -2.4f, 8); p.Lean = -2.4f - 1.8f * deep; p.Nod = -1.4f; });
            Pose Off(Pose up, float hop) => With(ArcherLoosed(up, 6, 0.7f), (ref Pose p) => { p.HandR = V(6, -5, 7.5f); p.Hop = hop; p.Drop = 0; });
            Pose first = Up(0.3f, 14), second = Up(0.7f, -14), third = Up(1.3f, 0);
            var leap = With(Off(third, 6), (ref Pose p) => { p.FootL = V(-3, 2.5f, 1.5f); p.FootR = V(3, -4.5f, 2.5f); p.HandR = V(7.5f, -5.5f, 9); p.Lean = -4.5f; });
            var landed = With(rest, (ref Pose p) =>
            {
                p.Drop = 6.6f; p.Lean = 2.6f; p.Nod = 1.6f; p.HandL = V(-9, 1, 6); p.HandR = V(9, 0.5f, 6); p.Yaw = 62; p.Pitch = -10; p.FootL = V(-3.4f, 5, 0); p.FootR = V(3.4f, -4.8f, 0);
            });
            var open = With(landed, (ref Pose p) => { p.Drop = 4.4f; p.Lean = -2; p.Nod = -1.6f; p.HandL = V(-8.5f, 1.5f, 13.5f); p.HandR = V(8.5f, 1.5f, 13); p.Pitch = 48; });
            var swept = With(landed, (ref Pose p) => { p.HandL = V(-3, 8, 5); p.Yaw = -14; p.Pitch = -46; p.Twist = -34; p.HandR = V(7.5f, -4, 7); p.Lean = 4; p.Drop = 5.6f; });
            return ArcherBuild(first, ArcherPart(
                St(0.04f, With(first, (ref Pose p) => p.HandR.U -= 1), Ease.Out, Beat.Swing, least: 1),
                St(0.03f, Off(first, 0.6f), Ease.Out, Beat.Strike, least: 1),
                St(0.09f, second, Ease.Both, Beat.Swing, least: 4),
                St(0.03f, Off(second, 1), Ease.Out, Beat.Strike, least: 1),
                St(0.11f, third, Ease.Both, Beat.Swing, least: 4),
                St(0.05f, With(third, (ref Pose p) => { p.Drop += 1.4f; p.HandR.U -= 1; }), Ease.Out, least: 1),
                St(0.06f, leap, Ease.Out, Beat.Strike, least: 3),
                St(0.09f, With(leap, (ref Pose p) => { p.Hop = 6.6f; p.HandR.U = 10; }), least: 2),
                St(0.07f, landed, Ease.In, Beat.Swing, least: 3),
                St(0.1f, With(landed, (ref Pose p) => p.Drop = 6), least: 1),
                St(0.22f, open, Ease.Both, least: 6),
                St(0.34f, With(open, (ref Pose p) => { p.HandL.U = 14.4f; p.HandR.U = 14; p.Drop = 3.8f; p.Lean = -2.4f; }), Ease.Both, least: 4),
                St(0.08f, swept, Ease.In, Beat.Swing, least: 4),
                St(0.2f, With(swept, (ref Pose p) => { p.Drop = 6; p.Pitch = -52; }), Ease.Out, least: 2)),
                ArcherHome(rest, true, 1.2f));
        }

        // The one shot: drawn past the ear, and the recoil carries the whole body back over the sliding feet. Nothing moves
        // for a while after it but the bow, tipping forward out of an open hand as it goes on through the sky.
        static Clip ArcherSky(Pose rest)
        {
            var drawn = With(ArcherDrawn(rest, 1.3f, 4), (ref Pose p) => { p.Draw = 1.1f; p.HandR.F = -5; });
            var full = With(drawn, (ref Pose p) => { p.HandR.F = -6.4f; p.Drop = 4.6f; p.Lean = -4.4f; p.Twist = -80; p.Draw = 1.2f; p.Nod = 0.6f; });
            var loosed = With(ArcherLoosed(full, 6, 1), (ref Pose p) => { p.HandR = V(2, -9.5f, 11); p.HandL = V(-1.5f, 9, 10); p.Drop = 3; p.Lean = -3; p.Hop = 1.6f; });
            var thrown = With(loosed, (ref Pose p) =>
            {
                p.Hop = 0; p.Pitch = 34; p.HandL = V(-1.5f, 7.6f, 12.5f); p.HandR = V(4, -9, 12.5f); p.Lean = -6; p.Drop = 4.4f; p.FootL = V(-3.2f, 3.5f, 0); p.FootR = V(3.6f, -8.5f, 0);
            });
            var still = With(thrown, (ref Pose p) =>
            {
                p.Pitch = -6; p.HandL = V(-1.5f, 9.4f, 10); p.HandR = V(3, -9, 10.4f); p.Lean = -1; p.Drop = 4.8f; p.Nod = 0; p.Twist = -84;
            });
            return ArcherBuild(drawn, ArcherPart(
                St(0.06f, full, Ease.Out, Beat.Swing, least: 2),
                St(0.02f, With(full, (ref Pose p) => p.HandR.F = -6), least: 1),
                St(0.03f, loosed, Ease.Out, Beat.Strike, least: 1),
                St(0.08f, thrown, Ease.Out, Beat.Swing, least: 4),
                St(0.16f, still, Ease.Both, least: 5),
                St(0.5f, With(still, (ref Pose p) => { p.Pitch = -58; p.Drop = 4.4f; p.HandR.U = 9.6f; }), Ease.Both, least: 7),
                St(0.16f, With(still, (ref Pose p) => { p.Pitch = -60; p.Drop = 4.2f; p.HandR.U = 9.4f; }), least: 1),
                St(0.22f, With(rest, (ref Pose p) => { p.HandR = V(5.5f, 1, 5); p.HandL = V(-4.5f, 4, 6); p.Yaw = 14; p.Pitch = -40; p.Twist = -20; p.Nod = 1.2f; p.Lean = 0.4f; p.Drop = 1; p.FootL = V(-3, 2, 0); p.FootR = V(3, -2, 0); }), Ease.Both, least: 6),
                St(0.1f, With(rest, (ref Pose p) => { p.HandR = V(5.5f, 1, 4.8f); p.HandL = V(-4.8f, 3.6f, 5.6f); p.Yaw = 16; p.Pitch = -38; p.Twist = -18; p.Nod = 1.4f; p.Lean = 0.4f; p.Drop = 1.2f; p.FootL = V(-3, 2, 0); p.FootR = V(3, -2, 0); }), least: 1)),
                ArcherHome(rest, true, 1.1f));
        }

        // ---- The quiver ----

        static readonly Rgba ArcherHide = new Rgba(112, 72, 44), ArcherHideLight = new Rgba(156, 106, 64), ArcherBand = new Rgba(206, 166, 88),
            ArcherVane = new Rgba(236, 232, 214), ArcherVaneGreen = new Rgba(120, 188, 96);

        // Slung across the back from over the right shoulder to the left hip, three arrows' feathers standing out of it.
        // Asked for with a sword as well (Wears), and worn whatever is in hand: it is the ranger's, not the bow's.
        static partial void ArcherWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            const float back = 3.4f;
            float wide = 2 * ShoulderWide;
            float rx = (rig.ShoulderR.X - rig.ShoulderL.X) / wide, ry = (rig.ShoulderR.Depth - rig.ShoulderL.Depth) / wide;
            float fx = -ry, fy = rx;
            float mx = (rig.ShoulderR.X + rig.ShoulderL.X) / 2, my = (rig.ShoulderR.Y + rig.ShoulderL.Y) / 2, md = (rig.ShoulderR.Depth + rig.ShoulderL.Depth) / 2;
            (float X, float Y) At(float side, float down, float behind)
            {
                float gx = rx * side - fx * behind, gy = ry * side - fy * behind;
                return (mx + gx, my + down - gy * BodyDepth);
            }
            var image = new PixelImage(Size, Size);
            var low = At(-1.6f, 5, back);
            var mouth = At(2.4f, -0.8f, back);
            float dx = mouth.X - low.X, dy = mouth.Y - low.Y, length = MathF.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            dx /= length;
            dy /= length;
            Line(image, low.X, low.Y, mouth.X, mouth.Y, 1.05f, ArcherHide);
            Thin(image, low.X - 0.5f, low.Y - 0.5f, mouth.X - 0.5f, mouth.Y - 0.5f, ArcherHideLight);
            // The feathers past the mouth, a pixel apart, then the brass round the mouth over their shafts.
            for (int i = -1; i <= 1; i++)
            {
                float x = mouth.X + dx * 1.8f - dy * i * 1.1f, y = mouth.Y + dy * 1.8f + dx * i * 1.1f, more = i == 0 ? 1.6f : 0.8f;
                Thin(image, x, y, x + dx * more, y + dy * more, i == 0 ? ArcherVane : ArcherVaneGreen);
            }
            Dot(image, mouth.X, mouth.Y, ArcherBand);
            Dot(image, mouth.X - dy, mouth.Y + dx, ArcherBand);
            // Before the body only as they turn their back: from the side it stands out behind the shoulder.
            layers.Add((md - fy * 6 + 2.4f, 0, image));
        }
    }
}
