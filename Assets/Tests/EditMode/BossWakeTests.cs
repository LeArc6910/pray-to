using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // What wakes a boss (A3, Docs/BossArenas.md 3절, World.BossWake): its arenas.csv wake rule, decided on the host;
    // and who fights it (Docs/BossEncounters.md 2절): those at its arena as it wakes, behind its fog wall.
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
            player.Position = Home + new Vec2(0, -4);
            foreach (var banner in world.Props.Where(p => p.Owner == boss.Id && p.Wakes).ToList()) world.ForceBreak(banner);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State, "the banners down, Morg marches");
            player.Position = TileMap.Center(30, 3);
            Run(world, 0.1f);
            Assert.AreEqual(BossState.Dormant, boss.State, "its one fighter gone, it goes back at once");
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
        public void AsleepABlowNeitherWakesNorHurtsIt()
        {
            var (world, boss, player) = Arena("crystal_queen");
            player.Position = boss.Position + new Vec2(0, -(boss.Definition.Radius + 0.6f));
            player.Facing = new Vec2(0, 1);
            world.SetAttacking(player.Id, true);
            Run(world, 1);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.IsTrue(boss.Invulnerable);
            world.Hurt(boss, player, 100);
            Assert.AreEqual(boss.MaxHealth, boss.Health);
        }

        [Test]
        public void ItsFightersAreThoseAtItsArenaAsItWakesAndOthersMeetItsWall()
        {
            var (world, boss, player) = Arena("cave_warden");
            var far = world.AddPlayer("b", null);
            far.Position = TileMap.Center(30, 3);
            player.Position = Home + new Vec2(0, -4);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(boss.Definition.Health, boss.MaxHealth, 0.5f, "counted for the one at its arena only");
            float health = boss.Health;

            // The other comes late: put back outside its wall, told so, its blow lost; the health stays.
            far.Position = Home + new Vec2(2, -4);
            var events = new System.Collections.Generic.List<SimEvent>();
            for (int i = 0; i < World.Ticks(0.2f); i++)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            Assert.IsFalse(boss.Arena.Holds(far.Position, 0), "kept off its ground");
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.BossShut && e.Target == far.Id));
            Assert.AreEqual(boss.Definition.Health, boss.MaxHealth, 0.5f);
            boss.State = BossState.Recover;
            world.Hurt(boss, far, 100);
            Assert.AreEqual(health, boss.Health, "a blow from beyond the wall dies on it");

            // Its one fighter walks off: that is the end of it, set back at once, whole.
            player.Position = TileMap.Center(30, 3);
            Run(world, 0.1f);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(boss.MaxHealth, boss.Health);
            Assert.AreEqual(0, boss.CountedFor.Count);
        }

        [Test]
        public void TwoFightTogetherOneFallsBothShareTheWin()
        {
            var (world, boss, player) = Arena("cave_warden");
            var friend = world.AddPlayer("b", null);
            player.Position = Home + new Vec2(0, -4);
            friend.Position = Home + new Vec2(2, -4);
            Run(world, 0.2f);
            float more = boss.Definition.Health * boss.Definition.HealthPerPlayer / 100f;
            Assert.AreEqual(boss.Definition.Health + more, boss.MaxHealth, 0.5f, "counted for both");
            friend.Health = 0;
            world.Step();
            Assert.AreNotEqual(BossState.Dormant, boss.State, "one still stands");
            world.Hurt(boss, (int)boss.Health + 1);
            Assert.IsTrue(boss.IsDead);
            Assert.IsTrue(friend.Records.ContainsKey((RecordKind.Boss, boss.Definition.Id)), "the fallen one shares it");
            Assert.IsTrue(player.Records.ContainsKey((RecordKind.Boss, boss.Definition.Id)));
        }

        [Test]
        public void AllItsFightersFallenItGoesBackAtOnce()
        {
            var (world, boss, player) = Arena("cave_warden");
            player.Position = Home + new Vec2(0, -4);
            Run(world, 0.2f);
            boss.Health = boss.MaxHealth / 2;
            player.Health = 0;
            world.Step();
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(boss.MaxHealth, boss.Health);
            Assert.AreEqual(boss.Home, boss.Position);
        }
    }
}
