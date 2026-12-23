using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The arenas' ground (A1, Docs/BossArenas.md 4절, ArenaShape): the round room answers as the old radius did, a
    // shape of tiles keeps the boss and the patterns on its tiles, and the sheet names a form and a wake for each boss.
    public class ArenaShapeTests
    {
        static readonly Vec2 Middle = TileMap.Center(30, 30);

        // A long hall (as a gorge is): 7 wide across x, 31 long up y, round the middle.
        static ArenaShape Hall()
        {
            var tiles = new List<(int X, int Y)>();
            for (int y = 15; y <= 45; y++)
                for (int x = 27; x <= 33; x++) tiles.Add((x, y));
            return ArenaShape.Mask(ArenaForm.Gorge, Middle, tiles);
        }

        [Test]
        public void TheRoundRoomAnswersAsTheRadiusDid()
        {
            var round = ArenaShape.Round(Middle, 10);
            Assert.AreEqual(ArenaForm.Round, round.Form);
            Assert.AreEqual(10, round.Span);
            Assert.IsTrue(round.Holds(Middle + new Vec2(0, 15.9f), 6));
            Assert.IsFalse(round.Holds(Middle + new Vec2(0, 16.1f), 6));
            Assert.IsTrue(round.Holds(Middle + new Vec2(8.9f, 0), -1));
            Assert.IsFalse(round.Holds(Middle + new Vec2(9.1f, 0), -1));
            var kept = round.Keep(Middle + new Vec2(20, 0), 2);
            Assert.AreEqual(8, Vec2.Distance(kept, Middle), 1e-4f);
            Assert.AreEqual(Middle + new Vec2(1, 1), round.Keep(Middle + new Vec2(1, 1), 2));
            Assert.AreEqual(Middle + new Vec2(0, 7), round.Out(new Vec2(0, 1), 7));
            Assert.AreEqual(Middle + new Vec2(-13, 0), round.Beyond(new Vec2(-1, 0), 3));
            Assert.AreEqual((20, 20, 40, 40), round.Box);
        }

        [Test]
        public void AShapeOfTilesHoldsItsTilesAndAMarginRound()
        {
            var hall = Hall();
            Assert.AreEqual(ArenaForm.Gorge, hall.Form);
            Assert.IsTrue(hall.Holds(Middle, 0));
            Assert.IsTrue(hall.Holds(TileMap.Center(30, 44), 0), "down the hall");
            Assert.IsFalse(hall.Holds(TileMap.Center(38, 30), 0), "off its side");
            Assert.IsTrue(hall.Holds(TileMap.Center(38, 30), 6), "within a margin of its side");
            Assert.IsFalse(hall.Holds(TileMap.Center(42, 30), 6));
            Assert.IsTrue(hall.Holds(TileMap.Center(30, 40), -2), "deep in");
            Assert.IsFalse(hall.Holds(TileMap.Center(27, 30), -2), "at its wall");
            Assert.AreEqual((27, 15, 33, 45), hall.Box);
            Assert.Greater(hall.Span, 14);
        }

        [Test]
        public void AShapeKeepsASpotOnItsTilesAndReachesFurtherDownItsLength()
        {
            var hall = Hall();
            var kept = hall.Keep(TileMap.Center(45, 30), 1);
            Assert.IsTrue(hall.Holds(kept, -0.9f), $"kept at {kept}");
            Assert.Less(Vec2.Distance(kept, TileMap.Center(45, 30)), 14);
            var inside = TileMap.Center(30, 35);
            Assert.AreEqual(inside, hall.Keep(inside, 1), "a spot already in is left");
            Assert.Greater(hall.Reach(new Vec2(0, 1)), 13);
            Assert.Less(hall.Reach(new Vec2(1, 0)), 4);
            // A pattern laid for a circle lands on the hall: as far down it as across it, in proportion.
            Assert.IsTrue(hall.Holds(hall.Out(new Vec2(1, 0), hall.Span * 0.9f), 0));
            Assert.IsTrue(hall.Holds(hall.Out(new Vec2(0, -1), hall.Span * 0.9f), 0));
            Assert.IsFalse(hall.Holds(hall.Beyond(new Vec2(1, 0), 3), 1));
        }

        [Test]
        public void ABossInAShapedArenaStaysOnItsTiles()
        {
            var map = Maps.Room(60);
            var world = new World(map, TileMap.Center(30, 5), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var hall = Hall();
            var boss = world.PlaceBoss(Bosses.Shipped.Find("mad_general"), hall);
            Assert.AreSame(hall, boss.Arena);
            Assert.AreEqual(Middle, boss.Home);
            Assert.AreEqual(Math.Min(hall.Span, Boss.PatternReach), boss.ArenaRadius, "its patterns measure no more than PatternReach");
            var player = world.AddPlayer("a", null);
            player.Position = TileMap.Center(30, 33);
            for (int i = 0; i < World.Ticks(1); i++)
            {
                // Whoever stands there lives through its first blows.
                player.Health = 100000;
                world.Step();
            }
            Assert.AreNotEqual(BossState.Dormant, boss.State, "woken in the hall");
            // Off to the side of the hall, where a round room of its span would let the boss follow.
            player.Position = TileMap.Center(40, 30);
            for (int i = 0; i < World.Ticks(6); i++)
            {
                world.Step();
                player.Health = 100000;
                Assert.IsTrue(hall.Holds(boss.Position, 0.05f), $"tick {i}: at {boss.Position}");
            }
        }

        [Test]
        public void TheSheetNamesAFormAndAWakeAndLeavesTheOldWayWhenEmpty()
        {
            var bosses = Bosses.Parse(Bosses.BossesHeader + "cave_warden,파수꾼,1000,50,0,2,1,,1,3,10\ncrystal_queen,여왕,1000,50,0,2,1,,1,3,10\n", Bosses.AttacksHeader);
            var data = ArenaSheet.Parse("boss,arena,appear,entrance,seconds,again,title,shape,wake\n" +
                "cave_warden,Ruin,Wait,Awaken,4,1,파수꾼,Pillars,Threshold\n" +
                "crystal_queen,Nest,Descend,Cocoon,3,1,여왕,,\n", bosses);
            Assert.IsEmpty(data.Errors);
            Assert.AreEqual(ArenaForm.Pillars, data.Find("cave_warden").Shape);
            Assert.AreEqual(BossWake.Threshold, data.Find("cave_warden").Wake);
            Assert.AreEqual(ArenaForm.Round, data.Find("crystal_queen").Shape);
            Assert.AreEqual(BossWake.Near, data.Find("crystal_queen").Wake);
            var bad = ArenaSheet.Parse("boss,arena,appear,entrance,seconds,again,title,shape\ncave_warden,Ruin,Wait,Awaken,4,1,파수꾼,Hexagon\n", bosses);
            Assert.AreEqual(1, bad.Errors.Count);
            StringAssert.Contains("2행", bad.Errors[0]);
        }

        [Test]
        public void EveryArenaOfAWorldHasItsGroundAndTheHostGivesItToItsBoss()
        {
            var world = WorldGenerator.Generate(3, story: Tales.Shipped, arenas: Bosses.Staged.Arenas);
            Assert.AreEqual(world.Arenas.Count, world.ArenaShapes.Count);
            for (int i = 0; i < world.Arenas.Count; i++)
            {
                Assert.AreEqual(world.Arenas[i], world.ArenaShapes[i].Middle);
                Assert.AreSame(world.ArenaShapes[i], world.ShapeOf(world.Arenas[i]));
            }
            var host = new WorldHost(3, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped);
            foreach (var boss in host.World.Bosses) Assert.AreSame(host.Generated.ShapeOf(boss.Home), boss.Arena, boss.Definition.Id);
        }
    }
}
