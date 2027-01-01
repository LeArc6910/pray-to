using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // His two finishers (Docs/BossUltimate.md, World.HeroKyle.Ultimates.cs), in the clearing they are fought in.
    public class HeroKyleUltimateTests
    {
        const string Kyle = "hero_kyle";

        static BossAttack Attack(string id) => Bosses.Staged.Find(Kyle).Attacks.Single(a => a.Id == id);

        static Equipment Kit()
        {
            var kit = new Equipment();
            var random = new GameRandom(5, 5);
            foreach (string id in new[] { "throne_crown", "throne_cloak", "dawn_boots", "throne_signet", "unswung_sword" })
            {
                var one = Gear.Data.FindBase(id);
                kit.Equip(new LootGenerator(Gear.Data).RollItem(one, one.Level, Rarity.Common, random));
            }
            return kit;
        }

        // His own clearing, he on his feet and the fight on, in this phase.
        static World Clearing(out Boss kyle, out Player player, int phase, ulong seed = 7, int players = 1)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++) map[x, 0] = map[x, map.Height - 1] = TileType.Wall;
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find(Kyle)) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", Kit());
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            var boss = kyle = world.Bosses.Single();
            for (int i = 1; i < players; i++) world.AddPlayer("p" + i, Kit());
            foreach (var one in world.Players) one.Position = boss.Home + new Vec2(0, -5);
            world.WakeNow(boss);
            Run(world, 6);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            boss.Phase = phase;
            return world;
        }

        static List<SimEvent> Run(World world, float seconds, Action each = null, bool shielded = true)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players)
                {
                    player.Health = player.Stats.MaxHealth;
                    if (shielded) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                }
                world.Step();
                each?.Invoke();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        // Every half tile a body may stand on and still be in the fight: the clearing, its nooks, the way in, behind the
        // stubs of its walls.
        static List<Vec2> Ground(World world, Boss boss, float past = 6)
        {
            var spots = new List<Vec2>();
            for (int x = -60; x <= 60; x++)
                for (int y = -60; y <= 60; y++)
                {
                    var at = boss.Home + new Vec2(x * 0.5f, y * 0.5f);
                    if (boss.Arena.Holds(at, past) && !Collision.Overlaps(world.Map, at, World.PlayerRadius)) spots.Add(at);
                }
            return spots;
        }

        static List<Vec2> Nooks(World world, Boss boss, float apart)
        {
            var all = Ground(world, boss);
            var inside = Ground(world, boss, 0).ToHashSet();
            var nooks = new List<Vec2>();
            for (int i = 0; i < 16; i++) nooks.Add(all.OrderByDescending(s => Vec2.Dot(s - boss.Home, Vec2.FromAngle(i * MathF.PI / 8))).First());
            foreach (var s in all.Where(s => !inside.Contains(s)).Concat(inside)) if (!nooks.Any(n => Vec2.Distance(n, s) < apart)) nooks.Add(s);
            return nooks;
        }

        static List<Hazard> Falling(World world, Boss boss) =>
            world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.StartTick <= world.Tick && h.ResolveTick - world.Tick <= 1).ToList();

        static string Named(Boss boss, Hazard h) => h.Beat == 0 ? null : boss.Attack?.BeatAt(h.Beat)?.Id;

        static int Hits(IEnumerable<SimEvent> events, Boss boss, Player player) =>
            events.Count(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == boss.Id && e.Cause != 0);

        // Standing still is no way out of either, wherever it is.
        [Test]
        public void NowhereToStandThemOut([Values("flash 2", "flash 3", "last_day 3")] string which, [Values(0, 1, 2, 3)] int part)
        {
            int phase = which[which.Length - 1] - '0';
            var first = Clearing(out var one, out _, phase);
            var nooks = Nooks(first, one, 2.5f);
            Assert.Greater(nooks.Count, 40);
            for (int i = part; i < nooks.Count; i += 4)
            {
                var stand = nooks[i];
                var world = Clearing(out var boss, out var player, phase);
                player.Position = stand;
                Run(world, 0.1f, () => player.Position = stand);
                Assert.IsTrue(world.ForceAttack(boss, which.Split(' ')[0]));
                var events = Run(world, 6, () => player.Position = stand, false);
                Assert.GreaterOrEqual(Hits(events, boss, player), 1, $"at {stand - boss.Home}");
            }
        }

        // Nor does a spot stay whole while they are cut at someone who gets about: every half tile is under a blow.
        [Test]
        public void EveryHalfTileIsCutWhoeverItIsAimedAt([Values("flash 2", "flash 3", "last_day 3")] string which, [Values(1ul, 2ul, 3ul, 4ul, 5ul, 6ul)] ulong seed)
        {
            var world = Clearing(out var boss, out var player, which[which.Length - 1] - '0', seed);
            var whole = Ground(world, boss).ToHashSet();
            var ground = Ground(world, boss, 0);
            Assert.Greater(whole.Count, ground.Count);
            Assert.IsTrue(world.ForceAttack(boss, which.Split(' ')[0]));
            Run(world, 6, () =>
            {
                var falling = Falling(world, boss);
                if (falling.Count == 0) return;
                whole.RemoveWhere(s => falling.Any(h => world.StrikesAt(h, s)));
                var free = ground.Where(s => !falling.Any(h => world.StrikesAt(h, s))).ToList();
                if (free.Count > 0) player.Position = free.OrderBy(s => Vec2.Distance(s, player.Position)).First();
            });
            Assert.IsEmpty(whole.Select(s => s - boss.Home));
        }

        // There is always ground to go to, and no more on the wire than it carries, alone and with four.
        [Test]
        public void ThereIsAlwaysGroundLeftAndNoMoreThanSixteenAtOnce([Values("flash 2", "flash 3", "last_day 3")] string which, [Values(1, 4)] int players, [Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Clearing(out var boss, out var player, which[which.Length - 1] - '0', seed, players);
            var ground = Ground(world, boss, 0);
            int most = 0;
            Assert.IsTrue(world.ForceAttack(boss, which.Split(' ')[0]));
            Run(world, 6, () =>
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                var falling = Falling(world, boss);
                if (falling.Count == 0) return;
                var free = ground.Where(s => !falling.Any(h => world.StrikesAt(h, s))).ToList();
                Assert.Greater(free.Count, 20, string.Join(",", falling.Select(h => Named(boss, h) ?? "stroke")));
                foreach (var one in world.Players) one.Position = free.OrderBy(s => Vec2.Distance(s, one.Position)).First();
            });
            TestContext.WriteLine($"{which}: {most}");
            Assert.LessOrEqual(most, new HostConfig().MaxHazardsPerSnapshot);
        }

        static void Rolls(World world, Boss kyle, Player player, RollHabit way)
        {
            for (int i = 0; i < 6; i++)
            {
                player.Position = kyle.Home + new Vec2(0, -5);
                Run(world, 0.1f);
                var toward = (kyle.Position - player.Position).Normalized;
                var to = way == RollHabit.Toward ? toward : way == RollHabit.Left ? new Vec2(-toward.Y, toward.X) : way == RollHabit.Right ? new Vec2(toward.Y, -toward.X) : toward * -1;
                Assert.IsTrue(world.Roll(player.Id, to));
                // A roll comes back before the next: the third on, each waits for the one it spends.
                Run(world, World.RollChargeSeconds + 0.1f, () => { if (player.Rolling) player.Position += player.RollDirection * World.RollSpeed * World.TickSeconds; });
            }
        }

        // The straw men show it: the last cut takes the side one rolls to and the one before it the other, so the way out
        // is over to where the last but one has been.
        [Test]
        public void TheLastCutFallsTheWayOneRollsAndTheOneBeforeItOpposite([Values(RollHabit.Left, RollHabit.Right, RollHabit.Toward, RollHabit.Away)] RollHabit way)
        {
            var world = Clearing(out var boss, out var player, 2);
            boss.Phase = 1;
            Rolls(world, boss, player, way);
            boss.Phase = 2;
            player.Position = boss.Home + new Vec2(0, -5);
            Run(world, 0.1f);
            Assert.IsTrue(world.ForceAttack(boss, "flash"));
            Hazard away = null, last = null;
            Vec2 roll = default;
            Run(world, 6, () =>
            {
                player.Position = boss.Home + new Vec2(0, -5);
                away ??= world.Hazards.FirstOrDefault(h => h.Source == boss.Id && Named(boss, h) == "away");
                if (last != null) return;
                last = world.Hazards.FirstOrDefault(h => h.Source == boss.Id && Named(boss, h) == "last");
                if (last == null) return;
                Assert.AreEqual(way, boss.Habit);
                var toward = (boss.Position - player.Position).Normalized;
                roll = way == RollHabit.Toward ? toward : way == RollHabit.Left ? new Vec2(-toward.Y, toward.X) : way == RollHabit.Right ? new Vec2(toward.Y, -toward.X) : toward * -1;
            });
            Assert.IsNotNull(last);
            Assert.Greater(Vec2.Dot(last.Direction, roll), 0.95f, "the way one rolls");
            Assert.Less(Vec2.Dot(away.Direction, roll), -0.9f, "the other half first");
            Assert.IsFalse(world.StrikesAt(last, boss.Home - roll * 6), "over there it is whole");
            Assert.IsTrue(world.StrikesAt(away, boss.Home - roll * 6), "and was not, before");
            Assert.IsTrue(world.StrikesAt(last, boss.Home + roll * 6));
        }

        // Twice he rolls past her and cuts before and behind: beside where he stopped is whole, before and behind is not.
        [Test]
        public void BesideWhereHeRolledTheFloorIsWhole([Values("b", "g")] string id, [Values(1ul, 2ul, 3ul, 4ul)] ulong seed)
        {
            var world = Clearing(out var boss, out var player, 3, seed);
            Assert.IsTrue(world.ForceAttack(boss, "last_day"));
            var pair = new List<Hazard>();
            Run(world, 6, () => { if (pair.Count == 0) pair.AddRange(world.Hazards.Where(h => h.Source == boss.Id && Named(boss, h) == id)); });
            Assert.AreEqual(2, pair.Count);
            Assert.Less(Vec2.Dot(pair[0].Direction, pair[1].Direction), -0.99f);
            var from = pair[0].Position;
            var along = pair[0].Direction;
            var beside = new Vec2(-along.Y, along.X);
            foreach (int side in new[] { -1, 1 })
            {
                Assert.IsTrue(pair.Any(h => world.StrikesAt(h, from + along * (4 * side))), "before and behind");
                Assert.IsFalse(pair.Any(h => world.StrikesAt(h, from + beside * (4 * side))), "beside");
            }
        }

        // What shows it is there: some of the straw men stand to the end of it, however many the first stroke cuts down.
        [Test]
        public void AStrawManStandsWhenTheStrokeIsShown([Values(2, 3)] int phase, [Values(1ul, 2ul, 3ul, 4ul, 5ul, 6ul)] ulong seed)
        {
            var world = Clearing(out var boss, out _, phase, seed);
            Assert.IsTrue(world.ForceAttack(boss, "flash"));
            Run(world, 0.2f);
            Assert.IsTrue(world.Props.Any(p => p.Owner == boss.Id && p.Kind == PropKind.Pillar));
        }

        // Out of the way of it to the end, one brings him down with it; struck, one does not.
        [TestCase("flash", 2, World.FlashBrokenSeconds)]
        [TestCase("flash", 3, World.FlashBrokenSeconds)]
        [TestCase("last_day", 3, World.LastDayBrokenSeconds)]
        public void NobodyStruckBreaksHim(string attack, int phase, float seconds)
        {
            foreach (bool struck in new[] { false, true })
            {
                var world = Clearing(out var boss, out var player, phase);
                var ground = Ground(world, boss, 0);
                int down = 0;
                Assert.IsTrue(world.ForceAttack(boss, attack));
                Run(world, 12, () =>
                {
                    if (boss.State == BossState.Stun) down++;
                    var falling = Falling(world, boss);
                    if (falling.Count == 0) return;
                    player.Position = ground.Where(s => falling.Any(h => world.StrikesAt(h, s)) == struck).OrderBy(s => Vec2.Distance(s, player.Position)).First();
                }, false);
                if (struck) Assert.AreEqual(0, down, "struck");
                else Assert.AreEqual(World.Ticks(seconds), down, 2);
            }
        }

        // The place they are fought in is taken for lost thirteen seconds after the name (Client/WorldView.Ultimate.cs).
        [TestCase("flash")]
        [TestCase("last_day")]
        public void NeitherIsLongerThanItsPlaceStands(string attack)
        {
            var beats = Attack(attack).Beats;
            Assert.LessOrEqual(World.AnnounceSeconds + beats.Max(b => b.At + b.Tell + Math.Max(0, b.Again - 1) * b.Every), 12.9f);
            Assert.GreaterOrEqual(beats.Min(b => b.Tell), 0.8f);
        }
    }
}
