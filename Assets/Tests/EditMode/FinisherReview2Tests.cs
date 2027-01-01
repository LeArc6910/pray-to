using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The person's second finisher review (2026-11-29, Docs/FinisherReview.md "2차 사유", Docs/FinisherReview2.md): the
    // antlion's maw drags harder than a walk and only rolls get out; the storm brand bursts wider in water and runs
    // further; the prison's crystals burst as they rise and can be broken before the constellation; the vein eater's
    // raid is a plain blow in the third phase and its cave-in rains over two thirds of the arena; the silk mother's webs
    // stay until the web burst; the black knight's leap comes down twice from the second phase.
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

        // Remade (Docs/BossRemake.md 4): it no longer draws the player in. The funnel's walls come down in turn onto its
        // middle, which caves in twice, for near nine seconds.
        // `every`: a roll that way each so many seconds from the second given, as long as one is ready, and a walk between.
        static float HurtByTheMaw(Vec2 at, Vec2 way, float every = 0, float from = 0)
        {
            var (world, boss, player) = Awake(Bosses.Shipped.Find("antlion"), Home + at);
            boss.Phase = 3;
            player.Health = 100000;
            Assert.IsTrue(world.ForceAttack(boss, "maw"));
            float hurt = 0;
            for (int i = 0; i < World.Ticks(9.5f); i++)
            {
                if (boss.State == BossState.Recover) boss.StateTicks = World.Ticks(5);
                float before = player.Health;
                int due = i - World.Ticks(from);
                if (every > 0 && due >= 0 && due % World.Ticks(every) == 0 && player.RollCharges.Ready > 0) Roll(world, player, way);
                else if (way.X == 0 && way.Y == 0) world.Step();
                else Step(world, player, way);
                hurt += System.Math.Max(0, before - player.Health);
            }
            return hurt;
        }

        [Test]
        public void TheMawCannotBeWalkedOutOfFromAnywhere([Values(-9f, -5f, -1f)] float down)
        {
            var maw = Bosses.Shipped.Find("antlion").Attacks.Single(a => a.Id == "maw");
            Assert.AreEqual(0, maw.Pull, "the sand comes to the player, not the player to the maw");
            Assert.Greater(HurtByTheMaw(new Vec2(0, down), Vec2.Zero), 0, "standing still is buried");
            Assert.Greater(HurtByTheMaw(new Vec2(0, down), new Vec2(0, -1)), 0, "walking straight up the slope runs into what comes down");
        }

        [Test]
        public void RollsKeptForTheMawAreNotEnoughByThemselves([Values(-9f, -5f, -1f)] float down)
        {
            Assert.Greater(HurtByTheMaw(new Vec2(0, down), new Vec2(0, -1), 1.3f, 1.2f), 0, "rolling straight out as each comes down");
            foreach (float from in new[] { 0f, 0.6f, 1.2f, 1.8f, 2.4f })
                Assert.Greater(HurtByTheMaw(new Vec2(0, down), new Vec2(0, -1), World.RollGapSeconds + World.TickSeconds, from), 0, $"all three at once from {from} seconds in");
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

        // ---- 6. The black knight's leap (the lotus lanes, 5, are the samurai's own cuts since 2026-12-24: ShrineSamuraiTests) ----

        [Test]
        public void TheLeapComesDownThreeTimesFromTheSecondPhase()
        {
            var leap = Bosses.Shipped.Find("black_knight").Attacks.Single(a => a.Id == "leap");
            // Twice from the second phase since 2026-11-29, and three times in one attack since it is his finisher.
            foreach (int phase in new[] { 2, 3 })
                Assert.AreEqual(3, leap.ForPhase(phase).Beats.Count(b => b.InPhase(phase) && b.Id.StartsWith("knot")), $"phase {phase}");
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

        // The rain over two thirds of the arena became his mine coming down, one tunnel of it after another (World.VeinEater.cs).
        [Test]
        public void TheVeinEatersCaveInBringsHisWholeMineDown()
        {
            var cave = Bosses.Shipped.Find("vein_eater").Attacks.Single(a => a.Id == "cave_in");
            Assert.AreEqual(AttackShape.Beats, cave.Shape);
            // He digs all three of them first; then every one that stands falls in, and none of it before it is dug.
            var dig = cave.Beats.Single(b => b.Id == "dig");
            var fall = cave.Beats.Single(b => b.Id == "fall");
            Assert.AreEqual(BeatFrom.Device, fall.From);
            Assert.AreEqual(World.MostTunnels * World.SeamPieces, dig.Again);
            Assert.AreEqual(World.MostTunnels, fall.Again);
            Assert.Greater(fall.FirstLands, dig.LastLands);
        }
    }
}
