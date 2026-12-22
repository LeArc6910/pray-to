using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The plague marshal Morvis (EB4, Docs/EndgameBosses.md 2.1, World.PlagueMarshal.cs): the body that falls apart into a
    // swarm and comes together again (N3), the rats its spores raise (N12), the walls whose gaps run over the lit caps
    // (N13), its plague banner, its rotting hall behind the mushroom forest and what it leaves.
    public class PlagueMarshalTests
    {
        static readonly Vec2 Home = TileMap.Center(20, 22);

        static World Fight(out Boss marshal, out Player player, ulong seed = 7, WorldDifficulty difficulty = WorldDifficulty.Normal)
        {
            var world = new World(Maps.Room(44), TileMap.Center(20, 5), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0, Difficulty = difficulty }, Gear.Data);
            marshal = world.PlaceBoss(Bosses.Staged.Find("plague_marshal"), Home, 10.5f);
            player = world.AddPlayer("a", null);
            player.Position = Home + new Vec2(0, -5);
            world.WakeNow(marshal);
            Run(world, 6);
            Assert.AreNotEqual(BossState.Dormant, marshal.State);
            return world;
        }

        static List<SimEvent> Run(World world, float seconds, Action each = null, bool shielded = true)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                if (shielded) foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                world.Step();
                each?.Invoke();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static void Until(World world, Func<bool> done, float seconds, string what)
        {
            for (int i = 0; i < World.Ticks(seconds) && !done(); i++) Run(world, World.TickSeconds);
            Assert.IsTrue(done(), what);
        }

        static BossAttack Attack(string id) => Bosses.Staged.Find("plague_marshal").Attacks.Single(a => a.Id == id);

        static List<BossProp> Of(World world, Boss boss, PropKind kind) => world.Props.Where(p => p.Owner == boss.Id && p.Kind == kind).ToList();

        static World Scattered(out Boss marshal, out Player player, int phase, ulong seed = 7)
        {
            var world = Fight(out marshal, out player, seed);
            marshal.Phase = phase;
            Assert.IsTrue(world.ForceAttack(marshal, "swarm"));
            var boss = marshal;
            Until(world, () => boss.State == BossState.Scatter, 3, "it falls apart");
            return world;
        }

        [Test]
        public void EveryAttackIsMarkedAndTheFinishersAreTwo()
        {
            var marshal = Bosses.Staged.Find("plague_marshal");
            Assert.IsFalse(marshal.Attacks.Any(a => a.Warning == AttackWarning.Hidden));
            CollectionAssert.AreEquivalent(new[] { "plague_banner", "rat_flood" }, marshal.Attacks.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id));
            foreach (var attack in marshal.Attacks.Where(a => a.Weight > 0 && a.Shape != AttackShape.Summon))
            {
                var world = Fight(out var boss, out _);
                Assert.IsTrue(world.ForceAttack(boss, attack.Id), attack.Id);
                Run(world, attack.Telegraph * 0.5f);
                // A wall is drawn from its telegraph on, before it starts to roll.
                // Falling apart strikes nothing: the heaps mark their own blows, and the landing is marked in its time.
                if (attack.Shape == AttackShape.Swarm) continue;
                Assert.IsTrue(world.Hazards.Any(h => h.Source == boss.Id && (h.StartTick <= world.Tick || h.Shape == HazardShape.Wave)), $"{attack.Id}: marked");
            }
        }

        [Test]
        public void ItFallsApartIntoHeapsAndComesTogetherWhereTheMarkIs()
        {
            var world = Scattered(out var marshal, out _, 2);
            Assert.AreEqual(3, Of(world, marshal, PropKind.Rats).Count);
            Assert.IsFalse(Of(world, marshal, PropKind.Rats).Any(p => p.Lit), "no copy in the second phase");
            Assert.IsTrue(marshal.Invulnerable, "the body itself is not there to be struck");
            float health = marshal.Health;
            int swarm = marshal.Definition.CauseOf(Attack("swarm"));
            int bites = 0;
            Hazard landing = null;
            Until(world, () =>
            {
                bites += world.Hazards.Count(h => h.Source == marshal.Id && h.Cause != swarm && h.StartTick == world.Tick);
                landing = landing ?? world.Hazards.FirstOrDefault(h => h.Source == marshal.Id && h.Cause == swarm);
                return landing != null;
            }, 8, "the spot is marked");
            Assert.Greater(bites, 1, "the heaps bite by themselves, each marked");
            Assert.AreEqual(Attack("swarm").Radius, landing.Size, 0.01f);
            Assert.GreaterOrEqual(landing.ResolveTick - world.Tick, World.Ticks(1.5f), "time to walk out of it");
            Until(world, () => marshal.State != BossState.Scatter, 3, "it stands up again");
            Assert.Less(Vec2.Distance(marshal.Position, landing.Position), 0.5f);
            Assert.AreEqual(BossState.Recover, marshal.State, "none broken, no stagger");
            Assert.IsEmpty(Of(world, marshal, PropKind.Rats));
            Assert.AreEqual(health, marshal.Health);
        }

        [Test]
        public void AHeapBrokenHurtsItAndLeavesItSmallerAndStaggering()
        {
            var world = Scattered(out var marshal, out _, 2);
            float health = marshal.Health;
            var heap = Of(world, marshal, PropKind.Rats)[0];
            float share = heap.Health;
            world.ForceBreak(heap);
            Assert.AreEqual(health - share, marshal.Health, 1);
            Assert.AreEqual(2, Of(world, marshal, PropKind.Rats).Count);
            int swarm = marshal.Definition.CauseOf(Attack("swarm"));
            Hazard landing = null;
            Until(world, () => (landing = world.Hazards.FirstOrDefault(h => h.Source == marshal.Id && h.Cause == swarm)) != null, 8, "the landing");
            Assert.Less(landing.Size, Attack("swarm").Radius - 0.2f, "a smaller body");
            Assert.Less(landing.Damage, Attack("swarm").Damage * 1.5f);
            Until(world, () => marshal.State != BossState.Scatter, 3, "it stands up again");
            Assert.AreEqual(BossState.Stun, marshal.State);
            Assert.AreEqual(World.Ticks(World.SwarmStagger), marshal.StateTicks, 2);
        }

        [Test]
        public void AllOfThemBrokenThereIsNoLandingAndItStaggersLongest()
        {
            var world = Scattered(out var marshal, out _, 2);
            foreach (var heap in Of(world, marshal, PropKind.Rats)) world.ForceBreak(heap);
            Assert.AreEqual(BossState.Stun, marshal.State);
            Assert.AreEqual(World.Ticks(World.SwarmBroken), marshal.StateTicks, 2);
            Assert.IsFalse(world.Hazards.Any(h => h.Source == marshal.Id && h.ResolveTick > world.Tick), "nothing left to land");
        }

        // What the heaps take never carries it past its next phase: that comes once it stands together.
        [Test]
        public void TheHeapsNeverCarryItPastItsNextPhase()
        {
            var world = Scattered(out var marshal, out _, 2);
            float gate = marshal.MaxHealth * 45 / 100f;
            marshal.Health = gate + 200;
            world.ForceBreak(Of(world, marshal, PropKind.Rats)[0]);
            Assert.AreEqual(gate + 1, marshal.Health, 0.5f);
            Assert.AreEqual(2, marshal.Phase);
        }

        [Test]
        public void OneOfTheLastPhasesHeapsIsACopyAndBrokenItHushesTheRest()
        {
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var world = Scattered(out var marshal, out _, 3, seed);
                var heaps = Of(world, marshal, PropKind.Rats);
                Assert.AreEqual(5, heaps.Count);
                var copy = heaps.Single(p => p.Lit);
                float health = marshal.Health;
                Run(world, 1.2f);
                world.ForceBreak(copy);
                Assert.AreEqual(health, marshal.Health, "it is not of the body");
                var stood = Of(world, marshal, PropKind.Rats).ToDictionary(p => p.Id, p => p.Position);
                int marks = 0;
                Run(world, World.SwarmHush - 0.2f, () => marks += world.Hazards.Count(h => h.Source == marshal.Id && h.StartTick == world.Tick));
                Assert.AreEqual(0, marks, "nothing begins while they stand still");
                foreach (var prop in Of(world, marshal, PropKind.Rats)) Assert.Less(Vec2.Distance(stood[prop.Id], prop.Position), 0.05f);
                Until(world, () => marshal.State != BossState.Scatter, 8, "it stands up again");
                Assert.AreEqual(BossState.Recover, marshal.State, "the copy alone costs it nothing");
            }
        }

        [Test]
        public void ARatThatFallsInItsSporesGetsUpOnceAndOneOutsideDoesNot()
        {
            var world = Fight(out var marshal, out var player);
            Assert.IsTrue(world.ForceAttack(marshal, "spore_breath"));
            Until(world, () => world.Hazards.Any(h => h.Shape == HazardShape.Venom && h.Source == marshal.Id), 4, "the spores lie there");
            var pool = world.Hazards.First(h => h.Shape == HazardShape.Venom && h.Source == marshal.Id);
            Enemy Rat(Vec2 at)
            {
                var rat = world.SpawnEnemy(Monsters.Shipped.Find("plague_rat"), at);
                rat.FromBoss = true;
                return rat;
            }
            var away = Rat(pool.Position + new Vec2(pool.Size + 1.5f, 0));
            world.Hurt(away, player, 1e7f);
            Run(world, World.TickSeconds);
            Assert.IsEmpty(Of(world, marshal, PropKind.Carrion), "outside it stays down");
            world.Hurt(Rat(pool.Position), player, 1e7f);
            Run(world, World.TickSeconds);
            Assert.AreEqual(1, Of(world, marshal, PropKind.Carrion).Count, "it lies there to be seen");
            Until(world, () => world.Enemies.Any(e => !e.IsDead && e.Risen), World.CarrionSeconds + 0.5f, "it gets up");
            Assert.IsEmpty(Of(world, marshal, PropKind.Carrion));
            world.Hurt(world.Enemies.First(e => !e.IsDead && e.Risen), player, 1e7f);
            Run(world, World.TickSeconds);
            Assert.IsEmpty(Of(world, marshal, PropKind.Carrion), "only once");
        }

        // Each wall's gap runs over another lit cap: standing by each in turn, not a scratch.
        [Test]
        public void TheFloodsGapsRunOverTheLitCaps()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var world = Fight(out var marshal, out var player, seed);
                world.Hurt(marshal, (int)(marshal.MaxHealth * 0.6f));
                var boss = marshal;
                Until(world, () => boss.Phase == 3 && boss.State != BossState.Roar, 12, "its last phase");
                Assert.GreaterOrEqual(Of(world, marshal, PropKind.Cap).Count, 3, $"seed {seed}");
                Assert.IsTrue(world.ForceAttack(marshal, "rat_flood"));
                Run(world, 0.3f, () => player.Health = player.Stats.MaxHealth);
                var caps = Of(world, marshal, PropKind.Cap).Where(c => c.Lit).OrderBy(c => c.Order).ToList();
                Assert.GreaterOrEqual(caps.Count, 2, $"seed {seed}: more than one is lit");
                var walls = world.Hazards.Where(h => h.Source == marshal.Id && h.Shape == HazardShape.Wave).OrderBy(h => h.StartTick).ToList();
                Assert.AreEqual(3, walls.Count);
                foreach (var wall in walls)
                {
                    var cap = caps.Single(c => c.Id == wall.OfProp);
                    float off = Vec2.Dot(cap.Position - wall.Position, new Vec2(-wall.Direction.Y, wall.Direction.X));
                    Assert.Less(MathF.Abs(off), 0.05f, $"seed {seed}: the gap is over its cap");
                }
                for (int i = 1; i < walls.Count; i++) Assert.AreNotEqual(walls[i - 1].OfProp, walls[i].OfProp, "never the same twice in a row");
                Run(world, 7);
                Assert.IsFalse(Of(world, marshal, PropKind.Cap).Any(c => c.Lit), "dark again once the flood is over");
            }
        }

        [Test]
        public void ItsBannerBrokenTheBandsStillToComeAreGone()
        {
            var world = Fight(out var marshal, out _);
            marshal.Phase = 2;
            Assert.IsTrue(world.ForceAttack(marshal, "plague_banner"));
            Run(world, 0.3f);
            var banner = Of(world, marshal, PropKind.Banner).Single();
            int bands = marshal.Definition.CauseOf(Attack("plague_banner"));
            Assert.Greater(world.Hazards.Count(h => h.Source == marshal.Id && h.Cause == bands), 0);
            Assert.Greater(banner.Until, world.Hazards.Where(h => h.Source == marshal.Id && h.Cause == bands).Max(h => h.ResolveTick), "it stands until the last band of the second sweep");
            world.ForceBreak(banner);
            Assert.AreEqual(0, world.Hazards.Count(h => h.Source == marshal.Id && h.Cause == bands && h.ResolveTick > world.Tick));
            Assert.AreEqual(BossState.Stun, marshal.State);
        }

        [Test]
        public void NoBlowOfItsTakesAFullBarHoweverHardTheWorld()
        {
            foreach (var difficulty in DifficultySheet.Current.Levels)
            {
                var rows = HitTable.Build(Gear.Data, Monsters.Shipped, Bosses.Staged, difficulty.Damage).Where(r => r.Who == "역병 군단장 모르비스").ToList();
                Assert.IsNotEmpty(rows);
                foreach (var row in rows) Assert.LessOrEqual(row.Geared, DamageBands.SparedShare + 0.001f, $"{difficulty.Name} {row.What}");
            }
        }

        // The door to its hall stands in the mushroom forest, on every map, and is walked to.
        [Test]
        public void TheWayDownIsInTheMushroomForest([Values(1ul, 2ul, 3ul, 5ul)] ulong seed)
        {
            var world = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Shipped.Arenas, WorldGenerator.LandmarkVersion, Tiles.Shipped.Terrain);
            var gates = DungeonPocket.LairGates(world, Bosses.Staged, 0).Where(g => g.Lair.Id == "plague_marshal").ToList();
            Assert.AreEqual(1, gates.Count, $"seed {seed}: one door");
            Assert.AreEqual(Biome.Mushroom, world.Biomes[gates[0].X, gates[0].Y], $"seed {seed}");
        }

        [Test]
        public void ItLeavesThePlaguesThings()
        {
            var its = Gear.Data.Bases.Where(b => b.Legendary == "plague_marshal").ToList();
            Assert.AreEqual(3, its.Count(b => b.SetId == "plague"));
            Assert.AreEqual(1, its.Count(b => b.Slot == ItemSlot.Weapon && b.Id == "rat_king_spear"));
            Assert.AreEqual("rotten_banner", Bosses.Staged.Find("plague_marshal").MaterialId);
            Assert.IsTrue(Gear.Data.Recipes.Any(r => r.Item?.Id == "plague_censer"));
        }
    }
}
