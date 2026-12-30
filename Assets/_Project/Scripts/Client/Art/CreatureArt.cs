using System.Collections.Generic;

namespace Game.Client
{
    // Which way a player sprite looks, of eight (2026-11-09): down, up, side, and the two three-quarter views between,
    // down-side (toward the viewer and right) and up-side (away and right). The left ones are these flipped. The
    // player's picture and motions are HeroArt's.
    enum Look
    {
        Down,
        Up,
        Side,
        DownSide,
        UpSide,
    }

    // Which way a boss is drawn (2026-11-09): toward the viewer, three-quarters, side on, three-quarters away, away.
    // The left ones are flipped.
    enum BossView
    {
        Front,
        FrontSide,
        Side,
        BackSide,
        Back,
    }

    // Which way a monster is seen (2026-11-09): from the side (or the front: most face the viewer), or from behind,
    // going away, its eyes hidden. WorldView flips the side for the left.
    enum MonsterView
    {
        Side,
        Back,
    }

    // What a monster is doing (2026-11-09): crouched and red-eyed winding up an attack, stretched out striking,
    // squashed with its eyes shut when hit.
    enum MonsterPose
    {
        Idle,
        Windup,
        Strike,
        Hurt,
    }

    // What a boss is doing (WorldView picks it from its state and its last attack).
    enum BossPose
    {
        Idle,
        Windup,
        Strike,
        Charge,
        Roar,
    }

    // Monsters and the boss, at the tiles' 16 pixels a tile (the player is HeroArt). Each comes in a few frames:
    // monsters bob or squash on the spot. Monsters are drawn in their sheet colour
    // (monsters.csv), so a recoloured monster needs no change here, and a monster with no drawing of its own is a
    // slime in its colour.
    static partial class CreatureArt
    {
        public const int IdleFrames = 2;
        public const int StandFrames = 3;

        static readonly Rgba Eye = Rgba.Hex("#1C1626");
        static readonly Rgba Shine = Rgba.Hex("#FFFFFF");

        // ---- Monsters ----

        static Dictionary<char, Rgba> RampColors(Ramp ramp) => new Dictionary<char, Rgba>
        {
            ['L'] = ramp.Light,
            ['M'] = ramp.Main,
            ['m'] = ramp.Shade,
            ['d'] = ramp.Dark,
            ['e'] = Eye,
            ['w'] = Shine,
        };

        static readonly string[][] Slime =
        {
            new[]
            {
                ".....LLLL.....",
                "...LLMMMMMm...",
                "..LMwwMMMMMm..",
                ".LMwwMMMMMMMm.",
                ".MMMMMMMMMMMm.",
                "MMMMeMMMMeMMMm",
                "MMMMeMMMMeMMmm",
                "MMMMMMMMMMMmmm",
                "mMMMMMMMMMmmmd",
                ".mmmmmmmmmmmd.",
                "..dddddddddd..",
            },
            new[]
            {
                "..............",
                "....LLLLLL....",
                "..LLMMMMMMMm..",
                ".LMwwMMMMMMMm.",
                "LMwwMMMMMMMMMm",
                "MMMMeMMMMMeMMm",
                "MMMMeMMMMMeMmm",
                "MMMMMMMMMMMMmm",
                "mMMMMMMMMMMmmd",
                "mmmmmmmmmmmmmd",
                ".dddddddddddd.",
            },
        };

        // An ice slime: a cube of ice with a cluster of frost shards on top. It squats lower and wider in the second frame.
        static readonly string[][] IceCube =
        {
            new[]
            {
                "....w.........",
                "...LwL.w......",
                ".LLLLLLLLLLLm.",
                ".LwwMMMMMMMMm.",
                ".LwMMMMMMMMMm.",
                ".LMMeMMMMeMMm.",
                ".LMMeMMMMeMMm.",
                ".LMMMMMMMMMmm.",
                ".mMMMMMMMMmmd.",
                ".mmmmmmmmmmmd.",
                "..dddddddddd..",
            },
            new[]
            {
                "..............",
                "....w.........",
                "...LwL.w......",
                "LLLLLLLLLLLLLm",
                "LwwMMMMMMMMMMm",
                "LMMeMMMMMMeMMm",
                "LMMeMMMMMMeMmm",
                "LMMMMMMMMMMMmm",
                "mMMMMMMMMMMmmd",
                "mmmmmmmmmmmmmd",
                ".dddddddddddd.",
            },
        };

        // A magma slime: a crust of cooled rock on top, glowing cracks, and a bubble that bursts.
        static readonly string[][] MagmaBlob =
        {
            new[]
            {
                "..............",
                "....kkkkkk....",
                "..kkkykkkkk...",
                ".kkkMyyMkkkm..",
                ".MMyMMMMyMMMm.",
                "MMMMeMMMMeMMMm",
                "MMMMeMMMMeMMmm",
                "MMMyMMMMMMMmmm",
                "mMMMMMMMyMmmmd",
                ".mmmymmmmmmmd.",
                "..dddyddddddd.",
            },
            new[]
            {
                ".....y.y......",
                "....kkykkk....",
                "..kkkkkkkkk...",
                ".kkkMyyMkkkm..",
                "LMMyMMMMMyMMMm",
                "MMMMeMMMMMeMMm",
                "MMMMeMMMMMeMmm",
                "MMMyMMMMMMMMmm",
                "mMMMMMMMMyMmmd",
                "mmmmymmmmmmmmd",
                ".ddddyddddddd.",
            },
        };

        // A spore shooter: a cap bristling with thorns over one big eye. The thorns flare and spores puff as it fires.
        static readonly string[][] ThornCap =
        {
            new[]
            {
                "............",
                "..L..L..L...",
                "..LL.LL.LL..",
                ".LMMMMMMMMm.",
                "LMwwMMMMMMMm",
                "LMwMMdMMMdMm",
                "MMMMMMMMMMmm",
                "mMdMMMMdMmmd",
                ".dmmmmmmmmd.",
                "...cccccC...",
                "...cweccC...",
                "...ceeccC...",
                "..CCCCCCCC..",
            },
            new[]
            {
                ".w...w..w...",
                ".L..L..L..L.",
                "LL.LL.LL.LL.",
                ".LMMMMMMMMm.",
                "LMwwMMMMMMMm",
                "LMwMMdMMMdMm",
                "MMMMMMMMMMmm",
                "mMdMMMMdMmmd",
                ".dmmmmmmmmd.",
                "...cccccC...",
                "...cweccC...",
                "...ceeccC...",
                "..CCCCCCCC..",
            },
        };

        // A myconid: a mushroom soldier on two legs with a spear. Its legs step between the frames.
        static readonly string[][] MushroomSoldier =
        {
            new[]
            {
                "...........h.",
                "...LLLLLL..h.",
                "..LMwwMMML.K.",
                ".LMwwMMLLMmK.",
                ".MMMMMMLLMmK.",
                ".mLLMMMMMmmK.",
                "..dmmmmmmmdK.",
                "...cecceC..K.",
                "...ccccccccK.",
                "...cccccC..K.",
                "...cccccC..K.",
                "...cC..cC..K.",
                "..CC....CC.K.",
            },
            new[]
            {
                "...........h.",
                "...LLLLLL..h.",
                "..LMwwMMML.K.",
                ".LMwwMMLLMmK.",
                ".MMMMMMLLMmK.",
                ".mLLMMMMMmmK.",
                "..dmmmmmmmdK.",
                "...cecceC..K.",
                "...ccccccccK.",
                "...cccccC..K.",
                "...cccccC..K.",
                "....cCcC...K.",
                "...CC.CC...K.",
            },
        };

        // A demon soldier of the nest (2026-11-10): horns, a dark iron cuirass over crimson skin, a curved blade.
        static readonly string[][] DemonSoldier =
        {
            new[]
            {
                "..h.....h.....",
                "..hh...hh.....",
                "...hMMMh......",
                "...MLLMMm.....",
                "...MeMMem.....",
                "....MMMm......",
                "..kKKKKKKk...b",
                ".kKkKKKKKKk.bB",
                ".MkKKKKKKKMbB.",
                ".M.KKKKKK.MB..",
                "...KKdKKK.....",
                "...Km..mK.....",
                "...mm..mm.....",
                "..dd....dd....",
            },
            new[]
            {
                "..h.....h.....",
                "..hh...hh.....",
                "...hMMMh......",
                "...MLLMMm.....",
                "...MeMMem.....",
                "....MMMm......",
                "..kKKKKKKk...b",
                ".kKkKKKKKKk.bB",
                ".MkKKKKKKKMbB.",
                ".M.KKKKKK.MB..",
                "...KKdKKK.....",
                "....Km.mK.....",
                "....mmmm......",
                "...dd.dd......",
            },
        };

        // A demon caster: a hooded robe with horns through the hood, eyes in its shadow, a staff of dark wood crowned
        // with a flame that flickers.
        static readonly string[][] DemonCaster =
        {
            new[]
            {
                "...........F..",
                "..h....h..fFf.",
                "..hh..hh...f..",
                "...LLMMM...K..",
                "..LMMMMMm..K..",
                "..MdeddeM..K..",
                "..MddddddM.K..",
                "...MMMMMMmmK..",
                "..LMMMMMMMmK..",
                ".LMMMMMMMMmK..",
                ".LMMMMMMMMMm..",
                ".MMMMMMMMMMm..",
                "..mmmmmmmmm...",
                "..dd.....dd...",
            },
            new[]
            {
                "..........fF..",
                "..h....h...Ff.",
                "..hh..hh..ff..",
                "...LLMMM...K..",
                "..LMMMMMm..K..",
                "..MdeddeM..K..",
                "..MddddddM.K..",
                "...MMMMMMmmK..",
                "..LMMMMMMMmK..",
                ".LMMMMMMMMmK..",
                ".LMMMMMMMMMm..",
                ".MMMMMMMMMMm..",
                "..mmmmmmmmm...",
                "...dd...dd....",
            },
        };

        // A cave beetle: a round shell, a horned head and six legs that step between the frames.
        static readonly string[][] Beetle =
        {
            new[]
            {
                "....LLLLLL......",
                "..LLMMMMMMLL....",
                ".LMwwMMMMMMMm...",
                "LMwMMMMMdMMMmKKh",
                "MMMMMMMMdMMMmKrK",
                "MMMMMMMMdMMMmKKK",
                "mMMMMMMMdMMmmKK.",
                ".mmmmmmmmmmmdK..",
                "..KK..KK..KK....",
                ".K...K...K......",
            },
            new[]
            {
                "....LLLLLL......",
                "..LLMMMMMMLL....",
                ".LMwwMMMMMMMm...",
                "LMwMMMMMdMMMmKKh",
                "MMMMMMMMdMMMmKrK",
                "MMMMMMMMdMMMmKKK",
                "mMMMMMMMdMMmmKK.",
                ".mmmmmmmmmmmdK..",
                "..KK..KK..KK....",
                "...K...K...K....",
            },
        };

        // One of the silk mother's young (2026-11-13): a round abdomen with her green mark, a small head, eight thin
        // legs that scuttle (two frames).
        static readonly string[][] Spiderling =
        {
            new[]
            {
                ".K..K......K..K.",
                "K.K..KLLLL.K.K.K",
                "K..KLMMgMMMK...K",
                "...LMMgggMMmKK..",
                ".KKmMMMgMMMmMeK.",
                "K..mmMMMMMmdMMK.",
                "K.K.dmmmmmd.KK..",
                ".K.K.K...K.K.K..",
                "K..K.K...K..K.K.",
            },
            new[]
            {
                "..K..K....K..K..",
                ".K.K.KLLLL..K.K.",
                "K..KLMMgMMMK..K.",
                "K..LMMgggMMmKK.K",
                ".KKmMMMgMMMmMeK.",
                ".K.mmMMMMMmdMMK.",
                "K.K.dmmmmmd.KK..",
                "K..K.K...K.K..K.",
                ".K.K..K...K.K..K",
            },
        };

        // A lake crab: a wide low shell on six legs, two big claws raised, tipped red. The claws open and close.
        static readonly string[][] Crab =
        {
            new[]
            {
                "..KK........KK..",
                ".KrrK......KrrK.",
                ".KrK........KrK.",
                "..K.LLLLLLLL.K..",
                "...LMMwMMwMMML..",
                "..LMMMMMMMMMMMm.",
                "..mMMMMMMMMMMmm.",
                "...mmmmmmmmmmm..",
                "..K.K.K..K.K.K..",
                ".K.K.K....K.K.K.",
            },
            new[]
            {
                ".KK..........KK.",
                "KrrK........KrrK",
                ".KrK........KrK.",
                "..K.LLLLLLLL.K..",
                "...LMMwMMwMMML..",
                "..LMMMMMMMMMMMm.",
                "..mMMMMMMMMMMmm.",
                "...mmmmmmmmmmm..",
                "...K.K.K.K.K.K..",
                "..K.K.K..K.K.K..",
            },
        };

        // A water wisp: a pale bell like a jellyfish, two dark eyes, trailing threads that sway.
        static readonly string[][] Jelly =
        {
            new[]
            {
                "....LLLLLL......",
                "..LLMMMMMMLL....",
                ".LMMwMMMMwMML...",
                ".LMMMMMMMMMML...",
                "..mMMMMMMMMm....",
                "...mmmmmmmm.....",
                "...h.h..h.h.....",
                "..h..h..h..h....",
                "...h..h..h..h...",
                "..h..h....h.....",
            },
            new[]
            {
                "....LLLLLL......",
                "..LLMMMMMMLL....",
                ".LMMwMMMMwMML...",
                ".LMMMMMMMMMML...",
                "..mMMMMMMMMm....",
                "...mmmmmmmm.....",
                "....h.h..h.h....",
                "...h..h..h..h...",
                "..h..h..h..h....",
                "...h....h..h....",
            },
        };

        // An abyss stalker: a low shell on many legs, claws out front and a glowing sting curled over its back.
        static readonly string[][] Scorpion =
        {
            new[]
            {
                "...MMM..........",
                "..M...r.........",
                ".mM.............",
                ".mM.............",
                "..mM.LLLLLL.....",
                "...MLMwwMMMLm...",
                "...MMMMMMMMMMrKh",
                "...mMMMMMMMMMmKK",
                "....mmmmmmmmmKKh",
                "....K.K.K.K.K...",
                "...K.K.K.K.K....",
            },
            new[]
            {
                "..MMM...........",
                ".M...r..........",
                ".mM.............",
                ".mM.............",
                "..mM.LLLLLL.....",
                "...MLMwwMMMLm...",
                "...MMMMMMMMMMrKh",
                "...mMMMMMMMMMmKK",
                "....mmmmmmmmmKKh",
                ".....K.K.K.K.K..",
                "....K.K.K.K.K...",
            },
        };

        // A sand worm (2026-11-09): a banded body risen out of a drift of sand, its round mouth open to spit, then shut
        // and leaning the other way.
        static readonly string[][] SandWorm =
        {
            new[]
            {
                "......LLLL......",
                ".....LMMMMm.....",
                "....LMeMMeMm....",
                "....MrrrrrrMm...",
                "....mrrrrrrm....",
                ".....mMMMMm.....",
                "......dddd......",
                ".....LMMMMm.....",
                ".....MMMMMm.....",
                "......dddd......",
                "....LMMMMMMm....",
                "..ssssssssssss..",
            },
            new[]
            {
                ".....LLLL.......",
                "....LMMMMm......",
                "...LMeMMeMm.....",
                "...MMMrrMMm.....",
                "....mMMMMm......",
                "....mMMMMm......",
                ".....dddd.......",
                ".....LMMMMm.....",
                ".....MMMMMm.....",
                "......dddd......",
                "....LMMMMMMm....",
                "..ssssssssssss..",
            },
        };

        // A crystal bat: wings edged and tipped with crystal, a crystal horn. Wings up, then down.
        static readonly string[][] CrystalBat =
        {
            new[]
            {
                "w......w......w",
                "Lm...L.w.L...mL",
                ".Lw..LMMML..wL.",
                "..Lm.MeMeM.mL..",
                "...LmMMMMMmL...",
                ".....MwMMm.....",
                "......mmm......",
                ".......d.......",
            },
            new[]
            {
                ".......w.......",
                ".....L.w.L.....",
                ".....LMMML.....",
                ".....MeMeM.....",
                "..LwmMMMMMmwL..",
                ".Lw..MwMMm..wL.",
                "Lw....mmm....wL",
                "w......d......w",
            },
        };

        // A glow bat: glowing feelers and a glowing belly. Wings up, then down.
        static readonly string[][] GlowBat =
        {
            new[]
            {
                "....y.....y....",
                "Mm...m...m...mM",
                ".Mm..LMMML..mM.",
                "..Mm.MeMeM.mM..",
                "...MmMyyMMmM...",
                ".....MyyMm.....",
                "......mmm......",
                ".......d.......",
            },
            new[]
            {
                "....y.....y....",
                ".....m...m.....",
                ".....LMMML.....",
                ".....MeMeM.....",
                "..MmmMyyMMmmM..",
                ".Mm..MyyMm..mM.",
                "Mm....mmm....mM",
                "M......d......M",
            },
        };

        // A fire bat: horns, glowing eyes, flames at the wing tips and the tail. Wings up, then down.
        static readonly string[][] FireBat =
        {
            new[]
            {
                "y.............y",
                "My...d...d...yM",
                ".Mm..LMMML..mM.",
                "..Mm.MyMyM.mM..",
                "...MmMMMMMmM...",
                ".....MwMMm.....",
                "......mmm......",
                ".......y.......",
            },
            new[]
            {
                "...............",
                ".....d...d.....",
                ".....LMMML.....",
                ".....MyMyM.....",
                "..MmmMMMMMmmM..",
                ".Mm..MwMMm..mM.",
                "Mm....mmm....mM",
                "y......y......y",
            },
        };

        // A crystal wisp: a floating gem with a face, sparkles turning about it.
        static readonly string[][] Gem =
        {
            new[]
            {
                ".....LL.....",
                "....LwwL....",
                "...LwwMML...",
                "..LwMMMMMm..",
                ".LwMMMMMMMm.",
                ".MMeMMMMeMm.",
                "..MeMMMMeM..",
                "...mMMMMm...",
                "....mMMm....",
                ".....mm.....",
                "w.........w.",
            },
            new[]
            {
                "w....LL....w",
                "....LwwL....",
                "...LwwMML...",
                "..LwMMMMMm..",
                ".LwMMMMMMMm.",
                ".MMeMMMMeMm.",
                "..MeMMMMeM..",
                "...mMMMMm...",
                "....mMMm....",
                ".....mm.....",
                "............",
            },
        };

        // A frost wisp: a cold ghost with a frost crown and icicles hanging from its hem.
        static readonly string[][] FrostWisp =
        {
            new[]
            {
                "....w..w....",
                ".....ww.....",
                "...LLLLLL...",
                "..LwwMMMMm..",
                ".LwMMMMMMMm.",
                ".MMeMMMMeMm.",
                ".MMeMMMMeMm.",
                ".MMMMMMMMMm.",
                ".mMmMMmMMmm.",
                "..L.L..L.L..",
                "..L....L....",
            },
            new[]
            {
                "...w....w...",
                ".....ww.....",
                "...LLLLLL...",
                "..LwwMMMMm..",
                ".LwMMMMMMMm.",
                ".MMeMMMMeMm.",
                ".MMeMMMMeMm.",
                ".MMMMMMMMMm.",
                ".mMmMMmMMmm.",
                "..L.L..L.L..",
                "....L....L..",
            },
        };

        // A void wisp: one great eye in a dark orb, its tendrils swaying.
        static readonly string[][] EyeWisp =
        {
            new[]
            {
                "....mmmm....",
                "..mmMMMMmm..",
                ".mMMMMMMMMm.",
                "mMMLLLLLLMMm",
                "mMLLweeLLLMm",
                "mMLLeeeLLLMm",
                "mMMLLLLLLMMm",
                ".mMMMMMMMMm.",
                "..mmMmmMmm..",
                "..d.m..m.d..",
                ".d..d..d..d.",
            },
            new[]
            {
                "....mmmm....",
                "..mmMMMMmm..",
                ".mMMMMMMMMm.",
                "mMMLLLLLLMMm",
                "mMLLweeLLLMm",
                "mMLLeeeLLLMm",
                "mMMLLLLLLMMm",
                ".mMMMMMMMMm.",
                "..mmMmmMmm..",
                "...dm..md...",
                "..d..dd..d..",
            },
        };

        // A summoned spirit: a little ghost whose tail ripples between the frames.
        static readonly string[][] Spirit =
        {
            new[]
            {
                "...LLLL...",
                "..LwwMML..",
                ".LwMMMMMm.",
                ".MMeMMeMm.",
                ".MMeMMeMm.",
                ".MMMMMMMm.",
                ".mMMMMMmm.",
                ".mMmMMmMm.",
                "..m.mm.m..",
            },
            new[]
            {
                "...LLLL...",
                "..LwwMML..",
                ".LwMMMMMm.",
                ".MMeMMeMm.",
                ".MMeMMeMm.",
                ".MMMMMMMm.",
                ".mMMMMMmm.",
                ".mmMmmMmm.",
                ".m..mm..m.",
            },
        };

        // The summoner's three branches (World.BranchOf) each look their own: spirits a round wisp in the skill's
        // colour, beasts a brown wolf low on four legs, phantoms a horned purple ghost, the phantom king a
        // larger one in a crown and mantle (PhantomKing).
        static readonly string[][] Beast =
        {
            new[]
            {
                "........L.L.",
                ".......LMLM.",
                "m.....LMMMeM",
                ".m.LLLMMMMMd",
                "..MMMMMMMMm.",
                "..MMMMMMMm..",
                "..mM.mm.Mm..",
                "..m..m...m..",
            },
            new[]
            {
                "........L.L.",
                ".......LMLM.",
                ".m....LMMMeM",
                "m..LLLMMMMMd",
                "..MMMMMMMMm.",
                "..MMMMMMMm..",
                "..mM..mmM...",
                ".m....m..m..",
            },
        };

        // The ranger's hawk (hunting_hawk): on the wing, two beats. 'c' its pale breast, 'g' beak and claws.
        static readonly string[][] Hawk =
        {
            new[]
            {
                "..mM........",
                ".mMML.......",
                ".mMMML......",
                "..MMMLL..LL.",
                "m.mMMMMLLMeg",
                ".mMMMMMMcMM.",
                "..mmMMccc...",
                "....mmc.....",
                ".....g.g....",
            },
            new[]
            {
                "............",
                "............",
                ".........LL.",
                "m..LLLLLLMeg",
                ".mMMMMMMcMM.",
                "..mMMMMccc..",
                "..mMMMmc....",
                "...mMm.g.g..",
                "....m.......",
            },
        };

        static readonly string[][] Phantom =
        {
            new[]
            {
                "L........L",
                ".L.LLLL.L.",
                "..LMMMMML.",
                ".LMeMMeMm.",
                ".MMeMMeMm.",
                ".MMMMMMMm.",
                "..mMMMMm..",
                "...mMMm...",
                "....mm....",
            },
            new[]
            {
                "L........L",
                ".L.LLLL.L.",
                "..LMMMMML.",
                ".LMeMMeMm.",
                ".MMeMMeMm.",
                ".MMMMMMMm.",
                "..mMMMMm..",
                "..mMMm....",
                "...mm.....",
            },
        };

        // The phantom king: near twice a phantom, crowned in gold with a red stone, long horns swept out, eyes lit
        // gold, a dark mantle clasped at the shoulders. Its tail and the mantle's hem sway between the frames.
        static readonly string[][] PhantomKing =
        {
            new[]
            {
                ".....g..gg..g.....",
                "L....gg.gg.gg....L",
                "LL...ggrggrgg...LL",
                ".LL.LLGGGGGGLL.LL.",
                ".mLLLwwMMMMMMMLLm.",
                "..mLwwMMMMMMMMMm..",
                "..LMMMMMMMMMMMMm..",
                "..MMMeeMMMMeeMMm..",
                "..MMMegMMMMegMMm..",
                "..MMMMMMMMMMMMMm..",
                "..mMMMMdMdMdMMmm..",
                ".cCmMMMMMMMMMmmCc.",
                "ccCCgmMMMMMMmgCCcc",
                "cCCCCmMMMMMMmCCCCc",
                "cCCCCCmMMMMmmCCCCc",
                ".cCCC.mMMMMm.CCCc.",
                "..cC...mMMm...Cc..",
                ".......mMMm.......",
                "........mm........",
            },
            new[]
            {
                ".....g..gg..g.....",
                "L....gg.gg.gg....L",
                "LL...ggrggrgg...LL",
                ".LL.LLGGGGGGLL.LL.",
                ".mLLLwwMMMMMMMLLm.",
                "..mLwwMMMMMMMMMm..",
                "..LMMMMMMMMMMMMm..",
                "..MMMeeMMMMeeMMm..",
                "..MMMegMMMMegMMm..",
                "..MMMMMMMMMMMMMm..",
                "..mMMMMdMdMdMMmm..",
                ".cCmMMMMMMMMMmmCc.",
                "ccCCgmMMMMMMmgCCcc",
                "cCCCCmMMMMMMmCCCCc",
                ".cCCCCmMMMMmmCCCc.",
                ".cCC..mMMMMm..CCc.",
                ".cC...mMMm.....Cc.",
                ".....mMMm.........",
                ".....mm...........",
            },
        };

        static readonly Rgba CrownGold = Rgba.Hex("#F2C94C"), CrownShade = Rgba.Hex("#B8862E"), CrownStone = Rgba.Hex("#E0483A");
        static readonly Rgba Mantle = Rgba.Hex("#4A2C82"), MantleDark = Rgba.Hex("#2E1A58");
        static readonly Rgba BeastBrown = Rgba.Hex("#A8744A"), PhantomPurple = Rgba.Hex("#9A6CE0"), HawkTawny = Rgba.Hex("#B08650");
        // The necromancer's skeletons (stand-in: the spirit body in bone white until the art pass, W2 README 남은 것).
        static readonly Rgba BoneWhite = Rgba.Hex("#E2DCC8");

        // 냉기 정령 forked 얼음 거인 (W1 소환사): a walking giant of ice, two steps. Broad shoulders with shards
        // standing on them, a small head sunk between, heavy fists, a crack down the chest. 'c' the shards' white,
        // 'k' the crack.
        static readonly string[][] IceGiant =
        {
            new[]
            {
                "......cLLL......",
                ".....LwwMMm.....",
                ".....LMMeMem....",
                ".c...mMMMMMm.c..",
                "LLLcLLmmmmmLLcL.",
                "LwMMMLLLLLLMMMm.",
                "LMMMMMwMMMMMMMm.",
                "LMMmMMMMMkMmMMm.",
                "MMMmMMMMkMMmMMm.",
                "MMm.mMMMMkm.MMm.",
                "MMm.mMMkMMm.MMm.",
                "LMm.mMMMMMm.LMm.",
                "MMm..mMMMm..MMm.",
                "mm..LMm.LMm..mm.",
                "....MMm.MMm.....",
                "....MMm.MMm.....",
                "...LMMm.LMMm....",
                "...mmmm.mmmm....",
            },
            new[]
            {
                "................",
                "......cLLL......",
                ".....LwwMMm.....",
                ".c...LMMeMem.c..",
                "LLLcLmMMMMMmLcL.",
                "LwMMMLmmmmmMMMm.",
                "LMMMMMwLLLMMMMm.",
                "LMMmMMMMMkMmMMm.",
                "MMMmMMMMkMMmMMm.",
                "MMm.mMMMMkm.MMm.",
                ".MMmmMMkMMm.MMm.",
                ".LMmmMMMMMm..MMm",
                ".MMm.mMMMm...LMm",
                ".mm.LMm..LMm.MMm",
                "....MMm..MMm..mm",
                "....MMm.LMMm....",
                "...LMMm.mmmm....",
                "...mmmm.........",
            },
        };

        // Whether a summon of this skill with health of its own is drawn as its fork's body: 냉기 정령's 얼음 거인 is
        // the only frost spirit monsters can strike (World.TargetedSummon), so health tells it apart on the wire.
        public const string IceGiantId = "ice_giant";

        public static string MinionLook(string skill, bool hasHealth) => skill == "frost_spirit" && hasHealth ? IceGiantId : skill;

        // The colour a summon is drawn and lit in: its branch's, or its skill's for spirits.
        public static Rgba MinionColor(string skill, Rgba color) =>
            skill == "beast_call" || skill == "pack_hunt" ? BeastBrown : skill == "hunting_hawk" ? HawkTawny : skill == "phantom_call" || skill == "phantom_king" ? PhantomPurple
            : skill == "raise_skeleton" || skill == "skeleton_mage" || skill == "army_of_dead" ? BoneWhite : color;

        // A summon in its branch's look. It faces right; the view flips it to face left. The picture's size is the
        // size it has on screen (WorldView.Animate), so the king stands as large as it is drawn.
        public static PixelImage Minion(string skill, Rgba color, int frame)
        {
            var ramp = Ramp.Of(color);
            var colors = RampColors(ramp);
            string[] rows;
            if (skill == "beast_call") rows = Beast[frame % Beast.Length];
            else if (skill == "phantom_king")
            {
                colors['g'] = CrownGold;
                colors['G'] = CrownShade;
                colors['r'] = CrownStone;
                colors['c'] = Mantle;
                colors['C'] = MantleDark;
                rows = PhantomKing[frame % PhantomKing.Length];
            }
            else if (skill == "hunting_hawk")
            {
                colors['c'] = Rgba.Hex("#F0E2C0");
                colors['g'] = CrownGold;
                rows = Hawk[frame % Hawk.Length];
            }
            else if (skill == "phantom_call") rows = Phantom[frame % Phantom.Length];
            else if (skill == IceGiantId)
            {
                colors['c'] = Rgba.Hex("#FFFFFF");
                colors['k'] = ramp.Dark;
                rows = IceGiant[frame % IceGiant.Length];
            }
            else if ((rows = SkeletonRows(skill, frame)) != null) SkeletonColors(skill, colors, ramp);
            else rows = Spirit[frame % Spirit.Length];
            return PixelImage.FromRows(colors, rows).Outlined(ramp.Outline);
        }

        public static PixelImage Minion(Rgba color, int frame) => Minion(null, color, frame);

        static readonly Dictionary<string, Dictionary<char, Rgba>> Extras = new Dictionary<string, Dictionary<char, Rgba>>
        {
            ["spore_shooter"] = new Dictionary<char, Rgba>
            {
                ['c'] = Rgba.Hex("#ECDCC4"),
                ['C'] = Rgba.Hex("#BFA88C"),
            },
            ["lake_crab"] = new Dictionary<char, Rgba>
            {
                ['K'] = Rgba.Hex("#1E3A44"),
                ['r'] = Rgba.Hex("#E86E5A"),
            },
            ["tide_wisp"] = new Dictionary<char, Rgba>
            {
                ['w'] = Rgba.Hex("#103038"),
                ['h'] = Rgba.Hex("#BFF4EC"),
            },
            ["silk_spiderling"] = new Dictionary<char, Rgba>
            {
                ['K'] = Rgba.Hex("#140B1C"),
                ['g'] = Rgba.Hex("#9FE35D"),
            },
            // The crystal queen's brood (2026-11-27): the spiderling in pink crystal, its eyes sky blue.
            ["crystal_hatchling"] = new Dictionary<char, Rgba>
            {
                ['K'] = Rgba.Hex("#7A2A5A"),
                ['g'] = Rgba.Hex("#B6F0FF"),
            },
            ["cave_beetle"] = new Dictionary<char, Rgba>
            {
                ['K'] = Rgba.Hex("#58422E"),
                ['r'] = Rgba.Hex("#F05A3A"),
                ['h'] = Rgba.Hex("#EADCBC"),
            },
            // A stalker of the abyss: legs and claws of night, a cold glowing eye and sting.
            // The sand scorpion is the stalker's scorpion in sand, its claws dark, its sting amber.
            ["sand_scorpion"] = new Dictionary<char, Rgba>
            {
                ['K'] = Rgba.Hex("#5A3E1E"),
                ['r'] = Rgba.Hex("#F0B040"),
                ['h'] = Rgba.Hex("#F0D090"),
            },
            ["sand_worm"] = new Dictionary<char, Rgba>
            {
                ['r'] = Rgba.Hex("#C8404A"),
                ['s'] = Rgba.Hex("#9C7E52"),
            },
            ["abyss_stalker"] = new Dictionary<char, Rgba>
            {
                ['K'] = Rgba.Hex("#22183A"),
                ['r'] = Rgba.Hex("#BFF4FF"),
                ['h'] = Rgba.Hex("#C8B4FF"),
            },
            // The demons of the nest: bone horns, dark iron, a steel blade; the caster's staff and flame.
            ["demon_soldier"] = new Dictionary<char, Rgba>
            {
                ['h'] = Rgba.Hex("#E2DCCA"),
                ['K'] = Rgba.Hex("#3A3440"),
                ['k'] = Rgba.Hex("#6A6470"),
                ['b'] = Rgba.Hex("#E0E4EE"),
                ['B'] = Rgba.Hex("#9AA0B0"),
            },
            ["demon_caster"] = new Dictionary<char, Rgba>
            {
                ['h'] = Rgba.Hex("#E2DCCA"),
                ['K'] = Rgba.Hex("#4A3422"),
                ['f'] = Rgba.Hex("#FF9A3A"),
                ['F'] = Rgba.Hex("#FFE07A"),
            },
            // The spear: a wooden shaft and an iron head.
            ["myconid"] = new Dictionary<char, Rgba>
            {
                ['c'] = Rgba.Hex("#F0E2D0"),
                ['C'] = Rgba.Hex("#C8B49C"),
                ['K'] = Rgba.Hex("#7A5230"),
                ['h'] = Rgba.Hex("#D8DCE8"),
            },
            // Cooled crust and the glow of the cracks.
            ["magma_slime"] = new Dictionary<char, Rgba>
            {
                ['k'] = Rgba.Hex("#3A1C16"),
                ['y'] = Rgba.Hex("#FFD45A"),
            },
            ["glow_bat"] = new Dictionary<char, Rgba>
            {
                ['y'] = Rgba.Hex("#F4FFB8"),
            },
            ["fire_bat"] = new Dictionary<char, Rgba>
            {
                ['y'] = Rgba.Hex("#FFE070"),
            },
        };

        // The star monsters' borrowed shapes (Docs/LevelCap60.md LC2): the kind whose extra colours they take.
        static readonly Dictionary<string, string> StarTwins = new Dictionary<string, string>
        {
            ["star_wisp"] = "void_wisp",
            ["comet_stalker"] = "sand_scorpion",
            ["meteor_golem"] = "magma_slime",
        };

        // Monsters face right; the view flips them to face left. Seen from behind their eyes are hidden; a pose reshapes
        // them about their middle, standing on the same feet (Reshaped).
        public static PixelImage Monster(string id, Rgba color, int frame, MonsterView view = MonsterView.Side, MonsterPose pose = MonsterPose.Idle)
        {
            // Redrawn as one lit body in its own colours, its pose's squash and its line already on it (the look trial).
            if (id == "frost_mammoth" && FrostMammothArt.On) return FrostMammothArt.Draw(frame, view, pose);
            if (id == "moss_turtle" && MossTurtleArt.On) return MossTurtleArt.Draw(frame, view, pose);
            var ramp = Ramp.Of(color);
            var colors = RampColors(ramp);
            // The star monsters (LC2) take the extra colours of the shape they borrow (below) until drawn.
            string twin = StarTwins.TryGetValue(id, out var borrowed) ? borrowed : id;
            if (Extras.TryGetValue(twin, out var extra) || BigExtras.TryGetValue(twin, out extra) || BiomeExtras.TryGetValue(twin, out extra) || IceSandExtras.TryGetValue(twin, out extra)
                || CrystalLakeExtras.TryGetValue(twin, out extra) || LavaVoidExtras.TryGetValue(twin, out extra) || GreatStarExtras.TryGetValue(twin, out extra))
            {
                foreach (var pair in extra) colors[pair.Key] = pair.Value;
            }
            if (view == MonsterView.Back) colors['e'] = ramp.Main;
            else if (pose == MonsterPose.Windup) colors['e'] = AngryEye;
            else if (pose == MonsterPose.Hurt) colors['e'] = ramp.Dark;
            // The void eye's white and iris go with its eye (CreatureArt.LavaVoid.cs, B4b).
            LavaVoidView(id, view, colors);
            // The great star's: the seer's iris, the golem's core (CreatureArt.GreatStar.cs, LC7).
            GreatStarView(id, view, pose, colors);
            // A kind's own pose colours (a bomb scarab's fuse flaring, CreatureArt.IceSand.cs).
            IceSandPose(id, pose, frame, colors);
            // The big kinds (L, XL) are drawn at their own size, never stretched (CreatureArt.Big.cs).
            var frames = BigFrames(id) ?? BiomeFrames(id) ?? GreatStarFrames(id) ?? id switch
            {
                "ice_slime" => IceCube,
                "magma_slime" => MagmaBlob,
                "spore_shooter" => ThornCap,
                "myconid" => MushroomSoldier,
                "cave_beetle" => Beetle,
                "abyss_stalker" => Scorpion,
                "crystal_bat" => CrystalBat,
                "glow_bat" => GlowBat,
                "fire_bat" => FireBat,
                "crystal_wisp" => Gem,
                "frost_wisp" => FrostWisp,
                "void_wisp" => EyeWisp,
                "lake_crab" => Crab,
                "tide_wisp" => Jelly,
                "sand_scorpion" => Scorpion,
                "sand_worm" => SandWorm,
                "demon_soldier" => DemonSoldier,
                "demon_caster" => DemonCaster,
                "silk_spiderling" => Spiderling,
                "crystal_hatchling" => Spiderling,
                // The star monsters (Docs/LevelCap60.md LC2) borrow the void's shapes in their own colours until drawn.
                "star_wisp" => EyeWisp,
                "comet_stalker" => Scorpion,
                "meteor_golem" => MagmaBlob,
                _ => Slime,
            };
            // The big kinds redrawn from the local image models' pictures (MonsterPictureArt, 2026-11-29).
            var picture = MonsterPictureArt.Draw(id, frame, view, pose);
            var image = picture ?? PixelImage.FromRows(colors, frames[frame % frames.Length]);
            image = pose switch
            {
                // Crouched: two rows shorter and two wider (one each for the small ones). Striking: a row taller, a
                // column narrower. Hit: squashed by one. A big body (CreatureArt.Big.cs) by whole pixels in proportion.
                MonsterPose.Windup => image.Height >= BigRows ? Reshaped(image, -PoseStep(image) - 1, PoseStep(image) + 1)
                    : image.Height >= 14 ? Reshaped(image, -2, 2) : Reshaped(image, -1, 1),
                MonsterPose.Strike => Reshaped(image, PoseStep(image), -PoseStep(image)),
                MonsterPose.Hurt => Reshaped(image, -PoseStep(image), PoseStep(image)),
                _ => image,
            };
            return image.Outlined(picture != null ? MonsterPictureArt.Outline(id) : ramp.Outline);
        }

        static readonly Rgba AngryEye = Rgba.Hex("#FF4A3A");

        // The picture with rows added (or taken away, negative) through its middle and columns likewise, so the
        // outline stays crisp and it stands on the same feet.
        // A big body's rows come and go low in it, under its eyes (CreatureArt.Big.cs).
        static PixelImage Reshaped(PixelImage image, int rows, int columns)
        {
            int width = System.Math.Max(1, image.Width + columns);
            int height = System.Math.Max(1, image.Height + rows);
            int midX = image.Width / 2;
            int midY = image.Height >= BigRows ? image.Height * 4 / 5 : image.Height / 2;
            int Source(int at, int middle, int added) => added >= 0
                ? at < middle ? at : at < middle + added ? middle : at - added
                : at < middle ? at : at - added;
            var result = new PixelImage(width, height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) result[x, y] = image[Source(x, midX, columns), Source(y, midY, rows)];
            }
            return result;
        }

        // ---- The boss ----

        // The bosses (2026-11-09: eight ways and moving with their attacks). Each is drawn from parts for the view
        // (BossView: front, front three-quarter, side, back three-quarter, back; WorldView flips them for the left)
        // and the pose (BossPose): idle breathing, winding up while a telegraph shows, the strike as it lands, a
        // charge's lean and a roar. The canvases have room round the body for raised or flung-out limbs.
        public static PixelImage Boss(string id, Rgba color, int frame, BossView view = BossView.Front, BossPose pose = BossPose.Idle) => id switch
        {
            // The crystal spider queen (2026-11-27): its own picture posed in code (CrystalQueenPose in WorldView).
            "crystal_queen" => CrystalQueenArt.Draw(view, pose switch
            {
                BossPose.Windup => CrystalQueenPose.Rear,
                BossPose.Strike => CrystalQueenPose.Bite,
                BossPose.Charge => CrystalQueenPose.Rush,
                BossPose.Roar => CrystalQueenPose.Screech,
                _ => CrystalQueenPose.Idle,
            }, pose switch
            {
                BossPose.Windup => CrystalQueenArt.FramesOf(CrystalQueenPose.Rear) - 1,
                BossPose.Strike => CrystalQueenArt.StrikeFrame(CrystalQueenPose.Bite),
                BossPose.Roar => CrystalQueenArt.ScreechRise + frame % 4,
                _ => frame,
            }, 1),
            // The lava titan of the caldera (2026-11-28): its own picture posed in code (LavaTitanPose in WorldView).
            "lava_titan" => LavaTitanArt.Draw(view, pose switch
            {
                BossPose.Windup => LavaTitanPose.Heave,
                BossPose.Strike => LavaTitanPose.Smash,
                BossPose.Charge => LavaTitanPose.Rush,
                BossPose.Roar => LavaTitanPose.Roar,
                _ => LavaTitanPose.Idle,
            }, pose switch
            {
                BossPose.Windup => LavaTitanArt.FramesOf(LavaTitanPose.Heave) - 1,
                BossPose.Strike => LavaTitanArt.StrikeFrame(LavaTitanPose.Smash),
                BossPose.Charge => frame,
                BossPose.Roar => LavaTitanArt.RoarRise + frame % 4,
                _ => frame,
            }, 1),
            // The void lord of the abyss (2026-11-28): its own picture posed in code (VoidLordPose in WorldView).
            "void_lord" => VoidLordArt.Draw(view, pose switch
            {
                BossPose.Windup => VoidLordPose.Gather,
                BossPose.Strike => VoidLordPose.Cast,
                BossPose.Charge => VoidLordPose.Blink,
                BossPose.Roar => VoidLordPose.Roar,
                _ => VoidLordPose.Idle,
            }, pose switch
            {
                BossPose.Windup => VoidLordArt.FramesOf(VoidLordPose.Gather) - 1,
                BossPose.Strike => VoidLordArt.StrikeFrame(VoidLordPose.Cast),
                BossPose.Charge => VoidLordArt.StrikeFrame(VoidLordPose.Blink) + 1,
                BossPose.Roar => VoidLordArt.RoarRise + frame % 4,
                _ => frame,
            }, 1),
            // The mad general of the demon nest (2026-11-10): the void lord's robed build in crimson and ember, a ball
            // of fire for the orb, horns through the hood.
            // The tide serpent of the underground lake (2026-11-28): its own picture posed in code (SerpentPose in
            // WorldView).
            "tide_serpent" => SerpentArt.Draw(view, pose switch
            {
                BossPose.Windup => SerpentPose.Draw,
                BossPose.Strike => SerpentPose.Spit,
                BossPose.Charge => SerpentPose.Surge,
                BossPose.Roar => SerpentPose.Roar,
                _ => SerpentPose.Idle,
            }, pose switch
            {
                BossPose.Windup => SerpentArt.FramesOf(SerpentPose.Draw) - 1,
                BossPose.Strike => SerpentArt.StrikeFrame(SerpentPose.Spit),
                BossPose.Charge => SerpentArt.StrikeFrame(SerpentPose.Surge),
                BossPose.Roar => SerpentArt.RoarRise + frame % 4,
                _ => frame,
            }, 1),
            // The crown wraith under the harbour's lake (2026-11-11): the robed build drowned, sea-green and pale, a cold
            // orb, the sunken crown on its hood.
            "crown_wraith" => VoidLord(frame, view, pose, "#1E4A4E", "#7AD8C8", "#A8F0FF", "#E8FFFF", crown: true),
            // The antlion of the sand cave (2026-11-27): its own picture posed in code (AntlionPose in WorldView).
            "antlion" => AntlionArt.Draw(view, pose switch
            {
                BossPose.Windup => AntlionPose.Gape,
                BossPose.Strike => AntlionPose.Snap,
                BossPose.Charge => AntlionPose.Burrow,
                BossPose.Roar => AntlionPose.Roar,
                _ => AntlionPose.Idle,
            }, pose switch
            {
                BossPose.Windup => AntlionArt.FramesOf(AntlionPose.Gape) - 1,
                BossPose.Strike => AntlionArt.StrikeFrame(AntlionPose.Snap),
                BossPose.Roar => AntlionArt.RoarRise + frame % 4,
                _ => frame,
            }, 1),
            // The vein eater of the mining village (2026-11-12): a Retro Diffusion picture posed in code. WorldView draws
            // its own wind-up for each attack (VeinPose); these are its plain poses for everywhere else.
            "vein_eater" => VeinEaterArt.Draw(view, pose switch
            {
                BossPose.Windup => VeinPose.Rear,
                BossPose.Strike => VeinPose.Swipe,
                BossPose.Charge => VeinPose.Rush,
                BossPose.Roar => VeinPose.Roar,
                _ => VeinPose.Idle,
            }, frame, 1, false),
            // The samurai of the forgotten shrine (2026-11-12): likewise a Retro Diffusion picture posed in code, its blade
            // drawn in code (SamuraiPose in WorldView).
            "shrine_samurai" => SamuraiArt.Draw(view, pose switch
            {
                BossPose.Windup => SamuraiPose.Stance,
                BossPose.Strike => SamuraiPose.Draw,
                BossPose.Charge => SamuraiPose.Dash,
                BossPose.Roar => SamuraiPose.Kiai,
                _ => SamuraiPose.Idle,
            }, frame, 1),
            // The mad general of the demon nest (2026-11-27): a horned demon commander with a flaming greatsword and a war
            // banner (GeneralPose in WorldView).
            "mad_general" => GeneralArt.Draw(view, pose switch
            {
                BossPose.Windup => GeneralPose.Wind,
                BossPose.Strike => GeneralPose.Cleave,
                BossPose.Charge => GeneralPose.Charge,
                BossPose.Roar => GeneralPose.Roar,
                _ => GeneralPose.Idle,
            }, pose switch
            {
                BossPose.Windup => GeneralArt.FramesOf(GeneralPose.Wind) - 1,
                BossPose.Strike => GeneralArt.StrikeFrame(GeneralPose.Cleave),
                BossPose.Roar => GeneralArt.RoarRise + frame % 4,
                _ => frame,
            }, 1),
            // The cave warden of the fallen shrine (2026-11-26): likewise, a mossy stone golem (WardenPose in WorldView).
            "cave_warden" => WardenArt.Draw(view, pose switch
            {
                BossPose.Windup => WardenPose.Raise,
                BossPose.Strike => WardenPose.Slam,
                BossPose.Charge => WardenPose.Charge,
                BossPose.Roar => WardenPose.Roar,
                _ => WardenPose.Idle,
            }, pose switch
            {
                BossPose.Windup => WardenArt.FramesOf(WardenPose.Raise) - 1,
                BossPose.Strike => WardenArt.StrikeFrame(WardenPose.Slam),
                BossPose.Roar => WardenArt.RoarRise + frame % 4,
                _ => frame,
            }, 1),
            // The black knight of the hero's hut (2026-11-12): likewise, its war hammer drawn in code (KnightPose in
            // WorldView).
            "black_knight" => KnightArt.Draw(view, pose switch
            {
                BossPose.Windup => KnightPose.Raise,
                BossPose.Strike => KnightPose.Smash,
                BossPose.Charge => KnightPose.Charge,
                BossPose.Roar => KnightPose.Roar,
                _ => KnightPose.Idle,
            }, frame, 1),
            // The silk mother of the forgotten shrine (2026-11-13): its body from a Retro Diffusion picture, its eight
            // legs drawn and moved in code (SpiderPose in WorldView).
            "silk_mother" => SpiderArt.Draw(view, pose switch
            {
                BossPose.Windup => SpiderPose.Rear,
                BossPose.Strike => SpiderPose.Bite,
                BossPose.Charge => SpiderPose.Rush,
                BossPose.Roar => SpiderPose.Screech,
                _ => SpiderPose.Idle,
            }, pose switch
            {
                BossPose.Windup => SpiderArt.FramesOf(SpiderPose.Rear) - 1,
                BossPose.Strike => SpiderArt.StrikeFrame(SpiderPose.Bite),
                BossPose.Roar => SpiderArt.ScreechRise + frame % 4,
                _ => frame,
            }, 1),
            // The gatekeepers of the black castle (EB1, 2026-12-22): two bodies of one frame (GateTwinsArt).
            "gate_twins" or "gate_twins_ember" => GateTwinsArt.Draw(view, pose switch
            {
                BossPose.Windup => GateTwinsPose.SweepBack,
                BossPose.Strike => GateTwinsPose.SweepCut,
                BossPose.Charge => GateTwinsPose.RushSlide,
                BossPose.Roar => GateTwinsPose.Roar,
                _ => GateTwinsPose.Idle,
            }, pose switch
            {
                BossPose.Windup => GateTwinsArt.FramesOf(GateTwinsPose.SweepBack) - 1,
                BossPose.Strike => GateTwinsArt.StrikeFrame(GateTwinsPose.SweepCut),
                BossPose.Charge => GateTwinsArt.StrikeFrame(GateTwinsPose.RushSlide),
                BossPose.Roar => GateTwinsArt.RoarRise + frame % 4,
                _ => frame,
            }, id == "gate_twins_ember"),
            "royal_colossus" => ColossusArt.Whole(pose switch
            {
                BossPose.Windup => ColossusPose.SlamRaise,
                BossPose.Strike or BossPose.Charge => ColossusPose.SlamDrop,
                BossPose.Roar => ColossusPose.Roar,
                _ => ColossusPose.Idle,
            }, pose switch
            {
                BossPose.Windup => ColossusArt.FramesOf(ColossusPose.SlamRaise) - 1,
                BossPose.Strike or BossPose.Charge => ColossusArt.StrikeFrame(ColossusPose.SlamDrop),
                BossPose.Roar => ColossusArt.StrikeFrame(ColossusPose.Roar) + 4 + frame % 4,
                _ => frame,
            }, 1, 200, 340, 90),
            // The black-winged apostle (EB10): a fencer with two wings (FallenApostleArt).
            "fallen_apostle" => FallenApostleArt.Draw(view, pose switch
            {
                BossPose.Windup => ApostlePose.SlashAim,
                BossPose.Strike => ApostlePose.Slash,
                BossPose.Charge => ApostlePose.Dash,
                BossPose.Roar => ApostlePose.Roar,
                _ => ApostlePose.Idle,
            }, pose switch
            {
                BossPose.Windup => FallenApostleArt.FramesOf(ApostlePose.SlashAim) - 1,
                BossPose.Strike => FallenApostleArt.StrikeFrame(ApostlePose.Slash),
                BossPose.Charge => FallenApostleArt.StrikeFrame(ApostlePose.Dash),
                BossPose.Roar => FallenApostleArt.RoarFrom + frame % (FallenApostleArt.FramesOf(ApostlePose.Roar) - FallenApostleArt.RoarFrom),
                _ => frame % FallenApostleArt.FramesOf(ApostlePose.Idle),
            }),
            // Kyle the hero (EB2): a man of the village's own size, drawn from a skeleton (HeroKyleArt).
            "hero_kyle" => HeroKyleArt.Draw(view, pose switch
            {
                BossPose.Windup => KylePose.CutAim,
                BossPose.Strike => KylePose.Cut,
                BossPose.Charge => KylePose.Thrust,
                BossPose.Roar => KylePose.Roar,
                _ => KylePose.Idle,
            }, pose switch
            {
                BossPose.Windup => HeroKyleArt.FramesOf(KylePose.CutAim) - 1,
                BossPose.Strike => HeroKyleArt.StrikeFrame(KylePose.Cut),
                BossPose.Charge => HeroKyleArt.StrikeFrame(KylePose.Thrust),
                BossPose.Roar => HeroKyleArt.RoarFrom + frame % (HeroKyleArt.FramesOf(KylePose.Roar) - HeroKyleArt.RoarFrom),
                _ => frame % HeroKyleArt.FramesOf(KylePose.Idle),
            }),
            "void_devourer" => VoidDevourerArt.Portrait(frame, view, pose),
            // The dragon of the red star (EB8): turned off the front, so its neck and the wings behind it both show.
            "red_dragon" => RedDragonArt.Draw(DragonPose.Stand(), -0.75f, DragonLook.Whole),
            // The black hydra (EB9): the same, so that no neck hides another.
            "black_hydra" => BlackHydraArt.Draw(HydraPose.Stand(), -0.75f, HydraLook.Whole),
            // The old demon king (EB5): a tall man in a long dark robe, drawn from a skeleton (OldDemonKingArt).
            "old_demon_king" => OldDemonKingArt.Portrait(frame, view, pose),
            // The plague marshal (EB4): plates full of rats, drawn from a skeleton (PlagueMarshalArt).
            "plague_marshal" => PlagueMarshalArt.Portrait(frame, view, pose),
            _ => Warden(color, frame, view, pose),
        };

        static bool Behind(BossView view) => view == BossView.Back || view == BossView.BackSide;

        // How far a view turns the face toward the right, in steps (0 front or back, 1 three-quarter, 2 side).
        static int Turn(BossView view) => view == BossView.Side ? 2 : view == BossView.FrontSide || view == BossView.BackSide ? 1 : 0;

        // The void lord: a hooded shape in a long cloak that floats over the ground, two cold eyes in the dark of the
        // hood, an orb of the void held before it and stars turning round its head. It lifts the orb overhead to wind
        // up, thrusts it out to strike and flares its cloak to roar; side on, the cloak narrows and the orb is held
        // out in front; from behind, the hood is closed and the orb hidden.
        static PixelImage VoidLord(int frame, BossView view, BossPose pose, string cloakColor = "#3A2C5C", string trimColor = "#9A7CFF",
            string orbColor = "#C8A8FF", string eyeColor = "#BFF4FF", bool horns = false, bool crown = false)
        {
            const int width = 46;
            const int height = 46;
            var image = new PixelImage(width, height);
            var cloak = Ramp.Of(cloakColor);
            var trim = Ramp.Of(trimColor);
            var orb = Ramp.Of(orbColor);
            var eye = Rgba.Hex(eyeColor);
            int bob = (frame % 2 == 1 ? -1 : 0) + (pose == BossPose.Windup ? -2 : pose == BossPose.Strike ? 1 : 0);
            bool behind = Behind(view);
            int turn = Turn(view);
            const int cx = 23;
            int face = cx + turn * 2;
            int flare = pose == BossPose.Roar ? 4 : pose == BossPose.Strike ? 2 : 0;
            float narrow = turn == 2 ? 0.65f : turn == 1 ? 0.85f : 1;
            void Set(int x, int y, Rgba c)
            {
                if (image.Inside(x, y)) image[x, y] = c;
            }

            // The cloak: wider toward the hem, frayed at the bottom, with a lit edge down each side; a charge drags it
            // back away from the way it rushes.
            for (int y = 13; y < 40; y++)
            {
                int half = (int)System.Math.Round((5 + (y - 13) * (9 + flare) / 27f) * narrow);
                int drag = pose == BossPose.Charge ? -(y - 13) / 6 : 0;
                bool frayed = y >= 37;
                for (int x = cx - half; x <= cx + half; x++)
                {
                    if (frayed && (x + y) % 3 == 0) continue;
                    var color = x <= cx - half + 1 ? cloak.Light : x >= cx + half - 1 ? cloak.Dark : (x + y) % 7 == 0 ? cloak.Shade : cloak.Main;
                    Set(x + drag, y + bob, color);
                }
                if (!frayed)
                {
                    Set(cx - half + drag, y + bob, trim.Main);
                    Set(cx + half + drag, y + bob, trim.Shade);
                }
            }
            // The hood: dark inside facing the viewer, closed cloth from behind.
            for (int y = 6; y < 16; y++)
            {
                int half = y < 9 ? y - 4 : 6;
                for (int x = face - half; x <= face + half; x++) Set(x, y + bob, cloak.Main);
            }
            if (!behind)
            {
                int left = face - 3 + turn;
                for (int y = 9; y < 15; y++)
                {
                    for (int x = left; x <= face + 3; x++) Set(x, y + bob, Rgba.Hex("#08060C"));
                }
                var bright = pose == BossPose.Roar || pose == BossPose.Windup ? Rgba.White : eye;
                if (turn < 2) Set(face - 2 + turn, 11 + bob, bright);
                Set(face + 2, 11 + bob, bright);
                if (turn < 2) Set(face - 2 + turn, 12 + bob, trim.Main);
                Set(face + 2, 12 + bob, trim.Main);
            }
            else
            {
                for (int y = 8; y < 15; y++) Set(face, y + bob, cloak.Shade);
            }
            // Horns of bone curving up out of the hood.
            if (horns)
            {
                var bone = Ramp.Of("#E2DCCA");
                for (int i = 0; i < 6; i++)
                {
                    Set(face - 5 - i / 2, 7 - i + bob, i < 3 ? bone.Main : bone.Light);
                    Set(face - 4 - i / 2, 7 - i + bob, bone.Shade);
                    Set(face + 5 + i / 2, 7 - i + bob, i < 3 ? bone.Shade : bone.Main);
                    Set(face + 4 + i / 2, 7 - i + bob, bone.Dark);
                }
            }
            // A sunken king's crown over the hood (2026-11-11, the crown wraith): a gold band with three points, green
            // with the lake's tarnish in places.
            if (crown)
            {
                var gold = Ramp.Of("#F0BE40");
                var tarnish = Rgba.Hex("#5AA88A");
                for (int x = face - 5; x <= face + 5; x++)
                {
                    Set(x, 6 + bob, (x - face) % 4 == 0 ? tarnish : gold.Main);
                    Set(x, 7 + bob, gold.Shade);
                }
                foreach (int px in new[] { face - 4, face, face + 4 })
                {
                    Set(px, 5 + bob, gold.Light);
                    Set(px, 4 + bob, gold.Main);
                }
                Set(face, 3 + bob, gold.Light);
            }
            // The orb with sleeves reaching to it: before the chest, overhead to wind up, thrust out and down to strike;
            // side on it is held out ahead. From behind only the sleeves show.
            int ox = cx + turn * 4 + (pose == BossPose.Strike ? turn * 2 : 0);
            int oy = pose == BossPose.Windup ? 3 : pose == BossPose.Strike ? 27 : 24;
            if (!behind)
            {
                int glow = pose == BossPose.Strike || pose == BossPose.Windup ? 14 : 10;
                for (int dy = -4; dy <= 4; dy++)
                {
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int d = dx * dx + dy * dy;
                        if (d > glow) continue;
                        Set(ox + dx, oy + dy + bob, d <= 1 ? Rgba.White : d <= 4 ? orb.Light : d <= 8 ? orb.Main : orb.Shade);
                    }
                }
            }
            int sleeveY = pose == BossPose.Windup ? 8 : 21;
            for (int i = 0; i < 5; i++)
            {
                int toward = pose == BossPose.Windup ? -i : i / 2;
                Set(cx - (int)(9 * narrow) + i, sleeveY + toward + bob, cloak.Light);
                Set(cx + (int)(9 * narrow) - i, sleeveY + toward + bob, cloak.Shade);
            }
            // Stars turning round the head, faster in a roar.
            for (int i = 0; i < 6; i++)
            {
                double angle = (i + frame * (pose == BossPose.Roar ? 1.5 : 0.5)) / 6 * System.Math.PI * 2;
                int sx = face + (int)System.Math.Round(System.Math.Cos(angle) * 13);
                int sy = 11 + (int)System.Math.Round(System.Math.Sin(angle) * 4) + bob;
                Set(sx, sy, i % 2 == 0 ? Rgba.White : trim.Light);
            }
            return image.Outlined(Rgba.Hex("#08060C"));
        }

        // The cave warden (and in basalt the lava titan): a golem of stacked stone blocks with a glowing core. Its
        // arms go up over its head to wind up, smash down in front to strike, swing back in a charge and fling wide
        // to roar. Side on it narrows to one arm in front of the other; from behind, a back of stones, no face or core.
        static PixelImage Warden(Rgba color, int frame, BossView view, BossPose pose, bool molten = false)
        {
            const int width = 44;
            const int height = 42;
            const int ox = 4;
            const int oy = 6;
            var image = new PixelImage(width, height);
            var stone = Ramp.Of(color);
            var darkStone = Ramp.Of(color.Scale(0.8f));
            var farStone = Ramp.Of(color.Scale(0.65f));
            var glow = Ramp.Of(Rgba.Hex("#FFB040"));
            var moss = molten ? Rgba.Hex("#FF7A1E") : Rgba.Hex("#5E8A3C");
            bool behind = Behind(view);
            int turn = Turn(view);
            int bob = (frame % 2 == 1 ? -1 : 0) + (pose == BossPose.Windup ? -1 : pose == BossPose.Strike ? 1 : 0);
            // The arms: how far up, and how far in toward the body (out when negative), by the pose.
            var (shoulderUp, armUp, armIn) = pose switch
            {
                BossPose.Windup => (3, 19, 1),
                BossPose.Strike => (-2, -4, 3),
                BossPose.Charge => (0, 2, -1),
                BossPose.Roar => (2, 6, -3),
                _ => (0, 0, 0),
            };
            void Put(int x, int y, Rgba c)
            {
                if (image.Inside(x + ox, y + oy)) image[x + ox, y + oy] = c;
            }
            void Stone(int x, int y, int w, int h, Ramp ramp, int salt)
            {
                var part = new PixelImage(w, h);
                Block(part, 0, 0, w, h, ramp, salt);
                for (int j = 0; j < h; j++)
                {
                    for (int i = 0; i < w; i++)
                    {
                        if (part[i, j].A > 0) Put(x + i, y + j, part[i, j]);
                    }
                }
            }

            // Side on the body is narrower and moves toward the way it faces; turned three-quarters, a little.
            int torsoX = turn == 2 ? 9 : 5 + turn;
            int torsoW = turn == 2 ? 18 : 26 - turn * 2;
            int headX = 12 + turn * 3;
            int lean = pose == BossPose.Charge ? turn * 2 : 0;
            // The far arm first (darker, partly behind the body), then legs, body, head and the near arm over them.
            int nearArmX = 26 + (turn == 2 ? -4 : 0) - armIn;
            int farArmX = turn == 2 ? 6 + armIn : 0 + armIn;
            if (turn > 0)
            {
                Stone(farArmX, 16 + bob - armUp, 8, 12, farStone, 4);
                Stone(farArmX, 7 + bob - shoulderUp, 10, 10, farStone, 6);
            }
            if (turn == 2)
            {
                Stone(12, 25, 7, 9, farStone, 1);
                Stone(17, 25, 7, 9, darkStone, 2);
            }
            else
            {
                Stone(9 + turn, 25, 7, 9, darkStone, 1);
                Stone(20 + turn, 25, 7, 9, darkStone, 2);
            }
            Stone(torsoX + lean, 10 + bob, torsoW, 17, stone, 3);
            if (turn == 0)
            {
                Stone(0 + armIn, 16 + bob - armUp, 8, 12, darkStone, 4);
                Stone(0 + armIn, 7 + bob - shoulderUp, 10, 10, stone, 6);
            }
            Stone(headX + lean, 1 + bob - (pose == BossPose.Roar ? 1 : 0), 12, 10, stone, 8);
            Stone(nearArmX + 2 + lean, 16 + bob - armUp, 8, 12, darkStone, 5);
            Stone(nearArmX + lean, 7 + bob - shoulderUp, 10, 10, stone, 7);

            int hy = 1 + bob - (pose == BossPose.Roar ? 1 : 0);
            int cx = 18 + turn * 3 + lean;
            int cy = 17 + bob;
            if (!behind)
            {
                // Brow and eyes: both facing the viewer, the near one side on.
                for (int x = headX + 1 + lean; x < headX + 11 + lean; x++) Put(x, hy + 4, stone.Dark);
                var eyes = turn == 2 ? new[] { 20, 21 } : new[] { 15, 16, 19, 20 };
                foreach (int x in eyes)
                {
                    int ex = x + (turn == 2 ? 3 : turn * 3) + lean;
                    Put(ex, hy + 5, pose == BossPose.Windup || pose == BossPose.Roar ? Rgba.White : glow.Light);
                    Put(ex, hy + 6, glow.Main);
                }
                // The core: a gem in the chest with a ring of light, brighter as it winds up; side on, its edge.
                int reach = pose == BossPose.Windup || pose == BossPose.Strike ? 4 : 3;
                for (int dy = -reach; dy <= reach; dy++)
                {
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        if (turn == 2 && dx > 1) continue;
                        int d = System.Math.Abs(dx) + System.Math.Abs(dy);
                        if (d == reach) Put(cx + dx, cy + dy, stone.Dark);
                        else if (d == reach - 1) Put(cx + dx, cy + dy, glow.Shade);
                        else if (d >= 1) Put(cx + dx, cy + dy, glow.Main);
                        else Put(cx + dx, cy + dy, glow.Light);
                    }
                }
                Put(cx - 1, cy - 1, Rgba.White);
            }
            else
            {
                // From behind: a spine of darker stones down the back.
                for (int y = 12; y < 25; y += 3)
                {
                    for (int x = cx - 2; x <= cx + 1; x++) Put(x, y + bob, stone.Shade);
                    Put(cx - 2, y + bob + 1, stone.Dark);
                }
            }

            // Cracks and moss, riding on their parts.
            Line(image, torsoX + 3 + ox + lean, 14 + bob + oy, new[] { (1, 1), (1, 0), (1, 1), (0, 1), (1, 1) }, stone.Dark);
            foreach (var (x, y) in new[] { (2, 8), (3, 8), (4, 8), (3, 9) }) if (turn == 0) Put(x + armIn, y + bob - shoulderUp, moss);
            foreach (var (x, y) in new[] { (3, 1), (4, 1), (2, 1), (3, 2) }) Put(nearArmX + x, 7 + y + bob - shoulderUp, moss);
            foreach (var (x, y) in new[] { (1, 1), (2, 1), (3, 1), (2, 2) }) Put(headX + x + lean, hy + y, moss);
            if (molten)
            {
                // Glowing seams down the body and the near arm.
                Line(image, torsoX + 5 + ox + lean, 12 + bob + oy, new[] { (1, 1), (0, 1), (1, 1), (1, 0), (0, 1) }, Rgba.Hex("#FFB040"));
                if (turn < 2) Line(image, torsoX + torsoW - 7 + ox + lean, 12 + bob + oy, new[] { (1, 1), (0, 1), (-1, 1), (0, 1), (1, 1) }, Rgba.Hex("#FFB040"));
                Line(image, nearArmX + 5 + ox + lean, 18 + bob - armUp + oy, new[] { (-1, 1), (0, 1), (-1, 1) }, Rgba.Hex("#FF7A1E"));
            }
            return image.Outlined(stone.Outline);
        }

        // A filled oval lit from the top left.
        static void Ellipse(PixelImage image, int cx, int cy, int rx, int ry, Ramp ramp)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    float u = (x - cx) / (float)rx;
                    float v = (y - cy) / (float)ry;
                    float d = u * u + v * v;
                    if (d > 1) continue;
                    float light = -u * 0.4f - v * 0.6f;
                    image[x, y] = d > 0.8f ? ramp.Dark : light > 0.35f ? ramp.Light : light < -0.3f ? ramp.Shade : ramp.Main;
                }
            }
        }

        // A line two pixels thick, lit along its top edge.
        static void Thick(PixelImage image, int x0, int y0, int x1, int y1, Rgba color, Rgba light)
        {
            int steps = System.Math.Max(System.Math.Abs(x1 - x0), System.Math.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                int x = x0 + (x1 - x0) * i / System.Math.Max(1, steps);
                int y = y0 + (y1 - y0) * i / System.Math.Max(1, steps);
                image[x, y] = light;
                image[x, y + 1] = color;
            }
        }

        // A stone block lit from the top left, with its corners knocked off and a few dark specks.
        static void Block(PixelImage image, int x, int y, int width, int height, Ramp ramp, int salt)
        {
            for (int j = 0; j < height; j++)
            {
                for (int i = 0; i < width; i++)
                {
                    bool corner = (i == 0 || i == width - 1) && (j == 0 || j == height - 1);
                    if (corner) continue;
                    var color = ramp.Main;
                    if (j == 0 || (j == 1 && (i == 0 || i == width - 1))) color = ramp.Light;
                    else if (j == height - 1) color = ramp.Dark;
                    else if (i == width - 1 || j == height - 2) color = ramp.Shade;
                    else if (i == 0) color = ramp.Main.Mix(ramp.Light, 0.5f);
                    else if (PixelNoise.Hash(i, j, salt) % 11 == 0) color = ramp.Shade;
                    image[x + i, y + j] = color;
                }
            }
        }

        static void Line(PixelImage image, int x, int y, (int X, int Y)[] steps, Rgba color)
        {
            image[x, y] = color;
            foreach (var (dx, dy) in steps)
            {
                x += dx;
                y += dy;
                image[x, y] = color;
            }
        }

        // ---- Shadows ----

        // A soft dark oval under something standing on the floor, the given number of pixels across.
        public static PixelImage Shadow(int width)
        {
            int height = System.Math.Max(3, width / 3);
            var image = new PixelImage(width, height);
            float rx = width / 2f;
            float ry = height / 2f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f - rx) / rx;
                    float v = (y + 0.5f - ry) / ry;
                    float d = u * u + v * v;
                    if (d <= 1) image[x, y] = new Rgba(0, 0, 0, d < 0.45f ? 110 : 70);
                }
            }
            return image;
        }
    }
}
