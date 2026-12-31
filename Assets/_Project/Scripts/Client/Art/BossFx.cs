using System;
using System.Collections.Generic;

namespace Game.Client
{
    // Which of the bosses' own effects (E6, Docs/EffectsRework.md 11).
    enum BossFx : ushort
    {
        // The cave warden's pillars: one on its way up and out, fallen, its foot loose and kicked back, and one rolled over
        // the floor (BossFx.CaveWarden.cs).
        WardenRising, WardenBurstOut, WardenFell, WardenHeel, WardenKick, WardenGrind,
        // One hauled in over the floor, swung about its foot and shattered where it lies; the floor shaken under them all,
        // and up on one of them where it is not felt.
        WardenDragged, WardenSwung, WardenShattered, WardenQuake, WardenHaven,
        // Itself: the stones going round over it while it is stunned (each frame), its core's light running down into the
        // floor, and the dust off the heap it falls into, open in the middle.
        WardenDazed, WardenEbbs, WardenHeap, WardenCleft, WardenHum, WardenSift, WardenArm, WardenSeam,
        // Its strain in the joints of its stone (each frame), the ruts of its run and where it ends; whom it calls: the violet
        // running out to three places (each frame) and one coming up there; the order of a trail, a foot about to come down,
        // a drum lit as a wave passes, the edges of the core's beam, grit in a shaft of light.
        WardenStrain, WardenGouge, WardenCalls, WardenPlop, WardenPeg, WardenLooms, WardenNode, WardenBeam, WardenMotes,
        // ---- the crystal queen ----
        // A beam of light along a line from the origin: thin, full, narrowing, then a thin line left. Size its
        // length, Width how thick, Dir its way.
        Beam,
        // What comes down onto a warned circle (a loop over the warning, Progress how full it is): its shadow
        // growing on the floor, then the thing itself with a streak behind. Size the circle's radius. Count what
        // falls: 0 a crystal, 1 a ball of fire, 2 burning arrows.
        ShardDrop,
        // Where it struck: it stands in the floor with splinters sprung up round it, then all of it breaks.
        ShardFall,
        // Crystals standing up round a ring and breaking (the floor ringing). Size the ring's radius; Inner, if set,
        // the wave runs on out to Size from crystals standing at Inner.
        CrystalRing,
        // Fangs closing at the end of a wedge: a star and shards flung on along Dir. Size the reach.
        Fangs,
        // Light coming down as a column onto a circle. Size the circle's radius.
        Column,
        // Shards and sparks thrown one way: Count of them over Width degrees round Dir, out to Size.
        Spray,

        // ---- shared by the bosses ----
        // A few bits thrown one way, in what the ramp is made of (sparks of fire, chips of crystal, stones, sand,
        // wisps): Count of them round Dir, out to Size. What the old square dots were.
        Cinders,

        // Shots let fly (F2), bosses' and monsters' alike: a short flash and sparks at each muzzle, a ring where
        // they left. The origin is the shooter's middle, Size how far out the shots leave it, Dir the middle of their
        // ways, Width the degrees they spread over (300 and more: all round, one ring at Size and a flash for up to
        // eight of them), Count how many. Ramp what the shots are made of (ShotArt.RampOf); Tint a kind's own colour.
        Muzzle,

        // The rework's explosion (FxLayers.Blast) wherever the view has one that is no skill's or attack's own (F2,
        // in place of the old one-picture burst): Size its reach. Big: rocks thrown. Plain: in the air, so only the
        // ball, the wave, the sparks and the light (no soot or smoke on the floor).
        Blast,

        // ---- the mad general ----
        // Fire running round a ring's band from Dir: tongues of flame in rows, soot under them, sparks rising. Size the
        // band's outer radius, Inner its inner.
        FireBand,
        // The burning blade through a wedge: a thick smear swept across it, flame along its track, sparks flung on. Size
        // the reach, Width the wedge in degrees, Dir its middle. Big: the blade white-hot (his last phase).
        Cleave,
        // Fire where he pointed: an explosion and what burns on after. Size its radius. Count 2: the volley's arrows.
        FireCall,
        // Ghostly spears thrust up along a line from its middle outward. Size the line's length, Dir its way.
        Spears,

        // ---- the bosses of stone (the cave warden, the vein eater, the black knight) ----
        // A blow into the floor or a rock come down on it: a cloud of dust, the floor split, stones thrown up over
        // their shadows, a wave over the floor. Size its radius, Count how many stones (0: by its weight), Big the
        // heavier; Plain leaves the splits out (where the floor is cracked another way).
        Slam,
        // An arm or a hammer swept through a wedge: a smear of dust across it, dust rolling off its arc, stones flung
        // on. Size the reach, Width the wedge in degrees, Dir its middle.
        Sweep,
        // A ring of broken floor rolling out: dust and stones all round the band. Size its outer radius, Inner its inner.
        Rumble,
        // Stone bursting up through the floor: a spike that stands a moment and crumbles. Size its radius.
        Spike,

        // ---- the antlion ----
        // A jet of sand along a line: streams of grains running down it, grains scattered off its sides, dust where
        // it ends. Size its length, Width how wide, Dir its way.
        SandJet,
        // The floor sliding into a funnel: grains running round and in, broken rings closing, a dark middle. Size its
        // radius. Big: the storm's front, thrown up as well.
        Whirl,
        // Sand flung up out of the floor in a fan, falling back, over rolling dust. Size its radius; Width, if set,
        // the fan is thrown along Dir over that many degrees instead of straight up.
        SandBurst,

        // ---- the tide serpent (2026-11-28) ----
        // Its body lashed through a wedge: a wall of water swept across it, foam left along its arc, drops flung on.
        // Size the reach, Width the wedge in degrees, Dir its middle.
        Wave,
        // A jet of water along a line: lumps of water driven down it in three streams, spray off its sides, a splash
        // where it ends. Size its length, Width how wide, Dir its way.
        Torrent,
        // Water churning round a ring's band: broken rings turning, foam running round, drops thrown off the outside.
        // Size the band's outer radius, Inner its inner (0: a whole circle dragged round and in).
        Maelstrom,
        // A column of water bursting up out of the floor and falling back as rain over spreading ripples. Size its
        // radius. Big: the heavier (taller, more of it).
        Geyser,

        // ---- the void lord (2026-11-28, BossFx.Void.cs) ----
        // Fingers of the void thrown across a wedge and closing like a hand, frost popping where it shuts. Size the
        // reach, Width the wedge in degrees, Dir its middle.
        VoidClaw,
        // A star come down out of the dark onto a circle: a white burst, frost thrown over the floor, ice standing up and
        // breaking. Size its radius. Big: from higher, more of it.
        Comet,
        // A rift torn along a line, ice left standing in it and shattering; Big: a lance of ice thrown down it instead.
        // Size its length, Width how wide, Dir its way.
        Rift,
        // The floor drawn into a point (rings closing, scraps pulled in, the middle black), then thrown back out in frost
        // and ice. Size its radius. Big: the heavier.
        Singularity,
        // Rings turning opposite ways round a band, stars running round it, frost thrown off the outside. Size the band's
        // outer radius, Inner its inner (0: a whole circle).
        Horizon,
        // ---- the crown wraith (2026-11-28, CrownWraithFx.cs): lightning and drowned souls ----
        // A forked bolt down out of the dark onto a circle, arcs crawling over the floor. Size its radius. Big: the
        // heavier (struck twice).
        Thunder,
        // A spear of lightning thrown down a line. Size its length, Width how wide, Dir its way.
        Lance,
        // The claws of its spectral hand raked through a wedge, crackling. Size the reach, Width the wedge's degrees.
        Talons,
        // Lightning running round a ring's band. Size the outer radius, Inner the inner. Plain: the smaller ripple.
        ArcRing,

        // ---- the lava titan (2026-11-28) ----
        // Lava bursting out of the floor where a blow came down: a ball of fire, gobbets of lava thrown up and falling
        // back cooling from yellow to dark, a pool left glowing that crusts over, the floor split and smoking. Size its
        // radius. Big: the heavier (more of it). Count 2: a column of lava spouting up out of it first (the eruption).
        Magma,
        // A wall of fire rolled out across a wedge: a row of tall flames running outward from the origin, burning on
        // where it passed, sparks thrown ahead of it. Size the reach, Width the wedge in degrees, Dir its middle.
        FlameWave,
        // The floor splitting along a line from the origin: a glowing crack running out, lava spurting up out of it
        // here and there, then cooling. Size its length, Dir its way.
        Fissure,

        // ---- the bosses with no effects of their own (the lava titan, the void lord, the crown wraith) ----
        // What the blow is made of, laid over the shared landing at a few places in its shape (Form): fire that
        // bursts and burns on (Ramp Fire), rings and scraps drawn into the middle (Violet), water thrown up in a
        // column over ripples (Cold), souls scattering (Spirit), a bolt come down (Bolt). Size the reach, Inner a
        // ring's inner radius, Width a wedge's degrees or a line's width, Dir its way.
        Element,

        // ---- the bosses' own finishers (F2, Docs/BossFinishers.md 4; BossFx.Finishers.cs) ----
        // The lava titan's volcano gathering (a loop, drawn each frame of the wind-up): lava's heat drawn in to its
        // heart from round it. Size how far out it starts, Progress how far the wind-up is.
        TitanGather,
        // Its boulders and its heat on the beats (BossFx.LavaTitan.cs).
        TitanFalling, TitanCrater, TitanHeat, TitanSlag, TitanFurrow,
        // What it pours running out over the floor (Size how far, Width how wide), and a crust stoked till it bursts.
        // Size, Width in degrees: a vent spewing out over a wedge.
        TitanFlow, TitanStoke, TitanSpew, TitanRing, TitanSplit,
        // The volcano going off at its feet: rings of fire one after another and columns of fire shooting up round
        // it. Size the outer ring's radius, Count the columns.
        TitanEruption,
        // What it leaves: cracks round its feet cooling from glowing to dark, ash drifting up. Size their reach.
        TitanCooling,

        // The other bosses' finishers (F2, 2026-11-29), three each: the gathering (a loop drawn each frame of the
        // wind-up, Progress how far it is), the going off and what it leaves. What each is told (WorldView.Finisher.cs
        // OwnOf): Size its reach in pixels, Inner the arena's radius in pixels, Dir the finisher's way in degrees (its
        // first warning's, or the landing blow's), Count as its row says. Weak: a phase 2 finisher's (the same
        // picture a step fainter, Stamps). BossFx.FinishersA.cs, FinishersB.cs, FinishersC.cs.
        // The cave warden · 핵 폭주 (at its core; Size 4 tiles, then the arena, then 6 tiles).
        WardenGather, WardenBurst, WardenScorch,
        // The antlion · 개미지옥의 입 (at the arena's middle; Size the arena, then the maw's 4 tiles, then 5).
        AntlionGather, AntlionMaw, AntlionFunnel,
        // The crystal queen · 왕관의 별자리 (gathering at the queen over the arena; then where the first star lands, 3 tiles).
        QueenGather, QueenStars, QueenBloom,
        // The mad general · 불화살 일제 사격 (gathering at him over the arena; then over the arena's middle, Dir the way the
        // bands fall one after another).
        GeneralGather, GeneralVolley, GeneralEmbers,
        // The black knight · 심판의 일격 (at its hammer, 3 tiles; then at its feet, 7 tiles). Its leap (phase 2) weak.
        KnightGather, KnightJudgement, KnightRift,
        // The shrine samurai · 오의 천섬 (at her; Size the ring's 8 tiles, Count the nine cuts).
        SamuraiGather, SamuraiFlash, SamuraiPetals,
        // The tide serpent · 해일 (at the arena's middle, Size the arena; Dir into the half the wave sweeps).
        SerpentGather, SerpentTsunami, SerpentFoam,
        // The silk mother · 여덟 다리 내려찍기 (at her; 3 tiles, then the legs' 8.5 tiles, Count 8, Dir the first leg's
        // way, then 6). Her thread drop (phase 2) weak.
        SilkLegsGather, SilkLegs, SilkLegsVenom,
        // The vein eater · 갱도 붕괴 (gathering at it over the arena; then where the first rock lands, 4 tiles).
        VeinCaveGather, VeinCaveIn, VeinCaveRubble,
        // The vein eater · 대지 분쇄 (crouching at it, 3 tiles; then where it lands, 5 tiles). Its burrow (phase 2) weak.
        VeinQuakeGather, VeinQuake, VeinQuakeScar,
        // The void lord · 검은 구멍 (stars round it, 6 tiles; then where the first hole lands, 2.5 tiles).
        VoidGather, VoidCollapse, VoidStardust,
        // The crown wraith · 번개 낙인 (the sky over the arena's middle, Size the arena; then where the first brand lands,
        // 3 tiles).
        WraithGather, WraithBolt, WraithScorch,
        // Kyle the hero · 용사의 일섬 (round him, Dir the stroke's way; then from him end to end; then the mist rolling
        // off it), 마왕성의 마지막 날 (his heart; the clearing's middle as the first stroke falls; the evening breaking up).
        KyleMist, KyleFlash, KyleParted, KyleDusk, KyleSeven, KyleDawn,
        // The marshal of the plague · 역병 깃발 (his feet; the same, then the whole floor), 쥐떼 홍수 (the arena's middle).
        PlagueSpores, PlagueRot, PlagueFlakes, FloodGather, FloodRelease, FloodAfter,
        // The black-winged apostle · 추락의 비 (the court under him as the walls fall; where he lands; what drifts down
        // after), 이름 없는 심판 (the court's middle: the light drawn in; the stroke; the name breaking up).
        ApostleVigil, ApostleFallen, ApostlePlumes, ApostleName, ApostleSentence, ApostleErased,
        // The old demon king (EB5): black fire over a circle, the gesture's fan, a lance along a line, a player's shadow
        // striking, a likeness breaking; 거울 왕관 (his heart; where a lance falls; ash over the hall), 새벽이 오면 (the
        // hall's middle; one wave of night; the morning).
        // What every boss's beats get (Docs/BossRework.md 3, BossFx.Surge.cs): what gathers on the mark (a loop), what
        // stands up as it lands, what smoulders there after, and the light that runs to where it will come again.
        SurgeGather, SurgeBurst, SurgeAsh, SurgeThread,
        // The mad general's company of ghosts (BossFx.MadGeneral.cs).
        GhostSpears, GhostVolley, GhostStamp, GhostShut, GhostCore, GhostPikes, GhostRide,
        // What each of his orders leaves of its own, a sign on the way (a loop), and a spark that runs to the next (Count:
        // GeneralOrder).
        GhostOrder, GhostSign, GhostLeap,
        // Where Kyle's sword went over all of a beat's shape.
        KyleWake,
        DemonFire, DemonSpear, DemonShade, DemonGlass, DemonCrown, DemonLance, DemonAsh, DemonDusk, DemonNight, DemonDawn,
        // His rings, crowned, and the fire of his spiral curling the way it turns.
        DemonTide, DemonCurl,
        // The colossus's finishers (BossFx.RoyalColossus.cs): the hours lit round its chest (a loop), the bell, the face left on
        // the floor. Count 1 stops time: what is lit goes cold.
        ColossusHours, ColossusToll, ColossusStopped,
        // The black knight's broken floor (BossFx.BlackKnight.cs): a split torn open; the dust round flagstones coming up;
        // the hammer's blow running along a split, and the glow drawn back in along one; a standing stone fallen over.
        KnightFault, KnightSlab, KnightRide, KnightDraw, KnightTopple,
        // Where the hammer itself met the floor, its head going round, the floor round it beaten, and grit out of the roof (BossFx.BlackKnight.Blows.cs).
        KnightHammer, KnightReap, KnightPound, KnightShoulder,
        // The silk mother's threads (BossFx.SilkMother.cs): one falling, one swung round, a peg's knot burst, and a lump
        // of the silk run down one; one cell of the web shaken; and the wind of her swinging by on her thread.
        SilkLash, SilkKnot, SilkRush, SilkCell, SilkSwing, SilkCue, SilkShed,
        // The void lord's paired doors (BossFx.VoidLord.cs): into one, out of the other, the two run together, one gone elsewhere.
        VoidSwallow, VoidSpill, VoidRoad, VoidShift, VoidDrink, VoidHoop,
        // His stars on their way and breaking, a side of the floor folded over, a player's own steps, and his finishers: the
        // altar cut out square, thrown open again, and the tiles of it still missing after.
        VoidStar, VoidStarBreak, VoidFold, VoidSteps, VoidMaw, VoidMawOpen, VoidHollow,
        // What tells one of his gestures from the next: a gap opening where a beam is to start, the doors folding him in at one
        // end and out at the other, and three afterimages folded back into his hand.
        VoidGap, VoidPass, VoidReturn,
        // The shrine samurai's hanging cuts (BossFx.ShrineSamurai.cs): the line left in the air, the line opened, and its blossom blown on.
        SamuraiHang, SamuraiOpen, SamuraiGust,
        // The lump of iron a quake of the vein eater's breaks on (BossFx.VeinEater.cs).
        VeinLump,
        // The crown wraith's about its crown (BossFx.CrownWraith.cs).
        CrownClaw, CrownRod, CrownFork, CrownBend, CrownDash, CrownMeet, CrownToe, CrownSeat, CrownClose, CrownHand, CrownDrag,
        // The tide serpent's beats (BossFx.TideSerpent.cs): a front of water, the bed heaved up, a bubble, the jaws.
        SerpentSwell, SerpentHeave, SerpentBubble, SerpentMaw,
        // Its own water for each blow (the review of 2027-01-01): the tail's crescent, the jet, the eddy, the squeeze, water broken
        // from below, the trail of a tide; and before them water gathering, froth, bubbles turning, a shadow under water, the shore
        // drawn back, its voice; its call to the crabs, one coming up, and the thread between.
        SerpentTail, SerpentJet, SerpentEddy, SerpentSqueeze, SerpentBreach, SerpentTrail,
        SerpentPool, SerpentFroth, SerpentWhirl, SerpentUnder, SerpentShore, SerpentVoice, SerpentSummon, SerpentPinch, SerpentThread,
        // The crystal queen's own (BossFx.CrystalQueen.cs): where light will go, a crystal grown, light run and turned and
        // split, a note, splinters down a cut, a geode burst, jaws shut, petals opened.
        QueenGuide, QueenPlant, QueenRay, QueenBend, QueenPrism, QueenTone, QueenHedge, QueenGeode, QueenJaws, QueenPetals, QueenPerch, QueenShatter, QueenGlitter,
        // Her own state: splinters going round over the broken crown, a few knocked off her, and she coming apart (the ring open
        // in the middle) or, Big, out of her cocoon.
        QueenDazed, QueenCrumbs, QueenUndone,
        // Her attacks' own: a note swelling in its crystal, the edge of a mark too wide for the floor's own, a bead of venom
        // passed between two crystals, where two lines meet, her call on wings and the thread it runs down to one that hears.
        QueenCharge, QueenEdge, QueenBead, QueenCross, QueenCall, QueenCallThread, QueenHop,
        // Her prison's: silk tied to a crystal, and a wall gone to splinters.
        QueenKnot, QueenDust,
        // The antlion's beats (BossFx.Antlion.cs): sand running down the slope, coming to rest, a heap of it, the jaws,
        // the floor pushed up over it as it passes beneath, sand flung off its head.
        AntlionRun, AntlionSlump, AntlionHeap, AntlionShears, AntlionHump, AntlionSpray,
        // What each of its blows is made of (BossFx.Antlion.Sands.cs): sand drawn in, jaws that meet, a side caving in, gravel
        // and what it ploughs, a fountain, a length of its path, a short puff, sand running down the hole, courses that rise
        // and that sink, teeth breaking on what they bite, the whole floor pressed in; and before one lands (loops) the groove
        // between two marks, an edge cracking, a stem of grains, the brink of its last pit; its call and one that comes up.
        AntlionPull, AntlionSnap, AntlionCave, AntlionFurrow, AntlionFount, AntlionTrail, AntlionPuff, AntlionSink, AntlionRise, AntlionStrata, AntlionTeeth, AntlionGleam, AntlionImplode,
        AntlionGroove, AntlionCracks, AntlionStem, AntlionBrink, AntlionStirs, AntlionSting, AntlionSplit,
        // What each of the vein eater's blows does to the floor (BossFx.VeinEater.Rocks.cs): his tunnel's two lips, the floor
        // broken up, furrows, a spike, a stone breaking, plates of the roof, rock parting, a beat with ore in it, burnt floor
        // between two; the vein bitten and the ore on its way into him, his call and one that comes up, its rush; the caving
        // gallery's seam and its props; and over his warnings (loops) a stone's shadow, the head of his tunnel, the hole he
        // comes out of, ticks round a big one, what joins a row, the middle of a later one, the top of the vein, his way along the wall.
        VeinBank, VeinUp, VeinRake, VeinSpike, VeinStone, VeinPane, VeinRift, VeinPlate, VeinScorch, VeinBitten, VeinFeed, VeinCall, VeinCome, VeinRush, VeinCleft, VeinTeeth, VeinSplint,
        VeinShade, VeinHead, VeinMaw, VeinTicks, VeinSeam, VeinDot, VeinTop, VeinRoute, VeinWall,
        // The red dragon's (BossFx.RedDragon.cs): its breath, its claws' furrows, fire drawn in (a loop), a stone of its
        // star on its way (a loop), a length of its chain (a loop), the wind off its wings,
        // its heart; a star gone by over the crater, and its star bursting.
        DragonFlame, DragonRake, DragonInhale, DragonStone, DragonChain, DragonGust, DragonPulse, DragonStreak, DragonNova, DragonShower, DragonShowerFell, DragonCore, DragonDrag, DragonCave, DragonCaved, DragonRayComes, DragonRay, DragonPit,
        // And what each of its blows is made of (BossFx.RedDragon.Blows.cs): the floor broken open and where it comes down,
        // its tail's edge and its spines, starlight drawn in, its figure of stars and what gathers from it (a loop), a hole a
        // stone leaves, its heart before it beats (a loop), a mouthful of fire bursting, a ring that goes in or out, short slashes down a crack, a star with its points.
        DragonRift, DragonUpheaval, DragonSweep, DragonSpike, DragonBolt, DragonLinks, DragonGather, DragonCrater, DragonThrob, DragonBlaze, DragonHoop, DragonGash, DragonStarburst,
        // The black hydra's (BossFx.BlackHydra.cs): teeth meeting and their holes, a jet and its groove, a pillar of black
        // water and the pool of one, a neck's scales and the water it shoves, its lake in a fan and in a ring, what falls (a
        // loop), what comes up (a loop), a road of water pulled in (a loop) and gone, necks laid up as a rope (a loop), that
        // brought down and its print, a mouth filling (a loop), a head off and grown again, rain by the
        // pailful, the lake left clear, its froth, and the small signs of what is next (BossFx.BlackHydraSigns.cs).
        HydraFangs, HydraHoles, HydraJet, HydraGouge, HydraColumn, HydraPool, HydraScales, HydraSweep, HydraWhirl, HydraRings, HydraDropping, HydraWell,
        HydraTugging, HydraTug, HydraBraiding, HydraRopeHit, HydraRopeFell, HydraMaw, HydraCut, HydraSprout, HydraPelt, HydraClear, HydraFroth, HydraSign,
    }

    // What one of the bosses' effects is told. Lengths in pixels, angles in degrees.
    struct BossContext
    {
        public float Size;
        public float Width;
        public float Inner;
        public float Dir;
        public float Progress;
        public int Count;
        public int Seed;
        // The heavier of two blows that share an effect.
        public bool Big;
        // A phase 2 finisher's: its phase 3 picture, every piece fainter (Stamps).
        public bool Weak;
        // Without the part of the effect something else already draws there.
        public bool Plain;
        // Goes off right under whoever stands there: all of it behind them.
        public bool Behind;
        public FxRamp Ramp;
        // A colour (0x1RRGGBB) the Plain ramp's pieces take (a monster's own, for its shots' flash).
        public uint Tint;
        // The blow's shape, for an effect laid over any of them (BossFx.Element).
        public HazardForm Form;
        // Which of 48 parts of a ring another ring that lands with it already burns in (BossFx.TitanRing).
        public long Shut;
        // A beat's (BossFx.Surge.cs): what it is made of, and its light's and sparks' ramp.
        public SurgeMotif Motif;
        public FxRamp Glow;
    }

    // The bosses' own effects as functions of time that add pieces to a list, as the skills' (SkillFx) and the
    // monsters' (MonsterFx) are, built of the same layers (FxLayers). The blow's shape itself (the warning's shape
    // burning) and its scar are the shared landing's (WorldView.Hazards.cs); these are what each boss adds over it.
    // Positions are in pixels from the effect's origin, y up. At most Most pieces at once.
    static partial class BossEffects
    {
        // The most pieces one effect may lay at once (Docs/EffectsRework.md 3).
        public const int Most = 72;
        // A finisher's effects may lay more (F1, Docs/BossFinishers.md 3 한도): the screen's cap stays, so other
        // effects give way while one goes off.
        public const int FinisherMost = 160;

        static float U(float t, float from, float to) => SkillFx.U(t, from, to);
        static bool In(float t, float from, float to) => SkillFx.In(t, from, to);
        static float Out(float u) => SkillFx.Out(u);
        static float Rnd(int seed, int i, int salt) => SkillFx.Rnd(seed, i, salt);
        static float Cos(float degrees) => SkillFx.Cos(degrees);
        static float Sin(float degrees) => SkillFx.Sin(degrees);
        static int Even(float size) => Math.Max(2, 2 * (int)Math.Round(size / 2));
        static int Odd(float size) => Even(size) + 1;

        static void Put(List<FxStamp> o, FxShape shape, FxRamp ramp, int size, int frame, float x, float y, float alpha = 1, float angle = 0, bool ground = false) =>
            SkillFx.Put(o, shape, ramp, size, frame, x, y, alpha, angle, ground);

        // The pieces of an effect at t seconds of its life; false once it is over. A loop (ShardDrop) is always true.
        public static bool Stamps(BossFx fx, in BossContext c, float t, List<FxStamp> o)
        {
            int from = o.Count;
            bool on = StampsOf(fx, c, t, o);
            if (c.Behind)
                for (int i = from; i < o.Count; i++)
                {
                    var stamp = o[i];
                    stamp.Behind = !stamp.Ground;
                    o[i] = stamp;
                }
            if (c.Weak)
                for (int i = from; i < o.Count; i++)
                {
                    var stamp = o[i];
                    stamp.Alpha *= WeakAlpha;
                    o[i] = stamp;
                }
            return on;
        }

        // How faint a phase 2 finisher's picture is.
        const float WeakAlpha = 0.6f;

        static bool StampsOf(BossFx fx, in BossContext c, float t, List<FxStamp> o)
        {
            if (t < 0) return true;
            float life;
            switch (fx)
            {
                case BossFx.Beam: life = Beam(c, t, o); break;
                case BossFx.ShardDrop: ShardDrop(c, t, o); return true;
                case BossFx.ShardFall: life = ShardFall(c, t, o); break;
                case BossFx.CrystalRing: life = CrystalRing(c, t, o); break;
                case BossFx.Fangs: life = Fangs(c, t, o); break;
                case BossFx.Column: life = Column(c, t, o); break;
                case BossFx.Spray: life = Spray(c, t, o); break;
                case BossFx.Cinders: life = Cinders(c, t, o); break;
                case BossFx.Blast:
                    if (!c.Plain) life = FxLayers.Blast(o, t, c.Size, c.Ramp, c.Seed, c.Big ? 12 : 8, c.Big ? 4 : 0, true, 1f);
                    else
                    {
                        life = 0.6f;
                        if (t < 0.08f) FxLayers.Light(o, c.Ramp, c.Size * 2.8f, 1, 0, 0, 3);
                        if (t < 0.45f) FxLayers.Light(o, c.Ramp, c.Size * 2.1f, 0.9f * (1 - t / 0.45f));
                        FxLayers.Ball(o, c.Ramp, t, 0, c.Size, c.Seed & 3);
                        FxLayers.Shock(o, c.Ramp, t, 0.03f, c.Size);
                        FxLayers.Embers(o, c.Ramp, 8, t, 0.03f, c.Size * 1.3f, c.Seed);
                    }
                    break;
                case BossFx.Muzzle:
                {
                    int from = o.Count;
                    life = Muzzle(c, t, o);
                    if (c.Tint != 0)
                        for (int i = from; i < o.Count; i++)
                        {
                            if (o[i].Ramp != FxRamp.Plain) continue;
                            var stamp = o[i];
                            stamp.Tint = c.Tint;
                            o[i] = stamp;
                        }
                    break;
                }
                case BossFx.FireBand: life = FireBand(c, t, o); break;
                case BossFx.Cleave: life = Cleave(c, t, o); break;
                case BossFx.FireCall: life = FireCall(c, t, o); break;
                case BossFx.Spears: life = Spears(c, t, o); break;
                case BossFx.Slam: life = Slam(c, t, o); break;
                case BossFx.Sweep: life = Sweep(c, t, o); break;
                case BossFx.Rumble: life = Rumble(c, t, o); break;
                case BossFx.Spike: life = Spike(c, t, o); break;
                case BossFx.SandJet: life = SandJet(c, t, o); break;
                case BossFx.Whirl: life = Whirl(c, t, o); break;
                case BossFx.SandBurst: life = SandBurst(c, t, o); break;
                case BossFx.Wave: life = Wave(c, t, o); break;
                case BossFx.Torrent: life = Torrent(c, t, o); break;
                case BossFx.Maelstrom: life = Maelstrom(c, t, o); break;
                case BossFx.Geyser: life = Geyser(c, t, o); break;
                case BossFx.Magma: life = Magma(c, t, o); break;
                case BossFx.FlameWave: life = FlameWave(c, t, o); break;
                case BossFx.Fissure: life = Fissure(c, t, o); break;
                case BossFx.VoidClaw: life = VoidClaw(c, t, o); break;
                case BossFx.Comet: life = Comet(c, t, o); break;
                case BossFx.Rift: life = Rift(c, t, o); break;
                case BossFx.Singularity: life = Singularity(c, t, o); break;
                case BossFx.Horizon: life = Horizon(c, t, o); break;
                case BossFx.Thunder: life = Thunder(c, t, o); break;
                case BossFx.Lance: life = Lance(c, t, o); break;
                case BossFx.Talons: life = Talons(c, t, o); break;
                case BossFx.ArcRing: life = ArcRing(c, t, o); break;
                case BossFx.Element: life = Element(c, t, o); break;
                case BossFx.TitanGather: TitanGather(c, t, o); return true;
                case BossFx.TitanEruption: life = TitanEruption(c, t, o); break;
                case BossFx.TitanCooling: life = TitanCooling(c, t, o); break;
                default:
                    // The other bosses' finishers; a gathering is a loop (life float.MaxValue).
                    if (!FinishersA(fx, c, t, o, out life) && !FinishersB(fx, c, t, o, out life) && !FinishersC(fx, c, t, o, out life) && !FinishersKyle(fx, c, t, o, out life)
                        && !FinishersPlague(fx, c, t, o, out life) && !FinishersApostle(fx, c, t, o, out life) && !FinishersDemon(fx, c, t, o, out life) && !FinishersColossus(fx, c, t, o, out life) && !FinishersDragon(fx, c, t, o, out life) && !FinishersHydra(fx, c, t, o, out life) && !KnightBreaks(fx, c, t, o, out life) && !SilkBreaks(fx, c, t, o, out life) && !VoidDoorsFx(fx, c, t, o, out life) && !SamuraiCuts(fx, c, t, o, out life) && !VeinOres(fx, c, t, o, out life) && !TitanWorks(fx, c, t, o, out life) && !CrownFx(fx, c, t, o, out life) && !SerpentTides(fx, c, t, o, out life) && !GhostFx(fx, c, t, o, out life) && !QueenWorks(fx, c, t, o, out life) && !AntlionSand(fx, c, t, o, out life) && !WardenWorks(fx, c, t, o, out life) && !Surges(fx, c, t, o, out life)) return false;
                    break;
            }
            return t < life;
        }

        // ---- the crystal queen ----

        // Stretches of beam laid end to end from the origin along dir, the last drawn back so it ends at the length.
        static void BeamBody(List<FxStamp> o, FxRamp m, float length, int thick, int frame, float dir, float alpha = 1, float x = 0, float y = 0)
        {
            float dx = Cos(dir), dy = Sin(dir);
            for (float d = 16; ; d += 32)
            {
                float mid = length < 32 ? length / 2 : Math.Min(d, length - 16);
                Put(o, FxShape.Beam, m, thick, frame, x + dx * mid, y + dy * mid, alpha, dir);
                if (d >= length - 16) break;
            }
        }

        static float Beam(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.45f, line = 0.2f;
            var m = c.Ramp;
            float L = Math.Max(16, c.Size), W = Math.Max(6, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir);
            if (t >= life)
            {
                // A thin line of it stays a moment.
                BeamBody(o, m, L, 1, 0, c.Dir, 1 - (t - life) / line);
                return life + line;
            }
            // Thin, then full, then narrowing.
            float body = t < 0.04f ? 0.35f : t < 0.3f ? 1 : (life - t) / 0.15f;
            BeamBody(o, m, L, Even(W * body), (int)(t * 25) & 3, c.Dir);
            // A flare at either end.
            int flare = Odd(W * 1.5f * body);
            Put(o, FxShape.Lump, m, Even(W * 0.9f * body), (int)(t * 20) & 3, 0, 0);
            Put(o, FxShape.Glint, m, flare, 1, 0, 0);
            Put(o, FxShape.Glint, m, flare, 1, dx * L, dy * L);
            // Splinters of light shed off its sides.
            for (int i = 0; i < 10; i++)
            {
                float p = SkillFx.Frac(t * 2.5f + Rnd(c.Seed, i, 3)), along = Rnd(c.Seed, i, 4) * L + p * 8, side = (i & 1) == 0 ? 1 : -1;
                float off = side * (W / 2 + 2 + p * 10);
                Put(o, FxShape.Shard, m, Even(6 - 4 * p), 0, dx * along - dy * off, dy * along + dx * off, (1 - p) * U(body, 0, 0.5f), c.Dir + side * 65);
            }
            return life + line;
        }

        static void ShardDrop(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), R = c.Size;
            int tall = c.Big ? 32 : 28;
            Put(o, FxShape.Shadow, FxRamp.Smoke, Even(4 + R * 0.9f * p), 0, 0, -1, 0.35f + 0.3f * p, 0, true);
            if (p <= 0.72f) return;
            // The last quarter of the warning it is seen, falling faster and faster.
            float fall = (1 - p) / 0.28f, y = tall / 2f - 2 + fall * fall * 110;
            if (c.Count == 1)
            {
                // A ball of fire, its tail above it.
                Put(o, FxShape.Fireball, c.Ramp, 14, (int)(t * 12) % 3, 0, y, 1, -90);
                FxLayers.Light(o, c.Ramp, R * 1.6f, 0.5f * (1 - fall));
                return;
            }
            if (c.Count == 2)
            {
                // Three burning arrows, a little apart, slanting in.
                for (int i = -1; i <= 1; i++)
                {
                    float ax = i * R * 0.4f + y * 0.25f, ay = y + (i == 0 ? 0 : 9);
                    Put(o, FxShape.Streak, c.Ramp, 16, 1, ax + 3, ay + 13, 0.6f, -104);
                    Put(o, FxShape.Arrow, FxRamp.Dust, 12, 0, ax, ay, 1, -104);
                }
                return;
            }
            Put(o, FxShape.Streak, c.Ramp, 28, 2, 0, y + tall / 2f + 12, 0.6f, -90);
            Put(o, FxShape.Shard, c.Ramp, tall, 2, 0, y, 1, -90);
        }

        static float ShardFall(in BossContext c, float t, List<FxStamp> o)
        {
            const float hold = 0.5f, over = 0.86f;
            var m = c.Ramp;
            float R = c.Size;
            int tall = c.Big ? 32 : 28;
            if (t < 0.08f) FxLayers.Light(o, m, R * 2.8f, 1, 0, 0, 3);
            if (t < 0.45f) FxLayers.Light(o, m, R * 2.2f, 0.8f * (1 - t / 0.45f), 0, 0, 2);
            FxLayers.Shock(o, m, t, 0, R);
            if (t < hold)
            {
                // Splinters spring up round it, leaning out, one after another.
                for (int i = 0; i < 6; i++)
                {
                    float lean = 20 + i * 28, size = (11 + 5 * (i & 1)) * Out(U(t, 0.02f * i, 0.02f * i + 0.08f));
                    if (size < 3) continue;
                    Put(o, FxShape.Shard, m, Even(size), 0, Cos(lean) * (R * 0.5f + size * 0.5f), -2 + Sin(lean) * size * 0.5f, 1, lean);
                }
                Put(o, FxShape.Shard, m, tall, 2, 0, tall / 2f - 2 - 3 * Out(U(t, 0, 0.06f)), 1, -90);
            }
            else if (t < over)
            {
                float p = (t - hold) / (over - hold);
                for (int i = 0; i < 9; i++)
                {
                    float dir = i * 40 + 12;
                    Put(o, FxShape.Shard, m, Even(7 - 4 * p), 0, Cos(dir) * 15 * Out(p), 7 + Sin(dir) * 10 * Out(p) - 13 * p * p, 1 - p * p, dir + 340 * p);
                }
            }
            if (t < 0.06f)
            {
                Put(o, FxShape.Lump, m, Even(R * 1.1f), 0, 0, 0);
                Put(o, FxShape.Glint, m, Odd(R * 2.3f), 1, 0, 0);
            }
            FxLayers.Embers(o, m, 8, t, 0, R * 1.1f, c.Seed);
            return over;
        }

        static float CrystalRing(in BossContext c, float t, List<FxStamp> o)
        {
            var m = c.Ramp;
            float stand = c.Inner > 0 ? c.Inner : c.Size;
            int count = Math.Clamp((int)(stand / 4.5f), 8, 18);
            float lit = Math.Min(96, c.Size * 2);
            if (t < 0.08f) FxLayers.Light(o, m, lit * 1.2f, 0.9f, 0, 0, 3);
            if (t < 0.4f) FxLayers.Light(o, m, lit, 0.7f * (1 - t / 0.4f), 0, 0, 2);
            SkillFx.Crystals(o, m, count, t, 0, 0.3f, 0.62f, stand, c.Big ? 18 : 14, c.Seed);
            // The wave on the floor (a ring too large for one picture is the shared landing's wave).
            if (c.Size <= 80) FxLayers.Shock(o, m, t, 0, c.Size, 0, 0, 0.32f, true);
            // Chips thrown out from where they stand.
            for (int i = 0; i < 8; i++)
            {
                float p = t / 0.4f, dir = (i + Rnd(c.Seed, i, 5)) * 45;
                if (p >= 1) break;
                Put(o, FxShape.Ember, m, 2 + (int)Math.Round(4 * (1 - p)), p < 0.5f ? 0 : 1, Cos(dir) * (stand + 14 * Out(p)), Sin(dir) * (stand + 14 * Out(p)) * 0.9f, Math.Min(1, 2 - 2 * p), dir);
            }
            return 0.62f;
        }

        static float Fangs(in BossContext c, float t, List<FxStamp> o)
        {
            var m = c.Ramp;
            float far = c.Size * 0.55f, bx = Cos(c.Dir) * far, by = Sin(c.Dir) * far;
            if (t < 0.1f)
            {
                Put(o, FxShape.Glint, m, Odd(c.Size * 0.5f), 2, bx, by);
                FxLayers.Light(o, m, c.Size * 1.6f, 0.9f, bx, by, 3);
            }
            // Two fangs' cuts closing from either side.
            if (t < 0.16f)
            {
                float open = 30 * (1 - Out(U(t, 0, 0.08f)));
                for (int side = -1; side <= 1; side += 2)
                    Put(o, FxShape.Shard, m, Even(c.Size * 0.42f), 1, bx + Cos(c.Dir + side * 90) * (4 + open * 0.3f), by + Sin(c.Dir + side * 90) * (4 + open * 0.3f), 1 - t / 0.16f, c.Dir + side * (150 - open));
            }
            for (int i = 0; i < 7; i++)
            {
                float own = 0.3f + 0.12f * Rnd(c.Seed, i, 6), p = t / own;
                if (p >= 1) continue;
                float dir = c.Dir + (i - 3) * 14, go = c.Size * 0.5f * Out(p);
                Put(o, FxShape.Shard, m, Even(8 - 5 * p), 0, bx + Cos(dir) * go, by + Sin(dir) * go + 6 * p * (1 - p), 1 - p * p, dir + 300 * p * ((i & 1) == 0 ? 1 : -1));
            }
            FxLayers.Embers(o, m, 8, t, 0, c.Size * 0.5f, c.Seed, bx, by, 100, c.Dir);
            return 0.46f;
        }

        static float Column(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f, line = 0.2f;
            var m = c.Ramp;
            float R = c.Size;
            if (t >= life)
            {
                BeamBody(o, m, 96, 1, 0, 90, 1 - (t - life) / line);
                return life + line;
            }
            float body = t < 0.04f ? 0.4f : t < 0.32f ? 1 : (life - t) / 0.18f;
            if (t < 0.08f) FxLayers.Light(o, m, R * 3, 1, 0, 0, 3);
            FxLayers.Light(o, m, R * 2.4f, 0.85f * body, 0, 0, 2);
            // The floor it comes down on: two rings running out.
            FxLayers.Shock(o, m, t, 0, R, 0, 0, 0.3f, true);
            FxLayers.Shock(o, m, t, 0.14f, R * 0.7f, 0, 0, 0.3f, true);
            BeamBody(o, m, 96, Even(R * 1.1f * body), (int)(t * 25) & 3, 90);
            Put(o, FxShape.Lump, m, Even(R * 1.3f * body), (int)(t * 20) & 3, 0, 1);
            if (t < 0.1f) Put(o, FxShape.Glint, m, Odd(R * 2.2f), 1, 0, 0);
            // Motes carried up its sides.
            for (int i = 0; i < 10; i++)
            {
                float p = SkillFx.Frac(t * 2.2f + Rnd(c.Seed, i, 7)), side = (i & 1) == 0 ? 1 : -1;
                Put(o, FxShape.Shard, m, Even(6 - 3 * p), 0, side * (R * 0.55f + 3 + 5 * Rnd(c.Seed, i, 8)), 4 + p * 70, (1 - p) * U(body, 0, 0.5f), 90);
            }
            return life + line;
        }

        static float Spray(in BossContext c, float t, List<FxStamp> o)
        {
            var m = c.Ramp;
            int count = Math.Clamp(c.Count, 1, 16);
            float cone = c.Width <= 0 ? 360 : c.Width;
            for (int i = 0; i < count; i++)
            {
                float own = 0.34f + 0.2f * Rnd(c.Seed, i, 9), p = t / own;
                if (p >= 1) continue;
                float dir = c.Dir + ((i + Rnd(c.Seed, i, 10)) / count - 0.5f) * cone, go = c.Size * (0.25f + 0.75f * Out(p));
                Put(o, FxShape.Shard, m, Even(7 - 4 * p), i & 1, Cos(dir) * go, Sin(dir) * go * 0.9f + 10 * p * (1 - p), 1 - p * p, dir + 260 * p * ((i & 1) == 0 ? 1 : -1));
            }
            FxLayers.Embers(o, m, Math.Min(10, count + 2), t, 0, c.Size * 0.8f, c.Seed + 3, 0, 0, cone, c.Dir);
            return 0.56f;
        }

        // ---- shared by the bosses ----

        public const float MuzzleSeconds = 0.24f;

        // Shots let fly: brightest in its first two frames, gone in a quarter of a second, so it never hides the
        // shots it sends off.
        static float Muzzle(in BossContext c, float t, List<FxStamp> o)
        {
            var m = c.Ramp;
            bool round = c.Width >= 300;
            int count = Math.Max(1, c.Count), shown = Math.Min(count, round ? 8 : 5);
            float far = Math.Max(4, c.Size);
            FxLayers.Light(o, m, round ? far * 2.2f + 24 : 34, 0.8f * (1 - t / 0.16f), round ? 0 : Cos(c.Dir) * far, round ? 0 : Sin(c.Dir) * far);
            // Where they left: a ring opening fast (round the shooter, when they go all ways).
            if (round) FxLayers.Shock(o, m, t, 0, far + 8, life: 0.22f);
            else FxLayers.Shock(o, m, t, 0, 9 + Math.Min(6, count), Cos(c.Dir) * far, Sin(c.Dir) * far, 0.2f);
            for (int i = 0; i < shown; i++)
            {
                float a = round ? c.Dir + i * 360f / shown : shown == 1 ? c.Dir : c.Dir + (i / (float)(shown - 1) - 0.5f) * c.Width;
                float x = Cos(a) * far, y = Sin(a) * far;
                if (t < 0.07f) Put(o, FxShape.Glint, m == FxRamp.Plain ? FxRamp.Plain : FxRamp.Steel, t < 0.035f ? 11 : 9, 2, x, y);
                FxLayers.Embers(o, m, round ? 1 : 2, t, 0, 13, c.Seed + i * 7, x, y, 50, a, 0.16f);
            }
            return MuzzleSeconds;
        }

        static float Cinders(in BossContext c, float t, List<FxStamp> o)
        {
            var m = c.Ramp;
            int count = Math.Clamp(c.Count, 1, 8);
            float reach = c.Size <= 0 ? 14 : c.Size;
            for (int i = 0; i < count; i++)
            {
                float own = 0.3f + 0.2f * Rnd(c.Seed, i, 11), p = t / own;
                if (p >= 1) continue;
                float dir = c.Dir + (Rnd(c.Seed, i, 12) - 0.5f) * (c.Width <= 0 ? 70 : c.Width), go = reach * (0.2f + 0.8f * Out(p)) * (0.6f + 0.4f * Rnd(c.Seed, i, 13));
                float x = Cos(dir) * go + (Rnd(c.Seed, i, 14) - 0.5f) * 5, y = Sin(dir) * go + (Rnd(c.Seed, i, 15) - 0.5f) * 5;
                switch (m)
                {
                    case FxRamp.Crystal:
                    case FxRamp.Cold:
                        Put(o, FxShape.Shard, m, Even(6 - 3 * p), 0, x, y, 1 - p * p, dir + 240 * p);
                        break;
                    case FxRamp.Dust:
                    case FxRamp.Smoke:
                        // Stones go up and come down.
                        Put(o, FxShape.Chunk, m, 3 + (i & 1), 4 + (i & 3), x, y + 9 * p * (1 - p) * 4 * 0.5f, 1 - p * p * p);
                        break;
                    case FxRamp.Sand:
                        Put(o, FxShape.Grains, m, 8 + 2 * (i & 1), (int)(t * 12) + i, x, y + 6 * p * (1 - p), 1 - p * p, dir);
                        break;
                    case FxRamp.Spirit:
                        Put(o, FxShape.Wisp, m, 3 + (i & 1), (int)(t * 10) + i, x, y, 1 - p, dir);
                        break;
                    case FxRamp.Danger:
                        // A lump of red mist lifting off, thinning as it swells (a boss's last phase).
                        Put(o, FxShape.Smoke, m, Even(5 + 5 * p), Math.Min(3, (int)(p * 4)), x, y + 5 * p, 0.55f * (1 - p));
                        break;
                    default:
                        Put(o, FxShape.Ember, m, 2 + (int)Math.Round(4 * (1 - p)), p < 0.5f ? 0 : 1, x, y, Math.Min(1, 2 - 2 * p), dir);
                        break;
                }
            }
            return 0.5f;
        }

        // ---- the mad general ----

        static float FireBand(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            var m = c.Ramp;
            float inner = c.Inner, outer = c.Size, band = outer - inner, mid = (inner + outer) / 2;
            float left = U(life - 0.1f - t, 0, 0.35f);
            int rows = band > 44 ? 3 : 2;
            float lit = Math.Min(110, outer * 1.5f);
            if (t < 0.08f) FxLayers.Light(o, m, lit * 1.2f, 1, 0, 0, 3);
            FxLayers.Light(o, m, lit, 0.8f * left, 0, 0, 1);
            // Soot under the fire, a patch here and there round the band.
            int soot = Math.Clamp((int)(mid / 9), 5, 8);
            for (int i = 0; i < soot; i++)
            {
                float dir = c.Dir + (i + 0.5f) * 360f / soot;
                Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(Math.Min(24, band * 0.7f)), 4 + (i & 3), Cos(dir) * mid, Sin(dir) * mid, 0.6f * U(life - t, 0, 0.25f) * U(t, 0, 0.1f), 0, true);
            }
            // The band's own edges, crisp for a moment.
            if (t < 0.3f && outer <= 80)
            {
                Put(o, FxShape.Edge, m, SkillFxArt.Even(2 * outer), 1, 0, 0, 1 - t / 0.3f, 0, true);
                Put(o, FxShape.Edge, m, SkillFxArt.Even(2 * inner), 1, 0, 0, 1 - t / 0.3f, 0, true);
            }
            for (int row = 0; row < rows; row++)
            {
                float far = rows == 2 ? (row == 0 ? inner + 6 : outer - 6) : row == 0 ? inner + 6 : row == 1 ? mid : outer - 6;
                int n = Math.Clamp((int)(2 * Math.PI * far / 20), 6, 16);
                for (int i = 0; i < n; i++)
                {
                    // The fire runs round both ways from where it was lit.
                    float turn = (i + 0.5f * (row & 1)) / n, dir = c.Dir + turn * 360;
                    float own = t - row * 0.04f - 0.2f * Math.Min(turn, 1 - turn);
                    if (own < 0) continue;
                    float leap = own < 0.18f ? 1 + Sin(own / 0.18f * 180) : 1;
                    int size = Even((9 + 5 * Rnd(c.Seed, i + row * 20, 16)) * leap * left);
                    if (size < 4) continue;
                    Put(o, FxShape.Flame, m, size, (int)(t * 14) + i + row, Cos(dir) * far, Sin(dir) * far + size / 2f - 2);
                }
            }
            // Sparks carried up off it.
            for (int i = 0; i < 12; i++)
            {
                float p = SkillFx.Frac(t * 1.3f + Rnd(c.Seed, i, 17)), dir = c.Dir + i * 30;
                Put(o, FxShape.Ember, m, 3, p < 0.5f ? 0 : 1, Cos(dir) * mid + Sin(p * 400 + i * 50) * 3, Sin(dir) * mid + 4 + p * 22, left * (1 - p), 90);
            }
            return life;
        }

        static float Cleave(in BossContext c, float t, List<FxStamp> o)
        {
            const float sweep = 0.1f;
            var m = c.Ramp;
            float R = c.Size, wide = Math.Clamp(c.Width, 20, 300), half = wide / 2;
            float swept = U(t, 0, sweep), left = U(0.7f - t, 0, 0.3f);
            float mx = Cos(c.Dir) * R * 0.6f, my = Sin(c.Dir) * R * 0.6f;
            if (t < 0.06f) FxLayers.Light(o, m, R * 2, 1, mx, my, 3);
            if (t < 0.4f) FxLayers.Light(o, m, R * 1.7f, 0.8f * (1 - t / 0.4f), mx, my, 1);
            // Soot along the blade's track (Plain: the blade's smear alone, over a blow that burns its own way).
            for (int i = 0; i < 5 && !c.Plain; i++)
            {
                float dir = c.Dir - half + wide * (i + 0.5f) / 5;
                if ((i + 0.5f) / 5 > swept) continue;
                Put(o, FxShape.Scorch, FxRamp.Smoke, 12, 4 + (i & 3), Cos(dir) * R * 0.8f, Sin(dir) * R * 0.8f, 0.6f * left, 0, true);
            }
            if (t < 0.26f)
            {
                // The smear's head runs across the wedge in a tenth of a second and its tail follows.
                float fade = t < 0.12f ? 1 : (0.26f - t) / 0.14f;
                int span = 10 * Math.Max(2, (int)Math.Round(wide * (0.25f + 0.75f * swept) / 10));
                float head = c.Dir - half + wide * swept;
                Put(o, FxShape.Smear, m, SkillFxArt.Even(R * 0.62f), span, 0, 0, fade * 0.8f, head - span / 2f);
                Put(o, FxShape.Smear, m, SkillFxArt.Even(R * 0.82f), span, 0, 0, fade * 0.9f, head - span / 2f);
                Put(o, FxShape.Smear, c.Big ? FxRamp.Steel : m, SkillFxArt.Even(R), span, 0, 0, fade, head - span / 2f);
            }
            for (int i = 0; i < 9 && !c.Plain; i++)
            {
                float turn = (i + 0.5f) / 9, dir = c.Dir - half + wide * turn, own = t - sweep * turn;
                if (own < 0) continue;
                float fx = Cos(dir) * R * 0.88f, fy = Sin(dir) * R * 0.88f;
                int tall = Even(12 * U(0.5f - own, 0, 0.3f));
                if (tall >= 4) Put(o, FxShape.Flame, m, tall, (int)(t * 14) + i, fx, fy + tall / 2f - 2);
                if ((i & 1) == 1)
                {
                    tall = Even(9 * U(0.4f - own, 0, 0.3f));
                    if (tall >= 4) Put(o, FxShape.Flame, m, tall, (int)(t * 14) + i + 9, Cos(dir) * R * 0.5f, Sin(dir) * R * 0.5f + tall / 2f - 2);
                }
                float p = own / 0.35f;
                if (p < 1) Put(o, FxShape.Ember, c.Big ? FxRamp.Gold : m, 2 + (int)Math.Round(4 * (1 - p)), p < 0.5f ? 0 : 1, fx + Cos(dir) * 18 * Out(p), fy + Sin(dir) * 18 * Out(p), 1 - p, dir);
            }
            return 0.7f;
        }

        static float FireCall(in BossContext c, float t, List<FxStamp> o)
        {
            float R = c.Size;
            float life = FxLayers.Blast(o, t, R, c.Ramp, c.Seed, 10, 0, true, 1.0f);
            SkillFx.Flames(o, 4, t, 0.25f, 1.0f, R, c.Seed);
            if (c.Count == 2 && t < 0.5f)
            {
                // The volley's shafts, broken and thrown.
                for (int i = 0; i < 3; i++)
                {
                    float p = t / 0.5f, dir = 40 + i * 50;
                    Put(o, FxShape.Arrow, FxRamp.Dust, 9, 0, Cos(dir) * R * 0.7f * Out(p), 4 + Sin(dir) * R * 0.5f * Out(p) + 30 * p * (1 - p), 1 - p * p, dir + 500 * p);
                }
            }
            return life;
        }

        static float Spears(in BossContext c, float t, List<FxStamp> o)
        {
            var m = c.Ramp;
            float L = c.Size, dx = Cos(c.Dir), dy = Sin(c.Dir);
            int count = Math.Clamp((int)(L / 18), 4, 16);
            for (int i = 0; i < count; i++)
            {
                // From the middle outward, each a moment after the one inside it, leaning a little by turns.
                float along = (i + 0.5f) / count, born = 0.25f * Math.Abs(along - 0.5f), own = t - born;
                if (own < 0 || own >= 0.5f) continue;
                float lean = 90 + ((i & 1) == 0 ? -9 : 9), bx = dx * L * along, by = dy * L * along;
                int tall = 26 + 4 * (i % 3);
                float up = tall * (Out(U(own, 0, 0.07f)) - 0.5f);
                if (own < 0.3f) Put(o, FxShape.Spear, m, tall, 0, bx + Cos(lean) * up, by + Sin(lean) * up, own < 0.22f ? 1 : (0.3f - own) / 0.08f, lean);
                // Its afterimage lifts off it and thins.
                if (own > 0.1f) Put(o, FxShape.Spear, m, tall, 1, bx + Cos(lean) * (up + 5 + 14 * (own - 0.1f)), by + Sin(lean) * (up + 5 + 14 * (own - 0.1f)), 0.7f * (0.5f - own) / 0.4f, lean);
                if (own < 0.08f) Put(o, FxShape.Glint, m, 7, 0, bx, by);
            }
            FxLayers.Embers(o, m, 8, t, 0, 20, c.Seed, dx * L / 2, dy * L / 2);
            return 0.25f * 0.5f + 0.5f;
        }

        // ---- the bosses of stone ----

        // A piece in the air but under the warnings on the floor: dust never hides a warning.
        static void PutLow(List<FxStamp> o, FxShape shape, FxRamp ramp, int size, int frame, float x, float y, float alpha)
        {
            if (alpha <= 0.03f || size <= 0) return;
            o.Add(new FxStamp { Shape = shape, Ramp = ramp, Size = size, Frame = frame, X = x, Y = y, Alpha = Math.Min(1, alpha), Low = true });
        }

        // Puffs of dust rolling out from a circle of radius at (or, over a wedge, from its arc), thinning as they go.
        static void Dust(List<FxStamp> o, FxRamp m, int count, float t, float from, float at, float roll, int seed, float dir = 0, float wide = 360, float life = 0.6f, float stagger = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float turn = (i + 0.5f) / count, p = (t - from - stagger * turn - 0.03f * Rnd(seed, i, 21)) / life;
                if (p < 0 || p >= 1) continue;
                float angle = dir + (turn - 0.5f) * wide + (wide >= 360 ? 180 : 0) + 12 * (Rnd(seed, i, 22) - 0.5f), far = at + roll * Out(p);
                PutLow(o, FxShape.Smoke, m, Even(9 + 7 * p + 3 * Rnd(seed, i, 23)), Math.Min(3, (int)(p * 4)), Cos(angle) * far, Sin(angle) * far * 0.92f + 3 * p, 0.85f * (1 - p));
            }
        }

        static float Slam(in BossContext c, float t, List<FxStamp> o)
        {
            var m = c.Ramp;
            float R = c.Size;
            if (!c.Plain) FxLayers.Splits(o, FxRamp.Smoke, c.Big ? 9 : 6, t, 0, 1.1f, R * 0.95f, c.Seed);
            if (R * 2.2f <= 160) FxLayers.Shock(o, m, t, 0, R * 1.1f, 0, 0, 0.32f, true);
            // The cloud where it struck, swelling and thinning, and dust rolling away all round.
            if (In(t, 0.03f, 0.4f))
            {
                float u = U(t, 0.03f, 0.4f);
                PutLow(o, FxShape.Lump, m, Even(R * (0.9f + 0.7f * Out(u))), 4 * (u < 0.4f ? 1 : 2) + ((int)(t * 12) & 3), 0, 2 + 5 * u, 0.8f * (1 - u));
            }
            Dust(o, m, c.Big ? 10 : 8, t, 0.02f, R * 0.6f, R * 0.5f + 6, c.Seed);
            if (t < 0.05f) Put(o, FxShape.Lump, m, Even(R * 0.9f), (int)(t * 40) & 3, 0, 0);
            FxLayers.Rubble(o, m == FxRamp.Sand ? FxRamp.Sand : FxRamp.Dust, c.Count > 0 ? c.Count : c.Big ? 8 : 6, t, 0.02f, R * 0.9f, c.Seed + 1);
            return c.Plain ? 0.8f : 1.1f;
        }

        static float Sweep(in BossContext c, float t, List<FxStamp> o)
        {
            const float sweep = 0.12f;
            var m = c.Ramp;
            float R = c.Size, wide = Math.Clamp(c.Width, 20, 300), half = wide / 2, swept = U(t, 0, sweep);
            if (t < 0.28f)
            {
                float fade = t < 0.14f ? 1 : (0.28f - t) / 0.14f;
                int span = 10 * Math.Max(2, (int)Math.Round(wide * (0.25f + 0.75f * swept) / 10));
                float head = c.Dir - half + wide * swept;
                Put(o, FxShape.Smear, m, SkillFxArt.Even(R * 0.78f), span, 0, 0, fade * 0.7f, head - span / 2f);
                Put(o, FxShape.Smear, m, SkillFxArt.Even(R), span, 0, 0, fade, head - span / 2f);
            }
            // Dust off the arc as the arm passes, and stones flung on past it.
            Dust(o, m, 7, t, 0, R * 0.85f, 14, c.Seed, c.Dir, wide, 0.55f, sweep);
            for (int i = 0; i < 6; i++)
            {
                float turn = (i + 0.5f) / 6, p = (t - sweep * turn) / (0.4f + 0.15f * Rnd(c.Seed, i, 24));
                if (p < 0 || p >= 1) continue;
                float dir = c.Dir - half + wide * turn, far = R * (0.85f + 0.5f * Out(p));
                Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i & 1), 4 + (i & 3), Cos(dir) * far, Sin(dir) * far + 28 * p * (1 - p), 1 - p * p * p);
            }
            return 0.72f;
        }

        static float Rumble(in BossContext c, float t, List<FxStamp> o)
        {
            var m = c.Ramp;
            float inner = c.Inner, outer = c.Size, mid = (inner + outer) / 2;
            int count = Math.Clamp((int)(mid / 5), 8, 14);
            Dust(o, m, count, t, 0, mid - 4, (outer - inner) * 0.4f + 6, c.Seed, 0, 360, 0.65f);
            // Stones thrown up all round the band.
            for (int i = 0; i < count; i++)
            {
                float own = 0.45f + 0.2f * Rnd(c.Seed, i, 25), p = (t - 0.02f) / own;
                if (p < 0 || p >= 1) continue;
                float dir = (i + 0.5f * Rnd(c.Seed, i, 26)) * 360f / count + 13, far = mid + (outer - mid) * 0.6f * p;
                float x = Cos(dir) * far, y = Sin(dir) * far * 0.95f;
                if (m == FxRamp.Sand)
                {
                    // Sand is thrown out along the floor in streaks, not up in stones.
                    Put(o, FxShape.Grains, m, 12 + 4 * (i & 1), (int)(t * 12) + i, x, y + 5 * p * (1 - p) * 4, 1 - p * p, dir);
                    continue;
                }
                Put(o, FxShape.Shadow, FxRamp.Smoke, 4, 0, x, y - 1, 0.7f, 0, true);
                Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i & 1), 4 + (i & 3), x, y + 4 * (9 + 8 * Rnd(c.Seed, i, 27)) * p * (1 - p));
            }
            return 0.75f;
        }

        static float Spike(in BossContext c, float t, List<FxStamp> o)
        {
            const float hold = 0.34f, over = 0.7f;
            var m = c.Ramp;
            float R = c.Size;
            FxLayers.Splits(o, FxRamp.Smoke, 4, t, 0, 1.0f, R * 0.9f, c.Seed);
            Dust(o, m, 5, t, 0.02f, R * 0.35f, R * 0.5f + 4, c.Seed, 0, 360, 0.5f);
            int tall = Even(Math.Clamp(R * 1.1f, 14, 30));
            if (t < hold)
            {
                // Up through the floor in a moment, a smaller one either side.
                float up = Out(U(t, 0, 0.07f));
                for (int side = -1; side <= 1; side++)
                {
                    int size = Even(tall * (side == 0 ? 1 : 0.6f) * up);
                    if (size < 4) continue;
                    Put(o, FxShape.Shard, FxRamp.Dust, size, 2, side * R * 0.38f + Cos(90 + side * 14) * size * 0.4f, -2 + size * 0.45f, 1, 90 - side * 14);
                }
            }
            else if (t < over)
            {
                float p = (t - hold) / (over - hold);
                for (int i = 0; i < 6; i++)
                {
                    float dir = 20 + i * 28;
                    Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i & 1), 4 + (i & 3), Cos(dir) * R * 0.7f * Out(p), tall * 0.5f * (1 - p) + Sin(dir) * 8 * Out(p) - 10 * p * p, 1 - p * p);
                }
            }
            return 1.0f;
        }

        // ---- the antlion ----

        static float SandJet(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f;
            var m = c.Ramp;
            float L = Math.Max(24, c.Size), W = Math.Max(8, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir), left = U(life - t, 0, 0.25f);
            int each = Math.Clamp((int)(L / 40), 2, 5);
            // Three streams side by side, each a run of streaks driven down the line.
            for (int lane = -1; lane <= 1; lane++)
            {
                for (int k = 0; k < each; k++)
                {
                    float p = SkillFx.Frac(t * 2.6f + (k + 0.37f * (lane + 1)) / each), along = 12 + p * (L - 24), off = lane * W * 0.3f + 2 * Sin(p * 720 + k * 90);
                    Put(o, FxShape.Grains, m, lane == 0 ? 32 : 24, (int)(t * 14) + k + lane, dx * along - dy * off, dy * along + dx * off, left * Math.Min(1, 4 * p) * Math.Min(1, 4 - 4 * p), c.Dir);
                }
            }
            // Grains thrown off its sides, and dust where it runs out.
            for (int i = 0; i < 8; i++)
            {
                float p = SkillFx.Frac(t * 2.2f + Rnd(c.Seed, i, 28)), along = Rnd(c.Seed, i, 29) * L, side = (i & 1) == 0 ? 1 : -1, off = side * (W / 2 + 10 * p);
                Put(o, FxShape.Grains, m, 8, i, dx * along - dy * off, dy * along + dx * off + 5 * p * (1 - p), left * (1 - p), c.Dir + side * 50);
            }
            Dust(o, m, 4, t, 0.05f, 4, 12, c.Seed, c.Dir, 140, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                float p = (t - 0.08f - 0.05f * i) / 0.45f;
                if (p < 0 || p >= 1) continue;
                float turn = c.Dir + (i - 1) * 40;
                PutLow(o, FxShape.Smoke, m, Even(10 + 6 * p), Math.Min(3, (int)(p * 4)), dx * L + Cos(turn) * 14 * Out(p), dy * L + Sin(turn) * 14 * Out(p), 0.8f * (1 - p));
            }
            return life;
        }

        static float Whirl(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f;
            var m = c.Ramp;
            float R = c.Size, left = U(life - t, 0, 0.3f), u = t / life;
            // The hole in the middle and the rings closing on it.
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * (0.5f + 0.4f * Out(U(t, 0, 0.2f)))), 4 + (c.Seed & 3), 0, 0, 0.75f * left, 0, true);
            int turn = (int)(t * 12);
            Put(o, FxShape.Broken, m, SkillFxArt.Even(2 * R * (1 - 0.35f * u)), SkillFxArt.BrokenFrame(2, 5, turn), 0, 0, 0.9f * left, 0, true);
            Put(o, FxShape.Broken, m, SkillFxArt.Even(2 * R * (0.62f - 0.3f * u)), SkillFxArt.BrokenFrame(1, 4, turn + 3), 0, 0, 0.8f * left, 0, true);
            // Grains running round and in, faster as they near the middle.
            int grains = c.Big ? 16 : 12;
            for (int i = 0; i < grains; i++)
            {
                float p = SkillFx.Frac(t * 1.5f + (i * 7 % grains) / (float)grains), far = R * (1 - 0.82f * p), angle = i * 360f / grains + 380 * p * p + 60 * t;
                Put(o, FxShape.Grains, m, 10 + 4 * (i & 1), (int)(t * 14) + i, Cos(angle) * far, Sin(angle) * far * 0.9f, left * Math.Min(1, 5 * p) * (1 - 0.5f * p), angle + 112);
            }
            Dust(o, m, 6, t, 0.02f, R * 0.85f, 10, c.Seed, 0, 360, 0.5f);
            if (c.Big)
            {
                // The storm's front crashing down: sand thrown up off it as well.
                for (int i = 0; i < 8; i++)
                {
                    float p = t / (0.4f + 0.15f * Rnd(c.Seed, i, 30));
                    if (p >= 1) continue;
                    float dir = 30 + i * 17;
                    Put(o, FxShape.Grains, m, 12, i, Cos(dir) * R * 0.9f * Out(p), 4 + Sin(dir) * 34 * Out(p) - 26 * p * p, 1 - p * p, dir);
                }
            }
            return life;
        }

        static float SandBurst(in BossContext c, float t, List<FxStamp> o)
        {
            var m = c.Ramp;
            float R = c.Size;
            bool thrown = c.Width > 0;
            int count = thrown ? 9 : 8;
            for (int i = 0; i < count; i++)
            {
                float own = 0.38f + 0.16f * Rnd(c.Seed, i, 31), p = t / own;
                if (p >= 1) continue;
                float turn = (i + 0.5f) / count - 0.5f;
                if (thrown)
                {
                    float dir = c.Dir + turn * c.Width, far = R * (0.5f + 0.6f * Out(p));
                    Put(o, FxShape.Grains, m, 12 + 4 * (i & 1), (int)(t * 14) + i, Cos(dir) * far, Sin(dir) * far + 22 * p * (1 - p), 1 - p * p, dir);
                }
                else
                {
                    float dir = 90 + turn * 130;
                    Put(o, FxShape.Grains, m, 12 + 4 * (i & 1), (int)(t * 14) + i, Cos(dir) * R * 0.9f * Out(p), 3 + Sin(dir) * (26 + 10 * Rnd(c.Seed, i, 32)) * Out(p) - 24 * p * p, 1 - p * p, p < 0.55f ? dir : -dir);
                }
            }
            if (thrown) Dust(o, m, 5, t, 0.02f, R * 0.75f, 12, c.Seed, c.Dir, c.Width, 0.5f);
            else Dust(o, m, 5, t, 0.02f, R * 0.4f, R * 0.5f + 4, c.Seed, 0, 360, 0.5f);
            if (!thrown && R * 2.2f <= 160) FxLayers.Shock(o, m, t, 0, R, 0, 0, 0.3f, true);
            return 0.56f;
        }

        // ---- the tide serpent ----

        // A lump of water in shade (0 core to 4 darkest), wavering with the time.
        static void Water(List<FxStamp> o, float size, int shade, float t, int i, float x, float y, float alpha = 1, bool low = false)
        {
            int frame = 4 * shade + (((int)(t * 14) + i) & 3);
            if (low) PutLow(o, FxShape.Lump, FxRamp.Cold, Even(size), frame, x, y, alpha);
            else Put(o, FxShape.Lump, FxRamp.Cold, Even(size), frame, x, y, alpha);
        }

        static float Wave(in BossContext c, float t, List<FxStamp> o)
        {
            const float sweep = 0.14f;
            float R = c.Size, wide = Math.Clamp(c.Width, 20, 300), half = wide / 2, swept = U(t, 0, sweep);
            if (t < 0.3f)
            {
                // The wall of water: a pale crest over a deep body, swept across the wedge.
                float fade = t < 0.16f ? 1 : (0.3f - t) / 0.14f;
                int span = 10 * Math.Max(2, (int)Math.Round(wide * (0.25f + 0.75f * swept) / 10));
                float head = c.Dir - half + wide * swept;
                Put(o, FxShape.Smear, FxRamp.Cold, SkillFxArt.Even(R * 0.72f), span, 0, 0, fade * 0.8f, head - span / 2f);
                Put(o, FxShape.Smear, FxRamp.Mist, SkillFxArt.Even(R), span, 0, 0, fade, head - span / 2f);
            }
            // Foam left lying along the arc where the wave passed, thinning.
            for (int i = 0; i < 9; i++)
            {
                float turn = (i + 0.5f) / 9, p = (t - sweep * turn) / 0.55f;
                if (p < 0 || p >= 1) continue;
                float dir = c.Dir - half + wide * turn, far = R * (0.88f + 0.08f * Rnd(c.Seed, i, 41));
                Water(o, 6 + 3 * (i & 1), 1 + (i & 1), t, i, Cos(dir) * far, Sin(dir) * far * 0.95f, 0.9f * (1 - p), true);
            }
            // Drops flung on past it, arcing down.
            for (int i = 0; i < 8; i++)
            {
                float turn = (i + 0.5f) / 8, p = (t - sweep * turn) / (0.38f + 0.14f * Rnd(c.Seed, i, 42));
                if (p < 0 || p >= 1) continue;
                float dir = c.Dir - half + wide * turn, far = R * (0.9f + 0.45f * Out(p));
                Put(o, FxShape.Ember, FxRamp.Cold, 3 + (i & 1), 0, Cos(dir) * far, Sin(dir) * far + 24 * p * (1 - p), 1 - p * p, dir);
            }
            return 0.75f;
        }

        static float Torrent(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.62f;
            float L = Math.Max(24, c.Size), W = Math.Max(8, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir), left = U(life - t, 0, 0.25f);
            int each = Math.Clamp((int)(L / 36), 2, 6);
            // Three streams side by side, lumps of water running down them, the middle the fullest.
            for (int lane = -1; lane <= 1; lane++)
            {
                for (int k = 0; k < each; k++)
                {
                    float p = SkillFx.Frac(t * 2.4f + (k + 0.33f * (lane + 1)) / each), along = 8 + p * (L - 16), off = lane * W * 0.28f + 2 * Sin(p * 540 + k * 80);
                    float a = left * Math.Min(1, 4 * p) * Math.Min(1, 4 - 4 * p);
                    Water(o, lane == 0 ? 12 : 9, lane == 0 ? 0 : 1, t, k + lane + 1, dx * along - dy * off, dy * along + dx * off, a);
                }
            }
            // Spray off its sides.
            for (int i = 0; i < 8; i++)
            {
                float p = SkillFx.Frac(t * 2.2f + Rnd(c.Seed, i, 43)), along = Rnd(c.Seed, i, 44) * L, side = (i & 1) == 0 ? 1 : -1, off = side * (W / 2 + 9 * p);
                Put(o, FxShape.Ember, FxRamp.Cold, 3, 0, dx * along - dy * off, dy * along + dx * off + 6 * p * (1 - p), left * (1 - p), c.Dir + side * 60);
            }
            // A splash where it runs out.
            Puff(new BossContext { Ramp = FxRamp.Cold, Seed = c.Seed }, t - 0.06f, o, dx * L, dy * L, Math.Clamp(W * 0.8f, 10, 18), 1, false);
            return life;
        }

        static float Maelstrom(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float outer = c.Size, inner = c.Inner, mid = inner > 0 ? (inner + outer) / 2 : outer * 0.6f, left = U(life - t, 0, 0.3f);
            int turn = (int)(t * 12);
            // Broken rings turning at the band's edges (or closing on the middle of a whole circle).
            Put(o, FxShape.Broken, FxRamp.Cold, SkillFxArt.Even(2 * outer * (inner > 0 ? 1 : 1 - 0.2f * t)), SkillFxArt.BrokenFrame(2, 5, turn), 0, 0, 0.85f * left, 0, true);
            Put(o, FxShape.Broken, FxRamp.Mist, SkillFxArt.Even(2 * (inner > 0 ? inner : outer * 0.55f)), SkillFxArt.BrokenFrame(1, 4, turn + 3), 0, 0, 0.75f * left, 0, true);
            if (inner <= 0)
                Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(outer * 0.6f), 4 + (c.Seed & 3), 0, 0, 0.45f * left, 0, true);
            // Foam running round the band.
            int foam = Math.Clamp((int)(mid / 6), 8, 14);
            for (int i = 0; i < foam; i++)
            {
                float p = SkillFx.Frac(t * 1.2f + (i * 5 % foam) / (float)foam), angle = i * 360f / foam + 300 * t + 40 * p;
                float far = inner > 0 ? mid + (outer - inner) * 0.35f * Sin(i * 97 + t * 400) : outer * (1 - 0.75f * p);
                Water(o, 6 + 2 * (i & 1), 1 + (i % 3), t, i, Cos(angle) * far, Sin(angle) * far * 0.9f, left * Math.Min(1, 5 * p), true);
            }
            // Drops thrown off the outside, up and out.
            for (int i = 0; i < 8; i++)
            {
                float p = (t - 0.04f * (i & 3)) / (0.4f + 0.15f * Rnd(c.Seed, i, 45));
                if (p < 0 || p >= 1) continue;
                float dir = i * 45 + 20, far = outer * (0.9f + 0.25f * Out(p));
                Put(o, FxShape.Ember, FxRamp.Cold, 3, 0, Cos(dir) * far, Sin(dir) * far * 0.9f + 20 * p * (1 - p), 1 - p * p, dir + 90);
            }
            return life;
        }

        static float Geyser(in BossContext c, float t, List<FxStamp> o)
        {
            float R = c.Size, high = (c.Big ? 56 : 40) * Math.Min(1.4f, 0.6f + R / 40);
            // Ripples spreading over the floor.
            for (int ring = 0; ring < 3; ring++)
            {
                float p = (t - 0.1f * ring) / 0.6f;
                if (p < 0 || p >= 1) continue;
                Put(o, FxShape.Edge, ring == 0 ? FxRamp.Mist : FxRamp.Cold, SkillFxArt.Even(2 * R * (0.3f + 0.9f * Out(p))), 1, 0, 0, 0.85f * (1 - p), 0, true);
            }
            // The column: up fast, standing a moment, falling back.
            float rise = t / 0.55f;
            if (rise < 1)
            {
                float up = high * (rise < 0.25f ? Out(rise / 0.25f) : rise < 0.6f ? 1 : 1 - (rise - 0.6f) / 0.4f);
                int lumps = c.Big ? 6 : 5;
                for (int i = 0; i < lumps; i++)
                {
                    float at = up * (i + 0.5f) / lumps, wob = 2 * Sin(t * 900 + i * 70);
                    Water(o, Math.Max(5, R * 0.7f * (1 - 0.45f * i / lumps)), i == lumps - 1 ? 0 : 1 + (i & 1), t, i, wob, 2 + at, 1 - 0.4f * rise * rise);
                }
                // A crown of foam on top.
                if (up > 6) Water(o, Math.Max(6, R * 0.55f), 0, t, 7, 0, 2 + up + 3, 0.9f);
            }
            // Rain falling back round it.
            int drops = c.Big ? 12 : 8;
            for (int i = 0; i < drops; i++)
            {
                float p = (t - 0.18f - 0.03f * (i % 4)) / (0.45f + 0.15f * Rnd(c.Seed, i, 46));
                if (p < 0 || p >= 1) continue;
                float dir = (i + 0.5f) * 360f / drops, go = R * (0.4f + 0.8f * Rnd(c.Seed, i, 47));
                Put(o, FxShape.Ember, FxRamp.Cold, 3, 0, Cos(dir) * go * Out(p), high * (1 - p) * (1 - p) + Sin(dir) * go * 0.5f * p, 1 - p * p * p, -90);
            }
            if (t < 0.5f) FxLayers.Light(o, FxRamp.Cold, R * 2.2f, 0.6f * (1 - t / 0.5f));
            return 0.85f;
        }

        // ---- the lava titan ----

        // A gobbet of lava: a lump that cools from a pale yellow core to dark rock as it flies (p 0 to 1).
        static void Gobbet(List<FxStamp> o, float size, float p, float t, int i, float x, float y, float alpha = 1)
        {
            int shade = Math.Min(4, (int)(p * 4.5f));
            Put(o, FxShape.Lump, FxRamp.Fire, Math.Max(2, (int)Math.Round(size)), shade * 4 + (((int)(t * 25) + i) & 3), x, y, alpha);
        }

        static float Magma(in BossContext c, float t, List<FxStamp> o)
        {
            // Count 2: a jet out of it. Plain: one of several that go off together, only the first of them with the ball
            // of it. Inner: how far along Dir a thread of it runs off.
            const float shut = 0.09f, life = 1.15f;
            float R = Math.Max(10, c.Size), own = t - shut;
            bool jet = c.Count == 2;
            FxLayers.Light(o, FxRamp.Fire, Math.Min(90, R * 1.5f), (c.Plain ? 0.45f : 0.7f) * U(0.8f - t, 0, 0.5f), 0, 0, t < shut ? 2 : 1);
            // Fire off its rim running in on its middle.
            if (own < 0)
                for (int i = 0; i < 9; i++)
                {
                    float p = t / shut, dir = i * 40 + 20 * Rnd(c.Seed, i, 70), far = R * (1 - 0.75f * p * p);
                    Put(o, FxShape.Flame, FxRamp.Fire, Even(8 + 4 * Rnd(c.Seed, i, 69)), i + (int)(t * 30) & 3, Cos(dir) * far, Sin(dir) * far + 4);
                }
            // The pool left on the floor, setting black from its rim.
            float cool = U(t, 0.35f, life), grow = Out(U(t, 0.02f, shut + 0.1f));
            Put(o, FxShape.Puddle, FxRamp.Smoke, SkillFxArt.Even(Math.Max(6, R * 1.35f * grow)), c.Seed & 3, 0, -1, 0.8f * U(life - t, 0, 0.3f), 0, true);
            if (cool < 1) Put(o, FxShape.Puddle, FxRamp.Fire, SkillFxArt.Even(Math.Max(4, R * 1.2f * grow * (1 - 0.6f * cool))), ((int)(t * 6) + c.Seed) & 3, 0, -1, 0.9f * (1 - cool), 0, true);
            int threads = c.Inner > 0 ? Math.Clamp((int)(c.Inner / 13), 1, 9) : 0;
            for (int i = 0; i < threads; i++)
            {
                float along = (i + 0.5f) / threads, late = t - 0.1f - 0.25f * along, far = R * 0.6f + (c.Inner - R * 0.6f) * along, off = 4 * Sin(along * 500 + c.Seed * 40);
                if (late > 0) Put(o, FxShape.Puddle, late < 0.3f ? FxRamp.Fire : FxRamp.Smoke, 8 - 2 * (i & 1), i & 3, Cos(c.Dir) * far - Sin(c.Dir) * off, Sin(c.Dir) * far + Cos(c.Dir) * off, 0.8f * U(life - t, 0, 0.3f), 0, true);
            }
            FxLayers.Splits(o, FxRamp.Fire, 4, t, shut, life, R * 1.05f, c.Seed);
            if (own < 0) return life;
            if (!c.Plain) FxLayers.Ball(o, FxRamp.Fire, t, shut, R * 0.55f, c.Seed & 3);
            // A heap of flames, the tallest in the middle, no two alike; some stand over the rim, so that two pools side by
            // side burn as one.
            int count = c.Big ? 20 : 15;
            for (int i = 0; i < count; i++)
            {
                float d = (float)Math.Sqrt((i + 0.4f) / count) * 1.08f, dir = i * 137.5f + c.Seed * 53, rnd = Rnd(c.Seed, i, 71), late = own - 0.09f * d;
                float left = 1 - late / (0.24f + 0.3f * rnd);
                if (late < 0 || left <= 0) continue;
                float leap = Math.Min(1, late / 0.05f), tall = (9 + (6 + R * 0.42f) * (1 - d * 0.75f)) * (0.5f + 0.7f * rnd);
                int size = Even(Math.Min(44, tall) * leap * (0.35f + 0.65f * left));
                if (size >= 4) Put(o, FxShape.Flame, FxRamp.Fire, size, (int)(t * 15) + i & 3, Cos(dir) * R * d, Sin(dir) * R * d * 0.85f + size * 0.4f - 2, Math.Min(1, left * 2.2f));
            }
            if (jet && own < 0.45f)
            {
                // Up short and quick, and back into the pool.
                float up = (22 + R * 0.35f) * Sin(180 * Math.Min(1, own / 0.45f));
                for (int i = 0; i < 5; i++) Gobbet(o, Math.Max(4, R * 0.36f * (1 - 0.13f * i)), 0.3f + 0.12f * i, t, i, 2 * Sin(t * 800 + i * 70), 2 + up * (i + 0.5f) / 5);
            }
            int drops = c.Big ? 8 : 5;
            for (int i = 0; i < drops; i++)
            {
                float p = (own - 0.02f * (i % 3)) / (0.35f + 0.2f * Rnd(c.Seed, i, 76));
                if (p < 0 || p >= 1) continue;
                float dir = (i + 0.4f * Rnd(c.Seed, i, 72)) * 360f / drops, far = R * (0.5f + 0.7f * Rnd(c.Seed, i, 73)) * Out(p);
                Gobbet(o, 4 * (1 - 0.4f * p), 0.35f + 0.65f * p, t, i, Cos(dir) * far, Sin(dir) * far * 0.7f + 60 * (0.5f + 0.5f * Rnd(c.Seed, i, 74)) * p * (1 - p), 1 - p * p * p);
            }
            FxLayers.Embers(o, FxRamp.Fire, 3, t, shut, R * 0.8f, c.Seed);
            // Smoke rolls off it outward and is thin: who stands beside it is seen.
            for (int i = 0; i < 5; i++)
            {
                float p = U(t, 0.25f + 0.03f * i, 0.95f), dir = i * 72 + 40 * Rnd(c.Seed, i, 75), far = R * (0.55f + 0.7f * Out(p));
                if (p > 0 && p < 1) Put(o, FxShape.Smoke, FxRamp.Smoke, Even(9 + 9 * p), Math.Min(3, (int)(p * 4)), Cos(dir) * far, Sin(dir) * far * 0.8f + 8 * p, 0.4f * (1 - p));
            }
            return life;
        }

        static float FlameWave(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.3f, burn = 0.45f;
            float R = Math.Max(16, c.Size), wide = Math.Clamp(c.Width, 20, 300), half = wide / 2;
            float front = R * Out(U(t, 0, run));
            FxLayers.Light(o, FxRamp.Fire, Math.Min(120, R * 1.2f), 0.85f * U(run + burn + 0.2f - t, 0, 0.3f), Cos(c.Dir) * front * 0.6f, Sin(c.Dir) * front * 0.6f, 1);
            // Rows of flame standing where the front reached, the newest the tallest, each burning down.
            for (int row = 0; row < 3; row++)
            {
                float far = R * (0.35f + 0.3f * row), reached = run * (float)Math.Pow((far / R), 1.6f) * 0.6f;
                float own = t - reached;
                if (own < 0 || own >= burn) continue;
                int n = Math.Clamp((int)(wide * far / 57.3f / 14), 3, 11);
                for (int i = 0; i < n; i++)
                {
                    float dir = c.Dir - half + wide * (i + 0.5f) / n + 4 * (Rnd(c.Seed, i + row * 16, 75) - 0.5f);
                    float left = 1 - own / burn;
                    int size = 2 * (int)Math.Round((5 + (row == 2 ? 6 : 4) * left + 3 * Rnd(c.Seed, i, 76)) / 2);
                    Put(o, FxShape.Flame, FxRamp.Fire, size, (int)(t * 14) + i + row, Cos(dir) * far, Sin(dir) * far * 0.95f + size / 2f - 2, Math.Min(1, left * 1.6f));
                }
            }
            // The front itself: a smear of fire running out across the wedge.
            if (t < run + 0.08f)
                Put(o, FxShape.Smear, FxRamp.Fire, SkillFxArt.Even(Math.Max(8, front)), 10 * Math.Max(2, (int)Math.Round(wide / 10)), 0, 0, t < run ? 0.85f : 0.85f * (run + 0.08f - t) / 0.08f, c.Dir - half);
            FxLayers.Embers(o, FxRamp.Fire, 8, t, 0.05f, R, c.Seed, 0, 0, wide, c.Dir, 0.5f);
            if (In(t, 0.1f, 1.1f))
                Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(Math.Min(96, R * 0.9f)), 4 + (c.Seed & 3), Cos(c.Dir) * R * 0.55f, Sin(c.Dir) * R * 0.5f, 0.7f * U(1.1f - t, 0, 0.4f), 0, true);
            return 1.1f;
        }

        static float Fissure(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f, life = 1.1f;
            float L = Math.Max(24, c.Size), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int pieces = Math.Clamp((int)(L / 18), 3, 12);
            float seg = L / pieces;
            FxLayers.Light(o, FxRamp.Fire, Math.Min(110, L * 0.6f), 0.8f * U(life - t, 0, 0.5f), dx * L / 2, dy * L / 2, 1);
            for (int i = 0; i < pieces; i++)
            {
                float along = (i + 0.5f) * seg, reached = run * (i + 0.5f) / pieces, own = t - reached;
                if (own < 0) continue;
                float bx = dx * along, by = dy * along;
                // The crack opening, glowing, then cooling dull.
                int cooled = own < 0.35f ? 0 : own < 0.75f ? 1 : 2;
                if (t < life)
                    Put(o, FxShape.Crack, FxRamp.Fire, SkillFxArt.Step4(seg + 4), SkillFxArt.SplitFrame(i + c.Seed, cooled), bx, by, 0.95f * U(life - t, 0, 0.35f), c.Dir + 10 * (Rnd(c.Seed, i, 77) - 0.5f), true);
                // Every other piece spurts lava up and drops it back.
                if ((i & 1) == 0 && own < 0.5f)
                {
                    float p = own / 0.5f, up = 4 * (16 + 10 * Rnd(c.Seed, i, 78)) * p * (1 - p);
                    Gobbet(o, 5 - 2 * p, p, t, i, bx + 3 * (Rnd(c.Seed, i, 79) - 0.5f), by + up, 1);
                    Gobbet(o, 3, Math.Min(1, p + 0.2f), t, i + 7, bx - 4 + 8 * Rnd(c.Seed, i, 80), by + up * 0.6f, 0.9f);
                }
                if ((i & 1) == 1 && own < 0.45f)
                {
                    int size = 2 * (int)Math.Round((4 + 6 * (1 - own / 0.45f)) / 2);
                    Put(o, FxShape.Flame, FxRamp.Fire, size, (int)(t * 14) + i, bx, by + size / 2f - 2, 1);
                }
            }
            FxLayers.Embers(o, FxRamp.Fire, 6, t, 0.05f, 20, c.Seed, dx * L * 0.5f, dy * L * 0.5f);
            return life;
        }

        // ---- the bosses with no effects of their own ----

        static float Element(in BossContext c, float t, List<FxStamp> o)
        {
            float life = 0;
            switch (c.Form)
            {
                case HazardForm.Donut:
                {
                    // Four places round the band.
                    float mid = (c.Inner + c.Size) / 2, r = Math.Min(28, (c.Size - c.Inner) * 0.45f);
                    for (int i = 0; i < 4; i++) life = Math.Max(life, Puff(c, t - 0.03f * i, o, Cos(45 + 90 * i) * mid, Sin(45 + 90 * i) * mid, r, i, false));
                    break;
                }
                case HazardForm.Cone:
                {
                    // Three across the wedge.
                    float wide = Math.Min(300, c.Width);
                    for (int i = 0; i < 3; i++)
                    {
                        float dir = c.Dir + (i - 1) * wide * 0.3f;
                        life = Math.Max(life, Puff(c, t - 0.03f * i, o, Cos(dir) * c.Size * 0.62f, Sin(dir) * c.Size * 0.62f, Math.Min(26, c.Size * 0.3f), i, false));
                    }
                    break;
                }
                case HazardForm.Band:
                {
                    // Up to four along the line, one after another.
                    int n = Math.Clamp((int)(c.Size / 48), 2, 4);
                    for (int i = 0; i < n; i++)
                    {
                        float along = c.Size * (i + 0.5f) / n;
                        life = Math.Max(life, Puff(c, t - 0.04f * i, o, Cos(c.Dir) * along, Sin(c.Dir) * along, Math.Clamp(c.Width * 0.7f, 10, 24), i, false));
                    }
                    break;
                }
                default:
                    life = Puff(c, t, o, 0, 0, c.Size, 0, true);
                    break;
            }
            return life + 0.12f;
        }

        // One place of an element's blow: whole (a circle's own) or one of several, which is lighter. Returns its life.
        static float Puff(in BossContext c, float t, List<FxStamp> o, float x, float y, float r, int n, bool whole)
        {
            if (t < 0) return 1;
            var m = c.Ramp;
            int seed = c.Seed + n * 13;
            switch (m)
            {
                case FxRamp.Fire:
                    // Lava: an explosion, and fire left burning.
                    if (whole)
                    {
                        FxLayers.Blast(o, t, r, m, seed, 10, r >= 28 ? 4 : 0, true, 1.0f, x, y);
                        SkillFx.Flames(o, 4, t, 0.25f, 1.1f, r, seed, x, y);
                        return 1.1f;
                    }
                    if (n < 3 && t < 0.4f) FxLayers.Light(o, m, r * 2.4f, 0.8f * (1 - t / 0.4f), x, y);
                    FxLayers.Ball(o, m, t, 0, r, seed, x, y);
                    FxLayers.Embers(o, m, 5, t, 0, r, seed, x, y);
                    SkillFx.Flames(o, 2, t, 0.2f, 0.95f, r, seed, x, y);
                    return 0.95f;
                case FxRamp.Violet:
                {
                    // The void: rings closing on the middle, scraps drawn in after them, a glint where they meet.
                    if (n < 3 && t < 0.45f) FxLayers.Light(o, m, r * 2.2f, 0.7f * (1 - t / 0.45f), x, y, 2);
                    for (int ring = 0; ring < (whole ? 3 : 2); ring++)
                    {
                        float p = (t - 0.07f * ring) / 0.36f;
                        if (p < 0 || p >= 1) continue;
                        Put(o, FxShape.Edge, m, SkillFxArt.Even(2 * r * (1.1f - 0.9f * p * p)), p < 0.5f ? 1 : 2, x, y, 0.5f + 0.5f * p, 0, true);
                    }
                    int scraps = whole ? 8 : 4;
                    for (int i = 0; i < scraps; i++)
                    {
                        float p = (t - 0.02f * i) / 0.4f;
                        if (p < 0 || p >= 1) continue;
                        float dir = (i + Rnd(seed, i, 33)) * 360f / scraps + 140 * p, far = r * 1.15f * (1 - p * p);
                        Put(o, FxShape.Lump, m, Even(7 - 4 * p), 4 * (2 + (i & 1)) + (i & 3), x + Cos(dir) * far, y + Sin(dir) * far * 0.9f, Math.Min(1, 3 * p));
                    }
                    if (In(t, 0.36f, 0.52f))
                    {
                        Put(o, FxShape.Glint, m, Odd(Math.Min(21, r * 0.9f)), 1, x, y, 1 - (t - 0.36f) / 0.16f);
                        Put(o, FxShape.Lump, m, Even(r * 0.45f), 16 + ((int)(t * 20) & 3), x, y);
                    }
                    return 0.52f;
                }
                case FxRamp.Cold:
                {
                    // Water: a column thrown up that falls back, drops flung out, ripples over the floor.
                    for (int ring = 0; ring < 2; ring++)
                    {
                        float p = (t - 0.12f * ring) / 0.5f;
                        if (p < 0 || p >= 1) continue;
                        Put(o, FxShape.Edge, m, SkillFxArt.Even(2 * r * (0.4f + 0.8f * Out(p))), 1, x, y, 0.8f * (1 - p), 0, true);
                    }
                    float rise = t / 0.42f;
                    if (rise < 1)
                    {
                        float high = (whole ? 30 : 20) * (float)Math.Sin(rise * Math.PI);
                        int lumps = whole ? 4 : 3;
                        for (int i = 0; i < lumps; i++)
                        {
                            float up = high * (i + 0.6f) / lumps;
                            Put(o, FxShape.Lump, m, Even(Math.Max(4, r * (whole ? 0.75f : 0.6f) * (1 - 0.6f * i / lumps))), 4 * (i == lumps - 1 ? 0 : 1 + (i & 1)) + ((int)(t * 14) + i & 3), x, y + 2 + up, 1 - 0.5f * rise * rise);
                        }
                    }
                    int drops = whole ? 8 : 4;
                    for (int i = 0; i < drops; i++)
                    {
                        float p = t / (0.42f + 0.14f * Rnd(seed, i, 34));
                        if (p >= 1) continue;
                        float dir = 25 + (i + 0.5f) * 130f / drops, go = r * (0.5f + 0.7f * Rnd(seed, i, 35));
                        float px = x + Cos(dir) * go * p, py = y + 3 + Sin(dir) * (28 + 10 * Rnd(seed, i, 36)) * p - 34 * p * p;
                        Put(o, FxShape.Ember, m, 3, 0, px, py, 1 - p * p, p < 0.5f ? dir : -dir);
                    }
                    return 0.62f;
                }
                case FxRamp.Bolt:
                {
                    // Lightning: a thick bolt down onto it, drawn anew three times, a star, sparks, a singed spot.
                    if (t < 0.16f)
                    {
                        if (n < 3) FxLayers.Light(o, m, r * 3, 1, x, y, 3);
                        Put(o, FxShape.Bolt, m, 72, 8 + 16 + ((int)(t / 0.04f) + n) % 6, x, y + 36, 1, 90);
                        Put(o, FxShape.Glint, m, Odd(Math.Min(25, r * 1.2f)), 1, x, y);
                    }
                    FxLayers.Scorch(o, t, 0.04f, 0.9f, r * 0.5f, seed, x, y);
                    FxLayers.Shock(o, m, t, 0, r, x, y);
                    FxLayers.Embers(o, m, whole ? 8 : 5, t, 0, r, seed, x, y);
                    return 0.9f;
                }
                default:
                {
                    // A wraith's: souls torn loose, curling up and away, a ring left thinning.
                    if (n < 3 && t < 0.45f) FxLayers.Light(o, m, r * 2.2f, 0.7f * (1 - t / 0.45f), x, y, 2);
                    SkillFx.Ring(o, m, t, 0, r, 2, 0.12f, 0.34f, x, y, true);
                    int souls = whole ? 8 : 4;
                    for (int i = 0; i < souls; i++)
                    {
                        float own = 0.5f + 0.2f * Rnd(seed, i, 37), p = (t - 0.02f * i) / own;
                        if (p < 0 || p >= 1) continue;
                        float dir = (i + 0.5f) * 360f / souls, far = r * (0.3f + 0.8f * Out(p)), sway = 4 * Sin(p * 500 + i * 70);
                        float px = x + Cos(dir) * far + sway, py = y + Sin(dir) * far * 0.6f + 22 * p;
                        Put(o, FxShape.Wisp, m, whole ? 5 : 4, (int)(t * 10) + i, px, py, 1 - p * p, 90 + (Cos(dir) > 0 ? -35 : 35) * (1 - p));
                    }
                    if (t < 0.08f) Put(o, FxShape.Glint, m, Odd(Math.Min(21, r)), 1, x, y);
                    return 0.72f;
                }
            }
        }
    }
}
