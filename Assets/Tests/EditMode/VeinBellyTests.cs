using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The vein eater's belly (Docs/Bosses.md 그룸, World.VeinEater.cs): every blow of his ends in the ore he ate last,
    // and which vein is broken first is which one he will not have.
    public class VeinBellyTests
    {
        static World Gallery(out Boss boss, out Player player, int phase = 1)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("vein_eater")) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            boss = world.Bosses.Single();
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 0.2f); i++) world.Step();
            player.Position = boss.Home + new Vec2(0, -4);
            world.WakeNow(boss);
            Rest(world, boss, 6);
            for (int next = 2; next <= phase; next++)
            {
                world.DamageBoss(boss, player.Id, (int)Math.Ceiling(boss.Health - boss.MaxHealth * (next == 2 ? 0.6f : 0.3f)), false);
                Rest(world, boss, boss.Definition.Roar + 6);
                Assert.AreEqual(next, boss.Phase);
            }
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(4, 0);
            Rest(world, boss, 0.2f);
            return world;
        }

        // Unhurt; each: after every step.
        static void Run(World world, float seconds, Action each = null)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                world.Step();
                world.TakeEvents();
                each?.Invoke();
            }
        }

        // The same, and he begins nothing of his own.
        static void Rest(World world, Boss boss, float seconds, Action each = null) => Run(world, seconds, () =>
        {
            if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
            each?.Invoke();
        });

        // Which beats of an attack came, by their ids.
        static HashSet<string> Beats(World world, Boss boss, string attack, float seconds)
        {
            var came = new HashSet<string>();
            Assert.IsTrue(world.ForceAttack(boss, attack));
            var by = boss.Attack;
            void Look()
            {
                foreach (var hazard in world.Hazards)
                    if (hazard.Source == boss.Id && by.BeatAt(hazard.Beat) is BossBeat beat) came.Add(beat.Id);
            }
            Look();
            Rest(world, boss, seconds, Look);
            return came;
        }

        static List<BossProp> Veins(World world) => world.Props.Where(p => p.Kind == PropKind.Vein).ToList();

        [Test]
        public void EachPhaseHeHasAnOreOfHisOwnAndTheOtherTwoStandAsVeins([Values(1, 2, 3)] int phase)
        {
            var world = Gallery(out var boss, out _, phase);
            var his = new[] { VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal }[phase - 1];
            Assert.AreEqual(his, World.OreIn(boss));
            var lode = world.Props.Single(p => p.Kind == PropKind.Lode);
            Assert.AreEqual((int)his, lode.Order, "it glows in him");
            Assert.IsFalse(lode.Breakable);
            if (phase == 1) Assert.IsTrue(Veins(world).All(v => v.Wakes), "only those he was woken by");
            else CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }.Where(o => o != (int)his), Veins(world).Select(v => v.Order));
        }

        [Test]
        public void EveryBlowEndsInTheOreHeAteAndInNoOther()
        {
            var world = Gallery(out var boss, out _, 3);
            foreach (var ore in new[] { VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal })
                foreach (string attack in new[] { "claw", "spike_line", "quake", "cave_in" })
                {
                    world.ForceOre(boss, ore);
                    boss.Position = boss.Home;
                    var came = Beats(world, boss, attack, 7);
                    var wanted = boss.Definition.Attacks.Single(a => a.Id == attack).Beats.Where(b => World.OreOf(b) == VeinOre.None || World.OreOf(b) == ore).Select(b => b.Id);
                    CollectionAssert.AreEquivalent(wanted, came, $"{attack} with {ore}");
                }
        }

        [Test]
        public void TheVeinLeftStandingIsTheOneHeEats([Values(true, false)] bool nearest)
        {
            var world = Gallery(out var boss, out _, 2);
            var veins = Veins(world).OrderBy(v => Vec2.Distance(v.Position, boss.Position)).ToList();
            var (broken, left) = nearest ? (veins[0], veins[1]) : (veins[1], veins[0]);
            world.ForceBreak(broken);
            Assert.IsTrue(world.ForceAttack(boss, "eat_vein"));
            Rest(world, boss, 4);
            Assert.AreEqual((VeinOre)left.Order, World.OreIn(boss));
            Assert.AreEqual(left.Order, world.Props.Single(p => p.Kind == PropKind.Lode).Order);
            Assert.IsTrue(boss.Raging);
            Assert.IsEmpty(Veins(world));
        }

        [Test]
        public void BothBrokenHeKeepsWhatHeHadAndTwoMoreComeUpLater()
        {
            var world = Gallery(out var boss, out _, 2);
            foreach (var vein in Veins(world)) world.ForceBreak(vein);
            Rest(world, boss, World.VeinsAgain - 1);
            Assert.IsEmpty(Veins(world));
            Assert.AreEqual(VeinOre.Crystal, World.OreIn(boss));
            Rest(world, boss, 2);
            CollectionAssert.AreEquivalent(new[] { (int)VeinOre.Iron, (int)VeinOre.Coal }, Veins(world).Select(v => v.Order));
            Assert.IsTrue(Veins(world).All(v => v.Breakable && Vec2.Distance(v.Position, boss.Home) < World.FloorRadius(boss)));
        }

        [Test]
        public void ARunsBeatsAllComeBeforeHeDoesAnythingElse([Values("tunnel_rush", "frenzy")] string attack)
        {
            // What follows a charge used to be cut short by the next attack.
            var world = Gallery(out var boss, out _, attack == "frenzy" ? 3 : 2);
            foreach (var ore in new[] { VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal })
            {
                world.ForceOre(boss, ore);
                boss.Position = boss.Home;
                boss.StateTicks = 0;
                Assert.IsTrue(world.ForceAttack(boss, attack));
                var by = boss.Attack;
                var came = new HashSet<string>();
                // Left to himself: until he begins something else.
                Run(world, 14, () =>
                {
                    if (boss.Attack == null || boss.Attack.Id == attack)
                        foreach (var hazard in world.Hazards)
                            if (hazard.Source == boss.Id && by.BeatAt(hazard.Beat) is BossBeat beat) came.Add(beat.Id);
                });
                foreach (var beat in by.Beats.Where(b => World.OreOf(b) == VeinOre.None || World.OreOf(b) == ore)) Assert.Contains(beat.Id, came.ToList(), $"{attack} with {ore}");
                Rest(world, boss, 8);
            }
        }

        // The standard of Docs/BossRework.md 2 holds whatever he has eaten, not only for what each phase starts with
        // (BossBeatsTests measures that).
        [Test]
        public void HoweverHeIsFedHeIsWideIsNoOneMoveAndLeavesAWay([Values(2, 3)] int phase, [Values(VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal)] VeinOre ore)
        {
            var definition = Bosses.Staged.Find("vein_eater");
            var attacks = definition.Attacks.Where(a => a.InPhase(phase) && a.Damage > 0).ToList();
            const int seeds = 4;
            var measured = new PatternReport[seeds][];
            Parallel.For(0, seeds, i =>
            {
                var probe = PatternProbe.Stage(Gear.Data, Monsters.Shipped, definition, (ulong)i + 1);
                probe.Ready(phase);
                var world = (World)typeof(PatternProbe).GetField("_world", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(probe);
                world.ForceOre(world.Bosses.Single(), ore);
                measured[i] = attacks.Select(a => probe.Measure(a.Id)).ToArray();
            });
            foreach (var report in measured.SelectMany(r => r))
            {
                string what = $"{report} ({ore})";
                Assert.IsTrue(report.Survivable, what);
                Assert.IsFalse(report.Thoughtless, what);
                Assert.GreaterOrEqual(report.Points, report.Strong ? 9 : 5, what);
                Assert.LessOrEqual(report.Rolls, 1, what);
            }
        }
    }
}
