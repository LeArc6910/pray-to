using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The pace of 2027-01-01 (Docs/BossPace.md, the person's four asks): a boss rests two to two and a half seconds after a
    // plain blow; its finisher over, it is worn out for four (BossState.Groggy), taking no more harm than at any time; and
    // what must be struck down within a time takes as long as before its health grew.
    public class BossGroggyTests
    {
        static (World World, Boss Boss, Player Player) Stage(string id, int phase)
        {
            var world = PatternProbe.Stage(Gear.Data, Monsters.Shipped, Bosses.Staged.Find(id), 1).World;
            var boss = world.Bosses[0];
            var player = world.Players[0];
            world.SetUndying(player.Id, true);
            boss.Phase = phase;
            boss.OpensPhase = false;
            return (world, boss, player);
        }

        static void Hold(Boss boss)
        {
            float share = boss.Phase >= 3 ? 0.2f : boss.Phase == 2 ? 0.5f : 0.9f;
            boss.Health = (int)(boss.MaxHealth * share);
            if (boss.Twin != null) boss.Twin.Health = (int)(boss.Twin.MaxHealth * share);
        }

        static IEnumerable<string> Finishers() => Bosses.Staged.Fights.SelectMany(b => b.Attacks
            .Where(a => a.Warning == AttackWarning.Strong && a.Weight > 0).Select(a => b.Id + "/" + a.Id));

        static IEnumerable<string> Everyone() => Bosses.Staged.Fights.Select(b => b.Id);

        [Test]
        public void EveryBossHasAFinisherToBeWornOutBy()
        {
            var with = new HashSet<string>(Finishers().Select(f => f.Split('/')[0]));
            Assert.AreEqual(Array.Empty<string>(), Everyone().Where(id => !with.Contains(id)).ToArray());
        }

        // Each finisher there is, named and cast in its own arena: the next that the boss does is to stand worn out (or, its
        // finisher broken, to lie stunned and then be worn out for what is left), no mark of it left to land by then, and it
        // lays nothing new until the groggy is over.
        [TestCaseSource(nameof(Finishers))]
        public void AfterEveryFinisherItIsWornOut(string which)
        {
            var (id, attack) = (which.Split('/')[0], which.Split('/')[1]);
            int phase = Enumerable.Range(1, 3).First(Bosses.Staged.Find(id).Attacks.First(a => a.Id == attack).InPhase);
            var (world, boss, _) = Stage(id, phase);
            for (int i = 0; i < World.Ticks(8) && !(boss.State == BossState.Approach || boss.State == BossState.Recover && boss.Score == null); i++) { Hold(boss); world.Step(); }
            Assert.IsTrue(world.ForceAttack(boss, attack, announce: true), "it can be cast");
            long began = -1, over = -1, stunned = 0;
            for (int i = 0; i < World.Ticks(60) && over < 0; i++)
            {
                Hold(boss);
                world.Step();
                if (boss.State == BossState.Groggy)
                {
                    if (began < 0) began = world.Tick;
                    Assert.IsFalse(world.Dangerous(boss), "nothing to dodge while it is worn out");
                }
                else if (began >= 0) over = world.Tick;
                else if (boss.State == BossState.Stun) stunned++;
                else if (boss.FinisherOn == null && stunned == 0) Assert.Fail($"{boss.State} {boss.Attack?.Id} {i * World.TickSeconds:0.0} s in, and not worn out");
                else if (boss.FinisherOn == null) break;
            }
            float rested = (over - began + stunned) * World.TickSeconds;
            if (began < 0) Assert.GreaterOrEqual(stunned * World.TickSeconds, World.GroggySeconds - 0.5f, "stunned the whole of it");
            else Assert.GreaterOrEqual(rested, World.GroggySeconds - 0.5f);
            if (stunned == 0) Assert.AreEqual(World.GroggySeconds, rested, 2.1f * World.TickSeconds);
        }

        // Worn out it stands where it is, and is struck for just what it is at any other time.
        [TestCaseSource(nameof(Everyone))]
        public void WornOutItNeitherMovesNorTakesMoreHarm(string id)
        {
            float Struck(bool worn)
            {
                var (world, boss, player) = Stage(id, 1);
                for (int i = 0; i < 30; i++) { Hold(boss); world.Step(); }
                if (worn) Assert.IsTrue(world.ForceGroggy(boss));
                float had = boss.Health;
                world.DamageBoss(boss, player.Id, 100, false);
                float took = had - boss.Health;
                if (!worn) return took;
                var at = boss.Position;
                for (int i = 0; i < World.Ticks(World.GroggySeconds) - 2; i++)
                {
                    world.Step();
                    Assert.AreEqual(BossState.Groggy, boss.State);
                    Assert.Less(Vec2.Distance(at, boss.Position), 0.01f);
                    if (boss.Twin != null) Assert.AreEqual(BossState.Groggy, boss.Twin.State, "the two together");
                }
                return took;
            }
            Assert.AreEqual(Struck(false), Struck(true));
        }

        // A phase turned while it is worn out: it roars, and the groggy does not come back after it.
        [Test]
        public void ANewPhasesRoarEndsIt()
        {
            var (world, boss, _) = Stage("cave_warden", 1);
            for (int i = 0; i < 30; i++) { Hold(boss); world.Step(); }
            Assert.IsTrue(world.ForceGroggy(boss));
            world.Step();
            boss.Health = (int)(boss.MaxHealth * 0.5f);
            world.DamageBoss(boss, 0, 1, false);
            bool roared = false;
            for (int i = 0; i < World.Ticks(5); i++)
            {
                world.Step();
                roared |= boss.State == BossState.Roar;
                if (roared) Assert.AreNotEqual(BossState.Groggy, boss.State);
            }
            Assert.IsTrue(roared);
        }

        [Test]
        public void TheSheetMayGiveAFinisherItsOwn()
        {
            const string row = "slam,내려찍기,,circle,nearest,0.8,30,2,,,,1,,,0.5,1,";
            BossSheetResult Parse(string tail) => Result(Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + "\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,10,\n",
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,groggy\n" + "dummy," + row + tail + "\n"));
            Assert.AreEqual(6, Parse(",strong,6").Groggy);
            Assert.AreEqual(0, Parse(",strong,").Groggy, "empty, the usual");
            Assert.IsNotEmpty(Parse(",,6").Errors, "a plain blow leaves it on its feet");
            Assert.IsNotEmpty(Parse(",strong,9").Errors, "no longer than eight seconds");
        }

        sealed class BossSheetResult { public float Groggy; public List<string> Errors = new List<string>(); }

        static BossSheetResult Result(BossData data) => new BossSheetResult
        {
            Groggy = data.Success ? data.Find("dummy").Attacks[0].Groggy : -1,
            Errors = data.Errors.Select(e => e.ToString()).ToList(),
        };

        // Two to two and a half seconds from the last of a plain blow to the next telegraph, for every boss as it fights in
        // its first phase (its pace and the walk may make it more, never less).
        [TestCaseSource(nameof(Everyone))]
        public void APlainBlowIsRestedTwoSecondsOrMore(string id)
        {
            var (world, boss, _) = Stage(id, 1);
            // The two of the gate strike by turns (BossTwinTests), and the colossus's clock strikes its hours between its blows
            // (its blows alone: BossFinisherRuleTests.InTheThirdPhaseBothFinishersAreSeenAndEveryBlowIsRested).
            if (boss.Twin != null || id == "royal_colossus") return;
            var rests = new List<float>();
            long busy = -1;
            bool plain = false;
            for (int i = 0; i < World.Ticks(60); i++)
            {
                Hold(boss);
                var before = boss.State;
                world.Step();
                if (boss.State == BossState.Telegraph && before == BossState.Approach && busy >= 0 && plain)
                    rests.Add((world.Tick - busy) * World.TickSeconds);
                if (world.Dangerous(boss)) (busy, plain) = (world.Tick, boss.FinisherOn == null);
                if (boss.State is BossState.Roar or BossState.Stun or BossState.Interlude or BossState.Groggy) plain = false;
            }
            Assert.IsNotEmpty(rests);
            Assert.GreaterOrEqual(rests.Min(), boss.Definition.LeastRest - 0.3f, string.Join(" ", rests.Select(r => r.ToString("0.0"))));
            rests.Sort();
            Assert.LessOrEqual(rests[rests.Count / 2], boss.Definition.MostRest + 0.3f, string.Join(" ", rests.Select(r => r.ToString("0.0"))));
        }

        // The shrine samurai is off across the floor with nearly every blow, so it alone stands three to three and a half
        // seconds after one (the person, 2027-01-01), in every phase; every other boss the usual two to two and a half.
        [Test]
        public void TheShrineSamuraiAloneStandsThreeSecondsAndMoreAfterAPlainBlow([Values(1, 2, 3)] int phase)
        {
            foreach (var other in Bosses.Shipped.Bosses)
            {
                bool samurai = other.Id == "shrine_samurai";
                Assert.AreEqual(samurai ? 3f : World.LeastRest, other.LeastRest, other.Id);
                Assert.AreEqual(samurai ? 3.5f : World.MostRest, other.MostRest, other.Id);
            }
            var (world, boss, _) = Stage("shrine_samurai", phase);
            var rests = new List<float>();
            long busy = -1;
            bool plain = false;
            for (int i = 0; i < World.Ticks(120); i++)
            {
                Hold(boss);
                var before = boss.State;
                world.Step();
                // (A finisher's name ends the rest as a telegraph does.)
                bool begins = boss.State is BossState.Telegraph or BossState.Announce && before is BossState.Approach or BossState.Recover;
                if (begins && busy >= 0 && plain && world.Tick - busy > 1) rests.Add((world.Tick - busy) * World.TickSeconds);
                if (world.Dangerous(boss)) (busy, plain) = (world.Tick, boss.FinisherOn == null);
                if (boss.State is BossState.Roar or BossState.Stun or BossState.Interlude or BossState.Groggy) plain = false;
            }
            string all = string.Join(" ", rests.Select(r => r.ToString("0.0")));
            Assert.Greater(rests.Count, 5, all);
            Assert.GreaterOrEqual(rests.Min(), 3 - 0.05f, all);
            rests.Sort();
            Assert.LessOrEqual(rests[rests.Count / 2], 3.5f + 0.1f, all);
        }

        // Those whose blows leave them far off walk up as they rest, so that it is a time to strike; never nearer than that.
        // The others stay where they are (what the antlion and the rest do there is their own).
        [Test]
        public void WhoeverIsToCloseInComesUpAsItRestsAndNoNearer([Values("gate_twins", "shrine_samurai", "mad_general", "lava_titan")] string id)
        {
            var (world, boss, player) = Stage(id, 1);
            float near = boss.Definition.ClosesTo;
            Assert.AreEqual(id == "lava_titan" ? 0 : id == "gate_twins" ? 2.3f : 2.6f, near);
            for (int i = 0; i < World.Ticks(20) && (boss.State != BossState.Recover || world.Dangerous(boss)); i++) { Hold(boss); world.Step(); }
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(6);
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(7, 0);
            for (int i = 0; i < World.Ticks(5); i++)
            {
                Hold(boss);
                player.Position = boss.Home + new Vec2(7, 0);
                world.Step();
                if (boss.State == BossState.Recover && near > 0) Assert.Greater(Vec2.Distance(boss.Position, player.Position), near - 0.3f);
            }
            float left = Vec2.Distance(boss.Position, player.Position);
            if (near > 0) Assert.Less(left, near + 0.5f);
            else Assert.Greater(left, 6);
        }

        [TestCase("", 0f)]
        [TestCase("2.6", 2.6f)]
        [TestCase("0.5", -1f)]
        [TestCase("7", -1f)]
        public void HowNearABossComesAsItRestsIsReadFromTheSheet(string cell, float near)
        {
            var data = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",close\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,10," + cell + "\n",
                Bosses.AttacksHeader + "dummy,slam,내려찍기,,circle,nearest,0.8,30,2,,,,1,,,0.1,1,\n");
            Assert.AreEqual(near >= 0, data.Success, string.Join(" ", data.Errors));
            if (near >= 0) Assert.AreEqual(near, data.Find("dummy").ClosesTo);
        }

        [TestCase("", 2f, 2.5f)]
        [TestCase("3|3.5", 3f, 3.5f)]
        [TestCase("3", -1f, -1f)]
        [TestCase("3.5|3", -1f, -1f)]
        [TestCase("1|2", -1f, -1f)]
        [TestCase("3|9", -1f, -1f)]
        public void TheRestOfABossIsReadFromTheSheet(string cell, float least, float most)
        {
            var data = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",rest\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,10," + cell + "\n",
                Bosses.AttacksHeader + "dummy,slam,내려찍기,,circle,nearest,0.8,30,2,,,,1,,,0.1,1,\n");
            Assert.AreEqual(least > 0, data.Success, string.Join(" ", data.Errors));
            if (least < 0) return;
            Assert.AreEqual(least, data.Find("dummy").LeastRest);
            Assert.AreEqual(most, data.Find("dummy").MostRest);
        }
    }
}
