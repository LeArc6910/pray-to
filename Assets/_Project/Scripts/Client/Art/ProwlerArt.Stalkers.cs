namespace Game.Client
{
    // The two stalkers of the void. The abyss stalker is long and low like a cat, its mane smoke that streams back off the
    // shoulder and its forefeet hooks of cold light. The shadow stalker is the greater, high in the shoulder under a crest
    // of black thorns, two pale horns laid back from its brow, two burning eyes and burning claws.
    static partial class ProwlerArt
    {
        static PixelImage DrawAbyssStalker(Rgba color, int frame, bool back, MonsterPose pose)
        {
            var s = Sheet(18, 12, color, Rgba.Hex("#D8C8FF"), pose);
            // The hide stays dark so that the smoke stands out from it.
            s.Tone[4] = color.Mix(Rgba.Hex("#D8C8FF"), 0.14f);
            s['h'] = Rgba.Hex("#C8B4FF");
            s['m'] = Rgba.Hex("#9478D0");
            s['r'] = Rgba.Hex("#BFF4FF");
            s['b'] = Rgba.Hex("#6FA8D0");
            s['e'] = pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s['1'] : s['r'];
            int f = frame;
            if (back)
                switch (pose)
                {
                    case MonsterPose.Windup:
                        s.Bend("1r", 14, 6, 16, 9, 17, 9).Bend("1", 11, 6, 12, 9).Lay();
                        s.Stamp(7, 4, "...3333.", ".3333333", "3333332.", ".2222...").Lay();
                        s.Stamp(12, 2, "4..3", "4433", "4333", "3333", ".33.").Lay('1');
                        Mane(s, 7, 1, f, "h..h..", "mh.mh.", ".mmmmm", "..mmmm", "...44.");
                        s.Bend("33", 3, 6, 1, 8, 2, 9).Bend("22", 7, 6, 8, 8, 7, 9).Lay();
                        s.Stamp(2, 4, "..44..", ".4444.", "344443", "333.33").Lay('2');
                        s.Bend("4mh", 4, 5, 4, 3, 2, 2 - f, 1, 1 + f).Lay('3');
                        break;
                    case MonsterPose.Strike:
                        s.Bend("1rrr", 11, 6, 13, 5, 15, 6, 15, 8 - f).Lay();
                        s.Stamp(5, 4, "...3333.", ".3333333", "3333332.", ".2222...").Lay();
                        s.Stamp(9, 1, "4..3", "4433", "4333", "3333", ".33.").Lay('1');
                        Mane(s, 4, 1, f, "..hm..", "h..mm.", ".hmmmm", "..mmmm", "...44.");
                        s.Bend("33", 3, 7, 1, 9, 1, 11).Bend("22", 6, 7, 6, 9, 4, 11).Lay();
                        s.Stamp(2, 5, "..44.", ".4444", "34444", "333.3").Lay('2');
                        s.Bend("4mh", 4, 6, 2, 5, 1, 4, 1, 3 - f).Lay('3');
                        break;
                    case MonsterPose.Hurt:
                        s.Bend("1", 13, 6, 12, 9).Lay();
                        s.Stamp(7, 4, "..3333..", ".333333.", "3333332.", ".2222...").Lay();
                        s.Stamp(12, 4, "4..3.", "4433.", "43333", ".333.").Lay('1');
                        Mane(s, 7, 1, f, "h.....", "..h...", ".m.mh.", "..mmmm", "...44.");
                        s.Bend("33", 3, 6, 2, 8, 3, 9).Bend("22", 7, 6, 7, 8, 6, 9).Lay();
                        s.Stamp(2, 3, "..44..", ".4444.", "344443", "333.33").Lay('2');
                        s.Bend("4mh", 4, 5, 4, 7, 2, 8, 1, 8 + f).Lay('3');
                        break;
                    default:
                        s.Bend("1r", 14, 6, 15 - f, 10, 16 - f, 10).Bend("1", 11, 7, 11 + f, 10).Lay();
                        s.Stamp(7, 4, "...3333.", ".3333333", "3333332.", ".2222...").Lay();
                        s.Stamp(12, 1, "4..3", "4433", "4333", "3333", ".33.").Lay('1');
                        Mane(s, 7, 1, f, "..hm..", "h..mm.", ".hmmmm", "..mmmm", "...44.");
                        s.Bend("33", 3, 6, 1, 8, 2, 10 - f).Bend("22", 7, 6, 8, 8, 7, 9 + f).Lay();
                        s.Stamp(2, 4, "..44..", ".4444.", "344443", "333.33").Lay('2');
                        s.Bend("4mh", 4, 5, 3, 7, 1, 6, 1, 4 - f).Lay('3');
                        break;
                }
            else
                switch (pose)
                {
                    case MonsterPose.Windup:
                        // Chest to the ground and its haunch up, the smoke on end, the hooks drawn in under its chin.
                        s.Bend("1", 6, 6, 8, 8, 7, 9).Bend("1b", 13, 7, 16, 9, 17, 9).Lay();
                        s.Bend("3mh", 2, 4, 1, 3, 2, 1 + f).Lay();
                        s.Stamp(2, 3, "..444.....", ".444444...", "34444333344", "33333333333", ".33.....233").Lay();
                        s.Stamp(2, 6, "444.", "33..", ".33.", "..33").Lay('1');
                        Mane(s, 7, 1, f, "h..h..", "mh.mh.", ".mmmmm", ".mmmmm", "..4444");
                        s.Stamp(12, 3, "4.3..", "4433..", "444e3.", "443333", ".3wbw").Lay('1');
                        s.Bend("4rr", 10, 7, 11, 9, 13, 9, 14, 8).Lay('1');
                        break;
                    case MonsterPose.Strike:
                        // Thrown forward, one hook swung out ahead of it.
                        s.Bend("1", 5, 8, 5, 10, 3, 11).Bend("1b", 9, 7, 11, 10, 12, 11).Lay();
                        s.Bend("3mh", 2, 7, 1, 6, 1, 4 - f).Lay();
                        s.Stamp(2, 4, "......444", "...444443", "..4443333", "444333332", "33333....").Lay();
                        s.Stamp(1, 8, ".444", "433.", "33..", "33..").Lay('1');
                        Mane(s, 3, 1, f, "..hm...", "h..mmm.", ".hmmmmm", "...mmmm", "....444");
                        s.Stamp(9, 1, "4.3...", "4433..", "444e3.", "443333", ".4rr3.", "..w...").Lay('1');
                        s.Bend("4rrrb", 8, 7, 11, 8, 14, 7, 15, 8, 15, 9, 14, 11).Lay('1');
                        break;
                    case MonsterPose.Hurt:
                        // Thrown back on its haunches, the smoke torn off it.
                        s.Bend("1", 7, 6, 8, 9).Bend("1", 12, 7, 13, 9).Lay();
                        s.Bend("3m", 2, 5, 1, 6, 1, 8).Lay();
                        s.Stamp(2, 2, "..444.....", ".4444444..", "34444333344", "33333333333", ".333....22").Lay();
                        s.Stamp(3, 6, "444.", "33..", ".33.", "..33").Lay('1');
                        Mane(s, 7, 1, f, "h.....", "..h...", ".m.mh.", "..mmmm", "..4444");
                        s.Stamp(12, 4, "4.3..", "4433.", "40033", "44333", ".322.").Lay('1');
                        s.Bend("4r", 11, 7, 9, 9, 11, 9).Lay('1');
                        break;
                    default:
                        s.Bend("1", 6, 7, 7 + f, 8, 6 + f, 10, 7 + f, 10).Bend("1b", 12, 7, 13 - f, 10, 15 - f, 10).Lay();
                        s.Bend("3mh", 2, 5, 1, 4, 1, 2, 2, 1 + f).Lay();
                        s.Stamp(2, 4, "..444......", ".444433344", "34443333333", "33333333333", ".......222").Lay();
                        s.Stamp(2, 7, "444.", f == 0 ? "33.." : "333.", f == 0 ? ".33." : "..33", f == 0 ? "33.." : ".33.").Lay('1');
                        Mane(s, 5, 1, f, "...hm..", ".h..mm.", "..hmmmm", "...mmmm", "....444");
                        s.Stamp(11, 2, "4.3...", "4433..", "444e3.", "443333", ".433..", "..w.w.").Lay('1');
                        s.Bend("4rr", 10, 7, 10 + f, 10, 12 + f, 10, 13 + f, 9).Lay('1');
                        break;
                }
            return s.Image;
        }

        // Smoke off a stalker's shoulder in tongues that lean back, the tips a dot further along in the second picture.
        static void Mane(Hide s, int x, int y, int frame, params string[] rows)
        {
            if (frame == 1) rows[0] = rows[0].Substring(1) + ".";
            s.Stamp(x, y, rows).Lay('2');
        }

        static PixelImage DrawShadowStalker(Rgba color, int frame, bool back, MonsterPose pose)
        {
            var s = Sheet(18, 17, color, Rgba.Hex("#B8A0F0"), pose);
            s['h'] = Rgba.Hex("#E0D0FF");
            s['m'] = Rgba.Hex("#A890E0");
            s['k'] = Rgba.Hex("#1A1030");
            s['r'] = Rgba.Hex("#FF7AF0");
            s['v'] = Rgba.Hex("#A83CA8");
            s['w'] = Rgba.Hex("#F4ECFF");
            s['e'] = pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s['v'] : s['r'];
            int f = frame;
            if (back)
                switch (pose)
                {
                    case MonsterPose.Windup:
                        s.Bend("1v", 15, 8, 17, 13, 18, 13).Bend("1", 12, 9, 13, 12).Lay();
                        s.Stamp(8, 5, "..3333...", ".34433333", "344333332", "33333332.", ".222222..").Lay();
                        Thorns(s, 9, 5, 4, 12, 5, 3);
                        s.Bend("mhh", 13, 5, 11, 4, 10, 2, 10, 1).Bend("mhh", 16, 5, 18, 4, 18, 2, 18, 1).Lay();
                        s.Stamp(12, 4, ".444.", "34433", "33333", ".333.").Lay('k');
                        s.Bend("33", 3, 9, 1, 11, 2, 13).Bend("22", 8, 9, 10, 11, 9, 13).Lay();
                        s.Stamp(2, 5, "..444..", ".44444.", "3444433", "3344333", "333.333").Lay('k');
                        Thorns(s, 3 - f, 5, 3, 5, 4, 3, 7 - f, 5, 4);
                        break;
                    case MonsterPose.Strike:
                        s.Bend("11rr", 11, 9, 13, 8, 14, 7, 15, 9 - f, 15, 11 - f).Lay();
                        s.Stamp(6, 6, "..3333..", ".3443333", "34433332", "33333332", ".222222.").Lay();
                        Thorns(s, 6, 6, 4, 8, 5, 4);
                        s.Bend("mhh", 10, 5, 8, 4, 8, 2, 8, 1).Bend("mhh", 13, 5, 14, 3, 14, 2, 14, 1).Lay();
                        s.Stamp(9, 4, ".444.", "34433", "33333", ".333.").Lay('k');
                        s.Bend("33", 3, 12, 1, 14, 2, 16).Bend("22", 6, 12, 7, 14, 6, 16).Lay();
                        s.Stamp(1, 8, "..444..", ".44444.", "3444433", "3344333", "333.333", "33...22").Lay('k');
                        Thorns(s, 2, 8, 3, 4, 7, 5, 6, 8, 3);
                        break;
                    case MonsterPose.Hurt:
                        s.Bend("1v", 14, 9, 13, 14, 14, 14).Bend("1", 11, 10, 10, 13).Lay();
                        s.Stamp(8, 6, "..3333..", ".3443333", "34433332", "33333332", ".222222.").Lay();
                        Thorns(s, 9, 6, 2);
                        s.Bend("mhh", 13, 7, 12, 6, 11, 4, 11, 3).Bend("mhh", 16, 7, 17, 5, 17, 4).Lay();
                        s.Stamp(12, 6, ".444.", "34433", "33333", ".333.").Lay('k');
                        s.Bend("33", 4, 10, 3, 12, 4, 14).Bend("22", 8, 10, 8, 12, 7, 14).Lay();
                        s.Stamp(2, 5, "..444..", ".44444.", "3444433", "3344333", "333.333", "33...22").Lay('k');
                        Thorns(s, 3 + f, 5, 2, 5, 4, 3, 7 + f, 5, 2);
                        break;
                    default:
                        s.Bend("1v", 14, 10, 15 - f, 15, 16 - f, 15).Bend("1", 11, 11, 11 + f, 14).Lay();
                        s.Stamp(8, 6, "..3333..", ".3443333", "34433332", "33333332", ".222222.").Lay();
                        Thorns(s, 8, 6, 4, 10, 5, 4);
                        s.Bend("mhh", 12, 5, 10, 4, 10, 2, 10, 1).Bend("mhh", 15, 5, 16, 4, 16, 2, 16, 1).Lay();
                        s.Stamp(11, 4, ".444.", "34433", "33333", ".333.").Lay('k');
                        s.Bend("33", 3, 11, 1, 13, 2, 15 - f).Bend("22", 8, 11, 9, 13, 8, 14 + f).Lay();
                        s.Stamp(2, 7, "..444..", ".44444.", "3444433", "3344333", "333.333", "33...22").Lay('k');
                        Thorns(s, 3, 7, 3, 5, 6, 4, 7, 7, 3);
                        break;
                }
            else
                switch (pose)
                {
                    case MonsterPose.Windup:
                        // Shoulders over its lowered head, every thorn up, the claws dug in.
                        s.Bend("11", 7, 8, 9, 11, 8, 13).Bend("11v", 14, 9, 16, 11, 16, 13, 18, 13).Lay();
                        s.Bend("32", 2, 7, 1, 9, 1, 11 - f).Lay();
                        s.Stamp(1, 4, "......4444...", "...344444444.", ".334443344444", "3344333334444", "3333222233333", ".333...223333").Lay();
                        s.Bend("333", 3, 8, 2, 10, 4, 11, 3, 13).Bend("333", 4, 8, 3, 10, 5, 11, 4, 13).Lay('k');
                        Thorns(s, 3, 6, 4, 5, 5, 4, 8, 4, 4, 11, 4, 4);
                        s.Bend("333", 11, 8, 12, 11, 12, 13).Bend("33rr", 12, 8, 13, 11, 13, 13, 15, 13).Lay('k');
                        s.Bend("mh", 17, 6, 16, 3, 15 - f, 1).Lay();
                        s.Stamp(12, 6, "..44..", ".34433", "344434", "33e4e3", ".33333", "..wvw.").Lay('k');
                        s.Bend("mhhh", 14, 7, 12, 6, 11, 4, 11, 2).Lay('k');
                        break;
                    case MonsterPose.Strike:
                        // Reared and bearing down, the near claw raking past its jaws.
                        s.Bend("11", 5, 11, 6, 14, 5, 16).Bend("11v", 10, 11, 12, 13, 13, 14, 14, 15).Lay();
                        s.Bend("32", 2, 10, 1, 12, 1, 14 - f).Lay();
                        s.Stamp(1, 5, ".....444..", "....444444", "..34444444", ".344433444", "3344333333", "333322233.", "3333..22..").Lay();
                        s.Bend("333", 2, 11, 1, 13, 3, 14, 2, 16).Bend("333", 3, 11, 2, 13, 4, 14, 3, 16).Lay('k');
                        Thorns(s, 2, 9, 4, 4, 7, 5, 6, 5, 4);
                        s.Bend("mh", 13, 4, 12, 2, 11, 1).Lay();
                        s.Stamp(9, 4, "..44..", ".34433", "344434", "33e4e3", "333333", ".wvvw.", "..333.").Lay('k');
                        s.Bend("mhh", 11, 5, 9, 4, 7, 3, 6, 1).Lay('k');
                        s.Bend("33rrr", 8, 9, 10, 11, 12, 11, 14, 10, 15, 11, 15, 13 + f).Bend("3", 8, 10, 10, 12, 12, 12).Lay('k');
                        break;
                    case MonsterPose.Hurt:
                        // Knocked back, the crest flattened and the head turned down.
                        s.Bend("11", 7, 9, 8, 12, 7, 14).Bend("11v", 12, 9, 12, 12, 12, 14, 13, 14).Lay();
                        s.Bend("32", 2, 8, 1, 10, 2, 12).Lay();
                        s.Stamp(1, 4, "....444.....", "..34444444..", ".34444344444", "334433333444", "333322223333", ".333...2333.").Lay();
                        s.Bend("333", 3, 9, 3, 11, 5, 12, 4, 14).Bend("333", 4, 9, 4, 11, 6, 12, 5, 14).Lay('k');
                        Thorns(s, 3, 6, 2, 5, 5, 3, 8, 5, 2);
                        s.Bend("333", 10, 9, 10, 12, 9, 14).Bend("33rr", 11, 9, 11, 12, 10, 14, 11, 14).Lay('k');
                        s.Bend("mh", 15, 7, 14, 5, 12, 3).Lay();
                        s.Stamp(11, 7, "..44..", ".34433", "344434", "33e4e3", ".33333", "..w1w.").Lay('k');
                        s.Bend("mhh", 13, 8, 11, 7, 9, 5, 8, 5).Lay('k');
                        break;
                    default:
                        s.Bend("11", 6, 10, 7 + f, 13, 6 + f, 15).Bend("11v", 12, 10, 13 - f, 13, 13 - f, 15, 14 - f, 15).Lay();
                        s.Bend("32", 2, 9, 1, 11, 1, 13 - f).Lay();
                        s.Stamp(1, 5, "......444..", "...3444444.", ".3344444444", "33443333344", "33332222333", ".333...2333", "........22.").Lay();
                        s.Bend("333", 3, 10, 2 + f, 12, 4 + f, 13, 3 + f, 15).Bend("333", 4, 10, 3 + f, 12, 5 + f, 13, 4 + f, 15).Lay('k');
                        Thorns(s, 3, 7, 3, 5, 6, 4, 7, 5, 4);
                        s.Bend("333", 10, 10, 11 + f, 13, 11 + f, 15).Bend("33rr", 11, 10, 12 + f, 13, 12 + f, 15, 14 + f, 15).Lay('k');
                        s.Bend("mh", 14, 6, 13, 3, 12, 1).Lay();
                        s.Stamp(10, 5, "..44..", ".34433", "344434", "33e4e3", ".33333", "..w1w.").Lay('k');
                        s.Bend("mhh", 12, 6, 10, 5, 8, 3, 8, 1).Lay('k');
                        break;
                }
            return s.Image;
        }

        // A crest of thorns, each a root (x, y) and a height, leaning back to a lit tip.
        static void Thorns(Hide s, params int[] at)
        {
            for (int i = 0; i < at.Length; i += 3)
            {
                int x = at[i], y = at[i + 1], tall = at[i + 2];
                s.Bend("k", x + 1, y, x + 1, y - tall / 2).Bend("4", x, y, x - (tall > 3 ? 1 : 0), y - tall + 1).Lay('0');
            }
        }
    }
}
