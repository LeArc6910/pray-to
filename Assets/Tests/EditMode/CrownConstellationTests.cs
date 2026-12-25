using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The crystal queen's constellation (왕관의 별자리) in a real fight (2026-12-25). It is drawn through six crystals, but in
    // a fight those of the prison before it had mostly gone of themselves by then, and the measuring and the pictures,
    // which laid the one straight after the other, never showed it. So these take them away as a fight does, name the
    // finisher as a fight does (announce: nothing of the playtests' laying at once), and stand in her own hall.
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
        static BossAttack Hail(Boss boss) => boss.Definition.Attacks.Single(a => a.Id == "shard_hail");

        // Her prison, chosen as in a fight, until its six stand.
        static List<Vec2> Prison(World world, Boss boss)
        {
            Assert.IsTrue(world.ForceAttack(boss, "prison", announce: true));
            Until(world, 5, () => Crystals(world).Count >= World.CageCrystals);
            return Crystals(world).Select(p => p.Position).ToList();
        }

        // The constellation named and begun: her six stand, nothing else of hers takes their places, and through the whole
        // of it every one of them bursts.
        static void OverSix(World world, Boss boss)
        {
            Assert.IsTrue(world.ForceAttack(boss, "shard_hail", announce: true));
            Assert.AreEqual(BossState.Announce, boss.State);
            Until(world, 3, () => boss.State == BossState.Telegraph);
            Assert.AreEqual(World.CageCrystals, Crystals(world).Count, "six to draw it through");
            Assert.IsFalse(world.Props.Any(p => p.Owner == boss.Id && p.Wakes), "nothing she slept among");
            var ways = Crystals(world).Select(c => (c.Position - boss.Home).Normalized).ToList();
            var struck = new HashSet<int>();
            Until(world, 20, () =>
            {
                foreach (var cone in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Cone && h.Damage > 0))
                    struck.Add(ways.FindIndex(w => Vec2.Distance(w, cone.Direction) < 0.05f));
                return boss.State == BossState.Approach;
            });
            Assert.IsTrue(Enumerable.Range(0, World.CageCrystals).All(struck.Contains), "a burst from each");
        }

        // Called back ([부르기]) she wakes at once, what she slept among still standing in the ring's places.
        [Test]
        public void ACalledQueensSixStandToo()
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
            Until(world, 40, () => boss.CageSpots.Count == World.CageCrystals && boss.State == BossState.Approach);
            OverSix(world, boss);
        }

        [Test]
        public void ItIsDrawnThroughSixThoughEveryCrystalHasGoneOfItself()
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
            OverSix(world, boss);
        }

        [Test]
        public void ItIsDrawnThroughSixThoughOtherCrystalsPushedItOut()
        {
            var (world, boss, _) = Hall();
            var ring = Prison(world, boss);
            // 수정 꽂기 sets more of its own, and the most that may stand is six.
            Assert.IsTrue(world.ForceAttack(boss, "web_quake"));
            Until(world, 3, () => Crystals(world).Any(c => ring.All(r => Vec2.Distance(r, c.Position) > 0.5f)));
            Assert.Less(Crystals(world).Count(c => ring.Any(r => Vec2.Distance(r, c.Position) < 0.5f)), ring.Count, "pushed out");
            OverSix(world, boss);
        }

        [Test]
        public void OneBrokenBeforeItStillLetsItCome()
        {
            var (world, boss, _) = Hall();
            Prison(world, boss);
            world.ForceBreak(Crystals(world)[0]);
            Assert.AreEqual(World.CageCrystals - 1, boss.CageSpots.Count);
            boss.FinisherOn = null;
            boss.FinisherFree = 0;
            Assert.IsTrue(world.FinisherReady(boss, Hail(boss)));
            OverSix(world, boss);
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
    }
}
