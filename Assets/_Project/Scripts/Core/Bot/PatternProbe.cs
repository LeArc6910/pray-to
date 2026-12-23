using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What one attack of a boss is to someone who must live through it (Docs/BossRework.md 1). The attack is played out
    // on a player who stands still and cannot fall, and every half tile of the arena is asked, tick by tick, whether it
    // would strike someone standing there. From that: how much of the floor it takes, how many blows it has, and
    // whether one thoughtless answer (a step aside, one roll) is the whole of it. Used by `CoreSandbox --patterns` and
    // by the tests, which hold every remade boss to it: that a safe way through is there, and that it takes more than one move.
    // What is aimed at the player again and again follows the one who stands still here, so for those the way found is
    // the way round where it fell, no more (BossSim's bots play them for real).
    public sealed class PatternReport
    {
        public string Id, Name;
        public AttackShape Shape;
        public bool Strong;
        // Seconds from its beginning to its first blow, and to its last.
        public float Warning, Length;
        // Of the open floor: what is struck at any time, and the most at one time (within a tenth of a second).
        public float Covered, Peak;
        // Blows that land apart from each other (BeatSeconds at the least), and the shortest time between two.
        public int Beats;
        public float LeastGap;
        // Where the player stood is struck at all.
        public bool Aimed;
        // The straight way from where the player stood to the nearest ground never struck, in tiles (-1: there is none).
        public float Step;
        // One roll on the first blow, whichever way, and then standing still, is enough.
        public bool OneRoll;
        // The fewest rolls a walker who sees it all needs (0: it can be walked), -1 when even MostRolls do not do.
        public int Rolls;

        // What a player does without looking: a step aside, or one roll.
        public bool Thoughtless => Aimed && (Step >= 0 && Step <= PatternProbe.OneStep || OneRoll);
        public bool Survivable => Rolls >= 0;
    }

    public sealed class PatternProbe
    {
        public const float Cell = 0.5f, OneStep = 1.6f, BeatSeconds = 0.2f, MostSeconds = 22;
        public const int MostRolls = 4;
        // The way through is looked for a tenth of a second at a time.
        const int Stride = 3;

        readonly World _world;
        readonly Boss _boss;
        readonly Player _player;
        Vec2 _corner;
        int _wide, _high;
        bool[] _open;
        int _openCount;

        // The boss awake, the player in its arena; the world's own test ground (World.TestGround) keeps them alive.
        // One player before a boss just woken in its own arena or lair.
        public static PatternProbe Stage(LootData loot, MonsterData monsters, BossDefinition definition, ulong seed)
        {
            TileMap map;
            ArenaShape shape;
            Vec2 spawn;
            if (definition.Arena.Lair)
            {
                map = new TileMap(160, 24, TileType.Wall);
                map.AddPocket(DungeonPocket.Rows);
                DungeonLayout layout;
                (layout, shape) = LairGenerator.Lay(map, 0, seed, definition);
                spawn = layout.Entrance;
            }
            else
            {
                map = WorldGenerator.ArenaSample(definition.Arena.Kind, definition.Arena.Shape, seed, out shape);
                spawn = TileMap.Center(map.Width / 2, 2);
            }
            var world = new World(map, spawn, monsters, seed, new WorldConfig { EnemyTarget = 0 }, loot);
            var boss = world.PlaceBoss(definition, shape);
            world.ForceEchoes(definition);
            var player = world.AddPlayer("a", new Equipment());
            player.Position = boss.Home + new Vec2(0, -4);
            world.WakeNow(boss);
            return new PatternProbe(world, boss, player);
        }

        public PatternProbe(World world, Boss boss, Player player)
        {
            _world = world;
            _boss = boss;
            _player = player;
            world.TestGround = true;
            world.SetUndying(player.Id, true);
        }

        IEnumerable<Boss> Bodies => _boss.Twin == null ? new[] { _boss } : new[] { _boss, _boss.Twin };

        Vec2 At(int cell) => _corner + new Vec2(cell % _wide + 0.5f, cell / _wide + 0.5f) * Cell;

        int CellOf(Vec2 at)
        {
            int x = (int)MathF.Floor((at.X - _corner.X) / Cell), y = (int)MathF.Floor((at.Y - _corner.Y) / Cell);
            return x < 0 || y < 0 || x >= _wide || y >= _high ? -1 : y * _wide + x;
        }

        void Survey()
        {
            float reach = _boss.ArenaRadius + 2;
            _corner = _boss.Home - new Vec2(reach, reach);
            _wide = _high = (int)MathF.Ceiling(reach * 2 / Cell);
            _open = new bool[_wide * _high];
            _openCount = 0;
            for (int i = 0; i < _open.Length; i++)
            {
                var at = At(i);
                _open[i] = _boss.Arena.Holds(at, 0) && !Collision.Overlaps(_world.Map, at, World.PlayerRadius * 0.8f) && !_world.BadGround(at);
                if (_open[i]) _openCount++;
            }
        }

        // Nobody begins anything of its own accord, but for what the attack asked for goes on to do.
        void Hold(Boss actor, BossAttack attack)
        {
            foreach (var body in Bodies)
            {
                if (body.IsDead || body.State == BossState.Dormant || body.State == BossState.Enter || body.State == BossState.Roar || body.State == BossState.Interlude || body.State == BossState.Down) continue;
                bool acts = attack != null && (body == actor || attack.Joint) && body.Attack != null && body.Attack.Id == attack.Id;
                if (acts && body.State != BossState.Approach && (body.State != BossState.Recover || body.VolleysLeft > 0 || body.RepeatNext)) continue;
                body.State = BossState.Recover;
                body.StateTicks = 1000;
            }
        }

        void Step(Boss actor = null, BossAttack attack = null, Vec2? stand = null)
        {
            Hold(actor, attack);
            if (stand is Vec2 at) _player.Position = at;
            _player.Health = _player.Stats.MaxHealth;
            _world.Step();
        }

        bool Turns(BossAttack attack, Hazard h) => h.Shape != HazardShape.Sweep && h.Shape != HazardShape.Belt || _boss.Arena.Form != ArenaForm.Dial || attack.Shape == AttackShape.Sweep;

        bool Busy(Boss actor, BossAttack attack) => actor.State == BossState.Telegraph || actor.State == BossState.Charge || actor.State == BossState.Announce || actor.State == BossState.Scatter
            || actor.VolleysLeft > 0 || actor.RepeatNext || _world.StepsToCome(actor)
            || _world.Hazards.Any(h => !h.Lingers && h.Damage > 0 && Turns(attack, h) && Bodies.Any(b => b.Id == h.Source)) || _world.Projectiles.Any(p => !p.Friendly && !p.Stuck);

        // Brought to a phase as a fight brings it, and everything it had laid down gone.
        public void Ready(int phase)
        {
            for (int turn = 0; turn < 4; turn++)
            {
                for (int i = 0; i < World.Ticks(16) && (i < 5 || Bodies.Any(b => b.State == BossState.Enter || b.State == BossState.Roar || b.State == BossState.Interlude)); i++) Step(stand: Open(_boss.Home + new Vec2(0, -4)));
                if (_boss.Phase >= phase) break;
                float line = _boss.Definition.Thresholds[_boss.Phase - 1] / 100f;
                foreach (var body in Bodies.ToList()) _world.Hurt(body, (int)Math.Max(1, body.Health - body.MaxHealth * (line - 0.02f)));
            }
            Clear();
            Survey();
        }

        void Clear()
        {
            for (int i = 0; i < World.Ticks(14) && (i < World.Ticks(1.2f) || _world.Hazards.Any(h => h.Lingers && h.Damage > 0) || _world.Projectiles.Any(p => !p.Friendly)); i++) Step(stand: _player.Position);
        }

        Vec2 Open(Vec2 near)
        {
            for (int ring = 0; ring < 12; ring++)
                for (int i = 0; i < 8; i++)
                {
                    var at = near + Vec2.FromAngle(-MathF.PI / 2 + i * MathF.PI / 4) * ring * 0.5f;
                    if (_boss.Arena.Holds(at, -1) && !Collision.Overlaps(_world.Map, at, World.PlayerRadius) && Bodies.All(b => Vec2.Distance(b.Position, at) > b.Definition.Radius + 0.6f)) return at;
                }
            return near;
        }

        public PatternReport Measure(string id)
        {
            var actor = Bodies.First(b => b.Definition.Attacks.Any(a => a.Id == id));
            var attack = actor.Definition.Attacks.First(a => a.Id == id);
            var report = new PatternReport { Id = id, Name = attack.Name, Shape = attack.Shape, Strong = attack.Warning == AttackWarning.Strong, Rolls = 0, Step = 0, LeastGap = -1 };
            foreach (var body in Bodies) body.Position = body.Start;
            float reach = attack.Shape == AttackShape.Cone ? Math.Max(attack.Length, attack.Radius) * 0.7f : 5;
            reach = Math.Max(Math.Min(reach, 5), actor.Definition.Radius + 1.2f);
            var stand = Open(actor.Position + new Vec2(0, -reach));
            _player.Position = stand;
            for (int i = 0; i < World.Ticks(0.6f); i++) Step(stand: stand);
            if (!_world.ForceAttack(actor, id)) return null;

            var struck = new List<bool[]>();
            for (int tick = 0; tick < World.Ticks(MostSeconds) && (tick < 5 || Busy(actor, attack)); tick++)
            {
                struck.Add(Danger(actor, attack));
                Step(actor, attack, stand);
            }
            Read(report, struck, CellOf(stand), stand);
            Clear();
            return report;
        }

        // Every cell someone standing in would be struck in by the coming step.
        bool[] Danger(Boss actor, BossAttack attack)
        {
            var into = new bool[_open.Length];
            long next = _world.Tick + 1;
            foreach (var h in _world.Hazards)
            {
                if (h.Damage <= 0 || h.Safe || h.Shape == HazardShape.Web || !Turns(attack, h)) continue;
                bool walks = h.Shape == HazardShape.Sweep || h.Shape == HazardShape.Wave || h.Shape == HazardShape.Cord || h.Lingers;
                if (!walks && h.ResolveTick > next || h.Shape == HazardShape.Sweep && next < h.LiveTick) continue;
                for (int i = 0; i < into.Length; i++)
                    if (_open[i] && !into[i] && _world.StrikesAt(h, At(i))) into[i] = true;
            }
            foreach (var p in _world.Projectiles) if (!p.Friendly && !p.Stuck) Disc(into, p.Position, p.Radius + World.PlayerRadius);
            foreach (var body in Bodies)
                if (body.State == BossState.Charge && body.Attack != null) Disc(into, body.Position, (body.Attack.Shape == AttackShape.Pass ? body.Attack.Width / 2 : body.Definition.Radius) + World.PlayerRadius);
            return into;
        }

        void Disc(bool[] into, Vec2 at, float radius)
        {
            int x0 = (int)MathF.Floor((at.X - radius - _corner.X) / Cell), x1 = (int)MathF.Floor((at.X + radius - _corner.X) / Cell);
            int y0 = (int)MathF.Floor((at.Y - radius - _corner.Y) / Cell), y1 = (int)MathF.Floor((at.Y + radius - _corner.Y) / Cell);
            for (int y = Math.Max(0, y0); y <= Math.Min(_high - 1, y1); y++)
                for (int x = Math.Max(0, x0); x <= Math.Min(_wide - 1, x1); x++)
                    if (_open[y * _wide + x] && Vec2.Distance(At(y * _wide + x), at) <= radius) into[y * _wide + x] = true;
        }

        void Read(PatternReport report, List<bool[]> struck, int start, Vec2 stand)
        {
            var ever = new bool[_open.Length];
            int first = -1, last = -1, beat = -100;
            var before = new bool[_open.Length];
            for (int t = 0; t < struck.Count; t++)
            {
                int count = 0, fresh = 0;
                for (int i = 0; i < ever.Length; i++)
                {
                    bool now = struck[t][i] || t > 0 && struck[t - 1][i] || t > 1 && struck[t - 2][i];
                    if (now) count++;
                    if (struck[t][i])
                    {
                        ever[i] = true;
                        if (!before[i]) fresh++;
                    }
                }
                report.Peak = Math.Max(report.Peak, count / (float)_openCount);
                // A blow: ground newly struck, a good bit of it at once.
                if (fresh >= 3)
                {
                    if (first < 0) first = t;
                    last = t;
                    if (t - beat >= World.Ticks(BeatSeconds))
                    {
                        if (beat >= 0 && (report.LeastGap < 0 || (t - beat) * World.TickSeconds < report.LeastGap)) report.LeastGap = (t - beat) * World.TickSeconds;
                        report.Beats++;
                        beat = t;
                    }
                }
                before = struck[t];
            }
            report.Warning = Math.Max(0, first) * World.TickSeconds;
            report.Length = Math.Max(0, last) * World.TickSeconds;
            report.Covered = ever.Count(e => e) / (float)_openCount;
            if (start < 0) return;
            report.Aimed = ever[start];
            if (!report.Aimed) return;
            report.Step = -1;
            for (int i = 0; i < ever.Length; i++)
                if (_open[i] && !ever[i])
                {
                    float far = Vec2.Distance(At(i), stand);
                    if (report.Step < 0 || far < report.Step) report.Step = far;
                }
            report.OneRoll = OneRoll(struck, start, stand);
            report.Rolls = Fewest(struck, start);
        }

        bool OneRoll(List<bool[]> struck, int start, Vec2 stand)
        {
            int hit = struck.FindIndex(s => s[start]);
            int through = World.Ticks(World.RollSeconds), unhurt = World.Ticks(World.DodgeSeconds);
            for (int early = 0; early < unhurt; early++)
                for (int way = 0; way < 16; way++)
                {
                    int land = CellOf(stand + Vec2.FromAngle(way * MathF.PI / 8) * World.RollDistance);
                    if (land < 0 || !_open[land]) continue;
                    bool clean = true;
                    for (int t = Math.Max(0, hit - early + through); t < struck.Count && clean; t++) clean = !struck[t][land];
                    if (clean) return true;
                }
            return false;
        }

        // Walking at the player's own pace and rolling when it must (Docs/Combat.md), over a tenth of a second at a time.
        int Fewest(List<bool[]> struck, int start)
        {
            int steps = (struck.Count + Stride - 1) / Stride, cells = _open.Length;
            var danger = new bool[steps][];
            for (int s = 0; s < steps; s++)
            {
                danger[s] = new bool[cells];
                for (int t = s * Stride; t < Math.Min(struck.Count, (s + 1) * Stride); t++)
                    for (int i = 0; i < cells; i++) danger[s][i] |= struck[t][i];
            }
            float walk = _player.Stats.MoveSpeed * World.TickSeconds * Stride / Cell;
            var near = Offsets(walk);
            var roll = Offsets(World.RollDistance / Cell);
            int landing = Math.Max(1, World.Ticks(World.RollSeconds) / Stride), rest = World.Ticks(World.RollCooldownSeconds) / Stride;
            // Where one can stand at each step having rolled so often; a roll sets down landing steps later and the next waits out its rest.
            var reach = new bool[steps + landing + rest + 1][];
            reach[0] = new bool[cells];
            reach[0][start] = true;
            for (int rolls = 0; rolls <= MostRolls; rolls++)
            {
                var after = new bool[steps + landing + rest + 1][];
                bool[] now = null;
                for (int s = 0; s < steps; s++)
                {
                    var next = new bool[cells];
                    bool any = false;
                    for (int i = 0; i < cells; i++)
                    {
                        bool from = now != null && now[i];
                        if (from) foreach (var (dx, dy) in near) any |= Reach(next, danger[s], i, dx, dy);
                        if (reach[s] != null && reach[s][i] && !danger[s][i]) any = next[i] = true;
                    }
                    // A roll begun now: unhurt while it goes, down on ground that is safe as it lands.
                    if (rolls < MostRolls)
                    {
                        var land = after[s + landing] ??= new bool[cells];
                        for (int i = 0; i < cells; i++)
                            if (now != null && now[i] || reach[s] != null && reach[s][i])
                                foreach (var (dx, dy) in roll) if (s + landing < steps) Reach(land, danger[s + landing], i, dx, dy); else Reach(land, null, i, dx, dy);
                    }
                    now = next;
                    if (!any && reach.Skip(s + 1).All(r => r == null)) break;
                }
                if (now != null && now.Any(n => n)) return rolls;
                for (int s = steps; s < reach.Length; s++) if (reach[s] != null && reach[s].Any(n => n)) return rolls;
                reach = after;
            }
            return -1;
        }

        bool Reach(bool[] into, bool[] danger, int from, int dx, int dy)
        {
            int x = from % _wide + dx, y = from / _wide + dy;
            if (x < 0 || y < 0 || x >= _wide || y >= _high) return false;
            int to = y * _wide + x;
            if (!_open[to] || danger != null && danger[to]) return false;
            return into[to] = true;
        }

        static List<(int, int)> Offsets(float reach)
        {
            var all = new List<(int, int)>();
            int most = (int)MathF.Ceiling(reach);
            // A longest walk is let round to the nearest cell: diagonals and straights come out even over a few steps.
            for (int y = -most; y <= most; y++)
                for (int x = -most; x <= most; x++)
                    if (x * x + y * y <= (reach + 0.1f) * (reach + 0.1f)) all.Add((x, y));
            return all;
        }
    }

    public sealed partial class World
    {
        // Whether this mark strikes someone standing there as it lands (or, for one that walks or lies, now), with all it
        // spares: rock, pillars, lamps, a lantern's light (UpdateHazards, asked of any spot).
        public bool StrikesAt(Hazard h, Vec2 at)
        {
            if (h.Shape == HazardShape.Cord) return OnCord(h, at);
            // WaveStrikes says what a wall has yet to reach; here, what it is over now.
            if (h.Shape == HazardShape.Wave) return Tick >= h.StartTick && WaveStrikes(h, at)
                && Vec2.Dot(at - WaveFront(h.Position, h.Direction, h.Size, h.StartTick, h.ResolveTick, Tick), h.Direction) <= WaveThick / 2 + PlayerRadius;
            if (!h.Contains(at, PlayerRadius)) return false;
            if (h.Spares && OnRock(h.Source, at)) return false;
            if (h.Shades && Shaded(h.Source, h.Position, at)) return false;
            if (h.LampReach > 0 && LampSpares(h, at)) return false;
            return !h.Lights(at);
        }

        // Whether a boss still has blows of its own to lay down after its wind-up is over.
        internal bool StepsToCome(Boss boss) => boss.CrownsLeft > 0 || boss.RainLeft > 0 || boss.FallsLeft > 0 || boss.Score?.Due.Count > 0;
    }
}
