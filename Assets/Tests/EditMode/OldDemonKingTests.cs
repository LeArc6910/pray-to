using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The old demon king (EB5, Docs/EndgameBosses.md 2.5, World.OldDemonKing.cs): a fighter's own shadow a moment behind
    // them (N14), the child not to be struck (N15), the walk that comes back, the crown and its mirror, the lantern of the
    // dawn, and the hall that falls to a corridor and comes back a mirror.
    public partial class OldDemonKingTests
    {
        const string King = "old_demon_king";

        static Equipment Kit()
        {
            var kit = new Equipment();
            var random = new GameRandom(5, 5);
            foreach (string id in new[] { "throne_crown", "throne_cloak", "dawn_boots", "throne_signet", "unswung_sword" })
            {
                var one = Gear.Data.FindBase(id);
                kit.Equip(new LootGenerator(Gear.Data).RollItem(one, one.Level, Rarity.Common, random));
            }
            return kit;
        }

        static World Lair(out Boss boss, out Player player, out DungeonInstance lair, int players = 1, ulong seed = 7, bool wake = true)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find(King)) });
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
            for (int i = 0; i < players; i++) world.Players[i].Position = boss.Home + new Vec2(i * 3, -4);
            world.WakeNow(boss);
            Run(world, 7);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            foreach (var one in world.Players) one.HolyShield = one.HolyShieldTicks = 0;
            world.TakeEvents();
            return world;
        }

        // His door is in the yard of the hero's hut, where Kyle's path starts too: both stand in every world, and no one is
        // in reach of the two at once.
        [Test]
        public void TheDoorOfHisDreamStandsByTheHerosHut([Values(1ul, 5ul, 8ul, 9ul, 26ul, 38ul, 45ul, 20261126ul)] ulong seed)
        {
            var world = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Staged.Arenas, WorldGenerator.NewWorldVersion, Tiles.Shipped.Terrain);
            var gates = DungeonPocket.LairGates(world, Bosses.Staged, 0);
            // His door goes where Lu does after an ending (EB7), so there is one at each of her spots; a player sees one.
            var none = new Dictionary<int, int>();
            var his = gates.Single(g => g.Lair.Id == King && g.ShownTo(none));
            var hut = world.Places.Single(p => p.Definition.Id == "hero_hut");
            Assert.Less(Vec2.Distance(his.Center, TileMap.Center(hut.X, hut.Y)), 14, "by the hut");
            Assert.Greater(Vec2.Distance(his.Center, gates.Single(g => g.Lair.Id == "hero_kyle").Center), World.GateReach * 2);
            var flow = new FlowField(world.Map);
            flow.Build(new[] { TileMap.Center(hut.X, hut.Y - 1) }, int.MaxValue - 1);
            Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(his.X, his.Y));
            foreach (var boss in Bosses.Staged.Bosses.Where(b => b.HasGate && !b.IsSecond))
            {
                if (boss.Id != King) Assert.AreEqual(1, gates.Count(g => g.Lair == boss), boss.Id);
                Assert.AreEqual(1, gates.Count(g => g.Lair == boss && g.ShownTo(none)), boss.Id);
                for (int ending = 0; ending < 4; ending++)
                {
                    var chose = new Dictionary<int, int> { [53] = ending };
                    Assert.AreEqual(1, gates.Count(g => g.Lair == boss && g.ShownTo(chose)), boss.Id + " after ending " + ending);
                }
            }
        }

        static List<SimEvent> Run(World world, float seconds, Action each = null, bool safe = true)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                if (safe) foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                else foreach (var player in world.Players) player.Health = player.Stats.MaxHealth;
                each?.Invoke();
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static BossAttack Attack(string id) => Bosses.Staged.Find(King).Attacks.Single(a => a.Id == id);

        static bool Stands(World world, Vec2 at) => !world.Map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y));

        // Kept from choosing for itself.
        static void Hold(Boss boss) => boss.StateTicks = World.Ticks(30);

        // What he had begun of himself as he woke, over and gone.
        static void Quiet(World world, Boss boss)
        {
            boss.Score = null;
            boss.State = BossState.Recover;
            Run(world, 3, () => { boss.State = BossState.Recover; Hold(boss); });
        }

        static bool Struck(IEnumerable<SimEvent> events, Player player, Boss by) => events.Any(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == by.Id);

        [Test]
        public void EveryAttackIsMarkedAndTheFinishersAreTwo()
        {
            var king = Bosses.Staged.Find(King);
            Assert.IsFalse(king.Attacks.Any(a => a.Warning == AttackWarning.Hidden));
            CollectionAssert.AreEquivalent(new[] { "mirror_crown", "dawn" }, king.Attacks.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id));
            foreach (var attack in king.Attacks)
            {
                var world = Lair(out var boss, out _, out _);
                boss.Phase = attack.ForPhase(3) != null && !attack.InPhase(1) ? 3 : 1;
                Assert.IsTrue(world.ForceAttack(boss, attack.Id), attack.Id);
                Run(world, attack.Telegraph * 0.5f);
                Assert.IsTrue(world.Hazards.Any(h => h.Source == boss.Id && h.StartTick <= world.Tick), $"{attack.Id}: marked");
                Assert.LessOrEqual(world.Hazards.Count(h => h.Source == boss.Id), new HostConfig().MaxHazardsPerSnapshot, attack.Id);
            }
        }

        [Test]
        public void OnesShadowWalksAMomentBehindAndSwingsWhereOneSwung()
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Phase = 2;
            Hold(boss);
            Assert.IsTrue(world.ForceAttack(boss, "my_shade"));
            // Only the shadow that walks behind: the ones that draw his lines (boss_beats.csv) are another test's.
            boss.Score = null;
            var start = boss.Home + new Vec2(-4, -7);
            int t = 0;
            var walked = new List<Vec2>();
            void Walk()
            {
                player.Position = start + new Vec2(Math.Min(8, t++ * 0.05f), 0);
                walked.Add(player.Position);
            }
            Run(world, Attack("my_shade").Telegraph + 0.2f, Walk);
            Hold(boss);
            var shade = world.Props.Single(p => p.Kind == PropKind.Shade);
            Assert.AreEqual(1, shade.Order, "whose it is");
            Run(world, 2, () => { Walk(); Hold(boss); });
            Assert.AreEqual(0, Vec2.Distance(walked[walked.Count - 1 - World.Ticks(World.ShadeLag)], shade.Position), 0.2f, "a moment behind");

            // A swing: marked where it was made, landing when the shadow comes there.
            player.Facing = new Vec2(0, 1);
            world.SetAttacking(player.Id, true);
            world.Step();
            world.SetAttacking(player.Id, false);
            var at = player.Position;
            Hazard swing = null;
            var events = Run(world, World.ShadeLag + 0.2f, () => { Hold(boss); player.Position = at; swing ??= world.Hazards.FirstOrDefault(h => h.Source == boss.Id && h.Shape == HazardShape.Cone); }, false);
            Assert.IsNotNull(swing, "marked");
            Assert.AreEqual(0, Vec2.Distance(at, swing.Position), 0.3f);
            Assert.AreEqual(Attack("my_shade").Damage * World.LoneShade, swing.Damage, 1, "alone, half");
            Assert.IsTrue(Struck(events, player, boss), "stood where they had swung");

            Run(world, Attack("my_shade").Spread, () => Hold(boss));
            Assert.IsEmpty(world.Props.Where(p => p.Kind == PropKind.Shade), "gone after its time");
        }

        [Test]
        public void BesideOthersOnesShadowSparesOneselfAndCutsThem()
        {
            var world = Lair(out var boss, out var player, out _, 2);
            var other = world.Players[1];
            boss.Phase = 2;
            var here = boss.Home + new Vec2(-3, -6);
            void Stay()
            {
                player.Position = here;
                other.Position = here + new Vec2(0, 1.5f);
            }
            Assert.IsTrue(world.ForceAttack(boss, "my_shade"));
            // Only the shadows' own swings: what he lays over them (boss_beats.csv) strikes anyone.
            boss.Score = null;
            Run(world, Attack("my_shade").Telegraph + 0.2f, Stay);
            Assert.AreEqual(2, world.Props.Count(p => p.Kind == PropKind.Shade), "one for each");
            CollectionAssert.AreEqual(new[] { 1, 2 }, world.Props.Where(p => p.Kind == PropKind.Shade).Select(p => p.Order).OrderBy(o => o));
            Run(world, 1, () => { Hold(boss); Stay(); });
            player.Facing = new Vec2(0, 1);
            world.SetAttacking(player.Id, true);
            world.Step();
            world.SetAttacking(player.Id, false);
            var events = Run(world, World.ShadeLag + 0.2f, () => { Hold(boss); Stay(); }, false);
            Assert.IsFalse(Struck(events, player, boss), "its owner is spared");
            Assert.IsTrue(Struck(events, other, boss), "the friend in front of the swing is not");
        }

        [Test]
        public void StruckAsTheChildItOnlyHeals()
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Phase = 3;
            boss.Health = boss.MaxHealth * 0.4f;
            Assert.IsTrue(world.ForceAttack(boss, "lou_face"));
            float before = boss.Health;
            world.DamageBoss(boss, player.Id, 1000, true);
            Assert.AreEqual(before - 1000, boss.Health, 1, "the first flicker: still the king");
            Run(world, World.LouFlicker + 0.1f);
            Assert.IsTrue(world.LouShown(boss));
            Assert.IsTrue(world.Hazards.Any(h => h.Source == boss.Id && h.Safe), "marked: the view opens the do-not-strike blossom there");
            before = boss.Health;
            world.DamageBoss(boss, player.Id, 1000, true, tags: SkillTag.Melee);
            Assert.AreEqual(before + 1000, boss.Health, 1);
            world.DamageBoss(boss, player.Id, 500, false);
            Assert.AreEqual(before + 1000, boss.Health, 1, "a burn from before does nothing");
            for (int i = 0; i < 50; i++) world.DamageBoss(boss, player.Id, 1000, true, tags: SkillTag.Melee);
            Assert.AreEqual(before + boss.MaxHealth * World.LouHeals, boss.Health, 2, "no more than so much a showing");
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Cue && e.Amount == World.CueLou));
            Run(world, Attack("lou_face").Telegraph - World.LouFlicker);
            Assert.IsFalse(world.LouShown(boss));
            before = boss.Health;
            world.DamageBoss(boss, player.Id, 1000, true, tags: SkillTag.Melee);
            Assert.AreEqual(before - 1000, boss.Health, 1);
        }

        [Test]
        public void TheWalkComesBackStepByStepToWhereOneStands()
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Phase = 3;
            var start = boss.Home + new Vec2(-6, -8);
            int t = 0;
            Run(world, World.StepsSeconds + 1, () => { Hold(boss); player.Position = start + new Vec2(Math.Min(12, t++ * 0.05f), 0); });
            Assert.IsTrue(world.ForceAttack(boss, "past_steps"));
            var steps = world.Hazards.Where(h => h.Source == boss.Id && h.Order > 0).OrderBy(h => h.Order).ToList();
            Assert.GreaterOrEqual(steps.Count, 5);
            Assert.LessOrEqual(steps.Count, Attack("past_steps").Count);
            Assert.AreEqual(0, Vec2.Distance(player.Position, steps.Last().Position), 0.3f, "it ends at their feet");
            for (int i = 1; i < steps.Count; i++)
            {
                Assert.Greater(steps[i].Position.X, steps[i - 1].Position.X, "in the order it was walked");
                Assert.Greater(steps[i].ResolveTick, steps[i - 1].ResolveTick);
            }
            Assert.AreEqual(1, world.Props.Count(p => p.Kind == PropKind.Shade), "a shadow walks it");
            long last = steps.Last().ResolveTick;
            Run(world, Attack("past_steps").Telegraph + 0.2f);
            Assert.Greater(world.Tick + boss.StateTicks, last, "it rests till the last has burned");
        }

        [Test]
        public void ManyWalkersStillFitTheSnapshot()
        {
            var world = Lair(out var boss, out _, out _, 4);
            boss.Phase = 3;
            int t = 0;
            Run(world, 8, () => { Hold(boss); t++; for (int i = 0; i < 4; i++) world.Players[i].Position = boss.Home + new Vec2(-6 + Math.Min(12, t * 0.06f), -8 - i); });
            foreach (string id in new[] { "past_steps", "mirror_crown" })
            {
                Assert.IsTrue(world.ForceAttack(boss, id));
                Assert.LessOrEqual(world.Hazards.Count(h => h.Source == boss.Id), new HostConfig().MaxHazardsPerSnapshot, id);
                Assert.IsTrue(world.Players.All(p => world.Hazards.Any(h => h.Contains(p.Position, 0))), id + ": one for each");
            }
        }

        // His own device (Docs/BossRework.md 4): what he struck comes again, first where it fell, in the corridor across
        // the hall's middle from there, and at the last both.
        [Test]
        public void WhatHeStruckComesAgainWhereItFellOrAcrossTheMiddle([Values(1, 2, 3)] int phase)
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Phase = phase;
            var attack = Attack("black_fire");
            var stand = boss.Home + new Vec2(3, -5);
            var seen = new Dictionary<int, (BossBeat Beat, Vec2 At, long Lands)>();
            Quiet(world, boss);
            Assert.IsTrue(world.ForceAttack(boss, "black_fire"));
            Run(world, 6, () =>
            {
                Hold(boss);
                player.Position = stand;
                foreach (var h in world.Hazards.Where(h => h.Beat != 0)) seen[h.Id] = (attack.BeatAt(h.Beat), h.Position, h.ResolveTick);
            });
            var first = seen.Values.Where(v => v.Beat.Id == "fire").ToList();
            Assert.AreEqual(12, first.Count, "three at a time, four times");
            var again = seen.Values.Where(v => v.Beat.From == BeatFrom.Same).ToList();
            var across = seen.Values.Where(v => v.Beat.From == BeatFrom.Mirror).ToList();
            Assert.AreEqual(phase != 2, again.Count > 0);
            Assert.AreEqual(phase != 1, across.Count > 0);
            foreach (var one in again) Assert.IsTrue(first.Any(f => Vec2.Distance(f.At, one.At) < 0.01f && f.Lands < one.Lands), "after it fell there");
            foreach (var one in across) Assert.IsTrue(first.Any(f => Vec2.Distance(boss.Home * 2 - f.At, one.At) < 0.01f && f.Lands < one.Lands), "after it fell across");
        }

        [Test]
        public void TheCrownStrikesOnceInEachOfItsActsAndComesAcrossTheMiddle()
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Phase = 2;
            Quiet(world, boss);
            var stand = player.Position = boss.Home + new Vec2(3, -5);
            Assert.IsTrue(world.ForceAttack(boss, "mirror_crown"));
            bool across = false;
            var events = Run(world, 12, () =>
            {
                Hold(boss);
                player.Position = stand;
                across |= world.Hazards.Any(h => h.Beat != 0 && Attack("mirror_crown").BeatAt(h.Beat).Id == "over" && Vec2.Distance(h.Position, boss.Home + new Vec2(-3, 5)) < 0.5f);
            }, false);
            Assert.IsTrue(across, "the head's mirror");
            Assert.AreEqual(3, events.Count(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == boss.Id && e.Cause != 0), "the crown, the shadow after one, the walk");
        }

        [Test]
        public void TheDawnSparesOnlyTheLightOfTheLantern()
        {
            Assert.Less(World.NightGap * (World.NightWaves - 1) - World.DodgeSeconds, World.RollGapSeconds + World.DodgeSeconds, "two rolls do not carry one through all of it");
            Assert.Greater(World.NightGap, World.DodgeSeconds, "a roll slips one of its waves, not all");
            for (ulong seed = 1; seed <= 6; seed++)
            {
                foreach (bool lit in new[] { true, false })
                {
                    var world = Lair(out var boss, out var player, out _, seed: seed);
                    boss.Phase = 3;
                    var foot = boss.Home + new Vec2(0, -9);
                    player.Position = foot;
                    Assert.IsTrue(world.ForceAttack(boss, "dawn"));
                    var light = world.Hazards.Single(h => h.Safe && h.Group != 0);
                    Assert.AreEqual(light.Position, world.EyeOfCuts());
                    Assert.IsTrue(Stands(world, light.Position), $"seed {seed}: on the ground");
                    Assert.Greater(Vec2.Distance(light.Position, foot), 2);
                    var dawn = Attack("dawn");
                    var lamps = new List<Vec2> { light.Position };
                    float all = dawn.Telegraph + (dawn.Count - 1) * dawn.Spread + dawn.Count * (World.NightWaves - 1) * World.NightGap;
                    var dark = new HashSet<int>();
                    var events = Run(world, all + 0.3f, () =>
                    {
                        // Lit again elsewhere after each night; the boss stands spent till the last of them.
                        if (world.EyeOfCuts() is Vec2 lamp && Vec2.Distance(lamp, lamps[lamps.Count - 1]) > 0.1f) lamps.Add(lamp);
                        player.Position = lit ? world.EyeOfCuts() ?? lamps[lamps.Count - 1] : foot;
                        foreach (var night in world.Hazards.Where(h => h.Night && h.ResolveTick - world.Tick <= 1 && world.StrikesAt(h, player.Position))) dark.Add(night.Group);
                        Assert.IsTrue(boss.State == BossState.Telegraph || boss.State == BossState.Recover, boss.State.ToString());
                    }, false);
                    Assert.AreEqual(dawn.Count, lamps.Count, $"seed {seed}: a lantern for each night");
                    for (int i = 1; i < lamps.Count; i++)
                    {
                        Assert.IsTrue(Stands(world, lamps[i]), $"seed {seed}: on the ground");
                        Assert.Greater(Vec2.Distance(lamps[i], lamps[i - 1]), dawn.Radius, $"seed {seed}: out of the last one's light");
                        Assert.Less((Vec2.Distance(lamps[i], lamps[i - 1]) - dawn.Radius * 0.7f) / player.Stats.MoveSpeed, dawn.Spread, $"seed {seed}: in time on foot");
                    }
                    Assert.AreEqual(lit ? 0 : dawn.Count, dark.Count, $"seed {seed} lit {lit}: every night, or none");
                    if (!lit) Assert.AreEqual(dawn.Count, events.Count(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == boss.Id && e.Cause != 0), $"seed {seed}: once a night");
                }
            }
        }

        [Test]
        public void TheHallFallsToACorridorAndComesBackAMirror()
        {
            var world = Lair(out var boss, out var player, out var lair);
            Assert.AreEqual(ArenaForm.Dream, boss.Arena.Form);
            var side = boss.Home + new Vec2(9, -3);
            Assert.IsTrue(Stands(world, side));
            Run(world, 0.1f, () => player.Position = side);
            boss.Phase = 2;
            Hold(boss);
            Run(world, World.DreamShake * 0.5f, () => Hold(boss));
            Assert.AreEqual(2, world.Hazards.Count(h => h.Shape == HazardShape.Line && h.Damage == 0), "seen coming");
            Assert.IsTrue(Stands(world, side));
            Run(world, World.DreamShake, () => Hold(boss), false);
            Assert.IsTrue(lair.Has(DungeonFlags.LairPhase2));
            Assert.IsFalse(Stands(world, side));
            Assert.IsTrue(Stands(world, player.Position), "thrown back onto the corridor");
            Assert.IsTrue(Stands(world, boss.Home) && Stands(world, boss.Home + new Vec2(5, 11)) && Stands(world, boss.Home + new Vec2(-5, -11)));

            player.Position = boss.Home + new Vec2(3.5f, -3.5f);
            boss.Phase = 3;
            Run(world, World.DreamShake * 1.5f, () => Hold(boss), false);
            Assert.IsTrue(lair.Has(DungeonFlags.LairPhase3));
            Assert.IsTrue(Stands(world, side), "the mirror lies where the hall fell");
            Assert.IsFalse(Stands(world, boss.Home + new Vec2(3.5f, -3.5f)), "a ring broken out of its middle");
            Assert.IsTrue(Stands(world, player.Position));
            foreach (var way in new[] { new Vec2(5, 0), new Vec2(-5, 0), new Vec2(0, 5), new Vec2(0, -5) }) Assert.IsTrue(Stands(world, boss.Home + way), $"a way over {way}");

            // From anywhere on it to anywhere else on foot.
            var field = new FlowField(world.Map);
            field.Build(new[] { boss.Home }, 60);
            for (int dy = -World.DreamHalf; dy <= World.DreamHalf; dy++)
                for (int dx = -World.DreamHalf; dx <= World.DreamHalf; dx++)
                {
                    var at = boss.Home + new Vec2(dx, dy);
                    if (Stands(world, at) && Vec2.Distance(at, boss.Home) > 1.5f) Assert.Greater(field.DirectionFrom(at).LengthSquared, 0, $"{dx},{dy}");
                }

            // Left alone, it sleeps in a whole hall again.
            player.Position = world.Gates.Last().Center;
            Run(world, 15);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.IsTrue(Stands(world, side) && Stands(world, boss.Home + new Vec2(3.5f, -3.5f)));
        }

        // ---- His own device: what he does is drawn by where one walked (World.OldDemonKing.Trail.cs) ----

        // Round his throne at a walk, one way or the other, for as long as a trail is read; where they were at each tick.
        static List<Vec2> Circle(World world, Boss boss, Player player, float round, int side)
        {
            var walked = new List<Vec2>();
            Run(world, World.StepsSeconds + 1, () =>
            {
                Hold(boss);
                player.Position = boss.Home + Vec2.FromAngle(side * walked.Count * 0.1f / round) * round;
                walked.Add(player.Position);
            });
            return walked;
        }

        static List<Hazard> Laid(World world, Boss boss, HazardShape shape) => world.Hazards.Where(h => h.Source == boss.Id && h.Shape == shape && !h.Safe).OrderBy(h => h.ResolveTick).ToList();

        [Test]
        public void HisLancesRiseFromTheWayOneWalkedAndLeaveWhatOneWentRound()
        {
            var world = Lair(out var boss, out var player, out _);
            const float round = 6;
            var walked = Circle(world, boss, player, round, 1);
            boss.Phase = 1;
            boss.Attack = null;
            Assert.IsTrue(world.ForceAttack(boss, "spear"));
            var lances = new Dictionary<int, Hazard>();
            Run(world, Attack("spear").Telegraph + 0.3f, () =>
            {
                Hold(boss);
                foreach (var one in Laid(world, boss, HazardShape.Line)) lances[one.Id] = one;
            });
            var first = lances.Values.OrderBy(h => h.ResolveTick).ThenBy(h => h.Id).Take(2).ToList();
            foreach (var lance in first)
            {
                // The line it draws, seen from the throne: it touches the ring they walked and stays out of its middle.
                var off = lance.Position - boss.Home;
                float past = Math.Abs(off.X * lance.Direction.Y - off.Y * lance.Direction.X);
                Assert.AreEqual(round, past, 0.6f, "along the walk, so the middle of it is left");
                Assert.IsTrue(walked.Any(at => DistanceToLine(at, lance) < 0.3f), "through a print of theirs");
            }
            Assert.Greater(Vec2.Distance(Foot(first[0], boss.Home), Foot(first[1], boss.Home)), 2, "one print and then the next");
        }

        static Vec2 Foot(Hazard line, Vec2 from) => line.Position + line.Direction * Vec2.Dot(from - line.Position, line.Direction);

        static float DistanceToLine(Vec2 at, Hazard line) => Vec2.Distance(at, Foot(line, at));

        [Test]
        public void HisHandStrikesBesideThePrintsLeftThenRight()
        {
            var world = Lair(out var boss, out var player, out _);
            int t = 0;
            var start = boss.Home + new Vec2(-9, -7);
            Run(world, World.StepsSeconds + 1, () => { Hold(boss); player.Position = start + new Vec2(Math.Min(18, t++ * 0.08f), 0); });
            boss.Phase = 1;
            Assert.IsTrue(world.ForceAttack(boss, "gesture"));
            var feet = new Dictionary<int, Hazard>();
            float y = player.Position.Y;
            Run(world, Attack("gesture").Telegraph + 0.1f, () => { Hold(boss); foreach (var one in Laid(world, boss, HazardShape.Circle)) feet[one.Id] = one; });
            var beside = feet.Values.Where(h => Math.Abs(Math.Abs(h.Position.Y - y) - 2) < 0.4f).OrderBy(h => h.ResolveTick).ToList();
            Assert.GreaterOrEqual(beside.Count, 6);
            long early = beside[0].ResolveTick, late = beside.Last().ResolveTick;
            Assert.Greater(late, early, "one foot and then the other");
            Assert.AreEqual(1, beside.Where(h => h.ResolveTick == early).Select(h => Math.Sign(h.Position.Y - y)).Distinct().Count(), "one side at once");
            Assert.AreNotEqual(Math.Sign(beside[0].Position.Y - y), Math.Sign(beside.Last().Position.Y - y));
        }

        [Test]
        public void WhoStoodStillIsWalkedForByTheirShadow()
        {
            var world = Lair(out var boss, out var player, out _);
            var here = boss.Home + new Vec2(0, -5);
            Run(world, World.StepsSeconds + 1, () => { Hold(boss); player.Position = here; });
            boss.Phase = 1;
            Assert.IsTrue(world.ForceAttack(boss, "echo_tide"));
            Run(world, 0.2f, () => { Hold(boss); player.Position = here; });
            var rings = Laid(world, boss, HazardShape.Ring);
            Assert.AreEqual(3, rings.Count);
            Assert.AreEqual(1, rings.Count(h => Vec2.Distance(h.Position, here) < 0.3f), "one from under them");
            Assert.IsTrue(rings.All(a => rings.All(b => a == b || Vec2.Distance(a.Position, b.Position) > 3)), "and the rest from where a shadow went on");
            Assert.AreEqual(3, world.Props.Count(p => p.Kind == PropKind.Shade), "a shadow stands on each");
        }

        [Test]
        public void AShadowIsSeenToDrawEachLine([Values(1, 3)] int phase)
        {
            var world = Lair(out var boss, out var player, out _);
            Circle(world, boss, player, 6, 1);
            boss.Phase = phase;
            Assert.IsTrue(world.ForceAttack(boss, "spear"));
            var struck = new Dictionary<int, float>();
            Run(world, Attack("spear").Telegraph + 4.5f, () =>
            {
                Hold(boss);
                var shades = world.Props.Where(p => p.Kind == PropKind.Shade).ToList();
                foreach (var lance in Laid(world, boss, HazardShape.Line).Where(h => h.Beat > 0 && h.ResolveTick == world.Tick + 1))
                    struck[lance.Id] = shades.Count == 0 ? 99 : shades.Min(s => DistanceToLine(s.Position, lance));
            });
            Assert.GreaterOrEqual(struck.Count, phase == 3 ? 28 : 22);
            Assert.IsTrue(struck.Values.All(far => far < 0.6f), "a shadow is on the line as it burns: " + string.Join(" ", struck.Values));
        }

        [Test]
        public void HisSpiralTurnsTheWayOneHasBeenCircling([Values(1, -1)] int side)
        {
            var world = Lair(out var boss, out var player, out _);
            Circle(world, boss, player, 6, side);
            boss.Phase = 1;
            Assert.IsTrue(world.ForceAttack(boss, "spiral"));
            Assert.AreEqual(side, boss.Score.Side);
        }

        [Test]
        public void HisShadowStretchesFirstAndThenHeSlides()
        {
            var world = Lair(out var boss, out var player, out _);
            Quiet(world, boss);
            boss.Position = boss.Home;
            var far = boss.Home + new Vec2(0, -11);
            void Called()
            {
                boss.State = BossState.Approach;
                boss.Attack = Attack("gesture");
                boss.TargetId = player.Id;
                Hold(boss);
                player.Position = far;
            }
            // Whatever slide he was in is over.
            boss.GlideUntil = 0;
            Run(world, World.GlideShadow * 0.8f, Called);
            Assert.AreEqual(0, Vec2.Distance(boss.Home, boss.Position), 0.01f, "only his shadow yet");
            Assert.Greater(Vec2.Dot(boss.Facing, new Vec2(0, -1)), 0.95f, "and it lies toward them");
            Run(world, 1.5f, Called);
            Assert.Greater(Vec2.Distance(boss.Home, boss.Position), 3, "then he goes over it");
        }

        [Test]
        public void HeGlidesOverWhatIsGone()
        {
            var world = Lair(out var boss, out var player, out _);
            boss.Phase = 3;
            Run(world, World.DreamShake * 2 + 1, () => Hold(boss));
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(6.8f, -6.8f);
            Run(world, 4, () =>
            {
                boss.State = BossState.Approach;
                boss.Attack = Attack("gesture");
                boss.TargetId = player.Id;
                Hold(boss);
                player.Position = boss.Home + new Vec2(6.8f, -6.8f);
            });
            Assert.Less(Vec2.Distance(boss.Position, player.Position), 4, "straight over the broken ring");
        }

        [Test]
        public void ItsDoorOpensToOneWithTheKeyAndTheScabbardOfTheTale()
        {
            var world = Lair(out var boss, out var player, out _, wake: false);
            var gate = world.Gates.Last();
            var stranger = world.AddPlayer("b", Kit());
            stranger.Position = gate.Center;
            Assert.IsTrue(world.KnowsClue(player, gate.Lair));
            Assert.IsFalse(world.KnowsClue(stranger, gate.Lair));
            StringAssert.Contains("칼집", gate.Lair.Arena.Locked);
            var given = Tales.Shipped.Steps.Take(gate.Lair.Arena.Clue - 1).SelectMany(step => step.Rewards).Where(r => r.Material != null).Select(r => r.Material.Id).ToList();
            CollectionAssert.IsSubsetOf(new[] { "black_castle_key", "hero_scabbard" }, given, "both given by the steps before");
            // Three memories to touch before he sits up.
            Assert.AreEqual(BossState.Dormant, boss.State);
            var memories = world.Props.Where(p => p.Kind == PropKind.Lamp && p.Wakes).ToList();
            Assert.AreEqual(3, memories.Count);
            foreach (var one in memories) Assert.IsTrue(Stands(world, one.Position));
        }

        // The last memory goes in the very tick he wakes. The screen draws others a moment late, so there he still looks
        // asleep then: what tells it that this memory was lit and not only gone is the newest snapshot.
        [Test]
        public void TheLastMemoryGoesAsHeWakesForTheScreenToo()
        {
            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, new HostConfig { MapSize = WorldGenerator.GameSize, MapVersion = WorldGenerator.NewWorldVersion }, new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped);
            var world = host.World;
            var client = new WorldClient("key", "플레이어", Monsters.Shipped, Bosses.Staged, Gear.Data, Classes.Shipped, new[] { "warrior" }, Tiles.Shipped);
            void Deliver()
            {
                foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
            }
            void Tick()
            {
                host.Tick();
                Deliver();
                client.AdvanceRenderClock(World.TickSeconds);
            }
            host.Receive(1, client.JoinMessage());
            Deliver();
            var player = world.Players[0];
            player.JourneyStep = 60;
            player.JourneyTaken = true;
            var gate = world.Gates.First(g => g.Lair?.Id == King && g.ShownTo(new Dictionary<int, int>()));
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 1); i++) Tick();
            var boss = world.Bosses.Single(b => b.Definition.Id == King);
            // From the middle of the hall all three are in view.
            player.Position = boss.Home + new Vec2(0, -3);
            Tick();
            Assert.AreEqual(BossState.Dormant, client.NewestBossState(King));
            Assert.IsNull(client.NewestBossState("hero_kyle"), "not in view");
            Assert.AreEqual(3, client.Props().Count(p => p.Kind == PropKind.Lamp));
            foreach (var memory in world.Props.Where(p => p.Kind == PropKind.Lamp && p.Owner == boss.Id).OrderBy(p => p.Order).ToList())
            {
                player.Position = memory.Position;
                Assert.IsTrue(world.Kindle(player.Id, memory.Id));
                for (int i = 0; i < World.Ticks(3) && !memory.Lit; i++)
                {
                    player.Position = memory.Position;
                    Tick();
                }
                Assert.IsTrue(memory.Lit);
            }
            for (int i = 0; i < World.Ticks(1) && client.Props().Any(p => p.Kind == PropKind.Lamp); i++) Tick();
            Assert.IsFalse(client.Props().Any(p => p.Kind == PropKind.Lamp));
            Assert.AreEqual(BossState.Dormant, client.Others().Single(e => e.Kind == EntityKind.Boss).BossState, "drawn a moment behind");
            Assert.AreEqual(BossState.Enter, client.NewestBossState(King));
            Assert.AreEqual(BossState.Enter, boss.State);
        }
    }
}
