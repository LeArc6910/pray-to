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
        public void WhatTimeStandsStillOverIsLetGoOneAfterAnotherAndItsHandsStandMeanwhile()
        {
            var world = Awake(out var boss, out var player);
            boss.Phase = 2;
            Run(world, 2);
            Assert.IsTrue(world.ForceAttack(boss, "arm_slam"));
            long begun = world.Tick;
            List<Hazard> still = null;
            Run(world, 2, () => still ??= world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line && h.StartTick >= begun).ToList() is { Count: > 0 } lines ? lines : null);
            Assert.IsNotNull(still);
            still = still.OrderBy(h => h.ResolveTick).ToList();
            Assert.AreEqual(6, still.Count, "all of them seen at once");
            var gaps = still.Skip(1).Select((h, i) => h.ResolveTick - still[i].ResolveTick).Distinct().ToList();
            Assert.AreEqual(1, gaps.Count, "evenly");
            Assert.Greater(gaps[0], 0, "one after another");
            float turn = Turned(Degrees(still[0].Direction), Degrees(still[1].Direction));
            for (int i = 2; i < still.Count; i++) Assert.AreEqual(turn, Turned(Degrees(still[i - 1].Direction), Degrees(still[i].Direction)), 0.1f, "round the clock one way");
        }

        [Test]
        public void TimeStandsForItsHandsAndItsRingUntilTheFirstIsLetGo()
        {
            var world = Awake(out var boss, out _);
            boss.Phase = 2;
            Run(world, 3);
            Assert.IsTrue(world.ForceAttack(boss, "arm_slam"));
            for (int i = 0; i < World.Ticks(2) && !world.TimeStands(boss); i++) Run(world, World.TickSeconds);
            Assert.IsTrue(world.TimeStands(boss));
            Run(world, 2 * World.TickSeconds);
            float minute = Degrees(Hands(world, boss)[1].Direction);
            Run(world, 0.2f);
            Assert.AreEqual(minute, Degrees(Hands(world, boss)[1].Direction), 0.01f, "it stands");
            Assert.IsTrue(Hands(world, boss).All(h => world.SweepOf(h).Held));
            Run(world, 1.2f);
            Assert.Greater(MathF.Abs(Turned(minute, Degrees(Hands(world, boss)[1].Direction))), 5, "and goes on");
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
        public void WindingBackBringsItsLastBlowAgainFromItsLastMark([Values("arm_slam", "cog_shot", World.HourBell)] string first)
        {
            var world = Awake(out var boss, out var player);
            boss.Phase = 2;
            Run(world, 2);
            Assert.IsTrue(world.ForceAttack(boss, first));
            long begun = world.Tick;
            var went = new Dictionary<int, Hazard>();
            var came = new Dictionary<int, Hazard>();
            void See(Dictionary<int, Hazard> seen)
            {
                player.Position = boss.Home + new Vec2(0, -6);
                foreach (var mark in world.Hazards.Where(h => h.Source == boss.Id && h.Beat > 0 && h.StartTick >= begun)) seen[mark.Id] = mark;
            }
            while (boss.State == BossState.Telegraph || boss.Score != null && boss.Score.Ends >= world.Tick) Run(world, World.TickSeconds, () => See(went));
            Assert.Greater(went.Count, 5);
            Assert.IsTrue(world.ForceAttack(boss, "wind_back"));
            begun = world.Tick;
            while (boss.State == BossState.Telegraph || boss.Score.Ends >= world.Tick)
            {
                Run(world, World.TickSeconds, () => See(came));
                Assert.LessOrEqual(world.Hazards.Count(h => h.Source == boss.Id && !h.IsGround), new HostConfig().MaxHazardsPerSnapshot);
            }
            Assert.AreEqual(Math.Min(World.MostWound, went.Count), came.Count, "every one of them, or the latest");
            var last = went.Values.OrderByDescending(h => h.ResolveTick).First();
            var again = came.Values.OrderBy(h => h.ResolveTick).First();
            Assert.IsTrue(went.Values.Any(h => h.ResolveTick == last.ResolveTick && h.Shape == again.Shape && Vec2.Distance(h.Position, again.Position) < 0.01f), "the last of them first");
            Assert.IsTrue(came.Values.All(h => h.ResolveTick - h.StartTick >= World.Ticks(BossBeatSheet.LeastTell) - 1), "and each seen coming");
        }

        [Test]
        public void NoonsBellHoldsTheWholeFaceAndLetsItGoByFacingPairs()
        {
            var world = Awake(out var boss, out _);
            boss.Phase = 2;
            Assert.IsTrue(world.ForceAttack(boss, "noon_bell"));
            Run(world, 0.1f);
            Assert.IsEmpty(Hands(world, boss), "its hands are taken up");
            var slices = world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Cone).OrderBy(h => h.ResolveTick).ToList();
            Assert.AreEqual(12, slices.Count);
            Assert.AreEqual(360, slices.Sum(s => s.Width), 0.01f, "the whole face");
            Assert.IsTrue(slices.Any(s => MathF.Abs(Turned(90, Degrees(s.Direction))) < 0.1f && s.ResolveTick == slices[0].ResolveTick), "from twelve");
            foreach (var pair in slices.GroupBy(s => s.ResolveTick))
            {
                Assert.AreEqual(2, pair.Count());
                Assert.AreEqual(180, MathF.Abs(Turned(Degrees(pair.First().Direction), Degrees(pair.Last().Direction))), 0.1f);
            }
            Run(world, boss.Score.Ends / (float)World.TicksPerSecond - world.Tick / (float)World.TicksPerSecond + 6);
            Assert.AreEqual(2, Hands(world, boss).Count, "its hands come back");
        }

        [Test]
        public void TimesStopCoversTheHallAndLetsItGoBarByBar()
        {
            var world = Awake(out var boss, out _);
            boss.Phase = 3;
            Assert.IsTrue(world.ForceAttack(boss, "time_stop"));
            Run(world, 0.1f);
            Assert.IsEmpty(world.Hazards.Where(h => h.Source == boss.Id && h.Safe), "no spot is safe all along");
            var bars = world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line).ToList();
            Assert.AreEqual(6, bars.Count);
            Assert.AreEqual(6, bars.Select(b => b.ResolveTick).Distinct().Count(), "one at a time");
            for (int i = 0; i < 360; i += 5)
                for (float out_ = 0; out_ < World.ClockReach; out_ += 1.5f)
                {
                    var spot = boss.Home + Vec2.FromAngle(i * MathF.PI / 180) * out_;
                    Assert.IsTrue(bars.Any(b => MathF.Abs((spot - b.Position).X * -b.Direction.Y + (spot - b.Position).Y * b.Direction.X) <= b.Width / 2 + 0.01f), $"{spot} is under one");
                }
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
