namespace Game.Client
{
    // The frost wolf: a slate back over a pale flank, a ragged ruff of frost, a long muzzle, a brush carried low and hind
    // legs that break backward at the hock. It crouches to spring, bounds with its jaws open and shrinks with its ears
    // laid back; from behind it is a haunch and a brush with two ears past its shoulder.
    static partial class ProwlerArt
    {
        static PixelImage DrawWolf(Rgba color, int frame, bool back, MonsterPose pose)
        {
            var s = Sheet(18, 13, color, Rgba.Hex("#FFFFFF"), pose);
            s['s'] = Rgba.Hex("#7C94BC");
            s['t'] = Rgba.Hex("#5C7098");
            s['w'] = Rgba.Hex("#FFFFFF");
            s['k'] = Rgba.Hex("#1E2A36");
            s['r'] = Rgba.Hex("#B8485C");
            s['e'] = pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s['1'] : Rgba.Hex("#10204A");
            if (back) WolfBehind(s, frame, pose);
            else WolfBeside(s, frame, pose);
            return s.Image;
        }

        static void WolfBeside(Hide s, int frame, MonsterPose pose)
        {
            int f = frame;
            switch (pose)
            {
                case MonsterPose.Windup:
                    // Down on its forelegs, the haunch up behind, its teeth bared.
                    s.Bend("1", 5, 6, 6, 8, 7, 10).Lay().Bend("1", 12, 8, 14, 10).Lay();
                    s.Stamp(1, 1 + f, "4..", "54.", "345", ".34").Lay();
                    s.Stamp(3, 2,
                        "..sss.....",
                        ".sstsss...",
                        "344sstsss.",
                        "34444433s5",
                        "2344433445",
                        ".233322344",
                        "...22.2233").Lay();
                    s.Bend("43", 4, 7, 3, 9, 4, 10, 5, 10).Lay('1');
                    s.Bend("43", 11, 8, 12, 10, 14, 10).Lay('1');
                    s.Stamp(9, 2, f == 0 ? "..w.w." : ".w.w..", ".w555.", "w5554.", ".w554.", "w554..", ".w4...").Lay('2');
                    s.Stamp(11, 3, ".s.t...", ".s4ss..", "4sses..", "44sssk.", "w4wwww.", ".w4rrr.", "..www..").Lay('1');
                    break;
                case MonsterPose.Strike:
                    // In the air of its bound: hind legs kicked out, forelegs reaching, jaws open.
                    s.Bend("1", 5, 9, 4, 11, 2, 12 - f).Lay().Bend("1", 11, 8, 13, 10, 15, 10).Lay();
                    s.Stamp(1, 4 - f, "55..", ".443", "..34").Lay();
                    s.Stamp(3, 3,
                        "......ss.",
                        "...sssts5",
                        ".sstss345",
                        "34s444455",
                        "344444444",
                        "23444332.",
                        ".2222....").Lay();
                    s.Bend("43", 4, 9, 4, 11, 1, 12).Lay('1');
                    s.Bend("43", 10, 8, 12, 9 + f, 15, 8 + f).Lay('1');
                    s.Stamp(7, 2, ".w55.", "w555.", ".w554", "w5554", ".w54.", "..w..").Lay('2');
                    s.Stamp(9, 1, "s.t....", "s4ss...", "4sses..", "44ssssk", "w4wrww.", ".w4rr..", "..www..").Lay('1');
                    break;
                case MonsterPose.Hurt:
                    s.Bend("1", 6, 7, 7, 9, 6, 10).Lay().Bend("1", 11, 7, 12, 10).Lay();
                    s.Stamp(1, 7, "..34", ".345", "554.").Lay();
                    s.Stamp(3, 2,
                        "...sss....",
                        ".sststs...",
                        "3ssstsss4.",
                        "3444433444",
                        "2344433444",
                        ".2333223.",
                        "..22..22.").Lay();
                    s.Bend("43", 4, 6, 4, 8, 3, 10, 4, 10).Lay('1');
                    s.Bend("43", 11, 7, 10, 9, 11, 10).Lay('1');
                    s.Stamp(8, 3, "..55.", ".w554", "w5554", ".w554", "..w4.").Lay('2');
                    s.Stamp(10, 4, "tt.....", ".tsss..", "4s00ss.", "44ssssk", ".w4wwww", "..www..").Lay('1');
                    break;
                default:
                    if (f == 0)
                    {
                        s.Bend("1", 6, 8, 7, 9, 6, 11, 7, 11).Lay().Bend("1", 11, 8, 12, 9, 12, 11, 13, 11).Lay();
                        s.Stamp(1, 3, "5...", "54..", "554.", ".443", "..34").Lay();
                    }
                    else
                    {
                        s.Bend("1", 5, 8, 5, 9, 3, 11, 4, 11).Lay().Bend("1", 12, 8, 13, 9, 14, 11, 15, 11).Lay();
                        s.Stamp(1, 4, "54..", "554.", "5443", "..34").Lay();
                    }
                    s.Stamp(4, 3,
                        ".....sss.",
                        ".sssssts.",
                        "3sststss4",
                        "344444434",
                        "344433344",
                        ".233..33.").Lay();
                    if (f == 0)
                    {
                        s.Bend("443", 5, 7, 5, 9, 3, 10, 3, 11, 4, 11).Lay('1');
                        s.Bend("443", 10, 8, 10, 9, 9, 11, 10, 11).Lay('1');
                    }
                    else
                    {
                        s.Bend("443", 6, 7, 7, 9, 6, 10, 6, 11, 7, 11).Lay('1');
                        s.Bend("443", 10, 8, 10, 11, 11, 11).Lay('1');
                    }
                    s.Stamp(8, 3, "..55.", ".w554", "w5554", ".w554", ".w54.", "..w..").Lay('2');
                    s.Stamp(10, 1, ".s.t...", ".s4ss..", "4sses..", "44sssk.", "w44wwww", ".www1..").Lay('1');
                    break;
            }
        }

        // Going away: the haunches and the brush nearest, the shoulders and the backs of the two ears past them.
        static void WolfBehind(Hide s, int frame, MonsterPose pose)
        {
            int f = frame;
            switch (pose)
            {
                case MonsterPose.Windup:
                    // Its rump up and its brush stiff, the head already down past the shoulder.
                    s.Bend("1", 15, 7, 16, 10).Bend("2", 12, 7, 13, 10).Lay();
                    s.Stamp(8, 3, "..sss....", ".sstsss..", "ssttssss.", "3444ssss4", ".3444443.", "..2222...").Lay();
                    s.Stamp(10, 2, "..t..t", ".ws.ss", "w5ssss", "455sss", ".455s.").Lay('t');
                    s.Bend("43", 4, 7, 2, 9, 3, 10).Bend("32", 8, 7, 9, 9, 8, 10).Lay();
                    s.Stamp(3, 3, "..sss..", ".sstss.", "3sssss3", "4444443", "34...43", "3.....2").Lay('t');
                    s.Stamp(3 + f, 1, ".ww.", ".55.", ".455", "..44", "..4s", "..s.").Lay('1');
                    break;
                case MonsterPose.Strike:
                    // Off the ground and away, the soles of its hind feet showing.
                    s.Bend("1", 13, 8, 15, 10 - f).Lay();
                    s.Stamp(7, 4, "..sss...", ".sstsss.", "ssttsss4", "3444sss4", ".344443.", "..222...").Lay();
                    s.Stamp(8, 1, "..t...t", "..ss.ss", ".wsssss", "w55sss4", ".455ss.", "..445..").Lay('t');
                    s.Bend("43k", 4, 9, 3, 11, 1, 12, 1, 12).Bend("32k", 8, 9, 8, 11, 7, 12, 7, 12).Lay();
                    s.Stamp(3, 5, "..sss..", ".sstsss", "3ssssss", "4444443", "344.443").Lay('t');
                    s.Stamp(1, 2 + f, "www...", ".555..", ".4555.", "..4445", "...4ss").Lay('1');
                    break;
                case MonsterPose.Hurt:
                    // Shrunk together, the brush between its legs and the ears flat.
                    s.Bend("1", 14, 7, 14, 10).Bend("2", 12, 7, 11, 10).Lay();
                    s.Stamp(8, 3, "..sss...", ".sstsss.", "ssttssss", "3444sss4", ".344443.").Lay();
                    s.Stamp(9, 4, "..w5...", ".tt55tt", "w5ssst.", "455sss.", "..4ss..").Lay('t');
                    s.Bend("43", 4, 7, 3, 9, 4, 10).Bend("32", 8, 7, 8, 9, 7, 10).Lay();
                    s.Stamp(3, 2, "..sss..", ".sstss.", ".sssss3", "3sssss3", "4444443", "344.443").Lay('t');
                    s.Stamp(5, 5 + f, ".s.", "s4.", "445", ".55", ".w.").Lay('1');
                    break;
                default:
                    s.Bend("1", 15, 8, 15, 11 - f).Bend("2", 12, 8, 12, 10 + f).Lay();
                    s.Stamp(8, 4, "..sss...", ".sstsss.", "ssttssss", "3444sss4", ".344443.", "..222...").Lay();
                    s.Stamp(9, 1, "..t...t", "..ss.ss", ".wsssss", "w55sss4", "4555ss.", ".4455..").Lay('t');
                    s.Bend("43", 4, 8, 3, 10, 3, 11 - f).Bend("32", 8, 8, 9, 10, 9, 10 + f).Lay();
                    s.Stamp(3, 4, "..sss..", ".sstss.", "3sssss3", "4444443", "34...43", "3.....2").Lay('t');
                    s.Stamp(f == 0 ? 4 : 5, 5, "..s.", ".s4.", ".44.", "445.", "455.", ".ww.").Lay('1');
                    break;
            }
        }
    }
}
