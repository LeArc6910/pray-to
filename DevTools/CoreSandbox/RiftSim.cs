using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // A party of bots opens a rift defense (Docs/RiftDefense.md) of one level at a gate beside the spawn, stage after
    // stage, and fights its ten waves the way the fight bot does. Prints for each stage whether the tower held, how far
    // the waves got, the tower left, how often the bots died and how hard they were hit, to set the stages' numbers by (D3).
    static class RiftSim
    {
        public static void Run(LootData loot, MonsterData monsters, TileData tiles, int level, int maxStage, ulong seed, int players, string[] gear,
            ClassDefinition[] classes, bool dodge, int turrets = 0)
        {
            if (!World.RiftLevels.Any(l => l.Level == level)) throw new ArgumentException($"레벨 {level}은 균열 레벨이 아니다: {string.Join(", ", World.RiftLevels.Select(l => l.Level))}");
            Console.WriteLine($"균열 방어 Lv {level}: seed = {seed}, 봇 {players}명, 장비 {string.Join(", ", gear)}, 클래스 {FightSim.ClassNames(classes)}, 피하기 {(dodge ? "켬" : "끔")}");
            Console.WriteLine("단계  막음   걸린 시간  물결   탑    사망  받은 피해  포탑 처치  접사");
            for (int stage = 1; stage <= Math.Min(maxStage, World.MaxRiftStage); stage++)
                RunStage(loot, monsters, tiles, level, stage, seed, players, gear, classes, dodge, turrets);
        }

        static void RunStage(LootData loot, MonsterData monsters, TileData tiles, int level, int stage, ulong seed, int players, string[] gear,
            ClassDefinition[] classes, bool dodge, int turrets)
        {
            // A plain floor with the dungeons' pocket above it and a rift gate in it (the generated worlds of the sandbox
            // are too narrow for the pocket): the fight is all in the pocket.
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map[40, 21] = TileType.RiftAltar;
            map.AddPocket(DungeonPocket.Rows);
            var spawn = TileMap.Center(40, 20);
            var world = new World(map, spawn, monsters, seed + (ulong)stage, new WorldConfig { EnemyTarget = 0 }, loot, tiles);

            var random = new GameRandom(seed, 99);
            var generator = new LootGenerator(loot);
            var bots = new List<(Player Player, SkillBot Skills)>();
            for (int i = 0; i < players; i++)
            {
                var equipment = new Equipment();
                foreach (string id in gear)
                {
                    var itemBase = loot.FindBase(id);
                    equipment.Equip(generator.RollItem(itemBase, itemBase.Level, Rarity.Common, random));
                }
                var player = world.AddPlayer("bot" + (i + 1), equipment, classes);
                bots.Add((player, new SkillBot(player, loot)));
            }
            var opener = bots[0].Player;
            foreach (string boss in World.RiftLevels.First(l => l.Level == level).Bosses) opener.Records[(RecordKind.Boss, boss)] = 1;
            opener.Inventory.AddMaterial(loot.FindMaterial(World.RiftShard), World.RiftCost(stage));
            foreach (var (player, _) in bots) player.Position = spawn;
            if (!world.OpenRiftDefense(opener.Id, level, stage))
                throw new InvalidOperationException($"The rift did not open: portal {world.RiftPortalNear(opener.Position)}, dead {opener.IsDead}, open {World.RiftLevelOpen(opener.Records, level)}, pocket {DungeonPocket.SlotsOf(world.Map)}.");
            foreach (var (player, _) in bots.Skip(1)) world.EnterRiftDefense(player.Id);
            for (int i = World.Ticks(World.EnterSeconds + 0.5f); i > 0; i--) world.Step();
            var run = world.RiftRuns.Single();
            var turretSpots = Put(world, loot, run, opener, turrets);
            foreach (var (player, _) in bots.Skip(1)) world.RiftReady(player.Id, true);
            if (!world.RiftChallenge(opener.Id)) throw new InvalidOperationException("The challenge did not start.");

            long xpBefore = opener.Experience;
            var toEnemies = new FlowField(world.Map);
            int deaths = 0, taken = 0, turretKills = 0, kills = 0;
            var lastHit = new Dictionary<int, int>();
            long ticks = World.Ticks(World.RiftStartSeconds + World.RiftWaves * (World.RiftWaveSeconds + World.RiftBetweenSeconds) + 2);
            long tick = 0;
            int lastWave = -1;
            for (; tick < ticks && !run.Over; tick++)
            {
                if (Environment.GetEnvironmentVariable("RIFT_TRACE") != null && run.Wave != lastWave)
                {
                    lastWave = run.Wave;
                    Console.WriteLine($"    t={tick / 20}s wave {run.Wave} phase {run.Phase} tower {run.TowerHealth:0}/{run.TowerMax:0} monsters {run.MonstersLeft} bots {string.Join(",", bots.Select(b => $"{b.Player.Health:0}@{Vec2.Distance(b.Player.Position, run.Tower):0}"))}");
                }
                if (tick % 100 == 50 && turretSpots.Count > 0) Feed(world, loot, opener, turretSpots);
                if (tick % 10 == 0) toEnemies.Build(run.Monsters.Where(m => !m.IsDead).Select(e => e.Position), 64);
                foreach (var (player, skills) in bots)
                {
                    FightSim.Drive(world, player, toEnemies, dodge);
                    var nearest = run.Monsters.Where(m => !m.IsDead).OrderBy(e => Vec2.Distance(e.Position, player.Position)).FirstOrDefault();
                    skills.Use(world, nearest?.Position ?? player.Position, nearest != null && Vec2.Distance(nearest.Position, player.Position) < 8);
                }
                world.Step();
                foreach (var e in world.TakeEvents())
                {
                    foreach (var (_, skills) in bots) skills.Count(e);
                    if (e.Type == SimEventType.Hit && bots.Any(b => b.Player.Id == e.Target)) taken += e.Amount;
                    if (e.Type == SimEventType.Hit) lastHit[e.Target] = e.Source;
                    if (e.Type == SimEventType.Died && bots.Any(b => b.Player.Id == e.Source)) deaths++;
                    else if (e.Type == SimEventType.Died) { kills++; if (lastHit.GetValueOrDefault(e.Source, -1) == 0) turretKills++; }
                }
            }
            int levelNow = opener.Level;
            double xpLevels = (opener.Experience - xpBefore) / (double)Math.Max(1, Leveling.TotalFor(levelNow + 1) - Leveling.TotalFor(levelNow));
            bool won = run.Phase == RiftPhase.Won;
            int tower = run.TowerMax > 0 ? (int)(100 * run.TowerHealth / run.TowerMax) : 0;
            Console.WriteLine($"{stage,3}   {(won ? "예" : "아니오"),-4} {tick / (double)World.TicksPerSecond,7:0}초  {run.Wave,2}/{World.RiftWaves}  {tower,3}%  {deaths,4}  {taken,8}  포탑 {turretKills}/{kills}  경험치 {xpLevels * 100:0}%레벨  {World.AffixNames(run.Affix)}");
        }

        // The opener puts turrets down on the open floor nearest the tower, spread round it, each loaded with ammo (the
        // way a player gets ready before the challenge).
        static List<(int X, int Y)> Put(World world, LootData loot, RiftRun run, Player opener, int count)
        {
            if (count <= 0) return new List<(int X, int Y)>();
            var turret = loot.FindMaterial("turret");
            var ammo = loot.FindMaterial(World.Ammo);
            var layout = run.Dungeon.Layout;
            var spots = layout.Rooms
                .SelectMany(r => Enumerable.Range(r.Left, r.W).SelectMany(x => Enumerable.Range(r.Bottom, r.H).Select(y => (X: x, Y: y))))
                .Distinct()
                .Where(t => world.Map[t.X, t.Y] == TileType.Floor && world.Map[t.X, t.Y - 1] == TileType.Floor && World.RiftPlaceable(layout, t.X, t.Y))
                .OrderBy(t => Vec2.Distance(TileMap.Center(t.X, t.Y), run.Tower))
                .ToList();
            var placed = new List<(int X, int Y)>();
            foreach (var spot in spots)
            {
                if (placed.Count >= count) break;
                // At least three tiles from the last, so the ring is not one clump.
                if (placed.Any(p => Math.Abs(p.X - spot.X) + Math.Abs(p.Y - spot.Y) < 4)) continue;
                opener.Position = TileMap.Center(spot.X, spot.Y - 1);
                opener.Facing = new Vec2(0, 1);
                opener.Inventory.AddMaterial(turret);
                if (!world.PlaceTile(opener.Id, turret)) continue;
                opener.Inventory.AddMaterial(ammo, 100);
                world.LoadMachine(opener.Id, ammo, 100);
                placed.Add(spot);
            }
            opener.Position = run.Tower;
            return placed;
        }

        // A belt of ammo to each turret, as the factory would bring it: topped up from the bag every few seconds.
        static void Feed(World world, LootData loot, Player opener, List<(int X, int Y)> spots)
        {
            var ammo = loot.FindMaterial(World.Ammo);
            var (position, facing) = (opener.Position, opener.Facing);
            foreach (var spot in spots)
            {
                opener.Position = TileMap.Center(spot.X, spot.Y - 1);
                opener.Facing = new Vec2(0, 1);
                opener.Inventory.AddMaterial(ammo, 30);
                world.LoadMachine(opener.Id, ammo, 30);
            }
            (opener.Position, opener.Facing) = (position, facing);
        }
    }
}
