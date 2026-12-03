using System.Collections.Generic;

namespace Game.Client
{
    // The necromancer's dead (2026-12-03, Docs/ClassW2/necromancer.md): the skeleton soldier, the skeleton mage and
    // the bone pile a corpse lies as. They face right like every summon; the view flips them.
    static partial class CreatureArt
    {
        static readonly Rgba SocketDark = Rgba.Hex("#2A2420");
        static readonly Rgba SoulGlow = Rgba.Hex("#7FF0C8");
        static readonly Rgba SoulCore = Rgba.Hex("#E4FFF4");
        static readonly Rgba Shroud = Rgba.Hex("#4E3F68");
        static readonly Rgba ShroudDark = Rgba.Hex("#2F2644");
        static readonly Rgba Steel = Rgba.Hex("#C4CCD6");
        static readonly Rgba SteelDark = Rgba.Hex("#7C8694");
        static readonly Rgba Haft = Rgba.Hex("#7A5A3A");

        // The skeleton soldier: a skull with dark sockets and teeth, ribs open to the spine, a pelvis on two thin
        // legs, a notched sword held up in the leading hand. Its legs step and the sword dips between the frames.
        static readonly string[][] Skeleton =
        {
            new[]
            {
                "...LLLLL.....",
                "..LLMMMMm....",
                "..LMMMMMm....",
                "..MMkMkMm..s.",
                "..MMMMMMm..s.",
                "...mMkMk...s.",
                "....mMm....s.",
                "..LMMMMMm..S.",
                ".M.kMkMk.MhhH",
                ".M.MMMMMm..H.",
                ".m.kMkMk.....",
                "....mMm......",
                "...LMMMm.....",
                "...M...M.....",
                "...M...M.....",
                "..mm...mm....",
            },
            new[]
            {
                ".............",
                "...LLLLL.....",
                "..LLMMMMm....",
                "..LMMMMMm....",
                "..MMkMkMm...s",
                "..MMMMMMm..s.",
                "...mMkMk..s..",
                "....mMm..S...",
                "..LMMMMMmhhH.",
                ".M.kMkMk.H...",
                ".M.MMMMMm....",
                ".m.kMkMk.....",
                "...LMMMm.....",
                "...M....M....",
                "..M.....M....",
                ".mm......mm..",
            },
        };

        // The skeleton mage: the same skull under a torn shroud, its sockets lit soul green, the ribs showing where
        // the shroud hangs open, a staff with a soul light at its head. The light swells and the hem sways.
        static readonly string[][] SkeletonMage =
        {
            new[]
            {
                "...ccccc...g.",
                "..cLLLLLc.gGg",
                "..cLMMMMc..g.",
                "..cMgMgMC..S.",
                "..cMMMMMC..S.",
                "..CcMkMkC..S.",
                "..ccmMmcC..S.",
                ".cCkMkMkcMMS.",
                ".cCMMMMMCC.S.",
                ".cCkMkMkCC.S.",
                ".cCCmMmCCC.S.",
                ".cCCCCCCCC.S.",
                ".cCCCCCCCC.S.",
                "..cCC.CCC..S.",
                "..C.C..C.....",
            },
            new[]
            {
                "..g.ccccc.gGg",
                "..cLLLLLcgGGG",
                "..cLMMMMc.gGg",
                "..cMGMGMC..S.",
                "..cMMMMMC..S.",
                "..CcMkMkC..S.",
                "..ccmMmcC..S.",
                ".cCkMkMkcMMS.",
                ".cCMMMMMCC.S.",
                ".cCkMkMkCC.S.",
                ".cCCmMmCCC.S.",
                ".cCCCCCCCC.S.",
                "..cCCCCCCCcS.",
                "..cCCC.CCC.S.",
                "...C.C..C....",
            },
        };

        // A corpse on the floor: a low heap of bones with the skull lying in it, three ways so a field of them does
        // not repeat.
        static readonly string[][] CorpseRows =
        {
            new[]
            {
                "..............",
                "...LLLL.......",
                "..LMMMMm...L..",
                "..MkMkMm..LMm.",
                "..MMMMMm.LMm..",
                ".LmMkMkLMMm.L.",
                "LMMmmmMMmm.LMm",
                ".mm.mMMm.mmMm.",
            },
            new[]
            {
                "..............",
                ".......LLLL...",
                ".L....LMMMMm..",
                "LMm...MMkMkm..",
                ".LMm..MMMMMm..",
                "..LMMLmkMkMmL.",
                ".LMmMMMmmmMMMm",
                ".mm.mMm.mm.mm.",
            },
            new[]
            {
                "..............",
                "..............",
                "....LLL....L..",
                "...LMMMm..LMm.",
                "L..MkMkm.LMm..",
                "MLLMMMMmLMm.L.",
                ".MMmMkMMMm.LMm",
                "..mm.mmMm.mMm.",
            },
        };

        public const int CorpseLooks = 3;

        static Dictionary<char, Rgba> BoneColors(Ramp ramp)
        {
            var colors = RampColors(ramp);
            colors['k'] = SocketDark;
            colors['g'] = SoulGlow;
            colors['G'] = SoulCore;
            colors['c'] = Shroud;
            colors['C'] = ShroudDark;
            colors['s'] = Steel;
            colors['S'] = SteelDark;
            colors['h'] = Haft;
            colors['H'] = SteelDark;
            return colors;
        }

        // The rows a necromancer's summon is drawn from, or null for any other skill.
        static string[] SkeletonRows(string skill, int frame) =>
            skill == "raise_skeleton" || skill == "army_of_dead" ? Skeleton[frame % Skeleton.Length]
            : skill == "skeleton_mage" ? SkeletonMage[frame % SkeletonMage.Length] : null;

        // The mage's staff is wood, not steel.
        static void SkeletonColors(string skill, Dictionary<char, Rgba> colors, Ramp ramp)
        {
            foreach (var pair in BoneColors(ramp)) colors[pair.Key] = pair.Value;
            if (skill == "skeleton_mage") colors['S'] = Haft;
        }

        // The bone pile a corpse is drawn as (the dead a necromancer's corpse skills spend).
        public static PixelImage Corpse(int look)
        {
            var ramp = Ramp.Of(BoneWhite);
            return PixelImage.FromRows(BoneColors(ramp), CorpseRows[((look % CorpseLooks) + CorpseLooks) % CorpseLooks]).Outlined(ramp.Outline);
        }
    }
}
