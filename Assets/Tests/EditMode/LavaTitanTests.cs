using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The lava titan's stones (Docs/Bosses.md, World.LavaTitan.cs): what it throws stays standing, its heat burns all of
    // the hall but a strip behind each, the stones split and fly down that strip, and it bowls them too.
    public class LavaTitanTests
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
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("lava_titan")) });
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
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(4, 0);
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            // What it raised on waking has stood its time.
            Run(world, World.BoulderSeconds + 6);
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

        static World.TitanRocks Rocks(Boss boss) => (World.TitanRocks)boss.Device;

        // An attack as it is, and then nothing else of his for a good while.
        static void Strike(World world, Boss boss, string attack, float seconds, Action each = null)
        {
            Assert.IsTrue(world.ForceAttack(boss, attack));
            Run(world, seconds, () =>
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                each?.Invoke();
            });
        }

        static System.Collections.Generic.List<Hazard> Named(World world, Boss boss, string name) => world.Hazards.Where(h => IdOf(boss, h)?.StartsWith(name) == true).ToList();

        // Whether a heat now shown would burn who stands there.
        static bool Burns(World world, Boss boss, Hazard heat, Vec2 at) => heat.Contains(at, 0) && !world.TintSpares(heat, at);

        [Test]
        public void WhatItThrowsStaysStandingAndTheHeatBurnsAllButTheStripBehindEach()
        {
            var world = Hall(out var boss, out var player);
            Strike(world, boss, "slam", 1.2f);
            Assert.AreEqual(3, Rocks(boss).Stones.Count(), "three stones stand where the blow drove them up");
            var heat = Named(world, boss, "heat").Single();
            foreach (var stone in Rocks(boss).Stones)
            {
                var way = (stone.Position - heat.Position).Normalized;
                var side = new Vec2(-way.Y, way.X);
                Assert.IsFalse(Burns(world, boss, heat, stone.Position + way * 2), "behind it");
                Assert.IsFalse(Burns(world, boss, heat, stone.Position + way * (World.RockShade - 0.3f)), "far behind it too: a strip, not a ring round it");
                Assert.IsTrue(Burns(world, boss, heat, stone.Position + way * 2 + side * (World.BoulderWhole + 0.3f)), "beside the strip");
                Assert.IsTrue(Burns(world, boss, heat, stone.Position - way * 2), "before it");
            }
            Assert.AreEqual(3, world.Hazards.Count(h => h.Safe && h.ResolveTick == heat.ResolveTick), "each strip is shown");
        }

        [Test]
        public void AStoneHoldsOffTwoHeatsAndEachThrowsSplintersDownTheStripThatWasSafe()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 2;
            Strike(world, boss, "slam", 2.45f);
            Assert.AreEqual(3, Rocks(boss).Stones.Count(), "still there after one");
            Assert.IsTrue(Rocks(boss).Stones.All(s => s.Radius == World.BoulderSplit), "but split");
            var shards = Named(world, boss, "shard");
            Assert.AreEqual(3, shards.Count);
            foreach (var stone in Rocks(boss).Stones)
            {
                var way = (stone.Position - boss.Position).Normalized;
                Assert.IsTrue(shards.Any(s => s.Contains(stone.Position + way * 2, 0)), "whoever hid there has to be out again");
            }
            Run(world, 0.5f);
            var back = Named(world, boss, "heat_back").Single();
            Assert.Greater(Vec2.Distance(back.Position, boss.Position), 2, "the second breaks out elsewhere");
            foreach (var stone in Rocks(boss).Stones)
            {
                var way = (stone.Position - back.Position).Normalized;
                var side = new Vec2(-way.Y, way.X);
                Assert.IsFalse(Burns(world, boss, back, stone.Position + way * 2), "so another side of the same stone is safe");
                Assert.IsTrue(Burns(world, boss, back, stone.Position + way * 2 + side * (World.BoulderSplit + 0.3f)), "and less of it");
            }
            Run(world, 1.6f);
            Assert.IsEmpty(Rocks(boss).Stones, "the second takes it down");
        }

        // How far off the way of one the other is (degrees).
        static float Apart(Vec2 a, Vec2 b) => MathF.Acos(Math.Clamp(Vec2.Dot(a.Normalized, b.Normalized), -1, 1)) * 180 / MathF.PI;

        static System.Collections.Generic.List<Hazard> Crusts(World world) => world.Hazards.Where(h => h.Shape == HazardShape.Rock).ToList();

        static System.Collections.Generic.List<Hazard> Molten(World world) => world.Hazards.Where(h => h.Shape == HazardShape.Lava).ToList();

        [Test]
        public void WhatItPoursOutCoolsIntoCrustsThatTheNextPouringLeavesDry([Values(1, 3)] int phase)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = phase;
            var first = new System.Collections.Generic.Dictionary<int, Hazard>();
            var between = new System.Collections.Generic.Dictionary<int, Hazard>();
            Strike(world, boss, "fire_wave", 2.25f, () =>
            {
                foreach (var flow in Named(world, boss, "flow")) (IdOf(boss, flow) == "flow" ? first : between)[flow.Id] = flow;
            });
            Assert.AreEqual(9, first.Count, "three streams of three pieces");
            Assert.AreEqual(9, between.Count);
            foreach (var stream in first.Values.GroupBy(f => (int)MathF.Round(f.Direction.Angle * 100)))
            {
                var pieces = stream.OrderBy(f => f.ResolveTick).ToList();
                Assert.AreEqual(3, pieces.Count);
                for (int i = 1; i < 3; i++)
                {
                    Assert.Greater(Vec2.Distance(pieces[i].Position, boss.Position), Vec2.Distance(pieces[i - 1].Position, boss.Position) + 2, "it runs on away from it and never comes back");
                    Assert.Greater(pieces[i].Width, pieces[i - 1].Width, "wider as it goes");
                }
            }
            var crusts = Crusts(world);
            Assert.AreEqual(3, crusts.Count, "cooled where the first ran");
            foreach (var crust in crusts)
                for (float along = 6.5f; along < crust.Size; along += 0.5f)
                {
                    var at = crust.Position + crust.Direction * along;
                    Assert.IsTrue(first.Values.Any(f => f.Contains(at, 0)));
                    Assert.IsFalse(between.Values.Any(f => f.Contains(at, World.PlayerRadius)), "and the next runs past it");
                }
        }

        [Test]
        public void ACrustItStokesRunsAgainWhileThoseOfTheNextPouringHaveCooled()
        {
            var world = Hall(out var boss, out var player);
            Strike(world, boss, "fire_wave", 3.55f);
            Assert.AreEqual(3, Named(world, boss, "glow").Count);
            Assert.AreEqual(6, Crusts(world).Count, "six, all cooled, and three of them about to glow");
            Run(world, 0.2f);
            var molten = Molten(world);
            var dry = Crusts(world);
            Assert.AreEqual(3, molten.Count);
            Assert.AreEqual(3, dry.Count);
            Assert.IsTrue(molten.All(m => dry.All(d => Vec2.Dot(m.Direction, d.Direction) < 0.9f)), "one's way out is onto the later ones");
            Run(world, World.MeltedSeconds);
            Assert.IsEmpty(Molten(world), "and they cool again");
        }

        [Test]
        public void ACrustMeltsUnderAHeatButNotWhereAStoneKeepsItOff()
        {
            var world = Hall(out var boss, out var player);
            Strike(world, boss, "slam", 1.2f);
            var heat = Named(world, boss, "heat").Single();
            var stone = Rocks(boss).Stones.First();
            var way = (stone.Position - heat.Position).Normalized;
            Rocks(boss).Crust(stone.Position + way * 3, 1, 8);
            Rocks(boss).Crust(stone.Position - way * 3, 1, 8);
            while (world.Hazards.Contains(heat)) Run(world, 0.05f);
            Assert.IsTrue(Crusts(world).Single().Contains(stone.Position + way * 3, 0), "dry in the shade");
            Assert.IsTrue(Molten(world).Single().Contains(stone.Position - way * 3, 0), "molten in the open");
        }

        [Test]
        public void LavaRunsDownFromEachStoneThatFellAtWhoeverItIsAfter([Values(2, 3)] int phase)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = phase;
            var stones = new System.Collections.Generic.HashSet<Vec2>();
            var flows = new System.Collections.Generic.Dictionary<int, Hazard>();
            Strike(world, boss, "meteor", 3.7f, () =>
            {
                foreach (var stone in Rocks(boss).Stones) stones.Add(stone.Position);
                foreach (var flow in Named(world, boss, "flow"))
                {
                    flows[flow.Id] = flow;
                    Assert.IsTrue(flow.Contains(player.Position, World.PlayerRadius), "at them");
                }
            });
            Assert.AreEqual(3, stones.Count);
            Assert.AreEqual(3, flows.Count);
            foreach (var stone in stones) Assert.AreEqual(1, flows.Values.Count(f => Vec2.Distance(f.Position, stone) < 0.05f), "one out of each");
        }

        [Test]
        public void TheRiftsStonesAreBowledAndTheirShadeIsWhereTheyCameToRest()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 2;
            var from = new System.Collections.Generic.Dictionary<int, Vec2>();
            Hazard heat = null;
            Assert.IsTrue(world.ForceAttack(boss, "rift"));
            Run(world, 12, () =>
            {
                if (heat != null) return;
                foreach (var stone in Rocks(boss).Stones) if (!from.ContainsKey(stone.Id)) from[stone.Id] = stone.Position;
                heat = Named(world, boss, "heat").FirstOrDefault();
                if (heat == null) return;
                Assert.IsNotEmpty(from);
                foreach (var stone in Rocks(boss).Stones)
                {
                    Assert.Greater(Vec2.Distance(stone.Position, from[stone.Id]), 1, "elsewhere than it fell");
                    var way = (stone.Position - heat.Position).Normalized;
                    Assert.IsFalse(Burns(world, boss, heat, stone.Position + way * 2));
                }
            });
            Assert.IsNotNull(heat);
        }

        [Test]
        public void TheCrossShutsNoOneInTwiceButLeavesItsLongCracksMoltenSaveWhereOthersCrossThem([Values(2, 3)] int phase)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = phase;
            var marks = new System.Collections.Generic.Dictionary<int, (string Id, Hazard Mark)>();
            var banks = new System.Collections.Generic.Dictionary<int, Hazard>();
            Strike(world, boss, "lava_cross", 6, () =>
            {
                foreach (var hazard in world.Hazards)
                {
                    if (hazard.Shape == HazardShape.Lava) banks[hazard.Id] = hazard;
                    else if (IdOf(boss, hazard) is string id) marks[hazard.Id] = (id, hazard);
                }
            });
            System.Collections.Generic.List<Hazard> Of(string id) => marks.Values.Where(m => m.Id == id).Select(m => m.Mark).ToList();
            var wells = Of("well");
            var bars = Of("bars");
            Assert.AreEqual(2, wells.Count, "one well of cracks");
            Assert.AreEqual(2, bars.Count);
            var stones = Of("boulder");
            Assert.AreEqual(4, stones.Count);
            Assert.IsTrue(wells.Concat(bars).All(l => stones.Count(s => Vec2.Distance(s.Position, l.Position) < 0.05f) == 1), "each runs down from a stone of its own");
            Assert.AreEqual(phase == 3 ? 5 : 4, marks.Values.Where(m => m.Mark.Shape == HazardShape.Line).Select(m => m.Mark.ResolveTick).Distinct().Count(), "then between them, beyond them, and between them again");
            Assert.That(banks.Count, Is.InRange(4, World.MaxPools));
            var bridges = Of("bridge");
            Assert.AreEqual(4, bridges.Count, "a way over at every crossing");
            foreach (var bridge in bridges)
            {
                Assert.IsFalse(banks.Values.Any(b => b.Contains(bridge.Position, 0)), "not molten there");
                Assert.IsTrue(wells.Any(w => w.Contains(bridge.Position, 0)) && bars.Any(b => b.Contains(bridge.Position, 0)));
            }
            var surge = Of("surge").Single();
            var spills = Of("spill");
            Assert.AreEqual(2, spills.Count);
            Assert.IsTrue(spills.All(s => s.ResolveTick > surge.ResolveTick));
            var between = (wells[0].Position + wells[1].Position) / 2 + wells[0].Direction * 17;
            Assert.IsTrue(surge.Contains(between, 0) && spills.All(s => !s.Contains(between, 0)), "out from between them, then back");
            foreach (var bridge in bridges)
                Assert.IsTrue(surge.Contains(bridge.Position, 0) || spills.Any(s => s.Contains(bridge.Position, 0)), "and no waiting it out on a crossing");
        }

        [Test]
        public void ItBowlsItsStonesAtWhoeverItIsAfter()
        {
            var world = Hall(out var boss, out var player);
            Strike(world, boss, "charge", 3.05f);
            var before = Rocks(boss).Stones.ToDictionary(s => s.Id, s => s.Position);
            var rolls = Named(world, boss, "roll");
            Assert.IsNotEmpty(before);
            Assert.AreEqual(before.Count, rolls.Count, "every one that stands");
            foreach (var roll in rolls)
                Assert.IsTrue(roll.Contains(player.Position, 0), "at them");
            Run(world, 0.8f);
            Assert.IsTrue(Rocks(boss).Stones.All(s => before.TryGetValue(s.Id, out var at) && Vec2.Distance(at, s.Position) > 1), "and they stand where they came to rest");
            Assert.IsTrue(Rocks(boss).Stones.All(s => Vec2.Distance(s.Position, boss.Home) < boss.ArenaRadius), "inside the hall");
        }

        [Test]
        public void NoMoreMarksAreUpThanTheWireCarriesTheStripsAndSplintersCountedToo([Values("slam", "fire_wave", "meteor", "fire_rain", "rift", "charge", "eruption", "lava_cross")] string attack)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = attack == "charge" ? 2 : 3;
            int most = 0, stones = 0;
            Strike(world, boss, attack, 10, () =>
            {
                most = Math.Max(most, world.Hazards.Count);
                stones = Math.Max(stones, Rocks(boss).Stones.Count());
            });
            TestContext.Out.WriteLine($"{attack} {most} marks, {stones} stones");
            Assert.That(most, Is.LessThanOrEqualTo(new HostConfig().MaxHazardsPerSnapshot));
            Assert.That(stones, Is.LessThanOrEqualTo(World.MostBoulders));
        }

        [Test]
        public void TheHolesOfItsRingsFillWithFireRightAcross()
        {
            var world = Hall(out var boss, out var player);
            var hoops = new System.Collections.Generic.HashSet<Vec2>();
            var filled = new System.Collections.Generic.List<Hazard>();
            Strike(world, boss, "magma_ring", 5, () =>
            {
                foreach (var hoop in Named(world, boss, "hoop").Concat(Named(world, boss, "turned"))) hoops.Add(hoop.Position);
                filled.AddRange(Named(world, boss, "fill").Concat(Named(world, boss, "refill")));
            });
            Assert.AreEqual(8, hoops.Count, "four rings, and four more turned");
            foreach (var hole in hoops) Assert.IsTrue(filled.Any(h => h.Contains(hole, 0)), "nowhere to stand still in one");
        }

        [Test]
        public void TheRiftsStonesComeRightAfterTheLastOfItsCrosses([Values(2, 3)] int phase)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = phase;
            var stones = new System.Collections.Generic.HashSet<int>();
            long last = 0, first = 0;
            Assert.IsTrue(world.ForceAttack(boss, "rift"));
            Run(world, 6, () =>
            {
                if (boss.Attack?.Id != "rift") return;
                foreach (var hazard in world.Hazards)
                    if (hazard.Beat == 0 && hazard.Shape == HazardShape.Ring) last = Math.Max(last, hazard.ResolveTick);
                foreach (var stone in Named(world, boss, "boulder"))
                    if (stones.Add(stone.Id) && first == 0) first = world.Tick;
            });
            Assert.AreEqual(3, stones.Count, "not three for every repeat");
            Assert.That((first - last) / (float)World.TicksPerSecond, Is.InRange(0f, 0.6f), "and no rest between");
        }

        [Test]
        public void AHeatOverAnAttackThatCracksTheGroundLeavesNoCrackOverTheWholeHall()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 2;
            float widest = 0;
            Strike(world, boss, "rift", 7, () => widest = Math.Max(widest, world.Hazards.Where(h => h.Shape == HazardShape.Crack && h.Width <= 0).Select(h => h.Size).DefaultIfEmpty(0).Max()));
            Assert.AreEqual(0, widest);
        }

        // ---- Its finishers (Docs/BossUltimate.md 5) ----

        static readonly System.Collections.Generic.List<Vec2> HalfTiles = Enumerable.Range(0, 1600).Select(n => new Vec2(n % 40 / 2f - 9.75f, n / 40 / 2f - 9.75f)).ToList();

        // Every half tile of the hall.
        static System.Collections.Generic.List<Vec2> FloorOf(Boss boss) => HalfTiles.Select(t => boss.Home + t).Where(spot => boss.Arena.Holds(spot, 0)).ToList();

        [Test]
        public void ItsFinishersAreToldOfAndItFallsWhenNobodyDoes()
        {
            var titan = Bosses.Staged.Find("lava_titan");
            foreach (var (id, down) in new[] { ("rift", World.RiftBrokenSeconds), ("fire_rain", World.EruptionBrokenSeconds) })
            {
                var attack = titan.Attacks.Single(a => a.Id == id);
                Assert.IsTrue(attack.Beats.All(b => b.Tell >= 0.8f), id);
                var rule = World.UltimateOf("lava_titan", id);
                Assert.IsNotNull(rule, id);
                Assert.AreEqual(down, rule.DownSeconds, id);
                Assert.IsTrue(attack.Beats.Any(b => b.Id == rule.Last), id);
                Assert.IsTrue(rule.Anew.All(beat => attack.Beats.Any(b => b.Id == beat)), id);
            }
        }

        // Out of all of it, the titan is down for so long; caught by one of its marks, it is not.
        [TestCase("rift", 2, null, World.RiftBrokenSeconds)]
        [TestCase("rift", 3, null, World.RiftBrokenSeconds)]
        [TestCase("rift", 2, "heat_under", 0f)]
        [TestCase("fire_rain", 3, null, World.EruptionBrokenSeconds)]
        [TestCase("fire_rain", 3, "flood_two", 0f)]
        public void WithNobodyCaughtItIsTheTitanThatFalls(string id, int phase, string by, float seconds)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = phase;
            var attack = boss.Definition.Attacks.Single(a => a.Id == id);
            var floor = FloorOf(boss).Where(spot => boss.Arena.Holds(spot, 1)).ToList();
            int down = 0;
            Assert.IsTrue(world.ForceAttack(boss, id));
            for (int i = 0; i < World.Ticks(20); i++)
            {
                if (boss.State == BossState.Recover && boss.RepeatsLeft == 0) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(2));
                if (boss.State == BossState.Stun) down++;
                var soon = world.Hazards.Where(h => h.Source == boss.Id && !h.Safe && h.Shape != HazardShape.Rock && h.ResolveTick - world.Tick <= World.Ticks(0.25f)).ToList();
                bool Hit(Hazard h, Vec2 spot) => h.Contains(spot, World.PlayerRadius + 0.05f) && !world.TintSpares(h, spot);
                bool Clear(Vec2 spot) => soon.All(h => !Hit(h, spot));
                var mark = by == null ? null : world.Hazards.FirstOrDefault(h => h.Source == boss.Id && h.Beat > 0 && !h.Safe && attack.BeatAt(h.Beat)?.Id == by);
                if (mark != null) player.Position = floor.First(spot => Hit(mark, spot));
                else if (!Clear(player.Position)) player.Position = floor.First(Clear);
                player.HolyShield = 0;
                player.Health = 1000000;
                world.Step();
                world.TakeEvents();
            }
            Assert.AreEqual(World.Ticks(seconds), down, 2);
        }

        [Test]
        public void EveryHeatTheRiftsStonesHoldOffChipsThemAndTheirShade([Values(2, 3)] int phase)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = phase;
            var shades = new System.Collections.Generic.List<(string Beat, float Room, int Count, float Wide)>();
            var seen = new System.Collections.Generic.HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, "rift"));
            Run(world, 12, () =>
            {
                if (boss.Attack?.Id != "rift") return;
                foreach (var heat in Named(world, boss, "heat").Where(h => !h.Safe && seen.Add(h.Id)).ToList())
                {
                    var strips = world.Hazards.Where(h => h.Safe && h.ResolveTick == heat.ResolveTick).ToList();
                    Assert.IsNotEmpty(strips, "some shade is left");
                    shades.Add((IdOf(boss, heat), strips.Max(s => s.Size * s.Width), strips.Count, strips.Max(s => s.Width)));
                    Assert.IsTrue(FloorOf(boss).Any(spot => !Burns(world, boss, heat, spot)), "and someone fits in it");
                }
            });
            CollectionAssert.AreEqual(new[] { "heat", "heat_under", "heat_last" }, shades.Select(s => s.Beat).Distinct().ToList());
            var room = shades.GroupBy(s => s.Beat).Select(g => g.First()).ToList();
            Assert.Less(room[1].Room, room[0].Room * 0.7f);
            Assert.Less(room[2].Room, room[1].Room * 0.7f);
            Assert.Less(room[2].Wide, 3 * World.PlayerRadius * 2 + 0.5f, "no room for three abreast in the last");
        }

        [Test]
        public void OnlyTheNewestCrustStandsOutOfTheEruptionsLava()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 3;
            var fell = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.HashSet<Vec2>>();
            var floods = new System.Collections.Generic.List<string>();
            var seen = new System.Collections.Generic.HashSet<int>();
            var before = new[] { ("flood", "fall"), ("flood_two", "fall_two"), ("flood_last", "fall_last") }.ToDictionary(p => p.Item1, p => p.Item2);
            int most = 99;
            Assert.IsTrue(world.ForceAttack(boss, "fire_rain"));
            Assert.IsEmpty(Rocks(boss).Stones, "its crater swallowed what stood");
            Run(world, 11, () =>
            {
                if (boss.Attack?.Id != "fire_rain") return;
                foreach (var fall in Named(world, boss, "fall"))
                {
                    if (!fell.TryGetValue(IdOf(boss, fall), out var at)) fell[IdOf(boss, fall)] = at = new System.Collections.Generic.HashSet<Vec2>();
                    at.Add(fall.Position);
                }
                foreach (var flood in Named(world, boss, "flood").Where(h => !h.Safe && seen.Add(h.Id)).ToList())
                {
                    string id = IdOf(boss, flood);
                    floods.Add(id);
                    foreach (var (beat, spots) in fell.Select(p => (p.Key, p.Value)))
                        foreach (var at in spots.Where(at => beat == before[id] || fell[before[id]].All(crust => Vec2.Distance(crust, at) > 2.6f)))
                            Assert.AreEqual(beat != before[id], Burns(world, boss, flood, at), $"{beat} under {id}");
                    int left = fell[before[id]].Count;
                    Assert.Less(left, most, "fewer of them every time");
                    most = left;
                }
            });
            CollectionAssert.AreEqual(new[] { "flood", "flood_two", "flood_last" }, floods);
        }

        // The hall is no round one: from wherever a heat breaks out, no corner of it is left out.
        [Test]
        public void ItsHeatsAndFloodsReachEveryTileOfTheHall([Values("rift", "fire_rain")] string id)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 3;
            var floor = FloorOf(boss);
            player.Position = floor.OrderByDescending(spot => Vec2.Distance(spot, boss.Home)).First(spot => boss.Arena.Holds(spot, 0.6f));
            var seen = new System.Collections.Generic.HashSet<int>();
            int heats = 0;
            Assert.IsTrue(world.ForceAttack(boss, id));
            Run(world, 12, () =>
            {
                if (boss.Attack?.Id != id) return;
                foreach (var heat in world.Hazards.Where(h => !h.Safe && h.Size >= 20 && (IdOf(boss, h)?.StartsWith("heat") == true || IdOf(boss, h)?.StartsWith("flood") == true) && seen.Add(h.Id)).ToList())
                {
                    heats++;
                    Assert.IsEmpty(floor.Where(spot => !heat.Contains(spot, 0)).ToList());
                }
            });
            Assert.AreEqual(3, heats);
        }

        // The fight goes on past the hall (ArenaMargin): neither the doorway nor any one spot in it is a way to sit them out,
        // and all three heats and floods come as far as anyone may stand.
        [Test]
        public void NobodyStandsStillThroughItsFinishersInTheHallOrItsDoorway([Values("rift", "fire_rain")] string id)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 3;
            world.TestGround = true;
            world.SetUndying(player.Id, true);
            var spots = new System.Collections.Generic.List<Vec2>();
            for (int y = -26; y <= 26; y++)
                for (int x = -26; x <= 26; x++)
                {
                    var at = boss.Home + new Vec2(x, y);
                    // Every tile outside, one in twelve inside.
                    if (!boss.Arena.Holds(at, 6) || boss.Arena.Holds(at, 0) && (x + 26 + (y + 26) * 5) % 12 != 0) continue;
                    if (!Collision.Overlaps(world.Map, at, World.PlayerRadius * 0.8f) && !world.BadGround(at)) spots.Add(at);
                }
            Assert.Greater(spots.Count(spot => !boss.Arena.Holds(spot, 0)), 10);
            Assert.Greater(spots.Count(spot => boss.Arena.Holds(spot, 0)), 50);
            string name = id == "rift" ? "heat" : "flood";
            foreach (var spot in spots)
            {
                boss.State = BossState.Recover;
                for (int i = 0; i < World.Ticks(12) && (i < 20 || world.Hazards.Any(h => h.Source == boss.Id)); i++)
                {
                    player.Position = spot;
                    boss.StateTicks = World.Ticks(60);
                    world.Step();
                    world.TakeEvents();
                }
                boss.Position = boss.Home;
                Assert.IsTrue(world.ForceAttack(boss, id));
                var struck = new System.Collections.Generic.List<string>();
                for (int i = 0; i < World.Ticks(24); i++)
                {
                    if (boss.State == BossState.Recover && boss.RepeatsLeft == 0 && !boss.RepeatNext && !world.StepsToCome(boss) && !world.Hazards.Any(h => h.Source == boss.Id && h.Damage > 0 && !h.Lingers)) break;
                    player.Position = spot;
                    player.Health = player.Stats.MaxHealth;
                    foreach (var hazard in world.Hazards)
                        if (hazard.Damage > 0 && !hazard.Safe && hazard.ResolveTick == world.Tick + 1 && world.StrikesAt(hazard, spot)) struck.Add(IdOf(boss, hazard) ?? "");
                    world.Step();
                    world.TakeEvents();
                }
                Assert.GreaterOrEqual(struck.Count, 4, $"{id} at {spot - boss.Home}: {string.Join(", ", struck)}");
                if (!boss.Arena.Holds(spot, 0)) Assert.AreEqual(3, struck.Count(beat => beat.StartsWith(name)), $"{id} at {spot - boss.Home}: {string.Join(", ", struck)}");
            }
        }

        // The lava runs out of its feet at whoever it is after, between one flood and the next.
        [Test]
        public void TheEruptionsVeinsRunFromItsFeetAtWhoeverItIsAfter()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 3;
            var seen = new System.Collections.Generic.HashSet<int>();
            var veins = new System.Collections.Generic.List<string>();
            Assert.IsTrue(world.ForceAttack(boss, "fire_rain"));
            Run(world, 12, () =>
            {
                if (boss.Attack?.Id != "fire_rain") return;
                foreach (var vein in world.Hazards.Where(h => IdOf(boss, h)?.StartsWith("vein") == true && seen.Add(h.Id)).ToList())
                {
                    veins.Add(IdOf(boss, vein));
                    Assert.AreEqual(HazardShape.Line, vein.Shape);
                    Assert.IsTrue(vein.Contains(player.Position, 0));
                    Assert.IsTrue(vein.Contains(boss.Position + (player.Position - boss.Position).Normalized * 18, 0));
                }
            });
            CollectionAssert.AreEqual(new[] { "vein", "vein_two", "vein_last" }, veins);
        }

        // A charge ends wherever it ends, over the lava too; his last phase, which has none, begins in the middle of his isle.
        [TestCase(2, false)]
        [TestCase(3, true)]
        public void HeComesHomeToBeginHisLastPhase(int phase, bool home)
        {
            var world = Hall(out var boss, out var player);
            player.Position = boss.Home + new Vec2(0, -5);
            var left = boss.Home + new Vec2(12, 3);
            boss.Position = boss.LastPosition = left;
            boss.Phase = phase - 1;
            boss.Health = boss.MaxHealth * (phase == 2 ? 0.55f : 0.2f);
            world.Hurt(boss, player, 1);
            bool roared = false;
            float fastest = 0;
            var was = boss.Position;
            Run(world, 6, () =>
            {
                if (boss.State != BossState.Roar) { was = boss.Position; return; }
                if (!roared)
                {
                    roared = true;
                    var mark = world.Hazards.Last(h => h.Source == boss.Id && h.Beat == 0 && h.Shape == HazardShape.Circle && h.Damage > 0);
                    Assert.Less(Vec2.Distance(mark.Position, home ? boss.Home : left), 0.6f, "it is marked where he will be");
                }
                fastest = Math.Max(fastest, Vec2.Distance(was, boss.Position));
                was = boss.Position;
                if (boss.StateTicks <= 1) Assert.Less(Vec2.Distance(boss.Position, home ? boss.Home : left), 0.6f);
            });
            Assert.IsTrue(roared);
            Assert.AreEqual(phase, boss.Phase);
            Assert.Less(fastest, 1, "walked, not thrown there");
        }
    }
}
