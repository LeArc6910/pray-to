using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The void devourer (EB6, Docs/BossRework.md 4.6절, World.VoidDevourer.cs, World.VoidDevourer.Holes.cs): a run across the whole arena (N16), a
    // mouth that swallows and gives back (N17), a body with parts that break, and isles over the void of which one is
    // broken off for the rest of the fight (N18). What it bites is a hole till a falling piece, or a light in its belly
    // put out, gives the ground back.
    public partial class VoidDevourerTests
    {
        // Dressed for it: bare, the snap alone would fell them.
        static Equipment Kit()
        {
            var kit = new Equipment();
            var random = new GameRandom(5, 5);
            foreach (string id in new[] { "whale_helm", "whale_mantle", "gate_boots", "whale_ring", "star_rift_eye" })
            {
                var one = Gear.Data.FindBase(id);
                kit.Equip(new LootGenerator(Gear.Data).RollItem(one, one.Level, Rarity.Common, random));
            }
            return kit;
        }

        static World Lair(out Boss boss, out Player player, out DungeonInstance lair, int players = 1, ulong seed = 7, WorldDifficulty difficulty = WorldDifficulty.Normal, bool wake = true)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0, Difficulty = difficulty }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("void_devourer")) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", Kit());
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            lair = world.DungeonOf(gate);
            boss = world.Bosses.Single();
            for (int i = 1; i < players; i++) world.AddPlayer("p" + i, Kit());
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 0.2f); i++) world.Step();
            if (!wake) return world;
            for (int i = 0; i < players; i++) world.Players[i].Position = boss.Home + new Vec2(i, -4);
            world.WakeNow(boss);
            Run(world, 6);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            foreach (var one in world.Players) one.HolyShield = one.HolyShieldTicks = 0;
            world.TakeEvents();
            return world;
        }

        // Held where they are and unhurt, unless the test asks for the blows.
        static List<SimEvent> Run(World world, float seconds, Action each = null, bool safe = true)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                if (safe) foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                else foreach (var player in world.Players) player.Health = player.Stats.MaxHealth;
                world.Step();
                each?.Invoke();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static Vec2 Isle(Boss boss, int isle) => boss.Home + World.IsleOffset(isle);

        static bool Stands(World world, Vec2 at) => !world.Map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y));

        [Test]
        public void ItSwimsOverFiveIsles()
        {
            var world = Lair(out var boss, out _, out _);
            Assert.AreEqual(5, world.IslesOf(boss).Count);
            Assert.AreEqual(boss.Home, world.IslesOf(boss)[0].At);
            var gap = boss.Home + new Vec2(9, 9);
            Assert.AreEqual(TileType.BrokenPlate, world.Map[TileMap.Cell(gap.X), TileMap.Cell(gap.Y)], "the void between them");
            Assert.IsTrue(boss.Definition.Floats);
        }

        [Test]
        public void TheFiresThatWakeItStandOnTheMiddleIsle()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var world = Lair(out var boss, out _, out _, seed: seed, wake: false);
                var fires = world.Props.Where(p => p.Owner == boss.Id && p.Wakes).ToList();
                Assert.AreEqual(5, fires.Count);
                foreach (var fire in fires)
                {
                    Assert.LessOrEqual(Vec2.Distance(fire.Position, boss.Home), World.MiddleIsle, $"seed {seed}: over the void");
                    Assert.IsTrue(Stands(world, fire.Position), $"seed {seed}: on stone");
                }
            }
        }

        [Test]
        public void ItsPassCrossesTheWholeArenaAsEachMarkLands()
        {
            var world = Lair(out var boss, out var player, out _);
            player.Position = boss.Home + new Vec2(0, -3);
            Assert.IsTrue(world.ForceAttack(boss, "star_passage"));
            Assert.IsTrue(boss.Away, "gone into the void while it winds up");
            var from = new List<Vec2>();
            var to = new List<Vec2>();
            var was = boss.State;
            bool near = true;
            Run(world, 4, () =>
            {
                if (boss.State == BossState.Charge && was != BossState.Charge) from.Add(boss.ChargeFrom);
                if (boss.State != BossState.Charge && was == BossState.Charge) to.Add(boss.Position);
                // The body is over the arena as its mark lands, not before anyone sees where it will come.
                if (boss.State == BossState.Charge && was != BossState.Charge) near &= world.Hazards.Any(h => h.Shape == HazardShape.Line && h.ResolveTick - world.Tick < 8);
                was = boss.State;
            });
            Assert.AreEqual(2, from.Count, "twice in its first phase");
            Assert.IsTrue(near);
            for (int i = 0; i < from.Count; i++)
            {
                Assert.Greater(Vec2.Distance(from[i], boss.Home), World.IsleReach + World.OuterIsle, "from beyond every isle");
                Assert.Greater(Vec2.Distance(from[i], to[i]), boss.ArenaRadius, "all the way across");
            }
            Assert.IsTrue(Stands(world, to.Last()), "to rest over ground a blade reaches from");
            Assert.IsFalse(boss.Away);
        }

        [Test]
        public void ABiteLeavesAHoleAndTheOldestClosesWhenThereAreTooMany()
        {
            var world = Lair(out var boss, out var player, out _);
            Assert.AreEqual(World.MostHoles(1), boss.Holes.Count, "it has eaten before anyone came");
            foreach (var hole in boss.Holes)
            {
                Assert.AreEqual(BossFloor.Swallowed, boss.Floor.At(hole.At));
                Assert.IsTrue(world.BadGround(hole.At));
                Assert.LessOrEqual(Vec2.Distance(hole.At, boss.Home) + hole.Radius, World.MiddleIsle, "a way round it is left");
            }
            Assert.AreEqual(boss.Holes.Count, world.Props.Count(p => p.Kind == PropKind.Belly), "a light in its belly for each");
            var oldest = boss.Holes[0].At;
            boss.Position = boss.Home;
            // Clear of both: a bite over a hole would take that one's place.
            player.Position = boss.Home + new Vec2(2.9f, -2.9f);
            Assert.IsTrue(world.ForceAttack(boss, "swallow"));
            Run(world, 2.2f);
            Assert.AreEqual(World.MostHoles(1), boss.Holes.Count);
            Assert.IsFalse(boss.Holes.Any(h => Vec2.Distance(h.At, oldest) < 0.1f), "the oldest gave way");
            Assert.AreEqual(BossFloor.Clean, boss.Floor.At(oldest));
            boss.Phase = 3;
            Assert.AreEqual(4, World.MostHoles(boss.Phase));
        }

        [Test]
        public void WhoeverWalksIntoAHoleIsThrownOutHurtButARollCarriesThemAcross()
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Position = boss.Home + new Vec2(0, 14);
            var hole = boss.Holes[0].At;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(20);
            player.Position = hole;
            float health = player.Health;
            world.Step();
            Assert.Greater(Vec2.Distance(player.Position, hole), World.HoleRadius);
            Assert.IsTrue(Stands(world, player.Position));
            Assert.Less(player.Health, health);

            Run(world, 1);
            player.Position = hole + new Vec2(-1.8f, 0);
            player.HolyShield = player.HolyShieldTicks = 0;
            health = player.Health;
            Assert.IsTrue(world.Roll(player.Id, new Vec2(1, 0)));
            for (int i = 0; i < World.Ticks(0.2f); i++)
            {
                world.MovePlayer(player.Id, player.Position + new Vec2(0.4f, 0), new Vec2(1, 0), 3);
                world.Step();
            }
            Assert.GreaterOrEqual(player.Health, health, "over it, not into it");
        }

        [Test]
        public void AFallingIslesPieceFillsTheHoleItLandsOn()
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Phase = 2;
            var hole = boss.Holes[0].At;
            var other = boss.Holes[1].At;
            // Stood beside the hole; the pieces come down where they are.
            Assert.IsTrue(world.ForceAttack(boss, "isle_crash"));
            var beside = hole + (hole - boss.Home).Normalized * -(World.HoleRadius + 0.3f);
            Run(world, 3, () => player.Position = beside);
            Assert.IsFalse(boss.Holes.Any(h => Vec2.Distance(h.At, hole) < 0.1f));
            Assert.AreEqual(BossFloor.Clean, boss.Floor.At(hole));
            Assert.IsTrue(boss.Holes.Any(h => Vec2.Distance(h.At, other) < 0.1f), "only the one it fell on");
        }

        [Test]
        public void ThreeLightsPutOutBringItDownAndEverythingItAteComesBack()
        {
            var world = Lair(out var boss, out _, out _);
            boss.Phase = 2;
            for (int i = 1; i <= World.LightsToFell; i++)
            {
                if (boss.Holes.Count == 0)
                {
                    boss.Position = boss.Home;
                    world.Players[0].Position = boss.Home + new Vec2(0, -4);
                    Assert.IsTrue(world.ForceAttack(boss, "swallow"));
                    Run(world, 2.2f);
                }
                Assert.IsNotEmpty(boss.Holes, $"light {i}");
                var hole = boss.Holes[0];
                world.ForceBreak(world.Props.First(p => p.Id == hole.Light.Id));
                Assert.AreEqual(BossFloor.Clean, boss.Floor.At(hole.At), "that ground is back");
                Assert.AreEqual(i % World.LightsToFell, boss.LightsOut);
            }
            Assert.AreEqual(BossState.Stun, boss.State);
            Assert.IsEmpty(boss.Holes);
            Assert.IsEmpty(world.Props.Where(p => p.Kind == PropKind.Belly));
            Run(world, World.FelledSeconds - 0.5f);
            Assert.AreEqual(BossState.Stun, boss.State, "open for a good while");
            Run(world, 1);
            Assert.AreNotEqual(BossState.Stun, boss.State);
        }

        static void Snap(World world, Boss boss, params Player[] caught)
        {
            boss.Position = boss.Home;
            for (int i = 0; i < caught.Length; i++) caught[i].Position = boss.Home + new Vec2(i * 0.5f, -3);
            Assert.IsTrue(world.ForceAttack(boss, "swallow"));
            for (int i = 0; i < World.Ticks(2) && !caught.Any(p => p.SwallowedBy != 0); i++)
            {
                foreach (var player in world.Players) player.Health = player.Stats.MaxHealth;
                world.Step();
            }
        }

        // So the screen can show all of what they will bite from the first of its drawing in (Docs/EffectReview/void_devourer.md).
        [Test]
        public void ItsJawsShutTheWayItFacedAsItBeganWhereverItsTargetWent([Values(1, 3)] int phase, [Values(-1, 1)] int side)
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Position = boss.Home;
            boss.Phase = phase;
            player.Position = boss.Home + new Vec2(0, -5);
            Assert.IsTrue(world.ForceAttack(boss, "swallow"));
            var faced = boss.Facing;
            Assert.Greater(Vec2.Dot(faced, new Vec2(0, -1)), 0.99f, "at its target as it began");
            Hazard snap = null;
            Run(world, 1.6f, () =>
            {
                player.Position = boss.Home + Vec2.FromAngle(MathF.Min(1, (world.Tick - boss.Score.Ends + World.Ticks(4)) * 0.03f) * side - MathF.PI / 2) * 5;
                Assert.Greater(Vec2.Dot(faced, boss.Facing), 0.999f, "it does not turn till they shut");
                snap ??= world.Hazards.FirstOrDefault(h => h.Source == boss.Id && h.Shape == HazardShape.Cone && boss.Attack?.BeatAt(h.Beat)?.Id == "snap");
            });
            Assert.IsNotNull(snap);
            Assert.Greater(Vec2.Dot(faced, snap.Direction), 0.999f);
        }

        [Test]
        public void TheSwallowedRideInsideUntilTheyBeatTheirWayOut()
        {
            var world = Lair(out var boss, out var player, out _);
            Snap(world, boss, player);
            Assert.AreEqual(boss.Id, player.SwallowedBy);
            Assert.IsTrue(player.Held);
            Assert.AreEqual(1, world.Props.Count(p => p.Kind == PropKind.Throat));
            Assert.IsFalse(world.Roll(player.Id, new Vec2(1, 0)), "no rolling out");
            Run(world, 1, () =>
            {
                world.MovePlayer(player.Id, player.Position + new Vec2(0.2f, 0), new Vec2(1, 0), 3);
                Assert.That(Vec2.Distance(player.Position, boss.Position), Is.LessThan(1.5f));
            });
            Assert.AreEqual(boss.Id, player.SwallowedBy, "still inside while the hands are still");
            world.SetAttacking(player.Id, true);
            float health = player.Health;
            Run(world, 0.25f * World.SwallowBeats + 0.3f, safe: true);
            Assert.AreEqual(0, player.SwallowedBy, "beaten out before the time is up");
            Assert.IsTrue(Stands(world, player.Position), "onto ground");
            Assert.AreEqual(0, world.Props.Count(p => p.Kind == PropKind.Throat));
        }

        [Test]
        public void OneWhoDoesNothingIsSpatOutHurtWhenTheTimeIsUp()
        {
            var world = Lair(out var boss, out var player, out _);
            Snap(world, boss, player);
            world.TakeEvents();
            var hits = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(World.SwallowSeconds + 0.3f) && player.SwallowedBy != 0; i++)
            {
                world.Step();
                hits.AddRange(world.TakeEvents().Where(e => e.Type == SimEventType.Hit && e.Target == player.Id));
            }
            Assert.AreEqual(0, player.SwallowedBy);
            Assert.AreEqual(1, hits.Count, "nothing reaches one inside but the spitting out");
        }

        [Test]
        public void ACompanionBreaksTheScalesOverItsThroatToFreeThem()
        {
            var world = Lair(out var boss, out var player, out _, players: 2);
            world.Players[1].Position = boss.Home + new Vec2(0, 5);
            Snap(world, boss, player);
            Assert.AreEqual(boss.Id, player.SwallowedBy);
            Assert.AreEqual(0, world.Players[1].SwallowedBy);
            world.ForceBreak(world.Props.Single(p => p.Kind == PropKind.Throat));
            Assert.AreEqual(0, player.SwallowedBy);
        }

        [Test]
        public void FromTheThirdAwakeningItSwallowsTwo()
        {
            foreach (var (awakening, held) in new[] { (0, 1), (3, 2) })
            {
                var world = Lair(out var boss, out var player, out _, players: 3);
                world.ForceAwakening(boss, awakening);
                Snap(world, boss, world.Players.ToArray());
                Assert.AreEqual(held, world.Players.Count(p => p.SwallowedBy != 0), $"awakening {awakening}");
            }
        }

        // Twice the health, and up to 28.9 times that awakened (Docs/BossHealthPlan.md): the scales over its throat and the
        // lights of its belly are what they were of the 825000 it had, times the rift's steps it took then. Its parts are its body.
        [Test]
        public void HoweverMuchHealthItHasItsThroatAndItsLightsAskForNoMore([Values(0, 5, 10)] int awakening)
        {
            var world = Lair(out var boss, out var player, out _, players: 2);
            world.ForceAwakening(boss, awakening);
            float before = 825000 * (awakening == 0 ? 1 : RiftStageSheet.Current.Of(awakening).Health)
                * boss.MaxHealth / (boss.Definition.Health * boss.Definition.AwakenStep(awakening).Health);
            world.Players[1].Position = boss.Home + new Vec2(0, 5);
            Snap(world, boss, player);
            Assert.AreEqual(before * 0.015f / 1.25f, world.Props.Single(p => p.Kind == PropKind.Throat).MaxHealth, before * 1e-4f);
            var old = new HashSet<int>(world.Props.Select(p => p.Id));
            foreach (var hole in boss.Holes.ToList()) world.ForceBreak(hole.Light);
            for (int i = 0; i < 40 && world.Props.All(p => p.Kind != PropKind.Belly || old.Contains(p.Id)); i++)
            {
                if (boss.Attack == null) world.ForceAttack(boss, "swallow");
                Run(world, 0.5f);
            }
            Assert.AreEqual(before * 0.012f / 1.25f, world.Props.First(p => p.Kind == PropKind.Belly && !old.Contains(p.Id)).MaxHealth, before * 1e-4f);
        }

        [Test]
        public void WhoeverIsInsideAsItCrossesBeyondTheRimIsStillInTheFight()
        {
            var world = Lair(out var boss, out var player, out _);
            Snap(world, boss, player);
            Assert.AreEqual(boss.Id, player.SwallowedBy);
            Assert.IsTrue(world.ForceAttack(boss, "star_passage"));
            float farthest = 0;
            Run(world, 3, () =>
            {
                farthest = Math.Max(farthest, Vec2.Distance(boss.Position, boss.Home));
                Assert.IsTrue(boss.CountedFor.Contains(player.Id));
            });
            Assert.Greater(farthest, World.IsleReach + World.OuterIsle);
        }

        [Test]
        public void ItsFallGivesBackWhoeverIsInside()
        {
            var world = Lair(out var boss, out var player, out _);
            Snap(world, boss, player);
            boss.Health = 0;
            Run(world, 0.2f);
            Assert.AreEqual(0, player.SwallowedBy);
            Assert.IsTrue(Stands(world, player.Position));
            Assert.IsEmpty(world.Props.Where(p => p.Owner == boss.Id));
        }

        [Test]
        public void ItsPartsBreakAtACostToItAndWeakenItsBlows()
        {
            var world = Lair(out var boss, out var player, out _);
            var parts = world.Props.Where(p => World.IsPart(p.Kind)).ToList();
            Assert.AreEqual(4, parts.Count);
            Assert.AreEqual(boss.MaxHealth * World.PartShare, parts[0].Health, 1);
            Run(world, 1);
            foreach (var part in parts) Assert.AreEqual(0, Vec2.Distance(part.Position, World.PartAt(boss.Position, boss.Facing, boss.BodyWay, part.Kind, part.Order)), 0.01f, "a screen places them by itself");

            // How wide and how long its first mark is.
            (float Size, float Width) First(string id)
            {
                boss.Position = boss.Home;
                player.Position = boss.Home + new Vec2(0, -4);
                var before = world.Hazards.Select(h => h.Id).ToList();
                Assert.IsTrue(world.ForceAttack(boss, id), id);
                Run(world, 0.1f);
                var mark = world.Hazards.First(h => h.Source == boss.Id && h.Damage > 0 && !before.Contains(h.Id));
                return (mark.Size, mark.Width);
            }
            var whole = new[] { "star_passage", "star_scatter", "tail_lash" }.ToDictionary(id => id, First);
            float health = boss.Health;
            foreach (var part in parts) world.ForceBreak(part);
            Assert.AreEqual(boss.MaxHealth * World.PartCost * 4, health - boss.Health, 8);
            Assert.Less(First("star_scatter").Size, whole["star_scatter"].Size);
            Assert.Less(First("tail_lash").Width, whole["tail_lash"].Width);
            Assert.Less(First("tail_lash").Size, whole["tail_lash"].Size);
            Assert.Less(First("star_passage").Width, whole["star_passage"].Width);
        }

        [Test]
        public void BrokenPartsGrowBackWithAPhaseOnlyFromTheSixthAwakening()
        {
            foreach (var (awakening, left) in new[] { (5, 3), (6, 4) })
            {
                var world = Lair(out var boss, out _, out _);
                world.ForceAwakening(boss, awakening);
                world.ForceBreak(world.Props.First(p => p.Kind == PropKind.Tail));
                Run(world, 0.2f);
                Assert.AreEqual(3, world.Props.Count(p => World.IsPart(p.Kind)));
                boss.Phase = 2;
                Run(world, 0.2f);
                Assert.AreEqual(left, world.Props.Count(p => World.IsPart(p.Kind)), $"awakening {awakening}");
            }
        }

        [Test]
        public void AnIsleShakesThenFallsForTheRestOfTheFight()
        {
            foreach (var (awakening, standing) in new[] { (0, 4), (9, 3) })
            {
                var world = Lair(out var boss, out var player, out var lair);
                world.ForceAwakening(boss, awakening);
                player.Position = Isle(boss, World.FirstToFall);
                boss.Phase = 3;
                boss.State = BossState.Recover;
                boss.StateTicks = World.Ticks(20);
                Run(world, World.IsleShake * 0.5f);
                Assert.IsTrue(world.Hazards.Any(h => h.Shape == HazardShape.Circle && Vec2.Distance(h.Position, Isle(boss, World.FirstToFall)) < 0.1f), "seen coming");
                Assert.IsTrue(Stands(world, Isle(boss, World.FirstToFall)));
                float before = player.Health;
                bool fell = false;
                Run(world, World.IsleShake * 2.5f, () =>
                {
                    if (!fell && !Stands(world, Isle(boss, World.FirstToFall)))
                    {
                        fell = true;
                        Assert.IsTrue(Stands(world, player.Position), "thrown back onto what still stands");
                        Assert.Less(player.Health, before);
                    }
                });
                Assert.IsTrue(fell);
                Assert.AreEqual(standing, world.IslesOf(boss).Count, $"awakening {awakening}");
                Assert.IsTrue(lair.Has(DungeonFlags.LairPhase3));
                Assert.AreEqual(awakening >= 9, lair.Has(DungeonFlags.LairPhase4));

                // Left alone it goes back to sleep and its isles stand again.
                player.Position = world.Gates.Last().Center;
                Run(world, 15);
                Assert.AreEqual(BossState.Dormant, boss.State);
                Assert.AreEqual(5, world.IslesOf(boss).Count);
                Assert.IsEmpty(world.Props.Where(p => World.IsPart(p.Kind)));
            }
        }

        [Test]
        public void TheCrashTakesTheWholeIsleItsTargetStandsOn()
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Phase = 3;
            player.Position = Isle(boss, 2) + new Vec2(-2.5f, 1);
            Assert.IsTrue(world.ForceAttack(boss, "isle_crash"));
            var mark = world.Hazards.Single(h => h.Shape == HazardShape.Circle && h.Damage > 0 && h.Size > 4);
            Assert.AreEqual(0, Vec2.Distance(Isle(boss, 2), mark.Position), 0.01f);
            Assert.GreaterOrEqual(mark.Size, World.OuterIsle);
            // What falls after it is stepped clear of.
            var edge = player.Position;
            float left = float.MaxValue;
            bool struck = false;
            Run(world, boss.Attack.Telegraph + 0.2f, () =>
            {
                left = mark.ResolveTick - world.Tick;
                player.Position = left > 2 ? boss.Home + new Vec2(3, -3) : edge;
                if (left <= 0 && left > -2) struck |= player.Health < player.Stats.MaxHealth;
            }, safe: false);
            Assert.IsTrue(struck, "the edge of the isle too");
        }

        [Test]
        public void ItsJawsCloseOnTheWorldFromBothSidesAndThenOnTheThroatBetween()
        {
            var world = Lair(out var boss, out _, out _);
            boss.Phase = 3;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(20);
            Run(world, World.IsleShake + 1);
            Assert.IsTrue(world.ForceAttack(boss, "world_swallow"));
            // What is left between the jaws, across them, wherever a body fits over the middle isle.
            float Between(List<Hazard> jaws)
            {
                var over = new Vec2(-jaws[0].Direction.Y, jaws[0].Direction.X);
                return Enumerable.Range(-60, 121).Count(i => !jaws.Any(h => world.StrikesAt(h, boss.Home + over * (i * 0.1f)))) * 0.1f;
            }
            var landed = new List<(int Isles, bool Throat, float Left)>();
            Run(world, 9, () =>
            {
                var bite = world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.ResolveTick == world.Tick + 1 && boss.Attack?.BeatAt(h.Beat)?.Id is string id && !id.StartsWith("shed")).ToList();
                if (bite.Count > 0) landed.Add((Enumerable.Range(0, 4).Count(k => bite.Any(h => world.StrikesAt(h, Isle(boss, k)))), bite.Any(h => world.StrikesAt(h, boss.Home)), bite.Count == 2 ? Between(bite) : 0));
            });
            Assert.AreEqual(6, landed.Count, "three bites and three gulps");
            for (int i = 0; i < 6; i++) Assert.AreEqual(i % 2 == 1, landed[i].Throat, $"{i}: the jaws leave the way between them, the gulp takes it");
            Assert.GreaterOrEqual(landed[0].Isles, 2, "out over the isles");
            Assert.IsTrue(landed[0].Left > landed[2].Left && landed[2].Left > landed[4].Left && landed[4].Left > 1, "narrower each time");
        }

        [Test]
        public void ItsTailComesOverTheRimAndItGoesOutAfterIt()
        {
            var world = Lair(out var boss, out var player, out _);
            player.Position = boss.Home + new Vec2(0, -3);
            Assert.IsTrue(world.ForceAttack(boss, "tail_lash"));
            var before = world.Hazards.Where(h => h.Source == boss.Id && h.Shape != HazardShape.Cone).Select(h => h.Id).ToList();
            var ways = new List<Vec2>();
            float furthest = 0;
            Run(world, 4, () =>
            {
                foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.ResolveTick == world.Tick + 1 && !before.Contains(h.Id)))
                {
                    Assert.IsFalse(Stands(world, h.Position), "from over the void");
                    if (h.Shape == HazardShape.Cone) ways.Add(h.Direction);
                }
                furthest = Math.Max(furthest, Vec2.Distance(boss.Position, boss.Home));
            });
            Assert.AreEqual(6, ways.Count);
            float turned = Enumerable.Range(1, 5).Sum(i => Math.Sign(ways[i - 1].X * ways[i].Y - ways[i - 1].Y * ways[i].X));
            Assert.AreEqual(5, Math.Abs(turned), "over in one long pass, never back");
            Assert.Greater(furthest, World.MiddleIsle + 6, "the body is out beyond the rim");
            Run(world, 3);
            Assert.Less(Vec2.Distance(boss.Position, boss.Home), World.MiddleIsle + 1.5f, "and it is back at the rim after");
        }

        [Test]
        public void BetweenBlowsItSwimsAlongTheRimOfTheIsle()
        {
            var world = Lair(out var boss, out var player, out _);
            player.Position = boss.Home;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(12);
            Run(world, 4);
            float turned = 0;
            var last = boss.Position;
            Run(world, 4, () =>
            {
                Assert.AreEqual(World.MiddleIsle + World.SwimOff, Vec2.Distance(boss.Position, boss.Home), 0.6f);
                turned += Vec2.Distance(boss.Position, last);
                last = boss.Position;
            });
            Assert.Greater(turned, 3, "slowly round");
        }

        [Test]
        public void TheStarsOfItsSkyGoOutInTurnAndTheLastLeavesAHole()
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Phase = 2;
            player.Position = boss.Home;
            var before = world.Hazards.Select(h => h.Id).ToList();
            Assert.IsTrue(world.ForceAttack(boss, "star_ring"));
            var stars = new List<Vec2>();
            var threads = new List<(Vec2 From, Vec2 To)>();
            Run(world, 6, () =>
            {
                foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.ResolveTick == world.Tick + 1 && !before.Contains(h.Id)))
                {
                    if (h.Shape == HazardShape.Circle && stars.Count < World.StarsOfIt) stars.Add(h.Position);
                    if (h.Shape == HazardShape.Line && threads.Count < World.StarsOfIt - 1) threads.Add((h.Position, h.Position + h.Direction * h.Size));
                }
            });
            Assert.AreEqual(World.StarsOfIt, stars.Count);
            for (int i = 0; i < threads.Count; i++)
            {
                Assert.AreEqual(0, Vec2.Distance(stars[i], threads[i].From), 0.05f, $"{i}: from the star that went out");
                Assert.AreEqual(0, Vec2.Distance(stars[i + 1], threads[i].To), 0.05f, $"{i}: to the next");
            }
            Assert.IsTrue(boss.Holes.Any(h => Vec2.Distance(h.At, stars[World.StarsOfIt - 1]) < 0.5f), "nothing is left where the last was: " + stars[World.StarsOfIt - 1] + " / " + string.Join(" ", boss.Holes.Select(h => h.At)) + " home " + boss.Home);
        }

        [Test]
        public void AStarThatFallsInAHoleIsStoodOnAWhileAndThenSinks()
        {
            var world = Lair(out var boss, out var player, out _);
            player.Position = boss.Home;
            Assert.IsTrue(world.ForceAttack(boss, "swallow"));
            Run(world, 5);
            Assert.Greater(boss.Holes.Count, 0);
            var hole = boss.Holes[0].At;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(20);
            player.Position = hole;
            Assert.IsTrue(world.ForceAttack(boss, "star_scatter"));
            byte seen = BossFloor.Swallowed;
            Run(world, 4, () =>
            {
                byte now = boss.Floor.At(hole);
                if (now != BossFloor.Swallowed) seen = now;
                player.Position = hole;
            });
            Assert.AreEqual(BossFloor.Starry, seen, "a star lies in it");
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(20);
            Run(world, World.FootingSeconds + 0.5f);
            Assert.AreNotEqual(BossFloor.Starry, boss.Floor.At(hole), "and is gone");
        }

        [Test]
        public void EveryAttackIsMarkedAndTheFinishersAreTwo()
        {
            var definition = Bosses.Shipped.Find("void_devourer");
            Assert.IsFalse(definition.Attacks.Any(a => a.Warning == AttackWarning.Hidden));
            CollectionAssert.AreEquivalent(new[] { "star_breath", "world_swallow" }, definition.Attacks.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id));
            foreach (var attack in definition.Attacks)
            {
                var world = Lair(out var boss, out _, out _);
                boss.Phase = 3;
                Assert.IsTrue(world.ForceAttack(boss, attack.Id), attack.Id);
                Run(world, attack.Telegraph * 0.5f);
                Assert.AreEqual(BossState.Telegraph, boss.State, attack.Id);
                Assert.IsTrue(world.Hazards.Any(h => h.Source == boss.Id), $"{attack.Id}: marked");
            }
        }

        [Test]
        public void NoBlowOfItsTakesAFullBarHoweverHardTheWorld()
        {
            foreach (var difficulty in DifficultySheet.Current.Levels)
            {
                var rows = HitTable.Build(Gear.Data, Monsters.Shipped, Bosses.Shipped, difficulty.Damage).Where(r => r.Who == "문 너머의 포식자").ToList();
                Assert.IsNotEmpty(rows);
                foreach (var row in rows) Assert.LessOrEqual(row.Geared, DamageBands.SparedShare + 0.001f, $"{difficulty.Name} {row.What}");
            }
        }

        [Test]
        public void ItsStarsFallOnWhoeverStandsOnAnOuterIsleToo()
        {
            var world = Lair(out var boss, out var player, out _);
            player.Position = Isle(boss, 2);
            boss.Position = Isle(boss, 1);
            Assert.IsTrue(world.ForceAttack(boss, "star_scatter"));
            var hits = Run(world, 3, () => player.Position = Isle(boss, 2), safe: false);
            Assert.GreaterOrEqual(hits.Count(e => e.Type == SimEventType.Hit && e.Target == player.Id), 2);
        }

        // Four before it over the wire: every blow of it, its parts and whoever is inside in one packet a tick, and a
        // swallowed one's own screen carried with it.
        [Test]
        public void ItsFightFitsInAPacketAndASwallowedScreenGoesWithIt()
        {
            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, new HostConfig { StarterGear = new[] { "whale_helm", "whale_mantle", "gate_boots", "whale_ring", "star_rift_eye" } },
                new WorldConfig { EnemyTarget = 0 }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
            var world = host.World;
            var clients = new Dictionary<ulong, WorldClient>();
            int largest = 0;
            void Deliver()
            {
                foreach (var message in host.TakeOutgoing())
                {
                    if (Protocol.TypeOf(message.Data) == MessageType.Snapshot) largest = Math.Max(largest, message.Data.Length);
                    if (clients.TryGetValue(message.Connection, out var client)) client.Receive(message.Data);
                }
            }
            void Tick(Vec2 move = default)
            {
                foreach (var pair in clients)
                    if (pair.Value.Step(move, new Vec2(1, 0), false) is byte[] input) host.Receive(pair.Key, input);
                host.Tick();
                Deliver();
            }
            for (ulong i = 1; i <= 4; i++)
            {
                clients[i] = new WorldClient("key" + i, "플레이어" + i, Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, new[] { "warrior" }, Tiles.Shipped);
                host.Receive(i, clients[i].JoinMessage());
                Deliver();
            }
            var definition = Bosses.Shipped.Find("void_devourer");
            var boss = world.PlaceBoss(definition, world.Players[0].Position + new Vec2(0, 4), 12);
            world.WakeNow(boss);
            for (int i = 0; i < World.Ticks(6); i++) Tick();
            boss.Phase = 3;
            world.ForceAwakening(boss, 9);
            largest = 0;
            bool carried = false;
            var last = boss.Position;
            int still = 0;
            foreach (var attack in definition.Attacks)
            {
                for (int i = 0; i < 4; i++)
                {
                    world.Players[i].Position = boss.Home + new Vec2(i * 0.5f - 1, -4);
                    world.Players[i].Corrections++;
                }
                boss.Position = boss.Home;
                Assert.IsTrue(world.ForceAttack(boss, attack.Id, keepMarks: true), attack.Id);
                for (int i = 0; i < World.Ticks(attack.Telegraph + 1); i++)
                {
                    foreach (var player in world.Players) player.Health = player.Stats.MaxHealth;
                    Tick(world.Players.Any(p => p.SwallowedBy != 0) ? new Vec2(1, 0) : Vec2.Zero);
                    // Set down here, or gone from rim to rim in a blink, with whoever was inside: a screen hears of that next.
                    still = Vec2.Distance(boss.Position, last) > 1 || i == 0 ? 0 : still + 1;
                    last = boss.Position;
                    if (still < World.Ticks(0.3f)) continue;
                    foreach (var client in clients.Values)
                    {
                        if (!client.Swallowed || !(world.FindPlayer(client.PlayerId) is Player inside) || inside.SwallowedBy == 0) continue;
                        // Taken in this very moment: the snapshot that says so is still on its way.
                        if (inside.SwallowTick - world.Tick > World.Ticks(World.SwallowSeconds - 0.4f)) continue;
                        carried = true;
                        Assert.IsTrue(client.Held);
                        Assert.Less(Vec2.Distance(client.Position, boss.Position), 3, $"{attack.Id} {i} {boss.State}: the pull of its own feet does not count");
                    }
                }
            }
            Assert.IsTrue(carried, "someone was swallowed");
            Assert.LessOrEqual(largest, 1200);
        }

        // Its isles lie so wide that from one of them its far side is out of a screen's reach: its fighters are sent it all
        // the same, or its finisher came with no sign, no body and no bar. One who is not in the fight is not.
        [Test]
        public void ItsFightersSeeItAcrossTheWholeVoid()
        {
            var config = new HostConfig();
            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, config, new WorldConfig { EnemyTarget = 0 }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
            var client = new WorldClient("key", "플레이어", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, new[] { "warrior" }, Tiles.Shipped);
            void Deliver()
            {
                foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
            }
            host.Receive(1, client.JoinMessage());
            Deliver();
            var world = host.World;
            var player = world.Players[0];
            var boss = world.PlaceBoss(Bosses.Shipped.Find("void_devourer"), player.Position + new Vec2(0, 4), 20);
            bool Seen()
            {
                player.Health = player.Stats.MaxHealth;
                player.Position = boss.Home + World.IsleOffset(0);
                player.Corrections++;
                boss.Position = boss.Home - World.IsleOffset(0);
                for (int i = 0; i < 4; i++)
                {
                    host.Tick();
                    Deliver();
                }
                Assert.Greater(Vec2.Distance(boss.Position, player.Position), config.ViewRange + boss.Definition.Radius, "out of a screen's reach");
                return client.Others().Any(e => e.Kind == EntityKind.Boss && e.Id == boss.Id);
            }
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.IsFalse(world.FightsNow(boss, player), "asleep, it is sent from as far as anything else");
            world.WakeNow(boss);
            Assert.IsTrue(Seen(), "in the fight");
            player.Position = boss.Home + World.IsleOffset(0) * 3;
            Assert.IsFalse(world.FightsNow(boss, player), "out of its ground");
            player.Position = boss.Home + World.IsleOffset(0);
            Assert.IsTrue(world.FightsNow(boss, player));
            // With no fighter left it goes home at once, so a bystander is asked of the rule itself.
            boss.CountedFor.Clear();
            Assert.IsFalse(world.FightsNow(boss, player), "a bystander");
        }

        [Test]
        public void NobodyWalksOffAnIsle()
        {
            // The void is as a wall to feet.
            var world = Lair(out var boss, out var player, out _);
            player.Position = boss.Home + new Vec2(4, 4);
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(20);
            for (int i = 0; i < 60; i++) world.MovePlayer(player.Id, player.Position + new Vec2(0.1f, 0.1f), new Vec2(1, 0), 3);
            Assert.IsTrue(Stands(world, player.Position));
        }
    }
}
