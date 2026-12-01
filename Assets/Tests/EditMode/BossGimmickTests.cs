using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // A boss's gimmick (BE2, Docs/BossEncounters.md 3절, World.BossGimmick): steps done one after another while it sleeps,
    // the last waking it. No shipped arena uses one yet (BE3/BE4), so each test reads its own arenas.csv row.
    public class BossGimmickTests
    {
        static readonly Vec2 Home = TileMap.Center(30, 30);
        const float Radius = 10;
        const string Header = "boss,arena,appear,entrance,seconds,again,title,say,fall,shape,wake,trigger,offer,lair,clue\n";

        static string Read(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + file));

        static BossDefinition Gimmick(string steps, int clue = 0, string bossId = "crystal_queen")
        {
            var data = Bosses.Parse(Read(BossSheet.BossesFile), Read(BossSheet.AttacksFile));
            var arenas = ArenaSheet.Parse(Header + $"{bossId},Nest,Descend,Cocoon,3.6,1.4,시험,,,Pillars,Gimmick,{steps},,,{clue}\n", data);
            Assert.IsTrue(arenas.Success, string.Join("\n", arenas.Errors));
            return data.Find(bossId);
        }

        static (World World, Boss Boss, Player Player) Arena(string steps, int clue = 0, Equipment gear = null)
        {
            var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var boss = world.PlaceBoss(Gimmick(steps, clue), Home, Radius);
            var player = world.AddPlayer("a", gear);
            player.Position = TileMap.Center(30, 3);
            return (world, boss, player);
        }

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        static BossProp[] Things(World world, Boss boss) => world.Props.Where(p => p.Owner == boss.Id && p.Wakes).ToArray();

        [Test]
        public void TheSheetReadsTheStepsInTurn()
        {
            var steps = ArenaSheet.StepsOf("plates:3:order>light:4>bait:void_essence");
            Assert.AreEqual(3, steps.Count);
            Assert.AreEqual(GimmickKind.Plates, steps[0].Kind);
            Assert.AreEqual(3, steps[0].Count);
            Assert.IsTrue(steps[0].Ordered);
            Assert.IsFalse(steps[1].Ordered);
            Assert.AreEqual("void_essence", steps[2].Item);
            Assert.AreEqual(GimmickKind.Duel, ArenaSheet.StepsOf("duel:2").Single().Kind);
            Assert.AreEqual(4, Gimmick("props:2>strike:3", clue: 4).Arena.Clue);
        }

        [Test]
        public void TheSheetRefusesStepsItCannotDo()
        {
            var data = Bosses.Parse(Read(BossSheet.BossesFile), Read(BossSheet.AttacksFile));
            foreach (var bad in new[] { "", "strike:3:order", "dance:2", "plates:0", "plates:3>light:2>duel:1>wedge:2" })
            {
                var arenas = ArenaSheet.Parse(Header + $"crystal_queen,Nest,Descend,Cocoon,3.6,1.4,시험,,,Pillars,Gimmick,{bad},,,\n", data);
                Assert.IsFalse(arenas.Success, bad);
            }
        }

        [Test]
        public void PlatesInTheirOrderWakeIt_OutOfTurnPutsThemOutAndCallsAMonster()
        {
            var (world, boss, player) = Arena("plates:3:order");
            var plates = Things(world, boss);
            Assert.AreEqual(3, plates.Length);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, plates.Select(p => p.Order));
            BossProp Numbered(int n) => plates.Single(p => p.Order == n);

            player.Position = Numbered(1).Position;
            Run(world, 0.2f);
            Assert.IsTrue(Numbered(1).Lit);
            int monsters = world.Enemies.Count;
            player.Position = Numbered(3).Position;
            Run(world, 0.5f);
            Assert.IsFalse(plates.Any(p => p.Lit), "out of turn: all out");
            Assert.AreEqual(monsters + 1, world.Enemies.Count, "one of its ground comes, once though one stays on it");
            Assert.AreEqual(BossState.Dormant, boss.State);

            foreach (int n in new[] { 1, 2, 3 })
            {
                player.Position = Numbered(n).Position;
                Run(world, 0.2f);
            }
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(0, Things(world, boss).Length, "its things go as it wakes");
        }

        [Test]
        public void ALampLightsAfterASecondStoodByIt()
        {
            var (world, boss, player) = Arena("light:2");
            var lamps = Things(world, boss);
            Assert.IsFalse(world.Kindle(player.Id, lamps[0].Id), "too far");
            player.Position = lamps[0].Position + new Vec2(0, 1);
            Assert.AreSame(lamps[0], world.LampNear(player.Position));
            Assert.IsTrue(world.Kindle(player.Id, lamps[0].Id));
            Run(world, World.KindleSeconds * 0.5f);
            Assert.IsFalse(lamps[0].Lit);
            Run(world, World.KindleSeconds * 0.6f);
            Assert.IsTrue(lamps[0].Lit);
            Assert.AreEqual(1, boss.GimmickDone);

            // Walking off stops the kindling.
            player.Position = lamps[1].Position + new Vec2(0, 1);
            Assert.IsTrue(world.Kindle(player.Id, lamps[1].Id));
            player.Position = TileMap.Center(30, 3);
            Run(world, World.KindleSeconds * 1.5f);
            Assert.IsFalse(lamps[1].Lit);

            player.Position = lamps[1].Position + new Vec2(0, 1);
            world.Kindle(player.Id, lamps[1].Id);
            Run(world, World.KindleSeconds * 1.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void BellsRingAndStay_ThenTheNextStepStands()
        {
            var (world, boss, player) = Arena("strike:2>props:2");
            player.Position = Home + new Vec2(0, -3);
            var bells = Things(world, boss);
            Assert.IsTrue(bells.All(b => b.Kind == PropKind.Bell));
            world.ForceBreak(bells[0]);
            Run(world, 0.1f);
            Assert.IsTrue(bells[0].Lit);
            Assert.Contains(bells[0], world.Props.ToList(), "a rung bell stays");
            Assert.AreEqual(1, boss.GimmickDone);
            world.ForceBreak(bells[0]);
            Run(world, 0.1f);
            Assert.AreEqual(1, boss.GimmickDone, "rung once is rung");

            world.ForceBreak(bells[1]);
            Run(world, 0.1f);
            Assert.AreEqual(1, boss.GimmickStep);
            Assert.AreEqual(BossState.Dormant, boss.State);
            var eggs = Things(world, boss);
            Assert.AreEqual(2, eggs.Length);
            Assert.IsFalse(eggs.Any(e => e.Kind == PropKind.Bell), "the bells go with their step");
            foreach (var egg in eggs) world.ForceBreak(egg);
            Run(world, 0.1f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void AWedgeTakesAPickaxe()
        {
            foreach (var pickaxe in new[] { false, true })
            {
                var (world, boss, player) = Arena("wedge:1", gear: pickaxe ? Gear.Wearing("copper_pickaxe") : new Equipment());
                var wedge = Things(world, boss).Single();
                var facing = new Vec2(1, 0);
                player.Position = wedge.Position - facing * (wedge.Radius + 0.4f);
                world.MovePlayer(player.Id, player.Position, facing, 1);
                for (int blow = 0; blow < World.WedgeBlows + 2; blow++)
                {
                    world.SetAttacking(player.Id, true);
                    Run(world, 1);
                    world.SetAttacking(player.Id, false);
                    Run(world, 0.2f);
                }
                Assert.AreEqual(pickaxe, boss.State != BossState.Dormant, pickaxe ? "mined out" : "a sword does nothing to it");
            }
        }

        [Test]
        public void ABaitIsLaidAtItsMiddle()
        {
            var (world, boss, player) = Arena("bait:void_essence");
            Assert.AreEqual(0, Things(world, boss).Length);
            player.Position = Home + new Vec2(0, -2);
            Assert.IsFalse(world.Offer(player.Id, boss.Id), "nothing to lay");
            var essence = Gear.Data.FindMaterial("void_essence");
            player.Inventory.AddMaterial(essence);
            Assert.IsTrue(world.Offer(player.Id, boss.Id));
            Assert.AreEqual(0, player.Inventory.CountOf(essence));
            Run(world, 0.1f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void DuelFoesComeOneAtATime()
        {
            var (world, boss, player) = Arena("duel:2");
            player.Position = Home + new Vec2(0, -6);
            var first = world.Enemies.Single(e => e.Id == boss.DuelFoe);
            Assert.AreEqual(EliteRank.Champion, first.Elite);
            first.Health = 0;
            Run(world, 0.1f);
            Assert.AreEqual(1, boss.GimmickDone);
            Assert.AreNotEqual(first.Id, boss.DuelFoe);
            Assert.AreEqual(1, world.Enemies.Count(e => !e.IsDead && e.Id == boss.DuelFoe));
            world.Enemies.Single(e => e.Id == boss.DuelFoe).Health = 0;
            Run(world, 0.1f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        [Test]
        public void PutBackToSleepItStartsAgainFromTheFirstStep()
        {
            var (world, boss, player) = Arena("props:2>strike:2");
            player.Position = Home + new Vec2(0, -3);
            foreach (var egg in Things(world, boss)) world.ForceBreak(egg);
            Run(world, 0.1f);
            Assert.AreEqual(1, boss.GimmickStep);
            foreach (var bell in Things(world, boss)) world.ForceBreak(bell);
            Run(world, 0.1f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);

            // Nobody left at its arena: it goes back to sleep, from the first step.
            player.Position = TileMap.Center(30, 3);
            Run(world, 7);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(0, boss.GimmickStep);
            Assert.AreEqual(2, Things(world, boss).Length);
            Assert.IsFalse(Things(world, boss).Any(p => p.Kind == PropKind.Bell));
        }

        [Test]
        public void OnlyOneWithTheClueSeesTheOrder()
        {
            var (world, boss, player) = Arena("plates:3:order", clue: 5);
            var plate = Things(world, boss).First();
            Assert.AreEqual(0, world.PropMark(plate, player) >> 1);
            player.JourneyStep = 4; // step 5 of the sheet is row 4
            Assert.AreEqual(0, world.PropMark(plate, player) >> 1, "given it, not yet taken");
            player.JourneyTaken = true;
            Assert.AreEqual(plate.Order, world.PropMark(plate, player) >> 1);
            player.JourneyStep = 3;
            player.JourneyTaken = false;
            player.Records[(RecordKind.Boss, boss.Definition.Id)] = 1;
            Assert.AreEqual(plate.Order, world.PropMark(plate, player) >> 1, "felled once, known");
        }

        [Test]
        public void TheSnapshotCarriesTheMarksAndTheStep()
        {
            var self = new SelfState(0, new Vec2(1, 1), 50, 100, 5);
            var message = new SnapshotMessage(1, self, new EntityState[0], new ProjectileState[0], new HazardState[0], new SimEvent[0])
            {
                Props = new[] { new PropState(7, PropKind.Plate, new Vec2(1, 2), 0.7f, 0, mark: 5) },
                Gimmicks = new[] { new GimmickState(9, 1, 2) },
            };
            var back = SnapshotMessage.Decode(message.Encode());
            Assert.IsTrue(back.Props[0].Lit);
            Assert.AreEqual(2, back.Props[0].Order);
            Assert.AreEqual(new GimmickState(9, 1, 2), back.Gimmicks.Single());
        }
    }
}
