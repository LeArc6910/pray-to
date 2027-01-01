using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The royal colossus (EB3, Docs/Bosses.md 시계 보스): a clock whose arms never stop. Its hands are laid as it wakes and
    // after each finisher and jump on at each beat, all it does lands on that beat, its bell tolls the hour its hands meet
    // at, a plate holds a hand or jams its cogs, and its finishers leave a way through.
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
        public void ItsHoursBellRingsAsItsTwoLongHandsMeetAndAFanBurstsThere()
        {
            var world = Awake(out var boss, out var player);
            int tolls = 0, fans = 0;
            long rung = 0;
            Run(world, 90, () =>
            {
                player.Position = boss.Home + new Vec2(0, -6);
                var hands = Hands(world, boss);
                if (hands.Count < 2) return;
                foreach (var mark in world.Hazards.Where(h => h.Source == boss.Id && h.ResolveTick == world.Tick + 1))
                {
                    // The first of its tolls; the others follow.
                    bool toll = mark.Shape == HazardShape.Ring && boss.Attack?.Id == World.HourBell && world.Tick > rung + World.Ticks(8);
                    bool fan = mark.Shape == HazardShape.Cone && mark.Width == World.MeetWide;
                    if (!toll && !fan) continue;
                    if (toll) rung = world.Tick;
                    tolls += toll ? 1 : 0;
                    fans += fan ? 1 : 0;
                    Assert.Less(MathF.Abs(Turned(Degrees(hands[0].Direction), Degrees(hands[1].Direction))), 12, "they lie on each other");
                    if (fan) Assert.Less(MathF.Abs(Turned(Degrees(hands[0].Direction), Degrees(mark.Direction))), World.MeetWide / 4, "over them");
                }
            });
            Assert.Greater(tolls, 0);
            Assert.Greater(fans, 0);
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
            // Its finisher first; then that hand alone stands, not all of them with time.
            bool held = false;
            for (int i = 0; i < 900 && !held; i++)
            {
                Run(world, World.TickSeconds, () => player.Position = plates[1].Position);
                var hands = Hands(world, boss);
                held = hands.Count == 2 && world.SweepOf(hands[1]).Held && !world.SweepOf(hands[0]).Held;
            }
            Assert.IsTrue(held);
        }

        // Forced to a blow and let go through it: every mark of its beats, in the order they land.
        static List<Hazard> Blow(World world, Boss boss, Player player, string id, Vec2? stand = null)
        {
            var seen = new Dictionary<int, Hazard>();
            long begun = world.Tick;
            Assert.IsTrue(world.ForceAttack(boss, id), id);
            while (boss.State == BossState.Telegraph || boss.Score != null && boss.Score.Ends >= world.Tick)
                Run(world, World.TickSeconds, () =>
                {
                    player.Position = stand ?? boss.Home + new Vec2(0, -6);
                    foreach (var mark in world.Hazards.Where(h => h.Source == boss.Id && h.Beat > 0 && h.StartTick >= begun)) seen[mark.Id] = mark;
                });
            int cause = seen.Values.OrderBy(h => h.Id).First().Cause;
            return seen.Values.Where(h => h.Cause == cause).OrderBy(h => h.ResolveTick).ThenBy(h => h.Id).ToList();
        }

        [Test]
        public void ItsHandsJumpAtEachBeatAndItsMinuteHandRestsOnANumber()
        {
            var world = Awake(out var boss, out var player);
            Run(world, 3);
            int beat = World.Ticks(World.ClockBeat(1)), jumps = 0, rests = 0;
            bool went = false;
            for (int i = 0; i < beat * 10; i++)
            {
                Run(world, World.TickSeconds, () => player.Position = boss.Home + new Vec2(0, -6));
                var hands = Hands(world, boss);
                Assert.AreEqual(2, hands.Count);
                bool goes = hands[1].Rate != 0;
                Assert.AreEqual(goes, hands[0].Rate != 0, "together");
                if (goes && !went) jumps++;
                if (!goes)
                {
                    rests++;
                    Assert.AreEqual(0, Turned(MathF.Round(Degrees(hands[1].Direction) / World.HourWide) * World.HourWide, Degrees(hands[1].Direction)), 0.2f);
                }
                went = goes;
            }
            Assert.That(jumps, Is.InRange(9, 11), "one a beat");
            Assert.Greater(rests, beat * 5, "and stands the longer part of it");
        }

        [Test]
        public void EveryBlowOfItsLandsOnItsBeatAsItsHandsStop([Values(1, 2, 3)] int phase)
        {
            foreach (var row in Bosses.Staged.Find("royal_colossus").Attacks.Where(a => a.Beats.Count > 0 && a.InPhase(phase)))
            {
                var world = Awake(out var boss, out var player);
                boss.Phase = phase;
                Run(world, 2);
                var marks = Blow(world, boss, player, row.Id);
                int beat = World.Ticks(World.ClockBeat(phase));
                Assert.Greater(marks.Count, 2, row.Id);
                foreach (var mark in marks)
                    Assert.LessOrEqual(Math.Abs(Math.IEEERemainder(mark.ResolveTick - marks[0].ResolveTick, beat)), 1, $"{row.Id} {phase}: {(mark.ResolveTick - marks[0].ResolveTick) / (float)beat} beats on");
            }
        }

        [Test]
        public void ItsHandsMeetAnHourOnEachTime()
        {
            var world = Awake(out var boss, out var player);
            var hours = new List<int>();
            var at = new List<long>();
            Run(world, 75, () =>
            {
                player.Position = boss.Home + new Vec2(0, -6);
                foreach (var fan in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Cone && h.Width == World.MeetWide && h.Beat == 0 && h.ResolveTick == world.Tick + 1))
                {
                    hours.Add(World.HourAt(fan.Direction));
                    at.Add(fan.ResolveTick);
                }
            });
            Assert.GreaterOrEqual(hours.Count, 3);
            for (int i = 1; i < hours.Count; i++)
            {
                Assert.AreEqual(hours[i - 1] % 12 + 1, hours[i], "an hour on");
                Assert.AreEqual(World.TurnsToMeet * World.ClockBeat(1), (at[i] - at[i - 1]) * World.TickSeconds, 2 * World.ClockBeat(1) + World.TickSeconds, "as long each time, but for what its attacks move the beat by (at most half a beat each, four of them)");
            }
        }

        [Test]
        public void ItsBellTollsTheHourAndItsLastTollSparesThatNumberAndTheOneFacingIt([Values(1, 2, 3)] int phase)
        {
            for (int hour = 1; hour <= 12; hour++)
            {
                Assert.That(World.Tolls(hour), Is.InRange(World.LeastTolls, World.LeastTolls + World.TollHours - 1));
                Assert.AreEqual(World.Tolls(hour), World.Tolls((hour + 5) % 12 + 1), "the number facing it is tolled alike");
            }
            var tolled = new HashSet<int>();
            for (int first = 1; first <= 6; first++)
            {
                var world = Hall(out var boss, out var player);
                boss.ClockHour = first;
                CutChains(world, boss, player);
                for (int i = 0; i < 300 && (boss.State == BossState.Dormant || boss.State == BossState.Enter || boss.State == BossState.Roar); i++) Run(world, World.TickSeconds);
                boss.Phase = phase;
                Run(world, 1.5f);
                var tolls = Blow(world, boss, player, World.HourBell).GroupBy(h => h.ResolveTick).ToList();
                var last = tolls.Last().ToList();
                Assert.AreEqual(2, last.Count);
                Assert.IsTrue(last.All(h => h.Shape == HazardShape.Cone && h.Width == 150));
                int hour = World.HourAt(Vec2.FromAngle(last[0].Direction.Angle + MathF.PI / 2));
                Assert.AreEqual(World.Tolls(hour), tolls.Count, $"{hour} o'clock");
                var spot = boss.Home + Vec2.FromAngle((90 - hour * World.HourWide) * MathF.PI / 180) * 8;
                Assert.IsFalse(last.Any(h => world.StrikesAt(h, spot)), "the hour is spared");
                tolled.Add(tolls.Count);
            }
            Assert.Greater(tolled.Count, 3, "not the same count each time");
        }

        [Test]
        public void NoonsBellSparesOneNumberEachTollInTheirOrder()
        {
            var world = Awake(out var boss, out var player);
            boss.Phase = 2;
            Run(world, 2);
            Assert.IsTrue(world.ForceAttack(boss, "noon_bell"));
            Run(world, 0.1f);
            Assert.IsEmpty(Hands(world, boss), "its hands are taken up");
            var tolls = Blow(world, boss, player, "noon_bell").Where(h => h.Shape == HazardShape.Cone).ToList();
            Assert.AreEqual(12, tolls.Count);
            CollectionAssert.AreEqual(Enumerable.Range(1, 12), tolls.Select(h => World.HourAt(h.Direction * -1)), "one, two, three");
            foreach (var toll in tolls) Assert.GreaterOrEqual(toll.Width, 360 - World.HourWide, "never more than one");
            Run(world, 9);
            Assert.AreEqual(2, Hands(world, boss).Count, "its hands come back");
        }

        [Test]
        public void ItsPendulumComesBackTheWayItWentAndItsClockGoesBackward()
        {
            var world = Awake(out var boss, out var player);
            boss.Phase = 2;
            Run(world, 2);
            int way = boss.BeltWay;
            float Jump()
            {
                Hazard minute = null;
                for (int i = 0; i < 120 && (minute == null || minute.Rate == 0); i++)
                {
                    Run(world, World.TickSeconds, () => player.Position = boss.Home + new Vec2(0, -6));
                    minute = Hands(world, boss).FirstOrDefault(h => h.Hand == World.MinuteHand);
                }
                return minute.Rate;
            }
            float before = Jump();
            var swings = Blow(world, boss, player, "wind_back");
            Assert.AreEqual(10, swings.Count);
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(180, MathF.Abs(Turned(Degrees(swings[i].Direction), Degrees(swings[9 - i].Direction))), 0.1f, "the last of them first, from its far end");
            Assert.AreEqual(-way, boss.BeltWay);
            Assert.Less(Jump() * before, 0, "its hands too");
        }

        [Test]
        public void SomeoneOnAPlateItsCogRollsOverJamsThemAll()
        {
            int Landed(bool stood, out int most)
            {
                var world = Awake(out var boss, out var player);
                ToPhase(world, boss, 2);
                for (int i = 0; i < 1200 && (boss.FinisherOn != null || boss.State == BossState.Announce || i < 60); i++) Run(world, World.TickSeconds, () => player.Position = boss.Home + new Vec2(0, -6));
                var plate = world.Props.First(p => p.Owner == boss.Id && p.Kind == PropKind.Plate).Position;
                most = boss.Definition.Attacks.First(a => a.Id == World.CogShot).Beats.Where(b => b.InPhase(2)).Sum(b => b.Count * b.Again);
                return Blow(world, boss, player, World.CogShot, stood ? plate : boss.Home + new Vec2(0.5f, -3.6f)).Count;
            }
            Assert.AreEqual(Landed(false, out int all), all);
            Assert.Less(Landed(true, out _), all / 2);
        }

        [Test]
        public void WhatItsStoppedTimeHoldsIsSeenAtOnceAndLetGoOneAfterAnother()
        {
            var world = Awake(out var boss, out var player);
            boss.Phase = 3;
            Run(world, 1);
            Assert.IsTrue(world.ForceAttack(boss, "time_stop"));
            Run(world, 0.2f);
            Assert.IsTrue(world.TimeStands(boss), "its floor stands");
            var still = world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Circle).OrderBy(h => h.ResolveTick).ToList();
            Assert.AreEqual(12, still.Count, "all of them seen at once");
            var pairs = still.GroupBy(h => h.ResolveTick).ToList();
            Assert.AreEqual(6, pairs.Count);
            Assert.IsTrue(pairs.All(p => p.Count() == 2), "by facing pairs");
            var gaps = pairs.Skip(1).Select((p, i) => p.Key - pairs[i].Key).Distinct().ToList();
            Assert.AreEqual(1, gaps.Count, "evenly");
            Assert.AreEqual(World.Ticks(World.ClockBeat(3)), gaps[0], 1);
        }

        [Test]
        public void ItsMarksAllReachThePlayersWithItsHands()
        {
            foreach (int phase in new[] { 1, 2, 3 })
                foreach (var row in Bosses.Staged.Find("royal_colossus").Attacks.Where(a => a.ForPhase(phase)?.Shape == AttackShape.Beats && a.InPhase(phase)))
                {
                    var world = Awake(out var boss, out var player);
                    boss.Phase = phase;
                    Run(world, 2);
                    Assert.IsTrue(world.ForceAttack(boss, row.Id), row.Id);
                    int most = 0;
                    while (boss.State == BossState.Telegraph || boss.Score != null && boss.Score.Ends >= world.Tick)
                    {
                        player.Position = boss.Home + new Vec2(0, -6);
                        Run(world, World.TickSeconds);
                        most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                    }
                    Assert.LessOrEqual(most, new HostConfig().MaxHazardsPerSnapshot, $"{row.Id} {phase}");
                }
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
