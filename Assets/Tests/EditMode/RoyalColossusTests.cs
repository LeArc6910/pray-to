using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The royal colossus (EB3, Docs/Bosses.md 시계 보스): a clock whose arms never stop. Its hands are laid as it wakes and
    // after each finisher, its bell rings on their meeting, a plate or a raised arm holds one, and its finishers leave a
    // way through that needs no roll.
    public class RoyalColossusTests
    {
        static World Hall(out Boss boss, out Player player, int players = 1)
        {
            var map = new TileMap(640, 32, TileType.Floor);
            map.AddPocket(DungeonPocket.Rows);
            var definition = Bosses.Staged.Find("royal_colossus");
            var (_, shape) = LairGenerator.Lay(map, 1, 1, definition);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            boss = world.PlaceBoss(definition, shape);
            player = world.AddPlayer("a", null);
            for (int i = 1; i < players; i++) world.AddPlayer("p" + i, null);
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

        static void CutChains(World world, Boss boss, Player player)
        {
            foreach (var chain in world.Props.Where(p => p.Owner == boss.Id && p.Wakes && !p.Lit).ToList())
            {
                player.Position = chain.Position + new Vec2(0, -1.2f);
                Assert.IsTrue(world.Kindle(player.Id, chain.Id));
                Run(world, World.ChainSeconds + 0.1f);
            }
        }

        static World Awake(out Boss boss, out Player player)
        {
            var world = Hall(out boss, out player);
            CutChains(world, boss, player);
            var it = boss;
            for (int i = 0; i < 300 && (it.State == BossState.Dormant || it.State == BossState.Enter || it.State == BossState.Roar); i++) Run(world, World.TickSeconds);
            Assert.That(boss.State, Is.Not.EqualTo(BossState.Dormant).And.Not.EqualTo(BossState.Enter));
            player.Position = boss.Home + new Vec2(0, -6);
            Run(world, 0.1f);
            return world;
        }

        // Struck down past the start of a phase, and through its roar.
        static void ToPhase(World world, Boss boss, int phase)
        {
            while (boss.Phase < phase)
            {
                for (int i = 0; i < 300 && boss.Invulnerable; i++) Run(world, World.TickSeconds);
                world.Hurt(boss, (int)(boss.MaxHealth * 0.05f));
                Run(world, World.TickSeconds);
            }
            for (int i = 0; i < 300 && (boss.State == BossState.Roar || boss.Invulnerable); i++) Run(world, World.TickSeconds);
        }

        static List<Hazard> Hands(World world, Boss boss) => world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Sweep).OrderBy(h => h.Hand).ToList();

        static float Degrees(Vec2 way) => way.Angle * 180 / MathF.PI;

        static float Turned(float from, float to) => MathF.IEEERemainder(to - from, 360);

        [Test]
        public void ItsThreeChainsAreCutToWakeItAndItSpeaksOfTheDemonKing()
        {
            var world = Hall(out var boss, out var player);
            var chains = world.Props.Where(p => p.Owner == boss.Id && p.Wakes).ToList();
            Assert.AreEqual(3, chains.Count);
            Assert.IsTrue(chains.All(c => c.Kind == PropKind.Lamp));
            player.Position = chains[0].Position + new Vec2(0, -1.2f);
            Assert.IsTrue(world.Kindle(player.Id, chains[0].Id));
            Run(world, World.ChainSeconds - 0.2f);
            Assert.IsFalse(chains[0].Lit, "a chain takes longer than a lamp");
            Run(world, 0.3f);
            Assert.IsTrue(chains[0].Lit);
            Assert.AreEqual(BossState.Dormant, boss.State);
            CutChains(world, boss, player);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            StringAssert.Contains("마왕의 힘", boss.Definition.Arena.Say);
            Assert.AreEqual(BossEntrance.Unchain, boss.Definition.Arena.Entrance);
        }

        [Test]
        public void ItsHandsGoRoundAsLongAsItIsAwakeAndItNeverWalks()
        {
            var world = Awake(out var boss, out var player);
            var hands = Hands(world, boss);
            CollectionAssert.AreEqual(new[] { World.HourHand, World.MinuteHand }, hands.Select(h => h.Hand));
            Assert.Less(hands[0].Size, hands[1].Size, "the hour hand is the shorter");
            float from = Degrees(hands[1].Direction);
            bool turned = false;
            Run(world, 6, () =>
            {
                player.Position = boss.Home + new Vec2(-6, -2);
                turned |= MathF.Abs(Turned(from, Degrees(Hands(world, boss)[1].Direction))) > 90;
                Assert.AreEqual(boss.Home, boss.Position);
                Assert.AreEqual(2, Hands(world, boss).Count);
            });
            Assert.IsTrue(turned);
        }

        [Test]
        public void ItsHoursBellRingsAsItsTwoLongHandsMeet()
        {
            var world = Awake(out var boss, out var player);
            int rings = 0;
            Run(world, 60, () =>
            {
                player.Position = boss.Home + new Vec2(0, -6);
                foreach (var ring in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Ring && h.ResolveTick == world.Tick + 1))
                {
                    var hands = Hands(world, boss);
                    if (hands.Count < 2 || boss.Attack?.Id != World.HourBell) continue;
                    rings++;
                    Assert.Less(MathF.Abs(Turned(Degrees(hands[0].Direction), Degrees(hands[1].Direction))), 12, "they lie on each other");
                }
            });
            Assert.Greater(rings, 0);
        }

        [Test]
        public void TheArmItSlamsWithStandsWhileItIsRaised()
        {
            var world = Awake(out var boss, out _);
            Run(world, 2.5f);
            Assert.IsTrue(world.ForceAttack(boss, "arm_slam"));
            Run(world, 0.1f);
            Assert.IsTrue(world.ArmRaised(boss));
            var before = Hands(world, boss);
            float hour = Degrees(before[0].Direction), minute = Degrees(before[1].Direction);
            Run(world, 0.6f);
            var after = Hands(world, boss);
            Assert.AreEqual(hour, Degrees(after[0].Direction), 0.01f);
            Assert.Greater(MathF.Abs(Turned(minute, Degrees(after[1].Direction))), 10);
        }

        [Test]
        public void FromItsSecondPhaseTwoPlatesHoldAHandEach()
        {
            var world = Awake(out var boss, out var player);
            Assert.IsEmpty(world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Plate));
            ToPhase(world, boss, 2);
            var plates = world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Plate).OrderBy(p => p.Order).ToList();
            CollectionAssert.AreEqual(new[] { 1, 2 }, plates.Select(p => p.Order));
            foreach (var plate in plates)
                Assert.AreEqual(World.DialPlateReach, Vec2.Distance(plate.Position, boss.Home), 0.05f, "on the face's numbers");
            Assert.Greater(Vec2.Distance(plates[0].Position, plates[1].Position), World.DialPlateReach, "far apart");
            player.Position = plates[1].Position;
            for (int i = 0; i < 400 && (boss.FinisherOn != null || Hands(world, boss).Count < 2 || !world.SweepOf(Hands(world, boss)[1]).Live); i++) Run(world, World.TickSeconds, () => player.Position = plates[1].Position);
            Run(world, 0.1f, () => player.Position = plates[1].Position);
            Assert.IsTrue(world.SweepOf(Hands(world, boss)[1]).Held);
        }

        [Test]
        public void WindingBackTurnsItsHandsAndItsRingTheOtherWay()
        {
            var world = Awake(out var boss, out _);
            Run(world, 2);
            float hour = world.SweepOf(Hands(world, boss)[0]).Rate;
            int way = boss.BeltWay;
            Assert.AreNotEqual(0, way);
            Assert.IsTrue(world.ForceAttack(boss, "wind_back"));
            Run(world, 3.5f);
            Assert.AreEqual(-way, boss.BeltWay);
            if (Hands(world, boss).Count > 0) Assert.Less(world.SweepOf(Hands(world, boss)[0]).Rate * hour, 0);
        }

        [Test]
        public void NoonsBellBurstsTheFacesSixSlicesInTurnAndTheBurstOneIsSafe()
        {
            var world = Awake(out var boss, out var player);
            Assert.IsTrue(world.ForceAttack(boss, "noon_bell"));
            Run(world, 0.1f);
            Assert.IsEmpty(Hands(world, boss), "its hands are taken up");
            var slices = world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Cone).OrderBy(h => h.Order).ToList();
            CollectionAssert.AreEqual(Enumerable.Range(1, World.NoonSlices), slices.Select(s => s.Order));
            Assert.AreEqual(360, slices.Sum(s => s.Width), 0.01f, "the whole face");
            for (int i = 1; i < slices.Count; i++) Assert.AreEqual(World.Ticks(World.OrderBurstGap), slices[i].ResolveTick - slices[i - 1].ResolveTick, 1);
            // Out of the first until it bursts, then in it: nothing burns.
            player.Position = boss.Home + slices[1].Direction * 6;
            while (world.Tick <= slices[0].ResolveTick) world.Step();
            float health = player.Health;
            player.HolyShield = 0;
            player.Position = boss.Home + slices[0].Direction * 6;
            while (world.Tick < slices[^1].ResolveTick) { player.Position = boss.Home + slices[0].Direction * 6; world.Step(); }
            Assert.AreEqual(health, player.Health, "what has burst is safe");
            Run(world, 6);
            Assert.AreEqual(2, Hands(world, boss).Count, "its hands come back");
        }

        [Test]
        public void TimesStopSweepsTheWholeFaceButItsGreenLine([Values(false, true)] bool safe)
        {
            var world = Awake(out var boss, out var player);
            Assert.IsTrue(world.ForceAttack(boss, "time_stop"));
            Run(world, 0.1f);
            var hands = Hands(world, boss);
            Assert.AreEqual(3, hands.Count);
            var green = world.Hazards.Single(h => h.Source == boss.Id && h.Safe);
            long end = green.ResolveTick;
            Assert.Greater(end - world.Tick, World.Ticks(2.5f));
            // The green slice, or across from it.
            var spot = boss.Home + (safe ? green.Direction : green.Direction * -1) * 6;
            player.HolyShield = 0;
            player.HolyShieldTicks = 0;
            float health = player.Health;
            bool hurt = false;
            while (world.Tick < end)
            {
                player.Position = spot;
                world.Step();
                hurt |= player.Health < health || player.IsDead;
            }
            Assert.AreEqual(!safe, hurt);
        }

        [Test]
        public void ItsBaredHeartTakesHalfAsMuchAgainAndLeftAloneItRages()
        {
            var world = Awake(out var boss, out var player);
            Run(world, 0.5f);
            float before = boss.Health;
            world.Hurt(boss, 1000);
            float covered = before - boss.Health;
            ToPhase(world, boss, 3);
            before = boss.Health;
            world.Hurt(boss, 1000);
            Assert.AreEqual(covered * World.HeartShare, before - boss.Health, 2);
            Assert.AreEqual(3, boss.Phase);
            bool raged = false;
            for (int i = 0; i < World.Ticks(40) && !raged; i++)
            {
                Run(world, World.TickSeconds, () => player.Position = boss.Home + new Vec2(0, -7));
                raged = boss.Raging;
            }
            Assert.IsTrue(raged);
        }

        [Test]
        public void NoFinisherOfItsTakesAFullBarOnAHarderWorld()
        {
            foreach (var row in Bosses.Staged.Find("royal_colossus").Attacks.Where(a => a.Warning == AttackWarning.Strong))
                Assert.GreaterOrEqual(row.Telegraph, 2.5f, row.Id);
            Assert.GreaterOrEqual(Bosses.Staged.Find("royal_colossus").Level, DamageBands.SparedLevel);
        }
    }
}
