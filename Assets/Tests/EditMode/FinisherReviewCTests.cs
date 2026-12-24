using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The person's finisher review, bundle C (2026-11-29, Docs/FinisherReview.md, Docs/BossFinishers.md 9): the vein
    // eater's raid flings rocks nearly as hard as it rises and its cave-in is a rain of rocks one after another round where
    // everyone stands; the silk mother spins webs over the floor before they burst; the antlion's swallow runs fast
    // until it is under its target and bursts a moment later (a roll, not a walk, gets out); its maw draws longer and
    // harder.
    public class FinisherReviewCTests
    {
        static readonly Vec2 Spawn = TileMap.Center(20, 5);
        static readonly Vec2 Home = TileMap.Center(20, 26);

        static void Walk(World world, Player player, Vec2 to)
        {
            for (int i = 0; i < 200 && Vec2.Distance(player.Position, to) > 0.001f; i++)
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(1.2f), player.Facing, 10));
        }

        static BossDefinition Dummy(params string[] attacks)
        {
            var data = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",tempo,finisher_rest,edge,props,rage\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,,,,,\n",
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull\n" + string.Concat(attacks.Select(a => "dummy," + a + "\n")));
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            return data.Find("dummy");
        }

        static string Row(string id, string shape, string target, string telegraph, string damage, string radius = "", string length = "",
            string width = "", string count = "", string spread = "", string speed = "", string cooldown = "1", string weight = "0", string warn = "") =>
            string.Join(",", id, id, "", shape, target, telegraph, damage, radius, length, "", width, count, spread, speed, cooldown, weight, "", warn, "", "", "", "");

        static readonly string Idle = Row("idle", "circle", "nearest", "9", "1", radius: "0.5", count: "1", cooldown: "9", weight: "1");

        static (World World, Boss Boss, Player Player) Awake(BossDefinition definition, Vec2 at)
        {
            var world = new World(Maps.Room(40), Spawn, Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(definition, Home, 10);
            var player = world.AddPlayer("a", null);
            Walk(world, player, at);
            world.Step();
            return (world, boss, player);
        }

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        static void Step(World world, Player player, Vec2 way)
        {
            Assert.IsTrue(world.MovePlayer(player.Id, player.Position + way.Normalized * (player.MoveSpeed * World.TickSeconds), way, 1));
            world.Step();
        }

        [Test]
        public void TheRaidsRocksHitByTheirWidthAndOtherRocksForAThird()
        {
            var eater = Bosses.Shipped.Find("vein_eater");
            var burrow = eater.Attacks.Single(a => a.Id == "burrow");
            Assert.AreEqual((int)System.MathF.Round(burrow.Damage * 0.75f), World.RockDamage(burrow), "width 0.75: each rock three quarters of the rise");
            var leap = Bosses.Shipped.Find("silk_mother").Attacks.Single(a => a.Id == "thread_drop");
            Assert.AreEqual(leap.Damage / 3, World.RockDamage(leap), "no width: a third, as before");

            var definition = Dummy(Row("raid", "burrow", "nearest", "1.5", "90", radius: "2", width: "1", count: "8", speed: "8"), Idle);
            var (world, boss, _) = Awake(definition, Home + new Vec2(3, -3));
            Assert.IsTrue(world.ForceAttack(boss, "raid"));
            Run(world, 1.6f);
            var rocks = world.Projectiles.Where(p => p.Source == boss.Id).ToList();
            Assert.AreEqual(8, rocks.Count);
            Assert.IsTrue(rocks.All(r => r.Damage == 90));
        }

        [Test]
        public void ARainDropsRocksOneAfterAnotherRoundWhereThePlayerStandsNow()
        {
            var definition = Dummy(Row("rain", "circle", "each", "1", "40", radius: "1", count: "12", spread: "3", speed: "6", cooldown: "1", warn: "strong"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -4));
            Assert.IsTrue(world.ForceAttack(boss, "rain"));
            Assert.AreEqual(0, world.Hazards.Count(h => h.Damage > 0), "nothing at once");
            Run(world, 0.1f);
            Assert.AreEqual(1, world.Hazards.Count(h => h.Damage > 0), "the first rock, right where the player stands");
            var first = world.Hazards.Single(h => h.Damage > 0);
            Assert.AreEqual(0, Vec2.Distance(first.Position, player.Position), 0.01f);
            Assert.AreEqual(1, (first.ResolveTick - first.StartTick) * World.TickSeconds, 0.06f, "each marked its telegraph before it lands");

            // The player walks off east; the later rocks come round where they stand now.
            var east = new Vec2(1, 0);
            for (int i = 0; i < World.Ticks(0.8f); i++) Step(world, player, east);
            var latest = world.Hazards.Where(h => h.Damage > 0).OrderByDescending(h => h.StartTick).First();
            Assert.LessOrEqual(Vec2.Distance(latest.Position, player.Position), 3 + 0.3f, "within spread of where they are now");
            Assert.Greater(world.Hazards.Count(h => h.Damage > 0), 3, "rocks keep coming, several marked at once");

            // Count drops in all, the last 12/6 s after the first; the boss rests until it is down.
            var seen = new System.Collections.Generic.HashSet<int>();
            BossState? whenDown = null;
            for (int i = 0; i < World.Ticks(2.5f); i++)
            {
                player.Health = 100000; // kept on their feet: fallen, the fight would go back at once
                foreach (var h in world.Hazards.Where(h => h.Damage > 0)) seen.Add(h.Id);
                world.Step();
                if (whenDown == null && boss.RainLeft == 0) whenDown = boss.State;
            }
            Assert.AreEqual(12, seen.Count, "count rocks");
            Assert.AreEqual(BossState.Recover, whenDown, "still resting while the last rocks fall");
        }

        [Test]
        public void TheCaveInComesDownStripByStrip()
        {
            var cave = Bosses.Shipped.Find("vein_eater").Attacks.Single(a => a.Id == "cave_in");
            // Three from one wall on, the mouth, and then what he has eaten.
            Assert.GreaterOrEqual(cave.Beats.Where(b => b.Id == "fall" || b.Id == "mouth").Sum(b => b.Again), 4, "many falls");
            Assert.GreaterOrEqual(cave.Beats.Max(b => b.At + b.Tell + b.Every * (b.Again - 1)), 2.5f, "over seconds, not at once");
            Assert.AreEqual(AttackWarning.Strong, cave.Warning);
        }

        [Test]
        public void AWebBurstSpinsWebsUnderThePlayerAndAcrossTheFloorFirstAndBurstsThemAll()
        {
            var definition = Dummy(Row("burst", "pluck", "self", "2", "50", radius: "1.6", count: "4", warn: "strong"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -3));
            Assert.IsTrue(world.ForceAttack(boss, "burst"));
            var webs = world.Hazards.Where(h => h.Shape == HazardShape.Web).ToList();
            Assert.AreEqual(5, webs.Count, "one under the player and four across the floor");
            Assert.IsTrue(webs.Any(w => Vec2.Distance(w.Position, player.Position) < 0.01f), "one under the player");
            Assert.IsTrue(webs.All(w => Vec2.Distance(w.Position, Home) < 10), "on the arena's floor");
            var bursts = world.Hazards.Where(h => h.Shape == HazardShape.Circle && h.Damage > 0).ToList();
            Assert.AreEqual(5, bursts.Count, "each web marked to burst");
            Run(world, 0.1f);
            Assert.IsTrue(player.Afflictions.Snared, "caught in the web under them");
            Run(world, 2);
            Assert.AreEqual(0, world.Hazards.Count(h => h.Shape == HazardShape.Web), "all burst and gone");

            // The silk mother's: count webs, a longer wind-up than before (1.6 s) for the slow first step.
            var shipped = Bosses.Shipped.Find("silk_mother").Attacks.Single(a => a.Id == "web_burst");
            Assert.GreaterOrEqual(shipped.Count, 4);
            Assert.Greater(shipped.Telegraph, 1.6f);
            Assert.AreEqual("thread_drop", shipped.After.Id);
        }

        [Test]
        public void ACatchingMoundRunsFastUntilUnderItsTargetAndARollGetsOutWhereAWalkDoesNot()
        {
            var definition = Dummy(Row("swallow", "burrow", "farthest", "2", "60", radius: "2.8", length: "14", spread: "0.5", warn: "strong"), Idle);
            Assert.IsTrue(definition.Attacks.Single(a => a.Id == "swallow").Catches);

            // Walking straight away when it stops: caught in it.
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -7));
            Assert.IsTrue(world.ForceAttack(boss, "swallow"));
            int ticks = 0;
            while (!world.Hazards.Any(h => h.Shape == HazardShape.Circle && h.Damage > 0) && ticks++ < World.Ticks(2)) world.Step();
            var mark = world.Hazards.Single(h => h.Shape == HazardShape.Circle && h.Damage > 0);
            Assert.Less(ticks * World.TickSeconds, 1, "seven tiles in well under a second");
            Assert.Less(Vec2.Distance(mark.Position, player.Position), World.CatchReach + 0.01f, "under the player");
            Assert.AreEqual(0.5f, (mark.ResolveTick - mark.StartTick) * World.TickSeconds, 0.06f, "bursts half a second later");
            float health = player.Health;
            var away = new Vec2(0, -1);
            for (int i = 0; i < World.Ticks(0.6f); i++) Step(world, player, away);
            Assert.Less(player.Health, health, "a walk does not get out");

            // Rolling as it stops: unharmed.
            (world, boss, player) = Awake(definition, Home + new Vec2(0, -7));
            Assert.IsTrue(world.ForceAttack(boss, "swallow"));
            ticks = 0;
            while (!world.Hazards.Any(h => h.Shape == HazardShape.Circle && h.Damage > 0) && ticks++ < World.Ticks(2)) world.Step();
            health = player.Health;
            Assert.IsTrue(world.Roll(player.Id, away));
            for (int i = 0; i < World.RollTicks; i++)
            {
                world.MovePlayer(player.Id, PlayerMotor.Roll(world.Map, player.Position, away), away, 1, rolling: true);
                world.Step();
            }
            for (int i = 0; i < World.Ticks(0.4f); i++) Step(world, player, away);
            Assert.AreEqual(health, player.Health, "the roll gets out");
            Assert.IsFalse(boss.Away, "up where it caught");

            var shipped = Bosses.Shipped.Find("antlion").Attacks.Single(a => a.Id == "swallow");
            Assert.IsTrue(shipped.Catches);
            Assert.Greater(shipped.Length, 2 * PlayerStats.BaseMoveSpeed, "far faster than a walk");
        }

        [Test]
        public void TheMawDrawsLongerAndHarderButCanStillBeWalkedAgainst()
        {
            // Finisher review 2 (2026-11-29): stronger than a walk now, rolled out of (FinisherReview2Tests).
            var maw = Bosses.Shipped.Find("antlion").Attacks.Single(a => a.Id == "maw");
            Assert.GreaterOrEqual(maw.Pull, PlayerStats.BaseMoveSpeed, "harder than a walk");
            Assert.LessOrEqual(maw.Pull, BossSheet.MostRollPull, "a roll still gets out");
            Assert.GreaterOrEqual(maw.Telegraph, 2.4f, "longer than 1.6 s");
            Assert.GreaterOrEqual(maw.ForPhase(3).Telegraph, 1.9f, "in its own phase too (its tempo shortens it)");
        }
    }
}
