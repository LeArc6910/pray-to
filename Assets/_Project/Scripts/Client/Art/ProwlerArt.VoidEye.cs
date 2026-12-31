namespace Game.Client
{
    // The void eye: a ball of flesh round one slit-pupilled eye, a heavy lid drawn down across it at a slant, thorns for
    // lashes and three arms of unlike lengths trailing under it. The lids narrow on what it aims at, fly open as it looks
    // it to death and squeeze shut when it is hurt; from behind there is no eye, only the root of it and its veins.
    static partial class ProwlerArt
    {
        static PixelImage DrawVoidEye(Rgba color, int frame, bool back, MonsterPose pose)
        {
            var s = Sheet(18, 19, color, Rgba.Hex("#F0E0FF"), pose);
            bool aims = pose == MonsterPose.Windup;
            s['j'] = Rgba.Hex("#EDE4FF");
            s['u'] = Rgba.Hex("#B8A4DC");
            s['i'] = aims ? frame == 0 ? Rage : Rgba.Hex("#FF60F0") : Rgba.Hex("#C060FF");
            s['o'] = aims ? frame == 0 ? Rgba.Hex("#A81838") : Rgba.Hex("#B02CB0") : Rgba.Hex("#7424B4");
            s['e'] = Rgba.Hex("#0A0614");
            s['v'] = Rgba.Hex("#B8488C");
            s['h'] = Rgba.Hex("#D8C8F8");
            int f = frame;
            switch (pose)
            {
                case MonsterPose.Windup:
                    // Drawn down and wide, the arms spread and curled up under it.
                    s.Bend("221", 9, 11, 10, 13, 9 + f, 15).Lay();
                    s.Bend("332h", 5, 11, 3, 13, 1, 13, 1, 11 + f).Bend("22", 6, 11, 4, 13).Lay();
                    s.Bend("332h", 14, 11, 16, 13, 18, 13, 18, 11 + f).Bend("22", 13, 11, 15, 13).Lay();
                    s.Bend("h", 4, 3, 3, 1).Bend("h", 9, 2, 9, 1).Bend("h", 15, 3, 16, 1).Lay();
                    s.Ball(2, 2, 16, 11);
                    if (back) Root(s, 9, 6);
                    else
                        s.Stamp(4, 4,
                            ".222.........",
                            "2111222......",
                            "1jj11112222..",
                            ".1jjoiei11122",
                            "..1ujoieiojj1",
                            "..21uuooouu1.",
                            "...4111111...");
                    s.Lay();
                    break;
                case MonsterPose.Strike:
                    // Up and staring, the pupil shrunk to a point, the arms blown straight down.
                    s.Bend("2211", 8, 13, 8 + f, 15, 8, 18).Lay();
                    s.Bend("332h", 5, 12, 4, 15, 4, 17 - f).Bend("22", 6, 12, 5, 15).Lay();
                    s.Bend("332h", 11, 12, 12, 14, 12, 15 + f).Bend("22", 10, 12, 11, 14).Lay();
                    s.Bend("h", 4, 3, 2, 1).Bend("h", 8, 2, 8, 1).Bend("h", 12, 3, 14, 1).Lay();
                    s.Ball(1, 2, 15, 12);
                    if (back) Root(s, 8, 7);
                    else
                        s.Stamp(4, 4,
                            "1111.......",
                            "21111111...",
                            "1jj11111111",
                            "vjjihhi1111",
                            "jjiheehiijv",
                            "jjiheehiiju",
                            "vjoihhioju1",
                            ".1uoooouu1.",
                            "..1111111..");
                    s.Lay();
                    break;
                case MonsterPose.Hurt:
                    // Screwed shut, the arms drawn in.
                    s.Bend("221", 9, 12, 8 + f, 14, 9, 16).Lay();
                    s.Bend("332", 5, 12, 5, 14, 3, 15 - f).Bend("22", 6, 12, 6, 14).Lay();
                    s.Bend("332", 13, 12, 12, 14, 14, 15 - f).Bend("22", 12, 12, 11, 14).Lay();
                    s.Bend("h", 5, 3, 4, 2).Bend("h", 9, 2, 9, 1).Bend("h", 13, 3, 14, 2).Lay();
                    s.Ball(2, 2, 15, 11);
                    if (back) Root(s, 9, 6);
                    else
                        s.Stamp(5, 5,
                            "22........2",
                            ".1222..221.",
                            "..111221122",
                            "11ujjo11...",
                            ".221111122.",
                            "..2..h2..2.");
                    s.Lay();
                    break;
                default:
                    s.Bend("2211", 9, 12, 8 + f, 14, 9 + f, 16, 8 + f, 17).Lay();
                    s.Bend("332h", 5, 12, 4, 14, 5 - f, 15, 3 - f, 16).Bend("22", 6, 12, 5, 14).Lay();
                    s.Bend("332h", 12, 12, 13, 13, 12 + f, 15, 14 + f, 15).Bend("22", 11, 12, 12, 14).Lay();
                    s.Bend("h", 4, 3, 3, 1).Bend("h", 8, 2, 8, 1).Bend("h", 13, 3, 14, 1).Lay();
                    s.Ball(1, 2, 16, 12);
                    if (back) Root(s, 9, 7);
                    else
                        s.Stamp(4, 5,
                            ".222........",
                            "211122.......",
                            "1jjj1112222.",
                            "ujjoieo11122",
                            "vjjoieiojjj1",
                            ".1jjoieiouj1",
                            "..1uuoeouu1.",
                            "...1111111..",
                            ".....222....");
                    s.Lay();
                    break;
            }
            return s.Image;
        }

        // The back of the eye: the root it hangs by and the veins that run out from there over the ball.
        static void Root(Hide s, int x, int y)
        {
            s.Bend("vv2", x - 2, y, x - 4, y - 1, x - 5, y - 3).Bend("vv", x + 2, y, x + 4, y - 2, x + 5, y - 2).Bend("v", x - 2, y + 2, x - 4, y + 3)
                .Bend("v", x + 2, y + 2, x + 4, y + 3).Bend("v", x, y - 2, x + 1, y - 4);
            s.Stamp(x - 1, y - 1, ".22.", "2112", "2012", ".22.");
        }
    }
}
