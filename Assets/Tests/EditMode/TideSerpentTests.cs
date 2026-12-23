using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The tide serpent's water (Docs/BossRemake.md 4, World.TideSerpent.cs): it stands in from one side up to a line, only
    // what is marked moves it, and it stays where an attack has left it for the next to begin from.
    public class TideSerpentTests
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

        static World.SerpentTide Tide(Boss boss) => (World.SerpentTide)boss.Device;

        // An attack as it is and then nothing else of its own: every mark of its beats as it first showed, by the beat's name.
        static List<(string Beat, Hazard Mark)> Strike(World world, Boss boss, string attack, float seconds, Action each = null)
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
            });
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
            var first = Strike(world, boss, "tail_sweep", 5).First(m => m.Beat == "turn").Mark;
            float high = Tide(boss).Level;
            Assert.AreEqual(World.SerpentTide.Flood, high, 1e-3f);
            Run(world, 3);
            Assert.AreEqual(high, Tide(boss).Level, "it does not ebb by itself");
            var second = Strike(world, boss, "tail_sweep", 5).First(m => m.Beat == "turn").Mark;
            Assert.AreEqual(World.SerpentTide.Ebb, Tide(boss).Level, 1e-3f);
            Assert.AreEqual(first.Width, second.Width, 1e-3f, "the same ground is given back");
        }

        [Test]
        public void TheTsunamiComesInFromFourWalls()
        {
            var world = Hall(out var boss, out _, 3);
            var ways = Strike(world, boss, "tsunami", 10).Where(m => m.Beat == "sea").Select(m => m.Mark.Direction).ToList();
            Assert.AreEqual(4, ways.Count);
            for (int i = 0; i < ways.Count; i++)
                for (int j = 0; j < i; j++) Assert.Less(Vec2.Dot(ways[i], ways[j]), 0.6f, "each from a wall of its own");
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
    }
}
