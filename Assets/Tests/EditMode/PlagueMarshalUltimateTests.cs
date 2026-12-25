using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Its two finishers (Docs/BossUltimate.md, World.PlagueMarshal.Ultimates.cs).
    public partial class PlagueMarshalTests
    {
        // The hall it has in the game, with its stubs of wall and the way in.
        static World Barracks(int phase, out Boss marshal, out Player player, ulong seed)
        {
            var definition = Bosses.Staged.Find("plague_marshal");
            var map = WorldGenerator.ArenaSample(definition.Arena.Kind, definition.Arena.Shape, seed, out var shape);
            var world = new World(map, TileMap.Center(map.Width / 2, 2), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            marshal = world.PlaceBoss(definition, shape);
            player = world.AddPlayer("a", null);
            player.Position = marshal.Home + new Vec2(0, -4);
            world.WakeNow(marshal);
            var boss = marshal;
            Bare(world, 0.2f);
            for (int i = 0; i < 100 && boss.State == BossState.Roar; i++) Bare(world, 0.1f);
            marshal.Phase = phase;
            Still(marshal);
            return world;
        }

        static void Still(Boss boss) => (boss.State, boss.StateTicks) = (BossState.Recover, World.Ticks(60));

        // Whole again every tick, so that what hurt it can be told; each: after every step.
        static void Bare(World world, float seconds, Action each = null)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) player.Health = player.Stats.MaxHealth;
                world.Step();
                world.TakeEvents();
                each?.Invoke();
            }
        }

        // By a blow: the rot underfoot only nibbles.
        static bool Hurt(Player player) => player.IsDead || player.Health < player.Stats.MaxHealth * 0.7f;

        // The finisher as it is, and nothing else of its after it.
        static void Finish(World world, Boss boss, string attack, float seconds, Action each)
        {
            Assert.IsTrue(world.ForceAttack(boss, attack));
            Bare(world, seconds, () =>
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                each();
            });
        }

        // Every half tile a body may stand on and still be in the fight: its hall, and what of the way in counts with it.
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

        static string BeatOf(Boss boss, Hazard hazard) =>
            hazard.Cause > 0 && hazard.Beat > 0 ? boss.Definition.Attacks[hazard.Cause - 1].BeatAt(hazard.Beat)?.Id ?? "" : "";

        static IEnumerable<Hazard> Landing(World world, Boss boss, string beat) =>
            world.Hazards.Where(h => h.Source == boss.Id && h.Shape != HazardShape.Wave && h.ResolveTick - world.Tick == 1 && BeatOf(boss, h).StartsWith(beat));

        static List<BossProp> Sound(World world, Boss boss) => Of(world, boss, PropKind.Cap).Where(c => !c.Lit).ToList();

        // One who sees it all coming: off whatever is about to land, by the nearest spot that is out of it.
        static void Dodge(World world, Boss boss, Player player, List<Vec2> ground)
        {
            var coming = world.Hazards.Where(h => h.Damage > 0 && !h.Safe && (h.Shape == HazardShape.Wave ? h.StartTick - world.Tick < World.Ticks(0.5f) : h.ResolveTick - world.Tick <= 1)).ToList();
            bool Bad(Vec2 at) => coming.Any(h => h.Shape == HazardShape.Wave && h.CapsSpare ? !world.CapSpares(h, at) : world.StrikesAt(h, at));
            if (coming.Count == 0 || !Bad(player.Position)) return;
            foreach (var spot in ground.OrderBy(s => Vec2.Distance(s, player.Position)))
                if (!Bad(spot))
                {
                    player.Position = spot;
                    return;
                }
        }

        // ---- No way out by standing still ----

        // In a corner, behind a stub of wall, in the doorway or in the room before it, and by any one of the caps.
        [Test]
        public void NowhereInTheFightIsOutOfReachOfTheFlood([Values(2ul, 7ul, 11ul)] ulong seed)
        {
            var bare = Barracks(3, out var stage, out _, seed);
            var ground = Ground(bare, stage);
            Assert.Greater(ground.Count(s => !stage.Arena.Holds(s, 0)), 20, "the way in is there to stand in");
            Assert.Greater(ground.Count, 600, "and the hall is");
            var felt = ground.ToDictionary(s => s, _ => 0);
            Finish(bare, stage, "rat_flood", 13, () =>
            {
                foreach (var mark in Landing(bare, stage, "boil"))
                    foreach (var stand in ground)
                        if (bare.StrikesAt(mark, stand)) felt[stand]++;
            });
            var spared = ground.Where(s => felt[s] < 3).ToList();
            Assert.That(spared.Count, Is.InRange(20, 260), "by the caps, and nowhere else");
            foreach (var stand in spared)
            {
                Assert.IsTrue(stage.Arena.Holds(stand, 0), $"at {stand - stage.Home}: never in the way in");
                var world = Barracks(3, out var boss, out var player, seed);
                Assert.IsTrue(world.ForceAttack(boss, "rat_flood"));
                bool hurt = false;
                for (int i = 0; i < World.Ticks(13) && !hurt; i++)
                {
                    player.Position = stand;
                    Bare(world, World.TickSeconds);
                    hurt = Hurt(player);
                }
                Assert.IsTrue(hurt, $"at {stand - boss.Home}");
            }
        }

        // The bloom leaves nothing out; and on the ground of a banner that was broken, the rest of it still comes.
        [Test]
        public void NowhereInTheFightIsOutOfReachOfTheBanners([Values(2, 3)] int phase, [Values(2ul, 7ul, 11ul)] ulong seed)
        {
            var bare = Barracks(phase, out var stage, out _, seed);
            var ground = Ground(bare, stage);
            var felt = new HashSet<Vec2>();
            Finish(bare, stage, "plague_banner", 9, () =>
            {
                foreach (var mark in Landing(bare, stage, "bloom")) felt.UnionWith(ground.Where(s => bare.StrikesAt(mark, s)));
            });
            Assert.AreEqual(ground.Count, felt.Count, "the bloom, with none of them broken");
            for (int broken = 0; broken < 3; broken++)
            {
                var spots = new[] { Vec2.Zero }.Concat(Enumerable.Range(0, 8).Select(i => Vec2.FromAngle(i * MathF.PI / 4) * (World.CleanReach - 0.3f)));
                foreach (var off in spots)
                {
                    var world = Barracks(phase, out var boss, out var player, seed);
                    Assert.IsTrue(world.ForceAttack(boss, "plague_banner"));
                    Bare(world, 2 * World.TickSeconds);
                    var banner = Of(world, boss, PropKind.Banner)[broken];
                    var stand = banner.Position + off;
                    if (Collision.Overlaps(world.Map, stand, World.PlayerRadius)) continue;
                    world.ForceBreak(banner);
                    bool hurt = false;
                    for (int i = 0; i < World.Ticks(8) && !hurt; i++)
                    {
                        player.Position = stand;
                        Bare(world, World.TickSeconds);
                        hurt = Hurt(player);
                    }
                    Assert.IsTrue(hurt, $"banner {broken} at {off}");
                }
            }
        }

        // ---- The banner ----

        // Clean where one was broken and nowhere else, and not shown as such before the bloom shows.
        [Test]
        public void TheBloomLeavesTheGroundOfABrokenBanner([Values(0, 1, 2)] int broken, [Values(1ul, 4ul, 9ul)] ulong seed)
        {
            var world = Barracks(2, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            Vec2 clean = default;
            int blooms = 0, tick = 0;
            Finish(world, boss, "plague_banner", 9, () =>
            {
                Dodge(world, boss, player, ground);
                if (++tick == World.Ticks(1))
                {
                    var banner = Of(world, boss, PropKind.Banner)[broken];
                    clean = banner.Position;
                    world.ForceBreak(banner);
                }
                bool shown = world.Hazards.Any(h => h.Source == boss.Id && h.CapsSpare);
                Assert.AreEqual(shown ? 1 : 0, world.Hazards.Count(h => h.Source == boss.Id && h.Safe), "the clean ground, with the bloom");
                foreach (var bloom in Landing(world, boss, "bloom"))
                {
                    blooms++;
                    foreach (var spot in ground) Assert.AreEqual(Vec2.Distance(spot, clean) > World.CleanReach, world.StrikesAt(bloom, spot));
                }
                if (tick > World.Ticks(1)) Assert.IsFalse(world.Hazards.Any(h => h.Shape == HazardShape.Blot && Vec2.Distance(h.Position, clean) < 0.05f), "its own stains are gone");
            });
            Assert.AreEqual(1, blooms);
        }

        // ---- The flood ----

        // Four stand; before every wall that comes first in its round the one its prey is nearest to is shown gnawed, and
        // it goes; the last is left. Whoever moves on in time is never touched.
        [Test]
        public void EveryRoundOfTheFloodTakesTheCapItsPreyIsBy([Values(1ul, 4ul, 9ul, 12ul)] ulong seed)
        {
            var world = Barracks(3, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            var left = new List<int>();
            var gnawed = new HashSet<int>();
            var hurts = new List<string>();
            Finish(world, boss, "rat_flood", 13, () =>
            {
                if (Hurt(player)) hurts.Add($"{world.Tick}");
                foreach (var cap in Of(world, boss, PropKind.Cap).Where(c => c.Lit && !gnawed.Contains(c.Id)))
                {
                    var wall = world.Hazards.Single(h => h.OfProp == cap.Id);
                    Assert.GreaterOrEqual(wall.StartTick - world.Tick, World.Ticks(1.5f), "shown well before it is gone");
                    Assert.IsTrue(Sound(world, boss).All(c => Vec2.Distance(c.Position, player.Position) >= Vec2.Distance(cap.Position, player.Position)), "the one its prey is nearest to");
                    Assert.Less(MathF.Abs(Vec2.Dot(cap.Position - wall.Position, new Vec2(-wall.Direction.Y, wall.Direction.X))), 0.6f, "its wall comes right over it");
                    gnawed.Add(cap.Id);
                }
                Dodge(world, boss, player, ground);
                if (!Landing(world, boss, "boil").Any()) return;
                left.Add(Of(world, boss, PropKind.Cap).Count);
                Assert.AreEqual(left[left.Count - 1], Sound(world, boss).Count, "the gnawed one is gone by then");
            });
            CollectionAssert.AreEqual(new[] { World.FloodFrom - 1, World.FloodFrom - 2, World.FloodFrom - 3 }, left);
            Assert.IsEmpty(hurts, "by a sound cap none of it is felt");
        }

        // The rats go over the one that will be left before its last walls do: no ground is free of them all along.
        [Test]
        public void TheLastCapIsRunOverBeforeItIsAllThereIs([Values(1ul, 4ul, 9ul)] ulong seed)
        {
            var world = Barracks(3, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            bool swept = false;
            Finish(world, boss, "rat_flood", 13, () =>
            {
                Dodge(world, boss, player, ground);
                foreach (var pack in Landing(world, boss, "sweep"))
                {
                    swept = true;
                    Assert.IsTrue(world.StrikesAt(pack, Sound(world, boss).Single().Position));
                    Assert.IsTrue(world.Hazards.Where(h => h.Shape == HazardShape.Wave && h.ResolveTick > world.Tick).All(h => h.StartTick > world.Tick), "before the walls set off");
                }
            });
            Assert.IsTrue(swept);
        }

        // ---- Come through ----

        [Test]
        public void ComeThroughUnhurtItLiesBrokenLongerForTheFlood([Values("plague_banner", "rat_flood")] string attack)
        {
            var world = Barracks(3, out var boss, out var player, 6);
            var ground = Ground(world, boss);
            int down = 0, tick = 0;
            Finish(world, boss, attack, 19, () =>
            {
                if (attack == "plague_banner" && ++tick == World.Ticks(1)) world.ForceBreak(Of(world, boss, PropKind.Banner)[0]);
                Dodge(world, boss, player, ground);
                if (boss.State == BossState.Stun) down++;
            });
            Assert.AreEqual(attack == "plague_banner" ? 3 : 5, down * World.TickSeconds, 0.2f);
        }

        // In a fight of its own choosing, with whatever its other blows and the heaps of rats left: each has what it needs.
        [Test]
        public void InTheFightItselfTheyHaveTheirCapsAndBanners([Values(1ul, 2ul, 3ul)] ulong seed)
        {
            var world = Barracks(1, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            var came = new HashSet<string>();
            boss.StateTicks = World.Ticks(1);
            int tick = 0;
            Bare(world, 150, () =>
            {
                Dodge(world, boss, player, ground);
                if (++tick % World.Ticks(1) == 0 && boss.Health > 20) world.DamageBoss(boss, player.Id, Math.Max(1, (int)(boss.MaxHealth / 130)), false);
                foreach (var mark in Landing(world, boss, "").ToList())
                {
                    string id = BeatOf(boss, mark);
                    if (id == "bloom") Assert.AreEqual(3, Of(world, boss, PropKind.Banner).Count);
                    else if (id.StartsWith("boil")) Assert.GreaterOrEqual(Sound(world, boss).Count, World.FloodFrom - (id[4] - '0'), id);
                    else continue;
                    came.Add(id);
                }
            });
            CollectionAssert.AreEquivalent(new[] { "bloom", "boil1", "boil2", "boil3" }, came, "both of them, whole");
        }
    }
}
