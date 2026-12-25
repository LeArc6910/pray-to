using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // His two finishers (Docs/BossUltimate.md, World.OldDemonKing.Ultimates.cs).
    public partial class OldDemonKingTests
    {
        // In this phase, with the hall it is fought in: the corridor of the second, the broken mirror of the third.
        static World Dreaming(out Boss boss, out Player player, int phase, ulong seed = 7, int players = 1)
        {
            var world = Lair(out boss, out player, out _, players, seed);
            var king = boss;
            Quiet(world, king);
            for (int p = 2; p <= phase; p++)
            {
                king.Phase = p;
                Run(world, World.DreamShake * 1.5f, () => { king.State = BossState.Recover; Hold(king); });
            }
            player.Position = king.Home + new Vec2(0, phase == 2 ? -4 : -9);
            Run(world, 0.2f, () => Hold(king));
            return world;
        }

        // Every half tile a body may stand on and still be in the fight: the hall, its corners and what is left between its
        // holes, the way in, behind the stubs of its walls.
        static List<Vec2> Ground(World world, Boss boss, float past = 6)
        {
            var spots = new List<Vec2>();
            int far = 60;
            for (int x = -far; x <= far; x++)
                for (int y = -far; y <= far; y++)
                {
                    var at = boss.Home + new Vec2(x * 0.5f, y * 0.5f);
                    if (boss.Arena.Holds(at, past) && !Collision.Overlaps(world.Map, at, World.PlayerRadius) && !world.BadGround(at)) spots.Add(at);
                }
            return spots;
        }

        static string Named(Boss boss, Hazard h) => h.Beat == 0 ? null : boss.Attack?.BeatAt(h.Beat)?.Id;

        static List<Hazard> Falling(World world, Boss boss) =>
            world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.StartTick <= world.Tick && h.ResolveTick - world.Tick <= 1).ToList();

        // Far apart enough to be few, and all of the odd ones: the outermost each way, and past the hall.
        static List<Vec2> Nooks(World world, Boss boss)
        {
            var all = Ground(world, boss);
            var inside = Ground(world, boss, 0).ToHashSet();
            var nooks = new List<Vec2>();
            for (int i = 0; i < 16; i++) nooks.Add(all.OrderByDescending(s => Vec2.Dot(s - boss.Home, Vec2.FromAngle(i * MathF.PI / 8))).First());
            foreach (var s in all.Where(s => !inside.Contains(s)).Concat(inside)) if (!nooks.Any(n => Vec2.Distance(n, s) < 3.5f)) nooks.Add(s);
            return nooks;
        }

        // Standing still is no way out of the crown, wherever it is.
        [Test]
        public void NowhereToStandOutTheCrown([Values(2, 3)] int phase)
        {
            var first = Dreaming(out var one, out _, phase);
            var nooks = Nooks(first, one);
            Assert.Greater(nooks.Count, 20);
            foreach (var stand in nooks)
            {
                var world = Dreaming(out var boss, out var player, phase);
                player.Position = stand;
                Run(world, 0.2f, () => { Hold(boss); player.Position = stand; });
                Assert.IsTrue(world.ForceAttack(boss, "mirror_crown"));
                int acts = 0;
                var events = Run(world, 12, () => { player.Position = stand; }, false);
                acts = events.Count(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == boss.Id && e.Cause != 0);
                Assert.GreaterOrEqual(acts, 3, $"at {stand - boss.Home}: each time of it");
            }
        }

        // Nor is there any light to stand in three nights through: every spot is dark in one of them, and the dark goes to
        // the last corner of the hall and past it.
        [Test]
        public void NowhereToStandOutTheNights([Values(1ul, 2ul, 3ul, 4ul, 5ul, 6ul, 7ul, 8ul)] ulong seed)
        {
            var world = Dreaming(out var boss, out var player, 3, seed);
            var ground = Ground(world, boss);
            Assert.Greater(ground.Count, 800);
            var lit = ground.ToDictionary(s => s, _ => new HashSet<int>());
            var nights = new HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, "dawn"));
            Run(world, 11, () =>
            {
                if (world.EyeOfCuts() is Vec2 light) player.Position = light;
                foreach (var night in Falling(world, boss).Where(h => h.Night))
                {
                    nights.Add(night.Group);
                    foreach (var stand in ground)
                        if (!world.StrikesAt(night, stand)) lit[stand].Add(night.Group);
                }
            });
            Assert.AreEqual(3, nights.Count);
            foreach (var stand in ground) Assert.LessOrEqual(lit[stand].Count, 1, $"at {stand - boss.Home}");
        }

        // The hall breaks a half at a time: no spot is spared by both, the first is gone before the second falls, and there is
        // time between them for a walk over the crack and no more.
        [Test]
        public void TheHallBreaksAHalfAtATimeAndNoSpotIsSparedByBoth([Values(2, 3)] int phase, [Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Dreaming(out var boss, out _, phase, seed);
            var ground = Ground(world, boss);
            var struck = new Dictionary<string, List<Vec2>>();
            var fell = new Dictionary<string, long>();
            Assert.IsTrue(world.ForceAttack(boss, "mirror_crown"));
            Run(world, 12, () =>
            {
                foreach (var half in Falling(world, boss).Where(h => Named(boss, h) is "split" or "other"))
                {
                    struck[Named(boss, half)] = ground.Where(s => world.StrikesAt(half, s)).ToList();
                    fell[Named(boss, half)] = half.ResolveTick;
                }
            });
            Assert.AreEqual(2, struck.Count);
            Assert.AreEqual(ground.Count, struck["split"].Union(struck["other"]).Count());
            foreach (var half in struck.Values) Assert.Less(half.Count, ground.Count);
            Assert.That(fell["other"] - fell["split"], Is.InRange(World.Ticks(0.3f), World.Ticks(0.75f)));
        }

        // One's own shadow at the lantern: none the first night; the second it burns the middle and spares the rim; the third it
        // burns all her light and past it, with too little time left to walk in from where it does not reach.
        [Test]
        public void TheirShadowBurnsAtTheLanternMoreEachNight([Values(1ul, 4ul, 7ul)] ulong seed)
        {
            var world = Dreaming(out var boss, out var player, 3, seed);
            var burns = new List<(float Light, float Burn, float Before)>();
            var nights = new List<int>();
            Assert.IsTrue(world.ForceAttack(boss, "dawn"));
            Run(world, 11, () =>
            {
                if (world.EyeOfCuts() is Vec2 light) player.Position = light;
                var night = world.Hazards.Where(h => h.Source == boss.Id && h.Night).OrderBy(h => h.ResolveTick).FirstOrDefault();
                if (night == null || nights.Contains(night.Group)) return;
                nights.Add(night.Group);
                var burn = world.Hazards.FirstOrDefault(h => h.Source == boss.Id && !h.Night && h.Damage > 0 && h.Beat == 0 && h.Group == night.Group);
                burns.Add(burn == null ? (night.LightRadius, 0, 0) : (night.LightRadius, burn.Size, (night.ResolveTick - burn.ResolveTick) * World.TickSeconds));
                if (burn == null) return;
                Assert.Less(Vec2.Distance(burn.Position, night.LightAt), 0.01f);
                var stand = world.StandInLight(player.Position);
                Assert.IsNotNull(stand);
                Assert.IsFalse(world.StrikesAt(burn, stand.Value), "where a bot waits");
            });
            Assert.AreEqual(3, burns.Count);
            Assert.AreEqual(0, burns[0].Burn);
            Assert.Greater(burns[1].Light - burns[1].Burn - World.PlayerRadius, 0.3f, "a rim to stand on");
            Assert.Greater(burns[2].Burn, burns[2].Light);
            Assert.Greater(burns[2].Burn + World.PlayerRadius - burns[2].Light, burns[2].Before * 4.5f, "farther than a walk");
        }

        // Someone said they were too easy to get out of the way of (2026-12-25): neither is walked through whatever the seed,
        // and neither is easier than the hardest of his plain blows by the four measures together.
        [Test]
        public void NeitherIsWalkedThroughAndBothAreAboveHisPlainBlows([Values(2, 3)] int phase, [Values(1ul, 4ul, 8ul)] ulong seed)
        {
            var king = Bosses.Staged.Find(King);
            var probe = PatternProbe.Stage(Gear.Data, Monsters.Shipped, king, seed);
            probe.Ready(phase);
            var all = king.Attacks.Where(a => a.InPhase(phase) && a.Damage > 0).Select(a => probe.Measure(a.Id)).ToList();
            float plain = all.Where(r => !r.Strong).Max(r => r.Points);
            foreach (var r in all.Where(r => r.Strong))
            {
                TestContext.WriteLine($"{r.Id} {phase}: {r.Points} over {plain}, rolls {r.Rolls}, spare {r.Slack}, caught {r.Caught}");
                Assert.IsTrue(r.Survivable, r.Id);
                Assert.AreEqual(1, r.Rolls, $"{r.Id}: a roll it takes");
                Assert.Less(r.Slack, 0, $"{r.Id}: no time to spare");
                Assert.GreaterOrEqual(r.Points, plain, r.Id);
            }
        }

        // There is always ground to go to, and no more on the wire than it carries.
        [Test]
        public void ThereIsAlwaysGroundLeftAndNoMoreThanSixteenAtOnce([Values("mirror_crown 2", "mirror_crown 3", "dawn 3")] string which, [Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Dreaming(out var boss, out var player, which[which.Length - 1] - '0', seed);
            var ground = Ground(world, boss, 0);
            int most = 0;
            Assert.IsTrue(world.ForceAttack(boss, which.Split(' ')[0]));
            Run(world, 12.5f, () =>
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                var falling = Falling(world, boss);
                if (falling.Count == 0) return;
                var free = ground.Where(s => !falling.Any(h => world.StrikesAt(h, s))).ToList();
                Assert.Greater(free.Count, 0, string.Join(",", falling.Select(h => Named(boss, h) ?? "night")));
                player.Position = free.OrderBy(s => Vec2.Distance(s, player.Position)).First();
            });
            Assert.LessOrEqual(most, new HostConfig().MaxHazardsPerSnapshot);
        }

        // With four in the hall as well.
        [Test]
        public void FourInTheHallStillFitTheSnapshot([Values("mirror_crown 2", "mirror_crown 3", "dawn 3")] string which)
        {
            var world = Dreaming(out var boss, out _, which[which.Length - 1] - '0', players: 4);
            var ground = Ground(world, boss, 0);
            int t = 0, most = 0;
            Assert.IsTrue(world.ForceAttack(boss, which.Split(' ')[0]));
            Run(world, 12.5f, () =>
            {
                t++;
                for (int i = 0; i < 4; i++) world.Players[i].Position = ground.OrderBy(s => Vec2.Distance(s, boss.Home + Vec2.FromAngle(i * MathF.PI / 2 + t * 0.02f) * 8)).First();
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
            });
            TestContext.WriteLine($"{which}: {most}");
            Assert.LessOrEqual(most, new HostConfig().MaxHazardsPerSnapshot);
        }

        // Her light is less each night, and never past a hole or a pillar of the hall from the last.
        [Test]
        public void HerLightIsLessEachNightAndTheWayToItIsStraight([Values(1ul, 2ul, 3ul, 4ul, 5ul, 6ul)] ulong seed)
        {
            var world = Dreaming(out var boss, out var player, 3, seed);
            var from = player.Position;
            var lights = new List<Hazard>();
            Assert.IsTrue(world.ForceAttack(boss, "dawn"));
            Run(world, 11, () =>
            {
                var light = world.Hazards.FirstOrDefault(h => h.Source == boss.Id && h.Safe && h.Group != 0);
                if (light == null) return;
                if (lights.All(l => l.Id != light.Id))
                {
                    for (int i = 1; i <= 40; i++) Assert.IsTrue(Stands(world, from + (light.Position - from) * (i / 40f)), $"night {lights.Count}, from {from - boss.Home} to {light.Position - boss.Home}");
                    lights.Add(light);
                }
                from = player.Position = light.Position;
            });
            Assert.AreEqual(3, lights.Count);
            Assert.Less(lights[1].Size, lights[0].Size);
            Assert.Less(lights[2].Size, lights[1].Size);
            Assert.Greater(lights[2].Size, 1);
        }

        // Out of the way of it to the end, one brings him down with it; struck, one does not.
        [TestCase("mirror_crown", 2, World.MirrorCrownBrokenSeconds)]
        [TestCase("mirror_crown", 3, World.MirrorCrownBrokenSeconds)]
        [TestCase("dawn", 3, World.DawnBrokenSeconds)]
        public void NobodyStruckBreaksHim(string attack, int phase, float seconds)
        {
            foreach (bool struck in new[] { false, true })
            {
                var world = Dreaming(out var boss, out var player, phase);
                var ground = Ground(world, boss, 0);
                int down = 0;
                Assert.IsTrue(world.ForceAttack(boss, attack));
                Run(world, 19, () =>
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
        [TestCase("mirror_crown")]
        [TestCase("dawn")]
        public void NeitherIsLongerThanItsPlaceStands(string attack)
        {
            var beats = Attack(attack).Beats;
            Assert.LessOrEqual(World.AnnounceSeconds + beats.Max(b => b.At + b.Tell + Math.Max(0, b.Again - 1) * b.Every), 12.9f);
            Assert.GreaterOrEqual(beats.Min(b => b.Tell), 0.8f);
        }
    }
}
