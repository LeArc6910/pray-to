using System;
using System.Collections.Generic;

namespace Game.Client
{
    // Which way a person of the towns is seen: from the front (standing, or walking down the screen), from the side
    // (walking across it; drawn looking right and flipped to look left) or from the back (walking up it).
    enum PersonView { Front, Side, Back }

    // The looks of the story's people and the townsfolk seen from the side and the back (Docs/NpcSprites.md,
    // 2026-11-29), so they face the way they walk. Drawn on the same grid and in the same letters as the front (T, t
    // and U their clothes' colour), the side one looking right. A look with no drawing for a view shows its front.
    static partial class PeopleArt
    {
        static readonly Dictionary<string, string[]> SideLooks = new Dictionary<string, string[]>
        {
            ["elder"] = new[]
            {
                "..............",
                ".....sLLss....",
                "....sLLssss...",
                "...nssssssss.W",
                "..nnnsssnnns.w",
                "..nNnSsssess.w",
                "..nnNnsssess.w",
                "...nnnsnnnnn.w",
                ".....dnnnnnN.w",
                "....tTTnnnN..w",
                "....tTTTnN...w",
                "....tTTUTTTTsw",
                "....tyyyyy...w",
                "....tTTTUT...w",
                "....tTTTUT...w",
                "...tTTTTUTT..w",
                ".....oooa....w",
            },
            ["villager"] = new[]
            {
                "..............",
                ".....HHHHH....",
                "...hHHHhHHHh..",
                "..hHHHHHHhHH..",
                "..hHhHhHHhhs..",
                "..hhhhhhhSss..",
                "..hhhhSshess..",
                "...hhsssSess..",
                ".....dsssSs...",
                ".....tTsS.....",
                "....tTTTcc....",
                "....tTUTcc....",
                "....tbbscc....",
                "....tTTTcN....",
                ".....pPPp.....",
                ".....pPPp.....",
                ".....ooooa....",
            },
            ["queen"] = new[]
            {
                ".....Y.Y.Y....",
                "...hhYYYRYh...",
                "..hHHHHHHHHh..",
                "..hHHHHHHhHH..",
                "..hHhHhHHhhs..",
                "..hhHhhhhSss..",
                "..hHhhSshess..",
                "..hHhhssSess..",
                "..hHHhdsssSs..",
                "..hHHhtTsS....",
                "..hHhtTTTTt...",
                "...hhtTUTTt...",
                "....tyYsYYy...",
                "...tTTTTUTt...",
                "..tTTTTTUTTt..",
                ".tYYYYYYYYYYt.",
                ".....oooa.....",
            },
            ["king"] = new[]
            {
                "......c.......",
                "......cN.Y.c..",
                "...PPPNNYRcN..",
                "..PPPPPNYYNP..",
                "..PPpPPPPPss..",
                "..PPPpPPpSss..",
                "..PPPPSPpess..",
                "..PPpPpsSess..",
                "..PPPpdsssSs..",
                "..PPPptTsS....",
                "..PPptTTTTt...",
                "..PPptTUTTt...",
                "..PPtyYsYYy...",
                "...tTTTTUTt...",
                "..tTTTTTUTTt..",
                ".tPPPPPPPPPPt.",
                ".....oooa.....",
            },
            ["hero"] = new[]
            {
                "......H.......",
                ".....HHHHH....",
                "...hHHHhHHHh..",
                "..hHHHHHHhHH..",
                "..hHhHhHHhhs..",
                "..hhhhhhhSss..",
                "..hhhhSshess..",
                "...hhsssSess..",
                ".....dsssSs...",
                "....TlIsd.....",
                "...TTlIIIIl...",
                "...TtlInIIl...",
                "..TTtbbsBBb...",
                "..TTt.lIIl....",
                "..tTt.pPPp....",
                "...t..pPPp....",
                ".....ooooa....",
            },
            ["girl"] = new[]
            {
                "..............",
                "..............",
                "..............",
                ".....PPPPP....",
                "...PPPpPPPP...",
                "..PPPPPpPPps..",
                "..PPpPPPPSss..",
                "..PPPPSsPess..",
                "..PPpPssSess..",
                "..PPPPdsssS...",
                "..PPpPtTsS....",
                "..PPPtTTTt....",
                "...PPtTUsT....",
                "....tTTTTTt...",
                "...tTTTTUTTt..",
                "......ss......",
                "......ooa.....",
            },
            ["demon"] = new[]
            {
                ".......c......",
                "......cN...c..",
                "...pPPNNPPcN..",
                "..pPPPlNPPNP..",
                "..PPpPPPPPTT..",
                "..PPPPpPtTTT..",
                "..PPpPTTTRTT..",
                "...PPTTTtrTT..",
                ".....tTTTTt...",
                ".....pPtt.....",
                "....pPPPPp....",
                "....PPpPPP....",
                "....PrrTYr....",
                "....pPPPPp....",
                "....PPPpPP....",
                "...pPPPpPPp...",
                ".....oooa.....",
            },
            ["guard"] = new[]
            {
                ".....rRRr....n",
                "...iIIInIIi..I",
                "..iIIIIInIIi.l",
                "..iIIIIiiiii.w",
                "..iIIIIIilss.w",
                "..iIIIIiISss.w",
                "..iiIIIisess.w",
                "...iIIilSess.w",
                ".....dsssSs..w",
                ".....lIsS....w",
                "....tIITTt...w",
                "....tTlTTTTTsw",
                "....tbbbbB...w",
                "....tTTTTt...w",
                ".....pPPp....w",
                ".....pPPp....w",
                ".....ooooa...w",
            },
        };

        static readonly Dictionary<string, string[]> BackLooks = new Dictionary<string, string[]>
        {
            ["elder"] = new[]
            {
                "..............",
                "....sssLLs....",
                "...SsssLLss...",
                "..nsssssssSn.W",
                "..nnnssssnnn.w",
                "..nNnnnnnnNn.w",
                "..nnnNnnNnnn.w",
                "...nNnnnnNn..w",
                "....NnnnnN...w",
                "...tTTttTTU..w",
                "...tTTTTTTTTsw",
                "...tTTTTTTt..w",
                "...syyyyyyy..w",
                "...tTtTTUTt..w",
                "...tTtTTUTt..w",
                "..tTTtTTUTTt.w",
                "....oo..oo...w",
            },
            ["villager"] = new[]
            {
                "..............",
                "....HHHHHh....",
                "...HHHhHHHh...",
                "..hHHhHHHHHh..",
                "..hHHHHhHHhh..",
                "..hHhHHHHhhh..",
                "..hhHHhHHhhh..",
                "...hhhhhhhh...",
                "....hhhhhh....",
                "....tTsSTt....",
                "...UTTTTTTt...",
                "...TtTTTTtT...",
                "...sbbccbbs...",
                "....tTccTt....",
                "....pp..pp....",
                "....pP..pP....",
                "....oo..oo....",
            },
            ["queen"] = new[]
            {
                "....Y.YY.Y....",
                "...hYYYYYYh...",
                "..hHHHHHHHHh..",
                "..hHHhHHHHHh..",
                "..hHHHHhHHhh..",
                "..hHhHHHHhHh..",
                "..hhHHhHHhhh..",
                "..hHhHHHhHHh..",
                "..hHHhHHHhHh..",
                "..hHhHHhHHhh..",
                "..thHhHHhHht..",
                "...TthhhhtT...",
                "...syYYYYys...",
                "...tTTTTUTt...",
                "..tTTTTTUTTt..",
                ".tYYYYYYYYYYt.",
                "....oo..oo....",
            },
            ["king"] = new[]
            {
                "..c........c..",
                "..Nc.YYYY.cN..",
                "..NNPYYYYPNN..",
                "..PNPPpPPPNP..",
                "..PPPPPPPpPP..",
                "..PPpPPpPPPP..",
                "..PPPpPPPpPP..",
                "..PPPPPPPPpP..",
                "..PpPPpPPPPP..",
                "..PPPPPPpPPP..",
                "..tPpPPPPPPt..",
                "..TPPPpPPpPt..",
                "..sPPPPPPPPs..",
                "...tPPpPPPt...",
                "..tTTPPPPTTt..",
                ".tPPPPPPPPPPt.",
                "....oo..oo....",
            },
            ["hero"] = new[]
            {
                "......H.......",
                "....HHHHHh....",
                "...HHHhHHHh...",
                "..hHHhHHHHHh..",
                "..hHHHHhHHhh..",
                "..hHhHHHHhhh..",
                "..hhHHhHHhhh..",
                "...hhhhhhhh...",
                "....hhhhhh....",
                "...lITTTTIl...",
                "..IIUTTTTTII..",
                "..lTUTTTTtTl..",
                "..sTUTTTTtTs..",
                "...TUTTTTtT...",
                "...tTTTTTtt...",
                "....pP..pP....",
                "....oo..oo....",
            },
            ["girl"] = new[]
            {
                "..............",
                "..............",
                "..............",
                "....PPPPPP....",
                "...PPpPPPPP...",
                "..PPPPPpPPPP..",
                "..PPpPPPPPpP..",
                "..PPPPpPPPPP..",
                "..PpPPPPpPPP..",
                "..PPPpPPPPpP..",
                "..PPPPPpPPPP..",
                "..UTPpPPPPTt..",
                "..sTTPPpPTTs..",
                "...tTTPPTTt...",
                "..tTTTTTTTTt..",
                "....ss..ss....",
                "....oo..oo....",
            },
            ["demon"] = new[]
            {
                "..c........c..",
                "..Nc......cN..",
                "..NNpPPPPpNN..",
                "..lNPPPpPPNl..",
                "..PPpPPPPPPP..",
                "..PPPPPpPPpP..",
                "..PpPPPPPPPP..",
                "...PPPpPPPP...",
                "....PPPPPP....",
                "...pPPttPPp...",
                "..pPPPPPPPPp..",
                "..PpPPPPPPpP..",
                "..TprrrrrrpT..",
                "...pPPPPPPp...",
                "...PPPPpPPP...",
                "..pPPPPpPPPp..",
                "....oo..oo....",
            },
            ["guard"] = new[]
            {
                "n....rRRr.....",
                "I..iIIIInIi...",
                "l.iIIIIIInIi..",
                "w.iIIIIIIIIi..",
                "w.iIIiIIIIIi..",
                "w.iIIIIIIiIi..",
                "w.iiiiiiiiii..",
                "w..iIIIIIIi...",
                "w...dssssd....",
                "w..ItTttTtI...",
                "w.lIITTTTIIl..",
                "wsTTtTTTTtT...",
                "w..bbbbbbbs...",
                "w...tTTTTt....",
                "w...pp..pp....",
                "w...pP..pP....",
                "w...oo..oo....",
            },
        };

        // The legs of a walk (2026-11-29, the owner: "걸음도 더해서"): for a look seen one way, the two steps as the last
        // rows of the drawing (as many rows as given), put in place of the standing ones while they walk. A look and view
        // with none walks on standing legs, bobbing as before.
        static readonly Dictionary<(string Look, PersonView View), string[][]> WalkLegs = new Dictionary<(string, PersonView), string[][]>
        {
            [("villager", PersonView.Front)] = new[]
            {
                new[]
                {
                    "....pp..pp....",
                    "....oo..pP....",
                    "........oo....",
                },
                new[]
                {
                    "....pp..pp....",
                    "....pP..oo....",
                    "....oo........",
                },
            },
            [("villager", PersonView.Side)] = new[]
            {
                new[]
                {
                    ".....pPPp.....",
                    "....pP..Pp....",
                    "...oo...ooa...",
                },
                new[]
                {
                    ".....pPPp.....",
                    ".....opPp.....",
                    "......oooa....",
                },
            },
            [("villager", PersonView.Back)] = new[]
            {
                new[]
                {
                    "....pp..pp....",
                    "....oo..pP....",
                    "........oo....",
                },
                new[]
                {
                    "....pp..pp....",
                    "....pP..oo....",
                    "....oo........",
                },
            },
            [("elder", PersonView.Front)] = new[]
            {
                new[]
                {
                    "w.tTTUTTtTTt..",
                    "w...oo........",
                },
                new[]
                {
                    "w.tTTUTTtTTt..",
                    "w.......oo....",
                },
            },
            [("elder", PersonView.Side)] = new[]
            {
                new[]
                {
                    "...tTTTTUTT..w",
                    "....oo.oa....w",
                },
                new[]
                {
                    "...tTTTTUTT..w",
                    "......ooa....w",
                },
            },
            [("elder", PersonView.Back)] = new[]
            {
                new[]
                {
                    "..tTTtTTUTTt.w",
                    "....oo.......w",
                },
                new[]
                {
                    "..tTTtTTUTTt.w",
                    "........oo...w",
                },
            },
            [("queen", PersonView.Front)] = new[]
            {
                new[]
                {
                    "..tTTUTTTTTt..",
                    ".tYYYYYYYYYYt.",
                    "....oo........",
                },
                new[]
                {
                    "..tTTTTTUTTt..",
                    ".tYYYYYYYYYYt.",
                    "........oo....",
                },
            },
            [("queen", PersonView.Side)] = new[]
            {
                new[]
                {
                    "..tTTTTTUTTt..",
                    ".tYYYYYYYYYYt.",
                    "....oo.oa.....",
                },
                new[]
                {
                    "..tTTTTUTTTt..",
                    ".tYYYYYYYYYYt.",
                    "......ooa.....",
                },
            },
            [("queen", PersonView.Back)] = new[]
            {
                new[]
                {
                    "..tTTTTTUTTt..",
                    ".tYYYYYYYYYYt.",
                    "....oo........",
                },
                new[]
                {
                    "..tTTTUTTTTt..",
                    ".tYYYYYYYYYYt.",
                    "........oo....",
                },
            },
            [("king", PersonView.Front)] = new[]
            {
                new[]
                {
                    "..tTTUTTTTTt..",
                    ".tPPPPPPPPPPt.",
                    "....oo........",
                },
                new[]
                {
                    "..tTTTTTUTTt..",
                    ".tPPPPPPPPPPt.",
                    "........oo....",
                },
            },
            [("king", PersonView.Side)] = new[]
            {
                new[]
                {
                    "..tTTTTTUTTt..",
                    ".tPPPPPPPPPPt.",
                    "....oo.oa.....",
                },
                new[]
                {
                    "..tTTTTUTTTt..",
                    ".tPPPPPPPPPPt.",
                    "......ooa.....",
                },
            },
            [("king", PersonView.Back)] = new[]
            {
                new[]
                {
                    "..tTTTTTUTTt..",
                    ".tPPPPPPPPPPt.",
                    "....oo........",
                },
                new[]
                {
                    "..tTTTUTTTTt..",
                    ".tPPPPPPPPPPt.",
                    "........oo....",
                },
            },
            [("hero", PersonView.Front)] = new[]
            {
                new[]
                {
                    "..t.pp..pp.t..",
                    "....oo..pP....",
                    "........oo....",
                },
                new[]
                {
                    "..t.pp..pp.t..",
                    "....pP..oo....",
                    "....oo........",
                },
            },
            [("hero", PersonView.Side)] = new[]
            {
                new[]
                {
                    "..TTt.lIIl....",
                    ".tTt..pPPp....",
                    "..t..pP..Pp...",
                    "....oo...ooa..",
                },
                new[]
                {
                    "..TTt.lIIl....",
                    "..tTt.pPPp....",
                    "...t..opPp....",
                    ".......oooa...",
                },
            },
            [("hero", PersonView.Back)] = new[]
            {
                new[]
                {
                    "...tTTTTTtt...",
                    "....oo..pP....",
                    "........oo....",
                },
                new[]
                {
                    "...ttTTTTTt...",
                    "....pP..oo....",
                    "....oo........",
                },
            },
            [("girl", PersonView.Front)] = new[]
            {
                new[]
                {
                    "....oo..ss....",
                    "........oo....",
                },
                new[]
                {
                    "....ss..oo....",
                    "....oo........",
                },
            },
            [("girl", PersonView.Side)] = new[]
            {
                new[]
                {
                    ".....s..s.....",
                    "....oo..ooa...",
                },
                new[]
                {
                    ".....oss......",
                    "......ooa.....",
                },
            },
            [("girl", PersonView.Back)] = new[]
            {
                new[]
                {
                    "....oo..ss....",
                    "........oo....",
                },
                new[]
                {
                    "....ss..oo....",
                    "....oo........",
                },
            },
            [("demon", PersonView.Front)] = new[]
            {
                new[]
                {
                    "...PPPpPPPP...",
                    "..pPPPpPPPPp..",
                    "....oo........",
                },
                new[]
                {
                    "...PPPPpPPP...",
                    "..pPPPPpPPPp..",
                    "........oo....",
                },
            },
            [("demon", PersonView.Side)] = new[]
            {
                new[]
                {
                    "....PPPpPP....",
                    "...pPPPpPPp...",
                    "....oo.oa.....",
                },
                new[]
                {
                    "....PPpPPP....",
                    "...pPPpPPPp...",
                    "......ooa.....",
                },
            },
            [("demon", PersonView.Back)] = new[]
            {
                new[]
                {
                    "...PPPPpPPP...",
                    "..pPPPPpPPPp..",
                    "....oo........",
                },
                new[]
                {
                    "...PPPpPPPP...",
                    "..pPPPpPPPPp..",
                    "........oo....",
                },
            },
            [("guard", PersonView.Front)] = new[]
            {
                new[]
                {
                    "....pp..pp...w",
                    "....oo..pP...w",
                    "........oo...w",
                },
                new[]
                {
                    "....pp..pp...w",
                    "....pP..oo...w",
                    "....oo.......w",
                },
            },
            [("guard", PersonView.Side)] = new[]
            {
                new[]
                {
                    ".....pPPp....w",
                    "....pP..Pp...w",
                    "...oo...ooa..w",
                },
                new[]
                {
                    ".....pPPp....w",
                    ".....opPp....w",
                    "......oooa...w",
                },
            },
            [("guard", PersonView.Back)] = new[]
            {
                new[]
                {
                    "w...pp..pp....",
                    "w...oo..pP....",
                    "w.......oo....",
                },
                new[]
                {
                    "w...pp..pp....",
                    "w...pP..oo....",
                    "w...oo........",
                },
            },
        };

        // The step a walker is on (1 or 2, 0 standing): one step a bob (WorldView bobs |sin(phase)|), so a foot comes
        // down each time the body does.
        public static int WalkStep(bool walking, float phase) => walking ? 1 + (int)Math.Floor(phase / Math.PI) % 2 : 0;

        // Whether the look has its own legs for walking seen that way.
        public static bool Walks(string look, PersonView view)
        {
            string name = LookName(look);
            return WalkLegs.ContainsKey((name, HasView(name, view) ? view : PersonView.Front));
        }

        // The way to show someone who moved by (dx, dy) (y up the screen): mostly up or down the screen from the back or
        // the front, mostly across it from the side; still, from the front.
        public static PersonView ViewOf(float dx, float dy, bool walking)
        {
            if (!walking) return PersonView.Front;
            if (Math.Abs(dy) > Math.Abs(dx)) return dy > 0 ? PersonView.Back : PersonView.Front;
            return PersonView.Side;
        }

        // Whether the look has its own drawing seen that way.
        public static bool HasView(string look, PersonView view) => view switch
        {
            PersonView.Side => SideLooks.ContainsKey(LookName(look)),
            PersonView.Back => BackLooks.ContainsKey(LookName(look)),
            _ => true,
        };

        static string[] LookRows(string look, PersonView view) => view switch
        {
            PersonView.Side when SideLooks.TryGetValue(look, out var side) => side,
            PersonView.Back when BackLooks.TryGetValue(look, out var back) => back,
            _ => FrontRows(look),
        };
    }
}
