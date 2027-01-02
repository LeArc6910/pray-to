using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The dragon of the red star (EB8, Docs/RedDragon.md, World.RedDragon.cs): won part by part. A blow meets the part
    // nearest to it, three broken take it to its second phase and six to its last, what is broken fights the worse, and
    // the light it draws is cut away or bursts. That each attack can be lived through is BossBeatsTests'.
    public class RedDragonTests
    {
        const string Id = "red_dragon";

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
            for (int x = 0; x < map.Width; x++) map[x, 0] = map[x, map.Height - 1] = TileType.Wall;
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find(Id)) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", Kit());
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index), "the gate lets them in");
            boss = world.Bosses.Single();
            for (int i = 1; i < players; i++) world.AddPlayer("p" + i, Kit());
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 0.2f); i++) world.Step();
            for (int i = 0; i < players; i++) world.Players[i].Position = boss.Home + new Vec2(i, -11);
            world.WakeNow(boss);
            Run(world, 7);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            if (awakening > 0) world.ForceAwakening(boss, awakening);
            world.TakeEvents();
            return world;
        }

        static List<SimEvent> Run(World world, float seconds, Action each = null)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                world.Step();
                each?.Invoke();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static World.DragonBody Body(Boss boss) => (World.DragonBody)boss.Device;

        static List<BossProp> Limbs(World world, Boss boss) => world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Limb).OrderBy(p => p.Order).ToList();

        static BossProp Limb(World world, Boss boss, World.DragonPart part) => Limbs(world, boss)[(int)part];

        // One blow at that part, of a share of the whole of it.
        static void Cut(World world, Boss boss, Player by, World.DragonPart part, float share)
        {
            boss.Meet(Limb(world, boss, part).Position);
            float before = Body(boss).LeftOf(part);
            // What its armour lets through is found by a small blow first.
            float health = boss.Health;
            world.Hurt(boss, by, 4000);
            float each = before - Body(boss).LeftOf(part);
            Assert.Greater(each, 0, $"{part}: met");
            for (int i = 0; i < 400 && before - Body(boss).LeftOf(part) < share - 1e-3f && !boss.IsDead; i++)
            {
                boss.Meet(Limb(world, boss, part).Position);
                world.Hurt(boss, by, 4000);
            }
            Assert.LessOrEqual(boss.Health, health);
        }

        static void Break(World world, Boss boss, Player by, params World.DragonPart[] parts)
        {
            foreach (var part in parts)
            {
                Cut(world, boss, by, part, 1);
                Assert.IsTrue(Body(boss).Broken(part), $"{part} breaks");
                Run(world, 0.1f);
            }
        }

        // What was on the ground before it, whose beats are told by the same numbers.
        static HashSet<int> Force(World world, Boss boss, string id, int phase = 1)
        {
            boss.Position = boss.LastPosition = boss.Home;
            Run(world, World.TickSeconds);
            boss.Phase = phase;
            var old = new HashSet<int>(world.Hazards.Select(h => h.Id));
            Assert.IsTrue(world.ForceAttack(boss, id), id);
            return old;
        }

        static readonly World.DragonPart[] Three = { World.DragonPart.Tail, World.DragonPart.Rump, World.DragonPart.LeftClaw };
        static readonly World.DragonPart[] More = { World.DragonPart.LeftWing, World.DragonPart.Back, World.DragonPart.RightClaw };

        [Test]
        public void EveryAttackIsMarkedAndTheFinishersAreTwo()
        {
            var sheet = Bosses.Staged.Find(Id);
            Assert.IsFalse(sheet.Attacks.Any(a => a.Warning == AttackWarning.Hidden));
            CollectionAssert.AreEquivalent(new[] { "star_rain", "red_nova" }, sheet.Attacks.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id));
            foreach (var attack in sheet.Attacks)
            {
                var world = Lair(out var boss, out _);
                Force(world, boss, attack.Id, attack.InPhase(1) ? 1 : 3);
                Run(world, attack.Telegraph * 0.5f);
                Assert.IsTrue(world.Hazards.Any(h => h.Source == boss.Id), $"{attack.Id}: marked");
            }
        }

        [Test]
        public void ItIsTenPartsAndABlowMeetsTheNearest()
        {
            var world = Lair(out var boss, out var player);
            var limbs = Limbs(world, boss);
            CollectionAssert.AreEqual(Enumerable.Range(0, World.DragonParts), limbs.Select(l => l.Order));
            foreach (var part in new[] { World.DragonPart.Tail, World.DragonPart.LeftClaw, World.DragonPart.RightWing })
            {
                var left = limbs.Select((_, i) => Body(boss).LeftOf((World.DragonPart)i)).ToArray();
                boss.Meet(limbs[(int)part].Position);
                world.Hurt(boss, player, 3000);
                for (int i = 0; i < World.DragonParts; i++)
                    if (i == (int)part) Assert.Less(Body(boss).LeftOf(part), left[i], $"{part}");
                    else Assert.AreEqual(left[i], Body(boss).LeftOf((World.DragonPart)i), $"{(World.DragonPart)i} beside {part}");
            }
            // Its middle is out of a sword's reach there, and the tail is not.
            var tail = limbs[(int)World.DragonPart.Tail].Position;
            var stand = tail + (tail - boss.Position).Normalized * 1.8f;
            Assert.Greater(Vec2.Distance(stand, boss.Position), 5);
            Assert.Less(Vec2.Distance(stand, boss.Meet(stand)) - boss.Definition.Radius, 1.2f);
        }

        [Test]
        public void ThreeBrokenAreItsSecondPhaseAndSixItsLastAndThenTheChestEndsIt()
        {
            var world = Lair(out var boss, out var player);
            Break(world, boss, player, Three[0], Three[1]);
            Assert.AreEqual(1, boss.Phase);
            Break(world, boss, player, Three[2]);
            Run(world, 0.2f);
            Assert.AreEqual(2, boss.Phase);
            Assert.AreEqual(0.61f, boss.Health / (float)boss.MaxHealth, 0.01f);
            Run(world, 4);
            Break(world, boss, player, More);
            Run(world, 0.2f);
            Assert.AreEqual(3, boss.Phase);
            Assert.AreEqual(0.22f, boss.Health / (float)boss.MaxHealth, 0.01f);
            Run(world, 5);
            // Whatever is struck now, it is the chest that wears down.
            for (int i = 0; i < 3000 && !boss.IsDead; i++) world.Hurt(boss, player, 4000);
            Assert.IsTrue(boss.IsDead);
            Assert.IsTrue(Body(boss).Broken(World.DragonPart.Chest));
        }

        [Test]
        public void APlaytestBreaksThePartItNames()
        {
            var world = Lair(out var boss, out _);
            foreach (int part in new[] { 1, 3, 5 }) world.ForcePart(boss, part);
            Run(world, 0.2f);
            Assert.AreEqual(2, boss.Phase);
            foreach (int part in new[] { 6, 7, 8, 9 }) world.ForcePart(boss, part);
            Run(world, 0.2f);
            Assert.AreEqual(3, boss.Phase);
            foreach (int part in new[] { 1, 3, 5, 6, 7, 8 }) Assert.IsTrue(Body(boss).Broken((World.DragonPart)part), $"{part}");
            Assert.IsFalse(boss.IsDead);
        }

        [Test]
        public void APartBrokenMakesItReelAndDropsAScale()
        {
            var world = Lair(out var boss, out var player);
            Run(world, 0.2f);
            int before = world.GroundLoot.Count;
            Cut(world, boss, player, World.DragonPart.RightWing, 1);
            Assert.AreEqual(BossState.Stun, boss.State);
            Assert.Greater(world.GroundLoot.Count, before);
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Impact && e.Source == boss.Id));
            Run(world, 0.1f);
            Assert.IsTrue(Limb(world, boss, World.DragonPart.RightWing).Broken);
        }

        [Test]
        public void WhatIsBrokenFightsTheWorse()
        {
            float Size(World.DragonPart? broken, string attack, string beat)
            {
                var world = Lair(out var boss, out var player);
                if (broken is World.DragonPart part) { Break(world, boss, player, part); Run(world, 4); }
                var old = Force(world, boss, attack, 1);
                float size = 0;
                Run(world, 2.5f, () =>
                {
                    foreach (var h in world.Hazards.Where(h => !old.Contains(h.Id) && h.Source == boss.Id && h.Beat != 0 && boss.Attack?.BeatAt(h.Beat)?.Id == beat)) size = Math.Max(size, h.Size);
                });
                return size;
            }
            Assert.AreEqual(0.6f, Size(World.DragonPart.Head, "dragon_breath", "neck") / Size(null, "dragon_breath", "neck"), 0.01f);
            Assert.AreEqual(0.6f, Size(World.DragonPart.Tail, "dragon_tail", "lash") / Size(null, "dragon_tail", "lash"), 0.01f);
            Assert.AreEqual(0.75f, Size(World.DragonPart.LeftClaw, "dragon_claw", "left_paw") / Size(null, "dragon_claw", "left_paw"), 0.01f);
            Assert.AreEqual(0, Size(World.DragonPart.LeftClaw, "dragon_claw", "left_crack"), "nothing cracks from it");
            var lame = Lair(out var dragon, out var by);
            Break(lame, dragon, by, World.DragonPart.LeftWing);
            Assert.IsTrue(Body(dragon).Can(Bosses.Staged.Find(Id).Attacks.Single(a => a.Id == "dragon_dive")), "on one wing it still flies");
            Run(lame, 4);
            Break(lame, dragon, by, World.DragonPart.RightWing);
            Assert.IsFalse(Body(dragon).Can(Bosses.Staged.Find(Id).Attacks.Single(a => a.Id == "dragon_dive")), "on none it does not");
        }

        [Test]
        public void TheLightItDrawsIsCutAwayOrBursts()
        {
            foreach (bool cut in new[] { true, false })
            {
                var world = Lair(out var boss, out var player);
                Force(world, boss, "star_draw");
                Run(world, 0.1f);
                var lit = Limbs(world, boss).Single(l => l.Lit);
                Assert.IsFalse(Body(boss).Can(Bosses.Staged.Find(Id).Attacks.Single(a => a.Id == "star_draw")), "one at a time");
                if (cut)
                {
                    Cut(world, boss, player, (World.DragonPart)lit.Order, 0.24f);
                    Run(world, 0.1f);
                    Assert.IsFalse(Limbs(world, boss).Any(l => l.Lit), "cut away");
                    continue;
                }
                bool burst = false;
                Run(world, 21, () => burst |= world.Hazards.Any(h => h.Source == boss.Id && h.Beat == 0 && h.Shape == HazardShape.Circle && Math.Abs(h.Size - 6) < 0.01f));
                Assert.IsTrue(burst, "marked, and bursts");
            }
        }

        [Test]
        public void InTheAirNothingReachesItAndItComesDownWhereTheMarkIs()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, "dragon_dive", 2);
            var mark = world.Hazards.First(h => h.Source == boss.Id && h.Shape == HazardShape.Circle).Position;
            Run(world, 0.7f);
            Assert.IsTrue(Limbs(world, boss).All(l => l.Flying));
            float health = boss.Health;
            world.Hurt(boss, player, 4000);
            Assert.AreEqual(health, boss.Health);
            Run(world, 0.7f);
            Assert.Less(Vec2.Distance(mark, boss.Position), 0.2f);
            Assert.IsFalse(Limbs(world, boss).Any(l => l.Flying));
        }

        [Test]
        public void NobodyStandsInItsTrunk()
        {
            var world = Lair(out var boss, out var player);
            for (int i = 0; i < 8; i++)
            {
                player.Position = boss.Position + Vec2.FromAngle(i * MathF.PI / 4) * 0.5f;
                Run(world, 0.1f);
                Assert.Greater(Vec2.Distance(player.Position, boss.Position), 0.7f);
            }
        }

        [Test]
        public void ItsPartsStayBrokenForTheNextTry()
        {
            var world = Lair(out var boss, out var player);
            Break(world, boss, player, World.DragonPart.Tail);
            boss.Health = boss.MaxHealth;
            boss.Device.Placed();
            Assert.IsTrue(Body(boss).Broken(World.DragonPart.Tail), "a scar");
            Assert.IsFalse(Body(boss).Broken(World.DragonPart.Rump));
            Assert.Less(boss.Health, boss.MaxHealth);
        }

        [Test]
        public void TheRedStarIsStoppedByCuttingIntoItsChest()
        {
            var world = Lair(out var boss, out var player);
            Break(world, boss, player, Three);
            Run(world, 4);
            Break(world, boss, player, More);
            Run(world, 4);
            Force(world, boss, "red_nova", 3);
            Run(world, 1);
            Assert.IsTrue(Limb(world, boss, World.DragonPart.Chest).Bared, "its chest is open");
            for (int i = 0; i < 100 && boss.State != BossState.Stun; i++) world.Hurt(boss, player, 4000);
            Assert.AreEqual(BossState.Stun, boss.State);
            Assert.IsFalse(boss.IsDead);
            Assert.IsFalse(world.Hazards.Any(h => h.Source == boss.Id && h.Damage > 0), "and nothing of it is left to come");
        }

        // Twice the health, and up to 28.9 times that awakened (Docs/BossHealthPlan.md): what must be cut in time is what it was
        // of the 750000 it had, times the steps it had then.
        [Test]
        public void HoweverMuchHealthItHasItsLightAndItsRedStarAskForNoMore([Values(0, 5, 10)] int awakening)
        {
            float before = 750000 * (awakening == 0 ? 1 : awakening == 5 ? 1.35f : 1.85f);
            var world = Lair(out var boss, out var player, awakening: awakening);
            // The world's difficulty.
            before *= boss.MaxHealth / (boss.Definition.Health * boss.Definition.AwakenStep(awakening).Health);
            Force(world, boss, "star_draw");
            Run(world, 0.1f);
            Assert.AreEqual(before * 0.13f * 0.22f / 1.25f, Body(boss).LightLeft * boss.MaxHealth * 0.13f, before * 1e-4f, "the light");

            boss.Health = boss.MaxHealth * 0.2f;
            Run(world, 4);
            Force(world, boss, "red_nova", 3);
            Run(world, 1);
            float from = boss.Health, blow = 0;
            for (int i = 0; i < 400 && boss.State != BossState.Stun; i++)
            {
                float was = boss.Health;
                world.Hurt(boss, player, 4000);
                blow = Math.Max(blow, was - boss.Health);
            }
            Assert.AreEqual(BossState.Stun, boss.State);
            Assert.That(from - boss.Health, Is.InRange(before * 0.22f * 0.15f / 1.25f - blow, before * 0.22f * 0.15f / 1.25f + blow * 2), "the red star");
        }

        static bool Falls(World world, Boss boss, Hazard h, string id) => h.Source == boss.Id && h.Beat != 0 && h.Damage > 0 && h.ResolveTick - world.Tick == 1 && boss.Attack?.BeatAt(h.Beat)?.Id.StartsWith(id) == true;

        static string BeatAt(Boss boss, Hazard h) => boss.Attack.BeatAt(h.Beat).Id;

        // The star swells in it and drives them out, it strikes after them from the part the star is in, and then caves
        // in to a hollow under the wing it had left free; and goes out in six rays, each time between where they were.
        [Test]
        public void TheRedStarSwellsCavesInAndGoesOutInRays([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Lair(out var boss, out var player, seed: seed);
            Force(world, boss, "red_nova", 3);
            var told = new List<string>();
            var leans = new List<Vec2>();
            float swollen = 0, room = float.MaxValue;
            Vec2 hollow = Vec2.Zero;
            var rays = new List<Hazard>();
            Run(world, 12, () =>
            {
                var falling = world.Hazards.Where(h => Falls(world, boss, h, "")).ToList();
                foreach (var id in falling.Select(h => BeatAt(boss, h)).Distinct()) told.Add(id);
                foreach (var h in falling)
                {
                    string id = BeatAt(boss, h);
                    if (id == "swell")
                    {
                        Assert.Greater(h.Size, swollen, "it reaches further each time");
                        swollen = h.Size;
                    }
                    if (id == "tail" || id == "wing" || id == "crown")
                    {
                        leans.Add(h.Direction);
                        Assert.IsTrue(h.Contains(boss.Home + h.Direction * 14, 0), $"{id}: out where the star drives them");
                    }
                    if (id == "cave")
                    {
                        Assert.Less(h.Width, room, "less room each time");
                        room = h.Width;
                        hollow = h.Position;
                        Assert.IsFalse(h.Contains(h.Position, World.PlayerRadius), "under its wing");
                        Assert.IsTrue(h.Contains(h.Position + (boss.Home - h.Position).Normalized * 14, 0), "and not out on its other side");
                        Assert.Greater(Vec2.Distance(World.OutOfDragon(boss.Position, boss.BodyWay, h.Position, World.PlayerRadius, 0), boss.Position), 2, "there is room to stand");
                    }
                }
                var now = falling.Where(h => BeatAt(boss, h) is string id && (id == "ray" || id == "flip" || id == "shell")).ToList();
                if (now.Count == 0) return;
                Assert.AreEqual(6, now.Count);
                foreach (var ray in now)
                {
                    var at = boss.Home + ray.Direction * 13;
                    Assert.IsTrue(now.Any(h => h.Contains(at, 0)));
                    if (rays.Count > 0) Assert.IsFalse(rays.Any(h => h.Contains(at, 0)), "where the last ones left them");
                }
                rays = now;
            });
            CollectionAssert.AreEqual(new[] { "swell", "tail", "swell", "wing", "swell", "crown", "cave", "cave", "cave", "ray", "flip" }, told.Take(11));
            CollectionAssert.AreEquivalent(new[] { "core", "shell" }, told.Skip(11));
            Assert.AreEqual(3, leans.Count);
            Assert.Less(Vec2.Distance(hollow, boss.Home), 6);
            Assert.Greater(Vec2.Distance(hollow, boss.Home), 4);
        }

        // Six of its nine are broken by the time it does this, and those burn less wide.
        [Test]
        public void ABrokenPartSendsOutANarrowerRay()
        {
            var world = Lair(out var boss, out var player);
            Break(world, boss, player, Three);
            Run(world, 4);
            Break(world, boss, player, More);
            Run(world, 4);
            Force(world, boss, "red_nova", 3);
            var widths = new List<float>();
            Run(world, 10, () => widths.AddRange(world.Hazards.Where(h => Falls(world, boss, h, "ray")).Select(h => h.Width)));
            Assert.AreEqual(6, widths.Count);
            Assert.AreEqual(4, widths.Count(w => w < widths.Max()), "its tail, two claws and a wing");
        }

        // Its stars fall after whoever it is after, apart from one another; each leaves a pit where it lay, and in the end
        // there is one pit fewer each time that keeps anyone: it lies in the first, fills the second, and the third is all.
        [Test]
        public void OnlyThePitsOfItsStarsKeepAnyoneAndOneFewerEachTime([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Lair(out var boss, out var player, seed: seed);
            Force(world, boss, "star_rain", 3);
            var pits = new List<Vec2>();
            var burst = new List<Vec2>();
            Vec2 down = Vec2.Zero, spent = Vec2.Zero;
            var told = new List<string>();
            Run(world, 13, () =>
            {
                foreach (var h in world.Hazards.Where(h => Falls(world, boss, h, "")).ToList())
                {
                    string id = BeatAt(boss, h);
                    told.Add(id);
                    if (id == "seed")
                    {
                        foreach (var pit in pits) Assert.Greater(Vec2.Distance(pit, h.Position), 6.4f, "apart from the others");
                        pits.Add(h.Position);
                    }
                    if (id == "lane") Assert.IsTrue(boss.Device.Flown, "it flies over as it falls");
                    if (id == "bloom")
                    {
                        burst.Add(h.Position);
                        Assert.IsTrue(h.Contains(h.Position, 0));
                    }
                    if (id == "plunge") down = h.Position;
                    if (id == "choke") spent = h.Position;
                    if (id != "quake" && id != "last") continue;
                    Assert.AreEqual(3, pits.Count);
                    var kept = pits.Where(pit => !world.StrikesAt(h, pit)).ToList();
                    Assert.AreEqual(id == "quake" ? 2 : 1, kept.Count, id);
                    Assert.IsFalse(kept.Any(pit => Vec2.Distance(pit, down) < 0.1f), $"{id}: it lies in that one");
                    if (id == "last") Assert.IsFalse(kept.Any(pit => Vec2.Distance(pit, spent) < 0.1f), "that one is full of fire");
                    foreach (var pit in kept) Assert.IsTrue(world.StrikesAt(h, pit + (boss.Home - pit).Normalized * 3.2f + new Vec2(0, 0.01f)), $"{id}: only within it");
                    int marked = world.Hazards.Count(s => s.Safe && s.Source == boss.Id && s.ResolveTick == h.ResolveTick);
                    Assert.AreEqual(kept.Count, marked, $"{id}: and they are told so");
                }
            });
            CollectionAssert.AreEqual(new[] { "lift", "seed", "lane", "seed", "lane", "seed", "lane", "bloom", "bloom", "bloom", "plunge", "quake", "choke", "last" }, told);
            for (int i = 0; i < 3; i++) Assert.Less(Vec2.Distance(pits[i], burst[i]), 0.1f, "in the order they fell");
            Assert.IsTrue(pits.Any(pit => Vec2.Distance(pit, down) < 0.1f), "it comes down in one of them");
            Assert.IsFalse(boss.Device.Flown, "it does not stay up");
        }

        // Standing still is no way out of its rain, wherever, and yet there is always somewhere to go.
        [Test]
        public void TheStarsRainFallsEverywhereAndNeverEverywhereAtOnce([Values(1ul, 5ul, 9ul)] ulong seed, [Values("star_rain", "red_nova")] string id)
        {
            var world = Lair(out var boss, out var player, seed: seed);
            Force(world, boss, id, 3);
            var ground = new List<Vec2>();
            for (int x = -30; x <= 30; x++) for (int y = -30; y <= 30; y++) if (boss.Arena.Holds(boss.Home + new Vec2(x, y) * 0.5f, 0)) ground.Add(boss.Home + new Vec2(x, y) * 0.5f);
            var struck = new HashSet<Vec2>();
            int most = 0;
            Run(world, 13, () =>
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id && !h.Safe));
                var falling = world.Hazards.Where(h => h.Source == boss.Id && h.Beat != 0 && !h.Safe && h.Damage > 0 && h.ResolveTick - world.Tick == 1).ToList();
                if (falling.Count == 0) return;
                foreach (var at in ground) if (falling.Any(h => world.StrikesAt(h, at))) struck.Add(at);
                Assert.IsTrue(ground.Any(at => !falling.Any(h => world.StrikesAt(h, at))), "somewhere to go");
            });
            Assert.AreEqual(ground.Count, struck.Count);
            Assert.LessOrEqual(most, 16);
        }

        // A guest walks round it where the host has it: read off its parts alone, its trunk is where its trunk is.
        [Test]
        public void ItsTrunkIsReadOffItsParts([Values(0, 1, 2, 3, 4, 5, 6, 7)] int turned)
        {
            var middle = new Vec2(20, 30);
            var way = Vec2.FromAngle(turned * MathF.PI / 4 + 0.2f);
            var told = new List<PropState>();
            for (int i = 0; i < World.DragonParts; i++) told.Add(new PropState(i + 1, PropKind.Limb, World.DragonAt(middle, way, i, false), 1, 255, (byte)(i << 1)));
            for (int x = -12; x <= 12; x++)
                for (int y = -12; y <= 12; y++)
                {
                    var at = middle + new Vec2(x, y) * 0.5f;
                    if (x == 0 && y == 0) continue;
                    Assert.Less(Vec2.Distance(World.OutOfDragon(middle, way, at, World.PlayerRadius, World.TrunkGive), World.OutOfDragon(told, at, World.PlayerRadius, World.TrunkGive)), 0.02f, $"{x},{y}");
                }
        }
    }
}
