using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The plague marshal Morvis (EB4, Docs/BossRework.md 4.5, World.PlagueMarshal.cs): the ground that rots under its blows
    // and the heaps of rats that hold it, the body that falls apart into a triangle of packs and comes together again (N3),
    // the walls whose gaps run over the sound caps (N13), its three banners, its rotting hall behind the mushroom forest
    // and what it leaves.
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
            foreach (var attack in marshal.Attacks)
            {
                var world = Fight(out var boss, out _);
                Assert.IsTrue(world.ForceAttack(boss, attack.Id), attack.Id);
                Run(world, attack.Telegraph * 0.5f);
                // A wall is drawn from its telegraph on, before it starts to roll.
                Assert.IsTrue(world.Hazards.Any(h => h.Source == boss.Id && (h.StartTick <= world.Tick || h.Shape == HazardShape.Wave)), $"{attack.Id}: marked");
            }
        }

        // The mark it comes together on, and how many lines of its packs were shown before.
        static Hazard Landing(World world, Boss marshal, out int lines)
        {
            Hazard landing = null;
            int swarm = marshal.Definition.CauseOf(Attack("swarm"));
            var seen = new HashSet<int>();
            Until(world, () =>
            {
                foreach (var h in world.Hazards.Where(h => h.Source == marshal.Id && h.Cause == swarm && h.Beat != 0 && h.Shape == HazardShape.Herd)) seen.Add(h.Id);
                return (landing = world.Hazards.FirstOrDefault(h => h.Source == marshal.Id && h.Cause == swarm && h.Beat == 0 && h.Shape == HazardShape.Circle)) != null;
            }, 8, "the spot is marked");
            lines = seen.Count;
            return landing;
        }

        [Test]
        public void ItFallsApartIntoHeapsAndComesTogetherWhereTheMarkIs()
        {
            var world = Scattered(out var marshal, out _, 2);
            Assert.AreEqual(3, Of(world, marshal, PropKind.Rats).Count);
            Assert.IsFalse(Of(world, marshal, PropKind.Rats).Any(p => p.Lit), "no copy in the second phase");
            Assert.IsTrue(marshal.Invulnerable, "the body itself is not there to be struck");
            float health = marshal.Health;
            var landing = Landing(world, marshal, out int lines);
            Assert.GreaterOrEqual(lines, 4 * 3, "each of the three runs four times, each run marked");
            Assert.AreEqual(Attack("swarm").Radius, landing.Size, 0.01f);
            Assert.GreaterOrEqual(landing.ResolveTick - world.Tick, World.Ticks(World.SwarmGather) - 1, "time to walk out of it");
            var ring = world.Hazards.Single(h => h.Source == marshal.Id && h.Beat == 0 && h.Shape == HazardShape.Ring);
            Assert.AreEqual(landing.ResolveTick + World.Ticks(World.SwarmRing), ring.ResolveTick);
            Assert.Less(ring.Width, landing.Size, "no way to stand between the two");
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
            var landing = Landing(world, marshal, out int lines);
            Assert.AreEqual(4 * 2, lines, "its side of the triangle is open");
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
            int swarm = marshal.Definition.CauseOf(Attack("swarm"));
            Assert.IsFalse(world.Hazards.Any(h => h.Source == marshal.Id && h.Cause == swarm && h.ResolveTick > world.Tick), "nothing left to land");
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
                Assert.AreEqual(3, heaps.Count);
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

        // ---- The ground that rots ----

        static World Rotting(out Boss marshal, out Player player, int phase = 1)
        {
            var world = Fight(out marshal, out player);
            marshal.Phase = phase;
            foreach (var id in new[] { "spear_thrust", "rat_charge", "spore_breath", "spear_thrust", "rat_charge", "spore_breath" })
            {
                Assert.IsTrue(world.ForceAttack(marshal, id));
                Run(world, 4);
            }
            return world;
        }

        [Test]
        public void ItsBlowsRotTheGroundUpToTheMostOfItsPhase()
        {
            float last = 0;
            for (int phase = 1; phase <= 3; phase++)
            {
                var world = Rotting(out var marshal, out _, phase);
                var floor = marshal.Floor;
                Assert.IsNotNull(floor);
                float share = floor.Spoilt / (float)floor.Ground;
                Assert.Greater(share, last, $"phase {phase}: more of it than before");
                Assert.LessOrEqual(share, new[] { 0.26f, 0.34f, 0.41f }[phase - 1], $"phase {phase}");
                last = share;
            }
        }

        [Test]
        public void TheRotSlowsBitesAndCreeps()
        {
            var world = Fight(out var marshal, out var player);
            Assert.IsTrue(world.ForceAttack(marshal, "spear_thrust"));
            Until(world, () => marshal.Floor != null && marshal.Floor.Spoilt > 0, 3, "the first thrust rots its line");
            world.ForceBreak(Of(world, marshal, PropKind.Nest)[0]);
            world.ForceBreak(Of(world, marshal, PropKind.Nest)[0]);
            marshal.State = BossState.Recover;
            marshal.StateTicks = World.Ticks(20);
            int before = marshal.Floor.Spoilt;
            Run(world, 5);
            Assert.Greater(marshal.Floor.Spoilt, before + 3, "it creeps");
            var rotten = marshal.Floor.Within(at => marshal.Floor.At(at) == BossFloor.Rotten);
            player.Position = TileMap.Center(rotten[rotten.Count / 2].X, rotten[rotten.Count / 2].Y);
            player.HolyShield = 0;
            player.Health = player.Stats.MaxHealth;
            float health = player.Health;
            Run(world, World.RotSeconds + 0.1f, shielded: false);
            Assert.Less(player.Health, health, "it bites");
            Assert.GreaterOrEqual(player.Health, health - MathF.Ceiling(Attack("spear_thrust").Damage * World.RotShare) * 2, "a little of a blow");
            Assert.Greater(player.Afflictions.WadeTicks, 0, "and holds the feet");
        }

        [Test]
        public void AHeapBrokenHealsTheGroundAndACapComesUp()
        {
            var world = Rotting(out var marshal, out _, 2);
            var nests = Of(world, marshal, PropKind.Nest);
            if (nests.Count == 0) { Assert.IsTrue(world.ForceAttack(marshal, "call_rats")); Run(world, 4); nests = Of(world, marshal, PropKind.Nest); }
            Assert.IsNotEmpty(nests);
            var floor = marshal.Floor;
            int Near(Vec2 at) => floor.Within(p => Vec2.Distance(p, at) <= World.NestHeals && floor.At(p) == BossFloor.Rotten).Count;
            var nest = nests.OrderByDescending(n => Near(n.Position)).First();
            Assert.Greater(Near(nest.Position), 0);
            world.ForceBreak(nest);
            Assert.AreEqual(0, Near(nest.Position), "sound again");
            var cap = Of(world, marshal, PropKind.Cap).Single();
            Assert.Less(Vec2.Distance(cap.Position, nest.Position), 0.01f);
            Run(world, 6);
            Assert.IsFalse(floor.Within(p => Vec2.Distance(p, cap.Position) <= World.CapKeeps).Any(t => floor.At(t.X, t.Y) == BossFloor.Rotten), "the rot keeps off a cap");
        }

        [Test]
        public void HeCallsMoreHeapsAndTheirMarksComeFromThem()
        {
            var world = Fight(out var marshal, out _);
            Assert.AreEqual(3, Of(world, marshal, PropKind.Nest).Count, "three to begin with");
            Assert.IsTrue(world.ForceAttack(marshal, "call_rats"));
            Run(world, 0.1f);
            var nests = Of(world, marshal, PropKind.Nest);
            Assert.AreEqual(5, nests.Count);
            var rings = world.Hazards.Where(h => h.Source == marshal.Id && h.Shape == HazardShape.Ring).ToList();
            Assert.AreEqual(4, rings.Count);
            foreach (var ring in rings) Assert.IsTrue(nests.Any(n => Vec2.Distance(n.Position, ring.Position) < 0.05f));
            var broken = nests.First(n => Vec2.Distance(n.Position, rings[0].Position) < 0.05f);
            world.ForceBreak(broken);
            Assert.IsFalse(world.Hazards.Contains(rings[0]), "broken, its mark is gone");
            Assert.AreEqual(3, world.Hazards.Count(h => h.Source == marshal.Id && h.Shape == HazardShape.Ring));
            Run(world, 4);
            Assert.IsTrue(world.ForceAttack(marshal, "call_rats"));
            Run(world, 0.1f);
            Assert.AreEqual(World.MostNests, Of(world, marshal, PropKind.Nest).Count, "never more than that");
        }

        [Test]
        public void ItAllHealsWhenTheFightIsOver()
        {
            var world = Rotting(out var marshal, out var player);
            Assert.Greater(marshal.Floor.Spoilt, 0);
            world.Hurt(marshal, (int)(marshal.MaxHealth * 2));
            Run(world, 1);
            Assert.AreEqual(0, marshal.Floor?.Spoilt ?? 0);
        }

        // ---- The flood ----

        // Each wall comes a quarter turn on from the last. Over a sound cap near enough its gap is whole, and it uses the cap
        // up; with none, it is narrow and a step to the side.
        [Test]
        public void TheFloodsGapsRunOverTheSoundCaps()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var world = Fight(out var marshal, out var player, seed);
                marshal.Phase = 3;
                foreach (var nest in Of(world, marshal, PropKind.Nest)) world.ForceBreak(nest);
                var caps = Of(world, marshal, PropKind.Cap);
                Assert.That(caps.Count, Is.InRange(3, World.MostCaps));
                player.Position = caps[0].Position + (marshal.Home - caps[0].Position).Normalized;
                Assert.IsTrue(world.ForceAttack(marshal, "rat_flood"));
                Run(world, 0.1f);
                var flood = Attack("rat_flood");
                var walls = world.Hazards.Where(h => h.Source == marshal.Id && h.Shape == HazardShape.Wave).OrderBy(h => h.StartTick).ToList();
                Assert.AreEqual(4, walls.Count);
                Assert.IsTrue(walls.Any(w => w.OfProp != 0), $"seed {seed}: at least one runs over a cap");
                for (int i = 0; i < walls.Count; i++)
                {
                    var wall = walls[i];
                    if (i > 0) Assert.AreEqual(0, Vec2.Dot(wall.Direction, walls[i - 1].Direction), 0.01f, "a quarter turn on");
                    if (wall.OfProp == 0) { Assert.AreEqual(flood.Width * World.FloodNarrow, wall.Width, 0.01f); continue; }
                    Assert.AreEqual(flood.Width, wall.Width, 0.01f);
                    var cap = caps.Single(c => c.Id == wall.OfProp);
                    Assert.Less(MathF.Abs(Vec2.Dot(cap.Position - wall.Position, new Vec2(-wall.Direction.Y, wall.Direction.X))), 0.05f, $"seed {seed}: over its cap");
                }
                int used = walls.Count(w => w.OfProp != 0);
                Run(world, 8);
                Assert.AreEqual(caps.Count - used, Of(world, marshal, PropKind.Cap).Count, $"seed {seed}: used up");
            }
        }

        // ---- The three banners ----

        [Test]
        public void ABannerBrokenOnlyItsStainsGoAndTheLastMakesItStagger()
        {
            var world = Fight(out var marshal, out _);
            marshal.Phase = 2;
            Assert.IsTrue(world.ForceAttack(marshal, "plague_banner"));
            Run(world, 1.2f);
            var banners = Of(world, marshal, PropKind.Banner);
            Assert.AreEqual(3, banners.Count);
            int Stains(BossProp b) => world.Hazards.Count(h => h.Source == marshal.Id && h.Shape == HazardShape.Blot && Vec2.Distance(h.Position, b.Position) < 0.05f);
            foreach (var banner in banners) Assert.AreEqual(1, Stains(banner));
            world.ForceBreak(banners[0]);
            Assert.AreEqual(0, Stains(banners[0]));
            Assert.AreEqual(1, Stains(banners[1]));
            Assert.AreNotEqual(BossState.Stun, marshal.State);
            int came = 0;
            Run(world, 1.5f, () => came += Stains(banners[0]));
            Assert.AreEqual(0, came, "none of its stains come after");
            Assert.Greater(Stains(banners[1]) + Stains(banners[2]), 0, "the others' do");
            world.ForceBreak(banners[1]);
            world.ForceBreak(banners[2]);
            Assert.IsFalse(world.Hazards.Any(h => h.Source == marshal.Id && h.Shape == HazardShape.Blot && h.ResolveTick > world.Tick));
            Assert.AreEqual(BossState.Stun, marshal.State);
        }

        // ---- Its own marks: the pack that parts and the stain that creeps (PlagueShapes) ----

        [Test]
        public void APackPartsAndRunsTogetherAgain()
        {
            var pack = new Hazard(1, 1, 0, HazardShape.Herd, new Vec2(0, 0), new Vec2(1, 0), 34, 7.4f, 10, 0, 1);
            float link = PlagueShapes.LinkOf(7.4f);
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(pack.Contains(new Vec2(link * i + 0.01f, 0), 0), "a neck, where the two streams meet");
                var eye = new Vec2(link * (i + 0.5f), 0);
                Assert.IsFalse(pack.Contains(eye, World.PlayerRadius), "an eye between them, with room to stand");
                Assert.IsTrue(pack.Contains(eye + new Vec2(0, 2.4f), 0), "a stream on this side");
                Assert.IsTrue(pack.Contains(eye - new Vec2(0, 2.4f), 0), "and on that");
            }
            Assert.IsFalse(pack.Contains(new Vec2(-1, 0), World.PlayerRadius));
            Assert.IsFalse(pack.Contains(new Vec2(35, 0), World.PlayerRadius));
            Assert.IsFalse(pack.Contains(new Vec2(link / 2, 4.4f), World.PlayerRadius), "nothing beside it");
        }

        [Test]
        public void AStainHasBaysAndFingersAndCreepsOnAsItWas()
        {
            for (int seed = 0; seed < 12; seed++)
            {
                var way = Vec2.FromAngle(seed * 0.5f);
                Hazard Stain(float size, float width) => new Hazard(1, 1, 0, HazardShape.Blot, new Vec2(3, 3), way, size, width, 10, 0, 1);
                var small = Stain(5, 3);
                var big = Stain(7.4f, 5.4f);
                int bays = 0, fingers = 0;
                for (int i = 0; i < 72; i++)
                {
                    var off = Vec2.FromAngle(i * MathF.PI / 36);
                    Assert.IsTrue(small.Contains(small.Position + off * 2.9f, 0), "whole within its bays");
                    Assert.IsFalse(small.Contains(small.Position + off * 5.1f, 0), "nothing past its fingers");
                    bool finger = small.Contains(small.Position + off * 4, 0);
                    if (finger) fingers++; else bays++;
                    Assert.AreEqual(finger, big.Contains(big.Position + off * 6.4f, 0), "grown, the same outline");
                }
                Assert.Greater(fingers, 12, $"seed {seed}");
                Assert.Greater(bays, 12, $"seed {seed}");
            }
        }

        [Test]
        public void AStainStopsShortOfACapUntilItIsEatenThrough()
        {
            var world = Fight(out var marshal, out var player);
            float Hurt()
            {
                marshal.Position = player.Position + (Home - player.Position).Normalized * 6;
                Assert.IsTrue(world.ForceAttack(marshal, "spore_breath"));
                Run(world, 0.5f);
                var stain = world.Hazards.First(h => h.Shape == HazardShape.Blot && h.Contains(player.Position, 0));
                // Shielded from whatever else is about: only the moment it lands is looked at.
                while (world.Tick < stain.ResolveTick - 1) Run(world, World.TickSeconds);
                player.Health = player.Stats.MaxHealth;
                player.HolyShield = 0;
                float before = player.Health;
                Run(world, 2 * World.TickSeconds, shielded: false);
                return before - player.Health;
            }
            var nest = Of(world, marshal, PropKind.Nest)[0];
            world.ForceBreak(nest);
            player.Position = nest.Position;
            var cap = Of(world, marshal, PropKind.Cap).Single();
            for (int i = 0; i < World.CapWears; i++)
            {
                Assert.AreEqual(i, cap.Worn);
                Assert.IsNotEmpty(Of(world, marshal, PropKind.Cap));
                Assert.AreEqual(0, Hurt(), $"stain {i + 1}: whoever is on the cap is spared");
            }
            Assert.IsEmpty(Of(world, marshal, PropKind.Cap), "eaten through");
            Assert.Greater(Hurt(), 0, "bare ground is not");
        }

        [Test]
        public void StruckEnoughItRunsOffAsRatsAndIsItselfAgainElsewhere()
        {
            var world = Fight(out var marshal, out var player);
            marshal.Attack = null;
            marshal.State = BossState.Recover;
            marshal.StateTicks = 5;
            world.DamageBoss(marshal, player.Id, (int)(marshal.MaxHealth * World.FrayShare) + 1, false);
            Assert.AreEqual(BossState.Recover, marshal.State, "not out of the opening it has left");
            var from = marshal.Position;
            Until(world, () => marshal.State == BossState.Scatter, 1, "it comes apart before its next blow");
            Assert.IsEmpty(Of(world, marshal, PropKind.Rats), "no packs to break: it is only on its way");
            long apart = world.Tick;
            Run(world, World.FraySeconds + World.TickSeconds);
            Assert.AreEqual(BossState.Recover, marshal.State, "a breath, and it is itself again");
            Assert.IsFalse(world.Hazards.Any(h => h.Source == marshal.Id && h.Damage > 0 && h.StartTick > apart), "it is no blow");
            Assert.Greater(Vec2.Distance(marshal.Position, from), 2.5f, "somewhere else");
            Assert.LessOrEqual(Vec2.Distance(marshal.Position, player.Position), 6, "and not far from its target");
            Until(world, () => marshal.State == BossState.Telegraph, 6, "it goes on");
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
