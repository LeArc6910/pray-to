using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Its two finishers (Docs/BossUltimate.md, World.RoyalColossus.Ultimates.cs).
    public class RoyalColossusUltimateTests
    {
        // The lair it has in the game: its hall, the way in and the room before it.
        static World Lair(int phase, out Boss boss, out Player player, ulong seed, int players = 1)
        {
            var definition = Bosses.Staged.Find("royal_colossus");
            var map = new TileMap(160, 24, TileType.Wall);
            map.AddPocket(DungeonPocket.Rows);
            var (layout, shape) = LairGenerator.Lay(map, 0, seed, definition);
            var world = new World(map, layout.Entrance, Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            boss = world.PlaceBoss(definition, shape);
            player = world.AddPlayer("a", null);
            for (int i = 1; i < players; i++) world.AddPlayer("p" + i, null);
            world.TestGround = true;
            foreach (var each in world.Players)
            {
                each.Position = boss.Home + new Vec2(0, -5);
                world.SetUndying(each.Id, true);
            }
            world.WakeNow(boss);
            var it = boss;
            for (int i = 0; i < 600 && (it.State == BossState.Dormant || it.State == BossState.Enter || it.State == BossState.Roar); i++) Run(world, World.TickSeconds);
            boss.Phase = phase;
            Run(world, World.TickSeconds);
            return world;
        }

        // By this tick's blows, for each tick begins with them whole.
        static bool Hurt(Player player) => player.Health < player.Stats.MaxHealth;

        static void Run(World world, float seconds, Action each = null)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) player.Health = player.Stats.MaxHealth;
                world.Step();
                each?.Invoke();
                world.TakeEvents();
            }
        }

        // It strikes with nothing else, and each is called every tick before the next.
        static void Strike(World world, Boss boss, string attack, float seconds, Action each)
        {
            Assert.IsTrue(world.ForceAttack(boss, attack), attack);
            Run(world, seconds, each);
        }

        // Every half tile a body may stand on and still be in the fight: its hall, and what of the way in counts with it.
        static List<Vec2> Ground(World world, Boss boss)
        {
            var spots = new List<Vec2>();
            var seen = new HashSet<(int, int)> { (0, -10) };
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

        static string BeatOf(Boss boss, Hazard hazard) =>
            hazard.Cause > 0 && hazard.Beat > 0 ? boss.Definition.Attacks[hazard.Cause - 1].BeatAt(hazard.Beat)?.Id ?? "" : "";

        static List<Hazard> Landing(World world, Boss boss) =>
            world.Hazards.Where(h => h.Source == boss.Id && h.Beat > 0 && h.ResolveTick - world.Tick == 1).ToList();

        // One who sees it all coming: onto the nearest ground nothing is about to land on.
        static void Dodge(World world, Player player, List<Vec2> ground)
        {
            var falling = world.Hazards.Where(h => h.Damage > 0 && h.ResolveTick - world.Tick <= 1).ToList();
            if (!falling.Any(h => world.StrikesAt(h, player.Position))) return;
            foreach (var spot in ground.OrderBy(s => Vec2.Distance(s, player.Position)))
                if (falling.All(h => !world.StrikesAt(h, spot)))
                {
                    player.Position = spot;
                    return;
                }
        }

        // Standing still is no way out of either: under the wall, in the doorway or in the room before it.
        [Test]
        public void NowhereInTheFightIsOutOfReachOfItsFinishers([Values("noon_bell", "time_stop")] string attack, [Values(2ul, 7ul, 11ul)] ulong seed)
        {
            var bare = Lair(3, out var stage, out var idle, seed);
            var ground = Ground(bare, stage);
            Assert.Greater(ground.Count, 1500, "its hall");
            Assert.Greater(ground.Count(s => !stage.Arena.Holds(s, 0)), 20, "and the way in is there to stand in");
            var felt = new HashSet<Vec2>();
            Strike(bare, stage, attack, 13, () =>
            {
                idle.Position = stage.Home + new Vec2(0, -5);
                foreach (var mark in Landing(bare, stage).Where(m => !BeatOf(stage, m).StartsWith("hand")))
                    foreach (var stand in ground)
                        if (bare.StrikesAt(mark, stand)) felt.Add(stand);
            });
            // What only its second hand comes to is stood on in earnest, by one of two: it is not after them alone.
            var left = ground.Where(s => !felt.Contains(s)).ToList();
            if (attack == "noon_bell") Assert.IsEmpty(left, "its tolls go all round, to the end of the way in");
            foreach (var stand in left)
            {
                var world = Lair(3, out var boss, out var player, seed, 2);
                var other = world.Players.First(p => p != player);
                Assert.IsTrue(world.ForceAttack(boss, attack));
                bool hurt = false;
                for (int i = 0; i < World.Ticks(13) && !hurt; i++)
                {
                    (player.Position, other.Position) = (stand, boss.Home + new Vec2(0, -5));
                    Run(world, World.TickSeconds);
                    hurt = Hurt(player);
                }
                Assert.IsTrue(hurt, $"{attack} at {stand - boss.Home}");
            }
        }

        [Test]
        public void NoonSparesLessWithEachActAndTheNextNumberEachToll([Values(2, 3)] int phase)
        {
            var world = Lair(phase, out var boss, out var player, 3);
            var tolls = new List<(int Hour, float Width)>();
            var ground = Ground(world, boss);
            bool hurt = false;
            Strike(world, boss, "noon_bell", 11, () =>
            {
                hurt |= Hurt(player);
                Dodge(world, player, ground);
                tolls.AddRange(Landing(world, boss).Where(h => h.Shape == HazardShape.Cone).Select(h => (World.HourAt(h.Direction * -1), h.Width)));
            });
            CollectionAssert.AreEqual(Enumerable.Range(1, 12), tolls.Select(t => t.Hour), "one, two, three");
            CollectionAssert.AreEqual(tolls.Select(t => t.Width).OrderBy(w => w), tolls.Select(t => t.Width), "never wider again");
            var spared = tolls.Select(t => 360 - t.Width).Distinct().ToList();
            Assert.AreEqual(4, spared.Count, "three acts, and noon");
            Assert.AreEqual(World.HourWide, spared[0]);
            Assert.IsFalse(hurt, "there is a way through");
        }

        // In turn, in an order rolled, and in one rolled three at a time; and each time a hand that has not stopped.
        [Test]
        public void StoppedTimeIsReadInTurnThenInAnOrderRolledThenThreeAtATime([Values(1ul, 4ul, 9ul)] ulong seed)
        {
            var world = Lair(3, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            var cogs = new List<(string Beat, int Count, Vec2 First)>();
            int hands = 0;
            bool hurt = false;
            Strike(world, boss, "time_stop", 13, () =>
            {
                hurt |= Hurt(player);
                Dodge(world, player, ground);
                var landing = Landing(world, boss);
                hands += landing.Count(h => h.Shape == HazardShape.Line);
                foreach (var act in landing.Where(h => BeatOf(boss, h).StartsWith("st")).GroupBy(h => BeatOf(boss, h)))
                    cogs.Add((act.Key, act.Count(), act.First().Position - boss.Home));
            });
            CollectionAssert.AreEqual(Enumerable.Repeat(2, 12).Concat(Enumerable.Repeat(3, 4)), cogs.Select(c => c.Count));
            CollectionAssert.AreEqual(cogs.Select(c => c.Beat).OrderBy(b => b, StringComparer.Ordinal), cogs.Select(c => c.Beat));
            Assert.AreEqual(3, hands);
            Assert.IsFalse(hurt, "there is a way through");
        }

        [Test]
        public void ItRunsDownLongerForStoppedTimeThanForNoon([Values("noon_bell", "time_stop")] string attack)
        {
            var world = Lair(3, out var boss, out var player, 6);
            var ground = Ground(world, boss);
            int down = 0, swept = 0;
            Strike(world, boss, attack, 19, () =>
            {
                Dodge(world, player, ground);
                if (boss.State != BossState.Stun) return;
                down++;
                swept += world.Hazards.Count(h => h.Source == boss.Id && h.Shape == HazardShape.Sweep);
            });
            Assert.AreEqual(attack == "noon_bell" ? World.NoonBrokenSeconds : World.StopBrokenSeconds, down * World.TickSeconds, 0.2f);
            Assert.AreEqual(0, swept, "its hands are not wound up while it is down");
        }

        // Struck in each act and it is not broken; what struck in one does not spare anyone the next.
        [Test]
        public void EachActIsABlowOfItsOwnAndOneCaughtDoesNotBreakIt([Values("noon_bell", "time_stop")] string attack)
        {
            var world = Lair(3, out var boss, out var player, 6);
            int blows = 0;
            bool down = false;
            var stand = boss.Home + new Vec2(-6, -6);
            Strike(world, boss, attack, 13, () =>
            {
                // Its hands, wound up again after it, are not of it.
                if (Hurt(player) && !world.Hazards.Any(h => h.Shape == HazardShape.Sweep)) blows++;
                player.Position = stand;
                down |= boss.State == BossState.Stun;
            });
            Assert.AreEqual(3, blows);
            Assert.IsFalse(down);
        }

        // Every mark of either is up for long enough to be read, and all of them reach the players, four of them there.
        [Test]
        public void ItsMarksAreUpLongEnoughAndFitWithFourPlayers([Values("noon_bell", "time_stop")] string attack)
        {
            var world = Lair(3, out var boss, out _, 6, 4);
            int most = 0;
            Strike(world, boss, attack, 13, () => most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id)));
            Assert.LessOrEqual(most, new HostConfig().MaxHazardsPerSnapshot);
            foreach (var beat in boss.Definition.Attacks.First(a => a.Id == attack).Beats) Assert.GreaterOrEqual(beat.Tell, 0.8f, beat.Id);
        }

        // In a fight of its own choosing both come, and to the end: neither leans on what its other blows left.
        [Test]
        public void InTheFightItselfTheyComeWhole([Values(1ul, 2ul, 3ul)] ulong seed)
        {
            var world = Lair(1, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            var landed = new Dictionary<string, int>();
            int tick = 0, phase = 1, broken = 0;
            Run(world, 170, () =>
            {
                Dodge(world, player, ground);
                if (++tick % World.Ticks(1) == 0 && boss.Health > 20) world.DamageBoss(boss, player.Id, Math.Max(1, (int)(boss.MaxHealth / 150)), false);
                if (boss.Phase != phase) (phase, broken) = (boss.Phase, broken + 1);
                if (boss.Attack == null || boss.Attack.Warning != AttackWarning.Strong) return;
                foreach (var mark in Landing(world, boss)) landed[boss.Attack.Id + BeatOf(boss, mark)] = landed.GetValueOrDefault(boss.Attack.Id + BeatOf(boss, mark)) + 1;
            });
            Assert.Greater(landed.GetValueOrDefault("noon_bellnoon"), 0);
            Assert.LessOrEqual(landed["noon_belltoll"] - landed["noon_bellnoon"], broken, "every one of them to noon, but one a new phase broke off");
            Assert.Greater(landed.GetValueOrDefault("time_stopstray_c"), 0);
            Assert.LessOrEqual(landed["time_stopstill"] - landed["time_stopstray_c"], 12, "every one of them to the last, but one still under way");
        }
    }
}
