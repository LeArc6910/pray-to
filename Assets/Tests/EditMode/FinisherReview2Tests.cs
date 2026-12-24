using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The person's second finisher review (2026-11-29, Docs/FinisherReview.md "2차 사유", Docs/FinisherReview2.md): the
    // antlion's maw drags harder than a walk and only rolls get out; the storm brand bursts wider in water and runs
    // further; the prison's crystals burst as they rise and can be broken before the constellation; the vein eater's
    // raid is a plain blow in the third phase and its cave-in rains over two thirds of the arena; the silk mother's webs
    // stay until the web burst; the black knight's leap comes down twice from the second phase; the lotus lanes are
    // wider.
    public class FinisherReview2Tests
    {
        static readonly Vec2 Spawn = TileMap.Center(20, 5);
        static readonly Vec2 Home = TileMap.Center(20, 26);

        static void Walk(World world, Player player, Vec2 to)
        {
            for (int i = 0; i < 200 && Vec2.Distance(player.Position, to) > 0.001f; i++)
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(1.2f), player.Facing, 10));
        }

        static BossDefinition Dummy(string element, string props, params string[] attacks)
        {
            var sheet = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",element,tempo,finisher_rest,edge,props,rage,interlude\n" + $"dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,{element},,,,{props},,\n",
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull,after\n" + string.Concat(attacks.Select(a => "dummy," + a + "\n")));
            Assert.IsTrue(sheet.Success, string.Join("\n", sheet.Errors));
            return sheet.Find("dummy");
        }

        static string Row(string id, string shape, string target, string telegraph, string damage, string radius = "", string length = "",
            string width = "", string count = "", string spread = "", string speed = "", string warn = "", string pool = "", string boost = "",
            string pull = "", string after = "") =>
            string.Join(",", id, id, "", shape, target, telegraph, damage, radius, length, "", width, count, spread, speed, "1", "0", "", warn, pool, "", boost, pull, after);

        static readonly string Idle = string.Join(",", "idle", "idle", "", "circle", "nearest", "9", "1", "0.5", "", "", "", "1", "", "", "9", "1", "", "", "", "", "", "", "");

        static (World World, Boss Boss, Player Player) Awake(BossDefinition definition, Vec2 at, int players = 1)
        {
            var world = new World(Maps.Room(40), Spawn, Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(definition, Home, 10);
            var player = world.AddPlayer("a", null);
            Walk(world, player, at);
            for (int i = 1; i < players; i++) Walk(world, world.AddPlayer("p" + i, null), at + new Vec2(i * 2, 0));
            world.Step();
            return (world, boss, player);
        }

        static void Run(World world, float seconds, bool alive = false)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                if (alive) foreach (var p in world.Players) p.Health = 100000;
                world.Step();
            }
        }

        static void Step(World world, Player player, Vec2 way)
        {
            world.MovePlayer(player.Id, player.Position + way.Normalized * (player.MoveSpeed * World.TickSeconds), way, 1);
            world.Step();
        }

        static void Roll(World world, Player player, Vec2 way)
        {
            Assert.IsTrue(world.Roll(player.Id, way));
            for (int i = 0; i < World.RollTicks; i++)
            {
                world.MovePlayer(player.Id, PlayerMotor.Roll(world.Map, player.Position, way), way, 1, rolling: true);
                world.Step();
            }
        }

        // ---- 1. The antlion's maw ----

        static (World World, Boss Boss, Player Player, long Resolve) Maw(Vec2 at)
        {
            var (world, boss, player) = Awake(Bosses.Shipped.Find("antlion"), at);
            boss.Phase = 3;
            player.Health = 100000;
            Assert.IsTrue(world.ForceAttack(boss, "maw"));
            var mouth = world.Hazards.Single(h => h.Shape == HazardShape.Circle && h.Damage > 0);
            Assert.AreEqual(0, Vec2.Distance(mouth.Position, boss.Home), 0.01f, "in the arena's middle");
            return (world, boss, player, mouth.ResolveTick);
        }

        [Test]
        public void TheMawCannotBeWalkedOutOfFromAnywhere()
        {
            var maw = Bosses.Shipped.Find("antlion").Attacks.Single(a => a.Id == "maw");
            Assert.Greater(maw.Pull, PlayerStats.BaseMoveSpeed, "harder than a walk");
            // From the rim, walking straight out the whole wind-up: dragged in and bitten.
            var (world, boss, player, resolve) = Maw(Home + new Vec2(0, -9));
            var away = new Vec2(0, -1);
            Step(world, player, away);
            float health = player.Health;
            while (world.Tick < resolve) Step(world, player, away);
            Step(world, player, away);
            Assert.Less(player.Health, health, "a walk does not get out");
        }

        [Test]
        public void TwoRollsKeptForTheEndGetOutOfTheMaw()
        {
            // Pulled to its middle, the player keeps their rolls and rolls out twice as it closes: unharmed. A roll is
            // not dragged by a pull stronger than a walk (World.RollsThrough).
            var (world, boss, player, resolve) = Maw(Home + new Vec2(0, -1));
            var away = new Vec2(0, -1);
            Step(world, player, away);
            float health = player.Health;
            long first = resolve - World.RollTicks - World.RollCooldownTicks - 1;
            while (world.Tick < first) Step(world, player, away);
            Assert.Less(Vec2.Distance(player.Position, boss.Home), 1.5f, "dragged near its middle meanwhile");
            Roll(world, player, away);
            while (world.Tick < resolve - World.RollTicks - 1) Step(world, player, away);
            Roll(world, player, away);
            Assert.Greater(Vec2.Distance(player.Position, boss.Home), Bosses.Shipped.Find("antlion").Attacks.Single(a => a.Id == "maw").Radius + World.PlayerRadius, "out of its mouth");
            Run(world, 0.3f);
            Assert.AreEqual(health, player.Health, "two rolls get out");

            // The same two rolls early, then walking: dragged back in.
            (world, boss, player, resolve) = Maw(Home + new Vec2(0, -1));
            Step(world, player, away);
            Roll(world, player, away);
            Run(world, World.RollCooldownSeconds - World.RollSeconds + 0.05f);
            Roll(world, player, away);
            health = player.Health;
            while (world.Tick <= resolve) Step(world, player, away);
            Assert.Less(player.Health, health, "rolls spent early are wasted");
        }

        [Test]
        public void AGentlePullStillDragsARoll()
        {
            Assert.IsFalse(World.RollsThrough(PlayerStats.BaseMoveSpeed * 0.7f, true), "only a pull past a walk");
            Assert.IsTrue(World.RollsThrough(PlayerStats.BaseMoveSpeed, true));
            Assert.IsFalse(World.RollsThrough(PlayerStats.BaseMoveSpeed + 2, false));
            var bad = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",tempo,finisher_rest,edge,props,rage\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,,,,,\n",
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull\n" + "dummy,ring,ring,,ring,nearest,2,1,4,6,,,,,,1,1,,strong,,,,6\n");
            Assert.IsFalse(bad.Success, "only a circle may drag past a walk");
        }

        // ---- 2. The storm brand ----

        [Test]
        public void AFloodsBoltInWaterBurstsWiderAndRunsFurther()
        {
            var definition = Dummy("lightning", "2:puddle*2", Row("brand", "circle", "each", "1.4", "100", radius: "1.4", count: "1", warn: "strong",
                boost: "2:flood=7"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -5));
            world.DamageBoss(boss, player.Id, (int)(boss.MaxHealth * 0.4f), false);
            Run(world, boss.Definition.Roar + 0.1f);
            Assert.IsTrue(world.ForceAttack(boss, "brand", announce: true));
            // Into a puddle while it is named.
            var puddle = world.Props.Where(p => p.Kind == PropKind.Puddle).OrderBy(p => Vec2.Distance(p.Position, player.Position)).First();
            Walk(world, player, puddle.Position + new Vec2(0.5f, 0));
            Run(world, World.AnnounceSeconds + 0.05f);
            var bolt = world.Hazards.Where(h => h.Damage == 100).OrderBy(h => Vec2.Distance(h.Position, player.Position)).First();
            Assert.AreEqual(1.4f * World.FloodGrow, bolt.Size, 1e-4f, "wider in the water");
            var flash = world.Hazards.Single(h => Vec2.Distance(h.Position, puddle.Position) < 1e-3f && h.Damage > 0 && h.Damage != 100);
            Assert.AreEqual(puddle.Radius * World.FloodFlash, flash.Size, 1e-4f, "its puddle wider too");
            var puddles = world.Props.Where(p => p.Kind == PropKind.Puddle).ToList();
            bool Lit(BossProp p) => world.Hazards.Any(h => h.Damage > 0 && Vec2.Distance(h.Position, p.Position) < 1e-3f && h.Size == p.Radius * World.FloodFlash);
            foreach (var next in puddles.Where(q => q != puddle && Vec2.Distance(q.Position, puddle.Position) <= (q.Radius + puddle.Radius) * World.FloodReach))
                Assert.IsTrue(Lit(next), "it runs on further than touching");
        }

        // ---- 3·4. The prison and the constellation ----

        static BossDefinition Queen() => Dummy("", "",
            Row("prison", "circle", "each", "1.6", "100", radius: "2.5", count: "1", warn: "strong", pool: "cage:10"),
            Row("hail", "order", "nearest", "1.6", "50", radius: "5.6", count: "6", spread: "0.35", warn: "strong", after: "prison"), Idle);

        [Test]
        public void ThePrisonsCrystalsBurstAsTheyRiseAndTakeSevenHundredthsOfTheBoss()
        {
            var (world, boss, player) = Awake(Queen(), Home + new Vec2(0, -6));
            Assert.IsTrue(world.ForceAttack(boss, "prison"));
            var rises = world.Hazards.Where(h => h.Size == World.CageBurst).ToList();
            Assert.AreEqual(World.CageCrystals, rises.Count);
            Assert.IsTrue(rises.All(r => r.Damage == (int)MathF.Round(100 * World.CageBurstShare)), "a burst round each");
            // Standing where one rises: struck as it lands.
            Walk(world, player, rises[0].Position + new Vec2(1, 0));
            // A friend in the fight across the floor: should the player fall, the fight goes on (Docs/BossEncounters.md 2절).
            var friend = world.AddPlayer("b", null);
            friend.Position = Home - (rises[0].Position - Home);
            world.JoinFight(boss, friend);
            world.Step();
            float health = player.Health;
            Run(world, 1.7f);
            Assert.Less(player.Health, health, "struck where it rose");
            var crystals = world.Props.Where(p => p.Kind == PropKind.Crystal).ToList();
            Assert.AreEqual(World.CageCrystals, crystals.Count);
            Assert.IsTrue(crystals.All(c => c.Breakable && Math.Abs(c.MaxHealth - boss.MaxHealth * World.CageCrystalShare) < 1), "seven hundredths of the boss each");
        }

        [Test]
        public void BrokenCrystalsDoNotBurstAndWithNoneTheConstellationWaitsForAnotherPrison()
        {
            var (world, boss, player) = Awake(Queen(), Home + new Vec2(0, -6));
            Assert.IsTrue(world.ForceAttack(boss, "prison"));
            Run(world, 1.7f, true);
            var crystals = world.Props.Where(p => p.Kind == PropKind.Crystal).ToList();
            world.ForceBreak(crystals[0]);
            Assert.IsTrue(world.ForceAttack(boss, "hail"));
            var bursts = world.Hazards.Where(h => h.Order > 0).ToList();
            Assert.AreEqual(World.CageCrystals - 1, bursts.Count, "not where one was broken");
            // Broken while it lights: its burst is gone too.
            world.ForceBreak(crystals[1]);
            Assert.AreEqual(World.CageCrystals - 2, world.Hazards.Count(h => h.Order > 0));
            Assert.IsFalse(world.Hazards.Any(h => h.Order > 0 && Vec2.Distance(h.Position, crystals[1].Position) < 1e-3f));
            Run(world, 6, true);
            // Every one broken: the constellation is not ready until another prison stands.
            Assert.IsTrue(world.ForceAttack(boss, "prison"));
            Run(world, 1.7f, true);
            foreach (var crystal in world.Props.Where(p => p.Kind == PropKind.Crystal).ToList()) world.ForceBreak(crystal);
            Run(world, 6, true);
            var hail = boss.Definition.Attacks.Single(a => a.Id == "hail");
            Assert.IsFalse(world.FinisherReady(boss, hail), "nothing to burst");
        }

        [Test]
        public void TheShippedConstellationStillLeavesAWayThroughWithoutBreaking()
        {
            // Just outside a crystal that has burst, every other crystal's blast is out of reach: the way through is to
            // stand behind the last to burst and then go round behind the first (Docs/FinisherReview2.md).
            var queen = Bosses.Shipped.Find("crystal_queen");
            var hail = queen.Attacks.Single(a => a.Id == "shard_hail");
            var (world, boss, _) = Awake(Dummy("", "", Row("prison", "circle", "each", "1.6", "50", radius: "2.5", count: "1", warn: "strong", pool: "cage:10"), Idle),
                Home + new Vec2(0, -6));
            Assert.IsTrue(world.ForceAttack(boss, "prison"));
            Run(world, 1.7f);
            var crystals = world.Props.Where(p => p.Kind == PropKind.Crystal).Select(p => p.Position).ToList();
            foreach (var crystal in crystals)
            {
                var behind = crystal + (crystal - boss.Home).Normalized * 1.0f;
                Assert.Less(Vec2.Distance(behind, boss.Home), World.FloorRadius(boss) - World.PlayerRadius, "on the floor");
                Assert.IsTrue(crystals.Where(c => Vec2.Distance(c, crystal) > 1e-3f).All(c => Vec2.Distance(c, behind) > hail.Radius + World.PlayerRadius), "out of the others' reach");
            }
        }

        // ---- 5·6. The lotus lanes and the black knight's leap ----

        [Test]
        public void TheLotusLanesAreHalfAgainAsWideAndTheLeapComesDownThreeTimes()
        {
            var renka = Bosses.Shipped.Find("shrine_samurai").Attacks.Single(a => a.Id == "renka");
            Assert.AreEqual(3.4f * 1.5f, renka.Width, 0.01f);
            var leap = Bosses.Shipped.Find("black_knight").Attacks.Single(a => a.Id == "leap");
            // Twice from the second phase since 2026-11-29, and three times in one attack since it is his finisher.
            foreach (int phase in new[] { 2, 3 })
                Assert.AreEqual(3, leap.ForPhase(phase).Beats.Count(b => b.InPhase(phase) && b.Id.StartsWith("knot")), $"phase {phase}");
        }

        [Test]
        public void TheLotusRunsKeepToTheLanesTheyShowed()
        {
            // 2026-11-29, the person: the runs go down the lanes shown first. Every tick of every run the boss is on the
            // lane shown for it, from its start along its way; at the far rim it stops rather than slide along it.
            foreach (var at in new[] { new Vec2(0, -5), new Vec2(3, 2), new Vec2(-6, 1) })
            {
                var (world, boss, player) = Awake(Bosses.Shipped.Find("shrine_samurai"), Home + at);
                boss.Phase = 2;
                var renka = boss.Definition.Attacks.Single(a => a.Id == "renka").ForPhase(2);
                Assert.IsTrue(world.ForceAttack(boss, "renka"));
                var lanes = new System.Collections.Generic.List<Hazard>();
                int runs = 0;
                bool charging = false;
                for (int i = 0; i < World.Ticks(8) && boss.Attack != null; i++)
                {
                    var before = boss.Position;
                    foreach (var p in world.Players) p.Health = 100000;
                    world.Step();
                    if (runs == 3 && boss.State != BossState.Charge) break;
                    foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line && h.Damage == 0))
                        if (!lanes.Contains(h)) lanes.Add(h);
                    if (boss.State != BossState.Charge) { charging = false; continue; }
                    if (!charging) runs++;
                    charging = true;
                    Assert.LessOrEqual(runs, lanes.Count, "each run was shown first");
                    var lane = lanes[runs - 1];
                    foreach (var spot in new[] { before, boss.Position })
                    {
                        var off = spot - lane.Position;
                        float along = Vec2.Dot(off, lane.Direction);
                        float aside = MathF.Abs(Vec2.Dot(off, new Vec2(-lane.Direction.Y, lane.Direction.X)));
                        Assert.Less(aside, 0.05f, $"run {runs} on its lane ({at})");
                        Assert.That(along, Is.InRange(-0.05f, lane.Size + 0.05f), $"run {runs} along its lane ({at})");
                    }
                    Assert.AreEqual(renka.Width, lane.Width, 1e-4f);
                }
                Assert.AreEqual(3, lanes.Count);
                Assert.AreEqual(3, runs, "three runs");
            }
        }

        // ---- 7. The silk mother's webs ----

        [Test]
        public void TheDropsWebsStayUntilTheWebBurstAndPileUpAgainAfter()
        {
            var definition = Dummy("", "",
                Row("drop", "leap", "nearest", "1.2", "10", radius: "2", speed: "7", warn: "strong", pool: "web:burst"),
                Row("burst", "pluck", "self", "2.0", "10", radius: "2", warn: "strong", after: "drop"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -5));
            player.Health = 100000;
            int Webs() => world.Hazards.Count(h => h.Shape == HazardShape.Web && h.Source == boss.Id);
            for (int i = 0; i < World.MaxPools + 2; i++)
            {
                var to = Home + Vec2.FromAngle(i * 1.1f) * 5;
                for (int k = 0; k < 400 && Vec2.Distance(player.Position, to) > 0.01f; k++)
                {
                    world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(0.3f), player.Facing, 10);
                    if (true) player.Health = 100000;
                    world.Step();
                }
                Assert.IsTrue(world.ForceAttack(boss, "drop"));
                Run(world, 3, true);
            }
            Assert.AreEqual(World.MaxPools, Webs(), "as many as the floor holds, the oldest giving way");
            Run(world, 60, true);
            Assert.AreEqual(World.MaxPools, Webs(), "a minute on, still there");
            Assert.IsTrue(world.ForceAttack(boss, "burst"));
            Run(world, 2.2f, true);
            Assert.AreEqual(0, Webs(), "burst and gone");
            Assert.IsTrue(world.ForceAttack(boss, "drop"));
            Run(world, 3, true);
            Assert.AreEqual(1, Webs(), "and they pile up again after");
        }

        // ---- 8·9. The vein eater ----

        [Test]
        public void TheVeinEatersCaveInRainsOverTwoThirdsOfTheArenaAsThickAsBefore()
        {
            var cave = Bosses.Shipped.Find("vein_eater").Attacks.Single(a => a.Id == "cave_in");
            Assert.AreEqual(WorldGenerator.ArenaRadius * 2 / 3f, cave.Spread, 0.1f, "two thirds of the arena");
            // As many rocks to a tile of floor each second as the old rain (3.5 tiles round, six a second, 1.3 wide).
            float before = 6 * 2 / 3f * 1.3f * 1.3f / (3.5f * 3.5f);
            float now = cave.Speed * 2 / 3f * cave.Radius * cave.Radius / (cave.Spread * cave.Spread);
            Assert.AreEqual(before, now, before * 0.2f, "as thick");

            int Rocks(int players)
            {
                var (world, boss, _) = Awake(Bosses.Shipped.Find("vein_eater"), Home + new Vec2(0, -2), players);
                boss.Phase = 3;
                foreach (var p in world.Players) p.Health = 1000000;
                Assert.IsTrue(world.ForceAttack(boss, "cave_in"));
                var seen = new System.Collections.Generic.HashSet<int>();
                float far = 0;
                for (int i = 0; i < World.Ticks(5); i++)
                {
                    world.Step();
                    foreach (var p in world.Players) p.Health = 1000000;
                foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Circle && h.Size == cave.Radius))
                    {
                        if (!seen.Add(h.Id)) continue;
                        Assert.LessOrEqual(Vec2.Distance(h.Position, boss.Home), World.FloorRadius(boss), "on the floor");
                        far = Math.Max(far, Vec2.Distance(h.Position, Home + new Vec2(0, -2)));
                    }
                }
                Assert.Greater(far, 4.5f, "further than the old 3.5 tiles");
                return seen.Count;
            }
            int alone = Rocks(1), two = Rocks(2);
            Assert.AreEqual(cave.Count, alone, 1);
            Assert.Less(two, alone * 1.5f, "shared out among two, not twice the rocks");
        }
    }
}
