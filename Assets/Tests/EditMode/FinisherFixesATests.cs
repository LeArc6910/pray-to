using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // 2026-11-29 (Docs/FinisherFixesA.md): the first six finishers mended from the person's reasons
    // (Docs/FinisherReview.md). What it took beyond the sheet: a drag that turns over halfway (pull "a>b"), a cross whose
    // every repeat lies further round (boost turn), a volley of bands that sweeps a second time across the first (angle),
    // and a crystal prison whose crystals stand wide round the arena, not round the player.
    public class FinisherFixesATests
    {
        static readonly Vec2 Spawn = TileMap.Center(20, 5);
        static readonly Vec2 Home = TileMap.Center(20, 26);

        static void Walk(World world, Player player, Vec2 to)
        {
            for (int i = 0; i < 200 && Vec2.Distance(player.Position, to) > 0.001f; i++)
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(1.2f), player.Facing, 10));
        }

        static BossData Sheet(params string[] attacks) => Bosses.Parse(
            Bosses.BossesHeader.TrimEnd('\n') + ",element,tempo,finisher_rest,edge,props,rage,interlude\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,,,,,,,\n",
            Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull\n" + string.Concat(attacks.Select(a => "dummy," + a + "\n")));

        static string Row(string id, string shape, string target, string telegraph, string damage, string radius = "", string length = "", string angle = "",
            string width = "", string count = "", string spread = "", string cooldown = "1", string weight = "0", string warn = "", string boost = "", string pull = "") =>
            string.Join(",", id, id, "", shape, target, telegraph, damage, radius, length, angle, width, count, spread, "", cooldown, weight, "", warn, "", "", boost, pull);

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

        [Test]
        public void ADragThatTurnsOverPullsInThenPushesOutTheWholeArenaOver()
        {
            var sheet = Sheet(Row("collapse", "ring", "self", "1.6", "50", radius: "5", length: "12", warn: "strong", pull: "2.8>-3.8"), Idle);
            Assert.IsTrue(sheet.Success, string.Join(" / ", sheet.Errors));
            var (world, boss, player) = Awake(sheet.Find("dummy"), Home + new Vec2(0, -4));
            Assert.IsTrue(world.ForceAttack(boss, "collapse"));
            Assert.AreEqual(1, world.Hazards.Count(h => h.Shape == HazardShape.Pull), "first it pulls");
            Assert.AreEqual(0, world.Hazards.Count(h => h.Shape == HazardShape.Push));
            float before = Vec2.Distance(player.Position, boss.Position);
            Run(world, 0.6f);
            float pulled = Vec2.Distance(player.Position, boss.Position);
            Assert.Less(pulled, before, "dragged in toward the boss");
            Run(world, 0.3f);
            Assert.AreEqual(0, world.Hazards.Count(h => h.Shape == HazardShape.Pull));
            var push = world.Hazards.Single(h => h.Shape == HazardShape.Push);
            Assert.Greater(push.Size, 10, "the push reaches the whole arena, not only the safe middle");
            Assert.AreEqual(3.8f, push.Width, 0.01f);
            float mid = Vec2.Distance(player.Position, boss.Position);
            Run(world, 0.5f);
            Assert.Greater(Vec2.Distance(player.Position, boss.Position), mid, "then thrown out toward the ring");
        }

        [Test]
        public void TheSheetKeepsATurningDragToTwoSignsAndATurnToACross()
        {
            Assert.IsFalse(Sheet(Row("x", "ring", "self", "1", "10", radius: "3", length: "8", pull: "2>3"), Idle).Success, "a turn over changes the sign");
            Assert.IsFalse(Sheet(Row("x", "ring", "self", "1", "10", radius: "3", length: "8", pull: "2>-4.5"), Idle).Success, "still slower than a walk");
            Assert.IsFalse(Sheet(Row("x", "circle", "nearest", "1", "10", radius: "1", count: "1", boost: "2:turn=15"), Idle).Success, "a turn is a cross's");
            Assert.IsTrue(Sheet(Row("x", "cross", "self", "1", "10", radius: "1", length: "8", width: "1", count: "2", boost: "2:repeat=2 turn=15"), Idle).Success);
        }

        [Test]
        public void EachRepeatOfACrossLiesFurtherRound()
        {
            var sheet = Sheet(Row("rift", "cross", "self", "1.6", "50", radius: "1.2", length: "8", angle: "0", width: "1", count: "2", warn: "strong",
                boost: "2:repeat=2 turn=15;3:repeat=2 turn=15"), Idle);
            Assert.IsTrue(sheet.Success, string.Join(" / ", sheet.Errors));
            var (world, boss, player) = Awake(sheet.Find("dummy"), Home + new Vec2(0, -6));
            world.DamageBoss(boss, player.Id, (int)(boss.MaxHealth * 0.4f), false);
            Run(world, boss.Definition.Roar + 0.1f);
            Assert.AreEqual(2, boss.Phase);
            Assert.IsTrue(world.ForceAttack(boss, "rift"));
            var angles = new System.Collections.Generic.List<float>();
            long seen = -1;
            for (int i = 0; i < World.Ticks(8) && angles.Count < 3; i++)
            {
                var arms = world.Hazards.Where(h => h.Shape == HazardShape.Line && h.Damage > 0).ToList();
                if (arms.Count == 8 && arms[0].StartTick != seen)
                {
                    seen = arms[0].StartTick;
                    angles.Add(arms.Min(a => Turned(a.Direction.Angle)));
                }
                world.Step();
            }
            Assert.AreEqual(3, angles.Count, "three blows");
            Assert.AreEqual(15, Degrees(angles[1] - angles[0]), 0.5f);
            Assert.AreEqual(15, Degrees(angles[2] - angles[1]), 0.5f);
        }

        // An arm's angle folded into the first eighth of a turn.
        static float Turned(float angle)
        {
            float eighth = MathF.PI / 4;
            return ((angle % eighth) + eighth) % eighth;
        }

        static float Degrees(float radians) => radians * 180 / MathF.PI;

        [Test]
        public void AVolleyWithAnAngleSweepsTwiceAcrossItself()
        {
            var sheet = Sheet(Row("volley", "bands", "self", "1.6", "50", angle: "90", count: "5", spread: "0.3", warn: "strong"), Idle);
            Assert.IsTrue(sheet.Success, string.Join(" / ", sheet.Errors));
            var (world, boss, _) = Awake(sheet.Find("dummy"), Home + new Vec2(0, -6));
            Assert.IsTrue(world.ForceAttack(boss, "volley"));
            var bands = world.Hazards.Where(h => h.Order > 0).OrderBy(h => h.Order).ToList();
            Assert.AreEqual(10, bands.Count, "five across, then five along");
            Assert.AreEqual(0, Vec2.Dot(bands[0].Direction, bands[5].Direction), 0.01f, "the second sweep is a quarter turn round");
            for (int i = 1; i < 10; i++) Assert.Greater(bands[i].ResolveTick, bands[i - 1].ResolveTick);
            Assert.AreEqual(World.Ticks(World.BandSweepGap), bands[5].ResolveTick - bands[4].ResolveTick, 1);
        }

        [Test]
        public void TheConstellationOverThePrisonsCrystalsLeavesNowhereFarToStand()
        {
            // Wherever one stands on the queen's floor, one of her crown's blasts over the prison's crystals reaches
            // there: the way through is to be where the first three have burst when the other three do.
            var queen = Bosses.Shipped.Find("crystal_queen");
            var hail = queen.Attacks.Single(a => a.Id == "shard_hail");
            Assert.AreEqual("prison", hail.After.Id);
            float burst = hail.Beats.Where(b => b.Id == "odd" || b.Id == "even").Min(b => b.Size);
            var definition = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",element,tempo,finisher_rest,edge,props,rage,interlude\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,,,,,,,\n",
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull\n"
                + "dummy,prison,prison,,circle,each,1.6,50,2.5,,,,1,,,1,0,,strong,cage:10,,,\n" + "dummy," + Idle + "\n").Find("dummy");
            var (world, boss, _) = Awake(definition, Home + new Vec2(0, -6));
            Assert.IsTrue(world.ForceAttack(boss, "prison"));
            Run(world, 1.8f);
            var crystals = world.Props.Where(p => p.Kind == PropKind.Crystal).Select(p => p.Position).ToList();
            Assert.AreEqual(World.CageCrystals, crystals.Count);
            float floor = World.FloorRadius(boss) - World.PlayerRadius;
            for (float r = 0; r <= floor; r += 0.5f)
                for (int a = 0; a < 72; a++)
                {
                    var at = boss.Home + Vec2.FromAngle(a * MathF.PI / 36) * r;
                    Assert.LessOrEqual(crystals.Min(c => Vec2.Distance(c, at)), burst + World.PlayerRadius, $"{r} tiles out at {a * 5} degrees");
                }
        }
    }
}
