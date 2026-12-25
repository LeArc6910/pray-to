using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Finisher review B (2026-11-29, Docs/FinisherReview.md, Docs/BossFinishers.md 9): Shigure's lotus flashes shown
    // first and then run unmarked (boost recall), its ougi cutting round itself and then everything but its side, the
    // crown wraith's heralds and their lances one after another (boost heralds), its storm brand on a flooded floor
    // (boost flood), and the black knight's judgement past a full bar (warn doom).
    public class BossFinisherReviewBTests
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
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull\n" + string.Concat(attacks.Select(a => "dummy," + a + "\n")));
            Assert.IsTrue(sheet.Success, string.Join("\n", sheet.Errors));
            return sheet.Find("dummy");
        }

        static string Row(string id, string shape, string target, string telegraph, string damage, string radius = "", string length = "",
            string width = "", string count = "", string spread = "", string speed = "", string warn = "", string boost = "") =>
            string.Join(",", id, id, "", shape, target, telegraph, damage, radius, length, "", width, count, spread, speed, "1", "0", "", warn, "", "", boost, "");

        static readonly string Idle = string.Join(",", "idle", "idle", "", "circle", "nearest", "9", "1", "0.5", "", "", "", "1", "", "", "9", "1", "", "", "", "", "", "");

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

        static void ToPhaseTwo(World world, Boss boss, Player player)
        {
            world.DamageBoss(boss, player.Id, (int)(boss.MaxHealth * 0.4f), false);
            Assert.AreEqual(2, boss.Phase);
            Run(world, boss.Definition.Roar + 0.1f);
        }

        [Test]
        public void TheLotusFlashesShowTheirLanesOneByOneAndThenRunThemUnmarked()
        {
            var definition = Dummy("", "", Row("renka", "charge", "nearest", "2.0", "1", length: "24", width: "3.4", count: "3", speed: "90", warn: "strong",
                boost: "2:rim=1 recall=1 again=0.15"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -5));
            ToPhaseTwo(world, boss, player);
            Assert.IsTrue(world.ForceAttack(boss, "renka"));
            Assert.Greater(Vec2.Distance(boss.Position, Home), 7, "out at the rim");
            // Through its wind-up: one lane at a time, harmless, three in all.
            var shown = new List<Hazard>();
            int most = 0;
            while (boss.State == BossState.Telegraph)
            {
                var lanes = world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line).ToList();
                most = System.Math.Max(most, lanes.Count);
                foreach (var lane in lanes.Where(l => shown.All(s => s.Id != l.Id))) shown.Add(lane);
                Assert.IsTrue(lanes.All(l => l.Damage == 0), "shown, not struck");
                world.Step();
            }
            Assert.AreEqual(3, shown.Count, "three lanes shown");
            Assert.AreEqual(1, most, "each alone: they have to be remembered");
            Assert.That(shown.Select(s => s.Width), Is.All.EqualTo(3.4f), "each its width wide");
            // Then the runs, each down the lane shown for it, with nothing on the ground.
            var runs = new List<(Vec2 From, Vec2 Way)>();
            if (boss.State == BossState.Charge) runs.Add((boss.ChargeFrom, boss.ChargeDirection));
            for (int i = 0; i < World.Ticks(4) && runs.Count < 3; i++)
            {
                var state = boss.State;
                world.Step();
                if (state != BossState.Charge && boss.State == BossState.Charge) runs.Add((boss.ChargeFrom, boss.ChargeDirection));
                if (boss.State == BossState.Charge || boss.State == BossState.Telegraph)
                    Assert.IsFalse(world.Hazards.Any(h => h.Source == boss.Id && h.Shape == HazardShape.Line), "the runs are not marked");
            }
            Assert.AreEqual(3, runs.Count, "three runs");
            for (int i = 0; i < 3; i++)
            {
                Assert.Less(Vec2.Distance(runs[i].From, shown[i].Position), 0.05f, $"run {i} from where its lane began");
                Assert.Greater(Vec2.Dot(runs[i].Way, shown[i].Direction), 0.999f, $"run {i} down its lane");
            }
            Assert.Greater(Vec2.Distance(shown[0].Position, shown[1].Position), 3, "each from another place");
        }

        [Test]
        public void ALotusRunCutsItsWholeLaneNotOnlyTheBody()
        {
            var definition = Dummy("", "", Row("renka", "charge", "nearest", "2.0", "50", length: "24", width: "3.4", count: "1", speed: "90", warn: "strong",
                boost: "2:rim=1 recall=1"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -5));
            ToPhaseTwo(world, boss, player);
            Assert.IsTrue(world.ForceAttack(boss, "renka"));
            var lane = world.Hazards.Single(h => h.Source == boss.Id && h.Shape == HazardShape.Line);
            // To a spot along the lane, 1.5 tiles to its side: past the body (radius 1) but within the lane's half width.
            var side = new Vec2(-lane.Direction.Y, lane.Direction.X);
            var spot = lane.Position + lane.Direction * 12 + side * 1.5f;
            Walk(world, player, spot);
            float before = player.Health;
            for (int i = 0; i < World.Ticks(4) && boss.State != BossState.Recover; i++) world.Step();
            Assert.Less(player.Health, before, "its lane is its width");
        }

        [Test]
        public void TheOugiDrawsItsFlowerAcrossTheWholeFloorAndOpensAllOfItAtEachSheathing()
        {
            var samurai = Bosses.Shipped.Find("shrine_samurai");
            var ougi = samurai.Attacks.Single(a => a.Id == "ougi");
            Assert.AreEqual(AttackShape.Circle, ougi.Shape);
            Assert.AreEqual(AttackTarget.Self, ougi.Target);
            Assert.IsFalse(ougi.Beats.Any(b => b.Shape == HazardShape.Ring), "no ring to stand in the middle of");
            var cuts = ougi.Beats.Where(b => b.Id.StartsWith("cut")).ToList();
            CollectionAssert.AreEqual(new[] { 3, 3, 2 }, cuts.Select(b => b.Again).ToArray());
            Assert.IsTrue(cuts.All(b => b.Size >= 24), "from rim to rim");
            // Three times: the cuts, one after another, then all that hang at once, far wider, and only once they are cut.
            for (int act = 1; act <= 3; act++)
            {
                var open = ougi.Beats.Where(b => b.Id.StartsWith("open") && b.Id.EndsWith(act.ToString())).ToList();
                Assert.AreEqual(1, open.Select(b => b.FirstLands).Distinct().Count());
                Assert.Greater(open[0].FirstLands, cuts[act - 1].FirstLands + cuts[act - 1].Every * (cuts[act - 1].Again - 1));
                Assert.Greater(open.Min(b => b.Width), cuts[act - 1].Width * 1.4f);
            }
        }

        [Test]
        public void TheWraithKeepsHeraldsThatStandUntilBroken()
        {
            var definition = Dummy("", "", Row("lance", "line", "nearest", "2.4", "10", length: "16", width: "1.6", warn: "strong", boost: "2:heralds=3"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -5));
            Run(world, World.HeraldEvery * 2);
            Assert.AreEqual(0, world.Props.Count(p => p.Herald), "not in its first phase");
            ToPhaseTwo(world, boss, player);
            Run(world, World.HeraldEvery * 3 + 1);
            var heralds = world.Props.Where(p => p.Herald).ToList();
            Assert.AreEqual(3, heralds.Count, "one every few seconds, up to three alone");
            Assert.IsTrue(heralds.All(h => h.Kind == PropKind.Clone && h.Breakable && h.Health > 1), "images that take a few blows");
            Assert.IsTrue(heralds.All(h => Vec2.Distance(h.Position, player.Position) >= 2.4f), "not on anyone");
            Run(world, World.HeraldEvery * 2);
            Assert.AreEqual(3, world.Props.Count(p => p.Herald), "no more than three");
            // Struck itself, the boss's heralds stay (its other images scatter).
            world.DamageBoss(boss, player.Id, 10, false);
            Assert.AreEqual(3, world.Props.Count(p => p.Herald));
        }

        [Test]
        public void TheProcessionThrowsALanceFromTheBossThenEachHeraldInTurnAtWhereThePlayerStandsNow()
        {
            var definition = Dummy("", "", Row("lance", "line", "nearest", "2.4", "10", length: "16", width: "1.6", warn: "strong", boost: "2:heralds=3"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -5));
            ToPhaseTwo(world, boss, player);
            Run(world, World.HeraldEvery * 3 + 1);
            Assert.AreEqual(3, world.Props.Count(p => p.Herald));
            Assert.IsTrue(world.ForceAttack(boss, "lance"));
            List<Hazard> Lances() => world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line && h.Damage > 0).ToList();
            Assert.AreEqual(1, Lances().Count, "the boss's first");
            Assert.AreEqual(10, Lances()[0].Damage);
            // The player moves on; the next lance aims at where they stand when it is thrown.
            var moved = player.Position + new Vec2(3, 0);
            Walk(world, player, moved);
            Run(world, World.ThrowGap);
            var all = Lances();
            Assert.AreEqual(2, all.Count, "then a herald's");
            var second = all.OrderBy(h => h.Id).Last();
            Assert.AreEqual(6, second.Damage, "a herald's at its share");
            var toPlayer = (player.Position - second.Position).Normalized;
            Assert.Greater(Vec2.Dot(toPlayer, second.Direction), 0.99f, "at the player's feet now");
            Run(world, World.ThrowGap * 2 + 0.05f);
            Assert.GreaterOrEqual(world.Hazards.Count(h => h.Source == boss.Id && h.Shape == HazardShape.Line) + 0, 2);
        }

        [Test]
        public void TheStormBrandFloodsTheFloorAndItsLightningRunsThroughTouchingPuddles()
        {
            var definition = Dummy("lightning", "2:puddle*2", Row("brand", "circle", "each", "1.4", "1", radius: "1.4", count: "2", spread: "2.2", warn: "strong",
                boost: "2:flood=7"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -5));
            ToPhaseTwo(world, boss, player);
            int before = world.Props.Count(p => p.Kind == PropKind.Puddle);
            Assert.IsTrue(world.ForceAttack(boss, "brand", announce: true));
            int flooded = world.Props.Count(p => p.Kind == PropKind.Puddle);
            Assert.GreaterOrEqual(flooded - before, 5, "the floor floods as it is named");
            Assert.LessOrEqual(flooded, World.MostPuddles);
            Run(world, World.AnnounceSeconds + 0.05f);
            Assert.AreEqual(BossState.Telegraph, boss.State);
            // Every puddle near a lit one (finisher review 2: World.FloodReach times touching) is lit too, and bursts
            // World.FloodGrow times as wide.
            var puddles = world.Props.Where(p => p.Kind == PropKind.Puddle).ToList();
            bool Lit(BossProp p) => world.Hazards.Any(h => h.Damage > 0 && Vec2.Distance(h.Position, p.Position) < 1e-3f && h.Size == p.Radius * World.FloodFlash);
            foreach (var lit in puddles.Where(Lit))
                foreach (var next in puddles.Where(q => q != lit && Vec2.Distance(q.Position, lit.Position) <= (q.Radius + lit.Radius) * World.FloodReach))
                    Assert.IsTrue(Lit(next), "the lightning runs on");
            Run(world, 1.4f + World.FloodLinger + 0.2f);
            Assert.AreEqual(before, world.Props.Count(p => p.Kind == PropKind.Puddle), "the flood drains after");
            // Laid at once (a playtest's use), it floods as well.
            Assert.IsTrue(world.ForceAttack(boss, "brand"));
            Assert.GreaterOrEqual(world.Props.Count(p => p.Kind == PropKind.Puddle) - before, 5);
        }

        [Test]
        public void TheJudgementKillsAFullBarOfItsBandsGear()
        {
            var judgement = Bosses.Shipped.Find("black_knight").Attacks.Single(a => a.Id == "judgement");
            Assert.AreEqual(AttackWarning.Strong, judgement.Warning, "named and warned as a finisher");
            Assert.IsTrue(judgement.Doom);
            Assert.AreEqual(HitKind.Doom, DamageBands.KindOf(judgement));
            Assert.AreEqual(1.30f, DamageBands.TargetOf(HitKind.Doom).Aim, 1e-5f);
            // The other finishers stay under a full bar.
            Assert.IsTrue(Bosses.Shipped.Bosses.SelectMany(b => b.Attacks).Where(a => a != judgement && a.Warning == AttackWarning.Strong).All(a => !a.Doom));
        }
    }
}
