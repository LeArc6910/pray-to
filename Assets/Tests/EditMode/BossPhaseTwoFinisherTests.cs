using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // F3 (2026-11-29, Docs/BossFinishers.md 2, Docs/Bosses.md "2페이즈 필살기"): the nine bosses that had a finisher only
    // in their last phase have one in their second too, teaching the last. What it took beyond the sheet: a ring of
    // crystals round each target (pool cage), a burrow up out of the middle with walls of water after it (target
    // middle, a wave as follow-up), the crown wraith's images forming for its procession, and a charge from the rim
    // (boost rim). And the cave warden's rockfall hurts from its first rock (a finisher is not a lesson).
    public class BossPhaseTwoFinisherTests
    {
        static readonly Vec2 Spawn = TileMap.Center(20, 5);
        static readonly Vec2 Home = TileMap.Center(20, 26);

        static void Walk(World world, Player player, Vec2 to)
        {
            for (int i = 0; i < 200 && Vec2.Distance(player.Position, to) > 0.001f; i++)
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(1.2f), player.Facing, 10));
        }

        static BossDefinition Dummy(params string[] attacks) => Sheet(attacks).Find("dummy");

        static BossData Sheet(params string[] attacks) => Bosses.Parse(
            Bosses.BossesHeader.TrimEnd('\n') + ",element,tempo,finisher_rest,edge,props,rage,interlude\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,,,,,,,\n",
            Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull\n" + string.Concat(attacks.Select(a => "dummy," + a + "\n")));

        static string Row(string id, string shape, string target, string telegraph, string damage, string radius = "", string length = "", string angle = "",
            string width = "", string count = "", string spread = "", string speed = "", string cooldown = "1", string weight = "0", string warn = "",
            string pool = "", string phases = "", string follow = "", string boost = "") =>
            string.Join(",", id, id, phases, shape, target, telegraph, damage, radius, length, angle, width, count, spread, speed, cooldown, weight, "", warn, pool, follow, boost, "");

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

        static void ToPhaseTwo(World world, Boss boss, Player player)
        {
            world.DamageBoss(boss, player.Id, (int)(boss.MaxHealth * 0.4f), false);
            Assert.AreEqual(2, boss.Phase);
            Run(world, boss.Definition.Roar + 0.1f);
        }

        [Test]
        public void TheNineBossesHaveASecondPhaseFinisherOfTheirOwn()
        {
            var expected = new (string Boss, string Id, AttackShape Shape)[]
            {
                ("cave_warden", "rockfall", AttackShape.Beats), ("crystal_queen", "prison", AttackShape.Circle), ("lava_titan", "rift", AttackShape.Cross),
                ("void_lord", "event_collapse", AttackShape.Beats), ("tide_serpent", "abyss_roar", AttackShape.Beats), ("antlion", "swallow", AttackShape.Beats),
                ("mad_general", "ghost_cavalry", AttackShape.Wave), ("crown_wraith", "procession", AttackShape.Beats), ("shrine_samurai", "renka", AttackShape.Beats),
            };
            foreach (var (bossId, id, shape) in expected)
            {
                var boss = Bosses.Shipped.Find(bossId);
                var attack = boss.Attacks.Single(a => a.Id == id);
                Assert.AreEqual(AttackWarning.Strong, attack.Warning, id);
                Assert.AreEqual(shape, attack.Shape, id);
                CollectionAssert.AreEqual(new[] { 2, 3 }, attack.Phases, id + ": from the second phase on (2026-11-29: the third too)");
                Assert.AreEqual(HitKind.Ultimate, DamageBands.KindOf(attack), id);
                // The procession winds up longer since finisher review B (lances thrown in turn). The lotus flashes are marked
                // beat by beat instead (boss_beats.csv).
                if (shape == AttackShape.Beats) Assert.GreaterOrEqual(attack.Beats.Min(b => b.Tell), 0.8f, id + ": every beat of it warned of");
                else Assert.That(attack.Telegraph, Is.InRange(1.4f, 2.4f), id + ": wound up as long as a finisher");
            }
            // What each needs of the sheet: the rockfall lays three pillars and shakes the hall three times (CaveWardenUltimateTests); the rift leaves cracks; the
            // collapse pushes out of its safe middle; the swallow comes down on them in turn; the cavalry is three ranks with
            // gaps; the procession is copied by images; the lotus flashes are one, two and three cuts,
            // each lot of them followed by the lotuses.
            var warden = Bosses.Shipped.Find("cave_warden").Attacks.Single(a => a.Id == "rockfall").ForPhase(2);
            Assert.AreEqual(3, warden.Beats.Count(b => b.Id.StartsWith("shatter")));
            Assert.IsTrue(Bosses.Shipped.Find("crystal_queen").Attacks.Single(a => a.Id == "prison").Cage);
            Assert.AreEqual(PoolKind.Crack, Bosses.Shipped.Find("lava_titan").Attacks.Single(a => a.Id == "rift").Pool);
            // It pulls in while he winds up, and all but the strip behind one door goes, time after time (Docs/BossUltimate.md 5).
            var collapse = Bosses.Shipped.Find("void_lord").Attacks.Single(a => a.Id == "event_collapse");
            Assert.Greater(collapse.Pull, 0);
            Assert.IsTrue(collapse.Beats.All(b => (b.Id.StartsWith("half") || b.Id.StartsWith("chase")) && b.From == BeatFrom.Device));
            var roar = Bosses.Shipped.Find("tide_serpent").Attacks.Single(a => a.Id == "abyss_roar");
            Assert.AreEqual(AttackTarget.Nearest, roar.Target, "by whom its S is wound");
            Assert.GreaterOrEqual(roar.Beats.Count(b => b.InPhase(2)), 6, "the waves that followed are beats of its own");
            var swallow = Bosses.Shipped.Find("antlion").Attacks.Single(a => a.Id == "swallow");
            Assert.IsFalse(swallow.Chases);
            Assert.GreaterOrEqual(swallow.ForPhase(2).Beats.Count, 3);
            var cavalry = Bosses.Shipped.Find("mad_general").Attacks.Single(a => a.Id == "ghost_cavalry");
            Assert.AreEqual(3, cavalry.Count);
            Assert.Greater(cavalry.Width, 0, "each rank has a gap");
            Assert.AreEqual(0, Bosses.Shipped.Find("crown_wraith").Attacks.Single(a => a.Id == "procession").ForPhase(2).Heralds, "its court of dancers walks it");
            var renka = Bosses.Shipped.Find("shrine_samurai").Attacks.Single(a => a.Id == "renka").ForPhase(2);
            CollectionAssert.AreEqual(new[] { "cutren1", "lotus1", "cutren2", "lotus2", "heart2", "cutren3", "lotus3", "heart3" }, renka.Beats.OrderBy(b => b.At).Select(b => b.Id));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, renka.Beats.Where(b => b.Id.StartsWith("cutren")).OrderBy(b => b.At).Select(b => b.Again));
        }

        [Test]
        public void TheSheetKeepsItsNewWordsToTheirShapes()
        {
            Assert.IsFalse(Sheet(Row("x", "cone", "nearest", "1", "10", length: "3", angle: "90", pool: "cage:5"), Idle).Success, "a cage is a circle's");
            Assert.IsFalse(Sheet(Row("x", "circle", "nearest", "1", "10", radius: "1", count: "1", boost: "2:rim=1"), Idle).Success, "the rim is a charge's");
            Assert.IsFalse(Sheet(Row("x", "burrow", "middle", "1.6", "10", radius: "1", length: "4"), Idle).Success, "a mound chases: not to the middle");
            Assert.IsTrue(Sheet(Row("x", "burrow", "middle", "1.6", "10", radius: "1"), Idle).Success);
        }

        [Test]
        public void ThePrisonRaisesAWideRingOfCrystalsRoundTheArenaAndNoneWhereItLands()
        {
            var definition = Dummy(Row("prison", "circle", "each", "1.6", "50", radius: "1.6", count: "1", warn: "strong", pool: "cage:10"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -6));
            Assert.IsTrue(world.ForceAttack(boss, "prison"));
            // Finisher review 2: marked where they will rise, each CageBurst round; they rise as it lands.
            Assert.AreEqual(0, world.Props.Count(p => p.Kind == PropKind.Crystal), "none yet while it winds up");
            var rises = world.Hazards.Where(h => h.Size == World.CageBurst).ToList();
            Assert.AreEqual(World.CageCrystals, rises.Count, "six marked round the arena");
            // 2026-11-29 (Docs/FinisherFixesA.md): round the arena's middle, wide, not round the player.
            foreach (var rise in rises)
                Assert.AreEqual(World.FloorRadius(boss) * World.CageShare, Vec2.Distance(rise.Position, boss.Home), 0.3f);
            var blast = world.Hazards.Single(h => h.Damage > 0 && h.Size != World.CageBurst);
            Assert.AreEqual(player.Position.X, blast.Position.X, 0.01f, "the blast is still on the player");
            Run(world, 1.8f);
            var crystals = world.Props.Where(p => p.Kind == PropKind.Crystal).ToList();
            Assert.AreEqual(6, crystals.Count, "risen where they were marked; nothing more where the blast landed");
            Assert.IsTrue(crystals.All(c => rises.Any(r => Vec2.Distance(r.Position, c.Position) < 1e-3f)));
            Run(world, 10.2f);
            Assert.AreEqual(0, world.Props.Count(p => p.Kind == PropKind.Crystal), "gone after the pool's seconds");
        }

        [Test]
        public void TheRockfallHurtsFromItsFirstRockAndLeavesPillars()
        {
            var definition = Dummy(Row("rockfall", "circle", "each", "1.6", "50", radius: "1.6", count: "1", warn: "strong", pool: "pillar:14"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -6));
            Assert.IsTrue(world.ForceAttack(boss, "rockfall"));
            Assert.IsTrue(world.Hazards.Any(h => h.Damage > 0), "a finisher's first rock is no lesson");
            Run(world, 1.8f);
            Assert.AreEqual(1, world.Props.Count(p => p.Kind == PropKind.Pillar));
        }

        [Test]
        public void TheRoarComesUpInTheMiddleAndWallsOfWaterFollow()
        {
            var definition = Dummy(Row("roar", "burrow", "middle", "1.8", "50", radius: "3", warn: "strong", follow: "walls:0.6"),
                Row("walls", "wave", "nearest", "1", "20", width: "2.2", count: "2", spread: "0.7", speed: "6"), Idle);
            var (world, boss, player) = Awake(definition, Home + new Vec2(4, -5));
            Assert.IsTrue(world.ForceAttack(boss, "roar"));
            var landing = world.Hazards.Single(h => h.Shape == HazardShape.Circle && h.Damage == 50);
            Assert.AreEqual(0, Vec2.Distance(landing.Position, Home), 0.3f, "up out of the middle, not where its target stood");
            var waves = world.Hazards.Where(h => h.Shape == HazardShape.Wave).ToList();
            Assert.AreEqual(2, waves.Count, "two walls after it");
            Assert.IsTrue(waves.All(w => w.StartTick >= landing.ResolveTick + World.Ticks(0.6f) - 1), "they come once it is up");
            Assert.IsTrue(waves.All(w => w.Width > 0), "each with a gap");
            Run(world, 2);
            Assert.AreEqual(0, Vec2.Distance(boss.Position, Home), 0.3f);
        }

        [Test]
        public void TheLotusFlashesComeFromTheRimEachRunFromAnotherPlace()
        {
            var sheet = Sheet(Row("renka", "charge", "nearest", "1.4", "1", length: "20", width: "1.6", count: "3", speed: "70", warn: "strong", boost: "2:rim=1 again=0.65"), Idle);
            Assert.IsTrue(sheet.Success, string.Join("\n", sheet.Errors));
            var definition = sheet.Find("dummy");
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -5));
            ToPhaseTwo(world, boss, player);
            Assert.IsTrue(world.ForceAttack(boss, "renka"));
            var starts = new System.Collections.Generic.List<Vec2> { boss.Position };
            float reach = Vec2.Distance(boss.Position, Home);
            Assert.Greater(reach, 7, "out at the rim");
            Assert.Greater(Vec2.Distance(boss.Position, player.Position), reach, "across the arena from its target");
            for (int i = 0; i < World.Ticks(6) && starts.Count < 3; i++)
            {
                var state = boss.State;
                world.Step();
                if (state != BossState.Telegraph && boss.State == BossState.Telegraph) starts.Add(boss.Position);
            }
            Assert.AreEqual(3, starts.Count, "three runs");
            Assert.IsTrue(starts.All(s => Vec2.Distance(s, Home) > 7), "each from the rim");
            Assert.Greater(Vec2.Distance(starts[0], starts[1]), 3, "the second from another place");
            Assert.Greater(Vec2.Distance(starts[1], starts[2]), 3, "and the third");
        }
    }
}
