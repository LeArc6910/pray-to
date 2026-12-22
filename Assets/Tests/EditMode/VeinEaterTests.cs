using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The vein eater of the mining village (2026-11-12, Docs/Bosses.md): most of its attacks are announced only by its
    // own wind-up, the strongest by a warning; it burrows and leaps out of reach and comes down where its target stood,
    // and its frenzy charges three times in a row.
    public class VeinEaterTests
    {
        static readonly Vec2 Spawn = TileMap.Center(20, 5);
        static readonly Vec2 Home = TileMap.Center(20, 26);
        const float ArenaRadius = 8;

        const string Header =
            "boss,id,name,phases,shape,target,telegraph,damage,radius,length,angle,width,count,spread,speed,cooldown,weight,summon,warn\n";

        static BossDefinition With(string rows) =>
            Bosses.Parse(Bosses.BossesHeader + "dummy,허수아비,1000,50,0,2,1,,1,3,10\n", Header + rows).Find("dummy");

        static World Arena(out Boss boss, BossDefinition definition)
        {
            var world = new World(Maps.Room(40), Spawn, Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            boss = world.PlaceBoss(definition, Home, ArenaRadius);
            return world;
        }

        static void Walk(World world, Player player, Vec2 to)
        {
            for (int i = 0; i < 100 && Vec2.Distance(player.Position, to) > 0.001f; i++)
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(2), player.Facing, 10));
        }

        static List<SimEvent> Run(World world, float seconds)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        [Test]
        public void TheSheetSaysWhichAttacksAreAnnouncedOnlyByTheBossItself()
        {
            var eater = Bosses.Shipped.Find("vein_eater");
            Assert.AreEqual("iron_valley", eater.Place);
            // Its claw is marked on the ground like every boss's plain blow (2026-12-03, Docs/Bosses.md 경고 표시).
            Assert.AreEqual(AttackWarning.Marked, eater.Attacks.Single(a => a.Id == "claw").Warning);
            Assert.AreEqual(AttackWarning.Strong, eater.Attacks.Single(a => a.Id == "burrow").Warning);
            // Only the few strongest carry the warning sign over the mark.
            var strong = eater.Attacks.Where(a => a.Warning == AttackWarning.Strong).ToList();
            Assert.That(strong.Count, Is.InRange(2, 4));
            Assert.That(strong.Min(a => BossHits.Takes(eater, a)), Is.GreaterThan(eater.Attacks.Where(a => a.Warning == AttackWarning.Marked).Max(a => BossHits.Takes(eater, a))));
            // Every phase brings attacks of its own.
            for (int phase = 2; phase <= eater.PhaseCount; phase++)
                Assert.IsTrue(eater.Attacks.Any(a => a.Phases.Count > 0 && a.Phases.Min() == phase), $"phase {phase} brings something new");
            // The bosses from before are announced as they always were but for their one finishing blow (2026-11-25,
            // Docs/Difficulty.md): strongly warned, nearly all of the health.
            foreach (var boss in Bosses.Shipped.Bosses.Where(b => b.Id != "vein_eater" && b.Id != "shrine_samurai" && b.Id != "black_knight" && b.Id != "silk_mother" && !b.IsSecond))
            {
                // F3 (2026-11-29, Docs/BossFinishers.md 2): one in the second phase too, teaching the last one.
                Assert.AreEqual(1, boss.Attacks.Count(a => a.Warning == AttackWarning.Strong && a.Phases.SequenceEqual(new[] { 3 })), boss.Id);
                Assert.AreEqual(1, boss.Attacks.Count(a => a.Warning == AttackWarning.Strong && a.Phases.SequenceEqual(new[] { 2, 3 })), boss.Id);
                Assert.AreEqual(2, boss.Attacks.Count(a => a.Warning == AttackWarning.Strong), boss.Id);
                Assert.IsTrue(boss.Attacks.All(a => a.Warning == AttackWarning.Marked || a.Warning == AttackWarning.Strong), boss.Id);
            }
            // Every boss's every attack shows its reach, plain blows too (2026-12-03, Docs/Bosses.md 경고 표시: the owner
            // found the cave warden's unmarked sweep too hard to read), and the sheet no longer takes none.
            foreach (var boss in Bosses.Shipped.Bosses)
                Assert.IsTrue(boss.Attacks.All(a => a.Warning != AttackWarning.Hidden), $"{boss.Id}: {string.Join(", ", boss.Attacks.Where(a => a.Warning == AttackWarning.Hidden).Select(a => a.Id))}");
            var none = Bosses.Parse(Bosses.BossesHeader + "dummy,허수아비,1000,50,0,2,1,,1,3,10\n", Header + "dummy,a,공격,,cone,nearest,1,30,,4,90,,,,,1,1,,none\n");
            Assert.IsFalse(none.Success);
            Assert.IsTrue(none.Errors.Any(e => e.Contains("none")), string.Join(" / ", none.Errors));
            var wrong = Bosses.Parse(Bosses.BossesHeader + "dummy,허수아비,1000,50,0,2,1,,1,3,10\n", Header + "dummy,a,공격,,circle,nearest,1,30,2,,,,1,,,1,1,,loud\n");
            Assert.IsFalse(wrong.Success);
            Assert.IsTrue(wrong.Errors.Any(e => e.Contains("warn")), string.Join(" / ", wrong.Errors));
        }

        [Test]
        public void ABurrowIsOutOfReachUntilItBurstsUpWhereTheTargetStood()
        {
            var world = Arena(out var boss, With("dummy,a,땅속 습격,,burrow,nearest,1.5,50,2.5,,,,8,,8,1,1,,strong\n"));
            var near = world.AddPlayer("near", null);
            Walk(world, near, Home + new Vec2(4, -3));
            var stood = near.Position;

            // A finisher is named and gathers itself a second before its telegraph (2026-11-29).
            Run(world, 0.2f);
            Assert.AreEqual(BossState.Announce, boss.State);
            Assert.IsFalse(boss.Away, "not yet under");
            Assert.AreEqual(0, world.Hazards.Count, "nothing laid while it is named");
            Run(world, World.AnnounceSeconds);
            Assert.AreEqual(BossState.Telegraph, boss.State);
            Assert.IsTrue(boss.Away && boss.Invulnerable, "underground");
            var hazard = world.Hazards.Single();
            Assert.AreEqual(stood, hazard.Position);
            Assert.AreEqual(2.5f, hazard.Size);

            var events = Run(world, 1.4f);
            Assert.IsFalse(boss.Away);
            Assert.Less(Vec2.Distance(boss.Position, stood), 0.01f, "up where the target stood");
            Assert.AreEqual(PlayerStats.BaseHealth - 50, near.Health, 0.01f, "the blast, before any rock");
            Assert.AreEqual(8, world.Projectiles.Count(p => p.Source == boss.Id), "rocks all round");
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Impact && e.Source == boss.Id));
        }

        [Test]
        public void ALeapComesDownInsideTheArenaEvenWhenTheTargetStandsOutside()
        {
            var world = Arena(out var boss, With("dummy,a,대지 분쇄,,leap,farthest,1.2,60,3,,,,,,,1,1,,strong\n"));
            var far = world.AddPlayer("far", null);
            Walk(world, far, Home + new Vec2(0, -ArenaRadius - 3));

            Run(world, 1.4f);
            Assert.LessOrEqual(Vec2.Distance(boss.Position, Home), ArenaRadius - boss.Definition.Radius + 0.01f);
        }

        [Test]
        public void AFrenzyChargesThreeTimesInARow()
        {
            var world = Arena(out var boss, With("dummy,a,광폭 연속 돌진,,charge,nearest,0.8,30,,7,,2,3,,16,2,1,,\n"));
            var player = world.AddPlayer("a", null);
            Walk(world, player, Home + new Vec2(0, -4));

            int charges = 0;
            var before = BossState.Dormant;
            for (int i = 0; i < World.Ticks(4); i++)
            {
                world.Step();
                world.TakeEvents();
                if (boss.State == BossState.Charge && before != BossState.Charge) charges++;
                before = boss.State;
                if (boss.State == BossState.Recover) break;
            }
            Assert.AreEqual(3, charges);
        }

        [Test]
        public void TheViewKnowsWhichAttackTheBossIsOnAndHowPlainlyItsAreasAreShown()
        {
            var definition = With(
                "dummy,a,할퀴기,,cone,nearest,1,30,,4,90,,,,,1,1,,\n" +
                "dummy,b,땅속 습격,,burrow,nearest,1.5,50,2.5,,,,,,,1,0,,strong\n");
            var world = Arena(out var boss, definition);
            var player = world.AddPlayer("a", null);
            Walk(world, player, Home + new Vec2(0, -2.5f));
            Run(world, 0.2f);

            Assert.AreEqual(BossState.Telegraph, boss.State);
            int field = World.BossPhaseField(boss);
            var view = new EntityView(boss.Id, EntityKind.Boss, null, definition, null, boss.Position, boss.Facing, boss.Health, boss.MaxHealth,
                World.BossStateByte(boss), Protocol.WithStatus(field, 0));
            Assert.AreEqual(1, view.Phase);
            Assert.AreEqual("a", view.BossAttack.Id);
            Assert.AreEqual(AttackWarning.Marked, view.BossAttack.Warning);

            // Asleep, a boss is on no attack.
            var sleeper = Arena(out var asleep, definition);
            Assert.AreEqual(1, World.BossPhaseField(asleep));
        }

        // The shrine samurai (2026-11-12): iaido. Every cut is marked through its stance, only its ultimate carries the
        // warning sign; each phase brings cuts of its own; and a draw-dash is over in a blink.
        [Test]
        public void TheSamuraiIsMarkedThroughItsStanceAndDrawsInABlink()
        {
            var samurai = Bosses.Shipped.Find("shrine_samurai");
            Assert.AreEqual("old_temple", samurai.Place);
            Assert.AreEqual(AttackWarning.Strong, samurai.Attacks.Single(a => a.Id == "ougi").Warning);
            // And its second phase's three lotus flashes (F3, 2026-11-29).
            Assert.AreEqual(AttackWarning.Strong, samurai.Attacks.Single(a => a.Id == "renka").Warning);
            Assert.IsTrue(samurai.Attacks.Where(a => a.Id != "ougi" && a.Id != "ougi_ring" && a.Id != "renka").All(a => a.Warning == AttackWarning.Marked));
            for (int phase = 2; phase <= samurai.PhaseCount; phase++)
                Assert.IsTrue(samurai.Attacks.Any(a => a.Phases.Count > 0 && a.Phases.Min() == phase), $"phase {phase} brings something new");
            Assert.IsTrue(samurai.Bursts, "it closes in by rushes");
            foreach (var dash in samurai.Attacks.Where(a => a.Shape == AttackShape.Charge))
            {
                Assert.Less(dash.Length / dash.Speed, 0.3f, $"{dash.Id} is over in a blink");
                Assert.GreaterOrEqual(dash.Telegraph, 0.9f, $"{dash.Id} gives a stance long enough to read");
            }
        }

        // The black knight (2026-11-12): the samurai's opposite. Every blow is marked through a long wind-up and hits far
        // harder than the samurai's; only its leap and its judgement carry the warning sign; each phase brings blows of
        // its own; it walks slowly; and it waits by the hero's hut.
        [Test]
        public void TheKnightIsSlowToStrikeAndStrikesHard()
        {
            var knight = Bosses.Shipped.Find("black_knight");
            var samurai = Bosses.Shipped.Find("shrine_samurai");
            Assert.AreEqual("hero_hut", knight.Place);
            CollectionAssert.AreEquivalent(new[] { "leap", "judgement" }, knight.Attacks.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id));
            Assert.IsTrue(knight.Attacks.All(a => a.Warning != AttackWarning.Hidden), "every blow is marked");
            for (int phase = 2; phase <= knight.PhaseCount; phase++)
                Assert.IsTrue(knight.Attacks.Any(a => a.Phases.Count > 0 && a.Phases.Min() == phase), $"phase {phase} brings something new");
            Assert.Greater(knight.Attacks.Min(a => a.Telegraph), 1.35f, "every wind-up is long");
            Assert.Greater(knight.Attacks.Min(a => a.Telegraph), samurai.Attacks.Average(a => a.Telegraph), "slower than the samurai's on the whole");
            Assert.Greater(knight.Attacks.Average(a => a.Damage), 2 * samurai.Attacks.Average(a => a.Damage), "each blow hits far harder");
            Assert.Less(knight.Speed, samurai.Speed);
            Assert.IsFalse(knight.Bursts, "it walks");
        }

        // A bursting gait (2026-11-12): it rushes in a sudden dart and then all but stops, a little faster than a walk on
        // the whole, so the fastest step is several times its walking pace.
        [Test]
        public void ABurstingBossClosesInByRushes()
        {
            var definition = Bosses.Parse(Bosses.BossesHeader.TrimEnd('\n') + ",gait\n" + "dummy,허수아비,1000,50,0,2,1,,1,3,10,burst\n",
                Header + "dummy,a,베기,,cone,nearest,1,30,,2,90,,,,,1,1,,\n").Find("dummy");
            var world = Arena(out var boss, definition);
            var player = world.AddPlayer("a", null);
            Walk(world, player, Home + new Vec2(0, -7));
            var steps = new List<float>();
            for (int i = 0; i < World.Ticks(0.7f); i++)
            {
                var before = boss.Position;
                world.Step();
                world.TakeEvents();
                if (boss.State != BossState.Approach) break;
                steps.Add(Vec2.Distance(before, boss.Position));
            }
            Assert.That(steps.Count, Is.GreaterThan(5));
            Assert.Greater(steps.Max(), steps.Min() * 8, "a rush and a near stop");
            Assert.Greater(steps.Max() * World.TicksPerSecond, definition.Speed * 4, "the rush is several times its pace");
        }
    }
}
