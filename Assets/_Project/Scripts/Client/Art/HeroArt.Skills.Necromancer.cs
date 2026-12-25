using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The necromancer's motions (Docs/PlayerMotion.md 3): everything is hauled. The left hand is a claw with its fingers
    // hooked, never still and never open for long; the right leans on the staff. A skill takes hold of something (the
    // earth, a body, a soul) in its first instant and the rest of it is the weight of drawing that in.
    static partial class HeroArt
    {
        // At ease: a little bent over the staff, the head down, the claw kept up before the chest.
        static Pose NecromancerEase(Pose rest) => With(rest, (ref Pose p) =>
        {
            // The staff leans out ahead and aside: its stone stays off the face from every side.
            p.HandR = V(7.2f, 3.6f, 7.4f);
            p.HandL = V(-3.6f, 4.2f, 7.4f);
            p.Yaw = -42;
            p.Pitch = 72;
            p.Twist = -6;
            p.Lean = 1.2f;
            p.Drop = 0.5f;
            p.Nod = 0.6f;
        });

        // The claw in the earth: down on the bent knees over the leading left foot, held up by the staff.
        static Pose NecromancerGrave(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(7.6f, 3.5f, 9);
            p.HandL = V(-3.5f, 6.5f, -1);
            p.Yaw = -45;
            p.Pitch = 68;
            p.Twist = -20;
            p.Lean = 4;
            p.Drop = 4.6f;
            p.Nod = 1.4f;
            p.FootL = V(-3.4f, 3.5f, 0);
            p.FootR = V(3.4f, -3.5f, 0);
            p.Glow = 0.6f;
        });

        // Hauled up: the claw high, the back bent away from the weight, the heels dug in.
        static Pose NecromancerHauled(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(7.4f, 1.5f, 8);
            p.HandL = V(-4.5f, 3.5f, 15.5f);
            p.Yaw = -60;
            p.Pitch = 62;
            p.Twist = 16;
            p.Lean = -2.4f;
            p.Drop = 0.4f;
            p.Nod = -1;
            p.FootL = V(-3.4f, 3, 0);
            p.FootR = V(3.4f, -3, 0);
            p.Glow = 1;
        });

        static Clip NecromancerBuild(Pose from, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = true;
            return clip;
        }

        static Stage[] NecromancerDo(params Stage[] stages) => stages;

        // A pose held under strain: the claw and the shoulders shake a pixel, the weight never quite still.
        static Stage[] NecromancerStrain(Pose held, int times, float each = 0.045f)
        {
            var stages = new Stage[times];
            for (int i = 0; i < times; i++)
            {
                bool odd = (i & 1) == 0;
                stages[i] = St(each, With(held, (ref Pose p) =>
                {
                    p.HandL.U += odd ? 0.9f : -0.2f;
                    p.HandR.U += odd ? 0.2f : 0.7f;
                    p.Drop += odd ? 0.5f : 0;
                }));
            }
            return stages;
        }

        static partial void NecromancerClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // All of it leans on a staff: with anything else in hand the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Staff) return;
            var ease = NecromancerEase(rest);
            switch (what)
            {
                case OwnStand: clip = Standing(ease); break;
                case OwnWalk: clip = NecromancerWalk(ease); break;
                case OwnEase:
                    clip = NecromancerBuild(rest, NecromancerDo(
                        St(0.14f, With(ease, (ref Pose p) => { p.HandL = V(-4.6f, 4.5f, 5.5f); p.Drop = 1; p.Nod = 1.2f; }), Ease.Both, least: 4),
                        St(0.16f, ease, Ease.Out, least: 4)));
                    break;
                case OwnHurt:
                {
                    // Folded over the claw and caught on the staff.
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.HandL = V(-1.5f, 3.5f, 6.5f); p.HandR = V(6.8f, 1.5f, 8);
                        p.Lean = -2.6f; p.Drop = 2.2f; p.Nod = 1.6f; p.Shut = 1; p.Twist = 14;
                        p.FootR = V(3.4f, -2.6f, 0); p.FootL = V(-3, 1.2f, 0);
                    });
                    clip = NecromancerBuild(ease, NecromancerDo(
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.09f, With(hit, (ref Pose p) => { p.Lean = -2; p.Drop = 1.8f; }), least: 2),
                        St(0.12f, ease, Ease.Both, least: 5)));
                    break;
                }
                case OwnRoll: clip = NecromancerGlide(ease); break;
                case "soul_bolt": clip = NecromancerBolt(rest, ease); break;
                case "soul_drink": clip = NecromancerDrink(rest, ease); break;
                case "raise_skeleton": clip = NecromancerRaise(rest, ease); break;
                case "bone_prison": clip = NecromancerPrison(rest, ease); break;
                case "curse": clip = NecromancerCurse(rest, ease); break;
                case "corpse_explosion": clip = NecromancerBurst(rest, ease); break;
                case "bone_armor": clip = NecromancerArmor(rest, ease); break;
                case "life_drain": clip = NecromancerDrain(rest, ease); break;
                case "skeleton_mage": clip = NecromancerMage(rest, ease); break;
                case "plague": clip = NecromancerPlague(rest, ease); break;
                case "army_of_dead": clip = NecromancerArmy(rest, ease); break;
                case "soul_harvest": clip = NecromancerHarvest(rest, ease); break;
            }
        }

        // Walking bent, the staff set down with every other step, the claw kept close.
        static Clip NecromancerWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(2.6f, 3 * swing, MathF.Max(0, lift) * 1.5f);
                    p.FootL = V(-2.6f, -3 * swing, MathF.Max(0, -lift) * 1.5f);
                    // The staff goes ahead with the left foot, as a cane does.
                    p.HandR.F += -swing * 1.8f;
                    p.HandR.U += MathF.Max(0, -lift) * 0.9f;
                    p.Pitch = 73 - swing * 5;
                    p.HandL.F += swing * 0.8f;
                    p.HandL.U += lift * 0.4f;
                    p.Twist = -6 - 5 * swing;
                    p.Lean = 2;
                    p.Hop = MathF.Abs(swing) > 0.8f ? 1 : 0;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // The dodge: drawn along low over the floor as if by the claw held out ahead, the staff and the feet trailing.
        static Clip NecromancerGlide(Pose ease)
        {
            var drawn = With(ease, (ref Pose p) =>
            {
                p.Hop = 1.6f; p.Lean = 4; p.Drop = 2.5f; p.Nod = 0.8f; p.Twist = -24;
                p.HandL = V(-2, 8, 8); p.HandR = V(6.5f, -2.5f, 6.5f);
                p.Yaw = -165; p.Pitch = 20; p.Glow = 1;
                p.FootR = V(2.4f, -4, 1.2f); p.FootL = V(-2.4f, -2.2f, 0.6f);
            });
            return NecromancerBuild(ease, NecromancerDo(
                St(0.05f, drawn, Ease.Out, Beat.Swing, least: 3),
                St(0.17f, With(drawn, (ref Pose p) => { p.Hop = 2; p.Lean = 4.4f; p.FootR = V(2.4f, -4.6f, 1.6f); }), Ease.Even, least: 3),
                St(0.08f, ease, Ease.Both, Beat.Swing, least: 4)));
        }

        // Soul arrow: the claw comes from behind the ear and throws, the shoulders right round; the fingers stay out a
        // moment and hook shut again.
        static Clip NecromancerBolt(Pose rest, Pose ease)
        {
            var wound = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-6, -1.5f, 12); p.HandR = V(6.5f, 3.5f, 8); p.Twist = 30; p.Lean = -1.6f; p.Drop = 1.4f;
                p.FootL = V(-3, -2.5f, 0); p.FootR = V(3, 2, 0);
            });
            var thrown = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-2.5f, 8.5f, 9.5f); p.HandR = V(7, -1.5f, 7.5f); p.Yaw = -110; p.Pitch = 66; p.Twist = -30; p.Lean = 3.8f; p.Drop = 2;
                p.FootL = V(-3, 5.5f, 0); p.FootR = V(3, -3.5f, 0); p.Glow = 1;
            });
            return NecromancerBuild(wound, NecromancerDo(
                St(0.03f, With(wound, (ref Pose p) => { p.Twist = 34; p.HandL.F = -2; }), least: 1),
                St(0.035f, thrown, Ease.In, Beat.Strike, least: 3),
                St(0.12f, With(thrown, (ref Pose p) => { p.Lean = 3.2f; p.HandL.F = 8; }), least: 3),
                St(0.1f, With(ease, (ref Pose p) => { p.HandL = V(-3, 5, 10); p.Lean = 1.4f; p.FootL = V(-3, 2.5f, 0); p.FootR = V(3, -1.5f, 0); p.Glow = 0.4f; }), Ease.Both, Beat.Swing, least: 3),
                St(0.14f, ease, Ease.Both, least: 4)));
        }

        // Soul drink: the arms gather from low and wide, the claw is brought to the lips and the head goes right back; a
        // long swallow, and the shoulders come down with it.
        static Clip NecromancerDrink(Pose rest, Pose ease)
        {
            var wide = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-8.5f, 2, 8); p.HandR = V(8.5f, 2, 8); p.Yaw = -84; p.Pitch = 62; p.Lean = 2.4f; p.Drop = 2.2f; p.Nod = 1;
                p.FootR = V(3.6f, 0, 0); p.FootL = V(-3.6f, 0, 0);
            });
            var lips = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-1.2f, 4.2f, 12.8f); p.HandR = V(7, 3, 9); p.Yaw = -50; p.Pitch = 66; p.Lean = -2.8f; p.Drop = -0.6f; p.Nod = -1.8f; p.Shut = 1; p.Glow = 1;
                p.FootR = V(3.2f, -1.5f, 0); p.FootL = V(-3.2f, 1.5f, 0);
            });
            return NecromancerBuild(wide, NecromancerDo(
                St(0.05f, With(wide, (ref Pose p) => { p.HandL.U = 7; p.HandR.U = 7.6f; p.Drop = 2.6f; }), Ease.Out, least: 2),
                St(0.06f, With(lips, (ref Pose p) => { p.Lean = -1.6f; p.Nod = -1; }), Ease.In, Beat.Strike, least: 4),
                St(0.1f, lips, Ease.Out, least: 2),
                // Two swallows.
                St(0.08f, With(lips, (ref Pose p) => { p.Drop = 0.2f; p.HandL.U = 12.2f; }), Ease.Both, least: 2),
                St(0.08f, lips, Ease.Both, least: 2),
                St(0.08f, With(lips, (ref Pose p) => { p.Drop = 0.2f; p.HandL.U = 12.2f; }), Ease.Both, least: 2),
                St(0.12f, With(ease, (ref Pose p) => { p.Drop = 2; p.Nod = 1.4f; p.Lean = 2; p.Shut = 1; p.HandL = V(-2.5f, 3.5f, 6.5f); }), Ease.Both, Beat.Swing, least: 4),
                St(0.16f, ease, Ease.Both, least: 4)));
        }

        // Raise a skeleton: the claw driven into the earth, a tug that does not give, and then up it comes with the whole
        // back.
        static Clip NecromancerRaise(Pose rest, Pose ease)
        {
            var grave = NecromancerGrave(rest);
            var above = With(grave, (ref Pose p) => { p.HandL = V(-4, 4.5f, 11); p.Drop = 1.5f; p.Lean = 1; p.Nod = 0; p.Twist = 10; });
            var hauled = NecromancerHauled(rest);
            return NecromancerBuild(above, NecromancerDo(
                St(0.05f, grave, Ease.In, Beat.Strike, least: 4),
                St(0.09f, With(grave, (ref Pose p) => { p.Drop = 5; p.HandL.U = -1.4f; }), least: 2),
                // It holds; the shoulder comes up and the hand does not.
                St(0.07f, With(grave, (ref Pose p) => { p.Drop = 3.6f; p.Lean = 2.6f; p.Twist = -8; p.HandL.U = 1; }), Ease.Out, least: 2),
                St(0.2f, hauled, Ease.In, Beat.Swing, least: 6)),
                NecromancerStrain(hauled, 3),
                NecromancerDo(St(0.18f, ease, Ease.Both, Beat.Swing, least: 5)));
        }

        // Bone prison: the staff lifted and driven end down before them with both hands, the head bowed over it.
        static Clip NecromancerPrison(Pose rest, Pose ease)
        {
            var lifted = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5, 4, 14.5f); p.HandL = V(1, 4, 13); p.Yaw = -50; p.Pitch = 76; p.Both = 1; p.Lean = -1; p.Drop = -1; p.Nod = -0.6f;
                p.FootR = V(3, -1, 0); p.FootL = V(-3, 1, 0);
            });
            var driven = With(lifted, (ref Pose p) =>
            {
                p.HandR = V(5.6f, 6, 7); p.Pitch = 72; p.Lean = 2.6f; p.Drop = 3.6f; p.Nod = 1.6f; p.Glow = 1;
                p.FootR = V(4, -1.5f, 0); p.FootL = V(-4, 1, 0);
            });
            return NecromancerBuild(lifted, NecromancerDo(
                St(0.03f, With(lifted, (ref Pose p) => p.HandR.U = 16), least: 1),
                St(0.035f, driven, Ease.In, Beat.Strike, least: 3),
                St(0.05f, With(driven, (ref Pose p) => { p.Drop = 4.2f; p.HandR.U = 7; }), Ease.Out, least: 1),
                // The twist that turns the lock.
                St(0.13f, With(driven, (ref Pose p) => { p.Twist = -26; p.Drop = 3.2f; }), Ease.Both, least: 4),
                St(0.1f, With(driven, (ref Pose p) => { p.Twist = -28; p.Drop = 3; }), least: 2),
                St(0.2f, ease, Ease.Both, Beat.Swing, least: 6)));
        }

        // Curse: side on, the staff high and level over the head with its stone at the one cursed, the claw drawn back
        // by the hip; the stone circles once, drawing the sign.
        static Clip NecromancerCurse(Pose rest, Pose ease)
        {
            Pose Pointed(float yaw, float pitch, float up) => With(rest, (ref Pose p) =>
            {
                p.HandR = V(5.5f, 4.5f, 13.5f + up); p.HandL = V(-6.5f, -2.5f, 6.5f); p.Yaw = yaw; p.Pitch = pitch; p.Twist = 24; p.Lean = 2.6f; p.Drop = 2.4f; p.Glow = 1;
                p.FootR = V(3, 4.5f, 0); p.FootL = V(-3, -4, 0);
            });
            var back = With(Pointed(-30, 70, 0), (ref Pose p) => { p.HandR = V(6.5f, -1, 13); p.Twist = -8; p.Lean = -1.4f; p.Drop = 1.4f; });
            var aimed = Pointed(0, -14, 0);
            return NecromancerBuild(back, NecromancerDo(
                St(0.03f, back, least: 1),
                St(0.04f, aimed, Ease.In, Beat.Strike, least: 4),
                St(0.07f, aimed, least: 1),
                St(0.06f, Pointed(22, 4, 0.6f), Ease.Both, Beat.Swing, least: 2),
                St(0.06f, Pointed(0, 20, 1), Ease.Even, Beat.Swing, least: 2),
                St(0.06f, Pointed(-22, 4, 0.6f), Ease.Even, Beat.Swing, least: 2),
                St(0.06f, aimed, Ease.Out, Beat.Swing, least: 2),
                St(0.1f, With(aimed, (ref Pose p) => { p.HandL = V(-5.5f, 1, 9); p.Drop = 2.8f; }), least: 2),
                St(0.2f, ease, Ease.Both, Beat.Swing, least: 6)));
        }

        // Corpse explosion: both fists wrung together before the chest and wrenched apart, the chest thrown out.
        static Clip NecromancerBurst(Pose rest, Pose ease)
        {
            var wrung = With(rest, (ref Pose p) =>
            {
                p.HandR = V(2.2f, 5, 9); p.HandL = V(-1.6f, 5.5f, 9.5f); p.Yaw = 40; p.Pitch = 58; p.Lean = 3; p.Drop = 3; p.Nod = 1.4f; p.Shut = 1;
                p.FootR = V(3, 0, 0); p.FootL = V(-3, 0, 0);
            });
            var apart = With(rest, (ref Pose p) =>
            {
                p.HandR = V(9.5f, -1, 11); p.HandL = V(-9.5f, -1, 11.5f); p.Yaw = -96; p.Pitch = 24; p.Lean = -2.2f; p.Drop = 0.6f; p.Nod = -1.2f; p.Hop = 0; p.Glow = 1;
                p.FootR = V(4.4f, -0.5f, 0); p.FootL = V(-4.4f, 0.5f, 0);
            });
            return NecromancerBuild(wrung, NecromancerDo(
                St(0.03f, With(wrung, (ref Pose p) => { p.Drop = 3.4f; p.HandL.S = -0.8f; }), least: 1),
                St(0.04f, apart, Ease.In, Beat.Strike, least: 4),
                St(0.06f, With(apart, (ref Pose p) => { p.Hop = 0.8f; p.HandR.U = 12; p.HandL.U = 12.5f; }), Ease.Out, least: 2),
                St(0.14f, With(apart, (ref Pose p) => { p.Lean = -1.6f; p.Drop = 1.4f; p.HandR.U = 9.5f; p.HandL.U = 10; }), Ease.Both, least: 3),
                St(0.2f, ease, Ease.Both, Beat.Swing, least: 6)));
        }

        // Bone armour: the arms drawn across and the body made small, then up and out into a broad stance as the plates
        // shut, one fist struck on the chest.
        static Clip NecromancerArmor(Pose rest, Pose ease)
        {
            var small = With(rest, (ref Pose p) =>
            {
                p.HandL = V(3, 4.5f, 9); p.HandR = V(6, 5, 6.5f); p.Yaw = -50; p.Pitch = 68; p.Lean = 2.4f; p.Drop = 3.8f; p.Nod = 1.8f; p.Shut = 1; p.Twist = -14;
                p.FootR = V(2.2f, 0, 0); p.FootL = V(-2.2f, 0, 0);
            });
            var broad = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-1.5f, 4.8f, 8.6f); p.HandR = V(8.6f, 2, 7.6f); p.Yaw = -70; p.Pitch = 66; p.Lean = -0.6f; p.Drop = 1.4f; p.Nod = -0.8f; p.Glow = 1; p.Twist = 6;
                p.FootR = V(4.8f, 0, 0); p.FootL = V(-4.8f, 0, 0);
            });
            return NecromancerBuild(With(small, (ref Pose p) => p.Drop = 3), NecromancerDo(
                St(0.05f, small, Ease.Out, Beat.Strike, least: 2),
                St(0.17f, With(small, (ref Pose p) => { p.Drop = 4.2f; p.Twist = -18; }), Ease.Out, least: 4),
                St(0.07f, With(broad, (ref Pose p) => { p.HandL = V(-7, 3, 9.5f); p.Hop = 1; p.Drop = 0; }), Ease.In, Beat.Swing, least: 4),
                St(0.05f, broad, Ease.In, Beat.Swing, least: 2),
                St(0.16f, With(broad, (ref Pose p) => { p.Drop = 1; p.Shut = 0; }), least: 3),
                St(0.18f, ease, Ease.Both, Beat.Swing, least: 5)));
        }

        // Life drain: the claw shot out and shut on something far off, then hauled in against its weight, three pulls,
        // each further back on the heels, and the last to the breast.
        static Clip NecromancerDrain(Pose rest, Pose ease)
        {
            var wound = With(rest, (ref Pose p) => { p.HandL = V(-5, -1, 8.5f); p.Twist = 26; p.Lean = -1; p.Drop = 1.8f; p.FootL = V(-3, 0, 0); p.FootR = V(3, 0, 0); });
            var out_ = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-2, 9, 9); p.HandR = V(7, -2.5f, 8.5f); p.Yaw = -120; p.Pitch = 60; p.Twist = -34; p.Lean = 4.6f; p.Drop = 3; p.Glow = 1;
                p.FootL = V(-3, 6.5f, 0); p.FootR = V(3, -4.5f, 0);
            });
            Pose Pull(float k) => With(out_, (ref Pose p) =>
            {
                p.HandL = V(-2.4f - k, 9 - 5.4f * k, 9 + 0.6f * k); p.Lean = 4.6f - 8.4f * k; p.Twist = -34 + 60 * k; p.Drop = 3 + 0.6f * k; p.Yaw = -120 + 38 * k; p.Pitch = 60 + 14 * k;
                p.HandR = V(7, -2.5f + 4 * k, 8.5f); p.Nod = -0.8f * k;
            });
            return NecromancerBuild(wound, NecromancerDo(
                St(0.02f, wound, least: 1),
                St(0.045f, out_, Ease.In, Beat.Strike, least: 4),
                St(0.09f, With(out_, (ref Pose p) => { p.HandL.F = 9.4f; p.Drop = 3.3f; }), least: 2),
                St(0.09f, Pull(0.4f), Ease.Out, Beat.Swing, least: 3),
                St(0.05f, Pull(0.32f), least: 1),
                St(0.09f, Pull(0.72f), Ease.Out, Beat.Swing, least: 3),
                St(0.05f, Pull(0.65f), least: 1),
                St(0.1f, Pull(1), Ease.Out, Beat.Swing, least: 3),
                St(0.12f, With(Pull(1), (ref Pose p) => { p.HandL = V(-1.8f, 3.6f, 8); p.Nod = -1.4f; p.Shut = 1; }), Ease.Out, least: 3),
                St(0.2f, ease, Ease.Both, Beat.Swing, least: 6)));
        }

        // Skeleton mage: called up with the staff. Its foot struck on the ground, then the staff itself lifted straight
        // to the sky at arm's length, the claw palm up below it, drawing something as tall as they are.
        static Clip NecromancerMage(Pose rest, Pose ease)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.4f, 4.5f, 5.5f); p.HandL = V(-5.5f, 5.5f, 2); p.Yaw = -45; p.Pitch = 70; p.Lean = 3; p.Drop = 3.8f; p.Nod = 1; p.Glow = 0.4f;
                p.FootR = V(3.4f, 2.5f, 0); p.FootL = V(-3.4f, -2.5f, 0);
            });
            var tall = With(low, (ref Pose p) =>
            {
                p.HandR = V(6, 3, 16); p.HandL = V(-6.5f, 5, 9.5f); p.Yaw = -55; p.Pitch = 78; p.Lean = -1.4f; p.Drop = -1.2f; p.Nod = -1.4f; p.Glow = 1; p.Twist = 12;
            });
            return NecromancerBuild(With(low, (ref Pose p) => { p.HandR.U = 10; p.Drop = 2; p.Lean = 1.5f; p.HandL.U = 5; }), NecromancerDo(
                St(0.05f, low, Ease.In, Beat.Strike, least: 3),
                St(0.1f, With(low, (ref Pose p) => p.Drop = 4.2f), least: 2),
                St(0.24f, tall, Ease.Both, Beat.Swing, least: 7)),
                NecromancerStrain(tall, 4, 0.05f),
                NecromancerDo(St(0.22f, ease, Ease.Both, Beat.Swing, least: 6)));
        }

        // Plague: bent low and right round on the heel, the staff's stone trailed over the floor all the way, the claw
        // out behind; a cloud goes where it has been. The end is a breath let out over it.
        static Clip NecromancerPlague(Pose rest, Pose ease)
        {
            Pose Low(float pivot, float out_) => With(rest, (ref Pose p) =>
            {
                p.Pivot = pivot; p.HandR = V(7.5f, 4, 5.5f); p.HandL = V(-7.5f - out_, -2, 9 + out_); p.Yaw = -40; p.Pitch = -26; p.Lean = 2.6f; p.Drop = 3.4f; p.Nod = 0.6f; p.Twist = 12; p.Glow = 1;
                p.FootR = V(3.6f, 3, 0); p.FootL = V(-3.6f, -2.5f, 0);
            });
            var breath = With(rest, (ref Pose p) =>
            {
                p.Pivot = 360; p.HandR = V(7.8f, 1.5f, 7.6f); p.HandL = V(-3, 6.5f, 11.5f); p.Yaw = -60; p.Pitch = 66; p.Lean = 3.2f; p.Drop = 1.8f; p.Nod = 0.8f; p.Twist = -14; p.Glow = 0.6f;
                p.FootR = V(3.2f, -2, 0); p.FootL = V(-3.2f, 3, 0);
            });
            var home = With(ease, (ref Pose p) => p.Pivot = 360);
            return NecromancerBuild(Low(-30, 0), NecromancerDo(
                St(0.05f, Low(40, 0), Ease.In, Beat.Swing, least: 3),
                St(0.04f, Low(100, 1), Ease.Even, Beat.Strike, least: 3),
                St(0.07f, Low(190, 1), Ease.Even, Beat.Swing, least: 3),
                St(0.08f, Low(280, 1), Ease.Even, Beat.Swing, least: 3),
                St(0.09f, Low(360, 0), Ease.Out, Beat.Swing, least: 3),
                St(0.12f, breath, Ease.Both, Beat.Swing, least: 3),
                St(0.24f, With(breath, (ref Pose p) => { p.Lean = 4; p.HandL.F = 7.5f; p.Drop = 2.2f; }), Ease.Out, least: 4),
                St(0.2f, home, Ease.Both, Beat.Swing, least: 6)));
        }

        // The army: down on one knee with the claw in the earth to the wrist and the staff driven in beside it. Nothing
        // gives, and nothing moves. Then all of it comes at once: up, up, off the floor with both arms wide, shaking; and
        // both are thrown down, and the dead are let go.
        static Clip NecromancerArmy(Pose rest, Pose ease)
        {
            var grave = With(NecromancerGrave(rest), (ref Pose p) =>
            {
                p.HandR = V(7.4f, 5, 5.5f); p.HandL = V(-4.5f, 6.5f, -1.5f); p.Yaw = -45; p.Pitch = 68; p.Twist = 0; p.Drop = 5.4f; p.Lean = 4.4f; p.Nod = 2; p.Shut = 1; p.Glow = 0;
            });
            var above = With(grave, (ref Pose p) => { p.HandR.U = 14; p.HandL = V(-5, 4, 14); p.Drop = -0.5f; p.Lean = -1; p.Nod = -1; p.Shut = 0; });
            var wide = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8.5f, 1.5f, 15); p.HandL = V(-8.5f, 1.5f, 15.5f); p.Yaw = -84; p.Pitch = 74; p.Lean = -2.6f; p.Drop = -0.6f; p.Hop = 4; p.Nod = -1.8f; p.Glow = 1;
                p.FootR = V(2, -1.5f, 0); p.FootL = V(-2, -2.5f, -1);
            });
            var let = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8, 5.5f, 7); p.HandL = V(-7.5f, 6, 5); p.Yaw = -40; p.Pitch = 40; p.Lean = 4; p.Drop = 4; p.Nod = -0.6f; p.Glow = 1;
                p.FootR = V(4.4f, -3, 0); p.FootL = V(-4.4f, 3.5f, 0);
            });
            return NecromancerBuild(above, NecromancerDo(
                St(0.06f, grave, Ease.In, Beat.Strike, least: 5),
                St(0.24f, With(grave, (ref Pose p) => { p.Drop = 5.8f; p.HandL.U = -2; }), Ease.Out, least: 3),
                // The first pull does not lift it.
                St(0.1f, With(grave, (ref Pose p) => { p.Drop = 4.2f; p.Lean = 3; p.HandL.U = 0.5f; p.Shut = 0; }), Ease.Both, least: 2),
                St(0.34f, wide, Ease.In, Beat.Swing, least: 9)),
                NecromancerStrain(wide, 7, 0.05f),
                NecromancerDo(
                St(0.07f, let, Ease.In, Beat.Swing, least: 5),
                St(0.3f, With(let, (ref Pose p) => { p.Drop = 3.4f; p.Lean = 3.4f; }), Ease.Out, least: 4),
                St(0.26f, ease, Ease.Both, Beat.Swing, least: 7)));
        }

        // The harvest: the staff is a scythe's haft now, both hands on it and level. Two great turns of the whole body, the
        // weight thrown out against the blade; then the foot of it stood on the floor, and the scythe goes on turning by
        // itself while the claw leads it round.
        static Clip NecromancerHarvest(Pose rest, Pose ease)
        {
            Pose Reaping(float pivot, float low) => With(rest, (ref Pose p) =>
            {
                p.Pivot = pivot; p.HandR = V(4, 6, 8.5f - low); p.HandL = V(-2, 5, 8 - low); p.Both = 1; p.Yaw = 8; p.Pitch = 4 - 10 * low; p.Twist = 14; p.Lean = -2.2f; p.Drop = 2.4f + low; p.Glow = 1;
                p.FootR = V(4, 2, 0); p.FootL = V(-4, -2, 0);
            });
            var stood = With(rest, (ref Pose p) =>
            {
                p.Pivot = 720; p.HandR = V(7.4f, 3, 8); p.HandL = V(-5, 4.5f, 14.5f); p.Yaw = -50; p.Pitch = 68; p.Lean = -1.6f; p.Drop = 0; p.Nod = -1.2f; p.Glow = 1;
                p.FootR = V(4, 0, 0); p.FootL = V(-4, 0, 0);
            });
            var stages = new List<Stage>
            {
                St(0.05f, Reaping(0, 0.4f), Ease.In, Beat.Swing, least: 3),
                St(0.05f, Reaping(45, 1), Ease.Even, Beat.Strike, least: 2),
            };
            for (int k = 2; k <= 16; k++) stages.Add(St(0.0625f, Reaping(k * 45, k % 8 < 4 ? 1 : 0), Ease.Even, Beat.Swing, least: 2));
            stages.Add(St(0.12f, stood, Ease.Both, Beat.Swing, least: 4));
            // The claw goes round over the head as the blade does.
            for (int k = 0; k < 6; k++)
            {
                float turn = k * MathF.PI * 2 / 6;
                stages.Add(St(0.08f, With(stood, (ref Pose p) => { p.HandL = V(-5 - 2 * MathF.Sin(turn), 3.5f + 2.5f * MathF.Cos(turn), 14.5f); p.Drop = k % 2 * 0.5f; }), Ease.Even, least: 2));
            }
            var clench = With(ease, (ref Pose p) => { p.Pivot = 720; p.HandL = V(-3, 4, 9.5f); p.Drop = 2.4f; p.Lean = 2; p.Nod = 1.2f; p.Glow = 0.6f; });
            stages.Add(St(0.08f, clench, Ease.In, Beat.Swing, least: 3));
            stages.Add(St(0.12f, clench, least: 2));
            stages.Add(St(0.18f, With(ease, (ref Pose p) => p.Pivot = 720), Ease.Both, least: 5));
            return NecromancerBuild(Reaping(-50, 0), stages.ToArray());
        }
    }
}
