using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Attacks written as beats (BossBeats.cs, World.BossBeats.cs, boss_beats.csv), and what every boss remade with them is
    // held to (Docs/BossRework.md 2): wide, more than one blow, more than one move to live through, and always a way.
    public class BossBeatsTests
    {
        const string Head = "boss,attack,phases,id,at,tell,shape,from,aim,turn,out,size,width,count,fan,gap,again,every,spin,grow,share\n";
        const string Row = "dummy,song,노래,,beats,nearest,1,10,,,,,,,,1,1,\n";

        static BossData Read(string beats, string attack = Row, string phases = "") =>
            Bosses.Parse(Bosses.BossesHeader + $"dummy,허수아비,1000,50,0,2,1,{phases},1,3,10\n", Bosses.AttacksHeader + attack, Head + beats);

        static string Refused(string beats, string attack = Row, string phases = "")
        {
            return string.Join("\n", Read(beats, attack, phases).Errors);
        }

        static World Fight(string beats, out Boss boss, out Player player, string attack = Row)
        {
            var map = new TileMap(60, 60, TileType.Floor);
            var world = new World(map, new Vec2(30, 30), Monsters.Shipped, 3, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            boss = world.PlaceBoss(Read(beats, attack).Find("dummy"), new Vec2(30, 30), 14);
            player = world.AddPlayer("a", new Equipment());
            player.Position = new Vec2(30, 25);
            world.WakeNow(boss);
            for (int i = 0; i < 300 && boss.State != BossState.Recover && boss.State != BossState.Approach && boss.State != BossState.Telegraph; i++) world.Step();
            boss.Score = null;
            foreach (var h in world.Hazards.ToList()) h.ResolveTick = world.Tick;
            boss.State = BossState.Recover;
            boss.StateTicks = 9999;
            world.Step();
            world.TakeEvents();
            return world;
        }

        [Test]
        public void ItsSheetIsHeldToItsRules()
        {
            Assert.AreEqual("", Refused("dummy,song,,a,0,1,circle,target,,,,2,,,,,,,,,\n"));
            StringAssert.Contains("박자가 없습니다", Refused(""));
            StringAssert.Contains("telegraph", Refused("dummy,song,,a,0.5,1,circle,target,,,,2,,,,,,,,,\n"));
            StringAssert.Contains("tell", Refused("dummy,song,,a,0,0.3,circle,target,,,,2,,,,,,,,,\n"));
            StringAssert.Contains("every", Refused("dummy,song,,a,0,1,circle,target,,,,2,,,,,3,,,,\n"));
            StringAssert.Contains("앞에 적은", Refused("dummy,song,,a,0,1,,same:b,,,,,,,,,,,,,\n"));
            StringAssert.Contains("share", Refused("dummy,song,,a,0,1,circle,target,,,,2,,,,,,,,,2\n"));
            StringAssert.Contains("count", Refused("dummy,song,,a,0,1,circle,target,,,,2,,40,,,,,,,\n"));
            StringAssert.Contains("size", Refused("dummy,song,,a,0,1,cone,target,,,,2,,,,,,,,,\n"));
            StringAssert.Contains("공격", Refused("dummy,none,,a,0,1,circle,target,,,,2,,,,,,,,,\n"));
        }

        [Test]
        public void BeatsAreShownAndLandInTheirTurnAndHeRestsAfterTheLast()
        {
            var world = Fight("dummy,song,,a,0,1,circle,target,,,,2,,,,,3,0.5,,,\ndummy,song,,b,1.5,1,ring,boss,,,,9,3,,,,,,,,\n", out var boss, out var player);
            var stand = new Vec2(30, 25);
            Assert.IsTrue(world.ForceAttack(boss, "song"));
            long began = world.Tick;
            var lands = new Dictionary<int, (string Id, long Start, long Lands)>();
            for (int i = 0; i < World.Ticks(2.4f); i++)
            {
                player.Position = stand;
                player.Health = player.Stats.MaxHealth;
                foreach (var h in world.Hazards.Where(h => h.Beat != 0)) lands[h.Id] = (boss.Definition.Attacks[0].BeatAt(h.Beat).Id, h.StartTick, h.ResolveTick);
                Assert.IsTrue(boss.State == BossState.Telegraph || boss.State == BossState.Recover, boss.State.ToString());
                world.Step();
            }
            var rows = lands.Values.OrderBy(v => v.Lands).ThenBy(v => v.Id).ToList();
            CollectionAssert.AreEqual(new[] { "a", "a", "a", "b" }, rows.Select(r => r.Id));
            for (int i = 0; i < 3; i++) Assert.AreEqual(began + World.Ticks(1 + 0.5f * i), rows[i].Lands, 1);
            foreach (var row in rows) Assert.AreEqual(World.Ticks(1), row.Lands - row.Start, 1);
        }

        [Test]
        public void WhatWasLaidComesAgainWhereItFellAndAcross()
        {
            var world = Fight("dummy,song,,a,0,1,circle,target,,,,2,,,,,,,,,\ndummy,song,,s,1,1,,same:a,,,,3,,,,,,,,,\ndummy,song,,m,1,1,,mirror:a,,,,,,,,,,,,,\n", out var boss, out var player);
            Assert.IsTrue(world.ForceAttack(boss, "song"));
            var first = world.Hazards.Single(h => h.Beat == 1).Position;
            for (int i = 0; i < World.Ticks(1.1f); i++) { player.Position += new Vec2(0.1f, 0); player.Health = player.Stats.MaxHealth; world.Step(); }
            var same = world.Hazards.Single(h => h.Beat == 2);
            var across = world.Hazards.Single(h => h.Beat == 3);
            Assert.AreEqual(0, Vec2.Distance(first, same.Position), 0.01f);
            Assert.AreEqual(3, same.Size, 0.01f);
            Assert.AreEqual(0, Vec2.Distance(boss.Home * 2 - first, across.Position), 0.01f);
            Assert.AreEqual(2, across.Size, 0.01f, "as it was");
        }

        [Test]
        public void HeldOrFelledTheRestDoesNotCome()
        {
            var world = Fight("dummy,song,,a,0,1,circle,target,,,,2,,,,,9,0.5,,,\n", out var boss, out var player);
            Assert.IsTrue(world.ForceAttack(boss, "song"));
            Assert.IsNotNull(boss.Score);
            boss.State = BossState.Roar;
            boss.StateTicks = World.Ticks(5);
            for (int i = 0; i < World.Ticks(2); i++) { player.Health = player.Stats.MaxHealth; world.Step(); }
            Assert.IsNull(boss.Score);
            Assert.IsFalse(world.Hazards.Any(h => h.Beat != 0));
        }

        static IEnumerable<string> Remade() => Bosses.Staged.Fights.Where(b => b.Attacks.Any(a => a.Shape == AttackShape.Beats)).Select(b => b.Id);

        const int Seeds = 12;

        // The three one meets first are asked one step less of (Docs/BossRemake.md 2.2): as wide and as much their own, never
        // over in one move, but slower and with fewer hard ones.
        static readonly string[] Early = { "crystal_queen", "antlion", "cave_warden" };

        [Test]
        public void ARemadeBossIsWideIsNoOneMoveAndLeavesAWay([ValueSource(nameof(Remade))] string id, [Values(1, 2, 3)] int phase)
        {
            var definition = Bosses.Staged.Find(id);
            var bodies = definition.Twin == null ? new[] { definition } : new[] { definition, definition.Twin };
            var attacks = bodies.SelectMany(b => b.Attacks).Where(a => a.InPhase(phase) && a.Damage > 0).ToList();
            var plain = new List<PatternReport>();
            // Where the marks fall is drawn by the seed, and one seed hid a pattern that a single dodge ended in four of
            // twelve (Docs/BossRework.md 7.4): the same is asked of every one. Each seed is a world of its own, so they
            // are played out side by side, and what falls short is told all at once.
            var measured = new PatternReport[Seeds][];
            Parallel.For(0, Seeds, i =>
            {
                var probe = PatternProbe.Stage(Gear.Data, Monsters.Shipped, definition, (ulong)i + 1);
                probe.Ready(phase);
                measured[i] = attacks.Select(a => probe.Measure(a.Id)).ToArray();
            });
            bool early = Early.Contains(id);
            var lacking = new List<string>();
            for (int i = 0; i < Seeds; i++)
                foreach (var r in measured[i])
                {
                    var wrong = new List<string>();
                    if (!r.Survivable) wrong.Add("길이 없다");
                    if (r.Thoughtless) wrong.Add("한 동작으로 끝난다");
                    // The four measures of Docs/BossRework.md 2.1 and what they come to: nothing easy, no finisher short of
                    // hard, no measure at nothing (one great number is not a hard pattern), and none past what is fair.
                    if (early ? r.Points < (r.Strong ? 6 : 4) : r.Grade < (r.Strong ? PatternGrade.Hard : PatternGrade.Fair)) wrong.Add("쉽다");
                    if (early ? Math.Min(r.Ground, r.Deeds) <= 0 : Math.Min(Math.Min(r.Ground, r.Deeds), Math.Min(r.Haste, r.Press)) <= 0) wrong.Add("0점 칸");
                    if (r.Rolls > (early && !r.Strong ? 0 : 1)) wrong.Add("구르기가 많다");
                    if (r.Caught > (early ? 2 : 4)) wrong.Add("걸으면 너무 맞는다");
                    if (r.Strong ? r.Covered < (early ? 0.7f : 0.9f) && r.Beats < (early ? 4 : 6) : r.Beats < (early ? 2 : 3) || r.Covered < 0.25f) wrong.Add("좁거나 박자가 적다");
                    if (!r.Strong) plain.Add(r);
                    if (wrong.Count > 0)
                        lacking.Add($"{r.Id} 시드 {i + 1} {string.Join(", ", wrong)}: 넓이 {r.Covered:0.00} 한순간 {r.Peak:0.00} 박자 {r.Beats} 구르기 {r.Rolls} 점수 {r.Ground}+{r.Deeds}+{r.Haste}+{r.Press} 걸으면 맞음 {r.Caught}");
                }
            Assert.IsEmpty(lacking, $"{id} {phase}페이즈\n" + string.Join("\n", lacking));
            Assert.GreaterOrEqual(plain.Average(r => r.Covered), 0.5f, $"{id} {phase}페이즈 평타의 평균 넓이");
            Assert.GreaterOrEqual(plain.Average(r => r.Peak), 0.25f, $"{id} {phase}페이즈 평타의 평균 한순간 넓이");
            if (early)
            {
                Assert.LessOrEqual(plain.Count(r => r.Grade == PatternGrade.Hard) * (phase == 3 ? 3 : 4), plain.Count, $"{id} {phase}페이즈 평타의 어려움이 너무 많다");
                return;
            }
            Assert.GreaterOrEqual(plain.Count(r => r.Grade == PatternGrade.Hard) * (phase == 3 ? 2 : 3), plain.Count, $"{id} {phase}페이즈 평타의 어려움 몫");
        }

        // What cannot be sent is not seen: with four fighters no more marks at once than a snapshot takes.
        [Test]
        public void ItsMarksFitTheSnapshot([ValueSource(nameof(Remade))] string id, [Values(1, 2, 3)] int phase, [Values(1, 4)] int players)
        {
            foreach (var attack in Bosses.Staged.Find(id).Attacks.Where(a => a.Beats.Count > 0 && a.InPhase(phase)))
            {
                var all = new List<(float From, float To, int Marks)>();
                foreach (var beat in attack.Beats.Where(b => b.InPhase(phase)))
                {
                    var of = beat.Repeats ? attack.Beats.Last(b => b.Id == beat.Of && !b.Repeats && b.InPhase(phase)) : beat;
                    for (int run = 0; run < beat.Again; run++)
                        all.Add((beat.At + beat.Every * run, beat.At + beat.Every * run + beat.Tell, of.Count * (of.From == BeatFrom.Each ? players : 1)));
                }
                int most = all.Max(a => all.Where(b => b.From <= a.From && a.From < b.To).Sum(b => b.Marks));
                Assert.LessOrEqual(most, new HostConfig().MaxHazardsPerSnapshot, $"{id} {attack.Id} {phase}페이즈");
            }
        }
    }
}
