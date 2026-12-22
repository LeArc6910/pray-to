using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Calling a felled boss back (BE5, Docs/BossEncounters.md 5절, World.BossCall): once felled in a world it does not
    // come back of itself; [부르기] at its empty place spends a calling item of its band (or a higher one) and it comes
    // after a short gathering. A wipe sends it back to its empty place.
    public class BossCallTests
    {
        static readonly Vec2 Home = TileMap.Center(30, 30);
        const float Radius = 10;

        static (World World, Boss Boss, Player Player) Arena(string bossId)
        {
            var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var boss = world.PlaceBoss(Bosses.Staged.Find(bossId), Home, Radius);
            var player = world.AddPlayer("a", null);
            player.Position = TileMap.Center(30, 3);
            return (world, boss, player);
        }

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        static BossCallSpot Fell(World world, Boss boss)
        {
            boss.Health = 0;
            Run(world, 1);
            Assert.IsEmpty(world.Bosses);
            return world.CallSpots.Single();
        }

        static void Give(World world, Player player, string item, int count = 1) =>
            player.Inventory.AddMaterial(world.Loot.FindMaterial(item), count);

        static int Count(World world, Player player, string item) => player.Inventory.CountOf(world.Loot.FindMaterial(item));

        [Test]
        public void AFelledBossLeavesAnEmptyPlaceAndStaysAway()
        {
            var (world, boss, _) = Arena("antlion");
            Assert.IsFalse(world.Felled("antlion"));
            var spot = Fell(world, boss);
            Assert.IsTrue(world.Felled("antlion"));
            Assert.AreEqual(Home, spot.Home);
            Assert.IsFalse(spot.Calling);
            Run(world, 600);
            Assert.IsEmpty(world.Bosses, "no coming back of itself");
            Assert.AreSame(spot, world.CallSpots.Single());
        }

        [Test]
        public void ItsCallingItemBringsItAfterTheGathering()
        {
            var (world, boss, player) = Arena("antlion");
            var spot = Fell(world, boss);
            Give(world, player, "call_iron", 2);
            player.Position = Home + new Vec2(0, -2);
            world.TakeEvents();

            Assert.IsTrue(world.Offer(player.Id, spot.Id));
            Assert.AreEqual(1, Count(world, player, "call_iron"), "one spent");
            Assert.IsTrue(spot.Calling);
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.BossCall && e.Amount == World.CallBegun && e.Target == player.Id));
            Assert.IsFalse(world.Offer(player.Id, spot.Id), "called once");
            Assert.AreEqual(1, Count(world, player, "call_iron"));

            Run(world, World.CallSeconds - 0.5f);
            Assert.IsEmpty(world.Bosses, "still gathering");
            Run(world, 1);
            var again = world.Bosses.Single();
            Assert.AreEqual("antlion", again.Definition.Id);
            Assert.AreNotEqual(BossState.Dormant, again.State, "it comes awake, the puzzle not done again");
            Assert.IsEmpty(world.CallSpots);
        }

        [Test]
        public void NothingThatCallsItIsRefused()
        {
            var (world, boss, player) = Arena("tide_serpent");
            var spot = Fell(world, boss);
            player.Position = Home + new Vec2(0, -2);
            Give(world, player, "call_iron");
            world.TakeEvents();
            Assert.IsFalse(world.Offer(player.Id, spot.Id), "a lower band");
            Assert.AreEqual(1, Count(world, player, "call_iron"), "nothing spent");
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.BossCall && e.Amount == World.CallRefused));

            Give(world, player, "call_void");
            player.Position = TileMap.Center(30, 3);
            Assert.IsFalse(world.Offer(player.Id, spot.Id), "out of reach");
            player.Position = Home + new Vec2(0, -2);
            Assert.IsTrue(world.Offer(player.Id, spot.Id), "a higher band calls it");
            Assert.AreEqual(0, Count(world, player, "call_void"));
        }

        [Test]
        public void TheBandsAndTheWardensSigil()
        {
            BossDefinition B(string id) => Bosses.Staged.Find(id);
            Assert.IsTrue(World.CallsBoss(B("cave_warden"), "warden_sigil"));
            Assert.IsTrue(World.CallsBoss(B("cave_warden"), "call_iron"));
            Assert.IsFalse(World.CallsBoss(B("antlion"), "warden_sigil"), "the sigil is the warden's only");
            Assert.IsFalse(World.CallsBoss(B("lava_titan"), "call_iron"));
            Assert.IsTrue(World.CallsBoss(B("lava_titan"), "call_mithril"));
            Assert.IsFalse(World.CallsBoss(B("black_knight"), "call_obsidian"));
            // One of the dawn needs no calling: he is back by himself (EB2).
            foreach (var boss in Bosses.Staged.Fights.Where(b => !World.ComesAtDawn(b)))
            {
                Assert.IsNotEmpty(boss.Arena.Calls, boss.Id + " can be called");
                Assert.IsTrue(World.CallsBoss(boss, "call_stardust"), boss.Id + ": stardust calls them all");
            }
            Assert.AreEqual("call_iron", World.CallBandFor(10));
            Assert.AreEqual("call_iron", World.CallBandFor(15));
            Assert.AreEqual("call_mithril", World.CallBandFor(25));
            Assert.AreEqual("call_void", World.CallBandFor(45));
            Assert.AreEqual("call_stardust", World.CallBandFor(60));

            // The sigil is spent before a band when both would do; it comes from the workbench.
            var (world, boss2, player) = Arena("cave_warden");
            Give(world, player, "call_iron");
            Give(world, player, "warden_sigil");
            Assert.AreEqual("warden_sigil", world.CallItemOf(player, B("cave_warden")).Id);
            var recipe = Gear.Data.Recipes.Single(r => r.Material?.Id == "warden_sigil");
            Assert.AreEqual(TileType.Workbench, recipe.Station);
            foreach (var item in World.CallBands) Assert.IsNotNull(world.Loot.FindMaterial(item), item);
        }

        [Test]
        public void AFelledLairBossesDoorOpensOnlyToOneWhoCanCallIt()
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Lava, lair: Bosses.Staged.Find("silk_mother")) });
            var gate = world.Gates.Last();
            var player = world.AddPlayer("a", null);
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            world.Bosses.Single().Health = 0;
            Run(world, 1);
            Assert.IsTrue(world.Felled("silk_mother"));
            Run(world, 400);
            Assert.IsEmpty(world.Bosses);

            // Out and back: the door holds without a calling item, opens with one, and inside waits the empty place.
            Assert.IsTrue(world.LeaveDungeon(player.Id, byMenu: true));
            Run(world, World.MenuLeaveSeconds + 0.5f);
            Assert.AreEqual(1, world.CloseEmptyDungeons());
            Assert.IsEmpty(world.CallSpots, "gone with its lair");
            player.Position = gate.Center;
            Assert.IsFalse(world.EnterDungeon(player.Id, gate.Index), "nothing to call it with");
            Give(world, player, "call_void");
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            Assert.IsEmpty(world.Bosses);
            var spot = world.CallSpots.Single(s => s.Definition.Id == "silk_mother");
            player.Position = spot.Home + new Vec2(0, -2);
            Assert.IsTrue(world.Offer(player.Id, spot.Id));
            Run(world, World.CallSeconds + 0.5f);
            Assert.AreEqual("silk_mother", world.Bosses.Single().Definition.Id);
        }

        [Test]
        public void TheWorldsSaveKeepsWhoWasFelled()
        {
            var (world, boss, _) = Arena("crystal_queen");
            Fell(world, boss);
            var (again, sleeping, _) = Arena("crystal_queen");
            Assert.AreEqual(BossState.Dormant, sleeping.State);
            again.RestoreDungeons(world.DungeonRecords.ToList());
            Assert.IsEmpty(again.Bosses, "not asleep in its arena for its puzzle again");
            Assert.AreEqual(Home, again.CallSpots.Single().Home);
        }

        [Test]
        public void AWipeSendsItBackToItsEmptyPlace()
        {
            var (world, boss, player) = Arena("antlion");
            var spot = Fell(world, boss);
            Give(world, player, "call_iron");
            player.Position = Home + new Vec2(0, -2);
            Assert.IsTrue(world.Offer(player.Id, spot.Id));
            Run(world, World.CallSeconds + 0.5f);
            Assert.AreEqual(1, world.Bosses.Count);

            player.Position = TileMap.Center(30, 3);
            Run(world, 10);
            Assert.IsEmpty(world.Bosses, "left, not asleep in its arena");
            Assert.IsFalse(world.CallSpots.Single().Calling, "the item spent, to be called again");
        }
    }
}
