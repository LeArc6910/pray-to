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
            ClassDefinition[] classes, bool dodge)
        {
            if (!World.RiftLevels.Any(l => l.Level == level)) throw new ArgumentException($"레벨 {level}은 균열 레벨이 아니다: {string.Join(", ", World.RiftLevels.Select(l => l.Level))}");
            Console.WriteLine($"균열 방어 Lv {level}: seed = {seed}, 봇 {players}명, 장비 {string.Join(", ", gear)}, 클래스 {FightSim.ClassNames(classes)}, 피하기 {(dodge ? "켬" : "끔")}");
            Console.WriteLine("단계  막음   걸린 시간  물결   탑    사망  받은 피해  접사");
            for (int stage = 1; stage <= Math.Min(maxStage, World.MaxRiftStage); stage++)
                RunStage(loot, monsters, tiles, level, stage, seed, players, gear, classes, dodge);
        }

        static void RunStage(LootData loot, MonsterData monsters, TileData tiles, int level, int stage, ulong seed, int players, string[] gear,
            ClassDefinition[] classes, bool dodge)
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
            opener.Inventory.AddMaterial(loot.FindMaterial(World.RiftShard), World.RiftCost(stage));
            foreach (var (player, _) in bots) player.Position = spawn;
            if (!world.OpenRiftDefense(opener.Id, level, stage))
                throw new InvalidOperationException($"The rift did not open: portal {world.RiftPortalNear(opener.Position)}, dead {opener.IsDead}, open {World.RiftLevelOpen(opener.Records, level)}, pocket {DungeonPocket.SlotsOf(world.Map)}.");
            foreach (var (player, _) in bots.Skip(1)) world.EnterRiftDefense(player.Id);
            for (int i = World.Ticks(World.EnterSeconds + 0.5f); i > 0; i--) world.Step();
            var run = world.RiftRuns.Single();
            foreach (var (player, _) in bots.Skip(1)) world.RiftReady(player.Id, true);
            if (!world.RiftChallenge(opener.Id)) throw new InvalidOperationException("The challenge did not start.");

            var toEnemies = new FlowField(world.Map);
            int deaths = 0, taken = 0;
            long ticks = World.Ticks(World.RiftStartSeconds + World.RiftWaves * (World.RiftWaveSeconds + World.RiftBetweenSeconds) + 2);
            long tick = 0;
            for (; tick < ticks && !run.Over; tick++)
            {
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
                    if (e.Type == SimEventType.Died && bots.Any(b => b.Player.Id == e.Source)) deaths++;
                }
            }
            bool won = run.Phase == RiftPhase.Won;
            int tower = run.TowerMax > 0 ? (int)(100 * run.TowerHealth / run.TowerMax) : 0;
            Console.WriteLine($"{stage,3}   {(won ? "예" : "아니오"),-4} {tick / (double)World.TicksPerSecond,7:0}초  {run.Wave,2}/{World.RiftWaves}  {tower,3}%  {deaths,4}  {taken,8}   {World.AffixNames(run.Affix)}");
        }
    }
}
