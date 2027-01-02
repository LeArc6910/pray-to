using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Rift defense (World.RiftDefense.cs, Docs/RiftDefense.md D1): a portal, the shards a stage costs, a run laid in the
    // pocket, ready and the challenge, ten waves on the tower, the chest, a tower lost, a late one's share.
    public class RiftTests
    {
        static readonly MaterialDefinition Shard = Gear.Data.FindMaterial(World.RiftShard);
        static readonly MaterialDefinition Key = Gear.Data.FindMaterial(World.RiftKey);

        // A floor of 320 by 40 with the pocket above it and a rift gate (the altar) in it; a player beside the gate.
        static World Portal(out Player player, int shards = 10)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map[40, 21] = TileType.RiftAltar;
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            player = world.AddPlayer("a", Gear.Wearing("iron_sword"));
            player.Position = TileMap.Center(40, 20);
            if (shards > 0) player.Inventory.AddMaterial(Shard, shards);
            return world;
        }

        static void Run(World world, float seconds)
        {
            for (int i = World.Ticks(seconds); i > 0; i--) world.Step();
        }

        static void KillWave(World world, RiftRun run)
        {
            foreach (var monster in run.Monsters) monster.Health = 0;
            world.Step();
            world.Step();
        }

        // Opened, gone in and challenged: the waves about to start.
        static RiftRun Challenged(World world, Player player, int level = 50, int stage = 1)
        {
            Assert.IsTrue(world.OpenRiftDefense(player.Id, level, stage));
            Run(world, World.EnterSeconds + 0.2f);
            var run = world.RiftRuns.Single();
            Assert.AreEqual($"레벨 {level}", Zones.Text(run.Dungeon), "a rift's own level, not a zone");
            Assert.IsTrue(world.RiftChallenge(player.Id));
            return run;
        }

        [Test]
        public void TheStagesCostsAndTheSheet()
        {
            Assert.AreEqual(new[] { 1, 1, 1, 2, 2, 2, 3, 3, 3, 4 }, Enumerable.Range(1, 10).Select(World.RiftCost).ToArray());
            Assert.AreEqual(2, World.RiftMouthsFor(1));
            Assert.AreEqual(3, World.RiftMouthsFor(4));
            Assert.AreEqual(4, World.RiftMouthsFor(8));
            Assert.AreEqual(2, World.ShardsForFighter(12));
            Assert.AreEqual(3, World.ShardsForFighter(25));
            Assert.AreEqual(4, World.ShardsForFighter(40));
            Assert.AreEqual(10, RiftStageSheet.Default.Stages.Count);
            Assert.IsTrue(RiftStageSheet.Default.Of(7).OldAffix);
            Assert.IsFalse(RiftStageSheet.Default.Of(6).OldAffix);
        }

        // The shipped sheet and the stand-in the game plays with when it cannot read it are the same table (D6 tuned
        // 6~10: the load grows gently past 5 and the blows harder, so gear and machines rather than numbers decide).
        [Test]
        public void TheShippedSheetIsTheDefaultAndItsLoadGrowsGentlyPastFive()
        {
            var shipped = RiftStageSheet.Parse(System.IO.File.ReadAllText(RepoFile.Find("Assets/_Project/Data/World/" + RiftStageSheet.File)));
            Assert.IsTrue(shipped.Success, string.Join("; ", shipped.Errors));
            Assert.AreEqual(RiftStageSheet.Default.Count, shipped.Count);
            for (int s = 1; s <= shipped.Count; s++)
            {
                RiftStage a = shipped.Of(s), b = RiftStageSheet.Default.Of(s);
                Assert.AreEqual((b.Health, b.Damage, b.Count, b.ElitePercent, b.Gear, b.Rare, b.Epic, b.Runes, b.OldAffix, b.BonusPercent, b.Rebuilds),
                    (a.Health, a.Damage, a.Count, a.ElitePercent, a.Gear, a.Rare, a.Epic, a.Runes, a.OldAffix, a.BonusPercent, a.Rebuilds), $"stage {s}");
            }
            // What a wave weighs (health × count × elites at ChampionHealth): every stage heavier than the one before,
            // and past 5 by less than a fifth a stage, as the bots found the cliff there (Docs/RiftDefense.md 12절 D6).
            static float Load(RiftStage r) => r.Health * r.Count * (1 + (World.ChampionHealth - 1) * r.ElitePercent / 100f);
            for (int s = 2; s <= shipped.Count; s++)
            {
                float grow = Load(shipped.Of(s)) / Load(shipped.Of(s - 1));
                Assert.Greater(grow, 1, $"stage {s}");
                if (s > 5) Assert.Less(grow, 1.2f, $"stage {s}");
                Assert.GreaterOrEqual(shipped.Of(s).Damage, shipped.Of(s - 1).Damage, $"stage {s}");
                Assert.Greater(shipped.Of(s).Rebuilds, shipped.Of(s - 1).Rebuilds, $"stage {s}");
            }
        }

        [Test]
        public void ALevelOpensWithItsBossAndTheLastOnesAreOpenFromTheStart()
        {
            var none = new System.Collections.Generic.Dictionary<(RecordKind, string), int>();
            Assert.IsFalse(World.RiftLevelOpen(none, 10));
            Assert.IsFalse(World.RiftLevelOpen(none, 12), "not a rift level");
            Assert.IsTrue(World.RiftLevelOpen(none, 50));
            Assert.IsTrue(World.RiftLevelOpen(none, 60));
            none[(RecordKind.Boss, "crystal_queen")] = 1;
            Assert.IsTrue(World.RiftLevelOpen(none, 10), "either boss of the level");
            Assert.IsFalse(World.RiftLevelOpen(none, 15));
        }

        [Test]
        public void TheKindsAreTheLevelsBandAndNoBigBodies()
        {
            foreach (var (level, _) in World.RiftLevels)
            {
                var kinds = World.RiftDefenseKinds(Monsters.Shipped.Monsters, level);
                Assert.GreaterOrEqual(kinds.Count, 3, $"level {level}");
                Assert.IsTrue(kinds.All(k => k.Band <= DamageBands.BandOfLevel(level)), $"level {level}");
            }
            Assert.Less(World.RiftDefensePower(10, 1), World.RiftDefensePower(15, 1));
            Assert.Less(World.RiftDefensePower(50, 1), World.RiftDefensePower(50, 10));
        }

        [Test]
        public void ShardsAtAPortalOpenARunInThePocket()
        {
            var world = Portal(out var player, shards: 0);
            Assert.IsFalse(world.OpenRiftDefense(player.Id, 50, 1), "no shards");
            Assert.IsFalse(world.OpenRiftDefense(player.Id, 10, 1), "a level not open");
            player.Inventory.AddMaterial(Key);
            Assert.IsTrue(world.OpenRiftDefense(player.Id, 50, 4), "an old key is five shards");
            Assert.AreEqual(0, player.Inventory.CountOf(Key));
            Assert.AreEqual(5 - World.RiftCost(4), player.Inventory.CountOf(Shard));
            Assert.IsFalse(world.OpenRiftDefense(player.Id, 50, 1), "one run at a portal");

            Run(world, World.EnterSeconds + 0.2f);
            var run = world.RiftRuns.Single();
            Assert.IsTrue(world.InPocket(player.Position));
            Assert.AreSame(run, world.RiftAt(player.Position));
            Assert.AreEqual(RiftPhase.Prep, run.Phase);
            Assert.AreEqual(0, run.Joined[player.Id]);
            Assert.GreaterOrEqual(run.Dungeon.Layout.RiftMouths.Count, World.RiftMouthsFor(World.MaxRiftStage), "mouths enough for any stage");
            Assert.IsTrue(run.Dungeon.Gate.Rift);
            Assert.IsTrue(world.Enemies.Count == 0, "nothing comes before the challenge");
            Run(world, 10);
            Assert.AreEqual(RiftPhase.Prep, run.Phase, "it waits for the challenge");
        }

        [Test]
        public void TheChallengeWaitsForEveryoneReady()
        {
            var world = Portal(out var player);
            var other = world.AddPlayer("b", Gear.Wearing("iron_sword"));
            other.Position = player.Position;
            Assert.IsTrue(world.OpenRiftDefense(player.Id, 50, 1));
            Assert.IsTrue(world.EnterRiftDefense(other.Id), "the second goes in by the same portal");
            Run(world, World.EnterSeconds + 0.2f);
            var run = world.RiftRuns.Single();
            Assert.AreEqual(2, run.Joined.Count);
            Assert.IsFalse(world.RiftChallenge(player.Id), "the other is not ready");
            Assert.IsTrue(world.RiftReady(other.Id, true));
            Assert.IsTrue(world.RiftChallenge(player.Id));
            Assert.AreEqual(2, run.Party);
            Assert.AreEqual(World.TowerHealthFor(50, 2, run.Stage), run.TowerMax, 0.01f);
            Run(world, World.RiftStartSeconds + 0.2f);
            Assert.AreEqual(1, run.Wave);
            Assert.AreEqual(World.RiftWaveCount(1, RiftStageSheet.Current.Of(1), 2, run.Affix), run.Monsters.Count);
            Assert.IsTrue(run.Monsters.All(m => m.Rift == World.RiftMonster && world.RiftAt(m.Position) == run));
        }

        [Test]
        public void TenWavesBeatenGiveTheChestAndTheStage()
        {
            var world = Portal(out var player);
            var run = Challenged(world, player, stage: 2);
            int bagBefore = player.Inventory.Items.Count(i => i != null);
            int experience = player.Experience;
            Run(world, World.RiftStartSeconds + 0.2f);
            for (int wave = 1; wave <= World.RiftWaves; wave++)
            {
                Assert.AreEqual(wave, run.Wave);
                Assert.AreEqual(RiftPhase.Wave, run.Phase);
                if (wave == World.RiftWaves) Assert.IsTrue(run.Monsters.Any(m => m.Rift == World.RiftGuardian), "the guardian");
                KillWave(world, run);
                if (wave < World.RiftWaves) Run(world, World.RiftBetweenSeconds + 0.2f);
            }
            Assert.AreEqual(RiftPhase.Won, run.Phase);
            Assert.AreEqual(2, player.Records[(RecordKind.Rift, World.RiftStageRecord)]);
            Assert.AreEqual(1, player.Records[(RecordKind.Rift, World.RiftClearsRecord)]);
            Assert.Greater(player.Inventory.Items.Count(i => i != null), bagBefore, "the chest's gear in the bag");
            Assert.Greater(player.Experience, experience);
            // One calling item of the level's band (BE5, World.BossCall), two only from stage 6.
            Assert.AreEqual(1, player.Inventory.CountOf(world.Loot.FindMaterial(World.CallBandFor(run.Level))), "a calling item");
            // Marks for the cores (Docs/CraftingCombos.md 5.3).
            Assert.AreEqual(World.RiftMarks, player.Inventory.CountOf(world.Loot.FindMaterial(Combining.Mark)), "elites' marks");
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Rift && e.Amount == World.RiftCleared));

            // Back at the portal when the end's time is up, the slot back to rock.
            Run(world, World.RiftEndSeconds + 0.5f);
            Assert.IsFalse(world.InPocket(player.Position));
            Assert.IsEmpty(world.RiftRuns);
        }

        // D7: the swarm brings a fifth more a wave in a rift (not the field's half), and a tough guardian is tougher by
        // ToughShare once, not twice (Docs/RiftDefense.md 12절 D7).
        [Test]
        public void TheSwarmAndTheToughGuardianWeighOnce()
        {
            var row = RiftStageSheet.Current.Of(7);
            Assert.Less(World.RiftSwarmShare, World.SwarmShare);
            Assert.AreEqual(Math.Max(1, (int)MathF.Round(9 * row.Count * World.RiftSwarmShare)), World.RiftWaveCount(1, row, 1, RiftAffix.Swarm));

            float Guardian(RiftAffix affix)
            {
                var world = Portal(out var player);
                world.RiftAffixNext = affix;
                var run = Challenged(world, player, 50, 7);
                Assert.AreEqual(affix, run.Affix);
                Run(world, World.RiftStartSeconds + 0.2f);
                for (int wave = 1; wave < World.RiftWaves; wave++)
                {
                    KillWave(world, run);
                    Run(world, World.RiftBetweenSeconds + 0.2f);
                }
                return run.Monsters.Where(m => m.Rift == World.RiftGuardian).Max(m => m.MaxHealth);
            }
            Assert.AreEqual(World.ToughShare, Guardian(RiftAffix.Tough) / Guardian(RiftAffix.Swift), 1e-3f);
        }

        [Test]
        public void ATowerBrokenLosesTheRunWithAFailShare()
        {
            var world = Portal(out var player);
            var run = Challenged(world, player);
            Run(world, World.RiftStartSeconds + 0.2f);
            KillWave(world, run);
            Run(world, World.RiftBetweenSeconds + 0.2f);
            run.TowerHealth = 0;
            world.Step();
            Assert.AreEqual(RiftPhase.Lost, run.Phase);
            Assert.IsEmpty(run.Monsters);
            Assert.IsFalse(player.Records.ContainsKey((RecordKind.Rift, World.RiftStageRecord)));
            Assert.IsTrue(World.CallBands.All(c => player.Inventory.CountOf(world.Loot.FindMaterial(c)) == 0), "no calling item for a lost run");
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Rift && e.Amount == World.RiftFailed));
        }

        [Test]
        public void TheWavesGoForTheTower()
        {
            var world = Portal(out var player);
            var run = Challenged(world, player);
            Run(world, World.RiftStartSeconds + 0.2f);
            float before = run.Monsters.Average(m => Vec2.Distance(m.Position, run.Tower));
            Run(world, 4);
            Assert.Less(run.Monsters.Where(m => !m.IsDead).Average(m => Vec2.Distance(m.Position, run.Tower)), before);
        }

        [Test]
        public void ALateOneGetsTheWavesTheyWereThereFor()
        {
            var world = Portal(out var player);
            var run = Challenged(world, player);
            Run(world, World.RiftStartSeconds + 0.2f);
            for (int wave = 1; wave <= 3; wave++)
            {
                KillWave(world, run);
                Run(world, World.RiftBetweenSeconds + 0.2f);
            }
            var late = world.AddPlayer("late", Gear.Wearing("iron_sword"));
            late.Position = TileMap.Center(40, 20);
            Assert.IsTrue(world.EnterRiftDefense(late.Id));
            Run(world, World.EnterSeconds + 0.2f);
            Assert.AreEqual(3, run.Joined[late.Id]);
            Assert.AreEqual(1, run.Party, "the tower stays as it was challenged");
        }
    
        // D2 (Docs/RiftDefense.md 6절): what is put down in a run.
        static readonly MaterialDefinition Stone = Gear.Data.FindMaterial("stone");
        static readonly MaterialDefinition TurretItem = Gear.Data.FindMaterial("turret");

        // The run's open floor tiles that may take something, with a floor below to stand on, nearest the tower first.
        static List<(int X, int Y)> Spots(World world, RiftRun run) =>
            run.Dungeon.Layout.Rooms
                .SelectMany(r => Enumerable.Range(r.Left, r.W).SelectMany(x => Enumerable.Range(r.Bottom, r.H).Select(y => (X: x, Y: y))))
                .Distinct()
                .Where(t => world.Map[t.X, t.Y] == TileType.Floor && world.Map[t.X, t.Y - 1] == TileType.Floor
                    && World.RiftPlaceable(run.Dungeon.Layout, t.X, t.Y))
                .OrderBy(t => Vec2.Distance(TileMap.Center(t.X, t.Y), run.Tower))
                .ToList();

        // Stands the player below (x, y), facing it, and puts the material there.
        static bool PutAt(World world, Player player, MaterialDefinition material, int x, int y)
        {
            player.Position = TileMap.Center(x, y - 1);
            player.Facing = new Vec2(0, 1);
            player.Inventory.AddMaterial(material);
            return world.PlaceTile(player.Id, material) && world.Map[x, y] == material.Places;
        }

        static void Swing(World world, Player player, int x, int y, float seconds)
        {
            player.Position = TileMap.Center(x, y - 1);
            player.Facing = new Vec2(0, 1);
            for (int i = World.Ticks(seconds); i > 0; i--)
            {
                player.Attacking = true;
                world.Step();
            }
            player.Attacking = false;
        }

        static RiftRun Opened(World world, Player player, int level = 50)
        {
            Assert.IsTrue(world.OpenRiftDefense(player.Id, level, 1));
            Run(world, World.EnterSeconds + 0.2f);
            return world.RiftRuns.Single();
        }

        // A placed thing lasts the same number of the stage's blows at any stage, as the tower does (D6).
        [Test]
        public void APlacedThingLastsTheStagesBlows()
        {
            var low = Portal(out var a, shards: 10);
            var lowRun = Challenged(low, a, 50, 1);
            var high = Portal(out var b, shards: 10);
            var highRun = Challenged(high, b, 50, 10);
            Assert.AreEqual(lowRun.Blow * RiftStageSheet.Current.Of(10).Damage / RiftStageSheet.Current.Of(1).Damage, highRun.Blow, 1e-3f);
            Assert.AreEqual(highRun.TowerMax / lowRun.TowerMax, highRun.Blow / lowRun.Blow, 1e-3f, "machines and the tower alike");
        }

        [Test]
        public void ThingsGoOnARunsFloorButNotByTheTowerOrTheMouths()
        {
            var world = Portal(out var player);
            var run = Opened(world, player);
            var layout = run.Dungeon.Layout;
            var (tx, ty) = layout.RiftTower.Value;
            Assert.IsFalse(World.RiftPlaceable(layout, tx - 1, ty), "beside the tower");
            Assert.IsFalse(World.RiftPlaceable(layout, tx + 3, ty), "two from the tower's square");
            foreach (var (mx, my) in layout.RiftMouths) Assert.IsFalse(World.RiftPlaceable(layout, mx + 3, my), "by a mouth");

            var spot = Spots(world, run).First();
            Assert.IsTrue(PutAt(world, player, Stone, spot.X, spot.Y));
            Assert.IsTrue(world.RiftPlaced(spot.X, spot.Y));
            Assert.AreEqual(1, run.PlacedCount);
            // A bed is not put down in a rift.
            var bed = Gear.Data.Materials.First(m => m.Places == TileType.Bed);
            var other = Spots(world, run).First(t => Vec2.Distance(TileMap.Center(t.X, t.Y), TileMap.Center(spot.X, spot.Y)) > 3);
            Assert.IsFalse(PutAt(world, player, bed, other.X, other.Y));
            // A turret is a machine there like anywhere, and lasts the level's blows.
            var turretSpot = Spots(world, run).First(t => Vec2.Distance(TileMap.Center(t.X, t.Y), TileMap.Center(spot.X, spot.Y)) > 3);
            Assert.IsTrue(PutAt(world, player, TurretItem, turretSpot.X, turretSpot.Y));
            Assert.IsNotNull(world.MachineAt(turretSpot.X, turretSpot.Y));
            Assert.Greater(run.Blow, 1);
            Assert.AreEqual(World.RiftHits(TileType.Turret) * run.Blow, world.RiftHealthOf(run, TileType.Turret), 1e-3f);
            Assert.Greater(world.RiftHealthOf(run, TileType.IronWall), world.RiftHealthOf(run, TileType.Wall));
        }

        [Test]
        public void ThePocketOutsideARunTakesNothing()
        {
            var world = Portal(out var player);
            var run = Opened(world, player);
            var spot = Spots(world, run).First();
            run.Phase = RiftPhase.Won;
            Assert.IsFalse(PutAt(world, player, Stone, spot.X, spot.Y), "not once the run is over");
        }

        [Test]
        public void APickaxeTakesThingsBackOnlyBeforeTheChallenge()
        {
            var world = Portal(out var player);
            var run = Opened(world, player);
            var digger = world.AddPlayer("digger", Gear.Wearing("iron_pickaxe"));
            digger.Position = player.Position;
            var spots = Spots(world, run);
            var first = spots[0];
            var second = spots.First(t => System.Math.Abs(t.X - first.X) > 2);
            Assert.IsTrue(PutAt(world, player, Stone, first.X, first.Y));
            Assert.IsTrue(PutAt(world, player, Stone, second.X, second.Y));
            player.Position = TileMap.Center(spots.Last().X, spots.Last().Y);
            Swing(world, digger, first.X, first.Y, 6);
            Assert.AreEqual(TileType.Floor, world.Map[first.X, first.Y]);
            Assert.AreEqual(1, digger.Inventory.CountOf(Stone), "taken back as it was");
            Assert.AreEqual(1, run.PlacedCount);
            Assert.IsFalse(world.ChangedTiles().Any(c => c.X == first.X && c.Y == first.Y), "nothing left of it for a new map");

            Assert.IsTrue(world.RiftReady(digger.Id, true));
            Assert.IsTrue(world.RiftChallenge(player.Id));
            Assert.IsTrue(world.RiftLocked(second.X, second.Y));
            Swing(world, digger, second.X, second.Y, 6);
            Assert.AreEqual(TileType.Wall, world.Map[second.X, second.Y], "not after the challenge");
        }

        [Test]
        public void WhatWasPutDownGoesWithTheRun()
        {
            var world = Portal(out var player);
            var run = Opened(world, player);
            var spots = Spots(world, run);
            var wall = spots[0];
            var turret = spots.First(t => System.Math.Abs(t.X - wall.X) > 2 || System.Math.Abs(t.Y - wall.Y) > 2);
            Assert.IsTrue(PutAt(world, player, Stone, wall.X, wall.Y));
            Assert.IsTrue(PutAt(world, player, TurretItem, turret.X, turret.Y));
            Assert.IsTrue(world.RiftChallenge(player.Id));
            run.TowerHealth = 0;
            Run(world, 1);
            Assert.AreEqual(RiftPhase.Lost, run.Phase);
            Assert.AreEqual(TileType.Floor, world.Map[wall.X, wall.Y]);
            Assert.AreEqual(TileType.Floor, world.Map[turret.X, turret.Y]);
            Assert.IsNull(world.MachineAt(turret.X, turret.Y));
            Assert.AreEqual(0, run.PlacedCount);
            Assert.IsFalse(world.ChangedTiles().Any(c => world.Map.InPocket(c.Y)), "nothing of the run kept for a save or a join");
        }

        [Test]
        public void ShutInTheWavesBreakTheCheapestWall()
        {
            var world = Portal(out var player);
            var run = Opened(world, player);
            var (tx, ty) = run.Dungeon.Layout.RiftTower.Value;
            // A ring of stone three out from the tower's square, iron on its left half: no way in but through it.
            int keep = World.RiftTowerKeep + 1;
            var ring = new List<(int X, int Y)>();
            for (int x = tx - keep; x <= tx + 1 + keep; x++)
                for (int y = ty - keep; y <= ty + 1 + keep; y++)
                    if ((x == tx - keep || x == tx + 1 + keep || y == ty - keep || y == ty + 1 + keep) && world.Map[x, y] == TileType.Floor)
                        ring.Add((x, y));
            var iron = Gear.Data.FindMaterial("iron_wall");
            foreach (var (x, y) in ring)
            {
                var material = x < tx ? iron : Stone;
                player.Inventory.AddMaterial(material);
                // Stood inside the ring, facing out, so the tile ahead is the ring's.
                // A corner from outside, straight on.
                bool corner = (x == tx - keep || x == tx + 1 + keep) && (y == ty - keep || y == ty + 1 + keep);
                var inside = new Vec2(System.Math.Clamp(x, tx - keep + 1, tx + keep) + 0.5f, System.Math.Clamp(y, ty - keep + 1, ty + keep) + 0.5f);
                var facing = corner ? new Vec2(0, y < ty ? 1 : -1) : (TileMap.Center(x, y) - inside).Normalized;
                player.Position = TileMap.Center(x, y) - facing;
                player.Facing = facing;
                world.PlaceTile(player.Id, material);
            }
            Assume.That(ring.All(t => world.Map[t.X, t.Y] != TileType.Floor), "the ring closed: " + string.Join(" ", ring.Where(t => world.Map[t.X, t.Y] == TileType.Floor).Select(t => $"{t.X - tx},{t.Y - ty}:{World.RiftPlaceable(run.Dungeon.Layout, t.X, t.Y)}")));
            int placed = run.PlacedCount;
            player.Position = TileMap.Center(tx - 1, ty);
            Assert.IsTrue(world.RiftChallenge(player.Id));
            Run(world, World.RiftStartSeconds + 40);
            var broken = ring.Where(t => world.Map[t.X, t.Y] == TileType.Floor).ToList();
            Assert.IsNotEmpty(broken, "a way broken through");
            Assert.Less(run.PlacedCount, placed);
            Assert.IsTrue(broken.All(t => t.X >= tx), "through stone, not iron");
        }

        [Test]
        public void TheWavesStrikeATurretBesideTheirWay()
        {
            var world = Portal(out var player);
            var run = Opened(world, player);
            var mouth = run.Dungeon.Layout.RiftMouths[0];
            // On the straight way from a mouth to the tower, out of the mouth's keep.
            var spot = Spots(world, run)
                .OrderBy(t => Vec2.Distance(TileMap.Center(t.X, t.Y), TileMap.Center(mouth.X, mouth.Y)))
                .First();
            Assert.IsTrue(PutAt(world, player, TurretItem, spot.X, spot.Y));
            Assert.IsTrue(world.RiftChallenge(player.Id));
            var events = new List<SimEvent>();
            for (int i = World.Ticks(World.RiftStartSeconds + 30); i > 0 && world.Map[spot.X, spot.Y] == TileType.Turret; i--)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            Assert.IsTrue(world.Map[spot.X, spot.Y] != TileType.Turret || world.DamageOn(spot.X, spot.Y) > 0, "struck");
        }

        // D3 (6절): the doc's pick is to build before the challenge and between waves, not while a wave is on.
        [Test]
        public void ThingsGoDownBetweenWavesButNotInOne()
        {
            var world = Portal(out var player);
            var run = Opened(world, player);
            var spots = Spots(world, run);
            Assert.IsTrue(world.RiftChallenge(player.Id));
            Run(world, World.RiftStartSeconds + 2);
            Assert.AreEqual(RiftPhase.Wave, run.Phase);
            Assert.IsFalse(PutAt(world, player, Stone, spots[0].X, spots[0].Y), "not in a wave");
            KillWave(world, run);
            Run(world, 1);
            Assert.AreEqual(RiftPhase.Between, run.Phase);
            Assert.IsTrue(PutAt(world, player, Stone, spots[0].X, spots[0].Y), "between waves");
            Assert.IsTrue(world.RiftLocked(spots[0].X, spots[0].Y), "and kept after the challenge");
        }

        // D8 (Docs/RiftDefense.md 12절): before the challenge as much goes down as the bags hold; after it the party has the
        // stage's puts for each player, one taken by each thing put down between waves, and none past them.
        [Test]
        public void AfterTheChallengeThePartyHasOnlyTheStagesPuts()
        {
            var world = Portal(out var player);
            var run = Opened(world, player);
            var spots = Spots(world, run);
            for (int i = 0; i < 3; i++) Assert.IsTrue(PutAt(world, player, Stone, spots[i].X, spots[i].Y), $"getting ready {i}");
            Assert.IsTrue(world.RiftChallenge(player.Id));
            Assert.AreEqual(RiftStageSheet.Current.Of(run.Stage).Rebuilds * run.Party, run.PutsLeft, "the stage's puts, the three before not counted");
            Assert.Greater(run.PutsLeft, 0);
            run.PutsLeft = 2;
            Assert.AreEqual(RiftPhase.Between, run.Phase);
            Assert.IsTrue(PutAt(world, player, Stone, spots[3].X, spots[3].Y));
            Assert.AreEqual(1, run.PutsLeft);
            Assert.IsTrue(PutAt(world, player, Stone, spots[4].X, spots[4].Y));
            Assert.AreEqual(0, run.PutsLeft);
            Assert.IsFalse(PutAt(world, player, Stone, spots[5].X, spots[5].Y), "none past the puts");
            Assert.AreEqual(1, player.Inventory.CountOf(Stone), "and the stone stays in the bag");
            Assert.IsFalse(World.RiftPutsOpen(RiftPhase.Between, 0));
            Assert.IsTrue(World.RiftPutsOpen(RiftPhase.Prep, 0));
            Assert.IsFalse(World.RiftPutsOpen(RiftPhase.Wave, 5));
        }

        // Every stage gives at least a turret ring's worth again, and none a bagful (D7: 350 machines held stage 10).
        [Test]
        public void EveryStageHoldsSomePutsButNotABagful()
        {
            for (int stage = 1; stage <= World.MaxRiftStage; stage++)
                Assert.GreaterOrEqual(RiftStageSheet.Default.Of(stage).Rebuilds, 10, $"stage {stage}: at least a turret ring again");
            Assert.Less(RiftStageSheet.Default.Of(10).Rebuilds, 60, "a bag of machines does not hold the tenth stage");
        }

        // A run's island that came out a tile otherwise on a joiner's device is taken from the host (2026-12-28,
        // Docs/CrossPlay.md), and one that came out the same is not asked for.
        [Test]
        public void AJoinerWhoseIslandCameOutOtherwiseTakesTheHosts()
        {
            var host = new WorldHost(3, Monsters.Shipped, Gear.Data, new HostConfig { MapSize = 512, MapVersion = WorldGenerator.RoomVersion }, new WorldConfig { EnemyTarget = 0 },
                Bosses.Shipped, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped);
            var alice = new WorldClient("key-a", "앨리스", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = Tales.Shipped };
            var world = host.World;
            world.MonstersHold = true;
            // What the host says of the slot's print is turned over on its way, as if the tiles had come out otherwise.
            bool off = false;
            ulong line = 1;
            void Pass(float seconds)
            {
                for (int i = World.Ticks(seconds); i >= 0; i--)
                {
                    host.Tick();
                    foreach (var message in host.TakeOutgoing())
                    {
                        if (message.Connection != line) continue;
                        var data = message.Data;
                        if (off && Protocol.TypeOf(data) == MessageType.Dungeons)
                            data = new DungeonsMessage(DungeonsMessage.Decode(data).Dungeons.Select(d => new DungeonStatus(d.Slot, d.Gate, d.Serial, d.Seed, d.State, d.Level,
                                d.Definition, d.Flags, d.Cleared, d.Used, d.Started, d.ClearSeconds, d.Deaths, d.Print ^ 1)).ToList()).Encode();
                        alice.Receive(data);
                    }
                    alice.AdvanceRenderClock(World.TickSeconds);
                }
            }
            host.Receive(1, alice.JoinMessage());
            Pass(0.2f);
            var a = world.FindPlayer(alice.PlayerId);
            int px = TileMap.Cell(a.Position.X), py = TileMap.Cell(a.Position.Y) + 1;
            world.Map[px, py] = TileType.RiftAltar;
            void Open()
            {
                a.Inventory.AddMaterial(Shard, 1);
                Assert.IsTrue(world.OpenRiftDefense(a.Id, 50, 1));
                Pass(World.EnterSeconds + 0.3f);
            }
            Open();
            int slot = world.RiftRuns.Single().Dungeon.Slot;
            DungeonInstance In(System.Collections.Generic.IEnumerable<DungeonInstance> all) => all.Single(d => d.Slot == slot);
            Assert.AreNotEqual(0, In(alice.Dungeons).MapPrint);
            Assert.AreEqual(In(world.Dungeons).MapPrint, In(alice.Dungeons).MapPrint, "laid the same from the seed");
            Assert.IsNull(alice.TakeMapRequest(), "so nothing is asked for");

            // Another player, to whom it is told otherwise.
            alice = new WorldClient("key-b", "밥", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = Tales.Shipped };
            off = true;
            line = 2;
            host.Receive(line, alice.JoinMessage());
            Pass(0.3f);
            var (left, bottom, w, h) = DungeonPocket.Box(alice.Map, slot);
            int cx = left + w / 2, cy = bottom + h / 2;
            alice.Map[cx, cy] = alice.Map[cx, cy] == TileType.RiftAltar ? TileType.Floor : TileType.RiftAltar;
            Assert.AreNotEqual(MapPrint.OfSlot(world.Map, slot), MapPrint.OfSlot(alice.Map, slot));
            byte[] ask = null, next;
            while ((next = alice.TakeMapRequest()) != null)
                if (MapRequestMessage.Decode(next).Slot == slot) ask = next;
            Assert.IsNotNull(ask, "asks for the host's");
            alice.TakeRebuiltSlots();
            host.Receive(line, ask);
            Pass(0.1f);
            Assert.AreEqual(1, alice.SlotsFromHost);
            Assert.AreEqual(MapPrint.OfSlot(world.Map, slot), MapPrint.OfSlot(alice.Map, slot));
            CollectionAssert.Contains(alice.TakeRebuiltSlots(), slot, "and the screen draws it again");
        }

        // Over the wire (D5): a player who comes in late sees what was put down before, and a run's waves are told only
        // to those inside it, not to a player out in the world.
        [Test]
        public void ALateComerSeesWhatWasPutDownAndOnlyThoseInsideHearTheWaves()
        {
            var host = new WorldHost(3, Monsters.Shipped, Gear.Data, new HostConfig { MapSize = 512, MapVersion = WorldGenerator.RoomVersion }, new WorldConfig { EnemyTarget = 0 },
                Bosses.Shipped, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped);
            var alice = new WorldClient("key-a", "앨리스", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = Tales.Shipped };
            var bob = new WorldClient("key-b", "밥", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = Tales.Shipped };
            var carol = new WorldClient("key-c", "캐럴", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = Tales.Shipped };
            var joined = new List<WorldClient>();
            void Pass(float seconds)
            {
                for (int i = World.Ticks(seconds); i >= 0; i--)
                {
                    host.Tick();
                    foreach (var message in host.TakeOutgoing())
                        if (message.Connection >= 1 && (int)message.Connection <= joined.Count) joined[(int)message.Connection - 1].Receive(message.Data);
                    foreach (var client in joined) client.AdvanceRenderClock(World.TickSeconds);
                }
            }
            var world = host.World;
            world.MonstersHold = true;
            joined.Add(alice);
            host.Receive(1, alice.JoinMessage());
            joined.Add(carol);
            host.Receive(2, carol.JoinMessage());
            Pass(0.2f);
            var a = world.FindPlayer(alice.PlayerId);
            // A portal beside where Alice stands (a village's guide stone would do the same).
            int px = TileMap.Cell(a.Position.X), py = TileMap.Cell(a.Position.Y) + 1;
            world.Map[px, py] = TileType.RiftAltar;
            a.Inventory.AddMaterial(Shard, 1);
            Assert.IsNotNull(world.RiftPortalNear(a.Position), "a portal");
            Assert.IsTrue(world.OpenRiftDefense(a.Id, 50, 1));
            Pass(World.EnterSeconds + 0.3f);
            var run = world.RiftRuns.Single();
            var spot = Spots(world, run).First();
            Assert.IsTrue(PutAt(world, a, Stone, spot.X, spot.Y));
            a.Corrections++;
            Pass(0.3f);
            Assert.AreEqual(TileType.Wall, alice.Map[spot.X, spot.Y], "the opener sees it");

            // Bob joins now and goes in through the same portal: the stone is there for him too.
            joined.Add(bob);
            host.Receive(3, bob.JoinMessage());
            Pass(0.2f);
            var b = world.FindPlayer(bob.PlayerId);
            b.Position = TileMap.Center(px, py - 1);
            b.Corrections++;
            Assert.IsTrue(world.EnterRiftDefense(b.Id));
            Pass(World.EnterSeconds + 0.3f);
            Assert.IsNotNull(bob.DungeonHere, "Bob is in the run's slot");
            Assert.AreEqual(TileType.Wall, bob.Map[spot.X, spot.Y], "the late comer sees what was put down before him");

            // The first wave: told to Alice and Bob inside, not to Carol out in the world.
            foreach (var client in joined) client.TakeEvents();
            Assert.IsTrue(world.RiftReady(b.Id, true));
            Assert.IsTrue(world.RiftChallenge(a.Id));
            Pass(World.RiftStartSeconds + 0.5f);
            bool HeardWave(WorldClient client) => client.TakeEvents().Any(e => e.Type == SimEventType.Rift && e.Amount == World.RiftWaveEvent + 1);
            Assert.IsTrue(HeardWave(alice), "Alice hears the first wave");
            Assert.IsTrue(HeardWave(bob), "and Bob");
            Assert.IsFalse(HeardWave(carol), "Carol, outside, does not");
        }
}
}
