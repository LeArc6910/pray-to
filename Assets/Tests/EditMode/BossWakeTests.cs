using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // What wakes a boss (A3, Docs/BossArenas.md 3절, World.BossWake): its arenas.csv wake rule, decided on the host;
    // and a newcomer to a fight under way adds to its health.
    public class BossWakeTests
    {
        static readonly Vec2 Home = TileMap.Center(30, 30);
        const float Radius = 10;

        static (World World, Boss Boss, Player Player) Arena(string bossId, WorldConfig config = null)
        {
            var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, config ?? new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var boss = world.PlaceBoss(Bosses.Staged.Find(bossId), Home, Radius);
            var player = world.AddPlayer("a", null);
            player.Position = TileMap.Center(30, 3);
            return (world, boss, player);
        }

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        [Test]
        public void TheSheetGivesEachBossItsWake()
        {
            Assert.AreEqual(BossWake.Threshold, Bosses.Staged.Find("cave_warden").Arena.Wake);
            Assert.AreEqual(BossWake.Trigger, Bosses.Staged.Find("crystal_queen").Arena.Wake);
            Assert.AreEqual(3, Bosses.Staged.Find("crystal_queen").Arena.Trigger);
            Assert.AreEqual(BossWake.Ambush, Bosses.Staged.Find("antlion").Arena.Wake);
            Assert.AreEqual(BossWake.Roam, Bosses.Staged.Find("tide_serpent").Arena.Wake);
            Assert.AreEqual(BossWake.Summon, Bosses.Staged.Find("void_lord").Arena.Wake);
            Assert.AreEqual("void_essence", Bosses.Staged.Find("void_lord").Arena.Offer);
            Assert.IsNotNull(Gear.Data.FindMaterial("void_essence"));
            Assert.AreEqual(0, Bosses.Staged.Bosses.Count(b => b.Arena.Wake == BossWake.Near), "none waits to be walked up to as before");
        }

        [Test]
        public void TheWardenRisesAsOneStepsOverTheThreshold()
        {
            var (world, boss, player) = Arena("cave_warden");
            player.Position = Home + new Vec2(0, -(Radius - 1));
            Run(world, 0.3f);
            Assert.AreEqual(BossState.Dormant, boss.State, "on the edge, not over it");
            player.Position = Home + new Vec2(0, -(Radius - 3));
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void TheAntlionLiesHiddenUntilSomeonePassesItsMiddle()
        {
            var (world, boss, player) = Arena("antlion");
            player.Position = Home + new Vec2(6, 0);
            Run(world, 0.5f);
            Assert.AreEqual(BossState.Dormant, boss.State, "well inside, but not by it");
            player.Position = Home + new Vec2(0, -(World.AmbushReach + 0.5f));
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void TheQueenComesWhenHerEggsAreBroken()
        {
            var (world, boss, player) = Arena("crystal_queen");
            var eggs = world.Props.Where(p => p.Owner == boss.Id && p.Wakes).ToList();
            Assert.AreEqual(3, eggs.Count);
            Assert.IsTrue(eggs.All(e => e.Kind == PropKind.Egg && e.Breakable && boss.Arena.Holds(e.Position, 0)));
            player.Position = Home + new Vec2(0, -4);
            Run(world, 0.5f);
            Assert.AreEqual(BossState.Dormant, boss.State, "walking in is not enough");
            world.ForceBreak(eggs[0]);
            world.ForceBreak(eggs[1]);
            Run(world, 0.2f);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(1, world.TriggersLeft(boss));
            world.ForceBreak(eggs[2]);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(0, world.TriggersLeft(boss), "the eggs are gone once it fights");
        }

        [Test]
        public void SetBackToSleepItsThingsStandAgain()
        {
            var (world, boss, player) = Arena("mad_general");
            foreach (var banner in world.Props.Where(p => p.Owner == boss.Id && p.Wakes).ToList()) world.ForceBreak(banner);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State, "the banners down, Morg marches");
            player.Position = TileMap.Center(30, 3);
            Run(world, 7);
            Assert.AreEqual(BossState.Dormant, boss.State, "left alone it goes back");
            Assert.AreEqual(3, world.TriggersLeft(boss));
            Assert.IsTrue(world.Props.Where(p => p.Owner == boss.Id && p.Wakes).All(p => p.Kind == PropKind.Banner));
        }

        [Test]
        public void TheVoidLordIsCalledAtItsAltarFreeTheFirstTimeThenForAnOffering()
        {
            var (world, boss, player) = Arena("void_lord");
            player.Position = Home + new Vec2(0, -1.5f);
            Run(world, 1);
            Assert.AreEqual(BossState.Dormant, boss.State, "standing at the altar calls nothing");
            player.Position = Home + new Vec2(0, -8);
            Assert.IsFalse(world.Offer(player.Id, boss.Id), "too far");
            player.Position = Home + new Vec2(0, -(World.AltarReach - 0.2f));
            Assert.IsTrue(world.Offer(player.Id, boss.Id), "the first calling asks nothing");
            Assert.AreNotEqual(BossState.Dormant, boss.State);

            // Gone back to sleep, it now asks its essence.
            player.Position = TileMap.Center(30, 3);
            Run(world, 7);
            Assert.AreEqual(BossState.Dormant, boss.State);
            player.Position = Home + new Vec2(0, -2);
            Assert.IsFalse(world.Offer(player.Id, boss.Id), "nothing to lay on it");
            var essence = Gear.Data.FindMaterial("void_essence");
            player.Inventory.AddMaterial(essence, 2);
            Assert.IsTrue(world.Offer(player.Id, boss.Id));
            Assert.AreEqual(1, player.Inventory.CountOf(essence));
            Assert.IsFalse(world.Offer(player.Id, boss.Id), "awake already");
        }

        [Test]
        public void TheSerpentGoesRoundItsGroundAndWakesWhenItSeesSomeone()
        {
            var (world, boss, player) = Arena("tide_serpent");
            var start = boss.Position;
            Run(world, 3);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.Greater(Vec2.Distance(boss.Position, start), 1, "it roams asleep");
            Assert.IsTrue(boss.Arena.Holds(boss.Position, 0));
            player.Position = boss.Position + new Vec2(0, -(World.RoamSight - 1));
            if (!boss.Arena.Holds(player.Position, 0)) player.Position = boss.Arena.Keep(player.Position, 1);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void AnyBlowStillWakesIt()
        {
            var (world, boss, player) = Arena("void_lord");
            player.Position = boss.Position + new Vec2(0, -(boss.Definition.Radius + 0.6f));
            player.Facing = new Vec2(0, 1);
            world.SetAttacking(player.Id, true);
            Run(world, 1);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void ANewcomerAddsToItsHealthKeepingItsShareUntilTheThirdPhase()
        {
            var (world, boss, player) = Arena("cave_warden");
            player.Position = Home + new Vec2(0, -4);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            float alone = boss.MaxHealth;
            boss.Health = alone * 0.5f;
            var late = world.AddPlayer("b", null);
            late.Position = Home + new Vec2(2, -4);
            world.Step();
            float more = boss.Definition.Health * boss.Definition.HealthPerPlayer / 100f;
            Assert.AreEqual(alone + more, boss.MaxHealth, 0.5f);
            Assert.AreEqual(0.5f, boss.Health / boss.MaxHealth, 0.01f, "the same share left");
            Assert.IsTrue(boss.CountedFor.Contains(late.Id));

            // From the third phase on a newcomer adds nothing.
            boss.Phase = 3;
            float before = boss.MaxHealth;
            var third = world.AddPlayer("c", null);
            third.Position = Home + new Vec2(-2, -4);
            world.Step();
            Assert.AreEqual(before, boss.MaxHealth);
        }
    }
}
