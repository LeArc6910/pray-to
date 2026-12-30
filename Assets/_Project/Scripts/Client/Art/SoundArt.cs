using System;
using System.Collections.Generic;

namespace Game.Client
{
    // Every sound effect in the game.
    enum Sound
    {
        Swing,
        Hit,
        Crit,
        Hurt,
        Dig,
        Break,
        Pickup,
        Place,
        Craft,
        Click,
        Shoot,
        Zap,
        Boom,
        Nova,
        Buff,
        Heal,
        Pop,
        Down,
        Warning,
        Roar,
        Wake,
        Victory,
        Harvest,
        Water,
        Eat,
        // The player's own footsteps, quietly.
        Step,
        // A new character level.
        LevelUp,
        // Fishing: the line going out, a bite, a fish landed.
        Cast,
        Bite,
        Splash,
        // A combo's finisher: a heavier, lower whoosh, and the thump when it lands.
        Heavy,
        Thump,
        // A storm's thunder, rolling on.
        Thunder,
        // A dash: a rush of air rising.
        Dash,
        // A skill learned or raised: two bell notes.
        Learn,
        // A person's story step done: a short fanfare.
        Story,
        // Ice: a cold glassy shimmer, for frost skills.
        Ice,
        // A door swinging open on its hinge, and falling shut (2026-11-09).
        Door,
        DoorShut,
        // A hammer's tap on the workbench while something is being made (2026-11-09).
        Hammer,
        // A monster tramping through a crop at night: leaves crushed and a dull thud (2026-11-09).
        Trample,
        // The silk mother (2026-11-13): its hiss, the wet slap of silk or venom landing, and the dry ticking of its
        // feet as it runs.
        Hiss,
        Squelch,
        Skitter,
        // A taut thread of its web plucked: a dull string, bending down (2026-11-17).
        Twang,
        // The dodge roll (World.Roll.cs): cloth and air going over, and the feet coming down. Dodge: a blow going by.
        Roll,
        Dodge,
        // Ordinary monsters (2026-11-21, Docs/Combat.md 몬스터의 공격 시트). The four kinds of warning: a low hum for an
        // area, a scrape for a rush, a short hiss for shots, a bell for a call.
        MobArea,
        MobDash,
        MobBarrage,
        MobCall,
        // A soft body coming down ("퐁"); a shot off a wall ("팅"); a blink; ice or crystal breaking; a blow turned by
        // a shell; a head into rock ("쿵"); a pull's drone caving in; a trap armed and a trap set off; water mending.
        Plop,
        Ricochet,
        Blink,
        Shatter,
        Clang,
        Daze,
        Implode,
        TrapSet,
        TrapSnap,
        Mend,
        // The rest of the kinds (2026-11-22): a bomber's fuse (beeps that come faster), earth breaking as something
        // comes up or goes under, one going to smoke, fire meeting wet or cold, a sting, a puff of spores, crystal
        // ringing.
        Fuse,
        Burrow,
        Vanish,
        Sizzle,
        Sting,
        Puff,
        Chime,
        // A boss's ground (2026-11-28, R2a): a bubble swelling in lava and bursting, small and dull; a heart
        // overheating (the rage coming on): a low swell rising under a hiss, to a thud.
        LavaBubble,
        Overheat,
        // A player's short groan when struck (2026-11-28, by the character's gender, Docs/Gender.md): made in code a
        // low and a higher voiced "uh" falling, until the recordings are in (voice_player_*_hurt).
        GruntMale,
        GruntFemale,
        // A purchase paid in coins, and a chest coming open (2026-11-26, recordings in Resources/Sfx; made in code they
        // are the pickup's and the victory's).
        Buy,
        Chest,
        // A boss's own swing and its call (2026-12-27, the owner: the bosses' attack sounds are makeshift). Until then
        // a boss swung with the player's small swing, and a man in armour roared with the beasts' roar.
        BossSwing,
        BossPresence,
        // The UI's own (Docs/UiRework.md 4-6 소리, U1): a window opening (a soft rising slide of stone and a lift),
        // closing (the same falling), the pointer coming onto a button (a tiny tick), a button pressed (a short
        // wooden knock with a bright top), going back or closing by its button (two notes down), and a press refused
        // (a low buzz).
        UiOpen,
        UiClose,
        UiHover,
        UiConfirm,
        UiCancel,
        UiFail,
        // Things in a boss's arena (2026-11-28, R2b): a pillar of rock grinding up out of the floor; a charge
        // driven into a pillar (a great thud, the stone breaking and its pieces falling); the warden's core laid bare
        // (a glassy ring that hangs in the air); the vein eater biting through a vein (a crunch of rock and crystal);
        // its rage coming on (a roar, low and short).
        PillarRise,
        PillarCrash,
        // The cave warden's own pillars (WardenSound.cs).
        WardenRise,
        WardenCreak,
        WardenTopple,
        WardenHeel,
        WardenRoll,
        WardenDrag,
        WardenShatter,
        CoreExposed,
        VeinCrunch,
        Enrage,
        // A boss's forces (2026-11-28, R3, Docs/Bosses.md "R3 그림"): sand sliding down into a pit (a dry hiss that
        // swells and runs out, grains ticking in it); a wall of water coming on (a low roar rising to a wash of foam
        // as it passes); a taut thread nicked by a blade (a short high pluck); a thread bursting (a crack and the
        // loose ends whipping); something big going down into the ground and off under it (earth torn, then a
        // rumble sinking away; Burrow is the small monsters' short one).
        SandDrag,
        WaveRush,
        ThreadCut,
        ThreadSnap,
        Tunnel,
        // R4a (2026-11-29, Docs/Bosses.md "R4a 그림"): a planted crystal ringing in its turn (a clear bell half a
        // second long, played at a pitch for each place in the order; Chime is the crystal monsters' short one); a
        // crystal bursting; an egg's shell cracking; an egg breaking open and the young one out of it; Morg's banner
        // driven into the ground (a thud, then the cloth); the banner coming down; the horn that opens his
        // interlude (a second, two notes); the rain of arrows falling (0.8 s).
        CrystalChime,
        CrystalShatter,
        EggCrack,
        EggHatch,
        BannerPlant,
        BannerFall,
        WarHorn,
        ArrowRain,
        // R4b (2026-11-29, Docs/Bosses.md "R4b 그림"): the crown wraith coming apart into three; a false one struck and
        // gone (glassy, a breath); a whole puddle flashing with lightning; the drowned hand out of the water and
        // shut; the void lord winding time back (a second, running backward); a beam through a gate (a hum that
        // bends); one star of the maze falling (a whistle and a small burst); gravity turning over (a low swell).
        CloneSplit,
        CloneBreak,
        PuddleZap,
        HandGrab,
        Rewind,
        GateWarp,
        StarFall,
        GravityFlip,
        // F1 (2026-11-29, Docs/BossFinishers.md 3): any boss's finisher gathering itself (a swell rising under the
        // wind-up) and going off (lower and longer than a heavy blow).
        FinisherGather,
        FinisherRelease,
        // BE7 (2026-12-02, Docs/BossEncounters.md 7): a gimmick's lamp catching (a spark and the flame taking), its
        // bronze bell tolling, a pick on the titan's chained wedge and the wedge torn free (the chain falling slack),
        // and the fog wall standing up round a woken boss (a low breath).
        LampLight,
        BellToll,
        WedgeStrike,
        WedgeSnap,
        FogWall,
        // D4 (2026-12-02): a mortar letting a shell go (a low hollow thump out of the tube), the shell bursting
        // (a deep crack and rubble), and a repair pillar's beam (a soft glint; it comes every second, so it is
        // short, quiet and round).
        MortarFire,
        MortarBlast,
        RepairBeam,
        // W1 (2026-12-02): a summon struck (a short hollow knock with a small yelp falling, softer than a player's
        // hurt), and ice breaking before a boss's charge (a heavy crack, then shards ringing down).
        SummonHurt,
        IceBreak,
        // A life skill's passive opening (every 20th level, Docs/LifeSkills.md): a small hand bell rung twice going
        // up, and a soft glint over it (2026-12-03).
        LifePassive,
        // The gatekeepers of the black castle (EB1, 2026-12-22; GateTwinsSound): ice cracking, coals flaring, the cord
        // between them humming, a fallen one's light beating and its rising, the two bursting out of ice and ash, and
        // their two finishers gathering and going off.
        GateIceCrack,
        GateEmbers,
        GateCordHum,
        GateRevivePulse,
        GateRevived,
        GateEntrance,
        GateMirrorCharge,
        GateMirrorFire,
        GateVowCharge,
        GateVowRelease,
        // Its rework (Docs/BossRework.md 4.2): a brand taking, a brand bursting, and a leaf of the black door slammed.
        GateBrand,
        GateBrandBurst,
        GateDoorSlam,
        // Its mirror (Docs/BossPersonality.md): the other's likeness coming up across the seam, and Ember's tread.
        GateLikeness,
        GateStride,
        // The royal colossus (EB3, ColossusSound.cs).
        ColossusTick,
        ColossusTock,
        ColossusBell,
        ColossusNoon,
        ColossusNoonCharge,
        ColossusWind,
        ColossusWindBack,
        ColossusSteam,
        ColossusSlam,
        ColossusCogs,
        ColossusTimeStop,
        ColossusTimeGo,
        ColossusHand,
        ColossusHeld,
        ColossusChain,
        ColossusEntrance,
        ColossusFall,
        // Kyle the hero (HeroKyleSound.cs).
        KyleDraw,
        KyleSheathe,
        KyleCut,
        KyleCutHeavy,
        KyleStance,
        KyleRead,
        KyleEchoGeneral,
        KyleEchoSamurai,
        KyleEchoKnight,
        KyleEchoTitan,
        KyleEchoVoid,
        KyleShade,
        KyleStraw,
        KyleMistCharge,
        KyleFlashRelease,
        KyleDuskCharge,
        KyleSevenRelease,
        KyleDawnBreak,
        KyleYieldEnd,
        // The black-winged apostle (EB10, FallenApostleSound.cs).
        ApostleWing,
        ApostleFeathers,
        ApostleQuills,
        ApostleBlade,
        ApostleBladeHeavy,
        ApostleRush,
        ApostleGuard,
        ApostleParry,
        ApostleLamp,
        ApostleSnuff,
        ApostleLand,
        ApostleWall,
        ApostleSpeak,
        ApostleRainCharge,
        ApostleRainRelease,
        ApostleNameCharge,
        ApostleNameRelease,
        ApostleEntrance,
        ApostleEnd,
        ApostleRecall,
        ApostleStill,
        ApostleShade,
        // The void devourer (EB6, VoidDevourerSound.cs).
        WhaleCall,
        WhaleDeep,
        WhaleBreach,
        WhaleCrash,
        WhaleDive,
        WhalePass,
        WhaleGather,
        WhaleScatter,
        WhaleCreak,
        WhaleTail,
        WhaleInhale,
        WhaleGape,
        WhaleSnap,
        WhaleGulp,
        WhaleHeart,
        WhaleBeat,
        WhaleSpit,
        WhaleRing,
        WhaleBreathCharge,
        WhaleBreath,
        WhaleWorldCharge,
        WhaleWorld,
        WhaleScale,
        WhalePartBreak,
        WhaleRegrow,
        WhaleIsleShake,
        WhaleIsleFall,
        WhaleFall,
        WhaleStars,
        // The marshal of the plague's (PlagueMarshalSound.cs).
        MarshalRattle,
        MarshalThrust,
        MarshalCharge,
        MarshalCall,
        MarshalInhale,
        MarshalSpores,
        MarshalScatter,
        MarshalGathers,
        // The lava titan's boulders and heat (LavaTitanSound.cs).
        TitanBoulder,
        TitanHeat,
        TitanSplit,
        TitanRoll,
        TitanStep,
        TitanFlow,
        TitanCool,
        MarshalLands,
        MarshalBite,
        MarshalHeapBreaks,
        MarshalHelmRings,
        MarshalCarrion,
        MarshalBannerCharge,
        MarshalBannerRelease,
        MarshalFloodCharge,
        MarshalFloodRelease,
        MarshalArises,
        MarshalEnds,
        // The old demon king (EB5, OldDemonKingSound.cs).
        DemonFireAim,
        DemonFire,
        DemonGesture,
        DemonSpearAim,
        DemonSpear,
        DemonSpiral,
        DemonShadeRise,
        DemonShade,
        DemonCrownCharge,
        DemonCrownLock,
        DemonLance,
        DemonAsh,
        DemonLou,
        DemonLouHurt,
        DemonLouBreak,
        DemonStepsAim,
        DemonStep,
        DemonMirror,
        DemonNightCharge,
        DemonNight,
        DemonDawn,
        DemonMemory,
        DemonHallFalls,
        DemonEntrance,
        DemonFall,
        // The black knight's broken floor (KnightSound.cs).
        KnightCrack,
        KnightSlab,
        KnightFault,
        // The silk mother's threads (SpiderSound.cs).
        SilkPin,
        SilkTaut,
        SilkLash,
        SilkBreak,
        // The void lord's paired doors (VoidLordSound.cs).
        VoidDoorIn,
        VoidDoorOut,
        VoidDoorRoad,
        VoidDoorShift,
        // The shrine samurai's hanging cuts (SamuraiSound.cs).
        SamuraiCutAir,
        SamuraiSlide,
        SamuraiClick,
        SamuraiOpen,
        // The ore in the vein eater (VeinEaterSound.cs).
        VeinIron,
        VeinCrystal,
        VeinCoal,
        VeinSwallow,
        VeinDig,
        VeinFall,
        VeinSlab,
        VeinTimber,
        VeinLamp,
        // The crown wraith's crown (CrownWraithSound.cs).
        CrownLeaves,
        CrownStruck,
        CrownTurns,
        CrownHand,
        CrownSits,
        CrownShuts,
        WaltzLong,
        WaltzShort,
        // The tide serpent's beats (SerpentSound.cs).
        SerpentTide,
        SerpentDrain,
        SerpentHeave,
        SerpentBubble,
        SerpentCoil,
        SerpentSlide,
        // Its two finishers': the roar under the sea, all of the water out at once, and their names.
        SerpentAbyss,
        SerpentEbb,
        SerpentRises,
        SerpentSwash,
        // The mad general's company of ghosts (GeneralSound.cs).
        GhostDrum,
        GhostOrder,
        GhostSpears,
        GhostVolley,
        GhostShut,
        // The crystal queen's beats (CrystalQueenSound.cs); her four crystals' notes stand in order.
        QueenPlant,
        QueenRay,
        QueenRayBack,
        QueenPrism,
        QueenTone1,
        QueenTone2,
        QueenTone3,
        QueenTone4,
        QueenChord,
        QueenHedge,
        QueenGeode,
        // Her leaps, a crystal broken, and light turned once, twice, three and four times, each a step up.
        QueenLeap,
        QueenPerch,
        QueenShatter,
        QueenTurn1,
        QueenTurn2,
        QueenTurn3,
        QueenTurn4,
        // The antlion's beats (AntlionSound.cs).
        AntlionSlide,
        AntlionSlump,
        AntlionShears,
        // The dragon of the red star (EB8, RedDragonSound.cs).
        DragonRoar,
        DragonHurt,
        DragonStep,
        DragonBreak,
        DragonStarBreak,
        DragonBreathe,
        DragonShake,
        DragonSlam,
        DragonCrack,
        DragonTail,
        DragonSpike,
        DragonFlame,
        DragonInhale,
        DragonMeteor,
        DragonChain,
        DragonHeart,
        DragonWing,
        DragonCrash,
        DragonFall,
        DragonRainCharge,
        DragonRainFall,
        DragonNovaCharge,
        DragonNovaRelease,
        // The black hydra (EB9, BlackHydraSound.cs).
        HydraHiss,
        HydraRoar,
        HydraYawn,
        HydraHurt,
        HydraStep,
        HydraBite,
        HydraSnap,
        HydraJet,
        HydraSpew,
        HydraRain,
        HydraGeyser,
        HydraTail,
        HydraDive,
        HydraSurface,
        HydraBraid,
        HydraCrack,
        HydraQuarrel,
        HydraYank,
        HydraCut,
        HydraRegrow,
        HydraPillar,
        HydraDrip,
        HydraWave,
        HydraEbb,
        HydraFall,
        HydraClear,
        // A gun's round and its six put back (1.5 s, HeroArt.Reloading); a cannon's shell let go, with the next one dropped
        // in and rammed home after it (HeroArt.Blast); shells coming down on a spot (the art, World.WeaponArts Bombard).
        GunShot,
        GunReload,
        CannonFire,
        ShellFall,
        // A gunner's aimed shot let go: a crack that rolls away over the ground.
        LongShot,
        // The alchemist's bottles (SoundArt.Alchemist): one in the air, breaking, a drop of one spilt; two pools running
        // together; the vial that bursts; a dose given; a pool boiling over; the great circle at its work.
        FlaskThrow,
        FlaskBreak,
        FlaskSpill,
        FlaskMix,
        FlaskBlast,
        FlaskAid,
        FlaskBoil,
        GrandCircle,
        // An artillerist's battery (SoundArt.Artillery.cs): what each kind of turret fires with, a shell on its way down and
        // bursting, a turret put up and taken down.
        TurretShot,
        TurretMortar,
        TurretScatter,
        TurretSiege,
        ShellWhistle,
        ShellBurst,
        TurretUp,
        TurretDown,
    }

    // A monster's kind of voice (2026-11-09): what it sounds like when it notices someone, attacks and is struck.
    enum CreatureVoice
    {
        Slime,
        Mushroom,
        Bug,
        Bat,
        Wisp,
        Crab,
        Worm,
        // Furred and clawed things growl; stone things grind (2026-11-26: recorded voices; made in code they are the
        // worm's and the crab's).
        Beast,
        Golem,
    }

    enum Voice
    {
        // Noticing a player and coming for them.
        Cry,
        // Winding up an attack.
        Attack,
        // Struck.
        Hurt,
    }

    // The sound effects, made from code the way the pixel art is: square, triangle, saw and sine tones swept in
    // pitch, and filtered noise, each shaped by a quick attack and a decay, in the manner of 8-bit consoles. No audio
    // files, so they reach the web demo directly and the preview tool (DevTools/ArtPreview) writes them out as WAV.
    // Mono, at SampleRate.
    static partial class SoundArt
    {
        public const int SampleRate = 22050;
        // Every sound is scaled so its loudest sample is this times its own Level, leaving room to mix.
        const float Peak = 0.7f;

        enum Wave
        {
            Square,
            Pulse,
            Triangle,
            Saw,
            Sine,
        }

        public static float[] Make(Sound sound)
        {
            if (sound == Sound.Buy) return Make(Sound.Pickup);
            if (sound == Sound.Chest) return Make(Sound.Victory);
            switch (sound)
            {
                case Sound.GateIceCrack: return GateIceCrack();
                case Sound.GateEmbers: return GateEmbers();
                case Sound.GateCordHum: return GateCordHum(0.3f);
                case Sound.GateRevivePulse: return GateRevivePulse(0.6f);
                case Sound.GateRevived: return GateRevived();
                case Sound.GateEntrance: return GateEntrance();
                case Sound.GateMirrorCharge: return GateFrostMirrorCharge();
                case Sound.GateMirrorFire: return GateFrostMirrorFire();
                case Sound.GateVowCharge: return GateDoorVowCharge();
                case Sound.GateVowRelease: return GateDoorVowRelease();
                case Sound.GateBrand: return GateBrandTaken();
                case Sound.GateBrandBurst: return GateBrandBursting();
                case Sound.GateDoorSlam: return GateDoorSlammed();
                case Sound.GateLikeness: return GateLikenessRises();
                case Sound.GateStride: return GateEmberStride();
                case Sound.ColossusTick: return ColossusTick(false);
                case Sound.ColossusTock: return ColossusTick(true);
                case Sound.ColossusBell: return ColossusBell();
                case Sound.ColossusNoon: return ColossusNoon();
                case Sound.ColossusNoonCharge: return ColossusWind(2.4f, 22);
                case Sound.ColossusWind: return ColossusWind(0.9f, 11);
                case Sound.ColossusWindBack: return ColossusWind(0.8f, 12, back: true);
                case Sound.ColossusSteam: return ColossusSteam();
                case Sound.ColossusSlam: return ColossusSlam();
                case Sound.ColossusCogs: return ColossusCogs();
                case Sound.ColossusTimeStop: return ColossusTimeStop();
                case Sound.ColossusTimeGo: return ColossusTimeGo();
                case Sound.ColossusHand: return ColossusHand();
                case Sound.ColossusHeld: return ColossusHeld();
                case Sound.ColossusChain: return ColossusChain();
                case Sound.ColossusEntrance: return ColossusEntrance();
                case Sound.ColossusFall: return ColossusFall();
                case Sound.KyleDraw: return KyleDraw();
                case Sound.KyleSheathe: return KyleSheathe();
                case Sound.KyleCut: return KyleCut();
                case Sound.KyleCutHeavy: return KyleCut(1);
                case Sound.KyleStance: return KyleStance();
                case Sound.KyleRead: return KyleRead();
                case Sound.KyleEchoGeneral: return KyleEcho(0);
                case Sound.KyleEchoSamurai: return KyleEcho(1);
                case Sound.KyleEchoKnight: return KyleEcho(2);
                case Sound.KyleEchoTitan: return KyleEcho(3);
                case Sound.KyleEchoVoid: return KyleEcho(4);
                case Sound.KyleShade: return KyleShade();
                case Sound.KyleStraw: return KyleStraw();
                case Sound.KyleMistCharge: return KyleMistCharge();
                case Sound.KyleFlashRelease: return KyleFlashRelease();
                case Sound.KyleDuskCharge: return KyleDuskCharge();
                case Sound.KyleSevenRelease: return KyleSevenRelease();
                case Sound.KyleDawnBreak: return KyleDawnBreak();
                case Sound.KyleYieldEnd: return KyleYieldEnd();
                case Sound.DragonRoar: return DragonRoar();
                case Sound.DragonHurt: return DragonHurt();
                case Sound.DragonStep: return DragonStep();
                case Sound.DragonBreak: return DragonBreak();
                case Sound.DragonStarBreak: return DragonStarBreak();
                case Sound.DragonBreathe: return DragonBreathe();
                case Sound.DragonShake: return DragonShake();
                case Sound.DragonSlam: return DragonSlam();
                case Sound.DragonCrack: return DragonCrack();
                case Sound.DragonTail: return DragonTail();
                case Sound.DragonSpike: return DragonSpike();
                case Sound.DragonFlame: return DragonFlame();
                case Sound.DragonInhale: return DragonInhale();
                case Sound.DragonMeteor: return DragonMeteor();
                case Sound.DragonChain: return DragonChain();
                case Sound.DragonHeart: return DragonHeart();
                case Sound.DragonWing: return DragonWing();
                case Sound.DragonCrash: return DragonCrash();
                case Sound.DragonFall: return DragonFall();
                case Sound.DragonRainCharge: return DragonRainCharge();
                case Sound.DragonRainFall: return DragonRainFall();
                case Sound.DragonNovaCharge: return DragonNovaCharge();
                case Sound.DragonNovaRelease: return DragonNovaRelease();
                case Sound.HydraHiss: return HydraHiss();
                case Sound.HydraRoar: return HydraRoar();
                case Sound.HydraYawn: return HydraYawn();
                case Sound.HydraHurt: return HydraHurt();
                case Sound.HydraStep: return HydraStep();
                case Sound.HydraBite: return HydraBite();
                case Sound.HydraSnap: return HydraSnap();
                case Sound.HydraJet: return HydraJet();
                case Sound.HydraSpew: return HydraSpew();
                case Sound.HydraRain: return HydraRain();
                case Sound.HydraGeyser: return HydraGeyser();
                case Sound.HydraTail: return HydraTail();
                case Sound.HydraDive: return HydraDive();
                case Sound.HydraSurface: return HydraSurface();
                case Sound.HydraBraid: return HydraBraid();
                case Sound.HydraCrack: return HydraCrack();
                case Sound.HydraQuarrel: return HydraQuarrel();
                case Sound.HydraYank: return HydraYank();
                case Sound.HydraCut: return HydraCut();
                case Sound.HydraRegrow: return HydraRegrow();
                case Sound.HydraPillar: return HydraPillar();
                case Sound.HydraDrip: return HydraDrip();
                case Sound.HydraWave: return HydraWave();
                case Sound.HydraEbb: return HydraEbb();
                case Sound.HydraFall: return HydraFall();
                case Sound.HydraClear: return HydraClear();
                case Sound.ApostleWing: return ApostleWing();
                case Sound.ApostleFeathers: return ApostleFeathers();
                case Sound.ApostleQuills: return ApostleQuills();
                case Sound.ApostleBlade: return ApostleBlade();
                case Sound.ApostleBladeHeavy: return ApostleBlade(1);
                case Sound.ApostleRush: return ApostleRush();
                case Sound.ApostleGuard: return ApostleGuard();
                case Sound.ApostleParry: return ApostleParry();
                case Sound.ApostleLamp: return ApostleLamp();
                case Sound.ApostleSnuff: return ApostleSnuff();
                case Sound.ApostleLand: return ApostleLand();
                case Sound.ApostleWall: return ApostleWall();
                case Sound.ApostleSpeak: return ApostleSpeak();
                case Sound.ApostleRainCharge: return ApostleRainCharge();
                case Sound.ApostleRainRelease: return ApostleRainRelease();
                case Sound.ApostleNameCharge: return ApostleNameCharge();
                case Sound.ApostleNameRelease: return ApostleNameRelease();
                case Sound.ApostleEntrance: return ApostleEntrance();
                case Sound.ApostleEnd: return ApostleEnd();
                case Sound.ApostleRecall: return ApostleRecall();
                case Sound.ApostleStill: return ApostleStill();
                case Sound.ApostleShade: return ApostleShade();
                case Sound.KnightCrack: return KnightCrack();
                case Sound.KnightSlab: return KnightSlab();
                case Sound.KnightFault: return KnightFault();
                case Sound.SilkPin: return SilkPin();
                case Sound.SilkTaut: return SilkTaut();
                case Sound.SilkLash: return SilkLash();
                case Sound.SilkBreak: return SilkBreak();
                case Sound.VoidDoorIn: return VoidDoorIn();
                case Sound.VoidDoorOut: return VoidDoorOut();
                case Sound.VoidDoorRoad: return VoidDoorRoad();
                case Sound.VoidDoorShift: return VoidDoorShift();
                case Sound.SamuraiCutAir: return SamuraiCutAir();
                case Sound.SamuraiSlide: return SamuraiSlide();
                case Sound.SamuraiClick: return SamuraiClick();
                case Sound.SamuraiOpen: return SamuraiOpen();
                case Sound.VeinIron: return VeinIron();
                case Sound.VeinCrystal: return VeinCrystal();
                case Sound.VeinCoal: return VeinCoal();
                case Sound.VeinSwallow: return VeinSwallow();
                case Sound.VeinDig: return VeinDig();
                case Sound.VeinFall: return VeinFall();
                case Sound.VeinSlab: return VeinSlab();
                case Sound.VeinTimber: return VeinTimber();
                case Sound.VeinLamp: return VeinLamp();
                case Sound.CrownLeaves: return CrownLeaves();
                case Sound.CrownStruck: return CrownStruck();
                case Sound.CrownTurns: return CrownTurns();
                case Sound.CrownHand: return CrownHand();
                case Sound.CrownSits: return CrownSits();
                case Sound.CrownShuts: return CrownShuts();
                case Sound.WaltzLong: return WaltzStep(true);
                case Sound.WaltzShort: return WaltzStep(false);
                case Sound.GhostDrum: return GhostDrum();
                case Sound.GhostOrder: return GhostOrder();
                case Sound.GhostSpears: return GhostSpears();
                case Sound.GhostVolley: return GhostVolley();
                case Sound.GhostShut: return GhostShut();
                case Sound.WhaleCall: return WhaleCall();
                case Sound.WhaleDeep: return WhaleDeep();
                case Sound.WhaleBreach: return WhaleBreach();
                case Sound.WhaleCrash: return WhaleCrash();
                case Sound.WhaleDive: return WhaleDive();
                case Sound.WhalePass: return WhalePass();
                case Sound.WhaleGather: return WhaleGather();
                case Sound.WhaleScatter: return WhaleScatter();
                case Sound.WhaleCreak: return WhaleCreak();
                case Sound.WhaleTail: return WhaleTail();
                case Sound.WhaleInhale: return WhaleInhale();
                case Sound.WhaleGape: return WhaleGape();
                case Sound.WhaleSnap: return WhaleSnap();
                case Sound.WhaleGulp: return WhaleGulp();
                case Sound.WhaleHeart: return WhaleHeart();
                case Sound.WhaleBeat: return WhaleBeat();
                case Sound.WhaleSpit: return WhaleSpit();
                case Sound.WhaleRing: return WhaleRing();
                case Sound.WhaleBreathCharge: return WhaleBreathCharge();
                case Sound.WhaleBreath: return WhaleBreath();
                case Sound.WhaleWorldCharge: return WhaleWorldCharge();
                case Sound.WhaleWorld: return WhaleWorld();
                case Sound.WhaleScale: return WhaleScale();
                case Sound.WhalePartBreak: return WhalePartBreak();
                case Sound.WhaleRegrow: return WhaleRegrow();
                case Sound.WhaleIsleShake: return WhaleIsleShake();
                case Sound.WhaleIsleFall: return WhaleIsleFall();
                case Sound.WhaleFall: return WhaleFall();
                case Sound.WhaleStars: return WhaleStars();
                case Sound.MarshalRattle: return MarshalRattle();
                case Sound.MarshalThrust: return MarshalThrust();
                case Sound.MarshalCharge: return MarshalCharge();
                case Sound.MarshalCall: return MarshalCall();
                case Sound.MarshalInhale: return MarshalInhale();
                case Sound.MarshalSpores: return MarshalSpores();
                case Sound.MarshalScatter: return MarshalScatter();
                case Sound.MarshalGathers: return MarshalGathers();
                case Sound.TitanBoulder: return TitanBoulder();
                case Sound.TitanHeat: return TitanHeat();
                case Sound.TitanSplit: return TitanSplit();
                case Sound.TitanRoll: return TitanRoll();
                case Sound.TitanStep: return TitanStep();
                case Sound.TitanFlow: return TitanFlow();
                case Sound.TitanCool: return TitanCool();
                case Sound.MarshalLands: return MarshalLands();
                case Sound.MarshalBite: return MarshalBite();
                case Sound.MarshalHeapBreaks: return MarshalHeapBreaks();
                case Sound.MarshalHelmRings: return MarshalHelmRings();
                case Sound.MarshalCarrion: return MarshalCarrion();
                case Sound.MarshalBannerCharge: return MarshalBannerCharge();
                case Sound.MarshalBannerRelease: return MarshalBannerRelease();
                case Sound.MarshalFloodCharge: return MarshalFloodCharge();
                case Sound.MarshalFloodRelease: return MarshalFloodRelease();
                case Sound.MarshalArises: return MarshalArises();
                case Sound.MarshalEnds: return MarshalEnds();
                case Sound.DemonFireAim: return DemonFireAim();
                case Sound.DemonFire: return DemonFire();
                case Sound.DemonGesture: return DemonGesture();
                case Sound.DemonSpearAim: return DemonSpearAim();
                case Sound.DemonSpear: return DemonSpear();
                case Sound.DemonSpiral: return DemonSpiral();
                case Sound.DemonShadeRise: return DemonShadeRise();
                case Sound.DemonShade: return DemonShade();
                case Sound.DemonCrownCharge: return DemonCrownCharge();
                case Sound.DemonCrownLock: return DemonCrownLock();
                case Sound.DemonLance: return DemonLance();
                case Sound.DemonAsh: return DemonAsh();
                case Sound.DemonLou: return DemonLou();
                case Sound.DemonLouHurt: return DemonLouHurt();
                case Sound.DemonLouBreak: return DemonLouBreak();
                case Sound.DemonStepsAim: return DemonStepsAim();
                case Sound.DemonStep: return DemonStep();
                case Sound.DemonMirror: return DemonMirror();
                case Sound.DemonNightCharge: return DemonNightCharge();
                case Sound.DemonNight: return DemonNight();
                case Sound.DemonDawn: return DemonDawn();
                case Sound.DemonMemory: return DemonMemory();
                case Sound.DemonHallFalls: return DemonHallFalls();
                case Sound.DemonEntrance: return DemonEntrance();
                case Sound.DemonFall: return DemonFall();
                case Sound.SerpentTide: return SerpentTide();
                case Sound.SerpentDrain: return SerpentDrain();
                case Sound.SerpentHeave: return SerpentHeave();
                case Sound.SerpentBubble: return SerpentBubble();
                case Sound.SerpentCoil: return SerpentCoil();
                case Sound.SerpentSlide: return SerpentSlide();
                case Sound.SerpentAbyss: return SerpentAbyss();
                case Sound.SerpentEbb: return SerpentEbb();
                case Sound.SerpentRises: return SerpentRises();
                case Sound.SerpentSwash: return SerpentSwash();
                case Sound.QueenPlant: return QueenPlant();
                case Sound.QueenRay: return QueenRay();
                case Sound.QueenRayBack: return QueenRayBack();
                case Sound.QueenPrism: return QueenPrism();
                case Sound.QueenTone1: return QueenTone(0);
                case Sound.QueenTone2: return QueenTone(1);
                case Sound.QueenTone3: return QueenTone(2);
                case Sound.QueenTone4: return QueenTone(3);
                case Sound.QueenChord: return QueenChord();
                case Sound.QueenHedge: return QueenHedge();
                case Sound.QueenGeode: return QueenGeode();
                case Sound.QueenLeap: return QueenLeap();
                case Sound.QueenPerch: return QueenPerch();
                case Sound.QueenShatter: return QueenShatter();
                case Sound.QueenTurn1: return QueenTurn(0);
                case Sound.QueenTurn2: return QueenTurn(1);
                case Sound.QueenTurn3: return QueenTurn(2);
                case Sound.QueenTurn4: return QueenTurn(3);
                case Sound.AntlionSlide: return AntlionSlide();
                case Sound.AntlionSlump: return AntlionSlump();
                case Sound.AntlionShears: return AntlionShears();
            }
            var parts = new List<Part>();
            float level = 1;
            switch (sound)
            {
                case Sound.Swing:
                    Cut(parts, 0, 0.9f, 11, weight: 0.35f, bright: 0.62f);
                    level = 0.55f;
                    break;
                case Sound.Hit:
                    parts.Add(Tone(Wave.Square, 0, 0.12f, 170, 55, 0.8f, decay: 5));
                    parts.Add(Noise(0, 0.05f, 0.6f, 0.5f, decay: 8));
                    level = 0.8f;
                    break;
                case Sound.Crit:
                    parts.Add(Tone(Wave.Square, 0, 0.12f, 170, 55, 0.8f, decay: 5));
                    parts.Add(Noise(0, 0.05f, 0.6f, 0.5f, decay: 8));
                    parts.Add(Tone(Wave.Pulse, 0.02f, 0.06f, 1320, 660, 0.3f, decay: 6));
                    parts.Add(Swish(0.01f, 0.14f, 0.7f, 3800, 5200, 1100, 13, q: 1.2f, crest: 0.12f));
                    level = 0.9f;
                    break;
                case Sound.Hurt:
                    parts.Add(Tone(Wave.Saw, 0, 0.2f, 260, 110, 0.8f, decay: 3));
                    parts.Add(Noise(0, 0.1f, 0.5f, 0.3f, decay: 5));
                    break;
                case Sound.Dig:
                    parts.Add(Noise(0, 0.09f, 1, 0.35f, decay: 5));
                    parts.Add(Tone(Wave.Triangle, 0, 0.08f, 150, 70, 0.6f, decay: 6));
                    level = 0.6f;
                    break;
                case Sound.Break:
                    parts.Add(Noise(0, 0.12f, 1, 0.3f, decay: 4));
                    parts.Add(Noise(0.06f, 0.12f, 0.7f, 0.25f, decay: 4, seed: 2));
                    parts.Add(Noise(0.14f, 0.2f, 0.5f, 0.2f, decay: 4, seed: 3));
                    parts.Add(Tone(Wave.Triangle, 0, 0.3f, 110, 50, 0.5f, decay: 3));
                    level = 0.8f;
                    break;
                case Sound.Pickup:
                    parts.Add(Tone(Wave.Pulse, 0, 0.07f, 880, 880, 0.5f, decay: 1.5f));
                    parts.Add(Tone(Wave.Pulse, 0.07f, 0.1f, 1320, 1320, 0.5f, decay: 2));
                    level = 0.6f;
                    break;
                case Sound.Place:
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 260, 150, 0.8f, decay: 6));
                    parts.Add(Noise(0, 0.03f, 0.4f, 0.6f, decay: 6));
                    level = 0.7f;
                    break;
                case Sound.Craft:
                    Arpeggio(parts, Wave.Pulse, 0.07f, 0.1f, 0.4f, 523, 659, 784, 1047);
                    level = 0.6f;
                    break;
                case Sound.Click:
                    parts.Add(Tone(Wave.Pulse, 0, 0.04f, 1200, 1100, 0.3f, decay: 6));
                    level = 0.4f;
                    break;
                case Sound.UiOpen:
                    parts.Add(Noise(0, 0.12f, 0.5f, 0.55f, attack: 0.02f, decay: 4, seed: 71));
                    parts.Add(Tone(Wave.Triangle, 0, 0.13f, 330, 520, 0.45f, attack: 0.01f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.1f, 784, 784, 0.18f, decay: 5));
                    level = 0.4f;
                    break;
                case Sound.UiClose:
                    parts.Add(Noise(0, 0.08f, 0.45f, 0.55f, attack: 0.005f, decay: 5, seed: 72));
                    parts.Add(Tone(Wave.Triangle, 0, 0.09f, 480, 280, 0.45f, decay: 4));
                    level = 0.35f;
                    break;
                case Sound.UiHover:
                    parts.Add(Tone(Wave.Sine, 0, 0.025f, 1900, 1800, 0.3f, attack: 0.001f, decay: 9));
                    level = 0.18f;
                    break;
                case Sound.UiConfirm:
                    parts.Add(Tone(Wave.Triangle, 0, 0.06f, 520, 380, 0.6f, attack: 0.001f, decay: 7));
                    parts.Add(Tone(Wave.Pulse, 0, 0.035f, 1560, 1480, 0.22f, decay: 8));
                    parts.Add(Noise(0, 0.02f, 0.3f, 0.7f, decay: 9, seed: 73));
                    level = 0.4f;
                    break;
                case Sound.UiCancel:
                    parts.Add(Tone(Wave.Pulse, 0, 0.05f, 880, 860, 0.35f, decay: 5));
                    parts.Add(Tone(Wave.Pulse, 0.05f, 0.07f, 587, 570, 0.35f, decay: 5));
                    level = 0.35f;
                    break;
                case Sound.UiFail:
                    parts.Add(Tone(Wave.Square, 0, 0.16f, 150, 120, 0.5f, attack: 0.003f, decay: 3, vibrato: 0.08f, vibratoRate: 30));
                    parts.Add(Tone(Wave.Square, 0.08f, 0.1f, 140, 110, 0.4f, decay: 4));
                    level = 0.45f;
                    break;
                case Sound.Hammer:
                    parts.Add(Tone(Wave.Pulse, 0, 0.05f, 1700, 1550, 0.45f, decay: 9));
                    parts.Add(Tone(Wave.Triangle, 0, 0.09f, 420, 300, 0.5f, decay: 6));
                    parts.Add(Noise(0, 0.025f, 0.3f, 0.8f, decay: 9));
                    level = 0.45f;
                    break;
                case Sound.Hiss:
                    parts.Add(Noise(0, 0.55f, 0.8f, 0.9f, attack: 0.04f, decay: 2.2f, seed: 41));
                    parts.Add(Noise(0.05f, 0.4f, 0.4f, 0.97f, attack: 0.08f, decay: 3, seed: 42));
                    parts.Add(Tone(Wave.Saw, 0, 0.45f, 1900, 1300, 0.12f, decay: 2, vibrato: 0.06f, vibratoRate: 31));
                    level = 0.6f;
                    break;
                case Sound.Squelch:
                    parts.Add(Noise(0, 0.16f, 0.9f, 0.3f, attack: 0.004f, decay: 5, seed: 43));
                    parts.Add(Tone(Wave.Sine, 0, 0.14f, 420, 150, 0.5f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0.07f, 0.1f, 260, 520, 0.25f, decay: 5));
                    level = 0.6f;
                    break;
                case Sound.Twang:
                    parts.Add(Tone(Wave.Triangle, 0, 0.5f, 330, 247, 0.7f, decay: 3.5f, vibrato: 0.03f, vibratoRate: 9));
                    parts.Add(Tone(Wave.Sine, 0, 0.35f, 660, 494, 0.25f, decay: 5));
                    parts.Add(Noise(0, 0.03f, 0.4f, 0.8f, decay: 8, seed: 46));
                    level = 0.6f;
                    break;
                case Sound.Skitter:
                    parts.Add(Noise(0, 0.025f, 0.7f, 0.9f, decay: 8, seed: 44));
                    parts.Add(Tone(Wave.Square, 0, 0.02f, 2400, 1800, 0.25f, decay: 8));
                    parts.Add(Noise(0.05f, 0.02f, 0.5f, 0.92f, decay: 8, seed: 45));
                    level = 0.35f;
                    break;
                case Sound.Trample:
                    parts.Add(Noise(0, 0.2f, 0.55f, 0.35f, decay: 3, seed: 7));
                    parts.Add(Tone(Wave.Triangle, 0, 0.13f, 170, 85, 0.5f, decay: 5));
                    level = 0.55f;
                    break;
                case Sound.Shoot:
                    parts.Add(Tone(Wave.Triangle, 0, 0.14f, 720, 250, 0.7f, decay: 4));
                    parts.Add(Noise(0, 0.06f, 0.35f, 0.7f, decay: 6));
                    level = 0.6f;
                    break;
                case Sound.GunShot:
                    // A dry crack, a knock under it and a short hiss after.
                    parts.Add(Noise(0, 0.03f, 1, 0.75f, attack: 0.001f, decay: 7, seed: 71));
                    parts.Add(Noise(0.008f, 0.13f, 0.4f, 0.3f, decay: 6, seed: 72));
                    parts.Add(Tone(Wave.Triangle, 0, 0.07f, 420, 110, 0.7f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.09f, 150, 60, 0.5f, decay: 4));
                    level = 0.55f;
                    break;
                case Sound.FlaskThrow:
                case Sound.FlaskBreak:
                case Sound.FlaskSpill:
                case Sound.FlaskMix:
                case Sound.FlaskBlast:
                case Sound.FlaskAid:
                case Sound.FlaskBoil:
                case Sound.GrandCircle:
                    level = AlchemistSound(sound, parts); break;
                case Sound.LongShot:
                    parts.Add(Noise(0, 0.035f, 1, 0.8f, attack: 0.001f, decay: 6, seed: 74));
                    parts.Add(Noise(0.01f, 0.24f, 0.7f, 0.22f, decay: 5, seed: 75));
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 520, 80, 0.8f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.26f, 120, 38, 0.9f, decay: 3.5f));
                    // Its echo off the far walls, twice.
                    parts.Add(Noise(0.2f, 0.3f, 0.22f, 0.14f, attack: 0.03f, decay: 3, seed: 76));
                    parts.Add(Noise(0.42f, 0.34f, 0.12f, 0.1f, attack: 0.05f, decay: 3, seed: 77));
                    level = 0.75f;
                    break;
                case Sound.TurretShot:
                case Sound.TurretMortar:
                case Sound.TurretScatter:
                case Sound.TurretSiege:
                case Sound.ShellWhistle:
                case Sound.ShellBurst:
                case Sound.TurretUp:
                case Sound.TurretDown:
                    return BatterySound(sound);
                case Sound.GunReload:
                {
                    // Broken open, the empties falling, three pairs pushed in and the snap that shuts it: on the beats
                    // of HeroArt.Reloading (the kick is over 0.2 s after the last round).
                    void Click(float at, float high, float loud)
                    {
                        parts.Add(Tone(Wave.Pulse, at, 0.022f, high, high * 0.8f, 0.4f * loud, decay: 8));
                        parts.Add(Noise(at, 0.02f, 0.5f * loud, 0.85f, decay: 8, seed: 73 + (int)(at * 40)));
                    }
                    Click(0.27f, 1500, 0.9f);
                    Click(0.3f, 950, 0.7f);
                    for (int i = 0; i < 4; i++) parts.Add(Tone(Wave.Sine, 0.4f + i * 0.035f, 0.06f, 2900 - i * 260, 2700 - i * 260, 0.14f, decay: 6));
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.63f + i * 0.195f;
                        parts.Add(Noise(at - 0.03f, 0.05f, 0.18f, 0.6f, decay: 3, seed: 81 + i));
                        Click(at, 1150 + i * 90, 0.65f);
                    }
                    Click(1.26f, 1700, 1.1f);
                    parts.Add(Tone(Wave.Triangle, 1.26f, 0.07f, 300, 170, 0.6f, decay: 6));
                    level = 0.4f;
                    break;
                }
                case Sound.CannonFire:
                    parts.Add(Noise(0, 0.05f, 0.9f, 0.5f, attack: 0.001f, decay: 6, seed: 91));
                    parts.Add(Noise(0, 0.34f, 0.9f, 0.1f, attack: 0.002f, decay: 5, seed: 92));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 130, 42, 1, decay: 3.5f));
                    parts.Add(Tone(Wave.Triangle, 0, 0.08f, 260, 90, 0.5f, decay: 5));
                    // The next ball: rolled in, rammed home twice.
                    parts.Add(Noise(0.5f, 0.09f, 0.07f, 0.5f, attack: 0.03f, decay: 2, seed: 93));
                    parts.Add(Tone(Wave.Triangle, 0.63f, 0.07f, 210, 130, 0.2f, decay: 6));
                    parts.Add(Tone(Wave.Triangle, 0.74f, 0.06f, 240, 150, 0.16f, decay: 6));
                    level = 0.8f;
                    break;
                case Sound.ShellFall:
                    // The whistle of what is on its way down, until the blast.
                    parts.Add(Tone(Wave.Sine, 0, 0.55f, 1500, 520, 0.4f, decay: 0.4f, vibrato: 0.01f, vibratoRate: 14));
                    parts.Add(Noise(0.1f, 0.45f, 0.12f, 0.6f, attack: 0.3f, decay: 0.5f, seed: 94));
                    level = 0.35f;
                    break;
                case Sound.Zap:
                    parts.Add(Tone(Wave.Square, 0, 0.18f, 300, 1200, 0.45f, decay: 2, vibrato: 0.05f, vibratoRate: 40));
                    parts.Add(Tone(Wave.Saw, 0, 0.18f, 600, 2400, 0.15f, decay: 2));
                    level = 0.55f;
                    break;
                case Sound.Boom:
                    parts.Add(Noise(0, 0.45f, 1, 0.12f, attack: 0.002f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0, 0.4f, 90, 35, 0.9f, decay: 3));
                    break;
                case Sound.Nova:
                    parts.Add(Tone(Wave.Triangle, 0, 0.35f, 220, 880, 0.5f, decay: 1.5f));
                    parts.Add(Noise(0, 0.35f, 0.3f, 0.2f, attack: 0.1f, decay: 2));
                    level = 0.8f;
                    break;
                case Sound.Buff:
                    Arpeggio(parts, Wave.Triangle, 0.06f, 0.14f, 0.5f, 392, 494, 587, 784);
                    level = 0.7f;
                    break;
                case Sound.Heal:
                    parts.Add(Tone(Wave.Sine, 0, 0.4f, 520, 900, 0.5f, decay: 1, vibrato: 0.06f, vibratoRate: 18));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.35f, 780, 1350, 0.25f, decay: 1.5f));
                    level = 0.6f;
                    break;
                case Sound.Pop:
                    parts.Add(Tone(Wave.Square, 0, 0.16f, 520, 90, 0.6f, decay: 4));
                    parts.Add(Noise(0, 0.05f, 0.3f, 0.5f, decay: 6));
                    level = 0.7f;
                    break;
                case Sound.Down:
                    parts.Add(Tone(Wave.Square, 0, 0.2f, 440, 440, 0.4f, decay: 1.5f));
                    parts.Add(Tone(Wave.Square, 0.2f, 0.2f, 349, 349, 0.4f, decay: 1.5f));
                    parts.Add(Tone(Wave.Square, 0.4f, 0.35f, 262, 247, 0.4f, decay: 2));
                    level = 0.7f;
                    break;
                case Sound.Warning:
                    parts.Add(Tone(Wave.Square, 0, 0.07f, 988, 988, 0.4f, decay: 0.5f));
                    parts.Add(Tone(Wave.Square, 0.12f, 0.07f, 988, 988, 0.4f, decay: 0.5f));
                    level = 0.5f;
                    break;
                case Sound.Roar:
                    parts.Add(Tone(Wave.Saw, 0, 0.9f, 85, 55, 0.8f, attack: 0.08f, decay: 1.5f, vibrato: 0.08f, vibratoRate: 9));
                    parts.Add(Noise(0, 0.9f, 0.6f, 0.08f, attack: 0.1f, decay: 1.5f));
                    break;
                case Sound.Wake:
                    parts.Add(Tone(Wave.Square, 0, 0.4f, 110, 110, 0.5f, decay: 1));
                    parts.Add(Tone(Wave.Square, 0.4f, 0.5f, 104, 98, 0.5f, decay: 1));
                    parts.Add(Tone(Wave.Saw, 0, 0.9f, 55, 49, 0.4f, attack: 0.05f, decay: 1));
                    level = 0.9f;
                    break;
                case Sound.Victory:
                    Arpeggio(parts, Wave.Pulse, 0.1f, 0.12f, 0.4f, 523, 659, 784);
                    parts.Add(Tone(Wave.Pulse, 0.3f, 0.6f, 1047, 1047, 0.45f, decay: 1.5f, vibrato: 0.01f, vibratoRate: 6));
                    level = 0.8f;
                    break;
                case Sound.Harvest:
                    parts.Add(Tone(Wave.Triangle, 0, 0.12f, 660, 660, 0.6f, decay: 4));
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.13f, 990, 990, 0.5f, decay: 4));
                    level = 0.6f;
                    break;
                case Sound.Water:
                    // A soft pour with a few bubbles rising through it.
                    parts.Add(Noise(0, 0.35f, 0.7f, 0.6f, attack: 0.04f, decay: 2.5f, seed: 7));
                    parts.Add(Tone(Wave.Sine, 0.04f, 0.06f, 700, 1100, 0.35f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.06f, 850, 1300, 0.3f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.06f, 760, 1200, 0.25f, decay: 6));
                    level = 0.5f;
                    break;
                case Sound.Eat:
                    // Two crunchy bites and a pleased little rise.
                    parts.Add(Noise(0, 0.05f, 0.8f, 0.35f, decay: 8, seed: 3));
                    parts.Add(Noise(0.12f, 0.05f, 0.8f, 0.35f, decay: 8, seed: 5));
                    parts.Add(Tone(Wave.Square, 0.24f, 0.14f, 440, 660, 0.3f, decay: 3));
                    level = 0.55f;
                    break;
                case Sound.LevelUp:
                    // A bright run up two octaves.
                    Arpeggio(parts, Wave.Square, 0.06f, 0.1f, 0.35f, 392, 523, 659, 784, 1047);
                    parts.Add(Tone(Wave.Triangle, 0.3f, 0.4f, 1568, 1568, 0.3f, decay: 2, vibrato: 0.01f, vibratoRate: 7));
                    level = 0.7f;
                    break;
                case Sound.Cast:
                    // A whip of the rod and a plop.
                    parts.Add(Noise(0, 0.12f, 0.7f, 0.5f, attack: 0.02f, decay: 3, seed: 11));
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.08f, 900, 300, 0.5f, decay: 4));
                    level = 0.5f;
                    break;
                case Sound.Bite:
                    // Two quick bloops: something took it.
                    parts.Add(Tone(Wave.Sine, 0, 0.07f, 300, 700, 0.7f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.07f, 300, 800, 0.7f, decay: 3));
                    level = 0.8f;
                    break;
                case Sound.GruntMale:
                case Sound.GruntFemale:
                {
                    // A voiced "uh": a buzzing fold falling in pitch, its octave under it, a breath of air on top.
                    float low = sound == Sound.GruntMale ? 1 : 1.9f;
                    parts.Add(Tone(Wave.Saw, 0, 0.17f, 150 * low, 105 * low, 0.35f, attack: 0.015f, decay: 3, vibrato: 0.03f, vibratoRate: 30));
                    parts.Add(Tone(Wave.Triangle, 0, 0.17f, 300 * low, 210 * low, 0.3f, attack: 0.015f, decay: 3));
                    parts.Add(Noise(0, 0.1f, 0.15f, 0.4f, attack: 0.01f, decay: 4, seed: 41));
                    level = 0.5f;
                    break;
                }
                case Sound.Heavy:
                    parts.Add(Swish(0, 0.3f, 1, 320, 1500, 300, 21, q: 0.9f, crest: 0.4f));
                    parts.Add(Tone(Wave.Sine, 0.04f, 0.2f, 170, 62, 0.5f, attack: 0.04f, decay: 3));
                    level = 0.7f;
                    break;
                case Sound.BossSwing:
                    // Wider and lower than a player's swing: a great arm and what is in it going by, the air pushed ahead.
                    Cut(parts, 0.02f, 0.95f, 24, weight: 0.85f, bright: 0.7f);
                    parts.Add(Swish(0, 0.3f, 0.5f, 220, 700, 180, 26, q: 0.9f, crest: 0.4f));
                    level = 0.7f;
                    break;
                case Sound.BossPresence:
                    // A swordsman does not roar: two strokes on a war drum and the air going out of the room with them.
                    foreach (float at in new[] { 0f, 0.24f })
                    {
                        float hard = at > 0 ? 1 : 0.7f;
                        parts.Add(Tone(Wave.Sine, at, 0.55f, 105, 44, hard, attack: 0.002f, decay: 3.2f));
                        parts.Add(Tone(Wave.Triangle, at, 0.14f, 190, 80, 0.5f * hard, attack: 0.001f, decay: 6));
                        parts.Add(Noise(at, 0.05f, 0.5f * hard, 0.35f, attack: 0.001f, decay: 8, seed: 27));
                    }
                    parts.Add(Swish(0.2f, 0.75f, 0.7f, 240, 1300, 200, 28, q: 0.8f, crest: 0.22f));
                    level = 0.95f;
                    break;
                case Sound.Thump:
                    parts.Add(Tone(Wave.Square, 0, 0.16f, 120, 40, 0.9f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0, 0.2f, 90, 45, 0.7f, decay: 3));
                    parts.Add(Noise(0, 0.08f, 0.5f, 0.6f, decay: 6, seed: 22));
                    level = 0.95f;
                    break;
                case Sound.Roll:
                    // Shorter and lower than a dash's rush, with a soft landing at the roll's end.
                    parts.Add(Noise(0, 0.24f, 0.6f, 0.22f, attack: 0.04f, decay: 2, seed: 31));
                    parts.Add(Tone(Wave.Triangle, 0, 0.2f, 260, 150, 0.22f, attack: 0.02f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.24f, 0.09f, 110, 60, 0.45f, decay: 5));
                    parts.Add(Noise(0.24f, 0.06f, 0.4f, 0.5f, decay: 7, seed: 32));
                    level = 0.5f;
                    break;
                case Sound.Dodge:
                    // A thin whistle of air sliding up: something missed.
                    parts.Add(Noise(0, 0.12f, 0.35f, 0.15f, attack: 0.02f, decay: 3, seed: 33));
                    parts.Add(Tone(Wave.Sine, 0, 0.14f, 900, 1500, 0.25f, attack: 0.01f, decay: 3));
                    level = 0.4f;
                    break;
                case Sound.Dash:
                    parts.Add(Noise(0, 0.28f, 0.7f, 0.35f, attack: 0.03f, decay: 2.5f, seed: 13));
                    parts.Add(Tone(Wave.Triangle, 0, 0.25f, 180, 620, 0.35f, decay: 2));
                    level = 0.6f;
                    break;
                case Sound.LifePassive:
                    // A quick pluck up a fifth into two bells a fourth apart (G5, C6), and a high glint as they ring out.
                    parts.Add(Tone(Wave.Triangle, 0, 0.07f, 523, 784, 0.3f, decay: 4));
                    Bell(parts, 0.06f, 0.4f, 784, 0.4f);
                    Bell(parts, 0.18f, 0.55f, 1047, 0.42f);
                    parts.Add(Tone(Wave.Triangle, 0.18f, 0.5f, 523, 523, 0.14f, decay: 2.5f));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.3f, 2093, 2093, 0.12f, attack: 0.03f, decay: 3, vibrato: 0.006f, vibratoRate: 9));
                    level = 0.6f;
                    break;
                case Sound.Learn:
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 1047, 1047, 0.45f, decay: 2.5f));
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.6f, 1568, 1568, 0.35f, decay: 2.5f));
                    parts.Add(Tone(Wave.Triangle, 0.12f, 0.6f, 784, 784, 0.15f, decay: 2.5f));
                    level = 0.6f;
                    break;
                case Sound.Story:
                    Arpeggio(parts, Wave.Pulse, 0.09f, 0.11f, 0.35f, 392, 523, 659);
                    parts.Add(Tone(Wave.Pulse, 0.27f, 0.45f, 784, 784, 0.35f, decay: 1.5f, vibrato: 0.01f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Triangle, 0.27f, 0.45f, 392, 392, 0.25f, decay: 1.5f));
                    level = 0.7f;
                    break;
                case Sound.Door:
                    // A short wooden creak, rising, and the latch.
                    parts.Add(Tone(Wave.Saw, 0, 0.22f, 180, 260, 0.25f, attack: 0.02f, decay: 2, vibrato: 0.08f, vibratoRate: 30));
                    parts.Add(Noise(0, 0.03f, 0.35f, 0.6f, decay: 6, seed: 41));
                    level = 0.45f;
                    break;
                case Sound.DoorShut:
                    // A soft wooden thud.
                    parts.Add(Tone(Wave.Triangle, 0, 0.12f, 140, 70, 0.7f, decay: 6));
                    parts.Add(Noise(0, 0.06f, 0.5f, 0.3f, decay: 6, seed: 42));
                    level = 0.5f;
                    break;
                case Sound.Ice:
                    parts.Add(Tone(Wave.Sine, 0, 0.45f, 1800, 2400, 0.3f, decay: 2, vibrato: 0.03f, vibratoRate: 22));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.4f, 2700, 3200, 0.2f, decay: 2.5f));
                    parts.Add(Noise(0, 0.4f, 0.3f, 0.85f, attack: 0.05f, decay: 2.5f, seed: 17));
                    level = 0.5f;
                    break;
                case Sound.Thunder:
                    parts.Add(Noise(0, 1.4f, 1, 0.82f, attack: 0.02f, decay: 1.6f, seed: 31));
                    parts.Add(Noise(0.15f, 1.0f, 0.7f, 0.9f, attack: 0.1f, decay: 2.2f, seed: 32));
                    parts.Add(Tone(Wave.Sine, 0, 0.6f, 60, 35, 0.5f, decay: 2));
                    level = 0.8f;
                    break;
                case Sound.Splash:
                    parts.Add(Noise(0, 0.3f, 1, 0.35f, attack: 0.005f, decay: 4, seed: 12));
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 500, 1200, 0.4f, decay: 3));
                    level = 0.7f;
                    break;
                case Sound.MobArea:
                    parts.Add(Tone(Wave.Sine, 0, 0.14f, 150, 120, 0.8f, attack: 0.01f, decay: 2.5f));
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 300, 240, 0.2f, decay: 4));
                    level = 0.5f;
                    break;
                case Sound.MobDash:
                    parts.Add(Noise(0, 0.07f, 0.8f, 0.5f, attack: 0.004f, decay: 5, seed: 51));
                    parts.Add(Noise(0.09f, 0.07f, 0.8f, 0.5f, attack: 0.004f, decay: 5, seed: 52));
                    parts.Add(Tone(Wave.Saw, 0, 0.16f, 110, 90, 0.2f, decay: 2));
                    level = 0.45f;
                    break;
                case Sound.MobBarrage:
                    parts.Add(Noise(0, 0.07f, 0.9f, 0.95f, attack: 0.002f, decay: 6, seed: 53));
                    parts.Add(Tone(Wave.Square, 0, 0.04f, 2200, 2600, 0.12f, decay: 6));
                    level = 0.4f;
                    break;
                case Sound.MobCall:
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 880, 880, 0.5f, attack: 0.003f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0, 0.4f, 1320, 1318, 0.2f, attack: 0.003f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 2640, 2630, 0.08f, decay: 7));
                    level = 0.45f;
                    break;
                case Sound.Plop:
                    parts.Add(Tone(Wave.Sine, 0, 0.11f, 520, 170, 0.8f, attack: 0.002f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0.06f, 0.08f, 240, 420, 0.3f, decay: 5));
                    parts.Add(Noise(0, 0.05f, 0.35f, 0.4f, decay: 7, seed: 54));
                    level = 0.55f;
                    break;
                case Sound.Ricochet:
                    parts.Add(Tone(Wave.Triangle, 0, 0.16f, 2100, 2500, 0.6f, attack: 0.001f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0, 0.1f, 3300, 3100, 0.25f, decay: 7));
                    level = 0.4f;
                    break;
                case Sound.Blink:
                    parts.Add(Tone(Wave.Sine, 0, 0.18f, 300, 1500, 0.5f, attack: 0.01f, decay: 2));
                    parts.Add(Noise(0, 0.2f, 0.4f, 0.9f, attack: 0.05f, decay: 3, seed: 55));
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.12f, 1500, 500, 0.3f, decay: 4));
                    level = 0.45f;
                    break;
                case Sound.Shatter:
                    parts.Add(Noise(0, 0.22f, 0.9f, 0.96f, attack: 0.001f, decay: 5, seed: 56));
                    parts.Add(Tone(Wave.Sine, 0, 0.08f, 3200, 2400, 0.3f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.04f, 0.1f, 4100, 3000, 0.2f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.09f, 0.12f, 2700, 2000, 0.15f, decay: 6));
                    level = 0.5f;
                    break;
                case Sound.Clang:
                    Clash(parts, 0, 0.7f, 57, ring: 0.4f);
                    level = 0.45f;
                    break;
                case Sound.Daze:
                    parts.Add(Tone(Wave.Sine, 0, 0.22f, 130, 55, 0.9f, attack: 0.002f, decay: 4));
                    parts.Add(Noise(0, 0.14f, 0.7f, 0.3f, decay: 5, seed: 58));
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.25f, 900, 700, 0.15f, decay: 3, vibrato: 0.05f, vibratoRate: 9));
                    level = 0.65f;
                    break;
                case Sound.Implode:
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 220, 60, 0.7f, attack: 0.02f, decay: 2));
                    parts.Add(Noise(0, 0.3f, 0.5f, 0.6f, attack: 0.15f, decay: 2, seed: 59));
                    parts.Add(Tone(Wave.Sine, 0.25f, 0.12f, 90, 45, 0.6f, decay: 5));
                    level = 0.6f;
                    break;
                case Sound.TrapSet:
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 500, 760, 0.5f, attack: 0.004f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0.08f, 0.14f, 1140, 1140, 0.3f, decay: 5));
                    level = 0.4f;
                    break;
                case Sound.TrapSnap:
                    parts.Add(Tone(Wave.Square, 0, 0.05f, 1500, 900, 0.4f, attack: 0.001f, decay: 7));
                    parts.Add(Tone(Wave.Square, 0.07f, 0.05f, 1700, 1000, 0.4f, attack: 0.001f, decay: 7));
                    parts.Add(Noise(0, 0.03f, 0.5f, 0.8f, decay: 8, seed: 60));
                    level = 0.4f;
                    break;
                case Sound.Mend:
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 520, 780, 0.4f, attack: 0.03f, decay: 2.5f, vibrato: 0.02f, vibratoRate: 7));
                    parts.Add(Noise(0, 0.3f, 0.3f, 0.6f, attack: 0.05f, decay: 3, seed: 61));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.25f, 1040, 1300, 0.2f, decay: 3));
                    level = 0.4f;
                    break;
                case Sound.Fuse:
                    // Six beeps over the bomber's 0.9 s, each sooner and higher than the last.
                    float when = 0;
                    for (int i = 0; i < 6; i++)
                    {
                        parts.Add(Tone(Wave.Square, when, 0.05f, 1400 + 160 * i, 1400 + 160 * i, 0.3f, attack: 0.002f, decay: 6));
                        when += 0.24f - 0.035f * i;
                    }
                    level = 0.4f;
                    break;
                case Sound.Burrow:
                    parts.Add(Noise(0, 0.26f, 0.9f, 0.22f, attack: 0.02f, decay: 3, seed: 62));
                    parts.Add(Tone(Wave.Sine, 0, 0.2f, 95, 60, 0.6f, attack: 0.01f, decay: 3));
                    parts.Add(Noise(0.1f, 0.14f, 0.4f, 0.6f, decay: 5, seed: 63));
                    level = 0.55f;
                    break;
                case Sound.Vanish:
                    parts.Add(Noise(0, 0.3f, 0.5f, 0.75f, attack: 0.12f, decay: 3, seed: 64));
                    parts.Add(Tone(Wave.Sine, 0, 0.28f, 420, 110, 0.5f, attack: 0.02f, decay: 2.5f));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.1f, 1900, 2300, 0.1f, decay: 6));
                    level = 0.45f;
                    break;
                case Sound.Sizzle:
                    parts.Add(Noise(0, 0.32f, 0.8f, 0.97f, attack: 0.005f, decay: 3.5f, seed: 65));
                    parts.Add(Noise(0.05f, 0.2f, 0.4f, 0.85f, decay: 4, seed: 66));
                    parts.Add(Tone(Wave.Sine, 0, 0.08f, 300, 160, 0.3f, decay: 5));
                    level = 0.4f;
                    break;
                case Sound.LavaBubble:
                    parts.Add(Tone(Wave.Sine, 0, 0.1f, 140, 330, 0.7f, attack: 0.012f, decay: 2.5f));
                    parts.Add(Noise(0.09f, 0.04f, 0.45f, 0.3f, attack: 0.001f, decay: 7, seed: 71));
                    parts.Add(Tone(Wave.Sine, 0.13f, 0.07f, 210, 470, 0.4f, attack: 0.006f, decay: 3.5f));
                    parts.Add(Noise(0.19f, 0.03f, 0.25f, 0.35f, attack: 0.001f, decay: 7, seed: 72));
                    parts.Add(Noise(0.1f, 0.24f, 0.12f, 0.9f, attack: 0.03f, decay: 4, seed: 73));
                    level = 0.4f;
                    break;
                case Sound.Overheat:
                    parts.Add(Tone(Wave.Saw, 0, 0.55f, 62, 150, 0.5f, attack: 0.3f, decay: 0.6f, vibrato: 0.05f, vibratoRate: 13));
                    parts.Add(Tone(Wave.Sine, 0, 0.55f, 124, 300, 0.3f, attack: 0.35f, decay: 0.5f));
                    parts.Add(Noise(0, 0.6f, 0.45f, 0.93f, attack: 0.4f, decay: 1, seed: 74));
                    parts.Add(Tone(Wave.Sine, 0.52f, 0.3f, 130, 42, 0.9f, attack: 0.004f, decay: 3.5f));
                    parts.Add(Noise(0.52f, 0.12f, 0.6f, 0.25f, decay: 6, seed: 75));
                    parts.Add(Noise(0.55f, 0.45f, 0.35f, 0.96f, attack: 0.01f, decay: 3.5f, seed: 76));
                    Crackle(parts, 0.6f, 0.3f, 4, 0.25f, 77);
                    level = 0.6f;
                    break;
                case Sound.WardenRise: return WardenRise();
                case Sound.WardenCreak: return WardenCreak();
                case Sound.WardenTopple: return WardenTopple();
                case Sound.WardenHeel: return WardenHeel();
                case Sound.WardenRoll: return WardenRoll();
                case Sound.WardenDrag: return WardenDrag();
                case Sound.WardenShatter: return WardenShatter();
                case Sound.PillarRise:
                    // Stone grinding on stone, rising, the floor rumbling under it; it seats with a knock.
                    parts.Add(Noise(0, 0.6f, 0.8f, 0.2f, attack: 0.08f, decay: 0.8f, seed: 81));
                    parts.Add(Tone(Wave.Saw, 0, 0.58f, 44, 78, 0.5f, attack: 0.1f, decay: 0.7f, vibrato: 0.12f, vibratoRate: 23));
                    parts.Add(Tone(Wave.Square, 0.05f, 0.5f, 58, 96, 0.22f, attack: 0.1f, decay: 1, vibrato: 0.2f, vibratoRate: 31));
                    Crackle(parts, 0.05f, 0.5f, 9, 0.3f, 82);
                    parts.Add(Tone(Wave.Sine, 0.58f, 0.16f, 120, 50, 0.8f, attack: 0.003f, decay: 5));
                    parts.Add(Noise(0.58f, 0.2f, 0.4f, 0.35f, decay: 5, seed: 83));
                    level = 0.6f;
                    break;
                case Sound.PillarCrash:
                    // The thud of the body into it, the stone cracking apart, the pieces coming down.
                    parts.Add(Tone(Wave.Sine, 0, 0.42f, 110, 30, 1, attack: 0.002f, decay: 3));
                    parts.Add(Tone(Wave.Square, 0, 0.16f, 150, 46, 0.5f, decay: 5));
                    parts.Add(Noise(0, 0.14f, 1, 0.3f, attack: 0.001f, decay: 5, seed: 84));
                    parts.Add(Noise(0.02f, 0.32f, 0.7f, 0.75f, attack: 0.004f, decay: 3.5f, seed: 85));
                    Crackle(parts, 0.08f, 0.5f, 12, 0.5f, 86);
                    parts.Add(Tone(Wave.Triangle, 0.3f, 0.1f, 170, 80, 0.45f, decay: 6));
                    parts.Add(Tone(Wave.Triangle, 0.44f, 0.09f, 210, 100, 0.35f, decay: 6));
                    parts.Add(Tone(Wave.Triangle, 0.55f, 0.08f, 150, 70, 0.25f, decay: 6));
                    parts.Add(Noise(0.3f, 0.4f, 0.3f, 0.5f, attack: 0.02f, decay: 2.5f, seed: 87));
                    level = 0.95f;
                    break;
                case Sound.CoreExposed:
                    // A crack of stone, then glass singing: three partials that do not quite agree, shimmering.
                    parts.Add(Noise(0, 0.05f, 0.5f, 0.6f, attack: 0.001f, decay: 7, seed: 88));
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.9f, 1245, 1240, 0.5f, attack: 0.004f, decay: 2.2f, vibrato: 0.006f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.8f, 1868, 1860, 0.32f, attack: 0.004f, decay: 2.6f, vibrato: 0.008f, vibratoRate: 7.5f));
                    parts.Add(Tone(Wave.Sine, 0.04f, 0.65f, 2795, 2780, 0.2f, attack: 0.004f, decay: 3.2f));
                    parts.Add(Tone(Wave.Triangle, 0.02f, 0.5f, 622, 620, 0.22f, attack: 0.01f, decay: 2.5f));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.6f, 3320, 3300, 0.1f, attack: 0.1f, decay: 2));
                    parts.Add(Noise(0.02f, 0.3f, 0.12f, 0.97f, attack: 0.002f, decay: 4, seed: 89));
                    level = 0.5f;
                    break;
                case Sound.VeinCrunch:
                    // Two bites: rock giving way under the teeth, crystal snapping bright on top.
                    parts.Add(Noise(0, 0.09f, 1, 0.4f, attack: 0.002f, decay: 4, seed: 90));
                    parts.Add(Tone(Wave.Square, 0, 0.08f, 190, 70, 0.5f, decay: 5));
                    parts.Add(Noise(0.01f, 0.05f, 0.5f, 0.93f, attack: 0.001f, decay: 6, seed: 91));
                    parts.Add(Noise(0.13f, 0.12f, 1, 0.45f, attack: 0.002f, decay: 4, seed: 92));
                    parts.Add(Tone(Wave.Square, 0.13f, 0.1f, 150, 55, 0.6f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0.14f, 0.12f, 2600, 2100, 0.2f, attack: 0.001f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.17f, 0.1f, 3400, 3000, 0.14f, attack: 0.001f, decay: 7));
                    Crackle(parts, 0.02f, 0.26f, 8, 0.4f, 93);
                    level = 0.7f;
                    break;
                case Sound.Enrage:
                    // A roar from the chest: a low saw swelling fast and falling, rough with a slow flutter, breath over it.
                    parts.Add(Tone(Wave.Saw, 0, 0.5f, 96, 58, 0.8f, attack: 0.05f, decay: 1.4f, vibrato: 0.09f, vibratoRate: 17));
                    parts.Add(Tone(Wave.Square, 0, 0.45f, 143, 84, 0.3f, attack: 0.05f, decay: 1.8f, vibrato: 0.12f, vibratoRate: 21));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 48, 30, 0.6f, attack: 0.03f, decay: 1.2f));
                    parts.Add(Noise(0, 0.46f, 0.5f, 0.55f, attack: 0.06f, decay: 1.8f, seed: 94));
                    parts.Add(Noise(0.02f, 0.3f, 0.2f, 0.9f, attack: 0.05f, decay: 3, seed: 95));
                    level = 0.85f;
                    break;
                case Sound.SandDrag:
                    // 0.6 s: the slide (mid hiss swelling), finer grains over it, a low drag under it, grains ticking.
                    parts.Add(Noise(0, 0.6f, 0.8f, 0.45f, attack: 0.22f, decay: 1.6f, seed: 101));
                    parts.Add(Noise(0.04f, 0.5f, 0.45f, 0.93f, attack: 0.25f, decay: 2.2f, seed: 102));
                    parts.Add(Noise(0, 0.55f, 0.5f, 0.08f, attack: 0.15f, decay: 1.4f, seed: 103));
                    for (int i = 0; i < 9; i++)
                        parts.Add(Noise(0.08f + i * 0.052f + i % 3 * 0.011f, 0.018f, 0.22f - 0.012f * i, 0.85f, attack: 0.001f, decay: 7, seed: 104 + i));
                    level = 0.5f;
                    break;
                case Sound.WaveRush:
                    // 0.9 s: the roar coming (low noise and a rumble rising), the crest going by (foam hiss at 0.5 s),
                    // the wash after it.
                    parts.Add(Noise(0, 0.9f, 0.9f, 0.12f, attack: 0.5f, decay: 1.3f, seed: 115));
                    parts.Add(Tone(Wave.Sine, 0, 0.75f, 58, 104, 0.45f, attack: 0.45f, decay: 1, vibrato: 0.05f, vibratoRate: 7));
                    parts.Add(Noise(0.1f, 0.8f, 0.6f, 0.5f, attack: 0.42f, decay: 2, seed: 116));
                    parts.Add(Noise(0.42f, 0.48f, 0.55f, 0.95f, attack: 0.1f, decay: 3, seed: 117));
                    parts.Add(Tone(Wave.Sine, 0.5f, 0.25f, 120, 60, 0.4f, attack: 0.01f, decay: 3));
                    Crackle(parts, 0.55f, 0.3f, 5, 0.18f, 118);
                    level = 0.7f;
                    break;
                case Sound.ThreadCut:
                    // The blade's tick, and the strand ringing short and high, a little flat of itself.
                    parts.Add(Noise(0, 0.02f, 0.5f, 0.9f, attack: 0.001f, decay: 8, seed: 121));
                    parts.Add(Tone(Wave.Triangle, 0.005f, 0.16f, 932, 880, 0.7f, attack: 0.001f, decay: 5, vibrato: 0.012f, vibratoRate: 38));
                    parts.Add(Tone(Wave.Sine, 0.005f, 0.1f, 1864, 1760, 0.25f, attack: 0.001f, decay: 6));
                    level = 0.45f;
                    break;
                case Sound.ThreadSnap:
                    // A crack as it parts, the pitch dropping out of it at once, and the ends whipping back.
                    parts.Add(Noise(0, 0.03f, 1, 0.95f, attack: 0.0005f, decay: 6, seed: 122));
                    parts.Add(Tone(Wave.Saw, 0, 0.07f, 2600, 420, 0.6f, attack: 0.0005f, decay: 5));
                    parts.Add(Tone(Wave.Triangle, 0.02f, 0.2f, 620, 150, 0.5f, attack: 0.002f, decay: 4, vibrato: 0.05f, vibratoRate: 27));
                    parts.Add(Noise(0.05f, 0.14f, 0.35f, 0.8f, attack: 0.03f, decay: 4, seed: 123));
                    parts.Add(Tone(Wave.Sine, 0.01f, 0.05f, 3600, 3000, 0.2f, attack: 0.0005f, decay: 7));
                    level = 0.65f;
                    break;
                case Sound.Tunnel:
                    // 0.5 s: the ground torn open, loose earth thrown, and the rumble going down and away.
                    parts.Add(Noise(0, 0.22f, 1, 0.25f, attack: 0.012f, decay: 3, seed: 124));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 104, 44, 0.75f, attack: 0.012f, decay: 2));
                    parts.Add(Tone(Wave.Saw, 0.04f, 0.44f, 62, 38, 0.3f, attack: 0.05f, decay: 2.2f, vibrato: 0.14f, vibratoRate: 19));
                    parts.Add(Noise(0.1f, 0.4f, 0.5f, 0.1f, attack: 0.06f, decay: 2.2f, seed: 125));
                    parts.Add(Noise(0.06f, 0.22f, 0.3f, 0.7f, attack: 0.01f, decay: 4, seed: 126));
                    Crackle(parts, 0.05f, 0.3f, 6, 0.3f, 127);
                    level = 0.65f;
                    break;
                case Sound.CrystalChime:
                    // 0.5 s: the strike, then the note with its octave and a bell's high partial, a soft body under it.
                    parts.Add(Noise(0, 0.02f, 0.25f, 0.95f, attack: 0.0005f, decay: 8, seed: 131));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 1320, 1318, 0.6f, attack: 0.002f, decay: 3.2f, vibrato: 0.003f, vibratoRate: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.42f, 2640, 2636, 0.26f, attack: 0.002f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 3643, 3638, 0.16f, attack: 0.001f, decay: 5));
                    parts.Add(Tone(Wave.Triangle, 0, 0.36f, 660, 659, 0.2f, attack: 0.004f, decay: 3.5f));
                    parts.Add(Tone(Wave.Sine, 0.04f, 0.46f, 1984, 1976, 0.1f, attack: 0.05f, decay: 2.5f));
                    level = 0.45f;
                    break;
                case Sound.CrystalShatter:
                    // The crack, the body giving way, and the pieces ringing as they scatter, each lower and later.
                    parts.Add(Noise(0, 0.05f, 1, 0.95f, attack: 0.0005f, decay: 5, seed: 132));
                    parts.Add(Noise(0, 0.16f, 0.6f, 0.6f, attack: 0.001f, decay: 4, seed: 133));
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 170, 70, 0.5f, attack: 0.001f, decay: 4));
                    for (int i = 0; i < 7; i++)
                    {
                        float pitch = 4200 - i * 330 + i % 2 * 240;
                        parts.Add(Tone(Wave.Sine, 0.015f + i * 0.045f + i % 3 * 0.012f, 0.16f, pitch, pitch * 0.97f, 0.3f - i * 0.03f, attack: 0.001f, decay: 5));
                    }
                    parts.Add(Noise(0.08f, 0.4f, 0.2f, 0.97f, attack: 0.02f, decay: 3, seed: 134));
                    Crackle(parts, 0.04f, 0.3f, 6, 0.3f, 135);
                    level = 0.7f;
                    break;
                case Sound.EggCrack:
                    // A dry shell giving: two ticks and a short creak between them.
                    parts.Add(Noise(0, 0.025f, 0.9f, 0.85f, attack: 0.0005f, decay: 7, seed: 136));
                    parts.Add(Tone(Wave.Triangle, 0.01f, 0.07f, 1150, 760, 0.35f, attack: 0.002f, decay: 4, vibrato: 0.06f, vibratoRate: 60));
                    parts.Add(Noise(0.075f, 0.04f, 1, 0.7f, attack: 0.0005f, decay: 6, seed: 137));
                    parts.Add(Tone(Wave.Sine, 0.075f, 0.06f, 2400, 2000, 0.18f, attack: 0.001f, decay: 6));
                    level = 0.45f;
                    break;
                case Sound.EggHatch:
                    // The shell bursting, something wet coming out of it, and the young one's quick chitter.
                    parts.Add(Noise(0, 0.06f, 1, 0.85f, attack: 0.0005f, decay: 5, seed: 138));
                    Crackle(parts, 0.01f, 0.14f, 4, 0.5f, 139);
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.2f, 230, 95, 0.55f, attack: 0.01f, decay: 3));
                    parts.Add(Noise(0.04f, 0.22f, 0.5f, 0.16f, attack: 0.02f, decay: 3, seed: 140));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.1f, 3000, 2500, 0.14f, attack: 0.001f, decay: 6));
                    for (int i = 0; i < 6; i++)
                        parts.Add(Tone(Wave.Square, 0.24f + i * 0.038f, 0.022f, 1350 + i % 3 * 260, 1750 + i % 2 * 300, 0.22f, attack: 0.001f, decay: 4));
                    level = 0.6f;
                    break;
                case Sound.BannerPlant:
                    // The pole driven in (a thud in the ground and the knock of the wood), then the cloth cracking out twice.
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 128, 40, 1, attack: 0.002f, decay: 3.5f));
                    parts.Add(Noise(0, 0.12f, 0.8f, 0.22f, attack: 0.001f, decay: 5, seed: 141));
                    parts.Add(Tone(Wave.Triangle, 0, 0.07f, 330, 210, 0.5f, attack: 0.001f, decay: 5));
                    parts.Add(Noise(0.14f, 0.13f, 0.5f, 0.55f, attack: 0.035f, decay: 4, seed: 142));
                    parts.Add(Noise(0.15f, 0.03f, 0.35f, 0.9f, attack: 0.02f, decay: 5, seed: 143));
                    parts.Add(Noise(0.3f, 0.22f, 0.4f, 0.5f, attack: 0.05f, decay: 3.5f, seed: 144));
                    parts.Add(Noise(0.33f, 0.03f, 0.25f, 0.9f, attack: 0.015f, decay: 5, seed: 145));
                    level = 0.8f;
                    break;
                case Sound.BannerFall:
                    // The pole breaking, the cloth coming down through the air, and it all landing.
                    parts.Add(Noise(0, 0.05f, 1, 0.8f, attack: 0.0005f, decay: 5, seed: 146));
                    parts.Add(Tone(Wave.Saw, 0, 0.1f, 560, 130, 0.5f, attack: 0.001f, decay: 4));
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.06f, 300, 170, 0.35f, attack: 0.001f, decay: 5));
                    parts.Add(Noise(0.08f, 0.32f, 0.45f, 0.5f, attack: 0.2f, decay: 1.5f, seed: 147));
                    parts.Add(Tone(Wave.Sine, 0.38f, 0.22f, 105, 42, 0.9f, attack: 0.003f, decay: 4));
                    parts.Add(Noise(0.38f, 0.16f, 0.6f, 0.3f, attack: 0.002f, decay: 4, seed: 148));
                    parts.Add(Tone(Wave.Triangle, 0.43f, 0.06f, 260, 180, 0.3f, attack: 0.001f, decay: 5));
                    level = 0.75f;
                    break;
                case Sound.WarHorn:
                    // A second: a low note swelling, then the fourth above it held and dying away, breath in both.
                    parts.Add(Tone(Wave.Saw, 0, 0.36f, 143, 147, 0.5f, attack: 0.1f, decay: 0.6f, vibrato: 0.006f, vibratoRate: 5));
                    parts.Add(Tone(Wave.Triangle, 0, 0.36f, 147, 147, 0.5f, attack: 0.08f, decay: 0.5f));
                    parts.Add(Tone(Wave.Square, 0, 0.36f, 294, 294, 0.1f, attack: 0.12f, decay: 0.8f));
                    parts.Add(Tone(Wave.Saw, 0.32f, 0.68f, 192, 196, 0.6f, attack: 0.06f, decay: 1.5f, vibrato: 0.008f, vibratoRate: 5.5f));
                    parts.Add(Tone(Wave.Triangle, 0.32f, 0.68f, 196, 196, 0.55f, attack: 0.05f, decay: 1.3f));
                    parts.Add(Tone(Wave.Square, 0.32f, 0.6f, 392, 392, 0.12f, attack: 0.1f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.32f, 0.68f, 98, 98, 0.35f, attack: 0.05f, decay: 1.4f));
                    parts.Add(Noise(0, 1, 0.12f, 0.3f, attack: 0.1f, decay: 1.2f, seed: 149));
                    level = 0.8f;
                    break;
                case Sound.ArrowRain:
                    // 0.8 s: the flight coming down (whistles falling in pitch, a hiss swelling) and the heads striking.
                    parts.Add(Noise(0, 0.6f, 0.4f, 0.93f, attack: 0.3f, decay: 1.5f, seed: 150));
                    for (int i = 0; i < 12; i++)
                    {
                        float at = i * 0.045f + i % 3 * 0.013f;
                        float pitch = 2500 + i % 4 * 260 - i * 30;
                        parts.Add(Tone(Wave.Sine, at, 0.13f, pitch, pitch * 0.52f, 0.2f, attack: 0.03f, decay: 2));
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        float at = 0.26f + i * 0.05f + i % 2 * 0.014f;
                        parts.Add(Noise(at, 0.035f, 0.6f - i * 0.03f, 0.4f, attack: 0.0005f, decay: 6, seed: 151 + i));
                        parts.Add(Tone(Wave.Triangle, at, 0.04f, 250 + i % 3 * 50, 150, 0.3f, attack: 0.001f, decay: 6));
                    }
                    level = 0.65f;
                    break;
                case Sound.CloneSplit:
                    // 0.6 s: a breath drawn in, then one voice sliding apart into three.
                    parts.Add(Noise(0, 0.22f, 0.5f, 0.85f, attack: 0.18f, decay: 0.5f, seed: 160));
                    parts.Add(Tone(Wave.Sine, 0.16f, 0.44f, 440, 262, 0.4f, attack: 0.01f, decay: 2.5f, vibrato: 0.012f, vibratoRate: 7));
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.42f, 440, 554, 0.36f, attack: 0.01f, decay: 2.5f, vibrato: 0.012f, vibratoRate: 9));
                    parts.Add(Tone(Wave.Triangle, 0.2f, 0.4f, 440, 880, 0.3f, attack: 0.01f, decay: 2.5f, vibrato: 0.012f, vibratoRate: 11));
                    parts.Add(Noise(0.16f, 0.3f, 0.3f, 0.93f, attack: 0.005f, decay: 4, seed: 161));
                    level = 0.6f;
                    break;
                case Sound.CloneBreak:
                    // 0.4 s: thin glass giving (high partials that do not agree), and the breath going out of it.
                    parts.Add(Noise(0, 0.05f, 0.7f, 0.95f, attack: 0.0005f, decay: 7, seed: 162));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 2110, 2090, 0.34f, attack: 0.001f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0.012f, 0.26f, 3170, 3130, 0.26f, attack: 0.001f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.22f, 4230, 4200, 0.16f, attack: 0.001f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.35f, 920, 300, 0.22f, attack: 0.03f, decay: 3, vibrato: 0.02f, vibratoRate: 8));
                    parts.Add(Noise(0.05f, 0.33f, 0.28f, 0.6f, attack: 0.04f, decay: 3.5f, seed: 163));
                    level = 0.5f;
                    break;
                case Sound.PuddleZap:
                    // 0.45 s: the crack, the buzz through the water, the hiss after.
                    parts.Add(Noise(0, 0.04f, 0.9f, 0.97f, attack: 0.0005f, decay: 5, seed: 164));
                    parts.Add(Tone(Wave.Square, 0, 0.34f, 118, 96, 0.34f, attack: 0.002f, decay: 2.2f, vibrato: 0.25f, vibratoRate: 53));
                    parts.Add(Tone(Wave.Saw, 0, 0.2f, 1900, 420, 0.24f, attack: 0.001f, decay: 4));
                    Crackle(parts, 0.03f, 0.3f, 7, 0.55f, 165);
                    parts.Add(Noise(0.1f, 0.35f, 0.3f, 0.5f, attack: 0.02f, decay: 3.5f, seed: 166));
                    level = 0.6f;
                    break;
                case Sound.HandGrab:
                    // 0.5 s: out of the water (a splash, a gulp from below), then the hand shutting.
                    parts.Add(Noise(0, 0.22f, 0.7f, 0.45f, attack: 0.004f, decay: 4, seed: 167));
                    parts.Add(Noise(0.02f, 0.16f, 0.35f, 0.9f, attack: 0.01f, decay: 5, seed: 168));
                    parts.Add(Tone(Wave.Sine, 0, 0.16f, 150, 320, 0.4f, attack: 0.004f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.12f, 240, 82, 0.6f, attack: 0.002f, decay: 4));
                    parts.Add(Noise(0.2f, 0.05f, 0.5f, 0.3f, attack: 0.001f, decay: 6, seed: 169));
                    parts.Add(Noise(0.26f, 0.24f, 0.22f, 0.5f, attack: 0.01f, decay: 4, seed: 170));
                    level = 0.6f;
                    break;
                case Sound.Rewind:
                    // 1 s: everything backward — notes that swell to their start and stop dead, ticks coming faster,
                    // the pitch wound up like a tape, and the click it ends on.
                    parts.Add(Tone(Wave.Triangle, 0, 0.92f, 190, 1250, 0.3f, attack: 0.85f, decay: 0, vibrato: 0.05f, vibratoRate: 15));
                    parts.Add(Tone(Wave.Saw, 0, 0.92f, 95, 640, 0.14f, attack: 0.88f, decay: 0, vibrato: 0.06f, vibratoRate: 19));
                    for (int i = 0; i < 4; i++)
                    {
                        float at = i * 0.21f;
                        float pitch = 392 * (float)Math.Pow(1.26, i);
                        parts.Add(Tone(Wave.Sine, at, 0.2f, pitch, pitch, 0.3f, attack: 0.19f, decay: 0));
                    }
                    for (int i = 0; i < 11; i++)
                    {
                        float at = 0.9f * (1 - (float)Math.Pow(0.78, i)) / (1 - (float)Math.Pow(0.78, 11));
                        parts.Add(Tone(Wave.Square, at, 0.018f, i % 2 == 0 ? 2100 : 1500, 1400, 0.16f, attack: 0.0005f, decay: 5));
                    }
                    parts.Add(Noise(0.2f, 0.72f, 0.2f, 0.9f, attack: 0.7f, decay: 0, seed: 171));
                    parts.Add(Noise(0.92f, 0.06f, 0.6f, 0.6f, attack: 0.0005f, decay: 7, seed: 172));
                    parts.Add(Tone(Wave.Sine, 0.92f, 0.08f, 300, 120, 0.5f, attack: 0.001f, decay: 5));
                    level = 0.6f;
                    break;
                case Sound.GateWarp:
                    // 0.55 s: a hum that dips going in and lifts coming out, a shimmer over it.
                    parts.Add(Tone(Wave.Sine, 0, 0.28f, 150, 84, 0.6f, attack: 0.03f, decay: 0.8f, vibrato: 0.04f, vibratoRate: 24));
                    parts.Add(Tone(Wave.Sine, 0.24f, 0.31f, 84, 190, 0.55f, attack: 0.03f, decay: 2.5f, vibrato: 0.04f, vibratoRate: 24));
                    parts.Add(Tone(Wave.Triangle, 0, 0.55f, 302, 371, 0.18f, attack: 0.08f, decay: 2, vibrato: 0.03f, vibratoRate: 31));
                    parts.Add(Tone(Wave.Sine, 0.24f, 0.3f, 1320, 1980, 0.12f, attack: 0.02f, decay: 4));
                    parts.Add(Noise(0, 0.5f, 0.2f, 0.25f, attack: 0.2f, decay: 2, seed: 173));
                    level = 0.6f;
                    break;
                case Sound.StarFall:
                    // 0.6 s: the air torn on the way down, the small burst, its pieces after.
                    parts.Add(Swish(0, 0.32f, 0.8f, 4200, 3400, 900, 173, q: 2.8f, crest: 0.6f));
                    parts.Add(Noise(0.3f, 0.14f, 0.8f, 0.35f, attack: 0.001f, decay: 5, seed: 174));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.2f, 210, 62, 0.7f, attack: 0.002f, decay: 4));
                    Splinters(parts, 0.31f, 0.2f, 6, 0.4f, 2300, 175);
                    level = 0.6f;
                    break;
                case Sound.GravityFlip:
                    // 0.9 s: the floor's weight going out from under (down), a held breath, and back the other way.
                    parts.Add(Tone(Wave.Sine, 0, 0.42f, 96, 40, 0.8f, attack: 0.03f, decay: 1.2f));
                    parts.Add(Tone(Wave.Sine, 0.4f, 0.5f, 40, 124, 0.8f, attack: 0.12f, decay: 2.2f));
                    parts.Add(Tone(Wave.Triangle, 0.4f, 0.5f, 80, 248, 0.2f, attack: 0.15f, decay: 2.5f, vibrato: 0.03f, vibratoRate: 6));
                    parts.Add(Noise(0, 0.9f, 0.45f, 0.04f, attack: 0.3f, decay: 1.5f, seed: 175));
                    parts.Add(Noise(0.4f, 0.12f, 0.3f, 0.2f, attack: 0.002f, decay: 5, seed: 176));
                    level = 0.7f;
                    break;
                case Sound.FinisherGather:
                    // 1.4 s, loudest at its very end and cut there (the release lands on it): air drawn in, a low
                    // swell climbing an octave under it, a thin tone climbing over it, and a pulse that quickens
                    // like a heart as it fills. Each layer comes in later than the last, so it gathers rather than
                    // just fading up.
                    parts.Add(Tone(Wave.Sine, 0, 1.4f, 46, 92, 0.75f, attack: 1.38f, decay: 0));
                    parts.Add(Tone(Wave.Saw, 0.25f, 1.15f, 69, 138, 0.2f, attack: 1.13f, decay: 0, vibrato: 0.025f, vibratoRate: 9));
                    parts.Add(Tone(Wave.Triangle, 0.55f, 0.85f, 277, 554, 0.16f, attack: 0.84f, decay: 0, vibrato: 0.012f, vibratoRate: 13));
                    parts.Add(Tone(Wave.Sine, 0.85f, 0.55f, 831, 1661, 0.1f, attack: 0.54f, decay: 0));
                    parts.Add(Noise(0, 1.4f, 0.3f, 0.35f, attack: 1.38f, decay: 0, seed: 177));
                    parts.Add(Noise(0.7f, 0.7f, 0.22f, 0.9f, attack: 0.69f, decay: 0, seed: 180));
                    for (int i = 0; i < 9; i++)
                    {
                        float at = 1.32f * (1 - (float)Math.Pow(0.8, i)) / (1 - (float)Math.Pow(0.8, 9));
                        float pitch = 62 * (float)Math.Pow(2, at / 1.4);
                        parts.Add(Tone(Wave.Sine, at, 0.11f, pitch * 1.5f, pitch, 0.12f + 0.4f * at / 1.4f, attack: 0.004f, decay: 4));
                    }
                    level = 0.7f;
                    break;
                case Sound.FinisherRelease:
                    // 1.1 s, lower and longer than any ordinary blow: a hard crack on the first instant, the weight
                    // dropping under it, then the boom rolling away in two fainter after-shocks.
                    parts.Add(Noise(0, 0.07f, 1, 0.95f, attack: 0.0005f, decay: 7, seed: 178));
                    parts.Add(Tone(Wave.Square, 0, 0.06f, 1900, 240, 0.45f, attack: 0.0005f, decay: 5));
                    parts.Add(Tone(Wave.Square, 0, 0.2f, 104, 34, 0.7f, attack: 0.002f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0, 1.1f, 74, 27, 1, attack: 0.003f, decay: 2.4f));
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.6f, 148, 46, 0.45f, attack: 0.004f, decay: 3.5f));
                    parts.Add(Noise(0.02f, 1.08f, 2.2f, 0.035f, attack: 0.03f, decay: 2.2f, seed: 179));
                    parts.Add(Noise(0.03f, 0.3f, 0.35f, 0.4f, attack: 0.01f, decay: 4, seed: 181));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.4f, 58, 30, 0.42f, attack: 0.03f, decay: 3));
                    parts.Add(Noise(0.3f, 0.3f, 1, 0.03f, attack: 0.03f, decay: 3, seed: 182));
                    parts.Add(Tone(Wave.Sine, 0.58f, 0.5f, 48, 26, 0.26f, attack: 0.04f, decay: 2.5f));
                    parts.Add(Noise(0.58f, 0.4f, 0.7f, 0.03f, attack: 0.04f, decay: 2.5f, seed: 183));
                    level = 1;
                    break;
                case Sound.LampLight:
                    // 0.5 s: the spark, the flame taking with a soft rush and a crackle, and a warm note rising as it glows.
                    parts.Add(Noise(0, 0.025f, 0.5f, 0.9f, attack: 0.0005f, decay: 8, seed: 191));
                    parts.Add(Noise(0.03f, 0.36f, 0.8f, 0.12f, attack: 0.06f, decay: 3, seed: 192));
                    parts.Add(Noise(0.06f, 0.2f, 0.25f, 0.45f, attack: 0.03f, decay: 4, seed: 193));
                    parts.Add(Tone(Wave.Sine, 0.04f, 0.42f, 392, 523, 0.32f, attack: 0.05f, decay: 2.5f));
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.36f, 784, 784, 0.14f, attack: 0.03f, decay: 3));
                    level = 0.5f;
                    break;
                case Sound.BellToll:
                    // 1.3 s of bronze: the clapper's knock, then the hum, the prime (two a hair apart, so it beats), the
                    // minor third that makes a bell a bell, the fifth and the octave dying sooner the higher they are.
                    parts.Add(Noise(0, 0.03f, 0.5f, 0.7f, attack: 0.0005f, decay: 7, seed: 194));
                    parts.Add(Tone(Wave.Sine, 0, 1.3f, 196, 195, 0.7f, attack: 0.003f, decay: 2.2f));
                    parts.Add(Tone(Wave.Sine, 0, 1.2f, 392, 391, 0.6f, attack: 0.002f, decay: 2.6f));
                    parts.Add(Tone(Wave.Sine, 0, 1.2f, 394.5f, 393.5f, 0.3f, attack: 0.002f, decay: 2.6f));
                    parts.Add(Tone(Wave.Sine, 0, 1, 470, 469, 0.4f, attack: 0.002f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0, 0.8f, 588, 587, 0.3f, attack: 0.002f, decay: 3.5f));
                    parts.Add(Tone(Wave.Sine, 0, 0.6f, 784, 783, 0.28f, attack: 0.001f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0, 0.35f, 1178, 1175, 0.14f, attack: 0.001f, decay: 5));
                    level = 0.6f;
                    break;
                case Sound.WedgeStrike:
                    // 0.25 s: the pick on iron (a hard knock and two thin partials), then three links of the chain rattling.
                    parts.Add(Noise(0, 0.03f, 0.8f, 0.9f, attack: 0.0005f, decay: 7, seed: 195));
                    parts.Add(Tone(Wave.Square, 0, 0.16f, 1480, 1460, 0.28f, attack: 0.001f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.22f, 2217, 2200, 0.25f, attack: 0.001f, decay: 5));
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 240, 150, 0.5f, attack: 0.001f, decay: 5));
                    parts.Add(Noise(0.07f, 0.03f, 0.3f, 0.95f, attack: 0.001f, decay: 6, seed: 196));
                    parts.Add(Noise(0.12f, 0.03f, 0.25f, 0.95f, attack: 0.001f, decay: 6, seed: 197));
                    parts.Add(Noise(0.18f, 0.04f, 0.2f, 0.95f, attack: 0.001f, decay: 6, seed: 198));
                    level = 0.55f;
                    break;
                case Sound.WedgeSnap:
                    // 0.7 s: the wedge torn out (a crack and the iron's cry bending down), the weight let go under it,
                    // and the chain running slack link by link, each fainter.
                    parts.Add(Noise(0, 0.05f, 1, 0.9f, attack: 0.0005f, decay: 5, seed: 199));
                    parts.Add(Tone(Wave.Square, 0, 0.2f, 880, 420, 0.4f, attack: 0.001f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 110, 42, 0.9f, attack: 0.002f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.5f, 1568, 1175, 0.12f, attack: 0.002f, decay: 4));
                    for (int link = 0; link < 6; link++)
                        parts.Add(Noise(0.12f + link * 0.07f, 0.035f, 0.45f - link * 0.05f, 0.95f, attack: 0.001f, decay: 6, seed: 200 + link));
                    level = 0.8f;
                    break;
                case Sound.FogWall:
                    // 1 s, quiet: a breath swelling and dying away, a hollow note sinking under it and a thin one above.
                    parts.Add(Noise(0, 1, 0.8f, 0.06f, attack: 0.45f, decay: 2, seed: 206));
                    parts.Add(Noise(0.1f, 0.8f, 0.3f, 0.3f, attack: 0.4f, decay: 2.5f, seed: 207));
                    parts.Add(Tone(Wave.Sine, 0, 1, 147, 98, 0.5f, attack: 0.3f, decay: 2, vibrato: 0.01f, vibratoRate: 4));
                    parts.Add(Tone(Wave.Sine, 0.15f, 0.8f, 440, 415, 0.1f, attack: 0.3f, decay: 2.5f, vibrato: 0.006f, vibratoRate: 5));
                    level = 0.5f;
                    break;
                case Sound.MortarFire:
                    // 0.3 s: the tube's hollow "toong" falling, a thud of air under it and a short puff of smoke.
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 190, 62, 0.9f, attack: 0.002f, decay: 4));
                    parts.Add(Tone(Wave.Triangle, 0, 0.16f, 380, 120, 0.3f, attack: 0.002f, decay: 6));
                    parts.Add(Noise(0, 0.12f, 0.6f, 0.1f, attack: 0.001f, decay: 6, seed: 211));
                    parts.Add(Noise(0.03f, 0.2f, 0.18f, 0.5f, attack: 0.02f, decay: 4, seed: 212));
                    level = 0.7f;
                    break;
                case Sound.MortarBlast:
                    // 0.7 s: a sharp crack, a deep body sinking, and rubble rattling down after.
                    parts.Add(Noise(0, 0.05f, 0.9f, 0.8f, attack: 0.001f, decay: 6, seed: 213));
                    parts.Add(Noise(0, 0.6f, 1, 0.08f, attack: 0.002f, decay: 3.5f, seed: 214));
                    parts.Add(Tone(Wave.Sine, 0, 0.55f, 80, 28, 0.9f, attack: 0.002f, decay: 3));
                    for (int bit = 0; bit < 4; bit++)
                        parts.Add(Noise(0.22f + bit * 0.09f, 0.05f, 0.22f - bit * 0.04f, 0.6f, attack: 0.002f, decay: 6, seed: 215 + bit));
                    level = 0.85f;
                    break;
                case Sound.RepairBeam:
                    // 0.28 s, quiet: two soft sine glints a fifth apart, slow to come in, with a faint shimmer on top.
                    parts.Add(Tone(Wave.Sine, 0, 0.26f, 784, 800, 0.5f, attack: 0.04f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.06f, 0.22f, 1175, 1190, 0.3f, attack: 0.03f, decay: 3.5f));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.14f, 2349, 2349, 0.06f, attack: 0.02f, decay: 5));
                    level = 0.3f;
                    break;
                case Sound.Sting:
                    parts.Add(Noise(0, 0.07f, 0.8f, 0.92f, attack: 0.001f, decay: 7, seed: 67));
                    parts.Add(Tone(Wave.Saw, 0, 0.07f, 1500, 600, 0.3f, attack: 0.001f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.09f, 700, 380, 0.25f, decay: 6));
                    level = 0.45f;
                    break;
                case Sound.Puff:
                    parts.Add(Noise(0, 0.2f, 0.7f, 0.4f, attack: 0.015f, decay: 4, seed: 68));
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 260, 150, 0.4f, attack: 0.005f, decay: 5));
                    level = 0.45f;
                    break;
                case Sound.Chime:
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 2350, 2340, 0.4f, attack: 0.001f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.26f, 3130, 3120, 0.25f, decay: 5));
                    parts.Add(Tone(Wave.Triangle, 0, 0.05f, 1570, 1570, 0.3f, decay: 8));
                    parts.Add(Noise(0, 0.03f, 0.3f, 0.95f, decay: 8, seed: 69));
                    level = 0.4f;
                    break;
                case Sound.Step:
                    // A soft scuff on stone.
                    parts.Add(Noise(0, 0.06f, 1, 0.18f, attack: 0.003f, decay: 6, seed: 7));
                    parts.Add(Tone(Wave.Triangle, 0, 0.05f, 120, 80, 0.4f, decay: 6));
                    level = 0.35f;
                    break;
                case Sound.SummonHurt:
                    parts.Add(Tone(Wave.Triangle, 0, 0.06f, 300, 170, 0.6f, attack: 0.001f, decay: 6));
                    parts.Add(Noise(0, 0.035f, 0.5f, 0.5f, decay: 8, seed: 71));
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.12f, 780, 430, 0.3f, attack: 0.004f, decay: 4, vibrato: 0.04f, vibratoRate: 24));
                    level = 0.4f;
                    break;
                case Sound.IceBreak:
                    // The crack: a low thump and a burst of bright noise; then the shards coming down.
                    parts.Add(Tone(Wave.Sine, 0, 0.14f, 170, 60, 0.8f, attack: 0.001f, decay: 5));
                    parts.Add(Noise(0, 0.3f, 0.9f, 0.97f, attack: 0.001f, decay: 5, seed: 72));
                    parts.Add(Noise(0.02f, 0.12f, 0.5f, 0.6f, decay: 6, seed: 73));
                    Splinters(parts, 0.04f, 0.34f, 9, 0.5f, 2600, 74);
                    level = 0.6f;
                    break;
            }
            return Mix(parts, level);
        }

        // Each skill's own sound as it is used (2026-11-09), by its id in skills.csv; null for a skill without one,
        // which sounds as its kind does (WorldView).
        public static float[] Skill(string id)
        {
            var parts = new List<Part>();
            float level;
            switch (id)
            {
                // ---- Warrior: steel and weight ----
                case "whirlwind":
                    // Two blades whooshing round and the ring of steel.
                    parts.Add(Noise(0, 0.18f, 1, 0.25f, attack: 0.05f, decay: 2.5f, seed: 41));
                    parts.Add(Noise(0.16f, 0.18f, 1, 0.3f, attack: 0.05f, decay: 2.5f, seed: 42));
                    parts.Add(Tone(Wave.Sine, 0, 0.32f, 320, 150, 0.3f, decay: 2));
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.3f, 1500, 1400, 0.12f, decay: 3));
                    level = 0.7f;
                    break;
                case "war_cry":
                    // A rough shout over a drum.
                    parts.Add(Tone(Wave.Saw, 0, 0.5f, 180, 230, 0.6f, attack: 0.04f, decay: 1.5f, vibrato: 0.05f, vibratoRate: 7));
                    parts.Add(Tone(Wave.Square, 0, 0.5f, 90, 115, 0.3f, attack: 0.04f, decay: 1.5f));
                    parts.Add(Tone(Wave.Sine, 0, 0.25f, 120, 45, 0.8f, decay: 4));
                    parts.Add(Noise(0, 0.4f, 0.4f, 0.15f, attack: 0.03f, decay: 2, seed: 43));
                    level = 0.85f;
                    break;
                case "charge":
                    // A rush of air and the stamp of landing.
                    parts.Add(Noise(0, 0.35f, 0.8f, 0.4f, attack: 0.02f, decay: 2, seed: 44));
                    parts.Add(Tone(Wave.Triangle, 0, 0.3f, 150, 500, 0.4f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.2f, 110, 40, 0.8f, decay: 4));
                    parts.Add(Noise(0.3f, 0.08f, 0.6f, 0.5f, decay: 6, seed: 45));
                    level = 0.8f;
                    break;
                case "ground_slam":
                    // A deep thud, the ground rumbling and stones cracking.
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 80, 30, 1, decay: 3));
                    parts.Add(Noise(0, 0.6f, 1, 0.08f, decay: 3, seed: 50));
                    Crackle(parts, 0.05f, 0.3f, 4, 0.5f, 51);
                    level = 1;
                    break;
                case "iron_skin":
                    // A clang, and the iron ringing on.
                    parts.Add(Noise(0, 0.03f, 0.5f, 0.8f, decay: 6, seed: 46));
                    Bell(parts, 0, 0.9f, 520, 0.5f);
                    Bell(parts, 0.08f, 0.8f, 780, 0.35f);
                    level = 0.7f;
                    break;
                case "blade_storm":
                    // Five whooshes, quicker and quicker, and a long ring.
                    foreach (float at in new[] { 0f, 0.13f, 0.24f, 0.33f, 0.41f })
                        parts.Add(Noise(at, 0.16f, 1, 0.3f, attack: 0.04f, decay: 2.5f, seed: 47 + (int)(at * 100)));
                    parts.Add(Tone(Wave.Triangle, 0, 0.7f, 1800, 1600, 0.12f, decay: 2, vibrato: 0.02f, vibratoRate: 30));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 260, 120, 0.25f, decay: 2));
                    level = 0.8f;
                    break;

                // ---- Fire mage: whooshes, hisses and crackles ----
                case "fireball":
                    parts.Add(Noise(0, 0.4f, 1, 0.3f, attack: 0.06f, decay: 2, seed: 52));
                    parts.Add(Tone(Wave.Sine, 0, 0.35f, 200, 520, 0.4f, decay: 2));
                    Crackle(parts, 0.08f, 0.3f, 3, 0.3f, 53);
                    level = 0.75f;
                    break;
                case "flame_brand":
                    // A match struck: a hiss, the flame taking hold with a warm rise, and it licks along the blade.
                    parts.Add(Noise(0, 0.5f, 0.6f, 0.7f, attack: 0.1f, decay: 2.5f, seed: 54));
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.45f, 330, 660, 0.35f, decay: 2));
                    parts.Add(Swish(0.16f, 0.36f, 0.6f, 500, 2100, 700, 51, q: 0.9f, crest: 0.45f, flutter: 0.6f));
                    level = 0.65f;
                    break;
                case "fire_ring":
                    // A roar of flame swelling out round the caster.
                    parts.Add(Noise(0, 0.7f, 1, 0.2f, attack: 0.15f, decay: 2, seed: 55));
                    parts.Add(Tone(Wave.Saw, 0, 0.6f, 110, 70, 0.3f, attack: 0.1f, decay: 2, vibrato: 0.05f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 220, 440, 0.25f, decay: 2));
                    level = 0.85f;
                    break;
                case "meteor":
                    // Air torn open from high up, lower and louder the nearer it comes, then the crash.
                    parts.Add(Swish(0, 0.62f, 0.9f, 4200, 520, 240, 53, q: 1.5f, crest: 0.88f));
                    parts.Add(Tone(Wave.Saw, 0.15f, 0.44f, 150, 60, 0.25f, attack: 0.35f, decay: 0.8f));
                    parts.Add(Noise(0.55f, 0.6f, 1, 0.1f, decay: 3, seed: 56));
                    parts.Add(Tone(Wave.Sine, 0.55f, 0.5f, 90, 30, 1, decay: 3));
                    Crackle(parts, 0.6f, 0.4f, 4, 0.35f, 57);
                    level = 1;
                    break;
                case "flame_burst":
                    // Three quick puffs of fire.
                    foreach (float at in new[] { 0f, 0.1f, 0.2f })
                    {
                        parts.Add(Noise(at, 0.15f, 1, 0.35f, attack: 0.02f, decay: 3, seed: 58 + (int)(at * 10)));
                        parts.Add(Tone(Wave.Sine, at, 0.12f, 300, 600, 0.25f, decay: 3));
                    }
                    level = 0.7f;
                    break;
                case "inferno":
                    // A long roar of fire, crackling, over a deep rumble.
                    parts.Add(Noise(0, 1.2f, 1, 0.15f, attack: 0.2f, decay: 1.5f, seed: 60));
                    parts.Add(Tone(Wave.Saw, 0, 1.1f, 70, 55, 0.4f, attack: 0.15f, decay: 1.5f, vibrato: 0.08f, vibratoRate: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.4f, 120, 40, 0.6f, decay: 3));
                    Crackle(parts, 0.1f, 1, 7, 0.35f, 61);
                    level = 1;
                    break;

                // ---- Archer: the bow and the air ----
                case "volley":
                    foreach (float at in new[] { 0f, 0.09f, 0.18f }) Twang(parts, at, 0.6f, 62 + (int)(at * 100));
                    level = 0.65f;
                    break;
                case "eagle_eye":
                    // A hawk's cry and a glint.
                    parts.Add(Tone(Wave.Sine, 0, 0.35f, 1800, 2600, 0.4f, attack: 0.03f, decay: 1.5f, vibrato: 0.03f, vibratoRate: 25));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.3f, 2600, 1500, 0.35f, decay: 2, vibrato: 0.03f, vibratoRate: 25));
                    Bell(parts, 0.05f, 0.5f, 1320, 0.2f);
                    level = 0.6f;
                    break;
                case "gale_step":
                    // A gust rising.
                    parts.Add(Noise(0, 0.45f, 0.8f, 0.55f, attack: 0.08f, decay: 2, seed: 63));
                    parts.Add(Tone(Wave.Sine, 0, 0.4f, 400, 1200, 0.25f, decay: 2, vibrato: 0.05f, vibratoRate: 9));
                    level = 0.6f;
                    break;
                case "power_shot":
                    // The bow creaking as it bends, then a deep twang and the arrow tearing away.
                    parts.Add(Tone(Wave.Saw, 0, 0.25f, 90, 140, 0.25f, attack: 0.05f, decay: 0.5f, vibrato: 0.2f, vibratoRate: 30));
                    parts.Add(Tone(Wave.Triangle, 0.25f, 0.25f, 500, 120, 0.9f, decay: 4));
                    parts.Add(Noise(0.25f, 0.25f, 0.6f, 0.5f, attack: 0.01f, decay: 3, seed: 64));
                    level = 0.85f;
                    break;
                case "explosive_arrow":
                    // A twang and a sizzling fuse.
                    Twang(parts, 0, 0.6f, 65);
                    parts.Add(Noise(0.05f, 0.45f, 0.4f, 0.9f, attack: 0.02f, decay: 1, seed: 66));
                    parts.Add(Tone(Wave.Square, 0.1f, 0.4f, 1200, 1300, 0.06f, decay: 1, vibrato: 0.1f, vibratoRate: 40));
                    level = 0.65f;
                    break;
                case "arrow_rain":
                    // A shot up, and the shafts coming down one after another and biting into the ground.
                    Twang(parts, 0, 0.6f, 60);
                    parts.Add(Swish(0, 0.16f, 0.5f, 900, 2600, 3600, 61, q: 1.6f, crest: 0.4f));
                    for (int k = 0; k < 5; k++)
                    {
                        parts.Add(Swish(0.16f + 0.08f * k, 0.16f, 0.6f, 4400 - 250 * k, 3600 - 200 * k, 900, 62 + k, q: 1.7f, crest: 0.25f));
                        parts.Add(Noise(0.3f + 0.08f * k, 0.03f, 0.45f, 0.6f, attack: 0.001f, decay: 8, seed: 70 + k));
                        parts.Add(Tone(Wave.Triangle, 0.3f + 0.08f * k, 0.05f, 260 - 15 * k, 130, 0.4f, attack: 0.001f, decay: 6));
                    }
                    level = 0.6f;
                    break;

                // ---- Summoner: bells, breath and voices ----
                case "spirits":
                    Arpeggio(parts, Wave.Sine, 0.07f, 0.4f, 0.3f, 784, 988, 1175, 1568);
                    parts.Add(Noise(0, 0.6f, 0.25f, 0.9f, attack: 0.2f, decay: 2, seed: 67));
                    level = 0.6f;
                    break;
                case "spirit_pact":
                    // Two bells a fifth apart and a slow pulse binding them.
                    Bell(parts, 0, 0.8f, 440, 0.4f);
                    Bell(parts, 0, 0.8f, 660, 0.3f);
                    parts.Add(Tone(Wave.Sine, 0, 0.8f, 220, 220, 0.25f, attack: 0.1f, decay: 1.5f, vibrato: 0.03f, vibratoRate: 4));
                    level = 0.6f;
                    break;
                case "life_spring":
                    // Water welling up and a harp running up.
                    foreach (float at in new[] { 0f, 0.07f, 0.15f, 0.22f }) parts.Add(Tone(Wave.Sine, at, 0.07f, 500 + at * 800, 1100 + at * 800, 0.3f, decay: 5));
                    Arpeggio(parts, Wave.Triangle, 0.08f, 0.3f, 0.3f, 523, 659, 784, 1047, 1319);
                    level = 0.6f;
                    break;
                case "spirit_horde":
                    // Many little bells scattered.
                    var notes = new[] { 1047f, 1319, 1568, 1175, 1760, 1397, 2093 };
                    for (int k = 0; k < notes.Length; k++) Bell(parts, k * 0.065f, 0.4f, notes[k], 0.25f);
                    parts.Add(Noise(0, 0.6f, 0.2f, 0.9f, attack: 0.2f, decay: 2, seed: 68));
                    level = 0.6f;
                    break;
                case "spirit_blast":
                    // A ghostly rise bursting.
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 300, 900, 0.4f, attack: 0.05f, decay: 1, vibrato: 0.08f, vibratoRate: 12));
                    parts.Add(Noise(0.22f, 0.4f, 0.8f, 0.3f, decay: 3, seed: 69));
                    parts.Add(Tone(Wave.Sine, 0.25f, 0.3f, 200, 60, 0.6f, decay: 3));
                    level = 0.85f;
                    break;
                case "guardian":
                    // A low choir and a bell: something great answering.
                    foreach (var (pitch, volume) in new[] { (220f, 0.3f), (277f, 0.25f), (330f, 0.22f) })
                        parts.Add(Tone(Wave.Sine, 0, 1, pitch, pitch, volume, attack: 0.15f, decay: 1, vibrato: 0.015f, vibratoRate: 5));
                    parts.Add(Tone(Wave.Triangle, 0, 0.6f, 110, 110, 0.3f, attack: 0.1f, decay: 1.5f));
                    Bell(parts, 0.1f, 0.8f, 880, 0.25f);
                    level = 0.75f;
                    break;

                // ---- Storm caller: lightning, ice and wind ----
                case "chain_lightning":
                    Crackle(parts, 0, 0.25f, 5, 0.9f, 70);
                    parts.Add(Tone(Wave.Square, 0, 0.3f, 2000, 300, 0.2f, decay: 2, vibrato: 0.3f, vibratoRate: 60));
                    level = 0.7f;
                    break;
                case "frost_ring":
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 1600, 2200, 0.3f, decay: 2, vibrato: 0.03f, vibratoRate: 20));
                    parts.Add(Noise(0, 0.5f, 0.4f, 0.85f, attack: 0.05f, decay: 2, seed: 71));
                    parts.Add(Noise(0.02f, 0.04f, 0.8f, 0.6f, decay: 8, seed: 72));
                    Bell(parts, 0.05f, 0.4f, 2637, 0.15f);
                    level = 0.6f;
                    break;
                case "ice_lance":
                    // A glassy whistle and a crack.
                    parts.Add(Tone(Wave.Sine, 0, 0.25f, 2400, 3000, 0.35f, decay: 1.5f));
                    parts.Add(Tone(Wave.Triangle, 0, 0.2f, 1200, 1500, 0.2f, decay: 2));
                    parts.Add(Noise(0.2f, 0.06f, 1, 0.6f, decay: 7, seed: 73));
                    Bell(parts, 0.2f, 0.3f, 3136, 0.15f);
                    level = 0.6f;
                    break;
                case "storm_mantle":
                    // Wind gathering, an electric hum and a spark.
                    parts.Add(Noise(0, 0.8f, 0.6f, 0.3f, attack: 0.2f, decay: 1.5f, seed: 74));
                    parts.Add(Tone(Wave.Saw, 0, 0.8f, 110, 110, 0.2f, attack: 0.1f, decay: 1.5f, vibrato: 0.02f, vibratoRate: 50));
                    parts.Add(Tone(Wave.Square, 0.1f, 0.15f, 800, 2400, 0.15f, decay: 3));
                    level = 0.6f;
                    break;
                case "thunderclap":
                    parts.Add(Noise(0, 0.08f, 1, 0.95f, attack: 0.001f, decay: 6, seed: 75));
                    parts.Add(Noise(0.04f, 0.9f, 0.9f, 0.06f, attack: 0.03f, decay: 2, seed: 76));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 70, 35, 0.7f, decay: 3));
                    level = 1;
                    break;
                case "blizzard":
                    // A howling wind with ice glittering in it.
                    parts.Add(Noise(0, 1.4f, 0.8f, 0.25f, attack: 0.3f, decay: 1, seed: 77));
                    parts.Add(Tone(Wave.Sine, 0, 1.3f, 700, 900, 0.15f, attack: 0.2f, decay: 1, vibrato: 0.1f, vibratoRate: 3));
                    parts.Add(Tone(Wave.Sine, 0.1f, 1, 2400, 2800, 0.15f, decay: 2, vibrato: 0.03f, vibratoRate: 20));
                    level = 0.8f;
                    break;
                default:
                    // The newer kits (SoundArt.Artillery.cs, SoundArt.Alchemist.cs, SoundArt.W3.cs, SoundArt.W2b.cs, SoundArtKits.cs); null if it has none there either.
                    return ArtillerySkill(id) ?? AlchemistSkill(id) ?? W3Skill(id) ?? W2bSkill(id) ?? KitSkill(id);
            }
            return Mix(parts, level);
        }

        // The monster id's kind of voice: slimes blub, mushrooms puff, bugs click, bats screech, wisps chime, crabs
        // clack, worms (and the nest's demons) rumble.
        public static CreatureVoice VoiceOf(string monster) =>
            monster.Contains("slime") ? CreatureVoice.Slime
            : monster.Contains("spore") || monster.Contains("myconid") ? CreatureVoice.Mushroom
            : monster.Contains("bat") ? CreatureVoice.Bat
            : monster.Contains("wisp") ? CreatureVoice.Wisp
            : monster.Contains("crab") ? CreatureVoice.Crab
            : monster.Contains("worm") || monster.Contains("demon") ? CreatureVoice.Worm
            : monster.Contains("beetle") || monster.Contains("stalker") || monster.Contains("scorpion") || monster.Contains("spider") || monster.Contains("scarab") ? CreatureVoice.Bug
            : monster.Contains("golem") || monster.Contains("guardian") || monster.Contains("warden") || monster.Contains("tortoise") || monster.Contains("turtle") || monster.Contains("keeper") || monster.Contains("mimic") ? CreatureVoice.Golem
            : monster.Contains("rat") || monster.Contains("wolf") || monster.Contains("yeti") || monster.Contains("mammoth") || monster.Contains("salamander") ? CreatureVoice.Beast
            : CreatureVoice.Slime;

        public static float[] Creature(CreatureVoice creature, Voice voice)
        {
            if (creature == CreatureVoice.Beast) creature = CreatureVoice.Worm;
            if (creature == CreatureVoice.Golem) creature = CreatureVoice.Crab;
            var parts = new List<Part>();
            float level = 0.45f;
            switch (creature, voice)
            {
                case (CreatureVoice.Slime, Voice.Cry):
                    parts.Add(Tone(Wave.Sine, 0, 0.18f, 180, 420, 0.6f, decay: 2, vibrato: 0.1f, vibratoRate: 14));
                    break;
                case (CreatureVoice.Slime, Voice.Attack):
                    parts.Add(Tone(Wave.Sine, 0, 0.14f, 260, 120, 0.7f, decay: 3));
                    parts.Add(Noise(0.02f, 0.08f, 0.4f, 0.25f, decay: 5, seed: 81));
                    break;
                case (CreatureVoice.Slime, Voice.Hurt):
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 500, 220, 0.6f, decay: 4, vibrato: 0.15f, vibratoRate: 25));
                    break;
                case (CreatureVoice.Mushroom, Voice.Cry):
                    parts.Add(Tone(Wave.Triangle, 0, 0.2f, 220, 300, 0.5f, decay: 2));
                    parts.Add(Noise(0, 0.2f, 0.3f, 0.6f, attack: 0.05f, decay: 2, seed: 82));
                    break;
                case (CreatureVoice.Mushroom, Voice.Attack):
                    parts.Add(Noise(0, 0.22f, 0.8f, 0.5f, attack: 0.03f, decay: 3, seed: 83));
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 300, 180, 0.4f, decay: 3));
                    break;
                case (CreatureVoice.Mushroom, Voice.Hurt):
                    parts.Add(Tone(Wave.Triangle, 0, 0.12f, 340, 200, 0.6f, decay: 3));
                    parts.Add(Noise(0, 0.08f, 0.4f, 0.6f, decay: 5, seed: 84));
                    break;
                case (CreatureVoice.Bug, Voice.Cry):
                    foreach (float at in new[] { 0f, 0.05f, 0.1f, 0.15f }) parts.Add(Noise(at, 0.025f, 0.8f, 0.9f, decay: 8, seed: 85 + (int)(at * 100)));
                    break;
                case (CreatureVoice.Bug, Voice.Attack):
                    parts.Add(Noise(0, 0.18f, 0.7f, 0.85f, attack: 0.02f, decay: 2, seed: 86));
                    parts.Add(Tone(Wave.Square, 0, 0.16f, 900, 1300, 0.12f, decay: 3, vibrato: 0.2f, vibratoRate: 60));
                    break;
                case (CreatureVoice.Bug, Voice.Hurt):
                    parts.Add(Noise(0, 0.04f, 1, 0.9f, decay: 8, seed: 87));
                    parts.Add(Tone(Wave.Square, 0.02f, 0.08f, 700, 400, 0.2f, decay: 4));
                    break;
                case (CreatureVoice.Bat, Voice.Cry):
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 2400, 3200, 0.5f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.13f, 0.1f, 2600, 3400, 0.4f, decay: 2));
                    break;
                case (CreatureVoice.Bat, Voice.Attack):
                    parts.Add(Tone(Wave.Saw, 0, 0.16f, 1800, 900, 0.35f, decay: 2, vibrato: 0.05f, vibratoRate: 40));
                    parts.Add(Noise(0, 0.12f, 0.3f, 0.6f, decay: 3, seed: 88));
                    break;
                case (CreatureVoice.Bat, Voice.Hurt):
                    parts.Add(Tone(Wave.Sine, 0, 0.1f, 3200, 1800, 0.5f, decay: 3));
                    break;
                case (CreatureVoice.Wisp, Voice.Cry):
                    Bell(parts, 0, 0.5f, 880, 0.35f);
                    Bell(parts, 0.08f, 0.45f, 1320, 0.25f);
                    break;
                case (CreatureVoice.Wisp, Voice.Attack):
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 600, 1400, 0.4f, attack: 0.05f, decay: 1.5f, vibrato: 0.04f, vibratoRate: 9));
                    break;
                case (CreatureVoice.Wisp, Voice.Hurt):
                    Bell(parts, 0, 0.3f, 1760, 0.3f);
                    parts.Add(Noise(0, 0.1f, 0.2f, 0.9f, decay: 4, seed: 89));
                    break;
                case (CreatureVoice.Crab, Voice.Cry):
                    foreach (float at in new[] { 0f, 0.09f }) parts.Add(Noise(at, 0.03f, 1, 0.7f, decay: 8, seed: 90 + (int)(at * 100)));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.1f, 400, 700, 0.25f, decay: 3));
                    break;
                case (CreatureVoice.Crab, Voice.Attack):
                    parts.Add(Noise(0, 0.04f, 1, 0.75f, decay: 8, seed: 91));
                    parts.Add(Noise(0.06f, 0.04f, 1, 0.75f, decay: 8, seed: 92));
                    break;
                case (CreatureVoice.Crab, Voice.Hurt):
                    parts.Add(Noise(0, 0.05f, 0.9f, 0.7f, decay: 7, seed: 93));
                    parts.Add(Tone(Wave.Triangle, 0, 0.08f, 600, 300, 0.3f, decay: 4));
                    break;
                case (CreatureVoice.Worm, Voice.Cry):
                    parts.Add(Noise(0, 0.35f, 0.8f, 0.12f, attack: 0.08f, decay: 2, seed: 94));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 90, 70, 0.5f, attack: 0.05f, decay: 2));
                    break;
                case (CreatureVoice.Worm, Voice.Attack):
                    parts.Add(Noise(0, 0.25f, 0.7f, 0.5f, attack: 0.02f, decay: 2.5f, seed: 95));
                    parts.Add(Tone(Wave.Sine, 0, 0.2f, 140, 80, 0.4f, decay: 3));
                    break;
                default:
                    // A worm struck.
                    parts.Add(Tone(Wave.Sine, 0, 0.14f, 160, 90, 0.6f, decay: 3));
                    parts.Add(Noise(0, 0.1f, 0.4f, 0.2f, decay: 4, seed: 96));
                    break;
            }
            return Mix(parts, level);
        }

        // A struck bell: the note and a fainter partial 2.76 times as high that dies sooner.
        static void Bell(List<Part> parts, float start, float seconds, float pitch, float volume)
        {
            parts.Add(Tone(Wave.Sine, start, seconds, pitch, pitch, volume, decay: 3));
            parts.Add(Tone(Wave.Sine, start, seconds * 0.6f, pitch * 2.76f, pitch * 2.76f, volume * 0.35f, decay: 4));
        }

        // A bowstring let go: a falling twang and a breath of air.
        static void Twang(List<Part> parts, float start, float volume, int seed)
        {
            parts.Add(Tone(Wave.Triangle, start, 0.12f, 720, 250, volume, decay: 4));
            parts.Add(Noise(start, 0.06f, volume * 0.5f, 0.7f, decay: 6, seed: seed));
        }

        // Short sharp bursts of noise spread over a time: crackling fire, cracking stone, lightning.
        static void Crackle(List<Part> parts, float start, float seconds, int count, float volume, int seed)
        {
            for (int k = 0; k < count; k++)
            {
                float at = start + seconds * k / count + (seed * 7 + k * 13) % 5 * 0.01f;
                parts.Add(Noise(at, 0.05f, volume * (1 - 0.1f * k), 0.75f, decay: 8, seed: seed * 10 + k));
            }
        }

        // A tone or noise burst placed in time; Render adds it into the buffer.
        sealed class Part
        {
            public float Start;
            public float Seconds;
            public Action<float[], int> Render;
        }

        static void Arpeggio(List<Part> parts, Wave wave, float step, float length, float volume, params float[] notes)
        {
            for (int i = 0; i < notes.Length; i++) parts.Add(Tone(wave, i * step, length, notes[i], notes[i], volume, decay: 3));
        }

        // A wave swept in pitch from one frequency to the other (evenly in octaves), with optional vibrato (a share
        // of the pitch, at a rate in hertz).
        static Part Tone(Wave wave, float start, float seconds, float from, float to, float volume,
            float attack = 0.004f, float decay = 3, float vibrato = 0, float vibratoRate = 0)
        {
            return new Part
            {
                Start = start,
                Seconds = seconds,
                Render = (buffer, offset) =>
                {
                    int count = Samples(seconds);
                    double phase = 0;
                    for (int i = 0; i < count && offset + i < buffer.Length; i++)
                    {
                        float t = i / (float)SampleRate;
                        float along = t / seconds;
                        double frequency = from * Math.Pow(to / from, along) * (1 + vibrato * Math.Sin(2 * Math.PI * vibratoRate * t));
                        phase += frequency / SampleRate;
                        double p = phase - Math.Floor(phase);
                        float value = wave switch
                        {
                            Wave.Square => p < 0.5 ? 1 : -1,
                            Wave.Pulse => p < 0.25 ? 1 : -1,
                            Wave.Triangle => (float)(p < 0.5 ? 4 * p - 1 : 3 - 4 * p),
                            Wave.Saw => (float)(2 * p - 1),
                            _ => (float)Math.Sin(2 * Math.PI * p),
                        };
                        buffer[offset + i] += value * volume * Envelope(t, seconds, attack, decay);
                    }
                },
            };
        }

        // White noise through a one-pole low-pass filter: smoothing near 1 hisses, near 0 rumbles. Always the same
        // noise for the same seed.
        static Part Noise(float start, float seconds, float volume, float smoothing, float attack = 0.002f, float decay = 3, int seed = 1)
        {
            return new Part
            {
                Start = start,
                Seconds = seconds,
                Render = (buffer, offset) =>
                {
                    int count = Samples(seconds);
                    uint state = 0x9E3779B9u * (uint)seed + 1;
                    float filtered = 0;
                    for (int i = 0; i < count && offset + i < buffer.Length; i++)
                    {
                        state ^= state << 13;
                        state ^= state >> 17;
                        state ^= state << 5;
                        float white = (state & 0xFFFF) / 32767.5f - 1;
                        filtered += smoothing * (white - filtered);
                        float t = i / (float)SampleRate;
                        buffer[offset + i] += filtered * volume * Envelope(t, seconds, attack, decay);
                    }
                },
            };
        }

        // Rises over the attack, then dies away exponentially; the last few milliseconds fade to nothing so a sound
        // never ends with a click.
        static float Envelope(float t, float seconds, float attack, float decay)
        {
            float rise = attack > 0 ? Math.Min(1, t / attack) : 1;
            float fall = (float)Math.Exp(-decay * t / seconds);
            float tail = Math.Min(1, (seconds - t) / 0.005f);
            return rise * fall * Math.Max(0, tail);
        }

        static int Samples(float seconds) => (int)Math.Ceiling(seconds * SampleRate);

        static float[] Mix(List<Part> parts, float level)
        {
            float length = 0;
            foreach (var part in parts) length = Math.Max(length, part.Start + part.Seconds);
            var buffer = new float[Samples(length)];
            foreach (var part in parts) part.Render(buffer, Samples(part.Start));
            float loudest = 0;
            foreach (float sample in buffer) loudest = Math.Max(loudest, Math.Abs(sample));
            if (loudest > 0)
            {
                float scale = Peak * level / loudest;
                for (int i = 0; i < buffer.Length; i++) buffer[i] *= scale;
            }
            return buffer;
        }
    }
}
