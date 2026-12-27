using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The druid's forms as bodies of their own (Docs/ClassW2/druid.md "그림"): a silver wolf, a big round bear, an
    // old treant and a horned dragon, each drawn from the side, the front and the back with two steps. The side is
    // drawn facing right (the view flips it). Every beast wears the druid's leaves — a green mane, a mossy back, a
    // crown of leaves, a green crest — so a shifted druid is never taken for a wild beast or a ranger's wolf.
    static partial class DruidFormArt
    {
        public const int Steps = 2;

        public static bool Has(int form) => form >= DruidForms.Wolf && form <= DruidForms.Dragon;

        // How tall the body stands, in pixels (where the health bar goes).
        public static int Tall(int form) => form switch
        {
            DruidForms.Wolf => 14,
            DruidForms.Bear => 18,
            DruidForms.Treant => 23,
            DruidForms.Dragon => 21,
            _ => 18,
        };

        static readonly Rgba Line = Rgba.Hex("#1A1420");

        static readonly Dictionary<char, Rgba> WolfColors = new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#EEF2F8"), ['M'] = Rgba.Hex("#A9B4C6"), ['m'] = Rgba.Hex("#75819A"), ['d'] = Rgba.Hex("#4A546C"),
            ['g'] = Rgba.Hex("#7CCB4E"), ['G'] = Rgba.Hex("#3F7A26"), ['e'] = Rgba.Hex("#E4FF5C"), ['n'] = Rgba.Hex("#20242C"),
        };

        static readonly Dictionary<char, Rgba> BearColors = new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#B88A58"), ['M'] = Rgba.Hex("#80552F"), ['m'] = Rgba.Hex("#5A3A20"), ['d'] = Rgba.Hex("#38240F"),
            ['g'] = Rgba.Hex("#7CCB4E"), ['G'] = Rgba.Hex("#3F7A26"), ['c'] = Rgba.Hex("#E6CFA4"), ['e'] = Rgba.Hex("#E4FF5C"),
            ['n'] = Rgba.Hex("#20181A"),
        };

        static readonly Dictionary<char, Rgba> TreantColors = new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#C0905A"), ['M'] = Rgba.Hex("#8E6238"), ['m'] = Rgba.Hex("#604024"), ['d'] = Rgba.Hex("#2E1C0E"),
            ['g'] = Rgba.Hex("#6FB848"), ['G'] = Rgba.Hex("#3A6A20"), ['h'] = Rgba.Hex("#C4EC78"), ['e'] = Rgba.Hex("#FFE860"),
        };

        static readonly Dictionary<char, Rgba> DragonColors = new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#F48A60"), ['M'] = Rgba.Hex("#CC4038"), ['m'] = Rgba.Hex("#8C2430"), ['d'] = Rgba.Hex("#561420"),
            ['c'] = Rgba.Hex("#F4DC8C"), ['C'] = Rgba.Hex("#C89A44"), ['y'] = Rgba.Hex("#FFF0A8"), ['w'] = Rgba.Hex("#F0A048"),
            ['x'] = Rgba.Hex("#B8562C"), ['g'] = Rgba.Hex("#7CCB4E"), ['G'] = Rgba.Hex("#3F7A26"), ['e'] = Rgba.Hex("#E4FF5C"),
            ['n'] = Rgba.Hex("#30101A"),
        };

        // ---- Wolf: silver, a leaf-green mane down the back and a green tail tip. ----
        static readonly string[] WolfSide =
        {
            "...............L.L..",
            "..............gMLML.",
            ".............ggMMMM.",
            "G...........GgMMeMMM",
            "gG.........GggMMMMMn",
            "mg..ggGgggGggMMMLLL.",
            "mMMMMgggGggMMMMmL...",
            ".mMMMMMMMMMMMMMm....",
            "..MMMMMMMMMMMMMm....",
            "..mMMmLLLLLmMMm.....",
            "..mMdd.....mMdd.....",
            "..mM.d.....mM.d.....",
            "..mL.d.....mL.d.....",
        };

        static readonly string[] WolfSideStep =
        {
            ".mMm.dd...mMm.dd....",
            ".mM...d..mM....d....",
            "mL....d..L.....dd...",
        };

        static readonly string[] WolfFront =
        {
            ".LL......LL.",
            ".LML....LML.",
            ".MMMMMMMMMM.",
            ".MMMMMMMMMM.",
            ".MeeMMMMeeM.",
            ".MMMLLLLMMM.",
            "ggMMLnnLMMgg",
            "GggLLLLLLggG",
            ".GggMMMMggG.",
            ".mMMMMMMMMm.",
            ".mMMmLLmMMm.",
            ".mMm....mMm.",
            ".mLm....mLm.",
        };

        static readonly string[] WolfFrontStep =
        {
            ".mMm....mLm.",
            ".mLm........",
        };

        static readonly string[] WolfBack =
        {
            ".LL......LL.",
            ".LML....LML.",
            ".MMMMMMMMMM.",
            ".MMMMggMMMM.",
            ".MMMgGGgMMM.",
            "ggMMMggMMMgg",
            "GgggGggGgggG",
            ".mMMMggMMMm.",
            ".mMMMGgMMMm.",
            ".mMMMggMMMm.",
            ".mMmMMMMmMm.",
            ".mMm.MM.mMm.",
            ".mLm.gG.mLm.",
        };

        static readonly string[] WolfBackStep =
        {
            ".mMm.MM.mLm.",
            ".mLm..gG....",
        };

        // ---- Bear: twice the wolf, round, moss over the shoulders. ----
        static readonly string[] BearSide =
        {
            "...............mm..mm.",
            "......gggggg..mMMMMMm.",
            "....ggGggGgggMMMMMMMM.",
            "...gGgMMMMggMMMMMMeMM.",
            "..gMMMMMMMMMMMMMMMMccc",
            ".mMMMMMMMMMMMMMMMMcccn",
            ".mMMMMMMMMMMMMMMMMLcc.",
            "mMMMMMMMMMMMMMMMMm....",
            "mMMMMMMMMMMMMMMMMm....",
            "mMMMMMMMMMMMMMMMm.....",
            "mMMMMMLLLLLMMMMMm.....",
            ".mMMMmLLLLLmMMMm......",
            ".mMMMm.....mMMMm......",
            ".mMMm......mMMm.......",
            ".mMMm......mMMm.......",
            ".dddd......dddd.......",
        };

        static readonly string[] BearSideStep =
        {
            "mMMMm.......mMMMm.....",
            "mMMm.........mMMm.....",
            "mMMm.........mMMm.....",
            "dddd.........dddd.....",
        };

        static readonly string[] BearFront =
        {
            ".mm..........mm.",
            "mMLm........mLMm",
            "mMMMMMMMMMMMMMMm",
            ".mMMMMMMMMMMMMm.",
            "..MMeeMMMMeeMM..",
            "..MMMMccccMMMM..",
            ".gMMMccnnccMMMg.",
            "ggGMMccccccMMGgg",
            "gGggMMMMMMMMggGg",
            "MMGggMMMMMMggGMM",
            "MMMMMMLLLLMMMMMM",
            "MMMMMLLLLLLMMMMM",
            "mMMMMLLLLLLMMMMm",
            "mMMMMMLLLLMMMMMm",
            ".mMMMMmmmmMMMMm.",
            ".mMMMm....mMMMm.",
            ".dddd......dddd.",
        };

        static readonly string[] BearFrontStep =
        {
            ".mMMMm....dddd..",
            ".dddd...........",
        };

        static readonly string[] BearBack =
        {
            ".mm..........mm.",
            "mMLm........mLMm",
            "mMMMMMMMMMMMMMMm",
            ".mMMMMMMMMMMMMm.",
            "..MMMMMMMMMMMM..",
            "..MMMMMMMMMMMM..",
            ".gMMMMggggMMMMg.",
            "ggGgMggGGggMgGgg",
            "gGggGgggggGgggGg",
            "MMGggGgGGgGggGMM",
            "MMMMMggGGggMMMMM",
            "MMMMMMMggMMMMMMM",
            "mMMMMMMMMMMMMMMm",
            "mMMMMMMmmMMMMMMm",
            ".mMMMMmmmmMMMMm.",
            ".mMMMm....mMMMm.",
            ".dddd......dddd.",
        };

        // ---- Treant: a trunk with two glowing eyes, branch arms, root feet and a crown of leaves. ----
        static readonly string[] TreantCrown =
        {
            ".......hggg.hgg.......",
            ".....hgggGgggggGg.....",
            "...hgggGggghgggggGg...",
            "..hggGggggGggghggggG..",
            ".hgggggGgggggGggggGgG.",
            ".gGgghggggGgggggGgggG.",
            "..GggggGgggghgGggggG..",
            "...GGgggGggGgggGgGG...",
        };

        static readonly string[] TreantFront =
        {
            ".m...GGmMMMMMMmGG...m.",
            ".mm...mLMMMMMMm...mm..",
            "..mm..mLeeMMeeMm.mm...",
            "...mmmmLMMMMMMMmmm....",
            "....mmmLMdddMMmmm.....",
            "......mLMMddMMm.......",
            "......mLMMMMMMm.......",
            "......mLMMmMMMm.......",
            "......mLMMMMmMm.......",
            ".....mmLMmMMMMmm......",
            "....mMmLMMMMMMmMm.....",
            "...mMm.mMMm.mMm.mMm...",
            "..mm...mm....mm...mm..",
        };

        static readonly string[] TreantSide =
        {
            ".....GGmMMMMMMmGG.....",
            "......mLMMMMMMm.......",
            "......mLMMeeMeem..mm..",
            "......mLMMMMMMMmmmm...",
            "......mLMMMdddMmm.....",
            "......mLMMMMddm.......",
            ".....mmLMMMMMMm.......",
            "....mm.LMMmMMMm.......",
            "...mm.mLMMMMmMm.......",
            ".....mmLMmMMMMmm......",
            "....mMmLMMMMMMmMm.....",
            "...mMm.mMMm.mMm.mMm...",
            "..mm...mm....mm...mm..",
        };

        static readonly string[] TreantBack =
        {
            ".m...GGmMMMMMMmGG...m.",
            ".mm...mMMMgMMLm...mm..",
            "..mm..mMMgGgMLm..mm...",
            "...mmmmMMMgMMLmmmm....",
            "....mmmMMMMMMLmmm.....",
            "......mMmMMMMLm.......",
            "......mMMMMmMLm.......",
            "......mMMMMMMLm.......",
            "......mMMgMMMLm.......",
            ".....mmMgGgMMLmm......",
            "....mMmMMgMMMLmMm.....",
            "...mMm.mMMm.mMm.mMm...",
            "..mm...mm....mm...mm..",
        };

        static readonly string[] TreantStep =
        {
            "..mMm..mMMm.mMm..mMm..",
            ".mm....mm....mm....mm.",
        };

        // ---- Dragon: red, gold horns and belly, two wings, the druid's green crest down the neck. ----
        static readonly string[] DragonSide =
        {
            "......mmm...................",
            "....mmwwwmm...........y.y...",
            "...mwwwwwwwmm.........yMyM..",
            "..mwwxwwwxwwwm.......gMMMMM.",
            "..mwxwwwxwwwwwm.....gMMMeMMM",
            ".mwwxwwwxwwwxwm....gGMMMMMMn",
            ".mwxwwwxwwwxwwm...gGMMMcLLL.",
            ".mwxw.wxww.wxwm..gGMMMcc....",
            ".mxw..wxw..wxmm.gGMMMcc.....",
            "..m...mw...mMMMMMMMMMcc.....",
            "..........gMMMMMMMMMccc.....",
            ".........gMMMMMMMMMcccc.....",
            "d.......gMMMMMMMMMMcccc.....",
            "md.....mMMMMMMMMMMcccc......",
            ".mm...mMMMMMMMMMMmccc.......",
            "..mMMMMMMMmMMMmMMMm.........",
            "...mMMMmm..mMMm.mMMm........",
            "...........mMm...mMm........",
            "...........yyy...yyy........",
        };

        // The wings on the down beat (rows 0-9) and the other step (the last four rows).
        static readonly string[] DragonSideBeat =
        {
            "............................",
            "......................y.y...",
            "......................yMyM..",
            ".....................gMMMMM.",
            "...mmmmmm...........gMMMeMMM",
            ".mmwwwwwwmmm.......gGMMMMMMn",
            "mwwxwwwxwwwwmm....gGMMMcLLL.",
            "mwxwwwxwwwxwwwm..gGMMMcc....",
            ".mwwxwwwxwwwxmm.gGMMMcc.....",
            "..mmmwxmmwxmMMMMMMMMMcc.....",
        };

        static readonly string[] DragonSideStep =
        {
            "..mMMMMMMMmMMMmMMMm.........",
            "...mMMMmm.mMMm...mMMm.......",
            "..........mMm.....mMm.......",
            "..........yyy.....yyy.......",
        };

        static readonly string[] DragonFront =
        {
            "........y........y........",
            "..m.....yy......yy.....m..",
            ".mwm....yMMMMMMMMy....mwm.",
            ".mwwm...MMMMMMMMMM...mwwm.",
            "mwwwwm..MeeMMMMeeM..mwwwwm",
            "mwxwwwm.MMMMMMMMMM.mwwwxwm",
            "mwxwwwwmmMMLnnLMMmmwwwwxwm",
            "mwxwwxwwmgMMLLMMgmwwxwwxwm",
            "mwxwwxwwwmgGMMGgmwwwxwwxwm",
            ".mxwwxwwmMMccccMMmwwxwwxm.",
            ".mw.wxwmMMccccccMMmwxw.wm.",
            "..m..wmMMMcCccCcMMMmw..m..",
            ".....m.MMMccccccMMM.m.....",
            ".......mMMMcCCcMMMm.......",
            ".......mMMMmccmMMMm.......",
            ".......mMMm....mMMm.......",
            ".......yyy......yyy.......",
        };

        static readonly string[] DragonBack =
        {
            "........y........y........",
            "..m.....yy......yy.....m..",
            ".mwm....yMMMggMMMy....mwm.",
            ".mwwm...MMMMgGMMMM...mwwm.",
            "mwwwwm..MMMMggMMMM..mwwwwm",
            "mwxwwwm.MMMMGgMMMM.mwwwxwm",
            "mwxwwwwmmMMMggMMMmmwwwwxwm",
            "mwxwwxwwmMMMgGMMMmwwxwwxwm",
            "mwxwwxwwwmMMggMMmwwwxwwxwm",
            ".mxwwxwwmMMMGgMMMmwwxwwxm.",
            ".mw.wxwmMMMMggMMMMmwxw.wm.",
            "..m..wmMMMMMMMMMMMMmw..m..",
            ".....m.MMMMMMMMMMMM.m.....",
            ".......mMMMMmmMMMMm.......",
            ".......mMMMmMMmMMMm.......",
            ".......mMMm.mm.mMMm.......",
            ".......yyy..md..yyy.......",
        };

        // Front and back on the down beat: the wings folded lower (rows 1-11 of the two outer sixths).
        static readonly string[] DragonStep =
        {
            ".......mMMm....mMMm.......",
            ".......yyy.....mMMm.......",
        };

        // A form's body: side (facing right), front or back, at a step (0 or 1). Outlined, feet on the last row but
        // one, centred.
        public static PixelImage Draw(int form, Look look, int step)
        {
            bool second = (step & 1) == 1;
            bool front = look == Look.Down, back = look == Look.Up;
            string[] rows;
            Dictionary<char, Rgba> colors;
            switch (form)
            {
                case DruidForms.Wolf:
                    colors = WolfColors;
                    rows = front ? Ending(WolfFront, second ? WolfFrontStep : null)
                        : back ? Ending(WolfBack, second ? WolfBackStep : null)
                        : Ending(WolfSide, second ? WolfSideStep : null);
                    break;
                case DruidForms.Bear:
                    colors = BearColors;
                    rows = front ? Ending(BearFront, second ? BearFrontStep : null)
                        : back ? Ending(BearBack, second ? BearFrontStep : null)
                        : Ending(BearSide, second ? BearSideStep : null);
                    break;
                case DruidForms.Treant:
                    colors = TreantColors;
                    // The crown sways a pixel on the second step.
                    var crown = second ? TreantCrown.Select(r => "." + r.Substring(0, r.Length - 1)).ToArray() : TreantCrown;
                    rows = crown.Concat(Ending(front ? TreantFront : back ? TreantBack : TreantSide, second ? TreantStep : null)).ToArray();
                    break;
                case DruidForms.Dragon:
                    colors = DragonColors;
                    if (front || back)
                    {
                        rows = Ending(front ? DragonFront : DragonBack, second ? DragonStep : null);
                        if (second) rows = WingsDown(rows);
                    }
                    else
                    {
                        rows = Ending(DragonSide, second ? DragonSideStep : null);
                        if (second) rows = DragonSideBeat.Concat(rows.Skip(DragonSideBeat.Length)).ToArray();
                    }
                    break;
                default:
                    throw new ArgumentException($"No body for form {form}.");
            }
            return PixelImage.FromRows(colors, rows).Outlined(Line);
        }

        // The rows with the last ones replaced (a step's legs).
        static string[] Ending(string[] rows, string[] last)
        {
            if (last == null) return rows;
            var result = (string[])rows.Clone();
            for (int i = 0; i < last.Length; i++) result[rows.Length - last.Length + i] = last[i];
            return result;
        }

        // A front or back dragon's wings a beat lower: the outer eight columns of each side moved down two rows.
        static string[] WingsDown(string[] rows)
        {
            const int Wing = 8, Down = 2, Rows = 12;
            var cells = rows.Select(r => r.ToCharArray()).ToArray();
            int width = rows[0].Length;
            for (int y = Rows + Down - 1; y >= 0; y--)
            {
                for (int x = 0; x < width; x++)
                {
                    if (x >= Wing && x < width - Wing) continue;
                    cells[y][x] = y >= Down && y - Down < Rows ? rows[y - Down][x] : '.';
                }
            }
            return cells.Select(c => new string(c)).ToArray();
        }

        // The body on a canvas with its feet at (FeetX, FeetY), as the hero's is (Sprites.Anchored cuts it out).
        public const int FeetX = 24, FeetY = 40;

        public static PixelImage Canvas(int form, Look look, int step)
        {
            var body = Draw(form, look, step);
            var canvas = new PixelImage(FeetX * 2, FeetY + 2);
            canvas.Draw(body, FeetX - body.Width / 2, FeetY + 1 - body.Height);
            return canvas;
        }
    }
}
