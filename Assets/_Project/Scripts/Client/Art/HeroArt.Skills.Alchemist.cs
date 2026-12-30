using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The alchemist's motions (Docs/PlayerMotion.md 4): a careful pair of hands. They stand straight with the weapon tucked
    // away under the left arm, whichever of the four it is, and the right hand is always about some bottle: held up to the
    // light, shaken by the ear, thrown a different way for each thing in it. After a throw they look to see what comes of
    // it, and then reach for the next. Nothing is struck with the weapon and nothing is prayed for.
    static partial class HeroArt
    {
        static bool AlchemistHeavy(HeroStyle style) => style == HeroStyle.Gun || style == HeroStyle.Cannon;

        // A bottle in the right hand, tipped ahead by so many degrees; none of it with -1.
        static void AlchemistHolds(ref Pose p, int kind, float tip = 0)
        {
            p.Vial = kind + 1;
            p.VialTip = tip;
        }

        // What shoots, tucked under the left arm with its nose up and out of the way of the liquid.
        static void AlchemistTuck(ref Pose p, HeroStyle style, float forward = 0.4f, float up = 6.2f)
        {
            bool heavy = AlchemistHeavy(style);
            p.HandL = V(-5.6f, forward, up);
            p.Yaw = heavy ? 18 : 98;
            p.Pitch = style == HeroStyle.Gun ? 34 : style == HeroStyle.Cannon ? 14 : 26;
        }

        // At ease: upright, the weight on one leg, a bottle turned in the light before the breast. With a gun or a cannon
        // both hands are on it, its nose to the sky.
        static Pose AlchemistEase(Pose rest, HeroStyle style) => With(rest, (ref Pose p) =>
        {
            p.Drop = 0.4f;
            p.Lean = -0.6f;
            p.Nod = 0.5f;
            p.FootL = V(-2.6f, -1.2f, 0);
            p.FootR = V(3.2f, 1.6f, 0);
            if (AlchemistHeavy(style))
            {
                p.Twist = 6;
                p.Pitch = style == HeroStyle.Gun ? 32 : 14;
                p.HandL.U += 0.6f;
                return;
            }
            p.Twist = 14;
            AlchemistTuck(ref p, style);
            p.HandR = V(3.4f, 5, 9.4f);
            AlchemistHolds(ref p, FlaskArt.Grand);
        });

        // Down to the belt at the hip for a bottle, the eyes going with the hand.
        static Pose AlchemistBelt(Pose rest, HeroStyle style) => With(rest, (ref Pose p) =>
        {
            p.Drop = 1.2f; p.Lean = 0.6f; p.Nod = 1.6f; p.Twist = -22; p.Head = -8; p.HandR = V(4.4f, 0.6f, 4.6f); AlchemistTuck(ref p, style, 1.4f);
            p.FootL = V(-2.8f, 1, 0); p.FootR = V(3.2f, -1, 0); AlchemistHolds(ref p, -1);
        });

        static Stage[] AlchemistPart(params Stage[] stages) => stages;

        // Home: the next bottle out of the belt, given a turn of the wrist and held up; with a gun, back to it with both hands.
        static Stage[] AlchemistHome(Pose rest, HeroStyle style, bool belt = true, float slow = 1)
        {
            var ease = AlchemistEase(rest, style);
            if (!belt || AlchemistHeavy(style)) return AlchemistPart(St(0.2f * slow, ease, Ease.Both, least: 5));
            var hand = AlchemistBelt(rest, style);
            return AlchemistPart(
                St(0.12f * slow, hand, Ease.Both, least: 4),
                St(0.05f, With(hand, (ref Pose p) => { p.HandR.U += 1; AlchemistHolds(ref p, FlaskArt.Grand, 50); }), Ease.Out, least: 1),
                St(0.16f * slow, ease, Ease.Both, least: 4));
        }

        static Clip AlchemistBuild(Pose from, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = true;
            return clip;
        }

        static partial void AlchemistClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            if (FamilyOf(style) != HeroWeapon.Bow) return;
            var ease = AlchemistEase(rest, style);
            switch (what)
            {
                case OwnStand: clip = Standing(ease); break;
                case OwnWalk: clip = AlchemistWalk(ease, AlchemistHeavy(style)); break;
                case OwnEase: clip = AlchemistBuild(rest, AlchemistHome(rest, style)); break;
                case OwnHurt:
                {
                    // Struck, they turn the bottle away from the blow and shield it with the whole body.
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.Drop = 3; p.Lean = -3; p.Shift = -1.4f; p.Nod = 1.4f; p.Shut = 1; p.Twist = 46; p.Head = -20; p.HandR = V(-1.4f, 3.4f, 7.4f); AlchemistTuck(ref p, style, 1.6f, 7);
                        p.FootR = V(3.6f, -3.4f, 0); p.FootL = V(-3.4f, 2.4f, 0);
                    });
                    clip = AlchemistBuild(ease, AlchemistPart(
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.09f, With(hit, (ref Pose p) => { p.Drop = 2.2f; p.Lean = -2; p.Shut = 0; }), least: 2),
                        St(0.13f, ease, Ease.Both, least: 5)));
                    break;
                }
                case OwnRoll: clip = AlchemistBuild(ease, AlchemistOver(rest, style), AlchemistPart(St(0.07f, With(ease, (ref Pose p) => p.Roll = 360), Ease.Out, Beat.Swing, least: 3))); break;
                case "acid_flask": clip = AlchemistAcid(rest, style); break;
                case "healing_flask": clip = AlchemistHeal(rest, style); break;
                case "power_flask": clip = AlchemistPower(rest, style); break;
                case "blast_vial": clip = AlchemistBlast(rest, style); break;
                case "haste_flask": clip = AlchemistHaste(rest, style); break;
                case "guard_flask": clip = AlchemistGuard(rest, style); break;
                case "spill_step": clip = AlchemistSpill(rest, style); break;
                case "first_aid": clip = AlchemistAid(rest, style); break;
                case "catalyst": clip = AlchemistCrush(rest, style); break;
                case "bouncing_vial": clip = AlchemistSkip(rest, style); break;
                case "sages_elixir": clip = AlchemistDrink(rest, style); break;
                case "grand_transmutation": clip = AlchemistWork(rest, style); break;
            }
        }

        // A brisk straight walk, the bottle carried level before them however the legs go: only the liquid swings in it.
        static Clip AlchemistWalk(Pose ease, bool heavy)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(2.4f, 3.4f * swing, MathF.Max(0, lift) * 1.9f);
                    p.FootL = V(-2.4f, -3.4f * swing, MathF.Max(0, -lift) * 1.9f);
                    p.Lean = 0.8f;
                    p.Drop = 0.2f + 0.8f * MathF.Abs(swing);
                    p.Nod = 0.2f;
                    p.Twist += -5 * swing;
                    if (heavy) return;
                    // Kept where it was: the hand gives back what the body drops.
                    p.HandR.U += 0.6f * MathF.Abs(swing);
                    p.VialTip = 16 * swing;
                    p.HandL.F += swing;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Over the shoulder, everything breakable hugged to the breast.
        static Stage[] AlchemistOver(Pose rest, HeroStyle style)
        {
            var dive = With(rest, (ref Pose p) =>
            {
                p.Roll = 60; p.Lean = 2.6f; p.Drop = 5; p.Nod = 2.5f; p.Twist = 34; p.HandR = V(-0.6f, 3.4f, 6.4f); p.HandL = V(-3.4f, 1.4f, 5.4f); p.Yaw = 170; p.Pitch = 62;
                p.FootR = V(2.4f, -2, 1); p.FootL = V(-2.4f, 0.5f, 0);
            });
            var tucked = With(dive, (ref Pose p) =>
            {
                p.Roll = 180; p.Lean = 0; p.Drop = 8.6f; p.Nod = 4.5f; p.Hop = 1.4f; p.HandR = V(0, 2.4f, 4); p.HandL = V(-2, 1.6f, 3.6f); p.FootR = V(1.5f, 1, 2); p.FootL = V(-1.5f, 1, 2);
            });
            return AlchemistPart(
                St(0.05f, dive, Ease.Out, Beat.Swing, least: 2),
                St(0.08f, tucked, Ease.Even, Beat.Swing, least: 4),
                St(0.08f, With(tucked, (ref Pose p) => { p.Roll = 300; p.Drop = 7.4f; p.Hop = 0; p.Nod = 4; p.FootR = V(2.4f, 1.5f, 0.5f); p.FootL = V(-2.4f, 0, 0.5f); }), Ease.Even, Beat.Swing, least: 4));
        }

        // ---- What is thrown (it leaves the hand 0.1 to 0.12 s in) ----

        // The acid: at arm's length the whole time. Flicked away from over the shoulder with the face turned from it, and
        // the fingers shaken off after, twice.
        static Clip AlchemistAcid(Pose rest, HeroStyle style)
        {
            var far = With(rest, (ref Pose p) =>
            {
                p.Drop = 0.8f; p.Lean = -1.6f; p.Twist = -46; p.Head = 30; p.HandR = V(6.8f, -1, 13); AlchemistTuck(ref p, style, 2); AlchemistHolds(ref p, FlaskArt.Acid, -30); p.FootL = V(-3, 2.6f, 0); p.FootR = V(3.4f, -2.8f, 0);
            });
            var flicked = With(rest, (ref Pose p) =>
            {
                p.Drop = 1.4f; p.Lean = 1.2f; p.Nod = 0.8f; p.Twist = 26; p.Head = -46; p.Shut = 1; p.HandR = V(2.4f, 9.6f, 10.6f); AlchemistTuck(ref p, style, -1.6f); AlchemistHolds(ref p, -1); p.FootL = V(-3, 2.6f, 0); p.FootR = V(3.4f, -2.8f, 0);
            });
            var shook = With(flicked, (ref Pose p) => { p.Shut = 0; p.Twist = -6; p.Head = 8; p.HandR = V(6.6f, 2.6f, 4.6f); p.Lean = 0; p.Nod = 1.2f; });
            return AlchemistBuild(far, AlchemistPart(
                St(0.05f, With(far, (ref Pose p) => { p.HandR = V(6.4f, -3, 14); p.Twist = -56; p.VialTip = -60; }), Ease.Out, Beat.Swing, least: 1),
                St(0.05f, flicked, Ease.In, Beat.Strike, least: 3),
                St(0.12f, With(flicked, (ref Pose p) => { p.HandR.F = 10; p.HandR.U = 9.4f; p.Drop = 1.8f; }), Ease.Out, least: 2),
                St(0.06f, shook, Ease.Both, Beat.Swing, least: 3),
                St(0.04f, With(shook, (ref Pose p) => { p.HandR.S = 4.4f; p.HandR.U = 5.6f; }), Ease.Both, least: 1),
                St(0.04f, shook, Ease.Both, least: 1)),
                AlchemistHome(rest, style));
        }

        // The balm: handed to them. Swung up underarm with a step after it, the palm left open to the one it is for.
        static Clip AlchemistHeal(Pose rest, HeroStyle style)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.Drop = 2.4f; p.Lean = 0.6f; p.Twist = -40; p.Nod = 0.4f; p.HandR = V(4.8f, -5.2f, 5.4f); AlchemistTuck(ref p, style, 2); AlchemistHolds(ref p, FlaskArt.Heal, -40); p.FootL = V(-2.8f, 2.4f, 0); p.FootR = V(3, -3, 0);
            });
            var given = With(rest, (ref Pose p) =>
            {
                p.Drop = 0.6f; p.Lean = 2.6f; p.Nod = -0.8f; p.Twist = 30; p.HandR = V(2, 9.4f, 12.4f); AlchemistTuck(ref p, style, -1.6f); AlchemistHolds(ref p, -1); p.FootR = V(2.8f, 4.4f, 0); p.FootL = V(-2.8f, -3.6f, 0.8f);
            });
            var open = With(given, (ref Pose p) => { p.Drop = 1.4f; p.Lean = 1.8f; p.Nod = 0; p.HandR = V(3.4f, 8.6f, 8.6f); p.Twist = 16; p.FootL.U = 0; });
            return AlchemistBuild(low, AlchemistPart(
                St(0.04f, With(low, (ref Pose p) => { p.HandR.F = -6; p.HandR.U = 6; p.Drop = 3; }), Ease.Out, Beat.Swing, least: 1),
                St(0.06f, given, Ease.In, Beat.Strike, least: 4),
                St(0.1f, With(given, (ref Pose p) => { p.HandR.U = 13.4f; p.Nod = -1.2f; }), Ease.Out, least: 2),
                St(0.12f, open, Ease.Both, Beat.Swing, least: 3),
                St(0.12f, With(open, (ref Pose p) => { p.HandR.U = 8.2f; p.Drop = 1.8f; }), Ease.Out, least: 1)),
                AlchemistHome(rest, style));
        }

        // The draught of power: hurled down from as high as it goes with a stamp under it, and the fist drawn up after.
        static Clip AlchemistPower(Pose rest, HeroStyle style)
        {
            var high = With(rest, (ref Pose p) =>
            {
                p.Drop = -0.6f; p.Hop = 1.4f; p.Lean = -3; p.Nod = -0.8f; p.Twist = -40; p.HandR = V(3, -3.4f, 17); AlchemistTuck(ref p, style, 3, 7); AlchemistHolds(ref p, FlaskArt.Power, -70); p.FootR = V(3, -3, 0); p.FootL = V(-3, 4.4f, 3.6f);
            });
            var hurled = With(rest, (ref Pose p) =>
            {
                p.Drop = 4.4f; p.Lean = 5; p.Nod = 0.8f; p.Twist = 46; p.HandR = V(-0.6f, 9.8f, 5.4f); AlchemistTuck(ref p, style, -3.4f, 7.4f); AlchemistHolds(ref p, -1); p.FootL = V(-3.6f, 5.4f, 0); p.FootR = V(3.4f, -4.6f, 0);
            });
            var fist = With(hurled, (ref Pose p) => { p.Drop = 2.4f; p.Lean = -0.6f; p.Nod = -0.8f; p.Twist = -18; p.HandR = V(4.6f, 4.2f, 13.2f); AlchemistTuck(ref p, style, 1); });
            return AlchemistBuild(high, AlchemistPart(
                St(0.06f, With(high, (ref Pose p) => { p.HandR.F = -4.6f; p.Lean = -3.8f; p.Hop = 2; }), Ease.Out, Beat.Swing, least: 1),
                St(0.06f, hurled, Ease.In, Beat.Strike, least: 4),
                St(0.12f, With(hurled, (ref Pose p) => { p.Drop = 5; p.HandR.U = 4.4f; }), Ease.Out, least: 2),
                St(0.09f, fist, Ease.In, Beat.Swing, least: 4),
                St(0.16f, With(fist, (ref Pose p) => { p.HandR.U = 14; p.Drop = 1.8f; }), Ease.Out, least: 2)),
                AlchemistHome(rest, style));
        }

        // The one that must not be shaken, shaken: twice by the ear; thrown; and down behind an arm till it has gone off.
        static Clip AlchemistBlast(Pose rest, HeroStyle style)
        {
            var ear = With(rest, (ref Pose p) =>
            {
                p.Drop = 0.6f; p.Lean = -0.8f; p.Twist = -20; p.Head = -18; p.HandR = V(5.4f, 2, 14.4f); AlchemistTuck(ref p, style); AlchemistHolds(ref p, FlaskArt.Blast, 30); p.FootL = V(-3, 2.4f, 0); p.FootR = V(3.2f, -2.4f, 0);
            });
            var thrown = With(rest, (ref Pose p) =>
            {
                p.Drop = 2; p.Lean = 4; p.Twist = 40; p.HandR = V(0.8f, 10, 11.6f); AlchemistTuck(ref p, style, -3, 7); AlchemistHolds(ref p, -1); p.FootL = V(-3.2f, 4.4f, 0); p.FootR = V(3.2f, -4, 0.8f);
            });
            var hid = With(rest, (ref Pose p) =>
            {
                p.Drop = 5.4f; p.Lean = -2.8f; p.Nod = 2; p.Twist = 58; p.Head = -14; p.Shut = 1; p.HandR = V(-0.6f, 5.4f, 13.4f); AlchemistTuck(ref p, style, -1, 5); p.FootL = V(-3.8f, 3.4f, 0); p.FootR = V(3.8f, -3.4f, 0); AlchemistHolds(ref p, -1);
            });
            return AlchemistBuild(ear, AlchemistPart(
                St(0.03f, With(ear, (ref Pose p) => { p.HandR.U = 11; p.VialTip = -30; }), Ease.Even, Beat.Swing, least: 1),
                St(0.03f, With(ear, (ref Pose p) => { p.HandR.U = 15.4f; p.HandR.F = -1; p.Twist = -36; }), Ease.Even, Beat.Swing, least: 1),
                St(0.06f, thrown, Ease.In, Beat.Strike, least: 3),
                St(0.09f, With(thrown, (ref Pose p) => { p.HandR.U = 10; p.Lean = 4.4f; }), Ease.Out, least: 1),
                St(0.08f, hid, Ease.Both, Beat.Swing, least: 4),
                St(0.24f, With(hid, (ref Pose p) => p.Drop = 6), Ease.Out, least: 2),
                St(0.08f, With(hid, (ref Pose p) => { p.Shut = 0; p.Drop = 3.6f; p.Nod = -0.6f; p.HandR.U = 9; p.Twist = 30; }), Ease.Out, least: 3)),
                AlchemistHome(rest, style));
        }

        // Haste: once round on the ball of the foot, and it goes off the turn; they come out of it on their toes.
        static Clip AlchemistHaste(Pose rest, HeroStyle style)
        {
            var wound = With(rest, (ref Pose p) =>
            {
                p.Pivot = -110; p.Drop = 2; p.Lean = 0.4f; p.Twist = -26; p.HandR = V(8.2f, -1.6f, 8.4f); AlchemistTuck(ref p, style, 1.4f, 7); AlchemistHolds(ref p, FlaskArt.Haste, -20); p.FootL = V(-2, 1, 0); p.FootR = V(2.4f, -2, 1);
            });
            var slung = With(wound, (ref Pose p) => { p.Pivot = 0; p.Drop = -0.4f; p.Hop = 1; p.Twist = 10; p.Lean = 1.6f; p.HandR = V(5.4f, 8.8f, 10); AlchemistHolds(ref p, -1); p.FootR = V(2.2f, 2, 1.6f); });
            var round = With(slung, (ref Pose p) => { p.Pivot = 200; p.Twist = 24; p.HandR = V(8, 1, 11.4f); p.Hop = 2; p.FootL = V(-1.6f, 0, 0.4f); p.FootR = V(2, -1.6f, 2.4f); });
            var toes = With(rest, (ref Pose p) =>
            {
                p.Pivot = 360; p.Drop = -1; p.Hop = 0.4f; p.Lean = 0.6f; p.Nod = -0.8f; p.Twist = -20; p.HandR = V(7.4f, 2.4f, 13.6f); AlchemistTuck(ref p, style, 1.4f, 7); AlchemistHolds(ref p, -1); p.FootL = V(-1.6f, 0.6f, 0); p.FootR = V(2, -2.4f, 1);
            });
            return AlchemistBuild(wound, AlchemistPart(
                St(0.1f, slung, Ease.In, Beat.Strike, least: 5),
                St(0.11f, round, Ease.Even, Beat.Swing, least: 5),
                St(0.09f, toes, Ease.Out, Beat.Swing, least: 5),
                St(0.2f, With(toes, (ref Pose p) => { p.HandR.U = 14.4f; p.Drop = -1.4f; p.Hop = 0; }), Ease.Out, least: 2)),
                AlchemistPart(St(0.2f, With(AlchemistEase(rest, style), (ref Pose p) => p.Pivot = 360), Ease.Both, least: 5)));
        }

        // Guarding: held up in the flat of the hand for all to see, dashed down; and planted wide, the open palm held out
        // against whatever comes, leaning into it as the wall sets.
        static Clip AlchemistGuard(Pose rest, HeroStyle style)
        {
            var up = With(rest, (ref Pose p) =>
            {
                p.Drop = -0.4f; p.Lean = -1.4f; p.Nod = -1; p.Twist = -12; p.HandR = V(3.4f, 1, 17.4f); AlchemistTuck(ref p, style, 0.6f, 7); AlchemistHolds(ref p, FlaskArt.Guard); p.FootL = V(-3.4f, 1.6f, 0); p.FootR = V(3.4f, -1.6f, 0);
            });
            var dashed = With(rest, (ref Pose p) =>
            {
                p.Drop = 3.6f; p.Lean = 3.8f; p.Nod = 0.8f; p.Twist = 22; p.HandR = V(3, 8.6f, 5); AlchemistTuck(ref p, style, -2.4f, 7); AlchemistHolds(ref p, -1); p.FootL = V(-4.4f, 3, 0); p.FootR = V(4.4f, -3, 0);
            });
            var held = With(dashed, (ref Pose p) => { p.Drop = 3; p.Lean = -1.6f; p.Nod = 0; p.Twist = -30; p.HandR = V(4.6f, 7.4f, 13); AlchemistTuck(ref p, style, 3); });
            var leant = With(held, (ref Pose p) => { p.Drop = 4; p.Lean = 2.6f; p.HandR = V(3.6f, 9.4f, 11.6f); p.Twist = -8; });
            return AlchemistBuild(up, AlchemistPart(
                St(0.06f, With(up, (ref Pose p) => { p.HandR.U = 18.4f; p.Lean = -2; }), Ease.Out, Beat.Swing, least: 1),
                St(0.06f, dashed, Ease.In, Beat.Strike, least: 4),
                St(0.08f, With(dashed, (ref Pose p) => p.Drop = 4.4f), Ease.Out, least: 1),
                St(0.08f, held, Ease.Both, Beat.Swing, least: 4),
                St(0.12f, leant, Ease.In, least: 3),
                St(0.24f, With(leant, (ref Pose p) => { p.Drop = 4.6f; p.HandR.F = 9.8f; }), Ease.Out, least: 2)),
                AlchemistHome(rest, style));
        }

        // The spill: away at a low run with the open bottle poured out behind, a heel dragged through it, and round at the
        // end of it to see how it lies.
        static Clip AlchemistSpill(Pose rest, HeroStyle style)
        {
            var pour = With(rest, (ref Pose p) =>
            {
                p.Drop = 3.4f; p.Lean = 4.6f; p.Twist = -44; p.HandR = V(6.4f, -6, 6.4f); AlchemistTuck(ref p, style, 2.4f, 7); AlchemistHolds(ref p, FlaskArt.Grand, -130); p.FootL = V(-2.6f, 5, 0); p.FootR = V(2.8f, -5, 1.4f);
            });
            var stride = With(pour, (ref Pose p) => { p.HandR = V(3, -7, 5.6f); p.Twist = -30; p.FootL = V(-2.6f, -4.6f, 1.6f); p.FootR = V(2.8f, 5.2f, 0); p.Drop = 2.8f; });
            var again = With(pour, (ref Pose p) => { p.HandR = V(8, -4.4f, 5.6f); p.Twist = -56; p.Drop = 3.8f; });
            var turned = With(rest, (ref Pose p) =>
            {
                p.Pivot = -58; p.Drop = 3; p.Lean = -2; p.Twist = -28; p.Head = -30; p.HandR = V(6.6f, 1.4f, 8.6f); AlchemistTuck(ref p, style, 1); AlchemistHolds(ref p, FlaskArt.Grand, 30); p.FootL = V(-3.8f, 3, 0); p.FootR = V(3.8f, -3, 0);
            });
            return AlchemistBuild(pour, AlchemistPart(
                St(0.04f, With(pour, (ref Pose p) => { p.HandR.F = -7; p.Lean = 5.2f; }), Ease.Out, Beat.Strike, least: 1),
                St(0.09f, stride, Ease.Even, Beat.Swing, least: 4),
                St(0.09f, again, Ease.Even, Beat.Swing, least: 4),
                St(0.09f, turned, Ease.Out, Beat.Swing, least: 4),
                St(0.24f, With(turned, (ref Pose p) => { p.Drop = 3.6f; p.VialTip = 0; p.HandR.U = 9.6f; }), Ease.Out, least: 3)),
                AlchemistHome(rest, style, false));
        }

        // First aid: the cork out with the teeth, and thrown straight and hard; the arm stays out after it, and only when
        // it has been drunk do they let the breath go and nod.
        static Clip AlchemistAid(Pose rest, HeroStyle style)
        {
            var teeth = With(rest, (ref Pose p) =>
            {
                p.Drop = 1.4f; p.Lean = 0.6f; p.Nod = 0.8f; p.Twist = -10; p.HandR = V(1.4f, 5, 13.2f); AlchemistTuck(ref p, style, 1); AlchemistHolds(ref p, FlaskArt.Aid, 60); p.FootL = V(-3, 2, 0); p.FootR = V(3.2f, -2, 0);
            });
            var sent = With(rest, (ref Pose p) =>
            {
                p.Drop = 3; p.Lean = 4.4f; p.Twist = 44; p.HandR = V(0.8f, 11, 10.4f); AlchemistTuck(ref p, style, -3.4f, 7); AlchemistHolds(ref p, -1); p.FootR = V(3, -5, 0.4f); p.FootL = V(-3.2f, 5.4f, 0);
            });
            var kept = With(sent, (ref Pose p) => { p.Drop = 2.4f; p.Lean = 3; p.HandR = V(2.2f, 10.2f, 10.8f); p.Twist = 30; p.FootR.U = 0; });
            var eased = With(rest, (ref Pose p) =>
            {
                p.Drop = 2.2f; p.Lean = -0.6f; p.Nod = 1.8f; p.Twist = 6; p.HandR = V(2.4f, 4.4f, 7.4f); AlchemistTuck(ref p, style); AlchemistHolds(ref p, -1); p.FootL = V(-3, 2, 0); p.FootR = V(3.2f, -2, 0);
            });
            return AlchemistBuild(teeth, AlchemistPart(
                St(0.05f, With(teeth, (ref Pose p) => { p.HandR = V(5.4f, -0.6f, 13.6f); p.Twist = -40; p.Head = 20; p.Nod = -0.6f; p.VialTip = -20; }), Ease.Out, Beat.Swing, least: 2),
                St(0.05f, sent, Ease.In, Beat.Strike, least: 3),
                St(0.12f, kept, Ease.Out, least: 2),
                St(0.36f, With(kept, (ref Pose p) => { p.Drop = 2.8f; p.HandR.U = 11.4f; p.Nod = -0.6f; }), Ease.Both, least: 4),
                St(0.14f, eased, Ease.Both, Beat.Swing, least: 4),
                St(0.12f, With(eased, (ref Pose p) => { p.Nod = 0.4f; p.Drop = 1.8f; }), Ease.Both, least: 1)),
                AlchemistHome(rest, style));
        }

        // The catalyst: the stone crushed in the fist over the head, both feet leaving the floor with it, and the powder
        // flung round in one wide sweep; then the hand turned up, lifting everything that lies there to the boil.
        static Clip AlchemistCrush(Pose rest, HeroStyle style)
        {
            var held = With(rest, (ref Pose p) =>
            {
                p.Drop = 1.6f; p.Lean = -1; p.Nod = -1.4f; p.Twist = -14; p.HandR = V(3, 2.6f, 16.4f); AlchemistTuck(ref p, style, 1, 7); AlchemistHolds(ref p, -1); p.FootL = V(-3.2f, 1.6f, 0); p.FootR = V(3.2f, -1.6f, 0);
            });
            var crushed = With(held, (ref Pose p) => { p.Drop = -0.6f; p.Hop = 1.6f; p.HandR = V(2.2f, 1.6f, 18); p.Lean = -2; p.Shut = 1; });
            var flung = With(rest, (ref Pose p) =>
            {
                p.Pivot = 30; p.Drop = 4.4f; p.Lean = 2.6f; p.Twist = 52; p.HandR = V(-2.4f, 9, 7.4f); AlchemistTuck(ref p, style, -4, 7.4f); AlchemistHolds(ref p, -1); p.FootL = V(-4, 2.6f, 0); p.FootR = V(4, -2.6f, 0);
            });
            var wide = With(flung, (ref Pose p) => { p.Pivot = -24; p.Twist = -48; p.HandR = V(9.8f, 1.6f, 8.6f); p.Drop = 3.6f; p.Lean = 0.6f; AlchemistTuck(ref p, style, 3, 7); });
            var lifts = With(wide, (ref Pose p) => { p.Pivot = 0; p.Twist = -20; p.Drop = 0.6f; p.Lean = -3.4f; p.Nod = -1.4f; p.HandR = V(7, 4, 15.4f); });
            return AlchemistBuild(held, AlchemistPart(
                St(0.1f, crushed, Ease.In, Beat.Strike, least: 3),
                St(0.04f, With(crushed, (ref Pose p) => p.Shut = 0), least: 1),
                St(0.07f, flung, Ease.In, Beat.Swing, least: 4),
                St(0.09f, wide, Ease.Both, Beat.Swing, least: 5),
                St(0.08f, With(wide, (ref Pose p) => { p.Drop = 5; p.HandR.U = 6; }), Ease.Out, least: 2),
                St(0.14f, lifts, Ease.In, Beat.Swing, least: 4),
                St(0.3f, With(lifts, (ref Pose p) => { p.HandR.U = 16.8f; p.Lean = -4; }), Ease.Out, least: 3)),
                AlchemistHome(rest, style));
        }

        // The skipping vial: like a stone over water, off a bent knee, the arm no higher than the hip; and the hand up over
        // the eyes to count the skips.
        static Clip AlchemistSkip(Pose rest, HeroStyle style)
        {
            var back = With(rest, (ref Pose p) =>
            {
                p.Drop = 5; p.Lean = 1; p.Shift = 1.6f; p.Twist = -62; p.Head = 40; p.HandR = V(8.6f, -4.4f, 5); AlchemistTuck(ref p, style, 3, 7); AlchemistHolds(ref p, FlaskArt.Bounce, -90); p.FootL = V(-3.4f, 4.4f, 0); p.FootR = V(4, -3.6f, 0);
            });
            var let = With(back, (ref Pose p) => { p.Drop = 5.8f; p.Lean = 3.4f; p.Twist = 8; p.Head = 0; p.HandR = V(6.4f, 8.4f, 4); AlchemistHolds(ref p, -1); });
            var across = With(let, (ref Pose p) => { p.Drop = 4.4f; p.Twist = 58; p.Head = -40; p.Shift = -1; p.HandR = V(-4, 7.4f, 7.4f); AlchemistTuck(ref p, style, -4, 7.4f); p.FootR = V(3.2f, -3, 1); });
            var looks = With(rest, (ref Pose p) =>
            {
                p.Drop = -0.4f; p.Lean = 1.8f; p.Nod = -0.6f; p.Twist = -8; p.HandR = V(3, 4.8f, 16); AlchemistTuck(ref p, style); AlchemistHolds(ref p, -1); p.FootL = V(-2.6f, 2.6f, 0); p.FootR = V(2.8f, -2.4f, 0.8f);
            });
            return AlchemistBuild(back, AlchemistPart(
                St(0.05f, With(back, (ref Pose p) => { p.HandR.F = -6; p.Twist = -70; p.Drop = 5.6f; }), Ease.Out, Beat.Swing, least: 1),
                St(0.05f, let, Ease.In, Beat.Strike, least: 4),
                St(0.06f, across, Ease.Out, Beat.Swing, least: 4),
                St(0.12f, With(across, (ref Pose p) => { p.Twist = 64; p.Drop = 5; }), Ease.Out, least: 2),
                St(0.12f, looks, Ease.Both, Beat.Swing, least: 5),
                St(0.14f, With(looks, (ref Pose p) => { p.Head = 14; p.Lean = 2.4f; }), Ease.Both, least: 2),
                St(0.14f, With(looks, (ref Pose p) => { p.Head = -14; p.Lean = 2.4f; }), Ease.Both, least: 3)),
                AlchemistHome(rest, style));
        }

        // ---- The two great works ----

        // The sage's elixir: drained in one with the head right back; the empty one held up to be filled, higher and higher
        // till they stand on their toes with it (the great flask behind goes up with the hand, 0.62 s); tipped (1 s); and
        // down on the knee under what comes down (1.18 s). They get up slowly, the arm out to everyone it is for.
        static Clip AlchemistDrink(Pose rest, HeroStyle style)
        {
            var lips = With(rest, (ref Pose p) =>
            {
                p.Drop = 1.4f; p.Lean = 0; p.Twist = 0; p.HandR = V(1, 4.8f, 11.4f); AlchemistTuck(ref p, style, 1); AlchemistHolds(ref p, FlaskArt.Grand, 40); p.FootL = V(-3.2f, 1.6f, 0); p.FootR = V(3.2f, -1.6f, 0);
            });
            var drunk = With(lips, (ref Pose p) => { p.Drop = 0.6f; p.Lean = -3.4f; p.Nod = -2.6f; p.HandR = V(0.4f, 3.4f, 15.6f); p.Twist = 12; p.Shut = 1; p.VialTip = 140; });
            var wiped = With(lips, (ref Pose p) => { p.Drop = 3; p.Lean = 1.6f; p.Nod = 1.4f; p.Twist = -30; p.Shut = 0; p.HandR = V(6.4f, 2.4f, 7); p.VialTip = 0; });
            var up = With(lips, (ref Pose p) => { p.Drop = -0.8f; p.Lean = -2; p.Nod = -2; p.Twist = -10; p.HandR = V(3, 1.6f, 18.4f); p.VialTip = 0; p.FootL = V(-2.4f, 1.6f, 0); p.FootR = V(2.4f, -1.6f, 0); });
            var top = With(up, (ref Pose p) => { p.Drop = -1.6f; p.HandR.U = 20; p.Lean = -2.8f; p.Nod = -2.4f; p.Hop = 0.6f; });
            var tipped = With(top, (ref Pose p) => { p.Hop = 0; p.HandR = V(1.6f, 4.6f, 18); p.VialTip = 130; p.Lean = -1.4f; });
            var under = With(rest, (ref Pose p) =>
            {
                p.Drop = 7; p.Lean = 3.4f; p.Nod = 2; p.Shut = 1; p.Twist = 18; p.HandR = V(4.8f, 5, 2.4f); AlchemistTuck(ref p, style, -1.6f, 6); AlchemistHolds(ref p, -1); p.FootL = V(-4, 4.4f, 0); p.FootR = V(4, -4.4f, 0);
            });
            var all = With(rest, (ref Pose p) =>
            {
                p.Drop = 0.4f; p.Lean = -2; p.Nod = -1.4f; p.Twist = -26; p.HandR = V(8.6f, 4.4f, 12.6f); AlchemistTuck(ref p, style, 2.4f, 7); AlchemistHolds(ref p, -1); p.FootL = V(-3.6f, 2, 0); p.FootR = V(3.6f, -2, 0);
            });
            return AlchemistBuild(lips, AlchemistPart(
                St(0.06f, drunk, Ease.Out, Beat.Strike, least: 3),
                St(0.2f, With(drunk, (ref Pose p) => { p.Lean = -4.2f; p.Nod = -3; p.HandR.U = 16.6f; }), Ease.Out, least: 3),
                St(0.1f, wiped, Ease.Both, Beat.Swing, least: 4),
                St(0.12f, With(wiped, (ref Pose p) => p.Drop = 3.8f), Ease.Out, least: 2),
                St(0.14f, up, Ease.In, Beat.Swing, least: 5),
                St(0.32f, top, Ease.Out, least: 4),
                St(0.14f, tipped, Ease.In, Beat.Swing, least: 4),
                St(0.1f, under, Ease.In, Beat.Strike, least: 5),
                St(0.4f, With(under, (ref Pose p) => { p.Drop = 7.8f; p.Nod = 2.4f; }), Ease.Out, least: 4),
                St(0.34f, all, Ease.Both, Beat.Swing, least: 7),
                St(0.5f, With(all, (ref Pose p) => { p.HandR.U = 14; p.Lean = -2.6f; p.Twist = -34; }), Ease.Out, least: 4)),
                AlchemistHome(rest, style, true, 1.3f));
        }

        // The great transmutation: heaved up in a high arc from below, and at once down on the knee, the chalk going round
        // on the floor before them; the palm flat on it as the bottle breaks (0.5 s); the arm raised as the stone comes up
        // out of the work (1.5 s); and shut in the fist when it is spent (2.1 s).
        static Clip AlchemistWork(Pose rest, HeroStyle style)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.Drop = 4.4f; p.Lean = 2; p.Twist = -50; p.HandR = V(5.4f, -5.4f, 4); AlchemistTuck(ref p, style, 3, 7); AlchemistHolds(ref p, FlaskArt.Grand, -50); p.FootL = V(-3.4f, 4, 0); p.FootR = V(3.4f, -4, 0);
            });
            var heaved = With(rest, (ref Pose p) =>
            {
                p.Drop = -1; p.Hop = 2; p.Lean = -2; p.Nod = -1.8f; p.Twist = 24; p.HandR = V(2.4f, 6.4f, 18.4f); AlchemistTuck(ref p, style, -2, 7); AlchemistHolds(ref p, -1); p.FootL = V(-2.8f, 2, 0.6f); p.FootR = V(2.8f, -2.4f, 1.6f);
            });
            Pose Chalk(float side, float ahead, float twist) => With(rest, (ref Pose p) =>
            {
                p.Drop = 7; p.Lean = 4.4f; p.Nod = 1.8f; p.Twist = twist; p.HandR = V(side, ahead, 0.8f); AlchemistTuck(ref p, style, -1.6f, 6); AlchemistHolds(ref p, -1); p.FootL = V(-3.8f, 4, 0); p.FootR = V(3.8f, -4.6f, 0);
            });
            var palm = With(Chalk(1.6f, 7.4f, 24), (ref Pose p) => { p.Drop = 7.8f; p.HandR.U = 0.4f; });
            var calls = With(rest, (ref Pose p) =>
            {
                p.Drop = 1; p.Lean = -3; p.Nod = -1.6f; p.Twist = -22; p.HandR = V(5, 5.4f, 15.6f); AlchemistTuck(ref p, style, 2.4f, 7); AlchemistHolds(ref p, -1); p.FootL = V(-3.8f, 3, 0); p.FootR = V(3.8f, -3, 0);
            });
            var shut = With(calls, (ref Pose p) => { p.Drop = 4; p.Lean = 1.6f; p.Nod = 0.8f; p.Twist = 20; p.HandR = V(2.6f, 5.4f, 8); });
            return AlchemistBuild(low, AlchemistPart(
                St(0.04f, With(low, (ref Pose p) => { p.Drop = 5.2f; p.HandR.F = -6.4f; }), Ease.Out, Beat.Swing, least: 1),
                St(0.07f, heaved, Ease.In, Beat.Strike, least: 4),
                St(0.08f, With(heaved, (ref Pose p) => { p.HandR.U = 19; p.Hop = 2.4f; }), Ease.Out, least: 2),
                St(0.09f, Chalk(7, 4, -30), Ease.In, Beat.Swing, least: 4),
                St(0.08f, Chalk(3, 9, 10), Ease.Even, Beat.Swing, least: 3),
                St(0.08f, Chalk(-3.4f, 6.4f, 46), Ease.Even, Beat.Swing, least: 3),
                St(0.06f, palm, Ease.In, Beat.Strike, least: 3),
                St(0.6f, With(palm, (ref Pose p) => { p.Drop = 8.4f; p.Nod = 0.6f; }), Ease.Out, least: 5),
                St(0.34f, calls, Ease.Both, Beat.Swing, least: 7),
                St(0.5f, With(calls, (ref Pose p) => { p.Lean = -4.4f; p.HandR.U = 18; p.Drop = 0; }), Ease.Out, least: 4),
                St(0.08f, shut, Ease.In, Beat.Strike, least: 4),
                St(0.34f, With(shut, (ref Pose p) => { p.Drop = 4.8f; p.Nod = 0; }), Ease.Out, least: 3)),
                AlchemistHome(rest, style, true, 1.3f));
        }

        // ---- What they wear ----

        static readonly Rgba AlchemistBrass = new Rgba(206, 160, 78), AlchemistBrassLight = new Rgba(248, 218, 142), AlchemistBrassDark = new Rgba(122, 82, 44),
            AlchemistStrap = new Rgba(104, 70, 52), AlchemistStrapLight = new Rgba(150, 104, 72), AlchemistStrapDark = new Rgba(64, 44, 42),
            AlchemistGlassLight = new Rgba(226, 250, 248), AlchemistGlassDark = new Rgba(58, 104, 112),
            AlchemistCoat = new Rgba(236, 238, 228), AlchemistCoatShade = new Rgba(172, 186, 190);

        // Goggles pushed up on the brow: from before, turned half, from the side, half from behind, from behind (the strap).
        static readonly string[][] AlchemistGoggles =
        {
            new[] { "..bbb..bbb..", "SbWGbssbWGbS", ".bGgb..bGgb.", "..ddd..ddd.." },
            new[] { "...bbb.bbb..", "SSbWGbsbWGb.", "..bGgb.bGgb.", "...ddd.ddd.." },
            new[] { ".......bbb..", "SSSSSSbbWGb.", ".......bGgb.", "........ddd." },
            new[] { "............", ".SSSSSSSSbb.", "..sssssssdb.", "............" },
            new[] { "............", ".SSSSSSSSSS.", "..ssssssss..", "............" }
        };

        // A white collar turned up; a belt of three glasses across the breast (acid, balm and power, as the first three are
        // learned); a flask as big as a head on the back, brass-bound, bubbling; goggles on the brow; and the bottle in hand.
        static partial void AlchemistWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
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
            var teal = SkillFxArt.Ramp(FxRamp.Elixir);

            // The flask on the back: round, half full, its neck standing up over the left shoulder.
            var tank = new PixelImage(Size, Size);
            var hub = At(-0.4f, 3.4f, 3.6f);
            var neck = At(-1.4f, -1.4f, 3.8f);
            Line(tank, hub.X, hub.Y - 2, neck.X, neck.Y, 1, AlchemistGlassDark);
            Dot(tank, neck.X, neck.Y, AlchemistGlassLight);
            Line(tank, neck.X - 0.6f, neck.Y - 1.4f, neck.X + 0.6f, neck.Y - 1.4f, 0.7f, AlchemistBrass);
            for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float d = MathF.Sqrt(x * x * 1.08f + y * y);
                    if (d > 4.3f) continue;
                    Rgba c = d > 3.3f ? y < -1 && x < 1 ? AlchemistGlassLight : AlchemistGlassDark
                        : y < -1 ? new Rgba(150, 204, 206) : y == -1 ? teal[3] : x < 0 ? teal[2] : teal[1];
                    Dot(tank, hub.X + x, hub.Y + y, c);
                }
            Dot(tank, hub.X - 1, hub.Y + 1, teal[3]);
            Dot(tank, hub.X + 1, hub.Y, teal[3]);
            for (int k = -3; k <= 3; k++) Dot(tank, hub.X + k, hub.Y + 3, k < 0 ? AlchemistBrassLight : k == 3 ? AlchemistBrassDark : AlchemistBrass);
            layers.Add((md - fy * 6 + 2.4f, 0, tank));

            // The collar of the coat, and the belt with its three glasses.
            var chest = new PixelImage(Size, Size);
            for (int i = -4; i <= 4; i++)
            {
                var back = At(i * 1.1f, -0.6f, 0.9f);
                Dot(chest, back.X, back.Y, AlchemistCoatShade);
                if (Math.Abs(i) == 4 || Math.Abs(i) == 3)
                {
                    var front = At(i * 1.1f, 0.2f, -0.8f);
                    Line(chest, front.X, front.Y - 0.6f, front.X, front.Y + 1, 0.5f, i > 0 ? AlchemistCoat : AlchemistCoatShade);
                }
            }
            for (int i = 0; i <= 12; i++)
            {
                float u = i / 12f;
                var on = At(-4.2f + 8 * u, 0.4f + 6 * u, -1.3f);
                Line(chest, on.X, on.Y, on.X, on.Y + 0.6f, 0.6f, i % 4 == 0 ? AlchemistStrapLight : AlchemistStrap);
                Dot(chest, on.X, on.Y + 1.4f, AlchemistStrapDark);
            }
            for (int i = 0; i < 3; i++)
            {
                var r = SkillFxArt.Ramp(FlaskArt.RampOf(i));
                var on = At(-2.6f + 2.4f * i, 1.4f + 1.8f * i, -1.9f);
                Dot(chest, on.X, on.Y - 1.6f, AlchemistBrassLight);
                Dot(chest, on.X, on.Y - 0.6f, r[3]);
                Dot(chest, on.X, on.Y + 0.4f, r[2]);
                Dot(chest, on.X, on.Y + 1.4f, r[1]);
            }
            layers.Add((md - 1.6f - 6 * MathF.Max(0, fy), 0, chest));

            // The goggles, on the brow just under the hair.
            var eyes = new PixelImage(Size, Size);
            string[] rows = AlchemistGoggles[(int)(rig.HeadLook == Look.Down ? 0 : rig.HeadLook == Look.DownSide ? 1 : rig.HeadLook == Look.Side ? 2 : rig.HeadLook == Look.UpSide ? 3 : 4)];
            int left = HeadX + rig.HeadDx, over = HeadY + rig.HeadDy + 1;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 12; x++)
                {
                    char ch = rows[y][rig.HeadFlip ? 11 - x : x];
                    if (ch == '.' || !eyes.Inside(left + x, over + y)) continue;
                    eyes[left + x, over + y] = ch == 'b' ? y == 0 ? AlchemistBrassLight : AlchemistBrass : ch == 'd' ? AlchemistBrassDark : ch == 'W' ? AlchemistGlassLight : ch == 'G' ? teal[2] : ch == 'g' ? teal[1] : ch == 'S' ? AlchemistStrap : AlchemistStrapDark;
                }
            layers.Add((-40, 0, eyes));

            // The bottle, by the neck.
            if (pose.Vial < 0.5f) return;
            var vial = new PixelImage(Size, Size);
            float tip = pose.VialTip * (fx < -0.2f ? 1 : -1), turn = tip * MathF.PI / 180;
            FlaskArt.PutBottle(vial, (int)(pose.Vial + 0.5f) - 1, rig.HandR.X + 2.2f * MathF.Sin(turn), rig.HandR.Y - 2.2f * MathF.Cos(turn), tip, 0.62f);
            layers.Add((rig.HandR.Depth - 1.2f, 2, vial));
        }
    }
}
