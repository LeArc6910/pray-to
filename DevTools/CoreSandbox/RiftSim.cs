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
            ClassDefinition[] classes, bool dodge, int turrets = 0, bool kit = false, int maze = 0, int better = 0, int guard = 0)
        {
            Kit = kit;
            Better = better;
            Guard = guard;
            // Each player brings machines of their own: a kit for every two (D6).
            Crew = (Math.Max(1, players) + 1) / 2;
            Maze = maze;
            if (kit && turrets == 0) turrets = 8;
            if (!World.RiftLevels.Any(l => l.Level == level)) throw new ArgumentException($"레벨 {level}은 균열 레벨이 아니다: {string.Join(", ", World.RiftLevels.Select(l => l.Level))}");
            Console.WriteLine($"균열 방어 Lv {level}: seed = {seed}, 봇 {players}명, 장비 {string.Join(", ", gear)}, 클래스 {FightSim.ClassNames(classes)}, 피하기 {(dodge ? "켬" : "끔")}");
            if (kit) Console.WriteLine($"  기계 세트(단계 s){(Crew > 1 ? $" ×{Crew}(둘마다 한 벌)" : "")}: {TurretIds[World.RiftTier(level)]} {turrets}+2(s-1), 박격포 2+(s-1)/2, 번개 탑 2+(s-1)/3, 발전기 그 절반+1, 수리 기둥 1{(maze > 0 ? $", 미로 벽 {maze}" : "")}");
            if (better > 0) Console.WriteLine($"  좋은 장비 {better}단계(HitTable.WearingBetter: 1 사냥 세트, 2 + 정예 고유, 3 + 보스 장비), 무기는 --gear의 것");
            if (guard > 0) Console.WriteLine($"  지키기: 탑에서 {guard}칸 안의 몬스터만 상대하고, 없으면 탑 곁으로 돌아옴");
            Console.WriteLine("단계  막음   걸린 시간  물결   탑    사망  받은 피해  포탑 처치  접사");
            for (int stage = int.TryParse(Environment.GetEnvironmentVariable("RIFT_FROM"), out int from) ? Math.Max(1, from) : 1; stage <= Math.Min(maxStage, World.MaxRiftStage); stage++)
                RunStage(loot, monsters, tiles, level, stage, seed, players, gear, classes, dodge, turrets);
        }

        static void RunStage(LootData loot, MonsterData monsters, TileData tiles, int level, int stage, ulong seed, int players, string[] gear,
            ClassDefinition[] classes, bool dodge, int turrets)
        {
            var watch = new System.Diagnostics.Stopwatch();
            double worstTick = 0;
            long stepped = 0;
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
                var equipment = Better > 0 ? HitTable.WearingBetter(loot, DamageBands.BandOfLevel(level), Better) ?? new Equipment() : new Equipment();
                foreach (string id in gear)
                {
                    var itemBase = loot.FindBase(id);
                    if (Better > 0 && itemBase.Slot != ItemSlot.Weapon) continue;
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
            var mazeReport = Maze > 0 ? BuildMaze(world, loot, run, opener, Maze) : "";
            StageNow = stage;
            var turretSpots = Put(world, loot, run, opener, Kit ? KitTurrets(turrets, stage) : turrets);
            int placedAtStart = run.PlacedCount;
            foreach (var (player, _) in bots.Skip(1)) world.RiftReady(player.Id, true);
            if (!world.RiftChallenge(opener.Id)) throw new InvalidOperationException("The challenge did not start.");

            long xpBefore = opener.Experience;
            var toEnemies = new FlowField(world.Map);
            int deaths = 0, taken = 0, turretKills = 0, kills = 0;
            var lastHit = new Dictionary<int, int>();
            long ticks = World.Ticks(World.RiftStartSeconds + World.RiftWaves * (World.RiftWaveSeconds + World.RiftBetweenSeconds) + 300);
            long tick = 0;
            int lastWave = -1;
            for (; tick < ticks && !run.Over; tick++)
            {
                if (Environment.GetEnvironmentVariable("RIFT_TRACE") != null && run.Wave != lastWave)
                {
                    lastWave = run.Wave;
                    Console.WriteLine($"    t={tick / 20}s wave {run.Wave} phase {run.Phase} tower {run.TowerHealth:0}/{run.TowerMax:0} monsters {run.MonstersLeft} bots {string.Join(",", bots.Select(b => $"{b.Player.Health:0}@{Vec2.Distance(b.Player.Position, run.Tower):0}"))}");
                }
                if (tick % 100 == 50 && (turretSpots.Count > 0 || Kits.Count > 0)) Feed(world, loot, opener, turretSpots);
                if (tick % 10 == 0) toEnemies.Build(run.Monsters.Where(m => !m.IsDead).Select(e => e.Position), 64);
                foreach (var (player, skills) in bots)
                {
                    // A player down gets up at the entrance at once (the [일어나기] button) rather than lying there for
                    // DownSeconds: with everyone down that long the run is lost (D6).
                    if (player.IsDead) world.GetUp(player.Id);
                    if (Guard > 0 && !player.IsDead && !run.Monsters.Any(m => !m.IsDead && Vec2.Distance(m.Position, run.Tower) <= Guard))
                    {
                        // --guard: nothing near the tower, so back beside it rather than off after the far ones.
                        var home = Beside(world, run) - player.Position;
                        world.SetAttacking(player.Id, false);
                        if (home.Length > 1.5f) RollBot.Move(world, player, home.Normalized, home.Normalized, Vec2.Zero, false);
                    }
                    else FightSim.Drive(world, player, toEnemies, dodge, may: Guard > 0 ? m => Vec2.Distance(m.Position, run.Tower) <= Guard : null);
                    var nearest = run.Monsters.Where(m => !m.IsDead).OrderBy(e => Vec2.Distance(e.Position, player.Position)).FirstOrDefault();
                    skills.Use(world, nearest?.Position ?? player.Position, nearest != null && Vec2.Distance(nearest.Position, player.Position) < 8);
                }
                long before = watch.ElapsedTicks;
                watch.Start();
                world.Step();
                watch.Stop();
                worstTick = Math.Max(worstTick, (watch.ElapsedTicks - before) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
                stepped++;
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
            // Host tick (World.Step alone) and what an hour of this stage gives a player: its chest's gear for each run
            // won, with a minute for the gate, getting ready and walking back.
            var row = RiftStageSheet.Current.Of(stage);
            double perHour = won ? 3600 / (tick / (double)World.TicksPerSecond + 60) : 0;
            Console.WriteLine($"      틱 평균 {watch.Elapsed.TotalMilliseconds / Math.Max(1, stepped):0.00}ms 최대 {worstTick:0.0}ms, 시간당 장비 {row.Gear * perHour:0} (희귀 {row.Rare * perHour:0.0}, 영웅 {row.Epic * perHour:0.0}, 룬 {row.Runes * perHour:0}), 조각 {World.RiftCost(stage) * perHour:0.0}{mazeReport}{(Kit || Maze > 0 ? $", 놓은 포탑 {turretSpots.Count}·기계 {Kits.Count}, 처음 설치물 칸 {placedAtStart}" : "")}");
        }

        // An open tile next to the tower to stand on (the tower's own square is solid).
        static Vec2 Beside(World world, RiftRun run)
        {
            var tower = run.Dungeon.Layout.RiftTower.Value;
            for (int r = 2; r < 6; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                        if (!world.Map.IsSolid(tower.X + dx, tower.Y + dy)) return TileMap.Center(tower.X + dx, tower.Y + dy);
            return run.Tower;
        }

        // Tiles between things put down: a kit is packed (two), plain turrets a ring (four).
        static int Spacing => Kit ? 2 : 4;
        static bool Kit;
        static int Maze;
        // The kit grows with the stage, as a base's factory would feed a harder run: two more turrets a stage, a mortar each
        // second stage, a tesla tower (and a generator for each two) each third.
        static int KitTurrets(int turrets, int stage) => (turrets + 2 * (stage - 1)) * Crew;
        static int KitMortars(int stage) => (2 + (stage - 1) / 2) * Crew;
        static int KitTeslas(int stage) => (2 + (stage - 1) / 3) * Crew;
        static int Crew = 1;
        static int Better;
        // --guard R: bots fight only what is within R tiles of the tower, as players holding it (0: everything).
        static int Guard;
        static int KitGenerators(int stage) => (KitTeslas(stage) + 2) / 2;
        static int StageNow;
        static readonly string[] TurretIds = { "turret", "mithril_turret", "void_turret", "stardust_turret" };

        // Every open floor tile of the slot a thing may go on, nearest the tower first.
        static List<(int X, int Y)> Spots(World world, RiftRun run)
        {
            var layout = run.Dungeon.Layout;
            return layout.Rooms
                .SelectMany(r => Enumerable.Range(r.Left, r.W).SelectMany(x => Enumerable.Range(r.Bottom, r.H).Select(y => (X: x, Y: y))))
                .Distinct()
                .Where(t => world.Map[t.X, t.Y] == TileType.Floor && world.Map[t.X, t.Y - 1] == TileType.Floor && World.RiftPlaceable(layout, t.X, t.Y))
                .OrderBy(t => Vec2.Distance(TileMap.Center(t.X, t.Y), run.Tower))
                .ToList();
        }

        // Puts one thing from the bag on a spot, standing below it; loads it with what it takes.
        static bool PutOne(World world, LootData loot, Player opener, (int X, int Y) spot, string id, string load = null, int amount = 0)
        {
            var material = loot.FindMaterial(id);
            opener.Position = TileMap.Center(spot.X, spot.Y - 1);
            opener.Facing = new Vec2(0, 1);
            opener.Inventory.AddMaterial(material);
            if (!world.PlaceTile(opener.Id, material))
            {
                opener.Inventory.TakeMaterial(material);
                return false;
            }
            if (load != null)
            {
                opener.Inventory.AddMaterial(loot.FindMaterial(load), amount);
                world.LoadMachine(opener.Id, loot.FindMaterial(load), amount);
            }
            return true;
        }

        // Walking length from each mouth to the tower over open floor (placed walls block), or -1 where one is shut.
        static int[] MouthLengths(World world, RiftRun run)
        {
            var map = world.Map;
            var tower = run.Dungeon.Layout.RiftTower.Value;
            var far = new Dictionary<(int, int), int>();
            var queue = new Queue<(int X, int Y)>();
            for (int y = tower.Y - 1; y <= tower.Y + 2; y++)
                for (int x = tower.X - 1; x <= tower.X + 2; x++)
                    if (!map.IsSolid(x, y)) { far[(x, y)] = 0; queue.Enqueue((x, y)); }
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = x + dx, ny = y + dy;
                    if (!map.InBounds(nx, ny) || far.ContainsKey((nx, ny)) || map.BlocksMonsters(nx, ny)) continue;
                    far[(nx, ny)] = far[(x, y)] + 1;
                    queue.Enqueue((nx, ny));
                }
            }
            return run.Dungeon.Layout.RiftMouths.Select(m => far.TryGetValue(m, out int d) ? d : -1).ToArray();
        }

        // A maze bot (D5): stone walls, one at a time, each on the open tile that lengthens the mouths' walk the most
        // while every mouth still reaches the tower. Reports the straight walk and the maze's, to set RiftStepsPerHit by
        // (7절 위험: the waves should break through rather than walk more than twice the straight way).
        static string BuildMaze(World world, LootData loot, RiftRun run, Player opener, int walls)
        {
            var straight = MouthLengths(world, run);
            var candidates = Spots(world, run).Where(t => Vec2.Distance(TileMap.Center(t.X, t.Y), run.Tower) < 20).ToList();
            var wall = loot.FindMaterial("stone");
            int put = 0;
            for (; put < walls; put++)
            {
                (int X, int Y)? best = null;
                int bestSum = MouthLengths(world, run).Sum();
                foreach (var t in candidates)
                {
                    if (world.Map[t.X, t.Y] != TileType.Floor) continue;
                    var keep = world.Map[t.X, t.Y];
                    world.Map[t.X, t.Y] = TileType.Wall;
                    var lengths = MouthLengths(world, run);
                    world.Map[t.X, t.Y] = keep;
                    if (lengths.Any(l => l < 0)) continue;
                    if (lengths.Sum() > bestSum) { bestSum = lengths.Sum(); best = t; }
                }
                if (best == null || !PutOne(world, loot, opener, best.Value, wall.Id)) break;
            }
            opener.Position = Beside(world, run);
            var mazed = MouthLengths(world, run);
            return $", 미로 벽 {put}개 곧은 길 {string.Join("/", straight)} → 미로 {string.Join("/", mazed)}(벽 하나 부수는 값 {World.RiftStepsPerHit * World.RiftHits(TileType.Wall)}걸음)";
        }

        // The opener puts turrets down on the open floor nearest the tower, spread round it, each loaded with ammo (the
        // way a player gets ready before the challenge).
        static List<(int X, int Y)> Put(World world, LootData loot, RiftRun run, Player opener, int count)
        {
            if (count <= 0 && !Kit) return new List<(int X, int Y)>();
            var spots = Spots(world, run);
            var placed = new List<(int X, int Y)>();
            Kits.Clear();
            bool Free((int X, int Y) spot) => world.Map[spot.X, spot.Y] == TileType.Floor && world.Map[spot.X, spot.Y - 1] == TileType.Floor &&
                !placed.Concat(Kits.Select(k => k.Spot)).Any(p => Math.Abs(p.X - spot.X) + Math.Abs(p.Y - spot.Y) < Spacing);
            if (Kit)
            {
                // Generators beside the tower, the tesla towers and the repair pillar within their reach, the mortars
                // a little out (they do not shoot nearer than MortarMin).
                var generators = new List<(int X, int Y)>();
                foreach (var spot in spots.Where(Free).ToList())
                    if (generators.Count < KitGenerators(StageNow) && Free(spot) && PutOne(world, loot, opener, spot, "generator", "slime_gel", 50))
                    {
                        generators.Add(spot);
                        Kits.Add((spot, "slime_gel"));
                    }
                bool Powered((int X, int Y) t) => generators.Any(g => Math.Abs(g.X - t.X) + Math.Abs(g.Y - t.Y) <= World.PowerReach - 1);
                int teslas = 0, pillars = 0, mortars = 0;
                foreach (var spot in spots.Where(Powered).ToList())
                {
                    if (pillars >= 1 && teslas >= KitTeslas(StageNow)) break;
                    if (!Free(spot)) continue;
                    if (pillars < 1 && PutOne(world, loot, opener, spot, "repair_pillar")) { pillars++; Kits.Add((spot, null)); }
                    else if (teslas < KitTeslas(StageNow) && PutOne(world, loot, opener, spot, "tesla_tower")) { teslas++; Kits.Add((spot, null)); }
                }
                foreach (var spot in spots.Where(t => Vec2.Distance(TileMap.Center(t.X, t.Y), run.Tower) >= 3).ToList())
                    if (mortars < KitMortars(StageNow) && Free(spot) && PutOne(world, loot, opener, spot, "mortar", World.Shell, 60))
                    {
                        mortars++;
                        Kits.Add((spot, World.Shell));
                    }
            }
            string turret = Kit ? TurretIds[World.RiftTier(run.Level)] : "turret";
            foreach (var spot in spots)
            {
                if (placed.Count >= count) break;
                // At least three tiles from the last, so the ring is not one clump.
                if (!Free(spot)) continue;
                if (PutOne(world, loot, opener, spot, turret, World.Ammo, 100)) placed.Add(spot);
            }
            opener.Position = Beside(world, run);
            return placed;
        }

        // The kit's machines other than turrets and what they burn or shoot (null: power only).
        static readonly List<((int X, int Y) Spot, string Load)> Kits = new List<((int X, int Y) Spot, string Load)>();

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
            foreach (var (spot, load) in Kits)
            {
                if (load == null) continue;
                opener.Position = TileMap.Center(spot.X, spot.Y - 1);
                opener.Facing = new Vec2(0, 1);
                opener.Inventory.AddMaterial(loot.FindMaterial(load), 10);
                world.LoadMachine(opener.Id, loot.FindMaterial(load), 10);
            }
            (opener.Position, opener.Facing) = (position, facing);
        }
    }
}
