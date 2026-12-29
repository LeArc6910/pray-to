using System.Collections.Generic;

namespace Game.Client
{
    // The monsters of the great star's sites (2026-12-29, Docs/LevelCap60.md LC7), M sized like the first star's: a seer's
    // eye hung in a gold ring, a lion whose mane is a sun's corona, a golem of orichalcum round a star core, and a slime
    // that swallowed nuggets of it. All sunlit gold, night blue in their shadows, so they read apart from the first star's
    // silver and the abyss's violet.
    static partial class CreatureArt
    {
        // A star seer (M): a wide white eye with a night-blue iris, in a gold ring that turns round it, a pendulum under it.
        // Seen from behind only its lids show.
        static readonly string[][] StarSeer =
        {
            new[]
            {
                "......yy......",
                "....mMMMMm.y..",
                "...MLLLLLLMYy.",
                "..MLjjjjjjLMY.",
                ".yMjjiiiijjMY.",
                "yYLjiiekiijLy.",
                "yYLjiikkiijL..",
                "yYMjjiiiijjM..",
                ".YYMjjjjjjLm..",
                ".yYYMLLLLMm...",
                "...yYYMMmm....",
                "......yY......",
                "......LM......",
                ".......d......",
            },
            new[]
            {
                "......yy......",
                "..y.mMMMMm....",
                ".yYMLLLLLLM...",
                ".YMLjjjjjjLM..",
                ".YMjjiiiijjMy.",
                ".yLjiiekiijLYy",
                "..LjiikkiijLYy",
                "..MjjiiiijjMYy",
                "..mLjjjjjjMYY.",
                "...mMLLLLMYYy.",
                "....mmMMYYy...",
                "......Yy......",
                ".......ML.....",
                "........d.....",
            },
        };

        // A star lion (M): a tawny body, long legs, a tail with a tuft of fire, and round its face a mane of sun rays
        // that flicker between the frames.
        static readonly string[][] StarLion =
        {
            new[]
            {
                "..........y..y...",
                ".........yYyyY.y.",
                "y........YrYYrYY.",
                "Yy......yYLLLLrY.",
                ".Y.......rLMMMMLy",
                ".m......YYMeMMeMY",
                ".m.LLLLLLrMMbbbM.",
                "..mMMMMMMYrbbkbr.",
                "..MMMMMMMYYrbbrY.",
                "..MMMMMMMMrYYrY..",
                "..mMMmmmmMMMry...",
                "..MMm....mMMm....",
                "..Mm.m...MM.m....",
                "..Mm.mm..Mm.mm...",
                "..bb.bb..bb.bb...",
            },
            new[]
            {
                ".........y..y....",
                "........yYyYYyy..",
                ".y......YYrYrYYy.",
                "yY.......rLLLLrY.",
                ".Y......YYLMMMMLy",
                "..m.....yrMeMMeMY",
                "..mLLLLLLYMMbbbMy",
                "..mMMMMMMrYbbkbr.",
                "..MMMMMMMYrrbbrY.",
                "..MMMMMMMMYrYYry.",
                "..mMMmmmmMMMYy...",
                "...MMm...mMMm....",
                "...mMm....MMm....",
                "...mMm....mMm....",
                "...bbb....bbb....",
            },
        };

        // An orichalcum golem (M): slabs of gold ore on dark rock, a star core burning in its chest and in its eyes, fists
        // to the floor. It rocks from foot to foot.
        static readonly string[][] OrichalcumGolem =
        {
            new[]
            {
                ".....LLLLLL.....",
                "....LMMMMMMm....",
                "....Mggmmggm....",
                "....mMMMMMMd....",
                ".LLLKmmmmmmKLLL.",
                "LwMMMLMMMMMLMMMm",
                "MMMmMMMGGMMMMMmm",
                "mMmKMMGggGMMKMmd",
                ".Kd.MGgwwgGm.dK.",
                "LMm.mMGggGMm.LMm",
                "MMMm.mMGGMd.LMMm",
                "MMmm.KmmmmK.MMmd",
                "mmd.LMMKKMMm.mmd",
                "....MMm..MMm....",
                "....mmd..mmd....",
            },
            new[]
            {
                "................",
                ".....LLLLLL.....",
                "....LMMMMMMm....",
                "....Mggmmggm....",
                ".LLLmMMMMMMdLLL.",
                "LwMMMLmmmmmLMMMm",
                "MMMmMMMGGMMMMMmm",
                "mMmKMMGggGMMKMmd",
                ".Kd.MGgwwgGm.dK.",
                ".LMmmMGggGMmLMm.",
                ".MMMmmMGGMdLMMm.",
                ".MMmmKmmmmKMMmd.",
                "..mdLMMKKMMmmd..",
                "...LMMm..MMMm...",
                "...mmmd..mmmd...",
            },
        };

        // A gilded slime (M): the cave slime in gold, nuggets afloat inside it that catch the light in turn.
        static string[] GildedSlime(int frame)
        {
            var g = Canvas(14, 11);
            Dome(g, 0, 1, 14, 10);
            foreach (int x in new[] { 4, 9 })
            {
                Set(g, 5, x, 'e');
                Set(g, 6, x, 'e');
            }
            var nuggets = frame == 0 ? new[] { (2, 7), (6, 8), (11, 7), (7, 3) } : new[] { (2, 8), (7, 8), (11, 6), (8, 3) };
            for (int i = 0; i < nuggets.Length; i++)
            {
                bool lit = (i + frame) % 2 == 0;
                Set(g, nuggets[i].Item2, nuggets[i].Item1, lit ? 'w' : 'y');
                Set(g, nuggets[i].Item2, nuggets[i].Item1 + 1, 'y');
                Set(g, nuggets[i].Item2 + 1, nuggets[i].Item1, 'r');
                Set(g, nuggets[i].Item2 + 1, nuggets[i].Item1 + 1, 'r');
            }
            Set(g, 2, 4, 'w');
            Set(g, 2, 5, 'w');
            return Rows(g);
        }

        static readonly string[][] GildedSlimeFrames = { GildedSlime(0), GildedSlime(1) };

        static readonly Dictionary<string, Dictionary<char, Rgba>> GreatStarExtras = new Dictionary<string, Dictionary<char, Rgba>>
        {
            // A white eye with a night-blue iris, its gold ring.
            ["star_seer"] = new Dictionary<char, Rgba>
            {
                ['j'] = Rgba.Hex("#F6F4FF"),
                ['i'] = Rgba.Hex("#3E62D8"),
                ['k'] = Rgba.Hex("#141A3A"),
                ['e'] = Rgba.Hex("#C8E4FF"),
                ['y'] = Rgba.Hex("#FFE28A"),
                ['Y'] = Rgba.Hex("#E0A030"),
            },
            // A mane of rays, red-gold in their roots; pale paws and muzzle, a dark nose.
            ["star_lion"] = new Dictionary<char, Rgba>
            {
                ['y'] = Rgba.Hex("#FFF2A8"),
                ['Y'] = Rgba.Hex("#FF9A2E"),
                ['r'] = Rgba.Hex("#C8501E"),
                ['b'] = Rgba.Hex("#FFE9C0"),
                ['k'] = Rgba.Hex("#4A2018"),
            },
            // Dark rock in its joints, a star core.
            ["orichalcum_golem"] = new Dictionary<char, Rgba>
            {
                ['K'] = Rgba.Hex("#3A3448"),
                ['g'] = Rgba.Hex("#BFE8FF"),
                ['G'] = Rgba.Hex("#5A9AF0"),
            },
            ["gilded_slime"] = new Dictionary<char, Rgba>
            {
                ['y'] = Rgba.Hex("#FFF0A0"),
                ['r'] = Rgba.Hex("#A8641C"),
            },
        };

        static string[][] GreatStarFrames(string id) => id switch
        {
            "star_seer" => StarSeer,
            "star_lion" => StarLion,
            "orichalcum_golem" => OrichalcumGolem,
            "gilded_slime" => GildedSlimeFrames,
            _ => null,
        };

        // Seen from behind the seer's eye is only its lids; winding up its iris burns gold, the golem's core white and the
        // lion's mane at its brightest.
        static void GreatStarView(string id, MonsterView view, MonsterPose pose, Dictionary<char, Rgba> colors)
        {
            if (GreatStarFrames(id) == null) return;
            if (view == MonsterView.Back)
            {
                if (id == "star_seer") colors['j'] = colors['i'] = colors['k'] = colors['M'];
                if (id == "star_lion") (colors['b'], colors['k']) = (colors['M'], colors['M']);
            }
            else if (pose == MonsterPose.Windup)
            {
                if (id == "star_seer") colors['i'] = Rgba.Hex("#FF9A2E");
                if (id == "orichalcum_golem") (colors['g'], colors['G']) = (Shine, Rgba.Hex("#BFE8FF"));
                if (id == "star_lion") (colors['Y'], colors['r']) = (Rgba.Hex("#FFD060"), Rgba.Hex("#FF7A2A"));
            }
        }
    }
}
