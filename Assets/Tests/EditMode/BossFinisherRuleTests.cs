using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The finisher rules of 2026-11-29 (Docs/BossFinishers.md 결정): each finisher waits 12 s from its own cast, any
    // waits 5 s after the last was over, one with an after comes only once that one was cast since it last came and
    // what that one leaves still stands, and a finisher is named a second before its telegraph is laid, the boss
    // standing still meanwhile. The owner's picks: the vein eater's quake and the silk mother's eight legs are plain
    // heavy blows now, and every second phase finisher comes in the third too.
    public class BossFinisherRuleTests
    {
        static readonly Vec2 Spawn = TileMap.Center(20, 5);
        static readonly Vec2 Home = TileMap.Center(20, 26);
        const string AttackColumns = ",warn,pool,follow,boost,pull,after";

        // One boss with the rows given (attack columns from id on).
        static BossDefinition Dummy(params string[] attacks)
        {
            var data = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",tempo\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,10,\n",
                Bosses.AttacksHeader.TrimEnd('\n') + AttackColumns + "\n" + string.Concat(attacks.Select(a => "dummy," + a + "\n")));
            Assert.IsTrue(data.Success, string.Join(" / ", data.Errors));
            return data.Find("dummy");
        }

        static (World World, Boss Boss, Player Player) Awake(BossDefinition definition)
        {
            var world = new World(Maps.Room(40), Spawn, Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(definition, Home, 8);
            var player = world.AddPlayer("a", null);
            var to = Home + new Vec2(0, -4);
            for (int i = 0; i < 100 && Vec2.Distance(player.Position, to) > 0.001f; i++)
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(2), player.Facing, 10));
            world.Step();
            return (world, boss, player);
        }

        // A finisher cast: its id, the tick it was named and the tick the boss chose again after it.
        sealed class Cast
        {
            public string Id;
            public long Start;
            public long End = -1;
        }

        // Runs the fight for the seconds given with the player unhurt, noting every finisher cast.
        static List<Cast> Watch(World world, Boss boss, Player player, float seconds, System.Action<Cast> onCast = null)
        {
            var casts = new List<Cast>();
            Cast open = null;
            var before = boss.State;
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                world.Step();
                player.Health = System.Math.Max(player.Health, 1000);
                if (boss.State == BossState.Announce && before != BossState.Announce)
                {
                    if (open != null && open.End < 0) open.End = world.Tick;
                    open = new Cast { Id = boss.Attack.Base.Id, Start = world.Tick };
                    casts.Add(open);
                    onCast?.Invoke(open);
                }
                else if (open != null && open.End < 0 && boss.State == BossState.Approach && before != BossState.Approach) open.End = world.Tick;
                before = boss.State;
            }
            return casts;
        }

        [Test]
        public void EachFinisherWaitsTwelveSecondsFromItsOwnCast()
        {
            var (world, boss, player) = Awake(Dummy(
                "big,필살,,circle,nearest,1.2,30,2,,,,1,,,0.5,50,,strong,,,,,",
                "slam,내려찍기,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,,,,,,"));
            var casts = Watch(world, boss, player, 90);
            Assert.Greater(casts.Count, 4, "it still comes");
            for (int i = 1; i < casts.Count; i++)
                Assert.GreaterOrEqual(casts[i].Start - casts[i - 1].Start, World.Ticks(World.FinisherCooldown) - 1, "no sooner than its cooldown");
            Assert.AreEqual(12, World.FinisherCooldown);
        }

        [Test]
        public void AnyFinisherWaitsFiveSecondsAfterTheLastWasOver()
        {
            var (world, boss, player) = Awake(Dummy(
                "one,필살 하나,,circle,nearest,1.2,30,2,,,,1,,,0.5,50,,strong,,,,,",
                "two,필살 둘,,circle,nearest,1.2,30,2,,,,1,,,0.5,50,,strong,,,,,",
                "slam,내려찍기,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,,,,,,"));
            var casts = Watch(world, boss, player, 90);
            Assert.Greater(casts.Count, 6, "they still come");
            Assert.IsTrue(casts.Any(c => c.Id == "one") && casts.Any(c => c.Id == "two"));
            for (int i = 1; i < casts.Count; i++)
            {
                Assert.Greater(casts[i - 1].End, casts[i - 1].Start, "it was over before the next");
                Assert.GreaterOrEqual(casts[i].Start - casts[i - 1].End, World.Ticks(World.FinisherGap) - 1, "five seconds between");
            }
            // With two, the gap and not the cooldown sets the pace: one comes again sooner than two cooldowns.
            Assert.Less(casts.Zip(casts.Skip(1), (a, b) => b.Start - a.Start).Min(), World.Ticks(World.FinisherCooldown));
            Assert.AreEqual(5, World.FinisherGap);
        }

        [Test]
        public void AFinisherWithAnAfterComesOnlyOnceThatOneWasCastAndWhatItLeftStands()
        {
            var (world, boss, player) = Awake(Dummy(
                "drop,거미줄 내려찍기,,circle,nearest,1.2,30,2,,,,1,,,0.5,20,,strong,web:30,,,,",
                "burst,그물 폭발,,pluck,self,1.2,30,1.5,,,,,,,0.5,80,,strong,,,,,drop",
                "slam,내려찍기,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,,,,,,"));
            Assert.AreEqual("drop", boss.Definition.Attacks.Single(a => a.Id == "burst").After.Id);
            var websAtBurst = new List<int>();
            var casts = Watch(world, boss, player, 120, cast =>
            {
                if (cast.Id == "burst") websAtBurst.Add(world.Hazards.Count(h => h.Shape == HazardShape.Web && h.Source == boss.Id));
            });
            Assert.IsTrue(casts.Any(c => c.Id == "burst"), "it comes");
            for (int i = 0; i < casts.Count; i++)
            {
                if (casts[i].Id != "burst") continue;
                Assert.Greater(i, 0, "never first");
                Assert.AreEqual("drop", casts[i - 1].Id, "a drop since the last burst");
            }
            Assert.IsTrue(websAtBurst.All(n => n > 0), "a web stands to pluck");

            // Its webs gone, the drop comes first again.
            var (quiet, mother, p) = Awake(Dummy(
                "drop,거미줄 내려찍기,,circle,nearest,1.2,30,2,,,,1,,,0.5,20,,strong,web:30,,,,",
                "burst,그물 폭발,,pluck,self,1.2,30,1.5,,,,,,,0.5,80,,strong,,,,,drop",
                "slam,내려찍기,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,,,,,,"));
            var burst = mother.Definition.Attacks.Single(a => a.Id == "burst");
            Assert.IsFalse(quiet.FinisherReady(mother, burst), "never before the drop");
            Assert.IsTrue(quiet.ForceAttack(mother, "drop"));
            // Stepped until the burst may come (the drop over and the gap run), before the boss chooses it.
            for (int i = 0; i < World.Ticks(20) && !quiet.FinisherReady(mother, burst); i++)
            {
                quiet.Step();
                p.Health = System.Math.Max(p.Health, 1000);
            }
            Assert.IsTrue(quiet.Hazards.Any(h => h.Shape == HazardShape.Web), "the drop left a web");
            Assert.IsTrue(quiet.FinisherReady(mother, burst), "after the drop, its web standing");
            quiet.Hazards.ToList().ForEach(h => { if (h.Shape == HazardShape.Web) h.ResolveTick = quiet.Tick; });
            for (int i = 0; i < 3; i++) quiet.Step();
            Assert.IsFalse(quiet.Hazards.Any(h => h.Shape == HazardShape.Web));
            Assert.IsFalse(quiet.FinisherReady(mother, burst), "its web gone");
        }

        [Test]
        public void TheSheetSaysAfterOnlyBetweenFinishers()
        {
            string header = Bosses.BossesHeader.TrimEnd('\n') + ",tempo\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,10,\n";
            string attacks = Bosses.AttacksHeader.TrimEnd('\n') + AttackColumns + "\n";
            Assert.IsFalse(Bosses.Parse(header, attacks + "dummy,a,가,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,strong,,,,,nobody\n").Success, "an attack of its own");
            Assert.IsFalse(Bosses.Parse(header, attacks + "dummy,a,가,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,strong,,,,,a\n").Success, "not itself");
            Assert.IsFalse(Bosses.Parse(header, attacks
                + "dummy,a,가,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,,,,,,\n"
                + "dummy,b,나,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,strong,,,,,a\n").Success, "a finisher after a finisher");
        }

        [Test]
        public void AFinisherIsNamedASecondBeforeItsTelegraphTheBossStandingStill()
        {
            var (world, boss, player) = Awake(Dummy(
                "big,필살,,circle,nearest,1.2,30,2,,,,1,,,0.5,50,,strong,,,,,",
                "slam,내려찍기,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,,,,,,"));
            int named = 0;
            for (int i = 0; i < World.Ticks(60) && named < 3; i++)
            {
                world.Step();
                player.Health = System.Math.Max(player.Health, 1000);
                if (boss.State != BossState.Announce) continue;
                named++;
                Assert.AreEqual("big", boss.Attack.Base.Id);
                var at = boss.Position;
                int hazards = world.Hazards.Count(h => h.Source == boss.Id);
                long start = world.Tick;
                while (boss.State == BossState.Announce)
                {
                    Assert.AreEqual(hazards, world.Hazards.Count(h => h.Source == boss.Id), "nothing laid while it is named");
                    Assert.AreEqual(at, boss.Position, "it stands still");
                    world.Step();
                }
                Assert.AreEqual(BossState.Telegraph, boss.State);
                Assert.AreEqual(World.Ticks(World.AnnounceSeconds), world.Tick - start + 1, 1, "a second");
                Assert.Greater(world.Hazards.Count(h => h.Source == boss.Id), hazards, "then laid");
            }
            Assert.AreEqual(3, named);
            // An ordinary blow is laid at once.
            var (plain, slammer, p) = Awake(Dummy("slam,내려찍기,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,,,,,,"));
            for (int i = 0; i < World.Ticks(20); i++)
            {
                plain.Step();
                p.Health = System.Math.Max(p.Health, 1000);
                Assert.AreNotEqual(BossState.Announce, slammer.State);
            }
        }

        [Test]
        public void AFinisherIsNeverTheSecondAttackLaidAlongAnother()
        {
            // Phase 3 lays a second area attack half the time; a finisher is only ever the one chosen (and named).
            var (world, boss, player) = Awake(Dummy(
                "big,필살,,circle,nearest,1.2,30,2,,,,1,,,0.5,1,,strong,,,,,",
                "slam,내려찍기,,circle,nearest,1.2,30,2,,,,1,,,0.5,50,,,,,,,"));
            boss.Phase = 3;
            for (int i = 0; i < World.Ticks(60); i++)
            {
                world.Step();
                player.Health = System.Math.Max(player.Health, 1000);
                if (boss.Attack?.Base.Id == "slam")
                    Assert.IsFalse(world.Hazards.Any(h => h.Source == boss.Id && h.Cause == World.CauseOf(boss, "big")), "no finisher laid with a slam");
            }
        }

        [Test]
        public void TheOwnersPicksAreInTheSheet()
        {
            var shipped = Bosses.Shipped;
            // Demoted to plain heavy blows: no warning sign, no name, a heavy blow's share.
            foreach (var (bossId, id) in new[] { ("vein_eater", "quake"), ("silk_mother", "eight_legs") })
            {
                var attack = shipped.Find(bossId).Attacks.Single(a => a.Id == id);
                Assert.AreNotEqual(AttackWarning.Strong, attack.Warning, id);
                Assert.AreEqual(HitKind.Heavy, DamageBands.KindOf(attack), id);
                Assert.That(attack.Weight, Is.LessThanOrEqualTo(10), id);
            }
            // One finisher a phase for the three: the second phase's on into the third.
            foreach (var (bossId, two, three) in new[] { ("vein_eater", "burrow", "cave_in"), ("black_knight", "leap", "judgement"), ("silk_mother", "thread_drop", "web_burst") })
            {
                var boss = shipped.Find(bossId);
                var strong = boss.Attacks.Where(a => a.Warning == AttackWarning.Strong && a.Weight > 0).Select(a => a.Id).ToList();
                CollectionAssert.AreEquivalent(new[] { two, three }, strong, bossId);
                // Finisher review 2 (2026-11-29): the vein eater's raid is a plain blow in the third phase (its own row).
                CollectionAssert.AreEqual(bossId == "vein_eater" ? new[] { 2 } : new[] { 2, 3 }, boss.Attacks.Single(a => a.Id == two).Phases, two);
                CollectionAssert.AreEqual(new[] { 3 }, boss.Attacks.Single(a => a.Id == three).Phases, three);
            }
            var deep = shipped.Find("vein_eater").Attacks.Single(a => a.Id == "deep_burrow");
            CollectionAssert.AreEqual(new[] { 3 }, deep.Phases);
            Assert.AreNotEqual(AttackWarning.Strong, deep.Warning);
            Assert.AreEqual(HitKind.Heavy, DamageBands.KindOf(deep));
            // Every second phase finisher comes in the third too, but the vein eater's raid (finisher review 2).
            foreach (var boss in shipped.Bosses)
                foreach (var attack in boss.Attacks.Where(a => a.Warning == AttackWarning.Strong && a.Phases.Contains(2)))
                    if (!(boss.Id == "vein_eater" && attack.Id == "burrow")) Assert.IsTrue(attack.Phases.Contains(3), $"{boss.Id} {attack.Id}");
            // Where the second lays the way through the third, the third comes after it.
            var afters = shipped.Bosses.SelectMany(b => b.Attacks.Where(a => a.After != null).Select(a => $"{b.Id}:{a.Id}<{a.After.Id}")).ToList();
            CollectionAssert.AreEquivalent(new[] { "cave_warden:core_burst<rockfall", "crystal_queen:shard_hail<prison", "silk_mother:web_burst<thread_drop" }, afters);
        }

        [Test]
        public void TheSilkMothersNetFollowsEveryDrop()
        {
            var mother = Bosses.Shipped.Find("silk_mother");
            var world = new World(Maps.Room(40), Spawn, Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(mother, Home, 8);
            var player = world.AddPlayer("a", null);
            var to = Home + new Vec2(0, -4);
            for (int i = 0; i < 100 && Vec2.Distance(player.Position, to) > 0.001f; i++)
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(2), player.Facing, 10));
            world.Step();
            boss.Phase = 3;
            int net = World.CauseOf(boss, "silk_net");
            Assert.IsTrue(world.ForceAttack(boss, "thread_drop"));
            int nets = 0;
            var seen = new HashSet<int>();
            for (int i = 0; i < World.Ticks(8); i++)
            {
                world.Step();
                player.Health = System.Math.Max(player.Health, 100000);
                foreach (var h in world.Hazards.Where(h => h.Cause == net && seen.Add(h.Id))) nets++;
            }
            // Phase 3 drops twice (boost repeat=1), and the net comes after each.
            Assert.GreaterOrEqual(nets, 2, "a net after each drop");
        }
    }
}
