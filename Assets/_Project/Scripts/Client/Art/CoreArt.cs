using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // The cores' icons (Docs/CraftingCombos.md): a boss's is a round gem held by four gold claws with its boss's mark inside, so
    // it is not taken for the plain gems its trophies are; an elite's is the thing its name says. Null for any other id.
    static class CoreArt
    {
        const int Orb = 15, Middle = 7;

        // The marks, seven by seven: w bright, d dark.
        static readonly Dictionary<string, string[]> Marks = new Dictionary<string, string[]>
        {
            // A warden's helm with its slit.
            ["core_cave_warden"] = new[] { ".wwwww.", "wwwwwww", "wdddddw", "wwwdwww", "wwwdwww", ".wwdww.", "..w.w.." },
            // Two jaws about to close.
            ["core_antlion"] = new[] { ".ww.ww.", "ww...ww", "wd...dw", "ww...ww", ".wd.dw.", ".ww.ww.", "..w.w.." },
            // A cut crystal.
            ["core_crystal_queen"] = new[] { "...w...", "..www..", ".wwdww.", "wwdddww", ".wwdww.", "..www..", "...w..." },
            // A general's crossed blades.
            ["core_mad_general"] = new[] { "w.....w", "ww...ww", ".ww.ww.", "..www..", ".ww.ww.", "dw...wd", "wd...dw" },
            // Two waves.
            ["core_tide_serpent"] = new[] { ".......", ".ww..w.", "w..ww.w", ".......", ".ww..w.", "w..ww.w", "......." },
            // A crown.
            ["core_crown_wraith"] = new[] { ".......", "w..w..w", "ww.w.ww", "wwwwwww", "wdwdwdw", "wwwwwww", "......." },
            // A flame.
            ["core_lava_titan"] = new[] { "...w...", "..ww...", "..wwww.", ".wwdww.", ".wdddww", ".wdddw.", "..www.." },
            // A curved fang.
            ["core_vein_eater"] = new[] { ".wwww..", "..wwww.", "...wwww", "...wdww", "...wdw.", "..wdw..", ".www..." },
            // A cherry blossom.
            ["core_shrine_samurai"] = new[] { "..w.w..", ".wwwww.", "ww.d.ww", "wwdddww", ".w.d.w.", ".wwwww.", "..w.w.." },
            // A hole with a ring about it.
            ["core_void_lord"] = new[] { "..www..", ".w...w.", "w..d..w", "w.ddd.w", "w..d..w", ".w...w.", "..www.." },
            // A rivet's square head.
            ["core_black_knight"] = new[] { "wwwwwww", "w.....w", "w.www.w", "w.wdw.w", "w.www.w", "w.....w", "wwwwwww" },
            // A web.
            ["core_silk_mother"] = new[] { "w..w..w", ".w.w.w.", "..www..", "wwwdwww", "..www..", ".w.w.w.", "w..w..w" },
            // A torn banner.
            ["core_plague_marshal"] = new[] { "wwwwww.", "wdwwww.", "wwwdww.", "wwwwww.", "ww.w.w.", "w......", "w......" },
            // A gear.
            ["core_royal_colossus"] = new[] { "..w.w..", ".wwwww.", "www.www", ".w.d.w.", "www.www", ".wwwww.", "..w.w.." },
            // The left half of a mask.
            ["core_gate_twins"] = new[] { "...wwww", "..wwwww", ".wwwwww", ".wddwww", ".wwwwww", "..wwwww", "...wwww" },
            // Its right half.
            ["core_gate_twins_ember"] = new[] { "wwww...", "wwwww..", "wwwwww.", "wwwddw.", "wwwwww.", "wwwww..", "wwww..." },
            // A crest with the sun coming up.
            ["core_hero_kyle"] = new[] { "wwwwwww", "w..w..w", "w.www.w", "wwwdwww", "wdddddw", ".wdddw.", "..www.." },
            // A scepter broken in two.
            ["core_old_demon_king"] = new[] { ".www...", "wwdww..", ".www...", "..w....", "......w", "....ww.", ".....ww" },
            // Baleen, hanging.
            ["core_void_devourer"] = new[] { "wwwwwww", "wdwdwdw", "w.w.w.w", "w.w.w.w", "w.w.w.w", "..w.w.w", "....w.w" },
            // A feather.
            ["core_fallen_apostle"] = new[] { ".....ww", "...wwdw", "..wwdw.", ".wwdww.", ".wdww..", ".dww...", "w......" },
            // A falling star.
            ["core_red_dragon"] = new[] { "w......", ".w..w..", "..w.w..", "...www.", ".wwwwww", "...www.", "...w.w." },
            // Three heads on their necks.
            ["core_black_hydra"] = new[] { ".w.w.w.", "wwwwwww", ".w.w.w.", ".w.w.w.", ".ww.ww.", "..www..", "...w..." },
        };

        static string[] OrbRows(string[] mark)
        {
            var rows = new string[Orb];
            for (int y = 0; y < Orb; y++)
            {
                var row = new char[Orb];
                for (int x = 0; x < Orb; x++)
                {
                    int dx = x - Middle, dy = y - Middle;
                    float far = (float)Math.Sqrt(dx * dx + dy * dy);
                    int mx = dx + 3, my = dy + 3;
                    char c = far > 6.4f ? '.' : far > 5.3f ? (dx + dy < -3 ? 'L' : dx + dy > 3 ? 'D' : 'm') : dx + dy < -4 ? 'L' : dx + dy > 4 ? 'm' : 'M';
                    if (c != '.' && mx >= 0 && mx < 7 && my >= 0 && my < 7 && mark[my][mx] != '.') c = mark[my][mx];
                    // The claws, on the slants.
                    if (Math.Abs(dx) == Math.Abs(dy) && Math.Abs(dx) >= 4 && Math.Abs(dx) <= 5) c = dy < 0 ? 'g' : 'G';
                    row[x] = c;
                }
                rows[y] = new string(row);
            }
            return rows;
        }

        // ---- The elites' things ----

        static readonly Dictionary<string, string[]> Things = new Dictionary<string, string[]>
        {
            // A sinew wound into a loop.
            ["core_swift"] = new[]
            {
                "...LLLL.....",
                "..LMMMMm....",
                ".LMm..mMm...",
                ".LM....Mm.L.",
                ".LMm..mMmLM.",
                "..LMMMMmLMm.",
                "...mmmmLMm..",
                "......LMm...",
                ".LL..LMm....",
                ".MMLLMm.....",
                "..mMMm......",
            },
            // A ridged shell.
            ["core_tough"] = new[]
            {
                "....LLLL....",
                "..LLMMMMmm..",
                ".LMMdMMdMMm.",
                ".LMdMMMMdMm.",
                "LMMdMMMMdMMd",
                "LMdMMMMMMdMd",
                "LMdMMwwMMdMd",
                "mMdMMMMMMdmd",
                ".mMdMMMMdmd.",
                "..mmmmmmdd..",
            },
            // A fang, its root bound in gold.
            ["core_fierce"] = new[]
            {
                "..gggggg....",
                "..GGGGGG....",
                "..LwwMMm....",
                "..LwwMMm....",
                "..LwMMMm....",
                "...LwMMm....",
                "...LwMMmm...",
                "....LMMMm...",
                "....LMMMm...",
                ".....LMMm...",
                "......LMm...",
                ".......mm...",
            },
            // Teeth and beads on a cord.
            ["core_swarm"] = new[]
            {
                "...dddddd...",
                "..d......d..",
                ".d........d.",
                ".M........M.",
                ".m........m.",
                ".d........d.",
                "..M......M..",
                "..mdM..Mdm..",
                "...wmMMmw...",
                "...w.ww.w...",
                ".....ww.....",
                ".....w......",
            },
            // A coal alight in its cracks.
            ["core_fire"] = new[]
            {
                ".....M......",
                "...M.LM.....",
                "...LMLM.M...",
                "..kkLwkkM...",
                ".kKkMwkKkk..",
                "kKkkLMkkKkk.",
                "kkMLMkkMLkk.",
                "kkkMkkLMkkk.",
                ".kkkkMLkkk..",
                "..kkkMkkk...",
            },
            // A block of ice with a snowflake in it.
            ["core_frost"] = new[]
            {
                "..LLLLLLLL..",
                ".LLLLLLLLMm.",
                "LLLLLLLLMmm.",
                "MMMwMMMMmmm.",
                "MwMwMwMMmmm.",
                "MMwwwMMMmmm.",
                "MwwwwwMMmmm.",
                "MMwwwMMMmmd.",
                "MwMwMwMMmd..",
                "MMMwMMMMd...",
                "mmmmmmmm....",
            },
            // A shield's iron boss: a round stud on a plate.
            ["core_guard"] = new[]
            {
                "..LLLLLLLL..",
                ".LMMMMMMMMm.",
                ".LMgMLLMgMm.",
                ".LMMLwMmMMm.",
                ".LMLwMMmdMm.",
                ".LMMMMmmdMm.",
                ".LMMmmmdMMm.",
                "..LMMddMMm..",
                "..LMgMMgMm..",
                "...LMMMMm...",
                "....LMMm....",
                ".....mm.....",
            },
            // A horn pipe, split at its end.
            ["core_summon"] = new[]
            {
                ".........LL.",
                "........LwM.",
                ".......LwMm.",
                "......LMMmdd",
                ".....LMMm.Lm",
                "....gGMm.LMm",
                "...LMgGmLMm.",
                "..LMMdmMMm..",
                ".gGMdMmmm...",
                ".LgGmdd.....",
                "LMMmd.......",
                ".mmd........",
            },
            // The elites' mark: a seal with a beast's claw on it, on a ribbon.
            ["elite_mark"] = new[]
            {
                "..rr....rr..",
                "..rRr..rRr..",
                "...rRrrRr...",
                "....gggg....",
                "...gLLMMG...",
                "..gLdMdMdG..",
                "..gLdMdMdG..",
                "..gMdMdMdG..",
                "..gMMdMdMG..",
                "...GMMMmG...",
                "....GGGG....",
            },
        };

        // As cores.csv has them.
        static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            ["core_cave_warden"] = "#E0A93C", ["core_antlion"] = "#D8B46A", ["core_crystal_queen"] = "#C88CF0", ["core_mad_general"] = "#B83A4A",
            ["core_tide_serpent"] = "#4AB8D8", ["core_crown_wraith"] = "#6E7ED8", ["core_lava_titan"] = "#F0702A",
            ["core_vein_eater"] = "#B8743A", ["core_shrine_samurai"] = "#F29AB8", ["core_void_lord"] = "#8A4AE0",
            ["core_black_knight"] = "#7A8494", ["core_silk_mother"] = "#E8E0D0", ["core_plague_marshal"] = "#9AB83A",
            ["core_royal_colossus"] = "#C8A85A", ["core_gate_twins"] = "#DCE8F4", ["core_gate_twins_ember"] = "#B86A52",
            ["core_hero_kyle"] = "#F4D878", ["core_old_demon_king"] = "#B0305A", ["core_void_devourer"] = "#3E8C9C",
            ["core_fallen_apostle"] = "#6A6AA0", ["core_red_dragon"] = "#E8402E", ["core_black_hydra"] = "#3E6A5A",
            ["core_swift"] = "#8AD86A", ["core_tough"] = "#A08A6A", ["core_fierce"] = "#D83A3A", ["core_swarm"] = "#C8A04A",
            ["core_fire"] = "#F0862A", ["core_frost"] = "#9AD8F0", ["core_guard"] = "#8A9AB8", ["core_summon"] = "#C890D8", ["elite_mark"] = "#E8DCC0",
        };

        public static PixelImage Draw(string id)
        {
            string[] rows = Marks.TryGetValue(id, out var mark) ? OrbRows(mark) : Things.TryGetValue(id, out var thing) ? thing : null;
            if (rows == null) return null;
            var ramp = Ramp.Of(Colors[id]);
            var colors = new Dictionary<char, Rgba>
            {
                ['L'] = ramp.Light, ['M'] = ramp.Main, ['m'] = ramp.Shade, ['d'] = ramp.Dark, ['D'] = ramp.Dark,
                ['w'] = Rgba.Hex("#FFF8E4"), ['g'] = Rgba.Hex("#F2CC5C"), ['G'] = Rgba.Hex("#A8782C"),
                ['k'] = Rgba.Hex("#3A3034"), ['K'] = Rgba.Hex("#5C4E50"), ['r'] = Rgba.Hex("#B83A4A"), ['R'] = Rgba.Hex("#E0606A"),
            };
            return PixelImage.FromRows(colors, rows: rows).Outlined(Rgba.Hex("#15100E"));
        }
    }
}
