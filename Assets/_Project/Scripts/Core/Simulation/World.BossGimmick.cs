using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- A boss's gimmick (Docs/BossEncounters.md 3절, arenas.csv wake Gimmick): its steps done one after another
    // while it sleeps, the last waking it. Each step stands its own things round its middle as it starts:
    //  - props: things to break (eggs, banners, veins by its arena's idea), as the old Trigger;
    //  - plates: plates lit by stepping on them;
    //  - light: lamps lit by hand ([켜기], World.Kindle), a second's work standing by;
    //  - strike: bells struck till they ring (they stay, rung);
    //  - bait: the item laid at its middle (the [바치기] button, World.Offer);
    //  - duel: picked foes of its ground beaten one at a time, the next rising as the one before falls;
    //  - wedge: wedges mined with a pickaxe;
    //  - dawn: nothing to do but wait for the dawn (World.BossEcho.cs), only ever the first.
    // Plates and lamps may go in an order (":order"): one lit out of turn puts out the step's all, and one of its
    // ground's monsters comes. Anyone may help; the host decides every step, and the steps are not saved (from the start
    // again on a load). Only a player who has its clue (arenas.csv clue, the story step that gives it) sees the order. ----
    public sealed partial class World
    {
        // How long a lamp takes to light, standing by it.
        public const float KindleSeconds = 1;
        // And how long a chain takes to cut (EB3).
        public const float ChainSeconds = 1.5f;
        // How near a lamp a player must stand to light it.
        public const float LampReach = 1.5f;
        // What a bell takes to ring: a little of its boss's health (a few blows).
        public const float BellShare = 0.01f / HealthGrown;
        // Blows of a pickaxe a wedge takes.
        public const int WedgeBlows = 3;
        // How far out its things stand: a share of its ground's reach.
        const float GimmickReach = 0.55f;

        static readonly IReadOnlyList<GimmickStep> NoSteps = new GimmickStep[0];

        public static IReadOnlyList<GimmickStep> StepsOf(Boss boss) =>
            WakeOf(boss) == BossWake.Gimmick ? boss.Definition.Arena?.Steps ?? NoSteps : NoSteps;

        // The step a sleeping boss is on, or null with none (no gimmick, or all done).
        public static GimmickStep StepNow(Boss boss)
        {
            var steps = StepsOf(boss);
            return boss.State == BossState.Dormant && boss.GimmickStep < steps.Count ? steps[boss.GimmickStep] : null;
        }

        // How much of a step there is to do ("1/3"): a bait is one.
        public static int StepTotal(GimmickStep step) => step.Kind == GimmickKind.Bait || step.Kind == GimmickKind.Dawn ? 1 : step.Count;

        // As it is placed or set back to sleep: from the first step again.
        void SetGimmick(Boss boss)
        {
            if (WakeOf(boss) != BossWake.Gimmick) return;
            boss.GimmickStep = 0;
            StartStep(boss);
        }

        // The things of the step it is on, stood afresh.
        void StartStep(Boss boss)
        {
            boss.GimmickDone = 0;
            boss.GimmickNext = 1;
            EndDuel(boss);
            _props.RemoveAll(p => p.Owner == boss.Id && p.Wakes);
            var step = StepNow(boss);
            if (step == null) return;
            switch (step.Kind)
            {
                case GimmickKind.Bait:
                case GimmickKind.Dawn:
                    return;
                case GimmickKind.Duel:
                    CallDuelist(boss);
                    return;
            }
            var kind = step.Kind switch
            {
                GimmickKind.Plates => PropKind.Plate,
                GimmickKind.Light => PropKind.Lamp,
                GimmickKind.Chains => PropKind.Lamp,
                GimmickKind.Memories => PropKind.Lamp,
                GimmickKind.Strike => PropKind.Bell,
                GimmickKind.Wedge => PropKind.Wedge,
                _ => TriggerKind(boss),
            };
            float health = step.Kind switch
            {
                GimmickKind.Props => Math.Max(1, boss.Definition.Health * (ComesAtDawn(boss.Definition) ? StrawShare : TriggerShare)),
                GimmickKind.Strike => Math.Max(1, boss.Definition.Health * BellShare),
                GimmickKind.Wedge => WedgeBlows,
                _ => 0,
            };
            float radius = GimmickRadius(kind);
            // Each step turned a little from the one before, so its things stand somewhere new.
            float turn = GimmickTurn(boss, boss.GimmickStep);
            var orders = Enumerable.Range(1, step.Count).ToList();
            if (step.Ordered)
                // An order not round the ring (1, 2, 3 side by side is no puzzle): shuffled on the world's own roll.
                for (int i = orders.Count - 1; i > 0; i--)
                {
                    int j = _random.Next(i + 1);
                    // A walk's order is the way's own; the rolls are drawn all the same, so a seed's fight stays as measured.
                    if (!step.Walk) (orders[i], orders[j]) = (orders[j], orders[i]);
                }
            // Over the void they stand on the middle isle: a share of the whole reach would hang them over nothing.
            float reach = OnIsles(boss) ? MiddleIsle - 1.2f : boss.ArenaRadius * GimmickReach;
            for (int i = 0; i < step.Count; i++)
            {
                var at = step.Walk ? WalkSpot(boss, i, step.Count) : boss.Arena.Out(Vec2.FromAngle(turn + i * 2 * MathF.PI / step.Count), reach);
                at = Collision.Resolve(Map, at, radius);
                if (!boss.Arena.Holds(at, -radius)) at = boss.Arena.Keep(at, radius + 0.5f);
                _props.Add(new BossProp(_nextId++, boss.Id, kind, at, radius, health) { Wakes = true, Order = step.Ordered ? orders[i] : 0 });
            }
        }

        // A walk's things (light:N:walk): from the way in, at the bottom, up to the seat at the top, to its left and right
        // by turns, always the same. Where they stand says their order, and no number has to.
        static Vec2 WalkSpot(Boss boss, int index, int count)
        {
            float up = count < 2 ? 0 : -WalkwayReach + index * 2 * WalkwayReach / (count - 1);
            return boss.Home + new Vec2(index % 2 == 0 ? -WalkwaySide : WalkwaySide, up) * boss.ArenaRadius;
        }

        const float WalkwayReach = 0.8f;
        const float WalkwaySide = 0.22f;

        static float GimmickTurn(Boss boss, int step) => (boss.Id % 7) * 0.37f + step * 0.6f;

        public static float GimmickRadius(PropKind kind) => kind switch
        {
            PropKind.Plate => 0.7f,
            PropKind.Lamp => 0.4f,
            PropKind.Bell => 0.55f,
            PropKind.Wedge => 0.45f,
            _ => PropRadius(kind),
        };

        // Every tick of a sleeping boss with a gimmick: its step's work, and on to the next when it is done.
        void Puzzle(Boss boss)
        {
            var step = StepNow(boss);
            if (step == null)
            {
                Wake(boss);
                return;
            }
            // The dawn gone before the rest was done: it waits for the next.
            if (boss.GimmickStep > 0 && ComesAtDawn(boss.Definition) && !DawnFor(boss.Definition))
            {
                SetGimmick(boss);
                return;
            }
            var mine = _props.Where(p => p.Owner == boss.Id && p.Wakes).ToList();
            switch (step.Kind)
            {
                case GimmickKind.Props:
                case GimmickKind.Wedge:
                    boss.GimmickDone = step.Count - mine.Count;
                    break;
                case GimmickKind.Strike:
                    boss.GimmickDone = mine.Count(p => p.Lit);
                    break;
                case GimmickKind.Plates:
                    var stepped = new List<BossProp>();
                    foreach (var plate in mine)
                    {
                        bool on = _players.Any(p => !p.IsDead && Vec2.Distance(p.Position, plate.Position) <= plate.Radius);
                        if (on && !plate.Pressed && !plate.Lit) stepped.Add(plate);
                        plate.Pressed = on;
                    }
                    foreach (var plate in stepped)
                        if (!LightUp(boss, step, plate)) return;
                    break;
                case GimmickKind.Light:
                case GimmickKind.Chains:
                case GimmickKind.Memories:
                    foreach (var lamp in mine)
                    {
                        if (lamp.Lit || lamp.KindledBy == 0) continue;
                        var player = FindPlayer(lamp.KindledBy);
                        if (player == null || player.IsDead || Vec2.Distance(player.Position, lamp.Position) > LampReach + lamp.Radius)
                        {
                            lamp.KindledBy = 0;
                            continue;
                        }
                        if (Tick < lamp.KindleTick + Ticks(step.Kind == GimmickKind.Chains ? ChainSeconds : KindleSeconds)) continue;
                        lamp.KindledBy = 0;
                        if (!LightUp(boss, step, lamp)) return;
                    }
                    break;
                case GimmickKind.Duel:
                    Duel(boss, step);
                    break;
                case GimmickKind.Dawn:
                    if (DawnFor(boss.Definition)) boss.GimmickDone = 1;
                    break;
            }
            if (boss.GimmickDone < StepTotal(step)) return;
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 2, position: boss.Home));
            boss.GimmickStep++;
            if (boss.GimmickStep < StepsOf(boss).Count)
            {
                StartStep(boss);
                return;
            }
            // The last step done: its things go, and it comes in (its fighters those at its arena now).
            _props.RemoveAll(p => p.Owner == boss.Id && p.Wakes);
            EndDuel(boss);
            LearnWaking(boss);
            Wake(boss);
        }

        // A plate or lamp lit: false when it was out of turn, and the step starts over.
        bool LightUp(Boss boss, GimmickStep step, BossProp prop)
        {
            if (step.Ordered && prop.Order != boss.GimmickNext)
            {
                Fumble(boss);
                return false;
            }
            prop.Lit = true;
            boss.GimmickNext++;
            boss.GimmickDone++;
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 1, position: prop.Position));
            return true;
        }

        // Out of turn: the step's things go out, and one of its ground's monsters comes at the edge.
        void Fumble(Boss boss)
        {
            foreach (var prop in _props.Where(p => p.Owner == boss.Id && p.Wakes))
            {
                prop.Lit = false;
                prop.KindledBy = 0;
            }
            boss.GimmickDone = 0;
            boss.GimmickNext = 1;
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 3, position: boss.Home));
            var kind = GroundKind(boss);
            if (kind == null) return;
            var at = KeepOnFloor(boss, boss.Arena.Out(Vec2.FromAngle(_random.NextFloat() * 2 * MathF.PI), boss.ArenaRadius * 0.85f), kind.Radius);
            ToughenForZone(SpawnEnemy(kind, at), ZoneLevelAt(at));
        }

        // A monster of the boss's ground: one that comes there, or with none (a lair, a pocket) the likeliest of its level.
        MonsterDefinition GroundKind(Boss boss)
        {
            var home = boss.Home;
            var kinds = FieldKinds(home, TileMap.Cell(home.X), TileMap.Cell(home.Y)).Where(k => !k.Big).ToList();
            if (kinds.Count == 0)
            {
                int zone = ZoneLevelAt(home);
                kinds = _monsters.Monsters.Where(m => m.Place == null && m.Biome == null && m.Weight > 0 && !m.Big && m.Level <= Math.Max(1, zone)).ToList();
            }
            return kinds.Count == 0 ? null : _random.PickWeighted(kinds, m => m.Weight);
        }

        // ---- Duel ----

        readonly Dictionary<int, Enemy> _duelists = new Dictionary<int, Enemy>();

        void CallDuelist(Boss boss)
        {
            var kind = GroundKind(boss);
            if (kind == null)
            {
                // Nothing of its ground to fight: the duel is not to be had, and is done.
                var step = StepNow(boss);
                if (step != null) boss.GimmickDone = step.Count;
                return;
            }
            var at = KeepOnFloor(boss, boss.Home, kind.Radius);
            var foe = SpawnEnemy(kind, at);
            ToughenForZone(foe, ZoneLevelAt(at));
            MakeElite(foe, EliteRank.Champion, RiftAffix.None);
            _duelists[boss.Id] = foe;
            boss.DuelFoe = foe.Id;
        }

        void Duel(Boss boss, GimmickStep step)
        {
            if (!_duelists.TryGetValue(boss.Id, out var foe))
            {
                CallDuelist(boss);
                return;
            }
            if (foe.IsDead)
            {
                _duelists.Remove(boss.Id);
                boss.DuelFoe = 0;
                boss.GimmickDone++;
                if (boss.GimmickDone < step.Count) CallDuelist(boss);
                return;
            }
            // Gone without falling (wandered far, cleared with nobody near): another stands in its place.
            if (!_enemies.Contains(foe))
            {
                _duelists.Remove(boss.Id);
                CallDuelist(boss);
            }
        }

        void EndDuel(Boss boss)
        {
            if (_duelists.TryGetValue(boss.Id, out var foe))
            {
                if (!foe.IsDead) _enemies.Remove(foe);
                _duelists.Remove(boss.Id);
            }
            boss.DuelFoe = 0;
        }

        // ---- By hand ----

        // A player starts to light a lamp of the sleeping boss's step ([켜기], InventoryCommand.Kindle): false with no
        // such lamp in reach. It lights after KindleSeconds if they stay by it (Puzzle).
        public bool Kindle(int playerId, int propId)
        {
            var player = FindPlayer(playerId);
            var lamp = _props.FirstOrDefault(p => p.Id == propId && p.Kind == PropKind.Lamp && p.Wakes);
            if (player == null || player.IsDead || lamp == null || lamp.Lit) return false;
            if (Vec2.Distance(player.Position, lamp.Position) > LampReach + lamp.Radius) return false;
            if (lamp.KindledBy == player.Id) return true;
            lamp.KindledBy = player.Id;
            lamp.KindleTick = Tick;
            return true;
        }

        // The lamp of a sleeping boss's step a player stands by that is still out, or null.
        public BossProp LampNear(Vec2 position) =>
            _props.FirstOrDefault(p => p.Kind == PropKind.Lamp && p.Wakes && !p.Lit && Vec2.Distance(position, p.Position) <= LampReach + p.Radius);

        // A bait laid at its middle (World.Offer): the item taken from the bag.
        bool LayBait(Player player, Boss boss, GimmickStep step)
        {
            var material = Loot?.Materials.FirstOrDefault(m => m.Id == step.Item);
            if (material != null)
            {
                if (!player.Inventory.TakeMaterial(material)) return false;
            }
            else
            {
                var consumable = Loot?.Consumables.FirstOrDefault(c => c.Id == step.Item);
                if (consumable == null || !player.Inventory.TakeConsumable(consumable)) return false;
            }
            player.InventoryVersion++;
            boss.GimmickDone = 1;
            return true;
        }

        // For the playtests: the boss's arena given these gimmick steps ("plates:3:order>light:2") and clue, and the
        // boss put back to sleep at its first step. False with no arena or steps the sheet would refuse.
        internal bool ForceGimmick(Boss boss, string steps, int clue = 0)
        {
            var arena = boss.Definition.Arena;
            if (boss.IsDead || arena == null) return false;
            List<GimmickStep> parsed;
            try { parsed = ArenaSheet.StepsOf(steps); }
            catch (FormatException) { return false; }
            boss.Definition.Arena = new ArenaDefinition(arena.Boss, arena.Kind, arena.Appearance, arena.Entrance, arena.Seconds, arena.Again, arena.Title,
                arena.Say, arena.Fall, arena.Shape, BossWake.Gimmick, 0, arena.Offer, arena.Lair, parsed, clue, arena.Locked, arena.Calls);
            ResetBoss(boss);
            return true;
        }

        // ---- The clue ----

        // Whether the player has the boss's clue: its story step given or past, or the boss felled once; everyone when
        // it names none. The clue is the step's number in story.csv (from 1); the journey counts rows from 0, and a
        // step is past when the way the player came went through it (34 sits between 22 and 23, 16 is a side story's).
        public bool KnowsClue(Player player, Boss boss) => KnowsClue(player, boss.Definition);

        public bool KnowsClue(Player player, BossDefinition boss)
        {
            int clue = boss.Arena?.Clue ?? 0;
            if (clue == 0 || player == null) return clue == 0;
            int index = clue - 1;
            bool heard = Story != null
                ? Story.Heard(index, player.JourneyStep, player.JourneyTaken, player.SideSteps, player.SideTaken, player.StoryChoices)
                : player.JourneyStep > index || player.JourneyStep == index && player.JourneyTaken;
            if (heard) return true;
            return player.Records.TryGetValue((RecordKind.Boss, boss.Id), out int felled) && felled > 0;
        }

        // What a gimmick's thing shows a player (PropState.Mark): lit in the low bit, its place in the order above it
        // for one who has the clue.
        public byte PropMark(BossProp prop, Player viewer)
        {
            // A light in the void devourer's belly says how many are out already.
            if (prop.Kind == PropKind.Belly) return (byte)((FindBoss(prop.Owner)?.LightsOut ?? 0) << 1);
            // The wraith's court and the steps of its crown say it to everyone (World.CrownWraith.cs).
            if (prop.Kind == PropKind.Dancer || prop.Kind == PropKind.Step) return (byte)((prop.Lit ? 1 : 0) | prop.Order << 1);
            // A part of a body in parts says it is glowing, broken, low or bared to everyone (World.RedDragon.cs).
            if (prop.Kind == PropKind.Limb) return (byte)((prop.Lit ? 1 : 0) | prop.Order << 1 | (prop.Broken ? 32 : 0) | (prop.Bared ? 64 : 0) | (prop.Flying ? 128 : 0));
            if (prop.Kind == PropKind.Fallen) return (byte)((prop.Lit ? 1 : 0) | prop.Order << 1);
            // A dummy the hero has cut shows which echo comes next (World.HeroKyle.Feet.cs).
            if (prop.Kind == PropKind.Pillar && !prop.Wakes) return (byte)(prop.Order << 1);
            // The lamps of the apostle's fight say which way round the light goes, so the order they go out in can be told
            // before it has moved (World.FallenApostle.Quills.cs).
            if (prop.Kind == PropKind.Lamp && !prop.Wakes && FindBoss(prop.Owner) is Boss keeper && keeper.Plumes) return (byte)((prop.Lit ? 1 : 0) | (keeper.LampSide < 0 ? PropState.Backward : 0));
            // A plate of the fight itself (N7) says which line it holds to everyone.
            int order = prop.Order > 0 && (prop.Kind == PropKind.Plate && !prop.Wakes || prop.Kind == PropKind.Rats || prop.Kind == PropKind.Shade || prop.Kind == PropKind.Cap || prop.Kind == PropKind.Slab || prop.Kind == PropKind.Lode || prop.Kind == PropKind.Vein && !prop.Wakes || IsPart(prop.Kind) || FindBoss(prop.Owner) is Boss boss && SeesOrder(viewer, boss)) ? Math.Min(prop.Order, 15) : 0;
            return (byte)((prop.Lit ? 1 : 0) | order << 1);
        }
    }
}
