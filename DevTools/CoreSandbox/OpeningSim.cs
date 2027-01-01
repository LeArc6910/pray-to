using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // --openings <boss,boss|all> [seeds] [seconds] [--paths] (Docs/BossFinishers.md 8, 2026-12-27): how much of a boss's fight
    // leaves it in reach of a blade, how long it rests between two blows, and when its finishers come. One bot that never
    // falls walks, dodges and swings as in --boss; each phase is held for the same time by keeping the boss's health in it.
    static class OpeningSim
    {
        // A step of more than this in one tick is a dash, and so much of it in a blow makes that one that moved it.
        const float FastStep = 8 * World.TickSeconds, FastPath = 2.5f;

        sealed class Tally
        {
            public int Ticks, Reach, Either, Hits, Blows;
            public bool Pair;
            // Seconds from the end of a blow (its last landing) to the next one's wind-up, and after one that moved it.
            public readonly List<float> Rests = new List<float>(), Moved = new List<float>();
            public readonly Dictionary<string, int> Finishers = new Dictionary<string, int>();
            // How far each blow took it at more than a run, by name.
            public readonly Dictionary<string, List<float>> Went = new Dictionary<string, List<float>>();
            // The time of each blow and of the rest after it, and how much of each was in reach.
            public readonly Dictionary<string, (int Ticks, int Reach, int Idle, int IdleReach, float Gap)> Spent = new Dictionary<string, (int, int, int, int, float)>();
            public readonly List<float> Apart = new List<float>(), First = new List<float>();
        }

        public static void Run(LootData loot, MonsterData monsters, BossData bosses, string which, int seeds, int seconds, bool paths)
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "_Project", "Data", "Bosses", ArenaSheet.File);
            if (bosses.Fights.All(b => b.Arena == null)) ArenaSheet.Parse(File.ReadAllText(Path.GetFullPath(folder)), bosses);
            foreach (string id in which == "all" ? bosses.Fights.Where(b => b.Arena != null).Select(b => b.Id).ToArray() : which.Split(','))
            {
                var tallies = new[] { new Tally(), new Tally(), new Tally() };
                for (int seed = 1; seed <= seeds; seed++) Fight(loot, monsters, bosses.Find(id), (ulong)seed, seconds, tallies);
                Console.WriteLine($"{bosses.Find(id).Name} ({id})");
                for (int i = 0; i < 3; i++)
                {
                    var t = tallies[i];
                    string Of(List<float> list) => list.Count == 0 ? "-" : $"{list.Min():0.0}/{list.Average():0.0}초";
                    Console.WriteLine($"  {i + 1}페이즈 닿는 시간 {100f * t.Reach / Math.Max(1, t.Ticks),3:0}%{(t.Pair ? $" (어느 몸이든 {100f * t.Either / Math.Max(1, t.Ticks):0}%)" : "")} 맞힘 {t.Hits * 60f * World.TicksPerSecond / Math.Max(1, t.Ticks),3:0}/분 평타 {t.Blows * 60f * World.TicksPerSecond / Math.Max(1, t.Ticks),2:0}/분 쉼(최소/평균) {Of(t.Rests)} 이동 뒤 {Of(t.Moved)}"
                        + $" | 필살기 첫 {Of(t.First)} 사이 {Of(t.Apart)} " + string.Join(", ", t.Finishers.OrderByDescending(f => f.Value).Select(f => $"{f.Key} {f.Value}")));
                    if (paths) Console.WriteLine("    " + string.Join(", ", t.Went.OrderByDescending(w => w.Value.Average()).Select(w => $"{w.Key} {w.Value.Average():0.0}칸×{w.Value.Count}")));
                    if (paths)
                        foreach (var (name, v) in t.Spent.OrderByDescending(v => v.Value.Ticks + v.Value.Idle))
                            Console.WriteLine($"      {name}: 시간 {100f * (v.Ticks + v.Idle) / Math.Max(1, t.Ticks):0}% 하는 동안 {100f * v.Reach / Math.Max(1, v.Ticks):0}%(거리 {v.Gap / Math.Max(1, v.Ticks):0.0}칸) 쉬는 동안 {100f * v.IdleReach / Math.Max(1, v.Idle):0}% (쉼 몫 {100f * v.Idle / Math.Max(1, t.Ticks):0}%)");
                }
            }
        }

        static void Fight(LootData loot, MonsterData monsters, BossDefinition definition, ulong seed, int seconds, Tally[] tallies)
        {
            var world = PatternProbe.Stage(loot, monsters, definition, seed).World;
            var player = world.Players[0];
            var toArena = new FlowField(world.Map);
            var boss = world.Bosses[0];
            var middle = boss.Home;
            for (int off = 0; off < 6 && Collision.Overlaps(world.Map, middle, World.PlayerRadius); off++) middle += new Vec2(1, 0);
            toArena.Build(new[] { middle }, 200);
            var busy = new Dictionary<int, (long Tick, BossAttack Attack, Vec2 At, float Fast)>();
            var was = new Dictionary<int, BossState>();
            for (int phase = 1; phase <= 3; phase++)
            {
                var tally = tallies[phase - 1];
                long began = world.Tick, last = -1;
                string after = "-";
                bool settled = phase == 1;
                for (int left = World.Ticks(seconds), most = World.Ticks(seconds + 90); left > 0 && most > 0; most--)
                {
                    var bodies = world.Bosses.ToList();
                    if (bodies.Count == 0 || boss.State == BossState.Dormant) return;
                    foreach (var body in bodies)
                    {
                        // The middle of the phase's health, so nothing but this moves it on.
                        float top = phase == 1 ? 100 : boss.Definition.Thresholds[phase - 2], low = phase == 3 ? 0 : boss.Definition.Thresholds[phase - 1];
                        if (boss.Phase == phase) body.Health = (int)(body.MaxHealth * (top * 0.6f + low * 0.4f) / 100);
                        else if (boss.State != BossState.Interlude && boss.State != BossState.Enter) world.Hurt(body, (int)Math.Max(1, body.Health - body.MaxHealth * (top - 1f) / 100));
                    }
                    BossSim.Drive(world, player, toArena, middle, World.Ticks(0.5f), true);
                    world.Step();
                    bool apart = bodies.All(b => b.State == BossState.Roar || b.State == BossState.Interlude || b.State == BossState.Enter);
                    if (boss.Phase == phase && !settled && !apart) { settled = true; began = world.Tick; }
                    int hits = world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Source == player.Id && e.Target != player.Id);
                    if (!settled || boss.Phase != phase) continue;
                    left--;
                    if (!apart)
                    {
                        tally.Ticks++;
                        if (player.Attacking) tally.Reach++;
                        tally.Pair |= bodies.Count > 1;
                        // Of a pair, either body: the bot goes after the one with more health, a player strikes the nearer.
                        if (bodies.Any(b => b.State != BossState.Down && Vec2.Distance(b.Position, player.Position) - b.Definition.Radius - World.PlayerRadius <= FightSim.Reach(player))) tally.Either++;
                        // Of a pair, the first's.
                        string by = boss.Attack?.Base.Name ?? "-";
                        bool resting = boss.State == BossState.Approach || boss.State == BossState.Recover && !(boss.VolleysLeft > 0 || boss.RepeatNext || boss.LungeNext || boss.Score != null && world.Tick < boss.Score.Ends);
                        if (boss.State == BossState.Approach) by = after;
                        else after = by;
                        tally.Spent.TryGetValue(by, out var so);
                        float gap = bodies.Min(b => Vec2.Distance(b.Position, player.Position) - b.Definition.Radius) - World.PlayerRadius;
                        tally.Spent[by] = resting ? (so.Ticks, so.Reach, so.Idle + 1, so.IdleReach + (player.Attacking ? 1 : 0), so.Gap) : (so.Ticks + 1, so.Reach + (player.Attacking ? 1 : 0), so.Idle, so.IdleReach, so.Gap + gap);
                        tally.Hits += hits;
                    }
                    foreach (var body in bodies)
                    {
                        was.TryGetValue(body.Id, out var before);
                        was[body.Id] = body.State;
                        bool strong = body.Attack?.Warning == AttackWarning.Strong;
                        if (body.State == BossState.Announce && before != BossState.Announce && !(body.IsSecond && body.Attack.Base.Joint))
                        {
                            string name = body.Attack.Base.Name;
                            tally.Finishers[name] = tally.Finishers.GetValueOrDefault(name) + 1;
                            if (last < 0) tally.First.Add((world.Tick - began) * World.TickSeconds);
                            else tally.Apart.Add((world.Tick - last) * World.TickSeconds);
                            last = world.Tick;
                        }
                        if (body.State == BossState.Telegraph && before == BossState.Approach && !strong)
                        {
                            tally.Blows++;
                            if (busy.TryGetValue(body.Id, out var end) && end.Attack != null && end.Attack.Warning != AttackWarning.Strong)
                            {
                                float rest = (world.Tick - end.Tick) * World.TickSeconds;
                                (end.Fast >= FastPath ? tally.Moved : tally.Rests).Add(rest);
                                if (!tally.Went.TryGetValue(end.Attack.Base.Name, out var went)) tally.Went[end.Attack.Base.Name] = went = new List<float>();
                                went.Add(end.Fast);
                            }
                        }
                        if (body.State == BossState.Roar || body.State == BossState.Stun || body.State == BossState.Interlude || body.State == BossState.Down) busy.Remove(body.Id);
                        else if (body.State == BossState.Telegraph || body.State == BossState.Charge || body.State == BossState.Scatter || body.State == BossState.Announce || body.VolleysLeft > 0 || body.RepeatNext || body.LungeNext || body.Score != null && world.Tick < body.Score.Ends)
                        {
                            // How far it has gone at more than a run since this blow began.
                            bool on = busy.TryGetValue(body.Id, out var run) && before != BossState.Approach;
                            float step = on ? Vec2.Distance(run.At, body.Position) : 0;
                            busy[body.Id] = (world.Tick, body.Attack, body.Position, on ? run.Fast + (step > FastStep ? step : 0) : 0);
                        }
                    }
                }
            }
        }
    }
}
