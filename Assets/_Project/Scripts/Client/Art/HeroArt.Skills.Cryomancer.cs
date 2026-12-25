using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The cryomancer's motions (Docs/PlayerMotion.md 3): slow hands and a still body. The cold is pressed down with the
    // open left hand, held without moving, and broken by closing it: the fist drawn in is always the moment the ice goes
    // (SkillFx.New.Cryomancer.cs has the same times).
    static partial class HeroArt
    {
        static partial void CryomancerClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            switch (what)
            {
                case "ice_bolt": clip = CryomancerBolt(rest); break;
                case "rime_ring": clip = CryomancerRing(rest); break;
                case "ice_armor": clip = CryomancerArmor(rest); break;
                case "ice_field": clip = CryomancerField(rest); break;
                case "deep_freeze": clip = CryomancerFreeze(rest); break;
                case "frost_spear": clip = CryomancerSpear(rest); break;
                case "shatter": clip = CryomancerShatter(rest); break;
                case "ice_wall": clip = CryomancerWall(rest); break;
                case "frost_spirit": clip = CryomancerSpirit(rest); break;
                case "chill_aura": clip = CryomancerBreath(rest); break;
                case "snowstorm": clip = CryomancerStorm(rest); break;
                case "absolute_zero": clip = CryomancerZero(rest); break;
                case "glacier": clip = CryomancerGlacier(rest); break;
            }
        }

        // The left hand closed and drawn in to the chest, the body turned after it and a little lower: what breaks the ice.
        static Pose CryomancerFist(Pose rest) => With(rest, (ref Pose p) =>
        {
            p.HandL = V(-3.2f, 3.2f, 8.5f); p.HandR = V(7, 0.8f, 7.2f); p.Twist = 20; p.Lean = 1.2f; p.Drop = 2.4f; p.Nod = 1.2f; p.Glow = 1;
            p.FootR = V(3.4f, -1.5f, 0); p.FootL = V(-3.4f, 1.5f, 0);
        });

        // The staff's end put forward once, short and exact, and brought back upright.
        static Clip CryomancerBolt(Pose rest)
        {
            var back = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6, 0.5f, 9); p.HandL = V(-4.5f, 4.5f, 9); p.Yaw = -30; p.Pitch = 48; p.Twist = -14; p.Lean = -0.8f; p.Drop = 0.8f; p.Glow = 0.5f;
            });
            var put = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.8f, 7.5f, 9.3f); p.HandL = V(-6.8f, -2.2f, 7.2f); p.Yaw = 0; p.Pitch = 3; p.Twist = 24; p.Lean = 3; p.Drop = 1.8f; p.Glow = 1;
                p.FootR = V(3, 3.8f, 0); p.FootL = V(-3, -2.8f, 0);
            });
            return Build(rest,
                St(0.04f, back, Ease.In, Beat.Swing, least: 2),
                St(0.04f, put, Ease.Even, Beat.Strike, least: 2),
                St(0.12f, With(put, (ref Pose p) => { p.HandR = V(4, 7, 9.5f); p.Pitch = 6; }), Ease.Out, least: 2),
                St(0.1f, With(put, (ref Pose p) => { p.HandR = V(5.5f, 4, 9); p.Yaw = -26; p.Pitch = 40; p.Twist = 8; p.Lean = 1; p.Drop = 1; p.HandL = V(-6.2f, -1, 6.2f); p.FootR = V(3, 1.8f, 0); p.FootL = V(-3, -1.2f, 0); p.Glow = 0.4f; }), Ease.Both, least: 3),
                St(0.14f, rest, Ease.Both, least: 3));
        }

        // The staff lifted a hand's breadth and its foot knocked on the floor.
        static Clip CryomancerRing(Pose rest)
        {
            var lifted = With(rest, (ref Pose p) => { p.HandR = V(6.2f, 2.8f, 12); p.HandL = V(-5.5f, 2, 9); p.Pitch = 86; p.Drop = -0.8f; p.Lean = -0.6f; p.Nod = -0.4f; p.Glow = 0.6f; });
            var knocked = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.2f, 2.8f, 5.6f); p.HandL = V(-8.2f, 1.5f, 5.4f); p.Pitch = 88; p.Drop = 3.4f; p.Lean = 1.4f; p.Nod = 1.6f; p.Glow = 1;
                p.FootR = V(4, 0.8f, 0); p.FootL = V(-4, -0.8f, 0);
            });
            return Build(rest,
                St(0.05f, lifted, Ease.Out, Beat.Swing, least: 2),
                St(0.04f, knocked, Ease.In, Beat.Strike, least: 2),
                St(0.2f, With(knocked, (ref Pose p) => { p.HandL = V(-8.4f, 1.5f, 5.9f); p.Drop = 3; }), Ease.Out, least: 2),
                // The hand that was held flat over the floor turns over, and the crown snaps.
                St(0.17f, With(knocked, (ref Pose p) => { p.HandL = V(-7, 2.5f, 8.2f); p.HandR = V(6.4f, 2.2f, 6.2f); p.Drop = 1.6f; p.Nod = 0.6f; p.Lean = 0.6f; }), Ease.Both, least: 3),
                St(0.05f, With(knocked, (ref Pose p) => { p.HandL = V(-4.2f, 2.6f, 7.6f); p.HandR = V(6.4f, 2, 6.4f); p.Drop = 2; p.Nod = 1; p.Lean = 0.6f; p.Twist = 8; }), Ease.In, Beat.Swing, least: 1),
                St(0.1f, With(knocked, (ref Pose p) => { p.HandL = V(-4.2f, 2.4f, 7.4f); p.HandR = V(6.4f, 1.8f, 6.6f); p.Drop = 1.6f; p.Nod = 0.8f; p.Lean = 0.4f; p.Twist = 6; p.Glow = 0.5f; }), Ease.Out),
                St(0.18f, rest, Ease.Both, least: 4));
        }

        // Arms crossed over the chest while the plates come in; opened when they have shut, the chest out in them.
        static Clip CryomancerArmor(Pose rest)
        {
            var crossed = With(rest, (ref Pose p) =>
            {
                p.HandR = V(0.8f, 4.6f, 8.6f); p.HandL = V(-0.6f, 5.2f, 10.2f); p.Yaw = 60; p.Pitch = 62; p.Drop = 2.4f; p.Lean = 1.4f; p.Nod = 1.8f; p.Shut = 1; p.Glow = 0.6f;
                p.FootR = V(2.6f, 0.5f, 0); p.FootL = V(-2.6f, -0.5f, 0);
            });
            var open = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8.8f, 0.5f, 8); p.HandL = V(-8.8f, 0.5f, 7.6f); p.Yaw = -80; p.Pitch = 82; p.Drop = 1; p.Lean = -1.4f; p.Nod = -0.8f; p.Glow = 1;
                p.FootR = V(4.2f, 0.6f, 0); p.FootL = V(-4.2f, -0.6f, 0);
            });
            return Build(rest,
                St(0.11f, crossed, Ease.Out, Beat.Strike, least: 3),
                St(0.14f, With(crossed, (ref Pose p) => { p.Drop = 3; p.Nod = 2.2f; }), Ease.Out, least: 2),
                St(0.06f, open, Ease.In, Beat.Swing, least: 3),
                St(0.22f, With(open, (ref Pose p) => { p.Drop = 0.6f; p.HandL.U = 7; }), Ease.Out, least: 3),
                St(0.2f, rest, Ease.Both, least: 4));
        }

        // The staff's end dragged low across the front from right to left, and the open hand sent after the rime.
        static Clip CryomancerField(Pose rest)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8, 1.5f, 5.2f); p.HandL = V(-4.5f, 2.5f, 8); p.Yaw = -62; p.Pitch = -6; p.Twist = -24; p.Drop = 3; p.Lean = 1.4f; p.Nod = 0.8f; p.Glow = 0.6f;
                p.FootR = V(4, 1, 0); p.FootL = V(-3.6f, -1, 0);
            });
            var across = With(rest, (ref Pose p) =>
            {
                p.HandR = V(2.2f, 7, 4.8f); p.HandL = V(-7.5f, -1, 7); p.Yaw = 34; p.Pitch = -14; p.Twist = 26; p.Drop = 4.2f; p.Lean = 2.8f; p.Nod = 1.2f; p.Glow = 1;
                p.FootR = V(4, 3.4f, 0); p.FootL = V(-3.8f, -2.8f, 0);
            });
            var sent = With(across, (ref Pose p) =>
            {
                p.HandR = V(7, -0.5f, 6); p.HandL = V(-3.4f, 8, 6.6f); p.Yaw = -50; p.Pitch = 30; p.Twist = -18; p.Drop = 3; p.Lean = 2.6f; p.Nod = 0.8f;
                p.FootR = V(3.8f, -2, 0); p.FootL = V(-3.4f, 3.2f, 0);
            });
            return Build(rest,
                St(0.05f, low, Ease.In, Beat.Swing, least: 2),
                St(0.06f, across, Ease.Even, Beat.Strike, least: 3),
                St(0.07f, With(across, (ref Pose p) => p.Yaw = 44), Ease.Out),
                St(0.13f, sent, Ease.Both, least: 5),
                St(0.2f, With(sent, (ref Pose p) => { p.HandL = V(-3.6f, 8.2f, 5.6f); p.Drop = 3.6f; }), Ease.Out, least: 3),
                St(0.24f, rest, Ease.Both, least: 5));
        }

        // Both hands brought down from overhead as if through deep water, pressed to the floor's cold; then the fist.
        static Clip CryomancerFreeze(Pose rest)
        {
            var high = With(rest, (ref Pose p) => { p.HandR = V(6.4f, 1.5f, 13.6f); p.HandL = V(-6.4f, 2, 14.6f); p.Pitch = 86; p.Drop = -1; p.Lean = -1; p.Nod = -1; p.Glow = 0.7f; });
            var pressed = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.4f, 3, 6.2f); p.HandL = V(-6, 5, 4.2f); p.Pitch = 86; p.Drop = 4.6f; p.Lean = 2.4f; p.Nod = 2; p.Glow = 1;
                p.FootR = V(4.4f, 1, 0); p.FootL = V(-4.4f, -1, 0);
            });
            var fist = CryomancerFist(rest);
            return Build(rest,
                St(0.05f, high, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, pressed, Ease.In, Beat.Strike, least: 3),
                St(0.36f, With(pressed, (ref Pose p) => { p.HandL = V(-6, 5.2f, 3.6f); p.Drop = 5.2f; p.Nod = 2.3f; }), Ease.Out, least: 3),
                St(0.25f, With(rest, (ref Pose p) => { p.HandL = V(-5, 6.6f, 9.6f); p.HandR = V(7, 1.6f, 7.2f); p.Twist = -14; p.Drop = 1.4f; p.Lean = 1; p.Glow = 0.8f; p.FootR = V(3.8f, -0.5f, 0); p.FootL = V(-3.8f, 0.8f, 0); }), Ease.Both, least: 5),
                St(0.06f, fist, Ease.In, Beat.Swing, least: 2),
                St(0.16f, With(fist, (ref Pose p) => p.Drop = 2), Ease.Out, least: 2),
                St(0.2f, rest, Ease.Both, least: 4));
        }

        // The staff thrown forward over the shoulder like a javelin that is not let go of; the ice is.
        static Clip CryomancerSpear(Pose rest)
        {
            var drawn = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.6f, -4.2f, 12); p.HandL = V(-3.8f, 7.2f, 10.2f); p.Yaw = 2; p.Pitch = 6; p.Twist = -38; p.Lean = -2.6f; p.Drop = 1.8f; p.Glow = 0.7f;
                p.FootR = V(3.4f, -4.2f, 0); p.FootL = V(-3, 3, 0);
            });
            var thrown = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.4f, 9, 9.6f); p.HandL = V(-7, -4, 6.6f); p.Yaw = 0; p.Pitch = -4; p.Twist = 36; p.Lean = 5.4f; p.Drop = 4; p.Nod = -0.4f; p.Glow = 1;
                p.FootR = V(3, -5.6f, 0); p.FootL = V(-3.2f, 6.4f, 0);
            });
            return Build(rest,
                St(0.05f, drawn, Ease.Out, Beat.Swing, least: 3),
                St(0.05f, thrown, Ease.In, Beat.Strike, least: 3),
                St(0.24f, With(thrown, (ref Pose p) => { p.HandR = V(3.2f, 9.4f, 8.8f); p.Pitch = -9; p.Drop = 4.5f; p.Lean = 5.8f; }), Ease.Out, least: 3),
                St(0.14f, With(thrown, (ref Pose p) => { p.HandR = V(6.4f, 4, 8.6f); p.HandL = V(-6.4f, -0.5f, 6.4f); p.Yaw = -40; p.Pitch = 46; p.Twist = 10; p.Lean = 2; p.Drop = 2; p.FootR = V(3, -2.4f, 0); p.FootL = V(-3, 2.8f, 0); p.Glow = 0.4f; }), Ease.Both, least: 5),
                St(0.18f, rest, Ease.Both, least: 4));
        }

        // The hand held out open over all of them for a moment, then the fist, right down to the hip; and once more.
        static Clip CryomancerShatter(Pose rest)
        {
            var held = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-3.4f, 7.6f, 11); p.HandR = V(7.2f, -0.5f, 7); p.Twist = -26; p.Lean = 1.6f; p.Drop = 0.6f; p.Glow = 0.6f;
                p.FootR = V(3.4f, -2, 0); p.FootL = V(-3.4f, 2.4f, 0);
            });
            var torn = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-6.6f, -0.8f, 5.2f); p.HandR = V(6.4f, 3, 7.4f); p.Twist = 30; p.Lean = 2.2f; p.Drop = 3.6f; p.Nod = 1.6f; p.Glow = 1;
                p.FootR = V(4, -1.8f, 0); p.FootL = V(-4, 2.2f, 0);
            });
            return Build(rest,
                St(0.05f, held, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, torn, Ease.In, Beat.Strike, least: 2),
                St(0.18f, With(torn, (ref Pose p) => { p.Drop = 4; p.Twist = 33; }), Ease.Out, least: 3),
                // The wrist is turned over and thrown out flat: what is lying about goes too.
                St(0.08f, With(torn, (ref Pose p) => { p.HandL = V(-9, 2.6f, 8.4f); p.Twist = -10; p.Drop = 2; p.Lean = 0; p.Nod = 0.2f; }), Ease.Both, Beat.Swing, least: 3),
                St(0.22f, With(torn, (ref Pose p) => { p.HandL = V(-9.2f, 2, 8); p.Twist = -14; p.Drop = 1.8f; p.Lean = -0.4f; p.Nod = 0; p.HandR = V(6.8f, 2, 7.2f); }), Ease.Out, least: 3),
                St(0.22f, rest, Ease.Both, least: 5));
        }

        // Bent to the floor with both hands on something heavy, and straightened with it, up to the full reach.
        static Clip CryomancerWall(Pose rest)
        {
            var under = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5.8f, 5.4f, 4.4f); p.HandL = V(-5.4f, 5.6f, 4.2f); p.Yaw = -30; p.Pitch = 24; p.Drop = 5; p.Lean = 3; p.Nod = 1.4f; p.Glow = 0.6f;
                p.FootR = V(4.2f, 1.2f, 0); p.FootL = V(-4.2f, -1.2f, 0);
            });
            var up = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.4f, 4.4f, 13.4f); p.HandL = V(-6.2f, 4.6f, 14); p.Yaw = -60; p.Pitch = 72; p.Drop = 0; p.Lean = -1.6f; p.Nod = -0.8f; p.Glow = 1;
                p.FootR = V(4.2f, 1.8f, 0); p.FootL = V(-4.2f, -1.8f, 0);
            });
            var ward = With(up, (ref Pose p) => { p.HandR = V(6.8f, 2.8f, 9.4f); p.HandL = V(-4.4f, 7.4f, 10.2f); p.Twist = -14; p.Lean = 1; p.Drop = 1.6f; p.Nod = 0; p.Yaw = -76; p.Pitch = 80; });
            return Build(rest,
                St(0.05f, under, Ease.Out, Beat.Swing, least: 2),
                St(0.07f, up, Ease.In, Beat.Strike, least: 4),
                St(0.26f, With(up, (ref Pose p) => { p.HandR.U = 14.4f; p.HandL.U = 15; p.Drop = -1; p.Lean = -2; }), Ease.Out, least: 3),
                // Set where it is: the palm put flat to it and left there.
                St(0.18f, ward, Ease.Both, least: 5),
                St(0.34f, With(ward, (ref Pose p) => { p.HandL.F = 7.8f; p.Drop = 2; }), Ease.Out, least: 3),
                St(0.24f, rest, Ease.Both, least: 5));
        }

        // The open hand carries something small up beside the head, stays under it while it grows, and lets it go.
        static Clip CryomancerSpirit(Pose rest)
        {
            var cupped = With(rest, (ref Pose p) => { p.HandL = V(-5.2f, 4.4f, 6.4f); p.HandR = V(6.4f, 1.8f, 6.8f); p.Drop = 2; p.Lean = 1; p.Nod = 1.8f; p.Twist = 6; p.Glow = 0.8f; });
            var raised = With(rest, (ref Pose p) => { p.HandL = V(-7.4f, 2.6f, 12.6f); p.HandR = V(6.6f, 1.4f, 7); p.Drop = -0.4f; p.Lean = -0.8f; p.Nod = -1; p.Head = 12; p.Twist = 10; p.Glow = 0.8f; p.FootL = V(-3.6f, 0.8f, 0); });
            var loosed = With(raised, (ref Pose p) => { p.HandL = V(-8.8f, 2, 16.2f); p.Drop = -1.4f; p.Lean = -1.6f; p.Nod = -1.6f; p.Glow = 1; });
            return Build(rest,
                St(0.1f, cupped, Ease.Out, Beat.Strike, least: 3),
                St(0.08f, cupped, Ease.Out),
                St(0.28f, raised, Ease.Both, least: 6),
                St(0.12f, With(raised, (ref Pose p) => { p.HandL.U = 11.6f; p.Drop = 0.8f; }), Ease.Both, least: 2),
                St(0.06f, loosed, Ease.In, Beat.Swing, least: 2),
                St(0.32f, With(loosed, (ref Pose p) => { p.HandL.U = 15.6f; p.Drop = -1; }), Ease.Out, least: 3),
                St(0.28f, rest, Ease.Both, least: 6));
        }

        // A breath drawn in with the hands at the chest, and let out for a long time, the arms going down and wide with it.
        static Clip CryomancerBreath(Pose rest)
        {
            var drawn = With(rest, (ref Pose p) => { p.HandR = V(5.6f, 2.8f, 10.6f); p.HandL = V(-3.6f, 4.2f, 11); p.Drop = -1; p.Lean = -1.8f; p.Nod = -1.4f; p.Glow = 0.4f; });
            var let = With(rest, (ref Pose p) => { p.HandR = V(6.8f, 3.4f, 8.6f); p.HandL = V(-5.6f, 5.6f, 8.8f); p.Drop = 1.6f; p.Lean = 2.2f; p.Nod = 1.2f; p.Shut = 1; p.Glow = 0.8f; p.FootR = V(3.6f, 0.5f, 0); p.FootL = V(-3.6f, -0.5f, 0); });
            var wide = With(rest, (ref Pose p) => { p.HandR = V(9, 1.4f, 7.4f); p.HandL = V(-9.4f, 1.8f, 6.6f); p.Drop = 2.6f; p.Lean = 0.8f; p.Nod = 1.6f; p.Shut = 1; p.Glow = 1; p.FootR = V(4.2f, 0.5f, 0); p.FootL = V(-4.2f, -0.5f, 0); });
            return Build(rest,
                St(0.05f, drawn, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, let, Ease.In, Beat.Strike, least: 2),
                St(0.36f, wide, Ease.Out, least: 7),
                St(0.36f, With(wide, (ref Pose p) => { p.HandL.U = 5.8f; p.Drop = 3; }), Ease.Both, least: 3),
                St(0.14f, With(wide, (ref Pose p) => { p.Shut = 0; p.Nod = 0; p.Drop = 1.6f; p.HandL = V(-8, 1.4f, 6.4f); p.HandR = V(8, 1.4f, 7.2f); p.Lean = 0; }), Ease.Both, least: 3),
                St(0.2f, rest, Ease.Both, least: 4));
        }

        // The staff laid flat overhead and wound round twice, the body swaying under it, then its foot set down hard.
        static Clip CryomancerStorm(Pose rest)
        {
            Pose Wound(float yaw, float sway) => With(rest, (ref Pose p) =>
            {
                p.HandR = V(3 + 1.6f * (float)Math.Cos(yaw / 57.3f), 1.5f + 1.6f * (float)Math.Sin(yaw / 57.3f), 16); p.HandL = V(-6.6f, 2.4f, 11); p.Yaw = yaw; p.Pitch = 6;
                p.Drop = 0.6f; p.Lean = -0.6f; p.Shift = sway; p.Twist = -sway * 7; p.Nod = -0.6f; p.Glow = 1;
                p.FootR = V(4.2f, 0.8f, 0); p.FootL = V(-4.2f, -0.8f, 0);
            });
            var planted = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.2f, 3, 5.8f); p.HandL = V(-8.2f, 1.6f, 9.8f); p.Pitch = 87; p.Drop = 3.4f; p.Lean = 1.2f; p.Nod = 1; p.Glow = 1;
                p.FootR = V(4.2f, 0.8f, 0); p.FootL = V(-4.2f, -0.8f, 0);
            });
            return Build(rest,
                St(0.05f, With(Wound(-60, 0), (ref Pose p) => { p.HandR = V(5, 2, 13); p.Pitch = 44; }), Ease.Out, Beat.Swing, least: 2),
                St(0.06f, Wound(20, 0.5f), Ease.In, Beat.Strike, least: 2),
                St(0.17f, Wound(200, -0.8f), Ease.Even, Beat.Swing, least: 4),
                St(0.16f, Wound(380, 0.8f), Ease.Even, Beat.Swing, least: 4),
                St(0.16f, Wound(560, -0.6f), Ease.Even, Beat.Swing, least: 4),
                St(0.09f, With(Wound(640, 0), (ref Pose p) => { p.HandR = V(6, 3, 13); p.Pitch = 70; }), Ease.Even, Beat.Swing, least: 2),
                // 640 degrees is where -80 is, two turns on.
                St(0.05f, With(planted, (ref Pose p) => p.Yaw = 640), Ease.In, Beat.Swing, least: 2),
                St(0.36f, With(planted, (ref Pose p) => { p.Yaw = 640; p.Drop = 2.8f; p.HandL = V(-8.6f, 1.6f, 10.4f); }), Ease.Out, least: 3),
                St(0.24f, With(rest, (ref Pose p) => p.Yaw = 640), Ease.Both, least: 4));
        }

        // The palm put to the floor, and then nothing: the cryomancer is as still as everything else. Up again slowly with
        // the hand held out over it all, until the ice has given; and the fist.
        static Clip CryomancerZero(Pose rest)
        {
            var knelt = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.8f, 2.4f, 8.6f); p.HandL = V(-3.4f, 6, 1.8f); p.Pitch = 87; p.Twist = -8; p.Drop = 6.6f; p.Lean = 3.6f; p.Nod = 2.4f; p.Shut = 1; p.Glow = 1;
                p.FootR = V(3.8f, -4, 0); p.FootL = V(-3.8f, 3.4f, 0);
            });
            var over = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.2f, 0.8f, 7.4f); p.HandL = V(-5, 6.8f, 11.4f); p.Twist = -18; p.Drop = 0; p.Lean = -0.4f; p.Nod = -0.4f; p.Glow = 0.8f;
                p.FootR = V(3.8f, -1.8f, 0); p.FootL = V(-3.8f, 1.8f, 0);
            });
            var fist = With(CryomancerFist(rest), (ref Pose p) => { p.Drop = 3.6f; p.Nod = 2; p.Shut = 1; p.Twist = 26; });
            return Build(rest,
                St(0.1f, knelt, Ease.In, Beat.Strike, least: 3),
                St(1.0f, knelt, Ease.Even),
                St(0.7f, over, Ease.Both, least: 8),
                St(0.9f, With(over, (ref Pose p) => { p.HandL.U = 12.6f; p.Drop = -0.8f; p.Lean = -1.2f; }), Ease.Both, least: 3),
                St(0.14f, With(over, (ref Pose p) => { p.HandL = V(-5.2f, 7.4f, 12.8f); p.Drop = -1; p.Twist = -24; p.Lean = -1.4f; }), Ease.Both, least: 1),
                St(0.08f, fist, Ease.In, Beat.Swing, least: 3),
                St(0.5f, With(fist, (ref Pose p) => p.Drop = 3.2f), Ease.Out, least: 2),
                St(0.36f, rest, Ease.Both, least: 6));
        }

        // The staff driven down ahead with both hands, a weight dragged up out of the floor on it, held over them with the
        // arms shaking, and pushed over.
        static Clip CryomancerGlacier(Pose rest)
        {
            var over = With(rest, (ref Pose p) => { p.HandR = V(4.6f, 1.5f, 15); p.HandL = V(-3.4f, 2.4f, 14.6f); p.Yaw = -20; p.Pitch = 62; p.Drop = -1.2f; p.Lean = -2; p.Nod = -0.8f; p.Glow = 0.6f; });
            var driven = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4, 6.8f, 5); p.HandL = V(-3.2f, 6.4f, 5.4f); p.Yaw = -6; p.Pitch = -26; p.Drop = 5.2f; p.Lean = 4.4f; p.Nod = 1.4f; p.Glow = 1;
                p.FootR = V(4.2f, -3.6f, 0); p.FootL = V(-4.2f, 4, 0);
            });
            var borne = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.2f, 3.4f, 14.6f); p.HandL = V(-7.4f, 3.6f, 15); p.Yaw = -70; p.Pitch = 78; p.Drop = 1.4f; p.Lean = -2.2f; p.Nod = -1; p.Glow = 1;
                p.FootR = V(4.6f, -2.4f, 0); p.FootL = V(-4.6f, 2.6f, 0);
            });
            var pushed = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5.8f, 8, 8.4f); p.HandL = V(-5, 8.4f, 8.6f); p.Yaw = -50; p.Pitch = 58; p.Drop = 4.4f; p.Lean = 5; p.Nod = 0.6f; p.Glow = 1;
                p.FootR = V(3.8f, -5, 0); p.FootL = V(-3.8f, 5.6f, 0);
            });
            return Build(rest,
                St(0.05f, over, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, driven, Ease.In, Beat.Strike, least: 3),
                St(0.12f, With(driven, (ref Pose p) => p.Drop = 5.8f), Ease.Out),
                St(0.42f, borne, Ease.Both, Beat.Swing, least: 6),
                St(0.85f, With(borne, (ref Pose p) => { p.HandR.U = 13.8f; p.HandL.U = 14.2f; p.Drop = 2.4f; }), Ease.Both, least: 2),
                St(0.85f, With(borne, (ref Pose p) => { p.Drop = 1; p.Lean = -2.8f; }), Ease.Both, least: 2),
                St(0.4f, With(borne, (ref Pose p) => { p.HandR = V(7, 0.8f, 11.4f); p.HandL = V(-6.6f, 0.6f, 11.6f); p.Drop = 3; p.Lean = -3; p.Nod = 0; }), Ease.Both, least: 2),
                St(0.09f, pushed, Ease.In, Beat.Swing, least: 3),
                St(0.55f, With(pushed, (ref Pose p) => { p.Drop = 5; p.Lean = 5.6f; p.HandR.F = 8.6f; p.HandL.F = 9; }), Ease.Out, least: 2),
                St(0.36f, rest, Ease.Both, least: 5));
        }
    }
}
