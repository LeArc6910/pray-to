using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The crystal queen's constellation (왕관의 별자리) in a real fight (2026-12-25). It bursts over the ring her prison
    // left, but in a fight that ring had mostly gone of itself by then, and the measuring and the pictures, which laid the
    // one straight after the other, never showed it. So these take the ring away as a fight does, name the finisher as a
    // fight does (announce: nothing of the playtests' laying at once), and stand in her own hall.
    public class CrownConstellationTests
    {
        static (World World, Boss Boss, Player Player) Hall(ulong seed = 1)
        {
            var queen = Bosses.Staged.Find("crystal_queen");
            var map = WorldGenerator.ArenaSample(queen.Arena.Kind, queen.Arena.Shape, seed, out var shape);
            var world = new World(map, TileMap.Center(map.Width / 2, 2), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(queen, shape);
            var player = world.AddPlayer("a", null);
            player.Position = boss.Home + new Vec2(0, -4);
            world.TestGround = true;
            world.SetUndying(player.Id, true);
            // Woken as players wake her, step by step: woken at once, what she sleeps among stands on and takes the place of
            // crystals.
            Until(world, 20, () =>
            {
                foreach (var thing in world.Props.Where(p => p.Owner == boss.Id && p.Wakes && p.Breakable && !p.Lit).ToList()) world.ForceBreak(thing);
                return boss.State is not (BossState.Dormant or BossState.Enter or BossState.Roar);
            });
            boss.Phase = 3;
            boss.OpensPhase = false;
            return (world, boss, player);
        }

        static void Until(World world, float seconds, System.Func<bool> done)
        {
            for (int i = 0; i < World.Ticks(seconds) && !done(); i++) world.Step();
            Assert.IsTrue(done(), "not in time");
        }

        static List<BossProp> Crystals(World world) => world.Props.Where(p => p.Kind == PropKind.Crystal).ToList();
        static List<Hazard> Bursts(World world) => world.Hazards.Where(h => h.Order > 0).OrderBy(h => h.Order).ToList();
        static BossAttack Hail(Boss boss) => boss.Definition.Attacks.Single(a => a.Id == "shard_hail");

        // Her prison, chosen as in a fight, until its six stand.
        static List<Vec2> Prison(World world, Boss boss)
        {
            Assert.IsTrue(world.ForceAttack(boss, "prison", announce: true));
            Until(world, 5, () => Crystals(world).Count >= World.CageCrystals);
            return Crystals(world).Select(p => p.Position).ToList();
        }

        // The constellation named, and what it lays when its second is up.
        static List<Hazard> Constellation(World world, Boss boss)
        {
            Assert.IsTrue(world.ForceAttack(boss, "shard_hail", announce: true));
            Assert.AreEqual(BossState.Announce, boss.State);
            Until(world, 3, () => boss.State == BossState.Telegraph);
            return Bursts(world);
        }

        static void OverTheRing(World world, Boss boss, List<Vec2> ring, List<Hazard> bursts)
        {
            Assert.AreEqual(ring.Count, bursts.Count, "one burst for each of the ring");
            // Under her own body only the burst comes: no crystal rises there.
            bool Under(Vec2 spot) => Vec2.Distance(spot, boss.Position) < boss.Definition.Radius + 1;
            foreach (var spot in ring)
            {
                Assert.AreEqual(1, bursts.Count(b => Vec2.Distance(b.Position, spot) < 0.5f), "a burst where it stood");
                if (!Under(spot)) Assert.AreEqual(1, Crystals(world).Count(c => Vec2.Distance(c.Position, spot) < 0.5f), "and its crystal to see and to break");
            }
            Assert.IsTrue(Crystals(world).All(c => ring.Any(r => Vec2.Distance(c.Position, r) < 0.5f)), "none that does not burst");
        }

        // Called back ([부르기]) she wakes at once, what she slept among still standing in the ring's places.
        [Test]
        public void ACalledQueensRingStandsWholeToo()
        {
            var queen = Bosses.Staged.Find("crystal_queen");
            var map = WorldGenerator.ArenaSample(queen.Arena.Kind, queen.Arena.Shape, 1, out var shape);
            var world = new World(map, TileMap.Center(map.Width / 2, 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var player = world.AddPlayer("a", null);
            world.TestGround = true;
            world.SetUndying(player.Id, true);
            world.ForceFell(world.PlaceBoss(queen, shape));
            Until(world, 2, () => world.CallSpots.Count == 1);
            var spot = world.CallSpots.Single();
            player.Position = spot.Home + new Vec2(0, -2);
            foreach (var item in queen.Arena.Calls)
                if (world.Loot.FindMaterial(item) is MaterialDefinition material) player.Inventory.AddMaterial(material, 1);
            Assert.IsTrue(world.Offer(player.Id, spot.Id));
            Until(world, 20, () => world.Bosses.Any(b => b.State is not (BossState.Dormant or BossState.Enter or BossState.Roar)));
            var boss = world.Bosses.Single();
            boss.Phase = 3;
            boss.OpensPhase = false;
            Assert.IsTrue(world.ForceAttack(boss, "prison", announce: true));
            Until(world, 5, () => boss.CageSpots.Count == World.CageCrystals && boss.State == BossState.Approach);
            var ring = boss.CageSpots.ToList();
            OverTheRing(world, boss, ring, Constellation(world, boss));
        }

        [Test]
        public void ItBurstsOverTheWholeRingThoughEveryCrystalHasGoneOfItself()
        {
            var (world, boss, _) = Hall();
            var ring = Prison(world, boss);
            // Their ten seconds over.
            Until(world, 20, () =>
            {
                boss.FinisherFree = long.MaxValue;
                return !Crystals(world).Any(c => ring.Any(r => Vec2.Distance(r, c.Position) < 0.5f));
            });
            boss.FinisherOn = null;
            boss.FinisherFree = 0;
            Assert.IsTrue(world.FinisherReady(boss, Hail(boss)), "it may still be chosen");
            OverTheRing(world, boss, ring, Constellation(world, boss));
        }

        [Test]
        public void ItBurstsOverTheWholeRingThoughOtherCrystalsPushedItOut()
        {
            var (world, boss, _) = Hall();
            var ring = Prison(world, boss);
            // 수정 꽂기 sets more of its own, and the most that may stand is six.
            Assert.IsTrue(world.ForceAttack(boss, "web_quake"));
            Until(world, 3, () => Crystals(world).Any(c => ring.All(r => Vec2.Distance(r, c.Position) > 0.5f)));
            Assert.Less(Crystals(world).Count(c => ring.Any(r => Vec2.Distance(r, c.Position) < 0.5f)), ring.Count, "pushed out");
            OverTheRing(world, boss, ring, Constellation(world, boss));
        }

        [Test]
        public void WhereThePlayersBrokeOneItNeitherRisesNorBurstsAgain()
        {
            var (world, boss, _) = Hall();
            var ring = Prison(world, boss);
            var broken = Crystals(world)[0];
            world.ForceBreak(broken);
            ring.RemoveAll(r => Vec2.Distance(r, broken.Position) < 0.5f);
            var bursts = Constellation(world, boss);
            OverTheRing(world, boss, ring, bursts);
            Assert.IsFalse(bursts.Any(b => Vec2.Distance(b.Position, broken.Position) < 0.5f));

            // Broken as it lights: its burst goes, and with it what of it ran on into the corners.
            var next = Crystals(world)[0];
            int marks = world.Hazards.Count(h => h.OfProp == next.Id);
            Assert.GreaterOrEqual(marks, 1);
            world.ForceBreak(next);
            Assert.IsFalse(world.Hazards.Any(h => h.OfProp == next.Id));
            Assert.AreEqual(ring.Count - 1, Bursts(world).Count);
        }

        [Test]
        public void EveryOneBrokenThePrisonComesFirstWhateverOtherCrystalsStand()
        {
            var (world, boss, _) = Hall();
            var ring = Prison(world, boss);
            Assert.IsTrue(world.ForceAttack(boss, "web_quake"));
            Until(world, 3, () => Crystals(world).Any(c => ring.All(r => Vec2.Distance(r, c.Position) > 0.5f)));
            // The ones pushed out are not there to break: they count as standing until broken.
            boss.CageSpots.RemoveAll(s => Crystals(world).All(c => Vec2.Distance(c.Position, s) > 0.5f));
            foreach (var crystal in Crystals(world).Where(c => ring.Any(r => Vec2.Distance(r, c.Position) < 0.5f))) world.ForceBreak(crystal);
            Assert.IsNotEmpty(Crystals(world), "others stand");
            boss.FinisherOn = null;
            boss.FinisherFree = 0;
            Assert.IsFalse(world.FinisherReady(boss, Hail(boss)));
        }

        [Test]
        public void NowhereInHerHallIsOutOfReachNotEvenItsCornersYetBehindABurstCrystalIsAWay([Values(1ul, 2ul, 3ul, 4ul, 5ul, 6ul, 7ul, 8ul)] ulong seed)
        {
            var (world, boss, _) = Hall(seed);
            Prison(world, boss);
            var bursts = Constellation(world, boss);
            var marks = world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0).ToList();
            var floor = new List<Vec2>();
            var (x0, y0, x1, y1) = boss.Arena.Box;
            for (float y = y0; y <= y1 + 1; y += 0.5f)
                for (float x = x0; x <= x1 + 1; x += 0.5f)
                {
                    var at = new Vec2(x, y);
                    if (boss.Arena.Holds(at, 0) && !Collision.Overlaps(world.Map, at, World.PlayerRadius * 0.9f)) floor.Add(at);
                }
            Assert.Greater(floor.Count, 500);
            // A step of the floor may graze a rounded edge, no more.
            int spared = floor.Count(at => !marks.Any(m => world.StrikesAt(m, at)));
            Assert.LessOrEqual(spared, floor.Count / 500, $"{spared} of {floor.Count} spots untouched");

            // What reaches into a corner lands with its crystal's own burst, and is one blow with it.
            foreach (var corner in marks.Where(m => m.Order == 0))
            {
                var of = bursts.Single(b => b.Group == corner.Group);
                Assert.AreEqual(of.ResolveTick, corner.ResolveTick);
                Assert.AreEqual(of.Damage, corner.Damage);
            }
            // Once the first has burst, there is floor by it that nothing still to come reaches.
            var first = bursts[0];
            var left = marks.Where(m => m.ResolveTick > first.ResolveTick).ToList();
            Assert.IsTrue(floor.Any(at => Vec2.Distance(at, first.Position) < 3 && !left.Any(m => world.StrikesAt(m, at))), "a way through");
        }

        [Test]
        public void StandingWhereABurstAndItsCornerMeetIsStruckOnce()
        {
            var (world, boss, player) = Hall();
            Prison(world, boss);
            var bursts = Constellation(world, boss);
            var pairs = world.Hazards.Where(h => h.Order == 0 && h.Group != 0 && h.Source == boss.Id)
                .Select(c => (Corner: c, Burst: bursts.Single(b => b.Group == c.Group))).ToList();
            Assert.IsNotEmpty(pairs);
            // A spot under both, and under no other burst.
            Vec2? both = null;
            foreach (var (corner, burst) in pairs)
                for (float d = 0; d <= corner.Size && both == null; d += 0.1f)
                {
                    var at = corner.Position + (burst.Position - corner.Position).Normalized * d;
                    if (world.StrikesAt(corner, at) && world.StrikesAt(burst, at) && !Collision.Overlaps(world.Map, at, World.PlayerRadius)
                        && bursts.All(b => b == burst || !world.StrikesAt(b, at))) both = at;
                }
            Assert.IsNotNull(both);
            world.ClearHits(player.Id);
            for (int i = 0; i < World.Ticks(6) && Bursts(world).Count > 0; i++)
            {
                player.Position = both.Value;
                world.Step();
            }
            Assert.AreEqual(1, world.HitsOn(player.Id).Count(h => h.What == Hail(boss).Name));
        }
    }
}
