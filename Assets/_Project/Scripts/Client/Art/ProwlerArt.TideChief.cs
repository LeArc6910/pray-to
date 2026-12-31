namespace Game.Client
{
    // The chief of the tide spirits: a bell of clear water under a crown of coral, a heart alight in the middle of it, two
    // narrow eyes under a hard brow, a scalloped hem, and under that two broad ribbons with thin threads outside them.
    static partial class ProwlerArt
    {
        static PixelImage DrawTideChief(Rgba color, int frame, bool back, MonsterPose pose)
        {
            var s = Sheet(14, 17, color, Rgba.Hex("#FFFFFF"), pose);
            s['k'] = Rgba.Hex("#FF8A8A");
            s['c'] = Rgba.Hex("#C84A5A");
            s['o'] = Rgba.Hex("#F0FFF8");
            s['h'] = Rgba.Hex("#A8F4EC");
            s['d'] = Rgba.Hex("#1C8C9C");
            s['e'] = back ? s['3'] : pose == MonsterPose.Windup ? Rage : pose == MonsterPose.Hurt ? s['d'] : Rgba.Hex("#0A2838");
            // The brow, a stroke that falls towards the middle.
            s['b'] = back ? s['3'] : s['d'];
            int f = frame;
            switch (pose)
            {
                case MonsterPose.Windup:
                    // Sunk and spread, its threads drawn up in hooks and its heart swollen.
                    if (f == 0) s.Stamp(1, 9, ".h.43.d2.43.h.", "h..43.d2.43..h", "hh43..d2..43hh", "..43..d2..43..", "..hh..dd..hh..");
                    else s.Stamp(1, 9, "h..43.2d.43..h", "h.43..2d..43.h", "hh43..d2..43hh", "...43.d2.43...", "...hh.dd.hh...");
                    s.Lay().Stamp(1, 3, "....555544....", "..555oooo433..", "5b5545oo5433b2", "44bb45oo53bb32", "444ee3553ee322", "hh2hh2hh2hh2hh").Lay('1');
                    s.Stamp(4, 1, "k..k..k.", "kk.kc.kc", ".kckkcc.").Lay('d');
                    break;
                case MonsterPose.Strike:
                    // Risen tall with a ribbon flung out before it.
                    if (f == 0) s.Stamp(1, 12, ".h.43.2.43.", ".h.43.2.443", "h..43.d..44", "h.43..d...h", "..h...d...h");
                    else s.Stamp(1, 12, ".h.43.2.443", "h..43.2..44", "h.43..d..4h", "h.43.d....h", ".h...d.....");
                    s.Lay().Stamp(1, 4, "...5544....", "..5544333..", ".554oo4333.", "5b45oo543b3", "4bb5oo53bb2", "44ee353ee32", "44433333322", "hh2hh2hh2hh").Lay('1');
                    s.Stamp(3, 1, ".k..k..", "kk.kc.k", "kc.kckc", ".kkkcc.").Lay('d');
                    break;
                case MonsterPose.Hurt:
                    // Knocked flat, the heart gone dim and the ribbons slack.
                    if (f == 0) s.Stamp(1, 10, "..43..2.43.h.", "..43.2..43.h.", "...43.2.43h..", "...43.d43.h..", "....h.d.h....");
                    else s.Stamp(1, 10, "..43.2..43.h.", "...43.2.43h..", "...43.2..43h.", "..43.d...43..", "..h..d....h..");
                    s.Lay().Stamp(1, 4, "....555444...", "..5544h43333.", "554443hh33333", "4bbb43hh3bbb2", "4443333333322", "hh2hh2hh2hh2h").Lay('1');
                    s.Stamp(3, 2, ".k..k..k", "kc.kc.kc", ".kckkcc.").Lay('d');
                    break;
                default:
                    if (f == 0) s.Stamp(1, 11, ".h.43.2.43.h", "h.43..2..43h", "h.43..2..43.", "...43.d.43..", "...h....h...");
                    else s.Stamp(1, 11, "h..43.2.43.h", "h..43.2.43.h", ".h.43..2.43.", "..43...d.43.", "..h......h..");
                    s.Lay().Stamp(1, 4, "...555444...", ".5554oo4333.", "5b545oo533b3", "4bb43oo33bb2", "44ee3333ee32", "444333333322", "hh2hh2hh2hh2").Lay('1');
                    s.Stamp(3, 1, ".k..k..k", "kk.kc.kc", ".kckkcc.").Lay('d');
                    break;
            }
            return s.Image;
        }
    }
}
