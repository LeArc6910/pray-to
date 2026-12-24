using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The fallen apostle (EB10, Docs/BossRework.md 4.7절, World.FallenApostle.Quills.cs): one lamp burns, feathers stick
    // where they fall and fly back to it, whoever strikes a lamp says where the light is, and the shade of a feather is
    // the only cover under its judgment. That each attack can be lived through is BossBeatsTests'.
    public class FallenApostleTests
    {
        const string Id = "fallen_apostle";

        // Dressed for it: bare, a finisher would be all that is seen.
        static Equipment Kit()
        {
            var kit = Gear.Wearing("nameless_sword");
            var random = new GameRandom(5, 5);
            foreach (string id in new[] { "whale_helm", "whale_mantle", "gate_boots", "whale_ring", "star_rift_eye" })
            {
                var one = Gear.Data.FindBase(id);
                kit.Equip(new LootGenerator(Gear.Data).RollItem(one, one.Level, Rarity.Common, random));
            }
            return kit;
        }

        static World Lair(out Boss boss, out Player player, int players = 1, ulong seed = 7, int awakening = 0)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find(Id)) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", Kit());
            // Its own step of the story is not written yet: whoever has beaten it before knows the way.
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index), "the gate lets them in");
            boss = world.Bosses.Single();
            for (int i = 1; i < players; i++) world.AddPlayer("p" + i, Kit());
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 0.2f); i++) world.Step();
            for (int i = 0; i < players; i++) world.Players[i].Position = boss.Home + new Vec2(i, -4);
            world.WakeNow(boss);
            Run(world, 7);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            if (awakening > 0) world.ForceAwakening(boss, awakening);
            foreach (var one in world.Players) one.HolyShield = one.HolyShieldTicks = 0;
            world.TakeEvents();
            return world;
        }

        // Held unhurt, unless the test asks for the blows.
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

        static BossAttack Attack(string id) => Bosses.Staged.Find(Id).Attacks.Single(a => a.Id == id);

        static List<BossProp> Lamps(World world, Boss boss) => world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Lamp && !p.Wakes).ToList();

        static List<Projectile> Stuck(World world, Boss boss) => world.Projectiles.Where(p => p.Source == boss.Id && p.Stuck).ToList();

        // Lines from the stuck feathers, marked and not yet landed.
        static List<Hazard> Back(World world, Boss boss) => world.Hazards.Where(h => h.Source == boss.Id && h.Draws != 0 && !h.Safe).ToList();

        int _before;

        static bool Struck(IEnumerable<SimEvent> events, Boss boss, Player player) => events.Any(e => e.Type == SimEventType.Hit && e.Source == boss.Id && e.Target == player.Id);

        // Begun from the arena's middle with everyone well off it, unless they are placed already.
        void Force(World world, Boss boss, string id, int phase = 1, bool placed = false)
        {
            if (!placed)
            {
                boss.Position = boss.LastPosition = boss.Home;
                for (int i = 0; i < world.Players.Count; i++) world.Players[i].Position = boss.Home + new Vec2(i, -6);
                Run(world, World.TickSeconds);
            }
            _before = world.Projectiles.Select(p => p.Id).Concat(world.Hazards.Select(h => h.Id)).DefaultIfEmpty(0).Max();
            boss.Phase = phase;
            Assert.IsTrue(world.ForceAttack(boss, id), id);
        }

        // Until something holds, and no longer than an attack lasts.
        static void Until(World world, Func<bool> met, string what, Action each = null)
        {
            for (int i = 0; i < World.Ticks(12) && !met(); i++) Run(world, World.TickSeconds, each);
            Assert.IsTrue(met(), what);
        }

        [Test]
        public void EveryAttackIsMarkedInBeatsAndTheFinishersAreTwo()
        {
            var sheet = Bosses.Staged.Find(Id);
            Assert.IsFalse(sheet.Attacks.Any(a => a.Warning == AttackWarning.Hidden));
            CollectionAssert.AreEquivalent(new[] { "fallen_rain", "nameless_judgment" }, sheet.Attacks.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id));
            foreach (var attack in sheet.Attacks)
            {
                Assert.IsNotEmpty(attack.Beats, attack.Id);
                var world = Lair(out var boss, out _);
                Force(world, boss, attack.Id, attack.InPhase(1) ? 1 : 3);
                Run(world, attack.Telegraph * 0.5f);
                Assert.IsTrue(world.Hazards.Any(h => h.Source == boss.Id), $"{attack.Id}: marked");
            }
        }

        [Test]
        public void OneLampBurnsAndTheLightGoesRoundWithItsAttacks()
        {
            var world = Lair(out var boss, out _);
            Assert.AreEqual(6, Lamps(world, boss).Count);
            foreach (string id in new[] { "feather_fan", "feather_ring", "lamp_descend" })
            {
                var before = world.BurningLamp(boss);
                Force(world, boss, id);
                Assert.AreNotSame(before, world.BurningLamp(boss), id);
                Run(world, 1, () => Assert.AreEqual(1, Lamps(world, boss).Count(l => l.Lit)));
            }
        }

        [Test]
        public void TheFeathersStickHarmlessAndFlyBackToTheLampThatBurns()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, "feather_fan");
            Until(world, () => Stuck(world, boss).Count > 0, "they stick");
            var stuck = Stuck(world, boss);
            Assert.AreEqual(5, stuck.Count);
            Assert.IsTrue(stuck.All(q => q.Damage == 0));
            Until(world, () => Back(world, boss).Count > 0, "their lines are marked");
            var lines = Back(world, boss);
            Assert.AreEqual(World.MostQuills, lines.Count, "with those of the second fan and the one between");
            stuck = Stuck(world, boss);
            var lamp = world.BurningLamp(boss).Position;
            foreach (var line in lines)
            {
                Assert.IsTrue(stuck.Any(q => Vec2.Distance(q.Position, line.Position) < 0.1f), "from a feather");
                Assert.IsTrue(line.Contains(lamp, 0.1f), "to the lamp");
            }
            long lands = lines[0].ResolveTick;
            Until(world, () => world.Tick > lands, "they land");
            Assert.IsFalse(Stuck(world, boss).Any(q => stuck.Contains(q)), "and have flown");
        }

        [Test]
        public void WhoeverStrikesALampSaysWhereTheFeathersFly()
        {
            var world = Lair(out var boss, out _);
            Force(world, boss, "feather_fan");
            Until(world, () => Stuck(world, boss).Count > 0, "they stick");
            var dark = Lamps(world, boss).First(l => !l.Lit);
            world.ForceStrike(dark, 1);
            Assert.AreSame(dark, world.BurningLamp(boss));
            Assert.IsTrue(world.Props.Contains(dark), "a lamp does not break");
            // Again at once: nothing. A moment later the burning one sends the light on.
            world.ForceStrike(dark, 1);
            Assert.AreSame(dark, world.BurningLamp(boss));
            Until(world, () => Back(world, boss).Count > 0, "their lines are marked");
            Assert.IsTrue(Back(world, boss).All(h => h.Contains(dark.Position, 0.1f)), "to the lamp that was struck");
            Run(world, World.LampRest);
            world.ForceStrike(dark, 1);
            Assert.AreNotSame(dark, world.BurningLamp(boss));
            // And the light stays where it was brought though a new attack begins.
            var held = world.BurningLamp(boss);
            Force(world, boss, "feather_ring");
            Assert.AreSame(held, world.BurningLamp(boss));
        }

        [Test]
        public void PuttingOutALampMovesTheLightAsTheFeathersFall()
        {
            var world = Lair(out var boss, out _);
            Force(world, boss, "snuff_lamp", 3);
            var first = world.BurningLamp(boss);
            var seen = new List<BossProp> { first };
            Run(world, 3, () => { if (world.BurningLamp(boss) != seen.Last()) seen.Add(world.BurningLamp(boss)); });
            Assert.AreEqual(3, seen.Count, "and before each sheet of light but the first");
            var lamps = Lamps(world, boss);
            for (int i = 1; i < seen.Count; i++)
                Assert.AreEqual(2, Math.Min((lamps.IndexOf(seen[i]) - lamps.IndexOf(seen[i - 1]) + 6) % 6, (lamps.IndexOf(seen[i - 1]) - lamps.IndexOf(seen[i]) + 6) % 6), "two lamps on");
        }

        [Test]
        public void AWhiteFeatherTouchedStillsItsNeighbours()
        {
            foreach (var (awakening, whites) in new[] { (0, 2), (World.LoneWhiteAwakening, 1) })
            {
                var world = Lair(out var boss, out var player, awakening: awakening);
                Force(world, boss, "feather_ring");
                Until(world, () => Stuck(world, boss).Count > 0, "they stick");
                var white = Stuck(world, boss).Where(q => q.Look == ShotLook.WhiteQuill).ToList();
                Assert.AreEqual(whites, white.Count, $"awakening {awakening}");
                Until(world, () => Back(world, boss).Count > 0, "their lines are marked");
                int lines = Back(world, boss).Count, stuck = Stuck(world, boss).Count;
                player.Position = white[0].Position;
                var events = Run(world, World.TickSeconds * 2, () => player.Position = white[0].Position);
                Assert.IsTrue(events.Any(e => e.Type == SimEventType.Cue && e.Source == boss.Id && e.Amount == World.CueStill));
                Assert.AreEqual(stuck - 3, Stuck(world, boss).Count);
                Assert.AreEqual(lines - 3, Back(world, boss).Count, "and their lines are gone");
            }
        }

        [Test]
        public void ItCutsItsWayFromFeatherToFeather()
        {
            var world = Lair(out var boss, out _);
            Force(world, boss, "chase_dash");
            var stuck = new List<Vec2>();
            var met = new List<Vec2>();
            var ids = new HashSet<int>();
            Run(world, 3.4f, () =>
            {
                foreach (var q in Stuck(world, boss)) if (!stuck.Any(s => Vec2.Distance(s, q.Position) < 0.1f)) stuck.Add(q.Position);
                foreach (var cut in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line && Math.Abs(h.Width - 3.3f) < 0.01f && h.Id > _before && ids.Add(h.Id)))
                    met.Add(cut.Position + cut.Direction * cut.Size);
            });
            Assert.AreEqual(2, met.Count, "twice: it is no runner");
            Assert.Greater(Vec2.Distance(boss.Position, boss.Home), 1, "and it is where the last one took it");
            Assert.GreaterOrEqual(stuck.Count, 4);
        }

        [Test]
        public void AFourthCutFromTheThirdAwakening()
        {
            foreach (var (awakening, cuts) in new[] { (0, 2), (World.FourthCutAwakening, 3) })
            {
                var world = Lair(out var boss, out _, awakening: awakening);
                Force(world, boss, "triple_slash");
                var seen = new HashSet<int>();
                Run(world, 3.8f, () => { foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Cone && h.LampReach == 0 && h.Id > _before)) seen.Add(h.Id); });
                Assert.AreEqual(cuts, seen.Count, $"awakening {awakening}");
            }
        }

        // Its three cuts are not a wedge before it and then one behind (Docs/BossRework.md 7.6): what the wing has cut
        // stands full of feathers, and those come back across.
        [Test]
        public void WhereItsWingHasCutFeathersStickAndComeBack()
        {
            var world = Lair(out var boss, out _);
            Force(world, boss, "triple_slash");
            int stuck = 0;
            var back = new HashSet<int>();
            Run(world, 3.4f, () =>
            {
                stuck = Math.Max(stuck, Stuck(world, boss).Count);
                foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line && !h.Safe && h.Id > _before)) back.Add(h.Id);
            });
            Assert.GreaterOrEqual(stuck, 5, "along the cut");
            Assert.GreaterOrEqual(back.Count, 6, "of both cuts");
        }

        [Test]
        public void InCompanyItFlitsToWhoeverIsFarthest()
        {
            var world = Lair(out var boss, out var near, players: 2);
            var far = world.Players[1];
            near.Position = boss.Position + new Vec2(0, -1.5f);
            far.Position = boss.Home + new Vec2(0, 8);
            Force(world, boss, "triple_slash", placed: true);
            var events = Run(world, 2.6f, () => far.Position = boss.Home + new Vec2(0, 8));
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Cue && e.Source == boss.Id && e.Amount == World.CueHop));
            Assert.Less(Vec2.Distance(boss.Position, far.Position), 3, "beside them");
        }

        [Test]
        public void ItComesDownOnLampAfterLampAndFromTheNinthAwakeningFeathersFollow()
        {
            float lands = Attack("lamp_descend").Beats.First(b => b.Id == "land1").Size;
            foreach (var (awakening, follow) in new[] { (0, false), (World.PlumeAwakening, true) })
            {
                var world = Lair(out var boss, out _, awakening: awakening);
                Force(world, boss, "lamp_descend");
                var lamps = Lamps(world, boss);
                var under = new HashSet<int>();
                bool plume = false;
                Run(world, 4, () =>
                {
                    foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Id > _before))
                    {
                        if (h.Shape == HazardShape.Circle && Math.Abs(h.Size - lands) < 0.01f) under.Add(lamps.OrderBy(l => Vec2.Distance(l.Position, h.Position)).First().Id);
                        plume |= h.Shape == HazardShape.Ring && h.Size > 15;
                    }
                });
                Assert.AreEqual(3, under.Count, "three different lamps");
                Assert.AreEqual(follow, plume, $"awakening {awakening}");
            }
        }

        [Test]
        public void ItsFoldedWingsPinAFeatherForEachBlowFromTheFront()
        {
            foreach (string way in new[] { "front", "back", "none" })
            {
                var world = Lair(out var boss, out var player);
                player.Position = boss.Position + new Vec2(0, -(boss.Definition.Radius + 0.9f));
                Force(world, boss, "wing_guard", placed: true);
                Run(world, World.GuardRaise + 0.1f);
                Assert.IsTrue(World.Guarding(boss));
                float side = way == "back" ? -1 : 1, health = boss.Health;
                int own = 0;
                bool opened = false;
                var events = Run(world, Attack("wing_guard").Telegraph + 1, () =>
                {
                    player.Position = boss.Position + boss.Facing * (side * (boss.Definition.Radius + 0.9f));
                    player.Facing = boss.Facing * -side;
                    player.Attacking = way != "none" && World.Guarding(boss);
                    own = Math.Max(own, Stuck(world, boss).Count(q => Vec2.Distance(q.Position, boss.Position) < 5.4f));
                    opened |= boss.State == BossState.Recover;
                });
                Assert.AreEqual(way == "front", events.Any(e => e.Type == SimEventType.Cue && e.Source == boss.Id && e.Amount == World.CueParry), way);
                Assert.AreEqual(way == "front", own > 0, $"{way}: {own} beside it");
                Assert.AreEqual(way == "back", boss.Health < health, way);
                Assert.IsTrue(opened, way);
            }
        }

        [Test]
        public void ItCrossesTheCourtFromLampToLampSheddingFeathersBesideItsWay()
        {
            var world = Lair(out var boss, out _);
            Force(world, boss, "wing_charge", 2);
            var lamps = Lamps(world, boss);
            var ways = new List<Hazard>();
            int shed = 0;
            Run(world, 1.5f, () =>
            {
                foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line && !h.Safe && h.Id > _before && !ways.Contains(h)).ToList())
                {
                    Assert.GreaterOrEqual(lamps.Count(l => h.Contains(l.Position, 0.6f)), 2, "a line joins two lamps");
                    ways.Add(h);
                }
                shed = Math.Max(shed, Stuck(world, boss).Count);
            });
            Assert.AreEqual(2, ways.Count, "once across and once on");
            Assert.AreEqual(6, shed);
            foreach (var quill in Stuck(world, boss)) Assert.IsTrue(ways.Any(w => !w.Contains(quill.Position, 0)), "beside a way, not in it");
        }

        // The light of the lamp that burns (glare): a sheet of it, stopped by feathers. Behind one it does not reach.
        [Test]
        public void ASheetOfLightIsStoppedByAFeather()
        {
            foreach (string attack in new[] { "feather_fan", "feather_ring", "lamp_descend", "wing_charge" })
            {
                var world = Lair(out var boss, out _, players: 2);
                Player covered = world.Players[0], bare = world.Players[1];
                Force(world, boss, attack, 2);
                Hazard light = null;
                Vec2 shade = default, open = default;
                var hits = Run(world, 3.4f, () =>
                {
                    if (light == null && world.Hazards.FirstOrDefault(h => h.Source == boss.Id && h.LampReach > 0) is Hazard found)
                    {
                        light = found;
                        Assert.Less(Vec2.Distance(light.Position, world.BurningLamp(boss).Position), 0.1f, $"{attack}: from the lamp that burns");
                        var green = world.Hazards.Where(h => h.Safe && h.ResolveTick == light.ResolveTick).OrderBy(h => Vec2.Distance(h.Position, light.Position)).ToList();
                        Assert.IsNotEmpty(green, $"{attack}: the shades are shown");
                        shade = green[0].Position + green[0].Direction * (green[0].Size / 2);
                        open = green[0].Position - green[0].Direction * 2;
                    }
                    if (light == null) return;
                    (covered.Position, bare.Position) = (shade, open);
                    if (world.Tick < light.ResolveTick) Assert.IsTrue(world.LampSpares(light, shade) && !world.LampSpares(light, open), attack);
                }, false);
                Assert.IsNotNull(light, attack);
                Assert.IsTrue(Struck(hits, boss, bare), attack);
            }
        }

        // The light goes round between one sheet and the next, and where it was dark it is light.
        [Test]
        public void EachSheetOfLightComesFromAnotherLamp()
        {
            var world = Lair(out var boss, out _);
            Force(world, boss, "snuff_lamp", 3);
            var from = new List<Vec2>();
            var ids = new HashSet<int>();
            Run(world, 4, () => { foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.LampReach > 0 && ids.Add(h.Id))) from.Add(h.LightAt); });
            Assert.AreEqual(3, from.Count);
            for (int i = 1; i < from.Count; i++) Assert.Greater(Vec2.Distance(from[i], from[i - 1]), 5);
        }

        // A white feather's touch takes the shades of those that fall still with it: a feather that is gone hides no one.
        [Test]
        public void AFeatherThatIsGoneThrowsNoShade()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, "feather_ring");
            Until(world, () => world.Hazards.Any(h => h.LampReach > 0), "the light");
            int shades = world.Hazards.Count(h => h.Safe);
            var white = Stuck(world, boss).First(q => q.Look == ShotLook.WhiteQuill && world.Hazards.Any(h => h.Safe && h.Draws == q.Id));
            Run(world, World.TickSeconds * 2, () => player.Position = white.Position);
            Assert.Less(world.Hazards.Count(h => h.Safe), shades);
            foreach (var shade in world.Hazards.Where(h => h.Safe)) Assert.IsTrue(Stuck(world, boss).Any(q => q.Id == shade.Draws));
        }

        // The wings let down from the sky open feather after feather from its shoulders over the edge of the court.
        [Test]
        public void ItsWingsOpenFeatherByFeatherFromItsShoulders()
        {
            var world = Lair(out var boss, out _);
            Force(world, boss, "fallen_rain", 2);
            var feathers = new List<(Vec2 Root, float Way, long Lands)>();
            var ids = new HashSet<int>();
            Run(world, 2.6f, () =>
            {
                foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line && !h.Safe && h.Id > _before && ids.Add(h.Id)))
                    feathers.Add((h.Position, h.Direction.Angle, h.ResolveTick));
            });
            Assert.AreEqual(17, feathers.Count);
            foreach (var feather in feathers) Assert.Less(Vec2.Distance(feather.Root, feathers[0].Root), 0.05f, "from one place");
            Assert.Greater(Vec2.Distance(feathers[0].Root, boss.Home), 8, "over the edge");
            Assert.Greater(feathers.Select(f => f.Lands).Distinct().Count(), 6, "one after another");
            Assert.AreEqual(17, feathers.Select(f => MathF.Round(f.Way, 2)).Distinct().Count(), "none twice");
        }

        [Test]
        public void TheShadeOfAFeatherIsTheOnlyCoverUnderTheJudgment()
        {
            var world = Lair(out var boss, out _, players: 2);
            Player covered = world.Players[0], bare = world.Players[1];
            Force(world, boss, "nameless_judgment", 3);
            int judged = 0;
            var ids = new HashSet<int>();
            var hits = Run(world, 7, () =>
            {
                var sky = world.Hazards.Where(h => h.Source == boss.Id && h.LampReach > 0).OrderBy(h => h.ResolveTick).FirstOrDefault();
                bare.Position = boss.Home + new Vec2(0, 1);
                if (sky == null) { covered.Position = boss.Home; return; }
                if (ids.Add(sky.Id)) judged++;
                Assert.IsTrue(world.Hazards.Any(h => h.Safe && h.ResolveTick == sky.ResolveTick), "the shade is shown");
                if (world.HavenFor(covered) is Vec2 haven) covered.Position = haven;
                Assert.IsTrue(world.LampSpares(sky, covered.Position), "and spares");
                Assert.IsFalse(world.LampSpares(sky, bare.Position), "nowhere else");
            }, false);
            Assert.AreEqual(4, judged);
            // A finisher strikes once: whoever it has struck is left alone by the rest.
            Assert.AreEqual(1, hits.Count(e => e.Type == SimEventType.Hit && e.Source == boss.Id && e.Target == bare.Id));
            Assert.IsFalse(Struck(hits, boss, covered));
        }

        // The light goes round between judgments: the shade turns, and it can be walked to.
        [Test]
        public void TheShadeTurnsAndCanBeWalkedTo()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var world = Lair(out var boss, out var player, seed: seed);
                Force(world, boss, "nameless_judgment", 3);
                // Inside the ring its feathers fall in.
                player.Position = boss.Home + new Vec2(0, -1.5f);
                float pace = PlayerStats.BaseMoveSpeed * World.TickSeconds;
                bool judged = false;
                var hits = Run(world, 7, () =>
                {
                    judged |= world.Hazards.Any(h => h.LampReach > 0);
                    if (!(world.HavenFor(player) is Vec2 haven)) return;
                    var way = haven - player.Position;
                    player.Position += way.Length <= pace ? way : way.Normalized * pace;
                }, false);
                Assert.IsTrue(judged);
                Assert.IsFalse(Struck(hits, boss, player), $"seed {seed}");
            }
        }

        [Test]
        public void ItsFeathersFitOnTheWireHoweverManyFightIt()
        {
            var world = Lair(out var boss, out _, players: 4);
            foreach (var attack in Bosses.Staged.Find(Id).Attacks)
            {
                Force(world, boss, attack.Id, attack.InPhase(1) ? 1 : 3);
                Run(world, 5, () => Assert.LessOrEqual(Stuck(world, boss).Count, World.MostQuills, attack.Id));
            }
        }

        [Test]
        public void ItsLairIsShutUntilItsPartOfTheStoryIsHeard()
        {
            var map = new TileMap(320, 40, TileType.Floor);
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find(Id)) });
            var player = world.AddPlayer("a", null);
            player.JourneyStep = 53;
            player.Position = world.Gates.Last().Center;
            Assert.IsFalse(world.EnterDungeon(player.Id, world.Gates.Last().Index));
        }

        // The screen tells one boss's cue from another's by its number alone: the light once had the twins' brand's.
        [Test]
        public void NoTwoCuesShareANumber()
        {
            var cues = typeof(World).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(int) && f.Name.StartsWith("Cue", System.StringComparison.Ordinal)).ToList();
            Assert.Greater(cues.Count, 10);
            foreach (var same in cues.GroupBy(f => (int)f.GetRawConstantValue()))
                Assert.AreEqual(1, same.Count(), $"{same.Key}: {string.Join(", ", same.Select(f => f.Name))}");
        }

        [Test]
        public void ItLeavesItsFeathersAndItsSet()
        {
            Assert.IsNotNull(Gear.Data.FindMaterial("apostle_feather"));
            foreach (string id in new[] { "apostle_mantle", "apostle_boots", "apostle_ring", "apostle_charm", "nameless_sword" }) Assert.IsNotNull(Gear.Data.FindBase(id), id);
        }

        // The door to his courtyard stands in the forgotten temple and is walked to, on every new world: made as the host
        // makes it, with the bosses' arenas (so the lairs' own doors stand near by too).
        [Test]
        public void HisDoorStandsInTheTemple([Values(1ul, 5ul, 8ul, 9ul, 11ul, 20261126ul)] ulong seed)
        {
            var world = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Staged.Arenas, WorldGenerator.NewWorldVersion, Tiles.Shipped.Terrain);
            var gates = DungeonPocket.LairGates(world, Bosses.Staged, 0).Where(g => g.Lair.Id == "fallen_apostle").ToList();
            Assert.AreEqual(1, gates.Count, $"seed {seed}: one door");
            var temple = world.Places.Single(p => p.Definition.Id == "old_temple");
            Assert.Less(Vec2.Distance(gates[0].Center, TileMap.Center(temple.X, temple.Y)), 14, "in the temple");
            var flow = new FlowField(world.Map);
            flow.Build(new[] { TileMap.Center(temple.X, temple.Y - 1) }, int.MaxValue - 1);
            Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(gates[0].X, gates[0].Y), "walked to");
        }
    }
}
