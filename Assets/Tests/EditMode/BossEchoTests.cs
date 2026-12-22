using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Hero Kyle's rules (Docs/EndgameBosses.md N6·N10·N11, World.BossEcho.cs): another boss's blow relived only once that
    // boss has been felled in this world, two at once in the last phase; a blow where a roll last ended; and a boss whose
    // steps begin only at dawn and who is back by himself the next dawn.
    public class BossEchoTests
    {
        const string Echoes = "hero,own,own,,cone,nearest,1,1,4,3,60,,,,,0.2,10,,,\n"
            + "hero,a,a,2|3,cone,nearest,1,1,4,3,60,,,,,0.2,10,,,one:cut\n"
            + "hero,b,b,2|3,cone,nearest,1,1,4,3,60,,,,,0.2,10,,,two:cut\n";

        static BossData Parse(string attacks) => Bosses.Parse(
            Bosses.BossesHeader.TrimEnd('\n') + "\n" + "one,하나,1000,50,0,2,1,66|33,1,3,100\n" + "two,둘,1000,50,0,2,1,66|33,1,3,100\n" + "hero,용사,100000,50,0,2,1,66|33,1,3,100\n",
            Bosses.AttacksHeader.TrimEnd('\n') + ",warn,echo\n"
            + "one,cut,cut,,cone,nearest,1,1,4,3,60,,,,,1,10,,,\n" + "two,cut,cut,,cone,nearest,1,1,4,3,60,,,,,1,10,,,\n" + attacks);

        static BossData Sheet(string attacks, string trigger = null)
        {
            var data = Parse(attacks);
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            var arenas = ArenaSheet.Parse("boss,arena,appear,entrance,seconds,again,title,wake,trigger\nhero,Dojo,Wait,Common,0,0,," + (trigger == null ? "Near," : "Gimmick," + trigger) + "\n", data);
            Assert.IsEmpty(arenas.Errors);
            return data;
        }

        static readonly Vec2 Home = TileMap.Center(30, 30);

        static (World World, Boss Boss, Player Player) Fight(BossData data, float away = -3)
        {
            var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(data.Find("hero"), Home, 12);
            var player = world.AddPlayer("a", null);
            player.Position = Home + new Vec2(0, away);
            return (world, boss, player);
        }

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        // Which of his attacks he chose in a while, the player kept whole.
        static HashSet<string> Chosen(World world, Boss boss, Player player, float seconds, Action<int> each = null)
        {
            var chosen = new HashSet<string>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                world.Step();
                player.Health = player.Stats.MaxHealth;
                each?.Invoke(i);
                if (boss.State == BossState.Telegraph && boss.Attack != null) chosen.Add(boss.Attack.Id);
            }
            return chosen;
        }

        [Test]
        public void ItRelivesOnlyTheBossesFelledInThisWorld()
        {
            var (world, boss, player) = Fight(Sheet(Echoes));
            Run(world, 1);
            boss.Phase = 2;
            CollectionAssert.AreEquivalent(new[] { "own" }, Chosen(world, boss, player, 60));
            world.ForceEchoes(boss.Definition);
            CollectionAssert.AreEquivalent(new[] { "own", "a", "b" }, Chosen(world, boss, player, 60));
        }

        [Test]
        public void InItsLastPhaseTwoEchoesComeAtOnceAMomentApart()
        {
            var (world, boss, player) = Fight(Sheet(Echoes));
            world.ForceEchoes(boss.Definition);
            Run(world, 1);
            boss.Phase = 3;
            long now = world.Tick;
            Assert.IsTrue(world.ForceAttack(boss, "a"));
            var cones = world.Hazards.Where(h => h.Shape == HazardShape.Cone && h.StartTick >= now).OrderBy(h => h.ResolveTick).ToList();
            Assert.AreEqual(2, cones.Count);
            Assert.AreEqual(World.CauseOf(boss, "b"), cones[1].Cause);
            Assert.AreEqual(World.Ticks(World.EchoDelay), cones[1].ResolveTick - cones[0].ResolveTick);
        }

        [Test]
        public void AnEchoNamesAnotherBossesBlowOfTheSameShape()
        {
            Assert.IsFalse(Parse("hero,a,a,,cone,nearest,1,1,4,3,60,,,,,1,10,,,one:none\n").Success, "no such blow");
            Assert.IsFalse(Parse("hero,a,a,,circle,nearest,1,1,1,,,,1,,,1,10,,,one:cut\n").Success, "another shape");
            Assert.IsFalse(Parse("hero,a,a,,cone,nearest,1,1,4,3,60,,,,,1,10,,,hero:a\n").Success, "its own");
            Assert.IsFalse(Parse("hero,a,a,,cone,nearest,1,1,4,3,60,,,,,1,10,,strong,one:cut\n").Success, "a finisher");
            var data = Sheet(Echoes);
            Assert.AreEqual("one", data.Find("hero").Attacks.Single(a => a.Id == "a").EchoOf.Id);
            Assert.AreEqual("one", data.Find("hero").Attacks.Single(a => a.Id == "a").ForPhase(3).Base.EchoOf.Id);
        }

        const string Reads = "hero,own,own,,cone,nearest,1,1,4,3,60,,,,,0.2,10,,,\n" + "hero,read,read,,circle,rolled,1,1,2,,,,1,,,0.2,10,,,\n";

        [Test]
        public void TheReadingCutIsChosenOnlyAfterARoll()
        {
            var (world, boss, player) = Fight(Sheet(Reads));
            CollectionAssert.AreEquivalent(new[] { "own" }, Chosen(world, boss, player, 40));
            CollectionAssert.Contains(Chosen(world, boss, player, 40, i => { if (i % World.Ticks(1.5f) == 0) world.Roll(player.Id, new Vec2(1, 0)); }), "read");
        }

        [Test]
        public void TheReadingCutFallsWhereTheRollEnded()
        {
            var (world, boss, player) = Fight(Sheet(Reads));
            Run(world, 1);
            Assert.IsTrue(world.Roll(player.Id, new Vec2(1, 0)));
            Run(world, World.RollSeconds + 0.1f);
            var ended = player.Position;
            player.Position += new Vec2(-2, 0);
            Assert.IsTrue(world.ForceAttack(boss, "read"));
            var mark = world.Hazards.Single(h => h.Shape == HazardShape.Circle);
            Assert.That(Vec2.Distance(mark.Position, ended), Is.LessThan(0.01f));
            Assert.That(Vec2.Dot(boss.Facing, (ended - boss.Position).Normalized), Is.GreaterThan(0.99f), "it looks at the place, not at the player");
        }

        [Test]
        public void ReadingTakesACircle() =>
            Assert.IsFalse(Parse("hero,read,read,,cone,rolled,1,1,4,3,60,,,,,1,10,,,\n").Success);

        // The clock at that hour of the first day (from six in the morning).
        static long At(int hour) => (hour + 18) % 24 * Calendar.TicksPerDay / 24;

        [Test]
        public void ItsStepsBeginOnlyAtDawnAndBeginAgainWhenTheDawnIsGone()
        {
            var (world, boss, player) = Fight(Sheet(Echoes, "dawn>props:4"));
            world.RestoreClock(At(12));
            Run(world, 1);
            Assert.AreEqual(GimmickKind.Dawn, World.StepNow(boss).Kind);
            Assert.AreEqual(0, world.TriggersLeft(boss), "nothing to strike before the dawn");

            world.RestoreClock(At(5));
            Run(world, 0.2f);
            Assert.AreEqual(GimmickKind.Props, World.StepNow(boss).Kind);
            Assert.AreEqual(4, world.TriggersLeft(boss));
            Assert.AreEqual(Math.Max(1, boss.Definition.Health * World.StrawShare), world.Props.First(p => p.Wakes).Health, 0.01f, "straw: a few blows");
            StringAssert.EndsWith("의 새벽 공터", World.LairName(boss.Definition), "it waits under the sky, not in a den");
            world.ForceBreak(world.Props.First(p => p.Wakes));

            world.RestoreClock(At(8));
            Run(world, 0.2f);
            Assert.AreEqual(GimmickKind.Dawn, World.StepNow(boss).Kind);
            Assert.AreEqual(0, world.TriggersLeft(boss));

            world.RestoreClock(At(5) + Calendar.TicksPerDay);
            Run(world, 0.2f);
            foreach (var prop in world.Props.Where(p => p.Wakes).ToList()) world.ForceBreak(prop);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void FelledItIsBackByItselfAndWakesTheNextDawnNotTheSame()
        {
            var (world, boss, player) = Fight(Sheet(Echoes, "dawn>props:4"));
            world.RestoreClock(At(4));
            world.WakeNow(boss);
            boss.Health = 0;
            Run(world, 1);
            Assert.IsTrue(world.Felled("hero"));
            Assert.IsEmpty(world.CallSpots, "it needs no calling");
            Assert.IsEmpty(world.Bosses);

            Run(world, World.DawnBackSeconds);
            var back = world.Bosses.Single();
            Assert.AreEqual(BossState.Dormant, back.State);
            Assert.AreEqual(Home, back.Home);
            Assert.AreEqual(GimmickKind.Dawn, World.StepNow(back).Kind, "once a dawn");
            // The day turns at six in the middle of the same dawn.
            world.RestoreClock(At(4) + Calendar.TicksPerDay / 24 * 5 / 2);
            Run(world, 0.2f);
            Assert.AreEqual(GimmickKind.Dawn, World.StepNow(back).Kind);

            world.RestoreClock(At(4) + Calendar.TicksPerDay);
            Run(world, 0.2f);
            Assert.AreEqual(GimmickKind.Props, World.StepNow(back).Kind);
        }

        [Test]
        public void DawnIsOnlyEverTheFirstStep()
        {
            Assert.Throws<FormatException>(() => ArenaSheet.StepsOf("props:2>dawn"));
            Assert.Throws<FormatException>(() => ArenaSheet.StepsOf("dawn:2>props:2"));
            Assert.AreEqual(2, ArenaSheet.StepsOf("dawn>props:4").Count);
        }
    }
}
