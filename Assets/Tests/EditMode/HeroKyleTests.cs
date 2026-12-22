using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Hero Kyle (EB2, Docs/EndgameBosses.md 2.4) as the sheets have him: his two finishers (World.HeroKyle.cs), the black
    // after-images of his last phase, the clearing behind his hut and what he leaves. His echoes, his reading of a roll
    // and his dawn are BossEchoTests.
    public class HeroKyleTests
    {
        static readonly Vec2 Home = TileMap.Center(20, 22);

        static World Fight(out Boss kyle, out Player player, ulong seed = 7, WorldDifficulty difficulty = WorldDifficulty.Normal, Equipment wearing = null)
        {
            var world = new World(Maps.Room(44), TileMap.Center(20, 5), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0, Difficulty = difficulty }, Gear.Data);
            kyle = world.PlaceBoss(Bosses.Staged.Find("hero_kyle"), Home, 10.5f);
            player = world.AddPlayer("a", wearing);
            player.Position = Home + new Vec2(0, -5);
            world.WakeNow(kyle);
            Run(world, 6);
            Assert.AreNotEqual(BossState.Dormant, kyle.State);
            return world;
        }

        static List<SimEvent> Run(World world, float seconds, Action each = null, bool shielded = true)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                if (shielded) foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                world.Step();
                each?.Invoke();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static BossAttack Attack(string id) => Bosses.Staged.Find("hero_kyle").Attacks.Single(a => a.Id == id);

        static List<BossProp> Dummies(World world, Boss kyle) => world.Props.Where(p => p.Owner == kyle.Id && p.Kind == PropKind.Pillar).ToList();

        [Test]
        public void EveryAttackIsMarkedAndTheFinishersAreTwo()
        {
            var kyle = Bosses.Staged.Find("hero_kyle");
            Assert.IsFalse(kyle.Attacks.Any(a => a.Warning == AttackWarning.Hidden));
            CollectionAssert.AreEquivalent(new[] { "flash", "last_day" }, kyle.Attacks.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id));
            CollectionAssert.AreEquivalent(new[] { "mad_general", "shrine_samurai", "black_knight", "lava_titan", "void_lord" }, kyle.Attacks.Where(a => a.EchoOf != null).Select(a => a.EchoOf.Id));
        }

        // And not only in the sheet: the marks lie on the floor by the middle of the wind-up. The noto stance has none of its
        // own until he is struck: the ring at his feet is the screen's.
        [Test]
        public void EveryAttackLaysItsMarkWhileItWindsUp()
        {
            foreach (var attack in Bosses.Staged.Find("hero_kyle").Attacks.Where(a => a.Weight > 0 && a.Shape != AttackShape.Counter))
            {
                var world = Fight(out var kyle, out var player);
                // The void lord's echo lays again what has just landed, so something has to have landed.
                if (attack.Shape == AttackShape.Rewind)
                {
                    Assert.IsTrue(world.ForceAttack(kyle, "thrust"));
                    Run(world, Attack("thrust").Telegraph + 0.3f, () => player.Health = player.Stats.MaxHealth);
                }
                Assert.IsTrue(world.ForceAttack(kyle, attack.Id), attack.Id);
                Run(world, attack.Telegraph * 0.5f);
                Assert.AreEqual(BossState.Telegraph, kyle.State, attack.Id);
                Assert.IsTrue(world.Hazards.Any(h => h.Source == kyle.Id && h.StartTick <= world.Tick), $"{attack.Id}: marked");
            }
        }

        [Test]
        public void TheFlashIsShelteredBehindADummyAndCutsItDown()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var world = Fight(out var kyle, out var player, seed);
                Assert.IsTrue(world.ForceAttack(kyle, "flash"));
                world.Step();
                var stroke = world.Hazards.Single(h => h.Source == kyle.Id && h.Fells);
                var inWay = Dummies(world, kyle).Where(d => stroke.Contains(d.Position, 0)).ToList();
                Assert.IsNotEmpty(inWay, $"seed {seed}: something to hide behind");
                Assert.AreEqual(inWay.Count, world.Hazards.Count(h => h.Safe), "its shade is marked green");
                // Behind it, not a scratch; beside it the stroke lands.
                var behind = inWay[0].Position + stroke.Direction * (inWay[0].Radius + World.PlayerRadius + 0.3f);
                var events = Run(world, Attack("flash").Telegraph + 0.3f, () => player.Position = behind, false);
                Assert.IsFalse(events.Any(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == kyle.Id), $"seed {seed}: sheltered");
                Assert.IsFalse(Dummies(world, kyle).Any(d => inWay.Any(w => w.Id == d.Id)), $"seed {seed}: cut in two");
            }
        }

        [Test]
        public void TheFlashStrikesWhoStandsInTheOpen()
        {
            var world = Fight(out var kyle, out var player);
            Assert.IsTrue(world.ForceAttack(kyle, "flash"));
            world.Step();
            var stroke = world.Hazards.Single(h => h.Source == kyle.Id && h.Fells);
            // At its near end, before anything that stands in it.
            var open = stroke.Position + stroke.Direction * 4;
            player.Health = player.Stats.MaxHealth;
            var events = Run(world, Attack("flash").Telegraph + 0.3f, () => player.Position = open, false);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == kyle.Id));
        }

        [Test]
        public void TheSevenCutsLeaveOneSpotAndCoverNearlyAllTheRest()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var world = Fight(out var kyle, out var player, seed);
                kyle.Phase = 3;
                player.Position = Home + Vec2.FromAngle(seed * 1.3f) * 6;
                Assert.IsTrue(world.ForceAttack(kyle, "last_day"));
                world.Step();
                var cuts = world.Hazards.Where(h => h.Source == kyle.Id && h.Once && h.Order > 0).OrderBy(h => h.Order).ToList();
                Assert.AreEqual(7, cuts.Count, $"seed {seed}");
                for (int i = 1; i < cuts.Count; i++) Assert.AreEqual(World.Ticks(0.4f), cuts[i].ResolveTick - cuts[i - 1].ResolveTick, 1, "0.4 s apart");
                var eye = world.EyeOfCuts().Value;
                Assert.LessOrEqual(world.Hazards.Count(h => h.Source == kyle.Id), 16, "within what a snapshot carries for one attack");
                foreach (var cut in cuts) Assert.IsFalse(cut.Contains(eye, World.PlayerRadius), $"seed {seed}: cut {cut.Order} misses the spot");
                Assert.Less(Vec2.Distance(eye, player.Position), 12, "walked to before the first falls, or by a roll");
                int open = 0, all = 0;
                for (float y = -9; y <= 9; y += 0.5f)
                    for (float x = -9; x <= 9; x += 0.5f)
                    {
                        if (x * x + y * y > 81) continue;
                        all++;
                        var at = Home + new Vec2(x, y);
                        if (Vec2.Distance(at, eye) > World.CutsEye + 1 && !cuts.Any(c => c.Contains(at, World.PlayerRadius))) open++;
                    }
                Assert.Less(open, all * 0.06f, $"seed {seed}: little else is left");
                // In the spot, all seven pass by.
                var events = Run(world, Attack("last_day").Telegraph + 3, () => player.Position = eye, false);
                Assert.IsFalse(events.Any(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == kyle.Id), $"seed {seed}: safe in the green");
            }
        }

        [Test]
        public void OneCastingOfTheCutsStrikesOnceAndDoesNotKill()
        {
            var world = Fight(out var kyle, out var player, 7, WorldDifficulty.Hard, HitTable.Wearing(Gear.Data, 6));
            world.GainExperience(player, Leveling.TotalFor(55) - player.Experience);
            kyle.Phase = 3;
            Assert.IsTrue(world.ForceAttack(kyle, "last_day"));
            world.Step();
            var cuts = world.Hazards.Where(h => h.Source == kyle.Id && h.Once).ToList();
            // Where two of them cross.
            var spots = from y in Enumerable.Range(-16, 33) from x in Enumerable.Range(-16, 33) select Home + new Vec2(x * 0.5f, y * 0.5f);
            var cross = spots.First(p => Vec2.Distance(p, Home) < 8 && cuts.Count(c => c.Contains(p, 0)) >= 2);
            player.Health = player.Stats.MaxHealth;
            var events = Run(world, Attack("last_day").Telegraph + 2.7f, () => player.Position = cross, false);
            var hits = events.Where(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == kyle.Id).ToList();
            Assert.AreEqual(1, hits.Count);
            Assert.Greater(hits[0].Amount, player.Stats.MaxHealth * 0.6f);
            Assert.IsFalse(player.IsDead);
        }

        [Test]
        public void ItsShadeStrikesTheSamePlaceAgainOnlyInTheLastPhase()
        {
            foreach (int phase in new[] { 2, 3 })
            {
                var world = Fight(out var kyle, out _);
                kyle.Phase = phase;
                int shade = Bosses.Staged.Find("hero_kyle").CauseOf(Attack("shade_cut"));
                bool seen = false;
                Assert.IsTrue(world.ForceAttack(kyle, "cuts"));
                Run(world, 2, () => seen |= world.Hazards.Any(h => h.Source == kyle.Id && h.Cause == shade));
                Assert.AreEqual(phase == 3, seen, "phase " + phase);
            }
        }

        [Test]
        public void NoBlowOfHisTakesAFullBarHoweverHardTheWorld()
        {
            foreach (var difficulty in DifficultySheet.Current.Levels)
            {
                var rows = HitTable.Build(Gear.Data, Monsters.Shipped, Bosses.Staged, difficulty.Damage).Where(r => r.Who == "용사 카일").ToList();
                Assert.IsNotEmpty(rows);
                foreach (var row in rows) Assert.LessOrEqual(row.Geared, DamageBands.SparedShare + 0.001f, $"{difficulty.Name} {row.What}");
            }
        }

        // The door to his clearing stands by the hut and is walked to, on every map.
        [Test]
        public void TheWayBehindTheHutIsFound([Values(1ul, 2ul, 3ul, 5ul, 8ul, 13ul)] ulong seed)
        {
            var world = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Shipped.Arenas, WorldGenerator.LandmarkVersion, Tiles.Shipped.Terrain);
            var gates = DungeonPocket.LairGates(world, Bosses.Staged, 0).Where(g => g.Lair.Id == "hero_kyle").ToList();
            Assert.AreEqual(1, gates.Count, $"seed {seed}: one door");
            var hut = world.Places.Single(p => p.Definition.Id == "hero_hut");
            Assert.Less(Vec2.Distance(gates[0].Center, TileMap.Center(hut.X, hut.Y)), 14, "by the hut");
            var flow = new FlowField(world.Map);
            flow.Build(new[] { TileMap.Center(hut.X, hut.Y - 1) }, int.MaxValue - 1);
            Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(gates[0].X, gates[0].Y));
        }

        [Test]
        public void HeLeavesTheDawnHerosThings()
        {
            var his = Gear.Data.Bases.Where(b => b.Legendary == "hero_kyle").ToList();
            Assert.AreEqual(3, his.Count(b => b.SetId == "dawn_hero"));
            Assert.AreEqual(1, his.Count(b => b.Slot == ItemSlot.Weapon && b.Id == "unswung_sword"));
            Assert.AreEqual("rift_shard", Bosses.Staged.Find("hero_kyle").MaterialId);
        }
    }
}
