namespace Game.Client
{
    // The two rats, ten dots by eight. The cave rat is sleek and low behind a sharp nose, one round ear up and a long tail
    // trailing; the plague rat is hunched over a hanging head, its back in tufts with sores between them and its raw tail
    // up in a crook. Both stand on pink feet, flatten to spring and come up on their hind legs to bite.
    static partial class ProwlerArt
    {
        static PixelImage DrawCaveRat(Rgba color, int frame, bool back, MonsterPose pose)
        {
            var s = Sheet(10, 8, color, Rgba.Hex("#FFE8CC"), pose);
            s['q'] = Rgba.Hex("#C89488");
            s['p'] = Rgba.Hex("#E0A898");
            s['a'] = Rgba.Hex("#F0A8A8");
            s['w'] = Rgba.Hex("#FFF6E4");
            s['r'] = Rgba.Hex("#A83848");
            s['e'] = pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s['1'] : s['0'];
            int f = frame;
            if (back)
                switch (pose)
                {
                    case MonsterPose.Windup:
                        s.Stamp(6, 1, "a..a", "3333").Lay();
                        s.Stamp(2, 1, "..444..", ".344444", "3444443", "2344432").Stamp(2, 5, "p.....p").Lay('2');
                        s.Bend("q", 5, 3, 5, 4, 4 - f, 5, 1, 5 - f).Lay('2');
                        break;
                    case MonsterPose.Strike:
                        s.Stamp(3, 1, "a..a", "4444", "3443").Lay();
                        s.Stamp(2, 3, ".444.", "34444", "34443", "23432").Stamp(2, 7, "p...p").Lay('2');
                        s.Bend("q", 4, 5, 4, 6, 5 + f, 7, 7, 7 - f).Lay('2');
                        break;
                    case MonsterPose.Hurt:
                        s.Stamp(6, 2, "a..a", "3333").Lay();
                        s.Stamp(3, 1, ".444.", "34444", "34443", "23332").Stamp(3, 5, "p...p").Lay('2');
                        s.Bend("q", 5, 3, 4, 4, 2, 4 + f, 1, 5).Lay('2');
                        break;
                    default:
                        s.Stamp(5, 1, "a..a", "4444", "3444").Lay();
                        s.Stamp(2, 2, "..44..", ".34444", "344443", "233332").Stamp(2 + f, 6, "p...p").Lay('2');
                        s.Bend("q", 5, 4, 4, 5, 4 - f, 6, 1, 6 - f).Lay('2');
                        break;
                }
            else
                switch (pose)
                {
                    case MonsterPose.Windup:
                        s.Bend("q", 3, 3, 1, 2, 1, 1 + f).Lay();
                        s.Stamp(2, 1, "..44....", ".34443..", "3444444.", "2343334.").Stamp(3, 5, "pp..pp").Lay();
                        s.Stamp(6, 2, "a.4.", "44e4", ".ww4").Stamp(10, 4, "a").Lay('2');
                        break;
                    case MonsterPose.Strike:
                        s.Bend("q", 2, 6, 1, 7, 0, 6 - f).Lay();
                        s.Stamp(1, 3, ".44..", "3444.", "34445", "23445", ".334.").Stamp(2, 7, "pp").Lay();
                        s.Stamp(5, 6 - f, "4p").Lay('2');
                        s.Stamp(2, 1, "aa....", "a4445.", "444e44", ".44443", "..wrr.").Stamp(8, 3, "a").Lay('2');
                        break;
                    case MonsterPose.Hurt:
                        s.Bend("q", 3, 4, 1, 5, 0, 4 + f).Lay();
                        s.Stamp(2, 1, "..44..", ".34444.", "344444.", "233333.").Stamp(3, 5, "pp..p").Lay();
                        s.Stamp(5, 2, "a.4..", "a4004", ".4444").Stamp(10, 4, "a").Lay('2');
                        break;
                    default:
                        s.Bend("q", 3, 4, 1, 5 - f, 0, 4 - f, 0, 3 - f).Lay();
                        s.Stamp(2, 2, "..445.", ".34444", "344443", "233332").Stamp(2 + f, 6, "pp.p").Lay();
                        s.Stamp(5, 1, "aa..", "a44.", "44e4", ".444").Stamp(9, 4, "a").Lay('2');
                        break;
                }
            return s.Image;
        }

        static PixelImage DrawPlagueRat(Rgba color, int frame, bool back, MonsterPose pose)
        {
            var s = Sheet(10, 8, color, Rgba.Hex("#F4F0A0"), pose);
            s['q'] = Rgba.Hex("#A8707A");
            s['p'] = Rgba.Hex("#C88890");
            s['r'] = Rgba.Hex("#8E2A44");
            s['y'] = Rgba.Hex("#E8C060");
            s['w'] = Rgba.Hex("#FFF6E4");
            s['e'] = pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s['1'] : s['0'];
            int f = frame;
            if (back)
                switch (pose)
                {
                    case MonsterPose.Windup:
                        s.Stamp(7, 2, "q.q", "343", "333").Lay();
                        s.Stamp(2, 1, ".4.5.4", "344y44.", "3y44443", "2333322").Stamp(2, 5, "p....p").Lay('1');
                        s.Bend("q", 5, 4, 4, 5, 2 - f, 5, 1, 4).Lay('1');
                        break;
                    case MonsterPose.Strike:
                        s.Stamp(3, 1, "q..q", "3443").Lay();
                        s.Stamp(1, 2, ".4.5.4", ".344443", "34y4443", "3444y43", ".33332.").Stamp(2, 7, "p...p").Lay('1');
                        s.Bend("q", 4, 5, 4, 6, 3 - f, 7, 1, 7).Lay('1');
                        break;
                    case MonsterPose.Hurt:
                        s.Stamp(7, 3, "q.q", "333").Lay();
                        s.Stamp(3, 1, ".454.", "34y44", "y4443", "23332").Stamp(3, 5, "p...p").Lay('1');
                        s.Bend("q", 5, 4, 4, 5, 2, 5 - f, 1, 5).Lay('1');
                        break;
                    default:
                        s.Stamp(6, 2, "q.q", "343", "333", "332").Lay();
                        s.Stamp(2, 1, ".4.5.", "34y44.", "344444", "3y4443", "233332").Stamp(2 + f, 6, "p...p").Lay('1');
                        s.Bend("q", 5, 4, 5, 5, 4 - f, 6, 1, 6).Lay('1');
                        break;
                }
            else
                switch (pose)
                {
                    case MonsterPose.Windup:
                        s.Bend("q", 3, 4, 1, 3, 1, 1, 2 + f, 1).Lay();
                        s.Stamp(2, 1, "..4.5.4", ".34y443", "344444.", "23y33..").Stamp(3, 5, "pp.pp").Lay();
                        s.Stamp(5, 2, "q.3..", "q43e3", ".33333", "..wrw").Lay('1');
                        break;
                    case MonsterPose.Strike:
                        s.Bend("q", 2, 6, 1, 6, 0, 5, 1, 4 - f).Lay();
                        s.Stamp(1, 2, ".4.5", "4344y", ".3444", "3y444", ".3344", ".233.").Stamp(2, 7, "pp").Lay();
                        s.Stamp(5, 7 - f, "3p").Lay('1');
                        s.Stamp(3, 1, "q.....", "q443..", "444e33", ".33333", "..wrrw", "..33..").Lay('1');
                        break;
                    case MonsterPose.Hurt:
                        s.Bend("q", 3, 4, 1, 5, 0, 5 - f).Lay();
                        s.Stamp(2, 1, "..454..", ".34y44.", "34444y.", "23333..").Stamp(3, 5, "pp.p").Lay();
                        s.Stamp(5, 2, "q....", "q333.", ".30033", "..333w").Lay('1');
                        break;
                    default:
                        s.Bend("q", 3, 4, 1, 4, 0, 3 - f, 1, 1).Lay();
                        s.Stamp(2, 1, "..4.5.", ".44y44", "344444", "34y443", "233332").Stamp(2 + f, 6, "pp.p").Lay();
                        s.Stamp(5, 2, "q...", "q33.", ".3e33", ".3333", "...w.").Lay('1');
                        break;
                }
            return s.Image;
        }
    }
}
