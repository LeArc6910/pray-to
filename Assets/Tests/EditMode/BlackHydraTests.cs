using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The black hydra (EB9, Docs/BlackHydra.md, World.BlackHydra.cs): three heads from the first, each with a third of its
    // health, that have to fall within one time or grow back one for one. A head that is gone lays none of its marks.
    // That each attack can be lived through is BossBeatsTests'.
    public class BlackHydraTests
    {
        const string Id = "black_hydra";

        static Equipment Kit()
        {
            var kit = Gear.Wearing("nameless_sword");
            var random = new GameRandom(5, 5);
            foreach (string id in new[] { "whale_helm", "whale_mantle", "gate_boots", "whale_ring", "star_rift_eye" })
            {
                var one = Gear.Data.FindBase(id);
                kit.Equip(new LootGenerator(Gear.Data).RollItem(one, one.Level, Rarity.Common, random));
            }
            return kit;
        }

        static World Lair(out Boss boss, out Player player, int players = 1, ulong seed = 7, int awakening = 0)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++) map[x, 0] = map[x, map.Height - 1] = TileType.Wall;
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Lake, lair: Bosses.Staged.Find(Id)) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", Kit());
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index), "the gate lets them in");
            boss = world.Bosses.Single();
            for (int i = 1; i < players; i++) world.AddPlayer("p" + i, Kit());
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 0.2f); i++) world.Step();
            for (int i = 0; i < players; i++) world.Players[i].Position = boss.Home + new Vec2(i, -11);
            world.WakeNow(boss);
            Run(world, 7);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            if (awakening > 0) world.ForceAwakening(boss, awakening);
            world.TakeEvents();
            return world;
        }

        static List<SimEvent> Run(World world, float seconds, Action each = null)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                world.Step();
                each?.Invoke();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static World.HydraBody Body(Boss boss) => (World.HydraBody)boss.Device;

        static List<BossProp> Limbs(World world, Boss boss) => world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Limb).OrderBy(p => p.Order).ToList();

        // Blows at that head (a ranged one: a sword does not reach it up on its neck) until that much of it is gone.
        static void Cut(World world, Boss boss, Player by, World.HydraHead head, float share = 1)
        {
            float before = Body(boss).LeftOf(head);
            for (int i = 0; i < 400 && before - Body(boss).LeftOf(head) < share - 1e-3f && !boss.IsDead; i++)
            {
                // Rearing up for a new phase it takes nothing.
                while (boss.State == BossState.Roar) Run(world, 0.1f);
                boss.Meet(Limbs(world, boss)[(int)head].Position, Vec2.Zero);
                world.Hurt(boss, by, 6000);
            }
            Assert.LessOrEqual(Body(boss).LeftOf(head), Math.Max(0, before - share) + 1e-3f, $"{head}");
        }

        static readonly World.HydraHead[] All = { World.HydraHead.Fierce, World.HydraHead.Sly, World.HydraHead.Drowsy };

        // What was on the ground before it, whose beats are told by the same numbers.
        static HashSet<int> Force(World world, Boss boss, string id, int phase)
        {
            boss.Position = boss.LastPosition = boss.Home;
            Run(world, World.TickSeconds);
            boss.Phase = phase;
            var old = new HashSet<int>(world.Hazards.Select(h => h.Id));
            Assert.IsTrue(world.ForceAttack(boss, id), id);
            return old;
        }

        [Test]
        public void ItHasThreeHeadsFromTheFirstAndNeverMore()
        {
            var world = Lair(out var boss, out var player);
            Assert.AreEqual(World.HydraHeads + 2, Limbs(world, boss).Count, "three heads, and what tells which way it lies");
            foreach (var head in All) Assert.AreEqual(1, Body(boss).LeftOf(head), 0.001f);
            Cut(world, boss, player, World.HydraHead.Sly);
            Run(world, World.HydraWindowAlone + 1);
            Assert.AreEqual(World.HydraHeads + 2, Limbs(world, boss).Count, "one for one");
        }

        [Test]
        public void TheThreeWithinOneTimeAndItIsDead()
        {
            var world = Lair(out var boss, out var player);
            foreach (var head in All)
            {
                Assert.IsFalse(boss.IsDead);
                Cut(world, boss, player, head);
                Run(world, 0.2f);
            }
            Assert.IsTrue(boss.IsDead);
        }

        [Test]
        public void OneTooLateAndThoseThatFellGrowBack([Values(1, 2)] int players)
        {
            var world = Lair(out var boss, out var player, players);
            Cut(world, boss, player, World.HydraHead.Fierce);
            Assert.IsTrue(Body(boss).Gone(World.HydraHead.Fierce));
            float window = players > 1 ? World.HydraWindow : World.HydraWindowAlone;
            Assert.AreEqual(window, Body(boss).WindowSeconds, 0.1f);
            Run(world, window / 2);
            // Another falls: the time does not start anew.
            Cut(world, boss, player, World.HydraHead.Sly);
            Assert.LessOrEqual(Body(boss).WindowSeconds, window / 2 + 0.1f);
            float rest = Body(boss).WindowSeconds;
            Run(world, rest + 3);
            Assert.IsFalse(boss.IsDead);
            Assert.AreEqual(World.HydraGrown, Body(boss).LeftOf(World.HydraHead.Fierce), 0.01f);
            Assert.AreEqual(World.HydraGrown, Body(boss).LeftOf(World.HydraHead.Sly), 0.01f);
            Assert.AreEqual(0, Body(boss).WindowSeconds, 0.001f);
            float left = All.Sum(h => Body(boss).LeftOf(h)) / World.HydraHeads;
            Assert.AreEqual(left, boss.Health / (float)boss.MaxHealth, 0.01f, "its health is that of its heads");
        }

        [Test]
        public void GrowingBackItDoesNotGoBackAPhase()
        {
            var world = Lair(out var boss, out var player);
            Cut(world, boss, player, World.HydraHead.Drowsy);
            Cut(world, boss, player, World.HydraHead.Sly, 0.9f);
            Run(world, 0.2f);
            int phase = boss.Phase;
            Assert.GreaterOrEqual(phase, 2);
            Run(world, World.HydraWindowAlone + 4);
            Assert.AreEqual(phase, boss.Phase);
        }

        [Test]
        public void AHeadThatIsGoneBitesNoMore()
        {
            foreach (var head in All)
            {
                var world = Lair(out var boss, out var player);
                Cut(world, boss, player, head);
                Run(world, 2.5f);
                var old = Force(world, boss, World.HydraBite, 1);
                var seen = new HashSet<string>();
                Run(world, 4, () =>
                {
                    foreach (var hazard in world.Hazards.Where(h => h.Source == boss.Id && !old.Contains(h.Id)))
                        if (boss.Attack?.Id == World.HydraBite && boss.Attack.BeatAt(hazard.Beat) is BossBeat beat) seen.Add(beat.Id);
                });
                string gone = head == World.HydraHead.Fierce ? "fierce" : head == World.HydraHead.Sly ? "sly" : "drowsy";
                Assert.IsFalse(seen.Contains(gone), $"{gone} after it fell");
                Assert.AreEqual(2, seen.Count(s => s == "fierce" || s == "sly" || s == "drowsy"), string.Join(",", seen));
            }
        }

        [Test]
        public void EachHeadStrikesByItsTemper()
        {
            var world = Lair(out var boss, out var player);
            player.Position = boss.Home + new Vec2(-4, -6);
            Run(world, 2);
            var old = Force(world, boss, World.HydraBite, 1);
            var at = new Dictionary<string, Vec2>();
            var stood = new Dictionary<string, Vec2>();
            Run(world, 2.4f, () =>
            {
                // Walking steadily to the right.
                player.Position += new Vec2(3 * World.TickSeconds, 0);
                foreach (var hazard in world.Hazards.Where(h => h.Source == boss.Id && !old.Contains(h.Id)))
                    if (boss.Attack?.Id == World.HydraBite && boss.Attack.BeatAt(hazard.Beat) is BossBeat beat && !at.ContainsKey(beat.Id)) (at[beat.Id], stood[beat.Id]) = (hazard.Position, player.Position);
            });
            Assert.AreEqual(0, at["fierce"].X - stood["fierce"].X, 0.6f, "where one stands");
            Assert.Less(at["drowsy"].X, stood["drowsy"].X - 2, "where one was");
        }

        [Test]
        public void WhereItCameDownAHeadIsWithinASwordsReach()
        {
            var world = Lair(out var boss, out var player);
            player.Position = boss.Home + new Vec2(0, -6);
            Run(world, 2);
            Force(world, boss, World.HydraBite, 1);
            Run(world, 0.5f);
            Assert.IsFalse(Body(boss).IsLow(World.HydraHead.Fierce), "up on its neck until it strikes");
            bool low = false;
            Run(world, 2.5f, () => low |= Body(boss).IsLow(World.HydraHead.Fierce));
            Assert.IsTrue(low);
        }

        [Test]
        public void TheCalmOfThePillarSparesAndTheShutMouthDoesNotReach([Values(World.BlackPillar, World.MotherTide)] string id)
        {
            var world = Lair(out var boss, out var player);
            var old = Force(world, boss, id, 3);
            int waves = 0, open = 0;
            var seen = new HashSet<int>();
            Run(world, 12, () =>
            {
                foreach (var hazard in world.Hazards.Where(h => h.Source == boss.Id && !h.Safe && !old.Contains(h.Id)))
                {
                    if (boss.Attack?.Id != id || !(boss.Attack.BeatAt(hazard.Beat) is BossBeat beat) || !seen.Add(hazard.Id)) continue;
                    if (beat.Id.StartsWith("eye"))
                    {
                        waves++;
                        var calm = world.Hazards.First(h => h.Safe && h.ResolveTick == hazard.ResolveTick);
                        Assert.IsTrue(boss.Device.Spares(hazard, calm.Position));
                        Assert.IsFalse(boss.Device.Spares(hazard, calm.Position + new Vec2(World.PillarEye + 0.5f, 0)));
                    }
                    else if (beat.Id.StartsWith("wave")) open++;
                }
            });
            if (id == World.BlackPillar) Assert.AreEqual(5, waves);
            else Assert.AreEqual(6, open, "two of three, three times");
        }

        [Test]
        public void TheHeadThatIsGoneIsNotTheOneKeepingItsMouthShut()
        {
            var world = Lair(out var boss, out var player);
            Cut(world, boss, player, World.HydraHead.Fierce);
            Run(world, 0.1f);
            Assert.IsTrue(Limbs(world, boss)[0].Broken, "the fierce one is gone");
            bool other = false;
            Force(world, boss, World.MotherTide, 3);
            Run(world, 6, () =>
            {
                var limbs = Limbs(world, boss);
                if (limbs[0].Broken) Assert.IsFalse(limbs[0].Lit, "a stump keeps no mouth shut");
                other |= limbs[0].Broken && limbs.Skip(1).Any(l => l.Lit);
            });
            Assert.IsTrue(other, "one of the two left was seen to keep it shut");
        }

        [Test]
        public void WithTwoHeadsGoneTheTideHasOneMouth()
        {
            var world = Lair(out var boss, out var player);
            Cut(world, boss, player, World.HydraHead.Fierce);
            Cut(world, boss, player, World.HydraHead.Drowsy);
            Run(world, 0.1f);
            Force(world, boss, World.MotherTide, 3);
            int most = 0;
            Run(world, 5, () => most = Math.Max(most, world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Cone).GroupBy(h => h.ResolveTick).Select(g => g.Count()).DefaultIfEmpty(0).Max()));
            Assert.LessOrEqual(most, 1);
        }

        [Test]
        public void UnderTheWaterOnlyItsHeadsAreMetAndNoOneIsPushed()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, World.HydraDive, 2);
            bool sunk = false;
            Run(world, 3, () =>
            {
                if (!Body(boss).Sunk) return;
                sunk = true;
                Assert.AreEqual(World.HydraHeads, boss.Device.Bodies.Count);
            });
            Assert.IsTrue(sunk);
            Run(world, 4);
            Assert.IsFalse(Body(boss).Sunk, "and up again");
        }
    }
}
