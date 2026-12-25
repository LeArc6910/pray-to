using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // His two finishers (Docs/BossUltimate.md, World.VeinEater.Ultimates.cs).
    public partial class VeinBellyTests
    {
        const float LongestFinisher = 12.6f;

        static readonly VeinOre[] AllOres = { VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal };

        static bool At(Boss boss, string attack) => boss.Attack?.Id == attack;

        // ---- burrow ----

        // Three come bare, one of each; the first to break is what the rest of it is made of, and all three if none does.
        [Test]
        public void TheVeinBrokenFirstUnderTheGroundSettlesWhatFollows([Values(VeinOre.None, VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal)] VeinOre first)
        {
            var world = Gallery(out var boss, out _, 3);
            world.ForceBreakVeins(boss);
            int most = 0;
            var bare = new HashSet<int>();
            var came = new HashSet<string>();
            Assert.IsTrue(world.ForceAttack(boss, "burrow"));
            var by = boss.Attack;
            Rest(world, boss, LongestFinisher, () =>
            {
                if (!At(boss, "burrow")) return;
                var veins = Veins(world);
                foreach (var vein in veins) bare.Add(vein.Order);
                most = Math.Max(most, veins.Count);
                if (veins.FirstOrDefault(v => v.Order == (int)first) is BossProp it) world.ForceBreak(it);
                else if (World.Cracked(boss) != VeinOre.None) Assert.IsEmpty(veins, "the others sink with it");
                foreach (var hazard in world.Hazards)
                    if (hazard.Source == boss.Id && by.BeatAt(hazard.Beat) is BossBeat beat) came.Add(beat.Id);
            });
            if (first == VeinOre.None)
            {
                Assert.AreEqual(3, most);
                CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, bare);
            }
            var wanted = by.Beats.Where(b => b.InPhase(3) && (first == VeinOre.None || World.OreOf(b) == VeinOre.None || World.OreOf(b) == first)).Select(b => b.Id);
            CollectionAssert.AreEquivalent(wanted, came);
            if (first != VeinOre.None) Assert.AreEqual(first, World.OreIn(boss), "and it is in him now");
        }

        [Test]
        public void UnderTheGroundOnlyTheVeinsCanBeStruckUntilHeComesUp()
        {
            var world = Gallery(out var boss, out var player, 2);
            world.ForceBreakVeins(boss);
            Assert.IsTrue(world.ForceAttack(boss, "burrow"));
            var by = boss.Attack;
            long up = long.MaxValue;
            bool open = false;
            Rest(world, boss, LongestFinisher, () =>
            {
                if (!At(boss, "burrow")) return;
                if (world.Hazards.FirstOrDefault(h => by.BeatAt(h.Beat)?.Id == "rise") is Hazard rise) up = rise.ResolveTick;
                if (world.Tick < up - World.Ticks(0.6f))
                {
                    Assert.IsTrue(boss.Invulnerable, "under the ground");
                    Assert.IsTrue(Veins(world).All(v => v.Breakable));
                }
                if (world.Tick >= up) open |= !boss.Invulnerable;
            });
            Assert.IsTrue(open);
            Assert.IsFalse(boss.Invulnerable, "nor is he away after it");
        }

        // Broken off at any time he is out of the ground again and none of what came bare stays.
        [Test]
        public void CutOffUnderTheGroundHeIsOutOfItAgain([Values(0.5f, 2, 4, 8, 11)] float after)
        {
            var world = Gallery(out var boss, out _, 3);
            Assert.IsTrue(world.ForceAttack(boss, "burrow"));
            Rest(world, boss, after);
            Assert.IsTrue(world.ForceAttack(boss, "claw"));
            Rest(world, boss, 0.2f);
            Assert.IsFalse(boss.Invulnerable);
            Assert.LessOrEqual(Veins(world).Count, 2, "only what stands in the hall");
        }

        // Where he comes up the ways he dug go up with him, and rocks fly the same eight ways every time.
        [Test]
        public void HisWaysGoUpWithHimAndRocksFlyTheEightWaysHisPlatesShow()
        {
            var world = Gallery(out var boss, out _, 3);
            Assert.IsTrue(world.ForceAttack(boss, "burrow"));
            var by = boss.Attack;
            var digs = new HashSet<Vec2>();
            var ways = new Dictionary<int, Hazard>();
            Hazard rise = null;
            var rocks = new Dictionary<int, Projectile>();
            Rest(world, boss, LongestFinisher, () =>
            {
                foreach (var h in world.Hazards)
                {
                    string id = h.Source == boss.Id ? by.BeatAt(h.Beat)?.Id : null;
                    if (id == "dig") digs.Add(h.Position);
                    if (id == "rise") rise = h;
                    if (id == "risebank") ways[h.Id] = h;
                }
                if (rise != null && world.Tick >= rise.ResolveTick)
                    foreach (var shot in world.Projectiles.Where(p => p.Source == boss.Id)) rocks[shot.Id] = shot;
            });
            Assert.AreEqual(5, ways.Count);
            foreach (var way in ways.Values)
            {
                Assert.AreEqual(rise.ResolveTick, way.ResolveTick);
                Assert.IsTrue(digs.Any(d => Vec2.Distance(d, way.Position) < 0.05f), "where he dug");
            }
            Assert.AreEqual(8, rocks.Count);
            for (int i = 0; i < 8; i++)
            {
                var way = Vec2.FromAngle(i * MathF.PI / 4);
                Assert.IsTrue(rocks.Values.Any(r => Vec2.Dot(r.Velocity.Normalized, way) > 0.999f), $"rock {i}");
            }
        }

        // Down he goes only when a vein was broken and it struck no more than half of them.
        [Test]
        public void HeIsBrokenInTheEarthOnlyByAVeinAndCleanFeet([Values(true, false)] bool vein, [Values(true, false)] bool struck)
        {
            var world = Gallery(out var boss, out var player, 2);
            world.ForceBreakVeins(boss);
            if (vein) world.ForceCrack(boss, VeinOre.Crystal);
            Assert.AreEqual(vein && !struck ? World.Ticks(3) : 0, Down(world, boss, player, "burrow", struck), 2);
        }

        [Test]
        public void HisMineBreaksHimWhenItStrikesNobody([Values(true, false)] bool struck)
        {
            var world = Gallery(out var boss, out var player, 3);
            Assert.AreEqual(struck ? 0 : World.Ticks(5), Down(world, boss, player, "cave_in", struck), 2);
        }

        // For how many ticks he lay broken after it, with the one in the hall standing in everything or in nothing.
        static int Down(World world, Boss boss, Player player, string attack, bool struck)
        {
            int down = 0;
            var stand = player.Position;
            Assert.IsTrue(world.ForceAttack(boss, attack));
            var by = boss.Attack;
            for (int i = 0; i < World.Ticks(19); i++)
            {
                // Hurt for real, but never felled by it.
                player.Health = 100000;
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                if (boss.Attack == by) player.Position = struck ? stand : Spared(world, boss, stand);
                world.Step();
                world.TakeEvents();
                if (boss.State == BossState.Stun) down++;
            }
            return down;
        }

        // The nearest spot of the hall that nothing about to land strikes.
        static Vec2 Spared(World world, Boss boss, Vec2 from)
        {
            var due = world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.ResolveTick - world.Tick <= 2).ToList();
            var shots = world.Projectiles.Where(p => p.Source == boss.Id).ToList();
            foreach (var at in Hall(world, boss).OrderBy(s => Vec2.Distance(s, from)))
                if (due.All(h => !world.StrikesAt(h, at)) && shots.All(s => Vec2.Distance(s.Position, at) > 1.5f)) return at;
            return from;
        }

        static List<Vec2> _hall;
        static Vec2 _hallOf;

        static List<Vec2> Hall(World world, Boss boss)
        {
            if (_hall != null && Vec2.Distance(_hallOf, boss.Home) < 0.01f) return _hall;
            _hallOf = boss.Home;
            return _hall = Ground(world, boss).Where(s => boss.Arena.Holds(s, 0)).ToList();
        }

        // ---- cave_in ----

        // The ways he dug fall in one at a time, then two together; at the last all that was never dug heaves up, and
        // each time less of what has fallen in is left to stand in.
        [Test]
        public void TheMineFallsInAsItWasDugAndAtTheLastOnlyWhatFellInIsLevel()
        {
            var world = Gallery(out var boss, out _, 3);
            world.ForceOre(boss, VeinOre.Iron);
            var safe = new Dictionary<long, bool[]>();
            var digs = new List<Vec2>();
            var falls = new Dictionary<int, Hazard>();
            var pairs = new Dictionary<int, Hazard>();
            var solid = new Dictionary<int, Hazard>();
            var seen = new HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, "cave_in"));
            var by = boss.Attack;
            void Look()
            {
                foreach (var h in world.Hazards.Where(h => h.Source == boss.Id))
                    switch (by.BeatAt(h.Beat)?.Id)
                    {
                        case "dig": if (seen.Add(h.Id)) digs.Add(h.Position); break;
                        case "fall": falls[h.Id] = h; break;
                        case "pair": pairs[h.Id] = h; break;
                        case "ironsolid": solid[h.Id] = h; break;
                        case "stormquake":
                            if (world.Tick == h.ResolveTick - 1) safe[h.ResolveTick] = digs.Select(d => !world.StrikesAt(h, d)).ToArray();
                            break;
                    }
            }
            Look();
            Rest(world, boss, LongestFinisher, Look);
            Assert.AreEqual(3 * World.SeamPieces, digs.Count, "three ways");
            bool In(int way, Vec2 at) => digs.Skip(way * World.SeamPieces).Take(World.SeamPieces).Any(d => Vec2.Distance(d, at) < 0.05f);
            var fell = falls.Values.GroupBy(f => f.ResolveTick).OrderBy(g => g.Key).ToList();
            Assert.AreEqual(3, fell.Count);
            for (int way = 0; way < 3; way++) Assert.IsTrue(fell[way].All(f => In(way, f.Position)), "as he dug them");
            var twos = pairs.Values.GroupBy(f => f.ResolveTick).OrderBy(g => g.Key).ToList();
            Assert.AreEqual(2, twos.Count);
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(twos[i].All(f => In(i, f.Position) || In(i + 1, f.Position)));
                foreach (int way in new[] { i, i + 1 }) Assert.IsTrue(twos[i].Any(f => In(way, f.Position)), $"both of them: {way}");
            }
            // Then all that is not dug.
            Assert.Greater(solid.Count, 2);
            Assert.IsTrue(digs.All(d => solid.Values.All(s => !s.Contains(d, 0))));
            Assert.AreEqual(2, safe.Count);
            var left = safe.OrderBy(s => s.Key).Select(s => s.Value.Count(ok => ok)).ToList();
            Assert.Greater(left[0], 12);
            Assert.Greater(left[1], 5, "somewhere to stand");
            Assert.Less(left[1], left[0], "and less of it");
            Rest(world, boss, 1);
            Assert.IsFalse(digs.Any(d => Dug(boss, d)), "level again");
        }

        // ---- both ----

        // Every half tile a body may stand on and still be in the fight: his three dens, the ways between them, behind
        // his heaps, and what of the way in counts with it.
        static List<Vec2> Ground(World world, Boss boss)
        {
            var spots = new List<Vec2>();
            var seen = new HashSet<(int, int)> { (0, -8) };
            var next = new Queue<(int X, int Y)>(seen);
            while (next.Count > 0)
            {
                var (x, y) = next.Dequeue();
                var at = boss.Home + new Vec2(x * 0.5f, y * 0.5f);
                if (!boss.Arena.Holds(at, 6) || Collision.Overlaps(world.Map, at, World.PlayerRadius)) continue;
                spots.Add(at);
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (seen.Add((x + dx, y + dy))) next.Enqueue((x + dx, y + dy));
            }
            return spots;
        }

        // Standing still is no way out of either, wherever it is, whatever vein is broken.
        [Test]
        public void NowhereInTheFightIsOutOfReachOfHisFinishers([Values("burrow", "cave_in")] string attack, [Values(2, 3)] int phase, [Values(VeinOre.None, VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal)] VeinOre ore)
        {
            if (attack == "cave_in" && (phase == 2 || ore == VeinOre.None)) Assert.Ignore("not his");
            var world = Gallery(out var boss, out var player, phase);
            var ground = Ground(world, boss);
            var outside = ground.Where(s => !boss.Arena.Holds(s, 0)).ToList();
            Assert.Greater(outside.Count, 50, "the way in is there to stand in");
            // One body takes the whole of it: he is after them, and every spot is asked what would have struck it.
            var struck = ground.ToDictionary(s => s, _ => 0);
            foreach (var stand in new[] { new Vec2(0, -3), new Vec2(0, 10), new Vec2(9, 4) })
            {
                var once = new HashSet<Vec2>();
                if (attack == "burrow") world.ForceCrack(boss, ore); else world.ForceOre(boss, ore);
                boss.Position = boss.Home;
                player.Position = boss.Home + stand;
                Assert.IsTrue(world.ForceAttack(boss, attack));
                var by = boss.Attack;
                var asked = new HashSet<int>();
                Rest(world, boss, LongestFinisher, () =>
                {
                    if (boss.Attack != by) return;
                    player.Position = boss.Home + stand;
                    foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.ResolveTick - world.Tick <= 1))
                        if (asked.Add(h.Id))
                            foreach (var s in ground) if (world.StrikesAt(h, s)) once.Add(s);
                });
                foreach (var s in ground) if (!once.Contains(s)) struck[s]++;
            }
            var spared = struck.Where(s => s.Value > 0).Select(s => s.Key - boss.Home).ToList();
            Assert.IsEmpty(spared, $"{spared.Count} of {ground.Count}");
        }
    }
}
