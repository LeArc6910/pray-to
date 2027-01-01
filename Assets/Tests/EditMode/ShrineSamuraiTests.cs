using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The shrine samurai's straight cuts in the blossom wind (Docs/BossPersonality.md, World.ShrineSamurai.cs): it runs
    // every cut itself, the lines hang and drift downwind, and the sheathing bursts them where they are by then, in the
    // order they were drawn.
    public class ShrineSamuraiTests
    {
        static World Hall(out Boss boss, out Player player)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("shrine_samurai")) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            boss = world.Bosses.Single();
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 0.2f); i++) world.Step();
            player.Position = boss.Home + new Vec2(0, -4);
            world.WakeNow(boss);
            Run(world, 6);
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            // What it had begun on waking falls first, and the lines it left are not this test's.
            Run(world, 6);
            Sheath(boss).Cuts.Clear();
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(4, 0);
            Run(world, 0.1f);
            return world;
        }

        // The court it is met in: square, an approach below it.
        static World Court(out Boss boss, out Player player)
        {
            var definition = Bosses.Staged.Find("shrine_samurai");
            var map = WorldGenerator.ArenaSample(definition.Arena.Kind, definition.Arena.Shape, 7, out var shape);
            var world = new World(map, TileMap.Center(map.Width / 2, 2), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            boss = world.PlaceBoss(definition, shape);
            player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            player.Position = boss.Home + new Vec2(0, -4);
            world.WakeNow(boss);
            Run(world, 6);
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            Run(world, 6);
            Sheath(boss).Cuts.Clear();
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(4, 0);
            Run(world, 0.1f);
            return world;
        }

        // Unhurt; each: after every step.
        static void Run(World world, float seconds, Action each = null)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                world.Step();
                world.TakeEvents();
                each?.Invoke();
            }
        }

        static string IdOf(Boss boss, Hazard hazard) => boss.Attack?.BeatAt(hazard.Beat)?.Id;

        static World.SamuraiSheath Sheath(Boss boss) => (World.SamuraiSheath)boss.Device;

        // An attack as it is, and then nothing else of its for a good while.
        static void Strike(World world, Boss boss, string attack, float seconds, Action each = null)
        {
            Assert.IsTrue(world.ForceAttack(boss, attack));
            Run(world, seconds, () =>
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                each?.Invoke();
            });
        }

        [Test]
        public void ACrescentTakesOnlyItsOwnPartOfTheRing()
        {
            var way = new Vec2(0, 1);
            var arc = new Hazard(1, 0, 0, HazardShape.Arc, new Vec2(5, 5), way, 5, 3, 10, 0, 100);
            Vec2 At(float degrees, float far) => arc.Position + Vec2.FromAngle((90 + degrees) * MathF.PI / 180) * far;
            Assert.IsTrue(arc.Contains(At(0, 4), 0.35f));
            Assert.IsTrue(arc.Contains(At(World.ArcSpan / 2 - 3, 4), 0.35f));
            Assert.IsTrue(arc.Contains(At(3 - World.ArcSpan / 2, 4), 0.35f));
            Assert.IsFalse(arc.Contains(At(World.ArcSpan / 2 + 12, 4), 0.35f), "past the end of it");
            Assert.IsFalse(arc.Contains(At(180, 4), 0.35f), "the open side");
            Assert.IsFalse(arc.Contains(At(0, 2.5f), 0.35f), "inside the bend");
            Assert.IsFalse(arc.Contains(At(0, 5.5f), 0.35f), "beyond it");
            Assert.IsFalse(arc.Contains(arc.Position, 0.35f));
        }

        // One of its other attacks: the ougi's own night has no wind (below).
        [Test]
        public void ACutDriftsWithTheWindAndTheSheathingBurstsEveryLineInTheOrderDrawn()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            // Every line as it was drawn, and every burst as it was shown.
            var drawn = new List<(World.SamuraiCut Cut, Vec2 At, long Since)>();
            var burst = new List<(Hazard Hazard, long Since)>();
            bool fallen = false;
            Strike(world, boss, "kaiten", 6, () =>
            {
                foreach (var cut in Sheath(boss).Cuts)
                    if (drawn.All(d => d.Cut != cut)) drawn.Add((cut, cut.At, world.Tick));
                foreach (var hazard in world.Hazards.Where(h => IdOf(boss, h)?.StartsWith("noto") == true))
                    if (burst.All(b => b.Hazard.Id != hazard.Id)) burst.Add((hazard, world.Tick));
                fallen |= boss.Floor.Spoilt > 0;
            });
            Assert.Greater(drawn.Count, 1);
            Assert.AreEqual(drawn.Count, burst.Count);
            for (int i = 0; i < drawn.Count; i++)
            {
                Assert.AreEqual(HazardShape.Line, burst[i].Hazard.Shape, "straight, every one");
                var blown = drawn[i].At + World.BlossomWind(3) * ((burst[i].Since - drawn[i].Since) * World.TickSeconds);
                blown += drawn[i].Cut.Way * (drawn[i].Cut.Length / 2);
                var off = Middle(burst[i].Hazard) - blown;
                Assert.Less(MathF.Abs(Vec2.Dot(off, new Vec2(-drawn[i].Cut.Way.Y, drawn[i].Cut.Way.X))), 0.3f, "the first drawn is the first to burst, where the wind has brought it");
                Assert.Greater(MathF.Abs(Vec2.Dot(drawn[i].Cut.Way, burst[i].Hazard.Direction)), 0.999f);
            }
            Assert.IsTrue(fallen, "its blossom lies where it opened");
            Assert.IsEmpty(Sheath(boss).Cuts, "and then they are gone");
            Run(world, World.BlossomSeconds);
            Assert.AreEqual(0, boss.Floor.Spoilt, "and so is the blossom, in time");
        }

        // The ougi with everything of it that falls, told by when: each mark by its beat, at the tick it lands.
        static List<(string Id, Hazard Hazard)> Ougi(World world, Boss boss, Action each = null)
        {
            var marks = new Dictionary<int, (string Id, Hazard Hazard)>();
            Strike(world, boss, "ougi", 10.8f, () =>
            {
                foreach (var hazard in world.Hazards)
                    if (IdOf(boss, hazard) is string id && !marks.ContainsKey(hazard.Id)) marks[hazard.Id] = (id, hazard);
                each?.Invoke();
            });
            return marks.Values.OrderBy(m => m.Hazard.ResolveTick).ToList();
        }

        // How many of the flower's six petals nothing that opens then touches, asked at the middle of each.
        static List<int> Clear(Boss boss, Vec2 spoke, IEnumerable<Hazard> open) => Enumerable.Range(0, 6)
            .Where(k => !open.Any(h => h.Contains(boss.Home + Vec2.FromAngle(spoke.Angle + MathF.PI / 6 + MathF.PI / 3 * k) * World.PetalOut, World.PlayerRadius))).ToList();

        [Test]
        public void TheOugisFlowerOpensAllAtOnceAndLeavesSixPetalsThenThreeThenOne()
        {
            var world = Court(out var boss, out _);
            boss.Phase = 3;
            var hung = new Dictionary<World.SamuraiCut, Vec2>();
            var marks = Ougi(world, boss, () =>
            {
                foreach (var cut in Sheath(boss).Cuts)
                    if (hung.TryGetValue(cut, out var at)) Assert.AreEqual(0, Vec2.Distance(at, cut.At), 1e-4f, "no wind blows in its night");
                    else hung[cut] = cut.At;
            });
            Assert.AreEqual(8, hung.Count);
            Assert.IsEmpty(Sheath(boss).Cuts, "gone with the last of it");
            var openings = marks.Where(m => m.Id.StartsWith("open")).GroupBy(m => m.Hazard.ResolveTick).OrderBy(g => g.Key).ToList();
            CollectionAssert.AreEqual(new[] { 3, 6, 8 }, openings.Select(g => g.Count()).ToArray(), "every line that hangs, at once");
            var spoke = marks.First(m => m.Id == "cutheart").Hazard.Direction;
            var left = openings.Select(g => Clear(boss, spoke, g.Select(m => m.Hazard))).ToList();
            CollectionAssert.AreEqual(new[] { 6, 3, 1 }, left.Select(l => l.Count).ToArray());
            CollectionAssert.IsSubsetOf(left[2], left[1]);
            // The petal that is left is the one it grazed first of the last three; so nobody waits there from the start.
            var graze = marks.Single(m => m.Id == "kasumi").Hazard;
            Assert.IsFalse(Clear(boss, spoke, new[] { graze }).Contains(left[2][0]));
            Assert.Less(graze.ResolveTick, marks.Where(m => m.Id == "cutlast").Min(m => m.Hazard.ResolveTick));
            // It is home in the middle as each of them opens.
            float whole = (openings[2].Key - marks[0].Hazard.ResolveTick) * World.TickSeconds;
            Assert.That(whole, Is.InRange(7.5f, 10));
        }

        // Nobody waits any of it out on one petal: whichever one stands on is among those it cuts next, both times.
        [Test]
        public void ThePetalStoodOnIsAlwaysAmongThoseTheOugiCutsNext()
        {
            static bool Opens(string id, char act) => id != null && id.StartsWith("open") && id[id.Length - 1] == act;
            for (int k = 0; k < 6; k++)
            {
                var world = Court(out var boss, out var player);
                boss.Phase = 3;
                var first = player.Position = boss.Home + Vec2.FromAngle(0.4f + MathF.PI / 3 * k) * World.PetalOut;
                Vec2 spoke = default, second = default;
                var marks = Ougi(world, boss, () =>
                {
                    var now = world.Hazards.Where(h => IdOf(boss, h) != null).ToList();
                    if (spoke.LengthSquared == 0 && now.Count > 0) spoke = now[0].Direction;
                    var open = now.Where(h => Opens(IdOf(boss, h), '2')).ToList();
                    if (open.Count == 0 || second.LengthSquared > 0) return;
                    // Over to one of the three that are left, another each time round.
                    var left = Clear(boss, spoke, open);
                    Assert.AreEqual(3, left.Count);
                    second = player.Position = boss.Home + Vec2.FromAngle(spoke.Angle + MathF.PI / 6 + MathF.PI / 3 * left[k % 3]) * World.PetalOut;
                });
                Assert.IsTrue(marks.Any(m => Opens(m.Id, '2') && m.Hazard.Contains(first, World.PlayerRadius)), $"the second, on petal {k}");
                Assert.Greater(second.LengthSquared, 0);
                Assert.IsTrue(marks.Any(m => Opens(m.Id, '3') && m.Hazard.Contains(second, World.PlayerRadius)), $"the third, on petal {k}");
            }
        }

        [Test]
        public void EachSheathingOfTheOugiIsABlowOfItsOwn()
        {
            var world = Court(out var boss, out var player);
            boss.Phase = 3;
            var blows = new List<int>();
            Assert.IsTrue(world.ForceAttack(boss, "ougi"));
            for (int i = 0; i < World.Ticks(10.8f); i++)
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                // Always in the middle, under every line of the flower: by its own circle, then once for each of the three, and not once more.
                player.Position = boss.Home + new Vec2(0.4f, 0);
                player.Health = player.Stats.MaxHealth;
                float before = player.Health;
                world.Step();
                if (player.Health < before - 1) blows.Add(i);
                if (player.Health <= 0) player.Health = player.Stats.MaxHealth;
                world.TakeEvents();
            }
            Assert.AreEqual(4, blows.Count, string.Join(", ", blows));
        }

        // Nobody caught in any of it: the flower falls on the one who drew it. Caught once, it does not.
        [TestCase("openx2")]
        [TestCase("openx3")]
        [TestCase(null)]
        public void WithNobodyCaughtInTheOugiItIsItThatFalls(string by)
        {
            var world = Court(out var boss, out var player);
            boss.Phase = 3;
            int down = 0;
            Assert.IsTrue(world.ForceAttack(boss, "ougi"));
            for (int i = 0; i < World.Ticks(16); i++)
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(2));
                if (boss.State == BossState.Stun) down++;
                var opens = world.Hazards.FirstOrDefault(h => by != null && IdOf(boss, h) == by);
                player.Position = opens != null ? boss.Home : Refuge(world, boss, player);
                player.HolyShield = 0;
                player.Health = 1000000;
                world.Step();
                world.TakeEvents();
            }
            if (by != null) Assert.AreEqual(0, down);
            else Assert.AreEqual(World.Ticks(World.SamuraiBrokenSeconds), down, 2);
        }

        // Somewhere on the floor that nothing about to fall reaches (what falls later is gone from by then).
        static Vec2 Refuge(World world, Boss boss, Player player)
        {
            var marks = world.Hazards.Where(h => h.Source == boss.Id && h.ResolveTick - world.Tick <= World.Ticks(0.25f)).ToList();
            bool Clear(Vec2 at) => marks.All(h => !h.Contains(at, World.PlayerRadius + 0.1f));
            if (Clear(player.Position)) return player.Position;
            for (float far = 3; far < 9; far += 0.5f)
                for (int k = 0; k < 72; k++)
                {
                    var at = boss.Home + Vec2.FromAngle(k * MathF.PI / 36) * far;
                    if (Clear(at)) return at;
                }
            Assert.Fail("nowhere to stand");
            return default;
        }

        // 2026-12-24, the person: it should move much, and in its straight attacks the boss itself moves as it strikes.
        // Every line of every attack of its that hurts is one it runs: at its middle as it falls, from the one end to the
        // other about then, one line at a time; and it runs there, it is never put there. (The ougi's flower opens all at
        // once, with it home in the middle: those lines it ran as it drew them. Nor are the renka's lotuses cuts: they are
        // the floor on either side of the line it ran last.) In its finishers it is twice as quick
        // (World.FinisherQuicker) and the whole of a line is the tick before that: AFinisherIsRunInHalfTheTime.
        [Test]
        public void EveryStraightLineIsOneItRunsItself()
        {
            foreach (int phase in new[] { 1, 2, 3 })
                foreach (var attack in Bosses.Staged.Find("shrine_samurai").Attacks.Where(a => a.Phases.Count == 0 || a.Phases.Contains(phase)))
                {
                    var world = Hall(out var boss, out var player);
                    boss.Phase = phase;
                    var lines = new Dictionary<int, Hazard>();
                    var trail = new List<(long Tick, Vec2 At, bool Own)>();
                    // Of that attack alone: down after it, or on to another, what it does next may fall after we stop looking.
                    bool over = false;
                    Assert.IsTrue(world.ForceAttack(boss, attack.Id));
                    Run(world, 11, () =>
                    {
                        over |= boss.State == BossState.Stun || boss.Attack?.Id != attack.Id;
                        if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                        if (attack.Shape == AttackShape.Counter && boss.State == BossState.Telegraph) world.Hurt(boss, player, 1);
                        trail.Add((world.Tick, boss.Position, boss.State != BossState.Recover && boss.State != BossState.Telegraph));
                        if (!over) foreach (var hazard in world.Hazards.Where(h => h.Shape == HazardShape.Line && IdOf(boss, h) is string id && !Opens(id))) lines[hazard.Id] = hazard;
                    });
                    string where = $"{attack.Id} in phase {phase}";
                    bool finisher = Finishers.Contains(attack.Id);
                    if (attack.Beats.Any(b => b.InPhase(phase) && b.Shape == HazardShape.Line)) Assert.IsNotEmpty(lines, where);
                    long before = 0;
                    foreach (var line in lines.Values.OrderBy(l => l.ResolveTick))
                    {
                        string which = $"{where}, {IdOf(boss, line) ?? line.Beat.ToString()} at {line.ResolveTick - trail[0].Tick}";
                        Assert.Greater(line.ResolveTick, before + 6, $"{which}: one at a time");
                        before = line.ResolveTick;
                        Vec2 At(long tick) => trail.First(t => t.Tick == tick).At;
                        if (!finisher) Assert.Less(Vec2.Distance(At(line.ResolveTick - World.SeenLate), Middle(line)), 1.8f, $"{which}: at its middle as it is seen to fall");
                        var near = trail.Where(t => Math.Abs(t.Tick - line.ResolveTick) <= World.Ticks(0.45f)).Select(t => t.At).ToList();
                        Assert.Less(near.Min(a => Vec2.Distance(a, line.Position)), 2.2f, $"{which}: from its start");
                        // Out of a plain cut it comes to a stand close behind the one it went through, not at the far end of it.
                        if (finisher) Assert.Less(near.Min(a => Vec2.Distance(a, line.Position + line.Direction * line.Size)), 2.2f, $"{which}: to its end");
                        else
                        {
                            float them = Vec2.Dot(player.Position - line.Position, line.Direction);
                            float past = Math.Min(line.Size - 1, (them > 0 && them < line.Size ? them : line.Size / 2) + 1.5f);
                            Assert.Greater(near.Max(a => Vec2.Dot(a - line.Position, line.Direction)), past, $"{which}: and out past them, who stand {them} along its {line.Size}");
                        }
                    }
                    // However quick (twice and twice again, the person's word), it is on its way: never a whole line or the
                    // whole of the way over to the next in a tick. In a finisher the whole of a line is, and no more than that.
                    for (int i = 1; i < trail.Count; i++)
                        if (!trail[i].Own && !trail[i - 1].Own)
                            Assert.Less(Vec2.Distance(trail[i].At, trail[i - 1].At), finisher ? 28 : 13.5f, $"{where}: it runs, at {i}");
                }
        }

        // Its body is quicker than its beats: it stands coiled at the start of every line until the red of its warning is
        // all but full, and is on the middle of it as it falls. When the lines fall is the sheet's alone.
        [Test]
        public void ItRunsEveryLineAsItsWarningIsAllButFull()
        {
            var world = Hall(out var boss, out _);
            var trail = new Dictionary<long, Vec2>();
            var lines = new Dictionary<int, (Hazard Line, BossBeat Beat, long Laid)>();
            long began = world.Tick;
            Strike(world, boss, "juji", 6, () =>
            {
                trail[world.Tick] = boss.Position;
                foreach (var hazard in world.Hazards)
                    if (!lines.ContainsKey(hazard.Id) && boss.Attack?.BeatAt(hazard.Beat) is BossBeat beat) lines[hazard.Id] = (hazard, beat, world.Tick);
            });
            var runs = lines.Values.OrderBy(l => l.Line.ResolveTick).ToList();
            var falls = runs.Select(r => r.Beat).Distinct().SelectMany(b => Enumerable.Range(0, b.Again).Select(run => World.Ticks(b.At + b.Every * run) + World.Ticks(b.Tell))).OrderBy(t => t).ToList();
            Assert.AreEqual(falls.Count, runs.Count);
            for (int i = 0; i < runs.Count; i++) Assert.LessOrEqual(Math.Abs(runs[i].Line.ResolveTick - began - falls[i]), 2, "as the sheet has it");
            foreach (var (line, beat, laid) in runs)
            {
                float Along(long tick) => Math.Abs(Vec2.Dot(trail[tick] - line.Position, line.Direction) - line.Size / 2);
                long seen = line.ResolveTick - World.SeenLate;
                Assert.Less(Vec2.Distance(trail[seen], Middle(line)), 0.6f, $"{beat.Id}: on it as it is seen to fall");
                long tell = line.ResolveTick - laid, eighth = seen - (tell + 7) / 8;
                Assert.Greater(Along(eighth), line.Size * 0.4f, $"{beat.Id}: at its end yet, with an eighth of the warning to go");
                float into = Enumerable.Range(1, 4).Max(k => Vec2.Distance(trail[seen - k], trail[seen - k + 1]));
                Assert.Greater(into * World.TicksPerSecond, 140, $"{beat.Id}: quick");
            }
        }

        // What opens of the lines and beside them, and is not run.
        static bool Opens(string id) => id.StartsWith("open") || id.StartsWith("lotus");

        // The person: "시구레 필살기의 대시 이동속도를 지금의 2배로 해줘". A line there was two ticks and more; it is one now: at its
        // start the tick before it is seen to fall, at its end as it is. When the lines fall is the sheet's yet.
        static readonly string[] Finishers = { "ougi", "renka" };

        [Test]
        public void AFinisherIsRunInHalfTheTime()
        {
            foreach (var (id, phase, least) in new[] { ("ougi", 3, 9), ("renka", 2, 6), ("renka", 3, 6) })
            {
                var world = Hall(out var boss, out _);
                boss.Phase = phase;
                var trail = new Dictionary<long, Vec2>();
                var lines = new Dictionary<int, (Hazard Line, BossBeat Beat, long Laid)>();
                Strike(world, boss, id, 12, () =>
                {
                    trail[world.Tick] = boss.Position;
                    foreach (var hazard in world.Hazards.Where(h => h.Shape == HazardShape.Line))
                        if (!lines.ContainsKey(hazard.Id) && boss.Attack?.Id == id && boss.Attack.BeatAt(hazard.Beat) is BossBeat beat && !Opens(beat.Id)) lines[hazard.Id] = (hazard, beat, world.Tick);
                });
                Assert.GreaterOrEqual(lines.Count, least, id);
                foreach (var (line, beat, laid) in lines.Values)
                {
                    string which = $"{id} in phase {phase}, {beat.Id}";
                    Assert.AreEqual(World.Ticks(beat.Tell), line.ResolveTick - laid, 1, $"{which}: warned of as long as ever");
                    long seen = line.ResolveTick - World.SeenLate;
                    Assert.Less(Vec2.Distance(trail[seen - 1], line.Position), 1.5f, $"{which}: at its start");
                    Assert.Less(Vec2.Distance(trail[seen], line.Position + line.Direction * line.Size), 1.5f, $"{which}: at its end a tick later");
                }
            }
        }

        // The renka as it is told by when: every cut and every lotus, at the tick it falls, and what was hung as each lay.
        static List<(string Id, Hazard Hazard, World.SamuraiCut[] Hung)> Renka(World world, Boss boss, Action each = null)
        {
            var marks = new Dictionary<int, (string Id, Hazard Hazard, World.SamuraiCut[] Hung)>();
            Strike(world, boss, "renka", 9, () =>
            {
                foreach (var hazard in world.Hazards)
                    if (IdOf(boss, hazard) is string id && !marks.ContainsKey(hazard.Id)) marks[hazard.Id] = (id, hazard, Sheath(boss).Cuts.ToArray());
                each?.Invoke();
            });
            return marks.Values.OrderBy(m => m.Hazard.ResolveTick).ToList();
        }

        // Its second phase's finisher (Docs/BossUltimate.md): lotuses open where it ran last, and there alone. Every other
        // cut of its is run from; this one is run to, and of two or three only the last. Wherever one stands, by the wall too.
        // But not straight back to: from the second on the flower's heart bursts on that way, at the spot nearest whom it is
        // after, and there is floor enough on both sides of it or, by the wall, on one.
        [Test]
        public void WhereTheRenkaRanLastIsTheOnlyFloorLeft()
        {
            foreach (int phase in new[] { 2, 3 })
                foreach (var at in new[] { new Vec2(4, 0), new Vec2(-3, 5), new Vec2(8, 8), new Vec2(-8.5f, -8.5f), new Vec2(0, 9) })
                {
                    var world = Court(out var boss, out var player);
                    boss.Phase = phase;
                    player.Position = boss.Home + at;
                    var marks = Renka(world, boss, () => Assert.LessOrEqual(Sheath(boss).Cuts.Count, 1, "one line at a time"));
                    for (int lotus = 1; lotus <= 3; lotus++)
                    {
                        string which = $"lotus {lotus} in phase {phase}, met at {at}";
                        var cuts = marks.Where(m => m.Id == "cutren" + lotus).ToList();
                        var falls = marks.Where(m => m.Id == "lotus" + lotus).ToList();
                        Assert.AreEqual(lotus, cuts.Count, which);
                        Assert.IsNotEmpty(falls, which);
                        Assert.AreEqual(1, falls.Select(f => f.Hazard.ResolveTick).Distinct().Count(), $"{which}: all at once");
                        Assert.Greater(falls[0].Hazard.ResolveTick, cuts.Last().Hazard.ResolveTick, $"{which}: after the last of its cuts");
                        var last = cuts.Last().Hazard;
                        var hearts = marks.Where(m => m.Id == "heart" + lotus).Select(m => m.Hazard).ToList();
                        Assert.AreEqual(lotus == 1 ? 0 : 1, hearts.Count, which);
                        foreach (var heart in hearts)
                        {
                            Assert.AreEqual(falls[0].Hazard.ResolveTick, heart.ResolveTick, $"{which}: with the rest");
                            var toward = heart.Position - player.Position;
                            float along = Vec2.Dot(heart.Position - last.Position, last.Direction);
                            Assert.Less(Vec2.Distance(heart.Position, last.Position + last.Direction * along), 0.05f, $"{which}: on the way");
                            if (along > 0.05f && along < last.Size - 0.05f) Assert.Less(Math.Abs(Vec2.Dot(toward, last.Direction)), 0.05f, $"{which}: straight across from whom it is after");
                        }
                        bool Bursts(Vec2 spot) => hearts.Any(h => h.Contains(spot, World.PlayerRadius));
                        Vec2 way = last.Direction, side = new Vec2(-way.Y, way.X);
                        bool Falls(Vec2 spot) => falls.Any(f => f.Hazard.Contains(spot, World.PlayerRadius));
                        int refuge = 0, floor = 0;
                        for (float x = -11; x <= 11; x += 0.5f)
                            for (float y = -11; y <= 11; y += 0.5f)
                            {
                                var spot = boss.Home + new Vec2(x, y);
                                if (!boss.Arena.Holds(spot, 0)) continue;
                                float aside = Math.Abs(Vec2.Dot(spot - last.Position, side));
                                floor++;
                                if (aside < World.LotusWay / 2 - World.PlayerRadius - 0.05f)
                                {
                                    if (Bursts(spot)) continue;
                                    refuge++;
                                    Assert.IsFalse(Falls(spot), $"{which}: safe on the way at {x}, {y}");
                                }
                                else if (aside > World.LotusWay / 2 + World.PlayerRadius + 0.05f) Assert.IsTrue(Falls(spot), $"{which}: and nowhere else, at {x}, {y}");
                            }
                        Assert.Greater(refuge, 20, $"{which}: and room there");
                        Assert.Less(refuge, floor / 5, $"{which}: most of the floor is lost");
                    }
                    // The runs of a lot each turn on from the one before, so where it runs last is not where it ran first.
                    // (Sixty degrees; in a corner the wall turns one a little.)
                    var third = marks.Where(m => m.Id == "cutren3").Select(m => m.Hazard.Direction).ToList();
                    for (int i = 1; i < third.Count; i++) Assert.Less(Math.Abs(Vec2.Dot(third[i], third[i - 1])), 0.75f, $"well across the last, met at {at}: {string.Join(", ", third)}");
                }
        }

        // On the floor under a mark: a lotus reaches on past the wall.
        static Vec2 Under(Boss boss, Hazard hazard) => Enumerable.Range(-20, 41).SelectMany(x => Enumerable.Range(-20, 41).Select(y => boss.Home + new Vec2(x, y) * 0.5f))
            .First(at => boss.Arena.Holds(at, World.PlayerRadius) && hazard.Contains(at, World.PlayerRadius));

        // Three flashes, a blow each: struck in the first one is struck in the second and the third all the same, and only
        // once in each.
        [Test]
        public void EachOfTheRenkasThreeFlashesStrikesOnce()
        {
            var world = Court(out var boss, out var player);
            boss.Phase = 2;
            var blows = new List<int>();
            Assert.IsTrue(world.ForceAttack(boss, "renka"));
            for (int i = 0; i < World.Ticks(9); i++)
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                // Under whatever is next to fall.
                var next = world.Hazards.Where(h => IdOf(boss, h) != null).OrderBy(h => h.ResolveTick).FirstOrDefault();
                if (next != null) player.Position = Under(boss, next);
                player.Health = player.Stats.MaxHealth;
                float before = player.Health;
                world.Step();
                if (player.Health < before - 1) blows.Add(i);
                if (player.Health <= 0) player.Health = player.Stats.MaxHealth;
                world.TakeEvents();
            }
            Assert.AreEqual(3, blows.Count, string.Join(", ", blows));
        }

        // Nobody caught in any of it: it is down, for less long than after the ougi. Caught once, it is not.
        [TestCase("cutren1")]
        [TestCase("lotus2")]
        [TestCase("lotus3")]
        [TestCase("heart3")]
        [TestCase(null)]
        public void WithNobodyCaughtInTheRenkaItIsItThatFalls(string by)
        {
            var world = Court(out var boss, out var player);
            boss.Phase = 2;
            int down = 0;
            Assert.IsTrue(world.ForceAttack(boss, "renka"));
            for (int i = 0; i < World.Ticks(13); i++)
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(2));
                if (boss.State == BossState.Stun) down++;
                var mark = world.Hazards.FirstOrDefault(h => by != null && IdOf(boss, h) == by);
                player.Position = mark != null ? Under(boss, mark) : Refuge(world, boss, player);
                player.HolyShield = 0;
                player.Health = 1000000;
                world.Step();
                world.TakeEvents();
            }
            if (by != null) Assert.AreEqual(0, down);
            else Assert.AreEqual(World.Ticks(World.RenkaBrokenSeconds), down, 2);
            Assert.Less(World.RenkaBrokenSeconds, World.SamuraiBrokenSeconds, "the lesser of its two");
        }

        // What a finisher alone may do is told of finishers alone (World.Ultimate.cs), by beats the sheet has.
        [Test]
        public void EveryUltimateToldOfIsAFinisherAndItsBeatsAreInTheSheet()
        {
            int told = 0;
            foreach (var boss in Bosses.Shipped.Bosses)
                foreach (var attack in boss.Attacks)
                {
                    if (!(World.UltimateOf(boss.Id, attack.Id) is World.UltimateRule rule)) continue;
                    told++;
                    string which = $"{boss.Id}, {attack.Id}";
                    Assert.AreEqual(AttackWarning.Strong, attack.Warning, which);
                    Assert.IsTrue(attack.Beats.Any(b => b.Id == rule.Last), $"{which}: {rule.Last}");
                    foreach (string beat in rule.Anew) Assert.IsTrue(attack.Beats.Any(b => b.Id == beat), $"{which}: {beat}");
                    Assert.That(rule.DownSeconds, Is.InRange(0, 6), which);
                }
            Assert.GreaterOrEqual(told, 2);
        }

        // Going over to where a line begins is as quick as running it (the person, 2026-12-24): never a slow slide through
        // the warning. What time that leaves it stands there, still, its front along the line.
        [Test]
        public void ItGoesOverToALineAtOnceAndWaitsThereStill()
        {
            foreach (string attack in new[] { "juji", "getsuei", "zanzetsu", "sakura", "renka", "ougi" })
            {
                var world = Hall(out var boss, out _);
                boss.Phase = 3;
                var last = boss.Position;
                int sliding = 0, longest = 0;
                float slid = 0;
                Strike(world, boss, attack, 9, () =>
                {
                    float went = Vec2.Distance(last, boss.Position);
                    last = boss.Position;
                    // Quicker than it drifts out of its last cut, and no quicker than a player rolls: more than a skid is a slide.
                    bool slow = went > 0.12f && went * World.TicksPerSecond < 40;
                    (sliding, slid) = slow ? (sliding + 1, slid + went) : (0, 0);
                    if (slid > 1.5f) longest = Math.Max(longest, sliding);
                });
                Assert.LessOrEqual(longest, 6, $"{attack}: ticks of sliding");
            }

            // It stays by whom it is after as long as there is time, and is over at the end of the line in a dash: there,
            // and still but for the last of its skid, for the last quarter of a second before it falls.
            var court = Hall(out var her, out _);
            Hazard first = null;
            var before = her.Position;
            int still = 0;
            Strike(court, her, "juji", 3, () =>
            {
                if (first == null && court.Hazards.Count > 0) first = court.Hazards[0];
                long left = first == null ? 0 : first.ResolveTick - World.SeenLate - court.Tick;
                if (first != null && left > (first.ResolveTick - court.Tick + 7) / 8 + 1 && left <= World.Ticks(0.25f))
                {
                    still++;
                    Assert.Less(Vec2.Distance(before, her.Position), 0.5f, "there already");
                    Assert.Greater(Math.Abs(Vec2.Dot(her.Position - first.Position, first.Direction) - first.Size / 2), first.Size * 0.4f, "at an end of it");
                    Assert.Greater(Math.Abs(Vec2.Dot(her.Facing.Normalized, first.Direction)), 0.9f, "its front along it");
                }
                before = her.Position;
            });
            Assert.IsNotNull(first);
            Assert.Greater(still, 0);
        }

        // (The person, 2027-01-01: it is off so much that there is no time to strike it.) The cut reaches as far past them as
        // ever, but the samurai is within a few steps of them when it is done.
        [Test]
        public void OutOfAPlainCutItStandsWithinAFewStepsOfThem([Values("iai", "juji", "sanren")] string attack)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 2;
            Strike(world, boss, attack, 7);
            Assert.AreEqual(BossState.Recover, boss.State);
            Assert.Less(Vec2.Distance(boss.Position, player.Position), 5, attack);
        }

        // A dash of its own goes so much quicker than the sheet has it as well, and strikes when it did.
        [Test]
        public void ADashIsQuickerThanItStrikes()
        {
            var world = Hall(out var boss, out var player);
            boss.Position = boss.Home + new Vec2(0, -5);
            player.Position = boss.Home + new Vec2(0, -1);
            var ran = new List<Vec2>();
            int struck = 0;
            Strike(world, boss, "issen", 3, () =>
            {
                if (boss.State == BossState.Charge) ran.Add(boss.Position);
                if (struck == 0 && boss.ChargeHits.Contains(player.Id)) struck = ran.Count;
            });
            float each = boss.Attack.Speed / World.TicksPerSecond, reach = boss.Definition.Radius + World.PlayerRadius;
            int ticks = World.Ticks(boss.Attack.Length / boss.Attack.Speed);
            Assert.LessOrEqual(ran.Count, ticks);
            Assert.AreEqual(World.DashQuicker * each, Enumerable.Range(1, ran.Count - 1).Max(i => Vec2.Distance(ran[i], ran[i - 1])), 0.1f, "four times as quick");
            Assert.Less(Vec2.Distance(ran[0], ran[1]), each, "a moment later off");
            Assert.AreEqual(Math.Ceiling((4 - reach) / each), struck, 1, "by the sheet's speed");
        }

        // A line is a tick or two of its way: every one of those is told, and only while it runs (WorldHost's snapshots).
        [Test]
        public void EveryTickOfARunIsTold()
        {
            var world = Hall(out var boss, out _);
            Assert.IsFalse(boss.Rushing, "at rest");
            var before = boss.Position;
            int quick = 0;
            Strike(world, boss, "juji", 8, () =>
            {
                if (Vec2.Distance(before, boss.Position) > 1)
                {
                    quick++;
                    Assert.IsTrue(boss.Rushing, "as it runs");
                }
                before = boss.Position;
            });
            Assert.Greater(quick, 10);
            Assert.IsFalse(boss.Rushing, "and at rest again");
        }

        static Vec2 Middle(Hazard line) => line.Position + line.Direction * (line.Size / 2);

        // The blossom of the last line opened goes on downwind; when the wind turns, it comes back over.
        [Test]
        public void TheBlossomIsBlownDownwindAndThenBack()
        {
            var world = Hall(out var boss, out _);
            var opened = new List<Hazard>();
            var gusts = new List<Hazard>();
            Strike(world, boss, "iai", 5, () =>
            {
                foreach (var hazard in world.Hazards)
                {
                    if (IdOf(boss, hazard)?.StartsWith("noto") == true) opened.Add(hazard);
                    else if (IdOf(boss, hazard)?.StartsWith("gust") == true && gusts.All(g => g.Id != hazard.Id)) gusts.Add(hazard);
                }
            });
            Assert.IsNotEmpty(opened);
            Assert.IsTrue(gusts.Any(g => IdOf(boss, g) == "gust") && gusts.Any(g => IdOf(boss, g) == "gustb"));
            foreach (var gust in gusts)
            {
                var from = opened.Last();
                Assert.Greater(MathF.Abs(Vec2.Dot(from.Direction, gust.Direction)), 0.999f, "along the last of them");
                var aside = new Vec2(-from.Direction.Y, from.Direction.X);
                float down = Vec2.Dot(gust.Position - from.Position, aside) * Vec2.Dot(aside, World.BlossomWind(1));
                if (gust.Beat == gusts[0].Beat) Assert.Greater(down, 0.1f, "down the wind first");
                else Assert.Less(down, -0.1f, "then back up it");
            }
        }

        [Test]
        public void ADashCutsItsLineToo()
        {
            var world = Hall(out var boss, out _);
            Vec2 way = default, from = default;
            bool ran = false, cut = false;
            Strike(world, boss, "issen", 3, () =>
            {
                if (boss.State == BossState.Charge)
                {
                    ran = true;
                    way = boss.ChargeDirection;
                    from = boss.ChargeFrom;
                }
                else if (ran)
                    cut |= Sheath(boss).Cuts.Any(c => Vec2.Dot(c.Way, way) > 0.999f && MathF.Abs(Vec2.Dot(from - c.At, new Vec2(-way.Y, way.X))) < 0.1f);
            });
            Assert.IsTrue(ran);
            Assert.IsTrue(cut, "along the way it ran");
        }

        // Broken off, it leaves its lines hanging; they are not the next attack's, which opens only those it runs.
        [Test]
        public void WhatABrokenOffAttackLeavesHangingDoesNotOpen()
        {
            var world = Hall(out var boss, out var player);
            Strike(world, boss, "iai", 1.7f);
            var left = Sheath(boss).Cuts.Where(c => c.Opened == 0).ToList();
            Assert.IsNotEmpty(left);
            boss.Phase = 2;
            boss.Position = boss.Home;
            player.Position = boss.Home - new Vec2(0, 5);
            var opened = new HashSet<int>();
            Strike(world, boss, "sanren", 7, () =>
            {
                Assert.IsFalse(Sheath(boss).Cuts.Any(left.Contains));
                foreach (var hazard in world.Hazards.Where(h => IdOf(boss, h)?.StartsWith("noto") == true)) opened.Add(hazard.Id);
            });
            Assert.AreEqual(3, opened.Count, "a line a dash");
            Assert.IsEmpty(Sheath(boss).Cuts);
        }

        [Test]
        public void ALineLeftUnsheathedFadesAndAFightThatEndsLeavesNone()
        {
            var world = Hall(out var boss, out _);
            Strike(world, boss, "iai", 1.7f);
            Assert.AreEqual(2, Sheath(boss).Cuts.Count);
            Sheath(boss).Cuts.RemoveAt(0);
            foreach (var cut in Sheath(boss).Cuts) cut.Since = world.Tick - World.Ticks(World.CutSeconds) - 1;
            Run(world, 0.05f);
            Assert.IsEmpty(Sheath(boss).Cuts);
            Assert.AreEqual(0, boss.Floor.Spoilt);
            Strike(world, boss, "iai", 1.6f);
            Assert.IsNotEmpty(Sheath(boss).Cuts);
            Sheath(boss).Forget();
            Assert.IsEmpty(Sheath(boss).Cuts);
        }

        [Test]
        public void ItNeverHoldsMoreLinesThanTheRoomCanShow()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            foreach (var attack in new[] { "ougi", "getsuei", "sanren" })
                Strike(world, boss, attack, 3, () => Assert.LessOrEqual(Sheath(boss).Cuts.Count, World.MostCuts));
        }
    }
}
