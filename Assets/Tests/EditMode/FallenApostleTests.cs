using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The fallen apostle (EB10, Docs/PostEndingBosses.md 2.2절, World.FallenApostle.cs): feathers that stick and are run
    // along (N31), folded wings that answer whoever strikes them (N32), lamps that go out and spare one player each (N33),
    // and a sky that falls a wall at a time (N34).
    public class FallenApostleTests
    {
        const string Id = "fallen_apostle";

        // Dressed for it: bare, a finisher would be all that is seen.
        static Equipment Kit()
        {
            var kit = Gear.Wearing("nameless_sword");
            var random = new GameRandom(5, 5);
            foreach (string id in new[] { "whale_helm", "whale_mantle", "gate_boots", "whale_ring", "star_rift_eye" })
            {
                var one = Gear.Data.FindBase(id);
                kit.Equip(new LootGenerator(Gear.Data).RollItem(one, one.Level, Rarity.Common, random));
            }
            return kit;
        }

        static World Lair(out Boss boss, out Player player, int players = 1, ulong seed = 7, int awakening = 0)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find(Id)) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", Kit());
            // Its own step of the story is not written yet: whoever has beaten it before knows the way.
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index), "the gate lets them in");
            boss = world.Bosses.Single();
            for (int i = 1; i < players; i++) world.AddPlayer("p" + i, Kit());
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 0.2f); i++) world.Step();
            for (int i = 0; i < players; i++) world.Players[i].Position = boss.Home + new Vec2(i, -4);
            world.WakeNow(boss);
            Run(world, 7);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            if (awakening > 0) world.ForceAwakening(boss, awakening);
            foreach (var one in world.Players) one.HolyShield = one.HolyShieldTicks = 0;
            world.TakeEvents();
            return world;
        }

        // Held unhurt, unless the test asks for the blows.
        static List<SimEvent> Run(World world, float seconds, Action each = null, bool safe = true)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                if (safe) foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                else foreach (var player in world.Players) player.Health = player.Stats.MaxHealth;
                world.Step();
                each?.Invoke();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static BossAttack Attack(string id) => Bosses.Staged.Find(Id).Attacks.Single(a => a.Id == id);

        static List<BossProp> Lamps(World world, Boss boss) => world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Lamp && !p.Wakes).ToList();

        // The last thing thrown or laid before the attack a test forced: what follows is its own.
        int _before;

        List<Projectile> Shots(World world, Boss boss) => world.Projectiles.Where(p => p.Source == boss.Id && !p.Stuck && p.Id > _before).ToList();

        static bool Struck(IEnumerable<SimEvent> events, Boss boss, Player player) => events.Any(e => e.Type == SimEventType.Hit && e.Source == boss.Id && e.Target == player.Id);

        // Begun from the arena's middle with everyone well off it, unless they are placed already.
        void Force(World world, Boss boss, string id, int phase = 1, bool placed = false)
        {
            if (!placed)
            {
                boss.Position = boss.LastPosition = boss.Home;
                for (int i = 0; i < world.Players.Count; i++) world.Players[i].Position = boss.Home + new Vec2(i, -6);
                Run(world, World.TickSeconds);
            }
            _before = world.Projectiles.Select(p => p.Id).Concat(world.Hazards.Select(h => h.Id)).DefaultIfEmpty(0).Max();
            boss.Phase = phase;
            Assert.IsTrue(world.ForceAttack(boss, id), id);
        }

        [Test]
        public void EveryAttackIsMarkedAndTheFinishersAreTwo()
        {
            var sheet = Bosses.Staged.Find(Id);
            Assert.IsFalse(sheet.Attacks.Any(a => a.Warning == AttackWarning.Hidden));
            CollectionAssert.AreEquivalent(new[] { "fallen_rain", "nameless_judgment" }, sheet.Attacks.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id));
            foreach (var attack in sheet.Attacks.Where(a => a.Shape == AttackShape.Cone)) Assert.GreaterOrEqual(attack.Telegraph, 0.45f, attack.Id);
            // Every blow up close or by a run is shown on the floor; the feathers themselves are what is seen of a ring.
            foreach (var attack in sheet.Attacks.Where(a => a.Shape != AttackShape.Burst && a.Shape != AttackShape.Guard))
            {
                var world = Lair(out var boss, out _);
                Force(world, boss, attack.Id, attack.InPhase(1) ? 1 : 3);
                Run(world, Math.Min(attack.Telegraph, 1.2f) * 0.5f);
                Assert.AreEqual(BossState.Telegraph, boss.State, attack.Id);
                Assert.IsTrue(world.Hazards.Any(h => h.Source == boss.Id), $"{attack.Id}: marked");
            }
        }

        [Test]
        public void TheFeathersStickHarmlessAndTheChargeRunsAlongOne()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, "feather_fan");
            var fan = Attack("feather_fan");
            Run(world, fan.Telegraph + 0.05f);
            Assert.AreEqual(fan.Count, Shots(world, boss).Count);
            Run(world, 0.7f);
            var stuck = world.Projectiles.Where(p => p.Stuck && p.Source == boss.Id && p.Id > _before).ToList();
            Assert.IsNotEmpty(stuck, "they stick where they end");
            Assert.LessOrEqual(stuck.Count, fan.Count);
            Assert.AreEqual("chase_dash", boss.Attack.Id, "and the charge follows");
            // Standing on one does nothing.
            var run = world.Hazards.Single(h => h.Source == boss.Id && h.Shape == HazardShape.Line);
            Assert.IsTrue(stuck.Any(q => run.Contains(q.Position, 0.1f)), "its way is through one of them");
            var off = stuck.OrderByDescending(q => Math.Abs(Vec2.Dot(q.Position - run.Position, new Vec2(-run.Direction.Y, run.Direction.X)))).First();
            Assert.IsFalse(Struck(Run(world, 0.2f, () => player.Position = off.Position, false), boss, player));
            Run(world, 3);
            Assert.IsFalse(world.Projectiles.Any(p => stuck.Contains(p)), "gone after a second and a half or so");
        }

        [Test]
        public void ThreeCutsAndAFourthFromTheThirdAwakening()
        {
            foreach (var (awakening, cuts) in new[] { (0, 3), (3, 4) })
            {
                var world = Lair(out var boss, out var player, awakening: awakening);
                Force(world, boss, "triple_slash");
                int seen = 0;
                var last = -1L;
                Run(world, 4, () =>
                {
                    // A rest longer than a cut's wind-up, and it is another set of them.
                    foreach (var cone in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Cone && h.Id > _before && h.ResolveTick > last).ToList())
                        if (last < 0 || cone.ResolveTick - last < World.Ticks(1.2f)) { seen++; last = cone.ResolveTick; }
                });
                Assert.AreEqual(cuts, seen, $"awakening {awakening}");
            }
        }

        [Test]
        public void InCompanyItsCutsGoToWhoeverIsFarthest()
        {
            var world = Lair(out var boss, out var near, players: 2);
            var far = world.Players[1];
            near.Position = boss.Position + new Vec2(0, -1.5f);
            far.Position = boss.Home + new Vec2(0, 7);
            Force(world, boss, "triple_slash", placed: true);
            var events = Run(world, Attack("triple_slash").Telegraph + 0.5f, () => far.Position = boss.Home + new Vec2(0, 7));
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Cue && e.Source == boss.Id && e.Amount == World.CueHop));
            Assert.Less(Vec2.Distance(boss.Position, far.Position), 2.5f, "beside them");
            Assert.AreEqual(far.Id, boss.TargetId);
        }

        [Test]
        public void ItsRingHasTwoGapsToSlipThrough()
        {
            var ring = Attack("feather_ring");
            Assert.AreEqual(4, Enumerable.Range(0, ring.Count).Count(i => World.InGap(i, ring.Count, 2)));
            var world = Lair(out var boss, out _);
            Force(world, boss, "feather_ring");
            Run(world, ring.Telegraph + 0.05f);
            var shots = Shots(world, boss);
            Assert.AreEqual(ring.Count - 4, shots.Count);
            var angles = shots.Select(s => s.Velocity.Angle).OrderBy(a => a).ToList();
            float step = 2 * MathF.PI / ring.Count;
            int wide = Enumerable.Range(0, angles.Count).Count(i => (i + 1 < angles.Count ? angles[i + 1] - angles[i] : angles[0] + 2 * MathF.PI - angles[i]) > step * 2.5f);
            Assert.AreEqual(2, wide);
        }

        [Test]
        public void ItComesDownBesideALitLampAndFromTheNinthAwakeningFeathersFollow()
        {
            foreach (var (awakening, follow) in new[] { (0, false), (9, true) })
            {
                var world = Lair(out var boss, out _, awakening: awakening);
                Force(world, boss, "lamp_descend");
                Run(world, 0.2f);
                Assert.Less(Lamps(world, boss).Min(l => Vec2.Distance(l.Position, boss.LandAt)), 1.6f);
                int most = 0;
                Run(world, Attack("lamp_descend").Telegraph + World.PlumeSeconds + 0.2f, () => most = Math.Max(most, Shots(world, boss).Count));
                Assert.AreEqual(follow, most > Attack("lamp_descend").Count, $"awakening {awakening}: {most}");
            }
        }

        [Test]
        public void ItsFoldedWingsAnswerABlowFromTheFrontOnly()
        {
            foreach (string way in new[] { "front", "back", "none" })
            {
                var world = Lair(out var boss, out var player);
                player.Position = boss.Position + new Vec2(0, -(boss.Definition.Radius + 0.9f));
                Force(world, boss, "wing_guard", placed: true);
                Run(world, World.GuardRaise + 0.1f);
                Assert.IsTrue(World.Guarding(boss));
                float side = way == "back" ? -1 : 1;
                float health = boss.Health;
                int shots = 0;
                bool opened = false;
                var events = Run(world, Attack("wing_guard").Telegraph - World.GuardRaise + 0.4f, () =>
                {
                    player.Position = boss.Position + boss.Facing * (side * (boss.Definition.Radius + 0.9f));
                    player.Facing = boss.Facing * -side;
                    player.Attacking = way != "none" && World.Guarding(boss);
                    shots = Math.Max(shots, Shots(world, boss).Count);
                    opened |= boss.State == BossState.Recover;
                });
                bool parried = events.Any(e => e.Type == SimEventType.Cue && e.Source == boss.Id && e.Amount == World.CueParry);
                Assert.AreEqual(way == "front", parried, way);
                Assert.AreEqual(way == "front", shots >= 15, $"{way}: {shots} answer");
                Assert.AreEqual(way == "back", boss.Health < health, way);
                Assert.IsTrue(opened, way);
            }
        }

        [Test]
        public void TheSidesOfAFeatherLineBurstAfterIt()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, "feather_rain", 2);
            world.Step();
            var line = world.Hazards.Single(h => h.Source == boss.Id && h.Shape == HazardShape.Line);
            Run(world, Attack("feather_rain").Telegraph + 0.05f);
            var sides = world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line).ToList();
            Assert.AreEqual(2, sides.Count);
            // The middle, just struck, is the safe place now.
            foreach (var side in sides) Assert.IsFalse(side.Contains(line.Position + line.Direction * (line.Size / 2), World.PlayerRadius));
            Assert.AreEqual(World.Ticks(0.5f), sides[0].ResolveTick - line.ResolveTick, 2);
        }

        [Test]
        public void ItsRunShedsFeathersToBothSides()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, "wing_charge", 2);
            int most = 0;
            Run(world, Attack("wing_charge").Telegraph + 0.8f, () => most = Math.Max(most, Shots(world, boss).Count));
            Assert.GreaterOrEqual(most, 4);
            Assert.AreEqual(0, most % 2);
        }

        [Test]
        public void EveryOtherWhiteFeatherIsSwifterAndTheyComeEarlierFromTheSixthAwakening()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, "white_feathers", 3);
            // Out of their way once they are aimed, so that none is spent on them.
            Run(world, Attack("white_feathers").Telegraph + 0.05f, () => { if (boss.StateTicks < 3) player.Position = boss.Home + new Vec2(0, 8); });
            var shots = Shots(world, boss);
            Assert.AreEqual(Attack("white_feathers").Count, shots.Count);
            float slow = shots.Min(s => s.Velocity.Length);
            Assert.AreEqual(shots.Count / 2, shots.Count(s => Math.Abs(s.Velocity.Length - slow * World.WhiteSpeed) < 0.05f && s.Look == ShotLook.White));

            boss.Phase = 2;
            Assert.IsFalse(boss.Uses(Attack("white_feathers_early")));
            world.ForceAwakening(boss, 6);
            boss.Phase = 2;
            Assert.IsTrue(boss.Uses(Attack("white_feathers_early")));
        }

        [Test]
        public void ALampGoesOutUnlessSomeoneStandsByItAndFourStayLitForOne()
        {
            foreach (bool kept in new[] { true, false })
            {
                var world = Lair(out var boss, out var player);
                Assert.AreEqual(6, Lamps(world, boss).Count(l => l.Lit));
                Force(world, boss, "snuff_lamp", 3);
                world.Step();
                var mark = world.Hazards.Single(h => h.Source == boss.Id && h.Snuffs != 0);
                var at = kept ? mark.Position + new Vec2(0, 1) : boss.Home;
                Run(world, Attack("snuff_lamp").Telegraph + 0.1f, () => player.Position = at);
                Assert.AreEqual(kept ? 6 : 5, Lamps(world, boss).Count(l => l.Lit));
            }
            var alone = Lair(out var apostle, out _);
            foreach (var lamp in Lamps(alone, apostle).Take(2)) lamp.Lit = false;
            apostle.Phase = 3;
            for (int i = 0; i < 40; i++) { Run(alone, 1); Assert.AreEqual(4, Lamps(alone, apostle).Count(l => l.Lit), "never below four, alone"); }
        }

        // The third phase shortens every warning, so this one is long: whoever sees it from the far side of the ring still
        // gets there on foot, without a roll.
        [Test]
        public void ALampBeingPutOutCanBeReachedFromAcrossTheCourt()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, "snuff_lamp", 3);
            world.Step();
            var mark = world.Hazards.Single(h => h.Source == boss.Id && h.Snuffs != 0);
            float seconds = (mark.ResolveTick - world.Tick) / (float)World.TicksPerSecond, far = Lamps(world, boss).Max(l => Vec2.Distance(l.Position, mark.Position));
            Assert.LessOrEqual(far - mark.Size, (seconds - 0.4f) * PlayerStats.BaseMoveSpeed, $"{far:0.0} tiles in {seconds:0.00} seconds");
        }

        [Test]
        public void UnderTheJudgmentEachLitLampSparesOnePlayer()
        {
            var world = Lair(out var boss, out var first, players: 3);
            var lamps = Lamps(world, boss);
            lamps[1].Lit = false;
            Force(world, boss, "nameless_judgment", 3);
            world.Step();
            Assert.AreEqual(5, world.Hazards.Count(h => h.Safe), "a green ring round each lit lamp");
            // Two share one lamp, the third stands by one that is out.
            var spots = new[] { lamps[0].Position + new Vec2(0, 0.9f), lamps[0].Position + new Vec2(0, -1.4f), lamps[1].Position + new Vec2(0, 0.9f) };
            var events = Run(world, Attack("nameless_judgment").Telegraph + 0.1f, () => { for (int i = 0; i < 3; i++) world.Players[i].Position = spots[i]; }, false);
            CollectionAssert.AreEqual(new[] { false, true, true }, world.Players.Select(p => Struck(events, boss, p)));
            Assert.IsFalse(world.Players.Any(p => p.IsDead), "none of them from full");
        }

        [Test]
        public void EveryFallingWallLeavesALaneOneCanReach()
        {
            for (ulong seed = 1; seed <= 6; seed++)
                foreach (int phase in new[] { 2, 3 })
                {
                    var world = Lair(out var boss, out var player, seed: seed);
                    Force(world, boss, "fallen_rain", phase);
                    var attack = boss.Attack;
                    int walls = 0;
                    bool struck = false;
                    var lanes = new HashSet<long>();
                    // Walked at a plain pace toward the lane, from the moment it is laid, and nothing touches them.
                    float pace = 5 * World.TickSeconds;
                    foreach (var e in Run(world, attack.Telegraph - World.FallLanding, () =>
                    {
                        foreach (var h in world.Hazards.Where(h => h.Safe && h.Source == boss.Id)) lanes.Add(h.ResolveTick);
                        if (!(world.HavenFor(player) is Vec2 haven)) return;
                        var way = haven - player.Position;
                        player.Position += way.Length <= pace ? way : way.Normalized * pace;
                    }, false)) struck |= e.Type == SimEventType.Hit && e.Source == boss.Id && e.Target == player.Id;
                    walls = lanes.Count;
                    Assert.AreEqual(attack.Count, walls, $"seed {seed}, phase {phase}");
                    Assert.IsFalse(struck, $"seed {seed}, phase {phase}: the lane is safe");
                }
        }

        [Test]
        public void AWallStrikesWhoeverStaysOutOfItsLane()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, "fallen_rain", 2);
            world.Step();
            var lane = world.Hazards.Single(h => h.Safe && h.Source == boss.Id);
            var across = new Vec2(-lane.Direction.Y, lane.Direction.X);
            float side = Vec2.Dot(boss.Home - lane.Position, across) >= 0 ? 1 : -1;
            var events = Run(world, 3, () => player.Position = lane.Position + lane.Direction * (lane.Size / 2) + across * (side * 3.5f), false);
            Assert.IsTrue(Struck(events, boss, player));
        }

        [Test]
        public void ItsLairIsShutUntilItsPartOfTheStoryIsHeard()
        {
            var map = new TileMap(320, 40, TileType.Floor);
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find(Id)) });
            var player = world.AddPlayer("a", null);
            player.JourneyStep = 53;
            player.Position = world.Gates.Last().Center;
            Assert.IsFalse(world.EnterDungeon(player.Id, world.Gates.Last().Index));
        }

        [Test]
        public void ItLeavesItsFeathersAndItsSet()
        {
            Assert.IsNotNull(Gear.Data.FindMaterial("apostle_feather"));
            foreach (string id in new[] { "apostle_mantle", "apostle_boots", "apostle_ring", "apostle_charm", "nameless_sword" }) Assert.IsNotNull(Gear.Data.FindBase(id), id);
        }

        // The door to his courtyard stands in the forgotten temple and is walked to, on every new world: made as the host
        // makes it, with the bosses' arenas (so the lairs' own doors stand near by too).
        [Test]
        public void HisDoorStandsInTheTemple([Values(1ul, 5ul, 8ul, 9ul, 11ul, 20261126ul)] ulong seed)
        {
            var world = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Staged.Arenas, WorldGenerator.NewWorldVersion, Tiles.Shipped.Terrain);
            var gates = DungeonPocket.LairGates(world, Bosses.Staged, 0).Where(g => g.Lair.Id == "fallen_apostle").ToList();
            Assert.AreEqual(1, gates.Count, $"seed {seed}: one door");
            var temple = world.Places.Single(p => p.Definition.Id == "old_temple");
            Assert.Less(Vec2.Distance(gates[0].Center, TileMap.Center(temple.X, temple.Y)), 14, "in the temple");
            var flow = new FlowField(world.Map);
            flow.Build(new[] { TileMap.Center(temple.X, temple.Y - 1) }, int.MaxValue - 1);
            Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(gates[0].X, gates[0].Y), "walked to");
        }
    }
}
