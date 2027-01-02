using System;
using System.Linq;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // Icons for what lies on the ground or rides a conveyor (gear, runes, consumables, materials), crops as they
    // grow, projectiles and the moving parts of machines. Gear is drawn by slot and weapon kind in the colour of
    // its tier, so a new item in item_bases.csv gets an icon without a drawing of its own.
    static partial class ItemArt
    {
        public const int BeltFrames = 4;

        static readonly Rgba Outline = Rgba.Hex("#15100E");

        static readonly Dictionary<char, Rgba> Common = new Dictionary<char, Rgba>
        {
            ['h'] = Rgba.Hex("#8E5C34"),
            ['H'] = Rgba.Hex("#5E3C20"),
            ['r'] = Rgba.Hex("#A8442E"),
            ['y'] = Rgba.Hex("#F2CC5C"),
            ['Y'] = Rgba.Hex("#B88A2A"),
            ['s'] = Rgba.Hex("#ECE4D2"),
            ['w'] = Rgba.Hex("#FFFFFF"),
            ['k'] = Rgba.Hex("#2A2420"),
        };

        // ---- Gear ----

        // Tiers by item level (item_bases.csv): copper, iron, mithril, obsidian, void, stardust (silvery blue), orichalcum (sun gold; Docs/LevelCap60.md).
        static Ramp Metal(int level) => Ramp.Of(level >= 60 ? "#FFDF86" : level >= 50 ? "#B4D2F4" : level >= 40 ? "#B48CFF" : level >= 30 ? "#6E5A9E" : level >= 20 ? "#7CD2E2" : level >= 10 ? "#B4BECC" : "#D27C46");

        static readonly string[] Sword =
        {
            ".........L",
            "........LM",
            ".......LMm",
            "......LMm.",
            "..y..LMm..",
            "...yLMm...",
            "....yy....",
            "...ryy....",
            "..rr..y...",
            ".yr.......",
        };

        static readonly string[] Bow =
        {
            ".....Ls...",
            "....hHs...",
            "...hH.s...",
            "..hH..s...",
            "..rr..s...",
            "..rr..s...",
            "..hH..s...",
            "...hH.s...",
            "....hHs...",
            ".....Ls...",
        };

        // A pick from Ninja Adventure (pixel-boy and AAA, CC0, 2026-11-11, Docs/ArtSources.md), its own outline kept:
        // the head in the tier's metal (L M m), the haft in wood (h H).
        static readonly string[] Pick16 =
        {
            "...oooo.........",
            "...oLLLoo..oo...",
            "...oLLLLMoohho..",
            "...oooLLMLHhho..",
            "......ooMLLHo...",
            "........oMLLo...",
            ".......oHmMMMo..",
            "......ohHHoLLo..",
            ".....ohHho.oLLo.",
            "....ohhho..oLLo.",
            "...ohhho....oLo.",
            "..ohhho.....oLo.",
            ".ohHho.......o..",
            "ohHho...........",
            "oHho............",
            ".oo.............",
        };

        // A pick head across the top, its handle running down to the bottom left where it is held.
        static readonly string[] PickaxeRows =
        {
            "...LLMm...",
            ".LMMMMMmm.",
            "Lm..hHm.mm",
            "L...hH...m",
            "...hH.....",
            "..hH......",
            ".hH.......",
            "hH........",
            "H.........",
        };

        static readonly string[] Staff =
        {
            ".......M..",
            "......MgG.",
            ".....MgwgM",
            "......GgM.",
            ".....h.M..",
            "....hH....",
            "...hH.....",
            "..hH......",
            ".hH.......",
            "hH........",
        };

        // The kinds of weapon (Docs/Weapons.md) by shape until their own drawings (묶음 B): a short blade, a broad one,
        // a spear's head on a long haft, a hammer's block, a crossbow's prod on its stock, a boomerang's bend, a
        // wand's small stone and an orb in its holder.
        // A plated fist seen from its back, knuckles up: three studs on the knuckles, the plates of the fingers and
        // the back of the hand, the thumb at the side, a gold band and the flared cuff below.
        static readonly string[] Gauntlet =
        {
            "..L.L.L...",
            ".LMLMLMm..",
            ".LMMMMMm..",
            ".MmMmMmmL.",
            ".LMMMMMmMm",
            ".MMMMMMmm.",
            "..mMMMmm..",
            "..yyyyyy..",
            ".LMMMMMmm.",
            ".mmmmmmmm.",
        };

        // A lute: the round bowl low on the left with its rose, the light belly, the neck up to the right and the
        // peg box bent back with two metal pegs.
        static readonly string[] Lute =
        {
            ".......Mh.",
            "......mhHM",
            "......hH..",
            ".....hH...",
            "..hhhH....",
            ".hHHHHh...",
            "hHHhhHHh..",
            "hHhmmhHh..",
            ".hHHHHh...",
            "..hhhh....",
        };

        static readonly string[] Dagger =
        {
            "..........",
            "..........",
            "........L.",
            ".......LM.",
            "......LMm.",
            "..y..LMm..",
            "...yLMm...",
            "....yy....",
            "...ryy....",
            "..r.......",
        };

        static readonly string[] Greatsword =
        {
            "........LL",
            ".......LMM",
            "......LMMm",
            ".....LMMm.",
            "....LMMm..",
            ".y.LMMm...",
            "..yMMm....",
            "..yyy.....",
            ".ryy.y....",
            "rr........",
        };

        static readonly string[] Spear =
        {
            ".......LL.",
            "......LMML",
            ".......MmL",
            "......hm..",
            ".....hH...",
            "....hH....",
            "...hH.....",
            "..hH......",
            ".hH.......",
            "hH........",
        };

        // A kite shield seen from the front: a rim of the tier's metal, its face lit from the upper left, a gold cross.
        static readonly string[] ShieldRows =
        {
            ".dddddddd.",
            "dLLMyMMMmd",
            "dLMMyMMmmd",
            "dLMMyMMmmd",
            "dyyyyyyYYd",
            "dMMMyMmmmd",
            ".dMMyMmmd.",
            ".dMMyMmmd.",
            "..dMYmmd..",
            "...dddd...",
        };

        static readonly string[] Hammer =
        {
            "....LLLL..",
            "...LMMMMm.",
            "...LMMMMm.",
            "....mmmm..",
            ".....hH...",
            "....hH....",
            "...hH.....",
            "..hH......",
            ".hH.......",
            "hH........",
        };

        static readonly string[] Crossbow =
        {
            "..........",
            "LMm....mML",
            ".sMm..mMs.",
            "..s.hH.s..",
            "...shHs...",
            "....hH....",
            "....hH....",
            "....hH....",
            "...rHHr...",
            "....rr....",
        };

        static readonly string[] Gun =
        {
            "........yL",
            ".......LMm",
            "......LMm.",
            ".....LMm..",
            "....LMm...",
            "...LMmgm..",
            "..hMmgwGm.",
            ".hHrymGm..",
            "hHhrr.....",
            "Hh........",
        };

        static readonly string[] Cannon =
        {
            ".....LLMm.",
            "....LMddMm",
            "...yLddddM",
            "..LMyMddMm",
            ".LMMMyMMm.",
            "LyMMMMym..",
            "LMyMMMm...",
            "MgwyMmhH..",
            "mGgMm.hh..",
            ".mmm......",
        };

        static readonly string[] Boomerang =
        {
            "..........",
            ".LL.......",
            ".LMm......",
            "..MMm.....",
            "...MMm....",
            "....MMmMML",
            ".....mMMm.",
            "..........",
            "..........",
            "..........",
        };

        static readonly string[] Wand =
        {
            "..........",
            "..........",
            "......gG..",
            ".....gwgM.",
            ".....MGm..",
            "....LM....",
            "....hH....",
            "...hH.....",
            "..hH......",
            "..........",
        };

        static readonly string[] OrbRows =
        {
            "..........",
            "...gggg...",
            "..gwwggG..",
            "..gwgggG..",
            "..ggggGG..",
            "...GGGG...",
            "...MmMm...",
            "....hH....",
            "....hH....",
            "...LMMm...",
        };

        static readonly string[] Helmet =
        {
            "...LLLL...",
            "..LMMMMm..",
            ".LMMMMMMm.",
            ".LMMMMMMm.",
            ".MMddMdMm.",
            ".Mm.dM.mm.",
            ".Mm.dM.mm.",
            ".dd.dd.dd.",
        };

        static readonly string[] Armor =
        {
            ".LL....LL.",
            "LMMLLLLMMm",
            "LMMMMMMMMm",
            "mMMMyyMMmd",
            ".MMMMMMMm.",
            ".MMMMMMMm.",
            ".mMMMMMmm.",
            ".dmmmmmmd.",
        };

        static readonly string[] Boots =
        {
            ".LMm......",
            ".LMm.LMm..",
            ".LMm.LMm..",
            ".LMm.LMm..",
            ".LMMmLMm..",
            ".LMMMLMMm.",
            ".ddddLMMMm",
            ".....ddddd",
        };

        static readonly string[] Ring =
        {
            "....gG....",
            "...gwgG...",
            "...LGGm...",
            "..L....m..",
            ".L......m.",
            ".M......m.",
            ".M......d.",
            "..m....d..",
            "...mmdd...",
        };

        static readonly string[] Amulet =
        {
            "m........m",
            ".m......m.",
            "..m....m..",
            "...m..m...",
            "....MM....",
            "...LgGM...",
            "...gwgG...",
            "...MgGm...",
            "....mm....",
        };

        // The herb censer (plague_marshal): a brass pot on its chain, herbs glowing in its slits and their smoke over it.
        static readonly string[] Censer =
        {
            "m...g....m",
            ".m...g..m.",
            "..m.gG.m..",
            "...m..m...",
            "....MM....",
            "...LBBb...",
            "..LBBBbb..",
            ".mmmmmmmm.",
            "..BgBgBg..",
            "..gBGbGb..",
            "...bGbb...",
            "....mm....",
        };

        // The black-winged apostle's quill, hung on a violet cord (fallen_apostle).
        static readonly string[] QuillCharm =
        {
            "g........g",
            ".g......g.",
            "..g....g..",
            "...gGGg...",
            "...LbBB...",
            "...LbBBB..",
            "...bLbBB..",
            "...bLbBBB.",
            "....bLbBB.",
            "....BbLbB.",
            ".....bLb..",
            "......bL..",
            ".......g..",
        };

        // The dragon's heart that will not cool (red_dragon): a splinter of it held in two black claws on a cord.
        static readonly string[] HeartSplinter =
        {
            "m........m",
            ".m......m.",
            "..m....m..",
            "...mMMm...",
            "..LMggMm..",
            ".LMgwgGMm.",
            ".LMwwgGMm.",
            ".LmgwgGmd.",
            "..mGggGd..",
            "..m.gG.d..",
            "...mgGd...",
            "....GG....",
            ".....G....",
        };

        // Its eye set in a ring, the slit down the middle of it (red_dragon).
        static readonly string[] EyeRing =
        {
            "..mMMMMm..",
            ".MgwddgGm.",
            ".MwgddgGm.",
            "..mgddGm..",
            "..LMmmMm..",
            ".LM....mm.",
            ".L......m.",
            ".M......m.",
            ".Mm....md.",
            "..mm..dd..",
            "...dddd...",
        };

        // The black lake's mother (black_hydra), her set: a hood of her hide with her three horns and the yellow eye that
        // is always open in its brow, a coat of her scales that parts over the lit marks of her belly, boots wet to the
        // ankle.
        static readonly string[] ThreeHorns =
        {
            ".....hH.....",
            "h....hH....H",
            "hH...hH...hH",
            ".hH.LhHm.hH.",
            ".hHLMhHMmHH.",
            "..LMMMMMMm..",
            ".LMMMeeMMMm.",
            ".MMmeddemMm.",
            ".MMd.ee.dmm.",
            ".Mm......md.",
            ".gG......Gg.",
            "..g......g..",
        };

        static readonly string[] MotherHide =
        {
            ".hL......mh.",
            "hLMM....MmmH",
            "LMmMMggMMmMm",
            "LmMMwggGMMmm",
            "dMm.gGGG.Mmd",
            ".LMMggGGMMm.",
            ".MmMwggGMmm.",
            ".LMMgGGGMMd.",
            ".MmMMgGMMmd.",
            "..LMMMMMmd..",
            "..gGdddGgd..",
        };

        static readonly string[] BedBoots =
        {
            ".hLMh.......",
            ".LMMm.hLMh..",
            ".LgMm.LMMm..",
            ".LMMm.LgMm..",
            ".LgMm.LMMm..",
            ".LMMMmLgMm..",
            ".hMhMhLMMMm.",
            "..gGggLMMMMm",
            ".g.gGhMhMhMh",
            "...gGggwggGg",
            "....g.gGg.g.",
        };

        // Plain weapons the ore's drawing in the ore's metal would repeat pixel for pixel (the art lint's twins): each drawn as
        // what its name says. They took the place of the weapons that came with an element (Docs/ElementRework.md 4.5).
        static readonly Dictionary<string, ((char Key, string Hex)[] Colours, string[] Rows)> PlainOnes = new Dictionary<string, ((char, string)[], string[])>
        {
            // A crooked branch with its leaves still on.
            ["oak_staff"] = (new[] { ('g', "#8CCB54"), ('G', "#4A8A34"), ('h', "#B07A44"), ('H', "#74482A") }, new[]
            {
                ".....hh...",
                "....hH.hgg",
                "....h..HgG",
                "....hh.H..",
                ".gg..hHH..",
                ".Gg.hH....",
                "..GhH.....",
                "..hH......",
                ".hH.......",
                "hH........",
            }),
            // A light bow with its hawk's feathers tied at the grip.
            ["falconer_bow"] = (new[] { ('w', "#F4EBD8"), ('g', "#C89A62"), ('G', "#7A5230"), ('r', "#B8453A") }, new[]
            {
                ".....Ls...",
                "....hHs...",
                "...hH.s...",
                "..hH..s...",
                ".wrr..s...",
                "wgrr..s...",
                "gGhH..s...",
                "G.ghH.s...",
                "..GghHs...",
                "...G.Ls...",
            }),
            // A broad knife, teeth all down its edge.
            ["serrated_blade"] = (new[] { ('r', "#6E4630") }, new[]
            {
                "........LL",
                ".......LMM",
                "......LMmL",
                ".....LMM..",
                "....LMmL..",
                ".y.LMM....",
                "..yMmL....",
                "..ryy.....",
                ".rr..y....",
                "rr........",
            }),
            // Two ram's horns bound at the grip, ringed and thick at the root.
            ["horn_bow"] = (new[] { ('w', "#F2E6C8"), ('h', "#D2B684"), ('H', "#8E6C44"), ('M', "#7FB0D8") }, new[]
            {
                "....ww.s..",
                ".....hws..",
                "....Hh.s..",
                "...hhH.s..",
                "..HhH..s..",
                "..MrM..s..",
                "..HhH..s..",
                "...hhH.s..",
                "....Hh.s..",
                ".....hws..",
                "....ww.s..",
            }),
            // A pilgrim's staff: a great silver ring, and small ones that chime on it.
            ["silver_ring_staff"] = (new[] { ('L', "#F4F8FF"), ('M', "#BCC8DC"), ('m', "#7C8AA6") }, new[]
            {
                "......LLM..",
                ".....L...M.",
                "....L..g..M",
                "....M.gwg.M",
                "....M..g..m",
                ".....M...m.",
                "....LhMmm..",
                "...L.H.L.M.",
                "...MhM..M..",
                "...hH......",
                "..hH.......",
                ".hH........",
            }),
        };

        // One of her fangs on a short grip of black bone, bound in hide: water still runs out of the hollow of it.
        static readonly string[] MotherFang =
        {
            "..........L.",
            ".........LL.",
            "........LLM.",
            ".......LLMm.",
            "......LLMg..",
            "......LMgGm.",
            ".y...LLMmg..",
            ".RrrLLMm..G.",
            "..yRrMm.....",
            "...RRrr..g..",
            "..hH.yRr....",
            ".hH....y....",
            "hH..........",
            "H...........",
        };

        // The eye of the spring that does not run dry: clear water standing in the shape of an eye, three threads of it
        // wound about it and hanging on a cord.
        static readonly string[] SpringEye =
        {
            "m...........m",
            ".m.........m.",
            "..mG.....Gm..",
            "..gG.GGG.Gg..",
            ".gG.......Gg.",
            "gG..ggggg..Gg",
            "G.gwwgbggg..G",
            ".gwwgbBbgGgG.",
            "GgwggBwBgGGg.",
            ".GggGbBbGGG.G",
            "..GGGGbGGG.Gg",
            "gG..GGGGG.Gg.",
            ".gGg.....gG..",
            "...gGGwGGg...",
            "......g......",
            "......w......",
        };

        // The old throne's (old_demon_king): his crown of horns with the fire in its brow, his black robe with its collar of
        // fur and red lining, the ring with the wedge of his house, and his sceptre gone to ash with the fire still in it.
        static readonly string[] HornCrown =
        {
            "H..........H",
            "hH........Hh",
            "hH..L..L..Hh",
            "yhH.M..M.Hhy",
            ".yhHMggMHhy.",
            "..LMGwgGMm..",
            "..MmMGGMmm..",
            "..dRdRRdRd..",
            "...dddddd...",
        };

        static readonly string[] FurCloak =
        {
            "..sSs..sSs..",
            ".sSsSssSsSs.",
            "sSsS.gG.SsSs",
            "LMmsS..SsMMm",
            "LMMmRrrRmMMm",
            "LMMmRrrRmMMm",
            "MMMmRrrRmMMm",
            "MMmmRRrRmmMm",
            "MMm.RrRR.mMm",
            "mmd.RRrR.dmd",
        };

        static readonly string[] WedgeRing =
        {
            "..yyyyyy..",
            "..yGggGy..",
            "...yGGy...",
            "..LLyyMm..",
            ".LM....mm.",
            ".L......m.",
            ".M......m.",
            ".Mm....md.",
            "..mm..dd..",
            "...dddd...",
        };

        static readonly string[] AshScepter =
        {
            ".......g...",
            ".....g.wg..",
            "....M.gwgM.",
            "....MgwgGM.",
            ".....MGGM..",
            ".....dMm...",
            "....dm.....",
            "...LM..s...",
            "..Lm.......",
            ".Lm..s.....",
            "Ld.........",
            "d..........",
        };

        // The starwhale's song: the devourer's tail in its own blue, a star where it hangs.
        static readonly string[] WhaleTail =
        {
            "m........m",
            ".m......m.",
            "..m....m..",
            "...mwwm...",
            "....wB....",
            "gB..BB..Bb",
            "gBBBBBBBBb",
            ".gBBbbBBb.",
            "..bb..bb..",
        };

        // The colours a piece of gear is drawn in: its metal by tier, its stones.
        static (Ramp Metal, Rgba Stone, Rgba StoneDark) GearColors(ItemBase item)
        {
            // A legendary is gold, with fiery stones.
            // Tinged with its boss's colour, so legendaries of one slot differ (LegendaryStones).
            var metal = item.IsLegendary ? Ramp.Of(Rgba.Hex("#E8B23A").Mix(LegendaryStones(item.Legendary).Light, 0.3f)) : Metal(item.Level);
            // A set or unique piece is drawn in its sheet's colour (item_bases.csv tint, Docs/Gear.md).
            if (item.Tint.Length > 0) metal = Ramp.Of(item.Tint);
            // A boss's weapons are its own all through: its colour over the gold.
            else if (item.Trait != null) metal = Ramp.Of(Rgba.Hex("#C8B48C").Mix(LegendaryStones(item.Legendary).Light, 0.4f).Mix(LegendaryStones(item.Legendary).Dark, 0.35f));
            // The mother's nine fangs are bone in the hand too, not gold.
            if (item.Id == "nine_heads_fang") metal = Ramp.Of("#D8D6BC");
            var stones = item.Slot == ItemSlot.Weapon ? (Rgba.Hex("#C88CFF"), Rgba.Hex("#7E46D0")) : (Rgba.Hex("#E8485A"), Rgba.Hex("#9A2234"));
            if (item.IsLegendary) stones = LegendaryStones(item.Legendary);
            // A weapon that adds an element's damage (2026-11-09) wears that element's stone: ember, frost or spark.
            var adds = ElementOf(item);
            if (!item.IsLegendary && adds != default)
            {
                stones = adds switch
                {
                    StatType.FireDamage => (Rgba.Hex("#FF9A3C"), Rgba.Hex("#C8401A")),
                    StatType.ColdDamage => (Rgba.Hex("#A8E8FF"), Rgba.Hex("#3E8CC8")),
                    StatType.PoisonDamage => (Rgba.Hex("#A0F060"), Rgba.Hex("#3C8A2A")),
                    StatType.DarkDamage => (Rgba.Hex("#B878F0"), Rgba.Hex("#4E2490")),
                    StatType.HolyDamage => (Rgba.Hex("#FFFBE0"), Rgba.Hex("#D8B868")),
                    _ => (Rgba.Hex("#FFF06A"), Rgba.Hex("#C8A020")),
                };
            }
            return (metal, stones.Item1, stones.Item2);
        }

        // The element a weapon strikes with: the damage it adds, else its tag (the frost staff and the storm bow turn the
        // blow to their element without adding any).
        static StatType ElementOf(ItemBase item)
        {
            if (item.Slot != ItemSlot.Weapon) return default;
            var adds = item.Implicits.Select(m => m.Stat).FirstOrDefault(s => World.ElementOfAdded(s) != SkillTag.None);
            if (adds != default) return adds;
            return (item.Tags & SkillTag.Fire) != 0 ? StatType.FireDamage : (item.Tags & SkillTag.Cold) != 0 ? StatType.ColdDamage
                : (item.Tags & SkillTag.Lightning) != 0 ? StatType.LightningDamage : (item.Tags & SkillTag.Poison) != 0 ? StatType.PoisonDamage
                : (item.Tags & SkillTag.Dark) != 0 ? StatType.DarkDamage : (item.Tags & SkillTag.Holy) != 0 ? StatType.HolyDamage : default;
        }

        // The marks that tell apart pieces the slot's one drawing and the tier's metal drew pixel for pixel alike
        // (2026-11-27, the art lint's twins: the flame blade was the mithril sword, the silk hood the silk helmet). By
        // shape, not only colour: an element weapon's blade core, bowstring or staff sparks are its stone; an elite's
        // unique piece of armour wears a stone the plain and set pieces do not.
        static string[] Marked(string[] rows, ItemBase item)
        {
            var marks = new List<(int X, int Y, char C)>();
            bool bow = (item.Tags & SkillTag.Ranged) != 0, staff = (item.Tags & SkillTag.Magic) != 0;
            // Only the sword, bow and staff drawings have the marks' places (Docs/Weapons.md: the other kinds have no element pieces).
            bool plain = item.Kind == null || item.Kind.Id is "sword" or "bow" or "staff";
            if (item.Slot == ItemSlot.Weapon && plain && !item.IsLegendary && ElementOf(item) != default)
            {
                if (bow) for (int y = 2; y <= 7; y++) marks.Add((6, y, y % 2 == 0 ? 'g' : 'G'));
                else if (staff) marks.AddRange(new[] { (9, 0, 'g'), (4, 1, 'g'), (9, 4, 'G') });
                else marks.AddRange(new[] { (8, 1, 'g'), (7, 2, 'g'), (6, 3, 'G'), (5, 4, 'g'), (4, 5, 'G') });
            }
            if (item.Legendary == "elite")
            {
                if (item.Slot == ItemSlot.Helmet) marks.AddRange(new[] { (4, 1, 'g'), (5, 1, 'G'), (4, 2, 'w'), (5, 2, 'g'), (4, 0, 'g') });
                else if (item.Slot == ItemSlot.Chest) marks.AddRange(new[] { (4, 3, 'g'), (5, 3, 'G'), (4, 4, 'w'), (5, 4, 'g') });
                else if (item.Slot == ItemSlot.Boots) marks.AddRange(new[] { (2, 1, 'g'), (6, 2, 'g'), (2, 2, 'G'), (6, 3, 'G') });
            }
            if (marks.Count == 0) return rows;
            var marked = rows.Select(r => r.ToCharArray()).ToArray();
            foreach (var (x, y, c) in marks) marked[y][x] = c;
            return marked.Select(r => new string(r)).ToArray();
        }

        // A weapon as the hero holds it (HeroArt draws it in the hand, turned with the motion): its kind and its
        // icon's colours. Nothing in hand for no weapon.
        public static HeroGear Held(ItemBase item)
        {
            if (item == null || item.Slot != ItemSlot.Weapon) return HeroGear.None;
            // The kind's own shape; it strikes in its own way (HeroGear.Style) and does the rest as the weapon it is drawn like (Docs/Weapons.md 묶음 B).
            string id = item.Kind?.Id;
            var kind = item.IsPickaxe ? HeroWeapon.Pick : id != null ? HeroGear.MotionOf(id)
                : (item.Tags & SkillTag.Ranged) != 0 ? HeroWeapon.Bow : (item.Tags & SkillTag.Magic) != 0 ? HeroWeapon.Staff : HeroWeapon.Sword;
            var (metal, stone, stoneDark) = GearColors(item);
            return new HeroGear(kind, item.Id, metal.Light, metal.Main, metal.Shade, stone, stoneDark, HeroGear.ShapeOf(id));
        }

        // An enchant's light and its darker rim, by element (the smith's, Docs/ElementRework.md 4.4).
        static (Rgba Light, Rgba Dark) ElementStone(SkillTag element) => element switch
        {
            SkillTag.Fire => (Rgba.Hex("#FF9A3C"), Rgba.Hex("#C8401A")),
            SkillTag.Cold => (Rgba.Hex("#A8E8FF"), Rgba.Hex("#3E8CC8")),
            SkillTag.Poison => (Rgba.Hex("#A0F060"), Rgba.Hex("#3C8A2A")),
            SkillTag.Dark => (Rgba.Hex("#B878F0"), Rgba.Hex("#4E2490")),
            SkillTag.Holy => (Rgba.Hex("#FFFBE0"), Rgba.Hex("#D8B868")),
            _ => (Rgba.Hex("#FFF06A"), Rgba.Hex("#C8A020")),
        };

        // A weapon's picture in the faint light of its enchant: a soft rim of the element's colour round it, and its bright
        // pixels a little toward it. The weapon itself stays what it was.
        public static PixelImage Enchanted(PixelImage image, SkillTag enchant)
        {
            var (light, dark) = ElementStone(enchant);
            var lit = new PixelImage(image.Width + 2, image.Height + 2);
            for (int y = 0; y < lit.Height; y++)
            {
                for (int x = 0; x < lit.Width; x++)
                {
                    var own = image[x - 1, y - 1];
                    if (own.A > 0)
                    {
                        bool bright = own.R + own.G + own.B > 380;
                        lit[x, y] = bright ? own.Mix(light, 0.3f).WithAlpha(own.A) : own;
                    }
                    else if (image.IsSet(x - 2, y - 1) || image.IsSet(x, y - 1) || image.IsSet(x - 1, y - 2) || image.IsSet(x - 1, y))
                    {
                        lit[x, y] = ((x + y) % 2 == 0 ? light : dark).WithAlpha(150);
                    }
                }
            }
            return lit;
        }

        // The weapon with the shield worn beside it (the knight's slot), in the shield's metal, and in the hand its
        // enchant's light: its bright edge and its stone in the element's colour.
        public static HeroGear Held(ItemBase item, ItemBase shield, SkillTag enchant = SkillTag.None)
        {
            var held = Held(item);
            if (enchant != SkillTag.None && held.Kind != HeroWeapon.None)
            {
                var (light, dark) = ElementStone(enchant);
                held = new HeroGear(held.Kind, held.Key + "~" + enchant, held.Light.Mix(light, 0.55f), held.Main.Mix(light, 0.15f), held.Shade, light, dark, held.Shape);
            }
            if (shield == null) return held;
            var metal = Metal(shield.Level);
            return new HeroGear(held, shield.Id, new ShieldMetal(metal.Light, metal.Main, metal.Shade, metal.Dark));
        }

        public static PixelImage Gear(ItemBase item)
        {
            var (metal, stone, stoneDark) = GearColors(item);
            var colors = new Dictionary<char, Rgba>(Common)
            {
                ['L'] = metal.Light,
                ['M'] = metal.Main,
                ['m'] = metal.Shade,
                ['d'] = metal.Dark,
                ['g'] = stone,
                ['G'] = stoneDark,
            };
            if (item.Slot == ItemSlot.Weapon && item.IsPickaxe)
            {
                colors['o'] = Outline;
                return PixelImage.FromRows(colors, Pick16);
            }
            if (item.Id == "starwhale_song")
            {
                (colors['g'], colors['B'], colors['b']) = (Rgba.Hex("#7FE6FF"), Rgba.Hex("#3A62C8"), Rgba.Hex("#223A8C"));
                return PixelImage.FromRows(colors, WhaleTail).Outlined(Outline);
            }
            if (item.Id == "plague_censer")
            {
                (colors['g'], colors['G'], colors['B'], colors['b']) = (Rgba.Hex("#C8DC6A"), Rgba.Hex("#7FA03A"), Rgba.Hex("#C89A48"), Rgba.Hex("#8A6A2C"));
                return PixelImage.FromRows(colors, Censer).Outlined(Outline);
            }
            if (item.Id is "dragon_heartstone" or "dragon_ring")
            {
                bool ring = item.Id == "dragon_ring";
                foreach (var (key, hex) in ring
                    ? new[] { ('g', "#FFB43C"), ('G', "#D8641E"), ('w', "#FFF0B0"), ('L', "#E05A48"), ('M', "#B82A24"), ('m', "#7E1A1E"), ('d', "#33101A") }
                    : new[] { ('g', "#FF9A3C"), ('G', "#C8341E"), ('w', "#FFF0B0"), ('L', "#6A5A62"), ('M', "#4A3C46"), ('m', "#33282F"), ('d', "#211820") }) colors[key] = Rgba.Hex(hex);
                return PixelImage.FromRows(colors, ring ? EyeRing : HeartSplinter).Outlined(Outline);
            }
            if (item.Id == "spring_eye")
            {
                (colors['g'], colors['G'], colors['w'], colors['b'], colors['B'], colors['m']) =
                    (Rgba.Hex("#8CEBDD"), Rgba.Hex("#38A9B4"), Rgba.Hex("#F0FFFA"), Rgba.Hex("#1F6F8A"), Rgba.Hex("#0B2A3A"), Rgba.Hex("#8E9C98"));
                return PixelImage.FromRows(colors, SpringEye).Outlined(Outline);
            }
            if (item.Id == "nine_heads_fang")
            {
                (colors['h'], colors['H'], colors['R'], colors['r'], colors['y']) = (Rgba.Hex("#4D6664"), Rgba.Hex("#22302F"), Rgba.Hex("#2A7A66"), Rgba.Hex("#173A34"), Rgba.Hex("#7FE0BE"));
                return PixelImage.FromRows(colors, MotherFang).Outlined(Outline);
            }
            if (PlainOnes.TryGetValue(item.Id, out var own))
            {
                foreach (var (key, hex) in own.Colours) colors[key] = Rgba.Hex(hex);
                return PixelImage.FromRows(colors, own.Rows).Outlined(Outline);
            }
            if (item.SetId == "black_water")
            {
                (colors['L'], colors['M'], colors['m'], colors['d']) = (Rgba.Hex("#5C7876"), Rgba.Hex("#2E4040"), Rgba.Hex("#1C2A2C"), Rgba.Hex("#10181A"));
                (colors['h'], colors['H'], colors['e']) = (Rgba.Hex("#9AA898"), Rgba.Hex("#56655E"), Rgba.Hex("#FFE21A"));
                return PixelImage.FromRows(colors, item.Slot == ItemSlot.Helmet ? ThreeHorns : item.Slot == ItemSlot.Chest ? MotherHide : BedBoots).Outlined(Outline);
            }
            if (item.Id == "apostle_charm")
            {
                (colors['g'], colors['G'], colors['L'], colors['B'], colors['b']) =
                    (Rgba.Hex("#B48CFF"), Rgba.Hex("#F0E6FF"), Rgba.Hex("#A89AD0"), Rgba.Hex("#4A3E68"), Rgba.Hex("#2C2440"));
                return PixelImage.FromRows(colors, QuillCharm).Outlined(Outline);
            }
            if (item.SetId == "old_throne" || item.Id == "empty_throne_scepter")
            {
                (colors['L'], colors['M'], colors['m'], colors['d']) = (Rgba.Hex("#6E6488"), Rgba.Hex("#3E3654"), Rgba.Hex("#2A2438"), Rgba.Hex("#1A1624"));
                (colors['h'], colors['H'], colors['S'], colors['R']) = (Rgba.Hex("#B87A48"), Rgba.Hex("#7A4A2C"), Rgba.Hex("#A89CB0"), Rgba.Hex("#7A1E2C"));
                if (item.Id == "empty_throne_scepter") (colors['g'], colors['G'], colors['w']) = (Rgba.Hex("#FF8A3A"), Rgba.Hex("#A83246"), Rgba.Hex("#FFE8A0"));
                return PixelImage.FromRows(colors, item.Id == "empty_throne_scepter" ? AshScepter : item.Slot == ItemSlot.Helmet ? HornCrown : item.Slot == ItemSlot.Chest ? FurCloak : WedgeRing).Outlined(Outline);
            }
            // The table's weapons wear their source's crest (ItemArt.WeaponTable.cs).
            string crest = CrestOf(item);
            if (crest != null) return PixelImage.FromRows(colors, Crested(WeaponRows(item), item, crest)).Outlined(Outline);
            string[] rows = item.Slot switch
            {
                ItemSlot.Weapon => item.IsPickaxe ? PickaxeRows : WeaponRows(item),
                ItemSlot.Helmet => Helmet,
                ItemSlot.Chest => Armor,
                ItemSlot.Boots => Boots,
                ItemSlot.Shield => ShieldRows,
                ItemSlot.Ring => Ring,
                _ => Amulet,
            };
            return PixelImage.FromRows(colors, Marked(rows, item)).Outlined(Outline);
        }

        // The icon of a weapon's kind (Docs/Weapons.md).
        static string[] WeaponRows(ItemBase item) => item.Kind?.Id switch
        {
            "dagger" => Dagger,
            "gauntlet" => Gauntlet,
            "greatsword" => Greatsword,
            "spear" => Spear,
            "hammer" => Hammer,
            "crossbow" => Crossbow,
            "throwing" => Boomerang,
            "gun" => Gun,
            "cannon" => Cannon,
            "wand" => Wand,
            "orb" => OrbRows,
            "bow" => Bow,
            "staff" => Staff,
            "lute" => Lute,
            _ => (item.Tags & SkillTag.Ranged) != 0 ? Bow : (item.Tags & SkillTag.Magic) != 0 ? Staff : Sword,
        };

        // A legendary's stones are its boss's colour (2026-11-11, the content audit: the legendaries of one slot were
        // drawn alike whichever boss they came from).
        static (Rgba Light, Rgba Dark) LegendaryStones(string owner) => owner switch
        {
            "cave_warden" => (Rgba.Hex("#FFA83A"), Rgba.Hex("#B8601A")),
            "crystal_queen" => (Rgba.Hex("#FF6E9C"), Rgba.Hex("#B02A58")),
            "lava_titan" => (Rgba.Hex("#FF5A2A"), Rgba.Hex("#A82010")),
            "void_lord" => (Rgba.Hex("#C8A8FF"), Rgba.Hex("#6A44B8")),
            "mad_general" => (Rgba.Hex("#E83A3A"), Rgba.Hex("#7A1420")),
            "crown_wraith" => (Rgba.Hex("#A8F0FF"), Rgba.Hex("#2E8CA8")),
            "antlion" => (Rgba.Hex("#E8C060"), Rgba.Hex("#9A7020")),
            "tide_serpent" => (Rgba.Hex("#5AD2E6"), Rgba.Hex("#1E6A8A")),
            "rift" => (Rgba.Hex("#F0E8FF"), Rgba.Hex("#8C6CE0")),
            // The rift's steps before and after it (Docs/WeaponTable.md): paler shallow, redder where it twists, gold at the stars.
            "rift_first" => (Rgba.Hex("#D8FFF0"), Rgba.Hex("#5AA890")),
            "rift_split" => (Rgba.Hex("#D8F4FF"), Rgba.Hex("#4A8CB8")),
            "rift_deep" => (Rgba.Hex("#C8CCFF"), Rgba.Hex("#4A50B8")),
            "rift_twisted" => (Rgba.Hex("#F0B8FF"), Rgba.Hex("#8A3AB0")),
            "rift_star" => (Rgba.Hex("#FFF4C0"), Rgba.Hex("#C8963A")),
            // The dungeons' bosses (2026-11-27: their set pieces were all the default's gold, one slot's alike): ore
            // green, blossom, black iron, web and venom.
            "vein_eater" => (Rgba.Hex("#6AE8B0"), Rgba.Hex("#1E8A66")),
            "shrine_samurai" => (Rgba.Hex("#FFC8DC"), Rgba.Hex("#C0608A")),
            "black_knight" => (Rgba.Hex("#6A7890"), Rgba.Hex("#2A3040")),
            "silk_mother" => (Rgba.Hex("#E4F2B8"), Rgba.Hex("#7CA048")),
            // Frost's light over Ember's.
            "gate_twins" => (Rgba.Hex("#A8E4FF"), Rgba.Hex("#FF8A22")),
            // Gold light and old bronze.
            "royal_colossus" => (Rgba.Hex("#FFD660"), Rgba.Hex("#8A5A2C")),
            "hero_kyle" => (Rgba.Hex("#FFC9A8"), Rgba.Hex("#D9502E")),
            // Starlight on the blue of its back.
            "void_devourer" => (Rgba.Hex("#7FE6FF"), Rgba.Hex("#223A8C")),
            // Spore green on rusted brass.
            "plague_marshal" => (Rgba.Hex("#A8C850"), Rgba.Hex("#6E5A2C")),
            // A dragon's fire over its red scales.
            "red_dragon" => (Rgba.Hex("#FFC36A"), Rgba.Hex("#A3201C")),
            // The lit marks on her hide over deep water.
            "black_hydra" => (Rgba.Hex("#8CEBC8"), Rgba.Hex("#1F7F78")),
            // White feather light over violet black.
            "fallen_apostle" => (Rgba.Hex("#D6C0FF"), Rgba.Hex("#5A34A8")),
            // Violet fire over the red of his robe.
            "old_demon_king" => (Rgba.Hex("#B888FF"), Rgba.Hex("#5A2A9C")),
            _ => (Rgba.Hex("#FF8A3C"), Rgba.Hex("#B83A10")),
        };

        // ---- Runes and consumables ----

        static readonly Dictionary<char, Rgba> RuneColors = new Dictionary<char, Rgba>(Common)
        {
            ['L'] = Rgba.Hex("#A8A4A0"),
            ['M'] = Rgba.Hex("#85817D"),
            ['m'] = Rgba.Hex("#625E5C"),
            ['g'] = Rgba.Hex("#FFB050"),
            ['G'] = Rgba.Hex("#FFE0A0"),
        };

        static readonly PixelImage RuneIcon = PixelImage.FromRows(RuneColors,
            "..LLLLL..",
            ".LMMMMMm.",
            "LMMgGgMMm",
            "LMMMgMMMm",
            "LMMMgMMMm",
            "LMMgMgMMm",
            "LMMMMMMMm",
            ".mmmmmmm.").Outlined(Outline);

        public static PixelImage Rune(RuneDefinition rune) => RuneIcon;

        static readonly Dictionary<char, Rgba> PotionColors = new Dictionary<char, Rgba>(Common)
        {
            ['c'] = Rgba.Hex("#B07A48"),
            ['g'] = Rgba.Hex("#CFE6F0"),
            ['R'] = Rgba.Hex("#E8485A"),
            ['p'] = Rgba.Hex("#A8243A"),
        };

        // A stoppered jar with a heart on it (Ninja Adventure's life pot, CC0, 2026-11-11, Docs/ArtSources.md).
        static readonly string[] HeartJar =
        {
            "..ooooo..",
            ".occccco.",
            "ogRRRRRgo",
            "ogggggggo",
            ".og...go.",
            "ogRR.RRgo",
            "ogRRRRRgo",
            "og.RRR.go",
            "og..R..go",
            "ogggggggo",
            ".ooooooo.",
        };

        static readonly PixelImage Potion = PixelImage.FromRows(new Dictionary<char, Rgba>(PotionColors)
            {
                ['o'] = Rgba.Hex("#15100E"),
                ['c'] = Rgba.Hex("#FFAD5D"),
                ['g'] = Rgba.Hex("#F2EAF1"),
                ['R'] = Rgba.Hex("#E8485A"),
            }, HeartJar);

        // The same jar with a blue heart.
        static readonly PixelImage ManaPotion = PixelImage.FromRows(new Dictionary<char, Rgba>(PotionColors)
            {
                ['o'] = Rgba.Hex("#15100E"),
                ['c'] = Rgba.Hex("#FFAD5D"),
                ['g'] = Rgba.Hex("#F2EAF1"),
                ['R'] = Rgba.Hex("#4A7CE8"),
            }, HeartJar);

        // A resistance potion: the same jar filled with its element's colour, and the element's own mark in it, so the six
        // are told apart by shape too (Docs/ElementRework.md 4.3).
        static PixelImage Tonic(ConsumableDefinition consumable)
        {
            var element = consumable.Buff.Count > 0 ? consumable.Buff[0].Tags : SkillTag.None;
            string[] mark = element switch
            {
                SkillTag.Fire => new[] { "dRddd", "dRRdd", "RRRdR", "RRRRR", "dRRRd" },
                SkillTag.Cold => new[] { "RdRdR", "dRRRd", "RRRRR", "dRRRd", "RdRdR" },
                SkillTag.Lightning => new[] { "ddRRd", "dRRdd", "RRRRR", "ddRRd", "dRRdd" },
                SkillTag.Poison => new[] { "ddRdd", "dRRRd", "RRRRR", "RRRRR", "dRRRd" },
                SkillTag.Dark => new[] { "dRRRd", "RRddd", "RRddd", "RRddR", "dRRRd" },
                _ => new[] { "ddRdd", "ddRdd", "RRRRR", "ddRdd", "ddRdd" },
            };
            var color = SkillArt.ColorOf(element);
            return PixelImage.FromRows(new Dictionary<char, Rgba>
            {
                ['o'] = Rgba.Hex("#15100E"),
                ['c'] = Rgba.Hex("#C8CCD8"),
                ['g'] = Rgba.Hex("#F2EAF1"),
                ['R'] = color,
                ['d'] = color.Mix(Rgba.Hex("#15100E"), 0.68f),
            },
            "..ooooo..",
            ".occccco.",
            "og" + "ddddd" + "go",
            "og" + mark[0] + "go",
            "og" + mark[1] + "go",
            "og" + mark[2] + "go",
            "og" + mark[3] + "go",
            "og" + mark[4] + "go",
            "og" + "ddddd" + "go",
            "ogggggggo",
            ".ooooooo.");
        }

        static readonly Dictionary<char, Rgba> FoodColors = new Dictionary<char, Rgba>(Common)
        {
            ['L'] = Rgba.Hex("#E8A866"),
            ['M'] = Rgba.Hex("#C4783E"),
            ['m'] = Rgba.Hex("#8E4E24"),
        };

        // Made on first use: the rows below are set after this line in the type's start-up.
        static PixelImage _roastedMushroom;
        static PixelImage RoastedMushroom => _roastedMushroom ??= PixelImage.FromRows(FoodColors, SkewerRows).Outlined(Outline);

        static readonly string[] SkewerRows =
        {
            "........h.",
            "..LLL..h..",
            ".LMwMm.h..",
            ".MMMMmh...",
            "..mmmh....",
            "..LLhL....",
            ".LMhMMm...",
            ".MhMMMm...",
            "..hmmm....",
            ".h........",
        };

        static readonly Dictionary<char, Rgba> BowlColors = new Dictionary<char, Rgba>(Common)
        {
            ['b'] = Rgba.Hex("#D8C4A0"),
            ['B'] = Rgba.Hex("#9C8462"),
            ['o'] = Rgba.Hex("#FF9A5A"),
            ['R'] = Rgba.Hex("#E0402A"),
            ['g'] = Rgba.Hex("#7CC85A"),
            ['L'] = Rgba.Hex("#F0D49C"),
            ['M'] = Rgba.Hex("#D8A866"),
            ['m'] = Rgba.Hex("#A8743E"),
        };

        // Peppers and mushroom fried in a bowl.
        // Made on first use: the rows below are set after this line in the type's start-up.
        static PixelImage _spicyFry;
        static PixelImage SpicyFry => _spicyFry ??= PixelImage.FromRows(BowlColors, FryRows).Outlined(Outline);

        static readonly string[] FryRows =
        {
            "...w..w...",
            "..oR.gR...",
            ".RoMgRoMg.",
            "bbbbbbbbbb",
            ".bBBBBBBb.",
            "..bBBBBb..",
            "...bbbb...",
        };

        // A rolled scroll (Ninja Adventure, pixel-boy and AAA, CC0, 2026-11-11, Docs/ArtSources.md).
        static readonly PixelImage RecallScroll = PixelImage.FromRows(new Dictionary<char, Rgba>
            {
                ['o'] = Rgba.Hex("#15100E"),
                ['a'] = Rgba.Hex("#F2EAF1"),
                ['b'] = Rgba.Hex("#EECF9B"),
                ['c'] = Rgba.Hex("#FFAD5D"),
                ['e'] = Rgba.Hex("#D2B37D"),
                ['f'] = Rgba.Hex("#E66A3A"),
            },
            "........o.oo..",
            ".......oaocco.",
            "......oaaafcco",
            ".....obeaaafco",
            "....obbbeaabo.",
            "...obbbbbebbbo",
            "..obbbbbbeebo.",
            ".oaebbbbeeeo..",
            "oaaaebbeeeo...",
            ".oaaaeeeeo....",
            "ocfaabeeo.....",
            "occfbbbo......",
            ".occobo.......",
            "..oo.o........");

        // A torn scrap of a map (2026-11-22, 묶음 3c): yellowed parchment, a dotted way across it to a red cross, a
        // corner torn off.
        static readonly PixelImage MapScrap = PixelImage.FromRows(new Dictionary<char, Rgba>
            {
                ['o'] = Rgba.Hex("#2A1C12"),
                ['p'] = Rgba.Hex("#F2DFA8"),
                ['s'] = Rgba.Hex("#C9A866"),
                ['d'] = Rgba.Hex("#7A5A34"),
                ['r'] = Rgba.Hex("#D8362A"),
                ['g'] = Rgba.Hex("#6E9A5A"),
            },
            ".oooooooooo...",
            "oppppppppppo..",
            "opdpppggppppo.",
            "oppdppgggpppo.",
            "opppdpppppppo.",
            "oppppdpppprpro",
            "opppppddpprrpo",
            "oppgpppppdrprp",
            "opggppppppppro",
            "opppppppppppso",
            "osppppppsppsso",
            ".osspsppssso..",
            "..oo.oooooo...");

        // A bowl of creamy soup with bits of mushroom.
        // Made on first use: the rows below are set after this line in the type's start-up.
        static PixelImage _mushroomSoup;
        static PixelImage MushroomSoup => _mushroomSoup ??= PixelImage.FromRows(BowlColors, SoupRows).Outlined(Outline);

        static readonly string[] SoupRows =
        {
            "..w...w...",
            "...w...w..",
            ".LLmLLLmL.",
            "bMMMmMMMmb",
            "bbbbbbbbbb",
            ".bBBBBBBb.",
            "..bBBBBb..",
            "...bbbb...",
        };

        // The same three dishes in each food's own colours (2026-11-11, the content audit: sixteen dishes shared three
        // pictures, so foods with different buffs could not be told apart).
        static PixelImage Dish(Dictionary<char, Rgba> basis, string[] rows, Dictionary<char, Rgba> colors)
        {
            var merged = new Dictionary<char, Rgba>(basis);
            foreach (var (key, color) in colors) merged[key] = color;
            return PixelImage.FromRows(merged, rows).Outlined(Outline);
        }

        static PixelImage Soup(string hex)
        {
            var ramp = Ramp.Of(hex);
            return Dish(BowlColors, SoupRows, new Dictionary<char, Rgba> { ['L'] = ramp.Light, ['M'] = ramp.Main, ['m'] = ramp.Shade });
        }

        static PixelImage Fry(string hex, string side)
        {
            var ramp = Ramp.Of(hex);
            return Dish(BowlColors, FryRows, new Dictionary<char, Rgba> { ['o'] = ramp.Light, ['R'] = ramp.Main, ['M'] = ramp.Shade, ['g'] = Rgba.Hex(side) });
        }

        static PixelImage Skewer(string hex)
        {
            var ramp = Ramp.Of(hex);
            return Dish(FoodColors, SkewerRows, new Dictionary<char, Rgba> { ['L'] = ramp.Light, ['M'] = ramp.Main, ['m'] = ramp.Shade });
        }

        public static PixelImage Consumable(ConsumableDefinition consumable) => consumable.IsTonic ? Tonic(consumable) : consumable.Id switch
        {
            "roasted_mushroom" => RoastedMushroom,
            "spicy_fry" => SpicyFry,
            "mushroom_soup" => MushroomSoup,
            "recall_scroll" => RecallScroll,
            "map_scrap" => MapScrap,
            "mana_potion" => ManaPotion,
            "grilled_fish" => RampedOwn(Fish16, Ramp.Of("#C4783E")),
            "fish_stew" => Soup("#C88A4A"),
            "eel_skewer" => Fry("#7A6A4A", "#E0B050"),
            "abyss_feast" => Soup("#8A6AD0"),
            "glow_stirfry" => Fry("#5FE0C8", "#8AD05A"),
            "frost_sorbet" => Soup("#BFE8FF"),
            "star_punch" => Soup("#FF9AB8"),
            "baked_potato" => Skewer("#C8A060"),
            "grilled_corn" => Fry("#F2D04A", "#8AD05A"),
            "kimchi_stew" => Soup("#E0482A"),
            "fried_egg" => Skewer("#F6E6A0"),
            "steamed_crab" => Soup("#F07850"),
            "fried_shrimp" => Fry("#F08870", "#F2D04A"),
            "warm_milk" => Soup("#F6F2E8"),
            "rainbow_stew" => Soup("#B8E070"),
            _ => Potion,
        };


        // A hoe (Ninja Adventure, pixel-boy and AAA, CC0, 2026-11-11, Docs/ArtSources.md).
        static readonly PixelImage HoeIcon = PixelImage.FromRows(new Dictionary<char, Rgba>
            {
                ['o'] = Rgba.Hex("#15100E"),
                ['a'] = Rgba.Hex("#FFAD5D"),
                ['b'] = Rgba.Hex("#ABC2BC"),
                ['c'] = Rgba.Hex("#8D977F"),
                ['e'] = Rgba.Hex("#E66A3A"),
            },
            "...........oo...",
            ".........ooaao..",
            "........obeaao..",
            ".......obbbeo...",
            ".......obbbbo...",
            ".......ocbbcco..",
            "......oaeccbbo..",
            ".....oaeaoobcco.",
            "....oaaao.obcco.",
            "...oaaao..obcco.",
            "..oaaao..obccco.",
            ".oaeao...obccco.",
            "oaeao....ooooo..",
            "oeao............",
            ".oo.............");

        // A rod with its line and float.
        static readonly PixelImage FishingRodIcon = PixelImage.FromRows(new Dictionary<char, Rgba>(Common)
            {
                ['h'] = Rgba.Hex("#9A7452"),
                ['H'] = Rgba.Hex("#6A4A32"),
                ['l'] = Rgba.Hex("#C8D0DC"),
                ['r'] = Rgba.Hex("#E8485A"),
            },
            ".........h",
            "........hl",
            ".......h.l",
            "......h..l",
            ".....h...l",
            "....h....l",
            "...h.....r",
            "..h......w",
            ".HH.......",
            "HH........").Outlined(Outline);

        // The float on a line in the water, red over white, drawn in the world where a line went in.
        public static readonly PixelImage Bobber = PixelImage.FromRows(new Dictionary<char, Rgba>(Common)
            {
                ['r'] = Rgba.Hex("#E8485A"),
                ['R'] = Rgba.Hex("#A8243A"),
            },
            "..r..",
            ".rrR.",
            ".wwR.",
            "..w..").Outlined(Outline);

        // ---- Materials ----

        static Dictionary<char, Rgba> RockAnd(Ramp ore) => new Dictionary<char, Rgba>(Common)
        {
            ['L'] = Rgba.Hex("#9C9088"),
            ['M'] = Rgba.Hex("#7C7068"),
            ['m'] = Rgba.Hex("#5C524C"),
            ['d'] = Rgba.Hex("#423A36"),
            ['O'] = ore.Light,
            ['o'] = ore.Main,
            ['p'] = ore.Shade,
        };

        static readonly string[] Stone =
        {
            "...LLL....",
            "..LMMMLm..",
            ".LMMMMMMm.",
            ".MMMMMMmm.",
            ".mMMMMmmd.",
            "..dddddd..",
        };

        static readonly string[] OreChunk =
        {
            "...LLL....",
            "..LMOoLm..",
            ".LMMopMMm.",
            ".MOoMMOmm.",
            ".mopMMpmd.",
            "..dddddd..",
        };

        static readonly Dictionary<char, Rgba> BarColors = new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#E0E8F2"),
            ['M'] = Rgba.Hex("#AEBACA"),
            ['m'] = Rgba.Hex("#7A8698"),
            ['d'] = Rgba.Hex("#525C6C"),
        };

        static readonly PixelImage IronBar = BarOf(BarColors);

        // An ingot in the ramp's colours: the bar of Ninja Adventure (pixel-boy and AAA, CC0, 2026-11-11,
        // Docs/ArtSources.md) seen from a corner, its own outline kept.
        static PixelImage Bar(Ramp ramp) =>
            BarOf(new Dictionary<char, Rgba> { ['L'] = ramp.Light, ['M'] = ramp.Main, ['m'] = ramp.Shade, ['d'] = ramp.Dark });

        static PixelImage BarOf(Dictionary<char, Rgba> metal)
        {
            var colors = new Dictionary<char, Rgba>(metal) { ['o'] = Rgba.Hex("#15100E") };
            return PixelImage.FromRows(colors,
                "..........oo....",
                "........ooLLoo..",
                "......ooLLLLLLo.",
                "....ooLLLLLLLmo.",
                "..ooLLLLLLLMmmmo",
                ".oMLLLLLLMMMmmmo",
                "oMMMMLLmmMMMmdo.",
                "oMMMMMmmmMMddmo.",
                ".odMMMmmmddmmmmo",
                ".omddMmddmmmmmmo",
                "ommmmddmmmmmmoo.",
                "ommmmmmmmmmoo...",
                ".oommmmmmoo.....",
                "...oommoo.......",
                ".....oo.........");
        }

        // A stretched hide: four legs pinned out (rat and wolf pelts).
        static readonly string[] Pelt =
        {
            "L........L",
            ".LMMMMMMm.",
            "..LwMMMm..",
            "..MMMMMm..",
            "..MMMMmm..",
            ".MMMmmmmd.",
            "m........d",
        };

        // A beetle's or crab's back plate, ridged down the middle.
        static readonly string[] Carapace =
        {
            "...LLMM...",
            "..LwMmMm..",
            ".LwMMmMMm.",
            ".LMMMmMMm.",
            ".MMMMmMmm.",
            "..MMmmmd..",
            "...mmdd...",
        };

        // A scorpion's curled sting.
        static readonly string[] Stinger =
        {
            "......LM..",
            ".....LwMm.",
            "......MMm.",
            "..LM..Mm..",
            ".LwMMMm...",
            "..MMmm....",
            "...md.....",
        };

        // Overlapping scales, three rows.
        static readonly string[] ScaleRows =
        {
            "..LM..LM..",
            ".LwMmLwMm.",
            "..LMmLMm..",
            ".LwMmLwMm.",
            "..MmmMmm..",
            ".LMmdMmd..",
            "..md..md..",
        };

        // A hank of silk thread, wound round.
        static readonly string[] Silk =
        {
            "...LLMM...",
            "..LwwMMm..",
            ".LMmmmmMm.",
            ".LwwMMMMm.",
            ".MmmmmmMm.",
            "..MMMMmm..",
            "...mmdd...",
        };

        // A comet's core: a lump of ice with a white-hot middle, its tail streaming off to the upper right.
        static readonly string[] CometCore =
        {
            ".......L.L",
            "......L.L.",
            "...LLLLL..",
            "..LwwLMm..",
            ".LwwLMMm..",
            ".LLMMMmm..",
            ".MMMmmmd..",
            "..mmmdd...",
        };

        // A star's ember: a four-pointed star with a white-hot middle, sparks coming off it.
        static readonly string[] StarEmber =
        {
            "....L...w.",
            "....L.....",
            "...LwM....",
            "...LwM....",
            "LLLwwwMMm.",
            "..MMwMmm..",
            "...MMm....",
            ".w..Mm....",
            "....m...L.",
            "....d.....",
        };

        // A lock of a star lion's mane: three curved tongues of fire tied at the root.
        static readonly string[] LionMane =
        {
            "..L...L...",
            ".LL..LM.L.",
            ".LM.LwM.LM",
            "LwM.LMM.MM",
            "LMMLwMmLMm",
            ".MMMMMmMm.",
            ".mMMMmmm..",
            "..dwwwd...",
            "...mmm....",
            "...d.d....",
        };

        // Corona thread: a ring of silk wound round, an open middle and rays off it.
        static readonly string[] CoronaSilk =
        {
            "L...L...L.",
            ".L.LLL.M..",
            "..LwMMMm..",
            ".LwM..Mm..",
            "LLM....MmM",
            ".LM....Mm.",
            ".LMM..Mmm.",
            "..MMMMmm..",
            ".M.mmm.m..",
            "M...m...m.",
        };

        // Nebula thread: a wound ball with strands crossing, a loose end and two star glints.
        static readonly string[] NebulaSilk =
        {
            "......w...",
            "..LLMM....",
            ".LwLMMm...",
            "LMmLLmMm..",
            "LwMmmLMm.w",
            "MmLLMmmm..",
            ".MMmLMmm..",
            "..mmddm.L.",
            "......mL..",
        };

        // A crown of three points, a red stone in the band (the sunken crown).
        static readonly string[] Crown =
        {
            "L...L...L.",
            "LM.LwM.LM.",
            "LMLLMMmMm.",
            "LwMMrMMmm.",
            "LMMMMMmmd.",
            ".mmmmddd..",
        };

        // A mortar shell (D4): a round ball of dark iron, a gleam on its upper left, a fuse out of the top that is
        // already burning.
        static readonly string[] MortarShell =
        {
            ".......y..",
            "......ywr.",
            "......hy..",
            ".....h....",
            "..LMMHM...",
            ".LwMMMMm..",
            ".LMMMMmm..",
            ".MMMMmmd..",
            ".MMmmmdd..",
            "..mmddd...",
        };

        static readonly string[] Goo =
        {
            "....L.....",
            "...LM.....",
            "..LMMm....",
            ".LMwMMm...",
            ".MwMMMm...",
            ".MMMMmm...",
            "..mmmd....",
        };

        // The miners' bait for the antlion (BE7): a sack tied shut with twine, the meat showing through a tear, a
        // copper bell on its side to shake the sand.
        static readonly string[] BaitBundle =
        {
            "....hh......",
            "...hssh.....",
            "....HH......",
            "..LLMMMM....",
            ".LMMMMMMm...",
            ".LMrrMMMmm..",
            ".MMrrrMMmmy.",
            ".MMMrMMmmyY.",
            "..mMMMmmdY..",
            "...mmmdd....",
        };

        public static PixelImage MinerBait => Ramped(BaitBundle, Ramp.Of("#B89060"));

        // The calling items (BE5's, drawn in BE7): a war horn of the band's metal, bound in gold, a bone mouthpiece.
        // What sounds in its mouth tells the band apart: nothing (iron), a cold light (mithril), embers (obsidian),
        // a violet eye (void), a star (stardust). 'g' is that light, 'G' its dim edge.
        static readonly string[] CallHorn =
        {
            ".........LLLLL.",
            "........LGGGGGM",
            "........LGgggGm",
            "........LMGGGMm",
            ".........LMMMm.",
            ".........yyyY..",
            ".........LMMm..",
            "........LMMMm..",
            "......LLMMMmd..",
            "...yLLMMMMmd...",
            "ssYyMMMmmdd....",
            "sHHYmmdd.......",
        };

        // The motes round the mouth of the higher horns: void's drift, stardust's twinkle.
        static readonly string[] CallHornVoid =
        {
            "....g....LLLLL.",
            "........LGGGGGM",
            "........LGgwgGm",
            "..G.....LMGGGMm",
            ".........LMMMm.",
            ".........yyyY..",
            ".........LMMm.g",
            "........LMMMm..",
            "......LLMMMmd..",
            "...yLLMMMMmd...",
            "ssYyMMMmmdd....",
            "sHHYmmdd.......",
        };

        static readonly string[] CallHornStar =
        {
            "...w.....LLLLL.",
            "..wgw...LgggggM",
            "...w....LgwwwgM",
            "........LMgggMm",
            ".........LMMMm.",
            ".........yyyY..",
            ".........LMMm.w",
            "........LMMMm..",
            "......LLMMMmd..",
            "...yLLMMMMmd...",
            "ssYyMMMmmdd....",
            "sHHYmmdd.......",
        };

        static PixelImage Horn(string[] rows, string metal, string glow, string dim)
        {
            var ramp = Ramp.Of(metal);
            var colors = new Dictionary<char, Rgba>(Common)
            {
                ['L'] = ramp.Light,
                ['M'] = ramp.Main,
                ['m'] = ramp.Shade,
                ['d'] = ramp.Dark,
                ['g'] = Rgba.Hex(glow),
                ['G'] = Rgba.Hex(dim),
            };
            return PixelImage.FromRows(colors, rows).Outlined(Outline);
        }

        // The warden's sigil stone: a slab off the ruin with the plates' rune cut in it and lit, a sliver of rift
        // shard set at its foot (the recipe: a rift shard and stone).
        static readonly string[] SigilStone =
        {
            "...LLLLLL...",
            "..LMMMMMMm..",
            ".LMMMggMMMm.",
            ".LMMgMMgMMm.",
            ".LMgMwwMgMm.",
            ".LMgMwwMgMm.",
            ".LMMgMMgMMm.",
            ".LMMMggMMMm.",
            ".LMMMMgMMMm.",
            ".MMmMMgMMmm.",
            ".MmMMGGMMmd.",
            ".mmmGvvGmdd.",
            "..mdddddd...",
        };

        static PixelImage Sigil()
        {
            var ramp = Ramp.Of("#8E8894");
            var colors = new Dictionary<char, Rgba>(Common)
            {
                ['L'] = ramp.Light,
                ['M'] = ramp.Main,
                ['m'] = ramp.Shade,
                ['d'] = ramp.Dark,
                ['g'] = Rgba.Hex("#F2CC5C"),
                ['G'] = Rgba.Hex("#7A4CC8"),
                ['v'] = Rgba.Hex("#C8A8FF"),
            };
            return PixelImage.FromRows(colors, rows: SigilStone).Outlined(Outline);
        }

        /// <summary>The calling items' and the sigil stone's icons by id (null for any other id), for the preview too.</summary>
        public static PixelImage Calling(string id) => id switch
        {
            "call_iron" => Horn(CallHorn, "#A8ACB4", "#2A2420", "#3A3632"),
            "call_mithril" => Horn(CallHorn, "#6CCEE2", "#DFFBFF", "#2E7E92"),
            "call_obsidian" => Horn(CallHorn, "#54446E", "#FF9A3C", "#B8442A"),
            "call_void" => Horn(CallHornVoid, "#8A5CE6", "#E0B8FF", "#3A1C6E"),
            "call_stardust" => Horn(CallHornStar, "#E8DCA8", "#FFF6C8", "#B89A4A"),
            "warden_sigil" => Sigil(),
            _ => null,
        };

        // A cluster of three upright crystals (ice crystal, 2026-11-11: it shared the stone's picture).
        static readonly string[] Shard =
        {
            "....L.....",
            "...LwM....",
            "...LwM.L..",
            ".L.LMm.LM.",
            "LwMLMmLwMm",
            "LMmLMmLMmd",
            "MMmMMmMmmd",
            ".mmddddmd.",
        };

        // A heart with a bright core (the lava titan's heart, 2026-11-11: it drew as the stone).
        static readonly string[] Heart =
        {
            ".LL...LL..",
            "LwML.LwMm.",
            "LwMMMMMMmd",
            "MMMwwMMMmd",
            ".MMwMMMmd.",
            "..MMMMmd..",
            "...Mmmd...",
            "....dd....",
        };


        static PixelImage MakeBarrel()
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            for (int x = 7; x < 15; x++)
            {
                image[x, 6] = Outline;
                image[x, 7] = x == 14 ? Outline : SteelLight;
                image[x, 8] = x == 14 ? Outline : Steel;
                image[x, 9] = Outline;
            }
            for (int y = 5; y <= 10; y++)
            {
                for (int x = 5; x <= 9; x++) image[x, y] = y == 5 || y == 10 || x == 5 || x == 9 ? Outline : SteelDark;
            }
            return image;
        }

        // A small white hen, side on, facing left; two frames, its head up and pecking.
        public static PixelImage Chicken(int frame) => PixelImage.FromRows(ChickenColors, frame % 2 == 0 ? ChickenUp : ChickenPeck).Outlined(Outline);

        static readonly Dictionary<char, Rgba> ChickenColors = new Dictionary<char, Rgba>(Common)
        {
            ['W'] = Rgba.Hex("#F6F2E8"),
            ['G'] = Rgba.Hex("#C8C0B0"),
            ['R'] = Rgba.Hex("#E0402A"),
            ['Y'] = Rgba.Hex("#F2B840"),
        };

        static readonly string[] ChickenUp =
        {
            ".R......",
            "WW......",
            "YWW...WW",
            ".WWWWWW.",
            ".WWWGGW.",
            "..WWWW..",
            "...YY...",
        };

        static readonly string[] ChickenPeck =
        {
            "........",
            "......WW",
            ".R..WWW.",
            "WWWWWWW.",
            "YWWWGGW.",
            "..WWWW..",
            "...YY...",
        };

        // A small black-and-white cow, side on, facing left; two frames, head up and grazing.
        public static PixelImage Cow(int frame) => PixelImage.FromRows(CowColors, frame % 2 == 0 ? CowUp : CowGraze).Outlined(Outline);

        // A sheep (2026-11-09): a cream fleece in puffs, a dark face and legs; head up, then down grazing.
        public static PixelImage Sheep(int frame) => PixelImage.FromRows(SheepColors, frame % 2 == 0 ? SheepUp : SheepGraze).Outlined(Outline);

        static readonly Dictionary<char, Rgba> SheepColors = new Dictionary<char, Rgba>(Common)
        {
            ['W'] = Rgba.Hex("#F4F0E6"),
            ['w'] = Rgba.Hex("#D6CCBA"),
            ['K'] = Rgba.Hex("#3A322C"),
            ['e'] = Rgba.Hex("#F2E6C8"),
        };

        static readonly string[] SheepUp =
        {
            "....w.w.w...",
            ".KK.wWwWwWw.",
            "KeKwWWWWWWWw",
            "KKKWWWwWWWWW",
            ".KwWWWWWWwWW",
            "..wWWWWWWWWw",
            "...wwwwwwww.",
            "...K.K..K.K.",
        };

        static readonly string[] SheepGraze =
        {
            "............",
            "....w.w.w...",
            "...wWwWwWwW.",
            "..wWWWWWWWWw",
            ".KWWWwWWWWWW",
            "KeKWWWWWWwWW",
            "KKKwwwwwwww.",
            "...K.K..K.K.",
        };

        static readonly string[] Fleece =
        {
            "..L.L.L...",
            ".LMLMLML..",
            "LMMMLMMMm.",
            "MMLMMMLMm.",
            ".MMMMMMm..",
            "..mmdmm...",
        };

        static readonly Dictionary<char, Rgba> CowColors = new Dictionary<char, Rgba>(Common)
        {
            ['W'] = Rgba.Hex("#F6F2E8"),
            ['K'] = Rgba.Hex("#2A2420"),
            ['P'] = Rgba.Hex("#F0A0A0"),
            ['G'] = Rgba.Hex("#C8C0B0"),
        };

        static readonly string[] CowUp =
        {
            "KK..........",
            "WKW.........",
            "WWWWWKKWWWW.",
            "PWWWKKWWWKWW",
            ".WWWWWWWWWWW",
            ".WWKKWWWWKKW",
            "..K.K....K.K",
        };

        static readonly string[] CowGraze =
        {
            "............",
            "....WKKWWWW.",
            "KK.WKKWWWKWW",
            "WKWWWWWWWWWW",
            "WWWWKWWWWKKW",
            "PW.K.K...K.K",
            "............",
        };

        // A crab, front on.
        static readonly string[] Crab =
        {
            "L......L",
            "MM....MM",
            ".M.ww.M.",
            ".MMMMMM.",
            "MMmMMmMM",
            ".m.mm.m.",
        };


        // A small jar with a cloth top, for pickles.
        static readonly string[] Pickles =
        {
            ".hhhhhh.",
            ".SSSSSS.",
            "..LMMm..",
            ".LwMMmd.",
            ".LMMMmd.",
            ".MMMmmd.",
            "..mmdd..",
        };

        // A round coin with a square hole and a glint.
        static readonly string[] CoinRows =
        {
            "..LLLM..",
            ".LwLMMm.",
            "LLMddMmd",
            "LMMddmmd",
            ".MMmmmd.",
            "..mmdd..",
        };

        // A cog with a hole through it.
        static readonly string[] Cog =
        {
            "...LM.LM...",
            "...LMMMm...",
            ".LMMLwMMmd.",
            ".LMMm.MMmd.",
            "LMMm...mMmd",
            ".MMm...mmd.",
            ".MMMmmmmmd.",
            "..mMmmmmd..",
            "...md.md...",
        };

        // A coil of wire with its end loose.
        static readonly string[] Coil =
        {
            "...LLMM...",
            "..LwMMmm..",
            ".LMd..dmm.",
            ".LM....mm.",
            ".LMd..dmm.",
            "..MMmmmd..",
            "...Mmmd.MM",
            "........Mm",
        };

        // A green board with copper tracks and a black chip.
        static readonly string[] Board =
        {
            "MMMMMMMMMM",
            "MyMMkkkMyM",
            "MyyMkkkMYM",
            "MMyMkkkyyM",
            "MMyyyMMMMM",
            "MLMMyMMLMM",
            "MMMMyyyMMm",
            "mmmmmmmmmm",
        };

        static readonly string[] Spores =
        {
            "..LM......",
            ".LwMm..LM.",
            ".MMmm.LwMm",
            "..mm..MMmm",
            "...LM..mm.",
            "..LwMm....",
            "..MMmm....",
            "...mm.....",
        };

        static readonly string[] CapMushroom =
        {
            "..LLLL....",
            ".LMwMMm...",
            "LMwMMMMm..",
            "MMMMMMmm..",
            ".dmmmmd...",
            "...sS.....",
            "...sS.....",
            "..sSSS....",
        };

        static readonly string[] Seeds =
        {
            "..........",
            "..LM...LM.",
            ".LwMm.LwMm",
            "..mm...mm.",
            "....LM....",
            "...LwMm...",
            "....mm....",
        };

        static readonly Dictionary<char, Rgba> PepperColors = new Dictionary<char, Rgba>(Common)
        {
            ['g'] = Rgba.Hex("#8AD05A"),
            ['G'] = Rgba.Hex("#4E8A34"),
            ['L'] = Rgba.Hex("#FF8A5A"),
            ['M'] = Rgba.Hex("#E0402A"),
            ['m'] = Rgba.Hex("#A82418"),
            ['d'] = Rgba.Hex("#6E140E"),
        };

        static readonly PixelImage Pepper = PixelImage.FromRows(PepperColors,
            "....GG....",
            "...GgG....",
            "..LMMw....",
            ".LMMMMm...",
            ".MMMMMm...",
            "..MMMmm...",
            "...mmd....",
            "....d.....").Outlined(Outline);


        // A watering can (Ninja Adventure, pixel-boy and AAA, CC0, 2026-11-11, Docs/ArtSources.md).
        // A scale off the red dragon: ribbed down the middle, a warm glow still along its root.
        static readonly PixelImage DragonScale = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#F0705A"), ['M'] = Rgba.Hex("#C8322A"), ['m'] = Rgba.Hex("#8E1E22"), ['d'] = Rgba.Hex("#561620"),
            ['g'] = Rgba.Hex("#FFC36A"), ['G'] = Rgba.Hex("#F07A2E"),
        }, new[]
        {
            "...GggG...",
            "..GMggMm..",
            ".LMMLMMmm.",
            "LMMMLMMmmd",
            "LMMmLMMmmd",
            "LMMMLMmmmd",
            ".MMmLMmmd.",
            ".MmMLMmmd.",
            "..MmLmmd..",
            "...mLmd...",
            "....md....",
        }).Outlined(Outline);

        // A scale off the hydra's neck: black and long, a ridge down it, its lit mark at the root and a drop still coming
        // out from under it.
        static readonly PixelImage HydraScale = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#6E8C88"), ['M'] = Rgba.Hex("#32464A"), ['m'] = Rgba.Hex("#1E2C30"), ['d'] = Rgba.Hex("#121A1E"),
            ['g'] = Rgba.Hex("#8CEBC8"), ['G'] = Rgba.Hex("#2E8F82"), ['w'] = Rgba.Hex("#F0FFFA"), ['b'] = Rgba.Hex("#38B1AC"),
        }, new[]
        {
            "..LL....mm..",
            ".LMMLLLMMmd.",
            ".LMgMLMgMmd.",
            ".LMGgLgGMmd.",
            "..LMGLGMmd..",
            "..LMMLMMmd..",
            "...LMLMmd...",
            "...LMLMmd...",
            "....LLmd..g.",
            "....LMmd.gwb",
            ".....Ld..gbb",
            ".....d....b.",
        }).Outlined(Outline);

        // A tooth of the vein eater: bone at the root, the metals it ate in bands down to the point.
        static readonly PixelImage VeinFang = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#F6EBD0"), ['M'] = Rgba.Hex("#D8C49A"), ['m'] = Rgba.Hex("#A58A62"), ['d'] = Rgba.Hex("#6E5640"),
            ['C'] = Rgba.Hex("#F09A5A"), ['c'] = Rgba.Hex("#B8602E"), ['S'] = Rgba.Hex("#D4E4F4"), ['s'] = Rgba.Hex("#7E98B4"),
            ['V'] = Rgba.Hex("#9AF0EE"), ['v'] = Rgba.Hex("#3E9CA8"),
        }, new[]
        {
            ".mMMm.......",
            "mLLMMmd.....",
            "MLLLMMmd....",
            "MCCCcccmd...",
            ".LLLMMMmmd..",
            ".MLLLMMMmd..",
            "..SSSSssssd.",
            "..MLLMMMmmd.",
            "...LLLMMmmd.",
            "....VVVvvvd.",
            ".....LLMmmd.",
            "......LLMmd.",
            ".......LLmd.",
            "........LMd.",
            ".........Ld.",
        }).Outlined(Outline);

        // A petal off the swordsman's blade that has become an edge itself: pink at the root, steel along the cut.
        static readonly PixelImage PetalBlade = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['w'] = Rgba.Hex("#FFFFFF"), ['S'] = Rgba.Hex("#DCE6F4"), ['P'] = Rgba.Hex("#FFC4DA"), ['p'] = Rgba.Hex("#F088B0"),
            ['r'] = Rgba.Hex("#C04E82"), ['d'] = Rgba.Hex("#7A2E5A"),
        }, new[]
        {
            "............ww",
            "..........wwS.",
            "........wwSP..",
            "......wwSPPp..",
            ".....wSPPPpp..",
            "....wSPPPpprd.",
            "...wSPPPpppr..",
            "...wPPPppprd..",
            "..wSPPpppr....",
            "..wPPppprd....",
            "..wPpprrd.....",
            "..Sprrd.......",
            ".rrd..........",
            "rd............",
        }).Outlined(Outline);

        // A stud off the black knight's plate: dark iron, its rim caught by a cold light, a red stone gone dull.
        static readonly PixelImage BlackIronBadge = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#A4B0CC"), ['M'] = Rgba.Hex("#5A6480"), ['m'] = Rgba.Hex("#3A4158"), ['d'] = Rgba.Hex("#242838"),
            ['R'] = Rgba.Hex("#F0808A"), ['r'] = Rgba.Hex("#B82E44"), ['k'] = Rgba.Hex("#6A1830"),
        }, new[]
        {
            "......LM......",
            ".....LMMm.....",
            "..L..LMmd..m..",
            "..LMLMMMmmmd..",
            "...LMmmmdmd...",
            ".LLMmdRrdmmmm.",
            "LMMMmRrrkdMmmd",
            "MMmmmrrrkdmmdd",
            ".mmdmdrkddmdd.",
            "...MmdddMmd...",
            "..MmdmMmmdmd..",
            "..m..MMmd..d..",
            ".....mmmd.....",
            "......md......",
        }).Outlined(Outline);

        // The mother's spool: pale silk wound fat on dark wood, its end still hanging.
        static readonly PixelImage MotherSpool = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['B'] = Rgba.Hex("#B07A54"), ['b'] = Rgba.Hex("#7A4A38"), ['k'] = Rgba.Hex("#4A2A2A"),
            ['w'] = Rgba.Hex("#FFFFFF"), ['W'] = Rgba.Hex("#E8F0D0"), ['s'] = Rgba.Hex("#B4C890"), ['d'] = Rgba.Hex("#6E8A5A"),
        }, new[]
        {
            ".BBBBBBBBbb..",
            "BBbbbbbbbbkk.",
            ".kkkkkkkkkk..",
            "..wWWsWWsd...",
            ".wWWsWWWssd..",
            ".wWsWWWsWsd..",
            ".wsWWWsWWsdW.",
            ".wWWWsWWssd.W",
            ".wWWsWWsWsd.W",
            "..wsWWsWsd.W.",
            ".BBBBBBBBbbW.",
            "BBbbbbbbbbkkW",
            ".kkkkkkkkkk.W",
        }).Outlined(Outline);

        // A spring out of the colossus: a flat coil of royal brass with its hook, still tight.
        static readonly PixelImage ColossusSpring = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['L'] = Rgba.Hex("#FFF0B0"), ['M'] = Rgba.Hex("#E8BC54"), ['m'] = Rgba.Hex("#A8742C"), ['d'] = Rgba.Hex("#64401E"),
            ['c'] = Rgba.Hex("#7CE8F0"),
        }, new[]
        {
            "....LLLMMm.....",
            "..LLMMMMMMmm...",
            ".LMMm....mMmd..",
            ".LMd..LLm..Mmd.",
            "LMm.LLMMMm.mMd.",
            "LMd.LMd.dMm.Mmd",
            "MMd.Mm.c.Mm.Mmd",
            "MMd.Mm.ccMm.Mmd",
            "MMm.mMm.mMd.Mmd",
            ".MMd.mMMMd.mMd.",
            ".mMm..ddd.mMmd.",
            "..mMmm...mMmd..",
            "...mMMMMMMmd.LM",
            ".....mmmmMMMMMm",
            "..........mmmd.",
        }).Outlined(Outline);

        // A broken plate off one of the gate's two keepers: the white one's with frost along the break, the ashen one's with embers.
        static PixelImage WarderShard(Ramp plate, Rgba glow, Rgba spark) => PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['L'] = plate.Light, ['M'] = plate.Main, ['m'] = plate.Shade, ['d'] = plate.Dark, ['g'] = glow, ['w'] = spark,
        }, new[]
        {
            "....LLLL......",
            "..LLMMMMLL....",
            ".LMMMMMMMMmm..",
            ".LMmmmmmmMMmd.",
            "LMMmLMMMdmMMmd",
            "LMMmMgwMdmMmmd",
            "LMMmMwgMdmMmg.",
            ".MMmmMMddmMgw.",
            ".LMMmmmdmMgg..",
            "..MMMMMMMgw...",
            "..mMMMgMggd...",
            "...mMgwgd.....",
            "....mgd..w....",
            ".....d........",
        }).Outlined(Outline);

        // The hero's crest on its ribbon: the blue washed out, the gold worn to brass, the sun on it still to be made out.
        static readonly PixelImage FadedCrest = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['B'] = Rgba.Hex("#A8BCD8"), ['b'] = Rgba.Hex("#7088AC"), ['n'] = Rgba.Hex("#465878"),
            ['L'] = Rgba.Hex("#F4E4B4"), ['M'] = Rgba.Hex("#C8A868"), ['m'] = Rgba.Hex("#8E7044"), ['d'] = Rgba.Hex("#584430"), ['w'] = Rgba.Hex("#FFFBEA"),
        }, new[]
        {
            "..BBb...bbn..",
            "..BBbb.bbnn..",
            "...BBbbbnn...",
            "....LMMm.....",
            "..LLMLMMmm...",
            ".LMMmLMmMMmd.",
            ".LMmMwLMmMmd.",
            "LLLLwwwLMMmmd",
            ".MMmMwLMmMmd.",
            ".MMMmLMmMMmd.",
            "..mMMMMMmmd..",
            "...mmMmmd....",
            ".....md......",
        }).Outlined(Outline);

        // The old king's sceptre snapped in two: a violet stone in claws of old gold, still lit, splinters at the break.
        static readonly PixelImage BrokenScepter = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['w'] = Rgba.Hex("#FFF0FF"), ['V'] = Rgba.Hex("#D890FF"), ['v'] = Rgba.Hex("#8A3ED8"), ['k'] = Rgba.Hex("#4A1E86"),
            ['L'] = Rgba.Hex("#FFE08A"), ['M'] = Rgba.Hex("#C8943A"), ['m'] = Rgba.Hex("#7E5426"),
            ['S'] = Rgba.Hex("#7A6C8C"), ['s'] = Rgba.Hex("#4A4060"), ['d'] = Rgba.Hex("#2E2640"),
        }, new[]
        {
            ".........L.....",
            "........LVVvM..",
            ".......LVwVvvM.",
            ".......MVVvvkm.",
            ".......MvvvkkmM",
            "......LMMvkkmm.",
            ".....LSsMMMmm..",
            "....MSSsdmm....",
            "....mSsd.......",
            "...w.sd........",
            ".....V..w......",
            ".SS.....V......",
            "SSsd...........",
            "LMsd...........",
            ".Mm............",
        }).Outlined(Outline);

        // A black pinion the apostle left in the court: a pale quill down a dark vane, violet where the light catches it.
        static readonly PixelImage Feather = PixelImage.FromRows(new Dictionary<char, Rgba>
        {
            ['q'] = Rgba.Hex("#D8CCF4"),
            ['v'] = Rgba.Hex("#8A6CD0"),
            ['B'] = Rgba.Hex("#54467A"),
            ['b'] = Rgba.Hex("#362C50"),
        },
            "...........vv.",
            ".........vvBBv",
            "........vBBqBv",
            ".......vBBqBBb",
            "......vBBqBBb.",
            ".....vBBqBBbb.",
            ".....vBqBBBb..",
            "....vBqBBbb...",
            "....vBqBBb....",
            "....BqBbb.....",
            "....qBb.......",
            "...q..........",
            "..q...........",
            ".q............").Outlined(Outline);

        static readonly PixelImage WateringCanIcon = PixelImage.FromRows(new Dictionary<char, Rgba>
            {
                ['o'] = Rgba.Hex("#15100E"),
                ['a'] = Rgba.Hex("#ABC2BC"),
                ['b'] = Rgba.Hex("#8D977F"),
                ['c'] = Rgba.Hex("#5F7160"),
            },
            "....oooo........",
            "..ooaaaao.......",
            ".oaaaooaao..oo..",
            "oaaoo..oao.oaao.",
            "oao...ooao.obaao",
            "oao.ooaabboccbao",
            "oaoocccaaacbbco.",
            "oaacccccaaacbo..",
            ".oaaccccaabcbo..",
            ".obbaaaabbaco...",
            ".oaabbbbaaaco...",
            ".oaaaaaaaaao....",
            ".oaaaaaaaaao....",
            ".oaaaaaaaao.....",
            "..oaaaaaoo......",
            "...ooooo........");

        static readonly Dictionary<string, PixelImage> MaterialIcons = new Dictionary<string, PixelImage>();

        public static PixelImage Material(MaterialDefinition material)
        {
            if (MaterialIcons.TryGetValue(material.Id, out var icon)) return icon;
            icon = MaterialIcon(material);
            MaterialIcons[material.Id] = icon;
            return icon;
        }

        static PixelImage MaterialIcon(MaterialDefinition material)
        {
            if (CoreArt.Draw(material.Id) is PixelImage core) return core;
            // A silver or gold crop: the plain one with a star in its corner.
            if (material.Base != null)
            {
                var plain = MaterialIcon(material.Base).Copy();
                var star = Rgba.Hex(material.Quality >= 2 ? "#F2C440" : "#D4DCE6");
                int right = plain.Width - 4, top = 0;
                foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (1, 1), (2, 1), (1, 2) }) plain[right + dx, top + dy] = star;
                foreach (var (dx, dy) in new[] { (1, -1), (-1, 1), (3, 1), (1, 3), (0, 0), (2, 0), (0, 2), (2, 2) })
                {
                    int x = right + dx, y = top + dy;
                    if (x >= 0 && y >= 0 && x < plain.Width && y < plain.Height && plain[x, y].A == 0) plain[x, y] = Outline;
                }
                return plain;
            }
            var placed = material.Places is TileType places && places != TileType.Wall ? TileArt.Object(places) : null;
            if (placed != null && material.Places == TileType.Conveyor)
            {
                // The frame alone is empty; the icon shows it with its belt.
                placed = placed.Copy();
                placed.Draw(Belt(0), 0, 0);
            }
            else if (placed != null && material.Places == TileType.FastConveyor)
            {
                placed = placed.Copy();
                placed.Draw(Belt(0, fast: true), 0, 0);
            }
            else if (placed != null && material.Places == TileType.UndergroundBelt)
            {
                placed = placed.Copy();
                placed.Draw(Underground(0), 0, 0);
            }
            else if (placed != null && material.Places == TileType.Splitter)
            {
                placed = placed.Copy();
                placed.Draw(SplitterArrows, 0, 0);
            }
            else if (placed != null && (material.Places == TileType.BigSmelter || material.Places == TileType.BigAssembler))
            {
                // The big machine's item is the small one's picture (it stands as four tiles of it): a 2×2 of squares in
                // the corner says which (2026-11-27, the art lint's twins).
                placed = placed.Copy();
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 5; x++)
                        placed[placed.Width - 5 + x, y] = x == 2 || y == 2 ? Outline : Rgba.Hex("#F2C440");
            }
            else if (placed != null && material.Places == TileType.Arm)
            {
                placed = placed.Copy();
                placed.Draw(RobotArm, 0, 0);
            }
            else if (placed != null && material.Places == TileType.Sprinkler)
            {
                placed = placed.Copy();
                placed.Draw(SprinklerHead, 0, 0);
            }
            else if (placed != null && material.Places == TileType.Harvester)
            {
                placed = placed.Copy();
                placed.Draw(HarvesterReel, 0, 0);
            }
            else if (placed != null && material.Places == TileType.Filter)
            {
                placed = placed.Copy();
                placed.Draw(SplitterArrows, 0, 0);
            }
            else if (placed != null && material.Places == TileType.Generator)
            {
                placed = placed.Copy();
                placed.Draw(Flame(0), 0, 0);
            }
            else if (placed != null && material.Places == TileType.WaterWheel)
            {
                placed = placed.Copy();
                placed.Draw(WaterWheel, 0, 0);
            }
            else if (placed != null && material.Places == TileType.Lever)
            {
                placed = placed.Copy();
                placed.Draw(LeverHandle, 0, 0);
            }
            if (placed != null) return placed;
            switch (material.Id)
            {
                case "copper_ore": return PixelImage.FromRows(RockAnd(Ramp.Of("#D6783F")), OreChunk).Outlined(Outline);
                case "iron_ore": return PixelImage.FromRows(RockAnd(Ramp.Of("#B8CCE4")), OreChunk).Outlined(Outline);
                case "copper_bar": return Bar(Ramp.Of("#D6783F"));
                case "iron_bar": return IronBar;
                case "mithril_ore": return PixelImage.FromRows(RockAnd(Ramp.Of("#8FE6F2")), OreChunk).Outlined(Outline);
                case "mithril_bar": return Bar(Ramp.Of("#7CD2E2"));
                case "queen_heart": return RampedOwn(Gem15, Ramp.Of("#FF6E9C"));
                case "void_ore": return PixelImage.FromRows(RockAnd(Ramp.Of("#B48CFF")), OreChunk).Outlined(Outline);
                // These five drew as plain stone until 2026-11-11 (the content audit).
                case "obsidian_ore": return PixelImage.FromRows(RockAnd(Ramp.Of("#6A5484")), OreChunk).Outlined(Outline);
                case "obsidian_bar": return Bar(Ramp.Of("#4E4266"));
                case "titan_heart": return Ramped(Heart, Ramp.Of("#FF6A2A"));
                case "glow_spore": return Ramped(Spores, Ramp.Of("#5FE0C8"));
                case "ice_crystal": return Ramped(Shard, Ramp.Of("#9CDCFF"));
                case "void_bar": return Bar(Ramp.Of("#9A74F0"));
                // The sixth tier (2026-12-01, Docs/LevelCap60.md): silvery blue, a star's cold light. A first look until the art pass.
                case "stardust_ore": return PixelImage.FromRows(RockAnd(Ramp.Of("#C4DCFF")), OreChunk).Outlined(Outline);
                case "stardust_bar": return Bar(Ramp.Of("#A8C8F0"));
                case "star_shard": return Ramped(Shard, Ramp.Of("#E8F0FF"));
                // The seventh tier (2026-12-29, LC7): sunlit gold, paler than a legendary's.
                case "orichalcum_ore": return PixelImage.FromRows(RockAnd(Ramp.Of("#FFC94A")), OreChunk).Outlined(Outline);
                case "orichalcum_bar": return Bar(Ramp.Of("#FFD468"));
                case "star_ember": return Ramped(StarEmber, Ramp.Of("#FFB23A"));
                case "lion_mane": return Ramped(LionMane, Ramp.Of("#F08A2E"));
                case "corona_silk": return Ramped(CoronaSilk, Ramp.Of("#FFC2D8"));
                case "comet_core": return Ramped(CometCore, Ramp.Of("#6EC8E8"));
                case "nebula_silk": return Ramped(NebulaSilk, Ramp.Of("#C878E8"));
                case "void_essence": return RampedOwn(Gem15, Ramp.Of("#C8A8FF"));
                case "slime_gel": return Ramped(Goo, Ramp.Of("#8CD94D"));
                // Hunting trophies (2026-11-27, Docs/Gear.md): a hide, a shell, a stinger, a hank of silk, a scale.
                case "apostle_feather": return Feather;
                case "dragon_scale": return DragonScale;
                case "hydra_scale": return HydraScale;
                // What the other bosses leave, for their gear (BossForge, Docs/CraftingCombos.md).
                case "vein_fang": return VeinFang;
                case "petal_blade": return PetalBlade;
                case "black_iron_badge": return BlackIronBadge;
                case "mother_spool": return MotherSpool;
                case "colossus_spring": return ColossusSpring;
                case "warder_white_shard": return WarderShard(Ramp.Of("#DCE8F4"), Rgba.Hex("#8CE0FF"), Rgba.Hex("#F4FDFF"));
                case "warder_ash_shard": return WarderShard(Ramp.Of("#6E646C"), Rgba.Hex("#F0702E"), Rgba.Hex("#FFD27A"));
                case "faded_crest": return FadedCrest;
                case "broken_scepter": return BrokenScepter;
                case "rat_pelt": return Ramped(Pelt, Ramp.Of("#9A7A5A"));
                case "frost_pelt": return Ramped(Pelt, Ramp.Of("#D8ECF4"));
                case "beetle_shell": return Ramped(Carapace, Ramp.Of("#6E8A4A"));
                case "crab_shell": return Ramped(Carapace, Ramp.Of("#D2603C"));
                case "scorpion_stinger": return Ramped(Stinger, Ramp.Of("#C8962E"));
                case "salamander_scale": return Ramped(ScaleRows, Ramp.Of("#E8502A"));
                case "void_lens": return RampedOwn(Gem15, Ramp.Of("#8C5AE8"));
                case "shadow_silk": return Ramped(Silk, Ramp.Of("#5A4A8A"));
                case "spider_silk": return Ramped(Silk, Ramp.Of("#E8E0D0"));
                case "rift_ichor": return Ramped(Goo, Ramp.Of("#5AE8D2"));
                case "warden_core": return RampedOwn(Gem15, Ramp.Of("#FFA83A"));
                case "mushroom_spore": return Ramped(Spores, Ramp.Of("#B07CE0"));
                case "mushroom": return Ramped(CapMushroom, Ramp.Of("#E8A866"));
                case "fire_pepper_seed": return Ramped(Seeds, Ramp.Of("#E8D27C"));
                case "fire_pepper": return Pepper;
                case "watering_can": return WateringCanIcon;
                case "fishing_rod": return FishingRodIcon;
                case "hoe": return HoeIcon;
                case "fertilizer": return Ramped(Goo, Ramp.Of("#8A6A3A"));
                case "glow_cap": return Ramped(CapMushroom, Ramp.Of("#6FE8D0"));
                case "frost_berry_seed": return Ramped(Seeds, Ramp.Of("#A8D8F0"));
                case "frost_berry": return RampedOwn(Gem15, Ramp.Of("#8CD8FF"));
                case "star_melon_seed": return Ramped(Seeds, Ramp.Of("#F2E08C"));
                case "star_melon": return Ramped(Goo, Ramp.Of("#F2C440"));
                case "cave_minnow": return RampedOwn(Fish16, Ramp.Of("#A8B4C0"));
                case "spore_catfish": return RampedOwn(Fish16, Ramp.Of("#9A7CB8"));
                case "ice_trout": return RampedOwn(Fish16, Ramp.Of("#8CD8FF"));
                case "crystal_eel": return RampedOwn(Fish16, Ramp.Of("#7CD2E2"));
                case "void_angler": return RampedOwn(Fish16, Ramp.Of("#7A5CC8"));
                case "firefly_catfish": return RampedOwn(Fish16, Ramp.Of("#E8D86A"));
                case "essence": return RampedOwn(Gem15, Ramp.Of("#C88CFF"));
                // Support crystals (Docs/Classes.md, 스킬 변형), each in the colour of what it does.
                case "support_area": return RampedOwn(Gem15, Ramp.Of("#7CE0C8"));
                case "support_multi": return RampedOwn(Gem15, Ramp.Of("#F2E25C"));
                case "support_haste": return RampedOwn(Gem15, Ramp.Of("#8CB4FF"));
                case "support_power": return RampedOwn(Gem15, Ramp.Of("#FF6E6E"));
                case "support_fire": return RampedOwn(Gem15, Ramp.Of("#FF9A3C"));
                case "support_cold": return RampedOwn(Gem15, Ramp.Of("#B4ECFF"));
                case "support_lightning": return RampedOwn(Gem15, Ramp.Of("#FFF6A0"));
                case "support_poison": return RampedOwn(Gem15, Ramp.Of("#7ED957"));
                case "support_dark": return RampedOwn(Gem15, Ramp.Of("#8A5AC8"));
                case "support_holy": return RampedOwn(Gem15, Ramp.Of("#FFE9A8"));
                case "support_pierce": return RampedOwn(Gem15, Ramp.Of("#C8C8D8"));
                case "support_duration": return RampedOwn(Gem15, Ramp.Of("#B48CFF"));
                case "support_leech": return RampedOwn(Gem15, Ramp.Of("#C83C5A"));
                case "rift_key": return RampedOwn(Gem15, Ramp.Of("#7A44E8"));
                case "rift_shard": return RampedOwn(Gem15, Ramp.Of("#E86ED8"));
                // Calling items (BE5): a plain gem in their band's colour until BE7 draws them.
                case "call_iron":
                case "call_mithril":
                case "call_obsidian":
                case "call_void":
                case "call_stardust":
                case "warden_sigil": return Calling(material.Id);
                case "pearl": return RampedOwn(Gem15, Ramp.Of("#EDE6DA"));
                case "serpent_scale": return RampedOwn(Gem15, Ramp.Of("#2E8C9A"));
                case "amber": return RampedOwn(Gem15, Ramp.Of("#E8A030"));
                case "antlion_jaw": return RampedOwn(Gem15, Ramp.Of("#E2D2A8"));
                case "general_crest": return RampedOwn(Gem15, Ramp.Of("#C8402A"));
                // Story keys of chapters 6 and 7 (EB0): stand-in gems until their own icons are drawn.
                case "colossus_core": return RampedOwn(Gem15, Ramp.Of("#E8C060"));
                case "whale_baleen": return VoidDevourerArt.Baleen();
                case "rotten_banner": return PlagueMarshalArt.BannerScrap();
                case "black_castle_key": return RampedOwn(Gem15, Ramp.Of("#4A4060"));
                case "hero_scabbard": return RampedOwn(Gem15, Ramp.Of("#5A8CD8"));
                case "sunken_crown": return Ramped(Crown, Ramp.Of("#E8C060"));
                case "lake_pike": return RampedOwn(Fish16, Ramp.Of("#5AA89A"));
                // Fish, crops and goods added 2026-11-11 (the content audit: a fish or two per biome, crops for the crystal,
                // lake and sand caves).
                case "glow_tetra": return RampedOwn(Fish16, Ramp.Of("#5FE0C8"));
                case "frost_char": return RampedOwn(Fish16, Ramp.Of("#BFE8FF"));
                case "prism_carp": return RampedOwn(Fish16, Ramp.Of("#E8B8FF"));
                case "lake_perch": return RampedOwn(Fish16, Ramp.Of("#8AA858"));
                case "silver_eel": return RampedOwn(Fish16, Ramp.Of("#D8E0F0"));
                case "shadow_eel": return RampedOwn(Fish16, Ramp.Of("#4A3A70"));
                case "crystal_radish_seed": return Ramped(Seeds, Ramp.Of("#8C7CE0"));
                case "crystal_radish": return Ramped(Goo, Ramp.Of("#C8B8FF"));
                case "crystal_pickle": return Ramped(Pickles, Ramp.Of("#C8B8FF"));
                case "lotus_seed": return Ramped(Seeds, Ramp.Of("#5AA870"));
                case "lotus_root": return Ramped(Goo, Ramp.Of("#E8C8A8"));
                case "lotus_tea": return RampedOwn(Jar, Ramp.Of("#E8C8A8"));
                case "cactus_seed": return Ramped(Seeds, Ramp.Of("#7CC85A"));
                case "cactus_fruit": return Ramped(Goo, Ramp.Of("#E05A8A"));
                case "cactus_juice": return RampedOwn(Jar, Ramp.Of("#E05A8A"));
                case "iron_gear": return Ramped(Cog, Ramp.Of("#B8BCC4"));
                case "coin": return Ramped(CoinRows, Ramp.Of("#F2C440"));
                case "cave_potato_seed": return Ramped(Seeds, Ramp.Of("#B08850"));
                case "cave_berry_seed": return Ramped(Seeds, Ramp.Of("#E07080"));
                case "moon_grape_seed": return Ramped(Seeds, Ramp.Of("#A88AE0"));
                case "snow_cabbage_seed": return Ramped(Seeds, Ramp.Of("#C8F0C0"));
                case "ember_corn_seed": return Ramped(Seeds, Ramp.Of("#F2C060"));
                case "void_bean_seed": return Ramped(Seeds, Ramp.Of("#8A6AD0"));
                case "cave_potato": return Ramped(Goo, Ramp.Of("#B08850"));
                case "cave_berry": return RampedOwn(Gem15, Ramp.Of("#E04060"));
                case "moon_grape": return Ramped(Spores, Ramp.Of("#8A5AE0"));
                case "snow_cabbage": return Ramped(CapMushroom, Ramp.Of("#C8F0C0"));
                case "ember_corn": return RampedOwn(Gem15, Ramp.Of("#F2A030"));
                case "void_bean": return Ramped(Goo, Ramp.Of("#6A44B8"));
                case "berry_juice": return RampedOwn(Jar, Ramp.Of("#E04060"));
                case "moon_wine": return RampedOwn(Jar, Ramp.Of("#8A5AE0"));
                case "frost_juice": return RampedOwn(Jar, Ramp.Of("#8CD8FF"));
                case "star_wine": return RampedOwn(Jar, Ramp.Of("#F2C440"));
                case "pickled_pepper": return Ramped(Pickles, Ramp.Of("#E0402A"));
                case "kimchi": return Ramped(Pickles, Ramp.Of("#D8603A"));
                case "pickled_bean": return Ramped(Pickles, Ramp.Of("#6A44B8"));
                case "chicken": return Chicken(0);
                case "cow": return Cow(0);
                case "sheep": return Sheep(0);
                case "wool": return Ramped(Fleece, Ramp.Of("#F4F0E6"));
                case "milk": return RampedOwn(Jar, Ramp.Of("#F6F2E8"));
                case "cheese": return Ramped(Goo, Ramp.Of("#F2D060"));
                case "ammo": return Ramped(Seeds, Ramp.Of("#D8B050"));
                case "shell": return Ramped(MortarShell, Ramp.Of("#5A6474"));
                case "frost_ammo": return Ramped(Seeds, Ramp.Of("#8CD8FF"));
                case "fire_ammo": return Ramped(Seeds, Ramp.Of("#FF7A3C"));
                case "feed": return Ramped(Seeds, Ramp.Of("#D8B070"));
                case "egg": return Ramped(Goo, Ramp.Of("#F6F0E0"));
                // Pet eggs (Pets.cs), each in its creature's colour.
                case "slime_egg": return Ramped(Goo, Ramp.Of("#7CD06A"));
                case "bat_egg": return Ramped(Goo, Ramp.Of("#9A84C8"));
                case "wisp_egg": return Ramped(Goo, Ramp.Of("#9AE8F0"));
                case "crab_egg": return Ramped(Goo, Ramp.Of("#4AA0B4"));
                case "bait": return Ramped(Goo, Ramp.Of("#C87850"));
                case "miner_bait": return MinerBait;
                case "mayonnaise": return Ramped(Pickles, Ramp.Of("#F6F0D0"));
                case "cave_crab": return Ramped(Crab, Ramp.Of("#E06040"));
                case "cave_shrimp": return RampedOwn(Fish16, Ramp.Of("#F08870"));
                case "cave_snail": return Ramped(CapMushroom, Ramp.Of("#A08870"));
                case "copper_wire": return Ramped(Coil, Ramp.Of("#E08A4A"));
                case "circuit": return Ramped(Board, Ramp.Of("#4CA85A"));
                default: return PixelImage.FromRows(RockAnd(Ramp.Of("#7C7068")), Stone).Outlined(Outline);
            }
        }

        // Shapes from Ninja Adventure (pixel-boy and AAA, CC0, 2026-11-11, Docs/ArtSources.md), painted in the ramp
        // like the others; they bring their own outline ('o').
        static PixelImage RampedOwn(string[] rows, Ramp ramp)
        {
            var colors = new Dictionary<char, Rgba>(Common)
            {
                ['L'] = ramp.Light,
                ['M'] = ramp.Main,
                ['m'] = ramp.Shade,
                ['d'] = ramp.Dark,
                ['S'] = Rgba.Hex("#C8B496"),
                ['o'] = Outline,
            };
            return PixelImage.FromRows(colors, rows);
        }

        // A fish on its side, a white gleam on its back (Ninja Adventure's fish).
        static readonly string[] Fish16 =
        {
            "................",
            ".........oo.....",
            ".........oLo....",
            ".......oooLMo...",
            ".....oowwLMMMo..",
            "....oLLLLMLLMMo.",
            "...oLwLMMMMLooo.",
            "..owLLLMwLMo....",
            "..owLoMMMLMo....",
            "..owoooMMMMo....",
            "..ommoMMLLMo....",
            "..ommmmMMLo.....",
            ".oodmmmmMo......",
            ".owwmmmoo.......",
            "..ooooo.........",
            "................",
        };

        // A cut stone, lit facets to the upper left (Ninja Adventure's gem).
        static readonly string[] Gem15 =
        {
            "..oooooo.......",
            ".oLLLLLLoo.....",
            "oLLLLMMMLLoo...",
            "oLLLLMLLMMMMo..",
            "oLLLLMLLLMmmMo.",
            "oLLLLMLLMMMMmMo",
            "oLLLLMLMMMMMmMo",
            "oLLMMLMmMMMMmMo",
            "oMMMMMLLmmMMmMo",
            "omMMMMMMMMmmmMo",
            "oMmMMmmmMMMMMMo",
            "oMMmddmmmmMMMMo",
            "oMMMmmddmmmmmmo",
            "oMMmmmmmddmmmo.",
            ".oooooooooooo..",
        };

        // A stoppered jar, the drink in the ramp's colours (Ninja Adventure's water pot).
        static readonly string[] Jar =
        {
            "..ooooo..",
            ".oSSSSSo.",
            "osHHHHHso",
            "ossssssso",
            ".os...so.",
            "os.....so",
            "osLLLLLso",
            "osMMMMMso",
            "osMMMMMso",
            "ossssssso",
            ".ooooooo.",
        };

        static PixelImage Ramped(string[] rows, Ramp ramp)
        {
            var colors = new Dictionary<char, Rgba>(Common)
            {
                ['L'] = ramp.Light,
                ['M'] = ramp.Main,
                ['m'] = ramp.Shade,
                ['d'] = ramp.Dark,
                ['S'] = Rgba.Hex("#C8B496"),
            };
            return PixelImage.FromRows(colors, rows).Outlined(ramp.Outline);
        }

        // ---- Crops ----

        static readonly Dictionary<char, Rgba> CropColors = new Dictionary<char, Rgba>(Common)
        {
            ['g'] = Rgba.Hex("#8AD05A"),
            ['G'] = Rgba.Hex("#5A9A3A"),
            ['L'] = Rgba.Hex("#F6D0A0"),
            ['M'] = Rgba.Hex("#E8A866"),
            ['m'] = Rgba.Hex("#B8743E"),
            ['d'] = Rgba.Hex("#7E4A26"),
            ['c'] = Rgba.Hex("#D8C4A8"),
            ['C'] = Rgba.Hex("#B09474"),
            ['S'] = Rgba.Hex("#C8B496"),
            ['t'] = Rgba.Hex("#4A3426"),
            ['T'] = Rgba.Hex("#33241A"),
            // Watered soil, dark and a little blue.
            ['u'] = Rgba.Hex("#2E2C40"),
            ['U'] = Rgba.Hex("#1C1A2C"),
            ['r'] = Rgba.Hex("#E0402A"),
            ['R'] = Rgba.Hex("#A82418"),
            ['o'] = Rgba.Hex("#FF8A5A"),
        };

        // Planted soil under every crop, so a field reads as a field.
        static readonly string[] Soil =
        {
            "..tttttttt..",
            ".tTTTTTTTTt.",
        };

        static readonly string[][] CropStages =
        {
            new[]
            {
                "............",
                "............",
                "............",
                "............",
                ".....gg.....",
                "......G.....",
            },
            new[]
            {
                "............",
                "............",
                "............",
                ".....cc.....",
                "....cCCc....",
                ".....sS.....",
            },
            new[]
            {
                "............",
                "............",
                "....MMMM....",
                "...MwMMmm...",
                "....dmmd....",
                ".....sS.....",
            },
            new[]
            {
                ".LLLL.......",
                "LMwMMm......",
                "MMMMMmm.LL..",
                ".dmmmd.LwMm.",
                "...sS..dmmd.",
                "...sS...sS..",
            },
        };

        // A bushy pepper plant whose peppers redden as it ripens.
        static readonly string[][] PepperStages =
        {
            CropStagesSprout,
            new[]
            {
                "............",
                "............",
                "............",
                ".....g......",
                "....gGg.....",
                ".....G......",
            },
            new[]
            {
                "............",
                "....g.g.....",
                "...gGgGg....",
                "....gGg.....",
                "...g.G.g....",
                ".....G......",
            },
            new[]
            {
                "....g..g....",
                "...gGggGg...",
                "..ro.gG.or..",
                "..rR.G..rR..",
                "...R.G...R..",
                ".....G......",
            },
        };

        static string[] CropStagesSprout => CropStages[0];

        // Four steps as Docs/Farming.md describes: sprout, young, growing, ripe. Each crop has its own drawings (a
        // crop without any looks like a mushroom); watered soil is darker.
        public static PixelImage Crop(int stage) => Crop("mushroom", stage);

        public static PixelImage Crop(string id, int stage, bool watered = false)
        {
            // The new crops are the mushroom's and the pepper's drawings in colours of their own.
            var stages = FruitCrops.Contains(id) ? PepperStages : CropStages;
            var rows = new List<string>(stages[System.Math.Clamp(stage, 0, stages.Length - 1)]);
            rows.AddRange(watered ? Soil.Select(row => row.Replace('t', 'u').Replace('T', 'U')) : Soil);
            var colors = CropColors;
            if (CropTints.TryGetValue(id, out var tint))
            {
                colors = new Dictionary<char, Rgba>(CropColors);
                foreach (var pair in tint) colors[pair.Key] = pair.Value;
            }
            return PixelImage.FromRows(colors, rows.ToArray()).Outlined(Outline.WithAlpha(200));
        }

        // Crops drawn as a bush with fruit on it; the rest as the mushroom's head of leaves or cap.
        static readonly HashSet<string> FruitCrops = new HashSet<string>
        {
            "fire_pepper", "frost_berry", "star_melon", "cave_berry", "moon_grape", "ember_corn", "void_bean",
            "cactus_fruit",
        };

        static readonly Dictionary<string, Dictionary<char, Rgba>> CropTints = new Dictionary<string, Dictionary<char, Rgba>>
        {
            // Leafy potato tops, and a pale round cabbage.
            ["cave_potato"] = new Dictionary<char, Rgba> { ['L'] = Rgba.Hex("#B8E08A"), ['M'] = Rgba.Hex("#7CB850"), ['m'] = Rgba.Hex("#4E8A30") },
            ["snow_cabbage"] = new Dictionary<char, Rgba> { ['L'] = Rgba.Hex("#F0FFF0"), ['M'] = Rgba.Hex("#C8F0C0"), ['m'] = Rgba.Hex("#88C090") },
            // Red berries, purple grapes, golden corn, dark beans.
            ["cave_berry"] = new Dictionary<char, Rgba> { ['r'] = Rgba.Hex("#E04060"), ['R'] = Rgba.Hex("#A02040"), ['o'] = Rgba.Hex("#FF9AB0") },
            ["moon_grape"] = new Dictionary<char, Rgba> { ['r'] = Rgba.Hex("#8A5AE0"), ['R'] = Rgba.Hex("#5A30A8"), ['o'] = Rgba.Hex("#C8A8FF") },
            ["ember_corn"] = new Dictionary<char, Rgba> { ['r'] = Rgba.Hex("#F2A030"), ['R'] = Rgba.Hex("#B86A10"), ['o'] = Rgba.Hex("#FFE08A") },
            ["void_bean"] = new Dictionary<char, Rgba> { ['r'] = Rgba.Hex("#6A44B8"), ['R'] = Rgba.Hex("#3A2470"), ['o'] = Rgba.Hex("#B48CFF") },
            // A glowing teal cap.
            ["glow_cap"] = new Dictionary<char, Rgba> { ['L'] = Rgba.Hex("#C8FFF0"), ['M'] = Rgba.Hex("#6FE8D0"), ['m'] = Rgba.Hex("#2EA890") },
            // Pale blue berries.
            ["frost_berry"] = new Dictionary<char, Rgba> { ['r'] = Rgba.Hex("#8CD8FF"), ['R'] = Rgba.Hex("#4A8CC8"), ['o'] = Rgba.Hex("#E0F6FF") },
            // A pale violet radish top, a lotus pad, a green cactus with pink fruit (2026-11-11).
            ["crystal_radish"] = new Dictionary<char, Rgba> { ['L'] = Rgba.Hex("#E8E0FF"), ['M'] = Rgba.Hex("#B8A8F0"), ['m'] = Rgba.Hex("#7C6CC8") },
            ["lotus_root"] = new Dictionary<char, Rgba> { ['L'] = Rgba.Hex("#A8E0B8"), ['M'] = Rgba.Hex("#5AA870"), ['m'] = Rgba.Hex("#2E7848") },
            ["cactus_fruit"] = new Dictionary<char, Rgba> { ['r'] = Rgba.Hex("#E05A8A"), ['R'] = Rgba.Hex("#A02858"), ['o'] = Rgba.Hex("#FFB0C8") },
            // Round yellow melons with a pale star.
            ["star_melon"] = new Dictionary<char, Rgba> { ['r'] = Rgba.Hex("#F2C440"), ['R'] = Rgba.Hex("#B88A20"), ['o'] = Rgba.Hex("#FFF4C0") },
        };

        // ---- Projectiles ----

        static readonly Dictionary<char, Rgba> ArrowColors = new Dictionary<char, Rgba>(Common)
        {
            ['M'] = Rgba.Hex("#C8D0DC"),
            ['m'] = Rgba.Hex("#7A8494"),
        };

        // Points along +x; the view turns it the way it flies.
        public static readonly PixelImage Arrow = PixelImage.FromRows(ArrowColors,
            "ws......m..",
            ".shhhhhhMMM",
            "ws......m..");

        // A glowing ball in white and greys, for the view to tint with the shot's colour.
        public static readonly PixelImage Orb = Ball(spiky: false);

        // The weapon kinds' own shots (BasicAttack.Look, Docs/Weapons.md 묶음 B), along +x like the arrow.
        // A crossbow's bolt: short, thick, a broad steel head and stiff vanes.
        public static readonly PixelImage CrossbowBolt = PixelImage.FromRows(new Dictionary<char, Rgba>(ArrowColors) { ['L'] = Rgba.Hex("#F0F4FA") },
            "Hs.......m...",
            "HsshhhhhhMMm.",
            "HsshhhhhhMLLM",
            "Hs.......m...");

        // A gun's round: a white-hot head and a short tail of its own light, so a run of six reads as a dotted line.
        public static readonly PixelImage BulletShot = PixelImage.FromRows(new Dictionary<char, Rgba>
            { ['o'] = Rgba.Hex("#E8742A"), ['y'] = Rgba.Hex("#FFC94A"), ['Y'] = Rgba.Hex("#FFE9A0"), ['W'] = Rgba.White },
            ".....oyyy.",
            "o.ooyyYYWW",
            ".....oyyy.");

        // A cannon's shell: an iron ball lit from above, a gold band round it, its fuse burning behind.
        public static readonly PixelImage ShellShot = PixelImage.FromRows(new Dictionary<char, Rgba>
            {
                ['d'] = Rgba.Hex("#23222E"), ['m'] = Rgba.Hex("#474A5C"), ['M'] = Rgba.Hex("#6C7288"), ['L'] = Rgba.Hex("#B9C2D6"), ['W'] = Rgba.White,
                ['b'] = Rgba.Hex("#E0A93A"), ['B'] = Rgba.Hex("#A87420"), ['o'] = Rgba.Hex("#E8742A"), ['y'] = Rgba.Hex("#FFD45E"),
            },
            "......dddd..",
            "....ddMbMMd.",
            "....dMLbLMMd",
            "..odMLWbLMMd",
            "oyyyMLLbMMmd",
            ".oodMMMBMmmd",
            "....dmMBmmmd",
            "....ddmBmmd.",
            "......dddd..");

        // A boomerang seen from above, bent at its elbow; the view spins it as it flies.
        public static readonly PixelImage BoomerangShot = PixelImage.FromRows(new Dictionary<char, Rgba>(ArrowColors) { ['L'] = Rgba.Hex("#F0F4FA"), ['d'] = Rgba.Hex("#4A5262") },
            "..dMMMMd..",
            ".dLLMMMMd.",
            "dLMmddddd.",
            "dLMd......",
            "dMMd......",
            "dMMd......",
            "dMmd......",
            ".dd.......");

        // 방패 던지기's shield in flight, seen from above: a round shield, a dark rim, a steel face lit from the upper
        // left, a gold boss and four gold rivets off the middle so the spin shows; the view spins it as it flies.
        public static readonly PixelImage ShieldShot = PixelImage.FromRows(new Dictionary<char, Rgba>(ArrowColors)
            { ['L'] = Rgba.Hex("#F0F4FA"), ['d'] = Rgba.Hex("#3A4252"), ['y'] = Rgba.Hex("#FFD24A"), ['Y'] = Rgba.Hex("#B8860B"), ['r'] = Rgba.Hex("#C8423A") },
            "...ddddd...",
            ".ddLLMMMdd.",
            ".dLLyMMMMd.",
            "dLLMMMMrrmd",
            "dLMMMyyMrmd",
            "dMMMyyYMMmd",
            "dMrMMYYMmmd",
            "dMrrMMMmmmd",
            ".dMMMMymmd.",
            ".ddMmmmmdd.",
            "...ddddd...");

        // An orb's shot: a bigger ball inside a faint ring of its glow, in white and greys for the view to tint.
        public static readonly PixelImage OrbShot = MakeOrbShot();

        static PixelImage MakeOrbShot()
        {
            const int size = 13;
            var image = new PixelImage(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 6, dy = y - 6, d = System.MathF.Sqrt(dx * dx + dy * dy);
                    if (d <= 1.6f) image[x, y] = Rgba.White;
                    else if (d <= 3) image[x, y] = new Rgba(230, 230, 230);
                    else if (d <= 4.2f) image[x, y] = new Rgba(170, 170, 170);
                    else if (d > 5.4f && d <= 6.3f && (x + y) % 2 == 0) image[x, y] = new Rgba(200, 200, 200, 150);
                }
            image[5, 4] = Rgba.White;
            image[4, 5] = Rgba.White;
            return image;
        }

        // A wand's spark: a thin bright streak with a point of light at its head.
        public static readonly PixelImage Spark = MakeSpark();

        static PixelImage MakeSpark()
        {
            var image = new PixelImage(9, 5);
            for (int x = 0; x < 9; x++) image[x, 2] = x < 3 ? new Rgba(150, 150, 150, (byte)(110 + x * 40)) : x < 7 ? new Rgba(225, 225, 225) : Rgba.White;
            image[7, 1] = image[7, 3] = image[6, 2] = new Rgba(235, 235, 235);
            image[8, 0] = image[8, 4] = new Rgba(200, 200, 200, 160);
            return image;
        }

        // An enemy's shot: the same ball with spikes, so it reads as harmful whatever its colour.
        public static readonly PixelImage Spore = Ball(spiky: true);

        static PixelImage Ball(bool spiky)
        {
            const int size = 9;
            var image = new PixelImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 4;
                    float dy = y - 4;
                    float d = System.MathF.Sqrt(dx * dx + dy * dy);
                    if (d <= 1.2f) image[x, y] = Rgba.White;
                    else if (d <= 2.4f) image[x, y] = new Rgba(225, 225, 225);
                    else if (d <= 3.4f) image[x, y] = new Rgba(160, 160, 160);
                    else if (spiky && (x == 4 || y == 4 || x == y || x + y == 8) && d <= 4.5f) image[x, y] = new Rgba(90, 90, 90);
                }
            }
            image[3, 3] = Rgba.White;
            return image;
        }

        // ---- Machines ----

        static readonly Rgba Steel = Rgba.Hex("#A4AEBC");
        static readonly Rgba SteelLight = Rgba.Hex("#D4DCE6");
        static readonly Rgba SteelDark = Rgba.Hex("#5A6270");

        // A turret's barrel pointing along +x from the middle, with a dark muzzle.
        // (After the colours it is made of: fields are set from the top down.)
        public static readonly PixelImage TurretBarrel = MakeBarrel();

        // The drill's bit, a cone pointing along +x from the middle of the tile to its edge. The view turns it to
        // face the vein.
        public static readonly PixelImage DrillBit = MakeDrillBit();

        static PixelImage MakeDrillBit()
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            for (int y = 4; y < 12; y++)
            {
                image[9, y] = SteelDark;
                image[10, y] = Steel;
            }
            for (int x = 11; x < 16; x++)
            {
                int half = (17 - x) / 2;
                for (int y = 8 - half; y < 8 + half; y++)
                {
                    image[x, y] = (x + y) % 3 == 0 ? SteelDark : y < 8 ? SteelLight : Steel;
                }
            }
            return image.Outlined(Outline);
        }

        // The arrow on a smelter's front, where its bars come out.
        public static readonly PixelImage Chevron = MakeChevron();

        static PixelImage MakeChevron()
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            var yellow = Rgba.Hex("#F2C440");
            for (int i = 0; i < 4; i++)
            {
                image[11 + i, 4 + i] = yellow;
                image[12 + i, 4 + i] = yellow;
                image[11 + i, 11 - i] = yellow;
                image[12 + i, 11 - i] = yellow;
            }
            return image.Outlined(Outline);
        }

        // A splitter's arrows: out of its front (+x) and both sides, the way it sends loads.
        public static readonly PixelImage SplitterArrows = MakeSplitterArrows();

        static PixelImage MakeSplitterArrows()
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            var yellow = Rgba.Hex("#F2C440");
            for (int i = 0; i < 3; i++)
            {
                // Right edge, pointing right.
                image[12 + i, 6 + i] = yellow;
                image[12 + i, 9 - i] = yellow;
                // Top edge, pointing up.
                image[6 + i, 12 + i] = yellow;
                image[9 - i, 12 + i] = yellow;
                // Bottom edge, pointing down.
                image[6 + i, 3 - i] = yellow;
                image[9 - i, 3 - i] = yellow;
            }
            return image.Outlined(Outline);
        }

        // A robot arm reaching along +x from the middle of its tile, a claw at the end. The view swings it from the
        // tile behind to the tile ahead while it carries something.
        public static readonly PixelImage RobotArm = MakeRobotArm();

        static PixelImage MakeRobotArm()
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            var joint = Rgba.Hex("#F2C440");
            for (int x = 7; x < 13; x++)
            {
                image[x, 7] = SteelLight;
                image[x, 8] = Steel;
                image[x, 9] = SteelDark;
            }
            for (int y = 6; y < 11; y++)
            {
                image[6, y] = joint;
                image[7, y] = y == 6 || y == 10 ? joint : image[7, y];
            }
            // The claw: two fingers.
            for (int x = 13; x < 16; x++)
            {
                image[x, 5] = Steel;
                image[x, 11] = Steel;
            }
            image[13, 6] = SteelDark;
            image[13, 10] = SteelDark;
            image[12, 6] = Steel;
            image[12, 10] = Steel;
            return image.Outlined(Outline);
        }

        // A sprinkler's head: four arms from a hub in the middle of the tile, a nozzle at each end. The view spins it
        // while the sprinkler runs.
        public static readonly PixelImage SprinklerHead = MakeSprinklerHead();

        static PixelImage MakeSprinklerHead()
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            var hub = Rgba.Hex("#F2C440");
            var nozzle = Rgba.Hex("#8CC4F4");
            for (int i = 2; i < 6; i++)
            {
                image[7 + i, 8] = Steel;
                image[8 - i, 7] = Steel;
                image[8, 8 - i] = Steel;
                image[7, 7 + i] = Steel;
            }
            image[13, 8] = image[13, 9] = nozzle;
            image[2, 7] = image[2, 6] = nozzle;
            image[8, 2] = image[7, 2] = nozzle;
            image[7, 13] = image[8, 13] = nozzle;
            for (int y = 6; y < 10; y++)
            {
                for (int x = 6; x < 10; x++) image[x, y] = (x == 6 || y == 9) ? SteelLight : (x == 9 || y == 6) ? SteelDark : hub;
            }
            return image.Outlined(Outline);
        }

        // A harvester's reel: a toothed bar across the +x edge of the tile, on an axle from the middle. The view
        // turns it to face the field.
        public static readonly PixelImage HarvesterReel = MakeHarvesterReel();

        // A water wheel: a wooden rim with eight paddles and spokes round an iron axle, drawn centred so it can turn.
        public static readonly PixelImage WaterWheel = MakeWaterWheel();

        static PixelImage MakeWaterWheel()
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            var wood = Rgba.Hex("#9A6A3C");
            var dark = Rgba.Hex("#6A4424");
            var light = Rgba.Hex("#C08850");
            for (int y = 0; y < TileArt.Size; y++)
            {
                for (int x = 0; x < TileArt.Size; x++)
                {
                    float dx = x - 7.5f, dy = y - 7.5f;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    float angle = MathF.Atan2(dy, dx);
                    // Which of the eight paddles or spokes it is nearest, and how far from that line.
                    float sector = angle / (MathF.PI / 4);
                    float off = MathF.Abs(sector - MathF.Round(sector)) * d * MathF.PI / 4;
                    if (d < 1.6f) image[x, y] = d < 0.8f ? SteelDark : Steel;
                    else if (d >= 4.6f && d < 6.0f) image[x, y] = ((int)MathF.Floor(sector + 8) & 1) == 0 ? wood : dark;
                    else if (d >= 6.0f && d < 7.6f && off < 0.9f) image[x, y] = light;
                    else if (d < 4.6f && off < 0.6f) image[x, y] = wood;
                }
            }
            return image.Outlined(Outline);
        }

        static PixelImage MakeHarvesterReel()
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            for (int x = 8; x < 12; x++) image[x, 8] = SteelDark;
            for (int y = 3; y < 13; y++)
            {
                image[12, y] = SteelDark;
                image[13, y] = Steel;
                if (y % 2 == 1) image[14, y] = SteelLight;
            }
            image[12, 8] = Rgba.Hex("#F2C440");
            return image.Outlined(Outline);
        }

        // A generator's flame behind its grate, flickering between two frames.
        public const int FlameFrames = 2;

        public static PixelImage Flame(int frame)
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            var hot = Rgba.Hex("#FFE07A");
            var main = Rgba.Hex("#FF8A3C");
            var deep = Rgba.Hex("#C8401E");
            // Rows 5 to 7 of the tile from the top, inside the grate (x 5 to 10).
            for (int x = 5; x <= 10; x++)
            {
                int top = 5 + ((x + frame) % 3 == 0 ? 0 : 1);
                for (int y = top; y <= 7; y++) image[x, y] = y == 7 ? deep : (x + y + frame) % 2 == 0 ? hot : main;
            }
            return image;
        }

        // A lever's handle: a steel rod standing up from the middle of the base, with a red knob. The view leans it.
        public static readonly PixelImage LeverHandle = MakeLeverHandle();

        static PixelImage MakeLeverHandle()
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            for (int y = 3; y <= 9; y++)
            {
                image[7, y] = SteelLight;
                image[8, y] = Steel;
            }
            var knob = Rgba.Hex("#E05040");
            for (int y = 1; y <= 3; y++)
            {
                for (int x = 6; x <= 9; x++) image[x, y] = y == 1 && (x == 6 || x == 9) ? image[x, y] : knob;
            }
            return image.Outlined(Outline);
        }

        // An underground belt along +x: a belt going into a dark hooded mouth on its front half, where loads go down
        // (or come up).
        public static PixelImage Underground(int frame)
        {
            var image = Belt(frame);
            var hood = Rgba.Hex("#5C6270");
            var hoodLight = Rgba.Hex("#8A92A2");
            var dark = Rgba.Hex("#121318");
            for (int y = 1; y <= 14; y++)
            {
                for (int x = 8; x < TileArt.Size; x++)
                {
                    bool edge = y == 1 || y == 14 || x == 8;
                    image[x, y] = edge ? Outline : y <= 3 || y >= 12 ? (x == 9 ? hoodLight : hood) : x <= 9 ? hoodLight : dark;
                }
            }
            return image;
        }

        // A belt running along +x, rails on both sides and chevrons that move a little each frame. It runs edge to
        // edge, so belts in a line join up. A fast belt's rails are painted yellow.
        public static PixelImage Belt(int frame, bool fast = false)
        {
            var image = new PixelImage(TileArt.Size, TileArt.Size);
            var rubber = Rgba.Hex("#2C2E36");
            var mark = Rgba.Hex("#4E525E");
            var light = fast ? Rgba.Hex("#F2C440") : SteelLight;
            var rail = fast ? Rgba.Hex("#C8962C") : Steel;
            int phase = (frame % BeltFrames) * 2;
            for (int x = 0; x < TileArt.Size; x++)
            {
                image[x, 1] = Outline;
                image[x, 2] = light;
                image[x, 3] = x % 4 == 1 ? SteelDark : rail;
                for (int r = 0; r < 8; r++)
                {
                    int offset = r < 4 ? r : 7 - r;
                    int along = ((x - phase - offset) % 8 + 8) % 8;
                    image[x, 4 + r] = along < 2 ? mark : rubber;
                }
                image[x, 12] = x % 4 == 1 ? SteelDark : rail;
                image[x, 13] = SteelDark;
                image[x, 14] = Outline;
            }
            return image;
        }
    }
}
