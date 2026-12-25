using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The fire mage's motions (Docs/PlayerMotion.md 4). The staff in the right hand leads and steadies; the fire is in
    // the left: it is cupped, grown and thrown, dragged over the floor, wound round the body with both arms. The body
    // drops under each spell and comes up with the flames, and the hand stays where it let the fire go for a moment.
    static partial class HeroArt
    {
        static Clip FireMageBuild(Pose from, params Stage[] stages) => Build(from, stages);

        static partial void FireMageClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // Written for a staff's hold (a staff, a wand, an orb...): with a blade in hand the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Staff) return;
            switch (what)
            {
                case OwnHurt: clip = FireMageHurt(rest); break;
                case "fireball": clip = FireMageFireball(rest); break;
                case "flame_brand": clip = FireMageBrand(rest); break;
                case "fire_ring": clip = FireMageRing(rest); break;
                case "burning_ground": clip = FireMageGround(rest); break;
                case "ignite": clip = FireMageIgnite(rest); break;
                case "meteor": clip = FireMageMeteor(rest); break;
                case "flame_burst": clip = FireMageBurst(rest); break;
                case "flame_shield": clip = FireMageShield(rest); break;
                case "fire_pillar": clip = FireMagePillar(rest); break;
                case "combustion": clip = FireMageCombustion(rest); break;
                case "inferno": clip = FireMageInferno(rest); break;
                case "meteor_shower": clip = FireMageShower(rest); break;
                case "phoenix_descent": clip = FireMagePhoenix(rest); break;
            }
        }

        // Where a pose holds its fire, in pixels from the feet (up is up): what the effects are drawn from
        // (SkillFx.New.FireMage.cs), so a flame sits in the hand whichever way the caster faces.
        internal enum FireMageHold { Left, Right, Both, Stone }

        internal static (float X, float Y) FireMageAt(string pose, float dir, FireMageHold hold)
        {
            var (look, flip) = WayOf(dir / Deg);
            var j = Solve(look, FireMagePose(pose, RestOf(HeroWeapon.Staff)), HeroWeapon.Staff).Joints;
            var (x, y) = hold switch
            {
                FireMageHold.Left => (j.LeftX, j.LeftY),
                FireMageHold.Right => (j.RightX, j.RightY),
                FireMageHold.Stone => (j.TipX, j.TipY),
                _ => ((j.LeftX + j.RightX) / 2, (j.LeftY + j.RightY) / 2),
            };
            return ((flip ? -1 : 1) * (x - FeetX), FeetY - y);
        }

        static Pose FireMagePose(string pose, Pose rest)
        {
            switch (pose)
            {
                // The fire cupped back by the ear, the staff out ahead for balance, the weight on the back foot.
                case "fireball_back":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 34; p.Lean = -1.5f; p.Drop = 2; p.Glow = 0.4f;
                        p.HandL = V(-8, -3, 12); p.HandR = V(6, 5, 9); p.Yaw = -20; p.Pitch = 58;
                        p.FootR = V(3, 3, 0); p.FootL = V(-3, -4, 0);
                    });
                // Thrown: the whole left side through after it, the staff swung out behind.
                case "fireball":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -34; p.Lean = 4.5f; p.Drop = 3.4f; p.Glow = 0.4f;
                        p.HandL = V(-2, 9, 9); p.HandR = V(8, -3, 7); p.Yaw = -112; p.Pitch = 48;
                        p.FootR = V(3, 7, 0); p.FootL = V(-3, -5.5f, 0);
                    });
                // The staff laid level across the chest, the burning palm at its near end.
                case "brand_low":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -14; p.Lean = 1; p.Drop = 2.5f; p.Nod = 0.8f;
                        p.HandR = V(6, 3.5f, 8); p.Yaw = 78; p.Pitch = 14; p.HandL = V(2.5f, 5.5f, 8);
                        p.FootR = V(3.5f, -1, 0); p.FootL = V(-3.5f, 1.5f, 0);
                    });
                // Wiped to its end: the fire runs along after the palm.
                case "brand_wiped":
                    return With(FireMagePose("brand_low", rest), (ref Pose p) => { p.Twist = 14; p.HandL = V(-8.5f, 4, 10.5f); p.Glow = 1; p.Drop = 2; });
                // And held up alight.
                case "brand":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 12; p.Lean = -0.8f; p.Drop = -0.8f; p.Hop = 0.8f; p.Glow = 1;
                        p.HandR = V(5.5f, 3.5f, 15); p.Yaw = -20; p.Pitch = 80; p.HandL = V(-8, 0, 7);
                        p.FootR = V(3.5f, 1.5f, 0); p.FootL = V(-3.5f, -1.5f, 0);
                    });
                // Arms gathered, low, to spin.
                case "ring_low":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 4.5f; p.Lean = 2; p.Twist = -30; p.Nod = 1;
                        p.HandR = V(4, 4, 6); p.Yaw = 40; p.Pitch = 20; p.HandL = V(3, 5, 5); p.Glow = 0.5f;
                        p.FootR = V(4, 2, 0); p.FootL = V(-4, -2, 0);
                    });
                // Flung out level, both arms wide, the ring running from the hands.
                case "ring":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 3; p.Lean = 0.5f; p.Twist = 18;
                        p.HandR = V(9, 1, 8); p.Yaw = -88; p.Pitch = 6; p.HandL = V(-9, 1, 8.5f); p.Glow = 1;
                        p.FootR = V(4.5f, -2.5f, 0); p.FootL = V(-4.5f, 2.5f, 0);
                    });
                // A handful of fire held high to the side before it is poured out.
                case "ground_high":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 22; p.Lean = -1; p.Drop = -0.5f; p.Hop = 0.6f;
                        p.HandL = V(-7, 1, 15); p.HandR = V(6.5f, 1, 7); p.Glow = 0.5f;
                        p.FootR = V(3, 1, 0); p.FootL = V(-3, -2, 0);
                    });
                // Pressed flat toward the floor ahead, down over the front knee.
                case "ground":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -20; p.Lean = 6; p.Drop = 5.5f; p.Nod = 0.6f; p.Glow = 0.7f;
                        p.HandL = V(-3, 8.5f, 2.5f); p.HandR = V(8, -3, 8.5f); p.Yaw = -105; p.Pitch = 34;
                        p.FootL = V(-3, 6.5f, 0); p.FootR = V(3, -6, 0);
                    });
                // Arms crossed tight over the chest, the head down: every fire held in.
                case "ignite_shut":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 3.5f; p.Lean = 2; p.Nod = 1.8f; p.Shut = 1; p.Glow = 0.3f;
                        p.HandR = V(-3, 5, 9); p.Yaw = 50; p.Pitch = 62; p.HandL = V(3.5f, 5.5f, 9);
                        p.FootR = V(2.5f, 0.5f, 0); p.FootL = V(-2.5f, -0.5f, 0);
                    });
                // Torn open: chest out, head back, the fingers snapped.
                case "ignite":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = -1; p.Hop = 1.4f; p.Lean = -3; p.Nod = -1; p.Glow = 1;
                        p.HandR = V(9, -1, 13); p.Yaw = -86; p.Pitch = 50; p.HandL = V(-9, -1, 13);
                        p.FootR = V(4, -1.5f, 0); p.FootL = V(-4, 2, 0);
                    });
                // Both hands up at the sky on the toes, taking hold of something heavy.
                case "meteor_high":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = -1.5f; p.Hop = 2.4f; p.Lean = -2.5f; p.Nod = -1; p.Glow = 1;
                        p.HandR = V(4, 1, 16); p.Yaw = -40; p.Pitch = 84; p.HandL = V(-5, 1, 16);
                        p.FootR = V(3, 2, 0); p.FootL = V(-3, -2.5f, 0);
                    });
                // Hauled down with the whole weight.
                case "meteor":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 5.5f; p.Lean = 6; p.Nod = 1; p.Glow = 1; p.Twist = 6;
                        p.HandR = V(3.5f, 8.5f, 6); p.Yaw = 4; p.Pitch = 6; p.HandL = V(-5, 7, 3.5f);
                        p.FootR = V(3, -6.5f, 0); p.FootL = V(-3, 6.5f, 0);
                    });
                // Three fires between the fingers, the arm wound across the chest.
                case "burst_wound":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -42; p.Lean = 1; p.Drop = 3; p.Glow = 0.4f;
                        p.HandL = V(6, 3.5f, 9.5f); p.HandR = V(7, -3, 7); p.Yaw = -120; p.Pitch = 60;
                        p.FootL = V(-3, 3.5f, 0); p.FootR = V(3, -3.5f, 0);
                    });
                // Dealt out in one backhand, right to left.
                case "burst":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 34; p.Lean = 3; p.Drop = 3; p.Glow = 0.4f;
                        p.HandL = V(-8.5f, 5, 9.5f); p.HandR = V(6.5f, 2, 6.5f); p.Yaw = -50; p.Pitch = 62;
                        p.FootL = V(-3, 6, 0); p.FootR = V(3, -5, 0);
                    });
                // Low, both arms swept wide near the floor.
                case "shield_low":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 5; p.Lean = 2.5f; p.Nod = 1;
                        p.HandR = V(9, 2, 4); p.Yaw = -70; p.Pitch = 20; p.HandL = V(-9, 2, 4); p.Glow = 0.5f;
                        p.FootR = V(4.5f, 0, 0); p.FootL = V(-4.5f, 0, 0);
                    });
                // Drawn up round the body: the staff upright before the face in both hands, the coat of fire closed.
                case "shield":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 1.5f; p.Lean = 0; p.Glow = 1;
                        p.HandR = V(1.5f, 6, 9); p.Yaw = 0; p.Pitch = 86; p.HandL = V(-2, 6, 11); p.Both = 1;
                        p.FootR = V(4.5f, -1.5f, 0); p.FootL = V(-4.5f, 1.5f, 0);
                    });
                // On one knee, the palm on the floor: the fire goes in there.
                case "pillar_down":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 7; p.Lean = 6; p.Nod = 1.6f; p.Glow = 0.8f; p.Twist = -10;
                        p.HandL = V(-4, 7.5f, 0.5f); p.HandR = V(7.5f, 1, 9); p.Yaw = -80; p.Pitch = 82;
                        p.FootL = V(-3, 5.5f, 0); p.FootR = V(3, -5.5f, 0);
                    });
                // Torn up out of the ground again, the open hand over the head.
                case "pillar":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = -1.5f; p.Hop = 1.8f; p.Lean = -2; p.Nod = -1; p.Glow = 1; p.Twist = 16;
                        p.HandL = V(-5, 3, 17); p.HandR = V(7.5f, 0, 9); p.Yaw = -80; p.Pitch = 74;
                        p.FootL = V(-3, 4, 0); p.FootR = V(3, -3.5f, 0);
                    });
                // The staff run out at the mark in one hand, a long low lunge, the free arm straight behind.
                case "combustion":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = 46; p.Lean = 5.5f; p.Drop = 4.8f; p.Glow = 1;
                        p.HandR = V(3, 10, 9.5f); p.Yaw = 0; p.Pitch = 4; p.HandL = V(-6, -7.5f, 9);
                        p.FootR = V(3, 8.5f, 0); p.FootL = V(-3, -7, 0);
                    });
                case "combustion_back":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Twist = -24; p.Lean = -1; p.Drop = 2.5f; p.Glow = 0.8f;
                        p.HandR = V(6.5f, -2, 9); p.Yaw = -8; p.Pitch = 14; p.HandL = V(-3, 6.5f, 9);
                        p.FootR = V(3, 1, 0); p.FootL = V(-3, -4, 0);
                    });
                // Off the ground, the staff high in both hands.
                case "inferno_high":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Hop = 5.5f; p.Drop = -1; p.Lean = -1.5f; p.Glow = 1;
                        p.HandR = V(1.5f, 3, 16); p.Yaw = 0; p.Pitch = 86; p.HandL = V(-2, 3, 16); p.Both = 1;
                        p.FootR = V(3.5f, -2, 1); p.FootL = V(-3.5f, 1, 2);
                    });
                // Driven down between the feet with the whole body on it.
                case "inferno":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 6.5f; p.Lean = 3.5f; p.Nod = 1.6f; p.Glow = 1;
                        p.HandR = V(1.5f, 6, 6); p.Yaw = 0; p.Pitch = 86; p.HandL = V(-2, 6, 7); p.Both = 1;
                        p.FootR = V(5.5f, -1.5f, 0); p.FootL = V(-5.5f, 1, 0);
                    });
                // Up with the blaze, the arms opened to it.
                case "inferno_up":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = -0.5f; p.Lean = -3; p.Nod = -1.2f; p.Glow = 1;
                        p.HandR = V(8.5f, 1, 14); p.Yaw = -80; p.Pitch = 74; p.HandL = V(-8.5f, 1, 14);
                        p.FootR = V(5, -1, 0); p.FootL = V(-5, 1, 0);
                    });
                // Coiled over the fire in the belly.
                case "shower_low":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 6; p.Lean = 3.5f; p.Nod = 2; p.Shut = 1; p.Glow = 0.6f;
                        p.HandR = V(5, 3.5f, 4); p.Yaw = -40; p.Pitch = 62; p.HandL = V(-3.5f, 5, 3.5f);
                        p.FootR = V(4, 1, 0); p.FootL = V(-4, -1, 0);
                    });
                // The sky called on: on the toes, arms flung up and apart, the face up.
                case "shower":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = -1.8f; p.Hop = 2.6f; p.Lean = -3.5f; p.Nod = -1.5f; p.Glow = 1;
                        p.HandR = V(6.5f, 0.5f, 17); p.Yaw = -80; p.Pitch = 82; p.HandL = V(-7.5f, 0.5f, 17);
                        p.FootR = V(4, 1.5f, 0); p.FootL = V(-4, -1.5f, 0);
                    });
                // And told where: the staff brought down at the place, the other hand still up.
                case "shower_point":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 3.5f; p.Lean = 4; p.Glow = 1; p.Twist = 30;
                        p.HandR = V(4, 9.5f, 9); p.Yaw = -4; p.Pitch = 8; p.HandL = V(-7, -4, 14.5f);
                        p.FootR = V(3.5f, 6, 0); p.FootL = V(-3.5f, -5.5f, 0);
                    });
                // Wings folded: crouched, the forearms crossed low, the bird held in.
                case "phoenix_low":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 6; p.Lean = 4; p.Nod = 2; p.Shut = 1; p.Glow = 0.8f;
                        p.HandR = V(4, -4, 6); p.Yaw = -165; p.Pitch = 10; p.HandL = V(-4, -4, 6);
                        p.FootR = V(3, -3.5f, 0); p.FootL = V(-3, 3.5f, 0);
                    });
                // Wings open: the arms thrown up and out as it bursts from the breast.
                case "phoenix":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = -1; p.Hop = 3; p.Lean = 2; p.Glow = 1;
                        p.HandR = V(9.5f, -0.5f, 14); p.Yaw = -88; p.Pitch = 34; p.HandL = V(-9.5f, -0.5f, 14);
                        p.FootR = V(3, -5, 1.5f); p.FootL = V(-3, 4, 0);
                    });
                // Beaten down once.
                case "phoenix_beat":
                    return With(rest, (ref Pose p) =>
                    {
                        p.Drop = 3; p.Lean = 4.5f; p.Glow = 1;
                        p.HandR = V(9, 0.5f, 5.5f); p.Yaw = -88; p.Pitch = -14; p.HandL = V(-9, 0.5f, 5.5f);
                        p.FootR = V(3, -5, 0); p.FootL = V(-3, 5.5f, 0);
                    });
                default:
                    return rest;
            }
        }

        // Thrown back on the staff, the free hand over the face.
        static Clip FireMageHurt(Pose rest)
        {
            var hit = With(rest, (ref Pose p) =>
            {
                p.Lean = -3.5f; p.Drop = 1.8f; p.Nod = 1; p.Shut = 1; p.Twist = -16;
                p.HandL = V(-3, 5, 11); p.HandR = V(7, -1, 7); p.Pitch = 70;
                p.FootR = V(3, -3, 0); p.FootL = V(-3, 1, 0);
            });
            return FireMageBuild(rest,
                St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                St(0.09f, With(hit, (ref Pose p) => { p.Lean = -2.8f; p.Drop = 1.2f; }), least: 2),
                St(0.12f, rest, Ease.Both, least: 5));
        }

        static Clip FireMageFireball(Pose rest)
        {
            var thrown = FireMagePose("fireball", rest);
            return FireMageBuild(FireMagePose("fireball_back", rest),
                St(0.06f, thrown, Ease.In, Beat.Strike, least: 3),
                St(0.13f, With(thrown, (ref Pose p) => { p.HandL = V(1.5f, 8.5f, 6.5f); p.Twist = -39; p.Drop = 3.9f; p.Lean = 4.8f; }), Ease.Out, least: 4),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip FireMageBrand(Pose rest)
        {
            var up = FireMagePose("brand", rest);
            return FireMageBuild(FireMagePose("brand_low", rest),
                St(0.1f, FireMagePose("brand_wiped", rest), Ease.Both, Beat.Strike, least: 4),
                St(0.09f, up, Ease.Out, Beat.Swing, least: 4),
                St(0.2f, With(up, (ref Pose p) => { p.HandR.U = 14.4f; p.Hop = 0; p.HandL.U = 6; }), Ease.Out, least: 4),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        // Once round on the spot, opening as it goes: the turn is the ring's.
        static Clip FireMageRing(Pose rest)
        {
            var open = FireMagePose("ring", rest);
            return FireMageBuild(With(FireMagePose("ring_low", rest), (ref Pose p) => p.Pivot = -300),
                St(0.1f, With(open, (ref Pose p) => { p.Pivot = -150; p.Drop = 3.6f; }), Ease.In, Beat.Strike, least: 4),
                St(0.13f, open, Ease.Out, Beat.Swing, least: 5),
                St(0.14f, With(open, (ref Pose p) => { p.Pivot = 10; p.Drop = 3.4f; p.HandL.U = 7; p.HandR.U = 7; }), Ease.Out, least: 4),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip FireMageGround(Pose rest)
        {
            var pressed = FireMagePose("ground", rest);
            return FireMageBuild(FireMagePose("ground_high", rest),
                St(0.03f, With(FireMagePose("ground_high", rest), (ref Pose p) => { p.HandL = V(-6.5f, 4, 13.5f); p.Lean = 1; }), Ease.In, Beat.Swing, least: 1),
                St(0.06f, pressed, Ease.In, Beat.Strike, least: 3),
                // The palm drawn over the floor, spreading it.
                St(0.2f, With(pressed, (ref Pose p) => { p.HandL = V(-7.5f, 7, 2.5f); p.Twist = 2; p.Drop = 5.9f; }), Ease.Out, least: 6),
                St(0.22f, rest, Ease.Both, Beat.Swing, least: 8));
        }

        static Clip FireMageIgnite(Pose rest)
        {
            var open = FireMagePose("ignite", rest);
            return FireMageBuild(FireMagePose("ignite_shut", rest),
                St(0.04f, With(FireMagePose("ignite_shut", rest), (ref Pose p) => { p.Drop = 4.2f; p.Nod = 2; }), least: 2),
                St(0.06f, open, Ease.Out, Beat.Strike, least: 3),
                St(0.2f, With(open, (ref Pose p) => { p.Hop = 0; p.Drop = 0.4f; p.Lean = -2.2f; p.HandR.U = 11.5f; p.HandL.U = 11.5f; }), Ease.Out, least: 5),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip FireMageMeteor(Pose rest)
        {
            var hauled = FireMagePose("meteor", rest);
            return FireMageBuild(FireMagePose("meteor_high", rest),
                St(0.04f, With(FireMagePose("meteor_high", rest), (ref Pose p) => { p.Hop = 3; p.Lean = -3; }), Ease.Out, least: 2),
                St(0.07f, hauled, Ease.In, Beat.Strike, least: 4),
                St(0.2f, With(hauled, (ref Pose p) => { p.Drop = 6.1f; p.HandR.U = 5.4f; p.Pitch = 0; }), Ease.Out, least: 4),
                St(0.09f, With(Upright(rest, hauled), (ref Pose p) => { p.Drop = 2.5f; p.Lean = 2; p.HandL = V(-5.5f, 3, 5); p.FootL = V(-3, 3, 0); p.FootR = V(3, -3, 0); }), Ease.Both, Beat.Swing, least: 4),
                St(0.16f, rest, Ease.Out, Beat.Swing, least: 5));
        }

        static Clip FireMageBurst(Pose rest)
        {
            var dealt = FireMagePose("burst", rest);
            return FireMageBuild(FireMagePose("burst_wound", rest),
                St(0.07f, dealt, Ease.In, Beat.Strike, least: 4),
                St(0.15f, With(dealt, (ref Pose p) => { p.HandL = V(-9.5f, 1.5f, 10.5f); p.Twist = 42; p.Drop = 3.4f; }), Ease.Out, least: 4),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        // Half round with the arms sweeping up from the floor: the coat is wound on.
        static Clip FireMageShield(Pose rest)
        {
            var closed = FireMagePose("shield", rest);
            var wide = With(FireMagePose("shield_low", rest), (ref Pose p) => { p.HandR = V(9, 1, 10); p.HandL = V(-9, 1, 10); p.Drop = 3; p.Pitch = 50; p.Lean = 0; p.Nod = 0; });
            return FireMageBuild(With(FireMagePose("shield_low", rest), (ref Pose p) => p.Pivot = -180),
                St(0.1f, With(wide, (ref Pose p) => p.Pivot = -60), Ease.In, Beat.Strike, least: 4),
                St(0.12f, closed, Ease.Out, Beat.Swing, least: 5),
                St(0.24f, With(closed, (ref Pose p) => { p.Drop = 2.2f; p.HandR.U = 8.4f; p.HandL.U = 10.4f; }), Ease.Both, least: 5),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        // The palm down until the ground answers (the host's 0.6 s), then up with the pillar.
        static Clip FireMagePillar(Pose rest)
        {
            var down = FireMagePose("pillar_down", rest);
            var up = FireMagePose("pillar", rest);
            return FireMageBuild(With(rest, (ref Pose p) => { p.HandL = V(-5.5f, 4, 11); p.Drop = 2; p.Lean = 2; p.FootL = V(-3, 3, 0); p.FootR = V(3, -3, 0); }),
                St(0.07f, down, Ease.In, Beat.Strike, least: 4),
                St(0.4f, With(down, (ref Pose p) => { p.Drop = 7.7f; p.Nod = 2; p.Lean = 6.4f; }), Ease.Both, least: 8),
                St(0.03f, With(down, (ref Pose p) => { p.Drop = 5.5f; p.HandL = V(-4, 7, 4); }), Ease.In, Beat.Swing, least: 1),
                St(0.09f, up, Ease.Out, Beat.Swing, least: 4),
                St(0.2f, With(up, (ref Pose p) => { p.Hop = 0; p.Drop = 0; p.HandL.U = 15.5f; p.Lean = -1.4f; }), Ease.Out, least: 5),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 7));
        }

        static Clip FireMageCombustion(Pose rest)
        {
            var out_ = FireMagePose("combustion", rest);
            return FireMageBuild(FireMagePose("combustion_back", rest),
                St(0.05f, out_, Ease.In, Beat.Strike, least: 3),
                St(0.1f, With(out_, (ref Pose p) => { p.HandR.F = 10.5f; p.Drop = 5.3f; }), Ease.Out, least: 3),
                // The wrist turned, and it spreads.
                St(0.08f, With(out_, (ref Pose p) => { p.Yaw = -24; p.Pitch = 22; p.HandR = V(5, 9, 10.5f); p.Lean = 4; p.Drop = 4.4f; }), Ease.Both, Beat.Swing, least: 3),
                St(0.12f, With(out_, (ref Pose p) => { p.Yaw = -26; p.Pitch = 25; p.HandR = V(5.2f, 8.6f, 10.6f); p.Lean = 3.6f; p.Drop = 4.2f; }), least: 3),
                St(0.09f, With(Upright(rest, out_), (ref Pose p) => { p.Drop = 2; p.Lean = 1.5f; p.Twist = 16; p.HandL = V(-6, -2, 7); p.FootR = V(3, 4, 0); p.FootL = V(-3, -3, 0); }), Ease.Both, Beat.Swing, least: 4),
                St(0.15f, rest, Ease.Out, Beat.Swing, least: 5));
        }

        static Clip FireMageInferno(Pose rest)
        {
            var drive = FireMagePose("inferno", rest);
            var up = FireMagePose("inferno_up", rest);
            return FireMageBuild(FireMagePose("inferno_high", rest),
                St(0.03f, With(FireMagePose("inferno_high", rest), (ref Pose p) => p.Hop = 6), Ease.Out, least: 1),
                St(0.06f, drive, Ease.In, Beat.Strike, least: 3),
                St(0.16f, With(drive, (ref Pose p) => p.Drop = 7.2f), Ease.Out, least: 4),
                St(0.12f, up, Ease.Out, Beat.Swing, least: 5),
                St(0.3f, With(up, (ref Pose p) => { p.HandR.U = 12.5f; p.HandL.U = 12.5f; p.Lean = -2.2f; p.Drop = 0.4f; }), Ease.Both, least: 7),
                St(0.22f, rest, Ease.Both, Beat.Swing, least: 8));
        }

        static Clip FireMageShower(Pose rest)
        {
            var call = FireMagePose("shower", rest);
            var point = FireMagePose("shower_point", rest);
            return FireMageBuild(FireMagePose("shower_low", rest),
                St(0.1f, call, Ease.In, Beat.Strike, least: 4),
                St(0.24f, With(call, (ref Pose p) => { p.Hop = 1.2f; p.Lean = -4; p.HandR.U = 16.2f; p.HandL.U = 16.2f; }), Ease.Out, least: 6),
                St(0.2f, With(call, (ref Pose p) => { p.Hop = 2.6f; p.HandR.S = 7.5f; p.HandL.S = -8.5f; }), Ease.Both, least: 5),
                St(0.09f, point, Ease.In, Beat.Swing, least: 4),
                St(0.34f, With(point, (ref Pose p) => { p.Drop = 4.1f; p.HandL.U = 13; p.HandR.U = 8.6f; }), Ease.Out, least: 6),
                St(0.1f, With(Upright(rest, point), (ref Pose p) => { p.Drop = 1.5f; p.Lean = 1.5f; p.Twist = 10; p.HandL = V(-6, -1, 8); p.FootR = V(3, 3, 0); p.FootL = V(-3, -2.5f, 0); }), Ease.Both, Beat.Swing, least: 4),
                St(0.18f, rest, Ease.Out, Beat.Swing, least: 6));
        }

        static Clip FireMagePhoenix(Pose rest)
        {
            var open = FireMagePose("phoenix", rest);
            var beat = FireMagePose("phoenix_beat", rest);
            return FireMageBuild(FireMagePose("phoenix_low", rest),
                St(0.09f, open, Ease.In, Beat.Strike, least: 4),
                St(0.16f, With(open, (ref Pose p) => { p.Hop = 3.6f; p.HandR.U = 14.8f; p.HandL.U = 14.8f; p.Lean = 1.4f; }), Ease.Out, least: 5),
                St(0.1f, beat, Ease.In, Beat.Swing, least: 4),
                St(0.3f, With(beat, (ref Pose p) => { p.Drop = 2.4f; p.Lean = 3.4f; p.HandR.U = 7; p.HandL.U = 7; }), Ease.Both, least: 6),
                // The arms open again to take it back in.
                St(0.16f, With(open, (ref Pose p) => { p.Hop = 0; p.Drop = 0.5f; p.Lean = -1.5f; p.HandR = V(8.5f, 3, 11); p.HandL = V(-8.5f, 3, 11); p.FootR = V(3, -3, 0); p.FootL = V(-3, 3, 0); }), Ease.Both, Beat.Swing, least: 5),
                St(0.24f, With(rest, (ref Pose p) => { p.HandL = V(-1.5f, 5, 8.5f); p.Nod = 1; p.Glow = 0.8f; p.Drop = 1; p.Twist = -8; }), Ease.Both, Beat.Swing, least: 6),
                St(0.2f, rest, Ease.Both, Beat.Swing, least: 6));
        }
    }
}
