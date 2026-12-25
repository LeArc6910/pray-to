using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Its two finishers (Docs/BossUltimate.md, World.FallenApostle.Ultimates.cs).
    public partial class FallenApostleTests
    {
        const string Rain = "fallen_rain", Judgment = "nameless_judgment";

        // Every half tile a body may stand on and still be in the fight: the corners, the way in and behind what stands
        // about the court with the rest.
        static List<Vec2> Ground(World world, Boss boss, float past = 6)
        {
            var spots = new List<Vec2>();
            for (int x = -40; x <= 40; x++)
                for (int y = -40; y <= 40; y++)
                {
                    var at = boss.Home + new Vec2(x * 0.5f, y * 0.5f);
                    if (boss.Arena.Holds(at, past) && !Collision.Overlaps(world.Map, at, World.PlayerRadius)) spots.Add(at);
                }
            return spots;
        }

        static string Named(Boss boss, Hazard h) => h.Beat == 0 ? "" : boss.Attack?.BeatAt(h.Beat)?.Id ?? "";

        static IEnumerable<Hazard> Falling(World world, Boss boss) =>
            world.Hazards.Where(h => h.Source == boss.Id && h.Beat != 0 && h.Damage > 0 && h.ResolveTick - world.Tick == 1);

        static bool Strikes(World world, Hazard mark, Vec2 at) => mark.Contains(at, World.PlayerRadius) && !world.LampSpares(mark, at);

        static List<Hazard> Lights(World world, Boss boss) => world.Hazards.Where(h => h.Source == boss.Id && h.InShade && h.ResolveTick > world.Tick).OrderBy(h => h.ResolveTick).ToList();

        static List<Vec2> Free(World world, Boss boss, List<Hazard> falling) => Ground(world, boss, 0).Where(s => !falling.Any(h => Strikes(world, h, s))).ToList();

        // Out of the way of each blow at the last moment.
        static void Dodge(World world, Boss boss, Player player)
        {
            var falling = Falling(world, boss).ToList();
            if (falling.Count == 0) return;
            var free = Free(world, boss, falling);
            Assert.Greater(free.Count, 0, string.Join(",", falling.Select(h => Named(boss, h))));
            player.Position = free.OrderBy(s => Vec2.Distance(s, player.Position)).First();
        }

        // Standing still is no way out of either, not even where nothing is aimed: the last lights alone reach everyone
        // out to where the fight ends, and no feather's shade lies where it lay.
        [Test]
        public void NowhereInTheFightIsOutOfReachOfItsFinishers([Values("fallen_rain 2", "fallen_rain 3", "nameless_judgment 3")] string which,
            [Values(1ul, 2ul, 5ul, 7ul, 11ul)] ulong seed, [Values(0, 5, 10)] int awakening)
        {
            string attack = which.Split(' ')[0];
            var world = Lair(out var boss, out _, seed: seed, awakening: awakening);
            var ground = Ground(world, boss);
            Assert.Greater(ground.Count(s => Vec2.Distance(s, boss.Home) > boss.ArenaRadius + 2), 60, "past the court too");
            var struck = ground.ToDictionary(s => s, _ => new HashSet<string>());
            Force(world, boss, attack, which[which.Length - 1] - '0');
            Run(world, 13, () =>
            {
                // What comes for the one who stands there is left out: that would only strike them more.
                foreach (var mark in Falling(world, boss).Where(h => h.Shape != HazardShape.Circle || h.InShade).ToList())
                    foreach (var stand in ground)
                        if (Strikes(world, mark, stand)) struck[stand].Add(Named(boss, mark));
            });
            foreach (var stand in ground) Assert.IsNotEmpty(struck[stand], $"{attack} at {stand - boss.Home}");
            // The few where a shade lies each time: whoever goes there in time and stays is struck by what follows them,
            // though it is another it fights.
            var shaded = ground.Where(s => !struck[s].Any(id => id.StartsWith("glare") || id.StartsWith("judge"))).ToList();
            Assert.Less(shaded.Count, ground.Count / 10);
            foreach (var stand in shaded.OrderBy(s => (s.X * 7.3f + s.Y * 3.1f) % 1).Take(6))
            {
                world = Lair(out boss, out var other, 2, seed, awakening);
                var still = world.Players[1];
                Force(world, boss, attack, which[which.Length - 1] - '0');
                float from = Attack(attack).Beats.Min(b => b.Id == "glare1" || b.Id == "judge1" ? b.At + b.Tell : 99) - 0.6f;
                Run(world, from);
                var events = Run(world, 13 - from, () => { still.Position = stand; other.Position = boss.Home + new Vec2(0, 1); boss.TargetId = other.Id; }, false);
                Assert.IsTrue(Struck(events, boss, still), $"{attack}, standing at {stand - boss.Home}");
            }
        }

        [Test]
        public void ThereIsAlwaysSomewhereToGoAndNoMoreThanSixteenAtOnce([Values("fallen_rain 2", "fallen_rain 3", "nameless_judgment 3")] string which,
            [Values(1ul, 5ul, 9ul)] ulong seed, [Values(0, 5, 10)] int awakening)
        {
            var world = Lair(out var boss, out var player, seed: seed, awakening: awakening);
            Force(world, boss, which.Split(' ')[0], which[which.Length - 1] - '0');
            int most = 0;
            Run(world, 13, () =>
            {
                // A shade is a feather's own, and no mark of a blow.
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id && !h.Safe));
                Dodge(world, boss, player);
            });
            Assert.LessOrEqual(most, 16);
        }

        // Every light is there to be hidden from: the shades are shown, spare, and nothing else does.
        [Test]
        public void TheShadeOfAFeatherIsTheOnlyCoverFromItsLights([Values(Rain, Judgment)] string attack, [Values(1ul, 7ul)] ulong seed)
        {
            var world = Lair(out var boss, out var player, seed: seed);
            Force(world, boss, attack, 3);
            int judged = 0;
            Run(world, 13, () =>
            {
                foreach (var light in Falling(world, boss).Where(h => h.InShade).ToList())
                {
                    judged++;
                    var shades = world.Hazards.Where(h => h.Source == boss.Id && h.Safe && h.ResolveTick == light.ResolveTick).ToList();
                    Assert.IsNotEmpty(shades, "shown");
                    foreach (var spot in Ground(world, boss))
                    {
                        if (world.LampSpares(light, spot)) Assert.IsTrue(shades.Any(s => s.Contains(spot, 0.02f)), "spared where a shade is shown");
                    }
                }
                Dodge(world, boss, player);
            });
            Assert.AreEqual(attack == Rain ? 2 : 6, judged);
        }

        // The feather that kept them from the light goes up in it, and only that one.
        [Test]
        public void AFeatherThatGaveItsShadeBurnsInTheRain([Values(true, false)] bool under)
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, Rain, 2);
            Until(world, () => Falling(world, boss).Any(h => h.InShade), "the first light", () => player.Position = boss.Home);
            var light = Falling(world, boss).Single(h => h.InShade);
            var before = Stuck(world, boss);
            var mine = before.First(q => world.Hazards.Any(h => h.Safe && h.Draws == q.Id));
            var shade = world.Hazards.First(h => h.Safe && h.Draws == mine.Id);
            var stand = shade.Position + shade.Direction * (shade.Size / 2);
            player.Position = under ? stand : boss.Home;
            Assert.AreEqual(under, world.LampSpares(light, player.Position));
            var events = Run(world, World.TickSeconds * 2, null, false);
            Assert.AreEqual(under ? 1 : 0, events.Count(e => e.Type == SimEventType.Cue && e.Source == boss.Id && e.Amount == World.CueBurnt));
            var gone = before.Where(q => !Stuck(world, boss).Contains(q)).ToList();
            CollectionAssert.AreEqual(under ? new[] { mine } : new Projectile[0], gone);
            Assert.AreEqual(!under, Struck(events, boss, player));
        }

        // Between its two lights feathers fly back, so that the second finds fewer of them, and the first shade is no more.
        [Test]
        public void TheSecondLightFindsFewerFeathersAndAnotherLamp([Values(2, 3)] int phase, [Values(1ul, 4ul, 8ul)] ulong seed)
        {
            var world = Lair(out var boss, out var player, seed: seed);
            Force(world, boss, Rain, phase);
            var lights = new List<(int Feathers, Vec2 From)>();
            int left = 0;
            Run(world, 13, () =>
            {
                foreach (var light in Falling(world, boss).Where(h => h.InShade)) lights.Add((Stuck(world, boss).Count, light.LightAt));
                left = Stuck(world, boss).Count;
                Dodge(world, boss, player);
            });
            Assert.AreEqual(2, lights.Count);
            Assert.LessOrEqual(lights[1].Feathers, lights[0].Feathers / 2, "half of them, and those burnt");
            Assert.Greater(lights[1].Feathers, 0);
            Assert.Greater(Vec2.Distance(lights[0].From, lights[1].From), 5);
            Assert.AreEqual(0, left, "and in the end all have flown");
        }

        // The light goes round between judgments: the shade turns, and it can be walked to.
        [Test]
        public void TheShadesTurnWithEveryJudgment([Range(1, 6)] int seed)
        {
            var world = Lair(out var boss, out var player, seed: (ulong)seed);
            Force(world, boss, Judgment, 3);
            var from = new List<Vec2>();
            Run(world, 13, () =>
            {
                foreach (var light in Falling(world, boss).Where(h => h.InShade)) from.Add(light.LightAt);
                Dodge(world, boss, player);
            });
            Assert.AreEqual(6, from.Count);
            for (int i = 1; i < from.Count; i++) Assert.Greater(Vec2.Distance(from[i], from[i - 1]), 5, $"judgment {i + 1}");
        }

        // Struck, a lamp turns the judgment that is coming, and the next one comes from there as well. Too late, it does not.
        [Test]
        public void WhoeverStrikesALampChoosesTheSideOfTheJudgment([Values(true, false)] bool early)
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, Judgment, 3);
            Until(world, () => Lights(world, boss).Count > 0 && Stuck(world, boss).Count == 8, "the first");
            var light = Lights(world, boss)[0];
            if (!early) Until(world, () => light.ResolveTick - world.Tick < World.Ticks(World.TurnNotice) - 1, "late");
            var was = light.LightAt;
            var dark = Lamps(world, boss).OrderByDescending(l => Vec2.Distance(l.Position, was)).First();
            Assert.IsFalse(dark.Lit);
            world.ForceStrike(dark, 1);
            Assert.AreEqual(early ? dark.Position : was, light.LightAt);
            var shades = world.Hazards.Where(h => h.Safe && h.ResolveTick == light.ResolveTick).ToList();
            Assert.AreEqual(8, shades.Count, "each feather one, as before");
            foreach (var shade in shades)
            {
                var feather = Stuck(world, boss).Single(q => q.Id == shade.Draws);
                Assert.Greater(Vec2.Dot(shade.Direction, (feather.Position - light.LightAt).Normalized), 0.99f, "away from the lamp");
                Assert.IsTrue(world.LampSpares(light, shade.Position + shade.Direction));
            }
            Until(world, () => light.ResolveTick < world.Tick && Lights(world, boss).Count > 0, "the second", () => Dodge(world, boss, player));
            Assert.AreEqual(dark.Position, Lights(world, boss)[0].LightAt, "it stays where it was brought");
            Until(world, () => Lights(world, boss).Any(h => h.LightAt.X != dark.Position.X || h.LightAt.Y != dark.Position.Y), "and goes on after that", () => Dodge(world, boss, player));
        }

        // Two lamps burn at the last: the shade of one alone spares no one, and where both fall there is room to stand.
        [Test]
        public void InTheEndOnlyWhereTwoShadesLieIsAnyoneSpared([Range(1, 6)] int seed, [Values(false, true)] bool strike)
        {
            var world = Lair(out var boss, out var player, seed: (ulong)seed);
            Force(world, boss, Judgment, 3);
            Until(world, () => Lights(world, boss).GroupBy(h => h.ResolveTick).Any(g => g.Count() == 2), "two at once", () => Dodge(world, boss, player));
            Assert.AreEqual(2, Lamps(world, boss).Count(l => l.Lit));
            if (strike)
            {
                var dark = Lamps(world, boss).OrderByDescending(l => Lamps(world, boss).Where(o => o.Lit).Min(o => Vec2.Distance(o.Position, l.Position))).First();
                world.ForceStrike(dark, 1);
                Assert.IsTrue(dark.Lit);
                Assert.AreEqual(2, Lamps(world, boss).Count(l => l.Lit), "both go round");
            }
            Until(world, () => Falling(world, boss).Count(h => h.InShade) == 2, "they fall", () => { if (Lights(world, boss).Count(h => h.InShade) == 2) Assert.AreEqual(2, Lamps(world, boss).Count(l => l.Lit)); });
            var two = Falling(world, boss).Where(h => h.InShade).ToList();
            CollectionAssert.AreEquivalent(Lamps(world, boss).Where(l => l.Lit).Select(l => l.Position), two.Select(h => h.LightAt));
            int one = 0, both = 0;
            for (float x = -10; x <= 10; x += 0.1f)
                for (float y = -10; y <= 10; y += 0.1f)
                {
                    int spared = two.Count(h => world.LampSpares(h, boss.Home + new Vec2(x, y)));
                    if (spared == 1) one++;
                    if (spared == 2) both++;
                }
            Assert.Greater(both, 60, "room for a body");
            Assert.Greater(one, both, "and more that only looks it");
            Run(world, 1.5f, () => Dodge(world, boss, player));
            Assert.AreEqual(1, Lamps(world, boss).Count(l => l.Lit), "then one burns again");
        }

        // A feather comes down where one has just gone: whoever reaches a shade and stays there is struck in it.
        [Test]
        public void AFeatherFollowsIntoTheShade([Values(Rain, Judgment)] string attack)
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, attack, 3);
            int into = 0;
            var seen = new HashSet<int>();
            Run(world, 13, () =>
            {
                foreach (var feather in world.Hazards.Where(h => h.Source == boss.Id && (Named(boss, h).StartsWith("chase") || Named(boss, h).StartsWith("drop"))).ToList())
                {
                    if (!seen.Add(feather.Id)) continue;
                    Assert.Less(Vec2.Distance(feather.Position, player.Position), 1.2f);
                    var light = Lights(world, boss)[0];
                    Assert.Less(feather.ResolveTick, light.ResolveTick, "before the light");
                    if (world.LampSpares(light, player.Position)) into++;
                }
                if (Lights(world, boss).FirstOrDefault() is Hazard next && world.Hazards.FirstOrDefault(h => h.Safe && h.ResolveTick == next.ResolveTick) is Hazard shade)
                    player.Position = shade.Position + shade.Direction * (shade.Size / 2);
            });
            Assert.GreaterOrEqual(into, attack == Rain ? 2 : 4);
        }

        // Out of the way of it to the end, one brings it down with it; struck, one does not.
        [TestCase(Rain, 2, World.RainBrokenSeconds)]
        [TestCase(Rain, 3, World.RainBrokenSeconds)]
        [TestCase(Judgment, 3, World.JudgmentBrokenSeconds)]
        public void NobodyStruckBreaksIt(string attack, int phase, float seconds)
        {
            foreach (bool struck in new[] { false, true })
            {
                var world = Lair(out var boss, out var player);
                Force(world, boss, attack, phase);
                int down = 0;
                Run(world, 17, () =>
                {
                    if (boss.State == BossState.Stun) down++;
                    if (!struck) Dodge(world, boss, player);
                    else player.Position = boss.Home + new Vec2(0, 1);
                }, false);
                if (struck) Assert.AreEqual(0, down, "struck");
                else Assert.AreEqual(World.Ticks(seconds), down, 2);
            }
        }

        // The place they are fought in is taken for lost thirteen seconds after the name (Client/WorldView.Ultimate.cs).
        [TestCase(Rain)]
        [TestCase(Judgment)]
        public void NeitherIsLongerThanItsPlaceStands(string attack)
        {
            var beats = Attack(attack).Beats;
            Assert.LessOrEqual(World.AnnounceSeconds + beats.Max(b => b.At + b.Tell + Math.Max(0, b.Again - 1) * b.Every), 12.9f);
            Assert.GreaterOrEqual(beats.Min(b => b.Tell), 0.8f);
        }

        // Asleep, awake and wide awake (Docs/Awakening.md) it is the same finisher to the last beat.
        [Test]
        public void AwakenedItsFinishersAreWhole([Values(Rain, Judgment)] string attack, [Values(0, 5, 10)] int awakening)
        {
            var world = Lair(out var boss, out var player, awakening: awakening);
            Force(world, boss, attack, 3);
            var seen = new HashSet<string>();
            Run(world, 13, () =>
            {
                foreach (var mark in Falling(world, boss)) seen.Add(Named(boss, mark));
                Dodge(world, boss, player);
            });
            CollectionAssert.IsSubsetOf(Attack(attack).Beats.Where(b => b.Id != "pin").Select(b => b.Id), seen);
        }
    }
}
