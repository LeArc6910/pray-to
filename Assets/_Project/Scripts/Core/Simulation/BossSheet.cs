using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game.Core
{
    public enum AttackShape : byte
    {
        // Circles on the ground that hurt whoever stands in them when the telegraph ends.
        Circle,
        // A wedge in front of the boss.
        Cone,
        // A straight beam from the boss.
        Line,
        // The boss rushes along a line and hurts whoever it runs into.
        Charge,
        // Projectiles flying out from the boss.
        Burst,
        // Monsters appearing around the boss.
        Summon,
        // A ring on the ground, from radius out to length: safe close to its centre (the boss, or a player).
        Ring,
        // Two beams crossing on the target (or the boss), each length out from the centre, turned by angle. With a
        // count of two or more it is a star: 4 x count arms evenly round, each from radius out to length.
        Cross,
        // Circles from the boss toward the target, one after another, the blasts walking out at speed.
        Trail,
        // Volleys of projectiles all the way round, each turned by angle from the last: width volleys.
        Spiral,
        // A circle on the target whose damage is shared among everyone standing in it: co-op players stack up.
        Share,
        // The boss digs in and cannot be hurt while the telegraph lasts, then bursts up where the target stood: a
        // circle there, and count rocks flung all round at speed (2026-11-12).
        Burrow,
        // The same as Burrow through the air: the boss leaps up out of reach and lands on where the target stood.
        Leap,
        // The boss plucks its own webs (2026-11-17, the silk mother): every web it has left on the floor is marked, a
        // little wider than itself, and they all burst together and are gone. With no web down, a circle of radius
        // under each player instead.
        Pluck,
        // The boss sheathes its blade and waits (2026-11-28, R1b, the shrine samurai's noto counter): struck while it
        // waits, it answers at once (World.CounterSeconds) with count cuts right through itself, each length out each
        // way and width across; left alone, it stands open for World.CounterOpening when the telegraph ends.
        Counter,
        // R2 (2026-11-28, Docs/BossRedesign.md 7.1 T3): every vent of the boss's (BossProp) bursts, count times
        // spread seconds apart, the vents taking turns, so the way through is between the beats.
        Vent,
        // A blast over the whole arena that spares whoever stands on cooled rock (PoolKind.Rock, an edge's islands);
        // with no rock down, a ring of it is laid round the boss (radius tiles past its body) for the telegraph.
        Refuge,
        // R2b (2026-11-28, Docs/BossRedesign.md 5.9, the vein eater's wall run): the boss digs into the arena's edge and
        // cannot be hurt while it winds up; where it will come out shakes (a circle of radius past its body); it comes
        // out there and throws count rocks fanned over angle at the nearest, at speed. Width times round the edge,
        // spread degrees on each time, standing out of the wall World.OrbitOpen between (the moment to hit it).
        Orbit,
        // R2b (5.9, eating a vein): the boss runs to the nearest vein of its own (BossProp) through its telegraph and
        // eats it, and rages (World.Enrage). Broken first, the vein is not there to eat and nothing comes of it. Only
        // chosen while a vein stands.
        Eat,
        // R2b (5.1, the cave warden's core overload): a blast over the whole arena from the boss that spares whoever a
        // pillar of its own shields (in the pillar's shadow from where the boss stood). With no pillar standing, two
        // rise as it winds up (World.Shelters).
        Cover,
        // R3 (2026-11-28, Docs/BossRedesign.md 5.12, the silk mother's thread): when its telegraph ends, threads take
        // hold (World.LayThreads): alone, from the boss to the player; together, between count pairs of players.
        // Stretched past World.ThreadSlack, a thread drags its player back (toward the boss, or toward each other); two
        // held closer than World.ThreadSnap snap it and are both hurt. World.ThreadCuts cuts of a swing part it; it
        // lasts spread seconds.
        Tether,
        // R3 (T7, the tide serpent's wave): count walls of water, spread seconds apart, sweep the whole arena from the
        // side away from the target through it at speed, each with a gap width tiles wide somewhere along it (the
        // gaps marked green while it winds up). One struck is hurt and pushed on (World.Waves).
        Wave,
        // R3 (T7, the squeezing tide): two walls come in from either side of the arena and stop width tiles apart
        // across its middle (marked green): wherever they pass is struck.
        Close,
        // R3 (5.4, the tidal wave, a finisher): the half of the arena the boss raises its head toward is struck; the
        // other half is safe.
        Half,
        // R4a (2026-11-28, Docs/BossRedesign.md 7.1 T8, the crystal queen's resonance): count of its crystals (BossProp,
        // PropKind.Crystal; none standing, count rise round the target) light one by one spread seconds apart, then burst
        // in that same order World.OrderBurstGap apart, radius round each: leave where comes first for where has been.
        Order,
        // R4a (5.3, the crown's light): a beam like a line that turns World.BeamTurn degrees where it meets a crystal of
        // its own (at most World.BeamBends times), toward the arena's middle; count beams angle degrees apart.
        Beam,
        // R4a (5.5, Morg's marked volley, T12): a circle of radius on each of count players, following them until
        // World.MarkLock before it lands: alone, walk out of it; together, keep away from whoever is marked.
        Mark,
        // R4a (5.5, Morg's volley of fire arrows, T8): the arena cut into count bands across the boss's facing, landing
        // one after another spread seconds apart from the boss's side: step into the band that has just landed.
        Bands,
        // R4b (2026-11-28, Docs/BossRedesign.md 7.1 T6, the crown wraith's mirror images): the boss fades into mist
        // through its wind-up (out of reach) while count + 1 spots round the arena show where it will form again; it
        // forms at one of them and count images of itself (BossProp, PropKind.Clone) at the rest, for spread seconds.
        // An image goes at one blow; a blow on the boss itself scatters them all. Its attacks with a boost mimic copy
        // themselves from each image World.CloneLag apart, at World.CloneShare of the blow.
        Clone,
        // R4b (5.6, the sunken hands): a hand rises out of every puddle of the boss's (PropKind.Puddle; none down, under
        // each player), radius round it, and holds whoever it catches World.HandHold seconds.
        Hands,
        // R4b (5.8, T8, the void lord's rewind): every blast of its own that landed in the last spread seconds lands
        // again, newest first (the other way round), where it landed, at World.EchoShare (World.Rewind).
        Rewind,
        // EB1 (the gate twins, a pair's joint attack): the line between the two bodies is marked and strikes, then a cord
        // width wide stays between them for spread seconds and hurts whoever touches it (World.BossTwin.cs).
        Cord,
        // EB1: a circle round each body strikes, and as it does the two change places.
        Swap,
        // N4 (Docs/EndgameBosses.md, the royal colossus's clock hands): count lines from the boss that turn about it once
        // the wind-up is over, speed degrees a second (less than nothing the other way round), for spread seconds,
        // angle degrees apart (0: evenly all round): keep ahead of one, or roll through it (World.BossSweep).
        Sweep,
        // N16 (EB6, World.VoidDevourer.cs): the boss dives out of the arena while it winds up, then its whole long body
        // runs across from rim to rim through the target, width wide at speed, count times.
        Pass,
        // N17 (EB6): a cone that bites and swallows count of those caught whole, until they beat their way out, a
        // companion breaks the scales over its throat, or it is too late.
        Swallow,
        // EB3 (the royal colossus): when it is wound up, every line of the boss's that turns shakes where it is and then
        // turns the other way round, and a moving floor with it. It harms no one itself.
        Wind,
        // Hero Kyle's finishers (EB2, World.HeroKyle.cs): from the rim across from its target one stroke width wide over
        // the whole arena, safe behind a dummy (PropKind.Pillar), which it cuts down.
        Flash,
        // N3 (EB4, World.PlagueMarshal.cs): it falls apart into count heaps that walk at speed and strike by themselves
        // (its rows <id>_bite and <id>_run) for spread seconds, then run together on a marked circle, radius wide.
        Swarm,
        // The black-winged apostle's (EB10, World.FallenApostle.cs). A fan of count black feathers over angle degrees that
        // fly length tiles and stick in the ground for spread seconds; its follow (a charge) then runs along a line of
        // those stuck: count fans a player's own in company.
        Feathers,
        // Behind its sword and folded wings: struck from within angle degrees of its front it takes nothing, and answers
        // with a ring of count feathers when it opens up again; left alone or struck from behind it only stands open.
        Guard,
        // Up out of reach, and count walls of feathers fall one after another over the whole arena but for a lane width
        // wide that moves a little each time; then it comes down on its target (radius).
        Skyfall,
        // The whole arena but for a circle radius wide by each lamp still lit, and each of those covers one player.
        Judge,
        // count lit lamps go out unless somebody stands within radius of them as it ends. It harms no one.
        Snuff,
        // N14 (EB5, World.OldDemonKing.cs): each fighter's own shadow gets up at their feet (radius), walks a moment behind
        // them for spread seconds and swings where they swung (length and angle; damage).
        Shade,
        // N15: for the wind-up the boss is a child not to be struck (World.LouShown).
        Lou,
        // The last seconds each fighter walked, walked again by a shadow, a burning circle of radius at each step (count at most).
        Steps,
        // The whole arena, all but one lantern's light of radius.
        Dawn,
        // A circle of radius that follows each fighter and another at its mirror across the arena's middle, count times
        // spread seconds apart.
        Crown,
        // A list of beats, each its own marks at its own time (boss_beats.csv, BossBeat, World.BossBeats.cs).
        Beats,
    }

    // How plainly an attack is announced (2026-11-12, the vein eater). Marked is how every boss announced every attack
    // before: its area on the ground and the boss glowing the colour of its Tell. Hidden lays nothing on the ground
    // and gives no glow: only the wind-up shows it is coming; it is now an ordinary monster's alone (no boss attack is
    // Hidden since 2026-12-03, Docs/Bosses.md 경고 표시). Strong is for
    // the few blows that hurt most: the area on the ground and a warning sign over the boss.
    public enum AttackWarning : byte
    {
        Marked,
        Hidden,
        Strong,
        // A colour over the boss that says where to be (2026-11-28, R1b, the black knight's last phase): Near, red, is
        // a blow that hurts less the closer one stands (get in close); Far, blue, hurts more the closer (get away).
        // Its area is marked on the ground in that colour (World.Falloff).
        Near,
        Far,
        // Not an attack's: ground marked green as the place to stand (2026-11-28, the shadows behind the cave warden's
        // pillars from its core overload). Harmless, unheard, no blast.
        Safe,
    }

    // How a boss shows what is coming while it winds up (Docs/Bosses.md 전조 말, 2026-11-11, the research report's
    // candidate 9). Five kinds, each always drawn the same way for every boss, so a player who has learnt one fight
    // reads the next: Area, red marks filling in on the ground; Dash, a yellow path and the boss glowing yellow;
    // Gather, a gold circle pulsing to stand in together; Barrage, the boss flickering white with nothing on the
    // ground (shots are coming: keep moving); Call, the boss glowing violet (monsters are coming).
    public enum Tell : byte
    {
        None,
        Area,
        Dash,
        Gather,
        Barrage,
        Call,
    }

    // What a circle leaves on the ground after it lands (2026-11-13, the silk mother, boss_attacks.csv pool): a web
    // that snares whoever walks through it, or a pool of venom that hurts whoever stands in it.
    public enum PoolKind : byte
    {
        None,
        Web,
        Venom,
        // R2 (2026-11-28, T3): lava bites every World.GroundSeconds and slows (World.PlayerWadeSpeed), and cools into
        // rock when its time is up; shallow water only slows; a crack only bites; cooled rock does nothing and is
        // where a blast that spares rock cannot reach (AttackShape.Refuge), and where lava does not burn.
        Lava,
        Water,
        Crack,
        Rock,
        // R2b (2026-11-28, the cave warden): where it lands, a pillar of rock rises (BossProp, PropKind.Pillar) and
        // stands the seconds given: it stops the boss's shots and stuns the boss that charges into it. A trail raises
        // one where its last blast lands.
        Pillar,
        // R3 (2026-11-28, the antlion): a sand pit that drags whoever is in it toward its middle (World.PitPull) and
        // bites at the middle (HazardShape.Pit).
        Pit,
        // R4a (2026-11-28): where it lands a crystal of the queen's (PropKind.Crystal) or a banner of Morg's
        // (PropKind.Banner) stands the seconds given, breakable.
        Crystal,
        Banner,
    }

    public enum AttackTarget : byte
    {
        Nearest,
        Farthest,
        Random,
        // One copy of the attack for every player in the fight.
        Each,
        // Centred on the boss itself.
        Self,
        // Centred on the middle of its arena (R3, the antlion's maw).
        Middle,
        // Centred on its nearest standing banner (R4a, Morg's hellfire falls round its banner), or on someone at random
        // with none standing.
        Banner,
        // Round every sand pit of the boss's standing (R3 left over, the antlion's sand fountain: a pit's prop or a pit
        // laid on the ground), count circles each; round the target with none.
        Pits,
        // Where a fighter's roll last ended (N11, Hero Kyle's reading cut, World.BossEcho.cs): chosen only while one ended
        // a moment ago, so rolling the same way every time is what it falls on.
        Rolled,
        // N18 (EB6): the whole isle the target stands on (ArenaForm.Isles).
        Island,
        // N33 (EB10): the lit lamp of the fight (PropKind.Lamp) nearest its target, or the target with none lit.
        Lamp,
    }

    public sealed class BossAttack
    {
        internal BossAttack(
            string id,
            string name,
            IReadOnlyList<int> phases,
            AttackShape shape,
            AttackTarget target,
            float telegraph,
            int damage,
            float radius,
            float length,
            float angle,
            float width,
            int count,
            float spread,
            float speed,
            float cooldown,
            int weight,
            MonsterDefinition summon,
            AttackWarning warning = AttackWarning.Marked,
            PoolKind pool = PoolKind.None,
            float linger = 0,
            float pull = 0)
        {
            Pull = pull;
            Warning = warning;
            Pool = pool;
            Linger = linger;
            Id = id;
            Name = name;
            Phases = phases;
            Shape = shape;
            Target = target;
            Telegraph = telegraph;
            Damage = damage;
            Radius = radius;
            Length = length;
            Angle = angle;
            Width = width;
            Count = count;
            Spread = spread;
            Speed = speed;
            Cooldown = cooldown;
            Weight = weight;
            Summon = summon;
        }

        public string Id { get; }
        public string Name { get; }
        // Empty means every phase.
        public IReadOnlyList<int> Phases { get; }
        public AttackShape Shape { get; }
        public AttackTarget Target { get; }
        // Seconds of warning before it lands.
        public float Telegraph { get; private set; }
        public int Damage { get; private set; }
        // Circle radius, or projectile radius for a burst.
        public float Radius { get; private set; }
        // Cone, line and charge length in tiles from the boss's centre.
        public float Length { get; private set; }
        // Cone width in degrees, or the fan a burst spreads over (0 means all the way round).
        public float Angle { get; private set; }
        // Line and charge width in tiles.
        public float Width { get; private set; }
        // Circles per target, projectiles in a burst, or monsters summoned.
        public int Count { get; private set; }
        // How far extra circles scatter around their target, or how far from the boss summons appear.
        public float Spread { get; private set; }
        // Projectile or charge speed in tiles per second.
        public float Speed { get; private set; }
        // Seconds the boss rests after the attack lands.
        public float Cooldown { get; private set; }
        public int Weight { get; }
        public MonsterDefinition Summon { get; }
        // How plainly it is announced (warn column: blank, none or strong).
        public AttackWarning Warning { get; }

        // What each of its circles leaves behind once it has landed, and for how many seconds (pool column, "web:6").
        // A third part is the first phase it leaves it in ("lava:5:2"); a boost may change the seconds (linger).
        public PoolKind Pool { get; }
        public float Linger { get; private set; }

        // R3 (2026-11-28, T4, pull column): while it winds up, whoever is in reach is dragged at this many tiles a second
        // toward the middle of its area (the boss for a cone, line, charge or ring of its own), the whole arena over;
        // less than nothing pushes out from the middle instead, within a ring's safe middle (or a circle). Slower than
        // a walk, so it can be walked against (World.Drags).
        public float Pull { get; private set; }
        // 2026-11-29 (Docs/FinisherFixesA.md, pull column "a>b"): halfway through its wind-up the drag turns into this
        // one (World.PullFlipShare), the whole arena over: a pull that becomes a push, a push that becomes a pull. 0 for
        // none.
        public float PullThen { get; internal set; }
        // 2026-11-29 (boost turn=degrees, a cross): each repeat of it lies this much further round, so where one stood
        // clear of the last is under the next.
        public float Turn { get; private set; }

        // R4b (boost mimic=1): the boss's mirror images (AttackShape.Clone) lay it too, one after another. (boost
        // behind=1): it vanishes and comes out behind its target before it winds up (the crown wraith's grasp).
        public bool Mimic { get; private set; }
        public bool Behind { get; private set; }

        // R3·R4 left over (2026-11-28, Docs/BossRedesign.md 8): (boost back=seconds, a burst) its shots stop after this
        // long and come back to the boss (the void lord's ring); (boost cross=n, a charge) n of its images run through
        // the target too, crossing the boss's run, each World.CloneLag later and World.CloneShare as hard (the crown
        // wraith's phantom rush); (boost bend=tiles, a circle) where each lands is drawn this far toward the boss, as
        // its gravity bends them (the void lord's falling stars).
        public float Back { get; private set; }
        public int Cross { get; private set; }
        public float Bend { get; private set; }

        // EB10 (Docs/PostEndingBosses.md 2.2, World.FallenApostle.cs): (boost gaps=n, a burst or a guard) n openings are
        // left in its ring; (boost hop=1, a cone) with company, each cut after the first is made beside whoever is
        // farthest; (boost split=seconds, a line) the ground on both sides of it bursts that long after it; (boost
        // shed=tiles, a charge) it sheds a feather to each side every so many tiles it runs; (boost white=1, a burst)
        // white ones fly between its shots, faster; (boost plume=n, a leap) a ring of n feathers with openings goes out
        // once it has landed.
        public int Gaps { get; private set; }
        public bool Hop { get; private set; }
        public float Split { get; private set; }
        public float Shed { get; private set; }
        public bool White { get; private set; }
        public int Plume { get; private set; }

        // A burrow that chases (R3, T5, length its speed): the boss goes under and a mound (the antlion's sand, the
        // serpent's V of ripples) comes after the target at length tiles a second, stops World.MoundStop before the
        // end, and the boss bursts up where it stopped.
        public bool Chases => Shape == AttackShape.Burrow && Length > 0;
        // A mound that catches (spread, 2026-11-29, the antlion's swallow): it chases until it is under its target and
        // bursts spread seconds later (World.Chase), instead of stopping World.MoundStop before its telegraph ends.
        public bool Catches => Chases && Spread > 0;
        // A rain (speed, 2026-11-29, the vein eater's cave-in): a circle with speed lays nothing at once. From the start of
        // its telegraph it drops one rock round each fighter speed times a second, count drops in all, each marked its
        // telegraph before it lands, round where they stand now (World.RainDown): the way out is to keep moving.
        public bool Rains => Shape == AttackShape.Circle && Speed > 0;
        public int PoolFrom { get; internal set; } = 1;
        // F3 (2026-11-29, Docs/BossFinishers.md 2, the crystal queen's crystal prison, pool "cage:seconds"): crystals rise
        // in a ring round each target as it winds up (World.RaiseCage) and stand for the pool's seconds; nothing rises
        // where it lands.
        public bool Cage { get; internal set; }
        // F3 (boost rim=1, a charge: Shigure's three lotus flashes): before each run the boss comes out at the arena's
        // rim across from its target, each run from another place on it (World.FromRim), so standing far is not safe.
        public bool Rim { get; private set; }
        // Finisher review B (2026-11-29, boost recall=1, a charge with rim: Shigure's lotus flashes): its runs are planned
        // as it winds up and shown one after another, harmless, then run at once, unmarked, each lane its width wide
        // (World.Recall). Whoever remembered the three lanes stands where none of them goes.
        public bool Recall { get; private set; }
        // Finisher review B (boost flood=N, the crown wraith's storm brand): as it is named, N puddles of its own spill
        // over the floor for a while (World.Flood), and its lightning runs on through every puddle touching a lit one.
        public int Flood { get; private set; }
        // Finisher review B (boost heralds=N, the crown wraith's procession): in its phases the boss keeps forming images
        // of itself, up to N, that stand and break (World.Heralds); as it is cast it and each of them throw a lance at
        // the players' feet one after another.
        public int Heralds { get; private set; }
        // Finisher review 3 (boost seep=seconds, the crown wraith's sunken hands): in its phases one more puddle of the
        // boss's seeps up every so many seconds (World.Seep), up to World.MostPuddles, the oldest drying first.
        public float Seep { get; private set; }
        // Finisher review 3 (boost band=tiles, a star cross: the lava titan's rift): a ring from this many tiles out to
        // the arms' length lands with them (World.LayHazards), struck once with the arms.
        public float Band { get; private set; }
        // The groggy column (Docs/BossPace.md): how many seconds the boss is worn out after this finisher; 0 for
        // World.GroggySeconds.
        public float Groggy { get; internal set; }
        // Finisher review B (warn doom, the black knight's judgement): a finisher that is easy to read and so hurts past
        // a full bar (HitKind.Doom). Warned as strong.
        public bool Doom { get; internal set; }

        // Another attack of the same boss laid at the same moment on the same target, landing FollowDelay seconds
        // after this one (2026-11-25, follow column "attack:seconds"). The gap is longer than a roll's unhurt moment and
        // shorter than its cooldown, so the roll that clears the first does not clear the second: the way out of one
        // is to walk, or to roll out of both at once.
        public BossAttack FollowUp { get; internal set; }
        public float FollowDelay { get; internal set; }

        // A finisher chosen only once this other attack of its boss has been cast since it last came, and what that one
        // leaves (pillars, crystals, webs) still stands (2026-11-29, after column: an earlier phase's finisher that lays
        // the way through a later one; World.FinisherReady).
        public BossAttack After { get; internal set; }

        // A pair's joint attack (EB1): both bodies have one of this id, the first chooses it and both lay it at once,
        // each its own row (World.BossTwin.cs). On the sheet's own attack (Base), not its phases' copies.
        public bool Joint { get; internal set; }

        // An echo (N6, echo column "boss:attack", World.BossEcho.cs): another boss's blow relived by this one, its own row
        // with its own numbers. Chosen only in a world where that boss has been felled.
        public BossDefinition EchoOf { get; internal set; }
        public BossAttack EchoFrom { get; internal set; }

        // Whether it may come again straight after itself (boost repeat, and a raging boss's one more: World.Rage).
        public bool CanRepeat => !(Shape == AttackShape.Charge || Shape == AttackShape.Spiral || Shape == AttackShape.Summon
            || Shape == AttackShape.Counter || Shape == AttackShape.Vent || Shape == AttackShape.Refuge || Shape == AttackShape.Burrow && !Chases
            || Shape == AttackShape.Leap || Shape == AttackShape.Pluck || Shape == AttackShape.Orbit || Shape == AttackShape.Eat || Shape == AttackShape.Cover
            || Shape == AttackShape.Tether || Shape == AttackShape.Wave || Shape == AttackShape.Close || Shape == AttackShape.Half
            || Shape == AttackShape.Order || Shape == AttackShape.Beam || Shape == AttackShape.Mark || Shape == AttackShape.Bands
            || Shape == AttackShape.Clone || Shape == AttackShape.Hands || Shape == AttackShape.Rewind || Shape == AttackShape.Cord || Shape == AttackShape.Swap || Shape == AttackShape.Sweep
            || Shape == AttackShape.Pass || Shape == AttackShape.Swallow || Shape == AttackShape.Wind || Shape == AttackShape.Flash || Shape == AttackShape.Swarm
            || Shape == AttackShape.Feathers || Shape == AttackShape.Guard || Shape == AttackShape.Skyfall || Shape == AttackShape.Judge || Shape == AttackShape.Snuff
            || Shape == AttackShape.Shade || Shape == AttackShape.Lou || Shape == AttackShape.Steps || Shape == AttackShape.Crown);

        // Whether it marks ground that lands by itself when the telegraph ends (what a follow-up may be).
        public bool LaysAreas => Shape switch
        {
            AttackShape.Circle or AttackShape.Cone or AttackShape.Line or AttackShape.Ring or AttackShape.Cross or AttackShape.Trail => true,
            _ => false,
        };

        // A burrow or a leap: the boss is away (out of reach) while it winds up and comes down on the target. So is one
        // that crosses the arena, and one that comes up in the middle to swallow it (a refuge with target middle, EB6).
        public bool GoesAway => Shape == AttackShape.Burrow || Shape == AttackShape.Leap || Shape == AttackShape.Orbit || Shape == AttackShape.Pass || Shape == AttackShape.Skyfall
            || Shape == AttackShape.Refuge && Target == AttackTarget.Middle;

        public bool InPhase(int phase) => Phases.Count == 0 || Phases.Contains(phase);

        // The awakenings it is used in (boss_attacks.csv awaken, EB6 N19, World.BossAwaken.cs): all of them when not given.
        public int AwakenFrom { get; internal set; }
        public int AwakenTo { get; internal set; } = int.MaxValue;
        public bool InAwakening(int awakening) => awakening >= Base.AwakenFrom && awakening <= Base.AwakenTo;

        // ---- Phases made harder (2026-11-28, Docs/BossRedesign.md 4.2): the attack as a later phase uses it, built
        // when the sheet is read: its telegraph shorter by the boss's tempo (bosses.csv tempo) and its boost
        // (boss_attacks.csv boost) on top. The engine and the screen both read the phase's copy, so a wind-up drawn
        // for it lasts as long as the host's. The copies keep the sheet attack as their Base (its place in the list). ----

        // The attack as the sheet has it; itself for the sheet's own.
        public BossAttack Base => _base ?? this;
        BossAttack _base;
        // The phase this copy is for (0 for the sheet's own).
        public int ForPhaseNumber { get; private set; }
        // How many more times it comes straight after itself (boost repeat), each wound up in less time (Again) and
        // hitting softer (RepeatShare). A charge runs again by its count instead.
        public int Repeat { get; private set; }
        // How much of its telegraph a run after the first takes (World.AgainTelegraph unless a boost says).
        public float Again { get; private set; } = DefaultAgain;
        public const float DefaultAgain = 0.5f;
        // The most seconds it may wait past its telegraph before it lands (boost hold, 2026-11-28 R1b: the late blow).
        // The host waits 0.4 to 1 of it, rolled as the wind-up begins (World.StartTelegraph); its mark fills in its
        // telegraph and then blinks while it waits, so the wait is not given away, and World.CueSeconds before the
        // blow the boss gives its tell (SimEventType.Cue).
        public float Hold { get; private set; }
        // What a repeated blow hits for, of the first's (Docs/Difficulty.md: a blow that follows at once is a share).
        public const float RepeatShare = 0.6f;
        // The shortest telegraphs a phase may bring an attack down to: an ordinary one, a strong one (the person's
        // finishers), and a run after the first. One already shorter keeps its own.
        public const float LeastTelegraph = 0.5f;
        public const float LeastStrongTelegraph = 1.2f;
        public const float LeastAgainTelegraph = 0.3f;

        BossAttack[] _phases;

        // The copy a phase uses; itself when the boss has no copy for it.
        public BossAttack ForPhase(int phase) =>
            _phases != null && phase >= 1 && phase < _phases.Length && _phases[phase] != null ? _phases[phase] : this;

        // A run after the first: the same, wound up in less time and hitting for a share (Repeat).
        public BossAttack RepeatForm { get; private set; }

        // What a beaten attack lays, in the sheet's order (AttackShape.Beats); shared with its phases' forms.
        public IReadOnlyList<BossBeat> Beats => _beats;
        readonly List<BossBeat> _beats = new List<BossBeat>();
        internal void AddBeat(BossBeat beat) => _beats.Add(beat);
        public BossBeat BeatAt(int index) => index >= 1 && index <= _beats.Count ? _beats[index - 1] : null;

        // Seconds a run after the first winds up for, the same on the host and the screen. A charge's later run is
        // quick (a share of a hit, Docs/Difficulty.md); a repeated blow lands no sooner than RepeatBeatSeconds after
        // the last, so there is time to walk out of it or to roll through it (World.RollGapSeconds).
        public float AgainSeconds => Shape == AttackShape.Charge || Shape == AttackShape.Pass
            ? Math.Max(Telegraph * Again, Math.Min(Telegraph, LeastAgainTelegraph))
            // A mound that comes again chases a moment before it stops (R3).
            : Chases ? Math.Max(Telegraph * Again, World.MoundStop + LeastChase)
            : Math.Max(Telegraph * Again, RepeatBeatSeconds - RepeatGapSeconds);

        // The least a mound chases before it stops (R3).
        public const float LeastChase = 0.5f;

        // The least between a blow and its repeat landing.
        public const float RepeatBeatSeconds = 0.9f;
        // The pause between a blow and its repeat: the follow-through, then the next wind-up (World.UpdateBoss).
        public const float RepeatGapSeconds = 0.15f;

        BossAttack Copy()
        {
            var copy = (BossAttack)MemberwiseClone();
            copy.RepeatForm = null;
            return copy;
        }

        // Builds every phase's copy: telegraph by tempo (phase 1 keeps the sheet's), then the boost for that phase.
        // Speeds of shots, charges and trails go up with the move tempo.
        internal void BuildPhases(int phaseCount, IReadOnlyList<float> telegraphTempo, IReadOnlyList<float> moveTempo, IReadOnlyDictionary<int, IReadOnlyList<Boost>> boosts)
        {
            _phases = new BossAttack[phaseCount + 1];
            for (int phase = 1; phase <= phaseCount; phase++)
            {
                var copy = phase == 1 ? this : Copy();
                copy._base = this;
                copy.ForPhaseNumber = phase;
                float floor = Warning == AttackWarning.Strong ? LeastStrongTelegraph : LeastTelegraph;
                float tempo = phase - 1 < telegraphTempo.Count ? telegraphTempo[phase - 1] : 1;
                float move = phase - 1 < moveTempo.Count ? moveTempo[phase - 1] : 1;
                if (copy != this)
                {
                    copy.Telegraph = Math.Max(Telegraph * tempo, Math.Min(Telegraph, floor));
                    if (Speed != 0) copy.Speed = Speed * move;
                }
                if (boosts.TryGetValue(phase, out var list))
                {
                    foreach (var boost in list) boost.Apply(copy);
                    if (copy.Telegraph < Math.Min(Telegraph, floor)) copy.Telegraph = Math.Min(Telegraph, floor);
                }
                if (copy.Repeat > 0 || CanRepeat)
                {
                    var again = copy.Copy();
                    again.Telegraph = copy.AgainSeconds;
                    again.Damage = Math.Max(1, (int)MathF.Round(copy.Damage * RepeatShare));
                    again.Repeat = 0;
                    again.Hold = 0;
                    copy.RepeatForm = again;
                }
                _phases[phase] = copy;
            }
        }

        // One change a phase makes to an attack (boost column, "count+1", "tele*0.8", "repeat=2").
        public readonly struct Boost
        {
            public Boost(string field, char op, float value)
            {
                Field = field;
                Op = op;
                Value = value;
            }

            public string Field { get; }
            public char Op { get; }
            public float Value { get; }

            public static readonly string[] Fields = { "count", "repeat", "tele", "again", "radius", "length", "angle", "width", "spread", "speed", "cooldown", "hold", "linger", "pull", "mimic", "behind", "back", "cross", "bend", "rim", "turn", "recall", "flood", "heralds", "seep", "band", "gaps", "hop", "split", "shed", "white", "plume" };

            float On(float now) => Op == '+' ? now + Value : Op == '*' ? now * Value : Value;

            internal void Apply(BossAttack a)
            {
                switch (Field)
                {
                    case "count": a.Count = Math.Max(0, (int)MathF.Round(On(a.Count))); break;
                    case "repeat": a.Repeat = Math.Max(0, (int)MathF.Round(On(a.Repeat))); break;
                    case "tele": a.Telegraph = On(a.Telegraph); break;
                    case "again": a.Again = On(a.Again); break;
                    case "radius": a.Radius = On(a.Radius); break;
                    case "length": a.Length = On(a.Length); break;
                    case "angle": a.Angle = On(a.Angle); break;
                    case "width": a.Width = On(a.Width); break;
                    case "spread": a.Spread = On(a.Spread); break;
                    case "speed": a.Speed = On(a.Speed); break;
                    case "cooldown": a.Cooldown = On(a.Cooldown); break;
                    case "hold": a.Hold = Math.Max(0, On(a.Hold)); break;
                    case "linger": a.Linger = Math.Max(0, On(a.Linger)); break;
                    case "pull": a.Pull = On(a.Pull); break;
                    case "mimic": a.Mimic = On(a.Mimic ? 1 : 0) > 0; break;
                    case "behind": a.Behind = On(a.Behind ? 1 : 0) > 0; break;
                    case "back": a.Back = Math.Max(0, On(a.Back)); break;
                    case "cross": a.Cross = Math.Max(0, (int)MathF.Round(On(a.Cross))); break;
                    case "bend": a.Bend = Math.Max(0, On(a.Bend)); break;
                    case "rim": a.Rim = On(a.Rim ? 1 : 0) > 0; break;
                    case "turn": a.Turn = On(a.Turn); break;
                    case "recall": a.Recall = On(a.Recall ? 1 : 0) > 0; break;
                    case "flood": a.Flood = Math.Max(0, (int)MathF.Round(On(a.Flood))); break;
                    case "heralds": a.Heralds = Math.Max(0, (int)MathF.Round(On(a.Heralds))); break;
                    case "seep": a.Seep = Math.Max(0, On(a.Seep)); break;
                    case "band": a.Band = Math.Max(0, On(a.Band)); break;
                    case "gaps": a.Gaps = Math.Max(0, (int)MathF.Round(On(a.Gaps))); break;
                    case "hop": a.Hop = On(a.Hop ? 1 : 0) > 0; break;
                    case "split": a.Split = Math.Max(0, On(a.Split)); break;
                    case "shed": a.Shed = Math.Max(0, On(a.Shed)); break;
                    case "white": a.White = On(a.White ? 1 : 0) > 0; break;
                    case "plume": a.Plume = Math.Max(0, (int)MathF.Round(On(a.Plume))); break;
                }
            }
        }

        // How close the boss must get to its target before starting; cones, lines and charges need to reach.
        public float Range => Shape switch
        {
            AttackShape.Cone => Length * 0.8f,
            AttackShape.Swallow => Length * 0.8f,
            AttackShape.Line => Length * 0.9f,
            AttackShape.Beam => Length * 0.9f,
            AttackShape.Charge => Length,
            AttackShape.Circle => 14,
            AttackShape.Share => 14,
            AttackShape.Trail => Length,
            AttackShape.Cross => 14,
            AttackShape.Feathers => Length * 0.8f,
            AttackShape.Beats when Length > 0 => Length,
            _ => float.PositiveInfinity,
        };
    }

    public sealed class BossDefinition
    {
        // The place of the story (places.csv id) whose arena the boss waits in, or null for the caves' own arenas in
        // sheet order (2026-11-10).
        public string Place { get; internal set; }
        // place "gate:<biome>" (EB1): no arena in the field; its lair's door stands in a deep room of that biome
        // (DungeonPocket.LairGates), found from the map as made, so worlds made before it have it too.
        public Biome? GateBiome { get; internal set; }
        // Or behind its own gate in a place of the story (places.csv), place gate:<its id>: the royal city's castle.
        public string GatePlace { get; internal set; }
        // The one whose bed that gate stands by (place gate:<place>:<characters.csv id>, EB7), or null: it stands where
        // each player's ending has taken them (DungeonGate.Follows).
        public string GateFollows { get; internal set; }
        // It falls apart into a swarm (EB4 N3): what it called gets up again from its spores, its bands hang on a banner.
        public bool Swarms => Attacks.Any(a => a.Shape == AttackShape.Swarm);

        // Its cuts fall where its target mostly rolls (EB2, World.HeroKyle.cs).
        public bool ReadsHabits => _readsHabits ??= Attacks.Any(a => a.Beats.Any(b => b.From == BeatFrom.Habit || b.From == BeatFrom.Step || b.Aim == BeatAim.Habit));
        bool? _readsHabits;

        // Met only behind a gate of its own, not in an arena of the field.
        public bool HasGate => GateBiome != null || GatePlace != null;

        // A pair (EB1, twin column): the first row names the second by its id and both point at each other. The second is
        // not a boss of its own: it has no arena, gate, record or drop, and only comes with the first.
        public BossDefinition Twin { get; internal set; }
        public bool IsSecond { get; internal set; }

        // The attack a hazard's cause names (HazardState.Cause, one up): its own, then its twin's after them. Null past both.
        public (BossDefinition Boss, BossAttack Attack) AttackOf(int cause)
        {
            if (cause < 1) return (null, null);
            if (cause <= Attacks.Count) return (this, Attacks[cause - 1]);
            cause -= Attacks.Count;
            return Twin != null && cause <= Twin.Attacks.Count ? (Twin, Twin.Attacks[cause - 1]) : ((BossDefinition)null, (BossAttack)null);
        }

        // The other way round, for the first of a pair or a boss alone: 0 when neither has it.
        public int CauseOf(BossAttack attack)
        {
            for (int c = 1; c <= Attacks.Count + (Twin?.Attacks.Count ?? 0); c++)
                if (AttackOf(c).Attack == attack) return c;
            return 0;
        }

        // How it closes in (2026-11-12, gait column): blank walks at its speed; burst darts in a sudden rush and then all
        // but stops, over and over (the shrine samurai), a little faster than walking on the whole.
        public bool Bursts { get; internal set; }
        // gait float (EB6): it hangs over the void, so holes and walls do not stop it, and trails a long body (BodyWay).
        public bool Floats { get; internal set; }

        readonly List<BossAttack> _attacks = new List<BossAttack>();

        internal BossDefinition(
            string id,
            string name,
            int health,
            int healthPerPlayer,
            int armor,
            float speed,
            float radius,
            IReadOnlyList<int> thresholds,
            float roar,
            float roarRadius,
            int roarDamage,
            int dropCount,
            int dropLevel,
            Rarity dropRarity,
            int runeCount,
            int potionCount,
            string materialId,
            int materialCount,
            SkillTag element = SkillTag.None)
        {
            Element = element;
            Id = id;
            Name = name;
            Health = health;
            HealthPerPlayer = healthPerPlayer;
            Armor = armor;
            Speed = speed;
            Radius = radius;
            Thresholds = thresholds;
            Roar = roar;
            RoarRadius = roarRadius;
            RoarDamage = roarDamage;
            DropCount = dropCount;
            DropLevel = dropLevel;
            DropRarity = dropRarity;
            RuneCount = runeCount;
            PotionCount = potionCount;
            MaterialId = materialId;
            MaterialCount = materialCount;
        }

        public string Id { get; }
        public string Name { get; }
        public int Health { get; }
        // Extra health, in percent of Health, for every player past the first.
        public int HealthPerPlayer { get; }
        public int Armor { get; }
        public float Speed { get; }
        public float Radius { get; }
        // Health percentages where the next phase starts, highest first. Two thresholds make three phases.
        public IReadOnlyList<int> Thresholds { get; }
        public int PhaseCount => Thresholds.Count + 1;
        // Seconds the boss roars between phases, unhurt, before a blast around itself.
        public float Roar { get; }
        public float RoarRadius { get; }
        public int RoarDamage { get; }
        // Items dropped for each player in the fight, at this item level and at least this rarity. Beating the
        // boss also raises every later drop to at least DropLevel, which is how a boss opens the next step of gear.
        public int DropCount { get; }
        public int DropLevel { get; }
        public Rarity DropRarity { get; }
        // Runes and consumables dropped for each player in the fight.
        public int RuneCount { get; }
        public int PotionCount { get; }
        // A material from materials.csv, and how many for each player in the fight.
        public string MaterialId { get; }
        public int MaterialCount { get; }
        // What only it leaves (bosses.csv trophy), one a fight for each fighter on top of its material: what its gear is
        // made from (BossForge). One whose own material already is that says nothing there, and leaves that many a fight.
        public string TrophyId { get => _trophy ?? MaterialId; internal set => _trophy = value; }
        public int TrophyCount => _trophy != null ? 1 : MaterialCount;
        public bool HasTrophy => _trophy != null;
        string _trophy;
        // The character level the fight is made for (bosses.csv level, 2026-11-09; 0 when not given), shown on the
        // boss bar.
        public int Level { get; internal set; }
        // The element of every attack (bosses.csv element): fire burns whoever it hits, cold slows them.
        public SkillTag Element { get; }
        // How much less damage it takes from each element (bosses.csv resist), negative for a weakness.
        public ElementResists Resists { get; internal set; } = ElementResists.None;
        public int Resist(SkillTag element) => Resists.Of(element);
        public IReadOnlyList<BossAttack> Attacks => _attacks;
        // What its arena is made to look like and how it comes in (arenas.csv, ArenaSheet), or null with no row.
        public ArenaDefinition Arena { get; internal set; }

        internal void Add(BossAttack attack) => _attacks.Add(attack);

        // How much shorter its telegraphs are in each phase (bosses.csv tempo "0.85|0.75" for phases 2 and 3;
        // Docs/BossRedesign.md 4.2), and how much faster it walks, charges and shoots.
        public IReadOnlyList<float> TelegraphTempo { get; internal set; } = DefaultTelegraphTempo;
        public static readonly IReadOnlyList<float> DefaultTelegraphTempo = new[] { 1f, 0.85f, 0.75f };
        public static readonly IReadOnlyList<float> MoveTempo = new[] { 1f, 1.1f, 1.2f };

        // ---- R2 (2026-11-28, Docs/BossRedesign.md 7.1 T3·T9; BossTerrainSheet) ----
        // The ground that closes in from the arena's edge from a phase on (edge column), or null.
        public BossEdge Edge { get; internal set; }
        // What stands in the arena from each phase (props column; index by phase, null where it changes nothing).
        public IReadOnlyList<IReadOnlyList<(PropKind Kind, int Count)>> PropsByPhase { get; internal set; } = BossTerrainSheet.NoProps;
        // How it rages in each phase (rage column; index by phase, null for not at all).
        public IReadOnlyList<BossRage> RageByPhase { get; internal set; } = BossTerrainSheet.NoRage;
        public BossRage RageIn(int phase) => phase >= 0 && phase < RageByPhase.Count ? RageByPhase[phase] : null;

        // R4a (2026-11-28, Docs/BossRedesign.md 7.1 T9 막간): what it does as it comes into a phase, unhurt (interlude
        // column), or null.
        public BossInterlude Interlude { get; internal set; }

        // How far it can be called back awakened once felled (bosses.csv awaken, EB6 N19, World.BossAwaken.cs): 0 for not
        // at all.
        public int Awakenings { get; internal set; }

        // How long it stands after a plain blow, and after one that carried it far (bosses.csv rest; World.NoteRest).
        public float LeastRest { get; internal set; } = World.LeastRest;
        public float MostRest { get; internal set; } = World.MostRest;
        // Resting, it walks up to this near to the one it is after (bosses.csv close; World.CloseIn). 0: it stands where it is.
        public float ClosesTo { get; internal set; }
        // Its own table of awakenings (boss_awaken.csv, BossAwakenSheet), the first step first; empty for the rift
        // defence's (rift_stages.csv).
        public IReadOnlyList<BossAwakenStep> AwakenSteps { get; internal set; } = Array.Empty<BossAwakenStep>();
        // Its health and its blows at an awakening, against as it first was.
        public BossAwakenStep AwakenStep(int awakening)
        {
            if (awakening <= 0) return BossAwakenStep.None;
            if (AwakenSteps.Count > 0) return AwakenSteps[Math.Min(awakening, AwakenSteps.Count) - 1];
            var row = RiftStageSheet.Current.Of(awakening);
            return new BossAwakenStep(row.Health, row.Damage, row.Health);
        }
    }

    public sealed class BossData
    {
        internal BossData(IReadOnlyList<BossDefinition> bosses, IReadOnlyList<string> errors)
        {
            Bosses = bosses;
            Errors = errors;
        }

        public IReadOnlyList<BossDefinition> Bosses { get; }

        // The fights: every boss but the second of a pair (BossDefinition.Twin), who comes with the first.
        public IEnumerable<BossDefinition> Fights => Bosses.Where(b => !b.IsSecond);
        public IReadOnlyList<string> Errors { get; }
        public bool Success => Errors.Count == 0;
        // The arenas' sheet, once read (ArenaSheet.Parse); null before it, and every arena is plain.
        public ArenaData Arenas { get; internal set; }

        public BossDefinition Find(string id) =>
            Bosses.FirstOrDefault(b => b.Id == id) ?? throw new ArgumentException($"Unknown boss '{id}'.", nameof(id));
    }

    // Reads Assets/_Project/Data/Bosses: bosses.csv for the bosses and boss_attacks.csv for what they do.
    // Columns are explained in Docs/Bosses.md.
    public static class BossSheet
    {
        public const string BossesFile = "bosses.csv";
        public const string AttacksFile = "boss_attacks.csv";

        public static BossData Parse(string bossesCsv, string attacksCsv, MonsterData monsters, string beatsCsv = null, string awakenCsv = null)
        {
            var errors = new List<string>();
            var bosses = ParseBosses(bossesCsv, errors);
            ParseAttacks(attacksCsv, bosses, monsters, errors);
            BossBeatSheet.Parse(beatsCsv, bosses, errors);
            CheckTwins(bosses, errors);
            BossAwakenSheet.Parse(awakenCsv, bosses, errors);
            foreach (var boss in bosses)
            {
                for (int phase = 1; phase <= boss.PhaseCount; phase++)
                {
                    if (!boss.Attacks.Any(a => a.InPhase(phase) && a.InAwakening(0) && a.Weight > 0))
                        errors.Add($"{AttacksFile}: '{boss.Id}'는 {phase}페이즈에 쓸 공격이 없습니다.");
                }
            }
            return new BossData(bosses, errors);
        }

        // twin column: the first of a pair names the second, a later row with the same phases; an attack id both have is
        // laid by both at once (BossAttack.Joint). The shapes only a pair can lay need one.
        static void CheckTwins(List<BossDefinition> bosses, List<string> errors)
        {
            foreach (var boss in bosses.Where(b => b.Twin != null && !b.IsSecond))
            {
                if (!boss.Thresholds.SequenceEqual(boss.Twin.Thresholds)) errors.Add($"{BossesFile}: '{boss.Id}'와 짝 '{boss.Twin.Id}'의 phases가 같아야 합니다.");
                foreach (var attack in boss.Attacks)
                {
                    var other = boss.Twin.Attacks.FirstOrDefault(a => a.Id == attack.Id);
                    if (other == null) continue;
                    if (other.Shape != attack.Shape || other.Telegraph != attack.Telegraph) errors.Add($"{AttacksFile}: 합동 공격 '{attack.Id}'는 두 줄의 shape와 telegraph가 같아야 합니다.");
                    if (other.Weight != 0) errors.Add($"{AttacksFile}: 합동 공격 '{attack.Id}'는 첫 몸만 고릅니다. '{boss.Twin.Id}' 줄의 weight는 0입니다.");
                    attack.Joint = other.Joint = true;
                }
                if (boss.Twin.Attacks.Any(a => a.Warning == AttackWarning.Strong && !a.Joint)) errors.Add($"{AttacksFile}: 필살기는 첫 몸 '{boss.Id}'만 가집니다('{boss.Twin.Id}').");
            }
            foreach (var boss in bosses)
                foreach (var attack in boss.Attacks.Where(a => (a.Shape == AttackShape.Cord || a.Shape == AttackShape.Swap) && !a.Joint))
                    errors.Add($"{AttacksFile}: '{attack.Id}'({attack.Shape})는 짝 보스의 합동 공격이어야 합니다.");
        }

        static Biome? GateOf(string place) =>
            place.StartsWith("gate:", StringComparison.Ordinal) && GatePlaceOf(place) == null ? SheetValues.ParseEnum<Biome>(place.Substring(5), "place") : (Biome?)null;

        // A place's id is in small letters, a biome's name begins with a capital.
        static string GatePlaceOf(string place) =>
            place.StartsWith("gate:", StringComparison.Ordinal) && place.Length > 5 && char.IsLower(place[5]) ? place.Substring(5).Split(':')[0] : null;

        static string GateFollowsOf(string place) => GatePlaceOf(place) != null && place.Split(':') is { Length: 3 } parts ? parts[2] : null;

        // bosses.csv rest: "3|3.5", the seconds after a plain blow and the most after one that carried it far; empty, the usual.
        static (float Least, float Most) Rest(string cell)
        {
            if (cell.Length == 0) return (World.LeastRest, World.MostRest);
            var parts = cell.Split('|');
            if (parts.Length != 2) throw new FormatException($"rest는 '3|3.5'처럼 적습니다('{cell}').");
            float least = SheetValues.ParseDecimal(parts[0], "rest"), most = SheetValues.ParseDecimal(parts[1], "rest");
            if (least < World.LeastRest || most < least || most > 6) throw new FormatException($"rest는 {World.LeastRest:0.#}초 이상 6초 이하이고 작은 수부터 적습니다('{cell}').");
            return (least, most);
        }

        // bosses.csv close: how near it walks up to whom it is after as it rests; empty, it stays where its blow left it.
        static float Closes(string cell)
        {
            if (cell.Length == 0) return 0;
            float near = SheetValues.ParseDecimal(cell, "close");
            if (near < 1.5f || near > 6) throw new FormatException($"close는 1.5칸 이상 6칸 이하입니다('{cell}').");
            return near;
        }

        // bosses.csv awaken: the highest awakening, up to the rows of rift_stages.csv it is worked out from (or its own of boss_awaken.csv).
        static int Awakenings(CsvRow row)
        {
            int most = Whole(row, "awaken");
            if (most > World.MaxRiftStage) throw new FormatException($"awaken은 0~{World.MaxRiftStage}입니다('{row["awaken"]}').");
            return most;
        }

        // boss_attacks.csv awaken: "3" from that awakening on, "0-2" only in those; empty for all of them.
        static int AwakenPart(string cell, int part)
        {
            if (cell.Length == 0) return part == 0 ? 0 : int.MaxValue;
            var parts = cell.Split('-');
            int from = parts.Length <= 2 ? SheetValues.ParseNumber(parts[0], "awaken") : throw new FormatException($"awaken은 '3' 또는 '0-2'입니다('{cell}').");
            int to = parts.Length == 2 ? SheetValues.ParseNumber(parts[1], "awaken") : int.MaxValue;
            if (to < from) throw new FormatException($"awaken은 작은 단계부터 적습니다('{cell}').");
            return part == 0 ? from : to;
        }

        static List<BossDefinition> ParseBosses(string csv, List<string> errors)
        {
            var bosses = new List<BossDefinition>();
            var twins = new List<(string, string)>();
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns(
                "id", "name", "health", "health_per_player", "armor", "speed", "radius", "phases", "roar", "roar_radius", "roar_damage");
            if (missing.Count > 0)
            {
                errors.Add($"{BossesFile}: 열이 없습니다: {string.Join(", ", missing)}");
                return bosses;
            }

            foreach (var row in table.Rows)
            {
                TryRow(BossesFile, row, errors, () =>
                {
                    string id = row["id"];
                    if (!SheetValues.IsValidId(id)) throw new FormatException($"id '{id}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
                    if (bosses.Any(b => b.Id == id)) throw new FormatException($"id '{id}'가 이미 있습니다.");
                    var thresholds = SplitList(row["phases"]).Select(t => SheetValues.ParseNumber(t, "phases")).ToList();
                    if (thresholds.Any(t => t <= 0 || t >= 100)) throw new FormatException("phases는 1~99 사이 생명력 비율이어야 합니다. 예: 66|33");
                    if (thresholds.Zip(thresholds.Skip(1), (a, b) => a <= b).Any(wrong => wrong))
                        throw new FormatException("phases는 큰 수부터 적습니다. 예: 66|33");

                    bosses.Add(new BossDefinition(
                        id,
                        Required(row, "name"),
                        Positive(SheetValues.ParseNumber(row["health"], "health"), "health"),
                        SheetValues.ParseNumber(row["health_per_player"], "health_per_player"),
                        SheetValues.ParseNumber(row["armor"], "armor"),
                        SheetValues.ParseDecimal(row["speed"], "speed"),
                        Positive(SheetValues.ParseDecimal(row["radius"], "radius"), "radius"),
                        thresholds,
                        SheetValues.ParseDecimal(row["roar"], "roar"),
                        SheetValues.ParseDecimal(row["roar_radius"], "roar_radius"),
                        SheetValues.ParseNumber(row["roar_damage"], "roar_damage"),
                        Whole(row, "drop_count"),
                        Math.Max(1, Whole(row, "drop_level")),
                        row["drop_rarity"].Length == 0 ? Rarity.Common : SheetValues.ParseEnum<Rarity>(row["drop_rarity"], "drop_rarity"),
                        Whole(row, "rune_count"),
                        Whole(row, "potion_count"),
                        row["material"],
                        Whole(row, "material_count"),
                        row["element"].Length == 0 ? SkillTag.None : ElementResists.Element(row["element"])) { Resists = ElementResists.Parse(row["resist"], ElementResists.BossCap), Level = Whole(row, "level"), Place = row["place"].Length == 0 ? null : row["place"], GateBiome = GateOf(row["place"]), GatePlace = GatePlaceOf(row["place"]), GateFollows = GateFollowsOf(row["place"]), Bursts = Gait(row["gait"]), Floats = row["gait"] == "float", TelegraphTempo = Tempo(row["tempo"]),
                        Edge = BossTerrainSheet.Edge(row["edge"], thresholds.Count + 1), PropsByPhase = BossTerrainSheet.Props(row["props"], thresholds.Count + 1),
                        RageByPhase = BossTerrainSheet.Rage(row["rage"], thresholds.Count + 1), Interlude = BossTerrainSheet.Interlude(row["interlude"], thresholds.Count + 1), Awakenings = Awakenings(row),
                        LeastRest = Rest(row["rest"]).Least, MostRest = Rest(row["rest"]).Most,
                        ClosesTo = Closes(row["close"]), TrophyId = row["trophy"].Length == 0 ? null : row["trophy"] });
                    if (row["twin"].Length > 0) twins.Add((id, row["twin"]));
                });
            }
            foreach (var (first, second) in twins)
            {
                var a = bosses.Find(b => b.Id == first);
                var b2 = bosses.Find(b => b.Id == second);
                if (a == null) continue;
                if (b2 == null || b2 == a || a.Twin != null || b2.Twin != null || b2.Place != null) errors.Add($"{BossesFile}: '{first}'의 twin '{second}'는 다른 짝이 없고 place가 빈 다른 보스 줄이어야 합니다.");
                else
                {
                    a.Twin = b2;
                    b2.Twin = a;
                    b2.IsSecond = true;
                    b2.Place = a.Place;
                    b2.GateBiome = a.GateBiome;
                    b2.GatePlace = a.GatePlace;
                    b2.GateFollows = a.GateFollows;
                }
            }
            return bosses;
        }

        static void ParseAttacks(string csv, List<BossDefinition> bosses, MonsterData monsters, List<string> errors)
        {
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns(
                "boss", "id", "name", "phases", "shape", "target", "telegraph", "damage", "radius", "length", "angle",
                "width", "count", "spread", "speed", "cooldown", "weight", "summon");
            if (missing.Count > 0)
            {
                errors.Add($"{AttacksFile}: 열이 없습니다: {string.Join(", ", missing)}");
                return;
            }
            var follows = new List<(BossAttack, BossDefinition, string, int)>();
            var afters = new List<(BossAttack, BossDefinition, string, int)>();
            var echoes = new List<(BossAttack, string, int)>();
            var boosts = new Dictionary<BossAttack, IReadOnlyDictionary<int, IReadOnlyList<BossAttack.Boost>>>();

            foreach (var row in table.Rows)
            {
                TryRow(AttacksFile, row, errors, () =>
                {
                    var boss = bosses.FirstOrDefault(b => b.Id == row["boss"])
                        ?? throw new FormatException($"보스 '{row["boss"]}'가 {BossesFile}에 없습니다.");
                    string id = row["id"];
                    if (!SheetValues.IsValidId(id)) throw new FormatException($"id '{id}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
                    if (boss.Attacks.Any(a => a.Id == id)) throw new FormatException($"'{boss.Id}'에 공격 id '{id}'가 이미 있습니다.");

                    var phases = SplitList(row["phases"]).Select(p => SheetValues.ParseNumber(p, "phases")).ToList();
                    if (phases.Any(p => p < 1 || p > boss.PhaseCount))
                        throw new FormatException($"phases는 1~{boss.PhaseCount} 사이여야 합니다 ('{boss.Id}'는 {boss.PhaseCount}페이즈).");

                    var shape = SheetValues.ParseEnum<AttackShape>(row["shape"], "shape");
                    var pool = Pool(row["pool"], shape);
                    var attack = new BossAttack(
                        id,
                        Required(row, "name"),
                        phases,
                        shape,
                        SheetValues.ParseEnum<AttackTarget>(row["target"], "target"),
                        Number(row, "telegraph"),
                        Whole(row, "damage"),
                        Number(row, "radius"),
                        Number(row, "length"),
                        Number(row, "angle"),
                        Number(row, "width"),
                        Whole(row, "count"),
                        Number(row, "spread"),
                        // Only a sweep turns either way round (N4).
                        shape == AttackShape.Sweep && row["speed"].Length > 0 ? SheetValues.ParseSignedDecimal(row["speed"], "speed") : Number(row, "speed"),
                        Number(row, "cooldown"),
                        Whole(row, "weight"),
                        row["summon"].Length > 0 ? FindMonster(monsters, row["summon"]) : null,
                        Warning(row["warn"]),
                        pool.Kind,
                        pool.Seconds,
                        PullPart(row["pull"], 0)) { PoolFrom = pool.From, Cage = pool.Cage, PullThen = PullPart(row["pull"], 1), AwakenFrom = AwakenPart(row["awaken"], 0), AwakenTo = AwakenPart(row["awaken"], 1), Doom = row["warn"] == "doom", Groggy = Groggy(row) };
                    Validate(attack);
                    boosts[attack] = Boosts(row["boost"], boss.PhaseCount, shape);
                    boss.Add(attack);
                    if (row["follow"].Length > 0) follows.Add((attack, boss, row["follow"], row.Line));
                    if (row["after"].Length > 0) afters.Add((attack, boss, row["after"], row.Line));
                    if (row["echo"].Length > 0) echoes.Add((attack, row["echo"], row.Line));
                });
            }
            foreach (var (attack, cell, line) in echoes)
            {
                var parts = cell.Split(':');
                var source = parts.Length == 2 ? bosses.FirstOrDefault(b => b.Id == parts[0].Trim()) : null;
                var from = source?.Attacks.FirstOrDefault(a => a.Id == parts[1].Trim());
                if (from == null || source.Attacks.Contains(attack))
                    errors.Add($"{AttacksFile} {line}행: echo는 다른 보스의 공격을 보스:공격으로 적습니다('{cell}').");
                else if (from.Shape != attack.Shape)
                    errors.Add($"{AttacksFile} {line}행: echo는 원본과 같은 모양이어야 합니다('{cell}'는 {from.Shape}).");
                else if (attack.Warning == AttackWarning.Strong)
                    errors.Add($"{AttacksFile} {line}행: echo는 필살기(warn strong)가 아닙니다.");
                else
                {
                    attack.EchoOf = source;
                    attack.EchoFrom = from;
                }
            }
            foreach (var (attack, boss, cell, line) in afters)
            {
                var before = boss.Attacks.FirstOrDefault(a => a.Id == cell.Trim());
                if (before == null || before == attack)
                    errors.Add($"{AttacksFile} {line}행: after는 '{boss.Id}'의 다른 공격 id입니다('{cell}').");
                else if (attack.Warning != AttackWarning.Strong || before.Warning != AttackWarning.Strong)
                    errors.Add($"{AttacksFile} {line}행: after는 필살기(warn strong) 뒤에 다른 필살기를 잇습니다.");
                else attack.After = before;
            }
            foreach (var (attack, boss, cell, line) in follows)
            {
                try
                {
                    var parts = cell.Split(':');
                    var next = boss.Attacks.FirstOrDefault(a => a.Id == parts[0].Trim());
                    if (parts.Length != 2 || next == null)
                        throw new FormatException($"follow는 '{boss.Id}'의 공격 id와 초를 :로 적습니다. 예: whirlpool:0.5('{cell}')");
                    float delay = SheetValues.ParseDecimal(parts[1].Trim(), "follow");
                    // F3: walls of water may follow too (the tide serpent's roar from the deep: up out of the middle, then waves).
                    // EB10: stuck feathers lead a charge (AttackShape.Feathers).
                    bool plucks = attack.Shape == AttackShape.Feathers && next.Shape == AttackShape.Charge && next.FollowUp == null;
                    if (!plucks && (!(attack.LaysAreas || attack.GoesAway) || !(next.LaysAreas || next.Shape == AttackShape.Wave || next.Shape == AttackShape.Swallow) || next == attack || next.FollowUp != null || next.EchoOf != null))
                        throw new FormatException("follow는 바닥에 떨어지는 공격(circle, cone, line, ring, cross, trail, 앞에는 burrow·leap도) 뒤에 다른 그런 공격(뒤에는 wave·swallow도) 하나만 잇습니다.");
                    if (!plucks && (delay < LeastFollowDelay || delay > MostFollowDelay))
                        throw new FormatException($"follow의 초는 {LeastFollowDelay.ToString(CultureInfo.InvariantCulture)}~{MostFollowDelay.ToString(CultureInfo.InvariantCulture)}초여야 합니다(구르기의 무적보다 길고 다시 쓰기보다 짧게).");
                    attack.FollowUp = next;
                    attack.FollowDelay = delay;
                }
                catch (FormatException e)
                {
                    errors.Add($"{AttacksFile} {line}행: {e.Message}");
                }
            }
            BuildPhases(bosses, boosts);
            // An interlude's own (R4a): the monster its eggs hatch, or the attack its legion comes in.
            foreach (var boss in bosses.Where(b => b.Interlude != null))
            {
                var interlude = boss.Interlude;
                if (interlude.Kind == InterludeKind.Eggs)
                {
                    interlude.Hatch = monsters?.Monsters.FirstOrDefault(m => m.Id == interlude.What);
                    if (interlude.Hatch == null) errors.Add($"{BossesFile}: '{boss.Id}'의 interlude 몬스터 '{interlude.What}'가 {MonsterSheet.File}에 없습니다.");
                }
                else if (interlude.Kind == InterludeKind.Mist)
                {
                    // R4b: what falls while the wraith is mist, a circle attack of its own.
                    interlude.Charge = boss.Attacks.FirstOrDefault(a => a.Id == interlude.What);
                    if (interlude.Charge == null || interlude.Charge.Shape != AttackShape.Circle)
                        errors.Add($"{BossesFile}: '{boss.Id}'의 interlude 공격 '{interlude.What}'는 그 보스의 circle 공격이어야 합니다.");
                    if (interlude.Count > World.MostClones) errors.Add($"{BossesFile}: '{boss.Id}'의 mist 분신은 {World.MostClones}까지입니다.");
                }
                else if (interlude.Kind == InterludeKind.Maze)
                {
                    // R4b: count rings of stars, nothing else.
                    if (interlude.Count < 2) errors.Add($"{BossesFile}: '{boss.Id}'의 maze 고리는 둘 이상입니다.");
                }
                else
                {
                    interlude.Charge = boss.Attacks.FirstOrDefault(a => a.Id == interlude.What);
                    if (interlude.Charge == null || interlude.Charge.Shape != AttackShape.Wave)
                        errors.Add($"{BossesFile}: '{boss.Id}'의 interlude 공격 '{interlude.What}'는 그 보스의 wave 공격이어야 합니다.");
                }
            }
        }

        // Every phase's copy of every attack, once all are read (BossAttack.BuildPhases).
        static void BuildPhases(List<BossDefinition> bosses, Dictionary<BossAttack, IReadOnlyDictionary<int, IReadOnlyList<BossAttack.Boost>>> boosts)
        {
            var none = new Dictionary<int, IReadOnlyList<BossAttack.Boost>>();
            foreach (var boss in bosses)
                foreach (var attack in boss.Attacks)
                    attack.BuildPhases(boss.PhaseCount, boss.TelegraphTempo, BossDefinition.MoveTempo, boosts.TryGetValue(attack, out var b) ? b : none);
        }

        // tempo column: the telegraph factor of phases 2 and 3 ("0.85|0.75"), blank for the usual.
        static IReadOnlyList<float> Tempo(string cell)
        {
            if (cell.Length == 0) return BossDefinition.DefaultTelegraphTempo;
            var parts = SplitList(cell).Select(t => SheetValues.ParseDecimal(t, "tempo")).ToList();
            if (parts.Count == 0 || parts.Any(t => t <= 0.3f || t > 1))
                throw new FormatException("tempo는 2·3페이즈의 예고 배수를 0.3~1 사이로 적습니다. 예: 0.85|0.75");
            return new[] { 1f }.Concat(parts).ToList();
        }

        // boost column: "2:count+1 tele*0.8;3:count=5 repeat=1" (changes apart by spaces, phases by ;). Each phase from 2 on; each change is a field, + * or =,
        // and a number (BossAttack.Boost.Fields).
        static IReadOnlyDictionary<int, IReadOnlyList<BossAttack.Boost>> Boosts(string cell, int phaseCount, AttackShape shape)
        {
            var result = new Dictionary<int, IReadOnlyList<BossAttack.Boost>>();
            if (cell.Length == 0) return result;
            foreach (var part in cell.Split(';'))
            {
                var halves = part.Split(new[] { ':' }, 2);
                if (halves.Length != 2) throw new FormatException($"boost는 페이즈:바꿀 것으로 적습니다. 예: 2:count+1 tele*0.8;3:repeat=1('{part}')");
                int phase = SheetValues.ParseNumber(halves[0].Trim(), "boost");
                // EB2: phase 1's goes for every phase after it too (a blow that comes twice from the start: 1:repeat=1).
                if (phase < 1 || phase > phaseCount) throw new FormatException($"boost의 페이즈는 1~{phaseCount}입니다(1페이즈에 적은 것은 뒤 페이즈에도 남습니다).");
                if (result.ContainsKey(phase)) throw new FormatException($"boost에 {phase}페이즈가 두 번 있습니다.");
                var list = new List<BossAttack.Boost>();
                foreach (var change in halves[1].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string text = change.Trim();
                    int at = text.IndexOfAny(new[] { '+', '*', '=' });
                    if (at <= 0) throw new FormatException($"boost의 '{text}'는 count+1, tele*0.8, repeat=1처럼 적습니다.");
                    string field = text.Substring(0, at);
                    if (!BossAttack.Boost.Fields.Contains(field))
                        throw new FormatException($"boost의 '{field}'는 {string.Join(", ", BossAttack.Boost.Fields)} 중 하나여야 합니다.");
                    // R4b: images copy what lands by itself; only a blow aimed straight from the boss comes from behind.
                    if (field == "mimic" && !(shape == AttackShape.Circle || shape == AttackShape.Cone || shape == AttackShape.Line || shape == AttackShape.Ring))
                        throw new FormatException("mimic은 circle, cone, line, ring에만 씁니다.");
                    if (field == "behind" && !(shape == AttackShape.Cone || shape == AttackShape.Line))
                        throw new FormatException("behind는 cone, line에만 씁니다.");
                    if (field == "back" && shape != AttackShape.Burst) throw new FormatException("back은 burst에만 씁니다.");
                    if (field == "cross" && shape != AttackShape.Charge) throw new FormatException("cross는 charge에만 씁니다.");
                    if (field == "bend" && shape != AttackShape.Circle) throw new FormatException("bend는 circle에만 씁니다.");
                    if (field == "rim" && shape != AttackShape.Charge) throw new FormatException("rim은 charge에만 씁니다.");
                    if (field == "turn" && shape != AttackShape.Cross) throw new FormatException("turn은 cross에만 씁니다.");
                    if (field == "recall" && shape != AttackShape.Charge) throw new FormatException("recall은 charge에만 씁니다.");
                    if (field == "flood" && shape != AttackShape.Circle) throw new FormatException("flood는 circle에만 씁니다.");
                    if (field == "band" && shape != AttackShape.Cross) throw new FormatException("band는 cross에만 씁니다.");
                    if (field == "heralds" && shape != AttackShape.Line && shape != AttackShape.Beats) throw new FormatException("heralds는 line과 beats에만 씁니다.");
                    if (field == "gaps" && shape != AttackShape.Burst && shape != AttackShape.Guard) throw new FormatException("gaps는 burst, guard에만 씁니다.");
                    if (field == "hop" && shape != AttackShape.Cone) throw new FormatException("hop은 cone에만 씁니다.");
                    if (field == "split" && shape != AttackShape.Line) throw new FormatException("split은 line에만 씁니다.");
                    if (field == "shed" && shape != AttackShape.Charge) throw new FormatException("shed는 charge에만 씁니다.");
                    if (field == "white" && shape != AttackShape.Burst) throw new FormatException("white는 burst에만 씁니다.");
                    if (field == "plume" && shape != AttackShape.Leap) throw new FormatException("plume은 leap에만 씁니다.");
                    if (field == "repeat" && (shape == AttackShape.Charge || shape == AttackShape.Spiral || shape == AttackShape.Summon))
                        throw new FormatException("repeat는 돌진(count로), 나선, 부르기에는 쓰지 않습니다.");
                    // A pull may turn into a push (R4b, the void lord's gravity turned over): pull=-2.4.
                    string number = text.Substring(at + 1).Trim();
                    bool negative = field == "pull" && text[at] == '=' && number.StartsWith("-");
                    float value = SheetValues.ParseDecimal(negative ? number.Substring(1) : number, "boost");
                    list.Add(new BossAttack.Boost(field, text[at], negative ? -value : value));
                }
                result[phase] = list;
            }
            return result;
        }

        // One side of a pull column: "2.5" is a drag; "3>-3.6" a drag that turns over halfway (BossAttack.PullThen).
        static float PullPart(string text, int part)
        {
            if (text.Length == 0) return 0;
            var parts = text.Split('>');
            if (parts.Length > 2) throw new FormatException($"pull '{text}'은 2.5나 3>-3.6처럼 적습니다.");
            return part < parts.Length ? SheetValues.ParseSignedDecimal(parts[part].Trim(), "pull") : 0;
        }

        // The gap a follow-up lands after the first (follow column): past a roll's unhurt ticks with the host's slack
        // (World.DodgeSeconds + World.RollSlackTicks), and short of a repeat's (RepeatBeatSeconds). From World.RollGapSeconds
        // on a second roll gets through it, for a second charge.
        public const float LeastFollowDelay = 0.3f;
        // The strongest pull a roll still gets out of (two rolls in a row from its middle: World.RollDistance each,
        // dragged back between them. Set when they were 0.9 s apart; at World.RollGapSeconds there is more room).
        public const float MostRollPull = 8;
        // How long a web that stays until it bursts (pool web:burst) lies: past any fight.
        public const float BurstWebSeconds = 3600;
        public const float MostFollowDelay = 0.8f;

        // Each shape needs its own columns filled in; the rest may stay blank.
        static void Validate(BossAttack attack)
        {
            void Need(bool ok, string what)
            {
                if (!ok) throw new FormatException($"{attack.Shape} 공격에는 {what}이 필요합니다.");
            }

            Need(attack.Telegraph > 0, "0보다 큰 telegraph");
            switch (attack.Shape)
            {
                case AttackShape.Circle:
                    Need(attack.Radius > 0 && attack.Count > 0 && attack.Damage > 0, "radius, count, damage");
                    break;
                case AttackShape.Cone:
                    Need(attack.Length > 0 && attack.Angle > 0 && attack.Angle <= 360 && attack.Damage > 0, "length, angle(1~360), damage");
                    break;
                case AttackShape.Line:
                    Need(attack.Length > 0 && attack.Width > 0 && attack.Damage > 0, "length, width, damage");
                    break;
                case AttackShape.Charge:
                    Need(attack.Length > 0 && attack.Width > 0 && attack.Speed > 0 && attack.Damage > 0, "length, width, speed, damage");
                    break;
                case AttackShape.Pass:
                    Need(attack.Width > 0 && attack.Speed > 0 && attack.Count > 0 && attack.Damage > 0, "width, speed, count(몇 번), damage");
                    break;
                case AttackShape.Swallow:
                    Need(attack.Length > 0 && attack.Angle > 0 && attack.Angle <= 360 && attack.Count > 0 && attack.Damage > 0, "length, angle, count(몇 명), damage");
                    break;
                case AttackShape.Burst:
                    Need(attack.Count > 0 && attack.Speed > 0 && attack.Radius > 0 && attack.Damage > 0, "count, speed, radius, damage");
                    break;
                case AttackShape.Summon:
                    Need(attack.Count > 0 && attack.Summon != null, "count, summon");
                    break;
                case AttackShape.Ring:
                    Need(attack.Radius > 0 && attack.Length > attack.Radius && attack.Damage > 0, "radius(안쪽), radius보다 큰 length(바깥), damage");
                    break;
                case AttackShape.Cross:
                    Need(attack.Length > 0 && attack.Width > 0 && attack.Damage > 0 && attack.Radius >= 0 && attack.Radius < attack.Length, "length, width, damage(별이면 length보다 작은 radius)");
                    break;
                case AttackShape.Trail:
                    Need(attack.Count > 0 && attack.Radius > 0 && attack.Length > 0 && attack.Speed > 0 && attack.Damage > 0, "count, radius, length, speed, damage");
                    break;
                case AttackShape.Spiral:
                    Need(attack.Count > 0 && attack.Radius > 0 && attack.Speed > 0 && attack.Width >= 1 && attack.Damage > 0, "count, radius, speed, width(몇 번), damage");
                    break;
                case AttackShape.Share:
                    Need(attack.Radius > 0 && attack.Damage > 0, "radius, damage");
                    break;
                case AttackShape.Burrow:
                case AttackShape.Leap:
                    Need(attack.Radius > 0 && attack.Damage > 0 && (attack.Count == 0 || attack.Speed > 0), "radius, damage(돌을 흩뿌리면 count와 speed)");
                    // A mound that chases (length, R3) stops World.MoundStop before it bursts, after chasing a while.
                    Need(!attack.Chases || attack.Telegraph >= World.MoundStop + BossAttack.LeastChase, $"쫓는 둔덕(length)이면 {World.MoundStop + BossAttack.LeastChase}초 이상의 telegraph");
                    Need(attack.Shape == AttackShape.Burrow || attack.Length == 0, "length 비움(쫓는 둔덕은 burrow만)");
                    break;
                case AttackShape.Tether:
                    Need(attack.Count > 0 && attack.Spread > 0 && attack.Damage > 0, "count(실 수), spread(남는 초), damage(터질 때)");
                    break;
                case AttackShape.Wave:
                    Need(attack.Speed > 0 && attack.Count > 0 && attack.Width >= 0 && (attack.Count == 1 || attack.Spread > 0) && attack.Damage > 0,
                        "speed, count(몇 겹), width(틈, 0이면 없음), spread(겹 사이 초), damage");
                    break;
                case AttackShape.Close:
                    Need(attack.Speed > 0 && attack.Width > 0 && attack.Damage > 0, "speed, width(가운데 남는 틈), damage");
                    break;
                case AttackShape.Half:
                    Need(attack.Damage > 0, "damage");
                    break;
                case AttackShape.Order:
                    // Every crystal lights before the first bursts.
                    Need(attack.Radius > 0 && attack.Count > 0 && attack.Spread > 0 && attack.Damage > 0, "radius(터지는 원), count(수정 몇), spread(빛 사이 초), damage");
                    break;
                case AttackShape.Beam:
                    Need(attack.Length > 0 && attack.Width > 0 && attack.Damage > 0 && attack.Count >= 0, "length, width, damage(count 줄이면 angle 사이)");
                    break;
                case AttackShape.Mark:
                    Need(attack.Radius > 0 && attack.Count > 0 && attack.Damage > 0 && attack.Telegraph > World.MarkLock, $"radius, count(표적 수), damage, {World.MarkLock}초보다 긴 telegraph");
                    break;
                case AttackShape.Bands:
                    Need(attack.Count >= 2 && attack.Spread > 0 && attack.Damage > 0, "count(띠 수, 둘 이상), spread(띠 사이 초), damage");
                    break;
                case AttackShape.Clone:
                    Need(attack.Count >= 1 && attack.Count <= World.MostClones && attack.Spread > 0, $"count(분신 1~{World.MostClones}), spread(남는 초)");
                    break;
                case AttackShape.Hands:
                    Need(attack.Radius > 0 && attack.Damage > 0, "radius(손이 솟는 원), damage");
                    break;
                case AttackShape.Rewind:
                    Need(attack.Spread > 0 && attack.Spread <= World.EchoSeconds, $"spread(되감을 초, {World.EchoSeconds}초까지)");
                    break;
                case AttackShape.Cord:
                    Need(attack.Width > 0 && attack.Spread > 0 && attack.Damage > 0, "width(줄 굵기), spread(남는 초), damage");
                    break;
                case AttackShape.Swap:
                    Need(attack.Radius > 0 && attack.Damage > 0, "radius(몸 주변의 원), damage");
                    break;
                case AttackShape.Sweep:
                    Need(attack.Length > 0 && attack.Width > 0 && attack.Damage > 0 && attack.Count >= 1 && attack.Count <= World.MostSweeps
                        && attack.Spread > 0 && attack.Speed != 0 && MathF.Abs(attack.Speed) <= World.FastestSweep,
                        $"length, width, damage, count(바늘 1~{World.MostSweeps}), spread(도는 초), speed(초당 각도, -{World.FastestSweep}~{World.FastestSweep}, 0은 안 됨)");
                    break;
                case AttackShape.Flash:
                    Need(attack.Width > 0 && attack.Damage > 0, "width, damage");
                    break;
                case AttackShape.Swarm:
                    Need(attack.Count >= 2 && attack.Count <= BossTerrainSheet.MaxProps - 1 && attack.Spread > World.SwarmGather + 1 && attack.Speed > 0 && attack.Radius > 0 && attack.Damage > 0,
                        $"count(떼 2~{BossTerrainSheet.MaxProps - 1}), spread({World.SwarmGather + 1}초보다 긴 흩어진 초), speed, radius(합치는 원), damage");
                    break;
                case AttackShape.Shade:
                    Need(attack.Radius > 0 && attack.Length > 0 && attack.Angle > 0 && attack.Spread >= 3 && attack.Damage > 0 && attack.Target == AttackTarget.Each,
                        "radius(발밑에서 솟는 원), length·angle(그림자가 휘두르는 부채꼴), spread(따라다니는 초, 3부터), damage, target each");
                    break;
                case AttackShape.Lou:
                    Need(attack.Radius > 0 && attack.Telegraph > World.LouFlicker + 0.5f && attack.Target == AttackTarget.Self,
                        $"radius(곁에 피는 벚꽃 표시), telegraph({(World.LouFlicker + 0.5f).ToString(CultureInfo.InvariantCulture)}초보다 길게), target self");
                    break;
                case AttackShape.Steps:
                    Need(attack.Radius > 0 && attack.Damage > 0 && attack.Count >= 3 && attack.Count <= World.MostSteps && attack.Target == AttackTarget.Each,
                        $"radius, damage, count(3~{World.MostSteps}), target each");
                    break;
                case AttackShape.Dawn:
                    Need(attack.Radius > 0 && attack.Damage > 0 && (attack.Count <= 1 || attack.Spread >= 1), "radius(등잔 빛), damage, count(몇 밤)가 2 이상이면 spread(다음 등불이 보이고 밤이 올 때까지 초, 1부터)");
                    break;
                case AttackShape.Crown:
                    Need(attack.Radius > 0 && attack.Damage > 0 && attack.Count >= 1 && attack.Spread >= 1.2f && attack.Target == AttackTarget.Each,
                        "radius, damage, count(몇 번), spread(사이 초, 1.2부터), target each");
                    break;
                case AttackShape.Wind:
                    break;
                case AttackShape.Beats:
                    Need(attack.Damage > 0, "damage");
                    break;
                case AttackShape.Feathers:
                    Need(attack.Count > 0 && attack.Speed > 0 && attack.Radius > 0 && attack.Length > 0 && attack.Angle > 0 && attack.Angle < 360 && attack.Spread > 0 && attack.Damage > 0,
                        "count(깃 수), speed, radius, length(날아가는 칸), angle(부채), spread(박혀 있는 초), damage");
                    break;
                case AttackShape.Guard:
                    Need(attack.Angle > 0 && attack.Angle < 360 && attack.Count > 0 && attack.Speed > 0 && attack.Radius > 0 && attack.Damage > 0 && attack.Telegraph > World.GuardRaise,
                        $"angle(막는 앞쪽), count(받아치는 깃), speed, radius, damage, {World.GuardRaise}초보다 긴 telegraph");
                    break;
                case AttackShape.Skyfall:
                    Need(attack.Count > 0 && attack.Width > 0 && attack.Radius > 0 && attack.Damage > 0 && attack.Telegraph >= attack.Count * World.LeastFall + World.FallLanding,
                        $"count(파도 수), width(빈 길), radius(내려꽂는 원), damage, 파도마다 {World.LeastFall}초와 {World.FallLanding}초를 더한 telegraph");
                    break;
                case AttackShape.Judge:
                    Need(attack.Radius > 0 && attack.Damage > 0, "radius(석등 그늘), damage");
                    break;
                case AttackShape.Snuff:
                    Need(attack.Radius > 0 && attack.Count > 0 && attack.Target == AttackTarget.Lamp, "radius(지키는 원), count(석등 수), target lamp");
                    break;
                case AttackShape.Pluck:
                    Need(attack.Radius > 0 && attack.Damage > 0, "radius(거미줄이 없을 때의 원, count가 있으면 새로 치는 거미줄 크기), damage");
                    break;
                case AttackShape.Counter:
                    Need(attack.Length > 0 && attack.Width > 0 && attack.Count > 0 && attack.Damage > 0, "length, width, count(일섬 몇 줄), damage");
                    break;
                case AttackShape.Vent:
                    Need(attack.Radius > 0 && attack.Count > 0 && attack.Spread > 0 && attack.Damage > 0, "radius, count(몇 번), spread(사이 초), damage");
                    break;
                case AttackShape.Refuge:
                    Need(attack.Radius > 0 && attack.Damage > 0, "radius(바위가 없을 때 몸 주변의 안전한 칸), damage");
                    break;
                case AttackShape.Orbit:
                    Need(attack.Radius > 0 && attack.Count > 0 && attack.Speed > 0 && attack.Angle > 0 && attack.Angle < 360 && attack.Width >= 1 && attack.Spread > 0 && attack.Damage > 0,
                        "radius(돌 크기), count(돌 수), speed, angle(부채꼴), width(몇 번 나오나), spread(나올 때마다 도는 각), damage");
                    break;
                case AttackShape.Eat:
                    Need(attack.Target == AttackTarget.Self, "target self");
                    break;
                case AttackShape.Cover:
                    Need(attack.Damage > 0 && attack.Target == AttackTarget.Self, "damage, target self");
                    break;
            }
            // A pull drags toward an area's middle, or (less than nothing) pushes out from a ring's or circle's (R3).
            if (attack.Pull != 0 && !(attack.Shape == AttackShape.Circle || attack.Shape == AttackShape.Cone || attack.Shape == AttackShape.Line
                || attack.Shape == AttackShape.Ring || attack.Shape == AttackShape.Charge || attack.Shape == AttackShape.Beats))
                throw new FormatException($"pull은 circle, cone, line, ring, charge, beats에만 씁니다({attack.Shape}).");
            // A cone pushes out from the boss within its radius (R4b, the void lord's gravity turned over).
            if (attack.Pull < 0 && !(attack.Shape == AttackShape.Ring || attack.Shape == AttackShape.Circle || attack.Shape == AttackShape.Cone && attack.Radius > 0))
                throw new FormatException("pull이 0보다 작으면(밀어냄) ring·circle, radius가 있는 cone에만 씁니다.");
            // 2026-11-29 (finisher review 2): a circle's plain pull may be stronger than a walk, at least a walk and at most
            // MostRollPull: walking out of it is in vain, rolling cuts through it (World.RollsThrough).
            bool rollsOut = attack.Shape == AttackShape.Circle && attack.PullThen == 0 && attack.Pull >= PlayerStats.BaseMoveSpeed && attack.Pull <= MostRollPull;
            if (!rollsOut && (Math.Abs(attack.Pull) >= PlayerStats.BaseMoveSpeed * 0.8f || Math.Abs(attack.PullThen) >= PlayerStats.BaseMoveSpeed * 0.8f))
                throw new FormatException($"pull은 걸음({PlayerStats.BaseMoveSpeed})의 80%보다 느려야 거슬러 걸을 수 있습니다(circle 끌기만 걸음~{MostRollPull}: 구르기로 빠져나옴).");
            if (attack.PullThen != 0 && (attack.Pull == 0 || MathF.Sign(attack.PullThen) == MathF.Sign(attack.Pull)))
                throw new FormatException("pull의 a>b는 끌기와 밀기를 바꿉니다(부호가 달라야 합니다, 3>-3.6).");
            if (attack.Target == AttackTarget.Lamp && !(attack.Shape == AttackShape.Leap || attack.Shape == AttackShape.Snuff))
                throw new FormatException($"target lamp는 leap·snuff에만 씁니다({attack.Shape}).");
            // F3: a burrow may come up in the middle too (the tide serpent's roar from the deep).
            if (attack.Target == AttackTarget.Middle && !(attack.Shape == AttackShape.Circle || attack.Shape == AttackShape.Burrow && !attack.Chases || attack.Shape == AttackShape.Refuge))
                throw new FormatException("target middle은 circle, refuge와 쫓지 않는 burrow에만 씁니다.");
            if (attack.Target == AttackTarget.Island && !(attack.Shape == AttackShape.Circle || attack.Shape == AttackShape.Leap))
                throw new FormatException("target island은 circle과 leap에만 씁니다.");
            if (attack.Target == AttackTarget.Banner && attack.Shape != AttackShape.Circle)
                throw new FormatException("target banner는 circle에만 씁니다.");
            if (attack.Target == AttackTarget.Rolled && attack.Shape != AttackShape.Circle)
                throw new FormatException("target rolled는 circle에만 씁니다.");
            if ((attack.Warning == AttackWarning.Near || attack.Warning == AttackWarning.Far)
                && !(attack.Shape == AttackShape.Circle || attack.Shape == AttackShape.Cone || attack.Shape == AttackShape.Ring))
                throw new FormatException($"warn near·far는 보스에서 재는 공격(circle, cone, ring)에만 씁니다({attack.Shape}).");
        }

        // The gait column: blank (walks), burst, or float (BossDefinition.Floats).
        static bool Gait(string cell) => cell switch
        {
            "" or "float" => false,
            "burst" => true,
            _ => throw new FormatException($"gait은 비우거나 burst, float여야 합니다('{cell}')."),
        };

        // The warn column: blank (marked on the ground), strong, doom, near or far. Every boss attack shows its reach,
        // plain blows too (2026-12-03, Docs/Bosses.md 경고 표시): none, which once left a plain blow to the boss's
        // wind-up alone, is no longer taken, so no boss can lose its marks again by a sheet edit.
        static AttackWarning Warning(string cell) => cell switch
        {
            "" => AttackWarning.Marked,
            "strong" or "doom" => AttackWarning.Strong,
            "near" => AttackWarning.Near,
            "far" => AttackWarning.Far,
            "none" => throw new FormatException("보스 공격은 모두 경고를 보입니다. warn에 none은 쓸 수 없습니다(2026-12-03)."),
            _ => throw new FormatException($"warn은 비우거나 strong, doom, near, far 가운데 하나여야 합니다('{cell}')."),
        };

        // The pool column: blank, or what a circle leaves behind and for how long, as web:6 or venom:4.5. Only the
        // shapes that land as circles can leave one.
        static (PoolKind Kind, float Seconds, int From, bool Cage) Pool(string cell, AttackShape shape)
        {
            if (cell.Length == 0) return (PoolKind.None, 0, 1, false);
            var parts = cell.Split(':');
            // A ring of crystals round each target (F3, the crystal queen's prison): crystals, raised as it winds up.
            bool cage = parts[0] == "cage";
            if (cage && shape != AttackShape.Circle) throw new FormatException("pool cage는 circle에만 씁니다.");
            if (cage) parts[0] = "crystal";
            PoolKind kind = parts[0] switch
            {
                "web" => PoolKind.Web,
                "venom" => PoolKind.Venom,
                "lava" => PoolKind.Lava,
                "water" => PoolKind.Water,
                "crack" => PoolKind.Crack,
                "rock" => PoolKind.Rock,
                "pillar" => PoolKind.Pillar,
                "pit" => PoolKind.Pit,
                "crystal" => PoolKind.Crystal,
                "banner" => PoolKind.Banner,
                _ => throw new FormatException($"pool은 비우거나 web, venom, lava, water, crack, rock, pillar, pit, crystal, cage, banner 가운데 하나와 초입니다('{cell}')."),
            };
            if (parts.Length != 2 && parts.Length != 3) throw new FormatException($"pool은 lava:6처럼, 늦게 깔면 lava:5:2(2페이즈부터)처럼 적습니다('{cell}').");
            // web:burst (finisher review 2, the silk mother's drops): the web stays until a pluck bursts it.
            bool untilBurst = parts.Length >= 2 && parts[1] == "burst";
            if (untilBurst && kind != PoolKind.Web) throw new FormatException("pool의 burst(터질 때까지)는 web에만 씁니다.");
            float seconds = untilBurst ? BurstWebSeconds : SheetValues.ParseDecimal(parts[1], "pool");
            if (!untilBurst && (seconds <= 0 || seconds > 30)) throw new FormatException("pool의 시간은 0보다 크고 30초 이하여야 합니다.");
            int from = parts.Length == 3 ? SheetValues.ParseNumber(parts[2], "pool") : 1;
            if (from < 1 || from > 3) throw new FormatException("pool의 페이즈는 1~3입니다.");
            bool circles = shape == AttackShape.Circle || shape == AttackShape.Trail || shape == AttackShape.Burrow || shape == AttackShape.Leap;
            // Ground (not webs or venom) may also lie along a charge's run and a cross's arms (2026-11-28, R2).
            bool strips = (shape == AttackShape.Charge || shape == AttackShape.Cross) && kind >= PoolKind.Lava && kind < PoolKind.Pillar;
            if (!circles && !strips)
                throw new FormatException($"pool은 원으로 떨어지는 공격(circle, trail, burrow, leap)에, 용암·물·균열·바위는 charge·cross에도 씁니다({shape}).");
            return (kind, seconds, from, cage);
        }

        static MonsterDefinition FindMonster(MonsterData monsters, string id) =>
            monsters?.Monsters.FirstOrDefault(m => m.Id == id) ?? throw new FormatException($"몬스터 '{id}'가 {MonsterSheet.File}에 없습니다.");

        static float Number(CsvRow row, string column) => row[column].Length == 0 ? 0 : SheetValues.ParseDecimal(row[column], column);

        // A finisher's own groggy time after it: seconds, only on a strong-warned attack, no longer than MostGroggy.
        const float MostGroggy = 8;
        static float Groggy(CsvRow row)
        {
            if (row["groggy"].Length == 0) return 0;
            float seconds = SheetValues.ParseDecimal(row["groggy"], "groggy");
            if (!(row["warn"] == "strong" || row["warn"] == "doom")) throw new FormatException("groggy는 필살기(warn strong, doom)에만 씁니다.");
            if (seconds <= 0 || seconds > MostGroggy) throw new FormatException($"groggy는 0보다 크고 {MostGroggy}초 이하여야 합니다.");
            return seconds;
        }

        static int Whole(CsvRow row, string column) => row[column].Length == 0 ? 0 : SheetValues.ParseNumber(row[column], column);

        static void TryRow(string sheet, CsvRow row, List<string> errors, Action parse)
        {
            try
            {
                parse();
            }
            catch (FormatException e)
            {
                errors.Add($"{sheet} {row.Line}행: {e.Message}");
            }
        }

        static string Required(CsvRow row, string column)
        {
            string value = row[column];
            if (value.Length == 0) throw new FormatException($"'{column}' 칸이 비어 있습니다.");
            return value;
        }

        static List<string> SplitList(string cell) =>
            cell.Split('|').Select(part => part.Trim()).Where(part => part.Length > 0).ToList();

        static int Positive(int value, string label) =>
            value > 0 ? value : throw new FormatException($"{label}는 0보다 커야 합니다.");

        static float Positive(float value, string label) =>
            value > 0 ? value : throw new FormatException($"{label}는 0보다 커야 합니다.");
    }
}
