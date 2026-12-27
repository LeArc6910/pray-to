namespace Game.Client
{
    // The summoner's own motions (Docs/PlayerMotion.md 3): a call and its answer. The first beat goes to the floor or to
    // the lips and is the blow (0.1 s, when the door opens: SkillFx.New.Summoner.cs keeps the same times); the second
    // is what the body does with who came out — beckons, bears up, sends off. The open left hand does the talking and the
    // staff keeps the door. The necromancer's drawn-in, clawing fingers are not used here.
    static partial class HeroArt
    {
        static partial void SummonerClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            if (FamilyOf(style) != HeroWeapon.Staff) return;
            switch (what)
            {
                case OwnHurt: clip = SummonerHurt(rest); break;
                case "spirits": clip = SummonerSpirits(rest); break;
                case "spirit_pact": clip = SummonerPact(rest); break;
                case "life_spring": clip = SummonerSpring(rest); break;
                case "beast_call": clip = SummonerWhistle(rest); break;
                case "spirit_horde": clip = SummonerHorde(rest); break;
                case "spirit_blast": clip = SummonerBlast(rest); break;
                case "phantom_call": clip = SummonerCurtain(rest); break;
                case "swap": clip = SummonerSwap(rest); break;
                case "guardian": clip = SummonerOath(rest); break;
                case "wild": clip = SummonerRoar(rest); break;
                case "command": clip = SummonerCommand(rest); break;
                case "phantom_king": clip = SummonerKing(rest); break;
                case "spirit_legion": clip = SummonerLegion(rest); break;
            }
        }

        // Struck: the staff is hugged and the free hand flies up before the face.
        static Clip SummonerHurt(Pose rest)
        {
            var hit = With(rest, (ref Pose p) =>
            {
                p.HandR = V(4.6f, 2.4f, 7.4f); p.HandL = V(-1.6f, 5, 11); p.Pitch = 74; p.Lean = -3.2f; p.Drop = 2; p.Nod = 1.2f; p.Shut = 1; p.Twist = 14;
                p.FootR = V(3, -3, 0); p.FootL = V(-3.2f, 1, 0);
            });
            return Build(rest,
                St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                St(0.09f, With(hit, (ref Pose p) => { p.Lean = -2.4f; p.Drop = 1.4f; }), least: 2),
                St(0.13f, rest, Ease.Both, least: 5));
        }

        // Crouched, the palm knocks on the floor as on a door; then it turns up and the fingers beckon them out, twice.
        static Clip SummonerSpirits(Pose rest)
        {
            var knock = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.6f, 2.2f, 7.4f); p.HandL = V(-4.4f, 6, 2); p.Pitch = 85; p.Drop = 5; p.Lean = 3.2f; p.Nod = 2; p.Twist = -8; p.Glow = 1;
                p.FootR = V(3.6f, -3, 0); p.FootL = V(-3.8f, 2.4f, 0);
            });
            var raised = With(knock, (ref Pose p) => { p.HandL = V(-5.2f, 5.8f, 7); p.Drop = 3.6f; p.Lean = 2.2f; p.Nod = 0.6f; });
            var beckon = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.6f, 1.6f, 7.6f); p.HandL = V(-8, 1.2f, 13.4f); p.Pitch = 84; p.Drop = 1; p.Lean = -0.6f; p.Nod = -0.8f; p.Twist = 6; p.Glow = 0.8f;
            });
            return Build(rest,
                St(0.05f, raised, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, knock, Ease.In, Beat.Strike, least: 2),
                St(0.1f, With(knock, (ref Pose p) => p.HandL.U = 1.6f), least: 2),
                St(0.14f, beckon, Ease.Out, least: 4),
                St(0.07f, With(beckon, (ref Pose p) => { p.HandL = V(-8.4f, 2.6f, 10.4f); p.Drop = 1.6f; }), Ease.Both, least: 2),
                St(0.08f, beckon, Ease.Both, least: 2),
                St(0.16f, rest, Ease.Both, least: 5));
        }

        // A palm laid on the heart, eyes shut; what is found there is held out to them in both hands, and they are bowed to.
        static Clip SummonerPact(Pose rest)
        {
            var heart = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5.4f, 1.8f, 7.6f); p.HandL = V(0.4f, 3, 8.4f); p.Pitch = 86; p.Drop = 1.2f; p.Lean = -0.8f; p.Nod = 1.6f; p.Shut = 1; p.Glow = 0.5f;
                p.FootR = V(2.4f, 0, 0); p.FootL = V(-2.4f, 0, 0);
            });
            var given = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.6f, 4.4f, 9.4f); p.HandL = V(-8, 5, 11.4f); p.Pitch = 82; p.Drop = 2.4f; p.Lean = 3.4f; p.Nod = 0.4f; p.Glow = 1;
                p.FootR = V(3, -3.4f, 0); p.FootL = V(-3.2f, 3.2f, 0);
            });
            return Build(rest,
                St(0.1f, heart, Ease.Out, Beat.Strike, least: 4),
                St(0.16f, With(heart, (ref Pose p) => { p.Drop = 1.7f; p.Nod = 2.2f; }), least: 3),
                St(0.14f, given, Ease.Both, least: 4),
                St(0.1f, With(given, (ref Pose p) => { p.HandL.U = 12.2f; p.HandR.U = 10; }), least: 2),
                St(0.14f, With(given, (ref Pose p) => { p.Lean = 4.6f; p.Nod = 2.8f; p.Drop = 3; p.HandL = V(-6.2f, 6, 7); }), Ease.Both, least: 3),
                St(0.2f, rest, Ease.Both, least: 6));
        }

        // Dips a hand in the spring, lifts the water high over the head, and lets it run out between the fingers to both sides.
        static Clip SummonerSpring(Pose rest)
        {
            var dip = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.4f, 3, 8.4f); p.HandL = V(-1.6f, 7, 1.8f); p.Pitch = 87; p.Drop = 6; p.Lean = 4; p.Nod = 2.6f; p.Twist = -12; p.Glow = 0.6f;
                p.FootR = V(4, -3.6f, 0); p.FootL = V(-3.6f, 3, 0);
            });
            var high = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.6f, 2, 10.4f); p.HandL = V(-6, 0.6f, 16.4f); p.Pitch = 86; p.Drop = -1; p.Lean = -1.8f; p.Nod = -2.2f; p.Glow = 1;
                p.FootR = V(2.6f, 0, 0); p.FootL = V(-2.6f, 0.6f, 0);
            });
            return Build(rest,
                St(0.1f, dip, Ease.Out, Beat.Strike, least: 4),
                St(0.09f, With(dip, (ref Pose p) => p.HandL = V(-3, 6.4f, 1.6f)), least: 2),
                St(0.2f, high, Ease.Both, least: 6),
                St(0.14f, With(high, (ref Pose p) => { p.HandL.U = 17; p.Drop = -1.3f; }), least: 3),
                St(0.2f, With(rest, (ref Pose p) => { p.HandR = V(8.2f, 1.4f, 8.4f); p.HandL = V(-9.2f, 1.8f, 8); p.Pitch = 82; p.Lean = -0.6f; p.Nod = -0.6f; p.Glow = 0.8f; }), Ease.Both, least: 5),
                St(0.2f, rest, Ease.Both, least: 5));
        }

        // Two fingers to the lips and a whistle that bends the body back; then a stamp and the arm flung wide: here!
        static Clip SummonerWhistle(Pose rest)
        {
            var lips = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.8f, 0.4f, 7); p.HandL = V(-0.6f, 4.6f, 11.4f); p.Pitch = 78; p.Drop = 1; p.Lean = 1.4f; p.Nod = 1;
                p.FootR = V(3.2f, -1.6f, 0); p.FootL = V(-3.2f, 1, 0);
            });
            var blown = With(lips, (ref Pose p) => { p.Lean = -2.4f; p.Nod = -2.4f; p.Drop = 0; p.HandL.U = 13; p.HandR = V(7.6f, -1, 6.6f); });
            var here = With(rest, (ref Pose p) =>
            {
                p.HandR = V(7.4f, 0, 6.4f); p.HandL = V(-10, 2.4f, 10.4f); p.Pitch = 74; p.Drop = 3.2f; p.Lean = 1.6f; p.Shift = -1.6f; p.Twist = 24; p.Head = 26; p.Glow = 0.6f;
                p.FootR = V(4.4f, -2, 0); p.FootL = V(-5.4f, 1.4f, 0);
            });
            return Build(rest,
                St(0.05f, lips, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, blown, Ease.Out, Beat.Strike, least: 2),
                St(0.16f, With(blown, (ref Pose p) => p.Lean = -2.8f), least: 3),
                St(0.05f, With(here, (ref Pose p) => { p.HandL = V(-6, 5, 12); p.FootL = V(-4.6f, 1.6f, 3.4f); p.Drop = 0.4f; p.Twist = 6; }), Ease.In, Beat.Swing, least: 2),
                St(0.06f, here, Ease.Out, Beat.Swing, least: 2),
                St(0.17f, With(here, (ref Pose p) => { p.Drop = 2.8f; p.HandL.U = 10.8f; }), least: 3),
                St(0.2f, rest, Ease.Both, least: 6));
        }

        // The staff swept round flat at the hip, once and a half, stirring them up out of the floor like leaves.
        static Clip SummonerHorde(Pose rest)
        {
            var low = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.4f, 4.6f, 5.4f); p.HandL = V(-6.6f, -1, 7.4f); p.Yaw = -40; p.Pitch = 6; p.Drop = 4.4f; p.Lean = 1.8f; p.Glow = 1;
                p.FootR = V(4.8f, -0.6f, 0); p.FootL = V(-4.8f, 0.6f, 0);
            });
            Pose Turned(float pivot, float yaw, float pitch, float drop, float height) => With(low, (ref Pose p) =>
            {
                p.Pivot = pivot; p.Yaw = yaw; p.Pitch = pitch; p.Drop = drop; p.HandR.U = height; p.HandL.U = height + 2;
            });
            return Build(rest,
                St(0.03f, low, Ease.In, Beat.Swing, least: 2),
                St(0.07f, Turned(120, 10, 4, 4, 5.4f), Ease.In, Beat.Strike, least: 3),
                St(0.09f, Turned(250, 14, 8, 3.2f, 6.4f), Ease.Even, Beat.Swing, least: 4),
                St(0.09f, Turned(360, 16, 26, 1.6f, 9), Ease.Even, Beat.Swing, least: 4),
                St(0.09f, With(rest, (ref Pose p) => { p.Pivot = 360; p.HandR = V(6.4f, 3, 14); p.HandL = V(-7, 2.4f, 13.4f); p.Yaw = -10; p.Pitch = 66; p.Drop = -1; p.Lean = -1.6f; p.Nod = -1.6f; p.Glow = 1; }), Ease.Out, Beat.Swing, least: 3),
                St(0.16f, With(rest, (ref Pose p) => { p.Pivot = 360; p.HandR = V(6.6f, 2.6f, 14.4f); p.HandL = V(-7.4f, 2.4f, 14); p.Yaw = -14; p.Pitch = 70; p.Drop = -1; p.Lean = -1.9f; p.Nod = -1.8f; p.Glow = 1; }), least: 3),
                St(0.22f, With(rest, (ref Pose p) => p.Pivot = 360), Ease.Both, least: 6));
        }

        // Hugs himself small, holding them in; and lets go with arms, legs and head all at once.
        static Clip SummonerBlast(Pose rest)
        {
            var hug = With(rest, (ref Pose p) =>
            {
                p.HandR = V(1.6f, 4, 8.6f); p.HandL = V(-1.4f, 4.4f, 7.4f); p.Yaw = -60; p.Pitch = 80; p.Drop = 5; p.Lean = 3; p.Nod = 3; p.Shut = 1; p.Glow = 1;
                p.FootR = V(2, 0, 0); p.FootL = V(-2, 0, 0);
            });
            var burst = With(rest, (ref Pose p) =>
            {
                p.HandR = V(9, 0.6f, 12.4f); p.HandL = V(-9.4f, 0.6f, 12.8f); p.Yaw = -86; p.Pitch = 52; p.Drop = 1.4f; p.Lean = -2.6f; p.Nod = -2.6f; p.Glow = 1;
                p.FootR = V(5.6f, 0, 0); p.FootL = V(-5.6f, 0, 0);
            });
            return Build(rest,
                St(0.06f, hug, Ease.Out, Beat.Swing, least: 2),
                St(0.05f, burst, Ease.Out, Beat.Strike, least: 3),
                St(0.2f, With(burst, (ref Pose p) => { p.HandR.U = 13; p.HandL.U = 13.4f; p.Lean = -3; }), least: 4),
                St(0.14f, With(rest, (ref Pose p) =>
                {
                    p.HandR = V(6.6f, 3, 6.6f); p.HandL = V(-4.4f, 4, 4); p.Pitch = 82; p.Drop = 3.6f; p.Lean = 3; p.Nod = 2; p.FootR = V(4.2f, -0.6f, 0); p.FootL = V(-4.2f, 0.6f, 0);
                }), Ease.Both, least: 4),
                St(0.08f, With(rest, (ref Pose p) => { p.HandR = V(6.6f, 3, 6.8f); p.HandL = V(-4.6f, 3.8f, 4.2f); p.Pitch = 82; p.Drop = 3.2f; p.Lean = 2.6f; p.Nod = 1.6f; p.FootR = V(3.8f, -0.4f, 0); p.FootL = V(-3.8f, 0.4f, 0); }), least: 2),
                St(0.2f, rest, Ease.Both, least: 5));
        }

        // The staff cuts the air from over the head to the floor; the left hand takes the cut's edge and draws it aside like
        // a curtain, stepping back out of the way with a bow for the one coming through.
        static Clip SummonerCurtain(Pose rest)
        {
            var over = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.4f, 3, 15); p.HandL = V(-3.6f, 4, 9); p.Yaw = 10; p.Pitch = 84; p.Drop = -1; p.Lean = -1.6f; p.Nod = -1.2f; p.Glow = 1;
            });
            var cut = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.6f, 7, 4.6f); p.HandL = V(-2.4f, 6.6f, 8.6f); p.Yaw = 4; p.Pitch = -14; p.Drop = 4.4f; p.Lean = 4; p.Nod = 1.8f; p.Glow = 1;
                p.FootR = V(3.6f, 3.4f, 0); p.FootL = V(-3.4f, -3.4f, 0);
            });
            var drawn = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.8f, 2, 7); p.HandL = V(-10, 1.4f, 11); p.Yaw = -50; p.Pitch = 70; p.Drop = 1.8f; p.Lean = -1.6f; p.Shift = -1.4f; p.Twist = 34; p.Nod = -0.6f; p.Glow = 0.8f;
                p.FootR = V(3.4f, 1, 0); p.FootL = V(-4.6f, -2.6f, 0);
            });
            return Build(rest,
                St(0.05f, over, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, cut, Ease.In, Beat.Strike, least: 3),
                St(0.1f, With(cut, (ref Pose p) => p.HandL = V(-1.6f, 7, 9.4f)), least: 2),
                St(0.16f, drawn, Ease.Both, Beat.Swing, least: 5),
                St(0.12f, With(drawn, (ref Pose p) => { p.HandL.S = -10.6f; p.Shift = -1.8f; }), least: 3),
                St(0.16f, With(drawn, (ref Pose p) => { p.HandL = V(-7, 5, 6); p.Twist = 12; p.Lean = 3.8f; p.Nod = 2.6f; p.Drop = 2.8f; p.Shift = 0; }), Ease.Both, least: 5),
                St(0.12f, With(drawn, (ref Pose p) => { p.HandL = V(-6.8f, 5, 5.6f); p.Twist = 10; p.Lean = 4; p.Nod = 2.8f; p.Drop = 3; p.Shift = 0; }), least: 2),
                St(0.22f, rest, Ease.Both, least: 6));
        }

        // Arms folded in and gone round on one heel; comes to rest low with the back foot dragging, one arm still out behind.
        static Clip SummonerSwap(Pose rest)
        {
            var folded = With(rest, (ref Pose p) =>
            {
                p.HandR = V(2, 3.2f, 9.6f); p.HandL = V(-2, 3.2f, 8.4f); p.Yaw = -80; p.Pitch = 88; p.Drop = 1; p.Shut = 1; p.Glow = 1;
                p.FootR = V(1.2f, 0, 0); p.FootL = V(-1.2f, 0, 0);
            });
            var landed = With(rest, (ref Pose p) =>
            {
                p.Pivot = 720; p.HandR = V(9, -1.6f, 7); p.HandL = V(-4, 6, 3); p.Yaw = -110; p.Pitch = 40; p.Drop = 5.6f; p.Lean = 2.6f; p.Nod = 0.6f; p.Glow = 0.7f;
                p.FootR = V(5.6f, -4, 0); p.FootL = V(-3.4f, 3, 0);
            });
            return Build(With(rest, (ref Pose p) => p.Pivot = 0),
                St(0.04f, With(folded, (ref Pose p) => p.Pivot = 60), Ease.In, Beat.Swing, least: 2),
                St(0.08f, With(folded, (ref Pose p) => { p.Pivot = 340; p.Hop = 2.4f; p.Drop = 0; }), Ease.Even, Beat.Strike, least: 4),
                St(0.12f, With(folded, (ref Pose p) => { p.Pivot = 640; p.Hop = 1; p.Drop = 2; }), Ease.Even, Beat.Swing, least: 5),
                St(0.06f, landed, Ease.Out, Beat.Swing, least: 3),
                St(0.18f, With(landed, (ref Pose p) => { p.Drop = 5; p.HandR.S = 9.4f; }), least: 4),
                St(0.22f, With(rest, (ref Pose p) => p.Pivot = 720), Ease.Both, least: 6));
        }

        // Down on one knee with the brow to the staff, swearing; then the staff is handed up in both hands, for the guardian
        // to take the watch.
        static Clip SummonerOath(Pose rest)
        {
            var sworn = With(rest, (ref Pose p) =>
            {
                p.HandR = V(1.8f, 5.6f, 7.6f); p.HandL = V(-0.6f, 5.8f, 5.4f); p.Yaw = 0; p.Pitch = 88; p.Drop = 6.6f; p.Lean = 2.2f; p.Nod = 2.8f; p.Shut = 1; p.Glow = 0.7f;
                p.FootR = V(3.2f, -4.4f, 0); p.FootL = V(-3.4f, 3, 0);
            });
            var offered = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5, 4.6f, 14.4f); p.HandL = V(-5, 4.6f, 14.4f); p.Yaw = 90; p.Pitch = 2; p.Drop = -0.6f; p.Lean = -1; p.Nod = -2; p.Glow = 1;
                p.FootR = V(3.2f, -2, 0); p.FootL = V(-3.2f, 1.8f, 0);
            });
            return Build(rest,
                St(0.1f, sworn, Ease.In, Beat.Strike, least: 4),
                St(0.22f, With(sworn, (ref Pose p) => { p.Nod = 3.2f; p.Glow = 1; }), least: 4),
                St(0.22f, offered, Ease.Both, least: 7),
                St(0.2f, With(offered, (ref Pose p) => { p.HandR.U = 15; p.HandL.U = 15; }), least: 4),
                St(0.24f, rest, Ease.Both, least: 7));
        }

        // Down on all fours like one of them, the staff flat along the ground; then up from it with claws out, roaring at the sky.
        static Clip SummonerRoar(Pose rest)
        {
            var fours = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5, 6.4f, 2.2f); p.HandL = V(-5, 6.6f, 1.6f); p.Yaw = 20; p.Pitch = 6; p.Drop = 6.6f; p.Lean = 5; p.Nod = -0.4f; p.Glow = 0.6f;
                p.FootR = V(4.6f, -4, 0); p.FootL = V(-4.6f, -3.4f, 0);
            });
            var roar = With(rest, (ref Pose p) =>
            {
                p.HandR = V(9, 1.6f, 9.4f); p.HandL = V(-9, 2.2f, 9); p.Yaw = -60; p.Pitch = 38; p.Drop = 2.4f; p.Lean = -3.4f; p.Nod = -3.2f; p.Glow = 1;
                p.FootR = V(5, -1, 0); p.FootL = V(-5, 0.6f, 0);
            });
            return Build(rest,
                St(0.1f, fours, Ease.In, Beat.Strike, least: 4),
                St(0.14f, With(fours, (ref Pose p) => { p.Drop = 7; p.Lean = 4; p.HandL = V(-5.6f, 5.4f, 1.6f); }), Ease.Both, least: 3),
                St(0.08f, roar, Ease.Out, Beat.Swing, least: 3),
                St(0.09f, With(roar, (ref Pose p) => { p.Shift = 0.7f; p.Lean = -3.9f; }), least: 2),
                St(0.09f, With(roar, (ref Pose p) => { p.Shift = -0.7f; p.Lean = -3.5f; }), least: 2),
                St(0.09f, With(roar, (ref Pose p) => { p.Shift = 0.5f; p.Lean = -3.9f; }), least: 2),
                St(0.12f, With(roar, (ref Pose p) => { p.Drop = 3.4f; p.Lean = 1.6f; p.Nod = 0.8f; p.HandR = V(8, 3, 6); p.HandL = V(-8, 3.6f, 5.4f); }), Ease.Both, least: 3),
                St(0.22f, rest, Ease.Both, least: 6));
        }

        // A captain's order: the staff comes down off the shoulder and stands level along the way to go, and all the weight
        // with it. Held there until they have gone by, then the free hand waves the last of them on.
        static Clip SummonerCommand(Pose rest)
        {
            var shoulder = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.6f, -2, 13); p.HandL = V(-5, 5.6f, 9); p.Yaw = 170; p.Pitch = 40; p.Lean = -2; p.Twist = -26; p.Nod = -0.6f; p.Glow = 1;
                p.FootR = V(3.4f, -3, 0); p.FootL = V(-3.2f, 1.6f, 0);
            });
            var forth = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.4f, 9, 10); p.HandL = V(-7.2f, -4, 6.4f); p.Yaw = 0; p.Pitch = 4; p.Drop = 3.6f; p.Lean = 4.4f; p.Twist = 28; p.Head = -4; p.Nod = -0.4f; p.Glow = 1;
                p.FootR = V(3.4f, 6, 0); p.FootL = V(-4, -5, 0);
            });
            return Build(With(rest, (ref Pose p) => { p.Yaw = 100; p.Pitch = 80; }),
                St(0.05f, shoulder, Ease.Out, Beat.Swing, least: 2),
                St(0.06f, With(forth, (ref Pose p) => { p.HandR.F = 9.6f; p.Lean = 5; }), Ease.In, Beat.Strike, least: 3),
                St(0.32f, forth, Ease.Out, least: 6),
                St(0.12f, With(forth, (ref Pose p) => { p.HandR = V(6.4f, 3, 7.6f); p.HandL = V(-6.4f, -2, 11); p.Yaw = -30; p.Pitch = 50; p.Lean = 0.6f; p.Twist = -8; p.Drop = 2; }), Ease.Both, least: 4),
                St(0.1f, With(forth, (ref Pose p) => { p.HandR = V(6.6f, 2, 7.2f); p.HandL = V(-4.6f, 7.4f, 9.6f); p.Yaw = -60; p.Pitch = 68; p.Lean = 2.4f; p.Twist = -14; p.Drop = 2; }), Ease.Out, Beat.Swing, least: 3),
                St(0.1f, With(forth, (ref Pose p) => { p.HandR = V(6.6f, 2, 7.2f); p.HandL = V(-4.8f, 7.6f, 9.8f); p.Yaw = -62; p.Pitch = 70; p.Lean = 2.4f; p.Twist = -14; p.Drop = 1.8f; }), least: 2),
                St(0.22f, rest, Ease.Both, least: 6));
        }

        // The king. Both palms to the floor and the great door's leaves are heaved apart by main strength; the arms are
        // carried up with him as he rises and held wide under him; one sweep sends his weight out over the floor; then the
        // arms close, the staff comes down and the door is slammed. (SkillFx.New.Summoner.cs: 0.1, 1.05, 1.9, 3.05.)
        static Clip SummonerKing(Pose rest)
        {
            var floor = With(rest, (ref Pose p) =>
            {
                p.HandR = V(3.2f, 6.4f, 2.6f); p.HandL = V(-3, 6.6f, 1.6f); p.Yaw = -20; p.Pitch = 10; p.Drop = 6.8f; p.Lean = 4.4f; p.Nod = 2.8f; p.Shut = 1; p.Glow = 0.6f;
                p.FootR = V(4.4f, -3.4f, 0); p.FootL = V(-4.4f, -1.4f, 0);
            });
            var heave = With(floor, (ref Pose p) =>
            {
                p.HandR = V(8.6f, 4.4f, 3.6f); p.HandL = V(-8.6f, 4.6f, 3); p.Yaw = -40; p.Pitch = 16; p.Drop = 6.2f; p.Lean = 3.2f; p.Nod = 1; p.Shut = 0; p.Glow = 1;
                p.FootR = V(5.4f, -2, 0); p.FootL = V(-5.4f, -0.6f, 0);
            });
            var borne = With(rest, (ref Pose p) =>
            {
                p.HandR = V(8.4f, 2.2f, 15); p.HandL = V(-8.6f, 2.4f, 15.6f); p.Yaw = -80; p.Pitch = 66; p.Drop = 0.4f; p.Lean = -3; p.Nod = -3; p.Glow = 1;
                p.FootR = V(4.4f, -1, 0); p.FootL = V(-4.4f, 0.4f, 0);
            });
            var swept = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.4f, 7, 8.6f); p.HandL = V(-9.4f, -0.6f, 9.6f); p.Yaw = 6; p.Pitch = 12; p.Drop = 3.4f; p.Lean = 3; p.Twist = 26; p.Nod = -0.4f; p.Glow = 1;
                p.FootR = V(4.2f, 4.4f, 0); p.FootL = V(-4.6f, -3.6f, 0);
            });
            var lifted = With(rest, (ref Pose p) =>
            {
                p.HandR = V(2.4f, 4, 15); p.HandL = V(-1.8f, 4, 12.6f); p.Yaw = 0; p.Pitch = 88; p.Drop = -1; p.Lean = -1.6f; p.Nod = -1.4f; p.Glow = 1;
                p.FootR = V(3, 0, 0); p.FootL = V(-3, 0, 0);
            });
            var slammed = With(rest, (ref Pose p) =>
            {
                p.HandR = V(2.4f, 5.6f, 6.6f); p.HandL = V(-1.8f, 5.6f, 4.6f); p.Yaw = 0; p.Pitch = 88; p.Drop = 6; p.Lean = 2.6f; p.Nod = 2.4f; p.Glow = 1;
                p.FootR = V(4.8f, -1, 0); p.FootL = V(-4.8f, 0.4f, 0);
            });
            return Build(rest,
                St(0.1f, floor, Ease.In, Beat.Strike, least: 4),
                St(0.2f, With(floor, (ref Pose p) => { p.Drop = 7.2f; p.Nod = 3.2f; }), least: 4),
                St(0.3f, heave, Ease.Both, least: 7),
                St(0.12f, With(heave, (ref Pose p) => { p.HandR.S = 9.2f; p.HandL.S = -9.2f; p.Drop = 6.6f; }), least: 3),
                St(0.36f, borne, Ease.Both, least: 10),
                St(0.68f, With(borne, (ref Pose p) => { p.HandR.U = 15.8f; p.HandL.U = 16.4f; p.Lean = -3.5f; }), Ease.Both, least: 8),
                St(0.08f, With(borne, (ref Pose p) => { p.HandR = V(8.6f, -1.6f, 14); p.HandL = V(-6, 5, 11); p.Yaw = -120; p.Pitch = 50; p.Twist = -28; p.Lean = -2.4f; }), Ease.In, Beat.Swing, least: 3),
                St(0.08f, swept, Ease.Out, Beat.Swing, least: 4),
                St(0.6f, With(swept, (ref Pose p) => { p.HandR.F = 6.4f; p.Drop = 3; p.HandL.U = 10; }), Ease.Out, least: 8),
                St(0.34f, lifted, Ease.Both, least: 8),
                St(0.12f, With(lifted, (ref Pose p) => p.HandR.U = 15.6f), least: 2),
                St(0.07f, slammed, Ease.In, Beat.Swing, least: 3),
                St(0.46f, With(slammed, (ref Pose p) => { p.Drop = 5.2f; p.Nod = 2.8f; p.Glow = 0.5f; }), Ease.Out, least: 6),
                St(0.36f, rest, Ease.Both, least: 9));
        }

        // The legion. The staff's foot knocks and the lantern at its head is held up for them; then it is carried across
        // the whole front, slowly, right to left and back, the body leaning in with the river that follows it; raised a
        // last time it is lowered, and they are gone. (0.1, 0.55 to 2.4, 2.75.)
        static Clip SummonerLegion(Pose rest)
        {
            var knock = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.4f, 3, 5.4f); p.HandL = V(-5.4f, 3, 9.6f); p.Pitch = 88; p.Drop = 3.8f; p.Lean = 1.6f; p.Nod = 2; p.Shut = 1; p.Glow = 1;
                p.FootR = V(4, 0, 0); p.FootL = V(-4, 0, 0);
            });
            var lantern = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5.4f, 4, 15.4f); p.HandL = V(-5.8f, 3, 8); p.Yaw = -40; p.Pitch = 78; p.Drop = -1; p.Lean = -1.2f; p.Nod = -2.4f; p.Glow = 1;
                p.FootR = V(3, 0, 0); p.FootL = V(-3, 0.6f, 0);
            });
            var right = With(rest, (ref Pose p) =>
            {
                p.HandR = V(10, 3.4f, 9); p.HandL = V(-3.4f, 4.4f, 8.4f); p.Yaw = -70; p.Pitch = 16; p.Drop = 3; p.Lean = 1; p.Shift = 2; p.Twist = -34; p.Head = -30; p.Glow = 1;
                p.FootR = V(5.6f, -0.6f, 0); p.FootL = V(-4, 0.6f, 0);
            });
            var left = With(rest, (ref Pose p) =>
            {
                p.HandR = V(-0.6f, 8, 9.4f); p.HandL = V(-9.4f, -0.6f, 9.4f); p.Yaw = 50; p.Pitch = 14; p.Drop = 3; p.Lean = 2; p.Shift = -2; p.Twist = 40; p.Head = 26; p.Glow = 1;
                p.FootR = V(4, 1.6f, 0); p.FootL = V(-5.6f, -1.6f, 0);
            });
            var ahead = With(rest, (ref Pose p) =>
            {
                p.HandR = V(5, 8, 11); p.HandL = V(-6.6f, 5.4f, 11); p.Yaw = -6; p.Pitch = 18; p.Drop = 2.4f; p.Lean = 3.6f; p.Nod = -0.8f; p.Glow = 1;
                p.FootR = V(3.8f, 3.6f, 0); p.FootL = V(-3.8f, -3.4f, 0);
            });
            var final = With(rest, (ref Pose p) =>
            {
                p.HandR = V(6.4f, 3, 16); p.HandL = V(-7.4f, 2.6f, 15); p.Yaw = -70; p.Pitch = 84; p.Drop = -1.2f; p.Lean = -2.4f; p.Nod = -3; p.Glow = 1;
                p.FootR = V(2.8f, 0, 0); p.FootL = V(-2.8f, 0, 0);
            });
            return Build(rest,
                St(0.1f, knock, Ease.In, Beat.Strike, least: 4),
                St(0.12f, With(knock, (ref Pose p) => p.Drop = 4.2f), least: 2),
                St(0.2f, lantern, Ease.Both, least: 6),
                St(0.13f, right, Ease.Both, Beat.Swing, least: 5),
                St(0.6f, left, Ease.Both, least: 14),
                St(0.1f, With(left, (ref Pose p) => { p.Shift = -2.6f; p.Drop = 3.4f; }), least: 2),
                St(0.6f, With(right, (ref Pose p) => { p.HandR.U = 11; p.HandL.U = 10; p.Drop = 2.4f; }), Ease.Both, least: 14),
                St(0.3f, ahead, Ease.Both, least: 8),
                St(0.24f, With(ahead, (ref Pose p) => { p.Lean = 4.2f; p.HandR.F = 8.6f; }), least: 4),
                St(0.24f, final, Ease.Both, least: 7),
                St(0.4f, With(final, (ref Pose p) => { p.HandR.U = 16.6f; p.HandL.U = 15.6f; }), least: 5),
                St(0.34f, With(rest, (ref Pose p) => { p.HandR = V(6.4f, 2.4f, 6.6f); p.HandL = V(-1, 3.4f, 7.6f); p.Pitch = 86; p.Drop = 1.4f; p.Lean = 1.6f; p.Nod = 2.6f; p.Shut = 1; p.Glow = 0.4f; }), Ease.Both, least: 8),
                St(0.2f, With(rest, (ref Pose p) => { p.HandR = V(6.4f, 2.4f, 6.6f); p.HandL = V(-1, 3.4f, 7.6f); p.Pitch = 86; p.Drop = 1.6f; p.Lean = 1.8f; p.Nod = 2.8f; p.Shut = 1; p.Glow = 0.2f; }), least: 2),
                St(0.24f, rest, Ease.Both, least: 6));
        }
    }
}
