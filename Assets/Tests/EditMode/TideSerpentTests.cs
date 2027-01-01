using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The tide serpent's water (Docs/BossRemake.md 4, World.TideSerpent.cs): it stands in from one side up to a line, only
    // what is marked moves it, and it stays where an attack has left it for the next to begin from.
    public partial class TideSerpentTests
    {
        static World Hall(out Boss boss, out Player player, int phase = 1, ulong seed = 7)
        {
            var definition = Bosses.Staged.Find("tide_serpent");
            var map = WorldGenerator.ArenaSample(definition.Arena.Kind, definition.Arena.Shape, seed, out var shape);
            var world = new World(map, TileMap.Center(map.Width / 2, 2), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            boss = world.PlaceBoss(definition, shape);
            player = world.AddPlayer("a", new Equipment());
            player.Position = boss.Home + new Vec2(0, -4);
            world.WakeNow(boss);
            Run(world, 6);
            boss.Phase = phase;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            // What it had begun on waking falls first.
            Run(world, 7);
            player.Position = boss.Home + new Vec2(0, -4);
            Run(world, 0.1f);
            return world;
        }

        // Unhurt, or made whole again after every blow; each: after every step.
        static void Run(World world, float seconds, Action each = null, bool hurt = false)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) { player.Health = player.Stats.MaxHealth; player.HolyShield = hurt ? 0 : 1000000; player.HolyShieldTicks = 9; }
                world.Step();
                world.TakeEvents();
                each?.Invoke();
            }
        }

        static World.SerpentTide Tide(Boss boss) => (World.SerpentTide)boss.Device;

        // An attack as it is and then nothing else of its own: every mark of its beats as it first showed, by the beat's name.
        static List<(string Beat, Hazard Mark)> Strike(World world, Boss boss, string attack, float seconds, Action each = null, bool hurt = false)
        {
            var marks = new List<(string, Hazard)>();
            var seen = new HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, attack));
            Run(world, seconds, () =>
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                foreach (var hazard in world.Hazards)
                    if (hazard.Beat != 0 && seen.Add(hazard.Id)) marks.Add((boss.Attack.BeatAt(hazard.Beat).Id, hazard));
                each?.Invoke();
            }, hurt);
            return marks;
        }

        static List<Vec2> Ground(Boss boss)
        {
            var tiles = new List<Vec2>();
            for (int x = -13; x <= 13; x++)
                for (int y = -13; y <= 13; y++)
                {
                    var at = TileMap.Center((int)MathF.Floor(boss.Home.X) + x, (int)MathF.Floor(boss.Home.Y) + y);
                    if (boss.Floor.Holds((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y))) tiles.Add(at);
                }
            return tiles;
        }

        [Test]
        public void TheWaterStandsInFromOneSideAndNothingUnmarkedMovesIt()
        {
            for (ulong seed = 1; seed <= 4; seed++)
            {
                var world = Hall(out var boss, out _, 1, seed);
                byte[] was = null;
                Strike(world, boss, "tidal_trail", 7, () =>
                {
                    if (boss.Floor == null) return;
                    var tide = Tide(boss);
                    var now = boss.Floor.Pack();
                    if (was != null && !now.SequenceEqual(was))
                        foreach (var at in Ground(boss)) Assert.AreEqual(tide.Wet(at), boss.Floor.At(at) == BossFloor.Tide, "the floor shows the water as it stands");
                    was = now;
                });
                int wet = Ground(boss).Count(at => boss.Floor.At(at) == BossFloor.Tide), all = Ground(boss).Count;
                Assert.That(wet, Is.InRange(all / 10, all * 9 / 10), "neither dry nor drowned");
            }
        }

        [Test]
        public void EveryTileTheWaterTakesOrLeavesWasMarkedFirst([Values("tail_sweep", "tidal_trail", "whirlpool", "dive", "squeeze")] string attack)
        {
            var world = Hall(out var boss, out _, 3);
            // Once for the sea of this phase to be there.
            Strike(world, boss, "water_jet", 7);
            var marked = new List<Hazard>();
            var shown = Ground(boss).ToDictionary(at => at, at => boss.Floor.At(at));
            int moved = 0;
            Strike(world, boss, attack, 7, () =>
            {
                foreach (var hazard in world.Hazards) if (hazard.Beat != 0 && !marked.Contains(hazard)) marked.Add(hazard);
                foreach (var at in shown.Keys.ToList())
                {
                    if (boss.Floor.At(at) == shown[at]) continue;
                    moved++;
                    shown[at] = boss.Floor.At(at);
                    Assert.IsTrue(marked.Any(m => m.Shape == HazardShape.Line && m.Contains(at, 0.8f)), $"{attack}: the water moved at {at} with no mark there");
                }
            });
            Assert.Greater(moved, 40, "the water has moved");
        }

        [Test]
        public void ItStaysWhereAnAttackLeftItAndTheSameAttackThenBeginsFromThere()
        {
            var world = Hall(out var boss, out _, 1);
            Strike(world, boss, "water_jet", 7);
            Tide(boss).Stand(World.SerpentTide.Ebb);
            var first = Pushes(Strike(world, boss, "tail_sweep", 5));
            float high = Tide(boss).Level;
            Assert.AreEqual(World.SerpentTide.Flood, high, 1e-3f);
            Run(world, 3);
            Assert.AreEqual(high, Tide(boss).Level, "it does not ebb by itself");
            var second = Pushes(Strike(world, boss, "tail_sweep", 5));
            Assert.AreEqual(World.SerpentTide.Ebb, Tide(boss).Level, 1e-3f);
            Assert.AreEqual(first[0].Width, second[0].Width, 1e-3f, "the same ground is given back");
        }

        static List<Hazard> Pushes(List<(string Beat, Hazard Mark)> marks) => marks.Where(m => m.Beat == "push").Select(m => m.Mark).OrderBy(m => m.ResolveTick).ToList();

        [Test]
        public void ItsTailPushesTheBrimAPartAfterAnother()
        {
            var world = Hall(out var boss, out _, 1);
            Strike(world, boss, "water_jet", 7);
            Tide(boss).Stand(World.SerpentTide.Ebb);
            // How many of the tiles between ebb and flood are wet, each time that changes.
            var wet = new List<int>();
            var pushes = Pushes(Strike(world, boss, "tail_sweep", 5, () =>
            {
                int now = Ground(boss).Count(at => boss.Floor.At(at) == BossFloor.Tide);
                if (wet.Count == 0 || wet[wet.Count - 1] != now) wet.Add(now);
            }));
            Assert.AreEqual(3, pushes.Count);
            Assert.AreEqual(4, wet.Count, "it comes in by thirds");
            for (int i = 1; i < 4; i++) Assert.Greater(wet[i], wet[i - 1] + 20);
            var aside = pushes.Select(p => Vec2.Dot(p.Position + p.Direction * (p.Size / 2) - boss.Home, p.Direction)).ToList();
            Assert.IsTrue(aside[0] < aside[1] && aside[1] < aside[2] || aside[0] > aside[1] && aside[1] > aside[2], "from one end to the other");
        }

        // The lengths of a swim in the order in which they break the water, from one end to the other.
        static List<Hazard> Lengths(List<(string Beat, Hazard Mark)> marks, string beat) =>
            marks.Where(m => m.Beat == beat).Select(m => m.Mark).OrderBy(m => m.Id).ToList();

        [Test]
        public void ItSwimsInBendsAndItsHeadGoesOverEachLengthAsThatComesUp([Values("dive:swim", "squeeze:wind", "squeeze:wind2", "whirlpool:loop", "whirlpool:loop2")] string which)
        {
            string attack = which.Split(':')[0], beat = which.Split(':')[1];
            var world = Hall(out var boss, out _, 3);
            Strike(world, boss, "water_jet", 7);
            // Where it is as each comes up.
            var was = new Dictionary<int, Vec2>();
            var lengths = Lengths(Strike(world, boss, attack, 6, () =>
            {
                foreach (var hazard in world.Hazards)
                    if (hazard.Beat != 0 && !was.ContainsKey(hazard.Id) && world.Tick >= hazard.ResolveTick - 1) was[hazard.Id] = boss.Position;
            }), beat);
            Assert.That(lengths.Count, Is.InRange(8, 12));
            float turned = 0;
            for (int i = 1; i < lengths.Count; i++)
            {
                var end = lengths[i - 1].Position + lengths[i - 1].Direction * lengths[i - 1].Size;
                Assert.Less(Vec2.Distance(end, lengths[i].Position), 1.2f, "one body: each begins where the last ended");
                turned += MathF.Acos(Math.Clamp(Vec2.Dot(lengths[i - 1].Direction, lengths[i].Direction), -1, 1));
            }
            Assert.Greater(turned, 1.5f * MathF.PI, "no straight run");
            // Its head is at the end of the last of those that come up at once; kept inside the room, where they go on into the walls.
            var over = lengths.GroupBy(l => l.ResolveTick).Select(g => g.Last()).Where(l => Vec2.Distance(l.Position + l.Direction * l.Size, boss.Home) < boss.ArenaRadius - 2.5f).ToList();
            Assert.Greater(over.Count, 1);
            foreach (var l in over) Assert.Less(Vec2.Distance(was[l.Id], l.Position + l.Direction * l.Size), 1.5f, "it is there itself");
        }

        [Test]
        public void ItsFirstCoilGoesThroughSeaAndLand()
        {
            var world = Hall(out var boss, out _, 2);
            Strike(world, boss, "water_jet", 7);
            Tide(boss).Stand(0);
            var tide = Tide(boss);
            var loop = Lengths(Strike(world, boss, "whirlpool", 1.2f), "loop");
            int wet = loop.Count(l => tide.Wet(l.Position + l.Direction * (l.Size / 2)));
            Assert.That(wet, Is.InRange(2, loop.Count - 2), "out of the water and back into it");
        }

        [Test]
        public void ItIsFastInTheWaterAndSlowOnLand()
        {
            int Moved(float level)
            {
                var world = Hall(out var boss, out var player, 1);
                Strike(world, boss, "water_jet", 7);
                Tide(boss).Stand(level);
                boss.Position = boss.Home - Tide(boss).Way * 8;
                player.Position = boss.Home + new Vec2(4, 4);
                var at = boss.Position;
                int moved = 0;
                Strike(world, boss, "water_jet", 1, () =>
                {
                    if (Vec2.Distance(at, boss.Position) > 0.02f) moved++;
                    at = boss.Position;
                });
                return moved;
            }
            int swam = Moved(20), crawled = Moved(-20);
            Assert.Greater(swam, 2);
            Assert.Greater(crawled, swam * 2, "the same way takes it longer over land");
        }

        [Test]
        public void ItsCrabsWalkAlongTheBrimAndAreLeftOnTheLandWhenTheWaterGoes()
        {
            var world = Hall(out var boss, out _, 3);
            Strike(world, boss, "water_jet", 7);
            Tide(boss).Stand(World.SerpentTide.Ebb);
            Strike(world, boss, "call_crabs", 3);
            var crabs = world.Enemies.Where(e => e.FromBoss && e.Definition.Id == "lake_crab").ToList();
            Assert.IsNotEmpty(crabs);
            float Depth(Enemy crab) => Vec2.Dot(crab.Position - boss.Home, Tide(boss).Way);
            // Nothing of its own meanwhile.
            boss.StateTicks = World.Ticks(20);
            Tide(boss).Stand(World.SerpentTide.Flood);
            // Digging through the mud to a player it goes where it will: only that takes it off its line.
            var furthest = crabs.Select(Depth).ToList();
            Run(world, 5, () => { for (int i = 0; i < crabs.Count; i++) furthest[i] = Math.Max(furthest[i], Depth(crabs[i])); });
            foreach (float depth in furthest) Assert.Greater(depth, World.SerpentTide.Flood - 1.2f, "the flood has carried it to its edge");
            Tide(boss).Stand(World.SerpentTide.Ebb);
            var was = crabs.Select(c => c.Position).ToList();
            float strayed = 0, walked = 0;
            Run(world, 3, () =>
            {
                for (int i = 0; i < crabs.Count; i++)
                {
                    var step = crabs[i].Position - was[i];
                    was[i] = crabs[i].Position;
                    if (step.Length > 0.5f) continue;
                    float off = MathF.Abs(Vec2.Dot(step, Tide(boss).Way));
                    if (Vec2.Dot(crabs[i].Position - boss.Home, Tide(boss).Way) > World.SerpentTide.Ebb + 0.5f) strayed = Math.Max(strayed, off);
                    walked += step.Length;
                }
            });
            Assert.Less(strayed, 0.05f, "left where the water left it");
            Assert.Greater(walked, 1, "sideways it goes where it likes");
        }

        [Test]
        public void TheJetComesOutOfItsMouth()
        {
            var world = Hall(out var boss, out _, 1);
            Strike(world, boss, "water_jet", 7);
            Vec2? was = null;
            var jet = Strike(world, boss, "water_jet", 1.5f, () => { if (was == null && world.Hazards.Any(h => h.Beat != 0 && world.Tick >= h.ResolveTick - 1)) was = boss.Position; });
            var first = jet.First(m => m.Beat == "hose").Mark;
            Assert.Less(Vec2.Distance(was.Value, first.Position), 5, "it has swum to where the water shoots from");
        }

        [Test]
        public void AnotherPhaseHasASeaOfItsOwn()
        {
            var world = Hall(out var boss, out var player, 1);
            Strike(world, boss, "tail_sweep", 5);
            boss.Phase = 2;
            Strike(world, boss, "water_jet", 0.2f);
            Assert.AreEqual(World.SerpentTide.Ebb, Tide(boss).Level, 1e-3f, "it begins again at the ebb");
            Assert.Less(Vec2.Dot(Tide(boss).Way, (player.Position - boss.Home).Normalized), 0, "on the player's side");
        }

        // The measures of BossBeatsTests are taken from wherever the water happens to be: here from the ebb and from the flood.
        [Test]
        public void ItIsAsHardFromTheEbbAsFromTheFlood([Values(1, 2, 3)] int phase, [Values(false, true)] bool flood)
        {
            var definition = Bosses.Staged.Find("tide_serpent");
            var lacking = new List<string>[8];
            Parallel.For(0, lacking.Length, i =>
            {
                lacking[i] = new List<string>();
                var world = Hall(out var boss, out var player, 1, (ulong)i + 1);
                var probe = new PatternProbe(world, boss, player);
                probe.Ready(phase);
                probe.Measure("water_jet");
                foreach (var attack in definition.Attacks.Where(a => a.InPhase(phase) && a.Damage > 0))
                {
                    Tide(boss).Stand(flood ? World.SerpentTide.Flood : World.SerpentTide.Ebb);
                    var r = probe.Measure(attack.Id);
                    var wrong = new List<string>();
                    if (!r.Survivable) wrong.Add("no way");
                    if (r.Thoughtless) wrong.Add("one move");
                    if (r.Grade < (r.Strong ? PatternGrade.Hard : PatternGrade.Fair)) wrong.Add("easy");
                    if (Math.Min(Math.Min(r.Ground, r.Deeds), Math.Min(r.Haste, r.Press)) <= 0) wrong.Add("a nought");
                    if (r.Rolls > 1 || r.Caught > 4) wrong.Add("too much");
                    if (r.Beats < (r.Strong ? 6 : 3) || r.Covered < (r.Strong ? 0.9f : 0.25f)) wrong.Add("narrow");
                    if (wrong.Count > 0) lacking[i].Add($"{r.Id} {i + 1} {string.Join(", ", wrong)}: {r.Covered:0.00} {r.Ground}+{r.Deeds}+{r.Haste}+{r.Press} rolls {r.Rolls} caught {r.Caught}");
                }
            });
            Assert.IsEmpty(lacking.SelectMany(l => l), string.Join("\n", lacking.SelectMany(l => l)));
        }

        // Its coils drawn shut, it lies by whoever it drew them about, in reach again, and not out at the wall.
        [Test]
        public void ItComesBackToWhomItSqueezed([Values(1ul, 3ul, 8ul)] ulong seed)
        {
            var world = Hall(out var boss, out var player, 3, seed);
            int near = 0, ticks = 0;
            Strike(world, boss, "squeeze", 7, () =>
            {
                if (boss.State != BossState.Recover) return;
                ticks++;
                if (Vec2.Distance(boss.Position, player.Position) < 6) near++;
            });
            Assert.Greater(ticks, 0);
            Assert.Greater(near, ticks / 2, "by them for most of its rest");
        }
    }
}
