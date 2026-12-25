using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The priest's own motions (Docs/PlayerMotion.md 3): both hands brought together and lifted in offering. The staff
    // stands before them, never swung as a weapon; every skill goes out from the clasped hands and comes back to them.
    // What the hands do is what the effect does (SkillFx.New.Priest.cs): open and it opens, lowered and it comes down.
    static partial class HeroArt
    {
        // At ease: the staff stood before the breast in both hands, the head a little bowed over them.
        static Pose PriestEase(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandR = V(4.5f, 4.2f, 8); p.HandL = V(1, 3.8f, 6.2f);
            // Leaned out ahead and to the right, so its stone is beside the face and not over it from any side.
            p.Yaw = -60; p.Pitch = 62; p.Both = 1; p.Nod = 0.6f;
        });

        static Clip PriestBuild(Pose rest, params Stage[] stages)
        {
            var clip = Build(PriestEase(rest), stages);
            clip.AtEase = true;
            return clip;
        }

        static partial void PriestClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // With a blade or a bow in hand the shared motions stand.
            if (FamilyOf(style) != HeroWeapon.Staff || style == HeroStyle.Spear || style == HeroStyle.Lute) return;
            var ease = PriestEase(rest);
            switch (what)
            {
                case OwnStand: clip = PriestStand(ease); break;
                case OwnWalk: clip = PriestWalk(ease); break;
                case OwnEase:
                    clip = Build(rest, St(0.3f, ease, Ease.Both, least: 6));
                    clip.AtEase = true;
                    break;
                case OwnHurt: clip = PriestHurt(rest); break;
                case OwnRoll: clip = PriestGlide(rest); break;
                case "holy_bolt": clip = PriestBolt(rest); break;
                case "heal": clip = PriestHeal(rest); break;
                case "blessing": clip = PriestBlessing(rest); break;
                case "holy_shield": clip = PriestShield(rest); break;
                case "purify": clip = PriestPurify(rest); break;
                case "holy_spring": clip = PriestSpring(rest); break;
                case "holy_nova": clip = PriestNova(rest); break;
                case "guardian_angel": clip = PriestAngel(rest); break;
                case "faith_aura": clip = PriestFaith(rest); break;
                case "light_chain": clip = PriestChain(rest); break;
                case "great_heal": clip = PriestGreat(rest); break;
                case "resurrection": clip = PriestResurrection(rest); break;
                case "heavens_grace": clip = PriestGrace(rest); break;
            }
        }

        // ---- Between skills ----

        // A slow breath, slower than anyone else's, with the eyes shut at the bottom of it.
        static Clip PriestStand(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            float[] breath = { 0, 0.2f, 0.6f, 1, 1, 0.7f, 0.3f, 0 };
            for (int i = 0; i < breath.Length; i++)
            {
                float b = breath[i];
                bool shut = i == 0 || i == breath.Length - 1;
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.Drop = -b;
                    p.Nod = 0.8f - 0.6f * b;
                    p.HandR.U += b * 0.6f;
                    p.HandL.U += b * 0.6f;
                    p.Glow = 0.35f * b;
                    p.Shut = shut ? 1 : 0;
                }));
                seconds.Add(0.3f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Walking with the staff carried before them: small even steps, the upper body hardly stirring.
        static Clip PriestWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(2.5f, 2.8f * swing, MathF.Max(0, lift) * 1.5f);
                    p.FootL = V(-2.5f, -2.8f * swing, MathF.Max(0, -lift) * 1.5f);
                    p.HandR.U += MathF.Abs(swing) * 0.5f;
                    p.HandL.U += MathF.Abs(swing) * 0.5f;
                    p.HandR.F += 0.4f;
                    p.Twist = -4 * swing;
                    p.Lean = 0.8f;
                    p.Nod = 0.3f;
                    p.Hop = MathF.Abs(swing) > 0.8f ? 1 : 0;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Struck: bent over the staff and holding on to it.
        static Clip PriestHurt(Pose rest)
        {
            var bent = With(PriestEase(rest), (ref Pose p) =>
            {
                p.Lean = -2.5f; p.Drop = 2; p.Nod = 1.6f; p.Shut = 1; p.Twist = 14;
                p.HandR = V(3.5f, 2.5f, 9); p.HandL = V(0, 3, 8);
                p.FootR = V(3, -2.5f, 0); p.FootL = V(-3, 1, 0);
            });
            return PriestBuild(rest,
                St(0.04f, bent, Ease.Out, Beat.Strike, least: 3),
                St(0.09f, With(bent, (ref Pose p) => { p.Lean = -2; p.Drop = 1.5f; }), least: 2),
                St(0.13f, PriestEase(rest), Ease.Both, least: 5));
        }

        // Carried along upright, a hand's breadth off the floor, the free arm trailing like a wing.
        static Clip PriestGlide(Pose rest)
        {
            var lifted = With(PriestEase(rest), (ref Pose p) =>
            {
                p.Hop = 2; p.Lean = 2.5f; p.Drop = 0.5f; p.Nod = 0; p.Glow = 1; p.Both = 0;
                p.HandR = V(4, 3, 8.5f); p.HandL = V(-6, -3, 8.5f); p.Pitch = 72;
                p.FootR = V(2, -2, 0.5f); p.FootL = V(-2, -3.5f, 1);
            });
            return PriestBuild(rest,
                St(0.05f, lifted, Ease.Out, Beat.Swing, least: 3),
                St(0.17f, With(lifted, (ref Pose p) => { p.Hop = 2.6f; p.Lean = 3; p.HandL = V(-6, -4, 9.5f); p.FootL = V(-2, -4, 1.5f); }), least: 3),
                St(0.1f, With(PriestEase(rest), (ref Pose p) => p.Glow = 0.3f), Ease.Both, Beat.Swing, least: 4));
        }

        // ---- Skills ----

        // The prayer let go: both hands push the staff's stone out ahead with a step, stay a breath, and draw it back in.
        static Clip PriestBolt(Pose rest)
        {
            var sent = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.5f, 7, 10); p.HandL = V(-3, 6, 9.5f);
                p.Yaw = 8; p.Pitch = 26; p.Twist = 10; p.Lean = 2.8f; p.Drop = 1.4f; p.Glow = 1;
                p.FootL = V(-3, 4.5f, 0); p.FootR = V(3, -2.5f, 0);
            });
            return PriestBuild(rest,
                St(0.045f, sent, Ease.In, Beat.Strike, chain: true, least: 3),
                St(0.13f, With(sent, (ref Pose p) => { p.Lean = 2.4f; p.HandR.F = 6.5f; p.HandL.F = 5.4f; p.Glow = 0.6f; }), Ease.Out, least: 3),
                St(0.24f, PriestEase(rest), Ease.Both, least: 6));
        }

        // The left hand reached out palm up, the staff planted at the side: held out, then lifted, as one gives water.
        static Clip PriestHeal(Pose rest)
        {
            var given = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6, 0.5f, 8); p.HandL = V(-2.5f, 7.5f, 7.5f);
                p.Yaw = -80; p.Pitch = 82; p.Twist = -14; p.Lean = 2.2f; p.Drop = 1.6f; p.Nod = 1; p.Glow = 0.8f;
                p.FootL = V(-3, 3.5f, 0); p.FootR = V(3, -2, 0);
            });
            var lifted = With(given, (ref Pose p) => { p.HandL = V(-3, 6.5f, 13); p.Lean = 0.6f; p.Drop = -0.6f; p.Nod = -0.6f; p.Glow = 1; });
            return PriestBuild(rest,
                St(0.06f, given, Ease.Out, Beat.Strike, least: 3),
                St(0.08f, With(given, (ref Pose p) => { p.Drop = 2; p.HandL.U = 7; }), Ease.Out, least: 2),
                St(0.2f, lifted, Ease.Both, least: 5),
                St(0.12f, With(lifted, (ref Pose p) => p.HandL.U = 13.6f), Ease.Out, least: 2),
                St(0.26f, PriestEase(rest), Ease.Both, least: 6));
        }

        // The staff lifted straight up and the other arm opened over everyone; up on the toes twice, as a bell is rung twice.
        static Clip PriestBlessing(Pose rest)
        {
            var high = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4, 2, 16); p.HandL = V(-8, 2.5f, 11);
                p.Yaw = -80; p.Pitch = 86; p.Lean = -0.8f; p.Drop = -1; p.Nod = -1; p.Glow = 1;
                p.FootR = V(3, -1, 0); p.FootL = V(-3, 1, 0);
            });
            var up = With(high, (ref Pose p) => { p.HandR.U = 17; p.HandL = V(-8.5f, 2, 13); p.Hop = 1; });
            return PriestBuild(rest,
                St(0.08f, high, Ease.Out, Beat.Swing, least: 4),
                St(0.07f, up, Ease.Out, least: 2),
                St(0.12f, With(high, (ref Pose p) => p.HandL.U = 10), Ease.Both, least: 3),
                St(0.08f, up, Ease.Out, least: 2),
                St(0.16f, high, Ease.Both, least: 3),
                St(0.28f, PriestEase(rest), Ease.Both, least: 6));
        }

        // The staff stood in front and both palms brought round it from the sides to shut: the ward closes with the hands.
        static Clip PriestShield(Pose rest)
        {
            var open = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8, 3.5f, 10.5f); p.HandL = V(-8, 3.5f, 10.5f);
                p.Yaw = -50; p.Pitch = 78; p.Lean = 0.6f; p.Drop = 0.5f; p.Glow = 0.7f;
                p.FootR = V(3.5f, -1.5f, 0); p.FootL = V(-3.5f, 1.5f, 0);
            });
            var closed = With(PriestEase(rest), (ref Pose p) =>
            {
                p.HandR = V(5, 5, 9.5f); p.HandL = V(1.5f, 5, 8);
                p.Lean = 1; p.Drop = 3; p.Nod = 1.4f; p.Shut = 1; p.Glow = 1;
                p.FootR = V(3.5f, -2.5f, 0); p.FootL = V(-3.5f, 2, 0);
            });
            return PriestBuild(rest,
                St(0.05f, open, Ease.Out, Beat.Strike, least: 3),
                St(0.09f, With(open, (ref Pose p) => { p.HandR.U = 11.5f; p.HandL.U = 11.5f; p.Drop = -0.4f; }), Ease.Out, least: 2),
                St(0.14f, closed, Ease.Both, Beat.Swing, least: 5),
                St(0.2f, With(closed, (ref Pose p) => p.Drop = 3.4f), Ease.Out, least: 3),
                St(0.24f, PriestEase(rest), Ease.Both, least: 6));
        }

        // Holy water sprinkled: the staff's head carried round in one slow level arc from the left to the right, the whole
        // body turning after it, the other hand kept on the breast.
        static Clip PriestPurify(Pose rest)
        {
            var left = With(rest, (ref Pose p) =>
            {
                p.HandR = V(-1, 6, 11); p.HandL = V(-4, 3.5f, 8);
                p.Yaw = 62; p.Pitch = 34; p.Twist = 26; p.Lean = 1; p.Drop = 1; p.Glow = 1;
                p.FootL = V(-3, 2.5f, 0); p.FootR = V(3, -1.5f, 0);
            });
            var ahead = With(left, (ref Pose p) => { p.HandR = V(4, 7.5f, 11.5f); p.Yaw = -2; p.Pitch = 40; p.Twist = 0; p.Lean = 1.8f; p.Drop = 0.6f; });
            var right = With(left, (ref Pose p) =>
            {
                p.HandR = V(9, 2.5f, 11); p.HandL = V(-2, 4, 8.5f); p.Yaw = -72; p.Pitch = 34; p.Twist = -28; p.Lean = 0.6f; p.Drop = 0.4f;
                p.FootL = V(-3, 1, 0); p.FootR = V(3, 1, 0);
            });
            return PriestBuild(rest,
                St(0.06f, left, Ease.Out, Beat.Strike, least: 3),
                St(0.12f, ahead, Ease.In, Beat.Swing, least: 4),
                St(0.13f, right, Ease.Out, Beat.Swing, least: 4),
                St(0.18f, With(right, (ref Pose p) => { p.Pitch = 44; p.HandR.U = 12; p.Nod = -0.5f; }), Ease.Out, least: 3),
                St(0.28f, PriestEase(rest), Ease.Both, least: 6));
        }

        // The staff's foot brought down on the floor ahead with the knees under it, and drawn up again as the water comes.
        static Clip PriestSpring(Pose rest)
        {
            var raised = With(PriestEase(rest), (ref Pose p) =>
            {
                p.HandR = V(3, 4.5f, 14); p.HandL = V(0, 4.5f, 12); p.Pitch = 88; p.Drop = -1; p.Nod = -0.6f; p.Hop = 0.6f; p.Glow = 0.6f;
            });
            var struck = With(PriestEase(rest), (ref Pose p) =>
            {
                p.HandR = V(5, 6, 8.5f); p.HandL = V(2, 6, 6.5f); p.Pitch = 74; p.Lean = 2.4f; p.Drop = 4.2f; p.Nod = 1.4f; p.Glow = 1;
                p.FootL = V(-3.5f, 4, 0); p.FootR = V(3.5f, -3, 0);
            });
            var drawn = With(raised, (ref Pose p) => { p.HandR = V(3, 4.5f, 12.5f); p.HandL = V(-6.5f, 4, 10.5f); p.Both = 0; p.Hop = 0; p.Drop = -0.6f; p.Glow = 1; });
            return PriestBuild(rest,
                St(0.04f, raised, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, struck, Ease.In, Beat.Strike, least: 3),
                St(0.16f, With(struck, (ref Pose p) => p.Drop = 4.7f), Ease.Out, least: 3),
                St(0.24f, drawn, Ease.Both, least: 6),
                St(0.12f, With(drawn, (ref Pose p) => p.HandL.U = 11.4f), Ease.Out, least: 2),
                St(0.26f, PriestEase(rest), Ease.Both, least: 6));
        }

        // Hugged tight and thrown open: both arms flung wide, the breast to the sky, off the floor with it and down softly.
        static Clip PriestNova(Pose rest)
        {
            var held = With(PriestEase(rest), (ref Pose p) => { p.HandR = V(2, 3.2f, 8); p.HandL = V(-1, 3.4f, 7); p.Drop = 2.8f; p.Nod = 1.4f; p.Shut = 1; p.Glow = 0.8f; });
            var burst = With(rest, (ref Pose p) =>
            {
                p.HandR = V(9.5f, 1, 12.5f); p.HandL = V(-9.5f, 1, 12.5f);
                p.Yaw = -86; p.Pitch = 42; p.Lean = -1.8f; p.Drop = -1; p.Nod = -1; p.Hop = 2; p.Glow = 1;
                p.FootR = V(4, 0, 0); p.FootL = V(-4, 0, 0);
            });
            var landed = With(burst, (ref Pose p) => { p.Hop = 0; p.Drop = 1.8f; p.Lean = 0; p.Nod = 0; p.HandR = V(9.5f, 1.5f, 10.5f); p.HandL = V(-9.5f, 1.5f, 10.5f); });
            return PriestBuild(rest,
                St(0.035f, held, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, burst, Ease.Out, Beat.Strike, least: 3),
                St(0.12f, With(burst, (ref Pose p) => { p.Hop = 2.6f; p.HandR.U = 13.2f; p.HandL.U = 13.2f; }), Ease.Out, least: 3),
                St(0.09f, landed, Ease.In, least: 3),
                St(0.14f, With(landed, (ref Pose p) => p.Drop = 2.2f), Ease.Out, least: 2),
                St(0.28f, PriestEase(rest), Ease.Both, least: 6));
        }

        // The staff laid level across both palms and held up to the sky; something is set down on it, and it is brought
        // to the breast with great care.
        static Clip PriestAngel(Pose rest)
        {
            var gathered = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4, 5, 9); p.HandL = V(-4, 5, 9); p.Yaw = -88; p.Pitch = 34; p.Drop = 1.6f; p.Nod = 0.8f; p.Glow = 0.6f;
                p.FootL = V(-3, 2, 0); p.FootR = V(3, -2, 0);
            });
            var offered = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5.5f, 3, 17); p.HandL = V(-5.5f, 3, 17); p.Yaw = -66; p.Pitch = 8; p.Lean = -1.2f; p.Drop = -1; p.Nod = -1.2f; p.Glow = 1;
                p.FootL = V(-3, 2, 0); p.FootR = V(3, -2, 0);
            });
            var taken = With(offered, (ref Pose p) => { p.HandR = V(5, 4, 15); p.HandL = V(-5, 4, 15); p.Drop = 1; p.Lean = 0; p.Nod = -0.4f; });
            return PriestBuild(rest,
                St(0.05f, gathered, Ease.Out, Beat.Strike, least: 3),
                St(0.16f, offered, Ease.Both, Beat.Swing, least: 4),
                St(0.24f, With(offered, (ref Pose p) => { p.HandR.U = 17.6f; p.HandL.U = 17.6f; }), Ease.Out, least: 3),
                St(0.12f, taken, Ease.Both, least: 3),
                St(0.3f, With(PriestEase(rest), (ref Pose p) => { p.Nod = 1.4f; p.Shut = 1; p.Drop = 0.8f; p.Glow = 0.8f; }), Ease.Both, least: 7),
                St(0.16f, With(PriestEase(rest), (ref Pose p) => { p.Nod = 1.4f; p.Shut = 1; p.Drop = 0.5f; p.Glow = 0.5f; }), least: 2),
                St(0.16f, PriestEase(rest), Ease.Both, least: 3));
        }

        // Down on one knee behind the staff, the brow against it and the eyes shut; then up, slower than they went down.
        static Clip PriestFaith(Pose rest)
        {
            var kneeling = With(PriestEase(rest), (ref Pose p) =>
            {
                p.HandR = V(5, 5, 10.5f); p.HandL = V(1.5f, 5, 9); p.Yaw = -60; p.Pitch = 74; p.Lean = 1.8f; p.Drop = 6; p.Nod = 2.2f; p.Shut = 1; p.Glow = 0.5f;
                p.FootL = V(-3.2f, 3.5f, 0); p.FootR = V(3.2f, -4.5f, 0);
            });
            var praying = With(kneeling, (ref Pose p) => { p.Glow = 1; p.Drop = 6.4f; });
            return PriestBuild(rest,
                St(0.12f, kneeling, Ease.Both, Beat.Swing, least: 4),
                St(0.22f, praying, Ease.Out, least: 3),
                St(0.24f, With(kneeling, (ref Pose p) => { p.Glow = 1; p.Drop = 5.6f; p.Nod = 1.8f; }), Ease.Both, least: 3),
                St(0.36f, With(PriestEase(rest), (ref Pose p) => { p.Glow = 0.8f; p.Drop = -0.8f; p.Nod = -0.4f; }), Ease.Both, least: 9),
                St(0.2f, PriestEase(rest), Ease.Both, least: 3));
        }

        // The left hand thrown out and shut on something, then hauled back to the hip with the weight going back after it,
        // and kept there: the chain is drawn tight by the hand that holds it.
        static Clip PriestChain(Pose rest)
        {
            var caught = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7, -3, 9); p.HandL = V(-1.5f, 8.5f, 10.5f);
                p.Yaw = -125; p.Pitch = 66; p.Twist = -30; p.Lean = 3; p.Drop = 1.8f; p.Glow = 1;
                p.FootL = V(-3, 5, 0); p.FootR = V(3, -3, 0);
            });
            var hauled = With(caught, (ref Pose p) =>
            {
                p.HandR = V(6.5f, 3.5f, 9.5f); p.HandL = V(-6, 0.5f, 6.5f);
                p.Yaw = -60; p.Twist = 22; p.Lean = -2; p.Drop = 3.6f; p.Nod = 0.4f;
                p.FootL = V(-3.5f, 4.5f, 0); p.FootR = V(3.5f, -4, 0);
            });
            return PriestBuild(rest,
                St(0.05f, caught, Ease.Out, Beat.Strike, least: 3),
                St(0.13f, With(caught, (ref Pose p) => { p.Lean = 3.4f; p.HandL.F = 9; }), Ease.Out, least: 3),
                St(0.11f, hauled, Ease.In, Beat.Swing, least: 4),
                St(0.3f, With(hauled, (ref Pose p) => { p.Drop = 4; p.HandL.F = 0; p.Lean = -2.3f; }), Ease.Out, least: 4),
                St(0.3f, PriestEase(rest), Ease.Both, least: 7));
        }

        // Both arms drawn up from low at the sides to overhead like wings opening, the breath held at the top, and let
        // down again as slowly as it lands on everyone.
        static Clip PriestGreat(Pose rest)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8, 1.5f, 6.5f); p.HandL = V(-8, 1.5f, 6.5f); p.Yaw = -84; p.Pitch = 60; p.Drop = 2.8f; p.Nod = 1.4f; p.Shut = 1; p.Glow = 0.5f;
                p.FootR = V(3.5f, -1.5f, 0); p.FootL = V(-3.5f, 1.5f, 0);
            });
            var wide = With(low, (ref Pose p) => { p.HandR = V(10, 1, 11.5f); p.HandL = V(-10, 1, 11.5f); p.Drop = 0; p.Nod = 0; p.Shut = 0; p.Glow = 1; });
            var high = With(low, (ref Pose p) =>
            {
                p.HandR = V(6.5f, 1.5f, 17); p.HandL = V(-6.5f, 1.5f, 17); p.Pitch = 80; p.Drop = -1; p.Lean = -1.2f; p.Nod = -1.2f; p.Hop = 1.4f; p.Shut = 0; p.Glow = 1;
            });
            return PriestBuild(rest,
                St(0.06f, low, Ease.Out, Beat.Strike, least: 3),
                St(0.11f, wide, Ease.In, Beat.Swing, least: 4),
                St(0.11f, high, Ease.Out, Beat.Swing, least: 4),
                St(0.34f, With(high, (ref Pose p) => { p.HandR.U = 17.8f; p.HandL.U = 17.8f; p.Hop = 2; }), Ease.Out, least: 4),
                St(0.4f, With(wide, (ref Pose p) => { p.HandR = V(9, 2.5f, 9); p.HandL = V(-9, 2.5f, 9); p.Drop = 0.8f; p.Nod = 0.8f; }), Ease.Both, least: 10),
                St(0.32f, PriestEase(rest), Ease.Both, least: 7));
        }

        // The sky opened: the staff driven up with both hands, and the body lifted after it and hung there with the arms
        // out while the wings are open; let down, and onto one knee for those who got up.
        static Clip PriestResurrection(Pose rest)
        {
            var driven = With(PriestEase(rest), (ref Pose p) =>
            {
                p.HandR = V(5.5f, 2, 17); p.HandL = V(2, 2.5f, 15.5f); p.Yaw = -70; p.Pitch = 80; p.Lean = -1; p.Drop = -1; p.Nod = -1.2f; p.Hop = 1.4f; p.Glow = 1;
            });
            var hung = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8, 5, 13); p.HandL = V(-8, 4, 13.5f); p.Yaw = -42; p.Pitch = 62; p.Lean = -1.4f; p.Drop = -1; p.Nod = -1; p.Hop = 5; p.Glow = 1;
                p.FootR = V(1.6f, -0.5f, 0); p.FootL = V(-1.6f, -1.5f, 0.6f);
            });
            var floated = With(hung, (ref Pose p) => { p.Hop = 6; p.HandR.U = 14; p.HandL.U = 14.5f; });
            var down = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7, 4.5f, 9.5f); p.HandL = V(-7.5f, 3, 9.5f); p.Yaw = -58; p.Pitch = 78; p.Drop = 1.6f; p.Nod = 0.8f; p.Glow = 1;
                p.FootR = V(3, -2, 0); p.FootL = V(-3, 2, 0);
            });
            var kneeling = With(PriestEase(rest), (ref Pose p) =>
            {
                p.HandR = V(5, 5, 10.5f); p.HandL = V(1.5f, 5, 9); p.Yaw = -60; p.Pitch = 74; p.Lean = 1.8f; p.Drop = 6; p.Nod = 2; p.Shut = 1; p.Glow = 0.8f;
                p.FootL = V(-3.2f, 3.5f, 0); p.FootR = V(3.2f, -4.5f, 0);
            });
            return PriestBuild(rest,
                St(0.08f, driven, Ease.Out, Beat.Strike, least: 4),
                St(0.22f, With(driven, (ref Pose p) => p.HandR.U = 18), Ease.Out, least: 3),
                St(0.2f, hung, Ease.Both, Beat.Swing, least: 6),
                St(0.4f, floated, Ease.Both, least: 5),
                St(0.4f, With(hung, (ref Pose p) => p.Hop = 4.6f), Ease.Both, least: 5),
                St(0.26f, down, Ease.In, least: 7),
                St(0.24f, kneeling, Ease.Both, least: 7),
                St(0.3f, With(kneeling, (ref Pose p) => p.Drop = 6.4f), Ease.Out, least: 3),
                St(0.36f, PriestEase(rest), Ease.Both, least: 9));
        }

        // The staff raised to the full length of the arm and brought down ahead, level: the pillars come down where it
        // points, and it is held out over them until the bell has rung twice.
        static Clip PriestGrace(Pose rest)
        {
            var raised = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4, 1.5f, 17.5f); p.HandL = V(-5, 4, 10); p.Yaw = -40; p.Pitch = 86; p.Lean = -1.6f; p.Drop = -1; p.Nod = -1.2f; p.Hop = 1.2f; p.Glow = 1;
                p.FootR = V(3, -2, 0); p.FootL = V(-3, 2, 0);
            });
            var brought = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4, 7.5f, 11); p.HandL = V(-6.5f, 4.5f, 12); p.Yaw = -6; p.Pitch = 22; p.Twist = 12; p.Lean = 2.6f; p.Drop = 3; p.Nod = 0.6f; p.Glow = 1;
                p.FootR = V(3.5f, -4, 0); p.FootL = V(-3.5f, 4.5f, 0);
            });
            var again = With(brought, (ref Pose p) => { p.HandR.U = 12.6f; p.HandL = V(-7, 4, 14); p.Pitch = 32; p.Drop = 1.4f; p.Lean = 1.6f; p.Nod = -0.4f; });
            return PriestBuild(rest,
                St(0.08f, raised, Ease.Out, Beat.Strike, least: 4),
                St(0.2f, With(raised, (ref Pose p) => { p.HandR.U = 18; p.Hop = 1.6f; }), Ease.Out, least: 3),
                St(0.12f, brought, Ease.In, Beat.Swing, least: 5),
                St(0.3f, With(brought, (ref Pose p) => p.Drop = 3.5f), Ease.Out, least: 3),
                St(0.22f, again, Ease.Both, least: 5),
                St(0.14f, brought, Ease.In, least: 4),
                St(0.34f, With(brought, (ref Pose p) => { p.Drop = 3.4f; p.Glow = 0.7f; }), Ease.Out, least: 3),
                St(0.36f, PriestEase(rest), Ease.Both, least: 9));
        }
    }
}
