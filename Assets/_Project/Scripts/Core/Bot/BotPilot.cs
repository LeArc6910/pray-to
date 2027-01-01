using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game.Core
{
    // What a playtest bot is heading for (BotPilot), as the web playtest writes it ("nav <target>", Docs/Playtest.md).
    public enum BotAim
    {
        // The nearest plain rock, to dig for stone (and mining experience).
        Wall,
        // The nearest tile of a type that is dug (an ore vein), through rock in the way.
        Tile,
        // Beside the nearest tile of a type (a workbench, water, the merchant's stall), facing it.
        Beside,
        // The nearest monster (of a kind, with an id) not much above the player's level.
        Monster,
        // Into a boss's arena: the first tile inside its ring.
        Boss,
        // At a boss, to fight it.
        BossFight,
        // The nearest edge of what has been seen.
        Explore,
        // The nearest drop on the floor that is the player's.
        Loot,
        // One tile.
        At,
    }

    public sealed class BotTarget
    {
        public BotAim Aim { get; private set; }
        public TileType Tile { get; private set; }
        public string Id { get; private set; }
        public int X { get; private set; }
        public int Y { get; private set; }
        // With Beside: only tiles in this biome (the water a fish lives in).
        public Biome? Biome { get; private set; }

        public static BotTarget Wall => new BotTarget { Aim = BotAim.Wall };
        public static BotTarget Explore => new BotTarget { Aim = BotAim.Explore };
        public static BotTarget Loot => new BotTarget { Aim = BotAim.Loot };
        // What lies near, and failing that the drops of this material however far (a boss's core the bot was driven
        // away from before it picked it up).
        public static BotTarget LootOf(string material) => new BotTarget { Aim = BotAim.Loot, Id = material };
        public static BotTarget Dig(TileType tile) => new BotTarget { Aim = BotAim.Tile, Tile = tile };
        public static BotTarget Beside(TileType tile, Biome? biome = null) => new BotTarget { Aim = BotAim.Beside, Tile = tile, Biome = biome };
        public static BotTarget Monster(string id = null) => new BotTarget { Aim = BotAim.Monster, Id = id };
        public static BotTarget Boss(string id) => new BotTarget { Aim = BotAim.Boss, Id = id };
        public static BotTarget Fight(string id) => new BotTarget { Aim = BotAim.BossFight, Id = id };
        public static BotTarget At(int x, int y) => new BotTarget { Aim = BotAim.At, X = x, Y = y };

        // "wall", "tile CopperOre", "near Workbench", "monster [id]", "boss cave_warden", "fight cave_warden", "explore",
        // "loot", "at x y".
        public static BotTarget Parse(IReadOnlyList<string> words)
        {
            string Word(int i) => i < words.Count ? words[i] : throw new ArgumentException("nav: what to go to? " + string.Join(" ", words));
            TileType Type(int i) => (TileType)Enum.Parse(typeof(TileType), Word(i), ignoreCase: true);
            switch (Word(0))
            {
                case "wall": return Wall;
                case "tile": return Dig(Type(1));
                case "near": return Beside(Type(1), words.Count > 2 ? (Biome)Enum.Parse(typeof(Biome), words[2], ignoreCase: true) : (Biome?)null);
                case "monster": return Monster(words.Count > 1 ? words[1] : null);
                case "boss": return Boss(Word(1));
                case "fight": return Fight(Word(1));
                case "explore": return Explore;
                case "loot": return words.Count > 1 ? LootOf(words[1]) : Loot;
                case "at": return At(int.Parse(Word(1), CultureInfo.InvariantCulture), int.Parse(Word(2), CultureInfo.InvariantCulture));
            }
            throw new ArgumentException("nav: unknown target " + words[0]);
        }

        public override string ToString() => Aim switch
        {
            BotAim.Wall => "wall",
            BotAim.Tile => "tile " + Tile,
            BotAim.Beside => "near " + Tile + (Biome is Biome b ? " " + b : ""),
            BotAim.Monster => Id == null ? "monster" : "monster " + Id,
            BotAim.Boss => "boss " + Id,
            BotAim.BossFight => "fight " + Id,
            BotAim.Explore => "explore",
            BotAim.Loot => Id == null ? "loot" : "loot " + Id,
            _ => $"at {X} {Y}",
        };
    }

    public enum BotDo
    {
        // Walk toward Direction.
        Move,
        // Swing the pickaxe at Tile (Direction points at it, along one axis).
        Dig,
        // Swing the weapon toward Direction: a monster or the boss is in reach.
        Fight,
        // There: Tile (if any) is what was gone to; Direction faces it.
        Arrived,
        // Nothing to do this moment (fallen, waiting for the world).
        Wait,
        // It cannot be reached, or the bot gave up on it (Why says which).
        NoWay,
    }

    // One decision of the pilot. Direction is a world offset from the player (tiles, y north).
    public sealed class BotIntent
    {
        public BotDo Do { get; set; }
        public Vec2 Direction { get; set; }
        public (int X, int Y)? Tile { get; set; }
        public (int X, int Y)? Goal { get; set; }
        public int Steps { get; set; }
        public bool Stalled { get; set; }
        // Fighting: where to step meanwhile (round a guard's front, Flank), zero to stand.
        public Vec2 Step { get; set; }
        public string Why { get; set; } = "";

        public override string ToString() =>
            $"{Do}{(Tile is (int x, int y) ? $" {x},{y}" : "")}{(Goal is (int gx, int gy) ? $" → {gx},{gy} ({Steps})" : "")}{(Why.Length > 0 ? " " + Why : "")}";
    }

    // Takes a playtest bot to what it heads for, the same way on the host's Core in a sim (FirstHourBot), in the editor
    // and on the web demo (Client/PlaytestBot.cs): by the Core's state, not the screen (Docs/Research2026-11.md, 시험 봇은
    // 화면이 아니라 상태와 길찾기로). Each call looks round (BotMemory), then: out of a warning on the floor first, a
    // monster within reach is fought, else the next tile of the cheapest way there (BotNav), digging what is in the way.
    // When nothing has counted as progress for StallTicks (nothing new seen, gained, met, and no nearer the goal), the
    // goal tile is given up for a while and the bot goes back to the tile where it last got on (Go-Explore); at the
    // GiveUp-th time on one target it says NoWay and writes a stuck report (BotMemory.Stuck).
    public sealed class BotPilot
    {
        // How far the bot looks for monsters and veins: a screen and a half (the minimap marks veins 16 tiles out).
        public const float Sense = 28;
        public const int Replan = 15;

        readonly World _world;
        readonly Player _player;
        readonly List<string> _recent = new List<string>();
        string _targetKey;
        string _lastLine;
        long _targetProgressTick;
        int _bestSteps = int.MaxValue;
        int _pathRest;
        int _stallsHere;
        long _backUntil;
        long _planTick = long.MinValue;
        int _foeId;
        // The monster being walked to, and how far past Sense it is still kept.
        int _huntId;
        const float HuntKeep = 8;
        // The lowest health the foe fought has been seen at: only a new low counts as getting on, so one that goes
        // under the ground and mends (a sand worm) is let be once it has mended past the bot's blows for StallTicks.
        float _foeLowest;
        // Hurt badly among monsters (Retreats): going away from them to rest, and the way out.
        bool _retreating;
        long _retreatPlanTick = long.MinValue / 2;
        List<(int X, int Y)> _retreatPath = new List<(int, int)>();
        // Monsters given up on (they took no harm), till a tick.
        readonly Dictionary<int, long> _ignored = new Dictionary<int, long>();

        public BotPilot(World world, Player player, BotMemory memory)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _player = player ?? throw new ArgumentNullException(nameof(player));
            Memory = memory ?? throw new ArgumentNullException(nameof(memory));
            Nav = new BotNav(world);
        }

        public BotMemory Memory { get; }
        public BotNav Nav { get; }
        public int StallTicks { get; set; } = 20 * World.TicksPerSecond;
        public int GiveUp { get; set; } = 3;
        // What the bot is on, for the stuck report (the guide's goal, say).
        public string Goal { get; set; } = "";
        // Whether the bot gets away from the monsters round it when its health runs low, and rests until it is mostly
        // back (as a person does), instead of swinging on until it falls. Off unless asked (FirstHourBot turns it on).
        public bool Retreats { get; set; }
        // Below this share of its health with a monster within RetreatNear tiles it goes; at RetreatUntil it comes back.
        public const float RetreatBelow = 0.35f;
        public const float RetreatUntil = 0.75f;
        public const float RetreatNear = 6;
        // It goes to where every monster that is after it is at least this far (tiles), and rests there.
        public const float RetreatClear = 12;
        // How many tiles the search for a way out looks at, at most.
        const int RetreatSearch = 4000;
        public List<(int X, int Y)> Path { get; private set; } = new List<(int, int)>();
        // The tile of the drop the last "loot" went for.
        public (int X, int Y)? LastLoot { get; private set; }
        // The last twenty things the bot set out to do, with when.
        public IReadOnlyList<string> Recent => _recent;

        (int X, int Y) Here => (TileMap.Cell(_player.Position.X), TileMap.Cell(_player.Position.Y));

        public BotIntent Next(BotTarget target)
        {
            Memory.Observe();
            var intent = Decide(target);
            // Not back into a warning it has just stepped out of (2026-11-21, monsters' marks: a slime's landing): it
            // holds at the edge, striking what is in reach, until the mark has landed.
            if (intent.Do == BotDo.Move && intent.Direction.LengthSquared > 1e-6f && !Danger(_player.Position)
                && Danger(_player.Position + intent.Direction.Normalized * 0.5f))
            {
                intent = FoeInReach(target) is (int _, Vec2 foe, float _)
                    ? new BotIntent { Do = BotDo.Fight, Direction = foe - _player.Position, Why = "예고 밖에서 싸움" }
                    : new BotIntent { Do = BotDo.Wait, Why = "예고가 끝나기를 기다림" };
            }
            string line = $"{Clock(_world.Tick - Memory.StartTick)} {target} {intent}";
            string key = $"{target} {intent.Do} {intent.Goal}";
            if (key != _lastLine)
            {
                _lastLine = key;
                _recent.Add(line);
                if (_recent.Count > 20) _recent.RemoveAt(0);
            }
            return intent;
        }

        public static string Clock(long ticks)
        {
            long seconds = ticks / World.TicksPerSecond;
            return $"{seconds / 60}:{seconds % 60:00}";
        }

        BotIntent Decide(BotTarget target)
        {
            if (_player.IsDead) return new BotIntent { Do = BotDo.Wait, Why = "쓰러짐" };
            Nav.Fit(_player);
            Nav.Avoid = (x, y) => Memory.IsBlocked(x, y);
            string key = target.ToString();
            if (key != _targetKey)
            {
                _targetKey = key;
                _targetProgressTick = _world.Tick;
                _bestSteps = int.MaxValue;
                _stallsHere = 0;
                _backUntil = 0;
                Path = new List<(int, int)>();
                _planTick = long.MinValue;
            }

            var danger = WayOutOfDanger(target);
            if (danger is Vec2 away) return new BotIntent { Do = BotDo.Move, Direction = away, Why = "예고를 피함" };
            if (Retreats && Retreat(target) is BotIntent retreat) return retreat;

            // Getting nowhere: give the goal up for a while and go back to where the bot last got on.
            long since = _world.Tick - Math.Max(Memory.LastProgressTick, _targetProgressTick);
            bool stalled = false;
            if (since > StallTicks)
            {
                stalled = true;
                Memory.Stalls++;
                _stallsHere++;
                _targetProgressTick = _world.Tick;
                _bestSteps = int.MaxValue;
                // With many to choose from (rock, veins, monsters, the edge of the seen) that one is given up; going to
                // one place, the next step of the way is, so another way is tried.
                bool many = target.Aim == BotAim.Wall || target.Aim == BotAim.Tile || target.Aim == BotAim.Monster
                    || target.Aim == BotAim.Explore || target.Aim == BotAim.Loot;
                if (Path.Count > 0 && (many || Path.Count > 1)) Memory.Block(many ? Path[Path.Count - 1] : Path[0], 120 * World.TicksPerSecond);
                if (_stallsHere >= GiveUp)
                {
                    _stallsHere = 0;
                    Report(target, $"{StallTicks / World.TicksPerSecond}초씩 {GiveUp}번 진척 없음");
                    return new BotIntent { Do = BotDo.NoWay, Stalled = true, Why = "막힘" };
                }
                _backUntil = _world.Tick + 6 * World.TicksPerSecond;
                Path = new List<(int, int)>();
                _planTick = long.MinValue;
            }
            // A monster within reach is fought; as long as its health goes down that is getting on. One that takes no
            // harm (2026-11-11: the sim's bot swung at a slime past a corner of rock for half an hour) is let be.
            if (!stalled && FoeInReach(target) is (int id, Vec2 at, float health))
            {
                if (id != _foeId || health < _foeLowest - 0.01f)
                {
                    _targetProgressTick = _world.Tick;
                    _foeLowest = health;
                }
                _foeId = id;
                // A guard's front turns most of a blow: round to its side while striking, not into a warning.
                var foe = _world.Enemies.FirstOrDefault(e => e.Id == id);
                var round = foe != null ? Flank(foe, _player.Position) : Vec2.Zero;
                if (round.LengthSquared > 0 && Danger(_player.Position + round * 0.5f)) round = Vec2.Zero;
                return new BotIntent { Do = BotDo.Fight, Direction = at - _player.Position, Step = round, Why = round.LengthSquared > 0 ? "방패 옆으로" : "곁의 적" };
            }
            if (stalled && _foeId != 0)
            {
                _ignored[_foeId] = _world.Tick + 60 * World.TicksPerSecond;
                _foeId = 0;
            }

            if (_backUntil > _world.Tick && Memory.BestTile != Here)
            {
                var back = Nav.To(Here.X, Here.Y, Memory.BestTile.X, Memory.BestTile.Y);
                if (back != null && back.Count > 0)
                {
                    var step = Follow(back);
                    step.Stalled = stalled;
                    step.Why = "멈춤: 마지막으로 진척한 칸으로";
                    return step;
                }
            }

            if (Path.Count > 0 && Path[0] == Here) Path.RemoveAt(0);
            bool adjacent = Path.Count > 0 && Math.Abs(Path[0].X - Here.X) + Math.Abs(Path[0].Y - Here.Y) == 1;
            int every = target.Aim == BotAim.Monster || target.Aim == BotAim.BossFight || target.Aim == BotAim.Loot ? Replan / 2 : Replan;
            if (Path.Count == 0 || !adjacent || _world.Tick - _planTick >= every || Nav.CostOf(Path[0].X, Path[0].Y) < 0)
            {
                var (found, why, arrived) = Plan(target);
                if (arrived != null) return arrived;
                if (found == null)
                {
                    Path = new List<(int, int)>();
                    return new BotIntent { Do = BotDo.NoWay, Stalled = stalled, Why = why };
                }
                Path = found;
                // A path along the rooms ends short of a far goal: what is left after it counts too (BotNav.Toward).
                _pathRest = Nav.LastRest;
                _planTick = _world.Tick;
            }
            if (Path.Count + _pathRest < _bestSteps)
            {
                _bestSteps = Path.Count + _pathRest;
                _targetProgressTick = _world.Tick;
            }
            var intent = Follow(Path);
            intent.Stalled = stalled;
            return intent;
        }

        // Hurt below RetreatBelow with a monster near (2026-11-24, the first hour on generator 3: a bot set its bed by
        // a sand cave's packs, fought every crowd that came to the last blow, got up by its bed and walked back into the
        // same crowd fifteen times): away along open floor to where none of the monsters after it is within
        // RetreatClear, then a rest until RetreatUntil. Not in a boss's fight, nor shut in a trap room. Null when it
        // fights on: health enough, or no way out (cornered, it fights).
        BotIntent Retreat(BotTarget target)
        {
            if (target.Aim == BotAim.BossFight || _world.TrapOf(_player) != null)
            {
                _retreating = false;
                return null;
            }
            float most = _player.Stats.MaxHealth;
            if (_retreating && _player.Health >= most * RetreatUntil) _retreating = false;
            var after = new List<Enemy>();
            bool near = false;
            foreach (var enemy in _world.Enemies)
            {
                if (enemy.IsDead) continue;
                float d = Vec2.Distance(enemy.Position, _player.Position);
                if (d <= RetreatNear) near = true;
                // The ones awake and about (or close by) are after it; a pack asleep further off is not.
                if (d <= RetreatNear || enemy.State != EnemyState.Idle && d <= RetreatClear) after.Add(enemy);
            }
            if (!_retreating)
            {
                if (_player.Health >= most * RetreatBelow || !near) return null;
                _retreating = true;
                _retreatPath = new List<(int, int)>();
                _retreatPlanTick = long.MinValue / 2;
                Memory.Retreats++;
            }
            // Resting is getting on: the stall clock waits.
            Memory.Busy();
            _targetProgressTick = _world.Tick;
            if (after.Count == 0) return new BotIntent { Do = BotDo.Wait, Why = "물러나 쉼" };
            if (_retreatPath.Count > 0 && _retreatPath[0] == Here) _retreatPath.RemoveAt(0);
            bool adjacent = _retreatPath.Count > 0 && Math.Abs(_retreatPath[0].X - Here.X) + Math.Abs(_retreatPath[0].Y - Here.Y) == 1;
            // Looked for again every few ticks (each look is a search round the bot), not each tick it finds none.
            if (_world.Tick - _retreatPlanTick >= Replan / 2 || _retreatPath.Count > 0 && !adjacent)
            {
                var (hx, hy) = Here;
                var avoid = Nav.Avoid;
                int budget = Nav.Budget;
                // Open floor only: no digging on the way out. Not far: a way out is near or there is none.
                Nav.Avoid = (x, y) => !Nav.Walkable(x, y) || Memory.IsBlocked(x, y);
                Nav.Budget = RetreatSearch;
                float clear = RetreatClear * RetreatClear;
                var path = Nav.Find(hx, hy, (x, y) =>
                {
                    var at = TileMap.Center(x, y);
                    foreach (var enemy in after)
                        if ((enemy.Position - at).LengthSquared < clear) return false;
                    return true;
                });
                Nav.Avoid = avoid;
                Nav.Budget = budget;
                _retreatPlanTick = _world.Tick;
                _retreatPath = path ?? new List<(int, int)>();
            }
            if (_retreatPath.Count == 0) return null;
            var step = Follow(_retreatPath);
            step.Why = "물러남";
            return step;
        }

        // The next step along a path: dig the next tile if it is rock, else walk at its middle. Beside a tile (the last
        // of a path that ends beside it) is arriving.
        BotIntent Follow(List<(int X, int Y)> path)
        {
            var goal = path[path.Count - 1];
            var next = path[0];
            var toward = TileMap.Center(next.X, next.Y) - _player.Position;
            if (!Nav.Walkable(next.X, next.Y) && Nav.Diggable(next.X, next.Y))
            {
                var axis = new Vec2(Math.Sign(next.X - Here.X), Math.Sign(next.Y - Here.Y));
                return new BotIntent { Do = BotDo.Dig, Direction = axis, Tile = next, Goal = goal, Steps = path.Count };
            }
            return new BotIntent { Do = BotDo.Move, Direction = toward, Goal = goal, Steps = path.Count };
        }

        // Finds the way for the target; or says it is there (arrived) or why there is none.
        (List<(int X, int Y)> Path, string Why, BotIntent Arrived) Plan(BotTarget target)
        {
            var (hx, hy) = Here;
            var map = _world.Map;
            switch (target.Aim)
            {
                case BotAim.Wall:
                {
                    var path = Nav.Find(hx, hy, (x, y) => map[x, y] == TileType.Wall && Nav.Diggable(x, y) && !Memory.IsBlocked(x, y));
                    return (path, path == null ? "캘 벽 없음" : "", null);
                }
                case BotAim.Tile:
                {
                    var path = Nav.Find(hx, hy, (x, y) => map[x, y] == target.Tile && !Memory.IsBlocked(x, y) && Near(x, y, Sense));
                    if (path == null) return Explore(target.Tile + " 없음: 탐험");
                    return (path, "", null);
                }
                case BotAim.Beside:
                {
                    bool In(int x, int y) => target.Biome == null || _world.Biomes[x, y] == target.Biome;
                    if (BesideOf(target.Tile) is (int bx, int by) && In(bx, by)) return (null, "", Arrive((bx, by)));
                    var path = Nav.Find(hx, hy, (x, y) => map[x, y] == target.Tile && In(x, y) && !Memory.IsBlocked(x, y), enter: false);
                    // Further than the search round (the merchant's stall from the far caves of a 512-tile world): the
                    // nearest such tile as the crow flies, by A* toward it.
                    // A far search that found no way is not made again at once (2026-11-21: on a map of rooms one such
                    // A* looks at a quarter of a million tiles, and the bot asked for it every tick for eight minutes).
                    if (path == null && !(_noFarWay.TryGetValue(target.Tile, out long until) && until > _world.Tick)
                        && NearestTile(target.Tile, In) is (int fx, int fy))
                    {
                        path = Nav.Toward(hx, hy, fx, fy, enter: false);
                        if (path == null)
                        {
                            // Not that one for a while: the next nearest is tried when the wait is over.
                            Memory.Block((fx, fy), 120 * World.TicksPerSecond);
                            _noFarWay[target.Tile] = _world.Tick + FarWayWait;
                        }
                    }
                    return (path, path == null ? target.Tile + "에 갈 길 없음" : "", null);
                }
                case BotAim.Monster:
                {
                    var foe = _world.Enemies
                        .Where(e => !e.IsDead && (target.Id == null || e.Definition.Id == target.Id)
                            && !(_ignored.TryGetValue(e.Id, out long until) && until > _world.Tick)
                            && e.Definition.Level <= _player.Level + 2
                            // The one already hunted is kept a little past the edge of sense (2026-11-24): the first steps
                            // of the way to a monster at that edge may lead away from it, and the bot then walked to and
                            // fro between hunting it and exploring (the first hour on a map with the biomes' props).
                            && Vec2.Distance(e.Position, _player.Position) <= (e.Id == _huntId ? Sense + HuntKeep : Sense)
                            && !Memory.IsBlocked(TileMap.Cell(e.Position.X), TileMap.Cell(e.Position.Y)))
                        .OrderBy(e => First(e) ? 0 : 1).ThenBy(e => Vec2.Distance(e.Position, _player.Position)).ThenBy(e => e.Id)
                        .FirstOrDefault();
                    _huntId = foe?.Id ?? 0;
                    if (foe == null) return Explore("몬스터 없음: 탐험");
                    int fx = TileMap.Cell(foe.Position.X), fy = TileMap.Cell(foe.Position.Y);
                    var path = Nav.Find(hx, hy, (x, y) => Math.Max(Math.Abs(x - fx), Math.Abs(y - fy)) <= 1,
                        heuristic: (x, y) => Math.Max(0, Math.Abs(x - fx) + Math.Abs(y - fy) - 2) * Nav.WalkTicks);
                    if (path == null)
                    {
                        Memory.Block((fx, fy), 30 * World.TicksPerSecond);
                        return (null, "몬스터에게 갈 길 없음", null);
                    }
                    if (path.Count == 0) path.Add((fx, fy));
                    return (path, "", null);
                }
                case BotAim.Boss:
                {
                    var boss = BossOf(target.Id);
                    if (boss == null) return (null, "보스 없음 " + target.Id, null);
                    float ring = boss.ArenaRadius + 1;
                    if (Vec2.Distance(_player.Position, boss.Home) <= ring + 1)
                        return (null, "", new BotIntent { Do = BotDo.Arrived, Direction = boss.Home - _player.Position, Why = "아레나" });
                    int bx = TileMap.Cell(boss.Home.X), by = TileMap.Cell(boss.Home.Y);
                    // Far on a map of rooms: room by room toward its middle (BotNav.Toward).
                    var path = Nav.Rooms != null && Math.Max(Math.Abs(bx - hx), Math.Abs(by - hy)) > Nav.FarTiles
                        ? Nav.Toward(hx, hy, bx, by)
                        : Nav.Find(hx, hy, (x, y) => Vec2.Distance(TileMap.Center(x, y), boss.Home) <= ring && Nav.Walkable(x, y),
                            heuristic: (x, y) => Math.Max(0, (int)(Math.Abs(x - bx) + Math.Abs(y - by) - ring - 1)) * Nav.WalkTicks);
                    return (path, path == null ? "아레나에 갈 길 없음" : "", null);
                }
                case BotAim.BossFight:
                {
                    var boss = BossOf(target.Id);
                    if (boss == null || boss.IsDead) return (null, "", new BotIntent { Do = BotDo.Arrived, Why = "보스 없음" });
                    int bx = TileMap.Cell(boss.Position.X), by = TileMap.Cell(boss.Position.Y);
                    var path = Nav.Find(hx, hy, (x, y) => Math.Max(Math.Abs(x - bx), Math.Abs(y - by)) <= 1,
                        heuristic: (x, y) => Math.Max(0, Math.Abs(x - bx) + Math.Abs(y - by) - 2) * Nav.WalkTicks);
                    if (path == null || path.Count == 0)
                        return (null, "", new BotIntent { Do = BotDo.Move, Direction = boss.Position - _player.Position, Why = "보스에게" });
                    return (path, "", null);
                }
                case BotAim.Explore:
                    return Explore("탐험할 곳 없음");
                case BotAim.Loot:
                {
                    var drop = _world.GroundLoot
                        .Where(l => l.For(_player.Id, _world.Tick) && Vec2.Distance(l.Position, _player.Position) <= 12
                            && !Memory.IsBlocked(TileMap.Cell(l.Position.X), TileMap.Cell(l.Position.Y)))
                        .OrderBy(l => Vec2.Distance(l.Position, _player.Position)).ThenBy(l => l.Id).FirstOrDefault();
                    // Nothing near: the named material's drop, however far. 2026-11-27, the first hour's seed 6: the
                    // bot felled the warden hurt, backed 33 tiles off from its brood to rest and then stood there with
                    // "nothing to pick up" till the goal was given up, the core lying on open floor.
                    if (drop == null && target.Id != null)
                    {
                        drop = _world.GroundLoot
                            .Where(l => l.Material?.Id == target.Id && l.For(_player.Id, _world.Tick)
                                && !Memory.IsBlocked(TileMap.Cell(l.Position.X), TileMap.Cell(l.Position.Y)))
                            .OrderBy(l => Vec2.Distance(l.Position, _player.Position)).ThenBy(l => l.Id).FirstOrDefault();
                    }
                    if (drop == null) return (null, "", new BotIntent { Do = BotDo.Arrived, Why = "주울 것 없음" });
                    LastLoot = (TileMap.Cell(drop.Position.X), TileMap.Cell(drop.Position.Y));
                    var path = Nav.To(hx, hy, TileMap.Cell(drop.Position.X), TileMap.Cell(drop.Position.Y));
                    if (path == null) return (null, "주울 것에 갈 길 없음", null);
                    if (path.Count == 0)
                        return (null, "", new BotIntent { Do = BotDo.Move, Direction = drop.Position - _player.Position, Why = "줍기" });
                    return (path, "", null);
                }
                default:
                {
                    if (hx == target.X && hy == target.Y) return (null, "", Arrive(null));
                    var path = Nav.Toward(hx, hy, target.X, target.Y);
                    return (path, path == null ? "길 없음" : "", null);
                }
            }
        }

        // The nearest edge of the seen, by the ticks it takes (Go-Explore: from where the bot is, on into the unknown).
        (List<(int X, int Y)> Path, string Why, BotIntent Arrived) Explore(string why)
        {
            var (hx, hy) = Here;
            var path = Nav.Find(hx, hy, (x, y) => (x != hx || y != hy) && Memory.IsFrontier(x, y) && !Memory.IsBlocked(x, y));
            return (path, path == null ? why + " (갈 곳 없음)" : why, null);
        }

        readonly Dictionary<TileType, long> _noFarWay = new Dictionary<TileType, long>();
        const int FarWayWait = 5 * World.TicksPerSecond;

        // The nearest tile of the type anywhere (not given up on), as the crow flies.
        (int X, int Y)? NearestTile(TileType type, Func<int, int, bool> also)
        {
            var map = _world.Map;
            var (hx, hy) = Here;
            (int, int)? best = null;
            long bestDistance = long.MaxValue;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map[x, y] != type || !also(x, y) || Memory.IsBlocked(x, y)) continue;
                    long d = (long)(x - hx) * (x - hx) + (long)(y - hy) * (y - hy);
                    if (d >= bestDistance) continue;
                    bestDistance = d;
                    best = (x, y);
                }
            }
            return best;
        }

        bool Near(int x, int y, float reach) => Vec2.Distance(TileMap.Center(x, y), _player.Position) <= reach;

        Boss BossOf(string id) => _world.Bosses.Where(b => id == null || b.Definition.Id == id)
            .OrderBy(b => Vec2.Distance(b.Home, _player.Position)).FirstOrDefault();

        // A tile of the type right beside the player (four ways), if any.
        (int X, int Y)? BesideOf(TileType type)
        {
            var (hx, hy) = Here;
            foreach (var (dx, dy) in BotNav.Ways)
            {
                if (_world.Map.InBounds(hx + dx, hy + dy) && _world.Map[hx + dx, hy + dy] == type && !Memory.IsBlocked(hx + dx, hy + dy)) return (hx + dx, hy + dy);
            }
            return null;
        }

        BotIntent Arrive((int X, int Y)? tile) => new BotIntent
        {
            Do = BotDo.Arrived,
            Tile = tile,
            Direction = tile is (int x, int y) ? new Vec2(x - Here.X, y - Here.Y) : default,
        };

        // A monster (or, fighting, the boss) close enough to swing at: its id, where it is and its health.
        (int Id, Vec2 At, float Health)? FoeInReach(BotTarget target)
        {
            if (target.Aim == BotAim.BossFight)
            {
                var boss = BossOf(target.Id);
                // Not the child the old king was (EB5): struck, it only heals.
                if (boss != null && !boss.IsDead && !_world.LouShown(boss) && Vec2.Distance(boss.Position, _player.Position) <= boss.Definition.Radius + World.PlayerRadius + World.MeleeReach * 0.9f
                    && _world.SwingClears(_player.Position, boss.Position))
                    return (-boss.Id, boss.Position, boss.Health);
            }
            Enemy nearest = null;
            float best = float.MaxValue;
            foreach (var enemy in _world.Enemies)
            {
                // One under the ground cannot be hit: swinging at its mound is not fighting it.
                if (enemy.IsDead || enemy.Away || _ignored.TryGetValue(enemy.Id, out long until) && until > _world.Tick) continue;
                float d = Vec2.Distance(enemy.Position, _player.Position);
                if (d > enemy.Definition.Radius + World.PlayerRadius + World.MeleeReach * 0.9f) continue;
                // Nor one behind rock: the swing stops at the wall, and the way round to it is walked or dug instead.
                if (!_world.SwingClears(_player.Position, enemy.Position)) continue;
                // One that mends or rouses the rest is struck before the nearest (support first).
                if (First(enemy)) d -= 100;
                if (d >= best) continue;
                best = d;
                nearest = enemy;
            }
            return nearest == null ? ((int, Vec2, float)?)null : (nearest.Id, nearest.Position, nearest.Health);
        }

        // Struck first, before the nearest: one that mends or rouses the others (Docs/MonsterPatterns.md 돕는 적, "먼저
        // 잡아라").
        public static bool First(Enemy enemy) => enemy.Definition.Role == MonsterRole.Support;

        // Of a monster that guards its front (MonsterTraitKind.Guard), with its guard up and whoever is at from inside
        // that front: the way round it, along a circle about it toward its nearer side and in or out to a swing's
        // reach, so a fighter keeps striking while it gets to the flank. Zero when there is nothing to go round
        // (Docs/MonsterPatterns.md 호수 게 "옆으로 돌아라", 마족 병사 "뒤로 돌아").
        // One that turns slowly (MonsterTraitKind.Turn) is circled on until the bot is well behind it: it keeps turning
        // after the bot, which runs round faster. Any other faces whoever it chases at once, so going round it is only
        // worth it while it winds up (its front held where it began) and then is also the way out of its blow.
        public static Vec2 Flank(Enemy enemy, Vec2 from)
        {
            var guard = enemy.Definition.Trait(MonsterTraitKind.Guard);
            if (guard == null || enemy.IsDead || enemy.State == EnemyState.Recover || enemy.State == EnemyState.Stagger) return Vec2.Zero;
            bool turns = enemy.Definition.Has(MonsterTraitKind.Turn);
            if (!turns && enemy.State != EnemyState.Windup) return Vec2.Zero;
            var toward = from - enemy.Position;
            if (toward.LengthSquared < 1e-6f || enemy.Facing.LengthSquared < 1e-6f) return Vec2.Zero;
            var outward = toward.Normalized;
            var facing = enemy.Facing.Normalized;
            float arc = turns ? 180 - FlankBehind : guard.Number(0, 120) * 0.5f + FlankMargin;
            if (Vec2.Dot(outward, facing) < MathF.Cos(arc * MathF.PI / 180f)) return Vec2.Zero;
            float cross = facing.X * outward.Y - facing.Y * outward.X;
            var side = cross >= 0 ? new Vec2(-outward.Y, outward.X) : new Vec2(outward.Y, -outward.X);
            // In or out toward a swing's reach of it (going round a circle by straight steps drifts outward).
            float keep = enemy.Definition.Radius + World.PlayerRadius + World.MeleeReach * 0.6f;
            return (side + outward * Math.Clamp(keep - toward.Length, -1, 1)).Normalized;
        }

        // How far past a guard's edge the bot goes round one that faces it at once, and how near straight behind one
        // that turns slowly it stops, in degrees.
        public const float FlankMargin = 20;
        public const float FlankBehind = 30;

        // A warning on the floor there (not a share marker, nor a cloud that only fills monsters or the mark of where a
        // monster will blink to), with a little to spare so the bot does not stop on its very edge.
        // A monster's cloud of spores, ice or sand only bites a little or slows: walked through to get at whoever
        // left it (2026-11-22: kept out by the clouds a rooted mushroom throws again and again, the bot never reached
        // it and gave a request up).
        // A boss's ground (R2): lava and cracks are kept out of, water and cooled rock are not; a blast that spares rock
        // is no danger on rock, nor one that spares the shaded behind a pillar (R2b); a boss's edge that bites is
        // (World.BadGround).
        // A boss's pull or push is walked against, not kept out of; a wall of water is a danger where it will still
        // cross outside its gap (R3: the way out of it is into the gap, or the middle closing walls leave).
        bool Danger(Vec2 at) => _world.Hazards.Any(h => h.Shape != HazardShape.Share && h.Shape != HazardShape.Web && h.Shape != HazardShape.Balm
            && h.Shape != HazardShape.Water && h.Shape != HazardShape.Rock && h.Shape != HazardShape.Pull && h.Shape != HazardShape.Push && h.Shape != HazardShape.Belt
            && !Mild(h) && !h.Safe && !(h.Damage == 0 && h.Mark == (byte)MonsterAttackShape.Blink + 1) && (h.Shape == HazardShape.Wave ? _world.WaveStrikes(h, at) : h.Shape == HazardShape.Sweep ? _world.SweepStrikes(h, at) : h.Contains(at, World.PlayerRadius + 0.1f))
            && !(h.Spares && _world.OnRock(h.Source, at)) && !(h.Shades && _world.Shaded(h.Source, h.Position, at)) && !_world.LampSpares(h, at) && !_world.TintSpares(h, at, _player) && !_world.CapSpares(h, at) && !(h.Sparing != 0 && h.Sparing == _player.Id))
            || _world.BadGround(at);

        // The way to well behind the nearest pillar from a blast that spares the shaded, while one is coming; there it
        // stands still (Vec2.Zero) until the blast is over. Null with no such blast. (2026-11-28: shaded at the very
        // edge of the shadow, the bot went back to the fight, stepped out, was knocked about by slimes and fell to
        // the blast twice in seed 6's first hour.)
        Vec2? ShadeFrom()
        {
            var blast = _world.Hazards.FirstOrDefault(h => h.Shades && h.Contains(_player.Position, 0));
            if (blast == null) return null;
            var spots = _world.Shelters(blast.Source).Where(p => Vec2.Distance(p.At, blast.Position) > 1e-3f)
                .Select(p => Behind(p.At, p.Radius, blast.Position)).ToList();
            if (spots.Count == 0) return null;
            var spot = spots.OrderBy(at => Vec2.Distance(at, _player.Position)).First();
            if (Vec2.Distance(spot, _player.Position) < 0.25f && _world.Shaded(blast.Source, blast.Position, _player.Position)) return Vec2.Zero;
            return spot - _player.Position;
        }

        // How far into a pillar's shadow past its edge the bot hides; just past the edge where that is rock.
        const float ShadeDepth = 0.9f;

        Vec2 Behind(Vec2 pillar, float radius, Vec2 blast)
        {
            var away = (pillar - blast).Normalized;
            var deep = pillar + away * (radius + World.PlayerRadius + ShadeDepth);
            return Nav.Walkable(TileMap.Cell(deep.X), TileMap.Cell(deep.Y)) ? deep : pillar + away * (radius + World.PlayerRadius + 0.2f);
        }

        // Standing in a warning on the floor (not a share marker): toward the nearest spot out of every one.
        // Fighting a boss, not a spot outside its ground while there is one inside (2026-11-21: stepping out of its
        // slimes' marks always the same way, the bot walked out of the arena and the boss went back to sleep).
        static bool Mild(Hazard h) => h.Mark != 0 && (h.Shape == HazardShape.Spore || h.Shape == HazardShape.Ice || h.Shape == HazardShape.Sand);

        Vec2? WayOutOfDanger(BotTarget target)
        {
            // A blast that spares the shaded (R2b, the warden's core overload): straight for the nearest pillar's shadow,
            // and still there.
            var boss = target.Aim == BotAim.BossFight ? BossOf(target.Id) : null;
            var shade = ShadeFrom();
            if (shade != null) return shade;
            // Strokes over the whole arena that leave one spot (EB2): straight to it, and still there; over a broken hall
            // (EB5) along its ground.
            // Beside the lantern while a shadow burns on it.
            if (_world.StandInLight(_player.Position) is Vec2 stand && Vec2.Distance(stand, _player.Position) < 3)
                return Vec2.Distance(stand, _player.Position) < 0.12f ? Vec2.Zero : stand - _player.Position;
            if (_world.EyeOfCuts() is Vec2 eye && boss != null && World.GroundGone(boss) && Vec2.Distance(eye, _player.Position) >= 0.4f)
            {
                var (hx, hy) = Here;
                var round = Nav.To(hx, hy, TileMap.Cell(eye.X), TileMap.Cell(eye.Y));
                if (round != null && round.Count > 0) return TileMap.Center(round[0].X, round[0].Y) - _player.Position;
            }
            if (_world.EyeOfCuts() is Vec2 eye2)
                return Vec2.Distance(eye2, _player.Position) < 0.4f ? Vec2.Zero : eye2 - _player.Position;
            // Under the apostle's judgment or its falling sky (EB10): a lit lamp of one's own, the open lane.
            if (_world.HavenFor(_player) is Vec2 haven)
                return Vec2.Distance(haven, _player.Position) < 0.25f ? Vec2.Zero : haven - _player.Position;
            if (!Danger(_player.Position)) return null;
            foreach (bool inside in new[] { true, false })
            {
                if (inside && boss == null) continue;
                // Marks thrown from afar (a wisp's icicles): of the ways out, the one that goes on along the bot's path,
                // so it closes on whoever throws them (2026-11-22: stepping out always the same way, a bot under three
                // wisps' icicles never reached them and fell sixty times). Up close the first way out, as before.
                var onward = Path.Count > 0 && ThrownFromAfar() ? TileMap.Center(Path[0].X, Path[0].Y) - _player.Position : Vec2.Zero;
                if (onward.LengthSquared > 1e-6f) onward = onward.Normalized;
                // From isle to isle over a bridge is further than across any mark on a plain floor (EB6).
                foreach (float reach in boss != null && World.GroundGone(boss) ? new[] { 1.5f, 2.5f, 3.5f, 5f, 7f, 9f, 12f } : new[] { 1.5f, 2.5f, 3.5f, 5f, 7f })
                {
                    Vec2? best = null;
                    float bestDot = float.NegativeInfinity;
                    for (int k = 0; k < 8; k++)
                    {
                        var step = new Vec2(MathF.Cos(k * MathF.PI / 4), MathF.Sin(k * MathF.PI / 4)) * reach;
                        var to = _player.Position + step;
                        if (inside && Vec2.Distance(to, boss.Home) > World.FloorRadius(boss)) continue;
                        if (!Nav.Walkable(TileMap.Cell(to.X), TileMap.Cell(to.Y)) || Danger(to)) continue;
                        float dot = Vec2.Dot(step, onward);
                        if (dot <= bestDot + 1e-4f) continue;
                        bestDot = dot;
                        best = step;
                    }
                    if (best != null) return best;
                }
            }
            return null;
        }

        // Whether every mark the bot stands in was laid by a monster well out of reach.
        bool ThrownFromAfar()
        {
            bool any = false;
            foreach (var hazard in _world.Hazards)
            {
                if (hazard.Shape == HazardShape.Share || hazard.Shape == HazardShape.Web || hazard.Shape == HazardShape.Balm || Mild(hazard)) continue;
                if (!hazard.Contains(_player.Position, World.PlayerRadius + 0.1f)) continue;
                var from = _world.Enemies.FirstOrDefault(e => e.Id == hazard.Source);
                if (from == null || Vec2.Distance(from.Position, _player.Position) < 3.5f) return false;
                any = true;
            }
            return any;
        }

        // Writes down where the bot gave up and why (BotMemory.Stuck).
        public void Report(BotTarget target, string why)
        {
            var (hx, hy) = Here;
            Memory.Stuck.Add(new BotStuck
            {
                Tick = _world.Tick - Memory.StartTick,
                Goal = Goal,
                Target = target?.ToString() ?? "-",
                At = (hx, hy),
                Why = why,
                Recent = _recent.ToList(),
                Map = Memory.MiniMap(hx, hy, path: Path),
            });
        }
    }
}
